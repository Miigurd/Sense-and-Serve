using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class ChefSignalGuideUI : MonoBehaviour
{
    public static ChefSignalGuideUI Instance { get; private set; }

    [Header("Container & Visibility")]
    public GameObject guideContainer;
    public CanvasGroup canvasGroup;
    public Transform itemsContainer;
    public TextMeshProUGUI headerText;

    private void Awake()
    {
        Instance = this;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        // If items are already baked into the scene, keep them! Only build if empty.
        if (itemsContainer == null || itemsContainer.childCount == 0)
        {
            BuildGuide();
        }
    }

    public bool IsVisibleToLocalPlayer()
    {
        if (NetworkPlayerController.Local == null) return true; // Editor preview or unassigned
        return NetworkPlayerController.Local.Role == PlayerRole.Deaf;
    }

    private void Update()
    {
        bool allowed = IsVisibleToLocalPlayer();
        if (canvasGroup != null)
        {
            float targetAlpha = allowed ? 1f : 0f;
            if (Mathf.Abs(canvasGroup.alpha - targetAlpha) > 0.01f)
            {
                canvasGroup.alpha = targetAlpha;
                canvasGroup.blocksRaycasts = allowed;
                canvasGroup.interactable = allowed;
            }
        }
        else if (guideContainer != null && guideContainer.activeSelf != allowed)
        {
            guideContainer.SetActive(allowed);
        }
    }

    public void BuildGuide()
    {
        if (itemsContainer == null) return;

        // Clear previous children cleanly
        for (int i = itemsContainer.childCount - 1; i >= 0; i--)
        {
            var child = itemsContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        string scName = SceneManager.GetActiveScene().name;
        int level = 1;
        if (scName.Contains("Level3")) level = 3;
        else if (scName.Contains("Level2")) level = 2;
        else
        {
            try
            {
                if (GameManager.Instance != null && GameManager.Instance.Object != null && GameManager.Instance.Object.IsValid && GameManager.Instance.currentLevel > 0)
                {
                    level = GameManager.Instance.currentLevel;
                }
            }
            catch { }
        }

        var db = RecipeDatabase.Instance ?? Resources.Load<RecipeDatabase>("RecipeDatabase");
        List<RecipeData> activeRecipes = db != null ? db.GetRecipesForLevel(level) : null;

        if (activeRecipes == null || activeRecipes.Count == 0)
        {
            var allLoaded = Resources.LoadAll<RecipeData>("Recipes");
            if (allLoaded != null && allLoaded.Length > 0)
            {
                activeRecipes = new List<RecipeData>();
                foreach (var r in allLoaded)
                {
                    if (r == null) continue;
                    string n = r.recipeName.ToLower();
                    if (level <= 1)
                    {
                        if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino"))
                            activeRecipes.Add(r);
                    }
                    else if (level == 2)
                    {
                        if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino") ||
                            n.Contains("adobo") || n.Contains("pancit"))
                            activeRecipes.Add(r);
                    }
                    else
                    {
                        activeRecipes.Add(r);
                    }
                }
            }
        }

        if (activeRecipes == null || activeRecipes.Count == 0)
        {
            activeRecipes = new List<RecipeData>();
            var r1 = ScriptableObject.CreateInstance<RecipeData>(); r1.recipeName = "Beef Tapa"; r1.price = 40; activeRecipes.Add(r1);
            var r2 = ScriptableObject.CreateInstance<RecipeData>(); r2.recipeName = "Lumpia"; r2.price = 15; activeRecipes.Add(r2);
            var r3 = ScriptableObject.CreateInstance<RecipeData>(); r3.recipeName = "Tocino"; r3.price = 25; activeRecipes.Add(r3);
            if (level >= 2)
            {
                var r4 = ScriptableObject.CreateInstance<RecipeData>(); r4.recipeName = "Chicken Adobo"; r4.price = 50; activeRecipes.Add(r4);
                var r5 = ScriptableObject.CreateInstance<RecipeData>(); r5.recipeName = "Pancit"; r5.price = 35; activeRecipes.Add(r5);
            }
            if (level >= 3)
            {
                var r6 = ScriptableObject.CreateInstance<RecipeData>(); r6.recipeName = "Pork Sinigang"; r6.price = 60; activeRecipes.Add(r6);
            }
        }

        if (headerText != null && ManagerMonitorUI.BistroBold != null)
        {
            headerText.font = ManagerMonitorUI.BistroBold;
            headerText.text = "<b>CHEF LIGHT SIGNALS</b>";
            headerText.fontSize = 14;
            headerText.fontStyle = FontStyles.Bold;
            headerText.color = new Color(0.12f, 0.09f, 0.06f);
        }

        var pillSprite = Resources.Load<Sprite>("CustomUI/Panel_HUD_Pill");

        foreach (var r in activeRecipes)
        {
            if (r == null) continue;

            Color signalCol = ManagerMonitorUI.RecipeColors.ContainsKey(r.recipeName)
                ? ManagerMonitorUI.RecipeColors[r.recipeName]
                : Color.white;
            string colName = ManagerMonitorUI.ColorNames.ContainsKey(r.recipeName)
                ? ManagerMonitorUI.ColorNames[r.recipeName]
                : "COLOR";

            // Row Container
            GameObject rowGo = new GameObject($"GuideItem_{r.recipeName}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            rowGo.transform.SetParent(itemsContainer, false);

            var le = rowGo.GetComponent<LayoutElement>();
            le.preferredHeight = 30f;
            le.minHeight = 30f;
            le.flexibleWidth = 1f;

            var rowImg = rowGo.GetComponent<Image>();
            rowImg.color = new Color(0.12f, 0.09f, 0.06f, 0.75f);
            if (pillSprite != null)
            {
                rowImg.sprite = pillSprite;
                rowImg.type = Image.Type.Sliced;
            }

            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(234f, 30f);

            // Left: Color Badge Pill
            GameObject badgeGo = new GameObject("ColorBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(rowGo.transform, false);
            var badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.color = signalCol;
            if (pillSprite != null)
            {
                badgeImg.sprite = pillSprite;
                badgeImg.type = Image.Type.Sliced;
            }
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(6f, 0f);
            badgeRt.sizeDelta = new Vector2(60f, 22f);

            GameObject badgeTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            badgeTxtGo.transform.SetParent(badgeGo.transform, false);
            var badgeTmp = badgeTxtGo.GetComponent<TextMeshProUGUI>();
            if (ManagerMonitorUI.BistroBold != null) badgeTmp.font = ManagerMonitorUI.BistroBold;
            badgeTmp.text = colName;
            badgeTmp.fontSize = 11;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = Color.white;
            var badgeTxtRt = badgeTxtGo.GetComponent<RectTransform>();
            badgeTxtRt.anchorMin = Vector2.zero;
            badgeTxtRt.anchorMax = Vector2.one;
            badgeTxtRt.offsetMin = Vector2.zero;
            badgeTxtRt.offsetMax = Vector2.zero;

            // Right: Recipe Name
            GameObject nameGo = new GameObject("DishName", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameGo.transform.SetParent(rowGo.transform, false);
            var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
            if (ManagerMonitorUI.BistroBold != null) nameTmp.font = ManagerMonitorUI.BistroBold;
            nameTmp.text = $"<b>{r.recipeName.ToUpper()}</b>";
            nameTmp.fontSize = 12;
            nameTmp.alignment = TextAlignmentOptions.MidlineLeft;
            nameTmp.color = new Color(0.96f, 0.93f, 0.88f);
            nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
            nameTmp.overflowMode = TextOverflowModes.Truncate;

            var nameRt = nameGo.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0f, 0.5f);
            nameRt.offsetMin = new Vector2(72f, 0f);
            nameRt.offsetMax = new Vector2(-6f, 0f);
        }

        // Dynamically resize container to adapt to the exact number of recipes with generous, uncrowded borders:
        // Top banner: 56px, Bottom clearance: 40px, plus 16px bottom cream breathing room.
        // Formula: 96px + count * 36px.
        int count = activeRecipes != null ? activeRecipes.Count : 0;
        float targetHeight = 96f + count * 36f;
        if (guideContainer != null)
        {
            var rt = guideContainer.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(290f, targetHeight);
            }
        }
        if (itemsContainer != null)
        {
            var itemsRt = itemsContainer.GetComponent<RectTransform>();
            if (itemsRt != null)
            {
                itemsRt.offsetMin = new Vector2(28f, 40f);
                itemsRt.offsetMax = new Vector2(-28f, -56f);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(itemsContainer as RectTransform);
        }

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
        {
            SetLayerRecursively(gameObject, uiLayer);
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
