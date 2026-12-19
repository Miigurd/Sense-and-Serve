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
    public GameObject cookedPrefab;
    public GameObject platedPrefab;

    [Header("Cooking Settings")]
    public float cookTime = 5f;
    public float burnTime = 5f;
}
