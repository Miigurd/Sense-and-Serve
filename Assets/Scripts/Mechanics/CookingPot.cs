using Fusion;
using UnityEngine;
using System.Collections.Generic;

public class CookingPot : Appliance
{
    [Header("Cooking Times")]
    public float timeToCook = 6f;
    [Networked] public float ExtraWarning { get; private set; }
    public float BurnWindow => timeToBurn + ExtraWarning;
    public float timeToBurn = 8f;

    [Header("Visual Progress for Deaf Chef")]
    public CookingProgressBar progressBar;

    [Header("Fallback Prefabs")]
    public GameObject burntAshPrefab;

    [Header("Raw Ingredient Return Prefabs")]
    public List<GameObject> rawIngredientPrefabs = new List<GameObject>();

    [Networked] private float currentTimer { get; set; }
    [Networked] private NetworkBool isCooking { get; set; }
    [Networked] private NetworkBool isBurning { get; set; }
    [Networked] private NetworkBool isBurnt { get; set; }

    [Networked] private NetworkString<_32> firstIngredientName { get; set; }
    [Networked] private NetworkString<_32> secondIngredientName { get; set; }
    [Networked] private NetworkString<_32> resultDishName { get; set; }

    internal string QueueStatus => isCooking ? $"{resultDishName} ready in {Mathf.CeilToInt(Mathf.Max(0, timeToCook - currentTimer))}s" :
        isBurning ? $"Ready / burns in {Mathf.CeilToInt(Mathf.Max(0, BurnWindow - currentTimer))}s" :
        isBurnt ? "Burnt" : firstIngredientName.ToString();

    private void Start()
    {
        if (progressBar == null)
        {
            progressBar = gameObject.AddComponent<CookingProgressBar>();
            progressBar.offset = new Vector3(0, 1.3f, 0);
        }
        if (progressBar != null)
        {
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            progressBar.roleFilter = CookingProgressBar.BarRoleFilter.DeafOnly;
            progressBar.EnsureUIHierarchy();
        }
    }

    public override void Render()
    {
        base.Render();
        if (progressBar == null) return;

        if (isCooking)
        {
            progressBar.ShowPotIngredientBadge(false);
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            float progress = timeToCook > 0 ? Mathf.Clamp01(currentTimer / timeToCook) : 0f;
            progressBar.SetColor(CookingProgressBar.GreenColor);
            progressBar.SetProgress(progress);
        }
        else if (isBurning && currentItem != null)
        {
            progressBar.ShowPotIngredientBadge(false);
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            float burnProgress = BurnWindow > 0 ? Mathf.Clamp01(currentTimer / BurnWindow) : 1f;
            progressBar.SetColor(CookingProgressBar.RedColor);
            progressBar.SetProgress(burnProgress);
        }
        else if (isBurnt && currentItem != null)
        {
            progressBar.ShowPotIngredientBadge(false);
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            progressBar.SetColor(CookingProgressBar.RedColor);
            progressBar.SetProgress(1f);
        }
        else if (!string.IsNullOrEmpty(firstIngredientName.ToString()) && currentItem == null)
        {
            // Dedicated UI element above the simmering pot when the first ingredient is inside
            progressBar.ShowPotIngredientBadge(true);
        }
        else
        {
            progressBar.ShowPotIngredientBadge(false);
            progressBar.Hide();
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!GameManager.ActionsAllowed) return;
        if (!HasStateAuthority) return;

        if (isCooking)
        {
            currentTimer += Runner.DeltaTime;
            if (currentTimer >= timeToCook)
            {
                isCooking = false;
                isBurning = true;
                isBurnt = false;
                currentTimer = 0f;
                FinishCookingDish();
                if (currentItem && currentItem.platedPrefab && GameManager.Instance)
                    ExtraWarning = GameManager.Instance.ClaimBuffer();
            }
        }
        else if (isBurning && currentItem != null)
        {
            currentTimer += Runner.DeltaTime;
            if (currentTimer >= BurnWindow)
            {
                isBurning = false;
                isBurnt = true;
                currentTimer = 0f;
                GameObject targetBurnt = (currentItem.burntPrefab != null) ? currentItem.burntPrefab : burntAshPrefab;
                if (targetBurnt != null)
                {
                    TransformItem(targetBurnt);
                }
            }
        }
    }

