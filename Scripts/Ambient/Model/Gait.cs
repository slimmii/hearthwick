// How a four-legged animal goes (engine-free): which gait, how long each hoof stands, how far it reaches and how often it
// steps all follow from one number, its speed for the length of its legs (V = speed / sqrt(g * leg)), as they do for real
// animals of any size: a walk (four beats), a trot (the diagonal pairs), a canter (three beats) and a gallop (four, and a
// moment in the air) that slide into each other. A hoof on the ground moves back under the body exactly as fast as the body
// goes on, so it stands still in the world. Lengths here are in legs, angles in radians, a stride's phase runs 0..1.
// Sketched in tools/blender_sketch/horserun.py (its class Gait and class Leg are this file). The legs are bent to reach
// their hooves by LegChain.
using System;

namespace Hearthwick.Ambient.Model
{
    public readonly struct Gait
    {
        public const float G = 9.81f;

        /// <summary>The speed for the length of its legs; 0 walk .. 1 trot .. 2 canter .. 3 gallop; the part of a stride a hoof
        /// stands; how far a hoof goes back under the body meanwhile (legs); how much it is going at all (0 standing .. 1).</summary>
        public readonly float V, Kind, Duty, Reach, Go;
        /// <summary>How much of a walk, a trot, any run (canter or gallop) and a gallop it is.</summary>
        public readonly float Walk, Trot, Run, Gallop;

        // when each leg (left fore, right fore, left hind, right hind) lands, for each gait: unwrapped, so one slides into the next
        static readonly float[] Lands = { 0.75f, 0.25f, 0.5f, 0f, 1f, 0.5f, 0.5f, 0f, 0.6f, 0.3f, 0.3f, 0f, 0.55f, 0.42f, 0.12f, 0f };
        readonly float l0, l1, l2, l3;

        public Gait(float v)
        {
            V = v = Math.Max(v, 0f);
            Kind = KindOf(v); Duty = DutyOf(v); Reach = ReachOf(v); Go = Math.Min(v / 0.25f, 1f);
            int i = Math.Min((int)Kind, 2); float f = Kind - i;
            float L(int leg) => Lerp(Lands[i * 4 + leg], Lands[i * 4 + 4 + leg], f);
            l0 = L(0); l1 = L(1); l2 = L(2); l3 = L(3);
            Walk = Clamp01(1f - Kind); Trot = Clamp01(1f - Math.Abs(Kind - 1f)); Run = Clamp01(Kind - 1f); Gallop = Clamp01(Kind - 2f);
        }

        /// <summary>Speed for the length of the legs.</summary>
        public static float Of(float speed, float leg) => Math.Abs(speed) / MathF.Sqrt(G * leg);

        static float KindOf(float v) => v < 1f ? 0f : v < 1.35f ? (v - 1f) / 0.35f : v < 2.3f ? 1f : v < 2.85f ? 1f + (v - 2.3f) / 0.55f : v < 3.7f ? 2f : v < 4.4f ? 2f + (v - 3.7f) / 0.7f : 3f;
        static readonly float[] Dv = { 0f, 0.75f, 1f, 1.35f, 1.8f, 2.3f, 3.2f, 4.7f, 7f }, Dd = { 0.7f, 0.62f, 0.56f, 0.43f, 0.38f, 0.33f, 0.24f, 0.185f, 0.14f };
        static float DutyOf(float v) => Ramp(v, Dv, Dd);
        static float ReachOf(float v) => (1f + 0.07f * Clamp01((v - 2.8f) / 1.8f)) * MathF.Tanh(2.2f * v);

        /// <summary>Strides a second of legs this long at V.</summary>
        public static float Strides(float v, float leg) => (v < 0.01f ? DutyOf(0f) / 2.2f : v * DutyOf(v) / ReachOf(v)) * MathF.Sqrt(G / leg);

        public float LandOf(int leg) => leg switch { 0 => l0, 1 => l1, 2 => l2, _ => l3 };

        /// <summary>A hoof: how far behind (+) its place under the shoulder or the hip, how high over the ground, how far tipped
        /// onto its toe, and whether it carries.</summary>
        public readonly record struct Hoof(float Z, float Y, float Tip, bool Down);

        /// <summary>Where hoof `leg` (left fore, right fore, left hind, right hind) is at ph.</summary>
        public Hoof Foot(int leg, float ph)
        {
            float u = ph - LandOf(leg); u -= MathF.Floor(u);
            bool fore = leg < 2;
            float T = Reach, D = Duty, z0 = -(fore ? 0.04f : 0.02f) * Run, toe = fore ? 0.62f : 0.55f;
            if (u < D)
            {
                float s = u / D;
                return new(z0 + T * (s - 0.5f), 0f, Step((s - 0.66f) / 0.34f) * toe * Go, true);
            }
            // through the air: it leaves and lands at the ground's own speed, folding up on the way
            float t = (u - D) / (1f - D), m = T * (1f - D) / D, g0 = Math.Min(m, 0.55f + 0.35f * Run), g1 = Math.Min(m, 0.4f + 0.5f * Run);
            float t2 = t * t, t3 = t2 * t, h00 = 2f * t3 - 3f * t2 + 1f;
            float z = z0 + T * 0.5f * h00 + g0 * (t3 - 2f * t2 + t) - T * 0.5f * (1f - h00) + g1 * (t3 - t2);
            float lift = (Kind <= 1f ? Lerp(0.13f, 0.2f, Trot) : Lerp(0.2f, 0.3f, Run)) * (fore ? 1f : 0.82f), pk = fore ? 0.42f : 0.38f;
            float a = t < pk ? t / (2f * pk) : 0.5f + (t - pk) / (2f * (1f - pk));
            float y = lift * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * a)), 1.25f);
            float tip = Lerp(toe, 0f, Step(t / 0.12f)) + (1.15f + 0.5f * Run) * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * Clamp01(t / 0.78f))), 1.1f) * (fore ? 1f : 0.8f)
                - 0.16f * MathF.Sin(MathF.PI * Clamp01((t - 0.74f) / 0.26f)) * (1f + Run);
            return new(z, y * Go, tip * Go, false);
        }

        /// <summary>How the trunk goes: its height (legs), its pitch (+ nose up), roll and yaw, how far the back is rounded (+ the
        /// legs gathered under it) and the neck's nod (+ down).</summary>
        public readonly record struct Trunk(float Y, float Pitch, float Roll, float Yaw, float Bend, float Nod);

        public Trunk Body(float ph)
        {
            static float C(float p, float k, float at) => MathF.Cos(MathF.Tau * k * (p - at));
            float r = Run, w = Go * Walk, t = Trot, g = Gallop;
            return new(
                -0.018f * w * C(ph, 2, 0.10f) - 0.028f * t * C(ph, 2, 0.19f) + r * Lerp(0.035f, 0.045f, g) * C(ph, 1, Lerp(0.84f, 0.90f, g)) - 0.02f * w - 0.045f * t - 0.065f * r,
                0.012f * w * C(ph, 2, 0.3f) + 0.012f * t * C(ph, 2, 0f) + r * Lerp(0.10f, 0.075f, g) * C(ph, 1, 0.13f),
                0.022f * w * C(ph, 1, 0.10f) + 0.012f * t * C(ph, 1, 0.1f),
                0.025f * w * C(ph, 1, 0.35f),
                r * Lerp(0.11f, 0.17f, g) * C(ph, 1, Lerp(0.90f, 0.93f, g)),
                0.07f * w * C(ph, 2, 0.48f) + 0.03f * t * C(ph, 2, 0.28f) + r * (0.10f + 0.04f * g) * C(ph, 1, 0.60f));
        }

        // ---- the little sums

        public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Step(float x) { x = Clamp01(x); return x * x * (3f - 2f * x); }
        /// <summary>The value at x of the line through (xs, ys).</summary>
        public static float Ramp(float x, float[] xs, float[] ys)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++) if (x <= xs[i]) return Lerp(ys[i - 1], ys[i], (x - xs[i - 1]) / (xs[i] - xs[i - 1]));
            return ys[^1];
        }
    }

    /// <summary>A leg: three bones in a plane, (y, z) each as it stands (z + behind), that folds by one number: the second turns by
    /// C1 * q against the first, the third by C2 * q, as sinews make a horse's do. Solve gives the turns (about x, + swings the
    /// lower end forward) that bring its end to a place.</summary>
    public sealed class LegChain
    {
        readonly (float Y, float Z) a, b, c;
        readonly float c1, c2, q0, q1, long0, short1;

        public LegChain((float Y, float Z) a, (float Y, float Z) b, (float Y, float Z) c, float c1, float c2, float q0, float q1)
        {
            this.a = a; this.b = b; this.c = c; this.c1 = c1; this.c2 = c2; this.q1 = q1;
            // (it is longest somewhere past straight, not at the very end of its way: counted from there every length is one fold only,
            // or the knee would jump from the one to the other)
            float best = q0;
            for (int i = 1; i <= 100; i++) { float q = q0 + (q1 - q0) * i / 200f; if (Length(q) > Length(best)) best = q; }
            this.q0 = best;
            long0 = Length(best); short1 = Length(q1);
        }

        /// <summary>How long it is stretched as far as it goes.</summary>
        public float Longest => long0;

        public static (float Y, float Z) Turn((float Y, float Z) p, float a)
        {
            float s = MathF.Sin(a), k = MathF.Cos(a);
            return (p.Y * k - p.Z * s, p.Y * s + p.Z * k);
        }

        (float Y, float Z) End(float q)
        {
            var p = Turn(b, c1 * q); var r = Turn(c, c2 * q);
            return (a.Y + p.Y + r.Y, a.Z + p.Z + r.Z);
        }

        float Length(float q) { var e = End(q); return MathF.Sqrt(e.Y * e.Y + e.Z * e.Z); }

        /// <summary>The three bones' turns, and how far short of (y, z) it falls (0: it gets there).</summary>
        public (float A, float B, float C, float Short) Solve(float y, float z)
        {
            float want = MathF.Sqrt(y * y + z * z), d = want, near = long0 * 0.97f, q;
            // (the last bit of the way it straightens ever slower: a leg pulled straight at once snaps its knee)
            if (d > near) d = near + (long0 - near) * (1f - MathF.Exp((near - d) / (long0 - near)));
            if (d >= long0) q = q0;
            else if (d <= short1) q = q1;
            else
            {
                float lo = q0, hi = q1;
                for (int i = 0; i < 14; i++) { float m = (lo + hi) * 0.5f; if (Length(m) > d) lo = m; else hi = m; }
                q = (lo + hi) * 0.5f;
            }
            var e = End(q);
            float t = MathF.Atan2(-z, -y) - MathF.Atan2(-e.Z, -e.Y);
            return (t, t + c1 * q, t + c2 * q, Math.Max(0f, want - MathF.Sqrt(e.Y * e.Y + e.Z * e.Z)));
        }
    }
}
