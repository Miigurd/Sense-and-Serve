using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using Fusion;

public static class FixLevelClickabilityAndCooking
{
    [MenuItem("SenseAndServe/Fix Level Clickability and Cooking")]
    public static void ExecuteFix()
    {
        Debug.Log(">>> [FixLevelClickabilityAndCooking] Starting fix...");

        // 1. Update Cooked Food Prefabs to have burntPrefab assigned
        GameObject burntAsh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Food/BurntAsh.prefab");
        if (burntAsh != null)
        {
            string[] cookedPaths = new string[]
            {
                "Assets/Prefabs/Food/Cooked/CookedAdobo.prefab",
                "Assets/Prefabs/Food/Cooked/CookedPancit.prefab",
                "Assets/Prefabs/Food/Cooked/CookedSinigang.prefab"
            };

            foreach (var path in cookedPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    var holdable = prefab.GetComponent<HoldableItem>();
                    if (holdable != null && holdable.burntPrefab == null)
                    {
                        holdable.burntPrefab = burntAsh;
                        EditorUtility.SetDirty(prefab);
                        Debug.Log($"Assigned burntPrefab on {prefab.name}");
                    }
                }
            }
        }

        // 2. Ensure CookingPotStation prefab has burntAshPrefab and 8s burn time
        var potPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Kitchen/CookingPotStation.prefab");
        if (potPrefab != null)
        {
            var potComp = potPrefab.GetComponent<CookingPot>();
            if (potComp != null)
            {
                if (burntAsh != null) potComp.burntAshPrefab = burntAsh;
                potComp.timeToCook = 6f;
                potComp.timeToBurn = 8f;
                EditorUtility.SetDirty(potPrefab);
                Debug.Log("Updated CookingPotStation prefab with burntAshPrefab and timeToBurn = 8f");
            }
        }

        AssetDatabase.SaveAssets();

        // 3. Fix EventSystem in Level 2 and Level 3
        string[] scenesToFix = new string[]
        {
            "Assets/Scenes/Level2.unity",
            "Assets/Scenes/Level3.unity"
        };

        foreach (var scenePath in scenesToFix)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var es = Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log($"Added EventSystem + StandaloneInputModule to {scenePath}");
            }
            else
            {
                Debug.Log($"EventSystem already present in {scenePath}");
            }

            // Also check any scene CookingPot instances
            var pots = Object.FindObjectsByType<CookingPot>(FindObjectsSortMode.None);
            foreach (var p in pots)
            {
                if (burntAsh != null && p.burntAshPrefab == null) p.burntAshPrefab = burntAsh;
                p.timeToCook = 6f;
                p.timeToBurn = 8f;
                EditorUtility.SetDirty(p);
                EditorSceneManager.MarkSceneDirty(scene);
            }

            EditorSceneManager.SaveScene(scene);
        }

        // Re-open Level 1
        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        Debug.Log(">>> [FixLevelClickabilityAndCooking] Fix completed successfully!");
    }
}
