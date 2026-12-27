using Fusion;
using Fusion.Addons.Physics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

using System;
using System.Collections.Generic;
using Fusion.Sockets;

public class NetworkPlayerController : NetworkBehaviour, INetworkRunnerCallbacks, IPlayerLeft
{
    [Header("Movement")]
    public float moveSpeed = 5f;

    [Header("Character Models")]
    public GameObject blindModel;
    public GameObject deafModel;
    public GameObject muteModel;

    private Animator currentAnimator;
    public Animator CurrentAnimator => currentAnimator;

    public static NetworkPlayerController Local { get; private set; }

    private Rigidbody rb;
    private Vector3 moveInput;
    private Vector3 lastPosition;

    [Networked, OnChangedRender(nameof(OnRoleChanged))]
    public PlayerRole Role { get; set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        lastPosition = transform.position;
        DontDestroyOnLoad(gameObject); // Persist across scenes for all clients
    }

    private PlayerRef owner;

    // The lobby scene is unloaded during a shift. Keep cleanup with the avatar
    // and remember its owner even if Fusion has already cleared input authority.
    public void PlayerLeft(PlayerRef player)
    {
        if (player == owner && Object && Object.IsValid && HasStateAuthority)
            Runner.Despawn(Object);
    }

    public override void Spawned()
    {
        owner = Object.InputAuthority;
        if (HasInputAuthority)
        {
            Local = this;
            Runner.AddCallbacks(this);
        }
        UpdateRoleMechanics();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (HasInputAuthority)
        {
            if (Local == this) Local = null;
            runner.RemoveCallbacks(this);
        }
    }

