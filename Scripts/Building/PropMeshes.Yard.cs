// What stands in a yard, on a farm and by the water (sketched in tools/blender_sketch/yardlook.py, views "yard" and "farm"): cut
// wood and the block it was split on, a stack held down with stones, stooks with nodding ears, a painted hen house, a sty under
// a combed thatch, a wash hung out in the wind, a clinker-built boat drawn up on the bank.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        internal static readonly Color Mud = Palette.Hex("#7d5a3c");

        /// <summary>A split log lying along the local x axis on p, half r high and ln long, its bark below.</summary>
        internal static void Split(MeshBuilder b, Vector3 p, float yaw, float roll, float r, float ln, int seed)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Y, yaw) * new Basis(X, roll), p));
            var wood = Vary(Palette.WoodLight.Lightened(0.06f), seed, 1, 0.16f); var bark = Vary(Bark, seed, 2, 0.2f); int m = N(6, 3);
            Vector3 P(int i, float x) { float a = Mathf.Lerp(-Mathf.Pi, 0f, i / (float)m); return V(x, Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
            Span<Vector3> e = stackalloc Vector3[m + 1];
            using (b.Of(Finish.Wood))
            {
                for (int i = 0; i < m; i++) { var q = P(i, 0) + P(i + 1, 0); b.Fan((i & 1) == 0 ? bark : bark.Darkened(0.14f), q, [P(i, -ln * 0.5f), P(i + 1, -ln * 0.5f), P(i + 1, ln * 0.5f), P(i, ln * 0.5f)]); }
                b.Fan(wood, Y, [P(0, -ln * 0.5f), P(m, -ln * 0.5f), P(m, ln * 0.5f), P(0, ln * 0.5f)]);
                foreach (int s in Sides) { for (int i = 0; i <= m; i++) e[i] = P(i, s * ln * 0.5f); b.Fan(wood.Darkened(0.06f), X * s, e); }
            }
        }

        /// <summary>An axe with its edge in p, its shaft leaning back along dir (ln long).</summary>
        internal static void AxeIn(MeshBuilder b, Vector3 p, float yaw, float lean, float ln)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Y, Mathf.DegToRad(yaw)) * new Basis(X, Mathf.DegToRad(-lean)), p));
            // (the head: a wedge that flares to its edge; the shaft bends back to a swelling grip)
            using (b.Of(Finish.Metal))
            {
                Vector3[] f = { V(0, 0, -0.085f), V(0, 0, 0.085f), V(0, 0.09f, 0.045f), V(0, 0.15f, 0.045f), V(0, 0.15f, -0.035f), V(0, 0.09f, -0.04f) }; float[] w = { 0.003f, 0.003f, 0.018f, 0.024f, 0.024f, 0.018f };
                foreach (int s in Sides) { var g = new Vector3[6]; for (int i = 0; i < 6; i++) g[i] = f[i] + X * (s * w[i]); b.Fan(Steel, X * s, [g[0], g[1], g[2], g[5]]); b.Fan(Iron, X * s, [g[5], g[2], g[3], g[4]]); }
                for (int i = 0; i < 6; i++) { int n = (i + 1) % 6; var mid = (f[i] + f[n]) * 0.5f - V(0, 0.08f, 0); b.Fan(i == 0 ? Steel.Lightened(0.2f) : Iron, mid, [f[i] - X * w[i], f[n] - X * w[n], f[n] + X * w[n], f[i] + X * w[i]]); }
            }
            Loft(b, Palette.WoodLight, 7, new[] { V(0, 0.12f, -0.06f), V(0, 0.12f, 0.1f), V(0, 0.135f, ln * 0.5f), V(0, 0.11f, ln * 0.85f), V(0, 0.085f, ln) }, new[] { 0.02f, 0.019f, 0.017f, 0.02f, 0.024f });
        }

        internal static void Woodpile(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            // two bearers with a stake at each end, logs of all sizes laid between them, some split
            foreach (float x in new[] { -0.33f, 0.33f }) { Log(b, V(x, 0.045f, -0.56f), V(x, 0.045f, 0.56f), 0.05f, BarkDk, seed + 9); foreach (int s in Sides) Stake(b, V(x, 0, s * 0.56f), V(x, 0.62f + 0.1f * H(seed, s + 5), s * 0.6f), 0.036f, 0.03f, Bark, N(6, 4), Palette.WoodLight); }
            const float r = 0.118f;
            for (int row = 0; row < 4; row++)
            {
                int cnt = 4 - row;
                for (int k = 0; k < cnt; k++)
                {
                    int q = row * 7 + k; float z = (k - (cnt - 1) * 0.5f) * (r * 2.06f), y = 0.09f + r + row * r * 1.78f, dx = 0.1f * (H(seed, q) - 0.5f), ln = 0.46f + 0.06f * H(seed + 1, q), rr = r * (0.9f + 0.14f * H(seed + 2, q));
                    if (H(seed + 3, q) < 0.28f) { Split(b, V(dx, y + 0.01f, z), 0, 0.1f, rr, ln * 2f, seed + q); Split(b, V(-dx, y + 0.02f, z), 0, Mathf.Pi + 0.1f, rr * 0.92f, ln * 2f, seed + q + 50); }
                    else Log(b, V(dx - ln, y, z), V(dx + ln, y, z), rr, Vary(Bark.Lightened(0.1f), seed, q, 0.24f), seed + q);
                }
            }
            for (int k = 0; k < N(7, 0); k++) Split(b, V(0.62f + 0.12f * H(seed, 30 + k), 0.02f, -0.45f + 0.15f * k), H(seed, 40 + k) * 3f, H(seed, 60 + k) * 2f, 0.03f, 0.12f, seed + k);
            float ty = 0.09f + r + 3f * r * 1.78f + r * 0.9f;
            if (InSnow) { SnowOn(b, V(0, ty, 0), 0.5f, 0.16f, 0.08f, seed); foreach (int s in Sides) SnowOn(b, V(0.05f * s, ty - 0.25f, s * 0.28f), 0.48f, 0.12f, 0.07f, seed + 2 + s); }
            else AxeIn(b, V(0.14f, ty - 0.02f, -0.02f), 12f, 24f, 0.46f);
            if (Rich) { Bracket2(b, V(-0.42f, 0.36f, -0.42f), seed); for (int k = 0; k < 4; k++) Tuft(b, V(-0.5f + 0.33f * k, 0, -0.66f), 0.16f, seed + k); }

            // (a few shelves of fungus on the oldest log)
            static void Bracket2(MeshBuilder b, Vector3 p, int seed) { for (int k = 0; k < 3; k++) b.Lump(p + V(0.11f * k, 0.025f * (k & 1), -0.03f), V(0.055f, 0.016f, 0.05f), Palette.Hex("#e8c48a"), seed + k, 1, 0.12f); }
        }

        internal static void Campfire(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            Pad(b, V(0, 0.012f, 0), 0.42f, Ash, seed, 0.012f);
            for (int i = 0; i < 9; i++) { float a = Mathf.Tau * (i + 0.3f * H(seed, i)) / 9f; b.Lump(D(a) * 0.45f + Y * 0.05f, V(0.115f + 0.03f * H(seed, 20 + i), 0.1f, 0.12f), StoneOf(seed, i, null, 0.2f), seed + i, N(1, 0), 0.2f); }
            for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6f + 0.3f; Log(b, D(a) * 0.34f + Y * 0.04f, D(a + 0.25f) * 0.05f + Y * (0.4f + 0.05f * H(seed, 40 + i)), 0.045f + 0.012f * H(seed, 50 + i), i % 2 == 0 ? BarkDk : BarkDk.Darkened(0.35f), seed + i); }
            Flame(b, V(0, 0.05f, 0), 1.6f); Flame(b, V(0.12f, 0.04f, -0.08f), 0.9f); Flame(b, V(-0.12f, 0.04f, 0.05f), 1.0f);
            Embers(b, V(0, 0.03f, 0), 0.26f, 0.26f, N(16, 6), seed, 0.04f); Plain(b);
        }

        /// <summary>Straw sticking out round a stack at y.</summary>
        internal static void Thatching(MeshBuilder b, float y, float r, int n, float ln, int seed, Color c)
        {
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Tau * (k + 0.6f * H(seed, k)) / n;
                b.Blade(D(a) * r + Y * y, D(a + 0.2f * (H(seed + 1, k) - 0.5f)) * (r + 0.06f + 0.05f * H(seed + 2, k)) + Y * (y - ln * (0.65f + 0.6f * H(seed + 3, k))), 0.026f, Vary(c, seed + 4, k, 0.26f), 0f, 1);
            }
        }

        internal static void Haystack(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var straw = Pick(color, Palette.Straw);
            Span<Vector2> prof = [new(0.5f, 0), new(0.62f, 0.1f), new(0.69f, 0.4f), new(0.66f, 0.64f), new(0.59f, 0.8f), new(0.43f, 1.08f), new(0.24f, 1.34f), new(0.09f, 1.52f), new(0, 1.56f)];
            int m = N(20, 9); var g = new Vector3[9, m];
            for (int i = 0; i < 9; i++) for (int j = 0; j < m; j++) g[i, j] = D(Mathf.Tau * j / m) * (prof[i].X * (1f + (Rich ? 0.035f * Mathf.Sin(j * 2.3f + i) + ((j & 1) == 0 ? 0.03f : -0.02f) : 0f))) + Y * prof[i].Y;
            using (b.Of(Finish.Straw))
            {
                b.Grid(g, straw, wrapU: true, inside: (i, _) => Y * Mathf.Min(g[i, 0].Y, 1f), colorAt: (i, j) => Vary(straw, seed + i, j, 0.16f));
                if (Rich)
                {
                    var c = straw.Lightened(0.05f);
                    foreach (var (y, r, n, ln, sd) in new[] { (0.24f, 0.64f, 30, 0.24f, 1), (0.48f, 0.68f, 34, 0.25f, 5), (0.74f, 0.63f, 32, 0.25f, 9), (1.02f, 0.47f, 26, 0.26f, 13), (1.28f, 0.29f, 18, 0.24f, 17), (1.48f, 0.13f, 11, 0.2f, 21) }) Thatching(b, y, r, n, ln, seed + sd, c);
                }
            }
            // the pole it is built round, a rope cap weighted with stones, a fork
            b.Limb(V(0, 1.4f, 0), V(0.01f, 1.8f, 0), 0.03f, 0.022f, Palette.WoodDark, N(6, 4)); Turn(b, Vector3.Zero, Rope, 9, 0.11f, 1.5f, 0.075f, 1.57f, 0.095f, 1.6f, 0.03f, 1.62f);
            if (Rich) for (int k = 0; k < 4; k++) { float a = Mathf.Tau * k / 4f + 0.4f; Rod(b, 0.011f, Rope, Y * 1.57f + D(a) * 0.07f, D(a) * 0.5f + Y * 1.03f, D(a) * 0.71f + Y * 0.56f, D(a) * 0.72f + Y * 0.36f); b.Lump(D(a) * 0.74f + Y * 0.31f, V(0.06f, 0.065f, 0.05f), StoneOf(seed, k, null, 0.2f), k, 1, 0.15f); }
            Pitchfork(b, V(0.8f, 0, -0.58f), V(0.42f, 1.32f, -0.32f));
            SnowOn(b, V(0, 1.42f, 0), 0.3f, 0.3f, 0.16f, seed);
            for (int k = 0; k < N(12, 0); k++) { var p = D(k * 0.53f + H(seed, 80 + k)) * (0.74f + 0.14f * H(seed, 90 + k)); b.Blade(p + Y * 0.015f, p + D(k * 2.1f) * 0.16f + Y * 0.02f, 0.012f, Vary(straw, seed, 70 + k, 0.2f), 1f, 1); }
        }

        /// <summary>Loose hay heaped about c: a soft dark core under blades that lie every way.</summary>
        internal static void HayHeap(MeshBuilder b, Vector3 c, Vector3 r, int n, int seed)
        {
            b.Lump(c, r * 0.9f, Palette.Straw.Darkened(0.12f), seed, N(2, 1), 0.1f, box: 0.25f);
            if (Rich) using (b.Of(Finish.Straw)) for (int k = 0; k < n; k++)
            {
                float a = k * 2.4f, q = Mathf.Sqrt((k + 0.5f) / n), up = Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)); var d = V(Mathf.Cos(a) * q, up, Mathf.Sin(a) * q); var p = c + d * r * 0.93f;
                var way = (D(a + (H(seed, k) - 0.5f) * 3.2f) + Y * (0.25f - 0.75f * q) + d * 0.3f).Normalized() * (0.17f + 0.1f * H(seed + 1, k));
                b.Blade(p - way * 0.35f + d * 0.012f, p + way * 0.65f + d * 0.02f, 0.02f, Vary(Palette.Straw.Lightened(0.04f), seed + 2, k, 0.34f), 0.6f, 1);
            }
        }

        internal static void Pitchfork(MeshBuilder b, Vector3 foot, Vector3 top)
        {
            Rod(b, 0.02f, Palette.WoodLight, foot, foot.Lerp(top, 0.5f) + Y * 0.01f, top);
            var d = (top - foot).Normalized(); var s = d.Cross(Y).Normalized(); var o = s.Cross(d);
            if (o.Dot(foot - V(0, foot.Y, 0)) < 0f) o = -o;
            for (int q = -1; q <= 1; q++) b.Sweep(new[] { top - d * 0.03f, top + s * (0.07f * q) + d * 0.05f + o * 0.02f, top + s * (0.085f * q) + d * 0.16f + o * 0.015f, top + s * (0.08f * q) + d * 0.3f }, new[] { 0.013f, 0.012f, 0.009f, 0.002f }, new[] { 0.013f, 0.012f, 0.009f, 0.002f }, Iron, N(5, 3));
        }

        internal static void FlowerPot(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 40); seed &= 0xffff;
            Pot(b, Vector3.Zero, 0.21f, 0.4f, rnd.Next(3) == 0 ? Palette.Hex("#8fb0c4") : Terracotta);
            int kind = rnd.Next(3);
            if (kind == 2)
            {
                // a little clipped box tree: a ball over a ball, roses round its foot
                b.Limb(V(0, 0.36f, 0), V(0.01f, 0.7f, 0), 0.034f, 0.028f, BarkDk, N(6, 4));
                Leafage(b, new[] { (V(0, 0.77f, 0), V(0.23f, 0.22f, 0.23f), 0.95f), (V(0, 1.06f, 0), V(0.14f, 0.13f, 0.14f), 1.05f) }, Palette.LeafDark.Lightened(0.06f), seed, 0.1f, 0.5f);
                for (int i = 0; i < N(7, 3); i++) Bloom(b, D(i * 0.9f) * 0.13f + Y * 0.36f, 0.12f + 0.05f * H(seed, i), FieldFlowers[(seed + i) % 6], 0, i, 1.1f);
                SnowOn(b, V(0, 1.16f, 0), 0.12f, 0.12f, 0.05f, seed); SnowOn(b, V(0, 0.92f, 0), 0.19f, 0.19f, 0.05f, seed + 1);
                return;
            }
            var fc = color >= 0 ? Pick(color, Palette.Fabric[0]) : FlowerCols[rnd.Next(FlowerCols.Length)];
            Leaves(b, V(0, 0.4f, 0), 0.24f, 0.18f, seed, N(20, 6), 0.13f);
            // geraniums: heads of blossom held over the leaves; a few hang over the rim
            for (int i = 0; i < N(8, 4); i++)
            {
                float a = i * 2.4f, q = i == 0 ? 0f : 0.17f; var p = D(a) * q + Y * (0.62f + 0.09f * H(seed, i) - (i > 4 ? 0.1f : 0f)); var way = (D(a) * 0.8f + Y).Normalized(); var c = kind == 1 && i % 2 == 0 ? Palette.White : Vary(fc, seed, i, 0.14f);
                if (InSnow) break;
                if (Rich) { b.Limb(D(a) * 0.06f + Y * 0.42f, p, 0.007f, 0.006f, LeafDk, 3); for (int k = 0; k < 6; k++) { var d = (way + D(k * 1.05f + a) * (k == 0 ? 0f : 0.75f)).Normalized(); BuildingMesher.Blossom(b, p + d * 0.036f, d, 0.042f, c, seed + k + i * 7); } } else b.Sphere(p, 0.07f, c, 3, 5);
            }
            SnowOn(b, V(0, 0.55f, 0), 0.2f, 0.2f, 0.08f, seed);
        }

        internal static void PlanterBox(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 41); seed &= 0xffff;
            var wood = Teal.Darkened(0.05f); var trim = Cream;
            // a painted trough on little feet: three boards a side, turned corners, a carved garland
            for (int k = 0; k < N(3, 1); k++) { float h = Rich ? 0.118f : 0.36f, y = 0.07f + h * (k + 0.5f); foreach (int s in Sides) { b.RoundBox(V(0, y, s * 0.2f), V(1.24f, h - 0.006f, 0.04f), 0.012f, Vary(wood, seed, k + s, 0.1f), 1); b.RoundBox(V(s * 0.6f, y, 0), V(0.04f, h - 0.006f, 0.4f), 0.012f, Vary(wood, seed, k + s + 9, 0.1f), 1); } }
            foreach (int sx in Sides) foreach (int sz in Sides) Turn(b, V(sx * 0.61f, 0, sz * 0.2f), trim, 8, 0.035f, 0, 0.045f, 0.03f, 0.03f, 0.06f, 0.036f, 0.1f, 0.036f, 0.38f, 0.026f, 0.42f, 0.044f, 0.46f, 0.03f, 0.5f, 0, 0.51f);
            foreach (int s in Sides) { b.RoundBox(V(0, 0.44f, s * 0.205f), V(1.2f, 0.035f, 0.075f), 0.014f, trim, 1); b.RoundBox(V(s * 0.605f, 0.44f, 0), V(0.075f, 0.035f, 0.38f), 0.014f, trim, 1); }
            b.Box(V(0, 0.4f, 0), V(1.18f, 0.03f, 0.38f), Soil);
            if (Rich) foreach (int s in Sides)
            {
                for (int i = 0; i < 2; i++) { var p = new Vector3[7]; for (int k = 0; k < 7; k++) { float t = k / 6f; p[k] = V(-0.5f + 0.5f * (i + t), 0.33f - 0.1f * 4f * t * (1f - t), s * 0.227f); } b.Sweep(p, Same(0.014f, 7), Same(0.018f, 7), LeafDk.Lightened(0.1f), 5); }
                for (int k = -1; k <= 1; k++) Rosette(b, V(k * 0.5f, 0.33f, s * 0.225f), X, V(0, 0, s), 0.05f, k == 0 ? Barn : Gilt);
            }
            var fc = color >= 0 ? Pick(color, Palette.Fabric[0]) : FlowerCols[rnd.Next(FlowerCols.Length)]; var fc2 = FlowerCols[rnd.Next(FlowerCols.Length)];
            for (int i = 0; i < N(6, 3); i++) Leaves(b, V(-0.5f + i * (Rich ? 0.2f : 0.5f), 0.4f, 0.03f * ((i & 1) * 2 - 1)), 0.16f, 0.14f, seed + i, N(10, 4), 0.12f);
            for (int i = 0; i < N(12, 6); i++) { var p = V(-0.54f + i * (1.08f / (N(12, 6) - 1)), 0.41f, (H(seed, i) - 0.5f) * 0.24f); Bloom(b, p, 0.17f + 0.17f * H(seed + 1, i), i % 3 == 0 ? fc2 : i % 3 == 1 ? fc : Palette.White, i % 3, seed + i, 1.35f); }
            SnowOn(b, V(0, 0.45f, 0), 0.52f, 0.15f, 0.08f, seed);
        }

        internal static void CrateStack(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 42);
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.DegToRad(Rf(rnd, -6, 6))).Scaled(Vector3.One * 0.86f), V(-0.35f, 0, 0.05f)))) Crate(b, color, seed);
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.DegToRad(Rf(rnd, -12, 12))).Scaled(Vector3.One * 0.82f), V(0.37f, 0, -0.06f)))) Crate(b, color, seed + 1);
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.DegToRad(Rf(rnd, 10, 30))).Scaled(Vector3.One * 0.8f), V(0.02f, 0.672f, 0.02f)))) Crate(b, color, seed + 2);
            SnowOn(b, V(0.02f, 1.32f, 0.02f), 0.28f, 0.28f, 0.08f, seed); SnowOn(b, V(0.6f, 0.66f, -0.1f), 0.12f, 0.26f, 0.06f, seed + 1);
            if (InSnow) return;
            switch (rnd.Next(4))
            {
                case 0: ProduceCrate(b, V(0.05f, 1.31f, 0), 0.46f, 0.34f, Apple, 0.05f, rnd); break;
                case 1: ProduceCrate(b, V(0.05f, 1.31f, 0), 0.46f, 0.34f, Cabbage, 0.08f, rnd); break;
                case 2: Woven(b, V(0.03f, 1.31f, 0), 0.13f, 0.18f, 0.15f, Wicker); FruitPile(b, V(0.03f, 1.42f, 0), 0.14f, 0.045f, Apple, rnd, 9); break;
                default: b.HangingLantern(V(0.05f, 1.7f, 0), 0f, 1.1f); Plain(b); break;
            }
        }

        internal static void BarrelGroup(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 43);
            using (b.PushXf(V(-0.46f, 0, 0.05f), Rf(rnd, 0, 90f))) Barrel(b, color, seed);
            using (b.PushXf(V(0.46f, 0, -0.02f), Rf(rnd, 0, 90f))) Barrel(b, color, seed + 1);
            // one lying across the two, wedged, and a little keg in front with its tap
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.DegToRad(Rf(rnd, -8, 8))) * new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(0.49f, 1.4f, 0.02f)))) Barrel(b, color, seed + 2);
            foreach (int s in Sides) b.RoundBox(V(s * 0.3f, 1.03f, -0.26f), V(0.14f, 0.09f, 0.1f), 0.015f, Palette.WoodLight, 1);
            using (b.PushXf(new Transform3D(new Basis(Y, Rf(rnd, 0, 3f)).Scaled(Vector3.One * 0.55f), V(1.05f, 0, -0.35f)))) Barrel(b, color, seed + 3);
            SnowOn(b, V(0, 1.81f, 0.02f), 0.4f, 0.17f, 0.07f, seed);
        }

        internal static void Basket(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 44); seed &= 0xffff;
            Woven(b, Vector3.Zero, 0.2f, 0.265f, 0.26f, Wicker);
            // a bowed handle of two withies wound round each other, a ribbon
            int m = N(13, 6);
            foreach (int s in Sides) { var p = new Vector3[m]; for (int k = 0; k < m; k++) { float t = k / (m - 1f), a = Mathf.Pi * t; p[k] = V(-Mathf.Cos(a) * 0.265f, 0.22f + Mathf.Sin(a) * 0.33f, 0) + (V(0, 0, 1) * Mathf.Cos(t * 16f) + Y * Mathf.Sin(t * 16f)) * (0.013f * s); } Rod(b, 0.013f, s < 0 ? Wicker.Darkened(0.12f) : Wicker.Darkened(0.3f), p); }
            if (Rich) { Rosette(b, V(0.2f, 0.42f, -0.02f), X, Fwd, 0.05f, Barn, Barn.Lightened(0.2f), 5); foreach (int s in Sides) b.Blade(V(0.2f, 0.41f, -0.025f), V(0.2f + 0.05f * s, 0.27f, -0.05f), 0.018f, Barn, 0.3f, 2); }
            int kind = color >= 0 ? color % 3 : rnd.Next(3);
            if (kind == 0) { FruitPile(b, V(0, 0.18f, 0), 0.2f, 0.072f, Apple, rnd, N(12, 6)); if (Rich) foreach (int s in Sides) b.Blade(V(0.05f * s, 0.32f, -0.05f), V(0.13f * s, 0.36f, -0.1f), 0.028f, LeafDk, 0.3f, 2); }
            else if (kind == 1) { if (Rich) { using (b.Of(Finish.Cloth)) for (int k = 0; k < 8; k++) { float a = Mathf.Tau * k / 8f; b.Fan((k & 1) == 0 ? Linen : Linen.Darkened(0.06f), D(a) + Y, [D(a - 0.39f) * 0.2f + Y * 0.27f, D(a + 0.39f) * 0.2f + Y * 0.27f, D(a + 0.3f) * 0.3f + Y * 0.25f, D(a) * 0.32f + Y * 0.15f, D(a - 0.3f) * 0.3f + Y * 0.25f]); } } Loaf(b, V(-0.07f, 0.23f, 0.02f), 20f, 0.95f); Loaf(b, V(0.08f, 0.24f, 0.05f), -30f, 0.9f); Loaf(b, V(0.01f, 0.31f, -0.03f), 80f, 0.85f); }
            else FruitPile(b, V(0, 0.18f, 0), 0.2f, 0.075f, Palette.Hex("#7d5bc9"), rnd, N(12, 6));
        }

        internal static void PumpkinPile(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 45); seed &= 0xffff;
            var c = Pick(color, Pumpkin);
            Pumpkin1(b, V(-0.22f, 0, 0.1f), 1.3f, c); Pumpkin1(b, V(0.27f, 0, -0.05f), 1.05f, c.Lightened(0.06f)); Pumpkin1(b, V(0.04f, 0, -0.4f), 0.85f, rnd.Next(3) == 0 ? Palette.Hex("#f4e3b0") : c.Darkened(0.05f));
            using (b.PushXf(new Transform3D(new Basis(X, 0.25f) * new Basis(Y, 1f), V(0.02f, 0.34f, 0.03f)))) Pumpkin1(b, Vector3.Zero, 0.8f, c.Lightened(0.1f));
            if (Rich)
            {
                // the vine they grew on, its broad leaves and a curling tendril, two gourds
                var v = new Vector3[10]; for (int k = 0; k < 10; k++) { float a = 0.4f + k * 0.42f; v[k] = D(a) * (0.5f + 0.05f * Mathf.Sin(k * 1.7f)) + Y * (0.025f + 0.02f * (k & 1)); }
                Rod(b, 0.012f, LeafDk, v);
                for (int k = 1; k < 10; k += 1) if (!InSnow) Pad(b, v[k] + D(0.4f + k * 0.42f) * 0.08f + Y * (0.05f + 0.03f * (k & 1)), 0.095f + 0.03f * H(seed, k), Vary(LeafDk.Lightened(0.08f), seed, k, 0.2f), seed + k, 0.016f);
                Turn(b, V(-0.3f, 0, -0.33f), Palette.Hex("#d8c04a"), 9, 0, 0, 0.07f, 0.01f, 0.095f, 0.06f, 0.07f, 0.12f, 0.035f, 0.17f, 0.03f, 0.22f, 0.012f, 0.27f, 0, 0.28f);
            }
            SnowOn(b, V(0.02f, 0.57f, 0.02f), 0.13f, 0.13f, 0.05f, seed); SnowOn(b, V(-0.3f, 0.38f, 0.14f), 0.16f, 0.16f, 0.05f, seed + 1);
        }

        internal static void LaundryLine(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 46); seed &= 0xffff;
            const float half = 2.05f, top = 1.78f;
            foreach (int s in Sides)
            {
                Turn(b, V(s * half, 0, 0), Palette.Wood, 9, 0.1f, 0, 0.1f, 0.06f, 0.065f, 0.1f, 0.058f, top - 0.2f, 0.075f, top - 0.16f, 0.056f, top - 0.1f, 0.052f, top + 0.06f, 0.08f, top + 0.09f, 0.08f, top + 0.13f, 0.04f, top + 0.16f, 0.055f, top + 0.21f, 0, top + 0.26f);
                b.RoundBox(V(s * half, top - 0.03f, 0), V(0.07f, 0.07f, 0.52f), 0.02f, Palette.WoodDark, 1); if (Rich) foreach (int z in Sides) b.Arch(V(s * half, top - 0.33f, z * 0.05f), V(0, 0, z), 0.16f, 0.26f, 0.035f, 0.04f, Palette.Wood);
                for (int k = 0; k < N(3, 0); k++) Tuft(b, V(s * half, 0, 0) + D(k * 2.1f + seed) * 0.14f, 0.18f, seed + k);
            }
            float Sag(float x) => top - 0.22f * (1f - x / half * (x / half));
            int m = N(13, 7); var line = new Vector3[m]; for (int i = 0; i < m; i++) { float x = -half + i * (2f * half / (m - 1)); line[i] = V(x, Sag(x), 0); }
            Rod(b, 0.011f, Linen, line);
            // the wash: cloth bellying in the breeze, every piece of its own
            void Sheet(float w, float h, Func<float, float, float> widthAt, Color c, Color? edge, int stripes = 0)
            {
                int nu = N(8, 2), nv = N(7, 2); var g = new Vector3[nv + 1, nu + 1]; float ph = H(seed, (int)(w * 99f) + (int)(c.R * 50f)) * 6f;
                for (int i = 0; i <= nv; i++) for (int j = 0; j <= nu; j++)
                {
                    float u = j / (float)nu - 0.5f, v = i / (float)nv, x = u * w * widthAt(u, v);
                    g[i, j] = V(x, -h * v - (Rich ? 0.03f * (1f - 4f * u * u) * (1f - v) : 0f), Rich ? -0.09f * v * v - 0.03f * v * Mathf.Sin(u * 11f + ph) : 0f);
                }
                using (b.Of(Finish.Cloth)) b.Grid(g, c, doubleSided: true, inside: (i, j) => g[i, j] - Fwd, colorAt: (i, j) => !Rich ? c : edge is Color e && i == nv ? e : stripes > 0 && i % 3 == 1 ? c.Lerp(Barn, 0.55f) : c, backColorAt: (_, _) => c.Darkened(0.1f));
            }
            float cx = -half + 0.32f;
            while (cx < half - 0.4f)
            {
                int kind = rnd.Next(5); var c = Palette.Fabric[rnd.Next(Palette.Fabric.Length)];
                float w = kind switch { 0 => 0.82f, 1 => 0.56f, 2 => 0.26f, 3 => 0.5f, _ => 0.42f }, x = cx + w * 0.5f;
                if (x + w * 0.5f > half - 0.12f) break;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Atan(0.44f * x / (half * half))), V(x, Sag(x), 0))))
                {
                    switch (kind)
                    {
                        case 0: Sheet(w, 0.82f, (_, _) => 1f, rnd.Next(2) == 0 ? Linen : c.Lerp(Linen, 0.6f), rnd.Next(2) == 0 ? c : Linen); break;
                        case 1:
                            // a shirt, hung by its hem: the sleeves trail down
                            Sheet(0.36f, 0.5f, (_, v) => 1f - 0.12f * Mathf.Sin(Mathf.Pi * v), c, null);
                            foreach (int s in Sides) b.Sweep(new[] { V(s * 0.16f, -0.42f, -0.07f), V(s * 0.24f, -0.52f, -0.08f), V(s * 0.28f, -0.68f, -0.06f) }, new[] { 0.07f, 0.06f, 0.055f }, Same(0.02f, 3), c.Darkened(0.05f), N(7, 4));
                            if (Rich) for (int k = 0; k < 3; k++) b.Rivet(V(0, -0.1f - 0.12f * k, -0.045f - 0.01f * k), Fwd, 0.013f, Linen);
                            break;
                        case 2:
                            foreach (float sx in new[] { -0.07f, 0.07f }) { b.Sweep(new[] { V(sx, 0.01f, 0), V(sx, -0.12f, -0.01f), V(sx + 0.005f, -0.25f, -0.03f), V(sx + 0.03f, -0.3f, -0.05f), V(sx + 0.09f, -0.31f, -0.05f) }, new[] { 0.042f, 0.036f, 0.038f, 0.034f, 0.02f }, new[] { 0.016f, 0.02f, 0.022f, 0.03f, 0.022f }, c, N(8, 4)); b.RoundBox(V(sx, -0.02f, 0), V(0.092f, 0.045f, 0.042f), 0.012f, Linen, 1); }
                            break;
                        case 3: Sheet(w, 0.7f, (_, v) => 0.52f + 0.48f * v, c, Linen); break;
                        default: Sheet(w, 0.52f, (_, _) => 1f, Linen, c, 1); break;
                    }
                    foreach (int s in Sides) { float px = kind switch { 1 => 0.14f, 2 => 0.07f, 3 => 0.1f, _ => w * 0.45f }; foreach (int q in Sides) b.Box(V(s * px, 0.0f, q * 0.013f), V(0.02f, 0.085f, 0.012f), Palette.WoodLight); }
                }
                cx += w + Rf(rnd, 0.06f, 0.16f);
            }
            // a basket of wet washing below, a sleeve over its rim
            using (b.PushXf(V(half - 0.55f, 0, 0.35f), Rf(rnd, 0, 60f)))
            {
                Woven(b, Vector3.Zero, 0.24f, 0.31f, 0.21f, Wicker, 0.8f);
                b.Lump(V(-0.06f, 0.21f, 0.02f), V(0.2f, 0.1f, 0.17f), Linen, seed, N(1, 0), 0.16f); b.Lump(V(0.13f, 0.21f, -0.02f), V(0.14f, 0.09f, 0.16f), Palette.Fabric[rnd.Next(4)], seed + 1, N(1, 0), 0.16f);
                if (Rich) b.Sweep(new[] { V(0.1f, 0.26f, -0.1f), V(0.12f, 0.27f, -0.24f), V(0.14f, 0.17f, -0.3f), V(0.15f, 0.08f, -0.29f) }, new[] { 0.05f, 0.05f, 0.045f, 0.04f }, Same(0.016f, 4), Dusk, 7);
            }
        }

        internal static void Wheelbarrow(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 47); seed &= 0xffff;
            var wood = Pick(color, Teal); var dk = Palette.WoodDark; var li = Palette.Wood;
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(0, 0.25f, -0.55f)))) CartWheel(b, 0.25f, 0.07f, 8, li);
            b.Cylinder(V(-0.13f, 0.25f, -0.55f), V(0.13f, 0.25f, -0.55f), 0.02f, 0.02f, Iron, N(7, 4));
            foreach (int s in Sides)
            {
                b.Sweep(new[] { V(s * 0.11f, 0.25f, -0.62f), V(s * 0.2f, 0.36f, -0.1f), V(s * 0.28f, 0.47f, 0.45f), V(s * 0.32f, 0.57f, 0.8f), V(s * 0.33f, 0.59f, 1.0f) }, new[] { 0.032f, 0.036f, 0.034f, 0.026f, 0.034f }, new[] { 0.034f, 0.042f, 0.036f, 0.027f, 0.034f }, li, N(8, 4));
                b.Sweep(new[] { V(s * 0.26f, 0.45f, 0.3f), V(s * 0.3f, 0.2f, 0.4f), V(s * 0.33f, 0, 0.44f) }, new[] { 0.034f, 0.028f, 0.042f }, new[] { 0.034f, 0.028f, 0.042f }, dk, N(7, 4));
                Rod(b, 0.016f, Iron, V(s * 0.12f, 0.27f, -0.55f), V(s * 0.2f, 0.42f, -0.36f), V(s * 0.24f, 0.52f, -0.3f));
            }
            // the tray: four painted walls that flare, dark rails on their edges
            Vector3 B(int sx, int sz) => V(sx * 0.24f, 0.36f, sz < 0 ? -0.28f : 0.36f); Vector3 T(int sx, int sz) => V(sx * 0.4f, sz < 0 ? 0.74f : 0.66f, sz < 0 ? -0.46f : 0.5f);
            void Wall(Vector3 a, Vector3 c, Vector3 d, Vector3 e, Vector3 way)
            {
                int k = N(3, 1);
                for (int i = 0; i < k; i++) { float t0 = i / (float)k, t1 = (i + 1f) / k; var col = Vary(wood, seed, i + (int)(way.X * 3f + way.Z * 5f) + 9, 0.12f); var o = way * (Rich ? 0.008f * (k - 1 - i) * -1f : 0f); b.Fan(col, way, [a.Lerp(e, t0) + o, c.Lerp(d, t0) + o, c.Lerp(d, t1 - 0.02f) + o, a.Lerp(e, t1 - 0.02f) + o]); }
                b.Fan(wood.Darkened(0.35f), -way, [a - way * 0.02f, c - way * 0.02f, d - way * 0.02f, e - way * 0.02f]);
                b.Fan(wood.Darkened(0.5f), way, [a - way * 0.01f, c - way * 0.01f, d - way * 0.01f, e - way * 0.01f]);
            }
            using (b.Of(Finish.Wood))
            {
                foreach (int s in Sides) Wall(B(s, -1), B(s, 1), T(s, 1), T(s, -1), V(s, -0.45f, 0).Normalized());
                Wall(B(-1, -1), B(1, -1), T(1, -1), T(-1, -1), V(0, -0.4f, -1).Normalized()); Wall(B(-1, 1), B(1, 1), T(1, 1), T(-1, 1), V(0, -0.4f, 1).Normalized());
                b.Fan(wood.Darkened(0.4f), -Y, [B(-1, -1), B(1, -1), B(1, 1), B(-1, 1)]);
            }
            foreach (int s in Sides) Rod(b, 0.026f, dk, T(s, -1), T(s, -1).Lerp(T(s, 1), 0.5f) - Y * 0.012f, T(s, 1));
            Rod(b, 0.026f, dk, T(-1, -1), V(0, 0.8f, -0.47f), T(1, -1)); Rod(b, 0.026f, dk, T(-1, 1), T(1, 1));
            foreach (int s in Sides) foreach (int z in Sides) b.Sphere(T(s, z), 0.034f, dk, N(5, 3), N(7, 4));
            b.Fan(wood, Fwd, [T(-1, -1), T(1, -1), V(0, 0.8f, -0.47f)]); Rosette(b, V(0, 0.57f, -0.385f), X, V(0, -0.4f, -1).Normalized(), 0.085f, Linen);
            int load = InSnow ? 3 : rnd.Next(3);
            switch (load)
            {
                case 0:
                    b.Lump(V(0, 0.62f, 0.02f), V(0.33f, 0.12f, 0.42f), Soil, seed, N(2, 1), 0.1f);
                    for (int k = 0; k < N(6, 3); k++) { var p = V(0.19f * ((k & 1) * 2 - 1) * (0.5f + 0.5f * H(seed, k)), 0.7f, -0.28f + 0.12f * k); Leaves(b, p, 0.1f, 0.09f, seed + k, N(8, 4), 0.09f); Bloom(b, p, 0.2f + 0.08f * H(seed + 1, k), FieldFlowers[(seed + k) % 6], k % 3, k, 1.4f); }
                    break;
                case 1:
                    HayHeap(b, V(0, 0.68f, 0.02f), V(0.34f, 0.26f, 0.42f), 90, seed);
                    b.Limb(V(-0.1f, 0.7f, 0.1f), V(0.25f, 1.3f, 0.45f), 0.018f, 0.018f, Palette.WoodLight, 5);
                    break;
                case 2:
                    b.Lump(V(0, 0.58f, 0.02f), V(0.32f, 0.08f, 0.4f), Palette.Straw.Darkened(0.1f), seed, N(1, 0), 0.1f);
                    Pumpkin1(b, V(-0.1f, 0.6f, 0.12f), 0.85f, Pumpkin); Pumpkin1(b, V(0.14f, 0.6f, -0.14f), 0.7f, Pumpkin.Lightened(0.07f)); CabbageHead(b, V(-0.13f, 0.7f, -0.2f), 0.1f, seed); CabbageHead(b, V(0.17f, 0.7f, 0.2f), 0.09f, seed + 1);
                    break;
                default: SnowOn(b, V(0, 0.66f, 0.02f), 0.33f, 0.4f, 0.14f, seed); break;
            }
        }

        internal static void ChoppingBlock(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            Stump(b, Vector3.Zero, 0.29f, 0.45f, seed);
            AxeIn(b, V(0.05f, 0.435f, -0.06f), 28f, 26f, 0.62f);
            // what it split: halves and quarters thrown about, chips everywhere
            for (int i = 0; i < 6; i++) { float a = Mathf.Tau * (i + 0.6f * H(seed, i)) / 6f, d = 0.44f + 0.12f * H(seed, 10 + i); Split(b, D(a) * d + Y * (0.075f + (i == 5 ? 0.09f : 0f)), a + 1.2f + H(seed, 20 + i), (H(seed, 30 + i) - 0.5f) * 2.4f, 0.08f + 0.02f * H(seed, 40 + i), 0.36f + 0.08f * H(seed, 50 + i), seed + i); }
            for (int i = 0; i < N(18, 5); i++) { float a = i * 2.4f; var p = D(a) * (0.32f + 0.36f * H(seed, 60 + i)) + Y * 0.012f; var u = D(a * 3.1f) * (0.025f + 0.03f * H(seed, 90 + i)); var w = u.Cross(Y) * 0.5f; b.Fan(Vary(Palette.WoodLight.Lightened(0.08f), seed, i, 0.2f), Y, [p - u, p + w + Y * 0.012f, p + u, p - w]); }
            SnowOn(b, V(-0.08f, 0.45f, 0.1f), 0.17f, 0.13f, 0.05f, seed);
        }

        internal static void StoneWall(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            Color? tint = color >= 0 ? Pick(color, Palette.Stone) : null;
            // field stones laid dry, two and three to a course, big ones below, a coping of slabs set on edge
            float y = 0f;
            for (int row = 0; row < 3; row++)
            {
                float h = row switch { 0 => 0.27f, 1 => 0.23f, _ => 0.19f }, dep = 0.29f - row * 0.03f; int n = N(4 + (row & 1), 3); float x = -0.76f;
                for (int k = 0; k < n; k++)
                {
                    float w = k == n - 1 ? 0.76f - x : 1.52f / n * (0.8f + 0.4f * H(seed + row, k));
                    b.Lump(V(x + w * 0.5f, y + h * 0.5f, 0.03f * (H(seed + row, 9 + k) - 0.5f)), V(w * 0.53f, h * 0.55f, dep), StoneOf(seed + row, k, tint, 0.28f), seed + row * 11 + k, N(1, 0), 0.1f, 0.6f, 0f, box: 0.62f);
                    x += w;
                }
                y += h - 0.005f;
            }
            for (int k = 0; k < N(11, 4); k++)
            {
                float w = 1.52f / N(11, 4), t = 0.1f * (H(seed, 40 + k) - 0.5f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, 0.16f + t), V(-0.76f + w * (k + 0.5f), y + 0.07f, 0)))) b.RoundBox(Vector3.Zero, V(w * 0.94f, 0.17f + 0.04f * H(seed, 60 + k), 0.4f + 0.06f * H(seed, 50 + k)), 0.025f, StoneOf(seed + 7, k, tint, 0.15f), 1);
            }
            if (InSnow) { foreach (int s in Sides) SnowOn(b, V(s * 0.38f, y + 0.16f, 0), 0.4f, 0.2f, 0.08f, seed + s); return; }
            for (int k = 0; k < N(3, 1); k++) b.Lump(V(-0.55f + 0.5f * k + 0.1f * H(seed, 70 + k), k == 1 ? y + 0.15f : 0.26f * (k + 1) - 0.1f, k == 1 ? 0.02f : -0.24f), V(0.16f, 0.06f, k == 1 ? 0.18f : 0.06f), Vary(MossG, seed, k, 0.2f), seed + k, N(1, 0), 0.22f);
            for (int k = 0; k < N(6, 3); k++) { var p = V(-0.65f + 0.26f * k, 0, (k & 1) == 0 ? -0.32f : 0.32f); Tuft(b, p, 0.2f, seed + k); if (k % 2 == 0) Bloom(b, p + V(0.04f, 0, 0), 0.22f, FieldFlowers[(seed + k) % 6], k % 3, k); }
        }

        internal static void LogBench(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            foreach (int s in Sides) { Stump(b, V(s * 0.75f, 0, 0), 0.19f, 0.32f, seed + s); }
            // half a trunk, bark below, its flat top worn smooth; a branch left on for looks
            const float half = 1.05f, r = 0.215f, top = 0.62f; int m = N(9, 5), n = N(6, 1); var g = new Vector3[n + 1, m + 1];
            for (int i = 0; i <= n; i++) for (int j = 0; j <= m; j++) { float a = Mathf.Lerp(-Mathf.Pi, 0f, j / (float)m), k = r * (1f + (Rich ? 0.09f * (H(seed + i, j) - 0.5f) : 0f)); g[i, j] = V(-half + 2f * half * i / n, top - 0.02f + Mathf.Sin(a) * k * 1.25f, Mathf.Cos(a) * k * 0.98f); }
            using (b.Of(Finish.Wood))
            {
                b.Grid(g, Bark, inside: (i, _) => V(g[i, 0].X, top, 0), colorAt: (i, j) => Vary((j & 1) == 0 ? Bark : Bark.Darkened(0.16f), seed, j, 0.1f));
                var e = new Vector3[m + 1];
                foreach (int s in Sides) for (int q = 0; q < N(3, 1); q++) { for (int j = 0; j <= m; j++) { var p = g[s < 0 ? 0 : n, j]; e[j] = V(p.X + s * 0.001f * q, top - 0.02f, 0) + (p - V(p.X, top - 0.02f, 0)) * (1f - 0.3f * q); } b.Fan((q & 1) == 0 ? Palette.WoodLight : Palette.WoodLight.Darkened(0.1f), X * s, e); }
            }
            foreach (int s in Sides) b.RoundBox(V(0, top - 0.012f, s * 0.1f), V(2f * half - 0.02f, 0.035f, 0.2f), 0.012f, Vary(Palette.WoodLight, seed, 3 + s, 0.1f), 1);
            if (Rich)
            {
                b.Limb(V(0.55f, 0.46f, 0.15f), V(0.66f, 0.55f, 0.34f), 0.05f, 0.036f, Bark, 6); foreach (int s in Sides) b.Rivet(V(s * 0.75f, top + 0.004f, 0), Y, 0.022f, Iron);
                b.Lump(V(-0.4f, 0.5f, -0.19f), V(0.17f, 0.06f, 0.05f), MossG, seed, 1, 0.22f); b.Lump(V(-0.75f, 0.12f, -0.18f), V(0.1f, 0.08f, 0.05f), MossG.Darkened(0.1f), seed + 2, 1, 0.22f);
                foreach (var (x, h) in new[] { (0.93f, 0.12f), (0.99f, 0.08f), (-0.52f, 0.1f) }) { var p = V(x, 0, -0.2f); if (InSnow) break; b.Limb(p, p + Y * h, 0.016f, 0.012f, Cream, 5); Turn(b, p + Y * (h - 0.015f), Barn, 9, 0.05f, 0, 0.045f, 0.022f, 0.02f, 0.042f, 0, 0.046f); }
                for (int k = 0; k < 5; k++) Tuft(b, V(-0.9f + 0.45f * k, 0, 0.22f - 0.42f * (k & 1)), 0.16f, seed + k);
            }
            SnowOn(b, V(0.35f, top, 0), 0.6f, 0.17f, 0.05f, seed);
        }

        internal static void ChickenCoop(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var wood = Pick(color, Teal); var dk = Palette.WoodDark; var hole = Palette.Hex("#33262a"); const float cx = -0.35f;
            foreach (int sx in Sides) foreach (int sz in Sides) b.Limb(V(cx + sx * 0.62f, 0, sz * 0.44f), V(cx + sx * 0.56f, 0.5f, sz * 0.38f), 0.06f, 0.055f, dk, N(6, 4));
            b.RoundBox(V(cx, 0.46f, 0), V(1.42f, 0.07f, 1.02f), 0.02f, dk, 1);
            foreach (int sz in Sides) Palings(b, V(cx, 0.83f, sz * 0.43f), X, V(0, 0, sz), 1.26f, 0.7f, 0.045f, 7, wood, seed + sz);
            foreach (int sx in Sides)
            {
                float x = cx + sx * 0.62f; int n = N(6, 1);
                using (b.Of(Finish.Wood)) for (int k = 0; k < n; k++) { float z0 = -0.42f + 0.84f * k / n, z1 = -0.42f + 0.84f * (k + 1) / n - (Rich ? 0.006f : 0f), z2 = (z0 + z1) * 0.5f; float Top(float z) => 1.18f + 0.38f * (1f - Mathf.Abs(z) / 0.42f); b.Fan(Vary(wood.Darkened(0.05f), seed + 3 + sx, k, 0.16f), X * sx, n == 1 ? [V(x, 0.48f, z0), V(x, 0.48f, z1), V(x, Top(z1), z1), V(x, Top(0), 0), V(x, Top(z0), z0)] : [V(x, 0.48f, z0), V(x, 0.48f, z1), V(x, Top(z1), z1), V(x, Top(z2), z2), V(x, Top(z0), z0)]); }
                foreach (int sz in Sides) b.RoundBox(V(cx + sx * 0.63f, 0.83f, sz * 0.44f), V(0.07f, 0.76f, 0.07f), 0.015f, Linen, 1);
            }
            using (b.PushXf(new Transform3D(new Basis(Y, Mathf.Pi * 0.5f), V(cx, 0, 0)))) { BuildingMesher.SweptGable(b, 0.62f, 1.1f, 0.52f, -0.78f, 0.78f, "rooftiles", Palette.RoofPaint[seed % 3 == 0 ? 2 : 0], Linen, seed + 7, 0.3f, 0.045f, InSnow, 0.1f, 0.62f); Plain(b); }
            // an arched door in a white frame, a barred window, a carved flower, the ramp
            var d = new Vector3[11]; for (int i = 0; i < 9; i++) d[i + 1] = V(cx + 0.3f + 0.13f * Mathf.Cos(Mathf.Pi * i / 8f), 0.72f + 0.15f * Mathf.Sin(Mathf.Pi * i / 8f), -0.458f); d[0] = V(cx + 0.43f, 0.5f, -0.458f); d[10] = V(cx + 0.17f, 0.5f, -0.458f);
            b.Fan(hole, Fwd, d); Rod(b, 0.022f, Linen, d);
            b.RoundBox(V(cx - 0.3f, 0.86f, -0.465f), V(0.3f, 0.3f, 0.04f), 0.01f, Linen, 1); b.Box(V(cx - 0.3f, 0.86f, -0.475f), V(0.23f, 0.23f, 0.03f), hole); for (int k = 0; k < N(3, 2); k++) b.Cylinder(V(cx - 0.375f + 0.075f * k, 0.75f, -0.494f), V(cx - 0.375f + 0.075f * k, 0.97f, -0.494f), 0.008f, 0.008f, Iron, 4);
            Rosette(b, V(cx + 0.3f, 1.0f, -0.458f), X, Fwd, 0.07f, FieldFlowers[1]); if (Rich) Rosette(b, V(cx + 0.625f, 1.3f, 0), V(0, 0, 1), X, 0.08f, Linen);
            using (b.PushXf(Rot(X, -36f, V(cx + 0.3f, 0.255f, -0.74f)))) { b.RoundBox(Vector3.Zero, V(0.3f, 0.03f, 0.78f), 0.01f, Palette.WoodLight, 1); for (int i = 0; i < 5; i++) b.Box(V(0, 0.024f, -0.3f + i * 0.15f), V(0.3f, 0.025f, 0.035f), dk); }
            // nests under a lid at the side, eggs in the straw, a bowl of grain, straw below
            b.RoundBox(V(cx - 0.76f, 0.68f, 0), V(0.3f, 0.32f, 0.62f), 0.02f, wood.Darkened(0.12f), 1); using (b.PushXf(Rot(Vector3.Back, 24f, V(cx - 0.8f, 0.88f, 0)))) b.RoundBox(Vector3.Zero, V(0.4f, 0.035f, 0.7f), 0.012f, Linen.Darkened(0.04f), 1);
            for (int k = 0; k < N(34, 6); k++) { float a = k * 2.4f, q = Mathf.Sqrt((k + 0.5f) / 34f); var p = V(cx + Mathf.Cos(a) * q * 0.68f, 0.02f, 0.05f + Mathf.Sin(a) * q * 0.5f); b.Blade(p, p + D(a * 3f) * 0.17f + Y * 0.03f, 0.013f, Vary(Palette.Straw, seed, k, 0.3f), 1f, 1); }
            Turn(b, V(0.75f, 0, 0.1f), Terracotta, 12, 0.13f, 0, 0.16f, 0.03f, 0.19f, 0.09f, 0.18f, 0.1f, 0.16f, 0.06f, 0, 0.055f); b.Lump(V(0.75f, 0.07f, 0.1f), V(0.14f, 0.03f, 0.14f), Palette.Straw, seed, N(1, 0), 0.1f);
            if (Rich) for (int k = 0; k < 9; k++) { var p = V(0.75f, 0.012f, 0.1f) + D(k * 0.75f) * (0.24f + 0.08f * H(seed, k)); b.Sphere(p, 0.011f, Palette.Straw.Lightened(0.1f), 3, 4); }
        }

        internal static void WheatStook(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var straw = Pick(color, Palette.Straw);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Tau * i / 6f + 0.2f * H(seed, i); Vector3 f = D(a) * 0.35f, w = D(a) * 0.13f + Y * 0.64f, t = D(a + 0.2f) * 0.2f + Y * 0.98f;
                int m = N(10, 5); Vector3[] ax = { f, f.Lerp(w, 0.5f), w, w.Lerp(t, 0.5f), t }; float[] r = { 0.13f, 0.1f, 0.062f, 0.095f, 0.125f }; var g = new Vector3[5, m];
                for (int q = 0; q < 5; q++) for (int j = 0; j < m; j++) g[q, j] = ax[q] + D(Mathf.Tau * j / m) * (r[q] * (Rich ? (j & 1) == 0 ? 0.88f : 1.1f : 1f));
                using (b.Of(Finish.Straw)) b.Grid(g, straw, wrapU: true, inside: (q, _) => ax[q], colorAt: (q, j) => Tone(Vary(straw, seed + i, j, 0.12f), (j & 1) == 0 ? -0.1f : 0.06f));
                Turn(b, w, Barn, 9, 0.068f, -0.03f, 0.08f, 0, 0.068f, 0.03f);
                int ears = N(9, 3);
                for (int k = 0; k < ears; k++)
                {
                    var e = t + D(k * 2.4f) * (0.11f * Mathf.Sqrt((k + 0.5f) / ears)); var o = (e - t) * 1.3f + D(a) * 0.08f; var tip = e + o * 1.2f + Y * 0.15f;
                    b.Blade(e - Y * 0.05f, tip, 0.008f, straw, 0f, 1); b.Limb(new[] { tip - Y * 0.045f - o * 0.1f, tip + o * 0.05f, tip + Y * 0.05f + o * 0.35f }, new[] { 0.012f, 0.024f, 0.004f }, Vary(Palette.Hex("#e0ab3e"), seed + i, k, 0.2f), N(5, 3), seed: k);
                }
            }
            SnowOn(b, V(0, 1.02f, 0), 0.24f, 0.24f, 0.09f, seed);
            for (int k = 0; k < N(6, 0); k++) { float a = k * 1.05f + 0.5f; Bloom(b, D(a) * 0.46f, 0.2f + 0.1f * H(seed, k), Palette.Hex((k & 1) == 0 ? "#e2543f" : "#5b78d8"), 0, k); }
        }

        internal static void Rowboat(MeshBuilder b, int color, int seed)
        {
            seed &= 0x7fffffff;
            var hull = Pick(color, Palette.Hex((seed % 3) switch { 0 => "#4f6bd8", 1 => "#d9553f", _ => "#3f9a6a" })); var li = Palette.WoodLight; var dk = Palette.WoodDark; int n = N(16, 7);
            // t along the boat, 0 at the bow; k up its side, 0 at the keel
            static (float X, float Y, float Z) Rib(float t, float k)
            {
                float w = 0.6f * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Min(1f, 0.06f + t * 0.74f)), 0.62f), top = 0.46f + 0.16f * Mathf.Pow(1f - t, 3) + 0.05f * t * t * t, keel = 0.02f + 0.24f * Mathf.Pow(1f - t, 5) + 0.06f * t * t * t * t;
                return (w * Mathf.Pow(k, 0.62f) * (0.55f + 0.45f * Mathf.Sqrt(k)), keel + (top - keel) * Mathf.Pow(k, 1.35f), -1.42f + 2.84f * t);
            }
            int strakes = N(4, 2);
            foreach (int s in Sides)
            {
                using (b.Of(Finish.Wood)) for (int q = 0; q < strakes; q++)
                {
                    // each plank laps over the one below
                    float k0 = q / (float)strakes, k1 = (q + 1f) / strakes; var g = new Vector3[n + 1, 2]; var gi = new Vector3[n + 1, 2];
                    for (int i = 0; i <= n; i++) { float t = i / (float)n; var (x0, y0, z) = Rib(t, k0); var (x1, y1, _) = Rib(t, k1); g[i, 0] = V(s * (x0 + (q > 0 ? 0.018f : 0)), y0 - (q > 0 ? 0.014f : 0), z); g[i, 1] = V(s * x1, y1, z); gi[i, 0] = V(s * Mathf.Max(0f, x0 - 0.035f), y0 + 0.02f, z); gi[i, 1] = V(s * Mathf.Max(0f, x1 - 0.035f), y1, z); }
                    var c = q == strakes - 1 ? Palette.White : hull;
                    b.Grid(g, Vary(c, seed % 999, q, 0.1f), inside: (i, _) => V(0, 0.5f, g[i, 0].Z)); b.Grid(gi, Vary(li, seed % 999, q + 5, 0.16f), inside: (i, j) => gi[i, j] + V(s, -0.8f, 0));
                }
                var rim = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { var (x, y, z) = Rib(i / (float)n, 1f); rim[i] = V(s * (x - 0.012f), y + 0.01f, z); }
                b.Sweep(rim, Same(0.036f, n + 1), Same(0.026f, n + 1), dk, N(6, 4));
            }
            // the transom, the stem with its gilt knob, ribs, thwarts, oars laid in, a coil of rope
            var tr = new Vector3[10]; for (int i = 0; i < 5; i++) { float k = 1f - i * 0.25f; var (x, y, z) = Rib(1f, k); tr[i] = V(x, y, z); tr[9 - i] = V(-x, y, z); }
            foreach (int s in Sides) b.Fan(s > 0 ? hull : li.Darkened(0.1f), V(0, 0, s), [tr[0], tr[1], tr[2], tr[3], tr[4], tr[6], tr[7], tr[8], tr[9]]);
            var (tx, ty, tz) = Rib(1f, 1f); b.RoundBox(V(0, ty + 0.01f, tz), V(tx * 2f + 0.04f, 0.055f, 0.07f), 0.02f, dk, 1);
            Loft(b, dk, N(8, 5), new[] { V(0, 0.04f, -1.18f), V(0, 0.2f, -1.4f), V(0, 0.45f, -1.49f), V(0, 0.72f, -1.51f) }, new[] { 0.032f, 0.045f, 0.042f, 0.034f }, 0.8f); b.Sphere(V(0, 0.75f, -1.51f), 0.05f, Gilt, N(6, 3), N(8, 5));
            b.Sweep(new[] { V(0, 0.02f, -1.1f), V(0, 0.005f, 0), V(0, 0.05f, 1.42f) }, Same(0.024f, 3), Same(0.03f, 3), dk, N(5, 3));
            foreach (var (z, w) in new[] { (-0.55f, 0.92f), (0.2f, 1.06f), (0.95f, 0.92f) }) b.RoundBox(V(0, 0.38f, z), V(w, 0.045f, 0.24f), 0.012f, li, 1);
            for (int i = 0; i < N(5, 0); i++) { float t = 0.2f + i * 0.15f; Vector3 R(int s, float k) { var (x, y, z) = Rib(t, k); return V(s * (x - 0.045f), y + 0.012f, z); } Rod(b, 0.018f, Palette.Wood, R(-1, 0.95f), R(-1, 0.6f), R(-1, 0.25f), R(1, 0.25f), R(1, 0.6f), R(1, 0.95f)); }
            foreach (int s in Sides)
            {
                Loft(b, li, N(7, 4), new[] { V(s * 0.33f, 0.44f, -1.0f), V(s * 0.28f, 0.45f, -0.2f), V(s * 0.26f, 0.48f, 0.95f) }, new[] { 0.02f, 0.021f, 0.024f });
                Loft(b, color >= 0 ? li.Lightened(0.1f) : Barn, N(7, 4), new[] { V(s * 0.33f, 0.44f, -0.96f), V(s * 0.335f, 0.44f, -1.05f), V(s * 0.34f, 0.44f, -1.2f), V(s * 0.345f, 0.44f, -1.32f) }, new[] { 0.022f, 0.055f, 0.066f, 0.045f }, 0.24f);
                if (Rich) Rod(b, 0.01f, Iron, V(s * 0.6f, 0.47f, 0.42f), V(s * 0.62f, 0.55f, 0.38f), V(s * 0.62f, 0.55f, 0.47f), V(s * 0.6f, 0.47f, 0.44f));
            }
            for (int k = 0; k < N(3, 1); k++) Ring(b, V(0, 0.24f + 0.032f * k, -0.98f), 0.12f - 0.012f * k, 0.017f, Rope, N(12, 8), 5);
            SnowOn(b, V(0, 0.24f, 0.55f), 0.34f, 0.3f, 0.1f, seed % 999); SnowOn(b, V(0, 0.24f, -0.18f), 0.36f, 0.3f, 0.1f, seed % 999 + 1);
        }

        /// <summary>A fish s long lying or hanging: its nose at p, its body along dir, its back toward up.</summary>
        internal static void SilverFish(MeshBuilder b, Vector3 p, Vector3 dir, Vector3 up, float s, Color c)
        {
            dir = dir.Normalized(); var side = dir.Cross(up).Normalized(); up = side.Cross(dir);
            using var _ = b.Of(Finish.Wet);
            float[] ts = { 0, 0.08f, 0.25f, 0.45f, 0.7f, 0.86f }, h = { 0.02f, 0.09f, 0.14f, 0.135f, 0.07f, 0.035f }, w = { 0.015f, 0.05f, 0.075f, 0.07f, 0.035f, 0.014f }; int m = N(8, 5); var g = new Vector3[6, m];
            for (int i = 0; i < 6; i++) for (int j = 0; j < m; j++) { float a = Mathf.Tau * j / m; g[i, j] = p + (dir * ts[i] + up * (Mathf.Sin(a) * h[i]) + side * (Mathf.Cos(a) * w[i])) * s; }
            b.Grid(g, c, wrapU: true, inside: (i, _) => p + dir * (ts[i] * s), colorAt: (i, j) => { float y = Mathf.Sin(Mathf.Tau * j / m); return y > 0.3f ? c.Darkened(0.25f) : y < -0.3f ? c.Lightened(0.45f) : c; });
            foreach (int q in Sides) { var tip = p + (dir * 1.05f + up * (0.13f * q)) * s; foreach (int f in Sides) b.Fan(c.Darkened(0.2f), side * f, [p + dir * (0.84f * s), tip, p + dir * (0.95f * s)]); b.Sphere(p + (dir * 0.11f + side * (0.05f * q) + up * 0.03f) * s, 0.016f * s, Palette.Ink, 3, 5); }
            foreach (int f in Sides) b.Fan(c.Darkened(0.2f), side * f, [p + (dir * 0.3f + up * 0.12f) * s, p + (dir * 0.42f + up * 0.22f) * s, p + (dir * 0.58f + up * 0.1f) * s]);
        }

        internal static void FishingGear(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            Color silver = Palette.Hex("#9fb4c9"), trout = Palette.Hex("#c9a07a");
            // a bucket of water with this morning's catch looking out
            Bucket(b, V(-0.25f, 0, 0.1f), 0.18f, 0.3f, Palette.Wood, WaterDeep);
            SilverFish(b, V(-0.21f, 0.18f, 0.13f), V(0.12f, -1f, 0.1f) * -1f, Fwd, 0.34f, silver); if (Rich) SilverFish(b, V(-0.3f, 0.2f, 0.06f), V(-0.3f, 1f, -0.05f), X, 0.28f, trout);
            // the rod on a forked stick, its line drifting off to a red float
            Rod(b, 0.02f, BarkDk, V(0.25f, 0, -0.1f), V(0.255f, 0.36f, -0.1f)); foreach (int s in Sides) Rod(b, 0.014f, BarkDk, V(0.255f, 0.35f, -0.1f), V(0.255f + 0.05f * s, 0.46f, -0.1f));
            Vector3 butt = V(0.15f, 0.02f, 0.45f), tip = V(0.38f, 1.2f, -1.6f); Vector3 At(float t) => butt.Lerp(tip, t) + Y * (0.1f * Mathf.Sin(Mathf.Pi * t));
            b.Sweep(new[] { At(0), At(0.15f), At(0.4f), At(0.7f), At(1) }, new[] { 0.024f, 0.022f, 0.015f, 0.01f, 0.005f }, new[] { 0.024f, 0.022f, 0.015f, 0.01f, 0.005f }, Palette.WoodLight, N(7, 4));
            b.Sweep(new[] { At(0.01f), At(0.12f) }, Same(0.029f, 2), Same(0.029f, 2), Barn, N(8, 5)); if (Rich) foreach (float t in new[] { 0.3f, 0.5f, 0.7f, 0.88f }) Ring(b, At(t) - Y * 0.018f, 0.014f, 0.004f, Brass, 6, 3);
            b.Cylinder(At(0.17f) + X * -0.05f, At(0.17f) + X * 0.05f, 0.045f, 0.045f, Brass, N(12, 7)); Rod(b, 0.007f, Iron, At(0.17f) + X * 0.05f, At(0.17f) + V(0.07f, 0.03f, 0.03f), At(0.17f) + V(0.1f, 0.03f, 0.03f));
            var fl = tip + V(0, -1.12f, -0.5f); Rod(b, 0.0035f, Palette.White, tip, tip + V(0, -0.4f, -0.28f), fl + Y * 0.06f); Turn(b, fl, Barn, 8, 0, 0, 0.028f, 0.02f, 0.02f, 0.045f, 0.006f, 0.07f); Turn(b, fl - Y * 0.02f, Linen, 8, 0, 0, 0.026f, 0.015f, 0.028f, 0.035f);
            // a creel with two fish on its lid, a leather strap
            using (b.PushXf(V(0.1f, 0, 0.45f), 10f))
            {
                Woven(b, Vector3.Zero, 0.15f, 0.18f, 0.2f, Wicker, 0.68f); using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, 1f, 0.68f)), V(0, 0.215f, 0)))) Turn(b, Vector3.Zero, Wicker.Darkened(0.12f), 14, 0.19f, 0, 0.195f, 0.015f, 0.12f, 0.04f, 0, 0.045f);
                SilverFish(b, V(-0.17f, 0.285f, 0.02f), V(1, 0, 0.2f), V(0, 0.2f, -1), 0.32f, silver); SilverFish(b, V(0.16f, 0.28f, -0.05f), V(-1, 0, 0.1f), V(0, 0.2f, 1), 0.28f, trout);
                if (Rich) b.Sweep(new[] { V(-0.18f, 0.2f, 0), V(-0.24f, 0.1f, -0.1f), V(-0.2f, 0.015f, -0.2f), V(0.02f, 0.012f, -0.23f), V(0.2f, 0.02f, -0.18f), V(0.2f, 0.12f, -0.06f), V(0.18f, 0.2f, 0) }, Same(0.006f, 7), Same(0.017f, 7), Leather, 4);
            }
        }

        // ------------------------------------------------------------------ the pig pen

        /// <summary>A lean-to for the pigs: painted boards on three sides, a thick thatch sloping down to the back, straw inside, the
        /// pig on its sign over the way in; open at the front (-z).</summary>
        internal static void PigSty(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var wood = Pick(color, Barn); var dk = Palette.WoodDark; var straw = Palette.Straw;
            const float hw = 1.25f, hd = 1.0f, hf = 1.45f, hb = 1.05f;
            float Top(float z) => Mathf.Lerp(hf, hb, (z + hd) / (2f * hd));
            foreach (int sx in Sides)
            {
                foreach (int sz in Sides) b.Limb(new[] { V(sx * hw, 0, sz * hd), V(sx * hw, 0.5f, sz * hd), V(sx * hw, sz < 0 ? hf : hb, sz * hd) }, new[] { 0.125f, 0.1f, 0.095f }, dk, N(8, 5), seed: sx + sz);
                if (Rich)
                {
                    for (int k = 0; k < 8; k++) { float z = -hd + (k + 0.5f) * 0.25f, h = Top(z) - 0.04f; b.Slab(V(sx * hw, 0.03f + h * 0.5f, z), Vector3.Back, X * sx, V(0.242f, h - 0.06f, 0.05f), Vary(wood, seed + sx, k, 0.18f)); }
                    b.Fan(wood.Darkened(0.6f), X * sx, [V(sx * (hw - 0.0f), 0.04f, -hd), V(sx * hw, 0.04f, hd), V(sx * hw, hb - 0.08f, hd), V(sx * hw, hf - 0.08f, -hd)]); b.Fan(wood.Darkened(0.6f), X * -sx, [V(sx * hw, 0.04f, -hd), V(sx * hw, 0.04f, hd), V(sx * hw, hb - 0.08f, hd), V(sx * hw, hf - 0.08f, -hd)]);
                }
                else using (b.PushXf(new Transform3D(new Basis(Y, Mathf.Pi * 0.5f), V(sx * hw, 0, 0)))) Extrude(b, new[] { new Vector2(-hd, 0.02f), new Vector2(hd, 0.02f), new Vector2(hd, hf - 0.06f), new Vector2(-hd, hb - 0.06f) }, 0.06f, wood);
                foreach (float y in new[] { 0.32f, 0.82f }) b.RoundBox(V(sx * (hw + 0.036f), y, 0), V(0.03f, 0.09f, 1.86f), 0.01f, Linen, 1);
                b.Arch(V(sx * hw, 1.02f, -hd), X * -sx, 0.36f, 0.4f, 0.07f, 0.075f, Palette.Wood);
            }
            Palings(b, V(0, hb * 0.5f, hd), X, Vector3.Back, hw * 2f, hb - 0.05f, 0.05f, 10, wood, seed + 5);
            b.Sweep(new[] { V(-hw - 0.12f, 1.4f, -hd - 0.02f), V(0, 1.45f, -hd - 0.02f), V(hw + 0.12f, 1.4f, -hd - 0.02f) }, Same(0.075f, 3), Same(0.055f, 3), dk, N(7, 4), n: 3f);
            b.RoundBox(V(0, 1.02f, hd), V(hw * 2f + 0.24f, 0.09f, 0.09f), 0.02f, dk, 1);
            // the thatch: bundles laid from the low eave behind up to a roll tied along the front
            {
                const float w = hw + 0.24f, z0 = hd + 0.3f, z1 = -hd - 0.3f; var n = V(0, 2.6f, 0.52f).Normalized();
                Vector3 At(float u, float t) => V(Mathf.Lerp(w, -w, u), 1.0f + 0.52f * t + 0.03f * Mathf.Sin(u * 7f + 1f), Mathf.Lerp(z0, z1, t));
                using (b.Of(Finish.Straw))
                {
                    b.Fan(straw.Darkened(0.45f), -n, [At(0, 0), At(1, 0), At(1, 1), At(0, 1)]); float th = Rich ? 0.1f : 0.17f;
                    b.Fan(InSnow && !Rich ? SnowC : straw.Darkened(Rich ? 0.25f : 0.08f), n, [At(0, 0) + n * th, At(1, 0) + n * th, At(1, 1) + n * th, At(0, 1) + n * th]);
                    b.Fan(straw.Darkened(0.3f), Vector3.Back, [At(0, 0), At(1, 0), At(1, 0) + n * th, At(0, 0) + n * th]); foreach (float u in new[] { 0f, 1f }) b.Fan(straw.Darkened(0.2f), X * (u < 0.5f ? 1 : -1), [At(u, 0), At(u, 1), At(u, 1) + n * th, At(u, 0) + n * th]);
                }
                if (Rich) { BuildingMesher.Tiles(b, At, _ => n, _ => 0.1f, "thatch", straw, seed, false, InSnow ? 0.4f : 1f, 0.6f); if (InSnow) BuildingMesher.SnowLay(b, At, n, _ => 0.17f, 0.1f, 3, seed); Plain(b); }
                var roll = new Vector3[5]; for (int k = 0; k < 5; k++) roll[k] = V(-w - 0.02f + (2f * w + 0.04f) * k / 4f, 1.62f + 0.02f * (k & 1), z1 - 0.01f);
                using (b.Of(Finish.Straw)) b.Sweep(roll, Same(0.1f, 5), Same(0.09f, 5), straw.Darkened(0.06f), N(9, 5));
                for (int k = 0; k < N(9, 0); k++) { float x = -1.36f + k * 0.34f; Rod(b, 0.012f, Leather, V(x - 0.02f, 1.7f, z1 + 0.06f), V(x, 1.735f, z1 - 0.03f), V(x + 0.03f, 1.64f, z1 - 0.115f), V(x + 0.02f, 1.55f, z1 - 0.07f)); }
            }
            // half a front of two boards, the sign with the pig on it
            foreach (float y in new[] { 0.13f, 0.32f }) b.RoundBox(V(-hw * 0.5f, y, -hd), V(hw, 0.17f, 0.05f), 0.015f, Vary(Palette.WoodLight, seed, (int)(y * 100f), 0.16f), 1);
            b.RoundBox(V(-0.02f, 0.23f, -hd - 0.01f), V(0.09f, 0.48f, 0.09f), 0.02f, dk, 1);
            var sg = V(0.45f, 1.18f, -hd - 0.1f); var pk = Palette.Hex("#f0a8a8");
            foreach (int s in Sides) Rod(b, 0.008f, Iron, sg + V(0.25f * s, 0.14f, 0), sg + V(0.25f * s, 0.25f, 0.05f)); b.RoundBox(sg, V(0.66f, 0.3f, 0.04f), 0.02f, Linen, 1);
            b.Lump(sg + V(-0.02f, 0.01f, -0.025f), V(0.15f, 0.09f, 0.03f), pk, 1, N(2, 1), 0.02f); b.Lump(sg + V(0.15f, 0.03f, -0.03f), V(0.075f, 0.07f, 0.03f), pk, 2, N(2, 0), 0.02f);
            foreach (float x in new[] { -0.11f, -0.05f, 0.04f, 0.1f }) b.Box(sg + V(x, -0.09f, -0.025f), V(0.035f, 0.07f, 0.02f), pk.Darkened(0.08f));
            if (Rich) { b.Ellipsoid(sg + V(0.215f, 0.02f, -0.045f), V(0.026f, 0.03f, 0.02f), pk.Darkened(0.14f), 4, 7); b.Sphere(sg + V(0.17f, 0.06f, -0.058f), 0.008f, Palette.Ink, 3, 5); b.Blade(sg + V(0.12f, 0.08f, -0.04f), sg + V(0.1f, 0.13f, -0.05f), 0.02f, pk.Darkened(0.1f), 0f, 1); Rod(b, 0.007f, pk, sg + V(-0.16f, 0.03f, -0.03f), sg + V(-0.2f, 0.07f, -0.03f), sg + V(-0.225f, 0.035f, -0.03f), sg + V(-0.195f, 0.02f, -0.03f)); }
            // straw to lie in
            b.Lump(V(0.1f, -0.02f, 0.2f), V(hw * 0.84f, 0.1f, hd * 0.68f), straw.Darkened(0.08f), seed, N(2, 1), 0.1f);
            for (int k = 0; k < N(70, 10); k++) { float a = k * 2.4f, q = Mathf.Sqrt((k + 0.5f) / N(70, 10)); var p = V(0.1f + Mathf.Cos(a) * q * 1.08f, 0.015f + 0.075f * Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)), 0.18f + Mathf.Sin(a) * q * 0.78f); b.Blade(p, p + D(a * 3f) * 0.2f + Y * 0.035f, 0.013f, Vary(straw, seed, k, 0.3f), 1f, 1); }
            if (Rich) for (int k = 0; k < 7; k++) Tuft(b, V((k < 4 ? -1f : 1f) * (hw + 0.13f), 0, -0.9f + 0.5f * (k % 4)), 0.19f, seed + k);
        }

        /// <summary>A low wooden trough in a V, full of mash with apples, carrots and a turnip on top.</summary>
        internal static void FeedTrough(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight.Darkened(0.12f)); var dk = Palette.WoodDark; seed &= 0xffff; const float hl = 0.62f;
            foreach (int sx in Sides) for (int k = 0; k < N(2, 1); k++) using (b.PushXf(Rot(Vector3.Forward, sx * 28f, V(sx * 0.14f, 0.21f, 0)))) b.RoundBox(V(0, Rich ? (k - 0.5f) * 0.15f : 0f, 0), V(0.045f, Rich ? 0.144f : 0.3f, hl * 2f), 0.014f, Vary(wood, seed, k + sx * 2, 0.2f), 1);
            foreach (int sz in Sides)
            {
                using (b.PushXf(V(0, 0, sz * hl))) Extrude(b, new[] { new Vector2(-0.1f, 0.05f), new Vector2(0.1f, 0.05f), new Vector2(0.24f, 0.36f), new Vector2(-0.24f, 0.36f) }, 0.05f, wood.Darkened(0.1f));
                // crossed legs that hold it, an iron strap
                foreach (int s in Sides) b.Limb(V(s * 0.25f, 0, sz * 0.5f), V(s * -0.12f, 0.2f, sz * 0.5f), 0.036f, 0.032f, dk, N(6, 4));
                foreach (int s in Sides) if (Rich) using (b.PushXf(Rot(Vector3.Forward, s * 28f, V(s * 0.166f, 0.21f, sz * 0.34f)))) { b.Box(Vector3.Zero, V(0.012f, 0.3f, 0.045f), Iron); foreach (float y in new[] { -0.1f, 0.1f }) b.Rivet(V(s * 0.006f, y, 0), X * s, 0.013f, Iron.Lightened(0.2f)); }
            }
            b.Lump(V(0, 0.27f, 0), V(0.15f, 0.06f, hl - 0.03f), Palette.Hex("#c9a465"), seed, N(2, 1), 0.1f);
            for (int i = 0; i < 9; i++)
            {
                var p = V(0.2f * (H(seed, i) - 0.5f), 0.32f, -0.5f + i * 0.125f);
                switch (i % 4)
                {
                    case 0: Fruit(b, p, 0.048f, Apple, i); break;
                    case 1: Carrot(b, p + V(-0.09f, 0.0f, 0), V(1, 0.12f, H(seed, 30 + i) - 0.5f), 0.17f, i); break;
                    case 2: Turn(b, p - Y * 0.045f, Palette.Hex("#efe3ee"), 9, 0, 0, 0.035f, 0.015f, 0.046f, 0.04f); Turn(b, p - Y * 0.045f, Palette.Hex("#a05aa0"), 9, 0.046f, 0.04f, 0.04f, 0.075f, 0, 0.09f); for (int k = 0; k < N(3, 1); k++) b.Blade(p + Y * 0.04f, p + D(k * 2.1f) * 0.06f + Y * 0.12f, 0.014f, LeafDk, 0.2f, 1); break;
                    default: CabbageHead(b, p - Y * 0.01f, 0.06f, i); break;
                }
            }
        }

        /// <summary>A patch of churned mud for the pigs to roll in: a rim pushed up round it, puddles that shine, prints of trotters
        /// (flat, lies on the ground).</summary>
        internal static void MudWallow(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var mud = Pick(color, Mud); var wet = mud.Darkened(0.32f); int m = N(26, 12); float ph = H(seed, 1) * Mathf.Tau;
            float R(float a, float r) => r * (1f + 0.12f * (0.6f * Mathf.Sin(a * 3f + ph) + 0.4f * Mathf.Sin(a * 5f + ph * 1.7f)));
            float[] rs = { 1.28f, 1.17f, 1.06f, 0.92f, 0.6f, 0.25f, 0f }, ys = { -0.05f, 0.045f, 0.075f, 0.03f, 0.022f, 0.026f, 0.024f }; var g = new Vector3[7, m];
            for (int i = 0; i < 7; i++) for (int j = 0; j < m; j++) { float a = Mathf.Tau * j / m, r = R(a, rs[i]); g[i, j] = V(Mathf.Cos(a) * r, ys[i] + (i is 1 or 2 && Rich ? 0.035f * H(seed + i, j) : i is 4 or 5 ? 0.02f * (H(seed + i, j) - 0.5f) : 0f), Mathf.Sin(a) * r * 0.85f); }
            using (b.Of(Finish.Clay)) b.Grid(g, mud, wrapU: true, inside: (i, j) => g[i, j] - Y - D(Mathf.Tau * j / m) * (i < 2 ? 0.6f : 0f), colorAt: (i, j) => Vary(i > 2 ? mud.Darkened(0.13f) : mud, seed + i, j, 0.14f));
            // puddles
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.2f + ph; var c = D(a) * V(0.46f, 0, 0.4f) + Y * 0.045f; float r = 0.26f + 0.14f * H(seed, 10 + k); int q = N(14, 8); var o = new Vector3[q]; var o2 = new Vector3[q];
                for (int j = 0; j < q; j++) { float t = Mathf.Tau * j / q; var d = D(t) * V(1f, 0, 0.78f) * (r * (1f + 0.13f * Mathf.Sin(t * 3f + k) + 0.06f * Mathf.Sin(t * 5f))); o[j] = c + d * 1.13f - Y * 0.004f; o2[j] = c + d; }
                b.Fan(wet.Darkened(0.1f), Y, o); using (b.Of(Finish.Gloss)) b.Fan(Palette.Hex("#6b5d52").Lerp(Water, 0.22f), Y, o2);
            }
            if (!Rich) return;
            // trotters: two toes each, going round
            for (int k = 0; k < 14; k++) { float a = k * 0.45f + ph, r = 0.72f + 0.1f * ((k & 1) * 2 - 1); var c = D(a) * r * V(1, 0, 0.85f) + Y * 0.05f; var w = D(a + 1.57f); var s = w.Cross(Y); foreach (int t in Sides) b.Fan(wet, Y, [c + s * (0.012f * t) - w * 0.03f, c + s * (0.04f * t) - w * 0.02f, c + s * (0.034f * t) + w * 0.025f, c + s * (0.014f * t) + w * 0.045f]); }
            for (int k = 0; k < 9; k++) { float a = k * 0.7f + ph; Tuft(b, D(a) * R(a, 1.27f) * V(1, 0, 0.85f), 0.17f, seed + k); }
        }
    }
}
