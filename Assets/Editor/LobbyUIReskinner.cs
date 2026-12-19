using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class LobbyUIReskinner : EditorWindow
{
    [MenuItem("Tools/Sense And Serve/Reskin Lobby UI")]
    public static void Reskin()
    {
        var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/TextBTN_Medium.png");
        var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/UI board Large  parchment.png");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        if (btnSprite == null || panelSprite == null || font == null) {
            Debug.LogError("Could not load GUI assets. Check paths.");
            return;
        }

        int btnCount = 0;
        int panelCount = 0;
        int textCount = 0;

        // 1. Grab EVERY Button in the scene
        var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var btn in buttons) {
            if (btn.image != null) {
                Undo.RecordObject(btn.image, "Reskin Button");
                btn.image.sprite = btnSprite;
                btn.image.type = Image.Type.Sliced;
                btn.image.color = Color.white;
                EditorUtility.SetDirty(btn.image);
                btnCount++;
            }
        }

        // 2. Grab EVERY Image in the scene that looks like a Panel
        var images = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var img in images) {
            if (img.GetComponent<Button>() != null) continue; // Ignore buttons
            
            string name = img.gameObject.name.ToLower();
            if (name.Contains("panel") || name.Contains("background") || name.Contains("bg")) {
                Undo.RecordObject(img, "Reskin Panel");
                
                if (name == "background" || name == "bg") {
                    img.sprite = null;
                    img.color = new Color(0.95f, 0.85f, 0.45f); // Solid yellow
                } else {
                    img.sprite = panelSprite;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }
                EditorUtility.SetDirty(img);
                panelCount++;
            }
        }

        // 3. Grab EVERY Text in the scene
        var texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var txt in texts) {
            Undo.RecordObject(txt, "Reskin Text");
            txt.font = font;
            // Darken text if it was white/light gray
            if (txt.color.r > 0.7f && txt.color.g > 0.7f && txt.color.b > 0.7f) {
                txt.color = new Color(0.15f, 0.1f, 0.05f);
            }
            EditorUtility.SetDirty(txt);
            textCount++;
        }

        // Force the scene to save the changes
        if (buttons.Length > 0) {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(buttons[0].gameObject.scene);
        }

        Debug.Log($"[LobbyUIReskinner] SUCCESS! Reskinned {btnCount} Buttons, {panelCount} Panels, and {textCount} Texts!");
    }
}
