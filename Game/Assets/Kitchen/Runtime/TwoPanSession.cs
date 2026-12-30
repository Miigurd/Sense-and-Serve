using System;
using System.Collections.Generic;

namespace Kitchen.Cooking
{
    public sealed class TwoPanSession
    {
        readonly PracticeSession[] pans;
        readonly int[] cursors = new int[2];
        public PracticeSession this[int side] => pans[side];
        public int Focus { get; private set; }
        public PracticeSession Selected => pans[Focus];
        public ScreenMode Mode { get; private set; }
        public int WrongCount { get; private set; }
        public int LastSide { get; private set; }
        public string LastAction { get; private set; }
        public int ActionNumber { get; private set; }
        public static string Name(int side) => side == 0 ? "left" : "right";

        public TwoPanSession(int seed)
        {
            var random = new Random(seed);
            pans = new[] { new PracticeSession(random.Next()), new PracticeSession(random.Next()) };
        }

        public void Start(bool retry, bool partner)
        {
            if (Mode == ScreenMode.Live || Mode == ScreenMode.Paused) return;
            foreach (var p in pans)
            {
                if (partner != p.Partner) p.TogglePartner();
                p.Start(retry);
            }
            Focus = WrongCount = ActionNumber = cursors[0] = cursors[1] = 0;
            LastAction = null;
            Mode = ScreenMode.Live;
        }

        public void Home()
        {
            foreach (var p in pans) p.Home();
            Mode = ScreenMode.Menu;
        }

        public void TogglePause()
        {
            if (Mode != ScreenMode.Live && Mode != ScreenMode.Paused) return;
            foreach (var p in pans) p.TogglePause();
            Mode = Mode == ScreenMode.Live ? ScreenMode.Paused : ScreenMode.Live;
        }

        public void Advance(double seconds)
        {
            foreach (var p in pans) p.Advance(seconds);
        }

        public void Select(int side)
        {
            if (Mode == ScreenMode.Live && (side == 0 || side == 1)) Focus = side;
        }

        public string[] Inspect()
        {
            string name = Name(Focus);
            if (Selected.Pan.Released) return new[] { name, "empty" };
            var ids = new List<string> { name, Selected.Pan.Main.ToString() };
            ids.AddRange(Selected.Inspect());
            return ids.ToArray();
        }

        public string Act(string action)
        {
            if (Mode != ScreenMode.Live) return null;
            LastAction = action;
            LastSide = Focus;
            ActionNumber++;
            if (Selected.Pan.Released) return "empty";
            switch (action)
            {
                case "up": return Selected.ChangeHeat(1);
                case "down": return Selected.ChangeHeat(-1);
                case "flip": return Selected.Flip();
                case "serve":
                    if (!Selected.Release()) return "cold";
                    if (pans[1-Focus].Pan.Released) Mode = ScreenMode.Results;
                    return "empty";
                default: throw new ArgumentException(action);
            }
        }

        public bool MarkWrong()
        {
            if (LastAction == null) return false;
            WrongCount++;
            LastAction = null;
            return true;
        }

        public void Dispatch(Action<int, string> emit)
        {
            for (int side = 0; side < 2; side++)
            {
                var pan = pans[side].Pan;
                while (pan != null && cursors[side] < pan.Events.Count)
                {
                    var cue = pan.Events[cursors[side]++].Id;
                    if (PracticeSession.IsAutomatic(cue)) emit(side, cue.ToString());
                }
            }
        }

        public string[] Results()
        {
            var ids = new List<string>();
            for (int side = 0; side < 2; side++)
            {
                ids.Add(Name(side));
                var summary = pans[side].Summary();
                ids.AddRange(new ArraySegment<string>(summary, 0, summary.Length - 1));
            }
            ids.Add("retry");
            return ids.ToArray();
        }
    }
}
