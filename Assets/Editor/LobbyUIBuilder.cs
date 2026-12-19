using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LobbyUIBuilder
{
    private static readonly Color DarkWalnutBg = new Color(0.12f, 0.09f, 0.07f, 0.88f);
    private static readonly Color BannerTextColor = new Color(0.98f, 0.95f, 0.90f, 1f); // Bold Cream
    private static readonly Color CarvedWoodTextColor = new Color(0.22f, 0.12f, 0.05f, 1f); // Dark Carved Wood
    private static readonly Color ButtonTextColor = new Color(0.98f, 0.95f, 0.90f, 1f); // Warm Toasted Cream
    private static readonly Color SubtitleTextColor = new Color(0.85f, 0.75f, 0.55f, 1f); // Warm Gold

    [MenuItem("Tools/Sense And Serve/Build Lobby Character Selection UI")]
    public static void BuildLobbyUI()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.name != "Lobby")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity");
        }

        // Bespoke Handcrafted Sense and Serve UI Suite
        var boardLarge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Large.png");
        var boardMedium = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Medium.png");
        var boardSmall = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_Board_Small.png");
        var boardStone = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Panel_HUD_Pill.png");
        var bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Banner_Title_Header.png");
        var btnBig = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Normal.png");
        var btnBigPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Big_Pressed.png");
        var btnMed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Normal.png");
        var btnMedPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Button_Medium_Pressed.png");
        var divSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Divider_Culinary_Wood.png");
        var tmproFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
        if (tmproFont == null) tmproFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        if (boardLarge == null || bannerSprite == null || btnBig == null || tmproFont == null)
        {
            Debug.LogError("[LobbyUIBuilder] Missing Custom UI Assets! Check Assets/Sprites/CustomUI.");
            return;
        }

        // Locate Canvas & LobbyManager
        GameObject lobbyCanvas = GameObject.Find("LobbyCanvas");
        if (lobbyCanvas == null)
        {
            Debug.LogError("[LobbyUIBuilder] LobbyCanvas not found!");
            return;
        }

        LobbyUI lobbyUI = Object.FindAnyObjectByType<LobbyUI>();
        if (lobbyUI == null)
        {
            Debug.LogError("[LobbyUIBuilder] LobbyUI script not found!");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(lobbyCanvas, "Restyle Lobby UI");
        Undo.RecordObject(lobbyUI, "Restyle Lobby UI References");

        // CanvasScaler settings
        CanvasScaler scaler = lobbyCanvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Clean up duplicate BottomHUDPanels or extra children
        for (int i = lobbyCanvas.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = lobbyCanvas.transform.GetChild(i);
            if (child.name == "BottomHUDPanel")
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        // ==========================================
        // 1. RE-STYLE SELECTION PANEL
        // ==========================================
        Transform selPanelTrans = lobbyCanvas.transform.Find("SelectionPanel");
        GameObject selPanelGo;
        if (selPanelTrans == null)
        {
            selPanelGo = new GameObject("SelectionPanel");
            selPanelGo.transform.SetParent(lobbyCanvas.transform, false);
        }
        else
        {
            selPanelGo = selPanelTrans.gameObject;
        }

        selPanelGo.SetActive(true);
        RectTransform selRect = selPanelGo.GetComponent<RectTransform>();
        if (selRect == null) selRect = selPanelGo.AddComponent<RectTransform>();
        selRect.anchorMin = Vector2.zero;
        selRect.anchorMax = Vector2.one;
        selRect.offsetMin = Vector2.zero;
        selRect.offsetMax = Vector2.zero;

        // Background dark rustic vignette
        var selBgImg = selPanelGo.GetComponent<UnityEngine.UI.Image>();
        if (selBgImg == null) selBgImg = selPanelGo.AddComponent<UnityEngine.UI.Image>();
        selBgImg.sprite = null;
        selBgImg.color = DarkWalnutBg;
        selBgImg.raycastTarget = true;

        // Top Header Banner
        Transform topHeaderTrans = selPanelGo.transform.Find("HeaderBanner");
        GameObject topHeaderGo = topHeaderTrans != null ? topHeaderTrans.gameObject : new GameObject("HeaderBanner");
        topHeaderGo.transform.SetParent(selPanelGo.transform, false);
        var headerImg = topHeaderGo.GetComponent<UnityEngine.UI.Image>();
        if (headerImg == null) headerImg = topHeaderGo.AddComponent<UnityEngine.UI.Image>();
        headerImg.sprite = bannerSprite;
        var headerRect = topHeaderGo.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.5f, 0.5f);
        headerRect.anchorMax = new Vector2(0.5f, 0.5f);
        headerRect.anchoredPosition = new Vector2(0, 475);
        headerRect.sizeDelta = new Vector2(560, 100);

        Transform topTitleTrans = topHeaderGo.transform.Find("HeaderText");
        GameObject topTitleGo = topTitleTrans != null ? topTitleTrans.gameObject : new GameObject("HeaderText");
        topTitleGo.transform.SetParent(topHeaderGo.transform, false);
        var headerTxt = topTitleGo.GetComponent<TextMeshProUGUI>();
        if (headerTxt == null) headerTxt = topTitleGo.AddComponent<TextMeshProUGUI>();
        headerTxt.font = tmproFont;
        headerTxt.text = "CHARACTER SELECTION";
        headerTxt.fontSize = 32;
        headerTxt.fontStyle = FontStyles.Bold;
        headerTxt.alignment = TextAlignmentOptions.Center;
        headerTxt.color = BannerTextColor;
        var topTitleRect = topTitleGo.GetComponent<RectTransform>();
        topTitleRect.anchorMin = Vector2.zero;
        topTitleRect.anchorMax = Vector2.one;
        topTitleRect.offsetMin = Vector2.zero;
        topTitleRect.offsetMax = new Vector2(0, 6);

        // Subtitle Text
        Transform subTitleTrans = selPanelGo.transform.Find("SubtitleText");
        GameObject subTitleGo = subTitleTrans != null ? subTitleTrans.gameObject : new GameObject("SubtitleText");
        subTitleGo.transform.SetParent(selPanelGo.transform, false);
        var subTxt = subTitleGo.GetComponent<TextMeshProUGUI>();
        if (subTxt == null) subTxt = subTitleGo.AddComponent<TextMeshProUGUI>();
        subTxt.font = tmproFont;
        subTxt.text = "Choose your culinary role to prepare for the dinner rush";
        subTxt.fontSize = 18;
        subTxt.fontStyle = FontStyles.Italic;
        subTxt.alignment = TextAlignmentOptions.Center;
        subTxt.color = SubtitleTextColor;
        var subRect = subTitleGo.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0.5f, 0.5f);
        subRect.anchorMax = new Vector2(0.5f, 0.5f);
        subRect.anchoredPosition = new Vector2(0, 420);
        subRect.sizeDelta = new Vector2(700, 30);

        // ==========================================
        // 2. LEFT PANEL (Character Preview & Dossier)
        // ==========================================
        Transform leftPanelTrans = selPanelGo.transform.Find("LeftSidePanel");
        GameObject leftPanelGo = leftPanelTrans != null ? leftPanelTrans.gameObject : new GameObject("LeftSidePanel");
        leftPanelGo.transform.SetParent(selPanelGo.transform, false);
        var leftImg = leftPanelGo.GetComponent<UnityEngine.UI.Image>();
        if (leftImg == null) leftImg = leftPanelGo.AddComponent<UnityEngine.UI.Image>();
        leftImg.sprite = boardLarge;
        leftImg.color = Color.white;
        RectTransform leftRect = leftPanelGo.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0.5f, 0.5f);
        leftRect.anchorMax = new Vector2(0.5f, 0.5f);
        leftRect.anchoredPosition = new Vector2(-420, -45);
        leftRect.sizeDelta = new Vector2(720, 840);

        // Left Banner (Role Title)
        Transform leftBannerTrans = leftPanelGo.transform.Find("RoleTitleBanner");
        GameObject leftBannerGo = leftBannerTrans != null ? leftBannerTrans.gameObject : new GameObject("RoleTitleBanner");
        leftBannerGo.transform.SetParent(leftPanelGo.transform, false);
        var lBannerImg = leftBannerGo.GetComponent<UnityEngine.UI.Image>();
        if (lBannerImg == null) lBannerImg = leftBannerGo.AddComponent<UnityEngine.UI.Image>();
        lBannerImg.sprite = bannerSprite;
        var lBannerRect = leftBannerGo.GetComponent<RectTransform>();
        lBannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        lBannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        lBannerRect.anchoredPosition = new Vector2(0, 360);
        lBannerRect.sizeDelta = new Vector2(440, 80);

        Transform roleTitleTrans = leftBannerGo.transform.Find("RoleTitle");
        if (roleTitleTrans == null) roleTitleTrans = leftPanelGo.transform.Find("RoleTitle");
        GameObject roleTitleGo = roleTitleTrans != null ? roleTitleTrans.gameObject : new GameObject("RoleTitle");
        roleTitleGo.transform.SetParent(leftBannerGo.transform, false);
        var roleTitleTxt = roleTitleGo.GetComponent<TextMeshProUGUI>();
        if (roleTitleTxt == null) roleTitleTxt = roleTitleGo.AddComponent<TextMeshProUGUI>();
        roleTitleTxt.font = tmproFont;
        roleTitleTxt.text = "BLIND ROLE";
        roleTitleTxt.fontSize = 28;
        roleTitleTxt.fontStyle = FontStyles.Bold;
        roleTitleTxt.alignment = TextAlignmentOptions.Center;
        roleTitleTxt.color = BannerTextColor;
        var rTitleRect = roleTitleGo.GetComponent<RectTransform>();
        rTitleRect.anchorMin = Vector2.zero;
        rTitleRect.anchorMax = Vector2.one;
        rTitleRect.offsetMin = Vector2.zero;
        rTitleRect.offsetMax = new Vector2(0, 4);

        // Character Preview Inset Frame
        Transform previewFrameTrans = leftPanelGo.transform.Find("PreviewFrame");
        GameObject previewFrameGo = previewFrameTrans != null ? previewFrameTrans.gameObject : new GameObject("PreviewFrame");
        previewFrameGo.transform.SetParent(leftPanelGo.transform, false);
        var pfImg = previewFrameGo.GetComponent<UnityEngine.UI.Image>();
        if (pfImg == null) pfImg = previewFrameGo.AddComponent<UnityEngine.UI.Image>();
        pfImg.sprite = boardStone != null ? boardStone : boardSmall;
        pfImg.type = UnityEngine.UI.Image.Type.Sliced;
        pfImg.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        var pfRect = previewFrameGo.GetComponent<RectTransform>();
        pfRect.anchorMin = new Vector2(0.5f, 0.5f);
        pfRect.anchorMax = new Vector2(0.5f, 0.5f);
        pfRect.anchoredPosition = new Vector2(0, 140);
        pfRect.sizeDelta = new Vector2(560, 330);

        // Raw Image Viewport
        Transform rawImgTrans = previewFrameGo.transform.Find("CharacterPreviewImage");
        if (rawImgTrans == null) rawImgTrans = leftPanelGo.transform.Find("CharacterPreviewImage");
        GameObject rawImgGo = rawImgTrans != null ? rawImgTrans.gameObject : new GameObject("CharacterPreviewImage");
        rawImgGo.transform.SetParent(previewFrameGo.transform, false);
        var previewRaw = rawImgGo.GetComponent<RawImage>();
        if (previewRaw == null) previewRaw = rawImgGo.AddComponent<RawImage>();
        var rawRect = rawImgGo.GetComponent<RectTransform>();
        rawRect.anchorMin = new Vector2(0.5f, 0.5f);
        rawRect.anchorMax = new Vector2(0.5f, 0.5f);
        rawRect.anchoredPosition = Vector2.zero;
        rawRect.sizeDelta = new Vector2(530, 300);

        // Divider
        Transform divLeftTrans = leftPanelGo.transform.Find("DividerLeft");
        GameObject divLeftGo = divLeftTrans != null ? divLeftTrans.gameObject : new GameObject("DividerLeft");
        divLeftGo.transform.SetParent(leftPanelGo.transform, false);
        var divLeftImg = divLeftGo.GetComponent<UnityEngine.UI.Image>();
        if (divLeftImg == null) divLeftImg = divLeftGo.AddComponent<UnityEngine.UI.Image>();
        divLeftImg.sprite = divSprite;
        var divLeftRect = divLeftGo.GetComponent<RectTransform>();
        divLeftRect.anchorMin = new Vector2(0.5f, 0.5f);
        divLeftRect.anchorMax = new Vector2(0.5f, 0.5f);
        divLeftRect.anchoredPosition = new Vector2(0, -50);
        divLeftRect.sizeDelta = new Vector2(560, 12);

        // Role Description
        Transform descTrans = leftPanelGo.transform.Find("RoleDescription");
        GameObject descGo = descTrans != null ? descTrans.gameObject : new GameObject("RoleDescription");
        descGo.transform.SetParent(leftPanelGo.transform, false);
        var descTxt = descGo.GetComponent<TextMeshProUGUI>();
        if (descTxt == null) descTxt = descGo.AddComponent<TextMeshProUGUI>();
        descTxt.font = tmproFont;
        descTxt.fontSize = 20;
        descTxt.lineSpacing = 15;
        descTxt.color = CarvedWoodTextColor;
        descTxt.alignment = TextAlignmentOptions.TopLeft;
        descTxt.text = "BLIND ROLE:\n- Screen is dark, relies on vibration & visual pings.\n- High movement focus.\n- Works with Deaf and Mute teammates.";
        var descRect = descGo.GetComponent<RectTransform>();
        descRect.anchorMin = new Vector2(0.5f, 0.5f);
        descRect.anchorMax = new Vector2(0.5f, 0.5f);
        descRect.anchoredPosition = new Vector2(0, -165);
        descRect.sizeDelta = new Vector2(540, 175);

        // Confirm Role Button
        Transform confirmBtnTrans = leftPanelGo.transform.Find("ConfirmRoleButton");
        GameObject confirmBtnGo = confirmBtnTrans != null ? confirmBtnTrans.gameObject : new GameObject("ConfirmRoleButton");
        confirmBtnGo.transform.SetParent(leftPanelGo.transform, false);
        var cBtnImg = confirmBtnGo.GetComponent<UnityEngine.UI.Image>();
        if (cBtnImg == null) cBtnImg = confirmBtnGo.AddComponent<UnityEngine.UI.Image>();
        cBtnImg.sprite = btnBig;
        var confirmBtn = confirmBtnGo.GetComponent<Button>();
        if (confirmBtn == null) confirmBtn = confirmBtnGo.AddComponent<Button>();
        confirmBtn.transition = Selectable.Transition.SpriteSwap;
        var ssConfirm = confirmBtn.spriteState;
        ssConfirm.pressedSprite = btnBigPressed;
        ssConfirm.highlightedSprite = btnBigPressed;
        confirmBtn.spriteState = ssConfirm;
        var cBtnRect = confirmBtnGo.GetComponent<RectTransform>();
        cBtnRect.anchorMin = new Vector2(0.5f, 0.5f);
        cBtnRect.anchorMax = new Vector2(0.5f, 0.5f);
        cBtnRect.anchoredPosition = new Vector2(0, -325);
        cBtnRect.sizeDelta = new Vector2(380, 95);

        Transform cTxtTrans = confirmBtnGo.transform.Find("Text");
        GameObject cTxtGo = cTxtTrans != null ? cTxtTrans.gameObject : new GameObject("Text");
        cTxtGo.transform.SetParent(confirmBtnGo.transform, false);
        var cTxt = cTxtGo.GetComponent<TextMeshProUGUI>();
        if (cTxt == null) cTxt = cTxtGo.AddComponent<TextMeshProUGUI>();
        cTxt.font = tmproFont;
        cTxt.text = "CONFIRM ROLE";
        cTxt.fontSize = 28;
        cTxt.fontStyle = FontStyles.Bold;
        cTxt.alignment = TextAlignmentOptions.Center;
        cTxt.color = CarvedWoodTextColor;
        var cTxtRect = cTxtGo.GetComponent<RectTransform>();
        cTxtRect.anchorMin = Vector2.zero;
        cTxtRect.anchorMax = Vector2.one;
        cTxtRect.offsetMin = Vector2.zero;
        cTxtRect.offsetMax = new Vector2(0, 4);

        // ==========================================
        // 3. RIGHT PANEL (Role Selection Cards)
        // ==========================================
        Transform rightPanelTrans = selPanelGo.transform.Find("RightSidePanel");
        GameObject rightPanelGo = rightPanelTrans != null ? rightPanelTrans.gameObject : new GameObject("RightSidePanel");
        rightPanelGo.transform.SetParent(selPanelGo.transform, false);
        var rightImg = rightPanelGo.GetComponent<UnityEngine.UI.Image>();
        if (rightImg == null) rightImg = rightPanelGo.AddComponent<UnityEngine.UI.Image>();
        rightImg.sprite = boardLarge;
        rightImg.color = Color.white;
        RectTransform rightRect = rightPanelGo.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.5f, 0.5f);
        rightRect.anchorMax = new Vector2(0.5f, 0.5f);
        rightRect.anchoredPosition = new Vector2(420, -45);
        rightRect.sizeDelta = new Vector2(720, 840);

        // Right Banner (List Title)
        Transform rightBannerTrans = rightPanelGo.transform.Find("RoleListBanner");
        GameObject rightBannerGo = rightBannerTrans != null ? rightBannerTrans.gameObject : new GameObject("RoleListBanner");
        rightBannerGo.transform.SetParent(rightPanelGo.transform, false);
        var rBannerImg = rightBannerGo.GetComponent<UnityEngine.UI.Image>();
        if (rBannerImg == null) rBannerImg = rightBannerGo.AddComponent<UnityEngine.UI.Image>();
        rBannerImg.sprite = bannerSprite;
        var rBannerRect = rightBannerGo.GetComponent<RectTransform>();
        rBannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        rBannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        rBannerRect.anchoredPosition = new Vector2(0, 360);
        rBannerRect.sizeDelta = new Vector2(440, 80);

        Transform listTitleTrans = rightBannerGo.transform.Find("ListTitle");
        if (listTitleTrans == null) listTitleTrans = rightPanelGo.transform.Find("ListTitle");
        GameObject listTitleGo = listTitleTrans != null ? listTitleTrans.gameObject : new GameObject("ListTitle");
        listTitleGo.transform.SetParent(rightBannerGo.transform, false);
        var listTitleTxt = listTitleGo.GetComponent<TextMeshProUGUI>();
        if (listTitleTxt == null) listTitleTxt = listTitleGo.AddComponent<TextMeshProUGUI>();
        listTitleTxt.font = tmproFont;
        listTitleTxt.text = "SELECT A ROLE";
        listTitleTxt.fontSize = 28;
        listTitleTxt.fontStyle = FontStyles.Bold;
        listTitleTxt.alignment = TextAlignmentOptions.Center;
        listTitleTxt.color = BannerTextColor;
        var lTitleRect = listTitleGo.GetComponent<RectTransform>();
        lTitleRect.anchorMin = Vector2.zero;
        lTitleRect.anchorMax = Vector2.one;
        lTitleRect.offsetMin = Vector2.zero;
        lTitleRect.offsetMax = new Vector2(0, 4);

        // Divider
        Transform divRightTrans = rightPanelGo.transform.Find("DividerRight");
        GameObject divRightGo = divRightTrans != null ? divRightTrans.gameObject : new GameObject("DividerRight");
        divRightGo.transform.SetParent(rightPanelGo.transform, false);
        var divRightImg = divRightGo.GetComponent<UnityEngine.UI.Image>();
        if (divRightImg == null) divRightImg = divRightGo.AddComponent<UnityEngine.UI.Image>();
        divRightImg.sprite = divSprite;
        var divRightRect = divRightGo.GetComponent<RectTransform>();
        divRightRect.anchorMin = new Vector2(0.5f, 0.5f);
        divRightRect.anchorMax = new Vector2(0.5f, 0.5f);
        divRightRect.anchoredPosition = new Vector2(0, 290);
        divRightRect.sizeDelta = new Vector2(560, 12);

        // Role Buttons (Blind, Deaf, Mute)
        var blindBtnGo = SetupRoleButton(rightPanelGo.transform, "BlindButton", "BLIND (Available)", btnBig, btnBigPressed, new Vector2(0, 175), new Vector2(520, 110), tmproFont);
        var deafBtnGo = SetupRoleButton(rightPanelGo.transform, "DeafButton", "DEAF (Available)", btnBig, btnBigPressed, new Vector2(0, 35), new Vector2(520, 110), tmproFont);
        var muteBtnGo = SetupRoleButton(rightPanelGo.transform, "MuteButton", "MUTE (Available)", btnBig, btnBigPressed, new Vector2(0, -105), new Vector2(520, 110), tmproFont);

        // Bottom Info Note
        Transform infoTrans = rightPanelGo.transform.Find("RoleInfoNote");
        GameObject infoGo = infoTrans != null ? infoTrans.gameObject : new GameObject("RoleInfoNote");
        infoGo.transform.SetParent(rightPanelGo.transform, false);
        var infoTxt = infoGo.GetComponent<TextMeshProUGUI>();
        if (infoTxt == null) infoTxt = infoGo.AddComponent<TextMeshProUGUI>();
        infoTxt.font = tmproFont;
        infoTxt.text = "Hover over each role card to inspect character details.\nEvery role provides unique sensory communication.";
        infoTxt.fontSize = 17;
        infoTxt.fontStyle = FontStyles.Italic;
        infoTxt.alignment = TextAlignmentOptions.Center;
        infoTxt.color = new Color(0.35f, 0.22f, 0.12f, 1f);
        var infoRect = infoGo.GetComponent<RectTransform>();
        infoRect.anchorMin = new Vector2(0.5f, 0.5f);
        infoRect.anchorMax = new Vector2(0.5f, 0.5f);
        infoRect.anchoredPosition = new Vector2(0, -250);
        infoRect.sizeDelta = new Vector2(540, 60);

        Transform divBotTrans = rightPanelGo.transform.Find("DividerBottom");
        GameObject divBotGo = divBotTrans != null ? divBotTrans.gameObject : new GameObject("DividerBottom");
        divBotGo.transform.SetParent(rightPanelGo.transform, false);
        var divBotImg = divBotGo.GetComponent<UnityEngine.UI.Image>();
        if (divBotImg == null) divBotImg = divBotGo.AddComponent<UnityEngine.UI.Image>();
        divBotImg.sprite = divSprite;
        var divBotRect = divBotGo.GetComponent<RectTransform>();
        divBotRect.anchorMin = new Vector2(0.5f, 0.5f);
        divBotRect.anchorMax = new Vector2(0.5f, 0.5f);
        divBotRect.anchoredPosition = new Vector2(0, -315);
        divBotRect.sizeDelta = new Vector2(480, 10);

        // ==========================================
        // 4. BOTTOM HUD PANEL (In-Lobby Walking Bar)
        // ==========================================
        GameObject bottomPanelGo = new GameObject("BottomHUDPanel");
        bottomPanelGo.transform.SetParent(lobbyCanvas.transform, false);
        var bPanelImg = bottomPanelGo.AddComponent<UnityEngine.UI.Image>();
        bPanelImg.sprite = boardStone != null ? boardStone : (boardSmall != null ? boardSmall : boardMedium);
        bPanelImg.type = UnityEngine.UI.Image.Type.Sliced;
        var bPanelRect = bottomPanelGo.GetComponent<RectTransform>();
        bPanelRect.anchorMin = new Vector2(0.5f, 0f);
        bPanelRect.anchorMax = new Vector2(0.5f, 0f);
        bPanelRect.pivot = new Vector2(0.5f, 0f);
        bPanelRect.anchoredPosition = new Vector2(0, 25);
        bPanelRect.sizeDelta = new Vector2(1300, 110);

        // Change Role Button
        var changeRoleBtnGo = SetupButton(bottomPanelGo.transform, "ChangeRoleButton", "CHANGE ROLE", btnMed, btnMedPressed, new Vector2(-440, 0), new Vector2(270, 75), tmproFont, 22);

        // Status Message Text
        GameObject statusGo = new GameObject("StatusMessageText");
        statusGo.transform.SetParent(bottomPanelGo.transform, false);
        var statusTxt = statusGo.AddComponent<TextMeshProUGUI>();
        statusTxt.font = tmproFont;
        statusTxt.text = "You picked a role! Walk around the room while waiting for host to start.";
        statusTxt.fontSize = 20;
        statusTxt.fontStyle = FontStyles.Bold;
        statusTxt.alignment = TextAlignmentOptions.Center;
        statusTxt.color = CarvedWoodTextColor;
        var statusRect = statusGo.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0.5f);
        statusRect.anchorMax = new Vector2(0.5f, 0.5f);
        statusRect.anchoredPosition = Vector2.zero;
        statusRect.sizeDelta = new Vector2(560, 80);

        // Start Level Button
        var startLevelBtnGo = SetupButton(bottomPanelGo.transform, "StartLevelButton", "START LEVEL 1", btnMed, btnMedPressed, new Vector2(440, 0), new Vector2(270, 75), tmproFont, 22);

        bottomPanelGo.SetActive(false); // Initially false when role selection is open

        // ==========================================
        // 5. RE-BIND SERIALIZED FIELDS ON LOBBYUI
        // ==========================================
        SerializedObject lobbySo = new SerializedObject(lobbyUI);
        lobbySo.FindProperty("selectionPanel").objectReferenceValue = selPanelGo;
        lobbySo.FindProperty("bottomHUDPanel").objectReferenceValue = bottomPanelGo;
        lobbySo.FindProperty("roleTitleText").objectReferenceValue = roleTitleTxt;
        lobbySo.FindProperty("roleDescriptionText").objectReferenceValue = descTxt;
        lobbySo.FindProperty("previewRawImage").objectReferenceValue = previewRaw;

        lobbySo.FindProperty("blindButton").objectReferenceValue = blindBtnGo.GetComponent<Button>();
        lobbySo.FindProperty("blindStatusText").objectReferenceValue = blindBtnGo.GetComponentInChildren<TextMeshProUGUI>();

        lobbySo.FindProperty("deafButton").objectReferenceValue = deafBtnGo.GetComponent<Button>();
        lobbySo.FindProperty("deafStatusText").objectReferenceValue = deafBtnGo.GetComponentInChildren<TextMeshProUGUI>();

        lobbySo.FindProperty("muteButton").objectReferenceValue = muteBtnGo.GetComponent<Button>();
        lobbySo.FindProperty("muteStatusText").objectReferenceValue = muteBtnGo.GetComponentInChildren<TextMeshProUGUI>();

        lobbySo.FindProperty("confirmRoleButton").objectReferenceValue = confirmBtnGo.GetComponent<Button>();
        lobbySo.FindProperty("changeRoleButton").objectReferenceValue = changeRoleBtnGo.GetComponent<Button>();
        lobbySo.FindProperty("startLevelButton").objectReferenceValue = startLevelBtnGo.GetComponent<Button>();
        lobbySo.FindProperty("statusMessageText").objectReferenceValue = statusTxt;

        lobbySo.ApplyModifiedProperties();

        // Mark scene dirty and save
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("[LobbyUIBuilder] SUCCESS! Lobby Character Selection UI restyled with authentic fantasy wood & parchment theme!");
    }

    private static GameObject SetupRoleButton(Transform parent, string name, string text, Sprite sprite, Sprite pressedSprite, Vector2 pos, Vector2 size, TMP_FontAsset font)
    {
        Transform existing = parent.Find(name);
        GameObject btnGo = existing != null ? existing.gameObject : new GameObject(name);
        btnGo.transform.SetParent(parent, false);

        var img = btnGo.GetComponent<UnityEngine.UI.Image>();
        if (img == null) img = btnGo.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = Color.white;

        var btn = btnGo.GetComponent<Button>();
        if (btn == null) btn = btnGo.AddComponent<Button>();
        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = btn.spriteState;
        ss.pressedSprite = pressedSprite;
        ss.highlightedSprite = pressedSprite;
        btn.spriteState = ss;

        var rect = btnGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Transform txtTrans = btnGo.transform.Find("Text");
        GameObject txtGo = txtTrans != null ? txtTrans.gameObject : new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        var txt = txtGo.GetComponent<TextMeshProUGUI>();
        if (txt == null) txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.font = font;
        txt.text = text;
        txt.fontSize = 24;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = ButtonTextColor;
        txt.raycastTarget = false; // Important: don't block clicks to button

        var txtRect = txtGo.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = new Vector2(0, 4);

        return btnGo;
    }

    private static GameObject SetupButton(Transform parent, string name, string text, Sprite sprite, Sprite pressedSprite, Vector2 pos, Vector2 size, TMP_FontAsset font, float fontSize)
    {
        Transform existing = parent.Find(name);
        GameObject btnGo = existing != null ? existing.gameObject : new GameObject(name);
        btnGo.transform.SetParent(parent, false);

        var img = btnGo.GetComponent<UnityEngine.UI.Image>();
        if (img == null) img = btnGo.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = Color.white;

        var btn = btnGo.GetComponent<Button>();
        if (btn == null) btn = btnGo.AddComponent<Button>();
        btn.transition = Selectable.Transition.SpriteSwap;
        var ss = btn.spriteState;
        ss.pressedSprite = pressedSprite;
        ss.highlightedSprite = pressedSprite;
        btn.spriteState = ss;

        var rect = btnGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Transform txtTrans = btnGo.transform.Find("Text");
        GameObject txtGo = txtTrans != null ? txtTrans.gameObject : new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        var txt = txtGo.GetComponent<TextMeshProUGUI>();
        if (txt == null) txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.font = font;
        txt.text = text;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = ButtonTextColor;
        txt.raycastTarget = false;

        var txtRect = txtGo.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = new Vector2(0, 4);

        return btnGo;
    }
}
