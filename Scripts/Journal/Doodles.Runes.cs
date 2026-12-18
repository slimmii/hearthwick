// The runes' drawings in the journal: a rubbing of each rune (the paper laid on the stone and the pencil rubbed flat over
// it, so the stone comes out grey and the grooves of the rune stay white), and the runes' deeds' icons.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Runestones.Model;

namespace Hearthwick.Journal
{
    public static partial class Doodles
    {
        static readonly Color Rock = Palette.Hex("#8f8a80"), PaperWhite = Palette.Hex("#fbf3e0");
        /// <summary>A rubbing's width over its height.</summary>
        public const float RubbingAspect = 0.62f;

        /// <summary>The stone's outline in a sketch of RubbingAspect (x 0..1, y 0..1/aspect down), a little different for
        /// every rune.</summary>
        static float[] StoneOutline(int index)
        {
            float H(int k) => Faceted.H(index, 9300 + k) - 0.5f;
            return new[]
            {
                0.13f + 0.04f * H(0), 1.56f, 0.08f + 0.04f * H(1), 1.05f, 0.1f + 0.04f * H(2), 0.5f, 0.2f + 0.05f * H(3), 0.16f + 0.05f * H(4),
                0.44f + 0.08f * H(5), 0.04f, 0.72f + 0.05f * H(6), 0.1f + 0.05f * H(7), 0.9f + 0.03f * H(8), 0.46f, 0.92f + 0.03f * H(9), 1.0f, 0.88f + 0.04f * H(10), 1.56f,
            };
        }

        /// <summary>A rubbing of the rune (known: false, only the stone's outline, faint, with nothing on it).</summary>
        public static void Rubbing(Pencil pen, Rune rune, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known, RubbingAspect);
            var outline = StoneOutline(rune.Index);
            k.Loop(outline);
            if (!known) return;
            // the stone: rubbed over twice, crossways, the second time lighter
            var poly = new List<Vector2>();
            for (int i = 0; i + 1 < outline.Length; i += 2) poly.Add(k.P(outline[i], outline[i + 1]));
            var shape = Pencil.Curve(poly, 5, true);
            pen.Hatch(shape, new Color(Rock, 0.7f), 2.6f, Mathf.DegToRad(-62f), 1.6f, seed + 600);
            pen.Hatch(shape, new Color(Rock, 0.4f), 3.4f, Mathf.DegToRad(30f), 1.4f, seed + 601);
            // the grooves stay white where the pencil did not reach into them, in the order they were cut
            float s = 0.25f;
            Vector2 At(float x, float y) => k.P(0.5f + x * s, 1.42f - y * s);
            float w = 0.052f * k.S / Math.Max(pen.Scale, 0.01f);
            int n = 0;
            foreach (var st in rune.Strokes)
            {
                var pts = new List<Vector2>();
                for (int i = 0; i + 1 < st.Length; i += 2) pts.Add(At(st[i], st[i + 1]));
                pen.Stroke(pts, PaperWhite, w, 0.6f, seed + 700 + n);
                // (and a pencil line along one edge of each groove, where its lip caught the lead)
                var edge = new List<Vector2>(pts.Count);
                foreach (var p in pts) edge.Add(p + new Vector2(-0.45f, -0.45f) * w * pen.Scale);
                pen.Stroke(edge, new Color(Lead, 0.55f), 1.1f, 0.8f, seed + 740 + n);
                n++;
            }
            // a few cracks and pits of the stone
            for (int i = 0; i < 3; i++)
            {
                float x = 0.22f + 0.56f * Faceted.H(rune.Index, 9400 + i), y = 0.3f + 1.1f * Faceted.H(rune.Index, 9410 + i);
                k.Dot(x, y, 0.012f);
            }
            k.L(0.18f, 1.48f, 0.27f, 1.38f, 0.3f, 1.44f);
        }

