using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class TicketInk
    {
        public static readonly Rect ExitArea=new Rect(444,156,192,42);
        public CrewBindings controls;
        public CrewTarget hover;
        public bool wheelOpen;
        public int wheelChoice;
        public string Shortcut(KeyCode key) => controls==null?
            (key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9?((int)(key-KeyCode.Alpha0)).ToString():key.ToString()):controls.Name(key);

        void InteractionOverlay()
        {
            if(controls==null || screen==null || padOpen || showHelp) return;
            if(wheelOpen)
            {
                Box(92,37,896,566,Ink);
                Box(92,598,896,5,Navy);
                Box(92,37,896,5,Sun);
                int n=SignalWheel.Count(role);
                for(int i=0;i<n;i++)
                {
                    var p=SignalWheel.Center(i,n);
                    bool on=wheelChoice==i;
                    Box(p.x-72,p.y-20,144,40,on?Sun:Navy);
                    Text(p.x,p.y,SignalWheel.Labels[i],on?Ink:Cream,body,true);
                }
                Text(540,278,"Signal   /   Ticket "+Current?.Number,Sun,label,true);
                Text(540,320,"Aim or use arrows",Cream,body,true);
                Text(540,354,controls.toggleSignals?"Click or Enter to send":"Release or click to send",Cream,body,true);
                Text(540,390,"Esc cancels",Mint,body,true);
                return;
            }
            if(role==Station.Cook && hideCook) return;
            if(role!=Station.Cook && !working)
            {
                bool valid=hover.focus || hover.action!=Transfer.None;
                int color=valid?Sun:Cream;
                Box(531,319,18,3,Ink); Box(539,311,3,18,Ink);
                Box(533,319,14,2,color); Box(539,313,2,14,color);
                if(hover.prompt!=null)
                {
                    Box(410,348,260,40,valid?Sun:Ink);
                    Text(540,368,(valid?"Click   ":"")+hover.prompt,valid?Ink:Mist,body,true);
                }
            }
            if(working || role==Station.Cook)
            {
                bool hot=ExitArea.Contains(new Vector2((Input.mousePosition.x-ox)/scale,
                    (live.camera.pixelHeight-Input.mousePosition.y-oy)/scale));
                Box(ExitArea.x,ExitArea.y,ExitArea.width,ExitArea.height,hot?Sun:Ink);
                Text(540,177,working?"Leave station   "+Shortcut(KeyCode.C):"Return to stove",hot?Ink:Cream,body,true);
            }
            Box(312,612,456,28,Ink);
            Text(540,626,Shortcut(KeyCode.M)+" or Middle click  Signals    Wheel  Ticket    Esc  Menu",Mist,body,true);
        }
    }
}
