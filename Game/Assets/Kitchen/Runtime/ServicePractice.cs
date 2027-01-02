using System.Collections.Generic;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        ServiceShift shift;
        int slot;
        bool discardSaved;

        void StartService()
        {
            shift=shiftCheck?FixtureShift(round):new ServiceShift(testing?42:meals.Next());
            pausedPlate=false;
            burner=0;
            SelectTicket(0);
            ServiceRole(Station.Cook);
        }

        void SelectTicket(int index)
        {
            if (!crew) plate?.CancelSend(Station.Finish);
            slot=index;
            plate=shift[index];
            selected=Food.Rice;
            hint="";
            charging=discard=discardSaved=false;
            fill=0;
        }

        void ServiceRole(Station target)
        {
            plate?.CancelSend(Station.Finish);
            discardSaved=false;
            SwitchTo(target,false);
            if (target!=Station.Cook) return;
            if (plate!=null && plate.AtPan(plate.Side)) burner=plate.Side;
            sound.ServiceCall(plate);
            sound.ServiceCall(shift[1-slot]);
        }

        void UpdateService(double dt)
        {
            if (Key(KeyCode.Escape))
            {
                shift=null;
                plate=null;
                sound.Clear();
                sound.Say(paired?"pair":"intro");
                return;
            }
            if (shift.Closed)
            {
                if (Key(KeyCode.N) || Key(KeyCode.Return)) StartService();
                else sound.Pump(null);
                return;
            }
            if (Key(KeyCode.P)) { PausePlate(); dt=0; }
            if (pausedPlate) { sound.Pump(null); return; }

            int before=shift.Admitted, missed=shift.Missed;
            shift.Advance(dt,(side,id)=>{ if(station!=Station.Prep) sound.Signal(id,side); });
            if (shift.Closed)
            {
                plate=null;
                sound.Clear();
                if (station!=Station.Prep) sound.Say("shiftEnd");
                return;
            }
            bool changed=plate!=shift[slot] || (plate==null && shift[1-slot]!=null);
            if (changed) SelectTicket(shift[slot]!=null?slot:1-slot);
            if (station==Station.Cook)
            {
                if (shift.Missed!=missed)
                {
                    sound.Say();
                    sound.ServiceCall(plate);
                    sound.ServiceCall(shift[1-slot]);
                }
                else for(int i=0;i<2;i++)
                    if (shift[i]!=null && shift[i].Number>before) sound.ServiceCall(shift[i]);
            }

            // Never apply a key meant for an expired ticket to its replacement.
            if (Key(KeyCode.F1)) ServiceRole(Station.Prep);
            else if (Key(KeyCode.F2)) ServiceRole(Station.Cook);
            else if (Key(KeyCode.F3)) ServiceRole(Station.Finish);
            else if (!changed && plate!=null)
            {
                if (Key(KeyCode.Q) && shift[1-slot]!=null)
                {
                    SelectTicket(1-slot);
                    if (station==Station.Cook) sound.Feedback(new List<string>(PanAudio.Label(plate.Number)).ToArray());
                }
                else if (station==Station.Prep) PrepKeys((float)dt);
                else if (station==Station.Cook) ServiceStove();
                else ServiceFinish();
                if (plate.Done) SelectTicket(1-slot);
            }
            if (station!=Station.Prep)
                sound.Pump(shift.Burner(0)?.AudioPan,shift.Burner(1)?.AudioPan);
        }

        void StoveCue(string id)
        {
            if (crew) CrewCue(burner,id);
            else sound.Signal(id,burner);
        }

        void ServiceStove(StoveAction action=StoveAction.None)
        {
            if (action==StoveAction.None && Key(KeyCode.R)) { sound.ServiceCall(plate); return; }
            if (action==StoveAction.None && Key(KeyCode.H)) { sound.Feedback("serviceHelp","plateHelp"); return; }
            bool change=action==StoveAction.None && (Key(KeyCode.Alpha1) || Key(KeyCode.Alpha2));
            if (change) burner=Key(KeyCode.Alpha1)?0:1;
            var p=shift.Burner(burner);
            bool mouse=action!=StoveAction.None;
            bool clickFlip=!crew && Clicked || action==StoveAction.Flip;
            if(action==StoveAction.Select && p!=null)
            {
                sound.Signal("Knock",burner);
                sound.Feedback(burner==0?"panLeft":"panRight",p.Power.ToString());
                return;
            }
            if (change || action==StoveAction.Inspect || !mouse && Key(KeyCode.E) || (p==null &&
                (Key(KeyCode.V)||Key(KeyCode.A)||mouse||clickFlip||Key(KeyCode.F)||Key(KeyCode.Space))))
            {
                sound.Signal("Knock",burner);
                var words=new List<string> {burner==0?"panLeft":"panRight"};
                var item=p??shift.Output(burner);
                if (item!=null) words.AddRange(PanAudio.Label(item.Number));
                if (p==null) words.Add(item==null?"empty":"trayReady");
                else
                {
                    words.Add(p.Main.ToString());
                    words.Add(p.Power.ToString());
                    words.Add(p.Flipped?"flipped":"unflipped");
                }
                sound.Feedback(words.ToArray());
                return;
            }
            if (p==null) return;
            if (!mouse && (Key(KeyCode.V)||Key(KeyCode.A)))
            {
                AdjustHeat(p,Key(KeyCode.V)?1:-1);
            }
            else if(action==StoveAction.Adjust)
            {
                AdjustHeat(p,stoveHand.Steps);
                return;
            }
            if (!mouse && Key(KeyCode.F) || clickFlip)
            {
                if (p.Flip(station,burner)) StoveCue("Flipped");
                else sound.Feedback(p.Flipped?"again":"cold");
            }
            if (!mouse && Key(KeyCode.Space) || action==StoveAction.Release)
            {
                if (p.Release(station,burner)) StoveCue("Released");
                else if (shift.Output(burner)!=null)
                {
                    if (crew) blocked++;
                    StoveCue("Blocked");
                    sound.Feedback("blocked");
                }
                else sound.Feedback("cold");
            }
        }

        void AdjustHeat(PlateSession p,int steps)
        {
            for(int i=0;i<Mathf.Abs(steps);i++)
            {
                var old=p.Power;
                if(!p.HeatStep(station,burner,steps>0?1:-1) || old==p.Power) break;
                if(crew) sound.Detent(i);
            }
            sound.Feedback(p.Power.ToString());
        }

        void ServiceFinish()
        {
            if (discardSaved)
            {
                if (Key(KeyCode.Delete) || Key(KeyCode.Backspace))
                {
                    shift.DiscardSpare(station,Key(KeyCode.Delete));
                    discardSaved=false;
                    hint="";
                }
                return;
            }
            if (!discard && shift.Spare!=null)
            {
                if (Key(KeyCode.Delete))
                {
                    discardSaved=true;
                    hint="Delete again to discard the saved batch. Backspace cancels.";
                    return;
                }
                if (Key(KeyCode.G))
                {
                    hint=shift.Reuse(station,plate) ? "Saved tray collected." : "Reuse requires a ticket with no active batch.";
                    return;
                }
            }
            FinishKeys();
        }
    }
}
