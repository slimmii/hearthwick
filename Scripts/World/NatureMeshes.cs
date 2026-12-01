// Meshes of the wild plants and crops (MeshBuilder shapes, low vertex counts since they are drawn by the thousand):
// trees (near and far, low-detail versions), bushes, grass patches, tall grass, ferns, wildflowers, clover, reeds and
// cattails, lily pads, fallen logs and stumps, and the field crops (wheat, cabbages, pumpkins, lavender, beans, lettuce).
// Local metres, standing on y = 0. Swaying plants are built with a Foliage material (Instancer.cs).
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public static class NatureMeshes
    {
        static Color C(string h) => Color.FromHtml(h);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        public static readonly Color Bark = C("#8a5a3a"), BarkDark = C("#6b4129"), WoodCut = C("#e2b77e"), WoodRing = C("#c8915e");
        public static readonly Color Moss = C("#7fb05a"), GrassG = C("#6fb94f"), GrassLight = C("#8fcc5c"), GrassDry = C("#b8c46a");
        public static readonly Color Leaf = C("#5fae4b"), LeafDark = C("#3f8a3a"), FernG = C("#5cae52");
        public static readonly Color Wheat = C("#e8c46a"), WheatDark = C("#c99a45"), Cabbage = C("#9ccc65"), CabbageDark = C("#6fa64a");
        public static readonly Color Pumpkin = C("#f08a2a"), Lavender = C("#9a7fd6"), LavenderLeaf = C("#8fae86");
        public static readonly Color Cattail = C("#7a4a2e"), Reed = C("#7fae58"), LilyPad = C("#5aa844");
        public static readonly Color Birch = C("#f1ede2"), BirchMark = C("#3a3236"), BirchLeaf = C("#a9cf5a");
        public static readonly Color Gold = C("#f2c14e"), White = C("#fbf7ee"), Stone = C("#a7a59f");

        static Mesh Done(MeshBuilder b) => b.ToMesh();

        // ------------------------------------------------------------------ trees

        public static Mesh RoundTree(Color leaf, int seed, bool fruit = false, bool far = false, Material m = null)
        {
            var b = new MeshBuilder(m ?? (far ? Foliage.Still : Foliage.Tree));
            var rnd = new Random(seed);
            int lat = far ? 4 : 8, lon = far ? 6 : 12, tseg = far ? 5 : 8;
            if (far) b.Xf = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.97f), Vector3.Zero);
            b.Cylinder(V(0, -0.3f, 0), V(0, 2.4f, 0), 0.32f, 0.22f, Palette.Wood, tseg, false, false);
            if (!far) b.Cylinder(V(0, 1.6f, 0), V(0.55f, 2.4f, 0.1f), 0.12f, 0.08f, Palette.Wood, 6);
            b.Sphere(V(0, 3.4f, 0), 1.65f, leaf, lat, lon);
            b.Sphere(V(0.95f, 2.85f, 0.35f), 1.1f, leaf.Darkened(0.08f), far ? 3 : 7, far ? 5 : 10);
            b.Sphere(V(-0.85f, 2.95f, -0.3f), 1.15f, leaf.Lightened(0.05f), far ? 3 : 7, far ? 5 : 10);
            if (!far) b.Sphere(V(0.1f, 4.3f, -0.2f), 1.0f, leaf.Lightened(0.1f), 7, 10);
            if (fruit)
                for (int i = 0; i < (far ? 5 : 9); i++)
                {
                    float a = (float)(rnd.NextDouble() * Mathf.Tau), h = (float)rnd.NextDouble();
                    b.Sphere(V(Mathf.Cos(a) * 1.55f, 2.8f + h * 1.4f, Mathf.Sin(a) * 1.55f), far ? 0.22f : 0.16f, C("#e8483a"), far ? 2 : 4, far ? 4 : 6);
                }
            return Done(b);
        }

        /// <summary>The round tree with its crown marked for the per-instance tint (grey shades: the tint gives the colour).</summary>
        public static Mesh TintedRoundTree(int seed, bool far)
        {
            var b = new MeshBuilder(far ? Foliage.Still : Foliage.Tree);
            int lat = far ? 4 : 8, lon = far ? 6 : 12;
            if (far) b.Xf = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.97f), Vector3.Zero);
            Color G(float v) => Foliage.Tint(new Color(v, v, v));
            b.Cylinder(V(0, -0.3f, 0), V(0, 2.4f, 0), 0.32f, 0.22f, Palette.Wood, far ? 5 : 8, false, false);
            if (!far) b.Cylinder(V(0, 1.6f, 0), V(0.55f, 2.4f, 0.1f), 0.12f, 0.08f, Palette.Wood, 6);
            b.Sphere(V(0, 3.4f, 0), 1.65f, G(0.86f), lat, lon);
            b.Sphere(V(0.95f, 2.85f, 0.35f), 1.1f, G(0.78f), far ? 3 : 7, far ? 5 : 10);
            b.Sphere(V(-0.85f, 2.95f, -0.3f), 1.15f, G(0.92f), far ? 3 : 7, far ? 5 : 10);
            if (!far) b.Sphere(V(0.1f, 4.3f, -0.2f), 1.0f, G(1f), 7, 10);
            return Done(b);
        }

        public static Mesh TintedPine(bool far)
        {
            var b = new MeshBuilder(far ? Foliage.Still : Foliage.Pine);
            int seg = far ? 6 : 10;
            if (far) b.Xf = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.97f), Vector3.Zero);
            Color G(float v) => Foliage.Tint(new Color(v, v, v));
            b.Cylinder(V(0, -0.3f, 0), V(0, 1.4f, 0), 0.28f, 0.2f, Palette.WoodDark, far ? 5 : 8, false, false);
            b.Cylinder(V(0, 1.0f, 0), V(0, 3.3f, 0), 1.7f, 0.25f, G(0.86f), seg);
            b.Cylinder(V(0, 2.4f, 0), V(0, 4.5f, 0), 1.35f, 0.15f, G(0.92f), seg);
            b.Cylinder(V(0, 3.7f, 0), V(0, 5.8f, 0), 0.95f, 0f, G(1f), seg, true, false);
            return Done(b);
        }

        /// <summary>A slim birch: a white trunk with dark marks and a tall, light crown.</summary>
        public static Mesh BirchTree(int seed, bool far = false)
        {
            var b = new MeshBuilder(far ? Mat.Toon : Foliage.Tree);
            var rnd = new Random(seed);
            b.Cylinder(V(0, -0.3f, 0), V(0, 3.4f, 0), 0.2f, 0.13f, Birch, far ? 5 : 8, false, true);
            if (!far)
                for (int i = 0; i < 7; i++)
                {
                    float a = Rf(rnd, 0, Mathf.Tau), y = Rf(rnd, 0.3f, 3.0f);
                    float r = 0.2f - y * 0.02f;
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r))))
                        b.Box(Vector3.Zero, V(0.03f, 0.04f, Rf(rnd, 0.1f, 0.18f)), BirchMark);
                }
            int lat = far ? 4 : 7, lon = far ? 6 : 10;
            b.Ellipsoid(V(0, 4.0f, 0), V(1.1f, 1.7f, 1.1f), BirchLeaf, lat, lon);
            b.Ellipsoid(V(0.55f, 3.3f, 0.2f), V(0.75f, 1.0f, 0.75f), BirchLeaf.Darkened(0.07f), far ? 3 : 6, far ? 5 : 9);
            if (!far) b.Ellipsoid(V(-0.45f, 3.5f, -0.25f), V(0.7f, 1.0f, 0.7f), BirchLeaf.Lightened(0.06f), 6, 9);
            return Done(b);
        }

        /// <summary>A low, loose bush to walk through: leafy clumps on a ring round a shallower middle, with smaller tufts on
        /// top, its crown below a villager's chin. Each clump carries its centre in the UVs, so Foliage.Bush leans whole
        /// clumps aside round a body (branches pushed apart) rather than warping the leaves. dots: berries or blossom.</summary>
        public static Mesh Bush(Color c, int seed, Color? dots = null)
        {
            var b = new MeshBuilder(Foliage.Bush);
            var rnd = new Random(seed);
            var clumps = new System.Collections.Generic.List<(Vector3 C, Vector3 R)>();
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + Rf(rnd, -0.2f, 0.2f), d = Rf(rnd, 0.38f, 0.48f);
                float r = Rf(rnd, 0.3f, 0.37f);
                clumps.Add((V(Mathf.Cos(a) * d, r * 0.75f, Mathf.Sin(a) * d), V(r, r * 0.98f, r)));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3 + Rf(rnd, 0.2f, 0.7f), d = Rf(rnd, 0.14f, 0.2f);
                float r = Rf(rnd, 0.25f, 0.3f);
                clumps.Add((V(Mathf.Cos(a) * d, 0.5f + Rf(rnd, -0.03f, 0.04f), Mathf.Sin(a) * d), V(r, r * 0.9f, r)));
            }
            for (int i = 0; i < clumps.Count; i++)
            {
                var (cc, rr) = clumps[i];
                var col = i >= n ? c.Lightened(0.03f + 0.03f * (i - n)) : i % 2 == 0 ? c.Darkened(0.07f) : c.Darkened(0.01f);
                b.UvOverride = new Vector2(cc.X, cc.Z);
                b.Ellipsoid(cc, rr, col, 6, 10);
                if (dots is Color dc)
                    for (int k = 0; k < 2; k++)
                    {
                        float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, 0.1f, 1.1f);
                        var dir = V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el));
                        b.Sphere(cc + dir * rr * 1.01f, 0.06f, dc.Lightened(Rf(rnd, -0.05f, 0.1f)), 2, 4);
                    }
            }
            b.UvOverride = null;
            return Done(b);
        }

        /// <summary>A tall, upright shrub (two stacked balls) for hedgerows and forest edges.</summary>
        public static Mesh TallBush(Color c)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            b.Cylinder(V(0, 0, 0), V(0, 0.5f, 0), 0.1f, 0.08f, Bark, 5, false, false);
            b.Ellipsoid(V(0, 0.75f, 0), V(0.6f, 0.55f, 0.6f), c, 6, 9);
            b.Ellipsoid(V(0.05f, 1.35f, 0.02f), V(0.42f, 0.45f, 0.42f), c.Lightened(0.07f), 5, 8);
            b.Ellipsoid(V(0.35f, 0.55f, -0.2f), V(0.35f, 0.32f, 0.35f), c.Darkened(0.06f), 4, 7);
            return Done(b);
        }

        public static Mesh Sapling(Color c, int seed)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            b.Cylinder(V(0, 0, 0), V(0, 1.0f, 0), 0.06f, 0.04f, Bark, 5, false, false);
            b.Sphere(V(0, 1.2f, 0), 0.42f, c, 5, 8);
            b.Sphere(V(0.22f, 1.0f, 0.1f), 0.26f, c.Darkened(0.06f), 4, 7);
            b.Sphere(V(-0.18f, 1.05f, -0.1f), 0.27f, c.Lightened(0.06f), 4, 7);
            return Done(b);
        }

        // ------------------------------------------------------------------ ground cover

        static void Blade(MeshBuilder b, Vector3 p, Vector3 tip, float w, Color c) => b.Cylinder(p, tip, w, 0f, c, 3, false, false, smooth: false);

        /// <summary>A patch of a few grass tufts over a disc of radius r.</summary>
        public static Mesh GrassPatch(int seed, Color c, int tufts = 6, float r = 0.85f, float h = 0.4f)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed);
            for (int t = 0; t < tufts; t++)
            {
                float a0 = Rf(rnd, 0, Mathf.Tau), d0 = t == 0 ? 0 : Rf(rnd, 0.3f, 1f) * r;
                var cen = V(Mathf.Cos(a0) * d0, 0, Mathf.Sin(a0) * d0);
                var col = c.Lightened(Rf(rnd, -0.06f, 0.08f));
                int n = rnd.Next(4, 6);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.Tau / n + Rf(rnd, -0.3f, 0.3f);
                    var p = cen + V(Mathf.Cos(a) * 0.07f, -0.02f, Mathf.Sin(a) * 0.07f);
                    float hh = h * Rf(rnd, 0.7f, 1.25f);
                    Blade(b, p, p + V(Mathf.Cos(a) * 0.12f, hh, Mathf.Sin(a) * 0.12f), Rf(rnd, 0.045f, 0.065f), i % 2 == 0 ? col : col.Lightened(0.07f));
                }
            }
            return Done(b);
        }

        /// <summary>Knee-high meadow grass with a few seed heads.</summary>
        public static Mesh TallGrass(int seed, Color c)
        {
            var b = new MeshBuilder(Foliage.Tall);
            var rnd = new Random(seed);
            int n = 11;
            for (int i = 0; i < n; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.25f);
                var p = V(Mathf.Cos(a) * d, -0.02f, Mathf.Sin(a) * d);
                float h = Rf(rnd, 0.5f, 0.85f);
                Blade(b, p, p + V(Mathf.Cos(a) * Rf(rnd, 0.1f, 0.25f), h, Mathf.Sin(a) * Rf(rnd, 0.1f, 0.25f)), Rf(rnd, 0.04f, 0.06f), c.Lightened(Rf(rnd, -0.06f, 0.1f)));
            }
            for (int i = 0; i < 3; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau);
                var p = V(Mathf.Cos(a) * 0.1f, 0, Mathf.Sin(a) * 0.1f);
                var top = p + V(Mathf.Cos(a) * 0.12f, Rf(rnd, 0.8f, 1.0f), Mathf.Sin(a) * 0.12f);
                b.Cylinder(p, top, 0.012f, 0.01f, c.Darkened(0.1f), 3, false, false);
                b.Ellipsoid(top + V(0, 0.06f, 0), V(0.03f, 0.08f, 0.03f), GrassDry, 3, 4);
            }
            return Done(b);
        }

        public static Mesh Fern(int seed, Color c)
        {
            var b = new MeshBuilder(Foliage.Shrub);
            var rnd = new Random(seed);
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                float yaw = i * Mathf.Tau / n + Rf(rnd, -0.25f, 0.25f);
                float len = Rf(rnd, 0.5f, 0.75f);
                var col = c.Lightened(Rf(rnd, -0.08f, 0.06f));
                // a frond arching up and out, then drooping: three leafy segments along a curve
                var p = V(0, 0.04f, 0);
                float pitch = Rf(rnd, 58f, 72f);
                for (int k = 0; k < 3; k++)
                {
                    float segLen = len * (k == 0 ? 0.42f : k == 1 ? 0.34f : 0.26f);
                    var dir = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, Mathf.DegToRad(pitch)) * V(0, 0, -1);
                    var mid = p + dir * segLen * 0.5f;
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, Mathf.DegToRad(pitch)), mid)))
                        b.Ellipsoid(Vector3.Zero, V(0.13f - k * 0.025f, 0.016f, segLen * 0.62f), k == 1 ? col.Lightened(0.05f) : col, 2, 4);
                    p += dir * segLen;
                    pitch -= 38f;
                }
            }
            b.Sphere(V(0, 0.05f, 0), 0.08f, c.Darkened(0.2f), 3, 6);
            return Done(b);
        }

        /// <summary>Wildflowers of one shape, heads in `head` (pass Foliage.Tint(white) to colour them per instance):
        /// 0 round blooms with gold eyes (daisies, campions, cornflowers), 1 spikes (lavender, foxgloves), 2 small cups
        /// (buttercups, poppies).</summary>
        public static Mesh Wildflowers(int shape, int seed, Color head)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed * 31 + shape);
            int n = shape switch { 1 => 12, 2 => 14, _ => 11 };
            var stem = LeafDark;
            for (int i = 0; i < n; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = Mathf.Sqrt((float)rnd.NextDouble()) * 0.75f;
                var p = V(Mathf.Cos(a) * r, -0.02f, Mathf.Sin(a) * r);
                float h = shape switch { 1 => Rf(rnd, 0.45f, 0.7f), 2 => Rf(rnd, 0.28f, 0.45f), _ => Rf(rnd, 0.32f, 0.52f) };
                var top = p + V(Rf(rnd, -0.05f, 0.05f), h, Rf(rnd, -0.05f, 0.05f));
                b.Cylinder(p, top, 0.02f, 0.016f, stem, 3, false, false);
                var hc = head.Lightened(Rf(rnd, -0.06f, 0.08f));
                switch (shape)
                {
                    case 0:
                        b.Ellipsoid(top, V(0.11f, 0.03f, 0.11f), hc, 2, 7);
                        b.Ellipsoid(top + V(0, 0.022f, 0), V(0.042f, 0.03f, 0.042f), Gold, 2, 5);
                        break;
                    case 1:
                        b.Ellipsoid(top + V(0, 0.06f, 0), V(0.045f, 0.14f, 0.045f), hc, 3, 5);
                        break;
                    default:
                        b.Ellipsoid(top, V(0.075f, 0.055f, 0.075f), hc, 2, 6, 0f);
                        b.Sphere(top + V(0, 0.02f, 0), 0.025f, Gold.Darkened(0.2f), 2, 4);
                        break;
                }
                if (i % 2 == 0) b.Ellipsoid(p + V(0.05f, h * 0.3f, 0), V(0.07f, 0.014f, 0.032f), Leaf, 2, 4);
            }
            return Done(b);
        }

        /// <summary>The classic round flower patch (one colour, gold centres).</summary>
        public static Mesh FlowerPatch(Color c, int seed)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed);
            for (int i = 0; i < 7; i++)
            {
                float a = (float)(rnd.NextDouble() * Mathf.Tau), r = (float)rnd.NextDouble() * 0.7f;
                var p = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = 0.22f + (float)rnd.NextDouble() * 0.18f;
                b.Cylinder(p, p + Vector3.Up * h, 0.02f, 0.02f, LeafDark, 4, false, false);
                b.Ellipsoid(p + Vector3.Up * h, V(0.09f, 0.05f, 0.09f), c, 4, 8);
                b.Sphere(p + Vector3.Up * (h + 0.03f), 0.035f, Gold, 3, 6);
            }
            return Done(b);
        }

        public static Mesh Clover(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var g = C("#4f9e48");
            for (int i = 0; i < 12; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = Mathf.Sqrt((float)rnd.NextDouble()) * 0.5f;
                var p = V(Mathf.Cos(a) * r, Rf(rnd, 0.03f, 0.08f), Mathf.Sin(a) * r);
                b.Ellipsoid(p, V(0.07f, 0.02f, 0.07f), g.Lightened(Rf(rnd, -0.05f, 0.08f)), 2, 5);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), r = Rf(rnd, 0, 0.4f);
                var p = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                b.Cylinder(p, p + V(0, 0.14f, 0), 0.01f, 0.01f, LeafDark, 3, false, false);
                b.Sphere(p + V(0, 0.16f, 0), 0.035f, i % 2 == 0 ? White : C("#f3a6b8"), 2, 5);
            }
            return Done(b);
        }

        public static Mesh Reeds(int seed, bool cattails)
        {
            var b = new MeshBuilder(Foliage.Tall);
            var rnd = new Random(seed);
            for (int i = 0; i < 12; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.35f);
                var p = V(Mathf.Cos(a) * d, -0.1f, Mathf.Sin(a) * d);
                float h = Rf(rnd, 0.9f, 1.5f);
                Blade(b, p, p + V(Mathf.Cos(a) * Rf(rnd, 0.05f, 0.2f), h, Mathf.Sin(a) * Rf(rnd, 0.05f, 0.2f)), Rf(rnd, 0.035f, 0.05f), Reed.Lightened(Rf(rnd, -0.08f, 0.08f)));
            }
            if (cattails)
                for (int i = 0; i < 4; i++)
                {
                    float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.25f);
                    var p = V(Mathf.Cos(a) * d, -0.1f, Mathf.Sin(a) * d);
                    var top = p + V(Rf(rnd, -0.05f, 0.05f), Rf(rnd, 1.2f, 1.6f), Rf(rnd, -0.05f, 0.05f));
                    b.Cylinder(p, top, 0.014f, 0.01f, Reed.Darkened(0.15f), 3, false, false);
                    b.Ellipsoid(top - V(0, 0.12f, 0), V(0.045f, 0.13f, 0.045f), Cattail, 3, 6);
                    b.Cylinder(top, top + V(0, 0.08f, 0), 0.008f, 0.003f, Reed.Darkened(0.2f), 3, false, false);
                }
            return Done(b);
        }

        public static Mesh LilyPads(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            int n = rnd.Next(3, 6);
            bool flower = rnd.NextDouble() < 0.55;
            for (int i = 0; i < n; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = i == 0 ? 0 : Rf(rnd, 0.5f, 1.1f);
                var p = V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                float r = Rf(rnd, 0.22f, 0.4f);
                b.Cylinder(p, p + V(0, 0.025f, 0), r, r, LilyPad.Lightened(Rf(rnd, -0.06f, 0.08f)), 10, false, true);
                // the notch: a darker wedge line
                float na = Rf(rnd, 0, Mathf.Tau);
                b.Beam(p + V(0, 0.027f, 0), p + V(Mathf.Cos(na) * r * 0.9f, 0.027f, Mathf.Sin(na) * r * 0.9f), 0.03f, 0.004f, LilyPad.Darkened(0.25f));
            }
            if (flower)
            {
                var p = V(0, 0.03f, 0);
                var pink = rnd.NextDouble() < 0.5 ? C("#f6b6cc") : White;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.Tau / 6;
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a) * new Basis(Vector3.Right, -0.6f), p + V(Mathf.Cos(a) * 0.06f, 0.02f, Mathf.Sin(a) * 0.06f))))
                        b.Ellipsoid(V(0, 0, 0.0f), V(0.04f, 0.015f, 0.08f), pink, 2, 5);
                }
                b.Sphere(p + V(0, 0.05f, 0), 0.035f, Gold, 2, 5);
            }
            return Done(b);
        }

        // ------------------------------------------------------------------ dead wood and stones

        public static Mesh FallenLog(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float len = 3.0f, r = 0.3f;
            var a = V(-len * 0.5f, r * 0.8f, 0); var e = V(len * 0.5f, r * 0.85f, 0);
            b.Cylinder(a, e, r, r * 0.9f, Bark, 10, false, false);
            b.Cylinder(a, a + V(-0.01f, 0, 0), r, r, WoodCut, 10, false, true);
            b.Cylinder(a + V(-0.01f, 0, 0), a + V(-0.015f, 0, 0), r * 0.55f, r * 0.55f, WoodRing, 10, false, true);
            b.Cylinder(e, e + V(0.01f, 0, 0), r * 0.9f, r * 0.9f, WoodCut, 10, false, true);
            b.Cylinder(e + V(0.01f, 0, 0), e + V(0.015f, 0, 0), r * 0.5f, r * 0.5f, WoodRing, 10, false, true);
            // a broken branch, moss on top, little mushrooms
            b.Cylinder(V(0.4f, r * 1.4f, 0.05f), V(0.7f, r * 2.6f, -0.2f), 0.07f, 0.04f, Bark, 6);
            for (int i = 0; i < 3; i++)
                b.Ellipsoid(V(Rf(rnd, -1.1f, 1.1f), r * 1.65f, Rf(rnd, -0.08f, 0.08f)), V(Rf(rnd, 0.22f, 0.4f), 0.06f, 0.2f), Moss.Lightened(Rf(rnd, -0.05f, 0.08f)), 3, 7);
            for (int i = 0; i < 3; i++)
            {
                var p = V(Rf(rnd, -1.2f, 1.2f), 0, r + 0.05f);
                b.Cylinder(p, p + V(0, 0.12f, 0), 0.03f, 0.025f, White, 5);
                b.Ellipsoid(p + V(0, 0.12f, 0), V(0.07f, 0.045f, 0.07f), i == 1 ? C("#c98b4a") : C("#e8483a"), 3, 6, 0f);
            }
            return Done(b);
        }

        public static Mesh Stump(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float h = Rf(rnd, 0.35f, 0.55f);
            b.Cylinder(V(0, -0.05f, 0), V(0, h, 0), 0.4f, 0.34f, Bark, 10, false, false);
            b.Cylinder(V(0, h, 0), V(0, h + 0.01f, 0), 0.34f, 0.34f, WoodCut, 10, false, true);
            b.Cylinder(V(0, h + 0.01f, 0), V(0, h + 0.015f, 0), 0.2f, 0.2f, WoodRing, 10, false, true);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.Tau / 4 + Rf(rnd, -0.3f, 0.3f);
                var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.Cylinder(d * 0.25f + V(0, 0.2f, 0), d * 0.62f + V(0, -0.02f, 0), 0.13f, 0.05f, Bark.Darkened(0.05f), 6);
            }
            if (rnd.NextDouble() < 0.6) b.Ellipsoid(V(0.12f, h + 0.02f, -0.05f), V(0.14f, 0.04f, 0.12f), Moss, 3, 6);
            if (rnd.NextDouble() < 0.5)
            {
                var p = V(0.32f, 0, 0.25f);
                b.Cylinder(p, p + V(0, 0.1f, 0), 0.025f, 0.02f, White, 5);
                b.Ellipsoid(p + V(0, 0.1f, 0), V(0.06f, 0.04f, 0.06f), C("#e8483a"), 3, 6, 0f);
            }
            return Done(b);
        }

        public static Mesh MossyRock(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var st = Stone.Lightened(Rf(rnd, -0.06f, 0.04f));
            b.Ellipsoid(V(0, 0.25f, 0), V(0.75f, 0.5f, 0.6f), st, 5, 8);
            b.Ellipsoid(V(0.5f, 0.15f, 0.35f), V(0.4f, 0.3f, 0.35f), st.Darkened(0.08f), 4, 7);
            b.Ellipsoid(V(-0.05f, 0.62f, 0.05f), V(0.55f, 0.16f, 0.45f), Moss, 4, 8, 0f);
            b.Ellipsoid(V(0.5f, 0.38f, 0.35f), V(0.28f, 0.1f, 0.24f), Moss.Lightened(0.06f), 3, 6, 0f);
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
            Building.PropMeshes.HedgeRun(b, -1, seed, fine: false);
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

        public static Mesh WheatClump(int seed, Color c)
        {
            var b = new MeshBuilder(Foliage.Tall);
            var rnd = new Random(seed);
            for (int i = 0; i < 9; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Mathf.Sqrt((float)rnd.NextDouble()) * 0.42f;
                var p = V(Mathf.Cos(a) * d, -0.03f, Mathf.Sin(a) * d);
                var top = p + V(Rf(rnd, -0.06f, 0.06f), Rf(rnd, 0.8f, 1.0f), Rf(rnd, -0.06f, 0.06f));
                b.Cylinder(p, top, 0.018f, 0.012f, c.Darkened(0.12f), 3, false, false);
                b.Ellipsoid(top + V(0, 0.07f, 0), V(0.04f, 0.11f, 0.04f), c.Lightened(Rf(rnd, -0.06f, 0.08f)), 2, 3);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau);
                var p = V(Mathf.Cos(a) * 0.1f, -0.02f, Mathf.Sin(a) * 0.1f);
                Blade(b, p, p + V(Mathf.Cos(a) * 0.25f, 0.45f, Mathf.Sin(a) * 0.25f), 0.04f, c.Darkened(0.2f));
            }
            return Done(b);
        }

        /// <summary>The far stand-in of a grain clump: one soft tuft.</summary>
        public static Mesh GrainFar(Color c)
        {
            var b = new MeshBuilder(Mat.Toon);
            b.Ellipsoid(V(0, 0.45f, 0), V(0.42f, 0.55f, 0.42f), c, 3, 6);
            return Done(b);
        }

        public static Mesh CabbagePlant(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.Tau / 5 + Rf(rnd, -0.2f, 0.2f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a) * new Basis(Vector3.Forward, 0.35f), V(Mathf.Cos(a) * 0.16f, 0.06f, Mathf.Sin(a) * 0.16f))))
                    b.Ellipsoid(Vector3.Zero, V(0.18f, 0.04f, 0.14f), CabbageDark.Lightened(Rf(rnd, -0.04f, 0.06f)), 2, 5);
            }
            b.Ellipsoid(V(0, 0.16f, 0), V(0.17f, 0.15f, 0.17f), Cabbage, 4, 7);
            b.Ellipsoid(V(0, 0.27f, 0), V(0.09f, 0.05f, 0.09f), Cabbage.Lightened(0.12f), 2, 5);
            return Done(b);
        }

        public static Mesh PumpkinPlant(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            float s = Rf(rnd, 0.85f, 1.2f);
            var pc = Pumpkin.Lightened(Rf(rnd, -0.06f, 0.06f));
            b.Ellipsoid(V(0, 0.16f * s, 0), V(0.25f, 0.17f, 0.25f) * s, pc, 4, 8);
            b.Ellipsoid(V(0, 0.16f * s, 0), V(0.13f, 0.175f, 0.27f) * s, pc.Darkened(0.08f), 3, 6);
            b.Cylinder(V(0, 0.3f * s, 0), V(0.03f, 0.4f * s, 0.02f), 0.035f, 0.025f, C("#6b8a3a"), 5);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + Rf(rnd, -0.4f, 0.4f);
                var p = V(Mathf.Cos(a) * 0.38f, 0.05f, Mathf.Sin(a) * 0.38f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), p)))
                    b.Ellipsoid(Vector3.Zero, V(0.2f, 0.035f, 0.17f), LeafDark.Lightened(Rf(rnd, 0f, 0.1f)), 2, 5);
            }
            return Done(b);
        }

        public static Mesh LavenderBush(int seed)
        {
            var b = new MeshBuilder(Foliage.Grass);
            var rnd = new Random(seed);
            b.Ellipsoid(V(0, 0.12f, 0), V(0.32f, 0.2f, 0.32f), LavenderLeaf, 4, 8);
            for (int i = 0; i < 16; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0, 0.26f);
                var p = V(Mathf.Cos(a) * d, 0.2f, Mathf.Sin(a) * d);
                var top = p + V(Mathf.Cos(a) * 0.1f, Rf(rnd, 0.25f, 0.4f), Mathf.Sin(a) * 0.1f);
                b.Cylinder(p, top, 0.01f, 0.008f, LavenderLeaf.Darkened(0.1f), 3, false, false);
                b.Ellipsoid(top + V(0, 0.05f, 0), V(0.025f, 0.08f, 0.025f), Lavender.Lightened(Rf(rnd, -0.08f, 0.08f)), 3, 4);
            }
            return Done(b);
        }

        /// <summary>A tripod of bean poles with climbing leaves.</summary>
        public static Mesh BeanPoles(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            var top = V(0, 1.75f, 0);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.Tau / 3 + 0.3f;
                var foot = V(Mathf.Cos(a) * 0.38f, -0.05f, Mathf.Sin(a) * 0.38f);
                b.Cylinder(foot, top + V(Mathf.Cos(a) * -0.06f, 0.12f, Mathf.Sin(a) * -0.06f), 0.025f, 0.02f, Palette.WoodLight, 5, false, true);
                for (int k = 0; k < 6; k++)
                {
                    float t = (k + Rf(rnd, 0.1f, 0.8f)) / 6.5f;
                    var p = foot.Lerp(top, t) + V(Rf(rnd, -0.06f, 0.06f), 0, Rf(rnd, -0.06f, 0.06f));
                    b.Sphere(p, Rf(rnd, 0.09f, 0.13f), Leaf.Lightened(Rf(rnd, -0.06f, 0.08f)), 3, 5);
                    if (k % 2 == 1) b.Ellipsoid(p + V(0.08f, -0.08f, 0), V(0.015f, 0.07f, 0.015f), C("#7fb04a"), 2, 4);
                }
            }
            b.Cylinder(top, top + V(0, 0.04f, 0), 0.05f, 0.05f, Rope, 6);
            return Done(b);
        }
        static readonly Color Rope = C("#b08a5a");

        public static Mesh Lettuce(int seed)
        {
            var b = new MeshBuilder(Mat.Toon);
            var rnd = new Random(seed);
            for (int i = 0; i < 3; i++)
            {
                var p = V((i - 1) * 0.32f + Rf(rnd, -0.04f, 0.04f), 0, Rf(rnd, -0.04f, 0.04f));
                b.Ellipsoid(p + V(0, 0.06f, 0), V(0.13f, 0.08f, 0.13f), C("#b5e06a").Lightened(Rf(rnd, -0.05f, 0.05f)), 4, 7);
                b.Ellipsoid(p + V(0, 0.1f, 0), V(0.07f, 0.06f, 0.07f), C("#d4ef8a"), 3, 6);
            }
            return Done(b);
        }
    }
}
