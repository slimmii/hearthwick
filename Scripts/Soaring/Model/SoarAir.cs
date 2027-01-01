// The air of a contest (engine-free): columns of rising air in a fan before the platform, a band of them every so many metres, from the seed, the
// day and the flight, so a flight is the same for everybody on that day and another one tomorrow. Whoever flies through one is carried up for a few
// seconds, once; it is spent for them, not for the other. In the harder flights the columns wander from side to side, by the seconds since the leap.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Soaring.Model
{
    public sealed class Updraft
    {
        public int Index, Band;
        /// <summary>Its middle, the way it wanders, how far, and when.</summary>
        public P2 At, Side;
        public float Drift, Period, Phase, Wide;
        /// <summary>About how high somebody who flies well is when they get there, and the ground under it.</summary>
        public float Height, Ground;
        public P2 Now(float t) => Drift <= 0f ? At : At + Side * (Drift * MathF.Sin(MathF.Tau * (t / Period + Phase)));
        public bool In(float x, float z, float t) { var p = Now(t); float dx = x - p.X, dz = z - p.Z; return dx * dx + dz * dz < Wide * Wide; }
    }

    public sealed class SoarAir
    {
        /// <summary>The first band lies so far off, the next ones so much farther each.</summary>
        public const float First = 210f, Step = 255f;
        /// <summary>How fast a column carries one up (m/s), and for how long: full, then easing off.</summary>
        public const float Rise = 10f, Full = 1.5f, Ease = 1f;
        /// <summary>The lift so many seconds after flying into one.</summary>
        public static float Lift(float since) => since < 0f || since >= Full + Ease ? 0f : since < Full ? Rise : Rise * (1f - (since - Full) / Ease);

        public readonly SoarKind Kind;
        public readonly List<Updraft> All = new();
        public int Bands { get; private set; }

        public SoarAir(SoarKind kind) { Kind = kind; }

        public static SoarAir Make(SoarSpot spot, SoarKind kind, Heightfield hf, int seed, int day)
        {
            var air = new SoarAir(kind);
            var dice = new Random(unchecked(seed * 7919 + day * 104729 + Array.IndexOf(SoarKinds.All, kind) * 1299709 + 31));
            float R() => (float)dice.NextDouble();
            P2 lip = spot.Lip, way = spot.Way, side = way.Right;
            for (int band = 0; ; band++)
            {
                float far = First + band * Step;
                if (far > 3300f) break;
                float half = MathF.Min(0.5f, 0.2f + 0.05f * band);      // (radians to either side)
                const int n = 3;
                int had = air.All.Count;
                for (int i = 0; i < n; i++)
                {
                    // (one in each third of the fan, so they never stand in a heap)
                    float a = half * ((i + 0.15f + 0.7f * R()) / n * 2f - 1f), d = far + 46f * (R() - 0.5f), phase = R(), period = 15f + 9f * R();
                    P2 dir = way * MathF.Cos(a) + side * MathF.Sin(a), at = lip + dir * d;
                    if (!WorldLayout.Inside(at.X, at.Z, WorldLayout.EdgeMargin + 50f) || WorldLayout.Storm(at.X, at.Z) > 0.03f) continue;
                    float ground = SoarRival.Ground(hf, at.X, at.Z), high = spot.Floor - 6f - d * 0.14f;
                    // (where the mountain itself stands in the way there is none)
                    if (ground > spot.Floor - 12f - d * 0.1f || WorldLayout.Hold?.Near(at.X, at.Z, 60f) == true) continue;
                    air.All.Add(new Updraft { Index = air.All.Count, Band = band, At = at, Side = dir.Right, Drift = kind.Drift, Period = period, Phase = phase, Wide = kind.Wide, Ground = ground, Height = MathF.Max(ground + 24f, high) });
                }
                if (air.All.Count > had) air.Bands = band + 1;
            }
            return air;
        }
    }

    /// <summary>What one flyer has had of the air.</summary>
    public sealed class SoarLift
    {
        readonly HashSet<int> spent = new();
        float since = float.MaxValue;
        public int Caught => spent.Count;
        public bool Spent(Updraft u) => spent.Contains(u.Index);
        /// <summary>A step at a place, so many seconds after the leap: the lift there, and the column they just flew into (or null).</summary>
        public float Step(SoarAir air, float x, float z, float t, float dt, out Updraft into)
        {
            into = null;
            since += dt;
            foreach (var u in air.All)
                if (!spent.Contains(u.Index) && u.In(x, z, t)) { spent.Add(u.Index); since = 0f; into = u; }
            return SoarAir.Lift(since);
        }
    }
}
