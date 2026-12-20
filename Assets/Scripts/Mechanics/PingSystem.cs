using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PingSystem : NetworkBehaviour
{
    public static PingSystem LocalInstance { get; private set; }

    [Header("Settings")]
    [Tooltip("The visual effect prefab to spawn when pinging.")]
    [SerializeField] private GameObject pingVisualPrefab;

    private NetworkPlayerController playerController;

    private void Awake()
    {
        playerController = GetComponent<NetworkPlayerController>();
    }

    public override void Spawned()
    {
        if (HasInputAuthority)
        {
            LocalInstance = this;
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (LocalInstance == this)
        {
            LocalInstance = null;
        }
    }

    /// <summary>
    /// Programmatically triggers a 3D ping at target position across network.
    /// </summary>
    public void TriggerPing(Vector3 position)
    {
        if (!GameManager.ActionsAllowed) return;
        if (Object != null && Object.IsValid)
        {
            if (HasStateAuthority)
            {
                RPC_SpawnPingClient(position);
            }
            else
            {
                RPC_SpawnPingServer(position);
            }
        }
        else
        {
            // Offline fallback
            if (pingVisualPrefab != null)
            {
                Instantiate(pingVisualPrefab, position, Quaternion.identity);
            }
        }
    }

    /// <summary>
    /// Broadcasts kitchen light signal color across network.
    /// </summary>
    public void BroadcastSignal(Color color)
    {
        if (!GameManager.ActionsAllowed) return;
        if (Object != null && Object.IsValid)
        {
            if (HasStateAuthority)
            {
                RPC_KitchenSignalClient(color);
            }
            else
            {
                RPC_BroadcastKitchenSignal(color);
            }
        }
        else
        {
            // Offline fallback
            if (SignalReceiver.Instance != null)
            {
                SignalReceiver.Instance.FlashLight(color);
            }
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_BroadcastKitchenSignal(Color color)
    {
        if (!GameManager.ActionsAllowed) return;
        RPC_KitchenSignalClient(color);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_KitchenSignalClient(Color color)
    {
        if (SignalReceiver.Instance != null)
        {
            SignalReceiver.Instance.FlashLight(color);
        }
    }

    private void Update()
    {
        if (!GameManager.ActionsAllowed) return;
        // MIGRATION NOTE: IsOwner -> HasInputAuthority
        if (!HasInputAuthority) return; if (!GameManager.ActionsAllowed || PauseMenuUI.IsPaused) return;
        
        // Only the MUTE player is allowed to use the ping system
        if (playerController.Role != PlayerRole.Mute) return;

        // Check if Left Mouse Button was clicked this frame
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (Camera.main != null)
            {
                // Shoot a ray from the actual mouse cursor position on the screen
                Vector2 mousePos = Mouse.current.position.ReadValue();
                
                // Optional safeguard: prevent clicking through UI if you have an EventSystem
                if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                Ray ray = Camera.main.ScreenPointToRay(mousePos);
                
                // Did the laser hit anything with a collider?
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    // Did the object we clicked have a Ringer script on it?
                    Ringer clickedRinger = hit.collider.GetComponent<Ringer>();
                    if (clickedRinger != null)
                    {
                        // We successfully clicked a Ringer! Ask the server to spawn the ping there.
                        RPC_SpawnPingServer(clickedRinger.transform.position);
                    }

                    // Did the object we clicked have a SignalButton script on it?
                    SignalButton clickedButton = hit.collider.GetComponent<SignalButton>();
                    if (clickedButton != null)
                    {
                        // We clicked a button on the control panel! Trigger the signal.
                        clickedButton.PressButton();
                    }
                }
            }
        }
    }

    // MIGRATION NOTE: Unified RPC attribute targets StateAuthority
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_SpawnPingServer(Vector3 position)
    {
        if (!GameManager.ActionsAllowed) return;
        // The server receives the request, and tells EVERY connected client to play the visual effect
        RPC_SpawnPingClient(position);
    }

    // MIGRATION NOTE: Unified RPC attribute targets all clients
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_SpawnPingClient(Vector3 position)
    {
        if (pingVisualPrefab != null)
        {
            // We spawn the visual effect purely locally on each player's screen!
            // (It doesn't need a NetworkObject component, which saves performance)
            Instantiate(pingVisualPrefab, position, Quaternion.identity);
        }
    }
}

