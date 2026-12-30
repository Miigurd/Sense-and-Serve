using UnityEngine;
using UnityEditor;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    public static class HandlingCheck
    {
        static void Check(bool ok,string message)
        {
            if(!ok) throw new System.InvalidOperationException(message);
        }

        [MenuItem("Kitchen/Verify physical handoffs")]
        public static void Verify() => Debug.Log(Run());

        public static string Run()
        {
            var s=new ServiceShift(42);
            var f=new KitchenFloor();
            var p=s[0];
            const Station prep=Station.Prep,cook=Station.Cook,finish=Station.Finish;
            bool Do(Station who,Transfer op,int id=1) => KitchenHands.Try(s,f,who,id,op);
            void At(Station seat,float x,float z)
            {
                Check(KitchenFloor.Clear(new Vector2(x,z)),"Fixture wall");
                f.Focus(seat,false);
                f.state[(int)seat*4]=x;
                f.state[(int)seat*4+1]=z;
            }
            void Prepare(int id)
            {
                var a=CrewRules.Find(s,id);
                Check(f.Focus(prep,true) && Do(prep,Transfer.Beef,id) && Do(prep,Transfer.Board,id),"Bin to board");
                for(int j=1;j<=3;j++) Check(a.Slice(prep,j*25),"Slice");
                Check(a.Measure(prep,100) && a.AddEgg(prep),"Prep steps");
                Check(!Do(finish,Transfer.Pack,id) && Do(prep,Transfer.Pack,id),"Seal authority");
            }
            void Cook(PlateSession a)
            {
                Check(a.HeatStep(cook,0,1),"Heat");
                s.Advance(1);
            }
            Check(!Do(finish,Transfer.Pork) && Do(prep,Transfer.Pork),"Bin reach");
            Check(!Do(prep,Transfer.GiveFinish) && Do(prep,Transfer.Stock),"Unused return");
            Prepare(1);
            Check(!Do(prep,Transfer.Beef,2),"Double hold");
            Check(Do(prep,Transfer.Change) && p.Location==Tray.Bin,"Raw remake");
            Prepare(1);
            var stage=new ServiceStage();
            try
            {
                void Shot(string name,Station role)
                {
                    System.IO.Directory.CreateDirectory("Builds/Interface-Views");
                    var v=CrewRules.View(s,role);
                    v.bodies=f.state;
                    stage.Show(role,v,0,0,1);
                    InterfaceCheck.Shot(stage.camera,"Carry-"+name,1280,720);
                }
                Shot("Packed",prep);
                At(prep,-.5f,-.8f);
                At(finish,-.2f,-.8f);
                Check(Do(prep,Transfer.ParkA) && p.Bay==0,"Set down");
                stage.Look(84,-20);
                Shot("Pass",prep);
                Check(Do(finish,Transfer.Collect) && !Do(prep,Transfer.Collect),"Competing grab");
                Check(p.Owner==2 && p.Bay==-1 && !Do(prep,Transfer.Change),"No remote remake");
                Check(Do(finish,Transfer.GivePrep) && !Do(finish,Transfer.GivePrep) && p.Owner==0,"Direct exchange");
                Check(Do(prep,Transfer.ParkA),"Return to pass");
                At(prep,-2.75f,.74f);
                Prepare(2);
                At(prep,-.5f,-.8f);
                Check(!Do(prep,Transfer.ParkA,2) && Do(finish,Transfer.Collect),"Busy counter");
                Check(!Do(prep,Transfer.GiveFinish,2) && s[1].Owner==0,"Receiver busy");
                At(finish,-.7f,.75f);
                At(prep,-.7f,.75f);
                Check(Do(finish,Transfer.Left) && !Do(prep,Transfer.Left,2) && s[1].Owner==0,"Busy input");
                f.Recenter(0);
                Check(Do(cook,Transfer.Lift) && Do(cook,Transfer.Left),"Cook handling");
                Cook(p);
                Check(!Do(finish,Transfer.Lift) && p.Release(cook,0),"Heating locked");
                Check(Do(prep,Transfer.Left,2),"Second input");
                Cook(s[1]);
                Check(!s[1].Release(cook,0) && s[1].Location==Tray.Heating,"Full output");
                Check(Do(finish,Transfer.Lift) && Do(finish,Transfer.Restore) && Do(finish,Transfer.Lift),"Output return");
                Check(s[1].Release(cook,0) && !Do(finish,Transfer.Restore) && p.Owner==2,"Rejected return retained");
                At(finish,2.75f,.74f);
                Shot("Cooked",finish);
                Check(Do(finish,Transfer.Plate) && f.Focus(finish,true),"At Finish");
                Shot("SetDown",finish);
                Check(p.Place(finish,Food.Main,1),"Place main");
                Shot("Placing",finish);
                Check(Do(finish,Transfer.Unplate) && p.MainZone<0,"Return from plate");
                f.Stop();
                Check(p.Owner==2,"Pause custody");
                s.Advance(118);
                Check(p.Owner==-1 && s.Spare==p && !Do(finish,Transfer.Plate),"Expired in hand");
                s.Advance(10);
                Check(s.Reuse(finish,s[0]) && !s.Reuse(finish,s[0]),"Single recovery");
                s.Advance(170);
                Check(s.Closed && s.Spare==null && KitchenHands.Held(s,finish)==null,"Close clears custody");
                s=new ServiceShift(43);
                Check(s[0].Owner==-1 && s[0].Bay==-1 && s.Spare==null,"Clean shift");
            }
            finally { Object.DestroyImmediate(stage.model.gameObject); }
            return "PASS bins, reach, ownership, raw remake, pass, race, blocked input/output, cook, plate, expiry, reset";
        }
    }
}
