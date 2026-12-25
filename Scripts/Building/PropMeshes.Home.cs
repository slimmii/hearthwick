// The bedroom's and the living room's furniture, tables and seats: joiner's work with turned posts, carved crests, framed and
// painted panels, patchwork and stuffed cushions (sketched in tools/blender_sketch/proplook.py, made with PropMeshes.Kit.cs).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        /// <summary>A turned post from a to c, whichever way it leans.</summary>
        static void Post(MeshBuilder b, Vector3 a, Vector3 c, float r, Color col, int seg = 8)
        {
            var d = c - a; float h = d.Length(); d /= h;
            var side = Y.Cross(d);
            var q = side.LengthSquared() < 1e-8f ? Quaternion.Identity : new Quaternion(side.Normalized(), Y.AngleTo(d));
            using (b.PushXf(new Transform3D(new Basis(q), a))) b.TurnedPost(Vector3.Zero, h, r, col, seg);
        }

        static void BunFoot(MeshBuilder b, Vector3 p, float r, float h, Color c) => Turn(b, p, c, 9, r * 0.55f, 0, r, h * 0.35f, r * 0.95f, h * 0.7f, r * 0.55f, h);

        // ------------------------------------------------------------------ bedroom / living

        static void BedImpl(MeshBuilder b, int color, float w, int pillows)
        {
            float back = T - 0.14f, front = -T + 0.18f, zq = (back + front) * 0.5f;
            var quilt = Pick(color, Palette.Fabric[6]);
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = wood.Lightened(0.1f), paint = Patchwork(quilt)[2].Darkened(0.12f);
            // rails with panels, four turned posts with brass knobs
            foreach (int s in Sides)
            {
                float x = s * (w * 0.5f + 0.03f);
                b.RoundBox(V(s * (w * 0.5f - 0.03f), 0.3f, zq), V(0.09f, 0.24f, back - front - 0.1f), 0.03f, wood, 1);
                Turned(b, V(x, 0, back - 0.07f), 1.18f, 0.075f, dk, Brass);
                Turned(b, V(x, 0, front + 0.06f), 0.74f, 0.07f, dk, Brass);
                if (Rich) for (int k = -1; k <= 1; k++) Panel(b, V(s * (w * 0.5f + 0.015f), 0.3f, zq + k * 0.8f), Vector3.Back, X * s, 0.7f, 0.17f, li, wood.Darkened(0.12f), 0.03f, 0.015f);
            }
            Crest(b, w, 0.25f, 0.92f, back - 0.115f, back - 0.03f, wood);
            Crest(b, w, 0.12f, 0.56f, front + 0.02f, front + 0.1f, wood, 0.13f, false);
            if (Rich)
            {
                float z = back - 0.117f;
                foreach (int s in Sides) Panel(b, V(s * 0.31f * w, 0.74f, z), X, Fwd, w * 0.28f, 0.3f, li, wood.Darkened(0.1f), 0.032f);
                Panel(b, V(0, 0.79f, z), X, Fwd, w * 0.3f, 0.4f, li, paint, 0.035f);
                Rosette(b, V(0, 0.8f, z - 0.026f), X, Fwd, Mathf.Min(0.13f, w * 0.085f), Linen);
            }
            Panel(b, V(0, 0.36f, front + 0.018f), X, Fwd, w * 0.86f, 0.26f, li, paint, 0.035f);
            for (int k = 0, m = w > 1.5f ? 5 : 3; k < m; k++) Rosette(b, V((k - (m - 1) * 0.5f) * w * 0.78f / m, 0.36f, front - 0.008f), X, Fwd, 0.078f, k % 2 == 0 ? Linen : Palette.Hex("#f2c14e"));
            // the mattress, the quilt hanging over both sides, a sheet folded back over it, pillows
            float q0 = front + 0.13f, q1 = back - 0.74f, hw = w * 0.5f + 0.02f;
            b.RoundBox(V(0, 0.46f, zq + 0.02f), V(w - 0.1f, 0.2f, back - front - 0.24f), 0.07f, Linen, 1);
            Quilt(b, hw, 0.565f, q0, q1, quilt);
            using (b.Of(Finish.Cloth))
            {
                // (lying on the quilt, its hem embroidered, rucked a little)
                int m = N(18, 6);
                var g = new Vector3[m + 1, 5];
                for (int i = 0; i <= m; i++)
                {
                    float t = 2f * i / m - 1f, at = Mathf.Abs(t), over = Mathf.Max(0f, at - 0.8f) / 0.2f;
                    float x = Mathf.Sign(t) * (Mathf.Min(at / 0.8f, 1f) * (hw - 0.05f) + 0.075f * Mathf.Sqrt(over)), y = 0.6f - 0.2f * over * over - 0.02f * over;
                    for (int j = 0; j < 5; j++)
                    {
                        float q = j / 4f, wave = Rich ? 0.012f * Mathf.Sin(i * 1.9f) : 0f;
                        g[i, j] = V(x, y + (j is 0 or 4 ? -0.012f : 0.012f) + (j == 2 ? 0.01f : 0f), q1 - 0.14f + 0.26f * q + (j == 0 ? wave : 0f));
                    }
                }
                b.Grid(g, Linen, inside: (_, _) => V(0, 0.2f, q1), doubleSided: true, colorAt: (_, j) => j == 1 && Rich ? Linen.Lerp(quilt, 0.55f) : Linen);
            }
            for (int i = 0; i < pillows; i++)
            {
                float x = pillows == 1 ? 0f : (i * 2 - 1) * w * 0.24f, pw = pillows == 1 ? w - 0.3f : w * 0.45f;
                using (b.PushXf(Rot(X, -9f, V(x, 0.615f, back - 0.41f)))) Cushion(b, Vector3.Zero, pw, 0.2f, 0.5f, Linen, quilt);
            }
        }

        static void Chest(MeshBuilder b, int color, int seed)
        {
            float zc = Back1 - 0.32f, fz = zc - 0.285f;
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = wood.Lightened(0.1f), paint = Pick(color, Barn);
            foreach (int sx in Sides) foreach (int sz in Sides) BunFoot(b, V(sx * 0.44f, 0, zc + sz * 0.24f), 0.075f, 0.08f, dk);
            b.RoundBox(V(0, 0.105f, zc), V(1.06f, 0.07f, 0.65f), 0.025f, dk, 1);
            b.Box(V(0, 0.29f, zc), V(0.98f, 0.34f, 0.57f), wood);
            for (int k = -1; k <= 1; k++)
            {
                Panel(b, V(k * 0.325f, 0.295f, fz - 0.002f), X, Fwd, 0.31f, 0.3f, li, paint, 0.04f, 0.028f);
                if (k != 0) Posy(b, V(k * 0.325f, 0.275f, fz - 0.024f), X, Fwd, 0.13f, Linen, Palette.Hex("#f2c14e"));
            }
            foreach (int s in Sides)
            {
                Panel(b, V(s * 0.492f, 0.295f, zc), Vector3.Back, X * s, 0.54f, 0.3f, li, paint, 0.05f, 0.022f);
                Rod(b, 0.014f, Iron, V(s * 0.51f, 0.33f, zc - 0.09f), V(s * 0.565f, 0.3f, zc - 0.07f), V(s * 0.565f, 0.3f, zc + 0.07f), V(s * 0.51f, 0.33f, zc + 0.09f));
            }
            b.RoundBox(V(0, 0.48f, zc), V(1.06f, 0.05f, 0.65f), 0.02f, dk, 1);
            // a lid of staves, strapped with iron
            int n = N(9, 4);
            Vector3 P(float x, int i, float o) { float a = Mathf.Pi * i / n; return V(x, 0.505f + (0.2f + o) * Mathf.Sin(a), zc - (0.315f + o) * Mathf.Cos(a)); }
            Span<Vector3> end = stackalloc Vector3[n + 1];
            using (b.Of(Finish.Wood))
            {
                for (int i = 0; i < n; i++) b.Fan(Vary(i % 2 == 0 ? paint : paint.Darkened(0.06f), seed, i, 0.1f), (P(0, i, 0) + P(0, i + 1, 0)) * 0.5f - V(0, 0.4f, zc), [P(-0.52f, i, 0), P(0.52f, i, 0), P(0.52f, i + 1, 0), P(-0.52f, i + 1, 0)]);
                foreach (int s in Sides) { for (int i = 0; i <= n; i++) end[i] = P(s * 0.52f, i, 0); b.Fan(li, X * s, end); }
            }
            foreach (float x in new[] { -0.5f, -0.24f, 0.24f, 0.5f })
            {
                var path = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) path[i] = P(x, i, 0.006f);
                b.Sweep(path, Same(0.032f, n + 1), Same(0.011f, n + 1), Iron, 4, n: 4f, roundCaps: false);
                if (!Rich) continue;
                for (int i = 1; i < n; i += 3) { var q = P(x, i, 0.016f); b.Rivet(q, (q - V(x, 0.45f, zc)).Normalized(), 0.015f, Iron.Lightened(0.2f)); }
                if (Mathf.Abs(x) < 0.4f) b.Slab(V(x, 0.36f, fz - 0.03f), X, Fwd, V(0.05f, 0.3f, 0.012f), Iron, true);
            }
            foreach (int s in Sides) if (Rich) foreach (float y in new[] { 0.15f, 0.44f }) b.Box(V(s * 0.488f, y, fz + 0.012f), V(0.07f, 0.06f, 0.09f), Iron);
            // a brass lock with its keyhole and hasp
            b.Slab(V(0, 0.41f, fz - 0.034f), X, Fwd, V(0.15f, 0.17f, 0.02f), Brass, true);
            b.Slab(V(0, 0.51f, fz - 0.042f), X, Fwd, V(0.07f, 0.1f, 0.02f), Brass.Lightened(0.1f), true);
            b.Fan(Palette.Ink, Fwd, [V(-0.013f, 0.43f, fz - 0.046f), V(0.013f, 0.43f, fz - 0.046f), V(0.02f, 0.36f, fz - 0.046f), V(-0.02f, 0.36f, fz - 0.046f)]);
        }

        static void Wardrobe(MeshBuilder b, int color, int seed)
        {
            const float d = 0.56f; float zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = wood.Lightened(0.1f), door = Pick(color, Teal);
            foreach (int sx in Sides) foreach (int sz in Sides) BunFoot(b, V(sx * 0.53f, 0, zc + sz * 0.2f), 0.065f, 0.12f, dk);
            b.RoundBox(V(0, 0.18f, zc), V(1.28f, 0.13f, d + 0.05f), 0.04f, dk, 1);
            b.Box(V(0, 1.05f, zc + 0.02f), V(1.14f, 1.7f, d - 0.04f), wood);
            foreach (int s in Sides)
            {
                b.RoundBox(V(s * 0.575f, 1.05f, fz + 0.04f), V(0.085f, 1.64f, 0.1f), 0.03f, dk, 1);
                if (Rich) Turn(b, V(s * 0.575f, 0.27f, fz - 0.01f), li, 8, 0.035f, 0, 0.035f, 0.1f, 0.02f, 0.13f, 0.026f, 0.7f, 0.02f, 1.4f, 0.035f, 1.43f, 0.035f, 1.55f);
                for (int k = 0; k < 2; k++) if (Rich) Panel(b, V(s * 0.572f, k == 0 ? 0.62f : 1.42f, zc + 0.03f), Vector3.Back, X * s, 0.44f, k == 0 ? 0.68f : 0.8f, li, wood.Darkened(0.06f), 0.05f, 0.016f);
                float x = s * 0.268f;
                Panel(b, V(x, 1.42f, fz - 0.006f), X, Fwd, 0.52f, 0.84f, li, door, 0.07f, 0.035f);
                Panel(b, V(x, 0.63f, fz - 0.006f), X, Fwd, 0.52f, 0.72f, li, door, 0.07f, 0.035f);
                Posy(b, V(x, 1.34f, fz - 0.034f), X, Fwd, 0.29f, Palette.Hex("#d9553f"), Linen);
                Rosette(b, V(x, 0.63f, fz - 0.034f), X, Fwd, 0.085f, Linen);
                if (Rich) for (int q = 0; q < 4; q++) BuildingMesher.LeafOn(b, V(x, 0.63f, fz - 0.034f) + (X * (q % 2 * 2 - 1) + Y * (q / 2 * 2 - 1)).Normalized() * 0.085f, X * (q % 2 * 2 - 1) + Y * (q / 2 * 2 - 1), Fwd, 0.08f, Palette.Leaf);
                Knob(b, V(s * 0.045f, 1.02f, fz - 0.04f), 0.026f);
                if (Rich) foreach (float y in new[] { 1.72f, 0.42f }) Hinge(b, V(s * 0.52f, y, fz - 0.045f), -s, 0.2f);
            }
            Cornice(b, 1.89f, zc, 1.2f, d, dk, wood);
            Cresting(b, 1.12f, 2.055f, fz + 0.03f, fz + 0.09f, wood);
        }

        /// <summary>A set of shelves against the wall, w wide and d deep, at the heights in levels: panelled sides, turned columns in
        /// front, boards behind, a carved crest on top.</summary>
        static void ShelfFrame(MeshBuilder b, Color wood, float w, float d, float[] levels)
        {
            float zc = Back1 - d * 0.5f, h = levels[^1] + 0.035f, fz = zc - d * 0.5f; Color dk = wood.Darkened(0.24f), li = wood.Lightened(0.1f);
            foreach (int s in Sides)
            {
                b.Box(V(s * (w * 0.5f - 0.03f), h * 0.5f + 0.02f, zc + 0.02f), V(0.05f, h - 0.04f, d - 0.05f), wood);
                if (Rich)
                {
                    for (int k = 0; k < 2; k++) Panel(b, V(s * (w * 0.5f - 0.005f), h * (0.27f + 0.48f * k), zc + 0.02f), Vector3.Back, X * s, d - 0.06f, h * 0.44f, li, wood.Darkened(0.08f), 0.045f, 0.014f);
                    float y = levels[0] + 0.04f, m = h - y - 0.1f;
                    Turn(b, V(s * (w * 0.5f - 0.035f), y, fz + 0.015f), li, 8, 0.042f, 0, 0.042f, 0.07f, 0.024f, 0.1f, 0.036f, 0.14f, 0.026f, 0.2f, 0.032f, m * 0.5f, 0.026f, m - 0.14f, 0.036f, m - 0.09f, 0.024f, m - 0.05f, 0.042f, m - 0.02f, 0.042f, m + 0.02f);
                }
                BunFoot(b, V(s * (w * 0.5f - 0.07f), 0, fz + 0.07f), 0.06f, 0.07f, dk);
            }
            Palings(b, V(0, h * 0.5f + 0.02f, Back1 - 0.025f), X, Fwd, w - 0.08f, h - 0.06f, 0.03f, 6, dk, 3);
            for (int i = 0; i < levels.Length - 1; i++)
            {
                if (i == 0) b.RoundBox(V(0, levels[0] - 0.02f, zc), V(w + 0.05f, 0.1f, d + 0.04f), 0.025f, dk, 1);
                else { b.Box(V(0, levels[i] + 0.005f, zc + 0.01f), V(w - 0.1f, 0.05f, d - 0.03f), wood); if (Rich) b.RoundBox(V(0, levels[i] + 0.004f, fz + 0.018f), V(w - 0.09f, 0.062f, 0.03f), 0.012f, li, 1); }
            }
            Cornice(b, h - 0.06f, zc, w, d, dk, wood);
            Cresting(b, w - 0.12f, h + 0.105f, fz + 0.02f, fz + 0.07f, wood, 0.15f);
        }

        static void Bookshelf(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 1);
            var wood = Pick(color, Palette.Wood);
            float w = 1.2f, d = 0.42f;
            var levels = new[] { 0.1f, 0.56f, 1.02f, 1.48f, 1.94f };
            ShelfFrame(b, wood, w, d, levels);
            for (int l = 0; l < 4; l++)
            {
                float y0 = levels[l] + 0.03f;
                float x = -w * 0.5f + 0.1f, xmax = w * 0.5f - 0.1f;
                bool ornament = rnd.NextDouble() < 0.35;
                float ornamentX = Rf(rnd, -0.3f, 0.3f);
                while (x < xmax)
                {
                    if (ornament && x > ornamentX && x < ornamentX + 0.25f)
                    {
                        var at = V(x + 0.09f, y0, Back1 - 0.2f);
                        if (rnd.Next(2) == 0) Jar(b, at, BookCols[rnd.Next(BookCols.Length)], 0.16f, 0.07f);
                        else { Pot(b, at, 0.062f, 0.11f, Terracotta); Leaves(b, at + V(0, 0.13f, 0), 0.075f, 0.09f, seed + l, 12, 0.06f); }
                        x += 0.2f;
                        ornament = false;
                        continue;
                    }
                    float bw = Rf(rnd, 0.06f, 0.11f), bh = Rf(rnd, 0.26f, 0.37f), bd = Rf(rnd, 0.24f, 0.31f);
                    if (rnd.NextDouble() < 0.06) { x += Rf(rnd, 0.05f, 0.12f); continue; }
                    if (x + bw > xmax) break;
                    var col = BookCols[rnd.Next(BookCols.Length)].Darkened(0.05f);
                    float zf = Back1 - 0.05f - bd;
                    if (x + bw > xmax - 0.12f && rnd.NextDouble() < 0.5)
                    {
                        // (the last book leans on its neighbour)
                        using (b.PushXf(Rot(Vector3.Back, -18f, V(x + 0.01f, y0, zf + bd * 0.5f)))) Book(b, V(bw * 0.5f, 0, 0), bw, bh, bd, col, true);
                        break;
                    }
                    Book(b, V(x + bw * 0.5f, y0, zf + bd * 0.5f), bw, bh, bd, col, rnd.NextDouble() < 0.6);
                    x += bw + 0.006f;
                }
            }
        }

        /// <summary>A book lying at p (the middle of its underside), its spine to -z.</summary>
        static void LyingBook(MeshBuilder b, Vector3 p, float w, float h, float d, Color c, float yaw)
        {
            using (b.PushXf(p, yaw)) using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(w * 0.5f, h * 0.5f, 0)))) Book(b, Vector3.Zero, h, w, d, c, true);
        }

        static void Quill(MeshBuilder b, Vector3 p, float yaw = 0f)
        {
            Turn(b, p, Palette.Ink, 9, 0, 0, 0.042f, 0, 0.046f, 0.025f, 0.03f, 0.05f, 0.026f, 0.066f, 0.034f, 0.07f, 0.02f, 0.066f);
            var way = D(yaw) * 0.35f + Y;
            Vector3 a = p + Y * 0.05f, t = a + way * 0.24f;
            b.Limb(a, t, 0.004f, 0.003f, Cream, 3);
            b.Blade(a + way * 0.06f, t + way * 0.05f + D(yaw) * 0.03f, 0.03f, Linen, 0.2f, 3);
        }

        static void Desk(MeshBuilder b, int color, int seed)
        {
            const float d = 0.6f; float zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            Color wood = Pick(color, Palette.Wood), dk = wood.Darkened(0.24f), li = wood.Lightened(0.12f);
            foreach (int sz in Sides) Turned(b, V(-0.55f, 0, zc + sz * 0.23f), 0.7f, 0.055f, dk);
            if (Rich) b.Beam(V(-0.55f, 0.12f, zc - 0.22f), V(-0.55f, 0.12f, zc + 0.22f), 0.045f, 0.045f, wood);
            // a pedestal of three drawers, the apron with one of its own
            b.Box(V(0.36f, 0.38f, zc), V(0.46f, 0.62f, d - 0.04f), wood);
            b.RoundBox(V(0.36f, 0.05f, zc), V(0.51f, 0.09f, d), 0.025f, dk, 1);
            for (int k = 0; k < 3; k++) { Panel(b, V(0.36f, 0.19f + 0.195f * k, fz + 0.018f), X, Fwd, 0.41f, 0.18f, li, wood.Darkened(0.06f), 0.028f, 0.022f); Knob(b, V(0.36f, 0.19f + 0.195f * k, fz), 0.022f); }
            b.Box(V(-0.22f, 0.63f, zc), V(0.72f, 0.12f, d - 0.08f), wood);
            Panel(b, V(-0.2f, 0.63f, fz + 0.038f), X, Fwd, 0.6f, 0.11f, li, wood.Darkened(0.06f), 0.022f, 0.02f); Knob(b, V(-0.2f, 0.63f, fz + 0.02f), 0.02f);
            Boards(b, V(0, 0.735f, zc), V(1.3f, 0.06f, d + 0.05f), 4, li, seed);
            // the gallery behind it: pigeonholes with letters, a shelf with books
            b.Box(V(0, 0.93f, Back1 - 0.02f), V(1.2f, 0.32f, 0.03f), dk);
            for (int k = 0; k < 5; k++) b.Box(V(-0.6f + 0.3f * k, 0.92f, Back1 - 0.09f), V(0.035f, 0.31f, 0.15f), wood);
            b.RoundBox(V(0, 1.085f, Back1 - 0.095f), V(1.28f, 0.04f, 0.19f), 0.015f, li, 1);
            for (int k = 0; k < 4; k++)
                for (int q = 0; q < N(3, 1); q++)
                    if (H(seed + k, q) < 0.8f) b.Slab(V(-0.45f + 0.3f * k + (q - 1) * 0.055f, 0.85f, Back1 - 0.1f), (X + Y * (0.18f * (H(seed + q, k) - 0.5f))).Normalized(), Fwd, V(0.02f, 0.15f + 0.05f * H(seed, q + k), 0.1f), q == 1 ? Cream : Linen, true);
            Cresting(b, 1.1f, 1.1f, Back1 - 0.05f, Back1 - 0.01f, wood, 0.12f);
            // an open book, a letter, ink and quill, a candle
            if (Rich)
                using (b.PushXf(V(-0.13f, 0.768f, zc - 0.08f), 9f))
                {
                    b.Box(V(0, 0.004f, 0), V(0.4f, 0.01f, 0.27f), BookCols[(seed & 0xff) % BookCols.Length]);
                    foreach (int s in Sides)
                    {
                        var g = new Vector3[2, 5];
                        for (int j = 0; j < 5; j++) { float t = j / 4f; for (int i = 0; i < 2; i++) g[i, j] = V(s * 0.19f * t, 0.012f + 0.03f * Mathf.Sin(Mathf.Pi * Mathf.Pow(t, 0.6f)) + 0.004f, (i * 2 - 1) * 0.125f); }
                        b.Grid(g, Linen, inside: (_, _) => V(0, -1, 0));
                        for (int k = 0; k < 5; k++) b.Fan(Palette.Ink.Lightened(0.4f), Y, [V(s * 0.07f, 0.0455f, 0.085f - k * 0.04f), V(s * 0.155f, 0.036f, 0.085f - k * 0.04f), V(s * 0.155f, 0.036f, 0.077f - k * 0.04f), V(s * 0.07f, 0.0455f, 0.077f - k * 0.04f)]);
                    }
                }
            else b.Box(V(-0.12f, 0.782f, zc - 0.06f), V(0.3f, 0.02f, 0.22f), Linen);
            Quill(b, V(0.2f, 0.766f, zc + 0.05f), 0.5f);
            Candle(b, V(-0.5f, 0.766f, zc + 0.06f));
            LyingBook(b, V(0.42f, 0.766f, zc + 0.02f), 0.17f, 0.05f, 0.24f, BookCols[(seed & 0xff) % BookCols.Length], 14f);
            LyingBook(b, V(0.42f, 0.817f, zc + 0.02f), 0.15f, 0.045f, 0.22f, BookCols[((seed & 0xff) + 4) % BookCols.Length], -8f);
        }

        static void Fireplace(MeshBuilder b, int color, int seed)
        {
            float zb = Back1, fz = zb - 0.66f; Color? tint = color >= 0 ? Pick(color, Palette.Stone) : null;
            Color core = tint is { } tc ? Rubble.Lerp(tc.Darkened(0.35f), 0.6f) : Rubble, oak = Palette.Wood;
            Span<float> rows = [0.12f, 0.36f, 0.58f, 0.8f, 1.02f, 1.24f];
            b.Box(V(0, 0.65f, zb - 0.02f), V(1.3f, 1.2f, 0.04f), Soot);
            foreach (int s in Sides)
            {
                b.Box(V(s * 0.84f, 0.66f, zb - 0.32f), V(0.52f, 1.12f, 0.62f), core);
                b.Fan(Soot.Lightened(0.05f), X * -s, [V(s * 0.578f, 0.12f, fz + 0.03f), V(s * 0.578f, 0.12f, zb), V(s * 0.578f, 1.22f, zb), V(s * 0.578f, 1.22f, fz + 0.03f)]);
                if (!Rich) continue;
                BuildingMesher.StoneRun(b, t => (V(s * 0.84f - 0.27f + t, 0, fz + 0.01f), X, Fwd), 0f, 0.54f, rows, 30 + s, 0.05f, tint: tint);
                BuildingMesher.StoneRun(b, t => (V(s * 1.09f, 0, (s < 0 ? zb : fz) - s * -t), Vector3.Back * s, X * s), 0f, 0.64f, rows, 34 + s, 0.04f, tint: tint);
            }
            ArchStones(b, V(0, 0.62f, 0), 0.58f, 0.24f, 9, fz - 0.045f, zb, 41, tint: tint);
            b.Box(V(0, 1.34f, zb - 0.3f), V(2.1f, 0.22f, 0.58f), core);
            // the breast draws in over the mantel, plastered between quoins
            var plaster = tint is { } tp ? PlasterC.Lerp(tp, 0.25f) : PlasterC;
            var g = new Vector3[4, 4];
            for (int i = 0; i < 4; i++)
            {
                float hw = i switch { 0 => 1f, 1 => 0.8f, 2 => 0.64f, _ => 0.6f }, y = i switch { 0 => 1.62f, 1 => 1.95f, 2 => 2.26f, _ => 2.62f }, z0 = fz + (i switch { 0 => 0.1f, 1 => 0.2f, 2 => 0.26f, _ => 0.28f });
                g[i, 0] = V(-hw, y, zb); g[i, 1] = V(-hw, y, z0); g[i, 2] = V(hw, y, z0); g[i, 3] = V(hw, y, zb);
            }
            using (b.Of(Finish.Clay))
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) b.Fan(Tone(plaster, 0.03f * (1 - i)), j switch { 0 => -X, 1 => Fwd, _ => X }, [g[i, j], g[i, j + 1], g[i + 1, j + 1], g[i + 1, j]]);
            if (Rich) foreach (int s in Sides) BuildingMesher.Quoins(b, V(s * 0.6f, 0, fz + 0.28f), s, -1, 2.28f, 2.62f, 5 + s);
            b.RoundBox(V(0, 2.65f, zb - 0.2f), V(1.34f, 0.08f, 0.46f), 0.025f, tint?.Darkened(0.1f) ?? Palette.Stone, 1);
            if (Rich) b.Arms(V(0, 2.0f, fz + 0.19f), X, V(0, 0.3f, -1).Normalized(), 0.36f, Dusk);
            // the mantel: a carved beam on brackets
            b.RoundBox(V(0, 1.52f, fz + 0.12f), V(2.36f, 0.17f, 0.5f), 0.05f, oak, 2);
            b.RoundBox(V(0, 1.625f, fz + 0.1f), V(2.42f, 0.05f, 0.56f), 0.02f, oak.Lightened(0.1f), 1);
            foreach (int s in Sides)
            {
                b.Sweep(new[] { V(s * 0.9f, 1.12f, fz - 0.02f), V(s * 0.9f, 1.2f, fz - 0.07f), V(s * 0.9f, 1.34f, fz - 0.08f), V(s * 0.9f, 1.46f, fz - 0.14f) }, Same(0.08f, 4), new[] { 0.03f, 0.05f, 0.05f, 0.06f }, oak, N(8, 4), n: 3f);
                foreach (int q in Sides) b.Scroll(V(s * 0.9f + q * 0.085f, 1.3f, fz - 0.06f), Fwd, Y, 0.055f, 0.01f, 0, 1.4f, 0.012f, oak.Lightened(0.15f), 12);
            }
            for (int k = -2; k <= 2; k++) Rosette(b, V(k * 0.36f, 1.52f, fz - 0.132f), X, Fwd, 0.06f, Palette.Hex("#e9d3a6"));
            // the hearthstone
            b.Box(V(0, 0.05f, fz + 0.14f), V(2.36f, 0.1f, 1.02f), core);
            Flags(b, V(0, 0.14f, fz + 0.13f), 2.4f, 0.09f, 1.06f, 6, tint?.Darkened(0.05f) ?? Palette.Stone.Lightened(0.02f), 52);
            // logs on the fire dogs, a pot on the crane, candles and a jug on the mantel
            foreach (int s in Sides)
            {
                Rod(b, 0.02f, Iron, V(s * 0.3f, 0.14f, fz - 0.06f), V(s * 0.3f, 0.3f, fz - 0.04f), V(s * 0.3f, 0.42f, fz - 0.08f));
                b.Sphere(V(s * 0.3f, 0.45f, fz - 0.09f), 0.036f, Brass, N(6, 4), N(8, 5));
                b.Beam(V(s * 0.3f, 0.23f, fz - 0.05f), V(s * 0.3f, 0.21f, zb - 0.1f), 0.03f, 0.03f, Iron);
            }
            var bark = Palette.Hex("#6b4630");
            Log(b, V(-0.43f, 0.29f, fz + 0.12f), V(0.42f, 0.3f, fz + 0.16f), 0.08f, bark, 3);
            Log(b, V(-0.4f, 0.29f, fz + 0.32f), V(0.44f, 0.29f, fz + 0.28f), 0.075f, bark.Darkened(0.1f), 4);
            Log(b, V(-0.36f, 0.42f, fz + 0.26f), V(0.38f, 0.41f, fz + 0.17f), 0.07f, bark.Lightened(0.05f), 5);
            Flame(b, V(0, 0.36f, fz + 0.2f), 1.25f); Flame(b, V(-0.24f, 0.34f, fz + 0.16f), 0.8f); Flame(b, V(0.25f, 0.34f, fz + 0.2f), 0.9f);
            Embers(b, V(0, 0.14f, fz + 0.2f), 0.4f, 0.17f, 14, seed);
            if (Rich)
            {
                b.Pipe(new[] { V(0.5f, 0.5f, zb - 0.1f), V(0.5f, 1.06f, zb - 0.14f), V(0.34f, 1.1f, fz + 0.32f), V(0.26f, 1.09f, fz + 0.2f) }, 0.016f, Iron, 8, 6);
                KettleAt(b, V(0.26f, 0.76f, fz + 0.2f), 0.13f, Iron, 1.09f);
            }
            Candle(b, V(-1.0f, 1.65f, fz + 0.05f), 0.2f); Candle(b, V(-0.86f, 1.65f, fz + 0.1f), 0.12f); Candle(b, V(1.02f, 1.65f, fz + 0.05f), 0.16f);
            Pot(b, V(0.72f, 1.65f, fz + 0.06f), 0.066f, 0.13f, Dusk);
            if (Rich) for (int k = 0; k < 5; k++) Bloom(b, V(0.72f, 1.75f, fz + 0.06f) + D(k * 2.4f) * 0.03f, 0.13f + 0.04f * (k % 3), FieldFlowers[k % 6], 0, k + seed % 7);
            using (b.PushXf(Rot(X, -78f, V(-0.62f, 1.755f, fz + 0.12f)))) Plate(b, Vector3.Zero, 0.11f);
            LyingBook(b, V(0.42f, 1.65f, fz + 0.06f), 0.13f, 0.045f, 0.2f, Barn, 20f);
        }

        /// <summary>An iron pot with its bail, on p, r wide, hanging from the height y.</summary>
        static void KettleAt(MeshBuilder b, Vector3 p, float r, Color c, float y)
        {
            Turn(b, p, c, 14, 0, 0, r * 0.66f, r * 0.08f, r, r * 0.5f, r, r * 0.86f, r * 0.78f, r * 1.26f, r * 0.92f, r * 1.4f, r * 0.8f, r * 1.36f, 0, r * 1.2f);
            Rod(b, r * 0.07f, Iron, p + V(-r * 0.88f, r * 1.3f, 0), p + V(-r * 0.6f, r * 1.8f, 0), p + V(0, r * 2f, 0), p + V(r * 0.6f, r * 1.8f, 0), p + V(r * 0.88f, r * 1.3f, 0));
            if (y > p.Y + r * 2f) b.Cylinder(p + Y * (r * 2f), V(p.X, y, p.Z), 0.009f, 0.009f, Iron, 4, false, false);
        }

        static void SpinningWheel(MeshBuilder b, int color, int seed)
        {
            Color wd = Palette.Wood, wl = Palette.WoodLight, dk = Palette.WoodDark, yarn = Pick(color, Palette.Fabric[8]);
            // the slanting bench on three turned legs
            using (b.PushXf(Rot(X, -8f, V(0, 0.38f, 0.08f)))) { b.RoundBox(Vector3.Zero, V(0.27f, 0.075f, 0.94f), 0.03f, wd, 2); if (Rich) foreach (int s in Sides) b.Box(V(s * 0.125f, 0.043f, 0), V(0.02f, 0.014f, 0.86f), wl); }
            Post(b, V(-0.17f, 0, -0.35f), V(-0.08f, 0.35f, -0.25f), 0.045f, dk); Post(b, V(0.17f, 0, -0.35f), V(0.08f, 0.35f, -0.25f), 0.045f, dk); Post(b, V(0, 0, 0.55f), V(0, 0.42f, 0.45f), 0.045f, dk);
            var hub = V(0, 0.76f, -0.18f);
            foreach (int s in Sides) Turned(b, V(s * 0.085f, 0.36f, -0.17f), 0.42f, 0.03f, dk, wl, 8);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -Mathf.Pi * 0.5f), hub))) CartWheel(b, 0.39f, 0.055f, N(12, 7), wl, false);
            Rod(b, 0.012f, Iron, hub - X * 0.13f, hub + X * 0.13f);
            // the treadle and its crank
            b.RoundBox(V(0, 0.045f, -0.27f), V(0.24f, 0.028f, 0.32f), 0.01f, wd, 1);
            Rod(b, 0.009f, dk, V(0.05f, 0.05f, -0.2f), V(0.12f, 0.4f, -0.17f), V(0.12f, 0.72f, -0.15f));
            // the flyer with its bobbin of yarn, the distaff dressed with wool, the drive band
            foreach (int s in Sides) Turned(b, V(s * 0.12f, 0.42f, 0.3f), 0.24f, 0.022f, dk, wl, 7);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -Mathf.Pi * 0.5f), V(0, 0.6f, 0.3f))))
                Turn(b, Vector3.Zero, yarn, 11, 0.012f, -0.1f, 0.05f, -0.095f, 0.05f, -0.08f, 0.03f, -0.075f, 0.05f, -0.03f, 0.055f, 0.01f, 0.035f, 0.07f, 0.05f, 0.08f, 0.05f, 0.095f, 0.012f, 0.1f);
            Turned(b, V(0, 0.44f, 0.5f), 0.42f, 0.024f, wd, null, 7);
            Turn(b, V(0, 0.78f, 0.5f), Linen, N(12, 7), 0.02f, 0, 0.075f, 0.05f, 0.105f, 0.14f, 0.09f, 0.25f, 0.045f, 0.34f, 0, 0.38f);
            if (Rich) { for (int k = 0; k < 9; k++) b.Lump(V(0, 0.84f + 0.027f * k, 0.5f) + D(k * 2.4f) * (0.08f - 0.004f * k), 0.035f, Linen.Darkened(0.03f * (k % 3)), k, 0, 0.1f); Ring(b, V(0, 0.93f, 0.5f), 0.108f, 0.01f, yarn, 12, 4); }
            Rod(b, 0.0045f, Cream, hub + V(0.02f, 0.385f, 0.02f), V(0.02f, 0.652f, 0.3f)); Rod(b, 0.0045f, Cream, hub + V(0.02f, -0.36f, 0.14f), V(0.02f, 0.55f, 0.3f));
            Rod(b, 0.005f, yarn, V(-0.02f, 0.655f, 0.3f), V(0, 0.76f, 0.4f), V(0, 0.86f, 0.42f));
        }

        static void PottedPlant(MeshBuilder b, int color, int seed)
        {
            Pot(b, Vector3.Zero, 0.23f, 0.44f, Pick(color, Terracotta));
            // broad leaves that arch over the rim in rings, a ribbed light vein down each, a few flowers over them
            int n = N(22, 9), sd = seed & 0xffff;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, a = i * 2.4f + sd, up = 0.35f + 1.05f * t, ln = 0.5f - 0.12f * t + 0.07f * H(sd, i), w = 0.085f - 0.02f * t;
                Vector3 o = D(a), s = o.Cross(Y), p = V(0, 0.4f, 0) + o * 0.05f;
                var c = Vary(i % 3 == 0 ? Palette.LeafDark : Palette.Leaf, sd, i, 0.18f).Lightened(0.08f * t);
                const int m = 5;
                var g = new Vector3[m, 3];
                for (int k = 0; k < m; k++)
                {
                    float q = k / (m - 1f), ww = w * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, 0.12f + q * 0.88f));
                    var at = p + o * (ln * q * (0.45f + 0.55f * q * (1.3f - up * 0.6f))) + Y * (ln * (up * q * 1.25f - 0.95f * q * q * (1.25f - 0.6f * t)));
                    g[k, 0] = at - s * ww + Y * (ww * 0.45f); g[k, 1] = at; g[k, 2] = at + s * ww + Y * (ww * 0.45f);
                }
                b.Grid(g, c, inside: (_, _) => V(0, -0.4f, 0), doubleSided: true, colorAt: (_, j) => j == 1 ? c.Lightened(0.22f) : c, backColorAt: (_, _) => c.Darkened(0.1f));
            }
            for (int k = 0; k < N(5, 2); k++)
            {
                var top = V(0, 0.86f + 0.07f * H(sd + 5, k), 0) + D(k * 2.4f + sd) * (0.06f + 0.05f * k * 0.5f);
                b.Limb(V(0, 0.42f, 0), top, 0.012f, 0.008f, Palette.LeafDark, 4);
                BuildingMesher.Blossom(b, top, (Y + D(k * 2.4f + sd) * 0.6f).Normalized(), 0.075f, color >= 0 && Pick(color, Terracotta).Luminance < 0.4f ? Linen : FieldFlowers[(sd + k / 2) % 6], k);
            }
        }

        static void LanternStand(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodDark);
            // three carved feet, a turned stem that swells between its rings, a scrolled collar under the lantern
            for (int k = 0; k < 3; k++)
            {
                var o = D(Mathf.Tau * k / 3f - Mathf.Pi * 0.5f);
                Loft(b, wood, 8, new[] { o * 0.03f + Y * 0.3f, o * 0.13f + Y * 0.27f, o * 0.2f + Y * 0.13f, o * 0.28f + Y * 0.04f, o * 0.33f + Y * 0.05f }, new[] { 0.045f, 0.045f, 0.034f, 0.036f, 0.028f }, 0.8f);
                b.Scroll(o * 0.17f + Y * 0.33f, o, Y, 0.045f, 0.01f, -1.2f, 1.2f, 0.01f, Brass, 10, 4);
            }
            Turn(b, Vector3.Zero, wood, 12, 0, 0.14f, 0.05f, 0.15f, 0.07f, 0.2f, 0.05f, 0.25f, 0.075f, 0.32f, 0.085f, 0.36f, 0.05f, 0.4f, 0.042f, 0.44f, 0.058f, 0.62f, 0.042f, 0.82f, 0.036f, 0.88f, 0.07f, 0.92f, 0.07f, 0.95f, 0.036f, 0.98f, 0.05f, 1.05f, 0.07f, 1.12f);
            Turn(b, Vector3.Zero, Brass, 12, 0.07f, 1.1f, 0.12f, 1.13f, 0.165f, 1.2f, 0.17f, 1.22f, 0, 1.22f);
            if (Rich) foreach (float y in new[] { 0.41f, 0.865f }) Ring(b, V(0, y, 0), 0.044f, 0.012f, Brass, 10, 5);
            if (Rich) for (int k = 0; k < 4; k++) { var o = D(Mathf.Tau * k / 4f + 0.785f); b.Scroll(o * 0.105f + Y * 1.07f, o, Y, 0.05f, 0.01f, -2.4f, 1.3f, 0.009f, DarkIron, 11, 4); }
            Lantern(b, V(0, 1.22f, 0), 1.45f);
        }

        static void RugImpl(MeshBuilder b, int color, float w, float d, float r, int tassels)
        {
            var c = Pick(color, Palette.Fabric[0]);
            bool light = c.Luminance > 0.7f;
            Color cream = light ? Palette.Fabric[0] : Palette.Hex("#f6e7c1"), over = Patchwork(c)[2], dark = c.Darkened(0.28f);
            using var _ = b.Of(Finish.Cloth);
            FlatRound(b, V(0, 0.012f, 0), w, d, r, 0.012f, dark);
            float big = Mathf.Min(w, d), e0 = big > 1.5f ? 1f : 0.62f;
            FlatRound(b, V(0, 0.015f, 0), w - 0.09f * e0, d - 0.09f * e0, r - 0.045f * e0, 0.004f, cream);
            FlatRound(b, V(0, 0.018f, 0), w - 0.32f * e0, d - 0.32f * e0, Mathf.Max(0.02f, r - 0.16f * e0), 0.004f, dark);
            FlatRound(b, V(0, 0.021f, 0), w - 0.38f * e0, d - 0.38f * e0, Mathf.Max(0.02f, r - 0.19f * e0), 0.004f, c);
            void Diamond(Vector2 p, float hx, float hz, float y, Color col) => b.Fan(col, Y, [V(p.X - hx, y, p.Y), V(p.X, y, p.Y - hz), V(p.X + hx, y, p.Y), V(p.X, y, p.Y + hz)]);
            void Star(Vector2 p, float s, float y, Color col, int k = 8)
            {
                for (int i = 0; i < k; i++)
                {
                    float a = Mathf.Tau * i / k, e = Mathf.Pi / k;
                    b.Fan(col, Y, [V(p.X, y, p.Y), V(p.X + Mathf.Cos(a - e) * s * 0.5f, y, p.Y + Mathf.Sin(a - e) * s * 0.5f), V(p.X + Mathf.Cos(a) * s, y, p.Y + Mathf.Sin(a) * s), V(p.X + Mathf.Cos(a + e) * s * 0.5f, y, p.Y + Mathf.Sin(a + e) * s * 0.5f)]);
                }
            }
            if (Rich)
            {
                // a border of diamonds, a star in the middle, flowers in the corners
                int nx = Mathf.RoundToInt((w - 2f * r) / (0.17f * e0)), nz = Mathf.RoundToInt((d - 2f * r) / (0.17f * e0));
                foreach (int s in Sides)
                {
                    for (int i = 0; i <= nx; i++) Diamond(new Vector2(Mathf.Lerp(-w * 0.5f + r, w * 0.5f - r, i / (float)Math.Max(1, nx)), s * (d * 0.5f - 0.1f * e0)), 0.055f * e0, 0.038f * e0, 0.0175f, i % 2 == 0 ? c : over);
                    for (int i = 0; i <= nz; i++) Diamond(new Vector2(s * (w * 0.5f - 0.1f * e0), Mathf.Lerp(-d * 0.5f + r, d * 0.5f - r, i / (float)Math.Max(1, nz))), 0.038f * e0, 0.055f * e0, 0.0175f, i % 2 == 0 ? c : over);
                }
                Star(Vector2.Zero, big * 0.37f, 0.0243f, cream); Star(Vector2.Zero, big * 0.3f, 0.0255f, dark); Star(Vector2.Zero, big * 0.24f, 0.0275f, over); Star(Vector2.Zero, big * 0.12f, 0.0295f, cream);
                foreach (int sx in Sides) foreach (int sz in Sides) { var p = new Vector2(sx * (w * 0.5f - big * 0.26f), sz * (d * 0.5f - big * 0.26f)); Star(p, big * 0.085f, 0.0243f, cream, 6); Star(p, big * 0.045f, 0.0255f, over, 6); }
                if (w > d * 1.15f || w > 2f) foreach (int s in Sides) { Diamond(new Vector2(s * w * 0.3f, 0), big * 0.05f, big * 0.09f, 0.0243f, cream); Diamond(new Vector2(s * w * 0.3f, 0), big * 0.028f, big * 0.055f, 0.0255f, over); }
            }
            else FlatRound(b, V(0, 0.028f, 0), w * 0.36f, d * 0.36f, big * 0.17f, 0.004f, cream);
            int fr = N(Mathf.RoundToInt((d - 2f * r + 0.1f) / 0.045f), tassels);
            foreach (int s in Sides)
                for (int i = 0; i < fr; i++)
                {
                    float z = (i - (fr - 1) * 0.5f) * (d - 2f * r + 0.1f) / Mathf.Max(1, fr - 1), e = Rich ? 0.013f : 0.02f, x0 = w * 0.5f - 0.01f, x1 = w * 0.5f + 0.07f + 0.02f * H(3, i);
                    b.Fan(i % 2 == 0 ? cream : cream.Darkened(0.08f), Y, [V(s * x0, 0.009f, z - e), V(s * x1, 0.005f, z - e * 1.3f), V(s * x1, 0.005f, z + e * 1.3f), V(s * x0, 0.009f, z + e)]);
                }
        }

        static void Washtub(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight);
            foreach (int k in new[] { 0, 1, 2 }) BunFoot(b, D(k * 2.094f + 0.5f) * 0.3f, 0.06f, 0.07f, Palette.WoodDark);
            Tub(b, V(0, 0.05f, 0), 0.36f, 0.44f, 0.46f, wood, Water, 0.78f, 18, seed & 0xff);
            foreach (int s in Sides) // (two staves stand on as its ears)
            {
                b.Slab(V(s * 0.425f, 0.55f, 0), Vector3.Back, X * s, V(0.13f, 0.17f, 0.035f), wood.Darkened(0.08f), !Rich);
                if (Rich) Rod(b, 0.016f, Rope, V(s * 0.45f, 0.6f, -0.04f), V(s * 0.49f, 0.54f, -0.035f), V(s * 0.49f, 0.54f, 0.035f), V(s * 0.45f, 0.6f, 0.04f));
            }
            // suds
            var rnd = Rng(seed, 4);
            using (b.Of(Finish.Gloss))
                for (int i = 0; i < N(16, 5); i++)
                {
                    float a = i * 2.4f + (seed & 0xf), q = Mathf.Sqrt(i / 16f) * 0.24f;
                    b.Sphere(V(Mathf.Cos(a) * q - 0.08f, 0.42f + Rf(rnd, 0f, 0.03f), Mathf.Sin(a) * q - 0.06f), Rf(rnd, 0.03f, 0.07f), Palette.White, N(5, 4), N(8, 5));
                }
            // a washboard leaning in it, a shirt over the rim
            using (b.PushXf(Rot(X, -18f, V(0.08f, 0.35f, 0.2f))))
            {
                foreach (int s in Sides) b.Box(V(s * 0.15f, 0.2f, 0), V(0.035f, 0.56f, 0.035f), Palette.Wood);
                b.RoundBox(V(0, 0.44f, 0), V(0.3f, 0.09f, 0.03f), 0.015f, Palette.Wood, 1);
                b.Box(V(0, 0.18f, 0.006f), V(0.28f, 0.42f, 0.012f), Steel.Darkened(0.1f));
                for (int i = 0; i < N(9, 5); i++) b.Cylinder(V(-0.135f, 0.0f + i * 0.043f, -0.006f), V(0.135f, 0.0f + i * 0.043f, -0.006f), 0.013f, 0.013f, Steel, N(6, 4), false, false);
            }
            var cloth = Palette.Fabric[(seed & 0xff) % 6];
            var g = new Vector3[7, 7];
            for (int i = 0; i < 7; i++)
                for (int j = 0; j < 7; j++)
                {
                    float t = i / 6f, a = -1.95f + 0.75f * (j / 6f - 0.5f), f = 0.012f * Mathf.Sin(j * 2.2f);
                    float rr = t < 0.35f ? Mathf.Lerp(0.33f, 0.45f, t / 0.35f) : 0.465f + 0.012f * t + f * t, y = t < 0.35f ? Mathf.Lerp(0.42f, 0.53f, Mathf.Sin(t / 0.35f * 1.57f)) : 0.535f - (t - 0.35f) * (0.42f + 0.04f * Mathf.Sin(j * 1.4f));
                    g[i, j] = D(a) * rr + Y * y;
                }
            b.Grid(g, cloth, inside: (_, _) => V(0, 0.2f, 0), doubleSided: true, colorAt: (i, _) => i == 5 ? cloth.Lerp(Linen, 0.75f) : cloth);
        }

        /// <summary>How far a ladder's rails stand on above the floor upstairs (handholds), and where its rails' feet and
        /// tops are behind the middle of its tile (the back of the tile is 0.75, a wall's face 0.63).</summary>
        public const float LadderAbove = 0.95f, LadderFootZ = 0.36f, LadderTopZ = 0.6f;

        /// <summary>A ladder (sketched in tools/blender_sketch/ladder.py): it leans on the back of its tile and reaches up
        /// through the hatch in the floor above; the climber stands in front of it.</summary>
        static void Ladder(MeshBuilder b, int color, int seed)
        {
            const float railX = 0.25f, rungGap = 0.3f;
            float top = BuildingDims.StoryH + LadderAbove;
            var wood = Pick(color, UnderSea ? SeaStair : Palette.Wood);
            var rung = wood.Lightened(0.2f); var dk = wood.Darkened(0.12f);
            float ZAt(float y) => LadderFootZ + (LadderTopZ - LadderFootZ) * y / top;
            foreach (int s in Sides)
            {
                Loft(b, wood, 8, new[] { V(s * railX, 0, LadderFootZ), V(s * (railX + 0.006f), top * 0.3f, ZAt(top * 0.3f)), V(s * (railX - 0.004f), top * 0.65f, ZAt(top * 0.65f)), V(s * railX, top, LadderTopZ) }, new[] { 0.044f, 0.039f, 0.037f, 0.034f });
                Turn(b, V(s * railX, top - 0.02f, LadderTopZ), dk, 9, 0.03f, 0, 0.052f, 0.03f, 0.052f, 0.06f, 0.025f, 0.09f, 0, 0.1f);
                b.Box(V(s * railX, 0.03f, LadderFootZ), V(0.1f, 0.06f, 0.09f), dk);
                // a hook holding it to the edge of the hatch
                b.Box(V(s * railX, BuildingDims.StoryH - 0.06f, ZAt(BuildingDims.StoryH) + 0.08f), V(0.05f, 0.05f, 0.16f), Palette.Iron);
            }
            int k = 0;
            for (float y = rungGap; y < top - 0.1f; y += rungGap, k++)
            {
                var c = V(0, y, ZAt(y));
                b.Sweep(new[] { c - X * (railX + 0.05f), c - X * 0.12f, c + X * 0.12f, c + X * (railX + 0.05f) }, new[] { 0.02f, 0.027f, 0.027f, 0.02f }, new[] { 0.02f, 0.025f, 0.025f, 0.02f }, Vary(rung, 5, k, 0.1f), N(7, 4), roundCaps: Rich);
                if (Rich && k % 3 == 1 && !UnderSea) foreach (int s in Sides) Ring(b, c + X * (s * railX), 0.045f, 0.012f, Rope, 9, 4);
            }
        }

        static void Stairs(MeshBuilder b, int color, int seed)
        {
            const int steps = 14;
            float run = 3f * T / steps, rise = BuildingDims.StoryH / steps;
            float z0 = -1.5f * T, z1 = 1.5f * T;
            var wood = Pick(color, UnderSea ? SeaStair : Palette.Wood);   // (under water: pale coral stone)
            Color tread = wood.Lightened(0.18f), dk = wood.Darkened(0.2f), side = wood.Darkened(0.12f);
            for (int i = 0; i < steps; i++)
            {
                float za = z0 + i * run, top = (i + 1) * rise;
                bool last = i == steps - 1;
                b.RoundBox(V(0, top - 0.035f, za + run * 0.5f - (last ? 0f : 0.02f)), V(1.34f, 0.07f, last ? run : run + 0.04f), 0.03f, Vary(tread, 3, i, 0.08f), 2);
                b.Box(V(0, top - rise * 0.5f - 0.04f, za + 0.03f), V(1.28f, rise, 0.04f), wood.Darkened(0.08f));
                if (Rich) b.Box(V(0, top - 0.085f, za + 0.005f), V(1.27f, 0.03f, 0.03f), dk);
            }
            // side panels (closed strings down to the floor)
            float slope = rise / run;
            var poly = new[]
            {
                new Vector2(z0, 0), new Vector2(z1, 0), new Vector2(z1, BuildingDims.StoryH),
                new Vector2(z1 - run, BuildingDims.StoryH), new Vector2(z0, rise + 0.07f),
            };
            // keep the top line just above the tread nosings
            poly[3] = new Vector2(z0 + (BuildingDims.StoryH - rise - 0.07f) / slope, BuildingDims.StoryH);
            foreach (int s in Sides)
            {
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -Mathf.Pi * 0.5f), V(s * 0.7f, 0, 0))))
                    Extrude(b, poly, 0.096f, side);
                if (!Rich) continue;
                // panels under the string, a moulding along it
                float x = s * 0.752f; Vector3 o = X * s;
                for (int k = 0; k < 4; k++)
                {
                    float a = z0 + 0.4f + k * 1.02f, c = a + 0.94f, ya = rise + (a - z0) * slope - 0.14f, yc = rise + (c - z0) * slope - 0.14f;
                    Vector3 P(float z, float y, float h) => V(x + s * h, y, z);
                    Vector3[] f = { P(a, 0.12f, 0), P(c, 0.12f, 0), P(c, yc, 0), P(a, ya, 0) };
                    var mid = (f[0] + f[1] + f[2] + f[3]) * 0.25f;
                    Vector3 I(int q) { var d = mid - f[q]; return f[q] + d * (0.075f / Mathf.Max(0.2f, d.Length())) * 1.4f; }
                    for (int q = 0; q < 4; q++) b.Fan(q == 0 ? wood.Lightened(0.06f) : q == 2 ? dk : wood, o, [f[q], f[(q + 1) & 3], I((q + 1) & 3) + o * 0.02f, I(q) + o * 0.02f]);
                    b.Fan(wood, o, [I(0) + o * 0.02f, I(1) + o * 0.02f, I(2) + o * 0.02f, I(3) + o * 0.02f]);
                }
                b.Beam(V(s * 0.735f, rise + 0.07f, z0), V(s * 0.735f, BuildingDims.StoryH, poly[3].X), 0.075f, 0.05f, tread);
                b.Box(V(s * 0.735f, 0.05f, 0), V(0.07f, 0.1f, 3f * T - 0.01f), dk, bottom: false);
            }
            // railing on +x: a carved newel, a turned baluster on every step, a rounded rail
            float rx = 0.7f, railH = 0.85f;
            {
                float z = z0 + run * 0.5f, h = rise + railH + 0.1f;
                b.RoundBox(V(rx, h * 0.5f, z), V(0.15f, h, 0.15f), 0.03f, dk, 1);
                b.RoundBox(V(rx, h + 0.02f, z), V(0.19f, 0.05f, 0.19f), 0.02f, wood, 1);
                Turn(b, V(rx, h + 0.04f, z), tread, 12, 0.05f, 0, 0.04f, 0.02f, 0.085f, 0.07f, 0.09f, 0.11f, 0.06f, 0.16f, 0.02f, 0.18f, 0, 0.185f);
                Rosette(b, V(rx, h * 0.72f, z - 0.077f), X, Fwd, 0.055f, Linen); Rosette(b, V(rx + 0.077f, h * 0.72f, z), Vector3.Forward, X, 0.055f, Linen);
            }
            int each = N(1, 4);
            for (int i = each; i <= 12; i += each) { float z = z0 + i * run + run * 0.5f, y = (i + 1) * rise; b.TurnedPost(V(rx, y - 0.02f, z), railH + 0.02f, 0.034f, i % 2 == 0 ? wood : wood.Lightened(0.08f), 7); }
            {
                float za = z0 + run * 0.5f, zb = z0 + 12 * run + run * 0.5f;
                b.Sweep(new[] { V(rx, rise + railH + 0.01f, za), V(rx, 7 * rise + railH + 0.01f, (za + zb) * 0.5f), V(rx, 13 * rise + railH + 0.01f, zb) }, Same(0.045f, 3), Same(0.038f, 3), wood.Lightened(0.05f), N(8, 5), n: 2.6f);
            }
        }

        // ------------------------------------------------------------------ tables and seats

        static void TableItems(MeshBuilder b, Random rnd, float y, float[] xs, float zr)
        {
            foreach (float x in xs)
            {
                var p = V(x, y, Rf(rnd, -zr, zr));
                switch (rnd.Next(6))
                {
                    case 0: Plate(b, p, 0.15f); Loaf(b, p + V(0, 0.015f, 0), Rf(rnd, -40f, 40f), 0.8f); break;
                    case 1: Mug(b, p, Palette.WoodLight); Mug(b, p + V(0.16f, 0, 0.05f), Palette.Fabric[5]); break;
                    case 2: Candle(b, p, 0.16f); break;
                    case 3: Bowl(b, p, 0.14f, Palette.Wood); FruitPile(b, p + V(0, 0.045f, 0), 0.085f, 0.045f, Apple, rnd, 6); break;
                    case 4: Bottle(b, p, Palette.Hex("#4f9a4f")); Mug(b, p + V(0.14f, 0, -0.04f), Palette.Fabric[12]); break;
                    default: Plate(b, p); Cheese(b, p + V(0, 0.015f, 0), 0.08f); break;
                }
            }
        }

        static void Table(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 5);
            Color leg = Palette.Wood, dk = Palette.WoodDark, cloth = Pick(color, Barn);
            Boards(b, V(0, 0.72f, 0), V(2.3f, 0.09f, 1.1f), 5, Palette.WoodLight, seed & 0xff);
            foreach (int s in Sides) b.RoundBox(V(s * 1.2f, 0.72f, 0), V(0.13f, 0.1f, 1.12f), 0.03f, leg, 1);
            foreach (int s in Sides)
            {
                b.Box(V(0, 0.615f, s * 0.44f), V(2.05f, 0.12f, 0.05f), leg);
                b.Box(V(s * 1.08f, 0.615f, 0), V(0.05f, 0.12f, 0.8f), leg);
                foreach (int q in Sides) { b.TurnedPost(V(s * 1.08f, 0, q * 0.42f), 0.68f, 0.078f, dk, N(11, 7)); }
                if (!Rich) continue;
                for (int k = 0; k < 7; k++) Rosette(b, V((k - 3) * 0.29f, 0.617f, s * 0.466f), X, Vector3.Back * s, 0.045f, Palette.WoodLight, leg);
                b.Box(V(s * 1.08f, 0.12f, 0), V(0.07f, 0.06f, 0.76f), leg);
            }
            if (Rich) b.Box(V(0, 0.12f, 0), V(2.1f, 0.05f, 0.08f), leg);
            // a runner over the length of it, hanging down at both ends
            using (b.Of(Finish.Cloth))
            {
                const float hw = 0.24f, y = 0.771f;
                Vector3 P(float x, float z) => V(Mathf.Clamp(x, -1.285f, 1.285f), y - Mathf.Max(0f, Mathf.Abs(x) - 1.27f) + 0.0f, z);
                void Strip(float x0, float x1, float w, float lift, Color c)
                {
                    bool over = Mathf.Abs(x0) > 1.27f || Mathf.Abs(x1) > 1.27f;
                    var o = over ? X * Mathf.Sign(x0 + x1) : Y;
                    b.Fan(c, o, [P(x0, -w) + o * lift, P(x1, -w) + o * lift, P(x1, w) + o * lift, P(x0, w) + o * lift]);
                }
                Strip(-1.27f, 1.27f, hw, 0f, cloth); Strip(-1.27f, 1.27f, hw * 0.62f, 0.002f, Cream); Strip(-1.27f, 1.27f, hw * 0.5f, 0.004f, cloth);
                foreach (int s in Sides)
                {
                    Strip(s * 1.275f, s * 1.5f, hw, 0f, cloth); Strip(s * 1.39f, s * 1.45f, hw, 0.002f, Cream);
                    Rosette(b, P(s * 1.42f, 0) + X * (s * 0.003f), Vector3.Forward, X * s, 0.032f, Patchwork(cloth)[2], null, 6);
                    for (int k = 0; k < N(8, 0); k++) b.Fan(k % 2 == 0 ? Cream : cloth, X * s, [P(s * 1.5f, -hw + k * 0.06f), P(s * 1.5f, -hw + k * 0.06f + 0.05f), P(s * 1.565f, -hw + k * 0.06f + 0.025f)]);
                }
            }
            TableItems(b, rnd, 0.775f, new[] { -0.7f, 0.05f, 0.75f }, 0.08f);
        }

        static void TableRound(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 6);
            var cloth = Pick(color, Cream);
            Color band = color >= 0 ? Cream : Barn;
            // a turned pedestal on four scrolled feet
            Turn(b, Vector3.Zero, Palette.Wood, 14, 0, 0.1f, 0.09f, 0.12f, 0.12f, 0.2f, 0.09f, 0.26f, 0.14f, 0.34f, 0.15f, 0.4f, 0.08f, 0.48f, 0.075f, 0.56f, 0.12f, 0.6f, 0.26f, 0.67f);
            for (int k = 0; k < 4; k++)
            {
                var o = D(Mathf.Tau * (k + 0.5f) / 4f);
                Loft(b, Palette.WoodDark, 8, new[] { o * 0.06f + Y * 0.3f, o * 0.2f + Y * 0.26f, o * 0.3f + Y * 0.12f, o * 0.42f + Y * 0.045f, o * 0.48f + Y * 0.06f }, new[] { 0.05f, 0.055f, 0.045f, 0.045f, 0.032f }, 0.8f);
            }
            Turn(b, Vector3.Zero, Palette.WoodLight, 20, 0, 0.66f, 0.58f, 0.66f, 0.62f, 0.69f, 0.62f, 0.74f, 0.59f, 0.765f, 0, 0.765f);
            // a cloth over it that falls in folds, a band woven along its hem
            using (b.Of(Finish.Cloth))
                b.Lathe(Vector3.Zero, new Vector2[] { new(0, 0.774f), new(0.45f, 0.774f), new(0.6f, 0.773f), new(0.635f, 0.76f), new(0.645f, 0.7f), new(0.65f, 0.635f), new(0.652f, 0.6f), new(0.655f, 0.565f) }, cloth, N(48, 14),
                    ripple: (a, t) => Rich && t > 0.5f ? 1f + (t - 0.5f) * 0.11f * Mathf.Cos(a * 12f) : 1f, colorAt: (i, _) => i is 5 or 6 ? band : cloth, doubleSided: true);
            if (Rich) for (int k = 0; k < 8; k++) { var o = D(Mathf.Tau * k / 8f); Rosette(b, o * 0.5f + Y * 0.775f, o, Y, 0.042f, band, null, 5); }
            TableItems(b, rnd, 0.775f, new[] { -0.12f, 0.2f }, 0.12f);
        }

        static void Chair(MeshBuilder b, int color, int seed)
        {
            Color wood = Palette.Wood, li = Palette.WoodLight, dk = Palette.WoodDark, cloth = Pick(color, Palette.Fabric[0]);
            // turned legs with stretchers, back posts that lean out, a carved crest over turned spindles, a stuffed cushion
            b.RoundBox(V(0, 0.42f, 0), V(0.6f, 0.08f, 0.56f), 0.035f, li, 2);
            b.RoundBox(V(0, 0.365f, 0), V(0.5f, 0.05f, 0.46f), 0.015f, wood, 1);
            foreach (int s in Sides)
            {
                Post(b, V(s * 0.26f, 0, -0.25f), V(s * 0.22f, 0.36f, -0.2f), 0.05f, wood, 9);
                Loft(b, wood, 8, new[] { V(s * 0.26f, 0, 0.28f), V(s * 0.23f, 0.4f, 0.215f), V(s * 0.235f, 0.7f, 0.225f), V(s * 0.25f, 1.0f, 0.28f) }, new[] { 0.042f, 0.046f, 0.04f, 0.036f });
                Turn(b, V(s * 0.25f, 0.98f, 0.277f), dk, 9, 0.03f, 0, 0.05f, 0.03f, 0.055f, 0.055f, 0.03f, 0.085f, 0.015f, 0.1f, 0, 0.105f);
                Rod(b, 0.018f, dk, V(s * 0.25f, 0.13f, -0.23f), V(s * 0.245f, 0.13f, 0.25f));
            }
            Rod(b, 0.02f, dk, V(-0.24f, 0.2f, -0.225f), V(0.24f, 0.2f, -0.225f));
            using (b.PushXf(Rot(X, 9f, V(0, 0, 0.115f))))
            {
                // (the crest and the rail lie in the plane of the leaning back)
                using (b.PushXf(V(0, 0.0f, 0))) Crest(b, 0.47f, 0.83f, 0.9f, 0.1f, 0.14f, li, 0.1f, false);
                b.RoundBox(V(0, 0.6f, 0.12f), V(0.45f, 0.06f, 0.035f), 0.015f, li, 1);
                for (int k = -2; k <= 2; k++) if (Rich) b.TurnedPost(V(k * 0.075f, 0.62f, 0.12f), 0.22f, 0.017f, k % 2 == 0 ? wood : li, 6); else if (k % 2 == 0) b.Box(V(k * 0.075f, 0.73f, 0.12f), V(0.05f, 0.22f, 0.02f), wood);
                Rosette(b, V(0, 0.92f, 0.097f), X, Fwd, 0.05f, cloth.Lerp(Linen, 0.7f));
            }
            Cushion(b, V(0, 0.51f, -0.02f), 0.54f, 0.12f, 0.5f, cloth, Patchwork(cloth)[1]);
        }

        static void Stool(MeshBuilder b, int color, int seed)
        {
            Color top = Pick(color, Palette.WoodLight), wood = Palette.Wood;
            for (int i = 0; i < 3; i++) { var o = D(Mathf.Tau * i / 3 + 0.3f); Post(b, o * 0.27f, o * 0.15f + Y * 0.4f, 0.048f, wood, 9); }
            Ring(b, V(0, 0.17f, 0), 0.215f, 0.018f, wood.Darkened(0.12f), N(15, 9), 5);
            b.Lathe(Vector3.Zero, new Vector2[] { new(0, 0.39f), new(0.23f, 0.39f), new(0.268f, 0.415f), new(0.272f, 0.45f), new(0.255f, 0.485f), new(0.215f, 0.498f), new(0.2f, 0.49f), new(0.185f, 0.499f), new(0.1f, 0.506f), new(0, 0.508f) }, top, N(20, 9), colorAt: (i, _) => i is 5 or 6 or 7 ? top.Darkened(0.16f) : top);
            for (int k = 0; k < N(10, 0); k++) { var o = D(Mathf.Tau * k / 10f); b.Rivet(o * 0.271f + Y * 0.437f, o, 0.016f, Brass); }
        }

        static void Bench(MeshBuilder b, int color, int seed)
        {
            Color li = Palette.WoodLight, wood = Palette.Wood, dk = Palette.WoodDark;
            // two thick seat planks on trestle ends sawn to a waist, a stretcher wedged through them, a scalloped apron
            foreach (int s in Sides) b.RoundBox(V(0, 0.445f, s * 0.122f), V(2.36f, 0.1f, 0.235f), 0.04f, Vary(li, 7, s + 2, 0.1f), 2);
            foreach (int s in Sides)
            {
                using (b.PushXf(V(s * 0.86f, 0, 0), 90f))
                {
                    Extrude(b, new[] { new Vector2(-0.26f, 0.05f), new Vector2(0.26f, 0.05f), new Vector2(0.15f, 0.2f), new Vector2(-0.15f, 0.2f) }, 0.1f, wood);
                    Extrude(b, new[] { new Vector2(-0.15f, 0.2f), new Vector2(0.15f, 0.2f), new Vector2(0.21f, 0.4f), new Vector2(-0.21f, 0.4f) }, 0.1f, wood);
                }
                b.RoundBox(V(s * 0.86f, 0.035f, 0), V(0.17f, 0.07f, 0.58f), 0.03f, dk, 1);
                b.Box(V(s * 0.965f, 0.21f, 0), V(0.1f, 0.085f, 0.07f), wood); b.Box(V(s * 0.965f, 0.21f, 0), V(0.035f, 0.16f, 0.045f), dk);
                Rosette(b, V(s * 0.913f, 0.3f, 0), Vector3.Back, X * s, 0.055f, li);
                if (!Rich) continue;
                for (int k = 0; k < 9; k++)
                {
                    float x = (k - 4) * 0.178f; const float h = 0.089f;
                    b.Fan(Tone(wood, 0.05f * (k & 1)), Vector3.Back * s, [V(x - h, 0.4f, s * 0.2f), V(x + h, 0.4f, s * 0.2f), V(x + h, 0.375f, s * 0.2f), V(x + h * 0.6f, 0.345f, s * 0.2f), V(x, 0.33f, s * 0.2f), V(x - h * 0.6f, 0.345f, s * 0.2f), V(x - h, 0.375f, s * 0.2f)]);
                    b.Fan(dk, Vector3.Forward * s, [V(x - h, 0.4f, s * 0.199f), V(x + h, 0.4f, s * 0.199f), V(x + h, 0.375f, s * 0.199f), V(x + h * 0.6f, 0.345f, s * 0.199f), V(x, 0.33f, s * 0.199f), V(x - h * 0.6f, 0.345f, s * 0.199f), V(x - h, 0.375f, s * 0.199f)]);
                }
            }
            b.RoundBox(V(0, 0.21f, 0), V(1.78f, 0.1f, 0.08f), 0.025f, wood, 1);
            if (color >= 0)
                foreach (int s in Sides) Cushion(b, V(s * 0.57f, 0.53f, 0), 1.08f, 0.11f, 0.47f, Pick(color, Palette.Fabric[0]), Cream);
        }
    }
}
