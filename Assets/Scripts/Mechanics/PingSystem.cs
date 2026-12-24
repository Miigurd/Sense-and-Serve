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

    public void TriggerPing(Vector3 position) =>
        GetComponent<PlayerInteract>().Send(this, PlayerInteract.Command.Ping, position: position);

    public void BroadcastSignal(Color color) =>
        GetComponent<PlayerInteract>().Send(this, PlayerInteract.Command.Signal, color: color);

    internal void ApplySignal(Color color)
    {
        foreach (var recipe in RecipeDatabase.Instance.GetRecipesForLevel(GameManager.Instance.currentLevel))
        {
            if (ManagerMonitorUI.RecipeColors.TryGetValue(recipe.recipeName, out var allowed) && allowed == color)
            {
                RPC_KitchenSignalClient(allowed);
                return;
            }
        }
    }

    internal void ApplyPing(Vector3 requested)
    {
        // Resolve a known dispatch target and send its authoritative position.
        foreach (var table in Table.allTables)
        {
            var point = table.transform.position + Vector3.up * (table.seatPosition ? 0.9f : 1f);
            if (table.Runner == Runner && (point - requested).sqrMagnitude < 0.04f)
            {
                RPC_SpawnPingClient(point);
                return;
            }
        }
        var window = FindFirstObjectByType<OrderWindow>();
        if (window && window.Runner == Runner && window.transform.position + Vector3.up == requested)
        {
            RPC_SpawnPingClient(window.transform.position + Vector3.up);
            return;
        }
        foreach (var ringer in FindObjectsByType<Ringer>(FindObjectsSortMode.None))
        {
            if (ringer.transform.position != requested) continue;
            RPC_SpawnPingClient(ringer.transform.position);
            return;
        }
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
        if (!HasInputAuthority) return; if (!GameManager.ActionsAllowed || PauseMenuUI.IsPaused || ManagerMonitorUI.BlocksWorld) return;
        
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
                        TriggerPing(clickedRinger.transform.position);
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

