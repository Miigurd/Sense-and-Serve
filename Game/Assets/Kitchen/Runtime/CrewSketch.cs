using System.Collections.Generic;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        readonly List<int> sketch=new List<int>();
        int lastPoint=-1;

        // Quantized points keep the entire shared pad in a bounded snapshot.
        void DrawInput()
        {
            if (Key(KeyCode.Backspace))
            {
                SendSeat("draw",-2);
                lastPoint=-1;
                return;
            }
            Vector2 mouse=Pointer();
            if (!Input.GetMouseButton(0) || mouse.x<140 || mouse.x>=940 || mouse.y<135 || mouse.y>=535)
            {
                lastPoint=-1;
                return;
            }
            int point=(int)((mouse.x-140)/4)+200*(int)((mouse.y-135)/4);
            if (point==lastPoint) return;
            if (lastPoint<0) SendSeat("draw",-1);
            SendSeat("draw",point);
            lastPoint=point;
        }

        void DrawPad()
        {
            Text(140,84,station==Station.Finish?"Draw for Prep    /    Left mouse to mark    /    Backspace to clear":
                "Finish's sketch    /    Release Tab to return",20,mint,true);
            Box(140,135,800,400,panel);
            if (frame.sketch==null) return;
            int previousPoint=-1;
            foreach(int point in frame.sketch)
            {
                if (point<0 || point>=20000) { previousPoint=-1; continue; }
                float x=142+4*(point%200),y=137+4*(point/200);
                if (previousPoint>=0)
                {
                    float oldX=142+4*(previousPoint%200),oldY=137+4*(previousPoint/200);
                    var matrix=GUI.matrix;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(y-oldY,x-oldX)*Mathf.Rad2Deg,new Vector2(oldX,oldY));
                    Box(oldX,oldY-2,Mathf.Sqrt((x-oldX)*(x-oldX)+(y-oldY)*(y-oldY)),4,cream);
                    GUI.matrix=matrix;
                }
                Round(x-2,y-2,4,4,cream);
                previousPoint=point;
            }
            if (frame.sketch.Length>=320) Text(140,551,"Pad full. Finish can erase it with Backspace.",18,gold);
        }
    }
}
