// What stands on a green, at a market and along the roads (sketched in tools/blender_sketch/proplook.py and yardlook.py): a
// wrought iron lamp with a crowned lantern, the well under its swept roof, a hay cart on spoked wheels, stalls and tents
// under sagging striped cloth, the founder on their plinth, banners, signposts, a shrine, a notice board.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        internal static readonly Color Gilt = Palette.Hex("#e3b54e"), StoneL = Palette.Hex("#b9b2a6");

        /// <summary>A wrought iron scroll in the plane of u and up.</summary>
        internal static void Curl(MeshBuilder b, Vector3 c, Vector3 u, float r0, float r1, float t0, float turns, float th, Color col) => b.Scroll(c, u, Y, r0, r1, t0, turns, th, col, 12, 4);

        internal static void LampPost(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var iron = Pick(color, DarkIron);
            // two steps of dressed stone, eight-sided
            using (b.Of(Finish.Stone))
            {
                Turn(b, Y * 0f, Palette.Stone.Darkened(0.1f), N(8, 14), 0.3f, 0, 0.325f, 0.02f, 0.325f, 0.12f, 0.3f, 0.145f, 0, 0.145f);
                Turn(b, Y * 0.14f, Palette.Stone.Lightened(0.03f), N(8, 14), 0.225f, 0, 0.24f, 0.02f, 0.24f, 0.13f, 0.215f, 0.155f, 0, 0.155f);
            }
            // the post: a flared foot between four curling feet, two collars, slender above
            Turn(b, Vector3.Zero, iron, 10, 0.16f, 0.28f, 0.16f, 0.33f, 0.11f, 0.37f, 0.135f, 0.44f, 0.12f, 0.52f, 0.07f, 0.62f, 0.066f, 0.72f, 0.09f, 0.75f, 0.09f, 0.79f, 0.058f, 0.83f, 0.053f, 1.0f, 0.04f, 1.88f, 0.066f, 1.92f, 0.066f, 1.97f, 0.036f, 2.02f, 0.036f, 2.13f);
            if (Rich)
            {
                for (int k = 0; k < 4; k++) { var d = D(Mathf.Tau * k / 4f + 0.785f); Loft(b, iron.Lightened(0.1f), 5, new[] { d * 0.08f + Y * 0.66f, d * 0.13f + Y * 0.5f, d * 0.2f + Y * 0.36f, d * 0.235f + Y * 0.3f, d * 0.225f + Y * 0.335f }, new[] { 0.012f, 0.017f, 0.018f, 0.014f, 0.006f }); }
                Turn(b, Y * 0.755f, Gilt, 10, 0.088f, 0, 0.104f, 0.007f, 0.104f, 0.028f, 0.088f, 0.035f);
            }
            else b.Cylinder(V(-0.3f, 1.8f, 0), V(0.3f, 1.8f, 0), 0.028f, 0.028f, iron, 5);
            // two scrolled arms; on some of the posts baskets of flowers hang from them
            if (Rich) foreach (int s in Sides)
            {
                b.Pipe(new[] { V(0, 1.44f, 0), V(s * 0.1f, 1.62f, 0), V(s * 0.24f, 1.73f, 0), V(s * 0.37f, 1.7f, 0), V(s * 0.4f, 1.61f, 0) }, 0.015f, iron, 8, 5);
                Curl(b, V(s * 0.15f, 1.73f, 0), X * s, 0.07f, 0.013f, 3.4f, -1.3f, 0.011f, iron);
                b.Sphere(V(s * 0.4f, 1.6f, 0), 0.022f, Gilt, 4, 6);
            }
            if (Rich && H(seed, 3) < 0.45f) foreach (int s in Sides) BuildingMesher.HangingBasket(b, V(s * 0.4f, 1.6f, 0), seed + s, InSnow, 0.26f);
            Lantern(b, V(0, 2.12f, 0), 1.4f, iron);
            SnowOn(b, V(0, 2.64f, 0), 0.2f, 0.2f, 0.07f, seed); SnowOn(b, V(0, 0.15f, 0), 0.3f, 0.3f, 0.05f, seed + 1);
        }

        internal static void Well(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            // paving round its foot, three courses of field stones, a coping worn smooth
            Turn(b, Vector3.Zero, Rubble, 18, 0, 0.045f, 0.72f, 0.045f, 0.76f, 0.02f, 0.76f, 0);
            if (Rich) using (b.Of(Finish.Stone)) for (int k = 0; k < 13; k++)
            {
                float a0 = Mathf.Tau * k / 13f + 0.02f, a1 = Mathf.Tau * (k + 1) / 13f - 0.02f, r1 = 0.735f + 0.04f * H(seed, k);
                b.Fan(StoneOf(seed + 4, k, null, 0.35f), Y, [D(a0) * 0.55f + Y * 0.065f, D(a1) * 0.55f + Y * 0.065f, D(a1) * r1 + Y * 0.052f, D(a0) * r1 + Y * 0.052f]);
            }
            for (int r = 0; r < 3; r++) RingStones(b, Vector3.Zero, 0.62f - 0.014f * r, 0.04f + r * 0.19f, 0.225f + r * 0.19f, 11, 0.2f, seed + 11 + r);
            RingStones(b, Vector3.Zero, 0.655f, 0.61f, 0.735f, 9, 0.29f, seed + 20, StoneL, 0.12f);
            b.Cylinder(V(0, 0.03f, 0), V(0, 0.71f, 0), 0.46f, 0.46f, Palette.Hex("#3a3732"), N(14, 8), false, false);
            InnerWall(b, V(0, 0.3f, 0), 0.42f, 0.38f, 0.38f, Palette.Hex("#4a4640"), N(16, 9));
            b.Cylinder(V(0, 0.34f, 0), V(0, 0.36f, 0), 0.39f, 0.39f, WaterDeep, N(16, 9), false, true);
            // two posts on dark shoes, braced to a beam each
            var dk = Palette.WoodDark;
            foreach (int sx in Sides)
            {
                b.RoundBox(V(sx * 0.55f, 1.32f, 0), V(0.14f, 1.2f, 0.14f), 0.035f, dk, 1);
                b.RoundBox(V(sx * 0.55f, 0.8f, 0), V(0.2f, 0.15f, 0.2f), 0.035f, dk.Darkened(0.2f), 1);
                foreach (int sz in Sides) b.Arch(V(sx * 0.55f, 1.42f, sz * 0.05f), V(0, 0, sz), 0.4f, 0.42f, 0.06f, 0.065f, Palette.Wood);
                b.RoundBox(V(sx * 0.55f, 1.86f, 0), V(0.11f, 0.1f, 1.08f), 0.025f, dk, 1);
                b.Fan(Palette.WoodLight, X * sx, [V(sx * 0.58f, 1.9f, -0.5f), V(sx * 0.58f, 1.9f, 0.5f), V(sx * 0.58f, 2.12f, 0.27f), V(sx * 0.58f, 2.47f, 0), V(sx * 0.58f, 2.12f, -0.27f)]);
                b.Fan(Palette.Wood.Darkened(0.2f), X * -sx, [V(sx * 0.565f, 1.9f, -0.5f), V(sx * 0.565f, 1.9f, 0.5f), V(sx * 0.565f, 2.12f, 0.27f), V(sx * 0.565f, 2.47f, 0), V(sx * 0.565f, 2.12f, -0.27f)]);
                Rosette(b, V(sx * 0.585f, 2.07f, 0), Vector3.Back, X * sx, 0.1f, Linen);
            }
            // the roof, swept up to a steep ridge
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.Pi * 0.5f), Vector3.Zero)))
            {
                BuildingMesher.SweptGable(b, 0.68f, 1.86f, 0.76f, -0.86f, 0.86f, "rooftiles", Pick(color, Palette.RoofPaint[0]), Cream, seed + 5, 0.4f, 0.05f, InSnow, 0.11f, 0.72f);
                Plain(b);
                foreach (int s in Sides) b.Spike(V(0, 2.66f, s * 0.88f), 0.3f, Gilt);
            }
            // a roller wound with rope between two discs, its crank, the bucket
            b.Cylinder(V(-0.66f, 1.44f, 0), V(0.68f, 1.44f, 0), 0.042f, 0.042f, dk, N(8, 5));
            foreach (int s in Sides) b.Cylinder(V(s * 0.29f, 1.44f, 0), V(s * 0.25f, 1.44f, 0), 0.145f, 0.145f, Palette.Wood, N(12, 7));
            for (int k = 0; k < N(9, 1); k++)
                if (Rich) { var o = V(-0.2f + k * 0.05f, 1.44f, 0); var q = new Vector3[9]; for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 8f; q[i] = o + V(0, Mathf.Sin(a), Mathf.Cos(a)) * 0.1f; } b.Sweep(q, Same(0.026f, 9), Same(0.022f, 9), Tone(Rope, 0.08f * (k & 1)), 4, roundCaps: false); }
                else b.Cylinder(V(-0.24f, 1.44f, 0), V(0.24f, 1.44f, 0), 0.115f, 0.115f, Rope, 8);
            Rod(b, 0.02f, Iron, V(0.68f, 1.44f, 0), V(0.74f, 1.44f, 0), V(0.76f, 1.36f, -0.05f), V(0.76f, 1.24f, -0.13f), V(0.8f, 1.22f, -0.14f), V(0.93f, 1.22f, -0.14f));
            b.Cylinder(V(0.8f, 1.22f, -0.14f), V(0.95f, 1.22f, -0.14f), 0.032f, 0.032f, Palette.WoodLight, N(8, 5));
            b.Cylinder(V(0.02f, 1.36f, -0.1f), V(0.02f, 1.1f, -0.1f), 0.014f, 0.014f, Rope, 4, false, false);
            Bucket(b, V(0.02f, 0.78f, -0.1f), 0.145f, 0.22f, Palette.Wood, Water);
            for (int k = 0; k < N(8, 0); k++) { float a = 2.0f + k * 0.5f + 0.2f * H(seed, 40 + k); var p = D(a) * (0.76f + 0.06f * H(seed, 50 + k)); Tuft(b, p, 0.17f, seed + k); if ((k & 1) == 0) Bloom(b, p + V(0.03f, 0, 0), 0.18f + 0.1f * H(seed, 60 + k), FieldFlowers[(k + seed) % 6], k % 3, k); }
        }

        internal static void Cart(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 27); seed &= 0xffff;
            var wood = Pick(color, Palette.Wood); var dk = wood.Darkened(0.25f); var li = wood.Lightened(0.12f); var paint = color >= 0 ? wood.Lightened(0.05f) : Teal.Darkened(0.12f);
            const float cx = 0.18f;
            Boards(b, V(cx, 0.665f, 0), V(1.56f, 0.06f, 0.96f), 7, li, seed);
            foreach (int s in Sides)
            {
                // a shaft, bent up to the grips
                b.Sweep(new[] { V(1.0f, 0.58f, s * 0.34f), V(0.2f, 0.58f, s * 0.34f), V(-0.55f, 0.6f, s * 0.36f), V(-1.05f, 0.7f, s * 0.4f), V(-1.42f, 0.68f, s * 0.42f) }, new[] { 0.045f, 0.05f, 0.05f, 0.04f, 0.034f }, new[] { 0.06f, 0.065f, 0.06f, 0.045f, 0.036f }, dk, N(8, 4), n: 3f);
                // the side: a painted board, turned spindles, a rail that sweeps up to its ends
                float Top(float x) => 1.08f + 0.13f * Mathf.Pow(Mathf.Abs((x - cx) / 0.8f), 2.2f);
                b.RoundBox(V(cx, 0.76f, s * 0.477f), V(1.62f, 0.16f, 0.046f), 0.015f, paint, 1);
                int m = N(9, 3); var rail = new Vector3[m]; for (int k = 0; k < m; k++) { float x = cx + (2f * k / (m - 1f) - 1f) * 0.84f; rail[k] = V(x, Top(x), s * (0.5f + 0.06f * (Top(x) - 0.7f))); }
                b.Sweep(rail, Same(0.03f, m), Same(0.045f, m), dk, N(7, 4), n: 3f);
                for (int k = 0; k < N(7, 3); k++) { float x = cx + (k - (N(7, 3) - 1) * 0.5f) * (Rich ? 0.25f : 0.6f), h = Top(x) - 0.82f; Turn(b, V(x, 0.83f, s * 0.49f), li, 6, 0.018f, 0, 0.026f, 0.05f * h, 0.016f, 0.2f * h, 0.03f, 0.5f * h, 0.016f, 0.8f * h, 0.02f, h); }
                for (int k = -1; k <= 1; k++) Rosette(b, V(cx + k * 0.5f, 0.76f, s * 0.502f), X, V(0, 0, s), 0.055f, Linen);
                foreach (int sx in Sides) { b.RoundBox(V(cx + sx * 0.8f, 0.88f, s * 0.49f), V(0.08f, 0.56f, 0.08f), 0.02f, dk, 1); b.Sphere(V(cx + sx * 0.8f, 1.2f, s * 0.49f), 0.052f, Gilt, N(6, 3), N(9, 5)); }
                using (b.PushXf(new Transform3D(new Basis(X, Mathf.Pi * 0.5f), V(cx + 0.12f, 0.5f, s * 0.63f)))) CartWheel(b, 0.5f, 0.1f, 10, wood);
                Loft(b, dk, 7, new[] { V(cx - 0.6f, 0.62f, s * 0.36f), V(cx - 0.63f, 0.3f, s * 0.37f), V(cx - 0.68f, 0, s * 0.38f) }, new[] { 0.05f, 0.038f, 0.05f });
            }
            foreach (int sx in Sides) b.RoundBox(V(cx + sx * 0.8f, 0.86f, 0), V(0.05f, 0.36f, 0.9f), 0.015f, wood, 1);
            b.Cylinder(V(cx + 0.12f, 0.5f, -0.6f), V(cx + 0.12f, 0.5f, 0.6f), 0.035f, 0.035f, Iron, N(8, 4)); b.Cylinder(V(-1.38f, 0.68f, -0.47f), V(-1.38f, 0.68f, 0.47f), 0.034f, 0.034f, li, N(8, 5));
            // what it carries
            const float y = 0.695f;
            switch (InSnow ? 3 : rnd.Next(4))
            {
                case 0:
                    Sack(b, V(cx - 0.44f, y, 0.12f), 0.95f, Burlap); Sack(b, V(cx - 0.12f, y, -0.2f), 0.85f, Burlap.Darkened(0.06f));
                    foreach (var (x, h, z, s, c) in new[] { (0.27f, 0f, 0.16f, 1.05f, "#f08a2a"), (0.6f, 0f, -0.18f, 0.95f, "#e8772a"), (0.6f, 0f, 0.26f, 0.7f, "#f2dcae"), (0.27f, 0f, -0.26f, 0.72f, "#f0983a"), (0.46f, 0.24f, 0.02f, 0.7f, "#e8772a") }) Pumpkin1(b, V(cx + x, y + h, z), s, Palette.Hex(c));
                    break;
                case 1:
                    // hay, heaped over its sides
                    HayHeap(b, V(cx, y + 0.24f, 0), V(0.8f, 0.46f, 0.47f), 170, seed);
                    b.Limb(V(cx + 0.2f, y + 0.5f, -0.1f), V(cx + 0.85f, y + 1.2f, 0.1f), 0.02f, 0.018f, Palette.WoodLight, 5);
                    break;
                case 2:
                    foreach (int s in Sides) ProduceCrate(b, V(cx + s * 0.38f, y, 0), 0.66f, 0.74f, s < 0 ? Apple : Cabbage, 0.064f, rnd);
                    break;
                default:
                    for (int k = 0; k < 7; k++) { int row = k < 4 ? 0 : 1; float z = row == 0 ? (k - 1.5f) * 0.21f : (k - 5f) * 0.21f; Log(b, V(cx - 0.68f + 0.05f * H(seed, k), y + 0.1f + row * 0.18f, z), V(cx + 0.68f - 0.06f * H(seed + 1, k), y + 0.1f + row * 0.18f, z), 0.1f, Vary(Bark, seed, k, 0.2f), seed + k); }
                    SnowOn(b, V(cx, y + 0.42f, 0), 0.62f, 0.32f, 0.07f, seed);
                    break;
            }
            if (Rich) { Rod(b, 0.011f, Iron, V(cx + 0.82f, 1.12f, -0.49f), V(cx + 0.93f, 1.28f, -0.53f), V(cx + 1.0f, 1.2f, -0.54f)); b.HangingLantern(V(cx + 1.0f, 1.2f, -0.54f), 0.06f, 0.75f); Plain(b); }
        }

        /// <summary>A string of onions hanging from p.</summary>
        internal static void MarketGoods(MeshBuilder b, float x, float y, float z, float w, float d, int kind, Random rnd)
        {
            var goods = new (Color C, float R)[] { (Apple, 0.062f), (Palette.Fabric[1], 0.064f), (Cabbage, 0.11f), (Palette.Hex("#9ccc3a"), 0.06f), (Palette.Hex("#7d5bc9"), 0.052f) };
            switch (kind % 7)
            {
                case 5:
                    using (b.PushXf(V(x, y, z), 0f)) { Woven(b, V(-0.02f, 0, 0), 0.2f, 0.26f, 0.13f, Wicker, 0.8f); for (int i = 0; i < 5; i++) Loaf(b, V(-0.14f + 0.07f * i, 0.13f + 0.03f * (i & 1), (i & 1) * 0.1f - 0.05f), 60f + 25f * i, 0.8f); }
                    break;
                case 6:
                    Cheese(b, V(x - 0.13f, y, z), 0.14f); Cheese(b, V(x + 0.15f, y, z + 0.05f), 0.115f); Cheese(b, V(x - 0.1f, y + 0.09f, z + 0.02f), 0.1f);
                    break;
                default:
                    var (c, r) = goods[kind % 5];
                    ProduceCrate(b, V(x, y, z), w, d, c, r, rnd, 0.2f);
                    break;
            }
        }

        internal static void MarketStall(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 28); seed &= 0xffff;
            var c1 = Pick(color, Palette.Fabric[0]); var c2 = Linen; var dk = Palette.WoodDark; var li = Palette.WoodLight;
            const float hw = 1.32f;
            // the counter: a thick top on turned legs, cloth hung round it, a gilt trim
            b.RoundBox(V(0, 0.93f, -0.2f), V(2.74f, 0.075f, 0.84f), 0.025f, li, 1);
            b.Box(V(0, 0.32f, 0), V(2.5f, 0.04f, 0.4f), dk);
            foreach (int sx in Sides) foreach (float z in new[] { -0.5f, 0.12f }) Turned(b, V(sx * 1.2f, 0, z), 0.9f, 0.06f, Palette.Wood);
            Hanging(b, V(-1.34f, 0.89f, -0.59f), V(1.34f, 0.89f, -0.59f), Fwd, 0.84f, c1, c2, 0.27f, 0.055f, 0.025f);
            foreach (int s in Sides) Hanging(b, V(s * 1.34f, 0.89f, -0.58f), V(s * 1.34f, 0.89f, 0.18f), X * s, 0.84f, c1, c2, 0.25f, 0.04f, 0.02f);
            b.Valance(V(-1.36f, 0.9f, -0.655f), V(1.36f, 0.9f, -0.655f), Fwd, 0.12f, 0.17f, Gilt, Gilt.Lightened(0.15f));
            // four posts, braced under their beams; the canopy between them
            foreach (int sx in Sides)
            {
                foreach (float z in new[] { -0.62f, 0.6f }) Turned(b, V(sx * hw, 0, z), 2.1f, 0.065f, dk);
                if (!Rich) continue;
                b.Arch(V(sx * hw, 1.6f, -0.62f), V(0, 0, 1), 0.36f, 0.44f, 0.045f, 0.05f, dk); b.Arch(V(sx * hw, 1.6f, 0.6f), V(0, 0, -1), 0.36f, 0.44f, 0.045f, 0.05f, dk);
                b.Arch(V(sx * hw, 1.6f, -0.62f), X * -sx, 0.36f, 0.44f, 0.045f, 0.05f, dk);
            }
            foreach (float z in new[] { -0.62f, 0.6f }) b.RoundBox(V(0, 2.1f, z), V(2.86f, 0.08f, 0.08f), 0.015f, dk, 1);
            Canopy(b, 1.52f, 0.86f, 2.1f, 2.76f, c1, c2, 10);
            b.Cylinder(V(-1.6f, 2.77f, 0), V(1.6f, 2.77f, 0), 0.034f, 0.034f, dk, N(8, 5));
            foreach (int sx in Sides) b.Spike(V(sx * 1.58f, 2.76f, 0), 0.32f, Gilt);
            for (int i = 0; i < 4; i++) SnowOn(b, V(-1.05f + 0.7f * i, 2.72f, 0.05f * (i & 1)), 0.42f, 0.36f, 0.07f, seed + i);
            // what it sells, tipped to the street; strings of onions, a ham and a lantern from the beam
            int first = rnd.Next(7);
            for (int i = 0; i < 3; i++) MarketGoods(b, (i - 1) * 0.88f, 0.97f, -0.2f, 0.74f, 0.54f, first + i * 3, rnd);
            if (!Rich) return;
            foreach (float x in new[] { -0.95f, 0.5f }) Onions(b, V(x, 2.05f, -0.62f), 0.42f);
            Ham(b, V(1.0f, 1.94f, -0.62f), 0.9f); b.Cylinder(V(1.0f, 2.08f, -0.62f), V(1.0f, 1.9f, -0.62f), 0.007f, 0.007f, Rope, 3, false, false);
            b.HangingLantern(V(-0.1f, 2.06f, -0.62f), 0.1f, 0.85f); Plain(b);
        }

        internal static void PicnicTable(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 29); seed &= 0xffff;
            var wl = Palette.WoodLight; var wd = Palette.Wood;
            for (int k = -1; k <= 1; k++) b.RoundBox(V(0.015f * (H(seed, k + 1) - 0.5f), 0.725f, k * 0.25f), V(2.3f, 0.085f, 0.238f), 0.03f, Vary(wl, seed, k + 5, 0.14f), 1);
            foreach (int sz in Sides) b.RoundBox(V(0, 0.42f, sz * 0.57f), V(2.2f, 0.085f, 0.28f), 0.035f, Vary(wl, seed, 9 + sz, 0.12f), 1);
            foreach (int sx in Sides)
            {
                float x = sx * 0.85f;
                foreach (int s in Sides) b.Beam(V(x + s * 0.02f, 0, s * 0.64f), V(x + s * 0.02f, 0.69f, s * -0.1f), 0.1f, 0.11f, wd);
                b.RoundBox(V(x, 0.36f, 0), V(0.08f, 0.07f, 1.4f), 0.015f, wd.Darkened(0.08f), 1); b.RoundBox(V(x, 0.66f, 0), V(0.08f, 0.06f, 0.68f), 0.015f, wd.Darkened(0.08f), 1);
                foreach (int s in Sides) { b.Rivet(V(x, 0.77f, s * 0.25f), Y, 0.018f, Iron); b.Rivet(V(x, 0.465f, s * 0.57f), Y, 0.018f, Iron); }
                b.Beam(V(sx * 0.8f, 0.38f, 0), V(sx * 0.3f, 0.67f, 0), 0.06f, 0.05f, wd.Darkened(0.1f));
            }
            if (InSnow) { SnowOn(b, V(0.1f, 0.77f, 0), 1.0f, 0.34f, 0.07f, seed); foreach (int s in Sides) SnowOn(b, V(-0.1f * s, 0.46f, s * 0.57f), 0.8f, 0.12f, 0.045f, seed + 3 + s); return; }
            // a gingham cloth across it, hanging over the edges, a picnic basket and what came out of it
            var cloth = Pick(color, Palette.Fabric[0]);
            int cn = N(7, 4), rn = N(12, 4); var g = new Vector3[rn + 1, cn + 1];
            for (int i = 0; i <= rn; i++) for (int j = 0; j <= cn; j++)
            {
                float t = (i / (float)rn - 0.5f) * 1.16f, x = -0.2f + (j / (float)cn - 0.5f) * 0.72f, over = Mathf.Max(0f, Mathf.Abs(t) - 0.385f);
                g[i, j] = V(x + (over > 0f ? 0.015f * Mathf.Sin(j * 2.2f) : 0f), 0.772f - over * 0.95f, Mathf.Sign(t) * (Mathf.Min(Mathf.Abs(t), 0.385f) + over * 0.12f + (over > 0f ? 0.012f + 0.012f * Mathf.Sin(j * 1.9f) : 0f)));
            }
            using (b.Of(Finish.Cloth))
                for (int i = 0; i < rn; i++) for (int j = 0; j < cn; j++)
                {
                    var q = (g[i, j] + g[i + 1, j + 1]) * 0.5f; var way = Y + V(0, 0, q.Y < 0.76f ? Mathf.Sign(q.Z) * 3f : 0f);
                    var c = (i + j) % 2 == 0 ? cloth : (i & 1) == 0 ? cloth.Lerp(Linen, 0.55f) : Linen;
                    b.Fan(c, way, [g[i, j], g[i, j + 1], g[i + 1, j + 1], g[i + 1, j]]);
                }
            var bp = V(-0.24f, 0.775f, 0.02f);
            Woven(b, bp, 0.16f, 0.2f, 0.15f, Wicker, 0.72f);
            Rod(b, 0.012f, Wicker.Darkened(0.2f), bp + V(-0.19f, 0.14f, 0), bp + V(-0.15f, 0.27f, 0), bp + V(0, 0.33f, 0), bp + V(0.15f, 0.27f, 0), bp + V(0.19f, 0.14f, 0));
            Loaf(b, bp + V(0.02f, 0.13f, 0.01f), 35f, 0.8f); if (Rich) { Bottle(b, bp + V(-0.09f, 0.03f, 0.04f), Palette.Hex("#4c8a5a")); Fruit(b, bp + V(0.1f, 0.16f, -0.06f), 0.045f, Apple, 3); }
            TableItems(b, rnd, 0.768f, new[] { 0.55f }, 0.05f);
        }

        internal static readonly Vector2[] ArrowOf = { new(-0.16f, -0.12f), new(-0.11f, 0f), new(-0.17f, 0.125f), new(0.52f, 0.135f), new(0.54f, 0.185f), new(0.71f, 0f), new(0.54f, -0.185f), new(0.52f, -0.13f) };

        internal static void Signpost(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 30); seed &= 0xffff;
            var wood = Palette.Wood;
            b.Limb(new[] { V(0, 0, 0), V(0.015f, 0.7f, 0.01f), V(-0.01f, 1.4f, 0), V(0.005f, 1.98f, 0) }, new[] { 0.115f, 0.092f, 0.085f, 0.072f }, wood, N(8, 6), seed: 3);
            Turn(b, Vector3.Zero, Palette.WoodDark, 9, 0.08f, 1.88f, 0.108f, 1.905f, 0.108f, 1.945f, 0.05f, 1.97f, 0.072f, 2.02f, 0.05f, 2.08f, 0, 2.1f);
            var cols = new[] { Palette.WoodLight, Pick(color, Teal), Palette.Hex("#e8a33a") };
            float[] ys = { 1.62f, 1.3f, 0.98f }, yaws = { 20f + Rf(rnd, -10, 10), 160f + Rf(rnd, -10, 10), -70f + Rf(rnd, -10, 10) };
            for (int i = 0; i < 3; i++)
                using (b.PushXf(new Transform3D(new Basis(Y, Mathf.DegToRad(yaws[i])) * new Basis(Vector3.Back, 0.05f * (H(seed, i) - 0.5f)), V(0, ys[i], 0))))
                using (b.PushXf(V(0, 0, -0.125f)))
                {
                    var c = cols[i];
                    // (an arrow notched at its tail: two halves of a board, so each has an outline that opens nowhere)
                    void Half(int s, float k, float z0, float z1, Color col, float dx)
                    {
                        Vector3 Q(float x, float y, float z) => V(x * k + dx, y * k * s, z);
                        float[] xs = s > 0 ? new[] { -0.11f, 0.71f, 0.54f, 0.52f, -0.17f } : new[] { -0.11f, 0.71f, 0.54f, 0.52f, -0.16f }, yy = { 0f, 0f, 0.185f, 0.133f, 0.123f };
                        Span<Vector3> f = stackalloc Vector3[5], e = stackalloc Vector3[5];
                        for (int q = 0; q < 5; q++) { f[q] = Q(xs[q], yy[q], z0); e[q] = Q(xs[q], yy[q], z1); }
                        b.Fan(col, Fwd, f);
                        if (z1 <= z0) return;
                        b.Fan(col.Darkened(0.1f), Vector3.Back, e);
                        for (int q = 1; q < 5; q++) { int n = (q + 1) % 5; var mid = (f[q] + f[n]) * 0.5f - Q(0.25f, 0.06f, z0); b.Fan(col.Darkened(0.12f), V(mid.X, mid.Y, 0), [f[q], f[n], e[n], e[q]]); }
                    }
                    foreach (int s in Sides) Half(s, 1f, -0.032f, 0.032f, c, 0f);
                    if (!Rich) continue;
                    foreach (int s in Sides) Half(s, 0.88f, -0.0345f, -0.0345f, c.Lightened(0.24f), 0.03f);
                    b.Sweep(new[] { V(0.02f, -0.03f, -0.036f), V(0.12f, 0.03f, -0.036f), V(0.22f, -0.015f, -0.036f), V(0.33f, 0.025f, -0.036f), V(0.45f, 0, -0.036f) }, Same(0.005f, 5), Same(0.012f, 5), Palette.WoodDark.Darkened(0.35f), 4);
                    foreach (float y in new[] { 0.065f, -0.07f }) b.Rivet(V(-0.03f, y, -0.034f), Fwd, 0.02f, Iron);
                    SnowOn(b, V(0.25f, 0.13f, 0), 0.28f, 0.05f, 0.035f, seed + i);
                }
            for (int i = 0; i < N(6, 3); i++) { var p = D(i * 1.1f + seed) * (0.17f + 0.05f * H(seed, 10 + i)); b.Lump(p + Y * 0.035f, V(0.1f, 0.08f, 0.09f), StoneOf(seed, 20 + i, null, 0.3f), i, N(1, 0), 0.2f); }
            for (int i = 0; i < N(5, 2); i++) { var p = D(i * 1.7f + 0.4f + seed) * 0.27f; Tuft(b, p, 0.2f, seed + i); if ((i & 1) == 0) Bloom(b, p + V(0.03f, 0, 0), 0.2f + 0.08f * H(seed, 30 + i), FieldFlowers[(i + seed) % 6], 0, i); }
            // a small bird on top, looking about
            if (Rich && !InSnow && H(seed, 77) < 0.5f)
                using (b.PushXf(new Transform3D(new Basis(Y, H(seed, 78) * 6f), V(0, 2.09f, 0))))
                {
                    var bc = Palette.Hex(H(seed, 79) < 0.5f ? "#5a86c4" : "#8a6a4c"); var breast = Palette.Hex("#e8843a");
                    Loft(b, bc, 7, new[] { V(0, 0.045f, 0.15f), V(0, 0.05f, 0.07f), V(0, 0.055f, 0), V(0, 0.09f, -0.045f), V(0, 0.115f, -0.06f) }, new[] { 0.012f, 0.03f, 0.048f, 0.04f, 0.02f });
                    b.Ellipsoid(V(0, 0.05f, -0.022f), V(0.036f, 0.038f, 0.036f), breast, 5, 7); b.Sphere(V(0, 0.115f, -0.05f), 0.034f, bc, 5, 7); Loft(b, Gilt, 4, new[] { V(0, 0.112f, -0.08f), V(0, 0.107f, -0.108f) }, new[] { 0.009f, 0.002f });
                    foreach (int s in Sides) b.Sphere(V(s * 0.022f, 0.122f, -0.07f), 0.007f, Palette.Ink, 3, 5);
                }
        }

        internal static void BannerPole(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var cloth = Pick(color, Palette.Fabric[6]); var dk = Palette.WoodDark;
            using (b.Of(Finish.Stone))
            {
                Turn(b, Vector3.Zero, Palette.Stone.Darkened(0.08f), N(8, 14), 0.3f, 0, 0.32f, 0.02f, 0.32f, 0.12f, 0.295f, 0.15f, 0, 0.15f);
                Turn(b, Y * 0.14f, Palette.Stone.Lightened(0.04f), N(8, 14), 0.2f, 0, 0.215f, 0.02f, 0.2f, 0.12f, 0.17f, 0.14f, 0, 0.14f);
            }
            Turn(b, Vector3.Zero, dk, 9, 0.11f, 0.26f, 0.125f, 0.31f, 0.08f, 0.38f, 0.068f, 0.5f, 0.09f, 0.54f, 0.09f, 0.6f, 0.062f, 0.64f, 0.052f, 2.9f, 0.082f, 2.93f, 0.082f, 2.98f, 0.04f, 3.0f);
            Turn(b, Y * 2.98f, Gilt, 9, 0.03f, 0, 0.055f, 0.03f, 0.085f, 0.09f, 0.055f, 0.15f, 0.03f, 0.17f, 0.045f, 0.2f, 0, 0.32f);
            b.Cylinder(V(-0.44f, 2.78f, -0.07f), V(0.44f, 2.78f, -0.07f), 0.03f, 0.03f, dk, N(8, 5));
            foreach (int s in Sides)
            {
                b.Sphere(V(s * 0.46f, 2.78f, -0.07f), 0.045f, Gilt, N(5, 3), N(8, 5));
                if (Rich) { Rod(b, 0.008f, Rope, V(s * 0.4f, 2.8f, -0.07f), V(s * 0.2f, 2.9f, -0.04f), V(0, 2.96f, 0)); Curl(b, V(s * 0.12f, 2.68f, 0), X * s, 0.07f, 0.012f, 2.6f, -1.2f, 0.01f, Iron); }
            }
            // the banner: loops over its bar, folds in the wind, two swallow tails, a border, the lantern of Hearthwick
            float hem = 1.62f, top = 2.74f;
            // (the border's columns and rows are there twice: once in its colour, once in the cloth's)
            float[] us = Rich ? new[] { 0f, 0.075f, 0.075f, 0.15f, 0.25f, 0.35f, 0.45f, 0.5f, 0.55f, 0.65f, 0.75f, 0.85f, 0.925f, 0.925f, 1f } : new[] { 0f, 0.09f, 0.09f, 0.5f, 0.91f, 0.91f, 1f }, vs = Rich ? new[] { 0f, 0.14f, 0.28f, 0.42f, 0.56f, 0.7f, 0.82f, 0.91f, 0.91f, 1f } : new[] { 0f, 0.5f, 0.91f, 0.91f, 1f };
            int m = us.Length - 1, n = vs.Length - 1;
            Vector3 P(float u, float v) { float w = 0.045f * Mathf.Sin(u * 7f + v * 2.6f) * v + 0.02f * Mathf.Sin(u * 13f + 1f) * v; return V((u - 0.5f) * 0.72f * (1f - 0.05f * v), top - (top - hem - 0.24f * (1f - Mathf.Abs(u * 2f - 1f)) * v * v) * v, -0.075f - w - 0.05f * v * v); }
            var g = new Vector3[n + 1, m + 1]; for (int i = 0; i <= n; i++) for (int j = 0; j <= m; j++) g[i, j] = P(us[j], vs[i]);
            using (b.Of(Finish.Cloth))
            {
                Color C(int i, int j) => j <= 1 || j >= m - 1 || i >= n - 1 ? Gilt : cloth;
                b.Grid(g, cloth, doubleSided: true, inside: (i, j) => g[i, j] + V(0, 0, 1), colorAt: C, backColorAt: (i, j) => C(i, j).Darkened(0.2f));
                if (Rich)
                {
                    for (int k = 0; k < 5; k++) { float x = (k - 2) * 0.165f; Ring3(b, V(x, 2.77f, -0.07f), 0.04f, 0.045f, cloth.Darkened(0.12f)); }
                    // the charge: a sun over a house with a light in it, sewn on
                    Vector3 Q(float x, float y) { float u = x / 0.72f + 0.5f, v = (top - y) / (top - hem); return P(u, v) + Fwd * 0.012f; }
                    var c = V(0, 2.42f, 0); var disc = new Vector3[12]; for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; disc[k] = Q(0.085f * Mathf.Cos(a), c.Y + 0.085f * Mathf.Sin(a)); }
                    b.Fan(Gilt.Lightened(0.15f), Fwd, disc);
                    for (int k = 0; k < 12; k++) { float a = Mathf.Tau * (k + 0.5f) / 12f, r = (k & 1) == 0 ? 0.185f : 0.15f; b.Fan(Gilt, Fwd, [Q(0.1f * Mathf.Cos(a - 0.18f), c.Y + 0.1f * Mathf.Sin(a - 0.18f)), Q(r * Mathf.Cos(a), c.Y + r * Mathf.Sin(a)), Q(0.1f * Mathf.Cos(a + 0.18f), c.Y + 0.1f * Mathf.Sin(a + 0.18f))]); }
                    b.Fan(Linen, Fwd, [Q(-0.12f, 1.9f), Q(0.12f, 1.9f), Q(0.12f, 2.06f), Q(0, 2.17f), Q(-0.12f, 2.06f)]);
                    foreach (int s in Sides) b.Fan(Gilt, Fwd, [Q(0, 2.215f), Q(0, 2.165f), Q(s * 0.17f, 2.01f), Q(s * 0.17f, 2.06f)]);
                    b.Fan(cloth.Darkened(0.15f), Fwd, [Q(-0.035f, 1.9f) + Fwd * 0.003f, Q(0.035f, 1.9f) + Fwd * 0.003f, Q(0.035f, 1.99f) + Fwd * 0.003f, Q(0, 2.02f) + Fwd * 0.003f, Q(-0.035f, 1.99f) + Fwd * 0.003f]);
                }
                else { using (b.PushXf(V(0, 2.25f, -0.1f))) b.Cylinder(V(0, 0, -0.03f), V(0, 0, 0.02f), 0.15f, 0.15f, Gilt, 8); }
            }
            foreach (float u in new[] { 0f, 1f }) { var e = P(u, 1f); b.Sphere(e - Y * 0.03f, 0.026f, Gilt, N(5, 3), N(7, 4)); if (Rich) for (int k = 0; k < 4; k++) b.Blade(e - Y * 0.04f, e + D(k * 1.57f) * 0.02f - Y * 0.13f, 0.01f, Gilt.Darkened(0.1f), 0f, 1); }

            static void Ring3(MeshBuilder b, Vector3 c, float r, float w, Color col)
            {
                var p = new Vector3[9]; for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 8f; p[i] = c + V(0, Mathf.Sin(a), Mathf.Cos(a)) * r; }
                b.Sweep(p, Same(w * 0.5f, 9), Same(0.006f, 9), col, 4, roundCaps: false);
            }
        }

        /// <summary>The founder: a traveller in a tunic and tall boots, a cloak blown to one side, a staff in one hand, a lantern held high in
        /// the other, their dog at their feet, on an eight-sided plinth with a gilt shield.</summary>
        internal static void Statue(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var st = Pick(color, Palette.Hex("#b9bfb4")); var dk = st.Darkened(0.14f); var li = st.Lightened(0.08f); var ba = Palette.Hex("#a9a196");
            using var _ = b.Of(Finish.Stone);
            var plinth = b.PushXf(Vector3.Zero, 22.5f);
            foreach (var (y0, r, h) in new[] { (0f, 0.7f, 0.12f), (0.12f, 0.6f, 0.12f), (0.24f, 0.52f, 0.1f) })
                Turn(b, Y * y0, Tone(ba, -0.08f + y0 * 0.4f), N(8, 14), r, 0, r + 0.02f, 0.02f, r + 0.02f, h - 0.03f, r - 0.01f, h, 0, h);
            Turn(b, Vector3.Zero, ba.Lightened(0.06f), N(8, 14), 0.48f, 0.34f, 0.46f, 0.4f, 0.42f, 0.43f, 0.41f, 0.95f, 0.45f, 0.98f, 0.51f, 1.03f, 0.51f, 1.09f, 0, 1.09f);
            for (int k = 0; k < 8 && Rich; k++)
            {
                float a = Mathf.Tau * (k + 0.5f) / 8f; var d = D(a); var u = d.Cross(Y);
                if (k == 6) continue;
                b.Border(d * 0.385f + Y * 0.69f, u, d, 0.27f, 0.4f, 0.03f, 0.02f, ba.Lightened(0.14f));
                if (k % 2 == 1) Rosette(b, d * 0.395f + Y * 0.7f, u, d, 0.078f, ba.Lightened(0.2f), ba.Lightened(0.05f));
                else b.Fan(ba.Darkened(0.1f), d, [d * 0.389f + Y * 0.54f, d * 0.389f + u * 0.07f + Y * 0.7f, d * 0.389f + Y * 0.86f, d * 0.389f - u * 0.07f + Y * 0.7f]);
            }
            plinth.Dispose();
            b.RoundBox(V(0, 0.69f, -0.395f), V(0.27f, 0.3f, 0.03f), 0.012f, Gilt, 1); if (Rich) Rosette(b, V(0, 0.7f, -0.412f), X, Fwd, 0.085f, Gilt.Lightened(0.2f), Barn, 8);
            const float y = 1.09f;
            // the tunic, in soft folds to the knees
            int m = N(24, 10); float[] tr = { 0.275f, 0.255f, 0.21f, 0.165f, 0.185f, 0.205f, 0.17f, 0.085f }, ty = { 0.36f, 0.42f, 0.56f, 0.68f, 0.8f, 0.89f, 0.97f, 1.03f }, tz = { 0, 0, 0.01f, 0.01f, 0.02f, 0.02f, 0.03f, 0.02f };
            var g = new Vector3[8, m];
            for (int i = 0; i < 8; i++) for (int j = 0; j < m; j++)
            {
                float a = Mathf.Tau * j / m, w = Rich ? Mathf.Cos(a * 8f) : 0f, k = 1f + 0.07f * w * Mathf.Max(0f, 1f - i / 3f);
                g[i, j] = V(Mathf.Cos(a) * tr[i] * k, y + ty[i] + (i == 0 ? 0.02f * w : 0f), tz[i] + Mathf.Sin(a) * tr[i] * 0.72f * k);
            }
            b.Grid(g, st, wrapU: true, inside: (i, _) => V(0, y + ty[i], tz[i]), colorAt: (_, j) => Tone(st, (j + 1) % 3 != 0 ? 0.04f : -0.06f));
            b.Cylinder(V(0, y + 0.37f, 0), V(0, y + 0.375f, 0), 0.24f, 0.2f, dk.Darkened(0.3f), N(12, 7), true, false);
            foreach (int s in Sides)
            {
                Vector3 Q(float x, float h, float z) => V(s * x, y + h, z);
                Loft(b, st, 8, new[] { Q(0.1f, 0.44f, 0), Q(0.105f, 0.27f, -0.005f) }, new[] { 0.085f, 0.075f });
                Loft(b, dk, 8, new[] { Q(0.11f, 0.29f, -0.005f), Q(0.11f, 0.25f, -0.005f), Q(0.112f, 0.12f, 0), Q(0.115f, 0.03f, 0) }, new[] { 0.097f, 0.088f, 0.071f, 0.08f });
                Loft(b, dk, 8, new[] { Q(0.115f, 0.045f, 0.05f), Q(0.12f, 0.045f, -0.06f), Q(0.125f, 0.04f, -0.16f) }, new[] { 0.07f, 0.068f, 0.042f }, 0.66f);
            }
            // the cloak
            int kk = N(16, 6); float[] ct = { 0, 0.25f, 0.5f, 0.75f, 1f }, cr = { 0.16f, 0.235f, 0.27f, 0.32f, 0.38f }, ch = { 0.98f, 0.86f, 0.62f, 0.34f, 0.05f };
            var cl = new Vector3[5, kk + 1];
            for (int i = 0; i < 5; i++) for (int j = 0; j <= kk; j++)
            {
                float a = Mathf.Lerp(-0.2f, Mathf.Pi + 0.2f, j / (float)kk), f = 1f + 0.12f * ct[i] * Mathf.Cos(j * Mathf.Tau / 4f);
                cl[i, j] = V(Mathf.Cos(a) * cr[i] * f + 0.1f * ct[i] * ct[i], y + ch[i] + 0.03f * ct[i] * Mathf.Sin(j * 1.3f), 0.03f + Mathf.Sin(a) * cr[i] * 0.85f * f + 0.05f * ct[i]);
            }
            b.Grid(cl, dk, doubleSided: true, inside: (i, _) => V(0, y + ch[i], 0), colorAt: (_, j) => Tone(dk, j % 4 < 2 ? 0.1f : -0.04f), backColorAt: (_, _) => dk.Darkened(0.2f));
            b.Lathe(V(0, y + 0.66f, 0.01f), new Vector2[] { new(0.17f, -0.026f), new(0.182f, -0.02f), new(0.182f, 0.02f), new(0.17f, 0.026f) }, dk, N(18, 9), 0.74f); b.Box(V(0, y + 0.66f, -0.13f), V(0.07f, 0.07f, 0.025f), li);
            // the head: a face with a nose and a smile, hair back over the brow, a braid over one shoulder
            var c = V(0, y + 1.24f, -0.02f); int R = N(9, 6), hn = N(16, 9); var hg = new Vector3[R + 1, hn];
            for (int i = 0; i <= R; i++) for (int j = 0; j < hn; j++) { float t = Mathf.Pi * i / R, a = Mathf.Tau * j / hn, h = Mathf.Cos(t), jaw = 1f - 0.2f * Mathf.Max(0f, -h - 0.1f); hg[i, j] = c + V(Mathf.Sin(t) * Mathf.Sin(a) * 0.175f * jaw, h * 0.2f, -Mathf.Sin(t) * Mathf.Cos(a) * 0.175f * (0.5f + 0.5f * jaw)); }
            b.Grid(hg, st, wrapU: true, inside: (_, _) => c);
            Loft(b, st, 7, new[] { V(0, y + 1.0f, 0.01f), V(0, y + 1.1f, 0) }, new[] { 0.075f, 0.062f });
            b.Sweep(new[] { c + V(0, 0.02f, -0.165f), c + V(0, -0.03f, -0.198f), c + V(0, -0.045f, -0.17f) }, new[] { 0.012f, 0.024f, 0.014f }, new[] { 0.012f, 0.02f, 0.01f }, li, 6);
            b.Sweep(new[] { c + V(-0.05f, -0.09f, -0.155f), c + V(0, -0.103f, -0.168f), c + V(0.05f, -0.09f, -0.155f) }, new[] { 0.008f, 0.012f, 0.008f }, new[] { 0.006f, 0.01f, 0.006f }, dk, 5);
            foreach (int s in Sides)
            {
                b.Sweep(new[] { c + V(s * 0.035f, 0, -0.168f), c + V(s * 0.068f, 0.008f, -0.163f), c + V(s * 0.1f, -0.004f, -0.14f) }, new[] { 0.006f, 0.014f, 0.005f }, new[] { 0.005f, 0.01f, 0.004f }, dk.Darkened(0.25f), 5);
                if (Rich) b.Sweep(new[] { c + V(s * 0.03f, 0.045f, -0.168f), c + V(s * 0.07f, 0.06f, -0.162f), c + V(s * 0.11f, 0.043f, -0.138f) }, Same(0.007f, 3), Same(0.007f, 3), dk, 5);
            }
            if (Rich)
            {
                for (int k = 0; k < 11; k++) { float a = -0.1f + 3.34f * k / 10f; var o = D(a); b.Sweep(new[] { c + V(0, 0.2f, -0.06f), c + o * 0.13f + V(0, 0.17f, 0), c + o * 0.195f + V(0, 0.04f, 0), c + o * 0.17f + V(0, -0.13f, 0.02f), c + o * 0.1f + V(0, -0.2f, 0.05f) }, new[] { 0.03f, 0.05f, 0.055f, 0.045f, 0.02f }, new[] { 0.018f, 0.028f, 0.03f, 0.028f, 0.015f }, Tone(dk, 0.09f * (k % 2)), 6); }
                for (int k = 0; k < 6; k++) { float q = (k - 2.5f) / 2.5f; b.Sweep(new[] { c + V(0.02f, 0.205f, -0.02f), c + V(0.02f + q * 0.07f, 0.19f, -0.1f), c + V(q * 0.13f + 0.01f, 0.125f - 0.03f * Mathf.Abs(q), -0.165f + 0.035f * Mathf.Abs(q)), c + V(q * 0.175f, 0.06f - 0.05f * Mathf.Abs(q), -0.15f + 0.07f * Mathf.Abs(q)) }, new[] { 0.022f, 0.036f, 0.034f, 0.01f }, new[] { 0.018f, 0.024f, 0.02f, 0.008f }, Tone(dk, 0.09f * (k % 2)), 6); }
                Vector3[] br = { c + V(0.12f, -0.15f, 0.05f), c + V(0.17f, -0.27f, -0.04f), c + V(0.17f, -0.42f, -0.13f), c + V(0.14f, -0.58f, -0.165f) };
                for (int k = 0; k < 7; k++) { float u = k / 7f * 3f; int i = Math.Min((int)u, 2); b.Lump(br[i].Lerp(br[i + 1], u - i), V(0.05f - 0.003f * k, 0.042f, 0.042f), Tone(dk, 0.08f * (k % 2)), k, 1, 0.05f); }
                b.Sweep(new[] { c + V(-0.2f, -0.2f, -0.05f), c + V(-0.19f, -0.19f, 0.1f), c + V(0, -0.2f, 0.19f), c + V(0.19f, -0.19f, 0.1f), c + V(0.2f, -0.2f, -0.05f) }, new[] { 0.03f, 0.06f, 0.075f, 0.06f, 0.03f }, new[] { 0.03f, 0.05f, 0.06f, 0.05f, 0.03f }, li, 8);
            }
            else b.Lump(c + V(0, 0.05f, 0.05f), V(0.2f, 0.19f, 0.18f), dk, 3, 0, 0.05f);
            void Arm(Vector3 s, Vector3 e, Vector3 h) { Loft(b, st, 8, new[] { s, s.Lerp(e, 0.5f), e, e.Lerp(h, 0.5f), h }, new[] { 0.075f, 0.07f, 0.062f, 0.06f, 0.075f }); b.Sphere(h + (h - e).Normalized() * 0.05f, 0.048f, li, N(6, 4), N(8, 5)); }
            Arm(V(-0.19f, y + 0.88f, 0.02f), V(-0.34f, y + 0.64f, -0.06f), V(-0.36f, y + 0.72f, -0.26f)); Arm(V(0.19f, y + 0.88f, 0.02f), V(0.37f, y + 0.95f, -0.1f), V(0.42f, y + 1.2f, -0.2f));
            Loft(b, dk, 7, new[] { V(-0.37f, y, -0.3f), V(-0.365f, y + 0.6f, -0.305f), V(-0.37f, y + 1.2f, -0.29f), V(-0.35f, y + 1.36f, -0.29f), V(-0.29f, y + 1.42f, -0.29f), V(-0.25f, y + 1.36f, -0.29f), V(-0.29f, y + 1.31f, -0.29f) }, new[] { 0.026f, 0.022f, 0.024f, 0.022f, 0.02f, 0.017f, 0.008f });
            // the lantern, gilt: the only thing on it that shines, and it does after dark
            using (b.Of(Finish.Metal))
            {
                var L = V(0.43f, y + 1.29f, -0.22f); Rod(b, 0.009f, Gilt, L + V(-0.05f, 0.02f, 0), L + V(0, 0.09f, 0), L + V(0.05f, 0.02f, 0)); var q = L - Y * 0.24f;
                Turn(b, q, Gilt, 8, 0.02f, 0.27f, 0.03f, 0.25f, 0.085f, 0.2f, 0.09f, 0.185f, 0.06f, 0.18f); Turn(b, q, Gilt, 8, 0.07f, 0.045f, 0.085f, 0.02f, 0.05f, 0, 0, 0);
                b.Use(Mat.NightGlow); Turn(b, q, Palette.Glass, 8, 0.066f, 0.04f, 0.062f, 0.182f); Plain(b);
            }
            // the dog, sitting at their feet
            var dg = V(0.29f, y, -0.18f);
            Loft(b, st, 8, new[] { dg + V(0, 0.09f, 0.1f), dg + V(0, 0.18f, 0.05f), dg + V(0, 0.3f, -0.02f), dg + V(0, 0.38f, -0.05f) }, new[] { 0.08f, 0.1f, 0.085f, 0.06f }); b.Sphere(dg + V(0, 0.45f, -0.08f), 0.075f, st, N(7, 4), N(9, 6));
            Loft(b, li, 7, new[] { dg + V(0, 0.44f, -0.12f), dg + V(0, 0.425f, -0.19f), dg + V(0, 0.42f, -0.21f) }, new[] { 0.045f, 0.032f, 0.02f });
            foreach (int s in Sides)
            {
                Loft(b, dk, 6, new[] { dg + V(s * 0.05f, 0.5f, -0.06f), dg + V(s * 0.085f, 0.49f, -0.05f), dg + V(s * 0.095f, 0.4f, -0.06f) }, new[] { 0.02f, 0.035f, 0.012f }, 0.5f);
                Loft(b, st, 6, new[] { dg + V(s * 0.05f, 0.25f, -0.07f), dg + V(s * 0.05f, 0.12f, -0.1f), dg + V(s * 0.05f, 0.02f, -0.13f) }, new[] { 0.034f, 0.028f, 0.034f }); b.Sphere(dg + V(s * 0.07f, 0.07f, 0.06f), 0.07f, st, N(6, 3), N(8, 5));
            }
            if (Rich) foreach (var (p, r) in new[] { (V(-0.45f, 0.13f, -0.35f), 0.09f), (V(0.5f, 0.24f, 0.12f), 0.07f), (V(-0.25f, 1.1f, 0.36f), 0.08f) }) b.Lump(p, V(r * 1.4f, r * 0.4f, r), Vary(MossG, seed, (int)(p.X * 99f), 0.2f), seed + 3, 1, 0.22f);
            SnowOn(b, c + Y * 0.19f, 0.15f, 0.14f, 0.05f, 1); SnowOn(b, V(-0.1f, 1.1f, 0.3f), 0.26f, 0.14f, 0.05f, 2);
            for (int k = 0; k < N(9, 0); k++) { var p = D(k * 0.7f + 0.2f) * (0.74f + 0.06f * H(9, k)); Tuft(b, p, 0.16f, k); if (k % 2 == 0) Bloom(b, p + V(0.02f, 0, 0.02f), 0.16f + 0.12f * H(10, k), FieldFlowers[k % 6], k % 3, k); }
        }

        /// <summary>One side of a tent's roof: `stripes` strips of cloth from the eave a - c up to top, sagging between their seams.</summary>
        internal static void TentSide(MeshBuilder b, Vector3 a, Vector3 c, Vector3 top, int stripes, Color c0, Color c1, float sag)
        {
            var o = (a + c) * 0.5f - V(top.X, a.Y, top.Z); o = o.Normalized();
            int rows = N(5, 1), cols = N(2, 1);
            Vector3 P(float u, float t) => a.Lerp(c, u).Lerp(top, t) + (Y * -sag - o * (sag * 0.35f)) * (Rich ? 4f * t * (1f - t) : 0f) + o * (Rich ? 0.05f * Mathf.Sin(Mathf.Pi * Mathf.PosMod(u * stripes, 1f)) * (1f - t) : 0f);
            using var _ = b.Of(Finish.Cloth);
            for (int i = 0; i < stripes; i++)
            {
                var g = new Vector3[rows + 1, cols + 1];
                for (int r = 0; r <= rows; r++) for (int j = 0; j <= cols; j++) g[r, j] = P((i + Mathf.Min(j / (float)cols, 0.9999f)) / stripes, r / (float)rows);
                b.Grid(g, (i & 1) == 0 ? c0 : c1, doubleSided: true, inside: (r, j) => g[r, j] - Y - o);
            }
        }

        internal static void Tent(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 51); seed &= 0xffff;
            var c1 = Pick(color, Palette.Fabric[(seed % 4) switch { 0 => 6, 1 => 3, 2 => 1, _ => 0 }]); var c2 = Linen; var dk = Palette.WoodDark;
            const float h = 1.35f, eave = 2.05f, apex = 2.9f, e = h + 0.12f;
            foreach (int sx in Sides) foreach (int sz in Sides)
            {
                Turn(b, V(sx * h, 0, sz * h), dk, 9, 0.1f, 0, 0.1f, 0.08f, 0.062f, 0.12f, 0.054f, 1.0f, 0.075f, 1.04f, 0.054f, 1.08f, 0.048f, eave, 0.075f, eave + 0.05f, 0.058f, eave + 0.13f, 0, eave + 0.17f);
                if (Rich) Rod(b, 0.008f, Rope, V(sx * h, eave - 0.05f, sz * h), V(sx * (h + 0.38f), 0.03f, sz * (h + 0.38f)));
                if (Rich) b.Limb(V(sx * (h + 0.4f), 0, sz * (h + 0.4f)), V(sx * (h + 0.34f), 0.14f, sz * (h + 0.34f)), 0.02f, 0.022f, Palette.WoodLight, 4);
            }
            b.Cylinder(V(0, eave - 0.1f, 0), V(0, apex, 0), 0.045f, 0.04f, dk, N(8, 5));
            Turn(b, Y * apex, Gilt, 9, 0.045f, -0.02f, 0.09f, 0.02f, 0.1f, 0.09f, 0.04f, 0.15f, 0.02f, 0.3f, 0, 0.32f);
            using (b.Of(Finish.Cloth)) b.Sweep(new[] { V(0.01f, apex + 0.25f, 0), V(0.13f, apex + 0.27f, 0.02f), V(0.27f, apex + 0.21f, -0.02f), V(0.42f, apex + 0.24f, 0.03f) }, Same(0.008f, 4), new[] { 0.075f, 0.062f, 0.042f, 0.003f }, c1, 4);
            var cs = new[] { V(-e, eave, -e), V(e, eave, -e), V(e, eave, e), V(-e, eave, e) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 A = cs[i], B = cs[(i + 1) & 3]; var n = ((A + B) * 0.5f - Y * eave).Normalized();
                TentSide(b, A, B, Y * apex, 8, c1, c2, 0.13f);
                b.Valance(A + n * 0.02f + Y * 0.02f, B + n * 0.02f + Y * 0.02f, n, 0.22f, 2f * e / 8f, c2, c1);
                for (int q = 0; q < 2; q++) SnowOn(b, A.Lerp(B, 0.3f + 0.4f * q).Lerp(Y * apex, 0.42f) - Y * 0.1f, 0.34f, 0.3f, 0.07f, seed + i * 2 + q);
            }
            // a trestle table of goods under it, hung with cloth, a barrel and a sack behind
            b.RoundBox(V(0, 0.8f, -0.55f), V(2.1f, 0.065f, 0.7f), 0.02f, Palette.WoodLight, 1);
            foreach (float sx in new[] { -0.85f, 0.85f }) foreach (int s in Sides) b.Beam(V(sx, 0, -0.55f + s * 0.28f), V(sx, 0.78f, -0.55f - s * 0.12f), s > 0 ? 0.07f : 0.062f, 0.06f, Palette.Wood);
            Hanging(b, V(-1.03f, 0.77f, -0.91f), V(1.03f, 0.77f, -0.91f), Fwd, 0.42f, c1, c2, 0.26f, 0.045f, 0.02f);
            int first = rnd.Next(7);
            for (int i = 0; i < 3; i++) MarketGoods(b, -0.62f + i * 0.63f, 0.833f, -0.55f, 0.54f, 0.46f, first + i * 2, rnd);
            using (b.PushXf(V(0.9f, 0, 0.6f), Rf(rnd, 0, 90f))) Barrel(b, -1, seed);
            Sack(b, V(-0.85f, 0, 0.55f), 0.9f, Burlap);
            if (Rich) { Woven(b, V(-0.35f, 0, 0.75f), 0.17f, 0.22f, 0.22f, Wicker); FruitPile(b, V(-0.35f, 0.16f, 0.75f), 0.18f, 0.055f, Apple, rnd, 10); b.HangingLantern(V(0, eave - 0.08f, -0.0f), 0.18f, 1f); Plain(b); }
        }

        internal static void NoticeBoard(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 52); seed &= 0xffff;
            var dk = Palette.WoodDark; var wood = Palette.WoodLight;
            foreach (int sx in Sides)
            {
                b.RoundBox(V(sx * 0.9f, 1.02f, 0), V(0.15f, 1.96f, 0.15f), 0.035f, dk, 1);
                using (b.Of(Finish.Stone)) b.RoundBox(V(sx * 0.9f, 0.07f, 0), V(0.28f, 0.16f, 0.28f), 0.035f, Palette.Stone, 1);
                if (Rich) { b.RoundBox(V(sx * 0.9f, 0.6f, 0), V(0.18f, 0.07f, 0.18f), 0.015f, dk.Darkened(0.15f), 1); b.Arch(V(sx * 0.9f, 0.42f, 0), X * -sx, 0.24f, 0.28f, 0.05f, 0.05f, Palette.Wood); }
                b.RoundBox(V(sx * 0.9f, 1.95f, 0), V(0.1f, 0.09f, 0.62f), 0.02f, dk, 1);
            }
            Palings(b, V(0, 1.25f, 0), X, Fwd, 1.7f, 1.0f, 0.06f, 7, wood, seed);
            foreach (float y in new[] { 1.77f, 0.73f }) b.RoundBox(V(0, y, 0), V(1.76f, 0.075f, 0.1f), 0.018f, dk, 1);
            if (Rich) foreach (int s in Sides) b.Box(V(s * 0.83f, 1.25f, -0.034f), V(0.05f, 1.0f, 0.022f), dk.Lightened(0.05f));
            // its little roof
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.Pi * 0.5f), Vector3.Zero)))
            {
                BuildingMesher.SweptGable(b, 0.37f, 1.95f, 0.34f, -1.08f, 1.08f, "rooftiles", Pick(color, Palette.RoofPaint[0]), Cream, seed + 2, 0.3f, 0.04f, InSnow, 0.08f, 0.6f);
                Plain(b);
            }
            foreach (int s in Sides) b.Spike(V(s * 1.08f, 2.3f, 0), 0.22f, Gilt);
            // a carved panel of leaves over the notices would hide them: a painted flower on each side of the lintel instead
            if (Rich) for (int k = -1; k <= 1; k++) Rosette(b, V(k * 0.55f, 1.77f, -0.052f), X, Fwd, 0.05f, k == 0 ? Barn : Teal.Lightened(0.2f));
            // the notices: curling at their corners, written on, pinned one over the other
            for (int i = 0; i < 6; i++)
            {
                float x = -0.6f + 0.24f * i + Rf(rnd, -0.05f, 0.05f), y = 1.25f + ((i & 1) == 0 ? 0.19f : -0.16f) + Rf(rnd, -0.05f, 0.05f), w = Rf(rnd, 0.22f, 0.32f), h = Rf(rnd, 0.27f, 0.36f), z = -0.036f - i * 0.0015f, tilt = Rf(rnd, -0.13f, 0.13f);
                var col = (i % 3) switch { 0 => Palette.Hex("#f6e7c1"), 1 => Linen, _ => Palette.Hex("#efe0d0") };
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, tilt), V(x, y, z))))
                {
                    var g = new Vector3[3, 3];
                    for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) g[r, c] = V((c - 1) * w * 0.5f, (1 - r) * h * 0.5f, r == 2 && c != 1 && Rich ? -0.02f - 0.012f * H(i, c) : 0f);
                    using (b.Of(Finish.Plain)) b.Grid(g, col, inside: (r, c) => g[r, c] - Fwd, doubleSided: true);
                    if (Rich) for (int l = 0; l < 4; l++) { float lw = w * (l == 3 ? 0.4f : 0.68f); b.Fan(l == 0 ? Barn.Darkened(0.15f) : Palette.Ink.Lightened(0.3f), Fwd, [V(-w * 0.36f, h * 0.3f - l * 0.055f, -0.0025f), V(-w * 0.36f + lw, h * 0.3f - l * 0.055f, -0.0025f), V(-w * 0.36f + lw, h * 0.3f - l * 0.055f - (l == 0 ? 0.022f : 0.01f), -0.0025f), V(-w * 0.36f, h * 0.3f - l * 0.055f - (l == 0 ? 0.022f : 0.01f), -0.0025f)]); }
                    b.Sphere(V(0, h * 0.43f, -0.008f), 0.016f, Palette.Fabric[rnd.Next(3)], N(4, 3), N(6, 4));
                }
            }
            if (Rich) { b.HangingLantern(V(-0.99f, 1.88f, -0.2f), 0.06f, 0.75f); Plain(b); for (int i = 0; i < 6; i++) { var p = V((i < 3 ? -0.9f : 0.9f) + 0.2f * Mathf.Cos(i * 2.1f), 0, 0.2f * Mathf.Sin(i * 2.1f)); Tuft(b, p, 0.17f, seed + i); if (i % 2 == 0) Bloom(b, p + V(0.03f, 0, 0), 0.2f, FieldFlowers[(i + seed) % 6], 0, i); } }
        }

        internal static void Shrine(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 53); seed &= 0xffff;
            using (b.Of(Finish.Stone)) { b.RoundBox(V(0, 0.09f, 0), V(0.66f, 0.18f, 0.66f), 0.04f, Palette.Stone, 1); b.RoundBox(V(0, 0.24f, 0), V(0.48f, 0.14f, 0.48f), 0.03f, Palette.Stone.Lightened(0.08f), 1); }
            Turn(b, Vector3.Zero, Palette.Wood, 8, 0.12f, 0.31f, 0.1f, 0.36f, 0.085f, 0.6f, 0.11f, 0.64f, 0.085f, 0.68f, 0.078f, 1.15f, 0.15f, 1.27f, 0.17f, 1.31f);
            // the little house: a painted niche between two gilt columns under a tiled gable
            b.RoundBox(V(0, 1.34f, 0), V(0.54f, 0.06f, 0.44f), 0.012f, Palette.WoodDark, 1);
            b.Box(V(0, 1.6f, 0.19f), V(0.46f, 0.48f, 0.04f), Palette.Hex("#4a6fa5"));
            foreach (int s in Sides) { Turn(b, V(s * 0.21f, 0, -0.14f), Gilt, 7, 0.03f, 1.37f, 0.018f, 1.42f, 0.02f, 1.6f, 0.016f, 1.76f, 0.03f, 1.8f); b.Box(V(s * 0.225f, 1.6f, 0.06f), V(0.03f, 0.48f, 0.28f), Palette.Wood); }
            BuildingMesher.SweptGable(b, 0.33f, 1.8f, 0.34f, -0.27f, 0.27f, "rooftiles", Pick(color, Palette.RoofPaint[1]), Cream, seed + 5, 0.3f, 0.04f, InSnow, 0.075f, 0.5f); Plain(b);
            foreach (int s in Sides) b.Fan(Palette.Wood.Darkened(s < 0 ? 0f : 0.15f), V(0, 0, s), [V(-0.3f, 1.83f, s * 0.2f), V(0.3f, 1.83f, s * 0.2f), V(0, 2.12f, s * 0.2f)]);
            Rosette(b, V(0, 1.92f, -0.205f), X, Fwd, 0.055f, Linen);
            b.Spike(V(0, 2.14f, 0), 0.24f, Gilt);
            // the lady of the road, her veil and her rays, two candles before her that are lit at night
            Loft(b, Palette.Hex("#7fa8d8"), 8, new[] { V(0, 1.37f, 0.05f), V(0, 1.47f, 0.05f), V(0, 1.58f, 0.05f), V(0, 1.63f, 0.05f) }, new[] { 0.085f, 0.07f, 0.062f, 0.03f }, 0.75f);
            b.Sphere(V(0, 1.68f, 0.04f), 0.044f, Palette.Hex("#f4e6c8"), N(6, 4), N(8, 5));
            if (Rich)
            {
                b.Sweep(new[] { V(-0.05f, 1.62f, 0.06f), V(-0.05f, 1.7f, 0.07f), V(0, 1.735f, 0.06f), V(0.05f, 1.7f, 0.07f), V(0.05f, 1.62f, 0.06f) }, Same(0.014f, 5), Same(0.03f, 5), Linen, 5);
                for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); b.Limb(V(0, 1.69f, 0.12f) + d * 0.07f, V(0, 1.69f, 0.12f) + d * (k % 2 == 1 ? 0.12f : 0.155f), 0.008f, 0.001f, Gilt, 3); }
                foreach (int s in Sides) Loft(b, Palette.Hex("#7fa8d8").Lightened(0.08f), 5, new[] { V(s * 0.05f, 1.6f, 0.04f), V(s * 0.055f, 1.54f, 0), V(0, 1.56f, -0.03f) }, new[] { 0.018f, 0.02f, 0.013f });
            }
            foreach (float sx in new[] { -0.13f, 0.13f }) { b.Cylinder(V(sx, 1.37f, -0.08f), V(sx, 1.375f, -0.08f), 0.034f, 0.034f, Gilt, 7); Turn(b, V(sx, 1.37f, -0.08f), Linen, 7, 0.02f, 0, 0.019f, 0.085f, 0, 0.09f); b.Flames(V(sx, 1.457f, -0.08f), 0.056f, sx * 3f, () => b.Ellipsoid(V(sx, 1.485f, -0.08f), V(0.014f, 0.028f, 0.014f), FlameY, 4, 6)); }
            // flowers left at its foot, more growing round it
            for (int i = 0; i < N(10, 4); i++) { float a = i * 0.65f + 0.4f; var p = D(a) * (0.4f + 0.09f * H(seed, i)); if ((i & 1) == 0) Tuft(b, p, 0.16f, seed + i); Bloom(b, p + V(0.02f, 0, 0), 0.16f + 0.14f * H(seed + 1, i), FieldFlowers[rnd.Next(6)], i % 3, seed + i, 1.1f); }
            if (Rich && !InSnow) for (int k = 0; k < 4; k++) { var p = V(-0.09f + 0.06f * k, 0.2f, -0.26f); b.Limb(p + V(0, 0.01f, -0.1f), p + V(0.02f * (k - 1.5f), 0.03f, 0.02f), 0.006f, 0.006f, LeafDk, 3); RoseHead(b, p + V(0.02f * (k - 1.5f), 0.035f, 0.035f), (Y + Fwd * 0.5f).Normalized(), 0.036f, k % 2 == 0 ? Barn : Linen, k); }
        }

        internal static void Milestone(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var st = Pick(color, Palette.Stone.Lightened(0.05f));
            // a rounded slab, leaning a little, its face cut back within a border, the miles carved in
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, 0.09f * (H(seed, 1) - 0.5f)) * new Basis(X, 0.05f), Vector3.Zero)))
            {
                int m = N(11, 6); Vector3 O(int i, float k, float z) { if (i == 0) return V(0.2f * k, -0.05f, z); if (i == m + 1) return V(-0.2f * k, -0.05f, z); float a = Mathf.Pi * (i - 1) / (m - 1f); return V(Mathf.Cos(a) * 0.205f * k, 0.44f + Mathf.Sin(a) * 0.215f * k, z); }
                var g = new Vector3[5, m + 2]; float[] gk = { 0.7f, 0.93f, 1f, 1f, 0.92f }, gz = { -0.118f, -0.13f, -0.1f, 0.1f, 0.13f };
                using (b.Of(Finish.Stone))
                {
                    for (int i = 0; i < 5; i++) for (int j = 0; j < m + 2; j++) g[i, j] = O(j, gk[i], gz[i]);
                    b.Grid(g, st, inside: (_, _) => V(0, 0.35f, 0), colorAt: (i, j) => Vary(i == 0 ? st.Darkened(0.12f) : st, seed + i, j, 0.07f));
                    var f = new Vector3[m + 2]; for (int j = 0; j < m + 2; j++) f[j] = O(j, 0.7f, -0.118f); b.Fan(st.Darkened(0.06f), Fwd, f); for (int j = 0; j < m + 2; j++) f[j] = O(j, 0.92f, 0.13f); b.Fan(st.Darkened(0.05f), Vector3.Back, f);
                    var cut = st.Darkened(0.5f);
                    foreach (var (x, y, w, h) in new[] { (-0.055f, 0.42f, 0.02f, 0.11f), (0f, 0.42f, 0.02f, 0.11f), (0.055f, 0.42f, 0.02f, 0.11f), (0f, 0.48f, 0.16f, 0.018f), (0f, 0.3f, 0.12f, 0.016f), (0f, 0.26f, 0.08f, 0.016f) }) b.Fan(cut, Fwd, [V(x - w * 0.5f, y - h * 0.5f, -0.1195f), V(x + w * 0.5f, y - h * 0.5f, -0.1195f), V(x + w * 0.5f, y + h * 0.5f, -0.1195f), V(x - w * 0.5f, y + h * 0.5f, -0.1195f)]);
                }
                if (InSnow) SnowOn(b, V(0, 0.65f, 0), 0.17f, 0.12f, 0.05f, seed); else { b.Lump(V(0.07f, 0.63f, 0.03f), V(0.12f, 0.045f, 0.1f), MossG, seed, N(1, 0), 0.22f); if (Rich) b.Lump(V(-0.17f, 0.12f, -0.06f), V(0.05f, 0.09f, 0.08f), MossG.Darkened(0.1f), seed + 1, 1, 0.22f); }
            }
            for (int k = 0; k < N(7, 4); k++) { var p = D(k * 0.95f + seed) * V(0.26f, 0, 0.2f); Tuft(b, p, 0.18f + 0.06f * H(seed, k), seed + k); if (k % 3 == 0) Bloom(b, p + V(0.03f, 0, 0), 0.19f, FieldFlowers[(seed + k) % 6], 0, k); }
        }

        internal static void CampTent(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 57); seed &= 0xffff;
            var canvas = Pick(color, Palette.Hex(seed % 2 == 0 ? "#e8dcc0" : "#d9a35a")); var dk = Palette.WoodDark; var trim = color >= 0 ? canvas.Lightened(0.3f) : Barn;
            const float hw = 1.05f, h = 1.45f, half = 1.25f;
            // two sheets over a ridge pole, sagging between their seams and pegged out at the hem
            int rows = N(6, 2), cols = N(12, 2);
            Vector3 P(int s, float u, float t) => V(s * hw * (1f - t) - s * (Rich ? 0.07f * Mathf.Sin(Mathf.Pi * t) : 0f), 0.02f + (h - 0.02f) * t - (Rich ? 0.035f * Mathf.Sin(Mathf.Pi * u) * t + 0.02f * (1f - t) * Mathf.Abs(Mathf.Sin(u * 4f * Mathf.Pi)) * -1f : 0f), Mathf.Lerp(-half, half, u));
            using (b.Of(Finish.Cloth))
            {
                foreach (int s in Sides)
                {
                    var g = new Vector3[rows + 1, cols + 1]; for (int r = 0; r <= rows; r++) for (int j = 0; j <= cols; j++) g[r, j] = P(s, j / (float)cols, r / (float)rows);
                    b.Grid(g, canvas, doubleSided: true, inside: (r, j) => g[r, j] - V(s, 1, 0), colorAt: (r, j) => r == 0 ? trim : Rich && j % 4 == 0 ? canvas.Darkened(0.1f) : canvas, backColorAt: (_, _) => canvas.Darkened(0.3f));
                }
                // the back wall; in front two flaps, tied back to the poles
                b.Fan(canvas.Darkened(0.05f), Vector3.Back, [V(-hw + 0.02f, 0.02f, half), V(hw - 0.02f, 0.02f, half), V(0, h - 0.03f, half)]); b.Fan(canvas.Darkened(0.35f), Fwd, [V(-hw + 0.02f, 0.02f, half - 0.005f), V(hw - 0.02f, 0.02f, half - 0.005f), V(0, h - 0.03f, half - 0.005f)]);
                if (Rich) foreach (int s in Sides)
                {
                    // (gathered at a knot half way up, spreading below it)
                    var g = new Vector3[4, 7]; float[] ft = { 1f, 0.55f, 0.3f, 0f };
                    for (int r = 0; r < 4; r++) for (int j = 0; j < 7; j++)
                    {
                        float q = j / 6f, y0 = 0.03f + (h - 0.06f) * ft[r], edge = hw * (1f - y0 / h), wide = r switch { 0 => 0f, 1 => 0.13f, 2 => 0.16f, _ => 0.4f };
                        g[r, j] = V(s * (edge - 0.015f - wide * q), y0, -half - 0.012f - 0.05f * Mathf.Abs(Mathf.Sin(q * 9.4f)) * (r == 0 ? 0f : 1f));
                    }
                    b.Grid(g, canvas.Lightened(0.05f), doubleSided: true, inside: (r, j) => g[r, j] - Fwd, colorAt: (_, j) => j == 6 ? trim : canvas.Lightened(0.05f), backColorAt: (_, _) => canvas.Darkened(0.2f));
                }
            }
            b.Cylinder(V(0, h + 0.02f, -half - 0.17f), V(0, h + 0.02f, half + 0.17f), 0.038f, 0.038f, dk, N(7, 5));
            foreach (int e in Sides)
            {
                float z = e * (half + 0.11f);
                foreach (int s in Sides) b.Limb(V(s * 0.5f, 0, z), V(-s * 0.05f, h + 0.13f, z + s * 0.02f), 0.036f, 0.028f, dk, N(6, 4));
                if (Rich) Ring(b, V(0, h + 0.02f, z), 0.055f, 0.013f, Rope, 8, 4);
                var peg = V(0, 0, z + e * 0.85f); b.Cylinder(V(0, h + 0.05f, z), peg + Y * 0.06f, 0.008f, 0.008f, Rope, 3, false, false); b.Limb(peg + V(0, -0.02f, e * 0.03f), peg + V(0, 0.13f, -e * 0.03f), 0.022f, 0.026f, Palette.WoodLight, 5);
            }
            for (int k = 0; k < N(4, 0); k++) foreach (int s in Sides) { var p = V(s * (hw + 0.13f), 0, -half + (k + 0.5f) * half * 0.5f); b.Limb(p, p + V(-s * 0.05f, 0.11f, 0), 0.016f, 0.02f, Palette.WoodLight, 4); Rod(b, 0.006f, Rope, p + V(-s * 0.04f, 0.09f, 0), V(s * (hw - 0.03f), 0.06f, p.Z)); }
            // a rolled blanket, a pillow and a pack inside, a row of small flags along the ridge
            var roll = Palette.Fabric[rnd.Next(Palette.Fabric.Length)];
            using (b.Of(Finish.Cloth)) { b.Cylinder(V(-0.32f, 0.12f, -half + 0.28f), V(0.32f, 0.12f, -half + 0.28f), 0.115f, 0.115f, roll, N(11, 7)); if (Rich) foreach (int s in Sides) { for (int k = 0; k < 2; k++) using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(s * (0.322f + 0.002f * k), 0.12f, -half + 0.28f)))) b.Cylinder(Vector3.Zero, Y * (0.002f * -s), 0.075f - 0.035f * k, 0.075f - 0.035f * k, k == 0 ? roll.Lightened(0.25f) : roll, 9); using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(s * 0.18f, 0.12f, -half + 0.28f)))) Ring(b, Vector3.Zero, 0.117f, 0.01f, Leather, 11, 4); } }
            if (Rich) { Sack(b, V(0.45f, 0, 0.4f), 0.7f, Leather.Lightened(0.15f)); b.HangingLantern(V(0, h, -half + 0.2f), 0.12f, 0.8f); Plain(b); }
            for (int i = 0; i < 4; i++) SnowOn(b, V(0.12f * ((i & 1) * 2 - 1), h - 0.1f, -0.9f + 0.6f * i), 0.24f, 0.36f, 0.08f, seed + i);
        }
    }
}
