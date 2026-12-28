using Fusion;
using UnityEngine;

public enum PrepChoice { None, Portion, BurnBuffer }
public enum EventCue { Silent, Briefing, Pressure, Paid, Ready }
public enum ShiftPhase { Preparing, Serving, Results, Transitioning }

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    [Networked] public float timeRemaining { get; set; }
    [Networked] public int teamScore { get; set; } // This is now 'Total Money'
    [Networked] public ShiftPhase Phase { get; private set; }
    [Networked] public int ShiftNumber { get; private set; }
    [Networked] public RestaurantEvent Today { get; private set; }
    [Networked] public RestaurantEvent Tomorrow { get; private set; }
    private readonly System.Random eventRandom = new System.Random();

    public const int ExtraSeconds = 3;
    [Networked] public PrepChoice Selection { get; private set; }
    [Networked] public IngredientCrate PrepCrate { get; private set; }
    [Networked] public NetworkBool BufferAvailable { get; private set; }
    public bool CanPlan => Phase == ShiftPhase.Results && daysRemaining > 0 && PrepCrate;

    // Prefer the special's limiting ingredient, otherwise the thinnest menu stock.
    private IngredientCrate ChooseCrate()
    {
        if (daysRemaining <= 0 || !RecipeDatabase.Instance) return null;
        var menu = RecipeDatabase.Instance.GetRecipesForLevel(currentLevel);
        var special = Tomorrow.Kind == RestaurantEventKind.FeaturedDish
            ? RecipeDatabase.Instance.GetRecipeByName(Tomorrow.Dish.ToString()) : null;
        bool Uses(RecipeData recipe, GameObject raw) => recipe &&
            (recipe.rawPrefab == raw || recipe.secondRawPrefab == raw);
        IngredientCrate best = null;
        bool preferred = false;
        foreach (var crate in Active<IngredientCrate>())
        {
            var raw = crate.ingredientPrefab;
            if (!raw || crate.isInfiniteStock || !menu.Exists(r => Uses(r, raw))) continue;
            bool match = Uses(special, raw);
            if (best && (match != preferred ? !match : crate.currentStock > best.currentStock ||
                (crate.currentStock == best.currentStock && string.CompareOrdinal(raw.name, best.ingredientPrefab.name) >= 0))) continue;
            preferred = match;
            best = crate;
        }
        return best;
    }

    public void TogglePrep(PrepChoice choice, int completedShift)
    {
        if (!HasStateAuthority || !CanPlan || ShiftNumber != completedShift ||
            (choice != PrepChoice.Portion && choice != PrepChoice.BurnBuffer)) return;
        Selection = Selection == choice ? PrepChoice.None : choice;
    }

    private void ClearPrep()
    {
        if (PrepCrate) PrepCrate.ExpirePortion();
        PrepCrate = null;
        Selection = PrepChoice.None;
        BufferAvailable = false;
    }

    internal float ClaimBuffer()
    {
        if (!HasStateAuthority || !IsServing || !BufferAvailable) return 0;
        BufferAvailable = false;
        return ExtraSeconds;
    }

    private FeaturedDemand demand;
    [Networked] public NetworkBool Repaired { get; private set; }
    [Networked] public int DeliveryPaid { get; private set; }
    [Networked] public float DeliveryDue { get; private set; }
    [Networked] public int DeliveryRevision { get; private set; }
    public int DeliveryWait => DeliveryPaid == 0 ? 0 : Mathf.Max(0, Mathf.CeilToInt(timeRemaining - DeliveryDue));
    public bool HobDown => IsServing && !Repaired && Today.Kind == RestaurantEventKind.HobFault &&
        Today.Active(DinerRhythm.Duration - timeRemaining);

    [Networked] private float RepairElapsed { get; set; }

    public EventCue CurrentCue
    {
        get
        {
            if (!IsServing) return EventCue.Silent;
            float elapsed = DinerRhythm.Duration - timeRemaining;
            if (DeliveryPaid > 0) return DeliveryWait > 0 ? EventCue.Paid : EventCue.Ready;
            return Today.Kind switch
            {
                RestaurantEventKind.Lunch => elapsed < Today.Start ? EventCue.Briefing :
                    elapsed < Today.End ? EventCue.Pressure :
                    elapsed < RestaurantEvent.Resume ? EventCue.Ready : EventCue.Silent,
                RestaurantEventKind.HobFault => HobDown ? EventCue.Pressure :
                    elapsed < (Repaired ? RepairElapsed : Today.End) + 4 ? EventCue.Ready : EventCue.Silent,
                RestaurantEventKind.Normal => EventCue.Silent,
                _ => EventCue.Briefing
            };
        }
    }

    public string EventReminder
    {
        get
        {
            if (DeliveryPaid > 0)
                return DeliveryWait > 0 ? $"Box paid / Collect in {DeliveryWait}s" : "Box ready / Collect at Restock";
            if (Today.Kind == RestaurantEventKind.HobFault && CurrentCue == EventCue.Ready) return "Hob 1 ready";
            return Repaired ? "" : Today.Reminder(DinerRhythm.Duration - timeRemaining);
        }
    }

    internal bool Expedite()
    {
        if (!HobDown || teamScore < RestaurantEvent.RepairCost || !TryAddScore(-RestaurantEvent.RepairCost)) return false;
        RepairElapsed = DinerRhythm.Duration - timeRemaining;
        Repaired = true;
        return true;
    }

    internal bool OrderDelivery(int price)
    {
        int wait = Today.DeliverySeconds;
        if (wait <= 0 || price <= 0 || DeliveryPaid != 0 || teamScore < price ||
            timeRemaining <= wait || !TryAddScore(-price)) return false;
        DeliveryPaid = price;
        DeliveryDue = timeRemaining - wait;
        DeliveryRevision++;
        return true;
    }

    internal void ClearDelivery()
    {
        DeliveryPaid = 0;
        DeliveryDue = 0;
        DeliveryRevision++;
    }

