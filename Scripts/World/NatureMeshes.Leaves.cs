// The wild trees and bushes as they are seen from close by (NatureMeshes.cs has their shapes, the far versions that lie
// inside these, and the plain ones that PlainShapes draws instead): single leaves in sprigs all over the clouds of a
// crown, hanging over them as tiles do over a roof; conifers of whorls of separate boughs with toothed edges and snow
// lying along them; trunks with bark in ridges, knots, moss and bracket mushrooms on roots that grip the ground.
// Sketched in tools/blender_sketch/treelook.py, which mirrors this file.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public static partial class NatureMeshes
    {
        /// <summary>Whether plants are drawn with all their leaves (not where the triangles are what is slow).</summary>
        public static bool Rich => !GraphicsFeature.Started.PlainShapes;

        static float H(int a, int b) => Faceted.H(a, b);
        static Color Sh(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A shade of leaves: the lighter the yellower, the darker the bluer (0.6 deep in the crown .. 1.05 on top).</summary>
        static Func<float, Color> Sunlit(Func<float, Color> leaf) => v =>
        {
            var c = leaf(1f);
            v *= 0.95f;
            return new Color(Mathf.Min(1f, c.R * v * (1f + 0.1f * (v - 0.8f))), Mathf.Min(1f, c.G * v), Mathf.Min(1f, c.B * v * (1f - 0.45f * (v - 0.8f))), c.A);
        };

        /// <summary>One face, lit by its own normal turned `soft` of the way to `round`.</summary>
        static void Leafy(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 round, float soft, Color c0, Color c1, Color c2)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            float l = n.Length();
            if (l < 1e-9f) return;
            n /= l;
            if (n.Dot(round) < 0f) n = -n;
            // (the winding from the true normal, the light from the one turned)
            int a = b.Vert(p0, n, c0, Vector2.Zero), e = b.Vert(p1, n, c1, Vector2.Zero), g = b.Vert(p2, n, c2, Vector2.Zero);
            b.Tri(a, e, g);
            var m = n.Lerp(round, soft).Normalized();
            b.SetNormal(a, m, e, m, g, m);
        }

        /// <summary>Leaves fanned out from one point p of a cloud whose surface looks along n, each folded along its rib. They
        /// hang down over the cloud, a little off it; on its top they spread to all sides.</summary>
        internal static void Sprig(MeshBuilder b, Vector3 p, Vector3 n, int leaves, float size, float slim, Func<float, Color> leaf, float v, int seed)
        {
            var fall = -Vector3.Up + n * n.Y;
            float steep = fall.Length(), yaw = H(seed, 1) * Mathf.Tau;
            var loose = n.Cross(V(Mathf.Cos(yaw), 0.3f, Mathf.Sin(yaw))).Normalized();
            var dn = (fall + loose * Mathf.Max(0f, 0.75f - steep) * 1.4f).Normalized();
            var t1 = n.Cross(dn);
            for (int k = 0; k < leaves; k++)
            {
                float a = (k - (leaves - 1) * 0.5f) + (H(seed, 10 + k) - 0.5f) * 0.7f;
                var d = (n * (0.18f + 0.34f * H(seed, 20 + k)) + dn * Mathf.Cos(a) + t1 * Mathf.Sin(a)).Normalized();
                float len = size * (0.8f + 0.45f * H(seed, 30 + k)), w = len * slim;
                var side = d.Cross(n).Normalized();
                var up = side.Cross(d);
                if (up.Dot(n) < 0f) up = -up;
                Vector3 mid = p + d * len * 0.45f, tip = p + d * len - n * len * 0.1f;
                float vv = v * (0.88f + 0.24f * H(seed, 40 + k));
                Color c = leaf(vv * 1.05f), c2 = leaf(vv * 0.9f);
                Leafy(b, p, mid + side * w - up * w * 0.3f, tip, n, 0.5f, c, c, c);
                Leafy(b, p, tip, mid - side * w - up * w * 0.3f, n, 0.5f, c2, c2, c2);
            }
        }

        /// <summary>A crown: its clouds, dark (they are the shade between the leaves), and sprigs all over them, but not where one
        /// lies in another nor on what looks straight down. per: sprigs on a cloud a metre across; each: called before a
        /// cloud is built (a bush's clumps carry their middles in the UVs).</summary>
        internal static void Foliated(MeshBuilder b, IReadOnlyList<(Vector3 C, Vector3 R, float V)> lumps, Func<float, Color> tint, int seed, float per, float size, float rough = 0.17f, float slim = 0.42f, Action<int> each = null)
        {
            var leaf = Sunlit(tint);
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var (c, r, _) in lumps) { lo = Mathf.Min(lo, c.Y - r.Y); hi = Mathf.Max(hi, c.Y + r.Y); }
            for (int i = 0; i < lumps.Count; i++)
            {
                var (c, r, _) = lumps[i];
                each?.Invoke(i);
                b.Lump(c, r * 0.97f, leaf(0.6f + 0.24f * (c.Y - lo) / (hi - lo)), seed * 100 + i, 1, rough, 0.6f, 0.16f);
                float area = (r.X * r.Y + r.Y * r.Z + r.X * r.Z) / 3f, off = H(seed, i) * Mathf.Tau;
                int m = Math.Max(6, Mathf.RoundToInt(per * area));
                for (int j = 0; j < m; j++)
                {
                    float y = 1f - 2f * (j + 0.5f) / m;
                    if (y < -0.72f) continue;
                    float a = off + j * 2.39996f, q = Mathf.Sqrt(1f - y * y);
                    var n = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                    var p = c + n * r * 0.93f;
                    bool inside = false;
                    for (int o = 0; o < lumps.Count && !inside; o++) inside = o != i && ((p - lumps[o].C) / lumps[o].R).Length() < 0.94f;
                    if (inside) continue;
                    n = (n / r).Normalized();
                    Sprig(b, p, n, 3, size, slim, leaf, 0.66f + 0.2f * (p.Y - lo) / (hi - lo) + 0.2f * Mathf.Max(-0.3f, n.Y), seed * 1000 + i * 100 + j);
                }
            }
        }

        /// <summary>Strips of bark standing out along a trunk, darker grooves between them.</summary>
        internal static void Ridges(MeshBuilder b, Vector3[] path, float[] rs, Color col, int seed, int n)
        {
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Tau * k / n + H(seed, k) * 0.5f;
                int i0 = H(seed, 50 + k) < 0.7f ? 0 : 1, m = path.Length - 1 - i0;
                if (m < 2) continue;
                var pts = new Vector3[m]; var rr = new float[m];
                for (int i = 0; i < m; i++)
                {
                    float aa = a + (i0 + i) * 0.35f;
                    pts[i] = path[i0 + i] + V(Mathf.Cos(aa), 0, Mathf.Sin(aa)) * rs[i0 + i] * 0.9f; rr[i] = rs[i0 + i] * 0.3f;
                }
                rr[^1] = 0f;
                b.Limb(pts, rr, Sh(col, (H(seed, 80 + k) - 0.6f) * 0.22f), 4, seed: seed + k);
            }
        }

        /// <summary>Roots that leave the trunk high, bend over the ground and go in.</summary>
        internal static void Grip(MeshBuilder b, float r0, int n, int seed, Color col, float reach = 0.75f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + H(seed, 300 + i) * 0.7f, len = reach * (0.75f + 0.5f * H(seed, 340 + i));
                var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                var s = V(-d.Z, 0, d.X) * (H(seed, 320 + i) - 0.5f) * 0.7f;
                b.Limb(new[] { d * r0 * 0.45f + V(0, 0.75f, 0), d * (r0 + 0.1f) + V(0, 0.28f, 0), d * (r0 + len * 0.55f) + s * 0.4f + V(0, 0.1f, 0), d * (r0 + len) + s + V(0, -0.12f, 0) },
                    new[] { r0 * 0.4f, r0 * 0.42f, r0 * 0.26f, 0.02f }, Sh(col, (H(seed, 360 + i) - 0.5f) * 0.1f), 6, seed: seed + i);
            }
        }

        /// <summary>A knot hole in a trunk, looking along d: a ring of bark round a dark hollow.</summary>
        internal static void Knot(MeshBuilder b, Vector3 p, Vector3 d, float r, Color col)
        {
            d = d.Normalized();
            var u = Vector3.Up.Cross(d).Normalized(); var w = d.Cross(u);
            const int n = 7;
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++) ring[i] = p + u * Mathf.Cos(Mathf.Tau * i / n) * r * 0.8f + w * Mathf.Sin(Mathf.Tau * i / n) * r * 1.2f + d * 0.02f;
            var hole = col.Darkened(0.65f);
            for (int i = 0; i < n; i++)
            {
                b.Limb(ring[i], ring[(i + 1) % n], r * 0.3f, r * 0.3f, col.Lightened(0.08f), 4, seed: 5 + i);
                Leafy(b, p + d * 0.015f, ring[i], ring[(i + 1) % n], d, 0f, hole, hole, hole);
            }
        }

        /// <summary>Cushions of moss at the given places (the middle, its size).</summary>
        internal static void MossOn(MeshBuilder b, int seed, params (Vector3 P, float R)[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                var (p, r) = at[i];
                b.Lump(p + V(H(seed, i) - 0.5f, 0, H(seed, 9 + i) - 0.5f) * r * 0.6f, V(r, r * 0.42f, r * 0.85f), Sh(Moss, (H(seed, 20 + i) - 0.5f) * 0.2f), seed * 10 + i, 1, 0.22f);
            }
        }

        /// <summary>A bracket mushroom on the bark: half a disc, pale at its rim.</summary>
        internal static void Bracket(MeshBuilder b, Vector3 p, Vector3 d, float r, Color col)
        {
            d = d.Normalized();
            var u = Vector3.Up.Cross(d).Normalized();
            const int n = 6;
            Vector3 Rim(int i) => p + (u * Mathf.Cos(Mathf.Pi * i / n) + d * Mathf.Sin(Mathf.Pi * i / n) * 0.9f) * r;
            Color pale = col.Lightened(0.35f), under = col.Lightened(0.55f);
            for (int i = 0; i < n; i++)
            {
                Leafy(b, p + Vector3.Up * r * 0.42f, Rim(i), Rim(i + 1), Vector3.Up + d * 0.5f, 0.2f, col, pale, pale);
                Leafy(b, p - Vector3.Up * r * 0.1f, Rim(i), Rim(i + 1), Vector3.Down, 0f, under, under, under);
            }
        }

        /// <summary>A conifer's bough from the trunk at height `at` along angle a: a rib that sinks by drop and turns up again at
        /// its end, toothed fronds hanging from both its sides, snow lying along it.</summary>
        static void Frond(MeshBuilder b, float at, float a, float len, float w, float drop, float lift, Color top, Color low, int seed, bool snow)
        {
            var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-d.Z, 0, d.X);
            Vector3 Rib(float t) => d * len * t + Vector3.Up * (at - drop * Mathf.Pow(t, 1.3f) + lift * t * t * t);
            ReadOnlySpan<float> ts = [0f, 0.3f, 0.55f, 0.78f, 1f], ws = [0.55f, 1f, 0.9f, 0.6f];
            for (int i = 0; i < 4; i++)
            {
                Vector3 p0 = Rib(ts[i]), p1 = Rib(ts[i + 1]);
                foreach (int sd in new[] { -1, 1 })
                {
                    int o = i * 2 + (sd > 0 ? 1 : 0);
                    float j = (H(seed, o) - 0.5f) * 0.25f, t = Mathf.Min(1.02f, ts[i + 1] + 0.05f + 0.1f * H(seed, 20 + o));
                    var tooth = Rib(t) + s * sd * w * ws[i] * (1f + j) - Vector3.Up * w * 0.42f * ws[i];
                    Color c0 = top.Lerp(low, ts[i]), c1 = top.Lerp(low, ts[i + 1]), c2 = low.Darkened(0.12f * H(seed, 40 + i));
                    if (sd < 0) { c0 = c0.Darkened(0.07f); c1 = c1.Darkened(0.07f); c2 = c2.Darkened(0.05f); }
                    var round = (Vector3.Up + d * 0.6f + s * sd * 0.35f).Normalized();
                    Leafy(b, p0, tooth, p1, round, 0.45f, c0, c2, c1);
                }
            }
            if (!snow) return;
            float k = 0.62f + 0.3f * H(seed, 60);
            ReadOnlySpan<float> st = [0.02f, 0.35f, 0.7f, 1f], sw = [0.42f, 0.5f, 0.36f, 0f];
            for (int i = 0; i < 3; i++)
            {
                Vector3 q0 = Rib(st[i] * k) + Vector3.Up * 0.05f, q1 = Rib(st[i + 1] * k) + Vector3.Up * 0.05f;
                foreach (int sd in new[] { -1, 1 })
                {
                    Vector3 e0 = q0 + s * sd * w * sw[i] - Vector3.Up * w * 0.12f, e1 = q1 + s * sd * w * sw[i + 1] - Vector3.Up * w * 0.12f;
                    var round = (Vector3.Up * 1.4f + d * 0.5f + s * sd * 0.3f).Normalized();
                    Leafy(b, q0, e0, q1, round, 0.5f, Snow, SnowEdge, Snow);
                    if (sw[i + 1] > 0f) Leafy(b, e0, e1, q1, round, 0.5f, SnowEdge, SnowEdge, Snow);
                }
            }
        }

        /// <summary>Whorls of boughs from y0 (reaching r0) up to y1, fewer and shorter the higher, and a leader on top.</summary>
        static void Conifer(MeshBuilder b, Func<float, Color> tint, float y0, float y1, float r0, float r1, int rows, int per0, int seed, bool snow, float drop, float wide, float vlo = 0.6f, float vhi = 1f, float power = 1f)
        {
            var leaf = Sunlit(tint);
            for (int i = 0; i < rows; i++)
            {
                float t = i / (rows - 1f), y = y0 + (y1 - y0) * Mathf.Pow(t, 0.92f), r = r1 + (r0 - r1) * Mathf.Pow(1f - t, power), v = vlo + (vhi - vlo) * t;
                int n = Math.Max(4, Mathf.RoundToInt(per0 * (1f - 0.5f * t)));
                for (int k = 0; k < n; k++)
                {
                    int q = seed * 100 + i * 12 + k;
                    float a = Mathf.Tau * (k + 0.5f * (i % 2)) / n + (H(q, 1) - 0.5f) * 0.35f, len = r * (0.86f + 0.26f * H(q, 2));
                    Frond(b, y + (H(q, 3) - 0.5f) * 0.14f, a, len, len * wide * (n < 7 ? 1.15f : 1f), len * drop * (1.25f - 0.4f * t), len * 0.12f, leaf(v + 0.02f + 0.08f * H(q, 4)), leaf(v * 0.74f), q, snow);
                }
            }
            b.Turned(V(0, y1, 0), new[] { new Vector2(r1 * 0.55f, -0.35f), new Vector2(r1 * 0.42f, 0f), new Vector2(0f, r1 * 1.5f + 0.35f) }, snow ? Snow : leaf(vhi), 5, seed: seed);
        }

        internal static void Trunk(MeshBuilder b, Vector3[] path, float[] rs, Color bark, int sides, int seed, int ridges, int roots, float rootR, float reach, float dark = 0.12f)
        {
            b.Limb(path, rs, bark.Darkened(dark), sides, seed: seed);
            if (ridges > 0) Ridges(b, path, rs, bark, 30 + seed, ridges);
            Grip(b, rootR, roots, 10 + seed, bark.Darkened(0.04f), reach);
        }

        /// <summary>The near version of a tree with all its leaves (Tree has its parameters). The far one lies within it.</summary>
        static Mesh RichTree(TreeShape shape, Func<float, Color> leaf, Color? fruit, bool snow)
        {
            var b = new MeshBuilder(shape is TreeShape.Fir or TreeShape.TallPine or TreeShape.Spruce ? Foliage.Pine : Foliage.Tree);
            var wood = Palette.Wood;
            var fungus = C("#d99a55");
            switch (shape)
            {
                case TreeShape.Oak:
                {
                    Trunk(b, new[] { V(0, -0.3f, 0), V(0.05f, 0.55f, 0.02f), V(-0.09f, 1.35f, -0.03f), V(0, 2.1f, 0.04f), V(0.05f, 3.3f, 0) }, new[] { 0.4f, 0.29f, 0.25f, 0.23f, 0.1f }, wood, 8, 1, 7, 5, 0.3f, 0.75f);
                    b.Limb(new[] { V(-0.06f, 1.65f, 0), V(0.42f, 2.15f, 0.1f), V(0.75f, 2.4f, 0.28f), V(1.2f, 2.95f, 0.42f) }, new[] { 0.15f, 0.12f, 0.09f, 0.05f }, wood, 6, seed: 2);
                    b.Limb(new[] { V(0, 1.85f, 0), V(-0.42f, 2.25f, -0.16f), V(-0.7f, 2.6f, -0.2f), V(-1.05f, 3.05f, -0.32f) }, new[] { 0.14f, 0.1f, 0.08f, 0.05f }, wood, 6, seed: 3);
                    b.Limb(new[] { V(0.72f, 2.38f, 0.27f), V(0.85f, 2.45f, 0.6f), V(0.8f, 2.75f, 0.95f) }, new[] { 0.05f, 0.035f, 0f }, wood, 4, seed: 4);
                    Knot(b, V(-0.02f, 1.25f, -0.245f), V(0.05f, 0.05f, -1f), 0.1f, wood);
                    MossOn(b, 5, (V(-0.2f, 0.42f, 0.18f), 0.17f), (V(-0.34f, 0.2f, 0.3f), 0.16f), (V(-0.13f, 0.85f, 0.2f), 0.12f), (V(0.45f, 2.27f, 0.12f), 0.13f));
                    Bracket(b, V(0.24f, 1f, 0.1f), V(1, 0, 0.35f), 0.15f, fungus); Bracket(b, V(0.2f, 1.22f, 0.14f), V(1, 0, 0.6f), 0.1f, fungus);
                    Foliated(b, OakCrown, leaf, 21, 44f, 0.44f);
                    if (fruit is Color fc)
                    {
                        var rnd = new Random(6);
                        for (int i = 0; i < 14; i++)
                        {
                            var (c, r, _) = OakCrown[rnd.Next(OakCrown.Length)];
                            float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, -0.6f, 0.4f);
                            var p = c + V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el)) * r * 1.1f;
                            b.Lump(p, 0.14f, fc, 400 + i, 1, 0.05f, 0.7f);
                            b.Lump(p + V(0.05f, 0.06f, 0.05f), 0.05f, fc.Lightened(0.4f), 500 + i, 0, 0.05f);
                            b.Limb(p + V(0, 0.1f, 0), p + V(0.02f, 0.22f, 0), 0.015f, 0.012f, BarkDark, 3);
                        }
                    }
                    break;
                }
                case TreeShape.Poplar:
                    Trunk(b, new[] { V(0, -0.3f, 0), V(0.03f, 0.8f, 0), V(0, 1.9f, 0.02f), V(0, 2.4f, 0) }, new[] { 0.29f, 0.21f, 0.16f, 0.1f }, wood.Darkened(0.06f), 7, 5, 6, 4, 0.22f, 0.55f, 0.1f);
                    Foliated(b, PoplarCrown(), leaf, 22, 52f, 0.38f, 0.15f, 0.4f);
                    break;
                case TreeShape.Umbrella:
                {
                    Trunk(b, new[] { V(0, -0.3f, 0), V(0.12f, 0.45f, 0.02f), V(0.18f, 1.1f, 0), V(0.05f, 1.95f, 0.05f) }, new[] { 0.36f, 0.26f, 0.23f, 0.2f }, wood, 8, 6, 6, 5, 0.27f, 0.75f);
                    var forks = new[] { new[] { V(0.05f, 1.9f, 0.05f), V(0.6f, 2.6f, 0.2f), V(0.75f, 2.95f, 0.15f), V(0.9f, 3.5f, 0.25f) }, new[] { V(0.05f, 1.9f, 0.05f), V(-0.5f, 2.4f, -0.2f), V(-0.72f, 2.75f, -0.22f), V(-1f, 3.05f, -0.3f) },
                        new[] { V(0.05f, 1.9f, 0.05f), V(0.05f, 2.7f, -0.12f), V(-0.1f, 3.4f, -0.1f), V(-0.08f, 4.2f, -0.05f) } };
                    for (int i = 0; i < forks.Length; i++) b.Limb(forks[i], new[] { 0.17f, 0.12f, 0.09f, 0.05f }, wood, 6, seed: 7 + i);
                    Knot(b, V(0.17f, 1.05f, -0.225f), V(0.1f, 0, -1f), 0.09f, wood);
                    MossOn(b, 6, (V(-0.1f, 0.4f, 0.2f), 0.16f), (V(0, 0.8f, 0.2f), 0.12f), (V(0.3f, 2.25f, 0.15f), 0.12f));
                    Foliated(b, UmbrellaCrown, leaf, 23, 46f, 0.4f, 0.2f);
                    break;
                }
                case TreeShape.Birch:
                {
                    var path = new[] { V(0, -0.3f, 0), V(0.05f, 1.2f, 0), V(-0.04f, 2.6f, 0.03f), V(0.06f, 3.9f, 0), V(0.03f, 4.9f, 0) };
                    var rs = new[] { 0.2f, 0.15f, 0.12f, 0.08f, 0.04f };
                    b.Limb(path, rs, Birch, 8, seed: 8);
                    Grip(b, 0.14f, 4, 14, Birch.Lerp(BirchMark, 0.35f), 0.4f);
                    // the bark: dark eyes and seams round it
                    Span<Vector3> q = stackalloc Vector3[4];
                    for (int i = 0; i < 15; i++)
                    {
                        float y = 0.12f + i * 0.27f + (H(41, i) - 0.5f) * 0.16f, a = H(42, i) * Mathf.Tau, w = 0.35f + 0.5f * H(43, i), hh = 0.018f + 0.03f * H(44, i);
                        int k = Math.Min(3, (int)(y / 1.3f));
                        float t = Mathf.Clamp((y - path[k].Y) / (path[k + 1].Y - path[k].Y), 0f, 1f), r = Mathf.Lerp(rs[k], rs[k + 1], t);
                        var c = path[k].Lerp(path[k + 1], t);
                        for (int j = 0; j < 4; j++) q[j] = c + V(Mathf.Cos(a + (j - 1.5f) * w * 0.66f), 0, Mathf.Sin(a + (j - 1.5f) * w * 0.66f)) * (r * 1.02f + 0.004f);
                        var way = q[1].Lerp(q[2], 0.5f) - c;
                        for (int j = 0; j < 3; j++)
                        {
                            Vector3 h0 = Vector3.Up * (j == 0 ? 0f : hh), h1 = Vector3.Up * (j == 2 ? 0f : hh);
                            Leafy(b, q[j] - h0, q[j + 1] - h1, q[j + 1] + h1, way, 0.4f, BirchMark, BirchMark, BirchMark);
                            Leafy(b, q[j] - h0, q[j + 1] + h1, q[j] + h0, way, 0.4f, BirchMark, BirchMark, BirchMark);
                        }
                    }
                    var twig = BirchMark.Lightened(0.25f);
                    b.Limb(new[] { V(0, 2.4f, 0), V(0.3f, 2.95f, 0.1f), V(0.7f, 3.6f, 0.2f) }, new[] { 0.06f, 0.04f, 0f }, twig, 4, seed: 9);
                    b.Limb(new[] { V(0, 2.8f, 0), V(-0.28f, 3.3f, -0.08f), V(-0.65f, 3.85f, -0.25f) }, new[] { 0.06f, 0.04f, 0f }, twig, 4, seed: 10);
                    b.Limb(new[] { V(0.02f, 2.2f, 0), V(0.05f, 2.7f, -0.35f), V(0.1f, 3.2f, -0.62f) }, new[] { 0.06f, 0.04f, 0f }, twig, 4, seed: 12);
                    b.Limb(new[] { V(0, 2.1f, 0), V(-0.12f, 2.6f, 0.32f), V(-0.2f, 3f, 0.6f) }, new[] { 0.06f, 0.04f, 0f }, twig, 4, seed: 13);
                    Foliated(b, BirchCrown, leaf, 24, 70f, 0.32f, 0.18f, 0.42f);
                    break;
                }
                case TreeShape.Fir:
                    Trunk(b, new[] { V(0, -0.3f, 0), V(0, 0.6f, 0), V(0, 1.5f, 0) }, new[] { 0.31f, 0.22f, 0.17f }, Palette.WoodDark, 7, 14, 5, 4, 0.22f, 0.5f, 0.05f);
                    Conifer(b, leaf, 1.4f, 5.45f, 2f, 0.34f, 8, 11, 3, snow, 0.42f, 0.42f);
                    break;
                case TreeShape.Spruce:
                    Trunk(b, new[] { V(0, -0.3f, 0), V(0.02f, 0.7f, 0), V(0, 1.5f, 0) }, new[] { 0.27f, 0.19f, 0.15f }, BarkCold, 7, 16, 0, 4, 0.18f, 0.42f, 0f);
                    Conifer(b, leaf, 1.35f, 7.7f, 1.5f, 0.24f, 11, 10, 4, snow, 0.6f, 0.46f, 0.58f, 0.96f);
                    break;
                default:
                {
                    var bark = C("#a5694a");
                    Trunk(b, new[] { V(0, -0.3f, 0), V(0.05f, 2.5f, 0.02f), V(-0.04f, 5.2f, 0), V(0.02f, 7.6f, 0.02f), V(0, 8.9f, 0) }, new[] { 0.29f, 0.2f, 0.15f, 0.09f, 0f }, bark, 7, 15, 5, 4, 0.2f, 0.5f, 0.08f);
                    for (int i = 0; i < 6; i++)
                    {
                        float y = 1.5f + i * 0.62f, a = H(38, i) * Mathf.Tau;
                        var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                        b.Limb(d * 0.12f + V(0, y, 0), d * (0.4f + 0.3f * H(39, i)) + V(0, y + 0.12f + 0.2f * H(40, i), 0), 0.05f, 0f, bark, 4, seed: 40 + i);
                    }
                    Conifer(b, leaf, 4.9f, 8.4f, 1.3f, 0.3f, 8, 10, 5, snow, 0.4f, 0.46f, 0.66f, 1f, 0.8f);
                    break;
                }
            }
            return Done(b);
        }

        /// <summary>A wild rose: five petals round a gold heart, looking along d.</summary>
        internal static void Rose(MeshBuilder b, Vector3 p, Vector3 d, float r, Color col, int seed)
        {
            var t0 = (Mathf.Abs(d.Y) > 0.95f ? Vector3.Right : d.Cross(Vector3.Up)).Normalized(); var t1 = d.Cross(t0);
            for (int j = 0; j < 5; j++)
            {
                float a = Mathf.Tau * j / 5f + seed;
                Vector3 Q(float x) => p + (t0 * Mathf.Cos(x) + t1 * Mathf.Sin(x)) * r + d * r * 0.4f;
                var c = j % 2 == 0 ? col.Lightened(0.12f) : col;
                Leafy(b, p, Q(a), Q(a + 1.15f), d, 0.3f, c.Darkened(0.12f), c, c);
            }
            b.Lump(p + d * r * 0.25f, r * 0.33f, Gold, seed, 0, 0.05f);
        }
    }
}
