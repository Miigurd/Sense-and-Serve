using UnityEngine;

namespace Kitchen.Cooking
{
    // Only the host advances these bodies. Coordinates on the wire are X, Z, yaw
    // and focus, in role order. Guests send a direction, never a destination.
    public sealed class KitchenFloor
    {
        public const float Radius=.30f;
        public static readonly Vector2[] Counters={
            new Vector2(-2.75f,0),new Vector2(0,1.58f),new Vector2(2.75f,0),new Vector2(0,-1.56f)};
        public static Vector2 Home(int i) => Counters[i]+Vector2.up*.74f;
        public static int Facing(int i) => i==0?96:i==2?264:180;
        public readonly float[] state=new float[12];
        readonly Vector2[] direction=new Vector2[3];
        readonly float[] lease=new float[3];

        public KitchenFloor() { Reset(); }
        public void Reset()
        {
            for(int i=0;i<3;i++) { Set(i,Home(i)); state[4*i+2]=Facing(i)-180; state[4*i+3]=0; }
            Stop();
        }
        public void Stop()
        {
            for(int i=0;i<3;i++) { direction[i]=Vector2.zero; lease[i]=0; }
        }
        public static Vector2 Position(float[] a,int i) => new Vector2(a[4*i],a[4*i+1]);
        public static bool Near(float[] a,int i) => Vector2.Distance(Position(a,i),Home(i))<=.82f && a[4*i+1]>Counters[i].y+.61f;
        public bool Working(Station seat) => state[4*(int)seat+3]>0;
        void Set(int i,Vector2 p) { state[4*i]=p.x; state[4*i+1]=p.y; }
        public bool Focus(Station seat,bool enter)
        {
            int i=(int)seat;
            if(enter && !Near(state,i)) return false;
            direction[i]=Vector2.zero;
            if(enter) { Set(i,Home(i)); state[4*i+2]=0; }
            state[4*i+3]=enter?1:0;
            return true;
        }
        public void Recenter(int pan)
        {
            Set(1,Home(1));
            Focus(Station.Cook,true);
            Set(1,Home(1)+Vector2.right*(pan==0?-.26f:.26f));
        }
        public void Drive(Station seat,int code)
        {
            if(code<0 || code>8 || Working(seat)) return;
            int i=(int)seat;
            direction[i]=new Vector2(code%3-1,code/3-1).normalized;
            if(code!=4) state[4*i+2]=Mathf.Atan2(-direction[i].x,-direction[i].y)*Mathf.Rad2Deg;
            lease[i]=.32f;
        }
        // Nine possible movement inputs per degree of heading. Strafing preserves gaze.
        public void LookMove(Station seat,int input)
        {
            if(input<0 || input>=360*9 || Working(seat)) return;
            int yaw=input/9,i=(int)seat;
            Drive(seat,input%9);
            var d=Quaternion.Euler(0,yaw,0)*new Vector3(direction[i].x,0,direction[i].y);
            direction[i]=new Vector2(d.x,d.z);
            state[4*i+2]=yaw-180;
        }
        public static bool Clear(Vector2 p)
        {
            if(Mathf.Abs(p.x)>4.05f || p.y< -2.85f || p.y>3.05f) return false;
            foreach(var table in Counters)
                if(Mathf.Abs(p.x-table.x)<1.25f && Mathf.Abs(p.y-table.y)<.625f) return false;
            return true;
        }
        public void Advance(double seconds)
        {
            for(int i=0;i<3;i++)
            {
                float t=Mathf.Min(lease[i],(float)seconds);
                lease[i]-=t;
                if(direction[i]==Vector2.zero || t<=0) continue;
                var p=Position(state,i);
                while(t>0)
                {
                    float step=Mathf.Min(.02f,t);
                    var delta=direction[i]*(step*2.45f);
                    var x=p+new Vector2(delta.x,0);
                    if(Clear(x)) p=x;
                    var z=p+new Vector2(0,delta.y);
                    if(Clear(z)) p=z;
                    t-=step;
                }
                Set(i,p);
            }
        }
    }
}
