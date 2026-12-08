// The glider (sketched in tools/blender_sketch/paraglider.py): a medieval hang glider. A canvas sail, billowing up and
// tattered at its trailing edge, on wooden poles lashed together with rope (a keel, two leading edges, a crossbar), a
// triangle of poles under it with the bar the pilot holds and two little wooden wheels to land on, thin cords bracing it,
// and the leather straps the pilot hangs in (Harness: its own mesh, it goes with the pilot's hips). Its own frame: x to
// the right, y up, -z the way one flies; the origin is at the pilot's chest (ChestY over the rig's feet). The sail comes
// in a few dyes (Palettes), one per pilot by their name, so every game paints a player's glider the same.
using System;
using Godot;
using Hearthwick.Art;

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
        static readonly Color Leather = Palette.Hex("#6e4529"), LeatherDark = Palette.Hex("#4f3020"), Brass = Palette.Hex("#e2b33c");

        static readonly Mesh[] wings = new Mesh[Palettes.Length];
        static Mesh harness;

        /// <summary>The glider (sail and frame) in the dyes of palette i.</summary>
        public static Mesh Wing(int i) => wings[i] ??= BuildWing(Palettes[i]);
        public static Mesh Harness => harness ??= BuildHarness();

        /// <summary>Whose glider has which dyes: by the name, so every game agrees.</summary>
        public static int PaletteOf(string name)
        {
            uint h = 2166136261;
            foreach (char c in name ?? "") h = (h ^ c) * 16777619;
            return (int)(h % (uint)Palettes.Length);
        }

        static float H(int a, int b) => Faceted.H(a, b);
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

        /// <summary>Both sides of a triangle of canvas: the top facing up, the underside (darker) facing down.</summary>
        static void Cloth(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color top, Color under)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            if (n.Y < 0) n = -n;
            var off = new Vector3(0, 0.003f, 0);
            b.Triangle(p0 + off, p1 + off, p2 + off, top, n);
            b.Triangle(p0 - off, p2 - off, p1 - off, under, -n);
        }

        static void Sail(MeshBuilder b, Color[] pal)
        {
            const int NS = 16, NU = 6;
            for (int i = 0; i < NS; i++)
            {
                float s0 = -1 + 2f * i / NS, s1 = -1 + 2f * (i + 1) / NS;
                for (int j = 0; j < NU; j++)
                {
                    float u0 = (float)j / NU, u1 = (float)(j + 1) / NU;
                    // the band dyed along the leading edges, the canvas a little uneven
                    var c = Shade(j == 1 ? pal[1] : pal[0], (H(i * 7 + j, 31) - 0.5f) * 0.08f);
                    var under = c.Darkened(0.18f);
                    Vector3 p00 = SailPoint(s0, u0), p10 = SailPoint(s1, u0), p01 = SailPoint(s0, u1), p11 = SailPoint(s1, u1);
                    Cloth(b, p00, p01, p11, c, under); Cloth(b, p00, p11, p10, c, under);
                }
            }
            // patches sewn on, darker
            foreach (var (s, u) in new[] { (0.42f, 0.45f), (-0.62f, 0.35f) })
            {
                var lift = new Vector3(0, 0.006f, 0);
                Vector3 q0 = SailPoint(s - 0.07f, u - 0.12f) + lift, q1 = SailPoint(s + 0.07f, u - 0.12f) + lift;
                Vector3 q2 = SailPoint(s + 0.07f, u + 0.12f) + lift, q3 = SailPoint(s - 0.07f, u + 0.12f) + lift;
                var c = pal[0].Darkened(0.16f);
                b.Triangle(q0, q1, q2, c, Vector3.Up); b.Triangle(q0, q2, q3, c, Vector3.Up);
            }
            // tatters along the trailing edge: ragged teeth hanging back
            const int n = 30;
            for (int k = 0; k < n; k++)
            {
                Vector3 a = SailPoint(-1 + 2f * k / n, 1f), d = SailPoint(-1 + 2f * (k + 1) / n, 1f);
                var tip = (a + d) * 0.5f + new Vector3(0, -0.02f, 0.04f + 0.09f * H(k, 77));
                var c = pal[0].Darkened(0.06f + 0.1f * H(k, 78));
                Cloth(b, a, tip, d, c, c.Darkened(0.15f));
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
            foreach (var c in new[] { br, bl })
            {
                var w = c + new Vector3(Mathf.Sign(c.X) * 0.045f, 0, 0);
                b.Cylinder(w - new Vector3(0.02f, 0, 0), w + new Vector3(0.02f, 0, 0), WheelR, WheelR, WheelC, 10);
                b.Cylinder(w - new Vector3(0.024f, 0, 0), w + new Vector3(0.024f, 0, 0), WheelR * 0.45f, WheelR * 0.45f, WheelDark, 8);
            }
            // the cords: from the bar's corners to the nose, the tail and the leading edges; the hang strap down to the pilot
            foreach (var c in new[] { br, bl })
                foreach (var to in new[] { Nose + new Vector3(0, -0.05f, -0.02f), Tail + new Vector3(0, -0.04f, 0.04f), Nose.Lerp(c.X > 0 ? TipR : tipL, 0.78f) + new Vector3(0, -0.03f, 0) })
                    b.Beam(c, to, 0.007f, 0.007f, Cord);
            b.Beam(new Vector3(0, KeelY - 0.05f, 0.02f), new Vector3(0, 0.22f, 0.17f), 0.03f, 0.01f, Leather);
        }

        static Mesh BuildWing(Color[] pal)
        {
            var b = new MeshBuilder(Mat.Toon);
            Sail(b, pal);
            Frame(b);
            return b.ToMesh();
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
