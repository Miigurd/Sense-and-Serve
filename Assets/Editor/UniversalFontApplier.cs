using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.IO;

public static class UniversalFontApplier
{
    private const string BoldSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Bold SDF.asset";
    private const string MediumSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/SenseAndServe-Bistro-Medium SDF.asset";
    private const string BoldTtfPath = "Assets/Fonts/SenseAndServe-Bistro-Bold.ttf";

    [MenuItem("SenseAndServe/Apply Bistro Font Everywhere")]
    public static void ApplyEverywhere()
    {
        var boldSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldSdfPath);
        var medSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MediumSdfPath);
        var boldTtf = AssetDatabase.LoadAssetAtPath<Font>(BoldTtfPath);

        if (boldSdf == null || medSdf == null)
        {
            Debug.LogError("[UniversalFontApplier] Bistro Font Assets not found! Run Build Bistro Font Assets first.");
            return;
        }

        // Set default TMP Settings font
        TMP_Settings.defaultFontAsset = boldSdf;
        EditorUtility.SetDirty(TMP_Settings.instance);

        int totalTmpUpdated = 0;
        int totalLegacyTextUpdated = 0;

        // 1. Process All Scenes
        string[] scenes = {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Lobby.unity",
            "Assets/Scenes/Level1.unity",
            "Assets/Scenes/Level2.unity",
            "Assets/Scenes/Level3.unity"
        };

        foreach (var scPath in scenes)
        {
            var scene = EditorSceneManager.OpenScene(scPath, OpenSceneMode.Single);
            int sceneTmp = 0;
            int sceneLegacy = 0;

            var tmps = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in tmps)
            {
                t.font = boldSdf;
                EditorUtility.SetDirty(t);
                sceneTmp++;
            }

            var legacyTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var lt in legacyTexts)
            {
                if (boldTtf != null)
                {
                    lt.font = boldTtf;
                    EditorUtility.SetDirty(lt);
                    sceneLegacy++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UniversalFontApplier] Scene {scPath}: Updated {sceneTmp} TMP texts and {sceneLegacy} legacy texts.");

            totalTmpUpdated += sceneTmp;
            totalLegacyTextUpdated += sceneLegacy;
        }

        // 2. Process All Prefabs in Assets/Prefabs
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
        int prefabTmp = 0;
        foreach (var guid in prefabGuids)
        {
            string pPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
            if (prefab == null) continue;

            bool dirty = false;
            var tmps = prefab.GetComponentsInChildren<TMP_Text>(true);
            foreach (var t in tmps)
            {
                t.font = boldSdf;
                dirty = true;
                prefabTmp++;
            }

            var legacy = prefab.GetComponentsInChildren<Text>(true);
            foreach (var lt in legacy)
            {
                if (boldTtf != null)
                {
                    lt.font = boldTtf;
                    dirty = true;
                }
            }

            if (dirty)
            {
                EditorUtility.SetDirty(prefab);
            }
        }
        AssetDatabase.SaveAssets();

        Debug.Log($"[UniversalFontApplier] Completed! Total Updated: {totalTmpUpdated} scene TMP, {totalLegacyTextUpdated} legacy texts, {prefabTmp} prefab TMP.");

        // Return to Level1
        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
    }
}
