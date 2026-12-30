using UnityEngine;
using Kitchen.Network;

namespace Kitchen.Cooking
{
    public sealed partial class TicketInk
    {
        public ServiceStage live;
        public CrewFrame screen;
        public Station role;
        public int index,pan,fill;
        public bool working,hideCook,showHelp;
        public float knife;
        public Food item;
        public string notice;
        public bool entering,online;
        public int region,occupied;
        public RoomPhase? roomPhase;
        public string connection,pin;
        SeatPlate Current => screen.rail[index];
        static string TimeLeft(double seconds)
        {
            int s=Mathf.Max(0,Mathf.CeilToInt((float)seconds));
            return (s/60).ToString("00")+":"+(s%60).ToString("00");
        }
        void OnlineSetup()
        {
            bool cook=role==Station.Cook;
            bool waiting=roomPhase==RoomPhase.Waiting;
            int zone=cook?region:OnlineRoom.RegionOf(pin);
            if (waiting)
            {
                Text(68,423,"Room",Mint,label);
                Text(146,423,pin,Sun,title);
                Text(380,423,OnlineRoom.RegionName(zone)+"    /    You are "+role,Cream,label);
                Text(844,423,"C   Copy code",Mint);
                for(int i=0;i<3;i++)
                {
                    bool taken=(occupied&(1<<i))!=0;
                    int x=68+320*i;
                    Box(x,456,304,74,Navy);
                    Box(x,456,304,5,taken?Mint:Blue);
                    Text(x+16,494,((LobbySeat)i).ToString(),Cream,label);
                    Text(x+160,494,taken?"Joined":"Open",taken?Mint:Mist);
                }
                Text(68,568,occupied==7?(cook?"Crew ready. Enter   Start shift":"Crew ready. Waiting for Cook."):"Share the code with your crew.",Sun,label);
                Text(848,568,cook?"B   Close room":"B   Leave room",Cream);
                return;
            }
            if (roomPhase.HasValue)
            {
                Text(68,447,roomPhase==RoomPhase.Closing?"Leaving room":cook?"Opening room":"Joining room",Cream,title);
                Text(68,508,role+"    /    "+OnlineRoom.RegionName(zone),Mint,label);
                Text(68,568,roomPhase==RoomPhase.Closing?"Please wait":"B   Cancel",Sun);
                return;
            }
            Text(68,426,role+"    /    "+(cook?"Create an online room":"Join an online room"),Cream,label);
            Box(68,451,944,66,Navy);
            Text(86,484,cook?"Region":"Room code",Mint,label);
            Text(264,484,cook?OnlineRoom.RegionName(zone):pin+"-",Sun,title);
            Text(650,484,cook?"Left / Right   Change region":zone<0?"Eight digits   /   Ctrl + V to paste":OnlineRoom.RegionName(zone),Cream);
            Text(68,549,cook?"Enter   Create room      B   Change role":"Enter   Join room      B   Change role",Cream,label);
            Text(68,585,notice??"",Sun);
        }
        void Welcome()
        {
            Box(44,28,372,88,Ink);
            Box(44,28,8,88,Sun);
            Text(68,57,"Sense and Serve",Cream,title);
            Text(68,96,online?"Morning Service    /    Online":"Morning Service    /    LAN",Mint);
            Box(844,28,192,44,Ink);
            Text(940,50,"Esc   Exit",Cream,body,true);
            Box(44,388,992,224,Ink);
            if(entering && online) { OnlineSetup(); return; }
            if(entering)
            {
                bool cook=role==Station.Cook;
                Text(68,422,role+"    /    "+(cook?"Share your address and code":"Join the Cook's room"),Cream,label);
                Box(68,452,552,64,Navy);
                Box(636,452,372,64,Navy);
                Text(84,484,"Address",Mint);
                Text(200,484,connection,Cream,label);
                Text(652,484,"Room code",Mint);
                Text(796,484,pin,Sun,label);
                Text(68,548,cook?"Enter    Open room      Backspace    Edit      B    Change role":"Enter    Continue      Tab    Change field      B    Change role",Cream,label);
                Text(68,586,notice??"",Sun);
                return;
            }
            Text(68,423,"Choose your station",Cream,label);
            Text(680,423,online?"Online    /    Tab for LAN":"LAN    /    Tab for Online",Mint,label);
            for(int i=0;i<3;i++)
            {
                int x=68+i*320;
                Box(x,456,304,88,Navy);
                Box(x,456,304,5,i==0?Sun:i==1?Coral:Mint);
                Key(x+16,500,40,(i+1).ToString());
                Text(x+72,484,i==0?"Cook":i==1?"Prep":"Finish",Cream,label);
                Text(x+72,519,i==0?"Host the shift":i==1?"Prepare each tray":"Plate and serve",Mist);
            }
            Text(68,576,!string.IsNullOrEmpty(notice)?notice:online?"Cook creates a room. Prep and Finish join with an eight-digit code.":"Start Cook first. Prep and Finish join with the host address and room code.",Sun);
        }

