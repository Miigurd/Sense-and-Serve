using Fusion;
using UnityEngine;

public class CustomerManager : NetworkBehaviour
{
    [Tooltip("The Customer prefab to spawn.")]
    public GameObject customerPrefab;
    
    [Tooltip("The Transform where customers enter and exit the restaurant.")]
    public Transform spawnPoint;
    
    [Tooltip("The Order Window that customers will walk to.")]
    public OrderWindow orderWindow;

    [Tooltip("Time between customer spawns.")]
    public float spawnInterval = 15f;

    private int scheduledShift;
    private TickTimer nextArrival;

    public override void FixedUpdateNetwork()
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (CrewProbe.TicketTrialEnabled) return;
#endif
        if (!HasStateAuthority || !GameManager.ActionsAllowed) return;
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (available && practice && shift == 1 && GameManager.Instance.currentLevel == 1)
        {
            practice = false;
            if (StageHandoff()) return;
        }
#endif
        if (available) SpawnCustomer();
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
        first.Initialize(null, spawnPoint);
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
        second.Initialize(orderWindow, spawnPoint);
        second.SetCustomerType(Customer.CustomerType.Standard);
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
            if (table.IsAvailable()) return true;
        }
        return false;
    }

    private void SpawnCustomer()
    {
        if (customerPrefab == null || spawnPoint == null) return;

        // Roll customer event type
        Customer.CustomerType chosenType = Customer.CustomerType.Standard;
        float roll = Random.value;
        if (roll < 0.25f)
        {
            chosenType = Customer.CustomerType.Karen;
        }
        else if (roll < 0.40f)
        {
            chosenType = Customer.CustomerType.VIP;
        }
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (ServiceBaseline.FixedDeck) chosenType = ServiceBaseline.GuestType;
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
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (ServiceBaseline.FixedDeck) customer.myOrder = ServiceBaseline.Dish;
#endif

            if (orderWindow != null)
            {
                // The OrderWindow officially takes ownership of them while they wait
                orderWindow.TryAssignCustomer(customer);
                
                // Tell the customer where to go!
                customer.Initialize(orderWindow, spawnPoint);
            }
        }
    }
}
