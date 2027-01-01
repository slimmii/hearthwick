// What stands on Falka's Leap (sketched in tools/blender_sketch/glidelook.py): the platform of planks on trunks with its struts back to the rock, the
// great falcon of painted boards over the lip, a wing to either post; her nook under a striped sail with a stove, a map and a chest; the
// rack with rolled-up racing wings; the board with the farthest flights; the windsock; a rope rail with pennants. All but the board and
// the sock are in the platform's own frame (Model/SoarSpot.cs: x across, the planks' top at y = 0, from z = 0 at the summit to the lip at
// z = -Deep); hand says on which side of it the summit lies: what is made for one hand is turned over for the other.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Soaring.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Soaring
{
    static class SoarMeshes
    {
        static readonly Color Madder = Palette.Hex("#c8473a"), Teal = Palette.Hex("#2f7f8f"), Honey = Palette.Hex("#f0b93a"), Chalk = Palette.Hex("#f4eedd"), Ink = Palette.Hex("#31405e"), Gilt = Palette.Hex("#e8b94c"), Snow = Palette.Hex("#eef3f8");
        static readonly Color Bark = Palette.Hex("#6b4a30"), Bare = Palette.Hex("#c99a63"), Oak = Palette.Hex("#8a5a34"), Dark = Palette.Hex("#5f3d24"), Light = Palette.Hex("#b98350"), Slate = Palette.Hex("#2f4640"), Stone = Palette.Hex("#8f8a80"), Cream = Palette.Hex("#f7f0de"), Paper = Palette.Hex("#f4e8c8");
        static readonly Vector3 Z = Vector3.Back;
        const float HW = SoarSpot.HalfW, Long = SoarSpot.Deep, Gate = -10.6f, PostX = 3.3f;

        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        static void Cord(MeshBuilder b, Vector3 c, Vector3 d, float r, int n, float t, Color col)
        {
            using var _ = b.Of(Finish.Cloth);
            if (!Rich) { b.Cylinder(c - d * (t * n), c + d * (t * n), r + t * 0.7f, r + t * 0.7f, col, 7); return; }
            for (int i = 0; i < n; i++)
            {
                var o = c + d * (t * 2.05f * (i - (n - 1) / 2f)); float q = r + t * ((i & 1) == 1 ? 0.8f : 0.55f);
                b.Cylinder(o - d * (t * 0.95f), o + d * (t * 0.95f), q, q, (i & 1) == 1 ? col.Darkened(0.12f) : col, 9);
            }
        }

        /// <summary>A feather of painted board that looks along n: its blade in col, its end dipped in tip, a gilt shaft.</summary>
        static void Feather(MeshBuilder b, Vector3 root, Vector3 d, float ln, float w, Color col, Color tip, Vector3 n, float t = 0.011f, bool both = false)
        {
            d = d.Normalized(); var u = d.Cross(n).Normalized();
            Span<Vector3> p = stackalloc Vector3[8];
            using var _ = b.Of(Finish.Wood);
            foreach (int s in Sides)
            {
                if (s < 0 && !both) continue;
                var o = n * (s * t);
                int i = 0;
                foreach (var (q, k) in new[] { (0f, 0.6f), (0.3f, 0.94f), (0.66f, 1f) }) p[i++] = root + d * (ln * q) + u * (w * k) + o;
                foreach (var (q, k) in new[] { (0.66f, 1f), (0.3f, 0.94f), (0f, 0.6f) }) p[i++] = root + d * (ln * q) - u * (w * k) + o;
                b.Fan(s > 0 ? col : col.Darkened(0.1f), n * s, p[..6]);
                i = 0;
                foreach (var (q, k) in new[] { (0.66f, 1f), (0.84f, 0.8f), (0.95f, 0.42f), (1f, 0.05f) }) p[i++] = root + d * (ln * q) + u * (w * k) + o;
                foreach (var (q, k) in new[] { (1f, 0.05f), (0.95f, 0.42f), (0.84f, 0.8f), (0.66f, 1f) }) p[i++] = root + d * (ln * q) - u * (w * k) + o;
                b.Fan(s > 0 ? tip : tip.Darkened(0.1f), n * s, p);
                if (Rich) b.Beam(root + o + n * (s * 0.004f), root + d * (ln * 0.9f) + o + n * (s * 0.004f), 0.016f, 0.01f, Gilt);
            }
        }

        static void Cap(MeshBuilder b, Vector3 c, float w, float h, float d) { using (b.Of(Finish.Plain)) b.RoundBox(c, V(w, h, d), h * 0.48f, Snow, N(2, 1)); }

        // ---------------------------------------------------------------- the platform

        /// <summary>The planks, the trunks under them, the two marks. ground: how high the mountain is under a place of the platform's (0: the planks' top).</summary>
        public static MeshBuilder Deck(Func<float, float, float> ground)
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood))
            {
                foreach (float x in new[] { -3f, -1f, 1f, 3f }) Log(b, V(x, -0.235f, 0.3f), V(x, -0.235f, -Long - 0.15f - 0.3f * H((int)(x * 3), 5)), 0.13f, Bark, (int)(x * 7) + 30);
                int n = N(44, 16);
                for (int i = 0; i < n; i++)
                {
                    var c = i * 44 / n >= 41 ? i * 44 / n == 42 ? Chalk : Madder : Tone(Light, 0.26f * (H(i, 2) - 0.5f));
                    b.RoundBox(V(0.03f * (H(i, 3) - 0.5f), -0.05f, -(i + 0.5f) * Long / n), V(2f * HW + 0.08f * (H(i, 1) - 0.5f), 0.1f, Long / n - 0.018f), 0.02f, c, 1);
                }
                // (under the gaps it is dark, not the sky)
                b.Box(V(0, -0.108f, -Long * 0.5f), V(2f * HW - 0.2f, 0.01f, Long - 0.1f), Dark.Darkened(0.35f));
            }
            // her mark and yours: a disc, and three wings painted on the planks up to the lip
            Span<Vector3> ring = stackalloc Vector3[20];
            foreach (int s in Sides)
            {
                float x = s * SoarSpot.Mark.X, z0 = SoarSpot.Mark.Z + 0.5f; var c = s < 0 ? Madder : Teal;
                foreach (var (r, col, y) in new[] { (0.36f, c, 0.006f), (0.26f, Chalk, 0.0105f) }) { for (int i = 0; i < 20; i++) ring[i] = V(x, y, z0) + D(Mathf.Tau * i / 20f) * r; b.Fan(col, Y, ring); }
                for (int k = 0; k < 3; k++)
                    foreach (int q in Sides) { float z = z0 - 1f - 0.85f * k; b.Fan(k == 1 ? Chalk : c, Y, [V(x, 0.006f, z - 0.42f), V(x + q * 0.6f, 0.006f, z + 0.1f), V(x + q * 0.6f, 0.006f, z + 0.34f), V(x, 0.006f, z - 0.16f)]); }
            }
            // what holds it up: posts where the rock is near, struts back to it where it is not
            foreach (float z in new[] { -3.2f, -6.2f, -9f, -11.5f })
            {
                Log(b, V(-HW - 0.1f, -0.49f, z), V(HW + 0.1f, -0.49f, z), 0.12f, Bark, (int)(z * 3) + 60);
                foreach (float x in new[] { -3f, 0f, 3f })
                {
                    float g = ground(x, z);
                    if (g > -6.5f)
                    {
                        if (g > -0.5f) continue;
                        Log(b, V(x, g - 0.5f, z), V(x, -0.5f, z), 0.13f, Bark, (int)(z + x) + 90, false, false);
                        using (b.Of(Finish.Stone)) Turn(b, V(x, g, z), Stone, 9, 0f, -0.4f, 0.3f, -0.4f, 0.27f, 0.12f, 0.19f, 0.28f, 0f, 0.3f);
                        continue;
                    }
                    // (to where the slope comes up to meet a strut that leans back under the planks)
                    float best = float.MaxValue; var foot = V(x, -6.5f, z);
                    for (int k = 0; k < 24; k++)
                        for (float r = 0.5f; r < 11f; r += 0.5f)
                        {
                            var d = D(Mathf.Tau * k / 24f); float fx = x + d.X * r, fz = z + d.Z * r, h = ground(fx, fz);
                            if (h > -1.6f || Mathf.Abs(fx) > HW + 3f) continue;
                            float len = V(r, h, 0).Length(), cost = len + 0.9f * r;
                            if (r > -h * 1.1f || cost >= best) continue;
                            best = cost; foot = V(fx, h, fz);
                        }
                    Log(b, V(x, -0.5f, z), foot + (foot - V(x, -0.5f, z)).Normalized() * 0.5f, 0.125f, Bark, (int)(z + x) + 120, false, false);
                }
            }
            return b;
        }

        /// <summary>What one bumps into of all that is in the platform's frame, but the board and what has its own place.</summary>
        public static IEnumerable<(Vector3 At, Vector3 Size)> Solid(int hand)
        {
            yield return (V(0, -0.3f, -Long * 0.5f), V(2f * HW, 0.6f, Long));
            // the rails: the far side all along, the summit's side from where one has stepped on
            yield return (V(-hand * (HW - 0.05f), 0.55f, -5.2f), V(0.14f, 1.1f, 10.4f));
            yield return (V(hand * (HW - 0.05f), 0.55f, -(SoarSpot.Entry + 10.4f) * 0.5f), V(0.14f, 1.1f, 10.4f - SoarSpot.Entry));
            foreach (int s in Sides) yield return (V(s * PostX, 2f, Gate), V(0.28f, 4f, 0.28f));
            // the nook: its poles, the stove, the chest and the table; the rack
            foreach (float x in new[] { -3.5f, -1.5f }) foreach (float z in new[] { -0.25f, -3.1f }) yield return (V(hand * x, 1.4f, z), V(0.14f, 2.8f, 0.14f));
            yield return (V(hand * -3.05f, 0.4f, -0.75f), V(0.6f, 0.8f, 0.6f));
            yield return (V(hand * -3.05f, 0.4f, -2.2f), V(0.8f, 0.8f, 1.5f));
            yield return (V(hand * 3.05f, 1f, -4.75f), V(0.7f, 2f, 2.8f));
            yield return (V(hand * SoarSpot.Mast.X, 1.5f, SoarSpot.Mast.Z), V(0.18f, 3f, 0.18f));
        }

        // ---------------------------------------------------------------- the falcon over the lip

        public static MeshBuilder Falcon()
        {
            var b = new MeshBuilder();
            int n = N(22, 10);
            foreach (int s in Sides)
            {
                Log(b, V(s * PostX, -3f, Gate), V(s * PostX, 3.6f, Gate), 0.13f, Bark, 3 + s);
                Cord(b, V(s * PostX, 0.5f, Gate), Y, 0.13f, 6, 0.016f, Chalk); Cord(b, V(s * PostX, 3.05f, Gate), Y, 0.13f, 5, 0.016f, Madder);
                // the arm of a wing: up from the shoulder, over, and down by the post
                var p = Fittings.Smooth(new[] { V(s * 0.22f, 3.55f, Gate), V(s * 0.9f, 3.98f, Gate), V(s * 1.75f, 4.42f, Gate), V(s * 2.6f, 4.5f, Gate), V(s * 3.3f, 4.12f, Gate), V(s * 3.72f, 3.5f, Gate) }, n + 1);
                int row = 0;
                foreach (var (m, w, ln, c, tip) in new[] { (17, 0.125f, 1.22f, Madder, Ink), (17, 0.115f, 0.82f, Cream, Madder), (16, 0.105f, 0.46f, Teal, Gilt) })
                {
                    int k = N(m, m / 2 + 1);
                    for (int i = 0; i < k; i++)
                    {
                        float f = (i + 0.5f + 0.25f * (row & 1)) / (k + 0.25f), q = f * (p.Length - 1); int j = Math.Min(p.Length - 2, (int)q); var at = p[j].Lerp(p[j + 1], q - j);
                        float a = Mathf.Lerp(-0.02f, 0.92f, Mathf.Pow(f, 1.5f)), len = ln * (0.72f + 0.55f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, f * 0.9f + 0.12f))) * (f < 0.15f ? 0.84f : 1f);
                        foreach (int o in Sides)
                            // (neighbours overlap: each at a depth of its own)
                            Feather(b, at + V(0, 0.02f, o * (0.05f + 0.034f * row + 0.006f * (i % 3))), V(s * Mathf.Sin(a), -Mathf.Cos(a), 0), len, w * (Rich ? 1f : 1.9f), Tone(c, 0.1f * (H(i, row + 9) - 0.5f)), tip, Z * o, 0.008f);
                    }
                    row++;
                }
                float[] aw = new float[p.Length], ad = new float[p.Length], gw = Same(0.03f, p.Length), gd = Same(0.05f, p.Length); var over = new Vector3[p.Length];
                for (int i = 0; i < p.Length; i++) { float t = i / (p.Length - 1f); aw[i] = Mathf.Lerp(0.15f, 0.07f, t); ad[i] = Mathf.Lerp(0.18f, 0.12f, t); over[i] = p[i] + Y * (0.02f + aw[i] * 0.6f); }
                using (b.Of(Finish.Wood)) { b.Sweep(p, aw, ad, Dark, N(8, 5)); b.Sweep(over, gw, gd, Gilt, N(6, 4)); }
                for (int i = 0; i < 5; i++) Cap(b, p[Math.Min(p.Length - 1, (3 + 4 * i) * (p.Length - 1) / n)] + Y * 0.15f, 0.5f, 0.09f, 0.26f);
            }
            // the sun behind its head, which is what one sees coming from the summit
            var h = V(0, 3.95f, Gate); var sun = h + V(0, 0.1f, 0.34f);
            using (b.Of(Finish.Wood))
            {
                b.Cylinder(sun, sun + Z * 0.06f, 0.62f, 0.62f, Gilt, N(24, 12)); b.Cylinder(sun + Z * 0.06f, sun + Z * 0.085f, 0.5f, 0.5f, Madder, N(24, 12));
                b.Cylinder(sun + Z * 0.085f, sun + Z * 0.105f, 0.2f, 0.2f, Gilt, N(16, 8));
                for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); b.Beam(sun + Z * 0.03f + d * 0.6f, sun + Z * 0.03f + d * ((k & 1) == 1 ? 0.86f : 0.76f), 0.1f, 0.03f, Gilt); if (Rich) b.Beam(sun + Z * 0.09f + d * 0.22f, sun + Z * 0.09f + d * 0.44f, 0.035f, 0.02f, Honey); }
            }
            using (b.Of(Finish.Wood))
            {
                b.Sweep([h + V(0, -0.5f, 0), h + V(0, -0.1f, 0), h + V(0, 0.28f, -0.1f), h + V(0, 0.42f, -0.3f)], [0.34f, 0.36f, 0.33f, 0.2f], [0.24f, 0.28f, 0.3f, 0.22f], Cream, N(12, 7));
                b.Sphere(h + V(0, 0.26f, -0.26f), 0.3f, Ink, N(9, 5), N(14, 8)); b.Sphere(h + V(0, 0.16f, -0.34f), 0.255f, Cream, N(8, 5), N(12, 7));
            }
            using (b.Of(Finish.Gloss))
            {
                b.Sweep([h + V(0, 0.2f, -0.52f), h + V(0, 0.17f, -0.68f), h + V(0, 0.04f, -0.8f), h + V(0, -0.1f, -0.78f)], [0.13f, 0.11f, 0.06f, 0f], [0.12f, 0.1f, 0.05f, 0f], Honey, N(8, 5));
                foreach (int s in Sides)
                {
                    b.Sphere(h + V(s * 0.19f, 0.27f, -0.45f), 0.07f, Palette.Hex("#1c1a1e"), N(7, 4), N(10, 6)); b.Sphere(h + V(s * 0.205f, 0.3f, -0.505f), 0.022f, Colors.White, 5, 7);
                    b.Sweep([h + V(s * 0.2f, 0.2f, -0.47f), h + V(s * 0.24f, 0.02f, -0.4f), h + V(s * 0.2f, -0.14f, -0.34f)], [0.045f, 0.05f, 0f], [0.03f, 0.03f, 0f], Ink, 6);
                }
            }
            for (int i = 0; i < 7; i++) { float x = (i - 3) * 0.1f; Feather(b, h + V(x, 0.02f - Mathf.Abs(x) * 0.3f, -0.3f - 0.006f * (i & 1)), V(x * 0.8f, -1f, 0.1f), 0.5f, 0.07f, Cream, (i & 1) == 0 ? Madder : Teal, -Z, 0.01f); }
            Cap(b, h + V(0, 0.56f, -0.16f), 0.42f, 0.1f, 0.42f);
            return b;
        }

        // ---------------------------------------------------------------- the rails, the lamps, the snow

        public static readonly Vector3[] LampsAt = { new(HW - 0.47f, 1.94f, -SoarSpot.Entry), new(-HW + 0.47f, 1.94f, -8.9f), new(HW - 0.47f, 1.94f, -8.8f) };

        public static MeshBuilder Rails(int hand)
        {
            var b = new MeshBuilder();
            void Rail(float x, float z0, float z1, int seed)
            {
                int n = Math.Max(1, Mathf.RoundToInt(Mathf.Abs(z1 - z0) / 1.5f));
                Vector3 P(int i) => V(x, 0, Mathf.Lerp(z0, z1, i / (float)n));
                for (int i = 0; i <= n; i++)
                {
                    Log(b, P(i) - Y * 0.5f, P(i) + Y * 0.98f, 0.07f, Bark, seed + i, false);
                    using (b.Of(Finish.Wood)) b.Sphere(P(i) + Y * 1.03f, 0.09f, (i % 3) switch { 0 => Madder, 1 => Teal, _ => Gilt }, N(7, 4), N(10, 6));
                    Cap(b, P(i) + Y * 1.12f, 0.14f, 0.05f, 0.14f);
                }
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = P(i), c = P(i + 1);
                    foreach (var (y, sag) in new[] { (0.9f, 0.07f), (0.48f, 0.05f) })
                    {
                        int m = N(6, 2); var w = new Vector3[m + 1];
                        for (int t = 0; t <= m; t++) w[t] = a.Lerp(c, t / (float)m) + Y * (y - sag * Mathf.Sin(Mathf.Pi * t / m));
                        b.Rope(w, 0.02f, Chalk, N(6, 4));
                    }
                    using (b.Of(Finish.Cloth))
                        for (int k = 0; k < 4; k++)
                        {
                            float t = (k + 0.5f) / 4f, o = 0.05f * (H(k, seed + i) - 0.3f); var p = a.Lerp(c, t) + Y * (0.895f - 0.07f * Mathf.Sin(Mathf.Pi * t)); var col = ((k + seed + i) & 3) switch { 0 => Madder, 1 => Chalk, 2 => Teal, _ => Honey };
                            foreach (int s in Sides) b.Fan(s > 0 ? col : col.Darkened(0.1f), X * s, [p + V(0.003f * s, 0, -0.11f), p + V(0.003f * s, 0, 0.11f), p + V(o + 0.003f * s, -0.24f, 0)]);
                        }
                }
            }
            Rail(-hand * (HW - 0.05f), -0.1f, -10.3f, 50); Rail(hand * (HW - 0.05f), -SoarSpot.Entry - 0.1f, -10.3f, 60);
            foreach (var at in LampsAt)
            {
                float s = Mathf.Sign(at.X) * hand, x = hand * at.X + s * 0.42f;
                using (b.Of(Finish.Wood)) b.Sweep([V(x, 0.95f, at.Z), V(x, 1.7f, at.Z), V(x - s * 0.1f, 2.15f, at.Z), V(x - s * 0.45f, 2.22f, at.Z)], [0.05f, 0.045f, 0.04f, 0.025f], [0.05f, 0.045f, 0.04f, 0.025f], Bark, N(7, 4));
                b.HangingLantern(V(hand * at.X, 2.2f, at.Z), 0.12f, 0.8f);
            }
            // (what the wind leaves along the edges)
            using (b.Of(Finish.Plain))
                for (int i = 0; i < N(18, 8); i++)
                {
                    float x = ((i & 1) == 0 ? hand : -hand) * (HW - 0.2f - 0.2f * H(i, 90)), z = -3.6f - 7.6f * H(i, 91), r = 0.2f + 0.16f * H(i, 92);
                    b.Lump(V(x, 0.0f, z), V(r, r * 0.5f, r * 1.5f), Snow, i + 7, 1, 0.18f);
                }
            return b;
        }

        /// <summary>The gangway from the summit onto its side: so long, and how much lower its foot is (drop). Its boards lie on a slope one walks up.</summary>
        public const float WayLong = 1.9f, WayZ = -SoarSpot.Entry * 0.5f, WayWide = SoarSpot.Entry - 0.3f;
        public static (Transform3D Xf, Vector3 Size) WaySolid(int hand, float drop)
        {
            float a = Mathf.Atan2(drop, WayLong), len = Mathf.Sqrt(WayLong * WayLong + drop * drop);
            var turn = new Basis(Z, -hand * a);
            return (new Transform3D(turn, V(hand * (HW + WayLong * 0.5f), -drop * 0.5f, WayZ) - turn.Y * 0.06f), V(len + 0.1f, 0.12f, WayWide));
        }
        public static MeshBuilder Gangway(int hand, float drop)
        {
            var b = new MeshBuilder();
            var (xf, size) = WaySolid(hand, drop);
            using var _ = b.PushXf(xf);
            int n = N(9, 5);
            using (b.Of(Finish.Wood))
            {
                for (int i = 0; i < n; i++) b.RoundBox(V(size.X * ((i + 0.5f) / n - 0.5f), 0f, 0.05f * (H(i, 8) - 0.5f)), V(size.X / n - 0.02f, 0.09f, size.Z - 0.1f * H(i, 9)), 0.02f, Tone(Light, 0.24f * (H(i, 12) - 0.5f)), 1);
                foreach (int s in Sides) b.RoundBox(V(0f, -0.09f, s * (size.Z * 0.5f - 0.35f)), V(size.X, 0.1f, 0.14f), 0.02f, Oak, 1);
            }
            return b;
        }

        // ---------------------------------------------------------------- her nook and the rack

        /// <summary>The stove's door, which glows, and the pipe the smoke comes out of (for hand = 1).</summary>
        public static readonly Vector3 StoveAt = new(-2.75f, 0.35f, -0.75f), PipeAt = new(-3.05f, 3.3f, -0.75f);

        public static MeshBuilder Nook(int hand)
        {
            var b = new MeshBuilder();
            float Xh(float x) => x * hand;
            const float x0 = -3.5f, x1 = -1.5f, z0 = -0.25f, z1 = -3.1f, lo = 2.5f, hi = 2.98f;
            foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) { Log(b, V(Xh(x), -0.4f, z), V(Xh(x), x < -2f ? lo : hi, z), 0.06f, Bark, (int)(x * 5 + z) + 40, false); if (Rich) Cord(b, V(Xh(x), (x < -2f ? lo : hi) - 0.12f, z), Y, 0.06f, 4, 0.012f, Chalk); }
            using (b.Of(Finish.Cloth))
            {
                // the sail over it, a stripe of every two strips, hanging between its poles
                int nu = N(8, 3), nv = 10; var g = new Vector3[nu + 1, nv + 1];
                for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) { float u = i / (float)nu, v = j / (float)nv; g[i, j] = V(Xh(Mathf.Lerp(x0 - 0.25f, x1 + 0.3f, u)), Mathf.Lerp(lo, hi, u) + 0.05f - 0.16f * Mathf.Sin(Mathf.Pi * v) * Mathf.Sin(Mathf.Pi * u), Mathf.Lerp(z0 + 0.25f, z1 - 0.25f, v)); }
                b.Grid(g, Chalk, colorAt: (i, j) => j / 2 % 2 == 1 ? Madder : Chalk, inside: (i, j) => g[i, j] - Y, doubleSided: true, backColorAt: (i, j) => (j / 2 % 2 == 1 ? Madder : Chalk).Darkened(0.14f));
                for (int i = 0; i < 11; i++) { float z = Mathf.Lerp(z0 + 0.12f, z1 - 0.12f, i / 10f); var c = (i & 1) == 1 ? Madder : Chalk; foreach (int s in Sides) b.Fan(s > 0 ? c : c.Darkened(0.1f), X * s, [V(Xh(x1 + 0.3f) + 0.003f * s, hi + 0.05f, z - 0.13f), V(Xh(x1 + 0.3f) + 0.003f * s, hi + 0.05f, z + 0.13f), V(Xh(x1 + 0.33f) + 0.003f * s, hi - 0.19f, z)]); }
            }
            // the stove on its stone, its pipe out through the sail, a kettle on it
            var p = V(Xh(-3.05f), 0, -0.75f);
            using (b.Of(Finish.Stone)) b.RoundBox(p + Y * 0.045f, V(0.62f, 0.1f, 0.62f), 0.03f, Stone, 1);
            using (b.Of(Finish.Metal))
            {
                Turn(b, p + Y * 0.1f, Iron, N(12, 7), 0f, 0f, 0.2f, 0f, 0.26f, 0.14f, 0.26f, 0.42f, 0.2f, 0.52f, 0f, 0.52f);
                b.Cylinder(p + Y * 0.6f, p + Y * 3.15f, 0.055f, 0.055f, Iron, N(9, 5)); b.Cylinder(p + Y * 3.2f, p + Y * 3.3f, 0.12f, 0.03f, Iron, N(9, 5));
                Turn(b, p + V(Xh(0.08f), 0.62f, 0.08f), Fittings.Copper, N(10, 6), 0f, 0f, 0.1f, 0f, 0.12f, 0.07f, 0.06f, 0.15f, 0f, 0.17f);
                if (Rich) b.Rope([p + V(Xh(0.08f), 0.74f, -0.02f), p + V(Xh(0.08f), 0.9f, 0.08f), p + V(Xh(0.08f), 0.74f, 0.18f)], 0.01f, Iron, 5);
            }
            // the chest, the table with a map and a spyglass
            using (b.Of(Finish.Wood))
            {
                b.RoundBox(V(Xh(-3.05f), 0.25f, -2.72f), V(0.72f, 0.5f, 0.48f), 0.04f, Oak, 1); b.RoundBox(V(Xh(-3.05f), 0.74f, -1.72f), V(0.72f, 0.06f, 0.95f), 0.02f, Bare, 1);
                foreach (float x in new[] { -3.32f, -2.78f }) foreach (float z in new[] { -1.33f, -2.11f }) b.Cylinder(V(Xh(x), 0, z), V(Xh(x), 0.72f, z), 0.04f, 0.035f, Dark, N(7, 4));
            }
            using (b.Of(Finish.Cloth)) { b.RoundBox(V(Xh(-3.05f), 0.54f, -2.72f), V(0.76f, 0.1f, 0.52f), 0.045f, Madder, N(2, 1)); b.RoundBox(V(Xh(-3.05f), 0.776f, -1.72f), V(0.5f, 0.012f, 0.66f), 0.004f, Paper, 1); }
            using (b.Of(Finish.Metal))
            {
                foreach (int s in Sides) b.RoundBox(V(Xh(-3.05f) + s * 0.24f, 0.28f, -2.72f), V(0.06f, 0.52f, 0.5f), 0.015f, Gilt, 1);
                b.Cylinder(V(Xh(-3.2f), 0.81f, -1.9f), V(Xh(-2.95f), 0.81f, -1.55f), 0.03f, 0.022f, Gilt, N(9, 5)); b.Cylinder(V(Xh(-2.95f), 0.81f, -1.55f), V(Xh(-2.87f), 0.81f, -1.44f), 0.036f, 0.036f, Dark, N(9, 5));
            }
            // a few lines on the map: the mountain, the way down
            if (Rich) foreach (var (a, c) in new[] { (V(-3.2f, 0.7835f, -1.95f), V(-3.1f, 0.7835f, -1.8f)), (V(-3.1f, 0.7835f, -1.8f), V(-3.0f, 0.7835f, -1.95f)), (V(-3.1f, 0.7835f, -1.76f), V(-2.98f, 0.7835f, -1.5f)) }) b.Beam(V(Xh(a.X), a.Y, a.Z), V(Xh(c.X), c.Y, c.Z), 0.012f, 0.003f, Madder);
            Rack(b, hand);
            return b;
        }

        /// <summary>What glows in the nook: the stove's door (drawn with Mat.Emissive).</summary>
        public static MeshBuilder Glow(int hand) { var b = new MeshBuilder(Mat.Emissive); b.RoundBox(V(hand * -2.795f, 0.37f, -0.75f), V(0.03f, 0.15f, 0.18f), 0.012f, Palette.Hex("#ff9a3c"), 1); return b; }

        /// <summary>A racing wing rolled up round its poles, the carved bird's head of its nose on top.</summary>
        static void Rolled(MeshBuilder b, Vector3 at, float lean, Color c, int seed)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(X, 0.02f * ((seed & 1) == 0 ? 1f : -1f)) * new Basis(Z, lean), at));
            using (b.Of(Finish.Cloth))
            {
                float[] w = { 0.05f, 0.12f, 0.15f, 0.14f, 0.09f, 0.05f };
                b.Sweep([V(0, 0, 0), V(0, 0.25f, 0), V(0, 0.8f, 0), V(0, 1.4f, 0), V(0, 1.8f, 0), V(0, 1.95f, 0)], w, w, Cream, N(10, 6));
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3[5]; float[] ys = { 0.2f, 0.6f, 1f, 1.4f, 1.75f };
                    for (int i = 0; i < 5; i++) { float a = 1.3f * seed + 2.1f * k + ys[i] * 1.4f; p[i] = V(0.13f * Mathf.Cos(a), ys[i], 0.13f * Mathf.Sin(a)); }
                    b.Sweep(p, [0.05f, 0.06f, 0.06f, 0.055f, 0.03f], [0.03f, 0.03f, 0.03f, 0.03f, 0.02f], (k & 1) == 0 ? c : Gilt, N(6, 4));
                }
            }
            foreach (float y in new[] { 0.45f, 1.25f }) Cord(b, V(0, y, 0), Y, 0.15f, 3, 0.016f, Chalk);
            using (b.Of(Finish.Wood)) { b.Sphere(V(0, 2.02f, -0.02f), 0.11f, c, N(7, 4), N(10, 6)); b.Sweep([V(0, 2.04f, -0.1f), V(0, 2.02f, -0.2f), V(0, 1.95f, -0.24f)], [0.05f, 0.035f, 0f], [0.045f, 0.03f, 0f], Honey, N(7, 4)); }
        }

        static void Rack(MeshBuilder b, int hand)
        {
            const float x = 2.95f, z = -4.75f;
            float Xr(float dx) => hand * (x + dx);
            foreach (int q in Sides) { Log(b, V(Xr(0.25f), -0.1f, z + q * 1.15f), V(Xr(0.25f), 1.55f, z + q * 1.15f), 0.06f, Bark, 7 + q, false); using (b.Of(Finish.Wood)) b.RoundBox(V(Xr(0), 0.045f, z + q * 1.15f), V(0.6f, 0.09f, 0.12f), 0.02f, Oak, 1); }
            foreach (float y in new[] { 0.95f, 1.5f }) Log(b, V(Xr(0.25f), y, z - 1.3f), V(Xr(0.25f), y, z + 1.3f), 0.05f, Bark, (int)(y * 9));
            using (b.Of(Finish.Wood)) b.RoundBox(V(Xr(-0.14f), 0.15f, z), V(0.14f, 0.14f, 2.5f), 0.03f, Oak, 1);
            Color[] of = { Madder, Teal, Honey, Ink, Madder };
            for (int i = 0; i < of.Length; i++) Rolled(b, V(Xr(0.02f), 0.05f, z - 0.96f + 0.48f * i), -hand * 0.06f, of[i], i);
        }

        // ---------------------------------------------------------------- the board and the windsock

        public static readonly Vector3 SlateAt = new(0f, 1.26f, -0.05f);
        public const float SlateHalfW = 0.96f, SlateHalfH = 0.66f, TitleY = 2.14f, TitleZ = -0.068f;
        public static readonly (Vector3 At, Vector3 Size) BoardSolid = (new(0f, 1.25f, 0f), new(2.4f, 2.5f, 0.18f));

        /// <summary>The board with the farthest flights, its front at -z (the writing is the game's: SlateAt).</summary>
        public static MeshBuilder Board()
        {
            var b = new MeshBuilder();
            foreach (int s in Sides) { Log(b, V(s * 1.12f, -0.1f, 0), V(s * 1.12f, 2.42f, 0), 0.075f, Bark, 30 + s, false); Cord(b, V(s * 1.12f, 0.55f, 0), Y, 0.078f, 4, 0.014f, Madder); }
            using (b.Of(Finish.Wood)) { b.RoundBox(V(0, 1.34f, 0.02f), V(2.12f, 1.66f, 0.07f), 0.02f, Dark, 1); b.RoundBox(V(0, TitleY, -0.03f), V(1.86f, 0.25f, 0.06f), 0.03f, Teal, N(2, 1)); b.RoundBox(V(0, 0.52f, -0.03f), V(2.3f, 0.09f, 0.12f), 0.02f, Oak, 1); }
            using (b.Of(Finish.Stone)) b.RoundBox(V(0, SlateAt.Y, -0.02f), V(2 * SlateHalfW + 0.04f, 1.36f, 0.05f), 0.008f, Slate, 1);
            b.Cylinder(V(0.4f, 0.58f, -0.07f), V(0.5f, 0.58f, -0.075f), 0.012f, 0.012f, Linen, N(6, 4));
            foreach (int s in Sides)
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < 6; i++)
                    {
                        float f = (i + 0.5f) / 6f, a = r == 0 ? Mathf.Lerp(1.95f, 1.2f, f) : Mathf.Lerp(2f, 1.35f, f);
                        Feather(b, V(s * (0.12f + 0.5f * f), 2.5f + 0.18f * Mathf.Sin(f * 2.2f), -0.05f - 0.03f * r - 0.005f * (i & 1)), V(s * Mathf.Sin(a), -Mathf.Cos(a), 0), (r == 0 ? 0.62f : 0.4f) * (0.7f + 0.5f * f), 0.06f, r == 0 ? Madder : Cream, r == 0 ? Ink : Madder, -Z, 0.01f, both: true);
                    }
            using (b.Of(Finish.Metal)) b.Sphere(V(0, 2.55f, -0.06f), 0.17f, Gilt, N(8, 5), N(12, 7));
            Cap(b, V(0, 2.72f, -0.04f), 0.3f, 0.07f, 0.26f);
            return b;
        }

        public const float MastHigh = 4.1f;
        public static MeshBuilder Mast()
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood)) { Turn(b, V(0, -0.3f, 0), Chalk, 9, 0.085f, 0f, 0.07f, 1f, 0.04f, 4.6f, 0f, 4.62f); for (int i = 0; i < 5; i++) { float y = 0.5f + 0.8f * i; b.Cylinder(V(0, y, 0), V(0, y + 0.3f, 0), 0.08f - 0.006f * i, 0.078f - 0.006f * i, Teal, N(9, 6)); } }
            using (b.Of(Finish.Metal)) b.Sphere(V(0, 4.38f, 0), 0.09f, Gilt, N(7, 4), N(10, 6));
            return b;
        }

        /// <summary>The windsock, a stretch of it (Socks in all, each hinged on the one before), blown out along +x.</summary>
        public const int Socks = 5;
        public const float SockLong = 0.34f;
        public static MeshBuilder Sock(int i)
        {
            var b = new MeshBuilder();
            float r0 = 0.23f - 0.03f * i, r1 = 0.2f - 0.03f * i; var c = (i & 1) == 0 ? Madder : Chalk; int n = N(12, 7);
            using (b.Of(Finish.Cloth))
            {
                b.Cylinder(Vector3.Zero, V(SockLong, 0, 0), r0, r1, c, n, false, i == Socks - 1);
                if (i == 0) b.Cylinder(V(-0.03f, 0, 0), V(0.01f, 0, 0), 0.24f, 0.24f, Gilt, n, true, false);
            }
            return b;
        }
    }
}
