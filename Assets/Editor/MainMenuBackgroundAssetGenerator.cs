using UnityEngine;
using UnityEditor;
using System.IO;

public static class MainMenuBackgroundAssetGenerator
{
    private const string TargetFolder = "Assets/Sprites/Background";

    public static void GenerateAll()
    {
        if (!Directory.Exists(TargetFolder))
        {
            Directory.CreateDirectory(TargetFolder);
        }

        GenerateVignetteTexture();
        GenerateKitchenPatternTexture();
        GenerateSoftGlowTexture();

        AssetDatabase.Refresh();

        ConfigureTextureImport($"{TargetFolder}/MainMenu_Vignette.png", TextureWrapMode.Clamp);
        ConfigureTextureImport($"{TargetFolder}/MainMenu_KitchenPattern.png", TextureWrapMode.Repeat);
        ConfigureTextureImport($"{TargetFolder}/MainMenu_SoftGlow.png", TextureWrapMode.Clamp);

        AssetDatabase.SaveAssets();
        Debug.Log("[MainMenuBackgroundAssetGenerator] Generated all background textures!");
    }

    private static void GenerateVignetteTexture()
    {
        int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxDist = size * 0.72f;

        // Rich warm culinary color gradient
        Color colorCenter = new Color(0.38f, 0.24f, 0.15f, 1f); // Warm glowing amber-caramel hearth
        Color colorMid    = new Color(0.24f, 0.15f, 0.09f, 1f); // Rich chestnut wood
        Color colorEdge   = new Color(0.12f, 0.08f, 0.05f, 1f); // Deep roasted dark espresso vignette

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Elliptical distance for widescreen feel (aspect ratio ~16:9)
                float dx = (x - center.x) / 1.15f;
                float dy = (y - center.y) * 1.05f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float t = Mathf.Clamp01(dist / maxDist);
                t = Mathf.SmoothStep(0f, 1f, t);

                Color c;
                if (t < 0.5f)
                {
                    c = Color.Lerp(colorCenter, colorMid, t * 2f);
                }
                else
                {
                    c = Color.Lerp(colorMid, colorEdge, (t - 0.5f) * 2f);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/MainMenu_Vignette.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void GenerateSoftGlowTexture()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float t = Mathf.Clamp01(dist / radius);
                // Gaussian-like falloff
                float alpha = Mathf.Exp(-4f * t * t);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/MainMenu_SoftGlow.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void GenerateKitchenPatternTexture()
    {
        int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        // Fill transparent
        Color clear = new Color(0, 0, 0, 0);
        Color[] clearPixels = new Color[size * size];
        for (int i = 0; i < clearPixels.Length; i++) clearPixels[i] = clear;
        tex.SetPixels(clearPixels);

        // Draw seamless grid of cute repeating culinary silhouettes
        // Grid spacing: 128x128 -> 4x4 cells
        int cells = 4;
        int step = size / cells;
        Color iconColor = new Color(1f, 0.95f, 0.85f, 0.9f);

        for (int cy = 0; cy < cells; cy++)
        {
            for (int cx = 0; cx < cells; cx++)
            {
                int posX = cx * step + step / 2;
                int posY = cy * step + step / 2;

                // Alternate icons based on cell coordinates
                int iconType = (cx + cy * 2) % 6;
                DrawCulinaryIcon(tex, size, posX, posY, iconType, iconColor);
            }
        }

        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/MainMenu_KitchenPattern.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void DrawCulinaryIcon(Texture2D tex, int texSize, int cx, int cy, int type, Color col)
    {
        switch (type)
        {
            case 0: // Cooking Pot with Lid & Steam
                DrawCircle(tex, texSize, cx, cy - 6, 18, col);
                DrawRect(tex, texSize, cx - 22, cy + 4, cx + 22, cy + 8, col);
                DrawCircle(tex, texSize, cx, cy + 12, 5, col); // Lid handle
                DrawCircle(tex, texSize, cx - 24, cy - 2, 4, col); // Pot side handle
                DrawCircle(tex, texSize, cx + 24, cy - 2, 4, col); // Pot side handle
                // Steam puffs
                DrawCircle(tex, texSize, cx - 8, cy + 22, 3, col);
                DrawCircle(tex, texSize, cx + 8, cy + 26, 3, col);
                break;

            case 1: // Fork and Spoon Crossed
                DrawLine(tex, texSize, cx - 18, cy - 18, cx + 18, cy + 18, 3, col);
                DrawLine(tex, texSize, cx - 18, cy + 18, cx + 18, cy - 18, 3, col);
                // Spoon head
                DrawCircle(tex, texSize, cx - 20, cy + 20, 8, col);
                // Fork tines
                DrawLine(tex, texSize, cx + 16, cy + 16, cx + 26, cy + 26, 6, col);
                break;

            case 2: // Chef Hat
                DrawCircle(tex, texSize, cx, cy + 10, 16, col);
                DrawCircle(tex, texSize, cx - 14, cy + 4, 12, col);
                DrawCircle(tex, texSize, cx + 14, cy + 4, 12, col);
                DrawRect(tex, texSize, cx - 18, cy - 16, cx + 18, cy - 6, col); // Band
                break;

            case 3: // Garlic Clove / Bulb
                DrawCircle(tex, texSize, cx, cy - 4, 16, col);
                DrawCircle(tex, texSize, cx - 10, cy - 6, 11, col);
                DrawCircle(tex, texSize, cx + 10, cy - 6, 11, col);
                DrawLine(tex, texSize, cx, cy + 8, cx, cy + 22, 3, col); // Stem
                break;

            case 4: // Sliced Carrot / Citrus Wheel
                DrawCircle(tex, texSize, cx, cy, 18, col);
                DrawCircle(tex, texSize, cx, cy, 14, new Color(0, 0, 0, 0)); // Hollow ring
                DrawCircle(tex, texSize, cx, cy, 4, col); // Center core
                DrawLine(tex, texSize, cx - 14, cy, cx + 14, cy, 2, col);
                DrawLine(tex, texSize, cx, cy - 14, cx, cy + 14, 2, col);
                break;

            case 5: // Herb Leaf / Bay Leaf
                DrawCircle(tex, texSize, cx, cy, 14, col);
                DrawLine(tex, texSize, cx - 16, cy - 16, cx + 18, cy + 18, 3, col); // Vein
                DrawCircle(tex, texSize, cx - 8, cy + 8, 8, new Color(0, 0, 0, 0)); // Cutout to form leaf shape
                break;
        }
    }

    private static void DrawCircle(Texture2D tex, int texSize, int cx, int cy, int radius, Color col)
    {
        int r2 = radius * radius;
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y <= r2)
                {
                    int px = (cx + x + texSize * 2) % texSize;
                    int py = (cy + y + texSize * 2) % texSize;
                    if (col.a <= 0f)
                    {
                        tex.SetPixel(px, py, Color.clear);
                    }
                    else
                    {
                        Color existing = tex.GetPixel(px, py);
                        tex.SetPixel(px, py, Color.Lerp(existing, col, col.a));
                    }
                }
            }
        }
    }

    private static void DrawRect(Texture2D tex, int texSize, int x0, int y0, int x1, int y1, Color col)
    {
        int minX = Mathf.Min(x0, x1);
        int maxX = Mathf.Max(x0, x1);
        int minY = Mathf.Min(y0, y1);
        int maxY = Mathf.Max(y0, y1);

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int px = (x + texSize * 2) % texSize;
                int py = (y + texSize * 2) % texSize;
                Color existing = tex.GetPixel(px, py);
                tex.SetPixel(px, py, Color.Lerp(existing, col, col.a));
            }
        }
    }

    private static void DrawLine(Texture2D tex, int texSize, int x0, int y0, int x1, int y1, int thickness, Color col)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2;
        if (steps == 0) return;

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            DrawCircle(tex, texSize, x, y, thickness / 2, col);
        }
    }

    private static void ConfigureTextureImport(string path, TextureWrapMode wrapMode)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.wrapMode = wrapMode;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
