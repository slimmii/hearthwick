// The journal's little drawings, done with the Pencil (Scribble.cs): a fish from its species' numbers (the same ones
// that shape its mesh), the farm animals, a dog in its own colours, and an icon for every deed. Each is pencil lines in
// a unit box (x to the right, y down the page) and a little coloured-pencil hatching, drawn in the order a hand would:
// the outline first, then the details, the colour last. Something not found yet is only a faint outline.
// A new deed's icon: one more case in Icon.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Fishing;

namespace Hearthwick.Journal
{
    public static partial class Doodles
    {
        public static readonly Color Lead = Palette.Hex("#4a3a2e");
        static readonly Color Faint = new(Palette.Hex("#8a7a66"), 0.42f);

        /// <summary>A pencil in a box: unit coordinates to pixels.</summary>
        sealed class Sketch
        {
            public Pencil Pen; public Vector2 O; public float S; public int Seed; public Color Ink = Lead; public float W = 1.7f;
            public bool Colour = true;
            int n;
            public Vector2 P(float x, float y) => O + new Vector2(x, y) * S;
            List<Vector2> Pts(float[] xy) { var l = new List<Vector2>(xy.Length / 2); for (int i = 0; i + 1 < xy.Length; i += 2) l.Add(P(xy[i], xy[i + 1])); return l; }
            /// <summary>Straight lines through points.</summary>
            public void L(params float[] xy) => Pen.Stroke(Pts(xy), Ink, W, 1f, Seed + n++);
            /// <summary>A curve through points; Loop closes it.</summary>
            public void C(params float[] xy) => Pen.Stroke(Pencil.Curve(Pts(xy)), Ink, W, 1f, Seed + n++);
            public void Loop(params float[] xy) => Pen.Stroke(Pencil.Curve(Pts(xy), 6, true), Ink, W, 1f, Seed + n++);
            /// <summary>An ellipse, or the part of it from a0 to a1 (degrees: 0 to the right, 90 down).</summary>
            public void E(float cx, float cy, float rx, float ry, float a0 = 0f, float a1 = 360f) =>
                Pen.Stroke(Pencil.Ellipse(P(cx, cy), rx * S, ry * S, Mathf.DegToRad(a0), Mathf.DegToRad(a1)), Ink, W, 1f, Seed + n++);
            public void Dot(float x, float y, float r) => Pen.Dot(P(x, y), r * S, Ink);
            /// <summary>Coloured pencil inside a shape (straight edges, or a curve through the points).</summary>
            public void Fill(Color c, float deg, bool curved, params float[] xy)
            {
                if (!Colour) return;
                var poly = curved ? Pencil.Curve(Pts(xy), 5, true) : Pts(xy);
                Pen.Hatch(poly, new Color(c, 0.62f), 4.2f, Mathf.DegToRad(deg), 1.9f, Seed + 500 + n++);
            }
            public void FillE(Color c, float deg, float cx, float cy, float rx, float ry)
            {
                if (!Colour) return;
                Pen.Hatch(Pencil.Ellipse(P(cx, cy), rx * S, ry * S), new Color(c, 0.62f), 4.2f, Mathf.DegToRad(deg), 1.9f, Seed + 500 + n++);
            }
        }

        static Sketch In(Pencil pen, Rect2 box, int seed, bool known, float aspect = 1f)
        {
            // the biggest box of this shape (width / height) that fits, centred
            float s = Mathf.Min(box.Size.X, box.Size.Y * aspect);
            var o = box.Position + (box.Size - new Vector2(s, s / aspect)) * 0.5f;
            return new Sketch { Pen = pen, O = o, S = s, Seed = seed, Ink = known ? Lead : Faint, Colour = known, W = known ? 1.7f : 1.4f };
        }

        // ---------------------------------------------------------------- fish

        /// <summary>A fish seen from the side, nose to the left, from its species' numbers. The box is twice as wide as high.</summary>
        public static void Fish(Pencil pen, FishSpecies sp, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known, 2f);
            Color back = Palette.Hex(sp.Back), side = Palette.Hex(sp.Side), belly = Palette.Hex(sp.Belly), fins = Palette.Hex(sp.Fins), mark = Palette.Hex(sp.Mark);
            const float x0 = 0.06f, len = 0.88f, body = 0.78f, cy = 0.25f;
            float deep = Mathf.Clamp(sp.Deep * 1.2f, 0.17f, 0.4f) * len;
            float X(float t) => x0 + len * body * t;
            float Top(float t) => cy - deep * 0.5f * FishMeshes.BodyAt(t).Deep;
            float Bot(float t) => cy + deep * 0.5f * FishMeshes.BodyAt(t).Deep;
            var top = new List<float>(); var bot = new List<float>(); var outline = new List<float>();
            const int n = 9;
            for (int i = 0; i <= n; i++) { float t = i / (float)n; top.Add(X(t)); top.Add(Top(t)); }
            for (int i = 0; i <= n; i++) { float t = i / (float)n; bot.Add(X(t)); bot.Add(Bot(t)); }
            outline.AddRange(top);
            for (int i = n; i >= 0; i--) { outline.Add(bot[i * 2]); outline.Add(bot[i * 2 + 1]); }
            // the body: over the back, then under the belly, both from the nose
            k.C(top.ToArray());
            k.C(bot.ToArray());
            // the tail: a paddle .. deeply forked
            float xr = X(1f) - 0.01f, h = Mathf.Max(deep * 0.5f, 0.11f * len), pd = deep * 0.5f * FishMeshes.BodyAt(1f).Deep;
            float tipX = x0 + len * (1f - 0.03f * (1f - sp.Fork)), midX = x0 + len * (1f - 0.08f * sp.Fork), notch = x0 + len * (1f - 0.17f * sp.Fork);
            k.L(xr, cy - pd, tipX, cy - h, midX, cy - h * 0.5f, notch, cy, midX, cy + h * 0.5f, tipX, cy + h, xr, cy + pd);
            // the fin on its back, the two underneath
            float sail = sp.Sail * deep, f0 = 0.33f, f1 = 0.66f, f2 = 0.72f;
            k.L(X(f0), Top(f0), X(f0) + 0.05f, Top(f0) - sail, X(f1), Top(f1) - sail * 0.5f, X(f2), Top(f2));
            k.L(X(0.47f), Bot(0.47f), X(0.47f) + 0.06f, Bot(0.47f) + 0.05f, X(0.47f) + 0.08f, Bot(0.5f));
            k.L(X(0.74f), Bot(0.74f), X(0.74f) + 0.05f, Bot(0.74f) + 0.04f, X(0.74f) + 0.065f, Bot(0.8f));
            if (known)
            {
                // the gill, the fin at its side, the eye, the mouth
                float gx = X(0.2f);
                k.C(gx, Top(0.2f) + deep * 0.22f, gx + 0.018f, cy, gx, Bot(0.2f) - deep * 0.2f);
                k.C(X(0.27f), cy + deep * 0.1f, X(0.27f) + 0.07f, cy + deep * 0.16f, X(0.27f) + 0.085f, cy + deep * 0.3f, X(0.27f) + 0.01f, cy + deep * 0.22f);
                float ex = X(0.1f), ey = cy - deep * 0.1f;
                k.E(ex, ey, 0.02f, 0.02f);
                k.Dot(ex + 0.004f, ey, 0.009f);
                k.L(x0 + 0.004f, cy + deep * 0.04f, x0 + 0.04f, cy + deep * 0.07f);
                if (sp.Whiskers) { k.C(x0 + 0.02f, cy + deep * 0.08f, x0 - 0.005f, cy + deep * 0.3f, x0 + 0.03f, cy + deep * 0.5f); k.C(x0 + 0.03f, cy + deep * 0.1f, x0 + 0.03f, cy + deep * 0.34f, x0 + 0.07f, cy + deep * 0.46f); }
                // its marks
                var was = k.Ink; k.Ink = new Color(mark.Darkened(0.1f), 0.85f);
                if (sp.Marks == FishMarks.Bars)
                    for (int i = 0; i < 5; i++) { float t = 0.27f + i * 0.125f; k.L(X(t), Top(t) + 0.004f, X(t) + 0.012f, cy + deep * 0.12f * FishMeshes.BodyAt(t).Deep); }
                else if (sp.Marks == FishMarks.Spots)
                    for (int i = 0; i < 9; i++)
                    {
                        float t = 0.26f + (i * 0.618f % 1f) * 0.6f, u = ((i * 0.37f + 0.2f) % 1f) * 0.75f - 0.45f;
                        k.E(X(t), cy + u * deep * 0.5f * FishMeshes.BodyAt(t).Deep, 0.008f, 0.007f);
                    }
                else if (sp.Marks == FishMarks.Line)
                    k.C(X(0.22f), cy - deep * 0.06f, X(0.5f), cy - deep * 0.08f, X(0.92f), cy - deep * 0.01f);
                k.Ink = was;
                // colour: the flanks, the back darker over them, the fins
                var poly = outline.ToArray();
                k.Fill(side.Lerp(belly, 0.25f), -38f, false, poly);
                var backPoly = new List<float>(top);
                for (int i = n; i >= 0; i--) { float t = i / (float)n; backPoly.Add(X(t)); backPoly.Add(Mathf.Lerp(Top(t), cy, 0.55f)); }
                k.Fill(back, -52f, false, backPoly.ToArray());
                k.Fill(fins, 60f, false, xr, cy - pd, tipX, cy - h, midX, cy - h * 0.5f, notch, cy, midX, cy + h * 0.5f, tipX, cy + h, xr, cy + pd);
                k.Fill(fins, 60f, false, X(f0), Top(f0), X(f0) + 0.05f, Top(f0) - sail, X(f1), Top(f1) - sail * 0.5f, X(f2), Top(f2));
            }
        }

        // ---------------------------------------------------------------- the farm animals

        static void Leg(Sketch k, float x, float y0, float y1, float w = 0.022f) => k.L(x - w, y0, x - w, y1, x + w, y1, x + w, y0);

