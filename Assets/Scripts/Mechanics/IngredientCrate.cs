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
        get => (Object != null && Object.IsValid) ? _networkedMaxStock : _offlineMaxStock;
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

    [Tooltip("Tracks whether this crate was zeroed by yesterday's shortage.")]
    [Networked] private NetworkBool _networkedWasInShortage { get; set; }
    private bool _offlineWasInShortage = false;
    public bool wasInShortage
    {
        get => (Object != null && Object.IsValid) ? (bool)_networkedWasInShortage : _offlineWasInShortage;
        set
        {
            if (Object != null && Object.IsValid) _networkedWasInShortage = value;
            else _offlineWasInShortage = value;
        }
    }

    [Header("UI Display")]
    public CrateInventoryUI inventoryUI;

    public override void Spawned()
    {
        base.Spawned();

        if (HasStateAuthority)
        {
            ApplyDailyStock(isFullReset: true);
        }

        EnsureInventoryUI();
        UpdateUI();
    }

    public void ApplyDailyStock(bool isFullReset = false)
    {
        if (Object != null && !HasStateAuthority) return;

        if (isInfiniteStock)
        {
            UpdateUI();
            return;
        }

        bool isShortage = false;
        if (GameManager.Instance != null && GameManager.Instance.isShortageActive)
        {
            string shortage = GameManager.Instance.shortageIngredientName.ToString();
            isShortage = MatchesShortage(shortage);
        }

        if (isFullReset)
        {
            // Initial level start or restart after being fired: start with full inventory!
            wasInShortage = isShortage;
            currentStock = isShortage ? 0 : maxStock;
            Debug.Log($"[IngredientCrate] {name} initial workplace stock set to {currentStock}/{maxStock}");
        }
        else
        {
            // Daily transition within the 3-day workplace shift:
            if (isShortage)
            {
                // Hit by daily shortage today: stock drops to 0 (supplier failed to deliver!)
                currentStock = 0;
                wasInShortage = true;
                Debug.Log($"[IngredientCrate] {name} hit by Daily Shortage on '{GameManager.Instance.shortageIngredientName}' -> Stock set to 0!");
            }
            else if (wasInShortage)
            {
                // Shortage resolved today! If stock was 0, supplier shipment arrives.
                if (currentStock == 0)
                {
                    currentStock = maxStock;
                }
                wasInShortage = false;
                Debug.Log($"[IngredientCrate] {name} shortage resolved -> Supplier shipment replenished to {currentStock}/{maxStock}");
            }
            else
            {
                // Carry over stock from previous day! Do NOT refill!
                Debug.Log($"[IngredientCrate] {name} stock carries over from yesterday: {currentStock}/{maxStock}");
            }
        }

        UpdateUI();
    }

    public bool MatchesShortage(string shortageName)
    {
        if (string.IsNullOrEmpty(shortageName)) return false;

        string cleanShortage = NormalizeName(shortageName);

        // 1. Check against ingredientPrefab name and its HoldableItem itemName
        if (ingredientPrefab != null)
        {
            string cleanPrefab = NormalizeName(ingredientPrefab.name);
            if (cleanPrefab == cleanShortage) return true;

            HoldableItem hi = ingredientPrefab.GetComponent<HoldableItem>();
            if (hi != null && !string.IsNullOrEmpty(hi.itemName))
            {
                string cleanItemName = NormalizeName(hi.itemName);
                if (cleanItemName == cleanShortage) return true;
                if (cleanItemName.Contains(cleanShortage) || cleanShortage.Contains(cleanItemName)) return true;
            }

            if (cleanPrefab.Contains(cleanShortage) || cleanShortage.Contains(cleanPrefab)) return true;
        }

        // 2. Check against crate GameObject name
        string cleanCrate = NormalizeName(gameObject.name);
        if (cleanCrate.Contains(cleanShortage) || cleanShortage.Contains(cleanCrate)) return true;

        // 3. Fallback aliases for Level 1 legacy crate names
        if (gameObject.name == "Crate_Meat" && cleanShortage.Contains("beef")) return true;
        if (gameObject.name == "Crate_Bread" && cleanShortage.Contains("groundmeat")) return true;
        if (gameObject.name == "Crate_Veggie" && cleanShortage.Contains("porkslices")) return true;

        return false;
    }

    private static string NormalizeName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        return raw.Replace(" ", "").Replace("_", "").Replace("-", "").ToLowerInvariant();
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

        bool isShortage = false;
        if (GameManager.Instance != null && GameManager.Instance.isShortageActive)
        {
            string shortage = GameManager.Instance.shortageIngredientName.ToString();
            isShortage = MatchesShortage(shortage);
        }

        inventoryUI.UpdateStock(itemName, currentStock, maxStock, isInfiniteStock, isShortage);
    }

    [Header("Two-Stage Space Interaction")]
    private bool isBoxOpen = false;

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
        base.Interact(player);
    }

    public void SetBoxOpen(bool open)
    {
        isBoxOpen = open;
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
            if (!GameManager.ActionsAllowed) { SetBoxOpen(false); return; }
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
            if (currentStock < maxStock || isInfiniteStock)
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
                Runner.Despawn(player.heldItem.Object);
                player.heldItem = null;

                if (!isInfiniteStock)
                {
                    currentStock = Mathf.Min(currentStock + 1, maxStock);
                }
                return;
            }
        }

        // 3. Dispense item (if empty-handed and stock > 0)
        if (player.heldItem == null && ingredientPrefab != null)
        {
            if (!isInfiniteStock && currentStock <= 0)
            {
                Debug.LogWarning($"Crate {name} is OUT OF STOCK! Please order supplies.");
                return;
            }

            if (!isInfiniteStock)
            {
                currentStock = Mathf.Max(0, currentStock - 1);
            }

            NetworkObject netObj = Runner.Spawn(ingredientPrefab, transform.position, Quaternion.identity);
            HoldableItem item = netObj.GetComponent<HoldableItem>();
            player.heldItem = item;
            item.ParentId = player.Object.Id;
        }
    }
}
