// Run via Unity in Play Mode from MainMenu after building the static survey.
// Only the initial placement is teleported. A failed turn stays in the report.
using UnityEngine;
using Fusion;
using System.Linq;
using System.Threading.Tasks;
using System.Globalization;
using System.IO;

if(!Application.isPlaying || NetworkRunner.Instances.Count!=0 ||
    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="MainMenu")return "Start in idle MainMenu Play Mode";
async void Run()
{
    try
    {
        var routes=File.ReadAllLines("LocalArchive~/route-drives.tsv").Select(s=>s.Split('\t')).ToArray();
        var go=new GameObject("Route timing");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var runner=go.AddComponent<NetworkRunner>();
        var events=go.AddComponent<NetworkEvents>();
        events.OnInput ??= new NetworkEvents.InputEvent();
        runner.ProvideInput=true;
        var result=await runner.StartGame(new StartGameArgs{GameMode=GameMode.Single,Scene=SceneRef.FromIndex(2),
            SceneManager=go.AddComponent<NetworkSceneManagerDefault>()});
        if(!result.Ok)throw new System.Exception("Runner failed");
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
        var report=new System.Text.StringBuilder("Level\tRole\tFrom\tTo\tRun\tPlanSeconds\tElapsedSeconds\tResult\tStopX\tStopZ\n");
        async Task Wait(System.Func<bool> condition)
        {
            for(int i=0;i<600 && !condition();i++)await Task.Delay(100);
            if(!condition())throw new System.Exception("Timeout");
        }
        float Parse(string text)=>float.Parse(text,CultureInfo.InvariantCulture);
        for(int level=1;level<=3;level++)
        {
            if(level>1)runner.LoadScene(SceneRef.FromIndex(level+1));
            await Wait(()=>GameManager.Instance && GameManager.Instance.Object && GameManager.Instance.Object.IsValid &&
                GameManager.Instance.currentLevel==level && GameManager.Instance.IsServing);
            var game=GameManager.Instance;
            var manager=UnityEngine.Object.FindFirstObjectByType<CustomerManager>();
            manager.customerPrefab=null;
            var marker=GameObject.Find("BlindSpawn").transform;
            var start=marker.position+Vector3.up;
            var avatar=runner.Spawn(prefab,start,marker.rotation,runner.LocalPlayer);
            runner.SetPlayerObject(runner.LocalPlayer,avatar);
            var controller=avatar.GetComponent<NetworkPlayerController>();
            controller.Role=PlayerRole.Blind;
            controller.UpdateRoleMechanics();
            runner.RemoveCallbacks(controller);
            var rb=avatar.GetComponent<Rigidbody>();
            var drive=avatar.GetComponent<Fusion.Addons.Physics.NetworkRigidbody>();
            var capsule=avatar.GetComponent<CapsuleCollider>();
            var window=manager.orderWindow.GetComponent<Collider>();
            bool overlap=Physics.ComputePenetration(capsule,start,marker.rotation,window,window.transform.position,window.transform.rotation,
                out var dir,out var depth);
            await Task.Delay(650);
            Debug.Log($"[Routes] L{level} spawn penetration={(overlap?depth:0):F3} settled={rb.position:F3}");
            Vector3[] path=null;
            int index=0;
            float started=0,elapsed=0;
            bool active=false;
            void Move(NetworkRunner source,NetworkInput input)
            {
                var data=new PlayerInputData();
                if(active && source==runner)
                {
                    elapsed=started-game.timeRemaining;
                    var pos=rb.position;
                    pos.y=0;
                    while(index<path.Length && (path[index]-pos).magnitude<.14f)index++;
                    if(index==path.Length || elapsed>8)active=false;
                    else
                    {
                        var delta=path[index]-pos;
                        data.moveX=Mathf.Abs(delta.x)>.085f?Mathf.Sign(delta.x):0;
                        data.moveZ=Mathf.Abs(delta.z)>.085f?Mathf.Sign(delta.z):0;
                    }
                }
                input.Set(data);
            }
            events.OnInput.AddListener(Move);
            // Keep shader warmup and the scene-load backlog outside the timing sample.
            await Wait(()=>!UnityEditor.ShaderUtil.anythingCompiling && game.timeRemaining<170);
            for(int f=0;f<45;f++)await Task.Yield();
            foreach(var row in routes.Where(r=>r[0]==level.ToString()))
            {
                controller.Role=row[1]=="Chef"?PlayerRole.Deaf:row[1]=="Manager"?PlayerRole.Mute:PlayerRole.Blind;
                path=row.Skip(5).Select(s=>s.Split(',')).Select(p=>new Vector3(Parse(p[0]),0,Parse(p[1]))).ToArray();
                for(int sample=1;sample<=3;sample++)
                {
                    rb.linearVelocity=Vector3.zero;
                    drive.Teleport(path[0]+Vector3.up,Quaternion.LookRotation(path[1]-path[0]));
                    await Task.Delay(300);
                    index=1;
                    started=game.timeRemaining;
                    active=true;
                    await Wait(()=>!active || !game.IsServing);
                    if(!game.IsServing)throw new System.Exception("Shift expired");
                    var status=index==path.Length?"Reached":"Stalled";
                    report.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6:F3}\t{7}\t{8:F3}\t{9:F3}",
                        level,row[1],row[2],row[3],sample,row[4],elapsed,status,rb.position.x,rb.position.z));
                    File.WriteAllText("LocalArchive~/route-play.tsv",report.ToString());
                    // Retry each route from the same starting point even after a stalled attempt.
                }
                Debug.Log($"[Routes] L{level} {row[2]} to {row[3]} {elapsed:F2}s waypoint {index}/{path.Length}");
            }
            events.OnInput.RemoveListener(Move);
            runner.Despawn(avatar);
        }
        Debug.Log("[Routes] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Routes] FAIL "+e);}
}
Run();
return "Watch for [Routes] COMPLETE";
