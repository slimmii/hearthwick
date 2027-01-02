// How Ansgar and Liv go down (engine-free): the whole ride is worked out before the start, on the same kind of sled and the same snow as the player's, and
// then only played, so every game of a world sees the same one. A rider looks some way ahead along the run, steers for the next flags, lies flat where it
// goes straight and brakes before a bend it is too fast for; one who is less good at it (SledKind.Skill) looks less far, wavers, misses flags and has a
// sled that runs less well. Drive is also what the tools steer a player's sled by.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Sledding.Model
{
    public sealed class SledRide
    {
        /// <summary>A moment of it, every Every seconds.</summary>
        public readonly record struct Moment(float X, float Y, float Z, float Yaw, float Pitch, float Roll, float Speed, float S, bool InAir, bool Flat);
        public const float Every = 0.1f;
        public readonly List<Moment> Way = new();
        /// <summary>When it is at the finish (s), how many flags it took.</summary>
        public float Time;
        public int Flags;
        /// <summary>The fastest it went, the longest it flew, the farthest it came off the middle (for the tests).</summary>
        public float Fastest, Flew, Off;
        public bool Done;

        /// <summary>Where it is, so many seconds after the start.</summary>
        public Moment At(float t)
        {
            if (!(t > 0f)) t = 0f;   // (not off yet: NaN)
            float f = Math.Clamp(t / Every, 0f, Way.Count - 1);
            int i = Math.Min((int)f, Way.Count - 1), j = Math.Min(i + 1, Way.Count - 1);
            Moment a = Way[i], b = Way[j];
            float u = f - i, turn = MathF.IEEERemainder(b.Yaw - a.Yaw, MathF.Tau);
            return new Moment(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u, a.Z + (b.Z - a.Z) * u, a.Yaw + turn * u, a.Pitch + (b.Pitch - a.Pitch) * u, a.Roll + (b.Roll - a.Roll) * u,
                a.Speed + (b.Speed - a.Speed) * u, a.S + (b.S - a.S) * u, a.InAir, a.Flat);
        }
    }

    public static class SledRival
    {
        /// <summary>The places at the start: two rows across the run, the two who ride along on the outside of the first.</summary>
        public static (float S, float D) Lane(int i)
        {
            int row = i / 4, col = i % 4;
            return (-2f - 2.6f * row, (col switch { 0 => -1.2f, 1 => 1.2f, 2 => -3.5f, _ => 3.5f }));
        }
        /// <summary>Theirs, after the players' (who have the middle).</summary>
        public static int LaneOf(int rider) => 2 + rider;
        /// <summary>A player's, by their number in the race.</summary>
        public static int LaneOfPlayer(int i) => i < 2 ? i : i + 2;

        /// <summary>What to do to get down well: for the flags that come next, or the middle.</summary>
        public static SledInput Drive(Sled s, SledRun run, List<SledFlags> flags, int next, float skill, float waver)
        {
            float v = s.Speed, look = 6f + v * (0.35f + 0.3f * skill);
            float to = s.S + look, d = 0f;
            if (next < flags.Count)
            {
                var f = flags[next];
                // (from one pair to the one after: over to it in time)
                if (f.S - s.S < look) { to = MathF.Max(s.S + 4f, f.S); d = f.D; }
                else { float u = Math.Clamp(1.6f - (f.S - s.S) / 40f, 0f, 1f); d = f.D * u; }
            }
            if (to > run.Length) d *= 0.3f;
            var at = run.At(to, d + waver);
            float yaw = MathF.Atan2(-(at.X - s.X), -(at.Z - s.Z));
            float off = MathF.IEEERemainder(yaw - s.Yaw, MathF.Tau);
            float bend = 0f;
            for (float o = 4f; o < 10f + v * 1.3f; o += 4f) bend = MathF.Max(bend, MathF.Abs(run.BendAt(s.S + o)));
            // (how fast a bend can be taken; the better rider knows it better)
            float can = MathF.Sqrt((9f + 7f * skill) / MathF.Max(bend, 0.004f));
            return new SledInput(-off * 3.2f, v < 4f || v < can * (0.72f + 0.2f * skill) && MathF.Abs(off) < 0.16f, v > can && s.S < run.Length);
        }

        /// <summary>The rides of the two who come along. However the run lies, neither is faster than Ahead behind the best there is: they can be beaten.</summary>
        public static SledRide[] Make(SledRun run, Heightfield hf, SledKind k, List<SledFlags> flags, int seed)
        {
            var two = new SledRide[SledKinds.Riders.Length];
            var best = Ride(run, hf, k, flags, 0, 1f, 1);
            System.Threading.Tasks.Parallel.For(0, two.Length, i =>
            {
                float skill = k.Skill - 0.05f * i;
                for (int n = 0; n < 6; n++, skill -= 0.06f) { two[i] = Ride(run, hf, k, flags, LaneOf(i), skill, seed * 31 + i * 7 + n * 101); if (two[i].Time > best.Time + Ahead) break; }
            });
            return two;
        }
        const float Ahead = 0.8f;

        /// <summary>A whole ride, from a place at the start till it stands still past the finish.</summary>
        public static SledRide Ride(SledRun run, Heightfield hf, SledKind k, List<SledFlags> flags, int lane, float skill, int dice)
        {
            const int sub = 6;
            const float dt = SledRide.Every / sub;
            var r = new SledRide();
            var s = new Sled(run, hf) { Waxed = 0.3f + 0.7f * skill };
            float from = SledKinds.StartOf(k, run);
            var (ls, ld) = Lane(lane);
            s.Place(from + ls, ld);
            int next = 0;
            bool flat = false;
            for (int i = 0; i < 2400; i++)
            {
                r.Way.Add(new SledRide.Moment(s.X, s.Y, s.Z, s.Yaw, s.Pitch, s.Roll, s.Speed, s.S, s.InAir, flat));
                if (r.Done && (s.Speed < 0.4f || i * SledRide.Every > r.Time + 9f)) break;
                for (int j = 0; j < sub; j++)
                {
                    float t = i * SledRide.Every + j * dt, was = s.S;
                    float waver = (1f - skill) * 7f * Noise.Fbm(t / 2.6f, dice * 0.37f, dice, 2);
                    var what = r.Done ? new SledInput(Drive(s, run, flags, next, skill, 0f).Steer, false, s.S > run.Length + 24f) : Drive(s, run, flags, next, skill, waver);
                    flat = what.Flat;
                    s.Step(what, dt);
                    if (Took(flags, ref next, was, s)) { r.Flags++; s.Shove(Sled.Push); }
                    r.Fastest = MathF.Max(r.Fastest, s.Speed); r.Flew = MathF.Max(r.Flew, s.AirTime);
                    if (!r.Done) r.Off = MathF.Max(r.Off, MathF.Abs(s.D));
                    if (!r.Done && s.S >= run.Length) { r.Done = true; r.Time = t + dt * (1f - Math.Clamp((s.S - run.Length) / MathF.Max(1e-3f, s.S - was), 0f, 1f)); }
                }
            }
            return r;
        }

        /// <summary>Did it just go between the next flags (they are behind it then, taken or not)?</summary>
        public static bool Took(List<SledFlags> flags, ref int next, float was, Sled s)
        {
            bool took = false;
            while (next < flags.Count && s.S >= flags[next].S) { took |= was < flags[next].S + 0.01f && MathF.Abs(s.D - flags[next].D) < flags[next].Half + 0.1f; next++; }
            return took;
        }
    }
}
