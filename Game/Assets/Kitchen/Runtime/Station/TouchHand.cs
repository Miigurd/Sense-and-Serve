using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class TicketInk
    {
        // Mirrored, jointed contour rig. Anchor the index pad to the target,
        // shorten the extended digits during a grip and oppose with the thumb.
        void DrawTouchHand(int side)
        {
            Vector2 tip=touch.tips[side];
            float sign=CookTouch.Sign(side),grasp=touch.curl[side];
            float reach=Mathf.Clamp01((505-tip.y)/190);
            float angle=Mathf.Clamp((Mathf.Abs(tip.x-540)-405)*.0013f,-.49f,.12f);
            float size=.91f-.13f*reach;
            var xAxis=new Vector2(sign*Mathf.Cos(angle),Mathf.Sin(angle))*size;
            var yAxis=new Vector2(-sign*Mathf.Sin(angle),Mathf.Cos(angle))*size;
            Vector2 P(float x,float y) => tip+xAxis*x+yAxis*y;
            void Line(Vector2 a,Vector2 b,int color=Chalk,float weight=2.5f) => Stroke(a,b,color,weight);
            void Solid(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
            {
                Tint(Night);
                GL.TexCoord2(-1,0);
                GL.Vertex3(ox+a.x*scale,oy+a.y*scale,0);
                GL.Vertex3(ox+b.x*scale,oy+b.y*scale,0);
                GL.Vertex3(ox+c.x*scale,oy+c.y*scale,0);
                GL.Vertex3(ox+d.x*scale,oy+d.y*scale,0);
            }

            float palm=93-48*grasp;
            Vector2 inner=P(-8,palm),outer=P(78,palm+16);
            Vector2 heel=P(1,palm+64),edge=P(81,palm+58);
            var wrist=P(20,palm+106);
            var far=P(86,palm+96);
            Vector2 elbow=new Vector2(side==1?903:177,750);
            var forearm=(wrist+far)*.5f;
            var normal=Vector2.Perpendicular(elbow-forearm).normalized*sign;
            Solid(wrist,far,elbow-normal*70,elbow+normal*70);
            Line(wrist,elbow+normal*70,Edge);
            Line(far,elbow-normal*70,Edge);
            Solid(inner,outer,edge,heel);
            Solid(heel,edge,far,wrist);
            Line(outer,edge);
            Line(edge,far);
            Line(heel,wrist);
            Line(P(15,palm+96),P(84,palm+86),Edge,4);
            Line(P(18,palm+102),P(85,palm+92),Edge,1.7f);
            Line(P(21,palm+72),P(39,palm+75),Seam,1.5f);
            Line(P(55,palm+59),P(60,palm+35),Seam,1.5f);

            for(int i=3;i>=0;i--)
            {
                float x=i*22;
                float root=palm+i*5;
                float y=i==0?0:i==1?32-41*grasp:i==2?43-43*grasp:61-43*grasp;
                float bend=i==0?grasp:.35f+.65f*grasp;
                float w=i==3?9:11;
                Vector2 a=P(x-w+3,root+5),b=P(x+w+3,root+5);
                Vector2 l=P(x-w,y+14),r=P(x+w,y+14);
                Vector2 c=P(x-w+3,y+4),d=P(x+w-3,y+4);
                Vector2 e=P(x-4,y+1),f=P(x+4,y+1);
                Solid(a,l,r,b);
                Solid(l,c,d,r);
                Solid(c,e,f,d);
                Line(a,l); Line(l,c); Line(c,e); Line(e,f); Line(f,d); Line(d,r); Line(r,b);
                Line(P(x-6,y+13+12*(1-bend)),P(x+6,y+11+12*(1-bend)),Edge,1.7f);
                Line(P(x-5,root-6),P(x+6,root-8),Seam,1.6f);
                if(i==0 && grasp<.65f)
                {
                    Line(P(-6,15),P(-5,8),Edge,1.5f);
                    Line(P(-5,8),P(5,8),Edge,1.5f);
                    Line(P(5,8),P(6,15),Edge,1.5f);
                }
            }
            // Thumb sweeps over the near side of the control.
            Vector2 joint=P(-29,palm+21),baseThumb=P(-12,palm+38);
            Vector2 pad=P(-36-7*grasp,palm-6-8*grasp);
            Vector2 top=pad+xAxis*8-yAxis*5;
            Vector2 padEnd=top+xAxis*9+yAxis*4;
            Solid(inner,joint,baseThumb,heel);
            Solid(joint,pad,padEnd,inner);
            Solid(pad,top,padEnd,padEnd);
            Line(inner,padEnd); Line(padEnd,top); Line(top,pad); Line(pad,joint);
            Line(joint,baseThumb); Line(baseThumb,heel);
            Line(P(-23,palm+12),P(-15,palm+7),Edge,1.6f);
        }
    }
}
