// Run in Edit Mode at MainMenu. Emits a local geometry snapshot for Report-Layouts.cjs.
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;

if(Application.isPlaying || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().name!="MainMenu" ||
   SceneManager.GetActiveScene().isDirty) return "Use a clean MainMenu in Edit Mode";
var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
var body=player.GetComponent<CapsuleCollider>();
var speed=player.GetComponent<NetworkPlayerController>().moveSpeed;
var output=new System.Text.StringBuilder();
void Row(params object[] cells)=>output.AppendLine(string.Join("\t",cells.Select(x=>System.Convert.ToString(x,CultureInfo.InvariantCulture))));
const float step=.125f;
float r=body.radius;
var up=Vector3.up;
int mask=0;
for(int layer=0;layer<32;layer++)if(!Physics.GetIgnoreLayerCollision(player.layer,layer))mask|=1<<layer;
Row("grid",step,r,body.height,speed);
for(int level=1;level<=3;level++)
{
    var scene=EditorSceneManager.OpenScene($"Assets/Scenes/Level{level}.unity",OpenSceneMode.Additive);
    try
    {
        Physics.SyncTransforms();
        var roots=scene.GetRootGameObjects();
        var stations=roots.SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>()).Where(x=>x is IInteractable)
            .OrderBy(x=>x.name,System.StringComparer.Ordinal).ToArray();
        var window=stations.OfType<OrderWindow>().Single();
        var manager=roots.SelectMany(x=>x.GetComponentsInChildren<CustomerManager>()).Single();
        var guest=manager.customerPrefab.GetComponent<CapsuleCollider>();
        if(!guest || !guest.enabled || guest.isTrigger || body.direction!=1 || body.center!=Vector3.zero)
            throw new System.Exception("Review capsule settings");
        Row("room",level,guest.radius,Physics.GetIgnoreLayerCollision(player.layer,guest.gameObject.layer));
        var spot=typeof(OrderWindow).GetMethod("Spot",BindingFlags.NonPublic|BindingFlags.Instance);
        for(int n=1;n<=OrderWindow.Capacity;n++)
        {
            var q=(Vector3)spot.Invoke(window,new object[]{n});
            Row("guest","Q"+n,q.x,q.z);
        }
        foreach(var role in new[]{"Blind","Deaf","Mute"})
        {
            var spawn=roots.Single(x=>x.name==role+"Spawn").transform.position;
            var mid=spawn+up*(body.height/2+.01f);
            var axis=up*(body.height/2-r);
            var hits=Physics.OverlapCapsule(mid-axis,mid+axis,r,mask,QueryTriggerInteraction.Ignore);
            Row("spawn",role,spawn.x,spawn.z,string.Join(",",hits.Select(h=>h.name).OrderBy(h=>h)));
        }
        foreach(var c in roots.SelectMany(x=>x.GetComponentsInChildren<Collider>()).Where(c=>c.enabled &&
            !c.isTrigger && (mask&(1<<c.gameObject.layer))!=0).OrderBy(c=>c.name,System.StringComparer.Ordinal))
        {
            var b=c.bounds;
            if(b.max.y<=.01f || b.min.y>=body.height || b.max.x < -7 || b.min.x > 7 || b.max.z < -9 || b.min.z > 9)continue;
            Row("box",c.name,b.center.x,b.center.z,b.size.x,b.size.z);
        }
        // Test actual capsule sweeps along four axes. Reverse edges are symmetric.
        var dirs=new[]{Vector3.right,Vector3.forward,Vector3.right+Vector3.forward,Vector3.left+Vector3.forward};
        var clear=new HashSet<Vector2Int>();
        Vector3 Pos(Vector2Int key)=>new Vector3(key.x*step,body.height/2+.01f,key.y*step);
        var half=up*(body.height/2-r);
        for(int x=-56;x<=56;x++)
        for(int z=-72;z<=72;z++)
        {
            var key=new Vector2Int(x,z);
            var p=Pos(key);
            if(Physics.CheckCapsule(p-half,p+half,r,mask,QueryTriggerInteraction.Ignore))continue;
            clear.Add(key);
            int edges=0;
            for(int d=0;d<dirs.Length;d++)
                if(!Physics.CapsuleCast(p-half,p+half,r,dirs[d].normalized,dirs[d].magnitude*step,mask,QueryTriggerInteraction.Ignore))edges|=1<<d;
            Row("cell",x,z,edges);
        }
        foreach(var station in stations)
        {
            var t=station.transform.position;
            string name=station switch{
                OrderWindow _=>"Window",Table table=>table.seatPosition ? table.name.Replace("DiningTable_","T"):"Pass",
                IngredientCrate crate=>crate.ingredientPrefab.name, Hob _=>station.name.Replace("CookingHob_","H"),
                CookingPot _=>"Pot",CuttingBoard _=>"Board",TrashCan _=>"Trash",RestockStation _=>"Restock",_=>station.name};
            Row("target",name,t.x,t.y,t.z);
            if(station is Table seat && seat.seatPosition)
            {
                var g=seat.seatPosition.position;
                Row("guest","Seat"+name,g.x,g.z);
            }
            foreach(var key in clear.OrderBy(k=>k.x).ThenBy(k=>k.y))
            {
                var p=Pos(key);
                var delta=Vector3.ProjectOnPlane(t-p,up);
                if(delta.sqrMagnitude>4f || delta.sqrMagnitude<.01f)continue;
                // Match PlayerInteract.Nearby and InteractWithClosest when facing this target.
                var center=p+up*.5f+delta.normalized*.6f;
                float own=float.PositiveInfinity,other=float.PositiveInfinity;
                string rival="";
                foreach(var hit in Physics.OverlapSphere(center,1.8f))
                {
                    var a=hit.GetComponent<IInteractable>()??hit.GetComponentInParent<IInteractable>();
                    if(a==null)continue;
                    float distance=Vector3.Distance(hit.transform.position,p);
                    if(object.ReferenceEquals(a,station))own=Mathf.Min(own,distance);
                    else if(distance<other){other=distance;rival=hit.name;}
                }
                if(float.IsInfinity(own))continue;
                Row("reach",name,key.x,key.y,own,Mathf.Min(other,20),rival);
            }
        }
    }
    finally{EditorSceneManager.CloseScene(scene,true);}
}
var path=System.IO.Path.GetFullPath("LocalArchive~/layout-scan.tsv");
System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
System.IO.File.WriteAllText(path,output.ToString(),new System.Text.UTF8Encoding(false));
return "Survey complete, "+output.Length+" characters. Active scene "+SceneManager.GetActiveScene().name;
