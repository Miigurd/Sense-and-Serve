using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace SenseAndServe.Editor
{
    public static class ManagerMonitorBuilder
    {
        [MenuItem("Tools/Sense & Serve/Build Manager Monitor UI & Remove Old Buttons")]
        public static void BuildAll()
        {
            string[] scenes = { "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity", "Assets/Scenes/Level3.unity" };
            foreach (var scPath in scenes)
            {
                var sc = EditorSceneManager.OpenScene(scPath, OpenSceneMode.Single);

                // 1. Remove ONLY the 3 physical colored button GameObjects
                RemovePhysicalSignalButtons();

                // 2. Build or Synchronize ManagerMonitorUI & ChefSignalGuideUI on GameHUDCanvas
                BuildMonitorUIForActiveScene();

                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
                Debug.Log($"[ManagerMonitorBuilder] Successfully processed {scPath}");
            }

            // Return to Level1
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
            Debug.Log("[ManagerMonitorBuilder] All scenes updated with Manager Monitor UI!");
        }

        public static void RemovePhysicalSignalButtons()
        {
            var station = GameObject.Find("ManagerStation");
            if (station != null)
            {
                for (int i = station.transform.childCount - 1; i >= 0; i--)
                {
                    var child = station.transform.GetChild(i);
                    if (child.name.StartsWith("SignalButton") || child.GetComponent<SignalButton>() != null)
                    {
                        Debug.Log($"[ManagerMonitorBuilder] Removing old physical button: {child.name}");
                        Object.DestroyImmediate(child.gameObject);
                    }
                }
            }

            // Also check for any loose SignalButton in the scene root
            var allSignalButtons = Object.FindObjectsByType<SignalButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var b in allSignalButtons)
            {
                Debug.Log($"[ManagerMonitorBuilder] Removing loose signal button: {b.gameObject.name}");
                Object.DestroyImmediate(b.gameObject);
            }
        }

        public static void BuildMonitorUIForActiveScene()
        {
            var hudCanvas = GameObject.Find("GameHUDCanvas");
            if (hudCanvas == null)
            {
                Debug.LogWarning("[ManagerMonitorBuilder] GameHUDCanvas not found in scene!");
                return;
            }

            var boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
            var medFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Medium SDF.asset");
            var boardLarge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Large.png");
            var boardSmall = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Small.png");
            var boardPill = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_HUD_Pill.png");
            var bannerHeader = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Banner_Title_Header.png");
            var btnMedNormal = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Normal.png");
            var btnMedPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Pressed.png");
            var dividerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Divider_Culinary_Wood.png");

            // Fallback font safety
            if (boldFont == null) boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (medFont == null) medFont = boldFont;

            // Remove old ManagerMonitorUI if present
            var oldMonitor = hudCanvas.transform.Find("ManagerMonitorUI");
            if (oldMonitor != null) Object.DestroyImmediate(oldMonitor.gameObject);

            var oldGuide = hudCanvas.transform.Find("ChefSignalGuideUI");
            if (oldGuide != null) Object.DestroyImmediate(oldGuide.gameObject);

            // ============================================================
            // 1. MANAGER MONITOR ROOT
            // ============================================================
            GameObject monitorRootGo = new GameObject("ManagerMonitorUI", typeof(RectTransform));
            monitorRootGo.transform.SetParent(hudCanvas.transform, false);
            var rootRt = monitorRootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var monitorComp = monitorRootGo.AddComponent<ManagerMonitorUI>();

            // --- A. Bottom Pull-Up Handle ---
            GameObject handleGo = new GameObject("PullUpHandle", typeof(RectTransform), typeof(Image), typeof(Button));
            handleGo.transform.SetParent(monitorRootGo.transform, false);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = btnMedNormal;
            handleImg.type = Image.Type.Sliced;
            handleImg.color = Color.white;

            var handleBtn = handleGo.GetComponent<Button>();
            handleBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            handleBtn.transition = Selectable.Transition.SpriteSwap;
            var handleSs = handleBtn.spriteState;
            handleSs.pressedSprite = btnMedPressed;
            handleSs.highlightedSprite = btnMedPressed;
            handleBtn.spriteState = handleSs;

            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.anchorMin = new Vector2(0.5f, 0f);
            handleRt.anchorMax = new Vector2(0.5f, 0f);
            handleRt.pivot = new Vector2(0.5f, 0f);
            handleRt.anchoredPosition = new Vector2(0f, 8f);
            handleRt.sizeDelta = new Vector2(300f, 38f);

            GameObject handleTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            handleTextGo.transform.SetParent(handleGo.transform, false);
            var handleTmp = handleTextGo.GetComponent<TextMeshProUGUI>();
            handleTmp.text = "OPEN MONITOR [TAB]";
            handleTmp.fontSize = 14;
            handleTmp.fontStyle = FontStyles.Bold;
            handleTmp.alignment = TextAlignmentOptions.Center;
            handleTmp.font = boldFont;
            handleTmp.color = new Color(0.98f, 0.95f, 0.90f);
            var handleTextRt = handleTextGo.GetComponent<RectTransform>();
            handleTextRt.anchorMin = Vector2.zero;
            handleTextRt.anchorMax = Vector2.one;
            handleTextRt.offsetMin = Vector2.zero;
            handleTextRt.offsetMax = Vector2.zero;

            monitorComp.pullUpHandle = handleRt;
            monitorComp.handleButton = handleBtn;
            monitorComp.handleText = handleTmp;

            // --- B. Main Tablet Panel ---
            GameObject panelGo = new GameObject("MonitorPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(monitorRootGo.transform, false);
            var panelImg = panelGo.GetComponent<Image>();
            panelImg.sprite = boardLarge;
            panelImg.type = Image.Type.Sliced;
            panelImg.color = Color.white;

            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = new Vector2(0f, -850f);
            panelRt.sizeDelta = new Vector2(980f, 650f);

            monitorComp.monitorPanel = panelRt;
            monitorComp.hiddenY = -850f;
            monitorComp.shownY = 0f;

            // Header Banner
            GameObject headerGo = new GameObject("HeaderBanner", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(panelGo.transform, false);
            var headerImg = headerGo.GetComponent<Image>();
            headerImg.sprite = bannerHeader;
            headerImg.type = Image.Type.Sliced;
            headerImg.color = Color.white;
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 1f);
            headerRt.anchorMax = new Vector2(0.5f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, 22f);
            headerRt.sizeDelta = new Vector2(560f, 68f);

            GameObject headerTextGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerTextGo.transform.SetParent(headerGo.transform, false);
            var headerTmp = headerTextGo.GetComponent<TextMeshProUGUI>();
            headerTmp.text = "DISPATCH MONITOR";
            headerTmp.fontSize = 20;
            headerTmp.fontStyle = FontStyles.Bold;
            headerTmp.alignment = TextAlignmentOptions.Center;
            headerTmp.font = boldFont;
            headerTmp.color = new Color(0.98f, 0.92f, 0.82f);
            var headerTextRt = headerTextGo.GetComponent<RectTransform>();
            headerTextRt.anchorMin = Vector2.zero;
            headerTextRt.anchorMax = Vector2.one;
            headerTextRt.offsetMin = Vector2.zero;
            headerTextRt.offsetMax = new Vector2(0f, 4f);

            // Fold Down Button (Top Right)
            GameObject closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(panelGo.transform, false);
            var closeImg = closeGo.GetComponent<Image>();
            closeImg.sprite = btnMedNormal;
            closeImg.type = Image.Type.Sliced;
            var closeBtn = closeGo.GetComponent<Button>();
            closeBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            var closeSs = closeBtn.spriteState;
            closeSs.pressedSprite = btnMedPressed;
            closeBtn.spriteState = closeSs;
            var closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-28f, -14f);
            closeRt.sizeDelta = new Vector2(140f, 38f);

            GameObject closeTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            closeTxtGo.transform.SetParent(closeGo.transform, false);
            var closeTmp = closeTxtGo.GetComponent<TextMeshProUGUI>();
            closeTmp.text = "FOLD MONITOR";
            closeTmp.fontSize = 12;
            closeTmp.fontStyle = FontStyles.Bold;
            closeTmp.alignment = TextAlignmentOptions.Center;
            closeTmp.font = boldFont;
            closeTmp.color = Color.white;
            var closeTxtRt = closeTxtGo.GetComponent<RectTransform>();
            closeTxtRt.anchorMin = Vector2.zero;
            closeTxtRt.anchorMax = Vector2.one;
            closeTxtRt.offsetMin = Vector2.zero;
            closeTxtRt.offsetMax = Vector2.zero;

            monitorComp.closeButton = closeBtn;

            // --- C. Tabs: Waiter & Chef (Centered) ---
            GameObject waiterTabGo = new GameObject("WaiterTabButton", typeof(RectTransform), typeof(Image), typeof(Button));
            waiterTabGo.transform.SetParent(panelGo.transform, false);
            var wTabImg = waiterTabGo.GetComponent<Image>();
            wTabImg.sprite = btnMedNormal;
            wTabImg.type = Image.Type.Sliced;
            var wTabBtn = waiterTabGo.GetComponent<Button>();
            wTabBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            var wTabRt = waiterTabGo.GetComponent<RectTransform>();
            wTabRt.anchorMin = new Vector2(0.5f, 1f);
            wTabRt.anchorMax = new Vector2(0.5f, 1f);
            wTabRt.pivot = new Vector2(0.5f, 1f);
            wTabRt.anchoredPosition = new Vector2(-190f, -62f);
            wTabRt.sizeDelta = new Vector2(360f, 44f);

            GameObject wTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            wTxtGo.transform.SetParent(waiterTabGo.transform, false);
            var wTmp = wTxtGo.GetComponent<TextMeshProUGUI>();
            wTmp.text = "DINING ROOM (WAITER DISPATCH)";
            wTmp.fontSize = 14;
            wTmp.fontStyle = FontStyles.Bold;
            wTmp.alignment = TextAlignmentOptions.Center;
            wTmp.font = boldFont;
            wTmp.color = Color.white;
            var wTxtRt = wTxtGo.GetComponent<RectTransform>();
            wTxtRt.anchorMin = Vector2.zero;
            wTxtRt.anchorMax = Vector2.one;
            wTxtRt.offsetMin = Vector2.zero;
            wTxtRt.offsetMax = Vector2.zero;

            GameObject chefTabGo = new GameObject("ChefTabButton", typeof(RectTransform), typeof(Image), typeof(Button));
            chefTabGo.transform.SetParent(panelGo.transform, false);
            var cTabImg = chefTabGo.GetComponent<Image>();
            cTabImg.sprite = btnMedNormal;
            cTabImg.type = Image.Type.Sliced;
            var cTabBtn = chefTabGo.GetComponent<Button>();
            cTabBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            var cTabRt = chefTabGo.GetComponent<RectTransform>();
            cTabRt.anchorMin = new Vector2(0.5f, 1f);
            cTabRt.anchorMax = new Vector2(0.5f, 1f);
            cTabRt.pivot = new Vector2(0.5f, 1f);
            cTabRt.anchoredPosition = new Vector2(190f, -62f);
            cTabRt.sizeDelta = new Vector2(360f, 44f);

            GameObject cTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            cTxtGo.transform.SetParent(chefTabGo.transform, false);
            var cTmp = cTxtGo.GetComponent<TextMeshProUGUI>();
            cTmp.text = "KITCHEN LINE (CHEF SIGNALS)";
            cTmp.fontSize = 14;
            cTmp.fontStyle = FontStyles.Bold;
            cTmp.alignment = TextAlignmentOptions.Center;
            cTmp.font = boldFont;
            cTmp.color = Color.white;
            var cTxtRt = cTxtGo.GetComponent<RectTransform>();
            cTxtRt.anchorMin = Vector2.zero;
            cTxtRt.anchorMax = Vector2.one;
            cTxtRt.offsetMin = Vector2.zero;
            cTxtRt.offsetMax = Vector2.zero;

            monitorComp.waiterTabButton = wTabBtn;
            monitorComp.chefTabButton = cTabBtn;

            // Toast Alert (Centered right below the tabs, CAM headers removed)
            GameObject toastGo = new GameObject("BroadcastToast", typeof(RectTransform), typeof(TextMeshProUGUI));
            toastGo.transform.SetParent(panelGo.transform, false);
            var toastTmp = toastGo.GetComponent<TextMeshProUGUI>();
            toastTmp.text = "";
            toastTmp.fontSize = 14;
            toastTmp.fontStyle = FontStyles.Bold;
            toastTmp.alignment = TextAlignmentOptions.Center;
            toastTmp.font = boldFont;
            var toastRt = toastGo.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 1f);
            toastRt.anchorMax = new Vector2(0.5f, 1f);
            toastRt.pivot = new Vector2(0.5f, 1f);
            toastRt.anchoredPosition = new Vector2(0f, -114f);
            toastRt.sizeDelta = new Vector2(700f, 24f);

            monitorComp.broadcastToastLabel = toastTmp;

            // Divider
            GameObject divGo = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divGo.transform.SetParent(panelGo.transform, false);
            var divImg = divGo.GetComponent<Image>();
            divImg.sprite = dividerSprite;
            divImg.type = Image.Type.Sliced;
            var divRt = divGo.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0.5f, 1f);
            divRt.anchorMax = new Vector2(0.5f, 1f);
            divRt.anchoredPosition = new Vector2(0f, -138f);
            divRt.sizeDelta = new Vector2(910f, 8f);

            // ============================================================
            // VIEW 1: WAITER DISPATCH VIEW
            // ============================================================
            GameObject waiterViewGo = new GameObject("WaiterDispatchView", typeof(RectTransform));
            waiterViewGo.transform.SetParent(panelGo.transform, false);
            var wViewRt = waiterViewGo.GetComponent<RectTransform>();
            wViewRt.anchorMin = Vector2.zero;
            wViewRt.anchorMax = Vector2.one;
            wViewRt.offsetMin = new Vector2(35f, 36f);
            wViewRt.offsetMax = new Vector2(-35f, -146f);

            // 1. Order Window Section (Title and Ring Button) - Exact 783f width to align with leftmost (Table 1) and rightmost (Table 3) cards
            GameObject orderWinGo = new GameObject("OrderWindowCard", typeof(RectTransform), typeof(Image));
            orderWinGo.transform.SetParent(waiterViewGo.transform, false);
            var owImg = orderWinGo.GetComponent<Image>();
            owImg.sprite = boardSmall;
            owImg.type = Image.Type.Sliced;
            var owRt = orderWinGo.GetComponent<RectTransform>();
            owRt.anchorMin = new Vector2(0.5f, 1f);
            owRt.anchorMax = new Vector2(0.5f, 1f);
            owRt.pivot = new Vector2(0.5f, 1f);
            owRt.anchoredPosition = new Vector2(0f, 0f);
            owRt.sizeDelta = new Vector2(783f, 90f);

            GameObject owTitleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            owTitleGo.transform.SetParent(orderWinGo.transform, false);
            var owTitle = owTitleGo.GetComponent<TextMeshProUGUI>();
            owTitle.text = "<color=#1F1610><b>ORDER WINDOW</b></color>";
            owTitle.fontSize = 16;
            owTitle.fontStyle = FontStyles.Bold;
            owTitle.font = boldFont;
            owTitle.alignment = TextAlignmentOptions.MidlineLeft;
            owTitle.color = new Color(0.12f, 0.09f, 0.06f);
            owTitle.textWrappingMode = TextWrappingModes.NoWrap;
            owTitle.overflowMode = TextOverflowModes.Truncate;
            var owTitleRt = owTitleGo.GetComponent<RectTransform>();
            owTitleRt.anchorMin = new Vector2(0f, 0f);
            owTitleRt.anchorMax = new Vector2(0.55f, 1f);
            owTitleRt.offsetMin = new Vector2(32f, 0f);
            owTitleRt.offsetMax = Vector2.zero;

            GameObject owBtnGo = new GameObject("RingButton", typeof(RectTransform), typeof(Image), typeof(Button));
            owBtnGo.transform.SetParent(orderWinGo.transform, false);
            var owBtnImg = owBtnGo.GetComponent<Image>();
            owBtnImg.sprite = btnMedNormal;
            owBtnImg.type = Image.Type.Sliced;
            var owBtn = owBtnGo.GetComponent<Button>();
            owBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            owBtn.transition = Selectable.Transition.SpriteSwap;
            var owSs = owBtn.spriteState;
            owSs.pressedSprite = btnMedPressed;
            owSs.highlightedSprite = btnMedPressed;
            owBtn.spriteState = owSs;

            var owBtnRt = owBtnGo.GetComponent<RectTransform>();
            owBtnRt.anchorMin = new Vector2(1f, 0.5f);
            owBtnRt.anchorMax = new Vector2(1f, 0.5f);
            owBtnRt.pivot = new Vector2(1f, 0.5f);
            owBtnRt.anchoredPosition = new Vector2(-24f, 0f);
            owBtnRt.sizeDelta = new Vector2(275f, 44f);

            GameObject owBtnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            owBtnTxtGo.transform.SetParent(owBtnGo.transform, false);
            var owBtnTxt = owBtnTxtGo.GetComponent<TextMeshProUGUI>();
            owBtnTxt.text = "RING ORDER WINDOW (PING WAITER)";
            owBtnTxt.fontSize = 11.5f;
            owBtnTxt.fontStyle = FontStyles.Bold;
            owBtnTxt.alignment = TextAlignmentOptions.Center;
            owBtnTxt.font = boldFont;
            owBtnTxt.color = Color.white;
            owBtnTxt.textWrappingMode = TextWrappingModes.NoWrap;
            owBtnTxt.raycastTarget = false;
            var owBtnTxtRt = owBtnTxtGo.GetComponent<RectTransform>();
            owBtnTxtRt.anchorMin = Vector2.zero;
            owBtnTxtRt.anchorMax = Vector2.one;
            owBtnTxtRt.offsetMin = Vector2.zero;
            owBtnTxtRt.offsetMax = Vector2.zero;

            monitorComp.orderWindowButton = owBtn;
            monitorComp.orderWindowStatusText = null;

            // 2. Serving Window Section (Identical section directly below Order Window) - Exact 783f width
            GameObject servingWinGo = new GameObject("ServingWindowCard", typeof(RectTransform), typeof(Image));
            servingWinGo.transform.SetParent(waiterViewGo.transform, false);
            var swImg = servingWinGo.GetComponent<Image>();
            swImg.sprite = boardSmall;
            swImg.type = Image.Type.Sliced;
            var swRt = servingWinGo.GetComponent<RectTransform>();
            swRt.anchorMin = new Vector2(0.5f, 1f);
            swRt.anchorMax = new Vector2(0.5f, 1f);
            swRt.pivot = new Vector2(0.5f, 1f);
            swRt.anchoredPosition = new Vector2(0f, -96f);
            swRt.sizeDelta = new Vector2(783f, 90f);

            GameObject swTitleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            swTitleGo.transform.SetParent(servingWinGo.transform, false);
            var swTitle = swTitleGo.GetComponent<TextMeshProUGUI>();
            swTitle.text = "<color=#1F1610><b>SERVING WINDOW</b></color>";
            swTitle.fontSize = 16;
            swTitle.fontStyle = FontStyles.Bold;
            swTitle.font = boldFont;
            swTitle.alignment = TextAlignmentOptions.MidlineLeft;
            swTitle.color = new Color(0.12f, 0.09f, 0.06f);
            swTitle.textWrappingMode = TextWrappingModes.NoWrap;
            swTitle.overflowMode = TextOverflowModes.Truncate;
            var swTitleRt = swTitleGo.GetComponent<RectTransform>();
            swTitleRt.anchorMin = new Vector2(0f, 0f);
            swTitleRt.anchorMax = new Vector2(0.55f, 1f);
            swTitleRt.offsetMin = new Vector2(32f, 0f);
            swTitleRt.offsetMax = Vector2.zero;

            GameObject swBtnGo = new GameObject("RingButton", typeof(RectTransform), typeof(Image), typeof(Button));
            swBtnGo.transform.SetParent(servingWinGo.transform, false);
            var swBtnImg = swBtnGo.GetComponent<Image>();
            swBtnImg.sprite = btnMedNormal;
            swBtnImg.type = Image.Type.Sliced;
            var swBtn = swBtnGo.GetComponent<Button>();
            swBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            swBtn.transition = Selectable.Transition.SpriteSwap;
            var swSs = swBtn.spriteState;
            swSs.pressedSprite = btnMedPressed;
            swSs.highlightedSprite = btnMedPressed;
            swBtn.spriteState = swSs;

            var swBtnRt = swBtnGo.GetComponent<RectTransform>();
            swBtnRt.anchorMin = new Vector2(1f, 0.5f);
            swBtnRt.anchorMax = new Vector2(1f, 0.5f);
            swBtnRt.pivot = new Vector2(1f, 0.5f);
            swBtnRt.anchoredPosition = new Vector2(-24f, 0f);
            swBtnRt.sizeDelta = new Vector2(275f, 44f);

            GameObject swBtnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            swBtnTxtGo.transform.SetParent(swBtnGo.transform, false);
            var swBtnTxt = swBtnTxtGo.GetComponent<TextMeshProUGUI>();
            swBtnTxt.text = "RING SERVING WINDOW (PING WAITER)";
            swBtnTxt.fontSize = 11.5f;
            swBtnTxt.fontStyle = FontStyles.Bold;
            swBtnTxt.alignment = TextAlignmentOptions.Center;
            swBtnTxt.font = boldFont;
            swBtnTxt.color = Color.white;
            swBtnTxt.textWrappingMode = TextWrappingModes.NoWrap;
            swBtnTxt.raycastTarget = false;
            var swBtnTxtRt = swBtnTxtGo.GetComponent<RectTransform>();
            swBtnTxtRt.anchorMin = Vector2.zero;
            swBtnTxtRt.anchorMax = Vector2.one;
            swBtnTxtRt.offsetMin = Vector2.zero;
            swBtnTxtRt.offsetMax = Vector2.zero;

            monitorComp.servingWindowButton = swBtn;
            monitorComp.servingWindowStatusText = null;

            // 3. Tables Scroll View (Underlying scroll container)
            GameObject tablesScrollGo = new GameObject("TablesScrollView", typeof(RectTransform), typeof(ScrollRect));
            tablesScrollGo.transform.SetParent(waiterViewGo.transform, false);
            var tScroll = tablesScrollGo.GetComponent<ScrollRect>();
            tScroll.horizontal = false;
            tScroll.vertical = true;
            tScroll.movementType = ScrollRect.MovementType.Clamped;
            tScroll.scrollSensitivity = 35f;

            var tScrollRt = tablesScrollGo.GetComponent<RectTransform>();
            tScrollRt.anchorMin = Vector2.zero;
            tScrollRt.anchorMax = Vector2.one;
            tScrollRt.offsetMin = Vector2.zero;
            tScrollRt.offsetMax = new Vector2(0f, -230f);

            // Viewport with RectMask2D and transparent hit-tester Image
            GameObject tViewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            tViewportGo.transform.SetParent(tablesScrollGo.transform, false);
            var tVpImg = tViewportGo.GetComponent<Image>();
            tVpImg.color = Color.clear;
            tVpImg.raycastTarget = true;
            var tVpRt = tViewportGo.GetComponent<RectTransform>();
            tVpRt.anchorMin = Vector2.zero;
            tVpRt.anchorMax = Vector2.one;
            tVpRt.offsetMin = Vector2.zero;
            tVpRt.offsetMax = Vector2.zero;
            tVpRt.pivot = new Vector2(0.5f, 1f);

            // Tables Container Content
            GameObject tablesGo = new GameObject("TablesContainer", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            tablesGo.transform.SetParent(tViewportGo.transform, false);
            var tGrid = tablesGo.GetComponent<GridLayoutGroup>();
            tGrid.cellSize = new Vector2(245f, 195f);
            tGrid.spacing = new Vector2(24f, 18f);
            tGrid.padding = new RectOffset(0, 0, 10, 20);
            tGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            tGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            tGrid.childAlignment = TextAnchor.UpperCenter;

            var tFitter = tablesGo.GetComponent<ContentSizeFitter>();
            tFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var tRt = tablesGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = Vector2.zero;
            tRt.sizeDelta = new Vector2(0f, 0f);

            tScroll.content = tRt;
            tScroll.viewport = tVpRt;

            // 4. Prominent Opaque Partition Bar (Rendered AFTER TablesScrollView so cards cleanly scroll BEHIND it)
            GameObject partitionGo = new GameObject("PartitionSection", typeof(RectTransform), typeof(Image));
            partitionGo.transform.SetParent(waiterViewGo.transform, false);
            var partRt = partitionGo.GetComponent<RectTransform>();
            partRt.anchorMin = new Vector2(0.5f, 1f);
            partRt.anchorMax = new Vector2(0.5f, 1f);
            partRt.pivot = new Vector2(0.5f, 1f);
            partRt.anchoredPosition = new Vector2(0f, -190f);
            partRt.sizeDelta = new Vector2(783f, 38f);

            // Solid mahogany culinary wood backing: completely opaque, hides scrolled cards
            var partImg = partitionGo.GetComponent<Image>();
            partImg.sprite = boardSmall;
            partImg.type = Image.Type.Sliced;
            partImg.color = new Color(0.24f, 0.13f, 0.07f, 1f); // Deep rich wood tone
            partImg.raycastTarget = false;

            // Top decorative divider line
            GameObject partTopLine = new GameObject("TopDividerLine", typeof(RectTransform), typeof(Image));
            partTopLine.transform.SetParent(partitionGo.transform, false);
            var topLineImg = partTopLine.GetComponent<Image>();
            topLineImg.sprite = dividerSprite;
            topLineImg.type = Image.Type.Sliced;
            topLineImg.raycastTarget = false;
            var topLineRt = partTopLine.GetComponent<RectTransform>();
            topLineRt.anchorMin = new Vector2(0.02f, 1f);
            topLineRt.anchorMax = new Vector2(0.98f, 1f);
            topLineRt.pivot = new Vector2(0.5f, 1f);
            topLineRt.anchoredPosition = new Vector2(0f, 2f);
            topLineRt.sizeDelta = new Vector2(0f, 4f);

            // Centered clear partition header text
            GameObject partTextGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            partTextGo.transform.SetParent(partitionGo.transform, false);
            var partTmp = partTextGo.GetComponent<TextMeshProUGUI>();
            partTmp.text = "— TABLE SEATING SECTION —";
            partTmp.fontSize = 13.5f;
            partTmp.fontStyle = FontStyles.Bold;
            partTmp.font = boldFont;
            partTmp.alignment = TextAlignmentOptions.Center;
            partTmp.color = new Color(0.98f, 0.93f, 0.82f); // Warm ivory gold
            partTmp.raycastTarget = false;
            var partTextRt = partTextGo.GetComponent<RectTransform>();
            partTextRt.anchorMin = Vector2.zero;
            partTextRt.anchorMax = Vector2.one;
            partTextRt.offsetMin = Vector2.zero;
            partTextRt.offsetMax = Vector2.zero;

            // Bottom decorative divider line
            GameObject partBottomLine = new GameObject("BottomDividerLine", typeof(RectTransform), typeof(Image));
            partBottomLine.transform.SetParent(partitionGo.transform, false);
            var botLineImg = partBottomLine.GetComponent<Image>();
            botLineImg.sprite = dividerSprite;
            botLineImg.type = Image.Type.Sliced;
            botLineImg.raycastTarget = false;
            var botLineRt = partBottomLine.GetComponent<RectTransform>();
            botLineRt.anchorMin = new Vector2(0.02f, 0f);
            botLineRt.anchorMax = new Vector2(0.98f, 0f);
            botLineRt.pivot = new Vector2(0.5f, 0f);
            botLineRt.anchoredPosition = new Vector2(0f, -2f);
            botLineRt.sizeDelta = new Vector2(0f, 4f);

            monitorComp.tablesContainer = tablesGo.transform;
            monitorComp.tablesScrollRect = tScroll;
            monitorComp.waiterPanelView = waiterViewGo;

            // ============================================================
            // VIEW 2: CHEF SIGNAL CONSOLE VIEW
            // ============================================================
            GameObject chefViewGo = new GameObject("ChefSignalConsoleView", typeof(RectTransform));
            chefViewGo.transform.SetParent(panelGo.transform, false);
            var cViewRt = chefViewGo.GetComponent<RectTransform>();
            cViewRt.anchorMin = Vector2.zero;
            cViewRt.anchorMax = Vector2.one;
            cViewRt.offsetMin = new Vector2(35f, 36f);
            cViewRt.offsetMax = new Vector2(-35f, -146f);

            // Dishes Scroll View
            GameObject dishesScrollGo = new GameObject("DishesScrollView", typeof(RectTransform), typeof(ScrollRect));
            dishesScrollGo.transform.SetParent(chefViewGo.transform, false);
            var dScroll = dishesScrollGo.GetComponent<ScrollRect>();
            dScroll.horizontal = false;
            dScroll.vertical = true;
            dScroll.movementType = ScrollRect.MovementType.Clamped;
            dScroll.scrollSensitivity = 35f;

            var dScrollRt = dishesScrollGo.GetComponent<RectTransform>();
            dScrollRt.anchorMin = Vector2.zero;
            dScrollRt.anchorMax = Vector2.one;
            dScrollRt.offsetMin = Vector2.zero;
            dScrollRt.offsetMax = Vector2.zero;

            // Viewport with RectMask2D and transparent hit-tester Image
            GameObject dViewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            dViewportGo.transform.SetParent(dishesScrollGo.transform, false);
            var dVpImg = dViewportGo.GetComponent<Image>();
            dVpImg.color = Color.clear;
            dVpImg.raycastTarget = true;
            var dVpRt = dViewportGo.GetComponent<RectTransform>();
            dVpRt.anchorMin = Vector2.zero;
            dVpRt.anchorMax = Vector2.one;
            dVpRt.offsetMin = Vector2.zero;
            dVpRt.offsetMax = Vector2.zero;
            dVpRt.pivot = new Vector2(0.5f, 1f);

            // Dishes Container Content
            GameObject dishesGo = new GameObject("DishesContainer", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            dishesGo.transform.SetParent(dViewportGo.transform, false);
            var dGrid = dishesGo.GetComponent<GridLayoutGroup>();
            dGrid.cellSize = new Vector2(270f, 160f);
            dGrid.spacing = new Vector2(24f, 20f);
            dGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            dGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            dGrid.childAlignment = TextAnchor.UpperCenter;

            var dFitter = dishesGo.GetComponent<ContentSizeFitter>();
            dFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            dFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var dRt = dishesGo.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 1f);
            dRt.anchorMax = new Vector2(1f, 1f);
            dRt.pivot = new Vector2(0.5f, 1f);
            dRt.anchoredPosition = Vector2.zero;
            dRt.sizeDelta = new Vector2(0f, 0f);

            dScroll.content = dRt;
            dScroll.viewport = dVpRt;

            monitorComp.dishesContainer = dishesGo.transform;
            monitorComp.dishesScrollRect = dScroll;
            monitorComp.chefPanelView = chefViewGo;
            chefViewGo.SetActive(false);

            // ============================================================
            // 2. CHEF SIGNAL GUIDE UI (FOR DEAF CHEF)
            // ============================================================
            GameObject guideRootGo = new GameObject("ChefSignalGuideUI", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            guideRootGo.transform.SetParent(hudCanvas.transform, false);
            var gImg = guideRootGo.GetComponent<Image>();
            gImg.sprite = boardSmall;
            gImg.type = Image.Type.Sliced;
            gImg.color = Color.white;

            var gRt = guideRootGo.GetComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0f, 1f);
            gRt.anchorMax = new Vector2(0f, 1f);
            gRt.pivot = new Vector2(0f, 1f);
            gRt.anchoredPosition = new Vector2(25f, -140f);
            gRt.sizeDelta = new Vector2(290f, 204f);

            var guideComp = guideRootGo.AddComponent<ChefSignalGuideUI>();
            guideComp.guideContainer = guideRootGo;
            guideComp.canvasGroup = guideRootGo.GetComponent<CanvasGroup>();

            GameObject gTitleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            gTitleGo.transform.SetParent(guideRootGo.transform, false);
            var gTitle = gTitleGo.GetComponent<TextMeshProUGUI>();
            gTitle.text = "<color=#1F1610><b>CHEF LIGHT SIGNALS</b></color>";
            gTitle.fontSize = 14;
            gTitle.fontStyle = FontStyles.Bold;
            gTitle.alignment = TextAlignmentOptions.Center;
            gTitle.font = boldFont;
            gTitle.color = new Color(0.12f, 0.09f, 0.06f);
            var gTitleRt = gTitleGo.GetComponent<RectTransform>();
            gTitleRt.anchorMin = new Vector2(0f, 1f);
            gTitleRt.anchorMax = new Vector2(1f, 1f);
            gTitleRt.pivot = new Vector2(0.5f, 1f);
            gTitleRt.anchoredPosition = new Vector2(0f, -28f);
            gTitleRt.sizeDelta = new Vector2(-20f, 24f);

            GameObject itemsGo = new GameObject("ItemsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            itemsGo.transform.SetParent(guideRootGo.transform, false);
            var vlg = itemsGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var itemsRt = itemsGo.GetComponent<RectTransform>();
            itemsRt.anchorMin = Vector2.zero;
            itemsRt.anchorMax = Vector2.one;
            itemsRt.offsetMin = new Vector2(28f, 40f);
            itemsRt.offsetMax = new Vector2(-28f, -56f);

            guideComp.itemsContainer = itemsGo.transform;
            guideComp.headerText = gTitle;
            guideComp.BuildGuide();
            guideRootGo.SetActive(true); // Active so Start/Update runs; role visibility is managed by CanvasGroup

            // Pre-populate tables, dishes, and designation modal in scene
            monitorComp.PopulateTables();
            monitorComp.PopulateDishes();
            monitorComp.BuildDesignationModal();

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                SetLayerRecursively(monitorRootGo, uiLayer);
                SetLayerRecursively(guideRootGo, uiLayer);
            }
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            if (obj == null) return;
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }
}
