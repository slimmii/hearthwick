// A horse's skin: one mesh over its trunk, neck and legs, the surface of a field of its muscles (Art/SurfaceNets.cs), and
// how much of each bone (Horses/Model/HorseFrame.cs) every point of it goes along with. Made once for all horses; what
// colour it is and what lies on it is AnimalMeshes.Horse.cs. Sketched in tools/blender_sketch/horserun.py. Metres, as it
// stands: hooves on 0, the front at -z.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Horses.Model;
using static Hearthwick.Art.SurfaceNets;

namespace Hearthwick.Ambient
{
    public static partial class AnimalMeshes
    {
        // (the middle's height, z, half its width, half its depth), front to back and foot to poll
        static readonly float[][] trunk = Smooth(new[] { new[] { 1.115f, -0.66f, 0.20f, 0.245f }, new[] { 1.075f, -0.44f, 0.30f, 0.335f }, new[] { 1.055f, -0.14f, 0.335f, 0.35f }, new[] { 1.065f, 0.16f, 0.335f, 0.325f }, new[] { 1.10f, 0.44f, 0.315f, 0.315f }, new[] { 1.115f, 0.70f, 0.235f, 0.25f } }, 24);
        static readonly float[][] neckLine = Smooth(new[] { new[] { 1.13f, -0.44f, 0.235f, 0.33f }, new[] { 1.36f, -0.63f, 0.195f, 0.27f }, new[] { 1.62f, -0.80f, 0.15f, 0.205f }, new[] { 1.86f, -0.955f, 0.125f, 0.165f } }, 12);

        /// <summary>The trunk's middle, half width and half depth at z.</summary>
        static (float Y, float W, float D) Trunk(float z)
        {
            var k = trunk;
            if (z <= k[0][1]) return (k[0][0], k[0][2], k[0][3]);
            if (z >= k[^1][1]) return (k[^1][0], k[^1][2], k[^1][3]);
            int lo = 0, hi = k.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (k[m][1] <= z) lo = m; else hi = m; }
            float f = (z - k[lo][1]) / (k[hi][1] - k[lo][1]);
            return (Mathf.Lerp(k[lo][0], k[hi][0], f), Mathf.Lerp(k[lo][2], k[hi][2], f), Mathf.Lerp(k[lo][3], k[hi][3], f));
        }

