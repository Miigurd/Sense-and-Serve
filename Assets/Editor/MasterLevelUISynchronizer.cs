using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.Collections.Generic;
using SenseAndServe;

namespace SenseAndServe.Editor
{
    public static class MasterLevelUISynchronizer
    {
        private static readonly string[] TargetScenes = new string[]
        {
            "Assets/Scenes/Level1.unity",
            "Assets/Scenes/Level2.unity",
            "Assets/Scenes/Level3.unity"
        };

        [MenuItem("Tools/Sense & Serve/Synchronize All Level UIs")]
        public static void SynchronizeAll()
        {
            Sprite boardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Large.png");
            Sprite boardSmallSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Small.png");
            Sprite bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Banner_Title_Header.png");
            Sprite divSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Divider_Culinary_Wood.png");
            Sprite btnBigNormal = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Normal.png");
            Sprite btnBigPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Pressed.png");
            Sprite btnMedNormal = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Normal.png");
            Sprite btnMedPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Pressed.png");
            Sprite platterSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Wheel_Platter_Backing.png");
            Sprite medallionSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Wheel_Center_Medallion.png");
            Sprite wedgeWoodSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Wheel_Wedge_Wood.png");
            Sprite wedgeSprite = wedgeWoodSprite != null ? wedgeWoodSprite : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Radial Menu Framework/Graphics/CircleBig.png");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
            if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            Font trueTypeFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SenseAndServe-Bistro-Bold.ttf");

            Color darkWoodColor = new Color(0.20f, 0.12f, 0.05f, 1f);
            Color titleTextColor = new Color(0.98f, 0.95f, 0.90f, 1f);

            foreach (var scenePath in TargetScenes)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Debug.Log($"[MasterLevelUISynchronizer] Processing {scenePath}...");

                var hud = Object.FindAnyObjectByType<GameHUD>(FindObjectsInactive.Include);
                if (hud == null)
                {
                    Debug.LogError($"[MasterLevelUISynchronizer] GameHUD not found in {scenePath}");
                    continue;
                }

                Canvas hudCanvas = hud.GetComponent<Canvas>();
                if (hudCanvas == null) hudCanvas = hud.GetComponentInParent<Canvas>();
                Transform canvasTf = hudCanvas.transform;

                // Ensure CanvasScaler is ScaleWithScreenSize
                CanvasScaler cs = hudCanvas.GetComponent<CanvasScaler>();
                if (cs == null) cs = hudCanvas.gameObject.AddComponent<CanvasScaler>();
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cs.referenceResolution = new Vector2(1920, 1080);

                // Ensure GraphicRaycaster
                if (hudCanvas.GetComponent<GraphicRaycaster>() == null)
                {
                    hudCanvas.gameObject.AddComponent<GraphicRaycaster>();
                }

                // ==========================================
                // 1. SCORE BOARD (Top Left)
                // ==========================================
                Transform scoreBoardTf = canvasTf.Find("ScoreBoard");
                GameObject scoreBoardGo;
                if (scoreBoardTf != null)
                {
                    scoreBoardGo = scoreBoardTf.gameObject;
                }
                else
                {
                    scoreBoardGo = new GameObject("ScoreBoard", typeof(RectTransform), typeof(Image));
                    scoreBoardGo.transform.SetParent(canvasTf, false);
                }

                RectTransform sbRect = scoreBoardGo.GetComponent<RectTransform>();
                sbRect.anchorMin = new Vector2(0f, 1f);
                sbRect.anchorMax = new Vector2(0f, 1f);
                sbRect.pivot = new Vector2(0.5f, 0.5f);
                sbRect.anchoredPosition = new Vector2(230f, -65f);
                sbRect.sizeDelta = new Vector2(420f, 110f);
                sbRect.localScale = Vector3.one;

                Image sbImg = scoreBoardGo.GetComponent<Image>();
                sbImg.sprite = boardSmallSprite != null ? boardSmallSprite : boardSprite;
                sbImg.type = Image.Type.Sliced;
                sbImg.color = Color.white;
                sbImg.raycastTarget = false;

                // ScoreText_Gen
                Transform scoreTextTf = canvasTf.Find("ScoreText_Gen");
                if (scoreTextTf == null) scoreTextTf = scoreBoardGo.transform.Find("ScoreText_Gen");
                GameObject scoreTextGo;
                if (scoreTextTf != null)
                {
                    scoreTextGo = scoreTextTf.gameObject;
                }
                else
                {
                    scoreTextGo = new GameObject("ScoreText_Gen", typeof(RectTransform), typeof(TextMeshProUGUI));
                }
                scoreTextGo.transform.SetParent(scoreBoardGo.transform, false);

                RectTransform stRect = scoreTextGo.GetComponent<RectTransform>();
                stRect.anchorMin = new Vector2(0.5f, 0.5f);
                stRect.anchorMax = new Vector2(0.5f, 0.5f);
                stRect.pivot = new Vector2(0.5f, 0.5f);
                stRect.anchoredPosition = Vector2.zero;
                stRect.sizeDelta = new Vector2(390f, 90f);
                stRect.localScale = Vector3.one;

                TextMeshProUGUI stTmp = scoreTextGo.GetComponent<TextMeshProUGUI>();
                stTmp.font = font;
                stTmp.fontSize = 20f;
                stTmp.color = darkWoodColor;
                stTmp.alignment = TextAlignmentOptions.Center;
                stTmp.text = "<size=19><b>RESTAURANT PROFIT</b></size>\n<size=22><color=#1A6B2A><b>$0</b></color></size> <size=16><color=#5A422D>/ $400 Quota</color></size>";

                // ==========================================
                // 2. TIMER BOARD (Top Right)
                // ==========================================
                Transform timerBoardTf = canvasTf.Find("TimerBoard");
                GameObject timerBoardGo;
                if (timerBoardTf != null)
                {
                    timerBoardGo = timerBoardTf.gameObject;
                }
                else
                {
                    timerBoardGo = new GameObject("TimerBoard", typeof(RectTransform), typeof(Image));
                    timerBoardGo.transform.SetParent(canvasTf, false);
                }

                RectTransform tbRect = timerBoardGo.GetComponent<RectTransform>();
                tbRect.anchorMin = new Vector2(1f, 1f);
                tbRect.anchorMax = new Vector2(1f, 1f);
                tbRect.pivot = new Vector2(0.5f, 0.5f);
                tbRect.anchoredPosition = new Vector2(-230f, -65f);
                tbRect.sizeDelta = new Vector2(420f, 110f);
                tbRect.localScale = Vector3.one;

                Image tbImg = timerBoardGo.GetComponent<Image>();
                tbImg.sprite = boardSmallSprite != null ? boardSmallSprite : boardSprite;
                tbImg.type = Image.Type.Sliced;
                tbImg.color = Color.white;
                tbImg.raycastTarget = false;

                // TimerText_Gen
                Transform timerTextTf = canvasTf.Find("TimerText_Gen");
                if (timerTextTf == null) timerTextTf = timerBoardGo.transform.Find("TimerText_Gen");
                GameObject timerTextGo;
                if (timerTextTf != null)
                {
                    timerTextGo = timerTextTf.gameObject;
                }
                else
                {
                    timerTextGo = new GameObject("TimerText_Gen", typeof(RectTransform), typeof(TextMeshProUGUI));
                }
                timerTextGo.transform.SetParent(timerBoardGo.transform, false);

                RectTransform ttRect = timerTextGo.GetComponent<RectTransform>();
                ttRect.anchorMin = new Vector2(0.5f, 0.5f);
                ttRect.anchorMax = new Vector2(0.5f, 0.5f);
                ttRect.pivot = new Vector2(0.5f, 0.5f);
                ttRect.anchoredPosition = Vector2.zero;
                ttRect.sizeDelta = new Vector2(390f, 90f);
                ttRect.localScale = Vector3.one;

                TextMeshProUGUI ttTmp = timerTextGo.GetComponent<TextMeshProUGUI>();
                ttTmp.font = font;
                ttTmp.fontSize = 20f;
                ttTmp.color = darkWoodColor;
                ttTmp.alignment = TextAlignmentOptions.Center;
                ttTmp.text = "<size=19><b>Workplace 1  |  Day 1/3  |  3:00</b></size>";

                // ==========================================
                // 3. END-OF-DAY / LEVEL PROGRESSION PANEL
                // ==========================================
                Transform panelTf = canvasTf.Find("GameOverPanel_Gen");
                GameObject panelGo;
                if (panelTf != null)
                {
                    panelGo = panelTf.gameObject;
                    while (panelGo.transform.childCount > 0)
                    {
                        Object.DestroyImmediate(panelGo.transform.GetChild(0).gameObject);
                    }
                }
                else
                {
                    panelGo = new GameObject("GameOverPanel_Gen", typeof(RectTransform));
                    panelGo.transform.SetParent(canvasTf, false);
                }

                RectTransform pRect = panelGo.GetComponent<RectTransform>();
                pRect.anchorMin = Vector2.zero;
                pRect.anchorMax = Vector2.one;
                pRect.offsetMin = Vector2.zero;
                pRect.offsetMax = Vector2.zero;
                pRect.localScale = Vector3.one;

                Image pImg = panelGo.GetComponent<Image>();
                if (pImg == null) pImg = panelGo.AddComponent<Image>();
                pImg.sprite = null; // Clean solid vignette backdrop
                pImg.color = new Color(0f, 0f, 0f, 0.75f);
                pImg.raycastTarget = true;

                // SummaryBoard
                GameObject sumGo = new GameObject("SummaryBoard", typeof(RectTransform), typeof(Image));
                sumGo.transform.SetParent(panelGo.transform, false);
                RectTransform sumRect = sumGo.GetComponent<RectTransform>();
                sumRect.anchorMin = new Vector2(0.5f, 0.5f);
                sumRect.anchorMax = new Vector2(0.5f, 0.5f);
                sumRect.pivot = new Vector2(0.5f, 0.5f);
                sumRect.anchoredPosition = Vector2.zero;
                sumRect.sizeDelta = new Vector2(760f, 560f);

                Image sumImg = sumGo.GetComponent<Image>();
                sumImg.sprite = boardSprite;
                sumImg.type = Image.Type.Sliced;
                sumImg.color = Color.white;
                sumImg.raycastTarget = false;

                // TitleBanner
                GameObject tbGo = new GameObject("TitleBanner", typeof(RectTransform), typeof(Image));
                tbGo.transform.SetParent(sumGo.transform, false);
                RectTransform tbBannerRect = tbGo.GetComponent<RectTransform>();
                tbBannerRect.anchorMin = new Vector2(0.5f, 0.5f);
                tbBannerRect.anchorMax = new Vector2(0.5f, 0.5f);
                tbBannerRect.pivot = new Vector2(0.5f, 0.5f);
                tbBannerRect.anchoredPosition = new Vector2(0f, 230f);
                tbBannerRect.sizeDelta = new Vector2(500f, 90f);

                Image tbBannerImg = tbGo.GetComponent<Image>();
                tbBannerImg.sprite = bannerSprite;
                tbBannerImg.type = Image.Type.Sliced;
                tbBannerImg.color = Color.white;
                tbBannerImg.raycastTarget = false;

                // TitleText
                GameObject tTextGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
                tTextGo.transform.SetParent(tbGo.transform, false);
                RectTransform tTextRect = tTextGo.GetComponent<RectTransform>();
                tTextRect.anchorMin = Vector2.zero;
                tTextRect.anchorMax = Vector2.one;
                tTextRect.offsetMin = new Vector2(20f, 5f);
                tTextRect.offsetMax = new Vector2(-20f, -5f);

                TextMeshProUGUI titleTmp = tTextGo.GetComponent<TextMeshProUGUI>();
                titleTmp.font = font;
                titleTmp.fontStyle = FontStyles.Bold;
                titleTmp.fontSize = 30f;
                titleTmp.color = titleTextColor;
                titleTmp.alignment = TextAlignmentOptions.Center;
                titleTmp.text = "SHIFT SUMMARY";

                // Divider
                if (divSprite != null)
                {
                    GameObject divGo = new GameObject("Divider", typeof(RectTransform), typeof(Image));
                    divGo.transform.SetParent(sumGo.transform, false);
                    RectTransform divRect = divGo.GetComponent<RectTransform>();
                    divRect.anchorMin = new Vector2(0.5f, 0.5f);
                    divRect.anchorMax = new Vector2(0.5f, 0.5f);
                    divRect.pivot = new Vector2(0.5f, 0.5f);
                    divRect.anchoredPosition = new Vector2(0f, 165f);
                    divRect.sizeDelta = new Vector2(580f, 12f);

                    Image divImg = divGo.GetComponent<Image>();
                    divImg.sprite = divSprite;
                    divImg.raycastTarget = false;
                }

                // FinalScoreText
                GameObject fsTextGo = new GameObject("FinalScoreText", typeof(RectTransform), typeof(TextMeshProUGUI));
                fsTextGo.transform.SetParent(sumGo.transform, false);
                RectTransform fsRect = fsTextGo.GetComponent<RectTransform>();
                fsRect.anchorMin = new Vector2(0.5f, 0.5f);
                fsRect.anchorMax = new Vector2(0.5f, 0.5f);
                fsRect.pivot = new Vector2(0.5f, 0.5f);
                fsRect.anchoredPosition = new Vector2(0f, 35f);
                fsRect.sizeDelta = new Vector2(660f, 220f);

                TextMeshProUGUI fsTmp = fsTextGo.GetComponent<TextMeshProUGUI>();
                fsTmp.font = font;
                fsTmp.fontSize = 23f;
                fsTmp.color = darkWoodColor;
                fsTmp.alignment = TextAlignmentOptions.Center;
                fsTmp.lineSpacing = 18f;
                fsTmp.text = "Shift completed!\nProfit: <b>$0</b> / Quota: <b>$200</b>";

                // RestartButton
                GameObject rBtnGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
                rBtnGo.transform.SetParent(sumGo.transform, false);
                RectTransform rBtnRect = rBtnGo.GetComponent<RectTransform>();
                rBtnRect.anchorMin = new Vector2(0.5f, 0.5f);
                rBtnRect.anchorMax = new Vector2(0.5f, 0.5f);
                rBtnRect.pivot = new Vector2(0.5f, 0.5f);
                rBtnRect.anchoredPosition = new Vector2(0f, -180f);
                rBtnRect.sizeDelta = new Vector2(360f, 90f);

                Image rBtnImg = rBtnGo.GetComponent<Image>();
                rBtnImg.sprite = btnBigNormal;
                rBtnImg.type = Image.Type.Sliced;

                Button rBtn = rBtnGo.GetComponent<Button>();
                rBtn.transition = Selectable.Transition.SpriteSwap;
                SpriteState rBtnSs = new SpriteState
                {
                    highlightedSprite = btnBigNormal,
                    pressedSprite = btnBigPressed,
                    selectedSprite = btnBigNormal,
                    disabledSprite = btnBigNormal
                };
                rBtn.spriteState = rBtnSs;
                UnityEditor.Events.UnityEventTools.AddPersistentListener(rBtn.onClick, hud.OnRestartButtonClicked);

                // Button Text
                GameObject rBtnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                rBtnTxtGo.transform.SetParent(rBtnGo.transform, false);
                RectTransform rBtnTxtRect = rBtnTxtGo.GetComponent<RectTransform>();
                rBtnTxtRect.anchorMin = Vector2.zero;
                rBtnTxtRect.anchorMax = Vector2.one;
                rBtnTxtRect.offsetMin = new Vector2(10f, 5f);
                rBtnTxtRect.offsetMax = new Vector2(-10f, -5f);

                TextMeshProUGUI rBtnTmp = rBtnTxtGo.GetComponent<TextMeshProUGUI>();
                rBtnTmp.font = font;
                rBtnTmp.fontStyle = FontStyles.Bold;
                rBtnTmp.fontSize = 26f;
                rBtnTmp.color = titleTextColor;
                rBtnTmp.alignment = TextAlignmentOptions.Center;
                rBtnTmp.text = "START NEXT DAY";

                // Ensure initial inactive state
                panelGo.SetActive(false);

                // Wire GameHUD serialized properties
                SerializedObject soHud = new SerializedObject(hud);
                soHud.FindProperty("timerText").objectReferenceValue = ttTmp;
                soHud.FindProperty("scoreText").objectReferenceValue = stTmp;
                soHud.FindProperty("gameOverPanel").objectReferenceValue = panelGo;
                soHud.FindProperty("finalScoreText").objectReferenceValue = fsTmp;
                SerializedProperty pTitle = soHud.FindProperty("panelTitleText");
                if (pTitle != null) pTitle.objectReferenceValue = titleTmp;
                soHud.ApplyModifiedProperties();

                // ==========================================
                // 4. EMOTE WHEEL (Bespoke Rotary Platter & Medallion)
                // ==========================================
                Transform emoteTf = canvasTf.Find("EmoteWheelUI_RMF");
                if (emoteTf != null)
                {
                    Object.DestroyImmediate(emoteTf.gameObject);
                }

                GameObject emoteGo = new GameObject("EmoteWheelUI_RMF", typeof(RectTransform));
                emoteGo.transform.SetParent(canvasTf, false);
                var emoteUI = emoteGo.AddComponent<EmoteWheelUI>();

                GameObject rmfGo = new GameObject("RadialMenu", typeof(RectTransform));
                rmfGo.transform.SetParent(emoteGo.transform, false);
                var rmfRect = rmfGo.GetComponent<RectTransform>();
                rmfRect.sizeDelta = new Vector2(480f, 480f);

                var rmf = rmfGo.AddComponent<RMF_RadialMenu>();
                rmf.useGamepad = false;
                rmf.useLazySelection = true;
                rmf.useSelectionFollower = false;

                // Circular wooden platter backing with brass studs
                if (platterSprite != null)
                {
                    GameObject platterGo = new GameObject("PlatterBacking", typeof(RectTransform), typeof(Image));
                    platterGo.transform.SetParent(rmfGo.transform, false);
                    var platterImg = platterGo.GetComponent<Image>();
                    platterImg.sprite = platterSprite;
                    platterImg.raycastTarget = false;
                    var platterRect = platterGo.GetComponent<RectTransform>();
                    platterRect.sizeDelta = new Vector2(460f, 460f);
                }

                rmf.elements = new List<RMF_RadialMenuElement>();
                string[] emotes = { "Point", "Hurry Up", "Come Here", "Yes", "No" };
                string[] displayLabels = { "Point", "Hurry Up", "Come Here", "Yes", "No" };

                for (int i = 0; i < 5; i++)
                {
                    GameObject elGo = new GameObject("Element_" + i, typeof(RectTransform));
                    elGo.transform.SetParent(rmfGo.transform, false);
                    var elRect = elGo.GetComponent<RectTransform>();
                    elRect.sizeDelta = new Vector2(400f, 400f);
                    float angleDeg = (360f / 5f) * i;
                    elRect.localRotation = Quaternion.Euler(0f, 0f, -angleDeg + 36f);

                    var img = elGo.AddComponent<Image>();
                    img.sprite = wedgeSprite;
                    img.type = Image.Type.Filled;
                    img.fillMethod = Image.FillMethod.Radial360;
                    img.fillOrigin = (int)Image.Origin360.Top;
                    img.fillAmount = 0.194f;
                    img.color = Color.white;

                    var btn = elGo.AddComponent<Button>();
                    ColorBlock cb = btn.colors;
                    cb.normalColor = new Color(0.95f, 0.90f, 0.82f, 0.95f);
                    cb.highlightedColor = new Color(1.0f, 0.88f, 0.42f, 1.0f); // Illuminated golden amber
                    cb.selectedColor = new Color(1.0f, 0.88f, 0.42f, 1.0f);
                    cb.pressedColor = new Color(0.70f, 0.50f, 0.25f, 1.0f);
                    cb.colorMultiplier = 1f;
                    btn.colors = cb;

                    var el = elGo.AddComponent<RMF_RadialMenuElement>();
                    el.rt = elRect;
                    el.button = btn;
                    el.label = emotes[i];
                    el.graphicOffset = 36f;

                    GameObject tGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                    tGo.transform.SetParent(elGo.transform, false);
                    var tTxt = tGo.GetComponent<TextMeshProUGUI>();
                    tTxt.font = font;
                    tTxt.text = displayLabels[i];
                    tTxt.color = new Color(0.24f, 0.13f, 0.05f); // Dark carved teak lettering
                    tTxt.alignment = TextAlignmentOptions.Center;
                    tTxt.fontSize = 20f;
                    tTxt.fontStyle = FontStyles.Bold;
                    tTxt.raycastTarget = false;

                    var tRect = tGo.GetComponent<RectTransform>();
                    tRect.sizeDelta = new Vector2(110f, 50f);

                    float rad = 36f * Mathf.Deg2Rad;
                    float radius = 130f;
                    tRect.anchoredPosition = new Vector2(Mathf.Sin(rad) * radius, Mathf.Cos(rad) * radius);
                    el.textToKeepUpright = tRect;
                    tRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg - 36f);

                    rmf.elements.Add(el);
                }

