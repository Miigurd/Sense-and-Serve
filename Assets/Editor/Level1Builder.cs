using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using Fusion;

/// <summary>
/// Idempotent editor script that builds the Level 1 diner layout for Sense And Serve.
/// Run via: Tools > Sense And Serve > Build Level 1
/// Re-running clears "Level1_Generated" and all "_Gen" children, then rebuilds.
/// </summary>
public static class Level1Builder
{
    // ======================== ROOM DIMENSIONS ========================
    const float SCALE_MULT = 2.5f;
    const float ROOM_W = 14f;          // X-axis total width
    const float ROOM_D = 18f;          // Z-axis total depth
    const float WALL_H = 3.5f;         // wall height
    const float WALL_T = 0.3f;         // wall thickness
    const float DOOR_W = 3f;           // entrance door width

    // Room centered at origin: X ∈ [-7,+7], Z ∈ [-9,+9]
    static float HalfW => ROOM_W / 2f;
    static float HalfD => ROOM_D / 2f;

    // ======================== ZONE Z-COORDINATES ========================
    const float CRATE_Z   = 7f;        // back wall crate row
    const float COOK_Z    = 4.5f;      // hobs & prep row
    const float COUNTER_Z = 2f;        // counter divider line
    const float TABLE_Z   = -3f;       // dining tables
    const float ENTER_Z   = -8.5f;     // entrance / customer spawn

    // ======================== OBJECT POSITIONS ========================
    // Kitchen — hobs and prep tables
    static readonly Vector3 POS_HOB1  = new(-4f,   0f, COOK_Z);
    static readonly Vector3 POS_HOB2  = new( 4f,   0f, COOK_Z);
    static readonly Vector3 POS_PREP1 = new(-1.3f, 0f, COOK_Z);
    static readonly Vector3 POS_PREP2 = new( 1.3f, 0f, COOK_Z);

    // Kitchen — crates (back row)
    static readonly Vector3 POS_CRATE_MEAT   = new(-5f,   0f, CRATE_Z);
    static readonly Vector3 POS_CRATE_BREAD  = new(-1.7f, 0f, CRATE_Z);
    static readonly Vector3 POS_CRATE_VEGGIE = new( 1.7f, 0f, CRATE_Z);
    static readonly Vector3 POS_CRATE_PLATES = new( 5f,   0f, CRATE_Z);

    // Dining — tables
    static readonly Vector3 POS_TABLE1 = new(-4f, 0f, TABLE_Z);
    static readonly Vector3 POS_TABLE2 = new( 0f, 0f, TABLE_Z);
    static readonly Vector3 POS_TABLE3 = new( 4f, 0f, TABLE_Z);   // new table

    // Order window & customer stand point
    static readonly Vector3 POS_ORDER_WINDOW     = new(0f, 0f, COUNTER_Z);
    static readonly Vector3 LOCAL_CUST_STAND      = new(0f, 0f, -1.8f);

    // Spawn points
    static readonly Vector3 POS_BLIND_SPAWN    = new( 0f, 0f, -5f);
    static readonly Vector3 POS_DEAF_SPAWN     = new( 0f, 0f,  5.5f);
    static readonly Vector3 POS_MUTE_SPAWN     = new( 6f, 0f,  COUNTER_Z);
    static readonly Vector3 POS_CUSTOMER_SPAWN = new( 0f, 0f,  ENTER_Z);

    // Manager station
    static readonly Vector3 POS_PANEL = new(6f, 0.9f, COUNTER_Z + 1f);
    const float BTN_SIZE    = 0.35f;
    const float BTN_SPACE   = 0.45f;

    // Heights
    const float ANCHOR_Y_COUNTER = 0.95f; // item anchor Y for counters/hobs
    const float ANCHOR_Y_TABLE   = 0.85f; // item anchor Y for dining tables
    const float ANCHOR_Y_CRATE   = 0.55f; // item anchor Y for crates

    // ======================== ASSET PATHS ========================
    const string CM   = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/";
    const string CM_COUNTER      = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/MetalTable_01.prefab";
    const string DF   = "Assets/Diner_Furniture/";
    const string FOOD = "Assets/Prefabs/Food/";
    const string VFX  = "Assets/Prefabs/VFX/";
    const string CHARS = "Assets/Prefabs/Characters/";

    // CuteMagic prefabs we use
    const string CM_FLOOR      = CM + "Floor_01a.prefab";
    const string CM_WALL       = CM + "Wall_01a.prefab";
    const string CM_GASSTOVE   = CM + "GasStove_01.prefab";
    const string CM_METALTABLE = CM + "MetalTable_01.prefab";
    const string CM_CENTERTABLE= CM + "CenterTable_01.prefab";
    const string CM_FRIDGE     = CM + "Refrigerator_01.prefab";
    const string CM_RANGEHOOD  = CM + "RangeHood_01.prefab";
    const string CM_TRASHCAN   = CM + "TrashCan_01a.prefab";
    const string CM_WALLSHELF  = CM + "WallShelf_01a.prefab";
    const string CM_FOODCONT   = CM + "FoodContainer_01.prefab";
    const string CM_DISHRACK   = CM + "DishRackShelf_01a.prefab";
    const string CM_HANGTRACK  = CM + "HangingRack_01a.prefab";
    const string CM_POT        = CM + "Pot_01.prefab";

