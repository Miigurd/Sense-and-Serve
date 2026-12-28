// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// Exercise all nine finite Banquet crates and the paid restock boundary.
using UnityEngine;
using Fusion;
using System.Linq;
using System.Threading.Tasks;

if(!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="MainMenu" ||
    NetworkRunner.Instances.Count!=0)return "Start from an idle MainMenu in Play Mode";

async void CheckViews()
{
    try
    {
        var go=new GameObject("Diner verification");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var runner=go.AddComponent<NetworkRunner>();
        var result=await runner.StartGame(new StartGameArgs {
            GameMode=GameMode.Single,Scene=SceneRef.FromIndex(4),
            SceneManager=go.AddComponent<NetworkSceneManagerDefault>()
        });
        if(!result.Ok)throw new System.Exception("Could not open the diner");
        for(int i=0;i<150;i++)
        {
            var g=GameManager.Instance;
            if(g && g.Object && g.Object.IsValid && g.IsServing)break;
            await Task.Delay(100);
        }
        var game=GameManager.Instance;
        void Check(bool ok,string label)
        {
            if(!ok)throw new System.Exception(label);
            Debug.Log("[Stock] PASS "+label);
        }
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
        var avatar=runner.Spawn(prefab,new Vector3(0,1,5.5f),Quaternion.identity,runner.LocalPlayer);
        runner.SetPlayerObject(runner.LocalPlayer,avatar);
        var player=avatar.GetComponent<NetworkPlayerController>();
        player.Role=PlayerRole.Deaf;
        player.UpdateRoleMechanics();
        var manager=UnityEngine.Object.FindFirstObjectByType<CustomerManager>();
        var hud=UnityEngine.Object.FindFirstObjectByType<GameHUD>();
        async Task Until(System.Func<bool> condition)
        {
            for(int i=0;i<150 && !condition();i++)await Task.Delay(100);
            if(!condition())throw new System.Exception("clock test timeout: "+game.timeRemaining+" "+hud.timerText.text);
        }

        await Until(()=>game.IsServing && !UnityEditor.ShaderUtil.anythingCompiling);
        var shelves=UnityEngine.Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        var beef=shelves.First(c=>c.ingredientPrefab.name=="BeefStrips");
        var finite=shelves.Where(c=>!c.isInfiniteStock).ToArray();
        Check(finite.Length==9 && finite.All(c=>c.currentStock==8) && shelves.Any(c=>c.isInfiniteStock && c.ingredientPrefab.name=="EmptyPlate"),"nine full crates and unlimited plates");
        var other=shelves.First(c=>c.ingredientPrefab.name=="GroundMeat");
        other.currentStock=3;
        beef.currentStock=0;
        async Task Advance(int day)
        {
            game.TestNextEvent=RestaurantEventKind.Normal;
            game.timeRemaining=.2f;
            await Until(()=>game.isGameOver && hud.finalScoreText.text.Contains("Unused stock carries over"));
            game.RequestRestart(game.ShiftNumber);
            await Until(()=>game.ShiftNumber==day && game.IsServing);
        }
        await Advance(2);
        Check(finite.All(c=>c.currentStock==(c==beef?0:c==other?3:8)),"day two retains every count");
        var actor=avatar.GetComponent<PlayerInteract>();
        var guest=runner.Spawn(manager.customerPrefab,manager.orderWindow.customerStandPoint.position,Quaternion.identity).GetComponent<Customer>();
        guest.SetCustomerType(Customer.CustomerType.Standard);
        guest.myOrder="Beef Tapa";
        guest.CurrentState=Customer.CustomerState.WaitingToOrder;
        guest.OnOrderTaken();
        var position=beef.transform.position+Vector3.back;
        position.y=1;
        avatar.GetComponent<Fusion.Addons.Physics.NetworkRigidbody>().Teleport(position,Quaternion.identity);
        await Task.Delay(800);
        void Use(){beef.SetBoxOpen(true);beef.Interact(actor);}
        Use();
        await Until(()=>actor.SupplyStatus.StartsWith("Empty"));
        int start=runner.Tick.Raw;
        await Until(()=>(runner.Tick.Raw-start)*runner.DeltaTime>5);
        Check(!actor.heldItem && beef.currentStock==0 && game.teamScore==0,"waiting at an empty crate with a matching order grants nothing");
        await Advance(3);
        Check(finite.All(c=>c.currentStock==(c==beef?0:c==other?3:8)),"day three retains every count");
        foreach(var crate in finite)crate.currentStock=0;
        var shop=UnityEngine.Object.FindFirstObjectByType<RestockStation>();
        var rb=avatar.GetComponent<Fusion.Addons.Physics.NetworkRigidbody>();
        var here=shop.transform.position+Vector3.back;
        here.y=1;
        rb.Teleport(here,Quaternion.identity);
        await Task.Delay(800);
        void Buy(){shop.SetTerminalOpen(true);shop.Interact(actor);}
        game.AddScore(19);
        Buy();
        await Until(()=>actor.SupplyStatus.Contains("Not enough"));
        Check(game.teamScore==19 && !actor.heldItem && finite.All(c=>c.currentStock==0) &&
            !UnityEngine.Object.FindObjectsByType<HoldableItem>(FindObjectsSortMode.None).Any(i=>i.Object && i.Object.IsValid),"exhausted kitchen at $19 cannot buy or prepare food");
        game.AddScore(1);
        Buy();
        await Until(()=>actor.heldItem && actor.heldItem.isRestockBox);
        Check(game.teamScore==0,"exact $20 buys one box");
        rb.Teleport(position,Quaternion.identity);
        await Task.Delay(800);
        Use();
        await Until(()=>!actor.heldItem);
        Check(finite.All(c=>c.currentStock==(c==beef?8:0)),"only the chosen crate refills");
        Use();
        await Until(()=>actor.heldItem && beef.currentStock==7);
        Use();
        await Until(()=>!actor.heldItem && beef.currentStock==8);
        Check(game.teamScore==0,"return restores one raw portion without a charge");
        Debug.Log("[Stock] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Stock] FAIL "+e);}
}
CheckViews();
return "Watch for [Stock] COMPLETE";
