// Run after Verify-Diner in the same Level 1 session, with all fixtures idle.
using UnityEngine;
using System.Linq;

var set=Object.FindFirstObjectByType<DinerReference>();
if(!Application.isPlaying || !set)return "Start a Level 1 shift first";
var lights=set.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Spot).ToArray();
if(lights.Length!=3 || lights.Any(l=>l.enabled))return "Expected three idle lamps";
var old=RenderTexture.active;
var stage=new GameObject("Counter photometry");
var cam=stage.AddComponent<Camera>();
cam.enabled=false;
cam.orthographic=true;
cam.orthographicSize=.37f;
cam.aspect=6;
cam.nearClipPlane=.01f;
cam.farClipPlane=3;
cam.transform.SetPositionAndRotation(new Vector3(0,1.97f,4.5f),Quaternion.Euler(90,0,0));
var rt=RenderTexture.GetTemporary(384,64,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
var tex=new Texture2D(384,64,TextureFormat.RGB24,false);
Color32[] Sample(){
    cam.Render();
    RenderTexture.active=rt;
    tex.ReadPixels(new Rect(0,0,384,64),0,0);
    return tex.GetPixels32();
}
try{
    cam.targetTexture=rt;
    var baseline=Sample();
    string report="";
    foreach(var lamp in lights){
        lamp.intensity=4.8f;
        lamp.enabled=true;
        var lit=Sample();
        lamp.enabled=false;
        lamp.intensity=0;
        int close=0,far=0;
        for(int i=0;i<lit.Length;i++){
            float dx=Mathf.Abs(((i%384+.5f)/384f-.5f)*4.44f-lamp.transform.position.x);
            int diff=lit[i].r-baseline[i].r+lit[i].g-baseline[i].g+lit[i].b-baseline[i].b;
            if(diff>8 && dx<.57f)close++;
            if(diff>8 && dx>1.85f)far++;
        }
        report+=lamp.name+" near="+close+" distant="+far+" / ";
        if(close<150 || far>50)throw new System.Exception(report);
    }
    return "PASS "+report;
}finally{
    foreach(var lamp in lights){lamp.enabled=false;lamp.intensity=0;}
    cam.targetTexture=null;
    RenderTexture.active=old;
    RenderTexture.ReleaseTemporary(rt);
    Object.Destroy(tex);
    Object.Destroy(stage);
}