    // Diner furniture
    const string DF_TABLE = DF + "Table_Diner/table.obj";
    const string DF_CHAIR = DF + "Chair_Diner/chairCushion.obj";
    const string DF_STOOL = DF + "Stool_Bar/stoolBarSquare.obj";

    // Ingredient prefabs
    const string PREFAB_BEEFSTRIPS  = FOOD + "Raw/BeefStrips.prefab";
    const string PREFAB_GROUNDMEAT  = FOOD + "Raw/GroundMeat.prefab";
    const string PREFAB_PORKSLICES  = FOOD + "Raw/PorkSlices.prefab";
    const string PREFAB_EMPTYPLATE  = FOOD + "EmptyPlate.prefab";
    const string PREFAB_GLOWINGPING = VFX  + "GlowingPing.prefab";

    // Markers
    const string GEN     = "_Gen";
    const string ROOT    = "Level1_Generated";

    // ======================== ENTRY POINT ========================
    [MenuItem("Tools/Sense And Serve/Build Level 1")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.name.Contains("Level1"))
        {
            if (!EditorUtility.DisplayDialog("Level 1 Builder",
                $"Active scene is '{scene.name}', expected Level1.\nContinue anyway?",
                "Continue", "Cancel")) return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Level 1 Layout");

        try
        {
            Progress("Cleaning up…", 0f);
            Cleanup();

            Progress("Creating root…", 0.05f);
            var root = CreateRoot();

            Progress("Building environment…", 0.10f);
            BuildEnvironment(root);

            Progress("Setting up kitchen…", 0.30f);
            SetupKitchen(root);

            Progress("Setting up dining area…", 0.50f);
            SetupDining(root);

            Progress("Setting up managers…", 0.60f);
            SetupManagersAndStation(root);

            Progress("Creating lighting…", 0.70f);
            CreateLighting(root);

            Progress("Positioning spawns…", 0.75f);
            SetupSpawns();

            Progress("Adding ringers…", 0.80f);
            AddRingers();

            Progress("Setting up HUD…", 0.85f);
            SetupGameHUD();

            Progress("Setting up navigation…", 0.90f);
            SetupNavigation(root);

            Progress("Adding decorations…", 0.93f);
            AddDecorations(root);

            Progress("Saving scene…", 0.98f);
            EditorUtility.SetDirty(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(
                "<color=green>[Level1Builder] ✓ Build complete!</color>\n" +
                "Manual steps remaining:\n" +
                "  1) Select the 'NavMeshFloor_Gen' object → Inspector → NavMeshSurface → Bake\n" +
                "  2) Fusion menu → Rebake NetworkObject Sort Keys\n" +
                "  3) Verify CuteMagic prefab positions/scales — adjust constants if needed");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Level1Builder] FAILED: {e.Message}\n{e.StackTrace}");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Undo.CollapseUndoOperations(group);
        }
    }

    static void Progress(string msg, float t)
    {
        EditorUtility.DisplayProgressBar("Building Level 1", msg, t);
    }

    // ======================== CLEANUP ========================
    static void Cleanup()
    {
        // Destroy previous root
        var oldRoot = GameObject.Find(ROOT);
        if (oldRoot) Undo.DestroyObjectImmediate(oldRoot);

        // Clean generated children & added components on existing objects
        string[] names = {
            "CookingHob_1","CookingHob_2","PrepTable_1","PrepTable_2",
            "DiningTable_1","DiningTable_2",
            "Crate_Meat","Crate_Bread","Crate_Veggie","Crate_Plates",
            "OrderWindow","Floor","GameHUDCanvas"
        };

        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (!go) continue;

            // Remove _Gen children
            var kids = new List<GameObject>();
            foreach (Transform c in go.transform)
                if (c.name.EndsWith(GEN)) kids.Add(c.gameObject);
            foreach (var k in kids)
                Undo.DestroyObjectImmediate(k);

            // Remove Ringer we may have added
            var ringer = go.GetComponent<Ringer>();
            if (ringer) Undo.DestroyObjectImmediate(ringer);

            // Re-enable MeshRenderer if we disabled it
            var mr = go.GetComponent<MeshRenderer>();
            if (mr) { Undo.RecordObject(mr, "re-enable MR"); mr.enabled = true; }
        }

