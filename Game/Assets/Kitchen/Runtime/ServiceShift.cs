using System;
using System.Collections.Generic;

namespace Kitchen.Cooking
{
    public sealed class ServiceShift
    {
        const long Hz = CookingPan.TicksPerSecond;
        const long LastCall = 240*Hz, Close = 300*Hz;
        readonly PlateSession[] slots = new PlateSession[2];
        readonly long[] next = {0,30*Hz};
        readonly Random random;
        readonly Queue<PlateSession> saved = new Queue<PlateSession>();
        long now;
        double remainder;
        int total;
        decimal prep, cook, finish, largest;
        public int Admitted { get; private set; }
        public int Served { get; private set; }
        public int Missed { get; private set; }
        public int Paid { get; private set; }
        public int Earnings { get; private set; }
        public int Best { get; private set; }
        public int BestId { get; private set; }
        public string Improvement { get; private set; } = "No deductions";
        public double Seconds => now/(double)Hz;
        public bool Closed => now==Close;
        public decimal Average => total/(decimal)Admitted;
        public decimal PrepAccuracy => Served==0 ? 0 : prep/Served;
        public decimal CookAccuracy => Served==0 ? 0 : cook/Served;
        public decimal FinishAccuracy => Served==0 ? 0 : finish/Served;
        public static bool MeetsGoal(int paid,int points,int admitted) =>
            paid>=4 && admitted>=paid && points>=75*admitted;
        public bool Cleared => Closed && MeetsGoal(Paid,total,Admitted);
        public PlateSession this[int slot] => slots[slot];
        public PlateSession Spare => saved.Count>0 ? saved.Peek() : null;
        public string Receipt { get; private set; } = "";
        public double ReceiptTime { get; private set; }
        public ServiceShift(int seed)
        {
            random = new Random(seed);
            Admit(0);
        }

        void Admit(int slot)
        {
            slots[slot] = new PlateSession(random.Next(8),random.Next(2)==0) {
                Shift=this, Number=++Admitted, Arrival=now, Deadline=Math.Min(now+120*Hz,Close)
            };
            next[slot] = Close;
        }

        internal void Sealed()
        {
            if (Admitted==1 && now<30*Hz) Admit(1);
        }

        public PlateSession Burner(int side)
        {
            foreach (var p in slots) if (p!=null && p.AtPan(side)) return p;
            return null;
        }

        public PlateSession Output(int side)
        {
            foreach (var p in slots) if (p!=null && p.Location==Tray.Output && p.Side==side) return p;
            return null;
        }

        public bool Reuse(Station who, PlateSession target)
        {
            if (who!=Station.Finish || Spare==null || target==null || target.Shift!=this || target.Location!=Tray.Bin) return false;
            target.Collect(saved.Dequeue());
            return true;
        }

        public bool DiscardSpare(Station who, bool confirmed)
        {
            if (who!=Station.Finish || Spare==null || !confirmed) return false;
            saved.Dequeue();
            return true;
        }

        public decimal Waiting(PlateSession p) => Math.Max(0,Math.Min(100,(120*Hz-now+p.Arrival)*100m/(60*Hz)));
        public double Remaining(PlateSession p) => (p.Deadline-now)/(double)Hz;

        // Resolve all clock boundaries before station input, including frames spanning several arrivals.
        public void Advance(double seconds, Action<int,string> signal=null)
        {
            if (Closed || seconds<=0) return;
            double exact = Math.Min(seconds,300)*Hz+remainder;
            long ticks = checked((long)Math.Round(exact));
            remainder = exact-ticks;
            long end = Math.Min(now+ticks,Close);
            while (now<end)
            {
                long until = end;
                for (int i=0;i<2;i++)
                    until = Math.Min(until,slots[i]?.Deadline ?? next[i]);
                foreach (var p in slots) p?.Advance((until-now)/(double)Hz,signal);
                now = until;
                for (int i=0;i<2;i++)
                {
                    var p=slots[i];
                    if (p!=null && now==p.Deadline)
                    {
                        if (p.Location==Tray.Output || p.Location==Tray.Transit || p.Location==Tray.Plating) saved.Enqueue(p);
                        p.Expire();
                        Missed++;
                        Loss(100,"Get ticket "+p.Number+" to the window before expiry");
                        Vacate(i,"#"+p.Number+" expired   /   0 pts");
                    }
                    if (slots[i]==null && now==next[i] && now<LastCall) Admit(i);
                }
            }
            if (Closed) saved.Clear();
        }

        void Vacate(int index,string result)
        {
            Receipt = result;
            ReceiptTime = Seconds;
            slots[index]=null;
            next[index] = now+10*Hz<LastCall ? now+10*Hz : Close;
        }

        void Loss(decimal points,string advice)
        {
            if (points<=largest) return;
            largest=points;
            Improvement=advice;
        }

        internal void Settle(PlateSession p)
        {
            int index=Array.IndexOf(slots,p);
            if (index<0 || !p.Done) throw new InvalidOperationException("Inactive ticket");
            Served++;
            if (p.Payment>0) Paid++;
            total+=p.Score;
            Earnings+=p.Payment;
            prep+=p.PrepPoints;
            cook+=p.CookPoints;
            finish+=p.LayoutPoints;
            if (BestId==0 || p.Score>Best) { Best=p.Score; BestId=p.Number; }
            Loss((100-p.OrderPoints)*.2m,"Check the main and rice count");
            Loss((100-p.PrepPoints)*.2m,"Follow the cuts and portion guide");
            Loss((100-p.CookPoints)*.25m,"Check the flip, egg and release timing");
            Loss((100-p.LayoutPoints)*.25m,"Check the placement reference");
            Loss((100-Waiting(p))*.1m,"Reduce customer waiting time");
            Vacate(index,"#"+p.Number+"   "+p.Score+" pts   +PHP "+p.Payment);
        }
    }
}
