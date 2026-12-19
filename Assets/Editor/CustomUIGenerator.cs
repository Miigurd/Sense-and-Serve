using UnityEngine;
using UnityEditor;
using System.IO;

public static class CustomUIGenerator
{
    public const string TargetFolder = "Assets/Sprites/CustomUI";
    public const string ResourcesFolder = "Assets/Resources/CustomUI";

    [MenuItem("SenseAndServe/Generate Bespoke Game UI")]
    public static void GenerateAllUI()
    {
        if (!Directory.Exists(TargetFolder))
        {
            Directory.CreateDirectory(TargetFolder);
        }
        if (!Directory.Exists(ResourcesFolder))
        {
            Directory.CreateDirectory(ResourcesFolder);
        }

        // 1. Buttons (Normal, Hover, Pressed)
        GenerateButton("Button_Big_Normal.png", 256, 96, 18f, ButtonState.Normal);
        GenerateButton("Button_Big_Hover.png", 256, 96, 18f, ButtonState.Hover);
        GenerateButton("Button_Big_Pressed.png", 256, 96, 18f, ButtonState.Pressed);

        GenerateButton("Button_Medium_Normal.png", 192, 80, 16f, ButtonState.Normal);
        GenerateButton("Button_Medium_Hover.png", 192, 80, 16f, ButtonState.Hover);
        GenerateButton("Button_Medium_Pressed.png", 192, 80, 16f, ButtonState.Pressed);

        // 2. Close Button (Circular Wooden Token with Cream/Brass 'X')
        GenerateCloseButton("Button_Close_Normal.png", 80, 80, ButtonState.Normal);
        GenerateCloseButton("Button_Close_Hover.png", 80, 80, ButtonState.Hover);
        GenerateCloseButton("Button_Close_Pressed.png", 80, 80, ButtonState.Pressed);

        // 3. Parchment Recipe Board Panels (Large, Medium, Small)
        GenerateParchmentBoard("Panel_Board_Large.png", 384, 384, 28f, 32f);
        GenerateParchmentBoard("Panel_Board_Medium.png", 288, 288, 24f, 26f);
        GenerateParchmentBoard("Panel_Board_Small.png", 200, 200, 18f, 20f);

        // 4. Header Title Banner Plaque
        GenerateTitleBanner("Banner_Title_Header.png", 360, 96, 20f);

        // 5. HUD Pill / Card Panel (for Timer, Score, and Status Bars)
        GenerateHUDCard("Panel_HUD_Pill.png", 256, 96, 22f);

        // 6. Culinary Wood Divider Line
        GenerateDivider("Divider_Culinary_Wood.png", 320, 24);

        // 7. Customer Parchment Speech Bubble (for Blind Waiter & Emotes)
        GenerateSpeechBubble("Bubble_Customer_Speech.png", 256, 144);

        // 8. Ingredient Inventory Shelf Badge (for Deaf Chef & Kitchen Crates)
        GenerateIngredientBadge("Badge_Ingredient_Wood.png", 256, 112);

        // 9. Supply Terminal Requisition Plaque (for Deaf Chef)
        GenerateSupplyTerminalPlaque("Station_Supply_Plaque.png", 320, 160);

        // 10. Emote Wheel Rotary Platter Backing, Wedges & Center Medallion (for Mute Manager)
        GenerateWheelPlatterBacking("Wheel_Platter_Backing.png", 480, 480);
        GenerateWheelCenterMedallion("Wheel_Center_Medallion.png", 160, 160);
        GenerateWheelWedge("Wheel_Wedge_Wood.png", 400, 400);

        // Copy to Resources for runtime scripts
        foreach (var file in Directory.GetFiles(TargetFolder, "*.png"))
        {
            string dest = Path.Combine(ResourcesFolder, Path.GetFileName(file));
            File.Copy(file, dest, true);
        }

        AssetDatabase.Refresh();

        // Configure 9-Slice Sprite Borders & Importer Settings for both TargetFolder and ResourcesFolder
        string[] folders = { TargetFolder, ResourcesFolder };
        foreach (var folder in folders)
        {
            ConfigureSprite($"{folder}/Button_Big_Normal.png", new Vector4(28, 28, 28, 28));
            ConfigureSprite($"{folder}/Button_Big_Hover.png", new Vector4(28, 28, 28, 28));
            ConfigureSprite($"{folder}/Button_Big_Pressed.png", new Vector4(28, 28, 28, 28));

            ConfigureSprite($"{folder}/Button_Medium_Normal.png", new Vector4(24, 24, 24, 24));
            ConfigureSprite($"{folder}/Button_Medium_Hover.png", new Vector4(24, 24, 24, 24));
            ConfigureSprite($"{folder}/Button_Medium_Pressed.png", new Vector4(24, 24, 24, 24));

            ConfigureSprite($"{folder}/Button_Close_Normal.png", Vector4.zero);
            ConfigureSprite($"{folder}/Button_Close_Hover.png", Vector4.zero);
            ConfigureSprite($"{folder}/Button_Close_Pressed.png", Vector4.zero);

            ConfigureSprite($"{folder}/Panel_Board_Large.png", new Vector4(44, 44, 44, 44));
            ConfigureSprite($"{folder}/Panel_Board_Medium.png", new Vector4(38, 38, 38, 38));
            ConfigureSprite($"{folder}/Panel_Board_Small.png", new Vector4(30, 30, 30, 30));

            ConfigureSprite($"{folder}/Banner_Title_Header.png", new Vector4(36, 26, 36, 26));
            ConfigureSprite($"{folder}/Panel_HUD_Pill.png", new Vector4(28, 28, 28, 28));
            ConfigureSprite($"{folder}/Divider_Culinary_Wood.png", new Vector4(32, 6, 32, 6));

            ConfigureSprite($"{folder}/Bubble_Customer_Speech.png", new Vector4(32, 48, 32, 32));
            ConfigureSprite($"{folder}/Badge_Ingredient_Wood.png", new Vector4(24, 24, 24, 24));
            ConfigureSprite($"{folder}/Station_Supply_Plaque.png", new Vector4(28, 28, 28, 28));
            ConfigureSprite($"{folder}/Wheel_Platter_Backing.png", Vector4.zero);
            ConfigureSprite($"{folder}/Wheel_Center_Medallion.png", Vector4.zero);
            ConfigureSprite($"{folder}/Wheel_Wedge_Wood.png", Vector4.zero);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[CustomUIGenerator] Successfully generated and configured complete bespoke UI suite!");
    }

    public enum ButtonState { Normal, Hover, Pressed }

    // ------------------------------------------------------------------------
    // 1. CARVED BUTCHER BLOCK BUTTON GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateButton(string filename, int width, int height, float cornerRadius, ButtonState state)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        float pressOffsetY = (state == ButtonState.Pressed) ? -3.5f : 0f;

        Color colDropShadow    = new Color(0.10f, 0.05f, 0.02f, 0.55f);
        Color colWoodDarkRim   = (state == ButtonState.Pressed) ? new Color(0.24f, 0.12f, 0.05f, 1f) : new Color(0.28f, 0.14f, 0.06f, 1f);
        Color colWoodTopWarm   = (state == ButtonState.Pressed) ? new Color(0.68f, 0.40f, 0.20f, 1f) : new Color(0.85f, 0.54f, 0.28f, 1f);
        Color colWoodBottomWarm= (state == ButtonState.Pressed) ? new Color(0.48f, 0.26f, 0.12f, 1f) : new Color(0.62f, 0.35f, 0.16f, 1f);
        Color colHighlightEdge = (state == ButtonState.Pressed) ? new Color(0.75f, 0.50f, 0.28f, 1f) : new Color(1.0f, 0.84f, 0.60f, 1f);
        Color colGoldGlow      = new Color(1.0f, 0.78f, 0.35f, 0.75f);

        float shadowPadding = 6f;
        Vector2 buttonBox = new Vector2(half.x - shadowPadding, half.y - shadowPadding - 2f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                Vector2 shadowPt = new Vector2(pt.x, pt.y + 4f);
                float distShadow = SdRoundedBox(shadowPt, buttonBox, cornerRadius);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 5f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                Vector2 btnPt = new Vector2(pt.x, pt.y - pressOffsetY);
                float distBtn = SdRoundedBox(btnPt, buttonBox, cornerRadius);

                if (distBtn <= 1.0f)
                {
                    float alpha = Mathf.Clamp01(-distBtn + 0.5f);
                    float normY = Mathf.Clamp01((btnPt.y + buttonBox.y) / (buttonBox.y * 2f));
                    Color woodColor = Color.Lerp(colWoodBottomWarm, colWoodTopWarm, Mathf.Pow(normY, 0.85f));

                    float grain = Mathf.Sin(btnPt.y * 1.8f) * 0.025f + Mathf.Cos(btnPt.x * 0.25f + btnPt.y * 0.8f) * 0.015f;
                    woodColor.r = Mathf.Clamp01(woodColor.r + grain);
                    woodColor.g = Mathf.Clamp01(woodColor.g + grain * 0.8f);
                    woodColor.b = Mathf.Clamp01(woodColor.b + grain * 0.6f);

                    float distFromEdge = -distBtn;
                    if (distFromEdge < 4.5f)
                    {
                        float rimT = Mathf.Clamp01(distFromEdge / 4.5f);
                        woodColor = Color.Lerp(colWoodDarkRim, woodColor, rimT);
                    }

                    if (btnPt.y > 0f && distFromEdge < 5.5f)
                    {
                        float topT = Mathf.Clamp01(btnPt.y / buttonBox.y);
                        float edgeT = 1f - Mathf.Abs(distFromEdge - 2.5f) / 2.5f;
                        if (edgeT > 0f)
                        {
                            woodColor = Color.Lerp(woodColor, colHighlightEdge, edgeT * topT * 0.85f);
                        }
                    }

                    if (state == ButtonState.Hover && distFromEdge < 5.0f)
                    {
                        float glowT = 1f - (distFromEdge / 5.0f);
                        woodColor = Color.Lerp(woodColor, colGoldGlow, glowT * 0.65f);
                    }

                    float innerGroove = Mathf.Abs(distFromEdge - 6.5f);
                    if (innerGroove < 1.4f)
                    {
                        float grooveAlpha = 1f - (innerGroove / 1.4f);
                        Color grooveCol = (btnPt.y < 0f) ? new Color(1f, 0.82f, 0.55f, 0.45f) : new Color(0.2f, 0.1f, 0.04f, 0.5f);
                        woodColor = Color.Lerp(woodColor, grooveCol, grooveAlpha * 0.45f);
                    }

                    pixel = AlphaBlend(pixel, new Color(woodColor.r, woodColor.g, woodColor.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 2. PARCHMENT & BUTCHER BLOCK RECIPE BOARD GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateParchmentBoard(string filename, int width, int height, float frameWidth, float cornerRadius)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        float shadowPadding = 8f;
        Vector2 outerBox = new Vector2(half.x - shadowPadding, half.y - shadowPadding);
        Vector2 innerBox = new Vector2(outerBox.x - frameWidth, outerBox.y - frameWidth);
        float innerRadius = Mathf.Max(6f, cornerRadius - 8f);

        Color colDropShadow    = new Color(0.08f, 0.04f, 0.02f, 0.55f);
        Color colWoodRim       = new Color(0.26f, 0.13f, 0.05f, 1f);
        Color colWoodOuterWarm = new Color(0.58f, 0.32f, 0.14f, 1f);
        Color colWoodInnerWarm = new Color(0.42f, 0.22f, 0.09f, 1f);
        Color colParchmentA    = new Color(0.98f, 0.95f, 0.89f, 1f);
        Color colParchmentB    = new Color(0.93f, 0.88f, 0.79f, 1f);
        Color colBrassRivet    = new Color(0.88f, 0.72f, 0.38f, 1f);
        Color colBrassRivetShd = new Color(0.38f, 0.26f, 0.08f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                Vector2 shadowPt = new Vector2(pt.x, pt.y + 5f);
                float distShadow = SdRoundedBox(shadowPt, outerBox, cornerRadius);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 8f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                float distOuter = SdRoundedBox(pt, outerBox, cornerRadius);
                float distInner = SdRoundedBox(pt, innerBox, innerRadius);

                if (distOuter <= 1.0f)
                {
                    float outerAlpha = Mathf.Clamp01(-distOuter + 0.5f);
                    Color c;

                    if (distInner <= 0f)
                    {
                        float normY = (pt.y + innerBox.y) / (innerBox.y * 2f);
                        float normX = (pt.x + innerBox.x) / (innerBox.x * 2f);
                        c = Color.Lerp(colParchmentB, colParchmentA, normY);

                        float vignette = Mathf.Clamp01((-distInner) / 16f);
                        c = Color.Lerp(new Color(0.86f, 0.80f, 0.68f), c, Mathf.Pow(vignette, 0.6f));

                        float parchmentGrain = (Mathf.Sin(pt.x * 0.9f) * Mathf.Cos(pt.y * 1.1f)) * 0.015f +
                                               (Mathf.Sin(normX * 120f) * Mathf.Cos(normY * 120f)) * 0.008f;
                        c.r = Mathf.Clamp01(c.r + parchmentGrain);
                        c.g = Mathf.Clamp01(c.g + parchmentGrain);
                        c.b = Mathf.Clamp01(c.b + parchmentGrain);

                        float edgeGroove = -distInner;
                        if (edgeGroove < 2.0f)
                        {
                            c = Color.Lerp(new Color(0.35f, 0.22f, 0.12f, 1f), c, edgeGroove / 2.0f);
                        }
                    }
                    else
                    {
                        float frameNorm = Mathf.Clamp01((pt.y + outerBox.y) / (outerBox.y * 2f));
                        c = Color.Lerp(colWoodInnerWarm, colWoodOuterWarm, frameNorm);

                        float distFromOuterEdge = -distOuter;
                        if (distFromOuterEdge < 3.5f)
                        {
                            c = Color.Lerp(colWoodRim, c, distFromOuterEdge / 3.5f);
                        }

                        if (distInner < 4.0f)
                        {
                            c = Color.Lerp(c, colWoodRim, 1f - (distInner / 4.0f));
                        }

                        float woodRing = Mathf.Sin(pt.magnitude * 0.15f) * 0.02f;
                        c.r = Mathf.Clamp01(c.r + woodRing);
                        c.g = Mathf.Clamp01(c.g + woodRing * 0.8f);
                        c.b = Mathf.Clamp01(c.b + woodRing * 0.5f);
                    }

                    // Brass corner rivets
                    float rivetInset = frameWidth * 0.5f;
                    Vector2 rivetCorner = new Vector2(outerBox.x - rivetInset, outerBox.y - rivetInset);
                    float dRivet1 = Vector2.Distance(new Vector2(Mathf.Abs(pt.x), Mathf.Abs(pt.y)), rivetCorner);
                    if (dRivet1 <= 5.5f)
                    {
                        float rAlpha = Mathf.Clamp01(5.5f - dRivet1);
                        float rShade = (pt.y - (outerBox.y - rivetInset) + 3f) / 6f;
                        Color rCol = Color.Lerp(colBrassRivetShd, colBrassRivet, Mathf.Clamp01(rShade));
                        c = Color.Lerp(c, rCol, rAlpha);
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, outerAlpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 3. TITLE HEADER BANNER PLAQUE GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateTitleBanner(string filename, int width, int height, float cornerRadius)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        float shadowPadding = 6f;
        Vector2 bannerBox = new Vector2(half.x - shadowPadding, half.y - shadowPadding);

        Color colDropShadow    = new Color(0.08f, 0.04f, 0.02f, 0.65f);
        Color colWoodDark      = new Color(0.20f, 0.10f, 0.04f, 1f);
        Color colWoodCenter    = new Color(0.38f, 0.20f, 0.08f, 1f);
        Color colGoldBevelTop  = new Color(0.96f, 0.82f, 0.45f, 1f);
        Color colGoldBevelBot  = new Color(0.62f, 0.45f, 0.18f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                Vector2 shadowPt = new Vector2(pt.x, pt.y + 4f);
                float distShadow = SdRoundedBox(shadowPt, bannerBox, cornerRadius);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 6f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                float distBanner = SdRoundedBox(pt, bannerBox, cornerRadius);
                if (distBanner <= 1.0f)
                {
                    float alpha = Mathf.Clamp01(-distBanner + 0.5f);
                    float normY = (pt.y + bannerBox.y) / (bannerBox.y * 2f);
                    Color c = Color.Lerp(colWoodDark, colWoodCenter, Mathf.Sin(normY * Mathf.PI));

                    float distFromEdge = -distBanner;
                    if (distFromEdge <= 3.2f)
                    {
                        float goldT = (pt.y + bannerBox.y) / (bannerBox.y * 2f);
                        Color goldCol = Color.Lerp(colGoldBevelBot, colGoldBevelTop, goldT);
                        c = goldCol;
                    }
                    else if (distFromEdge <= 4.8f)
                    {
                        c = new Color(0.12f, 0.06f, 0.02f, 1f);
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 4. CIRCULAR CLOSE TOKEN GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateCloseButton(string filename, int width, int height, ButtonState state)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        float half = width * 0.5f;
        float radius = half - 6f;

        Color colDropShadow = new Color(0.10f, 0.05f, 0.02f, 0.55f);
        Color colWoodDark   = (state == ButtonState.Pressed) ? new Color(0.24f, 0.12f, 0.05f) : new Color(0.32f, 0.16f, 0.07f);
        Color colWoodWarm   = (state == ButtonState.Pressed) ? new Color(0.48f, 0.26f, 0.12f) : new Color(0.68f, 0.38f, 0.18f);
        Color colGoldRim    = new Color(0.92f, 0.78f, 0.42f, 1f);
        Color colCrossCream = new Color(0.98f, 0.95f, 0.90f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half, y - half);
                float dist = pt.magnitude;

                float shadowDist = Vector2.Distance(new Vector2(pt.x, pt.y + 3f), Vector2.zero) - radius;
                float shadowAlpha = Mathf.Clamp01(1f - (shadowDist + 1f) / 5f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                if (dist <= radius)
                {
                    float alpha = Mathf.Clamp01(radius - dist);
                    float normY = (pt.y + radius) / (radius * 2f);
                    Color c = Color.Lerp(colWoodDark, colWoodWarm, normY);

                    float distFromEdge = radius - dist;
                    if (distFromEdge <= 3.5f)
                    {
                        c = colGoldRim;
                    }
                    else if (distFromEdge <= 4.8f)
                    {
                        c = new Color(0.18f, 0.09f, 0.04f, 1f);
                    }

                    float crossHalf = 12f;
                    float arm1 = Mathf.Abs(pt.x - pt.y) / 1.4142f;
                    float arm2 = Mathf.Abs(pt.x + pt.y) / 1.4142f;
                    float len1 = Mathf.Abs(pt.x + pt.y) / 1.4142f;
                    float len2 = Mathf.Abs(pt.x - pt.y) / 1.4142f;

                    bool onArm1 = (arm1 <= 2.8f && len1 <= crossHalf);
                    bool onArm2 = (arm2 <= 2.8f && len2 <= crossHalf);

                    if (onArm1 || onArm2)
                    {
                        float crossA = 1f;
                        if (onArm1) crossA = Mathf.Min(crossA, Mathf.Clamp01(2.8f - arm1));
                        if (onArm2) crossA = Mathf.Min(crossA, Mathf.Clamp01(2.8f - arm2));
                        c = Color.Lerp(c, colCrossCream, crossA);
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 5. HUD CARD PANEL GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateHUDCard(string filename, int width, int height, float cornerRadius)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        float shadowPadding = 5f;
        Vector2 outerBox = new Vector2(half.x - shadowPadding, half.y - shadowPadding);
        float frameWidth = 14f;
        Vector2 innerBox = new Vector2(outerBox.x - frameWidth, outerBox.y - frameWidth);
        float innerRadius = Mathf.Max(4f, cornerRadius - 6f);

        Color colDropShadow    = new Color(0.08f, 0.04f, 0.02f, 0.55f);
        Color colWoodRim       = new Color(0.24f, 0.12f, 0.05f, 1f);
        Color colWoodWarm      = new Color(0.52f, 0.28f, 0.12f, 1f);
        Color colParchmentA    = new Color(0.98f, 0.95f, 0.90f, 1f);
        Color colParchmentB    = new Color(0.92f, 0.88f, 0.80f, 1f);
        Color colGoldEdge      = new Color(0.90f, 0.75f, 0.40f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                Vector2 shadowPt = new Vector2(pt.x, pt.y + 4f);
                float distShadow = SdRoundedBox(shadowPt, outerBox, cornerRadius);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 6f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                float distOuter = SdRoundedBox(pt, outerBox, cornerRadius);
                float distInner = SdRoundedBox(pt, innerBox, innerRadius);

                if (distOuter <= 1.0f)
                {
                    float alpha = Mathf.Clamp01(-distOuter + 0.5f);
                    Color c;

                    if (distInner <= 0f)
                    {
                        float normY = (pt.y + innerBox.y) / (innerBox.y * 2f);
                        c = Color.Lerp(colParchmentB, colParchmentA, normY);
                        float edgeGroove = -distInner;
                        if (edgeGroove < 2.0f)
                        {
                            c = Color.Lerp(new Color(0.40f, 0.26f, 0.15f), c, edgeGroove / 2.0f);
                        }
                    }
                    else
                    {
                        c = colWoodWarm;
                        float distFromEdge = -distOuter;
                        if (distFromEdge <= 2.5f) c = colWoodRim;
                        if (distInner <= 2.2f) c = colGoldEdge;
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 6. CULINARY WOOD DIVIDER GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateDivider(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        float halfW = width * 0.5f;
        float halfH = height * 0.5f;

        Color colWood = new Color(0.55f, 0.32f, 0.15f, 1f);
        Color colGold = new Color(0.88f, 0.72f, 0.38f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float px = x - halfW;
                float py = y - halfH;

                float taper = 1f - Mathf.Abs(px) / halfW;
                float lineThick = Mathf.Max(0.5f, 2.5f * taper);

                Color c = Color.clear;
                if (Mathf.Abs(py) <= lineThick)
                {
                    float a = Mathf.Clamp01(lineThick - Mathf.Abs(py));
                    c = Color.Lerp(colWood, colGold, 0.4f);
                    c.a = a * taper;
                }

                float diamondDist = Mathf.Abs(px) + Mathf.Abs(py);
                if (diamondDist <= 6.5f)
                {
                    float da = Mathf.Clamp01(6.5f - diamondDist);
                    c = Color.Lerp(c, colGold, da);
                    c.a = Mathf.Max(c.a, da);
                }

                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 7. CUSTOMER SPEECH BUBBLE GENERATOR (Parchment Paper + Speech Tail)
    // ------------------------------------------------------------------------
    private static void GenerateSpeechBubble(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        Vector2 bubbleBox = new Vector2(half.x - 12f, half.y - 24f);
        Vector2 bubbleCenter = new Vector2(0f, 12f);
        float cornerRadius = 18f;

        Color colDropShadow   = new Color(0.12f, 0.08f, 0.04f, 0.40f);
        Color colParchmentTop = new Color(0.99f, 0.97f, 0.93f, 1f);
        Color colParchmentBot = new Color(0.95f, 0.90f, 0.82f, 1f);
        Color colBorderDark   = new Color(0.24f, 0.13f, 0.06f, 1f);
        Color colInnerGold    = new Color(0.85f, 0.68f, 0.40f, 0.85f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                Vector2 boxPt = pt - bubbleCenter;
                float distBox = SdRoundedBox(boxPt, bubbleBox, cornerRadius);

                float distTail = 999f;
                if (pt.y <= 0f && pt.y >= -62f)
                {
                    float tailT = (pt.y - (-62f)) / 50f;
                    float tailHalfWidth = tailT * 22f;
                    float dx = Mathf.Abs(pt.x) - tailHalfWidth;
                    distTail = dx;
                }

                float distShape = Mathf.Min(distBox, distTail);

                Vector2 shadowPt = new Vector2(pt.x, pt.y + 4f) - bubbleCenter;
                float distShadowBox = SdRoundedBox(shadowPt, bubbleBox, cornerRadius);
                float distShadow = Mathf.Min(distShadowBox, distTail + 3f);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 6f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                if (distShape <= 1.0f)
                {
                    float alpha = Mathf.Clamp01(-distShape + 0.5f);

                    float normY = Mathf.Clamp01((pt.y + half.y) / size.y);
                    Color paperCol = Color.Lerp(colParchmentBot, colParchmentTop, normY);

                    float paperGrain = (Mathf.Sin(pt.x * 2.5f) * Mathf.Cos(pt.y * 3.1f)) * 0.015f;
                    paperCol.r = Mathf.Clamp01(paperCol.r + paperGrain);
                    paperCol.g = Mathf.Clamp01(paperCol.g + paperGrain);
                    paperCol.b = Mathf.Clamp01(paperCol.b + paperGrain);

                    float distFromEdge = -distShape;

                    if (distFromEdge < 3.5f)
                    {
                        float borderT = Mathf.Clamp01(distFromEdge / 3.5f);
                        paperCol = Color.Lerp(colBorderDark, paperCol, borderT);
                    }
                    else if (distFromEdge >= 4.0f && distFromEdge <= 5.8f)
                    {
                        float goldT = 1f - Mathf.Abs(distFromEdge - 4.9f) / 0.9f;
                        paperCol = Color.Lerp(paperCol, colInnerGold, goldT * 0.7f);
                    }

                    pixel = AlphaBlend(pixel, new Color(paperCol.r, paperCol.g, paperCol.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 8. INGREDIENT SHELF BADGE GENERATOR (Wood Frame + Slate Chalkboard)
    // ------------------------------------------------------------------------
    private static void GenerateIngredientBadge(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        Vector2 boxSize = new Vector2(half.x - 6f, half.y - 6f);
        float cornerRadius = 14f;

        Color colDropShadow   = new Color(0.08f, 0.05f, 0.02f, 0.55f);
        Color colWoodBorder   = new Color(0.28f, 0.15f, 0.07f, 1f);
        Color colWoodHighlight= new Color(0.68f, 0.42f, 0.20f, 1f);
        Color colInnerSlate   = new Color(0.12f, 0.09f, 0.06f, 0.95f);
        Color colGoldRim      = new Color(0.85f, 0.68f, 0.38f, 0.9f);
        Color colBrassRivet   = new Color(0.92f, 0.78f, 0.45f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                float distShadow = SdRoundedBox(new Vector2(pt.x, pt.y + 3f), boxSize, cornerRadius);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 5f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                float distBox = SdRoundedBox(pt, boxSize, cornerRadius);
                if (distBox <= 1.0f)
                {
                    float alpha = Mathf.Clamp01(-distBox + 0.5f);
                    float distFromEdge = -distBox;

                    Color c = Color.Lerp(colWoodBorder, colWoodHighlight, (pt.y + half.y) / size.y);

                    if (distFromEdge >= 7.0f)
                    {
                        c = colInnerSlate;
                        float chalkNoise = Mathf.Sin(pt.x * 0.8f + pt.y * 1.5f) * 0.02f;
                        c.r += chalkNoise; c.g += chalkNoise; c.b += chalkNoise;

                        if (Mathf.Abs(pt.y - 6f) < 1.2f)
                        {
                            float grooveT = 1f - Mathf.Abs(pt.y - 6f) / 1.2f;
                            c = Color.Lerp(c, colGoldRim, grooveT * 0.5f);
                        }
                    }
                    else if (distFromEdge >= 5.5f)
                    {
                        float rimT = 1f - Mathf.Abs(distFromEdge - 6.2f) / 0.8f;
                        c = Color.Lerp(c, colGoldRim, rimT);
                    }

                    float rivetX = boxSize.x - 12f;
                    float rivetY = boxSize.y - 12f;
                    if (Mathf.Abs(Mathf.Abs(pt.x) - rivetX) < 4.5f && Mathf.Abs(Mathf.Abs(pt.y) - rivetY) < 4.5f)
                    {
                        float rDist = Vector2.Distance(new Vector2(Mathf.Abs(pt.x), Mathf.Abs(pt.y)), new Vector2(rivetX, rivetY));
                        if (rDist <= 3.8f)
                        {
                            float rAlpha = Mathf.Clamp01(3.8f - rDist);
                            float rShade = 1f - (rDist / 3.8f);
                            c = Color.Lerp(c, colBrassRivet * (0.75f + rShade * 0.4f), rAlpha);
                        }
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 9. SUPPLY TERMINAL REQUISITION PLAQUE GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateSupplyTerminalPlaque(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Vector2 size = new Vector2(width, height);
        Vector2 half = size * 0.5f;

        Vector2 boxSize = new Vector2(half.x - 8f, half.y - 8f);
        float cornerRadius = 16f;

        Color colDropShadow  = new Color(0.08f, 0.05f, 0.02f, 0.60f);
        Color colBrassTop    = new Color(0.88f, 0.72f, 0.38f, 1f);
        Color colBrassBot    = new Color(0.55f, 0.40f, 0.18f, 1f);
        Color colBacking     = new Color(0.14f, 0.09f, 0.05f, 0.96f);
        Color colGoldHeader  = new Color(0.95f, 0.80f, 0.45f, 0.85f);
        Color colBolt        = new Color(0.96f, 0.85f, 0.55f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half.x, y - half.y);

                float distShadow = SdRoundedBox(new Vector2(pt.x, pt.y + 4f), boxSize, cornerRadius);
                float shadowAlpha = Mathf.Clamp01(1f - (distShadow + 1f) / 6f) * colDropShadow.a;
                Color pixel = (shadowAlpha > 0f) ? new Color(colDropShadow.r, colDropShadow.g, colDropShadow.b, shadowAlpha) : Color.clear;

                float distBox = SdRoundedBox(pt, boxSize, cornerRadius);
                if (distBox <= 1.0f)
                {
                    float alpha = Mathf.Clamp01(-distBox + 0.5f);
                    float distFromEdge = -distBox;

                    float normY = (pt.y + half.y) / size.y;
                    Color c = Color.Lerp(colBrassBot, colBrassTop, normY);

                    if (distFromEdge >= 8.5f)
                    {
                        c = colBacking;
                        if (Mathf.Abs(pt.y - 18f) < 1.5f)
                        {
                            float bandT = 1f - Mathf.Abs(pt.y - 18f) / 1.5f;
                            c = Color.Lerp(c, colGoldHeader, bandT * 0.6f);
                        }
                    }
                    else if (distFromEdge >= 6.8f)
                    {
                        c = new Color(0.20f, 0.12f, 0.05f, 1f);
                    }

                    float boltX = boxSize.x - 14f;
                    float boltY = boxSize.y - 14f;
                    if (Mathf.Abs(Mathf.Abs(pt.x) - boltX) < 5f && Mathf.Abs(Mathf.Abs(pt.y) - boltY) < 5f)
                    {
                        float bDist = Vector2.Distance(new Vector2(Mathf.Abs(pt.x), Mathf.Abs(pt.y)), new Vector2(boltX, boltY));
                        if (bDist <= 4.2f)
                        {
                            float bAlpha = Mathf.Clamp01(4.2f - bDist);
                            float bShade = 1f - (bDist / 4.2f);
                            c = Color.Lerp(c, colBolt * (0.7f + bShade * 0.45f), bAlpha);
                        }
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, alpha));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 10. EMOTE WHEEL ROTARY PLATTER BACKING GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateWheelPlatterBacking(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        float half = width * 0.5f;
        Color colShadow      = new Color(0.08f, 0.05f, 0.02f, 0.65f);
        Color colWoodRim     = new Color(0.28f, 0.14f, 0.06f, 1f);
        Color colWoodWarm    = new Color(0.55f, 0.32f, 0.15f, 1f);
        Color colBrassRing   = new Color(0.88f, 0.72f, 0.38f, 1f);
        Color colParchment   = new Color(0.96f, 0.92f, 0.84f, 0.95f);
        Color colSocketDark  = new Color(0.14f, 0.08f, 0.03f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half, y - half);
                float r = pt.magnitude;

                float shadowDist = r - 228f;
                float sAlpha = Mathf.Clamp01(1f - (shadowDist + 1f) / 10f) * colShadow.a;
                Color pixel = (sAlpha > 0f) ? new Color(colShadow.r, colShadow.g, colShadow.b, sAlpha) : Color.clear;

                if (r <= 228f)
                {
                    float a = Mathf.Clamp01(228f - r);
                    Color c;

                    if (r >= 182f)
                    {
                        float rimT = (r - 182f) / 46f;
                        c = Color.Lerp(colWoodWarm, colWoodRim, rimT);

                        if (r >= 223f && r <= 226f)
                        {
                            c = Color.Lerp(c, colBrassRing, 0.85f);
                        }
                        else if (r >= 182f && r <= 185f)
                        {
                            c = Color.Lerp(c, colBrassRing, 0.85f);
                        }

                        float angleDeg = Mathf.Atan2(pt.y, pt.x) * Mathf.Rad2Deg;
                        float modDeg = Mathf.Repeat(angleDeg + 15f, 30f) - 15f;
                        float studDist = Mathf.Sqrt(Mathf.Pow(r - 205f, 2f) + Mathf.Pow(Mathf.Deg2Rad * modDeg * 205f, 2f));
                        if (studDist <= 4.0f)
                        {
                            float studA = Mathf.Clamp01(4.0f - studDist);
                            c = Color.Lerp(c, colBrassRing * 1.15f, studA);
                        }
                    }
                    else if (r >= 72f)
                    {
                        c = colParchment;
                        float lathe = Mathf.Sin(r * 0.45f) * 0.02f;
                        c.r += lathe; c.g += lathe; c.b += lathe;

                        if (r >= 180f)
                        {
                            c = Color.Lerp(c, colWoodRim, (r - 180f) / 2f);
                        }
                    }
                    else
                    {
                        c = colSocketDark;
                        if (r >= 68f)
                        {
                            c = Color.Lerp(colSocketDark, colBrassRing, (r - 68f) / 4f);
                        }
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, a));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 11. EMOTE WHEEL CENTER MEDALLION GENERATOR
    // ------------------------------------------------------------------------
    private static void GenerateWheelCenterMedallion(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        float half = width * 0.5f;
        Color colShadow    = new Color(0.08f, 0.05f, 0.02f, 0.50f);
        Color colBrassTop  = new Color(0.92f, 0.78f, 0.44f, 1f);
        Color colBrassBot  = new Color(0.55f, 0.40f, 0.18f, 1f);
        Color colWoodCenter= new Color(0.24f, 0.13f, 0.06f, 1f);
        Color colEmblem    = new Color(0.85f, 0.68f, 0.38f, 0.45f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half, y - half);
                float r = pt.magnitude;

                float shadowDist = r - 74f;
                float sAlpha = Mathf.Clamp01(1f - (shadowDist + 1f) / 6f) * colShadow.a;
                Color pixel = (sAlpha > 0f) ? new Color(colShadow.r, colShadow.g, colShadow.b, sAlpha) : Color.clear;

                if (r <= 74f)
                {
                    float a = Mathf.Clamp01(74f - r);
                    Color c;

                    if (r >= 54f)
                    {
                        float brassT = (pt.y + half) / (float)height;
                        c = Color.Lerp(colBrassBot, colBrassTop, brassT);

                        if (r <= 56f) c = Color.Lerp(c, new Color(0.2f, 0.1f, 0.05f), (56f - r) / 2f);
                    }
                    else
                    {
                        c = colWoodCenter;
                        float angle = Mathf.Atan2(pt.y, pt.x);
                        float star = Mathf.Cos(angle * 4f);
                        if (r <= 48f && Mathf.Abs(star) > 0.75f && r >= 10f)
                        {
                            c = Color.Lerp(c, colEmblem, (Mathf.Abs(star) - 0.75f) * 1.5f);
                        }
                    }

                    pixel = AlphaBlend(pixel, new Color(c.r, c.g, c.b, a));
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // 12. EMOTE WHEEL WEDGE DISC GENERATOR (For Radial360 Filling)
    // ------------------------------------------------------------------------
    private static void GenerateWheelWedge(string filename, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        float half = width * 0.5f;
        Color colWoodInner = new Color(0.82f, 0.54f, 0.28f, 1f);
        Color colWoodOuter = new Color(0.64f, 0.38f, 0.18f, 1f);
        Color colGoldBevel = new Color(0.96f, 0.82f, 0.50f, 1f);
        Color colDarkEdge  = new Color(0.24f, 0.12f, 0.05f, 1f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pt = new Vector2(x - half, y - half);
                float r = pt.magnitude;

                Color pixel = Color.clear;

                if (r >= 71f && r <= 185f)
                {
                    float aInner = Mathf.Clamp01(r - 71f);
                    float aOuter = Mathf.Clamp01(185f - r);
                    float alpha = Mathf.Min(aInner, aOuter);

                    float normR = (r - 72f) / 112f;
                    Color c = Color.Lerp(colWoodInner, colWoodOuter, normR);

                    if (r >= 178f)
                    {
                        float lipT = (r - 178f) / 6f;
                        c = Color.Lerp(colGoldBevel, colDarkEdge, lipT);
                    }
                    else if (r <= 78f)
                    {
                        float lipT = (78f - r) / 6f;
                        c = Color.Lerp(colGoldBevel, colDarkEdge, lipT);
                    }

                    pixel = new Color(c.r, c.g, c.b, alpha);
                }

                pixels[y * width + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes($"{TargetFolder}/{filename}", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------------
    // HELPER FUNCTIONS (SDF & Blending)
    // ------------------------------------------------------------------------
    private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x) - b.x + r, Mathf.Abs(p.y) - b.y + r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - r;
    }

    private static Color AlphaBlend(Color dst, Color src)
    {
        float outA = src.a + dst.a * (1f - src.a);
        if (outA <= 0.0001f) return Color.clear;
        float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
        float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
        float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
        return new Color(r, g, b, outA);
    }

    private static void ConfigureSprite(string path, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