        /// <summary>chicken, duck, sheep, pig, cow, horse, goat, polar_bear, dolphin: seen from the side, looking right.</summary>
        public static void Animal(Pencil pen, string kind, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known);
            switch (kind)
            {
                case "cow":
                {
                    k.Loop(0.18f, 0.42f, 0.3f, 0.36f, 0.55f, 0.35f, 0.7f, 0.4f, 0.74f, 0.55f, 0.68f, 0.66f, 0.45f, 0.68f, 0.25f, 0.66f, 0.16f, 0.56f);
                    k.E(0.82f, 0.38f, 0.1f, 0.11f);
                    k.E(0.88f, 0.45f, 0.062f, 0.05f);
                    foreach (float x in new[] { 0.25f, 0.33f, 0.58f, 0.66f }) Leg(k, x, 0.66f, 0.86f);
                    k.C(0.17f, 0.45f, 0.1f, 0.5f, 0.1f, 0.64f); k.L(0.085f, 0.64f, 0.1f, 0.7f, 0.115f, 0.64f);
                    if (!known) break;
                    k.C(0.76f, 0.29f, 0.74f, 0.22f, 0.78f, 0.19f); k.C(0.88f, 0.29f, 0.91f, 0.22f, 0.87f, 0.19f);
                    k.L(0.73f, 0.33f, 0.66f, 0.3f, 0.72f, 0.38f);
                    k.Dot(0.82f, 0.35f, 0.012f); k.Dot(0.865f, 0.45f, 0.007f); k.Dot(0.895f, 0.45f, 0.007f);
                    k.C(0.48f, 0.68f, 0.52f, 0.74f, 0.58f, 0.68f);
                    var patch = Palette.Hex("#3a3236");
                    k.Fill(patch, -40f, true, 0.3f, 0.39f, 0.43f, 0.38f, 0.46f, 0.48f, 0.36f, 0.53f, 0.27f, 0.47f);
                    k.Fill(patch, -40f, true, 0.55f, 0.5f, 0.66f, 0.45f, 0.7f, 0.58f, 0.58f, 0.64f);
                    k.FillE(Palette.Hex("#f3b2b2"), 30f, 0.88f, 0.45f, 0.06f, 0.048f);
                    break;
                }
                case "sheep":
                {
                    // a cloud of wool: bumps round an oval
                    const int bumps = 10;
                    for (int i = 0; i < bumps; i++)
                    {
                        float a = 360f * i / bumps;
                        float cx = 0.45f + Mathf.Cos(Mathf.DegToRad(a)) * 0.24f, cy = 0.5f + Mathf.Sin(Mathf.DegToRad(a)) * 0.16f;
                        k.E(cx, cy, 0.075f, 0.07f, a - 105f, a + 105f);
                    }
                    k.E(0.77f, 0.45f, 0.085f, 0.1f);
                    foreach (float x in new[] { 0.3f, 0.38f, 0.54f, 0.62f }) Leg(k, x, 0.68f, 0.84f, 0.016f);
                    if (!known) break;
                    k.L(0.7f, 0.4f, 0.63f, 0.42f, 0.7f, 0.46f);
                    k.Dot(0.79f, 0.43f, 0.011f);
                    k.FillE(Palette.Hex("#4a3d3a"), -35f, 0.77f, 0.45f, 0.08f, 0.095f);
                    k.FillE(Palette.Hex("#d8cdb4"), 40f, 0.45f, 0.5f, 0.25f, 0.17f);
                    break;
                }
                case "pig":
                {
                    k.E(0.45f, 0.52f, 0.28f, 0.19f);
                    k.E(0.74f, 0.48f, 0.13f, 0.13f);
                    foreach (float x in new[] { 0.28f, 0.36f, 0.56f, 0.64f }) Leg(k, x, 0.69f, 0.82f);
                    k.C(0.17f, 0.48f, 0.12f, 0.44f, 0.09f, 0.49f, 0.13f, 0.53f, 0.14f, 0.47f);
                    if (!known) break;
                    k.E(0.85f, 0.5f, 0.048f, 0.058f);
                    k.Dot(0.84f, 0.5f, 0.007f); k.Dot(0.865f, 0.5f, 0.007f);
                    k.L(0.66f, 0.38f, 0.68f, 0.28f, 0.75f, 0.36f); k.L(0.76f, 0.36f, 0.82f, 0.28f, 0.83f, 0.38f);
                    k.Dot(0.76f, 0.45f, 0.011f);
                    var pink = Palette.Hex("#f09aa0");
                    k.FillE(pink, -40f, 0.45f, 0.52f, 0.27f, 0.18f);
                    k.FillE(pink, -40f, 0.74f, 0.48f, 0.12f, 0.12f);
                    break;
                }
                case "chicken":
                {
                    k.Loop(0.3f, 0.45f, 0.42f, 0.38f, 0.6f, 0.42f, 0.66f, 0.55f, 0.58f, 0.68f, 0.4f, 0.7f, 0.28f, 0.6f);
                    k.E(0.66f, 0.33f, 0.075f, 0.08f);
                    k.C(0.3f, 0.47f, 0.2f, 0.36f, 0.16f, 0.26f); k.C(0.29f, 0.52f, 0.16f, 0.42f, 0.1f, 0.36f); k.C(0.28f, 0.57f, 0.17f, 0.52f, 0.11f, 0.5f);
                    k.L(0.44f, 0.7f, 0.44f, 0.82f, 0.4f, 0.85f); k.L(0.44f, 0.82f, 0.48f, 0.85f);
                    k.L(0.54f, 0.69f, 0.54f, 0.82f, 0.5f, 0.85f); k.L(0.54f, 0.82f, 0.58f, 0.85f);
                    if (!known) break;
                    k.C(0.61f, 0.27f, 0.62f, 0.21f, 0.65f, 0.25f, 0.67f, 0.19f, 0.69f, 0.25f, 0.72f, 0.22f, 0.71f, 0.28f);
                    k.L(0.73f, 0.32f, 0.8f, 0.35f, 0.73f, 0.37f);
                    k.C(0.7f, 0.39f, 0.71f, 0.45f, 0.68f, 0.42f);
                    k.Dot(0.68f, 0.32f, 0.01f);
                    k.C(0.38f, 0.5f, 0.48f, 0.48f, 0.55f, 0.55f, 0.45f, 0.6f, 0.38f, 0.56f);
                    k.Fill(Palette.Hex("#e0453a"), 20f, true, 0.61f, 0.27f, 0.63f, 0.21f, 0.67f, 0.2f, 0.71f, 0.23f, 0.71f, 0.28f);
                    k.Fill(Palette.Hex("#f2a23a"), 20f, false, 0.73f, 0.32f, 0.8f, 0.35f, 0.73f, 0.37f);
                    k.Fill(Palette.Hex("#d9a066"), -40f, true, 0.3f, 0.45f, 0.42f, 0.38f, 0.6f, 0.42f, 0.66f, 0.55f, 0.58f, 0.68f, 0.4f, 0.7f, 0.28f, 0.6f);
                    break;
                }
                case "duck":
                {
                    k.Loop(0.22f, 0.55f, 0.3f, 0.48f, 0.55f, 0.48f, 0.7f, 0.52f, 0.74f, 0.6f, 0.62f, 0.7f, 0.35f, 0.7f, 0.24f, 0.64f);
                    k.L(0.23f, 0.54f, 0.14f, 0.47f, 0.24f, 0.6f);
                    k.C(0.6f, 0.5f, 0.62f, 0.4f, 0.63f, 0.34f); k.C(0.7f, 0.52f, 0.72f, 0.44f, 0.72f, 0.37f);
                    k.E(0.69f, 0.3f, 0.075f, 0.075f);
                    k.C(0.76f, 0.28f, 0.85f, 0.29f, 0.86f, 0.33f, 0.76f, 0.34f);
                    if (!known) break;
                    k.Dot(0.7f, 0.28f, 0.01f);
                    k.C(0.36f, 0.56f, 0.5f, 0.53f, 0.6f, 0.6f, 0.46f, 0.64f, 0.36f, 0.6f);
                    var water = k.Ink; k.Ink = new Color(Palette.Hex("#3b97b3"), 0.8f);
                    k.C(0.08f, 0.75f, 0.14f, 0.72f, 0.2f, 0.75f, 0.26f, 0.72f, 0.32f, 0.75f);
                    k.C(0.62f, 0.77f, 0.68f, 0.74f, 0.74f, 0.77f, 0.8f, 0.74f, 0.86f, 0.77f);
                    k.Ink = water;
                    k.FillE(Palette.Hex("#3f8a5a"), -40f, 0.69f, 0.3f, 0.07f, 0.07f);
                    k.Fill(Palette.Hex("#f2c14e"), 20f, true, 0.76f, 0.28f, 0.85f, 0.29f, 0.86f, 0.33f, 0.76f, 0.34f);
                    k.Fill(Palette.Hex("#b89a72"), -40f, true, 0.22f, 0.55f, 0.3f, 0.48f, 0.55f, 0.48f, 0.7f, 0.52f, 0.74f, 0.6f, 0.62f, 0.7f, 0.35f, 0.7f, 0.24f, 0.64f);
                    break;
                }
                case "horse":
                {
                    k.Loop(0.2f, 0.45f, 0.32f, 0.39f, 0.55f, 0.39f, 0.66f, 0.43f, 0.7f, 0.54f, 0.62f, 0.62f, 0.3f, 0.62f, 0.2f, 0.56f);
                    k.L(0.6f, 0.41f, 0.7f, 0.22f); k.L(0.7f, 0.47f, 0.8f, 0.31f);
                    k.Loop(0.7f, 0.22f, 0.78f, 0.18f, 0.9f, 0.28f, 0.93f, 0.36f, 0.88f, 0.38f, 0.8f, 0.32f);
                    foreach (float x in new[] { 0.27f, 0.35f, 0.57f, 0.65f }) Leg(k, x, 0.62f, 0.88f, 0.018f);
                    k.C(0.2f, 0.47f, 0.1f, 0.5f, 0.08f, 0.7f, 0.12f, 0.78f);
                    if (!known) break;
                    k.L(0.72f, 0.2f, 0.73f, 0.12f, 0.77f, 0.18f);
                    k.Dot(0.8f, 0.25f, 0.011f); k.Dot(0.905f, 0.345f, 0.006f);
                    var maneC = Palette.Hex("#5a3a26");
                    k.Fill(maneC, 70f, false, 0.61f, 0.4f, 0.7f, 0.21f, 0.655f, 0.2f, 0.555f, 0.39f);
                    k.Fill(maneC, 80f, true, 0.2f, 0.47f, 0.1f, 0.5f, 0.08f, 0.7f, 0.12f, 0.78f, 0.15f, 0.6f);
                    k.Fill(Palette.Hex("#b9733f"), -40f, true, 0.2f, 0.45f, 0.32f, 0.39f, 0.55f, 0.39f, 0.66f, 0.43f, 0.7f, 0.54f, 0.62f, 0.62f, 0.3f, 0.62f, 0.2f, 0.56f);
                    break;
                }
                case "dolphin":
                {
                    // a dolphin swimming along: a round melon over a short beak, a fin on the back leaning back, a flipper,
                    // forked flukes; a wave under it
                    float[] body = { 0.2f, 0.52f, 0.35f, 0.43f, 0.55f, 0.385f, 0.7f, 0.405f, 0.79f, 0.45f, 0.86f, 0.495f, 0.93f, 0.515f,
                        0.9f, 0.545f, 0.8f, 0.575f, 0.58f, 0.615f, 0.36f, 0.6f, 0.2f, 0.555f };
                    k.Loop(body);
                    k.C(0.47f, 0.405f, 0.45f, 0.32f, 0.4f, 0.265f); k.C(0.4f, 0.265f, 0.5f, 0.3f, 0.585f, 0.39f);
                    k.L(0.2f, 0.52f, 0.08f, 0.43f, 0.13f, 0.535f, 0.08f, 0.64f, 0.2f, 0.555f);
                    k.C(0.66f, 0.595f, 0.62f, 0.66f, 0.56f, 0.69f, 0.58f, 0.61f);
                    if (!known) break;
                    k.Dot(0.79f, 0.5f, 0.012f);
                    k.C(0.925f, 0.53f, 0.87f, 0.545f, 0.81f, 0.525f);
                    k.C(0.22f, 0.545f, 0.42f, 0.565f, 0.62f, 0.56f, 0.84f, 0.545f);
                    var sea = k.Ink; k.Ink = new Color(Palette.Hex("#3b97b3"), 0.8f);
                    k.C(0.06f, 0.78f, 0.14f, 0.74f, 0.22f, 0.78f, 0.3f, 0.74f, 0.38f, 0.78f);
                    k.C(0.56f, 0.8f, 0.64f, 0.76f, 0.72f, 0.8f, 0.8f, 0.76f, 0.88f, 0.8f);
                    k.Ink = sea;
                    var back = Palette.Hex("#6f8ea8");
                    k.Fill(back, -40f, true, body);
                    k.Fill(back, 60f, false, 0.47f, 0.405f, 0.45f, 0.32f, 0.4f, 0.265f, 0.5f, 0.3f, 0.585f, 0.39f);
                    break;
                }
                case "polar_bear":
                {
                    // a polar bear: long and heavy, the rump high, the head carried low on a long neck, little round ears
                    k.C(0.16f, 0.62f, 0.13f, 0.47f, 0.2f, 0.37f, 0.36f, 0.34f, 0.52f, 0.34f, 0.62f, 0.37f, 0.69f, 0.44f);
                    k.C(0.16f, 0.62f, 0.3f, 0.66f, 0.5f, 0.66f, 0.66f, 0.6f);
                    k.Loop(0.67f, 0.43f, 0.77f, 0.41f, 0.86f, 0.46f, 0.93f, 0.5f, 0.91f, 0.545f, 0.8f, 0.56f, 0.7f, 0.57f, 0.66f, 0.52f);
                    k.C(0.735f, 0.425f, 0.74f, 0.375f, 0.775f, 0.37f, 0.785f, 0.415f);
                    foreach (float x in new[] { 0.24f, 0.33f, 0.55f, 0.63f }) Leg(k, x, 0.6f, 0.86f, 0.03f);
                    if (!known) break;
                    k.Dot(0.925f, 0.505f, 0.013f); k.Dot(0.83f, 0.47f, 0.008f);
                    k.L(0.92f, 0.535f, 0.88f, 0.54f);
                    foreach (float x in new[] { 0.24f, 0.33f, 0.55f, 0.63f }) for (int i = 0; i < 3; i++) k.L(x + 0.03f + i * 0.004f, 0.86f, x + 0.042f + i * 0.004f, 0.875f);
                    var fur = Palette.Hex("#e6dcc4");
                    k.Fill(fur, -40f, true, 0.16f, 0.62f, 0.13f, 0.47f, 0.2f, 0.37f, 0.36f, 0.34f, 0.52f, 0.34f, 0.62f, 0.37f, 0.69f, 0.44f, 0.66f, 0.6f, 0.5f, 0.66f, 0.3f, 0.66f);
                    k.Fill(fur, -40f, true, 0.67f, 0.43f, 0.77f, 0.41f, 0.86f, 0.46f, 0.93f, 0.5f, 0.91f, 0.545f, 0.8f, 0.56f, 0.7f, 0.57f, 0.66f, 0.52f);
                    break;
                }
                case "goat":
                {
                    // a mountain goat: a hump over the shoulders, a coat that hangs in tufts, a beard and horns swept back
                    k.C(0.19f, 0.6f, 0.17f, 0.48f, 0.26f, 0.4f, 0.42f, 0.37f, 0.56f, 0.31f, 0.66f, 0.36f, 0.7f, 0.46f, 0.69f, 0.6f);
                    for (int i = 0; i < 6; i++) { float x = 0.19f + i * 0.0833f; k.C(x, 0.6f, x + 0.012f, 0.67f, x + 0.04f, 0.69f, x + 0.07f, 0.67f, x + 0.0833f, 0.6f); }
                    k.Loop(0.69f, 0.3f, 0.78f, 0.25f, 0.87f, 0.33f, 0.93f, 0.42f, 0.9f, 0.47f, 0.8f, 0.46f, 0.7f, 0.41f);
                    foreach (float x in new[] { 0.27f, 0.35f, 0.56f, 0.64f }) Leg(k, x, 0.69f, 0.87f, 0.019f);
                    k.L(0.19f, 0.47f, 0.13f, 0.41f, 0.18f, 0.53f);
                    if (!known) break;
                    k.C(0.75f, 0.26f, 0.74f, 0.17f, 0.68f, 0.11f, 0.61f, 0.1f); k.C(0.79f, 0.25f, 0.79f, 0.16f, 0.73f, 0.09f, 0.66f, 0.07f);
                    k.L(0.71f, 0.32f, 0.63f, 0.3f, 0.7f, 0.37f);
                    k.L(0.8f, 0.46f, 0.81f, 0.6f, 0.87f, 0.47f);
                    k.Dot(0.82f, 0.33f, 0.011f); k.Dot(0.915f, 0.42f, 0.007f);
                    foreach (float x in new[] { 0.27f, 0.35f, 0.56f, 0.64f }) k.L(x - 0.019f, 0.845f, x + 0.019f, 0.845f);
                    var horn = Palette.Hex("#3a3236");
                    k.Fill(horn, 70f, false, 0.75f, 0.26f, 0.74f, 0.17f, 0.68f, 0.11f, 0.61f, 0.1f, 0.66f, 0.07f, 0.73f, 0.09f, 0.79f, 0.16f, 0.79f, 0.25f);
                    k.Fill(Palette.Hex("#d6d0c0"), -40f, true, 0.19f, 0.6f, 0.17f, 0.48f, 0.26f, 0.4f, 0.42f, 0.37f, 0.56f, 0.31f, 0.66f, 0.36f, 0.7f, 0.46f, 0.69f, 0.6f, 0.6f, 0.68f, 0.28f, 0.68f);
                    break;
                }
            }
        }

        /// <summary>A dog in its own colours (its look), a pup with a bigger head and shorter legs.</summary>
        public static void Dog(Pencil pen, int look, bool pup, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known);
            var (coat, under, ears, pricked) = AnimalMeshes.DogColours(look);
            float hr = pup ? 0.15f : 0.12f, leg = pup ? 0.76f : 0.82f;
            k.Loop(0.24f, 0.5f, 0.34f, 0.44f, 0.56f, 0.45f, 0.64f, 0.5f, 0.64f, 0.62f, 0.3f, 0.64f, 0.24f, 0.58f);
            k.E(0.72f, 0.4f, hr, hr * 0.96f);
            k.C(0.72f + hr * 0.7f, 0.42f, 0.72f + hr * 1.5f, 0.42f, 0.72f + hr * 1.5f, 0.5f, 0.72f + hr * 0.6f, 0.5f);
            foreach (float x in new[] { 0.29f, 0.36f, 0.54f, 0.6f }) Leg(k, x, 0.62f, leg, 0.02f);
            k.C(0.25f, 0.5f, 0.16f, 0.42f, 0.14f, 0.3f);
            if (pricked) k.L(0.66f, 0.32f, 0.66f, 0.2f, 0.74f, 0.29f);
            else k.Loop(0.64f, 0.33f, 0.6f, 0.42f, 0.63f, 0.52f, 0.69f, 0.44f);
            if (!known) return;
            k.Dot(0.72f + hr * 1.45f, 0.44f, 0.013f);
            k.Dot(0.75f, 0.37f, 0.011f);
            k.C(0.72f + hr * 0.9f, 0.5f, 0.72f + hr * 1.05f, 0.56f, 0.72f + hr * 1.3f, 0.5f);
            // a collar: it is somebody's dog now
            var was = k.Ink; k.Ink = new Color(Palette.Hex("#c4473a"), 0.9f);
            k.C(0.64f, 0.46f, 0.66f, 0.5f, 0.7f, 0.52f);
            k.Ink = was;
            if (pricked) k.Fill(ears, 60f, false, 0.66f, 0.32f, 0.66f, 0.2f, 0.74f, 0.29f);
            else k.Fill(ears, 60f, true, 0.64f, 0.33f, 0.6f, 0.42f, 0.63f, 0.52f, 0.69f, 0.44f);
            var c = coat.Lerp(Colors.White, 0.5f).Luminance > 0.9f ? Palette.Hex("#d9cdb8") : coat;
            k.Fill(c, -40f, true, 0.24f, 0.5f, 0.34f, 0.44f, 0.56f, 0.45f, 0.64f, 0.5f, 0.64f, 0.62f, 0.3f, 0.64f, 0.24f, 0.58f);
            k.FillE(c, -40f, 0.72f, 0.4f, hr * 0.92f, hr * 0.9f);
            _ = under;
        }

        // ---------------------------------------------------------------- deeds

        /// <summary>The little drawing beside a deed (Deed.Doodle).</summary>
        public static void Icon(Pencil pen, string doodle, Rect2 box, int seed, bool done = true)
        {
            if (SeaIcon(pen, doodle, box, seed, done) || TradeIcon(pen, doodle, box, seed, done) || RuneIcon(pen, doodle, box, seed, done)) return;
            var k = In(pen, box, seed, done);
            Color gold = Palette.Hex("#f2c14e"), blue = Palette.Hex("#3b97b3"), red = Palette.Hex("#d9553f"), wood = Palette.Hex("#9a6640"), grey = Palette.Hex("#8f949c");
            switch (doodle)
            {
                case "hook":
                    k.L(0.5f, 0.02f, 0.5f, 0.14f);
                    k.E(0.5f, 0.18f, 0.04f, 0.04f);
                    k.C(0.5f, 0.22f, 0.5f, 0.55f, 0.48f, 0.72f, 0.38f, 0.8f, 0.27f, 0.72f, 0.27f, 0.56f);
                    k.L(0.27f, 0.56f, 0.34f, 0.63f);
                    k.Fill(grey, 40f, false, 0.47f, 0.22f, 0.53f, 0.22f, 0.53f, 0.6f, 0.47f, 0.6f);
                    break;
                case "fish": case "bigfish":
                {
                    float s = doodle == "bigfish" ? 1f : 0.8f, cx = 0.46f, cy = 0.52f;
                    k.Loop(cx - 0.34f * s, cy, cx - 0.2f * s, cy - 0.17f * s, cx + 0.08f * s, cy - 0.15f * s, cx + 0.26f * s, cy, cx + 0.08f * s, cy + 0.15f * s, cx - 0.2f * s, cy + 0.17f * s);
                    k.L(cx + 0.24f * s, cy, cx + 0.42f * s, cy - 0.16f * s, cx + 0.36f * s, cy, cx + 0.42f * s, cy + 0.16f * s, cx + 0.24f * s, cy);
                    k.Dot(cx - 0.22f * s, cy - 0.04f * s, 0.016f);
                    if (!done) break;
                    k.C(cx - 0.12f * s, cy - 0.1f * s, cx - 0.09f * s, cy, cx - 0.12f * s, cy + 0.1f * s);
                    if (doodle == "bigfish") { k.L(0.1f, 0.2f, 0.9f, 0.2f); k.L(0.1f, 0.15f, 0.1f, 0.25f); k.L(0.9f, 0.15f, 0.9f, 0.25f); }
                    k.Fill(blue, -40f, true, cx - 0.34f * s, cy, cx - 0.2f * s, cy - 0.17f * s, cx + 0.08f * s, cy - 0.15f * s, cx + 0.26f * s, cy, cx + 0.08f * s, cy + 0.15f * s, cx - 0.2f * s, cy + 0.17f * s);
                    break;
                }
                case "moon":
                    k.E(0.5f, 0.5f, 0.3f, 0.3f, 50f, 310f);
                    k.C(0.69f, 0.27f, 0.52f, 0.38f, 0.5f, 0.56f, 0.69f, 0.73f);
                    if (!done) break;
                    foreach (var (x, y) in new[] { (0.8f, 0.2f), (0.86f, 0.52f), (0.74f, 0.84f) }) { k.L(x - 0.04f, y, x + 0.04f, y); k.L(x, y - 0.04f, x, y + 0.04f); }
                    k.Fill(gold, -40f, true, 0.69f, 0.27f, 0.5f, 0.2f, 0.26f, 0.32f, 0.2f, 0.5f, 0.26f, 0.68f, 0.5f, 0.8f, 0.69f, 0.73f, 0.52f, 0.6f, 0.48f, 0.47f, 0.54f, 0.36f);
                    break;
                case "snowflake":
                {
                    var was = k.Ink; if (done) k.Ink = new Color(blue.Darkened(0.2f), 0.9f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = Mathf.DegToRad(30f + 60f * i), cx = Mathf.Cos(a), sy = Mathf.Sin(a);
                        k.L(0.5f - cx * 0.36f, 0.5f - sy * 0.36f, 0.5f + cx * 0.36f, 0.5f + sy * 0.36f);
                        foreach (float e in new[] { -1f, 1f })
                        {
                            float bx = 0.5f + cx * 0.24f * e, by = 0.5f + sy * 0.24f * e;
                            foreach (float t in new[] { -1f, 1f })
                            {
                                float b = a + t * 0.8f;
                                k.L(bx, by, bx + Mathf.Cos(b) * 0.1f * e, by + Mathf.Sin(b) * 0.1f * e);
                            }
                        }
                    }
                    k.Ink = was;
                    break;
                }
                case "crown":
                    k.L(0.2f, 0.72f, 0.18f, 0.34f, 0.35f, 0.52f, 0.5f, 0.26f, 0.65f, 0.52f, 0.82f, 0.34f, 0.8f, 0.72f, 0.2f, 0.72f);
                    k.L(0.2f, 0.64f, 0.8f, 0.64f);
                    if (!done) break;
                    k.Dot(0.18f, 0.32f, 0.02f); k.Dot(0.5f, 0.24f, 0.02f); k.Dot(0.82f, 0.32f, 0.02f);
                    k.Fill(gold, -40f, false, 0.2f, 0.72f, 0.18f, 0.34f, 0.35f, 0.52f, 0.5f, 0.26f, 0.65f, 0.52f, 0.82f, 0.34f, 0.8f, 0.72f);
                    break;
                case "spirit":
                {
                    // somebody standing in a trance, arms a little out, and their spirit swirling over in an arc of dots
                    // into a sheep
                    k.E(0.2f, 0.4f, 0.06f, 0.065f);
                    k.L(0.2f, 0.47f, 0.2f, 0.7f); k.L(0.2f, 0.7f, 0.15f, 0.88f); k.L(0.2f, 0.7f, 0.25f, 0.88f);
                    k.L(0.2f, 0.52f, 0.1f, 0.6f); k.L(0.2f, 0.52f, 0.3f, 0.6f);
                    k.C(0.68f, 0.66f, 0.74f, 0.58f, 0.84f, 0.6f, 0.88f, 0.68f, 0.84f, 0.76f, 0.72f, 0.78f, 0.64f, 0.73f, 0.68f, 0.66f);
                    k.E(0.6f, 0.66f, 0.045f, 0.04f);
                    k.L(0.7f, 0.77f, 0.69f, 0.88f); k.L(0.82f, 0.77f, 0.83f, 0.88f);
                    if (!done) break;
                    foreach (var (x, y) in new[] { (0.27f, 0.34f), (0.34f, 0.24f), (0.43f, 0.19f), (0.52f, 0.21f), (0.59f, 0.3f), (0.63f, 0.42f), (0.64f, 0.53f) })
                        k.Dot(x, y, 0.012f);
                    k.L(0.18f, 0.4f, 0.195f, 0.4f); k.L(0.205f, 0.4f, 0.22f, 0.4f);
                    k.Fill(Palette.Hex("#e9d98a"), 30f, true, 0.27f, 0.34f, 0.43f, 0.17f, 0.59f, 0.28f, 0.65f, 0.5f, 0.6f, 0.3f, 0.43f, 0.22f);
                    k.Fill(Palette.Hex("#f4f0e6").Darkened(0.12f), -30f, true, 0.68f, 0.66f, 0.74f, 0.58f, 0.84f, 0.6f, 0.88f, 0.68f, 0.84f, 0.76f, 0.72f, 0.78f, 0.64f, 0.73f);
                    break;
                }
                case "feather":
                {
                    // a feather drifting down, its quill and barbs, and the swoop it came down
                    k.C(0.3f, 0.78f, 0.45f, 0.55f, 0.62f, 0.32f, 0.72f, 0.2f);
                    k.C(0.36f, 0.68f, 0.38f, 0.5f, 0.5f, 0.32f, 0.68f, 0.18f);
                    k.C(0.42f, 0.7f, 0.58f, 0.6f, 0.7f, 0.42f, 0.74f, 0.22f);
                    if (!done) break;
                    for (int i = 0; i < 5; i++) { float u = 0.2f + i * 0.13f; k.L(0.72f - u * 0.4f, 0.2f + u * 0.55f, 0.66f - u * 0.4f, 0.24f + u * 0.5f); }
                    k.C(0.1f, 0.12f, 0.22f, 0.22f, 0.16f, 0.36f, 0.26f, 0.46f);
                    k.Fill(Palette.Hex("#c98b4a"), 35f, true, 0.36f, 0.68f, 0.38f, 0.5f, 0.5f, 0.32f, 0.68f, 0.18f, 0.74f, 0.22f, 0.7f, 0.42f, 0.58f, 0.6f, 0.42f, 0.7f);
                    break;
                }
                case "paw":
                    k.Loop(0.5f, 0.5f, 0.64f, 0.58f, 0.68f, 0.72f, 0.5f, 0.8f, 0.32f, 0.72f, 0.36f, 0.58f);
                    foreach (var (x, y) in new[] { (0.27f, 0.42f), (0.42f, 0.28f), (0.58f, 0.28f), (0.73f, 0.42f) }) k.E(x, y, 0.065f, 0.08f);
                    if (!done) break;
                    k.Fill(wood, -40f, true, 0.5f, 0.5f, 0.64f, 0.58f, 0.68f, 0.72f, 0.5f, 0.8f, 0.32f, 0.72f, 0.36f, 0.58f);
                    foreach (var (x, y) in new[] { (0.27f, 0.42f), (0.42f, 0.28f), (0.58f, 0.28f), (0.73f, 0.42f) }) k.FillE(wood, -40f, x, y, 0.06f, 0.075f);
                    break;
                case "bone":
                {
                    // a dog biscuit shaped like a bone, a heart floating over it
                    k.L(0.27f, 0.58f, 0.73f, 0.58f); k.L(0.27f, 0.7f, 0.73f, 0.7f);
                    k.E(0.21f, 0.56f, 0.075f, 0.07f, 120f, 400f); k.E(0.21f, 0.72f, 0.075f, 0.07f, -40f, 240f);
                    k.E(0.79f, 0.56f, 0.075f, 0.07f, 140f, 420f); k.E(0.79f, 0.72f, 0.075f, 0.07f, -60f, 220f);
                    if (!done) break;
                    k.Loop(0.5f, 0.44f, 0.38f, 0.32f, 0.4f, 0.2f, 0.5f, 0.25f, 0.6f, 0.2f, 0.62f, 0.32f);
                    k.Fill(Palette.Hex("#f25f84"), 40f, true, 0.5f, 0.44f, 0.38f, 0.32f, 0.4f, 0.2f, 0.5f, 0.25f, 0.6f, 0.2f, 0.62f, 0.32f);
                    k.Fill(Palette.Hex("#d99a52"), -40f, false, 0.27f, 0.58f, 0.73f, 0.58f, 0.73f, 0.7f, 0.27f, 0.7f);
                    foreach (var (x, y) in new[] { (0.21f, 0.56f), (0.21f, 0.72f), (0.79f, 0.56f), (0.79f, 0.72f) }) k.FillE(Palette.Hex("#d99a52"), -40f, x, y, 0.07f, 0.065f);
                    break;
                }
                case "rope":
                    k.E(0.42f, 0.42f, 0.24f, 0.2f);
                    k.E(0.42f, 0.42f, 0.17f, 0.135f);
                    k.C(0.6f, 0.56f, 0.7f, 0.66f, 0.66f, 0.8f, 0.82f, 0.86f);
                    if (!done) break;
                    for (int i = 0; i < 9; i++) { float a = 40f * i; k.L(0.42f + Mathf.Cos(Mathf.DegToRad(a)) * 0.17f, 0.42f + Mathf.Sin(Mathf.DegToRad(a)) * 0.135f, 0.42f + Mathf.Cos(Mathf.DegToRad(a + 14f)) * 0.24f, 0.42f + Mathf.Sin(Mathf.DegToRad(a + 14f)) * 0.2f); }
                    break;
                case "barn":
                    k.L(0.18f, 0.82f, 0.18f, 0.46f, 0.5f, 0.2f, 0.82f, 0.46f, 0.82f, 0.82f, 0.18f, 0.82f);
                    k.L(0.12f, 0.5f, 0.5f, 0.18f, 0.88f, 0.5f);
                    k.L(0.4f, 0.82f, 0.4f, 0.56f, 0.6f, 0.56f, 0.6f, 0.82f);
                    if (!done) break;
                    k.L(0.4f, 0.56f, 0.6f, 0.82f); k.L(0.6f, 0.56f, 0.4f, 0.82f);
                    k.E(0.5f, 0.38f, 0.05f, 0.05f);
                    k.Fill(red, -40f, false, 0.18f, 0.82f, 0.18f, 0.46f, 0.5f, 0.2f, 0.82f, 0.46f, 0.82f, 0.82f, 0.6f, 0.82f, 0.6f, 0.56f, 0.4f, 0.56f, 0.4f, 0.82f);
                    break;
                case "horseshoe":
                    k.C(0.27f, 0.22f, 0.2f, 0.5f, 0.32f, 0.74f, 0.5f, 0.8f, 0.68f, 0.74f, 0.8f, 0.5f, 0.73f, 0.22f);
                    k.C(0.4f, 0.24f, 0.35f, 0.48f, 0.41f, 0.62f, 0.5f, 0.66f, 0.59f, 0.62f, 0.65f, 0.48f, 0.6f, 0.24f);
                    k.L(0.27f, 0.22f, 0.4f, 0.24f); k.L(0.73f, 0.22f, 0.6f, 0.24f);
                    if (!done) break;
                    foreach (var (x, y) in new[] { (0.3f, 0.4f), (0.33f, 0.6f), (0.5f, 0.73f), (0.67f, 0.6f), (0.7f, 0.4f) }) k.Dot(x, y, 0.014f);
                    k.Fill(grey, -40f, true, 0.27f, 0.22f, 0.2f, 0.5f, 0.32f, 0.74f, 0.5f, 0.8f, 0.68f, 0.74f, 0.8f, 0.5f, 0.73f, 0.22f, 0.6f, 0.24f, 0.65f, 0.48f, 0.5f, 0.66f, 0.35f, 0.48f, 0.4f, 0.24f);
                    break;
                case "train":
                    k.L(0.16f, 0.62f, 0.16f, 0.42f, 0.56f, 0.42f); k.L(0.56f, 0.62f, 0.56f, 0.26f, 0.82f, 0.26f, 0.82f, 0.62f);
                    k.L(0.1f, 0.62f, 0.88f, 0.62f);
                    k.L(0.24f, 0.42f, 0.22f, 0.28f, 0.34f, 0.28f, 0.32f, 0.42f);
                    foreach (float x in new[] { 0.27f, 0.47f, 0.7f }) k.E(x, 0.7f, 0.08f, 0.08f);
                    if (!done) break;
                    k.L(0.62f, 0.32f, 0.76f, 0.32f, 0.76f, 0.44f, 0.62f, 0.44f, 0.62f, 0.32f);
                    k.Loop(0.3f, 0.2f, 0.36f, 0.12f, 0.46f, 0.14f, 0.44f, 0.22f, 0.36f, 0.24f);
                    k.Loop(0.5f, 0.12f, 0.58f, 0.05f, 0.68f, 0.09f, 0.64f, 0.16f, 0.55f, 0.17f);
                    k.Fill(red, -40f, false, 0.16f, 0.62f, 0.16f, 0.42f, 0.56f, 0.42f, 0.56f, 0.26f, 0.82f, 0.26f, 0.82f, 0.62f);
                    break;
                case "gondola":
                    // a cabin hanging from its rope, over a peak
                    k.L(0.06f, 0.24f, 0.94f, 0.08f);
                    k.L(0.5f, 0.16f, 0.5f, 0.33f);
                    k.L(0.28f, 0.43f, 0.5f, 0.32f, 0.72f, 0.43f, 0.28f, 0.43f);
                    k.L(0.33f, 0.43f, 0.33f, 0.74f, 0.67f, 0.74f, 0.67f, 0.43f);
                    k.L(0.33f, 0.56f, 0.67f, 0.56f);
                    if (!done) break;
                    k.L(0.45f, 0.43f, 0.45f, 0.56f); k.L(0.55f, 0.43f, 0.55f, 0.56f);
                    k.L(0.06f, 0.92f, 0.2f, 0.78f, 0.28f, 0.84f); k.L(0.72f, 0.84f, 0.82f, 0.72f, 0.94f, 0.9f);
                    k.Fill(blue, -40f, false, 0.33f, 0.56f, 0.67f, 0.56f, 0.67f, 0.74f, 0.33f, 0.74f);
                    k.Fill(red, 40f, false, 0.28f, 0.43f, 0.5f, 0.32f, 0.72f, 0.43f);
                    break;
                case "hammer":
                    k.L(0.26f, 0.84f, 0.56f, 0.42f); k.L(0.33f, 0.88f, 0.63f, 0.46f); k.L(0.26f, 0.84f, 0.33f, 0.88f);
                    k.L(0.44f, 0.36f, 0.5f, 0.24f, 0.8f, 0.42f, 0.74f, 0.54f, 0.44f, 0.36f);
                    if (!done) break;
                    k.Fill(wood, 50f, false, 0.26f, 0.84f, 0.56f, 0.42f, 0.63f, 0.46f, 0.33f, 0.88f);
                    k.Fill(grey, -30f, false, 0.44f, 0.36f, 0.5f, 0.24f, 0.8f, 0.42f, 0.74f, 0.54f);
                    break;
                case "waves":
                {
                    var was = k.Ink; if (done) k.Ink = new Color(blue.Darkened(0.15f), 0.9f);
                    foreach (float y in new[] { 0.34f, 0.52f, 0.7f })
                        k.C(0.12f, y, 0.22f, y - 0.07f, 0.32f, y, 0.42f, y - 0.07f, 0.52f, y, 0.62f, y - 0.07f, 0.72f, y, 0.82f, y - 0.07f, 0.9f, y);
                    k.Ink = was;
                    break;
                }
                case "signpost":
                    k.L(0.47f, 0.88f, 0.47f, 0.16f, 0.53f, 0.16f, 0.53f, 0.88f);
                    k.L(0.53f, 0.24f, 0.78f, 0.24f, 0.86f, 0.31f, 0.78f, 0.38f, 0.53f, 0.38f);
                    k.L(0.47f, 0.46f, 0.22f, 0.46f, 0.14f, 0.53f, 0.22f, 0.6f, 0.47f, 0.6f);
                    if (!done) break;
                    k.L(0.58f, 0.31f, 0.76f, 0.31f); k.L(0.24f, 0.53f, 0.42f, 0.53f);
                    k.Fill(wood, -40f, false, 0.53f, 0.24f, 0.78f, 0.24f, 0.86f, 0.31f, 0.78f, 0.38f, 0.53f, 0.38f);
                    k.Fill(wood, -40f, false, 0.47f, 0.46f, 0.22f, 0.46f, 0.14f, 0.53f, 0.22f, 0.6f, 0.47f, 0.6f);
                    break;
                case "aurora":
                {
                    var was = k.Ink;
                    var cols = new[] { Palette.Hex("#3fae8a"), Palette.Hex("#4a8ad0"), Palette.Hex("#9a6ac8") };
                    for (int i = 0; i < 3; i++)
                    {
                        if (done) k.Ink = new Color(cols[i], 0.9f);
                        float y = 0.3f + i * 0.14f;
                        k.C(0.1f, y + 0.08f, 0.26f, y - 0.06f, 0.42f, y + 0.06f, 0.6f, y - 0.08f, 0.76f, y + 0.02f, 0.9f, y - 0.06f);
                        if (done) for (int j = 0; j < 7; j++) { float x = 0.16f + j * 0.11f, yy = y + 0.05f * Mathf.Sin(j * 1.9f + i); k.L(x, yy, x + 0.01f, yy + 0.13f); }
                    }
                    k.Ink = was;
                    k.L(0.1f, 0.86f, 0.3f, 0.74f, 0.46f, 0.84f, 0.66f, 0.7f, 0.9f, 0.86f);
                    break;
                }
                case "moon_dance":
                {
                    // a water lily open on its leaf, an elf turning on one toe in the middle of it, the full moon behind
                    k.E(0.72f, 0.26f, 0.17f, 0.17f);
                    k.E(0.46f, 0.32f, 0.075f, 0.075f);
                    k.L(0.46f, 0.4f, 0.4f, 0.55f, 0.45f, 0.58f, 0.49f, 0.55f, 0.54f, 0.58f, 0.46f, 0.4f);
                    k.L(0.44f, 0.44f, 0.34f, 0.36f, 0.33f, 0.24f); k.L(0.48f, 0.44f, 0.58f, 0.4f, 0.64f, 0.33f);
                    k.L(0.46f, 0.57f, 0.46f, 0.72f); k.L(0.5f, 0.57f, 0.57f, 0.63f, 0.48f, 0.66f);
                    k.C(0.46f, 0.76f, 0.38f, 0.7f, 0.38f, 0.6f); k.C(0.38f, 0.6f, 0.3f, 0.64f, 0.27f, 0.74f);
                    k.C(0.3f, 0.66f, 0.18f, 0.64f, 0.12f, 0.68f, 0.22f, 0.8f, 0.46f, 0.84f, 0.7f, 0.8f, 0.8f, 0.68f, 0.74f, 0.64f, 0.62f, 0.66f);
                    k.C(0.46f, 0.76f, 0.54f, 0.7f, 0.56f, 0.64f); k.C(0.55f, 0.61f, 0.62f, 0.65f, 0.65f, 0.74f);
                    if (!done) break;
                    // her wings, her ear, a smile, a wreath
                    k.C(0.42f, 0.46f, 0.26f, 0.42f, 0.2f, 0.48f, 0.28f, 0.55f, 0.42f, 0.49f); k.C(0.5f, 0.47f, 0.64f, 0.45f, 0.7f, 0.51f, 0.63f, 0.56f, 0.5f, 0.5f);
                    k.L(0.39f, 0.33f, 0.33f, 0.3f, 0.4f, 0.29f); k.L(0.53f, 0.33f, 0.59f, 0.3f, 0.52f, 0.29f);
                    k.C(0.43f, 0.35f, 0.46f, 0.37f, 0.49f, 0.35f); k.C(0.4f, 0.28f, 0.46f, 0.26f, 0.52f, 0.28f);
                    k.C(0.04f, 0.88f, 0.24f, 0.84f, 0.5f, 0.9f, 0.76f, 0.85f, 0.96f, 0.89f);
                    foreach (var (x, y) in new[] { (0.14f, 0.2f), (0.22f, 0.36f), (0.88f, 0.52f) }) { k.L(x - 0.025f, y, x + 0.025f, y); k.L(x, y - 0.025f, x, y + 0.025f); }
                    k.Fill(gold, -40f, true, 0.55f, 0.26f, 0.6f, 0.14f, 0.72f, 0.09f, 0.84f, 0.14f, 0.89f, 0.26f, 0.84f, 0.38f, 0.72f, 0.43f, 0.6f, 0.38f);
                    k.Fill(Palette.Hex("#d77fa3"), 35f, true, 0.12f, 0.68f, 0.38f, 0.62f, 0.46f, 0.74f, 0.56f, 0.64f, 0.8f, 0.68f, 0.7f, 0.8f, 0.46f, 0.84f, 0.22f, 0.8f);
                    break;
                }
                case "rainbow":
                {
                    // the bow, a line for each colour, out of a cloud and down behind a hill
                    var was = k.Ink;
                    var cols = new[] { Palette.Hex("#c8553d"), Palette.Hex("#d98a3a"), Palette.Hex("#cfae3a"), Palette.Hex("#5a9a5a"), Palette.Hex("#4a7ac0"), Palette.Hex("#8a62b8") };
                    for (int i = 0; i < cols.Length; i++)
                    {
                        if (done) k.Ink = new Color(cols[i], 0.9f);
                        float r = 0.4f - i * 0.03f;
                        k.E(0.5f, 0.68f, r, r * 1.1f, 180f, 360f);
                    }
                    k.Ink = was;
                    k.C(0.04f, 0.72f, 0.06f, 0.62f, 0.14f, 0.62f, 0.2f, 0.56f, 0.28f, 0.62f, 0.34f, 0.66f, 0.32f, 0.74f);
                    k.L(0.05f, 0.74f, 0.32f, 0.74f);
                    k.C(0.52f, 0.86f, 0.66f, 0.76f, 0.8f, 0.72f, 0.95f, 0.8f);
                    if (done) for (int i = 0; i < 5; i++) { float x = 0.09f + i * 0.05f; k.L(x, 0.79f, x - 0.015f, 0.86f); }
                    break;
                }
                case "storm":
                    // the wind in curls, snow flying on it, and somebody lying under it
                    k.C(0.08f, 0.3f, 0.3f, 0.22f, 0.56f, 0.3f, 0.7f, 0.24f, 0.74f, 0.14f, 0.66f, 0.1f, 0.6f, 0.16f);
                    k.C(0.14f, 0.5f, 0.4f, 0.42f, 0.68f, 0.5f, 0.84f, 0.44f, 0.9f, 0.34f, 0.82f, 0.3f, 0.76f, 0.36f);
                    k.C(0.06f, 0.68f, 0.26f, 0.62f, 0.44f, 0.68f, 0.54f, 0.62f, 0.56f, 0.55f, 0.5f, 0.54f);
                    if (!done) break;
                    for (int i = 0; i < 9; i++) { float x = 0.14f + i * 0.09f, y = 0.16f + 0.5f * ((i * 0.37f) % 1f); k.L(x, y, x + 0.035f, y + 0.012f); }
                    k.L(0.1f, 0.9f, 0.92f, 0.9f);
                    k.E(0.3f, 0.84f, 0.045f, 0.045f);
                    k.L(0.35f, 0.85f, 0.56f, 0.86f, 0.7f, 0.88f); k.L(0.42f, 0.86f, 0.5f, 0.8f);
                    break;
                case "mist":
                    // banks of mist over the waves, and a head between them
                    k.C(0.08f, 0.8f, 0.2f, 0.74f, 0.32f, 0.82f, 0.44f, 0.76f, 0.56f, 0.82f, 0.68f, 0.76f, 0.8f, 0.82f, 0.92f, 0.76f);
                    k.E(0.5f, 0.68f, 0.05f, 0.05f, 180f, 360f);
                    k.C(0.1f, 0.5f, 0.2f, 0.42f, 0.34f, 0.44f, 0.4f, 0.5f, 0.52f, 0.46f, 0.6f, 0.52f);
                    k.C(0.42f, 0.3f, 0.52f, 0.22f, 0.66f, 0.24f, 0.72f, 0.3f, 0.84f, 0.26f, 0.92f, 0.32f);
                    if (!done) break;
                    k.L(0.1f, 0.52f, 0.6f, 0.52f); k.L(0.42f, 0.32f, 0.92f, 0.32f);
                    k.C(0.12f, 0.9f, 0.26f, 0.85f, 0.4f, 0.91f, 0.54f, 0.86f, 0.68f, 0.91f, 0.84f, 0.86f);
                    k.Fill(blue.Lerp(Colors.White, 0.5f), 0f, false, 0.08f, 0.8f, 0.92f, 0.8f, 0.92f, 0.94f, 0.08f, 0.94f);
                    break;
                case "dive":
                    // the waves above, and a diver going down head first, bubbles rising behind
                    k.C(0.06f, 0.16f, 0.2f, 0.12f, 0.34f, 0.17f, 0.48f, 0.12f, 0.62f, 0.17f, 0.76f, 0.12f, 0.94f, 0.16f);
                    k.E(0.56f, 0.74f, 0.045f, 0.045f);
                    k.L(0.53f, 0.7f, 0.44f, 0.5f);
                    k.L(0.44f, 0.5f, 0.36f, 0.36f); k.L(0.44f, 0.5f, 0.42f, 0.33f);
                    k.L(0.52f, 0.66f, 0.62f, 0.62f, 0.68f, 0.7f); k.L(0.5f, 0.64f, 0.4f, 0.66f, 0.38f, 0.75f);
                    if (!done) break;
                    k.E(0.62f, 0.56f, 0.02f, 0.02f); k.E(0.66f, 0.46f, 0.03f, 0.03f); k.E(0.63f, 0.34f, 0.022f, 0.022f); k.E(0.67f, 0.25f, 0.016f, 0.016f);
                    k.C(0.06f, 0.92f, 0.2f, 0.88f, 0.3f, 0.93f, 0.42f, 0.9f, 0.5f, 0.94f);
                    k.Fill(blue.Lerp(Colors.White, 0.35f), 80f, false, 0.06f, 0.18f, 0.94f, 0.18f, 0.94f, 0.94f, 0.06f, 0.94f);
                    break;
                case "sea_crystal":
                    // a clam gaping on the sand, the crystal standing in it
                    k.C(0.2f, 0.62f, 0.28f, 0.78f, 0.5f, 0.84f, 0.72f, 0.78f, 0.8f, 0.62f);
                    k.L(0.2f, 0.62f, 0.3f, 0.68f, 0.4f, 0.64f, 0.5f, 0.7f, 0.6f, 0.64f, 0.7f, 0.68f, 0.8f, 0.62f);
                    k.C(0.2f, 0.6f, 0.14f, 0.36f, 0.28f, 0.2f); k.C(0.8f, 0.6f, 0.86f, 0.36f, 0.72f, 0.2f);
                    k.L(0.28f, 0.2f, 0.36f, 0.26f, 0.43f, 0.16f, 0.5f, 0.24f, 0.57f, 0.16f, 0.64f, 0.26f, 0.72f, 0.2f);
                    k.L(0.5f, 0.32f, 0.57f, 0.42f, 0.56f, 0.64f, 0.5f, 0.68f, 0.44f, 0.64f, 0.43f, 0.42f, 0.5f, 0.32f);
                    if (!done) break;
                    k.L(0.5f, 0.32f, 0.5f, 0.66f);
                    k.L(0.34f, 0.4f, 0.38f, 0.44f); k.L(0.66f, 0.4f, 0.62f, 0.44f); k.L(0.33f, 0.54f, 0.38f, 0.54f); k.L(0.67f, 0.54f, 0.62f, 0.54f);
                    k.Fill(blue.Lerp(Colors.White, 0.2f), 60f, false, 0.5f, 0.32f, 0.57f, 0.42f, 0.56f, 0.64f, 0.5f, 0.68f, 0.44f, 0.64f, 0.43f, 0.42f);
                    k.C(0.08f, 0.88f, 0.3f, 0.86f, 0.6f, 0.9f, 0.92f, 0.87f);
                    break;
                case "shack":
                    // a boat turned over on three plank walls, on stilts over the sand, a fishtail for a sign
                    k.C(0.14f, 0.42f, 0.2f, 0.24f, 0.46f, 0.16f, 0.74f, 0.22f, 0.9f, 0.42f);
                    k.L(0.14f, 0.42f, 0.9f, 0.42f);
                    k.L(0.22f, 0.42f, 0.22f, 0.7f); k.L(0.8f, 0.42f, 0.8f, 0.7f); k.L(0.12f, 0.7f, 0.88f, 0.7f);
                    k.L(0.2f, 0.7f, 0.2f, 0.84f); k.L(0.5f, 0.7f, 0.5f, 0.82f); k.L(0.8f, 0.7f, 0.8f, 0.84f);
                    if (!done) break;
                    k.L(0.17f, 0.34f, 0.87f, 0.34f); k.L(0.24f, 0.26f, 0.8f, 0.26f);
                    k.L(0.38f, 0.42f, 0.38f, 0.48f); k.C(0.38f, 0.48f, 0.34f, 0.52f, 0.37f, 0.57f, 0.31f, 0.62f, 0.38f, 0.6f, 0.45f, 0.62f, 0.39f, 0.57f, 0.42f, 0.52f, 0.38f, 0.48f);
                    k.E(0.64f, 0.54f, 0.06f, 0.06f);
                    k.L(0.5f, 0.74f, 0.64f, 0.74f); k.L(0.52f, 0.79f, 0.67f, 0.79f);
                    k.Fill(blue.Lerp(Colors.White, 0.25f), 20f, false, 0.14f, 0.42f, 0.2f, 0.24f, 0.46f, 0.16f, 0.74f, 0.22f, 0.9f, 0.42f);
                    k.C(0.04f, 0.88f, 0.24f, 0.84f, 0.5f, 0.88f, 0.76f, 0.85f, 0.96f, 0.89f);
                    break;
                case "mermaid":
                    // a mermaid from the side, swimming up, hair streaming, a star and some bubbles
                    k.E(0.6f, 0.24f, 0.075f, 0.08f);
                    k.C(0.6f, 0.16f, 0.5f, 0.16f, 0.44f, 0.28f, 0.36f, 0.32f, 0.3f, 0.42f);
                    k.C(0.54f, 0.3f, 0.48f, 0.36f, 0.44f, 0.42f);
                    k.C(0.58f, 0.32f, 0.58f, 0.44f, 0.54f, 0.54f, 0.48f, 0.66f, 0.36f, 0.74f);
                    k.C(0.5f, 0.34f, 0.46f, 0.46f, 0.42f, 0.56f, 0.38f, 0.66f, 0.33f, 0.72f);
                    k.C(0.34f, 0.73f, 0.22f, 0.7f, 0.12f, 0.76f, 0.22f, 0.8f, 0.3f, 0.79f, 0.32f, 0.88f, 0.4f, 0.92f, 0.42f, 0.82f, 0.36f, 0.74f);
                    k.C(0.57f, 0.36f, 0.66f, 0.4f, 0.74f, 0.32f);
                    if (!done) break;
                    k.L(0.62f, 0.23f, 0.625f, 0.24f); k.C(0.61f, 0.28f, 0.635f, 0.285f, 0.65f, 0.27f);
                    k.C(0.46f, 0.52f, 0.5f, 0.54f, 0.54f, 0.53f); k.C(0.44f, 0.58f, 0.47f, 0.6f, 0.51f, 0.6f); k.C(0.4f, 0.65f, 0.43f, 0.67f, 0.46f, 0.67f);
                    k.E(0.78f, 0.56f, 0.03f, 0.03f); k.E(0.83f, 0.44f, 0.02f, 0.02f); k.E(0.76f, 0.7f, 0.022f, 0.022f);
                    k.Fill(blue.Lerp(new Color(0.2f, 0.75f, 0.6f), 0.5f), 60f, false, 0.46f, 0.46f, 0.57f, 0.48f, 0.5f, 0.64f, 0.36f, 0.74f, 0.34f, 0.72f, 0.42f, 0.56f);
                    break;
                case "washed_up":
                    // somebody lying on the sand by the waves, and out in them, just going under, a fishtail
                    k.C(0.06f, 0.72f, 0.3f, 0.7f, 0.56f, 0.74f, 0.94f, 0.7f);
                    k.E(0.24f, 0.64f, 0.04f, 0.04f);
                    k.L(0.28f, 0.66f, 0.5f, 0.67f); k.L(0.5f, 0.67f, 0.62f, 0.66f); k.L(0.5f, 0.67f, 0.6f, 0.7f);
                    k.L(0.34f, 0.66f, 0.4f, 0.6f);
                    k.C(0.08f, 0.44f, 0.24f, 0.4f, 0.4f, 0.45f, 0.56f, 0.4f, 0.72f, 0.45f, 0.92f, 0.41f);
                    if (!done) break;
                    k.L(0.7f, 0.42f, 0.73f, 0.33f);
                    k.C(0.73f, 0.33f, 0.66f, 0.28f, 0.7f, 0.25f, 0.74f, 0.31f, 0.78f, 0.25f, 0.82f, 0.28f, 0.75f, 0.33f);
                    k.C(0.12f, 0.3f, 0.26f, 0.27f, 0.4f, 0.31f);
                    k.Fill(new Color(0.86f, 0.76f, 0.52f), 30f, false, 0.06f, 0.72f, 0.94f, 0.7f, 0.94f, 0.94f, 0.06f, 0.94f);
                    break;
                case "cliff":
                {
                    // a wall of rock, and somebody on it
                    k.L(0.92f, 0.88f, 0.5f, 0.88f, 0.56f, 0.62f, 0.5f, 0.4f, 0.6f, 0.14f, 0.92f, 0.14f);
                    k.L(0.1f, 0.88f, 0.5f, 0.88f);
                    k.E(0.38f, 0.36f, 0.05f, 0.05f);
                    k.L(0.39f, 0.42f, 0.42f, 0.6f);
                    k.L(0.4f, 0.45f, 0.52f, 0.34f); k.L(0.4f, 0.47f, 0.53f, 0.48f);
                    k.L(0.42f, 0.6f, 0.54f, 0.62f); k.L(0.42f, 0.6f, 0.44f, 0.72f, 0.54f, 0.74f);
                    if (!done) break;
                    k.L(0.62f, 0.3f, 0.74f, 0.34f); k.L(0.66f, 0.52f, 0.8f, 0.5f); k.L(0.6f, 0.72f, 0.72f, 0.76f);
                    k.Fill(grey, -55f, true, 0.92f, 0.88f, 0.5f, 0.88f, 0.56f, 0.62f, 0.5f, 0.4f, 0.6f, 0.14f, 0.92f, 0.14f);
                    break;
                }
                case "peak":
                    k.L(0.06f, 0.84f, 0.42f, 0.16f, 0.6f, 0.5f, 0.7f, 0.36f, 0.94f, 0.84f, 0.06f, 0.84f);
                    k.L(0.31f, 0.37f, 0.38f, 0.44f, 0.43f, 0.36f, 0.49f, 0.45f, 0.53f, 0.37f);
                    if (!done) break;
                    k.L(0.63f, 0.46f, 0.68f, 0.52f, 0.72f, 0.45f, 0.77f, 0.5f);
                    k.Fill(grey, -50f, true, 0.06f, 0.84f, 0.31f, 0.37f, 0.38f, 0.44f, 0.43f, 0.36f, 0.49f, 0.45f, 0.53f, 0.37f, 0.6f, 0.5f, 0.94f, 0.84f);
                    k.Fill(blue.Lerp(Colors.White, 0.45f), 40f, false, 0.31f, 0.37f, 0.42f, 0.16f, 0.53f, 0.37f, 0.49f, 0.45f, 0.43f, 0.36f, 0.38f, 0.44f);
                    break;
                case "flag":
                    // a pennant on a summit
                    k.L(0.08f, 0.88f, 0.34f, 0.66f, 0.5f, 0.6f, 0.68f, 0.68f, 0.92f, 0.88f);
                    k.L(0.49f, 0.6f, 0.49f, 0.12f, 0.52f, 0.12f, 0.52f, 0.6f);
                    k.L(0.52f, 0.14f, 0.84f, 0.24f, 0.52f, 0.36f);
                    if (!done) break;
                    k.L(0.38f, 0.7f, 0.44f, 0.78f); k.L(0.6f, 0.7f, 0.56f, 0.8f);
                    k.Fill(red, -40f, false, 0.52f, 0.14f, 0.84f, 0.24f, 0.52f, 0.36f);
                    break;
                case "cave":
                    // a cave's mouth in a hillside
                    k.L(0.04f, 0.84f, 0.3f, 0.3f, 0.5f, 0.18f, 0.72f, 0.3f, 0.96f, 0.84f);
                    k.Loop(0.32f, 0.84f, 0.34f, 0.6f, 0.42f, 0.5f, 0.5f, 0.47f, 0.6f, 0.52f, 0.66f, 0.62f, 0.68f, 0.84f);
                    if (!done) break;
                    foreach (float x in new[] { 0.44f, 0.5f, 0.56f }) k.L(x - 0.015f, 0.5f, x, 0.58f, x + 0.015f, 0.5f);
                    k.Fill(grey, -50f, false, 0.04f, 0.84f, 0.3f, 0.3f, 0.5f, 0.18f, 0.72f, 0.3f, 0.96f, 0.84f);
                    k.Fill(Palette.Hex("#2f3340"), 50f, true, 0.32f, 0.84f, 0.34f, 0.6f, 0.42f, 0.5f, 0.5f, 0.47f, 0.6f, 0.52f, 0.66f, 0.62f, 0.68f, 0.84f);
                    break;
                case "lantern":
                    // a lantern, glowing
                    k.C(0.42f, 0.2f, 0.44f, 0.1f, 0.56f, 0.1f, 0.58f, 0.2f);
                    k.L(0.36f, 0.24f, 0.64f, 0.24f, 0.6f, 0.3f, 0.4f, 0.3f, 0.36f, 0.24f);
                    k.L(0.4f, 0.3f, 0.38f, 0.72f, 0.62f, 0.72f, 0.6f, 0.3f);
                    k.L(0.34f, 0.72f, 0.66f, 0.72f, 0.66f, 0.8f, 0.34f, 0.8f, 0.34f, 0.72f);
                    if (!done) break;
                    k.Loop(0.5f, 0.38f, 0.56f, 0.52f, 0.5f, 0.64f, 0.44f, 0.52f);
                    for (int i = 0; i < 6; i++) { float a = Mathf.DegToRad(i * 60f + 30f); k.L(0.5f + Mathf.Cos(a) * 0.3f, 0.52f + Mathf.Sin(a) * 0.3f, 0.5f + Mathf.Cos(a) * 0.38f, 0.52f + Mathf.Sin(a) * 0.38f); }
                    k.Fill(gold, 40f, true, 0.5f, 0.38f, 0.56f, 0.52f, 0.5f, 0.64f, 0.44f, 0.52f);
                    break;
                case "pillars":
                    // two ledges and a pillar between them over the dark, and the jump across
                    k.L(0.04f, 0.4f, 0.24f, 0.4f, 0.26f, 0.94f);
                    k.L(0.4f, 0.94f, 0.41f, 0.5f, 0.57f, 0.5f, 0.56f, 0.94f);
                    k.L(0.96f, 0.44f, 0.74f, 0.44f, 0.72f, 0.94f);
                    if (!done) break;
                    k.C(0.2f, 0.36f, 0.27f, 0.12f, 0.4f, 0.12f, 0.47f, 0.46f);
                    k.C(0.53f, 0.46f, 0.6f, 0.16f, 0.72f, 0.16f, 0.8f, 0.4f);
                    k.Fill(grey, -50f, false, 0.04f, 0.4f, 0.24f, 0.4f, 0.26f, 0.94f, 0.04f, 0.94f);
                    k.Fill(grey, -50f, false, 0.41f, 0.5f, 0.57f, 0.5f, 0.56f, 0.94f, 0.4f, 0.94f);
                    k.Fill(grey, -50f, false, 0.74f, 0.44f, 0.96f, 0.44f, 0.96f, 0.94f, 0.72f, 0.94f);
                    break;
                case "hole":
                    // the mouth of a pit, and a long way down
                    k.Loop(0.14f, 0.34f, 0.5f, 0.22f, 0.86f, 0.34f, 0.5f, 0.46f);
                    k.L(0.14f, 0.34f, 0.3f, 0.9f); k.L(0.86f, 0.34f, 0.7f, 0.9f);
                    if (!done) break;
                    k.L(0.5f, 0.5f, 0.5f, 0.78f); k.L(0.43f, 0.7f, 0.5f, 0.8f, 0.57f, 0.7f);
                    foreach (float x in new[] { 0.34f, 0.66f }) k.L(x, 0.56f, x, 0.66f);
                    k.Fill(Palette.Hex("#2f3340"), 50f, true, 0.14f, 0.34f, 0.5f, 0.22f, 0.86f, 0.34f, 0.5f, 0.46f);
                    k.Fill(grey, -40f, false, 0.14f, 0.34f, 0.3f, 0.9f, 0.7f, 0.9f, 0.86f, 0.34f, 0.5f, 0.46f);
                    break;
                case "bear":
                {
                    // a polar bear looking at you: a broad head, little round ears, a black nose
                    k.Loop(0.22f, 0.5f, 0.3f, 0.3f, 0.5f, 0.24f, 0.7f, 0.3f, 0.78f, 0.5f, 0.7f, 0.72f, 0.5f, 0.8f, 0.3f, 0.72f);
                    k.E(0.3f, 0.26f, 0.08f, 0.075f, 150f, 400f); k.E(0.7f, 0.26f, 0.08f, 0.075f, 140f, 390f);
                    k.Loop(0.4f, 0.62f, 0.5f, 0.56f, 0.6f, 0.62f, 0.56f, 0.72f, 0.44f, 0.72f);
                    if (!done) break;
                    k.Dot(0.4f, 0.47f, 0.016f); k.Dot(0.6f, 0.47f, 0.016f);
                    k.Fill(Palette.Hex("#262022"), 30f, true, 0.45f, 0.6f, 0.5f, 0.57f, 0.55f, 0.6f, 0.5f, 0.64f);
                    k.L(0.5f, 0.64f, 0.5f, 0.68f);
                    k.Fill(Palette.Hex("#e6dcc4"), -40f, true, 0.22f, 0.5f, 0.3f, 0.3f, 0.5f, 0.24f, 0.7f, 0.3f, 0.78f, 0.5f, 0.7f, 0.72f, 0.5f, 0.8f, 0.3f, 0.72f);
                    break;
                }
                case "horns":
                {
                    // a goat looking at you: a long face, a beard, two horns
                    k.Loop(0.36f, 0.4f, 0.5f, 0.36f, 0.64f, 0.4f, 0.6f, 0.64f, 0.5f, 0.72f, 0.4f, 0.64f);
                    k.C(0.4f, 0.38f, 0.34f, 0.24f, 0.24f, 0.16f, 0.16f, 0.2f); k.C(0.46f, 0.36f, 0.42f, 0.2f, 0.3f, 0.1f, 0.16f, 0.2f);
                    k.C(0.6f, 0.38f, 0.66f, 0.24f, 0.76f, 0.16f, 0.84f, 0.2f); k.C(0.54f, 0.36f, 0.58f, 0.2f, 0.7f, 0.1f, 0.84f, 0.2f);
                    k.L(0.36f, 0.44f, 0.24f, 0.44f, 0.36f, 0.5f); k.L(0.64f, 0.44f, 0.76f, 0.44f, 0.64f, 0.5f);
                    if (!done) break;
                    k.Dot(0.44f, 0.48f, 0.014f); k.Dot(0.56f, 0.48f, 0.014f);
                    k.L(0.47f, 0.64f, 0.5f, 0.67f, 0.53f, 0.64f);
                    k.L(0.44f, 0.71f, 0.5f, 0.9f, 0.56f, 0.71f);
                    var horn = Palette.Hex("#3a3236");
                    k.Fill(horn, 60f, false, 0.4f, 0.38f, 0.34f, 0.24f, 0.24f, 0.16f, 0.16f, 0.2f, 0.3f, 0.1f, 0.42f, 0.2f, 0.46f, 0.36f);
                    k.Fill(horn, -60f, false, 0.6f, 0.38f, 0.66f, 0.24f, 0.76f, 0.16f, 0.84f, 0.2f, 0.7f, 0.1f, 0.58f, 0.2f, 0.54f, 0.36f);
                    k.Fill(Palette.Hex("#d6d0c0"), -40f, true, 0.36f, 0.4f, 0.5f, 0.36f, 0.64f, 0.4f, 0.6f, 0.64f, 0.5f, 0.72f, 0.4f, 0.64f);
                    break;
                }
                case "snowman":
                {
                    // three balls stacked, a carrot nose, twig arms, a pail on its head
                    k.E(0.5f, 0.78f, 0.2f, 0.16f); k.E(0.5f, 0.52f, 0.15f, 0.12f); k.E(0.5f, 0.31f, 0.11f, 0.095f);
                    k.L(0.37f, 0.5f, 0.2f, 0.4f, 0.16f, 0.34f); k.L(0.2f, 0.4f, 0.14f, 0.42f);
                    k.L(0.63f, 0.5f, 0.8f, 0.42f, 0.86f, 0.36f); k.L(0.8f, 0.42f, 0.87f, 0.45f);
                    if (!done) break;
                    k.Dot(0.46f, 0.29f, 0.013f); k.Dot(0.54f, 0.29f, 0.013f);
                    k.L(0.41f, 0.21f, 0.43f, 0.1f, 0.57f, 0.1f, 0.59f, 0.21f, 0.41f, 0.21f);
                    k.Dot(0.5f, 0.48f, 0.012f); k.Dot(0.5f, 0.55f, 0.012f);
                    k.Fill(Palette.Hex("#f08a2c"), 20f, false, 0.5f, 0.31f, 0.64f, 0.33f, 0.5f, 0.345f);
                    k.Fill(wood, 50f, false, 0.41f, 0.21f, 0.43f, 0.1f, 0.57f, 0.1f, 0.59f, 0.21f);
                    k.Fill(Palette.Hex("#c8423a"), -30f, true, 0.38f, 0.4f, 0.5f, 0.43f, 0.62f, 0.4f, 0.6f, 0.44f, 0.5f, 0.47f, 0.4f, 0.44f);
                    break;
                }
                case "snowball":
                {
                    // a big snowball and the track it rolled, someone pushing it
                    k.E(0.62f, 0.62f, 0.24f, 0.22f);
                    k.C(0.04f, 0.9f, 0.2f, 0.86f, 0.38f, 0.84f); k.C(0.06f, 0.96f, 0.24f, 0.92f, 0.42f, 0.9f);
                    k.E(0.24f, 0.44f, 0.05f, 0.05f); k.L(0.25f, 0.49f, 0.3f, 0.66f); k.L(0.27f, 0.54f, 0.4f, 0.58f);
                    k.L(0.3f, 0.66f, 0.24f, 0.84f); k.L(0.3f, 0.66f, 0.34f, 0.84f);
                    if (!done) break;
                    k.C(0.5f, 0.5f, 0.56f, 0.46f, 0.64f, 0.46f); k.C(0.7f, 0.74f, 0.76f, 0.7f, 0.8f, 0.62f);
                    k.FillE(new Color(blue, 0.5f), -40f, 0.62f, 0.62f, 0.2f, 0.18f);
                    break;
                }
                case "campfire":
                {
                    // two logs crossed under a flame, and a spark or two over it
                    k.L(0.16f, 0.86f, 0.8f, 0.68f); k.L(0.2f, 0.68f, 0.84f, 0.86f);
                    k.E(0.17f, 0.86f, 0.035f, 0.05f); k.E(0.83f, 0.86f, 0.035f, 0.05f);
                    k.C(0.5f, 0.74f, 0.32f, 0.66f, 0.34f, 0.46f, 0.46f, 0.3f, 0.46f, 0.42f, 0.54f, 0.46f, 0.56f, 0.2f, 0.68f, 0.42f, 0.66f, 0.62f, 0.5f, 0.74f);
                    if (!done) break;
                    k.C(0.5f, 0.7f, 0.42f, 0.64f, 0.44f, 0.54f, 0.5f, 0.46f, 0.56f, 0.56f, 0.58f, 0.64f, 0.5f, 0.7f);
                    k.Dot(0.36f, 0.16f, 0.014f); k.Dot(0.66f, 0.1f, 0.012f); k.Dot(0.74f, 0.24f, 0.012f);
                    k.Fill(Palette.Hex("#f78f2a"), -40f, true, 0.5f, 0.74f, 0.32f, 0.66f, 0.34f, 0.46f, 0.46f, 0.3f, 0.54f, 0.46f, 0.56f, 0.2f, 0.68f, 0.42f, 0.66f, 0.62f);
                    k.Fill(wood, 50f, false, 0.16f, 0.82f, 0.8f, 0.64f, 0.84f, 0.72f, 0.2f, 0.9f);
                    break;
                }
                case "cook_pan":
                    // a pan on its long handle over a few flames, and it steams
                    k.L(0.08f, 0.5f, 0.5f, 0.5f, 0.46f, 0.64f, 0.14f, 0.64f, 0.08f, 0.5f); k.L(0.5f, 0.53f, 0.92f, 0.42f); k.L(0.5f, 0.57f, 0.93f, 0.46f); k.L(0.92f, 0.42f, 0.93f, 0.46f);
                    foreach (float x in new[] { 0.18f, 0.3f, 0.42f }) k.C(x, 0.92f, x - 0.06f, 0.84f, x + 0.01f, 0.7f, x + 0.05f, 0.82f, x, 0.92f);
                    if (!done) break;
                    k.E(0.2f, 0.47f, 0.045f, 0.035f); k.E(0.31f, 0.46f, 0.05f, 0.04f); k.E(0.41f, 0.47f, 0.04f, 0.035f);
                    foreach (float x in new[] { 0.2f, 0.31f, 0.42f }) k.C(x, 0.38f, x - 0.05f, 0.3f, x + 0.05f, 0.2f, x, 0.1f);
                    k.Fill(grey, -40f, false, 0.08f, 0.5f, 0.5f, 0.5f, 0.46f, 0.64f, 0.14f, 0.64f);
                    foreach (float x in new[] { 0.18f, 0.3f, 0.42f }) k.FillE(Palette.Hex("#f78f2a"), 40f, x, 0.83f, 0.045f, 0.09f);
                    k.FillE(Palette.Hex("#e8892e"), 40f, 0.31f, 0.46f, 0.05f, 0.04f);
                    break;
                case "scaffold":
                    // poles and planks round a stump of wall
                    foreach (float x in new[] { 0.14f, 0.5f, 0.86f }) k.L(x, 0.06f, x, 0.94f);
                    foreach (float y in new[] { 0.3f, 0.6f }) { k.L(0.06f, y, 0.94f, y); k.L(0.06f, y + 0.04f, 0.94f, y + 0.04f); }
                    k.L(0.14f, 0.6f, 0.5f, 0.3f); k.L(0.04f, 0.94f, 0.96f, 0.94f);
                    if (!done) break;
                    k.L(0.26f, 0.94f, 0.26f, 0.68f, 0.76f, 0.68f, 0.76f, 0.94f); k.L(0.26f, 0.81f, 0.76f, 0.81f); k.L(0.42f, 0.81f, 0.42f, 0.68f); k.L(0.6f, 0.94f, 0.6f, 0.81f);
                    k.Fill(grey, -40f, false, 0.26f, 0.94f, 0.26f, 0.68f, 0.76f, 0.68f, 0.76f, 0.94f);
                    k.Fill(wood, 20f, false, 0.06f, 0.6f, 0.94f, 0.6f, 0.94f, 0.64f, 0.06f, 0.64f);
                    break;
                case "coins_pot":
                    // a pot with coins falling in
                    k.E(0.5f, 0.5f, 0.3f, 0.07f); k.C(0.2f, 0.5f, 0.12f, 0.66f, 0.2f, 0.86f, 0.36f, 0.92f, 0.64f, 0.92f, 0.8f, 0.86f, 0.88f, 0.66f, 0.8f, 0.5f);
                    if (!done) break;
                    foreach (var (x, y) in new[] { (0.42f, 0.34f), (0.6f, 0.24f), (0.46f, 0.1f) }) { k.E(x, y, 0.07f, 0.055f); k.FillE(Palette.Hex("#f2c040"), 40f, x, y, 0.07f, 0.055f); }
                    k.Fill(wood, -40f, true, 0.2f, 0.52f, 0.12f, 0.66f, 0.2f, 0.86f, 0.36f, 0.92f, 0.64f, 0.92f, 0.8f, 0.86f, 0.88f, 0.66f, 0.8f, 0.52f);
                    break;
                case "clock_tower":
                    // a tower with a dial, a roof and a railing round it
                    k.L(0.34f, 0.95f, 0.36f, 0.3f); k.L(0.66f, 0.95f, 0.64f, 0.3f); k.L(0.3f, 0.3f, 0.5f, 0.05f, 0.7f, 0.3f, 0.3f, 0.3f); k.L(0.24f, 0.62f, 0.76f, 0.62f); k.L(0.2f, 0.95f, 0.8f, 0.95f);
                    k.E(0.5f, 0.44f, 0.1f, 0.1f);
                    if (!done) break;
                    k.L(0.45f, 0.4f, 0.5f, 0.44f, 0.55f, 0.38f);
                    foreach (float x in new[] { 0.24f, 0.37f, 0.5f, 0.63f, 0.76f }) k.L(x, 0.62f, x, 0.55f);
                    k.L(0.24f, 0.55f, 0.76f, 0.55f); k.L(0.44f, 0.95f, 0.44f, 0.8f, 0.5f, 0.75f, 0.56f, 0.8f, 0.56f, 0.95f);
                    k.Fill(red, 50f, false, 0.3f, 0.3f, 0.5f, 0.05f, 0.7f, 0.3f); k.FillE(Palette.Hex("#f2c763"), 40f, 0.5f, 0.44f, 0.1f, 0.1f);
                    k.Fill(grey, -40f, false, 0.34f, 0.95f, 0.35f, 0.62f, 0.65f, 0.62f, 0.66f, 0.95f);
                    break;
                case "town_wall":
                    // a gate between two towers, merlons to either side
                    foreach (float x in new[] { 0.3f, 0.7f }) { k.L(x - 0.09f, 0.94f, x - 0.09f, 0.4f); k.L(x + 0.09f, 0.94f, x + 0.09f, 0.4f); k.L(x - 0.13f, 0.4f, x, 0.1f, x + 0.13f, 0.4f, x - 0.13f, 0.4f); }
                    k.C(0.4f, 0.94f, 0.4f, 0.74f, 0.44f, 0.68f, 0.5f, 0.66f, 0.56f, 0.68f, 0.6f, 0.74f, 0.6f, 0.94f); k.L(0.02f, 0.94f, 0.98f, 0.94f); k.L(0.39f, 0.5f, 0.61f, 0.5f);
                    if (!done) break;
                    foreach (float x in new[] { 0.02f, 0.79f }) k.L(x, 0.62f, x, 0.54f, x + 0.06f, 0.54f, x + 0.06f, 0.6f, x + 0.12f, 0.6f, x + 0.12f, 0.54f, x + 0.18f, 0.54f, x + 0.18f, 0.62f);
                    k.L(0.3f, 0.6f, 0.3f, 0.68f); k.L(0.7f, 0.6f, 0.7f, 0.68f);
                    foreach (float x in new[] { 0.3f, 0.7f }) k.Fill(red, 50f, false, x - 0.13f, 0.4f, x, 0.1f, x + 0.13f, 0.4f);
                    k.Fill(Palette.Hex("#d3b27e"), -40f, false, 0.21f, 0.94f, 0.21f, 0.4f, 0.39f, 0.4f, 0.39f, 0.94f); k.Fill(Palette.Hex("#d3b27e"), -40f, false, 0.61f, 0.94f, 0.61f, 0.4f, 0.79f, 0.4f, 0.79f, 0.94f);
                    break;
                case "hot_spring":
                    // a pool between boulders, a head in it, steam
                    k.E(0.5f, 0.74f, 0.4f, 0.14f); k.C(0.08f, 0.72f, 0.02f, 0.6f, 0.12f, 0.52f, 0.2f, 0.62f); k.C(0.8f, 0.62f, 0.88f, 0.5f, 0.98f, 0.6f, 0.92f, 0.74f);
                    k.E(0.44f, 0.56f, 0.08f, 0.09f); k.C(0.34f, 0.72f, 0.38f, 0.65f, 0.5f, 0.65f, 0.55f, 0.72f);
                    if (!done) break;
                    foreach (float x in new[] { 0.24f, 0.62f, 0.76f }) k.C(x, 0.48f, x - 0.06f, 0.38f, x + 0.06f, 0.26f, x, 0.12f);
                    k.Dot(0.41f, 0.56f, 0.01f); k.Dot(0.47f, 0.56f, 0.01f); k.C(0.41f, 0.6f, 0.44f, 0.62f, 0.47f, 0.6f);
                    k.FillE(blue, 20f, 0.5f, 0.76f, 0.38f, 0.11f);
                    break;
                case "fireworks":
                {
                    // two bursts over a row of roofs
                    k.L(0.02f, 0.94f, 0.14f, 0.82f, 0.26f, 0.94f, 0.4f, 0.8f, 0.54f, 0.94f, 0.68f, 0.84f, 0.8f, 0.94f, 0.98f, 0.94f);
                    foreach (var (x, y, r, n) in new[] { (0.36f, 0.34f, 0.26f, 11), (0.76f, 0.5f, 0.16f, 8) })
                        for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n + 0.2f, c = Mathf.Cos(a), s = Mathf.Sin(a); k.L(x + c * r * 0.35f, y + s * r * 0.35f, x + c * r * 0.8f, y + s * r * 0.8f); }
                    if (!done) break;
                    foreach (var (x, y, r, n, c0) in new[] { (0.36f, 0.34f, 0.26f, 11, red), (0.76f, 0.5f, 0.16f, 8, Palette.Hex("#f2b640")) })
                        for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n + 0.2f; k.FillE(c0, 40f, x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, 0.025f, 0.025f); }
                    break;
                }
                case "bowl":
                    // a bowl of something hot, a spoon standing in it
                    k.E(0.5f, 0.5f, 0.34f, 0.09f); k.C(0.16f, 0.5f, 0.2f, 0.74f, 0.36f, 0.86f, 0.5f, 0.87f, 0.64f, 0.86f, 0.8f, 0.74f, 0.84f, 0.5f);
                    k.L(0.38f, 0.87f, 0.36f, 0.93f, 0.64f, 0.93f, 0.62f, 0.87f); k.L(0.6f, 0.5f, 0.82f, 0.16f); k.L(0.64f, 0.5f, 0.86f, 0.18f);
                    if (!done) break;
                    k.C(0.3f, 0.36f, 0.24f, 0.28f, 0.36f, 0.2f, 0.3f, 0.1f); k.C(0.46f, 0.34f, 0.4f, 0.26f, 0.52f, 0.18f, 0.46f, 0.08f);
                    k.FillE(Palette.Hex("#e8892e"), -40f, 0.5f, 0.5f, 0.32f, 0.08f);
                    k.Fill(wood, 40f, true, 0.16f, 0.54f, 0.2f, 0.74f, 0.36f, 0.86f, 0.5f, 0.87f, 0.64f, 0.86f, 0.8f, 0.74f, 0.84f, 0.54f, 0.5f, 0.6f);
                    break;
                case "candle":
                    // a candle in its dish, burning
                    k.L(0.4f, 0.38f, 0.4f, 0.76f); k.L(0.6f, 0.38f, 0.6f, 0.76f); k.E(0.5f, 0.38f, 0.1f, 0.035f); k.L(0.5f, 0.38f, 0.5f, 0.31f);
                    k.C(0.5f, 0.31f, 0.42f, 0.25f, 0.5f, 0.08f, 0.58f, 0.25f, 0.5f, 0.31f);
                    k.L(0.2f, 0.76f, 0.8f, 0.76f, 0.7f, 0.88f, 0.3f, 0.88f, 0.2f, 0.76f); k.E(0.85f, 0.79f, 0.06f, 0.06f);
                    if (!done) break;
                    k.Fill(Palette.Hex("#f2b640"), 60f, true, 0.5f, 0.31f, 0.42f, 0.25f, 0.5f, 0.08f, 0.58f, 0.25f);
                    k.Fill(grey, 40f, false, 0.2f, 0.76f, 0.8f, 0.76f, 0.7f, 0.88f, 0.3f, 0.88f);
                    break;
                case "letter":
                    // a folded letter with a seal
                    k.L(0.08f, 0.26f, 0.92f, 0.26f, 0.92f, 0.8f, 0.08f, 0.8f, 0.08f, 0.26f); k.L(0.08f, 0.26f, 0.5f, 0.58f, 0.92f, 0.26f);
                    k.L(0.08f, 0.8f, 0.4f, 0.5f); k.L(0.92f, 0.8f, 0.6f, 0.5f); k.E(0.5f, 0.58f, 0.09f, 0.09f);
                    if (!done) break;
                    k.FillE(red, 40f, 0.5f, 0.58f, 0.09f, 0.09f);
                    break;
                case "drawers":
                    // a chest of drawers, one of them open
                    k.L(0.16f, 0.16f, 0.84f, 0.16f, 0.84f, 0.84f, 0.16f, 0.84f, 0.16f, 0.16f); k.L(0.1f, 0.16f, 0.9f, 0.16f, 0.9f, 0.1f, 0.1f, 0.1f, 0.1f, 0.16f);
                    k.L(0.16f, 0.38f, 0.84f, 0.38f); k.L(0.08f, 0.42f, 0.92f, 0.42f, 0.92f, 0.62f, 0.08f, 0.62f, 0.08f, 0.42f);
                    k.E(0.5f, 0.27f, 0.03f, 0.03f); k.E(0.5f, 0.52f, 0.035f, 0.035f); k.E(0.5f, 0.73f, 0.03f, 0.03f); k.L(0.22f, 0.84f, 0.22f, 0.92f); k.L(0.78f, 0.84f, 0.78f, 0.92f);
                    if (!done) break;
                    k.Fill(wood, 50f, false, 0.08f, 0.42f, 0.92f, 0.42f, 0.92f, 0.62f, 0.08f, 0.62f);
                    break;
                case "feast":
                {
                    // a board with a fish, a pumpkin and an apple on it
                    k.L(0.04f, 0.74f, 0.96f, 0.74f, 0.96f, 0.82f, 0.04f, 0.82f, 0.04f, 0.74f);
                    k.C(0.42f, 0.62f, 0.54f, 0.48f, 0.7f, 0.5f, 0.82f, 0.6f, 0.68f, 0.72f, 0.54f, 0.72f, 0.42f, 0.62f); k.L(0.81f, 0.6f, 0.94f, 0.5f, 0.92f, 0.7f, 0.81f, 0.61f);
                    k.E(0.24f, 0.56f, 0.17f, 0.17f); k.E(0.24f, 0.56f, 0.07f, 0.17f); k.L(0.24f, 0.39f, 0.27f, 0.29f);
                    k.E(0.56f, 0.38f, 0.08f, 0.08f); k.L(0.56f, 0.3f, 0.59f, 0.22f);
                    if (!done) break;
                    k.Dot(0.51f, 0.58f, 0.014f);
                    k.FillE(Palette.Hex("#f08c2e"), -40f, 0.24f, 0.56f, 0.17f, 0.17f); k.FillE(red, 40f, 0.56f, 0.38f, 0.08f, 0.08f);
                    k.Fill(blue, 40f, true, 0.42f, 0.62f, 0.54f, 0.48f, 0.7f, 0.5f, 0.82f, 0.6f, 0.68f, 0.72f, 0.54f, 0.72f);
                    k.Fill(wood, -40f, false, 0.04f, 0.74f, 0.96f, 0.74f, 0.96f, 0.82f, 0.04f, 0.82f);
                    break;
                }
                case "herbs":
                {
                    // a bunch of herbs tied with string
                    var tips = new[] { (0.16f, 0.24f), (0.34f, 0.12f), (0.52f, 0.08f), (0.7f, 0.14f), (0.86f, 0.28f) };
                    foreach (var (x, y) in tips) { k.C(0.5f, 0.66f, 0.5f + (x - 0.5f) * 0.5f, 0.44f, x, y); k.L(0.5f, 0.66f, 0.5f - (x - 0.5f) * 0.4f, 0.94f); }
                    k.E(0.5f, 0.66f, 0.07f, 0.035f);
                    if (!done) break;
                    foreach (var (x, y) in tips)
                        for (int i = 0; i < 3; i++)
                        {
                            float u = 0.35f + 0.24f * i, cx = Mathf.Lerp(0.5f + (x - 0.5f) * 0.4f, x, u), cy = Mathf.Lerp(0.5f, y, u);
                            foreach (int s in new[] { -1, 1 }) { k.E(cx + s * 0.04f, cy, 0.03f, 0.018f); k.FillE(Palette.Hex("#5f9a4b"), 40f * s, cx + s * 0.04f, cy, 0.03f, 0.018f); }
                        }
                    k.C(0.44f, 0.67f, 0.3f, 0.6f, 0.3f, 0.74f, 0.44f, 0.68f); k.C(0.56f, 0.67f, 0.7f, 0.6f, 0.7f, 0.74f, 0.56f, 0.68f);
                    foreach (var (x, y) in tips) k.FillE(Palette.Hex("#8a6fd0"), 40f, x, y, 0.035f, 0.035f);
                    break;
                }
                case "paraglider":
                    // the glider seen from below: a sail on its poles, ragged behind, the triangle under it and somebody
                    // hanging on its bar
                    k.L(0.08f, 0.42f, 0.5f, 0.12f, 0.92f, 0.42f);
                    k.L(0.08f, 0.42f, 0.2f, 0.4f, 0.3f, 0.37f, 0.4f, 0.34f, 0.5f, 0.32f, 0.6f, 0.34f, 0.7f, 0.37f, 0.8f, 0.4f, 0.92f, 0.42f);
                    k.L(0.5f, 0.12f, 0.5f, 0.32f);
                    k.L(0.5f, 0.24f, 0.38f, 0.62f, 0.62f, 0.62f, 0.5f, 0.24f);
                    k.E(0.5f, 0.6f, 0.04f, 0.04f);
                    k.L(0.5f, 0.64f, 0.5f, 0.78f); k.L(0.5f, 0.78f, 0.46f, 0.9f); k.L(0.5f, 0.78f, 0.54f, 0.9f);
                    if (!done) break;
                    k.L(0.47f, 0.66f, 0.4f, 0.62f); k.L(0.53f, 0.66f, 0.6f, 0.62f);
                    // its tatters
                    foreach (var (x, y) in new[] { (0.2f, 0.4f), (0.3f, 0.37f), (0.4f, 0.34f), (0.6f, 0.34f), (0.7f, 0.37f), (0.8f, 0.4f) }) k.L(x, y, x + 0.01f, y + 0.045f);
                    k.Fill(Palette.Hex("#efe3c8").Darkened(0.12f), -40f, false, 0.08f, 0.42f, 0.5f, 0.12f, 0.92f, 0.42f, 0.5f, 0.32f);
                    k.Fill(red, 40f, false, 0.2f, 0.34f, 0.5f, 0.12f, 0.8f, 0.34f, 0.72f, 0.33f, 0.5f, 0.17f, 0.28f, 0.33f);
                    break;
                case "far_glide":
                    // a little glider far over the hills, the way it came dotted behind it
                    k.L(0.04f, 0.9f, 0.2f, 0.7f, 0.34f, 0.82f, 0.5f, 0.66f, 0.66f, 0.8f, 0.8f, 0.72f, 0.96f, 0.9f);
                    k.L(0.66f, 0.24f, 0.82f, 0.1f, 0.96f, 0.24f, 0.82f, 0.2f, 0.66f, 0.24f);
                    k.L(0.82f, 0.18f, 0.79f, 0.32f, 0.85f, 0.32f, 0.82f, 0.18f);
                    if (!done) break;
                    for (int i = 0; i < 7; i++) { float t = i / 7f, x = 0.08f + t * 0.56f, y = 0.18f + 0.36f * (1f - t) * (1f - t) + 0.06f * t; k.Dot(x, y, 0.012f); }
                    k.Fill(blue, -40f, false, 0.66f, 0.24f, 0.82f, 0.1f, 0.96f, 0.24f, 0.82f, 0.2f);
                    k.Fill(Palette.Hex("#6fae4f"), 50f, false, 0.04f, 0.9f, 0.2f, 0.7f, 0.34f, 0.82f, 0.5f, 0.66f, 0.66f, 0.8f, 0.8f, 0.72f, 0.96f, 0.9f);
                    break;
                case "thermal":
                    // warm air curling up off a fire, and a glider circling high in it
                    k.L(0.32f, 0.92f, 0.68f, 0.84f); k.L(0.34f, 0.84f, 0.7f, 0.92f);
                    k.C(0.5f, 0.86f, 0.42f, 0.8f, 0.46f, 0.72f, 0.5f, 0.66f, 0.55f, 0.74f, 0.58f, 0.8f, 0.5f, 0.86f);
                    k.C(0.5f, 0.6f, 0.38f, 0.52f, 0.62f, 0.44f, 0.4f, 0.36f, 0.56f, 0.3f);
                    k.L(0.32f, 0.2f, 0.48f, 0.06f, 0.66f, 0.18f, 0.48f, 0.15f, 0.32f, 0.2f);
                    k.L(0.48f, 0.14f, 0.45f, 0.27f, 0.52f, 0.27f, 0.48f, 0.14f);
                    if (!done) break;
                    k.C(0.62f, 0.62f, 0.7f, 0.54f, 0.62f, 0.46f, 0.7f, 0.38f);
                    k.C(0.36f, 0.64f, 0.28f, 0.56f, 0.34f, 0.48f);
                    k.Fill(Palette.Hex("#f78f2a"), -40f, true, 0.5f, 0.86f, 0.42f, 0.8f, 0.46f, 0.72f, 0.5f, 0.66f, 0.55f, 0.74f, 0.58f, 0.8f);
                    k.Fill(gold, 40f, false, 0.32f, 0.2f, 0.48f, 0.06f, 0.66f, 0.18f, 0.48f, 0.15f);
                    break;
                case "guitar":
                {
                    // a guitar on the slant, its neck up to the right, a note floating off it
                    k.E(0.35f, 0.67f, 0.17f, 0.15f); k.E(0.52f, 0.5f, 0.12f, 0.11f);
                    k.L(0.6f, 0.44f, 0.8f, 0.22f); k.L(0.64f, 0.48f, 0.84f, 0.26f);
                    k.L(0.8f, 0.22f, 0.86f, 0.12f, 0.92f, 0.18f, 0.84f, 0.26f);
                    if (!done) break;
                    k.E(0.45f, 0.58f, 0.045f, 0.045f);
                    k.L(0.28f, 0.75f, 0.86f, 0.18f);
                    k.L(0.17f, 0.3f, 0.17f, 0.1f, 0.25f, 0.13f); k.Dot(0.15f, 0.3f, 0.025f);
                    k.FillE(wood, 50f, 0.35f, 0.67f, 0.17f, 0.15f); k.FillE(wood, 50f, 0.52f, 0.5f, 0.12f, 0.11f);
                    break;
                }
                case "dolphin":
                {
                    // a dolphin leaping out of the waves in an arc, drops flying off it
                    k.C(0.2f, 0.66f, 0.3f, 0.4f, 0.48f, 0.26f, 0.66f, 0.27f, 0.78f, 0.35f, 0.84f, 0.41f);
                    k.C(0.84f, 0.41f, 0.78f, 0.43f, 0.7f, 0.41f, 0.58f, 0.38f, 0.44f, 0.42f, 0.32f, 0.54f, 0.27f, 0.68f);
                    k.C(0.5f, 0.27f, 0.47f, 0.17f, 0.42f, 0.12f); k.C(0.42f, 0.12f, 0.52f, 0.16f, 0.6f, 0.26f);
                    k.L(0.2f, 0.66f, 0.12f, 0.7f, 0.24f, 0.72f, 0.27f, 0.68f);
                    k.C(0.04f, 0.82f, 0.14f, 0.76f, 0.24f, 0.82f, 0.34f, 0.76f, 0.44f, 0.82f, 0.54f, 0.76f, 0.64f, 0.82f, 0.74f, 0.76f, 0.84f, 0.82f, 0.94f, 0.76f);
                    if (!done) break;
                    k.Dot(0.72f, 0.33f, 0.013f);
                    k.Dot(0.16f, 0.56f, 0.012f); k.Dot(0.1f, 0.62f, 0.01f); k.Dot(0.86f, 0.62f, 0.012f); k.Dot(0.9f, 0.55f, 0.01f);
                    k.Fill(Palette.Hex("#6f8ea8"), -40f, true, 0.2f, 0.66f, 0.3f, 0.4f, 0.48f, 0.26f, 0.66f, 0.27f, 0.78f, 0.35f, 0.84f, 0.41f, 0.7f, 0.41f, 0.58f, 0.38f, 0.44f, 0.42f, 0.32f, 0.54f, 0.27f, 0.68f);
                    k.Fill(blue, 30f, false, 0.04f, 0.82f, 0.24f, 0.78f, 0.44f, 0.82f, 0.64f, 0.78f, 0.94f, 0.8f, 0.94f, 0.9f, 0.04f, 0.9f);
                    break;
                }
                case "rowboat":
                case "boat_fish":
                case "boat_song":
                {
                    // a rowboat from the side on the waves, an oar dipping; with a rod and a fish, or adrift with a tune
                    float[] hull = { 0.16f, 0.52f, 0.3f, 0.57f, 0.5f, 0.58f, 0.7f, 0.57f, 0.84f, 0.5f, 0.8f, 0.6f, 0.68f, 0.7f, 0.5f, 0.72f, 0.32f, 0.7f, 0.2f, 0.62f, 0.16f, 0.52f };
                    k.L(hull);
                    k.L(0.2f, 0.6f, 0.5f, 0.64f, 0.8f, 0.6f);
                    k.C(0.04f, 0.72f, 0.14f, 0.68f, 0.24f, 0.72f, 0.34f, 0.68f, 0.44f, 0.72f, 0.54f, 0.68f, 0.64f, 0.72f, 0.74f, 0.68f, 0.84f, 0.72f, 0.94f, 0.68f);
                    bool adrift = doodle == "boat_song";
                    // the oar: out over the side and into the water, or shipped along the boat
                    if (adrift) k.L(0.28f, 0.52f, 0.74f, 0.5f);
                    else { k.L(0.5f, 0.5f, 0.28f, 0.8f); k.L(0.28f, 0.8f, 0.24f, 0.87f, 0.2f, 0.85f, 0.25f, 0.78f); }
                    if (doodle == "boat_fish")
                    {
                        k.L(0.6f, 0.54f, 0.9f, 0.18f);
                        k.C(0.9f, 0.18f, 0.93f, 0.45f, 0.92f, 0.66f);
                    }
                    if (!done) break;
                    k.L(0.3f, 0.57f, 0.32f, 0.7f); k.L(0.68f, 0.57f, 0.66f, 0.7f);
                    if (doodle == "boat_fish")
                    {
                        k.Loop(0.84f, 0.84f, 0.9f, 0.8f, 0.96f, 0.84f, 0.9f, 0.88f);
                        k.L(0.84f, 0.84f, 0.8f, 0.8f, 0.8f, 0.88f, 0.84f, 0.84f);
                    }
                    else if (adrift)
                    {
                        k.L(0.4f, 0.36f, 0.4f, 0.16f, 0.48f, 0.19f); k.Dot(0.38f, 0.36f, 0.025f);
                        k.L(0.58f, 0.3f, 0.58f, 0.12f, 0.66f, 0.15f); k.Dot(0.56f, 0.3f, 0.025f);
                        k.E(0.84f, 0.2f, 0.07f, 0.07f, 70f, 290f);
                    }
                    else k.C(0.2f, 0.9f, 0.26f, 0.93f, 0.32f, 0.9f);
                    k.Fill(Palette.Hex("#3f7f8c"), -40f, false, 0.16f, 0.52f, 0.3f, 0.57f, 0.5f, 0.58f, 0.7f, 0.57f, 0.84f, 0.5f, 0.8f, 0.6f, 0.5f, 0.64f, 0.2f, 0.6f);
                    k.Fill(wood, 40f, false, 0.2f, 0.6f, 0.5f, 0.64f, 0.8f, 0.6f, 0.68f, 0.7f, 0.5f, 0.72f, 0.32f, 0.7f);
                    k.Fill(blue, 30f, false, 0.04f, 0.72f, 0.24f, 0.72f, 0.44f, 0.72f, 0.64f, 0.72f, 0.94f, 0.7f, 0.94f, 0.82f, 0.04f, 0.82f);
                    break;
                }
                case "pickaxe":
                    // her pickaxe, a rune on it, and the sparks it strikes
                    k.L(0.2f, 0.88f, 0.62f, 0.3f); k.L(0.26f, 0.92f, 0.68f, 0.35f); k.L(0.2f, 0.88f, 0.26f, 0.92f);
                    k.C(0.28f, 0.16f, 0.5f, 0.16f, 0.68f, 0.28f, 0.82f, 0.46f, 0.88f, 0.68f); k.C(0.28f, 0.16f, 0.48f, 0.24f, 0.62f, 0.36f, 0.76f, 0.52f, 0.88f, 0.68f);
                    if (!done) break;
                    k.L(0.56f, 0.24f, 0.68f, 0.2f, 0.76f, 0.3f, 0.7f, 0.38f);
                    k.L(0.31f, 0.74f, 0.37f, 0.78f); k.L(0.35f, 0.68f, 0.41f, 0.72f);
                    k.L(0.12f, 0.2f, 0.2f, 0.19f); k.L(0.15f, 0.08f, 0.21f, 0.13f); k.L(0.14f, 0.32f, 0.21f, 0.27f);
                    k.Fill(Palette.Hex("#a9b4bf"), -40f, true, 0.28f, 0.16f, 0.5f, 0.16f, 0.68f, 0.28f, 0.82f, 0.46f, 0.88f, 0.68f, 0.76f, 0.52f, 0.62f, 0.36f, 0.48f, 0.24f);
                    k.Fill(Palette.Hex("#a8713c"), 35f, false, 0.2f, 0.88f, 0.62f, 0.3f, 0.68f, 0.35f, 0.26f, 0.92f);
                    break;
                case "gem":
                    // a crystal in the broken rock
                    k.L(0.06f, 0.5f, 0.18f, 0.34f, 0.3f, 0.4f, 0.36f, 0.58f, 0.3f, 0.76f, 0.4f, 0.88f, 0.62f, 0.9f, 0.72f, 0.74f, 0.68f, 0.56f, 0.76f, 0.38f, 0.92f, 0.42f);
                    k.L(0.42f, 0.8f, 0.38f, 0.42f, 0.5f, 0.2f, 0.62f, 0.4f, 0.6f, 0.8f);
                    if (!done) break;
                    k.L(0.38f, 0.42f, 0.5f, 0.48f, 0.62f, 0.4f); k.L(0.5f, 0.2f, 0.5f, 0.82f);
                    k.L(0.08f, 0.7f, 0.2f, 0.66f, 0.24f, 0.82f); k.L(0.8f, 0.62f, 0.9f, 0.7f, 0.84f, 0.84f);
                    k.L(0.32f, 0.16f, 0.26f, 0.08f); k.L(0.5f, 0.1f, 0.5f, 0.02f); k.L(0.68f, 0.16f, 0.75f, 0.08f);
                    k.Fill(Palette.Hex("#9a5fd0"), -40f, false, 0.42f, 0.8f, 0.38f, 0.42f, 0.5f, 0.2f, 0.62f, 0.4f, 0.6f, 0.8f);
                    k.Fill(Palette.Hex("#8a7a70"), 30f, false, 0.06f, 0.5f, 0.18f, 0.34f, 0.3f, 0.4f, 0.36f, 0.58f, 0.3f, 0.76f, 0.4f, 0.88f, 0.08f, 0.9f);
                    k.Fill(Palette.Hex("#8a7a70"), 30f, false, 0.92f, 0.42f, 0.76f, 0.38f, 0.68f, 0.56f, 0.72f, 0.74f, 0.62f, 0.9f, 0.92f, 0.9f);
                    break;
                case "ember":
                    // blocks of dark stone, the fire of the deep in their cracks
                    k.L(0.1f, 0.16f, 0.9f, 0.16f, 0.9f, 0.9f, 0.1f, 0.9f, 0.1f, 0.16f);
                    k.L(0.1f, 0.52f, 0.9f, 0.52f); k.L(0.48f, 0.16f, 0.48f, 0.52f); k.L(0.32f, 0.52f, 0.32f, 0.9f); k.L(0.68f, 0.52f, 0.68f, 0.9f);
                    if (!done) break;
                    k.L(0.16f, 0.24f, 0.24f, 0.32f, 0.22f, 0.4f, 0.36f, 0.46f); k.L(0.58f, 0.22f, 0.66f, 0.34f, 0.76f, 0.34f, 0.84f, 0.46f); k.L(0.42f, 0.58f, 0.48f, 0.7f, 0.44f, 0.76f, 0.56f, 0.86f);
                    k.Fill(Palette.Hex("#5a4d5c"), -40f, false, 0.1f, 0.16f, 0.9f, 0.16f, 0.9f, 0.9f, 0.1f, 0.9f);
                    foreach (var f in new[] { new[] { 0.16f, 0.22f, 0.27f, 0.32f, 0.25f, 0.39f, 0.37f, 0.45f, 0.33f, 0.48f, 0.19f, 0.41f, 0.21f, 0.33f }, new[] { 0.58f, 0.2f, 0.68f, 0.32f, 0.78f, 0.32f, 0.86f, 0.46f, 0.74f, 0.37f, 0.64f, 0.36f }, new[] { 0.42f, 0.56f, 0.51f, 0.7f, 0.47f, 0.76f, 0.58f, 0.86f, 0.41f, 0.77f, 0.45f, 0.7f } }) k.Fill(Palette.Hex("#ff7a2a"), 60f, false, f);
                    break;
                case "gems":
                    // a chest that does not shut any more
                    k.L(0.14f, 0.54f, 0.14f, 0.88f, 0.86f, 0.88f, 0.86f, 0.54f, 0.14f, 0.54f);
                    k.C(0.14f, 0.36f, 0.14f, 0.2f, 0.28f, 0.1f, 0.72f, 0.1f, 0.86f, 0.2f, 0.86f, 0.36f);
                    k.L(0.2f, 0.54f, 0.3f, 0.4f, 0.4f, 0.54f); k.L(0.36f, 0.48f, 0.42f, 0.34f, 0.56f, 0.34f, 0.62f, 0.48f); k.L(0.58f, 0.54f, 0.7f, 0.38f, 0.8f, 0.54f);
                    if (!done) break;
                    k.L(0.14f, 0.36f, 0.24f, 0.48f); k.L(0.86f, 0.36f, 0.78f, 0.5f);
                    k.L(0.14f, 0.66f, 0.86f, 0.66f); k.E(0.5f, 0.68f, 0.05f, 0.06f); k.L(0.24f, 0.54f, 0.24f, 0.88f); k.L(0.76f, 0.54f, 0.76f, 0.88f);
                    k.L(0.42f, 0.34f, 0.49f, 0.44f, 0.56f, 0.34f); k.L(0.3f, 0.4f, 0.3f, 0.54f); k.L(0.7f, 0.4f, 0.7f, 0.54f);
                    k.Fill(Palette.Hex("#a8713c"), -40f, false, 0.14f, 0.54f, 0.86f, 0.54f, 0.86f, 0.88f, 0.14f, 0.88f);
                    k.Fill(Palette.Hex("#e0263c"), 40f, false, 0.2f, 0.54f, 0.3f, 0.4f, 0.4f, 0.54f); k.Fill(Palette.Hex("#7cc7e6"), -40f, false, 0.38f, 0.5f, 0.42f, 0.34f, 0.56f, 0.34f, 0.6f, 0.5f); k.Fill(Palette.Hex("#23a566"), 40f, false, 0.58f, 0.54f, 0.7f, 0.38f, 0.8f, 0.54f);
                    break;
                default:   // a star
                {
                    var pts = new List<float>();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.DegToRad(-90f + 36f * i), r = i % 2 == 0 ? 0.38f : 0.16f;
                        pts.Add(0.5f + Mathf.Cos(a) * r); pts.Add(0.52f + Mathf.Sin(a) * r);
                    }
                    var closed = new List<float>(pts) { pts[0], pts[1] };
                    k.L(closed.ToArray());
                    k.Fill(gold, -40f, false, pts.ToArray());
                    break;
                }
            }
        }

        /// <summary>The drawing for a journal entry (a fish, an animal, a dog, a creature of the sea or a sunken place, something to sell, a trader, a deed, a rune).</summary>
        public static void Entry(Pencil pen, JournalEntry e, Rect2 box, int seed)
        {
            switch (e.Kind)
            {
                case JournalBook.Fish: if (FishKinds.All.Get(e.Id) is FishSpecies sp) Fish(pen, sp, box, seed); break;
                case JournalBook.Animal: Animal(pen, e.Id, box, seed); break;
                case JournalBook.Dog: { var (look, pup) = DogLook(e.Look); Dog(pen, look, pup, box, seed); break; }
                case JournalBook.Sea: case JournalFeature.Place: Sea(pen, e.Id, box, seed); break;
                case JournalBook.Goods: Find(pen, e.Id, box, seed); break;
                case JournalBook.Trader: Trader(pen, e.Id, box, seed); break;
                case JournalBook.Deed: Icon(pen, Deeds.All.Get(e.Id)?.Doodle ?? "star", box, seed); break;
                case JournalBook.Rune: if (Runestones.Model.Runes.All.Get(e.Id) is Runestones.Model.Rune r) Rubbing(pen, r, box, seed); break;
            }
        }

        /// <summary>A dog's entry keeps "look,pup".</summary>
        public static (int Look, bool Pup) DogLook(string s)
        {
            if (string.IsNullOrEmpty(s)) return (0, false);
            var p = s.Split(',');
            return (int.TryParse(p[0], out int l) ? l : 0, p.Length > 1 && p[1] == "pup");
        }
    }
}