        /// <summary>About how far outside a horse's skin a point is (below 0: in it).</summary>
        static float HorseField(Vector3 p)
        {
            p.X = Mathf.Abs(p.X);
            var (ty, tw, td) = Trunk(p.Z);
            float over = Mathf.Max(Mathf.Max(trunk[0][1] - p.Z, p.Z - trunk[^1][1]), 0f) / 0.19f;
            const float n = 2.25f;
            float k = Mathf.Pow(Mathf.Pow(p.X / tw, n) + Mathf.Pow(Mathf.Abs(p.Y - ty) / td, n), 1f / n);
            float d = (Mathf.Sqrt(k * k + over * over) - 1f) * Mathf.Min(tw, td) * 0.92f;
            if (p.Y > 0.7f)
            {
                // the withers, the croup's two halves, the point of the hip, the breast's two muscles
                d = Join(d, Ellipsoid(p, new(0, 1.36f, -0.36f), new(0.075f, 0.095f, 0.22f)), 0.10f);
                d = Join(d, Ellipsoid(p, new(0.12f, 1.20f, 0.50f), new(0.175f, 0.215f, 0.29f)), 0.09f);
                d = Join(d, Ellipsoid(p, new(0.23f, 1.24f, 0.30f), new(0.06f, 0.07f, 0.08f)), 0.10f);
                d = Join(d, Ellipsoid(p, new(0.105f, 1.02f, -0.66f), new(0.125f, 0.17f, 0.13f)), 0.06f);
                if (p.Z < 0.1f)
                {
                    float e = 9f;
                    for (int i = 0; i + 1 < neckLine.Length; i++)
                    {
                        float[] a = neckLine[i], b = neckLine[i + 1];
                        e = Mathf.Min(e, Limb(p, new(0, a[0], a[1]), new(0, b[0], b[1]), a[3], b[3], (a[2] / a[3] + b[2] / b[3]) * 0.5f));
                    }
                    d = Join(d, e, 0.14f);
                }
            }
            if (p.Y > 1.5f) return d;
            float f;
            if (p.Z < 0.02f)
            {
                // before: the shoulder blade, the arm's bulge, forearm, knee, cannon and its tendon, fetlock, pastern
                const float X = HorseFrame.ForeX;
                f = Ellipsoid(p, new(0.205f, 1.10f, -0.455f), new(0.095f, 0.235f, 0.165f));
                f = Join(f, Ellipsoid(p, new(0.215f, 0.885f, -0.475f), new(0.095f, 0.155f, 0.125f)), 0.07f);
                f = Join(f, Ellipsoid(p, new(0.20f, 0.87f, -0.33f), new(0.075f, 0.13f, 0.10f)), 0.07f);
                f = Join(f, Limb(p, new(X + 0.015f, 0.82f, -0.43f), new(X, 0.56f, -0.445f), 0.118f, 0.068f), 0.06f);
                f = Join(f, Limb(p, new(X, 0.56f, -0.445f), new(X, 0.43f, -0.448f), 0.066f, 0.060f), 0.03f);
                f = Join(f, Ellipsoid(p, new(X, 0.475f, -0.455f), new(0.069f, 0.07f, 0.069f)), 0.03f);
                f = Join(f, Limb(p, new(X, 0.43f, -0.446f), new(X, 0.20f, -0.448f), 0.050f, 0.046f), 0.03f);
                f = Join(f, Limb(p, new(X, 0.40f, -0.418f), new(X, 0.19f, -0.420f), 0.030f, 0.030f), 0.03f);
                f = Join(f, Ellipsoid(p, new(X, 0.158f, -0.446f), new(0.062f, 0.06f, 0.066f)), 0.03f);
                f = Join(f, Limb(p, new(X, 0.15f, -0.455f), new(X, 0.07f, -0.497f), 0.052f, 0.060f), 0.03f);
                return Join(d, f, 0.075f);
            }
            {
                // behind: the haunch, the stifle, the gaskin, the hock with its point, cannon, fetlock, pastern
                const float X = HorseFrame.HindX;
                f = Ellipsoid(p, new(0.185f, 1.01f, 0.47f), new(0.15f, 0.27f, 0.235f));
                f = Join(f, Ellipsoid(p, new(0.205f, 0.84f, 0.37f), new(0.105f, 0.15f, 0.13f)), 0.08f);
                f = Join(f, Limb(p, new(X + 0.015f, 0.84f, 0.47f), new(X, 0.58f, 0.575f), 0.135f, 0.070f), 0.07f);
                f = Join(f, Limb(p, new(X, 0.66f, 0.60f), new(X, 0.545f, 0.655f), 0.035f, 0.036f), 0.04f);
                f = Join(f, Ellipsoid(p, new(X, 0.505f, 0.605f), new(0.066f, 0.078f, 0.074f)), 0.03f);
                f = Join(f, Limb(p, new(X, 0.47f, 0.60f), new(X, 0.20f, 0.562f), 0.054f, 0.049f), 0.03f);
                f = Join(f, Limb(p, new(X, 0.50f, 0.645f), new(X, 0.20f, 0.592f), 0.032f, 0.032f), 0.03f);
                f = Join(f, Ellipsoid(p, new(X, 0.158f, 0.562f), new(0.063f, 0.06f, 0.067f)), 0.03f);
                f = Join(f, Limb(p, new(X, 0.15f, 0.55f), new(X, 0.07f, 0.508f), 0.053f, 0.061f), 0.03f);
                return Join(d, f, 0.085f);
            }
        }

        static SurfaceNets.Skin horseNet;
        static MeshBuilder.Bones[] horseBones;
        static readonly object horseLock = new();   // (horses are made off the main thread, several at once)

        /// <summary>The skin and its points' bones: the same for every horse.</summary>
        static (SurfaceNets.Skin Net, MeshBuilder.Bones[] Bones) HorseNet()
        {
            lock (horseLock)
            {
                if (horseNet == null)
                {
                    horseNet = Make(HorseField, new(-0.48f, 0.04f, -1.16f), new(0.48f, 2.06f, 1.04f), Rich ? 0.031f : 0.048f);
                    horseBones = new MeshBuilder.Bones[horseNet.P.Length];
                    for (int i = 0; i < horseBones.Length; i++) horseBones[i] = HorseBones(horseNet.P[i]);
                }
                return (horseNet, horseBones);
            }
        }

        static float Ramp(float x, float x0, float y0, float x1, float y1, float x2, float y2) =>
            x <= x0 ? y0 : x <= x1 ? Mathf.Lerp(y0, y1, (x - x0) / (x1 - x0)) : x <= x2 ? Mathf.Lerp(y1, y2, (x - x1) / (x2 - x1)) : y2;

