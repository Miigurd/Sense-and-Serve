// Submit in a Level 1 Editor Play session. Generates the art review images under Docs/Reference.
using UnityEngine;
using System.Linq;

var set=UnityEngine.Object.FindFirstObjectByType<DinerReference>();
if(!Application.isPlaying || !set) return "Open a live Level 1 shift first";
string dest="Docs/Reference/";
System.IO.Directory.CreateDirectory(dest);
var studio=new GameObject("Reference stage");
var cam=studio.AddComponent<Camera>();
cam.enabled=false;
cam.clearFlags=CameraClearFlags.SolidColor;
cam.backgroundColor=new Color32(247,229,190,255);
cam.nearClipPlane=.05f;cam.farClipPlane=20;cam.orthographic=true;
var key=RenderSettings.sun;
var original=key.transform.rotation;
var old=RenderTexture.active;
var parts=new System.Collections.Generic.List<Transform>();
var type=typeof(DinerReference).Assembly.GetType("DinerRig");
var origin=new Vector3(0,75,0);
void Capture(string file,Vector3 target,Vector3 direction,float height,int width,int pixels){
 var rt=RenderTexture.GetTemporary(width,pixels,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
 var tex=new Texture2D(width,pixels,TextureFormat.RGB24,false);
 try{
 cam.targetTexture=rt;
 cam.aspect=(float)width/pixels;
 cam.orthographicSize=height;
 cam.transform.position=target+direction.normalized*8;
 cam.transform.LookAt(target);
 cam.Render();RenderTexture.active=rt;
 tex.ReadPixels(new Rect(0,0,width,pixels),0,0);tex.Apply();
 System.IO.File.WriteAllBytes(dest+file+".png",tex.EncodeToPNG());
 }finally{cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
}
Transform Dish(string name,Vector3 position){
 var dish=(Transform)typeof(DinerReference).GetMethod("Dish",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(set,new object[]{name});
 dish.position=position;parts.Add(dish);return dish;
}
void Clear(){foreach(var t in parts){t.gameObject.SetActive(false);UnityEngine.Object.Destroy(t.gameObject);}parts.Clear();}
void Clay(float value){set.Paint.SetFloat("_Clay",value);set.Enamel.SetFloat("_Clay",value);}
try{
 var roles=new PlayerRole?[]{PlayerRole.Blind,PlayerRole.Deaf,PlayerRole.Mute,null};
 var rigs=new object[4];
 for(int i=0;i<roles.Length;i++){
 var doll=System.Activator.CreateInstance(type,new object[]{set,roles[i]});rigs[i]=doll;
 var t=(Transform)type.GetField("Root").GetValue(doll);parts.Add(t);
 }
 void Pose(float angle,bool carry){
 for(int i=0;i<4;i++)type.GetMethod("Pose").Invoke(rigs[i],new object[]{origin+Vector3.left*(i-1.5f)*1.68f,Quaternion.Euler(0,angle,0),carry&&i==0,false,.6f,0f});}
 // Exercise the idle, walking and carrying poses on the actual articulated parts.
 for(int i=0;i<3;i++){
     var joints=parts[i].GetComponentsInChildren<Transform>(true);
     var start=origin+Vector3.left*(i-1.5f)*1.68f;
     void Move(Vector3 feet,bool held,float time){
         type.GetMethod("Pose").Invoke(rigs[i],new object[]{feet,Quaternion.identity,held,false,.25f,time});
     }
     Move(start,false,0);
     var rest=joints.Select(t=>t.localRotation).ToArray();
     Move(start,false,.73f);
     if(!joints.Where((t,k)=>Quaternion.Angle(rest[k],t.localRotation)>1).Any())
         throw new System.Exception("No idle pose change "+i);
     Move(start+Vector3.forward*.13f,false,.8f);
     if(joints.Where((t,k)=>Quaternion.Angle(rest[k],t.localRotation)>1).Count()<4)
         throw new System.Exception("Insufficient moving joints "+i);
     Move(start,true,1);
     if(i==2 && joints.Single(t=>t.name=="Manager message pad").gameObject.activeSelf)
         throw new System.Exception("Pad visible through held item");
     Move(start,false,0);
 }
 Pose(-12,false);
 Capture("Crew",origin+Vector3.up*1.08f,new Vector3(0,.35f,1),1.36f,1600,640);
 Clay(1);
 for(int i=0;i<4;i++){
 Pose(90*i,false);
 key.transform.rotation=Quaternion.Euler(50,60+i*36,0);
 Capture("Study"+i,origin+Vector3.up*1.08f,new Vector3(0,.09f,1),1.33f,1040,408);}
 Clay(0);
 key.transform.rotation=Quaternion.Euler(43,155,0);
 Pose(-30,true);
 for(int k=1;k<parts.Count;k++)parts[k].gameObject.SetActive(false);
 Dish("Plated Lumpia",origin+Vector3.right*2.52f+Quaternion.Euler(0,-30,0)*new Vector3(0,.99f,.852f));
 Capture("Carry",origin+new Vector3(2.34f,1.04f,.28f),new Vector3(.87f,.41f,1),1.42f,560,600);
 Clear();
 int j=0;
 foreach(string dish in new[]{"Lumpia","Beef Tapa","Tocino"})Dish("Plated "+dish,origin+Vector3.right*(1-j++)*.84f);
 Capture("Plates",origin+Vector3.up*.05f,new Vector3(0,1.36f,1),.385f,1560,475);
 Clear();
 var stages=new[]{
     "GroundMeat","CookedLumpia","Plated Lumpia","AshRolls",
     "BeefStrips","CookedBeefTapa","Plated Beef Tapa","AshStrips",
     "PorkSlices","CookedTocino","Plated Tocino","AshSlices"};
 for(int i=0;i<stages.Length;i++)
     Dish(stages[i],origin+new Vector3((1.5f-i%4)*.82f,0,i/4-1));
 if(parts.Select(t=>t.GetComponentInChildren<MeshFilter>().sharedMesh).Distinct().Count()!=12)
     throw new System.Exception("Stage mesh reused");
 Capture("Stages",origin+Vector3.up*.05f,new Vector3(0,1.36f,1),1.21f,1440,1024);
 return "Reference captures complete";
}finally{Clear();key.transform.rotation=original;Clay(0);UnityEngine.Object.Destroy(studio);}
