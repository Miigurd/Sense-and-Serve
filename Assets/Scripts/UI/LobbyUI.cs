using Fusion;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class LobbyUI : MonoBehaviour
{
    public static LobbyUI Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private GameObject bottomHUDPanel;

    [Header("Left Side - Character Preview")]
    [SerializeField] private GameObject previewBlindModel;
    [SerializeField] private GameObject previewDeafModel;
    [SerializeField] private GameObject previewMuteModel;
    [SerializeField] private TextMeshProUGUI roleTitleText;
    [SerializeField] private TextMeshProUGUI roleDescriptionText;
    [SerializeField] private RawImage previewRawImage;
    [SerializeField] private Camera previewCamera;

    [Header("Right Side - Role Buttons")]
    [SerializeField] private Button blindButton;
    [SerializeField] private TextMeshProUGUI blindStatusText;

    [SerializeField] private Button deafButton;
    [SerializeField] private TextMeshProUGUI deafStatusText;

    [SerializeField] private Button muteButton;
    [SerializeField] private TextMeshProUGUI muteStatusText;

    [Header("Action Buttons")]
    [SerializeField] private Button confirmRoleButton;
    [SerializeField] private Button changeRoleButton;
    [SerializeField] private Button startLevelButton;
    [SerializeField] private TextMeshProUGUI statusMessageText;

    private PlayerRole currentHighlightedRole = PlayerRole.Blind;
    private bool hasPickedRole = false;
    private RenderTexture previewRenderTexture;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        EnsurePreviewSetup();
        SetupButtonsAndTriggers();
    }

    private void SetupButtonsAndTriggers()
    {
        if (selectionPanel != null)
        {
            Transform rightPanel = selectionPanel.transform.Find("RightSidePanel");
            if (rightPanel != null)
            {
                if (blindButton == null)
                {
                    Transform t = rightPanel.Find("BlindButton");
                    if (t != null) blindButton = t.GetComponent<Button>();
                }
                if (deafButton == null)
                {
                    Transform t = rightPanel.Find("DeafButton");
                    if (t != null) deafButton = t.GetComponent<Button>();
                }
                if (muteButton == null)
                {
                    Transform t = rightPanel.Find("MuteButton");
                    if (t != null) muteButton = t.GetComponent<Button>();
                }

                if (blindStatusText == null && blindButton != null) blindStatusText = blindButton.GetComponentInChildren<TextMeshProUGUI>();
                if (deafStatusText == null && deafButton != null) deafStatusText = deafButton.GetComponentInChildren<TextMeshProUGUI>();
                if (muteStatusText == null && muteButton != null) muteStatusText = muteButton.GetComponentInChildren<TextMeshProUGUI>();
            }

            Transform leftPanel = selectionPanel.transform.Find("LeftSidePanel");
            if (leftPanel != null)
            {
                if (roleTitleText == null)
                {
                    Transform t = leftPanel.Find("RoleTitle");
                    if (t != null) roleTitleText = t.GetComponent<TextMeshProUGUI>();
                }
                if (roleDescriptionText == null)
                {
                    Transform t = leftPanel.Find("RoleDescription");
                    if (t != null) roleDescriptionText = t.GetComponent<TextMeshProUGUI>();
                }
                if (confirmRoleButton == null)
                {
                    Transform t = leftPanel.Find("ConfirmRoleButton");
                    if (t != null) confirmRoleButton = t.GetComponent<Button>();
                }
            }
        }

        if (bottomHUDPanel != null)
        {
            if (changeRoleButton == null)
            {
                Transform t = bottomHUDPanel.transform.Find("ChangeRoleButton");
                if (t != null) changeRoleButton = t.GetComponent<Button>();
            }
            if (startLevelButton == null)
            {
                Transform t = bottomHUDPanel.transform.Find("StartLevelButton");
                if (t != null) startLevelButton = t.GetComponent<Button>();
            }
            if (statusMessageText == null)
            {
                Transform t = bottomHUDPanel.transform.Find("StatusMessageText");
                if (t != null) statusMessageText = t.GetComponent<TextMeshProUGUI>();
            }
        }

        AddButtonListenersAndHoverTriggers(blindButton, PlayerRole.Blind);
        AddButtonListenersAndHoverTriggers(deafButton, PlayerRole.Deaf);
        AddButtonListenersAndHoverTriggers(muteButton, PlayerRole.Mute);

        if (confirmRoleButton != null)
        {
            confirmRoleButton.onClick.RemoveAllListeners();
            confirmRoleButton.onClick.AddListener(ConfirmRoleSelection);
        }

        if (changeRoleButton != null)
        {
            changeRoleButton.onClick.RemoveAllListeners();
            changeRoleButton.onClick.AddListener(OpenRoleSelection);
        }

        if (startLevelButton != null)
        {
            startLevelButton.onClick.RemoveAllListeners();
            startLevelButton.onClick.AddListener(OnStartLevelClicked);
        }
    }

    private void AddButtonListenersAndHoverTriggers(Button btn, PlayerRole role)
    {
        if (btn == null) return;

        // Ensure child graphics (like TextMeshPro text labels) don't block raycasts from reaching the button
        foreach (var graphic in btn.GetComponentsInChildren<Graphic>(true))
        {
            if (graphic.gameObject != btn.gameObject)
            {
                graphic.raycastTarget = false;
            }
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => SelectRolePreview(role));

        EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerEnter;
        entry.callback.AddListener((data) => { SelectRolePreview(role); });
        trigger.triggers.Add(entry);
    }

    private void EnsurePreviewSetup()
    {
        // 1. Locate or create PreviewStage
        GameObject previewStage = GameObject.Find("PreviewStage");
        if (previewStage == null)
        {
            previewStage = new GameObject("PreviewStage");
            previewStage.transform.position = new Vector3(100, -100, 100);
        }

        // 2. Locate or create PreviewCamera
        if (previewCamera == null)
        {
            Transform camTransform = previewStage.transform.Find("PreviewCamera");
            if (camTransform != null)
            {
                previewCamera = camTransform.GetComponent<Camera>();
            }
            else
            {
                GameObject camObj = new GameObject("PreviewCamera");
                camObj.transform.SetParent(previewStage.transform);
                camObj.transform.position = new Vector3(100, -99.0f, 96.5f);
                camObj.transform.rotation = Quaternion.Euler(0, 0, 0);
                previewCamera = camObj.AddComponent<Camera>();
                previewCamera.clearFlags = CameraClearFlags.SolidColor;
                previewCamera.backgroundColor = new Color(0.12f, 0.12f, 0.18f, 1f);
                previewCamera.fieldOfView = 45;
            }
        }

        // 3. Locate or create PreviewLight
        Transform lightTransform = previewStage.transform.Find("PreviewLight");
        if (lightTransform == null)
        {
            GameObject lightObj = new GameObject("PreviewLight");
            lightObj.transform.SetParent(previewStage.transform);
            lightObj.transform.position = new Vector3(100, -97.0f, 97.0f);
            Light previewLight = lightObj.AddComponent<Light>();
            previewLight.type = LightType.Point;
            previewLight.intensity = 3.0f;
            previewLight.range = 20f;
            previewLight.color = Color.white;
        }

        // 4. Locate or create Preview Models Container
        Transform modelsParent = previewStage.transform.Find("PreviewModels");
        if (modelsParent == null)
        {
            GameObject modelsObj = new GameObject("PreviewModels");
            modelsObj.transform.SetParent(previewStage.transform);
            modelsObj.transform.position = new Vector3(100, -100, 100);
            modelsParent = modelsObj.transform;
        }

        previewBlindModel = EnsureModelInstance(previewBlindModel, "PreviewBlind", modelsParent, Color.cyan);
        previewDeafModel = EnsureModelInstance(previewDeafModel, "PreviewDeaf", modelsParent, Color.green);
        previewMuteModel = EnsureModelInstance(previewMuteModel, "PreviewMute", modelsParent, Color.magenta);

        // 5. Locate or create CharacterPreviewImage RawImage viewport on LeftSidePanel
        if (previewRawImage == null && selectionPanel != null)
        {
            Transform leftPanel = selectionPanel.transform.Find("LeftSidePanel");
            if (leftPanel == null) leftPanel = selectionPanel.transform.Find("Panel");

            if (leftPanel != null)
            {
                Transform existingImg = leftPanel.Find("CharacterPreviewImage");
                if (existingImg != null)
                {
                    previewRawImage = existingImg.GetComponent<RawImage>();
                }
                else
                {
                    GameObject rawImgObj = new GameObject("CharacterPreviewImage");
                    rawImgObj.transform.SetParent(leftPanel, false);
                    RectTransform rect = rawImgObj.AddComponent<RectTransform>();
                    rect.anchoredPosition = new Vector2(0, 100);
                    rect.sizeDelta = new Vector2(550, 340);
                    previewRawImage = rawImgObj.AddComponent<RawImage>();
                }
            }
        }

        SetupPreviewRenderTexture();
    }

    private GameObject EnsureModelInstance(GameObject currentRef, string modelName, Transform parent, Color fallbackColor)
    {
        // If currentRef is set but is an asset prefab (not in active scene), instantiate it
        if (currentRef != null && !currentRef.scene.IsValid())
        {
            GameObject instantiated = Instantiate(currentRef, parent);
            instantiated.name = modelName;
            instantiated.transform.localPosition = Vector3.zero;
            instantiated.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return instantiated;
        }

        // If currentRef is a valid scene object, ensure parent & position
        if (currentRef != null && currentRef.scene.IsValid())
        {
            currentRef.transform.SetParent(parent);
            currentRef.transform.localPosition = Vector3.zero;
            return currentRef;
        }

        // Search parent or preview stage for existing child with modelName (even if inactive)
        Transform existing = parent.Find(modelName);
        if (existing == null && parent.parent != null)
        {
            existing = parent.parent.Find(modelName);
        }

        if (existing != null)
        {
            return existing.gameObject;
        }

        // Search scene root if still not found
        GameObject foundInScene = GameObject.Find(modelName);
        if (foundInScene != null)
        {
            foundInScene.transform.SetParent(parent);
            foundInScene.transform.localPosition = Vector3.zero;
            return foundInScene;
        }

        // Create fallback primitive capsule
        return CreateFallbackPreviewModel(modelName, parent, Vector3.zero, fallbackColor);
    }

    private GameObject CreateFallbackPreviewModel(string name, Transform parent, Vector3 localPos, Color color)
    {
        GameObject preview = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        preview.name = name;
        preview.transform.SetParent(parent);
        preview.transform.localPosition = localPos;
        preview.transform.localRotation = Quaternion.Euler(0, 180, 0);
        preview.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);

        Renderer rend = preview.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material = new Material(Shader.Find("Standard"));
            rend.material.color = color;
        }
        return preview;
    }

    private void SetupPreviewRenderTexture()
    {
        if (previewCamera != null && previewRawImage != null)
        {
            if (previewRenderTexture == null)
            {
                previewRenderTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
                previewRenderTexture.Create();
            }
            previewCamera.targetTexture = previewRenderTexture;
            previewRawImage.texture = previewRenderTexture;
        }
    }

    private void Start()
    {
        OpenRoleSelection();
        SelectRolePreview(PlayerRole.Blind);
    }

    private void Update()
    {
        UpdateRoleAvailabilityUI();
        UpdateHostButtonVisibility();
        RotateActivePreviewModel();
    }

    private void RotateActivePreviewModel()
    {
        GameObject activeModel = GetActivePreviewModel();
        if (activeModel != null)
        {
            activeModel.transform.Rotate(0f, 30f * Time.deltaTime, 0f, Space.World);
        }
    }

    private GameObject GetActivePreviewModel()
    {
        if (previewBlindModel != null && previewBlindModel.activeSelf) return previewBlindModel;
        if (previewDeafModel != null && previewDeafModel.activeSelf) return previewDeafModel;
        if (previewMuteModel != null && previewMuteModel.activeSelf) return previewMuteModel;
        return null;
    }

    public void SelectRolePreview(PlayerRole role)
    {
        currentHighlightedRole = role;

        if (previewBlindModel != null) previewBlindModel.SetActive(role == PlayerRole.Blind);
        if (previewDeafModel != null) previewDeafModel.SetActive(role == PlayerRole.Deaf);
        if (previewMuteModel != null) previewMuteModel.SetActive(role == PlayerRole.Mute);

        if (roleTitleText != null)
        {
            roleTitleText.text = $"{role.ToString().ToUpper()} ROLE";
        }

        if (roleDescriptionText != null)
        {
            switch (role)
            {
                case PlayerRole.Blind:
                    roleDescriptionText.text = "BLIND ROLE:\n- Screen is dark, relies on vibration & visual pings.\n- High movement focus.\n- Works with Deaf and Mute teammates.";
                    break;
                case PlayerRole.Deaf:
                    roleDescriptionText.text = "DEAF ROLE:\n- Cannot hear voice chat.\n- Relies on visual signals and spatial navigation.\n- Key team communicator.";
                    break;
                case PlayerRole.Mute:
                    roleDescriptionText.text = "MUTE ROLE:\n- Cannot speak in voice chat.\n- First-person view with ping laser & signal controls.\n- Essential room coordinator.";
                    break;
            }
        }

        if (confirmRoleButton != null)
        {
            bool isTaken = RoleManager.Instance != null && RoleManager.Instance.IsRoleTaken(role);
            PlayerRef localPlayer = GetLocalPlayerRef();
            PlayerRef owner = RoleManager.Instance != null ? RoleManager.Instance.GetRoleOwner(role) : PlayerRef.None;

            confirmRoleButton.interactable = !isTaken || owner == localPlayer;
        }

        if (previewCamera != null)
        {
            previewCamera.Render();
        }
    }

    public void ConfirmRoleSelection()
    {
        NetworkRunner runner = GetActiveRunner();
        if (runner == null || RoleManager.Instance == null)
        {
            Debug.LogWarning("NetworkRunner or RoleManager not ready.");
            return;
        }

        RoleManager.Instance.RPC_RequestRole(runner.LocalPlayer, currentHighlightedRole);
        hasPickedRole = true;

        if (selectionPanel != null) selectionPanel.SetActive(false);
        if (bottomHUDPanel != null) bottomHUDPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
    }

    public void OpenRoleSelection()
    {
        hasPickedRole = false;
        if (selectionPanel != null) selectionPanel.SetActive(true);
        if (bottomHUDPanel != null) bottomHUDPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
    }

    private void UpdateRoleAvailabilityUI()
    {
        if (RoleManager.Instance == null || !RoleManager.Instance.IsSpawned) return;

        PlayerRef localPlayer = GetLocalPlayerRef();

        UpdateRoleButtonState(PlayerRole.Blind, blindButton, blindStatusText, RoleManager.Instance.GetRoleOwner(PlayerRole.Blind), localPlayer);
        UpdateRoleButtonState(PlayerRole.Deaf, deafButton, deafStatusText, RoleManager.Instance.GetRoleOwner(PlayerRole.Deaf), localPlayer);
        UpdateRoleButtonState(PlayerRole.Mute, muteButton, muteStatusText, RoleManager.Instance.GetRoleOwner(PlayerRole.Mute), localPlayer);
    }

    private void UpdateRoleButtonState(PlayerRole role, Button button, TextMeshProUGUI statusText, PlayerRef owner, PlayerRef localPlayer)
    {
        if (button == null) return;

        bool isTaken = RoleManager.Instance != null && RoleManager.Instance.IsRoleTaken(role);

        if (!isTaken)
        {
            button.interactable = true;
            if (statusText != null) statusText.text = $"{role} (Available)";
        }
        else if (owner == localPlayer)
        {
            button.interactable = true;
            if (statusText != null) statusText.text = $"{role} (Your Role)";
        }
        else
        {
            button.interactable = false;
            if (statusText != null) statusText.text = $"{role} (TAKEN)";
        }
    }

    private void UpdateHostButtonVisibility()
    {
        NetworkRunner runner = GetActiveRunner();
        bool isHost = runner != null && runner.IsServer;

        if (startLevelButton != null)
        {
            startLevelButton.gameObject.SetActive(isHost);
        }

        if (statusMessageText != null)
        {
            if (hasPickedRole)
            {
                statusMessageText.text = isHost
                    ? "You picked a role! You can walk around the room. Click 'Start Level 1' when ready."
                    : "You picked a role! Walk around the room while waiting for host to start.";
            }
            else
            {
                statusMessageText.text = "Select your role on the right panel to enter the lobby room.";
            }
        }
    }

    private void OnStartLevelClicked()
    {
        NetworkRunner runner = GetActiveRunner();
        if (runner != null && runner.IsServer)
        {
            Debug.Log("Host starting Level 1...");
            runner.LoadScene(SceneRef.FromIndex(2));
        }
    }

    private NetworkRunner GetActiveRunner()
    {
        return NetworkRunner.Instances.Count > 0 ? NetworkRunner.Instances[0] : null;
    }

    private PlayerRef GetLocalPlayerRef()
    {
        NetworkRunner runner = GetActiveRunner();
        return runner != null ? runner.LocalPlayer : PlayerRef.None;
    }

    private void OnDestroy()
    {
        if (previewCamera != null)
        {
            previewCamera.targetTexture = null;
        }

        if (previewRenderTexture != null)
        {
            if (previewRenderTexture.IsCreated())
            {
                previewRenderTexture.Release();
            }
            DestroyImmediate(previewRenderTexture);
            previewRenderTexture = null;
        }
    }
}
