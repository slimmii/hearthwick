// The elves of the water lilies (Moonlight/LilyElvesFeature.cs): the game's own figure with long ears, a dress of petals, a
// cap that is a lily's bud turned over (or a wreath of flowers), shoes of a folded leaf, and wings. None of it is in the
// registries: nobody can put it on in the creator, and no villager comes by it by chance. A rig wears it when the look it is
// built from has an ElfLook (Appearance.Elf, in no save). Sketched in tools/blender_sketch/lilyelves.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Art.Fittings;

namespace Hearthwick.Characters
{
    /// <summary>What an elf wears: petals of Main, paler or darker toward Tip; a bud for a cap, or a wreath.</summary>
    public sealed record ElfLook(Color Main, Color Tip, bool Cap);

    public static partial class CharacterParts
    {
        static readonly Color ElfLeaf = Palette.Hex("#6f9e4c");

        static readonly OutfitPart ElfDress = new("elf", "", BuildPetalDress)
        {
            Sleeve = a => a.SkinC, Hand = a => a.SkinC, Legs = a => a.SkinC, Shoes = "leaf",
        };
        static readonly Part ElfCap = new("elf_cap", "", BuildBudCap) { Covers = 0.08f };

        /// <summary>A petal (or a leaf) along pts, root to tip, half as wide as wide at its broadest; out(i) is the way it faces,
        /// its edges stand off by cup.</summary>
        static void Petal(MeshBuilder b, Vector3[] pts, float wide, Func<int, Vector3> out_, float cup, Func<float, float, Color> col)
        {
            int n = pts.Length, m = Rich ? 5 : 3;
            var g = new Vector3[n, m];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), w = wide * Mathf.Max(0.03f, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * (0.16f + 0.84f * t))), 0.62f));
                var o = out_(i);
                var along = (pts[Math.Min(n - 1, i + 1)] - pts[Math.Max(0, i - 1)]).Normalized();
                var side = along.Cross(o).Normalized();
                for (int j = 0; j < m; j++) { float u = 2f * j / (m - 1f) - 1f; g[i, j] = pts[i] + side * (w * u) + o * (cup * u * u); }
            }
            Color At(int i, int j) => col(i / (n - 1f), Mathf.Abs(2f * j / (m - 1f) - 1f));
            b.Grid(g, col(0f, 0f), colorAt: At, inside: (i, j) => g[i, j] - out_(i), doubleSided: true, backColorAt: (i, j) => At(i, j).Darkened(0.12f));
        }

        static Vector3 Round(float a) => new(Mathf.Sin(a), 0f, -Mathf.Cos(a));

        static void BuildPetalDress(MeshBuilder b, Appearance a, float tw, float td)
        {
            var look = a.Elf;
            var t = Shape(tw, td);
            BodyBase(b, t, look.Main.Darkened(0.12f), look.Main.Darkened(0.12f));
            using var _ = b.Of(Finish.Cloth);
            Color Vein(Color c, float u) => u < 0.01f ? c.Darkened(0.07f) : c;
            // two rings of petals for a skirt, the under one longer, flicking out at their tips
            foreach (var (y0, y1, off, w, turn, c) in new[] { (0.10f, -0.205f, 0.115f, 0.086f, 0.5f, look.Main.Darkened(0.08f)), (0.115f, -0.13f, 0.10f, 0.082f, 0f, look.Main) })
                for (int k = 0; k < 9; k++)
                {
                    float an = Mathf.Tau * (k + turn) / 9f;
                    var pts = new Vector3[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float u = i / 7f, y = Mathf.Lerp(y0, y1, u), flick = Mathf.Max(0f, u - 0.8f) / 0.2f;
                        var p = t.Point(Mathf.Max(-0.05f, y), an, 0.012f + off * Mathf.Pow(u, 1.5f) + 0.02f * flick);
                        pts[i] = new Vector3(p.X, y + 0.018f * flick, p.Z);
                    }
                    var o = (Round(an) + Vector3.Up * 0.25f).Normalized();
                    Petal(b, pts, w, _ => o, -0.012f, (u, s) => Vein(c.Lerp(look.Tip, Mathf.Clamp(u * 1.25f - 0.3f, 0f, 1f)), s));
                }
            // the bodice: petals up over the chest, one over the other
            for (int k = 0; k < 7; k++)
            {
                float an = Mathf.Tau * (k + 0.5f) / 7f;
                var pts = new Vector3[8];
                for (int i = 0; i < 8; i++) pts[i] = t.Point(Mathf.Lerp(0.10f, 0.375f, i / 7f), an, 0.008f + 0.007f * Mathf.Sin(Mathf.Pi * i / 7f));
                Petal(b, pts, 0.088f, _ => Round(an), -0.008f, (u, s) => Vein(look.Main.Lerp(look.Tip, 0.65f * u), s));
            }
            // a girdle of two stems twisted together, and a collar of leaves
            for (int q = 0; q < 2; q++)
            {
                var stem = new List<Vector3>();
                for (int i = 0; i <= 60; i++) stem.Add(t.Point(0.112f + 0.008f * Mathf.Sin(i * 0.9f + q * Mathf.Pi), Mathf.Tau * i / 60f, 0.022f + 0.006f * Mathf.Cos(i * 0.9f + q * Mathf.Pi)));
                b.Tube(stem, 0.0085f, q == 0 ? ElfLeaf.Darkened(0.2f) : ElfLeaf, 6, false);
            }
            for (int k = 0; k < 10; k++)
            {
                float an = Mathf.Tau * k / 10f;
                Vector3 p0 = t.Point(0.425f, an, 0.004f), p1 = t.Point(0.40f, an, 0.035f), p2 = t.Point(0.365f, an, 0.052f);
                var o = (Round(an) + Vector3.Up * 0.6f).Normalized();
                Petal(b, new[] { p0, (p0 + p1) * 0.5f + Vector3.Up * 0.005f, p1, (p1 + p2) * 0.5f, p2 }, 0.04f, _ => o, 0.004f, (u, s) => ElfLeaf.Lightened(s < 0.01f ? 0.3f : 0.16f * u));
            }
        }

        /// <summary>Petals over the shoulder (the upper arm's pivot), and at the wrist a band of leaves (the elbow's).</summary>
        static void BuildElfSleeve(MeshBuilder b, Appearance a, bool wrist)
        {
            using var _ = b.Of(Finish.Cloth);
            int n = wrist ? 5 : 6;
            for (int k = 0; k < n; k++)
            {
                var d = new Vector3(Mathf.Cos(Mathf.Tau * k / n), 0f, Mathf.Sin(Mathf.Tau * k / n));
                if (wrist) { float y = -ForearmLen + 0.02f; Petal(b, new[] { d * 0.041f + Vector3.Up * (y - 0.004f), d * 0.047f + Vector3.Up * (y + 0.014f), d * 0.06f + Vector3.Up * (y + 0.037f) }, 0.028f, _ => d, 0f, (u, s) => ElfLeaf.Lightened(0.2f * u)); }
                else
                {
                    var o = (d + Vector3.Up * 0.4f).Normalized();
                    Petal(b, new[] { d * 0.02f + Vector3.Up * 0.062f, d * 0.056f + Vector3.Up * 0.045f, d * 0.074f, d * 0.082f + Vector3.Down * 0.045f, d * 0.098f + Vector3.Down * 0.075f }, 0.046f, _ => o, -0.006f, (u, s) => a.Elf.Main.Lerp(a.Elf.Tip, u));
                }
            }
        }

        /// <summary>Long ears, a leaf's shape: out, a little up and back.</summary>
        static void BuildElfEars(MeshBuilder b, Appearance a)
        {
            var skin = a.SkinC;
            foreach (float s in Sides)
            {
                var (p, _) = HeadShape.Side(-0.02f, 0.02f, s);
                var way = new Vector3(s * 0.86f, 0.42f, 0.30f).Normalized();
                var up = (Vector3.Up - way * Vector3.Up.Dot(way)).Normalized();
                var front = way.Cross(up); if (front.Z > 0f) front = -front;
                const int rows = 12, cols = 12;
                const float len = 0.165f;
                var g = new Vector3[rows + 1, cols];
                var bowl = new Vector3[9, 4];
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows, h = 0.052f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * (0.2f + 0.8f * t))), 0.8f) + 0.002f, d = 0.022f * Mathf.Pow(1f - t, 0.6f) + 0.003f;
                    var c = p - way * 0.02f + way * (len * t) + up * (0.022f * Mathf.Sin(Mathf.Pi * t * 0.9f) * (1f - t) + 0.016f * t * t);
                    for (int j = 0; j < cols; j++) g[i, j] = c + up * (Mathf.Cos(Mathf.Tau * j / cols) * h) + front * (Mathf.Sin(Mathf.Tau * j / cols) * d);
                    if (i is >= 2 and <= 10) for (int j = 0; j < 4; j++) { float u = (j - 1.5f) / 1.5f * 0.55f; bowl[i - 2, j] = c + front * (d * Mathf.Sqrt(1f - u * u) + 0.0015f) + up * (h * u); }
                }
                b.Grid(g, skin, wrapU: true, colorAt: (i, j) => skin.Lerp(Palette.Hex("#f08d86"), 0.35f * Mathf.Clamp(i / 12f - 0.35f, 0f, 1f)));
                b.Grid(bowl, skin, colorAt: (i, j) => skin.Darkened(0.12f).Lerp(Palette.Hex("#e98a80"), 0.3f), inside: (i, j) => bowl[i, j] - front);
            }
        }

        /// <summary>A lily's bud turned over: petals down round the head, their tips curling out, green on top, and the stalk.</summary>
        static void BuildBudCap(MeshBuilder b, Appearance a)
        {
            var look = a.Elf;
            using var _ = b.Of(Finish.Cloth);
            foreach (var (end, off, turn, w) in new[] { (1.52f, HatClear + 0.004f, 0.5f, 0.155f), (1.32f, HatClear + 0.016f, 0f, 0.145f) })
                for (int k = 0; k < 7; k++)
                {
                    float an = Mathf.Tau * (k + turn) / 7f, brow = 0.30f * Mathf.Cos(an);     // (shorter over the brow)
                    var pts = new Vector3[11]; var ns = new Vector3[11];
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = i / 10f, th = Mathf.Lerp(0.05f, end - brow, t);
                        var (p, nn) = HeadShape.AtDir(new Vector3(Mathf.Sin(an) * Mathf.Sin(th), Mathf.Cos(th), -Mathf.Cos(an) * Mathf.Sin(th)));
                        float curl = Mathf.Max(0f, (t - 0.72f) / 0.28f);
                        pts[i] = p + nn * (off + 0.022f * curl * curl) + new Vector3(0f, 0.075f * Mathf.Pow(1f - t, 2.2f), 0.02f * (1f - t));
                        ns[i] = nn;
                    }
                    Petal(b, pts, w, i => ns[i], -0.02f, (u, s) => (s < 0.01f ? look.Main.Lerp(look.Tip, Mathf.Clamp(u * 1.3f - 0.3f, 0f, 1f)).Darkened(0.06f) : look.Main.Lerp(look.Tip, Mathf.Clamp(u * 1.3f - 0.3f, 0f, 1f))));
                }
            // (nothing of the head between them on top)
            var crown = new Vector3[5, 20];
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 20; j++)
                {
                    float th = 0.02f + 0.75f * i / 4f, an = Mathf.Tau * j / 20f;
                    var (p, nn) = HeadShape.AtDir(new Vector3(Mathf.Sin(an) * Mathf.Sin(th), Mathf.Cos(th), -Mathf.Cos(an) * Mathf.Sin(th)));
                    crown[i, j] = p + nn * (HatClear - 0.004f) + Vector3.Up * (0.06f * (1f - i / 4f));
                }
            b.Grid(crown, look.Main.Darkened(0.1f), wrapU: true);
            var top = new Vector3(0f, HH + 0.075f + HatClear, 0.02f);
            for (int k = 0; k < 5; k++)
            {
                var d = Round(Mathf.Tau * k / 5f); var o = (d + Vector3.Up * 1.2f).Normalized();
                Petal(b, new[] { top + Vector3.Up * 0.03f, top + d * 0.035f + Vector3.Up * 0.024f, top + d * 0.07f, top + d * 0.10f + Vector3.Down * 0.03f, top + d * 0.115f + Vector3.Down * 0.044f }, 0.032f, _ => o, 0f, (u, s) => ElfLeaf.Lightened(0.12f * u));
            }
            var stalk = new List<Vector3> { top + Vector3.Up * 0.01f }; var ws = new List<float> { 0.017f };
            for (int i = 1; i <= 14; i++)
            {
                float t = i / 14f, an = t * 4.4f;
                stalk.Add(top + new Vector3(0.012f * Mathf.Sin(an), 0.02f + 0.105f * Mathf.Pow(t, 0.7f) - 0.05f * Mathf.Max(0f, t - 0.6f), 0.075f * t * t + 0.032f * (1f - Mathf.Cos(an * 0.9f)) * t));
                ws.Add(Mathf.Lerp(0.017f, 0.008f, t));
            }
            b.Sweep(stalk, ws, ws, ElfLeaf, 8);
            b.Sphere(stalk[^1], 0.016f, ElfLeaf.Lightened(0.25f), 6, 8);
        }

        /// <summary>A shoe of a folded leaf: its toe curled up, its edge in points round the ankle (the ankle's pivot).</summary>
        static void BuildLeafShoe(MeshBuilder b)
        {
            float sy = SoleY;
            using var _ = b.Of(Finish.Cloth);
            ShoeLoft(b, ElfLeaf, 0.07f, -0.15f, z => 0.062f, z => sy + Mathf.Max(0f, -0.11f - z) * 0.6f, z => sy + Mathf.Lerp(0.06f, 0.098f, Mathf.Clamp((z + 0.1f) / 0.09f, 0f, 1f)), 2.2f, (z, v) => ElfLeaf.Lightened(0.14f * v));
            var toe = new List<Vector3> { new(0, sy + 0.05f, -0.135f), new(0, sy + 0.07f, -0.17f), new(0, sy + 0.10f, -0.186f), new(0, sy + 0.125f, -0.17f), new(0, sy + 0.12f, -0.152f) };
            var w = new List<float> { 0.028f, 0.019f, 0.013f, 0.009f, 0.006f };
            b.Sweep(toe, w, w, ElfLeaf, 8);
            for (int k = 0; k < 6; k++)
            {
                var d = new Vector3(Mathf.Cos(Mathf.Tau * k / 6f), 0f, Mathf.Sin(Mathf.Tau * k / 6f));
                Petal(b, new[] { d * 0.052f + Vector3.Up * (sy + 0.08f), d * 0.062f + Vector3.Up * (sy + 0.105f), d * 0.08f + Vector3.Up * (sy + 0.127f), d * 0.102f + Vector3.Up * (sy + 0.134f) }, 0.036f, _ => d, 0f, (u, s) => ElfLeaf.Lightened(0.2f * u));
            }
        }

        /// <summary>One side's two wings, from their root between the shoulders (x out for side 1; the mesh for Shaders/elfwing.gdshader:
        /// UV.x along the wing, UV.y across it, COLOR.a how much of a vein or a rim it is).</summary>
        public static MeshBuilder BuildElfWings(Material mat, int side)
        {
            var b = new MeshBuilder(mat) { Shade = 0f };
            foreach (var (len, above, below, tilt, back, belly) in new[] { (0.62f, 0.05f, 0.155f, 42f, 0f, 1.5f), (0.43f, 0.04f, 0.125f, -18f, 0.015f, 1.35f) })
            {
                float r = Mathf.DegToRad(tilt);
                var d = new Vector3(side * Mathf.Cos(r) * 0.93f, Mathf.Sin(r), 0.36f).Normalized();
                var up = new Vector3(-side * Mathf.Sin(r), Mathf.Cos(r), 0f); up = (up - d * up.Dot(d)).Normalized();
                var nrm = d.Cross(up) * side;
                const int rows = 20, cols = 8;
                var at = new int[rows + 1, cols + 1];
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows;
                    float hi = above * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Pow(t, 0.8f))), 0.8f), lo = -below * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Pow(t, belly))), 0.75f);
                    for (int j = 0; j <= cols; j++)
                    {
                        float v = j / (float)cols;
                        at[i, j] = b.Vert(new Vector3(0f, 0f, back) + d * (len * t) + up * Mathf.Lerp(hi, lo, v), nrm, Colors.White, new Vector2(t, v));
                    }
                }
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++) { b.Tri(at[i, j], at[i + 1, j], at[i + 1, j + 1]); b.Tri(at[i, j], at[i + 1, j + 1], at[i, j + 1]); }
            }
            return b;
        }
    }
}
