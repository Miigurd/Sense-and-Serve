using System.Collections.Generic;
using UnityEngine;

// Owned by the Level 1 scene. Presentation objects are never parented to persistent avatars.
public sealed class DinerReference : MonoBehaviour
{
    readonly Dictionary<string, Mesh> meshes = new();
    readonly Dictionary<NetworkPlayerController,(PlayerRole role,DinerRig rig,PlayerInteract actor)> crew = new();
    readonly Dictionary<Customer,DinerRig> diners = new();
    readonly Dictionary<HoldableItem,Transform> dishes = new();
    readonly HashSet<Renderer> hidden = new();
    Material paint, enamel;
    float next;
    int localLayer;
    Light sun;
    Transform backWall;
    Camera view;
    float initialFov;
    public Material Paint => paint;
    public Material Enamel => enamel;

    internal Transform Part(string key,Transform parent,Vector3 pivot,System.Action<PaintedMesh> build)
    {
        if(!meshes.TryGetValue(key,out var mesh))
        {
            var shape=new PaintedMesh();
            build(shape);
            mesh=shape.Bake(key);
            meshes.Add(key,mesh);
        }
        var go=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pivot;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial=paint;
        return go.transform;
    }

    void Hide(GameObject source)
    {
        if(!source)return;
        foreach(var r in source.GetComponentsInChildren<Renderer>(true))
        {
            if((r is MeshRenderer || r is SkinnedMeshRenderer) && !r.forceRenderingOff)
            {
                r.forceRenderingOff=true;
                hidden.Add(r);
            }
        }
    }

