using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using SenseAndServe.Editor;

namespace SenseAndServe.Editor
{
    public static class BespokeUIApplier
    {
        [MenuItem("Tools/Sense & Serve/Apply Bespoke UI (Emote, Speech, Crates, Terminal)")]
        public static void ApplyAll()
        {
            // 1. Generate & import all UI textures and copy to Resources
            CustomUIGenerator.GenerateAllUI();
            Debug.Log("[BespokeUIApplier] 1. CustomUIGenerator completed.");

            // 2. Fix Customer speech bubble prefab
            CustomerBubbleFixer.Run();
            Debug.Log("[BespokeUIApplier] 2. CustomerBubbleFixer completed.");

            // 3. Update RestockStation.prefab UI only
            string restockPrefabPath = "Assets/Prefabs/Kitchen/RestockStation.prefab";
            GameObject restockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(restockPrefabPath);
            if (restockPrefab != null)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(restockPrefab) as GameObject;
                UpdateRestockUIOnly(instance);
                PrefabUtility.SaveAsPrefabAsset(instance, restockPrefabPath);
                Object.DestroyImmediate(instance);
                Debug.Log("[BespokeUIApplier] 3. RestockStation.prefab UI updated.");
            }

            // 4. Update in-place UI across Level 1, 2, and 3 without touching transforms or layout
            string[] scenes = { "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity", "Assets/Scenes/Level3.unity" };
            foreach (var scPath in scenes)
            {
                var sc = EditorSceneManager.OpenScene(scPath, OpenSceneMode.Single);

                // Update RestockStation in-place (keeping position & rotation untouched)
                var station = GameObject.Find("RestockStation");
                if (station != null)
                {
                    UpdateRestockUIOnly(station);
                }

                // Update Crate Inventory UI in-place (keeping crate transforms untouched)
                var crates = Object.FindObjectsByType<CrateInventoryUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var crate in crates)
                {
                    crate.EnsureUI();
                }

                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
                Debug.Log($"[BespokeUIApplier] 4. Updated in-place UI in {scPath}");
            }

            // 5. Synchronize all Canvas HUD & Emote Wheel
            MasterLevelUISynchronizer.SynchronizeAll();
            Debug.Log("[BespokeUIApplier] 5. MasterLevelUISynchronizer.SynchronizeAll() completed.");

