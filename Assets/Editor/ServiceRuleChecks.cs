using System;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Run from a fresh MainMenu Play session. Stop Play Mode afterwards to reset the fixtures.
public static class ServiceRuleChecks
{
    [MenuItem("SenseAndServe/Verify Service Rules (Play Mode)")]
    public static async void Run()
    {
        Check(Application.isPlaying && SceneManager.GetActiveScene().buildIndex == 0 &&
              !Object.FindFirstObjectByType<NetworkRunner>(), "Start from a fresh MainMenu Play session");
        var go = new GameObject("Offline service verification");
        Object.DontDestroyOnLoad(go);
        var runner = go.AddComponent<NetworkRunner>();
        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.Single, Scene = SceneRef.FromIndex(2),
            SceneManager = go.AddComponent<NetworkSceneManagerDefault>()
        });
        Check(result.Ok, result.ToString());
        for (int index = 2; index <= 4; index++)
        {
            if (index > 2) await runner.LoadScene(SceneRef.FromIndex(index));
            float deadline = Time.realtimeSinceStartup + 90;
            while (runner && (!GameManager.Instance || !GameManager.Instance.Object ||
                   !GameManager.Instance.Object.IsValid || GameManager.Instance.gameObject.scene.buildIndex != index))
            {
                Check(Time.realtimeSinceStartup < deadline, "Timed out loading " + index);
                await Task.Yield();
            }
            if (!runner) return;
            VerifyKitchen(runner);
        }
        Debug.Log("[PASS] Service rules in all three kitchens");
    }

    private static void VerifyKitchen(NetworkRunner runner)
    {
        var game = GameManager.Instance;
        var table = Table.allTables.First(t => t.seatPosition && t.HasStateAuthority && !t.currentOccupant);
        var bin = Object.FindObjectsByType<TrashCan>(FindObjectsSortMode.None).Single();
        Check(bin.HasStateAuthority && bin.GetComponent<Collider>().enabled, "Inactive disposal station");
        var approach = bin.transform.position - Vector3.forward * 1.2f;
        var player = runner.Spawn(Asset("Characters/Player"), approach, Quaternion.identity,
            runner.LocalPlayer).GetComponent<PlayerInteract>();
        runner.SetPlayerObject(runner.LocalPlayer, player.Object);
        var customer = runner.Spawn(Asset("Characters/Customer"), table.seatPosition.position,
            Quaternion.identity).GetComponent<Customer>();
        customer.customerType = Customer.CustomerType.Standard;
        var recipes = RecipeDatabase.Instance.recipes;
        var ash = Asset("Food/BurntAsh");
        var plate = Asset("Food/EmptyPlate");

        HoldableItem Hold(GameObject prefab)
        {
            var item = runner.Spawn(prefab).GetComponent<HoldableItem>();
            player.heldItem = item;
            item.ParentId = player.Object.Id;
            return item;
        }

        void Reject(GameObject prefab)
        {
            int before = game.teamScore;
            var state = customer.CurrentState;
            var item = Hold(prefab);
            table.Interact(player);
            Check(game.teamScore == before && customer.CurrentState == state && table.currentItem == item &&
                item && item.Object.IsValid, "Incorrectly consumed or paid for " + prefab.name + " during " + state);
            table.Interact(player);
            Check(player.heldItem == item && !table.currentItem, "Cannot recover " + prefab.name);
            player.heldItem = null;
            runner.Despawn(item.Object);
        }

        Physics.SyncTransforms();
        var waste = Hold(ash).Object;
        player.InteractWithClosest();
        Check(!player.heldItem && (!waste || !waste.IsValid), "Ash not discarded");
        var clean = Hold(plate);
        player.InteractWithClosest();
        Check(player.heldItem == clean && clean.Object.IsValid, "Discarded clean plate");
        player.heldItem = null;
        runner.Despawn(clean.Object);

        Check(recipes.Count >= 6 && recipes.Any(r => r.recipeName == "Lumpia" && r.price == 15), "Missing recipes or incorrect Lumpia price");
        player.transform.position = table.transform.position - Vector3.forward;
        Physics.SyncTransforms();
        foreach (var recipe in recipes)
        {
            customer.myOrder = recipe.recipeName;
            customer.CurrentState = Customer.CustomerState.Ordering;
            table.currentOccupant = null;
            customer.assignedTable = null;
            Reject(recipe.platedPrefab);
            table.currentOccupant = customer;
            customer.assignedTable = table;
            Reject(recipe.platedPrefab);
            customer.CurrentState = Customer.CustomerState.WaitingForFood;
            Reject(recipe.cookedPrefab);
            Reject(recipes.First(other => other != recipe).platedPrefab);
            Reject(ash);
            Reject(plate);
            customer.myOrder = recipe.recipeName.Substring(1);
            Reject(recipe.platedPrefab);
            customer.myOrder = recipe.recipeName;
            int before = game.teamScore;
            var dish = Hold(recipe.platedPrefab).Object;
            table.Interact(player);
            Check(game.teamScore == before + recipe.price && customer.CurrentState == Customer.CustomerState.Eating &&
                !table.currentItem && !player.heldItem && (!dish || !dish.IsValid), "Failed delivery " + recipe.recipeName);
            Reject(recipe.platedPrefab);
        }

        table.currentOccupant = null;
        runner.Despawn(customer.Object);
        RemoteActionChecks.Verify(player, table, Asset("Characters/Player"));
        runner.Despawn(player.Object);
        Debug.Log($"[PASS] Level {game.currentLevel} verified {recipes.Count} recipes and disposal");
    }

    private static GameObject Asset(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + path + ".prefab");

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
