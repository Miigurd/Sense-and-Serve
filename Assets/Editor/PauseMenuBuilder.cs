using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class PauseMenuBuilder
{
    [MenuItem("Tools/Sense And Serve/Build Pause Menu")]
    public static void BuildMenu()
    {
        if (!System.IO.Directory.Exists("Assets/Prefabs/UI"))
        {
            System.IO.Directory.CreateDirectory("Assets/Prefabs/UI");
        }

        // Clean up old ones in scene
        PauseMenuUI[] oldMenus = Object.FindObjectsByType<PauseMenuUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var old in oldMenus)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        // Bespoke Handcrafted Sense and Serve UI Suite
        var boardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Large.png");
        var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Normal.png");
        var btnHover = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Hover.png");
        var btnPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Pressed.png");
        var bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Banner_Title_Header.png");
        var divSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Divider_Culinary_Wood.png");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        GameObject canvasGo = new GameObject("PauseMenuCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        PauseMenuUI pauseScript = canvasGo.AddComponent<PauseMenuUI>();

        // 1. Semi-transparent dark vignette background
        GameObject bgGo = new GameObject("DarkBackground");
        bgGo.transform.SetParent(canvasGo.transform, false);
        Image bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0, 0, 0, 0.72f);
        RectTransform bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        pauseScript.menuPanel = bgGo;

        // 2. Parchment Recipe Board
        GameObject boardGo = new GameObject("WoodenBoard");
        boardGo.transform.SetParent(bgGo.transform, false);
        Image boardImg = boardGo.AddComponent<Image>();
        boardImg.sprite = boardSprite;
        boardImg.type = Image.Type.Sliced;
        RectTransform boardRect = boardGo.GetComponent<RectTransform>();
        boardRect.sizeDelta = new Vector2(500, 560);
        boardRect.anchoredPosition = Vector2.zero;

        // 3. Wooden Title Banner
        GameObject bannerGo = new GameObject("TitleBanner");
        bannerGo.transform.SetParent(boardGo.transform, false);
        Image bannerImg = bannerGo.AddComponent<Image>();
        bannerImg.sprite = bannerSprite;
        bannerImg.type = Image.Type.Sliced;
        RectTransform bannerRect = bannerGo.GetComponent<RectTransform>();
        bannerRect.sizeDelta = new Vector2(340, 80);
        bannerRect.anchoredPosition = new Vector2(0, 200);

        GameObject titleGo = new GameObject("TitleText");
        titleGo.transform.SetParent(bannerGo.transform, false);
        TextMeshProUGUI titleTxt = titleGo.AddComponent<TextMeshProUGUI>();
        titleTxt.font = font;
        titleTxt.text = "PAUSED";
        titleTxt.fontSize = 36;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.color = new Color(0.98f, 0.95f, 0.90f);
        RectTransform titleRect = titleGo.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = new Vector2(0, 4);

        // 4. Culinary Division Line
        if (divSprite != null)
        {
            GameObject divGo = new GameObject("Divider");
            divGo.transform.SetParent(boardGo.transform, false);
            Image divImg = divGo.AddComponent<Image>();
            divImg.sprite = divSprite;
            divImg.type = Image.Type.Sliced;
            RectTransform divRect = divGo.GetComponent<RectTransform>();
            divRect.sizeDelta = new Vector2(340, 16);
            divRect.anchoredPosition = new Vector2(0, 135);
        }

        // 5. Buttons (Carved teak butcher-block buttons)
        GameObject resumeBtnGo = CreateButton("ResumeButton", "Resume Game", btnSprite, btnHover, btnPressed, font, new Vector2(0, 30), boardGo.transform);
        Button resumeBtn = resumeBtnGo.GetComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseScript.ResumeGame);

        GameObject leaveBtnGo = CreateButton("LeaveButton", "Leave Restaurant", btnSprite, btnHover, btnPressed, font, new Vector2(0, -75), boardGo.transform);
        Button leaveBtn = leaveBtnGo.GetComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(leaveBtn.onClick, pauseScript.LeaveGame);

        PrefabUtility.SaveAsPrefabAsset(canvasGo, "Assets/Prefabs/UI/PauseMenuCanvas.prefab");
        Debug.Log("[PauseMenu] Prefab generated successfully with bespoke Sense and Serve UI assets!");
    }

    private static GameObject CreateButton(string name, string text, Sprite sprite, Sprite hoverSprite, Sprite pressedSprite, TMP_FontAsset font, Vector2 pos, Transform parent)
    {
        GameObject btnGo = new GameObject(name);
        btnGo.transform.SetParent(parent, false);
        Image img = btnGo.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        Button btn = btnGo.AddComponent<Button>();

        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = btn.spriteState;
        if (hoverSprite != null) ss.highlightedSprite = hoverSprite;
        if (pressedSprite != null) ss.pressedSprite = pressedSprite;
        btn.spriteState = ss;

        RectTransform rect = btnGo.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(280, 85);
        rect.anchoredPosition = pos;

        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        TextMeshProUGUI txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.font = font;
        txt.text = text;
        txt.fontSize = 26;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = new Color(0.98f, 0.95f, 0.90f); // Warm toasted ivory cream

        var textRect = txtGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = new Vector2(0, 4);

        return btnGo;
    }
}
