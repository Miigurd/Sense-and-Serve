using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RecipeDatabase", menuName = "SenseAndServe/Recipe Database")]
public class RecipeDatabase : ScriptableObject
{
    private static RecipeDatabase _instance;
    public static RecipeDatabase Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<RecipeDatabase>("RecipeDatabase");
            }
            return _instance;
        }
    }

    [Header("All Active Recipes")]
    public List<RecipeData> recipes = new List<RecipeData>();

    public RecipeData GetRecipeByName(string dishName)
    {
        if (string.IsNullOrEmpty(dishName)) return null;
        for (int i = 0; i < recipes.Count; i++)
        {
            if (recipes[i] != null && (string.Equals(recipes[i].recipeName, dishName, System.StringComparison.OrdinalIgnoreCase) ||
                                       string.Equals(recipes[i].displayName, dishName, System.StringComparison.OrdinalIgnoreCase)))
            {
                return recipes[i];
            }
        }

        // Resilient fallback match (e.g. "CookedAdobo" -> "Chicken Adobo", "Adobo" -> "Chicken Adobo")
        string clean = dishName.Replace(" ", "").Replace("Cooked", "").Replace("Plated", "").ToLower();
        for (int i = 0; i < recipes.Count; i++)
        {
            if (recipes[i] == null) continue;
            string rClean = recipes[i].recipeName.Replace(" ", "").ToLower();
            if (rClean.Contains(clean) || clean.Contains(rClean))
            {
                return recipes[i];
            }
        }
        return null;
    }

    public RecipeData GetRandomRecipe()
    {
        if (recipes == null || recipes.Count == 0) return null;
        int index = Random.Range(0, recipes.Count);
        return recipes[index];
    }

    /// <summary>
    /// Returns the progression-gated active recipe menu for the specified workplace level:
    /// Level 1 (Cozy Diner): Starter quick-serve items (Beef Tapa, Lumpia, Tocino)
    /// Level 2 (Modern Bistro): Adds pot & prep station meals (Chicken Adobo, Pancit)
    /// Level 3 (Grand Banquet): Unlocks the full 6-course menu including Pork Sinigang
    /// </summary>
    public List<RecipeData> GetRecipesForLevel(int level)
    {
        var list = new List<RecipeData>();
        if (recipes == null || recipes.Count == 0) return list;

        foreach (var r in recipes)
        {
            if (r == null || string.IsNullOrEmpty(r.recipeName)) continue;
            string n = r.recipeName.ToLower();

            if (level <= 1)
            {
                // Level 1: Starter trio
                if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino"))
                {
                    list.Add(r);
                }
            }
            else if (level == 2)
            {
                // Level 2: Starter trio + Adobo & Pancit
                if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino") ||
                    n.Contains("adobo") || n.Contains("pancit"))
                {
                    list.Add(r);
                }
            }
            else
            {
                // Level 3: All active recipes including Pork Sinigang
                list.Add(r);
            }
        }

        // Fallback to all recipes if level filtering didn't match anything
        return list.Count > 0 ? list : recipes;
    }

    public RecipeData GetRandomRecipeForLevel(int level)
    {
        var available = GetRecipesForLevel(level);
        if (available == null || available.Count == 0) return GetRandomRecipe();
        int index = Random.Range(0, available.Count);
        return available[index];
    }
}
