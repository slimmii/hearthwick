// The sunken places' meshes, sketched in tools/blender_sketch/searuins.py: a cog's wreck, the drowned town (a chapel with
// its glass still whole, roofless houses, the fountain with the mermaid queen, columns), the lighthouse and the crystal
// grotto. Metres, y up, the floor at y = 0 and footings down to y = -3, fronts at -Z. One builder per thing: what is
// solid first, then (Extra) what one swims through without a bump (glass splinters, coins, crystals are solid enough).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using static Hearthwick.SeaLife.Stonework;

namespace Hearthwick.SeaLife
{
    public static class SeaRuinMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 D(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));
        static float H(int a, int b) => Faceted.H(a, b);
        static readonly Vector3 Up = Vector3.Up;
        static readonly Color Wood = C("#7a5f45"), WoodL = C("#97795a"), Slate = C("#5d7186"), Bronze = C("#b98a44"), Floor = C("#9aa79a");
        static Transform3D Turned(Vector3 at, float yaw, float roll = 0f) => new(new Basis(Up, yaw) * new Basis(Vector3.Back, roll), at);
        static void Limb(MeshBuilder b, Color c, int sides, int seed, Color? a, Color? e, float[] r, params Vector3[] p) => b.Limb(p, r, c, sides, 0.35f, seed, a, e);
        static void Beam(MeshBuilder b, float r, Vector3 p, Vector3 q, int seed, int sides = 4) => b.Limb(new[] { p, q }, new[] { r, r }, Wood, sides, 0.25f, seed, WoodL, WoodL);

        // ---------------------------------------------------------------- the chapel: 8.4 wide, 14 long, its door at -Z

        public const float ChapelW = 8.4f, ChapelL = 14f, ChapelH = 5.4f, Ridge = 9f;
        /// <summary>Where the bell hangs (by its crown).</summary>
        public static readonly Vector3 BellAt = new(0f, 10.3f, -ChapelL / 2f);

        public static void Chapel(MeshBuilder b)
        {
            const float hw = ChapelW / 2f, hl = ChapelL / 2f, th = 0.6f, foot = -3f;
            var windows = new[] { 2.2f, 5.4f, 8.6f, 11.8f }.Select(x => Arch(x, 1.5f, 1.35f, 3.1f, 4.3f)).ToArray();
            foreach (int s in new[] { -1, 1 })
            {
                Map m = (x, y, k) => new Vector3(s * (hw - k * th / 2f), y, -hl + x);
                // (the west wall has come down at the back)
                Func<float, float> top = s > 0 ? _ => ChapelH + 0.1f : x => x < 9.6f ? ChapelH + 0.1f : ChapelH - (x - 9.6f) * 1.15f + H(400, (int)(x * 2f)) * 0.8f;
                Wall(b, m, ChapelL, foot, ChapelH, top, s < 0 ? windows.Take(3).ToArray() : windows, 410 + s);
                for (int k = 0; k < (s < 0 ? 3 : 4); k++) { Frame(b, windows[k], m); Glass(b, windows[k], m, 420 + k + 7 * s); }
                foreach (float x in new[] { 0.2f, 3.8f, 7f, 10.2f, 13.8f })
                {
                    if (s < 0 && x > 10f) continue;
                    Block(b, new(s * (hw + 0.6f), 0.6f, -hl + x), new(0.75f, 7.2f, 0.6f), Stone.Lightened(0.04f), 430 + (int)(x * 3f), 0.05f);
                    Block(b, new(s * (hw + 0.45f), 4.4f, -hl + x), new(0.45f, 0.8f, 0.5f), Moss, 440 + (int)(x * 3f), 0.06f);
                }
            }
            float Gable(float x) => ChapelH + (Ridge - ChapelH) * (1f - Mathf.Abs(x - hw) / hw);
            Map front = (x, y, k) => new Vector3(x - hw, y, -hl + k * th / 2f), back = (x, y, k) => new Vector3(x - hw, y, hl - k * th / 2f);
            Vector2[] door = Arch(hw, -0.02f, 2.5f, 2.1f, 3.7f), rose = Ring(hw, 5.6f, 1.05f, 14), east = Arch(hw, 1.6f, 3f, 4.4f, 6.9f);
            Wall(b, front, ChapelW, foot, Ridge, Gable, new[] { door, rose }, 450);
            Frame(b, door, front, 0.2f, false);
            Frame(b, rose, front, 0.14f);
            for (int k = 0; k < 14; k++)
            {
                float a0 = Mathf.Tau * k / 14f, a1 = Mathf.Tau * (k + 1) / 14f;
                Vector3 P(float a, float r) => front(hw + Mathf.Cos(a) * r, 5.6f + Mathf.Sin(a) * r, 0f);
                Both(b, P(a0, 0.35f), P(a0, 1.04f), P(a1, 1.04f), P(a1, 0.35f), Pane(k), Vector3.Forward);
                Both(b, P(a0, 0.35f), P(a1, 0.35f), P(0, 0), P(0, 0), Pane(1), Vector3.Forward);
                b.Limb(P(a0, 0.1f), P(a0, 1.04f), 0.022f, 0.022f, Lead, 3, 0.2f, 903);
            }
            Wall(b, back, ChapelW, foot, Ridge, Gable, new[] { east }, 460);
            Frame(b, east, back, 0.16f);
            Glass(b, east, back, 425, 9);
            // the bell cote over the front gable
            foreach (int s in new[] { -1, 1 })
            {
                Block(b, new(s * 0.95f, 9.6f, -hl), new(0.45f, 2.2f, 0.62f), Stone, 470 + s, 0.04f);
                Vector3 e0 = new(s * 1.45f, 10.65f, -hl - 0.5f), r0 = new(0, 11.6f, -hl - 0.5f), zz = new(0, 0, 1f), dn = new(0, -0.14f, 0);
                Quad(b, e0, r0, r0 + zz, e0 + zz, Shade(Slate, -0.04f * s), new(s, 1f, 0));
                Quad(b, e0 + dn, r0 + dn, r0 + zz + dn, e0 + zz + dn, Slate.Darkened(0.25f), new(-s, -1f, 0));
                Quad(b, e0, e0 + zz, e0 + zz + dn, e0 + dn, Slate.Lightened(0.1f), new(s, 0, 0));
            }
            foreach (float z in new[] { -0.46f, 0.46f }) { Both(b, new(-1.4f, 10.64f, -hl + z), new(1.4f, 10.64f, -hl + z), new(0, 11.56f, -hl + z), new(0, 11.56f, -hl + z), Trim, new(0, 0, z)); }
            Block(b, new(0, 8.55f, -hl), new(2.5f, 0.35f, 0.8f), Trim, 473, 0.03f);
            Beam(b, 0.08f, new(-0.95f, 10.38f, -hl), new(0.95f, 10.38f, -hl), 475, 5);
            // the rafters, and what is left of the slates
            for (int k = 0; k < 8; k++)
                foreach (int s in new[] { -1, 1 })
                {
                    if ((k, s) is (3, 1) or (6, -1) or (7, -1)) continue;
                    float z = -hl + 1.2f + k * 1.65f;
                    Limb(b, Wood, 4, 480 + k * 2 + (s > 0 ? 1 : 0), WoodL, WoodL, new[] { 0.12f, 0.11f, 0.1f }, new(s * (hw + 0.1f), ChapelH - 0.1f, z), new(s * hw * 0.45f, ChapelH + (Ridge - ChapelH) * 0.58f, z), new(0, Ridge - 0.1f, z));
                }
            Limb(b, Wood, 4, 498, WoodL, WoodL, new[] { 0.12f, 0.12f, 0.11f }, new(0, Ridge - 0.05f, -hl + 0.3f), new(0, Ridge - 0.12f, 0), new(0, Ridge - 0.4f, 3.9f));
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 8; i++)
                    for (int j = 0; j < 5; j++)
                    {
                        if (!((i < 3 || (i < 5 && s > 0 && j < 3)) && H(499 + s, i * 5 + j) > 0.14f)) continue;
                        float z0 = -hl + 0.3f + i * 1.55f, t0 = j / 5f, t1 = (j + 1) / 5f + 0.03f;
                        Vector3 P(float t, float z, float u) => new(s * (hw + 0.35f) * (1f - t), ChapelH - 0.25f + (Ridge + 0.2f - ChapelH + 0.25f) * t + 0.06f * u, z);
                        var c = Shade(H(500, i * 7 + j) > 0.7f ? Slate.Lerp(Moss, 0.5f) : Slate, (H(501, i * 5 + j + (s > 0 ? 50 : 0)) - 0.5f) * 0.2f);
                        Quad(b, P(t0, z0, 1.6f), P(t0, z0 + 1.6f, 1.6f), P(t1, z0 + 1.6f, 0.4f), P(t1, z0, 0.4f), c, new(s, 1f, 0));
                        Quad(b, P(t0, z0, 0), P(t0, z0 + 1.6f, 0), P(t1, z0 + 1.6f, -0.6f), P(t1, z0, -0.6f), c.Darkened(0.2f), new(-s, -1f, 0));
                        Quad(b, P(t0, z0, 1.6f), P(t0, z0 + 1.6f, 1.6f), P(t0, z0 + 1.6f, 0), P(t0, z0, 0), c.Lightened(0.1f), new(s, -0.4f, 0));
                    }
            // the floor, the pews, the altar
            Block(b, new(0, -0.6f, 0), new(ChapelW - 0.4f, 1f, ChapelL - 0.4f), Floor.Darkened(0.1f), 509);
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 10; j++)
                    Block(b, new(-hw + 0.9f + i * 1.32f, -0.12f + 0.05f * (H(510, i * 10 + j) - 0.5f), -hl + 0.95f + j * 1.35f), new(1.27f, 0.3f, 1.3f),
                        Shade((i + j) % 2 == 0 ? C("#b5bfae") : C("#8fa19c"), (H(511, i * 10 + j) - 0.5f) * 0.1f), 520 + i * 10 + j, 0.03f);
            for (int r = 0; r < 5; r++)
                foreach (int s in new[] { -1, 1 })
                {
                    if ((r, s) == (3, -1)) continue;
                    float tilt = (r, s) == (2, 1) ? 0.25f : 0f;
                    using var _ = b.PushXf(Turned(new(s * 2.15f, 0f, -3.6f + r * 1.5f), tilt * 0.6f, tilt));
                    Block(b, new(0, 0.45f, 0), new(2.4f, 0.09f, 0.42f), WoodL, 590 + r, 0.015f);
                    // (one sits facing the altar, at +Z: the back is toward the door)
                    Block(b, new(0, 0.78f, -0.22f), new(2.4f, 0.5f, 0.08f), Wood, 595 + r, 0.015f);
                    foreach (float x in new[] { -1.15f, 1.15f }) Block(b, new(x, 0.45f, -0.04f), new(0.1f, 0.9f, 0.5f), Wood, 600 + r, 0.015f);
                }
            Block(b, new(0, 0.12f, hl - 1.8f), new(5.2f, 0.28f, 2.6f), Trim, 610, 0.03f);
            Block(b, new(0, 0.75f, hl - 1.5f), new(2.3f, 1f, 0.95f), Stone, 611, 0.03f);
            Block(b, new(0, 1.3f, hl - 1.5f), new(2.6f, 0.14f, 1.15f), Trim, 612, 0.02f);
        }

        /// <summary>The bell, hung from its crown at the origin.</summary>
        public static void Bell(MeshBuilder b)
        {
            b.Turned(Vector3.Zero, new Vector2[] { new(0f, -0.12f), new(0.18f, -0.14f), new(0.24f, -0.3f), new(0.28f, -0.62f), new(0.42f, -0.86f), new(0.38f, -0.88f), new(0f, -0.7f) }, Bronze, 12, 0.5f, 620,
                i => i switch { 1 => Bronze.Lightened(0.1f), 3 => Bronze.Lerp(Moss, 0.5f), 4 => Bronze.Lightened(0.15f), > 4 => Bronze.Darkened(0.4f), _ => Bronze }, null, 0f, new Vector3(0, -0.5f, 0));
            b.Limb(new Vector3(0, 0.06f, 0), new Vector3(0, -0.16f, 0), 0.07f, 0.07f, Wood, 5, 0.3f, 621);
            b.Limb(new Vector3(0, -0.5f, 0), new Vector3(0, -0.94f, 0), 0.03f, 0.03f, Bronze.Darkened(0.3f), 4, 0.3f, 622);
            b.Lump(new(0, -0.97f, 0), 0.075f, Bronze.Darkened(0.25f), 623, 1, 0.03f);
        }

        // ---------------------------------------------------------------- a roofless house, 6 by 7

        public static void House(MeshBuilder b, int seed)
        {
            const float w = 6f, l = 7f, hw = w / 2f, hl = l / 2f, foot = -3f;
            var door = new Vector2[] { new(hw - 0.65f, -0.05f), new(hw - 0.65f, 2.1f), new(hw + 0.65f, 2.1f), new(hw + 0.65f, -0.05f) };
            static Vector2[] W(float x) => new Vector2[] { new(x - 0.5f, 1f), new(x - 0.5f, 2.1f), new(x + 0.5f, 2.1f), new(x + 0.5f, 1f) };
            Map f = (x, y, k) => new Vector3(x - hw, y, -hl + k * 0.22f), back = (x, y, k) => new Vector3(x - hw, y, hl - k * 0.22f);
            Func<float, float> low = Jag(seed + 3, 2.7f, 0.9f), high = Jag(seed, 4.4f, 1f);
            Wall(b, f, w, foot, 5.4f, x => Mathf.Min(2.8f, low(x)), new[] { door, W(w - 1.1f) }, seed);
            Wall(b, back, w, foot, 5.4f, x => Mathf.Min(2.8f + 2.4f * (1f - Mathf.Abs(x - hw) / hw), high(x)), new[] { W(hw) }, seed + 10);
            foreach (int s in new[] { -1, 1 })
                Wall(b, (x, y, k) => new Vector3(s * (hw - k * 0.22f), y, -hl + x), l, foot, 3.2f, Jag(seed + 20 + s, 2.2f, 1f), new[] { W(2f), W(l - 1.9f) }, seed + 30 + s);
            Beam(b, 0.17f, f(hw - 0.95f, 2.22f, 0), f(hw + 0.95f, 2.2f, 0), seed + 40);
            for (int k = 0; k < 3; k++)
            {
                float z = -hl + 1.6f + k * 1.9f;
                Limb(b, Wood, 4, seed + 41 + k, WoodL, WoodL, new[] { 0.13f, 0.13f, 0.13f }, new(-hw, 2.6f, z), new(0.2f, 2.5f - 0.1f * k, z + 0.1f), k != 1 ? new(hw, 2.6f, z) : new(0.6f, 0.3f, z));
            }
            Block(b, new(0, -0.65f, 0), new(w - 0.3f, 1.2f, l - 0.3f), Floor, seed + 50, 0.04f);
            Block(b, new(hw - 0.9f, 1f, hl - 0.7f), new(1.5f, 2.6f, 0.9f), Stone, seed + 51, 0.07f);              // the chimney
            Block(b, new(hw - 0.9f, 3.6f, hl - 0.55f), new(0.9f, 3f, 0.7f), Stone.Darkened(0.05f), seed + 52, 0.08f);
            for (int k = 0; k < 5; k++)
            {
                float a = H(seed, 60 + k) * Mathf.Tau;
                Block(b, new(Mathf.Cos(a) * hw * 1.4f, 0.1f, Mathf.Sin(a) * hl * 1.35f), new(0.5f, 0.4f, 0.45f), Stone.Lerp(Moss, H(seed, 70 + k) * 0.6f), seed + 80 + k, 0.09f);
            }
        }

        // ---------------------------------------------------------------- the fountain with the mermaid queen

        public static void Fountain(MeshBuilder b)
        {
            var m = C("#d5ddd2");
            b.Turned(Vector3.Zero, new Vector2[] { new(3f, -3f), new(3f, 0.5f), new(3.15f, 0.62f) }, Stone, 12, 0.15f, 700, i => i == 2 ? Trim : Stone, null, 0f, null, 0.02f);
            b.Turned(Vector3.Zero, new Vector2[] { new(3.15f, 0.62f), new(2.75f, 0.62f), new(2.65f, 0.1f), new(0f, 0.1f) }, Stone, 12, 0f, 701, i => i < 2 ? Trim : i == 3 ? Moss : Stone, null, 0f, new Vector3(0, -3f, 0), 0.02f);
            b.Turned(Vector3.Zero, new Vector2[] { new(0.95f, 0f), new(0.75f, 0.5f), new(0.6f, 1.3f), new(0.85f, 1.55f), new(0f, 1.6f) }, Trim, 8, 0.3f, 702, null, null, 0f, null, 0.03f);
            b.Lump(new(0, 1.75f, 0.1f), new Vector3(0.75f, 0.38f, 0.6f), Stone, 702, 1, 0.2f);                      // the rock she sits on
            Limb(b, m, 8, 703, null, null, new[] { 0.24f, 0.26f, 0.22f, 0.16f, 0.1f, 0.055f }, new(0, 2.1f, 0.1f), new(0.05f, 2.12f, -0.35f), new(0.3f, 1.95f, -0.68f), new(0.55f, 1.55f, -0.6f), new(0.72f, 1.25f, -0.2f), new(0.85f, 1.3f, 0.12f));
            foreach (int s in new[] { -1, 1 }) b.Blade(new(0.83f, 1.28f, 0.06f), new(0.95f + s * 0.28f, 1.62f, 0.3f + s * 0.12f), 0.22f, m.Lightened(0.05f), 0.15f, 2);
            Limb(b, m, 8, 704, null, null, new[] { 0.23f, 0.18f, 0.21f, 0.09f }, new(0, 2.05f, 0.1f), new(0, 2.35f, 0.1f), new(0, 2.6f, 0.06f), new(0, 2.75f, 0.05f));
            b.Lump(new(0, 2.98f, 0.03f), new Vector3(0.17f, 0.2f, 0.18f), m, 705, 2, 0.02f);
            Limb(b, m.Darkened(0.06f), 7, 706, m, null, new[] { 0.15f, 0.2f, 0.17f, 0f }, new(0, 3.1f, 0.12f), new(0.05f, 2.85f, 0.24f), new(0.12f, 2.5f, 0.3f), new(0.2f, 2.1f, 0.32f));
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.Tau * k / 9f - Mathf.Pi / 2f; var p = new Vector3(Mathf.Cos(a) * 0.16f, 3.1f, 0.03f + Mathf.Sin(a) * 0.17f);
                b.Limb(new[] { p, p + Up * (k == 0 ? 0.3f : 0.2f) + D(a) * 0.05f }, new[] { 0.04f, 0f }, Bronze, 4, 0.4f, 707 + k);
            }
            Limb(b, m, 6, 715, null, m, new[] { 0.075f, 0.06f, 0.045f }, new(-0.2f, 2.62f, 0.06f), new(-0.4f, 2.42f, -0.1f), new(-0.3f, 2.22f, -0.36f));
            Limb(b, m, 6, 716, null, m, new[] { 0.075f, 0.06f, 0.045f }, new(0.2f, 2.62f, 0.06f), new(0.44f, 2.75f, -0.12f), new(0.5f, 3.1f, -0.25f));
            // what she holds up
            b.Turned(new(0.5f, 3.12f, -0.25f), new Vector2[] { new(0f, 0f), new(0.1f, 0.12f), new(0.08f, 0.28f), new(0f, 0.42f) }, SeaMat.Lit(C("#8ff6ee")), 5, 0.2f, 717);
        }

        public static void Column(MeshBuilder b, int seed)
        {
            Block(b, new(0, -1.4f, 0), new(1.15f, 3.2f, 1.15f), Trim, seed, 0.04f);
            int n = 2 + (int)(H(seed, 41) * 3.4f);
            float y = 0.2f;
            for (int k = 0; k < n; k++, y += 0.9f)
            {
                float r = 0.42f - 0.015f * k;
                b.Turned(new(0.05f * (H(seed, k) - 0.5f), y, 0.05f * (H(seed, k + 9) - 0.5f)), new Vector2[] { new(0f, 0f), new(r, 0f), new(r * 0.97f, 0.88f), new(0f, 0.88f) },
                    Shade(Stone, (H(seed, k + 20) - 0.5f) * 0.12f), 10, 0.25f, seed + k, null, j => 1f - 0.07f * (j % 2));
            }
            if (H(seed, 40) > 0.4f) Block(b, new(0, y + 0.15f, 0), new(1.1f, 0.3f, 1.1f), Trim, seed + 30, 0.04f);
            // a sea lantern has made its home on top: it lights the square
            float top = LampAt(seed).Y;
            for (int k = 0; k < 5; k++) b.Limb(new[] { new Vector3(0f, top - 0.35f, 0f), D(k * 1.26f) * 0.34f + Up * (top - 0.1f), D(k * 1.26f) * 0.16f + Up * (top + 0.34f) }, new[] { 0.06f, 0.045f, 0f }, C("#4f8f86"), 4, 0.3f, seed + 50 + k);
            b.Lump(new(0f, top, 0f), new Vector3(0.2f, 0.24f, 0.2f), SeaMat.Lit(C((seed & 1) == 0 ? "#8ff6ee" : "#ffe0a0")), seed + 60, 1, 0.06f);
        }

        /// <summary>Where a column's lantern shines.</summary>
        public static Vector3 LampAt(int seed) => new(0f, 0.2f + 0.9f * (2 + (int)(H(seed, 41) * 3.4f)) + (H(seed, 40) > 0.4f ? 0.3f : 0f) + 0.35f, 0f);

        // ---------------------------------------------------------------- the lighthouse: 20 m, hollow, a stair winding up the inside

        public const float TowerR = 4f;

        public static void Lighthouse(MeshBuilder b)
        {
            static float R(float y) => TowerR - 0.055f * Mathf.Max(0f, y);
            const float L = Mathf.Tau * TowerR;
            Map m = (x, y, k) => D(x / TowerR) * (R(y) - 0.4f * k) + Up * y;
            // (the door at the angle -90 degrees: toward -Z)
            var opens = new[] { Arch(L * 0.75f, -0.1f, 2.4f, 2f, 3.4f), Arch(L * 0.1f, 5.2f, 1.5f, 6.4f, 7.5f), Arch(L * 0.45f, 9.2f, 1.5f, 10.4f, 11.5f), Arch(L * 0.8f, 12.6f, 1.5f, 13.8f, 14.9f) };
            var hole = Ring(L * 0.3f, 3.6f, 2.1f, 9, k => 0.8f + 0.4f * H(730, k));
            Wall(b, m, L, -4f, 20.5f, x => 18.2f + 2.2f * Mathf.Sin(x / TowerR + 0.8f) + 1.1f * H(732, (int)(x / 1.2f)), opens.Append(hole).ToArray(), 740, 0.95f, 0.7f, true);
            for (int i = 0; i < opens.Length; i++) Frame(b, opens[i], m, 0.17f, i > 0);
            foreach (float y in new[] { 8.4f, 15.8f })
                b.Turned(new(0, y, 0), new Vector2[] { new(R(y) + 0.3f, -0.2f), new(R(y) + 0.65f, 0f), new(R(y) + 0.62f, 0.2f), new(R(y) + 0.3f, 0.3f) }, Trim, 22, 0.2f, 745 + (int)y, null, null, 0f, null, 0.02f);
            for (int k = 0; k < 46; k++)
            {
                // the stair: treads let into the wall, some gone
                if (H(746, k) < 0.16f || (k > 20 && k < 24)) continue;
                float y = 0.35f + k * 0.32f, a = 4.9f + k * 0.23f;
                using var _ = b.PushXf(Turned(new(0, y, 0), -a));
                Block(b, new(R(y) - 1f, 0, 0), new(1.35f, 0.2f, 0.72f), Trim.Darkened(0.08f), 750 + k, 0.03f);
            }
            b.Turned(Vector3.Zero, new Vector2[] { new(3.7f, -0.6f), new(3.7f, -0.1f), new(0f, -0.1f) }, Floor, 16, 0.1f, 799);
            b.Turned(Vector3.Zero, new Vector2[] { new(0.9f, -0.1f), new(0.7f, 0.4f), new(0.75f, 1f), new(0f, 1f) }, Trim, 8, 0.2f, 800);
            // the lamp, still burning somehow
            b.Turned(new(0, 1f, 0), new Vector2[] { new(0f, 0f), new(0.42f, 0.12f), new(0.5f, 0.5f), new(0.3f, 0.9f), new(0f, 1.05f) }, SeaMat.Lit(C("#ffe9a0")), 8, 0.2f, 801);
            for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6f; Limb(b, Bronze, 4, 802 + k, null, null, new[] { 0.04f, 0.04f, 0.04f, 0.04f }, D(a) * 0.5f + Up, D(a) * 0.6f + Up * 1.5f, D(a) * 0.36f + Up * 2f, new(0, 2.15f, 0)); }
        }

        // ---------------------------------------------------------------- the wreck: a cog of 17 m, on her keel (the feature heels her over)

        public static void Wreck(MeshBuilder b, int which)
        {
            const int N = 16, K = 7;
            int sd = which * 37;
            static Vector3 Hull(float t, float u, int s, float inn = 0f)
            {
                // t 0 the stem .. 1 the stern, u 0 the keel .. 1 the rail
                float w = 2.7f * Mathf.Pow(Mathf.Max(0.02f, 1f - Mathf.Pow(Mathf.Abs(2f * t - 1.06f), 3.2f) * (t < 0.5f ? 1f : 0.42f)), 0.8f);
                float prof = Mathf.Pow(Mathf.Sin(Mathf.Min(1f, u * 1.25f) * Mathf.Pi / 2f), 0.75f), x = (w * (0.06f + 0.94f * prof) - inn) * (1f + 0.04f * u);
                float q = 2f * t - 1f, sheer = 3.5f + 2f * q * q * (t < 0.5f ? 1f : 1.15f), y = 2.16f * Mathf.Max(0f, 0.22f - t) + sheer * Mathf.Pow(u, 1.15f);
                return new(s * Mathf.Max(0.06f, x), y, -8.2f + 16.4f * t - (t < 0.08f ? 0.9f * u : 0f));
            }
            bool Gone(int i, int k, int s) => (s > 0 && i is >= 5 and <= 8 && k is >= 2 and <= 5 && (i, k) != (5, 5)) || (s < 0 && i is >= 10 and <= 12 && k >= 4) || (s < 0 && i is 2 or 3 && k is 1 or 2 && s < 0)
                || H(sd + 820 + s, i * 9 + k) > 0.94f;
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < N; i++)
                    for (int k = 0; k < K; k++)
                    {
                        if (Gone(i, k, s)) continue;
                        float a = i / (float)N, c = (i + 1f) / N, u0 = k / (float)K, u1 = (k + 1f) / K + 0.012f;
                        var col = Shade(Wood.Lerp(WoodL, H(830 + s, i / 3 * 9 + k)), (H(831, i * 9 + k) - 0.5f) * 0.12f);
                        if (H(832 + s, i * 9 + k) > 0.8f) col = col.Lerp(Moss, 0.28f);
                        var o = new[] { Hull(a, u0, s, -0.05f), Hull(c, u0, s, -0.05f), Hull(c, u1, s), Hull(a, u1, s) };
                        var q = new[] { Hull(a, u0, s, 0.1f), Hull(c, u0, s, 0.1f), Hull(c, u1, s, 0.1f), Hull(a, u1, s, 0.1f) };
                        var mid = (o[0] + o[2] + q[0] + q[2]) / 4f; var outw = new Vector3(s, -0.6f * (1f - u0), a < 0.12f ? -0.8f : 0f);
                        Quad(b, o[0], o[1], o[2], o[3], col, outw);
                        Quad(b, q[0], q[1], q[2], q[3], col.Darkened(0.18f), -outw);
                        int e = 0;
                        foreach (var (gi, gk) in new[] { (i, k - 1), (i + 1, k), (i, k + 1), (i - 1, k) })
                        {
                            int f = (e + 1) % 4;
                            if (gk == K || gi < 0 || gi >= N || (gk >= 0 && Gone(gi, gk, s))) Quad(b, o[e], o[f], q[f], q[e], col.Lightened(0.1f), (o[e] + q[f]) / 2f - mid);
                            e++;
                        }
                    }
                for (int i = 1; i < N; i++)
                    b.Limb(new[] { 0f, 0.2f, 0.45f, 0.7f, 1.03f }.Select(u => Hull(i / (float)N, u, s, 0.16f)).ToArray(), new[] { 0.1f, 0.1f, 0.09f, 0.085f, 0.07f }, Wood.Darkened(0.12f), 4, 0.25f, 840 + i, WoodL, WoodL);
                int rail = s < 0 ? 5 : 9;
                b.Limb(Enumerable.Range(0, rail).Select(i => Hull(i / 8f, 1.02f, s)).ToArray(), Enumerable.Repeat(0.11f, rail).ToArray(), WoodL, 4, 0.25f, 860, WoodL, WoodL);
            }
            var stem = new[] { 1.14f, 0.85f, 0.55f, 0.25f, 0f }.Select(u => { var p = Hull(0f, u, 1); return new Vector3(0, p.Y, p.Z - 0.05f); }).ToList();
            var k1 = Hull(0.1f, 0f, 1);
            stem.AddRange(new Vector3[] { new(0, k1.Y - 0.06f, k1.Z), new(0, -0.05f, -3f), new(0, 0, 8.2f) });
            b.Limb(stem, stem.Select((_, i) => i == 0 ? 0.16f : 0.2f).ToArray(), Wood, 5, 0.3f, 861, WoodL, WoodL);
            Limb(b, Wood, 5, 862, null, WoodL, new[] { 0.2f, 0.17f }, new(0, 0, 8.2f), new(0, 5.6f, 8.5f));
            for (int k = 0; k < 8; k++)   // the transom
            {
                float y = 0.5f + k * 0.6f, h = Mathf.Abs(Hull(1f, Mathf.Min(1f, y / 5.6f), 1).X);
                Block(b, new(0, y, 8.2f), new(h * 2f + 0.1f, 0.56f, 0.12f), Shade(Wood, (H(863, k) - 0.5f) * 0.16f), 864 + k, 0.02f);
            }
            for (int i = 0; i < 22; i++)   // the deck, half of it fallen in
            {
                if (i is >= 7 and <= 12 || H(sd + 870, i) > 0.86f) continue;
                float z = -6.6f + i * 0.62f, t = (z + 8.2f) / 16.4f;
                Block(b, new(0, Hull(t, 0.66f, 1).Y, z), new(2f * Mathf.Abs(Hull(t, 0.66f, 1, 0.2f).X), 0.1f, 0.58f), Shade(WoodL, (H(871, i) - 0.5f) * 0.14f), 872 + i, 0.02f);
            }
            // the castle over the stern
            foreach (float x in new[] { -2f, 2f }) foreach (float z in new[] { 4.6f, 7.9f }) Beam(b, 0.125f, new(x, 3f, z), new(x, 6f, z), 895);
            for (int i = 0; i < 7; i++) Block(b, new(0, 5.95f, 4.6f + i * 0.58f), new(4.7f, 0.1f, 0.54f), Shade(WoodL, (H(896, i) - 0.5f) * 0.14f), 897 + i, 0.02f);
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 5; i++) if ((s, i) != (-1, 1)) Block(b, new(s * 2.3f, 6.5f, 4.75f + i * 0.85f), new(0.12f, 1f, 0.55f), Wood, 905 + i, 0.02f);
                Block(b, new(s * 2.3f, 6.25f, 6.4f), new(0.1f, 0.2f, 4f), WoodL, 910, 0.02f);
            }
            for (int i = 0; i < 5; i++) Block(b, new(-1.9f + i * 0.95f, 6.5f, 8.25f), new(0.55f, 1f, 0.12f), Wood, 912 + i, 0.02f);
            Limb(b, Wood, 7, 918, null, WoodL, new[] { 0.27f, 0.26f, 0.22f }, new(0, 0.3f, -0.9f), new(0, 3.4f, -0.9f), new(0.15f, 7f, -0.8f));     // the mast's stump, and its top over the side
            Limb(b, Wood, 7, 919, WoodL, WoodL, new[] { 0.22f, 0.19f, 0.14f }, new(0.2f, 6.9f, -0.6f), new(2.6f, 4.1f, -2f), new(6.4f, -0.1f, -4.3f));
            b.Turned(new(6f, 0.1f, -4.1f), new Vector2[] { new(0f, -0.1f), new(0.45f, -0.1f), new(0.75f, 0.5f) }, WoodL, 9, 0.2f, 920);
            b.Turned(new(6f, 0.1f, -4.1f), new Vector2[] { new(0.75f, 0.5f), new(0.66f, 0.5f), new(0.4f, 0f), new(0f, 0f) }, WoodL.Darkened(0.12f), 9, 0f, 921, null, null, 0f, new Vector3(0, -4f, 0));
        }

        public static void Barrel(MeshBuilder b) =>
            b.Turned(Vector3.Zero, new Vector2[] { new(0f, 0f), new(0.3f, 0f), new(0.38f, 0.45f), new(0.3f, 0.9f), new(0f, 0.88f) }, Wood, 10, 0.3f, 930, i => i % 2 == 0 ? WoodL : Wood);

        public static void Chest(MeshBuilder b)
        {
            Block(b, new(0, 0.28f, 0), new(1.1f, 0.56f, 0.7f), Wood, 931, 0.015f);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, 1.15f), new Vector3(0, 0.56f, 0.35f))))
                Limb(b, WoodL, 8, 932, WoodL, WoodL, new[] { 0.36f, 0.36f }, new(-0.55f, 0, -0.35f), new(0.55f, 0, -0.35f));
            foreach (float x in new[] { -0.45f, 0.45f }) Block(b, new(x, 0.28f, 0), new(0.1f, 0.6f, 0.75f), Bronze, 933, 0.01f);
            var gold = SeaMat.Lit(C("#e0ac30"));
            for (int k = 0; k < 16; k++)
            {
                float a = k * 2.4f, r = 0.28f * Mathf.Sqrt(k / 16f);
                b.Turned(new(Mathf.Cos(a) * r * 1.5f, 0.56f + 0.1f * (1f - k / 16f), Mathf.Sin(a) * r), new Vector2[] { new(0f, 0f), new(0.075f, 0f), new(0.075f, 0.03f), new(0f, 0.03f) }, gold, 6, 0.2f, 940 + k);
            }
        }

        // ---------------------------------------------------------------- the crystal grotto: a dome of rock with three ways in

        public const float GrottoR = 10.8f;
        /// <summary>The ways in (angles in the x-z plane): toward the coast, and two out along the trench.</summary>
        static readonly float[] Ways = { 4.71f, 0.6f, 2.5f };
        static readonly Color[] Gems = { C("#7ff0e6"), C("#8fb8ff"), C("#c79bff"), C("#ffa8dc") };

        static bool OnWay(float a, float half)
        {
            foreach (float o in Ways) if (Mathf.Abs(Mathf.AngleDifference(a, o)) < half) return true;
            return false;
        }

        static void Crystal(MeshBuilder b, Vector3 at, Vector3 axis, float l, float r, Color c, int seed)
        {
            axis = axis.Normalized();
            b.Limb(new[] { at, at + axis * l * 0.72f, at + axis * l }, new[] { r, r * 0.92f, 0f }, SeaMat.Lit(c), 6, 0.1f, seed, null, null, null, 0f);
        }

        public static void Grotto(MeshBuilder b)
        {
            var rock = C("#5f7688");
            int ring = 0;
            foreach (var (y, rad, n, sz) in new[] { (0.5f, 1f, 17, 2.7f), (4.4f, 0.93f, 15, 2.7f), (8.1f, 0.64f, 10, 3.1f), (10.4f, 0.2f, 4, 3.2f) })
            {
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f * (ring % 2)) / n, f = H(950, ring * 20 + k);
                    if (ring < 2 && OnWay(a, ring == 0 ? 0.34f : 0.2f)) continue;
                    var q = new Vector3(sz, sz * 0.95f, sz) * (0.85f + 0.3f * f);
                    // (the lowest ones reach well into the ground)
                    if (ring == 0) q.Y *= 1.5f;
                    b.Lump(D(a) * rad * GrottoR + Up * y, q, Shade(rock, (f - 0.5f) * 0.16f), 951 + ring * 20 + k, 1, 0.22f, 0.12f, 0.12f, null, 0.25f);
                }
                ring++;
            }
            for (int k = 0; k < 26; k++)
            {
                float a = k * 2.4f + 0.3f, r = GrottoR * (0.42f + 0.2f * H(990, k)), tall = 1.1f + 2.2f * H(991, k);
                if (OnWay(a, 0.36f)) continue;
                for (int m = 0; m < 4; m++)
                    Crystal(b, D(a) * r - Up * 0.6f + D(m * 1.7f) * 0.22f, Up + D(a) * 0.25f + (m > 0 ? D(m * 1.7f + k) * 0.5f : Vector3.Zero), (tall + 0.4f) * (m == 0 ? 1f : 0.35f + 0.3f * H(992, k * 4 + m)), m == 0 ? 0.3f : 0.16f,
                        Shade(Gems[k % 4], 0.1f * H(993, k + m)), 1000 + k * 4 + m);
            }
            for (int k = 0; k < 9; k++) { float a = k * 2.4f; Crystal(b, D(a) * GrottoR * 0.4f * H(994, k) + Up * 9.2f, -Up + D(a) * 0.2f, 1.2f + 1.6f * H(995, k), 0.24f, Gems[(k + 1) % 4], 1100 + k); }
            b.Turned(Vector3.Zero, new Vector2[] { new(2.6f, -2f), new(2.1f, 0.25f), new(0f, 0.35f) }, rock, 11, 0.2f, 996, null, null, 0f, null, 0.1f);
            for (int k = 0; k < 6; k++) Crystal(b, D(k * 1.05f) * 0.5f + Up * 0.25f, Up + D(k * 1.05f) * 0.75f, 1.9f + 0.5f * H(997, k), 0.3f, Gems[k % 2], 1120 + k);
            Crystal(b, Up * 0.2f, Up, 4f, 0.55f, Gems[0].Lightened(0.3f), 1130);
        }
    }
}
