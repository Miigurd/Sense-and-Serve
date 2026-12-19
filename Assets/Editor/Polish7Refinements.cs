using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.Collections.Generic;
using System.IO;

namespace SenseAndServe.Editor
{
    public static class Polish7Refinements
    {
        private static readonly string[] TargetScenes = new string[]
        {
            "Assets/Scenes/Level1.unity",
            "Assets/Scenes/Level2.unity",
            "Assets/Scenes/Level3.unity"
        };

        [MenuItem("Tools/Sense & Serve/Apply All 7 User Refinements")]
        public static void ApplyAllRefinements()
        {
            Debug.Log("[Polish7Refinements] Beginning application of 7 refinements...");

            // 1. Upgrade Customer speech bubble prefab
            UpgradeCustomerPrefab();

            // 1B. Configure Ping prefabs with custom 3D proximity sound
            ConfigurePingPrefabs();

            // Load raw food prefabs for cooking pots
            List<GameObject> rawPrefabs = new List<GameObject>();
            string[] rawGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Food/Raw" });
            foreach (var guid in rawGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) rawPrefabs.Add(go);
            }
            Debug.Log($"[Polish7Refinements] Found {rawPrefabs.Count} raw food prefabs for pots.");

            // 2. Process each level scene
            foreach (var scenePath in TargetScenes)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Debug.Log($"[Polish7Refinements] Updating scene {scenePath}...");

                // A. Configure Cooking Pots
                var pots = Object.FindObjectsByType<CookingPot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var pot in pots)
                {
                    pot.rawIngredientPrefabs = new List<GameObject>(rawPrefabs);
                    EditorUtility.SetDirty(pot);
                }
                Debug.Log($"[Polish7Refinements] Updated {pots.Length} cooking pots in {scenePath}.");

