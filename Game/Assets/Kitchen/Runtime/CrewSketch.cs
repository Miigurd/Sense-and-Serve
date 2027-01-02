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
    }
}