#if UNITY_EDITOR
    public RestaurantEventKind? TestNextEvent { get; set; }
#endif

    private RestaurantEvent PlanTomorrow()
    {
        if (daysRemaining <= 0) return default;
        RestaurantEventKind? pick = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Booking == BookingState.Disabled) return default;
        var args = System.Environment.GetCommandLineArgs();
        bool reverse = System.Array.IndexOf(args, "-lunchFirst") >= 0;
        if (reverse || System.Array.IndexOf(args, "-dishFirst") >= 0)
            pick = (ShiftNumber == 1) != reverse ? RestaurantEventKind.FeaturedDish : RestaurantEventKind.Lunch;
#endif
#if UNITY_EDITOR
        if (TestNextEvent.HasValue) pick = TestNextEvent;
        TestNextEvent = null;
#elif DEVELOPMENT_BUILD
        if (CrewProbe.MaintenanceTrial)
            pick = (ShiftNumber == 1) == CrewProbe.FaultFirst ? RestaurantEventKind.HobFault : RestaurantEventKind.SupplierDelay;
#endif
        int hobs = 0, first = 0;
        foreach (var hob in Active<Hob>())
        {
            hobs++;
            if (hob.IsFirst) first++;
        }
        bool terminal = false;
        foreach (var shop in Active<RestockStation>())
            if (shop.CanSupply) terminal = true;
        var database = RecipeDatabase.Instance;
        return RestaurantEvent.Draw(currentLevel, ShiftNumber + 1, Today.Kind, eventRandom,
            database ? database.GetRecipesForLevel(currentLevel) : null, pick,
            new System.Collections.Generic.List<IngredientCrate>(Active<IngredientCrate>()).ToArray(),
            terminal, hobs >= 2 && first == 1);
    }

    // Every client reads the same host-owned clock, including late joiners.
    public bool UsesArrivalSchedule => currentLevel == 1 || PairDay || Today.Kind == RestaurantEventKind.Lunch;
    public bool LastCall => UsesArrivalSchedule && IsServing && timeRemaining <= DinerRhythm.Duration - DinerRhythm.LastCall;
    public bool DoorsClosed => LastCall && timeRemaining <= DinerRhythm.Duration - DinerRhythm.Cutoff;
    public bool isGameOver => Phase == ShiftPhase.Results || Phase == ShiftPhase.Transitioning;
    public bool IsServing => Phase == ShiftPhase.Serving && timeRemaining > 0f &&
        (!AutoKicker.Active || !AutoKicker.Active.AbortPending);

    // Lobby movement and editor previews have no shift.
    public static bool ActionsAllowed => !Application.isPlaying || !Instance ||
        (Instance.Object && Instance.Object.IsValid && Instance.IsServing);
    public static int CurrentShift => Instance && Instance.Object && Instance.Object.IsValid ? Instance.ShiftNumber : 0;
    public static bool Accepts(int shift) => ActionsAllowed && shift == CurrentShift;

    // Quota System Variables
    [Networked] public int currentQuota { get; set; }
    [Networked] public int daysRemaining { get; set; }
    [Networked] public NetworkBool isFired { get; set; }

    // Multi-Level Workplace Progression
    [Networked] public int currentLevel { get; set; } = 1;
    [Networked] public NetworkBool isLevelVictory { get; set; }
    [Networked] public NetworkBool isGameVictory { get; set; }

    public static int CarryoverProfit = 0;
    public static readonly int[] LevelTargetQuotas = { 400, 750, 1100 };

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    // Positive values identify a ticket. Landmarks stay independent of seating.
    public const int WindowFirst = -1, PassFirst = -2;
    [Networked] public int DispatchPriority { get; private set; }
    [Networked] public int DispatchVersion { get; private set; }

    internal void Prioritize(int destination)
    {
        if (!HasStateAuthority) return;
        DispatchPriority = DispatchPriority == destination ? 0 : destination;
        DispatchVersion++;
    }

    internal void RetirePriority(int ticket)
    {
        if (ticket > 0 && DispatchPriority == ticket) Prioritize(ticket);
    }

    [Tooltip("Optional ambient loop only. Leave empty in rooms without ambience.")]
    public AudioSource roomAmbience;
    // Opening lessons only apply to arrivals from the restaurant, never to a replayed ticket.
    [Networked] public Customer GuidedOrder { get; private set; }
    [Networked] public NetworkBool GuidedOpening { get; private set; }
    [Networked] public int Admissions { get; private set; }
    public bool PairDay => currentLevel == 3 && ShiftNumber == 3;
    public const int PairTip = 20, PairSeconds = 15;
    public enum PairState { None, Expected, Together, FirstPaid, Tipped, Missed }
    [Networked] public PairState Party { get; private set; }
    [Networked] private float PairDeadline { get; set; }
    public float PairRemaining => Party == PairState.FirstPaid
        ? Mathf.Max(0, Mathf.Min(timeRemaining, timeRemaining - PairDeadline)) : 0;

    internal void Guide(Customer guest)
    {
        if (GuidedOpening && !GuidedOrder) GuidedOrder = guest;
    }

    internal void ResolveCall(Customer guest, bool paid)
    {
        if (GuidedOpening && GuidedOrder == guest)
        {
            GuidedOrder = null;
            GuidedOpening = false;
        }
        if (!guest.PartyMember || Party == PairState.Missed || Party == PairState.Tipped) return;
        if (!paid) Party = PairState.Missed;
        else if (Party == PairState.FirstPaid) Party = PairRemaining > 0 ? PairState.Tipped : PairState.Missed;
        else
        {
            PairDeadline = timeRemaining - PairSeconds;
            Party = PairState.FirstPaid;
        }
    }

    internal int PairBonus(Customer guest) =>
        guest.PartyMember && Party == PairState.FirstPaid && PairRemaining > 0 ? PairTip : 0;

    internal bool OpeningStandard => Booking != BookingState.Disabled &&
        (PairDay && Admissions < 2 || ShiftNumber == 1 && (Admissions == 0 ||
            currentLevel == 2 && (Admissions == 1 || Admissions == 3 || Admissions == 4)));

    internal void ConfigureArrival(Customer guest)
    {
        if (Booking == BookingState.Disabled || ShiftNumber != 1) return;
        if (currentLevel == 1 && Admissions == 0) GuidedOpening = true;
        if (currentLevel < 2 || !OpeningStandard) return;
        var menu = RecipeDatabase.Instance.GetRecipesForLevel(currentLevel);
        string dish = currentLevel == 3 ? "Pork Sinigang" : Admissions switch
        {
            0 => "Chicken Adobo",
            1 => RecipeDatabase.Instance.GetRandomRecipeForLevel(1).recipeName,
            3 => "Pancit",
            _ => "Chicken Adobo"
        };
        if (menu.Exists(r => r.recipeName == dish)) guest.myOrder = dish;
    }

    public enum BookingState { Disabled, Expected, Active, Tipped, BaseOnly, Missed }
    [Networked] public BookingState Booking { get; private set; }
    [Networked] public Customer ReservedGuest { get; private set; }

    // Compare completed shifts without exposing individual requests to other roles.
    private int standardOrders, specialOrders, unitsTaken, unitsSold, sales, baseRevenue;
    internal void RecordIngredient(int delta) => unitsTaken += delta;
    internal void RecordSale(RecipeData recipe)
    {
        sales++;
        baseRevenue += recipe.price;
        unitsSold += recipe.secondRawPrefab ? 2 : 1;
    }

    private void StartReservations()
    {
        RepairElapsed = 0;
        Repaired = false;
        demand = Today.Kind == RestaurantEventKind.FeaturedDish && RecipeDatabase.Instance
            ? new FeaturedDemand(Today, RecipeDatabase.Instance.GetRecipesForLevel(currentLevel)) : null;
        standardOrders = specialOrders = unitsTaken = unitsSold = sales = baseRevenue = 0;
        Admissions = 0;
        GuidedOrder = null;
        GuidedOpening = false;
        Party = PairDay ? PairState.Expected : PairState.None;
        PairDeadline = 0;
        ReservedGuest = null;
        Booking = BookingState.Expected;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Keep historical comparisons and their prepared guest lists reproducible.
        if (System.Array.Exists(System.Environment.GetCommandLineArgs(), arg =>
            arg == "-legacyVIP" || arg == "-crewBaseline" || arg == "-rhythmTrial" ||
            arg == "-crewHandoff" || arg == "-fixedGuests" || arg == "-steadyArrivals" || arg == "-skipBlocked"))
            Booking = BookingState.Disabled;
#endif
    }

    public static Customer.CustomerType GuestFor(int admission, float roll, bool legacy)
    {
        if (!legacy && admission == 3) return Customer.CustomerType.Reservation;
        if (roll < .25f) return Customer.CustomerType.Karen;
        if (legacy && roll < .4f) return Customer.CustomerType.VIP;
        return Customer.CustomerType.Standard;
    }

    internal Customer.CustomerType NextGuest(float roll) =>
        GuestFor(Admissions + 1, roll, Booking == BookingState.Disabled);

    internal void Admit(Customer guest, float? sampleRoll = null)
    {
        if (!HasStateAuthority || !IsServing || !guest || guest.Runner != Runner) return;
        Admissions++;
        if (PairDay && Admissions <= 2 && guest.customerType == Customer.CustomerType.Standard)
        {
            guest.PartyMember = true;
            if (Party == PairState.Expected) Party = PairState.Together;
        }
        var plan = Today;
        if (guest.customerType == Customer.CustomerType.Standard)
        {
            standardOrders++;
            if (plan.Kind == RestaurantEventKind.FeaturedDish)
                plan.Apply(guest, DinerRhythm.Duration - timeRemaining, sampleRoll ?? (float)eventRandom.NextDouble(), demand);
            if (plan.Kind == RestaurantEventKind.FeaturedDish && guest.myOrder == plan.Dish.ToString()) specialOrders++;
        }
        if (Booking != BookingState.Expected || guest.customerType != Customer.CustomerType.Reservation) return;
        ReservedGuest = guest;
        Booking = BookingState.Active;
    }

    internal void FinishReservation(Customer guest, bool served, bool tipped)
    {
        if (!HasStateAuthority || Booking != BookingState.Active || ReservedGuest != guest) return;
        Booking = !served ? BookingState.Missed : tipped ? BookingState.Tipped : BookingState.BaseOnly;
        ReservedGuest = null;
    }

    private int ticketSequence;
    internal int NextTicket() => ++ticketSequence;

    public override void Spawned()
    {
        if (AutoKicker.Active) AutoKicker.Active.BeginShift();
        if (gameObject.scene.name == "Level1" && !Application.isBatchMode && !GetComponent<DinerReference>())
            gameObject.AddComponent<DinerReference>();
        gameObject.AddComponent<TicketHUD>();
        if (HasStateAuthority)
        {
            int sceneIdx = gameObject.scene.buildIndex;
            string sceneName = gameObject.scene.name;

            if (sceneIdx == 3 || sceneName.Contains("Level2")) currentLevel = 2;
            else if (sceneIdx == 4 || sceneName.Contains("Level3")) currentLevel = 3;
            else currentLevel = 1;

            int quotaIdx = Mathf.Clamp(currentLevel - 1, 0, LevelTargetQuotas.Length - 1);
            currentQuota = LevelTargetQuotas[quotaIdx];

            timeRemaining = DinerRhythm.Duration;
            daysRemaining = 3;
            ShiftNumber = 1;
            Today = new RestaurantEvent { Day = 1 };
            Tomorrow = default;
            StartReservations();
            isFired = false;
            isLevelVictory = false;
            isGameVictory = false;

            // Carry over surplus from previous level
            teamScore = CarryoverProfit;
            CarryoverProfit = 0;

            PlaceCrew();
            Phase = ShiftPhase.Serving;
            Debug.Log($"[GameManager] Spawned Level {currentLevel} | Target 3-Day Quota: ${currentQuota} | Starting Profit: ${teamScore}");
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || Phase != ShiftPhase.Serving) return;
        if (AutoKicker.Active)
        {
            int count = 0;
            foreach (var player in Runner.ActivePlayers) count++;
            if (count < RoleManager.Crew.Capacity)
            {
                AutoKicker.Active.RequestAbort();
                return;
            }
        }
        timeRemaining = Mathf.Max(0f, timeRemaining - Runner.DeltaTime);
        if (Party == PairState.FirstPaid && PairRemaining <= 0) Party = PairState.Missed;
        if (timeRemaining <= 0f) EndOfDayCheck();
    }

    private void EndOfDayCheck()
    {
        if (PairDay && Party != PairState.Tipped) Party = PairState.Missed;
        GuidedOpening = false;
        GuidedOrder = null;
        if (Booking == BookingState.Active || Booking == BookingState.Expected)
        {
            Booking = BookingState.Missed;
            ReservedGuest = null;
        }
        // A paid box left at the terminal cannot be used after closing.
        // Settle it before evaluating the quota, even on the final day.
        if (DeliveryPaid > 0)
        {
            teamScore += DeliveryPaid;
            ClearDelivery();
        }
        Phase = ShiftPhase.Results;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"[Demand] level={currentLevel} day={ShiftNumber} event={Today.Kind} dish=[{Today.Dish}] " +
            $"standard={standardOrders} featured={specialOrders} guests={Admissions} sold={sales} base={baseRevenue} " +
            $"taken={unitsTaken} soldUnits={unitsSold} unsoldUnits={unitsTaken - unitsSold}");
