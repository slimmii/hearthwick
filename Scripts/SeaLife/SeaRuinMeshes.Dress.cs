// What the sunken places are dressed with, sketched in tools/blender_sketch/ruinlook.py: the fountain with the mermaid
// queen, columns with coral for a capital, a figurehead, an anchor on its chain, rigging and rags of sail, amphorae; the
// carved work of the chapel and the lighthouse; and the corals, weed and sponges that have grown on all of it. One bumps
// into what SeaRuinMeshes.cs builds, not into this.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;
using static Hearthwick.SeaLife.Stonework;

namespace Hearthwick.SeaLife
{
    public static partial class SeaRuinMeshes
    {
        static readonly bool Rich = !GraphicsFeature.Started.PlainShapes;
        static int N(int rich, int plain) => Rich ? rich : plain;
        static readonly Color Marble = C("#dbe2d8"), Iron = C("#5b5750"), Rust = C("#8a5a3c"), Clay = C("#c07a52"), Pearl = C("#fffaf0");
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

        static void Tube(MeshBuilder b, Color c, int seg, Vector3[] p, float[] w, float[] d = null) => b.Sweep(p, w, d ?? w, c, N(seg, Math.Max(4, seg / 2)));

        /// <summary>A shape turned round the vertical, col(row, column) at each point.</summary>
        static void Lathe(MeshBuilder b, Vector3 c, Vector2[] prof, int seg, Func<int, int, Color> col, Func<float, int, float> ripple = null)
        {
            int m = N(seg, Math.Max(6, seg / 2)), R = prof.Length;
            var g = new Vector3[R, m];
            for (int i = 0; i < R; i++) for (int j = 0; j < m; j++) { float a = Mathf.Tau * j / m; g[i, j] = c + D(a) * prof[i].X * (ripple?.Invoke(a, i) ?? 1f) + Up * prof[i].Y; }
            b.Grid(g, Colors.White, wrapU: true, colorAt: col, inside: (i, _) => { int o = Math.Clamp(i, 1, R - 2); var t = prof[o + 1] - prof[o - 1]; return c + Up * (prof[i].Y - (Mathf.Abs(t.Y) < 0.3f * Mathf.Abs(t.X) ? Mathf.Sign(t.X) * -0.4f : 0f)); });
        }

        /// <summary>A scallop's shell standing on its hinge, its hollow to -Z.</summary>
        static void Scallop(MeshBuilder b, Vector3 at, float r, Color col, float yaw = 0f, float tilt = 0f)
        {
            int m = N(14, 7), n = N(5, 3);
            var g = new Vector3[n + 1, m + 1];
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= m; j++)
                {
                    float t = i / (float)n, a = (j / (float)m - 0.5f) * 2.7f, rib = 0.035f * (j % 2) * t, rr = r * t * (1f + rib * 1.5f);
                    g[i, j] = new(Mathf.Sin(a) * rr, Mathf.Cos(a) * rr * 0.95f, (0.34f * Mathf.Sin(t * 2f) + rib) * r - 0.18f * r * t * t);
                }
            using var _ = b.PushXf(new Transform3D(new Basis(Up, yaw) * new Basis(Vector3.Right, tilt), at));
            b.Grid(g, col, colorAt: (i, j) => Shade(col, j % 2 == 0 ? 0.04f : -0.12f), inside: (i, j) => g[i, j] + Vector3.Back, doubleSided: true, backColorAt: (_, j) => Shade(col, j % 2 == 0 ? -0.06f : -0.16f));
        }

        // ---------------------------------------------------------------- the mermaid queen

