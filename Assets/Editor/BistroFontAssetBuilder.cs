using UnityEngine;
using UnityEditor;
using TMPro;
using System.IO;

public static class BistroFontAssetBuilder
{
    private const string BoldTtfPath = "Assets/Fonts/SenseAndServe-Bistro-Bold.ttf";
    private const string MediumTtfPath = "Assets/Fonts/SenseAndServe-Bistro-Medium.ttf";
    private const string OutputDir = "Assets/TextMesh Pro/Resources/Fonts & Materials";
    private const string BoldSdfPath = OutputDir + "/SenseAndServe-Bistro-Bold SDF.asset";
    private const string MediumSdfPath = OutputDir + "/SenseAndServe-Bistro-Medium SDF.asset";

    [MenuItem("SenseAndServe/Build Bistro Font Assets")]
    public static void BuildAllFontAssets()
    {
        Debug.Log("[BistroFontAssetBuilder] Building font assets...");

        // Ensure target directory exists
        if (!Directory.Exists(OutputDir))
        {
            Directory.CreateDirectory(OutputDir);
        }

        BuildFontAsset(BoldTtfPath, BoldSdfPath, "Sense and Serve Bistro Bold");
        BuildFontAsset(MediumTtfPath, MediumSdfPath, "Sense and Serve Bistro Medium");

        AssetDatabase.SaveAssets();
        Debug.Log("[BistroFontAssetBuilder] Font Assets generated successfully!");
    }

    private static TMP_FontAsset BuildFontAsset(string ttfPath, string targetAssetPath, string familyName)
    {
        AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceUpdate);
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null)
        {
            Debug.LogError($"[BistroFontAssetBuilder] Could not load source font at: {ttfPath}");
            return null;
        }

        // Delete existing asset if present to ensure clean rebuild
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetAssetPath);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(targetAssetPath);
        }

        // Create Dynamic SDF font asset with 1024x1024 atlas and multi-atlas support
        var fontAsset = TMP_FontAsset.CreateFontAsset(
            font,
            samplingPointSize: 90,
            atlasPadding: 9,
            renderMode: UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            atlasWidth: 1024,
            atlasHeight: 1024,
            atlasPopulationMode: AtlasPopulationMode.Dynamic,
            enableMultiAtlasSupport: true
        );

        if (fontAsset == null)
        {
            Debug.LogError($"[BistroFontAssetBuilder] TMP_FontAsset.CreateFontAsset failed for: {ttfPath}");
            return null;
        }

        fontAsset.name = Path.GetFileNameWithoutExtension(targetAssetPath);

        // Create asset and save sub-assets (atlas texture & material)
        AssetDatabase.CreateAsset(fontAsset, targetAssetPath);

        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                var tex = fontAsset.atlasTextures[i];
                if (tex != null && !AssetDatabase.Contains(tex))
                {
                    tex.name = $"{fontAsset.name} Atlas {i}";
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }
        }

        if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
        {
            fontAsset.material.name = $"{fontAsset.name} Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        // Set LiberationSans as fallback just in case of any rare obscure unicode glyph
        var fallbackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fallbackFont != null)
        {
            if (fontAsset.fallbackFontAssetTable == null)
                fontAsset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            if (!fontAsset.fallbackFontAssetTable.Contains(fallbackFont))
                fontAsset.fallbackFontAssetTable.Add(fallbackFont);
        }

        EditorUtility.SetDirty(fontAsset);
        Debug.Log($"[BistroFontAssetBuilder] Successfully built and saved: {targetAssetPath}");
        return fontAsset;
    }
}