    protected override void ProcessInteraction(PlayerInteract player)
    {
        // 0. Plating cooked food straight from pot
        if (player.heldItem != null && player.heldItem.isEmptyPlate && currentItem != null && currentItem.platedPrefab != null)
        {
            GameObject platedPrefab = currentItem.platedPrefab;

            Runner.Despawn(player.heldItem.Object);
            player.heldItem = null;

            Runner.Despawn(currentItem.Object);
            currentItem = null;

            ResetPotState();

            SpawnCombinedItemInHands(player, platedPrefab);
            return;
        }

        // 1. Adding ingredients into the pot
        if (player.heldItem != null && !isCooking && !isBurning && !isBurnt && currentItem == null)
        {
            string heldName = player.heldItem.itemName;

            // First ingredient
            if (string.IsNullOrEmpty(firstIngredientName.ToString()))
            {
                firstIngredientName = heldName;
                Runner.Despawn(player.heldItem.Object);
                player.heldItem = null;
                return;
            }

            // Second ingredient
            if (string.IsNullOrEmpty(secondIngredientName.ToString()))
            {
                secondIngredientName = heldName;
                Runner.Despawn(player.heldItem.Object);
                player.heldItem = null;

                // Evaluate combo recipe
                string dish = DetermineComboDish(firstIngredientName.ToString(), secondIngredientName.ToString());
                if (!string.IsNullOrEmpty(dish))
                {
                    resultDishName = dish;
                    isCooking = true;
                    isBurning = false;
                    isBurnt = false;
                    currentTimer = 0f;
                }
                else
                {
                    // Invalid combination: burns immediately to ash
                    resultDishName = "BurntAsh";
                    isCooking = false;
                    isBurning = false;
                    isBurnt = true;
                    currentTimer = 0f;
                    FinishCookingDish();
                }
                return;
            }
        }

        // 2. Interacting with bare hands on a pot that has an unstarted ingredient
        if (player.heldItem == null && !isCooking && !isBurning && !isBurnt && currentItem == null && !string.IsNullOrEmpty(firstIngredientName.ToString()))
        {
            string ingToReturn = firstIngredientName.ToString();
            GameObject prefab = FindIngredientPrefabByName(ingToReturn);
            if (prefab != null && Runner != null)
            {
                NetworkObject netObj = Runner.Spawn(prefab, player.transform.position, Quaternion.identity);
                HoldableItem item = netObj.GetComponent<HoldableItem>();
                if (item != null)
                {
                    player.heldItem = item;
                    item.ParentId = player.Object.Id;
                }
            }

            // Clear ingredient from pot
            firstIngredientName = "";
            secondIngredientName = "";
            resultDishName = "";
            if (progressBar != null)
            {
                progressBar.ShowPotIngredientBadge(false);
                progressBar.Hide();
            }
            return;
        }

        // 3. Fallback to normal appliance interaction (picking up cooked/burnt item with empty hands)
        base.ProcessInteraction(player);
    }

