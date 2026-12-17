// What befriending looks like, sketched in tools/blender_sketch/gifts.py: the twelve gifts the town shops sell (a jar of
// plum jam, a honey cake, a silk ribbon on its spool, a silver ring in a velvet box, a beeswax candle in a brass dish, a
// folded woollen scarf, a carved bird whistle, a brass compass, a meat pie, a wheel of cheese with a wedge cut, a book of
// tales, a ship in a bottle), the parcel a gift is wrapped in when it changes hands, and the shop: a market stall with a
// sloping striped awning, a sign on it with a parcel painted on, bunting, a counter and two shelves with the wares, and
// parcels on a crate at its side. Game metres, y up; the stall's counter looks along -Z (Model/Shops.cs: a wagon's frame).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Friends.Model;

namespace Hearthwick.Friends
{
    public static class GiftMeshes
    {
        static Color C(string hex) => Palette.Hex(hex);
        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Vector3 D(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));
        static Vector2 P(float r, float y) => new(r, y);
        static readonly Vector3 Up = Vector3.Up;
        static Transform3D Turn(Vector3 at, Vector3 axis, float deg) => new(new Basis(axis, Mathf.DegToRad(deg)), at);
        static Transform3D Scale(Vector3 at, float s) => new(Basis.Identity.Scaled(Vector3.One * s), at);
        static Transform3D Scale(Vector3 at, Vector3 s) => new(Basis.FromScale(s), at);

        static readonly Color Wood = Palette.Wood, WoodD = Palette.WoodDark, WoodL = Palette.WoodLight, Iron = Palette.Iron, Ink = C("#2a2320");
        static readonly Color Gold = C("#f2c14e"), Cream = C("#fff6e4"), Rope = C("#b08a5a");
        static readonly Color Plum = C("#6b2a5a"), PlumL = C("#9a4a86"), Cloth = C("#d8473d");
        static readonly Color Cake = C("#d99a4a"), Glaze = C("#f2b640"), Almond = C("#f3dfb8");
        static readonly Color Silk = C("#e46f9a"), SilkD = C("#c24f7c"), Velvet = C("#2f3f8a"), VelvetD = C("#22306b"), Satin = C("#f4f0f6"), Silver = C("#d8dde6"), Gem = C("#5fc8e8");
        static readonly Color Wax = C("#f2c76a"), WaxL = C("#f8dc94"), Brass = C("#d9a53a"), BrassD = C("#a9792a"), Flame = C("#fff0a0"), FlameO = C("#ffa53a");
        static readonly Color WoolA = C("#c8453a"), WoolB = C("#f3e7cf"), WoolC = C("#4f8a5a");
        static readonly Color BirdW = C("#d9a66a"), BirdD = C("#a8743e"), BirdB = C("#3f7fc8");
        static readonly Color Crust = C("#e0a54a"), CrustD = C("#bf7f2e"), Gravy = C("#7a3f22");
        static readonly Color Chz = C("#f2c94c"), ChzD = C("#d9a534"), ChzIn = C("#fbe08a");
        static readonly Color Leather = C("#7a3f2a"), LeatherD = C("#5a2c1d"), Page = C("#f6ecd2");
        static readonly Color Sea = C("#3b8fc0"), Hull = C("#7a4a2a"), Sail = C("#fbf5e6");
        public static readonly Color Paper = C("#f4a6b8"), Ribbon = C("#fff4dc");

        static readonly Dictionary<string, ArrayMesh> made = new();
        static ArrayMesh Made(string id, Action<MeshBuilder> build)
        {
            if (made.TryGetValue(id, out var m)) return m;
            var b = new MeshBuilder();
            build(b);
            return made[id] = b.ToMesh();
        }

        /// <summary>The ship's bottle: see-through.</summary>
        static StandardMaterial3D glass;
        static StandardMaterial3D Glass => glass ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(0.86f, 0.95f, 0.98f, 0.36f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f,
            MetallicSpecular = 0.9f, RimEnabled = true, Rim = 0.5f, CullMode = BaseMaterial3D.CullModeEnum.Back,
        };

        /// <summary>A flat four-sided face, turned toward a direction (the sketch's faces have their normals recalculated).</summary>
        static void Face(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 toward, Color c)
        {
            var n = (p1 - p0).Cross(p3 - p0);
            if (n.LengthSquared() < 1e-14f) n = (p2 - p1).Cross(p0 - p1);
            if (n.LengthSquared() < 1e-14f) return;
            n = n.Normalized();
            if (n.Dot(toward) < 0f) n = -n;
            b.Quad(p0, p1, p2, p3, c, n);
        }

