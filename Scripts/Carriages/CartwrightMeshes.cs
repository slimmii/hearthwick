// The cartwright's workshop (sketched in tools/blender_sketch/cartwright.py): an open shed of posts and arches under a swept
// roof, a gilt wheel as tall as a man in its gable, a hearth to make the tyres hot and an anvil, a bench under a wall of tools, a
// carriage's body growing on trestles, wheels leaning everywhere; and the rail with a horseshoe on every post along the back of the
// places where carriages stand. The workshop's own frame: its middle on the floor, its front looks along -z.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Carriages
{
    static class CartwrightMeshes
    {
        const float HW = 2.95f, HD = 1.95f, Eave = 2.55f, Rise = 1.95f;
        static readonly Vector3 Z = Vector3.Back;
        static readonly Color Wood = Palette.Wood, Dark = Palette.WoodDark, Pale = Palette.WoodLight, Gold = Fittings.Brass, White = Linen, Paint = Palette.Hex("#3f8f8a"), RedP = Palette.Hex("#b5503c");
        static readonly Color Stone = Palette.Hex("#8d877c"), Flag = Palette.Hex("#a9a294"), Blade = Fittings.Steel, Anvil = Palette.Hex("#6a6d76");

        /// <summary>The lantern on the front beam, and the coals: where their lights are.</summary>
        public static readonly Vector3 LanternAt = new(-1.2f, Eave - 0.35f, -HD - 0.06f), Coals = new(-2.2f, 1.1f, 1.2f);

        /// <summary>What one bumps into: where, how large.</summary>
        public static readonly (Vector3 At, Vector3 Size)[] Solid =
        {
            (new(0, -0.35f, 0), new(6.1f, 0.8f, 4.1f)), (new(0, 1.3f, HD), new(6.1f, 2.6f, 0.24f)), (new(-HW, 1.3f, 0.55f), new(0.24f, 2.6f, 2.7f)),
            (new(-HW, 1.3f, -HD), new(0.34f, 2.6f, 0.34f)), (new(HW, 1.3f, -HD), new(0.34f, 2.6f, 0.34f)), (new(-2.2f, 0.4f, 1.2f), new(1.1f, 0.8f, 1.1f)), (new(-1.1f, 0.45f, 0.35f), new(0.6f, 0.8f, 0.4f)),
            (new(1.15f, 0.5f, 1.5f), new(2.7f, 0.9f, 0.62f)), (new(1.4f, 0.75f, -0.05f), new(1.3f, 1.4f, 1.9f)), (new(-1.9f, 0.38f, -0.95f), new(0.9f, 0.7f, 0.9f)),
            (new(3.35f, 0.25f, 0.75f), new(0.4f, 0.5f, 2.3f)), (new(2.62f, 0.6f, -2.3f), new(1f, 1.2f, 0.3f)), (new(-3.2f, 0.55f, -2.2f), new(1f, 1.1f, 0.3f)),
        };

        public static MeshBuilder Workshop()
        {
            var b = new MeshBuilder();
            Floor(b); Frame(b); Roof(b); Hearth(b); Bench(b); Body(b); Stock(b);
            return b;
        }

        static void Floor(MeshBuilder b)
        {
            using var _ = b.Of(Finish.Stone);
            // (the flags on their bed, which goes deep enough for ground that falls away)
            b.Box(V(0, -0.4f, 0), V(6.08f, 0.8f, 4.08f), Rubble);
            if (Rich) for (int i = 0; i < 7; i++) for (int k = 0; k < 5; k++) b.RoundBox(V(-3 + 6f / 7f * (i + 0.5f), 0.01f + 0.012f * H(i, k), -2 + 0.8f * (k + 0.5f)), V(6f / 7f - 0.03f, 0.09f, 0.77f), 0.02f, Tone(Flag, 0.16f * (H(i + 9, k) - 0.5f)), 1);
            else b.Box(V(0, 0.02f, 0), V(6f, 0.06f, 4f), Flag);
        }

        static void Frame(MeshBuilder b)
        {
            foreach (float x in new[] { -HW, 0f, HW })
                foreach (float z in new[] { -HD, HD })
                {
                    if (x == 0f && z < 0f) continue;
                    using (b.Of(Finish.Stone)) b.RoundBox(V(x, 0.2f, z), V(0.42f, 0.34f, 0.42f), 0.05f, Stone, N(2, 1));
                    b.RoundBox(V(x, 1.45f, z), V(0.2f, 2.3f, 0.2f), 0.035f, Dark, N(2, 1));
                    b.RoundBox(V(x, 0.44f, z), V(0.27f, 0.08f, 0.27f), 0.025f, Wood, 1);
                    using (b.Of(Finish.Metal)) b.RoundBox(V(x, 2f, z), V(0.27f, 0.08f, 0.27f), 0.025f, Gold, 1);
                }
            foreach (float z in new[] { -HD, HD }) b.RoundBox(V(0, Eave, z), V(2 * HW + 0.5f, 0.22f, 0.22f), 0.04f, Wood, 2);
            foreach (float x in new[] { -HW, HW }) b.RoundBox(V(x, Eave + 0.02f, 0), V(0.19f, 0.19f, 2 * HD + 0.5f), 0.04f, Wood, 2);
            foreach (int s in Sides)
            {
                b.Arch(V(s * HW, 1.75f, -HD), -X * s, 0.8f, 0.74f, 0.1f, 0.12f, Wood);
                b.Arch(V(s * HW, 1.75f, -HD), Z, 0.7f, 0.74f, 0.09f, 0.11f, Wood);
            }
            // the back wall, and the one by the hearth: boards over two courses of stones
            Palings(b, V(0, 1.48f, HD), X, -Z, 2 * HW - 0.2f, 1.94f, 0.06f, N(22, 8), Wood.Lerp(Pale, 0.4f), 3);
            Palings(b, V(-HW, 1.35f, 0.6f), Z, X, 2.5f, 1.75f, 0.06f, N(14, 5), Wood.Lerp(Pale, 0.4f), 5);
            using (b.Of(Finish.Stone))
                for (int r = 0; r < 2; r++)
                    for (int k = 0; k < N(11, 0); k++) b.RoundBox(V(-HW + 0.3f + 5.3f * (k + 0.5f * r) / 10.5f, 0.16f + 0.22f * r, HD + 0.02f), V(0.49f, 0.21f, 0.2f + 0.03f * H(k, r)), 0.05f, Tone(Stone, 0.2f * (H(k, r + 20) - 0.5f)), 1);
            if (!Rich) using (b.Of(Finish.Stone)) b.Box(V(0, 0.27f, HD + 0.02f), V(2 * HW - 0.4f, 0.44f, 0.2f), Stone);
        }

        static void Roof(MeshBuilder b)
        {
            BuildingMesher.SweptGable(b, HW + 0.55f, Eave + 0.02f, Rise, -HD - 0.55f, HD + 0.5f, "rooftiles", Palette.Hex("#c9684a"), Cream, 5, 0.32f, 0.06f, false, 0.2f);
            // the gables: painted boards cut to the roof, the great wheel before the front one
            float xw = HW + 0.55f;
            float Under(float x) => Eave + Rise * BuildingMesher.Sweep01(1f - Mathf.Abs(x) / xw, 0.32f);
            int n = N(16, 6);
            foreach (int f in Sides)
                using (b.Of(Finish.Wood))
                    for (int k = 0; k < n; k++)
                    {
                        float x0 = HW * (2f * k / n - 1f) + 0.006f, x1 = HW * (2f * (k + 1) / n - 1f) - 0.006f, z = f * HD + (k & 1) * 0.012f;
                        var c = (k & 1) == 1 ? Paint : Paint.Lightened(0.12f);
                        foreach (int side in Sides) b.Fan(side == f ? c : Pale, Z * side, [V(x0, Eave + 0.1f, z + side * 0.02f), V(x1, Eave + 0.1f, z + side * 0.02f), V(x1, Under(x1), z + side * 0.02f), V(x0, Under(x0), z + side * 0.02f)]);
                    }
            using (b.PushXf(new Transform3D(new Basis(X, -Mathf.Pi / 2f), V(0, Eave + 0.82f, -HD - 0.18f)))) CartWheel(b, 0.74f, 0.13f, 12, Gold);
            Rosette(b, V(0, Eave + 0.82f, -HD - 0.34f), -X, -Z, 0.17f, Cream, RedP, 8);
            if (Rich) foreach (int s in Sides) b.Scroll(V(s * 1.18f, Eave + 0.4f, -HD - 0.055f), X * s, Y, 0.2f, 0.03f, 2.8f, 1.2f, 0.024f, Gold);
            b.Valance(V(-HW + 0.12f, Eave - 0.1f, -HD - 0.12f), V(HW - 0.12f, Eave - 0.1f, -HD - 0.12f), -Z, 0.24f, 0.36f, Paint, Cream);
            b.HangingLantern(V(LanternAt.X, Eave - 0.1f, LanternAt.Z), 0.1f, 1f);
        }

        static void Hearth(MeshBuilder b)
        {
            const float hx = -2.2f, hz = 1.2f;
            var c = V(hx, 0, hz);
            RingStones(b, c, 0.52f, 0.05f, 0.7f, N(12, 7), 0.26f, 7, null, 0.05f);
            using (b.Of(Finish.Stone)) b.Cylinder(c + Y * 0.05f, c + Y * 0.62f, 0.42f, 0.42f, Palette.Hex("#3a3230"), N(14, 8));
            Embers(b, c + Y * 0.66f, 0.34f, 0.34f, N(18, 7), 5, 0.075f);
            using (b.Of(Finish.Metal))
            {
                b.Lathe(V(hx, 0, hz), new Vector2[] { new(0.6f, 1.5f), new(0.62f, 1.49f), new(0.66f, 1.5f), new(0.64f, 1.58f), new(0.34f, 2f), new(0.18f, 2.35f), new(0.17f, 3.4f) }, Copper, N(16, 9));
                b.Lathe(V(hx, 0, hz), new Vector2[] { new(0.58f, 1.5f), new(0.3f, 1.98f), new(0.05f, 2.1f) }, Copper.Darkened(0.5f), N(16, 9));
                Turn(b, V(hx, 0, hz), PropMeshes.Iron, 12, 0.185f, 3.2f, 0.18f, 4.3f, 0.24f, 4.34f, 0.24f, 4.42f, 0.15f, 4.44f, 0, 4.44f);
                Turn(b, V(hx, 4.56f, hz), PropMeshes.Iron, 12, 0.05f, 0, 0.3f, 0, 0.12f, 0.14f, 0, 0.18f);
                foreach (float a in new[] { 0.6f, 2.5f, 4.4f }) b.Cylinder(c + D(a) * 0.61f + Y * 0.55f, c + D(a) * 0.61f + Y * 1.52f, 0.018f, 0.018f, PropMeshes.Iron, N(6, 4));
            }

            // the anvil on its block, a hammer on it
            const float ax = -1.05f, az = 0.35f;
            Turn(b, V(ax, 0.05f, az), Wood, 12, 0.25f, 0, 0.24f, 0.2f, 0.23f, 0.46f, 0, 0.46f);
            using (b.Of(Finish.Metal))
            {
                b.Box(V(ax, 0.56f, az), V(0.3f, 0.1f, 0.2f), PropMeshes.Iron); b.Box(V(ax, 0.66f, az), V(0.18f, 0.12f, 0.12f), PropMeshes.Iron);
                b.RoundBox(V(ax, 0.77f, az), V(0.5f, 0.12f, 0.17f), 0.02f, Anvil, 1);
                b.Sweep(new[] { V(ax - 0.24f, 0.78f, az), V(ax - 0.42f, 0.8f, az), V(ax - 0.55f, 0.82f, az) }, new[] { 0.07f, 0.045f, 0.01f }, new[] { 0.055f, 0.04f, 0.01f }, Anvil, N(8, 5));
                b.RoundBox(V(ax - 0.08f, 0.875f, az - 0.03f), V(0.08f, 0.08f, 0.16f), 0.015f, PropMeshes.Iron, 1);
            }
            b.Beam(V(ax - 0.06f, 0.87f, az - 0.02f), V(ax + 0.26f, 0.85f, az + 0.1f), 0.03f, 0.03f, Pale);
        }

        static void Bench(MeshBuilder b)
        {
            b.RoundBox(V(1.15f, 0.88f, 1.5f), V(2.7f, 0.1f, 0.62f), 0.025f, Pale, 2);
            foreach (float x in new[] { -0.05f, 2.35f }) foreach (float z in new[] { 1.27f, 1.73f }) b.RoundBox(V(x, 0.45f, z), V(0.12f, 0.8f, 0.12f), 0.02f, Wood, 1);
            b.RoundBox(V(1.15f, 0.3f, 1.5f), V(2.4f, 0.05f, 0.5f), 0.015f, Wood, 1);
            // a plane, a vice, shavings
            b.RoundBox(V(0.5f, 0.98f, 1.42f), V(0.3f, 0.1f, 0.09f), 0.02f, Wood, 1); b.Sphere(V(0.6f, 1.05f, 1.42f), 0.03f, Gold, N(6, 4), N(8, 5));
            b.RoundBox(V(2.2f, 0.84f, 1.13f), V(0.26f, 0.24f, 0.1f), 0.02f, Dark, 1); Rod(b, 0.014f, PropMeshes.Iron, V(2.05f, 0.8f, 1.05f), V(2.35f, 0.8f, 1.05f));
            for (int k = 0; k < N(9, 0); k++)
            {
                var c = V(0.3f + 1.7f * H(k, 7), (k & 1) == 0 ? 0.13f : 0.985f, 1.3f + 0.3f * H(k, 8));
                var p = new Vector3[6];
                for (int a = 0; a < 6; a++) p[a] = c + V(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f, 0.01f * a);
                b.Sweep(p, Same(0.004f, 6), Same(0.022f, 6), Palette.Hex("#f0d59c"), 4, up: new[] { Z }, roundCaps: false);
            }
            // the tools over it: mallets, saws, spokeshaves
            b.RoundBox(V(1.2f, 1.72f, HD - 0.07f), V(2.5f, 0.05f, 0.05f), 0.012f, Dark, 1);
            for (int k = 0; k < N(7, 4); k++)
            {
                float x = 0.15f + 2.1f * k / (N(7, 4) - 1f), y = 1.68f, z = HD - 0.1f;
                b.Cylinder(V(x, y, z), V(x, y - 0.2f, z), 0.017f, 0.02f, Pale, N(6, 4));
                if (k % 3 == 0) b.RoundBox(V(x, y - 0.27f, z), V(0.16f, 0.1f, 0.08f), 0.02f, Dark, 1);
                else using (b.Of(Finish.Metal))
                    if (k % 3 == 1) foreach (int s in Sides) b.Fan(Blade, Z * s, [V(x - 0.04f, y - 0.2f, z + 0.004f * s), V(x + 0.04f, y - 0.2f, z + 0.004f * s), V(x + 0.13f, y - 0.52f, z + 0.004f * s), V(x - 0.02f, y - 0.52f, z + 0.004f * s)]);
                    else b.Sweep(new[] { V(x - 0.09f, y - 0.24f, z), V(x, y - 0.2f, z), V(x + 0.09f, y - 0.24f, z) }, new[] { 0.02f, 0.03f, 0.02f }, Same(0.012f, 3), Blade, N(6, 4));
            }
        }

        /// <summary>What is on the trestles: a body half planked, its ribs still showing.</summary>
        static void Body(MeshBuilder b)
        {
            foreach (float z in new[] { -0.55f, 0.45f })
            {
                foreach (int s in Sides) foreach (int q in Sides) b.Beam(V(1.4f + s * 0.5f, 0.06f, z + q * 0.2f), V(1.4f + s * 0.42f, 0.62f, z + q * 0.01f), 0.07f, 0.066f + q * 0.004f, Wood);
                b.RoundBox(V(1.4f, 0.66f, z), V(1.2f, 0.1f, 0.12f), 0.02f, Wood, 1);
            }
            static Vector3 Side(int s, float q, float t) => V(1.4f + s * (0.42f + 0.16f * Mathf.Sin(Mathf.Pi * 0.5f * t)) * (1f - 0.12f * Mathf.Pow(Mathf.Abs(q), 3f)), 0.74f + 0.62f * t + 0.2f * Mathf.Pow(Mathf.Abs(q), 2.2f) * t, -0.05f + q * (0.78f + 0.14f * t));
            int m = N(10, 4);
            foreach (int s in Sides)
            {
                for (int i = -2; i <= 2; i++) { var p = new Vector3[6]; for (int t = 0; t < 6; t++) p[t] = Side(s, i * 0.5f, t / 5f); b.Sweep(p, Same(0.03f, 6), Same(0.03f, 6), Pale, N(6, 4)); }
                for (int r = 0; r < 3; r++)
                {
                    int along = r < 2 ? m : m * 6 / 10;
                    var g = new Vector3[along + 1, 3];
                    for (int i = 0; i <= along; i++) for (int j = 0; j < 3; j++) g[i, j] = Side(s, -1f + 2f * i / m, 0.24f * r + 0.21f * j / 2f) + X * (s * 0.035f);
                    using (b.Of(Finish.Wood)) { b.Grid(g, Tone(Pale, r > 0 ? 0.05f : -0.05f), inside: (i, j) => V(1.4f, g[i, j].Y, g[i, j].Z)); b.Grid(g, Tone(Pale, -0.12f), inside: (i, j) => g[i, j] + X * s); }
                }
                var top = new Vector3[m + 1];
                for (int i = 0; i <= m; i++) top[i] = Side(s, -1f + 2f * i / m, 1f);
                b.Sweep(top, Same(0.035f, m + 1), Same(0.025f, m + 1), Wood, N(8, 5));
            }
            foreach (int q in Sides) b.Sweep(new[] { Side(-1, q, 1f), Side(1, q, 1f) }, Same(0.03f, 2), Same(0.03f, 2), Wood, N(6, 4));
            b.RoundBox(V(1.4f, 0.76f, -0.05f), V(0.84f, 0.05f, 1.5f), 0.015f, Pale, 1);
        }

        static void Leaning(MeshBuilder b, float x, float y, float z, float r, float yaw, float tilt, Color c, int spokes)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Y, yaw) * new Basis(X, tilt), V(x, y, z)) * new Transform3D(new Basis(X, -Mathf.Pi / 2f), V(0, r, 0)));
            CartWheel(b, r, 0.1f, spokes, c);
        }

        static void Stock(MeshBuilder b)
        {
            // wheels: against the front posts and along the wall, one in the making on its block; spokes in a barrel, planks
            Leaning(b, 2.62f, 0, -2.2f, 0.62f, 0.35f, 0.22f, RedP, 12); Leaning(b, 3.25f, 0, -1.75f, 0.46f, 0.75f, 0.25f, Cream, 10); Leaning(b, -3.2f, 0, -2.15f, 0.56f, -0.25f, 0.2f, Gold, 12);
            Leaning(b, -3.2f, 0, 0.1f, 0.6f, Mathf.Pi / 2f, 0.16f, Paint, 12); Leaning(b, -3.35f, 0, 1.05f, 0.5f, Mathf.Pi / 2f, 0.2f, RedP, 10);
            Turn(b, V(-1.9f, 0.05f, -0.95f), Wood, 12, 0.22f, 0, 0.2f, 0.3f, 0.24f, 0.5f, 0, 0.5f);
            using (b.PushXf(V(-1.9f, 0.665f, -0.95f))) CartWheel(b, 0.5f, 0.1f, 12, Pale, false);
            Tub(b, V(2.55f, 0.05f, 0.75f), 0.23f, 0.27f, 0.62f, Wood, Palette.Hex("#4a3426"), 0.8f, 11);
            for (int k = 0; k < N(9, 4); k++)
            {
                float a = k * 2.4f, q = 0.13f * Mathf.Sqrt(H(k, 40)) + 0.03f;
                b.Beam(V(2.55f + q * Mathf.Cos(a), 0.5f, 0.75f + q * Mathf.Sin(a)), V(2.55f + 1.7f * q * Mathf.Cos(a), 1.1f + 0.2f * H(k, 41), 0.75f + 1.7f * q * Mathf.Sin(a)), 0.04f, 0.03f, Tone(Pale, 0.1f * (k & 1)));
            }
            for (int k = 0; k < 5; k++) b.RoundBox(V(3.35f, 0.02f + 0.075f * k, 0.75f + 0.05f * H(k, 50)), V(0.34f + 0.01f * (k & 1), 0.065f, 2.3f), 0.012f, Tone(Pale, 0.2f * (H(k, 51) - 0.5f)), 1);
        }

        /// <summary>The rail behind the places where carriages stand, from x0 to x1 (the yard's frame), on the ground there: posts with a
        /// gilt horseshoe on each, two rails, flowers at their feet.</summary>
        public static MeshBuilder Rail(float x0, float x1, float z, Func<float, float, float> ground)
        {
            var b = new MeshBuilder();
            int n = 5;
            Vector3 At(int i) { float x = Mathf.Lerp(x0, x1, i / (n - 1f)); return V(x, ground(x, z), z); }
            for (int i = 0; i < n; i++)
            {
                var p = At(i);
                b.RoundBox(p + Y * 0.4f, V(0.15f, 1.3f, 0.15f), 0.03f, Dark, N(2, 1));
                b.PointedTop(p + Y * 1.05f, 0.11f, 0.13f, Paint);
                using (b.Of(Finish.Metal))
                {
                    var u = new Vector3[9];
                    for (int k = 0; k < 9; k++) { float a = Mathf.Lerp(-0.75f, Mathf.Pi + 0.75f, k / 8f); u[k] = p + V(Mathf.Cos(a) * 0.07f, 0.78f - Mathf.Sin(a) * 0.085f, -0.085f); }
                    b.Sweep(u, Same(0.017f, 9), Same(0.01f, 9), Gold, N(6, 4), up: new[] { -Z }, roundCaps: false);
                }
                if (i + 1 < n) foreach (float y in new[] { 0.45f, 0.84f }) { var q = At(i + 1); b.Beam(p + V(0.06f, y, 0.01f), q + V(-0.06f, y, 0.01f), 0.05f, 0.1f, y > 0.6f ? Pale : Wood); }
                for (int k = 0; k < N(3, 1); k++)
                {
                    float x = p.X + 0.24f - 0.24f * k, zz = z + 0.16f + 0.1f * H(i, k);
                    Bloom(b, V(x, ground(x, zz), zz), 0.24f + 0.1f * H(i, k + 5), (i + k) % 3 == 0 ? Palette.Hex("#f2c14e") : (i + k) % 3 == 1 ? White : Palette.Hex("#e46f8a"), k, i * 7 + k);
                }
            }
            return b;
        }

        /// <summary>A four-sided point on a post.</summary>
        static void PointedTop(this MeshBuilder b, Vector3 p, float r, float h, Color c)
        {
            using var _ = b.Of(Finish.Wood);
            b.RoundBox(p + Y * 0.02f, V(2 * r, 0.05f, 2 * r), 0.015f, c, 1);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Pi * 0.5f * i; var n = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = V(-n.Z, 0, n.X);
                b.Fan(c.Lightened(0.05f * (i & 1)), n + Y * 0.6f, [p + Y * 0.04f + (n + t) * r * 0.85f, p + Y * 0.04f + (n - t) * r * 0.85f, p + Y * (0.04f + h)]);
            }
        }
    }
}
