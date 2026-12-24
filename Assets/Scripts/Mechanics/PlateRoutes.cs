using System.Linq;
using Fusion;
using UnityEngine;

// A route is advice. It never authorizes payment or inspects the private recipe.
internal static class PlateRoutes
{
    internal static HoldableItem Source(NetworkRunner runner, PlayerInteract.Command kind)
    {
        if (kind == PlayerInteract.Command.RoutePass)
        {
            var pass = Table.allTables.Find(t => t && !t.seatPosition && t.Object &&
                t.Object.IsValid && t.Runner == runner);
            return pass && pass.currentItem && pass.currentItem.ParentId == pass.Object.Id ? pass.currentItem : null;
        }
        foreach (var owner in runner.ActivePlayers)
        {
            if (!runner.TryGetPlayerObject(owner, out var obj) || !obj || !obj.IsValid ||
                !obj.TryGetComponent<NetworkPlayerController>(out var player) || player.Role != PlayerRole.Blind)
                continue;
            var held = obj.GetComponent<PlayerInteract>().heldItem;
            if (held && held.ParentId == obj.Id) return held;
        }
        return null;
    }

    internal static void Refresh(NetworkRunner runner, Customer redirect = null, HoldableItem plate = null)
    {
        if (!runner || !runner.IsServer) return;
        var pass = Source(runner, PlayerInteract.Command.RoutePass);
        var held = Source(runner, PlayerInteract.Command.RouteHands);
        var passRecipe = Customer.Plate(pass);
        var heldRecipe = Customer.Plate(held);
        var tickets = Object.FindObjectsByType<Customer>(FindObjectsSortMode.None)
            .Where(c => c.Object && c.Object.IsValid && c.Runner == runner && c.Open)
            .OrderByDescending(c => c.Reply == Customer.KitchenReply.Next)
            .ThenByDescending(c => c.Priority).ThenBy(c => c.Ticket).ToArray();

        bool Fits(Customer c, RecipeData recipe) => recipe && c.Posted.ToString() == recipe.recipeName;
        if (redirect && (!plate || !Fits(redirect, Customer.Plate(plate)))) return;

        // Reserve an explicit redirect first. Preserve the other plate's previous
        // assignment when possible, then allocate any remaining matching tickets.
        Customer Reserve(HoldableItem item, RecipeData recipe)
        {
            if (!item || !recipe) return null;
            if (redirect && item == plate) return redirect;
            return tickets.FirstOrDefault(c => c != redirect && c.RoutedPlate == item.Object.Id && Fits(c, recipe));
        }
        var inHand = Reserve(held, heldRecipe);
        var onPass = Reserve(pass, passRecipe);
        if (!inHand) inHand = tickets.FirstOrDefault(c => c != onPass && Fits(c, heldRecipe));
        if (!onPass) onPass = tickets.FirstOrDefault(c => c != inHand && Fits(c, passRecipe));
        foreach (var c in tickets)
            c.RoutedPlate = c == inHand ? held.Object.Id : c == onPass ? pass.Object.Id : default;
    }
}
