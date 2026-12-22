// How a person walks and runs (engine-free): where each foot is, how high the hips ride and how fast the steps come, all from
// the speed. A foot on the ground stays where it is: it comes down on its heel, rolls over the flat sole and pushes off from
// the ball, and it goes back under the body exactly as fast as the body goes on. Slow, one foot is always down and the hips
// are highest over it (a walk); from about 1.6 m/s both are off the ground in between and the hips are lowest over the foot
// that carries (a run), the heel flicks up behind and the knee comes up in front. The legs are bent to reach the feet by
// Leg. Lengths are the figure's own (unscaled), z + behind, y up from the ground, angles in radians, a foot's pitch + toes
// up. Phase 0 is the left foot landing, 0.5 the right.
using System;

namespace Hearthwick.Characters.Model
{
    public readonly struct Stride
    {
        /// <summary>The leg: hip to knee, knee to ankle; the hip's pivot and the sole under the ankle, standing (CharacterParts has the same).</summary>
        public const float Thigh = 0.17f, Shin = 0.14f, Pivot = 0.42f, Sole = -(Pivot - Thigh - Shin), Reach = Thigh + Shin;
        /// <summary>Under the ankle: the heel's rolling point and the ball of the foot (z).</summary>
        const float HeelZ = 0.05f, BallZ = -0.12f;

        /// <summary>Steps of one foot a second; the part of a stride it is down; how far it goes back under the body meanwhile;
        /// 0 a walk .. 1 a run; 0 none .. 1 all of a sprint.</summary>
        public readonly float Cadence, Duty, Length, Run, Sprint;
        readonly float g, wade, held;

        static readonly float[] V = { 0f, 0.8f, 1.3f, 2.6f, 5.6f, 8.2f, 12f }, F = { 1.45f, 1.85f, 2.1f, 2.25f, 2.55f, 2.95f, 3.6f }, Far = { 0.30f, 0.33f, 0.345f, 0.36f, 0.41f, 0.44f, 0.46f };

        /// <summary>At this speed (for its size); go: 0 standing .. 1 going, eased; wade: 0 .. 1 knee deep in water; held: 0 .. 1 the
        /// legs held in by a long skirt, so the heels do not fly up behind.</summary>
        public Stride(float speed, float go, float wade = 0f, float held = 0f)
        {
            speed = Math.Max(speed, 0f); g = go; this.wade = wade; this.held = held;
            Cadence = Ramp(speed, V, F);
            // as long a step as the legs have, as long on the ground as that takes
            Length = Math.Min(speed * 0.63f / Cadence, Ramp(speed, V, Far));
            Duty = speed < 0.01f ? 0.63f : Math.Clamp(Length * Cadence / speed, 0.08f, 0.63f);
            Run = Step((speed - 1.3f) / 1.1f); Sprint = Step((speed - 4.5f) / 3.5f);
        }

        /// <summary>A foot: its ankle behind (+) the hips, its height, the foot's pitch, and whether it carries.</summary>
        public readonly record struct Foot(float Z, float Y, float Pitch, bool Down);

        /// <summary>How high the ankle is over a foot pitched so, its lowest point on the ground.</summary>
        public static float Contact(float pitch)
        {
            float c = MathF.Cos(pitch), s = MathF.Sin(pitch);
            return pitch >= 0f ? -(Sole * c - HeelZ * s) : -(Sole * c - BallZ * s);
        }

        /// <summary>How far the ankle moves (z) as the foot tips over its heel or its ball, that point staying where it is.</summary>
        static float Roll(float pitch)
        {
            float c = MathF.Cos(pitch), s = MathF.Sin(pitch), at = pitch >= 0f ? HeelZ : BallZ;
            return at - (Sole * s + at * c);
        }

        /// <summary>The foot `u` of a stride after it landed.</summary>
        public Foot At(float u)
        {
            u -= MathF.Floor(u);
            float heel = Lerp(0.26f, 0.05f, Run), toe = Lerp(0.55f, 0.72f, Run) + 0.1f * Sprint, off = Lerp(0.028f, 0.05f, Run);
            float half = Length * 0.5f;
            if (u < Duty)
            {
                float t = u / Duty, p = (heel * (1f - Step(t / 0.28f)) - toe * Step((t - 0.52f) / 0.48f)) * g;
                return new((-half + Length * t + off) * g + Roll(p), Contact(p), p, true);
            }
            {
                // through the air: up behind, through under the hips, out in front, down
                float t = (u - Duty) / (1f - Duty), r = Run, s = Sprint;
                float z0 = half + off + Roll(-toe), z1 = -half + off + Roll(heel), y0 = Contact(-toe), y1 = Contact(heel);
                float kick = Lerp(0.155f, 0.235f, r) + 0.05f * s, pass = Lerp(0.15f, 0.20f, r) + 0.03f * s, knee = Lerp(0.13f, 0.165f, r) + 0.035f * s;
                kick -= 0.08f * held * r; pass -= 0.03f * held * r; knee -= 0.03f * held * r;
                float z = Curve(t, z0, Lerp(0.085f, 0.15f, r) + 0.02f * s - 0.02f * held * r, Lerp(-0.01f, 0.0f, r), z1 - Lerp(0.02f, 0.035f, r) - 0.02f * s, z1, 0.10f + 0.25f * r, 0.15f + 0.30f * r);
                float y = Curve(t, y0, kick, pass, knee, y1, 0.12f + 0.25f * r, -0.05f - 0.15f * r) + 0.05f * wade * MathF.Sin(MathF.PI * t);
                float p = Curve(t, -toe, -toe - Lerp(0.05f, 0.45f - 0.4f * held, r), Lerp(-0.30f, -0.60f, r), Lerp(0.12f, -0.02f, r), heel, -0.6f, 0.2f);
                y = Math.Max(y, Contact(p));    // (the toes never through the ground)
                float down = -Sole;
                return new(z * g, down + (Math.Max(y, 0f) - down) * g, p * g, false);
            }
        }

        /// <summary>How high the hips' pivot rides at phase u (the two feet as they are then).</summary>
        public float Hips(float u, in Foot l, in Foot r)
        {
            // a walk: over the straight leg like a stilt; a run: down onto the leg that lands and up off it
            float walk = Pivot - 0.010f - 0.012f * (1f + MathF.Cos(MathF.Tau * 2f * (u - 0.03f)));
            float up = Lerp(0.022f, 0.034f, Step((Cadence - 2.2f) / 0.5f));
            float run = Pivot - 0.030f - 0.012f * Sprint - up * MathF.Cos(MathF.Tau * 2f * (u - Duty * 0.5f));
            float h = Lerp(walk, run, Run);
            h = Lerp(Pivot, h, g);
            // (never higher than the leg that carries is long)
            const float R = Reach - 0.002f;
            foreach (var f in stackalloc[] { l, r })
                if (f.Down) h = Math.Min(h, f.Y + MathF.Sqrt(Math.Max(R * R - f.Z * f.Z, 0.0001f)));
            return h;
        }

        /// <summary>The leg from a hip to its ankle dz behind and dy (negative) below it: the thigh's pitch (+ knee forward) and the knee's bend.</summary>
        public static (float Thigh, float Knee) Leg(float dz, float dy)
        {
            float d = Math.Clamp(MathF.Sqrt(dz * dz + dy * dy), 0.08f, Reach - 1e-4f);
            float knee = MathF.PI - MathF.Acos(Math.Clamp((Thigh * Thigh + Shin * Shin - d * d) / (2f * Thigh * Shin), -1f, 1f));
            float open = MathF.Acos(Math.Clamp((Thigh * Thigh + d * d - Shin * Shin) / (2f * Thigh * d), -1f, 1f));
            return (MathF.Atan2(-dz, -dy) + open, knee);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float Step(float x) { x = Math.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }
        static float Ramp(float x, float[] xs, float[] ys)
        {
            for (int i = 1; i < xs.Length; i++) if (x <= xs[i]) return Lerp(ys[i - 1], ys[i], (x - xs[i - 1]) / (xs[i] - xs[i - 1]));
            return ys[^1];
        }

        /// <summary>A smooth way through five values at 0, 0.25, 0.52, 0.78 and 1, leaving and arriving at so much a unit of t.</summary>
        static float Curve(float t, float a, float b, float c, float d, float e, float go, float come)
        {
            ReadOnlySpan<float> x = stackalloc[] { 0f, 0.25f, 0.52f, 0.78f, 1f }, y = stackalloc[] { a, b, c, d, e };
            ReadOnlySpan<float> m = stackalloc[] { go, (c - a) / 0.52f, (d - b) / 0.53f, (e - c) / 0.48f, come };
            int i = t < 0.25f ? 0 : t < 0.52f ? 1 : t < 0.78f ? 2 : 3;
            float h = x[i + 1] - x[i], s = (t - x[i]) / h, s2 = s * s, s3 = s2 * s;
            return (2f * s3 - 3f * s2 + 1f) * y[i] + (s3 - 2f * s2 + s) * h * m[i] + (3f * s2 - 2f * s3) * y[i + 1] + (s3 - s2) * h * m[i + 1];
        }
    }
}