        /// <summary>How far along the neck's two joints and the poll a point is: the shares of the lower bone, the upper one and the head.</summary>
        static (float Neck, float Upper, float Head) NeckShare(Vector3 p)
        {
            var J = HorseFrame.NeckAt;
            static float Along(Vector3 p, (float Y, float Z) from, (float Y, float Z) a, (float Y, float Z) b)
            {
                float dy = b.Y - a.Y, dz = b.Z - a.Z, l = Mathf.Sqrt(dy * dy + dz * dz);
                return ((p.Y - from.Y) * dy + (p.Z - from.Z) * dz) / l;
            }
            float n0 = p.Y > 1f ? Step01((Along(p, J[0], J[0], J[1]) + 0.10f) / 0.26f) * Step01((-0.36f - p.Z) / 0.16f + 0.3f) : 0f;
            float n1 = p.Y > 1.3f ? Step01((Along(p, J[1], J[1], J[2]) + 0.11f) / 0.22f) : 0f;
            float n2 = p.Y > 1.6f ? Step01((Along(p, J[2], J[1], J[2]) + 0.05f) / 0.1f) : 0f;
            return (n0, n1, n2);
        }

        /// <summary>The bones a point of the skin goes along with: along the trunk by z, up the neck, down each leg by its joints'
        /// own planes, the shoulder and the haunch going half along.</summary>
        static MeshBuilder.Bones HorseBones(Vector3 p)
        {
            Span<float> w = stackalloc float[HorseFrame.Count];
            w.Clear();
            float hind = Step01((p.Z + 0.02f) / 0.34f), fore = Step01((-0.02f - p.Z) / 0.34f);
            var (n0, n1, n2) = NeckShare(p);
            w[HorseFrame.Croup] = hind * (1f - n0); w[HorseFrame.Chest] = fore * (1f - n0); w[HorseFrame.Loin] = (1f - hind - fore) * (1f - n0);
            w[HorseFrame.Neck0] = n0 * (1f - n1); w[HorseFrame.Neck1] = n0 * n1 * (1f - n2); w[HorseFrame.Head] = n0 * n1 * n2;
            float x = Mathf.Abs(p.X), y = p.Y, z = p.Z;
            for (int k = 0; k < 2; k++)
            {
                bool F = k == 0;
                if (F != z < 0f) continue;
                var J = F ? HorseFrame.Fore : HorseFrame.Hind;
                float share;
                if (y < 0.60f) share = 1f;
                else
                {
                    float lat = F ? Step01((x - Ramp(y, 0.64f, -0.01f, 0.73f, 0.02f, 0.74f, 0.02f)) / Ramp(y, 0.64f, 0.02f, 0.73f, 0.10f, 0.74f, 0.10f))
                        : Step01((x - Ramp(y, 0.66f, -0.01f, 0.86f, 0.02f, 0.87f, 0.02f)) / Ramp(y, 0.66f, 0.02f, 0.86f, 0.10f, 0.87f, 0.10f));
                    // (how far it reaches out of the leg's line: toward the belly little, or the belly hangs on it; away from it the whole buttock, the whole breast)
                    float zc = Ramp(y, J[2].Y, J[2].Z, J[1].Y, J[1].Z + (F ? 0f : 0.06f), J[0].Y, J[0].Z), d = (z - zc) * (F ? 1f : -1f);
                    float inn = F ? Ramp(y, 0.62f, 0.30f, 0.75f, 0.16f, 1f, 0.26f) : Ramp(y, 0.62f, 0.30f, 0.75f, 0.18f, 1f, 0.28f);
                    float outw = F ? Ramp(y, 0.60f, 0.25f, 0.78f, 0.22f, 1f, 0.27f) : Ramp(y, 0.60f, 0.40f, 0.78f, 0.40f, 1f, 0.42f);
                    float near = d > 0f ? Step01((inn - d) / (inn * 0.85f)) : Step01((outw + d) / (outw * 0.5f));
                    float t0 = F ? 1.24f : 1.20f, t1 = F ? 0.84f : 0.80f;
                    share = lat * near * Step01((t0 - y) / (t0 - t1));
                }
                if (share <= 0f) continue;
                // how far beyond a joint, across the bend's own plane (wider away from the joint)
                float Past(int j, float wide, float far)
                {
                    var (a, m, c) = (J[j - 1], J[j], J[j + 1]);
                    float l0 = Mathf.Sqrt((m.Y - a.Y) * (m.Y - a.Y) + (m.Z - a.Z) * (m.Z - a.Z)), l1 = Mathf.Sqrt((c.Y - m.Y) * (c.Y - m.Y) + (c.Z - m.Z) * (c.Z - m.Z));
                    float uy = (m.Y - a.Y) / l0 + (c.Y - m.Y) / l1, uz = (m.Z - a.Z) / l0 + (c.Z - m.Z) / l1, l = Mathf.Sqrt(uy * uy + uz * uz);
                    uy /= l; uz /= l;
                    float py = y - m.Y, pz = z - m.Z;
                    return Step01((py * uy + pz * uz) / (wide + far * Mathf.Abs(pz * uy - py * uz)) + 0.5f);
                }
                float s1 = Past(1, F ? 0.20f : 0.22f, F ? 0.5f : 1.1f), s2 = Past(2, 0.10f, 0.5f), s3 = Past(3, 0.07f, 0f);
                for (int i = 0; i < 6; i++) w[i] *= 1f - share;
                int b = HorseFrame.Leg0 + 4 * (k * 2 + (p.X < 0f ? 0 : 1));
                w[b] = share * (1f - s1); w[b + 1] = share * s1 * (1f - s2); w[b + 2] = share * s1 * s2 * (1f - s3); w[b + 3] = share * s1 * s2 * s3;
            }
            return MeshBuilder.Bones.Of(w);
        }

