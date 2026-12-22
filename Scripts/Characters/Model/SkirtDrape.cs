// How a long skirt goes with the legs under it (engine-free). It hangs in four panels, a front and a back one before and
// behind either leg, each on two hinges: at the waist and at the height of the knee. A panel hangs down as it was cut, until
// a knee, a shin or a boot comes against it: then it is pushed out just as far as that needs and falls back a little later.
// Its neighbour goes half along, as one cloth does. Lengths are the figure's own, y up from the skirt's pivot (0.06 over the
// hips), z + behind; angles from hanging straight down, + outward. The mesh's bones are CharacterRig's.
using System;

namespace Hearthwick.Characters.Model
{
    public sealed class SkirtDrape
    {
        /// <summary>The panels: front left, front right, back left, back right; each has an upper and a lower bone, after bone 0 that stays put.</summary>
        public const int Panels = 4, Bones = 1 + 2 * Panels;
        /// <summary>The height of the lower hinge.</summary>
        public const float Knee = -0.21f;
        /// <summary>Where the legs hang from (the skirt's pivot is 0.06 over the hips, the legs' 0.02).</summary>
        const float HipY = -0.04f;
        public const float KneeR = 0.076f, ThighR = 0.08f, AnkleR = 0.07f, FootR = 0.055f;

        readonly float z0, l1, l2, r1, r2;
        readonly float[] a1 = new float[Panels], a2 = new float[Panels];

        /// <summary>How far before (and behind) its pivot the skirt is at the waist, at the lower hinge and at the hem, and how low that is.</summary>
        public SkirtDrape(float waist, float knee, float hem, float hemY)
        {
            z0 = waist;
            float d1 = knee - waist, d2 = hem - knee, h2 = Knee - hemY;
            r1 = MathF.Atan2(d1, -Knee); l1 = MathF.Sqrt(d1 * d1 + Knee * Knee);
            r2 = MathF.Atan2(d2, h2); l2 = MathF.Sqrt(d2 * d2 + h2 * h2);
            KneeOut = knee;
            for (int p = 0; p < Panels; p++) { a1[p] = r1; a2[p] = r2; }
        }

        public readonly float KneeOut;
        public float Waist => z0;
        static float Out(int panel) => panel < 2 ? -1f : 1f;

        /// <summary>A leg's joints as the rig has them: the thigh forward +, the knee bent -, the ankle.</summary>
        public readonly record struct Leg(float Thigh, float Bend, float Ankle);

        /// <summary>How a panel's bones are turned from how they stand (about x), and where its lower hinge is (y, z).</summary>
        public (float Upper, float Lower, float Y, float Z) Panel(int p) =>
            (-Out(p) * (a1[p] - r1), -Out(p) * (a2[p] - r2), -l1 * MathF.Cos(a1[p]), Out(p) * (z0 + l1 * MathF.Sin(a1[p])));

        /// <summary>How far it is spread by the legs, 0 .. about 1: so much wider it is too.</summary>
        public float Spread { get { float m = 0f; for (int p = 0; p < Panels; p++) m = MathF.Max(m, MathF.Max(a1[p] - r1, 0.8f * (a2[p] - r2))); return MathF.Min(1f, m); } }

        /// <summary>The hem's middle of a panel (y, z).</summary>
        public (float Y, float Z) Hem(int p) { var (_, _, y, z) = Panel(p); return (y - l2 * MathF.Cos(a2[p]), z + Out(p) * l2 * MathF.Sin(a2[p])); }

        /// <summary>The leg's round parts (y, z, radius): thigh, knee, shin, ankle, heel, toe.</summary>
        public static void Round(in Leg g, Span<(float Y, float Z, float R)> c)
        {
            float t = g.Thigh, s = t + g.Bend, f = s + g.Ankle;
            (float Y, float Z) At((float Y, float Z) from, float a, float y, float z) => (from.Y + y * MathF.Cos(a) - z * MathF.Sin(a), from.Z + y * MathF.Sin(a) + z * MathF.Cos(a));
            var hip = (HipY, 0f); var knee = At(hip, t, -Stride.Thigh, 0f); var ankle = At(knee, s, -Stride.Shin, 0f);
            var th = At(hip, t, -0.6f * Stride.Thigh, 0f); var sh = At(knee, s, -0.55f * Stride.Shin, 0f); var heel = At(ankle, f, Stride.Sole + 0.05f, 0.035f); var toe = At(ankle, f, Stride.Sole + 0.045f, -0.1f);
            c[0] = (th.Y, th.Z, ThighR); c[1] = (knee.Y, knee.Z, KneeR); c[2] = (sh.Y, sh.Z, 0.5f * (KneeR + AnkleR)); c[3] = (ankle.Y, ankle.Z, AnkleR); c[4] = (heel.Y, heel.Z, FootR); c[5] = (toe.Y, toe.Z, FootR);
        }

