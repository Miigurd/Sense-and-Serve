using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ManagerMonitorUI : MonoBehaviour
{
    public static ManagerMonitorUI Instance { get; private set; }

    [Header("Panels & Animation")]
    public RectTransform monitorPanel;
    public RectTransform pullUpHandle;
    public TextMeshProUGUI handleText;
    public Button handleButton;
    public Button closeButton;

    [Header("Tab Navigation")]
    public Button waiterTabButton;
    public Button chefTabButton;
    public GameObject waiterPanelView;
    public GameObject chefPanelView;
    public Image waiterTabHighlight;
    public Image chefTabHighlight;

    [Header("CCTV Visual Details")]
    public TextMeshProUGUI cctvHeaderLabel;
    public TextMeshProUGUI cctvSubLabel;
    public TextMeshProUGUI broadcastToastLabel;

    [Header("Waiter Dispatch References")]
    public Button orderWindowButton;
    public TextMeshProUGUI orderWindowStatusText;
    public Button servingWindowButton;
    public TextMeshProUGUI servingWindowStatusText;
    public Transform tablesContainer;
    public ScrollRect tablesScrollRect;

    [Header("Chef Signal References")]
    public Transform dishesContainer;
    public ScrollRect dishesScrollRect;

    [Header("Sliding Configuration")]
    public float hiddenY = -850f;
    public float shownY = 0f;
    public float slideSpeed = 16f;

    public bool isOpen = false;
    public static bool BlocksWorld => Instance && Instance.isOpen;
    public bool FloorView { get; private set; }

    public void ShowFloor(bool show)
    {
        if (!show && currentModalTable) CloseOrderDesignationModal();
        FloorView = show;
        if (monitorPanel) monitorPanel.gameObject.SetActive(show);
        if (pullUpHandle) pullUpHandle.gameObject.SetActive(!isOpen);
    }
    private float currentY = -850f;
    private int currentTab = 0; // 0 = Waiter, 1 = Chef
    private float toastTimer = 0f;

    [Header("Order Designation Modal")]
    public GameObject designationModalRoot;
    public TextMeshProUGUI modalTitleText;
    public Transform modalDishesContainer;
    public Button modalCloseButton;
    public Button modalClearButton;

    private Table currentModalTable;
    private Customer modalGuest;
    private int modalRevision;

    private bool ModalCurrent() => currentModalTable && (!Application.isPlaying ||
        (modalGuest && modalGuest.Object && modalGuest.Object.IsValid &&
         currentModalTable.currentOccupant == modalGuest && modalGuest.Open &&
         modalGuest.Revision == modalRevision));
    private int currentModalTableNum;

    // Cache of table cards in the Waiter view
    private class TableCardRef
    {
        public Table table;
        public int tableNum;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI statusText;
        public Button designateButton;
        public TextMeshProUGUI designateText;
        public Button pingButton;
    }
    private readonly List<TableCardRef> tableCardRefs = new List<TableCardRef>();

    // Recipe color palette for chef signaling
    public static readonly Dictionary<string, Color> RecipeColors = new Dictionary<string, Color>()
    {
        { "Beef Tapa", new Color(1.0f, 0.22f, 0.22f) },      // Red
        { "Lumpia", new Color(1.0f, 0.78f, 0.15f) },         // Gold / Amber
        { "Tocino", new Color(1.0f, 0.40f, 0.60f) },         // Coral / Rose Pink
        { "Chicken Adobo", new Color(0.12f, 0.88f, 0.45f) },  // Emerald Green
        { "Pancit", new Color(0.15f, 0.75f, 1.0f) },         // Cyan / Electric Blue
        { "Pork Sinigang", new Color(0.75f, 0.35f, 1.0f) }   // Royal Violet / Purple
    };

    public static readonly Dictionary<string, string> ColorNames = new Dictionary<string, string>()
    {
        { "Beef Tapa", "RED" },
        { "Lumpia", "GOLD" },
        { "Tocino", "CORAL" },
        { "Chicken Adobo", "GREEN" },
        { "Pancit", "CYAN" },
        { "Pork Sinigang", "PURPLE" }
    };

    private static TMP_FontAsset _bistroBold;
    public static TMP_FontAsset BistroBold
    {
        get
        {
            if (_bistroBold == null)
                _bistroBold = Resources.Load<TMP_FontAsset>("Fonts & Materials/SenseAndServe-Bistro-Bold SDF");
            return _bistroBold;
        }
    }

    private static TMP_FontAsset _bistroMed;
    public static TMP_FontAsset BistroMedium
    {
        get
        {
            if (_bistroMed == null)
                _bistroMed = Resources.Load<TMP_FontAsset>("Fonts & Materials/SenseAndServe-Bistro-Medium SDF");
            return _bistroMed;
        }
    }

    public static void DisableButtonNavigation(Selectable btn)
    {
        if (btn != null)
        {
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
        }
    }

    public static void ClearUISelection()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void Awake()
    {
        Instance = this;
        currentY = hiddenY;
        if (monitorPanel != null)
        {
            monitorPanel.anchoredPosition = new Vector2(0f, hiddenY);
        }

        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.sendNavigationEvents = false;
        }
        DisableButtonNavigation(handleButton);
        DisableButtonNavigation(closeButton);
        DisableButtonNavigation(waiterTabButton);
        DisableButtonNavigation(chefTabButton);
        DisableButtonNavigation(orderWindowButton);
        DisableButtonNavigation(servingWindowButton);

        if (handleButton != null) handleButton.onClick.AddListener(ToggleMonitor);
        if (closeButton != null) closeButton.onClick.AddListener(CloseMonitor);
        if (waiterTabButton != null) waiterTabButton.onClick.AddListener(() => SwitchTab(0));
        if (chefTabButton != null) chefTabButton.onClick.AddListener(() => SwitchTab(1));

        if (orderWindowButton != null)
        {
            orderWindowButton.onClick.RemoveAllListeners();
            orderWindowButton.onClick.AddListener(OnOrderWindowClicked);
        }
        if (servingWindowButton != null)
        {
            servingWindowButton.onClick.RemoveAllListeners();
            servingWindowButton.onClick.AddListener(OnServingWindowClicked);
        }

        HookModalButtonListeners();
    }

    private void Start()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.sendNavigationEvents = false;
        }
        DisableButtonNavigation(handleButton);
        DisableButtonNavigation(closeButton);
        DisableButtonNavigation(waiterTabButton);
        DisableButtonNavigation(chefTabButton);
        DisableButtonNavigation(orderWindowButton);
        DisableButtonNavigation(servingWindowButton);
        DisableButtonNavigation(modalClearButton);
        DisableButtonNavigation(modalCloseButton);

        if (orderWindowButton != null)
        {
            orderWindowButton.onClick.RemoveAllListeners();
            orderWindowButton.onClick.AddListener(OnOrderWindowClicked);
        }
        if (servingWindowButton != null)
        {
            servingWindowButton.onClick.RemoveAllListeners();
            servingWindowButton.onClick.AddListener(OnServingWindowClicked);
        }

        SwitchTab(0);
        PopulateTables();
        PopulateDishes();
        UpdateHandleText();
        HookModalButtonListeners();
        ClearUISelection();
    }

    public bool IsVisibleToLocalPlayer()
    {
        if (NetworkPlayerController.Local == null) return true; // Editor preview or unassigned
        return NetworkPlayerController.Local.Role == PlayerRole.Mute;
    }

    private void Update()
    {
        bool allowed = GameManager.ActionsAllowed && !PauseMenuUI.IsPaused && IsVisibleToLocalPlayer();
        if (isOpen && !allowed) CloseMonitor();
        if (allowed && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            ToggleMonitor();

        if (pullUpHandle) pullUpHandle.gameObject.SetActive(allowed && !isOpen);
        if (monitorPanel) monitorPanel.gameObject.SetActive(allowed && isOpen && FloorView);
        if (!allowed) return;

        // Animate slide
        float targetY = isOpen ? shownY : hiddenY;
        if (Mathf.Abs(currentY - targetY) > 0.5f)
        {
            currentY = Mathf.Lerp(currentY, targetY, Time.unscaledDeltaTime * slideSpeed);
            if (monitorPanel != null)
            {
                monitorPanel.anchoredPosition = new Vector2(0f, currentY);
            }
        }
        else
        {
            currentY = targetY;
            if (monitorPanel != null)
            {
                monitorPanel.anchoredPosition = new Vector2(0f, currentY);
            }
        }

        // Mouse cursor
        if (isOpen)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        // Periodic live updates while open
        if (isOpen)
        {
            UpdateLiveStatus();
        }

        // Toast timer
        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f && broadcastToastLabel != null)
            {
                broadcastToastLabel.text = "";
            }
        }
    }

    public void UpdateHandleText()
    {
        if (handleText == null) return;
        if (BistroBold != null) handleText.font = BistroBold;
        handleText.text = isOpen ? "FOLD MONITOR [TAB]" : "OPEN MONITOR [TAB]";
        handleText.color = new Color(0.98f, 0.95f, 0.90f);
    }

    public void ToggleMonitor()
    {
        isOpen = !isOpen;
        ShowFloor(false);
        UpdateHandleText();
        if (isOpen)
        {
            if (tablesContainer != null && tablesContainer.childCount == 0) PopulateTables();
            if (dishesContainer != null && dishesContainer.childCount == 0) PopulateDishes();
        }
    }

    public void OpenMonitor()
    {
        isOpen = true;
        UpdateHandleText();
        if (tablesContainer != null && tablesContainer.childCount == 0) PopulateTables();
        if (dishesContainer != null && dishesContainer.childCount == 0) PopulateDishes();
    }

    public void CloseMonitor()
    {
        isOpen = false;
        ShowFloor(false);
        UpdateHandleText();
    }

    public void SwitchTab(int tabIndex)
    {
        currentTab = tabIndex;
        if (waiterPanelView != null) waiterPanelView.SetActive(tabIndex == 0);
        if (chefPanelView != null) chefPanelView.SetActive(tabIndex == 1);

        if (waiterTabHighlight != null) waiterTabHighlight.enabled = (tabIndex == 0);
        if (chefTabHighlight != null) chefTabHighlight.enabled = (tabIndex == 1);

        if (cctvHeaderLabel != null)
        {
            cctvHeaderLabel.text = tabIndex == 0 
                ? "<color=#DC2626>● CAM 01</color>  DINING ROOM & WAITER DISPATCH" 
                : "<color=#059669>● CAM 02</color>  KITCHEN LINE & DEAF CHEF SIGNALS";
        }

        if (cctvSubLabel != null)
        {
            cctvSubLabel.text = tabIndex == 0
                ? "Click any table or the serving window to dispatch audio-visual sonar pings for the Blind Waiter."
                : "Select a dish below to flash its distinct signal color across kitchen ceiling lights for the Deaf Chef.";
        }

        if (tabIndex == 1 && dishesContainer != null && dishesContainer.childCount == 0)
        {
            PopulateDishes();
        }

        if (tabIndex == 0 && tablesScrollRect != null) tablesScrollRect.verticalNormalizedPosition = 1f;
        if (tabIndex == 1 && dishesScrollRect != null) dishesScrollRect.verticalNormalizedPosition = 1f;
    }

    private void UpdateLiveStatus()
    {
        // 1. Order Window & Serving Window (intentionally show NO customer archetypes or orders; Blind Waiter communicates by mouth)
        if (orderWindowStatusText != null)
        {
            orderWindowStatusText.text = "";
        }
        if (servingWindowStatusText != null)
        {
            servingWindowStatusText.text = "";
        }

        // 2. Dining Tables (shows seating occupancy and designated order; does NOT reveal customer archetypes or actual orders)
        for (int i = 0; i < tableCardRefs.Count; i++)
        {
            var card = tableCardRefs[i];
            if (card.table == null) continue;

            var occ = card.table.GetCurrentOccupant();
            bool isSeated = occ != null;
            if (isSeated)
            {
                if (occ.CurrentState == Customer.CustomerState.WaitingForFood || occ.CurrentState == Customer.CustomerState.Eating)
                {
                    card.statusText.text = "<color=#15803D>● Guest Seated</color>";
                }
                else
                {
                    card.statusText.text = "<color=#FBBF24>● Guest Arriving</color>";
                }
            }
            else
            {
                card.statusText.text = "<color=#8C7A6B><i>No guests seated</i></color>";
            }

            if (card.designateButton != null)
            {
                card.designateButton.interactable = true; // Always clickable so manager can designate orders anytime!
                string des = card.table.designatedOrder;

                if (!string.IsNullOrEmpty(des))
                {
                    card.designateText.text = $"<color=#FBBF24><b>ORDER: {des.ToUpper()}</b></color>";
                }
                else
                {
                    card.designateText.text = "<b><color=#F8C88A>+ SET ORDER</color></b>";
                }
            }
        }
    }

    private void OnOrderWindowClicked()
    {
        var orderWindow = Object.FindAnyObjectByType<OrderWindow>();
        Vector3 targetPos = orderWindow != null ? orderWindow.transform.position + Vector3.up * 1.0f : Vector3.zero;

        if (PingSystem.LocalInstance != null)
        {
            PingSystem.LocalInstance.TriggerPing(targetPos);
        }
        else
        {
            var pingSys = Object.FindAnyObjectByType<PingSystem>();
            if (pingSys != null) pingSys.TriggerPing(targetPos);
        }

        ShowToast("<color=#FBBF24>● PINGED ORDER WINDOW</color>");
        ClearUISelection();
    }

    private void OnServingWindowClicked()
    {
        GameObject servingGo = GameObject.Find("ServingTable");
        Vector3 targetPos = Vector3.zero;
        if (servingGo != null)
        {
            targetPos = servingGo.transform.position + Vector3.up * 1.0f;
        }
        else
        {
            // Fallback: search for any Table with "serving" in its name
            var allTables = Object.FindObjectsByType<Table>(FindObjectsSortMode.None);
            foreach (var t in allTables)
            {
                if (t != null && t.gameObject.name.ToLower().Contains("serving"))
                {
                    targetPos = t.transform.position + Vector3.up * 1.0f;
                    break;
                }
            }
        }

        if (PingSystem.LocalInstance != null)
        {
            PingSystem.LocalInstance.TriggerPing(targetPos);
        }
        else
        {
            var pingSys = Object.FindAnyObjectByType<PingSystem>();
            if (pingSys != null) pingSys.TriggerPing(targetPos);
        }

        ShowToast("<color=#FBBF24>● PINGED SERVING WINDOW</color>");
        ClearUISelection();
    }

    private void OnTablePingClicked(Table table, int tableNum)
    {
        if (table == null) return;
        Vector3 targetPos = table.transform.position + Vector3.up * 0.9f;

        if (PingSystem.LocalInstance != null)
        {
            PingSystem.LocalInstance.TriggerPing(targetPos);
        }
        else
        {
            var pingSys = Object.FindAnyObjectByType<PingSystem>();
            if (pingSys != null) pingSys.TriggerPing(targetPos);
        }

        ShowToast($"<color=#60A5FA>● PINGED TABLE {tableNum}</color>");
        ClearUISelection();
    }

    public void BroadcastDishSignal(string recipeName, Color color)
    {
        string colorName = ColorNames.ContainsKey(recipeName) ? ColorNames[recipeName] : "SIGNAL";
        string hex = ColorUtility.ToHtmlStringRGB(color);

        if (PingSystem.LocalInstance != null)
        {
            PingSystem.LocalInstance.BroadcastSignal(color);
        }
        else
        {
            var pingSys = Object.FindAnyObjectByType<PingSystem>();
            if (pingSys != null) pingSys.BroadcastSignal(color);
            else if (SignalReceiver.Instance != null) SignalReceiver.Instance.FlashLight(color);
        }

        ShowToast($"<color=#{hex}>● FLASHED {colorName}: {recipeName.ToUpper()}</color>");
        ClearUISelection();
    }

    public void ShowToast(string message)
    {
        if (broadcastToastLabel != null)
        {
            broadcastToastLabel.text = message;
        }
        toastTimer = 2.5f;
    }

    public void PopulateTables()
    {
        tableCardRefs.Clear();
        if (tablesContainer == null) return;

        // Clear previous children
        for (int i = tablesContainer.childCount - 1; i >= 0; i--)
        {
            var child = tablesContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        // Query only customer dining tables (tables with a customer seat or named DiningTable)
        var allTables = Object.FindObjectsByType<Table>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var diningTables = new List<Table>();
        foreach (var t in allTables)
        {
            if (t.seatPosition != null || t.gameObject.name.Contains("DiningTable"))
            {
                diningTables.Add(t);
            }
        }
        diningTables.Sort((a, b) => string.Compare(a.gameObject.name, b.gameObject.name));

        int tableIdx = 1;
        foreach (var t in diningTables)
        {
            int num = tableIdx++;
            var card = CreateTableCard(tablesContainer, t, num);
            tableCardRefs.Add(card);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(tablesContainer as RectTransform);
        if (tablesScrollRect != null) tablesScrollRect.verticalNormalizedPosition = 1f;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) SetLayerRecursively(tablesContainer.gameObject, uiLayer);
    }

    private TableCardRef CreateTableCard(Transform parent, Table table, int num)
    {
        GameObject cardGo = new GameObject($"TableCard_{num}", typeof(RectTransform), typeof(Image));
        cardGo.transform.SetParent(parent, false);

        var img = cardGo.GetComponent<Image>();
        img.sprite = Resources.Load<Sprite>("CustomUI/Panel_Board_Small");
        if (img.sprite != null)
        {
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.16f, 0.12f, 0.09f, 0.95f);
        }

        var rt = cardGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(245f, 195f);

        // Header: Table Number
        GameObject headerStripGo = new GameObject("HeaderStrip", typeof(RectTransform));
        headerStripGo.transform.SetParent(cardGo.transform, false);
        var hsRt = headerStripGo.GetComponent<RectTransform>();
        hsRt.anchorMin = new Vector2(0f, 0f);
        hsRt.anchorMax = new Vector2(1f, 0f);
        hsRt.offsetMin = new Vector2(32f, 138f);
        hsRt.offsetMax = new Vector2(-32f, 162f);

        GameObject titleGo = new GameObject("TableName", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(headerStripGo.transform, false);
        var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
        titleTmp.font = BistroBold;
        titleTmp.text = $"TABLE {num}";
        titleTmp.fontSize = 15;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(0.12f, 0.09f, 0.06f);
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = Vector2.zero;
        titleRt.anchorMax = Vector2.one;
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;

        // Subtitle: Status info
        GameObject statusGo = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
        statusGo.transform.SetParent(cardGo.transform, false);
        var statusTmp = statusGo.GetComponent<TextMeshProUGUI>();
        statusTmp.font = BistroMedium;
        statusTmp.text = "<color=#8C7A6B><i>No guests seated</i></color>";
        statusTmp.fontSize = 12;
        statusTmp.alignment = TextAlignmentOptions.Center;
        statusTmp.color = new Color(0.28f, 0.22f, 0.16f);
        statusTmp.textWrappingMode = TextWrappingModes.Normal;
        var statusRt = statusGo.GetComponent<RectTransform>();
        statusRt.anchorMin = new Vector2(0f, 0f);
        statusRt.anchorMax = new Vector2(1f, 0f);
        statusRt.offsetMin = new Vector2(32f, 116f);
        statusRt.offsetMax = new Vector2(-32f, 134f);

        // Designate Order Button (Opens Order Designation Modal)
        GameObject desBtnGo = new GameObject("DesignateButton", typeof(RectTransform), typeof(Image), typeof(Button));
        desBtnGo.transform.SetParent(cardGo.transform, false);
        var desBtnImg = desBtnGo.GetComponent<Image>();
        desBtnImg.sprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        if (desBtnImg.sprite != null) desBtnImg.type = Image.Type.Sliced;
        desBtnImg.color = Color.white;

        var desBtn = desBtnGo.GetComponent<Button>();
        DisableButtonNavigation(desBtn);
        desBtn.transition = Selectable.Transition.SpriteSwap;
        var desSs = desBtn.spriteState;
        desSs.pressedSprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Pressed");
        desSs.highlightedSprite = desSs.pressedSprite;
        desBtn.spriteState = desSs;
        desBtn.onClick.AddListener(() => {
            ClearUISelection();
            OpenOrderDesignationModal(table, num);
        });

        var desBtnRt = desBtnGo.GetComponent<RectTransform>();
        desBtnRt.anchorMin = new Vector2(0f, 0f);
        desBtnRt.anchorMax = new Vector2(1f, 0f);
        desBtnRt.offsetMin = new Vector2(34f, 78f);
        desBtnRt.offsetMax = new Vector2(-34f, 110f);

        GameObject desTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        desTxtGo.transform.SetParent(desBtnGo.transform, false);
        var desTxt = desTxtGo.GetComponent<TextMeshProUGUI>();
        desTxt.font = BistroBold;
        desTxt.text = "<b><color=#F8C88A>+ SET ORDER</color></b>";
        desTxt.fontSize = 11;
        desTxt.fontStyle = FontStyles.Bold;
        desTxt.alignment = TextAlignmentOptions.Center;
        desTxt.color = new Color(0.98f, 0.95f, 0.90f);
        var desTxtRt = desTxtGo.GetComponent<RectTransform>();
        desTxtRt.anchorMin = Vector2.zero;
        desTxtRt.anchorMax = Vector2.one;
        desTxtRt.offsetMin = Vector2.zero;
        desTxtRt.offsetMax = Vector2.zero;

        // Ping Button
        GameObject btnGo = new GameObject("PingButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(cardGo.transform, false);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.sprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        if (btnImg.sprite != null) btnImg.type = Image.Type.Sliced;
        btnImg.color = Color.white;

        var btn = btnGo.GetComponent<Button>();
        DisableButtonNavigation(btn);
        var ss = btn.spriteState;
        ss.pressedSprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Pressed");
        ss.highlightedSprite = ss.pressedSprite;
        btn.spriteState = ss;
        btn.transition = Selectable.Transition.SpriteSwap;
        btn.onClick.AddListener(() => OnTablePingClicked(table, num));

        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0f, 0f);
        btnRt.anchorMax = new Vector2(1f, 0f);
        btnRt.offsetMin = new Vector2(34f, 38f);
        btnRt.offsetMax = new Vector2(-34f, 70f);

        GameObject btnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTxtGo.transform.SetParent(btnGo.transform, false);
        var btnTxt = btnTxtGo.GetComponent<TextMeshProUGUI>();
        btnTxt.font = BistroBold;
        btnTxt.text = "PING WAITER";
        btnTxt.fontSize = 11;
        btnTxt.fontStyle = FontStyles.Bold;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = new Color(0.98f, 0.95f, 0.90f);
        var btnTxtRt = btnTxtGo.GetComponent<RectTransform>();
        btnTxtRt.anchorMin = Vector2.zero;
        btnTxtRt.anchorMax = Vector2.one;
        btnTxtRt.offsetMin = Vector2.zero;
        btnTxtRt.offsetMax = Vector2.zero;

        return new TableCardRef
        {
            table = table,
            tableNum = num,
            nameText = titleTmp,
            statusText = statusTmp,
            designateButton = desBtn,
            designateText = desTxt,
            pingButton = btn
        };
    }

    public void OpenOrderDesignationModal(Table table, int tableNum)
    {
        // The editor can preview the menu before a runner or guests exist.
        if (Application.isPlaying)
        {
            modalGuest = table.currentOccupant;
            if (!modalGuest || !modalGuest.Object || !modalGuest.Object.IsValid || !modalGuest.Open)
            {
                ShowToast("Select an active ticket first");
                return;
            }
            modalRevision = modalGuest.Revision;
        }
        currentModalTable = table;
        currentModalTableNum = tableNum;

        if (designationModalRoot == null)
        {
            BuildDesignationModal();
        }

        HookModalButtonListeners();

        if (modalTitleText != null)
        {
            modalTitleText.text = $"<b>DESIGNATE ORDER - TABLE {tableNum}</b>";
        }

        PopulateModalDishes();
        if (designationModalRoot != null) designationModalRoot.SetActive(true);
    }

    public void HookModalButtonListeners()
    {
        if (designationModalRoot == null && monitorPanel != null)
        {
            var existing = monitorPanel.Find("OrderDesignationModal");
            if (existing != null) designationModalRoot = existing.gameObject;
        }

        if (designationModalRoot != null)
        {
            var bgBtn = designationModalRoot.GetComponent<Button>();
            if (bgBtn != null)
            {
                bgBtn.onClick.RemoveAllListeners();
                bgBtn.onClick.AddListener(CloseOrderDesignationModal);
            }

            if (modalCloseButton == null)
            {
                var cancelTr = designationModalRoot.transform.Find("DialogBoard/CancelButton");
                if (cancelTr != null) modalCloseButton = cancelTr.GetComponent<Button>();
            }

            if (modalClearButton == null)
            {
                var clearTr = designationModalRoot.transform.Find("DialogBoard/ClearButton");
                if (clearTr != null) modalClearButton = clearTr.GetComponent<Button>();
            }

            if (modalTitleText == null)
            {
                var titleTr = designationModalRoot.transform.Find("DialogBoard/Title");
                if (titleTr != null) modalTitleText = titleTr.GetComponent<TextMeshProUGUI>();
            }

            if (modalDishesContainer == null)
            {
                var gridTr = designationModalRoot.transform.Find("DialogBoard/DishesGrid");
                if (gridTr != null) modalDishesContainer = gridTr;
            }
        }

        if (modalClearButton != null)
        {
            modalClearButton.onClick.RemoveAllListeners();
            modalClearButton.onClick.AddListener(OnClearModalOrder);
            var cbTxt = modalClearButton.GetComponentInChildren<TextMeshProUGUI>();
            if (cbTxt != null) cbTxt.raycastTarget = false;
        }

        if (modalCloseButton != null)
        {
            modalCloseButton.onClick.RemoveAllListeners();
            modalCloseButton.onClick.AddListener(CloseOrderDesignationModal);
            var cancelTxt = modalCloseButton.GetComponentInChildren<TextMeshProUGUI>();
            if (cancelTxt != null) cancelTxt.raycastTarget = false;
        }
    }

    public void CloseOrderDesignationModal()
    {
        if (designationModalRoot != null) designationModalRoot.SetActive(false);
        currentModalTable = null;
    }

    public void OnSelectModalDish(string dishName)
    {
        if (ModalCurrent())
        {
            currentModalTable.DesignateOrder(dishName);
            ShowToast($"<color=#10B981>● TABLE {currentModalTableNum}: DESIGNATED {dishName.ToUpper()}</color>");
        }
        CloseOrderDesignationModal();
    }

    public void OnClearModalOrder()
    {
        if (ModalCurrent())
        {
            currentModalTable.DesignateOrder("");
            ShowToast($"<color=#F59E0B>● TABLE {currentModalTableNum}: ORDER CLEARED</color>");
        }
        CloseOrderDesignationModal();
    }

    public void BuildDesignationModal()
    {
        if (monitorPanel == null) return;

        // Check if existing
        var existing = monitorPanel.Find("OrderDesignationModal");
        if (existing != null)
        {
            if (!Application.isPlaying)
            {
                DestroyImmediate(existing.gameObject);
            }
            else
            {
                designationModalRoot = existing.gameObject;
                return;
            }
        }

        // Modal Root (fills monitor panel, acts as raycast blocker)
        GameObject modalRootGo = new GameObject("OrderDesignationModal", typeof(RectTransform), typeof(Image));
        modalRootGo.transform.SetParent(monitorPanel, false);
        var mrImg = modalRootGo.GetComponent<Image>();
        mrImg.color = new Color(0f, 0f, 0f, 0.65f); // semi-transparent backdrop
        var mrRt = modalRootGo.GetComponent<RectTransform>();
        mrRt.anchorMin = Vector2.zero;
        mrRt.anchorMax = Vector2.one;
        mrRt.offsetMin = Vector2.zero;
        mrRt.offsetMax = Vector2.zero;

        // Clicking backdrop closes modal
        var bgBtn = modalRootGo.AddComponent<Button>();
        bgBtn.transition = Selectable.Transition.None;
        bgBtn.onClick.AddListener(CloseOrderDesignationModal);

        // Centered Dialog Board
        GameObject dialogGo = new GameObject("DialogBoard", typeof(RectTransform), typeof(Image));
        dialogGo.transform.SetParent(modalRootGo.transform, false);
        var dImg = dialogGo.GetComponent<Image>();
        dImg.sprite = Resources.Load<Sprite>("CustomUI/Panel_Board_Small");
        if (dImg.sprite != null) dImg.type = Image.Type.Sliced;
        dImg.color = Color.white;

        var dRt = dialogGo.GetComponent<RectTransform>();
        dRt.anchorMin = new Vector2(0.5f, 0.5f);
        dRt.anchorMax = new Vector2(0.5f, 0.5f);
        dRt.pivot = new Vector2(0.5f, 0.5f);
        dRt.anchoredPosition = Vector2.zero;
        dRt.sizeDelta = new Vector2(520f, 390f);

        // Title
        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(dialogGo.transform, false);
        var tTmp = titleGo.GetComponent<TextMeshProUGUI>();
        tTmp.font = BistroBold;
        tTmp.fontSize = 16;
        tTmp.fontStyle = FontStyles.Bold;
        tTmp.alignment = TextAlignmentOptions.Center;
        tTmp.color = new Color(0.12f, 0.09f, 0.06f);
        var tRt = titleGo.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -36f);
        tRt.sizeDelta = new Vector2(-70f, 26f);
        modalTitleText = tTmp;

        // Subtitle
        GameObject subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGo.transform.SetParent(dialogGo.transform, false);
        var sTmp = subGo.GetComponent<TextMeshProUGUI>();
        sTmp.font = BistroMedium;
        sTmp.fontSize = 12;
        sTmp.alignment = TextAlignmentOptions.Center;
        sTmp.color = new Color(0.35f, 0.28f, 0.20f);
        sTmp.text = "Select dish communicated verbally by Blind Waiter:";
        var sRt = subGo.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(0.5f, 1f);
        sRt.anchoredPosition = new Vector2(0f, -66f);
        sRt.sizeDelta = new Vector2(-70f, 20f);

        // Dishes Grid Container
        GameObject gridGo = new GameObject("DishesGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(dialogGo.transform, false);
        var grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(212f, 42f);
        grid.spacing = new Vector2(14f, 10f);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;

        var gRt = gridGo.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0f, 0f);
        gRt.anchorMax = new Vector2(1f, 1f);
        gRt.offsetMin = new Vector2(36f, 88f);
        gRt.offsetMax = new Vector2(-36f, -92f);
        modalDishesContainer = gridGo.transform;

        // Bottom Actions: Clear Order & Cancel Buttons
        GameObject clearBtnGo = new GameObject("ClearButton", typeof(RectTransform), typeof(Image), typeof(Button));
        clearBtnGo.transform.SetParent(dialogGo.transform, false);
        var cbImg = clearBtnGo.GetComponent<Image>();
        cbImg.sprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        if (cbImg.sprite != null) cbImg.type = Image.Type.Sliced;
        var cbBtn = clearBtnGo.GetComponent<Button>();
        DisableButtonNavigation(cbBtn);
        cbBtn.onClick.AddListener(OnClearModalOrder);
        var cbRt = clearBtnGo.GetComponent<RectTransform>();
        cbRt.anchorMin = new Vector2(0.5f, 0f);
        cbRt.anchorMax = new Vector2(0.5f, 0f);
        cbRt.pivot = new Vector2(0.5f, 0f);
        cbRt.anchoredPosition = new Vector2(-85f, 38f);
        cbRt.sizeDelta = new Vector2(145f, 36f);

        GameObject cbTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        cbTxtGo.transform.SetParent(clearBtnGo.transform, false);
        var cbTxt = cbTxtGo.GetComponent<TextMeshProUGUI>();
        cbTxt.font = BistroBold;
        cbTxt.text = "CLEAR ORDER";
        cbTxt.fontSize = 11;
        cbTxt.alignment = TextAlignmentOptions.Center;
        cbTxt.color = new Color(0.98f, 0.85f, 0.85f);
        cbTxt.raycastTarget = false;
        var cbTxtRt = cbTxtGo.GetComponent<RectTransform>();
        cbTxtRt.anchorMin = Vector2.zero;
        cbTxtRt.anchorMax = Vector2.one;
        cbTxtRt.offsetMin = Vector2.zero;
        cbTxtRt.offsetMax = Vector2.zero;

        GameObject cancelBtnGo = new GameObject("CancelButton", typeof(RectTransform), typeof(Image), typeof(Button));
        cancelBtnGo.transform.SetParent(dialogGo.transform, false);
        var cancelImg = cancelBtnGo.GetComponent<Image>();
        cancelImg.sprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        if (cancelImg.sprite != null) cancelImg.type = Image.Type.Sliced;
        var cancelBtn = cancelBtnGo.GetComponent<Button>();
        DisableButtonNavigation(cancelBtn);
        cancelBtn.onClick.AddListener(CloseOrderDesignationModal);
        var cancelRt = cancelBtnGo.GetComponent<RectTransform>();
        cancelRt.anchorMin = new Vector2(0.5f, 0f);
        cancelRt.anchorMax = new Vector2(0.5f, 0f);
        cancelRt.pivot = new Vector2(0.5f, 0f);
        cancelRt.anchoredPosition = new Vector2(85f, 38f);
        cancelRt.sizeDelta = new Vector2(145f, 36f);

        GameObject cancelTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        cancelTxtGo.transform.SetParent(cancelBtnGo.transform, false);
        var cancelTxt = cancelTxtGo.GetComponent<TextMeshProUGUI>();
        cancelTxt.font = BistroBold;
        cancelTxt.text = "CANCEL";
        cancelTxt.fontSize = 11;
        cancelTxt.alignment = TextAlignmentOptions.Center;
        cancelTxt.color = Color.white;
        cancelTxt.raycastTarget = false;
        var cancelTxtRt = cancelTxtGo.GetComponent<RectTransform>();
        cancelTxtRt.anchorMin = Vector2.zero;
        cancelTxtRt.anchorMax = Vector2.one;
        cancelTxtRt.offsetMin = Vector2.zero;
        cancelTxtRt.offsetMax = Vector2.zero;

        designationModalRoot = modalRootGo;
        modalCloseButton = cancelBtn;
        modalClearButton = cbBtn;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) SetLayerRecursively(modalRootGo, uiLayer);
        modalRootGo.SetActive(false);
    }

    private void PopulateModalDishes()
    {
        if (modalDishesContainer == null) return;

        for (int i = modalDishesContainer.childCount - 1; i >= 0; i--)
        {
            var child = modalDishesContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        string scName = SceneManager.GetActiveScene().name;
        int level = 1;
        if (scName.Contains("Level3")) level = 3;
        else if (scName.Contains("Level2")) level = 2;
        else
        {
            try
            {
                if (GameManager.Instance != null && GameManager.Instance.Object != null && GameManager.Instance.Object.IsValid && GameManager.Instance.currentLevel > 0)
                {
                    level = GameManager.Instance.currentLevel;
                }
            }
            catch { }
        }

        var db = RecipeDatabase.Instance ?? Resources.Load<RecipeDatabase>("RecipeDatabase");
        List<RecipeData> activeRecipes = db != null ? db.GetRecipesForLevel(level) : null;

        if (activeRecipes == null || activeRecipes.Count == 0)
        {
            var allLoaded = Resources.LoadAll<RecipeData>("Recipes");
            if (allLoaded != null && allLoaded.Length > 0)
            {
                activeRecipes = new List<RecipeData>();
                foreach (var r in allLoaded)
                {
                    if (r == null) continue;
                    string n = r.recipeName.ToLower();
                    if (level <= 1)
                    {
                        if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino"))
                            activeRecipes.Add(r);
                    }
                    else if (level == 2)
                    {
                        if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino") ||
                            n.Contains("adobo") || n.Contains("pancit"))
                            activeRecipes.Add(r);
                    }
                    else
                    {
                        activeRecipes.Add(r);
                    }
                }
            }
        }

        if (activeRecipes == null || activeRecipes.Count == 0)
        {
            activeRecipes = new List<RecipeData>();
            var r1 = ScriptableObject.CreateInstance<RecipeData>(); r1.recipeName = "Beef Tapa"; r1.price = 40; activeRecipes.Add(r1);
            var r2 = ScriptableObject.CreateInstance<RecipeData>(); r2.recipeName = "Lumpia"; r2.price = 15; activeRecipes.Add(r2);
            var r3 = ScriptableObject.CreateInstance<RecipeData>(); r3.recipeName = "Tocino"; r3.price = 25; activeRecipes.Add(r3);
            if (level >= 2)
            {
                var r4 = ScriptableObject.CreateInstance<RecipeData>(); r4.recipeName = "Chicken Adobo"; r4.price = 50; activeRecipes.Add(r4);
                var r5 = ScriptableObject.CreateInstance<RecipeData>(); r5.recipeName = "Pancit"; r5.price = 35; activeRecipes.Add(r5);
            }
            if (level >= 3)
            {
                var r6 = ScriptableObject.CreateInstance<RecipeData>(); r6.recipeName = "Pork Sinigang"; r6.price = 60; activeRecipes.Add(r6);
            }
        }

        var btnNormal = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        var btnPressed = Resources.Load<Sprite>("CustomUI/Button_Medium_Pressed");

        foreach (var r in activeRecipes)
        {
            if (r == null) continue;

            string rName = r.recipeName;

            GameObject dBtnGo = new GameObject($"DishBtn_{rName}", typeof(RectTransform), typeof(Image), typeof(Button));
            dBtnGo.transform.SetParent(modalDishesContainer, false);
            var bImg = dBtnGo.GetComponent<Image>();
            bImg.sprite = btnNormal;
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.color = Color.white;

            var btn = dBtnGo.GetComponent<Button>();
            DisableButtonNavigation(btn);
            btn.transition = Selectable.Transition.SpriteSwap;
            var ss = btn.spriteState;
            ss.pressedSprite = btnPressed;
            ss.highlightedSprite = btnPressed;
            btn.spriteState = ss;
            btn.onClick.AddListener(() => OnSelectModalDish(rName));

            // Dish Name Text (Cleanly centered, no color dot or price)
            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(dBtnGo.transform, false);
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.font = BistroBold;
            txt.text = $"<b>{rName.ToUpper()}</b>";
            txt.fontSize = 12;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
        }

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) SetLayerRecursively(modalDishesContainer.gameObject, uiLayer);
    }

    public void PopulateDishes()
    {
        if (dishesContainer == null) return;

        // Clear previous children
        for (int i = dishesContainer.childCount - 1; i >= 0; i--)
        {
            var child = dishesContainer.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        string scName = SceneManager.GetActiveScene().name;
        int level = 1;
        if (scName.Contains("Level3")) level = 3;
        else if (scName.Contains("Level2")) level = 2;
        else
        {
            try
            {
                if (GameManager.Instance != null && GameManager.Instance.Object != null && GameManager.Instance.Object.IsValid && GameManager.Instance.currentLevel > 0)
                {
                    level = GameManager.Instance.currentLevel;
                }
            }
            catch { }
        }

        var db = RecipeDatabase.Instance ?? Resources.Load<RecipeDatabase>("RecipeDatabase");
        List<RecipeData> activeRecipes = db != null ? db.GetRecipesForLevel(level) : null;

        // Fallback: search Resources/Recipes
        if (activeRecipes == null || activeRecipes.Count == 0)
        {
            var allLoaded = Resources.LoadAll<RecipeData>("Recipes");
            if (allLoaded != null && allLoaded.Length > 0)
            {
                activeRecipes = new List<RecipeData>();
                foreach (var r in allLoaded)
                {
                    if (r == null) continue;
                    string n = r.recipeName.ToLower();
                    if (level <= 1)
                    {
                        if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino"))
                            activeRecipes.Add(r);
                    }
                    else if (level == 2)
                    {
                        if (n.Contains("tapa") || n.Contains("lumpia") || n.Contains("tocino") ||
                            n.Contains("adobo") || n.Contains("pancit"))
                            activeRecipes.Add(r);
                    }
                    else
                    {
                        activeRecipes.Add(r);
                    }
                }
            }
        }

        // Ultimate hardcoded safety fallback so dishes NEVER fail to appear
        if (activeRecipes == null || activeRecipes.Count == 0)
        {
            activeRecipes = new List<RecipeData>();
            var r1 = ScriptableObject.CreateInstance<RecipeData>(); r1.recipeName = "Beef Tapa"; r1.price = 40; activeRecipes.Add(r1);
            var r2 = ScriptableObject.CreateInstance<RecipeData>(); r2.recipeName = "Lumpia"; r2.price = 15; activeRecipes.Add(r2);
            var r3 = ScriptableObject.CreateInstance<RecipeData>(); r3.recipeName = "Tocino"; r3.price = 25; activeRecipes.Add(r3);
            if (level >= 2)
            {
                var r4 = ScriptableObject.CreateInstance<RecipeData>(); r4.recipeName = "Chicken Adobo"; r4.price = 50; activeRecipes.Add(r4);
                var r5 = ScriptableObject.CreateInstance<RecipeData>(); r5.recipeName = "Pancit"; r5.price = 35; activeRecipes.Add(r5);
            }
            if (level >= 3)
            {
                var r6 = ScriptableObject.CreateInstance<RecipeData>(); r6.recipeName = "Pork Sinigang"; r6.price = 60; activeRecipes.Add(r6);
            }
        }

        foreach (var r in activeRecipes)
        {
            if (r == null) continue;
            CreateDishCard(dishesContainer, r);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(dishesContainer as RectTransform);
        if (dishesScrollRect != null) dishesScrollRect.verticalNormalizedPosition = 1f;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) SetLayerRecursively(dishesContainer.gameObject, uiLayer);
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null) return;
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    private void CreateDishCard(Transform parent, RecipeData recipe)
    {
        Color signalCol = RecipeColors.ContainsKey(recipe.recipeName) 
            ? RecipeColors[recipe.recipeName] 
            : new Color(1f, 0.8f, 0.2f);
        string colName = ColorNames.ContainsKey(recipe.recipeName) 
            ? ColorNames[recipe.recipeName] 
            : "COLOR";
        string hex = ColorUtility.ToHtmlStringRGB(signalCol);

        GameObject cardGo = new GameObject($"DishCard_{recipe.recipeName}", typeof(RectTransform), typeof(Image));
        cardGo.transform.SetParent(parent, false);

        var img = cardGo.GetComponent<Image>();
        img.sprite = Resources.Load<Sprite>("CustomUI/Panel_Board_Small");
        if (img.sprite != null)
        {
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.16f, 0.12f, 0.08f, 0.95f);
        }

        var rt = cardGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(270f, 160f);

        var pillSprite = Resources.Load<Sprite>("CustomUI/Panel_HUD_Pill");

        // Top Header: Dish Name (Left) + Price Badge (Right)
        GameObject headerGo = new GameObject("HeaderStrip", typeof(RectTransform));
        headerGo.transform.SetParent(cardGo.transform, false);
        var hRt = headerGo.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0.10f, 0.68f);
        hRt.anchorMax = new Vector2(0.90f, 0.83f);
        hRt.offsetMin = Vector2.zero;
        hRt.offsetMax = Vector2.zero;

        GameObject nameGo = new GameObject("DishName", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameGo.transform.SetParent(headerGo.transform, false);
        var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
        nameTmp.font = BistroBold;
        nameTmp.text = recipe.recipeName.ToUpper();
        nameTmp.fontSize = 15;
        nameTmp.fontStyle = FontStyles.Bold;
        nameTmp.alignment = TextAlignmentOptions.MidlineLeft;
        nameTmp.color = new Color(0.12f, 0.09f, 0.06f);
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = Vector2.zero;
        nameRt.anchorMax = new Vector2(0.72f, 1f);
        nameRt.offsetMin = Vector2.zero;
        nameRt.offsetMax = Vector2.zero;

        GameObject priceGo = new GameObject("PriceBadge", typeof(RectTransform), typeof(TextMeshProUGUI));
        priceGo.transform.SetParent(headerGo.transform, false);
        var priceTmp = priceGo.GetComponent<TextMeshProUGUI>();
        priceTmp.font = BistroBold;
        priceTmp.text = $"P{recipe.price}";
        priceTmp.fontSize = 14;
        priceTmp.fontStyle = FontStyles.Bold;
        priceTmp.alignment = TextAlignmentOptions.MidlineRight;
        priceTmp.color = new Color(0.06f, 0.45f, 0.25f); // Rich dark emerald
        var priceRt = priceGo.GetComponent<RectTransform>();
        priceRt.anchorMin = new Vector2(0.72f, 0f);
        priceRt.anchorMax = Vector2.one;
        priceRt.offsetMin = Vector2.zero;
        priceRt.offsetMax = Vector2.zero;

        // Middle: Signal Light Indicator Badge
        GameObject beaconGo = new GameObject("BeaconPill", typeof(RectTransform), typeof(Image));
        beaconGo.transform.SetParent(cardGo.transform, false);
        var bImg = beaconGo.GetComponent<Image>();
        bImg.color = new Color(0.10f, 0.07f, 0.04f, 0.85f);
        if (pillSprite != null)
        {
            bImg.sprite = pillSprite;
            bImg.type = Image.Type.Sliced;
        }
        var bRt = beaconGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.10f, 0.41f);
        bRt.anchorMax = new Vector2(0.90f, 0.62f);
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;

        // Circular Color Dot inside Beacon
        GameObject dotGo = new GameObject("ColorDot", typeof(RectTransform), typeof(Image));
        dotGo.transform.SetParent(beaconGo.transform, false);
        var dotImg = dotGo.GetComponent<Image>();
        dotImg.color = signalCol;
        var dotRt = dotGo.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0f, 0.5f);
        dotRt.anchorMax = new Vector2(0f, 0.5f);
        dotRt.pivot = new Vector2(0f, 0.5f);
        dotRt.anchoredPosition = new Vector2(10f, 0f);
        dotRt.sizeDelta = new Vector2(14f, 14f);

        GameObject bTextGo = new GameObject("BeaconText", typeof(RectTransform), typeof(TextMeshProUGUI));
        bTextGo.transform.SetParent(beaconGo.transform, false);
        var bTmp = bTextGo.GetComponent<TextMeshProUGUI>();
        bTmp.font = BistroBold;
        bTmp.text = $"SIGNAL: {colName} LIGHT";
        bTmp.fontSize = 12;
        bTmp.fontStyle = FontStyles.Bold;
        bTmp.alignment = TextAlignmentOptions.MidlineLeft;
        bTmp.color = Color.white;
        var bTextRt = bTextGo.GetComponent<RectTransform>();
        bTextRt.anchorMin = Vector2.zero;
        bTextRt.anchorMax = Vector2.one;
        bTextRt.offsetMin = new Vector2(32f, 0f);
        bTextRt.offsetMax = new Vector2(-10f, 0f);

        // Bottom Action Button
        GameObject btnGo = new GameObject("SignalButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(cardGo.transform, false);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.sprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Normal");
        if (btnImg.sprite != null) btnImg.type = Image.Type.Sliced;
        btnImg.color = Color.white;

        var btn = btnGo.GetComponent<Button>();
        DisableButtonNavigation(btn);
        var ss = btn.spriteState;
        ss.pressedSprite = Resources.Load<Sprite>("CustomUI/Button_Medium_Pressed");
        ss.highlightedSprite = ss.pressedSprite;
        btn.spriteState = ss;
        btn.transition = Selectable.Transition.SpriteSwap;
        btn.onClick.AddListener(() => BroadcastDishSignal(recipe.recipeName, signalCol));

        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.10f, 0.14f);
        btnRt.anchorMax = new Vector2(0.90f, 0.36f);
        btnRt.offsetMin = Vector2.zero;
        btnRt.offsetMax = Vector2.zero;

        GameObject btnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTxtGo.transform.SetParent(btnGo.transform, false);
        var btnTxt = btnTxtGo.GetComponent<TextMeshProUGUI>();
        btnTxt.font = BistroBold;
        btnTxt.text = "FLASH SIGNAL TO CHEF";
        btnTxt.fontSize = 12;
        btnTxt.fontStyle = FontStyles.Bold;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = new Color(0.98f, 0.95f, 0.90f);
        var btnTxtRt = btnTxtGo.GetComponent<RectTransform>();
        btnTxtRt.anchorMin = Vector2.zero;
        btnTxtRt.anchorMax = Vector2.one;
        btnTxtRt.offsetMin = Vector2.zero;
        btnTxtRt.offsetMax = Vector2.zero;
    }
}
