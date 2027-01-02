// What makes the run look ridden: the grooves of all the runners that went down it before (a ribbon a groove just over the snow, darkened as the footprints
// are), and along both edges the clods of snow they threw up. They are what one sees fly by. Made off the main thread, in lengths of Long metres, put in one a
// frame. To look at only: a sled goes over them.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Sledding.Model;
using Hearthwick.World;

namespace Hearthwick.Sledding
{
    public sealed partial class SleddingFeature
    {
        const float Long = 64f;
        const int Grooves = 9;
        /// <summary>Half as far apart as a sled's runners are, half as wide as a groove is, how high over the snow it lies.</summary>
        const float Gauge = 0.22f, GrooveW = 0.085f, Over = 0.02f;
        static readonly Color Clod = Color.FromHtml("#e3e8ee");

        void Ridden()
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/footprint.gdshader") };
            mat.SetShaderParameter("fade", new Vector2(70f, 125f));
            mat.SetShaderParameter("strength", 0.85f);
            var (run, hf) = (Run, world.HF);
            for (float s = -4f; s < run.Length + 40f; s += Long)
            {
                float a = s, e = Mathf.Min(s + Long, run.Length + 40f);
                var o = run.At((a + e) * 0.5f);
                var at = new Vector3(o.X, hf.Height(o.X, o.Z), o.Z);
                MeshInstance3D Part(string name, float until)
                {
                    var n = new MeshInstance3D { Name = name, Position = at, VisibilityRangeEnd = until, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                    AddChild(n);
                    return n;
                }
                toCome.Add((Part("Grooves", 170f), new Baked(() => GrooveMesh(mat, run, hf, a, e, at)).Start()));
                toCome.Add((Part("Clods", 210f), new Baked(() => Clods(run, hf, a, e, at)).Start()));
            }
        }

        /// <summary>Where an earlier sled went: a line that wanders from side to side, and to the inside of the bends.</summary>
        static float Line(SledRun run, int k, float s) =>
            Mathf.Clamp((k - (Grooves - 1) * 0.5f) * 0.5f + 5.5f * Hearthwick.World.Noise.Fbm(s / 46f, k * 7.3f, 91, 2) + run.BendAt(s + 8f) * 55f, -SledRun.Flat - 1.2f, SledRun.Flat + 1.2f);

        static MeshBuilder GrooveMesh(Material mat, SledRun run, Heightfield hf, float from, float to, Vector3 o)
        {
            var b = new MeshBuilder(mat);
            const float step = 0.8f;
            int rows = Mathf.CeilToInt((to - from) / step) + 1;
            for (int k = 0; k < Grooves; k++)
                foreach (float g in new[] { -Gauge, Gauge })
                {
                    int l = 0, m = 0, r = 0;
                    for (int i = 0; i < rows; i++)
                    {
                        float s = Mathf.Min(to, from + i * step), d = Line(run, k, s) + g;
                        // (none over a ramp, where there are planks, nor down the wall of snow: one flies there)
                        float deep = 0.55f + 0.45f * Hearthwick.World.Noise.Fbm(s / 17f, k * 3.1f, 92, 2);
                        foreach (var p in run.Ramps) if (s > p.S - p.Length - 0.6f && s < p.S + 9f && Mathf.Abs(d) < p.HalfW + 0.5f) deep = 0f;
                        if (s > run.Leap - 1f && s < run.Leap + 12f) deep = 0f;
                        deep *= Hearthwick.World.Noise.Smooth(run.Length + 40f, run.Length + 12f, s);
                        int V(float off, float a) { var p = run.At(s, d + off); return b.Vert(new Vector3(p.X, hf.Height(p.X, p.Z) + Over, p.Z) - o, Vector3.Up, new Color(1f, 1f, 1f, a), Vector2.Zero); }
                        int l1 = V(-GrooveW, 0f), m1 = V(0f, Mathf.Clamp(deep, 0f, 1f)), r1 = V(GrooveW, 0f);
                        if (i > 0) { b.Tri(l, m, m1); b.Tri(l, m1, l1); b.Tri(m, r, r1); b.Tri(m, r1, m1); }
                        (l, m, r) = (l1, m1, r1);
                    }
                }
            return b;
        }

        static MeshBuilder Clods(SledRun run, Heightfield hf, float from, float to, Vector3 o)
        {
            var b = new MeshBuilder();
            var dice = new Random(4100 + (int)from);
            float R(float a, float c) => a + (c - a) * (float)dice.NextDouble();
            using (b.Of(Hearthwick.Art.Finish.Plain))
                for (float s = from; s < to; s += R(0.7f, 2.2f))
                {
                    int side = dice.Next(2) * 2 - 1;
                    float size = R(0.09f, 0.2f) * (dice.Next(6) == 0 ? 1.8f : 1f), d = side * R(SledRun.Flat + 0.5f, SledRun.Flat + 2.6f);
                    if (s > run.Leap - 2f && s < run.Leap + 12f) continue;
                    var p = run.At(s, d);
                    b.Lump(new Vector3(p.X, hf.Height(p.X, p.Z) + size * 0.25f, p.Z) - o, new Vector3(size * R(0.9f, 1.4f), size * 0.75f, size * R(0.8f, 1.2f)), Clod, dice.Next(10000), 0);
                }
            return b;
        }
    }
}
