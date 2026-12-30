using UnityEngine;
using UnityEditor;
using Kitchen.Cooking;
using static Kitchen.Cooking.Station;

namespace Kitchen.Editor
{
    public static class SurfaceCheck
    {
        static void Check(bool ok,string step)
        {
            if(!ok) throw new System.InvalidOperationException("Work surface: "+step);
        }

        [MenuItem("Kitchen/Verify cooking surfaces")]
        public static void Verify() => Debug.Log(Run());

        public static string Run()
        {
            System.IO.Directory.CreateDirectory("Builds/Interface-Views");
            var stage=new ServiceStage();
            var lens=stage.camera;
            lens.aspect=16f/9;
            var seen=new System.Collections.Generic.HashSet<int>();
            try
            {
                for(int seed=0;seed<512 && seen.Count<16;seed++)
                {
                    var s=new ServiceShift(seed);
                    var p=s[0];
                    int dish=p.Call(Cook)[4]-'0';
                    bool left=p.Layout(Finish).StartsWith("Rice");
                    if(!seen.Add(dish+(left?8:0))) continue;
                    lens.aspect=left?16f/9:4f/3;
                    var f=new KitchenFloor();
                    void Show(Station seat,string name=null)
                    {
                        var v=CrewRules.View(s,seat);
                        v.bodies=f.state;
                        stage.Show(seat,v,0,0,.5f);
                        if(name!=null) InterfaceCheck.Shot(lens,"Surface-"+name,left?1280:960,720);
                    }
                    WorkSurface Hit(float x,float y,float z=0)
                    {
                        var v=lens.WorldToViewportPoint(new Vector3(x,y,z));
                        Check(v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1,"in frame "+x);
                        return new WorkSurface(lens,v,0);
                    }
                    bool Do(Station seat,Transfer op) => KitchenHands.Try(s,f,seat,1,op);
                    bool Act(Station seat,string verb,int n=0) => CrewRules.Apply(s,seat,1,verb,n);
                    f.Focus(Prep,true);
                    Show(Prep);
                    Check(Do(Prep,Hit(dish<4?-3.465f:-3.105f,1.032f).Bin),"storage");
                    Check(Hit(-2.76f,.92f).OnBoard && Do(Prep,Transfer.Board),"board");
                    Check(Hit(-2.49f,.95f).Cut<0,"outside");
                    for(int j=1;j<=3;j++)
                    {
                        float cut=Hit(WorkSurface.CutX(j*.25f),.95f).Cut;
                        stage.hud.knife=cut;
                        if(j==2 && dish==0 && left) Show(Prep,"Cut");
                        Check(Act(Prep,"cut",Mathf.RoundToInt(100*cut)),"slice");
                    }
                    stage.hud.fill=WorkSurface.Portion(p.Target/48f);
                    if(dish==4 && left) Show(Prep,"Scale");
                    Check(Hit(-2.76f,.949f).OnBoard && Act(Prep,"fill",stage.hud.fill),"portion");
                    if(dish==4 && left) Show(Prep,"Egg");
                    var other=new WorkSurface(lens,lens.WorldToViewportPoint(new Vector3(-2.23f,.965f,.154f)),1);
                    Check(other.Cup && !Hit(-2.23f,.965f,.154f).Cup,"ticket separation");
                    Check(Hit(-2.23f,.965f,-.154f).Cup && Act(Prep,"egg"),"egg");
                    Check(Hit(-2.31f,.927f,-.154f).TrayTop && Do(Prep,Transfer.Pack),"seal");
                    f.Focus(Prep,false);
                    int side=dish%2;
                    f.state[0]=side==0?-.7f:.7f;
                    Check(Do(Prep,side==0?Transfer.Left:Transfer.Right),"load");
                    f.Recenter(side);
                    Check(p.HeatStep(Cook,side,1) && p.HeatStep(Cook,side,1),"medium");
                    int flip=dish<4?6:8;
                    s.Advance(flip);
                    Check(p.Flip(Cook,side),"flip");
                    s.Advance(flip+3*(dish%2));
                    Check(p.Release(Cook,side) && s.Output(side)==p,"release");
                    f.state[8]=f.state[0];
                    f.state[9]=.85f;
                    Check(Do(Finish,Transfer.Lift),"take");
                    f.state[8]=2.75f;
                    Check(Do(Finish,Transfer.Plate) && f.Focus(Finish,true),"set down");
                    Show(Finish);
                    Check(Hit(3.38f,1.14f).Cooker && Hit(2.97f,.897f).Paddle,"rice");
                    for(int j=0;j<=dish/2%2;j++) Check(Act(Finish,"scoop",1),"scoop");
                    void Place(int item,int z)
                    {
                        int zone=Hit(WorkSurface.Plate+WorkSurface.ZoneX(z)*WorkSurface.PlateScale,.88f+.026f*WorkSurface.PlateScale).Zone;
                        Check(zone==z && Act(Finish,"place",3*item+zone),"place");
                    }
                    Check(Hit(2.45f,.91f).Zone<0,"miss plate");
                    Place(0,1);
                    Check(p.RiceZone==1,"wrong placement allowed");
                    Place(0,left?0:2);
                    Place(Hit(1.99f,.925f,-.154f).Ingredient,1);
                    Place(Hit(2.13f,.925f,-.154f).Ingredient,left?2:0);
                    if(dish==7 && left || dish==0 && !left) Show(Finish,"Plate-"+p.Main);
                    Check(Hit(2.31f,.94f).Bell && Act(Finish,"confirm") && Act(Finish,"send"),"bell");
                    Check(p.Score==100 && s.Earnings==140 && s.Paid==1 && !Act(Finish,"send"),"payout "+dish);
                }
                Check(seen.Count==16,"coverage");
                lens.aspect=16f/9;
                var both=new ServiceShift(6);
                var floor=new KitchenFloor();
                for(int i=0;i<2;i++)
                {
                    var p=both[i];
                    p.Choose(Prep,(MainDish)i);
                    for(int j=1;j<=3;j++) p.Slice(Prep,j*25);
                    p.Measure(Prep,p.Target);
                    p.AddEgg(Prep);
                    Check(p.Seal(Prep,i) && p.HeatStep(Cook,i,1),"two pans");
                }
                both[1].HeatStep(Cook,1,1);
                floor.Recenter(0);
                floor.Focus(Cook,false);
                floor.state[4]=-2;
                floor.state[0]=0;
                floor.state[1]=.8f;
                floor.state[8]=1.9f;
                stage.Show(Cook,WithBodies(CrewRules.View(both,Cook),floor),0,0,1);
                Check(lens.cullingMask==0,"blind");
                stage.Show(Prep,WithBodies(CrewRules.View(both,Prep),floor),0,0,1);
                stage.yaw=0;
                stage.pitch=28;
                both.Advance(8);
                var hot=CrewRules.View(both,Finish).rail;
                Check(Mathf.Approximately(hot[0].Browning,4f/18) && Mathf.Approximately(hot[1].Browning,8f/22),"away");
                both[1].Flip(Cook,1);
                foreach(int seconds in new[]{0,9,16})
                {
                    both.Advance(seconds);
                    stage.Show(Prep,WithBodies(CrewRules.View(both,Prep),floor),0,0,1);
                    InterfaceCheck.Shot(lens,"Surface-Stove-"+seconds,1280,720);
                }
                return "PASS 16 order/layout combinations, world picks, exact scores and payouts, independent unattended pans and blind camera";
            }
            finally { Object.DestroyImmediate(stage.model.gameObject); }
        }
        static CrewFrame WithBodies(CrewFrame frame,KitchenFloor floor)
        {
            frame.bodies=floor.state;
            return frame;
        }
    }
}
