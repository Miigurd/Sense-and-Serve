using Fusion;
using UnityEngine;

public class CustomerManager : NetworkBehaviour
{
    [Tooltip("The Customer prefab to spawn.")]
    public GameObject customerPrefab;
    
    [Tooltip("Entry point and fallback exit for rooms with a shared doorway.")]
    public Transform spawnPoint;
    public Transform exitPoint;
    private Transform GuestExit => exitPoint ? exitPoint : spawnPoint;
    
    [Tooltip("The Order Window that customers will walk to.")]
    public OrderWindow orderWindow;

    [Tooltip("Time between customer spawns.")]
    public float spawnInterval = 15f;

    private int scheduledShift;
    private TickTimer nextArrival;
    public DinerRhythm Rhythm { get; private set; }
    bool reported;
    bool steady, skip, comparison = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    bool matched;
    static bool Flag(string name) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(),name)>=0;
    static readonly string[] TrialMenu = { "Lumpia","Beef Tapa","Tocino","Lumpia","Tocino","Beef Tapa","Lumpia","Beef Tapa","Tocino" };
    public override void Spawned()
    {
        steady = Flag("-steadyArrivals");
        skip = Flag("-skipBlocked");
        matched = Flag("-rhythmTrial");
        comparison = steady || skip || matched || Flag("-crewBaseline") || practice;
    }
#else
    public override void Spawned() { steady = skip = false; }
#endif

    private void StepSchedule(GameManager game)
    {
        if (Rhythm == null || scheduledShift != game.ShiftNumber)
        {
            scheduledShift = game.ShiftNumber;
            Rhythm = comparison ? new DinerRhythm(steady, !skip) : new DinerRhythm(new System.Random(), game.Today, game.PairDay);
            reported = false;
        }
        float elapsed = DinerRhythm.Duration - game.timeRemaining;
        if (Rhythm.NeedsCheck(elapsed))
        {
            bool available = elapsed < DinerRhythm.Cutoff && customerPrefab && spawnPoint && orderWindow &&
                (Rhythm.Natural ? orderWindow.HasRoom :
                    !orderWindow.currentCustomer && HasAvailableTable() && Customer.CanOpen(Runner));
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            // Isolated route check: keep the last slot blocked until just before closing.
            if (ServiceBaseline.Automated && holdFinal && elapsed >= DinerRhythm.LastCall && elapsed < 149.8f)
                available = false;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            int attempts = Rhythm.Attempts;
#endif
            int slot = Rhythm.Advance(elapsed, available);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (slot >= 0) ServiceBaseline.Arrival("open");
            else if (Rhythm.Attempts > attempts) ServiceBaseline.Arrival(orderWindow && orderWindow.currentCustomer ? "window" : "capacity");
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (slot >= 0 || attempts != Rhythm.Attempts)
                Debug.Log(System.FormattableString.Invariant($"[Rhythm] day={scheduledShift} t={elapsed:F2} attempts={Rhythm.Attempts} slot={slot+1} pending={Rhythm.Pending+1} lost={Rhythm.Lost}"));
            if (available && slot >= 0 && practice && scheduledShift == 1)
            {
                practice = false;
                if (StageHandoff()) return;
            }
#endif
            if (slot >= 0) SpawnCustomer(slot);
        }
        if (!reported && elapsed >= DinerRhythm.Cutoff)
        {
            reported = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(System.FormattableString.Invariant($"[Rhythm] closed day={scheduledShift} natural={Rhythm.Natural} steady={steady} defer={Rhythm.Defer} admitted={Rhythm.Admitted} blocked={Rhythm.Blocked} blockedSeconds={Rhythm.BlockedSeconds:F2} recovered={Rhythm.Recovered} lost={Rhythm.Lost}"));
#endif
        }
    }
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
    readonly bool holdFinal = Flag("-probeLastCall");
#endif

    public override void FixedUpdateNetwork()
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (CrewProbe.TicketTrialEnabled) return;
#endif
        if (!HasStateAuthority || !GameManager.ActionsAllowed) return;
        var game = GameManager.Instance;
        if (!game) return;
        if (game.UsesArrivalSchedule) { StepSchedule(game); return; }
        Rhythm = null;
        int shift = GameManager.CurrentShift;
        if (scheduledShift != shift || !nextArrival.IsRunning)
        {
            scheduledShift = shift;
            nextArrival = TickTimer.CreateFromSeconds(Runner, spawnInterval);
            return;
        }
        if (!nextArrival.Expired(Runner)) return;
        nextArrival = TickTimer.CreateFromSeconds(Runner, spawnInterval);
        bool available = orderWindow && !orderWindow.currentCustomer && HasAvailableTable() && Customer.CanOpen(Runner);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        ServiceBaseline.Arrival(available ? "open" : orderWindow && orderWindow.currentCustomer ? "window" : "tables");
