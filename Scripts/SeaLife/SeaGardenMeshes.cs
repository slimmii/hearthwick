// What grows on the sea floor, sketched plant by plant in tools/blender_sketch/seagarden.py: corals (branching, a fan, a
// brain, a table), tube sponges, anemones, kelp, sea grass, rocks, starfish, urchins, shells, and the sea lanterns that
// glow in the deep. Metres, y up, standing on y = 0. Tinted parts are built near white and coloured per instance
// (Foliage.Tint); SeaMat.Lit marks what shines of itself.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;

namespace Hearthwick.SeaLife
{
    /// <summary>The materials of what lives under the sea (Shaders/sealife.gdshader, jelly.gdshader).</summary>
    public static class SeaMat
    {
        static readonly Dictionary<string, ShaderMaterial> made = new();
        static Shader shader, sheets, ruins;

        static ShaderMaterial Get(string key, Action<ShaderMaterial> set, bool sheet = false, bool ruin = false)
        {
            if (made.TryGetValue(key, out var m)) return m;
            shader ??= GD.Load<Shader>("res://Shaders/sealife.gdshader");
            if (sheet) sheets ??= new Shader { Code = shader.Code.Replace("render_mode specular_disabled;", "render_mode specular_disabled, cull_disabled;") };
            if (ruin) ruins ??= new Shader { Code = shader.Code.Replace("shader_type spatial;", "shader_type spatial;\n#define RUIN") };
            m = new ShaderMaterial { Shader = ruin ? ruins : sheet ? sheets : shader };
            set(m);
            return made[key] = m;
        }

        public static ShaderMaterial Still => Get("still", _ => { });
        /// <summary>Swaying `amount` metres at `height` over the foot, parted `push` metres by a diver; it starts to shrink away
        /// `sight` metres off (gone 14 m on, before its cell is hidden).</summary>
        public static ShaderMaterial Sway(float amount, float height, float push = 0f, float sight = 47f) =>
            Get($"sway{amount}:{height}:{push}:{sight}", m => Swaying(m, amount, height, push, sight));
        /// <summary>The same for leaves of one sheet (SeaGardenMeshes.Ribbon), drawn from both sides.</summary>
        public static ShaderMaterial Leaf(float amount, float height, float push = 0f, float sight = 47f) =>
            Get($"leaf{amount}:{height}:{push}:{sight}", m => Swaying(m, amount, height, push, sight), true);

        static void Swaying(ShaderMaterial m, float amount, float height, float push, float sight)
        {
            m.SetShaderParameter(Names.Of("sway"), amount); m.SetShaderParameter(Names.Of("sway_height"), height); m.SetShaderParameter(Names.Of("push"), push); m.SetShaderParameter(Names.Of("sight"), sight);
        }
        /// <summary>What stands drowned: stone laid in courses where its colour says so (Masonry), wood with a grain (Grain).</summary>
        public static ShaderMaterial Ruin => Get("ruin", _ => { }, false, true);
        public static Color Masonry(Color c) => new(c.R, c.G, c.B, 0.88f);
        public static Color Grain(Color c) => new(c.R, c.G, c.B, 0.6f);
        public static ShaderMaterial Fish => Get("fish", m => { m.SetShaderParameter(Names.Of("swim"), 0.13f); m.SetShaderParameter(Names.Of("rim"), 0.4f); });

        public static ShaderMaterial Ray => Get("ray", m => m.SetShaderParameter(Names.Of("flap"), 0.3f));
        public static ShaderMaterial Whale => Get("whale", m => { m.SetShaderParameter(Names.Of("wave"), 0.75f); m.SetShaderParameter(Names.Of("wave_len"), 5f); });
        public static ShaderMaterial Jelly => jelly ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/jelly.gdshader"), RenderPriority = 2 };   // (over the water's surface, seen from below)
        static ShaderMaterial jelly;

        /// <summary>A colour that shines of itself (see the shader): in the deep one sees it from afar.</summary>
        public static Color Lit(Color c) => new(c.R, c.G, c.B, 0.25f);
    }

