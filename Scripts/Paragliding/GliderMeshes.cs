// The glider (sketched in tools/blender_sketch/paraglider.py, dressed in shorelook.py): a medieval hang glider made to
// look like a bird. A canvas sail, billowing between its battens, rows of painted canvas feathers sewn on it that hang past
// its trailing edge, a carved bird's head at the nose, streamers at the tips; on wooden poles lashed together with rope (a keel, two leading edges, a crossbar), a
// triangle of poles under it with the bar the pilot holds, bound in leather, and two little spoked wheels to land on, thin cords bracing it,
// and the leather straps the pilot hangs in (Harness: its own mesh, it goes with the pilot's hips). Its own frame: x to
// the right, y up, -z the way one flies; the origin is at the pilot's chest (ChestY over the rig's feet). The sail comes
// in a few dyes (Palettes), one per pilot by their name, so every game paints a player's glider the same.
using System;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Paragliding
{
    public static class GliderMeshes
    {
        /// <summary>How high over the rig's feet the glider's origin is (the pilot's chest).</summary>
        public const float ChestY = 0.74f;
        /// <summary>The bar the pilot holds, in the glider's frame: its height, how far in front, half its width.</summary>
        public const float BarY = -0.04f, BarZ = -0.24f, BarX = 0.3f;

        const float KeelY = 1.3f, Cross = 0.48f, ApexZ = -0.32f, Billow = 0.16f;
        const float Pole = 0.045f, Thin = 0.032f, WheelR = 0.1f;
        static readonly Vector3 Nose = new(0, KeelY + 0.02f, -1.35f), Tail = new(0, KeelY, 1.1f), TipR = new(2.2f, KeelY + 0.14f, 0.55f);

        /// <summary>Each sail's canvas and the band dyed along its leading edges.</summary>
        public static readonly Color[][] Palettes =
        {
            new[] { Palette.Hex("#efe3c8"), Palette.Hex("#c8473a") },   // cream, madder red
            new[] { Palette.Hex("#efe3c8"), Palette.Hex("#3d6fa8") },   // cream, woad blue
            new[] { Palette.Hex("#e9d9a8"), Palette.Hex("#5c8a3f") },   // ochre, green
            new[] { Palette.Hex("#f1e8d6"), Palette.Hex("#7a4f9a") },   // linen, purple
            new[] { Palette.Hex("#e7cfa0"), Palette.Hex("#b8742e") },   // straw, rust
        };
        static readonly Color Wood = Palette.Hex("#b5653b"), WoodDark = Palette.Hex("#8a4526"), Rope = Palette.Hex("#dccfa6"), RopeDark = Palette.Hex("#9c8a62");
        static readonly Color Cord = Palette.Hex("#8e8a86"), WheelC = Palette.Hex("#d9a46a"), WheelDark = Palette.Hex("#a8703f");
        static readonly Color Leather = Palette.Hex("#6e4529"), LeatherDark = Palette.Hex("#4f3020"), Brass = Palette.Hex("#e2b33c"), Gilt = Palette.Hex("#e3b54e");

        /// <summary>The racing wings of the contest (Soaring/): the one lent to whoever flies, and Falka's own. Coloured all over, so each is known from afar.</summary>
        static readonly Color[][] Racers =
        {
            new[] { Palette.Hex("#3f9db0"), Palette.Hex("#f4eedd") },   // teal, chalk
            new[] { Palette.Hex("#c8473a"), Palette.Hex("#31405e") },   // madder, ink
        };
        static readonly Baked[] racing = new Baked[Racers.Length];
        /// <summary>Racing wing i (0: lent, 1: Falka's), being built off the main thread from the first time it is asked for.</summary>
        public static Baked Racing(int i) => racing[i] ??= new Baked(() => Build(Racers[i])).Start();

        static readonly Mesh[] wings = new Mesh[Palettes.Length];
        static Mesh harness;

        /// <summary>The glider (sail and frame) in the dyes of palette i.</summary>
        public static Mesh Wing(int i) => wings[i] ??= Build(Palettes[i]).ToMesh();
        public static Mesh Harness => harness ??= BuildHarness();

        /// <summary>Whose glider has which dyes: by the name, so every game agrees.</summary>
        public static int PaletteOf(string name)
        {
            uint h = 2166136261;
            foreach (char c in name ?? "") h = (h ^ c) * 16777619;
            return (int)(h % (uint)Palettes.Length);
        }

        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static Vector3 Mirror(Vector3 p) => new(-p.X, p.Y, p.Z);

        // ---- the sail

        /// <summary>The sail at s (-1 the left tip .. 1 the right) and u (0 the leading edge .. 1 the trailing edge).</summary>
        static Vector3 SailPoint(float s, float u)
        {
            var tip = s >= 0 ? TipR : Mirror(TipR);
            float a = Mathf.Abs(s);
            var le = Nose.Lerp(tip, a);
            // the trailing edge curves in from the tip to the keel's tail, a little hollow between
            var te = Tail.Lerp(tip, a) + new Vector3(0, 0, -0.32f * Mathf.Sin(Mathf.Pi * a));
            var p = le.Lerp(te, u);
            p.Y += Billow * Mathf.Sin(Mathf.Pi * u) * Mathf.Pow(1 - a * a, 0.7f) * (0.35f + 0.65f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, a * 1.6f + 0.2f)));
            return p;
        }

        /// <summary>Both sides of a sheet of canvas: the top as given, the underside darker, a hair apart.</summary>
        static void Sheet(MeshBuilder b, Vector3[,] g, Color col, Func<int, int, Color> colorAt = null)
        {
            Color C(int i, int j) => colorAt?.Invoke(i, j) ?? col;
            b.Grid(g, col, colorAt: colorAt, inside: (i, j) => g[i, j] - Vector3.Up, doubleSided: true, backColorAt: (i, j) => C(i, j).Darkened(0.16f));
        }

        static void Sail(MeshBuilder b, Color[] pal)
        {
            using var _ = b.Of(Finish.Cloth);
            int ns = N(32, 14); Color cream = pal[0], dye = pal[1];
            // the canvas, a little taut over its battens: a gilt hem, a dyed band along the leading edges, the plain rest
            Vector3 At(int i, float u) { float s = -1f + 2f * i / ns; return SailPoint(s, u) + Vector3.Up * (Rich ? 0.018f * Mathf.Abs(Mathf.Sin(Mathf.Pi * i / 4f)) * Mathf.Sin(Mathf.Pi * u) : 0f); }
            foreach (var (u0, u1, nu, col) in new[] { (0f, 0.045f, 1, Gilt), (0.045f, 0.26f, N(2, 1), dye), (0.26f, 1f, N(5, 2), cream) })
            {
                var g = new Vector3[nu + 1, ns + 1];
                for (int j = 0; j <= nu; j++) for (int i = 0; i <= ns; i++) g[j, i] = At(i, Mathf.Lerp(u0, u1, j / (float)nu));
                Sheet(b, g, col, (j, i) => Shade(col, (H(i / 4 * 7, 31) - 0.5f) * 0.07f));
            }
            // the feathers, row over row from the back
            if (Rich)
            {
                Row(b, 0.8f, 0.36f, 25, 0.030f, cream, dye);
                Row(b, 0.6f, 0.32f, 22, 0.042f, cream.Lightened(0.15f), cream.Lerp(dye, 0.55f));
                Row(b, 0.41f, 0.3f, 19, 0.054f, cream, Gilt);
                Row(b, 0.22f, 0.28f, 16, 0.066f, dye, dye.Lightened(0.25f));
            }
            else Row(b, 0.86f, 0.3f, 15, 0.02f, cream, dye);
            // the tips: four long feathers and a streamer each
            foreach (int s in Sides)
            {
                var tip = SailPoint(s * 0.985f, 0.4f) + Vector3.Up * 0.02f;
                for (int k = 0; k < N(4, 2); k++)
                {
                    var d = new Vector3(s * (0.9f - 0.2f * k), 0.02f * k, 0.3f + 0.28f * k).Normalized(); var q = tip - d * 0.06f; float ln = 0.5f - 0.04f * k;
                    b.Sweep(new[] { q, q + d * ln * 0.36f, q + d * ln * 0.72f, q + d * ln }, new[] { 0.03f, 0.055f, 0.046f, 0.004f }, Same(0.005f, 4), k switch { 0 => dye, 1 => cream, 2 => dye, _ => Gilt }, 4, new[] { Vector3.Up }, roundCaps: false);
                }
                if (!Rich) continue;
                for (int l = 0; l < 2; l++)
                {
                    var g = new Vector3[2, 10];
                    for (int i = 0; i < 10; i++)
                    {
                        var p = tip + new Vector3(s * (0.03f - 0.07f * l + 0.02f * Mathf.Sin(i * 1.1f + l)), -0.03f - 0.022f * i + 0.035f * Mathf.Sin(i * 1.3f + l * 2f), 0.1f + (0.13f - 0.03f * l) * i);
                        float w = 0.026f * (1f - 0.5f * i / 9f); g[0, i] = p - Vector3.Right * w; g[1, i] = p + Vector3.Right * w;
                    }
                    Sheet(b, g, l == 0 ? dye : Gilt);
                }
            }
        }

        /// <summary>A row of n canvas feathers sewn on along the sail at u, `len` long, lift over it, their ends dipped in dye.</summary>
        static void Row(MeshBuilder b, float u, float len, int n, float lift, Color col, Color dip)
        {
            float[] ws = { 0.7f, 0.92f, 1f, 0.96f, 0.72f, 0.1f };
            const int m = 5;
            for (int i = 0; i < n; i++)
            {
                float s = -0.94f + 1.88f * i / (n - 1), a = Mathf.Abs(s), ln = len * (1f - 0.45f * a * a * a), w = 4.4f / n * 0.62f;
                var p = SailPoint(s, u) + Vector3.Up * (lift + 0.005f * (i & 1));
                var back = SailPoint(s, Mathf.Min(1f, u + 0.12f)) - SailPoint(s, u);
                back = new Vector3(s * 0.18f, back.Y / Mathf.Max(0.02f, back.Z) * 0.8f, 1f).Normalized();
                var sd = back.Cross(Vector3.Up).Normalized();
                var g = new Vector3[m + 1, 3];
                for (int k = 0; k <= m; k++)
                {
                    float t = k / (float)m; var q = p + back * (ln * t) - Vector3.Up * (0.045f * t * t);
                    g[k, 0] = q - sd * (w * ws[k]); g[k, 1] = q + Vector3.Up * 0.016f * (1f - t); g[k, 2] = q + sd * (w * ws[k]);
                }
                var c = Shade(col, (H(i, (int)(u * 100f)) - 0.5f) * 0.1f);
                Sheet(b, g, c, (k, _) => c.Lerp(dip, Mathf.Clamp((k / (float)m - 0.35f) * 2.4f, 0f, 1f)));
                // (its quill)
                b.Fan(dip.Darkened(0.2f), Vector3.Up, [g[0, 1] - sd * 0.007f + Vector3.Up * 0.003f, g[0, 1] + sd * 0.007f + Vector3.Up * 0.003f, g[3, 1] + Vector3.Up * 0.003f]);
            }
        }

        /// <summary>The bird's head carved on the nose: a hooked beak, eyes ringed with gilt, a crest blown back.</summary>
        static void Head(MeshBuilder b, Color[] pal)
        {
            var o = Nose + new Vector3(0, 0.02f, -0.02f); Color dye = pal[1];
            Vector3 P(float x, float y, float z) => o + new Vector3(x, y, z);
            using (b.Of(Finish.Wood))
            {
                b.Sweep(new[] { P(0, 0, 0.26f), P(0, 0.03f, 0.08f), P(0, 0.08f, -0.08f), P(0, 0.1f, -0.2f), P(0, 0.075f, -0.29f) }, new[] { 0.045f, 0.075f, 0.086f, 0.08f, 0.045f }, new[] { 0.045f, 0.085f, 0.1f, 0.086f, 0.045f }, dye, N(11, 6));
                b.Sweep(new[] { P(0, 0.095f, -0.26f), P(0, 0.095f, -0.36f), P(0, 0.045f, -0.44f), P(0, -0.03f, -0.45f) }, new[] { 0.046f, 0.04f, 0.026f, 0.004f }, new[] { 0.05f, 0.046f, 0.03f, 0.004f }, Gilt, N(9, 5));
                if (Rich) b.Sweep(new[] { P(0, 0.045f, -0.26f), P(0, 0.03f, -0.35f), P(0, 0.0f, -0.39f) }, new[] { 0.036f, 0.026f, 0.006f }, new[] { 0.02f, 0.016f, 0.005f }, Gilt.Darkened(0.2f), 7);
                foreach (int s in Sides)
                {
                    b.Sphere(P(s * 0.07f, 0.12f, -0.2f), 0.028f, Gilt, N(6, 4), N(10, 6)); b.Sphere(P(s * 0.083f, 0.122f, -0.204f), 0.021f, Palette.Ink, N(6, 4), N(10, 6));
                    if (!Rich) continue;
                    b.Sphere(P(s * 0.1f, 0.131f, -0.213f), 0.006f, Colors.White, 4, 6);
                    b.Scroll(P(s * 0.088f, 0.07f, -0.03f), Vector3.Back, Vector3.Up, 0.042f, 0.008f, 2.6f, 1.2f, 0.008f, Gilt, 14, 4);
                    b.Rivet(P(s * 0.03f, 0.115f, -0.345f), new Vector3(s, 0.4f, 0), 0.008f, Palette.Ink);
                }
                for (int k = 0; k < N(4, 2); k++)
                {
                    var q = P(0, 0.17f - 0.012f * k, -0.17f + 0.085f * k);
                    b.Sweep(new[] { q - Vector3.Up * 0.03f, q + new Vector3(0, 0.09f, 0.07f), q + new Vector3(0, 0.13f - 0.02f * k, 0.21f) }, new[] { 0.014f, 0.016f, 0.004f }, new[] { 0.02f, 0.034f, 0.004f }, k switch { 0 => Gilt, 1 => dye.Lightened(0.15f), 2 => pal[0], _ => dye }, 5, new[] { Vector3.Up });
                }
            }
        }

        // ---- the frame

        /// <summary>Rope wound round a pole (from a to d) at t: a fat band and two dark turns.</summary>
        static void Lashing(MeshBuilder b, Vector3 a, Vector3 d, float t, float r)
        {
            var ax = (d - a).Normalized();
            var c = a.Lerp(d, t);
            b.Cylinder(c - ax * 0.045f, c + ax * 0.045f, r + 0.013f, r + 0.013f, Rope, 8);
            foreach (int k in new[] { -1, 1 })
                b.Cylinder(c + ax * (k * 0.03f - 0.005f), c + ax * (k * 0.03f + 0.005f), r + 0.017f, r + 0.017f, RopeDark, 8);
        }

        static void PoleTo(MeshBuilder b, Vector3 a, Vector3 d, float r, float[] ties = null, Color? col = null)
        {
            b.Cylinder(a, d, r, r * 0.92f, col ?? Wood, 7);
            if (ties != null) foreach (float t in ties) Lashing(b, a, d, t, r);
        }

        static void Frame(MeshBuilder b)
        {
            var tipL = Mirror(TipR);
            // the keel and the two leading edges, lashed at the nose, along them and at the tips
            PoleTo(b, Nose + new Vector3(0, -0.03f, -0.06f), Tail + new Vector3(0, -0.03f, 0.08f), Pole, new[] { 0.05f, 0.4f, 0.95f });
            foreach (var tip in new[] { TipR, tipL })
                PoleTo(b, Nose + new Vector3(0, 0, -0.04f), tip + (tip - Nose).Normalized() * 0.12f, Pole, new[] { 0.04f, 0.27f, 0.72f, 0.93f });
            // the crossbar, under the sail, from one leading edge to the other over the keel
            Vector3 cr = Nose.Lerp(TipR, Cross) + new Vector3(0, -0.05f, 0), cl = Nose.Lerp(tipL, Cross) + new Vector3(0, -0.05f, 0);
            PoleTo(b, cl + (cl - cr).Normalized() * 0.06f, cr + (cr - cl).Normalized() * 0.06f, Pole * 0.9f, new[] { 0.03f, 0.5f, 0.97f });
            // the triangle under it: two poles down from the keel to the bar, the bar dipping a little in the middle, wheels
            var apex = new Vector3(0, KeelY - 0.06f, ApexZ);
            Vector3 br = new(BarX, BarY, BarZ), bl = new(-BarX, BarY, BarZ);
            Vector3 midR = new(0.1f, BarY - 0.06f, BarZ), midL = new(-0.1f, BarY - 0.06f, BarZ);
            foreach (var c in new[] { br, bl }) PoleTo(b, apex, c, Thin, new[] { 0.06f, 0.94f });
            PoleTo(b, bl, midL, Thin, col: WoodDark); PoleTo(b, midL, midR, Thin, col: WoodDark); PoleTo(b, midR, br, Thin, col: WoodDark);
            // (leather wound round the bar where the hands go)
            if (Rich) using (b.Of(Finish.Leather)) foreach (int s in Sides) b.Cylinder(new Vector3(s * 0.13f, BarY - 0.051f, BarZ), new Vector3(s * 0.25f, BarY - 0.015f, BarZ), Thin + 0.005f, Thin + 0.005f, Leather, 9);
            foreach (var c in new[] { br, bl })
            {
                float s = Mathf.Sign(c.X); var w = c + new Vector3(s * 0.045f, 0, 0);
                if (!Rich) { b.Cylinder(w - new Vector3(0.02f, 0, 0), w + new Vector3(0.02f, 0, 0), WheelR, WheelR, WheelC, 8); continue; }
                using (b.Of(Finish.Wood))
                {
                    b.TurnedX(w, s, new Vector2[] { new(WheelR - 0.024f, -0.018f), new(WheelR, -0.018f), new(WheelR, 0.018f), new(WheelR - 0.024f, 0.018f), new(WheelR - 0.024f, -0.018f) }, WheelC, 18);
                    for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6f; b.Limb(w, w + new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)) * (WheelR - 0.012f), 0.013f, 0.009f, WheelDark, 5); }
                }
                using (b.Of(Finish.Metal)) b.TurnedX(w, s, new Vector2[] { new(WheelR, -0.016f), new(WheelR + 0.007f, -0.013f), new(WheelR + 0.007f, 0.013f), new(WheelR, 0.016f) }, Cord.Darkened(0.4f), 18);
                b.Sphere(w, 0.026f, Gilt, 6, 9);
            }
            // the cords: from the bar's corners to the nose, the tail and the leading edges; the hang strap down to the pilot
            foreach (var c in new[] { br, bl })
                foreach (var to in new[] { Nose + new Vector3(0, -0.05f, -0.02f), Tail + new Vector3(0, -0.04f, 0.04f), Nose.Lerp(c.X > 0 ? TipR : tipL, 0.78f) + new Vector3(0, -0.03f, 0) })
                    b.Beam(c, to, 0.007f, 0.007f, Cord);
            b.Beam(new Vector3(0, KeelY - 0.05f, 0.02f), new Vector3(0, 0.22f, 0.17f), 0.03f, 0.01f, Leather);
        }

        static MeshBuilder Build(Color[] pal)
        {
            var b = new MeshBuilder(Mat.Toon);
            Sail(b, pal);
            Head(b, pal);
            Frame(b);
            return b;
        }

        // ---- the harness

        /// <summary>Leather straps the pilot hangs in: a belt, two straps over the shoulders to a ring behind the neck.</summary>
        static Mesh BuildHarness()
        {
            var b = new MeshBuilder(Mat.Toon);
            b.RoundBox(new Vector3(0, -0.3f, 0), new Vector3(0.37f, 0.07f, 0.28f), 0.03f, Leather);
            b.Box(new Vector3(0, -0.3f, -0.142f), new Vector3(0.06f, 0.05f, 0.012f), Brass);
            foreach (int side in new[] { -1, 1 })
            {
                b.Beam(new Vector3(side * 0.11f, -0.27f, -0.13f), new Vector3(side * 0.12f, 0.08f, -0.1f), 0.035f, 0.012f, Leather);
                b.Beam(new Vector3(side * 0.12f, 0.08f, -0.1f), new Vector3(side * 0.07f, 0.14f, 0.06f), 0.035f, 0.012f, Leather);
                b.Beam(new Vector3(side * 0.07f, 0.14f, 0.06f), new Vector3(0, 0.2f, 0.15f), 0.03f, 0.012f, LeatherDark);
                b.Beam(new Vector3(side * 0.11f, -0.27f, 0.13f), new Vector3(side * 0.06f, 0.12f, 0.12f), 0.03f, 0.012f, LeatherDark);
            }
            b.Cylinder(new Vector3(0, 0.21f, 0.14f), new Vector3(0, 0.21f, 0.18f), 0.03f, 0.03f, Brass, 8);
            return b.ToMesh();
        }
    }
}
