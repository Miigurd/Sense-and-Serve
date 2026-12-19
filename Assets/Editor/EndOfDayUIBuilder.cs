using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace SenseAndServe.Editor
{
    public static class EndOfDayUIBuilder
    {
        private static readonly string[] ScenesToUpdate = new string[]
        {
            "Assets/Scenes/Level1.unity",
            "Assets/Scenes/Level2.unity",
            "Assets/Scenes/Level3.unity"
        };

        [MenuItem("SenseAndServe/Build End of Day UI Across All Levels")]
        public static void BuildAll()
        {
            // Bespoke Handcrafted Sense and Serve UI Suite
            Sprite boardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Large.png");
            Sprite bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Banner_Title_Header.png");
            Sprite dividerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Divider_Culinary_Wood.png");
            Sprite btnNormal = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Normal.png");
            Sprite btnHover = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Hover.png");
            Sprite btnPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Pressed.png");
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
            if (fontAsset == null) fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            if (boardSprite == null || bannerSprite == null || btnNormal == null || btnPressed == null || fontAsset == null)
            {
                Debug.LogError("[EndOfDayUIBuilder] Missing sprite or font assets! Aborting.");
                return;
            }

            Color darkWoodColor = new Color(0.22f, 0.12f, 0.05f, 1f);
            Color titleTextColor = new Color(0.98f, 0.95f, 0.90f, 1f);

            foreach (var scenePath in ScenesToUpdate)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var hud = Object.FindAnyObjectByType<GameHUD>();
                if (hud == null)
                {
                    Debug.LogWarning($"[EndOfDayUIBuilder] No GameHUD found in {scenePath}");
                    continue;
                }

                Canvas canvas = hud.GetComponentInParent<Canvas>();
                if (canvas == null)
                {
                    Debug.LogWarning($"[EndOfDayUIBuilder] No Canvas found for GameHUD in {scenePath}");
                    continue;
                }

                // Locate or create GameOverPanel_Gen under Canvas
                Transform canvasTf = canvas.transform;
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

                // Setup GameOverPanel_Gen as full screen vignette
                RectTransform panelRect = panelGo.GetComponent<RectTransform>();
                panelRect.anchorMin = Vector2.zero;
                panelRect.anchorMax = Vector2.one;
                panelRect.offsetMin = Vector2.zero;
                panelRect.offsetMax = Vector2.zero;
                panelRect.localScale = Vector3.one;

                Image panelImg = panelGo.GetComponent<Image>();
                if (panelImg == null) panelImg = panelGo.AddComponent<Image>();
                panelImg.color = new Color(0f, 0f, 0f, 0.75f);
                panelImg.raycastTarget = true;

                // 1. SummaryBoard
                GameObject boardGo = new GameObject("SummaryBoard", typeof(RectTransform), typeof(Image));
                boardGo.transform.SetParent(panelGo.transform, false);
                RectTransform boardRect = boardGo.GetComponent<RectTransform>();
                boardRect.anchorMin = new Vector2(0.5f, 0.5f);
                boardRect.anchorMax = new Vector2(0.5f, 0.5f);
                boardRect.pivot = new Vector2(0.5f, 0.5f);
                boardRect.anchoredPosition = Vector2.zero;
                boardRect.sizeDelta = new Vector2(760f, 560f);

                Image boardImg = boardGo.GetComponent<Image>();
                boardImg.sprite = boardSprite;
                boardImg.type = Image.Type.Sliced;
                boardImg.raycastTarget = false;

                // 2. TitleBanner
                GameObject bannerGo = new GameObject("TitleBanner", typeof(RectTransform), typeof(Image));
                bannerGo.transform.SetParent(boardGo.transform, false);
                RectTransform bannerRect = bannerGo.GetComponent<RectTransform>();
                bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
                bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
                bannerRect.pivot = new Vector2(0.5f, 0.5f);
                bannerRect.anchoredPosition = new Vector2(0f, 230f);
                bannerRect.sizeDelta = new Vector2(500f, 90f);

                Image bannerImg = bannerGo.GetComponent<Image>();
                bannerImg.sprite = bannerSprite;
                bannerImg.type = Image.Type.Sliced;
                bannerImg.raycastTarget = false;

                // TitleText inside TitleBanner
                GameObject titleTextGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
                titleTextGo.transform.SetParent(bannerGo.transform, false);
                RectTransform titleTextRect = titleTextGo.GetComponent<RectTransform>();
                titleTextRect.anchorMin = Vector2.zero;
                titleTextRect.anchorMax = Vector2.one;
                titleTextRect.offsetMin = new Vector2(20f, 5f);
                titleTextRect.offsetMax = new Vector2(-20f, -5f);

                TextMeshProUGUI titleTmp = titleTextGo.GetComponent<TextMeshProUGUI>();
                titleTmp.font = fontAsset;
                titleTmp.fontStyle = FontStyles.Bold;
                titleTmp.fontSize = 30f;
                titleTmp.alignment = TextAlignmentOptions.Center;
                titleTmp.color = titleTextColor;
                titleTmp.text = "END OF DAY 1";
                titleTmp.raycastTarget = false;

                // 3. Top Divider
                if (dividerSprite != null)
                {
                    GameObject topDiv = new GameObject("TopDivider", typeof(RectTransform), typeof(Image));
                    topDiv.transform.SetParent(boardGo.transform, false);
                    RectTransform topDivRect = topDiv.GetComponent<RectTransform>();
                    topDivRect.anchorMin = new Vector2(0.5f, 0.5f);
                    topDivRect.anchorMax = new Vector2(0.5f, 0.5f);
                    topDivRect.anchoredPosition = new Vector2(0f, 155f);
                    topDivRect.sizeDelta = new Vector2(560f, 16f);

                    Image topDivImg = topDiv.GetComponent<Image>();
                    topDivImg.sprite = dividerSprite;
                    topDivImg.type = Image.Type.Sliced;
                    topDivImg.raycastTarget = false;
                }

                // 4. Content / Summary Text
                GameObject summaryGo = new GameObject("SummaryContentText", typeof(RectTransform), typeof(TextMeshProUGUI));
                summaryGo.transform.SetParent(boardGo.transform, false);
                RectTransform summaryRect = summaryGo.GetComponent<RectTransform>();
                summaryRect.anchorMin = new Vector2(0.5f, 0.5f);
                summaryRect.anchorMax = new Vector2(0.5f, 0.5f);
                summaryRect.anchoredPosition = new Vector2(0f, 10f);
                summaryRect.sizeDelta = new Vector2(620f, 220f);

                TextMeshProUGUI summaryTmp = summaryGo.GetComponent<TextMeshProUGUI>();
                summaryTmp.font = fontAsset;
                summaryTmp.fontSize = 24f;
                summaryTmp.alignment = TextAlignmentOptions.Center;
                summaryTmp.color = darkWoodColor;
                summaryTmp.richText = true;
                summaryTmp.text = "Shift service concluded for Day 1.\n\n<size=28><color=#1A6B2A><b>Current Profit: $320</b></color></size> / $400 Quota\n\n<size=20><b>2 Day(s) Remaining</b> to meet workplace quota.</size>";
                summaryTmp.raycastTarget = false;

                // 5. Bottom Divider
                if (dividerSprite != null)
                {
                    GameObject botDiv = new GameObject("BottomDivider", typeof(RectTransform), typeof(Image));
                    botDiv.transform.SetParent(boardGo.transform, false);
                    RectTransform botDivRect = botDiv.GetComponent<RectTransform>();
                    botDivRect.anchorMin = new Vector2(0.5f, 0.5f);
                    botDivRect.anchorMax = new Vector2(0.5f, 0.5f);
                    botDivRect.anchoredPosition = new Vector2(0f, -125f);
                    botDivRect.sizeDelta = new Vector2(560f, 16f);

                    Image botDivImg = botDiv.GetComponent<Image>();
                    botDivImg.sprite = dividerSprite;
                    botDivImg.type = Image.Type.Sliced;
                    botDivImg.raycastTarget = false;
                }

                // 6. Advance / Action Button
                GameObject btnGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(boardGo.transform, false);
                RectTransform btnRect = btnGo.GetComponent<RectTransform>();
                btnRect.anchorMin = new Vector2(0.5f, 0.5f);
                btnRect.anchorMax = new Vector2(0.5f, 0.5f);
                btnRect.pivot = new Vector2(0.5f, 0.5f);
                btnRect.anchoredPosition = new Vector2(0f, -195f);
                btnRect.sizeDelta = new Vector2(380f, 95f);

                Image btnImg = btnGo.GetComponent<Image>();
                btnImg.sprite = btnNormal;
                btnImg.type = Image.Type.Sliced;
                btnImg.raycastTarget = true;

                Button btn = btnGo.GetComponent<Button>();
                btn.transition = Selectable.Transition.SpriteSwap;
                var ss = btn.spriteState;
                if (btnHover != null) ss.highlightedSprite = btnHover;
                ss.pressedSprite = btnPressed;
                btn.spriteState = ss;

                UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, hud.OnRestartButtonClicked);

                // Button Text
                GameObject btnTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                btnTextGo.transform.SetParent(btnGo.transform, false);
                RectTransform btnTextRect = btnTextGo.GetComponent<RectTransform>();
                btnTextRect.anchorMin = Vector2.zero;
                btnTextRect.anchorMax = Vector2.one;
                btnTextRect.offsetMin = Vector2.zero;
                btnTextRect.offsetMax = new Vector2(0, 4);

                TextMeshProUGUI btnTmp = btnTextGo.GetComponent<TextMeshProUGUI>();
                btnTmp.font = fontAsset;
                btnTmp.fontStyle = FontStyles.Bold;
                btnTmp.fontSize = 28f;
                btnTmp.alignment = TextAlignmentOptions.Center;
                btnTmp.color = new Color(0.98f, 0.95f, 0.90f);
                btnTmp.text = "START DAY 2";
                btnTmp.raycastTarget = false;

                // 7. Wire serialized references on GameHUD
                var so = new SerializedObject(hud);
                so.FindProperty("gameOverPanel").objectReferenceValue = panelGo;
                so.FindProperty("finalScoreText").objectReferenceValue = summaryTmp;
                so.FindProperty("panelTitleText").objectReferenceValue = titleTmp;
                so.ApplyModifiedProperties();

                // Initially disable the panel
                panelGo.SetActive(false);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                Debug.Log($"[EndOfDayUIBuilder] Successfully updated End of Day UI with bespoke UI in {scenePath}");
            }

            // Return to Level1
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
            Debug.Log("[EndOfDayUIBuilder] All scenes rebuilt with bespoke handcrafted Sense and Serve UI!");
        }
    }
}
