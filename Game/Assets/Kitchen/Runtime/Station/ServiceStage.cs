using UnityEngine;

namespace Kitchen.Cooking
{
    // The live room reuses the station's imported meshes. It never reads mock tickets.
    public sealed partial class ServiceStage
    {
        public readonly StationPreview model;
        public readonly TicketInk hud;
        public readonly Camera camera;
        readonly Transform[] people;
        readonly Transform[] pans=new Transform[2], trays=new Transform[2];
        readonly float[] gait=new float[3];
        readonly Transform room,plate;
        bool assembled,first=true;
        int lastRound=-1;
        public float yaw,pitch;
        int lastSeat=-1;
        public void Look(float dx,float dy)
        {
            yaw=Mathf.Repeat(yaw+dx,360);
            pitch=Mathf.Clamp(pitch-dy,-72,80);
        }
        static Vector3 Point(Vector2 p) => new Vector3(p.x,0,p.y);

        public ServiceStage()
        {
            var instance=Object.Instantiate(Resources.Load<GameObject>("Morning"));
            model=instance.GetComponent<StationPreview>();
            model.enabled=false;
            camera=model.lens;
            hud=camera.gameObject.AddComponent<TicketInk>();
            hud.live=this;
            people=new[]{model.prep,model.cook,model.finish};
            room=model.room;
            plate=room.Find("Plate");
        }

        void Move(string name,float x,float z)
        {
            var t=room.Find(name);
            t.localPosition=new Vector3(x,t.localPosition.y,z);
        }
        void Assemble()
        {
            assembled=true;
            model.transform.Find("Service").gameObject.SetActive(true);
            room.Find("Green tile").gameObject.SetActive(false);
            room.Find("Walls").gameObject.SetActive(false);
            Move("Window",-1.33f,1.80f);
            Move("Hatch",1.20f,1.80f);
            Move("Sawsawan",1.20f,1.80f);
            Move("Stack",1.20f,1.80f);
            room.Find("Study flames").gameObject.SetActive(false);
            Move("Griddle",0,1.58f);
            Move("Left",-.26f,1.58f);
            Move("Right",.26f,1.58f);
            Move("Board",-1.545f,0);
            Move("Tray",-2.30f,0);
            Move("Plate",WorkSurface.Plate,0);
            plate.localScale=Vector3.one*WorkSurface.PlateScale;
            Move("Paddle",1.925f,0);
            Move("Rice cooker",2.12f,0);
            Move("Bell",2.31f,0);
            pans[0]=room.Find("Left"); pans[1]=room.Find("Right");
            Object.Instantiate(pans[0].Find("Tapa"),pans[1],false).name="Tapa";
            Object.Instantiate(pans[1].Find("Tocino"),pans[0],false).name="Tocino";
            for(int i=0;i<2;i++)
            {
                trays[i]=Object.Instantiate(room.Find("Tray"),room,false);
                var tray=trays[i];
                var cup=Object.Instantiate(model.transform.Find("Service/Egg cup"),tray,false);
                cup.name="Cup";
                cup.localPosition=new Vector3(.08f,.018f,0);
                foreach(string arm in new[]{"A","B"})
                {
                    var grip=Object.Instantiate(people[0].Find(arm+"/Hand"),tray,false);
                    grip.name=arm;
                    int k=arm=="A"?-1:1;
                    grip.localPosition=new Vector3(k*.19f,.015f,-.066f);
                    var wrist=Object.Instantiate(people[0].Find(arm+"/Forearm"),grip,false);
                    wrist.localRotation=Quaternion.Euler(64,0,-k*20);
                    wrist.localPosition=new Vector3(0,0,-.025f)-wrist.localRotation*Vector3.up*.25f;
                }
                {
                    foreach(string meat in new[]{"Tapa","Tocino"})
                    {
                        var cut=Object.Instantiate(pans[0].Find(meat),tray,false);
                        cut.name="Cooked "+meat;
                        cut.localPosition=new Vector3(-.06f,.018f,0);
                    }
                    var egg=Object.Instantiate(plate.Find("Egg"),tray,false);
                    egg.name="Egg";
                    egg.localPosition=new Vector3(.128f,.006f,.038f);
                }
            }
            room.Find("Tray").gameObject.SetActive(false);
            Tools();
            var lighting=new MaterialPropertyBlock();
            lighting.SetFloat("_Service",1);
            foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>(true))
                mesh.SetPropertyBlock(lighting);
            foreach(var actor in people)
            {
                actor.gameObject.SetActive(true);
                actor.Find("Head").localRotation=Quaternion.identity;
                foreach(var name in new[]{"A","B"})
                {
                    var arm=actor.Find(name);
                    arm.Find("Sleeve").localRotation=arm.Find("Forearm").localRotation=Quaternion.Euler(180,0,0);
                    arm.Find("Forearm").localPosition=Vector3.down*.305f;
                    arm.Find("Hand").localPosition=Vector3.down*.568f;
                }
            }
        }

