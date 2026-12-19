using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using Fusion;

public class Phase1FoodBuilder : EditorWindow
{
    [MenuItem("SenseAndServe/Build Phase 1 Food Assets")]
    public static void BuildPhase1Assets()
    {
        Debug.Log("Starting Phase 1 Food Asset Generation...");

        EnsureDirectories();

        // 1. Load base prefabs to clone
        GameObject baseRaw = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Raw/BeefStrips.prefab");
        GameObject baseCooked = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Cooked/CookedBeefTapa.prefab");
        GameObject basePlated = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Plated/PlatedBeefTapa.prefab");
        GameObject burntAsh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/BurntAsh.prefab");

        // Materials
        Material rawMeatMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RawMeat.mat");
        Material yellowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Yellow.mat");
        Material redMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Red.mat");
        Material tapaMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Tapa.mat");
        Material greenMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Green.mat");

        // Sprites
        Sprite tapaSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Beef_Tapa/Cooked_Tapa.png");
        Sprite lumpiaSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Lumpia/Lumpia_Cooked.png");
        Sprite tocinoSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Tocino/Cooked_Tocino.png");
        Sprite adoboSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Chicken_Adobo/Cooked_Chicken_Adobo.png");
        Sprite sinigangSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Pork_Sinigang/Cooked_Sinigang.png");
        Sprite pancitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Pancit/Cooked_Pancit.png");

        // 2. Build Prefabs for Chicken Adobo
        GameObject rawChicken = CreateFoodPrefab("RawChicken", "Assets/Prefabs/Food/Raw/RawChicken.prefab", baseRaw, yellowMat, "Raw Chicken");
        GameObject cookedAdobo = CreateFoodPrefab("CookedAdobo", "Assets/Prefabs/Food/Cooked/CookedAdobo.prefab", baseCooked, tapaMat, "Cooked Chicken Adobo");
        GameObject platedAdobo = CreatePlatedPrefab("PlatedAdobo", "Assets/Prefabs/Food/Plated/PlatedAdobo.prefab", basePlated, tapaMat, "Plated Chicken Adobo");
        LinkPrefabChain(rawChicken, cookedAdobo, platedAdobo, burntAsh);

        // 3. Build Prefabs for Pork Sinigang
        GameObject rawPorkChunks = CreateFoodPrefab("PorkChunks", "Assets/Prefabs/Food/Raw/PorkChunks.prefab", baseRaw, rawMeatMat, "Pork Chunks");
        GameObject cookedSinigang = CreateFoodPrefab("CookedSinigang", "Assets/Prefabs/Food/Cooked/CookedSinigang.prefab", baseCooked, redMat, "Cooked Pork Sinigang");
        GameObject platedSinigang = CreatePlatedPrefab("PlatedSinigang", "Assets/Prefabs/Food/Plated/PlatedSinigang.prefab", basePlated, redMat, "Plated Pork Sinigang");
        LinkPrefabChain(rawPorkChunks, cookedSinigang, platedSinigang, burntAsh);

        // 4. Build Prefabs for Pancit
        GameObject rawNoodles = CreateFoodPrefab("PancitNoodles", "Assets/Prefabs/Food/Raw/PancitNoodles.prefab", baseRaw, yellowMat, "Pancit Noodles");
        GameObject cookedPancit = CreateFoodPrefab("CookedPancit", "Assets/Prefabs/Food/Cooked/CookedPancit.prefab", baseCooked, greenMat, "Cooked Pancit");
        GameObject platedPancit = CreatePlatedPrefab("PlatedPancit", "Assets/Prefabs/Food/Plated/PlatedPancit.prefab", basePlated, greenMat, "Plated Pancit");
        LinkPrefabChain(rawNoodles, cookedPancit, platedPancit, burntAsh);

        // Tag all with FusionPrefab label
        TagFusionPrefab("Assets/Prefabs/Food/Raw/RawChicken.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Cooked/CookedAdobo.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Plated/PlatedAdobo.prefab");

        TagFusionPrefab("Assets/Prefabs/Food/Raw/PorkChunks.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Cooked/CookedSinigang.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Plated/PlatedSinigang.prefab");

        TagFusionPrefab("Assets/Prefabs/Food/Raw/PancitNoodles.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Cooked/CookedPancit.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Plated/PlatedPancit.prefab");

        // 5. Create RecipeData ScriptableObjects
        List<RecipeData> allRecipes = new List<RecipeData>();

        allRecipes.Add(GetOrCreateRecipe("Beef Tapa", "Beef Tapa", 40, tapaSprite,
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Raw/BeefStrips.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Cooked/CookedBeefTapa.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Plated/PlatedBeefTapa.prefab"), 5f, 5f));

        allRecipes.Add(GetOrCreateRecipe("Lumpia", "Lumpia", 15, lumpiaSprite,
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Raw/GroundMeat.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Cooked/CookedLumpia.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Plated/PlatedLumpia.prefab"), 4f, 4f));

        allRecipes.Add(GetOrCreateRecipe("Tocino", "Tocino", 25, tocinoSprite,
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Raw/PorkSlices.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Cooked/CookedTocino.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Plated/PlatedTocino.prefab"), 5f, 5f));

        allRecipes.Add(GetOrCreateRecipe("Chicken Adobo", "Chicken Adobo", 50, adoboSprite,
            rawChicken, cookedAdobo, platedAdobo, 6f, 5f));

        allRecipes.Add(GetOrCreateRecipe("Pork Sinigang", "Pork Sinigang", 60, sinigangSprite,
            rawPorkChunks, cookedSinigang, platedSinigang, 7f, 5f));

        allRecipes.Add(GetOrCreateRecipe("Pancit", "Pancit", 35, pancitSprite,
            rawNoodles, cookedPancit, platedPancit, 5f, 4f));

        // 6. Create / Update RecipeDatabase.asset in Resources
        string dbPath = "Assets/Resources/RecipeDatabase.asset";
        RecipeDatabase db = AssetDatabase.LoadAssetAtPath<RecipeDatabase>(dbPath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<RecipeDatabase>();
            AssetDatabase.CreateAsset(db, dbPath);
        }
        db.recipes = allRecipes;
        EditorUtility.SetDirty(db);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Phase 1 Food Asset Generation Completed! Total Recipes in Database: {db.recipes.Count}");
    }

    private static void EnsureDirectories()
    {
        if (!Directory.Exists("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");
        if (!Directory.Exists("Assets/Resources/Recipes")) Directory.CreateDirectory("Assets/Resources/Recipes");
        if (!Directory.Exists("Assets/Prefabs/Food/Raw")) Directory.CreateDirectory("Assets/Prefabs/Food/Raw");
        if (!Directory.Exists("Assets/Prefabs/Food/Cooked")) Directory.CreateDirectory("Assets/Prefabs/Food/Cooked");
        if (!Directory.Exists("Assets/Prefabs/Food/Plated")) Directory.CreateDirectory("Assets/Prefabs/Food/Plated");
    }

    private static GameObject CreateFoodPrefab(string objName, string savePath, GameObject template, Material mat, string itemName)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(template) as GameObject;
        instance.name = objName;

        MeshRenderer mr = instance.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        HoldableItem holdable = instance.GetComponent<HoldableItem>();
        if (holdable != null)
        {
            holdable.itemName = itemName;
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, savePath);
        DestroyImmediate(instance);
        return savedPrefab;
    }

    private static GameObject CreatePlatedPrefab(string objName, string savePath, GameObject template, Material foodMat, string itemName)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(template) as GameObject;
        instance.name = objName;

        HoldableItem holdable = instance.GetComponent<HoldableItem>();
        if (holdable != null)
        {
            holdable.itemName = itemName;
        }

        // Apply food material to the food child (second child)
        if (instance.transform.childCount >= 2)
        {
            Transform foodChild = instance.transform.GetChild(1);
            MeshRenderer mr = foodChild.GetComponent<MeshRenderer>();
            if (mr != null && foodMat != null) mr.sharedMaterial = foodMat;
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, savePath);
        DestroyImmediate(instance);
        return savedPrefab;
    }

    private static void LinkPrefabChain(GameObject raw, GameObject cooked, GameObject plated, GameObject burnt)
    {
        if (raw != null)
        {
            HoldableItem rawHoldable = raw.GetComponent<HoldableItem>();
            if (rawHoldable != null)
            {
                rawHoldable.cookedPrefab = cooked;
                rawHoldable.burntPrefab = burnt;
                rawHoldable.platedPrefab = null;
                EditorUtility.SetDirty(raw);
            }
        }

        if (cooked != null)
        {
            HoldableItem cookedHoldable = cooked.GetComponent<HoldableItem>();
            if (cookedHoldable != null)
            {
                cookedHoldable.cookedPrefab = null;
                cookedHoldable.burntPrefab = burnt;
                cookedHoldable.platedPrefab = plated;
                EditorUtility.SetDirty(cooked);
            }
        }
    }

    private static void TagFusionPrefab(string assetPath)
    {
        GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (obj != null)
        {
            AssetDatabase.SetLabels(obj, new string[] { "FusionPrefab" });
        }
    }

    private static RecipeData GetOrCreateRecipe(string idName, string displayName, int price, Sprite sprite,
        GameObject raw, GameObject cooked, GameObject plated, float cookTime, float burnTime)
    {
        string path = $"Assets/Resources/Recipes/{idName.Replace(" ", "")}_Recipe.asset";
        RecipeData recipe = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<RecipeData>();
            AssetDatabase.CreateAsset(recipe, path);
        }

        recipe.recipeName = idName;
        recipe.displayName = displayName;
        recipe.price = price;
        recipe.dishSprite = sprite;
        recipe.rawPrefab = raw;
        recipe.cookedPrefab = cooked;
        recipe.platedPrefab = plated;
        recipe.cookTime = cookTime;
        recipe.burnTime = burnTime;

        EditorUtility.SetDirty(recipe);
        return recipe;
    }
}
