// What people hold when they use the furniture of a house, sketched in tools/blender_sketch/homeuse.py: an open book (the middle of its
// spine the origin, read from +z), a mug (its handle's grip the origin), a watering can (the grip of its bow the origin, the rose out
// along -Z), a hammer (its grip the origin, the head up +Y, striking along -Z), and like it an axe and a wooden sword. CharacterRig says where each is (BookNow ...).
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Household
{
    public static class HouseholdMeshes
    {
        static Color C(string hex) => Palette.Hex(hex);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static readonly Color Cover = C("#9c3b34"), Page = C("#f6ecd2"), Ink = C("#8a7a64"), Gilt = C("#e0b04a"), Glaze = C("#6fa3b8"), Tin = C("#7fa38c"), Bronze = C("#d8a441"), Cast = C("#474a54");
        static Mesh book, mug, can, hammer, axe, sword;
        static Mesh Made(ref Mesh m, Action<MeshBuilder> shape)
        {
            if (m != null) return m;
            var b = new MeshBuilder();
            shape(b);
            return m = b.ToMesh();
        }

        /// <summary>Two boards a little closed toward the reader, a swell of pages on each with lines of writing, a ribbon.</summary>
        public static Mesh Book => Made(ref book, b =>
        {
            const float w = 0.165f, half = 0.125f, slope = 0.16f;
            float F(float t) => 0.012f + 0.03f * Mathf.Sin(Mathf.Pi * Mathf.Pow(t, 0.55f));
            Vector3 P(int s, float t, float z, float up = 0f) => V(s * w * t, F(t) + up + slope * w * t, z);
            foreach (int s in Sides)
            {
                using (b.Of(Finish.Leather))
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, s * Mathf.Atan(slope)), Vector3.Zero)))
                    b.RoundBox(V(s * (w + 0.012f) * 0.5f, -0.007f, 0), V(w + 0.012f, 0.009f, half * 2f + 0.02f), 0.003f, Cover, 1);
                using var _ = b.Of(Finish.Cloth);
                int n = N(6, 3);
                var top = new Vector3[n + 1, 2];
                for (int i = 0; i <= n; i++) { top[i, 0] = P(s, i / (float)n, -half); top[i, 1] = P(s, i / (float)n, half); }
                b.Grid(top, Page, inside: (i, j) => top[i, j] - Vector3.Up);
                foreach (int e in Sides)
                {
                    var edge = new Vector3[n + 1, 2];
                    for (int i = 0; i <= n; i++) { var p = P(s, i / (float)n, e * half); edge[i, 0] = p; edge[i, 1] = V(p.X, slope * Mathf.Abs(p.X) - 0.002f, p.Z); }
                    b.Grid(edge, Page.Darkened(0.08f), inside: (i, j) => edge[i, j] - V(0, 0, e));
                }
                var side = new Vector3[2, 2] { { P(s, 1f, -half), P(s, 1f, half) }, { V(s * w, slope * w - 0.002f, -half), V(s * w, slope * w - 0.002f, half) } };
                b.Grid(side, Page.Darkened(0.08f), inside: (i, j) => side[i, j] - V(s, 0, 0));
                if (!Rich) continue;
                for (int k = 0; k < 7; k++)
                {
                    float z = -0.085f + 0.026f * k, t0 = 0.2f, t1 = k == 6 ? 0.55f : 0.86f;
                    var line = new Vector3[4];
                    for (int j = 0; j < 4; j++) line[j] = P(s, t0 + (t1 - t0) * j / 3f, z, 0.0016f);
                    b.Sweep(line, Same(0.0032f, 4), Same(0.0008f, 4), Ink, 4);
                }
            }
            using (b.Of(Finish.Cloth)) b.Sweep(new[] { V(0, 0.014f, -0.12f), V(0.004f, 0.02f, 0), V(0.01f, 0.012f, 0.13f), V(0.016f, -0.02f, 0.16f) }, Same(0.005f, 4), Same(0.0012f, 4), Gilt, 4);
        });

        public static Mesh Mug => Made(ref mug, b =>
        {
            var c = V(-0.066f, -0.05f, 0);
            using (b.Of(Finish.Gloss))
            {
                Turn(b, c, Glaze, 18, 0, 0, 0.042f, 0, 0.047f, 0.008f, 0.042f, 0.03f, 0.044f, 0.085f, 0.049f, 0.1f, 0.043f, 0.101f);
                Dish(b, c, Glaze.Darkened(0.1f), 18, 0.043f, 0.101f, 0.039f, 0.09f, 0.038f, 0.08f);
                Turn(b, c, Page, 18, 0.0445f, 0.052f, 0.0475f, 0.056f, 0.0475f, 0.064f, 0.0445f, 0.068f);
                b.Sweep(new[] { V(-0.022f, 0.032f, 0), V(0.002f, 0.034f, 0), V(0.012f, 0.01f, 0), V(0.004f, -0.02f, 0), V(-0.022f, -0.024f, 0) }, Same(0.007f, 5), Same(0.0075f, 5), Glaze, N(7, 4));
            }
            using (b.Of(Finish.Wet)) b.Lathe(c, new Vector2[] { new(0.04f, 0.082f), new(0.02f, 0.085f), new(0, 0.086f) }, C("#c98a3a"), N(14, 8));
        });

        /// <summary>Where the water comes out of the can (its own frame).</summary>
        public static readonly Vector3 Rose = V(0, -0.069f, -0.247f);

        public static Mesh Can => Made(ref can, b =>
        {
            var c = V(0, -0.25f, 0);
            using var _ = b.Of(Finish.Metal);
            Turn(b, c, Tin, 20, 0, 0, 0.082f, 0, 0.088f, 0.008f, 0.08f, 0.12f, 0.07f, 0.15f, 0.05f, 0.162f, 0.052f, 0.172f, 0.044f, 0.17f);
            foreach (float y in new[] { 0.02f, 0.11f }) Turn(b, c, Bronze, 20, 0.086f - 0.05f * y, y - 0.005f, 0.0905f - 0.05f * y, y, 0.086f - 0.05f * y, y + 0.005f);
            using (b.Of(Finish.Wet)) b.Lathe(c, new Vector2[] { new(0.045f, 0.165f), new(0, 0.166f) }, C("#5fa8c8"), N(14, 8));
            b.Sweep(new[] { V(0, -0.09f, 0.046f), V(0, -0.02f, 0.06f), V(0, 0.004f, 0.02f), V(0, 0.004f, -0.03f), V(0, -0.03f, -0.055f), V(0, -0.088f, -0.048f) }, Same(0.0085f, 6), Same(0.0065f, 6), Bronze, N(7, 4));
            b.Sweep(new[] { V(0, -0.215f, -0.07f), V(0, -0.17f, -0.14f), V(0, -0.09f, -0.215f) }, new[] { 0.02f, 0.014f, 0.011f }, new[] { 0.02f, 0.014f, 0.011f }, Tin, N(9, 5));
            Vector3 w = V(0, 0.55f, -0.83f).Normalized(), r = V(0, -0.09f, -0.215f);
            float[] wide = { 0.012f, 0.03f, 0.034f, 0.03f };
            b.Sweep(new[] { r, r + w * 0.02f, r + w * 0.034f, r + w * 0.038f }, wide, wide, Bronze, N(12, 7));
        });

        public static Mesh Hammer => Made(ref hammer, b =>
        {
            using (b.Of(Finish.Wood)) b.Sweep(new[] { V(0, -0.1f, 0), V(0, -0.04f, 0), V(0, 0.08f, 0), V(0, 0.2f, 0) }, new[] { 0.013f, 0.0155f, 0.011f, 0.0125f }, new[] { 0.017f, 0.019f, 0.014f, 0.016f }, Palette.Wood, N(8, 5));
            using var _ = b.Of(Finish.Metal);
            b.RoundBox(V(0, 0.2f, -0.005f), V(0.052f, 0.056f, 0.12f), 0.01f, Cast, 1);
            b.RoundBox(V(0, 0.2f, -0.078f), V(0.064f, 0.068f, 0.034f), 0.012f, Cast.Lightened(0.12f), 1);
            b.Sweep(new[] { V(0, 0.2f, 0.052f), V(0, 0.2f, 0.085f), V(0, 0.194f, 0.11f) }, new[] { 0.025f, 0.02f, 0.016f }, new[] { 0.027f, 0.014f, 0.004f }, Cast, N(6, 4));
            b.RoundBox(V(0, 0.232f, -0.005f), V(0.02f, 0.014f, 0.026f), 0.004f, Bronze, 1);
        });

        /// <summary>For the chopping block: a bent handle, a bearded head.</summary>
        public static Mesh Axe => Made(ref axe, b =>
        {
            using (b.Of(Finish.Wood))
            {
                b.Sweep(new[] { V(0, -0.12f, 0.004f), V(0, -0.05f, -0.004f), V(0, 0.08f, 0.004f), V(0, 0.24f, 0) }, new[] { 0.013f, 0.0145f, 0.0115f, 0.0135f }, new[] { 0.02f, 0.019f, 0.015f, 0.018f }, Palette.Wood, N(8, 5));
                b.RoundBox(V(0, 0.237f, 0.004f), V(0.016f, 0.012f, 0.022f), 0.003f, Palette.Wood, 1);
            }
            using var _ = b.Of(Finish.Metal);
            b.RoundBox(V(0, 0.2f, 0.004f), V(0.034f, 0.06f, 0.05f), 0.008f, Cast, 1);
            b.Sweep(new[] { V(0, 0.2f, -0.018f), V(0, 0.198f, -0.05f), V(0, 0.192f, -0.085f), V(0, 0.188f, -0.1f) }, new[] { 0.012f, 0.009f, 0.005f, 0.0012f }, new[] { 0.026f, 0.034f, 0.052f, 0.058f }, Cast.Lightened(0.16f), N(6, 4));
        });

        /// <summary>To practise with at a weapon rack: all of wood, nobody gets hurt.</summary>
        public static Mesh Sword => Made(ref sword, b =>
        {
            Color wood = C("#c99a5e");
            using (b.Of(Finish.Leather)) b.Sweep(new[] { V(0, -0.075f, 0), V(0, -0.02f, 0), V(0, 0.045f, 0) }, new[] { 0.0125f, 0.0145f, 0.0125f }, new[] { 0.0145f, 0.017f, 0.0145f }, C("#8a4a38"), N(8, 5));
            using var _ = b.Of(Finish.Wood);
            b.Lathe(V(0, -0.1f, 0), new Vector2[] { new(0, 0), new(0.017f, 0.004f), new(0.021f, 0.014f), new(0.016f, 0.026f) }, wood, N(10, 6));
            b.Sweep(new[] { V(0, 0.052f, 0.075f), V(0, 0.05f, 0.035f), V(0, 0.05f, -0.035f), V(0, 0.052f, -0.075f) }, new[] { 0.011f, 0.012f, 0.012f, 0.011f }, new[] { 0.013f, 0.011f, 0.011f, 0.013f }, wood, N(7, 4));
            b.Sweep(new[] { V(0, 0.055f, 0), V(0, 0.2f, 0), V(0, 0.36f, 0), V(0, 0.42f, 0), V(0, 0.45f, 0) }, new[] { 0.0095f, 0.009f, 0.0085f, 0.007f, 0.003f }, new[] { 0.025f, 0.024f, 0.022f, 0.015f, 0.004f }, wood.Lightened(0.06f), N(6, 4));
        });
    }
}
