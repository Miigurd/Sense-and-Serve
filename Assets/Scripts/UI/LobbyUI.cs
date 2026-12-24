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
    private bool editing;
    private PlayerRole? pending;
    private float deadline;
    private RenderTexture previewRenderTexture;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        if (!Application.isBatchMode) EnsurePreviewSetup();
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
        if (AutoKicker.Active) CreateSessionBar(AutoKicker.Active);
        ShowSelection(true);
        SelectRolePreview(PlayerRole.Blind);
    }

    private void Update()
    {
        UpdateRoster();
        RotateActivePreviewModel();
    }

    private void CreateSessionBar(AutoKicker session)
    {
        var bar = new GameObject("SessionBar", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = bar.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        var scaler = bar.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;
        TextMeshProUGUI AddControl(string name, string label, float x, float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(bar.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(width, 44);
            rect.anchoredPosition = new Vector2(x, -26);
            go.GetComponent<Image>().color = new Color(0.21f, 0.11f, 0.07f, 0.96f);
            var text = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(rect, false);
            text.rectTransform.sizeDelta = rect.sizeDelta;
            if (roleTitleText) text.font = roleTitleText.font;
            text.fontSize = 19;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1, 0.91f, 0.72f);
            text.text = label;
            return text;
        }
        var copy = AddControl("CopyInvite", "Copy invite   " + session.Invite, -80, 384);
        copy.GetComponentInParent<Button>().onClick.AddListener(() =>
        {
            GUIUtility.systemCopyBuffer = session.Invite;
            copy.text = "Copied   " + session.Invite;
        });
        var leave = AddControl("LeaveRoom", "Leave room", 196, 152);
        leave.GetComponentInParent<Button>().onClick.AddListener(session.Leave);
        if (!string.IsNullOrEmpty(session.Notice))
        {
            var notice = AddControl("CrewNotice", session.Notice, 0, 545);
            ((RectTransform)notice.transform.parent).anchoredPosition = new Vector2(0, -74);
            Destroy(notice.transform.parent.gameObject, 10f);
        }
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
        if (pending.HasValue) return;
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

        if (!Application.isBatchMode && previewCamera != null)
        {
            previewCamera.Render();
        }
    }

    public void ConfirmRoleSelection()
    {
        var manager = RoleManager.Instance;
        if (!manager || !manager.InLobby || pending.HasValue) return;
        var local = manager.Runner.LocalPlayer;
        if (!manager.Roster.CanClaim(local, currentHighlightedRole))
        {
            ShowRetry();
            return;
        }
        pending = currentHighlightedRole;
        deadline = Time.unscaledTime + 10f;
        if (confirmRoleButton) confirmRoleButton.interactable = false;
        manager.RPC_RequestRole(currentHighlightedRole);
    }

    public void RoleRejected(PlayerRole role)
    {
        if (pending == role) ShowRetry();
    }

    private void ShowRetry()
    {
        pending = null;
        if (roleTitleText) roleTitleText.text = "Role unavailable. Choose again.";
    }

    public void OpenRoleSelection()
    {
        editing = true;
        ShowSelection(true);
    }

    private void ShowSelection(bool selecting)
    {
        if (selectionPanel) selectionPanel.SetActive(selecting);
        if (bottomHUDPanel) bottomHUDPanel.SetActive(!selecting);
        Cursor.lockState = CursorLockMode.None;
    }

    private void UpdateRoster()
    {
        var manager = RoleManager.Instance;
        if (!manager || !manager.InLobby)
        {
            if (confirmRoleButton) confirmRoleButton.interactable = false;
            if (startLevelButton) startLevelButton.interactable = false;
            return;
        }

        var local = manager.Runner.LocalPlayer;
        var crew = manager.Roster;
        var owned = manager.GetPlayerRole(local);
        // The replicated role is the acknowledgment, including after lobby re-entry.
        if (pending.HasValue)
        {
            if (owned == pending)
            {
                pending = null;
                editing = false;
            }
            else if (Time.unscaledTime >= deadline) ShowRetry();
        }
        bool selecting = editing || !owned.HasValue;
        if (selectionPanel && selectionPanel.activeSelf != selecting) ShowSelection(selecting);
        UpdateRoleButtonState(PlayerRole.Blind, blindButton, blindStatusText, crew.Owner(PlayerRole.Blind), local);
        UpdateRoleButtonState(PlayerRole.Deaf, deafButton, deafStatusText, crew.Owner(PlayerRole.Deaf), local);
        UpdateRoleButtonState(PlayerRole.Mute, muteButton, muteStatusText, crew.Owner(PlayerRole.Mute), local);
        if (confirmRoleButton)
            confirmRoleButton.interactable = !pending.HasValue && crew.CanClaim(local, currentHighlightedRole);

        bool host = manager.HasStateAuthority && manager.Runner.IsServer;
        if (startLevelButton)
        {
            startLevelButton.gameObject.SetActive(host);
            startLevelButton.interactable = host && crew.Ready && !selecting;
        }
        if (statusMessageText)
            statusMessageText.text = crew.Ready
                ? (host ? "Crew ready. Start Level 1." : "Crew ready. Waiting for the host.")
                : $"Roles confirmed {crew.Claimed}/3. Waiting for the full crew.";
    }

    private void UpdateRoleButtonState(PlayerRole role, Button button, TextMeshProUGUI statusText, PlayerRef owner, PlayerRef localPlayer)
    {
        if (button == null) return;

        bool isTaken = owner != PlayerRef.None;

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

    private void OnStartLevelClicked()
    {
        if (!editing && !pending.HasValue && RoleManager.Instance) RoleManager.Instance.TryStartLevel();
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
