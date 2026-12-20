using Fusion;
using UnityEngine;
using TMPro;

public class RestockStation : NetworkBehaviour, IInteractable
{
    [Header("Restock Economy")]
    [Tooltip("Cost in team profit to order a restock supply box.")]
    public int orderCost = 20;

    [Tooltip("The restock supply box prefab that is spawned upon purchase.")]
    public GameObject restockBoxPrefab;

    [Tooltip("Where the box is placed if the player's hands are not empty.")]
    public Transform deliveryPoint;

    [Header("Floating UI")]
    public TextMeshProUGUI stationText;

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

        // Stage 2: Space confirms purchase and closes the terminal UI
        SetTerminalOpen(false);

        if (HasStateAuthority)
        {
            ProcessOrder(player);
        }
        else
        {
            RPC_RequestOrder(player, GameManager.CurrentShift);
        }
    }

    public void SetTerminalOpen(bool open)
    {
        isTerminalOpen = open;
        var billboard = GetComponentInChildren<BillboardUI>(true);
        if (billboard != null)
        {
            billboard.SetManualOpen(open);
        }
    }

    private void Update()
    {
        if (isTerminalOpen)
        {
            if (!GameManager.ActionsAllowed) { SetTerminalOpen(false); return; }
            var billboard = GetComponentInChildren<BillboardUI>(true);
            if (billboard != null && !billboard.IsTargetPlayerNear())
            {
                SetTerminalOpen(false);
            }
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestOrder(PlayerInteract player, int shift)
    {
        if (!GameManager.Accepts(shift)) return;
        ProcessOrder(player);
    }

    private void ProcessOrder(PlayerInteract player)
    {
        if (GameManager.Instance == null) return;

        // Check if team can afford the restock shipment
        if (GameManager.Instance.teamScore >= orderCost && restockBoxPrefab != null)
        {
            if (!GameManager.Instance.TryAddScore(-orderCost)) return;

            Vector3 spawnPos = deliveryPoint != null ? deliveryPoint.position : transform.position + Vector3.up * 0.8f;
            NetworkObject netObj = Runner.Spawn(restockBoxPrefab, spawnPos, Quaternion.identity);
            HoldableItem boxItem = netObj.GetComponent<HoldableItem>();

            // If player's hands are free, give it directly to them
            if (player != null && player.heldItem == null && boxItem != null)
            {
                player.heldItem = boxItem;
                boxItem.ParentId = player.Object.Id;
            }

            Debug.Log($"Restock Box purchased for ${orderCost}! Supplies delivered.");
        }
        else
        {
            Debug.LogWarning($"Cannot afford restock shipment! Need ${orderCost}, current team money: ${GameManager.Instance.teamScore}");
        }
    }
}
