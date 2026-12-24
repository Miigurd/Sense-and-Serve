using System;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEngine;
using Object = UnityEngine.Object;

// Called by ServiceRuleChecks inside each offline Fusion kitchen.
public static class RemoteActionChecks
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static PlayerInteract.Request Capture(PlayerInteract actor, NetworkBehaviour target,
        PlayerInteract.Command kind = PlayerInteract.Command.Use) =>
        (PlayerInteract.Request)typeof(PlayerInteract).GetMethod("Capture", Private)
            .Invoke(actor, new object[] { target, kind });

    private static void Submit(PlayerInteract actor, NetworkBehaviour target,
        PlayerInteract.Request request, PlayerRef sender) =>
        typeof(PlayerInteract).GetMethod("Perform", Private)
            .Invoke(actor, new object[] { sender, target, request });

    public static void Verify(PlayerInteract player, Table table, GameObject playerPrefab)
    {
        var runner = player.Runner;
        var sender = runner.LocalPlayer;
        var game = GameManager.Instance;
        var crate = Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None)
            .First(c => !c.isInfiniteStock && c.ingredientPrefab);
        var approach = crate.transform.position - Vector3.forward;
        crate.currentStock = 1;
        player.transform.position = approach + Vector3.right * 20;
        Physics.SyncTransforms();
        var far = Capture(player, crate);
        Submit(player, crate, far, sender);
        player.transform.position = approach;
        Physics.SyncTransforms();
        Submit(player, crate, far, sender);
        Submit(player, crate, Capture(player, crate), PlayerRef.FromIndex(12));
        var late = Capture(player, crate);
        late.Tick -= 10000;
        Submit(player, crate, late, sender);
        var old = Capture(player, crate);
        old.Shift--;
        Submit(player, crate, old, sender);
        Check(!player.heldItem && crate.currentStock == 1, "Invalid pickup changed stock");

        var controller = player.GetComponent<NetworkPlayerController>();
        controller.Role = PlayerRole.Deaf;
        var wrongRole = Capture(player, table, PlayerInteract.Command.Designate);
        wrongRole.Recipe = "Lumpia";
        Submit(player, table, wrongRole, sender);
        Check(string.IsNullOrEmpty(table.designatedOrder), "Non-manager designated an order");
        controller.Role = PlayerRole.Mute;
        table.DesignateOrder("Unknown");
        Check(string.IsNullOrEmpty(table.designatedOrder), "Invalid dish accepted");
        table.DesignateOrder("Lumpia");
        Check(table.designatedOrder == "Lumpia", "Manager designation failed");
        table.DesignateOrder("");

        // Single mode supplies one real PlayerRef. Rebind it between two avatar
        // requests captured against the same last unit, without a simulation tick.
        var other = runner.Spawn(playerPrefab, approach, Quaternion.identity, sender).GetComponent<PlayerInteract>();
        Physics.SyncTransforms();
        var first = Capture(player, crate);
        var second = Capture(other, crate);
        Submit(other, crate, second, sender);
        Check(!other.heldItem && crate.currentStock == 1, "Unregistered avatar took stock");
        Submit(player, crate, first, sender);
        Check(player.heldItem && crate.currentStock == 0, "First pickup failed");
        Submit(player, crate, first, sender);
        runner.SetPlayerObject(sender, other.Object);
        Submit(other, crate, second, sender);
        Check(player.heldItem && !other.heldItem && crate.currentStock == 0, "Duplicate last-unit pickup");
        runner.SetPlayerObject(sender, player.Object);
        runner.Despawn(other.Object);
        var item = player.heldItem;
        player.heldItem = null;
        runner.Despawn(item.Object);

        var station = Object.FindFirstObjectByType<RestockStation>();
        player.transform.position = station.transform.position - Vector3.forward;
        Physics.SyncTransforms();
        int before = game.teamScore;
        var purchase = Capture(player, station);
        Submit(player, station, purchase, sender);
        Check(player.heldItem && game.teamScore == before - station.orderCost, "Purchase failed");
        item = player.heldItem;
        player.heldItem = null;
        runner.Despawn(item.Object);
        Submit(player, station, purchase, sender);
        Check(!player.heldItem && game.teamScore == before - station.orderCost, "Replay charged twice");
        game.teamScore = before;
        Debug.Log($"[PASS] Level {game.currentLevel} ownership, range, replay, role and last-unit checks");
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}
