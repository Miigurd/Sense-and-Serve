using UnityEngine;
using UnityEditor;
using System.IO;

public static class CustomUIElementBuilder
{
    private const string OutDir = "Assets/Resources/CustomUI";

    [MenuItem("Tools/Sense & Serve/Build Custom UI & VFX Sprites")]
    public static void BuildAllSprites()
    {
        if (!Directory.Exists(OutDir))
        {
            Directory.CreateDirectory(OutDir);
        }

        CreateBarFrame();
        CreateBarTrack();
        CreateBarFill();
        CreatePotIngredientBadge();
        CreateSonarPingTexture();
        CreateBellPingIcon();

        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        ConfigureSpriteImports();
        AssetDatabase.SaveAssets();

        Debug.Log("[CustomUIElementBuilder] All Custom UI & VFX Sprites successfully built and configured!");
    }

    private static void CreateBarFrame()
    {
        int w = 256;
        int h = 48;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] colors = new Color[w * h];

        float radius = 16f;
        float halfW = (w - 4f) * 0.5f - radius;
        float halfH = (h - 4f) * 0.5f - radius;
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            // Vertical wood tone gradient
            Color woodDark = new Color(0.28f, 0.14f, 0.07f, 1f); // #472412
            Color woodMid = new Color(0.55f, 0.30f, 0.14f, 1f);  // #8C4D24
            Color woodLight = new Color(0.68f, 0.38f, 0.18f, 1f); // #AD612E
            Color woodCol = v < 0.5f ? Color.Lerp(woodDark, woodMid, v * 2f) : Color.Lerp(woodMid, woodLight, (v - 0.5f) * 2f);

            Color goldRim = new Color(0.92f, 0.76f, 0.44f, 1f);
            Color darkShadow = new Color(0.12f, 0.06f, 0.03f, 1f);

            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(Mathf.Abs(x - center.x) - halfW, Mathf.Abs(y - center.y) - halfH);
                float dist = Vector2.Max(p, Vector2.zero).magnitude - radius;

                if (dist > 1.5f)
                {
                    colors[y * w + x] = Color.clear;
                }
                else if (dist > -1.5f)
                {
                    // Outer antialiased gold rim
                    float alpha = Mathf.Clamp01(1f - (dist + 1.5f) / 3f);
                    colors[y * w + x] = new Color(goldRim.r, goldRim.g, goldRim.b, alpha);
                }
                else if (dist > -3.5f)
                {
                    // Gold rim body
                    colors[y * w + x] = goldRim;
                }
                else if (dist > -5.5f)
                {
                    // Inner shadow line
                    float t = (dist + 3.5f) / -2f;
                    colors[y * w + x] = Color.Lerp(goldRim, darkShadow, t);
                }
                else
                {
                    // Inner wood frame
                    colors[y * w + x] = woodCol;
                }
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, "Bistro_Bar_Frame.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateBarTrack()
    {
        int w = 256;
        int h = 48;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] colors = new Color[w * h];

