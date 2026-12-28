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
            Debug.Log("[Choice] PASS "+label);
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

        game.timeRemaining=180-day.Due(0);
        await Until(()=>window.WaitingCount==1);
        var first=window.currentCustomer;
        await Task.Delay(700);
        Check(!first.StartedWaiting && first.LineRemaining==42,"approach costs no patience");
        game.timeRemaining=180-day.Due(1);
        await Until(()=>window.WaitingCount==2);
        var second=UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None).First(c=>c.LinePosition==2);
        Check(!second.StartedWaiting && second.LineRemaining==42,"follower starts with full patience");
        await Until(()=>first.StartedWaiting && second.StartedWaiting);
        await Task.Delay(1300);
        float remaining=second.LineRemaining;
        Check(first.LineRemaining<42 && remaining<42,"both spots consume patience after arrival");
        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        void Take(Customer guest)=>typeof(OrderWindow).GetMethod("TakeOrder",flags).Invoke(window,new object[]{guest.Object.Id});
        first.SetCustomerType(Customer.CustomerType.Standard);
        Take(first);
        await Until(()=>second.CurrentState==Customer.CustomerState.WaitingToOrder);
        Check(second.LinePosition==1 && second.LineRemaining<remaining-5,"promotion preserves elapsed wait");
        second.SetCustomerType(Customer.CustomerType.Karen);
        second.myOrder="Beef Tapa";
        Take(second);
        await Until(()=>second.ChoiceOpen);
        Check(second.myOrder=="Beef Tapa" && second.Proposal!="Beef Tapa" && second.RequestVersion==1,"proposal preserves original");
        ManagerMonitorUI.Instance.OpenMonitor();
        await Task.Delay(600);
        string folder=System.IO.Path.GetFullPath("LocalArchive~/Choice/");
        System.IO.Directory.CreateDirectory(folder);
        ScreenCapture.CaptureScreenshot(folder+"Dispatch.png");
        await Until(()=>!second.ChoiceOpen);
        Check(second.myOrder=="Beef Tapa" && second.RequestVersion==1 && !second.TipEligible,"silence keeps original");
        await Until(()=>second.CurrentState==Customer.CustomerState.WaitingForFood);
        second.currentPatience=15;
        await Task.Delay(800);
        Check(!second.ChoiceOpen && second.myOrder=="Beef Tapa","no forced switch at half patience");
        game.AddScore(80);
        second.currentPatience=.25f;
        await Until(()=>second.CurrentState==Customer.CustomerState.Leaving);
        Check(game.teamScore==80,"no timeout fine");
        ManagerMonitorUI.Instance.CloseMonitor();
        await Until(()=>window.currentCustomer!=null);
        var third=window.currentCustomer;
        await Until(()=>third && third.StartedWaiting);
        game.timeRemaining=120;
        for(int i=0;i<500 && window.Walkouts==0;i++)await Task.Delay(100);
        Check(window.Walkouts>0 && third.CurrentState==Customer.CustomerState.Leaving,"walkout after queued wait");
        Debug.Log("[Choice] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Choice] FAIL "+e);}
}
CheckViews();
return "Watch for [Choice] COMPLETE";
