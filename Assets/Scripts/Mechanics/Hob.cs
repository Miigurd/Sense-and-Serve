using Fusion;
using UnityEngine;

public class Hob : Appliance
{
    [Tooltip("How many seconds it takes to cook a raw ingredient.")]
    public float timeToCook = 5f;
    
    [Networked] public float ExtraWarning { get; private set; }
    public float BurnWindow => timeToBurn + ExtraWarning;
    public float timeToBurn = 5f;

    [Header("Visual UI for Deaf Chef")]
    public CookingProgressBar progressBar;

    [Networked] private float currentTimer { get; set; }
    [Networked] private NetworkBool isCooking { get; set; }
    [Networked] private NetworkBool isBurning { get; set; }

    internal bool IsFirst => name == "CookingHob_1";
    private bool Down => IsFirst && GameManager.Instance && GameManager.Instance.HobDown;
    private PlayerInteract confirming;
    private TickTimer confirmUntil;

    internal override void ResetForShift()
    {
        base.ResetForShift();
        confirming = null;
        confirmUntil = default;
    }

    protected override void ProcessInteraction(PlayerInteract player)
    {
        if (!Down)
        {
            base.ProcessInteraction(player);
            return;
        }
        if (player.heldItem)
        {
            confirming = null;
            player.SupplyMessage("Hob 1 offline / Use another hob");
            return;
        }
        if (confirming != player || confirmUntil.ExpiredOrNotRunning(Runner))
        {
            confirming = player;
            confirmUntil = TickTimer.CreateFromSeconds(Runner, 3);
            player.SupplyMessage($"Space again to fix Hob 1 for ${RestaurantEvent.RepairCost}");
            return;
        }
        confirming = null;
        player.SupplyMessage(GameManager.Instance.Expedite() ? "Hob 1 repaired" : "Not enough funds / Free repair pending");
    }

    private void OnGUI()
    {
        if (!Object || !Object.IsValid || !Down || !Camera.main) return;
        var local = NetworkPlayerController.Local;
        if (!local || !local.Object || !local.Object.IsValid || local.Role == PlayerRole.Blind) return;
        var point = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.35f);
        if (point.z > 0) GUI.Box(new Rect(point.x - 53, Screen.height - point.y - 13, 106, 26), "H1 / OFFLINE");
    }

    internal bool Heating => isCooking;
    internal bool Ready => isBurning;
    internal float SecondsLeft => Mathf.Max(0,(isCooking ? timeToCook : BurnWindow) - currentTimer);

    internal string QueueStatus => Down ? "Offline / Space for repair" : isCooking ? $"{currentItem?.itemName} ready in {Mathf.CeilToInt(Mathf.Max(0, timeToCook - currentTimer))}s" :
        isBurning ? $"Ready / burns in {Mathf.CeilToInt(Mathf.Max(0, BurnWindow - currentTimer))}s" :
        currentItem ? currentItem.itemName : "";

    private void Start()
    {
        if (progressBar == null)
        {
            progressBar = gameObject.AddComponent<CookingProgressBar>();
            progressBar.offset = new Vector3(0, 1.2f, 0);
        }
        if (progressBar != null)
        {
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            progressBar.roleFilter = CookingProgressBar.BarRoleFilter.DeafOnly;
            progressBar.EnsureUIHierarchy();
            if (gameObject.scene.name == "Level1" && progressBar.transform.Find("ProgressCanvas") is Transform bar)
                bar.localPosition = progressBar.offset + Vector3.up * .18f;
        }
    }

    public override void Render()
    {
        base.Render();
        if (progressBar == null) return;

        if (isCooking)
        {
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            float progress = timeToCook > 0 ? Mathf.Clamp01(currentTimer / timeToCook) : 0f;
            progressBar.SetColor(CookingProgressBar.GreenColor);
            progressBar.SetProgress(progress);
        }
        else if (isBurning && currentItem != null)
        {
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            float burnProgress = BurnWindow > 0 ? Mathf.Clamp01(currentTimer / BurnWindow) : 1f;
            progressBar.SetColor(CookingProgressBar.RedColor);
            progressBar.SetProgress(burnProgress);
        }
        else if (currentItem != null && currentItem.cookedPrefab == null && currentItem.burntPrefab == null)
        {
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            progressBar.SetColor(CookingProgressBar.RedColor);
            progressBar.SetProgress(1f);
        }
        else
        {
            progressBar.Hide();
        }
    }

    // MIGRATION NOTE: FixedUpdateNetwork for strict simulation accuracy
    public override void FixedUpdateNetwork()
    {
        if (!GameManager.ActionsAllowed) return;
        if (!HasStateAuthority) return;

        if (currentItem != null)
        {
            if (isCooking)
            {
                currentTimer += Runner.DeltaTime;
                if (currentTimer >= timeToCook)
                {
                    TransformItem(currentItem.cookedPrefab);
                    
                    isCooking = false;
                    isBurning = true;
                    if (currentItem && GameManager.Instance)
                        ExtraWarning = GameManager.Instance.ClaimBuffer();
                    currentTimer = 0f;
                }
            }
            else if (isBurning)
            {
                currentTimer += Runner.DeltaTime;
                if (currentTimer >= BurnWindow)
                {
                    TransformItem(currentItem.burntPrefab);
                    isBurning = false; // It's ruined, stop burning
                }
            }
        }
    }

    protected override void OnItemPlaced(HoldableItem item)
    {
        // If the item can be cooked, start cooking!
        if (item.cookedPrefab != null)
        {
            isCooking = true;
            isBurning = false;
            currentTimer = 0f;
        }
        // If the item is ALREADY cooked (e.g. they took it off and put it back on), start burning!
        else if (item.burntPrefab != null)
        {
            isCooking = false;
            isBurning = true;
            currentTimer = 0f;
        }
    }

    protected override void OnItemRemoved()
    {
        ExtraWarning = 0;
        // Stop all timers when picked up
        isCooking = false;
        isBurning = false;
        currentTimer = 0f;
        if (progressBar != null) progressBar.Hide();
    }

    private void TransformItem(GameObject newPrefab)
    {
        if (newPrefab == null || currentItem == null) return;

        var shape = currentItem.itemName switch
        {
            "CookedLumpia" => HoldableItem.BurnShape.Rolls,
            "CookedBeefTapa" => HoldableItem.BurnShape.Strips,
            "CookedTocino" => HoldableItem.BurnShape.Slices,
            _ => HoldableItem.BurnShape.None
        };
        // Despawn the old item over the network
        Runner.Despawn(currentItem.Object);
        
        // MIGRATION NOTE: Spawn the new cooked/burnt version using Fusion's Runner.Spawn
        NetworkObject netObj = Runner.Spawn(newPrefab, transform.position, Quaternion.identity);
        
        // Place the newly cooked item back onto the stove using ParentId instead of TrySetParent
        HoldableItem newItem = netObj.GetComponent<HoldableItem>();
        newItem.Scorch = shape;
        currentItem = newItem;
        newItem.ParentId = Object.Id;
        
        // TODO: In the future, we can add RPC calls here to play a "Sizzle" or "Burn" particle effect!
    }
}
