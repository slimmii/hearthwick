// The classroom's furniture (sketched in tools/blender_sketch/school.py): the chalkboard, the pupils' desk with its
// bench, the teacher's desk, the globe and the lectern.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        static readonly Color Slate = Palette.Hex("#34493f");
        static readonly Color Chalk = Palette.Hex("#eef0e6");
        static readonly Color Brass = Palette.Hex("#d9a441");
        static readonly Color Paper = Palette.Hex("#f6ecd2");
        static readonly Color Ocean = Palette.Hex("#4a8fc9");
        static readonly Color LandGreen = Palette.Hex("#8dbf4f");
        static readonly Color LandSand = Palette.Hex("#e3c07a");

        /// <summary>A turn taking local +y to the direction d.</summary>
        static Basis Toward(Vector3 d)
        {
            d = d.Normalized();
            var ax = Vector3.Up.Cross(d);
            if (ax.Length() < 1e-6f) return d.Y > 0 ? Basis.Identity : new Basis(Vector3.Right, Mathf.Pi);
            return new Basis(ax.Normalized(), Mathf.Acos(Mathf.Clamp(Vector3.Up.Dot(d), -1f, 1f)));
        }

        /// <summary>Chalk on a board: flat strips through points (x, y) in the plane z (x as the reader sees it, who faces
        /// +z: the prop's -x is their right), lifted by y0.</summary>
        static void Stroke(MeshBuilder b, (float X, float Y)[] pts, float y0, float z, float w = 0.028f, Color? col = null)
        {
            var c = col ?? Chalk;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float x0 = -pts[i].X, x1 = -pts[i + 1].X, ya = pts[i].Y, yb = pts[i + 1].Y;
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (yb - ya) * (yb - ya));
                using (b.PushXf(Rot(Vector3.Back, Mathf.RadToDeg(Mathf.Atan2(yb - ya, x1 - x0)), V((x0 + x1) * 0.5f, y0 + (ya + yb) * 0.5f, z))))
                    b.Box(Vector3.Zero, V(len + w * 0.8f, w, 0.006f), c);
            }
        }

        /// <summary>A slate board in a thick frame between two posts on feet, a tray of chalk along its foot; on it A B C,
        /// a sum and a little house in the sun.</summary>
        static void Chalkboard(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood);
            float bw = 2.5f, bh = 1.15f, by = 0.88f, zc = Back1 - 0.08f;
            foreach (float sx in new[] { -1f, 1f })
            {
                b.RoundBox(V(sx * 1.36f, 1.03f, zc), V(0.13f, 2.06f, 0.13f), 0.04f, wood, 2);
                b.RoundBox(V(sx * 1.36f, 0.05f, zc - 0.12f), V(0.2f, 0.1f, 0.5f), 0.04f, Palette.WoodDark, 2);
                b.Sphere(V(sx * 1.36f, 2.1f, zc), 0.08f, Palette.WoodDark, 5, 8);
            }
            b.RoundBox(V(0, by + bh * 0.5f, zc), V(bw + 0.12f, bh + 0.12f, 0.08f), 0.035f, wood.Lightened(0.08f), 2);
            b.Box(V(0, by + bh * 0.5f, zc - 0.042f), V(bw - 0.04f, bh - 0.04f, 0.01f), Slate);
            b.RoundBox(V(0, by + bh + 0.1f, zc), V(bw + 0.3f, 0.09f, 0.14f), 0.035f, Palette.WoodDark, 2);
            // the tray, with chalk and a sponge
            b.RoundBox(V(0, by - 0.03f, zc - 0.1f), V(bw + 0.1f, 0.05f, 0.2f), 0.02f, wood, 2);
            b.RoundBox(V(0, by, zc - 0.19f), V(bw + 0.1f, 0.05f, 0.03f), 0.012f, wood, 1);
            foreach (var (x, c) in new[] { (-0.7f, Chalk), (-0.58f, Palette.Fabric[9]), (0.35f, Chalk) })
                b.Cylinder(V(x, by + 0.015f, zc - 0.11f), V(x + 0.1f, by + 0.015f, zc - 0.11f), 0.014f, 0.014f, c, 6);
            b.RoundBox(V(0.85f, by + 0.03f, zc - 0.1f), V(0.2f, 0.07f, 0.1f), 0.025f, Palette.Straw, 2);
            b.RoundBox(V(0.85f, by + 0.075f, zc - 0.1f), V(0.2f, 0.03f, 0.1f), 0.012f, Palette.WoodDark, 1);
            // what is written on it
            float f = zc - 0.048f, y0 = by;
            Stroke(b, new[] { (-1.08f, 0.72f), (-1.0f, 0.98f), (-0.92f, 0.72f) }, y0, f);
            Stroke(b, new[] { (-1.04f, 0.83f), (-0.96f, 0.83f) }, y0, f);
            Stroke(b, new[] { (-0.82f, 0.72f), (-0.82f, 0.98f), (-0.72f, 0.96f), (-0.72f, 0.87f), (-0.82f, 0.85f), (-0.7f, 0.82f), (-0.7f, 0.74f), (-0.82f, 0.72f) }, y0, f);
            Stroke(b, new[] { (-0.48f, 0.96f), (-0.58f, 0.98f), (-0.62f, 0.9f), (-0.62f, 0.8f), (-0.58f, 0.73f), (-0.48f, 0.72f) }, y0, f);
            Stroke(b, new[] { (-1.06f, 0.45f), (-1.06f, 0.6f) }, y0, f);
            Stroke(b, new[] { (-0.96f, 0.52f), (-0.86f, 0.52f) }, y0, f);
            Stroke(b, new[] { (-0.91f, 0.47f), (-0.91f, 0.57f) }, y0, f);
            Stroke(b, new[] { (-0.8f, 0.57f), (-0.76f, 0.6f), (-0.7f, 0.58f), (-0.7f, 0.54f), (-0.8f, 0.45f), (-0.69f, 0.45f) }, y0, f);
            Stroke(b, new[] { (-0.62f, 0.54f), (-0.53f, 0.54f) }, y0, f);
            Stroke(b, new[] { (-0.62f, 0.5f), (-0.53f, 0.5f) }, y0, f);
            Stroke(b, new[] { (-0.46f, 0.58f), (-0.4f, 0.6f), (-0.35f, 0.57f), (-0.4f, 0.53f), (-0.35f, 0.49f), (-0.4f, 0.45f), (-0.46f, 0.47f) }, y0, f);
            Stroke(b, new[] { (0.35f, 0.2f), (0.35f, 0.5f), (0.55f, 0.68f), (0.75f, 0.5f), (0.75f, 0.2f), (0.35f, 0.2f) }, y0, f);
            Stroke(b, new[] { (0.5f, 0.2f), (0.5f, 0.36f), (0.6f, 0.36f), (0.6f, 0.2f) }, y0, f);
            // (the sun at the reader's top right)
            using (b.PushXf(V(-0.98f, y0 + 0.86f, f)))
            {
                var ring = new (float, float)[11];
                for (int i = 0; i <= 10; i++) ring[i] = (Mathf.Cos(Mathf.Tau * i / 10) * 0.08f, Mathf.Sin(Mathf.Tau * i / 10) * 0.08f);
                Stroke(b, ring, 0, 0);
                for (int i = 0; i < 8; i++)
                {
                    float a = Mathf.Tau * i / 8;
                    Stroke(b, new[] { (Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.12f), (Mathf.Cos(a) * 0.18f, Mathf.Sin(a) * 0.18f) }, 0, 0, 0.022f);
                }
            }
            // a pointer leaning on the right post
            b.Cylinder(V(1.15f, 0f, zc - 0.2f), V(1.28f, 1.05f, zc - 0.08f), 0.018f, 0.01f, Palette.WoodLight.Lightened(0.1f), 6);
        }

        /// <summary>The seats of a pupils' desk (Seating.cs): two places on the bench behind it, facing -z.</summary>
        public const float SchoolBenchZ = 0.44f, SchoolBenchTop = 0.48f;

        /// <summary>Two pupils' desk: a top sloping down to them on two end boards, a shelf beneath it, and the bench behind
        /// it on runners that join the two (they sit facing -z, toward the board).</summary>
        static void SchoolDesk(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 31);
            var wood = Pick(color, Palette.Wood);
            float w = 2.5f, zf = -0.62f, zb = -0.1f, yf = 0.8f, yb = 0.72f;
            float tilt = Mathf.RadToDeg(Mathf.Atan2(yf - yb, zb - zf));
            foreach (float sx in new[] { -1f, 1f })
            {
                // (yaw 90: the end boards in the y, z plane, their local x along -z)
                using (b.PushXf(V(sx * (w * 0.5f - 0.06f), 0, 0), 90f))
                {
                    Extrude(b, new[] { new Vector2(0.62f, 0f), new Vector2(0.3f, 0f), new Vector2(0.1f, 0.72f), new Vector2(0.66f, 0.8f) }, 0.08f, wood);
                    Extrude(b, new[] { new Vector2(-0.62f, 0f), new Vector2(-0.24f, 0f), new Vector2(-0.28f, 0.42f), new Vector2(-0.58f, 0.42f) }, 0.07f, wood);
                }
                b.RoundBox(V(sx * (w * 0.5f - 0.06f), 0.04f, 0), V(0.12f, 0.08f, 1.36f), 0.03f, Palette.WoodDark, 2);
            }
            // the top, the flat strip along its far edge with the ink wells, the shelf
            using (b.PushXf(Rot(Vector3.Right, -tilt, V(0, (yf + yb) * 0.5f, (zf + zb) * 0.5f + 0.04f))))
                b.RoundBox(Vector3.Zero, V(w, 0.06f, 0.48f), 0.025f, wood.Lightened(0.15f), 2);
            b.RoundBox(V(0, yf + 0.01f, zf - 0.04f), V(w, 0.06f, 0.16f), 0.025f, wood.Lightened(0.1f), 2);
            b.RoundBox(V(0, 0.5f, -0.36f), V(w - 0.14f, 0.04f, 0.42f), 0.015f, wood.Darkened(0.08f), 1);
            b.RoundBox(V(0, 0.6f, -0.57f), V(w - 0.14f, 0.2f, 0.03f), 0.012f, wood.Darkened(0.12f), 1);
            // the bench
            b.RoundBox(V(0, SchoolBenchTop - 0.04f, SchoolBenchZ), V(w, 0.08f, 0.32f), 0.035f, Palette.WoodLight, 2);
            b.RoundBox(V(0, 0.2f, SchoolBenchZ), V(w - 0.14f, 0.07f, 0.06f), 0.02f, wood, 1);
            // each pupil's place: an ink well, a slate or an open book, a pencil; books on the shelf
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                b.Cylinder(V(x + 0.32f, yf + 0.04f, zf - 0.04f), V(x + 0.32f, yf + 0.09f, zf - 0.04f), 0.035f, 0.03f, Palette.Ink, 8);
                using (b.PushXf(Rot(Vector3.Right, -tilt, V(x, (yf + yb) * 0.5f + 0.035f, (zf + zb) * 0.5f + 0.04f))))
                {
                    if (rnd.NextDouble() < 0.5)
                        using (b.PushXf(Vector3.Zero, Rf(rnd, -12f, 12f)))
                        {
                            b.RoundBox(V(0, 0.01f, 0), V(0.36f, 0.02f, 0.26f), 0.01f, Palette.WoodLight, 1);
                            b.Box(V(0, 0.021f, 0), V(0.3f, 0.004f, 0.2f), Slate);
                        }
                    else
                        using (b.PushXf(Vector3.Zero, Rf(rnd, -15f, 15f)))
                        {
                            var col = BookCols[rnd.Next(BookCols.Length)];
                            foreach (float s in new[] { -1f, 1f })
                            {
                                b.RoundBox(V(s * 0.12f, 0.012f, 0), V(0.24f, 0.024f, 0.3f), 0.008f, col, 1);
                                b.Box(V(s * 0.11f, 0.026f, 0), V(0.21f, 0.006f, 0.27f), Paper);
                            }
                        }
                    b.Cylinder(V(0.24f, 0.015f, -0.12f), V(0.26f, 0.015f, 0.06f), 0.01f, 0.01f, Palette.Gold, 6);
                }
                int books = 1 + rnd.Next(3);
                for (int k = 0; k < books; k++)
                    b.Box(V(x - 0.3f + k * 0.14f, 0.56f, -0.36f), V(0.1f, 0.08f + 0.02f * k, 0.3f), BookCols[rnd.Next(BookCols.Length)]);
            }
        }

        /// <summary>A globe on a turned stand with three splayed feet: a brass ring round the tilted earth, the land in
        /// blobs on the sea, ice at the poles. The same map on every globe.</summary>
        static void Globe(MeshBuilder b, int color, int seed)
        {
            var rnd = new Random(7);
            var wood = Pick(color, Palette.Wood);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.1f), new Vector2(0.16f, 0.1f), new Vector2(0.13f, 0.16f), new Vector2(0.07f, 0.22f), new Vector2(0.05f, 0.4f),
                new Vector2(0.075f, 0.5f), new Vector2(0.05f, 0.6f), new Vector2(0.045f, 0.8f), new Vector2(0.07f, 0.84f), new Vector2(0f, 0.86f) }, wood, 12);
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3 + 0.5f;
                b.Cylinder(V(Mathf.Cos(a) * 0.08f, 0.16f, Mathf.Sin(a) * 0.08f), V(Mathf.Cos(a) * 0.33f, 0.02f, Mathf.Sin(a) * 0.33f), 0.04f, 0.032f, wood, 8);
                b.Sphere(V(Mathf.Cos(a) * 0.34f, 0.03f, Mathf.Sin(a) * 0.34f), 0.045f, Palette.WoodDark, 4, 8);
            }
            var c = V(0, 1.18f, 0);
            const float R = 0.27f, Tilt = 23.5f;
            using (b.PushXf(Rot(Vector3.Back, Tilt, c)))
            {
                var ring = new Vector3[25];
                for (int i = 0; i <= 24; i++) ring[i] = V(Mathf.Sin(Mathf.Tau * i / 24) * (R + 0.035f), Mathf.Cos(Mathf.Tau * i / 24) * (R + 0.035f), 0);
                b.Tube(ring, 0.016f, Brass, 6, false);
                foreach (float sy in new[] { -1f, 1f }) b.Sphere(V(0, sy * (R + 0.05f), 0), 0.022f, Brass, 4, 8);
                b.Sphere(Vector3.Zero, R, Ocean, 12, 18);
                for (int k = 0; k < 7; k++)
                {
                    // a continent: a random walk of flat blobs on the sphere
                    var d = V(Rf(rnd, -1f, 1f), Rf(rnd, -0.7f, 0.7f), Rf(rnd, -1f, 1f)).Normalized();
                    int n = 3 + rnd.Next(4);
                    for (int j = 0; j < n; j++)
                    {
                        d = (d + V(Rf(rnd, -0.35f, 0.35f), Rf(rnd, -0.25f, 0.25f), Rf(rnd, -0.35f, 0.35f))).Normalized();
                        float r = Rf(rnd, 0.045f, 0.085f);
                        var col = Mathf.Abs(d.Y) < 0.25f && rnd.NextDouble() < 0.35 ? LandSand : LandGreen.Lightened(Rf(rnd, -0.1f, 0.1f));
                        using (b.PushXf(new Transform3D(Toward(d), d * (R - 0.012f))))
                            b.Ellipsoid(Vector3.Zero, V(r, 0.02f, r * Rf(rnd, 0.7f, 1f)), col, 4, 9);
                    }
                }
                foreach (float sy in new[] { -1f, 1f })
                    using (b.PushXf(new Transform3D(Toward(V(0, sy, 0)), V(0, sy * (R - 0.01f), 0))))
                        b.Ellipsoid(Vector3.Zero, V(0.09f, 0.022f, 0.09f), Palette.White, 4, 10);
            }
            // the arm from the stand to the ring's foot
            var foot = c + new Basis(Vector3.Back, Mathf.DegToRad(Tilt)) * V(0, -(R + 0.035f), 0);
            b.Cylinder(V(0, 0.85f, 0), foot, 0.03f, 0.025f, Brass, 8);
        }

        /// <summary>The teacher's desk, a tile wide: a top on two pedestals of drawers, the knee hole between them, pushed
        /// to the front, where the teacher sits (the furnisher turns it to face the board, so the teacher faces the class).
        /// The side the pupils see is panelled. The register, ink and quill, books, the hand bell, an apple, a ruler.</summary>
        static void TeacherDesk(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 37);
            var wood = Pick(color, Palette.Wood);
            const float w = 1.4f, d = 0.8f, top = 0.8f, zc = -0.32f, pw = 0.36f;
            float zf = zc - d * 0.5f, zb = zc + d * 0.5f;
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (w * 0.5f - pw * 0.5f - 0.03f);
                b.RoundBox(V(x, 0.04f, zc), V(pw + 0.04f, 0.08f, d - 0.02f), 0.02f, Palette.WoodDark, 1);
                b.RoundBox(V(x, 0.41f, zc), V(pw, 0.68f, d - 0.06f), 0.025f, wood, 2);
                for (int k = 0; k < 3; k++)
                {
                    float y = 0.2f + k * 0.21f;
                    b.RoundBox(V(x, y, zf + 0.02f), V(pw - 0.07f, 0.17f, 0.03f), 0.012f, wood.Lightened(0.12f), 1);
                    b.Sphere(V(x, y, zf - 0.005f), 0.024f, Brass, 4, 8);
                }
                b.RoundBox(V(x, 0.42f, zb - 0.02f), V(pw - 0.1f, 0.5f, 0.03f), 0.015f, wood.Lightened(0.08f), 1);
            }
            // the modesty panel between the pedestals, and the drawer over the knee hole
            float kw = w - 2 * pw - 0.06f;
            b.RoundBox(V(0, 0.5f, zb - 0.06f), V(kw, 0.5f, 0.04f), 0.015f, wood.Darkened(0.06f), 1);
            b.RoundBox(V(0, 0.5f, zb - 0.035f), V(kw - 0.16f, 0.36f, 0.02f), 0.01f, wood.Lightened(0.06f), 1);
            b.RoundBox(V(0, 0.69f, zc), V(kw, 0.12f, d - 0.08f), 0.015f, wood, 1);
            b.RoundBox(V(0, 0.69f, zf + 0.03f), V(0.4f, 0.09f, 0.03f), 0.01f, wood.Lightened(0.12f), 1);
            b.Sphere(V(0, 0.69f, zf + 0.005f), 0.022f, Brass, 4, 8);
            // the top, with a green leather inlay
            b.RoundBox(V(0, top - 0.03f, zc), V(w + 0.08f, 0.06f, d + 0.08f), 0.025f, wood.Lightened(0.15f), 2);
            b.Box(V(0, top + 0.002f, zc - 0.03f), V(w - 0.3f, 0.006f, d - 0.24f), Palette.Hex("#4f7a4a"));
            // the register, open in front of the teacher, with a pencil
            using (b.PushXf(V(0.02f, top + 0.004f, zf + 0.24f), Rf(rnd, -6f, 6f)))
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.RoundBox(V(sx * 0.14f, 0.012f, 0), V(0.28f, 0.02f, 0.34f), 0.008f, Palette.Hex("#6b4a2e"), 1);
                    b.Box(V(sx * 0.13f, 0.024f, 0), V(0.25f, 0.006f, 0.31f), Paper);
                    for (int k = 0; k < 6; k++) b.Box(V(sx * 0.13f, 0.028f, -0.12f + k * 0.05f), V(0.18f, 0.002f, 0.008f), Paper.Darkened(0.4f));
                }
                b.Cylinder(V(0.08f, 0.034f, -0.04f), V(0.2f, 0.034f, 0.1f), 0.007f, 0.007f, Palette.Gold, 6);
            }
            // ink well and quill
            var ink = V(0.5f, top, zf + 0.16f);
            b.Cylinder(ink, ink + V(0, 0.07f, 0), 0.045f, 0.035f, Palette.Ink, 8);
            using (b.PushXf(Rot(Vector3.Back, -22f, ink + V(0, 0.06f, 0))))
            {
                b.Cylinder(Vector3.Zero, V(0, 0.22f, 0), 0.006f, 0.006f, Palette.White, 4, false, false);
                b.Ellipsoid(V(0, 0.16f, 0), V(0.035f, 0.1f, 0.01f), Palette.White, 4, 8);
            }
            // a stack of books at one end
            float yb = top;
            for (int k = 0; k < 3; k++)
            {
                float h = 0.05f + 0.015f * k;
                using (b.PushXf(V(-0.5f, yb + h * 0.5f, zc + 0.08f), Rf(rnd, -10f, 10f)))
                {
                    b.RoundBox(Vector3.Zero, V(0.28f - k * 0.03f, h, 0.34f - k * 0.03f), 0.01f, BookCols[rnd.Next(BookCols.Length)], 1);
                    b.Box(V(0.012f, 0, 0), V(0.26f - k * 0.03f, h - 0.016f, 0.32f - k * 0.03f), Paper);
                }
                yb += h;
            }
            // the hand bell at the other end
            var bell = V(0.5f, top, zc + 0.16f);
            b.Lathe(bell, new[] { new Vector2(0f, 0f), new Vector2(0.08f, 0f), new Vector2(0.075f, 0.02f), new Vector2(0.055f, 0.07f), new Vector2(0.035f, 0.11f), new Vector2(0f, 0.12f) }, Brass, 12);
            b.Cylinder(bell + V(0, 0.11f, 0), bell + V(0, 0.2f, 0), 0.018f, 0.016f, Palette.WoodDark, 8);
            b.Sphere(bell + V(0, 0.22f, 0), 0.028f, Palette.WoodDark, 4, 8);
            // an apple on the pupils' side, and a ruler
            var ap = V(-0.2f, top + 0.055f, zb - 0.1f);
            b.Sphere(ap, 0.06f, Palette.Hex("#e0453a"), 6, 10);
            b.Cylinder(ap + V(0, 0.05f, 0), ap + V(0.01f, 0.09f, 0), 0.007f, 0.006f, Palette.WoodDark, 4);
            b.Ellipsoid(ap + V(0.03f, 0.08f, 0), V(0.03f, 0.006f, 0.015f), Palette.Leaf, 3, 6);
            using (b.PushXf(V(0.15f, top + 0.008f, zb - 0.1f), 8f))
                b.Box(Vector3.Zero, V(0.5f, 0.012f, 0.05f), Palette.WoodLight);
        }

        /// <summary>A sloping book rest on a turned post over a cross of feet, an open book with a ribbon.</summary>
        static void Lectern(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood);
            foreach (float a in new[] { 0f, 90f })
                using (b.PushXf(Vector3.Zero, a))
                    b.RoundBox(V(0, 0.05f, 0), V(0.78f, 0.1f, 0.14f), 0.04f, Palette.WoodDark, 2);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.13f, 0.08f), new Vector2(0.1f, 0.16f), new Vector2(0.065f, 0.22f), new Vector2(0.06f, 0.5f), new Vector2(0.085f, 0.58f),
                new Vector2(0.06f, 0.66f), new Vector2(0.055f, 0.86f), new Vector2(0.1f, 0.92f), new Vector2(0f, 0.94f) }, wood, 10);
            using (b.PushXf(Rot(Vector3.Right, -24f, V(0, 1.03f, 0.02f))))
            {
                b.RoundBox(Vector3.Zero, V(0.7f, 0.18f, 0.5f), 0.04f, wood.Lightened(0.1f), 2);
                b.RoundBox(V(0, 0.1f, -0.24f), V(0.72f, 0.06f, 0.05f), 0.02f, Palette.WoodDark, 1);
                foreach (float sx in new[] { -1f, 1f })
                    using (b.PushXf(Rot(Vector3.Back, -sx * 6f, V(sx * 0.13f, 0.1f, 0))))
                    {
                        b.RoundBox(Vector3.Zero, V(0.27f, 0.035f, 0.36f), 0.01f, Palette.Hex("#8a3b3b"), 1);
                        b.Box(V(0, 0.02f, 0), V(0.24f, 0.02f, 0.33f), Paper);
                        for (int k = 0; k < 5; k++) b.Box(V(0, 0.031f, -0.1f + k * 0.05f), V(0.16f, 0.002f, 0.012f), Paper.Darkened(0.45f));
                    }
                b.Box(V(0.02f, 0.12f, 0), V(0.02f, 0.005f, 0.45f), Palette.Gold);
            }
        }
    }
}
