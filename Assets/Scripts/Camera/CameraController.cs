using Fusion;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("How smoothly the camera catches up to the player.")]
    [SerializeField] private float smoothSpeed = 5f;

    // Role-specific follow offsets:
    // Blind (default): Camera is South of player, looking North (+Z)
    public static readonly Vector3 OffsetNorth = new Vector3(0f, 12f, -8f);
    // Deaf: Camera is North of player, looking South (-Z)
    public static readonly Vector3 OffsetSouth = new Vector3(0f, 12f, 8f);
    // Mute: Camera is East of player, looking West (-X)
    public static readonly Vector3 OffsetWest  = new Vector3(8f, 12f, 0f);

    [Tooltip("How far above and behind the player the camera should sit.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 12f, -8f);

    private Transform target;
    private PlayerRole currentRole = PlayerRole.Blind;
    private Transform audioListenerAnchor;

    public PlayerRole CurrentRole => currentRole;

    public void SetRole(PlayerRole role)
    {
        currentRole = role;
        switch (role)
        {
            case PlayerRole.Blind:
                offset = OffsetNorth;
                break;
            case PlayerRole.Deaf:
                offset = OffsetSouth;
                break;
            case PlayerRole.Mute:
                offset = OffsetWest;
                break;
        }

        if (target != null)
        {
            transform.position = target.position + offset;
            transform.LookAt(target.position);
        }
    }

    private void Awake()
    {
        SetupSpatialAudioListener();
    }

    private void SetupSpatialAudioListener()
    {
        // 1. Remove direct AudioListener on Camera to avoid 14.4m vertical skybox distance compression
        AudioListener directListener = GetComponent<AudioListener>();
        if (directListener != null)
        {
            Destroy(directListener);
        }

        // 2. Locate or instantiate dedicated Spatial Audio Listener Anchor at ground/player ear level
        GameObject anchorGo = GameObject.Find("Bistro_SpatialAudioListener");
        if (anchorGo == null)
        {
            anchorGo = new GameObject("Bistro_SpatialAudioListener");
        }
        audioListenerAnchor = anchorGo.transform;

        // 3. Ensure AudioListener component is attached to the ground anchor
        if (anchorGo.GetComponent<AudioListener>() == null)
        {
            anchorGo.AddComponent<AudioListener>();
        }

        UpdateListenerPosition();
    }

    private void UpdateListenerPosition()
    {
        if (audioListenerAnchor != null)
        {
            // Position listener at player ear height (ground level + 1.5m).
            // This eliminates the 14.4m vertical skybox distance, allowing authentic, noticeable acoustic proximity
            // between kitchen, dining area, and outside!
            audioListenerAnchor.position = (target != null) ? target.position + Vector3.up * 1.5f : transform.position;
            // Adopt camera's rotation so left/right stereo panning matches screen coordinates
            audioListenerAnchor.rotation = transform.rotation;
        }
    }

    private void Start()
    {
        // Start searching for the local player as soon as the scene loads
        InvokeRepeating(nameof(FindLocalPlayer), 0f, 0.5f);
    }

    private void FindLocalPlayer()
    {
        if (!enabled) return;

        var runner = NetworkRunner.Instances.Count > 0 ? NetworkRunner.Instances[0] : null;

        if (runner != null && runner.IsRunning)
        {
            var localPlayerObject = runner.GetPlayerObject(runner.LocalPlayer);
            if (localPlayerObject != null)
            {
                target = localPlayerObject.transform;
                var pc = localPlayerObject.GetComponent<NetworkPlayerController>();
                if (pc != null)
                {
                    SetRole(pc.Role);
                }
                else
                {
                    SetRole(PlayerRole.Blind);
                }
                
                // Snap the camera to the player immediately when found so it doesn't fly across the map
                transform.position = target.position + offset;
                transform.LookAt(target.position);
                
                CancelInvoke(nameof(FindLocalPlayer)); // Stop searching
            }
        }
    }

    private void LateUpdate()
    {
        if (target != null)
        {
            // Smoothly glide the camera to the desired position
            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

            // Always look down at the player
            transform.LookAt(target.position);
        }

        UpdateListenerPosition();
    }

    private void OnDestroy()
    {
        if (audioListenerAnchor != null && audioListenerAnchor.gameObject != null)
        {
            Destroy(audioListenerAnchor.gameObject);
        }
    }
}
