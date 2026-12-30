using System;
using System.Collections.Generic;

namespace Kitchen.Cooking
{
    public enum MainDish { Tapa, Tocino }
    public enum Egg { Soft, Firm }
    public enum Heat { Off, Low, Medium, High }
    public enum Stage { Raw, Heating, FlipReady, Soft, Firm, Burning, Burnt }
    public enum Cue { FlipDue, Soft, Firm, Crackle, Burnt, Flipped, Blocked, Released }

    public readonly struct PanEvent
    {
        public readonly Cue Id;
        public readonly long Tick;
        public readonly decimal Units;

        internal PanEvent(Cue id, long tick, decimal units)
        {
            Id = id;
            Tick = tick;
            Units = units;
        }
    }

    // One pan per batch. The caller owns tray occupancy and consumes the event log.
    public sealed class CookingPan
    {
        // Exact frame durations at 30, 60 and 120 Hz. Accumulate half-speed ticks
        // so no frame rounding or floating-point comparisons affect thresholds.
        public const long TicksPerSecond = 120000;
        private const long Scale = 2 * TicksPerSecond;
        private readonly List<PanEvent> events = new List<PanEvent>();
        private readonly int[] thresholds;
        private static readonly Cue[] Cues = { Cue.FlipDue, Cue.Soft, Cue.Firm, Cue.Crackle, Cue.Burnt };
        private int crossed;
        private long progress;

        public MainDish Main { get; }
        public Egg Requested { get; }
        public Heat Power { get; private set; }
        public long ElapsedTicks { get; private set; }
        public decimal Units => progress / (decimal)Scale;
        public decimal? FlipAt { get; private set; }
        public bool Released { get; private set; }
        public IReadOnlyList<PanEvent> Events { get; }
        public int FlipTarget => thresholds[0];
        public int ReleaseTarget => thresholds[Requested == Egg.Soft ? 1 : 2];
        public Stage Doneness => progress == 0 ? Stage.Raw : (Stage)(crossed + 1);

        public CookingPan(MainDish main, Egg requested)
        {
            if (main != MainDish.Tapa && main != MainDish.Tocino)
                throw new ArgumentOutOfRangeException(nameof(main));
            if (requested != Egg.Soft && requested != Egg.Firm)
                throw new ArgumentOutOfRangeException(nameof(requested));
            Main = main;
            Requested = requested;
            int flip = main == MainDish.Tapa ? 6 : 8;
            int firm = 2 * flip + 3;
            thresholds = new[] { flip, 2 * flip, firm, firm + 3, firm + 5 };
            Events = events.AsReadOnly();
        }

        public void SetHeat(Heat heat)
        {
            if (heat < Heat.Off || heat > Heat.High) throw new ArgumentOutOfRangeException(nameof(heat));
            if (Released) throw new InvalidOperationException("Batch already released.");
            Power = heat;
        }

        public void Advance(long ticks)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (Released || ticks == 0) return;
            long end = checked(ElapsedTicks + ticks);
            int rate = (int)Power;
            long next = checked(progress + ticks * rate);
            while (crossed < thresholds.Length && next >= thresholds[crossed] * Scale)
            {
                long distance = thresholds[crossed] * Scale - progress;
                // Earliest tick at or beyond the threshold, even across a long frame.
                long tick = ElapsedTicks + (distance + rate - 1) / rate;
                events.Add(new PanEvent(Cues[crossed], tick, thresholds[crossed]));
                crossed++;
            }
            progress = next;
            ElapsedTicks = end;
        }

        public bool TryFlip()
        {
            if (Released || FlipAt.HasValue || progress == 0) return false;
            FlipAt = Units;
            events.Add(new PanEvent(Cue.Flipped, ElapsedTicks, Units));
            return true;
        }

        public bool TryRelease(bool outputOccupied)
        {
            if (Released || progress == 0) return false;
            if (outputOccupied)
            {
                events.Add(new PanEvent(Cue.Blocked, ElapsedTicks, Units));
                return false;
            }
            Released = true;
            Power = Heat.Off;
            events.Add(new PanEvent(Cue.Released, ElapsedTicks, Units));
            return true;
        }

        public decimal Score(bool eggPresent = true) => ScoreFor(Requested,eggPresent);

        public decimal ScoreFor(Egg finish,bool eggPresent)
        {
            if (!Released) throw new InvalidOperationException("Release the batch before scoring.");
            decimal flip = FlipAt.HasValue ? Accuracy(FlipAt.Value, FlipTarget) : 0;
            decimal release = eggPresent ? Accuracy(Units, thresholds[finish==Egg.Soft ? 1 : 2]) : 0;
            return (flip + release) / 2;
        }

        private static decimal Accuracy(decimal actual, int target) =>
            Math.Max(0m, 100m - 20m * Math.Abs(actual - target));
    }
}
