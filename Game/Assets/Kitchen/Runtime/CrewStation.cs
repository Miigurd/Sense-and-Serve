using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        bool markingWait,mouseFill;
        int fillTicket;
        int spareToDiscard;

        void ResetStationInput()
        {
            charging=discard=discardSaved=false;
            fill=0;
            selected=Food.Rice;
            hint="";
        }

        void SendSeat(string verb,int value=0)
        {
            string line=frame.round+" "+(Seat?.Number??0)+" "+verb+" "+value;
            if(!online) { server.Send(line); return; }
            int sequence=room.Submit(line);
            if(verb=="move") prediction.Drive(sequence,value,Time.unscaledTimeAsDouble);
        }

        void RelayKeys()
        {
            for (int i=0;i<=7;i++)
            {
                if (!Key(i==7?KeyCode.Alpha0:KeyCode.Alpha3+i)) continue;
                if (Host) Message(station,plate.Number,i);
                else SendSeat("note",i);
            }
        }

        static Transfer Give(float[] state,Station who)
        {
            int to=KitchenHands.Closest(state,(int)who);
            return to<0?Transfer.None:Transfer.GivePrep+to;
        }

        void Carry(Transfer action) => SendSeat("carry",(int)action);

        void RemoteInput(double dt)
        {
            bool marking=Held(KeyCode.L);
            if (marking!=markingWait) { SendSeat("wait",marking?1:0); markingWait=marking; }
            if (SketchOpen)
            {
                charging=false;
                if (station==Station.Finish) DrawInput();
                return;
            }
            lastPoint=-1;
            if (Seat==null) return;
            if (TicketChange && frame.rail[1-slot]!=null)
            {
                if (station==Station.Finish) SendSeat("cancel");
                slot=1-slot;
                ResetStationInput();
                return;
            }
            bool gestures=station==Station.Finish && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if (station==Station.Prep || gestures) RelayKeys();
            bool one=Key(KeyCode.Alpha1),two=Key(KeyCode.Alpha2);
            bool working=frame.bodies[4*(int)station+3]>0;
            if(!discard && !discardSaved)
            {
                if(Key(KeyCode.B)) { Carry(Give(frame.bodies,station)); return; }
                if(Seat.Location==Tray.Bin && (one || two) && (!working || station==Station.Prep))
                {
                    Carry(two?Transfer.Pork:Transfer.Beef);
                    return;
                }
                if(Key(KeyCode.Backspace) && Seat.Location==Tray.Ingredient && Seat.Owner==(int)station)
                { Carry(Transfer.Stock); return; }
                if(Key(KeyCode.Backspace) && station==Station.Prep)
                { charging=false; Carry(Transfer.Change); return; }
                if(Key(KeyCode.E))
                {
                    var op=KitchenHands.Use(Seat,frame.bodies,station);
                    if(op!=Transfer.None)
                    {
                        Carry(op);
                        if(op==Transfer.Plate) selected=Food.Main;
                        return;
                    }
                }
            }
            if(!working)
            {
                if(station==Station.Finish) FinishSignals();
                return;
            }
            if(kitchen==null || !kitchen.hud.working) return;
            var hit=new WorkSurface(kitchen.camera,kitchen.camera.ScreenToViewportPoint(Input.mousePosition),slot);
            if (station==Station.Prep)
            {
                switch(Seat.Location)
                {
                    case Tray.Bin:
                        if(Clicked && hit.Bin!=Transfer.None) Carry(hit.Bin);
                        break;
                    case Tray.Ingredient:
                        if(Clicked && hit.OnBoard && Seat.Owner==0) Carry(Transfer.Board);
                        break;
                    case Tray.Cutting:
                        fill=0;
                        knife=hit.Cut;
                        if(knife>=0 && (Key(KeyCode.E) || Clicked))
                            SendSeat("cut",Mathf.RoundToInt(100*knife));
                        break;
                    case Tray.Measuring:
                        bool start=Key(KeyCode.E) || Clicked && hit.OnBoard;
                        bool completing=charging && start;
                        if(start && !charging)
                        {
                            mouseFill=Clicked && hit.OnBoard;
                            charging=true;
                            fillTicket=Seat.Number;
                            charge=0;
                        }
                        if(charging && fillTicket==Seat.Number)
                        {
                            charge+=(float)dt;
                            fill=WorkSurface.Portion(charge);
                            if(Controls.toggleScale ? completing :
                                !(mouseFill?Input.GetMouseButton(0):Held(KeyCode.E)))
                            {
                                charging=false;
                                SendSeat("fill",fill);
                            }
                        }
                        break;
                    case Tray.EggCup:
                        if(Key(KeyCode.E) || Clicked && hit.Cup) SendSeat("egg");
                        break;
                    case Tray.Ready:
                        if(Clicked && hit.TrayTop) Carry(Transfer.Pack);
                        break;
                }
                return;
            }
            FinishSignals();
            if (Key(KeyCode.Backspace))
            {
                discard=discardSaved=false;
                SendSeat("cancel");
                return;
            }
            if (!discard && Key(KeyCode.Delete) && frame.savedNumber>0)
            {
                if (discardSaved) SendSeat("discardSaved",spareToDiscard);
                spareToDiscard=frame.savedNumber;
                discardSaved=!discardSaved;
                return;
            }
            if (!discardSaved && Key(KeyCode.X) && Seat.Location==Tray.Transit && Seat.Owner==(int)station)
            {
                if (discard) Carry(Transfer.Discard);
                discard=!discard;
                return;
            }
            if (discard || discardSaved) return;
            if (Key(KeyCode.G)) SendSeat("reuse");
            if (one) selected=Food.Rice;
            if (two) selected=Food.Main;
            if (!gestures && Key(KeyCode.Alpha3)) selected=Food.Egg;
            bool rice=hit.Cooker || hit.Paddle;
            bool add=Key(KeyCode.V) || rice && Clicked;
            if(add || Key(KeyCode.A) || rice && Input.GetMouseButtonDown(1))
            {
                selected=Food.Rice;
                SendSeat("scoop",add?1:-1);
            }
            else if(Clicked && hit.Zone>=0)
                SendSeat("place",3*(int)selected+hit.Zone);
            else if(Clicked && Seat.Location==Tray.Plating && hit.Ingredient>=0)
                selected=(Food)hit.Ingredient;
            if (Key(KeyCode.Return) || Clicked && hit.Bell) SendSeat(Seat.Confirming?"send":"confirm");
        }
        void FinishSignals()
        {
            if(!testing && Input.GetMouseButtonDown(1) && frame.bodies[11]==0 &&
                frame.rail[0]?.Owner!=2 && frame.rail[1]?.Owner!=2)
            {
                int target=ServiceStage.PointTarget(frame.bodies,kitchen.yaw);
                if(target>=0) SendSeat("point",target);
            }
            if (Key(KeyCode.Y)) SendSeat("note",8);
            if (Key(KeyCode.N)) SendSeat("note",9);
            if (Key(KeyCode.J)) SendSeat("bell",0);
            if (Key(KeyCode.K)) SendSeat("bell",1);
            if (Key(KeyCode.U)) SendSeat("bell",2);
            if (Key(KeyCode.I)) SendSeat("bell",3);
        }
    }
}
