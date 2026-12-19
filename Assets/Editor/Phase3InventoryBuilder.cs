using UnityEngine;
using UnityEditor;
using System.IO;
using Fusion;
using TMPro;

public class Phase3InventoryBuilder : EditorWindow
{
    [MenuItem("SenseAndServe/Build Phase 3 Inventory & Restock Assets")]
    public static void BuildPhase3Assets()
    {
        Debug.Log("Starting Phase 3 Inventory & Restock Asset Generation...");

        EnsureDirectories();

        // 1. Create Restock Box Prefab
        GameObject restockBox = CreateRestockBoxPrefab();
        TagFusionPrefab("Assets/Prefabs/Kitchen/RestockBox.prefab");

        // 2. Create Restock Station Prefab
        GameObject restockStation = CreateRestockStationPrefab(restockBox);
        TagFusionPrefab("Assets/Prefabs/Kitchen/RestockStation.prefab");

        // 3. Configure Level 1 Crates and Place Restock Station
        ConfigureLevel1CratesAndStation(restockStation);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Reimport Fusion config so the new prefabs are registered in the prefab table
        AssetDatabase.ImportAsset("Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion", ImportAssetOptions.ForceUpdate);

        Debug.Log("Phase 3 Inventory & Restock Asset Generation Completed Successfully!");
    }

    private static void EnsureDirectories()
    {
        if (!Directory.Exists("Assets/Prefabs/Kitchen")) Directory.CreateDirectory("Assets/Prefabs/Kitchen");
    }

    private static GameObject CreateRestockBoxPrefab()
    {
        string path = "Assets/Prefabs/Kitchen/RestockBox.prefab";

        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "RestockBox";
        root.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);

        // Apply crate material if available
        Material crateMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Examples & Extras/Materials/Small Crate_diffuse.mat") ??
                            AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Tapa.mat");
        if (crateMat != null)
        {
            root.GetComponent<MeshRenderer>().sharedMaterial = crateMat;
        }

        // Add HoldableItem
        HoldableItem holdable = root.AddComponent<HoldableItem>();
        holdable.itemName = "Restock Box";
        holdable.isRestockBox = true;

        // Add Fusion components
        NetworkObject netObj = root.AddComponent<NetworkObject>();
        NetworkTransform netTrans = root.AddComponent<NetworkTransform>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        DestroyImmediate(root);
        return saved;
    }

    private static GameObject CreateRestockStationPrefab(GameObject restockBoxPrefab)
    {
        string path = "Assets/Prefabs/Kitchen/RestockStation.prefab";

        GameObject root = new GameObject("RestockStation");

        // Interaction Collider
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(1.2f, 1.2f, 1.2f);
        col.center = new Vector3(0, 0.6f, 0);

        // Fusion components
        NetworkObject netObj = root.AddComponent<NetworkObject>();
        NetworkTransform netTrans = root.AddComponent<NetworkTransform>();

        // Visual Stand
        GameObject stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stand.name = "StandVisual";
        stand.transform.SetParent(root.transform, false);
        stand.transform.localPosition = new Vector3(0, 0.45f, 0);
        stand.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
        DestroyImmediate(stand.GetComponent<Collider>());

        Material standMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Blue.mat");
        if (standMat != null) stand.GetComponent<MeshRenderer>().sharedMaterial = standMat;

        // Delivery Point
        GameObject deliveryGo = new GameObject("DeliveryPoint");
        deliveryGo.transform.SetParent(root.transform, false);
        deliveryGo.transform.localPosition = new Vector3(0, 1.05f, 0);

        // World-Space Canvas Indicator
        GameObject canvasGo = new GameObject("StationCanvas");
        canvasGo.transform.SetParent(root.transform, false);
        canvasGo.transform.localPosition = new Vector3(0, 1.4f, 0);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.AddComponent<BillboardUI>();

        RectTransform rect = canvasGo.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(200, 50);
        rect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(canvasGo.transform, false);
        TextMeshProUGUI tmpText = textGo.AddComponent<TextMeshProUGUI>();
        tmpText.alignment = TextAlignmentOptions.Center;
        tmpText.fontSize = 20;
        tmpText.fontStyle = FontStyles.Bold;
        tmpText.color = new Color(0.2f, 0.9f, 1f);
        tmpText.text = "SUPPLY STATION ($20)\n[Space] Order Box";

        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        // RestockStation component
        RestockStation station = root.AddComponent<RestockStation>();
        station.orderCost = 20;
        station.restockBoxPrefab = restockBoxPrefab;
        station.deliveryPoint = deliveryGo.transform;
        station.stationText = tmpText;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        DestroyImmediate(root);
        return saved;
    }

    private static void ConfigureLevel1CratesAndStation(GameObject restockStationPrefab)
    {
        // Find existing crates in active scene
        MonoBehaviour[] allScripts = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        Vector3 lastCratePos = Vector3.zero;

        foreach (var mb in allScripts)
        {
            if (mb != null && mb.GetType().Name == "IngredientCrate")
            {
                lastCratePos = mb.transform.position;
                SerializedObject so = new SerializedObject(mb);

                SerializedProperty maxStockProp = so.FindProperty("_maxStock");
                if (maxStockProp == null) maxStockProp = so.FindProperty("maxStock");

                SerializedProperty infiniteProp = so.FindProperty("isInfiniteStock");

                // Empty Plates crate gets infinite or high stock
                if (mb.name.Contains("Plate"))
                {
                    if (infiniteProp != null) infiniteProp.boolValue = true;
                }
                else
                {
                    if (maxStockProp != null) maxStockProp.intValue = 8;
                    if (infiniteProp != null) infiniteProp.boolValue = false;
                }

                so.ApplyModifiedProperties();

                // Ensure CrateInventoryUI is present
                CrateInventoryUI ui = mb.GetComponent<CrateInventoryUI>();
                if (ui == null)
                {
                    ui = mb.gameObject.AddComponent<CrateInventoryUI>();
                    ui.offset = new Vector3(0, 1.1f, 0);
                }

                EditorUtility.SetDirty(mb.gameObject);
            }
        }

        // Place Restock Station near the crates in Level 1 if not already present
        if (GameObject.Find("RestockStation") == null && restockStationPrefab != null)
        {
            GameObject stationInstance = PrefabUtility.InstantiatePrefab(restockStationPrefab) as GameObject;
            stationInstance.name = "RestockStation";
            // Position it right next to the crates along the supply wall
            stationInstance.transform.position = lastCratePos + new Vector3(1.4f, 0, 0);
            EditorUtility.SetDirty(stationInstance);
            Debug.Log($"Placed RestockStation in Level 1 at: {stationInstance.transform.position}");
        }

        // Save current scene
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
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
