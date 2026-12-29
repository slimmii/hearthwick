// The water lilies' meshes: the flower whose petals Shaders/lily.gdshader bends (a great one, fine enough to stand beside, and a
// small one for the leaves all over the lake), the golden heart the elves dance on, and the leaves that float round the great
// ones. Sketched in tools/blender_sketch/lilyelves.py; the whorls' numbers are the sketch's, and the shader is given them from here.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Moonlight.Model;

namespace Hearthwick.Moonlight
{
    public static class LilyMeshes
    {
        /// <summary>A whorl of petals: how many, how long and half as wide as, where they start (out from the middle, up), how high they
        /// lie when open (two thirds along, at the tip), how far outside the others when shut, its turn, and its colours.</summary>
        readonly record struct Whorl(int N, float Len, float Wide, float R0, float Y0, float Mid, float Tip, float Fat, float Turn, Color FootC, Color TipC, Color BackC);

        static readonly Color Pink = Palette.Hex("#f2a0bd"), Cream = Palette.Hex("#fff3ea"), Ivory = Palette.Hex("#fdf9f0");
        static readonly Whorl[] Whorls =
        {
            new(5, 0.98f, 0.20f, 0.17f, 0.03f, 0.00f, 0.06f, 0.05f, 0.1f, Palette.Hex("#dfe8c0"), Palette.Hex("#8fae62"), Palette.Hex("#5d8a48")),
            new(8, 1.00f, 0.225f, 0.15f, 0.05f, 0.03f, 0.20f, 0f, 0f, Cream, Pink, Pink),
            new(8, 0.88f, 0.20f, 0.14f, 0.07f, 0.09f, 0.33f, -0.02f, 0.39f, Ivory, Pink.Lightened(0.35f), Pink.Lightened(0.15f)),
            new(7, 0.68f, 0.16f, 0.13f, 0.09f, 0.15f, 0.42f, -0.04f, 0.2f, Ivory, Pink.Lightened(0.6f), Pink.Lightened(0.35f)),
        };

        /// <summary>The top of the heart, where an elf stands (times the lily's size).</summary>
        public const float HeartTop = 0.15f;

        /// <summary>The petals' material (one for all; main thread).</summary>
        public static ShaderMaterial NewMaterial()
        {
            var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/lily.gdshader") };
            var a = new Godot.Collections.Array(); var b = new Godot.Collections.Array();
            var foot = new Godot.Collections.Array(); var tip = new Godot.Collections.Array(); var back = new Godot.Collections.Array();
            static Vector3 V(Color c) => new(c.R, c.G, c.B);
            foreach (var w in Whorls)
            {
                a.Add(new Vector4(w.Len, w.Wide, w.R0, w.Y0)); b.Add(new Vector4(w.Mid, w.Tip, w.Fat, 0f));
                foot.Add(V(w.FootC)); tip.Add(V(w.TipC)); back.Add(V(w.BackC));
            }
            m.SetShaderParameter(Names.Of("whorl_a"), a); m.SetShaderParameter(Names.Of("whorl_b"), b);
            m.SetShaderParameter(Names.Of("foot_colour"), foot); m.SetShaderParameter(Names.Of("tip_colour"), tip); m.SetShaderParameter(Names.Of("back_colour"), back);
            m.SetShaderParameter(Names.Of("times"), new Vector4(LilyNight.Opening, LilyNight.Spread, LilyNight.Shut, LilyNight.End));
            return m;
        }

