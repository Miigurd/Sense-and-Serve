using Fusion;
using UnityEngine;

public class Hob : Appliance
{
    [Tooltip("How many seconds it takes to cook a raw ingredient.")]
    public float timeToCook = 5f;
    
    [Tooltip("How many seconds before a cooked item bursts into flames and burns!")]
    public float timeToBurn = 5f;

    [Header("Visual UI for Deaf Chef")]
    public CookingProgressBar progressBar;

    [Networked] private float currentTimer { get; set; }
    [Networked] private NetworkBool isCooking { get; set; }
    [Networked] private NetworkBool isBurning { get; set; }

    internal bool Heating => isCooking;
    internal bool Ready => isBurning;
    internal float SecondsLeft => Mathf.Max(0,(isCooking ? timeToCook : timeToBurn) - currentTimer);

    internal string QueueStatus => isCooking ? $"{currentItem?.itemName} ready in {Mathf.CeilToInt(Mathf.Max(0, timeToCook - currentTimer))}s" :
        isBurning ? $"Ready / burns in {Mathf.CeilToInt(Mathf.Max(0, timeToBurn - currentTimer))}s" :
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
            float burnProgress = timeToBurn > 0 ? Mathf.Clamp01(currentTimer / timeToBurn) : 1f;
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
                    isBurning = true; // Instantly start the burn timer!
                    currentTimer = 0f;
                }
            }
            else if (isBurning)
            {
                currentTimer += Runner.DeltaTime;
                if (currentTimer >= timeToBurn)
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
