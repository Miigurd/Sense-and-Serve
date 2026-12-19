using UnityEngine;
using UnityEditor;

public class CustomerBubbleFixer {
    [MenuItem("SenseAndServe/Setup Customer Bubble Food Image")]
    public static void Run() {
        string path = "Assets/Prefabs/Characters/Customer.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        
        try {
            Customer customer = root.GetComponent<Customer>();
            if (customer != null && customer.bubbleContainer != null) {
                GameObject bubbleGo = customer.bubbleContainer;
                
                if (bubbleGo.GetComponent<BillboardUI>() == null) {
                    bubbleGo.AddComponent<BillboardUI>();
                }
                
                int vibrationsLayer = LayerMask.NameToLayer("Vibrations");
                if (vibrationsLayer == -1) vibrationsLayer = 0; 
                SetLayerRecursively(bubbleGo, vibrationsLayer);
                
                UnityEngine.UI.Image bgImage = bubbleGo.GetComponent<UnityEngine.UI.Image>();
                if (bgImage == null) {
                    bgImage = bubbleGo.AddComponent<UnityEngine.UI.Image>();
                }
                var speechBubbleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Bubble_Customer_Speech.png");
                if (speechBubbleSprite != null) {
                    bgImage.sprite = speechBubbleSprite;
                    bgImage.type = UnityEngine.UI.Image.Type.Sliced;
                    bgImage.color = Color.white;
                } else {
                    bgImage.color = new Color(0.96f, 0.92f, 0.85f, 0.95f);
                }
                
                RectTransform rect = bubbleGo.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(280, 105);
                rect.localScale = new Vector3(0.0055f, 0.0055f, 0.0055f);
                rect.localPosition = new Vector3(0, 2.2f, 0); 
                
                if (customer.orderBubbleText != null) {
                    var bistroFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
                    if (bistroFont != null) customer.orderBubbleText.font = bistroFont;
                    customer.orderBubbleText.color = new Color(0.22f, 0.12f, 0.05f, 1f);
                    customer.orderBubbleText.fontStyle = TMPro.FontStyles.Bold;
                    customer.orderBubbleText.fontSize = 20f;
                    customer.orderBubbleText.alignment = TMPro.TextAlignmentOptions.Center;
                    
                    RectTransform textRect = customer.orderBubbleText.GetComponent<RectTransform>();
                    textRect.anchorMin = Vector2.zero;
                    textRect.anchorMax = Vector2.one;
                    textRect.offsetMin = new Vector2(18, 24); // Clearance above tail
                    textRect.offsetMax = new Vector2(-18, -10);
                }

                // Add or locate UI Image for designated food sprite inside the chat bubble
                Transform foodImgTrans = bubbleGo.transform.Find("OrderFoodImage");
                GameObject foodImgGo;
                if (foodImgTrans == null)
                {
                    foodImgGo = new GameObject("OrderFoodImage");
                    foodImgGo.transform.SetParent(bubbleGo.transform, false);
                }
                else
                {
                    foodImgGo = foodImgTrans.gameObject;
                }

                UnityEngine.UI.Image foodImg = foodImgGo.GetComponent<UnityEngine.UI.Image>();
                if (foodImg == null) foodImg = foodImgGo.AddComponent<UnityEngine.UI.Image>();
                foodImg.preserveAspect = true;
                foodImg.color = Color.white;
                foodImg.raycastTarget = false;

                RectTransform foodRect = foodImgGo.GetComponent<RectTransform>();
                if (foodRect == null) foodRect = foodImgGo.AddComponent<RectTransform>();
                foodRect.anchorMin = new Vector2(0.5f, 0.5f);
                foodRect.anchorMax = new Vector2(0.5f, 0.5f);
                foodRect.pivot = new Vector2(0.5f, 0.5f);
                foodRect.sizeDelta = new Vector2(100, 75);
                foodRect.anchoredPosition = new Vector2(0, 8); // Centered nicely in speech bubble

                customer.orderFoodImage = foodImg;
                foodImgGo.SetActive(false); // Initially hidden until designated

                // Ensure foodImageSprite is hidden initially
                if (customer.foodImageSprite != null)
                {
                    customer.foodImageSprite.gameObject.SetActive(false);
                }
                
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[CustomerBubbleFixer] Chat bubble and internal food image configured successfully!");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
