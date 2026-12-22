// The summit cairns: on every peak of the mountains stands a heap of flat stones under snow, with a pole in it and a
// pennant in the peak's own colour, so a summit is seen from below and whoever gets there knows it. Sketched in
// tools/blender_sketch/summit.py and
// fieldlook.py (cairn).
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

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

        /// <summary>A cairn about the origin, its pennant blown out to +x: a heap of flat stones under snow, the pole in it with a gilt sun
        /// and a pair of horns, lines of flags down to stones round about, a stone carved with a mountain, a lantern.</summary>
        public static void Cairn(MeshBuilder b, int seed, int pennant)
        {
            Color snow = NatureMeshes.Snow;
            Func<Vector3, Color> SnowOn(Color st) => fn => fn.Y > 0.55f ? snow : st;
            Vector3 O(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
            float H(int s, int k) => Faceted.H(s, k);
            Color Grey(int k) => PropMeshes.StoneOf(seed * 3, k, null, 0f);
            Vector3 X = Vector3.Right, Y = Vector3.Up;

            // the heap: slabs of all sizes, each a little off the one under it, snow on their ledges
            float y = 0f; int slab = 0;
            using (b.Of(Finish.Stone))
            {
                foreach (var (r, h) in new[] { (0.74f, 0.13f), (0.66f, 0.1f), (0.62f, 0.13f), (0.54f, 0.09f), (0.5f, 0.12f), (0.41f, 0.1f), (0.36f, 0.11f), (0.28f, 0.09f), (0.22f, 0.1f) })
                {
                    int i = slab++, m = Fittings.Rich ? 9 : 6; var st = Grey(i);
                    var o = new Vector3(0.09f * (H(seed, i + 40) - 0.5f), y, 0.09f * (H(seed, i + 60) - 0.5f));
                    var g = new Vector3[5, m];
                    int k = 0;
                    foreach (var (q, up) in new[] { (0.93f, 0f), (1f, h * 0.3f), (1f, h * 1.2f), (0.9f, h * 1.55f), (0f, h * 1.6f) })
                    {
                        for (int j = 0; j < m; j++) g[k, j] = o + O(Mathf.Tau * j / m + i) * (r * q * (0.82f + 0.34f * H(seed * 7 + i, j))) + Y * (up + 0.02f * H(i, j));
                        k++;
                    }
                    for (int j = 0; j < m; j++)
                    {
                        int j1 = (j + 1) % m; var side = O(Mathf.Tau * (j + 0.5f) / m + i); bool white = i > 6 || H(i + seed, j) < 0.75f; var c = (j & 1) == 0 ? st : st.Darkened(0.06f);
                        b.Fan(c.Darkened(0.2f), side - Y, [g[0, j], g[0, j1], g[1, j1], g[1, j]]);
                        b.Fan(c, side, [g[1, j], g[1, j1], g[2, j1], g[2, j]]);
                        b.Fan(white ? snow : c.Lightened(0.1f), side + Y, [g[2, j], g[2, j1], g[3, j1], g[3, j]]);
                        b.Fan(white ? snow : c.Lightened(0.05f), Y, [g[3, j], g[3, j1], g[4, j]]);
                    }
                    y += h * 1.5f;
                }
                // stones fallen from it, lying round its foot
                for (int i = 0; i < 6; i++)
                {
                    float r = 0.13f + 0.1f * H(seed + 3, i);
                    b.Lump(O(i * 1.07f + 0.4f) * (0.85f + 0.25f * H(seed + 4, i)) + Y * (r * 0.45f), new Vector3(r, r * 0.7f, r * 0.85f), Grey(i + 20), seed * 17 + i, Fittings.Rich ? 1 : 0, 0.2f, shade: 0.1f, colorAt: SnowOn(Grey(i + 20)));
                }
            }

            // the pole, roped where it stands in the heap; a gilt sun and a wild goat's horns on it
            var top = new Vector3(0.1f, CairnPole, 0.05f); var foot = Y * 0.9f;
            using (b.Of(Finish.Wood)) b.Limb(new[] { foot, foot.Lerp(top, 0.55f) - X * 0.02f, top }, new[] { 0.055f, 0.046f, 0.036f }, Palette.Wood.Darkened(0.1f), 7, seed: seed);
            Vector3 OnPole(float h) => new(top.X * h / CairnPole, h, top.Z * h / CairnPole);
            Color gold = Palette.Gold, rope = Palette.Hex("#c9ab78");
            using (b.Of(Finish.Metal))
            {
                foreach (float h in new[] { 1.55f, 2.1f }) PropMeshes.Turn(b, OnPole(h), Fittings.Brass, 9, 0.058f, -0.03f, 0.068f, 0f, 0.058f, 0.03f);
                PropMeshes.Turn(b, top, gold, 8, 0.045f, -0.02f, 0.055f, 0.04f, 0.035f, 0.1f);
                var s0 = top + Y * 0.2f; b.Sphere(s0, 0.11f, gold, 7, 11);
                for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; var d = X * Mathf.Cos(a) + Y * Mathf.Sin(a); b.Limb(s0 + d * 0.09f, s0 + d * (k % 2 == 0 ? 0.28f : 0.2f), 0.026f, 0.003f, gold, 4); }
            }
            if (Fittings.Rich) for (int k = 0; k < 4; k++) PropMeshes.Ring(b, OnPole(1.28f + 0.036f * k) , 0.06f, 0.018f, rope, 9, 5);
            foreach (int s in PropMeshes.Sides)
            {
                var p = new Vector3[8]; var w = new float[8];
                for (int i = 0; i < 8; i++) { float t = i / 7f * 2.5f; p[i] = top - Y * 0.16f + new Vector3(s * (0.05f + 0.3f * Mathf.Sin(t * 0.8f)), 0.13f * Mathf.Sin(t * 1.6f) - 0.05f * t, 0.04f * t); w[i] = 0.05f * (1f - i / 8.4f) * (1f + 0.12f * (i & 1)); }
                b.Sweep(p, w, w, Palette.Hex("#e6d6b4"), 6);
            }

            // the pennant: a long swallow-tail in the peak's colour that ripples in the wind
            var col = Pennants[pennant % Pennants.Length];
            const int cols = 11; var cloth = new Vector3[4, cols + 1];
            for (int j = 0; j <= cols; j++)
            {
                float u = j / (float)cols, len = 1.45f;
                for (int i = 0; i < 4; i++)
                {
                    float v = i switch { 0 => -1f, 1 => -0.3f, 2 => 0.3f, _ => 1f }, cut = j == cols && i is 1 or 2 ? 0.16f : 0f;
                    cloth[i, j] = new Vector3(top.X + len * (u - (j == cols ? cut : 0f)), CairnPole - 0.42f + (0.24f - 0.09f * u) * v - 0.14f * u * u + 0.03f * Mathf.Sin(7f * u), top.Z + 0.1f * Mathf.Sin(6f * u) * (0.3f + u));
                }
            }
            Vector3[,] Band(int i) { var g = new Vector3[2, cols + 1]; for (int j = 0; j <= cols; j++) { g[0, j] = cloth[i, j]; g[1, j] = cloth[i + 1, j]; } return g; }
            using (b.Of(Finish.Cloth))
                for (int i = 0; i < 3; i++) { var c = i == 1 ? Fittings.Cream : col; var g = Band(i); b.Grid(g, c, inside: (p, q) => g[p, q] + Vector3.Back, doubleSided: true, backColorAt: (_, _) => c.Darkened(0.1f)); }

            // lines of flags from the pole down to stones round about
            for (int k = 0; k < 4; k++)
            {
                var way = O(0.5f + k * 1.57f); Vector3 q0 = OnPole(2.2f), e = way * 2.45f + Y * 0.12f; var grey = Grey(k + 30);
                using (b.Of(Finish.Stone)) b.Lump(e - Y * 0.03f, new Vector3(0.2f, 0.15f, 0.17f), grey, seed * 5 + k, Fittings.Rich ? 1 : 0, 0.2f, colorAt: SnowOn(grey));
                Vector3 At(float t) => q0.Lerp(e, t) - Y * (0.5f * t * (1f - t));
                var line = new Vector3[Fittings.Rich ? 13 : 5];
                for (int i = 0; i < line.Length; i++) line[i] = At(i / (line.Length - 1f));
                b.Tube(line, 0.01f, rope, 3, false);
                var across = way.Cross(Y);
                for (int i = 0; i < 9; i++)
                {
                    Vector3 p = At(0.07f + 0.1f * i), q = At(0.07f + 0.1f * i + 0.076f); var c = Pennants[(i + k + pennant) % Pennants.Length]; if ((i + k) % 5 == 3) c = Fittings.Cream;
                    float sway = 0.06f * Mathf.Sin(i * 2f + k) + 0.04f; var g = new Vector3[3, 3];
                    for (int m = 0; m < 3; m++) for (int n = 0; n < 3; n++) g[m, n] = p.Lerp(q, n / 2f) - Y * (0.105f * m) + across * (sway * m * m * 0.25f + (n == 1 ? 0.02f * m : 0f)) + X * (0.012f * m * m);
                    using (b.Of(Finish.Cloth)) b.Grid(g, c, inside: (m, n) => g[m, n] - across, doubleSided: true, backColorAt: (_, _) => c.Darkened(0.08f));
                }
            }
            if (!Fittings.Rich) return;
            // a stone leaning on the heap with a mountain cut in it, a lantern somebody left
            using (b.PushXf(new Transform3D(new Basis(X, -0.2f), new Vector3(-0.1f, 0, -0.86f))))
            using (b.Of(Finish.Stone))
            {
                var st = Grey(0).Darkened(0.05f); var cut = st.Lightened(0.42f);
                b.RoundBox(Y * 0.3f, new Vector3(0.5f, 0.64f, 0.12f), 0.05f, st, 2);
                Vector3[] m = { new(-0.17f, 0.2f, -0.062f), new(-0.04f, 0.43f, -0.062f), new(0.03f, 0.33f, -0.062f), new(0.08f, 0.4f, -0.062f), new(0.18f, 0.2f, -0.062f) };
                for (int i = 0; i < 4; i++) b.Beam(m[i], m[i + 1], 0.026f, 0.014f, cut);
                b.Sphere(new Vector3(0.13f, 0.5f, -0.06f), 0.028f, gold, 5, 8);
                b.Lump(new Vector3(0, 0.62f, 0), new Vector3(0.26f, 0.05f, 0.08f), snow, seed, 1, 0.1f, box: 0.5f);
            }
            PropMeshes.Lantern(b, new Vector3(0.74f, 0f, -0.66f), 0.8f);
        }
    }
}
