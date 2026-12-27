// Submit to the Editor in a fresh MainMenu Play session. Stop Play Mode after the report.
// The temporary solo host stages the service dilemma, changes cameras and samples real tables.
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
        var set=game.GetComponent<DinerReference>();
        void Check(bool ok,string label)
        {
            if(!ok)throw new System.Exception(label);
            Debug.Log("[Diner] PASS "+label);
        }
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
        var avatar=runner.Spawn(prefab,new Vector3(0,1,5.5f),Quaternion.identity,runner.LocalPlayer);
        runner.SetPlayerObject(runner.LocalPlayer,avatar);
        var player=avatar.GetComponent<NetworkPlayerController>();
        var actor=avatar.GetComponent<PlayerInteract>();
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var manager=UnityEngine.Object.FindFirstObjectByType<CustomerManager>();
        var monitor=ManagerMonitorUI.Instance;
        var pass=Table.allTables.First(t=>!t.seatPosition);
        var body=avatar.GetComponent<Fusion.Addons.Physics.NetworkRigidbody>();
        void Go(float x,float z,float direction)
        {
            body.Teleport(new Vector3(x,1,z),Quaternion.Euler(0,direction,0));
        }
        void Role(PlayerRole role)
        {
            player.Role=role;
            player.UpdateRoleMechanics();
        }
        string folder="LocalArchive~/ArtChecks/";
        System.IO.Directory.CreateDirectory(folder);
        async Task Shot(string file)
        {
            await Task.Delay(550);
            ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(folder+file+".png"));
            await Task.Delay(240);
        }
        void Post(Customer guest,string dish)
        {
            typeof(PlayerInteract).GetMethod("Send",flags).Invoke(actor,new object[]{guest,PlayerInteract.Command.Designate,dish,Vector3.zero,Color.white,0});
        }
        async Task Use(Table t,bool fromPass)
        {
            Go(t.transform.position.x,t.transform.position.z+(fromPass?-1.16f:1.18f),fromPass?0:180);
            await Task.Delay(420);
            t.Interact(actor);
            await Task.Delay(350);
        }
        Role(PlayerRole.Deaf);
        Check(manager.StageHandoff(),"staged shift");
        // Wait for Fusion Render and the scene's LateUpdate after the first spawn.
        int stagedFrame=Time.frameCount;
        for(int i=0;i<150 && (Time.frameCount-stagedFrame<5 ||
            !set.GetComponentsInChildren<MeshRenderer>().Any(x=>x.sharedMaterial==set.Enamel));i++)
            await Task.Delay(80);
        var guests=UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None);
        var a=guests.First(g=>g.Open);
        var b=guests.First(g=>!g.Open);
        Check(set && set.GetComponentsInChildren<Collider>().Length==0,"no new collision geometry");
        var plate=set.GetComponentsInChildren<MeshRenderer>().First(x=>x.sharedMaterial==set.Enamel);
        Check(Mathf.Abs(plate.bounds.size.x-.7f)<.006f && Mathf.Abs(plate.bounds.min.y-pass.itemAnchor.position.y)<.006f,"Lumpia rim and contact");
        for(int i=0;i<150 && UnityEditor.ShaderUtil.anythingCompiling;i++)await Task.Delay(100);
        if(UnityEditor.ShaderUtil.anythingCompiling)throw new System.Exception("Shader warmup incomplete");
        int frames=Time.frameCount;
        float start=Time.realtimeSinceStartup;
        Go(-1.7f,5.65f,180);
        await Shot("ChefNormal");
        Role(PlayerRole.Mute); Go(4.9f,1,260);
        await Shot("ManagerNormal");
        Role(PlayerRole.Blind); Go(0,3.16f,180);
        await Shot("WaiterNormal");
        Check((Camera.main.cullingMask & (1<<set.gameObject.layer))==0,"Waiter excludes scenery");
        b.OnOrderTaken();
        await Shot("WaiterRush");
        Role(PlayerRole.Mute);
        await Task.Delay(270);
        Post(b,"Beef Tapa");
        monitor.OpenMonitor();
        await Shot("ManagerRush");
        monitor.CloseMonitor();
        Role(PlayerRole.Deaf);Go(-2,5.61f,165);
        await Shot("ChefRush");
        Check(a.Posted.Length>0 && b.Posted.ToString()=="Beef Tapa","both postings active");
        Debug.Log("[Diner] sampling "+Screen.width+"x"+Screen.height+" frames "+(Time.frameCount-frames)+" in "+(Time.realtimeSinceStartup-start)+"s");
        for(int i=0;i<170 && b.CurrentState!=Customer.CustomerState.WaitingForFood;i++)await Task.Delay(130);
        Check(b.CurrentState==Customer.CustomerState.WaitingForFood,"second seat");
        Role(PlayerRole.Blind);
        var food=pass.currentItem;
        await Use(pass,true);
        Check(actor.heldItem==food && food,"pickup");
        await Shot("WaiterCarry");
        int score=game.teamScore;
        await Use(b.assignedTable,false);
        Check(b.assignedTable.currentItem==food && game.teamScore==score,"wrong table retains the plate without payment");
        await Shot("WaiterMistake");
        Role(PlayerRole.Mute);
        await Shot("ManagerMistake");
        Role(PlayerRole.Deaf);
        await Shot("ChefMistake");
        Role(PlayerRole.Blind);
        await Use(b.assignedTable,false);
        await Use(a.assignedTable,false);
        Check(game.teamScore>score && !actor.heldItem,"recovered plate served");
        var receiver=SignalReceiver.Instance;
        await Task.Delay(1200);
        var intensity=receiver.kitchenLights.Select(l=>l.intensity).ToArray();
        var colors=receiver.kitchenLights.Select(l=>l.color).ToArray();
        Role(PlayerRole.Mute);
        monitor.OpenMonitor();
        monitor.ShowFloor(true);
        monitor.SwitchTab(1);
        await Task.Delay(700);
        var recipes=new[]{"Lumpia","Beef Tapa","Tocino"};
        var fixtures=set.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Spot).ToArray();
        Check(fixtures.Length==3 && fixtures.All(l=>!l.enabled),"three idle spotlights");
        foreach(var dish in recipes.Append("Tocino"))
        {
            var card=GameObject.Find("DishCard_"+dish);
            var button=card.GetComponentsInChildren<UnityEngine.UI.Button>().First(btn=>btn.name=="SignalButton");
            int before=receiver.Sequence;
            button.onClick.Invoke();
            await Task.Delay(240);
            Check(receiver.Lit && receiver.Sequence==before+1 && receiver.LastDish==dish &&
                fixtures.Count(l=>l.enabled)==1 && fixtures.Any(l=>l.enabled && l.name==dish+" spotlight" &&
                l.color==ManagerMonitorUI.RecipeColors[dish] && l.intensity>0),"panel light "+dish);
        }
        ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(folder+"ManagerLight.png"));
        await Task.Delay(110);
        monitor.CloseMonitor();
        Role(PlayerRole.Deaf);Go(-1.7f,5.65f,180);
        await Task.Delay(170);
        ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(folder+"ChefLight.png"));
        await Task.Delay(345);
        Check(receiver.Pulse>0 && receiver.Pulse<1 && fixtures.Any(l=>l.enabled && l.intensity<4.8f),"fading fixture");
        await Task.Delay(650);
        Check(!receiver.Lit && fixtures.All(l=>!l.enabled && l.intensity==0) &&
            receiver.kitchenLights.Select(l=>l.intensity).SequenceEqual(intensity) &&
            receiver.kitchenLights.Select(l=>l.color).SequenceEqual(colors),"restored kitchen lighting");

        var hobs=UnityEngine.Object.FindObjectsByType<Hob>(FindObjectsSortMode.None)
            .Where(h=>!h.currentItem).OrderBy(h=>h.name).Take(3).ToArray();
        Check(hobs.Length==3,"three free hobs");
        var source=recipes.Select(n=>RecipeDatabase.Instance.GetRecipeByName(n).rawPrefab).ToArray();
        for(int i=0;i<3;i++)
            typeof(Appliance).GetMethod("SpawnCombinedItem",flags).Invoke(hobs[i],new object[]{source[i]});
        await Shot("ChefRaw");
        Check(hobs.Select(h=>h.currentItem.itemName).SequenceEqual(new[]{"GroundMeat","BeefStrips","PorkSlices"}),"raw set");
        async Task WaitFor(string prefix)
        {
            for(int i=0;i<120;i++){
                if(hobs.All(h=>h.currentItem && h.currentItem.itemName.StartsWith(prefix)))return;
                await Task.Delay(100);
            }
            throw new System.Exception("Hobs did not reach "+prefix);
        }
        await WaitFor("Cooked");
        await Shot("ChefCooked");
        Check(hobs.Select(h=>h.currentItem.itemName).SequenceEqual(new[]{"CookedLumpia","CookedBeefTapa","CookedTocino"}),"cooked set");
        await WaitFor("Burnt");
        await Shot("ChefBurnt");
        Check(hobs.Select(h=>h.currentItem.Scorch).SequenceEqual(new[]{HoldableItem.BurnShape.Rolls,
            HoldableItem.BurnShape.Strips,HoldableItem.BurnShape.Slices}),"ash retains three silhouettes");
        foreach(var dish in recipes)
        {
            Role(PlayerRole.Mute);
            await Task.Delay(200);
            monitor.BroadcastDishSignal(dish,ManagerMonitorUI.RecipeColors[dish]);
            await Task.Delay(140);
            Role(PlayerRole.Deaf);
            await Task.Delay(200);
            ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath(folder+"Lamp"+dish.Replace(" ","")+".png"));
            await Task.Delay(880);
        }
        // Same camera and no capture work during either sample. Local replay only.
        for(int mode=0;mode<2;mode++)
        {
            int first=Time.frameCount;
            float began=Time.realtimeSinceStartup;
            for(int i=0;i<6;i++)
            {
                if(mode==1)receiver.FlashLight(ManagerMonitorUI.RecipeColors[recipes[i%3]]);
                await Task.Delay(750);
            }
            Debug.Log($"[Diner] {(mode==0?"idle":"signaling")} {Time.frameCount-first} frames in {Time.realtimeSinceStartup-began:F3}s");
        }
        await Task.Delay(500);
        Debug.Log("[Diner] COMPLETE");
    }
    catch(System.Exception e){Debug.LogError("[Diner] FAIL "+e);}
}
CheckViews();
return "Watch the Console for [Diner]";
