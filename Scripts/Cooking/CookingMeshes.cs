// What cooking looks like, sketched in tools/blender_sketch/cooking.py: the six herbs as the shops sell them (a bunch tied with
// string, each told from the others by its outline), the seven dishes with a sprig of their herb on top, and the long-handled pan
// one cooks in over any fire. Game metres, y up, standing on y = 0; the pan's grip is the origin, its handle runs out along -Z.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Cooking.Model;
using Hearthwick.Fishing;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Cooking
{
    public static class CookingMeshes
    {
        static Color C(string hex) => Palette.Hex(hex);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);
        static readonly Color String = C("#d9b98a"), Orange = C("#f08c2e"), Purple = C("#8d4a86"), Bean = C("#e9b8b8"), Honey = C("#f2b640"), Red = C("#d8402f"), Berry = C("#c42f3a"), Dark = C("#3a2350");
        static readonly Color CastIron = C("#474a54"), Wood = Palette.Wood, White = C("#f7f1e6");

        static readonly Dictionary<string, Mesh> made = new();
        static Mesh Made(string id, Action<MeshBuilder> shape)
        {
            if (made.TryGetValue(id, out var m)) return m;
            var b = new MeshBuilder();
            shape(b);
            return made[id] = b.ToMesh();
        }
        static Node3D Node(string id, Mesh m) { var n = new Node3D { Name = id }; n.AddChild(new MeshInstance3D { Mesh = m }); return n; }

        /// <summary>A herb or a dish by its id in the bag, or null: it is neither.</summary>
        public static Mesh Of(string id)
        {
            if (Recipes.Herbs.Get(id) is Herb h) return Made(id, b => Bunch(b, h.Id));
            var (herb, dish) = Recipes.Of(id);
            // (what water went into it one does not see)
            return herb == null ? null : Made(Recipes.MealId(herb.Id, dish.Id), b => Serve(b, dish.Id, herb));
        }
        public static Node3D New(string id) => Of(id) is Mesh m ? Node(id, m) : null;
        /// <summary>How tall it stands, and from how far (in heights) its picture is taken.</summary>
        public static (float Height, float Away) Size(string id)
        {
            if (Recipes.Herbs.Has(id ?? "")) return (id == Recipes.GoatsThyme ? 0.27f : 0.38f, id == Recipes.GoatsThyme ? 3.1f : 2.5f);
            return Recipes.Of(id).Dish?.Id switch
            {
                "soup" => (0.15f, 5.2f), "compote" => (0.19f, 3.9f), "roast" => (0.13f, 6.4f), "stew" => (0.2f, 4.2f), "feast" => (0.19f, 6.2f), _ => (0.11f, 7.8f),
            };
        }

        // ---------------------------------------------------------------- the herbs

        /// <summary>A leaf: two halves folded up along its rib, broadest just under the middle; seen from both sides.</summary>
        static void Oval(MeshBuilder b, Vector3 p, Vector3 way, Vector3 n, float len, float w, Color col)
        {
            way = way.Normalized();
            var s = way.Cross(n).Normalized(); n = s.Cross(way);
            Vector3 m0 = p + way * (len * 0.4f) - n * (len * 0.04f), m1 = p + way * (len * 0.75f) - n * (len * 0.06f), t = p + way * len - n * (len * 0.16f);
            foreach (int q in Sides)
            {
                Vector3 e0 = p + way * (len * 0.16f) + s * (q * w * 0.36f) + n * (w * 0.12f), e1 = p + way * (len * 0.42f) + s * (q * w * 0.5f) + n * (w * 0.16f), e2 = p + way * (len * 0.78f) + s * (q * w * 0.32f) + n * (w * 0.08f);
                var c = Tone(col, 0.06f * q);
                void Both(Vector3 x, Vector3 y, Vector3 z)
                {
                    var f = (y - x).Cross(z - x).Normalized();
                    if (f.Dot(n) < 0f) f = -f;
                    b.Triangle(x, y, z, c, f); b.Triangle(x, y, z, c.Darkened(0.12f), -f);
                }
                if (Rich) { Both(p, m0, e0); Both(e0, m0, e1); Both(m0, m1, e1); Both(e1, m1, e2); Both(m1, t, e2); }
                else { Both(p, m0, e1); Both(m0, t, e1); }
            }
        }

        static void Stick(MeshBuilder b, Vector3 from, Vector3 to, float r, Color c) => b.Sweep(new[] { from, to }, Same(r, 2), Same(r, 2), c, 4);

        /// <summary>A handful of stems through the knot, fanning out over it: does something for each (the knot, the tip, the way out, which).</summary>
        static void Stems(MeshBuilder b, int n, float h, float r0, float r1, Color col, int seed, Action<Vector3, Vector3, int> each, float r = 0.0045f)
        {
            for (int k = 0; k < n; k++)
            {
                float a = 2.4f * k + seed, q = Mathf.Sqrt((k + 0.5f) / n); var d = D(a);
                Vector3 foot = d * (r0 * q), knot = Y * 0.1f + d * (0.016f * q), tip = d * (r1 * q) + Y * (h * (1f - 0.22f * q) * (0.93f + 0.12f * H(seed, k)));
                b.Sweep(new[] { foot, knot, knot.Lerp(tip, 0.5f) + d * 0.008f, tip }, Same(r, 4), Same(r, 4), Tone(col, 0.1f * (H(seed + 1, k) - 0.5f)), N(5, 3));
                each(knot, tip, k);
            }
        }

        static void Knot(MeshBuilder b)
        {
            using var _ = b.Of(Finish.Straw);
            const float r = 0.024f;
            for (int k = 0; k < 3; k++) Turn(b, V(0, 0.088f + 0.011f * k, 0), Tone(String, -0.04f * k), N(12, 6), r, -0.0055f, r + 0.007f, 0, r, 0.0055f);
            if (!Rich) return;
            foreach (int s in Sides)
            {
                Rod(b, 0.0045f, String, V(s * 0.004f, 0.1f, -r - 0.004f), V(s * 0.035f, 0.118f, -r - 0.016f), V(s * 0.05f, 0.098f, -r - 0.012f), V(s * 0.006f, 0.096f, -r - 0.006f));
                Rod(b, 0.0045f, String, V(s * 0.003f, 0.096f, -r - 0.005f), V(s * 0.02f, 0.07f, -r - 0.014f), V(s * 0.03f, 0.04f, -r - 0.01f));
            }
        }

        static void Bunch(MeshBuilder b, string herb)
        {
            var look = Recipes.Herbs.Get(herb); Color g = C(look.Leaf), f = C(look.Flower);
            switch (herb)
            {
                case Recipes.HaresMint:   // round leaves in pairs, lilac whorls over them
                    Stems(b, 7, 0.33f, 0.03f, 0.1f, C("#7fae5c"), 1, (kn, tip, k) =>
                    {
                        for (int i = 0; i < 4; i++)
                            foreach (float s in new[] { 0f, Mathf.Pi })
                            {
                                var w = D(1.57f * i + k + s);
                                Oval(b, kn.Lerp(tip, 0.34f + 0.187f * i), w + Y * 0.35f, Y - w * 0.3f, 0.062f - 0.009f * i, 0.046f - 0.006f * i, Tone(g, 0.073f * i - 0.08f + 0.06f * H(k, i)));
                            }
                        for (int i = 0; i < 3; i++) b.Lump(tip + Y * (0.004f + 0.014f * i), V(0.013f - 0.0028f * i, 0.009f, 0.013f - 0.0028f * i), Tone(f, -0.06f * (i % 2)), k * 3 + i, N(1, 0), 0.2f);
                    });
                    break;
                case Recipes.Otterwort:   // straps bent over at the top, blue bells
                    for (int k = 0; k < 9; k++)
                    {
                        var d = D(2.4f * k); float q = Mathf.Sqrt((k + 0.5f) / 9f), h = 0.2f + 0.1f * H(5, k);
                        b.Sweep(new[] { d * (0.02f * q), Y * 0.1f + d * 0.014f, d * (0.05f + 0.05f * q) + Y * (0.1f + h * 0.62f), d * (0.1f + 0.1f * q) + Y * (0.1f + h * 0.7f) }, new[] { 0.007f, 0.008f, 0.015f, 0.003f }, Same(0.003f, 4), Tone(g, 0.22f * (H(6, k) - 0.5f)), N(5, 3));
                    }
                    Stems(b, 5, 0.34f, 0.02f, 0.07f, C("#4f9a78"), 3, (kn, tip, k) =>
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            var w = D(2.1f * i + k); Vector3 p = kn.Lerp(tip, 0.97f - 0.17f * i), q = p + w * 0.026f + Y * 0.004f;
                            Stick(b, p, q, 0.003f, g);
                            Turn(b, q - Y * 0.034f, Tone(f, 0.1f * (i % 2)), N(7, 5), 0.0185f, 0, 0.0135f, 0.008f, 0.0125f, 0.02f, 0.006f, 0.032f, 0, 0.034f);
                            if (Rich) b.Lump(q - Y * 0.034f, V(0.004f, 0.006f, 0.004f), C("#fff0a8"), i, 0, 0f);
                        }
                    });
                    break;
                case Recipes.HeronsDill:   // feathers, yellow umbels
                    Stems(b, 6, 0.36f, 0.025f, 0.11f, C("#8fb552"), 5, (kn, tip, k) =>
                    {
                        for (int i = 0; i < N(4, 2); i++)
                        {
                            var w = D(2.4f * i + k * 1.3f); Vector3 p = kn.Lerp(tip, 0.25f + 0.17f * i), e = p + w * 0.065f + Y * 0.035f, s = w.Cross(Y);
                            Stick(b, p, e, 0.002f, g);
                            for (int j = 1; j < 5; j++) { var o = p.Lerp(e, j / 4.4f); foreach (int q in Sides) b.Blade(o, o + s * (q * 0.022f) + w * 0.014f + Y * 0.008f, 0.005f, Tone(g, 0.12f * (j % 2)), 0.1f, 1); }
                        }
                        for (int j = 0; j < 8; j++)
                        {
                            var q = tip + D(Mathf.Tau * j / 7f) * (j < 7 ? 0.036f : 0f) + Y * (j == 7 ? 0.026f : 0.02f);
                            if (Rich) b.Sweep(new[] { tip - Y * 0.008f, q }, Same(0.0022f, 2), Same(0.0022f, 2), g, 3);
                            b.Lump(q, V(0.0125f, 0.008f, 0.0125f), Tone(f, -0.1f * (j % 2)), j, N(1, 0), 0.25f);
                        }
                    });
                    break;
                case Recipes.SealsSage:   // woolly grey leaves, violet spikes
                    using (b.Of(Finish.Cloth))
                        Stems(b, 6, 0.3f, 0.03f, 0.1f, C("#8a9a86"), 7, (kn, tip, k) =>
                        {
                            for (int i = 0; i < 3; i++)
                                foreach (float s in new[] { 0f, Mathf.Pi })
                                {
                                    var w = D(1.4f * i + k * 0.9f + s);
                                    Oval(b, kn.Lerp(tip, 0.22f + 0.21f * i), w + Y * 0.55f, Y - w * 0.5f, 0.088f - 0.014f * i, 0.034f, Tone(g, 0.07f * i - 0.06f + 0.08f * H(k + 9, i)));
                                }
                            if (k % 2 != 0) return;
                            Stick(b, tip, tip + Y * 0.05f, 0.003f, g);
                            for (int i = 0; i < 5; i++) b.Lump(tip + Y * (0.013f * i), V(0.0135f - 0.002f * i, 0.008f, 0.0135f - 0.002f * i), Tone(f, 0.12f * (i % 2)), k + i, N(1, 0), 0.22f);
                        });
                    break;
                case Recipes.GoatsThyme:   // a low red-stemmed bush full of pink
                    Stems(b, 11, 0.24f, 0.035f, 0.135f, C("#a4553f"), 11, (kn, tip, k) =>
                    {
                        for (int i = 0; i < N(8, 4); i++) b.Lump(kn.Lerp(tip, 0.2f + N(1, 2) * 0.095f * i) + D(2.4f * i + k) * 0.011f, V(0.0105f, 0.006f, 0.0105f), Tone(g, 0.2f * (H(k, i) - 0.4f)), k * 8 + i, 0, 0.1f);
                        for (int i = 0; i < 4; i++) b.Lump(tip + (i < 3 ? D(1.57f * i + k) * 0.009f : Y * 0.009f), V(0.0105f, 0.0085f, 0.0105f), Tone(f, 0.16f * (i % 2)), k + i, 0, 0.15f);
                    }, 0.004f);
                    break;
                default:   // bear's garlic: broad leaves, white pompoms, its bulbs below
                    for (int k = 0; k < 6; k++)
                    {
                        var d = D(Mathf.Tau * k / 6f + 0.3f); float h = 0.24f + 0.05f * H(15, k);
                        var path = new[] { d * 0.012f + Y * 0.02f, d * 0.016f + Y * 0.1f, d * 0.05f + Y * (0.1f + h * 0.5f), d * 0.115f + Y * (0.08f + h * 0.8f) };
                        b.Sweep(path, new[] { 0.006f, 0.009f, 0.034f, 0.003f }, new[] { 0.0045f, 0.005f, 0.0045f, 0.002f }, Tone(g, 0.18f * (H(16, k) - 0.4f)), N(6, 4));
                    }
                    Stems(b, 3, 0.345f, 0.015f, 0.06f, C("#7fb060"), 17, (kn, tip, k) =>
                    {
                        for (int j = 0; j < 11; j++)
                        {
                            float u = 1f - 2f * (j + 0.5f) / 11f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                            b.Lump(tip + (D(2.4f * j) * r + Y * u) * 0.021f, 0.0105f, Tone(f, j % 3 == 0 ? -0.06f : 0f), j, 0, 0.1f);
                        }
                    });
                    for (int k = 0; k < 5; k++) Turn(b, D(Mathf.Tau * k / 5f) * 0.02f + Y * 0.012f, Tone(f, -0.05f * (k % 2)), N(8, 5), 0, -0.012f, 0.011f, -0.008f, 0.014f, 0.006f, 0.007f, 0.026f, 0.005f, 0.05f);
                    break;
            }
            Knot(b);
        }

        // ---------------------------------------------------------------- the dishes

        /// <summary>The herb on top: three leaves, three buds of its flower.</summary>
        static void Sprig(MeshBuilder b, Vector3 p, Herb herb, float s, float yaw = 0f)
        {
            Color leaf = C(herb.Leaf), bud = C(herb.Flower);
            float[] a = { -0.9f, 0.9f, 0f };
            for (int i = 0; i < 3; i++) { var w = D(a[i] + yaw); Oval(b, p, w + Y * 0.45f, Y - w * 0.4f, (i < 2 ? 0.052f : 0.06f) * s, 0.032f * s, Tone(leaf, 0.08f * i)); }
            for (int i = 0; i < 3; i++) b.Lump(p + (D(2.1f * i + yaw) * 0.009f + Y * (0.014f + 0.005f * i)) * s, 0.0105f * s, Tone(bud, -0.05f * i), i, N(1, 0), 0.15f);
        }

        static void Plate(MeshBuilder b, float r, Color rim)
        {
            using var _ = b.Of(Finish.Gloss);
            Turn(b, Vector3.Zero, White, N(26, 12), r * 0.55f, 0, r * 0.62f, 0.004f, r * 0.98f, 0.022f, r, 0.027f, r * 0.95f, 0.027f);
            Dish(b, Vector3.Zero, rim, N(26, 12), r * 0.95f, 0.027f, r * 0.82f, 0.02f);
            Dish(b, Vector3.Zero, White, N(26, 12), r * 0.82f, 0.02f, r * 0.7f, 0.014f, 0, 0.011f);
        }

        /// <summary>A slice of pumpkin or apple, standing on its back in the dish.</summary>
        static void Wedge(MeshBuilder b, Vector3 p, float yaw, float s, Color col, Color rind)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Y, yaw), p));
            int n = N(7, 4);
            Vector3 P(int i, float q, float k = 1f) { float a = Mathf.Pi * i / (n - 1f); return V(s * Mathf.Cos(a) * k, s * 0.62f * Mathf.Sin(a) * k, q * s * 0.2f); }
            for (int i = 0; i + 1 < n; i++)
            {
                foreach (int q in Sides) b.Triangle(P(i, q * 0.3f, 0f), P(i, q), P(i + 1, q), col, V(0, 0, q));
                b.Quad(P(i, -1), P(i + 1, -1), P(i + 1, 1), P(i, 1), rind, (P(i, 0) + P(i + 1, 0)).Normalized());
            }
        }

        static void Berries(MeshBuilder b, Vector3 at, int n, float r, float br, Color[] cols, int seed)
        {
            using var _ = b.Of(Finish.Gloss);
            for (int k = 0; k < n; k++)
            {
                float q = Mathf.Sqrt(k / (float)n) * r;
                b.Lump(at + D(2.4f * k + seed) * q + Y * (br * (1.1f - 0.5f * q / Mathf.Max(r, 0.001f))), br, Tone(cols[k % cols.Length], 0.12f * (H(seed, k) - 0.5f)), seed + k, N(1, 0), 0.08f);
            }
        }

        static void Handles(MeshBuilder b, float x, float y, float w, float r, Color c)
        {
            foreach (int s in Sides) Rod(b, r, c, V(s * x, y, -w), V(s * (x + 0.038f), y + 0.007f, -w * 0.62f), V(s * (x + 0.038f), y + 0.007f, w * 0.62f), V(s * x, y, w));
        }

        /// <summary>A fish done over the fire: it lies on its side, its skin gone golden and brown (red: under a glaze). First in its
        /// mesh, as everything made so far is painted.</summary>
        static void Fish(MeshBuilder b, Transform3D at, string kind, float brown, Color tint)
        {
            using (b.PushXf(at)) using (b.Of(Finish.Skin)) FishMeshes.Build(b, FishKinds.All.Get(kind), Rich);
            if (brown > 0f) b.Recolour((_, _, c) => { var k = c.Lerp(tint, brown).Lerp(Colors.Black, 0.12f * (1f - c.Luminance)); k.A = c.A; return k; });
        }
        static Transform3D Lying(Vector3 p, float yaw, float len) => new Transform3D(new Basis(Y, yaw) * new Basis(Vector3.Back, Mathf.DegToRad(82f)) * Basis.FromScale(Vector3.One * len), p);

        static void Serve(MeshBuilder b, string dish, Herb herb)
        {
            int seg = N(22, 11), fill = N(18, 11);
            Color[] berries = { Berry, Dark }, bits = { Bean, C("#e8a83c"), Purple };
            var golden = C("#c98436");
            switch (dish)
            {
                case "soup":
                {
                    const float r = 0.17f;
                    Turn(b, Vector3.Zero, Wood, seg, 0, 0, r * 0.48f, 0, r * 0.46f, r * 0.12f);
                    Turn(b, Vector3.Zero, Wood, seg, r * 0.36f, r * 0.08f, r * 0.62f, r * 0.15f, r * 0.8f, r * 0.28f, r * 0.98f, r * 0.56f, r * 1.02f, r * 0.66f, r * 0.96f, r * 0.69f);
                    Dish(b, Vector3.Zero, Wood.Darkened(0.12f), seg, r * 0.96f, r * 0.69f, r * 0.9f, r * 0.58f, r * 0.8f, r * 0.42f);
                    using (b.Of(Finish.Gloss)) Turn(b, Vector3.Zero, C("#4f9a90"), seg, r * 0.935f, r * 0.45f, r * 0.985f, r * 0.47f, r * 1.02f, r * 0.55f, r * 0.985f, r * 0.57f);
                    using (b.Of(Finish.Skin)) b.Lathe(Vector3.Zero, new Vector2[] { new(r * 0.9f, r * 0.5f), new(r * 0.6f, r * 0.525f), new(0, r * 0.535f) }, C("#e89a3c"), fill);
                    for (int k = 0; k < 6; k++) b.RoundBox(D(Mathf.Tau * k / 6f + 0.3f) * (0.085f + 0.02f * (k % 2)) + Y * 0.092f, V(0.034f, 0.026f, 0.034f), 0.008f, Orange, 1);
                    for (int k = 0; k < 5; k++) Oval(b, D(1.26f * k + 0.8f) * 0.045f + Y * 0.094f, D(k * 2f) + Y * 0.3f, Y, 0.05f, 0.04f, Tone(Purple, 0.12f * (k % 2)));
                    for (int k = 0; k < 7; k++) b.Lump(D(2.4f * k + 1f) * (0.05f + 0.012f * k) + Y * 0.092f, V(0.013f, 0.009f, 0.009f), Bean, k, N(1, 0), 0f);
                    for (int k = 0; k < 3; k++) Turn(b, D(2.1f * k + 2.4f) * 0.118f + Y * 0.084f, C("#e8a83c"), 8, 0.009f, 0, 0.009f, 0.015f, 0.027f, 0.021f, 0.021f, 0.033f, 0, 0.036f);
                    Sprig(b, V(0, 0.1f, 0), herb, 1.1f);
                    break;
                }
                case "compote":
                {
                    using (b.Of(Finish.Gloss))
                    {
                        Turn(b, Vector3.Zero, C("#5678a8"), seg, 0, 0, 0.075f, 0, 0.08f, 0.008f, 0.04f, 0.02f, 0.026f, 0.04f, 0.032f, 0.052f, 0.09f, 0.07f, 0.135f, 0.105f, 0.145f, 0.125f, 0.135f, 0.128f);
                        Dish(b, Vector3.Zero, C("#5678a8"), seg, 0.135f, 0.128f, 0.12f, 0.108f);
                        using (b.Of(Finish.Skin)) b.Lathe(Vector3.Zero, new Vector2[] { new(0.128f, 0.115f), new(0.06f, 0.125f), new(0, 0.128f) }, C("#8a2648"), fill);
                    }
                    Turn(b, Vector3.Zero, Palette.Gold, seg, 0.139f, 0.11f, 0.149f, 0.124f, 0.142f, 0.131f);
                    Berries(b, V(0, 0.118f, 0), N(22, 14), 0.1f, 0.019f, new[] { Dark, Berry, C("#54306e") }, 3);
                    for (int k = 0; k < 4; k++) Wedge(b, D(1.57f * k + 0.5f) * 0.085f + Y * 0.128f, 1.57f * k, 0.034f, C("#fbe6b0"), Red);
                    Sprig(b, V(0, 0.155f, 0), herb, 1f);
                    break;
                }
                case "grilled":
                    Fish(b, Lying(V(0.012f, 0.045f, 0), 1.2f, 0.34f), "perch", 0.62f, golden);
                    Plate(b, 0.2f, C("#4f9a90"));
                    for (int k = 0; k < 3; k++)
                    {
                        var p = D(2.1f + 0.5f * k) * 0.125f + Y * (0.02f + 0.0015f * k);
                        Turn(b, p, C("#e8b52e"), N(14, 8), 0.027f, 0, 0.0285f, 0.003f, 0.0265f, 0.0065f); b.Lathe(p, new Vector2[] { new(0.0265f, 0.0065f), new(0, 0.0072f) }, C("#f6d860"), N(14, 8));
                    }
                    Berries(b, V(0.1f, 0.018f, -0.1f), 4, 0.02f, 0.011f, new[] { C("#f0e2c0") }, 9);
                    Sprig(b, V(-0.02f, 0.072f, 0.012f), herb, 1.2f, 2.2f);
                    break;
                case "roast":
                {
                    var clay = C("#b5654a");
                    using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, 1f, 0.74f)), Vector3.Zero)))
                    {
                        using (b.Of(Finish.Clay))
                        {
                            Turn(b, Vector3.Zero, clay, seg, 0, 0, 0.14f, 0, 0.155f, 0.02f, 0.165f, 0.06f, 0.175f, 0.068f, 0.168f, 0.076f, 0.152f, 0.072f);
                            Dish(b, Vector3.Zero, clay.Darkened(0.1f), seg, 0.152f, 0.072f, 0.146f, 0.04f);
                        }
                        using (b.Of(Finish.Skin)) b.Lathe(Vector3.Zero, new Vector2[] { new(0.149f, 0.052f), new(0, 0.058f) }, C("#d98a2e"), fill);
                    }
                    using (b.Of(Finish.Clay)) Handles(b, 0.162f, 0.06f, 0.03f, 0.009f, clay.Darkened(0.12f));
                    for (int k = 0; k < 5; k++) Wedge(b, V(-0.1f + 0.05f * k, 0.058f, 0.035f * (k % 2 == 0 ? 1 : -1)), 0.5f * (k % 3) - 0.4f, 0.05f, Orange, Orange.Darkened(0.22f));
                    for (int k = 0; k < 4; k++) b.Lump(V(-0.075f + 0.05f * k, 0.072f, -0.035f * (k % 2 == 0 ? 1 : -1)), V(0.022f, 0.02f, 0.022f), Tone(Red, 0.1f * (k % 2)), k, N(1, 0), 0.06f);
                    using (b.Of(Finish.Gloss)) for (int k = 0; k < 6; k++) b.Lump(V(0.1f * Mathf.Cos(2.4f * k), 0.084f, 0.062f * Mathf.Sin(2.4f * k)), V(0.016f, 0.005f, 0.013f), Honey, k, N(1, 0), 0.1f);
                    Sprig(b, V(0.01f, 0.092f, 0), herb, 1.1f, 0.6f);
                    break;
                }
                case "stew":
                    Fish(b, new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(64f)) * new Basis(Vector3.Back, 0.5f) * Basis.FromScale(Vector3.One * 0.24f), V(0.045f, 0.08f, 0.03f)), "herring", 0f, golden);
                    using (b.Of(Finish.Metal))
                    {
                        Turn(b, Vector3.Zero, CastIron, seg, 0, 0.012f, 0.1f, 0.012f, 0.145f, 0.04f, 0.16f, 0.085f, 0.148f, 0.125f, 0.156f, 0.135f, 0.146f, 0.14f);
                        Dish(b, Vector3.Zero, CastIron.Darkened(0.1f), seg, 0.146f, 0.14f, 0.136f, 0.128f, 0.138f, 0.105f);
                        for (int k = 0; k < 3; k++) { var d = D(Mathf.Tau * k / 3f + 0.5f); b.Sweep(new[] { d * 0.1f + Y * 0.03f, d * 0.112f }, new[] { 0.012f, 0.009f }, new[] { 0.012f, 0.009f }, CastIron, 6); }
                        Handles(b, 0.152f, 0.115f, 0.03f, 0.008f, CastIron);
                    }
                    using (b.Of(Finish.Skin)) b.Lathe(Vector3.Zero, new Vector2[] { new(0.137f, 0.112f), new(0.07f, 0.118f), new(0, 0.12f) }, C("#c9702e"), fill);
                    for (int k = 0; k < 5; k++) b.RoundBox(D(1.1f * k + 2.3f) * (0.075f + 0.012f * (k % 2)) + Y * 0.122f, V(0.034f, 0.026f, 0.034f), 0.008f, Orange, 1);
                    for (int k = 0; k < 6; k++) b.Lump(D(2.4f * k + 1f) * (0.03f + 0.014f * k) + Y * 0.121f, V(0.013f, 0.008f, 0.009f), Bean, k, N(1, 0), 0f);
                    for (int k = 0; k < 2; k++) foreach (int q in Sides) b.Lump(D(3.5f + k) * 0.1f + V(0, 0.124f + 0.006f * q, 0.004f * q), V(0.024f, 0.009f, 0.019f), C("#f2dcc0"), k, N(1, 0), 0.05f);
                    Sprig(b, V(-0.05f, 0.128f, -0.02f), herb, 1.15f, 3.6f);
                    break;
                case "glazed":
                    Fish(b, Lying(V(0, 0.052f, 0.005f), 1.75f, 0.33f), "trout", 0.6f, C("#c4552f"));
                    Plate(b, 0.2f, C("#b5503c"));
                    using (b.Of(Finish.Skin)) using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, 1f, 0.72f)), Y * 0.014f))) b.Lathe(Vector3.Zero, new Vector2[] { new(0.138f, 0), new(0.126f, 0.006f), new(0, 0.007f) }, C("#9c2440"), fill);
                    Berries(b, V(0.075f, 0.02f, -0.075f), 8, 0.045f, 0.014f, berries, 4); Berries(b, V(-0.1f, 0.02f, 0.06f), 6, 0.035f, 0.014f, berries, 6);
                    using (b.Of(Finish.Gloss)) for (int k = 0; k < 5; k++) b.Lump(V(-0.08f + 0.04f * k, 0.083f, 0.012f * Mathf.Sin(k * 2f)), V(0.018f, 0.005f, 0.014f), C("#c42f4a"), k, N(1, 0), 0.12f);
                    Sprig(b, V(0, 0.083f, 0), herb, 1.2f, 1.2f);
                    break;
                default:   // the feast
                {
                    Fish(b, Lying(V(0.075f, 0.062f, -0.035f), 1.9f, 0.34f), "perch", 0.62f, golden);
                    b.RoundBox(V(0, 0.016f, 0), V(0.5f, 0.026f, 0.32f), 0.012f, Palette.WoodLight, 2);
                    Handles(b, 0.246f, 0.018f, 0.05f, 0.009f, Palette.Wood);
                    int m = N(20, 10);
                    Vector2[] pr = { new(0.05f, 0), new(0.095f, 0.02f), new(0.112f, 0.065f), new(0.1f, 0.105f), new(0.082f, 0.122f), new(0.07f, 0.116f) };
                    var at = V(-0.12f, 0.028f, 0.02f); var g = new Vector3[pr.Length, m];
                    for (int i = 0; i < pr.Length; i++) for (int j = 0; j < m; j++) g[i, j] = at + D(Mathf.Tau * j / m) * (pr[i].X * ((j & 1) == 1 ? 0.92f : 1.03f)) + Y * pr[i].Y;
                    b.Grid(g, Orange, wrapU: true, inside: (_, _) => at + Y * 0.05f, colorAt: (i, j) => Tone(Orange, (j & 1) == 1 ? -0.1f : 0.03f));
                    using (b.Of(Finish.Skin)) b.Lathe(at, new Vector2[] { new(0.076f, 0.11f), new(0.04f, 0.115f), new(0, 0.117f) }, C("#d9782e"), N(16, 10));
                    Berries(b, at + Y * 0.112f, 7, 0.05f, 0.012f, bits, 2);
                    for (int k = 0; k < 2; k++) PropMeshes.Fruit(b, V(0.05f + 0.062f * k, 0.056f, 0.095f), 0.031f, Tone(Red, 0.1f * k), k);
                    Berries(b, V(0.19f, 0.028f, 0.09f), 9, 0.042f, 0.013f, berries, 5); Berries(b, V(-0.02f, 0.028f, -0.12f), 6, 0.03f, 0.013f, new[] { Dark }, 8);
                    Sprig(b, V(0.075f, 0.094f, -0.035f), herb, 1.3f, 2f); Sprig(b, V(-0.205f, 0.03f, -0.09f), herb, 1.1f, 2.6f);
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- the pan and the spoon

        /// <summary>Where the pan's middle is, from its grip.</summary>
        public static readonly Vector3 PanAt = V(0, -0.075f, -0.57f);

        /// <summary>The pan with something in it, whose herb gives the sprig on top (null: just what is in every pan).</summary>
        public static Mesh Pan(string herb) => Made("pan_" + herb, b =>
        {
            b.Sweep(new[] { V(0, 0, 0.09f), V(0, 0.004f, 0), V(0, 0.002f, -0.1f) }, new[] { 0.011f, 0.014f, 0.011f }, new[] { 0.011f, 0.014f, 0.011f }, Wood, 8);
            using (b.Of(Finish.Metal))
            {
                b.Sweep(new[] { V(0, 0.002f, -0.09f), V(0, 0.004f, -0.3f), V(0, -0.004f, -0.42f) }, new[] { 0.0095f, 0.008f, 0.011f }, new[] { 0.006f, 0.005f, 0.007f }, CastIron, 7);
                Turn(b, PanAt, CastIron, N(24, 12), 0, 0, 0.115f, 0, 0.135f, 0.012f, 0.155f, 0.07f, 0.166f, 0.082f, 0.158f, 0.087f);
                Dish(b, PanAt, CastIron.Darkened(0.1f), N(24, 12), 0.158f, 0.087f, 0.146f, 0.078f, 0.14f, 0.045f);
            }
            using (b.Of(Finish.Skin)) b.Lathe(PanAt, new Vector2[] { new(0.146f, 0.055f), new(0.07f, 0.062f), new(0, 0.064f) }, C("#d9782e"), N(18, 12));
            Color[] cube = { Orange, C("#f0cf8e"), Purple };
            for (int k = 0; k < 6; k++) b.RoundBox(PanAt + D(1.05f * k) * (0.08f + 0.015f * (k % 2)) + Y * 0.066f, V(0.034f, 0.026f, 0.034f), 0.008f, cube[k % 3], 1);
            Berries(b, PanAt + Y * 0.058f, 7, 0.05f, 0.012f, new[] { Bean, Red }, 3);
            if (Recipes.Herbs.Get(herb ?? "") is Herb h) Sprig(b, PanAt + Y * 0.072f, h, 1.1f);
        });

        /// <summary>A wooden spoon: its grip the origin, the bowl of it out along -Y.</summary>
        public static Mesh Spoon => Made("spoon", b =>
        {
            b.Sweep(new[] { V(0, 0.08f, 0), V(0, 0, 0), V(0, -0.17f, 0) }, new[] { 0.009f, 0.007f, 0.006f }, new[] { 0.009f, 0.007f, 0.006f }, Palette.WoodLight, 6);
            b.Ellipsoid(V(0, -0.2f, 0), V(0.024f, 0.036f, 0.01f), Palette.WoodLight, 6, 9);
        });
    }
}
