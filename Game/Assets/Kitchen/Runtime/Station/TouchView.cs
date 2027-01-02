using UnityEngine;

namespace Kitchen.Cooking
{
    // Private contour pass. The world remains culled. Only fixed equipment,
    // controls and the local pointer can affect the stove silhouette.
    public sealed partial class TicketInk
    {
        const int Chalk=0xfff5d9, Edge=0xb7b1a0, Seam=0x706e65, Night=0;
        public CookTouch touch=new CookTouch();

        void Stroke(Vector2 a,Vector2 b,int tone,float weight=2)
        {
            var n=Vector2.Perpendicular(b-a).normalized*(weight*.5f);
            Tint(tone);
            GL.TexCoord2(-1,0);
            void Corner(Vector2 p) => GL.Vertex3(ox+p.x*scale,oy+p.y*scale,0);
            Corner(a-n); Corner(b-n); Corner(b+n); Corner(a+n);
        }

        void Rim(Vector2 c,float w,float h,int color,float width=2,int sides=24,
            float start=0,float sweep=360,bool fill=false)
        {
            Vector2 At(int j)
            {
                float t=(start+sweep*j/sides)*Mathf.Deg2Rad;
                return c+new Vector2(w*Mathf.Cos(t),h*Mathf.Sin(t));
            }
            Vector2 a=At(0);
            for(int j=1;j<=sides;j++)
            {
                Vector2 b=At(j);
                if(fill)
                {
                    Tint(Night);
                    GL.TexCoord2(-1,0);
                    GL.Vertex3(ox+c.x*scale,oy+c.y*scale,0);
                    GL.Vertex3(ox+a.x*scale,oy+a.y*scale,0);
                    GL.Vertex3(ox+b.x*scale,oy+b.y*scale,0);
                    GL.Vertex3(ox+c.x*scale,oy+c.y*scale,0);
                }
                Stroke(a,b,color,width);
                a=b;
            }
        }

        void Bevel(float x,float y,float w,float h,float r,int tone,float width=2)
        {
            Vector2 a=new Vector2(x+r,y),b=new Vector2(x+w-r,y),
                c=new Vector2(x+w,y+r),d=new Vector2(x+w,y+h-r),
                e=new Vector2(x+w-r,y+h),f=new Vector2(x+r,y+h),
                g=new Vector2(x,y+h-r),l=new Vector2(x,y+r);
            Stroke(a,b,tone,width); Stroke(b,c,tone,width); Stroke(c,d,tone,width); Stroke(d,e,tone,width);
            Stroke(e,f,tone,width); Stroke(f,g,tone,width); Stroke(g,l,tone,width); Stroke(l,a,tone,width);
        }

        bool Touching(TouchPart part,int side) => touch.Part==part && touch.Side==side;
        void BurnerOutline(int side)
        {
            int sign=CookTouch.Sign(side);
            var center=new Vector2(CookTouch.Center(side),247);
            Vector2 At(float x,float y) => center+new Vector2(x*sign,y);
            // Enamel surround, stove feet and cast iron trivet.
            Stroke(At(152,-116),At(186,155),Edge);
            Stroke(At(148,-111),At(179,150),Seam);
            Stroke(At(186,155),At(186,291),Edge);
            Stroke(At(186,291),At(177,300),Edge);
            Stroke(At(169,302),At(162,316),Seam);
            Stroke(At(162,316),At(118,316),Seam);
            Stroke(At(118,316),At(113,302),Seam);
            Rim(At(0,44),132,75,Seam);
            Rim(At(0,39),136,75,Edge);
            for(int k=-1;k<=1;k+=2)
            {
                Stroke(At(111*k,68),At(148*k,92),Edge,6);
                Stroke(At(114*k,67),At(152*k,90),Night,2);
                Stroke(At(109*k,-35),At(131*k,-69),Edge,5);
            }
            // The rim is opaque even when a pan is empty.
            int panEdge=Touching(TouchPart.Rim,side)?Chalk:Edge;
            Rim(At(0,26),131,73,panEdge,2,24,0,360,true);
            Stroke(At(-147,2),At(-127,46),Edge); Stroke(At(147,2),At(127,46),Edge);
            Rim(center,148,79,panEdge,3,24,0,360,true);
            Rim(center,138,73,Edge,1.6f);
            Rim(At(0,17),114,53,Seam,1.6f,15,195,150);
            var handle=CookTouch.Grip(side,.5f);
            var dir=(CookTouch.Grip(side,1)-CookTouch.Grip(side,0)).normalized;
            var across=Vector2.Perpendicular(dir);
            int grip=Touching(TouchPart.Grip,side)?Chalk:Edge;
            Stroke(handle-dir*68,handle+dir*70,grip,32);
            Stroke(handle-dir*65,handle+dir*67,Night,27);
            Stroke(handle-dir*37-across*14,handle-dir*37+across*14,grip,3);
            Stroke(handle-dir*31-across*14,handle-dir*31+across*14,grip);
            Rim(handle+dir*53,6,6,Edge,2,10);
            // Indicator is a spring lever. Movement reflects user input only.
            var knob=CookTouch.Knob(side);
            bool hot=Touching(TouchPart.Knob,side);
            int dial=hot?Chalk:Edge;
            for(int j=0;j<4;j++)
            {
                float a=(213+38*j)*Mathf.Deg2Rad;
                var tick=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Stroke(knob+tick*47,knob+tick*56,dial,3);
            }
            Rim(knob,39,39,dial,2);
            Rim(knob+Vector2.up*4,34,34,dial,2,20,0,360,true);
            float turn=hot?touch.Turn*.48f:0;
            var v=new Vector2(Mathf.Sin(turn),-Mathf.Cos(turn));
            var u=Vector2.Perpendicular(v);
            Stroke(knob-v*21,knob+v*29,dial,22);
            Stroke(knob-v*18,knob+v*26,Night,17);
            for(int j=0;j<=side;j++)
                Stroke(knob+v*(12-7*j)-u*7,knob+v*(12-7*j)+u*7,Chalk,3);
            for(int j=0;j<2;j++)
            {
                var p=CookTouch.Slot(side,j==1);
                int tone=Touching(j==0?TouchPart.Input:TouchPart.Output,side)?Chalk:Seam;
                Bevel(p.x-68,p.y-51,136,102,9,tone);
                Bevel(p.x-60,p.y-44,120,88,5,tone,1.5f);
                var a=p+Vector2.right*(j==0?-sign:sign)*19;
                Stroke(p*2-a,a,tone,3);
                Stroke(a,p+Vector2.up*12,tone,3); Stroke(a,p-Vector2.up*12,tone,3);
            }
        }