        static void Main(Transform t,SeatPlate p)
        {
            t.Find("Tapa").gameObject.SetActive(p!=null && p.Main==MainDish.Tapa);
            t.Find("Tocino").gameObject.SetActive(p!=null && p.Main==MainDish.Tocino);
        }

        void FoodState(CrewFrame frame,int slot,Station role,float dt)
        {
            Main(pans[0],null); Main(pans[1],null);
            for(int i=0;i<2;i++)
            {
                var p=frame.rail[i];
                var t=trays[i];
                bool show=p!=null && p.Location!=Tray.Bin && p.Location!=Tray.Heating;
                t.gameObject.SetActive(show);
                lids[i].gameObject.SetActive(p?.Location==Tray.Packed || p?.Location==Tray.Input);
                if(!show) continue;
                bool loose=p.Location==Tray.Ingredient;
                bool plating=p.Location==Tray.Plating;
                bool hot=plating || p.Location==Tray.Transit || p.Location==Tray.Output;
                t.GetComponent<MeshRenderer>().enabled=!loose;
                Main(t,hot || p.Location==Tray.Cutting || p.Location==Tray.Measuring?null:p);
                if(hot)
                {
                    var cooked=t.Find("Cooked "+p.Main);
                    Paint(cooked,p.Main+p.Stage);
                    cooked.localScale=Vector3.one*1.42f;
                    Paint(t.Find("Egg"),"Egg"+p.Stage);
                    t.Find("Egg").localPosition=new Vector3(.08f,.018f,0);
                }
                t.Find("Cooked Tapa").gameObject.SetActive(hot && (!plating || p.MainZone<0) && p.Main==MainDish.Tapa);
                t.Find("Cooked Tocino").gameObject.SetActive(hot && (!plating || p.MainZone<0) && p.Main==MainDish.Tocino);
                t.Find("Egg").gameObject.SetActive(hot && (!plating || p.EggZone<0));
                t.Find("Cup").gameObject.SetActive(!hot && p.Location>=Tray.EggCup && p.Location<Tray.Packed);
                t.Find("A").gameObject.SetActive(!loose && p.Owner==(int)role);
                var hand=t.Find("B");
                hand.gameObject.SetActive(p.Owner==(int)role);
                hand.localPosition=loose?new Vector3(.015f,-.049f,-.01f):new Vector3(.19f,.015f,-.066f);
                var cut=t.Find(p.Main.ToString());
                cut.localPosition=new Vector3(loose?0:-.06f,loose?0:.018f,0);
                t.localRotation=Quaternion.identity;
                if(p.Owner>=0)
                {
                    var actor=people[p.Owner];
                    if(p.Owner==(int)role)
                    {
                        t.position=camera.transform.TransformPoint(new Vector3(0,-.115f,.54f));
                        t.rotation=camera.transform.rotation*Quaternion.Euler(-17,0,0);
                    }
                    else
                    {
                        t.localPosition=actor.TransformPoint(new Vector3(0,p.Owner==0?.90f:1,-.52f));
                        t.localRotation=actor.localRotation;
                        actor.Find("A").localRotation=actor.Find("B").localRotation=Quaternion.Euler(68,0,0);
                    }
                }
                else if(plating) t.localPosition=new Vector3(2.05f,.883f,i==0?-.154f:.154f);
                else if(p.Bay>=0) t.localPosition=Point(KitchenHands.Pass(p.Bay))+Vector3.up*.895f;
                else if(p.Location==Tray.Input || p.Location==Tray.Output)
                    t.localPosition=Point(KitchenHands.Slot(p.Side,hot))+Vector3.up*.893f;
                else t.localPosition=new Vector3(-2.31f,.883f,i==0?-.154f:.154f);
            }
            for(int i=0;i<2;i++)
            {
                SeatPlate heating=null;
                foreach(var entry in frame.rail)
                    if(entry?.Location==Tray.Heating && entry.Side==i) heating=entry;
                Burner(i,heating,dt);
            }
            BoardView(frame.rail[slot],slot,role==Station.Prep);
            PlateView(role==Station.Finish?frame.rail[slot]:null,slot);
        }

