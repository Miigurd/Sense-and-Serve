using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "SenseAndServe/Recipe")]
public class RecipeData : ScriptableObject
{
    [Header("General Info")]
    public string recipeName;
    public string displayName;
    public int price = 30;

    [Header("Visuals")]
    public Sprite dishSprite;

    [Header("Prefabs")]
    public GameObject rawPrefab;
    [Tooltip("Second raw crate required by a pot recipe, before chopping.")]
    public GameObject secondRawPrefab;
    public GameObject cookedPrefab;
    public GameObject platedPrefab;

    // Crates only. A prepared or held portion has already left inventory.
    public int Portions(System.Collections.Generic.IEnumerable<IngredientCrate> crates)
    {
        int first = 0, second = 0;
        foreach (var crate in crates)
        {
            if (!crate || !crate.ingredientPrefab || crate.isInfiniteStock || !crate.Object || !crate.Object.IsValid) continue;
            if (crate.ingredientPrefab == rawPrefab) first += crate.currentStock;
            if (crate.ingredientPrefab == secondRawPrefab) second += crate.currentStock;
        }
        return secondRawPrefab ? Mathf.Min(first, second) : first;
    }

    [Header("Cooking Settings")]
    public float cookTime = 5f;
    public float burnTime = 5f;
}
