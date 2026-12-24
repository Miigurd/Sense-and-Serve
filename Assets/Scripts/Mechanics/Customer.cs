using Fusion;
using UnityEngine;
using UnityEngine.AI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class Customer : NetworkBehaviour, IInteractable
{
    [Header("Visual Models")]
    [Tooltip("Drag your two child customer models here in the inspector.")]
    public GameObject[] visualModels;

    public enum CustomerType { Standard, Karen, VIP }

    [Header("Customer Events")]
    [Networked, OnChangedRender(nameof(OnCustomerTypeChanged))]
    public CustomerType customerType { get; set; } = CustomerType.Standard;

    [Networked] public float currentPatience { get; set; }
    [Networked] public float maxPatience { get; set; } = 65f;
    [Networked] public NetworkBool hasChangedOrder { get; set; }

    public CookingProgressBar patienceBar;

    [Networked, OnChangedRender(nameof(OnVisualChanged))]
    public int VisualIndex { get; set; } = -1;

    void OnVisualChanged()
    {
        Debug.Log($"[Customer] OnVisualChanged called. VisualIndex: {VisualIndex}, Models Length: {(visualModels != null ? visualModels.Length : 0)}");
        if (visualModels == null || visualModels.Length == 0) return;
        
        for (int i = 0; i < visualModels.Length; i++)
        {
            if (visualModels[i] != null) {
                bool shouldBeActive = (i == VisualIndex);
                visualModels[i].SetActive(shouldBeActive);
                Debug.Log($"[Customer] Model {i} ({visualModels[i].name}) set to {shouldBeActive}");
            }
        }
    }

    [Header("UI & Bubble")]
    public TMP_Text orderBubbleText; 
    public GameObject bubbleContainer;      
    public SpriteRenderer foodImageSprite;
    public UnityEngine.UI.Image orderFoodImage;

    [Header("Food Sprites")]
    public Sprite beefTapaSprite;
    public Sprite lumpiaSprite;
    public Sprite tocinoSprite;

    [Header("Orders")]
    public string[] possibleOrders = { "Beef Tapa", "Lumpia", "Tocino" };

    [HideInInspector]
    public string myOrder;

    [HideInInspector]
    public NavMeshAgent agent;

    private OrderWindow assignedWindow;
    [Networked] private Table _networkedAssignedTable { get; set; }
    private Table _offlineAssignedTable;

    public Table assignedTable
    {
        get
        {
            try
            {
                if (Object != null && Object.IsValid)
                    return _networkedAssignedTable;
            }
            catch { }
            return _offlineAssignedTable;
        }
        set
        {
            try
            {
                if (Object != null && Object.IsValid)
                {
                    _networkedAssignedTable = value;
                    return;
                }
            }
            catch { }
            _offlineAssignedTable = value;
        }
    }
    private Transform exitPoint;

    public enum CustomerState { WalkingToWindow, WaitingToOrder, Ordering, WalkingToTable, WaitingForFood, Eating, Leaving }
    
    [Networked] private CustomerState _networkedCurrentState { get; set; } = CustomerState.WalkingToWindow;
    private CustomerState _offlineCurrentState = CustomerState.WalkingToWindow;

    public CustomerState CurrentState
    {
        get
        {
            try
            {
                if (Object != null && Object.IsValid)
                {
                    return _networkedCurrentState;
                }
            }
            catch { }
            return _offlineCurrentState;
        }
        set
        {
            try
            {
                if (Object != null && Object.IsValid)
                {
                    _networkedCurrentState = value;
                    return;
                }
            }
            catch { }
            _offlineCurrentState = value;
        }
    }

    // The guest owns one call for its lifetime. Only the host holds the answer.
    [Networked] public int Ticket { get; private set; }
    [Networked] public int Revision { get; private set; }
    [Networked] public int RequestVersion { get; private set; }
    [Networked] public NetworkString<_32> Posted { get; private set; }
    [Networked] public NetworkString<_32> Relayed { get; private set; }
    [Networked] public KitchenReply Reply { get; private set; }
    [Networked] public NetworkBool RepeatRequested { get; private set; }
    public bool Priority => Ticket > 0 && GameManager.Instance.DispatchPriority == Ticket;
    [Networked] public NetworkId RoutedPlate { get; internal set; }
    public enum KitchenReply { None, Next, Out }
    public bool Open => Ticket > 0 && (CurrentState == CustomerState.Ordering ||
        CurrentState == CustomerState.WalkingToTable || CurrentState == CustomerState.WaitingForFood);

    private int receivedVersion;
    private string receivedDish;
    public string WaiterRequest => receivedVersion == RequestVersion ? receivedDish : null;

    internal static bool CanOpen(NetworkRunner runner)
    {
        int count = 0;
        foreach (var c in FindObjectsByType<Customer>(FindObjectsSortMode.None))
            if (c.Object && c.Object.IsValid && c.Runner == runner && c.Open && ++count >= 2) return false;
        return true;
    }

    internal void IssueRequest()
    {
        if (!HasStateAuthority) return;
        if (Ticket == 0) Ticket = GameManager.Instance.NextTicket();
        RequestVersion++;
        Relayed = "";
        RepeatRequested = false;
        GameManager.Instance.RetirePriority(Ticket);
        Post("");
        SendPrivateRequest();
    }

    internal void SendPrivateRequest()
    {
        if (!HasStateAuthority || !Open) return;
        foreach (var owner in Runner.ActivePlayers)
            if (Runner.TryGetPlayerObject(owner, out var avatar) && avatar &&
                avatar.GetComponent<NetworkPlayerController>().Role == PlayerRole.Blind)
                RPC_RequestDetails(owner, RequestVersion, myOrder);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_RequestDetails([RpcTarget] PlayerRef waiter, int version, string dish)
    {
        if (version <= receivedVersion) return;
        receivedVersion = version;
        receivedDish = dish;
        if (version == 1 && CurrentState == CustomerState.Ordering) ShowOrderBubbleDirect(dish);
    }

    internal void Post(string dish)
    {
        Revision++;
        Posted = dish;
        RoutedPlate = default;
        Reply = KitchenReply.None;
        if (assignedTable && assignedTable.currentOccupant == this)
            assignedTable.ShowPosted(dish);
        PlateRoutes.Refresh(Runner);
    }

    internal void Dispatch(PlayerRole role, PlayerInteract.Command command, string dish)
    {
        if (!HasStateAuthority || !Open) return;
        switch (command)
        {
            case PlayerInteract.Command.Call when role == PlayerRole.Blind:
                if (dish != myOrder) return;
                Relayed = dish;
                RepeatRequested = false;
                break;
            case PlayerInteract.Command.Designate when role == PlayerRole.Mute:
                if (dish.Length == 0 || RecipeDatabase.Instance.GetRecipesForLevel(GameManager.Instance.currentLevel)
                    .Exists(r => r.recipeName == dish)) Post(dish);
                break;
            case PlayerInteract.Command.Repeat when role == PlayerRole.Mute:
                RepeatRequested = true;
                Relayed = "";
                break;
            case PlayerInteract.Command.Priority when role == PlayerRole.Mute:
                GameManager.Instance.Prioritize(Ticket);
                break;
            case PlayerInteract.Command.Next when role == PlayerRole.Deaf && Posted.Length > 0:
                foreach (var c in FindObjectsByType<Customer>(FindObjectsSortMode.None))
                    if (c != this && c.Object && c.Object.IsValid && c.Runner == Runner && c.Reply == KitchenReply.Next)
                        c.Reply = KitchenReply.None;
                Reply = KitchenReply.Next;
                break;
            case PlayerInteract.Command.Out when role == PlayerRole.Deaf && Posted.Length > 0:
                Reply = KitchenReply.Out;
                break;
        }
    }

    internal static RecipeData Plate(HoldableItem item)
    {
        if (!item || !item.Object || !item.Object.IsValid || item.isEmptyPlate || !RecipeDatabase.Instance) return null;
        var type = item.Object.NetworkTypeId;
        if (!type.IsPrefab) return null;
        var prefab = item.Runner.Prefabs.Load(type.AsPrefabId, true);
        return RecipeDatabase.Instance.recipes.Find(r => r && r.platedPrefab &&
            r.platedPrefab.GetComponent<NetworkObject>() == prefab);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    internal void RPC_ServiceResult(int number, int revision, bool paid)
    {
        if (Ticket == number && Revision == revision && GameManager.ActionsAllowed)
            TicketHUD.Notify(number, paid);
    }

    public override void Spawned()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent) agent.enabled = HasStateAuthority;
        if (HasStateAuthority)
        {
            ApplyCustomerTypeAttributes();
            SelectOrderForType();

            if (visualModels != null && visualModels.Length > 0)
            {
                VisualIndex = UnityEngine.Random.Range(0, visualModels.Length);
                Debug.Log($"[Customer] Host picked VisualIndex: {VisualIndex}");
            }
        }
        
        EnsurePatienceBar();
        if (patienceBar != null) patienceBar.Hide();

        if (bubbleContainer != null) bubbleContainer.SetActive(false);
        if (foodImageSprite != null) foodImageSprite.gameObject.SetActive(false);

        // Force visual update on spawn (critical for clients who receive the object already initialized)
        OnVisualChanged();
        OnCustomerTypeChanged();
    }

    public void ApplyCustomerTypeAttributes()
    {
        if (customerType == CustomerType.Karen)
        {
            maxPatience = 38f;
            currentPatience = 38f;
            hasChangedOrder = false;
        }
        else if (customerType == CustomerType.VIP)
        {
            maxPatience = 75f;
            currentPatience = 75f;
        }
        else
        {
            maxPatience = 65f;
            currentPatience = 65f;
        }
    }

    public void SelectOrderForType()
    {
        int currentLvl = GetCurrentLevel();
        if (RecipeDatabase.Instance != null && RecipeDatabase.Instance.recipes.Count > 0)
        {
            RecipeData selectedRecipe = null;
            var levelRecipes = RecipeDatabase.Instance.GetRecipesForLevel(currentLvl);

            // VIPs prefer high-tier meals ($35+) available in current level
            if (customerType == CustomerType.VIP)
            {
                List<RecipeData> premium = levelRecipes.FindAll(r => r != null && r.price >= 35);
                if (premium.Count > 0) selectedRecipe = premium[Random.Range(0, premium.Count)];
            }

            if (selectedRecipe == null) selectedRecipe = RecipeDatabase.Instance.GetRandomRecipeForLevel(currentLvl);

            if (selectedRecipe != null)
            {
                myOrder = selectedRecipe.recipeName;
            }
        }
        if (string.IsNullOrEmpty(myOrder))
        {
            myOrder = possibleOrders[Random.Range(0, possibleOrders.Length)];
        }
    }

    public void SetCustomerType(CustomerType type)
    {
        customerType = type;
        if (HasStateAuthority)
        {
            ApplyCustomerTypeAttributes();
            SelectOrderForType();
        }
        OnCustomerTypeChanged();
    }

    private void EnsurePatienceBar()
    {
        if (patienceBar == null)
        {
            patienceBar = GetComponent<CookingProgressBar>();
            if (patienceBar == null)
            {
                patienceBar = gameObject.AddComponent<CookingProgressBar>();
            }
        }
        if (patienceBar != null)
        {
            patienceBar.barType = CookingProgressBar.BarType.Patience;
            patienceBar.roleFilter = CookingProgressBar.BarRoleFilter.MuteOnly;
            patienceBar.offset = new Vector3(0, 2.8f, 0);
            patienceBar.EnsureUIHierarchy();
        }
    }

    public void Initialize(OrderWindow window, Transform exit)
    {
        assignedWindow = window;
        exitPoint = exit;


        agent = GetComponent<NavMeshAgent>();

        if (assignedWindow != null && agent != null && assignedWindow.customerStandPoint != null)
        {
            if (!agent.isOnNavMesh)
            {
                Debug.LogError("CUSTOMER ERROR: NavMeshAgent is NOT on a NavMesh! Check if your SpawnPoint is floating in the air, underground, or outside the blue baked area.");
            }

            bool canPath = agent.SetDestination(assignedWindow.customerStandPoint.position);
            Debug.Log($"Customer trying to path to OrderWindow. SetDestination Success: {canPath}");
            
            CurrentState = CustomerState.WalkingToWindow;
        }
    }

    // MIGRATION NOTE: Moved from Update to FixedUpdateNetwork for strict simulation accuracy
    public override void FixedUpdateNetwork()
    {
        if (!GameManager.ActionsAllowed) return;
        if (HasStateAuthority)
        {
            UpdateServerState();
        }
    }

    void LateUpdate()
    {
        // Billboard the food image so it always faces the Mute player's camera
        if (foodImageSprite != null && foodImageSprite.gameObject.activeInHierarchy && Camera.main != null)
        {
            foodImageSprite.transform.forward = Camera.main.transform.forward;
        }
    }

    private void UpdateServerState()
    {
        if (agent == null) return;

        switch (CurrentState)
        {
            case CustomerState.WalkingToWindow:
                if (assignedWindow == null)
                {
                    assignedWindow = UnityEngine.Object.FindAnyObjectByType<OrderWindow>();
                }

                // Check if they are actually close to the window or arrived via agent!
                if (assignedWindow != null && assignedWindow.customerStandPoint != null)
                {
                    // Ignore Y axis in case the stand point is placed up in the air
                    Vector3 myPos = new Vector3(transform.position.x, 0, transform.position.z);
                    Vector3 targetPos = new Vector3(assignedWindow.customerStandPoint.position.x, 0, assignedWindow.customerStandPoint.position.z);
                    
                    bool closeByDist = Vector3.Distance(myPos, targetPos) <= 2.5f;
                    bool closeByAgent = agent != null && !agent.pathPending && agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.6f);

                    if (closeByDist || closeByAgent)
                    {
                        CurrentState = CustomerState.WaitingToOrder;
                    }
                }
                break;
            case CustomerState.WaitingForFood:
                if (currentPatience > 0)
                {
                    currentPatience -= Runner.DeltaTime;

                    // Karen Event: mid-way order change tantrum!
                    if (customerType == CustomerType.Karen && !hasChangedOrder && currentPatience <= (maxPatience * 0.5f))
                    {
                        hasChangedOrder = true;
                        int currentLvl = GetCurrentLevel();
                        if (RecipeDatabase.Instance != null)
                        {
                            var levelRecipes = RecipeDatabase.Instance.GetRecipesForLevel(currentLvl);
                            if (levelRecipes.Count > 1)
                            {
                                RecipeData altRecipe = null;
                                for (int i = 0; i < 10; i++)
                                {
                                    altRecipe = levelRecipes[Random.Range(0, levelRecipes.Count)];
                                    if (altRecipe != null && altRecipe.recipeName != myOrder) break;
                                }
                                if (altRecipe != null)
                                {
                                    myOrder = altRecipe.recipeName;
                                }
                            }
                        }
                        IssueRequest();
                    }

                    // Patience fully run out!
                    if (currentPatience <= 0)
                    {
                        currentPatience = 0;
                        if (customerType == CustomerType.Karen)
                        {
                            if (GameManager.Instance != null) GameManager.Instance.AddScore(-30);
                            RPC_ShowAngerBubble("TERRIBLE SERVICE! NEVER COMING BACK!");
                        }
                        Leave();
                    }
                }
                break;
            case CustomerState.Leaving:
                if (exitPoint != null)
                {
                    Vector3 myPos = new Vector3(transform.position.x, 0, transform.position.z);
                    Vector3 targetPos = new Vector3(exitPoint.position.x, 0, exitPoint.position.z);
                    
                    if (Vector3.Distance(myPos, targetPos) <= 2.0f)
                    {
                        Runner.Despawn(Object);
                    }
                }
                break;
        }
    }

    public void Interact(PlayerInteract player)
    {
        if (!GameManager.ActionsAllowed) return;
        Debug.Log($"[Customer] Direct Interact on customer {name} (State: {CurrentState})");
        if (CurrentState == CustomerState.WaitingToOrder || CurrentState == CustomerState.WalkingToWindow)
        {
            if (assignedWindow != null)
            {
                assignedWindow.Interact(player);
            }
            else
            {
                var win = UnityEngine.Object.FindAnyObjectByType<OrderWindow>();
                if (win != null) win.Interact(player);
                else OnOrderTaken();
            }
        }
    }

    internal void StopForResults()
    {
        StopAllCoroutines();
        // A stopped agent can still be displaced by local avoidance. These
        // customers are despawned at reset and never resume their paths.
        if (agent) agent.enabled = false;
    }

    public void OnOrderTaken()
    {
        if (!GameManager.ActionsAllowed) return;
        if (CurrentState == CustomerState.WaitingToOrder || CurrentState == CustomerState.WalkingToWindow)
        {
            if (Object && Object.IsValid && (!HasStateAuthority || !CanOpen(Runner))) return;
            CurrentState = CustomerState.Ordering;
            if (agent != null && agent.isOnNavMesh) agent.ResetPath();

            if (Object != null && Object.IsValid)
            {
                IssueRequest();
            }
            else
            {
                if (bubbleContainer != null && orderBubbleText != null)
                {
                    orderBubbleText.text = $"I'd like the {myOrder}!";
                    bubbleContainer.SetActive(true);
                    RefreshBubbleLayout();
                }
            }

            StartCoroutine(OrderingRoutine());
        }
    }

    private IEnumerator OrderingRoutine()
    {
        yield return new WaitForSeconds(8f);
        
        if (Object != null && Object.IsValid)
        {
            RPC_HideOrderBubble();
        }
        else
        {
            if (bubbleContainer != null) bubbleContainer.SetActive(false);
        }

        assignedTable = FindAvailableTable();
        if (assignedTable != null && assignedTable.seatPosition != null && agent != null)
        {
            assignedTable.currentOccupant = this;
            assignedTable.ShowPosted(Posted.ToString());
            agent.SetDestination(assignedTable.seatPosition.position);
            CurrentState = CustomerState.WalkingToTable;
            StartCoroutine(WalkingToTableRoutine());
        }
        else
        {
            Leave();
        }
    }

    private Table FindAvailableTable()
    {
        foreach (var table in Table.allTables)
        {
            if (table.IsAvailable()) return table;
        }
        return null; // Restaurant is full!
    }

    private IEnumerator WalkingToTableRoutine()
    {
        // Wait half a second to let the NavMesh path generate
        yield return new WaitForSeconds(0.5f);
        
        while (agent != null)
        {
            if (assignedTable != null)
            {
                Vector3 myPos = new Vector3(transform.position.x, 0, transform.position.z);
                Vector3 targetPos = new Vector3(assignedTable.seatPosition.position.x, 0, assignedTable.seatPosition.position.z);
                
                // Generous 2.0 radius in case the seat is placed physically inside the table collider
                if (Vector3.Distance(myPos, targetPos) <= 2.0f)
                {
                    break;
                }
            }
            yield return null;
        }
        
        CurrentState = CustomerState.WaitingForFood;
        // If the Mute Manager already designated an order for this table, show it immediately!
        if (assignedTable != null && !string.IsNullOrEmpty(assignedTable.designatedOrder))
        {
            designatedOrder = assignedTable.designatedOrder;
            SetFoodImageVisible(designatedOrder);
        }
        else
        {
            designatedOrder = "";
        }
    }

    internal bool TryReceiveFood(Table table, HoldableItem item)
    {
        if (!HasStateAuthority || CurrentState != CustomerState.WaitingForFood ||
            !table || assignedTable != table || table.currentOccupant != this ||
            !item || table.currentItem != item || item.isEmptyPlate || !item.HasStateAuthority)
            return false;

        // Compare the spawned prefab to the recipe asset. Item labels also describe
        // cooked ingredients and empty plates, and are not proof of plating.
        var recipe = Plate(item);
        if (!recipe || recipe.recipeName != myOrder) return false;

        var game = GameManager.Instance;
        if (!game || game.Runner != Runner) return false;
        int price = recipe.price;
        if (customerType == CustomerType.VIP) price *= 3;
        else if (customerType == CustomerType.Karen) price += 20;
        if (!game.TryAddScore(price)) return false;

        CurrentState = CustomerState.Eating;
        GameManager.Instance.RetirePriority(Ticket);
        if (Ticket > 0) RPC_ServiceResult(Ticket, Revision, true);
        table.designatedOrder = "";
        RPC_ShowOrderBubble(customerType == CustomerType.VIP ? "Magnificent! Keep the tip!" :
            customerType == CustomerType.Karen ? "Acceptable. About time!" : "Delicious! Thank you!");
        RPC_HideFoodImage();
        StartCoroutine(EatingRoutine());
        return true;
    }

    private IEnumerator EatingRoutine()
    {
        // Display reaction/thank-you for 4 seconds, then cleanly hide the bubble
        yield return new WaitForSeconds(4f);
        if (Object != null && Object.IsValid)
        {
            RPC_HideOrderBubble();
        }
        else if (bubbleContainer != null)
        {
            bubbleContainer.SetActive(false);
        }

        yield return new WaitForSeconds(11f);
        Leave();
    }

    private void Leave()
    {
        if (assignedTable != null)
        {
            assignedTable.currentOccupant = null;
            assignedTable.designatedOrder = "";
            assignedTable = null;
        }
        CurrentState = CustomerState.Leaving;
        GameManager.Instance.RetirePriority(Ticket);
        PlateRoutes.Refresh(Runner);
        
        if (exitPoint != null && agent != null)
        {
            agent.SetDestination(exitPoint.position);
        }
        else
        {
            Runner.Despawn(Object);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ShowOrderBubble(string orderStr)
    {
        ShowOrderBubbleDirect(orderStr);
    }

    public void ShowOrderBubbleDirect(string orderStr)
    {
        if (bubbleContainer != null && orderBubbleText != null)
        {
            if (string.IsNullOrEmpty(orderStr)) return;

            // When showing text dialogue, hide the food icon and show the text
            if (orderFoodImage != null) orderFoodImage.gameObject.SetActive(false);
            if (foodImageSprite != null) foodImageSprite.gameObject.SetActive(false);
            orderBubbleText.gameObject.SetActive(true);

            // If already a statement/reaction dialogue, display directly without prepending "I'd like the "
            if (orderStr.StartsWith("I'd like", System.StringComparison.OrdinalIgnoreCase) ||
                orderStr.EndsWith("!") ||
                orderStr.Contains("Thank") ||
                orderStr.Contains("delicious") ||
                orderStr.Contains("tip") ||
                orderStr.Contains("TIP") ||
                orderStr.Contains("Acceptable") ||
                orderStr.Contains("Magnificent"))
            {
                orderBubbleText.text = orderStr;
            }
            else
            {
                orderBubbleText.text = $"I'd like the {orderStr}!";
            }

            bubbleContainer.SetActive(true);
            RefreshBubbleLayout();
        }
    }

    private void RefreshBubbleLayout()
    {
        if (bubbleContainer != null)
        {
            var rt = bubbleContainer.GetComponent<RectTransform>();
            if (rt != null)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            }
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_HideOrderBubble()
    {
        if (bubbleContainer != null) bubbleContainer.SetActive(false);
    }

    public string designatedOrder = "";

    public void SetFoodImageVisible(string orderStr)
    {
        if (string.IsNullOrEmpty(orderStr))
        {
            if (foodImageSprite != null) foodImageSprite.gameObject.SetActive(false);
            if (orderFoodImage != null) orderFoodImage.gameObject.SetActive(false);
            if (orderBubbleText == null || !orderBubbleText.gameObject.activeSelf || string.IsNullOrEmpty(orderBubbleText.text))
            {
                if (bubbleContainer != null) bubbleContainer.SetActive(false);
            }
            return;
        }

        Sprite spriteToDisplay = null;
        if (RecipeDatabase.Instance != null)
        {
            RecipeData recipe = RecipeDatabase.Instance.GetRecipeByName(orderStr);
            if (recipe != null && recipe.dishSprite != null)
            {
                spriteToDisplay = recipe.dishSprite;
            }
        }

        if (spriteToDisplay == null)
        {
            if (orderStr == "Beef Tapa") spriteToDisplay = beefTapaSprite;
            else if (orderStr == "Lumpia") spriteToDisplay = lumpiaSprite;
            else if (orderStr == "Tocino") spriteToDisplay = tocinoSprite;
        }

        if (spriteToDisplay != null)
        {
            // 1. Ensure the customer chat bubble container is active and framing the designated order
            if (bubbleContainer != null)
            {
                bubbleContainer.SetActive(true);
            }

            // 2. Hide dialogue text so the chat bubble cleanly frames the food image icon
            if (orderBubbleText != null)
            {
                orderBubbleText.gameObject.SetActive(false);
            }

            // 3. Display inside UI Image within the chat bubble Canvas
            if (orderFoodImage != null)
            {
                orderFoodImage.sprite = spriteToDisplay;
                orderFoodImage.preserveAspect = true;
                orderFoodImage.gameObject.SetActive(true);
            }

            // 4. Ensure SpriteRenderer is centered inside the chat bubble
            if (foodImageSprite != null)
            {
                foodImageSprite.sprite = spriteToDisplay;
                if (bubbleContainer != null && foodImageSprite.transform.parent != bubbleContainer.transform)
                {
                    foodImageSprite.transform.SetParent(bubbleContainer.transform, false);
                    foodImageSprite.transform.localPosition = new Vector3(0f, 10f, -0.05f);
                    foodImageSprite.transform.localRotation = Quaternion.identity;
                }
                foodImageSprite.gameObject.SetActive(true);
            }

            RefreshBubbleLayout();
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowFoodImage(string orderStr)
    {
        SetFoodImageVisible(orderStr);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_HideFoodImage()
    {
        SetFoodImageVisible(null);

        // Force visual update on spawn (critical for clients who receive the object already initialized)
        OnVisualChanged();
    }

    public override void Render()
    {
        base.Render();
        EnsurePatienceBar();
        if (patienceBar == null) return;

        if (CurrentState == CustomerState.WaitingForFood && maxPatience > 0)
        {
            float norm = Mathf.Clamp01(currentPatience / maxPatience);
            patienceBar.SetProgress(norm);
        }
        else
        {
            patienceBar.Hide();
        }
    }


    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowAngerBubble(string msg)
    {
        if (bubbleContainer != null && orderBubbleText != null)
        {
            orderBubbleText.text = $"<color=red>{msg}</color>";
            bubbleContainer.SetActive(true);
            RefreshBubbleLayout();
        }
    }

    private void OnCustomerTypeChanged()
    {
        if (HasStateAuthority && (currentPatience == 65f || currentPatience == 0f) && customerType != CustomerType.Standard)
        {
            ApplyCustomerTypeAttributes();
        }

        if (orderBubbleText != null)
        {
            if (customerType == CustomerType.VIP)
            {
                orderBubbleText.color = new Color(0.70f, 0.45f, 0.05f, 1f);
            }
            else if (customerType == CustomerType.Karen)
            {
                orderBubbleText.color = new Color(0.80f, 0.12f, 0.12f, 1f);
            }
            else
            {
                orderBubbleText.color = new Color(0.22f, 0.12f, 0.05f, 1f);
            }
        }
    }

    private int GetCurrentLevel()
    {
        if (GameManager.Instance != null) return GameManager.Instance.currentLevel;
        string sName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sName.Contains("Level2")) return 2;
        if (sName.Contains("Level3")) return 3;
        return 1;
    }
}