        /// <summary>How far out a cloth this long from (y, z) must hang to clear the leg's round parts, over `hang`.</summary>
        static float Clear(ReadOnlySpan<(float Y, float Z, float R)> c, float y, float z, float side, float len, float hang)
        {
            float need = hang;
            foreach (var (cy, cz, r) in c)
            {
                // (the cloth goes round it, so before its outer side it comes less far than in the middle,
                // nor lies as high over a leg that is lifted)
                float o = MathF.Max(cz * side, cz * side * 1.2f) - z * side, down = y - cy, d = MathF.Sqrt(o * o + down * down), lifted = Math.Clamp(o / MathF.Max(d, 1e-4f), 0f, 1f);
                float a = MathF.Atan2(o, down) + MathF.Asin(MathF.Min(1f, (r + 0.05f * lifted * lifted) / MathF.Max(d, 1e-4f)));
                // (what is past its hem comes out from under it)
                float w = Math.Clamp((len + 0.1f - d) / 0.06f, 0f, 1f);
                if (a < 2.6f && a > hang) need = MathF.Max(need, hang + (a - hang) * w);
            }
            return need;
        }

        /// <summary>A moment on: the legs, how far the wind of going presses it back, how far falling (or a turn) spreads it, how much
        /// it goes with the legs at all (0: as it was cut).</summary>
        public void Step(float dt, in Leg left, in Leg right, float back, float spread, float on)
        {
            Span<(float Y, float Z, float R)> cl = stackalloc (float, float, float)[6], cr = stackalloc (float, float, float)[6];
            Round(left, cl); Round(right, cr);
            Span<float> n1 = stackalloc float[Panels], n2 = stackalloc float[Panels];
            for (int p = 0; p < Panels; p++)
            {
                var c = p % 2 == 0 ? cl : cr;
                n1[p] = MathF.Min(1.6f, Clear(c, 0f, Out(p) * z0, Out(p), l1, r1 + Out(p) * back + spread));
            }
            Span<float> m1 = stackalloc float[Panels];
            for (int p = 0; p < Panels; p++) m1[p] = MathF.Max(n1[p], r1 + 0.6f * (n1[p ^ 1] - r1));
            for (int p = 0; p < Panels; p++)
            {
                var c = p % 2 == 0 ? cl : cr; float a = m1[p];
                float hang = r2 + (0.05f - r2) * Math.Clamp(a - r1, 0f, 1f) + Out(p) * back * 1.3f + spread;
                n2[p] = MathF.Min(1.5f, Clear(c, -l1 * MathF.Cos(a), Out(p) * (z0 + l1 * MathF.Sin(a)), Out(p), l2, hang));
            }
            for (int p = 0; p < Panels; p++)
            {
                Ease(ref a1[p], r1 + (m1[p] - r1) * on, dt);
                Ease(ref a2[p], r2 + (MathF.Max(n2[p], r2 + 0.6f * (n2[p ^ 1] - r2)) - r2) * on, dt);
            }
            static void Ease(ref float a, float to, float dt) => a += (to - a) * (1f - MathF.Exp(-dt * (to > a ? 60f : 15f)));
        }

        /// <summary>How much of each bone a point of the skirt goes along with; half: how far before the pivot the skirt is at its height.</summary>
        public static void Weigh(float x, float y, float z, float half, Span<float> w)
        {
            w.Clear();
            float still = S((y + 0.06f) / 0.07f), low = S((Knee + 0.045f - y) / 0.09f), front = S((-z / MathF.Max(half, 0.01f) + 0.42f) / 0.84f), right = S((x + 0.06f) / 0.12f);
            w[0] = still;
            for (int p = 0; p < Panels; p++)
            {
                float q = (1f - still) * (p < 2 ? front : 1f - front) * (p % 2 == 1 ? right : 1f - right);
                w[1 + 2 * p] = q * (1f - low); w[2 + 2 * p] = q * low;
            }
            static float S(float v) { v = Math.Clamp(v, 0f, 1f); return v * v * (3f - 2f * v); }
        }
    }
}
