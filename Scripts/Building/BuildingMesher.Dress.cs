// What walls are dressed with (sketched in tools/blender_sketch/houselook.py): a foot of field stones and stones up the
// corners, bare brick where the plaster came off, joists' ends and pegs on timber framing; leaded windows with curtains,
// planked shutters with a carved hole and flower boxes running over; a door's strap hinges and ring, a tiled hood over it
// on carved brackets, a lantern beside it; a chimney of stones with clay pots. Straight walls and towers' round ones share
// it: a face is a function at(s) of the metres along it (a point on it at the lot's ground, along, out).
// Only where houses are dressed in full (Rich, BuildingMesher.Tiles.cs); what is left without it is in the callers.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        internal static readonly Color[] FieldStones = { Palette.Hex("#a49c90"), Palette.Hex("#8f8a84"), Palette.Hex("#b5aa98"), Palette.Hex("#99907f"), Palette.Hex("#86837f") };
        internal static readonly Color[] Bricks = { Palette.Hex("#b5654a"), Palette.Hex("#a2553f"), Palette.Hex("#c47a58"), Palette.Hex("#8f4c3c") };
        internal static readonly Color StoneMortar = Palette.Hex("#8b8175"), BrickMortar = Palette.Hex("#cbb594"), Lead = Palette.Hex("#4a4640"), DarkIron = Palette.Hex("#3e4049");
        internal static readonly Color[] CurtainC = { Palette.Hex("#f2e3cf"), Palette.Hex("#d98a7c"), Palette.Hex("#8fb4c0"), Palette.Hex("#e3bd6a"), Palette.Hex("#a9b98a") };
        internal static readonly Color[] LeafC = { Palette.Hex("#4f9440"), Palette.Hex("#6cb04e"), Palette.Hex("#3c7c3c"), Palette.Hex("#86bf58") };
        internal static readonly Color[] BlossomC = { Palette.Hex("#f08fb0"), Palette.Hex("#e2543f"), Palette.Hex("#f6c84c"), Palette.Hex("#fbf7ee"), Palette.Hex("#a77be0"), Palette.Hex("#f79a4a") };

        internal static T Pick<T>(T[] of, float h) => of[Math.Min(of.Length - 1, (int)(h * of.Length))];

        // ------------------------------------------------------------------ stones and bricks

        /// <summary>A stone or a brick on a face: its outline at o (w along u, h along v), its front inset by ch and d out, its corners
        /// up to jit off.</summary>
        internal static void Pillow(MeshBuilder b, Vector3 o, Vector3 u, Vector3 v, Vector3 n, float w, float h, float d, Color col, int seed, float ch = 0.03f, float jit = 0.02f)
        {
            float J(int k) => (H(seed, 40 + k) - 0.5f) * 2f * jit;
            Vector3 B(int i) => o + u * ((i is 1 or 2 ? w : 0f) + J(i)) + v * ((i >= 2 ? h : 0f) + J(i + 4));
            Vector3 F(int i) => o + u * ((i is 1 or 2 ? w - ch : ch) + J(i)) + v * ((i >= 2 ? h - ch : ch) + J(i + 4)) + n * (d * (0.8f + 0.4f * H(seed, 50 + i)));
            b.Fan(col, n, [F(0), F(1), F(2), F(3)]);
            b.Fan(col.Darkened(0.22f), n - v, [B(0), B(1), F(1), F(0)]);
            b.Fan(col.Darkened(0.06f), n + u, [B(1), B(2), F(2), F(1)]);
            b.Fan(col.Lightened(0.12f), n + v, [B(2), B(3), F(3), F(2)]);
            b.Fan(col.Darkened(0.1f), n - u, [B(3), B(0), F(0), F(3)]);
        }

        /// <summary>Field stones along a face from s0 to s1, in courses that begin at the heights in rows (the last is their top).</summary>
        internal static void StoneRun(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s0, float s1, ReadOnlySpan<float> rows, int seed,
            float d = 0.1f, float wMin = 0.26f, float wMax = 0.6f, float moss = 0.3f, Color? tint = null)
        {
            using var _ = b.Of(Finish.Stone);
            for (int r = 0; r + 1 < rows.Length; r++)
            {
                float s = s0;
                for (int k = 0; s < s1 - 0.02f; k++)
                {
                    float w = wMin + (wMax - wMin) * H(seed + r * 31, k);
                    if (s1 - (s + w) < wMin * 0.8f) w = s1 - s;
                    var (p, u, n) = at(s + w * 0.5f);
                    int sd = seed + r * 71 + k * 3;
                    var c = Tone(Pick(FieldStones, H(sd, 1)), (H(sd, 2) - 0.5f) * 0.12f);
                    if (tint is { } to) c = c.Lerp(to, 0.6f);
                    if (H(sd, 3) < moss) c = c.Lerp(MossDark, 0.3f + 0.25f * H(sd, 4));
                    Pillow(b, p + Vector3.Up * (rows[r] + 0.008f) + u * (0.008f - w * 0.5f), u, Vector3.Up, n, w - 0.016f, rows[r + 1] - rows[r] - 0.016f, d * (0.8f + 0.5f * H(sd, 5)), c, sd, 0.04f);
                    s += w;
                }
            }
        }

        /// <summary>Stones up an outside corner, long and short by turns: v where the walls' faces meet, (ox, oz) outwards.</summary>
        internal static void Quoins(MeshBuilder b, Vector3 v, float ox, float oz, float y0, float y1, int seed)
        {
            using var _ = b.Of(Finish.Stone);
            float y = y0, was = b.Bevel;
            b.Bevel = 0.035f;
            for (int k = 0; y < y1 - 0.1f; k++)
            {
                float h = Math.Min(0.3f + 0.08f * H(seed, k), y1 - y);
                if (y1 - (y + h) < 0.12f) h = y1 - y;
                const float proud = 0.05f;
                float a = (k & 1) == 1 ? 0.5f : 0.3f, c = 0.8f - a;
                var col = Tone(Pick(FieldStones, H(seed, k + 9)), (H(seed, k + 20) - 0.5f) * 0.1f);
                b.Box(v + new Vector3(ox * (proud - a * 0.5f), y + h * 0.5f, oz * (proud - c * 0.5f)), new Vector3(a, h - 0.02f, c), col);
                y += h;
            }
            b.Bevel = was;
        }

        /// <summary>Where the plaster came off a wall: a few courses of brick round s, from y up.</summary>
        internal static void BareBrick(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s, float y, int seed)
        {
            using var _ = b.Of(Finish.Clay);
            var (p, u, n) = at(s);
            int rows = 4 + (int)(H(seed, 1) * 3f);
            const float bw = 0.23f, bh = 0.085f;
            float Half(int r) => (0.24f + 0.34f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, (r + 0.5f) / rows * 0.8f + 0.12f))) * (0.8f + 0.4f * H(seed, r + 3));
            float Mid(int r) => (H(seed, r + 30) - 0.5f) * 0.1f;
            Vector3 Q(float x, float yy, float o) => p + u * x + Vector3.Up * yy + n * o;
            for (int r = 0; r < rows; r++)
            {
                int r1 = Math.Min(r + 1, rows - 1);
                float a = Mid(r) - Half(r), e = Mid(r) + Half(r), yy = y + r * bh;
                // (the mortar behind, out to the plaster's broken edge)
                b.Fan(BrickMortar, n, [Q(a - 0.045f, yy, 0.005f), Q(e + 0.045f, yy, 0.005f), Q(Mid(r1) + Half(r1) + 0.045f, yy + bh, 0.005f), Q(Mid(r1) - Half(r1) - 0.045f, yy + bh, 0.005f)]);
                int k = 0;
                for (float x = a - ((r & 1) == 1 ? 0f : bw * 0.5f); x < e - 0.03f; x += bw, k++)
                {
                    float x0 = Math.Max(x, a), x1 = Math.Min(x + bw, e);
                    if (x1 - x0 < 0.05f) continue;
                    Pillow(b, Q(x0 + 0.006f, yy + 0.005f, 0.004f), u, Vector3.Up, n, x1 - x0 - 0.012f, bh - 0.012f, 0.018f, Pick(Bricks, H(seed + r * 11, k + 99)), seed + r * 7 + k, 0.008f, 0.004f);
                }
            }
        }

        // ------------------------------------------------------------------ windows

        /// <summary>What shines out of a window at night: warm, each a little otherwise.</summary>
        internal static Color WindowLight(int seed) => Palette.Hex("#ffd27a").Lerp(H(seed, 11) < 0.5f ? Palette.Hex("#ffb45a") : Palette.Hex("#ffe7ae"), H(seed, 12)).Darkened(H(seed, 13) < 0.2f ? 0.35f : 0f);

        /// <summary>Curtains and lead on the glass of a window, w by h, p the middle of its lower edge, o how far along n: diamonds, or
        /// (not lead) wooden bars.</summary>
        internal static void Panes(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float w, float h, float o, int seed, bool lead)
        {
            Vector3 Q(float x, float y, float z) => p + u * x + Vector3.Up * y + n * (o + z);
            var cc = Pick(CurtainC, H(seed, 1));
            using (b.Of(Finish.Cloth))
                foreach (int sd in new[] { -1, 1 })
                {
                    b.Fan(cc, n, [Q(sd * w * 0.5f, h, 0.004f), Q(sd * w * 0.1f, h, 0.004f), Q(sd * w * 0.2f, h * 0.62f, 0.004f), Q(sd * w * 0.36f, h * 0.3f, 0.004f), Q(sd * w * 0.5f, h * 0.24f, 0.004f)]);
                    b.Fan(cc.Darkened(0.2f), n, [Q(sd * w * 0.38f, h * 0.34f, 0.007f), Q(sd * w * 0.5f, h * 0.3f, 0.007f), Q(sd * w * 0.5f, h * 0.24f, 0.007f), Q(sd * w * 0.36f, h * 0.26f, 0.007f)]);
                }
            void Bar(float x0, float y0, float x1, float y1, float r, Color c, float o = 0.01f)
            {
                float dx = y1 - y0, dy = x0 - x1, l = Mathf.Sqrt(dx * dx + dy * dy);
                dx *= r / l; dy *= r / l;
                b.Fan(c, n, [Q(x0 - dx, y0 - dy, o), Q(x0 + dx, y0 + dy, o), Q(x1 + dx, y1 + dy, o), Q(x1 - dx, y1 - dy, o)]);
            }
            if (!lead)
            {
                Bar(0f, 0f, 0f, h, 0.026f, Made.Frame, 0.012f);
                Bar(-w * 0.5f, h * 0.64f, w * 0.5f, h * 0.64f, 0.022f, Made.Frame);
                Bar(-w * 0.5f, h * 0.32f, w * 0.5f, h * 0.32f, 0.018f, Made.Frame);
                return;
            }
            float cell = w / 3f, lean = h / 1.25f;
            foreach (int sd in new[] { -1, 1 })
                for (int i = -3; i < 3; i++)
                {
                    // (a line from the sill up to the head, cut to the pane)
                    float x0 = -w * 0.5f + i * cell, x1 = x0 + lean, a = Mathf.Clamp((-w * 0.5f - x0) / lean, 0f, 1f), e = Mathf.Clamp((w * 0.5f - x0) / lean, 0f, 1f);
                    if ((e - a) * h < 0.05f) continue;
                    Bar(sd * (x0 + lean * a), a * h, sd * (x0 + lean * e), e * h, 0.008f, Lead);
                }
        }

        /// <summary>A window's outside on a face, p the middle of its sill: shutters of planks (each: how wide, 0 none) and a flower
        /// box.</summary>
        internal static void WindowDress(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float w, float h, float o, int seed, Color shutter, float left, float right, bool flowers, bool snow)
        {
            Vector3 Q(float x, float y, float z) => p + u * x + Vector3.Up * y + n * z;
            foreach (int sd in new[] { -1, 1 })
            {
                float sw = sd < 0 ? left : right;
                if (sw < 0.1f) continue;
                float c0 = sd * (w * 0.5f + 0.14f + sw * 0.5f);
                int planks = sw > 0.25f ? 3 : 2;
                using (b.Of(Finish.Wood))
                {
                    for (int i = 0; i < planks; i++)
                        b.Slab(Q(c0 + (i - (planks - 1) * 0.5f) * sw / planks, h * 0.5f + 0.02f, o + 0.02f), u, n, new Vector3(sw / planks - 0.012f, h - (planks == 3 && i == 1 ? 0.06f : 0.11f), 0.04f), Tone(shutter, (H(seed, 10 + i + sd) - 0.5f) * 0.14f));
                    foreach (float y in new[] { 0.2f, 0.8f }) b.Slab(Q(c0, h * y, o + 0.05f), u, n, new Vector3(sw * 0.94f, 0.07f, 0.03f), shutter.Darkened(0.18f), sharp: true);
                }
                const float r = 0.075f;
                if (planks == 3) b.Fan(shutter.Darkened(0.6f), n, [Q(c0, h * 0.5f - r, o + 0.0425f), Q(c0 + r * 0.7f, h * 0.5f, o + 0.0425f), Q(c0, h * 0.5f + r, o + 0.0425f), Q(c0 - r * 0.7f, h * 0.5f, o + 0.0425f)]);
                foreach (float y in new[] { 0.2f, 0.8f }) b.Slab(Q(sd * (w * 0.5f + 0.17f), h * y, o + 0.07f), u, n, new Vector3(0.1f, 0.035f, 0.012f), DarkIron, sharp: true);
            }
            if (flowers) FlowerBox(b, Q(0f, -0.14f, 0.2f), u, n, w + 0.24f, seed, snow);
        }

        /// <summary>A window box of planks, leaves in heaps over its rim, flowers of two kinds, tendrils down its front; p: the middle of
        /// its rim. In the snow it is heaped with that.</summary>
        internal static void FlowerBox(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float w, int seed, bool snow)
        {
            Vector3 Q(float x, float y, float z) => p + u * x + Vector3.Up * y + n * z;
            b.Slab(Q(0, -0.19f, 0), u, n, new Vector3(w * 0.94f, 0.115f, 0.26f), Made.Wood.Darkened(0.08f));
            b.Slab(Q(0, -0.07f, 0), u, n, new Vector3(w, 0.115f, 0.29f), Made.Wood.Lightened(0.04f));
            foreach (int sd in new[] { -1, 1 }) b.Slab(Q(sd * w * 0.36f, -0.13f, 0.15f), u, n, new Vector3(0.07f, 0.25f, 0.025f), Made.WoodDark, sharp: true);
            const int m = 5;
            for (int i = 0; i < m; i++)
            {
                float x = (i / (m - 1f) - 0.5f) * (w - 0.18f), r = 0.12f + 0.05f * H(seed, 70 + i);
                using (b.PushXf(new Transform3D(new Basis(u, Vector3.Up, n), Q(x, 0.03f + 0.03f * H(seed, 80 + i), 0.03f))))
                    b.Lump(Vector3.Zero, new Vector3(r * 1.25f, r * (snow ? 0.7f : 1f), r * 1.1f), snow ? RoofSnow : Pick(LeafC, H(seed, 90 + i)), seed + i, 0, 0.3f, buried: q => q.Y < -0.05f);
            }
            if (snow) return;
            int kind = (int)(H(seed, 61) * 6f);
            for (int i = 0; i < 8; i++)
                Blossom(b, Q((H(seed, 100 + i) - 0.5f) * (w - 0.1f), 0.1f + 0.11f * H(seed, 110 + i), 0.02f + 0.14f * H(seed, 120 + i)), (n * 0.8f + Vector3.Up).Normalized(),
                    0.075f + 0.03f * H(seed, 130 + i), BlossomC[(kind + i % 2 * 2) % 6], seed + i);
            for (int i = 0; i < 4; i++)
            {
                float x = (i / 3f - 0.5f) * (w - 0.16f) + (H(seed, 140 + i) - 0.5f) * 0.08f;
                int leaves = (int)((0.18f + 0.26f * H(seed, 150 + i)) / 0.075f);
                for (int k = 0; k < leaves; k++)
                {
                    float way = (k & 1) == 0 ? 1f : -1f;
                    LeafOn(b, Q(x + 0.03f * way, -0.02f - k * 0.075f, 0.18f + 0.01f * k), u * (way * 0.7f) + Vector3.Down, n, 0.09f, LeafC[(i + k) % 4]);
                }
            }
        }

        /// <summary>A wicker basket hanging under p on three chains, heaped with leaves and flowers that trail over its rim (in the
        /// snow: with that).</summary>
        internal static void HangingBasket(MeshBuilder b, Vector3 p, int seed, bool snow, float drop = 0.5f)
        {
            var c = p + Vector3.Down * drop;
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3f + seed;
                b.Cylinder(p, c + new Vector3(Mathf.Cos(a) * 0.2f, 0, Mathf.Sin(a) * 0.2f), 0.007f, 0.007f, DarkIron, 3, false, false);
            }
            using (b.Of(Finish.Straw)) b.Lathe(c, new Vector2[] { new(0f, -0.2f), new(0.1f, -0.185f), new(0.17f, -0.11f), new(0.2f, -0.02f), new(0.215f, 0f), new(0.19f, 0.015f) }, Palette.Hex("#a9834f"), 10, colorAt: (i, j) => Palette.Hex("#a9834f").Darkened(((i + j) & 1) * 0.16f));
            if (!Rich) { b.Lump(c + Vector3.Up * 0.05f, new Vector3(0.24f, 0.16f, 0.24f), snow ? RoofSnow : LeafC[seed & 3], seed, 0, 0.3f); return; }
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5f, r = i == 0 ? 0f : 0.12f;
                b.Lump(c + new Vector3(Mathf.Cos(a) * r, 0.05f + (i == 0 ? 0.05f : 0f), Mathf.Sin(a) * r), new Vector3(0.13f, 0.11f, 0.13f), snow ? RoofSnow : Pick(LeafC, H(seed, i)), seed + i, 0, 0.3f);
            }
            if (snow) return;
            int kind = (int)(H(seed, 61) * 6f);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Tau * (i + 0.5f * H(seed, i + 20)) / 9f, up = 0.1f + 0.9f * H(seed, 30 + i);
                var d = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).Normalized();
                Blossom(b, c + new Vector3(d.X * 0.24f, 0.04f + d.Y * 0.15f, d.Z * 0.24f), d, 0.07f + 0.025f * H(seed, 40 + i), BlossomC[(kind + i % 2 * 2) % 6], seed + i);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Tau * (i + 0.3f) / 8f;
                Vector3 d = new(Mathf.Cos(a), 0, Mathf.Sin(a)), u = new(-d.Z, 0, d.X);
                int leaves = 2 + (int)(4 * H(seed, 50 + i));
                for (int k = 0; k < leaves; k++) LeafOn(b, c + d * (0.215f + 0.006f * k) + u * ((k & 1) * 0.03f) + Vector3.Down * (0.01f + k * 0.07f), u * ((k & 1) == 0 ? 0.7f : -0.7f) + Vector3.Down, d, 0.09f, LeafC[(i + k) % 4]);
            }
        }

        /// <summary>A flower of five petals with a heart, looking along ax.</summary>
        internal static void Blossom(MeshBuilder b, Vector3 p, Vector3 ax, float r, Color col, int seed)
        {
            var x = ax.Cross(Mathf.Abs(ax.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
            var y = ax.Cross(x);
            Vector3 D(float a) => x * Mathf.Cos(a) + y * Mathf.Sin(a);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5f + seed;
                b.Fan(Tone(col, (i & 1) == 1 ? 0.05f : -0.03f), ax, [p, p + D(a - 0.5f) * (r * 0.75f) + ax * (r * 0.15f), p + D(a) * r + ax * (r * 0.32f), p + D(a + 0.5f) * (r * 0.75f) + ax * (r * 0.15f)]);
            }
            var heart = col.G > 0.7f && col.B < 0.5f ? Palette.Hex("#b5652f") : Palette.Hex("#f2c14e");
            var h = p + ax * (r * 0.34f);
            b.Fan(heart, ax, [h + D(0f) * r * 0.26f, h + D(Mathf.Tau / 4f) * r * 0.26f, h + D(Mathf.Tau / 2f) * r * 0.26f, h + D(Mathf.Tau * 0.75f) * r * 0.26f]);
        }

        /// <summary>A folded leaf from p along way, lying on a face that looks along n.</summary>
        internal static void LeafOn(MeshBuilder b, Vector3 p, Vector3 way, Vector3 n, float ln, Color col)
        {
            way = way.Normalized();
            var sd = way.Cross(n).Normalized();
            Vector3 mid = p + way * (ln * 0.45f) + n * (ln * 0.2f), tip = p + way * ln + n * (ln * 0.1f);
            b.Fan(col, n + sd * 0.5f, [p, mid + sd * (ln * 0.38f), tip]);
            b.Fan(col.Darkened(0.12f), n - sd * 0.5f, [p, tip, mid - sd * (ln * 0.38f)]);
        }

        // ------------------------------------------------------------------ doors

        /// <summary>Over a door on a face, p the middle of its threshold, w by h: a tiled hood on two carved brackets.</summary>
        internal static void Hood(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float w, float h, int seed, Color roof, string mat, bool snow)
        {
            Vector3 Q(float x, float y, float z) => p + u * x + Vector3.Up * y + n * z;
            float W = w * 0.5f + 0.36f, y0 = h + 0.26f;
            const float rise = 0.42f, reach = 0.72f;
            var c = Made.Wood;
            string tile = mat is "slate" or "shingles" or "rooftiles" ? mat : "shingles";
            var tc = snow ? RoofSnow : mat == "thatch" ? Palette.Wood : roof;
            foreach (int sd in new[] { -1, 1 })
            {
                float x = sd * (w * 0.5f + 0.2f);
                b.Beam(Q(x, y0 - 0.02f, 0f), Q(x, y0 - 0.02f, reach - 0.06f), 0.1f, 0.11f, c);
                b.Limb(new[] { Q(x, y0 - 0.55f, 0.03f), Q(x, y0 - 0.28f, 0.14f), Q(x, y0 - 0.06f, reach - 0.2f) }, new[] { 0.05f, 0.055f, 0.045f }, c, 5);
                b.Slab(Q(x, y0 - 0.3f, 0.09f), u, n, new Vector3(0.11f, 0.64f, 0.1f), c);
                Vector3 e0 = Q(sd * W, y0 - 0.06f, 0f), e1 = Q(sd * W, y0 - 0.06f, reach), r0 = Q(0, y0 + rise, 0f), r1 = Q(0, y0 + rise, reach);
                SmallSlope(b, e0, e1, r0, r1, tc, tile, seed + sd, !snow);
                b.Beam(e1 + n * 0.02f, r1 + n * 0.02f, 0.05f, 0.13f, Made.WoodDark);
            }
            b.Fan(Palette.Hex("#ead9b8"), n, [Q(-W + 0.12f, y0, reach - 0.05f), Q(W - 0.12f, y0, reach - 0.05f), Q(0, y0 + rise - 0.05f, reach - 0.05f)]);
            b.Slab(Q(0, y0 + rise * 0.5f, reach - 0.03f), u, n, new Vector3(0.08f, rise, 0.05f), Made.WoodDark);
            b.Slab(Q(0, y0, reach - 0.03f), u, n, new Vector3(W * 2f - 0.16f, 0.1f, 0.055f), Made.WoodDark);
            RidgeCaps(b, new[] { Q(0, y0 + rise + 0.06f, -0.02f), Q(0, y0 + rise + 0.06f, reach + 0.02f) }, Vector3.Up, tc.Darkened(0.1f), seed, 0.1f);
        }

        /// <summary>A lantern on an iron arm, p where it is fixed to the face.</summary>
        internal static void WallLantern(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n)
        {
            Vector3 Q(float x, float y, float z) => p + u * x + Vector3.Up * y + n * z;
            using var _ = b.Of(Finish.Metal);
            b.Slab(Q(0, 0.06f, 0.015f), u, n, new Vector3(0.09f, 0.26f, 0.03f), DarkIron, sharp: true);
            b.Limb(new[] { Q(0, 0.14f, 0.02f), Q(0, 0.24f, 0.12f), Q(0, 0.22f, 0.24f), Q(0, 0.16f, 0.26f) }, new[] { 0.014f, 0.014f, 0.014f, 0.012f }, DarkIron, 4);
            var c = Q(0, -0.02f, 0.26f);
            b.Turned(c, new Vector2[] { new(0f, 0.19f), new(0.03f, 0.15f), new(0.11f, 0.09f), new(0.085f, 0.08f) }, DarkIron, 6);
            b.Turned(c, new Vector2[] { new(0.075f, -0.1f), new(0.06f, -0.13f), new(0f, -0.17f) }, DarkIron, 6);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Tau * i / 6f;
                var d = Vector3.Right * Mathf.Cos(a) + Vector3.Back * Mathf.Sin(a);
                b.Limb(c + d * 0.082f + Vector3.Up * 0.08f, c + d * 0.062f - Vector3.Up * 0.1f, 0.008f, 0.008f, DarkIron, 3);
            }
            b.Use(Mat.NightGlow);
            using (b.Of(Finish.Plain)) b.Turned(c, new Vector2[] { new(0.075f, 0.08f), new(0.055f, -0.1f) }, Palette.Hex("#ffd987"), 6);
            UseToon(b);
        }

        /// <summary>A door leaf of planks (it extends along +x from its hinge, its foot at y 0): strap hinges, a ring and a little barred
        /// window on both its sides.</summary>
        internal static MeshBuilder PlankLeaf(Opening op)
        {
            var b = new MeshBuilder();
            var c = op.Color >= 0 ? Fabric(op.Color) : Made.Wood;
            const float w = DoorW - 0.02f, h = DoorH - 0.02f;
            int seed = op.Color * 7 + 3;
            using (b.Of(Finish.Wood))
                for (int i = 0; i < 4; i++) b.Box(new Vector3(0.01f + (i + 0.5f) * w / 4f, h * 0.5f, 0), new Vector3(w / 4f - 0.012f, h, 0.06f), Tone(c, (H(seed, i) - 0.5f) * 0.16f));
            using (b.Of(Finish.Wood)) b.Box(new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(w - 0.03f, h - 0.02f, 0.03f), c.Darkened(0.4f));
            foreach (int sd in new[] { -1, 1 })
            {
                var n = new Vector3(0, 0, sd);
                Vector3 Q(float x, float y, float z) => new(x, y, sd * z);
                using (b.Of(Finish.Metal))
                {
                    foreach (float y in new[] { 0.3f, h - 0.4f })
                    {
                        b.Slab(Q(w * 0.36f, y, 0.036f), Vector3.Right, n, new Vector3(w * 0.7f, 0.075f, 0.014f), DarkIron, sharp: true);
                        b.Fan(DarkIron, n, [Q(w * 0.7f, y - 0.09f, 0.042f), Q(w * 0.88f, y, 0.042f), Q(w * 0.7f, y + 0.09f, 0.042f), Q(w * 0.76f, y, 0.042f)]);
                        for (int i = 0; i < 4; i++) b.Lump(Q(w * (0.08f + 0.18f * i), y, 0.044f), new Vector3(0.02f, 0.02f, 0.012f), Palette.Hex("#7a7c86"), 3, -1, 0f);
                    }
                    var ring = new Vector3[9]; var rr = new float[9];
                    for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 8f; ring[i] = Q(w * 0.86f + 0.055f * Mathf.Cos(a), h * 0.46f - 0.05f + 0.055f * Mathf.Sin(a), 0.055f); rr[i] = 0.011f; }
                    b.Limb(ring, rr, Made.Knob, 4);
                    b.Lump(Q(w * 0.86f, h * 0.46f + 0.02f, 0.045f), new Vector3(0.03f, 0.03f, 0.022f), Made.Knob, 5, 0, 0f);
                    // the window's rim and bars
                    foreach (int k in new[] { -1, 1 })
                    {
                        b.Slab(Q(w * 0.5f + k * 0.125f, h * 0.79f, 0.036f), Vector3.Right, n, new Vector3(0.035f, 0.32f, 0.02f), DarkIron, sharp: true);
                        b.Slab(Q(w * 0.5f, h * 0.79f + k * 0.145f, 0.036f), Vector3.Right, n, new Vector3(0.25f, 0.035f, 0.02f), DarkIron, sharp: true);
                        b.Slab(Q(w * 0.5f + k * 0.04f, h * 0.79f, 0.036f), Vector3.Right, n, new Vector3(0.016f, 0.28f, 0.012f), DarkIron, sharp: true);
                    }
                }
                b.Use(Mat.NightGlow);
                using (b.Of(Finish.Glass)) b.Fan(WindowLight(seed), n, [Q(w * 0.5f - 0.12f, h * 0.79f - 0.14f, 0.0315f), Q(w * 0.5f + 0.12f, h * 0.79f - 0.14f, 0.0315f), Q(w * 0.5f + 0.12f, h * 0.79f + 0.14f, 0.0315f), Q(w * 0.5f - 0.12f, h * 0.79f + 0.14f, 0.0315f)]);
                b.Use(Mat.Toon);
            }
            return b;
        }

        // ------------------------------------------------------------------ the chimney

        /// <summary>A stack of field stones that narrows once, a slab on it, two clay pots.</summary>
        internal static void StoneChimney(MeshBuilder b, Vector3 foot, float height, bool snow)
        {
            UseToon(b);
            int seed = Mathf.RoundToInt(foot.X * 7f + foot.Z * 13f);
            float split = height * 0.55f;
            Span<float> rows = stackalloc float[16];
            for (int part = 0; part < 2; part++)
            {
                float hw = part == 0 ? 0.43f : 0.36f, a0 = part == 0 ? 0f : split, a1 = part == 0 ? split : height - 0.1f;
                b.Box(foot + Vector3.Up * ((a0 + a1) * 0.5f), new Vector3(hw * 2f - 0.04f, a1 - a0, hw * 2f - 0.04f), StoneMortar, bottom: false, top: false);
                int cnt = Math.Clamp(Mathf.RoundToInt((a1 - a0) / 0.25f), 1, 14);
                for (int i = 0; i <= cnt; i++) rows[i] = a0 + (a1 - a0) * i / cnt;
                for (int f = 0; f < 4; f++)
                {
                    float a = f * Mathf.Pi * 0.5f;
                    Vector3 n = ADir(a), u = ATan(a);
                    StoneRun(b, s => (foot + n * (hw - 0.02f) + u * (s - hw), u, n), -0.03f, hw * 2f + 0.03f, rows[..(cnt + 1)], seed + f * 19 + part * 7, 0.06f, 0.24f, 0.42f, 0.12f);
                }
            }
            using (b.Of(Finish.Stone))
            {
                b.Box(foot + Vector3.Up * split, new Vector3(0.92f, 0.09f, 0.92f), Palette.Hex("#9a9288"));
                b.Box(foot + Vector3.Up * (height - 0.04f), new Vector3(0.98f, 0.14f, 0.98f), Palette.Hex("#a39a8e"));
            }
            using (b.Of(Finish.Clay))
                foreach (int sd in new[] { -1, 1 })
                    b.Turned(foot + new Vector3(sd * 0.19f, height + 0.02f, 0), new Vector2[] { new(0.15f, 0f), new(0.13f, 0.05f), new(0.105f, 0.3f), new(0.14f, 0.36f), new(0.13f, 0.42f), new(0.09f, 0.4f) },
                        sd > 0 ? Palette.Hex("#c4704a") : Palette.Hex("#b0603f"), 8, 0.6f, 4, inside: new Vector3(0, 0.2f, 0));
            if (snow) b.RoundBox(foot + Vector3.Up * (height + 0.07f), new Vector3(0.94f, 0.14f, 0.94f), 0.06f, RoofSnow, 2);
        }
    }
}