        /// <summary>Both sides of a thin sheet (bunting, sails).</summary>
        static void Sheet(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c)
        {
            var n = (p1 - p0).Cross(p3 - p0);
            if (n.LengthSquared() < 1e-14f) n = (p2 - p1).Cross(p0 - p1);
            n = n.Normalized();
            b.Quad(p0, p1, p2, p3, c, n);
            b.Quad(p0, p1, p2, p3, c.Darkened(0.08f), -n);
        }

        /// <summary>A ring lying flat round c (radius r, its rope tr thick).</summary>
        static void Ring(MeshBuilder b, Vector3 c, float r, float tr, Color col, int seg = 16, int tseg = 6)
        {
            var path = new Vector3[seg + 1];
            for (int i = 0; i <= seg; i++) path[i] = c + V(Mathf.Cos(Mathf.Tau * i / seg) * r, 0, Mathf.Sin(Mathf.Tau * i / seg) * r);
            b.Tube(path, tr, col, tseg, false);
        }

        // ------------------------------------------------------------------ the gifts, as they go into the bag

        /// <summary>A gift standing on y = 0 (the bag's pictures, the shop's wares), or null: no such gift.</summary>
        public static Node3D New(string id)
        {
            Action<MeshBuilder> build = id switch
            {
                Gifts.PlumJam => PlumJam, Gifts.HoneyCake => HoneyCake, Gifts.SilkRibbon => SilkRibbon, Gifts.SilverRing => SilverRing, Gifts.Candle => Candle,
                Gifts.Scarf => Scarf, Gifts.BirdWhistle => BirdWhistle, Gifts.Compass => Compass, Gifts.MeatPie => MeatPie, Gifts.Cheese => Cheese,
                Gifts.Book => Book, Gifts.ShipBottle => ShipInBottle, "parcel" => b => Parcel(b, 1f, Paper, Ribbon), _ => null,
            };
            if (build == null) return null;
            var n = new Node3D { Name = id };
            n.AddChild(new MeshInstance3D { Mesh = Made(id, build) });
            return n;
        }

        /// <summary>The wrapped parcel a gift travels in.</summary>
        public static Mesh ParcelMesh => Made("parcel", b => Parcel(b, 1f, Paper, Ribbon));

