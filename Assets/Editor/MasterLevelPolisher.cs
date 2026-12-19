using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using System.IO;
using TMPro;
using UnityEngine.UI;
using Fusion;

/// <summary>
/// Master level polisher that transforms Level1, Level2, and Level3 into distinct,
/// beautiful, high-fidelity restaurant environments with realistic proportions,
/// zero overlapping objects, and custom themed PBR materials.
/// </summary>
[InitializeOnLoad]
public static class MasterLevelPolisher
{
    static MasterLevelPolisher()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorPrefs.GetBool("RunLevel3Redesign_v1", false))
            {
                EditorPrefs.SetBool("RunLevel3Redesign_v1", true);
                Debug.Log("[MasterLevelPolisher] Running automated Level 3 Obstacle Redesign...");
                PolishLevel3Only();
            }
        };
    }
    const string MAT_DIR = "Assets/Materials/Generated";
    const string CM_ROOT = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/";
    const string CM_PREFAB = CM_ROOT + "Prefab/";
    const string CITY_ROOT = "Assets/CubexCube - Free City Pack I/";
    const string DF_ROOT = "Assets/Diner_Furniture/";

    // Prefab references
    const string PREFAB_CUTTING_BOARD = CM_PREFAB + "CuttingBoard_01.prefab";
    const string PREFAB_POT = CM_PREFAB + "Pot_01.prefab";
    const string PREFAB_KNIFE = CM_ROOT + "Model/Knife_01.fbx";
    const string PREFAB_METAL_TABLE = CM_PREFAB + "MetalTable_01.prefab";
    const string PREFAB_GAS_STOVE = CM_PREFAB + "GasStove_01.prefab";
    const string PREFAB_FOOD_CONT = CM_PREFAB + "FoodContainer_01.prefab";
    const string PREFAB_BUSH = CITY_ROOT + "Models/Props_Street/Env_Bush_1.fbx";
    const string PREFAB_DF_TABLE = DF_ROOT + "Table_Diner/table.obj";
    const string PREFAB_DF_CHAIR = DF_ROOT + "Chair_Diner/chairCushion.obj";

    // Realistic scaling constants based on mesh measurements
    // MetalTable_01 raw mesh: (6.33, 1.62, 2.10) -> target: width 1.6m, height 0.85m, depth 0.75m
    static readonly Vector3 SCALE_PREP_TABLE = new Vector3(0.25f, 0.525f, 0.36f);
    // GasStove_01 raw mesh: (4.49, 1.84, 2.31) -> target: width 1.8m, height 0.85m, depth 0.85m
    static readonly Vector3 SCALE_GAS_STOVE = new Vector3(0.40f, 0.462f, 0.37f);
    // CuttingBoard_01 raw mesh: (0.98, 0.11, 1.42) -> target: width 0.45m, height 0.03m, depth 0.32m
    static readonly Vector3 SCALE_CUTTING_BOARD = new Vector3(0.46f, 0.28f, 0.23f);
    // Pot_01 raw mesh: (1.29, 0.75, 1.02) -> target: width 0.36m, height 0.22m, depth 0.36m
    static readonly Vector3 SCALE_POT = new Vector3(0.28f, 0.29f, 0.28f);
    // Table_Diner raw mesh: (0.84, 0.33, 0.45) -> target: width 1.8m, height 0.78m, depth 1.0m
    static readonly Vector3 SCALE_DINING_TABLE = new Vector3(2.14f, 2.36f, 2.22f);
    // Chair_Diner raw mesh: (0.20, 0.46, 0.20) -> target: width 0.38m, height 0.88m, depth 0.38m
    static readonly Vector3 SCALE_DINING_CHAIR = new Vector3(1.90f, 1.91f, 1.90f);

    [MenuItem("SenseAndServe/Polish All Restaurant Levels")]
    public static void PolishAllLevels()
    {
        Debug.Log("[MasterLevelPolisher] Starting restaurant polish pass...");
        EnsureTexturesAndMaterials();

        // Note: Level 1 layout is preserved as the user's manual source of truth!
        // PolishLevel1();
        PolishLevel2();
        PolishLevel3();

        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[MasterLevelPolisher] Restaurant levels polished with realistic sizes, no overlaps, and saved successfully!</color>");
    }

    [MenuItem("SenseAndServe/Polish Level 2 (Line-of-Sight Redesign)")]
    public static void PolishLevel2Only()
    {
        Debug.Log("[MasterLevelPolisher] Starting Level 2 Line-of-Sight Redesign...");
        EnsureTexturesAndMaterials();
        PolishLevel2();

        var cam = Camera.main;
        if (cam != null)
        {
            int width = 960;
            int height = 540;
            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);

            string path = System.IO.Path.Combine(System.IO.Directory.CreateDirectory("Previews").FullName, "level2_preview.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[MasterLevelPolisher] Level 2 Line-of-Sight Redesign Complete!</color>");
    }

    [MenuItem("SenseAndServe/Polish Level 3 (Obstacle Redesign)")]
    public static void PolishLevel3Only()
    {
        Debug.Log("[MasterLevelPolisher] Starting Level 3 Obstacle Redesign...");
        EnsureTexturesAndMaterials();
        PolishLevel3();

        var cam = Camera.main;
        if (cam != null)
        {
            int width = 960;
            int height = 540;
            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);

            string path = System.IO.Path.Combine(System.IO.Directory.CreateDirectory("Previews").FullName, "level3_preview.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("<color=green>[MasterLevelPolisher] Level 3 Obstacle Redesign Complete!</color>");
    }

    // =========================================================================
    // 1. PROCEDURAL TEXTURE & MATERIAL GENERATION
    // =========================================================================
    public static void EnsureTexturesAndMaterials()
    {
        if (!Directory.Exists(MAT_DIR)) Directory.CreateDirectory(MAT_DIR);

        CreateCheckerTexture(MAT_DIR + "/Diner_Checker.png", 512, new Color(0.92f, 0.88f, 0.82f), new Color(0.48f, 0.18f, 0.18f));
        CreateWoodPlankTexture(MAT_DIR + "/Bistro_Parquet.png", 512, new Color(0.32f, 0.22f, 0.15f), new Color(0.24f, 0.16f, 0.10f));
        CreateMarbleTexture(MAT_DIR + "/Grand_Marble.png", 512, new Color(0.95f, 0.95f, 0.94f), new Color(0.75f, 0.72f, 0.68f));

        CreateWallTexture(MAT_DIR + "/Diner_Wall.png", 512, new Color(0.95f, 0.92f, 0.85f), new Color(0.38f, 0.20f, 0.12f));
        CreateWallTexture(MAT_DIR + "/Bistro_Wall.png", 512, new Color(0.22f, 0.28f, 0.25f), new Color(0.65f, 0.52f, 0.30f));
        CreateWallTexture(MAT_DIR + "/Grand_Wall.png", 512, new Color(0.24f, 0.12f, 0.16f), new Color(0.78f, 0.65f, 0.35f));

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        CreateURPMaterial("Diner_Floor_Mat", MAT_DIR + "/Diner_Checker.png", new Vector2(7f, 9f), 0.45f);
        CreateURPMaterial("Diner_Wall_Mat", MAT_DIR + "/Diner_Wall.png", new Vector2(4f, 1f), 0.3f);

        CreateURPMaterial("Bistro_Floor_Mat", MAT_DIR + "/Bistro_Parquet.png", new Vector2(8f, 10f), 0.55f);
        CreateURPMaterial("Bistro_Wall_Mat", MAT_DIR + "/Bistro_Wall.png", new Vector2(4f, 1f), 0.35f);

        CreateURPMaterial("Grand_Floor_Mat", MAT_DIR + "/Grand_Marble.png", new Vector2(6f, 8f), 0.75f);
        CreateURPMaterial("Grand_Wall_Mat", MAT_DIR + "/Grand_Wall.png", new Vector2(4f, 1f), 0.4f);

        CreateColorMaterial("DarkWood_Mat", new Color(0.28f, 0.18f, 0.12f), 0.4f);
        CreateColorMaterial("BistroPlanter_Mat", new Color(0.20f, 0.15f, 0.10f), 0.35f);
        CreateColorMaterial("GrandGold_Mat", new Color(0.85f, 0.72f, 0.35f), 0.85f);
        CreateColorMaterial("ClassicalMarble_Mat", new Color(0.92f, 0.92f, 0.90f), 0.7f);
        CreateColorMaterial("Foliage_Mat", new Color(0.18f, 0.45f, 0.20f), 0.2f);
        CreateColorMaterial("Stainless_Mat", new Color(0.82f, 0.84f, 0.86f), 0.7f);

        // Level 3 Themed & Obstacle Materials
        CreateColorMaterial("BanquetTablecloth_Red_Mat", new Color(0.52f, 0.08f, 0.12f), 0.35f);
        CreateColorMaterial("BanquetGoldTrim_Mat", new Color(0.88f, 0.74f, 0.28f), 0.75f);
        CreateColorMaterial("BanquetPorcelain_Mat", new Color(0.96f, 0.96f, 0.95f), 0.85f);
        CreateColorMaterial("ObstacleWood_Mat", new Color(0.38f, 0.26f, 0.16f), 0.15f);
        CreateColorMaterial("ObstacleCardboard_Mat", new Color(0.65f, 0.50f, 0.32f), 0.10f);
        CreateColorMaterial("ObstacleMetal_Mat", new Color(0.32f, 0.34f, 0.36f), 0.55f);
        CreateColorMaterial("ObstacleCanvas_Mat", new Color(0.72f, 0.68f, 0.58f), 0.10f);
        CreateColorMaterial("ObstacleBarrel_Mat", new Color(0.42f, 0.28f, 0.16f), 0.20f);
        CreateColorMaterial("Terracotta_Mat", new Color(0.72f, 0.36f, 0.22f), 0.30f);
    }

    private static void CreateCheckerTexture(string path, int size, Color c1, Color c2)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        int half = size / 2;
        Color border = new Color(0.2f, 0.2f, 0.2f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x < 3 || x == half || x == half + 1 || x >= size - 3 ||
                    y < 3 || y == half || y == half + 1 || y >= size - 3)
                {
                    tex.SetPixel(x, y, border);
                }
                else
                {
                    bool xOdd = (x / half) % 2 == 1;
                    bool yOdd = (y / half) % 2 == 1;
                    tex.SetPixel(x, y, (xOdd ^ yOdd) ? c1 : c2);
                }
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateWoodPlankTexture(string path, int size, Color c1, Color c2)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        int plankHeight = size / 8;
        for (int y = 0; y < size; y++)
        {
            int plankIdx = y / plankHeight;
            float lerpVal = (float)(plankIdx % 2 == 0 ? 0.3f : 0.7f) + (float)Mathf.PerlinNoise(0, y * 0.05f) * 0.2f;
            Color plankCol = Color.Lerp(c1, c2, lerpVal);
            for (int x = 0; x < size; x++)
            {
                if (y % plankHeight == 0 || y % plankHeight == 1)
                {
                    tex.SetPixel(x, y, new Color(0.1f, 0.07f, 0.04f));
                }
                else
                {
                    float noise = Mathf.PerlinNoise(x * 0.08f, y * 0.02f) * 0.15f - 0.075f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(plankCol.r + noise),
                        Mathf.Clamp01(plankCol.g + noise),
                        Mathf.Clamp01(plankCol.b + noise)
                    ));
                }
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateMarbleTexture(string path, int size, Color baseCol, Color veinCol)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.015f, y * 0.015f);
                float n2 = Mathf.PerlinNoise(x * 0.04f + n1 * 3f, y * 0.04f + n1 * 3f);
                float vein = Mathf.Clamp01(Mathf.Sin((x + y) * 0.02f + n2 * 4f));
                vein = Mathf.Pow(vein, 8f);
                Color pixel = Color.Lerp(baseCol, veinCol, vein * 0.7f);
                tex.SetPixel(x, y, pixel);
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateWallTexture(string path, int size, Color wallCol, Color trimCol)
    {
        if (File.Exists(path)) return;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        int trimH = size / 3;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (y < trimH)
                {
                    float stripe = (x % (size / 16) < 2) ? 0.85f : 1.0f;
                    tex.SetPixel(x, y, trimCol * stripe);
                }
                else if (y < trimH + 8)
                {
                    tex.SetPixel(x, y, Color.Lerp(trimCol, Color.black, 0.3f));
                }
                else
                {
                    float subtle = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.04f - 0.02f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(wallCol.r + subtle),
                        Mathf.Clamp01(wallCol.g + subtle),
                        Mathf.Clamp01(wallCol.b + subtle)
                    ));
                }
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static Material CreateURPMaterial(string matName, string texPath, Vector2 tiling, float smoothness)
    {
        string assetPath = $"{MAT_DIR}/{matName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex != null)
        {
            mat.mainTexture = tex;
            mat.mainTextureScale = tiling;
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateColorMaterial(string matName, Color color, float smoothness)
    {
        string assetPath = $"{MAT_DIR}/{matName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // 2. KITCHEN POLISH: REALISTIC SCALING & ZERO OVERLAPS
    // =========================================================================
    private static void PolishKitchen(UnityEngine.SceneManagement.Scene scene, float hob1X, float prep1X, float prep2X, float hob2X, int level, float cookZ = 4.5f)
    {
        // 1. Hide collision cube renderers
        string[] collisionHolders = {
            "PrepTable_1", "PrepTable_2", "CookingHob_1", "CookingHob_2", "CookingHob_3", "CookingHob_4",
            "Crate_Meat", "Crate_Bread", "Crate_Veggie", "Crate_Plates",
            "Crate_Chicken", "Crate_PorkChunks", "Crate_Noodles", "Crate_Garlic", "Crate_Carrot", "Crate_Tomato"
        };
        foreach (var name in collisionHolders)
        {
            var go = GameObject.Find(name);
            if (go != null)
            {
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
        }

        // 2. Setup Level-Gated Menu Crates
        SetupLevelCrates(level);

        // 3. Stoves & Prep Counters along Cook Row
        SetupCookStation("CookingHob_1", "GasStove_Vis_1", new Vector3(hob1X, 0f, cookZ), SCALE_GAS_STOVE);
        SetupCookStation("PrepTable_1",  "MetalTable_Vis_1", new Vector3(prep1X, 0f, cookZ), SCALE_PREP_TABLE);
        SetupCookStation("PrepTable_2",  "MetalTable_Vis_2", new Vector3(prep2X, 0f, cookZ), SCALE_PREP_TABLE);
        SetupCookStation("CookingHob_2", "GasStove_Vis_2", new Vector3(hob2X, 0f, cookZ), SCALE_GAS_STOVE);

        // 4. Cutting Board Station on PrepTable_1
        PolishCuttingBoard(new Vector3(prep1X, 0.85f, cookZ));

        // 5. Cooking Pot Station on PrepTable_2
        PolishCookingPot(new Vector3(prep2X, 0.85f, cookZ));

        // 6. Restock Station: Placed cleanly with dedicated counter & UI
        Vector3 restockPos = (level == 2) ? new Vector3(5.5f, 0f, 6.2f) : new Vector3(5.8f, 0f, 6.2f);
        PolishRestockStation(restockPos);

        // 7. Manager Station & Control Panel
        PolishManagerStation();
    }

    private static void SetupLevelCrates(int level)
    {
        const string PREFAB_BEEF = "Assets/Prefabs/Food/Raw/BeefStrips.prefab";
        const string PREFAB_LUMPIA = "Assets/Prefabs/Food/Raw/GroundMeat.prefab";
        const string PREFAB_TOCINO = "Assets/Prefabs/Food/Raw/PorkSlices.prefab";
        const string PREFAB_CHICKEN = "Assets/Prefabs/Food/Raw/RawChicken.prefab";
        const string PREFAB_PORK_CHUNKS = "Assets/Prefabs/Food/Raw/PorkChunks.prefab";
        const string PREFAB_NOODLES = "Assets/Prefabs/Food/Raw/PancitNoodles.prefab";
        const string PREFAB_GARLIC = "Assets/Prefabs/Food/Raw/RawGarlic.prefab";
        const string PREFAB_CARROT = "Assets/Prefabs/Food/Raw/RawCarrot.prefab";
        const string PREFAB_TOMATO = "Assets/Prefabs/Food/Raw/RawTomato.prefab";
        const string PREFAB_PLATES = "Assets/Prefabs/Food/EmptyPlate.prefab";

        if (level == 1)
        {
            // Level 1: Starter Menu (Beef Tapa, Lumpia, Tocino) + Clean Plates
            CreateOrAlignCrate("Crate_Meat",   new Vector3(-3.6f, 0f, 7.0f), PREFAB_BEEF,   "Crate_Vis_Meat",   false);
            CreateOrAlignCrate("Crate_Bread",  new Vector3(-1.2f, 0f, 7.0f), PREFAB_LUMPIA, "Crate_Vis_Bread",  false);
            CreateOrAlignCrate("Crate_Veggie", new Vector3( 1.2f, 0f, 7.0f), PREFAB_TOCINO, "Crate_Vis_Veggie", false);
            CreateOrAlignCrate("Crate_Plates", new Vector3( 3.6f, 0f, 7.0f), PREFAB_PLATES, "Crate_Vis_Plates", true);

            // Clean up any higher-level crates if present
            string[] higherLevelCrates = { "Crate_Chicken", "Crate_PorkChunks", "Crate_Noodles", "Crate_Garlic", "Crate_Carrot", "Crate_Tomato" };
            foreach (var c in higherLevelCrates)
            {
                var go = GameObject.Find(c);
                if (go != null) Object.DestroyImmediate(go);
                var vis = GameObject.Find(c + "_Vis");
                if (vis != null) Object.DestroyImmediate(vis);
            }
        }
        else if (level == 2)
        {
            // Level 2: Modern Bistro (Beef, Lumpia, Tocino, Chicken Adobo, Pancit)
            // Back Wall in Kitchen Wing (X <= 1.0m): 6 ingredient crates spaced 1.2m apart with zero overlap
            CreateOrAlignCrate("Crate_Meat",    new Vector3(-5.5f, 0f, 7.0f), PREFAB_BEEF,    "Crate_Vis_Meat",    false);
            CreateOrAlignCrate("Crate_Bread",   new Vector3(-4.3f, 0f, 7.0f), PREFAB_LUMPIA,  "Crate_Vis_Bread",   false);
            CreateOrAlignCrate("Crate_Veggie",  new Vector3(-3.1f, 0f, 7.0f), PREFAB_TOCINO,  "Crate_Vis_Veggie",  false);
            CreateOrAlignCrate("Crate_Chicken", new Vector3(-1.9f, 0f, 7.0f), PREFAB_CHICKEN, "Crate_Vis_Chicken", false);
            CreateOrAlignCrate("Crate_Noodles", new Vector3(-0.7f, 0f, 7.0f), PREFAB_NOODLES, "Crate_Vis_Noodles", false);
            CreateOrAlignCrate("Crate_Plates",  new Vector3( 0.5f, 0f, 7.0f), PREFAB_PLATES,  "Crate_Vis_Plates",  true);

            // West Wall: 2 raw choppables (Garlic for Adobo, Carrot for Pancit)
            CreateOrAlignCrate("Crate_Garlic",  new Vector3(-6.0f, 0f, 2.2f), PREFAB_GARLIC,  "Crate_Vis_Garlic",  false);
            CreateOrAlignCrate("Crate_Carrot",  new Vector3(-6.0f, 0f, 4.8f), PREFAB_CARROT,  "Crate_Vis_Carrot",  false);

            // Clean up Level 3 only crates
            string[] l3OnlyCrates = { "Crate_PorkChunks", "Crate_Tomato" };
            foreach (var c in l3OnlyCrates)
            {
                var go = GameObject.Find(c);
                if (go != null) Object.DestroyImmediate(go);
                var vis = GameObject.Find(c + "_Vis");
                if (vis != null) Object.DestroyImmediate(vis);
            }
        }
        else // Level 3
        {
            // Level 3: Grand Banquet (All 6 dishes including Pork Sinigang)
            // Back Wall: 6 proteins/bases + plates spaced cleanly with zero overlap
            CreateOrAlignCrate("Crate_Meat",       new Vector3(-3.3f, 0f, 7.0f), PREFAB_BEEF,        "Crate_Vis_Meat",        false);
            CreateOrAlignCrate("Crate_Bread",      new Vector3(-2.2f, 0f, 7.0f), PREFAB_LUMPIA,      "Crate_Vis_Bread",       false);
            CreateOrAlignCrate("Crate_Veggie",     new Vector3(-1.1f, 0f, 7.0f), PREFAB_TOCINO,      "Crate_Vis_Veggie",      false);
            CreateOrAlignCrate("Crate_Chicken",    new Vector3( 0.0f, 0f, 7.0f), PREFAB_CHICKEN,     "Crate_Vis_Chicken",     false);
            CreateOrAlignCrate("Crate_PorkChunks", new Vector3( 1.1f, 0f, 7.0f), PREFAB_PORK_CHUNKS, "Crate_Vis_PorkChunks", false);
            CreateOrAlignCrate("Crate_Noodles",    new Vector3( 2.2f, 0f, 7.0f), PREFAB_NOODLES,     "Crate_Vis_Noodles",     false);
            CreateOrAlignCrate("Crate_Plates",     new Vector3( 3.3f, 0f, 7.0f), PREFAB_PLATES,      "Crate_Vis_Plates",      true);

            // West Kitchen Wall: All 3 raw choppables (Garlic, Carrot, Tomato) spaced out cleanly
            CreateOrAlignCrate("Crate_Garlic",     new Vector3(-6.0f, 0f, 2.2f), PREFAB_GARLIC,      "Crate_Vis_Garlic",      false);
            CreateOrAlignCrate("Crate_Carrot",     new Vector3(-6.0f, 0f, 3.6f), PREFAB_CARROT,      "Crate_Vis_Carrot",      false);
            CreateOrAlignCrate("Crate_Tomato",     new Vector3(-6.0f, 0f, 5.0f), PREFAB_TOMATO,      "Crate_Vis_Tomato",      false);
        }
    }

    private static GameObject CreateOrAlignCrate(string crateName, Vector3 pos, string rawPrefabPath, string visName, bool isInfinite)
    {
        var crateGo = GameObject.Find(crateName);
        if (crateGo == null)
        {
            crateGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crateGo.name = crateName;
        }

        crateGo.transform.position = pos;
        crateGo.transform.localScale = Vector3.one;

        var mr = crateGo.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        var col = crateGo.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = new Vector3(0, 0.35f, 0);
            col.size = new Vector3(0.85f, 0.7f, 0.85f);
        }

        var netObj = crateGo.GetComponent<NetworkObject>();
        if (netObj == null) netObj = crateGo.AddComponent<NetworkObject>();

        var crateComp = crateGo.GetComponent<IngredientCrate>();
        if (crateComp == null) crateComp = crateGo.AddComponent<IngredientCrate>();

        if (!string.IsNullOrEmpty(rawPrefabPath))
        {
            var rawPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(rawPrefabPath);
            if (rawPrefab != null)
            {
                crateComp.ingredientPrefab = rawPrefab;
            }
        }

        crateComp.isInfiniteStock = isInfinite;

        var anchor = crateGo.transform.Find("ItemAnchor");
        if (anchor == null)
        {
            var aGo = new GameObject("ItemAnchor");
            aGo.transform.SetParent(crateGo.transform, false);
            anchor = aGo.transform;
        }
        anchor.localPosition = new Vector3(0f, 0.85f, 0f);
        crateComp.itemAnchor = anchor;

        var badge = crateGo.GetComponent<CrateInventoryUI>();
        if (badge == null) badge = crateGo.GetComponentInChildren<CrateInventoryUI>();
        if (badge == null)
        {
            badge = crateGo.AddComponent<CrateInventoryUI>();
            badge.offset = new Vector3(0f, 0.85f, 0f);
        }
        badge.EnsureUI();

        string itemName = "SUPPLIES";
        if (crateComp.ingredientPrefab != null)
        {
            var hi = crateComp.ingredientPrefab.GetComponent<HoldableItem>();
            if (hi != null && !string.IsNullOrEmpty(hi.itemName)) itemName = hi.itemName;
            else itemName = crateComp.ingredientPrefab.name;
        }
        badge.UpdateStock(itemName, 8, 8, isInfinite);
        crateComp.inventoryUI = badge;
        EditorUtility.SetDirty(crateComp);

        var vis = GameObject.Find(visName);
        if (vis == null)
        {
            var foodContPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_FOOD_CONT);
            if (foodContPrefab != null)
            {
                vis = PrefabUtility.InstantiatePrefab(foodContPrefab) as GameObject;
                vis.name = visName;
            }
        }
        if (vis != null)
        {
            vis.transform.position = pos;
            vis.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            foreach (var c in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        return crateGo;
    }

    private static void SetupCookStation(string gameObjName, string visName, Vector3 pos, Vector3 visualScale)
    {
        var go = GameObject.Find(gameObjName);
        if (go != null)
        {
            go.transform.position = pos;
            go.transform.localScale = Vector3.one;

            var col = go.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.center = new Vector3(0f, 0.425f, 0f);
                col.size = new Vector3(1.4f, 0.85f, 0.8f);
            }
        }

        var vis = GameObject.Find(visName);
        if (vis != null)
        {
            vis.transform.position = pos;
            vis.transform.localScale = visualScale;
            foreach (var c in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }
    }

    private static void AlignCrate(string crateName, Vector3 pos, string visName)
    {
        var crateGo = GameObject.Find(crateName);
        if (crateGo == null) return;

        crateGo.transform.position = pos;
        var col = crateGo.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = new Vector3(0, 0.35f, 0);
            col.size = new Vector3(0.85f, 0.7f, 0.85f);
        }

        var badge = crateGo.GetComponentInChildren<CrateInventoryUI>();
        if (badge != null)
        {
            badge.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            badge.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);
        }

        var vis = GameObject.Find(visName);
        if (vis != null)
        {
            vis.transform.position = pos;
            vis.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
        }
    }

    private static void PolishCuttingBoard(Vector3 pos)
    {
        var cbStation = GameObject.Find("CuttingBoardStation");
        if (cbStation == null) return;

        cbStation.transform.position = pos;
        cbStation.transform.localScale = Vector3.one;

        var col = cbStation.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = new Vector3(0f, 0.25f, 0f);
            col.size = new Vector3(0.8f, 0.5f, 0.7f);
        }

        for (int i = cbStation.transform.childCount - 1; i >= 0; i--)
        {
            var child = cbStation.transform.GetChild(i);
            if (child.name == "BoardVisual" || child.name == "KnifeVisual")
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        var cbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_CUTTING_BOARD);
        if (cbPrefab != null)
        {
            var boardVis = PrefabUtility.InstantiatePrefab(cbPrefab) as GameObject;
            boardVis.name = "BoardVisual";
            boardVis.transform.SetParent(cbStation.transform, false);
            boardVis.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            boardVis.transform.localScale = SCALE_CUTTING_BOARD;
            foreach (var c in boardVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        var knifePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_KNIFE);
        Transform knifeTransform = null;
        if (knifePrefab != null)
        {
            var knifeVis = PrefabUtility.InstantiatePrefab(knifePrefab) as GameObject;
            knifeVis.name = "KnifeVisual";
            knifeVis.transform.SetParent(cbStation.transform, false);
            knifeVis.transform.localPosition = new Vector3(0.24f, 0.02f, 0f);
            knifeVis.transform.localRotation = Quaternion.Euler(-90f, 0f, 90f);
            knifeVis.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            knifeTransform = knifeVis.transform;
            foreach (var c in knifeVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        var cbComp = cbStation.GetComponent<CuttingBoard>();
        if (cbComp != null)
        {
            var anchor = cbStation.transform.Find("ItemAnchor");
            if (anchor == null)
            {
                var aGo = new GameObject("ItemAnchor");
                aGo.transform.SetParent(cbStation.transform, false);
                anchor = aGo.transform;
            }
            anchor.localPosition = new Vector3(0f, 0.03f, 0f);
            cbComp.itemAnchor = anchor;
            cbComp.knifeTransform = knifeTransform;
            EditorUtility.SetDirty(cbComp);
        }
    }

    private static void PolishCookingPot(Vector3 pos)
    {
        var potStation = GameObject.Find("CookingPotStation");
        if (potStation == null) return;

        potStation.transform.position = pos;
        potStation.transform.localScale = Vector3.one;

        var col = potStation.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = new Vector3(0f, 0.25f, 0f);
            col.size = new Vector3(0.8f, 0.5f, 0.7f);
        }

        for (int i = potStation.transform.childCount - 1; i >= 0; i--)
        {
            var child = potStation.transform.GetChild(i);
            if (child.name == "PotVisual") Object.DestroyImmediate(child.gameObject);
        }

        var potPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_POT);
        if (potPrefab != null)
        {
            var potVis = PrefabUtility.InstantiatePrefab(potPrefab) as GameObject;
            potVis.name = "PotVisual";
            potVis.transform.SetParent(potStation.transform, false);
            potVis.transform.localPosition = Vector3.zero;
            potVis.transform.localScale = SCALE_POT;
            foreach (var c in potVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        var potComp = potStation.GetComponent<CookingPot>();
        if (potComp != null)
        {
            var anchor = potStation.transform.Find("ItemAnchor");
            if (anchor == null)
            {
                var aGo = new GameObject("ItemAnchor");
                aGo.transform.SetParent(potStation.transform, false);
                anchor = aGo.transform;
            }
            anchor.localPosition = new Vector3(0f, 0.18f, 0f);
            potComp.itemAnchor = anchor;
            EditorUtility.SetDirty(potComp);
        }
    }

    private static void PolishRestockStation(Vector3 pos)
    {
        var restock = GameObject.Find("RestockStation");
        if (restock == null) return;

        restock.transform.position = pos;
        restock.transform.localScale = Vector3.one;

        var col = restock.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.9f, 0.9f, 0.7f);
        }

        for (int i = restock.transform.childCount - 1; i >= 0; i--)
        {
            var child = restock.transform.GetChild(i);
            if (child.name == "StandVisual" || child.name == "TextCanvas")
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        // Sleek compact counter
        var counterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_METAL_TABLE);
        if (counterPrefab != null)
        {
            var counterVis = PrefabUtility.InstantiatePrefab(counterPrefab) as GameObject;
            counterVis.name = "StandVisual";
            counterVis.transform.SetParent(restock.transform, false);
            counterVis.transform.localPosition = Vector3.zero;
            counterVis.transform.localScale = new Vector3(0.18f, 0.525f, 0.32f); // compact 1.1m counter
            foreach (var c in counterVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        // Clean Terminal UI Badge
        var canvasGo = new GameObject("TextCanvas");
        canvasGo.transform.SetParent(restock.transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        canvasGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var cs = canvasGo.AddComponent<CanvasScaler>();
        cs.dynamicPixelsPerUnit = 10;

        var textGo = new GameObject("Label");
        textGo.transform.SetParent(canvasGo.transform, false);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "<color=#FFCC00><b>SUPPLY TERMINAL</b></color>\n<size=18><color=#FFFFFF>[$20] Restock Box</color></size>";
        tmp.fontSize = 24;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(280, 80);

        var restockComp = restock.GetComponent<RestockStation>();
        if (restockComp != null)
        {
            var anchor = restock.transform.Find("ItemAnchor");
            if (anchor == null)
            {
                var aGo = new GameObject("ItemAnchor");
                aGo.transform.SetParent(restock.transform, false);
                anchor = aGo.transform;
            }
            anchor.localPosition = new Vector3(0f, 0.88f, 0f);
            restockComp.deliveryPoint = anchor;
            EditorUtility.SetDirty(restockComp);
        }
    }

    private static void PolishManagerStation()
    {
        var mgrGo = GameObject.Find("ManagerStation");
        if (mgrGo == null) return;

        var cp = mgrGo.transform.Find("ControlPanel");
        if (cp != null)
        {
            cp.localScale = new Vector3(1.2f, 0.08f, 0.6f);
            var mr = cp.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Stainless_Mat.mat");
                if (mat != null) mr.sharedMaterial = mat;
            }
        }
    }

    // =========================================================================
    // 3. LEVEL 1: COZY RETRO DINER
    // =========================================================================
    public static void PolishLevel1()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        Debug.Log("[MasterLevelPolisher] Polishing Level 1 (Cozy Retro Diner)...");

        // Clean up legacy outdoor Scenery that clutters Level 1
        var scenery = GameObject.Find("Scenery");
        if (scenery != null) Object.DestroyImmediate(scenery);

        // Standardize spawns and OrderWindow to room coordinates
        MoveObject("CustomerSpawn", new Vector3(0f, 0f, -8.5f));
        MoveObject("BlindSpawn",    new Vector3(0f, 0f, -5.0f));
        MoveObject("DeafSpawn",     new Vector3(0f, 0f,  5.5f));
        MoveObject("MuteSpawn",     new Vector3(5.5f, 0f, 2.0f));

        var ow = GameObject.Find("OrderWindow");
        if (ow != null)
        {
            ow.transform.position = new Vector3(0f, 0f, 2.0f);
            var csp = ow.transform.Find("CustomerStandPoint");
            if (csp != null) csp.localPosition = new Vector3(0f, 0f, -1.8f);
        }

        // Align Room origin if needed
        var gen = GameObject.Find("Level1_Generated");
        if (gen != null && gen.transform.position != Vector3.zero)
        {
            gen.transform.position = Vector3.zero;
        }

        var floor = GameObject.Find("Floor");
        if (floor != null) floor.transform.position = Vector3.zero;

        ApplyThemedSurfaces("Diner_Floor_Mat", "Diner_Wall_Mat");

        // Cook row: Stoves on flanks, prep counters in middle with 1.6m walkway
        PolishKitchen(scene, -4.2f, -1.6f, 1.6f, 4.2f, 1);

        // 3 Dining Tables in cozy row
        AlignDiningTable("DiningTable_1", "Dining_Vis_1", new Vector3(-3.8f, 0.12f, -3.2f), "DarkWood_Mat");
        AlignDiningTable("DiningTable_2", "Dining_Vis_2", new Vector3( 0.0f, 0.12f, -3.2f), "DarkWood_Mat");
        AlignDiningTable("DiningTable_3", "Dining_Vis_3", new Vector3( 3.8f, 0.12f, -3.2f), "DarkWood_Mat");

        // Main Camera & Lighting
        SetupCameraAndLighting(new Color(1f, 0.94f, 0.85f), 1.2f);

        BakeNavMesh(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MasterLevelPolisher] Level 1 Polish Complete!");
    }

    // =========================================================================
    // 4. LEVEL 2: MODERN BISTRO (LINE-OF-SIGHT INTERRUPTION REDESIGN)
    // =========================================================================
    public static void PolishLevel2()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level2.unity", OpenSceneMode.Single);
        Debug.Log("[MasterLevelPolisher] Polishing Level 2 (Modern Bistro with Line-of-Sight Occlusion)...");

        ApplyThemedSurfaces("Bistro_Floor_Mat", "Bistro_Wall_Mat");

        // 1. Standardize Player & Customer Spawns
        MoveObject("CustomerSpawn", new Vector3(0f, 0f, -8.5f));
        MoveObject("BlindSpawn",    new Vector3(-2.0f, 0f, -3.0f)); // Centered in open dining hall
        MoveObject("DeafSpawn",     new Vector3(-2.8f, 0f, 5.3f));  // In kitchen prep aisle
        MoveObject("MuteSpawn",     new Vector3(1.5f, 0f, -1.5f));  // Near dining hall / corridor threshold

        // 2. Order Station: Dedicated Bistro Order & Host Counter in the Dining Room
        // Customer stands in dining room facing the counter & menu board (NOT looking into the kitchen)
        // Blind Waiter takes orders directly in the dining room without entering the kitchen maze
        var ow = GameObject.Find("OrderWindow");
        if (ow != null)
        {
            ow.transform.position = new Vector3(-3.5f, 0f, 0.0f);
            ow.transform.localScale = Vector3.one;
            var col = ow.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.center = new Vector3(0f, 0.45f, 0f);
                col.size = new Vector3(2.0f, 0.9f, 0.6f);
            }
            var csp = ow.transform.Find("CustomerStandPoint");
            if (csp != null) csp.localPosition = new Vector3(0f, 0f, -1.4f); // world (-3.5, 0, -1.4)

            // Clean up old visuals if present
            for (int i = ow.transform.childCount - 1; i >= 0; i--)
            {
                var ch = ow.transform.GetChild(i);
                if (ch.name == "CounterVisual" || ch.name == "OrderSignCanvas" || ch.name == "MenuBoard")
                {
                    Object.DestroyImmediate(ch.gameObject);
                }
            }

            // Authentic wooden host / order counter in the dining room
            var counterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_METAL_TABLE);
            if (counterPrefab != null)
            {
                var cVis = PrefabUtility.InstantiatePrefab(counterPrefab) as GameObject;
                cVis.name = "CounterVisual";
                cVis.transform.SetParent(ow.transform, false);
                cVis.transform.localPosition = Vector3.zero;
                cVis.transform.localScale = new Vector3(0.32f, 0.525f, 0.36f);
                foreach (var c in cVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                SetMaterial(cVis, $"{MAT_DIR}/DarkWood_Mat.mat");
            }

            // Hanging Bistro Menu & Order Signboard above counter
            var canvasGo = new GameObject("OrderSignCanvas");
            canvasGo.transform.SetParent(ow.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            canvasGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var cs = canvasGo.AddComponent<CanvasScaler>();
            cs.dynamicPixelsPerUnit = 10;

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(canvasGo.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "<color=#FFCC00><b>ORDER COUNTER</b></color>\n<size=15><color=#FFFFFF>Welcome! Order Here</color></size>";
            tmp.fontSize = 24;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(300, 70);
        }

        // 3. Clean up legacy / duplicate appliances
        var hob3 = GameObject.Find("CookingHob_3");
        if (hob3 != null) Object.DestroyImmediate(hob3);
        var hob4 = GameObject.Find("CookingHob_4");
        if (hob4 != null) Object.DestroyImmediate(hob4);

        // 4. Build Full-Height Architectural Line-of-Sight Partition Walls
        // Solid divider wall separates kitchen entirely from dining room - no view into kitchen
        BuildBistroLineOfSightWalls();

        // 5. Kitchen: Cook & Prep Row along Z = 3.6m inside Kitchen Wing
        PolishKitchen(scene, -5.0f, -3.0f, -1.0f, 5.5f, 2, 3.6f);

        // 6. 4 Dining Tables in spacious dining room layout (clean, open navigation for Blind Waiter)
        AlignDiningTable("DiningTable_1", "Dining_Vis_1", new Vector3(-4.2f, 0.12f, -3.5f), "DarkWood_Mat");
        AlignDiningTable("DiningTable_2", "Dining_Vis_2", new Vector3(-0.5f, 0.12f, -3.5f), "DarkWood_Mat");
        AlignDiningTable("DiningTable_3", "Dining_Vis_3", new Vector3(-4.2f, 0.12f, -6.5f), "DarkWood_Mat");
        AlignDiningTable("DiningTable_4", "Dining_Vis_4", new Vector3(-0.5f, 0.12f, -6.5f), "DarkWood_Mat");

        SetupCameraAndLighting(new Color(1f, 0.90f, 0.80f), 1.15f);

        BakeNavMesh(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("<color=green>[MasterLevelPolisher] Level 2 Polish with Line-of-Sight Occlusion Complete!</color>");
    }

    private static void BuildBistroLineOfSightWalls()
    {
        // 1. Clean up old obstacles
        var oldObstacles = GameObject.Find("Bistro_Obstacles");
        if (oldObstacles != null) Object.DestroyImmediate(oldObstacles);

        var oldPart = GameObject.Find("Bistro_Partitions");
        if (oldPart != null) Object.DestroyImmediate(oldPart);

        var partRoot = new GameObject("Bistro_Partitions");

        // Clean up CounterDivider in Level1_Generated if present
        var gen = GameObject.Find("Level1_Generated");
        if (gen != null)
        {
            var cd = gen.transform.Find("CounterDivider");
            if (cd != null) Object.DestroyImmediate(cd.gameObject);
        }

        // 2. Kitchen Dividing Wall with Serving Pass Hatch:
        // Spans West Wall (X = -7.0m) to X = 1.4m at Z = 1.2m
        // A) Solid dividing wall section on the left behind Order Counter (X from -7.0m to 0.0m)
        var divWallSolid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        divWallSolid.name = "Wall_Divider_Solid";
        divWallSolid.transform.SetParent(partRoot.transform, false);
        divWallSolid.transform.position = new Vector3(-3.5f, 1.75f, 1.2f);
        divWallSolid.transform.localScale = new Vector3(7.0f, 3.5f, 0.35f);
        SetMaterial(divWallSolid, $"{MAT_DIR}/Bistro_Wall_Mat.mat");

        // Decorative wooden chalkboard menu on the solid wall behind the order counter
        var menuBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        menuBoard.name = "Menu_Chalkboard";
        menuBoard.transform.SetParent(partRoot.transform, false);
        menuBoard.transform.position = new Vector3(-3.5f, 2.0f, 1.0f);
        menuBoard.transform.localScale = new Vector3(2.4f, 1.3f, 0.06f);
        Object.DestroyImmediate(menuBoard.GetComponent<Collider>());
        SetMaterial(menuBoard, $"{MAT_DIR}/DarkWood_Mat.mat");

        // B) The Serving Pass Hole in the Wall (X from 0.0m to 1.2m at Z = 1.2m)
        // Lower wall under the pass counter (Y from 0 to 0.85m)
        var passLower = GameObject.CreatePrimitive(PrimitiveType.Cube);
        passLower.name = "Wall_Pass_Lower";
        passLower.transform.SetParent(partRoot.transform, false);
        passLower.transform.position = new Vector3(0.6f, 0.425f, 1.2f);
        passLower.transform.localScale = new Vector3(1.2f, 0.85f, 0.35f);
        SetMaterial(passLower, $"{MAT_DIR}/Bistro_Wall_Mat.mat");

        // Upper wall header above the pass hatch (Y from 1.95m to 3.5m)
        var passHeader = GameObject.CreatePrimitive(PrimitiveType.Cube);
        passHeader.name = "Wall_Pass_Header";
        passHeader.transform.SetParent(partRoot.transform, false);
        passHeader.transform.position = new Vector3(0.6f, 2.725f, 1.2f);
        passHeader.transform.localScale = new Vector3(1.2f, 1.55f, 0.35f);
        SetMaterial(passHeader, $"{MAT_DIR}/Bistro_Wall_Mat.mat");

        // Framed Wooden Pass Lintel & Counter Sill
        var passLedge = GameObject.CreatePrimitive(PrimitiveType.Cube);
        passLedge.name = "Pass_Counter_Ledge";
        passLedge.transform.SetParent(partRoot.transform, false);
        passLedge.transform.position = new Vector3(0.6f, 0.85f, 1.2f);
        passLedge.transform.localScale = new Vector3(1.35f, 0.08f, 0.75f);
        SetMaterial(passLedge, $"{MAT_DIR}/DarkWood_Mat.mat");

        var passLintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        passLintel.name = "Pass_Top_Lintel";
        passLintel.transform.SetParent(partRoot.transform, false);
        passLintel.transform.position = new Vector3(0.6f, 1.95f, 1.2f);
        passLintel.transform.localScale = new Vector3(1.35f, 0.15f, 0.45f);
        SetMaterial(passLintel, $"{MAT_DIR}/DarkWood_Mat.mat");

        // Pass West Baffle: Interior kitchen baffle wall at X = 0.0m running North from Z = 1.2m to 2.8m
        // Fully blocks line of sight looking west from the dining pass into the Chef's kitchen station
        var passWestBaffle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        passWestBaffle.name = "Pass_West_Baffle";
        passWestBaffle.transform.SetParent(partRoot.transform, false);
        passWestBaffle.transform.position = new Vector3(0.0f, 1.75f, 2.0f);
        passWestBaffle.transform.localScale = new Vector3(0.25f, 3.5f, 1.6f);
        SetMaterial(passWestBaffle, $"{MAT_DIR}/Bistro_Wall_Mat.mat");

        // 3. Food Serving Pass Counter Table (Appliance / Table) embedded directly in the pass hatch
        // Chef can place plated dishes here from kitchen side; Blind Waiter picks them up from dining room side
        var passTable = GameObject.Find("ServingPass_Counter");
        if (passTable == null)
        {
            passTable = new GameObject("ServingPass_Counter");
            passTable.transform.position = new Vector3(0.6f, 0f, 1.2f);
            var col = passTable.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.425f, 0f);
            col.size = new Vector3(1.2f, 0.85f, 0.7f);

            var tableComp = passTable.AddComponent<Table>();
            var anchor = new GameObject("ItemAnchor");
            anchor.transform.SetParent(passTable.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.88f, 0f);
            tableComp.itemAnchor = anchor.transform;

            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_METAL_TABLE);
            if (tablePrefab != null)
            {
                var vis = PrefabUtility.InstantiatePrefab(tablePrefab) as GameObject;
                vis.name = "PassTableVisual";
                vis.transform.SetParent(passTable.transform, false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localScale = new Vector3(0.18f, 0.525f, 0.34f);
                foreach (var c in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                SetMaterial(vis, $"{MAT_DIR}/DarkWood_Mat.mat");
            }
        }
        else
        {
            passTable.transform.position = new Vector3(0.6f, 0f, 1.2f);
        }

        // Serving Pass overhead signage
        for (int i = passTable.transform.childCount - 1; i >= 0; i--)
        {
            var ch = passTable.transform.GetChild(i);
            if (ch.name == "PassSignCanvas") Object.DestroyImmediate(ch.gameObject);
        }
        var passCanvasGo = new GameObject("PassSignCanvas");
        passCanvasGo.transform.SetParent(passTable.transform, false);
        passCanvasGo.transform.localPosition = new Vector3(0f, 2.15f, -0.2f);
        passCanvasGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

        var pCanvas = passCanvasGo.AddComponent<Canvas>();
        pCanvas.renderMode = RenderMode.WorldSpace;
        var pCs = passCanvasGo.AddComponent<CanvasScaler>();
        pCs.dynamicPixelsPerUnit = 10;

        var pTextGo = new GameObject("Label");
        pTextGo.transform.SetParent(passCanvasGo.transform, false);
        var pTmp = pTextGo.AddComponent<TextMeshProUGUI>();
        pTmp.text = "<color=#FFCC00><b>SERVING PASS</b></color>\n<size=14><color=#FFFFFF>Food Pickup</color></size>";
        pTmp.fontSize = 22;
        pTmp.alignment = TextAlignmentOptions.Center;
        pTmp.rectTransform.sizeDelta = new Vector2(260, 60);

        // 4. Wall_Corner_Baffle: Solid corner baffle wall along X = 1.4m extending North from Z = 1.2m to 5.4m
        var baffleWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baffleWall.name = "Wall_Corner_Baffle";
        baffleWall.transform.SetParent(partRoot.transform, false);
        baffleWall.transform.position = new Vector3(1.4f, 1.75f, 3.3f);
        baffleWall.transform.localScale = new Vector3(0.35f, 3.5f, 4.2f);
        SetMaterial(baffleWall, $"{MAT_DIR}/Bistro_Wall_Mat.mat");

        // 4. Wooden Architectural Corner Columns
        var post1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post1.name = "Post_Divider_Corner";
        post1.transform.SetParent(partRoot.transform, false);
        post1.transform.position = new Vector3(1.4f, 1.75f, 1.2f);
        post1.transform.localScale = new Vector3(0.45f, 3.55f, 0.45f);
        SetMaterial(post1, $"{MAT_DIR}/DarkWood_Mat.mat");

        var post2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post2.name = "Post_Baffle_End";
        post2.transform.SetParent(partRoot.transform, false);
        post2.transform.position = new Vector3(1.4f, 1.75f, 5.4f);
        post2.transform.localScale = new Vector3(0.45f, 3.55f, 0.45f);
        SetMaterial(post2, $"{MAT_DIR}/DarkWood_Mat.mat");

        // 5. Decorative Bistro Planter in Hallway along the Baffle Wall
        CreatePlanterDivider(partRoot, "Hallway_Planter", new Vector3(2.2f, 0f, 3.3f));
    }

    private static void CreatePlanterDivider(GameObject parent, string name, Vector3 pos)
    {
        var planterGo = new GameObject(name);
        planterGo.transform.SetParent(parent.transform, false);
        planterGo.transform.position = pos;

        var col = planterGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.45f, 0f);
        col.size = new Vector3(0.9f, 0.8f, 0.45f);

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "WoodTrough";
        box.transform.SetParent(planterGo.transform, false);
        box.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        box.transform.localScale = new Vector3(0.9f, 0.65f, 0.45f);
        Object.DestroyImmediate(box.GetComponent<Collider>());
        SetMaterial(box, $"{MAT_DIR}/BistroPlanter_Mat.mat");

        var bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_BUSH);
        if (bushPrefab != null)
        {
            var bush = PrefabUtility.InstantiatePrefab(bushPrefab) as GameObject;
            bush.name = "Foliage";
            bush.transform.SetParent(planterGo.transform, false);
            bush.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            bush.transform.localScale = new Vector3(0.6f, 0.55f, 0.55f);
            foreach (var c in bush.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            SetMaterial(bush, $"{MAT_DIR}/Foliage_Mat.mat");
        }
    }

    // =========================================================================
    // 5. LEVEL 3: GRAND BANQUET RESTAURANT (PACKED DINING OBSTACLES REDESIGN)
    // =========================================================================
    public static void PolishLevel3()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level3.unity", OpenSceneMode.Single);
        Debug.Log("[MasterLevelPolisher] Polishing Level 3 (Grand Banquet Restaurant - Cluttered Dining Room)...");

        ApplyThemedSurfaces("Grand_Floor_Mat", "Grand_Wall_Mat");

        // 1. High Capacity Kitchen
        PolishKitchen(scene, -4.5f, -1.8f, 1.8f, 4.5f, 3, 4.5f);

        // 2. Clean up legacy / duplicate appliances
        var hob3 = GameObject.Find("CookingHob_3");
        if (hob3 != null) Object.DestroyImmediate(hob3);
        var hob4 = GameObject.Find("CookingHob_4");
        if (hob4 != null) Object.DestroyImmediate(hob4);

        // 3. Setup Order Counter & Serving Pass along Z = 1.6m partition
        PolishBanquetReceptionAndServingPass();

        // 4. Align 5 Active Banquet Dining Tables with distinct royal tablecloths, table number signs & formal chairs
        AlignBanquetDiningTable("DiningTable_1", "Dining_Vis_1", new Vector3(-4.5f, 0.12f, -1.8f), 1);
        AlignBanquetDiningTable("DiningTable_2", "Dining_Vis_2", new Vector3( 4.5f, 0.12f, -1.8f), 2);
        AlignBanquetDiningTable("DiningTable_3", "Dining_Vis_3", new Vector3(-4.5f, 0.12f, -5.8f), 3);
        AlignBanquetDiningTable("DiningTable_4", "Dining_Vis_4", new Vector3( 4.5f, 0.12f, -5.8f), 4);
        AlignBanquetDiningTable("DiningTable_5", "Dining_Vis_5", new Vector3( 0.0f, 0.12f, -4.0f), 5, isVIP: true);

        // 5. Build Packed Obstacle Course in Dining Room:
        // Weathered tables with boxes, stacks of chairs, loose stools, room dividers, planters, barrels, trolley
        BuildBanquetObstacles();

        // 6. Camera & Lighting
        SetupBanquetCameraAndLighting();

        // 7. NavMesh Bake
        BakeNavMesh(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("<color=green>[MasterLevelPolisher] Level 3 Obstacle Redesign Complete!</color>");
    }

    private static void PolishBanquetReceptionAndServingPass()
    {
        // Reception / Order Counter at X = -2.5, Z = 1.6
        var ow = GameObject.Find("OrderWindow");
        if (ow != null)
        {
            ow.transform.position = new Vector3(-2.5f, 0f, 1.6f);
            var col = ow.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.center = new Vector3(0f, 0.45f, 0f);
                col.size = new Vector3(2.0f, 0.9f, 0.6f);
            }
            var csp = ow.transform.Find("CustomerStandPoint");
            if (csp != null) csp.localPosition = new Vector3(0f, 0f, -1.2f); // world (-2.5, 0, 0.4)

            // Clean up old visuals if present
            for (int i = ow.transform.childCount - 1; i >= 0; i--)
            {
                var ch = ow.transform.GetChild(i);
                if (ch.name == "CounterVisual" || ch.name == "OrderSignCanvas")
                {
                    Object.DestroyImmediate(ch.gameObject);
                }
            }

            var counterGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counterGo.name = "CounterVisual";
            counterGo.transform.SetParent(ow.transform, false);
            counterGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            counterGo.transform.localScale = new Vector3(2.0f, 0.9f, 0.6f);
            Object.DestroyImmediate(counterGo.GetComponent<Collider>());
            SetMaterial(counterGo, $"{MAT_DIR}/ClassicalMarble_Mat.mat");

            var canvasGo = new GameObject("OrderSignCanvas");
            canvasGo.transform.SetParent(ow.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            canvasGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var cs = canvasGo.AddComponent<CanvasScaler>();
            cs.dynamicPixelsPerUnit = 10;

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(canvasGo.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "<color=#FFD700><b>BANQUET RECEPTION</b></color>\n<size=15><color=#FFFFFF>Order Here</color></size>";
            tmp.fontSize = 24;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(320, 70);
        }

        // Serving Pass Counter at X = 1.5, Z = 1.6
        var pass = GameObject.Find("ServingPass_Counter");
        if (pass == null)
        {
            pass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pass.name = "ServingPass_Counter";
        }
        pass.transform.position = new Vector3(1.5f, 0f, 1.6f);
        pass.transform.localScale = new Vector3(2.0f, 0.9f, 0.6f);

        var passMr = pass.GetComponent<MeshRenderer>();
        if (passMr != null) passMr.enabled = true;
        SetMaterial(pass, $"{MAT_DIR}/ClassicalMarble_Mat.mat");

        var passCol = pass.GetComponent<BoxCollider>();
        if (passCol != null)
        {
            passCol.center = new Vector3(0f, 0.45f, 0f);
            passCol.size = Vector3.one;
        }

        var tableComp = pass.GetComponent<Table>();
        if (tableComp == null) tableComp = pass.AddComponent<Table>();

        var netObj = pass.GetComponent<NetworkObject>();
        if (netObj == null) netObj = pass.AddComponent<NetworkObject>();

        var anchor = pass.transform.Find("ItemAnchor");
        if (anchor == null)
        {
            var aGo = new GameObject("ItemAnchor");
            aGo.transform.SetParent(pass.transform, false);
            anchor = aGo.transform;
        }
        anchor.localPosition = new Vector3(0f, 0.55f, 0f);
        tableComp.itemAnchor = anchor;

        var passCanvas = pass.transform.Find("ServingSignCanvas");
        if (passCanvas == null)
        {
            var pcGo = new GameObject("ServingSignCanvas");
            pcGo.transform.SetParent(pass.transform, false);
            pcGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            pcGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);

            var cv = pcGo.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            var cs = pcGo.AddComponent<CanvasScaler>();
            cs.dynamicPixelsPerUnit = 10;

            var tGo = new GameObject("Label");
            tGo.transform.SetParent(pcGo.transform, false);
            var tmp2 = tGo.AddComponent<TextMeshProUGUI>();
            tmp2.text = "<color=#00FFCC><b>SERVING PASS</b></color>\n<size=15><color=#FFFFFF>Food Pickup</color></size>";
            tmp2.fontSize = 24;
            tmp2.alignment = TextAlignmentOptions.Center;
            tmp2.rectTransform.sizeDelta = new Vector2(300, 70);
        }

        // Clean up / adjust old CounterDivider
        var oldCounter = GameObject.Find("CounterDivider");
        if (oldCounter != null)
        {
            var cc = oldCounter.transform.Find("CounterCollider");
            if (cc != null)
            {
                cc.position = new Vector3(-5.25f, 0.45f, 1.6f);
                cc.localScale = new Vector3(3.5f, 0.9f, 0.6f);
            }
            for (int i = 0; i < oldCounter.transform.childCount; i++)
            {
                var ch = oldCounter.transform.GetChild(i);
                if (ch.name.StartsWith("MetalTable_"))
                {
                    ch.gameObject.SetActive(false);
                }
            }
        }
    }

    private static void AlignBanquetDiningTable(string tableName, string visName, Vector3 pos, int tableNum, bool isVIP = false)
    {
        var tableGo = GameObject.Find(tableName);
        if (tableGo == null)
        {
            tableGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tableGo.name = tableName;
        }

        tableGo.transform.position = pos;
        tableGo.transform.localScale = Vector3.one;

        var mr = tableGo.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        var col = tableGo.GetComponent<BoxCollider>();
        if (col == null) col = tableGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.4f, 0);
        col.size = new Vector3(1.4f, 0.8f, 1.4f);

        var tableComp = tableGo.GetComponent<Table>();
        if (tableComp == null) tableComp = tableGo.AddComponent<Table>();

        var netObj = tableGo.GetComponent<Fusion.NetworkObject>();
        if (netObj == null) netObj = tableGo.AddComponent<Fusion.NetworkObject>();

        var ringer = tableGo.GetComponent<Ringer>();
        if (ringer == null) ringer = tableGo.AddComponent<Ringer>();

        var anchor = tableGo.transform.Find("ItemAnchor");
        if (anchor == null)
        {
            var aGo = new GameObject("ItemAnchor");
            aGo.transform.SetParent(tableGo.transform, false);
            anchor = aGo.transform;
        }
        anchor.localPosition = new Vector3(0f, 0.88f, 0f);
        tableComp.itemAnchor = anchor;

        var seat = tableGo.transform.Find("SeatPosition");
        if (seat == null)
        {
            var sGo = new GameObject("SeatPosition");
            sGo.transform.SetParent(tableGo.transform, false);
            seat = sGo.transform;
        }
        seat.localPosition = new Vector3(0f, -0.08f, -1.25f);
        tableComp.seatPosition = seat;
        EditorUtility.SetDirty(tableComp);

        // Visual Presentation: Luxurious Banquet Table Setup
        var dinVisRoot = GameObject.Find("DiningVisuals");
        if (dinVisRoot == null) dinVisRoot = new GameObject("DiningVisuals");

        var visRoot = dinVisRoot.transform.Find(visName + "_Group");
        if (visRoot != null) Object.DestroyImmediate(visRoot.gameObject);

        // Also clean up any legacy objects
        var oldT = dinVisRoot.transform.Find(visName + "_Table");
        if (oldT != null) Object.DestroyImmediate(oldT.gameObject);
        var oldC = dinVisRoot.transform.Find(visName + "_Chair");
        if (oldC != null) Object.DestroyImmediate(oldC.gameObject);

        var groupGo = new GameObject(visName + "_Group");
        groupGo.transform.SetParent(dinVisRoot.transform, false);
        groupGo.transform.position = pos;

        // 1. Tablecloth Base: Draped Velvet Banquet Cloth
        var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cloth.name = "Tablecloth";
        cloth.transform.SetParent(groupGo.transform, false);
        cloth.transform.localPosition = new Vector3(0f, 0.425f, 0f);
        cloth.transform.localScale = new Vector3(1.5f, 0.85f, 1.5f);
        Object.DestroyImmediate(cloth.GetComponent<Collider>());
        SetMaterial(cloth, isVIP ? $"{MAT_DIR}/GrandGold_Mat.mat" : $"{MAT_DIR}/BanquetTablecloth_Red_Mat.mat");

        // 2. Gold Accent Runner
        var runner = GameObject.CreatePrimitive(PrimitiveType.Cube);
        runner.name = "TableRunner";
        runner.transform.SetParent(groupGo.transform, false);
        runner.transform.localPosition = new Vector3(0f, 0.86f, 0f);
        runner.transform.localScale = new Vector3(0.5f, 0.02f, 1.52f);
        Object.DestroyImmediate(runner.GetComponent<Collider>());
        SetMaterial(runner, $"{MAT_DIR}/BanquetGoldTrim_Mat.mat");

        // 3. Centerpiece / Candle Lamp Stand with Floating 3D Table Number
        var centerStand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        centerStand.name = "CenterpieceStand";
        centerStand.transform.SetParent(groupGo.transform, false);
        centerStand.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        centerStand.transform.localScale = new Vector3(0.18f, 0.1f, 0.18f);
        Object.DestroyImmediate(centerStand.GetComponent<Collider>());
        SetMaterial(centerStand, $"{MAT_DIR}/BanquetGoldTrim_Mat.mat");

        var candle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        candle.name = "Candle";
        candle.transform.SetParent(groupGo.transform, false);
        candle.transform.localPosition = new Vector3(0f, 1.08f, 0f);
        candle.transform.localScale = new Vector3(0.08f, 0.15f, 0.08f);
        Object.DestroyImmediate(candle.GetComponent<Collider>());
        SetMaterial(candle, $"{MAT_DIR}/BanquetPorcelain_Mat.mat");

        // Table Number Plaque Canvas
        var canvasGo = new GameObject("TableNumberSign");
        canvasGo.transform.SetParent(groupGo.transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.transform.localScale = Vector3.one * 0.015f;
        var tmp = canvasGo.AddComponent<TextMeshProUGUI>();
        tmp.text = isVIP ? "<color=#FFD700><b>VIP TABLE 5</b></color>" : $"<color=#FFD700><b>TABLE {tableNum}</b></color>";
        tmp.fontSize = 26;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(240, 60);

        // 4. White Dinner Plates
        var plateL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plateL.name = "Plate_L";
        plateL.transform.SetParent(groupGo.transform, false);
        plateL.transform.localPosition = new Vector3(-0.45f, 0.86f, -0.4f);
        plateL.transform.localScale = new Vector3(0.28f, 0.015f, 0.28f);
        Object.DestroyImmediate(plateL.GetComponent<Collider>());
        SetMaterial(plateL, $"{MAT_DIR}/BanquetPorcelain_Mat.mat");

        var plateR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plateR.name = "Plate_R";
        plateR.transform.SetParent(groupGo.transform, false);
        plateR.transform.localPosition = new Vector3(0.45f, 0.86f, -0.4f);
        plateR.transform.localScale = new Vector3(0.28f, 0.015f, 0.28f);
        Object.DestroyImmediate(plateR.GetComponent<Collider>());
        SetMaterial(plateR, $"{MAT_DIR}/BanquetPorcelain_Mat.mat");

        // 5. Formal Guest Dining Chair neatly placed at SeatPosition
        var chairGo = new GameObject("GuestChair");
        chairGo.transform.SetParent(groupGo.transform, false);
        chairGo.transform.localPosition = new Vector3(0f, 0f, -1.25f);

        var seatCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seatCube.name = "ChairSeat";
        seatCube.transform.SetParent(chairGo.transform, false);
        seatCube.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        seatCube.transform.localScale = new Vector3(0.5f, 0.1f, 0.5f);
        Object.DestroyImmediate(seatCube.GetComponent<Collider>());
        SetMaterial(seatCube, isVIP ? $"{MAT_DIR}/GrandGold_Mat.mat" : $"{MAT_DIR}/BanquetTablecloth_Red_Mat.mat");

        var backCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backCube.name = "ChairBack";
        backCube.transform.SetParent(chairGo.transform, false);
        backCube.transform.localPosition = new Vector3(0f, 0.8f, -0.2f);
        backCube.transform.localScale = new Vector3(0.5f, 0.65f, 0.08f);
        Object.DestroyImmediate(backCube.GetComponent<Collider>());
        SetMaterial(backCube, isVIP ? $"{MAT_DIR}/GrandGold_Mat.mat" : $"{MAT_DIR}/BanquetTablecloth_Red_Mat.mat");

        for (int lx = -1; lx <= 1; lx += 2)
        {
            for (int lz = -1; lz <= 1; lz += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = $"ChairLeg_{lx}_{lz}";
                leg.transform.SetParent(chairGo.transform, false);
                leg.transform.localPosition = new Vector3(lx * 0.2f, 0.225f, lz * 0.2f);
                leg.transform.localScale = new Vector3(0.04f, 0.225f, 0.04f);
                Object.DestroyImmediate(leg.GetComponent<Collider>());
                SetMaterial(leg, $"{MAT_DIR}/BanquetGoldTrim_Mat.mat");
            }
        }
    }

    private static void BuildBanquetObstacles()
    {
        var obstaclesParent = GameObject.Find("Grand_Obstacles");
        if (obstaclesParent != null) Object.DestroyImmediate(obstaclesParent);
        obstaclesParent = new GameObject("Grand_Obstacles");

        // 1. Classical Marble Columns
        CreateClassicalColumn(obstaclesParent, "Grand_Left_Column",  new Vector3(-2.2f, 0f, -3.8f));
        CreateClassicalColumn(obstaclesParent, "Grand_Right_Column", new Vector3( 2.2f, 0f, -3.8f));

        // 2. Obstacle Utility & Storage Tables (Bare dark wood with supply boxes on top, NO tablecloth, NO numbers)
        CreateObstacleTable(obstaclesParent, "Obstacle_Table_NorthMid",    new Vector3( 0.0f, 0f,  0.8f),  0f, true);
        CreateObstacleTable(obstaclesParent, "Obstacle_Table_WestAisle",   new Vector3(-6.4f, 0f, -3.8f),  0f, true);
        CreateObstacleTable(obstaclesParent, "Obstacle_Table_EastStorage", new Vector3( 6.4f, 0f, -3.8f),  0f, false);

        // 3. Obstacle Chair Stacks & Loose Stools
        CreateObstacleChairStack(obstaclesParent, "Obstacle_ChairStack_MidNorth",  new Vector3( 0.0f, 0f, -1.8f),  15f, 3);
        CreateObstacleChairStack(obstaclesParent, "Obstacle_ChairStack_West",      new Vector3(-6.3f, 0f, -0.6f),   0f, 4);
        CreateObstacleChairStack(obstaclesParent, "Obstacle_ChairStack_East",      new Vector3( 6.3f, 0f, -0.6f),   0f, 4);
        CreateObstacleStoolCluster(obstaclesParent, "Obstacle_Stools_CenterSouth", new Vector3(-2.2f, 0f, -7.2f),  20f);
        CreateObstacleChairStack(obstaclesParent, "Obstacle_ChairStack_SouthEast", new Vector3( 2.2f, 0f, -7.2f), -10f, 4);

        // 4. Potted Indoor Ficus & Palm Planters
        CreateObstaclePlanter(obstaclesParent, "Obstacle_Planter_NW", new Vector3(-4.5f, 0f,  0.6f));
        CreateObstaclePlanter(obstaclesParent, "Obstacle_Planter_NE", new Vector3( 4.5f, 0f,  0.6f));
        CreateObstaclePlanter(obstaclesParent, "Obstacle_Planter_SE", new Vector3( 6.3f, 0f, -7.4f));

        // 5. Rustic Oak Wine Casks
        CreateObstacleCaskCluster(obstaclesParent, "Obstacle_Casks_SW", new Vector3(-6.3f, 0f, -7.4f));

        // 6. Banquet Service / Cleaning Trolley (East staff corridor)
        CreateObstacleServiceTrolley(obstaclesParent, "Obstacle_Trolley_SE", new Vector3( 6.3f, 0f,  0.6f), 0f);
    }

    private static void CreateObstacleTable(GameObject parent, string name, Vector3 pos, float rotY, bool withBoxes)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, withBoxes ? 0.6f : 0.425f, 0f);
        col.size = new Vector3(1.3f, withBoxes ? 1.2f : 0.85f, 0.75f);

        // Rough wooden tabletop
        var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
        top.name = "TableTop";
        top.transform.SetParent(go.transform, false);
        top.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        top.transform.localScale = new Vector3(1.3f, 0.08f, 0.75f);
        Object.DestroyImmediate(top.GetComponent<Collider>());
        SetMaterial(top, $"{MAT_DIR}/ObstacleWood_Mat.mat");

        // 4 rough wooden legs
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = $"Leg_{x}_{z}";
                leg.transform.SetParent(go.transform, false);
                leg.transform.localPosition = new Vector3(x * 0.55f, 0.38f, z * 0.28f);
                leg.transform.localScale = new Vector3(0.08f, 0.76f, 0.08f);
                Object.DestroyImmediate(leg.GetComponent<Collider>());
                SetMaterial(leg, $"{MAT_DIR}/ObstacleWood_Mat.mat");
            }
        }

        if (withBoxes)
        {
            var box1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box1.name = "SupplyBox_1";
            box1.transform.SetParent(go.transform, false);
            box1.transform.localPosition = new Vector3(-0.25f, 1.05f, 0.05f);
            box1.transform.localScale = new Vector3(0.45f, 0.4f, 0.45f);
            Object.DestroyImmediate(box1.GetComponent<Collider>());
            SetMaterial(box1, $"{MAT_DIR}/ObstacleCardboard_Mat.mat");

            var box2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box2.name = "SupplyBox_2";
            box2.transform.SetParent(go.transform, false);
            box2.transform.localPosition = new Vector3(0.28f, 1.02f, -0.05f);
            box2.transform.localScale = new Vector3(0.42f, 0.35f, 0.42f);
            box2.transform.localRotation = Quaternion.Euler(0, 15f, 0);
            Object.DestroyImmediate(box2.GetComponent<Collider>());
            SetMaterial(box2, $"{MAT_DIR}/ObstacleWood_Mat.mat");
        }
    }

    private static void CreateObstacleChairStack(GameObject parent, string name, Vector3 pos, float rotY, int count = 4)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.65f, 0f);
        col.size = new Vector3(0.6f, 1.3f, 0.6f);

        for (int i = 0; i < count; i++)
        {
            float yOff = i * 0.16f;
            float rotOff = i * 2.5f;

            var chairRoot = new GameObject($"StackedChair_{i}");
            chairRoot.transform.SetParent(go.transform, false);
            chairRoot.transform.localPosition = new Vector3(0f, yOff, 0f);
            chairRoot.transform.localRotation = Quaternion.Euler(0, rotOff, 0);

            var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seat.name = "Seat";
            seat.transform.SetParent(chairRoot.transform, false);
            seat.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            seat.transform.localScale = new Vector3(0.48f, 0.06f, 0.48f);
            Object.DestroyImmediate(seat.GetComponent<Collider>());
            SetMaterial(seat, $"{MAT_DIR}/ObstacleCanvas_Mat.mat");

            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Back";
            back.transform.SetParent(chairRoot.transform, false);
            back.transform.localPosition = new Vector3(0f, 0.78f, -0.21f);
            back.transform.localScale = new Vector3(0.44f, 0.55f, 0.05f);
            Object.DestroyImmediate(back.GetComponent<Collider>());
            SetMaterial(back, $"{MAT_DIR}/ObstacleMetal_Mat.mat");

            if (i == 0)
            {
                for (int lx = -1; lx <= 1; lx += 2)
                {
                    for (int lz = -1; lz <= 1; lz += 2)
                    {
                        var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        leg.name = $"Leg_{lx}_{lz}";
                        leg.transform.SetParent(chairRoot.transform, false);
                        leg.transform.localPosition = new Vector3(lx * 0.2f, 0.225f, lz * 0.2f);
                        leg.transform.localScale = new Vector3(0.035f, 0.225f, 0.035f);
                        Object.DestroyImmediate(leg.GetComponent<Collider>());
                        SetMaterial(leg, $"{MAT_DIR}/ObstacleMetal_Mat.mat");
                    }
                }
            }
        }
    }

    private static void CreateObstacleStoolCluster(GameObject parent, string name, Vector3 pos, float rotY)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.35f, 0f);
        col.size = new Vector3(0.85f, 0.7f, 0.55f);

        CreateSingleStool(go.transform, new Vector3(-0.2f, 0f, 0f), 10f);
        CreateSingleStool(go.transform, new Vector3(0.22f, 0f, 0.05f), -25f);
    }

    private static void CreateSingleStool(Transform parent, Vector3 localPos, float rotY)
    {
        var stoolGo = new GameObject("Stool");
        stoolGo.transform.SetParent(parent, false);
        stoolGo.transform.localPosition = localPos;
        stoolGo.transform.localRotation = Quaternion.Euler(0, rotY, 0);

        var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seat.name = "Seat";
        seat.transform.SetParent(stoolGo.transform, false);
        seat.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        seat.transform.localScale = new Vector3(0.38f, 0.06f, 0.38f);
        Object.DestroyImmediate(seat.GetComponent<Collider>());
        SetMaterial(seat, $"{MAT_DIR}/ObstacleWood_Mat.mat");

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = $"Leg_{x}_{z}";
                leg.transform.SetParent(stoolGo.transform, false);
                leg.transform.localPosition = new Vector3(x * 0.14f, 0.31f, z * 0.14f);
                leg.transform.localScale = new Vector3(0.04f, 0.31f, 0.04f);
                Object.DestroyImmediate(leg.GetComponent<Collider>());
                SetMaterial(leg, $"{MAT_DIR}/ObstacleWood_Mat.mat");
            }
        }
    }

    private static void CreateObstacleRoomDivider(GameObject parent, string name, Vector3 pos, float rotY)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.85f, 0f);
        col.size = new Vector3(1.6f, 1.7f, 0.25f);

        float[] xOffsets = { -0.52f, 0.0f, 0.52f };
        float[] zAngles = { -12f, 10f, -12f };
        for (int i = 0; i < 3; i++)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = $"Panel_{i}";
            panel.transform.SetParent(go.transform, false);
            panel.transform.localPosition = new Vector3(xOffsets[i], 0.85f, (i % 2 == 1) ? 0.06f : -0.06f);
            panel.transform.localRotation = Quaternion.Euler(0, zAngles[i], 0);
            panel.transform.localScale = new Vector3(0.5f, 1.7f, 0.05f);
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            SetMaterial(panel, $"{MAT_DIR}/ObstacleWood_Mat.mat");

            var lattice = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lattice.name = "Lattice";
            lattice.transform.SetParent(panel.transform, false);
            lattice.transform.localPosition = new Vector3(0f, 0f, 0f);
            lattice.transform.localScale = new Vector3(0.85f, 0.85f, 1.2f);
            Object.DestroyImmediate(lattice.GetComponent<Collider>());
            SetMaterial(lattice, $"{MAT_DIR}/BanquetGoldTrim_Mat.mat");
        }
    }

    private static void CreateObstaclePlanter(GameObject parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.75f, 0f);
        col.size = new Vector3(0.65f, 1.5f, 0.65f);

        var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pot.name = "Pot";
        pot.transform.SetParent(go.transform, false);
        pot.transform.localPosition = new Vector3(0f, 0.325f, 0f);
        pot.transform.localScale = new Vector3(0.6f, 0.325f, 0.6f);
        Object.DestroyImmediate(pot.GetComponent<Collider>());
        SetMaterial(pot, $"{MAT_DIR}/Terracotta_Mat.mat");

        var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bush.name = "Foliage";
        bush.transform.SetParent(go.transform, false);
        bush.transform.localPosition = new Vector3(0f, 1.0f, 0f);
        bush.transform.localScale = new Vector3(0.7f, 0.75f, 0.7f);
        Object.DestroyImmediate(bush.GetComponent<Collider>());
        SetMaterial(bush, $"{MAT_DIR}/Foliage_Mat.mat");
    }

    private static void CreateObstacleCaskCluster(GameObject parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.5f, 0f);
        col.size = new Vector3(0.85f, 1.0f, 0.85f);

        var barrel1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel1.name = "Barrel_1";
        barrel1.transform.SetParent(go.transform, false);
        barrel1.transform.localPosition = new Vector3(-0.15f, 0.5f, -0.15f);
        barrel1.transform.localScale = new Vector3(0.6f, 0.5f, 0.6f);
        Object.DestroyImmediate(barrel1.GetComponent<Collider>());
        SetMaterial(barrel1, $"{MAT_DIR}/ObstacleBarrel_Mat.mat");

        var barrel2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel2.name = "Barrel_2";
        barrel2.transform.SetParent(go.transform, false);
        barrel2.transform.localPosition = new Vector3(0.2f, 0.4f, 0.2f);
        barrel2.transform.localScale = new Vector3(0.52f, 0.4f, 0.52f);
        Object.DestroyImmediate(barrel2.GetComponent<Collider>());
        SetMaterial(barrel2, $"{MAT_DIR}/ObstacleBarrel_Mat.mat");
    }

    private static void CreateObstacleServiceTrolley(GameObject parent, string name, Vector3 pos, float rotY)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.45f, 0f);
        col.size = new Vector3(0.9f, 0.9f, 0.5f);

        for (int i = 0; i < 3; i++)
        {
            var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelf.name = $"Shelf_{i}";
            shelf.transform.SetParent(go.transform, false);
            shelf.transform.localPosition = new Vector3(0f, 0.15f + i * 0.35f, 0f);
            shelf.transform.localScale = new Vector3(0.9f, 0.04f, 0.5f);
            Object.DestroyImmediate(shelf.GetComponent<Collider>());
            SetMaterial(shelf, $"{MAT_DIR}/ObstacleMetal_Mat.mat");
        }

        var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "Handle";
        handle.transform.SetParent(go.transform, false);
        handle.transform.localPosition = new Vector3(0.48f, 0.75f, 0f);
        handle.transform.localScale = new Vector3(0.04f, 0.25f, 0.04f);
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        SetMaterial(handle, $"{MAT_DIR}/ObstacleMetal_Mat.mat");
    }

    private static void SetupBanquetCameraAndLighting()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 11.5f, -10.5f);
            cam.transform.rotation = Quaternion.Euler(46f, 0f, 0f);
        }

        var dirLight = GameObject.Find("Directional Light");
        if (dirLight != null)
        {
            var l = dirLight.GetComponent<Light>();
            if (l != null)
            {
                l.color = new Color(1f, 0.95f, 0.88f);
                l.intensity = 1.25f;
            }
        }
    }

    private static void CreateClassicalColumn(GameObject parent, string name, Vector3 pos)
    {
        var colGo = new GameObject(name);
        colGo.transform.SetParent(parent.transform, false);
        colGo.transform.position = pos;

        var col = colGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.75f, 0f);
        col.size = new Vector3(0.85f, 3.5f, 0.85f);

        var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plinth.name = "BasePlinth";
        plinth.transform.SetParent(colGo.transform, false);
        plinth.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        plinth.transform.localScale = new Vector3(0.85f, 0.7f, 0.85f);
        Object.DestroyImmediate(plinth.GetComponent<Collider>());
        SetMaterial(plinth, $"{MAT_DIR}/ClassicalMarble_Mat.mat");

        var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shaft.name = "ColumnShaft";
        shaft.transform.SetParent(colGo.transform, false);
        shaft.transform.localPosition = new Vector3(0f, 2.0f, 0f);
        shaft.transform.localScale = new Vector3(0.65f, 1.3f, 0.65f);
        Object.DestroyImmediate(shaft.GetComponent<Collider>());
        SetMaterial(shaft, $"{MAT_DIR}/ClassicalMarble_Mat.mat");

        var capital = GameObject.CreatePrimitive(PrimitiveType.Cube);
        capital.name = "GoldCapital";
        capital.transform.SetParent(colGo.transform, false);
        capital.transform.localPosition = new Vector3(0f, 3.35f, 0f);
        capital.transform.localScale = new Vector3(0.85f, 0.3f, 0.85f);
        Object.DestroyImmediate(capital.GetComponent<Collider>());
        SetMaterial(capital, $"{MAT_DIR}/GrandGold_Mat.mat");
    }

    // =========================================================================
    // 6. SHARED UTILITIES
    // =========================================================================
    private static void ApplyThemedSurfaces(string floorMatName, string wallMatName)
    {
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/{floorMatName}.mat");
        var wallMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/{wallMatName}.mat");

        var floor = GameObject.Find("Floor");
        if (floor != null && floorMat != null)
        {
            var mr = floor.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = floorMat;
        }

        string[] walls = { "Wall_North", "Wall_South_L", "Wall_South_R", "Wall_East", "Wall_West" };
        foreach (var w in walls)
        {
            var wallGo = GameObject.Find(w);
            if (wallGo != null && wallMat != null)
            {
                var mr = wallGo.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = wallMat;
            }
        }
    }

    private static void AlignDiningTable(string tableName, string visName, Vector3 pos, string themeMatName)
    {
        var tableGo = GameObject.Find(tableName);
        if (tableGo == null)
        {
            tableGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tableGo.name = tableName;
        }

        tableGo.transform.position = pos;
        tableGo.transform.localScale = new Vector3(1.4f, 0.8f, 1.4f);

        var mr = tableGo.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        var tableComp = tableGo.GetComponent<Table>();
        if (tableComp == null) tableComp = tableGo.AddComponent<Table>();

        var netObj = tableGo.GetComponent<Fusion.NetworkObject>();
        if (netObj == null) netObj = tableGo.AddComponent<Fusion.NetworkObject>();

        var ringer = tableGo.GetComponent<Ringer>();
        if (ringer == null) ringer = tableGo.AddComponent<Ringer>();

        var anchor = tableGo.transform.Find("ItemAnchor");
        if (anchor == null)
        {
            var aGo = new GameObject("ItemAnchor");
            aGo.transform.SetParent(tableGo.transform, false);
            anchor = aGo.transform;
        }
        anchor.localPosition = new Vector3(0f, 0.82f, 0f);
        tableComp.itemAnchor = anchor;

        var seat = tableGo.transform.Find("SeatPosition");
        if (seat == null)
        {
            var sGo = new GameObject("SeatPosition");
            sGo.transform.SetParent(tableGo.transform, false);
            seat = sGo.transform;
        }
        seat.localPosition = new Vector3(0f, -0.08f, -1.25f);
        tableComp.seatPosition = seat;
        EditorUtility.SetDirty(tableComp);

        var dinVisRoot = GameObject.Find("DiningVisuals");
        if (dinVisRoot == null) dinVisRoot = new GameObject("DiningVisuals");

        var tVis = dinVisRoot.transform.Find(visName + "_Table");
        if (tVis == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_DF_TABLE);
            if (prefab != null)
            {
                var tObj = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                tObj.name = visName + "_Table";
                tObj.transform.SetParent(dinVisRoot.transform, false);
                tVis = tObj.transform;
            }
        }
        if (tVis != null)
        {
            tVis.position = pos;
            tVis.localScale = SCALE_DINING_TABLE;
            SetMaterial(tVis.gameObject, $"{MAT_DIR}/{themeMatName}.mat");
            foreach (var c in tVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        var cVis = dinVisRoot.transform.Find(visName + "_Chair");
        if (cVis == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_DF_CHAIR);
            if (prefab != null)
            {
                var cObj = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                cObj.name = visName + "_Chair";
                cObj.transform.SetParent(dinVisRoot.transform, false);
                cVis = cObj.transform;
            }
        }
        if (cVis != null)
        {
            cVis.position = pos + new Vector3(0f, 0f, -0.95f);
            cVis.localScale = SCALE_DINING_CHAIR;
            SetMaterial(cVis.gameObject, $"{MAT_DIR}/DarkWood_Mat.mat");
            foreach (var c in cVis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }
    }

    private static void SetupCameraAndLighting(Color lightColor, float intensity)
    {
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 9.5f, -9.5f);
            cam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);
        }

        var dirLight = GameObject.Find("Directional Light");
        if (dirLight != null)
        {
            var l = dirLight.GetComponent<Light>();
            if (l != null)
            {
                l.color = lightColor;
                l.intensity = intensity;
                l.shadows = LightShadows.Soft;
            }
        }
    }

    private static void SetMaterial(GameObject go, string matPath)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) return;
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
        {
            mr.sharedMaterial = mat;
        }
    }

    public static void InspectCurrentCrates()
    {
        var crates = Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        foreach (var c in crates)
        {
            Debug.Log($"[Crate] '{c.name}' -> prefab: {(c.ingredientPrefab != null ? c.ingredientPrefab.name : "null")}");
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

    private static void BakeNavMesh(UnityEngine.SceneManagement.Scene scene)
    {
        var surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface != null)
        {
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Debug.Log($"[MasterLevelPolisher] NavMesh successfully baked for {scene.name}.");
        }
    }
}
