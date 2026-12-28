// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// Only this solo clock-boundary test advances time. The separate Windows route runs in real time.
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
            Debug.Log("[Clock] PASS "+label);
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
        await Until(()=>manager.Rhythm!=null && !UnityEditor.ShaderUtil.anythingCompiling);
        var day=manager.Rhythm;
        var window=manager.orderWindow;
        var a=new DinerRhythm(new System.Random(13));
        var b=new DinerRhythm(new System.Random(17));
        Check(day.Natural && a.Due(0)!=b.Due(0),"variable daily arrival times");
        for(int seed=0;seed<1000;seed++)
        {
            var r=new DinerRhythm(new System.Random(seed));
            for(int j=1;j<r.Slots;j++)
                if(r.Due(j)-r.Due(j-1)<4 || r.Due(j)>142)throw new System.Exception("invalid spacing");
            if(r.Advance(150,true)>=0 || r.Pending>=0)throw new System.Exception("late guest");
        }
        Check(true,"1000 schedules respect spacing and cutoff");
        Customer[] Line()=>UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None)
            .Where(c=>c.Object && c.Object.IsValid && c.InLine).OrderBy(c=>c.LinePosition).ToArray();
        for(int i=0;i<4;i++)
        {
            game.timeRemaining=180-day.Due(i);
            await Until(()=>window.WaitingCount==i+1);
            await Task.Delay(1200);
        }
        var line=Line();
        Check(line.Length==4 && line.All(c=>c.Ticket==0),"four guests without taking an order");
        game.timeRemaining=180-day.Due(4);
        await Until(()=>day.Lost>0);
        Check(day.Admitted==4 && day.Pending<0,"full line skips excess arrivals");
        await Task.Delay(8500);
        Debug.Log("[Clock] spots "+string.Join(" ",line.Select(c=>c.transform.position.ToString())));
        Check(line.Select((c,i)=>Vector3.ProjectOnPlane(c.transform.position-window.customerStandPoint.position-Vector3.left*i*1.35f,Vector3.up).magnitude<.45f).All(x=>x),"four distinct reachable spots");
        // Sweep the Waiter's capsule from the east opening to the west table.
        // Stay below the line, then turn toward the seats.
        var physics=Physics.defaultPhysicsScene;
        var hits=new Collider[32];
        var blockers=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<=70;i++)
        {
            var point=new Vector3(4.08f-i*.1f,0,-.92f);
            int n=physics.OverlapCapsule(point+Vector3.up*.51f,point+Vector3.up*1.49f,.5f,hits,~0,QueryTriggerInteraction.Ignore);
            for(int j=0;j<n;j++)blockers.Add(hits[j].name);
        }
        Check(blockers.Count==0,"delivery aisle clear "+string.Join(",",blockers));
        line[1].OnOrderTaken();
        Check(line[1].Ticket==0 && window.GetWaitingCustomer()==line[0],"no cutting in");
        game.timeRemaining=39;
        await Until(()=>day.Attempts>=day.Slots-1);
        await Until(()=>game.LastCall && hud.timerText.text.Contains("LAST CALL"));
        string folder=System.IO.Path.GetFullPath("LocalArchive~/Queue/");
        System.IO.Directory.CreateDirectory(folder);
        await Task.Delay(350);
        ScreenCapture.CaptureScreenshot(folder+"LastCall.png");
        Check(hud.timerText.text.Contains("0:38") && game.IsServing && !game.DoorsClosed && day.Attempts==day.Slots,"last call on live HUD");
        await Until(()=>game.DoorsClosed && hud.timerText.text.Contains("DOORS CLOSED"));
        await Task.Delay(350);
        ScreenCapture.CaptureScreenshot(folder+"Finish.png");
        Check(hud.timerText.text.Contains("0:30") && day.Pending<0 && day.Lost==day.Slots-4 && game.IsServing && manager.orderWindow.currentCustomer,"no extra admission, existing line stays");
        await Task.Delay(500);
        game.timeRemaining=.3f;
        await Until(()=>game.isGameOver);
        Check(!GameManager.ActionsAllowed && !game.LastCall,"deadline still closes service");
        game.RequestRestart(game.ShiftNumber);
        await Until(()=>game.IsServing && game.ShiftNumber==2 && manager.Rhythm!=day);
        Check(!game.LastCall && manager.Rhythm.Attempts==0 && manager.Rhythm.Pending<0 && !manager.orderWindow.currentCustomer && window.WaitingCount==0 && window.Walkouts==0 && Line().Length==0,"clean next day");
        Debug.Log("[Clock] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Clock] FAIL "+e);}
}
CheckViews();
return "Watch for [Clock] COMPLETE";