                // Center Medallion (carved teak with brass bezel)
                GameObject medalGo = new GameObject("CenterMedallion", typeof(RectTransform));
                medalGo.transform.SetParent(rmfGo.transform, false);
                var medalRect = medalGo.GetComponent<RectTransform>();
                medalRect.sizeDelta = new Vector2(150f, 150f);

                if (medallionSprite != null)
                {
                    var mImg = medalGo.AddComponent<Image>();
                    mImg.sprite = medallionSprite;
                    mImg.raycastTarget = false;
                }

                // Center Label on Medallion
                GameObject labelGo = new GameObject("CenterLabel", typeof(RectTransform), typeof(Text));
                labelGo.transform.SetParent(medalGo.transform, false);
                var labelTxt = labelGo.GetComponent<Text>();
                labelTxt.font = trueTypeFont != null ? trueTypeFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                labelTxt.fontStyle = FontStyle.Bold;
                labelTxt.fontSize = 22;
                labelTxt.alignment = TextAnchor.MiddleCenter;
                labelTxt.color = new Color(0.98f, 0.95f, 0.88f, 1f); // Warm toasted ivory on dark medallion center
                var labelRect = labelGo.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.sizeDelta = Vector2.zero;
                rmf.textLabel = labelTxt;

                var eSo = new SerializedObject(emoteUI);
                eSo.FindProperty("wheelContainer").objectReferenceValue = rmfGo;
                eSo.FindProperty("radialMenu").objectReferenceValue = rmf;
                eSo.ApplyModifiedProperties();

