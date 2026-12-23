// The nereids of Pearlspire as carved statues (sketched in tools/blender_sketch/nereidstatue.py, which this mirrors field for
// field): not a player's body made of marble but a figure sculpted as a whole, the surface of a field (Art/SurfaceNets.cs, as the
// horse's skin is). She is one of the game's own people in stone: the same large, softly squared head with its features where
// theirs are (Characters/HeadShape.cs), thick sculpted locks, a small sturdy body, hardly any anatomy; only statelier: the head
// a quarter smaller on a longer trunk, her eyes closed. A gown pinned on the shoulders and caught by a gilt cord under the
// breast falls in deep folds over the top of a scaled tail with a ribbed fluke; hands with fingers; a rock to sit on. The great
// ones have a mantle down their backs, a queen a crown of scallops. Her pieces (body, fluke, head, hands, rock) are sculpted
// apart, head and hands finer, each closed; they overlap where they meet. Carving.cs makes meshes of them.
// Units are rig units: her hips at y = 0, shoulders 0.36, the head's middle 0.585, its crown 0.75, the rock's foot at -0.62; she
// looks along -Z. Side 0 is her left (x < 0), side 1 her right. Pure arithmetic: any thread.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Nereids
{
    /// <summary>How she is posed: a pearl in a shell in both hands before her, seated (Lamp); a conch at her lips, a trident upright
    /// in her other hand, seated (Conch); standing in a long gown with a pearl, an arch on her head (Gate); seated with a hand on
    /// the great trident's shaft, pouring the sea out of a shell (Bearer).</summary>
    public enum NereidPose { Lamp, Conch, Gate, Bearer }

    public sealed class NereidSculpt
    {
        /// <summary>The rock's foot; the lip of the shell a bearer pours from.</summary>
        public const float Foot = -0.62f;
        public static readonly Vector3 Pour = new(0.4f, 0.325f, -0.4f);

        const float Upper = 0.17f, Fore = 0.155f;                 // the arm's bones
        const float HA = 0.177f, HB = 0.165f, HC = 0.159f;        // the head's half sizes (HeadShape's, times 0.61)
        const float Folds = 11f;                                  // the gown's folds, all round
        const int Samples = 72;                                   // along the tail
        static readonly int[] Sides = { -1, 1 };

        // the tail's spine, seated; a bearer's goes out to her side and its fluke stands up there; a gate's is a column
        static readonly Vector3[] Seated = { V(0, 0.05f, 0), V(0, -0.12f, -0.05f), V(0.05f, -0.3f, -0.16f), V(0.19f, -0.47f, -0.23f), V(0.4f, -0.54f, -0.22f), V(0.58f, -0.5f, -0.12f), V(0.67f, -0.37f, 0), V(0.69f, -0.19f, 0.07f) };
        static readonly Vector3[] Bearing = { V(0, 0.05f, 0), V(0.03f, -0.12f, -0.06f), V(0.12f, -0.31f, -0.14f), V(0.27f, -0.46f, -0.13f), V(0.44f, -0.5f, -0.03f), V(0.56f, -0.41f, 0.07f), V(0.61f, -0.24f, 0.13f), V(0.6f, -0.04f, 0.15f) };
        static readonly Vector3[] Standing = { V(0, 0.05f, 0), V(0, -0.2f, -0.01f), V(0, -0.5f, 0), V(0.02f, -0.8f, 0.02f), V(0.04f, -1.1f, 0.05f), V(0.05f, -1.4f, 0.08f) };
        // (how far along, half its width, half its depth)
        static readonly (float T, float X, float Z)[] TailR = { (0f, 0.136f, 0.098f), (0.12f, 0.134f, 0.098f), (0.3f, 0.116f, 0.088f), (0.55f, 0.086f, 0.066f), (0.82f, 0.06f, 0.049f), (1f, 0.042f, 0.035f) };

        public readonly NereidPose Pose;
        public readonly bool Queen;
        readonly int seed;
        readonly float shift, tilt, twist;
        readonly Basis head, headInv;
        readonly Vector3 neck0, neck;

        /// <summary>One hand: the wrist, the way the fingers point, the palm's way out, toward the thumb.</summary>
        public sealed class Hand
        {
            public Vector3 Wrist, Finger, Palm, Thumb;
            internal float Curl, Spread;
            internal Basis Inv;
            internal readonly List<(Vector3[] P, float[] R)> Digits = new();
        }

        public readonly Hand[] Hands = new Hand[2];
        public readonly Vector3[] Shoulders = new Vector3[2], Elbows = new Vector3[2];
        /// <summary>Where her lips are, and the way the conch points from them.</summary>
        public readonly Vector3 Lips;
        public static readonly Vector3 ConchWay = V(0.62f, -0.2f, -0.76f).Normalized();

        readonly Vector3[] sp = new Vector3[Samples], sT = new Vector3[Samples], sX = new Vector3[Samples], sF = new Vector3[Samples];
        readonly float[] arc = new float[Samples], rx = new float[Samples], rz = new float[Samples], rows = new float[Samples];
        readonly float length;
        readonly List<Lock> locks = new();
        readonly List<Leaf> crown = new();
        readonly (Vector3[] P, float[] R)[] brows = new (Vector3[], float[])[2];

        sealed class Lock { public Vector3 Lo, Hi; public readonly List<(Vector3[] P, float[] R)> Strands = new(); }
        struct Leaf { public Vector3 At, T, Up, Out; public float R; }

        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static float Smin(float a, float b, float k) => SurfaceNets.Join(a, b, k);
        static float Smax(float a, float b, float k) => -SurfaceNets.Join(-a, -b, k);
        static float Ell(Vector3 p, Vector3 c, Vector3 r) => SurfaceNets.Ellipsoid(p, c, r);
        static float SS(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        static float Bump(float x, float c, float w) { float q = (x - c) / w; return q * q > 24f ? 0f : MathF.Exp(-q * q); }
        static float Sq(float x) => x * x;
        static float Frac(float x) => x - MathF.Floor(x);

        static float Cone(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, qx = p.X - a.X, qy = p.Y - a.Y, qz = p.Z - a.Z;
            float t = Math.Clamp((qx * dx + qy * dy + qz * dz) / (dx * dx + dy * dy + dz * dz), 0f, 1f);
            qx -= dx * t; qy -= dy * t; qz -= dz * t;
            return MathF.Sqrt(qx * qx + qy * qy + qz * qz) - (ra + (rb - ra) * t);
        }

        static float Chain(Vector3 p, Vector3[] at, float[] r, float k = 0f)
        {
            float d = Cone(p, at[0], at[1], r[0], r[1]);
            for (int i = 1; i + 1 < at.Length; i++) { float e = Cone(p, at[i], at[i + 1], r[i], r[i + 1]); d = k > 0f ? Smin(d, e, k) : MathF.Min(d, e); }
            return d;
        }

        /// <summary>A smooth noise, 0..1, f cells a unit.</summary>
        public static float Noise(Vector3 p, float f, int seed)
        {
            float x = p.X * f, y = p.Y * f, z = p.Z * f;
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y), iz = (int)MathF.Floor(z);
            x -= ix; y -= iy; z -= iz;
            x = x * x * (3f - 2f * x); y = y * y * (3f - 2f * y); z = z * z * (3f - 2f * z);
            float At(int a, int b, int c)
            {
                unchecked
                {
                    uint h = (uint)(ix + a) * 374761393u + (uint)(iy + b) * 668265263u + (uint)(iz + c) * 1274126177u + (uint)seed * 2246822519u;
                    h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                    return (h & 0xFFFFFF) / (float)0x1000000;
                }
            }
            float x00 = Mathf.Lerp(At(0, 0, 0), At(1, 0, 0), x), x10 = Mathf.Lerp(At(0, 1, 0), At(1, 1, 0), x);
            float x01 = Mathf.Lerp(At(0, 0, 1), At(1, 0, 1), x), x11 = Mathf.Lerp(At(0, 1, 1), At(1, 1, 1), x);
            return Mathf.Lerp(Mathf.Lerp(x00, x10, y), Mathf.Lerp(x01, x11, y), z);
        }

        /// <summary>n points along a Catmull-Rom curve through ctrl, about evenly spaced.</summary>
        static Vector3[] Curve(IList<Vector3> ctrl, int n)
        {
            var dense = new List<Vector3>();
            for (int i = 0; i + 1 < ctrl.Count; i++)
            {
                Vector3 a = ctrl[Math.Max(0, i - 1)], b = ctrl[i], c = ctrl[i + 1], d = ctrl[Math.Min(ctrl.Count - 1, i + 2)];
                for (int k = 0; k < 24; k++) { float t = k / 24f; dense.Add((b * 2f + (c - a) * t + (a * 2f - b * 5f + c * 4f - d) * t * t + (b * 3f - a - c * 3f + d) * t * t * t) * 0.5f); }
            }
            dense.Add(ctrl[^1]);
            var L = new float[dense.Count];
            for (int i = 1; i < L.Length; i++) L[i] = L[i - 1] + dense[i].DistanceTo(dense[i - 1]);
            var res = new Vector3[n];
            for (int k = 0, j = 0; k < n; k++)
            {
                float u = L[^1] * k / (n - 1);
                while (j < dense.Count - 2 && L[j + 1] < u) j++;
                res[k] = dense[j].Lerp(dense[j + 1], Mathf.Min(1f, (u - L[j]) / Mathf.Max(1e-9f, L[j + 1] - L[j])));
            }
            return res;
        }

        /// <summary>Where the elbow is, the shoulder at s, the wrist at w, the elbow bent toward pole.</summary>
        static Vector3 Elbow(Vector3 s, Vector3 w, Vector3 pole)
        {
            var d = w - s;
            float len = d.Length(), l2 = Math.Clamp(len, MathF.Abs(Upper - Fore) + 1e-3f, Upper + Fore - 1e-3f);
            var u = d / len;
            float a = (Upper * Upper - Fore * Fore + l2 * l2) / (2f * l2), h = MathF.Sqrt(MathF.Max(Upper * Upper - a * a, 0f));
            return s + u * a + (pole - u * pole.Dot(u)).Normalized() * h;
        }

        public NereidSculpt(NereidPose pose, int seed, bool queen = false)
        {
            (Pose, this.seed, Queen) = (pose, seed, queen);
            float Jit(int k) => Faceted.H(seed, k) - 0.5f;
            // how her trunk stands: the ribs' shift, the shoulders' tilt (degrees, + her right one down), their turn
            (shift, tilt, twist) = pose switch { NereidPose.Lamp => (-0.014f, 4f, 3f), NereidPose.Conch => (-0.012f, 4f, 6f), NereidPose.Gate => (0.01f, 2f, 0f), _ => (-0.018f, 6f, 5f) };
            // the head: how it is bowed (+ down), turned (+ to her right) and tipped
            var (bow, turn, roll) = pose switch { NereidPose.Lamp => (11f, 7f, 4f), NereidPose.Conch => (-7f, 6f, 0f), NereidPose.Gate => (3f, 0f, 0f), _ => (7f, 13f, 4f) };
            if (pose != NereidPose.Gate) { turn += 8f * Jit(1); bow += 4f * Jit(2); }
            head = new Basis(Vector3.Up, Mathf.DegToRad(-turn)) * new Basis(Vector3.Back, Mathf.DegToRad(-roll)) * new Basis(Vector3.Right, Mathf.DegToRad(-bow));
            headInv = head.Transposed();
            neck0 = Stand(V(0, 0.35f, 0.008f)); neck = Stand(V(0, 0.41f, 0));
            Lips = ToBody(V(0, -0.083f, FrontZ(0, -0.083f) - 0.004f));
            for (int i = 0; i < 2; i++)
            {
                int sd = Sides[i];
                var (w, pole, f, n, curl, spread) = HandPose(sd);
                var s0 = Stand(V(sd * 0.122f, 0.345f, 0.008f));
                float up = MathF.Max(0f, (w - s0).Normalized().Y);
                Shoulders[i] = s0 + V(-sd * 0.006f, 0.02f, 0f) * up;                    // (a raised arm lifts its shoulder)
                Elbows[i] = Elbow(Shoulders[i], w, pole);
                f = f.Normalized(); n = (n - f * n.Dot(f)).Normalized();
                Hands[i] = MakeHand(w, f, n, n.Cross(f) * -sd, curl, spread);
            }
            for (int i = 0; i < 2; i++)
            {
                int sd = Sides[i];
                Vector3 At(float u, float v, float o) => V(sd * (0.068f + u), v - 0.012f, FrontZ(0.068f + u, v - 0.012f) - o);
                brows[i] = (new[] { At(-0.034f, 0.057f, 0.001f), At(-0.012f, 0.067f, 0.003f), At(0.014f, 0.068f, 0.003f), At(0.038f, 0.056f, 0.001f) }, new[] { 0.0045f, 0.0068f, 0.0066f, 0.003f });
            }
            MakeLocks();
            if (queen) MakeCrown();
            // the tail's spine and its frames, carried along it
            var spine = Curve(pose switch { NereidPose.Bearer => Bearing, NereidPose.Gate => Standing, _ => Seated }, Samples);
            var x = Vector3.Right;
            for (int i = 0; i < Samples; i++)
            {
                var t = (spine[Math.Min(Samples - 1, i + 1)] - spine[Math.Max(0, i - 1)]).Normalized();
                x = (x - t * x.Dot(t)).Normalized();
                (sp[i], sT[i], sX[i], sF[i]) = (spine[i], t, x, t.Cross(x));
                if (i > 0) arc[i] = arc[i - 1] + spine[i].DistanceTo(spine[i - 1]);
            }
            length = arc[^1];
            for (int i = 0; i < Samples; i++)
            {
                float t = arc[i] / length;
                int k = 0;
                while (k < TailR.Length - 2 && TailR[k + 1].T < t) k++;
                float f = Math.Clamp((t - TailR[k].T) / (TailR[k + 1].T - TailR[k].T), 0f, 1f);
                (rx[i], rz[i]) = pose == NereidPose.Gate ? (0.136f - 0.03f * t, 0.1f - 0.015f * t) : (Mathf.Lerp(TailR[k].X, TailR[k + 1].X, f), Mathf.Lerp(TailR[k].Z, TailR[k + 1].Z, f));
                // (the scales: rows as long as a third of the way round, the same number round all along)
                if (i > 0) rows[i] = rows[i - 1] + (arc[i] - arc[i - 1]) / RowLength(i - 1);
            }
        }

        float RowLength(int j) => 0.52f * (rx[j] + rz[j]) * MathF.PI / 3.2f;

        // ---------------------------------------------------------------- how she stands

        /// <summary>A point of the statue in the upright trunk's own frame (what Stand did, undone): the hips out over one side, the
        /// shoulders tilted the other way.</summary>
        Vector3 Upright(Vector3 p)
        {
            float y = p.Y, k = SS(0.02f, 0.36f, y), hip = Bump(y, 0.03f, 0.12f);
            float x = p.X - shift * k + 0.6f * shift * hip, z = p.Z;
            float a = Mathf.DegToRad(tilt) * (k - 0.6f * hip), c = MathF.Cos(a), n = MathF.Sin(a), y0 = 0.36f * k + 0.03f * (1f - k);
            (x, y) = (x * c - (y - y0) * n, x * n + (y - y0) * c + y0);
            float t = Mathf.DegToRad(twist) * k; c = MathF.Cos(t); n = MathF.Sin(t);
            return V(x * c - z * n, y, x * n + z * c);
        }

        /// <summary>Where a point of the upright trunk is on the statue (by going back and forth: the bend is slight).</summary>
        Vector3 Stand(Vector3 q) { var p = q; for (int i = 0; i < 12; i++) p += q - Upright(p); return p; }

        /// <summary>From the head's frame (its middle the origin) to the statue's, and back.</summary>
        public Vector3 ToBody(Vector3 q) => neck + head * (q + V(0, 0.175f, -0.006f));
        public Vector3 ToHead(Vector3 p) => headInv * (p - neck) - V(0, 0.175f, -0.006f);

        /// <summary>The wrist, the way the elbow bends, the way the fingers point, the palm's way out, how curled, how spread.</summary>
        (Vector3, Vector3, Vector3, Vector3, float, float) HandPose(int sd)
        {
            switch (Pose)
            {
                case NereidPose.Lamp or NereidPose.Gate:
                    return (V(sd * 0.072f, 0.165f, -0.196f), V(sd * 0.8f, -0.7f, 0.5f), V(-sd * 0.35f, 0.1f, -0.9f), V(-sd * 0.25f, 1, 0), 22f, 4f);
                case NereidPose.Bearer:
                    if (sd < 0) return (V(-0.375f, 0.515f, -0.045f), V(-0.1f, -1, 0.45f), V(-0.25f, 0.85f, -0.42f), V(-1, -0.1f, 0.1f), 18f, 9f);
                    return (V(0.31f, 0.235f, -0.15f), V(0.5f, -1, 0.5f), V(0.4f, 0.12f, -0.9f), V(0, 1, 0), 14f, 8f);
                default:
                    if (sd > 0) return (Lips + ConchWay * 0.142f + V(0.035f, -0.075f, 0.02f), V(1, -1, 0.2f), V(-0.15f, 0.85f, -0.2f), V(-0.55f, 0, 0.45f), 50f, 0f);
                    return (V(-0.335f, 0.265f, -0.11f), V(-0.8f, -0.6f, 0.6f), V(0, 0, -1), V(-1, 0, 0.05f), 74f, 0f);
            }
        }

        // ---------------------------------------------------------------- the body

        /// <summary>The small sturdy trunk the gown lies on: soft all over.</summary>
        static float Trunk(Vector3 q)
        {
            float d = Ell(q, V(0, 0.285f, 0.006f), V(0.108f, 0.115f, 0.082f));
            d = Smin(d, Ell(q, V(0, 0.15f, 0.002f), V(0.09f, 0.12f, 0.074f)), 0.07f);
            d = Smin(d, Ell(q, V(0, 0.02f, 0.008f), V(0.13f, 0.1f, 0.1f)), 0.07f);
            foreach (int sd in Sides) d = Smin(d, Ell(q, V(sd * 0.045f, 0.285f, -0.048f), V(0.044f, 0.044f, 0.036f)), 0.035f);
            return d;
        }

        /// <summary>What is bare: shoulders, neck, arms.</summary>
        float Skin(Vector3 p, Vector3 q, float trunk)
        {
            float d = trunk;
            foreach (int sd in Sides) d = Smin(d, Cone(q, V(sd * 0.03f, 0.372f, 0.01f), V(sd * 0.112f, 0.348f, 0.008f), 0.034f, 0.036f), 0.04f);
            d = Smin(d, Cone(p, neck0, neck + V(0, 0.06f, 0), 0.056f, 0.05f), 0.03f);
            for (int i = 0; i < 2; i++) d = Smin(d, Smin(Cone(p, Shoulders[i], Elbows[i], 0.038f, 0.032f), Cone(p, Elbows[i], Hands[i].Wrist, 0.032f, 0.0265f), 0.016f), 0.026f);
            return d;
        }

        /// <summary>The gown's folds round her: 0 in the valleys, 1 on the ridges; broad round ridges, narrow valleys, no two alike.</summary>
        float Fold(float th, float y)
        {
            float w = 0.4f * MathF.Sin(th * 2f + 1.3f + seed) + 0.25f * MathF.Sin(th * 5f + 2.1f * seed) + 0.2f * MathF.Sin(y * 13f + th * 3f);
            return 1f - MathF.Pow(MathF.Abs(2f * Frac(th / MathF.Tau * Folds + w) - 1f), 2.2f);
        }

        /// <summary>A thin pleated gown, wet and clinging: pinned on the shoulders, caught by a cord under the breast, blousing over it,
        /// falling from there in deep folds to a rippled hem over the top of the tail.</summary>
        float Gown(Vector3 q, float trunk, float tail)
        {
            float x = q.X, y = q.Y, z = q.Z, ax = MathF.Abs(x), th = MathF.Atan2(x, -z);
            float body = Smin(trunk, tail, 0.05f);
            if (body > 0.12f) return body - 0.06f;                                          // (nowhere near it)
            bool gate = Pose == NereidPose.Gate;
            float ridge = Fold(th, y), low = SS(0.225f, 0f, y), taut = 0f;
            if (z < 0f) foreach (int sd in Sides) taut += MathF.Exp(-(Sq((x - sd * 0.047f) / 0.04f) + Sq((y - 0.29f) / 0.042f)));     // (smooth over the breast)
            float amp = y > 0.225f ? 0.008f * (1f - 0.8f * taut) : 0.008f + 0.02f * low, cord = Bump(y, 0.225f, 0.013f);
            float thick = (gate ? 0.06f * SS(-0.12f, -0.52f, y) : 0f) + 0.0085f + 0.015f * Bump(y, 0.25f, 0.02f) * (1f - 0.5f * taut) + 0.014f * Bump(y, 0.192f, 0.026f) + 0.02f * low * low;
            float d = body - thick * (1f - 0.75f * cord) - amp * (1f - 0.65f * cord) * (ridge - 0.45f);
            // where it ends: scooped in front, lower behind between the pins; the arms' holes; the hem, each fold a little lower
            // than the next, hollow under it so its edge shows
            float scoop = z < 0.01f ? 0.338f + 0.6f * MathF.Max(0f, ax - 0.03f) : 0.33f + 0.6f * MathF.Max(0f, ax - 0.02f);
            d = Smax(d, y - MathF.Min(scoop, 0.44f), 0.008f);
            d = Smax(d, ax - 0.118f - 0.4f * MathF.Max(0f, 0.32f - y), 0.01f);
            float hem = gate ? -0.5f : -0.095f - 0.06f * Sq(MathF.Sin(th * 0.5f)) - 0.03f * ridge + 0.014f * MathF.Sin(th * 3f + seed);
            d = Smax(d, hem - y, 0.006f);
            return gate || y >= hem + 0.05f ? d : Smax(d, 0.002f - body, 0.003f);
        }

        static readonly Vector3[] Strap = { V(0.072f, 0.325f, -0.076f), V(0.086f, 0.37f, -0.05f), V(0.09f, 0.392f, 0.006f), V(0.084f, 0.365f, 0.062f), V(0.07f, 0.32f, 0.084f) };
        static readonly float[] StrapR = { 0.018f, 0.014f, 0.012f, 0.014f, 0.018f };

        /// <summary>The two straps the gown hangs from, a round pin on each shoulder.</summary>
        static float Pins(Vector3 q)
        {
            q.X = MathF.Abs(q.X);
            return Smin(Chain(q, Strap, StrapR, 0.01f), Ell(q, V(0.09f, 0.388f, -0.022f), V(0.017f, 0.014f, 0.017f)), 0.004f);
        }

        /// <summary>The great ones' mantle: pinned at the shoulders, falling down her back in heavy folds and spreading beside her.</summary>
        float Mantle(Vector3 q)
        {
            float x = q.X, y = q.Y, z = q.Z, low = SS(0.36f, -0.5f, y);
            bool gate = Pose == NereidPose.Gate;
            float w = 0.128f + (gate ? 0.1f : 0.2f) * MathF.Pow(low, 0.8f), v = x / w, av = MathF.Abs(v);      // (w: half as wide as it is there)
            if (av > 1.6f || z < -0.16f) return MathF.Max((av - 1f) * w * 0.8f, -0.1f - z) + 0.01f;
            float back = 0.098f - 0.018f * Bump(y, 0.24f, 0.1f) + (gate ? 0.03f : 0.12f) * low + 0.06f * Bump(y, 0f, 0.14f);
            float ridge = 1f - MathF.Pow(MathF.Abs(2f * Frac(v * (3.4f + 0.5f * MathF.Sin(y * 4f + seed)) + 0.35f * MathF.Sin(v * 5f + 1f) + 0.25f * MathF.Sin(y * 7f + v * 4f)) - 1f), 2.2f);
            float surf = back - (0.115f - 0.05f * low) * MathF.Pow(av, 2.4f) + (0.014f + 0.036f * low) * (ridge - 0.5f);
            // (as thick at its edges, where it runs forward, as in the middle)
            float d = MathF.Abs(z - surf) / MathF.Sqrt(1f + Sq(1.9f * av)) - 0.0145f;
            d = Smax(d, (MathF.Abs(x) - w) * 0.8f, 0.008f);
            d = Smax(d, y - (0.385f - 0.06f * Bump(x, 0f, 0.05f)), 0.01f);
            return Smax(d, (gate ? -0.52f : -0.56f) + 0.05f * ridge - y, 0.01f);
        }

        /// <summary>The gilt cord under the breast.</summary>
        static float Cord(float trunk, float y) => MathF.Sqrt(Sq(trunk - 0.012f) + Sq(y - 0.225f)) - 0.0115f;

        /// <summary>Is a point of the body on the gilt cord?</summary>
        public bool OnCord(Vector3 p) { var q = Upright(p); return MathF.Abs(Cord(Trunk(q), q.Y)) < 0.0025f; }

        /// <summary>Torso, neck, arms down to the wrists, the gown, the tail.</summary>
        public float Body(Vector3 p)
        {
            var q = Upright(p);
            float trunk = Trunk(q);
            var t = TailAt(p);
            float tail = Tail(t, false);
            float d = Smin(Skin(p, q, trunk), Tail(t, true), 0.03f);
            d = Smin(d, MathF.Min(Gown(q, trunk, tail), Smax(Pins(q), -trunk - 0.01f, 0.004f)), 0.0035f);
            if (Pose is NereidPose.Bearer or NereidPose.Gate) d = Smin(d, Mantle(q), 0.006f);
            return MathF.Min(d, Cord(trunk, q.Y));
        }

        // ---------------------------------------------------------------- the tail

        /// <summary>The nearest of the tail's samples to a point, how far along and across it the point is.</summary>
        (int J, float Along, float X, float Z) TailAt(Vector3 p)
        {
            int j = 0; float best = float.MaxValue;
            for (int i = 0; i < Samples; i++)
            {
                ref readonly var s = ref sp[i];
                float dx = p.X - s.X, dy = p.Y - s.Y, dz = p.Z - s.Z, dd = dx * dx + dy * dy + dz * dz;
                if (dd < best) { best = dd; j = i; }
            }
            var r = p - sp[j];
            return (j, r.Dot(sT[j]), r.Dot(sX[j]), r.Dot(sF[j]));
        }

        float Tail((int J, float Along, float X, float Z) t, bool scales)
        {
            float a = rx[t.J], b = rz[t.J], d = (MathF.Sqrt(Sq(t.X / a) + Sq(t.Z / b)) - 1f) * MathF.Min(a, b);
            if (t.J == Samples - 1 && t.Along > 0f) d = MathF.Max(d, t.Along - 0.004f);
            else if (t.J == 0 && t.Along < 0f) d = MathF.Max(d, -t.Along);
            if (!scales) return d;
            if (d > 0.05f) return d;
            return d + 0.0035f - (arc[t.J] / length > 0.06f ? 0.0082f * (0.3f + 0.7f * a / 0.13f) * Scale(t) : 0f);
        }

        /// <summary>How high the scales stand, 0..1: each rises from under the row before it to its own rounded edge, each row offset
        /// by half, a rib down its middle.</summary>
        float Scale((int J, float Along, float X, float Z) t)
        {
            float u = rows[t.J] + t.Along / RowLength(t.J), row = MathF.Floor(u);
            float v = MathF.Atan2(t.Z, t.X) / MathF.Tau * 8f + 0.5f * (row - 2f * MathF.Floor(row / 2f)), fv = Frac(v) - 0.5f;
            float e = u - row - (0.8f - 1.3f * fv * fv);
            float rise = e < 0f ? 1f + e : MathF.Max(1f - e / 0.16f, MathF.Min(e, 0.6f));
            return rise + 0.18f * MathF.Exp(-Sq(fv / 0.09f)) * Math.Clamp(-e * 4f, 0f, 1f);
        }

        /// <summary>How dark the dirt lies under the scales' edges at a point of the body, 0..1.</summary>
        public float UnderScale(Vector3 p)
        {
            var t = TailAt(p);
            return p.Y < -0.06f && MathF.Abs(Tail(t, false)) < 0.013f ? Math.Clamp(1f - Scale(t) / 0.45f, 0f, 1f) : 0f;
        }

        /// <summary>The fluke: two broad rounded lobes, ribbed like a shell, their edge scalloped (as the game's mermaids' tails are).</summary>
        float Fluke(Vector3 p)
        {
            var q = p - sp[^1];
            float u = q.Dot(sT[^1]), v = q.Dot(sX[^1]), w = q.Dot(sF[^1]), d = float.MaxValue;
            const float c = 0.61566148f, n = 0.78801075f;                                     // (52 degrees out)
            foreach (int sd in Sides)
            {
                float a = u * c + v * sd * n, b = -u * n + v * sd * c;                          // (along the lobe, across it)
                float ribs = 0.5f + 0.5f * MathF.Cos(MathF.Atan2(b, a + 0.03f) * 17f), g = MathF.Sqrt(Sq((a - 0.135f) / 0.185f) + Sq(b / 0.1f));
                float e = (g - 1f) * 0.1f - 0.012f * ribs * SS(0.08f, 0.26f, a);
                float t = MathF.Abs(w - 0.81f * Sq(MathF.Max(a, 0f))) - (0.011f + 0.012f * SS(0.3f, 0f, a) + 0.0055f * ribs);
                e = Smax(e, t, 0.012f);
                d = d == float.MaxValue ? e : Smin(d, e, 0.01f);
            }
            return d;
        }

        /// <summary>What is thin, made finer: the fluke (the tail's end runs into it).</summary>
        public float Fins(Vector3 p) => MathF.Min(Fluke(p), Cone(p, sp[^1] - sT[^1] * 0.08f, sp[^1], rx[^1] * 0.95f, rx[^1] * 0.85f));
        public Vector3 TailEnd => sp[^1];

        // ---------------------------------------------------------------- the head

        /// <summary>How far from the head's surface (HeadShape: a superquadric, softer toward the chin), in its own frame.</summary>
        static float Skull(Vector3 q)
        {
            float t = Math.Clamp(q.Y / HB, -1f, 1f), lo = t < 0f ? t * t : 0f, kx = 1f + 0.02f * t - 0.12f * lo, kz = 1f - 0.06f * lo;
            float x = MathF.Abs(q.X) / (HA * kx) + 1e-6f, y = MathF.Abs(q.Y) / HB + 1e-6f, z = MathF.Abs(q.Z) / (HC * kz) + 1e-6f;
            float f = MathF.Pow(MathF.Pow(MathF.Pow(x, 2.7f) + MathF.Pow(z, 2.7f), 2.5f / 2.7f) + MathF.Pow(y, 2.5f), 1f / 2.5f);
            return MathF.Max(q.Length(), 0.05f) * (1f - 1f / f);
        }

        /// <summary>The face's surface at (x, y) (HeadShape.Front).</summary>
        static float FrontZ(float x, float y)
        {
            float t = Math.Clamp(y / HB, -1f, 1f), lo = t < 0f ? t * t : 0f, kx = 1f + 0.02f * t - 0.12f * lo, kz = 1f - 0.06f * lo;
            float k = MathF.Pow(Math.Clamp(1f - MathF.Pow(MathF.Abs(Math.Clamp(y / HB, -0.995f, 0.995f)), 2.5f), 0f, 1f), 2.7f / 2.5f);
            return -HC * kz * MathF.Pow(Math.Clamp(k - MathF.Pow(MathF.Abs(x / kx / HA), 2.7f), 0f, 1f), 1f / 2.7f);
        }

        /// <summary>A point on the head: phi round from the front (+ toward +x), th down from the crown (HeadShape.AtDir), off out of it.</summary>
        static Vector3 OnHead(float phi, float th, float off = 0f)
        {
            var d = V(MathF.Sin(th) * MathF.Sin(phi), MathF.Cos(th), -MathF.Sin(th) * MathF.Cos(phi));
            float a = 0f, b = 0.5f;
            for (int i = 0; i < 30; i++) { float m = (a + b) / 2f; if (Skull(d * m) < off) a = m; else b = m; }
            return d * a;
        }

        /// <summary>How far above the closed lid's edge (u outward, v up from the eye's middle).</summary>
        static float Lid(float u, float v) => v - (-0.02f + 0.0125f * Sq(u / 0.031f) - 0.004f * SS(0.03f, 0.05f, u));

        /// <summary>Where the face is carved in lines, 0..1: dirt has settled there, so they read from afar.</summary>
        public float Lines(Vector3 p)
        {
            var q = ToHead(p);
            if (q.Z > -0.08f || MathF.Abs(q.Z - FrontZ(q.X, q.Y)) > 0.03f) return 0f;
            float u = MathF.Abs(q.X) - 0.068f, v = q.Y + 0.012f;
            float eye = MathF.Exp(-Sq(Lid(u, v) / 0.0062f)) * SS(-0.045f, -0.036f, u) * SS(0.055f, 0.044f, u);
            float mouth = MathF.Exp(-Sq((q.Y + 0.0865f - 6.5f * q.X * q.X) / 0.0048f)) * SS(0.038f, 0.03f, MathF.Abs(q.X));
            return Math.Clamp(MathF.Max(eye, 0.75f * mouth), 0f, 1f);
        }

        /// <summary>How much a point is on her face, 0..1 (nothing grows there).</summary>
        public float OnFace(Vector3 p)
        {
            var q = ToHead(p);
            return SS(-0.06f, -0.1f, q.Z) * SS(-0.19f, -0.15f, q.Y) * SS(0.12f, 0.09f, q.Y) * SS(0.15f, 0.12f, MathF.Abs(q.X));
        }

        static readonly float CheekZ = FrontZ(0.088f, -0.062f) + 0.03f, NoseTop = FrontZ(0, 0.004f) + 0.007f, NoseLow = FrontZ(0, -0.036f) - 0.003f, NoseTip = FrontZ(0, -0.04f) - 0.0055f;

        /// <summary>The head: a calm face with closed eyes, the hair, the locks, a queen's crown.</summary>
        public float Head(Vector3 p)
        {
            var q = ToHead(p);
            float d = Skull(q);
            if (d < 0.06f && q.Z < 0.02f && q.Y < 0.12f)
            {
                float x = q.X, y = q.Y, ax = MathF.Abs(x);
                var m = V(ax, y, q.Z);
                foreach (int sd in Sides) d = Smin(d, Ell(q, V(sd * 0.088f, -0.062f, CheekZ), V(0.046f, 0.04f, 0.036f)), 0.035f);        // full cheeks
                bool front = q.Z < -0.02f;
                // the eyes, closed: a soft swell under the lid, its edge a carved downward curve with a flick at the outer corner
                float u = ax - 0.068f, v = y + 0.012f;
                if (front)
                {
                    float e2 = Sq(u / 0.044f) + Sq((v - 0.006f) / 0.04f);
                    d -= 0.0085f * MathF.Pow(Math.Clamp(1f - e2, 0f, 1f), 1.5f);
                    d += 0.009f * MathF.Exp(-Sq(Lid(u, v) / 0.0042f)) * SS(-0.043f, -0.034f, u) * SS(0.053f, 0.042f, u);
                }
                foreach (var (bp, br) in brows) d = Smin(d, Chain(q, bp, br), 0.012f);
                d = Smin(d, Cone(q, V(0, 0.004f, NoseTop), V(0, -0.036f, NoseLow), 0.008f, 0.0105f), 0.016f);                                   // a small straight nose
                d = Smin(d, Ell(q, V(0, -0.0405f, NoseTip), V(0.0145f, 0.0112f, 0.0125f)), 0.008f);
                // the mouth: a small closed smile, soft lips
                if (front)
                {
                    float ym = -0.0865f + 6.5f * x * x, w = Math.Clamp(1f - Sq(x / 0.031f), 0f, 1f);
                    d -= (0.0045f * MathF.Exp(-Sq((y - ym - 0.0075f) / 0.0062f)) + 0.006f * MathF.Exp(-Sq((y - ym + 0.0085f) / 0.0068f))) * w;
                    d += 0.0055f * MathF.Exp(-Sq((y - ym) / 0.003f)) * Math.Clamp(1f - Sq(Sq(x / 0.036f)), 0f, 1f);
                }
            }
            d = Smin(Smin(d, Hair(q), 0.004f), Tresses(p), 0.005f);
            return Queen ? Smin(d, Crown(q), 0.002f) : d;
        }

        /// <summary>The hair on her head: a thick cap under the locks, parted, open over the face.</summary>
        static float Hair(Vector3 q)
        {
            float ax = MathF.Abs(q.X), cap = Skull(q) - 0.02f;
            cap = Smax(cap, -(q.Z + 0.045f + 0.95f * (q.Y - 0.105f) + 0.42f * ax), 0.014f);
            cap -= 0.006f * (0.5f + 0.5f * MathF.Sin(MathF.Atan2(q.Y + 0.02f, ax + 0.02f) * 15f + 1.5f * MathF.Sin(q.Z * 22f)));
            return Smax(cap, -Cone(q, V(0, 0.187f, -0.12f), V(0, 0.187f, 0.12f), 0.008f, 0.008f), 0.008f);
        }

        /// <summary>A queen's crown: a band and five round scallops standing up over her brow, the middle one the largest.</summary>
        void MakeCrown()
        {
            for (int k = -2; k <= 2; k++)
            {
                float a = k * 0.5f, r = 0.062f - 0.008f * Math.Abs(k), zc = 0.004f - MathF.Cos(a) * 0.176f;
                Vector3 o = V(MathF.Sin(a), 0.1f, -MathF.Cos(a)).Normalized(), t = V(MathF.Cos(a), 0, MathF.Sin(a)), up = t.Cross(o);
                crown.Add(new Leaf { At = V(MathF.Sin(a) * 0.186f, 0.112f - 0.12f * (zc + 0.03f) + r * 0.75f, zc), T = t, Up = up.Y > 0f ? up : -up, Out = o, R = r });
            }
        }

        float Crown(Vector3 q)
        {
            float rr = MathF.Sqrt(Sq(q.X / 0.186f) + Sq((q.Z - 0.004f) / 0.176f)), yb = 0.112f - 0.12f * (q.Z + 0.03f);
            // (the band runs in under her hair behind the temples: at the back there is none)
            float d = MathF.Sqrt(Sq((rr - 1f) * 0.18f) + Sq(q.Y - yb)) - 0.019f + 0.5f * MathF.Max(0f, q.Z - 0.02f);
            foreach (var l in crown)
            {
                var v = q - l.At;
                float p = v.Dot(l.T), h = v.Dot(l.Up), w = v.Dot(l.Out), rib = MathF.Cos(MathF.Atan2(p, h + l.R * 0.9f) * 15f);
                d = Smin(d, Smax(MathF.Sqrt(p * p + h * h) - l.R - 0.004f * rib, MathF.Abs(w) - 0.0115f - 0.0045f * rib, 0.006f), 0.004f);
            }
            return d;
        }

        /// <summary>Thick locks, as the game's people have them: from the parting back over the temples, down before her shoulders in a
        /// wave, and down her neck: each of three strands lying along each other with a slow twist.</summary>
        void MakeLocks()
        {
            Vector3 B(float x, float y, float z) => Stand(V(x, y, z));
            Vector3 On(float phi, float th, float off = 0.008f) => ToBody(OnHead(phi, th, off));
            foreach (int sd in Sides)
            {
                float m = sd > 0 ? 0.025f : 0f;
                Tress(0.05f, 1f + sd + seed * 0.7f, 3.6f, On(sd * 0.12f, 0.6f, 0.002f), On(sd * 0.6f, 0.84f), On(sd * 0.95f, 1.2f), On(sd * 1.14f, 1.62f), On(sd * 1.3f, 2.05f, 0.01f), B(sd * 0.146f, 0.4f, -0.055f),
                    B(sd * 0.112f, 0.33f, -0.1f), B(sd * 0.092f, 0.262f, -0.112f), B(sd * 0.112f, 0.195f + m, -0.104f), B(sd * 0.09f, 0.14f + m, -0.122f));
                Tress(0.056f, 2f + sd + seed * 0.7f, 3.2f, On(sd * 0.2f, 0.32f, 0.002f), On(sd * 0.95f, 0.62f), On(sd * 1.4f, 1.1f), On(sd * 1.6f, 1.62f), On(sd * 1.72f, 2.1f, 0.01f), B(sd * 0.172f, 0.395f, 0.02f),
                    B(sd * 0.172f, 0.31f, 0.055f), B(sd * 0.146f, 0.23f, 0.08f), B(sd * 0.165f, 0.16f, 0.085f));
                Tress(0.058f, 3f + sd + seed * 0.7f, 2.6f, On(sd * 0.5f, 0.16f, 0.002f), On(sd * 1.7f, 0.58f), On(sd * 2.05f, 1.15f), On(sd * 2.2f, 1.75f), On(sd * 2.3f, 2.15f, 0.01f), B(sd * 0.11f, 0.4f, 0.125f));
            }
            Tress(0.06f, 0.4f + seed * 0.7f, 2f, On(MathF.PI, 0.08f, 0.002f), On(MathF.PI, 0.7f), On(MathF.PI, 1.3f), On(MathF.PI, 1.9f), B(0, 0.42f, 0.14f));
        }

        void Tress(float r0, float phase, float turns, params Vector3[] path)
        {
            const int n = 24;
            var pts = Curve(path, n);
            var l = new Lock { Lo = pts[0], Hi = pts[0] };
            for (int g = 0; g < 3; g++)
            {
                var q = new Vector3[n]; var r = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float t = k / (n - 1f), ph = t * turns + phase + g * MathF.Tau / 3f;
                    var way = (pts[Math.Min(n - 1, k + 1)] - pts[Math.Max(0, k - 1)]).Normalized();
                    var x = MathF.Abs(way.Z) < 0.9f ? way.Cross(Vector3.Back).Normalized() : Vector3.Right;
                    q[k] = pts[k] + (x * MathF.Cos(ph) + way.Cross(x) * (0.7f * MathF.Sin(ph))) * (r0 * 0.5f * (1f - 0.7f * t * t));
                    r[k] = r0 * 0.62f * (1f - 0.88f * MathF.Pow(t, 1.8f));
                    l.Lo = l.Lo.Min(q[k]); l.Hi = l.Hi.Max(q[k]);
                }
                l.Strands.Add((q, r));
            }
            l.Lo -= Vector3.One * 0.06f; l.Hi += Vector3.One * 0.06f;
            locks.Add(l);
        }

        /// <summary>The hair down her back: one full mass in broad waved locks, ending in points.</summary>
        float Mane(Vector3 q)
        {
            float x = q.X, y = q.Y, w = 0.155f - 0.05f * SS(0.3f, 0f, y), v = x / w, av = MathF.Abs(v);
            if (q.Z < -0.05f) return 0.02f - q.Z;
            float k = v * 2.6f + 0.3f * MathF.Sin(y * 21f + seed) + 0.12f * MathF.Sin(y * 37f + v * 3f) + 0.5f, ridge = 1f - MathF.Pow(MathF.Abs(2f * Frac(k) - 1f), 2.4f);
            float surf = 0.112f + 0.046f * SS(0.27f, 0.46f, y) - 0.05f * SS(0.44f, 0.56f, y) + 0.012f * MathF.Sin(y * 21f) - 0.055f * MathF.Pow(av, 2.5f);
            float d = MathF.Abs(q.Z - surf) / MathF.Sqrt(1f + Sq(0.9f * v)) - (0.012f + 0.018f * ridge);
            d = Smax(d, (MathF.Abs(x) - w) * 0.8f, 0.012f);
            d = Smax(d, y - 0.55f, 0.02f);
            return Smax(d, 0.055f + 0.075f * (1f - ridge) + 0.05f * v * v + 0.03f * MathF.Sin(MathF.Floor(k) * 2.3f + seed) - y, 0.012f);
        }

        float Tresses(Vector3 p)
        {
            float d = Mane(Upright(p));
            foreach (var l in locks)
            {
                var o = (l.Lo - p).Max(p - l.Hi).Max(Vector3.Zero);
                float e = o.LengthSquared();
                // (away from it: how far its box is)
                if (e > 0f) { d = MathF.Min(d, MathF.Sqrt(e) + 0.03f); continue; }
                e = Chain(p, l.Strands[0].P, l.Strands[0].R);
                for (int g = 1; g < 3; g++) e = Smin(e, Chain(p, l.Strands[g].P, l.Strands[g].R), 0.005f);
                d = MathF.Min(d, e);
            }
            return d;
        }

        // ---------------------------------------------------------------- the hands, the rock

        static Hand MakeHand(Vector3 w, Vector3 f, Vector3 n, Vector3 t, float curl, float spread)
        {
            var h = new Hand { Wrist = w, Finger = f, Palm = n, Thumb = t, Curl = curl, Spread = spread, Inv = new Basis(t, n, f).Transposed() };
            var offs = new (float Off, float Len)[] { (0.026f, 0.05f), (0.0085f, 0.057f), (-0.009f, 0.053f), (-0.0255f, 0.043f) };
            for (int k = 0; k < 4; k++)
            {
                var way = (f + t * (Mathf.DegToRad(spread) * (1.5f - k) * 0.7f)).Normalized();
                var p = new Vector3[4]; p[0] = w + f * 0.062f + t * (offs[k].Off * 0.95f);
                for (int i = 0; i < 3; i++)
                {
                    float c = Mathf.DegToRad(i > 0 ? curl : curl * 0.6f);
                    way = (way * MathF.Cos(c) + n * MathF.Sin(c)).Normalized();
                    p[i + 1] = p[i] + way * (offs[k].Len * (i == 0 ? 0.45f : i == 1 ? 0.3f : 0.25f));
                }
                h.Digits.Add((p, new[] { 0.0122f, 0.0118f, 0.0112f, 0.0102f }));
            }
            Vector3 tb = w + f * 0.018f + t * 0.028f, td = (f * 0.5f + t * 0.65f + n * 0.5f).Normalized(), t1 = tb + td * 0.03f;
            float tc = Mathf.DegToRad(curl * 0.7f);
            var td2 = (td * MathF.Cos(tc) + (f - t * 0.3f).Normalized() * MathF.Sin(tc)).Normalized();
            h.Digits.Add((new[] { tb, t1, t1 + td2 * 0.024f }, new[] { 0.0145f, 0.0128f, 0.0112f }));
            return h;
        }

        /// <summary>A small full hand with four short fingers and a thumb.</summary>
        public float HandAt(Vector3 p, int i)
        {
            var h = Hands[i];
            float d = Cone(p, h.Wrist - h.Finger * 0.03f, h.Wrist + h.Finger * 0.012f, 0.0265f, 0.0265f);
            d = Smin(d, Ell(h.Inv * (p - (h.Wrist + h.Finger * 0.036f - h.Palm * 0.002f)), Vector3.Zero, V(0.037f, 0.022f, 0.038f)), 0.014f);
            for (int k = 0; k < 5; k++) d = Smin(d, Chain(p, h.Digits[k].P, h.Digits[k].R), k < 4 ? 0.0035f : 0.006f);
            return d;
        }

        /// <summary>The rock she sits on, beds of stone each standing out over the next.</summary>
        public float Rock(Vector3 p)
        {
            float d = Ell(p, V(0.02f, -0.34f, 0.12f), V(0.26f, 0.28f, 0.25f));
            d = Smin(d, Ell(p, V(0.2f, -0.53f, 0.02f), V(0.27f, 0.11f, 0.25f)), 0.08f);
            d = Smin(d, Ell(p, V(-0.2f, -0.54f, 0.08f), V(0.16f, 0.09f, 0.18f)), 0.06f);
            if (d > 0.15f) return Smax(d - 0.06f, Foot - p.Y, 0.01f);
            var w = p + V(Noise(p, 5f, 33) - 0.5f, Noise(p, 5f, 34) - 0.5f, Noise(p, 5f, 35) - 0.5f) * 0.05f;
            float bed = Frac(w.Y * 8f + 2.6f * w.X + 1.6f * w.Z + 0.9f * Noise(w, 7f, 36));
            d += -0.075f * (Noise(w, 5f, 31 + seed) - 0.5f) + 0.02f * SS(0f, 0.8f, bed) * (1f - SS(0.8f, 1f, bed)) + 0.075f * MathF.Abs(Noise(w, 8f, 32 + seed) - 0.5f) - 0.016f + 0.012f * MathF.Abs(Noise(w, 24f, 37) - 0.5f);
            return Smax(d, Foot - p.Y, 0.01f);
        }

        // ---------------------------------------------------------------- her pieces

        /// <summary>A piece of her: its field, the box it lies in, how fine it is made against the rest of her.</summary>
        public readonly record struct Piece(string Name, Func<Vector3, float> Field, Vector3 Lo, Vector3 Hi, float Cell);

        public IEnumerable<Piece> Pieces()
        {
            var pts = new List<Vector3>(sp);
            pts.AddRange(Shoulders); pts.AddRange(Elbows); foreach (var h in Hands) pts.Add(h.Wrist); pts.Add(neck);
            Vector3 lo = pts[0], hi = pts[0];
            foreach (var p in pts) { lo = lo.Min(p); hi = hi.Max(p); }
            bool great = Pose is NereidPose.Bearer or NereidPose.Gate;
            hi += V(0.2f, 0.05f, 0.19f);
            yield return new("body", Body, (lo - V(0.2f, 0.17f, 0.19f)).Min(V(-0.45f, 0, 0)), great ? hi.Max(V(0.45f, 0, 0.36f)) : hi, 0.0125f);
            if (Pose != NereidPose.Gate) yield return new("fluke", Fins, TailEnd - Vector3.One * 0.42f, TailEnd + Vector3.One * 0.42f, 0.0095f);
            var mid = ToBody(Vector3.Zero);
            yield return new("head", Head, mid - V(0.28f, 0.66f, 0.24f), mid + V(0.28f, 0.24f, 0.27f), 0.0068f);
            for (int i = 0; i < 2; i++) { int k = i; yield return new("hand", p => HandAt(p, k), Hands[i].Wrist - Vector3.One * 0.19f, Hands[i].Wrist + Vector3.One * 0.19f, 0.0068f); }
            if (Pose != NereidPose.Gate) yield return new("rock", Rock, V(-1f, Foot - 0.02f, -0.45f), V(1f, 0.05f, 0.5f), 0.022f);
        }
    }
}