    public GameObject FindIngredientPrefabByName(string ingName)
    {
        if (string.IsNullOrEmpty(ingName)) return null;
        string search = ingName.Replace(" ", "").Replace("Raw", "").Replace("Chopped", "").Replace("Cut", "").ToLower();

        // 1. Direct inspector assigned list
        if (rawIngredientPrefabs != null)
        {
            foreach (var p in rawIngredientPrefabs)
            {
                if (p == null) continue;
                var item = p.GetComponent<HoldableItem>();
                if (item != null)
                {
                    if (string.Equals(item.itemName, ingName, System.StringComparison.OrdinalIgnoreCase)) return p;
                    string itemClean = item.itemName.Replace(" ", "").Replace("Raw", "").Replace("Chopped", "").Replace("Cut", "").ToLower();
                    if (itemClean == search || itemClean.Contains(search) || search.Contains(itemClean)) return p;
                }
            }
        }

        // 2. Scene IngredientCrate prefabs
        var crates = FindObjectsByType<IngredientCrate>(FindObjectsSortMode.InstanceID);
        foreach (var c in crates)
        {
            if (c != null && c.ingredientPrefab != null)
            {
                var item = c.ingredientPrefab.GetComponent<HoldableItem>();
                if (item != null)
                {
                    if (string.Equals(item.itemName, ingName, System.StringComparison.OrdinalIgnoreCase)) return c.ingredientPrefab;
                    string itemClean = item.itemName.Replace(" ", "").Replace("Raw", "").Replace("Chopped", "").Replace("Cut", "").ToLower();
                    if (itemClean == search || itemClean.Contains(search) || search.Contains(itemClean)) return c.ingredientPrefab;
                }
            }
        }

        // 3. Resources fallback
        var res = Resources.Load<GameObject>($"Food/Raw/{ingName.Replace(" ", "")}");
        if (res != null) return res;

        return null;
    }

    protected override void OnItemRemoved()
    {
        base.OnItemRemoved();
        ResetPotState();
    }

    public void ResetPotState()
    {
        ExtraWarning = 0;
        firstIngredientName = "";
        secondIngredientName = "";
        resultDishName = "";
        isCooking = false;
        isBurning = false;
        isBurnt = false;
        currentTimer = 0f;
        if (progressBar != null)
        {
            progressBar.ShowPotIngredientBadge(false);
            progressBar.Hide();
        }
    }

    private string DetermineComboDish(string ing1, string ing2)
    {
        string combo = $"{ing1}+{ing2}".ToLower();
        string reverseCombo = $"{ing2}+{ing1}".ToLower();

        if (combo.Contains("chicken") && combo.Contains("garlic") || reverseCombo.Contains("chicken") && reverseCombo.Contains("garlic"))
            return "Chicken Adobo";

        if (combo.Contains("pork") && combo.Contains("tomato") || reverseCombo.Contains("pork") && reverseCombo.Contains("tomato"))
            return "Pork Sinigang";

        if (combo.Contains("noodle") && combo.Contains("carrot") || reverseCombo.Contains("noodle") && reverseCombo.Contains("carrot"))
            return "Pancit";

        // Also allow meat + chopped veggies in general
        if (combo.Contains("tapa") || reverseCombo.Contains("tapa")) return "Beef Tapa";
        if (combo.Contains("lumpia") || reverseCombo.Contains("lumpia")) return "Lumpia";
        if (combo.Contains("tocino") || reverseCombo.Contains("tocino")) return "Tocino";

        return null;
    }

    private void FinishCookingDish()
    {
        string dishName = resultDishName.ToString();
        GameObject targetCookedPrefab = null;

        if (RecipeDatabase.Instance != null)
        {
            RecipeData recipe = RecipeDatabase.Instance.GetRecipeByName(dishName);
            if (recipe != null && recipe.cookedPrefab != null)
            {
                targetCookedPrefab = recipe.cookedPrefab;
            }
        }

        if (targetCookedPrefab == null && burntAshPrefab != null)
        {
            targetCookedPrefab = burntAshPrefab;
        }

        if (targetCookedPrefab != null)
        {
            NetworkObject netObj = Runner.Spawn(targetCookedPrefab, transform.position, Quaternion.identity);
            HoldableItem newItem = netObj.GetComponent<HoldableItem>();
            currentItem = newItem;
            newItem.ParentId = Object.Id;
        }
    }

    private void TransformItem(GameObject newPrefab)
    {
        if (newPrefab == null || currentItem == null) return;
        Runner.Despawn(currentItem.Object);

        NetworkObject netObj = Runner.Spawn(newPrefab, transform.position, Quaternion.identity);
        HoldableItem newItem = netObj.GetComponent<HoldableItem>();
        currentItem = newItem;
        newItem.ParentId = Object.Id;
    }
}
