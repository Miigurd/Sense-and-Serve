// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// Exercise a delayed order and a fault on separate days in Banquet.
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
        var go=new GameObject("Maintenance verification");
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
            Debug.Log("[Maintenance] PASS "+label);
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
        var delayed=RestaurantEventKind.SupplierDelay;
        var fault=RestaurantEventKind.HobFault;
        var normal=RestaurantEventKind.Normal;
        var rng=new System.Random(23);
        var stock=UnityEngine.Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        foreach(EventCue cue in System.Enum.GetValues(typeof(EventCue)))
        {
            int waiter=TicketHUD.EventSound(cue,PlayerRole.Blind);
            Check(TicketHUD.EventSound(cue,PlayerRole.Deaf)==-1 &&
                waiter==TicketHUD.EventSound(cue,PlayerRole.Mute) && (waiter>=0)==(cue!=EventCue.Silent),"role sound "+cue);
        }
        for(int level=1;level<=3;level++)
        {
            var menu=RecipeDatabase.Instance.GetRecipesForLevel(level);
            Check(menu.Count==new[]{3,5,6}[level-1],"menu size "+level);
            foreach(var recipeEntry in menu)
            {
                var ordered=menu.OrderByDescending(r=>r==recipeEntry).ToList();
                foreach(int day in new[]{2,3})
                {
                    var featured=RestaurantEvent.Draw(level,day,normal,rng,ordered,RestaurantEventKind.FeaturedDish,stock,true,true);
                    var weights=new FeaturedDemand(featured,ordered);
                    string name=recipeEntry.recipeName;
                    Check(featured.Dish.ToString()==name && featured.OpeningPortions>0 &&
                        featured.OpeningPortions==recipeEntry.Portions(stock) &&
                        weights.Next("",0)==name && weights.Next("",0)==name &&
                        menu.Any(r=>r.recipeName!=name && r.recipeName==ordered[1].recipeName) &&
                        weights.Next(name,0)==ordered[1].recipeName,"level "+level+" day "+day+" "+name);
                }
            }
            var pool=new System.Collections.Generic.HashSet<RestaurantEventKind>();
            for(int i=0;i<120;i++)
            {
                var a=RestaurantEvent.Draw(level,2,normal,rng,menu,null,null,true,true);
                var b=RestaurantEvent.Draw(level,3,a.Kind,rng,menu,null,null,true,true);
                if(a.Kind==b.Kind || b.Kind==normal)throw new System.Exception("repeat");
                pool.Add(a.Kind);
            }
            Check(pool.Count==(level==1?2:4) && pool.Contains(fault)==(level>1) &&
                pool.Contains(delayed)==(level>1),"eligible pool "+level);
            Check(RestaurantEvent.Draw(level,2,normal,rng,menu,fault).Kind==normal &&
                RestaurantEvent.Draw(level,3,normal,rng,menu,delayed).Kind==normal,"missing equipment excluded "+level);
        }
        var shop=UnityEngine.Object.FindFirstObjectByType<RestockStation>();
        var actor=avatar.GetComponent<PlayerInteract>();
        var rb=avatar.GetComponent<Fusion.Addons.Physics.NetworkRigidbody>();
        async Task Near(Transform t)
        {
            var p=t.position+Vector3.back;
            p.y=1;
            rb.Teleport(p,Quaternion.identity);
            await Task.Delay(850);
        }
        void Use(){shop.SetTerminalOpen(true);shop.Interact(actor);}
        async Task Next(RestaurantEventKind kind)
        {
            game.TestNextEvent=kind;
            game.timeRemaining=.2f;
            await Until(()=>game.isGameOver && hud.finalScoreText.text.Contains(game.Tomorrow.Briefing));
            Check(game.Tomorrow.Kind==kind && hud.finalScoreText.text.Contains(game.Tomorrow.Title),"preview "+kind);
            game.RequestRestart(game.ShiftNumber);
            await Until(()=>game.IsServing && game.Today.Kind==kind);
        }
        Check(game.Today.Kind==normal && !game.HobDown && shop.Prompt.Contains("Instant"),"normal opening");
        await Next(delayed);
        await Near(shop.transform);
        Check(shop.Prompt.Contains("10s") && shop.Prompt.Contains("$20"),"price and delay before commit");
        game.AddScore(19);
        Use();
        await Until(()=>actor.SupplyStatus.Contains("Not enough"));
        Check(game.teamScore==19 && game.DeliveryPaid==0,"insufficient funds");
        game.AddScore(41);
        Use();
        await Until(()=>game.DeliveryPaid==20);
        Use();
        await Task.Delay(500);
        Check(!actor.heldItem && game.teamScore==40 && game.DeliveryWait>0,"only one charge during transit");
        game.timeRemaining=game.DeliveryDue-.5f;
        await Until(()=>game.DeliveryWait==0 && shop.Prompt.Contains("COLLECT"));
        Use();
        await Until(()=>actor.heldItem && actor.heldItem.isRestockBox);
        Use();
        await Task.Delay(500);
        Check(game.teamScore==40 && game.DeliveryPaid==0 && actor.heldItem.isRestockBox,"single pickup, full hands protected");
        var box=actor.heldItem;
        actor.heldItem=null;
        runner.Despawn(box.Object);
        float left=game.timeRemaining;
        game.timeRemaining=9;
        Use();
        await Until(()=>actor.SupplyStatus.Contains("Too late"));
        Check(game.teamScore==40 && game.DeliveryPaid==0,"late order denied");
        game.timeRemaining=left;
        Use();
        await Until(()=>game.DeliveryPaid==20);
        Check(game.teamScore==20,"second independent delivery");
        await Next(fault);
        Check(game.teamScore==40 && game.DeliveryPaid==0 && game.HobDown && game.Today.End==60,"closing refund and separate fault");
        var hobs=UnityEngine.Object.FindObjectsByType<Hob>(FindObjectsSortMode.None);
        var broken=hobs.Single(h=>h.name=="CookingHob_1");
        var other=hobs.First(h=>h!=broken);
        await Near(broken.transform);
        var recipe=RecipeDatabase.Instance.GetRecipeByName("Beef Tapa");
        var raw=runner.Spawn(recipe.rawPrefab).GetComponent<HoldableItem>();
        actor.heldItem=raw;
        raw.ParentId=actor.Object.Id;
        broken.Interact(actor);
        await Until(()=>actor.SupplyStatus.Contains("offline"));
        Check(actor.heldItem==raw && !broken.currentItem && game.teamScore==40,"failed hob retains ingredient");
        await Near(other.transform);
        other.Interact(actor);
        await Until(()=>other.currentItem && other.currentItem.itemName=="CookedBeefTapa");
        Check(game.HobDown && !actor.heldItem,"alternate hob cooks during fault");
        await Near(broken.transform);
        game.AddScore(-40);
        broken.Interact(actor);
        await Until(()=>actor.SupplyStatus.Contains("again"));
        broken.Interact(actor);
        await Until(()=>actor.SupplyStatus.Contains("Not enough"));
        Check(game.HobDown && game.teamScore==0,"unfunded repair denied");
        game.timeRemaining=119;
        await Until(()=>!game.HobDown);
        Check(!game.Repaired && game.teamScore==0 && game.EventReminder=="Hob 1 ready","automatic repair is free");
        game.timeRemaining=114;
        Check(game.EventReminder=="" && game.CurrentCue==EventCue.Silent,"repair notice expires");
        Debug.Log("[Maintenance] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Maintenance] FAIL "+e);}
}
CheckViews();
return "Watch for [Maintenance] COMPLETE";
