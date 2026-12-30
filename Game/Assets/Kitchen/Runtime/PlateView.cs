using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        static void Round(float x,float y,float w,float h,Color color)
        {
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,h/2);
        }

        static readonly Color ink = new Color32(14,27,32,255);
        static readonly Color wood = new Color32(154,93,58,255);
        static readonly Color pork = new Color32(204,84,62,255);

        static string Zone(int slot) => slot<0 ? "missing" : slot==0 ? "left" : slot==1 ? "center" : "right";

        void DrawStation()
        {
            if (shift!=null)
            {
                if (shift.Closed) { DrawResults(); return; }
                DrawRail();
                if (plate==null)
                {
                    Text(55,221,pausedPlate?"Paused":shift.Seconds>=230?"Last call complete":"Waiting for orders",36,cream,true);
                    Text(55,305,"P   Pause or resume      ESC   Menu",20,dim);
                    return;
                }
            }
            else Text(54,26,"BREAKFAST    /    01",18,mint,true);
            if (plate.Done)
            {
                Text(55,86,"Requested     "+plate.Reveal,32,cream,true);
                Text(55,145,"Served    "+plate.Main+"    /    "+(plate.RiceZone<0?0:plate.Rice)+" rice    /    "+
                    (plate.EggZone<0?"No egg":plate.StageLabel(station)+" egg"),22,gold);
                Text(54,202,plate.Score+" / 100      PHP "+plate.Payment,42,mint,true);
                Text(55,293,$"Order   {plate.OrderPoints}      Prep   {plate.PrepPoints:0.#}      Cook   {plate.CookPoints:0.#}      Placement   {plate.LayoutPoints}",23,cream);
                Text(55,350,"Target    "+plate.Layout(station),19,dim);
                Text(55,401,"Placed     Rice "+Zone(plate.RiceZone)+"    /    Main "+Zone(plate.MainZone)+"    /    Egg "+Zone(plate.EggZone),19,dim);
                Text(55,459,"Untimed practice includes all 10 waiting points.",18,dim);
                Text(55,546,"N    Next plate         ESC    Menu",22,gold,true);
                return;
            }
            for (int i=0;i<3;i++)
                Text(386+i*167,26,"F"+(i+1)+"   "+(Station)i,18,station==(Station)i?gold:dim,true);
            Text(900,26,"P   Pause",17,dim);
            Box(55,68,970,2,panel);
            if (pausedPlate)
            {
                Text(55,225,"Plate paused",42,cream,true);
                Text(55,300,"P   Resume       ESC   Menu",24,mint);
                return;
            }
            if (station == Station.Cook)
            {
                Text(55,164,"Listen to the stove",42,cream,true);
                Text(55,253,"1 / 2    Select pan       E    Inspect       R    Replay       H    Help",23,mint);
                Text(55,316,"A / V    Heat       F    Flip       SPACE    Release",24,gold,true);
                Text(55,412,"F1   Prepare the tray        F3   Assemble the plate",21,dim);
            }
            else
            {
                if (station==Station.Prep) DrawPrep(); else DrawFinish();
                Text(55,535,plate.Confirming ? "Send ticket "+plate.Number+"?    ENTER   Confirm      BACKSPACE   Cancel" : hint,19,gold,true);
            }
            if (shift!=null) return;
            Box(55,572,970,2,panel);
            string status = station==Station.Cook ? "COOK    /    PRIVATE HEADSET" :
                "01    /    "+plate.Location+(plate.Side<0?"":plate.Side==0?"     LEFT":"     RIGHT")+
                (plate.Location>=Tray.Input?"     "+plate.Main+"     "+plate.StageLabel(station):"");
            Text(55,588,status,18,mint,true);
            Text(900,588,"ESC   Menu",16,dim);
        }

        void DrawPrep()
        {
            var plate=crew ? Seat : new SeatPlate(this.plate,Station.Prep);
            Text(55,91,"Prep   /   "+(plate.Location==Tray.Bin?"Choose a main":plate.Main.ToString()),34,cream,true);
            Text(55,151,"Three cuts        Tapa   100 units        Tocino   120 units        One egg",20,mint);
            Box(55,209,970,212,panel);
            if (plate.Location==Tray.Bin)
            {
                for (int i=0;i<2;i++)
                {
                    int x=100+i*480;
                    for (int j=0;j<5;j++) Round(x+j*61,248+j%2*10,85,62,i==0?wood:pork);
                    Text(x,344,i==0?"1   Beef tapa":"2   Pork tocino",25,cream,true);
                }
            }
            else if (plate.Location==Tray.Cutting)
            {
                Round(100,274,880,85,plate.Main==MainDish.Tapa?wood:pork);
                for (int i=1;i<=3;i++)
                    Box(100+220*i,245,4,136,i<=plate.Cuts?ink:i==plate.Cuts+1?gold:dim);
                Box(100+880*knife,225,3,175,cream);
            }
            else if (plate.Location==Tray.Measuring)
            {
                Text(100,244,fill+" / "+plate.Target+" units",27,cream,true);
                Box(100,323,880,35,ink);
                Box(100,323,880*fill/160f,35,mint);
                Box(100+880*plate.Target/160f,303,5,75,gold);
            }
            else
            {
                Text(100,255,plate.Main+"     /     "+plate.Portion+" units",30,cream,true);
                Text(100,324,plate.Location==Tray.EggCup?"Egg cup empty":"Egg added     /     "+plate.Location,21,mint);
            }
            string step;
            switch (plate.Location)
            {
                case Tray.Bin: step="Choose the bin requested by your team."; break;
                case Tray.Cutting: step="Move the knife to the gold guide. Click to slice.     "+plate.Cuts+" / 3"; break;
                case Tray.Measuring: step="Hold E to fill. Release at the gold mark."; break;
                case Tray.EggCup: step="E    Add egg"; break;
                case Tray.Ready: step="Seal and load       1   Left pan       2   Right pan"; break;
                default: step=crew ? "Tray handed off. Q   Switch ticket" : "F2   Cook at the stove        F3   Prepare the plate"; break;
            }
            Text(55,446,step,23,cream,true);
            if (plate.Location>=Tray.Cutting && plate.Location<=Tray.Input)
                Text(55,491,"BACKSPACE    Return raw ingredients and start again",18,dim);
        }

        void DrawFinish()
        {
            var plate=crew ? Seat : new SeatPlate(this.plate,Station.Finish);
            string saved=crew ? frame.spare : shift?.Spare?.Main.ToString();
            Text(55,93,"Finish    /    Plate "+plate.Number,30,cream,true);
            Text(55,148,plate.Placement,21,mint,true);
            Text(654,100,"Scoops    "+plate.Rice+" / 2",21,gold,true);
            Text(654,147,"Selected    "+selected,20,cream);
            Round(238,193,604,230,dim);
            Round(248,202,584,212,cream);
            for (int i=0;i<3;i++)
            {
                int x=352+i*188;
                Round(x-75,233,150,150,new Color32(224,217,192,255));
                if (plate.RiceZone==i)
                    for(int j=0;j<plate.Rice;j++) Round(x-54+j*42,278,72,63,Color.white);
                if (plate.MainZone==i)
                    for(int j=0;j<3;j++) Round(x-54+j*6,245+j*24,97,22,plate.Main==MainDish.Tapa?wood:pork);
                if (plate.EggZone==i)
                {
                    Round(x-48,315,95,55,Color.white);
                    Round(x-17,323,35,35,new Color32(240,156,30,255));
                }
            }
            if (!string.IsNullOrEmpty(saved)) Text(55,195,"Saved tray",16,mint,true);
            if (!string.IsNullOrEmpty(saved))
            {
                Text(55,232,saved,20,cream,true);
                Text(55,275,"G   Reuse",17,mint);
                Text(55,307,"Del   Discard",16,dim);
            }
            Text(55,446,"A / V   Rice − / +       E   Take or return tray       X   Discard at output",19,cream,true);
            Text(55,489,"1   Rice      2   Main      3   Egg      Click a zone to place      ENTER   Send",19,dim);
        }
    }
}
