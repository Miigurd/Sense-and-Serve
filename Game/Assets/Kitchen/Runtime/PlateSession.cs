using System;

namespace Kitchen.Cooking
{
    public enum Station { Prep, Cook, Finish }
    public enum Tray { Bin, Ingredient, Cutting, Measuring, EggCup, Ready, Packed, Input, Heating, Output, Transit, Plating, Sent, Expired }
    public enum Food { Rice, Main, Egg }

    // One ticket owns one batch. Location is the single source of truth for custody.
    public sealed class PlateSession
    {
        internal ServiceShift Shift { get; set; }
        internal long Arrival, Deadline;
        public int Number { get; internal set; } = 1;
        readonly int order;
        readonly bool riceLeft;
        CookingPan pan;
        decimal cutError;
        double fraction;
        int cursor;
        public Tray Location { get; private set; }
        public int Owner { get; private set; } = -1;
        public int Bay { get; private set; } = -1;

        // Physical service keeps custody on the ticket itself, including during a pause.
        internal void MoveTo(Tray next,int owner=-1,int bay=-1)
        {
            Location=next;
            Owner=owner;
            Bay=bay;
            Confirming=false;
            if(next==Tray.Packed) { pan=null; Side=-1; }
            if(next==Tray.Transit) MainZone=EggZone=-1;
        }
        internal void PickIngredient(MainDish meat,Station seat)
        {
            Main=meat;
            MoveTo(Tray.Ingredient,(int)seat);
        }
        internal void LoadPan(int side)
        {
            Side=side;
            pan=new CookingPan(Main,(Egg)(order%2));
            MoveTo(Tray.Input);
        }
        public MainDish Main { get; private set; }
        public int Cuts { get; private set; }
        public int Portion { get; private set; }
        public int Target => Main == MainDish.Tapa ? 100 : 120;
        public int Side { get; private set; } = -1;
        public int Rice { get; private set; }
        // -1 unplaced, 0 left, 1 middle, 2 right
        public int RiceZone { get; private set; } = -1;
        public int MainZone { get; private set; } = -1;
        public int EggZone { get; private set; } = -1;
        public bool Confirming { get; private set; }
        public bool Done => Location == Tray.Sent;
        public int Score { get; private set; }
        public int Payment { get; private set; }
        public decimal PrepPoints { get; private set; }
        public decimal CookPoints { get; private set; }
        public int OrderPoints { get; private set; }
        public int LayoutPoints { get; private set; }
        public int Guide => 25 * (Cuts+1);
        public Heat Power => pan == null ? Heat.Off : pan.Power;
        public bool Flipped => pan != null && pan.FlipAt.HasValue;
        internal CookingPan AudioPan => pan;
        public string Call(Station who) => who == Station.Cook && Location<Tray.Sent ? (Shift==null?"meal":"dish")+order : null;
        public string Layout(Station who) => who == Station.Finish || Done ?
            (riceLeft ? "Rice left    /    Main center    /    Egg right" : "Egg left    /    Main center    /    Rice right") : null;
        public string StageLabel(Station who) => pan != null && who != Station.Cook ? pan.Doneness.ToString() : null;
        public string Reveal => Done ? ((MainDish)(order/4))+"   /   "+(1+(order/2)%2)+" rice   /   "+(Egg)(order%2)+" egg" : null;

        public PlateSession(int combination, bool left)
        {
            if (combination < 0 || combination >= 8) throw new ArgumentOutOfRangeException(nameof(combination));
            order = combination;
            riceLeft = left;
        }

        public bool Choose(Station who, MainDish main)
        {
            if (who != Station.Prep || Location != Tray.Bin || (uint)main>1) return false;
            Main = main;
            Location = Tray.Cutting;
            return true;
        }

        public bool Slice(Station who, int position)
        {
            if (who != Station.Prep || Location != Tray.Cutting || position<0 || position>100) return false;
            cutError += Math.Abs(position-Guide);
            if (++Cuts == 3) Location = Tray.Measuring;
            return true;
        }

        public bool Measure(Station who, int amount)
        {
            if (who != Station.Prep || Location != Tray.Measuring || amount<1 || amount>160) return false;
            Portion = amount;
            Location = Tray.EggCup;
            return true;
        }

        public bool AddEgg(Station who)
        {
            if (who != Station.Prep || Location != Tray.EggCup) return false;
            Location = Tray.Ready;
            return true;
        }

        public bool Seal(Station who, int side)
        {
            if (who != Station.Prep || Location != Tray.Ready || (uint)side>1) return false;
            if (Shift?.Burner(side)!=null) return false;
            LoadPan(side);
            Shift?.Sealed();
            return true;
        }

