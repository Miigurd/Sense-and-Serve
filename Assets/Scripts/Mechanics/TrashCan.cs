using Fusion;
using UnityEngine;

public class TrashCan : Appliance
{
    public override void Interact(PlayerInteract player)
    {
        if (HasStateAuthority)
        {
            ProcessInteraction(player);
        }
        else
        {
            RPC_Interact(player);
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_Interact(PlayerInteract player)
    {
        ProcessInteraction(player);
    }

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
