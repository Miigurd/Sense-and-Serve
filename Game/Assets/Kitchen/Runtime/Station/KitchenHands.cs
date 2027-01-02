using UnityEngine;

namespace Kitchen.Cooking
{
    public enum Transfer { None, Beef, Pork, Board, Stock, Pack, Left, Right, Lift, ParkA, ParkB,
        Collect, Plate, Unplate, Restore, GivePrep, GiveCook, GiveFinish, Change, Discard }

    // Resolve the same prompt locally and on the host. Never accept a client position.
    public static class KitchenHands
    {
        public static Vector2 Slot(int side,bool output=false) =>
            new Vector2(side==0?-.70f:.70f,output?1.748f:1.412f);
        public static Vector2 Pass(int bay) => new Vector2(bay==0?-.48f:.48f,-1.56f);
        public static bool Reach(Vector2 a,Vector2 b) => (a-b).sqrMagnitude<=1.16f*1.16f;
        public static bool CanPass(float[] state,int from,int to)
        {
            if(from==to || (uint)from>2 || (uint)to>2) return false;
            var a=KitchenFloor.Position(state,from);
            var b=KitchenFloor.Position(state,to);
            if(!Reach(a,b)) return false;
            var direction=new Vector3(b.x-a.x,0,b.y-a.y);
            if(direction.sqrMagnitude<.000001f) return true;
            var ray=new Ray(new Vector3(a.x,0,a.y),direction);
            foreach(var p in KitchenFloor.Counters)
            {
                var counter=new Bounds(new Vector3(p.x,0,p.y),new Vector3(1.9f,1,.65f));
                if(counter.IntersectRay(ray,out float d) && d<direction.magnitude) return false;
            }
            return true;
        }
        public static int Closest(float[] bodies,int id)
        {
            var p=KitchenFloor.Position(bodies,id);
            int best=-1;
            float d=1.16f*1.16f;
            for(int j=0;j<3;j++)
            {
                if(j==id) continue;
                float r=(KitchenFloor.Position(bodies,j)-p).sqrMagnitude;
                if(r<=d && CanPass(bodies,id,j)) { best=j; d=r; }
            }
            return best;
        }
        public static Transfer Use(SeatPlate p,float[] bodies,Station seat)
        {
            if(p==null) return Transfer.None;
            int id=(int)seat;
            var pos=KitchenFloor.Position(bodies,id);
            if(p.Owner==id)
            {
                if(p.Location==Tray.Ingredient && Reach(pos,KitchenFloor.Counters[0])) return Transfer.Board;
                if(p.Location==Tray.Transit && Reach(pos,KitchenFloor.Counters[2])) return Transfer.Plate;
                int side=pos.x<0?0:1;
                if(p.Location==Tray.Packed && Reach(pos,Slot(side))) return side==0?Transfer.Left:Transfer.Right;
                if(p.Location==Tray.Transit && Reach(pos,Slot(p.Side,true))) return Transfer.Restore;
                if(Reach(pos,Pass(side))) return side==0?Transfer.ParkA:Transfer.ParkB;
            }
            if(p.Bay>=0 && Reach(pos,Pass(p.Bay))) return Transfer.Collect;
            if((p.Location==Tray.Input || p.Location==Tray.Output) && Reach(pos,Slot(p.Side,p.Location==Tray.Output)))
                return Transfer.Lift;
            if(bodies[id*4+3]>0)
            {
                if(seat==Station.Prep && p.Location==Tray.Ready) return Transfer.Pack;
                if(seat==Station.Finish && p.Location==Tray.Plating) return Transfer.Unplate;
            }
            return Transfer.None;
        }

