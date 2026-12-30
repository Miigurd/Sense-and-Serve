using UnityEditor;
using UnityEngine;
using Kitchen.Cooking;
using Kitchen.Network;

namespace Kitchen.Editor
{
    public static class ServiceNetworkCheck
    {
        [MenuItem("Kitchen/Verify online service")]
        public static void Verify() => Debug.Log(Run());

        static void Require(bool ok,string name)
        {
            if(!ok) throw new System.InvalidOperationException(name);
        }

        public static string Run()
        {
            FusionCheck.Inspect();
            var stream=new OnlineRoom.OrderedInput();
            stream.Push(2,"confirm");
            stream.Push(2,"send");
            Require(!stream.Pop(out _),"Skipped command gap");
            stream.Push(1,"place");
            Require(stream.Pop(out string a) && a=="place" && stream.Pop(out string b) && b=="confirm","Reorder");
            stream.Push(2,"send");
            stream.Push(3,"send");
            stream.Push(1000,"jump");
            Require(stream.Pop(out string c) && c=="send" && !stream.Pop(out _),"Replay");

            var s=new ServiceShift(42);
            var floor=new KitchenFloor();
            var view=CrewRules.View(s,Station.Prep);
            view.bodies=floor.state;
            var prediction=new WalkPrediction();
            prediction.Drive(1,5,0);
            var next=prediction.Project(view,Station.Prep,.1);
            Require(next[0]>view.bodies[0] && view.bodies[0]==-2.75f && next[8]==view.bodies[8],"Local authority");
            floor.LookMove(Station.Prep,5);
            floor.Advance(.1);
            Require(Mathf.Approximately(next[0],view.bodies[0]),"Drift");
            view.ack=1;
            Require(prediction.Project(view,Station.Prep,.2)==view.bodies,"Reconciliation");
            prediction.Drive(2,1,.2);
            Require(prediction.Project(view,Station.Prep,.5)[1]>=.625f,"Predicted wall");
            for(int i=0;i<128;i++)
            {
                var trial=new ServiceShift(i);
                foreach(var role in new[]{Station.Prep,Station.Finish})
                {
                    var frame=CrewRules.View(trial,role);
                    string json=JsonUtility.ToJson(frame);
                    Require(!json.Contains("dish") && !json.Contains("Requested") &&
                        !json.Contains("order") && !json.Contains("seed") && trial[0].Call(role)==null,"Call disclosure");
                    Require((role==Station.Prep)==string.IsNullOrEmpty(frame.rail[0].Placement),"Layout privacy");
                }
            }
            return "PASS ordered inputs, replay rejection, movement prediction and correction, collision, 256 filtered views";
        }
    }
}
