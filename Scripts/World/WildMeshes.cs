// What lies about and flowers in the wild, close up (sketched in tools/blender_sketch/fieldlook.py: wild): boulders of bedded
// rock, fallen logs with ridged bark, shelves of fungus and ferns, stumps with their rings, toadstools, ferns, daisies, lupins,
// poppies. NatureMeshes' plain ones stand in on Lowest.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.World
{
    public static class WildMeshes
    {
        static readonly Vector3 Z = Vector3.Back;
        static readonly Color Bark = NatureMeshes.Bark, FernC = Palette.Hex("#5cae52"), Toad = Palette.Hex("#e8483a"), Tan = Palette.Hex("#c98b4a"), Snow = NatureMeshes.Snow;
        static readonly Color[] MossC = { Palette.Hex("#7fb05a"), Palette.Hex("#5f8f45"), Palette.Hex("#9cc866") };

        static float H(int a, int k) => Faceted.H(a, k);

        // ------------------------------------------------------------------ stone

        /// <summary>A boulder about c: beds of rock that all dip one way, each worn back here and there from the one below, their edges
        /// rounded off, the top broken into facets. ledge: what lies on a bed (its colour, which one it is), null bare rock.</summary>
        static void Boulder(MeshBuilder b, Vector3 c, float rx, float rz, float h, int layers, int seed, Color col, Func<int, bool> covered, Color cover, int n = 10, float dip = 0.22f)
        {
            float th = H(seed, 90) * Mathf.Tau; Vector2 way = new(Mathf.Cos(th), Mathf.Sin(th));
            var back = new float[n]; var nxt = new float[n]; var ys = new float[layers + 1];
            ys[0] = 0f; for (int k = 0; k < layers; k++) ys[k + 1] = ys[k] + 0.6f + 0.8f * H(seed + 7, k);
            float sum = ys[layers]; for (int k = 0; k <= layers; k++) ys[k] = -0.14f + (h + 0.14f) * ys[k] / sum;
            Vector3 P(int j, float y, float bk)
            {
                float a = Mathf.Tau * (j + 0.7f * (H(seed + 2, j) - 0.5f)) / n, q = (0.8f + 0.34f * H(seed, j)) * (1f - bk) * (1f - 0.16f * Mathf.Max(0f, y) / h), x = Mathf.Cos(a) * rx * q, z = Mathf.Sin(a) * rz * q;
                return c + V(x, y + dip * (x * way.X + z * way.Y) * Mathf.Min(1f, Mathf.Max(0f, y + 0.14f) / h * 1.4f), z);
            }
            var heart = c + V(0.18f * rx * (H(seed, 60) - 0.5f), h * 1.1f, 0.18f * rz * (H(seed, 61) - 0.5f));
            for (int k = 0; k < layers; k++)
            {
                bool last = k == layers - 1; float y0 = ys[k], y1 = ys[k + 1], w = Mathf.Min(0.05f, (y1 - y0) * 0.3f);
                var cc = Tone(col, ((k + seed) & 3) switch { 0 => 0.05f, 1 => -0.07f, 2 => 0.03f, _ => -0.03f });
                for (int j = 0; j < n; j++) nxt[j] = Mathf.Max(back[j] + 0.05f, Mathf.Min(0.62f, back[j] + (H(seed + 11 * k, j) < 0.45f ? 0f : 0.1f + 0.2f * H(seed + 13 * k, j))));
                for (int j = 0; j < n; j++)
                {
                    int i = (j + 1) % n; var f = Tone(cc, 0.1f * (H(seed + k, j + 50) - 0.5f)); bool on = covered(k * n + j);
                    Vector3 a = P(j, y0, back[j]), d = P(i, y0, back[i]), a1 = P(j, y1 - w, back[j]), d1 = P(i, y1 - w, back[i]), e = P(j, y1, back[j] + 0.05f), g = P(i, y1, back[i] + 0.05f);
                    var outw = (a + d) * 0.5f - c; outw.Y = 0;
                    var top = on ? Tone(cover, 0.08f * (H(seed + 5, j) - 0.5f)) : f.Lightened(0.18f);
                    b.Fan(f, outw, [a, d, d1, a1]);
                    b.Fan(on ? top : f.Lightened(0.14f), outw.Normalized() + Y, [a1, d1, g, e]);
                    if (last) b.Fan(top, Y, [e, g, heart]);
                    else b.Fan(top, Y, [e, g, P(i, y1, nxt[i]), P(j, y1, nxt[j])]);
                }
                (back, nxt) = (nxt, back);
            }
        }

        /// <summary>A boulder with a smaller one against it and what broke off them; moss: overgrown, with ferns; snow: under snow.</summary>
        public static Mesh Rock(int seed, bool moss = false, bool snow = false)
        {
            if (!Rich) return NatureMeshes.Rock(seed, moss, snow);
            var b = new MeshBuilder(Mat.Toon);
            var col = Palette.Hex((seed & 1) == 1 ? "#a49c90" : "#969aa2");
            Color cover = snow ? Snow : MossC[0];
            Func<int, bool> On(int s) => snow ? _ => true : moss ? k => H(s, k) < 0.75f : _ => false;
            using (b.Of(Finish.Stone))
            {
                Boulder(b, Vector3.Zero, 0.76f, 0.62f, 0.66f + 0.12f * (seed & 1), 3, seed, col, On(seed), cover);
                Boulder(b, V(0.64f, 0, -0.38f), 0.36f, 0.32f, 0.3f, 2, seed + 5, col.Lightened(0.05f), On(seed + 5), cover, 7);
                b.Lump(V(-0.72f, 0.06f, -0.3f), V(0.17f, 0.12f, 0.14f), col.Lightened(0.07f), seed, 0, 0.2f, colorAt: snow ? n => n.Y > 0.5f ? Snow : col : null);
                b.Lump(V(0.18f, 0.05f, -0.72f), V(0.12f, 0.09f, 0.1f), col, seed + 1, 0, 0.2f);
            }
            if (moss)
            {
                for (int i = 0; i < 4; i++) { float a = i * 1.7f + 0.4f; b.Lump(D(a) * (0.46f - 0.04f * i) + Y * (0.56f - 0.05f * i), V(0.2f, 0.06f, 0.16f), MossC[i % 3], seed + i, 0, 0.25f); }
                for (int k = 0; k < 4; k++) Frond(b, V(-0.6f, 0.02f, -0.44f), D(k * 1.5f), 0.36f, 0.24f, Tone(FernC, 0.05f * k - 0.06f), 4);
                for (int k = 0; k < 3; k++) Frond(b, V(0.34f, 0.34f, 0.44f), D(k * 1.1f + 0.4f), 0.28f, 0.18f, Tone(FernC, 0.05f * k), 4);
            }
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ ferns

        /// <summary>One frond from p along the level way o: it arches over, its leaflets in pairs, smaller toward the tip.</summary>
        static void Frond(MeshBuilder b, Vector3 p, Vector3 o, float len, float rise, Color col, int pairs = 5)
        {
            var s = o.Cross(Y);
            Vector3 At(float t) => p + o * (len * t * (1f - 0.15f * t)) + Y * (rise * 0.9f * Mathf.Sin(t * 2.3f));
            for (int k = 0; k < pairs; k++)
            {
                float t0 = 0.1f + 0.8f * k / pairs, t1 = 0.1f + 0.8f * (k + 0.9f) / pairs, w = len * 0.34f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, 0.3f + 0.7f * (1f - k / (float)pairs)));
                Vector3 a = At(t0), m = At(t1), tip = At(t0 + 0.14f);
                foreach (int q in Sides) b.Fan(Tone(col, 0.05f * q + 0.03f * k - 0.05f), Y + o * 0.2f, [a, tip + s * (q * w) - Y * (0.08f * w), m]);
            }
            b.Fan(col.Lightened(0.15f), Y, [At(0.88f) + s * 0.016f, At(0.88f) - s * 0.016f, At(1.03f)]);
            b.Fan(col.Darkened(0.3f), Y - o, [p + s * 0.012f, p - s * 0.012f, At(0.5f)]);
        }

        public static Mesh Fern(int seed, Color c)
        {
            if (!Rich) return NatureMeshes.Fern(seed, c);
            var b = new MeshBuilder(Foliage.Grass);
            for (int i = 0; i < 8; i++) Frond(b, Y * 0.02f, D(i * 2.4f + seed), 0.5f + 0.27f * H(seed, i), 0.3f + 0.18f * H(seed + 1, i), Vary(c, seed + 2, i, 0.16f), 6);
            for (int i = 0; i < 2; i++)
            {
                // a young one still rolled up
                float a = 1f + i * 2.6f; var q = D(a) * 0.07f; var p = new Vector3[8]; p[0] = q; p[1] = q + Y * 0.2f;
                for (int k = 2; k < 8; k++) { float t = (k - 2) * 1.1f, r = 0.055f * (1f - 0.12f * (k - 2)); p[k] = q + Y * 0.25f - D(a) * (r * Mathf.Cos(t)) + D(a) * 0.055f + Y * (r * Mathf.Sin(t)); }
                b.Tube(p, 0.012f, c.Lightened(0.15f), 3, false);
            }
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ grass

        /// <summary>A blade of grass from p along the level way o: h high, reaching `reach` out and nodding over at its tip; w half as wide
        /// as at its foot. Flat, as thin as it is, its light taken half from above so a tuft shades as one.</summary>
        static void Sliver(MeshBuilder b, Vector3 p, Vector3 o, float h, float reach, float w, Color low, Color high, int segs)
        {
            var s = V(-o.Z, 0, o.X); int l0 = 0, r0 = 0;
            for (int k = 0; k <= segs; k++)
            {
                float t = k / (float)segs, tt = t * t; var q = p + o * (reach * (0.25f * t + 0.75f * tt)) + Y * (h * (t - 0.16f * tt * t));
                var n = (Y * 0.8f + o * (0.55f - 0.4f * t)).Normalized(); var c = low.Lerp(high, t);
                if (k == segs) { b.Tri(l0, r0, b.Vert(q, n, c, Vector2.Zero)); break; }
                float half = w * (1f - 0.55f * tt);
                int l = b.Vert(q - s * half, n, c, Vector2.Zero), r = b.Vert(q + s * half, n, c, Vector2.Zero);
                if (k > 0) { b.Tri(l0, r0, r); b.Tri(l0, r, l); }
                (l0, r0) = (l, r);
            }
        }

        /// <summary>A patch of tufts of grass: slender blades that arch out of one foot, longer and shorter ones.</summary>
        public static Mesh Grass(int seed, Color c)
        {
            if (!Rich || GraphicsFeature.Started.HalfGrass) return NatureMeshes.GrassPatch(seed, c);
            var b = new MeshBuilder(Foliage.Grass);
            for (int t = 0; t < 6; t++)
            {
                float a0 = t * 2.4f + seed; var at = D(a0) * (t == 0 ? 0f : 0.35f + 0.5f * H(seed, t)); var col = Vary(c, seed + 1, t, 0.12f); float big = 0.8f + 0.45f * H(seed + 2, t);
                for (int i = 0; i < 8; i++)
                {
                    int k = t * 8 + i; float a = i * 2.4f + t, h = big * (i < 3 ? 0.46f : 0.3f) * (0.8f + 0.4f * H(seed + 3, k));
                    Sliver(b, at + D(a) * 0.035f - Y * 0.02f, D(a), h, h * (i < 3 ? 0.35f : 0.75f), 0.021f, col.Darkened(0.16f), col.Lightened(0.12f), 2);
                }
            }
            return b.ToMesh();
        }

        /// <summary>Knee-high meadow grass: long blades that bend over, feathery heads that have run to seed.</summary>
        public static Mesh TallGrass(int seed, Color c)
        {
            if (!Rich) return NatureMeshes.TallGrass(seed, c);
            var b = new MeshBuilder(Foliage.Tall);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.4f + seed, h = 0.42f + 0.45f * H(seed, i); var col = Vary(c, seed + 1, i, 0.14f);
                Sliver(b, D(a) * (0.05f + 0.16f * H(seed + 2, i)) - Y * 0.02f, D(a + 0.4f), h, h * (0.3f + 0.4f * H(seed + 3, i)), 0.024f, col.Darkened(0.14f), col.Lightened(0.14f), 3);
            }
            var straw = NatureMeshes.GrassDry;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + seed; Vector3 o = D(a), p = o * 0.07f, t = p + o * 0.14f + Y * (0.82f + 0.24f * H(seed + 4, i));
                b.Limb(p, t, 0.01f, 0.007f, c.Darkened(0.08f), 3, seed: i);
                for (int k = 0; k < 7; k++)
                {
                    // the head: grains to left and right, smaller toward the tip, which hangs over
                    float q = k / 6f; Vector3 at = t + o * (0.09f * q * q) + Y * (0.19f * q - 0.04f * q * q), s = D(a + ((k & 1) == 0 ? 1.4f : -1.4f)) * 0.7f + Y * 0.8f, w = D(a) * (0.017f * (1f - 0.5f * q));
                    b.Fan(Tone(straw, 0.1f * q - 0.04f), Y + o, [at - w, at + w, at + s * (0.075f * (1f - 0.45f * q))]);
                }
            }
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ flowers

        /// <summary>n flowers in a patch of radius r: a stalk and a leaf each, a head put on the stalk's top.</summary>
        static void Patch(MeshBuilder b, int n, float r, int seed, float low, float high, Action<Vector3, Vector3, int> head)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + seed; var p = D(a) * (r * Mathf.Sqrt((i + 0.5f) / n)) + V(0.12f * (H(seed + 4, i) - 0.5f), -0.02f, 0.12f * (H(seed + 5, i) - 0.5f));
                var t = p + V(0.12f * (H(seed, i) - 0.5f), Mathf.Lerp(low, high, H(seed + 1, i)), 0.12f * (H(seed + 2, i) - 0.5f));
                b.Limb(p, t, 0.014f, 0.01f, NatureMeshes.LeafDark, 3, seed: i);
                b.Blade(p, p + D(a + 1f) * 0.14f + Y * (t.Y * 0.55f), 0.036f, Vary(NatureMeshes.Leaf, seed, i, 0.16f), 0.25f, 2);
                head(t, V(0.32f * Mathf.Sin(i * 2f), 1f, 0.32f * Mathf.Cos(i * 3f)).Normalized(), i);
            }
        }

        /// <summary>Daisies (and campions, cornflowers) in `head` (Foliage.Tint(white): each patch its own colour), gold hearts.</summary>
        public static Mesh Daisies(int seed, Color head, int n = 10, int petals = 9, float r = 0.12f)
        {
            if (!Rich) return petals > 6 ? NatureMeshes.Wildflowers(0, seed, head) : NatureMeshes.FlowerPatch(head, seed);
            var b = new MeshBuilder(Foliage.Grass);
            Patch(b, n, 0.72f, seed, petals > 6 ? 0.3f : 0.22f, petals > 6 ? 0.52f : 0.42f, (t, up, i) =>
            {
                var u = up.Cross(Z).Normalized(); var v = up.Cross(u);
                for (int k = 0; k < petals; k++)
                {
                    float a = Mathf.Tau * k / petals + i, w = r * 2.5f / petals; Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a), s = up.Cross(d);
                    b.Fan(Tone(head, (k & 1) == 1 ? -0.06f : 0f), up, [t + d * (r * 0.15f), t + d * (r * 0.8f) - s * w + up * 0.014f, t + d * (r * 1.05f) + up * 0.004f, t + d * (r * 0.8f) + s * w + up * 0.014f]);
                }
                Dome(b, t + up * 0.004f, u, v, up, r * 0.32f, Palette.Hex("#f2b93e"));
            });
            return b.ToMesh();
        }

        static void Dome(MeshBuilder b, Vector3 c, Vector3 u, Vector3 v, Vector3 up, float r, Color col)
        {
            for (int k = 0; k < 6; k++)
            {
                float a0 = Mathf.Tau * k / 6f, a1 = Mathf.Tau * (k + 1) / 6f; Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                b.Fan(Tone(col, (k & 1) == 0 ? 0.06f : -0.05f), up + d0 + d1, [c + d0 * r, c + d1 * r, c + up * (r * 0.85f)]);
            }
        }

        /// <summary>Lupins: bells in whorls up a spike, leaves like stars at the foot.</summary>
        public static Mesh Lupins(int seed, Color head)
        {
            if (!Rich) return NatureMeshes.Wildflowers(1, seed, head);
            var b = new MeshBuilder(Foliage.Grass);
            Patch(b, 8, 0.6f, seed, 0.4f, 0.66f, (t, _, i) =>
            {
                for (int k = 0; k < 6; k++)
                {
                    float r = 0.072f * (1f - k / 7.5f); var q = t + Y * (-0.06f + k * 0.056f);
                    for (int j = 0; j < 5; j++)
                    {
                        float a = Mathf.Tau * j / 5f + k * 0.63f + i; Vector3 d = D(a), s = V(-d.Z, 0, d.X);
                        b.Fan(Tone(head, 0.04f * k - 0.1f + 0.05f * (j & 1)), d + Y * 0.4f, [q + Y * 0.05f + d * (r * 0.3f), q + d * (r * 1.25f) - s * (r * 0.55f) - Y * 0.01f, q + d * (r * 1.25f) + s * (r * 0.55f) - Y * 0.01f]);
                    }
                }
                b.Limb(t + Y * 0.26f, t + Y * 0.36f, 0.018f, 0f, head.Lightened(0.2f), 3);
            });
            for (int i = 0; i < 4; i++)
            {
                var q = D(i * 2.4f + 1f) * 0.4f + Y * 0.12f;
                for (int m = 0; m < 8; m++) { Vector3 d = D(i + m * Mathf.Tau / 8f), s = V(-d.Z, 0, d.X); b.Fan(Tone(NatureMeshes.Leaf, (m & 1) == 0 ? 0f : -0.08f), Y, [q, q + d * 0.14f + s * 0.026f + Y * 0.02f, q + d * 0.14f - s * 0.026f + Y * 0.02f]); }
            }
            return b.ToMesh();
        }

        /// <summary>Poppies: four crumpled petals in a cup round a dark heart.</summary>
        public static Mesh Poppies(int seed, Color head)
        {
            if (!Rich) return NatureMeshes.Wildflowers(2, seed, head);
            var b = new MeshBuilder(Foliage.Grass);
            Patch(b, 9, 0.68f, seed, 0.26f, 0.46f, (t, up, i) =>
            {
                var u = up.Cross(Z).Normalized(); var v = up.Cross(u);
                for (int k = 0; k < 4; k++)
                {
                    float a = Mathf.Tau * k / 4f + i, r = (k & 1) == 0 ? 0.095f : 0.105f;
                    Vector3 P(float da, float q, float h) => t + (u * Mathf.Cos(a + da) + v * Mathf.Sin(a + da)) * q + up * h;
                    var c = Tone(head, (k & 1) == 0 ? 0f : -0.07f);
                    b.Fan(c.Darkened(0.12f), up, [t, P(-0.85f, r * 0.8f, 0.045f), P(0f, r * 0.75f, 0.03f), P(0.85f, r * 0.8f, 0.045f)]);
                    b.Fan(c, up, [P(-0.85f, r * 0.8f, 0.045f), P(-0.5f, r * 1.15f, 0.09f), P(0f, r * 1.25f, 0.078f), P(0f, r * 0.75f, 0.03f)]);
                    b.Fan(c.Lightened(0.06f), up, [P(0f, r * 0.75f, 0.03f), P(0f, r * 1.25f, 0.078f), P(0.5f, r * 1.15f, 0.09f), P(0.85f, r * 0.8f, 0.045f)]);
                }
                Dome(b, t + up * 0.012f, u, v, up, 0.03f, Palette.Hex("#37432c"));
            });
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ dead wood

        static void Toadstool(MeshBuilder b, Vector3 p, float h, Color cap, int seed)
        {
            float r = h * 0.85f; int n = N(10, 7);
            b.Lathe(p, new Vector2[] { new(r * 0.4f, 0), new(r * 0.27f, h * 0.4f), new(r * 0.26f, h * 0.95f) }, Palette.Hex("#fbf3e2"), 6);
            b.Lathe(p + Y * h, new Vector2[] { new(r * 0.24f, -r * 0.02f), new(r * 0.9f, -r * 0.12f), new(r, 0), new(r * 0.92f, r * 0.3f), new(r * 0.6f, r * 0.6f), new(0, r * 0.74f) }, cap, n, colorAt: (i, _) => i == 0 ? Palette.Hex("#f6e2c0") : i == 1 ? cap.Darkened(0.2f) : cap);
            for (int k = 0; k < 5; k++) { float a = k * 2.4f + seed, q = r * (0.25f + 0.5f * H(seed, k)); b.Lump(p + D(a) * q + Y * (h + r * 0.74f * Mathf.Sqrt(1f - q / r * (q / r))), V(r * 0.13f, r * 0.07f, r * 0.13f), Palette.White, k, -1, 0f); }
        }

        /// <summary>A few toadstools together.</summary>
        public static Mesh Toadstools()
        {
            if (!Rich) return NatureMeshes.Mushrooms();
            var b = new MeshBuilder();
            Toadstool(b, Vector3.Zero, 0.2f, Toad, 1); Toadstool(b, V(0.24f, 0, 0.1f), 0.12f, Toad, 2); Toadstool(b, V(-0.19f, 0, 0.13f), 0.09f, Tan, 3); Toadstool(b, V(0.08f, 0, -0.2f), 0.07f, Toad, 4);
            Tuft(b, V(-0.1f, 0, -0.12f), 0.16f, 3, null, 5);
            return b.ToMesh();
        }

        /// <summary>The cut face of a trunk: rings of heartwood and sap on a disc about c that looks along n.</summary>
        static void Rings(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float r, int seg, bool hollow = false)
        {
            var v = n.Cross(u); var p = new Vector3[seg]; int k = 0;
            foreach (var (w, col) in new[] { (1f, "#b57a44"), (0.9f, "#e8c08a"), (0.68f, "#d9a868"), (0.48f, "#ecca98"), (0.26f, hollow ? "#3a2418" : "#c98f52") })
            {
                for (int j = 0; j < seg; j++) { float a = Mathf.Tau * j / seg; p[j] = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (r * (hollow && k == 4 ? 0.5f : w)) + n * (0.004f * k); }
                b.Fan(Palette.Hex(col), n, p); k++;
            }
        }

        public static Mesh Log(int seed, bool snow = false)
        {
            if (!Rich) return NatureMeshes.FallenLog(seed, snow);
            var b = new MeshBuilder(Mat.Toon);
            const float len = 3f, r = 0.3f; const int n = 14, m = 6;
            Vector3 Ax(float x) => V(x, r * 0.84f + 0.03f * Mathf.Sin(x * 2f), 0.04f * Mathf.Sin(x * 1.7f));
            var g = new Vector3[m, n];
            for (int i = 0; i < m; i++) for (int j = 0; j < n; j++) { float x = -len / 2 + len * i / (m - 1f), a = Mathf.Tau * j / n; g[i, j] = Ax(x) + (Y * Mathf.Cos(a) + Z * Mathf.Sin(a)) * (r * ((j & 1) == 1 ? 1.05f : 0.92f) * (1f - 0.1f * i / (m - 1f)) * (1f + 0.05f * H(seed + i, j))); }
            using (b.Of(Finish.Wood))
            {
                b.Grid(g, Bark, wrapU: true, inside: (i, _) => Ax(-len / 2 + len * i / (m - 1f)), colorAt: (i, j) => Tone(Bark, ((j & 1) == 1 ? 0.1f : -0.24f) + 0.08f * (H(seed + 9, i * 20 + j) - 0.5f)));
                Rings(b, Ax(-len / 2) - X * 0.006f, Y, -X, r * 0.94f, n, true); Rings(b, Ax(len / 2) + X * 0.006f, Y, X, r * 0.85f, n);
                foreach (var (p, q, w) in new[] { (V(0.4f, r * 1.3f, 0.05f), V(0.68f, r * 2.8f, -0.2f), 0.085f), (V(-0.7f, r, 0.2f), V(-0.82f, r * 1.25f, 0.52f), 0.065f) })
                {
                    b.Limb(new[] { p, p.Lerp(q, 0.5f) + X * 0.03f, q }, new[] { w, w * 0.8f, w * 0.62f }, Bark, 6, seed: seed);
                    var d = (q - p).Normalized(); b.Lump(q, V(w * 0.56f, w * 0.3f, w * 0.56f), NatureMeshes.WoodCut, seed, -1, 0f);
                }
            }
            if (snow)
            {
                for (int i = 0; i < 6; i++) b.Lump(Ax(-1.25f + i * 0.5f) + V(0, r * 0.86f, 0), V(0.34f + 0.1f * H(seed, i), 0.11f + 0.05f * H(seed + 1, i), 0.24f), Snow, seed * 7 + i, 1, 0.12f);
                return b.ToMesh();
            }
            for (int i = 0; i < 9; i++) b.Lump(Ax(-1.3f + 2.6f * H(seed + 3, i)) + V(0, r * 0.93f, 0.18f * (H(seed + 4, i) - 0.5f)), V(0.2f + 0.12f * H(seed + 5, i), 0.05f, 0.13f), MossC[i % 3], i, 0, 0.25f);
            // shelves of fungus down one side
            foreach (int e in Sides)
                for (int i = 0; i < 4; i++)
                {
                    var c = Ax(e * -0.25f + e * 0.17f * i) + V(0, r * (0.1f + 0.2f * (i & 1)), e * -r * 0.95f); var s = new Vector3[4, 6]; int row = 0;
                    foreach (var (w, y) in new[] { (0.085f, -0.012f), (0.095f, 0.004f), (0.07f, 0.022f), (0f, 0.028f) }) { for (int j = 0; j < 6; j++) { float a = Mathf.Pi * j / 5f; s[row, j] = c + V(Mathf.Cos(a) * w, y, -e * Mathf.Sin(a) * w * 0.8f); } row++; }
                    b.Grid(s, Tan, inside: (_, _) => c - Y * 0.05f, colorAt: (k, _) => Palette.Hex(k switch { 0 => "#f2dcb0", 1 => "#e8a24e", 2 => "#c96f34", _ => "#a8552a" }));
                }
            int f = 0;
            foreach (var p in new[] { V(-1.1f, 0.02f, -0.42f), V(1.05f, 0.02f, 0.42f), V(0.2f, 0.02f, 0.45f) }) { for (int k = 0; k < 4; k++) Frond(b, p, D(k * 1.5f + f), 0.34f, 0.22f, Tone(FernC, 0.05f * k - 0.05f), 5); f++; }
            Toadstool(b, V(1.2f, 0, -0.42f), 0.13f, Toad, 1); Toadstool(b, V(1.34f, 0, -0.34f), 0.08f, Toad, 2); Toadstool(b, V(-1.35f, 0, 0.4f), 0.1f, Tan, 3);
            return b.ToMesh();
        }

        public static Mesh Stump(int seed, bool snow = false)
        {
            if (!Rich) return NatureMeshes.Stump(seed, snow);
            var b = new MeshBuilder(Mat.Toon);
            const float h = 0.46f; const int n = 16;
            var g = new Vector3[5, n]; int row = 0;
            foreach (var (y, r0, root) in new[] { (-0.08f, 0.42f, 0.36f), (0.05f, 0.38f, 0.2f), (0.16f, 0.355f, 0.08f), (0.3f, 0.34f, 0.03f), (h, 0.335f, 0.02f) })
            {
                for (int j = 0; j < n; j++) { float a = Mathf.Tau * j / n, q = Mathf.Max(0f, Mathf.Cos(a * 5f)); g[row, j] = D(a) * (r0 + root * q * q + ((j & 1) == 1 ? 0.018f : -0.012f)) + Y * y; }
                row++;
            }
            using (b.Of(Finish.Wood))
            {
                b.Grid(g, Bark, wrapU: true, inside: (i, _) => Y * g[i, 0].Y, colorAt: (i, j) => Tone(Bark, ((j & 1) == 1 ? 0.08f : -0.2f) - (i == 0 ? 0.1f : 0f)));
                Rings(b, Y * h, X, Y, 0.345f, n);
                b.Fan(NatureMeshes.BarkDark, Y, [V(0.02f, h + 0.02f, 0.03f), V(0.31f, h + 0.02f, 0.1f), V(0.32f, h + 0.02f, 0.06f)]);
            }
            if (snow) { b.Lump(V(0, h + 0.05f, 0), V(0.38f, 0.13f, 0.37f), Snow, seed + 9, 1, 0.1f); for (int i = 0; i < 4; i++) b.Lump(D(i * 1.6f + 0.5f) * 0.5f, V(0.18f, 0.08f, 0.14f), Snow, seed + i, 0, 0.15f); return b.ToMesh(); }
            for (int i = 0; i < 6; i++) b.Lump(D(2.4f + i * 0.5f) * ((i & 1) == 1 ? 0.3f : 0.37f) + Y * ((i & 1) == 1 ? h : 0.1f + 0.1f * H(1, i)), V(0.11f, 0.05f, 0.1f), MossC[i % 3], i, 0, 0.25f);
            for (int k = 0; k < 4; k++) Frond(b, D(3.4f) * 0.42f, D(k * 1.5f), 0.3f, 0.2f, Tone(FernC, 0.05f * k - 0.05f), 5);
            Toadstool(b, V(0.36f, 0, -0.4f), 0.13f, Toad, 1); Toadstool(b, V(0.49f, 0, -0.28f), 0.08f, Toad, 2);
            // a shoot out of the old wood
            var t = V(-0.1f, h, 0.1f); b.Limb(t, t + Y * 0.2f, 0.008f, 0.005f, NatureMeshes.LeafDark, 3);
            for (int k = 0; k < 5; k++) BuildingMesher.LeafOn(b, t + Y * (0.09f + 0.03f * k), D(k * 2.2f) + Y * 0.5f, Y, 0.1f, BuildingMesher.LeafC[k % 4]);
            return b.ToMesh();
        }
    }
}
