using UnityEngine;
using UnityEditor;
using System.IO;
using Fusion;

public class Phase2PrepStationBuilder : EditorWindow
{
    [MenuItem("SenseAndServe/Build Phase 2 Prep & Cooking Assets")]
    public static void BuildPhase2Assets()
    {
        Debug.Log("Starting Phase 2 Prep & Cooking Station Asset Generation...");

        EnsureDirectories();

        // Base prefabs to clone properties and Network components from
        GameObject baseRaw = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Raw/BeefStrips.prefab");
        GameObject basePlated = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Plated/PlatedBeefTapa.prefab");
        GameObject burntAsh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/BurntAsh.prefab");

        // Materials
        Material yellowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Yellow.mat");
        Material redMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Red.mat");
        Material greenMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Green.mat");
        Material rawMeatMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RawMeat.mat");

        // 1. Create Chopped Ingredient Prefabs First
        GameObject choppedGarlic = CreateChoppedPrefab("ChoppedGarlic", "Assets/Prefabs/Food/Raw/ChoppedGarlic.prefab", baseRaw, yellowMat, "Chopped Garlic", new Vector3(0.06f, 0.03f, 0.06f));
        GameObject cutCarrot = CreateChoppedPrefab("CutCarrot", "Assets/Prefabs/Food/Raw/CutCarrot.prefab", baseRaw, yellowMat, "Cut Carrot", new Vector3(0.08f, 0.03f, 0.08f));
        GameObject choppedTomato = CreateChoppedPrefab("ChoppedTomato", "Assets/Prefabs/Food/Raw/ChoppedTomato.prefab", baseRaw, redMat, "Chopped Tomato", new Vector3(0.08f, 0.04f, 0.08f));

        // 2. Create Raw Ingredients that chop into the above
        GameObject rawGarlic = CreateRawChoppablePrefab("RawGarlic", "Assets/Prefabs/Food/Raw/RawGarlic.prefab", baseRaw, yellowMat, "Raw Garlic", choppedGarlic, 3, new Vector3(0.12f, 0.12f, 0.12f));
        GameObject rawCarrot = CreateRawChoppablePrefab("RawCarrot", "Assets/Prefabs/Food/Raw/RawCarrot.prefab", baseRaw, yellowMat, "Raw Carrot", cutCarrot, 3, new Vector3(0.08f, 0.08f, 0.25f));
        GameObject rawTomato = CreateRawChoppablePrefab("RawTomato", "Assets/Prefabs/Food/Raw/RawTomato.prefab", baseRaw, redMat, "Raw Tomato", choppedTomato, 3, new Vector3(0.14f, 0.14f, 0.14f));

        TagFusionPrefab("Assets/Prefabs/Food/Raw/ChoppedGarlic.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Raw/CutCarrot.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Raw/ChoppedTomato.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Raw/RawGarlic.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Raw/RawCarrot.prefab");
        TagFusionPrefab("Assets/Prefabs/Food/Raw/RawTomato.prefab");

        // 3. Create CuttingBoard Prefab
        GameObject cuttingBoardPrefab = CreateCuttingBoardPrefab();
        TagFusionPrefab("Assets/Prefabs/Kitchen/CuttingBoardStation.prefab");

        // 4. Create CookingPot Prefab
        GameObject cookingPotPrefab = CreateCookingPotPrefab(burntAsh);
        TagFusionPrefab("Assets/Prefabs/Kitchen/CookingPotStation.prefab");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Reimport Fusion config so all new prefabs are registered
        AssetDatabase.ImportAsset("Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion", ImportAssetOptions.ForceUpdate);

        Debug.Log("Phase 2 Prep & Cooking Station Asset Generation Completed Successfully!");
    }

    private static void EnsureDirectories()
    {
        if (!Directory.Exists("Assets/Prefabs/Kitchen")) Directory.CreateDirectory("Assets/Prefabs/Kitchen");
        if (!Directory.Exists("Assets/Prefabs/Food/Raw")) Directory.CreateDirectory("Assets/Prefabs/Food/Raw");
    }

    private static GameObject CreateChoppedPrefab(string objName, string path, GameObject template, Material mat, string itemName, Vector3 scale)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(template) as GameObject;
        instance.name = objName;
        instance.transform.localScale = scale;

        MeshRenderer mr = instance.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        HoldableItem holdable = instance.GetComponent<HoldableItem>();
        if (holdable != null)
        {
            holdable.itemName = itemName;
            holdable.choppedPrefab = null;
            holdable.cookedPrefab = null;
            holdable.burntPrefab = null;
            holdable.platedPrefab = null;
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
        DestroyImmediate(instance);
        return saved;
    }

