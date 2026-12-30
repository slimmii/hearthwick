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

        /// <summary>The slate of the chalkboard: its middle (what is written on it faces -z), how wide and how high.</summary>
        internal static (Vector3 Middle, float W, float H) Board => (V(0, 0.88f + 1.15f * 0.5f, Back1 - 0.08f - 0.042f), 2.5f - 0.1f, 1.15f - 0.1f);

        /// <summary>A slate board in a thick frame between two posts on feet, a tray of chalk along its foot; on it A B C,
        /// a sum and a little house in the sun.</summary>
        static void Chalkboard(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood); var dk = Palette.WoodDark;
            float bw = 2.5f, bh = 1.15f, by = 0.88f, zc = Back1 - 0.08f;
            // two turned posts on curling feet, a carved crest over the slate, an alphabet painted along it
            foreach (int s in Sides)
            {
                Turned(b, V(s * 1.36f, 0.06f, zc), 2.0f, 0.066f, wood, Brass);
                Loft(b, dk, 8, new[] { V(s * 1.36f, 0.05f, zc + 0.05f), V(s * 1.36f, 0.12f, zc - 0.03f), V(s * 1.36f, 0.09f, zc - 0.17f), V(s * 1.36f, 0.035f, zc - 0.28f), V(s * 1.36f, 0.05f, zc - 0.34f) }, new[] { 0.055f, 0.066f, 0.05f, 0.036f, 0.028f });
                if (Rich) b.Scroll(V(s * 1.27f, by + 0.05f, zc - 0.02f), X * -s, Y, 0.09f, 0.014f, 2.6f, 1.3f, 0.014f, dk, 12, 4);
            }
            b.RoundBox(V(0, by + bh * 0.5f, zc), V(bw + 0.12f, bh + 0.12f, 0.07f), 0.02f, wood.Darkened(0.15f), 1);
            b.Box(V(0, by + bh * 0.5f, zc - 0.036f), V(bw - 0.02f, bh - 0.02f, 0.012f), Slate);
            foreach (int s in Sides) { b.RoundBox(V(s * bw * 0.5f, by + bh * 0.5f, zc - 0.045f), V(0.075f, bh + 0.13f, 0.05f), 0.02f, wood.Lightened(0.1f), 1); b.RoundBox(V(0, by + bh * (s < 0 ? 0f : 1f), zc - 0.045f), V(bw + 0.1f, 0.075f, 0.05f), 0.02f, wood.Lightened(0.1f), 1); }
            foreach (int sx in Sides) foreach (int sy in Sides) Rosette(b, V(sx * bw * 0.5f, by + bh * (0.5f + 0.5f * sy), zc - 0.072f), X, Fwd, 0.05f, Brass, Barn);
            b.RoundBox(V(0, by + bh + 0.085f, zc), V(bw + 0.24f, 0.06f, 0.13f), 0.02f, dk, 1);
            Cresting(b, 1.5f, by + bh + 0.11f, zc - 0.03f, zc + 0.02f, wood, 0.17f);
            // a duster of felt, chalk in the tray, a pot of it
            b.RoundBox(V(0, by - 0.035f, zc - 0.1f), V(bw + 0.1f, 0.03f, 0.18f), 0.01f, wood, 1);
            b.RoundBox(V(0, by - 0.015f, zc - 0.19f), V(bw + 0.1f, 0.055f, 0.025f), 0.01f, wood.Lightened(0.08f), 1);
            foreach (var (x, c) in new[] { (-0.7f, Chalk), (-0.56f, Palette.Fabric[9]), (-0.45f, Palette.Fabric[1]), (0.35f, Chalk) })
                b.Cylinder(V(x, by - 0.006f, zc - 0.12f), V(x + 0.09f, by - 0.006f, zc - 0.11f), 0.014f, 0.012f, c, 6);
            b.RoundBox(V(0.85f, by + 0.01f, zc - 0.11f), V(0.2f, 0.05f, 0.09f), 0.015f, Palette.Straw, 1);
            b.RoundBox(V(0.85f, by + 0.048f, zc - 0.11f), V(0.2f, 0.03f, 0.09f), 0.012f, dk, 1); Knob(b, V(0.85f, by + 0.05f, zc - 0.155f), 0.012f);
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
            var rnd = Rng(seed, 31); seed &= 0xffff;
            var wood = Pick(color, Palette.Wood); var dk = Palette.WoodDark; var li = wood.Lightened(0.12f);
            float w = 2.5f, zf = -0.62f, zb = -0.1f, yf = 0.8f, yb = 0.72f;
            float tilt = Mathf.RadToDeg(Mathf.Atan2(yf - yb, zb - zf));
            foreach (int s in Sides)
            {
                // each end: a shaped board under the top, one under the bench, on a runner with rounded toes; a heart cut out of it
                float x = s * (w * 0.5f - 0.06f);
                using (b.PushXf(V(x, 0, 0), 90f))
                {
                    Extrude(b, Rich ? new[] { new Vector2(0.6f, 0.06f), new Vector2(0.3f, 0.06f), new Vector2(0.34f, 0.2f), new Vector2(0.27f, 0.42f), new Vector2(0.12f, 0.6f), new Vector2(0.1f, 0.72f), new Vector2(0.66f, 0.8f), new Vector2(0.64f, 0.6f), new Vector2(0.55f, 0.4f), new Vector2(0.55f, 0.2f) } : new[] { new Vector2(0.62f, 0f), new Vector2(0.3f, 0f), new Vector2(0.1f, 0.72f), new Vector2(0.66f, 0.8f) }, 0.06f, wood);
                    Extrude(b, Rich ? new[] { new Vector2(-0.58f, 0.06f), new Vector2(-0.28f, 0.06f), new Vector2(-0.33f, 0.16f), new Vector2(-0.34f, 0.28f), new Vector2(-0.28f, 0.42f), new Vector2(-0.6f, 0.42f), new Vector2(-0.53f, 0.28f), new Vector2(-0.53f, 0.16f) } : new[] { new Vector2(-0.62f, 0f), new Vector2(-0.24f, 0f), new Vector2(-0.28f, 0.42f), new Vector2(-0.58f, 0.42f) }, 0.06f, wood);
                }
                Rosette(b, V(x + s * 0.031f, 0.52f, -0.4f), Vector3.Back, X * s, 0.075f, Cream);
                Loft(b, dk, 8, new[] { V(x, 0.035f, -0.72f), V(x, 0.045f, -0.62f), V(x, 0.05f, 0), V(x, 0.045f, 0.62f), V(x, 0.035f, 0.7f) }, new[] { 0.035f, 0.052f, 0.052f, 0.052f, 0.035f }, 0.9f);
            }
            // the top: two lids side by side on brass hinges, the flat strip along its far edge with the ink wells, the shelf
            using (b.PushXf(Rot(Vector3.Right, -tilt, V(0, (yf + yb) * 0.5f, (zf + zb) * 0.5f + 0.04f))))
                foreach (int s in Sides)
                {
                    b.RoundBox(V(s * w * 0.25f, 0, 0), V(w * 0.5f - 0.012f, 0.055f, 0.48f), 0.018f, Vary(li, seed, s + 3, 0.1f), 1);
                    if (Rich) foreach (int q in Sides) b.Box(V(s * w * 0.25f + q * 0.4f, 0.029f, -0.215f), V(0.09f, 0.006f, 0.045f), Brass);
                    b.RoundBox(V(s * w * 0.25f, 0.03f, 0.225f), V(w * 0.5f - 0.05f, 0.022f, 0.022f), 0.006f, dk, 1);
                }
            b.RoundBox(V(0, yf + 0.01f, zf - 0.04f), V(w, 0.055f, 0.16f), 0.02f, wood.Lightened(0.06f), 1);
            b.RoundBox(V(0, 0.5f, -0.36f), V(w - 0.14f, 0.035f, 0.42f), 0.01f, wood.Darkened(0.08f), 1);
            Palings(b, V(0, 0.62f, -0.57f), X, Fwd, w - 0.14f, 0.22f, 0.025f, 9, wood.Darkened(0.1f), seed);
            // the bench: two boards worn round at their edges
            foreach (int s in Sides) b.RoundBox(V(0, SchoolBenchTop - 0.035f, SchoolBenchZ + s * 0.08f), V(w, 0.07f, 0.156f), 0.028f, Vary(Palette.WoodLight, seed, 7 + s, 0.1f), 1);
            Post(b, V(-w * 0.5f + 0.1f, 0.2f, SchoolBenchZ), V(w * 0.5f - 0.1f, 0.2f, SchoolBenchZ), 0.026f, wood);
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                Turn(b, V(x + 0.32f, yf + 0.037f, zf - 0.04f), Palette.White, 10, 0.03f, 0, 0.044f, 0.006f, 0.04f, 0.03f, 0.028f, 0.036f); b.Cylinder(V(x + 0.32f, yf + 0.066f, zf - 0.04f), V(x + 0.32f, yf + 0.068f, zf - 0.04f), 0.03f, 0.03f, Palette.Ink, N(8, 5), false, true);
                if (Rich) { b.Limb(V(x + 0.32f, yf + 0.06f, zf - 0.04f), V(x + 0.4f, yf + 0.26f, zf - 0.07f), 0.004f, 0.003f, Cream, 3); b.Blade(V(x + 0.34f, yf + 0.1f, zf - 0.046f), V(x + 0.43f, yf + 0.31f, zf - 0.08f), 0.026f, Linen, 0.2f, 3); }
                using (b.PushXf(Rot(Vector3.Right, -tilt, V(x, (yf + yb) * 0.5f + 0.029f, (zf + zb) * 0.5f + 0.03f))))
                {
                    if (rnd.NextDouble() < 0.5)
                        using (b.PushXf(Vector3.Zero, Rf(rnd, -12f, 12f)))
                        {
                            b.RoundBox(V(0, 0.01f, 0), V(0.36f, 0.02f, 0.26f), 0.008f, Palette.WoodLight, 1); b.Box(V(0, 0.019f, 0), V(0.3f, 0.006f, 0.2f), Slate);
                            if (Rich) for (int k = 0; k < 3; k++) b.Fan(Chalk, Y, [V(-0.1f + 0.07f * k, 0.0235f, -0.05f), V(-0.06f + 0.07f * k, 0.0235f, -0.05f), V(-0.07f + 0.07f * k, 0.0235f, 0.05f), V(-0.085f + 0.07f * k, 0.0235f, 0.05f)]);
                        }
                    else OpenBook(b, Vector3.Zero, Rf(rnd, -15f, 15f), 0.21f, 0.28f, BookCols[rnd.Next(BookCols.Length)]);
                    Loft(b, Palette.Gold, 6, new[] { V(0.25f, 0.011f, -0.12f), V(0.27f, 0.011f, 0.05f), V(0.273f, 0.011f, 0.08f) }, new[] { 0.01f, 0.01f, 0.001f });
                }
                int books = 1 + rnd.Next(3);
                for (int k = 0; k < books; k++) Book(b, V(x - 0.3f + k * 0.12f, 0.518f, -0.4f), 0.07f + 0.02f * k, 0.11f + 0.015f * k, 0.26f, BookCols[rnd.Next(BookCols.Length)], k == 1);
                if (Rich) Fruit(b, V(x + 0.3f, 0.56f, -0.38f), 0.045f, Apple, seed);
            }
        }

        /// <summary>A book lying open on p, each page w by d, its leaves curving down to the fold; written over.</summary>
        static void OpenBook(MeshBuilder b, Vector3 p, float yaw, float w, float d, Color cover)
        {
            using var _ = b.PushXf(p, yaw);
            using (b.Of(Finish.Leather)) b.RoundBox(V(0, 0.006f, 0), V(w * 2f + 0.03f, 0.012f, d + 0.03f), 0.004f, cover, 1);
            foreach (int s in Sides)
            {
                int n = N(5, 2); var g = new Vector3[2, n + 1]; float F(float t) => 0.013f + 0.036f * Mathf.Sin(Mathf.Pi * Mathf.Pow(t, 0.6f)) + 0.006f;
                for (int j = 0; j <= n; j++) for (int i = 0; i < 2; i++) { float t = j / (float)n; g[i, j] = V(s * w * t, F(t), (i * 2 - 1) * d * 0.5f); }
                b.Grid(g, Paper, inside: (_, _) => V(0, -1, 0));
                foreach (int z in Sides) { var f = new Vector3[n + 3]; for (int j = 0; j <= n; j++) f[j] = g[(z + 1) / 2, j]; f[n + 1] = V(s * w, 0.012f, z * d * 0.5f); f[n + 2] = V(0, 0.012f, z * d * 0.5f); b.Fan(Paper.Darkened(0.12f), V(0, 0, z), f); }
                b.Fan(Paper.Darkened(0.12f), X * s, [V(s * w, 0.012f, -d * 0.5f), V(s * w, 0.012f, d * 0.5f), V(s * w, F(1), d * 0.5f), V(s * w, F(1), -d * 0.5f)]);
                if (Rich) for (int k = 0; k < 6; k++) { float z = d * (0.34f - 0.12f * k), x1 = w * (k == 5 ? 0.6f : 0.84f); b.Fan(k == 0 ? Barn : Palette.Ink.Lightened(0.4f), Y, [V(s * w * 0.42f, F(0.42f) + 0.0016f, z), V(s * x1, F(x1 / w) + 0.0016f, z), V(s * x1, F(x1 / w) + 0.0016f, z - 0.009f), V(s * w * 0.42f, F(0.42f) + 0.0016f, z - 0.009f)]); }
            }
        }

        /// <summary>A globe on a turned stand with three splayed feet: a brass ring round the tilted earth, the land in
        /// blobs on the sea, ice at the poles. The same map on every globe.</summary>
        static void Globe(MeshBuilder b, int color, int seed)
        {
            var rnd = new Random(7);
            var wood = Pick(color, Palette.Wood);
            // a turned stem on three curling legs that end in brass balls
            Turn(b, Vector3.Zero, wood, 12, 0, 0.13f, 0.05f, 0.14f, 0.085f, 0.19f, 0.09f, 0.26f, 0.06f, 0.31f, 0.045f, 0.36f, 0.075f, 0.44f, 0.08f, 0.5f, 0.045f, 0.58f, 0.036f, 0.68f, 0.06f, 0.73f, 0.045f, 0.78f, 0.075f, 0.82f, 0.07f, 0.85f, 0, 0.86f);
            foreach (float y in new[] { 0.34f, 0.7f }) Turn(b, Y * y, Brass, 12, 0.055f, 0, 0.066f, 0.008f, 0.066f, 0.02f, 0.055f, 0.028f);
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3 + 0.5f; var d = D(a);
                Loft(b, wood, 8, new[] { d * 0.05f + Y * 0.24f, d * 0.14f + Y * 0.27f, d * 0.22f + Y * 0.2f, d * 0.27f + Y * 0.09f, d * 0.33f + Y * 0.055f }, new[] { 0.04f, 0.044f, 0.036f, 0.028f, 0.032f });
                b.Sphere(d * 0.34f + Y * 0.036f, 0.038f, Brass, N(6, 3), N(9, 5));
            }
            var c = V(0, 1.18f, 0);
            const float R = 0.27f, Tilt = 23.5f;
            using (b.PushXf(Rot(Vector3.Back, Tilt, c)))
            {
                var ring = new Vector3[25];
                for (int i = 0; i <= 24; i++) ring[i] = V(Mathf.Sin(Mathf.Tau * i / 24) * (R + 0.035f), Mathf.Cos(Mathf.Tau * i / 24) * (R + 0.035f), 0);
                b.Tube(ring, 0.016f, Brass, 6, false);
                foreach (float sy in new[] { -1f, 1f }) b.Sphere(V(0, sy * (R + 0.05f), 0), 0.022f, Brass, 4, 8);
                using (b.Of(Finish.Gloss)) b.Sphere(Vector3.Zero, R, Ocean, N(13, 7), N(20, 9));
                if (Rich) using (b.PushXf(new Transform3D(Basis.Identity, Vector3.Zero))) Ring(b, Vector3.Zero, R + 0.002f, 0.004f, Linen, 24, 3);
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
                            { var sz = V(r, 0.022f, r * Rf(rnd, 0.7f, 1f)); if (Rich) b.Lump(Vector3.Zero, sz, col, j + k * 9, 1, 0.16f); else b.Ellipsoid(Vector3.Zero, sz, col, 3, 6); }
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
            var dk = Palette.WoodDark; var li = wood.Lightened(0.12f); seed &= 0xffff;
            foreach (int sx in Sides)
            {
                float x = sx * (w * 0.5f - pw * 0.5f - 0.03f);
                b.RoundBox(V(x, 0.045f, zc), V(pw + 0.05f, 0.09f, d), 0.025f, dk, 1);
                b.Box(V(x, 0.41f, zc), V(pw, 0.68f, d - 0.06f), wood);
                for (int k = 0; k < 3; k++) { float y = 0.19f + k * 0.215f; Panel(b, V(x, y, zf + 0.028f), X, Fwd, pw - 0.05f, 0.195f, li, wood.Darkened(0.06f), 0.03f, 0.022f); Knob(b, V(x, y, zf + 0.012f), 0.022f); }
                // (what the class sees: panels with a carved flower, turned corners)
                Panel(b, V(x, 0.42f, zb - 0.028f), X, Vector3.Back, pw - 0.05f, 0.6f, li, wood.Darkened(0.08f), 0.045f, 0.022f); Rosette(b, V(x, 0.46f, zb - 0.02f), X, Vector3.Back, 0.09f, Linen);
                foreach (int z in Sides) Turned(b, V(sx * (w * 0.5f - 0.03f), 0.08f, z < 0 ? zf + 0.03f : zb - 0.03f), 0.67f, 0.036f, dk);
            }
            // the board between the pedestals with a painted garland, and the drawer over the knee hole
            float kw = w - 2 * pw - 0.06f;
            b.Box(V(0, 0.5f, zb - 0.06f), V(kw, 0.5f, 0.04f), wood.Darkened(0.06f)); Panel(b, V(0, 0.5f, zb - 0.038f), X, Vector3.Back, kw - 0.04f, 0.46f, li, Teal, 0.05f, 0.022f);
            for (int k = -1; k <= 1; k++) Rosette(b, V(k * 0.14f, 0.5f - 0.03f * (1 - Math.Abs(k)), zb - 0.03f), X, Vector3.Back, 0.055f, k == 0 ? Linen : Gilt, Barn);
            b.Box(V(0, 0.69f, zc), V(kw, 0.12f, d - 0.08f), wood); Panel(b, V(0, 0.69f, zf + 0.038f), X, Fwd, 0.44f, 0.11f, li, wood.Darkened(0.06f), 0.022f, 0.02f); Knob(b, V(0, 0.69f, zf + 0.02f), 0.02f);
            // the top, moulded round, with a green leather inlay tooled in gold
            b.RoundBox(V(0, top - 0.055f, zc), V(w + 0.03f, 0.03f, d + 0.03f), 0.01f, dk, 1); b.RoundBox(V(0, top - 0.022f, zc), V(w + 0.09f, 0.044f, d + 0.09f), 0.018f, li, 1);
            using (b.Of(Finish.Leather)) { b.Box(V(0, top + 0.0005f, zc - 0.03f), V(w - 0.28f, 0.004f, d - 0.22f), Gilt.Darkened(0.1f)); b.Box(V(0, top + 0.002f, zc - 0.03f), V(w - 0.31f, 0.005f, d - 0.25f), Palette.Hex("#4f7a4a")); }
            // the register, open in front of the teacher, with a pencil; ink and quill
            OpenBook(b, V(0.02f, top + 0.005f, zf + 0.24f), Rf(rnd, -6f, 6f), 0.24f, 0.32f, Palette.Hex("#6b4a2e"));
            Loft(b, Palette.Gold, 6, new[] { V(0.33f, top + 0.013f, zf + 0.12f), V(0.35f, top + 0.013f, zf + 0.29f), V(0.353f, top + 0.013f, zf + 0.32f) }, new[] { 0.009f, 0.009f, 0.001f });
            Quill(b, V(0.53f, top, zf + 0.16f), 0.4f);
            // a stack of books at one end, a pair of spectacles on it
            float yb = top;
            for (int k = 0; k < 3; k++) { float h = 0.045f + 0.012f * k; LyingBook(b, V(-0.53f, yb, zc + 0.1f), 0.24f - k * 0.02f, h, 0.32f - k * 0.03f, BookCols[rnd.Next(BookCols.Length)], Rf(rnd, -10f, 10f)); yb += h; }
            if (Rich) { foreach (int s in Sides) { using (b.PushXf(new Transform3D(new Basis(X, 1.2f), V(-0.53f + 0.035f * s, yb + 0.025f, zc + 0.06f)))) Ring(b, Vector3.Zero, 0.026f, 0.0035f, Brass, 12, 3); Rod(b, 0.003f, Brass, V(-0.53f + 0.062f * s, yb + 0.03f, zc + 0.065f), V(-0.53f + 0.058f * s, yb + 0.022f, zc + 0.15f)); } Rod(b, 0.003f, Brass, V(-0.542f, yb + 0.032f, zc + 0.06f), V(-0.518f, yb + 0.032f, zc + 0.06f)); }
            // the hand bell at the other end
            var bell = V(0.52f, top, zc + 0.16f);
            using (b.Of(Finish.Metal)) Turn(b, bell, Brass, 14, 0.07f, 0, 0.083f, 0.004f, 0.078f, 0.02f, 0.058f, 0.06f, 0.046f, 0.095f, 0.028f, 0.115f, 0, 0.12f);
            Turn(b, bell + Y * 0.112f, dk, 9, 0.016f, 0, 0.024f, 0.012f, 0.015f, 0.03f, 0.022f, 0.065f, 0.015f, 0.09f, 0.026f, 0.105f, 0.02f, 0.125f, 0, 0.13f);
            // an apple on the pupils' side, and a ruler
            Fruit(b, V(-0.2f, top + 0.052f, zb - 0.1f), 0.058f, Palette.Hex("#e0453a"), seed);
            using (b.PushXf(V(0.15f, top + 0.008f, zb - 0.1f), 8f))
                b.Box(Vector3.Zero, V(0.5f, 0.012f, 0.05f), Palette.WoodLight);
        }

        /// <summary>A sloping book rest on a turned post over a cross of feet, an open book with a ribbon.</summary>
        static void Lectern(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood); var dk = Palette.WoodDark; var li = wood.Lightened(0.1f);
            // four lion's paws, a turned stem, a sloping desk held up by two scrolls, its front carved
            for (int k = 0; k < 4; k++) { var d = D(Mathf.Tau * (k + 0.5f) / 4f); Loft(b, dk, 8, new[] { d * 0.05f + Y * 0.17f, d * 0.17f + Y * 0.17f, d * 0.28f + Y * 0.09f, d * 0.37f + Y * 0.045f, d * 0.43f + Y * 0.04f }, new[] { 0.05f, 0.052f, 0.04f, 0.044f, 0.03f }, 0.9f); }
            Turn(b, Vector3.Zero, wood, 12, 0.09f, 0.1f, 0.13f, 0.14f, 0.12f, 0.2f, 0.075f, 0.25f, 0.06f, 0.32f, 0.066f, 0.48f, 0.095f, 0.56f, 0.1f, 0.62f, 0.06f, 0.69f, 0.052f, 0.82f, 0.09f, 0.87f, 0.1f, 0.92f, 0, 0.93f);
            foreach (float y in new[] { 0.28f, 0.72f }) Turn(b, Y * y, Brass, 12, 0.06f, 0, 0.076f, 0.01f, 0.076f, 0.024f, 0.06f, 0.034f);
            if (Rich) foreach (int s in Sides) b.Scroll(V(s * 0.15f, 0.86f, 0), X * s, Y, 0.085f, 0.014f, 2.8f, 1.3f, 0.017f, dk, 12, 4);
            using (b.PushXf(Rot(Vector3.Right, -24f, V(0, 1.03f, 0.02f))))
            {
                b.Box(Vector3.Zero, V(0.66f, 0.15f, 0.46f), wood); b.RoundBox(V(0, 0.08f, 0), V(0.74f, 0.035f, 0.54f), 0.014f, li, 1); b.RoundBox(V(0, -0.075f, 0), V(0.7f, 0.03f, 0.5f), 0.012f, dk, 1);
                b.RoundBox(V(0, 0.115f, -0.245f), V(0.74f, 0.045f, 0.035f), 0.014f, dk, 1);
                foreach (int z in Sides) { Panel(b, V(0, 0.002f, z * 0.232f), X, V(0, 0, z), 0.62f, 0.125f, li, Teal, 0.022f, 0.016f); for (int k = -1; k <= 1; k++) Rosette(b, V(k * 0.19f, 0.002f, z * 0.24f), X, V(0, 0, z), 0.04f, k == 0 ? Gilt : Linen, Barn); }
                OpenBook(b, V(0, 0.098f, 0.0f), 0f, 0.27f, 0.38f, Palette.Hex("#8a3b3b"));
                using (b.Of(Finish.Cloth)) b.Sweep(new[] { V(0.02f, 0.12f, 0.19f), V(0.02f, 0.122f, 0), V(0.025f, 0.122f, -0.2f), V(0.03f, 0.145f, -0.262f), V(0.035f, 0.06f, -0.285f), V(0.03f, -0.05f, -0.28f) }, Same(0.002f, 6), Same(0.013f, 6), Barn, 4);
            }
        }
    }
}
