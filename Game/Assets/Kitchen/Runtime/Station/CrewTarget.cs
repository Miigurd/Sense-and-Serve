using UnityEngine;

namespace Kitchen.Cooking
{
    public readonly struct CrewTarget
    {
        public readonly Transfer action;
        public readonly bool focus;
        public readonly string prompt;
        CrewTarget(Transfer op,string text,bool enter=false)
        {
            action=op; prompt=text; focus=enter;
        }

        // Walk mode aims from the centre of the camera. Intersect the closest
        // solid surface first, then apply the same reach rules as the host.
        public static CrewTarget Aim(Ray ray,CrewFrame view,Station seat,int slot)
        {
            int id=(int)seat;
            var order=view.rail[slot];
            var state=view.bodies;
            int counter=-1;
            float distance=3;
            for(int i=0;i<4;i++)
            {
                var p=KitchenFloor.Counters[i];
                var box=new Bounds(new Vector3(p.x,.49f,p.y),new Vector3(1.9f,.98f,.65f));
                if(box.IntersectRay(ray,out float d) && d<distance) { counter=i; distance=d; }
            }
            int receiver=-1;
            var here=KitchenFloor.Position(state,id);
            for(int i=0;i<3;i++)
            {
                if(i==id) continue;
                var pos=KitchenFloor.Position(state,i);
                if((pos-here).sqrMagnitude<=.16f) continue;
                var box=new Bounds(new Vector3(pos.x,.81f,pos.y),new Vector3(.53f,1.62f,.44f));
                if(box.IntersectRay(ray,out float d) && d<distance) { receiver=i; distance=d; }
            }
            if(receiver>=0)
            {
                if(order?.Owner!=id || !KitchenHands.CanPass(state,id,receiver)) return default;
                foreach(var item in view.rail)
                    if(item?.Owner==receiver) return new CrewTarget(Transfer.None,"Hands full");
                return new CrewTarget(Transfer.GivePrep+receiver,"Pass to "+(Station)receiver);
            }
            if(counter<0) return default;
            var op=KitchenHands.Use(order,state,seat);
            int target=-1,side=-1;
            switch(op)
            {
                case Transfer.Board: target=0; break;
                case Transfer.Plate: target=2; break;
                case Transfer.Left: case Transfer.Right: case Transfer.Lift: case Transfer.Restore:
                    target=1;
                    side=op==Transfer.Left?0:op==Transfer.Right?1:order.Side;
                    break;
                case Transfer.ParkA: case Transfer.ParkB: case Transfer.Collect:
                    target=3;
                    side=op==Transfer.ParkA?0:op==Transfer.ParkB?1:order.Bay;
                    break;
            }
            if(target==counter && (side<0 || side==(ray.GetPoint(distance).x<0?0:1)))
                return new CrewTarget(op,KitchenHands.Label(op));
            if(counter==id && KitchenFloor.Near(state,id))
                return new CrewTarget(Transfer.None,"Work at "+seat,true);
            return default;
        }
    }

    public static class SignalWheel
    {
        public static readonly string[] Labels={"Tapa","Tocino","One","Two","Soft","Firm","Repeat?","Clear",
            "Nod","Shake","Left bell","Left urgent","Right bell","Right urgent"};
        public static int Count(Station who) => who==Station.Finish?14:who==Station.Cook?8:7;
        public static Vector2 Center(int i,int count)
        {
            float a=2*Mathf.PI*i/count;
            return new Vector2(540+345*Mathf.Sin(a),320-219*Mathf.Cos(a));
        }
        public static int Pick(Vector2 mouse,int count)
        {
            for(int i=0;i<count;i++)
            {
                var offset=mouse-Center(i,count);
                if(Mathf.Abs(offset.x)<=72 && Mathf.Abs(offset.y)<=20) return i;
            }
            var p=mouse-new Vector2(540,320);
            p=new Vector2(p.x/345,p.y/219);
            if(p.sqrMagnitude<.065f || p.sqrMagnitude>2.25f) return -1;
            return (Mathf.RoundToInt(Mathf.Atan2(p.x,-p.y)*count/(2*Mathf.PI))+count)%count;
        }
    }
}
