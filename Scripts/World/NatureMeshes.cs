// Meshes of the wild plants and crops, in the chunky faceted look of Art/Faceted.cs (few faces: they are drawn by the
// thousand): trees (near and far, low-detail versions), bushes, grass patches, tall grass, ferns, wildflowers, clover,
// reeds and cattails, lily pads, fallen logs, stumps, rocks and mushrooms, and the field crops (wheat, cabbages,
// pumpkins, lavender, beans, lettuce), and what grows in the snowy north (spruces, firs and pines with snow lying on
// their boughs, a leafless tree, snow on the bushes, rocks and dead wood, drifts of snow). Local metres, standing on
// y = 0. Swaying plants are built with a Foliage material (Instancer.cs). The shapes were sketched in Blender first:
// tools/blender_sketch/vegetation.py mirrors this file plant by plant.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public static partial class NatureMeshes
    {
        static Color C(string h) => Color.FromHtml(h);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        public static readonly Color Bark = C("#8a5a3a"), BarkDark = C("#6b4129"), WoodCut = C("#e2b77e"), WoodRing = C("#c8915e");
        public static readonly Color Moss = C("#7fb05a"), GrassG = C("#6fb94f"), GrassLight = C("#8fcc5c"), GrassDry = C("#b8c46a");
        public static readonly Color Leaf = C("#5fae4b"), LeafDark = C("#3f8a3a"), FernG = C("#5cae52");
        public static readonly Color Wheat = C("#e8c46a"), WheatDark = C("#c99a45"), Cabbage = C("#9ccc65"), CabbageDark = C("#6fa64a");
        public static readonly Color GreenPumpkin = C("#6fa03c"), Lavender = C("#9a7fd6"), LavenderLeaf = C("#8fae86");
        public static readonly Color Cattail = C("#7a4a2e"), Reed = C("#7fae58"), LilyPad = C("#5aa844");
        public static readonly Color Birch = C("#f1ede2"), BirchMark = C("#3a3236"), BirchLeaf = C("#a9cf5a");
        public static readonly Color Gold = C("#f2c14e"), White = C("#fbf7ee"), Stone = C("#a7a59f");
        /// <summary>Snow lying on things (bluer at its edges), the dark bark of the north's trees, reeds in winter.</summary>
        public static readonly Color Snow = C("#f4f7fa"), SnowEdge = C("#dbe6f2"), BarkCold = C("#5d4636"), ReedDry = C("#c9b98a");

        static Mesh Done(MeshBuilder b) => b.ToMesh();

        // ------------------------------------------------------------------ trees

        public enum TreeShape { Oak, Poplar, Umbrella, Birch, Fir, TallPine, Spruce, Bare }

        /// <summary>The leaf colour of a tree whose crown takes the per-instance tint: grey shades marked for it.</summary>
        public static Color TintLeaf(float v) => Foliage.Tint(new Color(v, v, v));
        /// <summary>The leaf colours of a tree of one fixed colour.</summary>
        public static Func<float, Color> Leaves(Color c) => v => new Color(c.R * v, c.G * v, c.B * v).Lightened(0.1f);

        static void Roots(MeshBuilder b, float r0, int n, int seed, Color col)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + Faceted.H(seed, 300 + i) * 0.8f;
                var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.Limb(new[] { d * r0 * 0.35f + V(0, 0.5f, 0), d * (r0 + 0.2f) + V(0, 0.14f, 0), d * (r0 + 0.55f) + V(0, -0.14f, 0) }, new[] { r0 * 0.42f, r0 * 0.3f, 0.03f }, col, 5, seed: seed + i);
            }
        }

        static void Crown(MeshBuilder b, (Vector3 C, Vector3 R, float V)[] lumps, Func<float, Color> leaf, int seed, bool far, float rough = 0.17f)
        {
            // (the far crown is the same lumps with 20 faces each: it lies inside the near one)
            for (int i = 0; i < lumps.Length; i++)
                b.Lump(lumps[i].C, lumps[i].R, leaf(lumps[i].V), seed * 100 + i, far ? 0 : 1, rough, far ? 0.6f : 0.38f);
        }

        // the clouds of the crowns (middle, half extents, shade)
        static readonly (Vector3, Vector3, float)[] OakCrown =
        {
            (V(0, 3.75f, 0), V(1.7f, 1.15f, 1.6f), 0.88f), (V(1.2f, 3.05f, 0.45f), V(1.15f, 0.82f, 1.05f), 0.78f), (V(-1.15f, 3.15f, -0.35f), V(1.2f, 0.85f, 1.1f), 0.84f),
            (V(0.15f, 4.65f, -0.15f), V(1.1f, 0.78f, 1.0f), 1.0f), (V(-0.25f, 3.2f, 1.15f), V(1.0f, 0.72f, 0.9f), 0.8f), (V(0.3f, 3.3f, -1.2f), V(0.95f, 0.7f, 0.9f), 0.92f),
        };
        static readonly (Vector3, Vector3, float)[] UmbrellaCrown =
        {
            (V(0.9f, 3.75f, 0.25f), V(1.55f, 0.62f, 1.35f), 0.9f), (V(-1.0f, 3.25f, -0.3f), V(1.35f, 0.56f, 1.2f), 0.8f), (V(-0.1f, 4.55f, -0.05f), V(1.45f, 0.64f, 1.3f), 1.0f),
            (V(0.2f, 2.95f, 1.0f), V(0.9f, 0.45f, 0.85f), 0.78f), (V(-0.3f, 3.95f, 0.95f), V(0.8f, 0.42f, 0.75f), 0.92f),
        };
        static readonly (Vector3, Vector3, float)[] BirchCrown =
        {
            (V(0.05f, 4.7f, 0), V(0.85f, 0.95f, 0.8f), 1.0f), (V(0.72f, 3.75f, 0.2f), V(0.72f, 0.62f, 0.68f), 0.86f), (V(-0.68f, 4.0f, -0.25f), V(0.7f, 0.65f, 0.68f), 0.92f),
            (V(0.1f, 3.35f, -0.65f), V(0.62f, 0.52f, 0.6f), 0.8f), (V(-0.2f, 3.1f, 0.62f), V(0.6f, 0.5f, 0.58f), 0.84f),
        };
        static (Vector3, Vector3, float)[] PoplarCrown()
        {
            float[] ws = { 0.85f, 1.08f, 1.12f, 1.02f, 0.9f, 0.76f, 0.6f, 0.42f };
            var lumps = new (Vector3, Vector3, float)[ws.Length];
            for (int i = 0; i < ws.Length; i++)
            {
                float a = i * 2.4f, d = 0.26f * ws[i];
                lumps[i] = (V(Mathf.Cos(a) * d, 1.75f + i * 0.6f, Mathf.Sin(a) * d), V(ws[i] * 0.82f, 0.6f, ws[i] * 0.82f), 0.8f + 0.2f * i / 7f);
            }
            return lumps;
        }

        /// <summary>One tier of a conifer, under snow in the north: near, the snow lies on it as a layer of its own; far,
        /// the tier just runs from white at the trunk to green at its tips.</summary>
        static void Bough(MeshBuilder b, bool far, bool snow, float yt, float rt, float yb, float rb, Color top, Color low, int sides, float yaw, float droop, int seed, float cover = 0.62f)
        {
            if (snow && far) { b.Tier(Vector3.Zero, yt, rt, yb, rb, Snow, low, sides, yaw, droop, seed, false); return; }
            b.Tier(Vector3.Zero, yt, rt, yb, rb, top, low, sides, yaw, droop, seed, !far);
            if (snow) b.SnowTier(Vector3.Zero, yt, rt, yb, rb, Snow, SnowEdge, sides, yaw, droop, seed, cover);
        }

        /// <summary>A tree. leaf(shade) colours its crown (TintLeaf: by the per-instance tint; Leaves(c): one colour).
        /// far: the low-detail version that is always drawn; it sits just inside the near one, so up close it is hidden.
        /// fruit: apples in the crown (the oak). snow: snow lies on it (the conifers, the bare tree).</summary>
        public static Mesh Tree(TreeShape shape, Func<float, Color> leaf, bool far = false, Color? fruit = null, bool snow = false)
        {
            if (!far && Rich && shape != TreeShape.Bare) return RichTree(shape, leaf, fruit, snow);
            bool conifer = shape is TreeShape.Fir or TreeShape.TallPine or TreeShape.Spruce;
            var b = new MeshBuilder(far ? Foliage.Still : conifer ? Foliage.Pine : Foliage.Tree);
            if (far) b.Xf = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.97f), Vector3.Zero);
            int ts = far ? 4 : 7;
            switch (shape)
            {
                case TreeShape.Oak:
                {
                    // the broad tree of the lowlands: a kinked trunk with roots, two boughs, a crown of six clouds
                    var bark = Palette.Wood;
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.04f, 0.7f, 0.02f), V(-0.08f, 1.6f, -0.02f), V(0.02f, 2.5f, 0.03f), V(0.05f, 3.3f, 0) }, new[] { 0.36f, 0.27f, 0.23f, 0.19f, 0.1f }, bark, ts, seed: 1);
                    if (!far)
                    {
                        Roots(b, 0.3f, 4, 11, bark.Darkened(0.05f));
                        b.Limb(new[] { V(-0.06f, 1.7f, 0), V(0.7f, 2.35f, 0.25f), V(1.15f, 2.8f, 0.42f) }, new[] { 0.12f, 0.085f, 0.05f }, bark, 5, seed: 2);
                        b.Limb(new[] { V(0, 1.9f, 0), V(-0.6f, 2.5f, -0.2f), V(-1.05f, 2.95f, -0.32f) }, new[] { 0.11f, 0.08f, 0.05f }, bark, 5, seed: 3);
                    }
                    var lumps = OakCrown;
                    Crown(b, lumps, leaf, 21, far);
                    if (fruit is Color fc)
                    {
                        var rnd = new Random(6);
                        for (int i = 0; i < (far ? 5 : 11); i++)
                        {
                            var (c, r, _) = lumps[rnd.Next(lumps.Length)];
                            float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, -0.5f, 0.5f);
                            b.Lump(c + V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el)) * r * 1.02f, far ? 0.2f : 0.15f, fc, 400 + i, 0, 0.05f);
                        }
                    }
                    break;
                }
                case TreeShape.Poplar:
                {
                    // a tall column of stacked clouds on a short trunk
                    var bark = Palette.Wood.Darkened(0.06f);
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.03f, 0.8f, 0), V(0, 1.9f, 0.02f) }, new[] { 0.27f, 0.2f, 0.15f }, bark, far ? 4 : 6, seed: 5);
                    if (!far) Roots(b, 0.22f, 3, 12, bark.Darkened(0.05f));
                    var lumps = PoplarCrown();
                    Crown(b, lumps, leaf, 22, far, 0.15f);
                    break;
                }
                case TreeShape.Umbrella:
                {
                    // a leaning trunk that forks into three boughs, each carrying a wide flat cloud
                    var bark = Palette.Wood;
                    var fork = V(0.05f, 1.9f, 0.05f);
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.16f, 0.9f, 0), fork }, new[] { 0.33f, 0.23f, 0.18f }, bark, ts, seed: 6);
                    var forks = new[] { new[] { fork, V(0.6f, 2.7f, 0.2f), V(0.9f, 3.5f, 0.25f) }, new[] { fork, V(-0.55f, 2.55f, -0.2f), V(-1.0f, 3.05f, -0.3f) }, new[] { fork, V(0, 3.0f, -0.12f), V(-0.08f, 4.2f, -0.05f) } };
                    for (int i = 0; i < forks.Length; i++) b.Limb(forks[i], new[] { 0.15f, 0.1f, 0.06f }, bark, far ? 4 : 5, seed: 7 + i);
                    if (!far) Roots(b, 0.27f, 4, 13, bark.Darkened(0.05f));
                    Crown(b, UmbrellaCrown, leaf, 23, far, 0.2f);
                    break;
                }
                case TreeShape.Birch:
                {
                    // a slim white trunk with dark bands and small, airy clouds up its length
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.05f, 1.2f, 0), V(-0.04f, 2.6f, 0.03f), V(0.06f, 3.9f, 0), V(0.03f, 4.9f, 0) }, new[] { 0.19f, 0.15f, 0.12f, 0.08f, 0.04f }, Birch, far ? 4 : 6, seed: 8);
                    if (!far)
                    {
                        var rnd = new Random(1);
                        for (int i = 0; i < 8; i++)
                        {
                            float y = 0.3f + i * 0.42f + Rf(rnd, -0.1f, 0.1f), a = Rf(rnd, 0, Mathf.Tau), r = 0.185f - y * 0.027f;
                            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a), V(0.03f * Mathf.Sin(y), y, 0))))
                                b.Box(V(0, 0, r), V(Rf(rnd, 0.1f, 0.18f), 0.045f, 0.03f), BirchMark);
                        }
                        b.Limb(new[] { V(0, 2.5f, 0), V(0.45f, 3.2f, 0.12f), V(0.7f, 3.6f, 0.2f) }, new[] { 0.06f, 0.045f, 0.03f }, Birch, 4, seed: 9);
                        b.Limb(new[] { V(0, 2.9f, 0), V(-0.4f, 3.5f, -0.15f), V(-0.65f, 3.85f, -0.25f) }, new[] { 0.055f, 0.04f, 0.03f }, Birch, 4, seed: 10);
                    }
                    Crown(b, BirchCrown, leaf, 24, far, 0.18f);
                    break;
                }
                case TreeShape.Fir:
                {
                    // the conifer: four tiers of creased, drooping boughs
                    b.Limb(new[] { V(0, -0.3f, 0), V(0, 1.3f, 0) }, new[] { 0.3f, 0.2f }, Palette.WoodDark, far ? 4 : 6, seed: 14);
                    var tiers = new[] { (2.7f, 0.5f, 1.0f, 1.75f), (3.75f, 0.4f, 2.2f, 1.42f), (4.8f, 0.28f, 3.4f, 1.08f), (6.0f, 0f, 4.5f, 0.74f) };
                    for (int i = 0; i < tiers.Length; i++)
                    {
                        var (yt, rt, yb, rb) = tiers[i];
                        Bough(b, far, snow, yt, rt, yb, rb, leaf(0.9f + 0.033f * i), leaf(0.66f + 0.05f * i), 7, i * 0.45f, 0.3f - i * 0.04f, 30 + i);
                    }
                    break;
                }
                case TreeShape.Spruce:
                {
                    // the spruce of the north: a slim spire of six tiers, their boughs hanging low under the snow
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.02f, 1.2f, 0) }, new[] { 0.26f, 0.17f }, BarkCold, far ? 4 : 6, seed: 16);
                    var tiers = new[] { (2.6f, 0.38f, 0.9f, 1.3f), (3.7f, 0.32f, 2.0f, 1.12f), (4.8f, 0.26f, 3.1f, 0.94f), (5.9f, 0.2f, 4.2f, 0.76f), (7.0f, 0.12f, 5.3f, 0.58f), (8.3f, 0f, 6.4f, 0.42f) };
                    for (int i = 0; i < tiers.Length; i++)
                    {
                        var (yt, rt, yb, rb) = tiers[i];
                        Bough(b, far, snow, yt, rt, yb, rb, leaf(0.86f + 0.028f * i), leaf(0.62f + 0.04f * i), 6, i * 0.55f, 0.42f - i * 0.04f, 110 + i, 0.66f);
                    }
                    break;
                }
                case TreeShape.Bare:
                {
                    // a leafless tree in winter: a dark, kinked trunk, five crooked boughs with twigs, snow lying on them
                    var bark = BarkCold;
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.05f, 0.9f, 0.02f), V(-0.07f, 1.9f, -0.03f), V(0.03f, 2.9f, 0.02f), V(0, 3.5f, 0) }, new[] { 0.34f, 0.26f, 0.21f, 0.16f, 0.1f }, bark, far ? 4 : 7, seed: 17);
                    if (!far) Roots(b, 0.28f, 4, 18, bark.Darkened(0.05f));
                    var boughs = new[]
                    {
                        (V(-0.05f, 2.0f, 0), V(0.95f, 2.75f, 0.3f), V(1.5f, 3.7f, 0.45f)), (V(0, 2.3f, 0), V(-0.85f, 3.0f, -0.4f), V(-1.3f, 4.0f, -0.75f)), (V(0.02f, 2.8f, 0), V(0.3f, 3.7f, -0.9f), V(0.55f, 4.7f, -1.35f)),
                        (V(0, 3.0f, 0), V(-0.45f, 3.9f, 0.85f), V(-0.6f, 4.9f, 1.3f)), (V(0, 3.4f, 0), V(0.12f, 4.5f, 0.1f), V(-0.05f, 5.6f, 0.05f)),
                    };
                    var rnd = new Random(7);
                    for (int i = 0; i < boughs.Length; i++)
                    {
                        var (p0, p1, p2) = boughs[i];
                        b.Limb(new[] { p0, p1, p2 }, new[] { 0.12f, 0.08f, 0.03f }, bark, far ? 3 : 5, seed: 20 + i);
                        if (far) continue;
                        // two twigs off each bough
                        for (int k = 0; k < 2; k++)
                        {
                            var at = p1.Lerp(p2, 0.45f + 0.4f * k);
                            float a = Rf(rnd, 0, Mathf.Tau);
                            var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * Rf(rnd, 0.35f, 0.6f) + Vector3.Up * Rf(rnd, 0.35f, 0.7f);
                            b.Limb(at, at + o, 0.04f, 0f, bark, 3, seed: 40 + i * 2 + k);
                        }
                        if (!snow) continue;
                        b.Lump(p1 + Vector3.Up * 0.1f, V(0.3f, 0.09f, 0.2f), Snow, 300 + i, 0, 0.18f);
                        b.Lump(p1.Lerp(p2, 0.55f) + Vector3.Up * 0.07f, V(0.2f, 0.07f, 0.15f), Snow, 320 + i, 0, 0.18f);
                    }
                    if (snow && !far) b.Lump(V(0, 2.05f, 0), V(0.3f, 0.1f, 0.28f), Snow, 340, 0, 0.18f);
                    break;
                }
                default:
                {
                    // a tall bare trunk with snapped stubs, its boughs only near the top
                    var bark = C("#a5694a");
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.05f, 2.5f, 0.02f), V(-0.04f, 5.2f, 0), V(0.02f, 7.6f, 0.02f), V(0, 8.9f, 0) }, new[] { 0.27f, 0.2f, 0.15f, 0.09f, 0f }, bark, far ? 4 : 6, seed: 15);
                    if (!far)
                    {
                        var rnd = new Random(4);
                        for (int i = 0; i < 5; i++)
                        {
                            float y = 1.6f + i * 0.85f, a = Rf(rnd, 0, Mathf.Tau);
                            var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                            b.Limb(d * 0.12f + V(0, y, 0), d * Rf(rnd, 0.5f, 0.8f) + V(0, y + Rf(rnd, 0.1f, 0.3f), 0), 0.05f, 0f, bark, 4, seed: 40 + i);
                        }
                    }
                    var tufts = new[] { (5.3f, 0.14f, 4.6f, 0.95f, 0.5f, 0.74f), (6.5f, 0.12f, 5.7f, 1.15f, 0f, 0.8f), (7.6f, 0.1f, 6.8f, 0.95f, 0.9f, 0.86f), (8.9f, 0f, 7.8f, 0.62f, 0.3f, 0.92f) };
                    for (int i = 0; i < tufts.Length; i++)
                    {
                        var (yt, rt, yb, rb, yaw, v) = tufts[i];
                        Bough(b, far, snow, yt, rt, yb, rb, leaf(v + 0.06f), leaf(v - 0.08f), 6, yaw, 0.32f, 60 + i, 0.7f);
                    }
                    break;
                }
            }
            return Done(b);
        }

        /// <summary>The third, distant version of a tree (past the far one: Vegetation): a few dozen faces in the far
        /// tree's outline. A broad crown is one lump round all its clouds, a conifer two tiers round all of its, on a
        /// trunk of three sides; the bare tree its trunk and five straight boughs. It takes over from the far version at
        /// one distance (it is not drawn inside it), so it need not lie within it.</summary>
        public static Mesh TreeDistant(TreeShape shape, Func<float, Color> leaf, bool snow = false)
        {
            var b = new MeshBuilder(Foliage.Still);
            b.Xf = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.97f), Vector3.Zero);
            // one lump round a crown's clouds: centre and half extents of their bounds (a little less: a lump's faces
            // cut inside its corners, the clouds' union is not a full box), coloured as their average shade
            void Crown(float x0, float x1, float y0, float y1, float z0, float z1, float v, int seed) =>
                b.Lump(V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), V(x1 - x0, y1 - y0, z1 - z0) * 0.49f, leaf(v), seed, GraphicsFeature.Started.PlainShapes ? -1 : 0, 0.1f, 0.6f);
            // the two tiers round a conifer's: the upper half of its tiers and the lower, white on top in the snow
            void Spire(float top, float mid, float rMid, float bottom, float rBottom, float vTop, float vLow, int sides)
            {
                var hi = snow ? Snow : leaf(vTop);
                if (GraphicsFeature.Started.PlainShapes) { b.Tier(Vector3.Zero, top, 0f, bottom, rBottom, hi, leaf(vLow), 4, 0f, 0.25f, 70, false); return; }
                b.Tier(Vector3.Zero, top, 0f, mid, rMid, hi, leaf(vLow + 0.05f), sides, 0f, 0.15f, 70, false);
                b.Tier(Vector3.Zero, mid + (top - mid) * 0.35f, rMid * 0.4f, bottom, rBottom, hi, leaf(vLow), sides, 0.5f, 0.25f, 71, false);
            }
            switch (shape)
            {
                case TreeShape.Oak:
                    b.Limb(V(0, -0.3f, 0), V(0.03f, 3.0f, 0), 0.32f, 0.16f, Palette.Wood, 3, seed: 1);
                    Crown(-2.35f, 2.35f, 2.2f, 5.43f, -2.1f, 2.05f, 0.87f, 21);
                    break;
                case TreeShape.Poplar:
                    b.Limb(V(0, -0.3f, 0), V(0, 1.9f, 0), 0.25f, 0.15f, Palette.Wood.Darkened(0.06f), 3, seed: 5);
                    Crown(-1.15f, 1.15f, 1.15f, 6.55f, -1.15f, 1.15f, 0.9f, 22);
                    break;
                case TreeShape.Umbrella:
                    b.Limb(V(0, -0.3f, 0), V(0.1f, 2.6f, 0.05f), 0.3f, 0.15f, Palette.Wood, 3, seed: 6);
                    Crown(-2.4f, 2.45f, 2.5f, 5.2f, -1.55f, 1.95f, 0.88f, 23);
                    break;
                case TreeShape.Birch:
                    b.Limb(V(0, -0.3f, 0), V(0.03f, 3.6f, 0), 0.17f, 0.08f, Birch, 3, seed: 8);
                    Crown(-1.4f, 1.45f, 2.6f, 5.65f, -1.25f, 1.2f, 0.9f, 24);
                    break;
                case TreeShape.Fir:
                    Spire(6.0f, 3.4f, 1.3f, 0.75f, 1.75f, 0.98f, 0.7f, 5);
                    break;
                case TreeShape.Spruce:
                    b.Limb(V(0, -0.3f, 0), V(0, 1.0f, 0), 0.24f, 0.17f, BarkCold, 3, seed: 16);
                    Spire(8.3f, 3.6f, 0.95f, 0.55f, 1.32f, 0.97f, 0.66f, 5);
                    break;
                case TreeShape.Bare:
                {
                    var bark = BarkCold;
                    b.Limb(new[] { V(0, -0.3f, 0), V(0.05f, 1.9f, 0), V(0, 3.5f, 0) }, new[] { 0.32f, 0.2f, 0.1f }, bark, 3, seed: 17);
                    foreach (var (p0, p2) in new[] { (V(-0.05f, 2.0f, 0), V(1.5f, 3.7f, 0.45f)), (V(0, 2.3f, 0), V(-1.3f, 4.0f, -0.75f)), (V(0.02f, 2.8f, 0), V(0.55f, 4.7f, -1.35f)),
                        (V(0, 3.0f, 0), V(-0.6f, 4.9f, 1.3f)), (V(0, 3.4f, 0), V(-0.05f, 5.6f, 0.05f)) })
                        b.Limb(p0, p2, 0.11f, 0.04f, snow ? bark.Lerp(Snow, 0.25f) : bark, 3, seed: 20);
                    break;
                }
                default:
                    // the tall pine: its long bare trunk, the tufts at the top
                    b.Limb(V(0, -0.3f, 0), V(0, 8.0f, 0), 0.26f, 0.08f, C("#a5694a"), 3, seed: 15);
                    Spire(8.9f, 6.6f, 0.9f, 4.35f, 1.12f, 0.98f, 0.72f, 5);
                    break;
            }
            return Done(b);
        }

        /// <summary>A low, loose bush to walk through: leafy clumps on a ring round a shallower middle, with smaller tufts on
        /// top, its crown below a villager's chin. Each clump carries its centre in the UVs, so Foliage.Bush leans whole
        /// clumps aside round a body (branches pushed apart) rather than warping the leaves. dots: berries or blossom.
        /// snow: the tufts on top are snow. far: the low-detail version that is always drawn, as the far trees are: the
        /// same clumps with 20 faces each (so it lies inside the near one), less the faces hidden in the other clumps or
        /// under the ground; the berries or the blossom are a few of its faces in their colour.</summary>
        public static Mesh Bush(Color c, int seed, Color? dots = null, bool snow = false, bool far = false, bool blossom = false)
        {
            var b = new MeshBuilder(Foliage.Bush);
            var rnd = new Random(seed);
            var clumps = new System.Collections.Generic.List<(Vector3 C, Vector3 R)>();
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + Rf(rnd, -0.2f, 0.2f), d = Rf(rnd, 0.38f, 0.48f);
                float r = Rf(rnd, 0.32f, 0.4f);
                clumps.Add((V(Mathf.Cos(a) * d, r * 0.72f, Mathf.Sin(a) * d), V(r, r * 0.92f, r)));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3 + Rf(rnd, 0.2f, 0.7f), d = Rf(rnd, 0.14f, 0.2f);
                float r = Rf(rnd, 0.27f, 0.33f);
                clumps.Add((V(Mathf.Cos(a) * d, 0.52f + Rf(rnd, -0.03f, 0.04f), Mathf.Sin(a) * d), V(r, r * 0.88f, r)));
            }
            for (int i = 0; i < clumps.Count; i++)
            {
                var (cc, rr) = clumps[i];
                var col = i >= n ? c.Lightened(0.03f + 0.03f * (i - n)) : i % 2 == 0 ? c.Darkened(0.07f) : c.Darkened(0.01f);
                if (snow && i >= n) col = Snow;
                b.UvOverride = new Vector2(cc.X, cc.Z);
                // (the dots' places are drawn whether they are used or not, so near and far stay alike)
                var dotDir = new Vector3[2]; var dotCol = new Color[2];
                if (dots is Color dc)
                    for (int k = 0; k < 2; k++)
                    {
                        float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, 0.1f, 1.1f);
                        dotDir[k] = V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el));
                        dotCol[k] = dc.Lightened(Rf(rnd, 0f, 0.1f));
                    }
                if (!far && Rich)
                {
                    if (i == 0)
                    {
                        // (all of them at once: the leaves of one keep out of the others)
                        var all = new (Vector3, Vector3, float)[clumps.Count];
                        for (int k = 0; k < all.Length; k++) all[k] = (clumps[k].C, clumps[k].R, 1f);
                        Foliated(b, all, v => new Color(c.R * v, c.G * v, c.B * v, c.A), seed + 40, 170f, 0.21f, 0.2f, 0.48f, k => b.UvOverride = new Vector2(all[k].Item1.X, all[k].Item1.Z));
                        b.UvOverride = new Vector2(cc.X, cc.Z);
                    }
                    if (snow && i >= n) b.Lump(cc + V(0, 0.1f, 0), V(rr.X * 0.97f, rr.Y * 0.74f, rr.Z * 0.97f), Snow, seed * 60 + i, 1, 0.16f);
                    if (dots != null)
                        for (int k = 0; k < 3; k++)
                        {
                            var d = k < 2 ? dotDir[k] : (dotDir[0] + dotDir[1].Cross(Vector3.Up) + V(0, 0.3f, 0)).Normalized();
                            var p = cc + d * rr * 1.14f;
                            if (blossom) Rose(b, p, (d + V(0, 0.3f, 0)).Normalized(), 0.085f, dotCol[k % 2], seed * 9 + i * 3 + k);
                            else b.Lump(p, 0.052f, dotCol[k % 2], seed * 9 + i * 3 + k, 0, 0.05f, 0.7f);
                        }
                    continue;
                }
                if (!far)
                {
                    b.Lump(cc, rr, col, seed * 50 + i, 1, 0.2f);
                    if (dots != null)
                        for (int k = 0; k < 2; k++) b.Lump(cc + dotDir[k] * rr, 0.065f, dotCol[k], seed * 9 + i * 2 + k, 0, 0.05f);
                    continue;
                }
                int self = i;
                bool Buried(Vector3 p)
                {
                    if (p.Y < 0.03f) return true;
                    for (int j = 0; j < clumps.Count; j++)
                        if (j != self && ((p - clumps[j].C) / (clumps[j].R * 0.8f)).LengthSquared() < 1f) return true;
                    return false;
                }
                // (one face of every other clump looking the way its first berry sits)
                Func<Vector3, Color> dotted = dots != null && i % 2 == 0 ? fn => fn.Dot(dotDir[0]) > 0.86f ? dotCol[0] : col : null;
                b.Lump(cc, rr, col, seed * 50 + i, 0, 0.2f, 0.6f, colorAt: dotted, buried: Buried);
            }
            b.UvOverride = null;
            return Done(b);
        }

        /// <summary>A tall, upright shrub (stacked clumps) for hedgerows and forest edges. far: as Bush's.</summary>
        public static Mesh TallBush(Color c, bool far = false)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            var lumps = new[] { (V(0, 0.72f, 0), V(0.6f, 0.5f, 0.58f), c), (V(0.06f, 1.3f, 0.02f), V(0.44f, 0.45f, 0.42f), c.Lightened(0.07f)),
                (V(0.36f, 0.52f, -0.2f), V(0.36f, 0.3f, 0.34f), c.Darkened(0.06f)), (V(-0.3f, 0.95f, 0.18f), V(0.32f, 0.3f, 0.3f), c.Darkened(0.02f)) };
            b.Limb(V(0, 0, 0), V(0.02f, 0.55f, 0), 0.1f, 0.07f, Bark, far ? 4 : 5, seed: 1);
            if (!far && Rich) Foliated(b, Array.ConvertAll(lumps, l => (l.Item1, l.Item2, 1f)), v => new Color(c.R * v, c.G * v, c.B * v, c.A), 71, 95f, 0.26f, 0.2f, 0.46f);
            else FarLumps(b, lumps, 71, far);
            return Done(b);
        }

        /// <summary>A young tree: a thin trunk under three clumps. far: as Bush's (without the side branch).</summary>
        public static Mesh Sapling(Color c, int seed, bool far = false)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            b.Limb(new[] { V(0, 0, 0), V(0.04f, 0.6f, 0), V(-0.02f, 1.1f, 0.02f) }, new[] { 0.06f, 0.045f, 0.03f }, Bark, far ? 3 : 5, seed: 2);
            if (!far) b.Limb(V(0.02f, 0.6f, 0), V(0.25f, 0.9f, 0.1f), 0.03f, 0.02f, Bark, 4, seed: 3);
            var lumps = new[] { (V(0, 1.28f, 0), V(0.42f, 0.4f, 0.4f), c), (V(0.3f, 1.0f, 0.12f), V(0.26f, 0.26f, 0.26f), c.Darkened(0.06f)),
                (V(-0.2f, 1.02f, -0.12f), V(0.25f, 0.25f, 0.25f), c.Lightened(0.06f)) };
            if (!far && Rich) Foliated(b, Array.ConvertAll(lumps, l => (l.Item1, l.Item2, 1f)), v => new Color(c.R * v, c.G * v, c.B * v, c.A), 81, 170f, 0.2f, 0.2f, 0.44f);
            else FarLumps(b, lumps, 81, far);
            return Done(b);
        }

        /// <summary>Clumps of a shrub (seeds from seed0 on): near with 80 faces each; far with 20, less the faces buried in
        /// the other clumps or under the ground.</summary>
        static void FarLumps(MeshBuilder b, (Vector3 C, Vector3 R, Color Col)[] lumps, int seed0, bool far)
        {
            for (int i = 0; i < lumps.Length; i++)
            {
                var (cc, rr, col) = lumps[i];
                if (!far) { b.Lump(cc, rr, col, seed0 + i, 1, 0.2f); continue; }
                int self = i;
                bool Buried(Vector3 p)
                {
                    if (p.Y < 0.03f) return true;
                    for (int j = 0; j < lumps.Length; j++)
                        if (j != self && ((p - lumps[j].C) / (lumps[j].R * 0.8f)).LengthSquared() < 1f) return true;
                    return false;
                }
                b.Lump(cc, rr, col, seed0 + i, 0, 0.2f, 0.6f, buried: Buried);
            }
        }

        // ------------------------------------------------------------------ ground cover

        static Color Vary(Color c, Random rnd, float dark, float light) { float v = Rf(rnd, -dark, light); return v >= 0 ? c.Lightened(v) : c.Darkened(-v); }
        static Vector3 Ring(float a, float d, float y = 0f) => V(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);

        /// <summary>A patch of a few grass tufts over a disc of radius r: wide, pointed blades.</summary>
        public static Mesh GrassPatch(int seed, Color c, int tufts = 6, float r = 0.85f, float h = 0.4f)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed);
            for (int t = 0; t < tufts; t++)
            {
                float a0 = Rf(rnd, 0, Mathf.Tau), d0 = t == 0 ? 0 : Rf(rnd, 0.3f, 1f) * r;
                var cen = Ring(a0, d0);
                var col = Vary(c, rnd, 0.06f, 0.08f);
                int n = rnd.Next(4, 6);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.Tau / n + Rf(rnd, -0.3f, 0.3f);
                    var p = cen + Ring(a, 0.05f, -0.02f);
                    float hh = h * Rf(rnd, 0.7f, 1.25f), lean = Rf(rnd, 0.1f, 0.2f);
                    b.Blade(p, p + Ring(a, lean, hh), Rf(rnd, 0.05f, 0.07f), col.Darkened(0.08f), 0f, 1, col.Lightened(0.1f));
                }
            }
            return Done(b);
        }

        /// <summary>Knee-high meadow grass with a few seed heads.</summary>
        public static Mesh TallGrass(int seed, Color c)
        {
            var b = new MeshBuilder(Foliage.Tall);
            var rnd = new Random(seed);
            for (int i = 0; i < 10; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.25f);
                var p = Ring(a, d, -0.02f);
                var col = Vary(c, rnd, 0.06f, 0.1f);
                b.Blade(p, p + Ring(a, Rf(rnd, 0.12f, 0.32f), Rf(rnd, 0.5f, 0.9f)), Rf(rnd, 0.05f, 0.07f), col.Darkened(0.08f), 0.12f, 2, col.Lightened(0.12f));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau);
                var p = Ring(a, 0.1f);
                var top = p + Ring(a, 0.12f, Rf(rnd, 0.85f, 1.05f));
                b.Limb(p, top, 0.014f, 0.01f, c.Darkened(0.1f), 3, seed: i);
                b.Turned(top, new[] { new Vector2(0, -0.02f), new Vector2(0.04f, 0.05f), new Vector2(0, 0.2f) }, GrassDry, 4, seed: i);
            }
            return Done(b);
        }

        /// <summary>A fern: wide fronds arching out of one crown.</summary>
        public static Mesh Fern(int seed, Color c)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            var rnd = new Random(seed);
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.Tau / n + Rf(rnd, -0.25f, 0.25f), len = Rf(rnd, 0.55f, 0.8f);
                var col = Vary(c, rnd, 0.08f, 0.06f);
                b.Blade(V(0, 0.03f, 0), Ring(a, len, Rf(rnd, 0.12f, 0.3f)), 0.13f, col.Darkened(0.06f), 0.42f, 3, col.Lightened(0.12f), 0.3f, 0.25f);
            }
            b.Lump(V(0, 0.05f, 0), 0.08f, c.Darkened(0.2f), 5, 0);
            return Done(b);
        }

        static void Stem(MeshBuilder b, Vector3 p, Vector3 top, int i) => b.Limb(p, top, 0.024f, 0.016f, LeafDark, 3, seed: i);

        /// <summary>Wildflowers of one shape, heads in `head` (pass Foliage.Tint(white) to colour them per instance):
        /// 0 pointed stars with gold hearts (daisies, campions, cornflowers), 1 spikes (lavender, foxgloves), 2 cups
        /// (tulips, poppies).</summary>
        public static Mesh Wildflowers(int shape, int seed, Color head)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed * 31 + shape);
            int n = shape switch { 1 => 10, 2 => 11, _ => 9 };
            for (int i = 0; i < n; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = Mathf.Sqrt((float)rnd.NextDouble()) * 0.75f;
                var p = Ring(a, r, -0.02f);
                float h = shape switch { 1 => Rf(rnd, 0.45f, 0.7f), 2 => Rf(rnd, 0.28f, 0.45f), _ => Rf(rnd, 0.32f, 0.52f) };
                var top = p + V(Rf(rnd, -0.05f, 0.05f), h, Rf(rnd, -0.05f, 0.05f));
                Stem(b, p, top, i);
                var hc = Vary(head, rnd, 0.06f, 0.08f);
                switch (shape)
                {
                    case 0:
                        b.Petals(top, 0.17f, 6, hc, Gold, 0.25f, Rf(rnd, 0, 1));
                        break;
                    case 1:
                        b.Turned(top, new[] { new Vector2(0, -0.05f), new Vector2(0.07f, 0.04f), new Vector2(0.05f, 0.15f), new Vector2(0, 0.32f) }, hc, 4, seed: i, twist: 0.5f);
                        break;
                    default:
                        b.Turned(top, new[] { new Vector2(0, -0.01f), new Vector2(0.075f, 0.04f), new Vector2(0.095f, 0.13f), new Vector2(0.055f, 0.17f) }, hc, 5, seed: i);
                        b.Petals(top + V(0, 0.13f, 0), 0.045f, 5, Gold.Darkened(0.2f), null, 0.2f);
                        break;
                }
                if (i % 2 == 0) b.Blade(p + V(0, 0.02f, 0), p + Ring(a + 1f, 0.14f, h * 0.45f), 0.035f, Leaf, 0.15f, 1);
            }
            return Done(b);
        }

        /// <summary>The classic flower patch (one colour, gold hearts): five broad petals.</summary>
        public static Mesh FlowerPatch(Color c, int seed)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed);
            for (int i = 0; i < 7; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = (float)rnd.NextDouble() * 0.7f;
                var p = Ring(a, r);
                float h = 0.22f + (float)rnd.NextDouble() * 0.2f;
                Stem(b, p, p + Vector3.Up * h, i);
                b.Petals(p + Vector3.Up * h, 0.15f, 5, c, Gold, 0.4f, Rf(rnd, 0, 1), 0.95f);
                b.Blade(p + V(0, 0.02f, 0), p + Ring(a, 0.12f, h * 0.5f), 0.04f, Leaf, 0.15f, 1);
            }
            return Done(b);
        }

        public static Mesh Clover(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var g = C("#4f9e48");
            for (int i = 0; i < 11; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = Mathf.Sqrt((float)rnd.NextDouble()) * 0.5f;
                b.Petals(Ring(a, r, Rf(rnd, 0.03f, 0.08f)), 0.09f, 3, g.Lightened(Rf(rnd, 0f, 0.1f)), null, 0.1f, Rf(rnd, 0, 2), 1.25f);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = Rf(rnd, 0, 0.4f);
                var p = Ring(a, r);
                b.Limb(p, p + V(0, 0.14f, 0), 0.01f, 0.01f, LeafDark, 3, seed: i);
                b.Lump(p + V(0, 0.17f, 0), 0.04f, i % 2 == 0 ? White : C("#f3a6b8"), 90 + i, 0, 0.1f);
            }
            return Done(b);
        }

        /// <summary>A clump of reeds, with cattails or without; reed: their colour (dry and pale in the north).</summary>
        public static Mesh Reeds(int seed, bool cattails, Color? reed = null)
        {
            var b = new MeshBuilder(Foliage.Tall);
            var rnd = new Random(seed);
            var Reed = reed ?? NatureMeshes.Reed;
            for (int i = 0; i < 11; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.35f);
                var p = Ring(a, d, -0.1f);
                var col = Vary(Reed, rnd, 0.08f, 0.08f);
                float h = Rf(rnd, 0.9f, 1.5f), lean = Rf(rnd, 0.1f, 0.45f);
                b.Blade(p, p + Ring(a, lean, h), Rf(rnd, 0.04f, 0.055f), col.Darkened(0.08f), Rf(rnd, 0.08f, 0.22f), 2, col.Lightened(0.15f));
            }
            if (cattails)
                for (int i = 0; i < 4; i++)
                {
                    float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.25f);
                    var p = Ring(a, d, -0.1f);
                    var top = p + V(Rf(rnd, -0.05f, 0.05f), Rf(rnd, 1.2f, 1.6f), Rf(rnd, -0.05f, 0.05f));
                    b.Limb(p, top, 0.016f, 0.01f, Reed.Darkened(0.15f), 3, seed: i);
                    b.Turned(top, new[] { new Vector2(0, -0.26f), new Vector2(0.05f, -0.22f), new Vector2(0.05f, -0.03f), new Vector2(0.012f, 0f), new Vector2(0, 0.1f) }, Cattail, 5, seed: i);
                }
            return Done(b);
        }

        /// <summary>A few lily pads (flower: with the flower among them, open; the lake's own are drawn by Moonlight/, to open by themselves).</summary>
        public static Mesh LilyPads(int seed, bool flower = true)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            int n = rnd.Next(3, 6);
            flower &= rnd.NextDouble() < 0.55;
            for (int i = 0; i < n; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = i == 0 ? 0 : Rf(rnd, 0.5f, 1.1f);
                var p = Ring(a, d, 0.02f);
                float r = Rf(rnd, 0.22f, 0.4f);
                var col = Vary(LilyPad, rnd, 0.06f, 0.08f);
                // a nine-sided pad, one wedge missing: the notch
                float na = Rf(rnd, 0, Mathf.Tau);
                const int k = 9;
                for (int j = 0; j < k - 1; j++)
                {
                    float a0 = na + Mathf.Tau * (j + 0.5f) / k, a1 = na + Mathf.Tau * (j + 1.5f) / k;
                    var rim = col.Lightened(0.03f * (j % 2));
                    int v0 = b.Vert(p, Vector3.Up, col.Darkened(0.1f), Vector2.Zero), v1 = b.Vert(p + Ring(a0, r), Vector3.Up, rim, Vector2.Zero), v2 = b.Vert(p + Ring(a1, r), Vector3.Up, rim, Vector2.Zero);
                    b.Tri(v0, v1, v2);
                }
            }
            if (flower)
            {
                var pink = rnd.NextDouble() < 0.5 ? C("#f6b6cc") : White;
                b.Petals(V(0, 0.03f, 0), 0.15f, 6, pink, null, 0.45f, 0f, 0.9f);
                b.Petals(V(0, 0.05f, 0), 0.1f, 5, pink.Lightened(0.3f), Gold, 0.9f, 0.5f, 0.9f);
            }
            return Done(b);
        }

        // ------------------------------------------------------------------ dead wood, stones, mushrooms

        static readonly Color ToadRed = C("#e8483a"), ToadBrown = C("#c98b4a");

        static void Mushroom(MeshBuilder b, Vector3 p, float h, float r, Color cap, int seed, bool spots = true)
        {
            b.Turned(p, new[] { new Vector2(r * 0.42f, 0), new Vector2(r * 0.3f, h * 0.6f), new Vector2(r * 0.34f, h) }, White, 5, seed: seed);
            b.Turned(p + V(0, h, 0), new[] { new Vector2(r * 0.34f, -0.01f), new Vector2(r, 0f), new Vector2(r * 0.9f, r * 0.32f), new Vector2(r * 0.5f, r * 0.62f), new Vector2(0, r * 0.74f) },
                cap, 7, seed: seed, rowColor: i => i == 0 ? cap.Lightened(0.25f) : cap, wobble: 0.08f);
            if (spots)
                for (int k = 0; k < 3; k++)
                    b.Lump(p + Ring(Faceted.H(seed, 20 + k) * Mathf.Tau, r * 0.55f, h + r * 0.5f), r * 0.16f, White, seed + k, 0, 0.1f);
        }

        /// <summary>Three toadstools.</summary>
        public static Mesh Mushrooms()
        {
            var b = new MeshBuilder();
            Mushroom(b, V(0, 0, 0), 0.2f, 0.17f, ToadRed, 1);
            Mushroom(b, V(0.26f, 0, 0.1f), 0.12f, 0.11f, ToadRed, 2);
            Mushroom(b, V(-0.2f, 0, 0.15f), 0.09f, 0.09f, ToadBrown, 3, false);
            return Done(b);
        }

        /// <summary>A fallen log, mossy with little mushrooms, or (snow) under a long cushion of snow.</summary>
        public static Mesh FallenLog(int seed, bool snow = false)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float len = 3.0f, r = 0.3f;
            b.Limb(new[] { V(-len * 0.5f, r * 0.8f, 0), V(-0.4f, r * 0.86f, 0.04f), V(0.6f, r * 0.8f, -0.03f), V(len * 0.5f, r * 0.82f, 0) }, new[] { r, r * 0.97f, r * 0.92f, r * 0.86f },
                Bark, 7, seed: seed, capA: WoodCut, capB: WoodCut, capCore: WoodRing, twist: 0f);
            // a broken branch, moss on top, little mushrooms
            b.Limb(new[] { V(0.4f, r * 1.3f, 0.05f), V(0.62f, r * 2.3f, -0.12f), V(0.72f, r * 3.0f, -0.3f) }, new[] { 0.08f, 0.06f, 0f }, Bark, 5, seed: seed + 1);
            if (snow)
            {
                for (int i = 0; i < 4; i++)
                    b.Lump(V(-1.05f + i * 0.7f + Rf(rnd, -0.1f, 0.1f), r * 1.7f, Rf(rnd, -0.04f, 0.04f)), V(Rf(rnd, 0.42f, 0.52f), 0.13f, 0.25f), Snow, seed * 7 + i, 0, 0.16f);
                return Done(b);
            }
            for (int i = 0; i < 3; i++)
                b.Lump(V(Rf(rnd, -1.1f, 1.1f), r * 1.62f, Rf(rnd, -0.08f, 0.08f)), V(Rf(rnd, 0.24f, 0.4f), 0.08f, 0.2f), Moss.Lightened(Rf(rnd, 0f, 0.08f)), seed * 7 + i, 0, 0.2f);
            for (int i = 0; i < 3; i++)
                Mushroom(b, V(Rf(rnd, -1.2f, 1.2f), 0, r + 0.06f), 0.11f, 0.075f, i == 1 ? ToadBrown : ToadRed, seed + i, false);
            return Done(b);
        }

        /// <summary>A tree stump; snow: under a cap of snow.</summary>
        public static Mesh Stump(int seed, bool snow = false)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float h = Rf(rnd, 0.35f, 0.55f);
            var rows = new[] { Bark, Bark, Bark, WoodCut, WoodRing };
            b.Turned(Vector3.Zero, new[] { new Vector2(0.46f, -0.05f), new Vector2(0.38f, 0.14f), new Vector2(0.34f, h), new Vector2(0.34f, h), new Vector2(0, h + 0.01f) }, Bark, 8, seed: seed,
                rowColor: i => rows[i], wobble: 0.06f, inside: V(0, h * 0.5f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.Tau / 4 + Rf(rnd, -0.3f, 0.3f);
                b.Limb(new[] { Ring(a, 0.22f, 0.24f), Ring(a, 0.48f, 0.08f), Ring(a, 0.72f, -0.06f) }, new[] { 0.13f, 0.09f, 0.02f }, Bark.Darkened(0.05f), 5, seed: seed + i);
            }
            if (snow) { b.Lump(V(0, h + 0.07f, 0), V(0.37f, 0.14f, 0.36f), Snow, seed + 9, 0, 0.14f); return Done(b); }
            if (rnd.NextDouble() < 0.6) b.Lump(V(0.12f, h + 0.02f, -0.05f), V(0.15f, 0.05f, 0.13f), Moss, seed + 9, 0, 0.2f);
            if (rnd.NextDouble() < 0.5) Mushroom(b, V(0.36f, 0, 0.3f), 0.1f, 0.07f, ToadRed, seed, false);
            return Done(b);
        }

        /// <summary>A boulder with a smaller one against it; moss: the faces looking up are overgrown; snow: they are
        /// under snow.</summary>
        public static Mesh Rock(int seed, bool moss = false, bool snow = false)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var st = Vary(Stone, rnd, 0.06f, 0.04f);
            // what lies on the faces of a stone of colour s that look up
            Func<Vector3, Color> Top(Color s) => moss ? fn => fn.Y > 0.62f ? Moss.Lightened(0.04f) : s : snow ? fn => fn.Y > 0.45f ? Snow : s : null;
            b.Lump(V(0, 0.28f, 0), V(0.78f, 0.55f, 0.64f), st, seed * 13, 1, 0.26f, 0.12f, colorAt: Top(st));
            b.Lump(V(0.56f, 0.16f, 0.36f), V(0.42f, 0.32f, 0.38f), st.Darkened(0.08f), seed * 13 + 1, 0, 0.24f, 0.12f, colorAt: Top(st.Darkened(0.08f)));
            if (seed % 2 == 0) b.Lump(V(-0.5f, 0.1f, -0.34f), V(0.3f, 0.22f, 0.28f), st.Lightened(0.05f), seed * 13 + 2, 0, 0.24f, 0.12f, colorAt: snow ? Top(st.Lightened(0.05f)) : null);
            return Done(b);
        }

        /// <summary>A low drift of snow: a few flat cushions run together.</summary>
        public static Mesh SnowDrift(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            b.Lump(V(0, 0.02f, 0), V(Rf(rnd, 0.85f, 1.05f), 0.3f, Rf(rnd, 0.65f, 0.8f)), Snow, seed * 11, 1, 0.14f, 0.38f, 0.05f);
            b.Lump(V(0.7f, 0, 0.3f), V(0.6f, 0.2f, 0.5f), Snow, seed * 11 + 1, 0, 0.14f, 0.38f, 0.05f);
            b.Lump(V(-0.6f, 0, -0.3f), V(0.5f, 0.17f, 0.45f), Snow, seed * 11 + 2, 0, 0.14f, 0.38f, 0.05f);
            return Done(b);
        }

        // ------------------------------------------------------------------ fence, hedge and wall runs (low detail: drawn by the thousand)

        /// <summary>A 1.5 m piece of picket fence along x (posts at both ends shared with the neighbours).</summary>
        public static Mesh FenceRun()
        {
            var b = new MeshBuilder(Mat.Toon);
            var wood = Palette.WoodLight;
            foreach (float y in new[] { 0.34f, 0.68f })
                b.Box(V(0, y, 0.04f), V(1.5f, 0.09f, 0.05f), wood.Darkened(0.08f));
            foreach (float x in new[] { -0.375f, 0f, 0.375f })
            {
                b.Box(V(x, 0.4f, -0.01f), V(0.12f, 0.76f, 0.04f), wood);
                b.Triangle(V(x - 0.06f, 0.78f, -0.03f), V(x + 0.06f, 0.78f, -0.03f), V(x, 0.88f, -0.03f), wood, Vector3.Forward);
                b.Triangle(V(x - 0.06f, 0.78f, 0.01f), V(x + 0.06f, 0.78f, 0.01f), V(x, 0.88f, 0.01f), wood, Vector3.Back);
            }
            b.Box(V(0.75f, 0.47f, 0), V(0.14f, 0.94f, 0.14f), wood.Darkened(0.15f));
            b.Cylinder(V(0.75f, 0.94f, 0), V(0.75f, 1.04f, 0), 0.08f, 0.0f, wood.Darkened(0.15f), 4, false, false, smooth: false);
            return Done(b);
        }

        public static Mesh HedgeRun(int seed)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            Building.PropMeshes.HedgeRun(b, -1, seed, fine: false, plain: GraphicsFeature.Started.PlainShapes);
            return Done(b);
        }

        public static Mesh WallRun(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float y = 0;
            float[] hs = { 0.32f, 0.28f, 0.24f };
            for (int row = 0; row < 3; row++)
            {
                float h = hs[row], depth = 0.56f - row * 0.06f;
                float x = -0.76f + (row % 2) * 0.25f;
                while (x < 0.74f)
                {
                    float w = MathF.Min(Rf(rnd, 0.42f, 0.62f), 0.76f - x);
                    if (w > 0.1f)
                        b.Box(V(x + w * 0.5f, y + h * 0.5f, Rf(rnd, -0.03f, 0.03f)), V(w - 0.03f, h - 0.03f, depth), Stone.Lightened(Rf(rnd, -0.12f, 0.1f)));
                    x += w;
                }
                y += h;
            }
            if (rnd.Next(2) == 0) b.Ellipsoid(V(Rf(rnd, -0.4f, 0.4f), y, 0), V(0.3f, 0.06f, 0.22f), Moss, 2, 6, 0f);
            return Done(b);
        }

        // ------------------------------------------------------------------ crops

        static Vector2[] Prof(params float[] ry) { var p = new Vector2[ry.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(ry[i * 2], ry[i * 2 + 1]); return p; }

        public static Mesh WheatClump(int seed, Color c)
        {
            var b = new MeshBuilder(Foliage.Tall);
            var rnd = new Random(seed);
            for (int i = 0; i < (Rich ? 14 : 6); i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Mathf.Sqrt((i + 0.5f) / (Rich ? 14f : 6f)) * 0.44f;
                var p = Ring(i * 2.4f + a * 0.1f, d, -0.03f);
                var top = p + V(Rf(rnd, -0.06f, 0.06f), Rf(rnd, 0.74f, 0.98f), Rf(rnd, -0.06f, 0.06f));
                var ear = c.Lightened(Rf(rnd, 0f, 0.1f));
                if (!Rich)
                {
                    // (an ear, thin below for its stalk)
                    b.Turned(p, Prof(0.012f, 0, 0.018f, top.Y - p.Y, 0.06f, top.Y - p.Y + 0.08f, 0, top.Y - p.Y + 0.24f), ear, 3, seed: i);
                    continue;
                }
                // a stalk, and an ear that nods over with its own weight
                var way = Ring(a, 1f, 0);
                b.Blade(p, top, 0.02f, c.Darkened(0.2f), 0.04f, 1, c.Darkened(0.04f));
                b.Limb(new[] { top - V(0, 0.03f, 0), top + way * 0.02f + V(0, 0.08f, 0), top + way * 0.09f + V(0, 0.17f, 0), top + way * 0.19f + V(0, 0.2f, 0) }, new[] { 0.014f, 0.045f, 0.038f, 0f }, ear, 3, seed: i, twist: 0.7f);
            }
            for (int i = 0; i < (Rich ? 5 : 0); i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau);
                var p = Ring(a, 0.1f, -0.02f);
                b.Blade(p, p + Ring(a, 0.3f, 0.45f), 0.035f, c.Darkened(0.24f), 0.15f, 1);
            }
            return Done(b);
        }

        /// <summary>The far stand-in of a grain clump, always drawn: a sheaf of a few broad blades, dark at the foot, that goes under
        /// among the ears of the near one.</summary>
        public static Mesh GrainFar(Color c)
        {
            var b = new MeshBuilder(Mat.Toon);
            for (int i = 0; i < (Rich ? 8 : 5); i++)
            {
                float a = i * 2.4f + 0.5f, d = 0.1f + 0.24f * Mathf.Sqrt(i / 8f);
                b.Blade(Ring(a, d, -0.04f), Ring(a + 0.5f, d + 0.14f, 0.74f + 0.2f * H(3, i)), 0.13f, c.Darkened(0.3f), 0.1f, 1, c.Lightened(0.06f), 0.6f, 0.5f);
            }
            return Done(b);
        }

        public static Mesh CabbagePlant(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            b.Petals(V(0, 0.03f, 0), 0.34f, 5, CabbageDark, null, 0.35f, Rf(rnd, 0, 1), 1.15f);
            if (GraphicsFeature.Started.PlainShapes) { b.Lump(V(0, 0.18f, 0), V(0.18f, 0.16f, 0.18f), Cabbage, seed, 0, 0.12f); return Done(b); }
            b.Petals(V(0, 0.06f, 0), 0.26f, 5, CabbageDark.Lightened(0.08f), null, 0.7f, Rf(rnd, 0.6f, 1.6f), 1.1f);
            b.Lump(V(0, 0.17f, 0), V(0.17f, 0.15f, 0.17f), Cabbage, seed, 1, 0.12f);
            b.Lump(V(0, 0.27f, 0), V(0.09f, 0.06f, 0.09f), Cabbage.Lightened(0.12f), seed + 1, 0, 0.1f);
            return Done(b);
        }

        /// <summary>Still green, and smaller than the ripe ones one picks (Trade/TradeMeshes.cs), so those stand out.</summary>
        public static Mesh PumpkinPlant(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float s = Rf(rnd, 0.85f, 1.2f) * 0.8f;
            var pc = GreenPumpkin.Lightened(Rf(rnd, 0f, 0.06f));
            b.Turned(Vector3.Zero, Prof(0, 0, 0.16f * s, 0.01f * s, 0.26f * s, 0.1f * s, 0.27f * s, 0.2f * s, 0.2f * s, 0.3f * s, 0.05f * s, 0.33f * s, 0, 0.31f * s), pc, GraphicsFeature.Started.PlainShapes ? 6 : 10, seed: seed,
                ripple: j => j % 2 == 0 ? 1f : 0.86f, rowColor: i => i < 2 ? pc.Darkened(0.1f) : pc, inside: V(0, 0.16f * s, 0));
            b.Limb(new[] { V(0, 0.3f * s, 0), V(0.02f, 0.38f * s, 0.01f), V(0.07f, 0.43f * s, 0.03f) }, new[] { 0.04f, 0.03f, 0.022f }, C("#6b8a3a"), 5, seed: seed);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + Rf(rnd, -0.4f, 0.4f);
                b.Blade(Ring(a, 0.2f, 0.02f), Ring(a, 0.58f, 0.05f), 0.15f, LeafDark.Lightened(Rf(rnd, 0f, 0.1f)), 0.3f, 2, null, 0.3f, 0.2f);
            }
            return Done(b);
        }

        public static Mesh LavenderBush(int seed)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed);
            b.Lump(V(0, 0.12f, 0), V(0.32f, 0.2f, 0.32f), LavenderLeaf, seed, 0, 0.15f);
            for (int i = 0; i < 14; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.26f);
                var p = Ring(a, d, 0.2f);
                var top = p + Ring(a, 0.1f, Rf(rnd, 0.25f, 0.4f));
                b.Limb(p, top, 0.012f, 0.008f, LavenderLeaf.Darkened(0.1f), 3, seed: i);
                b.Turned(top, Prof(0, -0.03f, 0.035f, 0.02f, 0.028f, 0.08f, 0, 0.16f), Lavender.Lightened(Rf(rnd, 0f, 0.1f)), 4, seed: i, twist: 0.6f);
            }
            return Done(b);
        }

        /// <summary>A tripod of bean poles with climbing leaves.</summary>
        public static Mesh BeanPoles(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var top = V(0, 1.75f, 0);
            if (GraphicsFeature.Started.PlainShapes)
            {
                for (int i = 0; i < 3; i++)
                {
                    var foot = Ring(i * Mathf.Tau / 3 + 0.3f, 0.38f, -0.05f);
                    b.Limb(foot, top, 0.03f, 0.02f, Palette.WoodLight, 3, seed: i);
                    for (int k = 0; k < 4; k++)
                        b.Lump(foot.Lerp(top, (k + Rf(rnd, 0.1f, 0.8f)) / 4.3f), Rf(rnd, 0.14f, 0.18f), Vary(Leaf, rnd, 0.06f, 0.1f), seed * 20 + i * 4 + k, -1, 0.22f);
                }
                return Done(b);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.Tau / 3 + 0.3f;
                var foot = Ring(a, 0.38f, -0.05f);
                b.Limb(foot, top + Ring(a, -0.06f, 0.12f), 0.027f, 0.02f, Palette.WoodLight, 4, seed: i);
                for (int k = 0; k < 6; k++)
                {
                    float t = (k + Rf(rnd, 0.1f, 0.8f)) / 6.5f;
                    var p = foot.Lerp(top, t) + V(Rf(rnd, -0.06f, 0.06f), 0, Rf(rnd, -0.06f, 0.06f));
                    b.Lump(p, Rf(rnd, 0.1f, 0.14f), Vary(Leaf, rnd, 0.06f, 0.1f), seed * 20 + i * 6 + k, 0, 0.22f);
                    if (k % 2 == 1) b.Limb(p + V(0.08f, -0.02f, 0), p + V(0.09f, -0.18f, 0.01f), 0.016f, 0.006f, C("#7fb04a"), 3, seed: k);
                }
            }
            b.Turned(top, Prof(0.05f, 0, 0.05f, 0.05f), Rope, 5, seed: 1);
            return Done(b);
        }
        static readonly Color Rope = C("#b08a5a");

        public static Mesh Lettuce(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var c = C("#b5e06a");
            for (int i = 0; i < 3; i++)
            {
                var p = V((i - 1) * 0.32f + Rf(rnd, -0.04f, 0.04f), 0.02f, Rf(rnd, -0.04f, 0.04f));
                b.Petals(p, 0.16f, 6, c.Darkened(0.06f), null, 0.5f, Rf(rnd, 0, 1), 1.1f);
                if (GraphicsFeature.Started.PlainShapes) { b.Lump(p + V(0, 0.07f, 0), V(0.09f, 0.07f, 0.09f), C("#d4ef8a"), seed + i, -1, 0.1f); continue; }
                b.Petals(p + V(0, 0.03f, 0), 0.11f, 5, c, null, 1.0f, Rf(rnd, 0, 1), 1.1f);
                b.Lump(p + V(0, 0.09f, 0), V(0.06f, 0.05f, 0.06f), C("#d4ef8a"), seed + i, 0, 0.1f);
            }
            return Done(b);
        }
    }
}
