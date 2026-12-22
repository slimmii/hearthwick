// The doctor's practice's furniture (sketched in tools/blender_sketch/practice.py): the sickbed, the medicine cabinet,
// the apothecary's bench and the folding screen.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        static readonly Color Sage = Palette.Hex("#8fb98a");
        static readonly Color HerbGreen = Palette.Hex("#6f9a4a");
        static readonly Color Lavender = Palette.Hex("#9d86c9");
        static readonly Color[] Potions = { Palette.Hex("#4f9a6a"), Palette.Hex("#8a5a3a"), Palette.Hex("#5a7fbf"), Palette.Hex("#b5643c"), Palette.Hex("#7d5bc9") };

        /// <summary>An apothecary's bottle standing on p: a round-shouldered body, a cork and a paper label.</summary>
        static void ApoBottle(MeshBuilder b, Vector3 p, Color c, float s = 1f)
        {
            using (b.Of(Finish.Glass)) Turn(b, p, c, 10, 0, 0, 0.05f * s, 0, 0.055f * s, 0.02f * s, 0.055f * s, 0.12f * s, 0.03f * s, 0.17f * s, 0.02f * s, 0.185f * s, 0.028f * s, 0.2f * s, 0, 0.2f * s);
            b.Cylinder(p + Y * (0.19f * s), p + Y * (0.23f * s), 0.018f * s, 0.022f * s, Palette.WoodLight, N(7, 4));
            Label(b, p, 0.056f * s, 0.045f * s, 0.11f * s);
        }

        /// <summary>A paper label round the front of something standing on p, r its radius.</summary>
        static void Label(MeshBuilder b, Vector3 p, float r, float y0, float y1)
        {
            int n = N(4, 1); var g = new Vector3[2, n + 1]; float W(int j) => -Mathf.Pi * 0.5f + (j / (float)n - 0.5f) * 1.7f;
            for (int j = 0; j <= n; j++) { g[0, j] = p + D(W(j)) * (r + 0.0015f) + Y * y0; g[1, j] = p + D(W(j)) * (r + 0.0015f) + Y * y1; }
            b.Grid(g, Paper, inside: (_, _) => p + Y * ((y0 + y1) * 0.5f));
        }

        /// <summary>A labelled jar with a wooden lid standing on p, glazed, a blue line round it.</summary>
        static void ApoJar(MeshBuilder b, Vector3 p, Color c, float h = 0.16f, float r = 0.06f)
        {
            using (b.Of(Finish.Gloss)) Turn(b, p, c, 11, 0, 0, r * 0.8f, 0, r * 0.86f, h * 0.06f, r, h * 0.3f, r, h * 0.75f, r * 0.8f, h * 0.92f, r * 0.84f, h);
            Turn(b, p + Y * h, Palette.WoodDark, 10, r * 0.86f, -0.004f, r * 0.9f, 0.006f, r * 0.8f, 0.018f, r * 0.25f, 0.024f, r * 0.3f, 0.04f, 0, 0.046f);
            Label(b, p, r, h * 0.36f, h * 0.7f);
        }

        /// <summary>A bunch of herbs hung head down from p: a tie, the stems, sprigs of leaves; lavender has its spikes.</summary>
        static void HerbBundle(MeshBuilder b, Vector3 p, Color c, float len = 0.3f)
        {
            int seed = (int)(p.X * 97f) & 0xff; var stem = HerbGreen.Darkened(0.15f);
            b.Cylinder(p, p - Y * 0.07f, 0.006f, 0.006f, Rope, 4, false, false); Turn(b, p - Y * 0.105f, Rope, 7, 0.02f, 0, 0.028f, 0.008f, 0.028f, 0.026f, 0.02f, 0.034f);
            if (!Rich) { b.Ellipsoid(p - Y * (0.12f + len * 0.5f), V(0.065f, len * 0.5f, 0.05f), c, 4, 6); return; }
            for (int k = 0; k < 8; k++)
            {
                float a = k * 2.4f, l = len * (0.72f + 0.45f * H(seed, k)); var t = p + D(a) * (0.022f + 0.05f * Mathf.Sqrt((k + 0.5f) / 8f)) - Y * (0.1f + l); var o = p - Y * 0.1f + D(a) * 0.012f;
                b.Limb(o + Y * 0.045f - D(a) * 0.004f, t, 0.0045f, 0.003f, stem, 3);
                if (c == Lavender) { Loft(b, Vary(c, seed, k, 0.3f), 5, new[] { o.Lerp(t, 0.5f), o.Lerp(t, 0.7f), t, t - Y * 0.02f }, new[] { 0.006f, 0.017f, 0.014f, 0.002f }); continue; }
                for (int q = 0; q < 5; q++) { float u = 0.35f + 0.65f * q / 4f; var m = o.Lerp(t, u); var way = (D(a + q * 2.1f) - Y * 0.9f).Normalized(); b.Blade(m, m + way * (0.06f - 0.02f * u), 0.017f, Vary(c, seed + k, q, 0.34f), 0.25f, 2); }
            }
        }

        /// <summary>A stone mortar with its pestle standing on p.</summary>
        static void Mortar(MeshBuilder b, Vector3 p, float s = 1f)
        {
            using (b.Of(Finish.Stone)) Turn(b, p, Palette.Stone, 14, 0, 0, 0.066f * s, 0, 0.07f * s, 0.012f * s, 0.045f * s, 0.026f * s, 0.06f * s, 0.04f * s, 0.09f * s, 0.08f * s, 0.1f * s, 0.125f * s, 0.086f * s, 0.126f * s, 0.07f * s, 0.08f * s, 0, 0.06f * s);
            b.Lump(p + Y * (0.08f * s), V(0.066f, 0.02f, 0.066f) * s, HerbGreen, 3, N(1, 0), 0.14f);
            Loft(b, Palette.Stone.Lightened(0.15f), 8, new[] { p + V(0, 0.08f, 0) * s, p + V(0.012f, 0.12f, -0.01f) * s, p + V(0.05f, 0.21f, -0.035f) * s, p + V(0.056f, 0.23f, -0.04f) * s }, new[] { 0.024f * s, 0.016f * s, 0.014f * s, 0.018f * s });
        }

        /// <summary>Brass scales standing on p, one pan a little lower: a pinch of herbs against a weight.</summary>
        static void Scales(MeshBuilder b, Vector3 p)
        {
            Turn(b, p, Brass, 12, 0.08f, 0, 0.085f, 0.012f, 0.06f, 0.022f, 0.024f, 0.036f, 0.014f, 0.07f, 0.022f, 0.11f, 0.012f, 0.15f, 0.011f, 0.27f, 0.02f, 0.285f, 0.01f, 0.31f, 0, 0.32f);
            b.Sweep(new[] { p + V(-0.17f, 0.255f, 0), p + V(-0.09f, 0.285f, 0), p + V(0, 0.28f, 0), p + V(0.09f, 0.268f, 0), p + V(0.17f, 0.232f, 0) }, new[] { 0.006f, 0.01f, 0.014f, 0.01f, 0.006f }, new[] { 0.006f, 0.008f, 0.01f, 0.008f, 0.006f }, Brass, 6);
            foreach (int s in Sides)
            {
                var top = p + V(s * 0.17f, s < 0 ? 0.255f : 0.232f, 0); var pan = top - Y * 0.15f;
                for (int k = 0; k < N(3, 1); k++) b.Cylinder(top, pan + D(k * 2.1f + 0.5f) * 0.062f + Y * 0.018f, 0.0025f, 0.0025f, Brass, 3, false, false);
                Turn(b, pan, Brass, 12, 0, 0, 0.045f, 0.004f, 0.07f, 0.02f, 0.064f, 0.02f, 0.04f, 0.008f, 0, 0.006f);
                if (s < 0) b.Lump(pan + Y * 0.018f, V(0.04f, 0.018f, 0.036f), HerbGreen, 5, N(1, 0), 0.2f); else Turn(b, pan + Y * 0.006f, Iron, 8, 0.022f, 0, 0.022f, 0.03f, 0.008f, 0.034f, 0.012f, 0.046f, 0, 0.05f);
            }
        }

        /// <summary>A plain high cot (two tiles, its head to the wall): four posts, rails, a mattress with a white sheet, a
        /// pillow, a folded blanket at the foot (the colour) and the patient's slate hung on the footboard.</summary>
        static void Sickbed(MeshBuilder b, int color, int seed)
        {
            float back = T - 0.14f, front = -T + 0.18f;
            float zc = (back + front) * 0.5f, len = back - front, w = 0.95f;
            var blanket = Pick(color, Sage);
            // white painted, on turned posts; spindles at its head and foot, a cross of flowers carved at the head
            var paint = Linen.Darkened(0.04f);
            foreach (int s in Sides)
            {
                Turned(b, V(s * w * 0.5f, 0, back - 0.05f), 1.06f, 0.056f, paint, Brass); Turned(b, V(s * w * 0.5f, 0, front + 0.05f), 0.74f, 0.052f, paint, Brass);
                b.RoundBox(V(s * w * 0.5f, 0.4f, zc), V(0.07f, 0.14f, len - 0.08f), 0.025f, paint, 1); Post(b, V(s * w * 0.5f, 0.14f, front + 0.08f), V(s * w * 0.5f, 0.14f, back - 0.08f), 0.024f, paint);
                if (Rich) for (int k = 0; k < 4; k++) b.Fan(blanket.Darkened(0.05f), X * s, [V(s * (w * 0.5f + 0.0355f), 0.37f, front + 0.3f + 0.62f * k), V(s * (w * 0.5f + 0.0355f), 0.4f, front + 0.44f + 0.62f * k), V(s * (w * 0.5f + 0.0355f), 0.43f, front + 0.3f + 0.62f * k), V(s * (w * 0.5f + 0.0355f), 0.4f, front + 0.16f + 0.62f * k)]);
            }
            foreach (var (z, y0, y1, up) in new[] { (back - 0.05f, 0.6f, 0.96f, 0.16f), (front + 0.05f, 0.44f, 0.64f, 0.05f) })
            {
                b.RoundBox(V(0, y0, z), V(w - 0.06f, 0.06f, 0.045f), 0.015f, paint, 1);
                var top = new Vector3[7]; for (int k = 0; k < 7; k++) { float t = k / 3f - 1f; top[k] = V(t * (w * 0.5f - 0.03f), y1 + up * (1f - t * t), z); }
                b.Sweep(top, Same(0.03f, 7), Same(0.028f, 7), paint, N(7, 4));
                for (int k = 0; k < N(7, 3); k++) { float t = ((k + 0.5f) / N(7, 3) * 2f - 1f) * 0.84f; Turn(b, V(t * w * 0.5f, y0, z), paint, 6, 0.012f, 0, 0.02f, 0.04f, 0.012f, 0.09f, 0.012f, y1 + up * (1f - t * t) - y0); }
                Rosette(b, V(0, y1 + up * 0.45f, z - 0.025f), X, Fwd, up > 0.1f ? 0.1f : 0.06f, blanket, Linen, 4);
            }
            // a mattress in ticking, the sheet turned down over it, a plump pillow, a knitted blanket folded at the foot
            Cushion(b, V(0, 0.5f, zc), w - 0.08f, 0.15f, len - 0.12f, Palette.Hex("#e6dcc4"), blanket);
            using (b.Of(Finish.Cloth))
            {
                b.RoundBox(V(0, 0.565f, zc - 0.12f), V(w - 0.07f, 0.05f, len - 0.62f), 0.022f, Linen, 1); b.RoundBox(V(0, 0.592f, back - 0.72f), V(w - 0.05f, 0.03f, 0.24f), 0.014f, blanket.Lerp(Linen, 0.7f), 1);
                foreach (int s in Sides) b.RoundBox(V(s * (w * 0.5f - 0.028f), 0.51f, zc - 0.1f), V(0.03f, 0.14f, len - 0.66f), 0.014f, Linen, 1);
                for (int k = 0; k < 3; k++) b.RoundBox(V(0, 0.605f + 0.034f * k, front + 0.42f - 0.006f * k), V(w - 0.05f - 0.012f * k, 0.036f, 0.44f - 0.02f * k), 0.016f, k == 1 ? blanket.Lightened(0.3f) : blanket, 1);
                if (Rich) for (int k = 0; k < 13; k++) { float x = (k / 12f - 0.5f) * (w - 0.12f); b.Blade(V(x, 0.672f, front + 0.21f), V(x + 0.01f, 0.6f, front + 0.185f), 0.012f, blanket.Lightened(0.35f), 0f, 1); }
            }
            using (b.PushXf(Rot(X, -10f, V(0, 0.65f, back - 0.36f)))) Cushion(b, Vector3.Zero, w - 0.24f, 0.19f, 0.42f, Palette.White, blanket);
            using (b.PushXf(Rot(Vector3.Right, 8f, V(0.18f, 0.6f, front - 0.01f))))
            {
                b.RoundBox(Vector3.Zero, V(0.24f, 0.3f, 0.02f), 0.01f, Palette.Wood, 1);
                b.Box(V(0, -0.01f, -0.012f), V(0.19f, 0.22f, 0.004f), Paper);
                for (int k = 0; k < 4; k++) b.Box(V(0, 0.06f - k * 0.045f, -0.015f), V(0.13f, 0.012f, 0.003f), Paper.Darkened(0.5f));
            }
            b.Cylinder(V(0.18f, 0.77f, front + 0.03f), V(0.18f, 0.72f, front - 0.01f), 0.005f, 0.005f, Rope, 4);
        }

        /// <summary>A tall apothecary's cabinet: a base of little labelled drawers with brass pulls, a work top, open
        /// shelves of bottles and jars above, a crown.</summary>
        static void MedicineCabinet(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 32);
            var wood = Pick(color, Palette.Wood);
            float w = 1.25f, d = 0.5f, zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            var dk = Palette.WoodDark; var li = wood.Lightened(0.12f); seed &= 0xffff;
            foreach (int sx in Sides) foreach (int sz in Sides) BunFoot(b, V(sx * (w * 0.5f - 0.07f), 0, zc + sz * (d * 0.5f - 0.07f)), 0.065f, 0.1f, dk);
            b.RoundBox(V(0, 0.115f, zc), V(w + 0.05f, 0.05f, d + 0.05f), 0.018f, dk, 1); b.Box(V(0, 0.51f, zc), V(w, 0.76f, d), wood);
            // twelve little drawers with a label and a pull each, painted by turns
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                {
                    float x = (c - 1) * 0.385f, y = 0.228f + r * 0.183f; var face = Rich && (r + c) % 2 == 0 ? Sage.Darkened(0.06f) : li;
                    b.RoundBox(V(x, y, fz - 0.004f), V(0.355f, 0.16f, 0.035f), 0.012f, face, 1);
                    b.Box(V(x, y + 0.036f, fz - 0.022f), V(0.15f, 0.052f, 0.006f), Brass); b.Box(V(x, y + 0.036f, fz - 0.0245f), V(0.13f, 0.034f, 0.005f), Paper); Knob(b, V(x, y - 0.034f, fz - 0.02f), 0.018f);
                }
            foreach (int s in Sides) Turned(b, V(s * (w * 0.5f - 0.005f), 0.14f, fz + 0.01f), 0.74f, 0.03f, dk);
            b.RoundBox(V(0, 0.915f, zc - 0.02f), V(w + 0.1f, 0.05f, d + 0.07f), 0.018f, Palette.WoodLight, 1);
            float hd = 0.3f, hz = Back1 - hd * 0.5f;
            Palings(b, V(0, 1.42f, Back1 - 0.02f), X, Fwd, w - 0.06f, 0.98f, 0.03f, 7, wood.Darkened(0.3f), seed);
            foreach (int s in Sides) { b.Box(V(s * (w * 0.5f - 0.035f), 1.42f, hz), V(0.06f, 0.98f, hd), wood); Turned(b, V(s * (w * 0.5f - 0.03f), 0.94f, hz - hd * 0.5f), 0.95f, 0.03f, li); if (Rich) b.Arch(V(s * (w * 0.5f - 0.05f), 1.72f, hz - hd * 0.5f), X * -s, 0.2f, 0.18f, 0.03f, 0.03f, li); }
            foreach (float y in new[] { 1.3f, 1.62f }) { b.RoundBox(V(0, y, hz), V(w - 0.08f, 0.035f, hd), 0.01f, wood, 1); b.Box(V(0, y + 0.045f, hz - hd * 0.5f + 0.012f), V(w - 0.1f, 0.012f, 0.012f), Brass); }
            Cornice(b, 1.9f, hz, w, hd, dk, li); Cresting(b, w * 0.8f, 2.06f, hz - hd * 0.5f - 0.02f, hz - hd * 0.5f + 0.02f, wood, 0.15f);
            foreach (float y in new[] { 0.95f, 1.32f, 1.64f })
            {
                float x = -w * 0.5f + 0.14f;
                while (x < w * 0.5f - 0.12f)
                {
                    double k = rnd.NextDouble();
                    if (k < 0.5) { ApoBottle(b, V(x, y, hz - 0.02f), Potions[rnd.Next(Potions.Length)], Rf(rnd, 0.85f, 1.15f)); x += 0.13f; }
                    else if (k < 0.85) { ApoJar(b, V(x + 0.02f, y, hz - 0.02f), Potions[rnd.Next(Potions.Length)].Lightened(0.25f), Rf(rnd, 0.12f, 0.2f), 0.065f); x += 0.17f; }
                    else x += 0.1f;
                }
            }
            Mortar(b, V(0.35f, 0.95f, fz + 0.1f), 0.8f);
        }

        /// <summary>A stout table against the wall with a rack of herbs hung up to dry behind it, pots underneath, and on
        /// top a mortar, scales, bottles, an open herbal and a basket of picked leaves.</summary>
        static void ApothecaryBench(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 33);
            var wood = Pick(color, Palette.Wood);
            float d = 0.75f, zc = Back1 - d * 0.5f;
            var dk = Palette.WoodDark; seed &= 0xffff;
            Boards(b, V(0, 0.875f, zc), V(2.5f, 0.07f, d), 4, Palette.WoodLight, seed); foreach (int s in Sides) b.RoundBox(V(s * 1.245f, 0.875f, zc), V(0.05f, 0.085f, d + 0.02f), 0.018f, dk, 1);
            foreach (int sx in Sides) foreach (int sz in Sides) Turned(b, V(sx * 1.1f, 0, zc + sz * 0.28f), 0.84f, 0.062f, wood);
            // an apron with three drawers, a shelf of pots below: herbs grow in two of them
            foreach (int sz in Sides) b.RoundBox(V(0, 0.76f, zc + sz * 0.29f), V(2.1f, 0.14f, 0.04f), 0.012f, wood, 1);
            for (int k = -1; k <= 1; k++) { Panel(b, V(k * 0.68f, 0.76f, zc - 0.312f), X, Fwd, 0.58f, 0.13f, wood.Lightened(0.1f), Sage, 0.025f, 0.02f); Knob(b, V(k * 0.68f, 0.76f, zc - 0.325f), 0.02f); }
            Boards(b, V(0, 0.17f, zc), V(2.24f, 0.04f, 0.62f), 3, wood, seed + 3);
            var pots = new[] { -0.75f, -0.25f, 0.3f, 0.8f };
            for (int i = 0; i < pots.Length; i++)
            {
                var q = V(pots[i], 0.19f, zc); var tc = Terracotta.Lightened(i * 0.04f);
                if (i == 1) { Woven(b, q, 0.12f, 0.16f, 0.16f, Wicker, 0.9f); FruitPile(b, q + Y * 0.12f, 0.13f, 0.045f, Palette.Hex("#c9d06a"), rnd, N(8, 4)); }
                else if (i == 3) { using (b.Of(Finish.Clay)) Turn(b, q, tc, 13, 0, 0, 0.09f, 0, 0.14f, 0.08f, 0.145f, 0.16f, 0.1f, 0.26f, 0.11f, 0.29f, 0.09f, 0.28f); b.Cylinder(q + Y * 0.28f, q + Y * 0.3f, 0.095f, 0.09f, Palette.WoodLight, N(10, 6)); }
                else { using (b.Of(Finish.Clay)) Turn(b, q, tc, 13, 0, 0, 0.08f, 0, 0.11f, 0.15f, 0.125f, 0.15f, 0.125f, 0.19f, 0.105f, 0.19f, 0.1f, 0.16f); b.Cylinder(q + Y * 0.165f, q + Y * 0.17f, 0.104f, 0.104f, Soil, N(10, 6), false, true); Leaves(b, q + Y * 0.17f, 0.13f, 0.13f, seed + i, N(12, 4), 0.09f); }
            }
            float rz = Back1 - 0.06f;
            foreach (int s in Sides) { Turned(b, V(s * 1.15f, 0.9f, rz), 0.86f, 0.036f, wood, Brass); if (Rich) b.Scroll(V(s * 1.06f, 1.65f, rz), X * -s, Y * -1f, 0.07f, 0.012f, -2.6f, 1.2f, 0.01f, Iron, 12, 4); }
            Post(b, V(-1.2f, 1.72f, rz), V(1.2f, 1.72f, rz), 0.026f, dk);
            var herbs = new[] { HerbGreen, HerbGreen.Lightened(0.15f), Lavender, HerbGreen.Darkened(0.1f), Palette.Hex("#c9b04a") };
            for (int i = 0; i < 9; i++) HerbBundle(b, V(-1.0f + i * 0.25f, 1.71f, rz - 0.02f), herbs[rnd.Next(herbs.Length)], Rf(rnd, 0.22f, 0.34f));
            float y = 0.91f;
            Mortar(b, V(-0.85f, y, zc - 0.1f));
            Scales(b, V(-0.35f, y, zc + 0.1f));
            for (int i = 0; i < 3; i++) ApoBottle(b, V(0.1f + i * 0.13f, y, zc + 0.18f - (i % 2) * 0.08f), Potions[rnd.Next(Potions.Length)]);
            OpenBook(b, V(0.62f, y, zc - 0.12f), -10f, 0.2f, 0.29f, Palette.Hex("#3f6b4a"));
            Candle(b, V(0.32f, y, zc - 0.22f));
            // a trug of leaves picked this morning
            var bk = V(1.0f, y, zc + 0.1f);
            Woven(b, bk, 0.11f, 0.15f, 0.1f, Wicker, 0.85f); Leaves(b, bk + Y * 0.07f, 0.12f, 0.08f, seed + 9, N(16, 5), 0.09f);
            if (Rich) { Rod(b, 0.011f, Wicker.Darkened(0.2f), bk + V(-0.15f, 0.09f, 0), bk + V(-0.12f, 0.22f, 0), bk + V(0, 0.27f, 0), bk + V(0.12f, 0.22f, 0), bk + V(0.15f, 0.09f, 0)); for (int k = 0; k < 4; k++) BuildingMesher.Blossom(b, bk + D(k * 1.6f) * 0.06f + Y * 0.15f, (Y + D(k * 1.6f) * 0.5f).Normalized(), 0.034f, k % 2 == 0 ? Lavender : Linen, k); }
        }

        /// <summary>Three cloth panels (the colour) in wooden frames, zig-zag, each with a little embroidered sprig.</summary>
        static void FoldingScreen(MeshBuilder b, int color, int seed)
        {
            var cloth = Pick(color, Linen);
            float pw = 0.46f, ph = 1.6f, x = -0.6f;
            foreach (float a in new[] { 30f, -30f, 30f })
            {
                float ra = Mathf.DegToRad(a);
                using (b.PushXf(V(x + Mathf.Cos(ra) * pw * 0.5f, 0, 0), a))
                {
                    foreach (int s in Sides) { Turned(b, V(s * (pw * 0.5f - 0.02f), 0.03f, 0), ph + 0.06f, 0.026f, Palette.Wood, Brass); Loft(b, Palette.WoodDark, 6, new[] { V(s * (pw * 0.5f - 0.02f), 0.025f, -0.08f), V(s * (pw * 0.5f - 0.02f), 0.05f, 0), V(s * (pw * 0.5f - 0.02f), 0.025f, 0.08f) }, new[] { 0.02f, 0.032f, 0.02f }); }
                    // the cloth between two rails, the upper one bowed; its border, a tree in blossom sewn on it with a bird
                    float hw = pw * 0.5f - 0.045f, y0 = 0.2f, y1 = ph - 0.04f; float Top(float t) => y1 + 0.09f * (1f - t * t);
                    int n = N(8, 2); var rail = new Vector3[n + 1]; for (int k = 0; k <= n; k++) { float t = 2f * k / n - 1f; rail[k] = V(t * (hw + 0.015f), Top(t) + 0.02f, 0); }
                    b.Sweep(rail, Same(0.024f, n + 1), Same(0.022f, n + 1), Palette.Wood, N(6, 4)); b.RoundBox(V(0, y0 - 0.02f, 0), V(pw - 0.05f, 0.05f, 0.04f), 0.014f, Palette.Wood, 1);
                    b.RoundBox(V(0, y0 - 0.1f, 0), V(pw - 0.06f, 0.1f, 0.02f), 0.008f, Palette.Wood.Lightened(0.1f), 1);
                    using (b.Of(Finish.Cloth))
                        foreach (int s in Sides)
                        {
                            var g = new Vector3[2, n + 1]; for (int k = 0; k <= n; k++) { float t = 2f * k / n - 1f, z = s * (0.006f + (Rich ? 0.005f * Mathf.Sin(k * 1.9f) : 0f)); g[0, k] = V(t * hw, y0, z); g[1, k] = V(t * hw, Top(t), z); }
                            b.Grid(g, cloth, inside: (r, k) => g[r, k] - V(0, 0, s)); float zz = s * 0.0145f;
                            if (!Rich) continue;
                            foreach (int q in Sides) b.Fan(Sage, V(0, 0, s), [V(q * hw, y0, zz), V(q * (hw - 0.026f), y0, zz), V(q * (hw - 0.026f), y1, zz), V(q * hw, y1, zz)]);
                            b.Sweep(new[] { V(-0.04f, y0 + 0.02f, zz), V(0.03f, y0 + 0.4f, zz), V(-0.03f, y0 + 0.8f, zz), V(0.05f, y0 + 1.12f, zz) }, Same(0.003f, 4), new[] { 0.016f, 0.012f, 0.009f, 0.004f }, Withy, 4);
                            for (int k = 0; k < 6; k++)
                            {
                                float u = 0.25f + 0.13f * k; int q = (k & 1) * 2 - 1; var o = V(k % 3 == 0 ? 0.01f : -0.01f, y0 + 1.12f * u, zz); var tip = o + V(q * 0.105f, 0.11f, 0);
                                b.Sweep(new[] { o, o + V(q * 0.06f, 0.035f, 0), tip }, Same(0.003f, 3), new[] { 0.007f, 0.005f, 0.003f }, Withy, 4);
                                Rosette(b, tip, X, V(0, 0, s), 0.036f, k % 3 == 0 ? Linen.Lerp(Barn, 0.35f) : Palette.Hex("#e89aa8"), Gilt, 5);
                                foreach (int e in Sides) b.Blade(o + V(q * 0.05f, 0.03f, 0), o + V(q * 0.06f + e * 0.03f, 0.03f + 0.045f * e, s * 0.004f), 0.012f, HerbGreen, 0f, 2);
                            }
                            Rosette(b, V(0.05f, y0 + 1.17f, zz), X, V(0, 0, s), 0.045f, Palette.Hex("#e89aa8"), Gilt, 5);
                        }
                }
                x += Mathf.Cos(ra) * pw;
            }
        }
    }
}
