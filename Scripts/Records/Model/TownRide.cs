// One ride on the record keeper's steed (engine-free): the start that is counted down, the clock, which rings were ridden through, and
// when it is over: back at the keeper's after the last ring (the tour), or at that ring (a race to one town). The clock is the racer's own game's: the time its physics went on while they rode, so a slow connection costs
// nobody a second.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Records.Model
{
    public enum RidePhase { Counting, Riding, Home }

    public sealed class TownRide
    {
        /// <summary>Three, two, one: so long before the clock starts (seconds).</summary>
        public const float CountFrom = 3f;
        /// <summary>The way as the crow flies is ridden no faster than this (m/s): what the authority takes for true.</summary>
        public const float Fastest = 19f;

        public readonly IReadOnlyList<TownRing> Rings;
        public readonly P2 Finish;
        /// <summary>It ends at the last ring: nobody need come back.</summary>
        public readonly bool OneWay;
        readonly bool[] passed;
        /// <summary>When each ring was ridden through (seconds on the clock).</summary>
        readonly float[] at;
        float count = CountFrom;
        double time;
        P2 last;

        public TownRide(IReadOnlyList<TownRing> rings, P2 finish, P2 from, bool oneWay = false) { Rings = rings; Finish = finish; OneWay = oneWay; passed = new bool[rings.Count]; at = new float[rings.Count]; last = from; }

        public RidePhase Phase { get; private set; } = RidePhase.Counting;
        public int Done { get; private set; }
        public bool AllDone => Done == Rings.Count;
        public bool Passed(int i) => passed[i];
        public float PassedAt(int i) => at[i];
        /// <summary>Seconds to go before the start.</summary>
        public float Count => MathF.Max(0f, count);
        /// <summary>Seconds on the clock; and as they are written down.</summary>
        public double Time => time;
        public int Hundredths => Math.Max(1, (int)Math.Floor(time * 100.0));

        /// <summary>For tests: so many seconds more on the clock.</summary>
        public void Add(double seconds) { if (Phase == RidePhase.Riding) time += Math.Max(0.0, seconds); }

        /// <summary>The ring just ridden through, or -1.</summary>
        public int Step(double dt, P2 now, float reach = 1.2f)
        {
            if (Phase == RidePhase.Home) return -1;
            if (Phase == RidePhase.Counting)
            {
                last = now;
                if ((count -= (float)dt) <= 0f) Phase = RidePhase.Riding;
                return -1;
            }
            time += dt;
            var was = last;
            last = now;
            // (a leap across the world is no ride through anything)
            if ((now - was).Length > 12f) was = now;
            for (int i = 0; i < Rings.Count; i++)
            {
                if (passed[i] || !Rings[i].Through(was, now, reach)) continue;
                passed[i] = true;
                at[i] = (float)time;
                Done++;
                if (OneWay && AllDone) Phase = RidePhase.Home;
                return i;
            }
            if (AllDone && (now - Finish).Length <= RecordSpot.Home) Phase = RidePhase.Home;
            return -1;
        }

        /// <summary>The nearest ring still to do (-1: none) as the crow flies.</summary>
        public int Nearest(P2 from, out float dist)
        {
            int best = -1; dist = float.MaxValue;
            for (int i = 0; i < Rings.Count; i++)
                if (!passed[i] && (Rings[i].At - from).Length is float d && d < dist) { dist = d; best = i; }
            return best;
        }

        /// <summary>Can so long a way have been ridden in so many hundredths?</summary>
        public static bool Possible(int hundredths, float shortest) => hundredths / 100f * Fastest >= shortest - 2f * RecordSpot.Home;
    }
}
