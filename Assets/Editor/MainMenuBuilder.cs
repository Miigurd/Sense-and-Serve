using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class MainMenuBuilder : EditorWindow
{
    [MenuItem("Tools/Sense And Serve/Build Main Menu UI")]
    public static void BuildMenu()
    {
        if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/MainMenu.unity")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        }

        // First ensure textures exist
        MainMenuBackgroundAssetGenerator.GenerateAll();
        CustomUIGenerator.GenerateAllUI();

        var oldCanvas = GameObject.Find("MainMenuCanvas_Gen");
        if (oldCanvas != null)
        {
            Undo.DestroyObjectImmediate(oldCanvas);
        }

        // EventSystem
        var oldEs = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (oldEs != null) Undo.DestroyObjectImmediate(oldEs.gameObject);

        GameObject esGo = new GameObject("EventSystem_Gen");
        esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
        esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");

        // NetworkManagerUI
        var networkUI = Object.FindAnyObjectByType<NetworkManagerUI>();

        GameObject canvasGo = new GameObject("MainMenuCanvas_Gen");
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create Main Menu Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var menuUI = canvasGo.AddComponent<MainMenuUI>();
        var bgController = canvasGo.AddComponent<MainMenuBackgroundController>();

        if (networkUI == null)
        {
            networkUI = canvasGo.AddComponent<NetworkManagerUI>();
        }

        // Load Sprites
        var vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Background/MainMenu_Vignette.png");
        var patternTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Background/MainMenu_KitchenPattern.png");
        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Background/MainMenu_SoftGlow.png");
        var logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Logo/Sense_and_Serve_Logo_Transparent.png");

        // Bespoke Handcrafted Sense and Serve UI Suite
        var btnBig = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Normal.png");
        var btnBigHover = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Hover.png");
        var btnBigPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Pressed.png");

        var btnMed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Normal.png");
        var btnMedHover = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Hover.png");
        var btnMedPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Pressed.png");

        var boardLarge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Large.png");
        var bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Banner_Title_Header.png");
        var closeBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Close_Normal.png");
        var closeBtnHover = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Close_Hover.png");
        var closeBtnPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Close_Pressed.png");

        var tmproFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
        if (tmproFont == null) tmproFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        // 1. Static Vignette Backdrop (Warm Hearth Ambient Layer)
        GameObject bgGo = new GameObject("Backdrop_Vignette");
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImage = bgGo.AddComponent<Image>();
        if (vignetteSprite != null)
        {
            bgImage.sprite = vignetteSprite;
            bgImage.type = Image.Type.Simple;
        }
        else
        {
            bgImage.color = new Color(0.18f, 0.12f, 0.08f);
        }
        var bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(-60, -60);
        bgRect.offsetMax = new Vector2(60, 60);

        // 2. Parallax Wallpaper Pattern Container
        GameObject patternContainerGo = new GameObject("PatternContainer");
        patternContainerGo.transform.SetParent(canvasGo.transform, false);
        var patternContainerRect = patternContainerGo.AddComponent<RectTransform>();
        patternContainerRect.anchorMin = Vector2.zero;
        patternContainerRect.anchorMax = Vector2.one;
        patternContainerRect.offsetMin = new Vector2(-80, -80);
        patternContainerRect.offsetMax = new Vector2(80, 80);

        GameObject patternRawGo = new GameObject("WallpaperPattern");
        patternRawGo.transform.SetParent(patternContainerGo.transform, false);
        var rawImg = patternRawGo.AddComponent<RawImage>();
        rawImg.texture = patternTexture;
        rawImg.color = new Color(0.92f, 0.76f, 0.52f, 0.09f); // Subtle warm golden parchment watermark
        rawImg.uvRect = new Rect(0, 0, 7.5f, 4.2f); // Tile across 1920x1080
        var rawRect = patternRawGo.GetComponent<RectTransform>();
        rawRect.anchorMin = Vector2.zero;
        rawRect.anchorMax = Vector2.one;
        rawRect.offsetMin = Vector2.zero;
        rawRect.offsetMax = Vector2.zero;

        // 3. Background Ingredients Container (Soft / Distant layer)
        GameObject bgIngGo = new GameObject("BackgroundIngredientsContainer");
        bgIngGo.transform.SetParent(canvasGo.transform, false);
        var bgIngRect = bgIngGo.AddComponent<RectTransform>();
        bgIngRect.anchorMin = Vector2.zero;
        bgIngRect.anchorMax = Vector2.one;
        bgIngRect.offsetMin = Vector2.zero;
        bgIngRect.offsetMax = Vector2.zero;

        // 4. Foreground Ingredients Container (Crisp / Closer layer)
        GameObject fgIngGo = new GameObject("ForegroundIngredientsContainer");
        fgIngGo.transform.SetParent(canvasGo.transform, false);
        var fgIngRect = fgIngGo.AddComponent<RectTransform>();
        fgIngRect.anchorMin = Vector2.zero;
        fgIngRect.anchorMax = Vector2.one;
        fgIngRect.offsetMin = Vector2.zero;
        fgIngRect.offsetMax = Vector2.zero;

        // 4B. Ember Particles Container
        GameObject emberGo = new GameObject("EmberParticlesContainer");
        emberGo.transform.SetParent(canvasGo.transform, false);
        var emberRect = emberGo.AddComponent<RectTransform>();
        emberRect.anchorMin = Vector2.zero;
        emberRect.anchorMax = Vector2.one;
        emberRect.offsetMin = Vector2.zero;
        emberRect.offsetMax = Vector2.zero;

        // 5. Logo Halo / Backlight
        GameObject logoBacklightGo = new GameObject("LogoBacklight");
        logoBacklightGo.transform.SetParent(canvasGo.transform, false);
        var backlightImg = logoBacklightGo.AddComponent<Image>();
        if (glowSprite != null) backlightImg.sprite = glowSprite;
        backlightImg.color = new Color(1f, 0.74f, 0.38f, 0.45f); // Warm radiant amber spotlight glow
        var backlightRect = logoBacklightGo.GetComponent<RectTransform>();
        backlightRect.anchorMin = new Vector2(0.5f, 0.5f);
        backlightRect.anchorMax = new Vector2(0.5f, 0.5f);
        backlightRect.anchoredPosition = new Vector2(0, 200);
        backlightRect.sizeDelta = new Vector2(950, 580);

        // 6. Logo Container (Balanced Golden Ratio Scale)
        GameObject logoGo = new GameObject("Logo");
        logoGo.transform.SetParent(canvasGo.transform, false);
        var logoImage = logoGo.AddComponent<Image>();
        logoImage.sprite = logoSprite;
        logoImage.preserveAspect = true;
        var logoRect = logoGo.GetComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0.5f, 0.5f);
        logoRect.anchorMax = new Vector2(0.5f, 0.5f);
        logoRect.anchoredPosition = new Vector2(0, 195);
        logoRect.sizeDelta = new Vector2(700, 480);

        // 7. Play and Quit Buttons (Carved warm teak butcher-block buttons grounded beneath logo)
        var playBtnGo = CreateButton(canvasGo.transform, "PlayButton", "PLAY", btnBig, btnBigHover, btnBigPressed, new Vector2(0, -95), new Vector2(360, 95), tmproFont, 38);
        var quitBtnGo = CreateButton(canvasGo.transform, "QuitButton", "QUIT", btnBig, btnBigHover, btnBigPressed, new Vector2(0, -210), new Vector2(360, 95), tmproFont, 38);

        // 8. Load In-game Culinary Sprites for Floating System
        string[] ingredientPaths = new string[]
        {
            "Assets/Sprites/Chicken_Adobo/Garlic_Bulb.png",
            "Assets/Sprites/Pork_Sinigang/Tomato.png",
            "Assets/Sprites/Pancit/Carrots.png",
            "Assets/Sprites/Pancit/Carrots_cut.png",
            "Assets/Sprites/Lumpia/Lumpia_Cooked.png",
            "Assets/Sprites/Pork_Sinigang/Spinach.png",
            "Assets/Sprites/Rice/Cooked_Rice.png",
            "Assets/Sprites/Tocino/Pork_Slices.png",
            "Assets/Sprites/Beef_Tapa/Beef_Strips.png",
            "Assets/Sprites/Chicken_Adobo/Cooked_Chicken_Adobo.png",
            "Assets/Sprites/Pancit/Cooked_Pancit.png",
            "Assets/Sprites/Pork_Sinigang/Cooked_Sinigang.png",
            "Assets/Sprites/Beef_Tapa/Cooked_Tapa.png",
            "Assets/Sprites/Tocino/Cooked_Tocino.png"
        };

        var loadedSprites = new List<Sprite>();
        foreach (var p in ingredientPaths)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (sp != null) loadedSprites.Add(sp);
        }

        // Configure MainMenuBackgroundController
        var bgSo = new SerializedObject(bgController);
        bgSo.FindProperty("wallpaperPattern").objectReferenceValue = rawImg;
        bgSo.FindProperty("patternContainer").objectReferenceValue = patternContainerRect;
        bgSo.FindProperty("bgIngredientsContainer").objectReferenceValue = bgIngRect;
        bgSo.FindProperty("fgIngredientsContainer").objectReferenceValue = fgIngRect;
        bgSo.FindProperty("emberParticlesContainer").objectReferenceValue = emberRect;
        bgSo.FindProperty("logoTransform").objectReferenceValue = logoRect;
        bgSo.FindProperty("logoBacklight").objectReferenceValue = backlightImg;

        var spritesProp = bgSo.FindProperty("ingredientSprites");
        spritesProp.arraySize = loadedSprites.Count;
        for (int i = 0; i < loadedSprites.Count; i++)
        {
            spritesProp.GetArrayElementAtIndex(i).objectReferenceValue = loadedSprites[i];
        }
        bgSo.ApplyModifiedProperties();

        // Populate visual elements into the scene hierarchy
        bgController.BuildHierarchyVisuals(loadedSprites.ToArray(), glowSprite);
        bgController.BindSceneElements();

        // 9. Modal Overlay Container
        GameObject modalOverlay = new GameObject("PlayModal");
        modalOverlay.transform.SetParent(canvasGo.transform, false);
        var overlayImg = modalOverlay.AddComponent<Image>();
        overlayImg.color = new Color(0, 0, 0, 0.72f);
        var overlayRect = modalOverlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        modalOverlay.SetActive(false);

        // Modal Parchment Recipe Board
        GameObject boardGo = new GameObject("ModalBoard");
        boardGo.transform.SetParent(modalOverlay.transform, false);
        var modalImage = boardGo.AddComponent<Image>();
        modalImage.sprite = boardLarge;
        modalImage.type = Image.Type.Sliced;
        var modalRect = boardGo.GetComponent<RectTransform>();
        modalRect.sizeDelta = new Vector2(680, 440);
        modalRect.anchoredPosition = Vector2.zero;

        // Modal Title Banner Plaque
        GameObject titleBannerGo = new GameObject("TitleBanner");
        titleBannerGo.transform.SetParent(boardGo.transform, false);
        var bannerImg = titleBannerGo.AddComponent<Image>();
        bannerImg.sprite = bannerSprite;
        bannerImg.type = Image.Type.Sliced;
        var bannerRect = titleBannerGo.GetComponent<RectTransform>();
        bannerRect.sizeDelta = new Vector2(380, 80);
        bannerRect.anchoredPosition = new Vector2(0, 150);

        GameObject modalTitleGo = new GameObject("Title");
        modalTitleGo.transform.SetParent(titleBannerGo.transform, false);
        var modalTitle = modalTitleGo.AddComponent<TextMeshProUGUI>();
        modalTitle.text = "SELECT MODE";
        modalTitle.font = tmproFont;
        modalTitle.fontSize = 32;
        modalTitle.fontStyle = FontStyles.Bold;
        modalTitle.alignment = TextAlignmentOptions.Center;
        modalTitle.color = new Color(0.98f, 0.95f, 0.90f);
        var modalTitleRect = modalTitleGo.GetComponent<RectTransform>();
        modalTitleRect.anchorMin = Vector2.zero;
        modalTitleRect.anchorMax = Vector2.one;
        modalTitleRect.offsetMin = Vector2.zero;
        modalTitleRect.offsetMax = new Vector2(0, 4);

        // Host and Join Buttons
        var hostBtnGo = CreateButton(boardGo.transform, "HostButton", "Host Game", btnMed, btnMedHover, btnMedPressed, new Vector2(-150, -30), new Vector2(260, 85), tmproFont, 26);
        var joinBtnGo = CreateButton(boardGo.transform, "JoinButton", "Join Game", btnMed, btnMedHover, btnMedPressed, new Vector2(150, -30), new Vector2(260, 85), tmproFont, 26);

        // Circular Wooden Token Close Button
        GameObject closeBtnGo = new GameObject("CloseButton");
        closeBtnGo.transform.SetParent(boardGo.transform, false);
        var closeImg = closeBtnGo.AddComponent<Image>();
        closeImg.sprite = closeBtn;
        var closeB = closeBtnGo.AddComponent<Button>();
        closeB.transition = Selectable.Transition.SpriteSwap;
        var closeSS = closeB.spriteState;
        closeSS.highlightedSprite = closeBtnHover;
        closeSS.pressedSprite = closeBtnPressed;
        closeB.spriteState = closeSS;

        var closeRect = closeBtnGo.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1, 1);
        closeRect.anchorMax = new Vector2(1, 1);
        closeRect.pivot = new Vector2(1, 1);
        closeRect.anchoredPosition = new Vector2(-18, -18);
        closeRect.sizeDelta = new Vector2(60, 60);

        // Wire up Serialized Object fields
        var menuSo = new SerializedObject(menuUI);
        menuSo.FindProperty("playModal").objectReferenceValue = modalOverlay;
        menuSo.ApplyModifiedProperties();

        var networkSo = new SerializedObject(networkUI);
        networkSo.FindProperty("connectionPanel").objectReferenceValue = modalOverlay;
        networkSo.FindProperty("hostButton").objectReferenceValue = hostBtnGo.GetComponent<Button>();
        networkSo.FindProperty("clientButton").objectReferenceValue = joinBtnGo.GetComponent<Button>();
        networkSo.ApplyModifiedProperties();

        // Wire up UnityEvents for Play/Quit/Close
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(playBtnGo.GetComponent<Button>().onClick, new UnityEngine.Events.UnityAction(menuUI.OnPlayClicked));
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(quitBtnGo.GetComponent<Button>().onClick, new UnityEngine.Events.UnityAction(menuUI.OnQuitClicked));
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(closeB.onClick, new UnityEngine.Events.UnityAction(menuUI.OnCloseModalClicked));

        // 10. Background Music (BGM) Setup
        var oldBgm = Object.FindAnyObjectByType<MainMenuBGM>();
        if (oldBgm != null) Undo.DestroyObjectImmediate(oldBgm.gameObject);

        GameObject bgmGo = new GameObject("MainMenuBGM");
        Undo.RegisterCreatedObjectUndo(bgmGo, "Create MainMenuBGM");
        var bgmComp = bgmGo.AddComponent<MainMenuBGM>();
        var audioSrc = bgmGo.GetComponent<AudioSource>();
        if (audioSrc != null)
        {
            audioSrc.playOnAwake = false;
            audioSrc.loop = true;
        }

        var bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/MainMenu_CozyKitchen_BGM.wav");
        if (bgmClip != null)
        {
            bgmComp.mainMenuMusic = bgmClip;
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[MainMenuBuilder] Successfully generated stunning dynamic moving Main Menu background and Bespoke UI Canvas!");
    }

    static GameObject CreateButton(Transform parent, string name, string text, Sprite sprite, Sprite hoverSprite, Sprite pressedSprite, Vector2 pos, Vector2 size, TMP_FontAsset font, float fontSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        var btn = go.AddComponent<Button>();

        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = btn.spriteState;
        if (hoverSprite != null) ss.highlightedSprite = hoverSprite;
        if (pressedSprite != null) ss.pressedSprite = pressedSprite;
        btn.spriteState = ss;

        var rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var txt = textGo.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.font = font;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        // Warm ivory toasted cream text with carved depth
        txt.color = new Color(0.98f, 0.95f, 0.90f);

        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = new Vector2(0, 4);

        return go;
    }
}
