using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        CrewBindings bindings;
        CrewBindings Controls => bindings??(bindings=new CrewBindings(true));
        enum Panel { Closed, Session, Bindings, Leave }
        Panel options;
        bool signals,sketching,talking,ignoreActions,blockSketch,blockTalk;
        KeyCode signalKey;
        int wheelIndex=-1,wheelTicket,listenKey=-1,bindPage;
        string bindingHint="";
        CrewTarget target;
        static readonly KeyCode[] CandidateKeys=System.Array.FindAll(
            (KeyCode[])System.Enum.GetValues(typeof(KeyCode)),CrewBindings.Allowed);
        bool Modal => options!=Panel.Closed || signals || ignoreActions;
        bool SketchOpen => !Host && sketching && !Modal && !helpOpen;
        bool Held(KeyCode key) => !Modal && Input.GetKey(Controls[key]);
        bool TicketChange => Key(KeyCode.Q) || !testing && !crewCheck && !Modal &&
            !charging && !SketchOpen && !helpOpen && Input.mouseScrollDelta.y!=0;
        static float MenuScale => Mathf.Min(Screen.width/1080f,Screen.height/640f);
        static Vector2 MenuMouse => new Vector2(540,320)+
            new Vector2(Input.mousePosition.x-Screen.width*.5f,Screen.height*.5f-Input.mousePosition.y)/MenuScale;

        void ClearTransient()
        {
            CancelTouch();
            signals=sketching=talking=charging=false;
            blockTalk=blockSketch=true;
            fill=0;
            wheelIndex=lastPoint=-1;
            target=default;
        }

        bool ToggleInput(KeyCode key,bool toggle,bool previous)
        {
            var physical=Controls[key];
            return toggle ? previous^Input.GetKeyDown(physical) : Input.GetKey(physical);
        }

        void SharedInput()
        {
            ignoreActions=false;
            target=default;
            if(testing || crewCheck) return;
            if(lobby)
            {
                ClearTransient();
                options=Panel.Closed;
                listenKey=-1;
                return;
            }
            bool esc=Input.GetKeyDown(KeyCode.Escape);
            if(!Application.isFocused)
            {
                ClearTransient();
                ignoreActions=true;
                return;
            }
            if(!Serving) ClearTransient();
            if(options!=Panel.Closed)
            {
                ignoreActions=true;
                MenuInput(esc);
                return;
            }
            if(esc || Serving && Input.GetMouseButtonDown(1))
            {
                if(stoveHand.Captured || signals || sketching || helpOpen || charging || discard || discardSaved || !Host && Seat?.Confirming==true)
                {
                    if(Serving && !Host && Seat?.Confirming==true && !signals && !sketching && !helpOpen)
                        SendSeat("cancel");
                    helpOpen=discard=discardSaved=false;
                    ClearTransient();
                    ignoreActions=true;
                    return;
                }
                if(esc)
                {
                    ClearTransient();
                    options=Panel.Session;
                    ignoreActions=true;
                    return;
                }
            }
            if(!Serving || helpOpen) return;
            if(signals && !Controls.toggleSignals && !Input.GetKey(signalKey) && !Input.GetKeyUp(signalKey))
            {
                signals=false;
                return;
            }
            if(signals || !sketching && (Input.GetKeyDown(Controls[KeyCode.M]) || Input.GetKeyDown(KeyCode.Mouse2)))
            {
                SignalInput();
                return;
            }
            if(!Input.GetKey(Controls[KeyCode.Tab])) blockSketch=false;
            if(!Input.GetKey(Controls[KeyCode.T])) blockTalk=false;
            if(!Host && !blockSketch) sketching=ToggleInput(KeyCode.Tab,Controls.toggleSketch,sketching);
            if(online && station!=Station.Finish && !blockTalk)
                talking=ToggleInput(KeyCode.T,Controls.toggleTalk,talking);
        }

        void SignalInput()
        {
            int ticket=Host?plate?.Number??0:Seat?.Number??0;
            bool opening=!signals;
            if(opening)
            {
                ClearTransient();
                signalKey=Input.GetKeyDown(KeyCode.Mouse2)?KeyCode.Mouse2:Controls[KeyCode.M];
                wheelTicket=ticket;
                signals=true;
            }
            ignoreActions=true;
            if(ticket==0 || ticket!=wheelTicket) { signals=false; return; }
            int n=SignalWheel.Count(station);
            int previous=wheelIndex;
            if(Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow))
                wheelIndex=(wheelIndex+1)%n;
            else if(Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow))
                wheelIndex=wheelIndex<=0?n-1:wheelIndex-1;
            else if(!opening && (Input.GetAxisRaw("Mouse X")!=0 || Input.GetAxisRaw("Mouse Y")!=0 || Input.GetMouseButtonDown(0)))
                wheelIndex=SignalWheel.Pick(MenuMouse,n);
            if(Host && previous!=wheelIndex && wheelIndex>=0)
                sound.Feedback(wheelIndex==7?"empty":words[wheelIndex]);
            if(opening) return;
            bool finish=Controls.toggleSignals?Input.GetKeyDown(signalKey):Input.GetKeyUp(signalKey);
            if(!finish && !Input.GetMouseButtonDown(0) && !Input.GetKeyDown(KeyCode.Return)) return;
            signals=false;
            if(wheelIndex<0) return;
            if(Host) Message(station,ticket,wheelIndex);
            else if(wheelIndex>=10) SendSeat("bell",wheelIndex-10);
            else SendSeat("note",wheelIndex);
        }

        // Consume the whole click before the station underneath can see it.
        void GuestControls(double now,double dt)
        {
            if(!Modal && !helpOpen && !SketchOpen && !testing && !crewCheck && kitchen!=null)
            {
                bool focused=frame.bodies[4*(int)station+3]>0;
                if(!focused) target=CrewTarget.Aim(kitchen.camera.ViewportPointToRay(new Vector3(.5f,.5f)),frame,station,slot);
                if(Clicked && !discard && !discardSaved)
                {
                    if(focused?TicketInk.ExitArea.Contains(MenuMouse):target.focus)
                    {
                        SendSeat("focus",focused?0:1);
                        ResetStationInput();
                        lastDrive=-1;
                        return;
                    }
                    if(!focused && target.action!=Transfer.None)
                    {
                        Carry(target.action);
                        if(target.action==Transfer.Plate) selected=Food.Main;
                        return;
                    }
                }
            }
            RemoteWalk(now);
            if(!Modal && !helpOpen && !Key(KeyCode.C)) RemoteInput(dt);
        }
    }
}
