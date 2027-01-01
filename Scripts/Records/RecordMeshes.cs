// What stands at the record keeper's (sketched in tools/blender_sketch/recordlook.py): the board with the names and times under its
// little roof of blue shingles, the lectern with the open book, a quill and an hourglass, and the pavilion where the steed waits; and
// a ring of the tour of the towns, a hoop of twisted gold with a star, laurel and ribbons. Each in a frame of its own: its
// middle on the ground, its front along -z (the ring: the middle of the hoop, one rides along z).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Records.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Records
{
    static class RecordMeshes
    {
        public static readonly Color Blue = Palette.Hex("#2f4fa8"), Deep = Palette.Hex("#22397c"), Canvas = Palette.Hex("#f7f0de"), Pale = Palette.Hex("#fff3d0"), Gilt = Palette.Hex("#e8b94c");
        static readonly Color Oak = Palette.Hex("#8a5a34"), Dark = Palette.Hex("#5f3d24"), Light = Palette.Hex("#b98350"), Paper = Palette.Hex("#f4e8c8"), Slate = Palette.Hex("#2f4640"), Hay = Palette.Hex("#dcb85c");
        static readonly Vector3 Z = Vector3.Back;

        /// <summary>The slate one writes on: its middle, half its width and height; it lies so far before the board's middle.</summary>
        public static readonly Vector3 SlateAt = new(0f, 1.5f, -0.05f);
        public const float SlateHalfW = 1.02f, SlateHalfH = 0.72f, TitleY = 2.36f, TitleZ = -0.118f;
        /// <summary>Half the pavilion's width and depth (its posts), its eaves.</summary>
        public const float TentW = 1.42f, TentD = 1.55f, TentEave = 3.1f, TentTop = 4.55f;
        /// <summary>The lantern under its roof (its glass).</summary>
        public static readonly Vector3 LanternAt = new(-1.08f, 2.62f, -1.18f);
        /// <summary>Where the lectern stands, in the place's frame (RecordSpot).</summary>
        public static readonly World.P2 Lectern = new(-1.45f, -0.35f);

        /// <summary>What one bumps into: the board, the pavilion (where, how large, each in its own frame).</summary>
        public static readonly (Vector3 At, Vector3 Size)[] BoardSolid = { (new(0f, 1.5f, 0f), new(2.6f, 3f, 0.22f)) };
        public static readonly (Vector3 At, Vector3 Size)[] TentSolid =
        {
            (new(-TentW, 1.6f, -TentD), new(0.18f, 3.2f, 0.18f)), (new(TentW, 1.6f, -TentD), new(0.18f, 3.2f, 0.18f)), (new(-TentW, 1.6f, TentD), new(0.18f, 3.2f, 0.18f)), (new(TentW, 1.6f, TentD), new(0.18f, 3.2f, 0.18f)),
            (new(0f, 0.5f, TentD - 0.3f), new(1.76f, 1f, 0.5f)), (new(0f, 1.6f, TentD), new(2.7f, 3.1f, 0.08f)),
        };

        /// <summary>A turned post, white with a blue ribbon wound round it, on a gilt foot, a gilt ball on it.</summary>
        static void Post(MeshBuilder b, float x, float z, float h, float r)
        {
            int seg = N(14, 7);
            using (b.Of(Finish.Metal))
            {
                Turn(b, V(x, 0, z), Gilt, seg, r * 1.9f, -0.35f, r * 1.9f, 0.08f, r * 1.35f, 0.14f, r * 1.5f, 0.19f, r * 0.9f, 0.25f);
                Turn(b, V(x, 0, z), Gilt, seg, r * 0.9f, h - 0.16f, r * 1.5f, h - 0.1f, r * 1.5f, h - 0.05f, r * 0.9f, h, 0f, h);
            }
            using (b.Of(Finish.Wood)) Turn(b, V(x, 0, z), Canvas, seg, r, 0.2f, r * 0.92f, h - 0.12f);
            if (!Rich) return;
            const int n = 40;
            var p = new Vector3[n + 1]; var up = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float a = Mathf.Tau * i / n * 4f; up[i] = D(a); p[i] = V(x, 0.28f + (h - 0.48f) * i / n, z) + up[i] * r; }
            using (b.Of(Finish.Cloth)) b.Sweep(p, Same(0.05f, n + 1), Same(0.012f, n + 1), Blue, 6, up);
        }

        static void Star(MeshBuilder b, Vector3 p, Vector3 n, float r, Color c, int k = 5, float th = 0.02f)
        {
            var u = (Mathf.Abs(n.Y) < 0.9f ? Vector3.Up : Vector3.Back).Cross(n).Normalized(); var v = n.Cross(u);
            Vector3 At(int i) { float a = i * Mathf.Pi / k; return p + (u * Mathf.Sin(a) + v * Mathf.Cos(a)) * ((i & 1) == 0 ? r : r * 0.45f); }
            using var _ = b.Of(Finish.Metal);
            for (int i = 0; i < 2 * k; i++)
            {
                Vector3 q0 = At(i), q1 = At((i + 1) % (2 * k));
                foreach (int s in Sides) { var t = p + n * (th * s); b.Triangle(t, q0, q1, c, FaceTo(t, q0, q1, n * s)); }
            }
        }

        // ---------------------------------------------------------------- the pavilion

        /// <summary>A point of the canopy: t up it (0 its eaves, 1 its top), a round it.</summary>
        static Vector3 Roof(float t, float a)
        {
            float x = Mathf.Cos(a), z = Mathf.Sin(a), square = 1f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), e = Mathf.Clamp(t, 0f, 1f), w = Mathf.Lerp(Mathf.Pow(1f - e, 1.45f), 1f - e, 0.25f);
            float s = Mathf.Lerp(square, 1f, Mathf.Pow(e * e * (3f - 2f * e), 0.8f));
            return V(x * s * (TentW + 0.16f) * w, TentEave + (TentTop - TentEave) * t + 0.02f, z * s * (TentD + 0.16f) * w);
        }

        public static MeshBuilder Tent()
        {
            var b = new MeshBuilder();
            foreach (int x in Sides) foreach (int z in Sides) Post(b, x * TentW, z * TentD, TentEave + 0.06f, 0.075f);
            // the canopy: a swept cloth of eight stripes a side, a gilt hem; seen from below too
            int n = 64, rows = N(11, 6);
            using (b.Of(Finish.Cloth))
            {
                var g = new Vector3[rows, n];
                for (int i = 0; i < rows; i++) for (int j = 0; j < n; j++) g[i, j] = Roof(0.97f * i / (rows - 1f), Mathf.Tau * (j + 0.5f) / n);
                Color Stripe(int j) => (j / 4 & 1) == 0 ? Blue : Canvas;
                b.Grid(g, Blue, true, (i, j) => Stripe(j), (i, j) => V(0, 1.5f, 0), true, (i, j) => Stripe(j).Darkened(0.12f));
                // the valance: dags all round, each edged with gold
                for (int j = 0; j < n / 2; j++)
                {
                    Vector3 p = Roof(0f, Mathf.Tau * (j * 2 + 0.5f) / n), q = Roof(0f, Mathf.Tau * (j * 2 + 2.5f) / n), m = (p + q) / 2f, dn = Vector3.Down, o = (q - p).Cross(dn).Normalized();
                    if (o.Dot(m) < 0f) o = -o;
                    if ((q - p).Length() < 0.02f) continue;
                    var c = (j & 1) == 0 ? Canvas : Blue;
                    b.Fan(Gilt, o, [p, q, q + dn * 0.16f, m + dn * 0.31f, p + dn * 0.16f]);
                    b.Fan(c.Darkened(0.15f), -o, [p, q, q + dn * 0.16f, m + dn * 0.31f, p + dn * 0.16f]);
                    Vector3 In(Vector3 x) => m + (x - m) * 0.8f + o * 0.008f;
                    if (Rich) b.Fan(c, o, [In(p), In(q), In(q) + dn * 0.14f, m + dn * 0.26f + o * 0.008f, In(p) + dn * 0.14f]);
                }
            }
            using (b.Of(Finish.Metal))
            {
                var hem = new Vector3[n + 1];
                for (int j = 0; j <= n; j++) hem[j] = Roof(0f, Mathf.Tau * (j + 0.5f) / n);
                b.Sweep(hem, Same(0.035f, n + 1), Same(0.035f, n + 1), Gilt, N(6, 4), roundCaps: false);
                // its crown: a gilt cup, a ball, the pennant's staff
                Turn(b, V(0, TentTop - 0.12f, 0), Gilt, N(14, 7), 0f, 0f, 0.13f, 0f, 0.17f, 0.1f, 0.1f, 0.15f, 0.05f, 0.24f, 0.03f, 0.5f, 0.09f, 0.58f, 0.1f, 0.66f, 0.05f, 0.74f, 0.018f, 0.8f, 0.012f, 1.5f, 0f, 1.52f);
                for (int k = 0; k < N(6, 0); k++)
                {
                    var d = D(Mathf.Tau * k / 6f);
                    b.Sweep(new[] { d * 0.16f + Y * (TentTop - 0.02f), d * 0.2f + Y * (TentTop + 0.06f), d * 0.18f + Y * (TentTop + 0.15f) }, new[] { 0.03f, 0.03f, 0f }, new[] { 0.02f, 0.02f, 0f }, Gilt, 6);
                }
            }
            b.HangingLantern(LanternAt + Y * 0.5f, 0.2f);
            // at the back: a hanging cloth with a gilt horseshoe and two stars
            int cu = N(15, 7), cv = N(9, 4);
            var h = new Vector3[cu, cv];
            for (int i = 0; i < cu; i++) for (int j = 0; j < cv; j++) h[i, j] = V(Mathf.Lerp(-TentW + 0.08f, TentW - 0.08f, i / (cu - 1f)), Mathf.Lerp(TentEave - 0.12f, 0.55f, j / (cv - 1f)), TentD - 0.03f + 0.045f * Mathf.Sin(i * 1.7f) * j / (cv - 1f));
            using (b.Of(Finish.Cloth)) b.Grid(h, Blue, false, (i, j) => i == 0 || i == cu - 1 || j == 0 || j == cv - 1 ? Gilt : (i & 1) == 1 ? Deep : Blue, (i, j) => h[i, j] + Z * 0.1f, true);
            using (b.Of(Finish.Metal))
            {
                int m = N(17, 9);
                var shoe = new Vector3[m]; var w = new float[m];
                for (int i = 0; i < m; i++) { float f = i / (m - 1f), a = Mathf.Lerp(-2.5f, 2.5f, f); shoe[i] = V(Mathf.Sin(a) * 0.34f, 2.05f + Mathf.Cos(a) * 0.4f, TentD - 0.13f); w[i] = 0.075f + 0.02f * Mathf.Sin(Mathf.Pi * f); }
                b.Sweep(shoe, w, Same(0.025f, m), Gilt, N(8, 5), new[] { -Z });
                if (Rich) for (int i = 2; i < m - 1; i += 2) b.Sphere(shoe[i] - Z * 0.026f, 0.014f, Dark, 4, 6);
            }
            foreach (int s in Sides) Star(b, V(s * 0.8f, 2.05f, TentD - 0.12f), -Z, 0.16f, Gilt);
            // a manger with hay and carrots
            using (b.Of(Finish.Wood))
            {
                b.RoundBox(V(0, 0.62f, TentD - 0.3f), V(1.7f, 0.07f, 0.46f), 0.02f, Oak, 1);
                foreach (int s in Sides) { b.Beam(V(s * 0.78f, -0.2f, TentD - 0.16f), V(s * 0.78f, 0.62f, TentD - 0.16f), 0.09f, 0.09f, Oak); b.Beam(V(s * 0.78f, -0.2f, TentD - 0.46f), V(s * 0.78f, 0.62f, TentD - 0.4f), 0.08f, 0.08f, Oak); }
                b.RoundBox(V(0, 0.75f, TentD - 0.52f), V(1.74f, 0.26f, 0.045f), 0.012f, Light, 1); b.RoundBox(V(0, 0.79f, TentD - 0.08f), V(1.74f, 0.34f, 0.045f), 0.012f, Light, 1);
                foreach (float x in new[] { -0.86f, 0.86f, 0.1f }) b.RoundBox(V(x, 0.76f, TentD - 0.3f), V(0.045f, 0.29f, 0.45f), 0.012f, Light.Darkened(0.08f), 1);
            }
            using (b.Of(Finish.Straw))
            {
                b.RoundBox(V(-0.38f, 0.72f, TentD - 0.3f), V(0.88f, 0.16f, 0.36f), 0.06f, Hay.Darkened(0.1f), 1);
                for (int k = 0; k < N(44, 8); k++)
                {
                    float a = H(k, 1) * Mathf.Tau, x = Mathf.Lerp(-0.78f, 0.02f, H(k, 2)), z = Mathf.Lerp(TentD - 0.44f, TentD - 0.16f, H(k, 3));
                    b.Beam(V(x, 0.76f, z), V(x + Mathf.Cos(a) * 0.17f, 0.93f + 0.12f * H(k, 4), z + Mathf.Sin(a) * 0.12f), 0.013f, 0.009f, Vary(Hay, k, 5, 0.3f));
                }
                // straw to stand on
                for (int k = 0; k < N(80, 14); k++)
                {
                    float a = H(k, 11) * Mathf.Tau, r = Mathf.Sqrt(H(k, 12)), x = r * Mathf.Cos(a) * 1.2f, z = r * Mathf.Sin(a) * 1.35f - 0.05f;
                    b.Beam(V(x, 0.018f, z), V(x + Mathf.Cos(a * 3f) * 0.2f, 0.04f + 0.02f * H(k, 14), z + Mathf.Sin(a * 3f) * 0.2f), 0.016f, 0.01f, Vary(Hay.Lightened(0.08f), k, 13, 0.3f));
                }
            }
            if (Rich) for (int k = 0; k < 4; k++) Carrot(b, V(0.27f + 0.14f * k, 0.85f, TentD - 0.45f), V(-0.15f, -0.16f, 1f).Normalized(), 0.2f, k);
            return b;
        }

        /// <summary>The pennant at the pavilion's top, blown out along +x (it turns with the wind: a mesh of its own).</summary>
        public static MeshBuilder Pennant()
        {
            var b = new MeshBuilder();
            int n = N(11, 6);
            var g = new Vector3[n, 3];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < 3; j++) { float x = i / (n - 1f); g[i, j] = V(x + 0.012f, -(j * 0.5f) * (0.32f - 0.3f * x) - 0.1f * x, 0.07f * Mathf.Sin(x * 7f) * x); }
            using (b.Of(Finish.Cloth)) b.Grid(g, Blue, false, (i, j) => j == 1 ? Blue : Gilt, (i, j) => g[i, j] + Z, true, (i, j) => j == 1 ? Blue : Gilt);
            return b;
        }
        public static readonly Vector3 PennantAt = new(0f, TentTop + 1.33f, 0f);

        // ---------------------------------------------------------------- the board and the lectern

        public static MeshBuilder Board()
        {
            var b = new MeshBuilder();
            foreach (int s in Sides) Post(b, s * 1.24f, 0f, 2.62f, 0.06f);
            using (b.Of(Finish.Wood))
            {
                b.RoundBox(V(0, 1.55f, 0.02f), V(2.26f, 1.71f, 0.07f), 0.02f, Dark, 1);
                foreach (int s in Sides) b.RoundBox(V(s * 1.09f, 1.55f, -0.035f), V(0.12f, 1.74f, 0.08f), 0.02f, Oak, N(2, 1));
                foreach (float y in new[] { 0.7f, TitleY }) b.RoundBox(V(0, y, -0.042f), V(2.32f, 0.13f, 0.09f), 0.02f, Oak, N(2, 1));
                b.RoundBox(V(0, TitleY, -0.1f), V(1.86f, 0.24f, 0.03f), 0.012f, Blue, 1);
                b.RoundBox(V(0, 0.62f, -0.1f), V(1.5f, 0.035f, 0.13f), 0.01f, Light, 1);
                b.Beam(V(-1.24f, 2.6f, 0), V(1.24f, 2.6f, 0), 0.1f, 0.12f, Oak);
            }
            using (b.Of(Finish.Stone)) b.RoundBox(V(0, SlateAt.Y, -0.02f), V(2.08f, 1.46f, 0.05f), 0.008f, Slate, 1);
            using (b.Of(Finish.Metal)) foreach (int s in Sides) b.RoundBox(V(s * 0.94f, TitleY, -0.1f), V(0.05f, 0.28f, 0.05f), 0.015f, Gilt, 1);
            foreach (int s in Sides) foreach (float y in new[] { 0.7f, TitleY }) Rosette(b, V(s * 1.09f, y, -0.09f), X, -Z, 0.05f, Gilt, Dark);
            b.Cylinder(V(0.4f, 0.65f, -0.1f), V(0.52f, 0.65f, -0.12f), 0.012f, 0.012f, Linen, N(6, 4)); b.RoundBox(V(-0.4f, 0.665f, -0.1f), V(0.16f, 0.05f, 0.07f), 0.015f, Palette.Hex("#c9543e"), 1);
            // the roof: swept like a ship, shingled, a gilt ridge with a ball at either end, on brackets
            float Lift(float x) => 0.1f * x * x / 2.25f;
            using (b.Of(Finish.Wood))
            {
                int across = N(11, 5);
                foreach (int s in Sides)
                {
                    for (int r = 0; r < 4; r++)
                        for (int k = 0; k < across; k++)
                        {
                            float x = Mathf.Lerp(-1.5f, 1.5f, (k + 0.5f * (r & 1)) / (across - 0.5f)), q = 0.44f - 0.1f * r;
                            using (b.PushXf(new Transform3D(new Basis(X, s * 0.66f), V(x, 2.6f + Lift(x) + 0.36f * (1f - q / 0.46f), s * q))))
                                b.RoundBox(Vector3.Zero, V(3f / across - 0.004f, 0.035f, 0.19f), 0.01f, Vary(Blue, k + 20 * r, 7 + s, 0.22f), 1);
                        }
                    b.Beam(V(s * 1.3f, 2.56f, -0.44f), V(s * 1.3f, 2.56f, 0.44f), 0.07f, 0.07f, Oak);
                    b.Beam(V(s * 1.3f, 2.56f, 0), V(s * 1.3f, 2.96f, 0), 0.075f, 0.055f, Oak);
                    foreach (int q in Sides) b.Beam(V(s * 1.3f, 2.6f, q * 0.41f), V(s * 1.3f, 2.93f, 0), 0.055f, 0.045f, Oak);
                }
            }
            using (b.Of(Finish.Metal))
            {
                var ridge = new Vector3[11];
                for (int i = 0; i < 11; i++) { float x = Mathf.Lerp(-1.55f, 1.55f, i / 10f); ridge[i] = V(x, 2.97f + Lift(x), 0); }
                b.Sweep(ridge, Same(0.05f, 11), Same(0.04f, 11), Gilt, N(8, 5));
                foreach (int s in Sides) b.Sphere(V(s * 1.58f, 3.08f, 0), 0.075f, Gilt, N(8, 5), N(12, 7));
            }
            return b;
        }

        /// <summary>The lectern, its slope toward +z where the keeper stands; the book, the quill, the hourglass.</summary>
        public static MeshBuilder Desk()
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood))
            {
                Turn(b, Vector3.Zero, Oak, N(14, 8), 0.26f, -0.1f, 0.26f, 0.05f, 0.2f, 0.09f, 0.08f, 0.16f, 0.065f, 0.4f, 0.095f, 0.5f, 0.06f, 0.62f, 0.07f, 0.92f, 0.12f, 1f, 0f, 1f);
                for (int k = 0; k < 4; k++) { var d = D(Mathf.Tau * (k + 0.5f) / 4f); b.Sweep(new[] { d * 0.1f + Y * 0.2f, d * 0.22f + Y * 0.12f, d * 0.32f + Y * 0.03f }, new[] { 0.045f, 0.04f, 0.05f }, new[] { 0.045f, 0.035f, 0.025f }, Dark, N(7, 4)); }
                b.Beam(V(0.3f, 1f, -0.05f), V(0.56f, 1.02f, -0.05f), 0.06f, 0.035f, Oak);
            }
            using (b.PushXf(new Transform3D(new Basis(X, 0.36f), V(0, 1.06f, 0))))
            {
                using (b.Of(Finish.Wood)) { b.RoundBox(Vector3.Zero, V(0.78f, 0.05f, 0.56f), 0.015f, Oak, 1); b.RoundBox(V(0, 0.03f, 0.27f), V(0.78f, 0.07f, 0.035f), 0.012f, Light, 1); }
                using (b.Of(Finish.Leather)) b.RoundBox(V(0, 0.035f, 0), V(0.62f, 0.022f, 0.44f), 0.008f, Palette.Hex("#8c2f3a"), 1);
                float Page(float f) => 0.05f + 0.035f * Mathf.Sin(Mathf.Pi * Mathf.Pow(f, 0.6f)) * (1f - 0.4f * f);
                foreach (int s in Sides)
                {
                    int m = N(9, 5);
                    var g = new Vector3[m, 2];
                    for (int i = 0; i < m; i++) for (int j = 0; j < 2; j++) g[i, j] = V(s * (0.012f + 0.28f * i / (m - 1f)), Page(i / (m - 1f)), j == 0 ? -0.2f : 0.2f);
                    b.Grid(g, Paper, false, null, (i, j) => g[i, j] - Y);
                    for (int k = 0; k < N(7, 0); k++) b.RoundBox(V(s * 0.1f, 0.0845f, -0.155f + 0.048f * k), V(0.11f - 0.03f * H(k, 30 + s), 0.004f, 0.008f), 0.001f, Palette.Hex("#6a5a4a"), 1);
                }
                using (b.Of(Finish.Cloth)) b.Sweep(new[] { V(0, 0.062f, -0.22f), V(0.005f, 0.066f, 0), V(0.01f, 0.062f, 0.2f), V(0.02f, 0f, 0.31f), V(0.03f, -0.12f, 0.33f) }, Same(0.014f, 5), Same(0.003f, 5), Blue, 5, new[] { Y });
            }
            var glass = V(0.52f, 0, -0.05f);
            using (b.Of(Finish.Metal))
            {
                Turn(b, glass, Gilt, N(12, 7), 0f, 1.035f, 0.07f, 1.035f, 0.07f, 1.06f, 0f, 1.06f); Turn(b, glass, Gilt, N(12, 7), 0f, 1.268f, 0.062f, 1.268f, 0.062f, 1.288f, 0f, 1.288f);
                for (int k = 0; k < 3; k++) { var d = D(Mathf.Tau * k / 3f) * 0.055f; b.Cylinder(glass + d + Y * 1.05f, glass + d + Y * 1.28f, 0.006f, 0.006f, Gilt, N(5, 3)); }
            }
            using (b.Of(Finish.Wet)) Turn(b, glass, Palette.Hex("#dff0f2"), N(12, 7), 0f, 1.06f, 0.047f, 1.075f, 0.05f, 1.115f, 0.008f, 1.165f, 0.05f, 1.215f, 0.047f, 1.255f, 0f, 1.268f);
            Turn(b, glass, Palette.Hex("#e8c870"), N(10, 6), 0.0485f, 1.076f, 0.0515f, 1.1f, 0.05f, 1.118f, 0f, 1.12f);
            Turn(b, V(-0.33f, 1.1f, -0.17f), Deep, N(10, 6), 0f, 0f, 0.045f, 0f, 0.05f, 0.04f, 0.025f, 0.07f, 0.03f, 0.08f, 0f, 0.075f);
            b.Sweep(new[] { V(-0.33f, 1.15f, -0.17f), V(-0.37f, 1.33f, -0.2f), V(-0.45f, 1.5f, -0.2f), V(-0.55f, 1.6f, -0.19f) }, new[] { 0.006f, 0.035f, 0.045f, 0f }, new[] { 0.004f, 0.006f, 0.006f, 0f }, Linen, N(6, 4));
            return b;
        }

        // ---------------------------------------------------------------- the ring

        /// <summary>The ring is made this large (inside) and scaled to the road it stands on.</summary>
        public const float RingR = 2.6f;

        public static MeshBuilder Ring()
        {
            var b = new MeshBuilder();
            const float R = RingR;
            static Vector3 P(float a, float r) => V(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0);
            using (b.Of(Finish.Metal))
            {
                int n = N(72, 36);
                var p = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) p[i] = P(Mathf.Tau * i / n, R + 0.09f);
                b.Sweep(p, Same(0.085f, n + 1), Same(0.085f, n + 1), Gilt, N(10, 6), new[] { Z }, roundCaps: false);
                if (Rich)
                    foreach (int s in Sides)
                    {
                        var q = new Vector3[145];
                        for (int i = 0; i <= 144; i++) { float a = Mathf.Tau * i / 144f, t = a * 18f + (s < 0 ? 0f : Mathf.Pi); q[i] = P(a, R + 0.09f + 0.095f * Mathf.Cos(t)) + Z * (0.095f * Mathf.Sin(t)); }
                        b.Sweep(q, Same(0.036f, 145), Same(0.036f, 145), s < 0 ? Pale : Gilt, 6, roundCaps: false);
                    }
            }
            float top = R + 0.44f;
            Star(b, V(0, top, 0), Z, 0.36f, Gilt, 5, 0.09f); Star(b, V(0, top, 0), Z, 0.2f, Pale, 5, 0.115f);
            foreach (int s in Sides)
            {
                for (int k = 0; k < N(15, 8); k++)
                {
                    float a = s * (0.16f + 0.93f * k / N(15, 8)); var c = P(a, R + 0.22f); var t = (P(a + s * 0.02f, R) - P(a, R)).Normalized(); var o = c.Normalized();
                    foreach (int q in Sides) { var d = (t + o * (0.55f + 0.2f * q) + Z * (0.45f * q)).Normalized(); b.Sweep(new[] { c, c + d * 0.13f, c + d * 0.27f }, new[] { 0.01f, 0.055f, 0f }, new[] { 0.008f, 0.018f, 0f }, Vary(Palette.Hex("#7fae5a"), k, 60 + q, 0.3f), N(6, 4)); }
                    if (k % 4 == 2) foreach (int q in Sides) b.Sphere(c + o * 0.07f + Z * (0.06f * q), 0.032f, Palette.Hex("#d8455a"), N(5, 4), N(8, 5));
                }
                // a blue ribbon tied where the laurel ends, its ends hanging
                using (b.Of(Finish.Cloth))
                {
                    var c = P(s * 1.14f, R + 0.12f);
                    b.Sphere(c, 0.13f, Blue, N(7, 5), N(10, 6));
                    foreach (int q in Sides) b.Sweep(new[] { c, c + V(s * 0.22f, 0.16f * q + 0.05f, 0.05f), c + V(s * 0.42f, 0.2f * q - 0.02f, 0f), c + V(s * 0.24f, 0.05f * q - 0.04f, -0.05f), c }, new[] { 0.03f, 0.11f, 0.12f, 0.06f, 0.02f }, Same(0.02f, 5), Blue, N(6, 4), new[] { Z });
                    for (int q = 0; q < 2; q++) b.Sweep(new[] { c, c + V(s * (0.1f + 0.08f * q), -0.35f, 0.1f), c + V(s * (0.22f + 0.14f * q), -0.72f, -0.05f + 0.1f * q), c + V(s * (0.2f + 0.25f * q), -1.12f, 0.12f) }, new[] { 0.05f, 0.075f, 0.08f, 0.09f }, Same(0.008f, 4), q == 1 ? Blue : Gilt, 5, new[] { Z });
                }
                for (int k = 0; k < N(6, 0); k++) foreach (int q in Sides) Star(b, P(s * (1.42f + 0.2f * k), R + 0.09f) + Z * (0.135f * q), Z * q, 0.07f, Pale, 4, 0.02f);
            }
            return b;
        }
    }
}
