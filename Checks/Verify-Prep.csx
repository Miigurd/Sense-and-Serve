// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// Run again with potFirst=true to check the other station.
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
        bool potFirst=false;
        var go=new GameObject("Prep verification");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var runner=go.AddComponent<NetworkRunner>();
        var result=await runner.StartGame(new StartGameArgs {
            GameMode=GameMode.Single,Scene=SceneRef.FromIndex(4),
            SceneManager=go.AddComponent<NetworkSceneManagerDefault>()
        });
        if(!result.Ok)throw new System.Exception("Could not open Banquet");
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
            Debug.Log("[Prep] PASS "+label);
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
        var actor=avatar.GetComponent<PlayerInteract>();
        var apply=typeof(Appliance).GetMethod("ApplyInteraction",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        void Use(Appliance station)=>apply.Invoke(station,new object[]{actor});
        async Task Close(int day)
        {
            game.TestNextEvent=day==1 ? RestaurantEventKind.FeaturedDish : RestaurantEventKind.Lunch;
            game.timeRemaining=.2f;
            await Until(()=>game.isGameOver && hud.gameOverPanel.activeInHierarchy);
            if(day==3)return;
            await Until(()=>game.CanPlan && GameObject.Find("Portion"));
            var label=hud.finalScoreText;
            label.ForceMeshUpdate();
            Check(label.text.Contains(game.Tomorrow.Title) && label.preferredHeight<188 &&
                label.text.Contains("Tomorrow only"),"forecast and choice fit day "+day+" "+label.preferredHeight);
        }
        void Click(PrepChoice choice)=>GameObject.Find(choice.ToString()).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        void StartDay(int day)
        {
            game.RequestRestart(day);
            game.RequestRestart(day);
            game.TogglePrep(PrepChoice.Portion,day);
            Check(game.ShiftNumber==day+1 && game.Selection==PrepChoice.None && !game.CanPlan,"duplicate restart and stale choice");
        }
        Check(!game.CanPlan && !game.BufferAvailable,"no day one benefit");
        await Close(1);
        var crate=game.PrepCrate;
        var recipe=RecipeDatabase.Instance.GetRecipeByName(game.Tomorrow.Dish.ToString());
        Check(crate.ingredientPrefab==recipe.rawPrefab || crate.ingredientPrefab==recipe.secondRawPrefab,"featured ingredient "+crate.SupplyName);
        int initial=crate.currentStock;
        Click(PrepChoice.Portion);
        Click(PrepChoice.Portion);
        Check(game.Selection==PrepChoice.None && crate.currentStock==initial,"undo without stock changes");
        Click(PrepChoice.BurnBuffer);
        Click(PrepChoice.Portion);
        StartDay(1);
        Check(crate.currentStock==initial+1 && !game.BufferAvailable,"one extra portion");
        Use(crate);
        Check(actor.heldItem && crate.currentStock==initial,"use bonus before ordinary stock");
        Use(crate);
        Check(!actor.heldItem && crate.currentStock==initial+1,"returned bonus restored");
        await Close(2);
        Check(crate.currentStock==initial && !game.BufferAvailable,"unused portion expires");
        game.TogglePrep(PrepChoice.Portion,1);
        Check(game.Selection==PrepChoice.None,"stale shift during next results");
        Click(PrepChoice.BurnBuffer);
        StartDay(2);
        Check(game.BufferAvailable && crate.currentStock==initial,"only one benefit");
        var hobs=UnityEngine.Object.FindObjectsByType<Hob>(FindObjectsSortMode.None);
        var pot=UnityEngine.Object.FindFirstObjectByType<CookingPot>();
        var beef=RecipeDatabase.Instance.GetRecipeByName("Beef Tapa");
        void Place(Appliance station,GameObject raw)
        {
            actor.heldItem=runner.Spawn(raw).GetComponent<HoldableItem>();
            actor.heldItem.ParentId=actor.Object.Id;
            Use(station);
        }
        if(potFirst)
        {
            var chicken=RecipeDatabase.Instance.GetRecipeByName("Chicken Adobo");
            Place(pot,chicken.rawPrefab);
            Place(pot,chicken.secondRawPrefab);
        }
        else Place(hobs[0],beef.rawPrefab);
        await Until(()=>!game.BufferAvailable);
        Check((potFirst ? pot.ExtraWarning : hobs[0].ExtraWarning)==3,"first dish receives three seconds");
        Place(hobs[1],beef.rawPrefab);
        await Until(()=>hobs[1].currentItem && hobs[1].currentItem.itemName=="CookedBeefTapa");
        Check(hobs[1].ExtraWarning==0 && (potFirst ? pot.currentItem && pot.currentItem.platedPrefab :
            hobs[0].currentItem && hobs[0].currentItem.itemName=="CookedBeefTapa"),"second dish ordinary, first still edible");
        await Until(()=>potFirst ? pot.currentItem && !pot.currentItem.platedPrefab : hobs[0].currentItem && hobs[0].currentItem.itemName!="CookedBeefTapa");
        await Close(3);
        Check(!game.CanPlan && !game.PrepCrate && !GameObject.Find("Portion"),"no fourth day");
        Debug.Log("[Prep] COMPLETE potFirst="+potFirst);
    }
    catch(System.Exception e){Debug.LogError("[Prep] FAIL "+e);}
}
CheckViews();
return "Watch for [Prep] COMPLETE";
