using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        const int PerPage=14;
        static Rect MenuRow(int i) => new Rect(315,193+i*74,450,54);
        static Rect KeyRow(int i) => new Rect(126+423*(i/7),126+46*(i%7),405,41);
        static Rect Footer(int i) => new Rect(126+213*i,511,192,44);
        static Rect ToggleRow(int i) => new Rect(126+213*i,458,198,42);
        static bool Hit(Rect rect) => Input.GetMouseButtonDown(0) && rect.Contains(MenuMouse);

        void MenuInput(bool esc)
        {
            if(esc)
            {
                if(listenKey>=0) { listenKey=-1; bindingHint=""; }
                else options=options==Panel.Session?Panel.Closed:Panel.Session;
                return;
            }
            if(options==Panel.Leave)
            {
                if(Hit(MenuRow(1))) options=Panel.Session;
                else if(Hit(MenuRow(2)))
                {
                    options=Panel.Closed;
                    if(online && room!=null && (!Host || shift!=null))
                        StopOnline("Left the online shift.");
                    else if(online) EnterLobby();
                    else Application.Quit();
                }
                return;
            }
            if(options==Panel.Session)
            {
                if(Hit(MenuRow(0))) options=Panel.Closed;
                else if(Hit(MenuRow(1)))
                {
                    options=Panel.Bindings;
                    bindingHint="";
                    listenKey=-1;
                }
                else if(Host && (Serving || pausedPlate) && (Hit(MenuRow(2)) || Input.GetKeyDown(Controls[KeyCode.P])))
                {
                    PausePlate();
                    options=Panel.Closed;
                }
                else if(Hit(MenuRow(3))) options=Panel.Leave;
                else if(Hit(MenuRow(4))) { Controls.reducedMotion=!Controls.reducedMotion; Controls.Save(); }
                return;
            }
            if(listenKey>=0)
            {
                foreach(var code in CandidateKeys)
                {
                    if(!Input.GetKeyDown(code)) continue;
                    bindingHint=Controls.Bind(listenKey,code);
                    if(bindingHint.Length==0) { Controls.Save(); listenKey=-1; }
                    return;
                }
                if(Input.anyKeyDown) bindingHint="Reserved key. Escape cancels.";
                return;
            }
            for(int i=0;i<PerPage && bindPage*PerPage+i<CrewBindings.Actions.Length;i++)
                if(Hit(KeyRow(i))) { listenKey=bindPage*PerPage+i; bindingHint=""; return; }
            if(Hit(Footer(0))) bindPage=Mathf.Max(0,bindPage-1);
            if(Hit(Footer(1))) bindPage=Mathf.Min((CrewBindings.Actions.Length-1)/PerPage,bindPage+1);
            if(Hit(Footer(2))) { bindings=new CrewBindings(); Controls.Save(); bindingHint="Defaults restored"; }
            if(Hit(Footer(3))) options=Panel.Session;
            if(Hit(ToggleRow(0))) Controls.toggleSignals=!Controls.toggleSignals;
            else if(Hit(ToggleRow(1))) Controls.toggleTalk=!Controls.toggleTalk;
            else if(Hit(ToggleRow(2))) Controls.toggleSketch=!Controls.toggleSketch;
            else if(Hit(ToggleRow(3))) Controls.toggleScale=!Controls.toggleScale;
            else return;
            Controls.Save();
        }

        void OptionsView()
        {
            var old=GUI.matrix;
            float scale=MenuScale;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1080*scale)/2,(Screen.height-640*scale)/2,0),
                Quaternion.identity,Vector3.one*scale);
            Color32 navy=new Color32(41,63,96,255), paper=new Color32(255,245,217,255),
                sun=new Color32(255,221,128,255), dark=new Color32(23,37,53,255);
            void Button(Rect r,string content,bool active=false)
            {
                bool on=active || r.Contains(MenuMouse);
                Box(r.x,r.y,r.width,r.height,on?sun:navy);
                Text(r.x+15,r.center.y-13,content,18,on?dark:paper,true);
            }
            Box(0,0,1080,640,new Color32(10,19,30,193));
            Box(96,40,888,562,dark);
            Box(96,40,888,6,sun);
            if(options==Panel.Bindings)
            {
                Text(126,60,"Controls   /   Page "+(bindPage+1)+" of "+(1+(CrewBindings.Actions.Length-1)/PerPage),24,paper,true);
                Text(126,94,"Choose a shortcut, then press a new key. Arrow keys always move. Esc goes back.",17,mint);
                for(int i=0;i<PerPage;i++)
                {
                    int j=bindPage*PerPage+i;
                    if(j>=CrewBindings.Actions.Length) break;
                    Button(KeyRow(i),CrewBindings.Names[j]+"     /     "+(j==listenKey?"Press a key":Controls.Name(CrewBindings.Actions[j])),j==listenKey);
                }
                string ModeName(bool toggle) => toggle?"Toggle":"Hold";
                Button(ToggleRow(0),"Signals  "+ModeName(Controls.toggleSignals));
                Button(ToggleRow(1),"Voice  "+ModeName(Controls.toggleTalk));
                Button(ToggleRow(2),"Sketch  "+ModeName(Controls.toggleSketch));
                Button(ToggleRow(3),"Scale  "+ModeName(Controls.toggleScale));
                Button(Footer(0),"Previous"); Button(Footer(1),"Next");
                Button(Footer(2),"Reset defaults"); Button(Footer(3),"Done");
                Text(126,561,bindingHint,17,sun);
            }
            else
            {
                Text(315,100,options==Panel.Leave?"Leave the kitchen?":"Morning Service",31,paper,true);
                Text(315,151,Serving?"Service continues while this menu is open.":"Service is stopped.",18,mint);
                if(options==Panel.Leave)
                {
                    Text(315,201,Host?"This ends the room for everyone.":"Leaving gives up your seat.",19,sun);
                    Button(MenuRow(1),"Stay in the room");
                    Button(MenuRow(2),Host?"Yes, end room":"Yes, leave");
                }
                else
                {
                    Button(MenuRow(0),"Back to game");
                    Button(MenuRow(1),"Controls and hold options");
                    if(Host && (Serving || pausedPlate)) Button(MenuRow(2),pausedPlate?"Resume everyone":"Pause everyone");
                    Button(MenuRow(3),Host?"End room...":"Leave room...");
                    Button(MenuRow(4),Controls.reducedMotion?"Cook hands   /   Reduced motion":"Cook hands   /   Full motion");
                }
            }
            GUI.matrix=old;
        }
    }
}
