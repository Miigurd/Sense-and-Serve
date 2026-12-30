using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        static string Clock(double remaining)
        {
            int n=Mathf.CeilToInt((float)remaining);
            return (n/60)+":"+(n%60).ToString("00");
        }

        void DrawRail()
        {
            Text(54,16,Clock(300-shift.Seconds)+"    /    PHP "+shift.Earnings+"    /    "+shift.Paid+" paid",18,mint,true);
            Text(54,43,shift.Seconds-shift.ReceiptTime<6 && shift.Receipt!="" ? shift.Receipt :
                shift.Seconds>=240 ? "LAST CALL   /   No new tickets" : "Q   Switch ticket      ESC   Menu",14,gold,true);
            for(int i=0;i<2;i++)
            {
                int x=54+492*i;
                var p=shift[i];
                Box(x,570,478,62,panel);
                if (p==null) { Text(x+18,589,"Open slot",16,dim); continue; }
                if (i==slot) Box(x,570,478,3,mint);
                if (i==0) Round(x+16,593,14,14,mint);
                else Box(x+16,593,14,14,gold);
                Text(x+42,576,"#"+p.Number+(i==slot?"   Q":"") ,16,i==slot?mint:dim,true);
                Text(x+42,602,((int)(shift.Seconds-p.Arrival/(double)CookingPan.TicksPerSecond))+"s in",13,dim);
                string status=p.Location.ToString();
                if (p.Location>=Tray.Input) status+=(p.Side==0?"  L":"  R");
                if (station!=Station.Cook && p.Location>=Tray.Input)
                    status+="   "+p.Main+"   "+p.StageLabel(station);
                Text(x+126,589,status,15,cream);
                Text(x+402,575,"LEFT",11,dim,true);
                Text(x+402,592,Clock(shift.Remaining(p)),20,shift.Remaining(p)<=20?gold:cream,true);
            }
        }

        void DrawResults()
        {
            Text(55,35,"BREAKFAST     /     SHIFT REPORT",18,mint,true);
            Text(55,85,shift.Cleared?"Shift cleared":"Goal missed",44,cream,true);
            Text(55,156,"Goal    4 paid plates and a 75 average, including missed tickets",20,dim);
            Box(55,216,970,130,panel);
            Text(79,231,"EARNED",16,mint,true);
            Text(79,271,"PHP "+shift.Earnings,31,cream,true);
            Text(355,231,"PAID  /  ADMITTED",16,mint,true);
            Text(355,271,shift.Paid+" / "+shift.Admitted,31,cream,true);
            Text(625,231,"AVERAGE",16,mint,true);
            Text(625,271,shift.Average.ToString("0.0"),31,cream,true);
            Text(815,231,"MISSED",16,mint,true);
            Text(815,271,shift.Missed.ToString(),31,cream,true);
            Text(55,368,shift.Served==0?"No plates submitted":
                $"Best   #{shift.BestId}   {shift.Best} pts      /      Prep  {shift.PrepAccuracy:0.#}     Cook  {shift.CookAccuracy:0.#}     Finish  {shift.FinishAccuracy:0.#}",21,mint,true);
            Text(55,412,"Station averages use submitted plates only.",17,dim);
            Text(55,467,shift.Improvement,24,gold,true);
            Text(55,565,"N   New shift        ESC   Menu",21,cream,true);
        }
    }
}
