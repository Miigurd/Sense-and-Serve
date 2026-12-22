using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BaselineInventory
{
    const string Folder = "LocalArchive~/Baseline";
    static string Source(UnityEngine.Object o) => o ? AssetDatabase.GetAssetPath(o) + "#" + o.name : "";
    static string Hierarchy(Transform t) => (t.parent ? Hierarchy(t.parent) + "/" : "") + t.name;
    static string Row(params object[] cells) => string.Join("\t", cells.Select(x =>
        Convert.ToString(x, System.Globalization.CultureInfo.InvariantCulture).Replace("\t", " ").Replace("\n", " ").Replace("\r", "")));

    [MenuItem("SenseAndServe/Export Baseline Inventory")]
    public static void Export()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Start in one saved scene");
        Directory.CreateDirectory(Folder);
        var layout = new List<string> { Row("scene","type","object","x","y","z","settings") };
        var visuals = new List<string> { Row("context","path","active","component","prefab","asset","materials","triangles","layer") };
        var dependencies = new List<string> { Row("context","path","guid") };
        void Scan(string context,GameObject root)
        {
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (!c) continue;
                var t = c.transform;
                string settings = c switch
                {
                    IngredientCrate a => a.ingredientPrefab.name + (a.isInfiniteStock ? " infinite" : " x" + a.maxStock),
                    Table a => a.seatPosition ? "seat" : "pass",
                    Hob a => $"cook {a.timeToCook} burn {a.timeToBurn}",
                    CookingPot a => $"cook {a.timeToCook} burn {a.timeToBurn}",
                    CuttingBoard a => "chops " + a.targetChops,
                    RestockStation a => "cost " + a.orderCost,
                    CustomerManager a => "interval " + a.spawnInterval,
                    OrderWindow _ => "window",
                    Appliance _ => "station",
                    Transform _ when t.name.EndsWith("Spawn") => "spawn",
                    _ => null
                };
                if (settings != null)
                    layout.Add(Row(context,c.GetType().Name,Hierarchy(t),t.position.x,t.position.y,t.position.z,settings));
                if (!(c is Renderer || c is Graphic || c is Animator)) continue;
                var mesh = c is SkinnedMeshRenderer sk ? sk.sharedMesh : c is MeshRenderer ? c.GetComponent<MeshFilter>()?.sharedMesh : null;
                var asset = c switch
                {
                    SpriteRenderer s => Source(s.sprite),
                    Image i => Source(i.sprite),
                    RawImage i => Source(i.texture),
                    TMPro.TMP_Text label => Source(label.font),
                    Animator a => Source(a.runtimeAnimatorController),
                    _ => Source(mesh)
                };
                var mats = c is Renderer r ? string.Join("|",r.sharedMaterials.Select(Source)) : "";
                long tris = 0;
                if (mesh) for (int i=0;i<mesh.subMeshCount;i++)
                    if (mesh.GetTopology(i)==MeshTopology.Triangles) tris += mesh.GetIndexCount(i)/3;
                visuals.Add(Row(context,Hierarchy(t),c.gameObject.activeInHierarchy,c.GetType().Name,
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject),asset,mats,tris,c.gameObject.layer));
            }
        }
        foreach (var entry in EditorBuildSettings.scenes.Where(x=>x.enabled))
        {
            bool opened = SceneManager.GetActiveScene().path != entry.path;
            var scene = opened ? EditorSceneManager.OpenPreviewScene(entry.path) : SceneManager.GetActiveScene();
            try
            {
                foreach (var root in scene.GetRootGameObjects()) Scan(scene.name,root);
                foreach (var path in AssetDatabase.GetDependencies(entry.path).Where(p=>p.StartsWith("Assets/")))
                    dependencies.Add(Row(scene.name,path,AssetDatabase.AssetPathToGUID(path)));
            }
            finally { if (opened) EditorSceneManager.ClosePreviewScene(scene); }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            Scan(path,AssetDatabase.LoadAssetAtPath<GameObject>(path));
        }
        File.WriteAllLines(Folder+"/stations.tsv",layout);
        File.WriteAllLines(Folder+"/visuals.tsv",visuals);
        File.WriteAllLines(Folder+"/dependencies.tsv",dependencies);
        Debug.Log($"Baseline exported {layout.Count-1} layout entries and {visuals.Count-1} visual entries");
    }
}