    private static GameObject CreateRawChoppablePrefab(string objName, string path, GameObject template, Material mat, string itemName, GameObject choppedTarget, int chops, Vector3 scale)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(template) as GameObject;
        instance.name = objName;
        instance.transform.localScale = scale;

        MeshRenderer mr = instance.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        HoldableItem holdable = instance.GetComponent<HoldableItem>();
        if (holdable != null)
        {
            holdable.itemName = itemName;
            holdable.choppedPrefab = choppedTarget;
            holdable.chopsRequired = chops;
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
        DestroyImmediate(instance);
        return saved;
    }

    private static GameObject CreateCuttingBoardPrefab()
    {
        string path = "Assets/Prefabs/Kitchen/CuttingBoardStation.prefab";

        // Create root GameObject
        GameObject root = new GameObject("CuttingBoardStation");

        // Add Box Collider for interaction detection
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(1.2f, 1f, 1.2f);
        col.center = new Vector3(0, 0.5f, 0);

        // Add Network Object & Network Transform
        NetworkObject netObj = root.AddComponent<NetworkObject>();
        NetworkTransform netTrans = root.AddComponent<NetworkTransform>();

        // Add Visual Board model
        GameObject boardModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/CuttingBoard_01.prefab");
        if (boardModel != null)
        {
            GameObject visual = PrefabUtility.InstantiatePrefab(boardModel) as GameObject;
            visual.name = "BoardVisual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0, 0.9f, 0);
            visual.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        }
        else
        {
            // Fallback primitive
            GameObject boardVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardVisual.name = "BoardVisual";
            boardVisual.transform.SetParent(root.transform, false);
            boardVisual.transform.localPosition = new Vector3(0, 0.9f, 0);
            boardVisual.transform.localScale = new Vector3(0.6f, 0.05f, 0.4f);
            DestroyImmediate(boardVisual.GetComponent<Collider>());
        }

        // Add Knife visual
        GameObject knifeModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Model/Knife_01.fbx");
        Transform knifeTransform = null;
        if (knifeModel != null)
        {
            GameObject knife = PrefabUtility.InstantiatePrefab(knifeModel) as GameObject;
            knife.name = "KnifeVisual";
            knife.transform.SetParent(root.transform, false);
            knife.transform.localPosition = new Vector3(0.35f, 0.95f, 0);
            knife.transform.localRotation = Quaternion.Euler(-90, 0, 90);
            knife.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            knifeTransform = knife.transform;
        }

        // Add Item Anchor
        GameObject anchorGo = new GameObject("ItemAnchor");
        anchorGo.transform.SetParent(root.transform, false);
        anchorGo.transform.localPosition = new Vector3(0, 0.95f, 0);

        // Add CuttingBoard component
        CuttingBoard cb = root.AddComponent<CuttingBoard>();
        cb.itemAnchor = anchorGo.transform;
        cb.knifeTransform = knifeTransform;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        DestroyImmediate(root);
        return saved;
    }

    private static GameObject CreateCookingPotPrefab(GameObject burntAsh)
    {
        string path = "Assets/Prefabs/Kitchen/CookingPotStation.prefab";

        GameObject root = new GameObject("CookingPotStation");

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(1.2f, 1.2f, 1.2f);
        col.center = new Vector3(0, 0.6f, 0);

        NetworkObject netObj = root.AddComponent<NetworkObject>();
        NetworkTransform netTrans = root.AddComponent<NetworkTransform>();

        // Visual Pot
        GameObject potModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Pot_01.prefab");
        if (potModel != null)
        {
            GameObject visual = PrefabUtility.InstantiatePrefab(potModel) as GameObject;
            visual.name = "PotVisual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0, 0.9f, 0);
            visual.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
        }
        else
        {
            GameObject potVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            potVisual.name = "PotVisual";
            potVisual.transform.SetParent(root.transform, false);
            potVisual.transform.localPosition = new Vector3(0, 0.9f, 0);
            potVisual.transform.localScale = new Vector3(0.4f, 0.25f, 0.4f);
            DestroyImmediate(potVisual.GetComponent<Collider>());
        }

        // Item Anchor
        GameObject anchorGo = new GameObject("ItemAnchor");
        anchorGo.transform.SetParent(root.transform, false);
        anchorGo.transform.localPosition = new Vector3(0, 1.05f, 0);

        CookingPot pot = root.AddComponent<CookingPot>();
        pot.itemAnchor = anchorGo.transform;
        pot.burntAshPrefab = burntAsh;
        pot.timeToCook = 6f;
        pot.timeToBurn = 6f;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        DestroyImmediate(root);
        return saved;
    }

    private static void TagFusionPrefab(string assetPath)
    {
        GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (obj != null)
        {
            AssetDatabase.SetLabels(obj, new string[] { "FusionPrefab" });
            EditorUtility.SetDirty(obj);
        }
    }
}
