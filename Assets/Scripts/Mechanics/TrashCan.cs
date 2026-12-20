using Fusion;
using UnityEngine;

public class TrashCan : Appliance
{
    protected override void ProcessInteraction(PlayerInteract player)
    {
        if (player == null || player.heldItem == null) return;

        // Never throw away clean, empty plates
        if (player.heldItem.isEmptyPlate) return;

        // Discard the held item from player's hands
        Runner.Despawn(player.heldItem.Object);
        player.heldItem = null;
    }
}
