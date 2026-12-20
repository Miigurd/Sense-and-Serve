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

    [Tooltip("The customer currently waiting at the window.")]
    public Customer currentCustomer;

    public override void FixedUpdateNetwork()
    {
        // AUTOMATIC RINGING REMOVED per game design:
        // When a customer is at the order window, it must NOT ring automatically.
        // The Mute Manager manually rings it through the Dispatch Monitor.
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
            if (c == null) continue;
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
        if (!GameManager.ActionsAllowed) return;
        Debug.Log("[OrderWindow] Waiter interacted with Order Window.");
        if (Object != null && Object.IsValid)
        {
            RPC_TakeOrder(GameManager.CurrentShift);
        }
        else
        {
            // Offline / Direct Play fallback
            Customer target = GetWaitingCustomer();
            if (target != null)
            {
                target.OnOrderTaken();
                if (target.CurrentState == Customer.CustomerState.Ordering)
                {
                    currentCustomer = null;
                }
            }
        }
    }

    // MIGRATION NOTE: Unified RPC attribute targets StateAuthority
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_TakeOrder(int shift)
    {
        if (!GameManager.Accepts(shift)) return;
        Customer target = GetWaitingCustomer();
        if (target != null)
        {
            Debug.Log($"[OrderWindow] Taking order for customer {target.name} ({target.myOrder})");
            target.OnOrderTaken();
            if (target.CurrentState == Customer.CustomerState.Ordering)
            {
                currentCustomer = null; 
            }
        }
        else
        {
            Debug.LogWarning("[OrderWindow] RPC_TakeOrder called but no customer found waiting!");
        }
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