#endif
        daysRemaining--;
        ClearPrep();
        Tomorrow = PlanTomorrow();
        PrepCrate = ChooseCrate();
        foreach (var customer in Active<Customer>()) customer.StopForResults();

        if (daysRemaining <= 0)
        {
            if (teamScore >= currentQuota)
            {
                // 3-Day Quota Met!
                Debug.Log($"[GameManager] LEVEL {currentLevel} QUOTA MET! Team score: {teamScore} / {currentQuota}");
                
                // Calculate carryover profit
                CarryoverProfit = Mathf.Max(0, teamScore - currentQuota);

                if (currentLevel < 3)
                {
                    isLevelVictory = true;
                    Debug.Log($"[GameManager] Level {currentLevel} complete! Carryover profit: ${CarryoverProfit} to Level {currentLevel + 1}");
                }
                else
                {
                    isGameVictory = true;
                    Debug.Log("[GameManager] GRAND VICTORY! All 3 restaurant workplaces conquered!");
                }
            }
            else
            {
                // Failed Quota!
                Debug.Log($"[GameManager] YOU HAVE BEEN FIRED. Failed 3-Day Quota: {teamScore} / {currentQuota}");
                isFired = true;
            }
        }
        else
        {
            Debug.Log($"[GameManager] End of Day. {daysRemaining} day(s) left in Level {currentLevel} to meet ${currentQuota}.");
        }
    }

    public void AddScore(int points) => TryAddScore(points);

    internal bool TryAddScore(int points)
    {
        if (!HasStateAuthority || !IsServing) return false;
        teamScore = Mathf.Max(0, teamScore + points);
        Debug.Log($"Money changed by {points}! Total Money: {teamScore} / {currentQuota}");
        return true;
    }

    public void ProceedToNextLevel()
    {
        if (!HasStateAuthority || !Runner.IsServer || Phase != ShiftPhase.Results || !isLevelVictory) return;

        int nextSceneIndex = -1;
        if (currentLevel == 1) nextSceneIndex = 3; // Assets/Scenes/Level2.unity
        else if (currentLevel == 2) nextSceneIndex = 4; // Assets/Scenes/Level3.unity

        if (nextSceneIndex != -1)
        {
            Debug.Log($"[GameManager] Advancing to workplace scene index {nextSceneIndex} (Level {currentLevel + 1})...");
            Phase = ShiftPhase.Transitioning;
            ClearKitchen();
            Runner.LoadScene(SceneRef.FromIndex(nextSceneIndex));
        }
    }

    internal void AbortShift()
    {
        if (!HasStateAuthority || Phase == ShiftPhase.Transitioning) return;
        Phase = ShiftPhase.Transitioning;
        CarryoverProfit = 0;
        ClearPrep();
        if (DeliveryPaid > 0) ClearDelivery();
        ClearKitchen();
        Runner.LoadScene(SceneRef.FromIndex(1));
    }

    public void ReturnToLobby()
    {
        if (HasStateAuthority && Runner.IsServer && Phase == ShiftPhase.Results && (isFired || isGameVictory))
        {
            Phase = ShiftPhase.Transitioning;
            ClearKitchen();
            CarryoverProfit = 0;
            Runner.LoadScene(SceneRef.FromIndex(1)); // Load Lobby
        }
    }

    public void RequestRestart(int completedShift)
    {
        if (!HasStateAuthority || !Runner.IsServer || Phase != ShiftPhase.Results || completedShift != ShiftNumber ||
            daysRemaining <= 0 || isFired || isLevelVictory || isGameVictory) return;

        Phase = ShiftPhase.Preparing;
        ClearKitchen();
        PlaceCrew();
        timeRemaining = DinerRhythm.Duration;
        DispatchPriority = 0;
        DispatchVersion++;
        ShiftNumber++;
        if (Selection == PrepChoice.Portion && PrepCrate) PrepCrate.AddPortion();
        BufferAvailable = Selection == PrepChoice.BurnBuffer;
        Selection = PrepChoice.None;
        Today = Tomorrow;
        Tomorrow = default;
        StartReservations();
        Phase = ShiftPhase.Serving;
    }

    private void PlaceCrew()
    {
        // The outgoing lobby can still have identically named markers during loading.
        var roots = gameObject.scene.GetRootGameObjects();
        foreach (var player in Active<NetworkPlayerController>())
        {
            string marker = player.Role + "Spawn";
            var point = System.Array.Find(roots, root => root.name == marker);
            player.TeleportToSpawnPoint(point ? point.transform : null);
        }
    }

    private System.Collections.Generic.IEnumerable<T> Active<T>() where T : NetworkBehaviour
    {
        foreach (var entity in FindObjectsByType<T>(FindObjectsSortMode.None))
            if (entity.Object && entity.Object.IsValid && entity.Runner == Runner && entity.HasStateAuthority)
                yield return entity;
    }

    private void ClearKitchen()
    {
        foreach (var window in Active<OrderWindow>()) window.ClearLine();
        foreach (var player in Active<PlayerInteract>())
        {
            player.ResetSupplyFeedback();
            player.heldItem = null;
        }
        foreach (var appliance in Active<Appliance>()) appliance.ResetForShift();
        foreach (var customer in Active<Customer>()) Runner.Despawn(customer.Object);
        foreach (var item in Active<HoldableItem>()) Runner.Despawn(item.Object);
    }
}
