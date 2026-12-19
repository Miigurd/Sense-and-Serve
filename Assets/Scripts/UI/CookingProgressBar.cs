using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CookingProgressBar : MonoBehaviour
{
    public enum BarRoleFilter { Everyone, MuteOnly, DeafOnly, BlindOnly }
    public enum BarType { Cooking, Patience }

    public static readonly Color GreenColor = new Color(0.13f, 0.77f, 0.36f, 1f); // #22C55E Vibrant Bistro Green
    public static readonly Color AmberColor = new Color(0.96f, 0.62f, 0.04f, 1f); // #F59E0B Warm Amber / Yellow
    public static readonly Color RedColor   = new Color(0.94f, 0.27f, 0.27f, 1f); // #EF4444 Crimson Alert Red

    [Header("UI Elements")]
    public Canvas canvas;
    public Image frameImage;
    public Image trackImage;
    public Image backgroundImage { get => trackImage != null ? trackImage : frameImage; set => trackImage = value; }
    public Image fillImage;
    public GameObject potIngredientBadgeGo;
    public TextMeshProUGUI statusText; // Kept for API compatibility, disabled/hidden

    [Header("Settings")]
    public Vector3 offset = new Vector3(0, 1.2f, 0);
    public BarRoleFilter roleFilter = BarRoleFilter.Everyone;
    public BarType barType = BarType.Cooking;

    private static Sprite s_FrameSprite;
    private static Sprite s_TrackSprite;
    private static Sprite s_FillSprite;
    private static Sprite s_PotBadgeSprite;

    private void Awake()
    {
        EnsureUIHierarchy();
        Hide();
    }

    private static void LoadSpritesIfNull()
    {
        if (s_FrameSprite == null)
            s_FrameSprite = Resources.Load<Sprite>("CustomUI/Bistro_Bar_Frame");
        if (s_TrackSprite == null)
            s_TrackSprite = Resources.Load<Sprite>("CustomUI/Bistro_Bar_Track");
        if (s_FillSprite == null)
            s_FillSprite = Resources.Load<Sprite>("CustomUI/Bistro_Bar_Fill");
        if (s_PotBadgeSprite == null)
            s_PotBadgeSprite = Resources.Load<Sprite>("CustomUI/Bistro_Pot_IngredientBadge");
    }

    public void EnsureUIHierarchy()
    {
        LoadSpritesIfNull();

        if (canvas != null && fillImage != null && frameImage != null) return;

        // 1. Look for existing ProgressCanvas child
        Transform existing = transform.Find("ProgressCanvas");
        if (existing != null)
        {
            canvas = existing.GetComponent<Canvas>();
            if (canvas != null)
            {
                var frameTr = existing.Find("Frame");
                if (frameTr != null) frameImage = frameTr.GetComponent<Image>();

                var trackTr = existing.Find("Track");
                if (trackTr != null) trackImage = trackTr.GetComponent<Image>();

                var fillTr = existing.Find("Fill") ?? (trackTr != null ? trackTr.Find("Fill") : null);
                if (fillTr != null) fillImage = fillTr.GetComponent<Image>();

                var badgeTr = existing.Find("PotIngredientBadge");
                if (badgeTr != null) potIngredientBadgeGo = badgeTr.gameObject;

                var txtTr = existing.Find("StatusText");
                if (txtTr != null)
                {
                    statusText = txtTr.GetComponent<TextMeshProUGUI>();
                    if (statusText != null) statusText.gameObject.SetActive(false);
                }

                // If old flat hierarchy exists, rebuild it with Bistro sprites
                if (frameImage == null && trackImage == null)
                {
                    RebuildHierarchy(existing.gameObject);
                }
            }
        }

        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("ProgressCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = offset;
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.AddComponent<BillboardUI>();

            RebuildHierarchy(canvasGo);
        }

        ApplyRoleLayer();
    }

    private void RebuildHierarchy(GameObject canvasGo)
    {
        // Clear old children if any
        for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);
        }

        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(160f, 28f);
        canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

        // 1. Wooden Frame (Outer)
        GameObject frameGo = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frameGo.transform.SetParent(canvasGo.transform, false);
        frameImage = frameGo.GetComponent<Image>();
        frameImage.sprite = s_FrameSprite;
        frameImage.type = Image.Type.Sliced;
        RectTransform frameRt = frameGo.GetComponent<RectTransform>();
        frameRt.anchorMin = Vector2.zero;
        frameRt.anchorMax = Vector2.one;
        frameRt.offsetMin = Vector2.zero;
        frameRt.offsetMax = Vector2.zero;

        // 2. Dark Trough Track (Middle groove)
        GameObject trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
        trackGo.transform.SetParent(canvasGo.transform, false);
        trackImage = trackGo.GetComponent<Image>();
        trackImage.sprite = s_TrackSprite;
        trackImage.type = Image.Type.Sliced;
        RectTransform trackRt = trackGo.GetComponent<RectTransform>();
        trackRt.anchorMin = Vector2.zero;
        trackRt.anchorMax = Vector2.one;
        trackRt.offsetMin = new Vector2(3f, 3f);
        trackRt.offsetMax = new Vector2(-3f, -3f);

        // 3. Fill Image (Inner capsule bar)
        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(trackGo.transform, false);
        fillImage = fillGo.GetComponent<Image>();
        fillImage.sprite = s_FillSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = 0; // Left origin (fills left->right, drains right->left)
        fillImage.color = GreenColor;
        fillImage.fillAmount = 0f;
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);

        // 4. Pot Ingredient Badge (Dedicated 2-slot plaque for simmering pot)
        GameObject badgeGo = new GameObject("PotIngredientBadge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(canvasGo.transform, false);
        var badgeImg = badgeGo.GetComponent<Image>();
        badgeImg.sprite = s_PotBadgeSprite;
        badgeImg.type = Image.Type.Sliced;
        RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
        badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
        badgeRt.pivot = new Vector2(0.5f, 0.5f);
        badgeRt.anchoredPosition = Vector2.zero;
        badgeRt.sizeDelta = new Vector2(100f, 40f);
        badgeGo.SetActive(false);
        potIngredientBadgeGo = badgeGo;

        // 5. Disabled StatusText for API safety
        GameObject textGo = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(canvasGo.transform, false);
        statusText = textGo.GetComponent<TextMeshProUGUI>();
        textGo.SetActive(false); // Text strictly removed per design requirement
    }

    public void ApplyRoleLayer()
    {
        if (canvas == null) return;

        int targetLayer = 0;
        if (roleFilter == BarRoleFilter.MuteOnly)
        {
            int l = LayerMask.NameToLayer("MuteOnly");
            if (l != -1) targetLayer = l;
        }
        else if (roleFilter == BarRoleFilter.DeafOnly)
        {
            int l = LayerMask.NameToLayer("DeafOnly");
            if (l != -1) targetLayer = l;
        }
        else if (roleFilter == BarRoleFilter.BlindOnly)
        {
            int l = LayerMask.NameToLayer("Vibrations");
            if (l != -1) targetLayer = l;
        }

        if (targetLayer != 0)
        {
            SetLayerRecursively(canvas.gameObject, targetLayer);
        }
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    public bool ShouldBeVisibleToLocalPlayer()
    {
        if (roleFilter == BarRoleFilter.Everyone) return true;
        if (NetworkPlayerController.Local == null) return true;

        PlayerRole role = NetworkPlayerController.Local.Role;
        if (roleFilter == BarRoleFilter.MuteOnly && role != PlayerRole.Mute) return false;
        if (roleFilter == BarRoleFilter.DeafOnly && role != PlayerRole.Deaf) return false;
        if (roleFilter == BarRoleFilter.BlindOnly && role != PlayerRole.Blind) return false;

        return true;
    }

    /// <summary>
    /// Displays or hides the dedicated 2-slot wooden ingredient badge over the simmering pot.
    /// </summary>
    public void ShowPotIngredientBadge(bool show)
    {
        EnsureUIHierarchy();

        if (!ShouldBeVisibleToLocalPlayer())
        {
            Hide();
            return;
        }

        if (potIngredientBadgeGo != null)
        {
            potIngredientBadgeGo.SetActive(show);
        }

        if (frameImage != null) frameImage.gameObject.SetActive(!show);
        if (trackImage != null) trackImage.gameObject.SetActive(!show);

        if (show)
        {
            if (canvas != null && !canvas.gameObject.activeSelf)
                canvas.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Updates the bar progress and color according to user specifications.
    /// </summary>
    public void SetProgress(float normalizedProgress, string text = "")
    {
        EnsureUIHierarchy();

        if (!ShouldBeVisibleToLocalPlayer())
        {
            Hide();
            return;
        }

        // Hide pot badge when showing normal progress
        if (potIngredientBadgeGo != null && potIngredientBadgeGo.activeSelf)
        {
            potIngredientBadgeGo.SetActive(false);
            if (frameImage != null) frameImage.gameObject.SetActive(true);
            if (trackImage != null) trackImage.gameObject.SetActive(true);
        }

        normalizedProgress = Mathf.Clamp01(normalizedProgress);

        if (fillImage != null)
        {
            fillImage.fillAmount = normalizedProgress;

            // Patience: drains from right to left, fading smoothly from green to red
            if (barType == BarType.Patience)
            {
                if (normalizedProgress > 0.5f)
                {
                    float t = (normalizedProgress - 0.5f) * 2f;
                    fillImage.color = Color.Lerp(AmberColor, GreenColor, t);
                }
                else
                {
                    float t = normalizedProgress * 2f;
                    fillImage.color = Color.Lerp(RedColor, AmberColor, t);
                }
            }
        }

        // Text is removed per user request: text parameter is discarded
        if (statusText != null && statusText.gameObject.activeSelf)
        {
            statusText.gameObject.SetActive(false);
        }

        if (canvas != null && !canvas.gameObject.activeSelf)
        {
            canvas.gameObject.SetActive(true);
        }
    }

    public void SetColor(Color color)
    {
        EnsureUIHierarchy();
        if (fillImage != null)
        {
            fillImage.color = color;
        }
    }

    public void Show()
    {
        EnsureUIHierarchy();
        if (ShouldBeVisibleToLocalPlayer() && canvas != null)
        {
            canvas.gameObject.SetActive(true);
        }
    }

    public void Hide()
    {
        if (canvas != null) canvas.gameObject.SetActive(false);
    }
}
