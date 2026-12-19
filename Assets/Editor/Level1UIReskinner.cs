using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class Level1UIReskinner : EditorWindow
{
    [MenuItem("Tools/Sense And Serve/Reskin Level1 UI")]
    public static void Reskin()
    {
        var hud = Object.FindAnyObjectByType<GameHUD>(FindObjectsInactive.Include);
        if (hud == null) {
            Debug.LogError("No GameHUD found! Please open Level1 scene.");
            return;
        }

        var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/TextBTN_Medium.png");
        var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/UI board Large  parchment.png");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        if (btnSprite == null || panelSprite == null || font == null) {
            Debug.LogError("Could not load GUI assets. Check paths.");
            return;
        }

        var canvas = hud.gameObject;

        // Ensure EventSystem exists
        var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
        if (es == null) {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        // Reskin GameOverPanel
        var so = new SerializedObject(hud);
        var panelProp = so.FindProperty("gameOverPanel");
        if (panelProp != null && panelProp.objectReferenceValue != null) {
            GameObject panelGo = (GameObject)panelProp.objectReferenceValue;
            var img = panelGo.GetComponent<Image>();
            if (img != null) {
                Undo.RecordObject(img, "Reskin GameOverPanel");
                img.sprite = panelSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                EditorUtility.SetDirty(img);
            }
        }

        // Reskin all Texts in GameHUDCanvas
        var texts = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var txt in texts) {
            Undo.RecordObject(txt, "Reskin Text");
            txt.font = font;
            if (txt.color.r > 0.8f && txt.color.g > 0.8f && txt.color.b > 0.8f) {
                txt.color = new Color(0.15f, 0.1f, 0.05f); // Dark brown
            }
            EditorUtility.SetDirty(txt);
        }

        // Fix EmoteWheel
        var emoteUI = Object.FindAnyObjectByType<EmoteWheelUI>(FindObjectsInactive.Include);
        if (emoteUI == null) {
            // Generate it!
            GameObject emoteGo = new GameObject("EmoteWheelUI");
            emoteGo.transform.SetParent(canvas.transform, false);
            emoteUI = emoteGo.AddComponent<EmoteWheelUI>();
            
            GameObject wheelGo = new GameObject("WheelContainer");
            wheelGo.transform.SetParent(emoteGo.transform, false);
            var wheelImg = wheelGo.AddComponent<Image>();
            wheelImg.sprite = panelSprite;
            wheelImg.type = Image.Type.Sliced;
            var wheelRect = wheelGo.GetComponent<RectTransform>();
            wheelRect.sizeDelta = new Vector2(400, 400);

            GameObject textGo = new GameObject("SelectedEmoteText");
            textGo.transform.SetParent(wheelGo.transform, false);
            var txt = textGo.AddComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.fontSize = 40;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = new Color(0.15f, 0.1f, 0.05f);
            txt.text = "Select Emote...";
            var txtRect = textGo.GetComponent<RectTransform>();
            txtRect.anchoredPosition = Vector2.zero;
            txtRect.sizeDelta = new Vector2(300, 100);

            var emoteSo = new SerializedObject(emoteUI);
            emoteSo.FindProperty("wheelContainer").objectReferenceValue = wheelGo;
            emoteSo.FindProperty("selectedEmoteText").objectReferenceValue = txt;
            emoteSo.ApplyModifiedProperties();
            
            Undo.RegisterCreatedObjectUndo(emoteGo, "Create EmoteWheelUI");
        }

        // Ensure EmoteWheelUI is active so Awake runs!
        Undo.RecordObject(emoteUI.gameObject, "Activate EmoteWheelUI");
        emoteUI.gameObject.SetActive(true); 

        var eSo = new SerializedObject(emoteUI);
        var wContProp = eSo.FindProperty("wheelContainer");
        if (wContProp != null && wContProp.objectReferenceValue != null) {
            GameObject wheelGo = (GameObject)wContProp.objectReferenceValue;
            Undo.RecordObject(wheelGo, "Deactivate wheelContainer");
            wheelGo.SetActive(false); // Hide the actual wheel graphic initially
            
            // Reskin it
            var img = wheelGo.GetComponent<Image>();
            if (img != null) {
                img.sprite = panelSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                EditorUtility.SetDirty(img);
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        Debug.Log("[Level1UIReskinner] SUCCESS! Reskinned Level 1 HUD and fixed Emote Wheel!");
    }
}
