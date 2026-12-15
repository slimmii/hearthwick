// The meshes of the farm animals, the mountain goat, the polar bear, the dolphin and the dogs, smooth and rounded like the characters and the horse: swept bodies, lathed legs whose
// round tops sit inside the body, ellipsoid ears, round ink eyes with a glint. Each animal is a few parts (body, head,
// leg, tail) in the local space of the node the game hangs them on and animates (Animals.cs). Sketched in Blender first:
// tools/blender_sketch/animals.py mirrors this file part by part.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Ambient
{
    public static class AnimalMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static readonly Color Pink = C("#f3b2b2"), Dark = C("#3a3236"), Orange = C("#f2a23a"), Red = C("#e0453a");



        // ---------------------------------------------------------------- cow

        /// <summary>Catmull-Rom through rows of numbers: n + 1 rows.</summary>
        static float[][] Smooth(float[][] keys, int n)
        {
            int m = keys.Length;
            var o = new float[n + 1][];
            for (int k = 0; k <= n; k++)
            {
                float u = k / (float)n * (m - 1);
                int i = Math.Min((int)u, m - 2);
                float t = u - i;
                float[] p0 = keys[Math.Max(i - 1, 0)], p1 = keys[i], p2 = keys[i + 1], p3 = keys[Math.Min(i + 2, m - 1)];
                o[k] = new float[p1.Length];
                for (int c = 0; c < p1.Length; c++)
                    o[k][c] = 0.5f * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t * t * t);
            }
            return o;
        }

        /// <summary>Rows of (y, z, half width, half depth) swept into a rounded body along z.</summary>
        static void SweepRows(MeshBuilder b, float[][] k, Color c, int seg, float n, Func<int, int, Color> colorAt)
        {
            var path = new Vector3[k.Length]; var w = new float[k.Length]; var d = new float[k.Length];
            for (int i = 0; i < k.Length; i++) { path[i] = V(0, k[i][0], k[i][1]); w[i] = k[i][2]; d[i] = k[i][3]; }
            b.Sweep(path, w, d, c, seg, null, n, true, colorAt);
        }

        /// <summary>The cow is smooth and rounded like the characters and the horse, not faceted: a swept barrel with soft
        /// edged patches, a neck that pivots inside the chest (the head node), legs whose round shoulders sit inside the body.
        /// Always smooth, also in the --faceted-characters trial.
        /// look: 0 white with black patches, 1 white with brown patches, 2 ginger with cream patches.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) Cow(int look)
        {
            var coat = look == 2 ? C("#b9733f") : Palette.White;
            var spot = look == 0 ? Dark : look == 1 ? C("#8a5a3b") : C("#f1e1c8");
            var tuft = look == 2 ? C("#8a5a3b") : spot;
            Color horn = C("#f4e3b0"), hoof = C("#4a3d3a"), muzzle = C("#f6bcbc");
            var rnd = new Random(look * 7 + 3);
            // patches: along the body 0..1, around it 0..1 (0 left side, 0.25 back, 0.5 right side), size along, size around
            var patches = new List<(float T, float A, float St, float Sa)>();
            for (int i = 0; i < 6; i++) patches.Add((Rf(rnd, 0.08f, 0.92f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.07f, 0.13f), Rf(rnd, 0.1f, 0.19f), Rf(rnd, 0.07f, 0.12f)));
            patches.Add((0.42f, 0.25f, 0.16f, 0.08f));
            const int N = 30, Seg = 32;
            Color BodyCol(int i, int j)
            {
                float t = i / (float)N, a = j / (float)Seg, k = 0f;
                foreach (var (pt, pa, st, sa) in patches)
                {
                    float da = Mathf.Abs(a - pa); da = Mathf.Min(da, 1f - da);
                    float u = (t - pt) / st, v = da / sa;
                    k = Mathf.Max(k, Mathf.Clamp((1f - u * u - v * v) * 4f, 0f, 1f));   // a soft edge, one quad wide
                }
                return (a > 0.66f && a < 0.84f ? coat.Lightened(0.06f) : coat).Lerp(spot, k * k * (3f - 2f * k));
            }

            var bb = new MeshBuilder();
            SweepRows(bb, Smooth(new[] { new[] { 0.03f, -0.44f, 0.31f, 0.33f }, new[] { 0f, -0.26f, 0.38f, 0.4f }, new[] { -0.04f, 0f, 0.41f, 0.425f },
                new[] { -0.04f, 0.24f, 0.415f, 0.425f }, new[] { 0.01f, 0.46f, 0.33f, 0.34f } }, N), coat, Seg, 2.5f, BodyCol);
            bb.Ellipsoid(V(0, -0.42f, 0.3f), V(0.15f, 0.1f, 0.16f), muzzle, 6, 12);                                     // udder
            foreach (float sx in new[] { -1f, 1f }) bb.Ellipsoid(V(sx * 0.06f, -0.51f, 0.3f), V(0.022f, 0.035f, 0.022f), muzzle.Darkened(0.12f), 4, 6);

            var hb = new MeshBuilder();
            // the neck, from inside the chest up to the poll
            hb.Sweep(new[] { V(0, -0.04f, 0.1f), V(0, 0.06f, -0.12f), V(0, 0.16f, -0.3f) }, new[] { 0.25f, 0.22f, 0.19f }, new[] { 0.28f, 0.24f, 0.2f }, coat, 14, null, 2.2f);
            // the head: a broad forehead, round cheeks, a wide soft muzzle
            SweepRows(hb, Smooth(new[] { new[] { 0.2f, -0.26f, 0.2f, 0.19f }, new[] { 0.2f, -0.4f, 0.225f, 0.21f }, new[] { 0.15f, -0.56f, 0.19f, 0.165f },
                new[] { 0.11f, -0.68f, 0.18f, 0.13f }, new[] { 0.1f, -0.74f, 0.17f, 0.12f } }, 10), coat, 18, 2.5f,
                (i, j) => i >= 7 ? muzzle : i <= 4 && j >= 2 && j <= 7 ? spot : coat);
            foreach (float sx in new[] { -1f, 1f })
            {
                hb.Ellipsoid(V(sx * 0.075f, 0.115f, -0.862f), V(0.03f, 0.022f, 0.014f), muzzle.Darkened(0.4f), 4, 8);   // nostrils
                hb.Ellipsoid(V(sx * 0.205f, 0.235f, -0.45f), V(0.022f, 0.062f, 0.052f), Palette.Ink, 6, 10);            // eyes
                hb.Sphere(V(sx * 0.222f, 0.258f, -0.47f), 0.017f, Palette.White, 4, 6);
                hb.Sweep(new[] { V(sx * 0.12f, 0.36f, -0.3f), V(sx * 0.23f, 0.42f, -0.31f), V(sx * 0.28f, 0.5f, -0.33f), V(sx * 0.27f, 0.57f, -0.35f) },
                    new[] { 0.045f, 0.04f, 0.028f, 0f }, new[] { 0.045f, 0.04f, 0.028f, 0f }, horn, 8);
                using (hb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * -18f)), V(sx * 0.21f, 0.29f, -0.25f))))   // ears: a leaf, pink inside
                {
                    hb.Ellipsoid(V(sx * 0.1f, 0, 0), V(0.12f, 0.035f, 0.07f), coat, 6, 10);
                    hb.Ellipsoid(V(sx * 0.1f, 0, -0.035f), V(0.08f, 0.02f, 0.045f), muzzle, 5, 8);
                }
            }
            hb.Sweep(new[] { V(0, 0.37f, -0.25f), V(0, 0.41f, -0.33f), V(0, 0.37f, -0.42f) }, new[] { 0.09f, 0.11f, 0.05f }, new[] { 0.04f, 0.05f, 0.025f }, tuft, 10);   // forelock

            var lb = new MeshBuilder();
            lb.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.19f), new Vector2(0.1f, 0.17f), new Vector2(0.155f, 0.06f), new Vector2(0.16f, -0.08f), new Vector2(0.135f, -0.24f),
                new Vector2(0.108f, -0.36f), new Vector2(0.112f, -0.42f), new Vector2(0.095f, -0.5f), new Vector2(0.092f, -0.58f), new Vector2(0.108f, -0.64f), new Vector2(0.106f, -0.665f) }, coat, 14, 1.15f);
            lb.Lathe(Vector3.Zero, new[] { new Vector2(0.1f, -0.65f), new Vector2(0.125f, -0.665f), new Vector2(0.14f, -0.75f), new Vector2(0.134f, -0.76f), new Vector2(0f, -0.76f) }, hoof, 14, 1.15f);

            var tb = new MeshBuilder();
            tb.Sweep(new[] { V(0, 0.02f, -0.08f), V(0, -0.02f, 0.05f), V(0, -0.3f, 0.1f), V(0, -0.56f, 0.1f) }, new[] { 0.035f, 0.032f, 0.024f, 0.02f }, new[] { 0.035f, 0.032f, 0.024f, 0.02f }, coat, 8);
            tb.Sweep(new[] { V(0, -0.52f, 0.1f), V(0, -0.64f, 0.105f), V(0, -0.8f, 0.09f) }, new[] { 0.035f, 0.065f, 0f }, new[] { 0.035f, 0.065f, 0f }, tuft, 8);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- sheep

        static readonly float[] Sides = { -1f, 1f };
        static Vector2[] Prof(params float[] ry) { var p = new Vector2[ry.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(ry[i * 2], ry[i * 2 + 1]); return p; }

        /// <summary>How much a point (along 0..1, around 0..1) is inside one of the soft edged patches.</summary>
        static float PatchK(List<(float T, float A, float St, float Sa)> patches, float t, float a)
        {
            float k = 0f;
            foreach (var (pt, pa, st, sa) in patches)
            {
                float da = Mathf.Abs(a - pa); da = Mathf.Min(da, 1f - da);
                float u = (t - pt) / st, v = da / sa;
                k = Mathf.Max(k, Mathf.Clamp((1f - u * u - v * v) * 4f, 0f, 1f));
            }
            return k * k * (3f - 2f * k);
        }

        /// <summary>Round ink eyes with a glint, like the characters'.</summary>
        static void Eyes(MeshBuilder b, float x, float y, float z, float r)
        {
            foreach (float sx in Sides)
            {
                b.Ellipsoid(V(sx * x, y, z), V(r * 0.55f, r * 1.25f, r), Palette.Ink, 6, 10);
                b.Sphere(V(sx * (x + r * 0.42f), y + r * 0.5f, z - r * 0.45f), r * 0.34f, Palette.White, 4, 6);
            }
        }

        public static (Mesh Body, Mesh Head, Mesh Leg) Sheep()
        {
            Color wool = C("#f6f2e6"), face = C("#4a3f42"), nose = C("#2f2729");
            var bb = new MeshBuilder();
            bb.Ellipsoid(Vector3.Zero, V(0.35f, 0.32f, 0.47f), wool, 10, 16);
            // the fleece: even rows of round puffs around the barrel (none under the belly), a few along the back
            for (int zi = 0; zi < 5; zi++)
            {
                float z = -0.36f + zi * 0.18f, fat = 1f - 0.28f * Mathf.Abs(zi - 2) / 2f;
                for (int k = 0; k < 7; k++)
                {
                    float a = Mathf.DegToRad(-35f + k * 41.7f + (zi % 2) * 20f);
                    bb.Sphere(V(Mathf.Cos(a) * 0.25f * fat, Mathf.Sin(a) * 0.21f * fat + 0.02f, z), (k + zi) % 2 != 0 ? 0.165f : 0.15f, (k + zi) % 3 == 0 ? wool.Darkened(0.025f) : wool, 7, 10);
                }
            }
            bb.Sphere(V(0, 0, -0.4f), 0.2f, wool, 7, 10);                                                 // chest and rump
            bb.Sphere(V(0, 0.02f, 0.4f), 0.2f, wool, 7, 10);
            bb.Ellipsoid(V(0, 0.06f, 0.56f), V(0.07f, 0.09f, 0.07f), wool, 6, 8);                         // tail
            var hb = new MeshBuilder();
            hb.Sphere(V(0, -0.02f, 0.12f), 0.19f, wool, 7, 10);                                           // woolly neck, into the body
            // a short round face, wider at the cheeks
            hb.Sweep(new[] { V(0, 0.02f, 0), V(0, 0, -0.11f), V(0, -0.045f, -0.2f) }, new[] { 0.15f, 0.15f, 0.115f }, new[] { 0.155f, 0.15f, 0.1f }, face, 14, null, 2.2f);
            hb.Ellipsoid(V(0, -0.075f, -0.3f), V(0.045f, 0.028f, 0.02f), nose, 5, 8);                     // nose
            hb.Ellipsoid(V(0, 0.15f, 0), V(0.16f, 0.11f, 0.14f), wool, 7, 10);                            // a woolly cap with a tuft
            hb.Sphere(V(0, 0.2f, -0.08f), 0.085f, wool, 6, 8);
            foreach (float sx in Sides)
            {
                using (hb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * -28f)), V(sx * 0.14f, 0.04f, -0.06f))))   // ears: drooping leaves, pink inside
                {
                    hb.Ellipsoid(V(sx * 0.09f, 0, 0), V(0.11f, 0.032f, 0.058f), face, 6, 8);
                    hb.Ellipsoid(V(sx * 0.1f, 0, -0.03f), V(0.07f, 0.018f, 0.034f), Pink, 5, 8);
                }
                hb.Sphere(V(sx * 0.098f, 0.045f, -0.165f), 0.043f, Palette.White, 6, 8);                  // big round eyes
                hb.Sphere(V(sx * 0.105f, 0.042f, -0.19f), 0.026f, Palette.Ink, 5, 8);
                hb.Sphere(V(sx * 0.115f, 0.055f, -0.208f), 0.008f, Palette.White, 3, 4);
            }
            var lb = new MeshBuilder();
            lb.Lathe(Vector3.Zero, Prof(0, 0.1f, 0.065f, 0.08f, 0.085f, 0, 0.075f, -0.14f, 0.064f, -0.28f, 0.064f, -0.375f), face, 10);
            lb.Lathe(Vector3.Zero, Prof(0.062f, -0.365f, 0.074f, -0.375f, 0.08f, -0.432f, 0, -0.44f), nose, 10);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh());
        }

        // ---------------------------------------------------------------- mountain goat

        /// <summary>The goat's body rides this high (the head hangs on a neck pivot inside the chest at +(0, 0.1, -0.33), the
        /// tail at +(0, 0.13, 0.42), the legs at GoatHips).</summary>
        public const float GoatBodyY = 0.62f;
        public static readonly Vector3[] GoatHips = { new(-0.15f, -0.14f, -0.27f), new(0.15f, -0.14f, -0.27f), new(-0.15f, -0.14f, 0.27f), new(0.15f, -0.14f, 0.27f) };

        /// <summary>The mountain goat (tools/blender_sketch/animals.py, scene "Goat"): white and shaggy, a hump over the
        /// shoulders, a beard, short dark horns swept back, cloven hooves. A kid is the same goat (drawn smaller) with buds
        /// for horns and no beard.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) Goat(bool kid)
        {
            Color coat = C("#ebe3d0"), under = coat.Darkened(0.09f), horn = C("#3a3236"), hoof = C("#4a3d3a"), nose = C("#2f2729");
            const int N = 26, Seg = 26;
            var bb = new MeshBuilder();
            // a deep chest and a hump over the shoulders, slimmer behind; the coat a shade darker under the belly
            SweepRows(bb, Smooth(new[] { new[] { 0.02f, -0.4f, 0.2f, 0.25f }, new[] { 0.08f, -0.25f, 0.27f, 0.35f }, new[] { 0.03f, 0f, 0.27f, 0.31f },
                new[] { 0f, 0.24f, 0.25f, 0.28f }, new[] { 0.03f, 0.42f, 0.17f, 0.19f } }, N), coat, Seg, 2.3f, (i, j) => j / (float)Seg is > 0.62f and < 0.88f ? under : coat);
            // shaggy: the coat hangs down over the belly in a scalloped skirt, longest at the chest
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f, z = -0.3f + t * 0.6f;
                foreach (float sx in Sides)
                    bb.Ellipsoid(V(sx * (0.185f - 0.02f * t), -0.15f - 0.03f * (1f - t), z), V(0.09f, 0.15f - 0.05f * t, 0.095f), i % 2 != 0 ? coat : under, 6, 10);
            }
            bb.Sweep(new[] { V(0, -0.16f, -0.36f), V(0, -0.3f, -0.34f), V(0, -0.4f, -0.3f) }, new[] { 0.13f, 0.1f, 0f }, new[] { 0.1f, 0.08f, 0f }, coat, 8);   // the chest's bib

            var hb = new MeshBuilder();
            // (the head a little bigger than life, like the other animals')
            using (hb.PushXf(new Transform3D(Basis.Identity.Scaled(Vector3.One * 1.14f), Vector3.Zero)))
            {
                // the neck, from inside the chest up to the poll
                hb.Sweep(new[] { V(0, -0.07f, 0.1f), V(0, 0.06f, -0.04f), V(0, 0.17f, -0.14f) }, new[] { 0.17f, 0.15f, 0.125f }, new[] { 0.2f, 0.17f, 0.14f }, coat, 14, null, 2.2f);
                // a long face, broad between the eyes, narrowing to the muzzle
                SweepRows(hb, Smooth(new[] { new[] { 0.23f, -0.1f, 0.125f, 0.12f }, new[] { 0.22f, -0.2f, 0.13f, 0.12f }, new[] { 0.17f, -0.31f, 0.1f, 0.09f },
                    new[] { 0.125f, -0.4f, 0.078f, 0.066f } }, 9), coat, 16, 2.4f, null);
                hb.Ellipsoid(V(0, 0.14f, -0.455f), V(0.04f, 0.028f, 0.022f), nose, 5, 8);                                 // nose
                if (!kid)
                    hb.Sweep(new[] { V(0, 0.08f, -0.37f), V(0, -0.03f, -0.36f), V(0, -0.15f, -0.33f) }, new[] { 0.045f, 0.05f, 0f }, new[] { 0.04f, 0.045f, 0f }, coat, 8);   // the beard
                foreach (float sx in Sides)
                {
                    if (kid)                                                                                              // buds
                        hb.Sweep(new[] { V(sx * 0.055f, 0.31f, -0.13f), V(sx * 0.06f, 0.37f, -0.12f) }, new[] { 0.024f, 0f }, new[] { 0.024f, 0f }, horn, 7);
                    else                                                                                                  // horns: up and swept back to a point
                        hb.Sweep(new[] { V(sx * 0.055f, 0.31f, -0.14f), V(sx * 0.065f, 0.42f, -0.13f), V(sx * 0.078f, 0.51f, -0.08f), V(sx * 0.09f, 0.56f, 0f) },
                            new[] { 0.034f, 0.03f, 0.022f, 0f }, new[] { 0.034f, 0.03f, 0.022f, 0f }, horn, 8);
                    using (hb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * -12f)), V(sx * 0.115f, 0.27f, -0.09f))))   // ears: leaves held out to the sides, pink inside
                    {
                        hb.Ellipsoid(V(sx * 0.08f, 0, 0), V(0.095f, 0.03f, 0.05f), coat, 6, 8);
                        hb.Ellipsoid(V(sx * 0.085f, 0, -0.028f), V(0.06f, 0.016f, 0.03f), Pink, 5, 8);
                    }
                }
                Eyes(hb, 0.114f, 0.235f, -0.25f, 0.04f);
            }

            // sturdy legs with shaggy breeches at the top; cloven hooves (two toes)
            var lb = new MeshBuilder();
            lb.Lathe(Vector3.Zero, Prof(0, 0.12f, 0.085f, 0.1f, 0.115f, 0, 0.11f, -0.1f, 0.075f, -0.2f, 0.058f, -0.3f, 0.056f, -0.385f), coat, 12);
            foreach (float sx in Sides)
                lb.Lathe(V(sx * 0.028f, 0, -0.012f), Prof(0.04f, -0.375f, 0.05f, -0.39f, 0.054f, -0.47f, 0, -0.48f), hoof, 8, 1.35f);

            var tb = new MeshBuilder();
            tb.Sweep(new[] { V(0, -0.03f, -0.05f), V(0, 0.04f, 0.03f), V(0, 0.12f, 0.05f) }, new[] { 0.05f, 0.055f, 0f }, new[] { 0.04f, 0.045f, 0f }, coat, 8);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- polar bear

        /// <summary>The bear's body rides this high (the head hangs on a neck pivot inside the chest at +(0, 0.04, -0.56),
        /// the tail at +(0, 0.1, 0.62), the legs at BearHips: the front pair first).</summary>
        public const float BearBodyY = 0.8f;
        public static readonly Vector3[] BearHips = { new(-0.22f, -0.2f, -0.38f), new(0.22f, -0.2f, -0.38f), new(-0.23f, -0.18f, 0.4f), new(0.23f, -0.18f, 0.4f) };
        /// <summary>How much bigger than life the head is drawn (a cub's more: it is drawn at the cub's size).</summary>
        const float BearHead = 1.12f, BearCubHead = 1.4f;

        /// <summary>The polar bear of the caves (tools/blender_sketch/animals.py, scene "PolarBear"): long and heavy, the
        /// rump a little higher than the shoulders, a long low neck and a small head with a straight snout, round little ears,
        /// a black nose; thick legs on broad paws with dark claws. Cream white, a shade warmer underneath. A cub is the same
        /// bear (drawn smaller) with a bigger head for its body and a shorter snout.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) PolarBear(bool cub)
        {
            Color coat = C("#f2ecdc"), under = C("#e3d8c0"), nose = C("#262022"), claw = C("#3b3230"), inner = C("#cbbfae");
            const int N = 30, Seg = 28;
            var bb = new MeshBuilder();
            // the shoulders, the long back rising to the rump, the coat warmer under the belly
            SweepRows(bb, Smooth(new[] { new[] { 0f, -0.64f, 0.25f, 0.29f }, new[] { 0.02f, -0.44f, 0.36f, 0.4f }, new[] { 0.03f, -0.12f, 0.38f, 0.41f },
                new[] { 0.07f, 0.2f, 0.385f, 0.42f }, new[] { 0.09f, 0.44f, 0.33f, 0.37f }, new[] { 0.07f, 0.62f, 0.17f, 0.2f } }, N), coat, Seg, 2.2f,
                (i, j) => j / (float)Seg is > 0.6f and < 0.9f ? under : coat);
            // a thick ruff of fur over the shoulders, and the haunches
            foreach (float sx in Sides)
            {
                bb.Ellipsoid(V(sx * 0.17f, -0.02f, -0.4f), V(0.19f, 0.3f, 0.25f), coat, 8, 12);
                bb.Ellipsoid(V(sx * 0.17f, -0.03f, 0.38f), V(0.2f, 0.31f, 0.27f), coat, 8, 12);
            }

            var hb = new MeshBuilder();
            using (hb.PushXf(new Transform3D(Basis.Identity.Scaled(Vector3.One * (cub ? BearCubHead : BearHead)), Vector3.Zero)))
            {
                // the long neck, low out of the chest
                hb.Sweep(new[] { V(0, -0.04f, 0.16f), V(0, 0.04f, -0.06f), V(0, 0.1f, -0.24f) }, new[] { 0.25f, 0.21f, 0.17f }, new[] { 0.28f, 0.23f, 0.18f }, coat, 16, null, 2.2f);
                // the skull: flat on top, narrowing straight to the snout (a cub's shorter and rounder)
                float snout = cub ? 0.82f : 1f;
                SweepRows(hb, Smooth(new[] { new[] { 0.13f, -0.22f, 0.165f, 0.16f }, new[] { 0.15f, -0.34f, 0.18f, 0.165f }, new[] { 0.13f, -0.44f, 0.14f, 0.13f },
                    new[] { 0.1f, -0.44f - 0.1f * snout, 0.1f, 0.09f }, new[] { 0.09f, -0.44f - 0.17f * snout, 0.072f, 0.066f } }, 10), coat, 18, 2.4f,
                    (i, j) => i >= 8 && j / 18f is > 0.55f and < 0.95f ? under : coat);
                float z = -0.44f - 0.17f * snout;
                hb.Ellipsoid(V(0, 0.112f, z - 0.02f), V(0.045f, 0.034f, 0.03f), nose, 6, 10);                                  // the nose
                hb.Sweep(new[] { V(0, 0.055f, z + 0.04f), V(0, 0.045f, z + 0.1f) }, new[] { 0.03f, 0f }, new[] { 0.012f, 0f }, nose, 6);   // the mouth's line
                Eyes(hb, 0.088f, 0.205f, -0.42f, 0.028f);
                foreach (float sx in Sides)                                                                                    // small round ears
                    using (hb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * -20f)), V(sx * 0.12f, 0.27f, -0.28f))))
                    {
                        hb.Ellipsoid(V(0, 0.03f, 0), V(0.05f, 0.045f, 0.028f), coat, 6, 10);
                        hb.Ellipsoid(V(0, 0.03f, -0.012f), V(0.03f, 0.028f, 0.016f), inner, 5, 8);
                    }
            }

            // a thick leg, its round top inside the body, on a broad paw with four dark claws
            var lb = new MeshBuilder();
            lb.Lathe(Vector3.Zero, Prof(0, 0.16f, 0.13f, 0.13f, 0.165f, 0, 0.15f, -0.16f, 0.122f, -0.32f, 0.112f, -0.42f, 0.125f, -0.49f), coat, 14);
            lb.Ellipsoid(V(0, -0.52f, -0.045f), V(0.135f, 0.085f, 0.17f), coat, 8, 12);
            for (int i = 0; i < 4; i++) lb.Ellipsoid(V((i - 1.5f) * 0.052f, -0.55f, -0.205f), V(0.018f, 0.018f, 0.03f), claw, 4, 6);

            var tb = new MeshBuilder();
            tb.Ellipsoid(V(0, 0, 0.02f), V(0.06f, 0.06f, 0.07f), coat, 6, 10);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- dolphin

        /// <summary>A calf is the grown dolphin drawn this much smaller.</summary>
        public const float DolphinCalf = 0.6f;
        /// <summary>Where the head and the tail hang on the body (both pivots inside it).</summary>
        public static readonly Vector3 DolphinHead = new(0, 0, -0.4f), DolphinTail = new(0, 0, 0.35f);

        /// <summary>The dolphin of the sea off the coast (tools/blender_sketch/animals.py, scene "Dolphin"): a friendly
        /// bottlenose. A round melon of a forehead over a short beak with a smile, a fin on the back that leans back,
        /// flippers, a narrow tall tail stock and round flukes; blue-grey on the back, pale under. The body's origin is its
        /// middle (the game sets it at the waterline or under it), the head hangs on DolphinHead, the tail on DolphinTail.</summary>
        public static (Mesh Body, Mesh Head, Mesh Tail) Dolphin()
        {
            Color back = C("#6f8ea8"), belly = C("#e4ebee"), fin = back.Darkened(0.08f), mouth = C("#3f4f5e");
            const int N = 22, Seg = 26;
            Color Col(int j) => j / (float)Seg is > 0.56f and < 0.94f ? belly : back;
            var bb = new MeshBuilder();
            SweepRows(bb, Smooth(new[] { new[] { 0f, -0.3f, 0.26f, 0.26f }, new[] { 0f, -0.1f, 0.27f, 0.27f }, new[] { 0f, 0.1f, 0.26f, 0.265f }, new[] { -0.01f, 0.42f, 0.17f, 0.19f } }, N),
                back, Seg, 2.1f, (i, j) => Col(j));
            // the fin on the back, leaning back
            using (bb.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-40f)), V(0, 0.22f, 0.02f))))
                bb.Ellipsoid(V(0, 0.1f, 0), V(0.035f, 0.2f, 0.11f), fin, 8, 12);
            // flippers, held out and back
            foreach (float sx in Sides)
                using (bb.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(sx * -40f)), V(sx * 0.21f, -0.13f, -0.22f))))
                using (bb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * 42f)), Vector3.Zero)))
                    bb.Ellipsoid(V(sx * 0.09f, 0, 0.02f), V(0.13f, 0.028f, 0.065f), fin, 6, 10);
            bb.Ellipsoid(V(0, 0.255f, -0.3f), V(0.025f, 0.012f, 0.018f), mouth, 4, 8);                                   // the blowhole

            // the melon (a round forehead), then the short beak
            var hb = new MeshBuilder();
            SweepRows(hb, Smooth(new[] { new[] { 0f, 0.12f, 0.235f, 0.235f }, new[] { 0.012f, 0f, 0.245f, 0.245f }, new[] { 0f, -0.12f, 0.2f, 0.19f },
                new[] { -0.05f, -0.22f, 0.1f, 0.08f }, new[] { -0.065f, -0.36f, 0.065f, 0.05f } }, 12), back, Seg, 2.2f,
                (i, j) => j / (float)Seg is > 0.56f and < 0.94f || (i >= 10 && j / (float)Seg > 0.5f) ? belly : back);
            // the smile, from the tip of the beak curving up toward the eye
            foreach (float sx in Sides)
                hb.Tube(new[] { V(sx * 0.062f, -0.075f, -0.33f), V(sx * 0.085f, -0.072f, -0.24f), V(sx * 0.14f, -0.05f, -0.17f), V(sx * 0.175f, -0.015f, -0.135f) }, 0.007f, mouth, 5);
            Eyes(hb, 0.2f, 0.035f, -0.09f, 0.03f);

            // the tail stock, narrow and tall, then two round flukes swept back
            var tb = new MeshBuilder();
            SweepRows(tb, Smooth(new[] { new[] { 0f, -0.05f, 0.17f, 0.19f }, new[] { 0f, 0.22f, 0.11f, 0.14f }, new[] { 0f, 0.46f, 0.055f, 0.085f }, new[] { 0f, 0.6f, 0.035f, 0.05f } }, 12),
                back, Seg, 2.1f, (i, j) => Col(j));
            foreach (float sx in Sides)
                using (tb.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(sx * 30f)), V(sx * 0.02f, 0, 0.6f))))
                    tb.Ellipsoid(V(sx * 0.15f, 0, 0.03f), V(0.17f, 0.026f, 0.085f), fin, 6, 12);
            return (bb.ToMesh(), hb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- pig

        /// <summary>look: 0 pink, 1 pink with dark spots, 2 ginger, 3 black with a pink saddle.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) Pig(int look)
        {
            var pink = C("#f6b3b5");
            var skin = look switch { 2 => C("#dc8b55"), 3 => C("#3d3539"), _ => pink };
            var snout = look switch { 2 => C("#eba27c"), 3 => C("#f2a3ab"), _ => C("#f39aa4") };
            Color spot = C("#3d3539"), trotter = C("#5e4a46");
            var rnd = new Random(17);
            var patches = new List<(float T, float A, float St, float Sa)>();
            if (look == 1)
                for (int i = 0; i < 7; i++) patches.Add((Rf(rnd, 0.1f, 0.9f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.05f, 0.15f), Rf(rnd, 0.09f, 0.15f), Rf(rnd, 0.055f, 0.095f)));
            const int N = 40, Seg = 44;
            Color BodyCol(int i, int j)
            {
                float t = i / (float)N;
                if (look == 3)   // a pink saddle over the shoulders
                {
                    float k = Mathf.Clamp((1f - Mathf.Abs(t - 0.3f) / 0.13f) * 4f, 0f, 1f);
                    return skin.Lerp(pink, k * k * (3f - 2f * k));
                }
                return skin.Lerp(spot, PatchK(patches, t, j / (float)Seg));
            }
            var bb = new MeshBuilder();
            SweepRows(bb, Smooth(new[] { new[] { 0f, -0.24f, 0.25f, 0.25f }, new[] { 0f, -0.1f, 0.3f, 0.285f }, new[] { -0.01f, 0.1f, 0.31f, 0.29f }, new[] { 0f, 0.26f, 0.26f, 0.26f } }, N), skin, Seg, 2.3f, BodyCol);
            var hb = new MeshBuilder();
            hb.Sweep(new[] { V(0, 0, 0.08f), V(0, 0.02f, -0.06f), V(0, 0, -0.2f) }, new[] { 0.22f, 0.215f, 0.16f }, new[] { 0.21f, 0.205f, 0.15f }, skin, 14, null, 2.3f);
            hb.Cylinder(V(0, -0.025f, -0.26f), V(0, -0.03f, -0.375f), 0.1f, 0.092f, snout, 14);           // the snout: a flat disc on a short stub
            hb.Cylinder(V(0, -0.03f, -0.375f), V(0, -0.03f, -0.385f), 0.092f, 0.08f, snout.Lightened(0.08f), 14);
            foreach (float sx in Sides)
            {
                hb.Ellipsoid(V(sx * 0.034f, -0.03f, -0.386f), V(0.016f, 0.026f, 0.008f), snout.Darkened(0.45f), 4, 6);
                using (hb.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-50f)), V(sx * 0.13f, 0.15f, -0.04f))))   // ears flopping forward
                    hb.Ellipsoid(V(0, 0.07f, 0), V(0.07f, 0.1f, 0.022f), look == 3 ? skin : skin.Darkened(0.06f), 6, 8);
            }
            Eyes(hb, 0.135f, 0.07f, -0.2f, 0.034f);
            var lb = new MeshBuilder();
            lb.Lathe(Vector3.Zero, Prof(0, 0.09f, 0.06f, 0.07f, 0.084f, 0, 0.08f, -0.1f, 0.068f, -0.2f, 0.066f, -0.27f), skin, 10);
            lb.Lathe(Vector3.Zero, Prof(0.064f, -0.26f, 0.074f, -0.27f, 0.078f, -0.315f, 0, -0.32f), trotter, 10);
            // the curly tail: a little corkscrew
            var tb = new MeshBuilder();
            var curl = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f, a = t * Mathf.Tau * 1.6f;
                curl.Add(V(Mathf.Sin(a) * 0.04f * (1f - t * 0.3f), (1f - Mathf.Cos(a)) * 0.035f + t * 0.03f - 0.02f, t * 0.1f - 0.04f));
            }
            tb.Tube(curl, 0.017f, skin, 6);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- dog

        /// <summary>The dogs' looks: 0 a tan mutt, 1 black and tan, 2 white with brown patches, 3 a grey husky (pricked ears,
        /// a curled tail: the dog of the snowy north), 4 chocolate, 5 golden.</summary>
        public const int DogLooks = 6, DogHusky = 3;

        enum DogTail { Plume, Whip, Curl }

        // coat, under (belly, chest, muzzle, paws), ears, patches, pricked ears, the tail
        static readonly (string Coat, string Under, string Ears, string Patch, bool Pricked, DogTail Tail)[] DogCoats =
        {
            ("#c98b4a", "#f4e6cc", "#8a5a3a", null, false, DogTail.Plume),
            ("#3a3236", "#c98b4a", "#2f2729", null, false, DogTail.Whip),
            ("#fbf7ee", "#fbf7ee", "#8a5a3a", "#8a5a3a", false, DogTail.Whip),
            ("#8a8d96", "#fbf7ee", "#6f727c", null, true, DogTail.Curl),
            ("#6b4630", "#7d5438", "#553623", null, false, DogTail.Whip),
            ("#e2b060", "#f6e3b4", "#c98b4a", null, false, DogTail.Plume),
        };

        /// <summary>A dog's colours by its look (the journal draws it from these): coat, underside, ears, and whether the
        /// ears stand up.</summary>
        public static (Color Coat, Color Under, Color Ears, bool Pricked) DogColours(int look)
        {
            var d = DogCoats[Mathf.PosMod(look, DogLooks)];
            return (C(d.Coat), C(d.Under), C(d.Ears), d.Pricked);
        }

        /// <summary>How much a point around a body (0..1, 0.75 underneath) is on its pale underside (a soft edge).</summary>
        static float Belly(float a, float lo = 0.6f, float hi = 0.9f)
        {
            float k = Mathf.Clamp(Mathf.Min(a - lo, hi - a) / 0.05f, 0f, 1f);
            return k * k * (3f - 2f * k);
        }

        /// <summary>A dog, chunky and big headed: the body, the head on its neck (the head node is the neck's base inside
        /// the chest), one leg, the tail, and the collar a tamed one wears (hung on the head node).</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail, Mesh Collar) Dog(int look)
        {
            var d = DogCoats[Mathf.PosMod(look, DogLooks)];
            Color coat = C(d.Coat), under = C(d.Under), earC = C(d.Ears), nose = C("#2f2729"), red = C("#c4473a");
            bool husky = look == DogHusky, patched = d.Patch != null;
            var patch = patched ? C(d.Patch) : coat;
            var rnd = new Random(look * 5 + 11);
            var patches = new List<(float T, float A, float St, float Sa)>();
            if (patched)
                for (int i = 0; i < 5; i++) patches.Add((Rf(rnd, 0.1f, 0.9f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.05f, 0.16f), Rf(rnd, 0.12f, 0.2f), Rf(rnd, 0.08f, 0.13f)));
            const int N = 24, Seg = 24;
            Color BodyCol(int i, int j)
            {
                float t = i / (float)N, a = j / (float)Seg;
                var c = patched ? coat.Lerp(patch, PatchK(patches, t, a)) : coat;
                float k = husky ? Belly(a, 0.52f, 0.98f) : Belly(a);
                if (t < 0.25f) k = Mathf.Max(k, Belly(a, 0.5f, 1f) * (1f - t / 0.25f));                  // a bib on the chest
                return c.Lerp(under, k);
            }
            var bb = new MeshBuilder();
            SweepRows(bb, Smooth(new[] { new[] { 0.03f, -0.27f, 0.125f, 0.14f }, new[] { 0f, -0.14f, 0.165f, 0.18f }, new[] { 0.005f, 0.03f, 0.158f, 0.165f },
                new[] { 0.03f, 0.17f, 0.142f, 0.145f }, new[] { 0.04f, 0.28f, 0.115f, 0.12f } }, N), coat, Seg, 2.3f, BodyCol);

            var hb = new MeshBuilder();
            // the neck, from inside the chest up to the skull (the husky's white throat)
            hb.Sweep(new[] { V(0, -0.05f, 0.08f), V(0, 0.05f, -0.02f), V(0, 0.13f, -0.09f) }, new[] { 0.125f, 0.115f, 0.105f }, new[] { 0.13f, 0.118f, 0.108f }, coat, 14, null, 2.2f, true,
                husky ? (i, j) => coat.Lerp(under, Belly(j / 14f, 0.55f, 0.95f)) : null);
            // a big round skull, the cheeks full, narrowing to the muzzle
            Color SkullCol(int i, int j)
            {
                if (husky) return coat.Lerp(under, Mathf.Max(Belly(j / 18f, 0.5f, 1f), i >= 8 ? 1f : 0f));   // a white face under a grey cap
                if (patched) return i <= 6 && j >= 1 && j <= 6 ? patch : coat;                              // a patch over one eye
                return coat;
            }
            SweepRows(hb, Smooth(new[] { new[] { 0.21f, -0.02f, 0.125f, 0.12f }, new[] { 0.23f, -0.13f, 0.168f, 0.155f }, new[] { 0.22f, -0.24f, 0.16f, 0.14f },
                new[] { 0.19f, -0.32f, 0.11f, 0.092f } }, 10), coat, 18, 2.4f, SkullCol);
            // the muzzle: short and soft, the nose a dark button on its tip
            hb.Sweep(new[] { V(0, 0.172f, -0.29f), V(0, 0.16f, -0.39f), V(0, 0.155f, -0.455f) }, new[] { 0.095f, 0.084f, 0.07f }, new[] { 0.08f, 0.068f, 0.058f }, under, 14, null, 2.3f);
            hb.Ellipsoid(V(0, 0.186f, -0.502f), V(0.037f, 0.028f, 0.026f), nose, 6, 10);
            Eyes(hb, 0.086f, 0.262f, -0.318f, 0.036f);
            if (look == 1)
                foreach (float sx in Sides) hb.Sphere(V(sx * 0.078f, 0.322f, -0.305f), 0.021f, under, 5, 8);   // tan brows
            foreach (float sx in Sides)
            {
                if (!d.Pricked)
                {
                    // ears hanging down beside the cheeks
                    using (hb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * -72f)), V(sx * 0.13f, 0.33f, -0.12f))))
                        hb.Ellipsoid(V(sx * 0.09f, 0, 0), V(0.115f, 0.032f, 0.078f), earC, 6, 10);
                }
                else
                {
                    // pricked ears, pink inside
                    hb.Sweep(new[] { V(sx * 0.095f, 0.32f, -0.1f), V(sx * 0.115f, 0.42f, -0.105f), V(sx * 0.125f, 0.5f, -0.11f) }, new[] { 0.062f, 0.045f, 0f }, new[] { 0.032f, 0.024f, 0f }, earC, 8);
                    hb.Sweep(new[] { V(sx * 0.098f, 0.345f, -0.128f), V(sx * 0.114f, 0.415f, -0.128f), V(sx * 0.12f, 0.465f, -0.128f) }, new[] { 0.036f, 0.026f, 0f }, new[] { 0.012f, 0.01f, 0f }, Pink, 6);
                }
            }

            // the collar: round the neck, at right angles to it; a gold tag hangs in front
            var cb = new MeshBuilder();
            Vector3 cc = V(0, 0.055f, -0.025f), cn = V(0, 0.82f, -0.57f).Normalized(), cu = Vector3.Right, cv = cn.Cross(cu);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 16; i++) ring.Add(cc + (cu * Mathf.Cos(Mathf.Tau * i / 16f) + cv * Mathf.Sin(Mathf.Tau * i / 16f)) * 0.124f);
            cb.Tube(ring, 0.021f, red, 6, false);
            cb.Sphere(cc + cv * 0.142f + V(0, -0.012f, 0), 0.027f, Palette.Gold, 5, 8);

            var lb = new MeshBuilder();
            lb.Lathe(Vector3.Zero, Prof(0, 0.08f, 0.055f, 0.064f, 0.073f, 0, 0.066f, -0.09f, 0.055f, -0.17f, 0.053f, -0.24f), coat, 10);
            lb.Ellipsoid(V(0, -0.262f, -0.02f), V(0.065f, 0.04f, 0.082f), under, 6, 10);                    // the paw

            var tb = new MeshBuilder();
            if (d.Tail == DogTail.Curl)
            {
                // bushy, curled up over the back
                var w = new[] { 0.045f, 0.06f, 0.066f, 0.056f, 0.03f };
                tb.Sweep(new[] { V(0, -0.02f, -0.05f), V(0, 0.06f, 0.07f), V(0, 0.18f, 0.1f), V(0, 0.26f, 0.02f), V(0, 0.22f, -0.07f) }, w, w, coat, 10, null, 2f, true, (i, j) => i >= 3 ? under : coat);
            }
            else
            {
                bool plume = d.Tail == DogTail.Plume;
                var w = plume ? new[] { 0.038f, 0.052f, 0.05f, 0.03f } : new[] { 0.032f, 0.03f, 0.025f, 0.017f };
                tb.Sweep(new[] { V(0, -0.02f, -0.05f), V(0, 0.04f, 0.07f), V(0, 0.13f, 0.14f), V(0, 0.23f, 0.16f) }, w, w, coat, 8, null, 2f, true, plume ? (i, j) => i >= 2 ? under : coat : null);
            }
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh(), cb.ToMesh());
        }

        // ---------------------------------------------------------------- chicken

        public static (Mesh Body, Mesh Head, Mesh Leg) Chicken(Color f)
        {
            var bb = new MeshBuilder();
            bb.Sweep(new[] { V(0, 0, -0.08f), V(0, -0.01f, 0.02f), V(0, 0.04f, 0.13f) }, new[] { 0.12f, 0.15f, 0.09f }, new[] { 0.13f, 0.145f, 0.09f }, f, 12);
            foreach (float sx in Sides) bb.Ellipsoid(V(sx * 0.135f, 0.01f, 0.03f), V(0.035f, 0.085f, 0.13f), f.Darkened(0.08f), 6, 8);   // wings
            for (int i = 0; i < 3; i++)   // the tail: three feathers fanned up
            {
                float x = (i - 1) * 0.05f;
                bb.Sweep(new[] { V(x * 0.5f, 0.06f, 0.15f), V(x, 0.17f, 0.22f), V(x * 1.3f, 0.27f - Mathf.Abs(i - 1) * 0.04f, 0.26f) }, new[] { 0.04f, 0.045f, 0f }, new[] { 0.022f, 0.022f, 0f },
                    i == 1 ? f.Darkened(0.12f) : f.Darkened(0.04f), 8);
            }
            var hb = new MeshBuilder();
            hb.Sweep(new[] { V(0, -0.07f, 0.07f), V(0, 0, 0.01f), V(0, 0.06f, -0.02f) }, new[] { 0.085f, 0.07f, 0.085f }, new[] { 0.085f, 0.07f, 0.085f }, f, 10);   // neck and head in one
            hb.Cylinder(V(0, 0.06f, -0.09f), V(0, 0.045f, -0.18f), 0.036f, 0f, Orange, 8);
            for (int i = 0; i < 3; i++) hb.Ellipsoid(V(0, 0.15f + (i == 1 ? 0.02f : 0f), -0.055f + i * 0.04f), V(0.018f, 0.036f, 0.03f), Red, 5, 8);
            hb.Ellipsoid(V(0, -0.005f, -0.09f), V(0.016f, 0.036f, 0.016f), Red, 5, 6);
            foreach (float sx in Sides)
            {
                hb.Sphere(V(sx * 0.076f, 0.085f, -0.055f), 0.019f, Palette.Ink, 5, 6);
                hb.Sphere(V(sx * 0.086f, 0.094f, -0.064f), 0.007f, Palette.White, 3, 4);
            }
            var lb = new MeshBuilder();
            lb.Cylinder(Vector3.Zero, V(0, -0.13f, 0), 0.015f, 0.012f, Orange, 6);
            for (int k = -1; k <= 1; k++) lb.Cylinder(V(0, -0.13f, 0), V(k * 0.035f, -0.139f, -0.06f), 0.011f, 0.005f, Orange, 5);
            lb.Cylinder(V(0, -0.13f, 0), V(0, -0.139f, 0.03f), 0.01f, 0.005f, Orange, 5);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh());
        }

        // ---------------------------------------------------------------- duck

        /// <summary>look: 0 mallard drake, 1 brown hen, 2 white duck, 3 duckling.</summary>
        public static (Mesh Body, Mesh Head) Duck(int look)
        {
            var bodyC = look switch { 0 => C("#b9b3a6"), 1 => C("#a77a52"), 2 => Palette.White, _ => C("#f6d743") };
            var headC = look switch { 0 => C("#2f7d4a"), 1 => C("#8a6040"), 2 => Palette.White, _ => C("#f6d743") };
            var breast = C("#8a4a3a");
            var bb = new MeshBuilder();
            // a boat of a body, the tail swept up to a point; the drake's breast chestnut
            bb.Sweep(new[] { V(0, 0.05f, -0.14f), V(0, 0.04f, 0), V(0, 0.06f, 0.14f), V(0, 0.13f, 0.25f), V(0, 0.19f, 0.31f) }, new[] { 0.11f, 0.15f, 0.125f, 0.06f, 0f },
                new[] { 0.1f, 0.11f, 0.09f, 0.04f, 0f }, bodyC, 14, null, 2.2f, true, look == 0 ? (i, j) => i == 0 ? breast : bodyC : null);
            foreach (float sx in Sides) bb.Ellipsoid(V(sx * 0.125f, 0.085f, 0.04f), V(0.035f, 0.06f, 0.15f), look == 0 ? C("#7a6a5a") : bodyC.Darkened(0.1f), 6, 8);
            var hb = new MeshBuilder();
            // neck and head in one (the drake's white collar)
            hb.Sweep(new[] { V(0, -0.1f, 0.04f), V(0, -0.02f, 0.01f), V(0, 0.05f, 0) }, new[] { 0.065f, 0.052f, 0.082f }, new[] { 0.065f, 0.052f, 0.082f }, headC, 10, null, 2f, true,
                look == 0 ? (i, j) => i == 1 ? Palette.White : headC : null);
            hb.Sweep(new[] { V(0, 0.035f, -0.06f), V(0, 0.03f, -0.13f), V(0, 0.028f, -0.16f) }, new[] { 0.036f, 0.042f, 0.036f }, new[] { 0.02f, 0.014f, 0.012f }, Orange, 8, null, 2.4f);   // a flat bill
            foreach (float sx in Sides)
            {
                hb.Sphere(V(sx * 0.07f, 0.075f, -0.035f), 0.017f, Palette.Ink, 5, 6);
                hb.Sphere(V(sx * 0.078f, 0.083f, -0.043f), 0.006f, Palette.White, 3, 4);
            }
            return (bb.ToMesh(), hb.ToMesh());
        }
    }
}
