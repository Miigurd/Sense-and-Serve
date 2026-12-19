using UnityEngine;

/// <summary>
/// Bistro Acoustic Sonar Ping:
/// Visualizes acoustic vibrations and service bell rings for the Blind Waiter
/// on Layer 7 (Vibrations). Displays an expanding acoustic sonar ripple shockwave
/// that matches the Bistro aesthetic.
/// </summary>
public class VisualPing : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("How long the ping stays on screen before disappearing (in seconds).")]
    [SerializeField] private float lifetime = 3.0f;

    public float Lifetime => lifetime;

    [Header("Sprites")]
    [SerializeField] private Sprite sonarRingsSprite;

    [Header("Audio Settings")]
    [Tooltip("Bistro vintage brass service desk bell ping audio clip.")]
    [SerializeField] private AudioClip pingSoundClip;
    [Tooltip("Distance at which the sound is at 100% volume (at table/counter).")]
    [SerializeField] private float minDistance = 1.5f;
    [Tooltip("Distance at which the sound completely attenuates across the dining room/outside.")]
    [SerializeField] private float maxDistance = 22f;
    [SerializeField] private float volume = 0.70f;

    private static Sprite s_CachedSonarRings;
    private static AudioClip s_CachedPingClip;

    private AudioSource audioSource;
    private bool audioAttempted = false;

    /// <summary>
    /// Testing hook: forces ping sound to be audible regardless of role during test execution.
    /// </summary>
    public static bool ForceAudibleForTesting = false;

    private float elapsedTime = 0f;

    private const int RingCount = 2;
    private Transform[] ringTransforms = new Transform[RingCount];
    private SpriteRenderer[] ringRenderers = new SpriteRenderer[RingCount];
    private readonly float[] ringStaggers = { 0.0f, 0.30f };

    // Sized to ~1.9m (less than half of original 4.8m per user request)
    private readonly float ringMaxRadius = 1.9f;

    private static readonly Color GoldColor = new Color(0.99f, 0.82f, 0.26f, 1f); // #FBBF24 Warm Bistro Gold
    private static readonly Color AmberColor = new Color(0.96f, 0.60f, 0.08f, 1f); // #F59E0B Warm Amber

    private void Awake()
    {
        EnsureVisualsBuilt();
        EnsureAudioConfigured();
    }

    private void Start()
    {
        if (!audioAttempted)
        {
            audioAttempted = true;
            if (CanLocalPlayerHearPing())
            {
                PlayPingSound();
            }
        }
    }

    /// <summary>
    /// Configures the 3D AudioSource component with linear distance attenuation
    /// calibrated for top-down / 3rd person waiter camera view.
    /// </summary>
    public void EnsureAudioConfigured()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (pingSoundClip == null)
        {
            if (s_CachedPingClip == null)
            {
                s_CachedPingClip = Resources.Load<AudioClip>("Audio/Bistro_ServiceBell_Ping");
            }
            pingSoundClip = s_CachedPingClip;
        }

        audioSource.clip = pingSoundClip;
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1.0f; // 100% 3D spatialized sound
        audioSource.rolloffMode = AudioRolloffMode.Custom;
        audioSource.minDistance = minDistance; // 1.5m (full volume directly at table)
        audioSource.maxDistance = maxDistance; // 22m (clean fade outside)
        
        // Custom Rolloff Curve: Distinct acoustic separation between standing at table,
        // moving across dining room, working inside the kitchen, and walking outside.
        AnimationCurve rolloffCurve = new AnimationCurve(
            new Keyframe(0.00f, 1.00f), // 0m (standing directly at table/window: 100% full volume)
            new Keyframe(0.08f, 1.00f), // ~1.75m (within reaching distance: 100% full volume)
            new Keyframe(0.20f, 0.65f), // ~4.4m (nearby table in dining area: 65% volume)
            new Keyframe(0.38f, 0.35f), // ~8.4m (opposite side of dining room: 35% volume)
            new Keyframe(0.60f, 0.15f), // ~13.2m (inside kitchen behind service counters: 15% volume, distinct cozy distance!)
            new Keyframe(0.80f, 0.05f), // ~17.6m (approaching exit doors: 5% volume)
            new Keyframe(1.00f, 0.00f)  // 22.0m+ (outside / far away: 0% completely silent)
        );
        audioSource.SetCustomCurve(AudioSourceCurveType.CustomRolloff, rolloffCurve);

        audioSource.dopplerLevel = 0f;          // Zero pitch warping during movement
        audioSource.spread = 30f;              // Balanced acoustic spread
        audioSource.priority = 64;             // High audio priority
        audioSource.volume = volume;
    }

    /// <summary>
    /// Checks if the local player is authorized to hear service bell rings (Only Blind Waiter).
    /// Deaf and Mute players cannot hear this sound effect.
    /// </summary>
    public static bool CanLocalPlayerHearPing()
    {
        if (ForceAudibleForTesting) return true;

        // 1. Networked role authority check
        if (NetworkPlayerController.Local != null)
        {
            return NetworkPlayerController.Local.Role == PlayerRole.Blind;
        }

        // 2. Offline / local player controller lookup
        var allControllers = Object.FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None);
        foreach (var ctrl in allControllers)
        {
            if (ctrl.HasInputAuthority || allControllers.Length == 1)
            {
                return ctrl.Role == PlayerRole.Blind;
            }
        }

        // 3. CameraController check (is the camera tracking in Blind mode)
        if (Camera.main != null)
        {
            var camCtrl = Camera.main.GetComponent<CameraController>();
            if (camCtrl != null && camCtrl.CurrentRole == PlayerRole.Blind)
            {
                return true;
            }

            // Check camera blind visual mode (SolidColor black background)
            if (Camera.main.clearFlags == CameraClearFlags.SolidColor && Camera.main.backgroundColor == Color.black)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Plays the 3D vintage service bell chime.
    /// </summary>
    public void PlayPingSound()
    {
        EnsureAudioConfigured();
        if (audioSource != null && audioSource.clip != null)
        {
            audioSource.Play();
        }
    }

    public void EnsureVisualsBuilt()
    {
        // 1. Remove any legacy 3D mesh rendering components (old sphere/cylinder ping visuals)
        var mf = GetComponent<MeshFilter>();
        if (mf != null) DestroyImmediate(mf);
        var mr = GetComponent<MeshRenderer>();
        if (mr != null) DestroyImmediate(mr);
        var col = GetComponent<Collider>();
        if (col != null) DestroyImmediate(col);

        // 2. Remove legacy particle systems
        var ps = GetComponent<ParticleSystem>();
        if (ps != null) DestroyImmediate(ps);
        var psr = GetComponent<ParticleSystemRenderer>();
        if (psr != null) DestroyImmediate(psr);

        // 3. Remove old medallion or legacy visual children
        Transform oldMedallion = transform.Find("Bistro_BellMedallion");
        if (oldMedallion != null) DestroyImmediate(oldMedallion.gameObject);

        // Clean up any other obsolete child GameObjects that aren't our Sonar Rings
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            if (!child.name.StartsWith("Bistro_SonarRing_"))
            {
                DestroyImmediate(child.gameObject);
            }
        }

        if (ringTransforms != null && ringTransforms[0] != null) return;

        EnsureSpritesLoaded();
        SetupLayer();
        BuildVisualHierarchy();
    }

    private static void EnsureSpritesLoaded()
    {
        if (s_CachedSonarRings == null)
            s_CachedSonarRings = Resources.Load<Sprite>("CustomUI/Bistro_Ping_SonarRings");
    }

    private void SetupLayer()
    {
        int vibLayer = LayerMask.NameToLayer("Vibrations");
        if (vibLayer == -1) vibLayer = 7;
        gameObject.layer = vibLayer;
    }

    private void BuildVisualHierarchy()
    {
        int vibLayer = gameObject.layer;
        Sprite sonarSp = sonarRingsSprite != null ? sonarRingsSprite : s_CachedSonarRings;

        // Concentric Horizontal Acoustic Sonar Shockwave Ripples on the floor
        for (int i = 0; i < RingCount; i++)
        {
            GameObject ringGo = new GameObject($"Bistro_SonarRing_{i + 1}");
            ringGo.layer = vibLayer;
            ringGo.transform.SetParent(transform, false);
            // Slightly above ground plane to prevent z-fighting
            ringGo.transform.localPosition = new Vector3(0f, 0.04f + (i * 0.01f), 0f);
            ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Horizontal disc on ground

            var sr = ringGo.AddComponent<SpriteRenderer>();
            sr.sprite = sonarSp;
            sr.color = new Color(GoldColor.r, GoldColor.g, GoldColor.b, 0f);
            sr.sortingOrder = 5 + i;

            ringTransforms[i] = ringGo.transform;
            ringRenderers[i] = sr;
            ringTransforms[i].localScale = Vector3.zero;
        }
    }

    private void Update()
    {
        EnsureVisualsBuilt();
        elapsedTime += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedTime / Mathf.Max(0.1f, lifetime));

        // Acoustic Sonar Shockwave Ripples: Expanding concentric sound waves
        for (int i = 0; i < RingCount; i++)
        {
            if (ringTransforms[i] == null || ringRenderers[i] == null) continue;

            float ringElapsed = elapsedTime - ringStaggers[i];
            if (ringElapsed < 0f)
            {
                ringRenderers[i].color = new Color(AmberColor.r, AmberColor.g, AmberColor.b, 0f);
                continue;
            }

            // Pulse ripple cycle every 1.2 seconds
            float cycleDuration = 1.2f;
            float cycleTime = ringElapsed % cycleDuration;
            float cycleNorm = cycleTime / cycleDuration; // 0 to 1

            // Expand scale outward from small origin up to compact radius (~1.9m)
            float scale = Mathf.Lerp(0.12f, ringMaxRadius, Mathf.Sqrt(cycleNorm));
            ringTransforms[i].localScale = new Vector3(scale, scale, scale);

            // Alpha fades as wave travels outward
            float alpha = Mathf.Sin(cycleNorm * Mathf.PI) * 0.90f;
            // Also attenuate over total ping lifetime
            float lifetimeFade = 1f - progress;
            alpha *= lifetimeFade;

            Color ringCol = Color.Lerp(GoldColor, AmberColor, cycleNorm);
            ringRenderers[i].color = new Color(ringCol.r, ringCol.g, ringCol.b, Mathf.Clamp01(alpha));
        }

        if (elapsedTime >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
