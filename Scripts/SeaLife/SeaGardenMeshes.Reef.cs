// The richer half of the sea's garden, sketched in tools/blender_sketch/sealook.py: leaves folded on their rib with
// ruffled edges (kelp, weed, sea grass), plate corals in whorls, soft coral trees, rock the reef has grown over, and
// bommies: a whole garden on one rock.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;

namespace Hearthwick.SeaLife
{
    public static partial class SeaGardenMeshes
    {
        /// <summary>The plain shapes of the Lowest level: fewer leaves and rounds.</summary>
        static readonly bool Rich = !GraphicsFeature.Started.PlainShapes;
        static int N(int rich, int plain) => Rich ? rich : plain;

        static readonly Color Pale = C("#fff0e4"), RockCol = C("#7b8b94"), Crust = C("#b9829c"), Lilac = C("#8d7cb4"), Weed = C("#6f9a58"), WeedDark = C("#456f45");

        /// <summary>A leaf along pts, half its width w to a side: two halves folded on the rib, their edges ruffled. One sheet, to be
        /// drawn from both sides (SeaMat.Leaf). col(0..1) runs from its foot to its tip.</summary>
        internal static void Ribbon(MeshBuilder b, Vector3[] pts, Vector3 side, float w, float cup, float ruffle, Func<float, Color> col, int seed)
        {
            int n = pts.Length - 1;
            var g = new Vector3[n + 1, 3]; var ups = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, ww = i == n ? 0f : w * (1f - t * t * t) * Mathf.Min(1f, 1.9f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 0.86f + 0.1f))), 0.8f));
                var up = ups[i] = side.Cross((pts[Math.Min(n, i + 1)] - pts[Math.Max(0, i - 1)]).Normalized()).Normalized();
                g[i, 0] = pts[i] - side * ww + up * ww * (cup + ruffle * Mathf.Sin(i * 2.3f + seed));
                g[i, 1] = pts[i];
                g[i, 2] = pts[i] + side * ww + up * ww * (cup + ruffle * Mathf.Sin(i * 2.1f + seed * 1.7f + 2f));
            }
            b.Grid(g, Colors.White, colorAt: (i, j) => j == 1 ? col(i / (float)n).Darkened(0.16f) : col(i / (float)n), inside: (i, _) => pts[i] - ups[i]);
        }

        /// <summary>A leaf's line: out and up from its foot, then hanging over.</summary>
        static Vector3[] Frond(Vector3 foot, Vector3 way, float len, float lift, float droop, int n)
        {
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = foot + way * (len * 0.86f * Mathf.Sin(t * 1.35f)) + Up * (len * (lift * t - droop * t * t)); }
            return p;
        }

        /// <summary>A tuft of weed: leaves that lie out over the rock.</summary>
        internal static void Tuft(MeshBuilder b, Vector3 p, float s, int seed, Color? dark = null, Color? light = null)
        {
            Color c0 = dark ?? WeedDark, c1 = light ?? Weed;
            int n = N(7, 4);
            for (int j = 0; j < n; j++)
            {
                var o = D(j * Mathf.Tau / n + seed); float l = s * (0.8f + 0.4f * H(seed, j));
                Ribbon(b, new[] { p, p + (o * 0.05f + Up * 0.13f) * l, p + (o * 0.16f + Up * 0.2f) * l, p + (o * 0.28f + Up * 0.17f) * l }, Up.Cross(o).Normalized(), 0.034f * s, 0.2f, 0.1f, t => c0.Lerp(c1, t), j);
            }
        }

        static float Wave3(Vector3 d, float sd) =>
            Mathf.Sin(d.X * 3.1f + sd * 1.7f) * Mathf.Sin(d.Z * 3.7f + sd * 0.9f + d.Y * 2.1f) + 0.5f * Mathf.Sin(d.X * 6.3f + d.Y * 5.1f + sd) * Mathf.Sin(d.Z * 7.1f - sd * 2f);

        /// <summary>Reef rock: a mound that stands out in ledges and falls back under them, crusted pink and lilac, weed lying on what
        /// faces up. r: its radii; ledge: how many ledges over its height.</summary>
        internal static void ReefRock(MeshBuilder b, Vector3 c, Vector3 r, int seed, Color col, int rows, int cols, float ledge)
        {
            if (!Rich) { rows = Math.Max(4, rows / 2); cols = Math.Max(7, cols / 2); }
            float off = H(seed, 3);
            var g = new Vector3[rows + 1, cols]; var saw = new float[rows + 1, cols]; var crust = new float[rows + 1, cols];
            for (int i = 0; i <= rows; i++)
            {
                float y = 1f - 1.35f * Mathf.Pow(i / (float)rows, 1.25f), q = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(y, 0f), 2.4f)));
                for (int j = 0; j < cols; j++)
                {
                    var o = D(Mathf.Tau * j / cols); var d = new Vector3(o.X, y, o.Z);
                    float w = i == 0 ? 0f : Wave3(d, seed), s = Mathf.PosMod(y * ledge + 0.35f * w + off, 1f), k = 1f + 0.12f * w + (i > 0 ? 0.17f * (s - 0.5f) : 0f);
                    g[i, j] = c + new Vector3(o.X * q * r.X * k, y * r.Y * (1f + 0.1f * w), o.Z * q * r.Z * k);
                    saw[i, j] = s; crust[i, j] = Wave3(d * 1.3f, seed + 5);
                }
            }
            b.Grid(g, col, wrapU: true, inside: (i, _) => c - Up * r.Y * 0.2f, colorAt: (i, j) =>
            {
                int i0 = Math.Max(0, i - 1), i1 = Math.Min(rows, i + 1);
                var n = (g[i1, j] - g[i0, j]).Cross(g[i, (j + 1) % cols] - g[i, (j + cols - 1) % cols]);
                float ny = i == 0 ? 1f : Mathf.Abs(n.Y) / Mathf.Max(1e-6f, n.Length()), h = H(seed + i * 7, j), w = crust[i, j], dark = (saw[i, j] - 0.7f) * 0.62f + (h - 0.5f) * 0.1f;
                var cc = dark >= 0f ? col.Lightened(dark) : col.Darkened(-dark);
                cc = cc.Lerp(Crust, Mathf.Clamp((w - 0.1f) * 2.2f, 0f, 1f) * 0.8f).Lerp(Lilac, Mathf.Clamp((-w - 0.45f) * 2.4f, 0f, 1f) * 0.75f);
                return cc.Lerp(Weed.Darkened(0.3f * h), Mathf.Clamp((ny - 0.6f) * 3.6f, 0f, 1f) * 0.92f);
            });
        }

        /// <summary>Plate coral: thin saucers with wavy, pale rims, one over the other round a foot.</summary>
        public static Mesh Plates(int seed) => Make(b =>
        {
            b.Limb(new Vector3[] { new(0, -0.05f, 0), new(0.03f, 0.3f, 0.02f), new(0, 0.7f, 0) }, new[] { 0.16f, 0.1f, 0.07f }, T(-0.4f), 6, 0.6f, seed);
            int m = N(16, 9);
            var prof = new Vector2[] { new(0.12f, -0.06f), new(0.55f, -0.012f), new(0.92f, 0.058f), new(1f, 0.092f), new(0.965f, 0.108f), new(0.88f, 0.09f), new(0.5f, 0.03f), new(0f, 0f) };
            for (int k = 0; k < N(5, 3); k++)
            {
                float a = k * 2.2f + seed, r = 0.62f - 0.085f * k; var c = D(a) * r * 0.32f + Up * (0.16f + 0.15f * k); var g = new Vector3[prof.Length, m];
                for (int i = 0; i < prof.Length; i++)
                    for (int j = 0; j < m; j++)
                    {
                        float rr = prof[i].X, q = Mathf.Tau * j / m;
                        g[i, j] = c + D(q) * (r * rr * (1f + 0.12f * rr * Mathf.Sin(j * 1.7f + k))) + Up * (prof[i].Y * 1.6f + 0.045f * rr * rr * Mathf.Sin(q * 4f + k));
                    }
                float shade = 0.05f * k;
                b.Grid(g, Colors.White, wrapU: true, inside: (i, j) => i < 3 ? g[i, j] + Up : g[i, j] - Up, colorAt: (i, j) => i < 2 ? T(-0.42f) : i == 2 ? T(-0.2f) : i is 3 or 4 ? Pale : j % 2 == 0 ? T(-shade) : T(-0.16f - shade));
            }
        });

        /// <summary>A soft coral: a thick pale stem, arms that end in heads of knobs.</summary>
        public static Mesh SoftTree(int seed) => Make(b =>
        {
            var stem = paint is Color p ? p.Lerp(C("#fff6ee"), 0.6f) : Foliage.Tint(Colors.White).Lerp(new Color(1f, 1f, 1f, 0.5f), 0.5f);
            b.Limb(new Vector3[] { new(0, -0.04f, 0), new(0.02f, 0.22f, 0), new(-0.01f, 0.46f, 0.01f), new(0, 0.62f, 0) }, new[] { 0.1f, 0.075f, 0.065f, 0.04f }, stem, N(8, 5), 0.8f, seed);
            int arms = N(8, 5);
            for (int k = 0; k < arms; k++)
            {
                float y = 0.26f + 0.4f * k / arms, l = 0.27f - 0.14f * k / arms; var o = D(k * 2.4f + seed); var q = Up * (y + 0.13f) + o * l;
                b.Limb(new[] { Up * y, Up * (y + 0.03f) + o * l * 0.6f, q }, new[] { 0.036f, 0.029f, 0.022f }, stem, 4, 0.8f, seed + k);
                Knobs(b, q, 0.055f, N(5, 2), seed + k);
            }
            Knobs(b, new(0, 0.68f, 0), 0.066f, N(6, 3), seed + 20);
        });

        static void Knobs(MeshBuilder b, Vector3 q, float r, int n, int seed)
        {
            for (int j = 0; j < n; j++)
            {
                bool top = j == n - 1;
                b.Lump(q + D(j * Mathf.Tau / Math.Max(1, n - 1) + seed) * (top ? 0f : r) + Up * r * (top ? 1.15f : 0.5f), r * 0.95f, T(-0.22f * H(seed, j)), seed + j, 0, 0.16f, 0.6f, 0.16f);
            }
        }

        /// <summary>A bommie: a garden on one rock some 3 m across and 2.7 m high, corals of every kind each at its own height, weed on
        /// its ledges. deep: what grows without the sun, sponges, fans and sea lanterns. In colours of its own.</summary>
        public static Mesh Bommie(int seed, bool deep = false) => Make(b =>
        {
            var rock = deep ? C("#5d6b7c") : RockCol;
            ReefRock(b, new(0, 0.1f, 0), new(1.5f, 1.35f, 1.3f), seed, rock, 14, 24, 3f);
            ReefRock(b, new(0.32f, 0.9f, 0.05f), new(0.85f, 1.25f, 0.75f), seed + 1, rock.Lightened(0.05f), 10, 17, 2.6f);
            ReefRock(b, new(-1.35f, 0f, 0.55f), new(0.75f, 0.75f, 0.7f), seed + 2, rock.Darkened(0.06f), 8, 14, 2f);
            ReefRock(b, new(1.35f, 0f, -0.65f), new(0.7f, 0.85f, 0.65f), seed + 3, rock, 8, 14, 2f);
            Color Pick(Color[] a, int k) => a[(seed + k) % a.Length];
            int n = 0;
            void Put(float x, float y, float z, float tx, float tz, float s, Color col, Func<Mesh> plant)
            {
                var way = new Vector3(tz, 1f, tx).Normalized();
                using (b.PushXf(new Transform3D(new Basis(new Quaternion(Vector3.Up, way)) * new Basis(Vector3.Up, H(seed, 70 + n++) * Mathf.Tau) * Basis.FromScale(Vector3.One * s), new Vector3(x, y, z)))) Into(b, col, plant);
            }
            if (deep)
            {
                Color glow = Pick(new[] { C("#7ff6ea"), C("#b9a0ff"), C("#8fc4ff") }, 0), warm = Pick(new[] { C("#ff9a7a"), C("#ff8ac0") }, 0);
                Put(0.3f, 2.05f, 0.05f, 0f, 0f, 1.2f, glow, () => Lantern(seed + 30));
                Put(1.0f, 1.3f, 0.6f, 0.4f, 0.3f, 1f, C("#c8a8f0"), Tubes);
                Put(-0.7f, 1.05f, 0.7f, 0.3f, -0.2f, 1.1f, Pick(FanTints, 0), Fan);
                Put(-1.35f, 0.66f, 0.55f, 0f, 0f, 0.8f, glow, () => Lantern(seed + 31));
                Put(1.4f, 0.8f, -0.7f, -0.1f, 0.2f, 1.1f, Pick(SoftTints, 0), () => SoftTree(seed));
                Put(0.2f, 0.85f, 1.2f, 0.2f, 0f, 1f, warm, SeaPen);
                Put(-0.5f, 1.15f, -0.75f, -0.3f, 0f, 1.2f, C("#e88c8c"), Tubes);
                Put(0.75f, 0.9f, -1.0f, -0.4f, 0f, 1.1f, Pick(SoftTints, 2), Anemone);
                return;
            }
            Put(0.3f, 2.05f, 0.05f, 0f, 0f, 1.35f, Pick(CoralTints, 0), () => Branching(seed));
            Put(1.05f, 1.22f, 0.6f, 0.2f, 0.25f, 0.85f, Pick(CoralTints, 1), () => Plates(seed));
            Put(-0.75f, 0.98f, 0.75f, 0.4f, -0.3f, 1f, Pick(new[] { C("#8fbf6a"), C("#e8b04e") }, 0), Brain);
            Put(-0.6f, 1.12f, -0.5f, -0.2f, -0.3f, 1.1f, Pick(new[] { C("#f0cf40"), C("#b080e0") }, 0), Tubes);
            Put(1.4f, 0.76f, -0.7f, -0.1f, 0.15f, 1.15f, Pick(SoftTints, 0), () => SoftTree(seed));
            Put(-0.1f, 1.02f, -0.95f, -0.35f, 0f, 1.15f, Pick(FanTints, 0), Fan);
            Put(-1.4f, 0.66f, 0.6f, 0.1f, -0.12f, 1.2f, Pick(SoftTints, 1), Anemone);
            Put(0.15f, 0.72f, 1.28f, 0.3f, 0f, 0.6f, Pick(CoralTints, 3), () => Plates(seed + 2));
            if (Rich)
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.05f + 0.6f;
                    Tuft(b, D(a) * (1.1f + 0.2f * (k % 2)) + Up * (0.75f + 0.12f * (k % 3)), 1.3f, seed + k);
                }
        });
    }
}
