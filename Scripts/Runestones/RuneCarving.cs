// What the masons cut round a stone's rune and what has gathered about it since (sketched in tools/blender_sketch/marketlook.py,
// VIEW stone): a sunk frame, a plait of two strands down either side of the face, a pair of spirals over it. On the green
// ones ivy up a flank, flagstones to stand on, candle ends and a bowl of flowers somebody has left.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Runestones.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Runestones
{
    static class RuneCarving
    {
        /// <summary>The carving on the face, in the stone's frame before its lean; edge gives the face's half width and its middle at a
        /// height (it narrows and bends), z where the face lies.</summary>
        public static void Face(MeshBuilder b, RuneStone s, Color rock, Func<float, (float Half, float Mid)> edge)
        {
            float hw = Mathf.Max(0.032f, s.RuneScale * 0.12f), wide = 0f, tall = 0f, low = 9f;
            foreach (var st in s.Rune.Strokes)
                for (int i = 0; i + 1 < st.Length; i += 2) { wide = Mathf.Max(wide, Mathf.Abs(st[i]) * s.RuneScale + hw); tall = Mathf.Max(tall, s.RuneFoot + st[i + 1] * s.RuneScale); low = Mathf.Min(low, s.RuneFoot + st[i + 1] * s.RuneScale); }
            float y0 = Mathf.Min(0.52f, low - 0.12f), y1 = Mathf.Min(s.Height - 0.62f, Mathf.Max(tall + 0.16f, s.Height - 0.95f)), z = -s.Thick;
            Color pale = rock.Lightened(0.2f), pale2 = rock.Lightened(0.1f), cut = rock.Darkened(0.45f);
            using var _ = b.Of(Finish.Stone);
            // how much room there is beside the rune for the plait
            float room = 9f;
            for (float y = y0; y <= y1; y += 0.1f) room = Mathf.Min(room, edge(y).Half - wide);
            float band = Mathf.Clamp(room - 0.05f, 0.05f, 0.13f), inset = 0.022f;
            void Line(Func<float, Vector3> at, int n, float w, Color c, float rise)
            {
                var p = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) p[i] = at(i / (float)n);
                b.Sweep(p, Same(w, n + 1), Same(rise, n + 1), c, 4, up: new[] { X });
            }
            foreach (int q in Sides)
            {
                foreach (float d in new[] { inset, inset + band }) Line(t => { float y = Mathf.Lerp(y0, y1, t); var (h, m) = edge(y); return V(m + q * (h - d), y, z - 0.001f); }, 6, 0.007f, cut, 0.004f);
                if (!Rich) continue;
                int n = Mathf.RoundToInt((y1 - y0) / 0.036f); float turns = Mathf.Pi * Mathf.Round((y1 - y0) / 0.21f);
                foreach (int k in Sides)
                    Line(t => { float y = Mathf.Lerp(y0 + 0.02f, y1 - 0.02f, t), a = t * turns; var (h, m) = edge(y); return V(m + q * (h - inset - band / 2f) + k * (band / 2f - 0.02f) * Mathf.Sin(a), y, z - 0.004f - 0.007f * Mathf.Max(0f, Mathf.Cos(a) * k)); }, n, 0.0135f, k > 0 ? pale : pale2, 0.011f);
            }
            foreach (float y in new[] { y0, y1 }) { var (h, m) = edge(y); Line(t => V(m + (h - inset) * (t * 2f - 1f), y, z - 0.001f), 1, 0.007f, cut, 0.004f); }
            float up = y1 + 0.14f;
            if (Rich && up < s.Height - 0.55f) foreach (int q in Sides) b.Scroll(V(edge(up).Mid + q * 0.1f, up, z), X * q, Y, 0.08f, 0.012f, 4.4f, 1.2f, 0.011f, pale, 18, 4);
        }

        /// <summary>A crust of lichen at c on a face (u along it, n out of it): a ragged patch, paler at its middle, a
        /// smaller one by it.</summary>
        public static void Lichen(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float r, Color col, Color rock, int seed)
        {
            u = u.Normalized(); var v = n.Cross(u);
            void Patch(Vector3 o, float q, Color k, float up, int sd)
            {
                var pts = new Vector3[9];
                for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 9f, w = q * (0.72f + 0.5f * H(sd, i)); pts[i] = o + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * w + n * up; }
                b.Fan(k, n, pts);
            }
            Patch(c, r, rock.Lerp(col, 0.55f), 0.003f, seed);
            Patch(c + u * r * 0.1f, r * 0.6f, rock.Lerp(col, 0.8f), 0.005f, seed + 40);
            Patch(c + (u * (H(seed, 91) - 0.5f) + v * (H(seed, 92) - 0.5f)) * r * 3.4f, r * 0.42f, rock.Lerp(col, 0.65f), 0.003f, seed + 80);
        }

        /// <summary>What lies about a green stone, in its frame without the lean.</summary>
        public static void About(MeshBuilder b, RuneStone s, Color rock)
        {
            float T = s.Thick, W = s.Width;
            int seed = s.Seed & 0x3ff;
            float h1 = Faceted.H(s.Seed, 611), h2 = Faceted.H(s.Seed, 612);
            // flags before it, level with the grass
            foreach (var (x, z, w, d) in new[] { (-0.36f, -0.64f, 0.6f, 0.5f), (0.32f, -0.62f, 0.62f, 0.54f), (0.02f, -1.14f, 0.74f, 0.44f), (-0.56f, -1.1f, 0.3f, 0.36f), (0.63f, -1.12f, 0.34f, 0.4f) })
                using (b.Of(Finish.Stone)) using (b.PushXf(new Transform3D(new Basis(Y, (H(seed, (int)(x * 40f)) - 0.5f) * 0.2f), V(x, -0.03f, z - T)))) b.RoundBox(Vector3.Zero, V(w, 0.1f, d), 0.03f, Vary(rock, seed, (int)(z * 30f + x * 7f), 0.16f).Lerp(BuildingMesher.MossDark, 0.14f), N(2, 1));
            if (!Rich) return;
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Tau * i / 9f + H(seed, 70 + i); if (Mathf.Sin(a) < -0.5f) continue;
                Tuft(b, V(Mathf.Cos(a) * (W + 0.12f), -0.02f, Mathf.Sin(a) * (T + 0.14f)), 0.26f + 0.16f * H(seed, 80 + i), seed + i);
            }
            int side = h1 < 0.5f ? -1 : 1;
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, s.Lean + side * 0.055f), V(side * (W - 0.02f), 0, 0.02f))))
                BuildingMesher.Vine(b, q => (V(0, 0, Mathf.Clamp(q * 0.6f, -T, T)), Vector3.Back * -side, X * side), 0f, 0f, s.Height * (0.46f + 0.24f * h2), seed, (q, _) => Mathf.Abs(q) < T * 2f, -1f, s.Height * (0.56f + 0.24f * h2), 0f, false);
            if (h2 > 0.35f)
                foreach (var (x, z, h) in new[] { (-0.62f, -0.2f, 0.2f), (-0.5f, -0.27f, 0.13f), (-0.71f, -0.31f, 0.09f) })
                {
                    var p = V(x * -side, 0.02f, z - T);
                    Turn(b, p, Palette.Hex("#f6ecd2"), 9, 0.06f, 0, 0.048f, 0.012f, 0.044f, h * 0.7f, 0.047f, h * 0.75f, 0.04f, h, 0.03f, h + 0.008f, 0, h - 0.01f);
                    b.Beam(p + Y * (h - 0.01f), p + Y * (h + 0.03f), 0.007f, 0.007f, Palette.Ink);
                }
            if (h1 > 0.3f)
            {
                var p = V(0.56f * side * -1f + (h2 > 0.35f ? 1.12f * side : 0f), 0.02f, -T - 0.3f);
                using (b.Of(Finish.Clay)) Turn(b, p, Palette.Hex("#c96f45"), 14, 0.07f, 0, 0.085f, 0.02f, 0.15f, 0.07f, 0.16f, 0.11f, 0.145f, 0.105f, 0.11f, 0.07f, 0, 0.065f);
                for (int k = 0; k < 7; k++) { var d = D(k * 2.4f); BuildingMesher.Blossom(b, p + Y * 0.12f + d * 0.08f, (d * 0.4f + Y).Normalized(), 0.055f, FieldFlowers[(k + seed) % 4], k); }
            }
        }
    }
}
