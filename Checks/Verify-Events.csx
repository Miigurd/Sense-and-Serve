// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// Run once in an idle MainMenu Play session with Unity.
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
        var go=new GameObject("Event verification");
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
            Debug.Log("[Events] PASS "+label);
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
        var normal=RestaurantEventKind.Normal;
        var lunch=RestaurantEventKind.Lunch;
        var dish=RestaurantEventKind.FeaturedDish;
        Check(game.Today.Kind==normal && game.Today.Day==1 && game.Tomorrow.Day==0,"normal opening");
        var rng=new System.Random(42);
        for(int level=1;level<=3;level++)
        {
            var menu=RecipeDatabase.Instance.GetRecipesForLevel(level);
            int featured=0;
            for(int i=0;i<100;i++)
            {
                var a=RestaurantEvent.Draw(level,2,normal,rng,menu);
                var b=RestaurantEvent.Draw(level,3,a.Kind,rng,menu);
                if(a.Kind==dish)featured++;
                var name=(a.Kind==dish?a:b).Dish.ToString();
                if(a.Kind==b.Kind || a.Kind==normal || b.Kind==normal || !menu.Any(r=>r.recipeName==name) ||
                    a.Strong || !b.Strong)throw new System.Exception("bad schedule");
            }
            Check(featured>0 && featured<100,"level "+level+" both sequences in 100 schedules with valid dishes");
        }
        var recipes=RecipeDatabase.Instance.GetRecipesForLevel(3);
        Check(RestaurantEvent.Draw(3,1,normal,rng,recipes).Kind==normal &&
            RestaurantEvent.Draw(3,2,normal,rng,null).Kind==normal &&
            RestaurantEvent.Draw(3,3,lunch,rng,recipes,lunch).Kind==normal &&
            RestaurantEvent.Draw(3,3,lunch,rng,recipes.Take(1).ToList()).Kind==normal,"empty, repeated and invalid picks fall back");
        var guest=runner.Spawn(manager.customerPrefab,manager.spawnPoint.position,Quaternion.identity).GetComponent<Customer>();
        foreach(int day in new[]{2,3})
        {
            var rush=RestaurantEvent.Draw(3,day,normal,rng,recipes,lunch);
            var special=RestaurantEvent.Draw(3,day,normal,rng,recipes,dish);
            guest.SetCustomerType(Customer.CustomerType.Standard);
            Check(rush.QueueBudget(guest.customerType,34.99f)==42 && rush.QueueBudget(guest.customerType,75)==42 &&
                rush.Reminder(75).Contains("Clear") && rush.Reminder(100)=="" && !special.Active(180),"day "+day+" boundaries");
            Check(rush.QueueBudget(guest.customerType,35)==(day==2?37:34) &&
                guest.currentPatience==65,"lunch affects only queue patience");
            guest.myOrder="control";
            var weights=new FeaturedDemand(special,recipes);
            special.Apply(guest,0,day==2?.5f:.62f,weights);
            Check(guest.myOrder!=special.Dish.ToString() && recipes.Any(r=>r.recipeName==guest.myOrder),"alternative draw");
            special.Apply(guest,0,day==2?.499f:.619f,weights);
            Check(guest.myOrder==special.Dish.ToString(),"featured draw");
            foreach(var type in new[]{Customer.CustomerType.Reservation,Customer.CustomerType.Karen,Customer.CustomerType.VIP})
            {
                guest.SetCustomerType(type);
                var initial=guest.currentPatience;
                guest.myOrder="control";
                Check(rush.QueueBudget(type,40)==42,"full queue patience for "+type);
                special.Apply(guest,40,0,weights);
                Check(guest.currentPatience==initial && guest.myOrder=="control","protected "+type);
            }
            guest.SetCustomerType(Customer.CustomerType.Standard);
            special.Apply(guest,40,0,weights);
            Check(guest.myOrder==special.Dish.ToString(),"protected guests leave streak unchanged");
            special.Apply(guest,40,0,weights);
            Check(guest.myOrder!=special.Dish.ToString(),"third consecutive special prevented");
        }
        var crates=UnityEngine.Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        foreach(var recipe in recipes)
        {
            Check(recipe.Portions(crates)==8,"full "+recipe.recipeName);
            var needed=recipe.secondRawPrefab ? recipe.secondRawPrefab : recipe.rawPrefab;
            var crate=crates.Single(c=>c.ingredientPrefab==needed);
            crate.currentStock=2;
            Check(recipe.Portions(crates)==2,"limiting ingredient "+recipe.recipeName);
            crate.currentStock=0;
            var limited=recipes.OrderByDescending(r=>r==recipe).ToList();
            var alternate=RestaurantEvent.Draw(3,2,normal,rng,limited,dish,crates);
            Check(alternate.Kind==dish && alternate.Dish.ToString()!=recipe.recipeName,"empty crate excludes "+recipe.recipeName);
            crate.currentStock=8;
        }
        Check(RestaurantEvent.Draw(3,2,normal,rng,recipes,dish,new IngredientCrate[0]).Kind==normal,"no stocked dish fallback");
        runner.Despawn(guest.Object);
        for(int day=1;day<=3;day++)
        {
            game.TestNextEvent=day==1 ? lunch : dish;
            game.timeRemaining=.2f;
            await Until(()=>game.isGameOver);
            var plan=game.Tomorrow;
            if(day==3){Check(plan.Day==0 && plan.Kind==normal,"no fourth day");break;}
            await Until(()=>hud.finalScoreText.text.Contains(plan.Briefing));
            var label=hud.finalScoreText;
            label.ForceMeshUpdate();
            Check((plan.Kind!=dish || plan.OpeningPortions==8) && plan.Kind!=normal && plan.Kind!=game.Today.Kind && label.text.Contains(plan.Title) &&
                label.preferredHeight<=label.rectTransform.rect.height,"results fit and announce day "+(day+1));
            game.RequestRestart(day);
            game.RequestRestart(day);
            await Until(()=>game.IsServing && game.ShiftNumber==day+1);
            Check(game.Today.Title==plan.Title && game.Today.Day==day+1 && game.Tomorrow.Day==0,"preview promoted exactly once");
            if(plan.Kind==lunch)
            {
                await Until(()=>manager.Rhythm!=null);
                var schedule=manager.Rhythm;
                var window=manager.orderWindow;
                Customer[] Line()=>UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None)
                    .Where(c=>c.InLine).OrderBy(c=>c.LinePosition).ToArray();
                // Advance past both opening opportunities in one tick, then fill all four places.
                game.timeRemaining=180-schedule.Due(2)-.1f;
                await Until(()=>window.WaitingCount==1 && hud.timerText.text.Contains("patience"));
                var front=Line().First();
                front.SetCustomerType(Customer.CustomerType.Standard);
                Check(!front.StartedWaiting && front.LineRemaining==42,"full approach budget");
                // Let the agents walk at the actual cadence. Compressing the gaps
                // would place several arrivals on the same spawn point together.
                for(int i=0;i<460 && !(Line().Length==4 && Line().All(c=>c.StartedWaiting));i++)
                    await Task.Delay(100);
                Check(Line().Length==4 && Line().All(c=>c.StartedWaiting),"four guests reached queue");
                Check(front.LineBudget==(plan.Day==2?37:34) && front.maxPatience==65 &&
                    Line()[2].LineBudget==42,"four reachable spots and protected reservation");
                await Until(()=>schedule.Attempts==schedule.Slots-4);
                game.timeRemaining=104;
                await Until(()=>hud.timerText.text.Contains("Clear the line"));
                Check(schedule.Lost==(plan.Strong?4:3) && schedule.Pending==-1 && !game.Today.Active(76),"lunch ends without backlog");
                float before=Line()[1].LineRemaining;
                var second=Line()[1];
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                typeof(OrderWindow).GetMethod("TakeOrder",flags).Invoke(window,new object[]{front.Object.Id});
                await Until(()=>second.LinePosition==1);
                Check(second.LineRemaining<before && front.maxPatience==65,"promotion preserves time and seating keeps ordinary budget");
                game.timeRemaining=83;
                await Task.Delay(400);
                Check(schedule.Admitted==4,"quiet interval");
                game.timeRemaining=180-schedule.Due(schedule.Slots-4)-.1f;
                await Until(()=>schedule.Admitted==5);
                Check(window.WaitingCount==4,"service resumes after break");
                game.timeRemaining=37;
                await Until(()=>game.LastCall && hud.timerText.text.Contains("LAST CALL"));
                game.timeRemaining=29;
                await Until(()=>game.DoorsClosed && hud.timerText.text.Contains("DOORS CLOSED"));
                Check(schedule.Pending==-1 && schedule.Attempts==schedule.Slots,"last call and closing cutoff");
            }
            else await Until(()=>hud.timerText.text.Contains(plan.Title));
        }
        Debug.Log("[Events] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Events] FAIL "+e);}
}
CheckViews();
return "Watch for [Events] COMPLETE";
