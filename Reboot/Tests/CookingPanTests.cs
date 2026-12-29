using System;
using System.Collections.Generic;
using Kitchen.Cooking;

internal static class CookingPanTests
{
    const long Second = CookingPan.TicksPerSecond;
    static int checks;

    static void Equal<T>(T expected, T actual, string detail)
    {
        checks++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{detail}: expected {expected}, got {actual}");
    }

    static void Throws<T>(Action operation) where T : Exception
    {
        try { operation(); }
        catch (T) { checks++; return; }
        throw new Exception("Expected " + typeof(T).Name);
    }

    static void Step(CookingPan pan, int hz, int seconds)
    {
        for (int frame = 0; frame < hz * seconds; frame++) pan.Advance(Second / hz);
    }

    static void Recipe(MainDish main, Egg egg, int hz)
    {
        int flip = main == MainDish.Tapa ? 6 : 8;
        int soft = main == MainDish.Tapa ? 12 : 16;
        int firm = main == MainDish.Tapa ? 15 : 19;
        int release = egg == Egg.Soft ? soft : firm;
        var pan = new CookingPan(main, egg);
        Equal(Stage.Raw, pan.Doneness, "initial state");
        Equal(false, pan.TryFlip(), "cold flip");
        Equal(false, pan.TryRelease(false), "cold release");
        pan.SetHeat(Heat.Medium);
        Step(pan, hz, flip);
        Equal(Stage.FlipReady, pan.Doneness, "flip threshold");
        Equal(true, pan.TryFlip(), "first flip");
        Equal(false, pan.TryFlip(), "duplicate flip");
        Step(pan, hz, release - flip);
        Equal(egg == Egg.Soft ? Stage.Soft : Stage.Firm, pan.Doneness, "egg finish");
        Equal(true, pan.TryRelease(false), "release");
        Equal(100m, pan.Score(), "perfect");
        Equal(50m, pan.Score(false), "missing egg");
        Equal(false, pan.TryRelease(false), "duplicate release");
        Equal(false, pan.TryFlip(), "late interaction");
        pan.Advance(Second);
        Equal(release * Second, pan.ElapsedTicks, "release freezes clock");
        Equal(Heat.Off, pan.Power, "release shuts down");
        Throws<InvalidOperationException>(() => pan.SetHeat(Heat.High));

        var late = new CookingPan(main, egg);
        late.SetHeat(Heat.Medium);
        Step(late, hz, flip + 1);
        late.TryFlip();
        Step(late, hz, release - flip + 1);
        late.TryRelease(false);
        Equal(70m, late.Score(), "design scoring example");

        var expected = new[] { flip, soft, firm, firm + 3, firm + 5 };
        var cues = new[] { Cue.FlipDue, Cue.Soft, Cue.Firm, Cue.Crackle, Cue.Burnt };
        foreach (Heat heat in new[] { Heat.Low, Heat.Medium, Heat.High })
        {
            var normal = new CookingPan(main, egg);
            var hitch = new CookingPan(main, egg);
            normal.SetHeat(heat);
            hitch.SetHeat(heat);
            Step(normal, hz, 50);
            hitch.Advance(50 * Second);
            Equal(Stage.Burnt, normal.Doneness, "burnt");
            Equal(5, normal.Events.Count, "cue count");
            Equal(5, hitch.Events.Count, "long frame cue count");
            int speed = heat == Heat.Low ? 1 : heat == Heat.Medium ? 2 : 3;
            for (int i = 0; i < cues.Length; i++)
            {
                Equal(cues[i], normal.Events[i].Id, "cue sequence");
                Equal(expected[i] * 2 * Second / speed, normal.Events[i].Tick, "cue time");
                Equal((decimal)expected[i], normal.Events[i].Units, "cue units");
                Equal(normal.Events[i], hitch.Events[i], "frame independence");
            }
            normal.TryRelease(false);
            Equal(0m, normal.Score(), "missed flip and burnt");
        }
    }

    static void Recovery(int hz)
    {
        var pan = new CookingPan(MainDish.Tocino, Egg.Soft);
        pan.SetHeat(Heat.Low);
        Step(pan, hz, 4);
        Equal(2m, pan.Units, "low heat");
        pan.SetHeat(Heat.High);
        Step(pan, hz, 4);
        Equal(8m, pan.Units, "mixed heat");
        pan.TryFlip();
        pan.SetHeat(Heat.Medium);
        Step(pan, hz, 8);
        Equal(false, pan.TryRelease(true), "occupied output");
        Equal(Cue.Blocked, pan.Events[3].Id, "blocked cue");
        Equal(Heat.Medium, pan.Power, "no automatic pause");
        pan.SetHeat(Heat.Off);
        Step(pan, hz, 15);
        Equal(16m, pan.Units, "paused progress");
        Equal(31 * Second, pan.ElapsedTicks, "unpaused wall clock");
        Equal(true, pan.TryRelease(false), "retry");
        Equal(100m, pan.Score(), "successful recovery");
    }

    public static void Main()
    {
        foreach (int hz in new[] { 30, 60, 120 })
        {
            foreach (MainDish main in Enum.GetValues(typeof(MainDish)))
                foreach (Egg egg in Enum.GetValues(typeof(Egg))) Recipe(main, egg, hz);
            Recovery(hz);
            Console.WriteLine($"PASS {hz} Hz");
        }
        var pan = new CookingPan(MainDish.Tapa, Egg.Firm);
        Throws<ArgumentOutOfRangeException>(() => pan.Advance(-1));
        Throws<ArgumentOutOfRangeException>(() => pan.SetHeat((Heat)4));
        Throws<InvalidOperationException>(() => pan.Score());
        pan.SetHeat(Heat.High);
        Throws<OverflowException>(() => pan.Advance(long.MaxValue));
        Equal(0L, pan.ElapsedTicks, "atomic overflow");
        pan.Advance(1);
        pan.SetHeat(Heat.Low);
        pan.Advance(12 * Second - 4);
        Equal(Stage.Heating, pan.Doneness, "one tick before flip");
        pan.SetHeat(Heat.High);
        pan.Advance(1);
        Equal(12 * Second - 2, pan.Events[0].Tick, "fractional crossing rounds up");
        var edge = new CookingPan(MainDish.Tapa, Egg.Firm);
        edge.SetHeat(Heat.Medium);
        edge.Advance(18 * Second);
        Equal(Stage.Burning, edge.Doneness, "warning");
        edge.Advance(2 * Second - 1);
        Equal(Stage.Burning, edge.Doneness, "last tick before burn");
        edge.Advance(1);
        Equal(Stage.Burnt, edge.Doneness, "burn threshold");
        var missed = new CookingPan(MainDish.Tocino, Egg.Soft);
        missed.SetHeat(Heat.Medium);
        missed.Advance(16 * Second);
        missed.TryRelease(false);
        Equal(50m, missed.Score(), "missed flip only");
        Console.WriteLine($"PASS {checks} assertions");
    }
}
