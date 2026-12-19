using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDButtonInjector : MonoBehaviour {
    public static void InjectButton(GameObject panel, GameHUD hud) {
        // Check if button already exists
        if (panel.GetComponentInChildren<Button>() != null) return;

        // Create Button
        GameObject btnGo = new GameObject("RestartButton");
        btnGo.transform.SetParent(panel.transform, false);
        
        RectTransform btnRect = btnGo.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0);
        btnRect.anchorMax = new Vector2(0.5f, 0);
        btnRect.pivot = new Vector2(0.5f, 0);
        btnRect.anchoredPosition = new Vector2(0, 30);
        btnRect.sizeDelta = new Vector2(200, 60);

        Image btnImg = btnGo.AddComponent<Image>();
        btnImg.color = new Color(0.3f, 0.3f, 0.3f, 1f); // Dark gray

        Button btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(hud.OnRestartButtonClicked);

        // Create Text
        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        
        RectTransform txtRect = txtGo.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.text = "Continue";
        txt.fontSize = 24;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
    }
}

