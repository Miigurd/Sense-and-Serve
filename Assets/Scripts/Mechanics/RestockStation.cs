using Fusion;
using UnityEngine;
using TMPro;

public class RestockStation : NetworkBehaviour, IInteractable
{
    public const int BulkCost = 20;

    [Header("Restock Economy")]
    [Tooltip("Cost in team profit to order a restock supply box.")]
    public int orderCost = BulkCost;

    [Tooltip("The restock supply box prefab that is spawned upon purchase.")]
    public GameObject restockBoxPrefab;

    [Tooltip("Spawn position before the box is attached to the buyer.")]
    public Transform deliveryPoint;

    [Header("Floating UI")]
    public TextMeshProUGUI stationText;

    internal bool CanSupply => orderCost > 0 && restockBoxPrefab &&
        restockBoxPrefab.TryGetComponent<HoldableItem>(out var box) && box.isRestockBox;

    private int openedRevision, openedShift;
    internal static RestockStation OpenPanel { get; private set; }

    private void OnDisable()
    {
        if (OpenPanel == this) SetTerminalOpen(false);
    }

    public string Prompt
    {
        get
        {
            var game = GameManager.Instance;
            if (game.DeliveryPaid > 0)
                return game.DeliveryWait > 0 ? $"PAID / Ready in {game.DeliveryWait}s" : "[SPACE] COLLECT PAID BOX";
            int delay = game.Today.DeliverySeconds;
            if (delay > 0 && game.timeRemaining <= delay) return "TOO LATE FOR DELIVERY";
            return $"[SPACE] BUY ${orderCost} / " + (delay > 0 ? $"Collect in {delay}s" : "Instant");
        }
    }

    private void Awake()
    {
        EnsureUI();
    }

    public void EnsureUI()
    {
        var billboard = GetComponentInChildren<BillboardUI>(true);
        if (billboard != null)
        {
            billboard.proximityPopup = true;
            billboard.manualTriggerOnly = true;
            billboard.targetRole = PlayerRole.Deaf;
            billboard.proximityRadius = 2.4f;
            if (billboard.baseScale == Vector3.zero || billboard.baseScale == new Vector3(0.0055f, 0.0055f, 0.0055f))
                billboard.baseScale = new Vector3(0.0095f, 0.0095f, 0.0095f);
            billboard.InitializeBaseScale();
        }
    }

    [Header("Two-Stage Space Interaction")]
    private bool isTerminalOpen = false;

    public void Interact(PlayerInteract player)
    {
        if (!GameManager.ActionsAllowed) return;
        // Stage 1: Space opens the terminal UI
        if (!isTerminalOpen)
        {
            SetTerminalOpen(true);
            return;
        }

        // Another player may have bought or collected while this panel was open.
        SetTerminalOpen(false);

        var game = GameManager.Instance;
        if (player && game && openedRevision == game.DeliveryRevision && openedShift == game.ShiftNumber)
            player.Send(this);
    }

    public void SetTerminalOpen(bool open)
    {
        isTerminalOpen = open;
        if (open)
        {
            if (IngredientCrate.OpenCrate) IngredientCrate.OpenCrate.SetBoxOpen(false);
            if (OpenPanel && OpenPanel != this) OpenPanel.SetTerminalOpen(false);
            OpenPanel = this;
        }
        else if (OpenPanel == this) OpenPanel = null;
        if (open && GameManager.Instance)
        {
            openedRevision = GameManager.Instance.DeliveryRevision;
            openedShift = GameManager.Instance.ShiftNumber;
            if (!stationText) stationText = GetComponentInChildren<TextMeshProUGUI>(true);
            RefreshLabel();
        }
        var billboard = GetComponentInChildren<BillboardUI>(true);
        if (billboard != null)
        {
            billboard.SetManualOpen(open);
        }
    }

    private void RefreshLabel()
    {
        if (stationText)
            stationText.text = $"<b>SUPPLY TERMINAL</b>\n<size=17>One box per crate</size>\n<size=15>{Prompt}</size>";
    }

    private void Update()
    {
        if (isTerminalOpen)
        {
            var game = GameManager.Instance;
            if (!game || !GameManager.ActionsAllowed || openedShift != game.ShiftNumber ||
                openedRevision != game.DeliveryRevision) { SetTerminalOpen(false); return; }
            RefreshLabel();
            var billboard = GetComponentInChildren<BillboardUI>(true);
            if (billboard != null && !billboard.IsTargetPlayerNear())
            {
                SetTerminalOpen(false);
            }
        }
    }

    internal void ProcessOrder(PlayerInteract player)
    {
        var game = GameManager.Instance;
        if (!HasStateAuthority || !game || !game.IsServing || !player || player.Runner != Runner) return;
        if (!CanSupply) { player.SupplyMessage("Restock unavailable"); return; }
        if (player.heldItem)
        {
            player.SupplyMessage("Free your hands before using Restock");
            return;
        }

        bool pickup = game.DeliveryPaid > 0;
        if (pickup && game.DeliveryWait > 0)
        {
            player.SupplyMessage("Already paid / Check delivery timer");
            return;
        }
        if (!pickup)
        {
            if (game.teamScore < orderCost)
            {
                player.SupplyMessage($"Restock costs ${orderCost}   /   Not enough funds");
                return;
            }
            if (game.Today.DeliverySeconds > 0)
            {
                if (game.OrderDelivery(orderCost)) player.SupplyMessage("Paid / Collect at Restock");
                else player.SupplyMessage("Too late for delivery");
                return;
            }
        }

        var position = deliveryPoint ? deliveryPoint.position : transform.position + Vector3.up * .8f;
        var box = Runner.Spawn(restockBoxPrefab, position, Quaternion.identity);
        if (!box) return;
        if (!pickup && !game.TryAddScore(-orderCost)) { Runner.Despawn(box); return; }
        // Invalidate all other open confirmations, including instant purchases.
        game.ClearDelivery();
        player.heldItem = box.GetComponent<HoldableItem>();
        player.heldItem.ParentId = player.Object.Id;
        player.SupplyMessage("Box collected / Choose a crate");
    }
}
