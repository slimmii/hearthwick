// What one finds out in the country to sell, sketched in tools/blender_sketch/trade.py (views wild and more): beans,
// honey, lavender, blackberries, chanterelles, cockles, the great clam with its black pearl, winterberries, glow crystals
// and edelweiss. Each as it stands in the world (Wild...) and as it goes into the bag (New...), on y = 0. The two bushes
// stand there for good; a spray of their berries looks out along -Z.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Trade
{
    public static partial class TradeMeshes
    {
        static readonly Color BeanPod = C("#d8456f"), BeanCream = C("#f6d9c8"), BeanLeaf = C("#4f9a4a");
        static readonly Color HoneyC = C("#f5a91e"), HoneyD = C("#d9820f"), Crock = C("#c98a5a"), CrockD = C("#8f5a3a"), Comb = C("#ffd257");
        static readonly Color LavA = C("#6a3fd0"), LavB = C("#b58cf2"), LavLeaf = C("#8fae92"), Ribbon = C("#e0453a");
        static readonly Color Cane = C("#8a4a4a"), BrLeaf = C("#3d7a3f"), BrLeafL = C("#5a9a4b"), BerryK = C("#2e1f45"), BerryP = C("#54366e"), BerryR = C("#c93a52");
        static readonly Color Chant = C("#f7a823"), ChantD = C("#dd7f16"), ChantL = C("#ffd071");
        static readonly Color CockA = C("#fff3e2"), CockB = C("#d9744a"), CockC = C("#f2b48c");
        static readonly Color ClamO = C("#8c8794"), ClamI = C("#efe3ee"), ClamLip = C("#5a53c4"), BPearl = C("#3b3f55"), BPearlG = C("#4f8f86"), BPearlM = C("#8a5a8e");
        static readonly Color Twig = C("#5f4538"), WBerry = C("#f0402c"), WBerryL = C("#ff7a4a");
        static readonly Color Amber = C("#ffb52e"), AmberL = C("#ffe9a0"), AmberD = C("#f07f1e");
        static readonly Color Wool = C("#ffffff"), WoolD = C("#d8e2d6"), EdLeaf = C("#8fb08a"), EdHeart = C("#f2c33c"), Moss = C("#5f8f55");

        static readonly Color RopeC = C("#b08a5a");

        static Vector3 Y(float y) => new(0f, y, 0f);
        static void Stalk(MeshBuilder b, Vector3[] path, float[] r, Color c, int sides, int seed, Color? capA = null, Color? capB = null) => b.Limb(path, r, c, sides, 0.45f, seed, capA, capB);
        static Node3D Bagged(string id, Action<MeshBuilder> build) => Stand(id, Made(id, build));

        // ---- as they go into the bag

        public static Node3D NewBeans() => Bagged("beans", Beans);
        public static Node3D NewHoney() => Bagged("honey", Honey);
        public static Node3D NewLavender() => Bagged("lavender", b => Lavender(b, Vector3.Zero));
        public static Node3D NewBlackberries() => Bagged("blackberries", Blackberries);
        public static Node3D NewMushrooms() => Bagged("mushrooms", Mushrooms);
        public static Node3D NewCockle() => Bagged("cockle", Cockle);
        public static Node3D NewBlackPearl() => Bagged("black_pearl", b => BlackPearl(b, Y(0.085f), 0.085f));
        public static Node3D NewWinterberries() => Bagged("winterberries", Winterberries);
        public static Node3D NewGlowCrystal() => Bagged("glow_crystal", GlowCrystal);
        public static Node3D NewEdelweiss() => Bagged("edelweiss", Edelweiss);

        // ---- as they stand in the world

        public static Mesh WildBeans => Made("beans_grown", BeansGrown);
        public static Mesh WildLavender => Made("lavender_grown", LavenderGrown);
        public static Mesh WildEdelweiss => Made("edelweiss_grown", EdelweissGrown);
        public static Mesh BlackberrySpray => Made("berry_spray", BerrySpray);
        public static Mesh WinterberrySpray => Made("winter_spray", WinterSpray);
        /// <summary>The bushes themselves, with nothing on them.</summary>
        public static Mesh BrambleBush => Made("bramble", Bramble);
        public static Mesh WinterberryBush => Made("winterberry_bush", HollyTwigs);

        // ---- beans

        /// <summary>A speckled bean pod hanging from a: pink with cream flecks, its beans showing as bumps.</summary>
        static void Pod(MeshBuilder b, Vector3 a, Vector3 c, int seed, float w)
        {
            var m = (a + c) * 0.5f + V(0.012f, 0f, 0.01f);
            Stalk(b, new[] { a, a.Lerp(m, 0.5f), m, m.Lerp(c, 0.55f), c }, new[] { 0.006f, w, w * 1.1f, w, 0.004f }, BeanPod, 5, seed);
            for (int k = 0; k < 3; k++) b.Lump(a.Lerp(c, 0.25f + 0.24f * k) + V(0.004f, 0f, -w * 0.75f), V(w * 0.62f, w * 0.8f, w * 0.5f), BeanCream, seed * 7 + k, 0, 0.1f);
        }

        /// <summary>A ripe one between the field's poles: poles like the others', but hung from top to bottom with fat pink pods,
        /// and still in flower at the top, over the heads of the others: one sees it from the field's edge.</summary>
        static void BeansGrown(MeshBuilder b)
        {
            var top = Y(1.82f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.Tau / 3f + 0.3f;
                var foot = D(a) * 0.36f - Y(0.05f);
                Stalk(b, new[] { foot, top - D(a) * 0.06f + Y(0.12f) }, new[] { 0.027f, 0.02f }, WoodL, 4, i);
                for (int k = 0; k < 4; k++) b.Lump(foot.Lerp(top, (k + 0.45f) / 4.4f), 0.115f, Shade(BeanLeaf, 0.12f * H(6, i * 4 + k)), 300 + i * 4 + k, 0, 0.22f);
                for (int k = 0; k < 5; k++)
                    foreach (int s in new[] { -1, 1 })
                    {
                        var q = foot.Lerp(top, 0.24f + 0.155f * k + (s > 0 ? 0.07f : 0f));
                        var o = D(a + s * (0.55f + 0.1f * k)) * 0.15f;
                        Pod(b, q + o, q + o * 1.35f - Y(0.30f), 320 + i * 10 + k * 2 + (s > 0 ? 1 : 0), 0.036f);
                    }
            }
            b.Turned(top, new[] { P(0.05f, 0f), P(0.05f, 0.05f) }, RopeC, 5, 0.3f, 1);
            for (int i = 0; i < 9; i++)
            {
                float r = 0.15f * Mathf.Sqrt((i + 0.5f) / 9f);
                b.Lump(top + D(i * 2.4f) * r + Y(0.25f - 0.9f * r), 0.062f, i % 3 != 0 ? BeanPod : BeanPod.Lightened(0.35f), 345 + i, 0, 0.16f);
            }
        }

        /// <summary>Picked: a handful of pods, tied.</summary>
        static void Beans(MeshBuilder b)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.17f;
                var f = V(0.018f * (i - 3), 0.155f, 0.012f * (i % 2));
                Pod(b, f, f + V(Mathf.Sin(a) * 0.24f, -0.15f + 0.012f * Mathf.Abs(i - 3), 0.02f * (i % 2)), 340 + i, 0.019f);
                Stalk(b, new[] { f, f + V(-Mathf.Sin(a) * 0.05f, 0.06f, 0f) }, new[] { 0.006f, 0.005f }, Stem, 4, i);
            }
            b.RoundBox(V(0, 0.165f, 0.006f), V(0.14f, 0.018f, 0.045f), 0.008f, RopeC, 1);
            b.Blade(V(0.02f, 0.19f, 0), V(0.12f, 0.24f, 0.02f), 0.035f, BeanLeaf);
            b.Blade(V(-0.02f, 0.19f, 0), V(-0.11f, 0.25f, 0), 0.032f, BeanLeaf.Lightened(0.1f));
        }

        // ---- honey

        /// <summary>A crock of honey, run over its rim, a piece of comb in it and the dipper.</summary>
        static void Honey(MeshBuilder b)
        {
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.095f, 0), P(0.135f, 0.04f), P(0.15f, 0.1f), P(0.135f, 0.165f), P(0.11f, 0.19f), P(0.12f, 0.205f), P(0.12f, 0.222f), P(0.1f, 0.222f), P(0.095f, 0.2f), P(0, 0.2f) }, Crock, 14);
            b.Cylinder(Y(0.145f), Y(0.155f), 0.146f, 0.142f, CrockD, 14);
            b.Cylinder(Y(0.19f), Y(0.214f), 0.1f, 0.1f, HoneyC, 14);
            var run = new[] { (-1.9f, 0.10f), (-1.35f, 0.14f), (-0.8f, 0.07f), (1.2f, 0.11f), (2.3f, 0.08f) };
            for (int i = 0; i < run.Length; i++)
            {
                var (a, l) = run[i];
                var d = D(a);
                Stalk(b, new[] { d * 0.095f + Y(0.222f), d * 0.124f + Y(0.218f), d * 0.145f + Y(0.18f - l * 0.4f), d * 0.152f + Y(0.18f - l) }, new[] { 0.02f, 0.022f, 0.018f, 0.02f }, HoneyC, 6, 350 + i, null, HoneyC);
            }
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(12f)) * new Basis(Vector3.Back, Mathf.DegToRad(16f)), V(-0.035f, 0.2f, 0.02f))))   // the comb, upright in it
                for (int r = 0; r < 4; r++)
                    for (int q = 0; q < 3; q++)
                    {
                        float x = (q - 1) * 0.046f + (r % 2 == 1 ? 0.023f : 0f), y = 0.02f + r * 0.04f;
                        if (r == 3 && q == 2) continue;
                        b.Cylinder(V(x, y, -0.018f), V(x, y, 0.018f), 0.026f, 0.026f, (r + q) % 2 == 1 ? Comb : HoneyC, 6);
                        b.Cylinder(V(x, y, -0.021f), V(x, y, -0.017f), 0.016f, 0.016f, HoneyD, 6);
                    }
            Stalk(b, new[] { V(0.04f, 0.2f, -0.02f), V(0.1f, 0.37f, -0.05f) }, new[] { 0.01f, 0.012f }, WoodL, 5, 360, null, WoodL);
        }

        // ---- lavender

        static void Spike(MeshBuilder b, Vector3 foot, Vector3 top, int seed, float s)
        {
            Stalk(b, new[] { foot, top }, new[] { 0.008f * s, 0.006f * s }, LavLeaf, 4, seed);
            var d = (top - foot).Normalized();
            for (int k = 0; k < 4; k++) b.Lump(top + d * 0.034f * s * k, V(0.026f * s * (1f - 0.13f * k), 0.022f * s, 0.026f * s * (1f - 0.13f * k)), LavA.Lerp(LavB, k / 3f), seed * 5 + k, 0, 0.18f);
        }

        /// <summary>In full bloom: half as tall again as its row, deep violet with pale tips.</summary>
        static void LavenderGrown(MeshBuilder b)
        {
            b.Lump(Y(0.14f), V(0.30f, 0.2f, 0.30f), LavLeaf, 370, 1, 0.16f);
            for (int i = 0; i < 26; i++)
            {
                float r = 0.26f * Mathf.Sqrt((i + 0.5f) / 26f);
                var d = D(i * 2.39996f);
                Spike(b, d * r * 0.6f + Y(0.24f), d * r * 1.45f + Y(0.64f - 0.55f * r + 0.07f * H(9, i)), 380 + i, 1.35f);
            }
        }

        static void Lavender(MeshBuilder b, Vector3 c, float s = 1f)
        {
            using var _ = b.PushXf(At(c, s));
            for (int i = 0; i < 11; i++)
            {
                var d = D(i * 2.4f) * 0.055f * Mathf.Sqrt((i + 0.5f) / 11f);
                Spike(b, d * 0.9f, d * 1.7f + Y(0.2f + 0.035f * H(10, i)), 410 + i, 0.95f);
            }
            b.Cylinder(Y(0.10f), Y(0.125f), 0.062f, 0.062f, Ribbon, 10);
            b.Blade(V(0.03f, 0.115f, -0.055f), V(0.11f, 0.06f, -0.08f), 0.018f, Ribbon);
            b.Blade(V(0.01f, 0.115f, -0.058f), V(0.05f, 0.02f, -0.09f), 0.018f, Ribbon, 0.1f);
        }

        // ---- blackberries

        /// <summary>One berry: a lump in dark and lighter beads, nearly black (a red one is not ripe yet); a heap of beads when
        /// looked at closely.</summary>
        static void Blackberry(MeshBuilder b, Vector3 c, float r, int seed, bool ripe = true, bool near = false)
        {
            Color col = ripe ? BerryK : BerryR, hi = ripe ? BerryP : BerryR.Lightened(0.2f);
            if (!near)
            {
                b.Lump(c, V(r, r * 1.2f, r), col, seed, 1, 0.14f, 0.38f, 0.2f, null, 0f, q => H(seed, (int)((q.X + 1f) * 3.4f) * 31 + (int)((q.Y + 1f) * 3.4f) * 7 + (int)((q.Z + 1f) * 3.4f)) > 0.55f ? hi : col);
                return;
            }
            for (int k = 0; k < 9; k++)
            {
                float y = 1f - 2f * (k + 0.5f) / 9f, rr = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = k * 2.4f;
                b.Lump(c + V(Mathf.Cos(a) * rr, y * 1.15f, Mathf.Sin(a) * rr) * r * 0.6f, r * 0.52f, col.Lerp(hi, 0.5f + 0.5f * y), seed * 11 + k, 0, 0.08f);
            }
        }

        /// <summary>The bush that always stands there: arching canes over a dark mound.</summary>
        static void Bramble(MeshBuilder b)
        {
            for (int i = 0; i < 6; i++)
                b.Lump(D(i * Mathf.Tau / 6f + 0.3f * H(11, i)) * (0.40f + 0.08f * H(12, i)) + Y(0.26f), V(0.40f, 0.30f, 0.40f), Shade(BrLeaf, 0.1f * H(13, i) - 0.03f), 430 + i, 1, 0.24f);
            b.Lump(V(0.05f, 0.5f, 0), V(0.46f, 0.30f, 0.44f), BrLeaf.Lightened(0.07f), 437, 1, 0.24f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Tau / 8f + 0.25f;
                Vector3 d = D(a), o = D(a + 0.35f);
                Stalk(b, new[] { d * 0.12f + Y(0.45f), d * 0.36f + Y(0.84f + 0.08f * H(14, i)), o * 0.70f + Y(0.70f + 0.08f * H(15, i)), o * 0.92f + Y(0.34f) }, new[] { 0.018f, 0.015f, 0.012f, 0.006f }, Cane, 4, 440 + i);
                int k = 0;
                foreach (var (t, y) in new[] { (0.36f, 0.86f), (0.58f, 0.78f), (0.78f, 0.56f) })
                {
                    var q = d.Lerp(o, t) * t + Y(y);
                    for (int u = -1; u <= 1; u++) b.Blade(q, q + D(a + u * 1.1f) * 0.19f + Y(u != 0 ? 0.02f : 0.07f), 0.07f, k % 2 == 1 ? BrLeafL : BrLeaf, 0.15f);
                    k++;
                }
            }
        }

        /// <summary>Berries on the bush's side, looking out along -Z: what one picks.</summary>
        static void BerrySpray(MeshBuilder b)
        {
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, r = 0.23f * Mathf.Sqrt((i + 0.5f) / n);
                Blackberry(b, V(Mathf.Cos(a) * r * 1.15f, Mathf.Sin(a) * r, 1.4f * r * r - 0.02f * H(16, i)), 0.052f, 450 + i, i % 5 != 3);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f + 0.5f;
                b.Blade(V(Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.12f, 0.04f), V(Mathf.Cos(a) * 0.33f, Mathf.Sin(a) * 0.3f, 0.02f), 0.075f, BrLeafL, 0.12f);
            }
        }

        /// <summary>Picked: a heap of them on a leaf or two.</summary>
        static void Blackberries(MeshBuilder b)
        {
            for (int i = 0; i < 5; i++) b.Blade(Y(0.012f), D(i * Mathf.Tau / 5f + 0.3f) * 0.17f + Y(0.03f), 0.062f, i % 2 == 1 ? BrLeafL : BrLeaf, 0.12f);
            int k = 0;
            foreach (var p in new[] { V(-0.05f, 0.05f, -0.03f), V(0.05f, 0.05f, -0.035f), V(0, 0.05f, 0.05f), V(0.085f, 0.05f, 0.045f), V(-0.085f, 0.05f, 0.04f), V(0, 0.115f, 0), V(0, 0.05f, -0.1f) }) Blackberry(b, p, 0.047f, 480 + k++, true, true);
        }

        // ---- chanterelles

        /// <summary>A golden trumpet, its rim turned up and wavy.</summary>
        static void Chanterelle(MeshBuilder b, Vector3 c, float s, int seed, float lean = 0f)
        {
            using var _ = b.PushXf(At(c, s, new Basis(Vector3.Up, Mathf.DegToRad(seed * 47 % 360)) * new Basis(Vector3.Right, lean)));
            const int n = 12;
            float Rip(int j) => 1f + 0.10f * Mathf.Sin(j * Mathf.Tau / n * 3f + seed);
            b.Turned(Vector3.Zero, new[] { P(0, 0), P(0.032f, 0), P(0.030f, 0.07f), P(0.044f, 0.12f), P(0.085f, 0.165f), P(0.125f, 0.19f) }, Chant, n, 0.3f, seed, i => i < 2 ? ChantL : i < 4 ? ChantD : Chant, Rip);
            // (its funnel: seen from above, so its faces look away from a point under it)
            b.Turned(Vector3.Zero, new[] { P(0.125f, 0.19f), P(0.095f, 0.188f), P(0.045f, 0.165f), P(0, 0.135f) }, Chant, n, 0.3f, seed + 1, i => i switch { 0 => Chant, 1 => Chant.Lightened(0.12f), 2 => ChantD, _ => ChantD.Darkened(0.15f) }, Rip, 0f, V(0, -0.3f, 0));
        }

        static void Mushrooms(MeshBuilder b) { Chanterelle(b, Vector3.Zero, 1.25f, 1); Chanterelle(b, V(0.14f, 0, 0.05f), 0.85f, 2, 0.15f); Chanterelle(b, V(-0.12f, 0, 0.07f), 0.7f, 3, -0.1f); }

        // ---- the beach and the deep

        /// <summary>Two ribbed halves shut, banded cream and rust, leaning on its hinge.</summary>
        static void Cockle(MeshBuilder b)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-58f)), Y(0.075f)));
            const int n = 18, m = 6;
            var band = new[] { CockC, CockA, CockB, CockA, CockB, CockA };
            foreach (int side in new[] { 1, -1 })
            {
                Vector3 Q(int i, int j)
                {
                    float a = (i / (float)n - 0.5f) * 3.9f, t = j / (float)m, r = 0.115f * t * (1f - 0.07f * Mathf.Abs(Mathf.Sin(a / 2f))) + 0.006f * (i % 2 == 1 ? 1f : -1f) * t;
                    return V(Mathf.Sin(a) * r, side * 0.066f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (1f + 0.1f * (i % 2)), -Mathf.Cos(a) * r + 0.045f);
                }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < m; j++)
                    {
                        var mid = (Q(i, j) + Q(i + 1, j + 1)) * 0.5f;
                        Face4(b, Q(i, j), Q(i + 1, j), Q(i + 1, j + 1), Q(i, j + 1), mid - V(0, 0, 0.045f) + V(0, side * 0.02f, 0), Shade(band[j], i % 2 == 1 ? 0.04f : -0.05f));
                    }
            }
            b.Lump(V(0, 0, 0.055f), V(0.045f, 0.05f, 0.02f), CockB, 500, 0, 0.1f);
        }

        /// <summary>Where a great clam hinges, on its stone, where its pearl lies, and how far it gapes shut, waiting and opened (radians).</summary>
        public static readonly Transform3D ClamHinge = new(Basis.Identity, new Vector3(0f, 0.25f, 0.22f));
        public static readonly Vector3 ClamHeart = new(0f, 0.305f, -0.08f);
        public const float ClamGape = 0.5f, ClamShut = 0.12f, ClamOpen = 1.05f;

        public static Mesh ClamLower => Made("clam_lower", b =>
        {
            b.Lump(V(0, 0.04f, 0), V(0.5f, 0.1f, 0.42f), Rock, 510, 1, 0.2f, 0.38f, 0.12f, n => n.Y > 0.8f ? Weed : Rock);
            using var _ = b.PushXf(ClamHinge);
            Valves(b, 511);
            b.Lump(V(0, -0.06f, -0.2f), V(0.2f, 0.05f, 0.15f), C("#9c7fd0"), 512, 1, 0.1f);
        });
        public static Mesh ClamUpper => Made("clam_upper", b => { using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, -1f, 1f)), Vector3.Zero))) Valves(b, 513); });

        /// <summary>Half of a great clam, the hinge at the origin, opening along -Z: five folds, a blue lip.</summary>
        static void Valves(MeshBuilder b, int seed)
        {
            const int n = 20, m = 5;
            const float R = 0.46f;
            Vector3 Q(int i, int j, bool inner)
            {
                float u = i / (float)n * 2f - 1f, a = u * 1.5f, t = j / (float)m, w = Mathf.Cos(u * Mathf.Pi * 2.5f), r = R * t * (1f + 0.09f * w * t) * (1f - 0.1f * u * u);
                float y = -0.17f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, Mathf.Pow(t, 0.75f) * 0.93f)) + 0.055f * w * t * t * (inner ? 1f : 0.8f) + (inner ? 0.02f : 0f);
                return V(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r);
            }
            foreach (bool inner in new[] { false, true })
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < m; j++)
                    {
                        var col = inner ? (j == m - 1 ? ClamLip : ClamI.Lerp(ClamLip, j == m - 2 ? 0.25f : 0f)) : Shade(ClamO, 0.1f * (j % 2));
                        Face4(b, Q(i, j, inner), Q(i + 1, j, inner), Q(i + 1, j + 1, inner), Q(i, j + 1, inner), inner ? Vector3.Up : Vector3.Down, Shade(col, (H(seed, i * 9 + j) - 0.5f) * 0.06f));
                    }
            for (int i = 0; i < n; i++)
            {
                var p = Q(i, m, false);
                Face4(b, p, Q(i + 1, m, false), Q(i + 1, m, true), Q(i, m, true), V(p.X, 0.1f, p.Z), ClamLip.Lightened(0.15f));
            }
        }

        /// <summary>Black with green on one side and plum on the other, a light on top.</summary>
        static void BlackPearl(MeshBuilder b, Vector3 c, float r) => b.Blob(c, _ => r, BPearl, 12, 18, d =>
            BPearl.Lerp(d.X > 0f ? BPearlG : BPearlM, 0.15f + 0.5f * Mathf.Abs(d.X)).Lerp(new Color(0.9f, 0.95f, 1f), Mathf.Max(0f, d.Y - 0.55f) * 0.9f));

        // ---- winterberries

        /// <summary>Always there: bare upright twigs out of the snow.</summary>
        static void HollyTwigs(MeshBuilder b)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = 0.05f + 0.035f * i, h = 0.95f + 0.25f * H(17, i) - 0.03f * i;
                Vector3 f = D(a) * r * 0.4f, t = D(a) * r * 1.3f + Y(h), m = f.Lerp(t, 0.5f) + D(a) * 0.04f;
                Stalk(b, new[] { f, m, t }, new[] { 0.02f, 0.014f, 0.006f }, Twig, 4, 520 + i);
                for (int k = 0; k < 2; k++)
                {
                    var q = m.Lerp(t, 0.2f + 0.4f * k);
                    Stalk(b, new[] { q, q + D(a + (k == 1 ? 1.1f : -1.1f)) * 0.15f + Y(0.15f) }, new[] { 0.01f, 0.005f }, Twig, 4, 540 + i * 2 + k);
                }
            }
            b.Lump(Y(0.02f), V(0.42f, 0.09f, 0.40f), Snow, 560, 1, 0.14f);
        }

        /// <summary>Berries thick on the twigs of one side (out along -Z): what one picks.</summary>
        static void WinterSpray(MeshBuilder b)
        {
            for (int j = 0; j < 3; j++)
            {
                float x = (j - 1) * 0.17f, lean = new[] { -0.12f, 0.02f, 0.14f }[j];
                Vector3 f = V(x * 0.5f, -0.30f, 0.05f), t = V(x + lean, 0.30f, -0.02f);
                Stalk(b, new[] { f, f.Lerp(t, 0.5f), t }, new[] { 0.012f, 0.01f, 0.005f }, Twig, 4, 570 + j);
                for (int k = 0; k < 9; k++) b.Lump(f.Lerp(t, 0.22f + 0.095f * k) + D(k * 2.4f + j) * 0.035f, 0.034f, WBerry.Lerp(WBerryL, H(18, j * 9 + k)), 580 + j * 9 + k, 0, 0.05f);
                b.Lump(t + Y(0.02f), V(0.045f, 0.025f, 0.045f), Snow, 610 + j, 0, 0.1f);
            }
        }

        static void Winterberries(MeshBuilder b)
        {
            for (int j = 0; j < 3; j++)
            {
                float x = (j - 1) * 0.085f, z = new[] { 0f, -0.02f, 0.01f }[j];
                Vector3 f = V(x * 0.15f, 0, 0), t = V(x, j == 1 ? 0.30f : 0.27f, z);
                Stalk(b, new[] { f, f.Lerp(t, 0.5f) + V(x * 0.1f, 0, 0), t }, new[] { 0.009f, 0.008f, 0.004f }, Twig, 4, 620 + j);
                for (int k = 0; k < 7; k++) b.Lump(f.Lerp(t, 0.42f + 0.09f * k) + D(k * 2.4f + j) * 0.024f, 0.024f, WBerry.Lerp(WBerryL, H(19, j * 7 + k)), 630 + j * 7 + k, 0, 0.05f);
            }
            b.RoundBox(Y(0.055f), V(0.05f, 0.022f, 0.03f), 0.008f, RopeC, 1);
        }

        // ---- glow crystals

        static ShaderMaterial amberGlow;
        /// <summary>Warm, where the caves' own crystals are cold: one sees from across a room which to go for.</summary>
        static ShaderMaterial AmberGlow
        {
            get
            {
                if (amberGlow != null) return amberGlow;
                amberGlow = new ShaderMaterial { Shader = Mat.ToonShader };
                amberGlow.SetShaderParameter(Names.Of("rim"), 0.3f);
                amberGlow.SetShaderParameter(Names.Of("emission"), Amber * 0.75f);
                return amberGlow;
            }
        }

        /// <summary>A six-sided crystal with a pointed tip.</summary>
        static void Prism(MeshBuilder b, Vector3 foot, Vector3 axis, float r, float ln)
        {
            axis = axis.Normalized();
            Vector3 x = axis.Cross(V(0.3f, 0.1f, 1f)).Normalized(), y = axis.Cross(x), tip = foot + axis * ln;
            Vector3 Side(int i) => x * Mathf.Cos(Mathf.Tau * i / 6f) + y * Mathf.Sin(Mathf.Tau * i / 6f);
            var tone = new[] { Amber, AmberL, Amber, AmberD, Amber, AmberL };
            for (int i = 0; i < 6; i++)
            {
                Vector3 s0 = Side(i), s1 = Side(i + 1), up = foot + axis * ln * 0.74f;
                Face4(b, foot + s0 * r * 0.85f, foot + s1 * r * 0.85f, up + s1 * r, up + s0 * r, s0 + s1, tone[i]);
                Face(b, up + s0 * r, up + s1 * r, tip, s0 + s1 + axis * 0.5f, tone[i].Lightened(0.25f));
            }
        }

        static void GlowCrystal(MeshBuilder b)
        {
            b.Lump(Y(0.03f), V(0.15f, 0.055f, 0.12f), C("#5b6478"), 650, 1, 0.2f);
            b.Use(AmberGlow);
            Prism(b, V(0, 0.04f, 0), V(0.05f, 1f, -0.02f), 0.052f, 0.30f); Prism(b, V(0.055f, 0.04f, 0.01f), V(0.55f, 1f, 0.1f), 0.036f, 0.20f);
            Prism(b, V(-0.055f, 0.04f, 0), V(-0.5f, 1f, -0.1f), 0.038f, 0.22f); Prism(b, V(0, 0.04f, -0.06f), V(0.1f, 0.8f, -0.7f), 0.028f, 0.14f);
            b.Use(Mat.Toon);
        }

        // ---- edelweiss

        /// <summary>The woolly star: long petals under short ones, yellow buttons in the middle.</summary>
        static void Star(MeshBuilder b, Vector3 c, float r, int seed, float tipX, float tipZ)
        {
            using var _ = b.PushXf(At(c, 1f, new Basis(Vector3.Right, tipX) * new Basis(Vector3.Back, tipZ)));
            for (int i = 0; i < 7; i++) b.Blade(D(i * Mathf.Tau / 7f + seed) * r * 0.12f, D(i * Mathf.Tau / 7f + seed) * r * (i % 2 == 1 ? 1f : 0.85f) + Y(r * 0.08f), r * 0.2f, WoolD, 0.1f, 2, Wool);
            for (int i = 0; i < 5; i++) b.Blade(D(i * Mathf.Tau / 5f + seed + 0.4f) * r * 0.1f + Y(r * 0.08f), D(i * Mathf.Tau / 5f + seed + 0.4f) * r * 0.55f + Y(r * 0.2f), r * 0.17f, Wool, 0.1f);
            b.Lump(Y(r * 0.17f), r * 0.15f, EdHeart, seed * 3, 0, 0.1f);
            for (int i = 0; i < 5; i++) b.Lump(D(i * Mathf.Tau / 5f) * r * 0.22f + Y(r * 0.14f), r * 0.1f, EdHeart, seed * 5 + i, 0, 0.1f);
        }

        /// <summary>On its cushion of moss on a stone, so the white stars show against snow and rock.</summary>
        static void EdelweissGrown(MeshBuilder b)
        {
            b.Lump(Y(0.03f), V(0.30f, 0.10f, 0.26f), Rock, 660, 1, 0.2f);
            b.Lump(Y(0.09f), V(0.25f, 0.085f, 0.21f), Moss, 661, 1, 0.16f);
            int i = 0;
            foreach (var (x, z, h) in new[] { (0f, 0f, 0.17f), (0.13f, 0.05f, 0.12f), (-0.13f, 0.04f, 0.13f), (0.06f, -0.12f, 0.10f), (-0.07f, -0.11f, 0.11f) })
            {
                Vector3 f = V(x * 0.8f, 0.13f, z * 0.8f), t = V(x * 1.2f, 0.13f + h, z * 1.2f);
                Stalk(b, new[] { f, t }, new[] { 0.012f, 0.01f }, EdLeaf, 4, 670 + i);
                for (int k = 0; k < 3; k++) b.Blade(f, f + D(k * 2.1f + i) * 0.1f + Y(0.05f), 0.022f, EdLeaf);
                Star(b, t, i > 0 ? 0.105f : 0.125f, i + 1, -0.5f - z * 2f, x * 1.8f);
                i++;
            }
        }

        static void Edelweiss(MeshBuilder b)
        {
            int i = 0;
            foreach (var (x, h, r) in new[] { (0f, 0.25f, 0.085f), (0.085f, 0.17f, 0.068f), (-0.085f, 0.18f, 0.068f) })
            {
                var t = V(x, h, -0.01f);
                Stalk(b, new[] { V(x * 0.15f, 0, 0), V(x * 0.6f, h * 0.6f, 0), t }, new[] { 0.008f, 0.008f, 0.007f }, EdLeaf, 4, 680 + i);
                Star(b, t, r, i + 1, -1.1f, 0f);
                b.Blade(V(x * 0.3f, h * 0.35f, 0), V(x * 0.3f + (i != 2 ? 0.07f : -0.07f), h * 0.35f + 0.05f, 0), 0.018f, EdLeaf);
                i++;
            }
            b.RoundBox(Y(0.05f), V(0.045f, 0.018f, 0.03f), 0.006f, Ribbon, 1);
        }
    }
}
