using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class ServiceStage
    {
        Transform tools,raw,blade,scale,weight,tick,aim,rim,cupHint,portion;
        readonly Transform[] lids=new Transform[2], fire=new Transform[2], meat=new Transform[2], eggs=new Transform[2];
        readonly int[] turning={-1,-1};
        readonly float[] toss=new float[2];

        Transform Copy(string name,Transform parent,Vector3 at=default)
        {
            var t=Object.Instantiate(tools.Find(name),parent,false);
            t.name=name;
            t.localPosition=at;
            return t;
        }
        void Tools()
        {
            tools=model.transform.Find("Service/Tools");
            var board=new Vector3(WorkSurface.Board,.921f,0);
            raw=Copy("Board 00",room,board);
            blade=Copy("Knife",room);
            scale=Copy("Scale",room,board);
            weight=Copy("Weight",scale,new Vector3(.14f,.032f,.096f));
            tick=Copy("Tick",scale);
            portion=Copy("TapaRaw",scale,new Vector3(0,.032f,-.045f));
            rim=Copy("Rim",plate,Vector3.up*.025f);
            aim=Copy("Aim",plate);
            cupHint=Copy("Aim",room);
            for(int i=0;i<2;i++)
            {
                lids[i]=Copy("Lid",trays[i]);
                fire[i]=Copy("Fire",pans[i],Vector3.down*.028f);
                meat[i]=Copy("TapaRaw",pans[i]);
                eggs[i]=Copy("EggRaw",pans[i],new Vector3(.055f,.011f,0));
            }
        }
        void Paint(Transform t,string name)
        {
            var filter=t.GetComponent<MeshFilter>();
            var mesh=tools.Find(name).GetComponent<MeshFilter>().sharedMesh;
            if(filter.sharedMesh!=mesh) filter.sharedMesh=mesh;
        }
        void BoardView(SeatPlate p,int slot,bool prep)
        {
            bool slicing=prep && p?.Location==Tray.Cutting;
            raw.gameObject.SetActive(slicing);
            blade.gameObject.SetActive(slicing && hud.working && hud.knife>=0);
            if(slicing)
            {
                Paint(raw,"Board "+(int)p.Main+p.Cuts);
                blade.localPosition=new Vector3(WorkSurface.CutX(hud.knife),.956f,0);
            }
            bool measuring=prep && p?.Location==Tray.Measuring;
            scale.gameObject.SetActive(measuring);
            if(measuring)
            {
                float fraction=hud.fill/160f;
                tick.localPosition=new Vector3(.14f-.28f*p.Target/160,.04f,.096f);
                weight.localScale=new Vector3(fraction,1,1);
                Paint(portion,p.Main+"Raw");
                portion.localScale=new Vector3(1+fraction,1+fraction*1.5f,1+fraction*.6f);
            }
            bool egg=prep && p?.Location==Tray.EggCup;
            cupHint.gameObject.SetActive(egg || prep && p?.Location==Tray.Ready);
            cupHint.localPosition=new Vector3(egg?-2.23f:-2.31f,egg?.978f:.941f,WorkSurface.TrayDepth(slot));
        }

        void Burner(int side,SeatPlate p,float dt)
        {
            meat[side].gameObject.SetActive(p!=null);
            eggs[side].gameObject.SetActive(p!=null);
            fire[side].gameObject.SetActive(p!=null && p.Power!=Heat.Off);
            if(p==null) { turning[side]=-1; toss[side]=0; return; }
            fire[side].localScale=new Vector3(1,.43f*(int)p.Power,1);
            Paint(meat[side],p.Main+p.Stage);
            Paint(eggs[side],"Egg"+p.Stage);
            if(!p.Turned) { turning[side]=p.Number; toss[side]=0; }
            else if(turning[side]==p.Number) { turning[side]=-1; toss[side]=1; }
            toss[side]=Mathf.Max(0,toss[side]-dt*3);
            float t=toss[side];
            meat[side].localPosition=new Vector3(-.052f,.011f+.48f*t*(1-t),0);
            meat[side].localRotation=Quaternion.Euler(360*t,p.Turned?180:0,0);
        }
        void PlateView(SeatPlate p,int slot)
        {
            bool placed=p?.Location==Tray.Plating;
            bool ready=p!=null && hud.working && (hud.item==Food.Rice?p.Rice>0:placed);
            rim.gameObject.SetActive(p!=null && hud.working);
            int zone=ready?new WorkSurface(camera,camera.ScreenToViewportPoint(Input.mousePosition),slot).Zone:-1;
            aim.gameObject.SetActive(zone>=0);
            if(zone>=0) aim.localPosition=new Vector3(WorkSurface.ZoneX(zone),.03f,0);
            for(int i=0;i<2;i++)
            {
                var scoop=plate.Find(i==0?"First scoop":"Second scoop");
                bool show=p!=null && p.Rice>i;
                scoop.gameObject.SetActive(show);
                if(!show) continue;
                bool waiting=p.RiceZone<0;
                float x=waiting?.28f/WorkSurface.PlateScale:WorkSurface.ZoneX(p.RiceZone);
                float z=(p.Rice==1?0:(i==0?-.036f:.036f))-(waiting?.064f:0);
                scoop.localScale=Vector3.one*.74f;
                scoop.localPosition=new Vector3(x,.007f,z)-.74f*new Vector3(i==0?-.046f:.046f,0,.052f);
            }
            Main(plate,placed && p.MainZone>=0?p:null);
            var egg=plate.Find("Egg");
            egg.gameObject.SetActive(placed && p.EggZone>=0);
            if(!placed) return;
            void Place(Transform t,int column,string mesh,float offset)
            {
                if(column<0) return;
                Paint(t,mesh);
                t.localScale=Vector3.one*.72f;
                t.localPosition=new Vector3(WorkSurface.ZoneX(column),column==p.RiceZone?.054f:.017f,offset);
            }
            bool same=p.MainZone==p.EggZone;
            Place(plate.Find(p.Main.ToString()),p.MainZone,p.Main+p.Stage,same?-.038f:0);
            Place(egg,p.EggZone,"Egg"+p.Stage,same?.038f:0);
        }
    }
}
