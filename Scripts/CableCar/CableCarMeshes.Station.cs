// The cable car's stations (sketched in tools/blender_sketch/cablelook.py): a chalet over a middle platform between the
// cabins' bays. Its back is a house's front (a foot of field stones, plaster in timbers, leaded windows with shutters and
// flowers, the door under an arch, the line's name on a carved board, a balcony full of flowers over it), its gables are of
// pointed boards with a clock at the one end and the valley's arms at the other, horns crossed over them, a turret with a
// weathercock on the tiles; inside the iron bullwheel lies under the rafters, and the ropes leave by the open mouth at -Z.
// The valley's stands on a plinth of field stones with steps down from its door, the summit's on stilts over the drop.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.CableCar
{
    public static partial class CableCarMeshes
    {
        /// <summary>A station about its platform's middle (y = 0), its mouth at -Z, its door at +Z. The valley's stands on a
        /// stone plinth down to the ground (steps from its door), the summit's on stilts (ground(x, z): the ground's height
        /// under a point, less the platform's). snow: it stands in the snow.</summary>
        public static void Station(MeshBuilder b, bool summit, Func<float, float, float> ground, bool snow = false)
        {
            Platform(b);
            if (summit) Stilts(b, ground); else Plinth(b, ground, snow);
            Frame(b, snow);
            BackWall(b, summit ? 41 : 23, snow);
            Balcony(b, summit ? 47 : 29, snow);
            Hall(b);
            HallRoof(b, summit ? 53 : 31, snow);
            Bullwheel(b);
            Mouth(b);
            b.Use(Mat.Toon);
            b.UvScale = 1f;
        }

        static Color Shade(Color c, int seed, int k, float by) { float h = (Faceted.H(seed, k) - 0.5f) * by; return h >= 0 ? c.Lightened(h) : c.Darkened(-h); }

        static void Platform(MeshBuilder b)
        {
            const float hw = HallHalfW, hl = HallHalfL;
            Color lt = Palette.WoodLight;
            // the platform's boards across it, a stone edge along each bay; the walks along the walls, the bays a step down
            b.Box(V(0, -0.17f, 0), V(3.48f, 0.26f, 2 * hl), lt.Darkened(0.45f));
            int n = 20;
            using (b.Of(Finish.Wood))
                for (int k = 0; k < n; k++) b.Box(V(0, -0.025f, -hl + (k + 0.5f) * 2 * hl / n), V(3.5f, 0.05f, 2 * hl / n - 0.014f), Shade(lt, 3, k, 0.18f), bottom: false);
            foreach (float sx in Sides)
            {
                if (Rich)
                    for (int k = 0; k < 12; k++) b.RoundBox(V(sx * 1.78f, -0.13f, -hl + (k + 0.5f) * hl / 6), V(0.16f, 0.28f, hl / 6 - 0.012f), 0.025f, Shade(Palette.Stone, 5, k * 2 + (int)sx, 0.16f), 1);
                else b.Box(V(sx * 1.78f, -0.12f, 0), V(0.12f, 0.3f, 2 * hl), Palette.Stone);
                b.Box(V(sx * (Gauge / 2), -0.62f, 0), V(2.6f, 0.2f, 2 * hl), Palette.Wood.Darkened(0.35f));
                b.Box(V(sx * hw, -0.205f, 0), V(0.16f, 0.37f, 2 * hl), Palette.Wood.Darkened(0.3f));
                using (b.Of(Finish.Wood))
                {
                    for (int k = 0; k < 13; k++) b.Box(V(sx * (Gauge / 2 - 1.3f + 0.2f * (k + 0.5f)), -0.262f, 0), V(0.188f, 0.05f, 2 * hl), Shade(Palette.Wood.Darkened(0.12f), 7, k, 0.14f), bottom: false);
                    for (int k = 0; k < 3; k++) b.Box(V(sx * (hw - 0.8f + (k + 0.5f) * 0.8f / 3), -0.15f, 0), V(0.8f / 3 - 0.012f, 0.3f, 2 * hl), Shade(lt, 9, k, 0.14f));
                }
            }
        }

        /// <summary>The summit's: stilts down to the rock, braced where they are long, and a ramp of planks from the door onto the summit.</summary>
        static void Stilts(MeshBuilder b, Func<float, float, float> ground)
        {
            const float hw = HallHalfW, hl = HallHalfL;
            Color dk = Palette.WoodDark, wood = Palette.Wood;
            foreach (float sx in new[] { -1f, -0.35f, 0.35f, 1f })
                foreach (float sz in new[] { -1f, -0.33f, 0.33f, 1f })
                {
                    float x = sx * (hw - 0.2f), z = sz * (hl - 0.2f), g = ground(x, z);
                    if (g > -0.6f) continue;
                    using (b.Of(Finish.Wood)) b.Cylinder(V(x, g - 0.3f, z), V(x, -0.3f, z), 0.18f, 0.16f, dk, Rich ? 9 : 5);
                    b.RoundBox(V(x, g + 0.15f, z), V(0.7f, 0.55f, 0.7f), 0.1f, Shade(Palette.StoneDark, 11, (int)(x * 7 + z * 3), 0.2f), 2);
                    b.Cylinder(V(x, g + 0.4f, z), V(x, g + 0.55f, z), 0.2f, 0.2f, Fittings.Iron, 9);
                    if (g < -3f)
                    {
                        float bx = MathF.Abs(sx) < 1f ? x - sx * 1.6f : x, bz = z + 1.6f * (sz < 0 ? 1f : -1f);
                        b.RoundBeam(V(x, MathF.Max(g, -9f) + 0.8f, z), V(bx, -0.5f, bz), 0.15f, 0.15f, wood, 0.03f);
                    }
                    else if (g < -1.2f)
                        foreach (float s in Sides) b.Arch(V(x, -1.3f, z), V(s, 0, 0), 0.8f, 0.85f, 0.06f, 0.08f, wood);
                }
            b.Box(V(0, -0.45f, 0), V(2 * hw, 0.2f, 2 * hl), dk);
            foreach (float sz in Sides) b.RoundBox(V(0, -0.45f, sz * hl), V(2 * hw + 0.3f, 0.36f, 0.24f), 0.05f, dk, 2);
            foreach (float sx in Sides) b.RoundBox(V(sx * hw, -0.45f, 0), V(0.24f, 0.36f, 2 * hl), 0.05f, dk, 2);
            // the ramp, a rope along each of its sides
            float gd = MathF.Min(-0.05f, ground(0, hl + RampRun));
            Vector3 a = V(0, -0.03f, hl), c = V(0, gd + 0.01f, hl + RampRun);
            b.Beam(a - V(0, 0.09f, 0), c - V(0, 0.09f, 0), 2.6f, 0.1f, Palette.WoodLight.Darkened(0.35f));
            for (int k = 0; k < 8; k++) b.Beam(a.Lerp(c, (k + 0.04f) / 8f), a.Lerp(c, (k + 0.96f) / 8f), 2.6f, 0.06f, Shade(Palette.WoodLight, 13, k, 0.2f));
            foreach (float sx in Sides)
            {
                Vector3 p0 = V(sx * 1.38f, 0, hl + 0.35f), p1 = c + V(sx * 1.38f, 0, -0.1f);
                foreach (var p in new[] { p0, p1 }) { b.TurnedPost(p - V(0, 0.4f, 0), 1.4f, 0.075f, dk, 8); b.Sphere(p + V(0, 1.05f, 0), 0.085f, Brass, 6, 9); }
                var rope = new Vector3[9];
                for (int k = 0; k <= 8; k++) { float t = k / 8f; rope[k] = p0.Lerp(p1, t) + V(0, 0.88f - 0.22f * 4f * t * (1f - t), 0); }
                b.Rope(rope, 0.026f, Palette.Hex("#d8c08a"));
            }
        }

        /// <summary>The valley's: a plinth of field stones down to the lowest ground under it, and steps from the door between stone cheeks
        /// with a pot of flowers on each.</summary>
        static void Plinth(MeshBuilder b, Func<float, float, float> ground, bool snow)
        {
            const float hw = HallHalfW, hl = HallHalfL;
            float lo = 0f;
            foreach (float sx in new[] { -1f, 0f, 1f })
                foreach (float sz in new[] { -1f, 0f, 1f }) lo = MathF.Min(lo, ground(sx * hw, sz * hl));
            float depth = -lo + 0.6f;
            b.Box(V(0, -0.3f - depth / 2, 0), V(2 * hw + 0.1f, depth, 2 * hl + 0.1f), Rich ? BuildingMesher.StoneMortar : Palette.Stone);
            if (Rich)
            {
                int rows = Math.Max(2, Mathf.CeilToInt(depth / 0.34f));
                var ys = new float[rows + 1];
                for (int k = 0; k <= rows; k++) ys[k] = -0.36f - depth * (1f - k / (float)rows) + (k > 0 && k < rows ? (Faceted.H(17, k) - 0.5f) * 0.1f : 0f);
                foreach (var (o, u, n, ln) in new[] { (V(-hw - 0.05f, 0, hl + 0.05f), Vector3.Right, Vector3.Back, 2 * hw + 0.1f), (V(hw + 0.05f, 0, -hl - 0.05f), Vector3.Left, Vector3.Forward, 2 * hw + 0.1f), (V(-hw - 0.05f, 0, -hl - 0.05f), Vector3.Back, Vector3.Left, 2 * hl + 0.1f), (V(hw + 0.05f, 0, hl + 0.05f), Vector3.Forward, Vector3.Right, 2 * hl + 0.1f) })
                    BuildingMesher.StoneRun(b, s => (o + u * s, u, n), -0.05f, ln + 0.05f, ys, (int)(ln * 3 + n.X * 7 + n.Z * 3) + 90, 0.13f, 0.34f, 0.8f, snow ? 0.05f : 0.35f);
            }
            b.RoundBox(V(0, -0.32f, 0), V(2 * hw + 0.56f, 0.16f, 2 * hl + 0.56f), 0.05f, Palette.Stone.Lightened(0.05f), 2);
            int steps = Steps(ground);
            for (int k = 0; k < steps; k++)
            {
                float z = hl + 0.25f + (k + 0.5f) * StepRun, top = -0.3f - k * StepRise, foot = ground(0, z) - 0.3f;
                b.RoundBox(V(0, (top + foot) / 2, z - 0.02f), V(2.6f, top - foot, StepRun + 0.04f), 0.04f, Shade(Palette.Stone, 19, k, 0.22f), 2);
            }
            if (steps == 0) return;
            int cheeks = Math.Min(steps, 3);
            foreach (float sx in Sides)
            {
                for (int k = 0; k < cheeks; k++)
                {
                    float z = hl + 0.27f + (k + 0.5f) * StepRun, top = -0.08f - k * StepRise, foot = Mathf.Min(ground(sx * 1.55f, z), top) - 0.4f;
                    b.RoundBox(V(sx * 1.53f, (top + foot) / 2, z), V(0.42f, top - foot, StepRun + 0.02f), 0.06f, Shade(Palette.Stone.Darkened(0.06f), 21, k + (int)sx, 0.2f), 2);
                }
                var pot = V(sx * 1.53f, -0.08f, hl + 0.27f + 0.5f * StepRun);
                using (b.Of(Finish.Clay)) b.Lathe(pot, P2(0.1f, 0, 0.13f, 0.02f, 0.2f, 0.26f, 0.23f, 0.28f, 0.23f, 0.34f, 0.18f, 0.34f, 0.16f, 0.27f, 0, 0.27f), Palette.Hex("#b5654a"), Rich ? 14 : 7);
                Bush(b, pot + V(0, 0.42f, 0), 0.26f, 33 + (int)sx, snow);
            }
        }

        /// <summary>A pot's or a tub's plant: a mound of leaves with blossoms on it, or under snow.</summary>
        static void Bush(MeshBuilder b, Vector3 p, float r, int seed, bool snow)
        {
            b.Lump(p, new Vector3(r, r * 0.8f, r), BuildingMesher.LeafC[seed & 3], seed, Rich ? 1 : 0, 0.3f);
            if (!Rich) return;
            if (snow) { b.Lump(p + V(0, r * 0.45f, 0), new Vector3(r * 0.85f, r * 0.45f, r * 0.85f), BuildingMesher.RoofSnow, seed + 1, 1, 0.15f); return; }
            int f = seed % 6;
            for (int k = 0; k < 9; k++)
            {
                float a = k * 2.4f, q = 0.35f + 0.6f * Faceted.H(seed, k);
                var d = V(Mathf.Cos(a) * q, Mathf.Sqrt(1f - q * q * 0.9f), Mathf.Sin(a) * q);
                BuildingMesher.Blossom(b, p + d * new Vector3(r, r * 0.82f, r) * 1.02f, d, r * 0.3f, BuildingMesher.BlossomC[(f + (k & 1) * 2) % 6], seed + k);
            }
        }

        /// <summary>The posts on stone feet with carved heads, arches between them with a drop in each, and along the walks a balustrade of
        /// sawn boards with boxes of flowers outside.</summary>
        static void Frame(MeshBuilder b, bool snow)
        {
            const float hw = HallHalfW, hl = HallHalfL;
            Color dk = Palette.WoodDark, wood = Palette.Wood;
            foreach (float sx in Sides)
            {
                foreach (float z in new[] { -hl, -hl / 3, hl / 3, hl })
                {
                    b.RoundBox(V(sx * hw, 0.02f, z), V(0.52f, 0.5f, 0.52f), 0.07f, Shade(Palette.Stone, 23, (int)(z * 3 + sx), 0.2f), 2);
                    b.RoundBox(V(sx * hw, Eaves / 2, z), V(0.34f, Eaves, 0.34f), 0.05f, dk, 2);
                    b.RoundBox(V(sx * hw, Eaves - 1.55f, z), V(0.44f, 0.12f, 0.44f), 0.04f, wood, 2);
                    b.RoundBox(V(sx * hw, Eaves - 0.3f, z), V(0.46f, 0.3f, 0.6f), 0.06f, wood, 2);
                }
                b.RoundBox(V(sx * hw, Eaves, 0), V(0.38f, 0.36f, 2 * hl + 0.7f), 0.06f, dk, 2);
                for (int k = 0; k < 3; k++)
                {
                    float z0 = -hl + k * 2 * hl / 3, z1 = z0 + 2 * hl / 3, m = (z0 + z1) / 2;
                    b.Arch(V(sx * hw, Eaves - 1.5f, z0 + 0.17f), Vector3.Back, 1.6f, 1.3f, 0.08f, 0.1f, wood);
                    b.Arch(V(sx * hw, Eaves - 1.5f, z1 - 0.17f), Vector3.Forward, 1.6f, 1.3f, 0.08f, 0.1f, wood);
                    if (Rich) b.Lathe(V(sx * hw, Eaves - 0.62f, m), P2(0, 0, 0.06f, 0.05f, 0.09f, 0.14f, 0.05f, 0.22f, 0.11f, 0.32f, 0.11f, 0.46f), wood, 8);
                    float x = sx * (hw + 0.06f);
                    b.Balusters(V(x, 0.02f, z0 + 0.26f), V(x, 0.02f, z1 - 0.26f), 1.14f, Paint, Paint.Lightened(0.1f), 0.27f);
                    foreach (var (y, th) in new[] { (0.07f, 0.12f), (1.2f, 0.12f) }) b.RoundBox(V(x, y, m), V(0.19f, th, 2 * hl / 3 - 0.3f), 0.03f, dk, 2);
                    if (Rich) BuildingMesher.FlowerBox(b, V(sx * (hw + 0.3f), 1.2f, m), V(0, 0, -sx), V(sx, 0, 0), 2f, 60 + k * 3 + (int)sx, snow);
                    b.Use(Mat.Toon);
                }
            }
            foreach (float z in new[] { -hl, hl }) b.RoundBox(V(0, Eaves, z), V(2 * hw + 0.7f, 0.33f, 0.31f), 0.06f, dk, 2);
        }

        /// <summary>The back wall: field stones at its foot, plaster in timbers on both its sides, a window with shutters either side of the
        /// door, the door under an arch, lanterns, and the board with the line's name (its lettering is a Label3D, CableCarFeature).</summary>
        static void BackWall(MeshBuilder b, int seed, bool snow)
        {
            const float hw = HallHalfW, hl = HallHalfL, zf = hl + 0.11f, zi = hl - 0.01f;
            Color dk = Palette.WoodDark, wood = Palette.Wood;
            b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
            foreach (float sx in Sides) b.Box(V(sx * (hw + 1.4f) / 2, Eaves / 2 - 0.18f, hl + 0.05f), V(hw - 1.4f, Eaves + 0.36f, 0.12f), Palette.Plaster);
            b.Box(V(0, (2.9f + Eaves) / 2, hl + 0.05f), V(2.8f, Eaves - 2.9f, 0.12f), Palette.Plaster);
            b.Use(Mat.Toon); b.UvScale = 1f;
            foreach (float sx in Sides)
            {
                float mx = sx * (hw + 1.4f) / 2, x0 = sx > 0 ? 1.52f : -hw + 0.12f;
                if (Rich)
                {
                    BuildingMesher.StoneRun(b, s => (V(x0 + s, 0, zf - 0.02f), Vector3.Right, Vector3.Back), 0f, hw - 1.64f, [-0.24f, 0.16f, 0.48f, 0.82f], seed + (int)sx, 0.1f, 0.3f, 0.62f, snow ? 0.05f : 0.3f);
                    BuildingMesher.StoneRun(b, s => (V(x0 + hw - 1.64f - s, 0, zi + 0.02f), Vector3.Left, Vector3.Forward), 0f, hw - 1.64f, [0f, 0.3f, 0.6f], seed + 5 + (int)sx, 0.07f, 0.3f, 0.62f, 0f);
                }
                b.RoundBox(V(sx * 1.4f, 1.4f, hl + 0.1f), V(0.28f, 2.8f, 0.42f), 0.06f, dk, 2);
                foreach (var (z, d) in new[] { (zf + 0.03f, 0.14f), (zi - 0.03f, 0.12f) })
                {
                    foreach (float y in new[] { z > hl ? 0.92f : 0.7f, 2.95f, 4.2f }) b.RoundBox(V(mx, y, z), V(hw - 1.5f, 0.2f, d), 0.04f, dk, 2);
                    foreach (float x in new[] { 2.3f, 4.15f }) b.RoundBox(V(sx * x, 1.92f, z), V(0.17f, 2.0f, d - 0.01f), 0.04f, dk, 2);
                    if (z > hl || sx > 0) b.RoundBeam(V(sx * (hw - 0.2f), 3.05f, z), V(sx * 3.3f, 4.12f, z), 0.12f, 0.18f, dk, 0.04f);
                    b.RoundBeam(V(sx * 2.9f, 4.28f, z), V(sx * (hw - 0.2f), Eaves - 0.25f, z), 0.12f, 0.18f, dk, 0.04f);
                }
                // the window
                const float w = 1.05f, h = 1.2f;
                var foot = V(sx * 3.22f, 1.35f, zf - 0.05f);
                b.RoundBox(V(foot.X, foot.Y + h / 2, hl + 0.05f), V(w + 0.24f, h + 0.24f, 0.28f), 0.05f, wood, 2);
                Window(b, foot, w, h, seed + (int)sx * 3, snow, true);
                b.Use(Mat.NightGlow);
                b.Box(V(foot.X, foot.Y + h / 2, hl - 0.095f), V(w, h, 0.01f), BuildingMesher.WindowLight(seed + (int)sx * 3));
                b.Use(Mat.Toon);
                if (Rich)
                {
                    BuildingMesher.Panes(b, V(foot.X, foot.Y, hl - 0.06f), Vector3.Left, Vector3.Forward, w, h, 0.05f, seed + (int)sx * 3, true);
                    BuildingMesher.WallLantern(b, V(sx * 1.9f, 2.52f, zf), Vector3.Right, Vector3.Back);
                }
                else
                {
                    b.Use(Mat.NightGlow);
                    b.Box(V(sx * 1.9f, 2.5f, hl + 0.32f), V(0.18f, 0.28f, 0.18f), Palette.Glass);
                    b.Use(Mat.Toon);
                }
                b.Arch(V(sx * 1.27f, 1.9f, hl + 0.1f), V(-sx, 0, 0), 1.24f, 0.92f, 0.1f, 0.14f, wood);
            }
            b.RoundBox(V(0, 2.92f, hl + 0.1f), V(3.3f, 0.24f, 0.44f), 0.06f, dk, 2);
            if (Rich) b.Lathe(V(0, 2.5f, hl + 0.12f), P2(0, 0, 0.08f, 0.06f, 0.12f, 0.18f, 0.06f, 0.26f, 0.14f, 0.36f), Brass, 10);
            // the board
            using (b.Of(Finish.Gloss))
            {
                b.RoundBox(V(0, 3.55f, hl + 0.19f), V(3.6f, 0.78f, 0.1f), 0.04f, PaintDark, 2);
                b.Box(V(0, 3.55f, hl + 0.235f), V(3.36f, 0.58f, 0.03f), Cream);
            }
            b.Border(V(0, 3.55f, hl + 0.24f), Vector3.Right, Vector3.Back, 3.44f, 0.66f, 0.035f, 0.016f, Brass);
            foreach (float sx in Sides)
            {
                b.Scroll(V(sx * 1.86f, 3.55f, hl + 0.2f), V(sx, 0, 0), Vector3.Up, 0.26f, 0.04f, -2.2f, 1.3f, 0.03f, PaintDark, 16, 6);
                foreach (float y in Sides) b.Rivet(V(sx * 1.6f, 3.55f + y * 0.24f, hl + 0.252f), Vector3.Back, 0.03f, Brass);
            }
        }

        /// <summary>A window on the back wall, its lights, its leads and what dresses it (foot: the middle of its sill).</summary>
        static void Window(MeshBuilder b, Vector3 foot, float w, float h, int seed, bool snow, bool shutters)
        {
            b.Use(Mat.NightGlow);
            b.Box(foot + V(0, h / 2, 0.17f), V(w, h, 0.03f), BuildingMesher.WindowLight(seed));
            b.Use(Mat.Toon);
            if (!Rich) return;
            BuildingMesher.Panes(b, foot, Vector3.Right, Vector3.Back, w, h, 0.187f, seed, true);
            if (shutters) BuildingMesher.WindowDress(b, foot, Vector3.Right, Vector3.Back, w, h, 0.17f, seed, Red, 0.42f, 0.42f, true, snow);
            b.Use(Mat.Toon);
        }

        /// <summary>The balcony over the door: boards on arched brackets, a sawn balustrade between turned posts, boxes of flowers on its
        /// rail, a red door and a little window either side of it.</summary>
        static void Balcony(MeshBuilder b, int seed, bool snow)
        {
            const float hl = HallHalfL, by = 4.2f, zf = hl + 0.11f, zb = hl + 1.08f, half = 3f;
            Color dk = Palette.WoodDark, wood = Palette.Wood;
            b.RoundBeam(V(-half - 0.1f, by - 0.04f, hl + 0.55f), V(half + 0.1f, by - 0.04f, hl + 0.55f), 0.12f, 0.1f, dk, 0.03f);
            for (int k = 0; k < 4; k++) b.RoundBox(V(0, by + 0.05f, hl + 0.22f + k * 0.25f), V(2 * half, 0.07f, 0.24f), 0.015f, Shade(Palette.WoodLight, seed, k, 0.16f), 1);
            foreach (float x in new[] { -2.8f, -1.98f, 1.98f, 2.8f }) b.Arch(V(x, by - 0.9f, hl + 0.14f), Vector3.Back, 0.88f, 0.86f, 0.07f, 0.09f, wood);
            b.Balusters(V(-half, by + 0.12f, zb), V(half, by + 0.12f, zb), 0.8f, wood, wood.Lightened(0.08f), 0.24f);
            foreach (var (y, th) in new[] { (by + 0.12f, 0.1f), (by + 0.95f, 0.1f) })
            {
                b.RoundBox(V(0, y, zb), V(2 * half, th, 0.13f), 0.03f, dk, 2);
                foreach (float sx in Sides) b.RoundBox(V(sx * half, y, (hl + 0.1f + zb) / 2), V(0.12f, th, zb - hl - 0.1f), 0.03f, dk, 2);
            }
            foreach (float sx in Sides)
            {
                b.Balusters(V(sx * half, by + 0.12f, hl + 0.14f), V(sx * half, by + 0.12f, zb - 0.08f), 0.8f, wood, wood.Lightened(0.08f), 0.24f);
                b.TurnedPost(V(sx * half, by - 0.05f, zb), 1.2f, 0.085f, dk, 10);
                b.Sphere(V(sx * half, by + 1.22f, zb), 0.09f, Brass, 6, 10);
                if (Rich) BuildingMesher.FlowerBox(b, V(sx * 1.5f, by + 0.95f, zb + 0.2f), Vector3.Right, Vector3.Back, 2.4f, seed + 3 + (int)sx, snow);
                b.Use(Mat.Toon);
                b.RoundBox(V(sx * 1.9f, 5.3f, zf), V(0.98f, 0.98f, 0.16f), 0.05f, wood, 2);
                Window(b, V(sx * 1.9f, 4.92f, zf - 0.09f), 0.76f, 0.76f, seed + 9 + (int)sx, snow, false);
            }
            b.RoundBox(V(0, 5.16f, zf), V(1.14f, 1.94f, 0.16f), 0.05f, dk, 2);
            using (b.Of(Finish.Wood))
                for (int k = 0; k < 4; k++) b.Box(V((k - 1.5f) * 0.23f, 5.14f, zf + 0.09f), V(0.218f, 1.74f, 0.05f), Red.Darkened(0.06f * (k & 1)));
            foreach (float y in new[] { 4.7f, 5.6f }) b.Box(V(-0.08f, y, zf + 0.12f), V(0.66f, 0.06f, 0.014f), Palette.Iron);
            b.Sphere(V(0.34f, 5.05f, zf + 0.14f), 0.045f, Brass, 5, 8);
        }

        /// <summary>In the hall: the beams across it with a king post, lanterns, a map of the line on the wall, skis and a sledge leaning by
        /// it.</summary>
        static void Hall(MeshBuilder b)
        {
            const float hw = HallHalfW, hl = HallHalfL, zi = hl - 0.01f;
            Color dk = Palette.WoodDark, wood = Palette.Wood;
            foreach (float z in new[] { WheelZ, -0.9f })
            {
                b.RoundBox(V(0, Eaves + 0.1f, z), V(2 * hw, 0.32f, 0.3f), 0.06f, dk, 2);
                b.RoundBox(V(0, (Eaves + Ridge) / 2, z), V(0.22f, Ridge - Eaves - 0.1f, 0.22f), 0.04f, dk, 2);
                foreach (float sx in Sides) b.RoundBeam(V(sx * 0.1f, Eaves + 0.5f, z), V(sx * 1.9f, Ridge - 0.86f, z), 0.13f, 0.15f, wood, 0.03f);
            }
            foreach (float sx in Sides) b.HangingLantern(V(sx * 1.45f, Eaves - 0.05f, -0.9f), 0.35f, 1.35f);
            if (!Rich) return;
            // the map of the line: the peak, the towers, the rope
            var m = V(-3.1f, 3.6f, zi - 0.02f);
            b.RoundBox(m, V(1.9f, 1.1f, 0.06f), 0.03f, wood, 2);
            b.Box(m - V(0, 0, 0.03f), V(1.72f, 0.92f, 0.012f), Palette.Hex("#f0e2bd"));
            Vector3 On(float x, float y, float o = 0.04f) => m + V(-x, y, -o);
            b.Fan(Palette.Hex("#9aa7b0"), Vector3.Forward, [On(-0.5f, -0.34f), On(0.84f, -0.34f), On(0.84f, 0.02f), On(0.56f, 0.3f), On(0.28f, 0.02f), On(0.02f, 0.06f)]);
            b.Fan(Cream.Lightened(0.6f), Vector3.Forward, [On(0.84f, 0.02f, 0.043f), On(0.56f, 0.3f, 0.043f), On(0.4f, 0.14f, 0.043f), On(0.5f, 0.1f, 0.043f), On(0.6f, 0.16f, 0.043f), On(0.7f, 0.06f, 0.043f)]);
            b.Fan(Palette.Hex("#8fae62"), Vector3.Forward, [On(-0.84f, -0.4f, 0.046f), On(0.84f, -0.4f, 0.046f), On(0.84f, -0.3f, 0.046f), On(-0.3f, -0.26f, 0.046f), On(-0.84f, -0.3f, 0.046f)]);
            b.Beam(On(-0.6f, -0.2f, 0.05f), On(0.52f, 0.32f, 0.05f), 0.014f, 0.01f, Palette.Ink);
            b.Box(On(-0.05f, -0.03f, 0.055f), V(0.12f, 0.1f, 0.01f), Red);
            // two pairs of skis and a sledge
            foreach (var (x, c) in new[] { (3.0f, Red), (3.45f, Paint) })
                foreach (float s in Sides)
                {
                    var p = new[] { V(x + s * 0.09f, 0.02f, zi - 0.42f), V(x + s * 0.08f, 1.5f, zi - 0.2f), V(x + s * 0.05f, 1.95f, zi - 0.16f), V(x + s * 0.04f, 2.12f, zi - 0.28f) };
                    var k = Fittings.Smooth(p, 9);
                    var w = new float[10]; var d = new float[10];
                    for (int i = 0; i < 10; i++) { w[i] = i == 9 ? 0.015f : 0.055f; d[i] = 0.014f; }
                    b.Sweep(k, w, d, c, 6, up: new[] { V(0, 0.15f, -1f) }, n: 4f);
                }
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, -1.25f), V(-4.5f, 0.52f, zi - 0.34f))))
            {
                foreach (float s in Sides)
                {
                    b.Pipe(new[] { V(s * 0.24f, -0.16f, 0.5f), V(s * 0.24f, -0.17f, -0.3f), V(s * 0.24f, -0.1f, -0.52f), V(s * 0.24f, 0.08f, -0.6f) }, 0.024f, wood, 10, 6);
                    foreach (float z in new[] { -0.25f, 0.3f }) b.Beam(V(s * 0.24f, -0.16f, z), V(s * 0.2f, 0.03f, z), 0.04f, 0.04f, dk);
                }
                for (int k = 0; k < 4; k++) b.RoundBox(V((k - 1.5f) * 0.13f, 0.05f, 0), V(0.115f, 0.03f, 1f), 0.01f, Shade(wood, 27, k, 0.2f), 1);
            }
        }

        /// <summary>The roof standing out over both ends: tiles over boards on rafters, carved bargeboards, gables of pointed boards with a
        /// clock (the door's end) and the valley's arms (the mouth's), crossed horns, and a louvred turret with a weathercock.</summary>
        static void HallRoof(MeshBuilder b, int seed, bool snow)
        {
            const float hw = HallHalfW, hl = HallHalfL, ov = 0.9f, y0 = Eaves - 0.42f, th = 0.12f, turretZ = 2.6f;
            Color dk = Palette.WoodDark, wood = Palette.Wood, lt = Palette.WoodLight;
            foreach (float sx in Sides)
            {
                Vector3 At(float u, float t) => V(sx * (hw + ov) * (1 - t), y0 + (Ridge - y0) * t, Mathf.Lerp(-hl - ov, hl + ov, sx > 0 ? u : 1 - u));
                var n = V(sx * (Ridge - y0), hw + ov, 0).Normalized();
                b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
                b.Quad(At(0, 0), At(1, 0), At(1, 1), At(0, 1), lt, -n);
                b.Use(Mat.Toon); b.UvScale = 1f;
                b.Fan(Rich ? RoofCol.Darkened(0.3f) : snow ? BuildingMesher.RoofSnow : RoofCol, n, [At(0, 0) + n * th, At(1, 0) + n * th, At(1, 1) + n * th, At(0, 1) + n * th]);
                b.Beam(At(0, 0) + n * 0.06f, At(1, 0) + n * 0.06f, 0.1f, 0.16f, wood);
                if (Rich)
                {
                    BuildingMesher.Tiles(b, At, _ => n, _ => th, "rooftiles", RoofCol, seed + (int)sx, !snow, snow ? 0.5f : 1f);
                    if (snow)
                    {
                        BuildingMesher.SnowLay(b, At, n, _ => th + 0.03f, 0.17f, 11, seed + 3 + (int)sx);
                        BuildingMesher.Icicles(b, At(0, 0) - n * 0.03f, At(1, 0) - n * 0.03f, seed + 5 + (int)sx);
                    }
                    else
                        for (int k = 0; k < 14; k++)
                        {
                            float mu = Faceted.H(seed + (int)sx, 300 + k), mt = Mathf.Pow(Faceted.H(seed + (int)sx, 330 + k), 1.6f) * 0.8f;
                            BuildingMesher.MossTuft(b, At(mu, mt) + n * (th + 0.05f), n, 0.1f + 0.12f * Faceted.H(seed, 360 + k), seed + k);
                        }
                    b.Use(Mat.Toon);
                }
                float was = b.Bevel;
                b.Bevel = 0f;
                for (int k = 0; k < 11; k++) { float z = -hl - 0.5f + k * (2 * hl + 1f) / 10; b.Beam(V(sx * (hw + 0.82f), y0 - 0.04f, z), V(sx * 0.1f, Ridge - 0.14f, z), 0.12f, 0.16f, Shade(wood, 29, k, 0.12f)); }
                b.Bevel = was;
                foreach (float sz in Sides) Board(b, V(sx * (hw + ov), y0, sz * (hl + ov)), V(0, Ridge, sz * (hl + ov)), n, V(0, 0, sz), wood);
            }
            if (Rich) BuildingMesher.RidgeCaps(b, new[] { V(0, Ridge + 0.14f, -hl - ov), V(0, Ridge + 0.14f, hl + ov) }, Vector3.Up, snow ? BuildingMesher.RoofSnow : RoofCol.Darkened(0.08f), seed, 0.2f);
            else b.Box(V(0, Ridge + 0.12f, 0), V(0.3f, 0.2f, 2 * (hl + ov)), dk);
            foreach (float sz in Sides)
            {
                float z = sz * (hl + 0.17f), zc = z + sz * 0.02f;
                BuildingMesher.GableBoards(b, V(0, Eaves + 0.14f, z), V(sz, 0, 0), V(0, 0, sz), hw + 0.1f, Ridge - Eaves - 0.2f, wood, seed + (int)sz);
                b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
                b.Triangle(V(-hw - 0.1f, Eaves + 0.1f, z - sz * 0.04f), V(hw + 0.1f, Eaves + 0.1f, z - sz * 0.04f), V(0, Ridge - 0.05f, z - sz * 0.04f), wood, V(0, 0, -sz));
                b.Use(Mat.Toon); b.UvScale = 1f;
                b.Horns(V(0, Ridge + 0.22f, sz * (hl + ov + 0.13f)), Vector3.Right, 0.8f, lt);
                b.Arms(V(0, Ridge + 0.08f, sz * (hl + ov + 0.24f)), V(-sz, 0, 0), V(0, 0, sz), 0.36f, Paint);
                if (sz < 0) { b.Arms(V(0, 7.12f, zc), Vector3.Right, V(0, 0, -1), 1f, Paint); continue; }
                // the clock
                var c = V(0, 7.12f, zc);
                b.TurnedZ(c, P2(0.56f, -0.03f, 0.56f, 0.08f, 0.5f, 0.12f, 0.45f, 0.11f, 0.44f, 0.05f), dk, 24);
                b.TurnedZ(c, P2(0.46f, 0.1f, 0.45f, 0.125f, 0.41f, 0.12f, 0.4f, 0.06f), Brass, 24);
                b.Cylinder(c, c + V(0, 0, 0.065f), 0.43f, 0.43f, Palette.White, 24);
                for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; var d = V(Mathf.Sin(a), Mathf.Cos(a), 0); b.Beam(c + d * 0.37f + V(0, 0, 0.068f), c + d * 0.31f + V(0, 0, 0.068f), k % 3 == 0 ? 0.04f : 0.018f, 0.01f, Palette.Ink); }
                b.Beam(c + V(0, 0, 0.075f), c + V(-0.04f, 0.3f, 0.075f), 0.035f, 0.012f, Palette.Ink);
                b.Beam(c + V(0, 0, 0.08f), c + V(0.18f, 0.08f, 0.08f), 0.045f, 0.012f, Palette.Ink);
                b.Sphere(c + V(0, 0, 0.085f), 0.032f, Brass, 4, 8);
            }
            // the turret
            b.RoundBox(V(0, Ridge + 0.35f, turretZ), V(1.4f, 1.2f, 1.4f), 0.05f, wood, 2);
            for (int k = 0; k < 4; k++)
            {
                b.Box(V(0, Ridge + 0.42f + k * 0.13f, turretZ), V(0.86f, 0.06f, 1.46f), dk);
                b.Box(V(0, Ridge + 0.42f + k * 0.13f, turretZ), V(1.46f, 0.06f, 0.86f), dk);
            }
            BuildingMesher.PointedCap(b, V(0, Ridge + 0.9f, turretZ), 1.05f, 1.05f, 1.4f, "rooftiles", RoofCol, seed + 20, snow);
            BuildingMesher.Weathercock(b, V(0, Ridge + 2.15f, turretZ), Vector3.Right);
            b.Use(Mat.Toon);
        }

        /// <summary>A bargeboard along a gable's edge from the eave e to the ridge r, its lower edge carved in scallops.</summary>
        static void Board(MeshBuilder b, Vector3 e, Vector3 r, Vector3 n, Vector3 way, Color col)
        {
            Vector3 P(float t, float y, float o) => e.Lerp(r, t) + n * y + way * o;
            using var _ = b.Of(Finish.Wood);
            float ln = e.DistanceTo(r);
            const float lo = -0.1f, hi = 0.2f, o = 0.07f;
            Vector2[] along = { new(0, 0), new(0, ln), new(0.3f, ln), new(0.3f, 0) };
            b.Fan(col, way, [P(0, lo, o), P(1, lo, o), P(1, hi, o), P(0, hi, o)], along);
            b.Fan(col.Darkened(0.2f), -way, [P(0, lo, 0), P(1, lo, 0), P(1, hi, 0), P(0, hi, 0)], along);
            b.Fan(col.Lightened(0.12f), n, [P(0, hi, 0), P(1, hi, 0), P(1, hi, o), P(0, hi, o)], along);
            b.Fan(col.Darkened(0.25f), -n, [P(0, lo, 0), P(1, lo, 0), P(1, lo, o), P(0, lo, o)], along);
            b.Fan(col, e - r, [P(0, lo, 0), P(0, lo, o), P(0, hi, o), P(0, hi, 0)]);
            if (!Rich) return;
            int cnt = Mathf.RoundToInt(ln / 0.27f);
            for (int i = 0; i < cnt; i++)
            {
                float t = (i + 0.5f) / cnt, w = 0.46f / cnt;
                foreach (float s in Sides)
                    b.Fan(col.Darkened(0.08f), way * s, [P(t - w, lo, 0.05f), P(t + w, lo, 0.05f), P(t + w * 0.72f, lo - 0.09f, 0.05f), P(t, lo - 0.13f, 0.05f), P(t - w * 0.72f, lo - 0.09f, 0.05f)]);
            }
        }

        /// <summary>The bullwheel lying under the roof at the back, on a banded post from the platform: a grooved iron rim the rope runs
        /// round, curved red spokes, a brass hub.</summary>
        static void Bullwheel(MeshBuilder b)
        {
            const float wy = Hang, R = Gauge / 2;
            var c = V(0, wy, WheelZ);
            b.RoundBox(V(0, 0.1f, WheelZ), V(0.8f, 0.5f, 0.8f), 0.08f, Palette.Stone, 2);
            using (b.Of(Finish.Wood)) b.Cylinder(V(0, 0.3f, WheelZ), V(0, wy - 0.1f, WheelZ), 0.24f, 0.21f, Palette.WoodDark, Rich ? 14 : 7);
            if (Rich) foreach (float y in new[] { 0.5f, 1.6f, 2.7f, 3.8f }) b.Cylinder(V(0, y, WheelZ), V(0, y + 0.14f, WheelZ), 0.26f, 0.255f, Fittings.Iron, 14);
            using (b.Of(Finish.Metal))
                b.Lathe(c, P2(R - 0.22f, 0.1f, R - 0.22f, -0.1f, R, -0.13f, R + 0.15f, -0.12f, R + 0.17f, -0.08f, R - 0.05f, -0.03f, R - 0.05f, 0.03f, R + 0.17f, 0.08f, R + 0.15f, 0.12f, R, 0.13f, R - 0.22f, 0.1f), Dark, Rich ? 48 : 20);
            int spokes = 8;
            using (b.Of(Finish.Gloss))
                for (int k = 0; k < spokes; k++)
                {
                    Vector3 Q(float r, float da) { float a = Mathf.Tau * k / spokes + da; return c + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
                    var p = Fittings.Smooth(new[] { Q(0.3f, -0.1f), Q(1f, 0.1f), Q(1.9f, 0.09f), Q(R - 0.18f, 0f) }, Rich ? 8 : 3);
                    var w = new float[p.Length]; var d = new float[p.Length];
                    for (int i = 0; i < p.Length; i++) { float t = i / (p.Length - 1f) * 2f - 1f; w[i] = 0.062f + 0.035f * t * t; d[i] = 0.048f + 0.02f * t * t; }
                    b.Sweep(p, w, d, Red, Rich ? 8 : 4, up: new[] { Vector3.Up }, n: 3f);
                }
            b.Lathe(c, P2(0.3f, -0.14f, 0.5f, -0.12f, 0.52f, -0.1f, 0.52f, 0.1f, 0.42f, 0.16f, 0.26f, 0.2f, 0.24f, 0.32f, 0.12f, 0.38f), Brass, Rich ? 18 : 9);
            b.Cylinder(V(0, wy + 0.3f, WheelZ), V(0, Eaves, WheelZ), 0.15f, 0.15f, Palette.WoodDark, 10);
        }

        /// <summary>The mouth: a sawn balustrade across the platform's end, a striped valance under the beam; and the bell by the door.</summary>
        static void Mouth(MeshBuilder b)
        {
            const float hw = HallHalfW, hl = HallHalfL, z = -hl + 0.1f;
            Color dk = Palette.WoodDark;
            b.Balusters(V(-1.58f, 0.05f, z), V(1.58f, 0.05f, z), 0.86f, Paint, Paint.Lightened(0.1f), 0.27f);
            foreach (float y in new[] { 0.07f, 0.95f }) b.RoundBox(V(0, y, z), V(3.3f, 0.1f, 0.14f), 0.03f, dk, 2);
            foreach (float sx in Sides)
            {
                b.TurnedPost(V(sx * 1.66f, 0, z), 1.16f, 0.09f, dk);
                b.Sphere(V(sx * 1.66f, 1.23f, z), 0.09f, Brass, 6, 10);
            }
            b.Valance(V(-hw + 0.2f, Eaves - 0.16f, -hl - 0.18f), V(hw - 0.2f, Eaves - 0.16f, -hl - 0.18f), Vector3.Forward, 0.42f, 0.42f, Paint, Cream);
            // the bell on its post, a scrolled arm, a rope to pull
            var p = V(Bell.X, 0, Bell.Z + 0.45f);
            b.TurnedPost(p, 2.45f, 0.09f, dk);
            b.Sphere(p + V(0, 2.52f, 0), 0.08f, Brass, 6, 10);
            b.Pipe(new[] { p + V(0, 1.85f, -0.05f), p + V(0, 2.22f, -0.12f), p + V(0, 2.4f, -0.34f), p + V(0, 2.38f, -0.56f) }, 0.028f, Fittings.Iron, 10, 6);
            b.Scroll(V(Bell.X, 2.2f, Bell.Z + 0.22f), Vector3.Forward, Vector3.Up, 0.1f, 0.02f, -1f, 1.3f, 0.013f, Fittings.Iron);
            b.BellAt(V(Bell.X, 2.36f, Bell.Z), 0.36f, Palette.Gold);
            b.Rope(new[] { V(Bell.X, 1.98f, Bell.Z), V(Bell.X, 1.7f, Bell.Z), V(Bell.X, 1.42f, Bell.Z) }, 0.014f, Palette.Hex("#d8c08a"), 5);
            b.Sphere(V(Bell.X, 1.4f, Bell.Z), 0.035f, Red, 5, 8);
        }
    }
}
