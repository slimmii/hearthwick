// What trading looks like, sketched in tools/blender_sketch/trade.py: the traders' wagons (a bed on two pairs of spoked
// wheels, a board wall behind, an arched canvas in stripes with a scalloped edge, goods on a stepped shelf, shafts to
// pull it by and a round sign on an iron bracket) and the things one finds to sell: a ripe (red) cabbage, a ripe pumpkin, an
// apple, an oyster on its stone, a piece of mother-of-pearl, a pearl. And a coin.
// What else there is to find is in TradeMeshes.Finds.cs, the other wagons in TradeMeshes.Wagons.cs.
// Game metres, y up; a wagon's counter looks along -Z (Model/TraderSpots.cs: its frame). The oyster is in two parts: the
// upper shell is hinged at OysterHinge and turned up by its gape.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Trade.Model;

namespace Hearthwick.Trade
{
    public static partial class TradeMeshes
    {
        static Color C(string hex) => Palette.Hex(hex);
        static Color Shade(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);
        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Vector3 D(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));
        static Vector2 P(float r, float y) => new(r, y);
        static Transform3D At(Vector3 c, float s = 1f, Basis? turn = null) => new((turn ?? Basis.Identity).Scaled(Vector3.One * s), c);

        static readonly Color Wood = Palette.Wood, WoodD = Palette.WoodDark, WoodL = Palette.WoodLight, Iron = Palette.Iron;
        static readonly Color CabD = C("#4f9a4a"), RedLeaf = C("#5f8a78"), RedD = C("#5d3a78"), Red = C("#8e4a94"), RedL = C("#b76bb0"), RedV = C("#e3b4d8"), Pump = C("#f08a2c"), PumpD = C("#d66a1c"), Stem = C("#6b8a3a");
        static readonly Color AppleR = C("#e0453a"), AppleL = C("#f2b04a"), Leaf = C("#5fae4b");
        static readonly Color ShellO = C("#8f8a92"), ShellD = C("#5f5a68"), NacreA = C("#f6e6ea"), NacreB = C("#bfe3e0"), NacreC = C("#d9c4ea");
        static readonly Color PearlC = C("#fffaf2"), PearlRose = C("#f3d3d2"), PearlCool = C("#cfdde6"), PearlLow = C("#b7a6bd"), Gold = C("#f2c14e"), GoldD = C("#c98f2c"), Rock = C("#7f9197"), Weed = C("#6f9a78"), Snow = C("#f4f8fc");

        static readonly Dictionary<string, ArrayMesh> made = new();
        static ArrayMesh Made(string id, Action<MeshBuilder> build)
        {
            if (made.TryGetValue(id, out var m)) return m;
            var b = new MeshBuilder();
            build(b);
            return made[id] = b.ToMesh();
        }
        static Node3D Stand(string name, Mesh mesh)
        {
            var n = new Node3D { Name = name };
            n.AddChild(new MeshInstance3D { Mesh = mesh });
            return n;
        }

        // ------------------------------------------------------------------ what one finds

        /// <summary>As it goes into the bag, standing on y = 0.</summary>
        public static Node3D NewApple() => Stand("Apple", Made("apple", b => Apple(b, Vector3.Zero)));
        public static Node3D NewCabbage() => Stand("Cabbage", Made("cabbage_cut", b => Cabbage(b, Vector3.Zero, 1f, 1, false)));
        public static Node3D NewPumpkin() => Stand("Pumpkin", Made("pumpkin_cut", b => Pumpkin(b, Vector3.Zero, 1f, 3, false)));
        public static Node3D NewNacre() => Stand("Nacre", Made("nacre", b => Nacre(b, Vector3.Zero)));
        public static Node3D NewPearl() => Stand("Pearl", Made("pearl", b => Pearl(b, V(0, 0.045f, 0), 0.045f)));
        public static Node3D NewCoin() => Stand("Coin", Made("coin", b => { using (b.PushXf(At(V(0, 0.13f, 0), 1f, new Basis(Vector3.Right, Mathf.DegToRad(-80f))))) Coin(b); }));
        /// <summary>As it grows, in its leaves.</summary>
        public static Mesh GrowingCabbage => Made("cabbage", b => Cabbage(b, Vector3.Zero, 1f, 1, true));
        public static Mesh GrowingPumpkin => Made("pumpkin", b => Pumpkin(b, Vector3.Zero, 1f, 3, true));

