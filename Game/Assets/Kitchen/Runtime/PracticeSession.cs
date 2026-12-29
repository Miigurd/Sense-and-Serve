using System;
using System.Collections.Generic;

namespace Kitchen.Cooking
{
    public enum ScreenMode { Menu, Live, Paused, Results }

    public sealed class PracticeSession
    {
        public ScreenMode Mode { get; private set; }
        public CookingPan Pan { get; private set; }
        public int Replays { get; private set; }
        public bool Partner { get; private set; }
        public int Warnings { get; private set; }
        public int HeatChanges { get; private set; }
        public int ColdAttempts { get; private set; }
        public decimal? FirstWarning { get; private set; }
        public decimal? LastWarning { get; private set; }
        public string LastSignal { get; private set; }
        public string Call => Pan.Main.ToString() + Pan.Requested;
        public int Points => (int)Math.Round(Pan.Score(), MidpointRounding.AwayFromZero);
        public decimal? FlipError => Pan.FlipAt - Pan.FlipTarget;
        public decimal ReleaseError => Pan.Units - Pan.ReleaseTarget;
        public bool FlipPass => FlipError.HasValue && Math.Abs(FlipError.Value) <= 2;
        public bool ReleasePass => Math.Abs(ReleaseError) <= 2;
        readonly Random random;
        double fraction;

        public PracticeSession(int seed) { random = new Random(seed); }

        public void Start(bool retry)
        {
            if (Mode != ScreenMode.Menu && Mode != ScreenMode.Results) return;
            int choice = retry && Pan != null ? (int)Pan.Main * 2 + (int)Pan.Requested : random.Next(4);
            Pan = new CookingPan((MainDish)(choice / 2), (Egg)(choice % 2));
            Replays = 0;
            Warnings = HeatChanges = ColdAttempts = 0;
            FirstWarning = LastWarning = null;
            LastSignal = null;
            fraction = 0;
            Mode = ScreenMode.Live;
        }

        public void Home() { Pan = null; Mode = ScreenMode.Menu; }

        public void TogglePartner()
        {
            if (Mode == ScreenMode.Menu) Partner = !Partner;
        }

        // Keep overheat transitions for scoring and the partner's view only.
        public static bool IsAutomatic(Cue cue) =>
            cue == Cue.FlipDue || cue == Cue.Soft || cue == Cue.Firm ||
            cue == Cue.Flipped || cue == Cue.Released;

        public string Warn(bool urgent)
        {
            if (Mode != ScreenMode.Live || !Partner) return null;
            Warnings++;
            FirstWarning = FirstWarning ?? Pan.Units;
            LastWarning = Pan.Units;
            LastSignal = urgent ? "Burnt" : "Crackle";
            return LastSignal;
        }

        public string[] Inspect() => new[] { Pan.Power.ToString(), Pan.FlipAt.HasValue ? "flipped" : "unflipped" };

        public void TogglePause()
        {
            if (Mode == ScreenMode.Live) Mode = ScreenMode.Paused;
            else if (Mode == ScreenMode.Paused) Mode = ScreenMode.Live;
        }

        public void Advance(double seconds)
        {
            if (Mode != ScreenMode.Live) return;
            double exact = seconds * CookingPan.TicksPerSecond + fraction;
            long ticks = checked((long)Math.Round(exact));
            Pan.Advance(ticks);
            fraction = exact - ticks;
        }

        public string ChangeHeat(int direction)
        {
            if (Mode != ScreenMode.Live) return null;
            Heat before = Pan.Power;
            Pan.SetHeat((Heat)Math.Max(0, Math.Min(3, (int)Pan.Power + direction)));
            if (before != Pan.Power) HeatChanges++;
            return Pan.Power.ToString();
        }

        public string Flip()
        {
            if (Mode != ScreenMode.Live) return null;
            if (Pan.TryFlip()) return "flipped";
            if (!Pan.FlipAt.HasValue) ColdAttempts++;
            return Pan.FlipAt.HasValue ? "again" : "cold";
        }

        public bool Release()
        {
            if (Mode != ScreenMode.Live) return false;
            if (!Pan.TryRelease(false)) { ColdAttempts++; return false; }
            Mode = ScreenMode.Results;
            return true;
        }

        public string Replay()
        {
            Replays++;
            return Call;
        }

        public static string Timing(decimal? error) => !error.HasValue ? "missed" :
            Math.Abs(error.Value) < .05m ? "exact" : error.Value < 0 ? "early" : "late";

        public string[] Summary()
        {
            var ids = new List<string> { "score" };
            int n = Points;
            if (n > 19 && n % 10 != 0)
            {
                ids.Add("n" + (n / 10 * 10));
                n %= 10;
            }
            ids.Add("n" + n);
            ids.AddRange(new[]{"flip", Timing(FlipError), "release", Timing(ReleaseError),
                Pan.Doneness.ToString(), "retry"});
            return ids.ToArray();
        }
    }
}
