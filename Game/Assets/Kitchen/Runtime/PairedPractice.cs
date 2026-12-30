using System;
using System.IO;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        readonly TwoPanSession pair = new TwoPanSession(Environment.TickCount);
        readonly double[] warningAfter = new double[2];
        bool paired;

        void BeginPair(bool retry)
        {
            pair.Start(retry,session.Partner);
            attempt = testing ? null : Guid.NewGuid().ToString("N");
            showHelp = false;
            for (int side=0; side<2; side++)
            {
                warningAfter[side] = 0;
                PairRow(side,"started");
                sound.Ticket(side,pair[side].Call);
            }
            sound.Feedback("left","ready");
        }

        void PairKeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) FocusPan(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) FocusPan(1);
            if (session.Partner)
            {
                WarnPan(0, KeyCode.J, KeyCode.K);
                WarnPan(1, KeyCode.U, KeyCode.I);
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (pair.Selected.Pan.Released) sound.Feedback(pair.Inspect());
                else sound.Ticket(pair.Focus,pair.Selected.Replay());
            }
            if (Input.GetKeyDown(KeyCode.E)) sound.Feedback(pair.Inspect());
            if (Input.GetKeyDown(KeyCode.V)) Cook("up");
            if (Input.GetKeyDown(KeyCode.A)) Cook("down");
            if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0)) Cook("flip");
            if (Input.GetKeyDown(KeyCode.Space)) Cook("serve");
            if (Input.GetKeyDown(KeyCode.Backspace)) FlagWrong();
        }

        void FocusPan(int side)
        {
            pair.Select(side);
            sound.Signal("Knock",side);
            sound.Feedback();
        }

        void WarnPan(int side, KeyCode headsUp, KeyCode urgent)
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < warningAfter[side] || !(Input.GetKeyDown(headsUp) || Input.GetKeyDown(urgent))) return;
            string signal = pair[side].Warn(Input.GetKeyDown(urgent));
            if (signal == null) return;
            sound.Signal(signal,side);
            warningAfter[side] = now + .8;
        }

        void Cook(string action)
        {
            bool empty = pair.Selected.Pan.Released;
            string result = pair.Act(action);
            bool served = !empty && pair.Selected.Pan.Released;
            PairRow(pair.Focus,served ? "served" : "action",action,result);
            if (Mode == ScreenMode.Results) sound.Say(pair.Results());
            else if (served || result == "flipped") sound.Feedback();
            else sound.Feedback(TwoPanSession.Name(pair.Focus),result);
        }

        void FlagWrong()
        {
            string action = pair.LastAction;
            if (!pair.MarkWrong()) return;
            PairRow(pair.LastSide,"wrong_pan",action);
            sound.Feedback("flagged");
        }

        // Wrong-pan reports refer back to the numbered input even after a focus change.
        void PairRow(int side,string status,string action="",string result="")
        {
            if (testing || attempt == null) return;
            try
            {
                var p = pair[side];
                string path = Path.Combine(Application.persistentDataPath,"two-pan-v1.csv");
                if (!File.Exists(path)) File.WriteAllText(path,
                    "id,utc,status,partner,pan,order,action_number,action,response,units,warnings,replays,flip_error,release_error,flip_pass,release_pass,score\n");
                string row = FormattableString.Invariant(
                    $"{attempt},{DateTime.UtcNow:O},{status},{p.Partner},{TwoPanSession.Name(side)},{p.Call},{pair.ActionNumber},{action},{result},{p.Pan.Units},{p.Warnings},{p.Replays},{p.FlipError},");
                row += status == "served" ? FormattableString.Invariant(
                    $"{p.ReleaseError},{p.FlipPass},{p.ReleasePass},{p.Points}") : ",,,";
                File.AppendAllText(path,row+"\n");
            }
            catch (Exception ex) { logError = true; Debug.LogWarning("Pair log unavailable: "+ex.Message); }
        }

        void PairScreen()
        {
            bool results = Mode == ScreenMode.Results;
            bool paused = Mode == ScreenMode.Paused;
            Text(54,98,results ? "Both orders served" : paused ? "Both pans paused" :
                session.Partner ? "Watch both pans" : "Listen for the knocks",42,cream,true);
            if (results || (!paused && session.Partner))
            {
                for (int i=0; i<2; i++)
                {
                    var s = pair[i];
                    var pan = s.Pan;
                    int x = 56 + i*494;
                    Box(x,180,474,206,panel);
                    Text(x+16,195,i==0 ? "01    /    LEFT" : "02    /    RIGHT",17,mint,true);
                    Text(x+16,230,results ? pan.Main+"   /   "+pan.Requested+"   /   "+s.Points+" pts" :
                        pan.Released ? "Served" : pan.Doneness.ToString(),28,cream,true);
                    Text(x+16,285,results ? "Flip   "+Error(s.FlipError)+"     Serve   "+Error(s.ReleaseError) :
                        pan.Released ? "Empty" : pan.Power+" heat    /    "+(pan.FlipAt.HasValue ? "Flipped" : "Unflipped"),19,dim);
                    Text(x+16,334,results ? "Finish    "+pan.Doneness : i==0 ?
                        "J   Heads up      K   Urgent" : "U   Heads up      I   Urgent",20,gold,true);
                }
            }
            else Text(54,230,paused ? "P    Resume both      H    Hear controls      ESC    Menu" :
                "1    Left, one low knock          2    Right, two high knocks",25,mint,true);
            Text(54,411,results ? "Wrong pan reports    "+pair.WrongCount+"       Timing errors in cooking units" :
                "1 / 2   Select       A / V   Heat       F   Flip       SPACE   Serve       P   Pause",21,cream,true);
            Text(54,455,results ? "ENTER   Retry both      N   New pair      R   Results      ESC   Menu" :
                "R   Replay selected order       E   Inspect       ESC   Menu",20,dim);
            Text(54,496,"BACKSPACE   Flag the last cooking action as a wrong pan",18,gold);
        }

        static string Error(decimal? value) => value.HasValue ? value.Value.ToString("+0.00;-0.00;0.00") : "missed";
    }
}
