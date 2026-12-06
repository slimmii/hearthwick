// The summit cairns: on every peak of the mountains stands a heap of flat stones under snow, with a pole in it and a
// pennant in the peak's own colour, so a summit is seen from below and whoever gets there knows it. Sketched in
// tools/blender_sketch/summit.py.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public sealed partial class WorldDecor
    {
        const float CairnPole = 2.7f;
        static readonly Color[] Pennants = { Palette.Hex("#d9553f"), Palette.Hex("#f2c14e"), Palette.Hex("#3b97b3"), Palette.Hex("#7a5ac8"), Palette.Hex("#3f9a5a"), Palette.Hex("#e07a3a") };

        /// <summary>The colour of a peak's pennant.</summary>
        public static Color PennantOf(Peak p) => Pennants[p.Index % Pennants.Length];

        void Summits()
        {
            foreach (var pk in WorldLayout.Peaks)
            {
                var b = new MeshBuilder();
                float y = world.HF.Height(pk.At.X, pk.At.Z);
                // (turned by the peak's place among them, so no two stand alike)
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, pk.Index * 1.9f), new Vector3(pk.At.X, y - 0.04f, pk.At.Z))))
                    Cairn(b, pk.Index + 1, pk.Index % Pennants.Length);
                var mi = b.ToInstance("Cairn_" + pk.Index);
                mi.VisibilityRangeEnd = 420f;
                AddChild(mi);
                shapes.Cylinder(pk.At.X, y, pk.At.Z, 0.62f, 1.25f);
            }
        }

        /// <summary>A cairn about the origin, its pennant blown out to +x.</summary>
        public static void Cairn(MeshBuilder b, int seed, int pennant)
        {
            var rnd = new Random(seed);
            float R(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
            Color stone = NatureMeshes.Stone, snow = NatureMeshes.Snow;
            Func<Vector3, Color> SnowOn(Color st) => fn => fn.Y > 0.62f ? snow : st;
            // the heap: flat stones, each smaller than the one under it and a little off its middle
            float y = 0f;
            var slabs = new[] { (0.7f, 0.2f), (0.58f, 0.18f), (0.47f, 0.17f), (0.37f, 0.15f), (0.27f, 0.13f) };
            for (int i = 0; i < slabs.Length; i++)
            {
                var (r, h) = slabs[i];
                var st = i % 2 != 0 ? stone.Lightened(R(0f, 0.05f)) : stone.Darkened(R(0.02f, 0.1f));
                float ox = R(-0.06f, 0.06f), oz = R(-0.06f, 0.06f);
                b.Lump(new Vector3(ox, y + h, oz), new Vector3(r, h, r * R(0.82f, 1f)), st, seed * 17 + i, i > 3 ? 0 : 1, 0.12f, shade: 0.1f, colorAt: SnowOn(st), box: 0.62f);
                y += h * 1.7f;
            }
            // stones fallen from it, lying round its foot
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + R(0f, 0.6f), d = R(0.8f, 1.02f), r = R(0.16f, 0.26f);
                var st = stone.Darkened(R(0f, 0.1f));
                b.Lump(new Vector3(Mathf.Cos(a) * d, r * 0.5f, Mathf.Sin(a) * d), new Vector3(r, r * 0.7f, r * 0.85f), st, seed * 17 + 10 + i, 0, 0.2f, shade: 0.1f, colorAt: SnowOn(st));
            }
            // the pole stands in the heap, leaning a little; a knob on top
            var top = new Vector3(0.1f, CairnPole, 0.05f);
            b.Limb(new[] { new Vector3(0, 0.9f, 0), new Vector3(top.X * 0.5f, CairnPole * 0.55f, top.Z * 0.5f), top }, new[] { 0.045f, 0.04f, 0.032f }, Palette.Wood.Darkened(0.1f), 6, seed: seed);
            b.Lump(top + new Vector3(0, 0.03f, 0), 0.06f, Palette.Hex("#f2c14e"), seed + 3, 0, 0.05f, shade: 0.1f);
            // the pennant: a long triangle with a notch, blown out to +x, sagging
            void Cloth(Vector3 p, Vector3 q, Vector3 r, Color c)
            {
                var n = (q - p).Cross(r - p).Normalized();
                b.Triangle(p, q, r, c, n);
                b.Triangle(p, q, r, c.Darkened(0.15f), -n);
            }
            var col = Pennants[pennant % Pennants.Length];
            float y0 = CairnPole - 0.06f, y1 = CairnPole - 0.56f;
            Vector3 a0 = new(top.X, y0, top.Z), a1 = new(top.X, y1, top.Z);
            Vector3 m0 = new(top.X + 0.55f, y0 - 0.12f, top.Z + 0.1f), m1 = new(top.X + 0.55f, y1 + 0.02f, top.Z + 0.1f);
            Vector3 t0 = new(top.X + 1.12f, y0 - 0.3f, top.Z - 0.04f), t1 = new(top.X + 1.12f, y1 + 0.02f, top.Z - 0.04f), notch = new(top.X + 0.9f, (y0 + y1) * 0.5f - 0.1f, top.Z + 0.02f);
            Cloth(a0, a1, m1, col); Cloth(a0, m1, m0, col); Cloth(m0, m1, notch, col); Cloth(m0, notch, t0, col); Cloth(m1, t1, notch, col);
            // two rags lower down the pole
            for (int i = 0; i < 2; i++)
            {
                var c = Pennants[(pennant + 2 + i * 2) % Pennants.Length];
                float yy = 2f - i * 0.3f, px = top.X * yy / CairnPole, pz = top.Z * yy / CairnPole;
                Cloth(new Vector3(px, yy, pz), new Vector3(px, yy - 0.2f, pz), new Vector3(px + 0.34f, yy - 0.16f - 0.04f * i, pz + 0.05f), c);
            }
        }
    }
}
