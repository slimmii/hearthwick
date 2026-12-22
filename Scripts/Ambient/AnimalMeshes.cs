// The meshes of the farm animals, the mountain goat, the polar bear, the dolphin and the dogs: rounded bodies with the hips,
// shoulders and hollows of the real ones, dressed in fur, fleece and feathers (AnimalMeshes.Coat.cs has the hide they are
// built on and what grows on it). Each animal is a few parts (body, head, leg, tail) in the local space of the node the game
// hangs them on and animates (Animals.cs). Sketched in Blender first: tools/blender_sketch/animals.py has their
// proportions, animallook.py how they look close by.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Ambient
{
    public static partial class AnimalMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static readonly Color Pink = C("#f3b2b2"), Dark = C("#3a3236"), Orange = C("#f2a23a"), Red = C("#e0453a"), Strapping = C("#7a4a2e");

        static readonly float[] Sides = { -1f, 1f };
        static Vector2[] Prof(params float[] ry) { var p = new Vector2[ry.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(ry[i * 2], ry[i * 2 + 1]); return p; }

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

        /// <summary>The hair of a patch lying over its edge, so it is not the grid's corners one sees there.</summary>
        static void PatchEdge(MeshBuilder b, Hide h, List<(float T, float A, float St, float Sa)> patches, Color c, int n, float len, float w)
        {
            if (!Rich) return;
            foreach (var (pt, pa, st, sa) in patches)
                for (int k = 0; k < n; k++)
                {
                    float q = Mathf.Tau * k / n, r = 0.8f + 0.1f * Hs(k, (int)(pt * 99f)), t = pt + Mathf.Cos(q) * st * r, a = pa + Mathf.Sin(q) * sa * r;
                    if (t is < 0f or > 1f || a - Mathf.Floor(a) is > 0.6f and < 0.9f) continue;
                    var (p, o, al) = h.On(t, a);
                    var (p1, _, _) = h.On(t + Mathf.Cos(q) * 0.05f, a + Mathf.Sin(q) * 0.05f);
                    Lock(b, p + o * 0.004f, o, ((p1 - p).Normalized() + al * 0.9f).Normalized(), len * (1f + 0.5f * Hs(k, 3)), w, 0.004f, c, c, 0f, 0f, false, 0.95f);
                }
        }

        /// <summary>A soft edged step.</summary>
        static float Step01(float v) { v = C01(v); return v * v * (3f - 2f * v); }

        /// <summary>The mouth's line round the end of a muzzle: from one corner under the lip to the other, its corners up.</summary>
        static void Mouth(MeshBuilder b, Hide h, float t, float back, float a0, float a1, float r, Color c, float lift = 0.001f)
        {
            int n = Rich ? 13 : 7;
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float q = i / (n - 1f), side = Mathf.Abs(q - 0.5f) * 2f;
                var (p, nn, _) = h.On(t - back * side * side, Mathf.Lerp(a0, a1, q));
                pts[i] = p + nn * lift;
            }
            Line(b, pts, r, c);
        }

        /// <summary>A nostril on a hide: a dark comma in a paler rim.</summary>
        static void Nostril(MeshBuilder b, Hide h, float t, float a, float sx, float r, Color rim, Color dark)
        {
            var (p, n, _) = h.On(t, a);
            Vector3 u = n.Cross(V(sx * 0.75f, 1f, 0f)).Normalized(), v = u.Cross(n).Normalized();
            using (b.Of(Finish.Wet))
                foreach (var (rr, lift, c) in new[] { (r * 1.35f, r * 0.12f, rim), (r, r * 0.26f, dark) })
                {
                    const int seg = 12;
                    var g = new Vector3[3, seg];
                    for (int i = 0; i < 3; i++)
                        for (int j = 0; j < seg; j++)
                        {
                            float k = i == 0 ? 0f : i == 1 ? 0.6f : 1f, a1 = Mathf.Tau * j / seg;
                            g[i, j] = p + (u * (Mathf.Cos(a1) * 0.62f) + v * (Mathf.Sin(a1) * (1f + 0.25f * Mathf.Cos(a1)))) * (rr * k) + n * (lift * (1f - 0.9f * k * k));
                        }
                    b.Grid(g, c, true, null, (i, j) => p - n * r);
                }
        }

        // ---------------------------------------------------------------- cow

        /// <summary>look: 0 white with black patches, 1 white with brown patches (a leather collar with a bell), 2 a highland cow:
        /// ginger and shaggy all over, its fringe over its eyes, wide horns, a red collar.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) Cow(int look)
        {
            bool shaggy = look == 2;
            Color coat = shaggy ? C("#c46f2f") : Palette.White, spot = look == 0 ? Dark : look == 1 ? C("#8a5a3b") : C("#e6a45c");
            Color horn = C("#ead9a8"), hoof = C("#4a3d3a"), muzzle = shaggy ? C("#d99a86") : C("#eeb0ab"), tuft = shaggy ? coat : spot;
            var rnd = new Random(look * 7 + 3);
            // patches: along the body 0..1, around it 0..1, size along, size around
            var patches = new List<(float T, float A, float St, float Sa)>();
            for (int i = 0; i < 6; i++) patches.Add((Rf(rnd, 0.08f, 0.92f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.07f, 0.13f), Rf(rnd, 0.1f, 0.19f), Rf(rnd, 0.07f, 0.12f)));
            patches.Add((0.42f, 0.25f, 0.16f, 0.08f));
            Color Pat(float t, float a)
            {
                float k = 0f;
                foreach (var (pt, pa, st, sa) in patches)
                {
                    float u = (t - pt) / st, v = Apart(a, pa) / sa;
                    k = Mathf.Max(k, (1f - u * u - v * v + 0.16f * Mathf.Sin(a * 41f + pt * 9f) * Mathf.Sin(t * 23f + pa * 7f)) * 4.5f);
                }
                var c = (a > 0.64f && a < 0.86f ? coat.Lightened(0.05f) : coat).Lerp(spot, Step01(k) * (shaggy ? 0.35f : 1f));
                return c.Darkened(0.07f * C01((a - 0.58f) * 8f) * C01((0.92f - a) * 8f));
            }

            // the barrel: hip bones with a hollow before them, round shoulders, a deep brisket
            var bb = Beast();
            var hide = new Hide(34, 2.5f, (t, a) => 0.055f * Hump((t - 0.86f) / 0.07f, Pair(a, 0.13f) / 0.05f) + 0.05f * Hump((t - 0.16f) / 0.1f, Pair(a, 0.06f) / 0.09f) - 0.05f * Hump((t - 0.68f) / 0.07f, Pair(a, 0.08f) / 0.06f),
                new[] { 0.03f, -0.44f, 0.31f, 0.33f }, new[] { 0f, -0.26f, 0.38f, 0.4f }, new[] { -0.04f, 0f, 0.41f, 0.425f }, new[] { -0.04f, 0.24f, 0.415f, 0.425f }, new[] { 0.01f, 0.46f, 0.33f, 0.34f });
            hide.Build(bb, Pat, shaggy ? 24 : 44);
            bb.Sweep(new[] { V(0, -0.18f, -0.6f), V(0, -0.36f, -0.52f), V(0, -0.44f, -0.34f), V(0, -0.42f, -0.1f) }, new[] { 0.05f, 0.07f, 0.07f, 0.02f }, new[] { 0.06f, 0.07f, 0.06f, 0.02f }, coat, 10);
            if (shaggy)
            {
                Fur(bb, hide, 0f, 1.1f, 0f, 0.5f, 9, 13, 0.27f, 0.058f, Pat, 1, 0.1f, 0.55f);
                Fur(bb, hide, 0f, 1.06f, -0.13f, 0f, 10, 4, 0.33f, 0.054f, Pat, 2, 0.02f, 0.85f, closed: true);
                Fur(bb, hide, 0f, 1.06f, 0.5f, 0.63f, 10, 4, 0.33f, 0.054f, Pat, 3, 0.02f, 0.85f, closed: true);
                Fur(bb, hide, -0.1f, 0.03f, 0.55f, 0.95f, 3, 8, 0.26f, 0.052f, Pat, 4, 0.05f, 0.95f);
            }
            else
            {
                Fur(bb, hide, -0.08f, 0.1f, 0.6f, 0.9f, 4, 8, 0.16f, 0.036f, coat.Darkened(0.03f), 1, 0.12f, 0.9f);
                Fur(bb, hide, 0.3f, 0.6f, 0.7f, 0.8f, 4, 3, 0.11f, 0.03f, coat.Darkened(0.05f), 4, 0.2f, 0.3f);
                PatchEdge(bb, hide, patches, spot, 16, 0.1f, 0.032f);
                using (bb.Of(Finish.Skin))
                {
                    bb.Ellipsoid(V(0, -0.42f, 0.3f), V(0.15f, 0.1f, 0.16f), muzzle, 7, 14);                              // the udder and its teats
                    foreach (float sx in Sides)
                        foreach (float z in new[] { 0.24f, 0.35f })
                            bb.Lathe(V(sx * 0.065f, -0.47f, z), Prof(0.024f, 0f, 0.026f, -0.03f, 0.018f, -0.055f, 0f, -0.062f), muzzle.Darkened(0.1f), 8);
                }
            }

            var hb = Beast();
            hb.Finishes = new() { (muzzle, Finish.Skin) };
            // the neck, from inside the chest up to the poll
            var neck = new Hide(8, 2.2f, null, new[] { -0.04f, 0.1f, 0.25f, 0.28f }, new[] { 0.06f, -0.12f, 0.22f, 0.24f }, new[] { 0.16f, -0.3f, 0.19f, 0.2f });
            neck.Build(hb, coat, 18);
            if (shaggy) Fur(hb, neck, 1f, 0f, -0.25f, 0.75f, 4, 15, 0.24f, 0.052f, coat, 7, 0.06f, 0.8f, true);
            // the head: a broad forehead, round cheeks, a wide soft muzzle
            var skull = new Hide(16, 2.5f, (t, a) => (a is > 0.1f and < 0.4f ? 0.05f * Hump((t - 0.2f) / 0.16f) : 0f) + 0.06f * Hump((t - 0.9f) / 0.1f, Pair(a, 0f) / 0.09f),
                new[] { 0.2f, -0.26f, 0.2f, 0.19f }, new[] { 0.2f, -0.4f, 0.225f, 0.21f }, new[] { 0.15f, -0.56f, 0.185f, 0.16f }, new[] { 0.11f, -0.68f, 0.175f, 0.13f }, new[] { 0.1f, -0.745f, 0.165f, 0.118f });
            Color Mask(float a) => coat.Lerp(shaggy ? coat : spot, Step01((0.17f - Pair(a, 0f)) * 18f));
            skull.Build(hb, (t, a) => Mask(a).Lerp(coat, Step01((t - 0.5f) * 12f)).Lerp(muzzle, Step01((t - 0.66f - (a is > 0.1f and < 0.4f ? 0.06f : 0f)) * 12f)), 28);
            Mouth(hb, skull, 1.03f, 0.2f, 1.02f, 0.48f, 0.0065f, muzzle.Darkened(0.42f));
            foreach (float sx in Sides)
            {
                Nostril(hb, skull, 1.055f, 0.25f - sx * 0.115f, sx, 0.027f, muzzle.Darkened(0.12f), muzzle.Darkened(0.62f));
                Eye(hb, V(sx * 0.208f, 0.235f, -0.45f), V(sx, 0.12f, -0.55f), 0.058f, C("#6b4226"), shaggy ? coat.Darkened(0.2f) : Mask(0f).Darkened(0.12f));
                Horn(hb, shaggy ? new[] { V(sx * 0.12f, 0.36f, -0.3f), V(sx * 0.3f, 0.38f, -0.31f), V(sx * 0.46f, 0.42f, -0.36f), V(sx * 0.55f, 0.56f, -0.4f), V(sx * 0.56f, 0.68f, -0.38f) }
                    : new[] { V(sx * 0.12f, 0.35f, -0.3f), V(sx * 0.23f, 0.4f, -0.31f), V(sx * 0.28f, 0.48f, -0.35f), V(sx * 0.25f, 0.57f, -0.38f) }, shaggy ? 0.05f : 0.046f, horn, Dark, shaggy ? 6 : 5, 10);
                Ear(hb, V(sx * 0.2f, shaggy ? 0.27f : 0.3f, -0.26f), V(sx, -0.22f, 0.05f), V(0, 1, 0.15f), 0.25f, 0.075f, tuft, Pink, 0.5f, 0.15f, shaggy ? coat.Lightened(0.2f) : Palette.White);
                if (shaggy)
                    for (int k = 0; k < 4; k++) Lock(hb, V(sx * (0.24f + 0.05f * k), 0.24f - 0.012f * k, -0.26f), Vector3.Forward, V(sx * 0.35f, -1, 0).Normalized(), 0.17f, 0.035f, 0.02f, coat, null, 0.05f);
            }
            // the forelock (a highland cow's hangs over its eyes), and the hair on its cheeks
            if (shaggy)
            {
                Fur(hb, skull, 0.01f, 0.26f, 0.09f, 0.41f, 4, 9, 0.36f, 0.04f, (_, a) => Tone(coat, 0.05f), 11, -0.12f, 0.05f, th: 0.35f, closed: true);
                Fur(hb, skull, 0.1f, 0.6f, 0.42f, 0.62f, 4, 4, 0.15f, 0.034f, coat, 12, 0.1f, 0.6f);
                Fur(hb, skull, 0.1f, 0.6f, -0.12f, 0.08f, 4, 4, 0.15f, 0.034f, coat, 13, 0.1f, 0.6f);
            }
            else Fur(hb, skull, 0f, 0.16f, 0.15f, 0.35f, 3, 7, 0.17f, 0.032f, tuft, 11, 0.02f, 0f, th: 0.45f);
            Strap(hb, V(0, 0.05f, -0.09f), V(0, 0.45f, -1f).Normalized(), Vector3.Right, V(0, -1f, -0.45f).Normalized(), 0.245f, shaggy ? C("#a8322c") : Strapping, 0.022f, 0.085f);

            var lb = Beast();
            lb.Lathe(Vector3.Zero, Prof(0f, 0.19f, 0.1f, 0.17f, 0.155f, 0.06f, 0.158f, -0.08f, 0.13f, -0.24f, 0.1f, -0.33f, 0.108f, -0.385f, 0.112f, -0.42f, 0.098f, -0.46f, 0.082f, -0.52f, 0.082f, -0.58f, 0.104f, -0.635f, 0.1f, -0.665f), coat, 14, 1.15f);
            Hoof(lb, -0.65f, -0.76f, 0.115f, hoof, -0.012f);
            Cuff(lb, -0.625f, 0.098f, 0.108f, 9, shaggy ? 0.1f : 0.075f, 0.034f, coat.Darkened(0.04f), 1, 0.3f);
            if (shaggy) for (int r = 0; r < 4; r++) Cuff(lb, -0.13f * r, 0.15f - 0.02f * r, 0.16f - 0.02f * r, 9, 0.21f, 0.05f, coat, 2 + r, 0.12f);

            var tb = Beast();
            tb.Sweep(new[] { V(0, 0.02f, -0.08f), V(0, -0.02f, 0.05f), V(0, -0.3f, 0.1f), V(0, -0.56f, 0.1f) }, new[] { 0.038f, 0.034f, 0.024f, 0.02f }, new[] { 0.038f, 0.034f, 0.024f, 0.02f }, coat, 8);
            Brush(tb, V(0, -0.5f, 0.1f), Vector3.Down, 0.02f, 0.24f, 0.03f, 3, 6, tuft, 5);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- sheep

        /// <summary>The sheep's looks: 0 a white ewe with a dark face, 1 one with a pale face and a bell, 2 a ram with curled
        /// horns, 3 a brown one.</summary>
        public const int SheepLooks = 4;

        /// <summary>A fleece: an ellipsoid of curls, each a dome pressed against its neighbours, dark in the creases between them.</summary>
        static void Fleece(MeshBuilder b, Vector3 at, Vector3 radii, int curls, float puff, Color c, int lat, int lon, int seed, Func<Vector3, float> thin = null)
        {
            var dirs = new Vector3[curls];
            for (int i = 0; i < curls; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / curls, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * 2.39996f + (Hs(i, seed) - 0.5f) * 0.5f;
                dirs[i] = V(Mathf.Cos(a) * r, y + (Hs(i, seed + 1) - 0.5f) * 0.1f, Mathf.Sin(a) * r).Normalized();
            }
            float R = 2.1f / Mathf.Sqrt(curls);     // about how far a curl reaches (radians)
            if (!Rich) { lat = lat * 2 / 3; lon = lon * 2 / 3; }
            var g = new Vector3[lat + 1, lon]; var col = new Color[lat + 1, lon];
            for (int i = 0; i <= lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    float th = Mathf.Pi * i / lat, ph = Mathf.Tau * (j + 0.5f * (i % 2)) / lon;
                    var d = V(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    float d1 = 9f, d2 = 9f; int n1 = 0;
                    for (int q = 0; q < curls; q++) { float dd = d.DistanceSquaredTo(dirs[q]); if (dd < d1) { d2 = d1; d1 = dd; n1 = q; } else if (dd < d2) d2 = dd; }
                    d1 = Mathf.Sqrt(d1); d2 = Mathf.Sqrt(d2);
                    float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - d1 * d1 / (R * R * 1.15f))), size = 0.75f + 0.5f * Hs(n1, seed + 2), k = thin?.Invoke(d) ?? 1f;
                    g[i, j] = at + V(d.X * radii.X, d.Y * radii.Y, d.Z * radii.Z) + d * (puff * size * k * (dome - 0.35f));
                    float crease = C01(1f - (d2 - d1) / (R * 0.55f));
                    col[i, j] = Tone(c, (Hs(n1, seed + 3) - 0.5f) * 0.06f).Darkened(0.17f * crease * crease * k + 0.07f * C01(-d.Y));
                }
            b.Grid(g, c, true, (i, j) => col[i, j], (i, j) => at);
        }

        /// <summary>One curl lying on the fleece: a little snail of wool.</summary>
        static void Curl(MeshBuilder b, Vector3 p, Vector3 n, float r, Color c, float turn, float hand)
        {
            Vector3 s = (Mathf.Abs(n.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(n).Normalized(), u = n.Cross(s);
            const int m = 13;
            var pts = new Vector3[m]; var w = new float[m]; var up = new Vector3[m];
            for (int i = 0; i < m; i++)
            {
                float t = i / (m - 1f), a = turn + hand * t * Mathf.Tau * 1.6f, rr = r * (1f - 0.84f * t);
                pts[i] = p + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * rr + n * (r * 0.3f * t);
                w[i] = r * 0.26f * Mathf.Sin(Mathf.Pi * (0.08f + 0.8f * t)); up[i] = n;
            }
            b.Sweep(pts, w, w, c, 6, up, roundCaps: false);
        }

        public static (Mesh Body, Mesh Head, Mesh Leg) Sheep(int look = 0)
        {
            bool ram = look == 2, brown = look == 3;
            Color wool = brown ? C("#8d6a4f") : ram ? C("#efe6d2") : C("#f6f2e6"), face = look == 1 ? C("#e9dcc6") : brown ? C("#4b382e") : C("#4a3f42"), nose = look == 1 ? C("#c78d86") : C("#2f2729"), hoof = C("#372e2f");
            var bb = Beast();
            Fleece(bb, V(0, 0.01f, 0f), V(0.345f, 0.315f, 0.5f), 92, 0.1f, wool, 32, 46, look * 5 + 1);
            bb.Ellipsoid(V(0, 0.05f, 0.56f), V(0.075f, 0.1f, 0.07f), wool, 7, 10);                                       // tail
            Brush(bb, V(0, 0.02f, 0.58f), V(0, -1f, 0.25f), 0.035f, 0.12f, 0.035f, 2, 6, wool, 9, 0.1f);
            if (Rich)                                                                                                     // some of its curls, wound up
                for (int i = 0; i < 16; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, a = Rf0(i, 1) * 1.5f - 0.35f, z = -0.36f + 0.74f * (i / 15f);
                    var n = V(sx * Mathf.Cos(a), Mathf.Sin(a), z * 0.7f).Normalized();
                    float k = Mathf.Sqrt(Mathf.Max(0.1f, 1f - z * z / 0.25f));
                    Curl(bb, V(sx * Mathf.Cos(a) * 0.385f * k, 0.01f + Mathf.Sin(a) * 0.355f * k, z), n, 0.05f + 0.014f * Hs(i, 7), Tone(wool, 0.04f), Hs(i, 3) * 6f, sx);
                }

            var hb = Beast();
            Fleece(hb, V(0, -0.02f, 0.12f), V(0.17f, 0.18f, 0.17f), 40, 0.055f, wool, 16, 24, 31);                         // the woolly neck, into the body
            // a long gentle face, broad between the eyes, a soft bent nose
            var skull = new Hide(12, 2.3f, (t, a) => 0.05f * Hump((t - 0.45f) / 0.2f, Apart(a, 0.25f) / 0.12f) + 0.05f * Hump((t - 0.95f) / 0.1f),
                new[] { 0.03f, 0.02f, 0.14f, 0.15f }, new[] { 0.01f, -0.09f, 0.142f, 0.14f }, new[] { -0.03f, -0.2f, 0.108f, 0.1f }, new[] { -0.06f, -0.285f, 0.082f, 0.07f });
            skull.Build(hb, (t, a) => face.Lerp(look == 1 ? face.Lightened(0.3f) : face.Lightened(0.1f), Step01((t - 0.7f) * 5f)), 20);
            using (hb.Of(Finish.Wet)) hb.Ellipsoid(V(0, -0.035f, -0.33f), V(0.04f, 0.024f, 0.016f), nose, 6, 10);
            Line(hb, new[] { V(0, -0.055f, -0.338f), V(0, -0.082f, -0.33f) }, 0.004f, nose);
            Mouth(hb, skull, 1.02f, 0.3f, 0.98f, 0.52f, 0.0042f, look == 1 ? nose.Darkened(0.35f) : nose);
            // the cap: a fleece of its own with curls on the brow
            Fleece(hb, V(0, 0.14f, 0.01f), V(0.145f, 0.1f, 0.135f), 34, 0.05f, wool, 14, 22, 17);
            if (Rich) for (int i = 0; i < 5; i++) Curl(hb, V((i - 2) * 0.052f, 0.165f - 0.012f * Mathf.Abs(i - 2), -0.135f + 0.01f * Mathf.Abs(i - 2)), V((i - 2) * 0.3f, 0.45f, -1f).Normalized(), 0.036f, Tone(wool, 0.05f), i * 1.3f, i % 2 == 0 ? 1f : -1f);
            foreach (float sx in Sides)
            {
                Ear(hb, V(sx * 0.13f, 0.07f, -0.05f), V(sx, -0.42f, -0.05f), V(0, 1, 0.1f), 0.2f, 0.056f, face, look == 1 ? Pink : C("#b98482"), 0.45f, 0.25f);
                Eye(hb, V(sx * 0.122f, 0.048f, -0.14f), V(sx, 0.1f, -0.7f), 0.041f, C("#c98a35"), face.Darkened(look == 1 ? 0.14f : 0.3f), 1.1f, true, 0.05f);
                if (!ram) continue;
                // the ram's horns: a whole turn round the ear, ringed all along
                var path = new Vector3[11];
                for (int i = 0; i < path.Length; i++) { float t = i / 10f, a = Mathf.Lerp(1.9f, 1.9f + 6.6f, t), r = Mathf.Lerp(0.135f, 0.07f, t); path[i] = V(sx * (0.09f + 0.15f * t), 0.055f + Mathf.Sin(a) * r, 0.045f - Mathf.Cos(a) * r); }
                Horn(hb, path, 0.056f, C("#c9b083"), C("#6b5540"), 13, 9, 0.34f, 34);
            }
            if (look == 1) Strap(hb, V(0, -0.01f, 0.03f), V(0, 0.3f, -1f).Normalized(), Vector3.Right, V(0, -1f, -0.3f).Normalized(), 0.213f, C("#a8322c"), 0.016f, 0.065f);

            var lb = Beast();
            lb.Lathe(Vector3.Zero, Prof(0, 0.1f, 0.065f, 0.08f, 0.082f, 0, 0.07f, -0.14f, 0.052f, -0.2f, 0.057f, -0.235f, 0.046f, -0.29f, 0.046f, -0.33f, 0.058f, -0.36f, 0.055f, -0.375f), face, 11);
            Fleece(lb, V(0, -0.045f, 0f), V(0.082f, 0.095f, 0.088f), 24, 0.035f, wool, 11, 16, 23);
            Hoof(lb, -0.365f, -0.44f, 0.062f, hoof, -0.006f);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh());
        }
        static float Rf0(int i, int s) => Hs(i, s);

        // ---------------------------------------------------------------- mountain goat

        /// <summary>The goat's body rides this high (the head hangs on a neck pivot inside the chest at +(0, 0.1, -0.33), the
        /// tail at +(0, 0.13, 0.42), the legs at GoatHips).</summary>
        public const float GoatBodyY = 0.62f;
        public static readonly Vector3[] GoatHips = { new(-0.15f, -0.14f, -0.27f), new(0.15f, -0.14f, -0.27f), new(-0.15f, -0.14f, 0.27f), new(0.15f, -0.14f, 0.27f) };

        /// <summary>The mountain goat: white and shaggy, a hump over the shoulders, a long beard, ringed horns swept back,
        /// amber eyes with a slit, cloven hooves. A kid is the same goat (drawn smaller) with buds for horns, no beard and a
        /// short woolly coat.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) Goat(bool kid)
        {
            Color coat = C("#efe7d6"), under = coat.Darkened(0.13f), horn = C("#5a4a40"), hoof = C("#4a3d3a"), nose = C("#4a3a3a");
            float shag = kid ? 0.6f : 1f;
            var bb = Beast();
            var hide = new Hide(26, 2.3f, null, new[] { 0.02f, -0.4f, 0.2f, 0.25f }, new[] { 0.08f, -0.25f, 0.26f, 0.34f }, new[] { 0.03f, 0f, 0.26f, 0.3f }, new[] { 0f, 0.24f, 0.24f, 0.27f }, new[] { 0.03f, 0.42f, 0.17f, 0.19f });
            hide.Build(bb, (t, a) => a is > 0.55f and < 0.95f ? under : coat.Darkened(0.05f), 22);
            Fur(bb, hide, -0.02f, 1.08f, 0f, 0.5f, 9, 12, 0.2f * shag, 0.044f, coat, 1, 0.1f, 0.5f);
            Color Hem(float t, float a) => Hs((int)(t * 50f), 3) > 0.3f ? coat : under;
            foreach (var (a0, a1, sd) in new[] { (-0.1f, 0.04f, 3), (0.46f, 0.6f, 4) }) Fur(bb, hide, 0f, 1.04f, a0, a1, 9, 4, 0.27f * shag, 0.044f, Hem, sd, 0f, 0.9f, closed: true);
            Fur(bb, hide, -0.1f, 0.08f, 0.56f, 0.94f, 4, 8, 0.24f * shag, 0.042f, coat, 5, 0.04f, 0.95f);

            var hb = Beast();
            // (the head a little bigger than life, like the other animals')
            using (hb.PushXf(new Transform3D(Basis.Identity.Scaled(Vector3.One * 1.14f), Vector3.Zero)))
            {
                var neck = new Hide(8, 2.2f, null, new[] { -0.07f, 0.1f, 0.17f, 0.2f }, new[] { 0.06f, -0.04f, 0.15f, 0.17f }, new[] { 0.17f, -0.14f, 0.125f, 0.14f });
                neck.Build(hb, under, 16);
                Fur(hb, neck, 1f, 0f, 0f, 1f, 4, 14, 0.2f * shag, 0.038f, coat, 6, 0.06f, 0.8f, true);
                // a long face, broad between the eyes, narrowing to the muzzle
                var skull = new Hide(12, 2.4f, (t, a) => 0.07f * Hump((t - 0.95f) / 0.09f), new[] { 0.24f, -0.1f, 0.13f, 0.125f }, new[] { 0.235f, -0.2f, 0.138f, 0.128f }, new[] { 0.175f, -0.32f, 0.1f, 0.092f }, new[] { 0.135f, -0.41f, 0.082f, 0.07f });
                skull.Build(hb, (t, a) => coat.Lerp(C("#d9b9a6"), Step01((t - 0.75f) * 4f)), 20);
                using (hb.Of(Finish.Wet))
                {
                    hb.Ellipsoid(V(0, 0.158f, -0.468f), V(0.046f, 0.03f, 0.022f), nose, 6, 10);
                    foreach (float sx in Sides) hb.Ellipsoid(V(sx * 0.022f, 0.152f, -0.486f), V(0.012f, 0.008f, 0.008f), Palette.Ink, 4, 6);
                }
                Mouth(hb, skull, 1.03f, 0.28f, 1.0f, 0.5f, 0.0048f, C("#6a4a44"));
                if (!kid)
                    for (int r = 0; r < 3; r++)
                        for (int k = 0; k < 4; k++)
                            Lock(hb, V((k - 1.5f) * 0.022f, 0.085f, -0.4f + 0.03f * r), V(0, 0.1f, -1f).Normalized(), V((k - 1.5f) * 0.12f, -1f, 0.12f).Normalized(), 0.25f - 0.045f * r - 0.02f * Mathf.Abs(k - 1.5f), 0.024f, 0.02f, Tone(coat, -0.04f * r), null, 0.05f);   // the beard
                foreach (float sx in Sides)
                {
                    if (kid) Horn(hb, new[] { V(sx * 0.055f, 0.33f, -0.13f), V(sx * 0.06f, 0.37f, -0.125f), V(sx * 0.066f, 0.41f, -0.11f) }, 0.024f, horn, Dark, 2, 7, 0.1f, 6);
                    else Horn(hb, new[] { V(sx * 0.055f, 0.31f, -0.14f), V(sx * 0.075f, 0.46f, -0.15f), V(sx * 0.11f, 0.6f, -0.06f), V(sx * 0.15f, 0.64f, 0.1f), V(sx * 0.17f, 0.57f, 0.22f) }, 0.047f, horn, Dark, 11, 10, 0.3f, 30);
                    Ear(hb, V(sx * 0.115f, 0.27f, -0.09f), V(sx, -0.25f, 0.1f), V(0, 1, 0.2f), 0.2f, 0.05f, coat, Pink, 0.5f, 0.2f, Palette.White);
                    Eye(hb, V(sx * 0.12f, 0.248f, -0.245f), V(sx, 0.1f, -0.75f), 0.042f, C("#d79a3a"), coat.Darkened(0.16f), 1f, true);
                }
                Fur(hb, skull, 0f, 0.16f, 0.13f, 0.37f, 3, 7, 0.13f, 0.026f, coat, 12, 0.04f, 0f, th: 0.5f);              // the forelock
            }

            var lb = Beast();
            lb.Lathe(Vector3.Zero, Prof(0, 0.12f, 0.085f, 0.1f, 0.11f, 0, 0.1f, -0.1f, 0.066f, -0.19f, 0.055f, -0.24f, 0.064f, -0.275f, 0.05f, -0.33f, 0.052f, -0.36f, 0.064f, -0.395f), coat, 12);
            Hoof(lb, -0.385f, -0.48f, 0.068f, hoof, -0.01f);
            for (int r = 0; r < 3; r++) Cuff(lb, 0.03f - 0.075f * r, 0.105f - 0.012f * r, 0.105f - 0.012f * r, 9, 0.15f * shag, 0.036f, r % 2 == 0 ? coat : under, 1 + r, 0.12f);
            Cuff(lb, -0.355f, 0.053f, 0.053f, 7, 0.05f, 0.024f, coat, 2, 0.25f);

            var tb = Beast();
            for (int k = 0; k < 7; k++)
            {
                float a = (k - 3) * 0.32f;
                Lock(tb, Vector3.Zero, V(Mathf.Sin(a), 0.4f, 0.6f).Normalized(), V(Mathf.Sin(a) * 0.7f, 0.75f, 0.5f).Normalized(), 0.17f, 0.034f, 0.025f, coat, null, 0.2f);
            }
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- polar bear

        /// <summary>The bear's body rides this high (the head hangs on a neck pivot inside the chest at +(0, 0.04, -0.56),
        /// the tail at +(0, 0.1, 0.62), the legs at BearHips: the front pair first).</summary>
        public const float BearBodyY = 0.8f;
        public static readonly Vector3[] BearHips = { new(-0.22f, -0.2f, -0.38f), new(0.22f, -0.2f, -0.38f), new(-0.23f, -0.18f, 0.4f), new(0.23f, -0.18f, 0.4f) };
        /// <summary>How much bigger than life the head is drawn (a cub's more: it is drawn at the cub's size).</summary>
        const float BearHead = 1.12f, BearCubHead = 1.4f;

        /// <summary>The polar bear of the caves: long and heavy, the rump a little higher than the shoulders, a long low neck with
        /// a ruff, a small head with a straight snout under heavy brows, round fringed ears, a black nose; thick legs on broad
        /// paws with dark claws. Cream white in thick locks, warmer and darker underneath. A cub is the same bear (drawn
        /// smaller) with a bigger head for its body, a shorter snout and a fluffier, shorter coat.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) PolarBear(bool cub)
        {
            Color coat = C("#f2ecdc"), under = C("#dccfb4"), nose = C("#262022"), claw = C("#3b3230"), inner = C("#a89a8c");
            float shag = cub ? 0.75f : 1f;
            var bb = Beast();
            // the shoulders and haunches stand out, the back hollows between them, the belly hangs
            var hide = new Hide(30, 2.2f, (t, a) => 0.12f * Hump((t - 0.2f) / 0.12f, Pair(a, 0.03f) / 0.12f) + 0.13f * Hump((t - 0.82f) / 0.13f, Pair(a, 0.02f) / 0.13f) + 0.05f * Hump((t - 0.17f) / 0.09f, Apart(a, 0.25f) / 0.1f) - 0.03f * Hump((t - 0.45f) / 0.12f, Apart(a, 0.25f) / 0.12f),
                new[] { 0f, -0.64f, 0.25f, 0.29f }, new[] { 0.02f, -0.44f, 0.36f, 0.4f }, new[] { 0.03f, -0.12f, 0.38f, 0.41f }, new[] { 0.07f, 0.2f, 0.385f, 0.42f }, new[] { 0.09f, 0.44f, 0.33f, 0.37f }, new[] { 0.07f, 0.62f, 0.17f, 0.2f });
            Color Hair(float t, float a) => coat.Lerp(under, Step01((0.19f - Apart(a, 0.75f)) * 7f));
            hide.Build(bb, Hair, 30);
            Fur(bb, hide, 0f, 1.12f, 0f, 0.5f, 10, 12, 0.22f * shag, 0.06f, Hair, 1, 0.07f, 0.4f, th: 0.24f);
            foreach (var (a0, a1, sd) in new[] { (-0.14f, 0f, 3), (0.5f, 0.64f, 4) }) Fur(bb, hide, 0.02f, 1.05f, a0, a1, 10, 4, 0.24f * shag, 0.055f, Hair, sd, 0.03f, 0.75f, th: 0.26f);
            Fur(bb, hide, -0.12f, 0.08f, 0.55f, 0.95f, 4, 9, 0.23f * shag, 0.055f, coat, 5, 0.08f, 0.95f, th: 0.28f);
            Fur(bb, hide, 0.25f, 0.8f, 0.68f, 0.82f, 7, 4, 0.18f * shag, 0.05f, under, 6, 0.12f, 0.2f, th: 0.28f);

            var hb = Beast();
            using (hb.PushXf(new Transform3D(Basis.Identity.Scaled(Vector3.One * (cub ? BearCubHead : BearHead)), Vector3.Zero)))
            {
                // the long neck, low out of the chest, its ruff
                var neck = new Hide(10, 2.2f, null, new[] { -0.04f, 0.16f, 0.25f, 0.28f }, new[] { 0.04f, -0.06f, 0.21f, 0.23f }, new[] { 0.1f, -0.24f, 0.17f, 0.18f });
                neck.Build(hb, (t, a) => Hair(t, a), 18);
                Fur(hb, neck, 0.95f, 0f, 0f, 1f, 4, 14, 0.18f * shag, 0.046f, Hair, 7, 0.1f, 0.45f, true, 0.3f);
                // the skull: flat on top, heavy brows, narrowing straight to the snout (a cub's shorter and rounder)
                float snout = cub ? 0.82f : 1f, z = -0.44f - 0.17f * snout;
                var skull = new Hide(16, 2.4f, (t, a) => 0.05f * Hump((t - 0.52f) / 0.08f, Pair(a, 0.15f) / 0.05f) + 0.05f * Hump((t - 0.96f) / 0.09f, Pair(a, 0f) / 0.12f),
                    new[] { 0.13f, -0.22f, 0.165f, 0.16f }, new[] { 0.15f, -0.34f, 0.18f, 0.165f }, new[] { 0.13f, -0.44f, 0.14f, 0.13f }, new[] { 0.1f, -0.44f - 0.1f * snout, 0.102f, 0.092f }, new[] { 0.09f, z, 0.078f, 0.07f });
                skull.Build(hb, (t, a) => coat.Lerp(under, 0.6f * Step01((t - 0.8f) * 5f) * Step01((0.2f - Apart(a, 0.75f)) * 9f)).Darkened(0.05f * Step01((t - 0.86f) * 8f)), 24);
                using (hb.Of(Finish.Wet))
                {
                    hb.Ellipsoid(V(0, 0.122f, z - 0.045f), V(0.048f, 0.036f, 0.03f), nose, 8, 12);                              // the nose
                    foreach (float sx in Sides) hb.Ellipsoid(V(sx * 0.021f, 0.116f, z - 0.071f), V(0.011f, 0.009f, 0.007f), nose.Darkened(0.5f), 4, 6);
                }
                Line(hb, new[] { V(0, 0.09f, z - 0.064f), V(0, 0.062f, z - 0.058f) }, 0.0055f, nose);
                Mouth(hb, skull, 1.07f, 0.34f, 0.995f, 0.505f, 0.0055f, nose);
                foreach (float sx in Sides)
                {
                    Eye(hb, V(sx * 0.094f, 0.203f, -0.43f), V(sx * 0.7f, 0.15f, -1f), 0.027f, C("#5a3a26"), under.Darkened(0.35f), 1.02f, false, 0.4f);
                    Ear(hb, V(sx * 0.11f, 0.25f, -0.27f), V(sx * 0.5f, 1f, 0.05f), V(-sx, 0.4f, 0), cub ? 0.1f : 0.092f, 0.052f, coat, inner, 0.5f, 0f, coat, true);
                }
                foreach (float a0 in new[] { -0.12f, 0.4f }) Fur(hb, skull, 0.0f, 0.42f, a0, a0 + 0.22f, 3, 5, 0.12f, 0.034f, Hair, 14, 0.18f, 0.6f, true, 0.34f);   // its cheeks
            }

            // a thick leg, its round top inside the body, on a broad paw with dark claws
            var lb = Beast();
            lb.Lathe(Vector3.Zero, Prof(0, 0.16f, 0.13f, 0.13f, 0.165f, 0, 0.152f, -0.16f, 0.122f, -0.32f, 0.112f, -0.42f, 0.125f, -0.49f), coat, 16);
            lb.Ellipsoid(V(0, -0.52f, -0.035f), V(0.135f, 0.085f, 0.155f), coat, 9, 14);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 0.062f, zz = -0.165f + 0.022f * Mathf.Abs(i - 1.5f);
                lb.Ellipsoid(V(x, -0.545f, zz), V(0.036f, 0.045f, 0.05f), coat, 6, 9);
                using (lb.Of(Finish.Gloss)) lb.Sweep(new[] { V(x, -0.54f, zz - 0.035f), V(x, -0.545f, zz - 0.066f), V(x, -0.575f, zz - 0.088f) }, new[] { 0.014f, 0.012f, 0f }, new[] { 0.014f, 0.012f, 0f }, claw, 6);
            }
            for (int r = 0; r < 4; r++) Cuff(lb, 0.0f - 0.12f * r, 0.158f - 0.012f * r, 0.158f - 0.012f * r, 10, 0.19f * shag, 0.05f, r == 3 ? coat.Darkened(0.04f) : coat, 1 + r, 0.09f);

            var tb = Beast();
            tb.Ellipsoid(V(0, 0, 0.02f), V(0.055f, 0.055f, 0.07f), coat, 6, 10);
            Brush(tb, V(0, 0.02f, 0.03f), V(0, -0.8f, 0.5f), 0.035f, 0.13f, 0.036f, 2, 6, coat, 3, 0.1f);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- dolphin

        /// <summary>A calf is the grown dolphin drawn this much smaller.</summary>
        public const float DolphinCalf = 0.6f;
        /// <summary>Where the head and the tail hang on the body (both pivots inside it).</summary>
        public static readonly Vector3 DolphinHead = new(0, 0, -0.4f), DolphinTail = new(0, 0, 0.35f);

        /// <summary>The dolphin of the sea off the coast: a friendly bottlenose. A round melon of a forehead over a short beak
        /// with a smile, a swept fin on the back, flippers, a narrow tall tail stock with a keel and swept flukes; slate on the
        /// back, a paler blaze along the flanks, white under. The body's origin is its middle (the game sets it at the waterline
        /// or under it), the head hangs on DolphinHead, the tail on DolphinTail.</summary>
        public static (Mesh Body, Mesh Head, Mesh Tail) Dolphin()
        {
            Color back = C("#54758f"), flank = C("#8fb0c4"), belly = C("#eef3f3"), fin = C("#48667e"), mouth = C("#33424f");
            // the paint: dark on the back, a blaze from the eye rising along the side, white underneath
            Color Paint(float z, float a)
            {
                float up = Mathf.Sin(Mathf.Tau * a), wave = 0.09f * Mathf.Sin(z * 5f + 0.6f);
                return belly.Lerp(flank, Step01((up + 0.42f + wave) * 5f)).Lerp(back, Step01((up - 0.22f - wave * 1.6f - 0.25f * C01(z)) * 4f));
            }
            var bb = Beast(Finish.Wet);
            var hide = new Hide(20, 2.1f, null, new[] { 0f, -0.3f, 0.26f, 0.26f }, new[] { 0f, -0.1f, 0.27f, 0.27f }, new[] { 0f, 0.1f, 0.26f, 0.265f }, new[] { -0.01f, 0.42f, 0.17f, 0.19f });
            hide.Build(bb, (t, a) => Paint(-0.3f + 0.72f * t, a), 28);
            Fin(bb, V(0, 0.2f, 0.0f), V(0, 1f, 0.12f), Vector3.Back, 0.27f, 0.25f, 0.2f, 0.03f, back, fin.Darkened(0.12f));            // the fin on the back
            foreach (float sx in Sides) Fin(bb, V(sx * 0.19f, -0.12f, -0.2f), V(sx, -0.62f, 0.3f), Vector3.Back, 0.29f, 0.15f, 0.12f, 0.024f, fin, fin.Darkened(0.15f), -0.05f * sx);   // flippers
            bb.Ellipsoid(V(0, 0.257f, -0.3f), V(0.026f, 0.01f, 0.018f), mouth, 4, 8);                                                 // the blowhole

            var hb = Beast(Finish.Wet);
            // the melon (a round forehead), a crease, then the short beak
            var skull = new Hide(18, 2.15f, (t, a) => -0.1f * Hump((t - 0.68f) / 0.05f, Apart(a, 0.25f) / 0.2f), new[] { 0f, 0.12f, 0.235f, 0.235f }, new[] { 0.012f, 0f, 0.245f, 0.245f }, new[] { 0.004f, -0.12f, 0.2f, 0.195f }, new[] { -0.045f, -0.22f, 0.1f, 0.085f }, new[] { -0.06f, -0.36f, 0.062f, 0.048f });
            skull.Build(hb, (t, a) => { float up = Mathf.Sin(Mathf.Tau * a); return Paint(-0.5f, a).Lerp(up > 0f ? back.Lerp(flank, 0.25f) : belly, Step01((t - 0.6f) * 8f)); }, 28);
            // the smile, from the tip of the beak curving up toward the eye
            foreach (float sx in Sides)
            {
                Line(hb, new[] { V(sx * 0.02f, -0.062f, -0.402f), V(sx * 0.056f, -0.062f, -0.36f), V(sx * 0.08f, -0.066f, -0.26f), V(sx * 0.135f, -0.052f, -0.175f), V(sx * 0.18f, -0.012f, -0.125f) }, 0.006f, mouth);
                hb.Ellipsoid(V(sx * 0.206f, 0.035f, -0.085f), V(0.02f, 0.046f, 0.06f), back.Darkened(0.12f), 6, 10);                    // the dark round its eye
                Eye(hb, V(sx * 0.222f, 0.035f, -0.09f), V(sx, 0.05f, -0.4f), 0.027f, C("#3f2f2a"), back.Darkened(0.25f), 1f, false, 0.3f, false);
            }

            // the tail stock, narrow and tall with a keel, then the flukes swept back with a notch between
            var tb = Beast(Finish.Wet);
            var stock = new Hide(12, 2.1f, (t, a) => 0.1f * t * Hump(Apart(Apart(a, 0.25f) * 2f, 0f) / 0.12f), new[] { 0f, -0.05f, 0.17f, 0.19f }, new[] { 0f, 0.22f, 0.11f, 0.14f }, new[] { 0f, 0.46f, 0.05f, 0.09f }, new[] { 0f, 0.6f, 0.03f, 0.05f });
            stock.Build(tb, (t, a) => Paint(0.35f + 0.6f * t, a).Lerp(back, Step01((t - 0.65f) * 4f)), 24);
            foreach (float sx in Sides) Fin(tb, V(sx * 0.012f, 0, 0.6f), V(sx, 0.0f, 0.18f), Vector3.Back, 0.34f, 0.17f, 0.16f, 0.02f, back, fin.Darkened(0.15f));
            return (bb.ToMesh(), hb.ToMesh(), tb.ToMesh());
        }

        // ---------------------------------------------------------------- pig

        /// <summary>look: 0 pink, 1 pink with dark spots, 2 ginger and bristly, 3 black with a pink saddle. All of them have been in the mud.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) Pig(int look)
        {
            var pink = C("#f0a9a6");
            var skin = look switch { 2 => C("#c9753f"), 3 => C("#3d3539"), _ => pink };
            var snout = look switch { 2 => C("#dd9470"), 3 => C("#e99aa0"), _ => C("#ea8d92") };
            Color spot = C("#3d3539"), trotter = C("#5e4a46"), mud = C("#7a5638"), hair = look switch { 2 => C("#8d4a22"), 3 => C("#2a2427"), _ => C("#f7d3c4") };
            var rnd = new Random(17);
            var patches = new List<(float T, float A, float St, float Sa)>();
            if (look == 1)
                for (int i = 0; i < 7; i++) patches.Add((Rf(rnd, 0.1f, 0.9f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.05f, 0.15f), Rf(rnd, 0.09f, 0.15f), Rf(rnd, 0.055f, 0.095f)));
            Color Hair(float t, float a)
            {
                var c = look == 3 ? skin.Lerp(pink, Step01((1f - Mathf.Abs(t - 0.3f) / 0.13f) * 4f)) : skin.Lerp(spot, PatchK(patches, t, a));
                // mud: splashed up from below, its edge in tongues
                float up = Mathf.Sin(Mathf.Tau * a), edge = -0.72f + 0.16f * Mathf.Sin(t * 19f + a * 6f) + 0.12f * Mathf.Sin(t * 43f + 1f);
                return c.Lerp(mud, 0.8f * Step01((edge - up) * 7f)).Darkened(0.05f * C01(-up));
            }
            var bb = Beast(Finish.Skin);
            // round hams and shoulders, a belly that hangs
            var hide = new Hide(30, 2.3f, (t, a) => 0.07f * Hump((t - 0.88f) / 0.13f, Pair(a, 0.0f) / 0.12f) + 0.05f * Hump((t - 0.1f) / 0.11f, Pair(a, 0.0f) / 0.11f) + 0.05f * Hump((t - 0.5f) / 0.25f, Apart(a, 0.75f) / 0.13f),
                new[] { 0f, -0.24f, 0.25f, 0.25f }, new[] { 0f, -0.1f, 0.3f, 0.285f }, new[] { -0.01f, 0.1f, 0.31f, 0.29f }, new[] { 0f, 0.26f, 0.26f, 0.26f });
            hide.Build(bb, Hair, 40);
            using (bb.Of(Finish.Fur))
            {
                Fur(bb, hide, -0.08f, 0.95f, 0.215f, 0.285f, look == 2 ? 13 : 11, 3, look == 2 ? 0.12f : 0.085f, 0.017f, hair, 1, 0.45f, 0f, th: 0.5f);     // the bristles along its back
                if (look == 2) Fur(bb, hide, 0f, 1.05f, -0.03f, 0.53f, 10, 15, 0.13f, 0.03f, (t, a) => Hair(t, a), 3, 0.1f, 0.35f, th: 0.16f);
                PatchEdge(bb, hide, patches, spot, 14, 0.05f, 0.02f);
            }

            var hb = Beast(Finish.Skin);
            // the head: heavy jowls, a dished face, the snout ringed with wrinkles
            var skull = new Hide(20, 2.3f, (t, a) => 0.09f * Hump((t - 0.35f) / 0.2f, Pair(a, 0.93f) / 0.1f) + (t is > 0.62f and < 0.93f ? 0.035f * Mathf.Sin((t - 0.62f) * 61f) : 0f), new[] { 0f, 0.08f, 0.22f, 0.21f }, new[] { 0.02f, -0.06f, 0.215f, 0.205f }, new[] { 0f, -0.2f, 0.15f, 0.142f }, new[] { -0.022f, -0.3f, 0.1f, 0.098f }, new[] { -0.03f, -0.355f, 0.094f, 0.092f });
            skull.Build(hb, (t, a) => (look == 1 && Hump((t - 0.4f) / 0.16f, Apart(a, 0.42f) / 0.09f) > 0.5f ? spot : skin).Lerp(snout, Step01((t - 0.72f) * 7f)), 26);
            // the snout's disc, a little heart shaped, two nostrils
            using (hb.Of(Finish.Wet))
            {
                const int seg = 22; float[] R = { 0f, 0.62f, 0.94f, 1f, 0.94f }, Z = { -0.418f, -0.419f, -0.417f, -0.405f, -0.37f };
                var g = new Vector3[5, seg];
                for (int i = 0; i < 5; i++) for (int j = 0; j < seg; j++) { float a = Mathf.Tau * j / seg, k = 1f + 0.06f * Mathf.Sin(3f * a) * 1f; g[i, j] = V(Mathf.Cos(a) * 0.108f * R[i] * k, -0.03f + Mathf.Sin(a) * 0.096f * R[i] * k, Z[i]); }
                hb.Grid(g, snout, true, (i, j) => i <= 2 ? snout.Lightened(0.1f) : snout.Darkened(0.05f), (i, j) => V(0, -0.03f, -0.36f));
                foreach (float sx in Sides) hb.Ellipsoid(V(sx * 0.037f, -0.028f, -0.42f), V(0.017f, 0.028f, 0.006f), snout.Darkened(0.55f), 5, 10);
            }
            foreach (float sx in Sides)
            {
                // big ears flopping forward over the eyes
                Ear(hb, V(sx * 0.125f, 0.15f, -0.03f), V(sx * 0.42f, 0.62f, -0.75f), V(-sx, 0.15f, 0f), 0.235f, 0.088f, look == 3 ? skin : skin.Darkened(0.05f), snout, 0.35f, 0.85f);
                Eye(hb, V(sx * 0.142f, 0.066f, -0.186f), V(sx * 0.8f, 0.1f, -1f), 0.036f, look == 2 ? C("#6b4226") : C("#4f7fa3"), skin.Darkened(0.16f), 1.12f, false, 0f);
                Line(hb, new[] { V(sx * 0.02f, -0.118f, -0.37f), V(sx * 0.07f, -0.118f, -0.335f), V(sx * 0.115f, -0.1f, -0.27f), V(sx * 0.14f, -0.072f, -0.22f) }, 0.006f, snout.Darkened(0.4f));   // its smile
            }
            using (hb.Of(Finish.Fur)) Fur(hb, skull, 0.0f, 0.36f, 0.19f, 0.31f, 3, 5, 0.1f, 0.02f, hair, 5, 0.3f, 0f, th: 0.5f);

            var lb = Beast(Finish.Skin);
            float Muddy(float y) => Step01((-0.1f - y) * 14f);
            lb.Lathe(Vector3.Zero, Prof(0, 0.09f, 0.06f, 0.07f, 0.086f, 0, 0.082f, -0.08f, 0.066f, -0.14f, 0.058f, -0.18f, 0.062f, -0.215f, 0.056f, -0.245f, 0.064f, -0.27f), skin, 12, colorAt: (i, j) => skin.Lerp(mud, 0.8f * Muddy(new[] { 0.09f, 0.07f, 0, -0.08f, -0.14f, -0.18f, -0.215f, -0.245f, -0.27f }[i] + 0.03f * Mathf.Sin(j * 2.1f))));
            Hoof(lb, -0.258f, -0.32f, 0.07f, trotter.Lerp(mud, 0.3f), -0.006f);
            foreach (float sx in Sides) using (lb.Of(Finish.Leather)) lb.Ellipsoid(V(sx * 0.03f, -0.245f, 0.062f), V(0.015f, 0.024f, 0.014f), trotter, 5, 7);   // dewclaws

            // the curly tail: a little corkscrew with a tuft
            var tb = Beast(Finish.Skin);
            const int m = 17;
            var curl = new Vector3[m]; var w = new float[m];
            for (int i = 0; i < m; i++)
            {
                float t = i / (m - 1f), a = t * Mathf.Tau * 1.7f;
                curl[i] = V(Mathf.Sin(a) * 0.045f * (1f - t * 0.3f), (1f - Mathf.Cos(a)) * 0.038f + t * 0.03f - 0.02f, t * 0.11f - 0.04f); w[i] = 0.02f * (1f - 0.55f * t);
            }
            tb.Sweep(curl, w, w, skin, 7);
            using (tb.Of(Finish.Fur)) Brush(tb, curl[^1], curl[^1] - curl[^3], 0.006f, 0.05f, 0.01f, 1, 5, hair, 3, 0.2f);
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
        /// the chest), one leg, the tail, and the collar a tamed one wears (hung on the head node). The tan mutt is scruffy, the
        /// husky thick furred, the golden one feathered at the chest, belly and tail; the others are sleek.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail, Mesh Collar) Dog(int look)
        {
            look = Mathf.PosMod(look, DogLooks);
            var d = DogCoats[look];
            Color coat = C(d.Coat), under = C(d.Under), earC = C(d.Ears), nose = look == 4 ? C("#4a2c22") : C("#2f2729");
            bool husky = look == DogHusky, scruffy = look == 0, golden = look == 5, tanned = look == 1, patched = d.Patch != null, furry = husky || scruffy || golden;
            Color patch = patched ? C(d.Patch) : coat, saddle = husky ? C("#5b5f6a") : golden ? coat.Darkened(0.08f) : coat;
            var iris = look switch { 3 => C("#5fa8d8"), 4 => C("#c08a3e"), 1 => C("#6b4226"), _ => C("#7a4a28") };
            var rnd = new Random(look * 5 + 11);
            var patches = new List<(float T, float A, float St, float Sa)>();
            if (patched)
                for (int i = 0; i < 5; i++) patches.Add((Rf(rnd, 0.1f, 0.9f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.05f, 0.16f), Rf(rnd, 0.12f, 0.2f), Rf(rnd, 0.08f, 0.13f)));
            Color Hair(float t, float a)
            {
                var c = patched ? coat.Lerp(patch, PatchK(patches, t, a)) : coat.Lerp(saddle, Belly(a, 0.12f, 0.38f));
                float k = husky ? Belly(a, 0.53f, 0.97f) : Belly(a);
                return c.Lerp(under, Mathf.Max(k, C01(1f - t / (husky ? 0.16f : 0.25f)) * Belly(a, 0.47f, 1.03f)));    // a bib on the chest
            }
            var bb = Beast();
            var hide = new Hide(24, 2.3f, (t, a) => 0.06f * Hump((t - 0.15f) / 0.12f, Pair(a, 0.02f) / 0.1f) + 0.06f * Hump((t - 0.86f) / 0.12f, Pair(a, 0.02f) / 0.12f) - (furry ? 0f : 0.05f) * Hump((t - 0.62f) / 0.12f, Pair(a, 0.95f) / 0.1f),
                new[] { 0.03f, -0.27f, 0.125f, 0.14f }, new[] { 0f, -0.14f, 0.165f, 0.18f }, new[] { 0.005f, 0.03f, 0.155f, 0.16f }, new[] { 0.03f, 0.17f, 0.14f, 0.142f }, new[] { 0.04f, 0.28f, 0.115f, 0.12f });
            hide.Build(bb, Hair, furry ? 24 : 30);
            if (furry)
            {
                float len = husky ? 0.12f : scruffy ? 0.115f : 0.13f, w = scruffy ? 0.024f : 0.03f, lift = scruffy ? 0.3f : 0.12f;
                Fur(bb, hide, 0f, 1.1f, -0.02f, 0.52f, 8, 10, len, w, Hair, 1, lift, 0.3f);
                foreach (var (a0, a1, sd) in new[] { (-0.12f, 0f, 2), (0.5f, 0.62f, 3) }) Fur(bb, hide, 0.05f, 1f, a0, a1, 7, 3, golden ? 0.17f : len, w * 0.95f, Hair, sd, golden ? 0.02f : 0.1f, golden ? 0.8f : 0.45f, closed: golden);
                Fur(bb, hide, -0.12f, 0.14f, 0.56f, 0.94f, 4, 8, golden ? 0.17f : 0.13f, w, under, 4, 0.12f, 0.9f);
            }
            else Fur(bb, hide, -0.12f, 0.08f, 0.6f, 0.9f, 4, 6, 0.085f, 0.022f, (t, a) => Hair(C01(t), a), 4, 0.16f, 0.9f);
            if (patched) PatchEdge(bb, hide, patches, patch, 14, 0.055f, 0.018f);

            var hb = Beast();
            // the neck, from inside the chest up to the skull
            Color Throat(float t, float a) => husky ? coat.Lerp(under, Belly(a, 0.55f, 0.95f)) : tanned || golden ? coat.Lerp(under, 0.8f * Belly(a, 0.62f, 0.88f) * C01(1f - t)) : coat;
            var neck = new Hide(8, 2.2f, null, new[] { -0.05f, 0.08f, 0.125f, 0.13f }, new[] { 0.05f, -0.02f, 0.115f, 0.118f }, new[] { 0.13f, -0.09f, 0.105f, 0.108f });
            neck.Build(hb, Throat, 18);
            if (furry) Fur(hb, neck, 1f, 0f, 0f, 1f, 4, 12, golden ? 0.14f : 0.12f, 0.028f, Throat, 6, scruffy ? 0.3f : 0.14f, 0.5f, true);
            // a big round skull with brows, the cheeks full, a dip between the eyes, narrowing to the muzzle
            Color Face(float t, float a)
            {
                float brow = Hump((t - 0.74f) / 0.1f, Pair(a, 0.15f) / 0.035f), side = Step01((0.1f - Pair(a, 0f)) * 14f);
                if (husky) return coat.Lerp(saddle, Belly(a, 0.18f, 0.32f)).Lerp(under, C01(Mathf.Max(Mathf.Max(Belly(a, 0.5f, 1f), brow * 1.6f), Mathf.Max(side * Step01((t - 0.45f) * 3f), Step01((t - 0.93f) * 14f)))));
                if (tanned) return coat.Lerp(under, C01(Mathf.Max(Belly(a, 0.5f, 1f) * Step01((t - 0.4f) * 3f), Mathf.Max(brow > 0.55f ? 1f : 0f, side * Step01((t - 0.8f) * 6f)))));
                if (patched) { float eye = Hump((t - 0.5f) / 0.42f, Apart(a, 0.1f) / 0.15f); return coat.Lerp(patch, Step01((eye - 0.45f) * 7f)); }     // a patch over one eye
                return coat.Lerp(under, 0.85f * Mathf.Max(Belly(a, 0.55f, 0.95f) * Step01((t - 0.3f) * 2f), Step01((t - 0.86f) * 6f)));
            }
            var skull = new Hide(16, 2.35f, (t, a) => 0.015f * Hump((t - 0.68f) / 0.1f, Pair(a, 0.13f) / 0.05f) - 0.05f * Hump((t - 0.8f) / 0.12f, Apart(a, 0.25f) / 0.045f), new[] { 0.215f, -0.02f, 0.125f, 0.12f }, new[] { 0.235f, -0.12f, 0.165f, 0.15f }, new[] { 0.222f, -0.23f, 0.158f, 0.135f }, new[] { 0.19f, -0.32f, 0.105f, 0.088f });
            skull.Build(hb, Face, 28);
            // the muzzle: two soft lips, the nose with a light on it, a chin, a bit of tongue
            var snout = tanned || husky ? under : look == 4 ? under : under;
            var muzzle = new Hide(9, 2.3f, (t, a) => 0.08f * Hump((t - 0.75f) / 0.3f, Pair(a, 0.95f) / 0.1f), new[] { 0.172f, -0.28f, 0.098f, 0.082f }, new[] { 0.162f, -0.38f, 0.08f, 0.066f }, new[] { 0.158f, -0.45f, 0.064f, 0.054f });
            muzzle.Build(hb, (t, a) => snout.Lerp(husky ? saddle : coat, (tanned ? 0.95f : 0.4f) * Belly(a, 0.17f, 0.33f) * (1f - 0.4f * t)), 20);
            using (hb.Of(Finish.Wet))
            {
                hb.Ellipsoid(V(0, 0.192f, -0.498f), V(0.037f, 0.027f, 0.026f), nose, 8, 12);
                foreach (float sx in Sides) hb.Ellipsoid(V(sx * 0.018f, 0.187f, -0.519f), V(0.009f, 0.007f, 0.006f), nose.Darkened(0.6f), 4, 6);
                hb.Ellipsoid(V(0, 0.113f, -0.455f), V(0.026f, 0.012f, 0.046f), C("#e2747c"), 6, 10);
            }
            Line(hb, new[] { V(0, 0.17f, -0.51f), V(0, 0.144f, -0.505f) }, 0.004f, nose);
            hb.Sweep(new[] { V(0, 0.106f, -0.36f), V(0, 0.1f, -0.44f), V(0, 0.107f, -0.466f) }, new[] { 0.05f, 0.043f, 0.03f }, new[] { 0.018f, 0.016f, 0.012f }, snout, 10);
            foreach (float sx in Sides)
            {
                Line(hb, new[] { V(0, 0.144f, -0.505f), V(sx * 0.022f, 0.131f, -0.493f), V(sx * 0.046f, 0.132f, -0.462f), V(sx * 0.066f, 0.147f, -0.42f), V(sx * 0.079f, 0.164f, -0.39f) }, 0.0042f, nose);
                Eye(hb, V(sx * 0.086f, 0.259f, -0.325f), V(sx * 0.42f, 0.16f, -1f), 0.039f, iris, (husky ? saddle : patched ? (sx < 0 ? patch : coat) : coat).Darkened(tanned ? 0.25f : 0.18f), 1.12f, false, 0f);
                if (d.Pricked) Ear(hb, V(sx * 0.095f, 0.325f, -0.1f), V(sx * 0.22f, 1f, -0.02f), V(-sx, 0, 0), 0.19f, 0.062f, earC, Pink, 0.45f, 0f, under);
                else
                {
                    // ears folded over at the top, hanging beside the cheeks
                    float el = golden ? 0.2f : look == 4 ? 0.21f : 0.185f;
                    var g = new Vector3[8, 7]; var gb = new Vector3[8, 7];
                    for (int i = 0; i < 8; i++)
                    {
                        float t = i / 7f, k = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t, 3.4f))) * (0.62f + 0.42f * Mathf.Sin(Mathf.Pi * C01(t * 0.9f)));
                        var c = V(sx * (0.105f + 0.072f * Mathf.Sin(Mathf.Min(1f, t * 2.4f) * Mathf.Pi * 0.5f) - 0.012f * t), 0.352f + 0.018f * Mathf.Sin(Mathf.Min(1f, t * 3f) * Mathf.Pi) - el * Mathf.Max(0f, t - 0.12f) * 1.1f, -0.125f - 0.028f * t);
                        for (int j = 0; j < 7; j++)
                        {
                            float q = (j - 3) / 3f; var p = c + V(sx * 0.014f * (1f - q * q) - sx * 0.012f * q * q, 0f, 0.066f * k * q);
                            g[i, j] = p; gb[i, j] = p - V(sx * 0.02f * (1f - q * q), 0, 0);
                        }
                    }
                    hb.Grid(g, earC, false, (i, j) => earC.Darkened(0.06f * (i / 7f)), (i, j) => g[i, j] - V(sx, 0, 0));
                    hb.Grid(gb, earC, false, (i, j) => Pink.Lerp(earC, 0.45f), (i, j) => gb[i, j] + V(sx, 0, 0));
                    if (furry)
                        for (int r = 0; r < 4; r++)
                            for (int k = 0; k < 3; k++) { int q = r * 3 + k; Lock(hb, V(sx * (0.186f - 0.012f * r * 0.3f), 0.345f - 0.045f * r, -0.13f - 0.006f * r + (k - 1) * 0.034f), V(sx, 0.15f, 0f).Normalized(), V(0, -1f, (k - 1) * 0.16f).Normalized(), 0.085f, 0.021f, 0.011f, Tone(earC, (Hs(q, 4) - 0.5f) * 0.1f), null, scruffy ? 0.25f : 0.1f); }
                }
                if (furry)      // its cheeks
                    for (int r = 0; r < 3; r++)
                        for (int k = 0; k < 4; k++)
                            Lock(hb, V(sx * (0.142f - 0.008f * r), 0.25f - 0.045f * k, -0.2f + 0.05f * r), V(sx, 0, -0.25f).Normalized(), V(sx * 0.35f, -0.55f, 0.8f).Normalized(), husky ? 0.1f : 0.08f, 0.026f, 0.014f, husky ? (k > 0 ? under : coat) : coat, null, 0.3f);
                if (scruffy)    // bushy brows and whiskers
                {
                    for (int k = 0; k < 4; k++) Lock(hb, V(sx * (0.045f + 0.022f * k), 0.33f - 0.004f * k * k, -0.29f), V(sx * 0.2f, 0.6f, -0.8f).Normalized(), V(sx * (0.2f + 0.3f * k), 0.15f, -1f).Normalized(), 0.075f, 0.016f, 0.012f, coat.Lightened(0.1f), under, 0.1f);
                    for (int k = 0; k < 6; k++) Lock(hb, V(sx * (0.084f - 0.004f * k), 0.165f - 0.004f * k, -0.33f - 0.024f * k), V(sx, 0.05f, -0.25f).Normalized(), V(sx * 0.15f, -1f, 0.25f).Normalized(), 0.085f, 0.017f, 0.012f, under, null, 0.2f, (Hs(k, 5) - 0.5f) * 0.5f);
                }
            }
            if (scruffy) for (int k = 0; k < 5; k++) Lock(hb, V((k - 2) * 0.016f, 0.095f, -0.445f), V(0, 0.1f, -1f).Normalized(), V((k - 2) * 0.15f, -1f, 0f).Normalized(), 0.08f, 0.014f, 0.012f, under, null, 0.1f);
            if (furry) for (int k = 0; k < 5; k++) Lock(hb, V((k - 2) * 0.024f, 0.375f, -0.13f), V(0, 0.9f, -0.4f).Normalized(), V((k - 2) * 0.2f, 0.3f, -1f).Normalized(), scruffy ? 0.1f : 0.07f, 0.02f, 0.014f, husky ? saddle : coat, null, scruffy ? 0.35f : 0.1f);

            // the collar: round the neck, at right angles to it, a brass bell in front
            var cb = Beast(Finish.Leather);
            Vector3 cc = V(0, 0.055f, -0.025f), cn = V(0, 0.82f, -0.57f).Normalized(), cv = cn.Cross(Vector3.Right);
            Strap(cb, cc, cn, Vector3.Right, cv.Y < 0f ? cv : -cv, furry ? 0.138f : 0.121f, C("#c4473a"), 0.017f, 0.036f);

            var lb = Beast();
            var shin = husky ? coat.Lerp(under, 0.55f) : coat;
            lb.Lathe(Vector3.Zero, Prof(0, 0.08f, 0.055f, 0.064f, 0.073f, 0, 0.064f, -0.09f, 0.048f, -0.165f, 0.05f, -0.2f, 0.052f, -0.24f), shin, 12, colorAt: (i, j) => shin.Lerp(under, i >= 5 ? 1f : i == 4 ? 0.6f : 0f));
            lb.Ellipsoid(V(0, -0.262f, -0.02f), V(0.062f, 0.038f, 0.075f), under, 7, 12);                    // the paw, its toes and claws
            for (int k = 0; k < 4; k++)
            {
                float x = (k - 1.5f) * 0.029f, z = -0.081f + 0.012f * Mathf.Abs(k - 1.5f);
                lb.Ellipsoid(V(x, -0.268f, z), V(0.0165f, 0.024f, 0.026f), under, 5, 8);
                using (lb.Of(Finish.Gloss)) lb.Ellipsoid(V(x, -0.279f, z - 0.025f), V(0.006f, 0.006f, 0.01f), Dark, 4, 5);
            }
            if (furry) for (int k = 0; k < 5; k++) Lock(lb, V((k % 2 - 0.5f) * 0.035f, 0.01f - 0.035f * k, 0.06f - 0.004f * k), Vector3.Back, V(0, -1f, 0.12f).Normalized(), golden ? 0.11f : 0.08f, 0.022f, 0.013f, golden || husky ? under : coat, null, 0.35f);

            var tb = Beast();
            void Tail(Vector3[] keys, float r0, float r1, float len, float w, int rings, Func<float, Vector3, Color> col, float lift)
            {
                var kk = new float[keys.Length][];
                for (int i = 0; i < keys.Length; i++) kk[i] = new[] { keys[i].X, keys[i].Y, keys[i].Z };
                var sm = Smooth(kk, 14);
                var path = new Vector3[15]; var ws = new float[15];
                for (int i = 0; i < 15; i++) { path[i] = V(sm[i][0], sm[i][1], sm[i][2]); float t = i / 14f; ws[i] = Mathf.Lerp(r0, r1, t); }
                tb.Sweep(path, ws, ws, coat, 9, colorAt: (i, j) => col(i / 14f, Vector3.Up));
                for (int i = 0; i < rings; i++)
                {
                    int q = 1 + (int)(i * 12f / Mathf.Max(1, rings - 1)); var t = (path[Math.Min(14, q + 1)] - path[q - 1]).Normalized(); var u = t.Cross(Vector3.Right).Normalized();
                    for (int k = 0; k < 6; k++)
                    {
                        float a = Mathf.Tau * (k + 0.5f * (i % 2)) / 6f; var n = (Vector3.Right * Mathf.Cos(a) + u * Mathf.Sin(a)).Normalized();
                        Lock(tb, path[q] + n * ws[q] * 0.7f, n, t, len, w, w * 0.5f, col(q / 14f, n), null, lift, (Hs(i * 7 + k) - 0.5f) * 0.4f, false);
                    }
                }
            }
            if (d.Tail == DogTail.Curl)       // bushy, curled up over the back
                Tail(new[] { V(0, -0.02f, -0.05f), V(0, 0.06f, 0.07f), V(0, 0.18f, 0.1f), V(0, 0.26f, 0.02f), V(0, 0.22f, -0.07f) }, 0.038f, 0.04f, 0.13f, 0.034f, 12,
                    (t, n) => coat.Lerp(under, C01((t - 0.5f) * 3f + (n.Dot(V(0, 0.2f, -1f)) > 0.3f ? 0.7f : 0f))), 0.22f);
            else if (d.Tail == DogTail.Plume) // carried high, its hair hanging from it
            {
                Tail(new[] { V(0, -0.02f, -0.05f), V(0, 0.04f, 0.07f), V(0, 0.13f, 0.14f), V(0, 0.23f, 0.16f) }, 0.034f, 0.018f, 0.12f, 0.028f, 8, (t, n) => coat.Lerp(under, C01((t - 0.55f) * 2.4f)), scruffy ? 0.35f : 0.2f);
                if (golden)
                    for (int k = 0; k < 12; k++) { float t = 0.15f + 0.8f * k / 12f; Lock(tb, V((k % 2 - 0.5f) * 0.02f, 0.02f + 0.19f * t, 0.05f + 0.12f * t), V(k % 2 * 2 - 1, 0, 0), V(0, -0.45f, 0.9f).Normalized(), 0.15f * Mathf.Sin(Mathf.Pi * (0.25f + 0.65f * t)), 0.028f, 0.012f, under.Lerp(coat, 0.3f), null, 0.1f); }
            }
            else                              // a whip
            {
                var w = new[] { 0.034f, 0.031f, 0.025f, 0.012f };
                tb.Sweep(new[] { V(0, -0.02f, -0.05f), V(0, 0.04f, 0.07f), V(0, 0.13f, 0.14f), V(0, 0.24f, 0.165f) }, w, w, coat, 9, colorAt: (i, j) => i == 3 && patched ? under : coat);
            }
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh(), cb.ToMesh());
        }

        // ---------------------------------------------------------------- chicken

        /// <summary>A hen of the feather colour f, or a cock: long arched sickles in green and blue, a golden cape, a big comb.</summary>
        public static (Mesh Body, Mesh Head, Mesh Leg) Chicken(Color f, bool cock = false)
        {
            Color comb = C("#d8392f"), leg = C("#e8a53a"), dark = f.Darkened(0.35f), breast = cock ? C("#7a2f22") : f, cape = cock ? C("#e59a34") : f.Lightened(0.06f), sheen = C("#1f5a55");
            bool white = f.R > 0.9f && f.B > 0.85f, black = f.R < 0.3f;
            if (white) dark = f.Darkened(0.14f);
            if (black) dark = C("#23484a");
            var bb = Beast();
            var hide = new Hide(16, 2.05f, null, new[] { 0.03f, -0.13f, 0.085f, 0.1f }, new[] { 0f, -0.06f, 0.125f, 0.135f }, new[] { -0.005f, 0.03f, 0.14f, 0.14f }, new[] { 0.03f, 0.12f, 0.1f, 0.1f }, new[] { 0.075f, 0.18f, 0.05f, 0.055f });
            using (bb.PushXf(V(0, 0.01f, 0.01f)))
            {
                hide.Build(bb, (t, a) => breast.Darkened(0.1f), 20);
                Feathers(bb, hide, 0.9f, 0f, -0.18f, 0.68f, 8, 14, 0.075f, 0.032f, (t, a) => cock && t > 0.55f && a is > 0.05f and < 0.45f ? cape.Darkened(0.12f) : Tone(breast, 0.1f * (0.5f - Mathf.Abs(a - 0.25f))), 1);
                Fur(bb, hide, 0.9f, 1.12f, 0.6f, 0.9f, 3, 6, 0.07f, 0.03f, f.Lightened(0.12f), 9, 0.3f, 0.2f, th: 0.6f);                 // the fluff behind its legs
                foreach (float sx in Sides)       // the wing: three rows of longer feathers on a raised shoulder
                    using (bb.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(sx * 8f)), V(sx * 0.128f, 0.015f, -0.01f))))
                    {
                        bb.Ellipsoid(V(0, 0.01f, 0), V(0.03f, 0.07f, 0.1f), cock ? cape.Darkened(0.2f) : f, 7, 12);
                        var rows = new[] { (Z: 0.03f, Y: -0.045f, L: 0.13f, W: 0.022f, N: 5), (Z: 0f, Y: -0.03f, L: 0.095f, W: 0.022f, N: 5), (Z: -0.045f, Y: -0.02f, L: 0.07f, W: 0.024f, N: 4) };
                        for (int r = 0; r < 3; r++)
                            for (int k = 0; k < rows[r].N; k++)
                                Plume(bb, V(sx * (0.024f + 0.006f * r), rows[r].Y + k * 0.024f, rows[r].Z), V(sx, 0.12f, 0).Normalized(), V(0, -0.18f + 0.02f * k, 1f).Normalized(), rows[r].L * (1f - 0.06f * k), rows[r].W,
                                    r == 0 ? (cock ? sheen : dark) : Tone(cock ? cape.Darkened(0.15f) : f, -0.1f + 0.07f * r), 0.03f, null, true);
                    }
                int tn = cock ? 11 : 9;
                for (int k = 0; k < tn; k++)      // the tail: sickles arching up and over
                {
                    float q = (k - (tn - 1) / 2f) / ((tn - 1) / 2f), up = (cock ? 0.33f : 0.24f) - 0.05f * Mathf.Abs(q), aft = cock ? 1.5f : 1f; var at = V(q * 0.035f, 0.09f, 0.165f);
                    var pts = new[] { at, at + V(q * 0.03f, up * 0.5f, 0.045f), at + V(q * 0.06f, up * 0.92f, 0.1f * aft), at + V(q * 0.08f, up, 0.17f * aft), at + V(q * 0.09f, up * (cock ? 0.66f : 0.86f), 0.22f * aft) };
                    var c = cock ? (k % 3 == 0 ? C("#274b7a") : k % 3 == 1 ? sheen : C("#1d2b33")) : k % 2 == 0 ? dark : f.Darkened(0.2f);
                    using (bb.Of(cock ? Finish.Hair : Finish.Fur)) bb.Sweep(pts, new[] { 0.018f, 0.032f, 0.036f, 0.026f, 0f }, new[] { 0.006f, 0.007f, 0.007f, 0.005f, 0f }, c, 6, roundCaps: false);
                }
            }

            var hb = Beast();
            var neck = new Hide(10, 2f, null, new[] { -0.07f, 0.07f, 0.085f, 0.088f }, new[] { 0f, 0.01f, 0.062f, 0.066f }, new[] { 0.065f, -0.022f, 0.066f, 0.066f }, new[] { 0.1f, -0.03f, 0.045f, 0.045f });
            // (the neck stands up, so the rows are laid out by height: the hide's z runs from the back of its foot to its crown)
            hb.Sweep(new[] { V(0, -0.075f, 0.065f), V(0, -0.02f, 0.02f), V(0, 0.04f, -0.012f), V(0, 0.075f, -0.022f) }, new[] { 0.088f, 0.066f, 0.062f, 0.062f }, new[] { 0.09f, 0.068f, 0.066f, 0.066f }, cape, 14);
            for (int r = 0; r < 5; r++)           // the cape: rows of narrow feathers falling from the head
            {
                float t = r / 4f; var c = V(0, Mathf.Lerp(-0.035f, 0.075f, t), Mathf.Lerp(0.034f, -0.018f, t)); float rr = Mathf.Lerp(0.074f, 0.064f, t);
                int n = Rich ? 12 : 6;
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f * (r % 2)) / n; var o = V(Mathf.Sin(a), 0.12f, Mathf.Cos(a)).Normalized();
                    if (r >= 3 && Mathf.Cos(a) < -0.35f) continue;        // (its face)
                    Lock(hb, c + o * rr * 0.96f, o, V(o.X * 0.25f, -1f, 0.35f + o.Z * 0.25f).Normalized(), 0.072f, Rich ? 0.017f : 0.03f, 0.007f, Tone(cape, 0.12f - 0.05f * (4 - r) * 0.6f), cock ? cape.Lightened(0.25f) : f.Lightened(0.3f), 0.18f, 0f, false);
                }
            }
            using (hb.Of(Finish.Gloss))
            {
                hb.Sweep(new[] { V(0, 0.068f, -0.075f), V(0, 0.062f, -0.125f), V(0, 0.046f, -0.152f) }, new[] { 0.026f, 0.017f, 0f }, new[] { 0.02f, 0.014f, 0f }, leg, 8);
                hb.Sweep(new[] { V(0, 0.05f, -0.075f), V(0, 0.045f, -0.125f) }, new[] { 0.018f, 0.004f }, new[] { 0.008f, 0.003f }, leg.Darkened(0.2f), 8);
            }
            using (hb.Of(Finish.Skin))
            {
                float ck = cock ? 1.45f : 1f; float[] H5 = { 0.034f, 0.052f, 0.06f, 0.05f, 0.034f };
                hb.Sweep(new[] { V(0, 0.108f, -0.088f), V(0, 0.132f, -0.05f), V(0, 0.132f, -0.01f), V(0, 0.112f, 0.03f) }, new[] { 0.01f, 0.011f, 0.011f, 0.008f }, new[] { 0.012f, 0.016f, 0.016f, 0.01f }, comb, 8);
                for (int k = 0; k < 5; k++) { float z = -0.082f + k * 0.026f, h = H5[k] * ck; hb.Sweep(new[] { V(0, 0.115f, z), V(0, 0.115f + h * 0.7f, z + 0.002f), V(0, 0.115f + h, z + 0.012f) }, new[] { 0.011f, 0.009f, 0.003f }, new[] { 0.017f, 0.012f, 0.003f }, comb, 7); }
                foreach (float sx in Sides)
                {
                    hb.Ellipsoid(V(sx * 0.014f, 0.018f - 0.01f * (ck - 1f), -0.09f), V(0.012f, 0.032f * ck, 0.013f), comb, 7, 8);              // wattles
                    hb.Ellipsoid(V(sx * 0.063f, 0.048f, -0.032f), V(0.007f, 0.017f, 0.012f), comb.Lightened(0.6f), 5, 8);                    // ear lobes
                    hb.Ellipsoid(V(sx * 0.05f, 0.078f, -0.056f), V(0.016f, 0.024f, 0.028f), f.Lerp(comb, 0.75f), 6, 10);
                    Eye(hb, V(sx * 0.063f, 0.082f, -0.062f), V(sx, 0.05f, -0.45f), 0.0165f, C("#e08a2a"), f.Lerp(comb, 0.5f), 1f);
                }
            }
            var lb = Beast(Finish.Leather);
            using (lb.Of(Finish.Fur)) lb.Lathe(Vector3.Zero, Prof(0, 0.045f, 0.038f, 0.03f, 0.043f, 0f, 0.028f, -0.03f, 0.013f, -0.042f), breast, 10);
            lb.Lathe(Vector3.Zero, Prof(0.0125f, -0.032f, 0.0105f, -0.05f, 0.012f, -0.062f, 0.01f, -0.075f, 0.012f, -0.088f, 0.01f, -0.1f, 0.0125f, -0.124f, 0, -0.132f), leg, 8);
            foreach (var (dx, dz) in new[] { (-0.035f, -0.055f), (0f, -0.068f), (0.035f, -0.055f), (0f, 0.038f) })
            {
                lb.Sweep(new[] { V(0, -0.125f, 0), V(dx * 0.55f, -0.127f, dz * 0.55f), V(dx, -0.134f, dz) }, new[] { 0.0115f, 0.0105f, 0.007f }, new[] { 0.0105f, 0.0095f, 0.006f }, leg, 6);
                lb.Sweep(new[] { V(dx * 0.98f, -0.132f, dz * 0.98f), V(dx * 1.3f, -0.139f, dz * 1.3f) }, new[] { 0.006f, 0f }, new[] { 0.006f, 0f }, Dark, 5);
            }
            if (cock) lb.Sweep(new[] { V(0, -0.085f, 0.008f), V(0, -0.08f, 0.032f) }, new[] { 0.006f, 0f }, new[] { 0.006f, 0f }, leg.Lightened(0.3f), 5);         // the spur
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh());
        }

        // ---------------------------------------------------------------- duck

        /// <summary>look: 0 mallard drake, 1 brown hen, 2 white duck, 3 duckling.</summary>
        public static (Mesh Body, Mesh Head) Duck(int look)
        {
            var bodyC = look switch { 0 => C("#c3bcae"), 1 => C("#a77a52"), 2 => Palette.White, _ => C("#f6d743") };
            var headC = look switch { 0 => C("#1f7a4c"), 1 => C("#8a6040"), 2 => Palette.White, _ => C("#f6d743") };
            Color breast = C("#7a3f2f"), bill = look == 0 ? C("#d9b53a") : Orange, wing = look == 0 ? C("#8a7968") : bodyC.Darkened(look == 2 ? 0.07f : 0.16f);
            bool drake = look == 0, chick = look == 3;
            var bb = Beast();
            // a boat of a body, the tail swept up to a point; the drake's breast chestnut
            var hide = new Hide(16, 2.2f, null, new[] { 0.055f, -0.14f, 0.105f, 0.1f }, new[] { 0.04f, 0f, 0.15f, 0.11f }, new[] { 0.06f, 0.14f, 0.122f, 0.09f }, new[] { 0.125f, 0.25f, 0.05f, 0.035f });
            Color Paint(float t, float a) => drake ? (t < 0.24f ? breast : t > 0.86f ? C("#2a2f33") : bodyC.Lightened(a > 0.5f ? 0.2f : 0f)) : look == 1 ? Tone(bodyC, a > 0.5f ? 0.14f : 0f) : bodyC;
            hide.Build(bb, Paint, 20);
            if (chick) Fur(bb, hide, 0f, 1.1f, -0.1f, 0.6f, 9, 12, 0.06f, 0.028f, (t, a) => Mathf.Abs(a - 0.25f) < 0.12f ? C("#b98a35") : bodyC, 1, 0.14f, 0.2f, th: 0.4f);
            else
            {
                Feathers(bb, hide, 1.02f, 0f, -0.12f, 0.62f, 9, 13, 0.075f, 0.032f, Paint, 1, 0.1f);
                foreach (float sx in Sides)
                    using (bb.PushXf(V(sx * 0.112f, 0.085f, 0.02f)))
                    {
                        bb.Ellipsoid(V(0, 0, 0), V(0.03f, 0.055f, 0.12f), wing, 7, 12);
                        for (int r = 0; r < 3; r++)
                            for (int k = 0; k < 4; k++)
                                Plume(bb, V(sx * (0.022f + 0.006f * r), -0.03f + 0.022f * k, 0.05f - 0.05f * r), V(sx, 0.4f, 0.12f).Normalized(), V(-sx * 0.22f, 0.16f, 1f).Normalized(), 0.13f - 0.02f * r, 0.021f,
                                    r == 0 ? wing.Darkened(0.2f) : r == 1 && k is 1 or 2 && look != 2 ? C("#3f64a8") : wing, 0.04f, r == 1 && look != 2 ? Palette.White : null, true);     // (the blue of its speculum)
                    }
                if (drake)                        // two curls over its tail
                    foreach (float sx in Sides) bb.Sweep(new[] { V(sx * 0.012f, 0.15f, 0.25f), V(sx * 0.016f, 0.2f, 0.29f), V(sx * 0.018f, 0.232f, 0.27f), V(sx * 0.018f, 0.215f, 0.245f) }, new[] { 0.01f, 0.011f, 0.009f, 0f }, new[] { 0.006f, 0.006f, 0.005f, 0f }, C("#23282c"), 6);
                for (int k = 0; k < 5; k++) Plume(bb, V((k - 2) * 0.02f, 0.135f, 0.24f), V((k - 2) * 0.12f, 1f, -0.4f).Normalized(), V((k - 2) * 0.22f, 0.42f, 1f).Normalized(), 0.11f, 0.02f, drake ? Palette.White : wing, 0f, null, true);
            }
            var hb = Beast(drake ? Finish.Hair : Finish.Fur);
            // neck and head in one (the drake's white collar)
            hb.Sweep(new[] { V(0, -0.1f, 0.04f), V(0, -0.055f, 0.022f), V(0, -0.02f, 0.01f), V(0, 0.05f, 0) }, new[] { 0.065f, 0.054f, 0.052f, 0.08f }, new[] { 0.065f, 0.054f, 0.052f, 0.078f }, headC, 16, null, 2f, true,
                drake ? (i, j) => i == 1 ? Palette.White : i == 0 ? breast : headC : look == 1 ? (i, j) => i == 3 && j is > 1 and < 7 ? headC.Darkened(0.2f) : headC : null);
            using (hb.Of(Finish.Gloss))
            {
                hb.Sweep(new[] { V(0, 0.04f, -0.055f), V(0, 0.034f, -0.1f), V(0, 0.028f, -0.145f), V(0, 0.031f, -0.17f) }, new[] { 0.036f, 0.036f, 0.045f, 0.034f }, new[] { 0.024f, 0.017f, 0.012f, 0.009f }, bill, 10, null, 2.4f);   // a flat bill, its lower half
                hb.Sweep(new[] { V(0, 0.022f, -0.06f), V(0, 0.013f, -0.14f) }, new[] { 0.028f, 0.032f }, new[] { 0.008f, 0.006f }, bill.Darkened(0.2f), 8, null, 2.4f);
                foreach (float sx in Sides) hb.Ellipsoid(V(sx * 0.014f, 0.053f, -0.095f), V(0.004f, 0.003f, 0.008f), bill.Darkened(0.55f), 4, 6);
            }
            foreach (float sx in Sides) Eye(hb, V(sx * 0.07f, 0.072f, -0.034f), V(sx, 0.05f, -0.5f), 0.017f, C("#5a3a26"), headC.Darkened(look == 2 || chick ? 0.14f : 0.3f), 1.05f);
            if (chick || look == 2) for (int k = 0; k < 3; k++) Lock(hb, V((k - 1) * 0.012f, 0.122f, 0.01f), V(0, 0.4f, -1f).Normalized(), V((k - 1) * 0.3f, 1f, 0.5f).Normalized(), 0.05f, 0.012f, 0.01f, headC, null, 0.2f);
            return (bb.ToMesh(), hb.ToMesh());
        }
    }
}