        public bool Remake(Station who, bool confirm = false)
        {
            bool cooked = Location == Tray.Output;
            if (cooked ? who != Station.Finish || !confirm :
                who != Station.Prep || Location < Tray.Cutting || Location > Tray.Input) return false;
            Cuts = Portion = cursor = 0;
            cutError = 0;
            fraction = 0;
            pan = null;
            Side = -1;
            MoveTo(Tray.Bin);
            return true;
        }

        public bool AtPan(int side) => Side==side && (Location == Tray.Input || Location == Tray.Heating);
        public bool HeatStep(Station who, int side, int step)
        {
            if (who!=Station.Cook || !AtPan(side) || (step!=1 && step!=-1)) return false;
            int heat = Math.Max(0,Math.Min(3,(int)Power+step));
            pan.SetHeat((Heat)heat);
            if (heat>0) Location = Tray.Heating;
            return true;
        }

        public void Advance(double seconds, Action<int,string> signal)
        {
            if (Location!=Tray.Heating) return;
            double exact = seconds*CookingPan.TicksPerSecond+fraction;
            long ticks = checked((long)Math.Round(exact));
            fraction = exact-ticks;
            pan.Advance(ticks);
            while (cursor<pan.Events.Count)
            {
                Cue cue = pan.Events[cursor++].Id;
                if (cue==Cue.FlipDue || cue==Cue.Soft || cue==Cue.Firm) signal?.Invoke(Side,cue.ToString());
            }
        }

        public bool Flip(Station who,int side) => who==Station.Cook && Location==Tray.Heating && side==Side && pan.TryFlip();
        public bool Release(Station who,int side)
        {
            if (who!=Station.Cook || Location!=Tray.Heating || side!=Side || !pan.TryRelease(Shift?.Output(side)!=null)) return false;
            Location = Tray.Output;
            return true;
        }

        public bool Take(Station who)
        {
            if (who!=Station.Finish || Location!=Tray.Output) return false;
            Location = Tray.Plating;
            return true;
        }

        public bool Return(Station who)
        {
            if (who!=Station.Finish || Location!=Tray.Plating || Shift?.Output(Side)!=null) return false;
            MainZone = EggZone = -1;
            Confirming = false;
            Location = Tray.Output;
            return true;
        }

        public bool Scoop(Station who,int delta)
        {
            if (who!=Station.Finish || Location>=Tray.Sent || (delta!=1 && delta!=-1) || Rice+delta<0 || Rice+delta>2) return false;
            Rice += delta;
            if (Rice==0) RiceZone = -1;
            Confirming = false;
            return true;
        }

        public bool Place(Station who,Food item,int zone)
        {
            if (who!=Station.Finish || Location>=Tray.Sent || (uint)zone>2 || (uint)item>2 ||
                (item==Food.Rice ? Rice==0 : Location!=Tray.Plating)) return false;
            if (item==Food.Rice) RiceZone = zone;
            if (item==Food.Main) MainZone = zone;
            if (item==Food.Egg) EggZone = zone;
            Confirming = false;
            return true;
        }

        internal void Expire()
        {
            MoveTo(Tray.Expired);
            Rice=0;
            RiceZone=MainZone=EggZone=-1;
            Confirming=false;
            if (pan!=null && !pan.Released) pan.SetHeat(Heat.Off);
        }

        internal void Collect(PlateSession source)
        {
            Main=source.Main;
            Portion=source.Portion;
            cutError=source.cutError;
            Cuts=source.Cuts;
            Side=source.Side;
            pan=source.pan;
            source.pan=null;
            Location=Tray.Plating;
        }

        public void CancelSend(Station who)
        {
            if (who==Station.Finish) Confirming = false;
        }

        public bool Send(Station who)
        {
            if (who!=Station.Finish || Location!=Tray.Plating || MainZone<0) return false;
            if (!Confirming) { Confirming = true; return false; }
            Confirming = false;
            Location = Tray.Sent;
            OrderPoints = ((int)Main==order/4 ? 60 : 0) + (RiceZone>=0 && Rice==1+(order/2)%2 ? 40 : 0);
            PrepPoints = (Math.Max(0,100-5*cutError/3)+Math.Max(0,100-200m*Math.Abs(Portion-Target)/Target))/2;
            CookPoints = pan.ScoreFor((Egg)(order%2),EggZone>=0);
            LayoutPoints = (RiceZone==(riceLeft?0:2)?40:0)+(EggZone==(riceLeft?2:0)?40:0)+(MainZone==1?20:0);
            decimal waiting=Shift?.Waiting(this) ?? 100m;
            Score = (int)Math.Round(.2m*(OrderPoints+PrepPoints)+.25m*(CookPoints+LayoutPoints)+.1m*waiting,MidpointRounding.AwayFromZero);
            Payment = Score<40 ? 0 : Score<60 ? 100 : Score<70 ? 110 : Score<80 ? 120 : Score<90 ? 125 : Score<100 ? 130 : 140;
            Shift?.Settle(this);
            return true;
        }
    }
}
