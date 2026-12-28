using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class OrderWindow : NetworkBehaviour, IInteractable
{
    [Tooltip("The GlowingPing prefab so the blind player can 'hear' the window ringing.")]
    public GameObject pingVisualPrefab;
    
    [Tooltip("How often the window rings (in seconds) when a customer is waiting.")]
    public float pingInterval = 2f;
    [Networked] private float pingTimer { get; set; }

    [Tooltip("The transform where the customer should stand when ordering.")]
    public Transform customerStandPoint;
    public Transform[] queueSpots;

    [Tooltip("The customer currently waiting at the window.")]
    public Customer currentCustomer;

    // Only the host moves guests. A guest giving their order keeps the front
    // spot until they start walking to the table, but no longer counts as waiting.
    public const int Capacity = 4;
    readonly List<Customer> line = new(Capacity);
    public bool HasRoom => line.Count < Capacity;
    [Networked] public int WaitingCount { get; private set; }
    [Networked] public int Walkouts { get; private set; }
    [Networked] public NetworkBool AtCapacity { get; private set; }

    internal void JoinLine(Customer guest, Transform exit)
    {
        line.Add(guest);
        guest.Initialize(this, exit, line.Count);
        RefreshLine();
    }

    internal Vector3 Spot(int position)
    {
        if (queueSpots != null && position >= 1 && position <= queueSpots.Length && queueSpots[position-1])
            return queueSpots[position-1].position;
        // Keep the tail on the dining floor, away from the Banquet tables.
        Vector3 direction = gameObject.scene.name switch
        {
            "Level2" => Vector3.right,
            "Level3" => Quaternion.Euler(0, 20, 0) * Vector3.right,
            _ => Vector3.left
        };
        return customerStandPoint.position + direction * (1.35f * (position - 1));
    }

    internal void ClearLine()
    {
        line.Clear();
        currentCustomer = null;
        WaitingCount = Walkouts = 0;
        AtCapacity = false;
    }

    internal void RemoveGuest(Customer guest, bool abandoned = false)
    {
        if (!line.Remove(guest)) return;
        if (abandoned) Walkouts++;
        RefreshLine();
    }

    void RefreshLine()
    {
        bool ordering = line.Count > 0 && line[0].CurrentState == Customer.CustomerState.Ordering;
        WaitingCount = line.Count - (ordering ? 1 : 0);
        currentCustomer = ordering || line.Count == 0 ? null : line[0];
        for (int i = 0; i < line.Count; i++)
            if (line[i].LinePosition != i + 1) line[i].MoveInLine(i + 1);
    }

    internal bool CanTake(Customer guest)
    {
        if (guest != currentCustomer || guest.CurrentState != Customer.CustomerState.WaitingToOrder ||
            !Customer.CanOpen(Runner)) return false;
        foreach (var table in Table.allTables)
            if (table && table.Runner == Runner && table.IsAvailable()) return true;
        return false;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || !GameManager.ActionsAllowed) return;
        // Never ring automatically. The Manager decides when to dispatch.
        AtCapacity = WaitingCount > 0 && currentCustomer &&
            currentCustomer.CurrentState == Customer.CustomerState.WaitingToOrder && !CanTake(currentCustomer);
    }

    /// <summary>
    /// Explicit manual ring triggered by Mute Manager via Dispatch Monitor.
    /// </summary>
    public void ManualRing()
    {
        if (!GameManager.ActionsAllowed) return;
        if (Object != null && Object.IsValid)
        {
            RPC_SpawnPing(transform.position + Vector3.up * 1.0f);
        }
        else if (pingVisualPrefab != null)
        {
            Instantiate(pingVisualPrefab, transform.position + Vector3.up * 1.0f, Quaternion.identity);
        }
    }

    public bool TryAssignCustomer(Customer customer)
    {
        if (GameManager.ActionsAllowed && currentCustomer == null)
        {
            currentCustomer = customer;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Gets the customer waiting at the window, dynamically falling back to nearby customers.
    /// </summary>
    public Customer GetWaitingCustomer()
    {
        if (!GameManager.ActionsAllowed) return currentCustomer;
        if (currentCustomer != null && (currentCustomer.CurrentState == Customer.CustomerState.WaitingToOrder || currentCustomer.CurrentState == Customer.CustomerState.WalkingToWindow))
        {
            return currentCustomer;
        }

        // Dynamically find any customer in front of or pathing to this window
        var allCustomers = UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None);
        Customer best = null;
        float bestDist = float.MaxValue;
        Vector3 windowPos = customerStandPoint != null ? customerStandPoint.position : transform.position;

        foreach (var c in allCustomers)
        {
            if (!c || !c.Object || !c.Object.IsValid || c.Runner != Runner) continue;
            if (c.CurrentState == Customer.CustomerState.WaitingToOrder || c.CurrentState == Customer.CustomerState.WalkingToWindow)
            {
                float d = Vector3.Distance(c.transform.position, windowPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
        }

        if (best != null)
        {
            currentCustomer = best;
            return best;
        }

        return currentCustomer;
    }

    public void Interact(PlayerInteract player)
    {
        if (player) player.Send(this);
    }

    internal void TakeOrder(NetworkId expected)
    {
        var target = currentCustomer;
        if (!target || !target.Object || !target.Object.IsValid || target.Object.Id != expected ||
            target.CurrentState != Customer.CustomerState.WaitingToOrder) return;
        target.OnOrderTaken();
        if (target.CurrentState != Customer.CustomerState.Ordering) return;
        if (line.Count > 0) RefreshLine();
        else currentCustomer = null;
    }

    // MIGRATION NOTE: Unified RPC attribute targets all clients
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_SpawnPing(Vector3 position)
    {
        if (pingVisualPrefab != null)
        {
            Instantiate(pingVisualPrefab, position, Quaternion.identity);
        }
    }
}
