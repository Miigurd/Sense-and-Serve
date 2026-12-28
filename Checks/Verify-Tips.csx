// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// Advance arrivals, then let actual simulation ticks drive waiting and offers.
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
            GameMode=GameMode.Single,Scene=SceneRef.FromIndex(2),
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
            Debug.Log("[Tips] PASS "+label);
        }
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
        var avatar=runner.Spawn(prefab,new Vector3(0,1,5.5f),Quaternion.identity,runner.LocalPlayer);
        runner.SetPlayerObject(runner.LocalPlayer,avatar);
        var player=avatar.GetComponent<NetworkPlayerController>();
        player.Role=PlayerRole.Mute;
        player.UpdateRoleMechanics();
        var manager=UnityEngine.Object.FindFirstObjectByType<CustomerManager>();
        var hud=UnityEngine.Object.FindFirstObjectByType<GameHUD>();
        async Task Until(System.Func<bool> condition)
        {
            for(int i=0;i<150 && !condition();i++)await Task.Delay(100);
            if(!condition())throw new System.Exception("clock test timeout: "+game.timeRemaining+" "+hud.timerText.text);
        }
        await Until(()=>manager.Rhythm!=null && !UnityEditor.ShaderUtil.anythingCompiling);
        var day=manager.Rhythm;
        var window=manager.orderWindow;


        string folder=System.IO.Path.GetFullPath("LocalArchive~/Tips/");
        System.IO.Directory.CreateDirectory(folder);
        async Task Shot(string name)
        {
            await Task.Delay(400);
            ScreenCapture.CaptureScreenshot(folder+name+".png");
            await Task.Delay(250);
        }
        Check(game.Booking==GameManager.BookingState.Expected && TicketHUD.ReservationLine(game).Contains("3rd guest"),"announcement before service");
        await Shot("Expected");
        Check(Customer.ReservationBonus(35.01f,65)==20 && Customer.ReservationBonus(35,65)==0 &&
            Customer.ReservationBonus(34.99f,65)==0,"strict 30 second boundary");
        int min=10000,max=0;
        for(int seed=0;seed<1000;seed++)
        {
            var rolls=new System.Random(seed);
            int earned=0,legacy=0;
            for(int i=1;i<=11;i++)
            {
                float roll=(float)rolls.NextDouble();
                int price=new[]{15,25,40}[(i-1)%3];
                var old=GameManager.GuestFor(i,roll,true);
                var current=GameManager.GuestFor(i,roll,false);
                if(current==Customer.CustomerType.VIP || (current==Customer.CustomerType.Reservation)!=(i==3))
                    throw new System.Exception("incorrect reservation slot");
                if(old==Customer.CustomerType.VIP)legacy+=2*price;
                if(current==Customer.CustomerType.Reservation)earned+=Customer.ReservationBonus(50,65);
            }
            if(earned!=20)throw new System.Exception("variable earned tip");
            min=Mathf.Min(legacy,min);
            max=Mathf.Max(legacy,max);
        }
        Check(min==0 && max>20,"1000 modeled eleven-sale bonus comparisons, VIP range "+min+" to "+max+" vs 20");
        for(int i=0;i<4;i++)
        {
            game.timeRemaining=180-day.Due(i);
            await Until(()=>window.WaitingCount==i+1);
            await Task.Delay(1000);
        }
        var guest=game.ReservedGuest;
        Check(guest && guest.LinePosition==3 && game.Booking==GameManager.BookingState.Active &&
            guest.customerType==Customer.CustomerType.Reservation,"third admission alone reserved");
        await Until(()=>guest.StartedWaiting);
        Check(guest.TipSecondsLeft==30 && guest.Ticket==0,"no tip time spent waiting");
        await Shot("Queue");
        for(int i=0;i<650 && game.Booking==GameManager.BookingState.Active;i++)await Task.Delay(100);
        Check(game.Booking==GameManager.BookingState.Missed && !game.ReservedGuest && game.teamScore==0,"unserved reservation walked out");
        int count=day.Admitted;
        game.timeRemaining=180-day.Due(day.Attempts);
        await Until(()=>day.Admitted>count);
        Check(game.Booking==GameManager.BookingState.Missed && !game.ReservedGuest,"no replacement on same shift");
        game.timeRemaining=.25f;
        await Until(()=>game.isGameOver);
        game.RequestRestart(game.ShiftNumber);
        await Until(()=>game.IsServing && game.ShiftNumber==2 && manager.Rhythm!=day);
        Check(game.Booking==GameManager.BookingState.Expected && !game.ReservedGuest,"fresh reservation next day");
        Debug.Log("[Tips] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Tips] FAIL "+e);}
}
CheckViews();
return "Watch for [Tips] COMPLETE";
