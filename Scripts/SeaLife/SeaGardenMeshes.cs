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
        static Shader shader;

        static ShaderMaterial Get(string key, Action<ShaderMaterial> set)
        {
            if (made.TryGetValue(key, out var m)) return m;
            m = new ShaderMaterial { Shader = shader ??= GD.Load<Shader>("res://Shaders/sealife.gdshader") };
            set(m);
            return made[key] = m;
        }

        public static ShaderMaterial Still => Get("still", _ => { });
        /// <summary>Swaying `amount` metres at `height` over the foot, parted `push` metres by a diver; it starts to shrink away
        /// `sight` metres off (gone 14 m on, before its cell is hidden).</summary>
        public static ShaderMaterial Sway(float amount, float height, float push = 0f, float sight = 47f) => Get($"sway{amount}:{height}:{push}:{sight}", m =>
        {
            m.SetShaderParameter("sway", amount); m.SetShaderParameter("sway_height", height); m.SetShaderParameter("push", push); m.SetShaderParameter("sight", sight);
        });
        public static ShaderMaterial Fish => Get("fish", m => { m.SetShaderParameter("swim", 0.13f); m.SetShaderParameter("rim", 0.4f); });

        public static ShaderMaterial Ray => Get("ray", m => m.SetShaderParameter("flap", 0.3f));
        public static ShaderMaterial Whale => Get("whale", m => { m.SetShaderParameter("wave", 0.75f); m.SetShaderParameter("wave_len", 5f); });
        public static ShaderMaterial Jelly => jelly ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/jelly.gdshader"), RenderPriority = 2 };   // (over the water's surface, seen from below)
        static ShaderMaterial jelly;

        /// <summary>A colour that shines of itself (see the shader): in the deep one sees it from afar.</summary>
        public static Color Lit(Color c) => new(c.R, c.G, c.B, 0.25f);
    }

    public static class SeaGardenMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 D(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));
        static float H(int a, int b) => Faceted.H(a, b);
        static readonly Vector3 Up = Vector3.Up;
        /// <summary>The tinted colour, a shade lighter (above 0) or darker of it.</summary>
        static Color T(float s = 0f)
        {
            if (paint is Color p) { p = s >= 0f ? p : p.Darkened(-s); p.A = 1f; return p; }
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
                var q = p + d * l; var m = p.Lerp(q, 0.5f) + new Vector3(H(s, 1) - 0.5f, 0, H(s, 2) - 0.5f) * 0.06f;
                b.Limb(new[] { p, m, q }, new[] { r, r * 0.86f, r * (n > 0 ? 0.72f : 0.5f) }, T(), 5, 0.45f, s, null, C("#fff0e4"));
                if (n == 0) return;
                int kids = n == 1 ? 2 : 3;
                for (int k = 0; k < kids; k++)
                {
                    float a = Mathf.Tau * k / kids + H(s, 3) * 6f;
                    Fork(q - d * 0.02f, (d * 0.75f + D(a) * 0.62f + Up * 0.25f).Normalized(), l * 0.72f, r * 0.74f, n - 1, s * 7 + k + 1);
                }
            }
            b.Lump(new(0, 0.02f, 0), new Vector3(0.16f, 0.08f, 0.16f), T(-0.15f), seed, 0, 0.2f);
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Tau * k / 4f + 0.4f;
                Fork(D(a) * 0.05f, (Up + D(a) * 0.55f).Normalized(), 0.26f + 0.08f * H(seed, k), 0.062f, k % 2 == 1 ? 2 : 1, seed * 100 + k);
            }
        });

        /// <summary>A sea fan: a flat lattice standing across the current.</summary>
        public static Mesh Fan() => Make(b =>
        {
            const int n = 11;
            b.Limb(new Vector3[] { Vector3.Zero, new(0.01f, 0.14f, 0), new(0, 0.24f, 0) }, new[] { 0.05f, 0.035f, 0.03f }, T(-0.2f), 5, 0.45f, 3);
            static Vector3 P(int i, float t)
            {
                float a = (i / (n - 1f) - 0.5f) * 2.5f;
                return new(Mathf.Sin(a) * t * (0.62f + 0.1f * H(i, 5)), 0.2f + Mathf.Cos(a) * t * (0.78f + 0.1f * H(i, 5)), 0.05f * Mathf.Sin(i * 1.3f + t * 3f));
            }
            for (int i = 0; i < n; i++) b.Limb(new[] { P(i, 0f), P(i, 0.35f), P(i, 0.7f), P(i, 1f) }, new[] { 0.026f, 0.02f, 0.016f, 0f }, T(), 4, 0.45f, 10 + i);
            for (int j = 1; j < 10; j++)
            {
                float t = j / 9.6f;
                for (int i = 0; i < n - 1; i++) b.Limb(P(i, t), P(i + 1, Mathf.Min(1f, t + 0.07f * (H(i, j) - 0.3f))), 0.011f, 0.011f, T(), 3, 0.45f, 40 + i * 9 + j);
            }
        });

        public static Mesh Brain() => Make(b => b.Lump(new(0, 0.16f, 0), new Vector3(0.42f, 0.34f, 0.4f), T(), 21, 2, 0.05f, 0.3f, 0.12f, null, 0f,
            d => Mathf.Sin(d.X * 13f + 2.4f * Mathf.Sin(d.Z * 6f)) * Mathf.Sin(d.Z * 11f + 2f * Mathf.Sin(d.Y * 7f)) > 0.22f ? T(-0.3f) : null));

        public static Mesh Table() => Make(b =>
        {
            b.Limb(new Vector3[] { new(0, -0.05f, 0), new(0.03f, 0.18f, 0), new(0, 0.36f, 0) }, new[] { 0.12f, 0.08f, 0.13f }, T(-0.3f), 6, 0.45f, 31);
            b.Turned(new(0, 0.36f, 0), new Vector2[] { new(0.1f, -0.02f), new(0.5f, 0.06f), new(0.62f, 0.1f), new(0.58f, 0.13f), new(0f, 0.1f) }, T(), 11, 0.3f, 32,
                i => i < 2 ? T(-0.3f) : T(), j => 1f + 0.26f * (H(33, j) - 0.5f), 0f, new Vector3(0, 0.07f, 0), 0.03f);
            for (int k = 0; k < 16; k++)
            {
                float a = k * 2.4f, r = 0.5f * Mathf.Sqrt((k + 0.5f) / 16f); var p = D(a) * r + Up * 0.45f;
                b.Limb(new[] { p, p + Up * 0.1f + D(a) * 0.02f }, new[] { 0.045f, 0.02f }, T(), 4, 0.45f, 35 + k, null, C("#fff0e4"));
            }
        });

        public static Mesh Tubes() => Make(b =>
        {
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f, h = 0.3f + 0.5f * H(41, k * 3 + 1), r = 0.08f + 0.035f * H(42, k);
                // (closed inside, a hand deep)
                b.Turned(D(a) * 0.15f * (1f + 0.4f * h), new Vector2[] { new(r * 0.75f, -0.05f), new(r * 0.95f, h * 0.5f), new(r * 1.12f, h), new(r * 0.72f, h + 0.005f) }, T(), 7, 0.3f, 43 + k,
                    i => i == 0 ? T(-0.2f) : T(), null, 0.1f, new Vector3(0, h * 0.5f, 0), 0.04f);
                b.Turned(D(a) * 0.15f * (1f + 0.4f * h) + Up * (h - 0.12f), new Vector2[] { new(0f, 0f), new(r * 0.72f, 0.125f) }, T(-0.5f), 7, 0f, 48 + k, null, null, 0.1f, new Vector3(0, -1f, 0));
            }
        });

        public static Mesh Anemone() => Make(b =>
        {
            b.Turned(Vector3.Zero, new Vector2[] { new(0.17f, -0.04f), new(0.13f, 0.08f), new(0.17f, 0.17f), new(0f, 0.16f) }, T(-0.3f), 9, 0.3f, 51);
            for (int k = 0; k < 26; k++)
            {
                float a = k * 2.39996f, r = 0.15f * Mathf.Sqrt((k + 0.5f) / 26f), o = 0.35f + 1.2f * r / 0.15f, h = 0.2f + 0.05f * H(52, k);
                var p = D(a) * r + Up * 0.15f;
                b.Limb(new[] { p, p + Up * h * 0.55f + D(a) * 0.05f * o, p + Up * h + D(a) * 0.13f * o }, new[] { 0.021f, 0.019f, 0.016f }, T(), 4, 0.45f, 60 + k, null, C("#fff0f6"));
            }
        });

        /// <summary>Kelp, 6 m high: three stalks with long leaves, a float at a leaf's foot here and there.</summary>
        public static Mesh Kelp(int seed) => Make(b =>
        {
            var c = T();
            for (int s = 0; s < 3; s++)
            {
                float a = Mathf.Tau * s / 3f + 0.5f, hh = 6f * (0.72f + 0.28f * H(seed, s)); const int n = 8;
                var pts = new Vector3[n + 1]; var r = new float[n + 1];
                for (int i = 0; i <= n; i++) { pts[i] = D(a) * 0.12f + Up * (hh * i / n) + D(a + i * 0.8f) * (0.1f + 0.05f * Mathf.Sin(i)); r[i] = i == n ? 0f : 0.03f - 0.0022f * i; }
                b.Limb(pts, r, T(-0.25f), 4, 0.45f, seed + s);
                int m = (int)(hh / 0.4f);
                for (int k = 0; k < m; k++)
                {
                    float t = (k + 1) / (m + 0.5f), q = a + k * 2.4f; int i = Math.Min((int)(t * n), n - 1);
                    var p = pts[i].Lerp(pts[i + 1], t * n - i);
                    b.Blade(p, p + D(q) * 0.62f * (1.1f - 0.45f * t) + Up * (0.42f + 0.2f * H(seed + s, k)), 0.15f, c, -0.2f, 2, Foliage.Tint(C("#e9ffd6")));
                    if (k % 3 == 0) b.Lump(p + D(q) * 0.045f, new Vector3(0.032f, 0.045f, 0.032f), T(), seed + 9 + k, 0, 0.05f);
                }
            }
            b.Lump(new(0, 0.02f, 0), new Vector3(0.2f, 0.09f, 0.2f), T(-0.4f), seed + 60, 0, 0.3f);
        });

        public static Mesh Grass() => Make(b =>
        {
            for (int k = 0; k < 13; k++)
            {
                float a = k * 2.4f, r = 0.2f * Mathf.Sqrt(k / 13f), h = 0.4f + 0.4f * H(90, k);
                b.Blade(D(a) * r, D(a) * (r + 0.12f) + Up * h, 0.028f, T(), 0.1f, 2, T());
            }
        });

        public static Mesh Rock(int seed) => Make(b =>
        {
            Color g = C("#7f9197"), weed = C("#6f9a78");
            b.Lump(new(0, 0.22f, 0), new Vector3(0.75f, 0.5f, 0.62f), g, seed, 1, 0.24f, 0.25f, 0.12f, n => n.Y > 0.62f ? weed : g);
            b.Lump(new(0.55f, 0.08f, 0.25f), new Vector3(0.34f, 0.26f, 0.3f), g.Darkened(0.08f), seed + 1, 1, 0.22f, 0.25f);
            if (seed % 2 == 0) b.Lump(new(-0.45f, 0.05f, -0.35f), new Vector3(0.26f, 0.2f, 0.28f), g.Lightened(0.05f), seed + 2, 0, 0.22f, 0.25f);
        });

        public static Mesh Starfish() => Make(b =>
        {
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f;
                b.Limb(new[] { new Vector3(0, 0.03f, 0), D(a) * 0.09f + Up * 0.03f, D(a) * 0.18f + Up * 0.012f }, new[] { 0.05f, 0.034f, 0f }, T(), 5, 0.45f, 100 + k);
                for (int j = 0; j < 3; j++) b.Lump(D(a) * (0.03f + 0.045f * j) + Up * (0.072f - 0.013f * j), 0.009f, C("#fff0dc"), 105 + j, 0, 0f);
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

        /// <summary>A sea lantern: stalks that bow over, a glowing bud at each tip.</summary>
        public static Mesh Lantern(int seed) => Make(b =>
        {
            Color stalk = C("#2f7f8a"), bud = SeaMat.Lit(paint ?? Colors.White);
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Tau * k / 4f + 0.3f, h = 0.5f + 0.55f * H(seed, k);
                var p = new[] { D(a) * 0.04f, D(a) * 0.1f + Up * h * 0.55f, D(a) * 0.2f + Up * h * 0.95f, D(a) * 0.33f + Up * h * 0.93f };
                b.Limb(p, new[] { 0.026f, 0.02f, 0.014f, 0.009f }, stalk, 5, 0.45f, seed + 1 + k);
                b.Lump(p[3] - Up * 0.05f, new Vector3(0.06f, 0.08f, 0.06f), bud, seed + 5 + k, 1, 0.06f);
                b.Petals(p[3], 0.07f, 4, stalk.Lightened(0.15f), null, -0.5f);
            }
            for (int k = 0; k < 5; k++) b.Blade(D(k * 1.26f) * 0.05f, D(k * 1.26f) * 0.25f + Up * 0.2f, 0.035f, stalk, 0.2f, 2);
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