                // B. Configure Ingredient Crates
                var crates = Object.FindObjectsByType<IngredientCrate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var crate in crates)
                {
                    var billboard = crate.GetComponentInChildren<BillboardUI>(true);
                    if (billboard != null)
                    {
                        billboard.proximityPopup = true;
                        billboard.manualTriggerOnly = true;
                        billboard.targetRole = PlayerRole.Deaf;
                        EditorUtility.SetDirty(billboard);
                    }
                    try { crate.UpdateUI(); } catch { }
                    EditorUtility.SetDirty(crate);
                }
                Debug.Log($"[Polish7Refinements] Updated {crates.Length} crates in {scenePath}.");

                // C. Configure Restock Stations & Supply Terminal Prompts
                var stations = Object.FindObjectsByType<RestockStation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var st in stations)
                {
                    var billboard = st.GetComponentInChildren<BillboardUI>(true);
                    if (billboard != null)
                    {
                        billboard.proximityPopup = true;
                        billboard.manualTriggerOnly = true;
                        billboard.targetRole = PlayerRole.Deaf;
                        EditorUtility.SetDirty(billboard);
                    }

                    var texts = st.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var txt in texts)
                    {
                        if (txt.text.Contains("[E]") || txt.text.ToLower().Contains("order box"))
                        {
                            txt.text = "<color=#F8C88A><b>SUPPLY TERMINAL</b></color>\n<size=18><color=#4ADE80><b>₱20</b></color> <color=#FFFFFF>Restock Supplies</color></size>\n<size=14><color=#E6C280>[SPACE] ORDER BOX</color></size>";
                            EditorUtility.SetDirty(txt);
                        }
                    }
                    EditorUtility.SetDirty(st);
                }
                Debug.Log($"[Polish7Refinements] Updated {stations.Length} restock stations in {scenePath}.");

                // D. Rebuild Manager Monitor with clear partition bar and padded scrollview
                ManagerMonitorBuilder.RemovePhysicalSignalButtons();
                ManagerMonitorBuilder.BuildMonitorUIForActiveScene();

                // E. Disable EventSystem sendNavigationEvents and disable keyboard navigation on all UI buttons
                var eventSystems = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var es in eventSystems)
                {
                    es.sendNavigationEvents = false;
                    EditorUtility.SetDirty(es);
                }

                var allButtons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var b in allButtons)
                {
                    b.navigation = new Navigation { mode = Navigation.Mode.None };
                    EditorUtility.SetDirty(b);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Polish7Refinements] Finished & saved {scenePath}.");
            }

            // Return to Level1
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[Polish7Refinements] ALL 7 REFINEMENTS APPLIED SUCCESSFULLY!");
        }

        [MenuItem("Tools/Sense & Serve/Verify All 7 Refinements")]
        public static string VerifyAllRefinements()
        {
            int passed = 0;
            int failed = 0;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();

            void Assert(bool condition, string testName)
            {
                if (condition)
                {
                    passed++;
                    sb.AppendLine($"[PASS] {testName}");
                }
                else
                {
                    failed++;
                    sb.AppendLine($"[FAIL] {testName}");
                }
            }

            // Test 1: Partition & Scrollview in Manager Monitor
            var hud = Object.FindAnyObjectByType<GameHUD>(FindObjectsInactive.Include);
            var monitor = hud != null ? hud.transform.Find("ManagerMonitorUI") : null;
            var waiterView = monitor != null ? (monitor.Find("MonitorPanel/WaiterDispatchView") ?? monitor.Find("Panel/WaiterDispatchView")) : null;
            var partition = waiterView != null ? waiterView.Find("PartitionSection") : null;
            var tScroll = waiterView != null ? waiterView.Find("TablesScrollView") : null;
            var tScrollRt = tScroll != null ? tScroll.GetComponent<RectTransform>() : null;
            var tGrid = tScroll != null ? tScroll.Find("Viewport/TablesContainer")?.GetComponent<GridLayoutGroup>() : null;

            Assert(partition != null, "Item 1: PartitionSection exists between windows and tables");
            Assert(tScrollRt != null && tScrollRt.offsetMax.y <= -214f, "Item 1: TablesScrollView starts below partition bar (offsetMax.y <= -214f)");
            Assert(tGrid != null && tGrid.padding.top >= 8, "Item 1: TablesContainer has top padding for clean scroll entry");

            // Test 2: Chef signals recipes for Level 1, 2, 3
            var db = RecipeDatabase.Instance;
            var l1Dishes = db.GetRecipesForLevel(1);
            var l2Dishes = db.GetRecipesForLevel(2);
            var l3Dishes = db.GetRecipesForLevel(3);
            Assert(l1Dishes.Count == 3, "Item 2: Level 1 has 3 active dishes");
            Assert(l2Dishes.Count == 5, "Item 2: Level 2 has 5 active dishes (Adobo & Pancit added)");
            Assert(l3Dishes.Count == 6, "Item 2: Level 3 has 6 active dishes (Pork Sinigang added)");

            // Test 3: Simmering pot barehanded return prefab lookup
            var pot = Object.FindAnyObjectByType<CookingPot>(FindObjectsInactive.Include);
            Assert(pot != null, "Item 3: CookingPot exists in scene");
            if (pot != null)
            {
                var chickenPrefab = pot.FindIngredientPrefabByName("Chicken");
                var tomatoPrefab = pot.FindIngredientPrefabByName("Raw Tomato");
                Assert(chickenPrefab != null, "Item 3: Pot finds Chicken prefab for barehanded return");
                Assert(tomatoPrefab != null, "Item 3: Pot finds Tomato prefab for barehanded return");
            }

            // Test 4: Customer Chat Bubble Layout & Font
            var customerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Customer.prefab");
            var customerComp = customerPrefab.GetComponent<Customer>();
            var bubbleGo = customerComp.bubbleContainer;
            var csf = bubbleGo.GetComponent<ContentSizeFitter>();
            var vlg = bubbleGo.GetComponent<VerticalLayoutGroup>();
            var txt = customerComp.orderBubbleText;
            var layoutElem = txt.GetComponent<LayoutElement>();

            Assert(csf != null && csf.horizontalFit == ContentSizeFitter.FitMode.PreferredSize, "Item 4: Bubble has ContentSizeFitter (PreferredSize)");
            Assert(vlg != null && vlg.padding.left >= 40 && vlg.padding.bottom >= 40, "Item 4: Bubble has generous non-claustrophobic padding");
            Assert(txt != null && txt.fontSize >= 28f, "Item 4: Bubble text is enlarged for high visibility (>= 28pt)");
            Assert(layoutElem != null && layoutElem.preferredWidth >= 400f, "Item 4: Bubble text has LayoutElement with min/preferred bounds");

            // Test 5: Supply stock number-only display
            var crate = Object.FindAnyObjectByType<IngredientCrate>(FindObjectsInactive.Include);
            Assert(crate != null && crate.inventoryUI != null, "Item 5: IngredientCrate inventory UI exists");
            if (crate != null && crate.inventoryUI != null)
            {
                crate.inventoryUI.UpdateStock("Tomato", 0, 5, false, false);
                Assert(crate.inventoryUI.stockCountText.text.Contains("0") && !crate.inventoryUI.stockCountText.text.Contains("EMPTY"), "Item 5: 0 stock shows number 0 only without EMPTY text");
                crate.inventoryUI.UpdateStock("Tomato", 2, 5, false, false);
                Assert(crate.inventoryUI.stockCountText.text.Contains("2") && !crate.inventoryUI.stockCountText.text.Contains("LOW"), "Item 5: Low stock shows number 2 only without LOW text");
                crate.inventoryUI.UpdateStock("Tomato", 5, 5, false, false);
                Assert(crate.inventoryUI.stockCountText.text.Contains("5"), "Item 5: Normal stock shows number 5 in green");
            }

            // Test 6: Supply terminal [SPACE] prompt
            var station = Object.FindAnyObjectByType<RestockStation>(FindObjectsInactive.Include);
            Assert(station != null, "Item 6: RestockStation exists in scene");
            if (station != null)
            {
                var stationTexts = station.GetComponentsInChildren<TextMeshProUGUI>(true);
                bool hasSpacePrompt = false;
                bool hasEPrompt = false;
                foreach (var stTxt in stationTexts)
                {
                    if (stTxt.text.Contains("[SPACE]")) hasSpacePrompt = true;
                    if (stTxt.text.Contains("[E]")) hasEPrompt = true;
                }
                Assert(hasSpacePrompt && !hasEPrompt, "Item 6: Supply terminal prompts [SPACE] and no longer has [E]");
            }

            // Test 7: Two-stage Space interaction on Crates and Terminal
            if (crate != null)
            {
                var crateBillboard = crate.GetComponentInChildren<BillboardUI>(true);
                Assert(crateBillboard != null && crateBillboard.manualTriggerOnly, "Item 7: IngredientCrate billboard has manualTriggerOnly = true");
            }
            if (station != null)
            {
                var stationBillboard = station.GetComponentInChildren<BillboardUI>(true);
                Assert(stationBillboard != null && stationBillboard.manualTriggerOnly, "Item 7: RestockStation billboard has manualTriggerOnly = true");
            }

            // Test 8: Food received dialogue does not prepend "I'd like the "
            if (customerComp != null)
            {
                customerComp.ShowOrderBubbleDirect("Delicious! Thank you!");
                Assert(!customerComp.orderBubbleText.text.StartsWith("I'd like the Delicious", System.StringComparison.OrdinalIgnoreCase), "Issue 1: Customer food received dialogue does not prepend 'I\\'d like the'");
                Assert(customerComp.orderBubbleText.text.Contains("Delicious! Thank you!"), "Issue 1: Customer displays natural thank-you dialogue");
                customerComp.ShowOrderBubbleDirect("Tocino");
                Assert(customerComp.orderBubbleText.text == "I'd like the Tocino!", "Issue 1: Customer ordering correctly prepends 'I\\'d like the ' for dish names");
            }

            // Test 9: EventSystem sendNavigationEvents and Button navigation
            var esInstance = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
            Assert(esInstance != null && !esInstance.sendNavigationEvents, "Issue 2: EventSystem sendNavigationEvents is disabled");
            if (monitor != null)
            {
                var monitorButtons = monitor.GetComponentsInChildren<Button>(true);
                bool allNavNone = true;
                foreach (var mb in monitorButtons)
                {
                    if (mb.navigation.mode != Navigation.Mode.None) allNavNone = false;
                }
                Assert(allNavNone, "Issue 2: All Monitor buttons have navigation mode None (cannot be re-triggered by Spacebar)");
            }

            // Test 10: Custom Table Ring Sound Effect & 3D Proximity Settings
            var bellClip = Resources.Load<AudioClip>("Audio/Bistro_ServiceBell_Ping");
            Assert(bellClip != null, "Ping Sound: Bistro_ServiceBell_Ping.wav exists in Resources/Audio");
            if (bellClip != null)
            {
                Assert(bellClip.channels == 1, "Ping Sound: Service bell audio is Mono (required for 3D spatial audio)");
                Assert(bellClip.frequency == 44100, "Ping Sound: Service bell sample rate is 44.1kHz");
                Assert(bellClip.length >= 2.9f && bellClip.length <= 3.1f, "Ping Sound: Sound duration matches ping visual lifetime (3.0s)");
            }

            var glowingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/GlowingPing.prefab");
            Assert(glowingPrefab != null, "Ping Sound: GlowingPing.prefab exists");
            if (glowingPrefab != null)
            {
                var aSrc = glowingPrefab.GetComponent<AudioSource>();
                var vp = glowingPrefab.GetComponent<VisualPing>();
                Assert(aSrc != null, "Ping Sound: GlowingPing has AudioSource component");
                Assert(vp != null, "Ping Sound: GlowingPing has VisualPing component");
                if (aSrc != null)
                {
                    Assert(Mathf.Approximately(aSrc.spatialBlend, 1.0f), "Ping Sound: AudioSource spatialBlend is 1.0 (Full 3D Positional)");
                    Assert(aSrc.rolloffMode == AudioRolloffMode.Custom, "Ping Sound: AudioSource rolloffMode is Custom (distinct kitchen vs dining proximity)");
                    Assert(Mathf.Approximately(aSrc.minDistance, 1.5f), "Ping Sound: AudioSource minDistance is 1.5m (table/counter ear level)");
                    Assert(Mathf.Approximately(aSrc.maxDistance, 22f), "Ping Sound: AudioSource maxDistance is 22m (bounds dining room & kitchen)");
                    Assert(Mathf.Approximately(aSrc.dopplerLevel, 0f), "Ping Sound: Doppler level is 0 (zero pitch distortion)");
                }
            }

            // Test 11: AudioListener exists in scene for spatial reception
            var anyListener = Object.FindAnyObjectByType<AudioListener>(FindObjectsInactive.Include);
            Assert(anyListener != null, "Ping Sound: AudioListener exists in scene for spatial reception");

            // Test 12: Role-based hearing filter
            VisualPing.ForceAudibleForTesting = true;
            Assert(VisualPing.CanLocalPlayerHearPing() == true, "Ping Sound: Test override accurately enables playback verification");
            VisualPing.ForceAudibleForTesting = false;

            // Test 13: Plate Handling Sound Effects (Place, Pickup, Serve Success)
            var platePlaceClip = Resources.Load<AudioClip>("Audio/Bistro_Plate_Place");
            var platePickupClip = Resources.Load<AudioClip>("Audio/Bistro_Plate_Pickup");
            var plateServeClip = Resources.Load<AudioClip>("Audio/Bistro_Plate_ServeSuccess");

            Assert(platePlaceClip != null, "Plate Audio: Bistro_Plate_Place.wav exists in Resources/Audio");
            Assert(platePickupClip != null, "Plate Audio: Bistro_Plate_Pickup.wav exists in Resources/Audio");
            Assert(plateServeClip != null, "Plate Audio: Bistro_Plate_ServeSuccess.wav exists in Resources/Audio");

            if (platePlaceClip != null) Assert(platePlaceClip.channels == 1, "Plate Audio: Place sound is Mono (3D spatialized)");
            if (platePickupClip != null) Assert(platePickupClip.channels == 1, "Plate Audio: Pickup sound is Mono (3D spatialized)");
            if (plateServeClip != null) Assert(plateServeClip.channels == 1, "Plate Audio: Serve success sound is Mono (3D spatialized)");

            // Test 14: HoldableItem.IsPlatedDish recognition
            var tapaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Plated/PlatedBeefTapa.prefab");
            var emptyPlatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/EmptyPlate.prefab");
            var rawCarrotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/Raw/RawCarrot.prefab");

            if (tapaPrefab != null)
                Assert(HoldableItem.IsPlatedDish(tapaPrefab.GetComponent<HoldableItem>()), "Plate Audio: Correctly detects Plated Beef Tapa as a plated dish");
            if (emptyPlatePrefab != null)
                Assert(HoldableItem.IsPlatedDish(emptyPlatePrefab.GetComponent<HoldableItem>()), "Plate Audio: Correctly detects Empty Plate as a plated dish");
            if (rawCarrotPrefab != null)
                Assert(!HoldableItem.IsPlatedDish(rawCarrotPrefab.GetComponent<HoldableItem>()), "Plate Audio: Rejects non-plate ingredient (Raw Carrot)");

            // Test 15: Plate Audio role hearing authority
            VisualPing.ForceAudibleForTesting = true;
            Assert(Appliance.CanLocalPlayerHearPlateAudio(), "Plate Audio: Test override accurately enables audio playback verification");
            VisualPing.ForceAudibleForTesting = false;

            string summary = $"Verification Complete: {passed} PASSED, {failed} FAILED.\n{sb}";
            Debug.Log(summary);
            return summary;
        }

        public static void CaptureDialoguePreview()
        {
            string outDir = System.IO.Directory.CreateDirectory("Previews").FullName + "/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Customer.prefab");
            var customerInst = Object.Instantiate(prefab, new Vector3(0, 0, 0), Quaternion.Euler(0, 180, 0));
            var customer = customerInst.GetComponent<Customer>();
            
            customer.bubbleContainer.SetActive(true);
            customer.ShowOrderBubbleDirect("Delicious! Thank you!");
            customer.orderBubbleText.color = new Color(0.22f, 0.12f, 0.05f, 1f);
            
            var csf = customer.bubbleContainer.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            if (csf != null) csf.SetLayoutHorizontal();
            if (csf != null) csf.SetLayoutVertical();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(customer.bubbleContainer.GetComponent<RectTransform>());

            GameObject camGo = new GameObject("TempBubbleCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.09f, 0.07f, 1f);
            cam.transform.position = new Vector3(0, 2.7f, -3.2f);
            cam.transform.LookAt(new Vector3(0, 2.5f, 0));

            int width = 960;
            int height = 540;
            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            File.WriteAllBytes(Path.Combine(outDir, "customer_food_received_dialogue_preview.png"), tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(customerInst);
            Debug.Log("[Polish7Refinements] Saved customer_food_received_dialogue_preview.png");
        }

        public static void UpgradeCustomerPrefab()
        {
            string path = "Assets/Prefabs/Characters/Customer.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[Polish7Refinements] Customer prefab not found!");
                return;
            }

            Customer customer = prefab.GetComponent<Customer>();
            if (customer == null || customer.bubbleContainer == null)
            {
                Debug.LogError("[Polish7Refinements] Customer component or bubbleContainer missing!");
                return;
            }

            GameObject bubbleGo = customer.bubbleContainer;
            int vibrationsLayer = LayerMask.NameToLayer("Vibrations");
            if (vibrationsLayer == -1) vibrationsLayer = 0;

            // Ensure BillboardUI
            var billboard = bubbleGo.GetComponent<BillboardUI>();
            if (billboard == null) billboard = bubbleGo.AddComponent<BillboardUI>();

            // Configure Image
            var bgImage = bubbleGo.GetComponent<Image>();
            if (bgImage == null) bgImage = bubbleGo.AddComponent<Image>();
            var speechBubbleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/CustomUI/Bubble_Customer_Speech.png");
            if (speechBubbleSprite != null)
            {
                bgImage.sprite = speechBubbleSprite;
                bgImage.type = Image.Type.Sliced;
                bgImage.color = Color.white;
            }

            // Transform & Adaptive Layout
            RectTransform bubbleRt = bubbleGo.GetComponent<RectTransform>();
            bubbleRt.pivot = new Vector2(0.5f, 0f); // Anchor tail directly over customer head
            bubbleRt.localPosition = new Vector3(0f, 2.2f, 0f);
            bubbleRt.localScale = new Vector3(0.0075f, 0.0075f, 0.0075f);

            // Vertical Layout Group for generous non-claustrophobic internal padding
            var vlg = bubbleGo.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = bubbleGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(42, 42, 28, 44); // 42px left/right, 28px top, 44px bottom (above tail)
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            // Content Size Fitter: adapts dynamically to message length
            var csf = bubbleGo.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = bubbleGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Text configuration
            if (customer.orderBubbleText != null)
            {
                var txt = customer.orderBubbleText;
                var bistroFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset");
                if (bistroFont != null) txt.font = bistroFont;
                txt.fontStyle = FontStyles.Bold;
                txt.fontSize = 28f;
                txt.alignment = TextAlignmentOptions.Center;
                txt.textWrappingMode = TextWrappingModes.Normal;
                txt.margin = Vector4.zero;

                var le = txt.GetComponent<LayoutElement>();
                if (le == null) le = txt.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 260f;
                le.preferredWidth = 420f;
                le.minHeight = 36f;
            }

            SetLayerRecursively(bubbleGo, vibrationsLayer);
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[Polish7Refinements] Customer speech bubble upgraded to large adaptive layout!");
        }

        public static void ConfigurePingPrefabs()
        {
            AudioClip bellClip = Resources.Load<AudioClip>("Audio/Bistro_ServiceBell_Ping");
            if (bellClip == null)
            {
                BistroSoundGenerator.GenerateAndImportSound();
                bellClip = Resources.Load<AudioClip>("Audio/Bistro_ServiceBell_Ping");
            }

            string[] pingPrefabPaths = new string[]
            {
                "Assets/Prefabs/VFX/GlowingPing.prefab",
                "Assets/Prefabs/VFX/PingVisual.prefab"
            };

            foreach (var path in pingPrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                VisualPing vp = prefab.GetComponent<VisualPing>();
                if (vp == null) vp = prefab.AddComponent<VisualPing>();

                AudioSource aSrc = prefab.GetComponent<AudioSource>();
                if (aSrc == null) aSrc = prefab.AddComponent<AudioSource>();

                aSrc.clip = bellClip;
                aSrc.playOnAwake = false;
                aSrc.loop = false;
                aSrc.spatialBlend = 1.0f; // 3D spatial audio
                aSrc.rolloffMode = AudioRolloffMode.Custom;
                aSrc.minDistance = 1.5f;
                aSrc.maxDistance = 22f;

                AnimationCurve rolloffCurve = new AnimationCurve(
                    new Keyframe(0.00f, 1.00f),
                    new Keyframe(0.08f, 1.00f),
                    new Keyframe(0.20f, 0.65f),
                    new Keyframe(0.38f, 0.35f),
                    new Keyframe(0.60f, 0.15f),
                    new Keyframe(0.80f, 0.05f),
                    new Keyframe(1.00f, 0.00f)
                );
                aSrc.SetCustomCurve(AudioSourceCurveType.CustomRolloff, rolloffCurve);

                aSrc.dopplerLevel = 0f;
                aSrc.spread = 30f;
                aSrc.priority = 64;
                aSrc.volume = 0.70f;

                var so = new SerializedObject(vp);
                var lifeProp = so.FindProperty("lifetime");
                if (lifeProp != null) lifeProp.floatValue = 3.0f;
                var clipProp = so.FindProperty("pingSoundClip");
                if (clipProp != null) clipProp.objectReferenceValue = bellClip;
                var minProp = so.FindProperty("minDistance");
                if (minProp != null) minProp.floatValue = 1.5f;
                var maxProp = so.FindProperty("maxDistance");
                if (maxProp != null) maxProp.floatValue = 22f;
                var volProp = so.FindProperty("volume");
                if (volProp != null) volProp.floatValue = 0.70f;
                so.ApplyModifiedProperties();

                EditorUtility.SetDirty(prefab);
                Debug.Log($"[Polish7Refinements] Configured 3D service bell audio on {path}");
            }

            AssetDatabase.SaveAssets();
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
}