        void Body(int id,float[] state,float dt)
        {
            var t=people[id];
            var target=Point(KitchenFloor.Position(state,id));
            var delta=target-t.localPosition;
            bool moving=!first && delta.sqrMagnitude>.0004f;
            float blend=first || delta.sqrMagnitude>1 ? 1 : 1-Mathf.Exp(-dt*23);
            moving &= delta.sqrMagnitude<1;
            // One full stride per 1.22 metres, independent of snapshot cadence.
            if(moving) gait[id]=Mathf.Repeat(gait[id]+delta.magnitude*blend*5.15f,Mathf.PI*2);
            float swing=moving?Mathf.Sin(gait[id])*19:0;
            t.Find("Left leg").localRotation=Quaternion.Euler(swing,0,0);
            t.Find("Right leg").localRotation=Quaternion.Euler(-swing,0,0);
            t.Find("A").localRotation=Quaternion.Euler(-swing,0,0);
            t.Find("B").localRotation=Quaternion.Euler(swing,0,0);
            if(id==1)
                t.Find("Towel").localRotation=Quaternion.Euler(moving?4+Mathf.Cos(gait[id])*4:0,0,-swing*.42f);
            t.localPosition+=delta*blend;
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(0,state[4*id+2],0),blend);
        }

        public void Show(Station role,CrewFrame frame,int slot,int pan,float dt,float[] predicted=null)
        {
            if(!assembled) Assemble();
            first=lastRound!=frame.round || lastSeat!=(int)role;
            lastRound=frame.round;
            int id=(int)role;
            lastSeat=id;
            if(first) { yaw=KitchenFloor.Facing(id); pitch=12; }
            for(int i=0;i<3;i++) Body(i,i==id && predicted!=null?predicted:frame.bodies,dt);
            first=false;
            hud.screen=frame;
            hud.role=role;
            hud.index=slot;
            hud.pan=pan;
            hud.working=frame.bodies[4*id+3]>0;
            camera.cullingMask=role==Station.Cook?0:~0;
            camera.backgroundColor=role==Station.Cook?Color.black:new Color32(22,73,71,255);
            if(role==Station.Cook) return;
            bool close=hud.working;
            var feet=close?Point(KitchenFloor.Home(id)):people[id].localPosition;
            camera.transform.localPosition=feet+Vector3.up*(role==Station.Prep?1.37f:1.47f);
            // Preserve horizontal reach on narrower displays.
            float width=role==Station.Prep?1.80f:1.68f;
            camera.fieldOfView=close?2*Mathf.Rad2Deg*Mathf.Atan(.6745f*Mathf.Max(1,width/camera.aspect)):74;
            camera.transform.localRotation=Quaternion.Euler(close?(role==Station.Prep?34:38):pitch,close?180:yaw,0);
            FoodState(frame,slot,role,dt);
            PoseFinish(frame);
            float strike=frame.bell==0?1:Mathf.Clamp01((float)(frame.seconds-frame.bellStart)*4);
            room.Find("Bell/Button").localPosition=Vector3.up*(.054f-.011f*Mathf.Sin(strike*Mathf.PI));
            // Keep the local head and any overlapping teammate out of the near plane.
            for(int i=0;i<people.Length;i++)
                people[i].gameObject.SetActive(i!=id && (people[i].localPosition-feet).sqrMagnitude>.16f);
        }
    }
}
