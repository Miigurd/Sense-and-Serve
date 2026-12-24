using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class DisconnectHandler : MonoBehaviour
{
    public static bool RoomFull;
    public static bool ShowDisconnectPopup = false;
    public static bool DidLeaveIntentionally = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 0 is usually Main Menu scene index
        if (scene.buildIndex == 0 && ShowDisconnectPopup && !DidLeaveIntentionally)
        {
            ShowPopup();
            ShowDisconnectPopup = false;
        }
        
        // Reset intentional flag after landing in main menu
        if (scene.buildIndex == 0)
        {
            DidLeaveIntentionally = false;
            RoomFull = false;
        }
    }

    public static void ShowPopup()
    {
        // Bespoke Handcrafted Sense & Serve Bistro UI Suite
        Sprite boardSprite = Resources.Load<Sprite>("CustomUI/Panel_Board_Medium") ?? Resources.Load<Sprite>("CustomUI/Panel_Board_Small");
        Sprite bannerSprite = Resources.Load<Sprite>("CustomUI/Banner_Title_Header");
        Sprite divSprite = Resources.Load<Sprite>("CustomUI/Divider_Culinary_Wood");
        Sprite btnNormal = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        Sprite btnHover = Resources.Load<Sprite>("CustomUI/Button_Medium_Hover");
        Sprite btnPressed = Resources.Load<Sprite>("CustomUI/Button_Medium_Pressed");

        TMP_FontAsset fontBold = Resources.Load<TMP_FontAsset>("Fonts & Materials/SenseAndServe-Bistro-Bold SDF");
        TMP_FontAsset fontMed = Resources.Load<TMP_FontAsset>("Fonts & Materials/SenseAndServe-Bistro-Medium SDF") ?? fontBold;

        AudioClip clickClip = Resources.Load<AudioClip>("Audio/Bistro_Plate_Place");

        // 1. Canvas Setup
        GameObject canvasGo = new GameObject("DisconnectPopupCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; 

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // Ensure cursor is free to click the popup
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 2. Fullscreen Dark Vignette Overlay
        GameObject bgGo = new GameObject("DarkOverlay");
        bgGo.transform.SetParent(canvasGo.transform, false);
        Image bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.05f, 0.03f, 0.78f);
        RectTransform bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // 3. Wooden Parchment Board
        GameObject boardGo = new GameObject("WoodenBoard");
        boardGo.transform.SetParent(bgGo.transform, false);
        Image boardImg = boardGo.AddComponent<Image>();
        if (boardSprite != null)
        {
            boardImg.sprite = boardSprite;
            boardImg.type = Image.Type.Sliced;
            boardImg.color = Color.white;
        }
        else
        {
            boardImg.color = new Color(0.24f, 0.14f, 0.08f);
        }
        RectTransform boardRect = boardGo.GetComponent<RectTransform>();
        boardRect.sizeDelta = new Vector2(660, 400);
        boardRect.anchoredPosition = Vector2.zero;

        // 4. Carved Wooden Title Banner
        GameObject bannerGo = new GameObject("TitleBanner");
        bannerGo.transform.SetParent(boardGo.transform, false);
        Image bannerImg = bannerGo.AddComponent<Image>();
        if (bannerSprite != null)
        {
            bannerImg.sprite = bannerSprite;
            bannerImg.type = Image.Type.Sliced;
        }
        else
        {
            bannerImg.color = new Color(0.42f, 0.22f, 0.12f);
        }
        RectTransform bannerRect = bannerGo.GetComponent<RectTransform>();
        bannerRect.sizeDelta = new Vector2(360, 74);
        bannerRect.anchoredPosition = new Vector2(0, 162);

        GameObject bannerTextGo = new GameObject("BannerText");
        bannerTextGo.transform.SetParent(bannerGo.transform, false);
        TextMeshProUGUI bannerText = bannerTextGo.AddComponent<TextMeshProUGUI>();
        if (fontBold != null) bannerText.font = fontBold;
        bannerText.text = RoomFull ? "ROOM FULL" : "DISCONNECTED";
        bannerText.fontSize = 28;
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.color = new Color(0.98f, 0.94f, 0.88f);
        RectTransform bannerTextRect = bannerTextGo.GetComponent<RectTransform>();
        bannerTextRect.anchorMin = Vector2.zero;
        bannerTextRect.anchorMax = Vector2.one;
        bannerTextRect.offsetMin = Vector2.zero;
        bannerTextRect.offsetMax = new Vector2(0, 3);

        // 5. Culinary Wooden Divider
        if (divSprite != null)
        {
            GameObject divGo = new GameObject("Divider");
            divGo.transform.SetParent(boardGo.transform, false);
            Image divImg = divGo.AddComponent<Image>();
            divImg.sprite = divSprite;
            divImg.type = Image.Type.Sliced;
            divImg.color = new Color(1f, 1f, 1f, 0.85f);
            RectTransform divRect = divGo.GetComponent<RectTransform>();
            divRect.sizeDelta = new Vector2(480, 14);
            divRect.anchoredPosition = new Vector2(0, 110);
        }

        // 6. Primary Disconnect Notice
        GameObject titleGo = new GameObject("NoticeTitle");
        titleGo.transform.SetParent(boardGo.transform, false);
        TextMeshProUGUI titleText = titleGo.AddComponent<TextMeshProUGUI>();
        if (fontBold != null) titleText.font = fontBold;
        titleText.text = RoomFull ? "This kitchen is full." : "The Host has left the game.";
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.25f, 0.13f, 0.07f); // Deep rich mahogany
        RectTransform titleRect = titleGo.GetComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(580, 45);
        titleRect.anchoredPosition = new Vector2(0, 44);

        // 7. Secondary Description
        GameObject descGo = new GameObject("NoticeDesc");
        descGo.transform.SetParent(boardGo.transform, false);
        TextMeshProUGUI descText = descGo.AddComponent<TextMeshProUGUI>();
        if (fontMed != null) descText.font = fontMed;
        descText.text = RoomFull ? "Only three players can join. Try again when a spot opens." : "You have been disconnected from the session.";
        descText.fontSize = 21;
        descText.alignment = TextAlignmentOptions.Center;
        descText.color = new Color(0.48f, 0.30f, 0.18f); // Warm bistre
        RectTransform descRect = descGo.GetComponent<RectTransform>();
        descRect.sizeDelta = new Vector2(580, 38);
        descRect.anchoredPosition = new Vector2(0, -6);

        // 8. Secondary Subtle Divider
        if (divSprite != null)
        {
            GameObject div2Go = new GameObject("Divider2");
            div2Go.transform.SetParent(boardGo.transform, false);
            Image div2Img = div2Go.AddComponent<Image>();
            div2Img.sprite = divSprite;
            div2Img.type = Image.Type.Sliced;
            div2Img.color = new Color(1f, 1f, 1f, 0.50f);
            RectTransform div2Rect = div2Go.GetComponent<RectTransform>();
            div2Rect.sizeDelta = new Vector2(380, 10);
            div2Rect.anchoredPosition = new Vector2(0, -48);
        }

        // 9. Styled OK Button
        GameObject btnGo = new GameObject("OKButton");
        btnGo.transform.SetParent(boardGo.transform, false);
        Image btnImg = btnGo.AddComponent<Image>();
        if (btnNormal != null)
        {
            btnImg.sprite = btnNormal;
            btnImg.type = Image.Type.Sliced;
        }
        else
        {
            btnImg.color = new Color(0.45f, 0.25f, 0.14f);
        }

        Button btn = btnGo.AddComponent<Button>();
        if (btnNormal != null && btnHover != null && btnPressed != null)
        {
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState states = new SpriteState
            {
                highlightedSprite = btnHover,
                pressedSprite = btnPressed,
                selectedSprite = btnHover
            };
            btn.spriteState = states;
        }
        else
        {
            btn.transition = Selectable.Transition.ColorTint;
        }

        btn.onClick.AddListener(() =>
        {
            if (clickClip != null)
            {
                AudioSource.PlayClipAtPoint(clickClip, Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.7f);
            }
            Object.Destroy(canvasGo);
        });

        RectTransform btnRect = btnGo.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(230, 62);
        btnRect.anchoredPosition = new Vector2(0, -112);

        GameObject btnTextGo = new GameObject("BtnText");
        btnTextGo.transform.SetParent(btnGo.transform, false);
        TextMeshProUGUI btnText = btnTextGo.AddComponent<TextMeshProUGUI>();
        if (fontBold != null) btnText.font = fontBold;
        btnText.text = "OK";
        btnText.fontSize = 24;
        btnText.fontStyle = FontStyles.Bold;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = new Color(0.98f, 0.95f, 0.90f);
        RectTransform btnTextRect = btnTextGo.GetComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.offsetMin = Vector2.zero;
        btnTextRect.offsetMax = new Vector2(0, 3);
    }
}