        void LiveTicket(int i)
        {
            int x=60+i*256;
            var p=screen.rail[i];
            bool on=i==index && p!=null;
            int fg=on?Ink:Cream;
            if(on)
            {
                Box(x,538,248,56,Sun);
                Box(x+3,541,242,50,Ink);
            }
            Box(x+6,544,236,44,on?Paper:Navy);
            if(p==null) { Text(x+124,566,"Open",Mist,body,true); return; }
            Mark(i,x+16,556,fg);
            Text(x+44,566,p.Number.ToString("00"),fg,label);
            string where=p.Owner>=0?((Station)p.Owner).ToString():p.Bay>=0?(p.Bay==0?"Pass A":"Pass B"):
                p.Location==Tray.Measuring?"Portion":p.Location==Tray.EggCup?"Egg":p.Location.ToString();
            Text(x+86,566,where,fg);
            Text(x+165,566,TimeLeft(p.Remaining),on?Ink:Sun,label);
        }

        void LiveHeader()
        {
            bool prep=role==Station.Prep;
            Box(44,28,536,96,Ink);
            Box(44,28,8,96,prep?Coral:Mint);
            Text(68,56,prep?"Prep":"Finish",Cream,label);
            Text(208,56,TimeLeft(300-screen.seconds),Sun,label);
            Text(320,56,"PHP "+screen.earnings,Cream,label);
            Text(472,56,"/   Help",Mist);
            string message=screen.messages?[index];
            Text(68,98,prep?"Gesture":"Cook",Mint);
            Text(160,98,string.IsNullOrEmpty(message)?"No message":message,Cream);
            Box(44,488,536,124,Ink);
            Text(60,514,"Tickets",Cream,label);
            Text(168,514,screen.sketch?.Length>0?"Tab   Sketch ready":"Tab   Sketch",Mint);
            Key(424,514,36,"Q");
            Text(472,514,"Switch",Mist);
            LiveTicket(0); LiveTicket(1);
        }
        void Walk()
        {
            int id=(int)role;
            for(int j=0;j<4;j++)
            {
                var pos=KitchenFloor.Counters[j];
                var p=live.camera.WorldToViewportPoint(new Vector3(pos.x,.60f,pos.y));
                float x=((p.x*live.camera.pixelWidth)-ox)/scale;
                float y=(((1-p.y)*live.camera.pixelHeight)-oy)/scale;
                if(p.z<=0 || x<36 || x>1044 || y<145 || y>464) continue;
                x=Mathf.Clamp(x,114,966);
                Box(x-68,y-18,136,36,j==id?Sun:Ink);
                Text(x,y,j==0?"Prep":j==1?"Stove":j==2?"Finish":"Shared",j==id?Ink:Cream,body,true);
            }
            bool near=KitchenFloor.Near(screen.bodies,id);
            string target=id==0?"Prep":"Finish";
            if(near) Action("At "+target+"   /   Arrows to walk","C","Work here");
            else Action("Move to the striped mat at "+target,"WASV","Walk");
        }

        void PrepAction(SeatPlate p)
        {
            switch(p.Location)
            {
                case Tray.Bin: Action("Choose a bin","1 / 2","Tapa or Tocino"); break;
                case Tray.Cutting: Action(p.Main+"   /   "+p.Cuts+" of 3 cuts","Click","Slice gold line"); break;
                case Tray.Measuring:
                    Action(fill+" / "+p.Target+"   Release at gold","Hold","Scale or E"); break;
                case Tray.EggCup: Action(p.Main+"   /   "+p.Portion+" units","Click","Load egg cup"); break;
                case Tray.Ready: Action("Carry to a free stove input","Click","Seal and lift"); break;
                default: Action("Check tray location on rail","C","Leave station"); break;
            }
        }

        void FinishAction(SeatPlate p)
        {
            bool riceLeft=p.Placement!=null && p.Placement.StartsWith("Rice");
            Box(604,28,432,112,Ink);
            Text(620,56,"Placement",Sun,label);
            Text(888,56,"Plate "+p.Number.ToString("00"),Cream,label);
            for(int i=0;i<3;i++)
            {
                int x=620+136*i;
                Box(x,80,128,44,Pine);
                Text(x+12,102,i==0?"L":i==1?"C":"R",Mint);
                Text(x+40,102,i==1?"Main":(i==0)==riceLeft?"Rice":"Egg",Cream,label);
            }
            string actual="Rice "+p.Rice+"    "+(p.Location>=Tray.Input?p.Main+" "+p.Stage:"");
            if(p.Confirming) Action("Backspace to cancel","Bell","Send plate "+p.Number);
            else if(p.Location==Tray.Output) Action(actual,"C","Walk to stove");
            else if(p.Location==Tray.Plating)
            {
                if(p.MainZone>=0) Action(actual,"Bell","Check plate "+p.Number);
                else Action(actual,"Click","Place "+item);
            }
            else Action(actual,"Click","Rice cooker");
            Box(604,434,432,40,Ink);
            Text(620,454,"1 Rice   2 Main   3 Egg     >  "+item,Cream);
        }

