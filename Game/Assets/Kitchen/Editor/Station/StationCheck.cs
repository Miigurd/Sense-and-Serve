using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Kitchen.Cooking;
using View=Kitchen.Cooking.StationPreview.View;

namespace Kitchen.Editor
{
    public static class StationCheck
    {
        const string Source="Assets/Kitchen/Resources/Morning.counter";

        [MenuItem("Kitchen/Inspect breakfast station")]
        public static void InspectMenu() => Debug.Log(Inspect());
        public static string Inspect()
        {
            AssetDatabase.ImportAsset(Source,ImportAssetOptions.ForceUpdate);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            var s=Object.Instantiate(asset).GetComponent<StationPreview>();
            try
            {
                int Count(Transform t,int limit)
                {
                    int n=t.GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh.triangles.Length/3);
                    if(n<1 || n>limit) throw new System.Exception(t.name+" triangles "+n);
                    return n;
                }
                if(ShaderUtil.ShaderHasError(s.paint.shader)) throw new System.Exception("Paint shader");
                foreach(float lift in new[]{0f,.5f,1f})
                {
                    s.Pose(View.Grip,false,false,false,lift);
                    foreach(string side in new[]{"Left","Right"})
                    {
                        var socket=s.room.Find(side+"/Grip");
                        var arm=s.cook.Find(side=="Left"?"A":"B");
                        var wrist=arm.Find("Hand");
                        if(Vector3.Distance(socket.position,wrist.position)>.001f ||
                           Vector3.Distance(arm.Find("Forearm").TransformPoint(Vector3.up*.262f),
                               wrist.TransformPoint(new Vector3(0,.038f,.038f)))>.001f)
                            throw new System.Exception("Grip "+side);
                        var p=s.lens.WorldToViewportPoint(wrist.position);
                        if(p.x<.05f || p.x>.95f || p.y<.05f || p.y>.95f || p.z<0)
                            throw new System.Exception("Framing "+p);
                    }
                }
                s.Pose(View.Grip,false,true);
                if(Vector3.Distance(s.cook.Find("A/Hand").position,s.room.Find("Left/Grip").position)<.09f)
                    throw new System.Exception("Release");
                s.Pose(View.Finish,false,false,true,0,1);
                if(s.room.Find("Bell/Button").localPosition.y>.044f || !s.room.Find("Plate/Tapa").gameObject.activeSelf)
                    throw new System.Exception("Bell or plate");
                int station=Count(s.room.Find("Green tile"),2500)+Count(s.room.Find("Griddle"),2500)+Count(s.room.Find("Study flames"),500);
                int shell=s.room.Find("Left").GetComponent<MeshFilter>().sharedMesh.triangles.Length/3;
                if(station>2500 || shell>400) throw new System.Exception("Station budget");
                return $"Prep/Cook/Finish {Count(s.prep,4000)}/{Count(s.cook,4000)}/{Count(s.finish,4000)}, "+
                    $"counter + stove {station}, "+
                    $"plate incl. both {Count(s.room.Find("Plate"),1200)}, tray incl. food {Count(s.room.Find("Tray"),1200)}, "+
                    $"bell {Count(s.room.Find("Bell"),400)}, pan shell {shell}";
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        [MenuItem("Kitchen/Render breakfast station")]
        public static void RenderMenu() => Debug.Log(Capture());
        public static string Capture()
        {
            var report=Inspect();
            var s=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source)).GetComponent<StationPreview>();
            const string dir="Builds/Station-Views/";
            Directory.CreateDirectory(dir);
            var prev=RenderTexture.active;
            try
            {
                void Shot(string id,View view,bool neutral=false,bool open=false,bool tapa=false,float lift=0,float bell=0)
                {
                    s.Pose(view,neutral,open,tapa,lift,bell);
                    int w=view==View.Crew?180:1280,h=view==View.Crew?104:720;
                    var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
                    var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
                    try
                    {
                        s.lens.targetTexture=rt;
                        s.lens.Render();
                        RenderTexture.active=rt;
                        tex.ReadPixels(new Rect(0,0,w,h),0,0);
                        tex.Apply();
                        bool blank=tex.GetPixels32().All(c=>c.r+c.g+c.b==0);
                        if(blank!=(view==View.Cook)) throw new System.Exception("Visibility "+id);
                        File.WriteAllBytes(dir+id+".png",tex.EncodeToPNG());
                    }
                    finally
                    {
                        RenderTexture.active=prev;
                        s.lens.targetTexture=null;
                        RenderTexture.ReleaseTemporary(rt);
                        Object.DestroyImmediate(tex);
                    }
                }
                Shot("Morning",View.Counter);
                Shot("Neutral",View.Counter,true);
                Shot("Grip",View.Grip);
                Shot("Release",View.Grip,false,true);
                Shot("Lift",View.Grip,false,false,false,1);
                Shot("Crew",View.Crew);
                Shot("Prep",View.Prep);
                Shot("Finish",View.Finish);
                Shot("Tapa",View.Finish,false,false,true,0,1);
                Shot("Cook",View.Cook);
                Shot("Approach",View.Approach);
                return report;
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }
    }
}