#endif
        if (available)
        {
            SpawnCustomer();
            // Put the second call close behind the first without changing the station count.
            if (game.currentLevel == 2 && shift == 1 && (game.Admissions == 1 || game.Admissions == 4))
                nextArrival = TickTimer.CreateFromSeconds(Runner, Random.Range(8f, 10f));
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool practice = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-crewHandoff") >= 0;

    // Start from a known dilemma. Leave every subsequent decision to the crew.
    public bool StageHandoff()
    {
        var game = GameManager.Instance;
        if (!game || !Object || !Object.IsValid || !HasStateAuthority || !game.IsServing ||
            game.currentLevel != 1 || game.ShiftNumber != 1 || !orderWindow || orderWindow.currentCustomer ||
            FindFirstObjectByType<Customer>()) return false;
        var seat = Table.allTables.Find(t => t && t.Runner == Runner && t.name == "DiningTable_2");
        var pass = Table.allTables.Find(t => t && t.Runner == Runner && !t.seatPosition);
        var hob = System.Array.Find(FindObjectsByType<Hob>(FindObjectsSortMode.None),
            h => h.Runner == Runner && h.name == "CookingHob_2");
        var lumpia = RecipeDatabase.Instance.GetRecipeByName("Lumpia");
        var tapa = RecipeDatabase.Instance.GetRecipeByName("Beef Tapa");
        if (!seat || !seat.IsAvailable() || !pass || pass.currentItem || !hob || hob.currentItem ||
            !lumpia || !lumpia.platedPrefab || !tapa || !tapa.rawPrefab) return false;

        var first = Runner.Spawn(customerPrefab, seat.seatPosition.position, Quaternion.identity).GetComponent<Customer>();
        first.Initialize(null, GuestExit);
        first.SetCustomerType(Customer.CustomerType.Standard);
        first.myOrder = lumpia.recipeName;
        first.assignedTable = seat;
        seat.currentOccupant = first;
        first.CurrentState = Customer.CustomerState.WaitingForFood;
        first.IssueRequest();
        first.Post(lumpia.recipeName);
        pass.SpawnCombinedItem(lumpia.platedPrefab);
        PlateRoutes.Refresh(Runner);

        var second = Runner.Spawn(customerPrefab, orderWindow.customerStandPoint.position, Quaternion.identity)
            .GetComponent<Customer>();
        second.Initialize(orderWindow, GuestExit);
        second.SetCustomerType(Flag("-choiceTrial") ? Customer.CustomerType.Karen : Customer.CustomerType.Standard);
        second.myOrder = tapa.recipeName;
        second.CurrentState = Customer.CustomerState.WaitingToOrder;
        orderWindow.TryAssignCustomer(second);
        hob.SpawnCombinedItem(tapa.rawPrefab);
        return true;
    }
#endif

    private bool HasAvailableTable()
    {
        foreach (var table in Table.allTables)
        {
            if (table && table.Runner == Runner && table.IsAvailable()) return true;
        }
        return false;
    }

    private void SpawnCustomer(int slot = -1)
    {
        if (customerPrefab == null || spawnPoint == null) return;

        // Count successful entries, independent of skipped slots and queue position.
        var game = GameManager.Instance;
        var chosenType = game.OpeningStandard ? Customer.CustomerType.Standard : game.NextGuest(Random.value);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (Application.isBatchMode && CrewProbe.LunchTrial) chosenType = game.NextGuest(.8f);
        if (ServiceBaseline.FixedDeck) chosenType = ServiceBaseline.GuestType;
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (slot >= 0 && matched)
            chosenType = slot == 5 ? Customer.CustomerType.VIP : Customer.CustomerType.Standard;
#endif
        // MIGRATION NOTE: Spawning via Fusion with onBeforeSpawned to configure properties before Spawned()
        NetworkObject netObj = Runner.Spawn(customerPrefab, spawnPoint.position, Quaternion.identity, null, (runner, obj) =>
        {
            Customer c = obj.GetComponent<Customer>();
            if (c != null)
            {
                c.customerType = chosenType;
                c.ApplyCustomerTypeAttributes();
            }
        });

        Customer customer = netObj.GetComponent<Customer>();
        if (customer != null)
        {
            customer.SetCustomerType(chosenType);
            game.ConfigureArrival(customer);
            game.Admit(customer);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (ServiceBaseline.FixedDeck) customer.myOrder = ServiceBaseline.Dish;
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (slot >= 0 && matched) customer.myOrder = TrialMenu[slot];
#endif
            if (orderWindow != null)
            {
                if (slot >= 0 && Rhythm.Natural)
                    orderWindow.JoinLine(customer, GuestExit);
                else
                {
                    orderWindow.TryAssignCustomer(customer);
                    customer.Initialize(orderWindow, GuestExit);
                }
            }
        }
    }
}