        /// <summary>A ripe one is red: it stands out between the green ones of its row from across the field.</summary>
        static void Cabbage(MeshBuilder b, Vector3 c, float s, int seed, bool leaves)
        {
            using var _ = b.PushXf(At(c, s));
            if (leaves)
            {
                b.Petals(V(0, 0.02f, 0), 0.42f, 6, RedLeaf, null, 0.30f, 0.2f, 1.15f);
                b.Petals(V(0, 0.05f, 0), 0.34f, 6, RedD, null, 0.62f, 0.75f, 1.15f);
            }
            b.Petals(V(0, 0.07f, 0), 0.26f, 5, Red, null, 1.05f, 0.3f, 1.2f);
            b.Lump(V(0, 0.19f, 0), V(0.19f, 0.17f, 0.19f), Red.Lerp(RedL, 0.5f), seed, 1, 0.09f);
            b.Lump(V(0.01f, 0.30f, 0), V(0.11f, 0.07f, 0.10f), RedV, seed + 1, 0, 0.1f);
        }

        static void Pumpkin(MeshBuilder b, Vector3 c, float s, int seed, bool leaves)
        {
            using var _ = b.PushXf(At(c, s));
            b.Turned(Vector3.Zero, new[] { P(0, 0), P(0.18f, 0.01f), P(0.30f, 0.10f), P(0.32f, 0.21f), P(0.25f, 0.33f), P(0.08f, 0.37f), P(0, 0.34f) }, Pump, 12, 0.3f, seed,
                i => i < 2 ? PumpD : Pump, j => j % 2 == 0 ? 1f : 0.86f);
            b.Limb(new[] { V(0, 0.33f, 0), V(0.02f, 0.43f, 0.01f), V(0.09f, 0.50f, 0.03f) }, new[] { 0.05f, 0.035f, 0.028f }, Stem, 5, 0.45f, seed, null, Stem.Lightened(0.3f));
            if (!leaves) return;
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + 0.4f; b.Blade(D(a) * 0.22f + V(0, 0.02f, 0), D(a) * 0.6f + V(0, 0.06f, 0), 0.16f, CabD, 0.3f, 2, null, 0.2f); }
            var t = new Vector3[8]; var r = new float[8];
            for (int k = 0; k < 8; k++) { t[k] = V(0.06f, 0.42f - 0.012f * k, 0) + D(1.2f + k * 0.9f) * (0.05f + 0.012f * k); r[k] = k < 7 ? 0.012f : 0.004f; }
            b.Limb(t, r, Stem, 4, 0.45f, seed);
        }

        static void Apple(MeshBuilder b, Vector3 c, float s = 1f, int seed = 5)
        {
            using var _ = b.PushXf(At(c, s));
            b.Turned(Vector3.Zero, new[] { P(0, 0.012f), P(0.045f, 0), P(0.092f, 0.035f), P(0.105f, 0.085f), P(0.085f, 0.135f), P(0.045f, 0.15f), P(0, 0.125f) }, AppleR, 9, 0.3f, seed,
                i => i < 2 ? AppleR.Lerp(AppleL, 0.5f) : AppleR);
            b.Limb(new[] { V(0, 0.125f, 0), V(0.008f, 0.185f, 0.004f) }, new[] { 0.009f, 0.012f }, WoodD, 4, 0.45f, seed);
            b.Blade(V(0.006f, 0.16f, 0), V(0.09f, 0.19f, 0.03f), 0.028f, Leaf, 0.2f, 2, null, 0.2f);
        }

        /// <summary>Not plain white: rosy on one side, cool on the other, darker underneath, or it is a hole in the paper it is shown on.</summary>
        static void Pearl(MeshBuilder b, Vector3 c, float r) => b.Blob(c, _ => r, PearlC, 10, 16, d =>
            PearlC.Lerp(d.X > 0f ? PearlRose : PearlCool, 0.15f + 0.45f * Mathf.Abs(d.X)).Lerp(PearlLow, Mathf.Clamp(0.25f - 0.75f * d.Y, 0f, 0.85f)));

        static void Coin(MeshBuilder b)
        {
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.12f, 0), P(0.13f, 0.008f), P(0.13f, 0.022f), P(0.12f, 0.03f), P(0.105f, 0.03f), P(0.10f, 0.024f), P(0, 0.024f) }, Gold, 20);
            for (int k = 0; k < 5; k++)
            {
                var d = D(Mathf.Tau * k / 5f);
                b.Blade(V(0, 0.026f, 0) + d * 0.012f, d * 0.075f + V(0, 0.026f, 0), 0.016f, GoldD, 0.02f, 2, GoldD, 0.1f);
            }
        }

        // ---- the oyster

        const float OR = 0.19f, OFan = 1.45f;
        /// <summary>Where its shells hinge, on its stone.</summary>
        public static readonly Transform3D OysterHinge = new(new Basis(Vector3.Up, Mathf.DegToRad(18f)), new Vector3(0f, 0.205f, 0.10f));
        /// <summary>Where the pearl (or the piece of shell) lies in it, and how far it gapes shut and opened (radians).</summary>
        public static Vector3 OysterHeart => OysterHinge * new Vector3(0f, 0.012f, -0.115f);
        public const float OysterShut = 0.14f, OysterOpen = 1.15f;

        /// <summary>The stone with the lower shell; the upper shell, the hinge at its origin.</summary>
        public static Mesh OysterLower => Made("oyster_lower", b =>
        {
            b.Lump(V(0, 0.05f, 0.02f), V(0.27f, 0.11f, 0.23f), Rock, 21, 1, 0.2f, 0.38f, 0.12f, n => n.Y > 0.75f ? Weed : Rock);
            using (b.PushXf(OysterHinge))
            {
                Shell(b, 21);
                b.Lump(V(0, -0.028f, -0.10f), V(0.085f, 0.018f, 0.07f), C("#e7b9b4"), 25, 1, 0.1f);
            }
        });
        public static Mesh OysterUpper => Made("oyster_upper", b => { using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, -1f, 1f)), V(0, 0.006f, 0)))) Shell(b, 22); });

        /// <summary>A point of an oyster's shell, the hinge at the origin, opening along -Z: rough outside, smooth inside.</summary>
        static Vector3 Valve(float u, float v, bool inner)
        {
            float a = u * OFan, rad = OR * v * (1.12f - 0.22f * u * u + 0.10f * Mathf.Sin(u * 5.1f + 0.8f));
            float y = -0.062f * Mathf.Sin(Mathf.Pi * Mathf.Pow(v, 0.7f)) * (1f - 0.3f * u * u);
            y = inner ? y * 0.72f + 0.008f * (1f - v) : y + 0.016f * Mathf.Sin(v * 17f + u * 3f) * v;
            return new Vector3(Mathf.Sin(a) * rad, y, -Mathf.Cos(a) * rad);
        }

        static void Face(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 toward, Color c)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-13f) return;
            n = n.Normalized();
            if (n.Dot(toward) < 0f) n = -n;
            b.Tri(b.Vert(p0, n, c, Vector2.Zero), b.Vert(p1, n, c, Vector2.Zero), b.Vert(p2, n, c, Vector2.Zero));
        }
        static void Face4(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 toward, Color c) { Face(b, p0, p1, p2, toward, c); Face(b, p0, p2, p3, toward, c); }

        static void Shell(MeshBuilder b, int seed)
        {
            const int U = 10, W = 5;
            foreach (bool inner in new[] { false, true })
                for (int j = 0; j < W; j++)
                    for (int i = 0; i < U; i++)
                    {
                        float u = (i + 0.5f) / U * 2f - 1f, v = (j + 0.5f) / W;
                        var col = inner ? NacreC.Lerp(NacreA, v).Lerp(NacreB, 0.5f + 0.5f * Mathf.Sin(u * 4f + v * 5f)) : ShellD.Lerp(ShellO, 0.3f + 0.7f * (j % 2));
                        col = Shade(col, (H(seed, j * 41 + i + (inner ? 900 : 0)) - 0.5f) * (inner ? 0.05f : 0.14f));
                        Vector3 Q(int di, int dj) => Valve((i + di) / (float)U * 2f - 1f, (j + dj) / (float)W, inner);
                        Face4(b, Q(0, 0), Q(1, 0), Q(1, 1), Q(0, 1), inner ? Vector3.Up : Vector3.Down, col);
                    }
            for (int i = 0; i < U; i++)
            {
                float u0 = i / (float)U * 2f - 1f, u1 = (i + 1) / (float)U * 2f - 1f;
                var p = Valve(u0, 1f, false);
                Face4(b, p, Valve(u1, 1f, false), Valve(u1, 1f, true), Valve(u0, 1f, true), V(p.X, 0.1f, p.Z), NacreA);
            }
        }

        /// <summary>A piece of mother-of-pearl: an oyster's shell standing on its edge, its pearly side to the front.</summary>
        static void Nacre(MeshBuilder b, Vector3 c, float s = 1f)
        {
            using var _ = b.PushXf(At(c, s, new Basis(Vector3.Up, Mathf.Pi) * new Basis(Vector3.Right, Mathf.DegToRad(72f))));
            Shell(b, 33);
        }

        // ------------------------------------------------------------------ the wagons

        const float L = 2.5f, BedY = 0.66f, BackZ = 0.56f, FrontZ = -0.5f, Lo = BedY + 0.35f, Hi = BedY + 0.67f;
        /// <summary>Where the lantern hangs.</summary>
        public static readonly Vector3 LanternAt = new(1.0f, 1.66f, FrontZ - 0.1f);

        /// <summary>A trader's wagon with their goods on it.</summary>
        public static Mesh Wagon(string trader) => Made("wagon_" + trader, trader switch
        {
            Market.Grocer => Grocer, Market.Jeweller => Jeweller, Market.Innkeeper => Innkeeper, Market.Merchant => Merchant, _ => Apothecary,
        });

        static void Wheel(MeshBuilder b, float x, float z)
        {
            const float r = 0.44f, ri = r - 0.095f, hz = 0.0425f;
            const int n = 16;
            using var _ = b.PushXf(V(x, r, z));
            Vector3 Q(int k, float rr, float zz) => V(Mathf.Cos(Mathf.Tau * k / n) * rr, Mathf.Sin(Mathf.Tau * k / n) * rr, zz);
            for (int i = 0; i < n; i++)   // the rim, mitred felloes
            {
                var c = i % 2 == 1 ? Wood : Wood.Darkened(0.07f);
                foreach (float s in new[] { -hz, hz }) Face4(b, Q(i, ri, s), Q(i + 1, ri, s), Q(i + 1, r, s), Q(i, r, s), V(0, 0, s), c);
                Face4(b, Q(i, r, -hz), Q(i + 1, r, -hz), Q(i + 1, r, hz), Q(i, r, hz), Q(i, 1f, 0), Iron.Darkened(0.1f));
                Face4(b, Q(i, ri, -hz), Q(i + 1, ri, -hz), Q(i + 1, ri, hz), Q(i, ri, hz), -Q(i, 1f, 0), c.Darkened(0.15f));
            }
            for (int i = 0; i < 7; i++) { float a = Mathf.Tau * i / 7f + 0.2f; b.Beam(Vector3.Zero, V(Mathf.Cos(a) * (r - 0.06f), Mathf.Sin(a) * (r - 0.06f), 0), 0.05f, 0.045f, WoodL); }
            b.Cylinder(V(0, 0, -0.08f), V(0, 0, 0.08f), 0.085f, 0.085f, WoodD, 10);
            b.Cylinder(V(0, 0, -0.105f), V(0, 0, -0.08f), 0.04f, 0.05f, Iron, 8);
        }

        static void Cart(MeshBuilder b, Color c1, Color c2, Color trim, bool snow)
        {
            const float x1 = L / 2f;
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { FrontZ - 0.06f, BackZ + 0.1f }) Wheel(b, s * 0.82f, z);
                b.Beam(V(s * 0.82f, 0.44f, FrontZ), V(s * 0.82f, 0.44f, BackZ + 0.1f), 0.08f, 0.08f, WoodD);
                b.RoundBox(V(s * 0.82f, 0.55f, 0.03f), V(0.14f, 0.16f, 0.9f), 0.02f, WoodD, 2);
            }
            b.RoundBox(V(0, BedY, 0.03f), V(L, 0.12f, 1.16f), 0.035f, Wood, 2);                                    // the bed
            for (int i = 0; i < 6; i++)                                                                            // its front, painted boards
                b.RoundBox(V(-x1 + L / 12f + i * L / 6f, BedY + 0.17f, FrontZ - 0.035f), V(L / 6f - 0.012f, 0.27f, 0.05f), 0.015f, i % 2 == 1 ? trim : trim.Lightened(0.12f), 2);
            b.RoundBox(V(0, BedY + 0.33f, FrontZ - 0.04f), V(L + 0.12f, 0.06f, 0.14f), 0.025f, WoodL, 2);          // the counter's lip
            for (int i = 0; i < 8; i++)                                                                            // the back wall
                b.RoundBox(V(-x1 + L / 16f + i * L / 8f, 1.37f, BackZ), V(L / 8f - 0.008f, 1.35f, 0.05f), 0.015f, Shade(Wood, (H(51, i) - 0.5f) * 0.14f), 1);
            b.RoundBox(V(0, BedY + 0.2f, -0.22f), V(L - 0.06f, 0.3f, 0.52f), 0.02f, Wood, 2);                      // the stepped shelf
            b.RoundBox(V(0, BedY + 0.36f, 0.28f), V(L - 0.06f, 0.62f, 0.5f), 0.02f, Wood.Darkened(0.08f), 2);
            foreach (int s in new[] { -1, 1 })                                                                     // the posts
            {
                float x = s * (x1 - 0.02f);
                b.RoundBox(V(x, 1.38f, FrontZ + 0.02f), V(0.1f, 1.4f, 0.1f), 0.03f, WoodD, 2);
                b.RoundBox(V(x, 1.38f, BackZ), V(0.1f, 1.4f, 0.1f), 0.03f, WoodD, 2);
                b.Beam(V(x, 1.05f, FrontZ), V(x, 1.05f, BackZ), 0.05f, 0.09f, WoodD);
            }
            // the canvas: an arch over z, striped along x, its edges low and scalloped
            const float z0 = FrontZ - 0.32f, z1 = BackZ + 0.16f, top = 0.5f, ey = 1.95f, half = (z1 - z0) / 2f, zc = (z0 + z1) / 2f;
            const int n = 8, arc = 8;
            const float sw = (L + 0.3f) / n;
            Vector3 Cv(float x, int k, float o) { float a = Mathf.Pi * k / arc; return V(x, ey + Mathf.Sin(a) * (top + o), zc - Mathf.Cos(a) * (half + o)); }
            for (int i = 0; i < n; i++)
            {
                float xa = -(L + 0.3f) / 2f + i * sw, xb = xa + sw;
                var col = i % 2 == 0 ? c1 : c2;
                for (int k = 0; k < arc; k++)
                {
                    var cc = Shade(col, (H(61, i * 9 + k) - 0.5f) * 0.04f);
                    var outward = (Cv(0, k, 0f) + Cv(0, k + 1, 0f)) * 0.5f - V(0, ey, zc);
                    Face4(b, Cv(xa, k, 0.02f), Cv(xb, k, 0.02f), Cv(xb, k + 1, 0.02f), Cv(xa, k + 1, 0.02f), outward, cc);
                    Face4(b, Cv(xa, k, -0.03f), Cv(xb, k, -0.03f), Cv(xb, k + 1, -0.03f), Cv(xa, k + 1, -0.03f), -outward, cc.Darkened(0.12f));
                }
                foreach (float zz in new[] { z0, z1 })
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi), V((xa + xb) / 2f, ey + 0.01f, zz)))) b.Ellipsoid(Vector3.Zero, V(sw / 2f, 0.15f, 0.028f), col, 4, 12, 0f);
            }
            foreach (int s in new[] { -1, 1 })
                for (int k = 0; k < arc; k++) b.Beam(Cv(s * (L + 0.3f) / 2f, k, 0.035f), Cv(s * (L + 0.3f) / 2f, k + 1, 0.035f), 0.06f, 0.06f, WoodL);
            if (snow) for (int i = 0; i < 9; i++) b.Lump(V(-1.2f + i * 0.3f, ey + top, zc + (H(71, i) - 0.5f) * 0.15f), V(0.25f, 0.1f + 0.04f * H(72, i), 0.40f), Snow, 73 + i, 1, 0.14f);
            foreach (float z in new[] { -0.22f, 0.28f })                                                           // the shafts to pull it by
                b.Limb(new[] { V(x1 - 0.1f, BedY, z), V(x1 + 0.45f, BedY - 0.18f, z * 0.9f), V(x1 + 1.0f, 0.05f, z * 0.8f) }, new[] { 0.045f, 0.042f, 0.036f }, WoodL, 6, 0.45f, 81, null, WoodL);
            b.Beam(V(x1 + 0.72f, 0.33f, -0.2f), V(x1 + 0.72f, 0.33f, 0.25f), 0.05f, 0.05f, WoodD);
            // the lantern
            float lx = LanternAt.X, ly = LanternAt.Y - 0.1f, lz = LanternAt.Z;
            b.Beam(V(lx, ly + 0.34f, lz), V(lx, ly + 0.2f, lz), 0.014f, 0.014f, Iron);
            b.Cylinder(V(lx, ly, lz), V(lx, ly + 0.03f, lz), 0.08f, 0.08f, Iron, 8);
            b.Cylinder(V(lx, ly + 0.17f, lz), V(lx, ly + 0.23f, lz), 0.09f, 0.02f, Iron, 8);
            b.Cylinder(V(lx, ly + 0.03f, lz), V(lx, ly + 0.17f, lz), 0.06f, 0.06f, Palette.Glass, 8);
        }

        /// <summary>The round sign on its bracket, at the front's corner: the same on both sides.</summary>
        static void Sign(MeshBuilder b, Action emblem)
        {
            const float x = -L / 2f, z = FrontZ - 0.03f;
            b.Beam(V(x, 1.78f, z), V(x - 0.62f, 1.78f, z), 0.035f, 0.035f, Iron);
            b.Beam(V(x, 1.5f, z), V(x - 0.3f, 1.77f, z), 0.025f, 0.025f, Iron);
            foreach (float dx in new[] { -0.22f, -0.5f }) b.Beam(V(x + dx, 1.77f, z), V(x + dx, 1.65f, z), 0.014f, 0.014f, Iron);
            using var _ = b.PushXf(V(x - 0.36f, 1.42f, z));
            b.Cylinder(V(0, 0, -0.03f), V(0, 0, 0.03f), 0.27f, 0.27f, WoodD, 18);
            b.Cylinder(V(0, 0, -0.04f), V(0, 0, 0.04f), 0.23f, 0.23f, C("#fbf3e0"), 18);
            foreach (float yaw in new[] { 0f, 180f }) using (b.PushXf(Vector3.Zero, yaw)) emblem();
        }

        static void Crate(MeshBuilder b, float x, float y, float z, float w = 0.62f, float d = 0.4f)
        {
            b.RoundBox(V(x, y + 0.02f, z), V(w, 0.04f, d), 0.01f, WoodL, 1);
            foreach (int s in new[] { -1, 1 })
            {
                b.RoundBox(V(x, y + 0.09f, z + s * d / 2f), V(w, 0.14f, 0.03f), 0.01f, WoodL, 1);
                b.RoundBox(V(x + s * w / 2f, y + 0.09f, z), V(0.03f, 0.14f, d), 0.01f, WoodL.Darkened(0.08f), 1);
            }
        }

        static void Grocer(MeshBuilder b)
        {
            Cart(b, C("#5c9c58"), C("#fbf3e0"), C("#4f8a56"), true);
            foreach (float x in new[] { -0.82f, 0.02f, 0.84f }) Crate(b, x, Lo, -0.22f);
            for (int i = 0; i < 12; i++) Apple(b, V(-1.02f + i % 4 * 0.135f + 0.03f * (i / 8), Lo + 0.06f + 0.1f * (i / 8), -0.32f + i / 4 % 2 * 0.17f), 0.78f, 101 + i);
            for (int i = 0; i < 3; i++) Cabbage(b, V(-0.17f + i * 0.19f, Lo + 0.02f, -0.22f + (i % 2 == 1 ? 0.05f : -0.03f)), 0.62f, 120 + i, false);
            var carrot = C("#f08a3c");
            for (int i = 0; i < 8; i++)
            {
                float x = 0.6f + i * 0.065f;
                b.Limb(new[] { V(x, Lo + 0.1f, -0.34f), V(x, Lo + 0.13f, -0.14f) }, new[] { 0.026f, 0.006f }, carrot, 6, 0.45f, 130 + i, carrot);
                b.Blade(V(x, Lo + 0.1f, -0.35f), V(x + 0.02f, Lo + 0.2f, -0.43f), 0.022f, Leaf, 0.1f);
            }
            Pumpkin(b, V(-0.75f, Hi, 0.26f), 0.85f, 141, false); Pumpkin(b, V(-0.22f, Hi, 0.3f), 0.62f, 142, false);
            var jam = new[] { C("#f2b640"), C("#c0453a"), C("#f2b640") };
            for (int i = 0; i < 3; i++)
            {
                float x = 0.3f + i * 0.24f;
                b.Lathe(V(x, Hi, 0.28f), new[] { P(0, 0), P(0.085f, 0), P(0.1f, 0.03f), P(0.1f, 0.17f), P(0.07f, 0.2f), P(0.08f, 0.22f), P(0, 0.23f) }, jam[i], 12);
                b.Cylinder(V(x, Hi + 0.21f, 0.28f), V(x, Hi + 0.25f, 0.28f), 0.085f, 0.07f, C("#fbf3e0"), 10);
            }
            b.Lump(V(1.05f, Hi + 0.12f, 0.28f), V(0.15f, 0.17f, 0.14f), C("#d9c9a0"), 160, 1, 0.08f);   // a sack
            Sign(b, () => { using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, 1f, 0.35f)), V(0, -0.12f, -0.05f)))) Cabbage(b, Vector3.Zero, 0.62f, 170, false); });
        }

        static void Necklace(MeshBuilder b, float x, float y, float z)
        {
            b.Lathe(V(x, y, z), new[] { P(0, 0), P(0.1f, 0), P(0.1f, 0.02f), P(0.035f, 0.05f), P(0.04f, 0.1f), P(0.13f, 0.2f), P(0.12f, 0.26f), P(0.05f, 0.31f), P(0.045f, 0.39f), P(0, 0.4f) }, C("#3a2a55"), 14, 0.6f);
            for (int k = 0; k < 13; k++)
            {
                float t = k / 12f * 2f - 1f;
                b.Sphere(V(x + t * 0.105f, y + 0.17f + 0.12f * t * t, z - 0.078f + 0.045f * Mathf.Abs(t)), Mathf.Abs(t) > 0.1f ? 0.019f : 0.028f, PearlC, 6, 8);
            }
        }

        static void Scallop(MeshBuilder b, float x, float y, float z, float r, Color col)
        {
            const int n = 10;
            var hinge = V(x, y + 0.01f, z + r * 0.8f);
            Vector3 F(int k, float t) { float a = (k / (float)n - 0.5f) * 2.6f; return hinge + V(Mathf.Sin(a) * r * t, 0.3f * r * t * t + (k % 2 == 1 ? 0.008f : 0f), -Mathf.Cos(a) * r * 1.2f * t); }
            for (int i = 0; i < n; i++)
                foreach (var (t0, t1) in new[] { (0f, 0.6f), (0.6f, 1f) })
                    foreach (int s in new[] { 1, -1 }) Face4(b, F(i, t0), F(i + 1, t0), F(i + 1, t1), F(i, t1), V(0, s, 0), i % 2 == 1 ? col : col.Lightened(0.15f));
        }

        static void Jeweller(MeshBuilder b)
        {
            Color velvet = C("#4a2f6b"), box = C("#8a3f4f");
            Cart(b, C("#7a4a8c"), C("#f6e8d8"), C("#6a4080"), false);
            b.RoundBox(V(0, Lo + 0.012f, -0.24f), V(2.3f, 0.03f, 0.54f), 0.012f, velvet, 1); b.RoundBox(V(0, Hi + 0.012f, 0.28f), V(2.3f, 0.03f, 0.46f), 0.012f, velvet, 1);
            for (int i = 0; i < 9; i++)   // the velvet hangs over the lip in points
            {
                float x = -1.02f + i * 0.255f;
                Face4(b, V(x - 0.13f, Lo + 0.03f, FrontZ - 0.12f), V(x + 0.13f, Lo + 0.03f, FrontZ - 0.12f), V(x + 0.02f, Lo - 0.17f, FrontZ - 0.125f), V(x - 0.02f, Lo - 0.17f, FrontZ - 0.125f), Vector3.Forward, velvet);
                b.Sphere(V(x, Lo - 0.18f, FrontZ - 0.125f), 0.016f, Gold, 5, 8);
            }
            b.RoundBox(V(0, Lo + 0.02f, FrontZ - 0.04f), V(2.3f, 0.025f, 0.17f), 0.01f, velvet, 1);
            Scallop(b, -0.82f, Lo + 0.03f, -0.26f, 0.2f, C("#f7b5a6")); Scallop(b, 0.8f, Lo + 0.03f, -0.26f, 0.2f, C("#bfe3e0"));
            for (int k = 0; k < 5; k++) { float r = k > 0 ? 0.07f : 0f; Pearl(b, V(-0.82f + r * Mathf.Cos(k * 2.4f), Lo + (k == 0 ? 0.095f : 0.075f), -0.29f + r * Mathf.Sin(k * 2.4f)), 0.032f); }
            for (int k = 0; k < 3; k++) Pearl(b, V(0.76f + k * 0.05f, Lo + 0.08f, -0.3f + 0.03f * (k % 2)), 0.026f);
            Nacre(b, V(-0.36f, Lo + 0.03f, -0.2f), 1.1f); Nacre(b, V(-0.12f, Lo + 0.03f, -0.12f), 0.9f);
            const float sx = 0.32f, sz = -0.24f;                                                                   // the scales
            b.Cylinder(V(sx, Lo + 0.03f, sz), V(sx, Lo + 0.05f, sz), 0.11f, 0.09f, GoldD, 12);
            b.Beam(V(sx, Lo + 0.05f, sz), V(sx, Lo + 0.36f, sz), 0.025f, 0.025f, Gold); b.Beam(V(sx - 0.2f, Lo + 0.35f, sz), V(sx + 0.2f, Lo + 0.35f, sz), 0.02f, 0.02f, Gold);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (int q in new[] { -1, 1 }) b.Beam(V(sx + s * 0.2f, Lo + 0.35f, sz), V(sx + s * 0.2f + q * 0.07f, Lo + 0.16f, sz), 0.007f, 0.007f, Gold);
                b.Lathe(V(sx + s * 0.2f, Lo + 0.13f, sz), new[] { P(0, 0), P(0.06f, 0.01f), P(0.085f, 0.035f), P(0.075f, 0.035f), P(0, 0.015f) }, Gold, 12);
            }
            Necklace(b, -0.55f, Hi + 0.03f, 0.28f); Necklace(b, 0.6f, Hi + 0.03f, 0.28f);
            b.RoundBox(V(0.02f, Hi + 0.1f, 0.28f), V(0.42f, 0.15f, 0.26f), 0.03f, box, 2); b.RoundBox(V(0.02f, Hi + 0.2f, 0.3f), V(0.43f, 0.07f, 0.27f), 0.03f, box, 2);
            b.RoundBox(V(0.02f, Hi + 0.16f, 0.14f), V(0.06f, 0.07f, 0.02f), 0.008f, Gold, 1);
            Sign(b, () =>
            {
                var g = C("#45c8d8");
                var p = new[] { V(-0.15f, 0.05f, -0.05f), V(-0.085f, 0.13f, -0.05f), V(0.085f, 0.13f, -0.05f), V(0.15f, 0.05f, -0.05f), V(0, -0.15f, -0.05f) };
                var tone = new[] { 0.35f, 0.55f, 0.15f, -0.15f, -0.05f };
                for (int k = 0; k < 5; k++) Face(b, V(0, 0.035f, -0.095f), p[k], p[(k + 1) % 5], Vector3.Forward, Shade(g, tone[k]));
            });
        }
    }
}
