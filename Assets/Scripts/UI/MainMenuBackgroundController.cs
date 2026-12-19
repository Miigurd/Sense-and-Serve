using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MainMenuBackgroundController : MonoBehaviour
{
    [Header("Pattern Wallpaper Settings")]
    [SerializeField] private RawImage wallpaperPattern;
    [SerializeField] private Vector2 patternScrollSpeed = new Vector2(0.015f, 0.012f);

    [Header("Parallax Settings")]
    [SerializeField] private RectTransform patternContainer;
    [SerializeField] private RectTransform bgIngredientsContainer;
    [SerializeField] private RectTransform fgIngredientsContainer;
    [SerializeField] private RectTransform emberParticlesContainer;
    [SerializeField] private RectTransform logoTransform;
    [SerializeField] private Image logoBacklight;
    [SerializeField] private float parallaxSmoothness = 6f;

    [Header("Ingredient Sprites")]
    [SerializeField] private Sprite[] ingredientSprites;

    [Header("Floating Items Settings")]
    [SerializeField] private int totalFloatingItems = 16;
    [SerializeField] private Vector2 canvasBounds = new Vector2(1920, 1080);

    private Vector2 currentParallaxOffset = Vector2.zero;
    private Vector2 targetParallaxOffset = Vector2.zero;
    private Vector2 logoBasePos = Vector2.zero;
    private readonly List<FloatingItemData> floatingItems = new List<FloatingItemData>();
    private readonly List<EmberParticleData> emberParticles = new List<EmberParticleData>();

    private class FloatingItemData
    {
        public RectTransform rect;
        public Image image;
        public Vector2 position;
        public Vector2 velocity;
        public float baseScale;
        public float bobAmplitude;
        public float bobFrequency;
        public float bobPhase;
        public float rotationSpeed;
        public float currentAngle;
        public int depthLayer; // 0 = bg, 1 = fg
    }

    private class EmberParticleData
    {
        public RectTransform rect;
        public Image image;
        public Vector2 position;
        public float speed;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float maxAlpha;
        public float lifetime;
        public float maxLifetime;
    }

    private void Awake()
    {
        if (logoTransform != null)
        {
            logoBasePos = logoTransform.anchoredPosition;
        }

        BindSceneElements();
    }

    public void BindSceneElements()
    {
        floatingItems.Clear();
        emberParticles.Clear();

        // Bind existing children in BG container
        if (bgIngredientsContainer != null)
        {
            for (int i = 0; i < bgIngredientsContainer.childCount; i++)
            {
                Transform child = bgIngredientsContainer.GetChild(i);
                RegisterItem(child.GetComponent<RectTransform>(), 0, i);
            }
        }

        // Bind existing children in FG container
        if (fgIngredientsContainer != null)
        {
            for (int i = 0; i < fgIngredientsContainer.childCount; i++)
            {
                Transform child = fgIngredientsContainer.GetChild(i);
                RegisterItem(child.GetComponent<RectTransform>(), 1, i + 10);
            }
        }

        // Bind existing ember particles
        if (emberParticlesContainer != null)
        {
            for (int i = 0; i < emberParticlesContainer.childCount; i++)
            {
                Transform child = emberParticlesContainer.GetChild(i);
                RegisterEmber(child.GetComponent<RectTransform>(), i);
            }
        }
    }

    private void RegisterItem(RectTransform rt, int depth, int seed)
    {
        if (rt == null) return;
        Image img = rt.GetComponent<Image>();
        if (img == null) return;

        Random.InitState(seed * 73856093 ^ (int)rt.anchoredPosition.x);

        FloatingItemData data = new FloatingItemData
        {
            rect = rt,
            image = img,
            position = rt.anchoredPosition,
            velocity = new Vector2(Random.Range(10f, 24f), Random.Range(12f, 28f)),
            baseScale = rt.localScale.x,
            bobAmplitude = Random.Range(14f, 30f),
            bobFrequency = Random.Range(0.7f, 1.3f),
            bobPhase = Random.Range(0f, Mathf.PI * 2f),
            rotationSpeed = Random.Range(-20f, 20f),
            currentAngle = rt.localEulerAngles.z,
            depthLayer = depth
        };

        floatingItems.Add(data);
    }

    private void RegisterEmber(RectTransform rt, int seed)
    {
        if (rt == null) return;
        Image img = rt.GetComponent<Image>();
        if (img == null) return;

        Random.InitState(seed * 19349663);

        EmberParticleData data = new EmberParticleData
        {
            rect = rt,
            image = img,
            position = rt.anchoredPosition,
            speed = Random.Range(35f, 75f),
            swayAmp = Random.Range(15f, 35f),
            swayFreq = Random.Range(1.0f, 2.2f),
            phase = Random.Range(0f, Mathf.PI * 2f),
            maxAlpha = Random.Range(0.4f, 0.75f),
            lifetime = Random.Range(0f, 6f),
            maxLifetime = Random.Range(4f, 7f)
        };

        emberParticles.Add(data);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // 1. Smooth Wallpaper Pattern Scrolling
        if (wallpaperPattern != null)
        {
            Rect r = wallpaperPattern.uvRect;
            r.x = (r.x + patternScrollSpeed.x * dt) % 1f;
            r.y = (r.y + patternScrollSpeed.y * dt) % 1f;
            wallpaperPattern.uvRect = r;
        }

        // 2. Interactive Mouse Parallax Calculation
        Vector2 mousePos = Vector2.zero;
        if (UnityEngine.InputSystem.Mouse.current != null)
        {
            mousePos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
        }
        else
        {
            mousePos = Input.mousePosition;
        }

        float normX = Mathf.Clamp((mousePos.x / Screen.width) * 2f - 1f, -1f, 1f);
        float normY = Mathf.Clamp((mousePos.y / Screen.height) * 2f - 1f, -1f, 1f);
        targetParallaxOffset = new Vector2(normX, normY);

        currentParallaxOffset = Vector2.Lerp(currentParallaxOffset, targetParallaxOffset, dt * parallaxSmoothness);

        if (patternContainer != null)
            patternContainer.anchoredPosition = currentParallaxOffset * 14f;

        if (bgIngredientsContainer != null)
            bgIngredientsContainer.anchoredPosition = currentParallaxOffset * 30f;

        if (fgIngredientsContainer != null)
            fgIngredientsContainer.anchoredPosition = currentParallaxOffset * 60f;

        if (emberParticlesContainer != null)
            emberParticlesContainer.anchoredPosition = currentParallaxOffset * 45f;

        // 3. Logo Hover & Breathing Animation
        if (logoTransform != null)
        {
            float logoBob = Mathf.Sin(Time.time * 1.6f) * 7f;
            float logoScale = 1f + Mathf.Sin(Time.time * 1.6f) * 0.018f;
            logoTransform.anchoredPosition = logoBasePos + new Vector2(currentParallaxOffset.x * 12f, currentParallaxOffset.y * 12f + logoBob);
            logoTransform.localScale = new Vector3(logoScale, logoScale, 1f);
        }

        // Logo Backlight Pulse
        if (logoBacklight != null)
        {
            float pulse = 0.38f + Mathf.Sin(Time.time * 1.8f) * 0.12f;
            Color c = logoBacklight.color;
            c.a = pulse;
            logoBacklight.color = c;
        }

        // 4. Update Floating Food Ingredients
        UpdateFloatingIngredients(dt);

        // 5. Update Warm Kitchen Embers
        UpdateEmberParticles(dt);
    }

    private void UpdateFloatingIngredients(float dt)
    {
        float halfW = canvasBounds.x * 0.5f + 140f;
        float halfH = canvasBounds.y * 0.5f + 140f;

        for (int i = 0; i < floatingItems.Count; i++)
        {
            var item = floatingItems[i];
            if (item.rect == null) continue;

            // Move with drift velocity
            item.position += item.velocity * dt;

            // Screen boundary wrapping
            if (item.position.x > halfW)
            {
                item.position.x = -halfW;
                item.position.y = Random.Range(-halfH * 0.8f, halfH * 0.8f);
            }
            if (item.position.y > halfH)
            {
                item.position.y = -halfH;
                item.position.x = Random.Range(-halfW * 0.8f, halfW * 0.8f);
            }

            // Sine-wave bobbing perpendicular to movement
            float bob = Mathf.Sin(Time.time * item.bobFrequency + item.bobPhase) * item.bobAmplitude;
            Vector2 finalPos = item.position + new Vector2(-bob * 0.35f, bob);

            // Gentle rotation
            item.currentAngle += item.rotationSpeed * dt;

            item.rect.anchoredPosition = finalPos;
            item.rect.localEulerAngles = new Vector3(0, 0, item.currentAngle);
        }
    }

    private void UpdateEmberParticles(float dt)
    {
        float bottomLimit = -canvasBounds.y * 0.55f;
        float topLimit = canvasBounds.y * 0.55f;

        for (int i = 0; i < emberParticles.Count; i++)
        {
            var p = emberParticles[i];
            if (p.rect == null) continue;

            p.lifetime += dt;
            p.position.y += p.speed * dt;

            // Horizontal sinusoidal sway as it floats up
            float sway = Mathf.Sin(Time.time * p.swayFreq + p.phase) * p.swayAmp;
            Vector2 finalPos = new Vector2(p.position.x + sway, p.position.y);

            // Smooth fade in and fade out over lifetime
            float normLife = Mathf.Clamp01(p.lifetime / p.maxLifetime);
            float alpha = Mathf.Sin(normLife * Mathf.PI) * p.maxAlpha;

            Color c = p.image.color;
            c.a = alpha;
            p.image.color = c;

            p.rect.anchoredPosition = finalPos;

            // Reset when expired or above top
            if (p.lifetime >= p.maxLifetime || p.position.y > topLimit)
            {
                p.lifetime = 0f;
                p.position.y = bottomLimit + Random.Range(0f, 50f);
                p.position.x = Random.Range(-canvasBounds.x * 0.48f, canvasBounds.x * 0.48f);
                p.speed = Random.Range(35f, 75f);
            }
        }
    }

    #if UNITY_EDITOR
    public void BuildHierarchyVisuals(Sprite[] sprites, Sprite glowSprite)
    {
        if (sprites == null || sprites.Length == 0) return;

        // Clear existing children
        if (bgIngredientsContainer != null)
        {
            for (int i = bgIngredientsContainer.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(bgIngredientsContainer.GetChild(i).gameObject);
            }
        }
        if (fgIngredientsContainer != null)
        {
            for (int i = fgIngredientsContainer.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(fgIngredientsContainer.GetChild(i).gameObject);
            }
        }
        if (emberParticlesContainer != null)
        {
            for (int i = emberParticlesContainer.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(emberParticlesContainer.GetChild(i).gameObject);
            }
        }

        // Generate BG and FG floating items across screen
        float halfW = canvasBounds.x * 0.5f - 80f;
        float halfH = canvasBounds.y * 0.5f - 80f;

        Vector2[] initialPositions = new Vector2[]
        {
            new Vector2(-680, 360),
            new Vector2(650, 340),
            new Vector2(-750, -120),
            new Vector2(720, -140),
            new Vector2(-540, -380),
            new Vector2(580, -360),
            new Vector2(-380, 420),
            new Vector2(380, 410),
            new Vector2(-820, 140),
            new Vector2(810, 120),
            new Vector2(-620, 80),
            new Vector2(630, 60),
            new Vector2(-320, -420),
            new Vector2(340, -420),
            new Vector2(-780, -320),
            new Vector2(760, -330)
        };

        for (int i = 0; i < initialPositions.Length; i++)
        {
            Sprite chosen = sprites[i % sprites.Length];
            int depth = (i % 2); // 0 = BG, 1 = FG
            RectTransform parent = depth == 0 ? bgIngredientsContainer : fgIngredientsContainer;

            GameObject go = new GameObject($"FloatItem_{i}_{chosen.name}");
            go.transform.SetParent(parent, false);

            Image img = go.AddComponent<Image>();
            img.sprite = chosen;
            img.preserveAspect = true;
            img.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            float baseScale = depth == 0 ? Random.Range(0.48f, 0.62f) : Random.Range(0.85f, 1.12f);
            float alpha = depth == 0 ? Random.Range(0.30f, 0.45f) : Random.Range(0.70f, 0.92f);
            img.color = new Color(1f, 1f, 1f, alpha);

            rt.sizeDelta = new Vector2(105, 105);
            rt.anchoredPosition = initialPositions[i];
            rt.localScale = Vector3.one * baseScale;
            rt.localEulerAngles = new Vector3(0, 0, Random.Range(-35f, 35f));
        }

        // Generate Embers
        if (emberParticlesContainer != null)
        {
            int emberCount = 16;
            for (int i = 0; i < emberCount; i++)
            {
                GameObject eGo = new GameObject($"Ember_{i}");
                eGo.transform.SetParent(emberParticlesContainer, false);

                Image img = eGo.AddComponent<Image>();
                if (glowSprite != null) img.sprite = glowSprite;
                img.raycastTarget = false;

                Color c = (i % 2 == 0) ? new Color(1f, 0.82f, 0.45f, 0.6f) : new Color(1f, 0.60f, 0.22f, 0.5f);
                img.color = c;

                RectTransform rt = eGo.GetComponent<RectTransform>();
                float sz = Random.Range(10f, 22f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.anchoredPosition = new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
            }
        }
    }
    #endif
}