        // OrderWindow: remove added BoxCollider (it originally had none)
        var ow = GameObject.Find("OrderWindow");
        if (ow)
        {
            var col = ow.GetComponent<BoxCollider>();
            if (col) Undo.DestroyObjectImmediate(col);
        }
    }

    // ======================== ROOT ========================
    static GameObject CreateRoot()
    {
        var root = new GameObject(ROOT);
        Undo.RegisterCreatedObjectUndo(root, "Create " + ROOT);
        return root;
    }

    // ======================== ENVIRONMENT ========================
    static void BuildEnvironment(GameObject root)
    {
        // --- Resize existing floor ---
        var floor = GameObject.Find("Floor");
        if (floor)
        {
            Undo.RecordObject(floor.transform, "Resize Floor");
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(ROOM_W / 10f, 1f, ROOM_D / 10f);
            // NavMeshSurface (CollectObjects.All) handles nav collection — no static flags needed
        }

        // --- Walls (collision cubes) ---
        var walls = Child(root, "Walls");

        // North wall
        CreateWallCube(walls, "Wall_North",
            new Vector3(0, WALL_H / 2f, HalfD + WALL_T / 2f),
            new Vector3(ROOM_W + WALL_T * 2, WALL_H, WALL_T));

        // South wall — two segments with door gap
        float segW = (ROOM_W - DOOR_W) / 2f;
        CreateWallCube(walls, "Wall_South_L",
            new Vector3(-HalfW + segW / 2f, WALL_H / 2f, -(HalfD + WALL_T / 2f)),
            new Vector3(segW, WALL_H, WALL_T));
        CreateWallCube(walls, "Wall_South_R",
            new Vector3(HalfW - segW / 2f, WALL_H / 2f, -(HalfD + WALL_T / 2f)),
            new Vector3(segW, WALL_H, WALL_T));

        // East wall
        CreateWallCube(walls, "Wall_East",
            new Vector3(HalfW + WALL_T / 2f, WALL_H / 2f, 0f),
            new Vector3(WALL_T, WALL_H, ROOM_D));

        // West wall
        CreateWallCube(walls, "Wall_West",
            new Vector3(-(HalfW + WALL_T / 2f), WALL_H / 2f, 0f),
            new Vector3(WALL_T, WALL_H, ROOM_D));

        // --- Visual wall prefabs (CuteMagic) ---
        var wallVis = Child(root, "WallVisuals");
        // PlaceWallVisuals(wallVis); // CAUSING GIANT GREEN BLOCKS

        // --- Visual floor tiles ---
        var floorVis = Child(root, "FloorVisuals");
        // PlaceFloorTiles(floorVis); // CAUSING GIANT GREEN BLOCKS

        // --- Counter divider (collision + visual) ---
        var counter = Child(root, "CounterDivider");

        // Collision box spanning most of room width, leaving passage gaps on sides
        float counterW = ROOM_W - 5f; // leave ~2.5m passage on each side
        var counterCol = CreateCube(counter, "CounterCollider",
            new Vector3(0, 0.45f, COUNTER_Z),
            new Vector3(counterW, 0.9f, 0.6f));


        // Visual counter pieces
        PlaceVisualRow(counter, CM_METALTABLE, COUNTER_Z, -counterW / 2f, counterW / 2f, 1.2f * SCALE_MULT, 0f, 0f, false, 1.2f * SCALE_MULT);
    }

    // ======================== KITCHEN ========================
    static void SetupKitchen(GameObject root)
    {
        var kitVis = Child(root, "KitchenVisuals");

        // --- Hobs ---
        SetupAppliance("CookingHob_1", POS_HOB1, ANCHOR_Y_COUNTER);
        SetupAppliance("CookingHob_2", POS_HOB2, ANCHOR_Y_COUNTER);

        // Hob visuals
        PlaceVisual(kitVis, CM_GASSTOVE, POS_HOB1, "GasStove_Vis_1", 1.0f * SCALE_MULT);
        PlaceVisual(kitVis, CM_GASSTOVE, POS_HOB2, "GasStove_Vis_2", 1.0f * SCALE_MULT);

        // --- Prep tables (kitchen counters, user removed seatPositions) ---
        SetupAppliance("PrepTable_1", POS_PREP1, ANCHOR_Y_COUNTER);
        SetupAppliance("PrepTable_2", POS_PREP2, ANCHOR_Y_COUNTER);

        PlaceVisual(kitVis, CM_METALTABLE, POS_PREP1, "MetalTable_Vis_1", 1.2f * SCALE_MULT);
        PlaceVisual(kitVis, CM_METALTABLE, POS_PREP2, "MetalTable_Vis_2", 1.2f * SCALE_MULT);

        // --- Crates ---
        SetupCrate("Crate_Meat",   POS_CRATE_MEAT,   PREFAB_BEEFSTRIPS);
        SetupCrate("Crate_Bread",  POS_CRATE_BREAD,  PREFAB_GROUNDMEAT);
        SetupCrate("Crate_Veggie", POS_CRATE_VEGGIE,  PREFAB_PORKSLICES);
        SetupCrate("Crate_Plates", POS_CRATE_PLATES,  PREFAB_EMPTYPLATE);

        PlaceVisual(kitVis, CM_FOODCONT, POS_CRATE_MEAT,   "Crate_Vis_Meat", 0.4f * SCALE_MULT);
        PlaceVisual(kitVis, CM_FOODCONT, POS_CRATE_BREAD,  "Crate_Vis_Bread", 0.4f * SCALE_MULT);
        PlaceVisual(kitVis, CM_FOODCONT, POS_CRATE_VEGGIE, "Crate_Vis_Veggie", 0.4f * SCALE_MULT);
        PlaceVisual(kitVis, CM_FOODCONT, POS_CRATE_PLATES, "Crate_Vis_Plates", 0.4f * SCALE_MULT);
    }

    // ======================== DINING ========================
    static void SetupDining(GameObject root)
    {
        var dinVis = Child(root, "DiningVisuals");

        // --- Existing dining tables ---
        SetupDiningTable("DiningTable_1", POS_TABLE1);
        SetupDiningTable("DiningTable_2", POS_TABLE2);

        // Table visuals + chairs
        PlaceTableAndChair(dinVis, POS_TABLE1, "Dining_Vis_1");
        PlaceTableAndChair(dinVis, POS_TABLE2, "Dining_Vis_2");
        PlaceTableAndChair(dinVis, POS_TABLE3, "Dining_Vis_3");

        // --- New DiningTable_3 ---
        CreateDiningTable3(root);

        // --- Order Window ---
        SetupOrderWindow();
    }

    static void CreateDiningTable3(GameObject root)
    {
        // Create the gameplay object
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "DiningTable_3";
        Undo.RegisterCreatedObjectUndo(go, "Create DiningTable_3");
        go.transform.SetParent(root.transform);
        go.transform.position = POS_TABLE3;
        go.transform.localScale = new Vector3(1.5f, 0.8f, 1.5f);

        // Hide the cube mesh (visual comes from Diner_Furniture)
        var mr = go.GetComponent<MeshRenderer>();
        if (mr) mr.enabled = false;

        // Add gameplay components
        var table = Undo.AddComponent<Table>(go);
        Undo.AddComponent<NetworkObject>(go);

        // Item anchor
        var anchor = CreateAnchor(go, ANCHOR_Y_TABLE);

        // Seat position (south side of table, at floor level)
        var seat = new GameObject("SeatPosition");
        Undo.RegisterCreatedObjectUndo(seat, "Create SeatPosition");
        seat.transform.SetParent(go.transform);
        // Compensate for parent scale: desired world offset (0, +floor, -1.5)
        seat.transform.localPosition = new Vector3(0f,
            -go.transform.position.y / go.transform.localScale.y + 0f,
            -1.2f);
        seat.transform.localScale = new Vector3(
            1f / go.transform.localScale.x,
            1f / go.transform.localScale.y,
            1f / go.transform.localScale.z);

        // Assign references via SerializedObject
        AssignRef(table, "itemAnchor", anchor.transform);
        AssignRef(table, "seatPosition", seat.transform);


    }

    static void SetupOrderWindow()
    {
        var go = GameObject.Find("OrderWindow");
        if (!go) { Debug.LogError("[Level1Builder] OrderWindow not found!"); return; }

        // Reposition
        Undo.RecordObject(go.transform, "Move OrderWindow");
        go.transform.position = POS_ORDER_WINDOW;
        go.transform.localScale = Vector3.one;

        // Add BoxCollider for interaction/ping raycasts
        var col = Undo.AddComponent<BoxCollider>(go);
        col.center = new Vector3(0, 0.45f, 0);
        col.size = new Vector3(1.5f, 0.9f, 0.5f);

        // Assign pingVisualPrefab
        var owComp = go.GetComponent<OrderWindow>();
        if (owComp)
        {
            var pingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_GLOWINGPING);
            AssignRef(owComp, "pingVisualPrefab", pingPrefab);
        }

        // Reposition CustomerStandPoint (child) to dining side
        var csp = go.transform.Find("CustomerStandPoint");
        if (csp)
        {
            Undo.RecordObject(csp, "Move CustomerStandPoint");
            csp.localPosition = LOCAL_CUST_STAND;
            csp.localScale = Vector3.one;
        }
    }

    // ======================== MANAGERS & STATION ========================
    static void SetupManagersAndStation(GameObject root)
    {
        var mgrs = Child(root, "Managers");

        // --- SignalReceiver ---
        var srGo = new GameObject("SignalReceiver");
        Undo.RegisterCreatedObjectUndo(srGo, "Create SignalReceiver");
        srGo.transform.SetParent(mgrs.transform);
        srGo.transform.position = Vector3.zero;
        var sr = Undo.AddComponent<SignalReceiver>(srGo);

        // --- Kitchen lights (will be wired to SignalReceiver) ---
        var lightParent = Child(root, "Lighting");
        var kitLight1 = CreatePointLight(lightParent, "KitchenLight_1",
            new Vector3(-2f, WALL_H - 0.5f, COOK_Z), Color.white, 15f, 12f);
        var kitLight2 = CreatePointLight(lightParent, "KitchenLight_2",
            new Vector3(2f, WALL_H - 0.5f, COOK_Z), Color.white, 15f, 12f);

        // Wire kitchenLights array
        var so = new SerializedObject(sr);
        var prop = so.FindProperty("kitchenLights");
        prop.arraySize = 2;
        prop.GetArrayElementAtIndex(0).objectReferenceValue = kitLight1.GetComponent<Light>();
        prop.GetArrayElementAtIndex(1).objectReferenceValue = kitLight2.GetComponent<Light>();
        so.ApplyModifiedProperties();

        // --- Manager station: control panel + signal buttons ---
        var station = Child(root, "ManagerStation");

        // Panel visual (a simple elevated cube)
        var panel = CreateCube(station, "ControlPanel",
            POS_PANEL,
            new Vector3(1.5f, 0.1f, 0.8f));
        var panelMr = panel.GetComponent<MeshRenderer>();
        if (panelMr)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Blue.mat");
            if (mat) panelMr.sharedMaterial = mat;
        }

        // Signal buttons
        CreateSignalButton(station, "SignalButton_Red",   Color.red,
            POS_PANEL + new Vector3(-BTN_SPACE, 0.1f, 0));
        CreateSignalButton(station, "SignalButton_Green", Color.green,
            POS_PANEL + new Vector3(0, 0.1f, 0));
        CreateSignalButton(station, "SignalButton_Blue",  Color.blue,
            POS_PANEL + new Vector3(BTN_SPACE, 0.1f, 0));
    }

    static void CreateSignalButton(GameObject parent, string name, Color color, Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(BTN_SIZE, BTN_SIZE, BTN_SIZE);

        // Material — find matching or tint
        string matName = color == Color.red ? "Red" : color == Color.green ? "Green" : "Blue";
        var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{matName}.mat");
        var mr = go.GetComponent<MeshRenderer>();
        if (mr && mat) mr.sharedMaterial = mat;

        // Components
        var btn = Undo.AddComponent<SignalButton>(go);
        Undo.AddComponent<NetworkObject>(go);

        // Assign signal color
        var so = new SerializedObject(btn);
        var prop = so.FindProperty("signalColor");
        prop.colorValue = color;
        so.ApplyModifiedProperties();
    }

    // ======================== LIGHTING ========================
    static void CreateLighting(GameObject root)
    {
        // Lighting parent may already exist from SetupManagersAndStation
        var lightParent = root.transform.Find("Lighting");
        if (!lightParent)
            lightParent = Child(root, "Lighting").transform;

        // Dining area light
        CreatePointLight(lightParent.gameObject, "DiningLight",
            new Vector3(0f, WALL_H - 0.5f, TABLE_Z), new Color(1f, 0.95f, 0.85f), 12f, 14f);

        // Entrance light
        CreatePointLight(lightParent.gameObject, "EntranceLight",
            new Vector3(0f, WALL_H - 0.5f, ENTER_Z + 2f), new Color(1f, 0.95f, 0.85f), 8f, 10f);
    }

    // ======================== SPAWN POINTS ========================
    static void SetupSpawns()
    {
        MoveObject("BlindSpawn",    POS_BLIND_SPAWN);
        MoveObject("DeafSpawn",     POS_DEAF_SPAWN);
        MoveObject("MuteSpawn",     POS_MUTE_SPAWN);
        MoveObject("CustomerSpawn", POS_CUSTOMER_SPAWN);
    }

    // ======================== RINGERS ========================
    static void AddRingers()
    {
        // Add Ringer to all objects the Manager should be able to ping
        string[] targets = {
            "CookingHob_1", "CookingHob_2",
            "Crate_Meat", "Crate_Bread", "Crate_Veggie", "Crate_Plates",
            "PrepTable_1", "PrepTable_2",
            "DiningTable_1", "DiningTable_2",
            "OrderWindow"
        };

        foreach (var n in targets)
        {
            var go = GameObject.Find(n);
            if (!go) continue;
            if (!go.GetComponent<Ringer>())
                Undo.AddComponent<Ringer>(go);
        }

        // Also add to new DiningTable_3
        var t3 = GameObject.Find("DiningTable_3");
        if (t3 && !t3.GetComponent<Ringer>())
            Undo.AddComponent<Ringer>(t3);
    }

    // ======================== GAME HUD ========================
    static void SetupGameHUD()
    {
        var canvas = GameObject.Find("GameHUDCanvas");
        if (!canvas) { Debug.LogWarning("[Level1Builder] GameHUDCanvas not found. Skipping HUD."); return; }

        var hud = canvas.GetComponent<GameHUD>();
        if (!hud) { Debug.LogWarning("[Level1Builder] GameHUD component not found."); return; }

        // Timer text — top right
        var timerGo = CreateUIText(canvas, "TimerText" + GEN,
            new Vector2(1, 1), new Vector2(1, 1), // anchor top-right
            new Vector2(-120, -40), new Vector2(200, 60),
            "3:00", 42, TextAlignmentOptions.Right);

        // Score text — top left
        var scoreGo = CreateUIText(canvas, "ScoreText" + GEN,
            new Vector2(0, 1), new Vector2(0, 1), // anchor top-left
            new Vector2(120, -40), new Vector2(200, 60),
            "Score: 0", 36, TextAlignmentOptions.Left);

        // Game over panel — center, initially inactive
        var panelGo = new GameObject("GameOverPanel" + GEN);
        Undo.RegisterCreatedObjectUndo(panelGo, "Create GameOverPanel");
        panelGo.transform.SetParent(canvas.transform, false);
        var panelRect = panelGo.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.3f, 0.3f);
        panelRect.anchorMax = new Vector2(0.7f, 0.7f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        var panelImg = panelGo.AddComponent<Image>();
        panelImg.color = new Color(0, 0, 0, 0.8f);

        panelGo.SetActive(false);

        // Final score text inside panel
        var finalGo = CreateUIText(panelGo, "FinalScoreText",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(300, 80),
            "Final Score: 0", 48, TextAlignmentOptions.Center);

        // Assign references
        AssignRef(hud, "timerText", timerGo.GetComponent<TextMeshProUGUI>());
        AssignRef(hud, "scoreText", scoreGo.GetComponent<TextMeshProUGUI>());
        AssignRef(hud, "gameOverPanel", panelGo);
        AssignRef(hud, "finalScoreText", finalGo.GetComponent<TextMeshProUGUI>());
    }

    // ======================== NAVIGATION ========================
    static void SetupNavigation(GameObject root)
    {
        var navGo = new GameObject("NavMeshFloor" + GEN);
        Undo.RegisterCreatedObjectUndo(navGo, "Create NavMeshSurface");
        navGo.transform.SetParent(root.transform);
        navGo.transform.position = Vector3.zero;

        var surface = navGo.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        // Attempt to auto-bake; may fail in some Unity versions
        try
        {
            surface.BuildNavMesh();
            Debug.Log("[Level1Builder] NavMesh baked automatically.");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[Level1Builder] Auto-bake failed ({e.Message}). " +
                "Please bake manually: select NavMeshFloor_Gen → Inspector → Bake.");
        }
    }

    // ======================== DECORATIONS ========================
    static void AddDecorations(GameObject root)
    {
        var deco = Child(root, "Decorations");

        // Kitchen decorations (away from waiter's path)
        // Decorative hoods above hobs
        PlaceVisual(deco, CM_RANGEHOOD, new Vector3(-2f, 2.5f, COOK_Z), "RangeHood_1", 1.0f * SCALE_MULT);
        PlaceVisual(deco, CM_RANGEHOOD, new Vector3(2f, 2.5f, COOK_Z), "RangeHood_2", 1.0f * SCALE_MULT);

        // Fridge in kitchen back corner
        PlaceVisual(deco, CM_FRIDGE, new Vector3(-HalfW + 1f, 0, CRATE_Z + 0.5f), "Fridge_Deco", 0.8f * SCALE_MULT);

        // Trash can near kitchen entrance
        PlaceVisual(deco, CM_TRASHCAN, new Vector3(-HalfW + 1f, 0, COOK_Z - 1f), "TrashCan_Deco", 0.4f * SCALE_MULT);

        // Wall shelf on back wall
        PlaceVisual(deco, CM_WALLSHELF, new Vector3(HalfW - 1.5f, 2f, HalfD - 0.3f), "WallShelf_Deco", 1.2f * SCALE_MULT);

        // Dish rack in kitchen
        PlaceVisual(deco, CM_DISHRACK, new Vector3(HalfW - 1f, 0, COOK_Z), "DishRack_Deco", 0.8f * SCALE_MULT);

        // Hanging rack
        PlaceVisual(deco, CM_HANGTRACK, new Vector3(0, 2.5f, COOK_Z + 1f), "HangRack_Deco", 1.2f * SCALE_MULT);

        // Pot on a shelf
        PlaceVisual(deco, CM_POT, new Vector3(HalfW - 1.5f, 2.3f, HalfD - 0.3f), "Pot_Deco", 0.25f * SCALE_MULT);

        // Bar stools at counter (dining side) — decorative only
        PlaceVisual(deco, DF_STOOL, new Vector3(-3f, 0, COUNTER_Z - 1f), "Stool_1", 0.35f * SCALE_MULT);
        PlaceVisual(deco, DF_STOOL, new Vector3(-1f, 0, COUNTER_Z - 1f), "Stool_2", 0.35f * SCALE_MULT);
        PlaceVisual(deco, DF_STOOL, new Vector3(1f,  0, COUNTER_Z - 1f), "Stool_3", 0.35f * SCALE_MULT);
        PlaceVisual(deco, DF_STOOL, new Vector3(3f,  0, COUNTER_Z - 1f), "Stool_4", 0.35f * SCALE_MULT);
    }

    // ================================================================
    //                       HELPER METHODS
    // ================================================================

    // --- Find & modify existing objects ---

    static void MoveObject(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (!go) { Debug.LogWarning($"[Level1Builder] '{name}' not found."); return; }
        Undo.RecordObject(go.transform, "Move " + name);
        go.transform.position = pos;
    }

    static void SetupAppliance(string name, Vector3 pos, float anchorY)
    {
        var go = GameObject.Find(name);
        if (!go) { Debug.LogError($"[Level1Builder] '{name}' not found!"); return; }

        Undo.RecordObject(go.transform, "Move " + name);
        go.transform.position = pos;

        // Disable primitive mesh (CuteMagic visual replaces it)
        var mr = go.GetComponent<MeshRenderer>();
        if (mr) { Undo.RecordObject(mr, "Hide " + name); mr.enabled = false; }

        // Create item anchor
        var anchor = CreateAnchor(go, anchorY);

        // Assign itemAnchor via the Appliance (base of Hob/Table)
        var appliance = go.GetComponent<Appliance>();
        if (appliance)
            AssignRef(appliance, "itemAnchor", anchor.transform);


    }

    static void SetupCrate(string name, Vector3 pos, string ingredientPath)
    {
        var go = GameObject.Find(name);
        if (!go) { Debug.LogError($"[Level1Builder] '{name}' not found!"); return; }

        Undo.RecordObject(go.transform, "Move " + name);
        go.transform.position = pos;

        var mr = go.GetComponent<MeshRenderer>();
        if (mr) { Undo.RecordObject(mr, "Hide " + name); mr.enabled = false; }

        // Item anchor
        var anchor = CreateAnchor(go, ANCHOR_Y_CRATE);

        var crate = go.GetComponent<IngredientCrate>();
        if (crate)
        {
            AssignRef(crate, "itemAnchor", anchor.transform);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ingredientPath);
            if (prefab)
                AssignRef(crate, "ingredientPrefab", prefab);
            else
                Debug.LogError($"[Level1Builder] Could not load prefab: {ingredientPath}");
        }


    }

    static void SetupDiningTable(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (!go) { Debug.LogError($"[Level1Builder] '{name}' not found!"); return; }

        Undo.RecordObject(go.transform, "Move " + name);
        go.transform.position = pos;

        var mr = go.GetComponent<MeshRenderer>();
        if (mr) { Undo.RecordObject(mr, "Hide " + name); mr.enabled = false; }

        // Item anchor
        var anchor = CreateAnchor(go, ANCHOR_Y_TABLE);

        var table = go.GetComponent<Table>();
        if (table)
            AssignRef(table, "itemAnchor", anchor.transform);


    }

    // --- Create objects ---

    static GameObject CreateAnchor(GameObject parent, float worldY)
    {
        var anchor = new GameObject("ItemAnchor" + GEN);
        Undo.RegisterCreatedObjectUndo(anchor, "Create ItemAnchor");
        anchor.transform.SetParent(parent.transform);

        // Calculate local Y to achieve desired world Y, compensating for parent scale
        var ps = parent.transform.localScale;
        var pp = parent.transform.position;
        float localY = (worldY - pp.y);
        if (Mathf.Abs(ps.y) > 0.001f) localY /= ps.y;
        anchor.transform.localPosition = new Vector3(0, localY, 0);
        // Prevent parent scale from warping the anchor
        anchor.transform.localScale = new Vector3(
            Mathf.Abs(ps.x) > 0.001f ? 1f / ps.x : 1f,
            Mathf.Abs(ps.y) > 0.001f ? 1f / ps.y : 1f,
            Mathf.Abs(ps.z) > 0.001f ? 1f / ps.z : 1f);
        return anchor;
    }

    static GameObject CreateCube(GameObject parent, string name, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        go.transform.localScale = scale;
        return go;
    }

    static void CreateWallCube(GameObject parent, string name, Vector3 pos, Vector3 scale)
    {
        var wall = CreateCube(parent, name, pos, scale);
        var mr = wall.GetComponent<MeshRenderer>();
        if (mr)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Yellow.mat");
            if (mat) mr.sharedMaterial = mat;
        }
    }

    static GameObject CreatePointLight(GameObject parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.Soft;
        return go;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent.transform);
        return go;
    }

    // --- Visual prefab placement ---

    static GameObject PlaceVisual(GameObject parent, string assetPath, Vector3 pos, string name, float targetWidth = 1.0f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (!prefab)
        {
            Debug.LogWarning($"[Level1Builder] Could not load visual: {assetPath}");
            return null;
        }

        var go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (!go) return null;
        Undo.RegisterCreatedObjectUndo(go, "Place " + name);
        go.name = name;
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        // AutoFit logic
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

    static void PlaceTableAndChair(GameObject parent, Vector3 tablePos, string namePrefix)
    {
        PlaceVisual(parent, DF_TABLE, tablePos, namePrefix + "_Table", 1.0f * SCALE_MULT);
        // Chair on south side (where customer sits)
        PlaceVisual(parent, DF_CHAIR,
            tablePos + new Vector3(0, 0, -1.3f), namePrefix + "_Chair", 0.45f * SCALE_MULT);
    }

    static void PlaceFloorTiles(GameObject parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CM_FLOOR);
        if (!prefab) { Debug.LogWarning("[Level1Builder] Floor tile prefab not found."); return; }

        Vector3 tileSize = GetPrefabSize(prefab);
        if (tileSize.x < 0.1f) tileSize.x = 2f;
        if (tileSize.z < 0.1f) tileSize.z = 2f;

        int tilesX = Mathf.CeilToInt(ROOM_W / tileSize.x);
        int tilesZ = Mathf.CeilToInt(ROOM_D / tileSize.z);

        for (int ix = 0; ix < tilesX; ix++)
        {
            for (int iz = 0; iz < tilesZ; iz++)
            {
                Vector3 pos = new Vector3(
                    -HalfW + tileSize.x / 2f + ix * tileSize.x,
                    0.005f, // just above collision floor
                    -HalfD + tileSize.z / 2f + iz * tileSize.z);

                var tile = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (tile)
                {
                    Undo.RegisterCreatedObjectUndo(tile, "Place floor tile");
                    tile.name = $"FloorTile_{ix}_{iz}";
                    tile.transform.SetParent(parent.transform);
                    tile.transform.position = pos;
                    tile.transform.localScale = Vector3.one;
                    foreach (var c in tile.GetComponentsInChildren<Collider>()) c.enabled = false;
                }
            }
        }
    }

    static void PlaceWallVisuals(GameObject parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CM_WALL);
        if (!prefab) { Debug.LogWarning("[Level1Builder] Wall prefab not found."); return; }

        Vector3 wallSize = GetPrefabSize(prefab);
        if (wallSize.x < 0.1f) wallSize.x = 2f;

        float spacing = wallSize.x;

        // North wall interior
        PlaceVisualRow(parent, CM_WALL, HalfD - 0.1f, -HalfW, HalfW, spacing, 0f, 180f);
        // East wall interior
        PlaceVisualRow(parent, CM_WALL, HalfW - 0.1f, -HalfD, HalfD, spacing, 0f, -90f, true);
        // West wall interior
        PlaceVisualRow(parent, CM_WALL, -(HalfW - 0.1f), -HalfD, HalfD, spacing, 0f, 90f, true);
        // South wall interior (with gap for door)
        PlaceVisualRow(parent, CM_WALL, -(HalfD - 0.1f), -HalfW, -(DOOR_W / 2f + 0.5f), spacing, 0f, 0f);
        PlaceVisualRow(parent, CM_WALL, -(HalfD - 0.1f), DOOR_W / 2f + 0.5f, HalfW, spacing, 0f, 0f);
    }

    static void PlaceVisualRow(GameObject parent, string assetPath, float fixedCoord,
        float startVar, float endVar, float spacing, float y, float yRot = 0f, bool isZAxis = false, float targetWidth = 1.0f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (!prefab) return;

        int count = Mathf.Max(1, Mathf.CeilToInt((endVar - startVar) / spacing));
        for (int i = 0; i < count; i++)
        {
            float varCoord = startVar + spacing / 2f + i * spacing;
            if (varCoord > endVar) break;

            Vector3 pos = isZAxis
                ? new Vector3(fixedCoord, y, varCoord)
                : new Vector3(varCoord, y, fixedCoord);

            var go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (go)
            {
                Undo.RegisterCreatedObjectUndo(go, "Place row visual");
                go.name = $"{prefab.name}_{parent.transform.childCount}";
                go.transform.SetParent(parent.transform);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0, yRot, 0);
                go.transform.localScale = Vector3.one;
                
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
                foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
        }
    }

    // --- UI helpers ---

    static GameObject CreateUIText(GameObject canvasGo, string name,
        Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 sizeDelta,
        string defaultText, float fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(canvasGo.transform, false);

        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.enableAutoSizing = false;

        return go;
    }

    // --- Serialization helpers ---

    static void AssignRef(Object target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning($"[Level1Builder] Property '{fieldName}' not found on {target.GetType().Name}");
        }
    }

    // --- Prefab bounds helper ---

    static Vector3 GetPrefabSize(GameObject prefab)
    {
        var filters = prefab.GetComponentsInChildren<MeshFilter>();
        if (filters.Length == 0) return Vector3.one;

        Bounds b = filters[0].sharedMesh.bounds;
        for (int i = 1; i < filters.Length; i++)
        {
            if (filters[i].sharedMesh)
                b.Encapsulate(filters[i].sharedMesh.bounds);
        }

        // Apply prefab root scale
        var s = prefab.transform.localScale;
        return new Vector3(b.size.x * s.x, b.size.y * s.y, b.size.z * s.z);
    }
}
