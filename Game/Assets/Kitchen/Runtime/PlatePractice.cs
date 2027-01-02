using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        PlateSession plate;
        Station station;
        int burner, fill;
        Food selected;
        bool pausedPlate, discard, charging;
        float knife, charge;
        string hint;
        readonly System.Random meals = new System.Random();

        void StartPlate()
        {
            plate = testing ? new PlateSession(7,true) : new PlateSession(meals.Next(8),meals.Next(2)==0);
            pausedPlate = false;
            selected = Food.Rice;
            burner = 0;
            SwitchTo(Station.Cook,false);
            sound.Say("plateIntro",plate.Call(station));
        }

        void SwitchTo(Station target, bool inspect = true)
        {
            sound.Clear();
            station = target;
            hint = "";
            discard = charging = false;
            if (station == Station.Cook && inspect)
            {
                if (plate.Side>=0) burner = plate.Side;
                InspectPlate();
            }
        }

        void InspectPlate()
        {
            sound.Signal("Knock",burner);
            string label = burner==0 ? "panLeft" : "panRight";
            if (plate.AtPan(burner))
                sound.Feedback(label,"n1",plate.Main.ToString(),plate.Power.ToString(),plate.Flipped?"flipped":"unflipped");
            else sound.Feedback(label,plate.Side==burner && plate.Location==Tray.Output ? "trayReady":"empty");
        }

        void PausePlate()
        {
            pausedPlate = !pausedPlate;
            charging = false;
            if (station!=Station.Prep) sound.Suspend(pausedPlate);
        }

        // In the standalone check, drive the same station handlers without global input.
        KeyCode checkKey;
        Vector2 checkPointer;
        bool Key(KeyCode key) => testing ? key==checkKey :
            crew && !lobby ? !Modal && key!=KeyCode.Escape && Input.GetKeyDown(Controls[key]) : Input.GetKeyDown(key);
        bool Clicked => testing ? checkKey==KeyCode.Mouse0 : (!crew || !Modal) && Input.GetMouseButtonDown(0);
        Vector2 Pointer()
        {
            if (testing) return checkPointer;
            float scale = Mathf.Min(Screen.width/1080f,Screen.height/640f);
            return new Vector2(540+(Input.mousePosition.x-Screen.width*.5f)/scale,
                320+(Screen.height*.5f-Input.mousePosition.y)/scale);
        }

        void UpdatePlate(double dt)
        {
            if (Key(KeyCode.Escape))
            {
                plate = null;
                sound.Clear();
                sound.Say(paired?"pair":"intro");
                return;
            }
            if (plate.Done)
            {
                if (Key(KeyCode.N)) StartPlate();
                return;
            }
            if (Key(KeyCode.P)) { PausePlate(); dt=0; }
            if (!pausedPlate)
            {
                plate.Advance(dt,(side,id)=>{ if (station!=Station.Prep) sound.Signal(id,side); });
                if (Key(KeyCode.F1)) SwitchTo(Station.Prep);
                else if (Key(KeyCode.F2)) SwitchTo(Station.Cook);
                else if (Key(KeyCode.F3)) SwitchTo(Station.Finish);
                else if (station==Station.Prep) PrepKeys((float)dt);
                else if (station==Station.Cook) StoveKeys();
                else FinishKeys();
            }
            if (station!=Station.Prep) sound.Pump(plate.AudioPan);
        }

        void PrepKeys(float dt)
        {
            if (Key(KeyCode.Backspace))
            {
                hint = plate.Remake(station) ? "Tray reopened. Choose a new main." : "Only raw trays can be reopened.";
                charging = false;
                return;
            }
            bool one = Key(KeyCode.Alpha1), two = Key(KeyCode.Alpha2);
            switch (plate.Location)
            {
                case Tray.Bin:
                    if (one || two)
                    {
                        plate.Choose(station,one ? MainDish.Tapa : MainDish.Tocino);
                        hint = "";
                    }
                    break;
                case Tray.Cutting:
                    knife = Mathf.Clamp01((Pointer().x-100)/880);
                    if ((Clicked && Pointer().y>=209 && Pointer().y<=421) || Key(KeyCode.E))
                    {
                        plate.Slice(station,Mathf.RoundToInt(100*knife));
                        fill = 0;
                    }
                    break;
                case Tray.Measuring:
                    if (Key(KeyCode.E)) { charge = 0; charging = true; }
                    if (charging)
                    {
                        charge += dt*48;
                        fill = Mathf.Clamp(Mathf.RoundToInt(charge),1,160);
                        if (!(testing ? Key(KeyCode.E) : Input.GetKey(KeyCode.E)))
                        {
                            plate.Measure(station,fill);
                            charging = false;
                        }
                    }
                    break;
                case Tray.EggCup:
                    if (Key(KeyCode.E)) plate.AddEgg(station);
                    break;
                case Tray.Ready:
                    if (one || two) hint=plate.Seal(station,two?1:0) ? "" : "Pan occupied. Choose the other input.";
                    break;
            }
        }

        void StoveKeys()
        {
            if (Key(KeyCode.R)) { sound.Order(plate.Call(station)); return; }
            if (Key(KeyCode.H)) { sound.Say("plateHelp"); return; }
            if (Key(KeyCode.Alpha1) || Key(KeyCode.Alpha2))
            {
                burner = Key(KeyCode.Alpha1)?0:1;
                InspectPlate();
                return;
            }
            if (Key(KeyCode.E)) { InspectPlate(); return; }
            bool flip = Key(KeyCode.F) || Clicked;
            if (!plate.AtPan(burner))
            {
                if (flip || Key(KeyCode.Space) || Key(KeyCode.A) || Key(KeyCode.V)) InspectPlate();
                return;
            }
            if (Key(KeyCode.V) || Key(KeyCode.A))
            {
                plate.HeatStep(station,burner,Key(KeyCode.V)?1:-1);
                sound.ConfirmHeat(plate.Power.ToString());
            }
            if (flip)
            {
                if (plate.Flip(station,burner)) sound.Signal("Flipped",burner);
                else sound.Feedback(plate.Flipped?"again":"cold");
            }
            if (Key(KeyCode.Space))
            {
                if (plate.Release(station,burner))
                {
                    sound.Clear();
                    sound.Signal("Released",burner);
                    sound.Say("trayReady");
                }
                else sound.Feedback("cold");
            }
        }

        void FinishKeys()
        {
            if (Key(KeyCode.Backspace) && plate.Confirming)
            {
                plate.CancelSend(station);
                return;
            }
            if (Key(KeyCode.X) && plate.Location==Tray.Output)
            {
                if (discard)
                {
                    plate.Remake(station,true);
                    discard = false;
                    hint = "Batch discarded. Prep can make a replacement.";
                }
                else { discard = true; hint = "Press X again to discard this batch. Backspace cancels."; }
                return;
            }
            if (discard)
            {
                if (Key(KeyCode.Backspace)) { discard=false; hint=""; }
                return;
            }
            if (Key(KeyCode.E))
            {
                if (plate.Take(station)) { selected=Food.Main; hint="Tray collected. Place the main."; }
                else if (plate.Return(station)) hint="Tray returned to output. X to discard.";
                else hint=plate.Location==Tray.Plating ? "Output occupied. Collect the waiting tray first." : "No cooked tray available.";
            }
            if (Key(KeyCode.Alpha1)) { selected=Food.Rice; hint=""; }
            if (Key(KeyCode.Alpha2)) { selected=Food.Main; hint=""; }
            if (Key(KeyCode.Alpha3)) { selected=Food.Egg; hint=""; }
            if (Key(KeyCode.V) || Key(KeyCode.A))
            {
                selected=Food.Rice;
                hint=plate.Scoop(station,Key(KeyCode.V)?1:-1)?"":"Rice limit reached.";
            }
            var mouse=Pointer();
            if (Clicked && mouse.y>=200 && mouse.y<=420 && mouse.x>=258 && mouse.x<822)
            {
                int zone=(int)((mouse.x-258)/188);
                hint=plate.Place(station,selected,zone)?"":selected==Food.Rice?"Scoop rice first.":"Collect a cooked tray first.";
            }
            if (Key(KeyCode.Return))
            {
                if (plate.Send(station)) { if (shift==null) sound.Clear(); }
                else if (!plate.Confirming) hint="Collect a cooked tray and place the main first.";
            }
        }
    }
}
