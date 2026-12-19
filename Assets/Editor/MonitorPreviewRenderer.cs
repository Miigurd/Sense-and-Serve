using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class MonitorPreviewRenderer
{
    private static readonly string ArtifactDir = System.IO.Directory.CreateDirectory("Previews").FullName + "/";

    [MenuItem("Tools/Sense & Serve/Render Monitor Previews")]
    public static void RenderAll()
    {
        RenderScenePreviews("Assets/Scenes/Level1.unity", "level1");
        RenderScenePreviews("Assets/Scenes/Level2.unity", "level2");
        RenderScenePreviews("Assets/Scenes/Level3.unity", "level3");
        RenderModalPreview("Assets/Scenes/Level1.unity");
        
        // Return to Level 1
        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        Debug.Log("[MonitorPreviewRenderer] Finished rendering all preview captures!");
    }

    private static void RenderModalPreview(string scenePath)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var hudCanvasGo = GameObject.Find("GameHUDCanvas");
        if (hudCanvasGo == null) return;

        var canvas = hudCanvasGo.GetComponent<Canvas>();
        var monitorUi = hudCanvasGo.GetComponentInChildren<ManagerMonitorUI>(true);
        if (monitorUi == null) return;

        var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
        if (cam == null) return;

        monitorUi.gameObject.SetActive(true);
        monitorUi.monitorPanel.gameObject.SetActive(true);
        monitorUi.monitorPanel.anchoredPosition = Vector2.zero;
        monitorUi.isOpen = true;
        monitorUi.PopulateTables();
        monitorUi.PopulateDishes();
        monitorUi.SwitchTab(0);
        monitorUi.OpenOrderDesignationModal(null, 1);
        Canvas.ForceUpdateCanvases();

        CaptureCanvas(canvas, cam, Path.Combine(ArtifactDir, "order_designation_modal_preview.png"));
        monitorUi.CloseOrderDesignationModal();
    }

    private static void RenderScenePreviews(string scenePath, string prefix)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var hudCanvasGo = GameObject.Find("GameHUDCanvas");
        if (hudCanvasGo == null)
        {
            Debug.LogError($"[MonitorPreviewRenderer] GameHUDCanvas not found in {scenePath}");
            return;
        }

        var canvas = hudCanvasGo.GetComponent<Canvas>();
        var monitorUi = hudCanvasGo.GetComponentInChildren<ManagerMonitorUI>(true);
        if (monitorUi == null)
        {
            Debug.LogError($"[MonitorPreviewRenderer] ManagerMonitorUI not found in {scenePath}");
            return;
        }

        var cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            var tempCamGo = new GameObject("TempPreviewCam");
            cam = tempCamGo.AddComponent<Camera>();
        }

        // Open the monitor panel
        monitorUi.gameObject.SetActive(true);
        monitorUi.monitorPanel.gameObject.SetActive(true);
        monitorUi.monitorPanel.anchoredPosition = new Vector2(0f, 0f); // shown position
        monitorUi.isOpen = true;
        monitorUi.UpdateHandleText();

        // Force populate tables and dishes
        monitorUi.PopulateTables();
        monitorUi.PopulateDishes();

        // 1. Capture Waiter View
        monitorUi.SwitchTab(0);
        Canvas.ForceUpdateCanvases();
        CaptureCanvas(canvas, cam, Path.Combine(ArtifactDir, $"{prefix}_waiter_dispatch_preview.png"));

        // 2. Capture Chef View
        monitorUi.SwitchTab(1);
        Canvas.ForceUpdateCanvases();
        CaptureCanvas(canvas, cam, Path.Combine(ArtifactDir, $"{prefix}_chef_signals_preview.png"));

        // Hide monitor panel for chef guide capture
        monitorUi.monitorPanel.anchoredPosition = new Vector2(0f, -850f);
        monitorUi.isOpen = false;

        var guideUi = hudCanvasGo.GetComponentInChildren<ChefSignalGuideUI>(true);
        if (guideUi != null)
        {
            guideUi.gameObject.SetActive(true);
            if (guideUi.guideContainer != null) guideUi.guideContainer.SetActive(true);
            guideUi.BuildGuide();
            Canvas.ForceUpdateCanvases();
            CaptureCanvas(canvas, cam, Path.Combine(ArtifactDir, $"{prefix}_chef_signal_guide_preview.png"));
        }
    }

    private static void CaptureCanvas(Canvas canvas, Camera cam, string filePath)
    {
        var origMode = canvas.renderMode;
        var origCam = canvas.worldCamera;
        var origDist = canvas.planeDistance;
        var origSort = canvas.sortingOrder;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = cam.nearClipPlane + 0.5f;
        canvas.sortingOrder = 9999;

        int width = 1280;
        int height = 720;
        RenderTexture rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();

        File.WriteAllBytes(filePath, tex.EncodeToPNG());
        Debug.Log($"[MonitorPreviewRenderer] Saved: {filePath}");

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);

        canvas.renderMode = origMode;
        canvas.worldCamera = origCam;
        canvas.planeDistance = origDist;
        canvas.sortingOrder = origSort;
    }
}
