using Fusion;
using System.Collections.Generic;

public enum RestaurantEventKind { Normal, FeaturedDish, Lunch, SupplierDelay, HobFault }

public struct RestaurantEvent : INetworkStruct
{
    public RestaurantEventKind Kind;
    public int Day;
    public NetworkString<_32> Dish;

    public const int Resume = 100;
    public bool Strong => Day == 3;
    public int Start => Kind == RestaurantEventKind.Lunch ? 35 : 0;
    public const int RepairCost = 15;
    public int DeliverySeconds => Kind == RestaurantEventKind.SupplierDelay ? (Strong ? 15 : 10) : 0;
    public int End => Kind == RestaurantEventKind.Lunch ? 75 :
        Kind == RestaurantEventKind.HobFault ? (Strong ? 60 : 40) : (int)DinerRhythm.Duration;
    public int OpeningPortions;
    public float FeatureChance => Strong ? .62f : .50f;
    public int PatienceCost => Strong ? 8 : 5;
    public bool Active(float elapsed) => Kind != RestaurantEventKind.Normal && elapsed >= Start && elapsed < End;

    // Only events with a functioning guest rule can enter the pool.
    // The host makes one draw at results and promotes that same snapshot on restart.
    public static RestaurantEvent Draw(int level, int day, RestaurantEventKind previous,
        System.Random random, List<RecipeData> menu,
        RestaurantEventKind? fixedPick = null, IngredientCrate[] crates = null,
        bool hasTerminal = false, bool spareHob = false)
    {
        var plan = new RestaurantEvent { Day = day };
        if (day < 2 || day > 3 || level < 1 || level > 3 || menu == null) return plan;
        var dishes = Eligible(menu);
        if (dishes.Count == 0) return plan;

        var candidates = crates == null ? dishes : dishes.FindAll(r => r.Portions(crates) > 0);
        var pool = new List<RestaurantEventKind>();
        if (dishes.Count > 1 && candidates.Count > 0) pool.Add(RestaurantEventKind.FeaturedDish);
        pool.Add(RestaurantEventKind.Lunch);
        if (level >= 2 && hasTerminal) pool.Add(RestaurantEventKind.SupplierDelay);
        if (level >= 2 && spareHob) pool.Add(RestaurantEventKind.HobFault);
        pool.Remove(previous);
        if (pool.Count == 0) return plan;
        var pick = fixedPick ?? pool[random.Next(pool.Count)];
        if (!pool.Contains(pick)) return plan;
        plan.Kind = pick;
        if (pick == RestaurantEventKind.FeaturedDish)
        {
            var recipe = candidates[fixedPick.HasValue ? 0 : random.Next(candidates.Count)];
            plan.Dish = recipe.recipeName;
            plan.OpeningPortions = crates == null ? 0 : recipe.Portions(crates);
        }
        return plan;
    }

    internal static List<RecipeData> Eligible(List<RecipeData> menu)
    {
        var seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        return menu.FindAll(r => r && r.rawPrefab && r.cookedPrefab && r.platedPrefab &&
            !string.IsNullOrWhiteSpace(r.recipeName) && r.recipeName.Length <= 32 && seen.Add(r.recipeName));
    }

    public string Title => Kind switch
    {
        RestaurantEventKind.FeaturedDish => $"Dish of the Day / {Dish}",
        RestaurantEventKind.Lunch => "Lunch Break Crowd",
        RestaurantEventKind.SupplierDelay => "Supplier delay",
        RestaurantEventKind.HobFault => "Hob 1 out of service",
        _ => "Normal service"
    };

    public string Briefing => Kind switch
    {
        RestaurantEventKind.FeaturedDish => $"All shift / {(Strong ? "High" : "Extra")} demand / Crates cover {OpeningPortions}",
        RestaurantEventKind.Lunch => $"2:25 to 1:45 / More guests, standard queue time -{PatienceCost}s",
        RestaurantEventKind.SupplierDelay => $"All shift / Collect at Restock {DeliverySeconds}s after paying",
        RestaurantEventKind.HobFault => $"Free repair in {End}s / Fix now at Hob 1 for ${RepairCost}",
        _ => "Regular orders and patience all shift"
    };

    public string Reminder(float elapsed)
    {
        if (Kind == RestaurantEventKind.Lunch && elapsed >= End && elapsed < Resume)
            return "Lunch over / Clear the line";
        if (Kind == RestaurantEventKind.Normal || elapsed >= End) return "";
        if (Kind == RestaurantEventKind.SupplierDelay) return $"Restock / {DeliverySeconds}s delivery";
        if (Kind == RestaurantEventKind.HobFault) return $"Hob 1 / Repair in {UnityEngine.Mathf.CeilToInt(End - elapsed)}s or ${RepairCost} now";
        if (elapsed < Start) return $"{Title} in {UnityEngine.Mathf.CeilToInt(Start - elapsed)}s";
        return Kind == RestaurantEventKind.Lunch
            ? $"Lunch / -{PatienceCost}s queue patience / {UnityEngine.Mathf.CeilToInt(End - elapsed)}s left"
            : Title;
    }

    public float QueueBudget(Customer.CustomerType type, float elapsed) =>
        Customer.LinePatience - (Kind == RestaurantEventKind.Lunch && Active(elapsed) &&
            type == Customer.CustomerType.Standard ? PatienceCost : 0);

    public void Apply(Customer guest, float elapsed, float roll, FeaturedDemand demand)
    {
        if (!guest.HasStateAuthority || guest.customerType != Customer.CustomerType.Standard || !Active(elapsed)) return;
        if (Kind == RestaurantEventKind.FeaturedDish && demand != null)
            guest.myOrder = demand.Next(guest.myOrder, roll);
    }
}

// One instance per host shift. Other guest types neither consume a draw nor reset the streak.
public sealed class FeaturedDemand
{
    private readonly string special;
    private readonly List<string> others = new();
    private readonly float chance;
    private int streak;

    public FeaturedDemand(RestaurantEvent plan, List<RecipeData> menu)
    {
        if (plan.Kind != RestaurantEventKind.FeaturedDish || menu == null) return;
        string name = plan.Dish.ToString();
        foreach (var recipe in RestaurantEvent.Eligible(menu))
        {
            if (recipe.recipeName == name) special = name;
            else others.Add(recipe.recipeName);
        }
        chance = plan.FeatureChance;
    }

    public string Next(string ordinary, float roll)
    {
        if (special == null || others.Count == 0) return ordinary;
        float weight = streak < 2 ? chance : 0f;
        if (roll < weight)
        {
            streak++;
            return special;
        }
        streak = 0;
        // Divide the remaining probability evenly. Exclude the special from this draw.
        int index = (int)((roll - weight) * others.Count / (1f - weight));
        return others[System.Math.Min(index, others.Count - 1)];
    }
}