        float radius = 12f;
        float halfW = (w - 16f) * 0.5f - radius;
        float halfH = (h - 16f) * 0.5f - radius;
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        Color trackTop = new Color(0.08f, 0.05f, 0.04f, 0.95f); // Deep dark groove
        Color trackBottom = new Color(0.16f, 0.11f, 0.08f, 0.95f);
        Color borderShadow = new Color(0.04f, 0.02f, 0.02f, 1f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            Color trackCol = Color.Lerp(trackBottom, trackTop, v);

            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(Mathf.Abs(x - center.x) - halfW, Mathf.Abs(y - center.y) - halfH);
                float dist = Vector2.Max(p, Vector2.zero).magnitude - radius;

                if (dist > 1f)
                {
                    colors[y * w + x] = Color.clear;
                }
                else if (dist > -1.5f)
                {
                    float alpha = Mathf.Clamp01(1f - (dist + 1.5f) / 2.5f);
                    colors[y * w + x] = new Color(borderShadow.r, borderShadow.g, borderShadow.b, alpha);
                }
                else
                {
                    colors[y * w + x] = trackCol;
                }
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, "Bistro_Bar_Track.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateBarFill()
    {
        int w = 256;
        int h = 48;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] colors = new Color[w * h];

        float radius = 10f;
        float halfW = (w - 20f) * 0.5f - radius;
        float halfH = (h - 20f) * 0.5f - radius;
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            // Base white gradient with glossy upper half
            float baseBright = Mathf.Lerp(0.85f, 1.0f, v);
            float gloss = (y > h * 0.5f) ? 0.25f : 0.0f;

            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(Mathf.Abs(x - center.x) - halfW, Mathf.Abs(y - center.y) - halfH);
                float dist = Vector2.Max(p, Vector2.zero).magnitude - radius;

                if (dist > 1f)
                {
                    colors[y * w + x] = Color.clear;
                }
                else
                {
                    float alpha = Mathf.Clamp01(1f - dist);
                    float lum = Mathf.Clamp01(baseBright + gloss);
                    colors[y * w + x] = new Color(lum, lum, lum, alpha);
                }
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, "Bistro_Bar_Fill.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreatePotIngredientBadge()
    {
        // 2-slot wooden plaque showing 1 of 2 ingredients placed
        int w = 160;
        int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] colors = new Color[w * h];

        float radius = 16f;
        float halfW = (w - 6f) * 0.5f - radius;
        float halfH = (h - 6f) * 0.5f - radius;
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        Vector2 slot1Center = new Vector2(w * 0.32f, h * 0.5f);
        Vector2 slot2Center = new Vector2(w * 0.68f, h * 0.5f);
        float slotRadius = 16f;

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            Color woodCol = Color.Lerp(new Color(0.35f, 0.18f, 0.09f), new Color(0.62f, 0.34f, 0.16f), v);
            Color goldCol = new Color(0.92f, 0.76f, 0.44f);

            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(Mathf.Abs(x - center.x) - halfW, Mathf.Abs(y - center.y) - halfH);
                float outerDist = Vector2.Max(p, Vector2.zero).magnitude - radius;

                if (outerDist > 1f)
                {
                    colors[y * w + x] = Color.clear;
                    continue;
                }

                // Check distance to Slot 1 (Filled / Simmering)
                float d1 = Vector2.Distance(new Vector2(x, y), slot1Center);
                // Check distance to Slot 2 (Empty / Waiting)
                float d2 = Vector2.Distance(new Vector2(x, y), slot2Center);

                if (d1 < slotRadius)
                {
                    // Slot 1: Glowing golden simmering orb
                    float normD = d1 / slotRadius;
                    Color glowCenter = new Color(1.0f, 0.88f, 0.45f, 1f);
                    Color glowEdge = new Color(0.88f, 0.55f, 0.12f, 1f);
                    colors[y * w + x] = Color.Lerp(glowCenter, glowEdge, normD);
                }
                else if (d1 < slotRadius + 2.5f)
                {
                    // Slot 1 rim
                    colors[y * w + x] = goldCol;
                }
                else if (d2 < slotRadius)
                {
                    // Slot 2: Dark empty grooved slot
                    float normD = d2 / slotRadius;
                    Color darkInner = new Color(0.12f, 0.07f, 0.04f, 1f);
                    Color darkOuter = new Color(0.22f, 0.14f, 0.09f, 1f);
                    colors[y * w + x] = Color.Lerp(darkInner, darkOuter, normD);
                }
                else if (d2 < slotRadius + 2.5f)
                {
                    // Slot 2 dashed / subtle brass rim
                    colors[y * w + x] = new Color(0.55f, 0.45f, 0.30f, 1f);
                }
                else if (outerDist > -2.5f)
                {
                    // Gold outer rim
                    colors[y * w + x] = goldCol;
                }
                else
                {
                    colors[y * w + x] = woodCol;
                }
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, "Bistro_Pot_IngredientBadge.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateSonarPingTexture()
    {
        // 512x512 Pure Hollow-Center Acoustic Shockwave Ring (No inner disc/circle)
        int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] colors = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxR = size * 0.48f;

        Color goldAcoustic = new Color(1.0f, 0.82f, 0.38f); // Warm brass gold

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), center);
                if (r > maxR)
                {
                    colors[y * size + x] = Color.clear;
                    continue;
                }

                float normR = r / maxR;

                // Pure acoustic shockwave ring centered at 0.72 with smooth Gaussian falloff
                float distFromPeak = Mathf.Abs(normR - 0.72f);
                float ripple = Mathf.Exp(-(distFromPeak * distFromPeak) / (2f * 0.11f * 0.11f));

                // Completely hollow out inner center (zero alpha anywhere below 0.45 radius)
                float hollowMask = Mathf.SmoothStep(0.42f, 0.58f, normR);
                // Clean outer fade
                float outerFade = Mathf.SmoothStep(1.0f, 0.85f, normR);

                float alpha = ripple * hollowMask * outerFade * 0.95f;
                colors[y * size + x] = new Color(goldAcoustic.r, goldAcoustic.g, goldAcoustic.b, Mathf.Clamp01(alpha));
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, "Bistro_Ping_SonarRings.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateBellPingIcon()
    {
        // 256x256 Warm Brass Service Bell / Chime Medallion
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] colors = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.44f;

        Color goldLight = new Color(1.0f, 0.92f, 0.60f);
        Color goldMid = new Color(0.88f, 0.70f, 0.30f);
        Color goldDark = new Color(0.55f, 0.38f, 0.12f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), center);
                if (r > radius)
                {
                    colors[y * size + x] = Color.clear;
                    continue;
                }

                float normR = r / radius;
                float angle = Mathf.Atan2(y - center.y, x - center.x);
                float shine = Mathf.Cos(angle * 2f) * 0.2f;

                Color c = Color.Lerp(goldLight, goldDark, normR + shine);
                // Rim accent
                if (r > radius - 8f)
                {
                    c = Color.Lerp(goldLight, Color.white, (r - (radius - 8f)) / 8f);
                }

                colors[y * size + x] = new Color(c.r, c.g, c.b, 1f);
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, "Bistro_Ping_BellMedallion.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void ConfigureSpriteImports()
    {
        ConfigureSprite("Assets/Resources/CustomUI/Bistro_Bar_Frame.png", new Vector4(24, 16, 24, 16));
        ConfigureSprite("Assets/Resources/CustomUI/Bistro_Bar_Track.png", new Vector4(20, 14, 20, 14));
        ConfigureSprite("Assets/Resources/CustomUI/Bistro_Bar_Fill.png", new Vector4(16, 12, 16, 12));
        ConfigureSprite("Assets/Resources/CustomUI/Bistro_Pot_IngredientBadge.png", new Vector4(20, 20, 20, 20));
        ConfigureSprite("Assets/Resources/CustomUI/Bistro_Ping_SonarRings.png", Vector4.zero);
        ConfigureSprite("Assets/Resources/CustomUI/Bistro_Ping_BellMedallion.png", Vector4.zero);
    }

    private static void ConfigureSprite(string path, Vector4 border)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.spriteBorder = border;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }
}
