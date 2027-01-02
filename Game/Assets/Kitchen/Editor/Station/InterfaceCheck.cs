using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    public static class InterfaceCheck
    {
        const string Dir="Builds/Interface-Views/";
        static void Require(bool test,string detail)
        {
            if(!test) throw new System.InvalidOperationException(detail);
        }

        [MenuItem("Kitchen/Render ticket interface")]
        public static void Render() => Debug.Log(Capture());

        public static string Capture()
        {
            Directory.CreateDirectory(Dir);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kitchen/Resources/Morning.counter");
            var s=Object.Instantiate(prefab).GetComponent<StationPreview>();
            try
            {
                var ui=s.lens.gameObject.AddComponent<TicketInk>();
                Require(ui.Message=="" && ui.LeftZone=="Rice","Initial placement");
                foreach(int w in new[]{1080,1280,1920})
                {
                    int h=w==1080?640:w*9/16;
                    foreach(var role in new[]{Station.Finish,Station.Prep,Station.Cook})
                    {
                        ui.ChangeSeat(role);
                        Require(ui.Message=="" && (role==Station.Finish || ui.LeftZone=="" && ui.RightZone==""),"Role disclosure");
                        s.FrameStudy(ui);
                        Shot(s.lens,role+"-"+w,w,h);
                    }
                }
                ui.InputKey(KeyCode.H);
                Shot(s.lens,"Dark",1080,640,true);
                ui.InputKey(KeyCode.Alpha4);
                ui.ChangeSeat(Station.Finish);
                Require(ui.Message=="Tocino","Manual note");
                ui.InputKey(KeyCode.Alpha3,true);
                ui.InputKey(KeyCode.M);
                ui.InputKey(KeyCode.T);
                Require(ui.LeftZone=="Egg" && ui.Message=="Tocino" && ui.Beef,"Mismatch corrected");
                ui.InputKey(KeyCode.Return);
                Require(ui.Confirming,"Confirmation");
                s.FrameStudy(ui);
                Shot(s.lens,"Mismatch",1080,640);
                ui.InputKey(KeyCode.Q);
                Require(!ui.Confirming && ui.Message=="" && ui.Slot==1,"Ticket leak");
                ui.InputKey(KeyCode.V);
                s.FrameStudy(ui);
                Require(s.room.Find("Plate/First scoop").gameObject.activeSelf &&
                    !s.room.Find("Plate/Second scoop").gameObject.activeSelf &&
                    !s.room.Find("Plate/Tapa").gameObject.activeSelf,"Wrong plate");
                Shot(s.lens,"Rice",1080,640);
                ui.ChangeSeat(Station.Prep);
                Require(ui.Message=="","Gesture on wrong ticket");
                s.FrameStudy(ui);
                Shot(s.lens,"Second",1080,640);
                ui.InputKey(KeyCode.Q);
                Require(ui.Message=="Tapa","Gesture missing");
                ui.InputKey(KeyCode.Slash);
                Shot(s.lens,"Help",1080,640);
                return "PASS 14 renders, 3 sizes, 3 roles, privacy, mismatched main, confirmation and ticket relays";
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        internal static void Shot(Camera lens,string name,int w,int h,bool dark=false)
        {
            var prev=RenderTexture.active;
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                lens.targetTexture=target;
                lens.Render();
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,w,h),0,0);
                pixels.Apply();
                File.WriteAllBytes(Dir+name+".png",pixels.EncodeToPNG());
                var data=pixels.GetPixels32();
                if(dark) Require(data.All(c=>c.r+c.g+c.b==0),"Hidden view");
                else
                {
                    var ui=lens.GetComponent<TicketInk>();
                    if(ui!=null && ui.live!=null && ui.screen!=null && ui.role==Station.Cook && !ui.wheelOpen && !ui.showHelp)
                        Require(data.Count(c=>c.r+c.g+c.b==0)>w*h*.8f,"Cook background "+name);
                    else Require(data.Count(c=>c.r==23 && c.g==37 && c.b==53)>w*h/30,"Missing Ink "+name);
                    Require(data.Count(c=>c.r==255 && c.g==245 && c.b==217)>100,"Missing type "+name);
                }
            }
            finally
            {
                RenderTexture.active=prev;
                lens.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
        }
    }
}
