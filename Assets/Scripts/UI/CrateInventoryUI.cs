using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CrateInventoryUI : MonoBehaviour
{
    public Canvas canvas;
    public Image badgeBackground;
    public TextMeshProUGUI itemLabel;
    public TextMeshProUGUI stockCountText;

    public Vector3 offset = new Vector3(0, 1.1f, 0);

    private void Awake()
    {
        EnsureUI();
    }

    private void Update()
    {
        if (canvas != null)
        {
            bool shouldShow = ShouldBeVisibleToLocalPlayer();
            if (canvas.gameObject.activeSelf != shouldShow)
            {
                canvas.gameObject.SetActive(shouldShow);
            }
        }
    }

    public bool ShouldBeVisibleToLocalPlayer()
    {
        if (NetworkPlayerController.Local == null) return true; // Editor preview or unassigned
        return NetworkPlayerController.Local.Role == PlayerRole.Deaf;
    }

    public void EnsureUI()
    {
        Sprite badgeSprite = Resources.Load<Sprite>("CustomUI/Badge_Ingredient_Wood");
        if (canvas != null && stockCountText != null)
        {
            RectTransform cRect = canvas.GetComponent<RectTransform>();
            if (cRect != null) cRect.sizeDelta = new Vector2(210, 80);
            if (badgeBackground != null && badgeSprite != null && badgeBackground.sprite != badgeSprite)
            {
                badgeBackground.sprite = badgeSprite;
                badgeBackground.type = Image.Type.Sliced;
                badgeBackground.color = Color.white;
            }
            var boldFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/SenseAndServe-Bistro-Bold SDF");
            if (boldFont != null)
            {
                if (itemLabel != null) itemLabel.font = boldFont;
                if (stockCountText != null) stockCountText.font = boldFont;
            }

            if (itemLabel != null)
            {
                itemLabel.alignment = TextAlignmentOptions.Center;
                itemLabel.fontStyle = FontStyles.Bold;
                itemLabel.fontSize = 15;
                itemLabel.color = new Color(0.98f, 0.88f, 0.65f);
                itemLabel.rectTransform.anchorMin = new Vector2(0, 0.48f);
                itemLabel.rectTransform.anchorMax = Vector2.one;
                itemLabel.rectTransform.offsetMin = new Vector2(10, 0);
                itemLabel.rectTransform.offsetMax = new Vector2(-10, -6);
            }
            if (stockCountText != null)
            {
                stockCountText.alignment = TextAlignmentOptions.Center;
                stockCountText.rectTransform.anchorMin = Vector2.zero;
                stockCountText.rectTransform.anchorMax = new Vector2(1, 0.52f);
                stockCountText.rectTransform.offsetMin = new Vector2(10, 6);
                stockCountText.rectTransform.offsetMax = new Vector2(-10, 0);
            }

            var billboard = canvas.GetComponent<BillboardUI>();
            if (billboard == null) billboard = canvas.gameObject.AddComponent<BillboardUI>();
            billboard.proximityPopup = true;
            billboard.proximityPopup = true;
            billboard.manualTriggerOnly = true;
            billboard.targetRole = PlayerRole.Deaf;
            billboard.proximityRadius = 2.4f;
            billboard.baseScale = new Vector3(0.01f, 0.01f, 0.01f);
            billboard.InitializeBaseScale();

            ApplyDeafLayer();
            return;
        }

        canvas = GetComponentInChildren<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("CrateStockCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = offset;
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var newBillboard = canvasGo.AddComponent<BillboardUI>();
            newBillboard.proximityPopup = true;
            newBillboard.manualTriggerOnly = true;
            newBillboard.targetRole = PlayerRole.Deaf;
            newBillboard.proximityRadius = 2.4f;
            newBillboard.baseScale = new Vector3(0.01f, 0.01f, 0.01f);
            newBillboard.InitializeBaseScale();

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(210, 80);
            canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

            // Badge Background (Bespoke Handcrafted Wood & Slate Tag)
            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(canvasGo.transform, false);
            badgeBackground = bgGo.AddComponent<Image>();
            if (badgeSprite == null) badgeSprite = Resources.Load<Sprite>("CustomUI/Badge_Ingredient_Wood");
            if (badgeSprite != null)
            {
                badgeBackground.sprite = badgeSprite;
                badgeBackground.type = Image.Type.Sliced;
                badgeBackground.color = Color.white;
            }
            else
            {
                badgeBackground.color = new Color(0.15f, 0.10f, 0.07f, 0.95f);
            }
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            // Item Name Label (Warm Carved Gold)
            GameObject labelGo = new GameObject("ItemLabel");
            labelGo.transform.SetParent(bgGo.transform, false);
            itemLabel = labelGo.AddComponent<TextMeshProUGUI>();
            var boldFont2 = Resources.Load<TMP_FontAsset>("Fonts & Materials/SenseAndServe-Bistro-Bold SDF");
            if (boldFont2 != null) itemLabel.font = boldFont2;
            itemLabel.alignment = TextAlignmentOptions.Center;
            itemLabel.fontSize = 15;
            itemLabel.fontStyle = FontStyles.Bold;
            itemLabel.color = new Color(0.98f, 0.88f, 0.65f);
            itemLabel.text = "INGREDIENT";
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0, 0.48f);
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(10, 0);
            labelRect.offsetMax = new Vector2(-10, -6);

            // Stock Count Text (Vivid Culinary Status Indicator)
            GameObject countGo = new GameObject("StockCount");
            countGo.transform.SetParent(bgGo.transform, false);
            stockCountText = countGo.AddComponent<TextMeshProUGUI>();
            if (boldFont2 != null) stockCountText.font = boldFont2;
            stockCountText.alignment = TextAlignmentOptions.Center;
            stockCountText.fontSize = 26;
            stockCountText.fontStyle = FontStyles.Bold;
            stockCountText.color = Color.white;
            stockCountText.text = "0/0";
            RectTransform countRect = countGo.GetComponent<RectTransform>();
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = new Vector2(1, 0.52f);
            countRect.offsetMin = new Vector2(10, 6);
            countRect.offsetMax = new Vector2(-10, 0);
        }

        ApplyDeafLayer();
    }

    public void ApplyDeafLayer()
    {
        if (canvas == null) return;
        int deafLayer = LayerMask.NameToLayer("DeafOnly");
        if (deafLayer != -1)
        {
            SetLayerRecursively(canvas.gameObject, deafLayer);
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

    public void UpdateStock(string itemName, int currentStock, int maxStock, bool isInfinite, bool isShortage = false)
    {
        EnsureUI();

        if (itemLabel != null)
        {
            itemLabel.text = itemName.ToUpper();
        }

        if (badgeBackground != null && badgeBackground.sprite == null)
        {
            Sprite badgeSprite = Resources.Load<Sprite>("CustomUI/Badge_Ingredient_Wood");
            if (badgeSprite != null)
            {
                badgeBackground.sprite = badgeSprite;
                badgeBackground.type = Image.Type.Sliced;
                badgeBackground.color = Color.white;
            }
        }

        if (isInfinite)
        {
            if (stockCountText != null) stockCountText.text = "<color=#60A5FA><b>∞</b></color>";
            return;
        }

        if (isShortage && currentStock <= 0)
        {
            if (stockCountText != null) stockCountText.text = "<color=#EF4444><b>0</b></color>";
            return;
        }

        if (currentStock <= 0)
        {
            if (stockCountText != null) stockCountText.text = "<color=#EF4444><b>0</b></color>";
        }
        else if (currentStock <= 2)
        {
            if (stockCountText != null) stockCountText.text = $"<color=#FBBF24><b>{currentStock}</b></color>";
        }
        else
        {
            if (stockCountText != null) stockCountText.text = $"<color=#4ADE80><b>{currentStock}</b></color>";
        }
    }
}