                rmfGo.SetActive(false); // Closed initially in scene state

                // ==========================================
                // 5. PAUSE MENU (PauseMenuCanvas)
                // ==========================================
                GameObject pauseCanvasGo = GameObject.Find("PauseMenuCanvas");
                if (pauseCanvasGo != null)
                {
                    Object.DestroyImmediate(pauseCanvasGo);
                }

                pauseCanvasGo = new GameObject("PauseMenuCanvas");
                Canvas pauseCanvas = pauseCanvasGo.AddComponent<Canvas>();
                pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                pauseCanvas.sortingOrder = 100;
                var pauseCs = pauseCanvasGo.AddComponent<CanvasScaler>();
                pauseCs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                pauseCs.referenceResolution = new Vector2(1920, 1080);
                pauseCanvasGo.AddComponent<GraphicRaycaster>();

                PauseMenuUI pauseScript = pauseCanvasGo.AddComponent<PauseMenuUI>();

                // DarkBackground
                GameObject pDarkGo = new GameObject("DarkBackground", typeof(RectTransform), typeof(Image));
                pDarkGo.transform.SetParent(pauseCanvasGo.transform, false);
                RectTransform pDarkRect = pDarkGo.GetComponent<RectTransform>();
                pDarkRect.anchorMin = Vector2.zero;
                pDarkRect.anchorMax = Vector2.one;
                pDarkRect.offsetMin = Vector2.zero;
                pDarkRect.offsetMax = Vector2.zero;