        bool Handling()
        {
            if(Current==null) return false;
            var p=Current;
            int id=(int)role;
            var op=KitchenHands.Use(p,screen.bodies,role);
            var pos=KitchenFloor.Position(screen.bodies,id);
            if(p.Owner==id)
            {
                string name=p.Location==Tray.Ingredient?"Raw "+p.Main:p.Location==Tray.Packed?"Sealed tray":"Cooked tray";
                string label=name+"  #"+p.Number;
                bool near=KitchenHands.Reach(pos,KitchenFloor.Counters[0]);
                if(near && p.Location==Tray.Ingredient) label+="   Backspace returns";
                else if(role==Station.Finish && p.Location==Tray.Transit && working) label+="   X discards";
                else if(KitchenHands.Closest(screen.bodies,id)>=0) label+="   B passes";
                if(op!=Transfer.None) Action(label,"E",KitchenHands.Label(op));
                else if(working) Action(label,"C","Walk with tray");
                else Action(label,"Walk",p.Location==Tray.Packed?"To stove input":p.Location==Tray.Transit?"To Finish":"To board");
                return true;
            }
            if(!working && op!=Transfer.None)
            {
                Action("Ticket "+p.Number+"   /   "+p.Location,"E",KitchenHands.Label(op));
                return true;
            }
            if(!working && p.Location==Tray.Bin && KitchenHands.Reach(pos,KitchenFloor.Counters[0]))
            {
                Action("At storage   /   C to work as Prep","1 / 2","Tapa or Tocino");
                return true;
            }
            return false;
        }

        void LiveLayout()
        {
            if(screen==null) { Welcome(); return; }
            if(role==Station.Cook)
            {
                if(hideCook) return;
                Box(0,0,1080,640,Ink);
                Text(64,64,"Cook     /     "+(Current==null?"Waiting":"Ticket "+Current.Number.ToString("00")),Sun,label);
                Text(820,64,TimeLeft(300-screen.seconds),Cream,label);
                Box(64,100,952,4,Blue); Box(64,108,952,2,Blue);
                Text(64,204,working?(pan==0?"Left pan":"Right pan"):"Walking",Cream,title);
                Text(64,284,"1 Left    2 Right    E Inspect    R Repeat call    Q Switch ticket",Mint,label);
                Text(64,348,working?"A / V   Heat      F   Flip      Space   Release":"Arrows   Walk      Home   Return to selected pan",Cream,label);
                Text(64,412,"C   "+(working?"Leave stove":"Work at stove")+"      Home   Recenter      P   Pause",Sun,label);
                Text(64,478,"G   Handle tray      B   Pass      "+(Current?.Owner==1?"Holding #"+Current.Number:""),Mint);
                Text(64,552,"H   Spoken help       /   Signals       F2   Hide controls",Mist);
            }
            else
            {
                LiveHeader();
                if(role==Station.Finish)
                {
                    for(int i=0;i<2;i++)
                    {
                        var p=screen.rail[i];
                        if(p==null || p.Location<Tray.Input || p.Location>Tray.Output) continue;
                        int y=152+40*p.Side;
                        Box(44,y,368,36,Ink);
                        Text(60,y+18,(p.Side==0?"Left":"Right")+"   #"+p.Number+"    "+p.Main+"   "+p.Stage,Mint);
                    }
                }
                if(!Handling())
                {
                    if(!working) Walk();
                    else if(Current==null) Action("Waiting for orders","C","Leave station");
                    else if(role==Station.Prep) PrepAction(Current);
                    else FinishAction(Current);
                }
                if(working && role==Station.Prep)
                {
                    Box(604,28,432,56,Ink);
                    Text(620,56,"Backspace   Remake       C   Leave",Mint);
                    if(Current?.Location==Tray.Bin)
                    {
                        Box(660,164,144,36,Ink); Text(732,182,"2   Tocino",Cream,body,true);
                        Box(836,164,144,36,Ink); Text(908,182,"1   Tapa",Cream,body,true);
                    }
                }
                foreach(var held in screen.rail)
                    if(held!=null && held.Owner==(int)role && held!=Current) notice="Carrying #"+held.Number+"    Q to switch";
                if(!string.IsNullOrEmpty(notice))
                {
                    Box(44,434,536,40,Ink);
                    Text(60,454,notice,Sun);
                }
            }
            if(!showHelp) return;
            Box(100,154,880,312,Ink);
            Box(100,154,880,4,Sun);
            Text(124,194,"Crew controls    /    Press slash to close",Sun,label);
            Text(124,240,"C   Work or walk     WASV or arrows   Move     Mouse   Look     L   Mark wait",Cream);
            Text(124,280,"3 Tapa   4 Tocino   5 One   6 Two   7 Soft   8 Firm   9 Repeat   0 Clear",Mint);
            Text(124,320,role==Station.Finish?"Shift + number   Gesture     Y / N   Nod or shake     Tab   Draw":"Number row   Tell teammate     Q   Switch ticket",Cream);
            Text(124,360,"E   Lift or place     B   Pass nearby     Finish   J / K   Left bell     U / I   Right bell",Mint);
            Text(124,400,"Cook   G Handle     Finish   X Discard   G Reuse   Delete Discard saved tray",Cream);
        }
    }
}