    void Awake()
    {
        localLayer=LayerMask.NameToLayer("LocalPlayer");
        var shader=Resources.Load<Shader>("Diner/Painted");
        paint=new Material(shader){name="Diner paint"};
        enamel=new Material(shader){name="Lumpia enamel"};
        enamel.SetTexture("_BaseMap",Resources.Load<Texture2D>("Diner/Lumpia_Palette"));
        enamel.SetFloat("_Atlas",1);
        Part("Enamel counter",transform,Vector3.zero,DinerSet.Room);
        backWall=Part("Striped valance",transform,Vector3.zero,DinerSet.BackWall);
        Hide(GameObject.Find("Floor"));
        Hide(GameObject.Find("LobbyRoom"));
        view=Camera.main;
        if(view){initialFov=view.fieldOfView;view.fieldOfView=47;}
        var room=GameObject.Find("Level1_Generated");
        if(room)
        {
            foreach(var r in room.GetComponentsInChildren<MeshRenderer>())
                if(r.name is "Fridge_Deco" or "WallShelf_Deco" or "Pot_Deco" or "TrashCan_Deco" or "StandVisual" ||
                   r.name.StartsWith("Wall_") || r.name.StartsWith("GasStove_") ||
                   r.name.StartsWith("MetalTable_") || r.name.StartsWith("Crate_Vis_") || r.name=="table")
                    Hide(r.gameObject);
        }
        foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if(light.gameObject.scene!=gameObject.scene) continue;
            if(light.type==LightType.Directional)
            {
                sun=light;
                sun.color=new Color(1,.945f,.84f);
                sun.intensity=1.16f;
                sun.shadows=LightShadows.Soft;
                sun.transform.rotation=Quaternion.Euler(51,-32,0);
            }
            else {light.shadows=LightShadows.None;light.intensity*=.04f;}
        }
        lamps=new DinerLamps(this,FindFirstObjectByType<SignalReceiver>());
    }

    internal Transform Dish(string label)
    {
        if(label=="Plated Lumpia")
        {
            var prefab=Resources.Load<GameObject>("Diner/Lumpia_GameStudy");
            var plate=Instantiate(prefab,transform,false);
            plate.name=label;
            var r=plate.GetComponentInChildren<MeshRenderer>();
            r.sharedMaterial=enamel;
            plate.transform.localScale*=.70f/r.bounds.size.x;
            var holder=new GameObject("Plate pivot").transform;
            holder.SetParent(transform,false);
            plate.transform.SetParent(holder,true);
            var bounds=r.bounds;
            plate.transform.position+=holder.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            return holder;
        }
        return Part(label,transform,Vector3.zero,m=>DinerSet.Food(m,label));
    }

    static bool Live(Fusion.NetworkBehaviour n)=>n && n.Object && n.Object.IsValid;
    void Discover()
    {
        foreach(var p in FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None))
        {
            if(!Live(p))continue;
            if(crew.TryGetValue(p,out var previous))
            {
                if(previous.role==p.Role)continue;
                Destroy(previous.rig.Root.gameObject);
            }
            Hide(p.blindModel);Hide(p.muteModel);Hide(p.deafModel);
            var rig=new DinerRig(this,p.Role);
            if(p.HasInputAuthority)
                foreach(var child in rig.Root.GetComponentsInChildren<Transform>())child.gameObject.layer=localLayer;
            crew[p]=(p.Role,rig,p.GetComponent<PlayerInteract>());
        }
        foreach(var c in FindObjectsByType<Customer>(FindObjectsSortMode.None))
        {
            if(!Live(c)||diners.ContainsKey(c))continue;
            if(c.visualModels!=null)foreach(var model in c.visualModels)Hide(model);
            diners.Add(c,new DinerRig(this,null));
        }
        foreach(var food in FindObjectsByType<HoldableItem>(FindObjectsSortMode.None))
        {
            if(!Live(food)||food.isRestockBox||dishes.ContainsKey(food)||string.IsNullOrEmpty(food.itemName))continue;
            var display=Dish(food.Scorch==HoldableItem.BurnShape.None ? food.itemName : "Ash"+food.Scorch);
            Hide(food.gameObject);
            dishes.Add(food,display);
        }
    }

    readonly List<NetworkPlayerController> gonePlayers=new();
    readonly List<Customer> goneGuests=new();
    readonly List<HoldableItem> goneMeals=new();

    DinerLamps lamps;
    void LateUpdate()
    {
        lamps?.Update();
        var local=NetworkPlayerController.Local;
        if(backWall && Live(local))backWall.gameObject.SetActive(local.Role!=PlayerRole.Deaf);
        if(Time.unscaledTime>=next)
        {
            next=Time.unscaledTime+.12f;
            Discover();
            hidden.RemoveWhere(r=>!r);
        }
        foreach(var (p,binding) in crew)
        {
            if(!Live(p)){Destroy(binding.rig.Root.gameObject);gonePlayers.Add(p);continue;}
            var t=p.transform;
            binding.rig.Pose(t.position-Vector3.up*.99f,t.rotation,binding.actor.heldItem,false,Time.deltaTime,Time.time);
        }
        foreach(var (c,rig) in diners)
        {
            if(!Live(c)){Destroy(rig.Root.gameObject);goneGuests.Add(c);continue;}
            bool seated=c.assignedTable && c.assignedTable.seatPosition &&
                (c.CurrentState==Customer.CustomerState.WaitingForFood || c.CurrentState==Customer.CustomerState.Eating);
            var t=c.transform;
            var pos=seated ? c.assignedTable.seatPosition.position:t.position;
            pos.y=.012f;
            var facing=seated?Quaternion.identity:t.rotation;
            rig.Pose(pos,facing,false,seated,Time.deltaTime,Time.time + c.Object.Id.Raw * .71f);
        }
        foreach(var (food,display) in dishes)
        {
            if(!Live(food)){Destroy(display.gameObject);goneMeals.Add(food);continue;}
            display.SetPositionAndRotation(food.transform.position,food.transform.rotation);
        }
        foreach(var p in gonePlayers)crew.Remove(p);
        foreach(var c in goneGuests)diners.Remove(c);
        foreach(var food in goneMeals)dishes.Remove(food);
        gonePlayers.Clear();goneGuests.Clear();goneMeals.Clear();
    }

    void OnDestroy()
    {
        if(view)view.fieldOfView=initialFov;
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        foreach(var mesh in meshes.Values)Destroy(mesh);
        Destroy(paint);Destroy(enamel);
    }
}