            // 6. Return to Level1
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
            Debug.Log("[BespokeUIApplier] All custom UI applied successfully!");
        }

        [MenuItem("Tools/Sense & Serve/Capture Previews")]
        public static void CapturePreviews()
        {
            string baseDir = System.IO.Directory.CreateDirectory("Previews").FullName + "/";

            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
            var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            var hudCanvas = GameObject.Find("GameHUDCanvas")?.GetComponent<Canvas>();

            // 1. Capture Emote Wheel
            if (hudCanvas != null && cam != null)
            {
                var emoteWheel = hudCanvas.transform.Find("EmoteWheelUI_RMF/RadialMenu")?.gameObject;
                if (emoteWheel != null)
                {
                    emoteWheel.SetActive(true);

                    var origMode = hudCanvas.renderMode;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = cam;
                    hudCanvas.planeDistance = cam.nearClipPlane + 0.5f;
                    hudCanvas.sortingOrder = 1000;

                    int width = 1920;
                    int height = 1080;
                    RenderTexture rt = new RenderTexture(width, height, 24);
                    cam.targetTexture = rt;
                    Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    System.IO.File.WriteAllBytes(baseDir + "emote_wheel_bespoke_ui.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);

                    cam.targetTexture = null;
                    RenderTexture.active = null;
                    Object.DestroyImmediate(rt);
                    hudCanvas.renderMode = origMode;

                    emoteWheel.SetActive(false);
                }
            }

            // 2. Capture Kitchen Crates & Supply Terminal
            if (cam != null)
            {
                var allBillboards = Object.FindObjectsByType<BillboardUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var b in allBillboards)
                {
                    b.forceShowForPreview = true;
                    b.transform.localScale = b.baseScale;
                    var c = b.GetComponent<Canvas>();
                    if (c != null) c.enabled = true;
                }

                Vector3 origPos = cam.transform.position;
                Quaternion origRot = cam.transform.rotation;

                cam.transform.position = new Vector3(0.5f, 2.8f, -2.2f);
                cam.transform.rotation = Quaternion.Euler(26f, 0f, 0f);

                int width = 1920;
                int height = 1080;
                RenderTexture rt = new RenderTexture(width, height, 24);
                cam.targetTexture = rt;
                Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(baseDir + "crates_and_terminal_bespoke_ui.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);

                cam.transform.position = origPos;
                cam.transform.rotation = origRot;

                foreach (var b in allBillboards)
                {
                    b.forceShowForPreview = false;
                    b.transform.localScale = Vector3.zero;
                    var c = b.GetComponent<Canvas>();
                    if (c != null) c.enabled = false;
                }
            }

            // 3. Capture Customer with Speech Bubble
            GameObject custPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Customer.prefab");
            if (custPrefab != null && cam != null)
            {
                GameObject custInst = Object.Instantiate(custPrefab, new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var cust = custInst.GetComponent<Customer>();
                if (cust != null && cust.bubbleContainer != null && cust.orderBubbleText != null)
                {
                    cust.orderBubbleText.text = "I'd like the <b>Chicken Adobo</b>!";
                    cust.bubbleContainer.SetActive(true);

                    var bb = cust.bubbleContainer.GetComponent<BillboardUI>();
                    if (bb != null) bb.enabled = false;
                    cust.bubbleContainer.transform.rotation = Quaternion.Euler(15f, 0f, 0f);

                    Vector3 origPos = cam.transform.position;
                    Quaternion origRot = cam.transform.rotation;
                    cam.transform.position = new Vector3(0f, 1.4f, -3.2f);
                    cam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

                    int width = 1920;
                    int height = 1080;
                    RenderTexture rt = new RenderTexture(width, height, 24);
                    cam.targetTexture = rt;
                    Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    System.IO.File.WriteAllBytes(baseDir + "customer_bubble_bespoke_ui.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);

                    cam.targetTexture = null;
                    RenderTexture.active = null;
                    Object.DestroyImmediate(rt);

                    cam.transform.position = origPos;
                    cam.transform.rotation = origRot;
                }
                Object.DestroyImmediate(custInst);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
            Debug.Log("[BespokeUIApplier] Previews captured!");
        }

        private static void UpdateRestockUIOnly(GameObject stationGo)
        {
            if (stationGo == null) return;

            // Remove only old text canvases
            for (int i = stationGo.transform.childCount - 1; i >= 0; i--)
            {
                var child = stationGo.transform.GetChild(i);
                if (child.name == "TextCanvas" || child.name == "StationCanvas")
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            var canvasGo = new GameObject("TextCanvas");
            canvasGo.transform.SetParent(stationGo.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            canvasGo.transform.localScale = new Vector3(0.0095f, 0.0095f, 0.0095f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var billboard = canvasGo.AddComponent<BillboardUI>(); // Billboard faces the camera
            billboard.proximityPopup = true;
            billboard.targetRole = PlayerRole.Deaf;
            billboard.proximityRadius = 2.4f;
            billboard.baseScale = new Vector3(0.0095f, 0.0095f, 0.0095f);
            billboard.InitializeBaseScale();
            var cs = canvasGo.AddComponent<CanvasScaler>();
            cs.dynamicPixelsPerUnit = 10;

            var bgGo = new GameObject("PlaqueBackground", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgGo.GetComponent<Image>();
            var plaqueSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Station_Supply_Plaque.png");
            if (plaqueSprite != null)
            {
                bgImg.sprite = plaqueSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = new Color(0.18f, 0.12f, 0.06f, 0.95f);
            }
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.sizeDelta = new Vector2(300f, 135f);

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(bgGo.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            var bistroFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
            if (bistroFont != null) tmp.font = bistroFont;
            tmp.text = "<color=#F8C88A><b>SUPPLY TERMINAL</b></color>\n<size=18><color=#4ADE80><b>₱20</b></color> <color=#FFFFFF>Restock Supplies</color></size>\n<size=14><color=#E6C280>[SPACE] ORDER BOX</color></size>";
            tmp.fontSize = 22;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.offsetMin = new Vector2(16f, 14f);
            tmp.rectTransform.offsetMax = new Vector2(-16f, -14f);

            var restockComp = stationGo.GetComponent<RestockStation>();
            if (restockComp != null)
            {
                restockComp.stationText = tmp;
            }
        }
    }
}
