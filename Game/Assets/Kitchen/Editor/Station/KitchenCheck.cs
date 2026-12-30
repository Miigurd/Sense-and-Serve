using UnityEngine;
using UnityEditor;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    public static class KitchenCheck
    {
        static void Require(bool test,string name)
        {
            if(!test) throw new System.InvalidOperationException(name);
        }
        public static string Routes()
        {
            var f=new KitchenFloor();
            void Walk(Station seat,int code,int steps)
            {
                for(int j=0;j<steps;j++)
                {
                    f.Drive(seat,code);
                    f.Advance(.05);
                    Require(KitchenFloor.Clear(KitchenFloor.Position(f.state,(int)seat)),"Through wall");
                }
            }
            Walk(Station.Prep,1,10);
            Require(f.state[1]>.62f,"Counter collision");
            Walk(Station.Prep,5,22);
            Require(!f.Focus(Station.Prep,true),"Remote focus");
            Walk(Station.Prep,1,14);
            Require(Mathf.Abs(f.state[0])<.15f && f.state[1]<-.8f,"Shared counter");
            Walk(Station.Prep,7,14);
            Walk(Station.Prep,5,23);
            Require(KitchenFloor.Near(f.state,2),"Serving window");
            Walk(Station.Prep,5,30);
            Require(f.state[0]>4 && f.state[0]<=4.05f,"Outer boundary");
            Walk(Station.Cook,3,15);
            Walk(Station.Cook,1,16);
            Require(!f.Focus(Station.Cook,true),"Distant stove");
            for(int i=0;i<2;i++)
            {
                f.Recenter(i);
                Require(f.Working(Station.Cook) && Mathf.Abs(f.state[4]-(i==0?-.26f:.26f))<.001f,"Stove return");
            }
            f.Reset();
            for(int i=0;i<3;i++)
                Require(KitchenFloor.Position(f.state,i)==KitchenFloor.Home(i) && !f.Working((Station)i),"Spawn");
            f.Drive(Station.Finish,0);
            f.Advance(2);
            var after=KitchenFloor.Position(f.state,2);
            f.Advance(1);
            Require(after==KitchenFloor.Position(f.state,2) && Vector2.Distance(after,KitchenFloor.Home(2))<.80f,"Lease");
            f.Reset();
            f.LookMove(Station.Prep,90*9+7);
            f.Advance(.2);
            Require(f.state[0]>-2.3f && Mathf.Abs(f.state[1]-.74f)<.001f,"Forward follows gaze");
            f.LookMove(Station.Prep,90*9+3);
            f.Advance(.2);
            Require(f.state[1]>1.2f && f.state[2]==-90,"Strafe preserves gaze");
            f.Reset();
            f.LookMove(Station.Prep,3240);
            f.Advance(.2);
            Require(KitchenFloor.Position(f.state,0)==KitchenFloor.Home(0),"Invalid heading");
            return "PASS routes, collision, shared approach, both pans, bounds, input timeout and reset";
        }

        [MenuItem("Kitchen/Render live kitchen")]
        public static void Render() => Debug.Log(Capture());
        public static string Capture()
        {
            var report=Routes();
            System.IO.Directory.CreateDirectory("Builds/Interface-Views");
            var stage=new ServiceStage();
            try
            {
                void Shot(string name) => InterfaceCheck.Shot(stage.camera,"Live-"+name,1280,720);
                Shot("Lobby");
                var floor=new KitchenFloor();
                var shift=new ServiceShift(42);
                void Show(Station who)
                {
                    var data=CrewRules.View(shift,who);
                    data.bodies=floor.state;
                    data.messages=new[]{"",""};
                    stage.Show(who,data,0,0,1);
                }
                Show(Station.Prep);
                Require(!stage.model.prep.gameObject.activeSelf && stage.model.finish.gameObject.activeSelf &&
                    Mathf.Abs(stage.camera.transform.position.y-1.37f)<.001f,"Prep eye");
                Shot("Walk");
                stage.Look(85,200);
                Show(Station.Prep);
                Require(stage.pitch==-72 && stage.yaw==KitchenFloor.Facing(0)+85,"Mouse look");
                stage.Look(-85,-84);
                floor.Focus(Station.Prep,true);
                Show(Station.Prep);
                Shot("Prep");
                shift[0].Choose(Station.Prep,MainDish.Tapa);
                Show(Station.Prep);
                Shot("Cut");
                floor.Focus(Station.Finish,true);
                Show(Station.Finish);
                Require(!stage.model.finish.gameObject.activeSelf && stage.model.prep.gameObject.activeSelf &&
                    Mathf.Abs(stage.camera.transform.position.y-1.47f)<.001f,"Finish eye");
                Shot("Finish");
                floor.Recenter(1);
                Show(Station.Cook);
                Require(stage.camera.cullingMask==0,"Cook world leak");
                Shot("Cook");
                stage.hud.hideCook=true;
                InterfaceCheck.Shot(stage.camera,"Live-Dark",1080,640,true);
                return report+" and 7 live camera frames";
            }
            finally { Object.DestroyImmediate(stage.model.gameObject); }
        }
    }
}
