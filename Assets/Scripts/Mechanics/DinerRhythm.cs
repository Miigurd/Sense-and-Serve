// Host-only admission clock. Times are absolute seconds since the start of service.
public sealed class DinerRhythm
{
    public const float Duration = 180f;
    public const float LastCall = 142f;
    public const float Cutoff = 150f;
    public const int Count = 9;
    static readonly float[] Waves = { 8, 28, 48, 60, 72, 98, 118, 130, LastCall };

    public readonly bool Steady, Defer;
    public int Attempts { get; private set; }
    public int Admitted { get; private set; }
    public int Lost { get; private set; }
    public int Blocked { get; private set; }
    public int Recovered { get; private set; }
    public float BlockedSeconds { get; private set; }
    public int Pending { get; private set; } = -1;
    float blockedSince = -1;
    public DinerRhythm(bool steady, bool defer) { Steady = steady; Defer = defer; }

    // Each shift rolls its own arrival windows once on the host. Two short
    // clusters flank a recovery gap. A full physical line has no invisible backlog.
    readonly float[] arrivals;
    public int Slots => arrivals?.Length ?? Count;
    public bool Natural => arrivals != null;
    public DinerRhythm(System.Random random, RestaurantEvent plan = default, bool pair = false) : this(false, false)
    {
        float Between(int min, int max) => min + (float)random.NextDouble() * (max - min);
        if (plan.Kind == RestaurantEventKind.Lunch)
        {
            // Independent arrival windows keep a four-second minimum gap.
            int count = plan.Strong ? 6 : 5;
            arrivals = new float[2 + count + 4];
            arrivals[0] = Between(5,10);
            arrivals[1] = pair ? arrivals[0] + Between(4,6) : Between(19,27);
            float spacing = (plan.End - plan.Start) / (float)count;
            for (int i = 0; i < count; i++)
                arrivals[2+i] = plan.Start + i * spacing + (float)random.NextDouble() * (spacing - 4f);
            arrivals[2+count] = Between(RestaurantEvent.Resume,105);
            arrivals[3+count] = Between(113,118);
            arrivals[4+count] = Between(124,129);
            arrivals[5+count] = Between(136,142);
            return;
        }
        arrivals = new[] {
            Between(5,10), Between(19,27),
            Between(38,43), Between(47,51), Between(56,60), Between(65,71),
            Between(88,97),
            Between(107,112), Between(117,121), Between(126,130), Between(136,142)
        };
        if (pair) arrivals[1] = arrivals[0] + Between(4,6);
    }

    public float Due(int slot) => Natural ? arrivals[slot] : Steady ? Waves[0] + slot * (LastCall-Waves[0]) / (Count-1) : Waves[slot];
    public bool NeedsCheck(float elapsed) => blockedSince >= 0 || (Attempts < Slots && elapsed >= Due(Attempts));

    // A skipped slot still measures how long capacity remained blocked. Overlapping
    // waits count only once. Never release two guests on the same tick.
    public int Advance(float elapsed, bool available)
    {
        if (blockedSince >= 0 && (available || elapsed >= Cutoff))
        {
            BlockedSeconds += System.Math.Min(elapsed, Cutoff) - blockedSince;
            blockedSince = -1;
        }
        if (elapsed >= Cutoff)
        {
            Lost += Slots - Attempts + (Pending >= 0 ? 1 : 0);
            Attempts = Slots;
            Pending = -1;
            return -1;
        }

        int admitted = -1;
        if (Pending >= 0 && available)
        {
            admitted = Pending;
            Pending = -1;
            Recovered++;
        }
        while (Attempts < Slots && elapsed >= Due(Attempts))
        {
            int slot = Attempts++;
            if (available && admitted < 0) admitted = slot;
            else
            {
                Blocked++;
                if (blockedSince < 0) blockedSince = elapsed;
                // Keep the oldest reservation. An arrival admitted this tick
                // already owns the window, so don't build a queue behind it.
                if (Defer && Pending < 0 && admitted < 0) Pending = slot;
                else Lost++;
            }
        }
        if (admitted >= 0) Admitted++;
        return admitted;
    }
}