        /// <summary>The runes' deeds: one standing stone, a few, one under the sea, a ring of them.</summary>
        static bool RuneIcon(Pencil pen, string doodle, Rect2 box, int seed, bool done)
        {
            if (doodle is not ("menhir" or "menhirs" or "sea_menhir" or "stone_ring")) return false;
            var k = In(pen, box, seed, done);
            var gold = Palette.Hex("#f2c14e");
            void Stone(float x, float foot, float h, float wd, bool rune)
            {
                float l = x - wd * 0.5f, r = x + wd * 0.5f, top = foot - h;
                k.C(l, foot, l - 0.01f, foot - h * 0.55f, l + wd * 0.12f, top + h * 0.12f, x - wd * 0.1f, top, r - wd * 0.12f, top + h * 0.08f, r + 0.01f, foot - h * 0.5f, r, foot);
                k.Fill(Rock, -50f, true, l + 0.01f, foot, l, foot - h * 0.55f, l + wd * 0.13f, top + h * 0.13f, x - wd * 0.1f, top + 0.01f, r - wd * 0.13f, top + h * 0.09f, r, foot - h * 0.5f, r - 0.01f, foot);
                if (!rune || !done) return;
                // (a little rune on it, lit)
                float cx = x, y0 = foot - h * 0.22f, y1 = foot - h * 0.72f;
                var ink = k.Ink; float w = k.W;
                k.Ink = gold; k.W = 2.4f;
                k.L(cx, y0, cx, y1); k.L(cx, y1 + h * 0.12f, cx + wd * 0.26f, y1); k.L(cx, y1 + h * 0.26f, cx - wd * 0.26f, y1 + h * 0.12f);
                k.Ink = ink; k.W = w;
            }
            switch (doodle)
            {
                case "menhir":
                    k.C(0.08f, 0.9f, 0.3f, 0.88f, 0.7f, 0.89f, 0.92f, 0.9f);
                    Stone(0.5f, 0.89f, 0.8f, 0.36f, true);
                    if (done) { k.L(0.78f, 0.22f, 0.86f, 0.15f); k.L(0.8f, 0.34f, 0.9f, 0.33f); k.L(0.72f, 0.12f, 0.74f, 0.03f); }
                    return true;
                case "sea_menhir":
                    // the surface's waves over it, the stone on the sea floor, a frond of weed, bubbles going up
                    k.C(0.06f, 0.2f, 0.2f, 0.14f, 0.34f, 0.2f, 0.48f, 0.14f, 0.62f, 0.2f, 0.76f, 0.14f, 0.94f, 0.2f);
                    k.C(0.06f, 0.92f, 0.3f, 0.9f, 0.7f, 0.91f, 0.94f, 0.9f);
                    k.C(0.2f, 0.91f, 0.16f, 0.8f, 0.22f, 0.7f, 0.17f, 0.6f, 0.21f, 0.52f);
                    Stone(0.48f, 0.91f, 0.6f, 0.3f, true);
                    k.E(0.75f, 0.64f, 0.03f, 0.03f); k.E(0.79f, 0.52f, 0.024f, 0.024f);
                    if (done) { k.E(0.74f, 0.42f, 0.02f, 0.02f); k.E(0.78f, 0.33f, 0.016f, 0.016f); }
                    return true;
                case "menhirs":
                    k.C(0.04f, 0.9f, 0.4f, 0.88f, 0.96f, 0.9f);
                    Stone(0.24f, 0.88f, 0.52f, 0.22f, true);
                    Stone(0.74f, 0.86f, 0.6f, 0.24f, true);
                    Stone(0.5f, 0.92f, 0.78f, 0.28f, true);
                    return true;
                default:
                    // a ring of stones, seen from a little above
                    k.E(0.5f, 0.66f, 0.44f, 0.18f);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = Mathf.Tau * i / 7f + 0.4f;
                        float x = 0.5f + Mathf.Cos(a) * 0.4f, y = 0.66f + Mathf.Sin(a) * 0.16f;
                        if (Mathf.Sin(a) < 0f) Stone(x, y, 0.24f, 0.1f, false);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float a = Mathf.Tau * i / 7f + 0.4f;
                        float x = 0.5f + Mathf.Cos(a) * 0.4f, y = 0.66f + Mathf.Sin(a) * 0.16f;
                        if (Mathf.Sin(a) >= 0f) Stone(x, y, 0.34f, 0.13f, true);
                    }
                    if (done) for (int i = 0; i < 5; i++) { var d = Vector2.FromAngle(-Mathf.Pi * (0.15f + 0.175f * i)); k.L(0.5f + d.X * 0.12f, 0.3f + d.Y * 0.12f, 0.5f + d.X * 0.22f, 0.3f + d.Y * 0.22f); }
                    return true;
            }
        }
    }
}
