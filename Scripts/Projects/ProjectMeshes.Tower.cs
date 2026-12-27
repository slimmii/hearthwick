// The clock tower: a foot and a storey of stone, a timbered one, a gallery round it, four dials under a cornice, an open belfry and
// a spire like a witch's hat, and the scaffold it goes up in: six lifts of poles and planks with a ladder to each, a hoist on the
// highest. When it is finished the ladder up its back leads to the gallery.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    public static partial class ProjectMeshes
    {
        // the foot's top, the stone storey's, the gallery, the cornice over the dials, the eaves, the spire's tip; half the width of each storey
        internal const float H1 = 0.6f, H2 = 5.2f, H3 = 9.7f, H4 = 13.9f, H5 = 16.7f, Tip = 22.4f, A1 = 2.2f, A2 = 2.02f, A3 = 1.88f, A4 = 1.72f;
        // where the scaffold's poles stand, how high a lift of it is, how near the tower its planks come on each, where the ladders are
        const float Sp = 4.05f, LiftH = 3.05f, HatchX = 1.9f;
        static readonly float[] Inner = { 2.62f, 2.52f, 2.62f, 2.32f, 2.2f, 1.95f };
        // (as near the wall as they can be, so that one stands before them wherever one is on the planks; the fourth goes up past the gallery)
        static readonly float[] LadderZs = { 2.96f, 2.96f, 2.86f, 3.32f, 2.66f, 2.54f };
        /// <summary>Half the gallery's width, and half the gap in its railing at the back, where the ladder comes up.</summary>
        public const float GalleryY = H3;
        internal const float Gal = 3f, Gap = 0.5f;
        internal const float DialR = 1.36f, DialY = H3 + 2.52f;
        internal static readonly Vector3 BellAt = new(0, H5 - 0.42f, 0);

        static void Tower(Work w, string id, int k)
        {
            switch (id)
            {
                case "pile": Pile(w); break;
                case "lift": Lift(w, k); break;
                case "hoist": Hoist(w, k); break;
                case "plinth": Plinth(w); break;
                case "courses": Courses(w, k); break;
                case "doorway": Doorway(w); break;
                case "timbered": Timbered(w, k); break;
                case "gallery": Gallery(w); break;
                case "railing": Railing(w); break;
                case "clockwall": Clockwall(w); break;
                case "dials": Dials(w); break;
                case "belfry": Belfry(w); break;
                case "bell": Bell(w); break;
                case "rafters": Rafters(w.B); break;
                case "roof": Roofing(w, k); break;
                case "vane": Vane(w); break;
                case "climb": Climb(w); break;
                case "square": Square(w); break;
            }
        }

        // ------------------------------------------------------------------ the building site

        /// <summary>What lies about: cut stone, timber, sand, the lime trough, a barrow.</summary>
        static void Pile(Work w)
        {
            var b = w.B;
            for (int r = 0; r < 3; r++) for (int k = 0; k < 4 - r; k++) b.RoundBox(V(-5.0f + (k + r * 0.5f) * 0.62f, 0.17f + r * 0.33f, 4.75f), V(0.58f, 0.31f, 0.5f), 0.03f, Vary(Greys[(k + r) % 4], 3 + r, k, 0.08f), 1);
            w.Box(-4.07f, 0.17f, 4.75f, 2.46f, 0.34f, 0.5f); w.Box(-4.07f, 0.66f, 4.75f, 1.5f, 0.66f, 0.5f);
            float[] lx = { 0, 0.27f, 0.54f, 0.13f, 0.4f, 0.27f }, ly = { 0, 0, 0, 0.24f, 0.24f, 0.48f };
            for (int k = 0; k < 6; k++) Log(b, V(4.6f + lx[k], 0.13f + ly[k], -3.4f), V(4.63f + lx[k], 0.13f + ly[k], 0.4f), 0.125f, Vary(Light, 4, k, 0.1f), 30 + k);
            w.Box(4.88f, 0.35f, -1.5f, 0.82f, 0.7f, 3.8f);
            using (b.Of(Finish.Stone)) b.Lump(V(-4.85f, 0.05f, 1.4f), V(0.7f, 0.55f, 0.8f), Palette.Hex("#e6cf98"), 5, N(2, 1), 0.08f);
            w.Box(-4.85f, 0.22f, 1.4f, 1.1f, 0.44f, 1.2f);
            b.Cylinder(V(-4.6f, 0.3f, 1.2f), V(-4.45f, 1.4f, 0.95f), 0.022f, 0.022f, Palette.Wood, N(6, 4)); b.Slab(V(-4.63f, 0.3f, 1.22f), X, Z, V(0.2f, 0.28f, 0.03f), Iron, true);
            b.RoundBox(V(-4.85f, 0.17f, -1.2f), V(0.7f, 0.3f, 1.1f), 0.04f, Palette.Wood, 1); b.Box(V(-4.85f, 0.31f, -1.2f), V(0.56f, 0.06f, 0.96f), Lime);
            w.Box(-4.85f, 0.18f, -1.2f, 0.7f, 0.34f, 1.1f);
            using (b.PushXf(V(-3.6f, 0, -4.85f), 70f)) PropMeshes.Build(b, "wheelbarrow", -1, 4);
            BuildingMesher.UseToon(b);
            w.Box(V(-3.6f, 0.36f, -4.85f), V(0.8f, 0.72f, 1.3f), Mathf.DegToRad(70f));
        }

        static float HatchOf(int k) => k % 2 == 0 ? HatchX : -HatchX;

        /// <summary>A lift of the scaffold: poles, ledgers lashed to them, a floor of planks round the tower, braces, the ladder up to it.</summary>
        static void Lift(Work w, int k)
        {
            var b = w.B;
            float y0 = k * LiftH, y1 = (k + 1) * LiftH, inn = Inner[k], hatch = HatchOf(k), LadderZ = LadderZs[k];
            var at = new List<(float X, float Z)>();
            foreach (float x in new[] { -Sp, -1.35f, 1.35f, Sp }) foreach (int s in Sides) at.Add((x, s * Sp));
            foreach (int s in Sides) foreach (float z in new[] { -1.35f, 1.35f }) at.Add((s * Sp, z));
            for (int i = 0; i < at.Count; i++)
            {
                var (x, z) = at[i];
                float j = 0.035f * Mathf.Sin(i * 7 + k);
                // (at the foot two poles are left out: one walks in under it at the front)
                Pole(w, V(x + j, y0 - 0.1f, z), V(x - j, y1 + 0.95f, z + j)); Lash(b, V(x, y1 - 0.1f, z)); Lash(b, V(x, y1 + 0.72f, z));
            }
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                var c = n * (Sp + 0.09f);
                foreach (float y in new[] { y1 - 0.13f, y1 + 0.72f }) Pole(w, c - u * (Sp + 0.3f) + Y * (y + 0.012f * i), c + u * (Sp + 0.3f) + Y * (y + 0.03f + 0.012f * i), 0.048f, y > y1);
                float s = k % 2 == 1 ? 1f : -1f;
                Pole(w, c - u * (s * 3.7f) + Y * (y0 + 0.2f) + n * 0.09f, c + u * (s * 1.3f) + Y * (y1 - 0.16f) + n * 0.09f, 0.042f, k > 0);
                foreach (float q in new[] { -2.7f, 0f, 2.7f }) Pole(w, c + u * q + Y * (y1 - 0.09f), n * (inn - 0.12f) + u * q + Y * (y1 - 0.09f), 0.045f, false);
                // the planks: along the front and the back from pole to pole, along the sides between them
                bool through = (i & 1) == 0;
                float ax = through ? -Sp - 0.1f : -inn, ex = through ? Sp + 0.1f : inn, wide = (Sp + 0.1f - inn) / 3f;
                var runs = i == 2 ? new[] { (ax, -hatch - 0.55f), (-hatch + 0.55f, ex) } : new[] { (ax, ex) };   // (u is -x at the back)
                foreach (var (a, e) in runs)
                {
                    for (int r = 0; r < 3; r++)
                    {
                        float m = a + (e - a) * (0.4f + 0.2f * H(k, r)), o = inn + wide * (r + 0.5f);
                        foreach (var (p, q) in new[] { (a, m), (m, e) })
                            b.Slab(n * o + u * ((p + q) * 0.5f) + Y * (y1 + 0.01f + 0.008f * (r % 2)), u, n, V(q - p - 0.02f, 0.05f, wide - 0.02f), Vary(Plank, k * 5 + r, (int)(p * 9f), 0.16f));
                    }
                    w.Box(n * ((inn + Sp + 0.1f) * 0.5f) + u * ((a + e) * 0.5f) + Y * (y1 + 0.005f), Abs(u) * (e - a) + Abs(n) * (Sp + 0.1f - inn) + Y * 0.07f);
                }
            }
            if (w.Snow) for (int i = 0; i < 4; i++) { var (u, n) = Faces[i]; SnowOn(b, n * 3.4f + u * 1.2f + Y * (y1 + 0.03f), (i & 1) == 0 ? 0.9f : 0.3f, (i & 1) == 0 ? 0.3f : 0.9f, 0.06f, k * 4 + i); }
            // (one climbs it from the outside, facing the tower)
            foreach (int s in Sides) b.Beam(V(hatch + s * 0.25f, y0 + (k > 0 ? 0.03f : 0f), LadderZ), V(hatch + s * 0.25f, y1 + 1.0f, LadderZ), 0.05f, 0.07f, Light);
            for (int i = 0; i < 9; i++) { float y = y0 + 0.32f + i * 0.33f; b.Cylinder(V(hatch - 0.25f, y, LadderZ), V(hatch + 0.25f, y, LadderZ), 0.022f, 0.022f, Palette.Wood, N(6, 4)); }
            w.Ladders.Add((V(hatch, y0 + (k > 0 ? 0.05f : 0f), LadderZ + 0.36f), V(hatch, y1 + 0.05f, LadderZ + 0.36f), V(hatch - Mathf.Sign(hatch) * 1.0f, y1 + 0.06f, LadderZ + 0.1f), "scaffold ladder"));
        }

        /// <summary>The arm over the highest lift, its rope with a load of stone.</summary>
        static void Hoist(Work w, int k)
        {
            var b = w.B;
            float y = (k + 1) * LiftH, d = y * 0.55f;
            using (b.PushXf(V(Sp, y, -1.35f)))
            {
                b.RoundBox(V(0.14f, 1.2f, 0), V(0.16f, 2.6f, 0.16f), 0.03f, Palette.Wood, 1); b.Beam(V(-0.4f, 2.4f, 0), V(1.45f, 2.55f, 0), 0.13f, 0.15f, Palette.Wood); b.Beam(V(0.14f, 1.5f, 0), V(0.95f, 2.44f, 0), 0.08f, 0.08f, Dark);
                using (b.Of(Finish.Metal)) b.TurnedZ(V(1.3f, 2.34f, 0), new Vector2[] { new(0.05f, -0.05f), new(0.16f, -0.05f), new(0.12f, 0), new(0.16f, 0.05f), new(0.05f, 0.05f) }, Iron, N(12, 7));
                Line(b, 0.016f, V(1.45f, 2.34f, 0), V(1.45f, 2.4f - d, 0)); Line(b, 0.016f, V(1.16f, 2.34f, 0), V(0.3f, 0.2f, 0.1f));
                var q = V(1.45f, 2.4f - d, 0);
                foreach (int sx in Sides) foreach (int sz in Sides) Line(b, 0.012f, q, q + V(sx * 0.3f, -0.55f, sz * 0.25f));
                b.RoundBox(q - Y * 0.58f, V(0.7f, 0.06f, 0.6f), 0.02f, Light, 1);
                for (int i = 0; i < 2; i++) b.RoundBox(q + V(-0.16f + 0.32f * i, -0.42f, 0), V(0.3f, 0.26f, 0.4f), 0.03f, Greys[i], 1);
            }
        }

        // ------------------------------------------------------------------ stone

        static Func<float, (Vector3, Vector3, Vector3)> On((Vector3 U, Vector3 N) f, float half) => s => (f.N * half + f.U * s, f.U, f.N);

        static void Plinth(Work w)
        {
            var b = w.B;
            using (b.Of(Finish.Stone)) b.Box(V(0, 0.08f, 0), V(5.2f, 0.9f, 5.2f), BuildingMesher.StoneMortar);
            for (int i = 0; i < 4; i++)
                if (Rich) BuildingMesher.StoneRun(b, On(Faces[i], 2.6f), -2.58f, 2.58f, stackalloc float[] { -0.3f, 0.08f, 0.42f }, 10 + i, 0.09f, 0.5f, 0.9f);
            using (b.Of(Finish.Stone))
            {
                Band4(b, 2.8f, 0.52f, 0.17f, 0.62f, StoneC.Lightened(0.12f), 0.04f, 2);
                for (int k = 0; k < 3; k++) b.RoundBox(V(0, 0.42f - 0.19f * k - 0.1f, -2.98f - 0.33f * k), V(2.4f + 0.3f * k, 0.2f, 0.5f), 0.04f, Tone(StoneC.Lightened(0.1f), 0.05f * (k % 2)), 2);
            }
            w.Box(0, 0.25f, 0, 5.6f, 0.7f, 5.6f);
            w.Ramp(V(0, 0.6f, -2.75f), V(0, 0f, -4.0f), 2.7f);
        }

        /// <summary>A third of the stone storey (from below); the first two leave the doorway open.</summary>
        static void Courses(Work w, int part)
        {
            var b = w.B;
            float y0 = Mathf.Lerp(H1, H2, part / 3f), y1 = Mathf.Lerp(H1, H2, (part + 1) / 3f);
            Span<float> rows = stackalloc float[5];
            for (int k = 0; k < 5; k++) rows[k] = Mathf.Lerp(y0, y1, k / 4f);
            using (b.Of(Finish.Stone)) b.Box(V(0, (y0 + y1) * 0.5f, 0), V(2 * A1, y1 - y0, 2 * A1), Rich ? Palette.Hex("#a89c8a") : Greys[2], part == 0, part == 2);
            w.Box(0, (y0 + y1) * 0.5f, 0, 2 * A1 + 0.16f, y1 - y0, 2 * A1 + 0.16f);
            if (Rich) for (int i = 0; i < 4; i++)
            {
                var f = On(Faces[i], A1);
                if (i == 0 && part < 2) { BuildingMesher.StoneRun(b, f, -A1, -1.05f, rows, 30 + part * 9, 0.09f); BuildingMesher.StoneRun(b, f, 1.05f, A1, rows, 33 + part * 9, 0.09f); }
                else BuildingMesher.StoneRun(b, f, -A1, A1, i == 0 ? rows[1..] : rows, 30 + part * 9 + i, 0.09f);
            }
            foreach (int sx in Sides) foreach (int sz in Sides) BuildingMesher.Quoins(b, V(sx * (A1 + 0.1f), 0, sz * (A1 + 0.1f)), sx, sz, y0, y1, 60 + part * 5 + sx + 2 * sz);
        }

        static void Doorway(Work w)
        {
            var b = w.B;
            using (b.PushXf(V(0, 0, -A1)))
            {
                var cols = new Color[5]; for (int q = 0; q < 5; q++) cols[q] = StoneC.Lightened(0.03f + 0.04f * q);
                using (b.Of(Finish.Stone))
                {
                    ArchStones(b, V(0, 2.45f, 0), 0.95f, 0.34f, 11, -0.24f, 0.05f, 5, cols);
                    foreach (int s in Sides) for (int k = 0; k < 5; k++) b.RoundBox(V(s * 1.12f, 0.8f + 0.37f * k, -0.1f), V(0.36f, 0.35f, 0.3f), 0.035f, Vary(StoneC.Lightened(0.1f), 20 + s, k, 0.1f), 1);
                }
                var o = new Vector3[15]; o[0] = V(-0.95f, 0.6f, -0.02f); o[1] = V(0.95f, 0.6f, -0.02f);
                for (int k = 0; k <= 12; k++) o[2 + k] = V(0.95f * Mathf.Cos(Mathf.Pi * k / 12f), 2.45f + 0.95f * Mathf.Sin(Mathf.Pi * k / 12f), -0.02f);
                b.Fan(Palette.Hex("#4a3627"), Fwd, o);
                for (int i = 0; i < 6; i++) { float x = -0.79f + 0.316f * i, top = 2.45f + Mathf.Sqrt(Mathf.Max(0f, 0.9f - x * x)) - 0.03f; b.Slab(V(x, (0.62f + top) * 0.5f, -0.06f), X, Fwd, V(0.3f, top - 0.62f, 0.07f), Vary(Blue, 8, i, 0.14f)); }
                using (b.Of(Finish.Metal))
                {
                    foreach (float y in new[] { 1.15f, 2.35f }) foreach (int s in Sides) b.Sweep(new[] { V(s * 0.9f, y, -0.11f), V(s * 0.4f, y, -0.115f), V(s * 0.1f, y + 0.04f, -0.115f) }, new[] { 0.02f, 0.02f, 0.015f }, new[] { 0.05f, 0.035f, 0.015f }, Iron, 5);
                    foreach (int s in Sides) b.Sphere(V(s * 0.14f, 1.6f, -0.13f), 0.045f, Gold, 5, 8);
                }
                foreach (int s in Sides) BuildingMesher.WallLantern(b, V(s * 1.66f, 2.35f, -0.12f), X, Fwd);
                BuildingMesher.UseToon(b);
            }
            foreach (int s in Sides) w.Lamps.Add(V(s * 1.66f, 2.3f, -A1 - 0.5f));
        }

        // ------------------------------------------------------------------ timber

        /// <summary>Half of the timbered storey.</summary>
        static void Timbered(Work w, int part)
        {
            var b = w.B;
            float ym = (H2 + H3) * 0.5f, y0 = part == 0 ? H2 : ym, y1 = part == 0 ? ym : H3;
            b.Box(V(0, (y0 + y1) * 0.5f, 0), V(2 * A2, y1 - y0, 2 * A2), Palette.Plaster, part == 0, part == 1);
            w.Box(0, (y0 + y1) * 0.5f, 0, 2 * A2 + 0.12f, y1 - y0, 2 * A2 + 0.12f);
            foreach (int sx in Sides) foreach (int sz in Sides) b.Box(V(sx * A2, (y0 + y1) * 0.5f, sz * A2), V(0.3f, y1 - y0 - 0.004f, 0.3f), Dark);
            if (part == 0) using (b.Of(Finish.Stone)) Band4(b, A1 + 0.2f, y0 + 0.02f, 0.2f, 0.5f, StoneC.Lightened(0.12f), 0.05f, 2);
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                var c = n * (A2 + 0.03f);
                float ln = A2 - 0.13f;
                foreach (float y in part == 0 ? new[] { y0 + 0.24f, y1 - 0.02f } : new[] { y1 - 0.16f }) b.Slab(c + Y * y, u, n, V(2 * ln, 0.22f, 0.14f), Dark);
                foreach (int s in Sides)
                {
                    b.Slab(c + u * (s * 0.62f) + Y * ((y0 + y1) * 0.5f + 0.05f), u, n, V(0.16f, y1 - y0 - 0.1f, 0.126f), Dark);
                    float a = part == 0 ? 1.76f : 0.76f, e = part == 0 ? 0.76f : 1.76f;
                    b.Sweep(new[] { c + u * (s * a) + Y * (y0 + 0.3f), c + u * (s * (a + e) * 0.5f) + Y * ((y0 + y1) * 0.5f + 0.12f), c + u * (s * e) + Y * (y1 - 0.18f) }, Same(0.08f, 3), Same(0.055f, 3), Dark, N(6, 4));
                }
                if (part == 0)
                {
                    var p = c + Y * (y0 + 0.78f) - n * 0.01f;
                    b.Use(Mat.NightGlow);
                    using (b.Of(Finish.Glass)) b.Fan(BuildingMesher.WindowLight(40 + i), n, [p - u * 0.39f + n * 0.02f, p + u * 0.39f + n * 0.02f, p + u * 0.39f + n * 0.02f + Y * 1.05f, p - u * 0.39f + n * 0.02f + Y * 1.05f]);
                    BuildingMesher.UseToon(b);
                    BuildingMesher.Panes(b, p, u, n, 0.78f, 1.05f, 0.03f, 40 + i, true);
                    b.Border(p + Y * 0.525f, u, n, 0.96f, 1.23f, 0.09f, 0.1f, White);
                    BuildingMesher.WindowDress(b, p, u, n, 0.78f, 1.05f, 0.03f, 40 + i, Teal, 0.42f, 0.42f, true, w.Snow);
                }
                else Rosette(b, c + Y * (y0 + 1.0f) + n * 0.02f, u, n, 0.34f, Gold, Red, 8);
            }
        }

        static void Gallery(Work w)
        {
            var b = w.B;
            const float y = H3;
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                foreach (float q in new[] { -1.7f, -0.57f, 0.57f, 1.7f })
                    b.Sweep(new[] { n * (A2 + 0.02f) + u * q + Y * (y - 1.05f), n * (A2 + 0.3f) + u * q + Y * (y - 0.75f), n * (Gal - 0.15f) + u * q + Y * (y - 0.16f) }, new[] { 0.075f, 0.085f, 0.08f }, new[] { 0.075f, 0.09f, 0.08f }, Dark, N(6, 4));
                float wide = (Gal - A3) / 3f;
                for (int r = 0; r < 3; r++) b.Slab(n * (A3 + wide * (r + 0.5f)) + Y * (y - 0.02f + 0.004f * (r % 2)), u, n, V(2f * ((i & 1) == 0 ? Gal : A3) - 0.01f, 0.12f, wide - 0.015f), Vary(Plank, 3, r + i * 3, 0.12f));
            }
            Band4(b, Gal + 0.08f, y - 0.1f, 0.26f, 0.16f, Dark, 0.02f);
            b.Box(V(0, y - 0.1f, 0), V(2 * A3 + 0.2f, 0.14f, 2 * A3 + 0.2f), Dark.Darkened(0.2f));
            w.Box(0, y - 0.05f, 0, 2 * Gal + 0.12f, 0.22f, 2 * Gal + 0.12f);
        }

        static void Railing(Work w)
        {
            var b = w.B;
            const float G = 2.94f, y = H3 + 0.05f;
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                // (a gap at the back: the ladder comes up there)
                var runs = i == 2 ? new[] { (-G + 0.1f, -Gap), (Gap, G - 0.1f) } : new[] { (-G + 0.1f, G - 0.1f) };
                foreach (var (a, e) in runs)
                {
                    b.Balusters(n * G + u * a + Y * y, n * G + u * e + Y * y, 0.92f, White, Red, 0.2f);
                    BuildingMesher.UseToon(b);
                    b.Slab(n * G + u * ((a + e) * 0.5f) + Y * (y + 0.97f), u, n, V(e - a, 0.09f, 0.16f), Dark);
                    w.Box(n * G + u * ((a + e) * 0.5f) + Y * (y + 0.5f), Abs(u) * (e - a) + Abs(n) * 0.14f + Y * 1.02f);
                }
                if (i == 2) foreach (int s in Sides) b.TurnedPost(n * G + u * (s * (Gap - 0.06f)) + Y * y, 1.1f, 0.07f, Dark, 8);
                else BuildingMesher.FlowerBox(b, n * (G + 0.22f) + Y * (y + 0.32f), u, n, 1.6f, 3 + i, w.Snow);
            }
            foreach (int sx in Sides) foreach (int sz in Sides)
            {
                Turn(b, V(sx * G, y, sz * G), Dark, 10, 0.1f, 0, 0.1f, 0.95f, 0.13f, 1.0f, 0.13f, 1.08f, 0.06f, 1.14f, 0.1f, 1.24f, 0.07f, 1.34f, 0, 1.38f);
                w.Box(sx * G, y + 0.55f, sz * G, 0.24f, 1.1f, 0.24f);
            }
        }

        // ------------------------------------------------------------------ the clock

        static void Clockwall(Work w)
        {
            var b = w.B;
            const float y0 = H3, y1 = H4;
            Palings(b, Fwd * A3 + Y * ((y0 + y1) * 0.5f), X, Fwd, 2 * A3, y1 - y0, 0.04f, 12, Blue, 1); Palings(b, Z * A3 + Y * ((y0 + y1) * 0.5f), X, Z, 2 * A3, y1 - y0, 0.04f, 12, Blue, 2);
            foreach (int s in Sides) Palings(b, X * (s * A3) + Y * ((y0 + y1) * 0.5f), Z, X * s, 2 * A3, y1 - y0, 0.04f, 12, Blue, 3 + s);
            b.Box(V(0, (y0 + y1) * 0.5f, 0), V(2 * A3 - 0.05f, y1 - y0, 2 * A3 - 0.05f), Blue.Darkened(0.4f));
            w.Box(0, (y0 + y1) * 0.5f, 0, 2 * A3 + 0.06f, y1 - y0, 2 * A3 + 0.06f);
            foreach (int sx in Sides) foreach (int sz in Sides)
            {
                Turn(b, V(sx * A3, y0 + 0.02f, sz * A3), White, 12, 0.2f, 0, 0.2f, 0.3f, 0.15f, 0.36f, 0.14f, 3.4f, 0.2f, 3.5f, 0.22f, 3.7f, 0.2f, 3.86f);
                using (b.Of(Finish.Metal)) foreach (float q in new[] { 0.4f, 3.36f }) Turn(b, V(sx * A3, y0 + 0.02f, sz * A3), Gold, 12, 0.15f, q - 0.04f, 0.18f, q, 0.15f, q + 0.04f);
                w.Box(sx * A3, y0 + 1.5f, sz * A3, 0.34f, 3f, 0.34f);
            }
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                var c = n * (A3 + 0.02f);
                for (int s = -1; s <= 1; s++) { Panel(b, c + u * (s * 1.1f) + Y * (y0 + 0.55f), u, n, 1.02f, 0.8f, White, Blue.Lightened(0.14f), 0.07f, 0.05f); Rosette(b, c + u * (s * 1.1f) + Y * (y0 + 0.55f) + n * 0.045f, u, n, 0.17f, Gold, Red, 8); }
                if (Rich) for (int s = 0; s < 9; s++) b.Slab(c + n * 0.13f + u * (-1.76f + 0.44f * s) + Y * (y1 - 0.43f), u, n, V(0.13f, 0.16f, 0.13f), Gold);
            }
            // a cornice in three steps
            Band4(b, A3 + 0.13f, y1 - 0.29f, 0.14f, 0.3f, White); Band4(b, A3 + 0.27f, y1 - 0.16f, 0.13f, 0.44f, Blue.Lightened(0.1f)); Band4(b, A3 + 0.43f, y1 - 0.02f, 0.16f, 0.6f, White, 0.04f);
        }

        /// <summary>The four dials; their hands turn by themselves.</summary>
        static void Dials(Work w)
        {
            var b = w.B;
            const float R = DialR;
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                var c = n * (A3 + 0.04f) + Y * DialY;
                // (a from twelve on, the way the hands go)
                Vector3 D3(float a) => Y * Mathf.Cos(a) - u * Mathf.Sin(a);
                Vector3 T(float a) => -Y * Mathf.Sin(a) - u * Mathf.Cos(a);
                int m = N(40, 20);
                float[] rr = { R + 0.2f, R + 0.2f, R + 0.1f, R, R - 0.02f }, oo = { 0f, 0.08f, 0.15f, 0.1f, 0.05f };
                var g = new Vector3[5, m];
                for (int r = 0; r < 5; r++) for (int k = 0; k < m; k++) g[r, k] = c + D3(Mathf.Tau * k / m) * rr[r] + n * oo[r];
                using (b.Of(Finish.Metal)) b.Grid(g, Gold, wrapU: true, inside: (_, k) => c + D3(Mathf.Tau * k / m) * (R + 0.09f));
                var face = new Vector3[m];
                for (int k = 0; k < m; k++) face[k] = c + D3(Mathf.Tau * k / m) * R + n * 0.045f;
                // (lit from behind at night)
                b.Use(Mat.NightGlow);
                using (b.Of(Finish.Plain)) b.Fan(Dial, n, face);
                BuildingMesher.UseToon(b);
                using (b.Of(Finish.Gloss))
                {
                    void Ring(float r0, float r1, float o, Color col) { for (int k = 0; k < m; k++) { Vector3 p = D3(Mathf.Tau * k / m), q = D3(Mathf.Tau * (k + 1) / m); b.Fan(col, n, [c + p * r0 + n * o, c + q * r0 + n * o, c + q * r1 + n * o, c + p * r1 + n * o]); } }
                    Ring(R * 0.63f, R * 0.66f, 0.053f, Blue); Ring(R * 0.955f, R * 0.985f, 0.053f, Blue);
                    for (int k = 0; k < 12; k++)
                    {
                        float a = Mathf.Tau * k / 12f, wd = k % 3 == 0 ? 0.08f : 0.05f, r0 = R * 0.7f, r1 = R * 0.93f;
                        b.Fan(k % 3 == 0 ? Red : Blue, n, [c + D3(a) * r0 - T(a) * (wd * 0.5f) + n * 0.057f, c + D3(a) * r0 + T(a) * (wd * 0.5f) + n * 0.057f, c + D3(a) * r1 + T(a) * wd + n * 0.057f, c + D3(a) * r1 - T(a) * wd + n * 0.057f]);
                    }
                    for (int k = 0; k < 16; k++) { float a = Mathf.Tau * k / 16f, o = k % 2 == 0 ? 0.06f : 0.053f; b.Fan(k % 2 == 0 ? Gold : Palette.Hex("#f3d58a"), n, [c + D3(a) * 0.2f - T(a) * 0.07f + n * o, c + D3(a) * 0.2f + T(a) * 0.07f + n * o, c + D3(a) * (R * (k % 2 == 0 ? 0.56f : 0.42f)) + n * o]); }
                }
                using (b.Of(Finish.Metal)) b.Sphere(c + n * 0.13f, 0.1f, Gold, N(6, 4), N(10, 6));
                float yaw = Mathf.Atan2(-n.X, -n.Z);
                w.Moving.Add(("hour", c + n * 0.085f, yaw, Hand(0.78f, 0.075f)));
                w.Moving.Add(("minute", c + n * 0.105f, yaw, Hand(1.12f, 0.055f)));
            }
        }

        /// <summary>A hand pointing up from the origin, seen from -z.</summary>
        static MeshBuilder Hand(float ln, float wd)
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Metal))
                b.Sweep(new[] { V(0, -0.2f, 0), V(0, 0, 0), V(0, ln * 0.6f, 0), V(0, ln * 0.78f, 0), V(0, ln, 0) }, new[] { wd * 0.9f, wd * 0.6f, wd * 0.7f, wd * 1.6f, 0.008f }, Same(0.012f, 5), Palette.Hex("#26303c"), 4, up: new[] { Fwd });
            return b;
        }

        // ------------------------------------------------------------------ the belfry and the spire

        static void Belfry(Work w)
        {
            var b = w.B;
            const float y0 = H4, y1 = H5;
            b.Box(V(0, y0 + 0.08f, 0), V(2 * A4 + 0.5f, 0.12f, 2 * A4 + 0.5f), Light);
            w.Box(0, y0 - 0.05f, 0, 2 * A3 + 0.86f, 0.4f, 2 * A3 + 0.86f);
            foreach (int sx in Sides) foreach (int sz in Sides)
            {
                b.RoundBox(V(sx * A4, (y0 + y1) * 0.5f + 0.06f, sz * A4), V(0.36f, y1 - y0 - 0.12f, 0.36f), 0.05f, White, 2); b.RoundBox(V(sx * A4, y0 + 0.5f, sz * A4), V(0.46f, 0.14f, 0.46f), 0.03f, Gold, 1);
                w.Box(sx * A4, (y0 + y1) * 0.5f, sz * A4, 0.38f, y1 - y0, 0.38f);
            }
            for (int i = 0; i < 4; i++)
            {
                var (u, n) = Faces[i];
                float half = A4 - 0.18f;
                b.Balusters(n * A4 - u * half + Y * (y0 + 0.16f), n * A4 + u * half + Y * (y0 + 0.16f), 0.6f, White, Blue, 0.18f);
                BuildingMesher.UseToon(b);
                b.Slab(n * A4 + Y * (y0 + 0.8f), u, n, V(2 * half, 0.12f, 0.12f), White);
                foreach (int s in Sides) b.Arch(n * A4 + u * (s * half) + Y * (y1 - 1.0f), u * -s, 1.35f, 0.82f, 0.06f, 0.08f, White);
                w.Box(n * A4 + Y * (y0 + 0.45f), Abs(u) * (2 * half) + Abs(n) * 0.14f + Y * 0.8f);
            }
            Band4(b, A4 + 0.22f, y1 - 0.08f, 0.22f, 0.42f, Dark, 0.02f);
            w.Box(0, y1 - 0.08f, -A4, 2 * A4 + 0.4f, 0.22f, 0.42f); w.Box(0, y1 - 0.08f, A4, 2 * A4 + 0.4f, 0.22f, 0.42f); w.Box(-A4, y1 - 0.08f, 0, 0.42f, 0.22f, 2 * A4); w.Box(A4, y1 - 0.08f, 0, 0.42f, 0.22f, 2 * A4);
        }

        static void Bell(Work w)
        {
            var b = w.B;
            float y = BellAt.Y;
            b.Beam(V(-A4 + 0.1f, y + 0.12f, 0), V(A4 - 0.1f, y + 0.12f, 0), 0.2f, 0.2f, Dark);
            w.Box(0, y - 0.85f, 0, 1.2f, 1.3f, 1.2f);
            var m = new MeshBuilder();
            m.RoundBox(V(0, 0, 0), V(0.7f, 0.3f, 0.28f), 0.05f, Palette.Wood, 1);
            using (m.Of(Finish.Metal))
            {
                var bronze = Palette.Hex("#d9a23f");
                m.Lathe(V(0, -1.45f, 0), new Vector2[] { new(0, 1.32f), new(0.16f, 1.32f), new(0.3f, 1.24f), new(0.38f, 1.05f), new(0.42f, 0.7f), new(0.5f, 0.38f), new(0.66f, 0.16f), new(0.72f, 0.04f), new(0.7f, 0), new(0.6f, 0.02f), new(0.4f, 0.5f), new(0, 0.9f) }, bronze, N(20, 10));
                if (Rich) foreach (var (q, r) in new[] { (0.13f, 0.69f), (0.3f, 0.565f), (0.98f, 0.4f) }) Turn(m, V(0, -1.45f, 0), Gold.Lightened(0.1f), 20, r - 0.02f, q - 0.03f, r + 0.025f, q, r - 0.02f, q + 0.03f);
            }
            w.Moving.Add(("bell", BellAt, 0f, m));
            var t = new MeshBuilder();
            using (t.Of(Finish.Metal)) { t.Cylinder(V(0, -0.4f, 0), V(0, -1.35f, 0), 0.03f, 0.035f, Iron, 6); t.Sphere(V(0, -1.44f, 0), 0.11f, Iron, 5, 8); }
            w.Moving.Add(("tongue", BellAt, 0f, t));
        }

        const float Eaves = 2.55f;
        static float Swept(float t) => 0.55f * t + 0.45f * t * t;
        /// <summary>The spire's face i at u across (0..1) and t up it.</summary>
        static Vector3 Spire(int i, float u, float t)
        {
            var (uu, n) = Faces[i];
            float k = t * 0.97f;
            return n * (Eaves * (1f - k)) + uu * (Eaves * (1f - k) * (2f * u - 1f)) + Y * (H5 + (Tip - H5) * Swept(k));
        }

        static void Rafters(MeshBuilder b)
        {
            for (int i = 0; i < 4; i++)
            {
                foreach (float q in new[] { 0f, 0.25f, 0.5f, 0.75f }) { var p = new Vector3[5]; for (int k = 0; k < 5; k++) p[k] = Spire(i, q == 0f ? 0f : Mathf.Lerp(0.5f, q, 1f), k * 0.245f); b.Sweep(p, Same(0.07f, 5), Same(0.07f, 5), Light, N(5, 4)); }
                foreach (float t in new[] { 0.02f, 0.3f, 0.55f, 0.78f }) b.Beam(Spire(i, 0.02f, t), Spire(i, 0.98f, t), 0.1f, 0.1f + 0.006f * i, Palette.Wood);
            }
        }

        /// <summary>A third of the slates, from the eaves up.</summary>
        static void Roofing(Work w, int part)
        {
            var b = w.B;
            float a = part / 3f, e = (part + 1) / 3f;
            for (int i = 0; i < 4; i++)
            {
                int side = i;
                var n = Faces[i].N;
                var nn = (Spire(i, 1, 0.3f) - Spire(i, 0, 0.3f)).Cross(Spire(i, 0.5f, 0.5f) - Spire(i, 0.5f, 0.1f)).Normalized();
                if (nn.Dot(n) < 0f) nn = -nn;
                Vector3 F(float u, float t) => Spire(side, u, a + (e - a) * t);
                for (int k = 0; k < 4; k++)
                {
                    float t0 = k / 4f, t1 = (k + 1) / 4f;
                    b.Fan(Rich ? Slate.Darkened(0.3f) : w.Snow ? BuildingMesher.RoofSnow : Slate, nn, [F(0, t0), F(1, t0), F(1, t1), F(0, t1)]);
                    using (b.Of(Finish.Wood)) b.Fan(Palette.Wood.Darkened(0.2f), -nn, [F(0, t0) - nn * 0.05f, F(1, t0) - nn * 0.05f, F(1, t1) - nn * 0.05f, F(0, t1) - nn * 0.05f]);
                    w.Solid.Fan(Slate, nn, [F(0, t0), F(1, t0), F(1, t1), F(0, t1)]);
                }
                if (Rich) BuildingMesher.Tiles(b, F, _ => nn, _ => 0.02f, "slate", Slate, 80 + i + part * 7, !w.Snow, w.Snow ? 0.5f : 1f);
                if (w.Snow && Rich) BuildingMesher.SnowLay(b, F, nn, _ => 0.05f, 0.09f, part == 2 ? 1 : 2, 80 + i + part * 7);
                BuildingMesher.UseToon(b);
                if (part == 0)
                {
                    using (b.Of(Finish.Metal))
                    {
                        if (Rich) for (int k = 0; k < 9; k++) Turn(b, n * (Eaves - 0.02f) + Faces[i].U * (-2.2f + 0.55f * k) + Y * (H5 - 0.33f), Gold, 6, 0, 0, 0.05f, 0.06f, 0.03f, 0.16f, 0.05f, 0.2f, 0, 0.24f);
                    }
                }
                if (part == 1)
                {
                    var p = Spire(i, 0.5f, 0.31f) - n * 0.1f;
                    using (b.PushXf(new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.74f), p))) BuildingMesher.Dormer(b, Vector3.Zero, n, w.Snow ? Slate : Slate, "slate", White, 8 + i, w.Snow);
                    BuildingMesher.UseToon(b);
                }
                if (part == 2 && Rich)
                {
                    var path = new Vector3[7];
                    for (int k = 0; k < 7; k++) path[k] = Spire(i, 0, 0.02f + 0.155f * k);
                    var up = (n - Faces[i].U + Y * 0.6f).Normalized();
                    BuildingMesher.RidgeCaps(b, path, up, w.Snow ? BuildingMesher.RoofSnow : Slate.Lightened(0.1f), i, 0.1f);
                }
            }
            if (part == 0) using (b.Of(Finish.Metal)) Band4(b, Eaves + 0.06f, H5 - 0.05f, 0.14f, 0.16f, Gold, 0.03f);
        }

        static void Vane(Work w)
        {
            var b = w.B;
            using (b.Of(Finish.Metal)) Turn(b, V(0, Tip - 0.35f, 0), Gold, 10, 0.2f, -0.1f, 0.2f, 0.1f, 0.08f, 0.3f, 0.17f, 0.5f, 0.17f, 0.62f, 0.06f, 0.75f, 0, 0.8f);
            BuildingMesher.Weathercock(b, V(0, Tip + 0.35f, 0), X);
        }

        // ------------------------------------------------------------------ finished

        /// <summary>The ladder up the back to the gallery.</summary>
        static void Climb(Work w)
        {
            var b = w.B;
            const float z = 3.18f;
            foreach (int s in Sides) b.Beam(V(s * 0.27f, 0, z), V(s * 0.27f, H3 + 1.05f, z), 0.06f, 0.08f, Dark);
            for (int i = 0; i < 32; i++) { float y = 0.3f + i * 0.3f; b.Cylinder(V(-0.27f, y, z), V(0.27f, y, z), 0.024f, 0.024f, Light, N(6, 4)); }
            using (b.Of(Finish.Metal)) foreach (var (y, to) in new[] { (1.6f, A1), (4.4f, A1), (7.2f, A2) }) foreach (int s in Sides) b.Beam(V(s * 0.27f, y, z), V(s * 0.27f, y, to), 0.05f, 0.05f, Iron);
            w.Ladders.Add((V(0, 0.02f, z + 0.36f), V(0, H3 + 0.06f, z + 0.36f), V(0, H3 + 0.08f, 2.42f), "ladder"));
        }

        /// <summary>What it stands in: paving, lamps, beds of flowers, bunting.</summary>
        static void Square(Work w)
        {
            var b = w.B;
            using (b.Of(Finish.Stone))
                for (int i = -6; i < 6; i++)
                    for (int j = -6; j < 6; j++)
                    {
                        float x = i * 0.92f + 0.46f, z = j * 0.92f + 0.46f;
                        if (Mathf.Abs(x) < 2.5f && Mathf.Abs(z) < 2.5f || new Vector2(x, z).Length() > 5.7f) continue;
                        b.Box(V(x, 0.0f, z), V(0.88f, 0.1f, 0.88f), Vary(w.Snow ? StoneC.Lerp(SnowC, 0.5f) : Mix(Palette.Hex("#cdbfa6"), StoneC, H(i + 20, j)), 7, i * 13 + j + 90, 0.1f));
                    }
            foreach (int sx in Sides)
            {
                foreach (int sz in Sides)
                {
                    using (b.PushXf(V(sx * 4.6f, 0.05f, sz * 4.6f))) PropMeshes.Build(b, "lamp_post", -1, 11 + sx + 2 * sz);
                    BuildingMesher.UseToon(b);
                    w.Lamps.Add(V(sx * 4.6f, 2.5f, sz * 4.6f));
                    w.Box(sx * 4.6f, 1.2f, sz * 4.6f, 0.36f, 2.4f, 0.36f);
                }
                using (b.Of(Finish.Stone)) b.RoundBox(V(sx * 3.5f, 0.2f, -3.15f), V(1.4f, 0.36f, 0.9f), 0.08f, StoneC, 2);
                b.Lump(V(sx * 3.5f, 0.36f, -3.15f), V(0.6f, 0.14f, 0.36f), w.Snow ? SnowC : Palette.LeafDark, 3, N(2, 1), 0.12f);
                w.Box(sx * 3.5f, 0.2f, -3.15f, 1.4f, 0.4f, 0.9f);
                if (!w.Snow) for (int k = 0; k < N(18, 8); k++) { float a = k * 2.4f, r = 0.1f + 0.05f * Mathf.Pow(k, 0.8f); Blooms(b, V(sx * 3.5f + Mathf.Cos(a) * r * 1.3f, 0.48f, -3.15f + Mathf.Sin(a) * r * 0.8f), V(Mathf.Cos(a) * 0.2f, 1, Mathf.Sin(a) * 0.2f), 0.085f, FieldFlowers[k % 4 + 1], k); }
                Bunting(b, V(sx * 2.96f, H3 + 0.9f, -2.96f), V(sx * 4.6f, 2.5f, -4.6f), 1.1f, 9, new[] { Red, Gold, White, Blue });
            }
        }
    }
}