        /// <summary>The mermaid queen, sitting on her rock with her tail round it, a light held up (its foot at (0.5, 3.12, -0.25)).</summary>
        static void Queen(MeshBuilder b, Color m, Color gold, bool light = true)
        {
            // the tail: scales in rows, over her hip and round the rock
            var T = new Vector3[] { new(0, 2.12f, 0.12f), new(0.04f, 2.14f, -0.1f), new(0.14f, 2.1f, -0.36f), new(0.3f, 1.96f, -0.58f), new(0.48f, 1.74f, -0.66f), new(0.64f, 1.52f, -0.56f), new(0.74f, 1.36f, -0.34f), new(0.8f, 1.28f, -0.08f), new(0.84f, 1.28f, 0.14f) };
            var R = new[] { 0.235f, 0.245f, 0.24f, 0.215f, 0.18f, 0.145f, 0.11f, 0.08f, 0.05f };
            int n = N(30, 10), k = N(14, 7);
            var g = new Vector3[n + 1, k]; var mid = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n * 8f; int s = Math.Min((int)f, 7); float u = f - s, r = Mathf.Lerp(R[s], R[s + 1], u);
                mid[i] = T[s].CubicInterpolate(T[s + 1], T[Math.Max(0, s - 1)], T[Math.Min(8, s + 2)], u);
                var tg = (T[s + 1] - T[s]).Normalized(); var side = tg.Cross(Up).Normalized(); var w = side.Cross(tg);
                for (int j = 0; j < k; j++) g[i, j] = mid[i] + (side * Mathf.Cos(Mathf.Tau * j / k) + w * Mathf.Sin(Mathf.Tau * j / k)) * r * ((i + j) % 2 == 1 ? 1.05f : 0.965f);
            }
            b.Grid(g, m, wrapU: true, inside: (i, _) => mid[i], colorAt: (i, j) => (i + j) % 2 == 1 ? m.Lightened(0.04f) : m.Darkened(0.2f));
            foreach (int s in new[] { -1, 1 })
            {
                var p = new Vector3[] { new(0.85f, 1.28f, 0.14f), new(0.85f + s * 0.1f, 1.44f, 0.24f), new(0.85f + s * 0.24f, 1.58f, 0.28f), new(0.85f + s * 0.42f, 1.68f, 0.22f) };
                Leaf(b, p, new Vector3(s * 0.5f, -0.6f, 0.1f).Normalized(), 0.14f, m.Darkened(0.05f), m);
            }
            // her body
            var bp = new Vector3[] { new(0, 2.06f, 0.12f), new(0, 2.26f, 0.12f), new(0, 2.4f, 0.1f), new(0, 2.55f, 0.08f), new(0, 2.67f, 0.07f), new(0, 2.735f, 0.06f), new(0, 2.8f, 0.05f), new(0, 2.9f, 0.04f) };
            Tube(b, m, 14, bp, new[] { 0.235f, 0.185f, 0.165f, 0.195f, 0.215f, 0.13f, 0.066f, 0.064f }, new[] { 0.21f, 0.148f, 0.128f, 0.152f, 0.134f, 0.09f, 0.066f, 0.064f });
            Tube(b, m.Lightened(0.05f), 6, new Vector3[] { new(-0.24f, 2.2f, -0.02f), new(0, 2.1f, -0.16f), new(0.24f, 2.2f, -0.02f) }, new[] { 0.03f, 0.03f, 0.03f }, new[] { 0.05f, 0.05f, 0.05f });
            foreach (int s in new[] { -1, 1 }) Scallop(b, new(s * 0.085f, 2.5f, -0.125f), 0.105f, m.Lightened(0.04f), -0.15f * s, -0.15f);
            // the head: a soft oval with a chin, closed eyes, a nose and a smile
            b.Blob(new Vector3(0, 3.02f, 0.03f), d =>
            {
                float jaw = 1f - 0.24f * Smooth(0f, 0.9f, -d.Y);
                return 1f / new Vector3(d.X / (0.155f * jaw), d.Y / 0.195f, d.Z / (0.17f * (jaw * 0.6f + 0.4f))).Length();
            }, m, N(14, 8), N(18, 10));
            Tube(b, m.Lightened(0.05f), 6, new Vector3[] { new(0, 3.05f, -0.135f), new(0, 3f, -0.165f), new(0, 2.985f, -0.14f) }, new[] { 0.012f, 0.022f, 0.012f }, new[] { 0.012f, 0.02f, 0.01f });
            Tube(b, m.Darkened(0.18f), 5, new Vector3[] { new(-0.04f, 2.945f, -0.128f), new(0, 2.935f, -0.142f), new(0.04f, 2.945f, -0.128f) }, new[] { 0.007f, 0.012f, 0.007f }, new[] { 0.007f, 0.01f, 0.007f });
            foreach (int s in new[] { -1, 1 })
            {
                Tube(b, m.Darkened(0.32f), 5, new Vector3[] { new(s * 0.03f, 3.035f, -0.138f), new(s * 0.062f, 3.025f, -0.132f), new(s * 0.095f, 3.04f, -0.112f) }, new[] { 0.006f, 0.011f, 0.005f });
                Tube(b, m.Darkened(0.12f), 5, new Vector3[] { new(s * 0.025f, 3.08f, -0.135f), new(s * 0.065f, 3.09f, -0.13f), new(s * 0.105f, 3.07f, -0.108f) }, new[] { 0.007f, 0.007f, 0.007f });
            }
            // hair in locks, over her shoulders and down her back
            for (int q = 0; q < 13; q++)
            {
                var o = D(-0.25f + 3.64f * q / 12f); bool front = q is 0 or 12; float L = 0.95f + 0.3f * H(9, q), z = front ? -0.1f : 0f;
                var p = new[]
                {
                    new Vector3(0, 3.2f, 0.05f) + o * 0.05f, new Vector3(0, 3.13f, 0.05f) + o * 0.165f, new Vector3(0, 2.95f, 0.06f) + o * 0.21f, new Vector3(0, 2.72f, 0.08f + z) + o * (front ? 0.23f : 0.25f),
                    new Vector3(0.03f * Mathf.Sin(q * 2f), 2.72f - L * 0.4f, 0.12f + z) + o * 0.27f, new Vector3(0.07f * Mathf.Sin(q * 2f + 1f), 2.72f - L * 0.78f, 0.17f + z) + o * 0.22f,
                };
                Tube(b, Shade(m, -0.1f + 0.1f * (q % 2)), 6, p, new[] { 0.03f, 0.05f, 0.055f, 0.055f, 0.045f, 0.006f }, new[] { 0.02f, 0.032f, 0.034f, 0.034f, 0.028f, 0.004f });
            }
            // her crown, a pearl on every point
            b.Lathe(new Vector3(0, 3.13f, 0.04f), new Vector2[] { new(0.172f, -0.02f), new(0.182f, 0.02f), new(0.172f, 0.05f), new(0.155f, 0.03f) }, gold, N(16, 8));
            for (int q = 0; q < 9; q++)
            {
                float h = q == 0 ? 0.3f : 0.2f; var o = D(Mathf.Tau * q / 9f - Mathf.Pi / 2f); var p = new Vector3(0, 3.16f, 0.04f) + o * 0.17f;
                Tube(b, gold, 5, new[] { p, p + Up * h * 0.6f + o * 0.03f, p + Up * h + o * 0.05f }, new[] { 0.026f, 0.02f, 0.006f }, new[] { 0.018f, 0.014f, 0.005f });
                b.Lump(p + Up * (h + 0.015f) + o * 0.05f, 0.021f, Pearl, q, 0, 0f, 0.8f);
            }
            void Arm(Vector3 s, Vector3 e, Vector3 w, Vector3 t)
            {
                Tube(b, m, 8, new[] { s, s.Lerp(e, 0.5f), e, e.Lerp(w, 0.6f), w, t }, new[] { 0.07f, 0.062f, 0.052f, 0.048f, 0.034f, 0.045f }, new[] { 0.07f, 0.062f, 0.052f, 0.048f, 0.034f, 0.027f });
                Tube(b, gold, 8, new[] { e.Lerp(w, 0.72f), e.Lerp(w, 0.84f) }, new[] { 0.05f, 0.05f });
            }
            Arm(new(-0.2f, 2.66f, 0.06f), new(-0.4f, 2.42f, -0.02f), new(-0.36f, 2.2f, -0.26f), new(-0.33f, 2.15f, -0.36f));
            Arm(new(0.2f, 2.66f, 0.06f), new(0.43f, 2.68f, -0.08f), new(0.49f, 2.98f, -0.22f), new(0.5f, 3.1f, -0.25f));
            for (int q = 0; q < 5; q++) { var o = D(q * 1.26f); var h = new Vector3(0.5f, 3.08f, -0.25f); Tube(b, m, 5, new[] { h + o * 0.03f, h + Up * 0.08f + o * 0.085f, h + Up * 0.15f + o * 0.09f }, new[] { 0.014f, 0.013f, 0.008f }); }
            // what she holds up
            if (light) b.Turned(new(0.5f, 3.12f, -0.25f), new Vector2[] { new(0f, 0f), new(0.09f, 0.1f), new(0.085f, 0.24f), new(0f, 0.42f) }, SeaMat.Lit(C("#8ff6ee")), 6, 0.2f, 717);
        }

        /// <summary>A leaf with two sides, carved: a fin, an acanthus.</summary>
        static void Leaf(MeshBuilder b, Vector3[] p, Vector3 side, float w, Color c, Color tip, float cup = 0.2f, float ruffle = 0.25f, int seed = 1)
        {
            int n = p.Length - 1;
            SeaGardenMeshes.Ribbon(b, p, side, w, cup, ruffle, t => c.Lerp(tip, t), seed);
            SeaGardenMeshes.Ribbon(b, p.Select((q, i) => q - side.Cross((p[Math.Min(n, i + 1)] - p[Math.Max(0, i - 1)]).Normalized()).Normalized() * 0.012f).ToArray(), -side, w, -cup, -ruffle, t => c.Lerp(tip, t).Darkened(0.12f), seed);
        }

        /// <summary>A stone fish standing on its chin, its tail up against the pedestal behind it.</summary>
        static void StoneFish(MeshBuilder b, Color c)
        {
            Tube(b, c, 10, new Vector3[] { new(0, 0.1f, -0.5f), new(0, 0.18f, -0.34f), new(0, 0.34f, -0.14f), new(0, 0.62f, 0f), new(0, 0.92f, 0.04f), new(0, 1.12f, -0.04f) }, new[] { 0.07f, 0.13f, 0.15f, 0.12f, 0.07f, 0.035f }, new[] { 0.08f, 0.14f, 0.15f, 0.1f, 0.05f, 0.03f });
            foreach (int s in new[] { -1, 1 })
            {
                Leaf(b, new Vector3[] { new(0, 1.1f, -0.03f), new(s * 0.1f, 1.24f, -0.08f), new(s * 0.22f, 1.34f, -0.16f) }, new Vector3(s * 0.6f, -0.7f, 0).Normalized(), 0.08f, c, c.Lightened(0.15f));
                b.Sphere(new(s * 0.115f, 0.27f, -0.36f), 0.035f, c.Darkened(0.35f), 5, 7);
                Leaf(b, new Vector3[] { new(s * 0.13f, 0.3f, -0.16f), new(s * 0.25f, 0.3f, -0.1f), new(s * 0.34f, 0.24f, -0.02f) }, new Vector3(0, 1f, 0.3f).Normalized(), 0.07f, c.Darkened(0.05f), c, 0.1f, 0.2f, 2);
            }
            Tube(b, c.Lightened(0.08f), 6, new Vector3[] { new(-0.06f, 0.1f, -0.52f), new(0, 0.085f, -0.56f), new(0.06f, 0.1f, -0.52f) }, new[] { 0.035f, 0.035f, 0.035f }, new[] { 0.03f, 0.03f, 0.03f });
        }

        /// <summary>The fountain: a basin in lobes with shells round it, a shell of a bowl on a pedestal, the rock she sits on.</summary>
        public static void Fountain(MeshBuilder b)
        {
            var prof = new Vector2[] { new(3f, -3f), new(3f, 0.12f), new(3.12f, 0.16f), new(3.12f, 0.26f), new(2.98f, 0.32f), new(2.96f, 0.5f), new(3.12f, 0.56f), new(3.2f, 0.64f), new(3.12f, 0.72f), new(2.82f, 0.72f), new(2.74f, 0.64f), new(2.68f, 0.1f), new(0f, 0.1f) };
            int m = 48; var g = new Vector3[prof.Length, m];
            for (int i = 0; i < prof.Length; i++) for (int j = 0; j < m; j++) { float a = Mathf.Tau * j / m; g[i, j] = D(a) * prof[i].X * (1f + 0.035f * Mathf.Abs(Mathf.Sin(a * 6f))) + Up * prof[i].Y; }
            b.Grid(g, Stone, wrapU: true, colorAt: (i, j) => i > 10 ? Moss : i is 2 or 3 or 6 or 7 or 8 or 9 ? Trim : Shade(Stone, j % 4 == 0 ? -0.1f : 0f), inside: (i, j) => i < 9 ? new Vector3(0, prof[i].Y, 0) : g[i, j] + D(Mathf.Tau * j / m) * (i < 12 ? 1f : 0f) - Up);
            var ped = new Vector2[] { new(1f, 0f), new(0.98f, 0.16f), new(0.8f, 0.24f), new(0.56f, 0.4f), new(0.44f, 0.75f), new(0.5f, 1.05f), new(0.7f, 1.2f), new(1.15f, 1.42f), new(1.32f, 1.6f), new(1.26f, 1.63f), new(0.9f, 1.5f), new(0f, 1.45f) };
            m = 24; var h = new Vector3[ped.Length, m];
            for (int i = 0; i < ped.Length; i++) for (int j = 0; j < m; j++) { float a = Mathf.Tau * j / m; h[i, j] = D(a) * ped[i].X * (i > 6 ? 1f + 0.05f * Mathf.Abs(Mathf.Sin(a * 6f)) : 1f) + Up * ped[i].Y; }
            b.Grid(h, Trim, wrapU: true, colorAt: (_, j) => Shade(Trim, j % 2 == 0 ? 0.02f : -0.12f), inside: (i, j) => i < 9 ? new Vector3(0, ped[i].Y + (i is 6 or 7 ? 0.3f : 0f), 0) : h[i, j] - Up);
            b.Lump(new(0.05f, 1.72f, 0.08f), new Vector3(0.62f, 0.42f, 0.55f), Stone, 702, 2, 0.16f, 0.4f);
        }

        /// <summary>The fountain's carving: the shells round the basin, the fish at its foot, the queen.</summary>
        public static void FountainDress(MeshBuilder b)
        {
            for (int k = 0; k < 12; k++) { float a = Mathf.Tau * (k + 0.5f) / 12f; Scallop(b, D(a) * 3.04f + Up * 0.31f, 0.24f, Trim, -a - Mathf.Pi / 2f, 0.25f); }
            for (int k = 0; k < 4; k++) using (b.PushXf(new Transform3D(new Basis(Up, k * Mathf.Pi / 2f + 0.785f), Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3(0, 0.08f, -0.62f)))) StoneFish(b, Stone.Lightened(0.1f));
            Queen(b, Marble, Bronze);
        }

        // ---------------------------------------------------------------- columns

        /// <summary>A fluted column, whole with its capital of coral leaves or broken off, on its plinth.</summary>
        public static void Column(MeshBuilder b, int seed)
        {
            Block(b, new(0, -1.4f, 0), new(1.2f, 3f, 1.2f), Trim, seed, 0.03f);
            Block(b, new(0, 0.15f, 0), new(1.02f, 0.18f, 1.02f), Trim, seed + 1, 0.02f);
            float y = 0.24f;
            b.Lathe(new(0, y, 0), new Vector2[] { new(0f, 0f), new(0.5f, 0f), new(0.53f, 0.06f), new(0.5f, 0.12f), new(0.44f, 0.15f), new(0.45f, 0.19f), new(0.42f, 0.23f), new(0f, 0.23f) }, Trim, 20);
            y += 0.2f;
            for (int k = 0, n = Drums(seed); k < n; k++, y += 0.88f)
            {
                float r = 0.41f - 0.014f * k; var c = Shade(Stone, (H(seed, k + 20) - 0.5f) * 0.14f);
                b.Lathe(new(0.05f * (H(seed, k) - 0.5f), y, 0.05f * (H(seed, k + 9) - 0.5f)), new Vector2[] { new(0f, 0f), new(r * 0.96f, 0f), new(r, 0.03f), new(r * 0.985f, 0.85f), new(r * 0.95f, 0.88f), new(0f, 0.88f) }, c, 24, 1f,
                    (a, _) => 1f - 0.055f * (0.5f - 0.5f * Mathf.Cos(a * 12f)), (_, j) => j % 2 == 0 ? c : c.Darkened(0.22f));
            }
            if (!Whole(seed)) return;
            b.Lathe(new(0, y, 0), new Vector2[] { new(0f, 0f), new(0.37f, 0f), new(0.41f, 0.04f), new(0.37f, 0.08f), new(0.36f, 0.2f), new(0.42f, 0.42f), new(0.5f, 0.54f), new(0f, 0.54f) }, Trim, 16);
            Block(b, new(0, y + 0.6f, 0), new(1.12f, 0.15f, 1.12f), Trim, seed + 30, 0.02f);
        }

        static int Drums(int seed) => 2 + (int)(H(seed, 41) * 3.4f);
        static bool Whole(int seed) => H(seed, 40) > 0.4f;

        /// <summary>Its capital's leaves, and the sea lantern that has made its home on top: it lights the square.</summary>
        public static void ColumnDress(MeshBuilder b, int seed)
        {
            float y = 0.44f + 0.88f * Drums(seed);
            if (Whole(seed))
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < 8; k++)
                    {
                        var o = D(Mathf.Tau * (k + 0.5f * row) / 8f); float h = 0.3f + 0.2f * row;
                        Leaf(b, new[] { Up * (y + 0.06f) + o * 0.36f, Up * (y + h * 0.6f) + o * 0.43f, Up * (y + h) + o * 0.51f, Up * (y + h + 0.03f) + o * 0.6f, Up * (y + h - 0.06f) + o * 0.63f }, Up.Cross(o).Normalized(), 0.12f, Shade(Trim, -0.12f + 0.08f * row), Trim.Lightened(0.2f), -0.25f, 0.25f, k);
                    }
            float top = LampAt(seed).Y;
            var stalk = C("#3f7f86");
            for (int k = 0; k < 7; k++)
            {
                var o = D(k * 0.898f);
                Leaf(b, new[] { Up * (top - 0.36f) + o * 0.05f, Up * (top - 0.22f) + o * 0.24f, Up * (top + 0.02f) + o * 0.3f, Up * (top + 0.26f) + o * 0.24f, Up * (top + 0.38f) + o * 0.32f }, Up.Cross(o).Normalized(), 0.085f, stalk, C("#7fd0c4"), -0.3f, 0.1f, k);
            }
            var c = SeaMat.Lit(C((seed & 1) == 0 ? "#8ff6ee" : "#ffe0a0"));
            b.Lathe(new(0f, top, 0f), new Vector2[] { new(0f, 0.28f), new(0.13f, 0.2f), new(0.2f, 0f), new(0.15f, -0.18f), new(0f, -0.26f) }, c, N(12, 7), 1f, (a, _) => 1f + 0.07f * Mathf.Cos(a * 6f));
        }

        /// <summary>Where a column's lantern shines.</summary>
        public static Vector3 LampAt(int seed) => new(0f, 0.44f + 0.88f * Drums(seed) + (Whole(seed) ? 0.68f : 0f) + 0.35f, 0f);

        // ---------------------------------------------------------------- ship's gear

        static void Link(MeshBuilder b, Vector3 at, float rx, float ry, float r, Basis turn, Color c)
        {
            int n = N(9, 6); var p = new Vector3[n + 1]; var w = new float[n + 1];
            for (int i = 0; i <= n; i++) { float a = Mathf.Tau * i / n; p[i] = at + turn * new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, 0); w[i] = r; }
            b.Limb(p, w, c, N(5, 4), 0.7f, 3);
        }

        /// <summary>A chain through these points.</summary>
        static void Chain(MeshBuilder b, Vector3[] p, float size, int seed)
        {
            float step = size * 1.75f, left = 0f; int k = 0;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                var d = p[i + 1] - p[i]; float l = d.Length(); if (l < 1e-4f) continue; d /= l;
                var x = d.Cross(Mathf.Abs(d.Y) > 0.9f ? Vector3.Right : Up).Normalized(); var z = x.Cross(d);
                for (; left < l; left += step, k++) Link(b, p[i] + d * left, size * 0.62f, size * 1.12f, size * 0.2f, k % 2 == 0 ? new Basis(x, d, z) : new Basis(z, d, -x), Iron.Lerp(Rust, 0.3f + 0.5f * H(seed, k)));
                left -= l;
            }
        }

        static void Anchor(MeshBuilder b)
        {
            Tube(b, Iron, 8, new Vector3[] { new(0, 0.1f, 0), new(0, 1.9f, 0) }, new[] { 0.085f, 0.06f }, new[] { 0.07f, 0.05f });
            foreach (int s in new[] { -1, 1 })
            {
                Tube(b, Iron.Lerp(Rust, 0.4f), 8, new Vector3[] { new(0, 0.08f, 0), new(s * 0.35f, 0.16f, 0), new(s * 0.62f, 0.42f, 0), new(s * 0.72f, 0.72f, 0) }, new[] { 0.09f, 0.08f, 0.065f, 0.03f }, new[] { 0.07f, 0.065f, 0.055f, 0.03f });
                Tube(b, Rust, 6, new Vector3[] { new(s * 0.5f, 0.52f, 0), new(s * 0.74f, 0.66f, 0), new(s * 0.8f, 0.86f, 0) }, new[] { 0.05f, 0.15f, 0.01f }, new[] { 0.03f, 0.03f, 0.01f });
            }
            Tube(b, WoodL, 8, new Vector3[] { new(0, 1.72f, -0.62f), new(0, 1.75f, 0), new(0, 1.72f, 0.62f) }, new[] { 0.05f, 0.085f, 0.05f });
            Link(b, new(0, 2.02f, 0), 0.14f, 0.14f, 0.035f, Basis.Identity, Iron);
        }

        static void Amphora(MeshBuilder b, Color c)
        {
            b.Lathe(Vector3.Zero, new Vector2[] { new(0f, 0f), new(0.06f, 0f), new(0.09f, 0.04f), new(0.2f, 0.28f), new(0.25f, 0.5f), new(0.2f, 0.7f), new(0.085f, 0.84f), new(0.075f, 0.96f), new(0.12f, 1.02f), new(0.1f, 1.04f), new(0.05f, 0.98f), new(0f, 0.95f) }, c, N(14, 8), 1f, null,
                (i, j) => i == 4 ? (j % 2 == 0 ? c.Darkened(0.4f) : c.Lightened(0.25f)) : i is 3 or 5 ? c.Lightened(0.18f) : i > 9 ? c.Darkened(0.5f) : c);
            foreach (int s in new[] { -1, 1 }) Tube(b, c, 6, new Vector3[] { new(s * 0.08f, 0.95f, 0), new(s * 0.22f, 0.92f, 0), new(s * 0.24f, 0.78f, 0), new(s * 0.19f, 0.69f, 0) }, new[] { 0.022f, 0.022f, 0.022f, 0.022f }, new[] { 0.03f, 0.03f, 0.03f, 0.03f });
        }

        /// <summary>A rope hanging between two points, weed on it here and there.</summary>
        static void Rope(MeshBuilder b, Vector3 a, Vector3 e, float sag, int seed, float r = 0.028f)
        {
            int n = N(8, 4); var p = new Vector3[n + 1]; var w = new float[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = a.Lerp(e, t) - Up * sag * 4f * t * (1f - t); w[i] = r; }
            b.Limb(p, w, C("#8d7f5e"), N(5, 3), 0.8f, seed);
            if (Rich) for (int i = 1; i < n; i += 2) if (H(seed, i) > 0.35f) Hang(b, p[i], new Vector3(e.X - a.X, 0f, e.Z - a.Z).Normalized(), 0.5f + 0.6f * H(seed + 1, i), 0.1f, seed + i);
        }

        /// <summary>Weed that hangs down from p, its leaves along `along`.</summary>
        static void Hang(MeshBuilder b, Vector3 p, Vector3 along, float len, float w, int seed)
        {
            for (int k = 0; k < 3; k++)
            {
                float l = len * (0.6f + 0.5f * H(seed, k)); var o = along * (k - 1) * w * 1.4f; var q = along.Cross(Up) * 0.06f;
                SeaGardenMeshes.Ribbon(b, new[] { p + o, p + o * 1.2f + q - Up * l * 0.35f, p + o * 1.1f - q - Up * l * 0.7f, p + o * 1.4f + q - Up * l }, along, w * 0.7f, 0.2f, 0.4f, t => C("#4d7a45").Lerp(C("#9fb45a"), t * t), seed + k);
            }
        }

        // ---------------------------------------------------------------- what has grown on them

        enum Grown { Stag, Plates, Brain, Tubes, Fan, Soft, Anemone, Kelp, Lantern, Weed }

        /// <summary>Something growing at p, standing up from the face it is on (way), s its size.</summary>
        static void Plant(MeshBuilder b, Grown what, Vector3 p, Vector3 way, float s, int seed, Color? tint = null)
        {
            Color Pick(Color[] a) => tint ?? a[(int)(H(seed, 77) * 0.999f * a.Length)];
            var stand = Up.Lerp(way.Normalized(), what is Grown.Kelp or Grown.Lantern ? 0.15f : 0.72f).Normalized(); var axis = Up.Cross(stand);
            var turn = (axis.LengthSquared() > 1e-8f ? new Basis(axis.Normalized(), Mathf.Acos(Mathf.Clamp(stand.Y, -1f, 1f))) : Basis.Identity) * new Basis(Up, H(seed, 78) * Mathf.Tau) * Basis.FromScale(Vector3.One * s);
            using var _ = b.PushXf(new Transform3D(turn, p));
            switch (what)
            {
                case Grown.Stag: SeaGardenMeshes.Into(b, Pick(SeaGardenMeshes.CoralTints), () => SeaGardenMeshes.Branching(seed % 7)); break;
                case Grown.Plates: SeaGardenMeshes.Into(b, Pick(SeaGardenMeshes.CoralTints), () => SeaGardenMeshes.Plates(seed % 7)); break;
                case Grown.Brain: SeaGardenMeshes.Into(b, tint ?? C("#8fbf6a"), SeaGardenMeshes.Brain); break;
                case Grown.Tubes: SeaGardenMeshes.Into(b, Pick(new[] { C("#f0cf40"), C("#e0704a"), C("#b080e0") }), SeaGardenMeshes.Tubes); break;
                case Grown.Fan: SeaGardenMeshes.Into(b, Pick(SeaGardenMeshes.FanTints), SeaGardenMeshes.Fan); break;
                case Grown.Soft: SeaGardenMeshes.Into(b, Pick(SeaGardenMeshes.SoftTints), () => SeaGardenMeshes.SoftTree(seed % 7)); break;
                case Grown.Anemone: SeaGardenMeshes.Into(b, Pick(SeaGardenMeshes.SoftTints), SeaGardenMeshes.Anemone); break;
                case Grown.Kelp: SeaGardenMeshes.Into(b, tint ?? C("#5f8f3e"), () => SeaGardenMeshes.Kelp(seed)); break;
                case Grown.Lantern: SeaGardenMeshes.Into(b, Pick(new[] { C("#7ff6ea"), C("#b9a0ff") }), () => SeaGardenMeshes.Lantern(seed)); break;
                default: SeaGardenMeshes.Tuft(b, Vector3.Zero, 1.5f, seed); break;
            }
        }

        public static readonly Material Leaves = SeaMat.Leaf(0f, 1f);

        // ---------------------------------------------------------------- the chapel's carving

        public static void ChapelDress(MeshBuilder b)
        {
            const float hw = ChapelW / 2f, hl = ChapelL / 2f;
            // the door: three orders of stone stepping in, on little columns; a shell over it
            for (int o = 0; o < 3; o++)
            {
                float r = 1.42f + 0.2f * o, z = -hl - 0.38f - 0.07f * (2 - o); int n = N(16, 8);
                var arch = Arch(hw, 1.95f, r * 2f, 2.1f, 2.1f + 1.28f * r, 7); var p = arch.Skip(1).Take(arch.Length - 2).Select(q => new Vector3(q.X - hw, q.Y, z)).ToArray();
                b.Limb(p, p.Select(_ => 0.1f).ToArray(), Shade(Trim, o == 1 ? -0.14f : 0.02f), 6, 0.6f, 460 + o, Trim, Trim);
                foreach (int s in new[] { -1, 1 })
                {
                    b.Lathe(new(s * r, 0f, z), new Vector2[] { new(0.13f, 0f), new(0.14f, 0.1f), new(0.1f, 0.16f), new(0.085f, 0.24f), new(0.08f, 1.7f), new(0.1f, 1.74f), new(0.09f, 1.8f), new(0.15f, 1.96f), new(0.15f, 2.04f), new(0f, 2.04f) }, Shade(Trim, o == 1 ? -0.1f : 0f), N(10, 6));
                    if (Rich) for (int k = 0; k < 4; k++) { var q = D(k * 1.571f + 0.78f); Leaf(b, new[] { new Vector3(s * r, 1.8f, z) + q * 0.09f, new Vector3(s * r, 1.9f, z) + q * 0.15f, new Vector3(s * r, 1.95f, z) + q * 0.21f }, Up.Cross(q).Normalized(), 0.05f, Trim.Darkened(0.1f), Trim, 0f, 0f, k); }
                }
            }
            Scallop(b, new(0, 4.16f, -hl - 0.42f), 0.42f, Trim, 0f, 0.1f);
            // round the rose window: a wreath of waves
            for (int k = 0; k < N(18, 9); k++) { float a = Mathf.Tau * k / N(18, 9); var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); b.Lump(new Vector3(0, 5.6f, -hl - 0.36f) + o * 1.3f, new Vector3(0.12f, 0.12f, 0.09f), Shade(Trim, k % 2 == 0 ? 0f : -0.12f), 480 + k, 0, 0.05f, 0.7f); }
            // cornices along the eaves and up the front gable, a trident on its cote, pinnacles on the buttresses
            foreach (int s in new[] { -1, 1 })
            {
                float end = s > 0 ? hl : -hl + 9.4f;
                b.Limb(new Vector3[] { new(s * (hw + 0.34f), ChapelH - 0.16f, -hl), new(s * (hw + 0.34f), ChapelH - 0.16f, end) }, new[] { 0.13f, 0.13f }, Trim, 4, 0.2f, 484, Trim, Trim, null, 0f);
                for (int k = 0; k < (int)((end + hl) / 0.62f); k++) Block(b, new(s * (hw + 0.34f), ChapelH - 0.36f, -hl + 0.3f + k * 0.62f), new(0.2f, 0.24f, 0.2f), Shade(Trim, -0.1f), 486 + k, 0.015f);
                var gb = new Vector3[] { new(s * (hw + 0.3f), ChapelH - 0.05f, -hl - 0.36f), new(s * 0.95f, Ridge - 0.72f, -hl - 0.36f) };
                b.Limb(gb, new[] { 0.13f, 0.13f }, Trim, 4, 0.2f, 487, Trim, Trim, null, 0f);
                for (int k = 1; k < 6; k++) { var p = gb[0].Lerp(gb[1], k / 6f); foreach (int e in new[] { -1, 1 }) Leaf(b, new[] { p, p + new Vector3(s * 0.12f + e * 0.05f, 0.14f, 0), p + new Vector3(s * 0.16f + e * 0.14f, 0.27f, 0), p + new Vector3(s * 0.12f + e * 0.22f, 0.24f, 0) }, new Vector3(0, 0, 1f), 0.07f, Trim.Darkened(0.05f), Trim.Lightened(0.1f), 0.1f, 0.2f, k); }
                foreach (float x in new[] { 0.2f, 3.8f, 7f, 10.2f, 13.8f })
                {
                    if (s < 0 && x > 10f) continue;
                    var p = new Vector3(s * (hw + 0.6f), 4.18f, -hl + x);
                    b.Lathe(p, new Vector2[] { new(0.3f, 0f), new(0.32f, 0.1f), new(0.2f, 0.2f), new(0.19f, 0.5f), new(0.27f, 0.56f), new(0.17f, 0.68f), new(0.07f, 1.15f), new(0.09f, 1.2f), new(0f, 1.36f) }, Trim, N(8, 5));
                }
            }
            Tube(b, Bronze, 6, new Vector3[] { new(0, 11.5f, -hl), new(0, 12.7f, -hl) }, new[] { 0.05f, 0.035f });
            foreach (int s in new[] { -1, 0, 1 })
            {
                Tube(b, Bronze, 6, s == 0 ? new Vector3[] { new(0, 12.6f, -hl), new(0, 13.05f, -hl), new(0, 13.35f, -hl) } : new Vector3[] { new(0, 12.45f, -hl), new(s * 0.26f, 12.55f, -hl), new(s * 0.32f, 12.85f, -hl), new(s * 0.28f, 13.2f, -hl) }, s == 0 ? new[] { 0.035f, 0.06f, 0.004f } : new[] { 0.035f, 0.035f, 0.055f, 0.004f });
            }
            // within: a pearl in a shell on the altar, candlesticks with lights that never went out, a shell of a font
            Scallop(b, new(0, 1.4f, hl - 1.35f), 0.52f, Pearl.Lerp(C("#f3c8c0"), 0.35f), 0f, -0.1f);
            b.Sphere(new(0, 1.56f, hl - 1.5f), 0.16f, SeaMat.Lit(C("#fff1d8")), N(12, 7), N(16, 8));
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { hl - 2.7f, -hl + 1.5f })
                {
                    var p = new Vector3(s * (z > 0f ? 1.9f : 3.1f), z > 0f ? 0.26f : 0f, z);
                    b.Lathe(p, new Vector2[] { new(0.26f, 0f), new(0.2f, 0.08f), new(0.06f, 0.16f), new(0.045f, 0.6f), new(0.08f, 0.66f), new(0.045f, 0.72f), new(0.04f, 1.25f), new(0.14f, 1.34f), new(0.16f, 1.38f), new(0f, 1.38f) }, Bronze, N(10, 6));
                    b.Lathe(p + Up * 1.38f, new Vector2[] { new(0.05f, 0f), new(0.05f, 0.16f), new(0f, 0.17f) }, Pearl, N(8, 5));
                    b.Flames(p + Up * 1.55f, 0.24f, 0.31f * z, () => b.Lathe(p + Up * 1.55f, new Vector2[] { new(0f, 0f), new(0.045f, 0.06f), new(0.03f, 0.13f), new(0f, 0.24f) }, C("#aef8ee"), 6));
                }
                Scallop(b, new(s * 3.75f, 2.0f, -2.9f), 0.3f, Trim, -s * Mathf.Pi / 2f, 0.2f);
            }
            b.Lathe(new(-2.6f, 0f, -5.2f), new Vector2[] { new(0.34f, 0f), new(0.3f, 0.1f), new(0.14f, 0.2f), new(0.12f, 0.62f), new(0.3f, 0.78f), new(0.48f, 0.96f), new(0.46f, 0.99f), new(0.3f, 0.86f), new(0f, 0.82f) }, Trim, N(20, 8), 1f, (a, t) => t > 0.55f ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(a * 5f)) : 1f);
            b.Use(Leaves);
            foreach (var (w, p, n, s) in new (Grown, Vector3, Vector3, float)[]
            {
                (Grown.Fan, new(hw + 0.4f, 2.4f, -hl + 5.4f), new(1, 0.2f, 0), 1.3f), (Grown.Stag, new(-hw - 0.7f, 4.2f, -hl + 0.2f), new(-0.6f, 1, 0), 1f), (Grown.Soft, new(hw + 0.7f, 4.2f, -hl + 0.2f), new(0.5f, 1, -0.4f), 1.2f),
                (Grown.Tubes, new(-hw - 0.4f, 0.3f, -hl + 2f), new(-0.7f, 1, 0), 1.2f), (Grown.Plates, new(-2.7f, 1.1f, -hl - 0.32f), new(0, 0.3f, -1), 0.8f), (Grown.Anemone, new(2.9f, 0.05f, -hl - 0.7f), Up, 1.3f), (Grown.Fan, new(3.2f, 2.6f, -hl - 0.3f), new(0.3f, 0.2f, -1), 1.1f),
                (Grown.Brain, new(-3.3f, 0.02f, -hl - 0.9f), Up, 1.1f), (Grown.Lantern, new(3.3f, 0f, hl - 1.2f), Up, 1.3f), (Grown.Lantern, new(-3.4f, 0f, hl - 2.6f), Up, 1.1f), (Grown.Stag, new(-3.2f, 0f, 2.6f), Up, 1f), (Grown.Soft, new(-1.9f, 2.9f, hl + 0.35f), new(0, 0.3f, 1), 1.3f),
                (Grown.Plates, new(hw + 0.35f, 1.2f, 3.6f), new(1, 0.4f, 0), 1f), (Grown.Tubes, new(1.1f, 8.8f, -hl + 0.3f), new(0.6f, 1, 0.3f), 0.8f),
            }) Plant(b, w, p, n, s, (int)(p.X * 31f + p.Z * 17f) & 1023);
            for (int k = 0; k < N(10, 0); k++) { bool left = k % 2 == 0; float z = -hl + 1.2f + k * (left ? 0.85f : 1.25f); Hang(b, new((left ? -1f : 1f) * (hw + 0.48f), ChapelH - 0.3f, z), Vector3.Back, 1f + 1.6f * H(497, k), 0.16f, 498 + k); }
        }

        // ---------------------------------------------------------------- a house's

        public static void HouseDress(MeshBuilder b, int seed)
        {
            const float w = 6f, l = 7f, hw = w / 2f, hl = l / 2f;
            // dressed stones at the corners and round the door and the windows
            foreach (int s in new[] { -1, 1 })
                foreach (int e in new[] { -1, 1 })
                    for (int k = 0; k < 4; k++)
                    {
                        if (k == 3 && H(seed, 90 + k + s * 3 + e) > 0.4f) continue;
                        float a = k % 2 == 0 ? 0.62f : 0.36f, c = k % 2 == 0 ? 0.36f : 0.62f;
                        Block(b, new(s * (hw + 0.27f - a / 2f), 0.18f + k * 0.46f, e * (hl + 0.27f - c / 2f)), new(a, 0.42f, c), Shade(Trim, (H(seed, 95 + k + s) - 0.5f) * 0.16f), seed + 90 + k, 0.03f);
                    }
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 5; k++) Block(b, new(s * 0.78f, 0.2f + k * 0.43f, -hl - 0.24f), new(k % 2 == 0 ? 0.34f : 0.22f, 0.4f, 0.2f), Shade(Trim, (H(seed, 100 + k + s) - 0.5f) * 0.16f), seed + 100 + k, 0.02f);
            void Window(Vector3 at, float yaw)
            {
                using var _ = b.PushXf(Turned(at, yaw));
                Block(b, new(0, 0.94f, -0.05f), new(1.3f, 0.14f, 0.36f), Trim, seed + 111, 0.02f);
                Block(b, new(0, 2.22f, -0.03f), new(1.36f, 0.22f, 0.3f), Trim, seed + 112, 0.03f);
                b.Limb(new Vector3(0, 1f, 0.1f), new Vector3(0, 2.12f, 0.1f), 0.05f, 0.05f, Trim.Darkened(0.05f), 6, 0.6f, seed + 113);
            }
            Window(new(hw - 1.1f, 0, -hl - 0.24f), 0f);
            foreach (int s in new[] { -1, 1 }) { Window(new(s * (hw + 0.24f), 0, -hl + 2f), -s * Mathf.Pi / 2f); Window(new(s * (hw + 0.24f), 0, hl - 1.9f), -s * Mathf.Pi / 2f); }
            // what its people left: a table and a jar or two, the hearth with its pot
            using (b.PushXf(Turned(new(-1.1f, 0f, 0.3f), 0.35f * (H(seed, 120) - 0.5f), 0.09f)))
            {
                for (int k = 0; k < 3; k++) Block(b, new(0, 0.82f, -0.3f + 0.3f * k), new(1.7f, 0.07f, 0.28f), Shade(WoodL, 0.1f * (H(seed, 121 + k) - 0.5f)), seed + 121 + k, 0.012f);
                foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) b.Limb(new Vector3(s * 0.7f, 0.8f, e * 0.32f), new Vector3(s * 0.78f, -0.05f, e * 0.36f), 0.05f, 0.045f, Wood, 5, 0.4f, seed + 124);
                using (b.PushXf(new Transform3D(Basis.FromScale(Vector3.One * 0.5f), new Vector3(0.4f, 0.85f, 0.1f)))) Amphora(b, Clay);
            }
            for (int k = 0; k < 2 + seed % 2; k++)
            {
                bool lies = H(seed, 130 + k) > 0.5f; var at = new Vector3(-hw + 0.7f + 0.55f * k, lies ? 0.2f : -0.06f, hl - 0.8f - 0.3f * k);
                using (b.PushXf(new Transform3D(new Basis(Up, k * 2f) * (lies ? new Basis(Vector3.Right, 1.45f) : new Basis(Vector3.Back, 0.08f)), at))) Amphora(b, k == 1 ? C("#8fa3a0") : Clay);
            }
            b.Limb(new Vector3[] { new(hw - 1.5f, 0.05f, hl - 1.2f), new(hw - 1.5f, 0.62f, hl - 1.2f), new(hw - 1.25f, 0.95f, hl - 1.2f), new(hw - 0.9f, 1.06f, hl - 1.2f), new(hw - 0.55f, 0.95f, hl - 1.2f), new(hw - 0.3f, 0.62f, hl - 1.2f), new(hw - 0.3f, 0.05f, hl - 1.2f) }, new[] { 0.13f, 0.13f, 0.13f, 0.14f, 0.13f, 0.13f, 0.13f }, Trim, 4, 0.2f, seed + 140, Trim, Trim, null, 0f);
            Lathe(b, new(hw - 0.9f, 0f, hl - 1.24f), new Vector2[] { new(0.12f, 0.02f), new(0.28f, 0.14f), new(0.3f, 0.3f), new(0.23f, 0.44f), new(0.26f, 0.48f), new(0.21f, 0.46f), new(0.2f, 0.34f), new(0f, 0.3f) }, 12, (i, _) => i > 5 ? Iron.Darkened(0.4f) : Iron.Lerp(Rust, 0.3f));
            // slates still lying on the wall plates and in a heap
            for (int k = 0; k < N(16, 6); k++)
            {
                float a = H(seed, 150 + k) * Mathf.Tau, r = 0.25f + 0.8f * H(seed, 170 + k);
                using (b.PushXf(new Transform3D(new Basis(Up, a * 3f) * new Basis(Vector3.Right, 0.35f * (H(seed, 190 + k) - 0.3f)), new Vector3(0.9f + r * Mathf.Cos(a), 0.05f + 0.035f * k * (1f - r), -1.2f + r * Mathf.Sin(a))))) Block(b, Vector3.Zero, new(0.42f, 0.035f, 0.34f), Shade(Slate, (H(seed, 210 + k) - 0.5f) * 0.25f), seed + k, 0.012f);
            }
            b.Use(Leaves);
            var kinds = new[] { Grown.Stag, Grown.Soft, Grown.Tubes, Grown.Plates, Grown.Anemone, Grown.Fan, Grown.Brain, Grown.Lantern };
            for (int k = 0; k < N(6, 3); k++)
            {
                float a = H(seed, 230 + k); bool side = k % 2 == 0; int s = H(seed, 240 + k) > 0.5f ? 1 : -1;
                var p = side ? new Vector3(s * (hw + 0.35f), 0f, (a - 0.5f) * l) : new Vector3((a - 0.5f) * w * 0.8f, 0f, s > 0 ? hl + 0.35f : hl - 1.6f);
                Plant(b, kinds[(seed + k * 3) % 8], p, side ? new(s * 0.4f, 1f, 0f) : Up, 0.9f + 0.6f * H(seed, 250 + k), seed + k);
            }
            Plant(b, Grown.Lantern, new(hw - 0.9f, 5f, hl - 0.55f), Up, 0.9f, seed + 9);
            for (int k = 0; k < N(5, 0); k++) Hang(b, new(-hw + 0.8f + 1.1f * k, 2.42f, -hl + 1.6f + 1.9f * (k % 3)), Vector3.Right, 0.7f + 0.9f * H(seed, 260 + k), 0.13f, seed + 260 + k);
        }

        // ---------------------------------------------------------------- the lighthouse's

        public static void LighthouseDress(MeshBuilder b)
        {
            static float R(float y) => TowerR - 0.055f * Mathf.Max(0f, y);
            // brackets under both rings, what is left of a balustrade on the upper one
            foreach (float y in new[] { 8.4f, 15.8f })
                for (int k = 0; k < N(20, 10); k++)
                {
                    var o = D(Mathf.Tau * k / N(20, 10)); var side = Up.Cross(o).Normalized();
                    b.Sweep(new[] { o * (R(y) - 0.02f) + Up * (y - 0.95f), o * (R(y) + 0.16f) + Up * (y - 0.62f), o * (R(y) + 0.5f) + Up * (y - 0.24f), o * (R(y) + 0.56f) + Up * (y - 0.1f) }, new[] { 0.06f, 0.11f, 0.12f, 0.12f }, new[] { 0.08f, 0.14f, 0.14f, 0.08f }, Trim.Darkened(0.06f), 6, new[] { side, side, side, side });
                }
            float ry = 15.8f, rr = R(ry) + 0.5f; Vector3? last = null;
            for (int k = 0; k < 30; k++)
            {
                float a = Mathf.Tau * k / 30f; bool gone = H(760, k / 3) < 0.36f; var p = D(a) * rr + Up * (ry + 0.28f);
                if (gone) { last = null; continue; }
                b.Lathe(p, new Vector2[] { new(0.1f, 0f), new(0.09f, 0.06f), new(0.05f, 0.1f), new(0.09f, 0.32f), new(0.045f, 0.55f), new(0.09f, 0.62f), new(0f, 0.62f) }, Trim, N(8, 4));
                if (last is Vector3 q) b.Limb(q, p + Up * 0.68f, 0.1f, 0.1f, Trim, 4, 0.2f, 761);
                last = p + Up * 0.68f;
            }
            // the door's hood, a shell over it; round every window a hood of its own
            var door = Arch(0f, 0f, 3f, 2f, 3.95f, 7); var dp = door.Select(q => D(-Mathf.Pi / 2f + q.X / TowerR) * (R(q.Y) + 0.24f) + Up * q.Y).ToArray();
            b.Limb(dp, dp.Select(_ => 0.17f).ToArray(), Trim, 6, 0.6f, 763, Trim, Trim);
            Scallop(b, new(0, 4.02f, -R(4f) - 0.3f), 0.55f, Trim, 0f, 0.1f);
            foreach (var (at, y) in new[] { (0.1f, 6.2f), (0.45f, 10.2f), (0.8f, 13.6f) })
            {
                var o = Arch(0f, 0f, 2f, 0.15f, 1.55f, 5); var p = o.Skip(2).Take(o.Length - 4).Select(q => D(at * Mathf.Tau + q.X / R(y)) * (R(y) + 0.14f) + Up * (y + q.Y)).ToArray();
                b.Limb(p, p.Select(_ => 0.11f).ToArray(), Trim, 6, 0.6f, 764, Trim, Trim);
            }
            // the lamp's cage: ribs, a crown, a dolphin's curl at each foot
            for (int k = 0; k < 6; k++) { var o = D(Mathf.Tau * k / 6f + 0.5f); Tube(b, Bronze, 6, new[] { o * 0.62f + Up * 1.02f, o * 0.72f + Up * 1.16f, o * 0.6f + Up * 1.2f }, new[] { 0.05f, 0.06f, 0.03f }); }
            b.Lathe(new(0, 2.1f, 0), new Vector2[] { new(0.4f, -0.06f), new(0.44f, 0f), new(0.24f, 0.12f), new(0.1f, 0.3f), new(0.13f, 0.38f), new(0.06f, 0.46f), new(0f, 0.7f) }, Bronze, N(12, 6));
            b.Use(Leaves);
            for (int k = 0; k < N(26, 9); k++)
            {
                float a = k * 2.39996f, y = 0.4f + 17.4f * H(766, k); if (Mathf.Abs(Mathf.AngleDifference(a, -Mathf.Pi / 2f)) < 0.5f && y < 5f) continue;
                Plant(b, (Grown)(int)(H(767, k) * 6.99f), D(a) * (R(y) + 0.02f) + Up * y, D(a) + Up * 0.3f, 0.7f + 0.8f * H(768, k), 770 + k);
            }
            for (int k = 0; k < N(16, 0); k++) { float a = k * 2.39996f + 1f, y = k % 2 == 0 ? 8.2f : 15.6f; var o = D(a); Hang(b, o * (R(y) + 0.64f) + Up * y, Up.Cross(o).Normalized(), 1.2f + 1.8f * H(769, k), 0.17f, 800 + k); }
            for (int k = 0; k < 4; k++) Plant(b, k % 2 == 0 ? Grown.Lantern : Grown.Soft, D(k * 1.6f + 0.4f) * 3f - Up * 0.1f, Up, 1f, 830 + k);
        }

        // ---------------------------------------------------------------- a wreck's

        public static void WreckDress(MeshBuilder b, int which)
        {
            int sd = which * 37;
            Vector3 stem = Hull(0f, 1.05f, 1); stem.X = 0f;
            // the figurehead leaning out over the stem, scrolls behind her
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, -0.5f) * Basis.FromScale(Vector3.One * 1.05f), stem + new Vector3(0, -0.2f, -0.12f)) * new Transform3D(Basis.Identity, new Vector3(0, -2.3f, 0)))) Queen(b, C("#9c7046"), C("#d9a94a"), false);
            foreach (int s in new[] { -1, 1 })
            {
                var p = new Vector3[N(12, 6)]; var r = new float[p.Length];
                for (int i = 0; i < p.Length; i++) { float t = i / (p.Length - 1f), a = t * 6.4f, q = 0.5f * (1f - 0.75f * t); p[i] = stem + new Vector3(s * (0.16f + 0.05f * t), -0.85f + 0.5f - Mathf.Cos(a) * q, 0.35f + Mathf.Sin(a) * q); r[i] = 0.075f * (1f - 0.5f * t); }
                b.Limb(p, r, C("#b98a44"), N(6, 4), 0.7f, 940);
            }
            // rails along the castle, a stern lantern still alight, two windows in the transom, the rudder
            b.Limb(new Vector3[] { new(-2.35f, 7.05f, 4.5f), new(-2.35f, 7.05f, 8.3f), new(2.35f, 7.05f, 8.3f), new(2.35f, 7.05f, 4.5f) }, new[] { 0.09f, 0.09f, 0.09f, 0.09f }, WoodL, 5, 0.4f, 941, WoodL, WoodL);
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 4.5f, 8.3f }) b.Lathe(new(s * 2.35f, 7.1f, z), new Vector2[] { new(0.12f, 0f), new(0.08f, 0.08f), new(0.15f, 0.2f), new(0.13f, 0.32f), new(0f, 0.42f) }, C("#b98a44"), N(8, 5));
            foreach (float x in new[] { -1.05f, 1.05f })
            {
                b.Limb(new Vector3[] { new(x - 0.42f, 3f, 8.34f), new(x - 0.42f, 3.6f, 8.34f), new(x - 0.22f, 3.95f, 8.34f), new(x + 0.22f, 3.95f, 8.34f), new(x + 0.42f, 3.6f, 8.34f), new(x + 0.42f, 3f, 8.34f), new(x - 0.42f, 3f, 8.34f) }, Enumerable.Repeat(0.075f, 7).ToArray(), C("#b98a44"), 4, 0.4f, 942);
                b.Fan(C("#22333c"), Vector3.Back, new Vector3[] { new(x - 0.42f, 3f, 8.3f), new(x - 0.42f, 3.6f, 8.3f), new(x - 0.22f, 3.95f, 8.3f), new(x + 0.22f, 3.95f, 8.3f), new(x + 0.42f, 3.6f, 8.3f), new(x + 0.42f, 3f, 8.3f) });
                b.Limb(new Vector3(x, 3f, 8.33f), new Vector3(x, 3.95f, 8.33f), 0.03f, 0.03f, WoodL, 4, 0.4f, 943); b.Limb(new Vector3(x - 0.42f, 3.45f, 8.33f), new Vector3(x + 0.42f, 3.45f, 8.33f), 0.03f, 0.03f, WoodL, 4, 0.4f, 943);
            }
            for (int k = 0; k < 3; k++) Block(b, new(0, 0.7f + 1.25f * k, 8.75f + 0.05f * k), new(0.13f, 1.22f, 1f - 0.16f * k), Shade(Wood, 0.1f * (H(944, k) - 0.5f)), 945 + k, 0.03f);
            for (int k = 0; k < 2; k++) Block(b, new(0, 1.1f + 1.7f * k, 8.55f), new(0.2f, 0.12f, 1f), Iron.Lerp(Rust, 0.5f), 948 + k, 0.01f);
            Tube(b, Iron, 6, new Vector3[] { new(0, 7f, 8.3f), new(0, 7.5f, 8.45f), new(0, 7.75f, 8.7f) }, new[] { 0.045f, 0.04f, 0.035f });
            var lamp = new Vector3(0, 7.35f, 8.72f);
            b.Lathe(lamp, new Vector2[] { new(0f, -0.08f), new(0.16f, -0.06f), new(0.17f, 0f), new(0.13f, 0.02f), new(0f, 0.02f) }, Bronze, 8); b.Lathe(lamp, new Vector2[] { new(0f, 0.03f), new(0.14f, 0.04f), new(0.18f, 0.34f), new(0f, 0.36f) }, SeaMat.Lit(which == 0 ? C("#ffe0a0") : C("#8ff6ee")), 8);
            b.Lathe(lamp, new Vector2[] { new(0.21f, 0.34f), new(0.22f, 0.38f), new(0.1f, 0.5f), new(0.05f, 0.62f), new(0f, 0.66f) }, Bronze, 8);
            for (int k = 0; k < 4; k++) { var o = D(k * 1.571f + 0.785f); b.Limb(lamp + o * 0.15f, lamp + o * 0.2f + Up * 0.35f, 0.018f, 0.018f, Bronze, 4, 0.4f, 950); }
            // the yard hanging from the stump of the mast, rags of sail on it, what is left of the shrouds
            Vector3 y0 = new(-2.9f, 5.1f, -1.25f), y1 = new(2.3f, 6.35f, -1.15f);
            b.Limb(new[] { y0, y0.Lerp(y1, 0.5f), y1 }, new[] { 0.09f, 0.14f, 0.08f }, Wood, N(7, 5), 0.5f, 951, WoodL, WoodL);
            Rope(b, new(-0.12f, 6.9f, -0.95f), y0.Lerp(y1, 0.1f), 0.1f, 952); Rope(b, new(0.2f, 6.9f, -0.95f), y1, 0.05f, 953);
            foreach (int s in new[] { -1, 1 })
            {
                var top = new Vector3(s * 0.2f, 6.7f, -0.85f); int m = s < 0 ? 4 : 2; var foot = new Vector3[m];
                for (int k = 0; k < m; k++) { foot[k] = Hull(0.46f + 0.05f * k, 1f, s); Rope(b, top, foot[k], 0.08f, 954 + k + s * 7, 0.03f); }
                for (int k = 1; k < 11 && m > 1; k++) { float t = 0.16f + 0.08f * k; if (H(960 + s, k) < 0.18f) continue; b.Limb(top.Lerp(foot[0], t), top.Lerp(foot[m - 1], t), 0.016f, 0.016f, C("#8d7f5e"), 3, 0.6f, 961); }
            }
            Rope(b, new(0.1f, 6.85f, -0.9f), stem + new Vector3(0, 0.1f, 0.5f), 0.5f, 970);
            // the anchor by her bow, its chain over the rail
            Vector3 hawse = Hull(0.12f, 0.86f, -1), ground = new(hawse.X - 2.3f, 0f, hawse.Z - 0.6f);
            if (which == 0)
            {
                using (b.PushXf(new Transform3D(new Basis(Up, 0.7f) * new Basis(Vector3.Back, 0.5f), ground + new Vector3(0, 0.1f, 0)))) Anchor(b);
                Chain(b, new[] { hawse, hawse + new Vector3(-0.35f, -0.5f, -0.1f), new Vector3(hawse.X - 0.6f, 0.8f, hawse.Z - 0.2f), new Vector3(hawse.X - 0.9f, 0.35f, hawse.Z - 0.6f), ground + new Vector3(-0.7f, 1.6f, 0.65f) }, 0.12f, 971);
            }
            Chain(b, new[] { Hull(0.12f, 0.86f, 1), Hull(0.12f, 0.6f, 1) + new Vector3(0.12f, 0, 0), Hull(0.13f, 0.3f, 1) + new Vector3(0.3f, 0, 0) }, 0.12f, 972);
            b.Use(Leaves);
            // rags of sail
            Color sail = C("#cfc6a6");
            for (int k = 0; k < 5; k++)
            {
                float t0 = 0.08f + 0.17f * k, t1 = t0 + 0.155f, len = 1.2f + 2.1f * H(sd + 973, k); int n = N(7, 3), c = N(4, 2); var g = new Vector3[n + 1, c + 1];
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= c; j++)
                    {
                        float u = i / (float)n, v = j / (float)c, tear = 1f - 0.4f * H(sd + 974 + k, j), narrow = 0.5f + (v - 0.5f) * (1f - 0.45f * u * H(975, k));
                        g[i, j] = y0.Lerp(y1, Mathf.Lerp(t0, t1, narrow)) + new Vector3(0.05f * Mathf.Sin(u * 4f + k), -0.08f - len * u * tear, -0.16f - 0.4f * Mathf.Sin(u * 2.4f) - 0.1f * Mathf.Sin(v * 6f + k * 2f + u * 3f));
                    }
                b.Grid(g, sail, inside: (i, j) => g[i, j] + Vector3.Back, colorAt: (i, j) => sail.Darkened(0.12f * H(976 + k, i * 5 + j)).Lerp(Moss, 0.55f * i / n));
            }
            // what has grown on her
            foreach (int s in new[] { -1, 1 })
                for (int k = 0; k < N(13, 5); k++)
                {
                    float t = 0.06f + 0.9f * H(sd + 980 + s, k), u = 0.25f + 0.75f * H(sd + 982 + s, k); int i = (int)(t * 16f), q = (int)(u * 7f);
                    if (Gone(sd, i, q, s)) continue;
                    var p = Hull(t, u, s, -0.05f);
                    Plant(b, which == 0 ? new[] { Grown.Stag, Grown.Anemone, Grown.Brain, Grown.Tubes, Grown.Plates, Grown.Weed, Grown.Fan }[k % 7] : new[] { Grown.Soft, Grown.Tubes, Grown.Lantern, Grown.Fan, Grown.Anemone }[k % 5], p, new Vector3(s, u > 0.8f ? 1f : 0.35f, 0), 0.55f + 0.6f * H(984, k), 985 + k + s * 20);
                }
            Plant(b, which == 0 ? Grown.Kelp : Grown.Lantern, new(1.2f, 0.4f, 2.4f), Up, which == 0 ? 0.75f : 1.4f, 990); Plant(b, Grown.Stag, new(-1.5f, 6f, 5.2f), Up, 0.9f, 991); Plant(b, Grown.Plates, new(1.6f, 6f, 7.4f), Up, 0.9f, 992);
            for (int k = 0; k < N(9, 0); k++) { int s = k % 2 == 0 ? 1 : -1; float z = 4.8f + 0.4f * k; Hang(b, new(s * 2.42f, 5.9f, z), Vector3.Back, 0.8f + 1.1f * H(993, k), 0.13f, 994 + k); }
            for (int k = 0; k < N(4, 0); k++) Hang(b, y0.Lerp(y1, 0.05f + 0.28f * k), (y1 - y0).Normalized(), 0.9f + 0.9f * H(996, k), 0.12f, 997 + k);
        }

        // ---------------------------------------------------------------- the grotto's

        public static void GrottoDress(MeshBuilder b)
        {
            b.Use(Leaves);
            for (int k = 0; k < N(44, 14); k++)
            {
                float a = k * 2.39996f, y = k % 3 == 0 ? 0f : 1f + 7f * H(1201, k); bool inside = k % 4 == 1; float r = GrottoR * (inside ? 0.74f : 1.2f - 0.05f * y);
                if (OnWay(a, 0.36f) && y < 5.5f) continue;
                var o = D(a); var g = new[] { Grown.Fan, Grown.Lantern, Grown.Soft, Grown.Tubes, Grown.Anemone, Grown.Plates }[k % 6];
                if (y == 0f) Plant(b, k % 2 == 0 ? Grown.Lantern : g, o * GrottoR * (inside ? 0.6f : 1.32f), Up, 0.9f + 0.8f * H(1202, k), 1203 + k);
                else Plant(b, g, o * r + Up * y, inside ? -o : o + Up * 0.4f, 0.9f + 0.8f * H(1202, k), 1203 + k);
            }
            foreach (float w in Ways) for (int k = 0; k < N(5, 0); k++) { float a = w + (k - 2) * 0.13f; var o = D(a); Hang(b, o * (GrottoR + 0.6f) + Up * 5.1f, Up.Cross(o).Normalized(), 1f + 1.2f * H(1290, k + (int)(w * 9f)), 0.17f, 1291 + k); }
        }
    }
}
