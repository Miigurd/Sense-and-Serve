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
