using Fusion;
using UnityEngine;
using System.Collections.Generic;

public class Table : Appliance
{
    [Tooltip("Where the customer sits when eating at this table.")]
    public Transform seatPosition;

    [Networked, HideInInspector]
    private Customer _networkedCurrentOccupant { get; set; }
    private Customer _offlineCurrentOccupant;

    public Customer currentOccupant
    {
        get
        {
            try
            {
                if (Object != null && Object.IsValid)
                    return _networkedCurrentOccupant;
            }
            catch { }
            return _offlineCurrentOccupant;
        }
        set
        {
            try
            {
                if (Object != null && Object.IsValid)
                {
                    _networkedCurrentOccupant = value;
                    return;
                }
            }
            catch { }
            _offlineCurrentOccupant = value;
        }
    }

    [Networked, HideInInspector]
    private NetworkString<_32> _networkedDesignatedOrder { get; set; }
    private string _offlineDesignatedOrder = "";

    public string designatedOrder
    {
        get
        {
            try
            {
                if (Object != null && Object.IsValid)
                    return _networkedDesignatedOrder.ToString();
            }
            catch { }
            return _offlineDesignatedOrder;
        }
        set
        {
            string safeVal = value ?? "";
            try
            {
                if (Object != null && Object.IsValid)
                {
                    _networkedDesignatedOrder = safeVal;
                    return;
                }
            }
            catch { }
            _offlineDesignatedOrder = safeVal;
        }
    }

    // Static list of all tables in the restaurant so the CustomerManager can easily find them!
    public static List<Table> allTables = new List<Table>();

    void OnEnable()
    {
        if (!allTables.Contains(this))
        {
            allTables.Add(this);
        }
    }

    void OnDisable()
    {
        allTables.Remove(this);
    }

    public Customer GetCurrentOccupant()
    {
        if (!GameManager.ActionsAllowed) return currentOccupant;
        // 1. If an occupant is already assigned, validate that it is still active and assigned to this table
        Customer occ = currentOccupant;
        if (occ != null)
        {
            if (occ.CurrentState == Customer.CustomerState.Leaving ||
                (occ.assignedTable != null && occ.assignedTable != this))
            {
                currentOccupant = null;
            }
            else
            {
                return occ;
            }
        }

        // 2. Look for any active customer assigned to THIS table
        var customers = UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None);
        for (int i = 0; i < customers.Length; i++)
        {
            var c = customers[i];
            if (c == null) continue;
            if (c.assignedTable == this && c.CurrentState != Customer.CustomerState.Leaving)
            {
                currentOccupant = c;
                return c;
            }
        }

        // 3. Physical proximity fallback ONLY for seated customers (WaitingForFood or Eating)
        // Strictly ignore customers walking to window, waiting to order, ordering, or walking across room
        for (int i = 0; i < customers.Length; i++)
        {
            var c = customers[i];
            if (c == null) continue;
            if (c.assignedTable != null && c.assignedTable != this) continue;
            if (c.CurrentState != Customer.CustomerState.WaitingForFood && c.CurrentState != Customer.CustomerState.Eating) continue;

            if (seatPosition != null && Vector3.Distance(c.transform.position, seatPosition.position) < 1.4f)
            {
                currentOccupant = c;
                c.assignedTable = this;
                return c;
            }
        }

        return null;
    }

    public void DesignateOrder(string dishName)
    {
        if (!GameManager.ActionsAllowed) return;
        string safeDish = dishName ?? "";
        designatedOrder = safeDish;

        var occ = GetCurrentOccupant();
        if (occ != null)
        {
            occ.DesignateOrder(safeDish);
        }

        if (Runner != null && Runner.IsRunning)
        {
            if (HasStateAuthority)
            {
                RPC_BroadcastDesignatedTableOrder(safeDish);
            }
            else
            {
                RPC_DesignateTableOrder(safeDish, GameManager.CurrentShift);
            }
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_DesignateTableOrder(string dishName, int shift)
    {
        if (!GameManager.Accepts(shift)) return;
        string safeDish = dishName ?? "";
        designatedOrder = safeDish;
        RPC_BroadcastDesignatedTableOrder(safeDish);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_BroadcastDesignatedTableOrder(string dishName)
    {
        string safeDish = dishName ?? "";
        designatedOrder = safeDish;
        var occ = GetCurrentOccupant();
        if (occ != null)
        {
            occ.designatedOrder = safeDish;
            occ.SetFoodImageVisible(safeDish);
        }
    }

    public bool IsAvailable()
    {
        return seatPosition != null && GetCurrentOccupant() == null;
    }

    internal override void ResetForShift()
    {
        base.ResetForShift();
        currentOccupant = null;
        designatedOrder = "";
    }

    protected override void OnItemPlaced(HoldableItem item)
    {
        base.OnItemPlaced(item);

        if (!HasStateAuthority || !item || currentItem != item) return;

        // Only an explicit seat assignment can authorize service. Proximity is for UI lookup.
        var customer = currentOccupant;
        if (seatPosition && customer && customer.TryReceiveFood(this, item))
        {
            currentItem = null;
            Runner.Despawn(item.Object);
            TriggerPlateAudio(PlateAudioAction.ServeSuccess, lastInteractingPlayer);
            return;
        }

        if (HoldableItem.IsPlatedDish(item))
        {
            TriggerPlateAudio(PlateAudioAction.Place, lastInteractingPlayer);
        }
    }
}