    public static partial class SeaGardenMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 D(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));
        static float H(int a, int b) => Faceted.H(a, b);
        static readonly Vector3 Up = Vector3.Up;
        /// <summary>The tinted colour, a shade lighter (above 0) or darker of it.</summary>
        static Color T(float s = 0f)
        {
            if (paint is Color p) { p = s >= 0f ? p.Lightened(s) : p.Darkened(-s); p.A = 1f; return p; }
            return Foliage.Tint(s >= 0f ? Colors.White : Colors.White.Darkened(-s));
        }

        // a plant drawn into somebody else's mesh, in a colour of its own (Into)
        [ThreadStatic] static MeshBuilder into;
        [ThreadStatic] static Color? paint;

        /// <summary>Draws a plant into a mesh being built (a lot's garden: PropMeshes.Sea.cs), in this colour instead of one
        /// per instance, in the builder's material and where its transform puts it.</summary>
        public static void Into(MeshBuilder b, Color tint, Func<Mesh> plant)
        {
            into = b; paint = tint;
            try { plant(); }
            finally { into = null; paint = null; }
        }

        /// <summary>A plant's mesh as a builder, the creases not yet shaded nor the mesh made (any thread: SeaGardenFeature
        /// builds them off the main one, Art/Baked.cs). Its materials must exist already.</summary>
        public static MeshBuilder Builder(Func<Mesh> plant)
        {
            var b = new MeshBuilder(SeaMat.Still);
            into = b; paint = null;
            try { plant(); }
            finally { into = null; }
            return b;
        }

        public static readonly Color[] CoralTints = { C("#f2806b"), C("#f5a25a"), C("#e85f86"), C("#c86fd0"), C("#6f8fe8"), C("#f2c65a") };
        public static readonly Color[] FanTints = { C("#9a58c0"), C("#e0567a"), C("#f09a4a"), C("#5a7fd8") };
        public static readonly Color[] SoftTints = { C("#e88cc0"), C("#7fd0a8"), C("#f0b070"), C("#a88cf0") };

        static Mesh Make(Action<MeshBuilder> build)
        {
            if (into != null) { build(into); return null; }
            var b = new MeshBuilder(SeaMat.Still);
            build(b);
            return b.ToMesh();
        }

        /// <summary>Staghorn: thick fingers forking twice, pale at the tips.</summary>
        public static Mesh Branching(int seed) => Make(b =>
        {
            void Fork(Vector3 p, Vector3 d, float l, float r, int n, int s)
            {
                var q = p + d * l; var m = p.Lerp(q, 0.5f) + new Vector3(H(s, 1) - 0.5f, 0, H(s, 2) - 0.5f) * 0.07f;
                b.Limb(new[] { p, m, q }, new[] { r, r * 0.88f, r * (n > 0 ? 0.76f : 0.58f) }, T(-0.14f * H(s, 4)), N(6, 4), 0.7f, s);
                if (n == 0) { b.Lump(q + d * r * 0.2f, r * 0.68f, Pale, s, Rich ? 0 : -1, 0f, 0.7f); return; }
                int kids = n == 1 ? 2 : 3;
                for (int k = 0; k < kids; k++)
                {
                    float a = Mathf.Tau * k / kids + H(s, 3) * 6f;
                    Fork(q - d * 0.02f, (d * 0.7f + D(a) * 0.62f + Up * 0.3f).Normalized(), l * 0.72f, r * 0.76f, n - 1, s * 7 + k + 1);
                }
            }
            b.Lump(new(0, 0.02f, 0), new Vector3(0.2f, 0.1f, 0.2f), T(-0.2f), seed, 0, 0.2f);
            int m = N(5, 4);
            for (int k = 0; k < m; k++)
            {
                float a = Mathf.Tau * k / m + 0.4f;
                Fork(D(a) * 0.05f, (Up + D(a) * 0.62f).Normalized(), 0.22f + 0.1f * H(seed, k), 0.058f, k % 2 == 1 ? 2 : 1, seed * 100 + k);
            }
        });

        /// <summary>A sea fan: it forks and forks again in one plane until it fills its outline, bent a little by the current.</summary>
        public static Mesh Fan() => Make(b =>
        {
            Vector3 At(float x, float y) => new(x, y, 0.1f * Mathf.Sin(y * 2.2f) - 0.16f * x * x);
            void Grow(float x, float y, float a, float l, float r, int n, int s)
            {
                float x1 = x + Mathf.Sin(a) * l, y1 = y + Mathf.Cos(a) * l;
                b.Limb(At(x, y), At(x1, y1), r, r * 0.74f, T(-0.05f * n - 0.12f * H(s, 2)), n > 2 ? 5 : 3, 0.6f, s);
                if (n == 0) return;
                int kids = n == 1 ? N(4, 2) : 3;
                for (int i = 0; i < kids; i++)
                {
                    float u = i - (kids - 1) / 2f;
                    Grow(x1, y1, a * 0.86f + u * (kids == 4 ? 0.36f : 0.5f) + 0.14f * (H(s, 5 + i) - 0.5f), l * (0.83f + 0.12f * H(s, 8 + i)), r * 0.72f, n - 1, s * 3 + i + 1);
                }
            }
            b.Lump(new(0, 0.02f, 0), new Vector3(0.1f, 0.06f, 0.1f), T(-0.3f), 3, 0, 0.2f);
            Grow(0f, 0f, 0f, 0.24f, 0.038f, N(4, 3), 1);
        });

        /// <summary>A brain coral: a dome of winding ridges.</summary>
        public static Mesh Brain() => Make(b =>
        {
            int rows = N(13, 7), cols = N(30, 14);
            var g = new Vector3[rows + 1, cols]; var m = new float[rows + 1, cols];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    float th = 1.75f * i / rows; var o = D(Mathf.Tau * j / cols); var d = new Vector3(Mathf.Sin(th) * o.X, Mathf.Cos(th), Mathf.Sin(th) * o.Z);
                    float w = m[i, j] = Mathf.Clamp(4f * Mathf.Sin(d.X * 9f + 2.6f * Mathf.Sin(d.Z * 4.5f)) * Mathf.Sin(d.Z * 8.5f + 2.2f * Mathf.Sin(d.Y * 5f + d.X * 3.5f)), -1f, 1f);
                    g[i, j] = new Vector3(d.X * 0.44f, d.Y * 0.36f + 0.02f, d.Z * 0.42f) * (1f + 0.05f * w);
                }
            b.Grid(g, Colors.White, wrapU: true, colorAt: (i, j) => T(-0.24f + 0.24f * m[i, j] - 0.12f * i / rows), inside: (_, _) => Vector3.Zero);
        });

        /// <summary>A table coral: a wavy top on a stalk, covered with little fingers.</summary>
        public static Mesh Table() => Make(b =>
        {
            b.Shade = Mathf.Min(b.Shade, 0.45f);
            b.Limb(new Vector3[] { new(0, -0.05f, 0), new(0.03f, 0.18f, 0), new(0, 0.38f, 0) }, new[] { 0.13f, 0.08f, 0.16f }, T(-0.36f), 7, 0.6f, 31);
            int cols = N(18, 10);
            var prof = new Vector2[] { new(0.12f, 0.34f), new(0.4f, 0.4f), new(0.6f, 0.47f), new(0.65f, 0.5f), new(0.625f, 0.516f), new(0.57f, 0.512f), new(0.3f, 0.48f), new(0f, 0.46f) };
            var g = new Vector3[prof.Length, cols];
            for (int i = 0; i < prof.Length; i++)
                for (int j = 0; j < cols; j++) { float q = Mathf.Tau * j / cols, r = prof[i].X; g[i, j] = D(q) * (r * (1f + 0.18f * r * Mathf.Sin(j * 1.9f) + 0.16f * r * Mathf.Sin(q * 2f + 1f))) + Up * (prof[i].Y + 0.1f * r * r * Mathf.Sin(q * 3f)); }
            b.Grid(g, Colors.White, wrapU: true, inside: (i, j) => i < 3 ? g[i, j] + Up : g[i, j] - Up, colorAt: (i, j) => i < 2 ? T(-0.44f) : i == 2 ? T(-0.2f) : i is 3 or 4 ? Pale : T(-0.06f - 0.1f * (j % 2)));
            int n = N(34, 12);
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.39996f, r = 0.54f * Mathf.Sqrt((k + 0.5f) / n), h = 0.08f + 0.06f * H(34, k); var p = D(a) * r + Up * (0.47f + 0.1f * r * r * Mathf.Sin(a * 3f));
                b.Limb(new[] { p, p + Up * h + D(a) * 0.05f * r }, new[] { 0.04f, 0.022f }, T(-0.08f * H(35, k)), 4, 0.6f, 35 + k, null, Pale);
            }
        });

        /// <summary>Tube sponges: ribbed pipes with a lip, dark inside.</summary>
        public static Mesh Tubes() => Make(b =>
        {
            int n = N(6, 4), cols = N(10, 6);
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Tau * k / n + 0.6f * H(40, k), h = 0.32f + 0.62f * H(41, k * 3 + 1), r = 0.085f + 0.04f * H(42, k);
                Vector3 f = D(a) * 0.13f, lean = D(a) * h * 0.22f;
                var prof = new Vector2[] { new(0.7f, -0.06f), new(0.95f, 0.3f), new(0.88f, 0.55f), new(1.05f, 0.8f), new(1.3f, 0.96f), new(1.22f, 1f), new(0.92f, 0.94f), new(0.6f, 0.6f), new(0f, 0.55f) };
                var g = new Vector3[prof.Length, cols];
                for (int i = 0; i < prof.Length; i++)
                    for (int j = 0; j < cols; j++) g[i, j] = f + lean * prof[i].Y * prof[i].Y + Up * h * prof[i].Y + D(Mathf.Tau * j / cols) * (r * prof[i].X * (j % 2 == 0 ? 1.07f : 0.93f));
                b.Grid(g, Colors.White, wrapU: true, inside: (i, j) => i < 5 ? f + lean * prof[i].Y * prof[i].Y + Up * h * prof[i].Y : g[i, j] - Up + (i > 5 ? D(Mathf.Tau * j / cols) * 2f : Vector3.Zero),
                    colorAt: (i, j) => i is 4 or 5 ? T() : i > 5 ? T(-0.62f) : T(-0.34f + 0.07f * i - (j % 2 == 0 ? 0f : 0.12f)));
            }
        });

        public static Mesh Anemone() => Make(b =>
        {
            b.Lathe(Vector3.Zero, new Vector2[] { new(0f, 0.165f), new(0.17f, 0.2f), new(0.2f, 0.19f), new(0.145f, 0.12f), new(0.15f, 0.05f), new(0.2f, -0.03f) }, T(), N(12, 7), 1f, null, (i, j) => i < 2 ? T() : T(j % 2 == 0 ? -0.3f : -0.42f));
            int n = N(28, 14);
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.39996f, q = Mathf.Sqrt((k + 1f) / n), r = 0.17f * q, o = 0.3f + 1.5f * q, h = 0.2f + 0.07f * H(52, k);
                var p = D(a) * r + Up * 0.18f; var tip = p + Up * h * (1.02f - 0.12f * o) + D(a + 0.4f) * 0.17f * o;
                b.Limb(Rich ? new[] { p, p + Up * h * 0.55f + D(a) * 0.05f * o, p + Up * h * 0.95f + D(a + 0.25f) * 0.12f * o, tip } : new[] { p, p + Up * h * 0.7f + D(a) * 0.07f * o, tip },
                    Rich ? new[] { 0.021f, 0.018f, 0.014f, 0.012f } : new[] { 0.021f, 0.017f, 0.012f }, T(-0.16f * H(53, k)), 3, 0.7f, 60 + k);
                b.Lump(tip, 0.021f, C("#fff0f6"), 60 + k, -1, 0f, 0.7f);
            }
        });

        /// <summary>Kelp, 6 m high: three stalks winding up round each other, long blades on floats that hang over and trail, a crown of
        /// them at the top. (Leaves of one sheet, as the sea grass and the weed on a rock: SeaMat.Leaf.)</summary>
        public static Mesh Kelp(int seed) => Make(b =>
        {
            Color tip = paint is Color q0 ? q0.Lerp(C("#d8dc78"), 0.4f) : Foliage.Tint(C("#fffbe0"));
            for (int s = 0; s < 3; s++)
            {
                float a = Mathf.Tau * s / 3f + 0.5f, hh = 6f * (0.68f + 0.32f * H(seed, s)); int n = N(10, 6);
                var pts = new Vector3[n + 1]; var r = new float[n + 1];
                for (int i = 0; i <= n; i++) { float t = i / (float)n; pts[i] = D(a) * (0.1f + 0.1f * t) + Up * hh * t + D(a + t * 6.5f) * (0.17f * Mathf.Sin(t * 3f)); r[i] = 0.034f * (1f - 0.72f * t); }
                b.Limb(pts, r, T(-0.34f), 4, 0.7f, seed + s);
                int m = (int)(hh / (Rich ? 0.31f : 0.46f));
                for (int k = 0; k < m; k++)
                {
                    float t = (k + 1.2f) / (m + 0.4f), q = a + k * 2.4f, len = (1.45f - 0.35f * t) * (0.75f + 0.4f * H(seed + s, k)) * (k < 2 ? 0.6f : 1f), dark = -0.26f * H(seed + 9, k + s * 40); int i = Math.Min((int)(t * n), n - 1);
                    var p = pts[i].Lerp(pts[i + 1], t * n - i); var o = D(q);
                    if (Rich) b.Lump(p + o * 0.08f + Up * 0.04f, new Vector3(0.036f, 0.055f, 0.036f), tip, k, -1, 0f, 0.6f);
                    Ribbon(b, Frond(p + o * 0.1f + Up * 0.07f, o, len, 0.75f, 1.25f - 0.75f * t, N(5, 2)), Up.Cross(o).Normalized(), 0.13f, 0.25f, 0.4f, v => T(dark).Lerp(tip, v * v), k + s);
                }
                for (int k = 0; k < N(5, 3); k++) { var o = D(k * 1.26f + s); Ribbon(b, Frond(pts[n], o, 1.35f, 0.8f, 0.5f, N(4, 2)), Up.Cross(o).Normalized(), 0.12f, 0.25f, 0.4f, v => T(-0.06f).Lerp(tip, v), k); }
            }
            for (int k = 0; k < N(8, 4); k++) { var o = D(k * 0.8f + 0.2f); b.Limb(new[] { Up * 0.13f, o * 0.18f + Up * 0.09f, o * 0.34f - Up * 0.04f }, new[] { 0.034f, 0.028f, 0.012f }, T(-0.45f), 3, 0.6f, seed + 60 + k); }
        });

        public static Mesh Grass() => Make(b =>
        {
            int n = N(18, 11);
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.4f, h = 0.42f + 0.48f * H(90, k), dark = -0.24f * H(91, k); Vector3 f = D(a) * 0.23f * Mathf.Sqrt(k / (float)n), o = D(a + H(92, k)), w = Up.Cross(o).Normalized();
                int m = N(3, 2); var p = new Vector3[m + 1];
                for (int i = 0; i <= m; i++) { float t = i / (float)m; p[i] = f + Up * h * t + o * 0.17f * t * t + w * 0.03f * Mathf.Sin(t * 5f + k); }
                Ribbon(b, p, w, 0.024f, 0.25f, 0f, t => T(dark * (1f - t) - 0.2f * (1f - t)), k);
            }
        });

        /// <summary>A boulder in ledges, grown over: crusts, weed and a tuft or two.</summary>

        public static Mesh Rock(int seed) => Make(b =>
        {
            ReefRock(b, new(0, 0.12f, 0), new(0.74f, 0.6f, 0.6f), seed, RockCol, 9, 16, 2.2f);
            ReefRock(b, new(0.55f, 0.02f, 0.26f), new(0.38f, 0.34f, 0.33f), seed + 1, RockCol.Darkened(0.08f), 6, 11, 1.6f);
            if (seed % 2 == 0) ReefRock(b, new(-0.48f, 0f, -0.35f), new(0.3f, 0.26f, 0.3f), seed + 2, RockCol.Lightened(0.05f), 5, 9, 1.4f);
            for (int k = 0; k < N(3, 1); k++) Tuft(b, D(k * 2.1f + seed) * 0.33f + Up * 0.6f, 0.9f, seed + k);
        });

        public static Mesh Starfish() => Make(b =>
        {
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f;
                b.Limb(new[] { new Vector3(0, 0.03f, 0), D(a) * 0.09f + Up * 0.03f, D(a) * 0.18f + Up * 0.012f }, new[] { 0.05f, 0.034f, 0f }, T(), 5, 0.45f, 100 + k);
                for (int j = 0; j < 3; j++) b.Lump(D(a) * (0.03f + 0.045f * j) + Up * (0.072f - 0.013f * j), 0.009f, C("#fff0dc"), 105 + j, -1, 0f);
            }
        });

        public static Mesh Urchin() => Make(b =>
        {
            b.Lump(new(0, 0.06f, 0), 0.07f, T(-0.3f), 110, 1, 0.05f);
            for (int k = 0; k < 30; k++)
            {
                float y = 1f - 1.5f * (k + 0.5f) / 30f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var d = D(k * 2.39996f) * r + Up * y;
                b.Limb(new Vector3(0, 0.06f, 0) + d * 0.06f, new Vector3(0, 0.06f, 0) + d * 0.17f, 0.008f, 0f, T(), 3, 0.45f, 111 + k);
            }
        });

        /// <summary>A scallop's shell, lying on its back.</summary>
        public static Mesh Shell() => Make(b =>
        {
            const int n = 9;
            Vector3 hinge = new(0, 0.015f, 0.06f);
            Vector3 P(int i, float t) { float a = (i / (float)n - 0.5f) * 2.5f; float ridge = i % 2 == 0 ? 0.012f : 0f; return new Vector3(Mathf.Sin(a) * 0.11f * t, 0.015f + (0.045f * Mathf.Sin(t * 2.4f) + ridge) * t, 0.06f - Mathf.Cos(a) * 0.13f * t); }
            for (int i = 0; i < n; i++)
            {
                var c = i % 2 == 0 ? T() : T(-0.12f);
                b.Triangle(hinge, P(i, 0.55f), P(i + 1, 0.55f), c, Up);
                b.Quad(P(i, 0.55f), P(i + 1, 0.55f), P(i + 1, 1f), P(i, 1f), c, (Up - D(0) * 0f).Normalized());
            }
            foreach (int s in new[] { -1, 1 }) b.Triangle(hinge, hinge + new Vector3(s * 0.045f, 0.004f, 0.012f), hinge + new Vector3(s * 0.03f, 0.004f, -0.03f), T(-0.1f), Up);
        });

        /// <summary>A sea lantern: stalks that bow over, a glowing bud in a calyx at each tip, a rosette of leaves at the foot.</summary>
        public static Mesh Lantern(int seed) => Make(b =>
        {
            Color stalk = C("#2f7f8a"), bud = SeaMat.Lit(paint ?? Colors.White);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f + 0.3f, h = 0.45f + 0.65f * H(seed, k), r = 0.055f + 0.02f * H(seed + 1, k); var o = D(a);
                var p = new[] { o * 0.04f, o * 0.07f + Up * h * 0.5f, o * 0.16f + Up * h * 0.92f, o * 0.27f + Up * h, o * 0.35f + Up * h * 0.93f };
                b.Limb(p, new[] { 0.028f, 0.021f, 0.015f, 0.012f, 0.009f }, stalk, N(5, 4), 0.7f, seed + 1 + k);
                var top = p[4];
                b.Lathe(top - Up * r * 1.3f, new Vector2[] { new(0f, r * 1.35f), new(r * 0.75f, r * 1.05f), new(r * 1.05f, r * 0.2f), new(r * 0.8f, -r * 0.75f), new(0f, -r * 1.2f) }, bud, N(8, 5), 1f, Rich ? (ang, _) => 1f + 0.09f * Mathf.Cos(ang * 4f) : null);
                for (int j = 0; j < N(5, 3); j++)
                {
                    var q = D(j * 1.257f + k);
                    Ribbon(b, new[] { top, top + q * r * 0.95f - Up * r * 0.25f, top + q * r * 1.5f - Up * r * 1.1f, top + q * r * 2f - Up * r * 1.5f }, Up.Cross(q).Normalized(), r * 0.5f, 0.1f, 0f, t => stalk.Lerp(C("#69c9c2"), t), j);
                }
            }
            for (int k = 0; k < N(7, 4); k++) { var o = D(k * 0.9f); Ribbon(b, Frond(o * 0.04f, o, 0.34f, 0.9f, 0.5f, 3), Up.Cross(o).Normalized(), 0.04f, 0.3f, 0.15f, t => stalk.Darkened(0.2f).Lerp(C("#4fa8a4"), t), k); }
        });

        /// <summary>A sea pen: a quill standing in the sand, its feather glowing at the edges.</summary>
        public static Mesh SeaPen() => Make(b =>
        {
            b.Limb(new Vector3[] { new(0, -0.05f, 0), new(0.02f, 0.3f, 0), new(0.01f, 0.62f, 0), new(0.05f, 0.95f, 0) }, new[] { 0.04f, 0.034f, 0.022f, 0f }, T(-0.2f), 5, 0.45f, 140);
            for (int k = 0; k < 11; k++)
                foreach (int s in new[] { -1, 1 })
                {
                    float y = 0.2f + 0.065f * k, l = 0.24f * Mathf.Sin(Mathf.Pi * (k + 1.5f) / 13f);
                    b.Blade(new(0.015f, y, 0), new(0.015f + s * l, y + 0.14f, 0.03f), 0.035f, T(), 0.12f, 2, SeaMat.Lit(Colors.White));
                }
        });
    }
}
