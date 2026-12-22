// The gift shop's stall, made to look made (sketched in tools/blender_sketch/marketlook.py): a counter in painted panels with a
// heart on each, posts wound with ribbon, shelves with a scalloped edge under a rod of ribbons, an awning that sags between its
// poles with a fringed valance and flowers along its front, and over it all a great parcel under a bow. The wares stand at
// GiftMeshes.WareSpots. Its front looks along -Z.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Friends
{
    static class GiftStall
    {
        const float HL = GiftMeshes.HL, FZ = GiftMeshes.FZ, BZ = GiftMeshes.BZ;
        static readonly Color Dark = Palette.WoodDark, Pale = Palette.WoodLight, Wood = Palette.Wood, Gold = Palette.Gold, White = Palette.Hex("#f7f1e6");
        static readonly Vector3 Z = Vector3.Back;

        /// <summary>A bow on c: two loops and a knot, across u, standing along v, looking along n.</summary>
        internal static void Bow(MeshBuilder b, Vector3 c, Vector3 u, Vector3 v, Vector3 n, float s, Color col, bool tails)
        {
            using var _ = b.Of(Finish.Cloth);
            ReadOnlySpan<Vector3> loop = [V(0.05f, 0, 0.05f), V(0.35f, 0.3f, 0.2f), V(0.72f, 0.36f, 0.22f), V(0.85f, 0.1f, 0.14f), V(0.6f, -0.1f, 0.08f), V(0.05f, -0.02f, 0.05f)];
            float[] w = { 0.05f, 0.13f, 0.17f, 0.16f, 0.13f, 0.05f }, d = { 0.025f, 0.03f, 0.035f, 0.035f, 0.03f, 0.025f };
            foreach (int q in Sides)
            {
                var p = new Vector3[6]; var wide = new float[6]; var thin = new float[6];
                for (int i = 0; i < 6; i++) { p[i] = c + u * (q * s * loop[i].X) + v * (s * loop[i].Y) + n * (s * loop[i].Z); wide[i] = w[i] * s; thin[i] = d[i] * s; }
                b.Sweep(p, wide, thin, Tone(col, 0.05f * q), N(7, 4), up: new[] { n });
                if (tails) b.Sweep(new[] { c + n * (s * 0.06f), c + u * (q * s * 0.3f) - v * (s * 0.4f) + n * (s * 0.1f), c + u * (q * s * 0.45f) - v * (s * 0.85f) + n * (s * 0.04f) }, new[] { 0.04f * s, 0.1f * s, 0.12f * s }, Same(0.02f * s, 3), col.Darkened(0.08f), 4, up: new[] { n });
            }
            b.Lump(c + n * (s * 0.08f), Vector3.One * (s * 0.13f), col.Lightened(0.1f), 1, N(1, 0), 0f);
        }

        static void Heart(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float s, Color col)
        {
            const int k = 16;
            Vector3 P(int i) { float t = Mathf.Tau * i / k, sn = Mathf.Sin(t); return c + u * (s * sn * sn * sn) + Y * (s / 16f * (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t))); }
            for (int i = 0; i < k; i++) b.Fan(Tone(col, i < k / 2 ? 0.04f : -0.04f), n, [c + n * (s * 0.22f), P(i), P(i + 1)]);
        }

        public static void Build(MeshBuilder b, Color c1, Color c2, bool snow)
        {
            InSnow = snow;
            // the counter
            b.RoundBox(V(0, 0.93f, FZ + 0.16f), V(2 * HL + 0.1f, 0.07f, 0.5f), 0.03f, Pale, 2);
            Rod(b, 0.017f, Gold, V(-HL - 0.02f, 0.885f, FZ - 0.06f), V(HL + 0.02f, 0.885f, FZ - 0.06f));
            b.RoundBox(V(0, 0.48f, FZ + 0.34f), V(2 * HL - 0.1f, 0.06f, 0.4f), 0.015f, Wood, 1);
            for (int i = 0; i < 5; i++)
            {
                bool even = (i & 1) == 0;
                var c = V(-HL + 0.28f + i * (2 * HL - 0.56f) / 4f, 0.47f, FZ);
                Panel(b, c, X, Fwd, 0.545f, 0.78f, even ? c2 : c1, even ? c1 : c2, 0.075f, 0.045f);
                Heart(b, c + V(0, 0.02f, -0.075f), X, Fwd, 0.105f, even ? c2 : c1);
                if (Rich) foreach (int s in Sides) foreach (int up in Sides) b.Scroll(c + V(s * 0.1f, up * 0.21f, -0.07f), X * s, Y * -up, 0.045f, 0.008f, 2.8f, 1.2f, 0.008f, Gold, 10, 4);
            }
            b.RoundBox(V(0, 0.06f, FZ), V(2 * HL, 0.12f, 0.1f), 0.02f, Dark, 1);

            // the posts, a ribbon wound up each
            foreach (int s in Sides)
            {
                float x = s * (HL - 0.08f);
                foreach (var (z, h) in new[] { (FZ + 0.02f, 2.16f), (BZ - 0.08f, 2.5f) })
                {
                    Turn(b, V(x, 0, z), White, N(12, 7), 0.075f, 0, 0.075f, 0.12f, 0.055f, 0.16f, 0.05f, 0.85f, 0.07f, 0.9f, 0.045f, 0.98f, 0.045f, h - 0.3f, 0.07f, h - 0.22f, 0.055f, h - 0.15f, 0.055f, h);
                    if (!Rich) continue;
                    var g = new Vector3[2, 41];
                    for (int i = 0; i <= 40; i++) { var d = D(Mathf.Tau * i / 10f) * 0.0475f; float y = 1.0f + (h - 1.4f) * i / 40f; g[0, i] = V(x, y, z) + d; g[1, i] = V(x, y + 0.075f, z) + d; }
                    using (b.Of(Finish.Cloth)) b.Grid(g, c1, inside: (i, j) => V(x, g[i, j].Y, z));
                }
                if (Rich) { b.Arch(V(x, 1.72f, FZ + 0.04f), Z, 0.42f, 0.42f, 0.05f, 0.05f, Dark); b.Arch(V(x - s * 0.04f, 1.72f, FZ + 0.02f), -X * s, 0.42f, 0.42f, 0.05f, 0.05f, Dark); }
                Palings(b, V(s * (HL - 0.06f), 0.5f, -0.05f), Z * s, X * s, 1.3f, 0.78f, 0.04f, 6, Pale, 5 + s);
            }

            // the back: boards, shelves on brackets, ribbons on a rod
            Palings(b, V(0, 1.24f, BZ - 0.02f), X, Z, 2 * HL - 0.16f, 2.4f, 0.04f, 12, c2.Lerp(Pale, 0.55f), 9);
            foreach (float y in new[] { 1.15f, 1.55f })
            {
                b.RoundBox(V(0, y, BZ - 0.16f), V(2 * HL - 0.12f, 0.045f, 0.3f), 0.012f, Wood, 1);
                Span<Vector3> half = stackalloc Vector3[7];
                for (int i = 0; i < N(22, 0); i++)
                {
                    float x = -HL + 0.06f + (2 * HL - 0.12f) * (i + 0.5f) / 22f;
                    for (int k = 0; k < 7; k++) half[k] = V(x + 0.058f * Mathf.Cos(Mathf.Pi * k / 6f), y - 0.02f - 0.05f * Mathf.Sin(Mathf.Pi * k / 6f), BZ - 0.316f);
                    using (b.Of(Finish.Wood)) b.Fan((i & 1) == 0 ? c2 : c1, Fwd, half);
                }
                if (Rich) for (int s = -1; s <= 1; s++) b.Arch(V(s * (HL - 0.2f), y - 0.3f, BZ - 0.04f), Fwd, 0.24f, 0.26f, 0.035f, 0.04f, Dark);
            }
            if (Rich)
            {
                Rod(b, 0.014f, Gold, V(-0.55f, 2.02f, BZ - 0.12f), V(0.55f, 2.02f, BZ - 0.12f));
                Color[] spool = { Palette.Hex("#4aa3c8"), c1, Palette.Hex("#f2b640"), Palette.Hex("#6fae5a"), Palette.Hex("#8a6fd0"), White };
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.45f + 0.18f * i;
                    using (b.Of(Finish.Cloth))
                    {
                        b.TurnedX(V(x, 2.02f, BZ - 0.12f), 1f, new Vector2[] { new(0.02f, -0.05f), new(0.09f, -0.05f), new(0.09f, -0.035f), new(0.07f, -0.03f), new(0.07f, 0.03f), new(0.09f, 0.035f), new(0.09f, 0.05f), new(0.02f, 0.05f) }, spool[i], 12);
                        b.Sweep(new[] { V(x, 1.99f, BZ - 0.19f), V(x + 0.02f, 1.86f, BZ - 0.2f), V(x - 0.015f, 1.72f - 0.05f * (i & 1), BZ - 0.19f) }, Same(0.03f, 3), Same(0.004f, 3), spool[i].Darkened(0.06f), 4, up: new[] { Z });
                    }
                }
            }

            // the awning, sagging between its poles
            const float x0 = -HL - 0.18f, W = 2 * HL + 0.36f, za = BZ + 0.06f, ya = 2.58f, zb = FZ - 0.42f, yb = 2.14f;
            const int stripes = 9;
            int R = N(8, 4), wide = N(3, 1);
            Vector3 At(float x, float t, float o = 0f) => V(x, ya + (yb - ya) * t - 0.09f * Mathf.Sin(Mathf.Pi * t) + o, za + (zb - za) * t);
            for (int i = 0; i < stripes; i++)
            {
                float xa = x0 + W * i / stripes, dx = W / stripes;
                var col = (i & 1) == 0 ? c1 : c2;
                foreach (var (o, dc) in new[] { (0f, 0f), (-0.024f, 0.14f) })
                {
                    var g = new Vector3[R + 1, wide + 1];
                    for (int k = 0; k <= R; k++) for (int j = 0; j <= wide; j++) g[k, j] = At(xa + dx * j / wide, k / (float)R, o + 0.02f * Mathf.Sin(Mathf.Pi * j / wide));
                    using (b.Of(Finish.Cloth)) b.Grid(g, dc > 0f ? col.Darkened(dc) : col, inside: (k, j) => g[k, j] + (dc > 0f ? Y : -Y));
                }
                if (!Rich || i == 0) continue;
                var braid = new Vector3[R + 1];
                for (int k = 0; k <= R; k++) braid[k] = At(xa, k / (float)R, 0.008f);
                b.Tube(braid, 0.009f, Gold, 4, false);
            }
            b.Valance(V(x0, yb + 0.01f, zb), V(x0 + W, yb + 0.01f, zb), Fwd, 0.2f, W / 18f, c1, c2);
            Rod(b, 0.026f, Gold, V(x0, yb + 0.01f, zb - 0.02f), V(x0 + W, yb + 0.01f, zb - 0.02f));
            for (int i = 0; i < N(19, 0); i++) Turn(b, V(x0 + W * i / 18f, yb - 0.16f, zb - 0.015f), Gold, 6, 0, -0.08f, 0.02f, -0.065f, 0.014f, -0.025f, 0.02f, -0.01f, 0, 0.02f);
            foreach (int s in Sides)
            {
                b.Beam(V(s * (HL - 0.08f), 2.14f, FZ + 0.02f), V(s * (HL + 0.1f), yb, zb), 0.045f, 0.045f, Dark);
                var edge = new Vector3[R + 1];
                for (int k = 0; k <= R; k++) edge[k] = At(s > 0 ? x0 + W : x0, k / (float)R, 0.016f);
                b.Tube(edge, 0.028f, Dark, N(6, 4), true);
            }
            if (snow)
                for (int i = 0; i < 9; i++) { var p = At(-1.25f + i * 0.31f, 0.45f + 0.1f * (H(911, i) - 0.5f), 0.02f); b.Lump(p, V(0.25f, 0.07f, 0.55f), SnowC, 912 + i, 1, 0.1f); }
            // flowers along its front (holly and berries where it snows)
            for (int i = 0; i < N(26, 9); i++)
            {
                float t = (i + 0.5f) / N(26, 9); var p = V(x0 + W * t, yb + 0.06f + 0.02f * Mathf.Sin(i * 2.1f), zb - 0.05f);
                b.Lump(p, V(0.065f, 0.045f, 0.055f), Tone(BuildingMesher.LeafC[(i & 1) * 2], 0.1f * (H(3, i) - 0.5f)), i, N(1, 0), 0.1f);
                if (!Rich) continue;
                if (snow) { for (int k = 0; k < 2; k++) b.Sphere(p + V(0.03f * (k * 2 - 1), 0.035f, -0.045f), 0.016f, Palette.Hex("#d8402f"), 4, 6); if ((i & 1) == 0) b.Lump(p + Y * 0.035f, V(0.05f, 0.022f, 0.045f), SnowC, i, 0, 0.05f); }
                else if ((i & 1) == 0) BuildingMesher.Blossom(b, p + V(0, 0.035f, -0.04f), V(0.15f * Mathf.Sin(i), 0.55f, -1f).Normalized(), 0.055f, (i / 2 % 3) switch { 0 => White, 1 => c1, _ => Palette.Hex("#f2c14e") }, i);
            }

            // the great parcel on its carved shelf
            var q = V(0, yb + 0.16f, zb + 0.12f);
            b.RoundBox(q, V(1f, 0.06f, 0.42f), 0.02f, Dark, 1);
            foreach (int s in Sides)
            {
                if (Rich) using (b.Of(Finish.Metal)) b.Scroll(q + V(s * 0.62f, 0.05f, -0.02f), X * s, Y, 0.11f, 0.018f, 3.4f, -1.2f, 0.02f, Gold, 16, 5);
                b.Beam(q + V(s * 0.4f, -0.02f, 0), q + V(s * 0.4f, -0.16f, 0.1f), 0.04f, 0.04f, Dark);
            }
            var pc = q + Y * 0.28f;
            b.RoundBox(pc, V(0.62f, 0.48f, 0.4f), 0.03f, c2, 2);
            Span<Vector3> dot = stackalloc Vector3[8];
            for (int i = 0; i < N(4, 0); i++)
            {
                for (int k = 0; k < 8; k++) { float a = Mathf.Tau * k / 8f; dot[k] = pc + V((i & 1) * 0.42f - 0.21f + 0.045f * Mathf.Cos(a), (i >> 1) * -0.26f + 0.09f + 0.045f * Mathf.Sin(a), -0.202f); }
                b.Fan(c1, Fwd, dot);
            }
            b.Box(pc, V(0.12f, 0.5f, 0.42f), c1); b.Box(pc + Y * 0.02f, V(0.64f, 0.11f, 0.43f), c1);
            b.RoundBox(pc + Y * 0.2f, V(0.67f, 0.12f, 0.45f), 0.03f, c2.Lightened(0.1f), 2); b.Box(pc + Y * 0.2f, V(0.13f, 0.13f, 0.47f), c1);
            Bow(b, pc + V(0, 0.27f, -0.05f), X, Y, Fwd, 0.42f, c1, false);
            if (snow) b.Lump(pc + V(0.18f, 0.27f, 0.04f), V(0.14f, 0.05f, 0.16f), SnowC, 4, 1, 0.08f);
            b.HangingLantern(V(GiftMeshes.LanternAt.X, 2.13f, FZ - 0.12f), 0.1f, 0.85f);

            // parcels heaped in a crate beside it
            const float cx = 1.95f;
            using (b.PushXf(V(cx, 0, 0))) OpenCrate(b, 0.62f, 0.52f, 0.42f, Pale);
            foreach (var (x, y, z, s, yaw, paper, tie) in new[] { (-0.12f, 0.3f, -0.05f, 0.32f, 0.25f, c1, White), (0.16f, 0.34f, 0.08f, 0.26f, -0.35f, Palette.Hex("#8fd0b8"), Gold), (0.02f, 0.6f, 0f, 0.22f, 0.7f, Palette.Hex("#f2c14e"), Palette.Hex("#c8453a")) })
                using (b.PushXf(new Transform3D(new Basis(Y, yaw), V(cx + x, y + s * 0.4f, z))))
                {
                    b.RoundBox(Vector3.Zero, V(s, s * 0.8f, s), 0.02f, paper, 1);
                    b.Box(Vector3.Zero, V(s * 0.2f, s * 0.82f, s * 1.03f), tie); b.Box(Vector3.Zero, V(s * 1.03f, s * 0.82f, s * 0.2f), tie);
                    Bow(b, Y * (s * 0.42f), X, V(0, 0.87f, 0.5f), V(0, 0.5f, -0.87f), s * 0.55f, tie, false);
                }
            InSnow = false;
        }
    }
}
