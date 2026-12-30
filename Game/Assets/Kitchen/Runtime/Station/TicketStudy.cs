using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class TicketInk
    {
        // Fixed rehearsal. The labels below are public tray locations, never calls.
        static readonly string[] Words={"Tapa","Tocino","One","Two","Soft","Firm","Repeat?"};
        readonly string[] spoken={"",""},gestured={"",""};
        readonly int[] orders={1,6};
        public Station Seat { get; private set; }=Station.Finish;
        public int Slot { get; private set; }
        public int Side { get; private set; }
        public bool Visible { get; private set; }=true;
        readonly bool[] mirror={false,true};
        public bool Reversed => mirror[Slot];
        public bool Beef { get; private set; }
        public string Message => Seat==Station.Finish?spoken[Slot]:Seat==Station.Prep?gestured[Slot]:"";
        public string LeftZone => Seat!=Station.Finish?"":Reversed?"Egg":"Rice";
        public string RightZone => Seat!=Station.Finish?"":Reversed?"Rice":"Egg";
        public bool Confirming { get; private set; }
        bool help,sent;
        int rice,choice;
        public int Scoops => Slot==0?2:rice;
        public int Choice => choice;
        public bool Sent => sent;
        AudioSource voice;
        public StationPreview.View Angle => Seat==Station.Cook?StationPreview.View.Cook:
            Seat==Station.Prep?StationPreview.View.Prep:StationPreview.View.Finish;

        public void ChangeSeat(Station seat)
        {
            Silence();
            Seat=seat;
            help=Confirming=false;
            Visible=true;
        }

        public void Silence()
        {
            if(voice) voice.Stop();
        }

        void Play(string name)
        {
            if(Seat!=Station.Cook) return;
            if(!voice) voice=gameObject.AddComponent<AudioSource>();
            voice.clip=Resources.Load<AudioClip>("Voice/"+name);
            voice.Play();
        }

        public void InputKey(KeyCode key,bool shift=false)
        {
            if(key==KeyCode.Tab)
            {
                ChangeSeat((Station)(((int)Seat+1)%3));
                return;
            }
            if(key==KeyCode.H) { help=false; Visible=!Visible; return; }
            if(key==KeyCode.Slash) { Visible=true; help=!help; return; }
            if(help) return;
            if(key==KeyCode.Q)
            {
                Silence();
                Slot=1-Slot;
                Confirming=false;
                return;
            }
            int digit=key-KeyCode.Alpha0;
            if(digit==0 || digit>=3 && digit<=9)
            {
                string word=digit==0?"":Words[digit-3];
                if(Seat==Station.Cook) spoken[Slot]=word;
                if(Seat==Station.Finish && shift) gestured[Slot]=word;
                return;
            }
            switch(Seat)
            {
                case Station.Cook:
                    if(digit==1 || digit==2) { Side=digit-1; Play(Side==0?"panLeft":"panRight"); }
                    if(key==KeyCode.R) Play("dish"+orders[Slot]);
                    if(key==KeyCode.E) Play(Side==0?"Tapa":"Tocino");
                    break;
                case Station.Prep:
                    if(Slot==1 && (digit==1 || digit==2)) choice=digit;
                    if(Slot==1 && key==KeyCode.Backspace) choice=0;
                    break;
                case Station.Finish:
                    if(key==KeyCode.M) mirror[Slot]=!mirror[Slot];
                    if(key==KeyCode.T && Slot==0 && !sent) { Beef=!Beef; Confirming=false; }
                    if(Slot==1)
                    {
                        if(key==KeyCode.V) rice=Mathf.Min(2,rice+1);
                        if(key==KeyCode.A) rice=Mathf.Max(0,rice-1);
                        return;
                    }
                    if(key==KeyCode.Backspace) { sent=Confirming=false; return; }
                    if(key!=KeyCode.Return || sent) return;
                    if(Confirming) { sent=true; Confirming=false; }
                    else Confirming=true;
                    break;
            }
        }

        public void ReadKeys()
        {
            if(!Input.anyKeyDown) return;
            bool shift=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            foreach(var key in Keys)
                if(Input.GetKeyDown(key)) { InputKey(key,shift); return; }
        }
        static readonly KeyCode[] Keys={KeyCode.Tab,KeyCode.Q,KeyCode.H,KeyCode.Slash,
            KeyCode.Return,KeyCode.Backspace,KeyCode.M,KeyCode.T,KeyCode.V,KeyCode.A,
            KeyCode.E,KeyCode.R,KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4,
            KeyCode.Alpha5,KeyCode.Alpha6,KeyCode.Alpha7,KeyCode.Alpha8,KeyCode.Alpha9,KeyCode.Alpha0};
    }
}
