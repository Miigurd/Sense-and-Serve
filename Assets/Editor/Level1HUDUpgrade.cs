using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class Level1HUDUpgrade : EditorWindow
{
    [MenuItem("Tools/Sense And Serve/Upgrade Level1 HUD")]
    public static void UpgradeHUD()
    {
        var hud = Object.FindAnyObjectByType<GameHUD>(FindObjectsInactive.Include);
        if (hud == null) {
            Debug.LogError("No GameHUD found! Please open Level1 scene.");
            return;
        }

        var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/TextBTN_Medium.png");
        var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/UI board Large  parchment.png");
        var wedgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Radial Menu Framework/Graphics/CircleBig.png");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        var canvas = hud.gameObject;

        // 1. Upgrade Score and Timer
        var so = new SerializedObject(hud);
        var scoreProp = so.FindProperty("scoreText");
        var timerProp = so.FindProperty("timerText");

        if (scoreProp != null && scoreProp.objectReferenceValue != null) {
            var scoreText = (TextMeshProUGUI)scoreProp.objectReferenceValue;
            WrapInBoard(scoreText, panelSprite, "ScoreBoard");
        }
        
        if (timerProp != null && timerProp.objectReferenceValue != null) {
            var timerText = (TextMeshProUGUI)timerProp.objectReferenceValue;
            WrapInBoard(timerText, panelSprite, "TimerBoard");
        }

        // 2. Replace EmoteWheel with RMF Framework
        var oldEmote = Object.FindAnyObjectByType<EmoteWheelUI>(FindObjectsInactive.Include);
        if (oldEmote != null) {
            Undo.DestroyObjectImmediate(oldEmote.gameObject);
        }

        GameObject emoteGo = new GameObject("EmoteWheelUI_RMF");
        emoteGo.transform.SetParent(canvas.transform, false);
        var emoteUI = emoteGo.AddComponent<EmoteWheelUI>();

        // Create RMF Root
        GameObject rmfGo = new GameObject("RadialMenu");
        rmfGo.transform.SetParent(emoteGo.transform, false);
        var rmfRect = rmfGo.AddComponent<RectTransform>();
        rmfRect.sizeDelta = new Vector2(400, 400);
        
        var rmf = rmfGo.AddComponent<RMF_RadialMenu>();
        rmf.useGamepad = false;
        rmf.useLazySelection = true;
        rmf.useSelectionFollower = false;

        // Add a central label
        GameObject labelGo = new GameObject("CenterLabel");
        labelGo.transform.SetParent(rmfGo.transform, false);
        var labelTxt = labelGo.AddComponent<Text>();
        labelTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelTxt.alignment = TextAnchor.MiddleCenter;
        labelTxt.color = Color.black;
        rmf.textLabel = labelTxt;

        // Create 5 Elements
        rmf.elements = new List<RMF_RadialMenuElement>();
        string[] emotes = { "Point", "Hurry Up", "Come Here", "Yes", "No" };
        
        for (int i = 0; i < 5; i++) {
            GameObject elGo = new GameObject("Element_" + i);
            elGo.transform.SetParent(rmfGo.transform, false);
            var elRect = elGo.AddComponent<RectTransform>();
            elRect.sizeDelta = new Vector2(400, 400); // RMF element size // Will be positioned by RMF

            var img = elGo.AddComponent<Image>();
            img.sprite = wedgeSprite; // Use RMF Wedge
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillAmount = 0.195f; // slightly less than 0.2 to leave a tiny gap between wedges
            img.color = new Color(0.8f, 0.6f, 0.4f, 0.9f); // Wooden tint
            
            var btn = elGo.AddComponent<Button>();
            
            var el = elGo.AddComponent<RMF_RadialMenuElement>();
            el.rt = elRect;
            el.button = btn;
            el.label = emotes[i];
            el.graphicOffset = 36f; // Center the 72-degree wedge
            
            

            
            GameObject tGo = new GameObject("Text");
            tGo.transform.SetParent(elGo.transform, false);
            var tTxt = tGo.AddComponent<TextMeshProUGUI>();
            tTxt.font = font;
            tTxt.text = emotes[i];
            tTxt.color = new Color(0.15f, 0.1f, 0.05f);
            tTxt.alignment = TextAlignmentOptions.Center;
            tTxt.fontSize = 20;
            var tRect = tGo.GetComponent<RectTransform>();
            tRect.sizeDelta = new Vector2(100, 50);
            
            float rad = 36f * Mathf.Deg2Rad;
            float radius = 130f;
            tRect.anchoredPosition = new Vector2(Mathf.Sin(rad) * radius, Mathf.Cos(rad) * radius); // center it in the 72-degree wedge
            
            el.textToKeepUpright = tRect;

            rmf.elements.Add(el);
        }

        // Setup EmoteWheelUI wrapper script
        // We will rewrite EmoteWheelUI.cs to hold RMF reference
        
        var eSo = new SerializedObject(emoteUI);
        eSo.FindProperty("wheelContainer").objectReferenceValue = rmfGo;
        eSo.FindProperty("radialMenu").objectReferenceValue = rmf;
        eSo.ApplyModifiedProperties();
        Undo.RegisterCreatedObjectUndo(emoteGo, "Create RMF Emote Wheel");
        
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        Debug.Log("Successfully upgraded HUD to boards and RMF Emote Wheel!");
    }

    static void WrapInBoard(TextMeshProUGUI text, Sprite boardSprite, string name)
    {
        if (text.transform.parent.name == name) return; // already wrapped

        GameObject boardGo = new GameObject(name);
        boardGo.transform.SetParent(text.transform.parent, false);
        
        var img = boardGo.AddComponent<Image>();
        img.sprite = boardSprite;
        img.type = Image.Type.Sliced;
        
        var boardRect = boardGo.GetComponent<RectTransform>();
        var textRect = text.GetComponent<RectTransform>();

        // Copy position and anchors from text to board
        boardRect.anchorMin = textRect.anchorMin;
        boardRect.anchorMax = textRect.anchorMax;
        boardRect.pivot = textRect.pivot;
        boardRect.anchoredPosition = textRect.anchoredPosition;
        
        // Add some padding to the board
        boardRect.sizeDelta = new Vector2(textRect.sizeDelta.x + 80, textRect.sizeDelta.y + 40);

        // Reparent text to board
        Undo.SetTransformParent(text.transform, boardGo.transform, "Wrap text in board");
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        
        // Darken text
        text.color = new Color(0.15f, 0.1f, 0.05f);
    }
}
