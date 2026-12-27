using Fusion;
using UnityEngine;

public class HoldableItem : NetworkBehaviour
{
    [Tooltip("The name of the item, useful for debugging or logic (e.g. 'RawMeat').")]
    public string itemName;
    
    [Tooltip("What this item turns into when cooked successfully.")]
    public GameObject cookedPrefab;
    
    [Tooltip("What this item turns into if left on the stove too long!")]
    public GameObject burntPrefab;

    [Header("Chopping / Prep")]
    [Tooltip("What this item turns into when chopped on a cutting board.")]
    public GameObject choppedPrefab;
    
    [Tooltip("Number of chops required to fully prep this item.")]
    public int chopsRequired = 3;

    [Header("Plating Logic")]
    [Tooltip("If this item is cooked, what does it turn into when combined with a plate?")]
    public GameObject platedPrefab;
    
    [Tooltip("Is this item an empty plate used for combining?")]
    public bool isEmptyPlate = false;

    /// <summary>
    /// Checks whether an item is a plate or plated dish (e.g. Plated Beef Tapa, EmptyPlate).
    /// </summary>
    public static bool IsPlatedDish(HoldableItem item)
    {
        if (item == null) return false;
        if (item.isEmptyPlate) return true;
        if (!string.IsNullOrEmpty(item.itemName) && item.itemName.IndexOf("Plated", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        if (item.gameObject != null && item.gameObject.name.IndexOf("Plated", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        return false;
    }

    public bool isPlated => IsPlatedDish(this);

    [Header("Inventory & Restock")]
    [Tooltip("Is this a restock supply box used to refill ingredient crates?")]
    public bool isRestockBox = false;

    // MIGRATION NOTE: NGO used TrySetParent which breaks Fusion physics. 
    // We now use a networked ParentId and snap position visually in Render().
    [Networked] public NetworkId ParentId { get; set; }

    // Preserve the silhouette after all recipes turn into the same disposable ash.
    public enum BurnShape { None, Rolls, Strips, Slices }
    [Networked] public BurnShape Scorch { get; set; }

    public override void Render()
    {
        if (ParentId.IsValid)
        {
            if (Runner.TryFindObject(ParentId, out NetworkObject parentObj))
            {
                // Is this a player holding it?
                var playerInteract = parentObj.GetComponent<PlayerInteract>();
                if (playerInteract != null && playerInteract.holdPoint != null)
                {
                    transform.position = playerInteract.holdPoint.position;
                    transform.rotation = playerInteract.holdPoint.rotation;
                    return;
                }

                // Or is it sitting on an appliance?
                var appliance = parentObj.GetComponent<Appliance>();
                if (appliance != null && appliance.itemAnchor != null)
                {
                    transform.position = appliance.itemAnchor.position;
                    transform.rotation = appliance.itemAnchor.rotation;
                }
            }
        }
    }
}
