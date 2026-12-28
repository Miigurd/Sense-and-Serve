// Run in a fresh MainMenu Play session. Stop after COMPLETE.
using UnityEngine;
using Fusion;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
if(!Application.isPlaying || NetworkRunner.Instances.Count!=0)return "Start in idle MainMenu";
async void Run()
{
    try
    {
        const int startLevel=1;
        var go=new GameObject("Coordination checks");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var runner=go.AddComponent<NetworkRunner>();
        var result=await runner.StartGame(new StartGameArgs{GameMode=GameMode.Single,Scene=SceneRef.FromIndex(startLevel+1),
            SceneManager=go.AddComponent<NetworkSceneManagerDefault>()});
        if(!result.Ok)throw new System.Exception("runner");
        void Check(bool ok,string title)
        {
            if(!ok)throw new System.Exception(title);
            Debug.Log("[CrewFlow] PASS "+title);
        }
        async Task Until(System.Func<bool> ok,string label)
        {
            for(int n=0;n<410 && !ok();n++)await Task.Delay(100);
            if(!ok())throw new System.Exception("timeout "+label);
        }
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        void Place(Appliance station,GameObject prefab)=>typeof(Appliance).GetMethod("SpawnCombinedItem",flags)
            .Invoke(station,new object[]{prefab});
        void Dispatch(Customer c,PlayerRole role,PlayerInteract.Command cmd)=>typeof(Customer).GetMethod("Dispatch",flags)
            .Invoke(c,new object[]{role,cmd,c.myOrder});
        RecipeData Recipe(string dish)=>RecipeDatabase.Instance.GetRecipeByName(dish);
        for(int level=startLevel;level<=3;level++)
        {
            if(level!=startLevel)runner.LoadScene(SceneRef.FromIndex(level+1));
            await Until(()=>GameManager.Instance && GameManager.Instance.Object && GameManager.Instance.Object.IsValid &&
                GameManager.Instance.currentLevel==level && GameManager.Instance.IsServing && !UnityEditor.ShaderUtil.anythingCompiling,"load "+level);
            var game=GameManager.Instance;
            var manager=UnityEngine.Object.FindFirstObjectByType<CustomerManager>();
            var window=manager.orderWindow;
            var hud=UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            Customer Front()=>window.currentCustomer;
            async Task<Customer> Take()
            {
                await Until(()=>Front() && Front().CurrentState==Customer.CustomerState.WaitingToOrder,"window "+level);
                var c=Front();
                typeof(OrderWindow).GetMethod("TakeOrder",flags).Invoke(window,new object[]{c.Object.Id});
                return c;
            }
            async Task Next(RestaurantEventKind kind)
            {
                game.TestNextEvent=kind;
                game.timeRemaining=.2f;
                await Until(()=>game.isGameOver && hud.finalScoreText.text.Contains(game.Tomorrow.Title),"forecast");
                if(level==3 && game.ShiftNumber==2)
                {
                    hud.finalScoreText.ForceMeshUpdate();
                    Check(hud.finalScoreText.text.Contains("Opening pair") && hud.finalScoreText.preferredHeight<188,"pair forecast fits");
                }
                game.RequestRestart(game.ShiftNumber);
                await Until(()=>game.IsServing && game.Today.Kind==kind,"next day");
            }
            if(level==1)
            {
                await Until(()=>manager.Rhythm!=null,"schedule");
                game.timeRemaining=169;
                var first=await Take();
                Check(game.GuidedOrder==first && first.Open,"one guided opening");
                Dispatch(first,PlayerRole.Blind,PlayerInteract.Command.Call);
                Dispatch(first,PlayerRole.Mute,PlayerInteract.Command.Repeat);
                Check(first.RepeatRequested && first.Relayed.Length==0,"repeat without a new ticket");
                Dispatch(first,PlayerRole.Blind,PlayerInteract.Command.Call);
                Dispatch(first,PlayerRole.Mute,PlayerInteract.Command.Designate);
                Dispatch(first,PlayerRole.Deaf,PlayerInteract.Command.Next);
                Check(first.Posted.ToString()==first.myOrder && first.Reply==Customer.KitchenReply.Next,"call, mark and acknowledge");
                game.timeRemaining=152;
                var second=await Take();
                Check(!second.Open && game.GuidedOpening,"second call held");
                await Until(()=>first.CurrentState==Customer.CustomerState.WaitingForFood,"seat");
                await Task.Delay(500);
                Check(second.StartedWaiting && second.LineRemaining==42,"line protected during lesson");
                Place(first.assignedTable,Recipe(first.myOrder).platedPrefab);
                Check(!game.GuidedOpening && game.teamScore>0,"handoff paid");
                await Take();
                game.timeRemaining=136;
                var third=await Take();
                Check(second.Open && third.Open && third.customerType==Customer.CustomerType.Reservation,"two calls and third guest reserved");
                await Next(RestaurantEventKind.Lunch);
                Check(!game.GuidedOpening && !game.GuidedOrder,"no repeat lesson");
            }
            if(level==2)
            {
                var hobs=UnityEngine.Object.FindObjectsByType<Hob>(FindObjectsSortMode.None);
                Check(hobs.Length==2 && UnityEngine.Object.FindObjectsByType<CookingPot>(FindObjectsSortMode.None).Length==1 &&
                    UnityEngine.Object.FindObjectsByType<CuttingBoard>(FindObjectsSortMode.None).Length==1,"two hobs, one pot, one board");
                var a=await Take();
                float t=game.timeRemaining;
                Place(hobs[0],Recipe("Beef Tapa").rawPrefab);
                Place(hobs[1],Recipe("Lumpia").rawPrefab);
                Check(hobs.All(h=>h.currentItem),"third hob job must wait");
                await Until(()=>hobs.All(h=>h.currentItem && h.currentItem.platedPrefab),"both cooked");
                Debug.Log("[CrewFlow] earliest clear both hobs "+(t-game.timeRemaining).ToString("F2")+"s");
                var b=await Take();
                Check(a.myOrder=="Chicken Adobo" && !Recipe(b.myOrder).secondRawPrefab && a.Open && b.Open,"split pot and hob opening");
                async Task Serve(Customer guest)
                {
                    await Until(()=>guest.CurrentState==Customer.CustomerState.WaitingForFood,"Bistro seating");
                    Place(guest.assignedTable,Recipe(guest.myOrder).platedPrefab);
                    Check(!guest.Open,"Bistro sale "+guest.Ticket);
                }
                await Serve(a);
                await Serve(b);
                var reservation=await Take();
                Check(reservation.customerType==Customer.CustomerType.Reservation,"Bistro third reservation");
                await Serve(reservation);
                var prep=await Take();
                var shared=await Take();
                Check(prep.myOrder=="Pancit" && shared.myOrder=="Chicken Adobo" && prep.Open && shared.Open,"two orders share one pot");
                await Next(RestaurantEventKind.Lunch);
            }
            if(level==3)
            {
                var intro=await Take();
                Check(intro.myOrder=="Pork Sinigang" && !intro.PartyMember,"new dish on regular day");
                await Next(RestaurantEventKind.Lunch);
                Check(game.Party==GameManager.PairState.None,"first event without party");
                await Next(RestaurantEventKind.SupplierDelay);
                await Until(()=>game.Admissions>0 && manager.Rhythm!=null,"first Day 3 arrival");
                float gap=manager.Rhythm.Due(1)-manager.Rhythm.Due(0);
                Check(gap>=4 && gap<=6,"pair arrival spacing "+gap);
                var a=await Take();
                var b=await Take();
                Check(a.PartyMember && b.PartyMember && a.Open && b.Open,"two independent pair tickets");
                await Until(()=>a.CurrentState==Customer.CustomerState.WaitingForFood && b.CurrentState==a.CurrentState,"pair seated");
                int initial=game.teamScore;
                Place(b.assignedTable,Recipe(b.myOrder).platedPrefab);
                Check(game.Party==GameManager.PairState.FirstPaid && game.teamScore==initial+Recipe(b.myOrder).price,"second ticket served first");
                game.timeRemaining-=15.1f;
                Place(a.assignedTable,Recipe(a.myOrder).platedPrefab);
                Check(game.Party==GameManager.PairState.Missed && game.teamScore==initial+Recipe(b.myOrder).price+Recipe(a.myOrder).price,"late delivery keeps both base sales");
            }
        }
        Debug.Log("[CrewFlow] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[CrewFlow] FAIL "+e);}
}
Run();
return "Watch for [CrewFlow] COMPLETE";