                Image pDarkImg = pDarkGo.GetComponent<Image>();
                pDarkImg.color = new Color(0f, 0f, 0f, 0.75f);
                pDarkImg.raycastTarget = true;

                // WoodenBoard
                GameObject pBoardGo = new GameObject("WoodenBoard", typeof(RectTransform), typeof(Image));
                pBoardGo.transform.SetParent(pDarkGo.transform, false);
                RectTransform pBoardRect = pBoardGo.GetComponent<RectTransform>();
                pBoardRect.sizeDelta = new Vector2(460f, 520f);
                pBoardRect.anchoredPosition = Vector2.zero;

                Image pBoardImg = pBoardGo.GetComponent<Image>();
                pBoardImg.sprite = boardSprite;
                pBoardImg.type = Image.Type.Sliced;
                pBoardImg.color = Color.white;
                pBoardImg.raycastTarget = false;

                // TitleBanner
                GameObject pBannerGo = new GameObject("TitleBanner", typeof(RectTransform), typeof(Image));
                pBannerGo.transform.SetParent(pBoardGo.transform, false);
                RectTransform pBannerRect = pBannerGo.GetComponent<RectTransform>();
                pBannerRect.sizeDelta = new Vector2(320f, 75f);
                pBannerRect.anchoredPosition = new Vector2(0f, 180f);

