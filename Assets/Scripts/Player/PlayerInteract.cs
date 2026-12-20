using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : NetworkBehaviour
{
    [Tooltip("The empty GameObject where the player physically holds items.")]
    public Transform holdPoint;
    
    // MIGRATION NOTE: State Authority (Server) updates this, so it must be [Networked]
    [Networked, HideInInspector]
    public HoldableItem heldItem { get; set; }

    private void Update()
    {
        // MIGRATION NOTE: IsOwner becomes HasInputAuthority for reading local button presses
        if (!HasInputAuthority) return;

        // Use Spacebar to interact with objects in the world
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            InteractWithClosest();
    }

    public void InteractWithClosest()
    {
        if (!GameManager.ActionsAllowed) return;
        // Cast a sphere at waist height in front of the player to find interactables
        Vector3 searchCenter = transform.position + Vector3.up * 0.5f + transform.forward * 0.6f;
        Collider[] hits = Physics.OverlapSphere(searchCenter, 1.8f);

        float closestDistance = float.MaxValue;
        IInteractable closestInteractable = null;

        // Find the closest one if there are multiple
        foreach (var hit in hits)
        {
            IInteractable interactable = hit.GetComponent<IInteractable>() ?? hit.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestInteractable = interactable;
                }
            }
        }

        // Interact with the closest object found
        if (closestInteractable != null)
        {
            closestInteractable.Interact(this);
        }
    }
}
