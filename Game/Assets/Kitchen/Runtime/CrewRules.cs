using System;

namespace Kitchen.Cooking
{
    // The remote players receive a projection, never the shift, pan model or order.
    [Serializable]
    public sealed class SeatPlate
    {
        public int Number, Side, Cuts, Portion, Rice, RiceZone, MainZone, EggZone, Waited;
        public int Owner,Bay;
        public double Remaining;
        public Heat Power;
        public float Browning;
        public MainDish Main;
        public Tray Location;
        public bool Confirming, Turned;
        public string Placement, Stage;
        public int Guide => 25*(Cuts+1);
        public int Target => Main==MainDish.Tapa?100:120;

        public SeatPlate(PlateSession p, Station who)
        {
            Number=p.Number;
            Owner=p.Owner;
            Bay=p.Bay;
            Side=p.Side;
            Main=p.Main;
            Location=p.Location;
            Stage=p.StageLabel(who);
            if(who!=Station.Cook) { Power=p.Power; Turned=p.Flipped; }
            if (p.Shift!=null)
            {
                Remaining=p.Shift.Remaining(p);
                Waited=(int)(p.Shift.Seconds-p.Arrival/(double)CookingPan.TicksPerSecond);
            }
            if (who==Station.Prep) { Cuts=p.Cuts; Portion=p.Portion; }
            if (who==Station.Finish)
            {
                if (p.AudioPan!=null) Browning=Math.Min(1,(float)p.AudioPan.Units/(2*p.AudioPan.FlipTarget+6));
                Placement=p.Layout(who);
                Rice=p.Rice;
                RiceZone=p.RiceZone;
                MainZone=p.MainZone;
                EggZone=p.EggZone;
                Confirming=p.Confirming;
            }
        }
    }

    [Serializable]
    public sealed class CrewFrame
    {
        public SeatPlate[] rail;
        public float[] bodies;
        public string[] messages;
        public int[] sketch;
        public double seconds;
        public int gesture, gestureTicket, bell;
        public double gestureStart, bellStart;
        public int savedNumber;
        public int ack, round, paid, earnings, missed, admitted, served, best, bestId;
        public float average, prep, cook, finish;
        public bool closed, cleared, paused, connected;
        public string receipt, spare, advice, message, status;
    }

    public static class CrewRules
    {
        public static CrewFrame View(ServiceShift s,Station who)
        {
            var frame=new CrewFrame {rail=new SeatPlate[2]};
            if (s==null) return frame;
            for (int i=0;i<2;i++)
                if (s[i]!=null) frame.rail[i]=new SeatPlate(s[i],who);
            frame.seconds=s.Seconds;
            frame.earnings=s.Earnings;
            frame.paid=s.Paid;
            frame.closed=s.Closed;
            if (s.Seconds-s.ReceiptTime<6) frame.receipt=s.Receipt;
            if (who==Station.Finish && s.Spare!=null) { frame.spare=s.Spare.Main.ToString(); frame.savedNumber=s.Spare.Number; }
            if (s.Closed)
            {
                frame.admitted=s.Admitted;
                frame.served=s.Served;
                frame.missed=s.Missed;
                frame.average=(float)s.Average;
                frame.cleared=s.Cleared;
                frame.best=s.Best;
                frame.bestId=s.BestId;
                frame.prep=(float)s.PrepAccuracy;
                frame.cook=(float)s.CookAccuracy;
                frame.finish=(float)s.FinishAccuracy;
                frame.advice=s.Improvement;
            }
            return frame;
        }

        public static PlateSession Find(ServiceShift s,int id)
        {
            if (s==null || s.Closed) return null;
            for(int i=0;i<2;i++) if (s[i]?.Number==id) return s[i];
            return null;
        }

        // Only the host applies actions. The connection supplies the role and the clock.
        public static bool Apply(ServiceShift s,Station who,int id,string verb,int value)
        {
            var p=Find(s,id);
            if (p==null) return false;
            if (who==Station.Prep)
            {
                switch(verb)
                {
                    case "bin": return p.Choose(who,(MainDish)value);
                    case "cut": return p.Slice(who,value);
                    case "fill": return p.Measure(who,value);
                    case "egg": return p.AddEgg(who);
                    case "seal": return p.Seal(who,value);
                    case "reopen": return p.Remake(who);
                }
            }
            if (who!=Station.Finish) return false;
            switch(verb)
            {
                case "take": return p.Take(who);
                case "return": return p.Return(who);
                case "scoop": return p.Scoop(who,value);
                case "place": return value>=0 && value<9 && p.Place(who,(Food)(value/3),value%3);
                case "reuse": return s.Reuse(who,p);
                case "discard": return p.Remake(who,true);
                case "discardSaved": return s.Spare?.Number==value && s.DiscardSpare(who,true);
                case "confirm":
                    if (p.Confirming) return false;
                    p.Send(who);
                    return p.Confirming;
                case "send": return p.Confirming && p.Send(who);
                case "cancel": p.CancelSend(who); return true;
                default: return false;
            }
        }
    }
}