        static void PlumJam(MeshBuilder b)
        {
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.068f, 0), P(0.076f, 0.014f), P(0.077f, 0.135f), P(0.062f, 0.155f), P(0.062f, 0.17f), P(0, 0.17f) }, Plum, 18);
            b.Lathe(Vector3.Zero, new[] { P(0f, 0.182f), P(0.05f, 0.181f), P(0.068f, 0.172f), P(0.074f, 0.158f), P(0.09f, 0.128f), P(0.086f, 0.12f) }, Cloth, 18);
            for (int k = 0; k < 8; k++) b.Sphere(D(Mathf.Tau * k / 8f) * 0.04f + Up * 0.182f, 0.008f, C("#fff2e8"), 3, 6);
            Ring(b, V(0, 0.158f, 0), 0.066f, 0.005f, Rope, 18, 5);
            b.RoundBox(V(0, 0.068f, -0.075f), V(0.085f, 0.055f, 0.008f), 0.004f, Cream, 1);
            b.RoundBox(V(0, 0.068f, -0.079f), V(0.05f, 0.008f, 0.003f), 0.001f, PlumL, 1);
        }

        static void HoneyCake(MeshBuilder b)
        {
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.17f, 0), P(0.175f, 0.012f), P(0.15f, 0.018f), P(0, 0.016f) }, Cream, 24);
            b.Lathe(V(0, 0.016f, 0), new[] { P(0, 0), P(0.125f, 0), P(0.13f, 0.01f), P(0.13f, 0.075f), P(0, 0.078f) }, Cake, 22);
            b.Lathe(V(0, 0.016f, 0), new[] { P(0, 0.098f), P(0.09f, 0.096f), P(0.128f, 0.086f), P(0.137f, 0.07f), P(0.133f, 0.062f) }, Glaze, 22);
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.Tau * k / 9f + 0.2f, len = 0.02f + 0.025f * H(301, k);
                b.Capsule(D(a) * 0.134f + Up * (0.078f - len), D(a) * 0.134f + Up * 0.076f, 0.011f, Glaze, 6);
            }
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Tau * k / 3f + 0.5f;
                using (b.PushXf(Turn(D(a) * 0.045f + Up * 0.118f, Vector3.Up, -Mathf.RadToDeg(a)))) b.Ellipsoid(Vector3.Zero, V(0.028f, 0.008f, 0.016f), Almond, 4, 8);
            }
        }

        static void SilkRibbon(MeshBuilder b)
        {
            foreach (float y in new[] { 0f, 0.115f }) b.Cylinder(V(0, y, 0), V(0, y + 0.018f, 0), 0.075f, 0.075f, WoodL, 16);
            b.Cylinder(V(0, 0.018f, 0), V(0, 0.115f, 0), 0.062f, 0.062f, Silk, 18);
            foreach (float y in new[] { 0.04f, 0.07f, 0.095f }) Ring(b, V(0, y, 0), 0.063f, 0.003f, SilkD, 18, 4);
            var path = new[] { V(0.062f, 0.075f, 0f), V(0.075f, 0.06f, -0.06f), V(0.06f, 0.04f, -0.11f), V(0.02f, 0.02f, -0.14f), V(-0.035f, 0.012f, -0.14f), V(-0.075f, 0.012f, -0.11f), V(-0.09f, 0.012f, -0.06f) };
            b.Sweep(path, new[] { 0.003f, 0.003f, 0.003f, 0.003f, 0.003f, 0.003f, 0.003f }, new[] { 0.026f, 0.026f, 0.026f, 0.026f, 0.026f, 0.026f, 0.026f }, Silk, 8, null, 6f);
        }

        static void SilverRing(MeshBuilder b)
        {
            b.RoundBox(V(0, 0.035f, 0), V(0.12f, 0.07f, 0.11f), 0.012f, Velvet, 2);
            b.RoundBox(V(0, 0.068f, 0), V(0.1f, 0.012f, 0.09f), 0.004f, Satin, 1);
            using (b.PushXf(Turn(V(0, 0.07f, 0.055f), Vector3.Right, 105f)))
            {
                b.RoundBox(V(0, 0f, -0.055f), V(0.12f, 0.028f, 0.11f), 0.01f, VelvetD, 2);
                b.RoundBox(V(0, -0.016f, -0.055f), V(0.1f, 0.006f, 0.09f), 0.003f, Satin, 1);
            }
            using (b.PushXf(Turn(V(0, 0.1f, -0.005f), Vector3.Right, 90f))) Ring(b, Vector3.Zero, 0.03f, 0.0065f, Silver, 20, 6);
            b.Sphere(V(0, 0.137f, -0.005f), 0.012f, Gem, 5, 8);
            b.Cylinder(V(0, 0.122f, -0.005f), V(0, 0.13f, -0.005f), 0.009f, 0.011f, Silver, 8);
        }

        static void Candle(MeshBuilder b)
        {
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.1f, 0), P(0.115f, 0.018f), P(0.11f, 0.024f), P(0.09f, 0.012f), P(0, 0.012f) }, Brass, 18);
            using (b.PushXf(Turn(V(0.11f, 0.02f, 0), Vector3.Right, 90f))) Ring(b, V(0.025f, 0, 0), 0.025f, 0.006f, BrassD, 12, 5);
            b.Cylinder(V(0, 0.012f, 0), V(0, 0.16f, 0), 0.052f, 0.05f, Wax, 14);
            b.Lathe(V(0, 0.16f, 0), new[] { P(0, -0.004f), P(0.035f, -0.002f), P(0.05f, 0f), P(0.052f, -0.008f) }, WaxL, 14);
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Tau * k / 4f + 0.6f;
                b.Capsule(D(a) * 0.05f + Up * (0.14f - 0.03f * H(330, k)), D(a) * 0.05f + Up * 0.158f, 0.008f, WaxL, 5);
            }
            b.Cylinder(V(0, 0.158f, 0), V(0, 0.178f, 0), 0.004f, 0.003f, Ink, 5);
            b.Ellipsoid(V(0, 0.2f, 0), V(0.016f, 0.03f, 0.016f), FlameO, 6, 8);
            b.Ellipsoid(V(0, 0.196f, 0), V(0.009f, 0.018f, 0.009f), Flame, 5, 8);
        }

        static void Scarf(MeshBuilder b)
        {
            const float W = 0.24f, T = 0.026f, Dd = 0.13f;
            var wool = new[] { WoolA, WoolB, WoolC };
            for (int l = 0; l < 3; l++)
            {
                float y = T * 0.5f + l * T, dz = 0.006f * (l % 2);
                for (int i = 0; i < 6; i++) b.RoundBox(V(-W / 2 + i * W / 6 + W / 12, y, dz), V(W / 6 + 0.002f, T, Dd), 0.011f, wool[i % 3], 1);
            }
            for (int i = 0; i < 6; i++) b.RoundBox(V(-W / 2 + i * W / 6 + W / 12, T * 2.2f, -Dd / 2 - 0.006f), V(W / 6 + 0.002f, T * 3.6f, 0.022f), 0.009f, wool[i % 3], 1);
            for (int k = 0; k < 9; k++)
            {
                float x = -W / 2 + 0.015f + k * (W - 0.03f) / 8f;
                b.Blade(V(x, 0.01f, -Dd / 2 - 0.01f), V(x + 0.004f, -0.03f, -Dd / 2 - 0.02f), 0.012f, k % 2 == 1 ? WoolB : WoolA, 0.1f, 2);
            }
        }

        static void BirdWhistle(MeshBuilder b)
        {
            b.Lump(V(0, 0.065f, 0.005f), V(0.055f, 0.05f, 0.075f), BirdW, 340, 1, 0.08f);
            b.Lump(V(0, 0.115f, -0.055f), V(0.04f, 0.038f, 0.04f), BirdW, 341, 1, 0.07f);
            b.Cylinder(V(0, 0.112f, -0.09f), V(0, 0.108f, -0.125f), 0.014f, 0.002f, C("#e8a03a"), 6);
            foreach (int s in new[] { -1, 1 })
            {
                b.Sphere(V(s * 0.03f, 0.125f, -0.075f), 0.007f, Ink, 3, 6);
                using (b.PushXf(Turn(V(s * 0.045f, 0.075f, 0.01f), Vector3.Back, s * 18f))) b.Ellipsoid(Vector3.Zero, V(0.012f, 0.03f, 0.055f), BirdB, 5, 8);
            }
            b.Blade(V(0, 0.075f, 0.06f), V(0, 0.1f, 0.125f), 0.04f, BirdD, 0.1f, 2);
            b.Cylinder(V(0, 0.09f, 0.085f), V(0, 0.1f, 0.13f), 0.009f, 0.009f, Ink, 6);
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.05f, 0), P(0.05f, 0.018f), P(0, 0.018f) }, BirdD, 12);
        }

        static void Compass(MeshBuilder b)
        {
            b.Cylinder(Vector3.Zero, V(0, 0.028f, 0), 0.07f, 0.07f, Brass, 22);
            b.Cylinder(V(0, 0.028f, 0), V(0, 0.032f, 0), 0.062f, 0.062f, Cream, 22);
            Ring(b, V(0, 0.031f, 0), 0.064f, 0.005f, BrassD, 22, 4);
            for (int k = 0; k < 8; k++)
            {
                float a = Mathf.Tau * k / 8f, s = k % 2 == 1 ? 0.008f : 0.012f;
                b.Box(V(Mathf.Cos(a) * 0.05f, 0.033f, Mathf.Sin(a) * 0.05f), V(s, 0.002f, s), Ink);
            }
            using (b.PushXf(V(0, 0.036f, 0), 30f))
            {
                b.Quad(V(-0.008f, 0, 0), V(0, 0, -0.048f), V(0.008f, 0, 0), V(0, 0, 0), C("#d8473d"), Vector3.Up);
                b.Quad(V(-0.008f, 0, 0), V(0, 0, 0), V(0.008f, 0, 0), V(0, 0, 0.048f), C("#3a3a46"), Vector3.Up);
            }
            b.Sphere(V(0, 0.037f, 0), 0.006f, BrassD, 3, 6);
            using (b.PushXf(Turn(V(0, 0.028f, 0.07f), Vector3.Right, 100f)))
            {
                b.Cylinder(V(0, 0, -0.07f), V(0, 0.012f, -0.07f), 0.07f, 0.07f, Brass, 22);
                b.Cylinder(V(0, -0.002f, -0.07f), V(0, 0f, -0.07f), 0.058f, 0.058f, BrassD, 22);
            }
            using (b.PushXf(Turn(V(0, 0.014f, -0.074f), Vector3.Right, 90f))) Ring(b, V(0, 0, -0.012f), 0.012f, 0.004f, BrassD, 10, 4);
        }

        static void MeatPie(MeshBuilder b)
        {
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.11f, 0), P(0.135f, 0.045f), P(0.14f, 0.05f), P(0.13f, 0.05f), P(0, 0.04f) }, C("#c8553d"), 22);
            b.Lathe(Vector3.Zero, new[] { P(0, 0.11f), P(0.06f, 0.105f), P(0.1f, 0.085f), P(0.125f, 0.06f), P(0.13f, 0.052f) }, Crust, 22);
            for (int k = 0; k < 18; k++) b.Ellipsoid(D(Mathf.Tau * k / 18f) * 0.128f + Up * 0.056f, V(0.016f, 0.012f, 0.016f), k % 2 == 1 ? CrustD : Crust, 4, 6);
            foreach (int s in new[] { -1, 1 }) using (b.PushXf(Turn(V(s * 0.04f, 0.104f, 0.02f), Vector3.Right, -8f * s))) b.Box(Vector3.Zero, V(0.008f, 0.006f, 0.04f), Gravy);
            using (b.PushXf(V(0, 0.112f, -0.02f), 35f))
            {
                b.Ellipsoid(Vector3.Zero, V(0.045f, 0.008f, 0.022f), Crust.Lightened(0.12f), 4, 10);
                b.Box(V(0, 0.006f, 0), V(0.07f, 0.002f, 0.003f), CrustD);
            }
        }

        static void Cheese(MeshBuilder b)
        {
            const float R = 0.13f, Hh = 0.085f;
            const int n = 22;
            float cut0 = Mathf.DegToRad(-70f), cut1 = Mathf.DegToRad(-25f), gap = (cut0 + cut1) / 2f;
            for (int k = 0; k < n; k++)
            {
                float a0 = cut1 + (Mathf.Tau - (cut1 - cut0)) * k / n, a1 = cut1 + (Mathf.Tau - (cut1 - cut0)) * (k + 1) / n;
                Vector3 p0 = D(a0) * R, p1 = D(a1) * R;
                b.Triangle(V(0, Hh, 0), p1 + Up * Hh, p0 + Up * Hh, Chz, Vector3.Up);
                b.Triangle(Vector3.Zero, p0, p1, ChzD, Vector3.Down);
                Face(b, p0, p0 + Up * Hh, p1 + Up * Hh, p1, D((a0 + a1) / 2f), ChzD);
            }
            foreach (float a in new[] { cut0, cut1 })
            {
                var p = D(a) * R;
                Face(b, Vector3.Zero, V(0, Hh, 0), p + Up * Hh, p, D(gap), ChzIn);
                for (int k = 0; k < 2; k++)
                {
                    var c = D(a) * R * (0.35f + 0.3f * k) + Up * Hh * (0.35f + 0.3f * (k % 2));
                    b.Cylinder(c + D(a + 1.57f) * 0.002f, c - D(a + 1.57f) * 0.004f, 0.01f, 0.01f, ChzD, 6);
                }
            }
            // the wedge, lying in front
            using (b.PushXf(V(0, 0, -0.17f), 20f))
            {
                const float h = 0.07f;
                Vector3 w0 = Vector3.Zero, w1 = D(Mathf.DegToRad(-25f)) * 0.12f, w2 = D(Mathf.DegToRad(25f)) * 0.12f, mid = (w0 + w1 + w2) / 3f;
                b.Triangle(w0 + Up * h, w2 + Up * h, w1 + Up * h, ChzIn, Vector3.Up);
                Face(b, w1, w1 + Up * h, w2 + Up * h, w2, (w1 + w2) / 2f - mid, ChzD);
                foreach (var q in new[] { w1, w2 }) Face(b, w0, w0 + Up * h, q + Up * h, q, (w0 + q) / 2f - mid, ChzIn);
            }
        }

        static void Book(MeshBuilder b)
        {
            using var _ = b.PushXf(Vector3.Zero, -12f);
            b.RoundBox(V(0, 0.012f, 0), V(0.17f, 0.016f, 0.23f), 0.006f, LeatherD, 1);
            b.RoundBox(V(0.004f, 0.042f, 0), V(0.158f, 0.046f, 0.216f), 0.004f, Page, 1);
            for (int k = 0; k < 5; k++) b.Box(V(0.084f, 0.024f + k * 0.009f, 0), V(0.002f, 0.002f, 0.21f), C("#d8cdb2"));
            b.RoundBox(V(0, 0.072f, 0), V(0.17f, 0.016f, 0.23f), 0.006f, Leather, 1);
            b.RoundBox(V(-0.084f, 0.042f, 0), V(0.016f, 0.074f, 0.23f), 0.008f, LeatherD, 1);
            var star = new Vector3[10];
            for (int k = 0; k < 10; k++)
            {
                float a = Mathf.Tau * k / 10f - Mathf.Pi / 2f, r = k % 2 == 0 ? 0.045f : 0.019f;
                star[k] = V(Mathf.Cos(a) * r, 0.081f, Mathf.Sin(a) * r);
            }
            for (int k = 0; k < 10; k++) b.Triangle(V(0, 0.081f, 0), star[k], star[(k + 1) % 10], Gold, Vector3.Up);
            b.RoundBox(V(0.088f, 0.042f, 0), V(0.012f, 0.03f, 0.04f), 0.003f, Gold, 1);
            b.RoundBox(V(0.07f, 0.078f, 0), V(0.04f, 0.004f, 0.036f), 0.002f, Gold, 1);
            b.Sweep(new[] { V(0.02f, 0.06f, 0.11f), V(0.03f, 0.04f, 0.13f), V(0.035f, 0.005f, 0.15f) }, new[] { 0.012f, 0.012f, 0.012f }, new[] { 0.002f, 0.002f, 0.002f }, C("#c8453a"), 6, null, 6f);
        }

        static void ShipInBottle(MeshBuilder b) { ShipInBottle(b, true); }

        static void ShipInBottle(MeshBuilder b, bool bottle)
        {
            using (b.PushXf(V(0, 0.024f, 0)))
            {
                b.Ellipsoid(Vector3.Zero, V(0.026f, 0.008f, 0.115f), Sea, 5, 12);
                using (b.PushXf(V(0, 0.012f, 0)))
                {
                    b.Lump(Vector3.Zero, V(0.02f, 0.016f, 0.075f), Hull, 351, 1, 0.05f);
                    b.Box(V(0, 0.012f, 0), V(0.034f, 0.004f, 0.12f), WoodL);
                }
                float[] masts = { 0.085f, 0.1f, 0.075f }, zs = { -0.04f, 0f, 0.04f };
                for (int k = 0; k < 3; k++)
                {
                    float z = zs[k], h = masts[k];
                    b.Cylinder(V(0, 0.02f, z), V(0, 0.02f + h, z), 0.0025f, 0.002f, WoodD, 5);
                    foreach (var (y, w) in new[] { (0.04f, 0.034f), (0.07f, 0.026f) })
                    {
                        if (y + 0.02f > h + 0.01f) continue;
                        Sheet(b, V(-w / 2, 0.02f + y + 0.014f, z - 0.004f), V(w / 2, 0.02f + y + 0.014f, z - 0.004f), V(w / 2 + 0.003f, 0.02f + y - 0.012f, z - 0.009f), V(-w / 2 - 0.003f, 0.02f + y - 0.012f, z - 0.009f), Sail);
                    }
                }
                Sheet(b, V(0, 0.06f, -0.08f), V(0, 0.022f, -0.11f), V(0, 0.022f, -0.06f), V(0, 0.06f, -0.08f), Sail);
            }
            foreach (float z in new[] { -0.07f, 0.07f }) b.RoundBox(V(0, 0.014f, z), V(0.07f, 0.028f, 0.025f), 0.006f, WoodD, 1);
            b.Cylinder(V(0, 0.055f, -0.205f), V(0, 0.055f, -0.235f), 0.017f, 0.019f, C("#c9a26a"), 8);
            if (!bottle) return;
            b.Use(Glass);
            using (b.PushXf(Turn(V(0, 0.055f, 0), Vector3.Right, 90f)))
                b.Lathe(V(0, -0.12f, 0), new[] { P(0, 0), P(0.05f, 0), P(0.054f, 0.02f), P(0.054f, 0.19f), P(0.04f, 0.23f), P(0.018f, 0.26f), P(0.018f, 0.33f), P(0f, 0.33f) }, Colors.White, 18);
            b.Use(Mat.Toon);
        }

        /// <summary>A box wrapped in paper, a ribbon round it both ways and a bow on top.</summary>
        static void Parcel(MeshBuilder b, float s, Color paper, Color ribbon)
        {
            using var _ = b.PushXf(Scale(Vector3.Zero, s));
            b.RoundBox(V(0, 0.075f, 0), V(0.18f, 0.15f, 0.16f), 0.01f, paper, 1);
            b.Box(V(0, 0.075f, 0), V(0.183f, 0.153f, 0.03f), ribbon);
            b.Box(V(0, 0.075f, 0), V(0.03f, 0.153f, 0.163f), ribbon);
            foreach (int sd in new[] { -1, 1 })
            {
                using (b.PushXf(Turn(V(sd * 0.03f, 0.165f, 0), Vector3.Back, sd * 25f))) b.Ellipsoid(Vector3.Zero, V(0.036f, 0.018f, 0.022f), ribbon, 5, 10);
                b.Blade(V(0, 0.155f, 0), V(sd * 0.05f, 0.152f, -0.06f), 0.022f, ribbon, 0.1f, 2);
            }
            b.Sphere(V(0, 0.162f, 0), 0.014f, ribbon.Darkened(0.06f), 4, 8);
        }

        // ------------------------------------------------------------------ the shop

        const float HL = 1.4f, FZ = -0.75f, BZ = 0.75f;
        /// <summary>The awning's colours, by town (Model/ShopSpot.Index).</summary>
        static readonly Color[] Awnings = { C("#e46f8a"), C("#3fa7b8"), C("#f2b640"), C("#8a6fd0"), C("#6fae5a"), C("#e0784a") };
        public static Color AwningOf(int town) => Awnings[((town % Awnings.Length) + Awnings.Length) % Awnings.Length];

        /// <summary>Where the wares stand on the stall (x, y, z, yaw in degrees), in the order of ShopSpot.Wares, and how big.</summary>
        public static readonly (Vector3 At, float Yaw)[] WareSpots =
        {
            (V(-0.95f, 0.96f, FZ + 0.2f), 25f), (V(-0.38f, 0.96f, FZ + 0.2f), -10f), (V(0.9f, 0.96f, FZ + 0.2f), -25f),
            (V(-0.85f, 1.575f, BZ - 0.16f), 0f), (V(0.9f, 1.575f, BZ - 0.16f), 0f), (V(-0.85f, 1.175f, BZ - 0.16f), 0f),
        };
        public const float WareScale = 1.7f;

        /// <summary>A town's stall without its wares (they are the gifts' own nodes: the ship's bottle is glass).</summary>
        public static Mesh Stall(int town, bool snow) => Made($"stall_{AwningOf(town).ToHtml()}_{snow}", b => BuildStall(b, AwningOf(town), C("#fff3e0"), snow));

        static void BuildStall(MeshBuilder b, Color c1, Color c2, bool snow)
        {
            foreach (int sx in new[] { -1, 1 })
            {
                float x = sx * (HL - 0.08f);
                b.RoundBox(V(x, 1.1f, FZ + 0.12f), V(0.11f, 2.2f, 0.11f), 0.03f, WoodD, 2);                       // the posts, the back ones higher
                b.RoundBox(V(x, 1.25f, BZ - 0.08f), V(0.11f, 2.5f, 0.11f), 0.03f, WoodD, 2);
                b.Beam(V(x, 0.2f, FZ + 0.12f), V(x, 0.2f, BZ - 0.08f), 0.05f, 0.07f, WoodD);
                b.RoundBox(V(x, 0.55f, -0.1f), V(0.04f, 0.7f, 1.3f), 0.01f, WoodL.Darkened(0.06f), 1);                // side boards
            }
            b.RoundBox(V(0, 0.48f, FZ + 0.34f), V(2 * HL - 0.1f, 0.06f, 0.4f), 0.015f, Wood, 1);                    // the counter's shelf below
            for (int i = 0; i < 7; i++)                                                                              // its front, painted boards
            {
                float x = -HL + 0.06f + (2 * HL - 0.12f) * (i + 0.5f) / 7f;
                b.RoundBox(V(x, 0.47f, FZ), V((2 * HL - 0.12f) / 7f - 0.012f, 0.86f, 0.05f), 0.015f, i % 2 == 0 ? c1 : c1.Lightened(0.25f), 2);
            }
            b.RoundBox(V(0, 0.93f, FZ + 0.16f), V(2 * HL + 0.06f, 0.06f, 0.46f), 0.02f, WoodL, 2);                  // the counter top
            foreach (float y in new[] { 1.15f, 1.55f }) b.RoundBox(V(0, y, BZ - 0.16f), V(2 * HL - 0.12f, 0.045f, 0.3f), 0.012f, Wood, 1);   // shelves at the back
            for (int i = 0; i < 9; i++)
                b.RoundBox(V(-HL + 0.08f + (2 * HL - 0.16f) * (i + 0.5f) / 9f, 1.2f, BZ - 0.02f), V((2 * HL - 0.16f) / 9f - 0.006f, 2.1f, 0.04f), 0.012f, Shade(Wood, (H(901, i) - 0.5f) * 0.14f), 1);
            // the awning: from the back's top down to the front, over the posts and a little out
            const float zb = BZ + 0.05f, yb = 2.5f, zf = FZ - 0.35f, yf = 2.12f;
            const int n = 8;
            const float sw = (2 * HL + 0.3f) / n;
            var slope = (V(0, yb, zb) - V(0, yf, zf)).Cross(Vector3.Right).Normalized();
            if (slope.Y < 0f) slope = -slope;
            for (int i = 0; i < n; i++)
            {
                float xa = -HL - 0.15f + i * sw, xb = xa + sw;
                var col = i % 2 == 0 ? c1 : c2;
                b.Quad(V(xa, yb, zb), V(xb, yb, zb), V(xb, yf, zf), V(xa, yf, zf), col, slope);
                b.Quad(V(xa, yb - 0.03f, zb), V(xa, yf - 0.03f, zf), V(xb, yf - 0.03f, zf), V(xb, yb - 0.03f, zb), col.Darkened(0.12f), -slope);
                using (b.PushXf(Turn(V((xa + xb) / 2f, yf - 0.01f, zf), Vector3.Back, 180f))) b.Ellipsoid(Vector3.Zero, V(sw / 2f, 0.13f, 0.025f), col, 4, 12, 0f);   // the scallops
            }
            b.Beam(V(-HL - 0.15f, yf, zf), V(HL + 0.15f, yf, zf), 0.05f, 0.05f, WoodL);
            b.Beam(V(-HL - 0.15f, yb, zb), V(HL + 0.15f, yb, zb), 0.05f, 0.05f, WoodL);
            foreach (int sx in new[] { -1, 1 }) b.Beam(V(sx * (HL - 0.08f), 2.2f, FZ + 0.12f), V(sx * (HL - 0.08f), yf, zf), 0.04f, 0.04f, WoodD);
            if (snow)
                for (int i = 0; i < 9; i++)
                    b.Lump(V(-1.25f + i * 0.31f, (yb + yf) / 2f + 0.05f, (zb + zf) / 2f + (H(911, i) - 0.5f) * 0.2f), V(0.24f, 0.07f, 0.62f), C("#f4f8fc"), 912 + i, 1, 0.12f);
            // bunting along the front, under the awning
            var flags = new[] { C("#f2b640"), c1, C("#5fae4b"), C("#4aa3c8") };
            for (int i = 0; i < 11; i++)
            {
                float x = -HL + 0.05f + i * (2 * HL - 0.1f) / 10f, sag = 0.06f * Mathf.Sin(Mathf.Pi * i / 10f);
                Sheet(b, V(x - 0.1f, 2.0f - sag, FZ - 0.12f), V(x + 0.1f, 2.0f - sag, FZ - 0.12f), V(x, 1.82f - sag, FZ - 0.12f), V(x, 1.82f - sag, FZ - 0.12f), flags[i % 4]);
            }
            // the sign: a board standing on the awning's front edge, a parcel painted on it
            const float sy = yf + 0.27f, sz = zf + 0.02f;
            foreach (float dx in new[] { -0.36f, 0.36f }) b.Beam(V(dx, yf, sz + 0.02f), V(dx, sy + 0.05f, sz + 0.02f), 0.04f, 0.04f, WoodD);
            b.RoundBox(V(0, sy, sz), V(0.95f, 0.42f, 0.05f), 0.04f, WoodD, 2);
            b.RoundBox(V(0, sy, sz - 0.015f), V(0.86f, 0.34f, 0.03f), 0.03f, Cream, 1);
            using (b.PushXf(Scale(V(0, sy - 0.135f, sz - 0.035f), V(1.6f, 1.6f, 0.15f)))) Parcel(b, 1f, c1, Gold);
            foreach (int sx in new[] { -1, 1 }) using (b.PushXf(Scale(V(sx * 0.3f, sy - 0.02f, sz - 0.035f), V(1f, 1f, 0.3f)))) b.Sphere(Vector3.Zero, 0.035f, C("#f25f84"), 4, 8);
            // parcels on a crate beside it
            const float cx = 1.95f;
            b.RoundBox(V(cx, 0.22f, 0f), V(0.6f, 0.44f, 0.5f), 0.03f, WoodL, 2);
            using (b.PushXf(V(cx - 0.13f, 0.44f, -0.06f), 15f)) Parcel(b, 1.2f, c1, Ribbon);
            using (b.PushXf(V(cx + 0.14f, 0.44f, 0.08f), -20f)) Parcel(b, 1f, C("#8fd0b8"), Gold);
            using (b.PushXf(V(cx, 0.44f + 0.18f, 0f), 40f)) Parcel(b, 0.8f, Gold, C("#c8453a"));
        }

        static Color Shade(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>Where the stall's light is at night (under the awning, over the counter).</summary>
        public static readonly Vector3 LanternAt = new(0f, 1.95f, FZ + 0.1f);
    }
}
