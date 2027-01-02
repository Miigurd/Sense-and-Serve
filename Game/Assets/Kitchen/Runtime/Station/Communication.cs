using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class ServiceStage
    {
        public static int PointTarget(float[] state,float angle)
        {
            var origin=KitchenFloor.Position(state,2);
            var forward=new Vector2(Mathf.Sin(angle*Mathf.Deg2Rad),Mathf.Cos(angle*Mathf.Deg2Rad));
            int best=-1;
            float score=.86f;
            for(int i=0;i<4;i++)
            {
                float dot=Vector2.Dot(forward,(KitchenFloor.Counters[i]-origin).normalized);
                if(dot>score) { score=dot; best=i; }
            }
            return best;
        }

        void PoseFinish(CrewFrame view)
        {
            var actor=people[2];
            int sign=view.gesture;
            float t=Mathf.Clamp01((float)(view.seconds-view.gestureStart)/2.4f);
            float blend=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*7);
            float swing=blend*Mathf.Sin(t*6*Mathf.PI);
            actor.Find("Head").localRotation=Quaternion.Euler(sign==1?swing*18:0,sign==2?swing*30:0,0);
            var arm=actor.Find("B");
            var hand=arm.Find("Hand");
            foreach(var finger in new[]{"Index","Middle","Pair"})
            {
                bool curl=sign>=3 && (finger=="Pair" || finger=="Middle" && sign!=4);
                hand.Find(finger).localRotation=Quaternion.Euler(0,0,curl?-106*blend:0);
            }
            if(sign<3 || sign>8) return;
            var direction=sign<5?actor.TransformDirection(new Vector3(.24f,.77f,-.6f)):
                Point(KitchenFloor.Counters[sign-5])+Vector3.up*.95f-arm.position;
            var desired=Quaternion.FromToRotation(arm.TransformDirection(Vector3.down),direction)*arm.rotation;
            arm.rotation=Quaternion.Slerp(arm.rotation,desired,blend);
        }
    }

    public sealed partial class TicketInk
    {
        public string voiceStatus;
        public bool padOpen;
        static readonly string[] Signs={"","Yes","No","One","Two","Prep counter","Stove","Finish counter","Shared pass"};

        void Signals()
        {
            if(role==Station.Cook)
            {
                if(!string.IsNullOrEmpty(voiceStatus)) Text(64,592,voiceStatus,Mint);
                return;
            }
            if(!string.IsNullOrEmpty(voiceStatus))
            {
                Box(44,124,328,32,Ink);
                Text(60,140,voiceStatus,Mint);
            }
            int g=screen.gesture;
            if(g>0 && g<Signs.Length)
            {
                Box(44,254,352,44,Ink);
                Box(44,254,6,44,Sun);
                Text(60,276,"#"+screen.gestureTicket+(g>=5?"   Point   /   ":"   Sign   /   ")+Signs[g],Sun,label);
            }
            if(screen.bell>0)
            {
                bool urgent=screen.bell%2==0;
                Box(44,304,352,40,Ink);
                Text(60,324,(screen.bell<=2?"Left":"Right")+" bell   /   "+(urgent?"Urgent":"Heads up"),urgent?Coral:Mint,label);
            }
            if(role==Station.Finish && !working && g==0 && screen.rail[0]?.Owner!=2 && screen.rail[1]?.Owner!=2)
            {
                int target=ServiceStage.PointTarget(screen.bodies,live.yaw);
                if(target>=0)
                {
                    Box(44,254,352,40,Ink);
                    Text(60,274,"Right click   /   Point to "+Signs[target+5],Mint);
                }
            }
        }

        void SketchBoard()
        {
            Box(116,66,848,518,Ink);
            Box(116,66,848,6,Coral);
            Text(140,104,role==Station.Finish?"Kitchen pad    /    Drag to draw    /    Backspace to erase":
                "Kitchen pad    /    From Finish",Cream,label);
            Box(140,135,800,400,Paper);
            for(int i=1;i<10;i++) Box(140,135+i*40,800,1,0xd8d4bc);
            int last=-1;
            if(screen.sketch!=null) foreach(int mark in screen.sketch)
            {
                if(mark<0 || mark>=20000) { last=-1; continue; }
                var b=new Vector2(142+4*(mark%200),137+4*(mark/200));
                Box(b.x-2,b.y-2,4,4,Blue);
                if(last>=0)
                {
                    var a=new Vector2(142+4*(last%200),137+4*(last/200));
                    var n=Vector2.Perpendicular(b-a).normalized*2;
                    Tint(Blue);
                    GL.TexCoord2(-1,0);
                    void Corner(Vector2 p)=>GL.Vertex3(ox+p.x*scale,oy+p.y*scale,0);
                    Corner(a+n); Corner(b+n); Corner(b-n); Corner(a-n);
                }
                last=mark;
            }
            Text(140,558,screen.sketch?.Length>=320?"Pad full   /   Finish can erase with Backspace":(controls?.toggleSketch==true?"Tap ":"Release ")+Shortcut(KeyCode.Tab)+" to return   /   Service continues",Mint);
        }
    }
}
