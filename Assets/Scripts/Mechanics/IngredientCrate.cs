using Fusion;
using UnityEngine;

public class IngredientCrate : Appliance
{
    [Tooltip("The prefab of the raw ingredient this crate dispenses.")]
    public GameObject ingredientPrefab;

    [Header("Inventory Management")]
    [Tooltip("Maximum number of items this crate can hold.")]
    [Networked] private int _networkedMaxStock { get; set; } = 8;
    private int _offlineMaxStock = 8;
    public int maxStock
    {
        get => (Object != null && Object.IsValid) ? _networkedMaxStock + (extraOnShelf ? 1 : 0) : _offlineMaxStock;
        set
        {
            if (Object != null && Object.IsValid) _networkedMaxStock = value;
            else _offlineMaxStock = value;
        }
    }

    [Tooltip("Current inventory count for this crate.")]
    [Networked, OnChangedRender(nameof(OnStockRenderChanged))]
    private int _networkedCurrentStock { get; set; }
    private int _offlineCurrentStock = 8;
    public int currentStock
    {
        get => (Object != null && Object.IsValid) ? _networkedCurrentStock : _offlineCurrentStock;
        set
        {
            if (Object != null && Object.IsValid) _networkedCurrentStock = value;
            else _offlineCurrentStock = value;
        }
    }

    [Tooltip("If true, this crate never runs out (e.g. empty plates).")]
    public bool isInfiniteStock = false;

    // The host spends the temporary portion first, even on a full shelf.
    [Networked] private NetworkBool extraOnShelf { get; set; }
    private HoldableItem extraInUse;

    internal void AddPortion()
    {
        if (!HasStateAuthority || isInfiniteStock || extraOnShelf || extraInUse) return;
        extraOnShelf = true;
        currentStock++;
    }

    internal void ExpirePortion()
    {
        if (extraOnShelf) currentStock = Mathf.Max(0, currentStock - 1);
        extraOnShelf = false;
        extraInUse = null;
    }

    public string SupplyName => System.Text.RegularExpressions.Regex.Replace(
        ingredientPrefab.name, "([a-z])([A-Z])", "$1 $2").Replace("_", " ");

    [Header("UI Display")]
    public CrateInventoryUI inventoryUI;

    public override void Spawned()
    {
        base.Spawned();

        if (HasStateAuthority && !isInfiniteStock) currentStock = maxStock;

        EnsureInventoryUI();
        UpdateUI();
    }

    private void EnsureInventoryUI()
    {
        if (inventoryUI == null)
        {
            inventoryUI = GetComponentInChildren<CrateInventoryUI>();
            if (inventoryUI == null)
            {
                inventoryUI = gameObject.AddComponent<CrateInventoryUI>();
                inventoryUI.offset = new Vector3(0, 1.1f, 0);
            }
        }
        var billboard = GetComponentInChildren<BillboardUI>(true);
        if (billboard != null)
        {
            billboard.manualTriggerOnly = true;
        }
    }

    public override void Render()
    {
        base.Render();
        UpdateUI();
    }

    private void OnStockRenderChanged()
    {
        UpdateUI();
    }

    public void UpdateUI()
    {
        EnsureInventoryUI();
        if (inventoryUI == null) return;

        string itemName = "SUPPLIES";
        if (ingredientPrefab != null)
        {
            HoldableItem hi = ingredientPrefab.GetComponent<HoldableItem>();
            if (hi != null && !string.IsNullOrEmpty(hi.itemName))
            {
                itemName = hi.itemName;
            }
            else
            {
                itemName = ingredientPrefab.name;
            }
        }

        inventoryUI.UpdateStock(itemName, currentStock, maxStock, isInfiniteStock);
    }

    [Header("Two-Stage Space Interaction")]
    private bool isBoxOpen = false;
    private int openedShift;
    internal static IngredientCrate OpenCrate { get; private set; }

    private void OnDisable()
    {
        if (OpenCrate == this) SetBoxOpen(false);
    }

    public override void Interact(PlayerInteract player)
    {
        if (!GameManager.ActionsAllowed) return;
        // Stage 1: If box is closed, Space opens the box and displays the UI
        if (!isBoxOpen)
        {
            SetBoxOpen(true);
            return;
        }

        // Stage 2: If box is open, Space performs the interaction and closes the box
        SetBoxOpen(false);
        if (openedShift == GameManager.CurrentShift) base.Interact(player);
    }