        /// <summary>What of a lock of the mane goes along with the neck and what lifts off it: f 0 at its root .. 1 at its tip.</summary>
        static MeshBuilder.Bones ManeBones(Vector3 p, float f)
        {
            Span<float> w = stackalloc float[HorseFrame.Count];
            w.Clear();
            var (n0, n1, n2) = NeckShare(p);
            n0 = Mathf.Max(n0, 0.15f); f = Step01(f * 1.2f - 0.1f);
            w[HorseFrame.Chest] = 1f - n0; w[HorseFrame.Neck0] = n0 * (1f - n1) * (1f - f); w[HorseFrame.Mane0] = n0 * (1f - n1) * f;
            w[HorseFrame.Neck1] = n0 * n1 * (1f - n2) * (1f - f); w[HorseFrame.Mane1] = n0 * n1 * (1f - n2) * f; w[HorseFrame.Head] = n0 * n1 * n2;
            return MeshBuilder.Bones.Of(w);
        }

        static MeshBuilder.Bones TailBones(Vector3 p)
        {
            Span<float> w = stackalloc float[HorseFrame.Count];
            w.Clear();
            var T = HorseFrame.TailAt; float best = 9f, s = 0f;
            for (int j = 0; j < 4; j++)
            {
                float dy = T[j + 1].Y - T[j].Y, dz = T[j + 1].Z - T[j].Z, py = p.Y - T[j].Y, pz = p.Z - T[j].Z, t = C01((py * dy + pz * dz) / (dy * dy + dz * dz));
                float q = (py - t * dy) * (py - t * dy) + (pz - t * dz) * (pz - t * dz);
                if (q < best) { best = q; s = j + t; }
            }
            for (int j = 0; j < 4; j++) w[HorseFrame.Tail0 + j] = C01(1f - Mathf.Abs(s - (j + 0.5f)));
            if (s < 0.5f) w[HorseFrame.Tail0] += 0.5f - s;
            if (s > 3.5f) w[HorseFrame.Tail0 + 3] += s - 3.5f;
            return MeshBuilder.Bones.Of(w);
        }

        /// <summary>The trunk's skin as a hide one lays things on (a saddle cloth, a girth): t along it (0 the breast, 1 the
        /// buttocks, below 0 round the breast), a round it (0 its left, 0.25 the back, 0.5 its right, 0.75 the belly).</summary>
        sealed class HorseBack : IHide
        {
            /// <summary>Its places are given from here.</summary>
            public const float Up = 1.05f;

            public Vector3 At(float t, float a)
            {
                float z = Mathf.Lerp(-0.60f, 0.68f, Mathf.Max(t, 0.12f)), an = Mathf.Tau * a, be = t < 0.12f ? Mathf.Pi * 0.5f * Mathf.Min(1f, (0.12f - t) / 0.28f) : 0f;
                var from = new Vector3(0, Trunk(z).Y, z);
                var dir = new Vector3(-Mathf.Cos(an) * Mathf.Cos(be), Mathf.Sin(an) * Mathf.Cos(be), -Mathf.Sin(be));
                float r = 0.62f;
                for (int i = 0; i < 28; i++) { float d = HorseField(from + dir * r); r -= d * 0.85f; if (Mathf.Abs(d) < 0.0006f) break; }
                return from + dir * r - new Vector3(0, Up, 0);
            }

            public (Vector3 P, Vector3 N, Vector3 Along) On(float t, float a)
            {
                const float e = 0.012f;
                var p = At(t, a);
                var q = p + new Vector3(0, Up, 0);
                static float F(Vector3 v) => HorseField(v);
                var n = new Vector3(F(q + new Vector3(e, 0, 0)) - F(q - new Vector3(e, 0, 0)), F(q + new Vector3(0, e, 0)) - F(q - new Vector3(0, e, 0)), F(q + new Vector3(0, 0, e)) - F(q - new Vector3(0, 0, e))).Normalized();
                return (p, n, (At(t + e, a) - At(t - e, a)).Normalized());
            }
        }
    }
}
