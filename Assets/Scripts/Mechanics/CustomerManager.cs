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
        if (orderWindow && !orderWindow.currentCustomer && HasAvailableTable()) SpawnCustomer();
    }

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