                Image pBannerImg = pBannerGo.GetComponent<Image>();
                pBannerImg.sprite = bannerSprite;
                pBannerImg.type = Image.Type.Sliced;
                pBannerImg.color = Color.white;
                pBannerImg.raycastTarget = false;

                // TitleText
                GameObject pTitleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
                pTitleGo.transform.SetParent(pBannerGo.transform, false);
                RectTransform pTitleRect = pTitleGo.GetComponent<RectTransform>();
                pTitleRect.anchorMin = Vector2.zero;
                pTitleRect.anchorMax = Vector2.one;
                pTitleRect.offsetMin = Vector2.zero;
                pTitleRect.offsetMax = new Vector2(0f, 4f);

                TextMeshProUGUI pTitleTxt = pTitleGo.GetComponent<TextMeshProUGUI>();
                pTitleTxt.font = font;
                pTitleTxt.text = "PAUSED";
                pTitleTxt.fontSize = 36f;
                pTitleTxt.fontStyle = FontStyles.Bold;
                pTitleTxt.alignment = TextAlignmentOptions.Center;
                pTitleTxt.color = titleTextColor;

                // Divider
                if (divSprite != null)
                {
                    GameObject pDivGo = new GameObject("Divider", typeof(RectTransform), typeof(Image));
                    pDivGo.transform.SetParent(pBoardGo.transform, false);
                    RectTransform pDivRect = pDivGo.GetComponent<RectTransform>();
                    pDivRect.sizeDelta = new Vector2(340f, 10f);
                    pDivRect.anchoredPosition = new Vector2(0f, 120f);

                    Image pDivImg = pDivGo.GetComponent<Image>();
                    pDivImg.sprite = divSprite;
                    pDivImg.raycastTarget = false;
                }