    private void OnRoleChanged()
    {
        UpdateRoleMechanics();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Object != null && Object.IsValid)
        {
            UpdateRoleMechanics();
        }
    }

    public void UpdateRoleMechanics()
    {
        Debug.Log($"[Player {Object.InputAuthority}] UpdateRoleMechanics called. Role: {Role}, HasInputAuthority: {HasInputAuthority}");
        
        // Show correct 3D model for all clients
        if (blindModel != null) blindModel.SetActive(Role == PlayerRole.Blind);
        if (deafModel != null) deafModel.SetActive(Role == PlayerRole.Deaf);
        if (muteModel != null) muteModel.SetActive(Role == PlayerRole.Mute);

        if (Role == PlayerRole.Blind && blindModel != null) currentAnimator = blindModel.GetComponent<Animator>();
        else if (Role == PlayerRole.Deaf && deafModel != null) currentAnimator = deafModel.GetComponent<Animator>();
        else if (Role == PlayerRole.Mute && muteModel != null) currentAnimator = muteModel.GetComponent<Animator>();

        if (!HasInputAuthority) return;

        bool isLobbyScene = SceneManager.GetActiveScene().buildIndex == 1 || SceneManager.GetActiveScene().name == "Lobby";

        // Vivox Voice Settings
        if (VivoxManager.Instance != null)
        {
            if (!isLobbyScene)
            {
                VivoxManager.Instance.MuteMicrophone(Role == PlayerRole.Mute);
                VivoxManager.Instance.MuteSpeakers(Role == PlayerRole.Deaf);
            }
            else
            {
                // Unmute everyone in the lobby!
                VivoxManager.Instance.MuteMicrophone(false);
                VivoxManager.Instance.MuteSpeakers(false);
            }
        }

        SetLayerRecursively(gameObject, LayerMask.NameToLayer("LocalPlayer"));

        int vibrationsLayer = LayerMask.NameToLayer("Vibrations");
        int muteOnlyLayer = LayerMask.NameToLayer("MuteOnly");
        int deafOnlyLayer = LayerMask.NameToLayer("DeafOnly");

        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
            Camera.main.cullingMask = -1;

            if (!isLobbyScene)
            {
                if (Role == PlayerRole.Blind)
                {
                    Camera.main.clearFlags = CameraClearFlags.SolidColor;
                    Camera.main.backgroundColor = Color.black;

                    int localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
                    Camera.main.cullingMask = (1 << vibrationsLayer) | (1 << localPlayerLayer);
                }
                else
                {
                    Camera.main.cullingMask &= ~(1 << vibrationsLayer);

                    if (Role == PlayerRole.Deaf)
                    {
                        if (muteOnlyLayer != -1) Camera.main.cullingMask &= ~(1 << muteOnlyLayer);
                        if (deafOnlyLayer != -1) Camera.main.cullingMask |= (1 << deafOnlyLayer);
                    }
                    else if (Role == PlayerRole.Mute)
                    {
                        if (muteOnlyLayer != -1) Camera.main.cullingMask |= (1 << muteOnlyLayer);
                        if (deafOnlyLayer != -1) Camera.main.cullingMask &= ~(1 << deafOnlyLayer);
                    }
                    else
                    {
                        if (muteOnlyLayer != -1) Camera.main.cullingMask &= ~(1 << muteOnlyLayer);
                        if (deafOnlyLayer != -1) Camera.main.cullingMask &= ~(1 << deafOnlyLayer);
                    }
                }
            }
        }

        // Camera setup: 3rd person follow for all roles
        Camera cam = Camera.main;
        if (cam == null)
        {
            var cc = FindAnyObjectByType<CameraController>();
            if (cc != null) cam = cc.GetComponent<Camera>();
        }

        if (cam != null)
        {
            CameraController camController = cam.GetComponent<CameraController>();
            if (camController == null)
            {
                camController = cam.gameObject.AddComponent<CameraController>();
            }
            camController.enabled = true;
            camController.SetRole(Role);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }



    private void Update()
    {
        if (currentAnimator != null)
        {
            Vector3 currentPosition = new Vector3(transform.position.x, 0, transform.position.z);
            Vector3 previousPosition = new Vector3(lastPosition.x, 0, lastPosition.z);
            
            float distanceMoved = Vector3.Distance(currentPosition, previousPosition);
            
            float actualSpeed = 0f;
            if (Time.deltaTime > 0f)
            {
                actualSpeed = distanceMoved / Time.deltaTime;
            }
            
            currentAnimator.SetFloat("Speed", actualSpeed);
            lastPosition = transform.position;
        }

        if (!HasInputAuthority) return;

        if (VivoxManager.Instance != null)
        {
            Transform audioTransform = Camera.main != null ? Camera.main.transform : transform;
            VivoxManager.Instance.Update3DPosition(transform.position, audioTransform.forward, audioTransform.up);
        }

    }

    public override void FixedUpdateNetwork()
    {
        if (!GameManager.ActionsAllowed)
        {
            moveInput = Vector3.zero;
            if (rb && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
            return;
        }

        if (GetInput(out PlayerInputData inputData))
        {
            moveInput = new Vector3(inputData.moveX, 0f, inputData.moveZ).normalized;

            if (rb != null)
            {
                Vector3 currentVelocity = rb.linearVelocity;
                Vector3 desiredVelocity = moveInput * moveSpeed;
                
                rb.linearVelocity = new Vector3(desiredVelocity.x, currentVelocity.y, desiredVelocity.z);

                if (moveInput.magnitude > 0.1f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(moveInput);
                    rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, Runner.DeltaTime * 10f));
                }
            }
        }
    }

    // Markers are at floor height. The player capsule is two units tall and centered.
    internal static Vector3 SpawnPosition(Transform point) => point.position + Vector3.up;

    internal void TeleportToSpawnPoint(Transform point)
    {
        if (!HasStateAuthority) return;
        if (!point)
        {
            Debug.LogError($"Missing spawn point for {Role}");
            return;
        }

        moveInput = Vector3.zero;
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        lastPosition = SpawnPosition(point);
        GetComponent<NetworkRigidbody>().Teleport(lastPosition, point.rotation);
        UpdateRoleMechanics();
    }

    // --- INetworkRunnerCallbacks ---
    public void OnInput(NetworkRunner runner, NetworkInput input) { var data = new PlayerInputData(); if (PauseMenuUI.IsPaused || ManagerMonitorUI.BlocksWorld) { input.Set(data); return; }

        float rawX = 0f;
        float rawZ = 0f;

        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            if (UnityEngine.InputSystem.Keyboard.current.wKey.isPressed) rawZ += 1f;
            if (UnityEngine.InputSystem.Keyboard.current.sKey.isPressed) rawZ -= 1f;
            if (UnityEngine.InputSystem.Keyboard.current.aKey.isPressed) rawX -= 1f;
            if (UnityEngine.InputSystem.Keyboard.current.vKey.isPressed ||
                UnityEngine.InputSystem.Keyboard.current.dKey.isPressed) rawX += 1f;
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            var cc = FindAnyObjectByType<CameraController>();
            if (cc != null) cam = cc.GetComponent<Camera>();
        }

        Vector3 camForward = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
        camForward.y = 0f;
        camForward.Normalize();
        camRight.y = 0f;
        camRight.Normalize();

        Vector3 moveDir = camForward * rawZ + camRight * rawX;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (ServiceBaseline.Automated) moveDir = ServiceBaseline.Motion;
#endif
        if (moveDir.sqrMagnitude > 0.001f)
        {
            moveDir.Normalize();
        }

        data.moveX = moveDir.x;
        data.moveZ = moveDir.z;

        input.Set(data);
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, Fusion.ShutdownReason shutdownReason) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, Fusion.Sockets.NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, Fusion.Sockets.NetAddress remoteAddress, Fusion.Sockets.NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}



