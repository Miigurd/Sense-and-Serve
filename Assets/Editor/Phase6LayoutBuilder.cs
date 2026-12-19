using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine.AI;
using System.IO;
using Fusion;

public class Phase6LayoutBuilder : EditorWindow
{
    const string DF_TABLE = "Assets/Diner_Furniture/Table_Diner/table.obj";
    const string DF_CHAIR = "Assets/Diner_Furniture/Chair_Diner/chairCushion.obj";
    const string CM_COUNTER = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/MetalTable_01.prefab";

    [MenuItem("SenseAndServe/Build Phase 6 Level Layouts")]
    public static void BuildAllLayouts()
    {
        Debug.Log("[Phase6LayoutBuilder] Starting Level 2 and Level 3 layout customization...");

        BuildLevel2();
        BuildLevel3();

        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("[Phase6LayoutBuilder] Level layouts built successfully! Restored Level 1 as active scene.");
    }

    public static void BuildLevel2()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level2.unity", OpenSceneMode.Single);
        Debug.Log("[Phase6LayoutBuilder] Configuring Level 2 (Bistro)...");

        // 1. Position Dining Tables in Diamond/Alcove Configuration
        MoveTable("DiningTable_1", new Vector3(-3.8f, 0.12f, -3.8f));
        MoveTable("DiningTable_2", new Vector3(-1.6f, 0.12f, -1.8f));
        MoveTable("DiningTable_3", new Vector3( 1.6f, 0.12f, -1.8f));

        // Create DiningTable_4 if it doesn't exist
        var table4 = GameObject.Find("DiningTable_4");
        if (table4 == null)
        {
            table4 = CreateDiningTable("DiningTable_4", new Vector3(3.8f, 0.12f, -3.8f));
        }
        else
        {
            table4.transform.position = new Vector3(3.8f, 0.12f, -3.8f);
        }

        // Update / Add visuals
        UpdateDiningVisuals("Dining_Vis_1", new Vector3(-3.8f, 0f, -3.8f));
        UpdateDiningVisuals("Dining_Vis_2", new Vector3(-1.6f, 0f, -1.8f));
        UpdateDiningVisuals("Dining_Vis_3", new Vector3( 1.6f, 0f, -1.8f));
        UpdateDiningVisuals("Dining_Vis_4", new Vector3( 3.8f, 0f, -3.8f));

        // 2. Add Architectural Bistro Obstacles (Pillars & Planters)
        var obstaclesParent = GameObject.Find("Bistro_Obstacles");
        if (obstaclesParent != null) DestroyImmediate(obstaclesParent);
        obstaclesParent = new GameObject("Bistro_Obstacles");

        CreateObstacle(obstaclesParent, "Center_Pillar", new Vector3(0f, 1.75f, -3.2f), new Vector3(0.9f, 3.5f, 0.9f), Color.gray);
        CreateObstacle(obstaclesParent, "Left_Planter_Divider", new Vector3(-3.2f, 0.5f, -2.5f), new Vector3(1.4f, 1.0f, 0.5f), new Color(0.2f, 0.5f, 0.3f));
        CreateObstacle(obstaclesParent, "Right_Planter_Divider", new Vector3(3.2f, 0.5f, -2.5f), new Vector3(1.4f, 1.0f, 0.5f), new Color(0.2f, 0.5f, 0.3f));

        // 3. Kitchen Galley Layout
        MoveObject("CookingHob_1", new Vector3(-5.8f, 0f, 4.5f));
        MoveObject("CookingHob_3", new Vector3(-4.4f, 0f, 4.5f));
        MoveObject("PrepTable_2", new Vector3(-2.8f, 0f, 4.5f));
        MoveObject("CookingPotStation", new Vector3(-2.8f, 0.41f, 4.5f));

        MoveObject("PrepTable_1", new Vector3(2.8f, 0f, 4.5f));
        MoveObject("CuttingBoardStation", new Vector3(2.8f, 0.41f, 4.5f));
        MoveObject("CookingHob_4", new Vector3(4.4f, 0f, 4.5f));
        MoveObject("CookingHob_2", new Vector3(5.8f, 0f, 4.5f));

