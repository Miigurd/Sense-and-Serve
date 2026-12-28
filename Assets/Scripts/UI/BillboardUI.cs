using UnityEngine;

public class BillboardUI : MonoBehaviour
{
    private Transform mainCamera;

    [Header("Proximity Bubble Popup")]
    [Tooltip("If true, this UI only pops up when the specified player role is nearby.")]
    public bool proximityPopup = false;

    [Tooltip("Role that triggers this popup. Deaf chef by default.")]
    public PlayerRole targetRole = PlayerRole.Deaf;

    [Tooltip("Horizontal distance in meters within which the UI pops up.")]
    public float proximityRadius = 2.4f;

    [Tooltip("Hysteresis buffer in meters to prevent flickering on threshold boundary.")]
    public float exitBuffer = 0.35f;

    [Tooltip("If true, requires manual trigger (Space interaction) to open, rather than opening automatically on proximity.")]
    public bool manualTriggerOnly = false;
    private bool isManuallyOpen = false;

    public void SetManualOpen(bool open)
    {
        isManuallyOpen = open;
    }

    public bool IsManuallyOpen => isManuallyOpen;

    public bool IsTargetPlayerNear()
    {
        Transform targetTransform = GetTargetPlayerTransform();
        if (targetTransform == null) return false;
        float dx = transform.position.x - targetTransform.position.x;
        float dz = transform.position.z - targetTransform.position.z;
        float distSq = dx * dx + dz * dz;
        float exitDist = proximityRadius + exitBuffer;
        return distSq <= exitDist * exitDist;
    }

    [Tooltip("Duration of the bubble pop-up animation in seconds.")]
    public float popDuration = 0.28f;

    [Tooltip("Duration of the shrink-down animation in seconds.")]
    public float shrinkDuration = 0.18f;

    [Tooltip("Overshoot bounce factor (1.7 is standard juicy pop).")]
    public float overshootAmount = 1.70158f;

    [Tooltip("Base scale to pop up to. If zero, automatically captured at Awake/Start.")]
    public Vector3 baseScale = Vector3.zero;

    [Tooltip("Set true to force full visibility (for editor preview captures).")]
    public bool forceShowForPreview = false;

    private Canvas canvasComponent;
    private float animProgress = 0f; // 0 = fully hidden, 1 = fully open
    private bool isPlayerInRange = false;
    private NetworkPlayerController cachedTarget;

    private void Awake()
    {
        canvasComponent = GetComponent<Canvas>();
        if (canvasComponent == null)
            canvasComponent = GetComponentInParent<Canvas>();

        InitializeBaseScale();
    }

    private void Start()
    {
        if (Camera.main != null)
            mainCamera = Camera.main.transform;

        InitializeBaseScale();
    }

    public void InitializeBaseScale()
    {
        if (!proximityPopup) return;

        if (baseScale == Vector3.zero)
        {
            if (transform.localScale != Vector3.zero)
                baseScale = transform.localScale;
            else
                baseScale = new Vector3(0.01f, 0.01f, 0.01f);
        }

        if (!forceShowForPreview && animProgress <= 0.001f)
        {
            transform.localScale = Vector3.zero;
            if (canvasComponent != null) canvasComponent.enabled = false;
        }
    }

    private void LateUpdate()
    {
        // 1. Billboarding: Face the camera
        if (mainCamera == null && Camera.main != null)
        {
            mainCamera = Camera.main.transform;
        }

        if (mainCamera != null)
        {
            transform.LookAt(transform.position + mainCamera.rotation * Vector3.forward,
                             mainCamera.rotation * Vector3.up);
        }

        // 2. Proximity Bubble Animation
        if (proximityPopup)
        {
            UpdateProximityBubble();
        }
    }

    private void UpdateProximityBubble()
    {
        if (forceShowForPreview)
        {
            if (canvasComponent != null && !canvasComponent.enabled) canvasComponent.enabled = true;
            transform.localScale = baseScale;
            return;
        }

        Transform targetTransform = GetTargetPlayerTransform();

        if (targetTransform != null)
        {
            float dx = transform.position.x - targetTransform.position.x;
            float dz = transform.position.z - targetTransform.position.z;
            float distSq = dx * dx + dz * dz;

            float enterDist = proximityRadius;
            float exitDist = proximityRadius + exitBuffer;

            if (manualTriggerOnly)
            {
                bool inRange = distSq <= exitDist * exitDist;
                if (!inRange)
                {
                    isManuallyOpen = false;
                }
                isPlayerInRange = isManuallyOpen && inRange;
            }
            else
            {
                if (isPlayerInRange)
                {
                    if (distSq > exitDist * exitDist)
                        isPlayerInRange = false;
                }
                else
                {
                    if (distSq <= enterDist * enterDist)
                        isPlayerInRange = true;
                }
            }
        }
        else
        {
            // If no valid target player found (e.g. local player is not Deaf Chef)
            isManuallyOpen = false;
            isPlayerInRange = false;
        }

        // Animate progress towards target
        if (isPlayerInRange)
        {
            if (popDuration > 0f)
                animProgress = Mathf.MoveTowards(animProgress, 1f, Time.deltaTime / popDuration);
            else
                animProgress = 1f;
        }
        else
        {
            if (shrinkDuration > 0f)
                animProgress = Mathf.MoveTowards(animProgress, 0f, Time.deltaTime / shrinkDuration);
            else
                animProgress = 0f;
        }

        // Apply scale & canvas state
        if (animProgress <= 0.001f)
        {
            transform.localScale = Vector3.zero;
            if (canvasComponent != null && canvasComponent.enabled)
                canvasComponent.enabled = false;
        }
        else
        {
            if (canvasComponent != null && !canvasComponent.enabled)
                canvasComponent.enabled = true;

            float scaleFactor;
            if (isPlayerInRange)
            {
                // Opening bubble motion: overshoot and settle
                scaleFactor = EaseOutBack(animProgress, overshootAmount);
            }
            else
            {
                // Closing motion: smooth quadratic shrink to 0
                scaleFactor = animProgress * animProgress;
            }

            transform.localScale = baseScale * Mathf.Max(0f, scaleFactor);
        }
    }

    private float EaseOutBack(float t, float s)
    {
        t -= 1f;
        return 1f + (s + 1f) * t * t * t + s * t * t;
    }

    private Transform GetTargetPlayerTransform()
    {
        // 1. Local NetworkPlayerController
        var local = NetworkPlayerController.Local;
        if (local && local.Object && local.Object.IsValid)
        {
            // Manual purchase and refill panels belong to the person who opened them.
            if (isManuallyOpen || local.Role == targetRole)
                return local.transform;
            return null; // Local player has a different role
        }

        // 2. Cached target
        if (cachedTarget && cachedTarget.Object && cachedTarget.Object.IsValid && cachedTarget.Role == targetRole)
            return cachedTarget.transform;

        // 3. Search all NetworkPlayerControllers
        var allPlayers = Object.FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            // Fusion can despawn a player before Unity destroys its GameObject.
            if (p.Object && p.Object.IsValid && p.Role == targetRole)
            {
                cachedTarget = p;
                return p.transform;
            }
        }
        if (allPlayers.Length > 0)
        {
            // Players exist but none is Deaf
            return null;
        }

        // 4. Fallback for editor simulation or single-camera inspection
        if (Camera.main != null)
        {
            return Camera.main.transform;
        }

        return null;
    }
}