        void StoveIcons(bool near)
        {
            for(int i=near?0:1;i<3;i++)
            {
                var p=CookTouch.Icon(i);
                var part=i==0?TouchPart.Inspect:i==1?TouchPart.Replay:TouchPart.Home;
                int tone=touch.Part==part?Chalk:Edge;
                Bevel(p.x-43,p.y-32,86,64,10,touch.Part==part?Chalk:Seam);
                if(i==0)
                {
                    Rim(p-new Vector2(4,4),12,12,tone,3,16);
                    Stroke(p+new Vector2(5,5),p+new Vector2(17,17),tone,4);
                }
                if(i==1)
                {
                    Rim(p,17,18,tone,3,14,180,180);
                    for(int k=-1;k<=1;k+=2) Bevel(p.x+k*16-4,p.y-3,8,16,2,tone,3);
                    Stroke(p+new Vector2(15,14),p+new Vector2(1,18),tone,2);
                }
                if(i==2)
                {
                    Rim(p,13,13,tone,2,16);
                    for(int j=0;j<4;j++)
                    {
                        var d=j<2?Vector2.right:Vector2.up;
                        d*=j%2==0?1:-1;
                        Stroke(p+d*8,p+d*21,tone,3);
                    }
                }
            }
            if(near)
            {
                var r=CookTouch.WalkArea;
                Bevel(r.x,r.y,r.width,r.height,6,touch.Part==TouchPart.Walk?Chalk:Seam);
                Text(r.center.x,r.center.y,working?"Walk":"Work",Chalk,body,true);
            }
        }

        void TouchView()
        {
            bool near=KitchenFloor.Near(screen.bodies,1);
            if(near)
            {
                Stroke(new Vector2(203,131),new Vector2(877,131),Edge);
                Stroke(new Vector2(207,137),new Vector2(873,137),Seam);
                Stroke(new Vector2(169,402),new Vector2(911,402),Edge);
                Stroke(new Vector2(169,410),new Vector2(911,410),Seam);
                Stroke(new Vector2(178,547),new Vector2(902,547),Edge);
                for(int j=0;j<7;j++) Bevel(479+j*19,459,9,41,4,Seam,1.5f);
                BurnerOutline(0); BurnerOutline(1);
            }
            StoveIcons(near);
            Text(54,66,Current==null?"Cook":"Cook   /   #"+Current.Number,Edge,label);
            if(!string.IsNullOrEmpty(voiceStatus)) Text(54,95,voiceStatus,Edge);
            for(int i=0;i<2;i++) DrawTouchHand(i);
            string cue=near?"Aim at the stove":"Click the crosshair to return to the stove";
            switch(touch.Part)
            {
                case TouchPart.Knob: cue="Heat   /   Drag up or down or scroll"; break;
                case TouchPart.Rim: case TouchPart.Inspect: cue="Inspect pan"; break;
                case TouchPart.Grip: cue="Click to flip   /   Right click to release"; break;
                case TouchPart.Replay: cue="Repeat customer call"; break;
                case TouchPart.Home: cue="Return to selected burner"; break;
                case TouchPart.Walk: cue=working?"Leave stove":"Work at stove"; break;
                case TouchPart.Input: cue="Handle input tray"; break;
                case TouchPart.Output: cue="Handle output tray"; break;
            }
            Box(328,565,424,75,Night);
            Text(540,581,cue,Chalk,label,true);
            Text(540,617,Shortcut(KeyCode.M)+" Signals     "+Shortcut(KeyCode.Slash)+" Help     "+Shortcut(KeyCode.F2)+" Blackout     Esc Menu",Edge,body,true);
        }
    }
}