        /// <summary>A flower a metre from its middle to a tip. (Its own arrays: the shader needs a second UV, and simpler versions
        /// made of the shut bud would tear the open flower.)</summary>
        public static ArrayMesh Flower(bool great)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var ix = new List<int>();
            int rows = great ? 10 : 5, cols = great ? 5 : 3;
            for (int w = 0; w < Whorls.Length; w++)
            {
                var o = Whorls[w];
                if (!great && w == 2) continue;
                int count = great ? o.N : Math.Min(o.N, 6);
                for (int k = 0; k < count; k++)
                {
                    float az = Mathf.Tau * (k + o.Turn) / count;
                    int at = v.Count;
                    for (int i = 0; i <= rows; i++)
                        for (int j = 0; j < cols; j++)
                        {
                            float t = i / (float)rows, u = 2f * j / (cols - 1f) - 1f;
                            // (where it is shut, roughly: for whoever asks the mesh how big it is)
                            v.Add(new Vector3(Mathf.Cos(az) * 0.4f * Mathf.Sin(Mathf.Pi * t), t * o.Len, Mathf.Sin(az) * 0.4f * Mathf.Sin(Mathf.Pi * t)));
                            n.Add(Vector3.Up); c.Add(Colors.White); uv.Add(new Vector2(az, t)); uv2.Add(new Vector2(u, w));
                        }
                    for (int i = 0; i < rows; i++)
                        for (int j = 0; j < cols - 1; j++)
                        {
                            int p = at + i * cols + j;
                            ix.AddRange(new[] { p, p + 1, p + cols + 1, p, p + cols + 1, p + cols });
                        }
                }
            }
            // the heart: a cushion, and the stamens leaning out round it
            var h = new MeshBuilder { Shade = 0f, Coarse = 1 };
            Color gold = Palette.Hex("#e9b53c"), pale = Palette.Hex("#f5cf57"), amber = Palette.Hex("#f7a93a");
            h.Lathe(new Vector3(0, 0.05f, 0), new List<Vector2> { new(0.17f, 0f), new(0.20f, 0.05f), new(0.18f, 0.09f), new(0f, 0.10f) }, gold, great ? 20 : 8);
            if (great)
            {
                for (int i = 0; i < 30; i++) { float q = 0.17f * Mathf.Sqrt((i + 0.5f) / 30f), a = i * 2.4f; h.Sphere(new Vector3(Mathf.Cos(a) * q, 0.146f, Mathf.Sin(a) * q), 0.0135f, Palette.Hex("#f3cf63"), 3, 5); }
                foreach (var (count, r, tall, turn) in new[] { (24, 0.205f, 0.075f, 0f), (20, 0.19f, 0.115f, 0.5f) })
                    for (int i = 0; i < count; i++)
                    {
                        float a = Mathf.Tau * (i + turn) / count;
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var p0 = d * r + Vector3.Up * 0.08f; var p1 = p0 + d * 0.055f + Vector3.Up * tall * 0.75f; var p2 = p0 + d * 0.13f + Vector3.Up * tall;
                        h.Tube(new[] { p0, p1, p2 }, 0.010f, pale, 4, false);
                        h.Sphere(p2, 0.018f, amber, 4, 6);
                    }
            }
            foreach (var part in h.Surfaces())
            {
                var s = part.Kept();
                int at = v.Count;
                v.AddRange(s.V); n.AddRange(s.N); c.AddRange(s.C);
                for (int i = 0; i < s.V.Length; i++) { uv.Add(Vector2.Zero); uv2.Add(new Vector2(0f, 4f)); }
                foreach (int i in s.I) ix.Add(at + i);
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = n.ToArray(); arrays[(int)Mesh.ArrayType.Color] = c.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arrays[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); arrays[(int)Mesh.ArrayType.Index] = ix.ToArray();
            var mesh = new ArrayMesh { CustomAabb = new Aabb(new Vector3(-1.3f, -0.1f, -1.3f), new Vector3(2.6f, 1.4f, 2.6f)) };
            PlainMeshes.AddSurface(mesh, arrays);
            return mesh;
        }

        /// <summary>The leaves round the great lilies, round the grove's middle, y 0 the water: notched, their rims turned up and red.</summary>
        public static MeshBuilder Leaves(LilyGrove g)
        {
            var b = new MeshBuilder(Mat.Toon) { Shade = 0f, Finish = Finish.Wet };
            Color red = Palette.Hex("#b9574e");
            int k = 0;
            foreach (var l in g.Leaves)
            {
                k++;
                var green = Palette.Hex("#4a8248").Lerp(Palette.Hex("#6b9c4e"), l.Shade);
                bool rich = Fittings.Rich;
                int around = rich ? (l.R > 0.5f ? 26 : 18) : 11, rings = rich ? 5 : 3;
                var p = new Vector3(l.At.X - g.At.X, 0f, l.At.Z - g.At.Z);
                var m = new Vector3[rings, around + 1];
                for (int i = 0; i < rings; i++)
                {
                    float t = rings == 5 ? new[] { 0f, 0.5f, 0.82f, 0.95f, 1f }[i] : i / 2f;
                    float up = Mathf.Max(0f, (t - 0.8f) / 0.2f);
                    for (int j = 0; j <= around; j++)
                    {
                        float a = Mathf.Lerp(0.16f, Mathf.Tau - 0.16f, j / (float)around);
                        float notch = Mathf.Max(0f, 1f - Mathf.Abs(a - 0.16f) / 0.3f) + Mathf.Max(0f, 1f - Mathf.Abs(Mathf.Tau - 0.16f - a) / 0.3f);
                        float q = l.R * t * (1f - 0.10f * notch * t) * (1f + 0.018f * Mathf.Sin(a * 9f + k));
                        m[i, j] = p + new Vector3(Mathf.Cos(a + l.Yaw) * q, 0.008f * (k % 4) + 0.05f * l.R * up * up + 0.012f * l.R * Mathf.Sin(a * 5f + k) * t, Mathf.Sin(a + l.Yaw) * q);
                    }
                }
                b.Grid(m, green, colorAt: (i, j) => i == rings - 1 ? green.Lerp(red, 0.45f) : green.Lightened(0.16f * (1f - i / (rings - 1f)) + (j % 3 == 0 && i > 0 ? 0.07f : 0f)), inside: (i, j) => m[i, j] + Vector3.Down);
            }
            return b;
        }
    }
}
