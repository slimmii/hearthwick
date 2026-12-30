// The joiner's, the potter's and the gardener's stock that the props are made with (sketched in
// tools/blender_sketch/proplook.py): carved flowers and scrolled crests, framed panels, stuffed cushions, quilts and hanging
// cloth, barrels and buckets of staves, a cartwright's wheels, courses of stone round a ring or an arch, split logs, books,
// fruit, bread, flowers. Where shapes are plain (GraphicsPreset.PlainShapes) each has a version of a few faces.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        internal static readonly bool Rich = Fittings.Rich;
        internal static int N(int rich, int plain) => Rich ? rich : plain;
        internal static readonly int[] Sides = { -1, 1 };
        internal static readonly Vector3 X = Vector3.Right, Y = Vector3.Up, Fwd = Vector3.Forward;
        /// <summary>The level direction at the angle a (0 along x, a quarter turn along z).</summary>
        internal static Vector3 D(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
        internal static float H(int a, int b) => Faceted.H(a, b);
        internal static Color Vary(Color c, int seed, int k, float by) => Tone(c, (H(seed, k) - 0.5f) * by);

        internal static readonly Color Teal = Palette.Hex("#4f9a90"), Barn = Palette.Hex("#b5503c"), Dusk = Palette.Hex("#5678a8"), Cream = Palette.Hex("#f2e5c4"), Linen = Palette.Hex("#f7f1e6");
        internal static readonly Color Brass = Fittings.Brass, Iron = Palette.Hex("#474a54"), Copper = Fittings.Copper, Wicker = Palette.Hex("#c8915e"), PlasterC = Palette.Hex("#efe3cc"), Rubble = Palette.Hex("#6d675f");
        internal static readonly Color[] Bricks = { Palette.Hex("#b5654a"), Palette.Hex("#a2553f"), Palette.Hex("#c47a58"), Palette.Hex("#8f4c3c") };
        internal static readonly Color[] FieldFlowers = { Palette.Hex("#f7f3ea"), Palette.Hex("#e86a8a"), Palette.Hex("#f2c14e"), Palette.Hex("#7d8fe0"), Palette.Hex("#e2543f"), Palette.Hex("#b98be0") };

        /// <summary>Set while a prop is built that stands in the snow: snow lies on it, nothing flowers round it.</summary>
        [ThreadStatic] public static bool InSnow;
        internal static readonly Color SnowC = Palette.Hex("#f4f7fa");

        /// <summary>A cushion of snow about c, where there is any (InSnow).</summary>
        internal static void SnowOn(MeshBuilder b, Vector3 c, float rx, float rz, float h, int seed)
        {
            if (InSnow) b.Lump(c, new Vector3(rx, h, rz), SnowC, seed, N(1, 0), 0.1f, 0.6f, 0.04f, box: 0.3f);
        }

        // ------------------------------------------------------------------ carved and joined

        /// <summary>A carved flower on a face that looks along n.</summary>
        internal static void Rosette(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float r, Color col, Color? heart = null, int k = 6)
        {
            if (!Rich) return;
            var v = n.Cross(u);
            for (int i = 0; i < k; i++)
            {
                float a = Mathf.Tau * i / k;
                Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a), s = v * Mathf.Cos(a) - u * Mathf.Sin(a);
                Vector3 t = c + d * r + n * (r * 0.08f), m = c + d * (r * 0.55f) + n * (r * 0.3f), f = c + n * (r * 0.12f);
                foreach (int q in Sides)
                {
                    var e = c + d * (r * 0.62f) + s * (q * r * 0.34f) + n * (r * 0.02f);
                    b.Triangle(f, m, e, col, FaceTo(f, m, e, n)); b.Triangle(m, t, e, col, FaceTo(m, t, e, n));
                }
            }
            b.Rivet(c + n * (r * 0.1f), n, r * 0.26f, heart ?? Brass);
        }

        internal static Vector3 FaceTo(Vector3 a, Vector3 b, Vector3 c, Vector3 way) { var n = (b - a).Cross(c - a).Normalized(); return n.Dot(way) < 0f ? -n : n; }

        /// <summary>A framed panel on a face: stiles and rails t wide, d thick, round a field raised in its middle.</summary>
        internal static void Panel(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float w, float h, Color frame, Color field, float t = 0.07f, float d = 0.03f)
        {
            var v = n.Cross(u); if (v.Y < 0f) v = -v;
            if (!Rich) { b.Slab(c + n * (d * 0.25f), u, n, new Vector3(w, h, d * 0.5f), frame, true); b.Fan(field, n, [c - u * (w * 0.5f - t) - v * (h * 0.5f - t) + n * (d * 0.5f + 0.004f), c + u * (w * 0.5f - t) - v * (h * 0.5f - t) + n * (d * 0.5f + 0.004f), c + u * (w * 0.5f - t) + v * (h * 0.5f - t) + n * (d * 0.5f + 0.004f), c - u * (w * 0.5f - t) + v * (h * 0.5f - t) + n * (d * 0.5f + 0.004f)]); return; }
            b.Border(c, u, n, w, h, t, d, frame);
            w = w * 0.5f - t; h = h * 0.5f - t;
            float q = Mathf.Min(w, h) * 0.3f;
            Vector3 O(int i) => c + u * ((i is 1 or 2 ? 1 : -1) * w) + v * ((i >= 2 ? 1 : -1) * h) + n * 0.003f;
            Vector3 I(int i) => c + u * ((i is 1 or 2 ? 1 : -1) * (w - q)) + v * ((i >= 2 ? 1 : -1) * (h - q)) + n * (d * 0.75f);
            for (int i = 0; i < 4; i++) b.Fan(Tone(field, i == 2 ? 0.1f : i == 0 ? -0.12f : 0f), n, [O(i), O((i + 1) & 3), I((i + 1) & 3), I(i)]);
            b.Fan(field, n, [I(0), I(1), I(2), I(3)]);
        }

        /// <summary>A bunch of flowers painted on a panel, s high.</summary>
        internal static void Posy(MeshBuilder b, Vector3 at, Vector3 u, Vector3 n, float s, Color c0, Color c1)
        {
            if (!Rich) return;
            Vector3 P(float x, float y) => at + (u * x + Y * y) * s + n * 0.002f;
            for (int k = 0; k < 4; k++)
            {
                float dx = k == 1 ? -0.2f : k == 2 ? 0.2f : 0f, dy = k == 0 ? 0.66f : k == 3 ? 0.24f : 0.42f;
                b.Fan(LeafDk, n, [P(-0.015f, -0.3f), P(0.015f, -0.3f), P(dx + 0.012f, dy), P(dx - 0.012f, dy)]);
                float way = (k & 1) == 0 ? 1f : -1f, y = -0.16f + 0.13f * k;
                b.Fan(Palette.Leaf, n, [P(0, y), P(way * 0.1f, y - 0.03f), P(way * 0.24f, y + 0.12f), P(way * 0.08f, y + 0.08f)]);
                Rosette(b, P(dx, dy), u, n, 0.13f * s, k == 0 ? c0 : k == 3 ? Palette.Hex("#e8a33a") : c1);
            }
        }
        internal static readonly Color LeafDk = Palette.LeafDark, Grassy = Palette.Hex("#7dbb55");

        /// <summary>A turned leg or post with a knob on it.</summary>
        internal static void Turned(MeshBuilder b, Vector3 foot, float h, float r, Color col, Color? knob = null, int seg = 10)
        {
            b.TurnedPost(foot, h, r, col, N(seg, 6));
            if (knob is not { } k) return;
            Vector2 P(float x, float y) => new(r * x, r * y);
            if (Rich) b.Lathe(foot + Y * h, new[] { P(0.5f, 0), P(0.55f, 0.3f), P(1.15f, 0.9f), P(1.1f, 1.6f), P(0.5f, 2.3f), P(0, 2.6f) }, k, seg);
            else b.Sphere(foot + Y * (h + r * 1.1f), r * 1.15f, k, 3, 6);
        }

        /// <summary>A round part from its profile (radius, height).</summary>
        internal static void Turn(MeshBuilder b, Vector3 c, Color col, int seg, params float[] rh)
        {
            var p = new Vector2[rh.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(rh[i * 2], rh[i * 2 + 1]);
            b.Lathe(c, p, col, Rich ? seg : Math.Max(5, seg / 2 + 1));
        }

        /// <summary>The upper side of something flat and round (a plate's), from its profile (radius, height).</summary>
        internal static void Dish(MeshBuilder b, Vector3 c, Color col, int seg, params float[] rh)
        {
            seg = Rich ? seg : Math.Max(5, seg / 2 + 1);
            var g = new Vector3[rh.Length / 2, seg];
            for (int i = 0; i < rh.Length / 2; i++) for (int j = 0; j < seg; j++) g[i, j] = c + D(Mathf.Tau * j / seg) * rh[i * 2] + Y * rh[i * 2 + 1];
            b.Grid(g, col, wrapU: true, inside: (i, j) => g[i, j] - Y);
        }

        internal static float[] Same(float v, int n) { var a = new float[n]; Array.Fill(a, v); return a; }

        /// <summary>A bent rod through the points.</summary>
        internal static void Rod(MeshBuilder b, float r, Color col, params Vector3[] p) { var w = Same(r, p.Length); b.Sweep(p, w, w, col, N(6, 4)); }

        /// <summary>A round thing that swells and tapers along the points: a radius for each, flat squeezing it one way.</summary>
        internal static void Loft(MeshBuilder b, Color col, int seg, Vector3[] p, float[] r, float flat = 1f, Vector3? up = null, float n = 2f)
        {
            var d = new float[r.Length];
            for (int i = 0; i < d.Length; i++) d[i] = r[i] * flat;
            b.Sweep(p, r, d, col, N(seg, Math.Max(4, seg / 2)), up == null ? null : new[] { up.Value }, n);
        }

        /// <summary>A head board: straight sides from y0 to y1, over it an arch `rise` high between two shoulders with scrolls, a rounded
        /// moulding along its top.</summary>
        internal static void Crest(MeshBuilder b, float w, float y0, float y1, float z0, float z1, Color col, float rise = 0.26f, bool scrolls = true)
        {
            int n = N(14, 6);
            float F(float x) => y1 + rise * (0.5f + 0.5f * Mathf.Cos(Mathf.Pi * Mathf.Min(1f, Mathf.Abs(x) / 0.72f))) - 0.05f * Mathf.Max(0f, Mathf.Abs(x) - 0.72f) / 0.28f;
            var top = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float x = 2f * i / n - 1f; top[i] = V(x * w * 0.5f, F(x) + 0.012f, (z0 + z1) * 0.5f); }
            using (b.Of(Finish.Wood))
                for (int i = 0; i < n; i++)
                {
                    float x0 = top[i].X, x1 = top[i + 1].X, h0 = top[i].Y, h1 = top[i + 1].Y;
                    b.Fan(col, Fwd, [V(x0, y0, z0), V(x1, y0, z0), V(x1, h1, z0), V(x0, h0, z0)]);
                    b.Fan(col, -Fwd, [V(x0, y0, z1), V(x1, y0, z1), V(x1, h1, z1), V(x0, h0, z1)]);
                }
            float t = Mathf.Abs(z1 - z0) * 0.5f;
            b.Sweep(top, Same(t + 0.022f, n + 1), Same(0.03f, n + 1), col.Lightened(0.1f), N(8, 4), n: 3f);
            if (scrolls) foreach (int s in Sides) b.Scroll(V(s * w * 0.4f, y1 - 0.02f, z0 - 0.012f), X * s, Y, 0.075f, 0.012f, 1.7f, -1.4f, 0.014f, col.Lightened(0.12f), 12, 4);
        }

        /// <summary>A low crest over a cupboard or a shelf, w wide at y, its waves carved, a flower in its middle.</summary>
        internal static void Cresting(MeshBuilder b, float w, float y, float z0, float z1, Color col, float rise = 0.2f)
        {
            int n = N(14, 5);
            float F(float x) => y + 0.03f + rise * Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(x), 1.6f)) + rise * 0.16f * Mathf.Cos(x * 9f);
            var top = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float x = 2f * i / n - 1f; top[i] = V(x * w * 0.5f, F(x), (z0 + z1) * 0.5f); }
            using (b.Of(Finish.Wood))
                for (int i = 0; i < n; i++)
                {
                    b.Fan(col, Fwd, [V(top[i].X, y, z0), V(top[i + 1].X, y, z0), V(top[i + 1].X, top[i + 1].Y, z0), V(top[i].X, top[i].Y, z0)]);
                    b.Fan(col, -Fwd, [V(top[i].X, y, z1), V(top[i + 1].X, y, z1), V(top[i + 1].X, top[i + 1].Y, z1), V(top[i].X, top[i].Y, z1)]);
                }
            b.Sweep(top, Same(Mathf.Abs(z1 - z0) * 0.5f + 0.014f, n + 1), Same(0.018f, n + 1), col.Lightened(0.1f), N(6, 4), n: 3f);
            Rosette(b, V(0, y + rise * 0.52f, z0 - 0.004f), X, Fwd, rise * 0.38f, Linen);
        }

        /// <summary>A cornice in steps round a cupboard's top: its middle, how wide and deep the cupboard is.</summary>
        internal static void Cornice(MeshBuilder b, float y, float zc, float w, float d, Color dk, Color li)
        {
            if (!Rich) { b.RoundBox(V(0, y + 0.07f, zc - 0.03f), V(w + 0.14f, 0.16f, d + 0.1f), 0.03f, dk, 1); return; }
            b.Box(V(0, y + 0.035f, zc), V(w + 0.03f, 0.07f, d + 0.02f), dk);
            b.Box(V(0, y + 0.09f, zc - 0.015f), V(w + 0.09f, 0.05f, d + 0.06f), li);
            b.RoundBox(V(0, y + 0.14f, zc - 0.03f), V(w + 0.18f, 0.055f, d + 0.12f), 0.02f, dk, 1);
        }

        /// <summary>A strap hinge with a scrolled end, from x along `way`.</summary>
        internal static void Hinge(MeshBuilder b, Vector3 p, float way, float len)
        {
            b.Slab(p + X * (way * len * 0.5f), X, Fwd, V(len, 0.035f, 0.012f), Iron, true);
            b.Scroll(p + X * (way * len) + Fwd * 0.004f, X * -way, Y, 0.034f, 0.008f, 1.6f, 1.1f, 0.007f, Iron, 8, 4);
        }

        /// <summary>A brass drop handle or knob on a face looking to -z.</summary>
        internal static void Knob(MeshBuilder b, Vector3 p, float r = 0.026f)
        {
            if (Rich) b.TurnedZ(p, new Vector2[] { new(0, -r * 2f), new(r * 0.8f, -r * 1.8f), new(r, -r * 1.1f), new(r * 0.45f, -r * 0.4f), new(r * 0.9f, 0) }, Brass, 8);
            else b.Sphere(p + Fwd * r, r * 1.1f, Brass, 3, 5);
        }

        /// <summary>Boards side by side along x over w, each a shade of its own; along z: laid the other way.</summary>
        internal static void Boards(MeshBuilder b, Vector3 c, Vector3 size, int n, Color col, int seed, bool alongX = true, float gap = 0.008f)
        {
            if (!Rich) { b.Box(c, size, col); return; }
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n - 0.5f;
                b.Box(c + (alongX ? V(0, 0, t * size.Z) : V(t * size.X, 0, 0)), alongX ? V(size.X, size.Y, size.Z / n - gap) : V(size.X / n - gap, size.Y, size.Z), Vary(col, seed, k, 0.14f));
            }
        }
        /// <summary>Upright boards side by side on a face, from the left.</summary>
        internal static void Palings(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float w, float h, float th, int cnt, Color col, int seed)
        {
            if (!Rich) { b.Slab(c, u, n, V(w, h, th), col, true); return; }
            // (a thin dark board behind them: nothing shines through between them)
            b.Slab(c, u, n, V(w - 0.02f, h - 0.02f, th * 0.3f), col.Darkened(0.6f), true);
            for (int k = 0; k < cnt; k++) b.Slab(c + u * (((k + 0.5f) / cnt - 0.5f) * w), u, n, V(w / cnt - 0.008f, h, th), Vary(col, seed, k, 0.16f));
        }

        // ------------------------------------------------------------------ cloth

        /// <summary>A stuffed cushion, plump in the middle, its corners drawn out, w by d, h thick, corded in trim.</summary>
        internal static void Cushion(MeshBuilder b, Vector3 c, float w, float h, float d, Color col, Color? trim = null)
        {
            if (!Rich) { b.RoundBox(c, V(w, h * 0.85f, d), h * 0.4f, col, 1); return; }
            const int n = 8;
            Vector3 P(float x, float y, float s)
            {
                float f = Mathf.Sqrt(Mathf.Max(0f, (1f - x * x * x * x) * (1f - y * y * y * y))), ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                return c + V(x * (1f - 0.1f * (1f - y * y) * ax * ax * ax) * w * 0.5f, s * f * h * 0.5f, y * (1f - 0.1f * (1f - x * x) * ay * ay * ay) * d * 0.5f);
            }
            using var _ = b.Of(Finish.Cloth);
            foreach (int s in Sides)
            {
                var g = new Vector3[n + 1, n + 1];
                for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) g[i, j] = P(2f * i / n - 1f, 2f * j / n - 1f, s);
                b.Grid(g, col, inside: (_, _) => c - Y * (s * h));
            }
            if (trim is not { } tc) return;
            var ring = new Vector3[17];
            for (int k = 0; k < 17; k++)
            {
                int q = k / 4 % 4; float t = (k % 4) / 2f - 1f;
                ring[k] = q switch { 0 => P(t, -1, 0), 1 => P(1, t, 0), 2 => P(-t, 1, 0), _ => P(-1, -t, 0) };
            }
            b.Sweep(ring, Same(0.013f, 17), Same(0.013f, 17), tc, 5, roundCaps: false);
        }

        /// <summary>The colours of a patchwork about c: itself, lighter, linen, one across the wheel from it, darker.</summary>
        internal static Color[] Patchwork(Color c)
        {
            c.ToHsv(out float h, out float s, out float v);
            var over = Color.FromHsv((h + 0.46f) % 1f, Mathf.Clamp(s * 0.62f, 0.2f, 0.46f), Mathf.Clamp(v, 0.66f, 0.84f));
            var by = Color.FromHsv((h + 0.93f) % 1f, Mathf.Clamp(s * 0.55f, 0.2f, 0.42f), Mathf.Clamp(v * 0.9f, 0.5f, 0.74f));
            return new[] { c.Lerp(Cream, 0.12f), Cream, over, by, c.Lerp(Cream, 0.5f) };
        }

        /// <summary>A quilt over a bed from z0 to z1, its top at y, hanging over both sides: patches, plump between their seams, a wavy hem.</summary>
        internal static void Quilt(MeshBuilder b, float hw, float y, float z0, float z1, Color c, float hang = 0.27f)
        {
            using var _ = b.Of(Finish.Cloth);
            var cols = Patchwork(c);
            int nx = Mathf.Max(3, Mathf.RoundToInt(2f * hw / 0.31f)), nz = Mathf.Max(3, Mathf.RoundToInt((z1 - z0) / 0.31f)), sub = N(3, 1);
            float Edge(float x) { float o = Mathf.Max(0f, Mathf.Abs(x) - 0.86f) / 0.14f; return 0.05f * o * o; }
            var under = V(0, y - 1f, (z0 + z1) * 0.5f);
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    var g = new Vector3[sub + 1, sub + 1];
                    for (int p = 0; p <= sub; p++)
                        for (int q = 0; q <= sub; q++)
                        {
                            float fx = p / (float)sub, fz = q / (float)sub, x = 2f * (i + fx) / nx - 1f;
                            float puff = 0.034f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * fx) * Mathf.Sin(Mathf.Pi * fz)));
                            g[p, q] = V(x * hw, y + puff - Edge(x), Mathf.Lerp(z0, z1, (k + fz) / nz));
                        }
                    b.Grid(g, cols[(k * 2 + i * 3 + (k * i & 1)) % 5], inside: (_, _) => under);
                }
            int m = nz * N(4, 1);
            foreach (int s in Sides)
            {
                var g = new Vector3[4, m + 1];
                for (int j = 0; j <= m; j++)
                    for (int r = 0; r < 4; r++)
                    {
                        float t = r / 3f, w = Rich ? 0.02f * Mathf.Sin(j * 1.25f + s) * t : 0f;
                        g[r, j] = V(s * (hw + (r == 0 ? 0f : 0.02f) + w), y - 0.05f - (hang - 0.05f) * t + (r == 3 && Rich ? 0.014f * Mathf.Sin(j * 1.7f) : 0f), Mathf.Lerp(z0, z1, j / (float)m));
                    }
                b.Grid(g, c, colorAt: (r, _) => r == 3 ? Cream : r == 2 ? c.Lightened(0.05f) : c, inside: (_, _) => under);
            }
        }

        /// <summary>Cloth hanging from the line a to c (level), h long, in folds that deepen to its hem; stripes: how many folds to a colour
        /// (0: one colour). Seen from both sides.</summary>
        internal static void Hanging(MeshBuilder b, Vector3 a, Vector3 c, Vector3 n, float h, Color c0, Color c1, float fold = 0.13f, float deep = 0.035f, float hem = 0.02f, int stripes = 1)
        {
            using var _ = b.Of(Finish.Cloth);
            float ln = a.DistanceTo(c);
            int folds = Mathf.Max(2, Mathf.RoundToInt(ln / fold)), per = N(4, 1);
            if (!Rich)
            {
                int m = stripes > 0 ? Math.Min(folds, 9) : 1;
                for (int j = 0; j < m; j++) foreach (int s in Sides) b.Fan((j & 1) == 0 ? c0 : c1, n * s, [At(j / (float)m, 0), At((j + 1f) / m, 0), At((j + 1f) / m, 1), At(j / (float)m, 1)]);
                return;
            }
            if (stripes <= 0)
            {
                int m = folds * per;
                var g = new Vector3[4, m + 1];
                for (int j = 0; j <= m; j++) for (int r = 0; r < 4; r++) g[r, j] = At(j / (float)m, r / 3f);
                b.Grid(g, c0, inside: (r, j) => g[r, j] - n, doubleSided: true, colorAt: (r, j) => r == 3 ? c0.Darkened(0.08f) : c0);
                return;
            }
            for (int f = 0; f < folds; f++)
            {
                var g = new Vector3[4, per + 1];
                for (int j = 0; j <= per; j++) for (int r = 0; r < 4; r++) g[r, j] = At((f + j / (float)per) / folds, r / 3f);
                b.Grid(g, f / stripes % 2 == 0 ? c0 : c1, inside: (r, j) => g[r, j] - n, doubleSided: true);
            }
            Vector3 At(float t, float y)
            {
                float w = Rich ? Mathf.Sin(t * folds * Mathf.Tau) : 0f;
                return a.Lerp(c, t) + Vector3.Down * (h * y + (y > 0.99f ? hem * Mathf.Sin(t * folds * 2.2f) : 0f)) + n * (deep * (0.25f + 0.75f * y) * (0.5f + 0.5f * w));
            }
        }

        /// <summary>A striped canopy over a ridge along x at the height y1, down to eaves y0 at z = -d and d, hw to each side; the cloth sags
        /// between its stripes' seams, scallops hang from its eaves; its ends closed.</summary>
        internal static void Canopy(MeshBuilder b, float hw, float d, float y0, float y1, Color c0, Color c1, int stripes = 10, float drop = 0.2f)
        {
            int rows = N(6, 3);
            Vector3 F(float x, float t, float s, float lift) => V(x, y1 - (y1 - y0) * Mathf.Pow(t, 0.82f) - 0.05f * Mathf.Sin(Mathf.Pi * t) + lift, s * d * t);
            using (b.Of(Finish.Cloth))
                foreach (int s in Sides)
                {
                    for (int i = 0; i < stripes; i++)
                    {
                        float x0 = (2f * i / stripes - 1f) * hw, x1 = (2f * (i + 1) / stripes - 1f) * hw;
                        int m = N(2, 1);
                        var g = new Vector3[rows + 1, m + 1];
                        for (int r = 0; r <= rows; r++) for (int j = 0; j <= m; j++) g[r, j] = F(Mathf.Lerp(x0, x1, j / (float)m), r / (float)rows, s, m == 2 && j == 1 ? 0.024f : 0f);
                        b.Grid(g, (i & 1) == 0 ? c0 : c1, inside: (r, j) => g[r, j] - V(0, 1, s * 0.5f), doubleSided: true);
                    }
                    // (the open end under the ridge, left and right)
                    foreach (int q in Sides)
                        for (int r = 0; r < rows; r++)
                        {
                            Vector3 p0 = F(q * hw, r / (float)rows, s, 0), p1 = F(q * hw, (r + 1f) / rows, s, 0);
                            b.Fan(c1, X * q, [p0, p1, V(q * hw, y0, p1.Z), V(q * hw, y0, p0.Z)]); b.Fan(c1.Darkened(0.2f), X * -q, [p0, p1, V(q * hw, y0, p1.Z), V(q * hw, y0, p0.Z)]);
                        }
                }
            foreach (int s in Sides) b.Valance(V(-hw, y0 + 0.02f, s * (d + 0.005f)), V(hw, y0 + 0.02f, s * (d + 0.005f)), V(0, 0, s), drop, 2f * hw / stripes, c0, c1);
            foreach (int s in Sides) b.Valance(V(s * (hw + 0.005f), y0 + 0.02f, -d), V(s * (hw + 0.005f), y0 + 0.02f, d), V(s, 0, 0), drop, 2f * hw / stripes, c1, c0);
        }

        // ------------------------------------------------------------------ the cooper

        /// <summary>An open tub or bucket of staves on p: its radius below and above, its height, filled to `full` of it.</summary>
        internal static void Tub(MeshBuilder b, Vector3 p, float r0, float r1, float h, Color wood, Color? fill = null, float full = 0.82f, int staves = 12, int seed = 3, bool hoops = true)
        {
            float R(float t) => Mathf.Lerp(r0, r1, t);
            if (!Rich)
            {
                b.Cylinder(p, p + Y * h, r0, r1, wood, 9, true, false);
                InnerWall(b, p + Y * (h * 0.4f), h * 0.6f, R(0.4f) * 0.9f, r1 * 0.9f, wood.Darkened(0.2f), 9);
            }
            else
                for (int j = 0; j < staves; j++)
                {
                    float a0 = Mathf.Tau * j / staves, a1 = Mathf.Tau * (j + 1) / staves, e = 0.12f / staves * 3f;
                    var c = Vary(wood, seed, j, 0.2f); float top = h * (0.985f + 0.03f * H(seed + 1, j));
                    var g = new Vector3[2, 4];
                    for (int i = 0; i < 2; i++)
                    {
                        float r = R(i), y = i * top;
                        g[i, 0] = p + D(a0) * (r - 0.012f) + Y * y; g[i, 1] = p + D(a0 + e) * r + Y * y; g[i, 2] = p + D(a1 - e) * r + Y * y; g[i, 3] = p + D(a1) * (r - 0.012f) + Y * y;
                    }
                    b.Grid(g, c, inside: (i, _) => p + Y * (i * h));
                    float ri = r1 - Mathf.Min(0.035f, r1 * 0.14f);
                    Vector3 i0 = p + D(a0) * ri + Y * top, i1 = p + D(a1) * ri + Y * top;
                    b.Fan(c.Lightened(0.12f), Y, [g[1, 0], g[1, 3], i1, i0]);
                    b.Fan(c.Darkened(0.25f), -D((a0 + a1) * 0.5f), [i0, i1, p + D(a1) * (R(0.45f) * 0.86f) + Y * (h * 0.45f), p + D(a0) * (R(0.45f) * 0.86f) + Y * (h * 0.45f)]);
                }
            if (fill is { } f) b.Cylinder(p + Y * (h * full - 0.005f), p + Y * (h * full), R(full) * 0.93f, R(full) * 0.93f, f, N(16, 9), false, true);
            if (hoops) foreach (float t in new[] { 0.2f, 0.74f }) Band(b, p, R, t, h, Mathf.Min(0.024f, h * 0.07f));
        }

        internal static void Band(MeshBuilder b, Vector3 p, Func<float, float> r, float t, float h, float hw)
        {
            float y = t * h, e = hw / h;
            Turn(b, p, Iron, 18, r(t - e) - 0.004f, y - hw, r(t - e) + 0.01f, y - hw * 0.85f, r(t + e) + 0.01f, y + hw * 0.85f, r(t + e) - 0.004f, y + hw);
        }

        /// <summary>A bucket with its bail.</summary>
        internal static void Bucket(MeshBuilder b, Vector3 p, float r, float h, Color wood, Color? fill = null, bool bail = true)
        {
            Tub(b, p, r * 0.78f, r, h, wood, fill, 0.82f, 10);
            if (bail) Rod(b, 0.011f, Iron, p + V(-r, h * 0.95f, 0), p + V(-r * 0.8f, h * 1.35f, 0), p + V(0, h * 1.6f, 0), p + V(r * 0.8f, h * 1.35f, 0), p + V(r, h * 0.95f, 0));
        }

        // ------------------------------------------------------------------ the cartwright

        /// <summary>A wheel round the local y axis, r big and w wide: a rim of felloes, waisted spokes, a banded hub, an iron tyre.</summary>
        internal static void CartWheel(MeshBuilder b, float r, float w, int spokes, Color wood, bool tyre = true)
        {
            if (!Rich) { Wheel(b, r * 0.88f, w * 0.55f, Math.Min(spokes, 6), wood, wood, w * 1.8f, tyre); return; }
            var li = wood.Lightened(0.08f);
            for (int k = 0; k < spokes; k++)
            {
                float a0 = Mathf.Tau * k / spokes + 0.02f, a1 = Mathf.Tau * (k + 1) / spokes - 0.02f;
                var g = new Vector3[4, 4];
                for (int i = 0; i < 4; i++)
                {
                    var d = D(Mathf.Lerp(a0, a1, i / 3f));
                    g[i, 0] = d * (r * 0.82f) - Y * (w * 0.36f); g[i, 1] = d * (r * 0.97f) - Y * (w * 0.42f); g[i, 2] = d * (r * 0.97f) + Y * (w * 0.42f); g[i, 3] = d * (r * 0.82f) + Y * (w * 0.36f);
                }
                b.Grid(g, Vary(wood, 5, k, 0.14f), wrapU: true, inside: (i, _) => D(Mathf.Lerp(a0, a1, i / 3f)) * (r * 0.9f));
                var e = D(Mathf.Tau * (k + 0.5f) / spokes);
                b.Sweep(new[] { e * (r * 0.12f), e * (r * 0.3f), e * (r * 0.55f), e * (r * 0.86f) }, new[] { w * 0.22f, w * 0.26f, w * 0.16f, w * 0.2f }, new[] { w * 0.2f, w * 0.24f, w * 0.15f, w * 0.19f }, li, 6, roundCaps: false);
            }
            if (tyre) Turn(b, Vector3.Zero, Iron, 24, r * 0.95f, -w * 0.5f, r, -w * 0.5f, r, w * 0.5f, r * 0.95f, w * 0.5f);
            Turn(b, Vector3.Zero, wood.Darkened(0.12f), 12, 0, -w * 1.1f, r * 0.1f, -w * 1.1f, r * 0.13f, -w * 0.85f, r * 0.19f, -w * 0.4f, r * 0.19f, w * 0.4f, r * 0.13f, w * 0.85f, r * 0.1f, w * 1.1f, 0, w * 1.1f);
            foreach (int s in Sides) Turn(b, Y * (s * 0.62f * w), Iron, 12, r * 0.16f, -w * 0.13f, r * 0.19f, -w * 0.12f, r * 0.19f, w * 0.12f, r * 0.16f, w * 0.13f);
        }

        // ------------------------------------------------------------------ the mason

        internal static Color StoneOf(int seed, int k, Color? tint, float moss)
        {
            var c = Vary(BuildingMesher.Pick(BuildingMesher.FieldStones, H(seed, k)), seed + 1, k, 0.13f);
            if (tint is { } t) c = c.Lerp(t, 0.6f);
            return H(seed + 2, k) < moss ? c.Lerp(BuildingMesher.MossDark, 0.42f) : c;
        }

        /// <summary>One course of stones round a ring (a well, a pond's edge): r outside, d deep, from y0 to y1, k of them.</summary>
        internal static void RingStones(MeshBuilder b, Vector3 c, float r, float y0, float y1, int k, float d, int seed, Color? tint = null, float moss = 0.3f)
        {
            using var _ = b.Of(Finish.Stone);
            if (!Rich) { b.Cylinder(c + Y * y0, c + Y * y1, r, r, StoneOf(seed, 1, tint, 0f), 10, false, true); return; }
            float half = 0.5f * (seed & 1);
            for (int i = 0; i < k; i++)
            {
                float a0 = Mathf.Tau * (i + half) / k + 0.012f / r, a1 = Mathf.Tau * (i + 1 + half) / k - 0.012f / r, o = r + 0.03f * H(seed + 3, i), e = 0.04f / r;
                const float ch = 0.032f;
                var g = new Vector3[4, 6];
                for (int q = 0; q < 4; q++)
                {
                    var u = D(q switch { 0 => a0, 1 => a0 + e, 2 => a1 - e, _ => a1 });
                    float f = q is 0 or 3 ? o - ch : o;
                    g[q, 0] = c + u * (r - d) + Y * y0; g[q, 1] = c + u * (f - ch) + Y * y0; g[q, 2] = c + u * f + Y * (y0 + ch); g[q, 3] = c + u * f + Y * (y1 - ch); g[q, 4] = c + u * (f - ch) + Y * y1; g[q, 5] = c + u * (r - d) + Y * y1;
                }
                var mid = c + D((a0 + a1) * 0.5f) * (r - d * 0.5f) + Y * ((y0 + y1) * 0.5f);
                b.Grid(g, StoneOf(seed, i, tint, moss), inside: (_, _) => mid);
            }
        }

        /// <summary>Stones (or bricks) round an arched opening in a face at z0 (it looks to -z), back to z1: r its inside, d their height, n of
        /// them, springing at y0; sx squeezes it; the key stone stands proud.</summary>
        internal static void ArchStones(MeshBuilder b, Vector3 c, float r, float d, int n, float z0, float z1, int seed, Color[] cols = null, Color? tint = null, float sx = 1f, float key = 1.2f)
        {
            using var _ = b.Of(cols == null ? Finish.Stone : Finish.Clay);
            if (!Rich) n = Math.Max(5, n / 2) | 1;
            for (int k = 0; k < n; k++)
            {
                bool top = k == n / 2 && Rich;
                float a0 = Mathf.Pi * k / n + 0.012f, a1 = Mathf.Pi * (k + 1) / n - 0.012f, zz = z0 - 0.02f * H(seed + 2, k) - (top ? 0.02f : 0f), r1 = (r + d) * (top ? 1f + (key - 1f) * 0.5f : 1f);
                var col = cols != null ? Vary(cols[(k * 3 + seed) % cols.Length], seed, k, 0.1f) : StoneOf(seed, k, tint, 0.12f).Lightened(0.05f);
                Vector3 F(float a, float q, float z) => c + V(Mathf.Cos(a) * q * sx, Mathf.Sin(a) * q, z);
                Vector3[] A = { F(a0, r, zz), F(a1, r, zz), F(a1, r1, zz), F(a0, r1, zz) }, B = { F(a0, r, z1), F(a1, r, z1), F(a1, r1, z1), F(a0, r1, z1) };
                b.Fan(col, Fwd, A);
                var mid = (A[0] + A[1] + A[2] + A[3]) * 0.25f;
                for (int i = 0; i < 4; i++) { int j = (i + 1) & 3; b.Fan(col.Darkened(i == 0 ? 0.25f : 0.08f), (A[i] + A[j]) * 0.5f - mid, [A[i], A[j], B[j], B[i]]); }
            }
        }

        /// <summary>Slabs of stone side by side along x under a hearth, on a sill: the middle of their top.</summary>
        internal static void Flags(MeshBuilder b, Vector3 top, float w, float th, float d, int n, Color col, int seed)
        {
            for (int k = 0; k < (Rich ? n : 1); k++)
            {
                float s = w / (Rich ? n : 1);
                b.RoundBox(top + V((k + 0.5f) * s - w * 0.5f, -th * 0.5f, 0), V(s - 0.012f, th, d), 0.028f, Rich ? Vary(col, seed, k, 0.13f) : col, 1);
            }
        }

        // ------------------------------------------------------------------ wood

        /// <summary>A log from a to c, its bark in ridges, its sawn ends with a ring or two.</summary>
        internal static void Log(MeshBuilder b, Vector3 a, Vector3 c, float r, Color bark, int seed, bool endA = true, bool endB = true)
        {
            int m = N(9, 6);
            var dir = (c - a).Normalized();
            var u = dir.Cross(Mathf.Abs(dir.Y) < 0.9f ? Y : X).Normalized(); var v = dir.Cross(u);
            var g = new Vector3[2, m];
            for (int j = 0; j < m; j++)
            {
                float t = Mathf.Tau * j / m, k = r * (0.92f + 0.16f * H(seed, j));
                var o = (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * k;
                g[0, j] = a + o; g[1, j] = c + o * (0.95f + 0.08f * H(seed + 1, 0));
            }
            using (b.Of(Finish.Wood)) b.Grid(g, bark, wrapU: true, inside: (i, _) => i == 0 ? a : c, colorAt: (_, j) => (j & 1) == 0 ? bark : bark.Darkened(0.14f));
            foreach (int e in Sides)
            {
                if (e < 0 ? !endA : !endB) continue;
                var p = e < 0 ? a : c; int row = e < 0 ? 0 : 1; var n = dir * e;
                Span<Vector3> f = stackalloc Vector3[m];
                for (int q = 0; q < N(3, 1); q++)
                {
                    float k = q == 0 ? 0.98f : q == 1 ? 0.66f : 0.3f;
                    for (int j = 0; j < m; j++) f[j] = p + (g[row, j] - p) * k + n * (0.0015f * q);
                    b.Fan(q == 0 ? Palette.WoodLight : q == 1 ? Palette.WoodLight.Darkened(0.12f) : Palette.WoodLight.Lightened(0.06f), n, f);
                }
            }
        }

        /// <summary>A stump to work on: spreading at the foot, its bark ridged, rings on top at y = h.</summary>
        internal static void Stump(MeshBuilder b, Vector3 p, float r, float h, int seed)
        {
            int m = N(16, 8);
            float K(int j) => 1f + (Rich ? 0.045f * ((j & 1) == 0 ? 1f : -1f) * (0.4f + H(seed, j)) : 0f);
            float[] rs = { 1.16f, 1.05f, 0.98f, 0.97f }, ys = { 0f, 0.2f, 0.6f, 1f };
            var bark = Palette.Hex("#6b4a34");
            var g = new Vector3[4, m];
            for (int i = 0; i < 4; i++) for (int j = 0; j < m; j++) g[i, j] = p + D(Mathf.Tau * j / m) * (r * rs[i] * (i == 0 && j % 5 == 1 ? 1.14f : 1f) * K(j)) + Y * (h * ys[i]);
            using (b.Of(Finish.Wood)) b.Grid(g, bark, wrapU: true, inside: (i, _) => p + Y * (h * ys[i]), colorAt: (_, j) => Vary((j & 1) == 0 ? bark : bark.Darkened(0.2f), seed + 5, j, 0.14f));
            Span<Vector3> f = stackalloc Vector3[m];
            for (int q = 0; q < N(4, 1); q++)
            {
                float k = 0.97f - q * 0.25f;
                for (int j = 0; j < m; j++) f[j] = p + (g[3, j] - p - Y * h) * k + Y * (h + 0.0015f * q);
                b.Fan((q & 1) == 0 ? Palette.WoodLight : Palette.WoodLight.Darkened(0.1f), Y, f);
            }
        }

        /// <summary>A book standing at p (the middle of its foot), its spine to -z: rounded, banded in gold, its pages inside.</summary>
        internal static void Book(MeshBuilder b, Vector3 p, float w, float h, float d, Color c, bool gold)
        {
            if (!Rich) { b.Bevel = 0f; b.Box(p + Y * (h * 0.5f), V(w, h, d), c, false); return; }
            float hw = w * 0.5f, z0 = p.Z - d * 0.5f, z1 = p.Z + d * 0.5f, r = Mathf.Min(0.022f, w * 0.3f);
            Span<Vector2> o = [new(-hw, z1), new(-hw, z0 + r), new(-hw * 0.5f, z0), new(hw * 0.5f, z0), new(hw, z0 + r), new(hw, z1)];
            Vector3 P(Vector2 q, float y) => V(p.X + q.X, p.Y + y, q.Y);
            using (b.Of(Finish.Leather))
            {
                for (int i = 0; i < 5; i++) b.Fan(Tone(c, i == 2 ? 0.05f : -0.04f), i == 0 ? -X : i == 4 ? X : V(i - 2, 0, -1), [P(o[i], 0), P(o[i + 1], 0), P(o[i + 1], h), P(o[i], h)]);
                b.Fan(c.Darkened(0.1f), Y, [P(o[0], h), P(o[1], h), P(o[2], h), P(o[3], h), P(o[4], h), P(o[5], h)]);
            }
            b.Fan(Cream, Y, [V(p.X - hw * 0.72f, p.Y + h + 0.001f, z0 + r * 1.4f), V(p.X + hw * 0.72f, p.Y + h + 0.001f, z0 + r * 1.4f), V(p.X + hw * 0.72f, p.Y + h + 0.001f, z1), V(p.X - hw * 0.72f, p.Y + h + 0.001f, z1)]);
            if (gold) foreach (float y in new[] { 0.2f, 0.76f }) b.Fan(Brass, Fwd, [P(o[2], h * y) + Fwd * 0.002f, P(o[3], h * y) + Fwd * 0.002f, P(o[3], h * y + 0.016f) + Fwd * 0.002f, P(o[2], h * y + 0.016f) + Fwd * 0.002f]);
        }

        // ------------------------------------------------------------------ sacks, baskets, crates

        internal static readonly Vector2[] SackLine = { new(0, 0), new(0.2f, 0.005f), new(0.275f, 0.07f), new(0.285f, 0.2f), new(0.245f, 0.36f), new(0.16f, 0.47f), new(0.075f, 0.535f), new(0.055f, 0.56f), new(0.085f, 0.6f), new(0.125f, 0.65f) };

        /// <summary>A stuffed sack sagging on p: creased up to the tie, its mouth a frill.</summary>
        internal static void Sack(MeshBuilder b, Vector3 p, float s, Color c)
        {
            int m = N(14, 7), seed = (int)(p.X * 31f + p.Z * 17f);
            var g = new Vector3[SackLine.Length, m];
            for (int i = 0; i < SackLine.Length; i++)
                for (int j = 0; j < m; j++)
                    g[i, j] = p + (D(Mathf.Tau * j / m) * (SackLine[i].X * (1f + (i > 4 ? 0.05f : 0.02f) * ((j & 1) == 1 ? 1f : -1f) + 0.05f * Mathf.Sin(j * 1.3f + i * 0.7f + seed))) + Y * SackLine[i].Y) * s;
            using var _ = b.Of(Finish.Cloth);
            b.Grid(g, c, wrapU: true, colorAt: (i, j) => Tone(c, ((j & 1) == 1 ? 0.05f : -0.05f) - (i == 0 ? 0.1f : 0f)), inside: (i, _) => p + Y * (SackLine[i].Y * s));
            b.Cylinder(p + Y * (0.6f * s), p + Y * (0.605f * s), 0.09f * s, 0.09f * s, c.Darkened(0.35f), N(8, 5), false, true);
            Ring(b, p + Y * (0.548f * s), 0.064f * s, 0.02f * s, Rope, N(10, 6), N(5, 3));
        }

        /// <summary>A slatted crate of produce on p, w by d and h high, tipped by `tilt` toward -z.</summary>
        internal static void OpenCrate(MeshBuilder b, float w, float d, float h, Color wood)
        {
            if (!Rich) { b.Box(V(0, h * 0.5f, 0), V(w, h, d), wood); return; }
            b.Box(V(0, 0.015f, 0), V(w - 0.02f, 0.03f, d - 0.02f), wood.Darkened(0.2f));
            float was = b.Bevel; b.Bevel = 0.008f;
            for (int k = 0; k < 2; k++)
            {
                float y = 0.065f + k * h * 0.5f;
                foreach (int s in Sides) { b.Box(V(0, y, s * (d * 0.5f - 0.012f)), V(w, h * 0.42f, 0.022f), Tone(wood, 0.06f * k)); b.Box(V(s * (w * 0.5f - 0.012f), y, 0), V(0.022f, h * 0.42f, d - 0.05f), Tone(wood, 0.05f * k - 0.05f)); }
            }
            foreach (int sx in Sides) foreach (int sz in Sides) b.Box(V(sx * (w * 0.5f - 0.035f), h * 0.52f, sz * (d * 0.5f - 0.035f)), V(0.045f, h * 1.02f, 0.045f), wood.Darkened(0.15f));
            b.Bevel = was;
        }

        internal static void ProduceCrate(MeshBuilder b, Vector3 p, float w, float d, Color fruit, float fr, Random rnd, float tilt = 0f)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(X, -tilt), p));
            const float h = 0.16f;
            OpenCrate(b, w, d, h, Palette.WoodLight);
            bool cabbages = fruit == Cabbage; if (cabbages) fr = 0.115f;
            int nx = Mathf.Max(1, (int)((w - 0.06f) / (fr * 1.95f))), nz = Mathf.Max(1, (int)((d - 0.06f) / (fr * 1.95f)));
            for (int l = 0; l < (cabbages ? 1 : 2); l++)
                for (int i = 0; i < nx - l; i++)
                    for (int k = 0; k < nz - l; k++)
                    {
                        var q = V((i - (nx - 1 - l) * 0.5f) * (w - 0.08f) / nx, h * 0.72f + fr * (0.5f + 1.35f * l) + Rf(rnd, 0f, 0.012f), (k - (nz - 1 - l) * 0.5f) * (d - 0.08f) / nz);
                        if (cabbages) CabbageHead(b, q, fr, i * 3 + k); else Fruit(b, q, fr, Vary(fruit, 7, i * 7 + k + l * 31, 0.16f), i * 5 + k * 3 + l);
                    }
        }

        /// <summary>A woven basket on p: r0 below, r1 above, h high; its rim corded.</summary>
        internal static void Woven(MeshBuilder b, Vector3 p, float r0, float r1, float h, Color c, float sz = 1f)
        {
            int rows = N(7, 2), m = N(20, 9);
            using var _ = b.Of(Finish.Straw);
            var g = new Vector3[rows * 2, m];
            // (each course bulges over the one below; the withies go over and under by turns)
            for (int i = 0; i < rows * 2; i++)
                for (int j = 0; j < m; j++)
                {
                    int row = i / 2; float y = (row + (i & 1)) / (float)rows, r = Mathf.Lerp(r0, r1, Mathf.Pow(y, 0.7f));
                    float bulge = Rich ? 0.02f * ((j + row) % 2 == 0 ? 1f : -0.35f) : 0f;
                    g[i, j] = p + (D(Mathf.Tau * j / m) * new Vector3(1, 1, sz)) * (r + bulge * (r1 / 0.27f)) + Y * (h * y);
                }
            b.Grid(g, c, wrapU: true, colorAt: (i, j) => (j + i / 2) % 2 == 0 ? c : c.Darkened(0.22f), inside: (i, _) => p + Y * (h * 0.5f));
            b.Cylinder(p + Y * (h * 0.8f), p + Y * (h * 0.805f), r1 * 0.95f, r1 * 0.95f, c.Darkened(0.4f), N(12, 7), false, true);
            using (b.PushXf(new Transform3D(Basis.FromScale(V(1, 1, sz)), p + Y * h))) Ring(b, Vector3.Zero, r1 + 0.005f, 0.018f + 0.02f * r1, c.Darkened(0.1f), N(16, 8), N(5, 3));
        }

        // ------------------------------------------------------------------ things to eat

        internal static void Fruit(MeshBuilder b, Vector3 p, float r, Color c, int seed)
        {
            if (!Rich) { b.Sphere(p, r, c, 3, 5); return; }
            const int m = 8;
            Span<Vector2> prof = [new(0.5f, -0.88f), new(0.93f, -0.3f), new(1f, 0.2f), new(0.68f, 0.8f), new(0.2f, 0.72f)];
            var g = new Vector3[5, m];
            for (int i = 0; i < 5; i++) for (int j = 0; j < m; j++) g[i, j] = p + (D(Mathf.Tau * j / m + seed) * prof[i].X + Y * prof[i].Y) * r;
            var blush = Palette.Hex("#f2c14e");
            using (b.Of(Finish.Gloss)) b.Grid(g, c, wrapU: true, colorAt: (i, j) => i > 2 ? c.Lerp(blush, 0.35f * H(seed, j)) : c, inside: (_, _) => p);
            b.Cylinder(p + Y * (r * 0.6f), p + V(r * 0.22f, r * 1.25f, r * 0.1f), r * 0.09f, r * 0.06f, Palette.WoodDark, 3, false, false);
        }

        internal static void CabbageHead(MeshBuilder b, Vector3 p, float r, int seed)
        {
            b.Lump(p, V(r * 0.72f, r * 0.68f, r * 0.72f), Cabbage.Lightened(0.25f), seed, N(1, 0), 0.06f);
            int n = N(8, 0);
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.4f + seed, up = 0.35f + 0.5f * k / n, w = r * 0.62f; Vector3 o = D(a), s = o.Cross(Y);
                Vector3 q = p + o * (r * 0.5f) - Y * (r * 0.3f), m = q + o * (r * 0.42f) + Y * (r * up * 0.8f), t = q + o * (r * (0.5f - 0.3f * k / n)) + Y * (r * up * 1.55f);
                var g = new[,] { { q - s * (w * 0.3f), q, q + s * (w * 0.3f) }, { m - s * (w * 0.9f), m + o * (r * 0.1f), m + s * (w * 0.9f) }, { t - s * (w * 0.55f) + Y * 0.02f, t, t + s * (w * 0.55f) - Y * 0.01f } };
                var c = Cabbage.Darkened(0.1f + 0.04f * (k % 3));
                b.Grid(g, c, inside: (_, _) => p, doubleSided: true, colorAt: (i, j) => j == 1 ? c.Lightened(0.22f) : Tone(c, 0.08f * (i - 1)), backColorAt: (_, _) => c.Lightened(0.12f));
            }
        }

        internal static void Carrot(MeshBuilder b, Vector3 tip, Vector3 dir, float len, int seed, bool leaves = true)
        {
            var c = Vary(Pumpkin, seed, 1, 0.12f); var e = tip + dir * len; var s = dir.Cross(Y).Normalized();
            b.Sweep(new[] { tip, tip + dir * (len * 0.45f), e }, new[] { len * 0.03f, len * 0.1f, len * 0.13f }, new[] { len * 0.03f, len * 0.1f, len * 0.13f }, c, N(7, 4));
            if (leaves && Rich) for (int q = -1; q <= 1; q++) b.Blade(e, e + dir * (len * 0.5f) + s * (q * len * 0.22f) + Y * (len * 0.2f), len * 0.09f, Tone(Palette.Leaf, 0.05f * q), 0.2f, 2);
        }

        /// <summary>A ribbed pumpkin on p.</summary>
        internal static void Pumpkin1(MeshBuilder b, Vector3 p, float s, Color c)
        {
            int m = N(20, 8);
            Span<Vector2> prof = [new(0f, 0.03f), new(0.12f, 0f), new(0.22f, 0.05f), new(0.255f, 0.15f), new(0.22f, 0.25f), new(0.12f, 0.3f), new(0.03f, 0.27f)];
            var g = new Vector3[7, m];
            for (int i = 0; i < 7; i++) for (int j = 0; j < m; j++) g[i, j] = p + (D(Mathf.Tau * j / m) * (prof[i].X * (Rich && (j & 1) == 1 ? 0.88f : 1.03f)) + Y * (prof[i].Y + ((j & 1) == 0 ? 0.012f : 0f))) * s;
            b.Grid(g, c, wrapU: true, colorAt: (i, j) => Tone(c, ((j & 1) == 1 ? -0.1f : 0.03f) + (i > 3 ? 0.05f : 0f)), inside: (_, _) => p + Y * (0.15f * s));
            var st = Palette.Hex("#6b8a3a");
            Loft(b, st, 6, new[] { p + Y * (0.26f * s), p + V(0.01f, 0.34f, 0) * s, p + V(0.06f, 0.4f, 0.02f) * s }, new[] { 0.045f * s, 0.026f * s, 0.032f * s });
        }

        internal static void Loaf(MeshBuilder b, Vector3 p, float yaw = 0f, float s = 1f)
        {
            if (!Rich) { using (b.PushXf(p, yaw)) b.Ellipsoid(V(0, 0.036f * s, 0), V(0.16f, 0.09f, 0.1f) * s, Bread, 6, 8, -0.4f); return; }
            using var _ = b.PushXf(p, yaw);
            const int n = 9, m = 8;
            var g = new Vector3[n, m]; var crust = Palette.Hex("#d08a3e"); var cut = Palette.Hex("#f0cf8e");
            for (int i = 0; i < n; i++)
            {
                float t = 2f * i / (n - 1f) - 1f, at = Mathf.Abs(t), r = Mathf.Sqrt(Mathf.Max(0f, 1f - at * at * at));
                for (int j = 0; j < m; j++)
                {
                    float a = Mathf.Pi * j / (m - 1f), k = (i & 1) == 1 && j is > 1 and < 6 ? 0.88f : 1f;
                    g[i, j] = V(t * 0.17f, Mathf.Sin(a) * 0.105f * r * k, Mathf.Cos(a) * 0.09f * r) * s;
                }
            }
            b.Grid(g, crust, inside: (i, _) => V((2f * i / (n - 1f) - 1f) * 0.12f, 0.02f, 0) * s, colorAt: (i, j) => (i & 1) == 1 && j is 3 or 4 ? cut : j is 0 or 7 ? BreadDark : crust);
        }

        internal static void Cheese(MeshBuilder b, Vector3 p, float r = 0.12f)
        {
            var c = Palette.Hex("#f6cf5a");
            Turn(b, p, c, 14, 0, 0, r * 0.9f, 0, r, 0.018f, r, 0.072f, r * 0.9f, 0.09f, 0, 0.09f);
            Turn(b, p, Palette.Hex("#e8a33a"), 14, r + 0.001f, 0.03f, r + 0.006f, 0.035f, r + 0.006f, 0.055f, r + 0.001f, 0.06f);
            if (!Rich) return;
            // a wedge cut out of it, lying beside its gap
            b.Fan(c.Lightened(0.35f), Y, [p + Y * 0.0915f, p + D(-1.9f) * (r * 0.92f) + Y * 0.0915f, p + D(-1.55f) * (r * 0.97f) + Y * 0.0915f, p + D(-1.2f) * (r * 0.92f) + Y * 0.0915f]);
            foreach (var (a, q) in new[] { (-1.7f, 0.5f), (-1.45f, 0.75f), (-1.4f, 0.35f) }) b.Fan(Palette.Hex("#e0ad3e"), Y, [p + D(a) * (r * q) + V(-0.007f, 0.093f, 0), p + D(a) * (r * q) + V(0, 0.093f, 0.007f), p + D(a) * (r * q) + V(0.007f, 0.093f, 0), p + D(a) * (r * q) + V(0, 0.093f, -0.007f)]);
        }

        /// <summary>A pile of round fruit in a disc of radius r on p.</summary>
        internal static void FruitPile(MeshBuilder b, Vector3 p, float r, float fr, Color c, Random rnd, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + Rf(rnd, -0.3f, 0.3f), d = i == 0 ? 0f : Mathf.Sqrt(i / (float)n) * r * 0.95f;
                var q = p + D(a) * d + Y * (fr * (1.75f - 0.95f * d / Mathf.Max(r, 0.01f)));
                if (c == Cabbage) CabbageHead(b, q, fr, i); else Fruit(b, q, fr, Vary(c, 9, i, 0.18f), i * 7);
            }
        }

        // ------------------------------------------------------------------ crockery

        internal static void Plate(MeshBuilder b, Vector3 p, float r = 0.13f, Color? rim = null)
        {
            if (!Rich) { b.Cylinder(p, p + Y * 0.02f, r * 0.75f, r, Palette.White, 9); return; }
            using var _ = b.Of(Finish.Gloss);
            Turn(b, p, Palette.White, 16, r * 0.55f, 0, r * 0.62f, 0.004f, r * 0.98f, 0.02f, r, 0.024f, r * 0.94f, 0.024f);
            Dish(b, p, rim ?? Dusk, 16, r * 0.94f, 0.024f, r * 0.8f, 0.0175f);
            Dish(b, p, Palette.White, 16, r * 0.8f, 0.0175f, r * 0.62f, 0.012f, 0, 0.01f);
        }

        internal static void Mug(MeshBuilder b, Vector3 p, Color c)
        {
            bool wood = c == Palette.WoodLight || c == Palette.Wood;
            using (b.Of(wood ? Finish.Wood : Finish.Gloss)) Turn(b, p, c, 12, 0, 0, 0.05f, 0, 0.056f, 0.012f, 0.05f, 0.03f, 0.052f, 0.1f, 0.057f, 0.12f, 0.048f, 0.122f, 0.045f, 0.105f);
            b.Cylinder(p + Y * 0.105f, p + Y * 0.108f, 0.046f, 0.046f, Palette.Hex("#f6e7c1"), N(10, 6), false, true);
            if (wood && Rich) foreach (float y in new[] { 0.03f, 0.09f }) Turn(b, p, Iron, 12, 0.051f, y - 0.008f, 0.056f, y - 0.006f, 0.056f, y + 0.006f, 0.051f, y + 0.008f);
            Rod(b, 0.011f, c, p + V(0.05f, 0.1f, 0), p + V(0.088f, 0.092f, 0), p + V(0.092f, 0.05f, 0), p + V(0.05f, 0.028f, 0));
        }

        /// <summary>A jar with a cloth tied over its lid and a label.</summary>
        internal static void Jar(MeshBuilder b, Vector3 p, Color fill, float h = 0.18f, float r = 0.065f)
        {
            using (b.Of(Finish.Glass)) Turn(b, p, fill, 11, 0, 0, r * 0.9f, 0, r, h * 0.08f, r, h * 0.72f, r * 0.78f, h * 0.9f, r * 0.78f, h);
            if (!Rich) { b.Cylinder(p + Y * h, p + Y * (h + 0.03f), r * 0.85f, r * 0.85f, Cream, 6); return; }
            var cloth = fill.Lerp(Cream, 0.6f);
            using (b.Of(Finish.Cloth)) b.Lathe(p + Y * h, new Vector2[] { new(0, 0.022f), new(r * 0.7f, 0.02f), new(r * 0.86f, 0.008f), new(r * 0.86f, -0.012f), new(r * 1.12f, -0.034f) }, cloth, 12, ripple: (a, t) => t > 0.9f ? 1f + 0.08f * Mathf.Cos(a * 6f) : 1f);
            Turn(b, p + Y * (h - 0.012f), Rope, 9, r * 0.86f, -0.006f, r * 0.94f, 0, r * 0.86f, 0.006f);
            var g = new Vector3[2, 4];
            for (int j = 0; j < 4; j++) { var d = D(-Mathf.Pi * 0.5f + (j / 3f - 0.5f) * 1.3f) * (r + 0.002f); g[0, j] = p + d + Y * (h * 0.26f); g[1, j] = p + d + Y * (h * 0.6f); }
            b.Grid(g, Cream, inside: (_, _) => p + Y * (h * 0.4f));
        }

        internal static void Bottle(MeshBuilder b, Vector3 p, Color c)
        {
            using (b.Of(Finish.Glass)) Turn(b, p, c, 11, 0, 0, 0.05f, 0, 0.056f, 0.012f, 0.056f, 0.14f, 0.046f, 0.175f, 0.022f, 0.205f, 0.02f, 0.25f, 0.027f, 0.254f, 0.027f, 0.268f, 0, 0.268f);
            b.Cylinder(p + Y * 0.265f, p + Y * 0.292f, 0.018f, 0.021f, Palette.WoodLight, N(7, 4));
            if (!Rich) return;
            var g = new Vector3[2, 4];
            for (int j = 0; j < 4; j++) { var d = D(-Mathf.Pi * 0.5f + (j / 3f - 0.5f) * 1.5f) * 0.058f; g[0, j] = p + d + Y * 0.05f; g[1, j] = p + d + Y * 0.115f; }
            b.Grid(g, Cream, inside: (_, _) => p + Y * 0.08f);
        }

        /// <summary>A bowl standing on p.</summary>
        internal static void Bowl(MeshBuilder b, Vector3 p, float r, Color c)
            => Turn(b, p, c, 14, 0, 0, r * 0.45f, 0, r * 0.5f, r * 0.06f, r * 0.82f, r * 0.26f, r, r * 0.56f, r * 0.94f, r * 0.58f, r * 0.7f, r * 0.3f, 0, r * 0.22f);

        internal static void Candle(MeshBuilder b, Vector3 p, float h = 0.14f)
        {
            Turn(b, p, Brass, 10, 0.055f, 0, 0.066f, 0.012f, 0.06f, 0.018f, 0.022f, 0.02f, 0.02f, 0.034f, 0.034f, 0.042f, 0.03f, 0.05f);
            var wax = Palette.Hex("#fbf3dc");
            Turn(b, p, wax, 8, 0.026f, 0.044f, 0.024f, 0.044f + h * 0.8f, 0.021f, 0.044f + h, 0, 0.044f + h - 0.006f);
            if (Rich) { b.Ellipsoid(p + V(0.022f, 0.044f + h * 0.7f, -0.008f), V(0.007f, 0.03f, 0.007f), wax, 4, 5); Rod(b, 0.008f, Brass, p + V(0.055f, 0.012f, 0), p + V(0.088f, 0.03f, 0), p + V(0.082f, 0.002f, 0), p + V(0.055f, 0.004f, 0)); }
            var foot = p + Y * (0.04f + h);
            b.Flames(foot, 0.078f, H((int)(p.X * 97f), (int)(p.Z * 131f + p.Y * 17f)), () => Turn(b, foot, FlameY, 6, 0, 0, 0.016f, 0.024f, 0.011f, 0.045f, 0, 0.078f));
        }

        /// <summary>A flowerpot on p: a foot, a swag round its belly, a rolled rim, soil (its top at 0.92 h).</summary>
        internal static void Pot(MeshBuilder b, Vector3 p, float r, float h, Color c)
        {
            using (b.Of(Finish.Clay))
            {
                Turn(b, p, c.Darkened(0.06f), 16, 0, 0, r * 0.98f, 0, r * 1.02f, h * 0.03f, r * 0.96f, h * 0.07f, r * 0.76f, h * 0.075f);
                Turn(b, p, c, 16, r * 0.72f, h * 0.06f, r * 0.78f, h * 0.1f, r * 0.94f, h * 0.45f, r * 1.0f, h * 0.76f);
                Turn(b, p, c.Lightened(0.1f), 16, r * 0.98f, h * 0.74f, r * 1.13f, h * 0.77f, r * 1.18f, h * 0.84f, r * 1.16f, h * 0.94f, r * 1.1f, h, r * 0.98f, h, r * 0.94f, h * 0.9f);
                if (Rich) for (int k = 0; k < 9; k++) { var d = D(Mathf.Tau * k / 9f); Rosette(b, p + d * (r * 0.965f) + Y * (h * 0.52f), d.Cross(Y), d, r * 0.17f, c.Lightened(0.16f), c.Lightened(0.05f), 5); }
            }
            b.Cylinder(p + Y * (h * 0.9f), p + Y * (h * 0.92f), r * 0.98f, r * 0.98f, Soil, N(14, 8), false, true);
        }

        // ------------------------------------------------------------------ fire and light

        /// <summary>A fire's flame on p, s big: a few tongues leaning into each other round a bright heart (always glowing).</summary>
        internal static void Flame(MeshBuilder b, Vector3 p, float s)
        {
            int n = N(5, 2), seed = (int)(p.X * 57f + p.Z * 91f);
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.4f + seed, h = s * (0.26f + 0.2f * H(seed, k)) * (k == 0 ? 1.15f : 1f), o = k == 0 ? 0f : 0.085f * s, w = s * (0.058f + 0.02f * H(seed + 1, k));
                var q = p + D(a) * o; var lean = D(a + 1.9f) * (0.05f * s);
                b.Flames(q, h, H(seed + 3, k), () =>
                    Loft(b, k % 3 == 2 ? FlameInner : FlameOuter, 7, new[] { q, q + Y * (h * 0.25f) + lean * 0.3f, q + Y * (h * 0.6f) - lean * 0.2f, q + Y * h + lean * 0.8f - D(a) * (o * 0.7f) }, new[] { w * 0.75f, w, w * 0.55f, 0.002f }));
            }
            b.Flames(p, 0.25f * s, H(seed + 4, 1), () =>
                Loft(b, FlameInner, 6, new[] { p + Fwd * (0.05f * s), p + V(0, 0.09f * s, -0.075f * s), p + V(0.01f * s, 0.25f * s, -0.06f * s) }, new[] { 0.045f * s, 0.05f * s, 0.002f }));
        }

        /// <summary>Coals and embers heaped on p within rx by rz.</summary>
        internal static void Embers(MeshBuilder b, Vector3 p, float rx, float rz, int n, int seed, float r = 0.045f)
        {
            for (int i = 0; i < N(n, n / 2); i++)
            {
                float a = i * 2.4f, d = Mathf.Sqrt((i + 0.5f) / n);
                bool hot = H(seed, i) < 0.62f && !b.Dark;
                void Coal() => b.Lump(p + V(Mathf.Cos(a) * d * rx, r * 0.4f * (1.4f - d), Mathf.Sin(a) * d * rz), r * (0.7f + 0.6f * H(seed + 1, i)), hot ? (H(seed + 2, i) < 0.4f ? FlameOuter : UnderSea ? FlameOuter : Ember) : Soot.Lightened(0.08f), seed + i, 0, 0.2f);
                if (hot) b.Flames(p, 0f, H(seed + 5, i), Coal); else Coal();
            }
        }

        /// <summary>The glowing floor of a fire: a flat round of coals from y to y + th on p, soot once it is out.</summary>
        internal static void EmberBed(MeshBuilder b, Vector3 p, float th, float r0, float r1)
        {
            void Bed(Color c) => b.Cylinder(p, p + Y * th, r0, r1, c, N(12, 7), false, true);
            if (b.Dark) Bed(Soot.Lightened(0.05f)); else b.Flames(p, 0f, 0.3f, () => Bed(UnderSea ? SeaFlameO : Ember));
        }

        /// <summary>A street lantern standing on p: six panes that widen upward under a crown (0.86 s high).</summary>
        internal static void Lantern(MeshBuilder b, Vector3 p, float s, Color? frame = null)
        {
            var iron = frame ?? DarkIron;
            s *= 0.72f;
            Vector3 P(float a, float r, float y) => p + (D(a) * r + Y * y) * s;
            float A(int k) => Mathf.Tau * k / 6f;
            Vector2[] L(params float[] v) { var q = new Vector2[v.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new Vector2(v[i * 2], v[i * 2 + 1]) * s; return q; }
            b.Lathe(p, L(0, 0, 0.05f, 0, 0.13f, 0.02f, 0.14f, 0.05f, 0.11f, 0.062f, 0, 0.062f), iron, 6);
            b.Use(Mat.NightGlow);
            for (int k = 0; k < 6; k++) b.Fan(Palette.Glass, D(A(k) + 0.52f), [P(A(k), 0.105f, 0.06f), P(A(k + 1), 0.105f, 0.06f), P(A(k + 1), 0.17f, 0.4f), P(A(k), 0.17f, 0.4f)]);
            Plain(b);
            if (Rich) for (int k = 0; k < 6; k++) b.Cylinder(P(A(k), 0.108f, 0.05f), P(A(k), 0.176f, 0.41f), 0.011f * s, 0.011f * s, iron, 4, false, false);
            b.Lathe(p, L(0.12f, 0.4f, 0.23f, 0.4f, 0.235f, 0.43f, 0.16f, 0.5f, 0.1f, 0.6f, 0.075f, 0.62f, 0.08f, 0.66f, 0.03f, 0.7f, 0.045f, 0.75f, 0, 0.86f), iron.Lightened(0.05f), 6);
            if (Rich) for (int k = 0; k < 6; k++) Loft(b, Brass, 5, new[] { P(A(k), 0.215f, 0.42f), P(A(k), 0.262f, 0.45f), P(A(k), 0.25f, 0.505f) }, new[] { 0.014f * s, 0.012f * s, 0.004f * s });
        }

        // ------------------------------------------------------------------ flowers and leaves

        /// <summary>A flower of the kind k on p: 0 a daisy, 1 a tulip, 2 a spike of bells, 3 a rose, h high, its head `big` times as large.</summary>
        internal static void Bloom(MeshBuilder b, Vector3 p, float h, Color c, int k, int seed, float big = 1f)
        {
            if (InSnow) return;
            var t = p + V(0.05f * Mathf.Sin(seed * 1.7f), h, 0.05f * Mathf.Cos(seed * 2.3f));
            b.Limb(p, t, 0.012f, 0.009f, LeafDk, 3);
            if (Rich) foreach (int s in Sides) { var o = D(seed * 1.3f + s * 1.4f); b.Blade(p + Y * (h * 0.08f), p + Y * (h * (k == 1 ? 0.8f : 0.45f)) + o * (k == 1 ? 0.06f : 0.1f), 0.022f, Tone(Palette.Leaf, 0.05f * s), 0.25f, 2); }
            var up = V(0.25f * Mathf.Sin(seed * 3f), 1f, -0.45f).Normalized();
            if (!Rich) { b.Lump(t, 0.05f * big, c, seed, -1, 0f); return; }
            switch (k)
            {
                case 1:
                    b.Lathe(t - Y * 0.02f, new Vector2[] { new(0, 0), new(0.032f * big, 0.008f * big), new(0.043f * big, 0.035f * big), new(0.036f * big, 0.07f * big), new(0.042f * big, 0.088f * big), new(0.012f * big, 0.05f * big) }, c, 9, ripple: (a, r) => r > 0.75f ? 1f + 0.12f * Mathf.Cos(a * 3f) : 1f, colorAt: (i, _) => i == 5 ? c.Darkened(0.4f) : Tone(c, 0.05f * (i - 2)));
                    break;
                case 2:
                    for (int i = 0; i < 9; i++) { var q = p.Lerp(t, 0.5f + 0.06f * i) + D(i * 2.4f) * (0.028f * big * (1f - i * 0.08f)); b.Lump(q, V(0.02f, 0.024f, 0.02f) * (big * (1.15f - i * 0.07f)), Vary(c, seed, i, 0.2f), i, -1, 0f); }
                    b.Lump(t + Y * 0.02f, 0.012f, c.Lightened(0.2f), 3, -1, 0f);
                    break;
                case 3:
                    BuildingMesher.Blossom(b, t, up, 0.055f * big, c.Darkened(0.08f), seed); BuildingMesher.Blossom(b, t + up * (0.014f * big), up, 0.036f * big, c, seed + 1); BuildingMesher.Blossom(b, t + up * (0.026f * big), up, 0.02f * big, c.Lightened(0.15f), seed + 2);
                    break;
                default:
                    Rosette(b, t, X, up, 0.062f * big, c, Palette.Hex("#f2c14e"), 7);
                    b.Fan(Palette.Leaf, -up, [t + X * 0.02f, t + Vector3.Back * 0.02f, t - X * 0.02f, t + Fwd * 0.02f]);
                    break;
            }
        }

        /// <summary>A tuft of grass or low leaves on p.</summary>
        internal static void Tuft(MeshBuilder b, Vector3 p, float h, int seed, Color? col = null, int n = 6)
        {
            var c = col ?? (InSnow ? Palette.Hex("#c9b98a") : Grassy);
            for (int i = 0; i < N(n, 3); i++) { float a = i * 2.4f + seed; b.Blade(p + D(a) * 0.015f, p + D(a) * (h * (0.35f + 0.35f * H(seed, i))) + Y * (h * (0.7f + 0.4f * H(seed + 1, i))), h * 0.09f, Tone(c, (H(seed + 2, i) - 0.5f) * 0.22f), 0.3f, 2); }
        }

        /// <summary>A mound of leaves about p.</summary>
        internal static void Leaves(MeshBuilder b, Vector3 p, float r, float h, int seed, int n = 14, float size = 0.1f)
        {
            b.Lump(p, V(r * 0.8f, h * 0.75f, r * 0.8f), InSnow ? SnowC : LeafDk.Darkened(0.12f), seed, 0, 0.2f);
            if (!Rich) return;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, el = 0.15f + 1.3f * (1f - i / (float)n); var d = (D(a) * Mathf.Cos(el) + Y * Mathf.Sin(el)).Normalized();
                BuildingMesher.LeafOn(b, p + d * V(r * 0.85f, h * 0.85f, r * 0.85f), (D(a) - Y * 0.5f * Mathf.Cos(el)).Normalized(), d, size * (0.8f + 0.5f * H(seed, i)), InSnow && (i & 1) == 0 ? SnowC : BuildingMesher.Pick(BuildingMesher.LeafC, H(seed + 1, i)));
            }
        }
    }
}
