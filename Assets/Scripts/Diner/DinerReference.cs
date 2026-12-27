using System.Collections.Generic;
using UnityEngine;

// Owned by the Level 1 scene. Presentation objects are never parented to persistent avatars.
public sealed class DinerReference : MonoBehaviour
{
    readonly Dictionary<string, Mesh> meshes = new();
    readonly HashSet<Renderer> hidden = new();
    Material paint;
    Light sun;
    Transform backWall;
    Camera view;
    float initialFov;
    public Material Paint => paint;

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
        var shader=Resources.Load<Shader>("Diner/Painted");
        paint=new Material(shader){name="Diner paint"};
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
    }

    static bool Live(Fusion.NetworkBehaviour n)=>n && n.Object && n.Object.IsValid;
    void LateUpdate()
    {
        var local=NetworkPlayerController.Local;
        if(backWall && Live(local))backWall.gameObject.SetActive(local.Role!=PlayerRole.Deaf);

    }

    void OnDestroy()
    {
        if(view)view.fieldOfView=initialFov;
        foreach(var r in hidden)if(r)r.forceRenderingOff=false;
        foreach(var mesh in meshes.Values)Destroy(mesh);
        Destroy(paint);
    }
}
