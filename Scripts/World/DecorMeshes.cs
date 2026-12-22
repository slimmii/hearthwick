// The big things that stand about in the valley (sketched in tools/blender_sketch/decorlook.py; WorldDecor puts them there,
// with their collision and lights): the barn and the shepherd's hut here, the lighthouse, the sailing boats, the harbour's
// crane, piers and bridges in DecorMeshes.Coast.cs. All about their middle on the ground (y = 0), their fronts at -Z, made of
// the props' and the houses' parts (PropMeshes.Kit.cs, BuildingMesher.Dress.cs). The windmill, which one walks into, is
// WorldDecor.MillLook.cs.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.World
{
    public static partial class DecorMeshes
    {
        static readonly bool Rich = Fittings.Rich;
        static readonly int[] Sides = { -1, 1 };
        static readonly Vector3 X = Vector3.Right, Y = Vector3.Up, Z = Vector3.Back, Fwd = Vector3.Forward;
        internal static readonly Color White = Palette.Hex("#f6efe0"), Red = Palette.Hex("#d9553f"), Green = Palette.Hex("#3f8a6a"), Hay = Palette.Hex("#e3bd5a"), Hemp = Palette.Hex("#b08a5a"), Honey = Palette.Hex("#e8a33a"), SlateC = Palette.Hex("#5a6378"),
            Iron = Palette.Hex("#474a54"), Dark = Palette.WoodDark, Wood = Palette.Wood, Pale = Palette.WoodLight, Shadow = Palette.Hex("#4a2d22"), Sky = Palette.Hex("#4f6bd8");

        static float H(int a, int b) => Faceted.H(a, b);
        static int N(int rich, int plain) => Rich ? rich : plain;
        internal static Transform3D Turned(Vector3 axis, float angle, Vector3 at) => new(new Basis(axis, angle), at);

        /// <summary>A window on a face, p the middle of its sill: its lights, a frame, leads, shutters (null: none), a box of flowers.
        /// o: how far its glass stands out of the face.</summary>
        internal static void Window(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float w, float h, int seed, Color frame, Color? shutter, bool box, float o = 0.03f)
        {
            b.Use(Mat.NightGlow);
            b.Slab(p + Y * (h * 0.5f) + n * (o - 0.01f), u, n, V(w, h, 0.02f), Rich ? BuildingMesher.WindowLight(seed) : Palette.Glass, true);
            b.Use(Mat.Toon);
            foreach (int s in Sides)
            {
                b.Slab(p + u * (s * (w * 0.5f + 0.045f)) + Y * (h * 0.5f) + n * (o + 0.01f), u, n, V(0.09f, h + 0.1f, 0.09f), frame, true);
                b.Slab(p + Y * (s < 0 ? -0.05f : h + 0.045f) + n * (o + (s < 0 ? 0.04f : 0.02f)), u, n, V(w + (s < 0 ? 0.32f : 0.24f), 0.09f, s < 0 ? 0.17f : 0.11f), frame, true);
            }
            if (!Rich) { b.Slab(p + Y * (h * 0.5f) + n * (o + 0.012f), u, n, V(0.05f, h, 0.02f), frame, true); return; }
            BuildingMesher.Panes(b, p, u, n, w, h, o + 0.003f, seed, true);
            BuildingMesher.WindowDress(b, p, u, n, w, h, o - 0.02f, seed, shutter ?? Red, shutter == null ? 0f : w * 0.52f, shutter == null ? 0f : w * 0.52f, box, InSnow);
        }

        /// <summary>A lantern on a wall (simple shapes: its glass).</summary>
        internal static void WallLamp(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n)
        {
            if (Rich) { BuildingMesher.WallLantern(b, p, u, n); return; }
            b.Slab(p + n * 0.13f + Y * 0.12f, u, n, V(0.05f, 0.05f, 0.26f), Iron, true);
            b.Use(Mat.NightGlow); b.Slab(p + n * 0.26f - Y * 0.02f, u, n, V(0.14f, 0.2f, 0.14f), Palette.Glass, true); b.Use(Mat.Toon);
        }

        // ------------------------------------------------------------------ the barn

        public const float BarnW = 7f, BarnL = 9f, BarnFoot = 0.55f, BarnWall = 3.6f, BarnRidge = 6.7f;

        /// <summary>The barn by the fields: boards and white posts on a foot of field stones, a swept roof of slates with a louvred lantern on
        /// it, great cross-braced doors up a ramp, hay tumbling out of the loft under its hoist.</summary>
        public static void Barn(MeshBuilder b, bool snow)
        {
            const float hw = BarnW / 2, hl = BarnL / 2, y0 = BarnFoot, wh = BarnWall, rg = BarnRidge;
            Color red = Palette.Hex("#b8432f"), doors = Green;
            b.Box(V(0, y0 + wh / 2, 0), V(BarnW - 0.06f, wh, BarnL - 0.06f), red.Darkened(Rich ? 0.4f : 0f));
            using (b.Of(Finish.Stone)) b.Box(V(0, 0.05f, 0), V(BarnW + 0.1f, 1f, BarnL + 0.1f), BuildingMesher.StoneMortar);
            if (Rich)
            {
                ReadOnlySpan<float> rows = [-0.4f, -0.08f, 0.24f, 0.56f];
                foreach (int s in Sides)
                {
                    BuildingMesher.StoneRun(b, q => (V(s * (q - hw - 0.06f), 0, s * (hl + 0.05f)), X * s, Z * s), 0, BarnW + 0.12f, rows, 61 + s, 0.1f, 0.4f, 0.85f);
                    BuildingMesher.StoneRun(b, q => (V(s * (hw + 0.05f), 0, -s * (q - hl - 0.06f)), Z * -s, X * s), 0, BarnL + 0.12f, rows, 71 + s, 0.1f, 0.4f, 0.85f);
                }
            }
            // boards: up into the gables, along the sides
            float Top(float x) => y0 + wh + (rg - y0 - wh) * (1f - Mathf.Abs(x) / hw) - 0.05f;
            using (b.Of(Finish.Wood))
                foreach (int s in Sides)
                {
                    int n = N(24, 2);
                    for (int i = 0; i < n; i++)
                    {
                        float a = -hw + BarnW * i / n + (Rich ? 0.007f : 0f), e = -hw + BarnW * (i + 1) / n - (Rich ? 0.007f : 0f), z = s * (hl + 0.02f);
                        b.Fan(Vary(red, 4 + s, i, 0.2f), Z * s, [V(a, y0, z), V(e, y0, z), V(e, Top(e), z), V(a, Top(a), z)]);
                    }
                    if (Rich) b.Fan(red.Darkened(0.55f), Z * s, [V(-hw, y0, s * hl), V(hw, y0, s * hl), V(hw, Top(hw), s * hl), V(0, Top(0), s * hl), V(-hw, Top(hw), s * hl)]);
                    Palings(b, V(s * (hw + 0.005f), y0 + wh / 2, 0), Z, X * s, BarnL, wh, 0.05f, 30, red, 9 + s);
                }
            foreach (int sx in Sides)
            {
                foreach (int sz in Sides) b.RoundBox(V(sx * hw, y0 + wh / 2, sz * hl), V(0.26f, wh + 0.1f, 0.26f), 0.04f, White, 1);
                foreach (float z in new[] { -1.5f, 1.5f }) b.RoundBox(V(sx * (hw + 0.03f), y0 + wh / 2, z), V(0.12f, wh, 0.2f), 0.03f, White, 1);
                b.RoundBox(V(sx * (hw + 0.04f), y0 + 1.2f, 0), V(0.1f, 0.16f, BarnL), 0.03f, White, 1);
                b.RoundBox(V(sx * (hw + 0.05f), y0 + wh - 0.1f, 0), V(0.16f, 0.2f, BarnL), 0.03f, White, 1);
                foreach (int s in Sides)
                {
                    b.Beam(V(sx * (hw + 0.035f), y0 + 1.3f, s * (hl - 0.15f)), V(sx * (hw + 0.035f), y0 + wh - 0.2f, s * (hl - 0.95f)), 0.13f, 0.08f, White);
                    b.Beam(V(sx * (hw + 0.035f), y0 + 1.3f, s * 1.65f), V(sx * (hw + 0.035f), y0 + wh - 0.2f, s * 2.35f), 0.13f, 0.08f, White);
                }
                foreach (float z in new[] { -3f, 0f, 3f }) Window(b, V(sx * (hw + 0.03f), y0 + 1.72f, z), Z * sx, X * sx, 0.72f, 0.9f, (int)(z * 3f) + sx + 40, White, doors, true);
            }
            foreach (int sz in Sides) b.RoundBox(V(0, y0 + wh, sz * (hl + 0.05f)), V(BarnW + 0.1f, 0.2f, 0.14f), 0.03f, White, 1);
            BarnDoors(b, doors, hl, y0);
            // the back: a small door and a window
            Palings(b, V(-1.4f, y0 + 1.05f, hl + 0.05f), X, Z, 1.05f, 2.1f, 0.06f, 4, doors, 17);
            foreach (int s in Sides) b.RoundBox(V(-1.4f + s * 0.6f, y0 + 1.08f, hl + 0.06f), V(0.14f, 2.2f, 0.12f), 0.03f, White, 1);
            b.RoundBox(V(-1.4f, y0 + 2.2f, hl + 0.06f), V(1.4f, 0.16f, 0.14f), 0.03f, White, 1);
            Knob(b, V(-1.05f, y0 + 1.05f, hl + 0.09f));
            using (b.Of(Finish.Stone)) b.RoundBox(V(-1.4f, 0.26f, hl + 0.42f), V(1.3f, 0.5f, 0.7f), 0.06f, Palette.Stone, 1);
            Window(b, V(1.5f, y0 + 1.5f, hl + 0.03f), X, Z, 0.8f, 0.9f, 55, White, doors, true);
            Window(b, V(0, y0 + wh + 0.55f, hl + 0.03f), X, Z, 0.7f, 0.8f, 57, White, null, false);

            b.Use(Mat.Toon);
            BuildingMesher.SweptGable(b, hw + 0.75f, y0 + wh - 0.5f, rg - y0 - wh + 0.55f, -hl - 0.62f, hl + 0.62f, "slate", SlateC, Dark, 21, 0.32f, 0.1f, snow, 0.2f);
            // the lantern on the ridge, louvred, with the cock on it
            using (b.PushXf(V(0, 0, 0.6f)))
            {
                b.RoundBox(V(0, 6.95f, 0), V(1f, 0.8f, 1f), 0.03f, White, 1);
                for (int a = 0; a < 4; a++)
                    using (b.PushXf(Turned(Y, a * Mathf.Pi / 2f, V(0, 6.98f, 0))))
                        for (int k = 0; k < N(4, 1); k++) b.Beam(V(-0.36f, Rich ? -0.22f + k * 0.15f : 0f, -0.52f), V(0.36f, Rich ? -0.22f + k * 0.15f : 0f, -0.52f), Rich ? 0.1f : 0.5f, 0.03f, Tone(doors, 0.1f * (k & 1)));
                BuildingMesher.SweptGable(b, 0.72f, 7.3f, 0.7f, -0.72f, 0.72f, "slate", SlateC, White, 5, 0.1f, 0.05f, snow, 0.1f, 0.7f);
                BuildingMesher.Weathercock(b, V(0, 7.95f, 0), Z);
            }
            // a spare wheel leaning by the door, a climber up a corner
            using (b.PushXf(new Transform3D(new Basis(X, 1.36f) * new Basis(Y, 0.3f), V(2.75f, 0.62f, -hl - 0.28f)))) CartWheel(b, 0.62f, 0.09f, 10, Wood);
            if (Rich) BuildingMesher.Vine(b, q => (V(hw + 0.1f, 0, hl - 0.5f - q), Fwd, X), 0f, 0.02f, 3.7f, 12, (q, y) => y < 1.5f || q < 0.75f, -1f, 9f, 0.06f, snow);
            b.Use(Mat.Toon);
        }

        static void BarnDoors(MeshBuilder b, Color doors, float hl, float y0)
        {
            const float dh = 2.95f;
            float z = -hl - 0.07f;
            foreach (int s in Sides)
            {
                Palings(b, V(s * 0.82f, y0 + dh / 2 - 0.05f, z), X, Fwd, 1.6f, dh - 0.1f, 0.06f, 6, doors, 13 + s);
                foreach (float y in new[] { 0.18f, 1.45f, dh - 0.2f }) b.RoundBox(V(s * 0.82f, y0 + y, z - 0.05f), V(1.56f, 0.17f, 0.06f), 0.02f, White, 1);
                foreach (var (y1, y2) in new[] { (0.26f, 1.37f), (1.53f, dh - 0.28f) })
                {
                    b.Beam(V(s * 0.1f, y0 + y1, z - 0.045f), V(s * 1.52f, y0 + y2, z - 0.045f), 0.13f, 0.05f, White);
                    b.Beam(V(s * 1.52f, y0 + y1, z - 0.05f), V(s * 0.1f, y0 + y2, z - 0.05f), 0.13f, 0.05f, White);
                }
                b.RoundBox(V(s * 1.72f, y0 + dh / 2, z), V(0.18f, dh + 0.1f, 0.16f), 0.03f, Dark, 1);
                if (Rich) using (b.Of(Finish.Metal))
                {
                    Rod(b, 0.022f, Iron, V(s * 0.13f, y0 + 1.75f, z - 0.08f), V(s * 0.13f, y0 + 1.72f, z - 0.15f), V(s * 0.13f, y0 + 1.4f, z - 0.15f), V(s * 0.13f, y0 + 1.37f, z - 0.08f));
                    foreach (float y in new[] { 0.35f, dh - 0.4f }) Loft(b, Iron, 5, new[] { V(s * 1.64f, y0 + y, z - 0.09f), V(s * 1.2f, y0 + y, z - 0.09f), V(s * 0.95f, y0 + y + 0.08f, z - 0.09f) }, new[] { 0.03f, 0.03f, 0.01f }, 0.5f);
                }
                WallLamp(b, V(s * 2.12f, y0 + 2.5f, -hl - 0.03f), X, Fwd);
            }
            b.RoundBox(V(0, y0 + dh + 0.08f, z - 0.02f), V(3.75f, 0.24f, 0.24f), 0.04f, Dark, 1);
            if (Rich)
            {
                // a horseshoe, its luck kept in
                var shoe = new Vector3[10];
                for (int i = 0; i < 10; i++) { float a = Mathf.Pi - 0.6f + (Mathf.Pi + 1.2f) * i / 9f; shoe[i] = V(0.11f * Mathf.Cos(a), y0 + dh + 0.38f + 0.13f * Mathf.Sin(a), z - 0.03f); }
                using (b.Of(Finish.Metal)) b.Sweep(shoe, Same(0.018f, 10), Same(0.03f, 10), Iron, 6);
            }
            using (b.PushXf(Turned(X, -0.28f, V(0, 0.27f, -hl - 0.85f)))) Boards(b, Vector3.Zero, V(3.45f, 0.09f, 1.75f), 10, Pale, 3, false, 0.012f);

            // the loft's door, arched, the hay that will not stay in, the hoist over it
            const float ly = 4.35f;
            int m = N(8, 4);
            Span<Vector3> hole = stackalloc Vector3[m + 3];
            hole[0] = V(-0.7f, ly, z + 0.03f); hole[m + 2] = V(0.7f, ly, z + 0.03f);
            var frame = new Vector3[m + 3];
            frame[0] = V(-0.76f, ly - 0.02f, z - 0.02f); frame[m + 2] = V(0.76f, ly - 0.02f, z - 0.02f);
            for (int i = 0; i <= m; i++)
            {
                float a = Mathf.Pi * i / m;
                hole[i + 1] = V(-0.7f * Mathf.Cos(a), ly + 0.8f + 0.45f * Mathf.Sin(a), z + 0.03f);
                frame[i + 1] = V(-0.76f * Mathf.Cos(a), ly + 0.8f + 0.5f * Mathf.Sin(a), z - 0.02f);
            }
            b.Fan(Shadow, Fwd, hole);
            using (b.Of(Finish.Wood)) b.Sweep(frame, Same(0.07f, m + 3), Same(0.08f, m + 3), White, N(6, 4), up: new[] { Fwd });
            b.RoundBox(V(0, ly - 0.06f, z - 0.08f), V(1.8f, 0.12f, 0.34f), 0.03f, White, 1);
            using (b.Of(Finish.Straw))
            {
                b.Lump(V(0, ly + 0.28f, z - 0.02f), V(0.62f, 0.42f, 0.3f), Hay, 5, N(2, 0), 0.14f);
                for (int k = 0; k < N(80, 0); k++)
                {
                    float a = H(k, 1) * 5.4f - 2.7f;
                    var e = V((H(k, 2) - 0.5f) * 1.15f, ly + 0.05f + 0.55f * H(k, 3), z - 0.2f);
                    b.Blade(e, e + V(Mathf.Sin(a) * 0.25f, -0.12f - 0.3f * H(k, 4), -0.12f - 0.12f * H(k, 5)), 0.018f, Vary(Hay, 6, k, 0.25f), 0.1f, 1);
                }
                for (int k = 0; k < N(18, 0); k++)
                {
                    var e = V((H(k, 7) - 0.5f) * 0.9f, ly - 0.1f, z - 0.24f);
                    b.Blade(e, e + V((k & 1) == 0 ? 0.1f : -0.1f, -0.35f - 0.3f * H(k, 8), 0.02f), 0.016f, Vary(Hay, 9, k, 0.2f), 0.05f, 1);
                }
            }
            b.Beam(V(0, 6.02f, -hl + 0.4f), V(0, 6.02f, -hl - 1.35f), 0.16f, 0.2f, Dark);
            Rod(b, 0.05f, Dark, V(0, 5.6f, -hl - 0.05f), V(0, 5.8f, -hl - 0.4f), V(0, 5.95f, -hl - 0.8f));
            b.TurnedX(V(0, 5.72f, -hl - 1.2f), 1f, new Vector2[] { new(0, -0.05f), new(0.17f, -0.05f), new(0.17f, -0.03f), new(0.13f, 0), new(0.17f, 0.03f), new(0.17f, 0.05f), new(0, 0.05f) }, Wood, N(14, 8));
            b.Rope(new[] { V(0, 5.72f, -hl - 1.36f), V(0, 4.8f, -hl - 1.36f), V(0, 3.95f, -hl - 1.36f) }, 0.02f, Hemp, N(5, 3));
            using (b.Of(Finish.Metal)) Loft(b, Iron, 6, new[] { V(0, 3.95f, -hl - 1.36f), V(0, 3.82f, -hl - 1.36f), V(0.08f, 3.76f, -hl - 1.36f), V(0.1f, 3.86f, -hl - 1.36f) }, new[] { 0.02f, 0.022f, 0.02f, 0.006f });
        }

        // ------------------------------------------------------------------ the shepherd's hut

        /// <summary>The shepherd's hut on its wheels: painted boards under a bowed roof, flowers painted along its sides, a stable door with
        /// its upper half open, steps, a stove pipe, a crook by the door.</summary>
        public static void ShepherdHut(MeshBuilder b, bool snow)
        {
            const float len = 3.4f, w = 1.9f, fy = 0.75f, wh = 1.5f, hw = w / 2, hl = len / 2;
            Color paint = Green, cream = Palette.Hex("#f4e6c8");
            b.Box(V(0, fy + wh / 2, 0), V(w - 0.06f, wh, len - 0.06f), paint.Darkened(Rich ? 0.3f : 0f));
            foreach (int sx in Sides)
            {
                Palings(b, V(sx * hw, fy + wh / 2, 0), Z, X * sx, len, wh, 0.045f, 12, paint, 2 + sx);
                b.RoundBox(V(sx * (hw + 0.02f), fy + 0.42f, 0), V(0.06f, 0.08f, len + 0.04f), 0.02f, cream, 1);
                b.RoundBox(V(sx * (hw + 0.03f), fy + wh - 0.05f, 0), V(0.09f, 0.12f, len + 0.1f), 0.03f, cream, 1);
                for (int i = 0; i < 9; i++) Rosette(b, V(sx * (hw + 0.03f), fy + 0.22f, -hl + 0.22f + i * (len - 0.44f) / 8f), Z, X * sx, 0.078f, (i % 3) switch { 0 => Honey, 1 => Palette.Hex("#e0546a"), _ => cream }, Red);
                foreach (int sz in Sides) b.RoundBox(V(sx * hw, fy + wh / 2, sz * hl), V(0.12f, wh + 0.06f, 0.12f), 0.03f, cream, 1);
                Window(b, V(sx * (hw + 0.03f), fy + 0.64f, 0.3f), Z, X * sx, 0.6f, 0.56f, 4 + sx, cream, Red, true);
            }
            b.RoundBox(V(0, fy - 0.06f, 0), V(w + 0.12f, 0.14f, len + 0.12f), 0.03f, Dark, 1);
            foreach (int s in Sides) b.RoundBox(V(s * 0.45f, fy - 0.2f, 0), V(0.12f, 0.18f, len - 0.1f), 0.03f, Dark.Darkened(0.1f), 1);

            // the roof: sheets bent over from side to side, a painted rim
            Vector3 Arc(float t, float r) => V(-Mathf.Cos(Mathf.Pi * t) * (hw + 0.2f) * r, fy + wh - 0.04f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * t)), 0.85f) * 0.62f * r, 0);
            int m = N(14, 7);
            var tin = snow ? SnowC : Palette.Hex("#6f7f95");
            foreach (int sz in Sides)
            {
                Span<Vector3> end = stackalloc Vector3[m + 1];
                var rim = new Vector3[m + 1];
                for (int i = 0; i <= m; i++) { end[i] = Arc(i / (float)m, 0.86f) + Z * (sz * (hl + 0.005f)); rim[i] = Arc(i / (float)m, 1f) + Z * (sz * (hl + 0.2f)); }
                b.Fan(cream, Z * sz, end);
                using (b.Of(Finish.Wood)) b.Sweep(rim, Same(0.09f, m + 1), Same(0.055f, m + 1), Red, N(6, 4), up: new[] { Z });
                Rosette(b, V(0, fy + wh + 0.22f, sz * (hl + 0.01f)), X, Z * sz, 0.15f, Honey, Red, 8);
                if (Rich) foreach (int q in Sides) BuildingMesher.LeafOn(b, V(q * 0.2f, fy + wh + 0.18f, sz * (hl + 0.012f)), V(q, -0.1f, 0), Z * sz, 0.4f, Palette.Leaf);
            }
            for (int i = 0; i < N(9, 1); i++)
            {
                float z0 = -hl - 0.2f + (len + 0.4f) * i / N(9, 1), z1 = -hl - 0.2f + (len + 0.4f) * (i + 1) / N(9, 1);
                var g = new Vector3[4, m + 1];
                for (int k = 0; k <= m; k++)
                {
                    float t = k / (float)m;
                    g[0, k] = Arc(t, 1f) + Z * z0; g[1, k] = Arc(t, 1.035f) + Z * (z0 + 0.012f); g[2, k] = Arc(t, 1.035f) + Z * (z1 - 0.05f); g[3, k] = Arc(t, 1f) + Z * z1;
                }
                using (b.Of(snow ? Finish.Plain : Finish.Metal)) b.Grid(g, Vary(tin, 6, i, snow ? 0.02f : 0.12f), inside: (_, _) => V(0, fy + wh, (z0 + z1) / 2));
            }

            // wheels, axles, springs, the shafts it is drawn by
            foreach (float z in new[] { -1.09f, 1.09f })
            {
                b.Beam(V(-hw - 0.1f, 0.42f, z), V(hw + 0.1f, 0.42f, z), 0.1f, 0.12f, Dark);
                foreach (int sx in Sides)
                {
                    using (b.PushXf(Turned(Z, Mathf.Pi / 2f, V(sx * (hw + 0.08f), 0.42f, z)))) CartWheel(b, 0.42f, 0.08f, 8, Honey);
                    if (Rich) using (b.Of(Finish.Metal)) Rod(b, 0.03f, Iron, V(sx * 0.5f, 0.58f, z - 0.24f), V(sx * 0.5f, 0.46f, z), V(sx * 0.5f, 0.58f, z + 0.24f));
                }
            }
            foreach (int s in Sides) Loft(b, Pale, 7, new[] { V(s * 0.36f, 0.52f, -hl + 0.1f), V(s * 0.2f, 0.4f, -hl - 0.6f), V(0, 0.16f, -hl - 1.45f) }, new[] { 0.05f, 0.045f, 0.04f });
            Rod(b, 0.035f, Dark, V(-0.18f, 0.16f, -hl - 1.48f), V(0, 0.17f, -hl - 1.5f), V(0.18f, 0.16f, -hl - 1.48f));

            // the front
            float zf = -hl - 0.03f;
            Palings(b, V(0, fy + wh / 2, zf + 0.01f), X, Fwd, w - 0.12f, wh, 0.04f, 9, paint, 8);
            b.Slab(V(0, fy + 0.735f, zf - 0.02f), X, Fwd, V(0.8f, 1.37f, 0.02f), Shadow, true);
            Palings(b, V(0, fy + 0.36f, zf - 0.05f), X, Fwd, 0.8f, 0.64f, 0.05f, 4, Red, 3);
            b.Beam(V(-0.36f, fy + 0.1f, zf - 0.085f), V(0.36f, fy + 0.62f, zf - 0.085f), 0.07f, 0.03f, cream);
            b.RoundBox(V(0, fy + 0.69f, zf - 0.07f), V(0.84f, 0.07f, 0.14f), 0.02f, cream, 1);
            using (b.PushXf(Turned(Y, -1.95f, V(0.42f, fy + 1.07f, zf - 0.05f))))
            {
                Palings(b, V(-0.39f, 0, 0), X, Fwd, 0.77f, 0.66f, 0.045f, 4, Red, 5);
                foreach (int s in Sides) b.Fan(Red.Darkened(0.55f), Z * s, [V(-0.4f, 0.16f, s * 0.026f), V(-0.48f, 0.06f, s * 0.026f), V(-0.4f, -0.08f, s * 0.026f), V(-0.32f, 0.06f, s * 0.026f)]);
            }
            foreach (int s in Sides) b.RoundBox(V(s * 0.45f, fy + 0.74f, zf - 0.04f), V(0.1f, 1.48f, 0.1f), 0.02f, cream, 1);
            b.RoundBox(V(0, fy + 1.46f, zf - 0.04f), V(1.02f, 0.1f, 0.12f), 0.02f, cream, 1);
            for (int i = 0; i < 3; i++) b.RoundBox(V(0, 0.15f + i * 0.22f, zf - 0.72f + i * 0.2f), V(0.86f, 0.06f, 0.28f), 0.015f, Tone(Pale, 0.08f * i), 1);
            foreach (int s in Sides) b.Beam(V(s * 0.4f, 0, zf - 0.86f), V(s * 0.4f, 0.72f, zf - 0.18f), 0.05f, 0.14f, Dark);
            WallLamp(b, V(-0.68f, fy + 1.25f, zf - 0.01f), X, Fwd);
            Rod(b, 0.018f, Pale, V(0.74f, 0.1f, zf - 0.14f), V(0.72f, 1f, zf - 0.1f), V(0.7f, 1.72f, zf - 0.07f), V(0.74f, 1.86f, zf - 0.07f), V(0.84f, 1.86f, zf - 0.07f), V(0.87f, 1.76f, zf - 0.07f));

            // the stove's pipe in its flashing, a cap on it; a milk can by the wheel
            using (b.Of(Finish.Metal))
            {
                Turn(b, V(0.5f, fy + wh + 0.3f, 1f), Iron, 10, 0.17f, 0, 0.15f, 0.06f, 0.09f, 0.1f, 0.09f, 0.62f, 0.12f, 0.64f, 0.12f, 0.7f, 0.09f, 0.72f, 0.09f, 0.84f);
                Turn(b, V(0.5f, fy + wh + 1.14f, 1f), Iron, 10, 0.05f, 0, 0.05f, 0.08f, 0.2f, 0.08f, 0.19f, 0.12f, 0.05f, 0.24f, 0, 0.25f);
                var can = Palette.Hex("#aeb6bf"); var p = V(-1.35f, 0, -1.6f);
                Turn(b, p, can, 14, 0, 0, 0.15f, 0, 0.16f, 0.03f, 0.16f, 0.3f, 0.14f, 0.36f, 0.08f, 0.44f, 0.08f, 0.5f, 0.11f, 0.51f, 0.11f, 0.55f, 0.05f, 0.58f, 0, 0.59f);
                if (Rich) foreach (int s in Sides) Rod(b, 0.012f, can.Darkened(0.15f), p + V(s * 0.155f, 0.28f, 0), p + V(s * 0.21f, 0.3f, 0), p + V(s * 0.2f, 0.38f, 0), p + V(s * 0.12f, 0.4f, 0));
            }
            if (!Rich) return;
            for (int i = 0; i < 9; i++)
            {
                float a = 0.7f * i; var p = V(Mathf.Cos(a) * 1.15f, 0, 0.3f + Mathf.Sin(a) * 1.7f);
                Tuft(b, p, 0.2f + 0.12f * H(3, i), i);
                if (i % 2 == 0) Bloom(b, p + V(0.1f, 0, 0.05f), 0.25f, FieldFlowers[i % 6], 0, i);
            }
        }
    }
}
