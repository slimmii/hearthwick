// What a mermaid has in place of legs and clothes (CharacterRig.Mermaid; chosen at the shack on the beach, Shack/): a tail
// of scales from the waist down, its fluke and the fins at the hips (Tails), how it is coloured (TailPatterns), what is worn
// on top (MerTops, skin or scales round it; "own" keeps the clothes from land) and on the head (MerHeads; "own" keeps the
// hat). Colours come from Palette.Sea. The tail is one loft in the body's space (y = 0 at the hips, down to the root of the
// fluke), bent by the rig's chain of bones (CharacterRig.Mermaid.cs: TailJoints). Sketched in tools/blender_sketch/mermaid.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.Characters
{
    /// <summary>A tail's fins: the fluke (and what stands on the back), built in the tail's space, and the fin at a hip, built
    /// round its root.</summary>
    public sealed class MerTail : IHasId
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>(builder, fin colour, the paler edge)</summary>
        public readonly Action<MeshBuilder, Color, Color> Fluke;
        /// <summary>(builder, fin colour, edge, side -1 left / 1 right); null: none.</summary>
        public Action<MeshBuilder, Color, Color, int> Side;
        public MerTail(string id, string name, Action<MeshBuilder, Color, Color> fluke) { Id = id; Name = name; Fluke = fluke; }
    }

    /// <summary>How a tail is coloured: (look, t 0 at the waist .. 1 at the fluke, angle 0 in front) -> colour.</summary>
    public sealed class TailPattern : IHasId
    {
        public string Id { get; }
        public string Name { get; }
        public readonly Func<Appearance, float, float, Color> At;
        public TailPattern(string id, string name, Func<Appearance, float, float, Color> at) { Id = id; Name = name; At = at; }
    }

    public static partial class CharacterParts
    {
        public static readonly Registry<MerTail> Tails = new();
        public static readonly Registry<TailPattern> TailPatterns = new();
        public static readonly Registry<OutfitPart> MerTops = new();
        public static readonly Registry<Part> MerHeads = new();

        /// <summary>Where the tail begins (over the hips) and where its fluke is rooted.</summary>
        public const float TailTop = 0.085f, TailEnd = -0.88f;
        /// <summary>Where the fins at the hips are rooted (the right one; unscaled).</summary>
        public static readonly Vector3 HipFin = new(0.145f, -0.05f, 0.02f);

        static readonly Color Pearl = Palette.Hex("#fdf3ea");

        // ------------------------------------------------------------------ the tail

        // half width, half depth down its length: a little hip, then a long even taper
        static readonly (float y, float rx, float rz)[] tailKeys =
        {
            (0.085f, 0.160f, 0.123f), (0f, 0.170f, 0.131f), (-0.10f, 0.168f, 0.137f), (-0.25f, 0.145f, 0.124f), (-0.42f, 0.110f, 0.099f),
            (-0.60f, 0.075f, 0.070f), (-0.76f, 0.049f, 0.045f), (-0.88f, 0.036f, 0.028f),
        };

        internal static (float rx, float rz) TailAt(float y)
        {
            var k = tailKeys;
            if (y >= k[0].y) return (k[0].rx, k[0].rz);
            if (y <= k[^1].y) return (k[^1].rx, k[^1].rz);
            int i = 0;
            while (i < k.Length - 2 && k[i + 1].y > y) i++;
            float t = (y - k[i].y) / (k[i + 1].y - k[i].y);
            var a = k[Math.Max(0, i - 1)]; var d = k[Math.Min(k.Length - 1, i + 2)];
            return (Mathf.CubicInterpolate(k[i].rx, k[i + 1].rx, a.rx, d.rx, t), Mathf.CubicInterpolate(k[i].rz, k[i + 1].rz, a.rz, d.rz, t));
        }

        /// <summary>The tail's colour at t (0 waist .. 1 fluke) and angle a (0 in front), a paler belly in front.</summary>
        static Color TailColour(Appearance a, float t, float ang)
        {
            var c = TailPatterns.GetOrFirst(a.TailPattern).At(a, t, ang);
            var belly = a.TailC.Lerp(a.Tail2C, 0.25f).Lerp(White, 0.5f);
            return c.Lerp(belly, 0.4f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 2.5f) * (1f - 0.5f * t));
        }

        /// <summary>A sleeve of scales round the body between rows of points: the scales' pattern goes twice round it and
        /// keeps its shape however thin it gets (v runs with the width). sign: 1 rows running down, -1 up.</summary>
        static void Scaled(MeshBuilder b, int rows, int cols, Func<int, int, Vector3> at, Func<int, int, Color> col, float v0, int sign)
        {
            b.Use(Mat.Fishy(true));
            var p = new Vector3[rows + 1, cols];
            var v = new float[rows + 1];
            for (int i = 0; i <= rows; i++)
            {
                for (int j = 0; j < cols; j++) p[i, j] = at(i, j);
                float round = 0f;
                for (int j = 0; j < cols; j++) round += p[i, j].DistanceTo(p[i, (j + 1) % cols]);
                v[i] = i == 0 ? v0 : v[i - 1] + sign * p[i, 0].DistanceTo(p[i - 1, 0]) / Mathf.Max(round * 0.5f, 0.03f);
            }
            var id = new int[rows + 1, cols + 1];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j <= cols; j++)
                {
                    int c = j % cols;
                    var du = p[i, (c + 1) % cols] - p[i, (c + cols - 1) % cols];
                    var dv = p[Math.Min(i + 1, rows), c] - p[Math.Max(i - 1, 0), c];
                    var n = du.Cross(dv);
                    if (n.Dot(new Vector3(p[i, c].X, 0, p[i, c].Z)) < 0f) n = -n;
                    id[i, j] = b.Vert(p[i, c], n.Normalized(), col(i, c), new Vector2(j / (float)cols * 2f, v[i]));
                }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    b.Tri(id[i, j], id[i, j + 1], id[i + 1, j + 1]);
                    b.Tri(id[i, j], id[i + 1, j + 1], id[i + 1, j]);
                }
            b.Use(Mat.Toon);
        }

        /// <summary>The tail with its fluke, in the body's space; sx, sz widen it at the hips for a broad build.</summary>
        public static void BuildTail(MeshBuilder b, Appearance a, float sx, float sz)
        {
            const int rows = 46, cols = 40;
            float Y(int i) => Mathf.Lerp(TailTop, TailEnd, i / (float)rows);
            Vector3 P(int i, int j)
            {
                float y = Y(i), an = Mathf.Tau * j / cols, t = i / (float)rows;
                var (rx, rz) = TailAt(y);
                rx *= Mathf.Lerp(sx, 1f, t); rz *= Mathf.Lerp(sz, 1f, t);
                // (the upper edge in little scallops over the waist)
                if (i < 3) y += 0.02f * Mathf.Cos(an * 8f) * (1f - i / 3f);
                return new Vector3(rx * SPow(Mathf.Sin(an), 2f / 2.3f), y, -rz * SPow(Mathf.Cos(an), 2f / 2.3f));
            }
            Scaled(b, rows, cols, P, (i, j) => TailColour(a, i / (float)rows, Mathf.Tau * j / cols), 0f, 1);
            var edge = new List<Vector3>();
            for (int j = 0; j <= cols * 2; j++)
            {
                float an = Mathf.Tau * j / (cols * 2);
                var (rx, rz) = TailAt(TailTop);
                edge.Add(new Vector3(rx * sx * SPow(Mathf.Sin(an), 2f / 2.3f), TailTop + 0.02f * Mathf.Cos(an * 8f), -rz * sz * SPow(Mathf.Cos(an), 2f / 2.3f)));
            }
            b.Tube(edge, 0.0075f, a.Tail2C.Lightened(0.15f), 6, false);
            // (a soft round the fluke's root, where the sheets begin)
            b.Use(Mat.Fishy(false));
            b.Ellipsoid(new Vector3(0, TailEnd, 0), new Vector3(0.037f, 0.05f, 0.029f), TailColour(a, 1f, Mathf.Pi).Lerp(a.FinC, 0.5f), 8, 14);
            Tails.GetOrFirst(a.Tail).Fluke(b, a.FinC, a.FinC.Lerp(White, 0.45f));
            b.Use(Mat.Toon);
        }

        static float SPow(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);
        static float Ease(float t) { t = Mathf.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
        static Vector3 Bez(Vector3[] p, float t)
        {
            float s = 1f - t;
            return p[0] * (s * s * s) + p[1] * (3f * s * s * t) + p[2] * (3f * s * t * t) + p[3] * (t * t * t);
        }

        /// <summary>A fin: a sheet between its leading and its trailing edge (beziers from the root out), in rays, ruffled more
        /// toward the tip, its hem scalloped between the rays. thick: a solid one (a dolphin's).</summary>
        internal static void Fin(MeshBuilder b, Vector3[] lead, Vector3[] trail, int rays, Color fin, Color edge, float ruff = 0.02f, float scallop = 0f,
            int rows = 14, int cols = 20, float thick = 0f, float seed = 0f)
        {
            var g = new Vector3[rows + 1, cols + 1];
            Vector3 P(float u, float v)
            {
                float s = 1f - scallop * u * u * (0.5f - 0.5f * Mathf.Cos(Mathf.Tau * v * rays));
                return Bez(lead, u * s).Lerp(Bez(trail, u * s), v) + new Vector3(0, 0, ruff * u * Mathf.Sin(v * rays * 1.7f + u * 4f + seed));
            }
            Color C(int i, int j)
            {
                float u = i / (float)rows, v = j / (float)cols;
                var c = fin.Lerp(edge, Ease((u - 0.35f) / 0.65f));
                return rays == 0 ? c : c.Lerp(Colors.Black, 0.10f * (0.5f - 0.5f * Mathf.Cos(Mathf.Tau * v * rays)));
            }
            if (thick <= 0f)
            {
                for (int i = 0; i <= rows; i++) for (int j = 0; j <= cols; j++) g[i, j] = P(i / (float)rows, j / (float)cols);
                b.Grid(g, fin, colorAt: C, doubleSided: true, backColorAt: (i, j) => C(i, j).Darkened(0.08f));
                return;
            }
            var r = new Vector3[rows + 1, cols * 2];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j < cols * 2; j++)
                {
                    float v = j <= cols ? j / (float)cols : 2f - j / (float)cols, u = i / (float)rows;
                    r[i, j] = P(u, v) + new Vector3(0, 0, (j <= cols ? 1f : -1f) * thick * Mathf.Sin(Mathf.Pi * v) * Mathf.Pow(1f - u, 0.6f));
                }
            b.Grid(r, fin, wrapU: true, colorAt: (i, j) => C(i, 0), inside: (i, j) => P(i / (float)rows, 0.5f));
        }

        /// <summary>A fan of spines with a web between them, out from c between the angles a0 and a1 (0 down), turned by plane.</summary>
        static void Fan(MeshBuilder b, Vector3 c, float r, float a0, float a1, int n, Color fin, Color edge, Basis plane)
        {
            const int rows = 12;
            int cols = n * 4;
            var g = new Vector3[rows + 1, cols + 1];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j <= cols; j++)
                {
                    float u = i / (float)rows, v = j / (float)cols, an = Mathf.Lerp(a0, a1, v);
                    float spike = Mathf.Pow(Mathf.Abs(2f * (v * n % 1f) - 1f), 1.5f);
                    float rr = r * u * (0.74f + 0.26f * spike) * (0.82f + 0.18f * Mathf.Cos((v - 0.5f) * Mathf.Tau));
                    g[i, j] = c + plane * (new Vector3(Mathf.Sin(an), -Mathf.Cos(an), 0) * rr + new Vector3(0, 0, 0.018f * u * (1f - 2f * spike)));
                }
            Color C(int i, int j)
            {
                float s = Mathf.Abs(2f * (j / (float)cols * n % 1f) - 1f), u = i / (float)rows;
                var k = fin.Lerp(edge, Ease((u - 0.3f) / 0.7f));
                k = s > 0.5f ? k.Lightened(0.12f * (s - 0.5f) * 2f) : k.Darkened(0.14f * (0.5f - s) * 2f);
                return k.Lerp(edge, 0.35f * Ease((0.5f + 0.5f * Mathf.Sin(u * 16f) - 0.6f) / 0.3f) * (1f - s));
            }
            b.Grid(g, fin, colorAt: C, doubleSided: true, backColorAt: (i, j) => C(i, j).Darkened(0.08f));
        }

        static Vector3[] Pts(int s, params float[] v)
        {
            var r = new Vector3[4];
            for (int i = 0; i < 4; i++) r[i] = new Vector3(s * v[i * 3], v[i * 3 + 1], v[i * 3 + 2]);
            return r;
        }

        // ------------------------------------------------------------------ the styles

        static void RegisterMermaid()
        {
            // (the hip fins' points are from their root, HipFin)
            Tails.Add(new MerTail("flowing", Loc.N("Flowing"), (b, f, e) =>
            {
                foreach (int s in Sides)
                    Fin(b, Pts(s, 0, -0.80f, 0, 0.17f, -0.82f, 0, 0.36f, -0.88f, 0, 0.50f, -1.10f, 0), Pts(s, 0, -0.90f, 0, 0.03f, -1.05f, 0, 0.20f, -1.22f, 0, 0.42f, -1.20f, 0), 6, f, e, 0.018f, 0.06f, 16, 24);
            })
            {
                Side = (b, f, e, s) => Fin(b, Pts(s, 0, 0.02f, 0, 0.095f, 0.03f, 0.03f, 0.165f, -0.03f, 0.08f, 0.185f, -0.15f, 0.12f), Pts(s, 0, -0.08f, 0, 0.025f, -0.13f, 0.03f, 0.055f, -0.20f, 0.07f, 0.105f, -0.24f, 0.10f), 4, f, e, 0.012f, 0.12f, 8, 12),
            });
            Tails.Add(new MerTail("veil", Loc.N("Veil"), (b, f, e) =>
            {
                foreach (int s in Sides)
                {
                    Fin(b, Pts(s, 0, -0.78f, 0, 0.20f, -0.80f, 0, 0.48f, -0.95f, 0, 0.46f, -1.42f, 0), Pts(s, 0, -0.90f, 0, -0.02f, -1.10f, 0, 0.02f, -1.32f, 0, 0.10f, -1.50f, 0), 7, f, e, 0.045f, 0.10f, 20, 30);
                    Fin(b, Pts(s, 0, -0.76f, 0.02f, 0.12f, -0.80f, 0.05f, 0.26f, -0.92f, 0.07f, 0.25f, -1.16f, 0.06f), Pts(s, 0, -0.86f, 0.02f, 0, -0.95f, 0.05f, 0.02f, -1.08f, 0.07f, 0.05f, -1.22f, 0.06f), 5, f.Lightened(0.12f), e, 0.03f, 0.1f, 12, 20, seed: 1f);
                }
            })
            {
                Side = (b, f, e, s) => Fin(b, Pts(s, 0, 0.05f, 0, 0.135f, 0.05f, 0.03f, 0.215f, -0.07f, 0.08f, 0.195f, -0.35f, 0.12f), Pts(s, 0, -0.07f, 0, 0.025f, -0.15f, 0.03f, 0.025f, -0.29f, 0.07f, 0.055f, -0.41f, 0.10f), 5, f, e, 0.025f, 0.12f, 12, 18),
            });
            Tails.Add(new MerTail("dolphin", Loc.N("Like a dolphin"), (b, f, e) =>
            {
                foreach (int s in Sides)
                    Fin(b, Pts(s, 0, -0.78f, 0, 0.14f, -0.82f, 0, 0.32f, -0.88f, 0, 0.42f, -1.04f, 0), Pts(s, 0, -0.95f, 0, 0.05f, -0.93f, 0, 0.24f, -0.94f, 0, 0.42f, -1.04f, 0), 0, f, e, 0f, 0f, 12, 10, 0.03f);
                // a low fin down the back
                Fin(b, new Vector3[] { new(0, -0.12f, 0.12f), new(0, -0.16f, 0.2f), new(0, -0.22f, 0.25f), new(0, -0.33f, 0.25f) }, new Vector3[] { new(0, -0.30f, 0.10f), new(0, -0.30f, 0.14f), new(0, -0.31f, 0.19f), new(0, -0.33f, 0.25f) }, 0, f, e, 0f, 0f, 8, 8);
            }));
            Tails.Add(new MerTail("reef", Loc.N("Reef"), (b, f, e) =>
            {
                Fan(b, new Vector3(0, -0.80f, 0), 0.44f, -1.45f, 1.45f, 9, f, e, Basis.Identity);
                Fan(b, new Vector3(0, -0.05f, 0.12f), 0.17f, 0.3f, 2.5f, 5, f, e, new Basis(Vector3.Up, -Mathf.Pi / 2f));
            })
            {
                Side = (b, f, e, s) => Fan(b, Vector3.Zero, 0.22f, s * 0.5f, s * 2.0f, 4, f, e, new Basis(Vector3.Up, -s * 0.5f)),
            });

            TailPatterns.Add(new TailPattern("fade", Loc.N("Fading"), (a, t, ang) => a.TailC.Lerp(a.Tail2C, Ease((t - 0.25f) / 0.65f))));
            TailPatterns.Add(new TailPattern("plain", Loc.N("Plain"), (a, t, ang) => a.TailC));
            TailPatterns.Add(new TailPattern("bands", Loc.N("Bands"), (a, t, ang) =>
                a.TailC.Lerp(a.Tail2C, Ease((Mathf.Sin(t * 34f + 0.5f * Mathf.Cos(ang * 2f)) - 0.25f) / 0.3f) * (0.35f + 0.65f * Mathf.Abs(Mathf.Cos((ang - Mathf.Pi) * 0.5f))))));
            TailPatterns.Add(new TailPattern("koi", Loc.N("Koi"), (a, t, ang) =>
            {
                // blots of the second colour, like a carp's
                float best = 9f, y = 0.085f - 0.965f * t;
                for (int k = 0; k < 9; k++)
                {
                    float cy = 0.02f - 0.1f * k, ca = Blot(k) * Mathf.Tau, r = 0.055f + 0.06f * Blot(k + 20);
                    float da = Mathf.Wrap(ang - ca, -Mathf.Pi, Mathf.Pi);
                    best = Mathf.Min(best, new Vector2(y - cy, da * 0.12f).Length() / r);
                }
                return a.Tail2C.Lerp(a.TailC, Ease((best - 0.85f) / 0.25f));
                static float Blot(int k) { float s = Mathf.Sin(k * 12.9898f + 4.1f) * 43758.5453f; return s - Mathf.Floor(s); }
            }));

            OutfitPart Top(string id, string name, Action<MeshBuilder, Appearance, TorsoShape> over) => MerTops.Add(new OutfitPart(id, name, (b, a, tw, td) =>
            {
                var t = Shape(tw, td);
                BodyBase(b, t, a.SkinC, a.SkinC);
                over(b, a, t);
            }) { Sleeve = a => a.SkinC, Legs = a => a.SkinC });
            Top("shells", Loc.N("Shells"), (b, a, t) =>
            {
                // two scallop shells, ribbed, on a band of cord
                var c = a.MerTopC; var cord = a.Tail2C.Lightened(0.1f);
                foreach (int s in Sides)
                {
                    const int rows = 8, cols = 18;
                    var g = new Vector3[rows + 1, cols + 1];
                    for (int i = 0; i <= rows; i++)
                        for (int j = 0; j <= cols; j++)
                        {
                            float u = i / (float)rows, th = Mathf.Lerp(-1.15f, 1.15f, j / (float)cols), rib = Mathf.Cos(th * 9f);
                            float r = 0.125f * u * (1f + 0.04f * rib * u);
                            g[i, j] = t.Point(0.2f + Mathf.Cos(th) * r, s * 0.5f + Mathf.Sin(th) * r * 1.25f / 0.13f, 0.004f + 0.026f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, u * 0.85f + 0.08f)) + 0.004f * rib * u);
                        }
                    b.Grid(g, c, colorAt: (i, j) =>
                    {
                        var k = c.Darkened(0.12f).Lerp(c.Lightened(0.25f), i / (float)rows);
                        return k.Darkened(0.08f * (0.5f - 0.5f * Mathf.Cos(Mathf.Lerp(-1.15f, 1.15f, j / (float)cols) * 9f)));
                    }, inside: (i, j) => Vector3.Up * 0.25f);
                    t.Strip(b, new[] { (0.30f, s * 0.42f), (0.36f, s * 0.5f), (0.40f, s * 0.95f), (0.40f, s * 1.9f), (0.36f, s * 2.4f), (0.235f, s * 2.8f) }, 0.016f, 0.009f, cord);
                }
                t.Ring(b, 0.235f, 0.004f, 0.009f, cord);
                b.Sphere(t.Point(0.235f, 0f, 0.018f), 0.016f, Pearl, 8, 12);
            });
            Top("scales", Loc.N("Scales"), (b, a, t) =>
            {
                // the tail's scales go on up to a heart-shaped neckline, edged
                const int rows = 18, cols = 40;
                float Rim(float an) => 0.335f + 0.03f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(Mathf.Wrap(an, -Mathf.Pi, Mathf.Pi)) - 0.45f) / 0.28f, 2f)) - 0.01f * (1f - Mathf.Cos(an));
                Scaled(b, rows, cols, (i, j) => { float an = Mathf.Tau * j / cols; return t.Point(Mathf.Lerp(0.04f, Rim(an), i / (float)rows), an, 0.006f); },
                    (i, j) => TailColour(a, 0f, Mathf.Tau * j / cols), 0f, -1);
                var rim = new List<Vector3>();
                for (int j = 0; j <= 60; j++) rim.Add(t.Point(Rim(Mathf.Tau * j / 60f), Mathf.Tau * j / 60f, 0.007f));
                b.Tube(rim, 0.008f, a.MerTopC, 6, false);
            });
            Top("kelp", Loc.N("Kelp"), (b, a, t) =>
            {
                // leaves of kelp round the chest, over one another, under a plaited cord
                var c = a.MerTopC; var cord = Palette.Hex("#c9a56a");
                for (int k = 0; k < 13; k++)
                {
                    float an = Mathf.Tau * k / 13f, len = 0.185f + 0.03f * Mathf.Abs(Mathf.Sin(k * 5.3f));
                    var g = new Vector3[9, 5];
                    for (int i = 0; i <= 8; i++)
                        for (int j = 0; j < 5; j++)
                        {
                            float u = i / 8f, w = 0.36f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Min(0.22f + u * 0.78f, 1f))), 0.8f);
                            g[i, j] = t.Point(0.345f - len * u, an + w * (j / 2f - 1f) + 0.1f * Mathf.Sin(u * 5f + k), 0.006f + 0.010f * u + 0.006f * (k % 2) - 0.002f * Mathf.Abs(j - 2));
                        }
                    var cc = k % 2 == 0 ? c.Darkened(0.12f) : c;
                    b.Grid(g, cc, colorAt: (i, j) => cc.Lerp(cc.Lightened(0.28f), j == 2 ? 0.8f : 0.03f * i), inside: (i, j) => Vector3.Up * 0.25f, doubleSided: true);
                }
                t.Layer(b, 0.2f, 0.35f, 0f, Mathf.Tau, 0.003f, c.Darkened(0.25f), roundY: 0.2f);   // (no skin between them)
                t.Ring(b, 0.345f, 0.012f, 0.011f, cord, 60, an => 0.004f * Mathf.Sin(an * 15f));
                foreach (int s in Sides) t.Strip(b, new[] { (0.345f, s * 0.5f), (0.40f, s * 0.95f), (0.40f, s * 1.9f), (0.345f, s * 2.5f) }, 0.016f, 0.009f, cord);
            });
            MerTops.Add(new OutfitPart("own", Loc.N("My own clothes"), (b, a, tw, td) => { }));

            MerHeads.Add(new Part("none", Loc.N("Nothing"), (b, a) => { }));
            MerHeads.Add(new Part("star", Loc.N("Starfish"), (b, a) =>
            {
                // a starfish over the ear, on the hair
                var c = a.MerHeadC;
                var p = HeadShape.Ring(0.13f, 0.85f, HatClear + 0.004f);
                var o = new Vector3(p.X, 0.08f, p.Z).Normalized();
                var x = Vector3.Up.Cross(o).Normalized(); var y = o.Cross(x);
                var rim = new Vector3[10];
                for (int k = 0; k < 10; k++)
                {
                    float an = Mathf.Tau * k / 10f + 0.3f, r = k % 2 == 0 ? 0.085f : 0.038f;
                    rim[k] = p + (x * Mathf.Sin(an) + y * Mathf.Cos(an)) * r;
                }
                var top = p + o * 0.026f;
                for (int k = 0; k < 10; k++)
                {
                    Vector3 m = rim[k], n = rim[(k + 1) % 10];
                    // (each half of an arm a soft facet, ridged along its middle)
                    b.Triangle(top, m, n, k % 2 == 0 ? c.Lightened(0.1f) : c, FaceOut(top, m, n, o));
                    b.Triangle(p - o * 0.012f, m, n, c.Darkened(0.2f), -o);
                }
                for (int k = 0; k < 10; k += 2)
                    for (int q = 1; q < 4; q++) b.Sphere(top.Lerp(rim[k], q * 0.24f) + o * 0.002f, 0.0065f - 0.001f * q, c.Lightened(0.5f), 4, 8);
                b.Sphere(top, 0.008f, c.Lightened(0.5f), 4, 8);
            }) { Covers = 0.16f, Circlet = true });
            MerHeads.Add(new Part("pearls", Loc.N("Pearls"), (b, a) =>
            {
                for (int k = 0; k < 30; k++)
                {
                    float an = Mathf.Tau * k / 30f, y = 0.175f - 0.035f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(an)), 4f);
                    b.Sphere(HeadShape.Ring(y, an, HatClear - 0.004f), 0.0145f, Pearl, 6, 10);
                }
                b.Sphere(HeadShape.Ring(0.112f, 0f, HatClear - 0.002f), 0.023f, a.MerHeadC, 8, 12);
                b.Sphere(HeadShape.Ring(0.12f, 0f, HatClear + 0.018f), 0.006f, White, 4, 8);
            }) { Covers = 0.14f, Circlet = true });
            MerHeads.Add(new Part("coral", Loc.N("Coral crown"), (b, a) =>
            {
                var c = a.MerHeadC; var tip = c.Lightened(0.4f);
                var band = new List<Vector3>();
                for (int j = 0; j <= 44; j++) band.Add(HeadShape.Ring(0.155f, Mathf.Tau * j / 44f, HatClear - 0.004f));
                b.Tube(band, 0.015f, c, 7, false);
                void Twig(Vector3[] pts, float r0, float r1)
                {
                    var path = MeshBuilder.Bezier(pts[0], pts[1], pts[2], pts[3], 6);
                    var w = new List<float>();
                    for (int i = 0; i < path.Count; i++) w.Add(Mathf.Lerp(r0, r1, i / (float)(path.Count - 1)));
                    int n = path.Count;
                    b.Sweep(path, w, w, c, 8, colorAt: (i, j) => c.Lerp(tip, Ease((i / (float)n - 0.4f) / 0.6f)));
                }
                for (int k = 0; k < 9; k++)
                {
                    float an = (k - 4) * 0.36f, h = 0.16f - 0.02f * Mathf.Abs(k - 4);
                    var p = HeadShape.Ring(0.155f, an, HatClear - 0.004f);
                    var o = new Vector3(p.X, 0, p.Z).Normalized();
                    var sd = new Vector3(-o.Z, 0, o.X) * (k % 2 == 0 ? -1f : 1f);
                    var q = p + Vector3.Up * h + o * 0.035f;
                    Twig(new[] { p, p + Vector3.Up * h * 0.4f, q - Vector3.Up * h * 0.3f + sd * 0.008f, q }, 0.015f, 0.008f);
                    var m = p.Lerp(q, 0.5f);
                    Twig(new[] { m, m + sd * 0.018f + Vector3.Up * 0.008f, m + sd * 0.03f + Vector3.Up * 0.025f, m + sd * 0.034f + Vector3.Up * 0.05f }, 0.011f, 0.007f);
                    if (k % 2 == 0) b.Sphere(HeadShape.Ring(0.155f, an, HatClear + 0.014f), 0.0145f, Pearl, 6, 10);
                }
            }) { Covers = 0.14f, Circlet = true });
            MerHeads.Add(new Part("own", Loc.N("My own hat"), (b, a) => { }));
        }

        static Vector3 FaceOut(Vector3 a, Vector3 b, Vector3 c, Vector3 o) { var n = (b - a).Cross(c - a).Normalized(); return n.Dot(o) < 0f ? -n : n; }
    }
}