                // ResumeButton
                GameObject resumeBtn = CreatePauseButton("ResumeButton", pBoardGo.transform, new Vector2(0f, 30f), "RESUME",
                    btnMedNormal, btnMedPressed, font, titleTextColor);
                Button resumeComp = resumeBtn.GetComponent<Button>();
                UnityEditor.Events.UnityEventTools.AddPersistentListener(resumeComp.onClick, pauseScript.ResumeGame);

                // LeaveButton
                GameObject leaveBtn = CreatePauseButton("LeaveButton", pBoardGo.transform, new Vector2(0f, -75f), "RETURN TO LOBBY",
                    btnMedNormal, btnMedPressed, font, titleTextColor);
                Button leaveComp = leaveBtn.GetComponent<Button>();
                UnityEditor.Events.UnityEventTools.AddPersistentListener(leaveComp.onClick, pauseScript.LeaveGame);

                // Wire PauseMenuUI
                pauseScript.menuPanel = pDarkGo;
                pDarkGo.SetActive(false); // Hidden initially

                EditorUtility.SetDirty(hud);
                EditorUtility.SetDirty(hudCanvas.gameObject);
                EditorUtility.SetDirty(pauseCanvasGo);
                // 5. Manager Surveillance Monitor UI & Remove Physical Signal Buttons
                ManagerMonitorBuilder.RemovePhysicalSignalButtons();
                ManagerMonitorBuilder.BuildMonitorUIForActiveScene();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                Debug.Log($"[MasterLevelUISynchronizer] Successfully synchronized all UI systems for {scenePath}");
            }

            // Return to Level1 as active scene
            EditorSceneManager.OpenScene(TargetScenes[0], OpenSceneMode.Single);
            Debug.Log("[MasterLevelUISynchronizer] Complete synchronization finished!");
        }

        private static GameObject CreatePauseButton(string name, Transform parent, Vector2 pos, string label,
            Sprite normal, Sprite pressed, TMP_FontAsset font, Color textColor)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);

            RectTransform rect = btnGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280f, 85f);
            rect.anchoredPosition = pos;

            Image img = btnGo.GetComponent<Image>();
            img.sprite = normal;
            img.type = Image.Type.Sliced;

            Button btn = btnGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState ss = btn.spriteState;
            ss.highlightedSprite = normal;
            ss.pressedSprite = pressed;
            ss.selectedSprite = normal;
            ss.disabledSprite = normal;
            btn.spriteState = ss;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(btnGo.transform, false);
            RectTransform txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = new Vector2(0f, 4f);

            TextMeshProUGUI txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = 24f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = textColor;

            return btnGo;
        }
    }
}
