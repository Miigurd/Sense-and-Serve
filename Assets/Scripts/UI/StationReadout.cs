using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Cache scene stations, never the guest or food occupying them.
internal sealed class StationReadout
{
    private readonly Table[] seats = Table.allTables.Where(t => t && t.seatPosition).OrderBy(t => t.name).ToArray();
    private readonly Appliance[] stations = Object.FindObjectsByType<Appliance>(FindObjectsSortMode.None)
        .OrderBy(a => a.name).ToArray();
    private readonly List<string> parts = new();
    private readonly IngredientCrate[] crates;
    private RecipeData special;
    private int menuDay;

    internal StationReadout() => crates = stations.OfType<IngredientCrate>().ToArray();

    internal readonly List<string> Rows = new();

    internal void Refresh(PlayerRole role)
    {
        Rows.Clear();
        parts.Clear();
        if (role == PlayerRole.Mute)
        {
            foreach (var table in seats)
            {
                if (!table || !table.Object || !table.Object.IsValid) continue;
                var c = table.currentOccupant;
                string state = !c || !c.Object || !c.Object.IsValid ? "free" :
                    c.CurrentState == Customer.CustomerState.WaitingForFood ? $"{Mathf.CeilToInt(c.currentPatience)}s" :
                    c.CurrentState == Customer.CustomerState.Eating ? "eating" : "seating";
                parts.Add(table.name.Replace("DiningTable_", "T") + " " + state);
            }
            Flush("Seats");
        }
        if (role != PlayerRole.Deaf) return;
        var game = GameManager.Instance;
        if (game && game.Today.Kind == RestaurantEventKind.FeaturedDish)
        {
            if (menuDay != game.ShiftNumber)
            {
                special = RecipeDatabase.Instance.GetRecipeByName(game.Today.Dish.ToString());
                menuDay = game.ShiftNumber;
            }
            if (special)
            {
                int count = special.Portions(crates);
                Rows.Add($"Special / {special.recipeName} / {count} in crates" + (count <= 2 ? " / Low" : ""));
            }
        }
        foreach (var a in stations)
        {
            if (!a || !a.Object || !a.Object.IsValid) continue;
            string status = a switch
            {
                Hob hob => hob.QueueStatus,
                CookingPot pot => pot.QueueStatus,
                CuttingBoard board when board.currentItem =>
                    $"{board.currentItem.itemName} {board.currentChops}/{board.targetChops}",
                _ => ""
            };
            if (status.Length > 0)
                parts.Add(a.name.Replace("CookingHob_", "H").Replace("CuttingBoard", "Board")
                    .Replace("CookingPot", "Pot") + " " + status);
        }
        if (parts.Count == 0) parts.Add("No active prep");
        Flush("Kitchen");
        foreach (var a in stations)
        {
            if (a is not IngredientCrate crate || !crate || !crate.Object || !crate.Object.IsValid ||
                !crate.ingredientPrefab || crate.isInfiniteStock) continue;
            parts.Add(crate.ingredientPrefab.name + " " + crate.currentStock);
        }
        Flush("Stock");
        if (stations.Any(a => a is IngredientCrate c && c && c.Object && c.Object.IsValid &&
            !c.isInfiniteStock && c.currentStock == 0))
            Rows.Add($"Empty crate   /   Restock box ${RestockStation.BulkCost}");
    }

    private void Flush(string title)
    {
        string line = title;
        foreach (var part in parts)
        {
            if (line.Length + part.Length > 54)
            {
                Rows.Add(line);
                line = "";
            }
            line += "   " + part;
        }
        Rows.Add(line);
        parts.Clear();
    }
}
