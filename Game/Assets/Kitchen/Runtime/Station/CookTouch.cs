using UnityEngine;

namespace Kitchen.Cooking
{
    public enum TouchPart { None, Knob, Grip, Rim, Input, Output, Inspect, Replay, Home, Walk }
    public enum StoveAction { None, Select, Adjust, Flip, Release, Inspect, Replay, Home, Walk, Input, Output }

    // Input and animation share stove coordinates. No recipe, heat or timer is
    // available to the hit tests or to the animated hand.
    public sealed class CookTouch
    {
        public static float Center(int side) => side==0?355:725;
        public static int Sign(int side) => side==0?-1:1;
        public static Vector2 Grip(int side,float t) => new Vector2(Center(side)+Sign(side)*(48+66*t),317+117*t);
        public static Vector2 Knob(int side) => new Vector2(Center(side),492);
        public static Vector2 Slot(int side,bool output) => new Vector2(side==0?90:990,output?363:233);
        public static Vector2 Icon(int i) => new Vector2(422+118*i,66);
        public static readonly Rect WalkArea=new Rect(895,40,142,52);
        public TouchPart Part { get; private set; }
        public int Side { get; private set; }
        public int Steps { get; private set; }
        public bool Captured { get; private set; }
        public bool OwnsWheel => Captured || Part==TouchPart.Knob;
        public readonly Vector2[] tips={Rest(0),Rest(1)};
        public readonly float[] curl=new float[2];
        public float Turn { get; private set; }
        float anchor,pulse;
        static Vector2 Rest(int side) => new Vector2(side==0?124:956,505);

        public static TouchPart Hit(Vector2 point,bool reachable,out int side)
        {
            side=point.x<540?0:1;
            if((point-Icon(2)).sqrMagnitude<43*43) return TouchPart.Home;
            if((point-Icon(1)).sqrMagnitude<43*43) return TouchPart.Replay;
            if(!reachable) return TouchPart.None;
            if((point-Icon(0)).sqrMagnitude<43*43) return TouchPart.Inspect;
            if(WalkArea.Contains(point)) return TouchPart.Walk;
            if((point-Knob(side)).sqrMagnitude<=57*57) return TouchPart.Knob;
            var a=Grip(side,0);
            var span=Grip(side,1)-a;
            var nearest=a+span*Mathf.Clamp01(Vector2.Dot(point-a,span)/span.sqrMagnitude);
            if((point-nearest).sqrMagnitude<=27*27) return TouchPart.Grip;
            var p=point-new Vector2(Center(side),247);
            float r=p.x*p.x/(148*148)+p.y*p.y/(79*79);
            if(r<=1.15f) return TouchPart.Rim;
            bool output=point.y>298;
            p=point-Slot(side,output);
            return Mathf.Abs(p.x)<=72 && Mathf.Abs(p.y)<=56?
                (output?TouchPart.Output:TouchPart.Input):TouchPart.None;
        }

        public void Reset()
        {
            Part=TouchPart.None;
            Captured=false;
            Steps=0;
            pulse=Turn=0;
            for(int i=0;i<2;i++) { tips[i]=Rest(i); curl[i]=0; }
        }

        public StoveAction Read(Vector2 point,bool reachable,bool down,bool held,bool right,float scroll)
        {
            Steps=0;
            if(Captured && (!held || !reachable || right))
            {
                Captured=false;
                Part=TouchPart.None;
                return StoveAction.None;
            }
            if(!Captured)
            {
                var hit=Hit(point,reachable,out int side);
                if(hit!=Part || side!=Side) pulse=Turn=0;
                Part=hit;
                Side=side;
            }
            if(Part==TouchPart.Knob)
            {
                if(down) { Captured=true; anchor=point.y; }
                if(scroll!=0)
                {
                    Steps=scroll>0?1:-1;
                    anchor=point.y;
                }
                else if(Captured)
                {
                    Steps=Mathf.Clamp((int)((anchor-point.y)/28),-3,3);
                    if(Steps!=0) anchor=point.y;
                }
                if(Steps!=0) { pulse=.17f; Turn=Mathf.Sign(Steps); return StoveAction.Adjust; }
                return down?StoveAction.Select:StoveAction.None;
            }
            if(Part==TouchPart.Grip && (down || right))
            {
                pulse=.19f;
                return right?StoveAction.Release:StoveAction.Flip;
            }
            if(!down) return StoveAction.None;
            switch(Part)
            {
                case TouchPart.Rim: case TouchPart.Inspect: return StoveAction.Inspect;
                case TouchPart.Replay: return StoveAction.Replay;
                case TouchPart.Home: return StoveAction.Home;
                case TouchPart.Walk: return StoveAction.Walk;
                case TouchPart.Input: return StoveAction.Input;
                case TouchPart.Output: return StoveAction.Output;
                default: return StoveAction.None;
            }
        }

        public void Animate(Vector2 mouse,float dt,bool reduced)
        {
            float ease=reduced?1:1-Mathf.Exp(-25*dt);
            for(int i=0;i<2;i++)
            {
                bool active=i==Side && Part!=TouchPart.None;
                Vector2 contact=mouse;
                if(Part==TouchPart.Knob) contact=Knob(i)+new Vector2(Sign(i)*22,8);
                if(Part==TouchPart.Grip) contact=Grip(i,.62f);
                if(Part==TouchPart.Rim)
                {
                    float dx=Mathf.Clamp(mouse.x-Center(i),-135,135);
                    contact=new Vector2(Center(i)+dx,247+79*Mathf.Sqrt(1-dx*dx/(148*148)));
                }
                bool gripping=active && (Captured || pulse>0 && (Part==TouchPart.Grip || Part==TouchPart.Knob));
                tips[i]=Vector2.Lerp(tips[i],active?contact:Rest(i),ease);
                curl[i]=Mathf.Lerp(curl[i],gripping?1:0,ease);
            }
            pulse=Mathf.Max(0,pulse-dt);
            Turn=Mathf.MoveTowards(Turn,0,dt*6);
        }
    }
}
