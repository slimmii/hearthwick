// The bottles one fills where the rivers rise, sketched in tools/blender_sketch/springwater.py: an empty one of thick green glass, a little
// crooked, with its cork on a string; one with spring water, corked, a paper label with a drop on it and drops running down the cold
// glass; one with star-touched water: dusk in a bottle, the northern lights as two curtains round it, stars between them and a silver
// star on its string. The glass is a see-through shell, so what is in it is seen, and what glows in the dark is the lights and the stars.
// Game metres, y up, standing on y = 0; its front looks along -Z.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Springs
{
    public static class SpringMeshes
    {
        /// <summary>How tall a bottle stands: open, and with its cork in.</summary>
        public const float Tall = 0.271f, Corked = 0.293f;
        static Color C(string hex) => Palette.Hex(hex);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);
        static readonly Color Cork = C("#c9a26a"), Label = C("#fbf1da"), LabelRim = C("#c9a15a"), Twine = C("#d9b98a"), Rim = C("#7fc3a6");
        static readonly Color Water = C("#8fd6ee"), WaterL = C("#d3f2fb"), Drop = C("#3f9fd8"), Dusk = C("#2b2f7e"), DuskL = C("#3f56b8"), Star = C("#fff3b8"), Silver = C("#e8ecf6");
        /// <summary>The colours of the northern lights in the water (the glints over a touched spring have them too).</summary>
        public static readonly Color[] Lights = { C("#7dffc0"), C("#c38bff") };

        static readonly Dictionary<string, ArrayMesh> made = new();
        /// <summary>A bottle by its id in the bag, or null: it is none.</summary>
        public static ArrayMesh Of(string id)
        {
            if (made.TryGetValue(id, out var m)) return m;
            Action<MeshBuilder> what = id switch { BagItems.GlassBottle => Empty, BagItems.SpringWater => Spring, BagItems.StarWater => Starry, _ => null };
            if (what == null) return null;
            var b = new MeshBuilder();
            what(b);
            Glazed(b, id == BagItems.GlassBottle ? Glass : Clear);
            return made[id] = b.ToMesh();
        }
        public static Node3D New(string id) { var n = new Node3D { Name = id }; n.AddChild(new MeshInstance3D { Mesh = Of(id) }); return n; }

        // (an empty one has to be seen for the glass alone; round water it is thinner, or it takes the water's colour away)
        static StandardMaterial3D glass, clear;
        static StandardMaterial3D Glass => glass ??= See(new Color(0.4f, 0.8f, 0.62f, 0.36f));
        static StandardMaterial3D Clear => clear ??= See(new Color(0.7f, 0.92f, 0.86f, 0.14f));
        static StandardMaterial3D See(Color c) => new()
        {
            AlbedoColor = c, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f,
            MetallicSpecular = 0.9f, RimEnabled = true, Rim = 0.6f, CullMode = BaseMaterial3D.CullModeEnum.Back,
        };
        /// <summary>The lights in the water: a little of their own by day, a good deal in the dark.</summary>
        static ShaderMaterial shine;
        static ShaderMaterial Shine
        {
            get
            {
                if (shine != null) return shine;
                shine = new ShaderMaterial { Shader = Mat.ToonShader };
                shine.SetShaderParameter(Names.Of("emission"), new Color(0.22f, 0.3f, 0.32f));
                shine.SetShaderParameter(Names.Of("night_emission"), 1.5f);
                shine.SetShaderParameter(Names.Of("rim"), 0f);
                return shine;
            }
        }

        // ---------------------------------------------------------------- the three of them

        static void Empty(MeshBuilder b)
        {
            Tie(b, Twine);
            Rod(b, 0.003f, Twine, V(0.03f, 0.21f, -0.008f), V(0.058f, 0.19f, -0.028f), V(0.08f, 0.15f, -0.042f), V(0.082f, 0.112f, -0.044f));
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, 0.28f), V(0.082f, 0.066f, -0.044f)))) Stopper(b);
        }

        static void Spring(MeshBuilder b)
        {
            Fill(b, Water, WaterL);
            using (b.PushXf(V(0, 0.243f, 0))) Stopper(b);
            Tie(b, C("#4a8df0"));
            Band(b, 0.05f, 0.112f, 1.7f);
            using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, 1f, 0.22f)), V(0, 0.081f, -0.0715f))))
                Turn(b, Vector3.Zero, Drop, 12, 0, -0.017f, 0.0125f, -0.011f, 0.015f, -0.003f, 0.011f, 0.006f, 0.005f, 0.014f, 0, 0.021f);
            // (the drops on the glass, and the bubbles in it)
            for (int k = 0; k < N(7, 3); k++) b.Lump(D(2.4f * k + 0.8f) * 0.0685f + Y * (0.035f + 0.017f * k), V(0.0045f, 0.0075f, 0.0045f), WaterL, k, N(1, 0), 0f);
            for (int k = 0; k < N(4, 0); k++) b.Lump(D(1.7f * k) * 0.059f + Y * (0.05f + 0.028f * k), 0.005f, WaterL, k, 1, 0f);
        }

        static void Starry(MeshBuilder b)
        {
            Fill(b, Dusk, DuskL);
            using (b.PushXf(V(0, 0.243f, 0))) Stopper(b);
            Tie(b, Silver);
            // the lights: curtains that hang in the water just under the glass, bright below, fading up into the dusk
            b.Use(Shine);
            int n = N(26, 12);
            for (int q = 0; q < 2; q++)
            {
                Vector3[] lo = new Vector3[n + 1], hi = new Vector3[n + 1], top = new Vector3[n + 1];
                for (int j = 0; j <= n; j++)
                {
                    float a = 0.2f + q * Mathf.Pi + 2.7f * j / n, y = (q == 0 ? 0.05f : 0.085f) + 0.014f * Mathf.Sin(3.1f * a + q) + 0.007f * Mathf.Sin(7f * a);
                    lo[j] = D(a) * 0.0615f + Y * y; hi[j] = D(a) * 0.0619f + Y * (y + 0.02f); top[j] = D(a) * 0.0615f + Y * Mathf.Min(0.146f, y + 0.05f + 0.008f * Mathf.Sin(9f * a));
                }
                var c = Lights[q]; var fade = c.Lerp(DuskL, 0.6f);
                for (int j = 0; j < n; j++)
                {
                    var o = (lo[j] + lo[j + 1]) * 0.5f; o.Y = 0f; o = o.Normalized();
                    b.Quad(lo[j], lo[j + 1], hi[j + 1], hi[j], j % 2 == 0 ? c : Tone(c, 0.12f), o);
                    b.Quad(hi[j], hi[j + 1], top[j + 1], top[j], fade, o);
                }
            }
            for (int k = 0; k < 13; k++) b.Lump(D(2.4f * k + 0.4f) * 0.0625f + Y * (0.024f + 0.0098f * k), k % 3 == 0 ? 0.005f : 0.0034f, Star, k, 0, 0f);
            b.Use(Mat.Toon);
            // the silver star on its string
            Rod(b, 0.0022f, Silver, V(0.004f, 0.206f, -0.032f), V(0.012f, 0.185f, -0.05f), V(0.012f, 0.168f, -0.068f));
            using (b.Of(Finish.Metal)) Pointed(b, V(0.012f, 0.148f, -0.074f), 0.021f, Silver);
        }

        // ---------------------------------------------------------------- what they are made of

        /// <summary>The bottle itself, last: the glass is seen through.</summary>
        static void Glazed(MeshBuilder b, Material glass)
        {
            using (b.Of(Finish.Gloss)) Turn(b, Vector3.Zero, Rim, 16, 0.0235f, 0.25f, 0.031f, 0.254f, 0.032f, 0.264f, 0.027f, 0.27f, 0.0215f, 0.271f, 0.0205f, 0.262f);
            b.Use(glass);
            Turn(b, Vector3.Zero, Colors.White, 20, 0, 0.004f, 0.05f, 0, 0.064f, 0.008f, 0.068f, 0.03f, 0.068f, 0.13f, 0.062f, 0.158f, 0.04f, 0.186f, 0.026f, 0.204f, 0.0235f, 0.25f);
            b.Use(Mat.Toon);
        }

        /// <summary>Water up to the shoulder.</summary>
        static void Fill(MeshBuilder b, Color water, Color top)
        {
            using var _ = b.Of(Finish.Gloss);
            Turn(b, Vector3.Zero, water, 20, 0, 0.012f, 0.05f, 0.012f, 0.06f, 0.03f, 0.06f, 0.128f, 0.0545f, 0.154f, 0.045f, 0.168f);
            Turn(b, Vector3.Zero, top, 20, 0.045f, 0.168f, 0, 0.169f);
        }

        static void Stopper(MeshBuilder b)
        {
            using var _ = b.Of(Finish.Wood);
            Turn(b, Vector3.Zero, Cork, 12, 0, 0, 0.02f, 0, 0.0225f, 0.022f, 0.027f, 0.03f, 0.0275f, 0.046f, 0.024f, 0.05f, 0, 0.05f);
            for (int k = 0; k < N(5, 0); k++) b.Lump(D(1.3f * k) * 0.026f + Y * (0.033f + 0.003f * (k % 3)), 0.003f, Tone(Cork, -0.3f), k, 0, 0f);
        }

        /// <summary>The string round the neck.</summary>
        static void Tie(MeshBuilder b, Color c)
        {
            using var _ = b.Of(Finish.Cloth);
            for (int k = 0; k < N(3, 1); k++) Turn(b, Y * (0.206f + 0.0065f * k), Tone(c, -0.05f * k), 14, 0.0275f, -0.004f, 0.034f, 0, 0.0275f, 0.004f);
        }

        /// <summary>A paper label round the front, a little off the glass.</summary>
        static void Band(MeshBuilder b, float y0, float y1, float wide)
        {
            using var _ = b.Of(Finish.Cloth);
            int n = N(8, 5);
            Vector3 At(int j, float y) { float a = ((float)j / n - 0.5f) * wide; return V(Mathf.Sin(a) * 0.0705f, y, -Mathf.Cos(a) * 0.0705f); }
            Vector3[] low = new Vector3[n + 1], high = new Vector3[n + 1];
            for (int j = 0; j <= n; j++) { low[j] = At(j, y0); high[j] = At(j, y1); }
            for (int j = 0; j < n; j++) { var o = low[j] + low[j + 1]; o.Y = 0f; b.Quad(low[j], low[j + 1], high[j + 1], high[j], Label, o.Normalized()); }
            if (!Rich) return;
            Rod(b, 0.0022f, LabelRim, low); Rod(b, 0.0022f, LabelRim, high);
        }

        /// <summary>A five-pointed star, thickest in the middle, seen from both sides.</summary>
        static void Pointed(MeshBuilder b, Vector3 c, float r, Color col)
        {
            Vector3 P(int k) { float a = Mathf.Pi * k / 5f, q = k % 2 == 0 ? r : r * 0.45f; return c + V(Mathf.Sin(a) * q, Mathf.Cos(a) * q, 0f); }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 10; k++)
                {
                    Vector3 m = c + V(0, 0, s * 0.004f), p = P(k), q = P((k + 1) % 10);
                    b.Fan(Tone(col, k % 2 == 0 ? 0f : -0.1f), V(0, 0, s), [m, p, q]);
                }
        }
    }
}
