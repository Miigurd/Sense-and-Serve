using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Fusion;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ShiftLifecycleChecks
{
    [MenuItem("SenseAndServe/Verify Shift Lifecycle (Play Mode)")]
    public static async void Run()
    {
        Check(Application.isPlaying && SceneManager.GetActiveScene().buildIndex == 0 &&
              !Object.FindFirstObjectByType<NetworkRunner>(), "Start in a fresh MainMenu Play session");
        var go = new GameObject("Offline shift verification");
        Object.DontDestroyOnLoad(go);
        var runner = go.AddComponent<NetworkRunner>();
        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.Single, Scene = SceneRef.FromIndex(2),
            SceneManager = go.AddComponent<NetworkSceneManagerDefault>()
        });
        Check(result.Ok, result.ToString());
        await Until(() => GameManager.Instance && GameManager.Instance.Object &&
            GameManager.Instance.Object.IsValid && GameManager.Instance.IsServing, 90);

        var game = GameManager.Instance;
        var arrivals = Object.FindFirstObjectByType<CustomerManager>();
        var window = arrivals.orderWindow;
        var table = Table.allTables.First(t => t.seatPosition && !t.currentOccupant);
        var hob = Object.FindFirstObjectByType<Hob>();
        var board = Object.FindFirstObjectByType<CuttingBoard>();
        var pot = Object.FindFirstObjectByType<CookingPot>();
        var crates = Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None)
            .Where(c => !c.isInfiniteStock).ToArray();
        Check(crates.Length > 0 && game.ShiftNumber == 1, "Invalid opening state");
        foreach (var crate in crates) crate.currentStock = 2;
        game.teamScore = 75;

        var player = runner.Spawn(Asset("Characters/Player"), Vector3.zero, Quaternion.identity,
            runner.LocalPlayer).GetComponent<PlayerInteract>();
        runner.SetPlayerObject(runner.LocalPlayer, player.Object);
        player.GetComponent<NetworkPlayerController>().Role = PlayerRole.Mute;
        void Approach(Appliance station)
        {
            player.transform.position = station.transform.position - Vector3.forward;
            Physics.SyncTransforms();
        }
        void Hold(string food)
        {
            Check(!player.heldItem, "Hands still full");
            player.heldItem = runner.Spawn(Asset("Food/" + food)).GetComponent<HoldableItem>();
            player.heldItem.ParentId = player.Object.Id;
        }

        Customer Guest()
        {
            var c = runner.Spawn(arrivals.customerPrefab, arrivals.spawnPoint.position,
                Quaternion.identity).GetComponent<Customer>();
            c.Initialize(window, arrivals.spawnPoint);
            c.currentPatience = 60;
            return c;
        }

        var seated = Guest();
        seated.assignedTable = table;
        table.currentOccupant = seated;
        table.DesignateOrder("Lumpia");
        seated.CurrentState = Customer.CustomerState.WaitingForFood;
        var pending = Guest();
        pending.OnOrderTaken();
        var waiting = Guest();
        waiting.CurrentState = Customer.CustomerState.WaitingToOrder;
        // Leave the window free so a runaway spawn timer can be detected.
        window.currentCustomer = null;
        Hold("Raw/GroundMeat");
        Approach(pot);
        pot.Interact(player);
        Hold("Raw/RawCarrot");
        Approach(board);
        board.Interact(player);
        board.Interact(player);
        Hold("Raw/GroundMeat");
        Approach(hob);
        hob.Interact(player);
        Hold("EmptyPlate");
        var plate = player.heldItem;
        var meat = hob.currentItem;
        Check(board.currentChops == 1 && board.targetChops > 1 && meat && plate &&
              Field(pot, "firstIngredientName") == "GroundMeat", "Kitchen setup failed");
        game.RequestRestart(1);
        Check(game.ShiftNumber == 1 && player.heldItem == plate, "Restart during service");

        game.timeRemaining = 0.2f;
        await Until(() => game.isGameOver, 10);
        float patience = seated.currentPatience;
        var heat = Field(hob, "currentTimer");
        var position = pending.transform.position;
        Check(game.daysRemaining == 2 && game.timeRemaining == 0 && heat != "0", "Deadline failed");
        Debug.Log("[Shift] Checking 30 seconds of results");
        waiting.OnOrderTaken();
        window.Interact(player);
        table.DesignateOrder("Tocino");
        hob.Interact(player);
        Object.FindFirstObjectByType<TrashCan>().Interact(player);
        game.AddScore(99);
        await Task.Delay(30000);
        if (!runner) return;
        Check(game.Phase == ShiftPhase.Results && game.daysRemaining == 2 && game.teamScore == 75 &&
              game.timeRemaining == 0 && table.designatedOrder == "Lumpia" && player.heldItem == plate &&
              hob.currentItem == meat && Field(hob, "currentTimer") == heat && board.currentChops == 1 &&
              Field(pot, "firstIngredientName") == "GroundMeat" && crates.All(c => c.currentStock == 2),
              "Kitchen advanced on results");
        Check(Object.FindObjectsByType<Customer>(FindObjectsSortMode.None).Length == 3, "Arrival on results");
        Check(waiting.CurrentState == Customer.CustomerState.WaitingToOrder, "Accepted a late order");
        Check(pending.CurrentState == Customer.CustomerState.Ordering, "Order routine continued");
        Check(pending.transform.position == position, $"Customer moved from {position} to {pending.transform.position}");
        Check(seated.currentPatience == patience, $"Patience changed from {patience} to {seated.currentPatience}");
        Debug.Log("[PASS] Closed kitchen and customers frozen for 30 seconds");

        game.RequestRestart(1);
        game.RequestRestart(1);
        Check(!GameManager.Accepts(1), "Accepted previous shift");
        Check(game.IsServing && game.ShiftNumber == 2 && game.daysRemaining == 2 && game.timeRemaining == 180 &&
              game.teamScore == 75 && !player.heldItem && !table.currentOccupant &&
              string.IsNullOrEmpty(table.designatedOrder) && !window.currentCustomer &&
              !board.currentItem && board.currentChops == 0 && board.targetChops == 0 &&
              !hob.currentItem && Field(hob, "currentTimer") == "0" && !pot.currentItem &&
              Field(pot, "firstIngredientName") == "", "Shift reset failed");
        foreach (var crate in crates)
        {
            bool shortage = game.isShortageActive && crate.MatchesShortage(game.shortageIngredientName.ToString());
            Check(crate.currentStock == (shortage ? 0 : 2), "Incorrect stock carryover");
        }
        await Task.Yield();
        Check(!Object.FindFirstObjectByType<Customer>() && !Object.FindFirstObjectByType<HoldableItem>(),
            "Stale customers or items");
        await Until(() => window.currentCustomer, arrivals.spawnInterval + 15);
        Check(Object.FindObjectsByType<Customer>(FindObjectsSortMode.None).Length == 1, "Duplicate arrivals");
        game.timeRemaining = 0.01f;
        await Until(() => game.isGameOver, 10);
        game.RequestRestart(1);
        Check(game.isGameOver && game.ShiftNumber == 2, "Stale restart accepted");
        game.RequestRestart(2);
        Check(game.ShiftNumber == 3 && game.daysRemaining == 1 && game.timeRemaining == 180, "Third day failed");
        game.timeRemaining = 0.01f;
        await Until(() => game.isGameOver, 10);
        game.RequestRestart(3);
        Check(game.isFired && game.isGameOver && game.daysRemaining == 0, "Unexpected fourth day");
        Debug.Log("[PASS] Shift lifecycle, reset, stock, arrivals and duplicate requests");
    }

    private static string Field(object station, string property) =>
        station.GetType().GetProperty(property, BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(station).ToString();

    private static GameObject Asset(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + path + ".prefab");

    private static async Task Until(Func<bool> done, float seconds)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!done())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < deadline, "Shift test timed out");
            await Task.Yield();
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
