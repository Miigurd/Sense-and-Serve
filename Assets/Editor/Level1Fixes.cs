using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class Level1Fixes
{
    static Level1Fixes()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorPrefs.GetBool("MasterUIPolish_v3", false))
            {
                EditorPrefs.SetBool("MasterUIPolish_v3", true);
                ApplyAllPolish();
            }
        };
    }

    [MenuItem("Tools/Sense And Serve/Apply Master UI Polish (All Levels)")]
    public static void ApplyAllPolish()
    {
        Debug.Log("[MasterUIPolish] Starting Master UI Polish across all scenes and prefabs...");

        // 1. Build restyled Pause Menu prefab
        PauseMenuBuilder.BuildMenu();

        // 2. Polish Level 1 (preserving layout source of truth)
        PolishLevel1();

        // 3. Polish Level 2 HUD
        PolishLevelSceneHUD("Assets/Scenes/Level2.unity");

        // 4. Polish Level 3 HUD
        PolishLevelSceneHUD("Assets/Scenes/Level3.unity");

        // 5. Polish MainMenu scene
        PolishMainMenu();

        // 6. Fix Customer Prefab
        FixCustomerPrefab();

        // 7. Ensure active scene is Level 1
        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[MasterUIPolish] 🎉 Master UI Polish Completed Successfully for ALL levels!");
    }

    private static void PolishLevel1()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);

        // A. Remove redundant StationCanvas from RestockStation
        var restockStations = Object.FindObjectsByType<RestockStation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var station in restockStations)
        {
            Transform stationCanvas = station.transform.Find("StationCanvas");
            Transform textCanvas = station.transform.Find("TextCanvas");

            if (stationCanvas != null && textCanvas != null)
            {
                Undo.DestroyObjectImmediate(stationCanvas.gameObject);
                Debug.Log("[MasterUIPolish] Removed redundant StationCanvas from RestockStation in Level1.");
            }

            if (textCanvas != null)
            {
                var tmp = textCanvas.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null)
                {
                    station.stationText = tmp;
                }
            }
            EditorUtility.SetDirty(station.gameObject);
        }

        // B. Ensure all crate stock badges are on DeafOnly layer
        AlignCrateLayers();

        // C. Polish ScoreBoard and TimerBoard
        PolishHUDCanvas();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MasterUIPolish] Level1.unity polished and saved.");
    }

    private static void PolishLevelSceneHUD(string scenePath)
    {
        if (!System.IO.File.Exists(scenePath)) return;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        AlignCrateLayers();
        PolishHUDCanvas();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[MasterUIPolish] {scenePath} HUD polished and saved.");
    }

    private static void PolishMainMenu()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        if (!System.IO.File.Exists(scenePath)) return;

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        MainMenuBuilder.BuildMenu();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MasterUIPolish] MainMenu.unity polished and saved.");
    }

    private static void AlignCrateLayers()
    {
        int deafLayer = LayerMask.NameToLayer("DeafOnly");
        if (deafLayer == -1) return;

        var crateUIs = Object.FindObjectsByType<CrateInventoryUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cui in crateUIs)
        {
            cui.EnsureUI();
            if (cui.canvas != null)
            {
                SetLayerRecursively(cui.canvas.gameObject, deafLayer);
                EditorUtility.SetDirty(cui.gameObject);
            }
        }
    }

    private static void PolishHUDCanvas()
    {
        var canvasGo = GameObject.Find("GameHUDCanvas");
        if (canvasGo == null) return;

        var boardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/UI board Large  parchment.png");

        // 1. ScoreBoard (Top-Left)
        Transform scoreBoard = canvasGo.transform.Find("ScoreBoard");
        if (scoreBoard != null)
        {
            Image img = scoreBoard.GetComponent<Image>();
            if (img != null && boardSprite != null)
            {
                img.sprite = boardSprite;
                img.type = Image.Type.Sliced;
            }

            RectTransform sbRect = scoreBoard.GetComponent<RectTransform>();
            if (sbRect != null)
            {
                sbRect.anchorMin = new Vector2(0f, 1f);
                sbRect.anchorMax = new Vector2(0f, 1f);
                sbRect.pivot = new Vector2(0.5f, 0.5f);
                sbRect.sizeDelta = new Vector2(420f, 110f);
                sbRect.anchoredPosition = new Vector2(230f, -65f);
            }

            Transform scoreText = scoreBoard.Find("ScoreText_Gen");
            if (scoreText != null)
            {
                RectTransform stRect = scoreText.GetComponent<RectTransform>();
                if (stRect != null)
                {
                    stRect.anchorMin = new Vector2(0.5f, 0.5f);
                    stRect.anchorMax = new Vector2(0.5f, 0.5f);
                    stRect.pivot = new Vector2(0.5f, 0.5f);
                    stRect.sizeDelta = new Vector2(390f, 90f);
                    stRect.anchoredPosition = Vector2.zero;
                }

                TextMeshProUGUI tmp = scoreText.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.fontSize = 20;
                    tmp.color = new Color(0.2f, 0.12f, 0.05f);
                }
            }
            EditorUtility.SetDirty(scoreBoard.gameObject);
        }

        // 2. TimerBoard (Top-Right)
        Transform timerBoard = canvasGo.transform.Find("TimerBoard");
        if (timerBoard != null)
        {
            Image img = timerBoard.GetComponent<Image>();
            if (img != null && boardSprite != null)
            {
                img.sprite = boardSprite;
                img.type = Image.Type.Sliced;
            }

            RectTransform tbRect = timerBoard.GetComponent<RectTransform>();
            if (tbRect != null)
            {
                tbRect.anchorMin = new Vector2(1f, 1f);
                tbRect.anchorMax = new Vector2(1f, 1f);
                tbRect.pivot = new Vector2(0.5f, 0.5f);
                tbRect.sizeDelta = new Vector2(420f, 110f);
                tbRect.anchoredPosition = new Vector2(-230f, -65f);
            }

            Transform timerText = timerBoard.Find("TimerText_Gen");
            if (timerText != null)
            {
                RectTransform ttRect = timerText.GetComponent<RectTransform>();
                if (ttRect != null)
                {
                    ttRect.anchorMin = new Vector2(0.5f, 0.5f);
                    ttRect.anchorMax = new Vector2(0.5f, 0.5f);
                    ttRect.pivot = new Vector2(0.5f, 0.5f);
                    ttRect.sizeDelta = new Vector2(390f, 90f);
                    ttRect.anchoredPosition = Vector2.zero;
                }

                TextMeshProUGUI tmp = timerText.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.fontSize = 20;
                    tmp.color = new Color(0.2f, 0.12f, 0.05f);
                }
            }
            EditorUtility.SetDirty(timerBoard.gameObject);
        }
    }

    public static void FixCustomerPrefab()
    {
        string path = "Assets/Prefabs/Characters/Customer.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null)
        {
            Debug.LogError("[MasterUIPolish] Failed to load Customer prefab at " + path);
            return;
        }

        // A. Bubble Canvas (on Vibrations layer for Blind player)
        Transform bubbleCanvas = root.transform.Find("OrderBubbleCanvas") ?? root.transform.Find("Canvas");
        if (bubbleCanvas != null)
        {
            bubbleCanvas.name = "OrderBubbleCanvas";
            int vibLayer = LayerMask.NameToLayer("Vibrations");
            if (vibLayer != -1)
            {
                SetLayerRecursively(bubbleCanvas.gameObject, vibLayer);
            }
            if (bubbleCanvas.GetComponent<BillboardUI>() == null)
            {
                bubbleCanvas.gameObject.AddComponent<BillboardUI>();
            }
        }

        // B. Progress Canvas for Patience Bar (on MuteOnly layer for Mute player)
        Transform progressCanvas = root.transform.Find("ProgressCanvas");
        if (progressCanvas == null)
        {
            GameObject pcGo = new GameObject("ProgressCanvas");
            pcGo.transform.SetParent(root.transform, false);
            pcGo.transform.localPosition = new Vector3(0, 2.8f, 0);
            var canvas = pcGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            pcGo.AddComponent<BillboardUI>();

            RectTransform canvasRect = pcGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(160, 40);
            canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(pcGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.2f, 0.85f, 0.3f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 0f;
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;

            GameObject textGo = new GameObject("StatusText");
            textGo.transform.SetParent(pcGo.transform, false);
            var statusText = textGo.AddComponent<TextMeshProUGUI>();
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.fontSize = 20;
            statusText.color = Color.white;
            statusText.text = "";
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            progressCanvas = pcGo.transform;
        }

        int muteLayer = LayerMask.NameToLayer("MuteOnly");
        if (muteLayer != -1)
        {
            SetLayerRecursively(progressCanvas.gameObject, muteLayer);
        }

        // C. Configure CookingProgressBar
        var pBar = root.GetComponent<CookingProgressBar>();
        if (pBar == null) pBar = root.AddComponent<CookingProgressBar>();
        pBar.canvas = progressCanvas.GetComponent<Canvas>();
        pBar.backgroundImage = progressCanvas.Find("Background")?.GetComponent<Image>();
        pBar.fillImage = progressCanvas.Find("Background/Fill")?.GetComponent<Image>();
        pBar.statusText = progressCanvas.Find("StatusText")?.GetComponent<TextMeshProUGUI>();
        pBar.offset = new Vector3(0, 2.8f, 0);
        pBar.roleFilter = CookingProgressBar.BarRoleFilter.MuteOnly;

        // D. Configure Customer component references
        var customer = root.GetComponent<Customer>();
        if (customer != null)
        {
            if (bubbleCanvas != null)
            {
                customer.bubbleContainer = bubbleCanvas.gameObject;
                customer.orderBubbleText = bubbleCanvas.GetComponentInChildren<TMP_Text>();
            }
            customer.patienceBar = pBar;
        }

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[MasterUIPolish] Customer prefab updated successfully.");
    }

    private static void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