        // Move visuals in kitchen to match
        MoveObject("GasStove_Vis_1", new Vector3(-5.1f, 0f, 4.5f));
        MoveObject("GasStove_Vis_2", new Vector3(5.1f, 0f, 4.5f));
        MoveObject("MetalTable_Vis_1", new Vector3(2.8f, 0f, 4.5f));
        MoveObject("MetalTable_Vis_2", new Vector3(-2.8f, 0f, 4.5f));

        // 4. Spawn points
        MoveObject("BlindSpawn", new Vector3(0f, 0f, -5.5f));
        MoveObject("CustomerSpawn", new Vector3(0f, 0f, -8.5f));

        // 5. Bake NavMesh
        BakeNavMesh(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Phase6LayoutBuilder] Level 2 configuration complete and saved!");
    }

    public static void BuildLevel3()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level3.unity", OpenSceneMode.Single);
        Debug.Log("[Phase6LayoutBuilder] Configuring Level 3 (Grand Banquet Restaurant)...");

        // 1. Position 5 Banquet Dining Tables (U-Shape Grand Dining)
        MoveTable("DiningTable_1", new Vector3(-4.6f, 0.12f, -1.8f));
        MoveTable("DiningTable_2", new Vector3( 4.6f, 0.12f, -1.8f));
        MoveTable("DiningTable_3", new Vector3( 0.0f, 0.12f, -2.6f));

        var table4 = GameObject.Find("DiningTable_4");
        if (table4 == null) table4 = CreateDiningTable("DiningTable_4", new Vector3(-3.5f, 0.12f, -5.2f));
        else table4.transform.position = new Vector3(-3.5f, 0.12f, -5.2f);

        var table5 = GameObject.Find("DiningTable_5");
        if (table5 == null) table5 = CreateDiningTable("DiningTable_5", new Vector3( 3.5f, 0.12f, -5.2f));
        else table5.transform.position = new Vector3( 3.5f, 0.12f, -5.2f);

        // Update visuals
        UpdateDiningVisuals("Dining_Vis_1", new Vector3(-4.6f, 0f, -1.8f));
        UpdateDiningVisuals("Dining_Vis_2", new Vector3( 4.6f, 0f, -1.8f));
        UpdateDiningVisuals("Dining_Vis_3", new Vector3( 0.0f, 0f, -2.6f));
        UpdateDiningVisuals("Dining_Vis_4", new Vector3(-3.5f, 0f, -5.2f));
        UpdateDiningVisuals("Dining_Vis_5", new Vector3( 3.5f, 0f, -5.2f));

        // 2. Add Grand Architectural Centerpiece Columns (Divides room into Left and Right wings)
        var obstaclesParent = GameObject.Find("Grand_Obstacles");
        if (obstaclesParent != null) DestroyImmediate(obstaclesParent);
        obstaclesParent = new GameObject("Grand_Obstacles");

        CreateObstacle(obstaclesParent, "Grand_Left_Column", new Vector3(-1.8f, 1.75f, -4.0f), new Vector3(1.1f, 3.5f, 1.1f), new Color(0.85f, 0.85f, 0.8f));
        CreateObstacle(obstaclesParent, "Grand_Right_Column", new Vector3(1.8f, 1.75f, -4.0f), new Vector3(1.1f, 3.5f, 1.1f), new Color(0.85f, 0.85f, 0.8f));

        // 3. Executive Kitchen Stations
        MoveObject("CookingHob_1", new Vector3(-5.2f, 0f, 4.5f));
        MoveObject("CookingHob_3", new Vector3(-3.8f, 0f, 4.5f));
        MoveObject("PrepTable_1", new Vector3(-2.2f, 0f, 4.5f));
        MoveObject("CuttingBoardStation", new Vector3(-2.2f, 0.41f, 4.5f));

        MoveObject("PrepTable_2", new Vector3(1.2f, 0f, 4.5f));
        MoveObject("CookingPotStation", new Vector3(1.2f, 0.41f, 4.5f));
        MoveObject("CookingHob_2", new Vector3(3.2f, 0f, 4.5f));
        MoveObject("CookingHob_4", new Vector3(4.8f, 0f, 4.5f));

        // 4. Spawn points
        MoveObject("BlindSpawn", new Vector3(0f, 0f, -6.8f));
        MoveObject("CustomerSpawn", new Vector3(0f, 0f, -8.5f));

        // 5. Bake NavMesh
        BakeNavMesh(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Phase6LayoutBuilder] Level 3 configuration complete and saved!");
    }

    private static void MoveTable(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (go != null)
        {
            go.transform.position = pos;
            EnsureTableSetup(go);
        }
    }

    private static void MoveObject(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (go != null)
        {
            go.transform.position = pos;
        }
    }

    private static GameObject CreateDiningTable(string name, Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(1.5f, 0.8f, 1.5f);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        EnsureTableSetup(go);
        return go;
    }

    private static void EnsureTableSetup(GameObject go)
    {
        var table = go.GetComponent<Table>();
        if (table == null) table = go.AddComponent<Table>();

        var netObj = go.GetComponent<NetworkObject>();
        if (netObj == null) netObj = go.AddComponent<NetworkObject>();

        var ringer = go.GetComponent<Ringer>();
        if (ringer == null) ringer = go.AddComponent<Ringer>();

        // Ensure ItemAnchor
        var anchor = go.transform.Find("ItemAnchor_Gen");
        if (anchor == null)
        {
            var aGo = new GameObject("ItemAnchor_Gen");
            aGo.transform.SetParent(go.transform);
            aGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            anchor = aGo.transform;
        }

        // Ensure SeatPosition (facing south side)
        var seat = go.transform.Find("SeatPosition");
        if (seat == null)
        {
            var sGo = new GameObject("SeatPosition");
            sGo.transform.SetParent(go.transform);
            sGo.transform.localPosition = new Vector3(0f, -go.transform.position.y / Mathf.Max(0.1f, go.transform.localScale.y), -1.2f);
            seat = sGo.transform;
        }

        table.itemAnchor = anchor;
        table.seatPosition = seat;
        EditorUtility.SetDirty(table);
    }

    private static void UpdateDiningVisuals(string visName, Vector3 tablePos)
    {
        var dinVisRoot = GameObject.Find("DiningVisuals");
        if (dinVisRoot == null)
        {
            var gen = GameObject.Find("Level1_Generated");
            if (gen != null)
            {
                var din = gen.transform.Find("DiningVisuals");
                if (din != null) dinVisRoot = din.gameObject;
            }
        }
        if (dinVisRoot == null) dinVisRoot = new GameObject("DiningVisuals");

        var tableVis = dinVisRoot.transform.Find(visName + "_Table");
        if (tableVis == null)
        {
            var tGo = PlaceVisual(dinVisRoot, DF_TABLE, tablePos, visName + "_Table", 2.5f);
        }
        else
        {
            tableVis.position = tablePos;
        }

        var chairVis = dinVisRoot.transform.Find(visName + "_Chair");
        Vector3 chairPos = tablePos + new Vector3(0, 0, -1.3f);
        if (chairVis == null)
        {
            var cGo = PlaceVisual(dinVisRoot, DF_CHAIR, chairPos, visName + "_Chair", 1.1f);
        }
        else
        {
            chairVis.position = chairPos;
        }
    }

    private static GameObject PlaceVisual(GameObject parent, string assetPath, Vector3 pos, string name, float targetWidth)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (!prefab) return null;

        var go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (!go) return null;
        go.name = name;
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;

        var renderers = go.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float currentWidth = Mathf.Max(b.size.x, b.size.z);
            if (currentWidth > 0.01f)
            {
                float scale = targetWidth / currentWidth;
                go.transform.localScale = new Vector3(scale, scale, scale);
            }
        }

        foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
        return go;
    }

    private static void CreateObstacle(GameObject parent, string name, Vector3 pos, Vector3 scale, Color col)
    {
        var obs = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obs.name = name;
        obs.transform.SetParent(parent.transform);
        obs.transform.position = pos;
        obs.transform.localScale = scale;

        var mr = obs.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = col;
            mr.sharedMaterial = mat;
        }
    }

    private static void BakeNavMesh(UnityEngine.SceneManagement.Scene scene)
    {
        var surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface != null)
        {
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Debug.Log($"[Phase6LayoutBuilder] Re-baked NavMesh for {scene.name}.");
        }
    }
}