    public void SetBoxOpen(bool open)
    {
        isBoxOpen = open;
        if (open)
        {
            if (RestockStation.OpenPanel) RestockStation.OpenPanel.SetTerminalOpen(false);
            if (OpenCrate && OpenCrate != this) OpenCrate.SetBoxOpen(false);
            OpenCrate = this;
            openedShift = GameManager.CurrentShift;
        }
        else if (OpenCrate == this) OpenCrate = null;
        var billboard = GetComponentInChildren<BillboardUI>(true);
        if (billboard != null)
        {
            billboard.SetManualOpen(open);
        }
    }

    private void Update()
    {
        if (isBoxOpen)
        {
            if (!GameManager.ActionsAllowed || openedShift != GameManager.CurrentShift) { SetBoxOpen(false); return; }
            var billboard = GetComponentInChildren<BillboardUI>(true);
            if (billboard != null && !billboard.IsTargetPlayerNear())
            {
                SetBoxOpen(false);
            }
        }
    }

    protected override void ProcessInteraction(PlayerInteract player)
    {
        // 0. RESTOCK: Player brings a Restock Box to refill the crate!
        if (player.heldItem != null && player.heldItem.isRestockBox)
        {
            if (!isInfiniteStock && currentStock < maxStock)
            {
                currentStock = maxStock;

                // Despawn the restock box
                Runner.Despawn(player.heldItem.Object);
                player.heldItem = null;
                UpdateUI();
                return;
            }
        }

        // 1. PLATING: Player has Food, Crate dispenses Plate
        if (player.heldItem != null && player.heldItem.platedPrefab != null && ingredientPrefab != null)
        {
            HoldableItem crateItem = ingredientPrefab.GetComponent<HoldableItem>();
            if (crateItem != null && crateItem.isEmptyPlate)
            {
                // If plates are limited, check stock
                if (!isInfiniteStock && currentStock <= 0)
                {
                    Debug.LogWarning("Plates crate is empty! Restock needed.");
                    return;
                }

                GameObject platedPrefab = player.heldItem.platedPrefab;

                Runner.Despawn(player.heldItem.Object);
                player.heldItem = null;

                if (!isInfiniteStock)
                {
                    currentStock = Mathf.Max(0, currentStock - 1);
                }

                SpawnCombinedItemInHands(player, platedPrefab);
                return;
            }
        }

        // 2. Put item back in crate (if they match) -> Restores 1 stock!
        if (player.heldItem != null && ingredientPrefab != null)
        {
            HoldableItem crateItem = ingredientPrefab.GetComponent<HoldableItem>();
            if (crateItem != null && player.heldItem.itemName == crateItem.itemName)
            {
                if (player.heldItem == extraInUse)
                {
                    extraOnShelf = true;
                    extraInUse = null;
                }
                Runner.Despawn(player.heldItem.Object);
                player.heldItem = null;

                if (!isInfiniteStock)
                {
                    int limit = maxStock;
                    if (currentStock < limit && GameManager.Instance) GameManager.Instance.RecordIngredient(-1);
                    currentStock = Mathf.Min(currentStock + 1, limit);
                }
                return;
            }
        }

        // 3. Dispense item (if empty-handed and stock > 0)
        if (player.heldItem == null && ingredientPrefab != null)
        {
            if (!isInfiniteStock && currentStock <= 0)
            {
                player.SupplyMessage($"Empty   /   Buy a ${RestockStation.BulkCost} box at Restock");
                return;
            }

            if (!isInfiniteStock)
            {
                currentStock = Mathf.Max(0, currentStock - 1);
                if (GameManager.Instance) GameManager.Instance.RecordIngredient(1);
            }

            GivePortion(player);
            if (extraOnShelf)
            {
                extraOnShelf = false;
                extraInUse = player.heldItem;
            }
        }
    }

    private void GivePortion(PlayerInteract player)
    {
        var item = Runner.Spawn(ingredientPrefab, transform.position, Quaternion.identity).GetComponent<HoldableItem>();
        player.heldItem = item;
        item.ParentId = player.Object.Id;
    }
}