        public static string Label(Transfer action)
        {
            switch(action)
            {
                case Transfer.Board: return "Set on board";
                case Transfer.Pack: return "Seal and lift";
                case Transfer.Left: return "Load left input";
                case Transfer.Right: return "Load right input";
                case Transfer.Lift: return "Lift tray";
                case Transfer.ParkA: return "Set on pass A";
                case Transfer.ParkB: return "Set on pass B";
                case Transfer.Collect: return "Collect from pass";
                case Transfer.Plate: return "Set at Finish";
                case Transfer.Unplate: return "Lift from Finish";
                case Transfer.Restore: return "Return to output";
                default: return "Move closer";
            }
        }

        public static PlateSession Held(ServiceShift s,Station who)
        {
            for(int i=0;i<2;i++) if(s[i]?.Owner==(int)who) return s[i];
            return null;
        }

        public static bool Try(ServiceShift s,KitchenFloor floor,Station who,int ticket,Transfer action)
        {
            var p=CrewRules.Find(s,ticket);
            if(p==null || (uint)who>2 || action==Transfer.None) return false;
            int id=(int)who;
            var held=Held(s,who);
            if(held!=null && held!=p) return false;
            Vector2 pos=KitchenFloor.Position(floor.state,id);
            bool prep=Reach(pos,KitchenFloor.Counters[0]);
            bool finish=Reach(pos,KitchenFloor.Counters[2]);
            switch(action)
            {
                case Transfer.Beef:
                case Transfer.Pork:
                    if(!prep || p.Location!=Tray.Bin) return false;
                    p.PickIngredient(action==Transfer.Beef?MainDish.Tapa:MainDish.Tocino,who);
                    return true;
                case Transfer.Stock:
                    if(!prep || p.Owner!=id || p.Location!=Tray.Ingredient) return false;
                    p.MoveTo(Tray.Bin);
                    return true;
                case Transfer.GivePrep:
                case Transfer.GiveCook:
                case Transfer.GiveFinish:
                    int target=(int)action-(int)Transfer.GivePrep;
                    if(p.Owner!=id || target==id || Held(s,(Station)target)!=null ||
                        !CanPass(floor.state,id,target)) return false;
                    p.MoveTo(p.Location,target);
                    return true;
                case Transfer.Change:
                    if(who!=Station.Prep) return false;
                    if(p.Location==Tray.Packed) { if(p.Owner!=id || !prep) return false; }
                    else if(p.Location==Tray.Input) { if(!Reach(pos,Slot(p.Side))) return false; }
                    else if(!floor.Working(who) || p.Location<Tray.Cutting || p.Location>Tray.Ready) return false;
                    return p.Remake(who);
                case Transfer.Discard:
                    if(who!=Station.Finish || !finish || p.Location!=Tray.Transit || p.Owner!=id) return false;
                    p.MoveTo(Tray.Output);
                    return p.Remake(who,true);
            }
            if(Use(new SeatPlate(p,who),floor.state,who)!=action) return false;
            switch(action)
            {
                case Transfer.Board: p.MoveTo(Tray.Cutting); break;
                case Transfer.Pack: p.MoveTo(Tray.Packed,id); s.Sealed(); break;
                case Transfer.Left:
                case Transfer.Right:
                    int side=action==Transfer.Left?0:1;
                    if(s.Burner(side)!=null) return false;
                    p.LoadPan(side); break;
                case Transfer.Lift:
                    p.MoveTo(p.Location==Tray.Input?Tray.Packed:Tray.Transit,id); break;
                case Transfer.ParkA:
                case Transfer.ParkB:
                    int bay=action==Transfer.ParkA?0:1;
                    if(s[0]?.Bay==bay || s[1]?.Bay==bay) return false;
                    p.MoveTo(p.Location,-1,bay); break;
                case Transfer.Collect: p.MoveTo(p.Location,id); break;
                case Transfer.Plate: p.MoveTo(Tray.Plating); break;
                case Transfer.Unplate: p.MoveTo(Tray.Transit,id); break;
                case Transfer.Restore:
                    if(s.Output(p.Side)!=null) return false;
                    p.MoveTo(Tray.Output); break;
                default: return false;
            }
            return true;
        }
    }
}
