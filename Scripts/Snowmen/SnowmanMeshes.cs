// The snowmen's shapes (sketched in tools/blender_sketch/snowman.py): a rolled snowball, a lumpy faceted ball of radius
// 1 drawn at any size by scaling it, and the decorations a stack of two or three gets from its seed (Decor): eyes (coal,
// pebbles or acorns) with a glint and brows of twig, rosy cheeks, a nose (a ridged carrot, a stubby one or a twig), a smile
// of coal, buttons down the body, twig arms (some in mittens), a striped knitted scarf with fringes and a hat (a wooden
// pail with holly, a knitted cap with a bobble, an iron pot, a tall hat with a ribbon), each of them only sometimes (how
// they are made: shorelook.py). Metres, y up,
// the face looks along -Z, the ground at y = 0 under the bottom ball's centre.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Snowmen.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Snowmen
{
    public static class SnowmanMeshes
    {
        public static readonly Color Snow = Palette.Hex("#f4f7fb");
        static readonly Color Coal = Palette.Hex("#2c2a2e"), Pebble = Palette.Hex("#8d8a86"), Acorn = Palette.Hex("#8a5a2b"), AcornCap = Palette.Hex("#5e4a2c");
        static readonly Color Carrot = Palette.Hex("#f08a2c"), CarrotTip = Palette.Hex("#e0702a"), Leaf = Palette.Hex("#5f9a3a"), Twig = Palette.Hex("#5b3a24");
        static readonly Color Wood = Palette.Hex("#a8743f"), WoodDark = Palette.Hex("#7a5230"), Hoop = Palette.Hex("#4a4a50"), Iron = Palette.Hex("#3d3c40");
        static readonly Color[] Wool = { Palette.Hex("#c8423a"), Palette.Hex("#3f7fc0"), Palette.Hex("#e0b23a"), Palette.Hex("#4f9a5a"), Palette.Hex("#9a4fb0") };

        /// <summary>How many different balls there are (a pile's balls take turns, so a stack is not three of one).</summary>
        public const int Kinds = 3;
        static readonly Mesh[] balls = new Mesh[Kinds];

        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A snowball of radius 1 round its centre (scale it to the ball's radius).</summary>
        public static Mesh Ball(int kind) => balls[kind % Kinds] ??= Build(b => b.Lump(Vector3.Zero, 1f, Snow, 300 + (kind % Kinds) * 7, 2, 0.045f, 0.38f, 0.12f));

        /// <summary>A point on a ball's face: el up from its equator, az round from the front (-Z) toward +x.</summary>
        static Vector3 On(Vector3 c, float r, float el, float az, float out_ = 1f) =>
            c + V(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), -Mathf.Cos(az) * Mathf.Cos(el)) * r * out_;

        /// <summary>What a stack of two or three balls (radii, the bottom first) is decorated with, from its seed; null for
        /// a lone ball or a bare one.</summary>
        public static Mesh Decor(IReadOnlyList<float> radii, int seed)
        {
            if (seed == 0 || radii.Count < 2) return null;
            return Build(b => Decorate(b, radii, seed));
        }

        static void Decorate(MeshBuilder b, IReadOnlyList<float> radii, int seed)
        {
            int n = radii.Count;
            float hr = radii[n - 1], br = radii[n - 2];
            var hc = V(0, Snowballs.CentreY(radii, n - 1), 0);
            var bc = V(0, Snowballs.CentreY(radii, n - 2), 0);
            float R(int k) => H(seed, k);

            // eyes
            int eye = (int)(R(1) * 3); float sep = 0.3f + 0.12f * R(2), el = 0.22f + 0.1f * R(3);
            foreach (int s in new[] { -1, 1 })
            {
                var p = On(hc, hr, el, s * sep, 0.97f);
                if (eye == 0) b.Lump(p, hr * 0.12f, Coal, seed + 10 + s, 0, 0.2f);
                else if (eye == 1) b.Lump(p, V(hr * 0.12f, hr * 0.1f, hr * 0.09f), Pebble, seed + 12 + s, 0, 0.15f);
                else
                {
                    b.Lump(p, hr * 0.11f, Acorn, seed + 14 + s, 0, 0.1f);
                    b.Lump(On(hc, hr, el + 0.07f, s * sep, 1f), V(hr * 0.12f, hr * 0.06f, hr * 0.12f), AcornCap, seed + 16 + s, 0, 0.2f);
                }
            }
            if (Rich)
                foreach (int s in new[] { -1, 1 })
                {
                    b.Sphere(On(hc, hr, el + 0.05f, s * sep - 0.03f, 1.045f), hr * 0.026f, Colors.White, 4, 6);
                    float lift = (R(40) - 0.4f) * 0.1f;   // (a brow of twig, cross, glad or surprised)
                    Rod(b, hr * 0.022f, Twig, On(hc, hr, el + 0.24f - lift, s * (sep - 0.13f), 1.0f), On(hc, hr, el + 0.3f, s * sep, 1.02f), On(hc, hr, el + 0.24f + lift, s * (sep + 0.15f), 1.0f));
                    var q = On(hc, hr, -0.08f, s * (sep + 0.3f), 1.005f); var nn = (q - hc).Normalized(); var u = Vector3.Up.Cross(nn).Normalized(); var v = nn.Cross(u);
                    var cheek = new Vector3[10];
                    for (int i = 0; i < 10; i++) { float a = Mathf.Tau * i / 10f; cheek[i] = q + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * hr * 0.13f + nn * 0.004f; }
                    b.Fan(Palette.Hex("#f5c9cb"), nn, cheek);
                }
            // the nose
            float nose = R(4), tipLen = hr * (0.7f + 0.5f * R(5)), droop = (R(7) - 0.5f) * 0.2f;
            var root = On(hc, hr, -0.02f, (R(6) - 0.5f) * 0.1f, 0.9f);
            var tip = V(root.X, root.Y + droop * tipLen, root.Z - tipLen);
            if (nose < 0.7f)
            {
                if (Rich)
                {
                    const int m = 9; var g = new Vector3[m + 1, 9];
                    for (int i = 0; i <= m; i++)
                    {
                        float t = i / (float)m, r = hr * (0.17f * Mathf.Pow(1f - t, 0.8f) + 0.006f) * ((i & 1) == 1 ? 1.07f : 0.95f);
                        for (int j = 0; j < 9; j++) g[i, j] = root.Lerp(tip, t) + V(Mathf.Cos(Mathf.Tau * j / 9f) * r, Mathf.Sin(Mathf.Tau * j / 9f) * r - hr * 0.05f * Mathf.Sin(t * 3f), 0);
                    }
                    b.Grid(g, Carrot, wrapU: true, colorAt: (i, _) => Shade(Carrot, (i & 1) == 1 ? 0.06f : -0.12f), inside: (i, _) => root.Lerp(tip, i / (float)m));
                }
                else b.Limb(new[] { root, (root + tip) / 2f, tip }, new[] { hr * 0.17f, hr * 0.1f, hr * 0.015f }, Carrot, 6, 0.45f, seed + 20, CarrotTip, CarrotTip);
                if (R(8) < 0.5f)   // a tuft of leaf at its root
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + R(9);
                        b.Limb(new[] { root + V(0, 0, 0.01f), root + V(Mathf.Cos(a) * hr * 0.12f, hr * 0.12f, 0.03f) }, new[] { hr * 0.025f, hr * 0.01f }, Leaf, 4, 0.45f, seed + 22 + k);
                    }
            }
            else if (nose < 0.85f)
                b.Limb(new[] { root, V(root.X, root.Y, root.Z - hr * 0.35f) }, new[] { hr * 0.18f, hr * 0.11f }, Carrot, 6, 0.45f, seed + 23, CarrotTip, CarrotTip);
            else
                b.Limb(new[] { root, tip }, new[] { hr * 0.07f, hr * 0.04f }, Twig, 5, 0.45f, seed + 24, WoodDark, WoodDark);
            // a smile of coal
            if (R(10) < 0.75f)
            {
                int k = R(11) < 0.6f ? 5 : 3; float w = 0.4f + 0.15f * R(12);
                for (int i = 0; i < k; i++)
                {
                    float t = i / (float)(k - 1) * 2f - 1f;
                    b.Lump(On(hc, hr, -0.33f - 0.12f * (1f - t * t), t * w, 0.98f), hr * 0.065f, Coal, seed + 30 + i, 0, 0.2f);
                }
            }
            // buttons down the body
            if (R(13) < 0.8f)
            {
                var col = R(14) < 0.7f ? Coal : Pebble;
                if (Rich && R(41) < 0.5f)   // (big wooden ones, sewn on)
                    for (int i = 0; i < 3; i++)
                    {
                        var p = On(bc, br, 0.42f - i * 0.36f, 0f, 1f); var nn = (p - bc).Normalized(); var u = Vector3.Right;
                        using (b.PushXf(new Transform3D(new Basis(u, -Mathf.Pi / 2f + (0.42f - i * 0.36f)), p)))
                        {
                            Turn(b, Vector3.Zero, WoodDark.Lightened(0.15f), 12, br * 0.1f, -0.01f, br * 0.105f, 0.008f, br * 0.09f, 0.016f, br * 0.07f, 0.008f, 0, 0.008f);
                            foreach (int k in Sides) foreach (int l in Sides) b.Sphere(V(k * br * 0.025f, 0.009f, l * br * 0.025f), br * 0.011f, Coal, 3, 5);
                        }
                    }
                else
                    for (int i = 0; i < 3; i++) b.Lump(On(bc, br, 0.42f - i * 0.36f, 0f, 0.98f), br * 0.085f, col, seed + 40 + i, 0, 0.2f);
            }
            // twig arms
            if (R(15) < 0.85f)
            {
                float[] lifts = { 0.5f, -0.35f, 0.15f };
                foreach (int s in new[] { -1, 1 })
                {
                    float lift = R(18) < 0.5f ? lifts[(int)(R(16 + s) * 3) % 3] : (s > 0 ? 0.5f : -0.3f) * (R(19) < 0.5f ? 1f : -1f);
                    var from = On(bc, br, 0.18f, s * Mathf.Pi / 2f, 0.85f);
                    var d = V(s * Mathf.Cos(lift), Mathf.Sin(lift), 0.05f * s);
                    float len = br * (1.1f + 0.4f * R(20 + s));
                    var elbow = from + d * len * 0.55f + V(0, 0.04f * s * (R(22) - 0.5f), 0);
                    var end = from + d * len;
                    b.Limb(new[] { from, elbow, end }, new[] { br * 0.05f, br * 0.04f, br * 0.025f }, Twig, 5, 0.45f, seed + 50 + s);
                    if (Rich) b.Limb(new[] { from.Lerp(end, 0.5f), from.Lerp(end, 0.62f) + V(0, br * 0.17f, br * 0.06f) }, new[] { br * 0.026f, br * 0.009f }, Twig, 4, 0.45f, seed + 57 + s);
                    if (Rich && R(42) < 0.55f)
                    {
                        // mittens, with a turned-up cuff
                        var wool = Wool[(int)(R(26) * Wool.Length) % Wool.Length]; var up = V(0, 1f, -0.4f).Normalized();
                        using (b.Of(Finish.Cloth))
                        {
                            Loft(b, wool, 9, new[] { end - d * br * 0.06f, end + d * br * 0.06f, end + d * br * 0.18f, end + d * br * 0.29f }, new[] { br * 0.085f, br * 0.12f, br * 0.125f, br * 0.07f }, 0.7f);
                            Loft(b, wool, 7, new[] { end + d * br * 0.05f, end + d * br * 0.1f + up * br * 0.13f, end + d * br * 0.14f + up * br * 0.17f }, new[] { br * 0.05f, br * 0.05f, br * 0.035f }, 0.8f);
                            Loft(b, Shade(wool, 0.3f), 9, new[] { end - d * br * 0.12f, end - d * br * 0.03f }, new[] { br * 0.1f, br * 0.105f });
                        }
                        continue;
                    }
                    // the fingers: a little fork at the end
                    foreach (int f in new[] { -1, 1 })
                    {
                        var fd = V(d.X, d.Y + 0.6f * f, 0).Normalized();
                        b.Limb(new[] { end - d * 0.02f, end + fd * br * 0.22f }, new[] { br * 0.025f, br * 0.01f }, Twig, 4, 0.45f, seed + 54 + s + f);
                    }
                }
            }
            // a scarf round the neck, its loose end over a shoulder and down the front
            if (R(25) < 0.6f)
            {
                var col = Wool[(int)(R(26) * Wool.Length) % Wool.Length];
                var col2 = Wool[((int)(R(26) * Wool.Length) + 1 + (int)(R(43) * (Wool.Length - 1))) % Wool.Length];
                float neckY = hc.Y - hr * 0.72f, nr = hr * 0.82f;
                Knit(b, V(0, neckY - hr * 0.12f, 0), col, col2, 1, nr * 0.92f, 0, nr * 1.12f, hr * 0.05f, nr * 1.22f, hr * 0.17f, nr * 1.12f, hr * 0.29f, nr * 0.92f, hr * 0.34f);
                float side = R(27) < 0.5f ? -1f : 1f;
                using (b.Of(Finish.Cloth))
                    foreach (var (az, end) in new[] { (side * 0.52f, 0.2f), (side * 0.3f, 0.42f) })
                    {
                        // an end of it, laid down the front in bands
                        Vector3 P(float t) => t < 0.3f ? On(V(0, neckY, 0), nr * 1.16f, 0f, az).Lerp(On(bc, br, 0.66f, az * 0.95f, 1.05f), t / 0.3f) : On(bc, br, Mathf.Lerp(0.66f, end - 0.1f, (t - 0.3f) / 0.7f), az * Mathf.Lerp(0.95f, 0.85f, t), 1.055f);
                        int bands = N(7, 1);
                        for (int k = 0; k < bands; k++)
                        {
                            Vector3 p0 = P(k / (float)bands), p1 = P((k + 1f) / bands); var o = (p0 - bc).Normalized();
                            b.Sweep(new[] { p0, p1 }, Same(hr * 0.15f, 2), Same(hr * 0.045f, 2), (k & 1) == 0 ? col : col2, 6, new[] { o }, 3f, k == 0 || k == bands - 1);
                        }
                        var e = P(1f);
                        for (int k = 0; k < N(6, 0); k++) { var q = e + Vector3.Right * hr * (0.05f * k - 0.125f); b.Sweep(new[] { q, q + V(0.004f * (k - 2), -hr * 0.17f, -0.008f) }, new[] { hr * 0.02f, hr * 0.012f }, new[] { hr * 0.02f, hr * 0.012f }, Shade(col, 0.25f), 4); }
                    }
            }
            // a hat
            float hat = R(30), topY = hc.Y + hr * 0.82f;
            if (hat < 0.3f)
            {
                // a wooden pail, upside down: staves, two iron hoops, its handle hanging down behind, a sprig of holly
                var q = V(0, topY - hr * 0.08f, 0); int m = N(24, 10);
                float[] rs = { 0.68f, 0.75f, 0.59f, 0.54f, 0f }, ys = { 0f, 0.02f, 0.74f, 0.77f, 0.73f };
                var g = new Vector3[5, m];
                for (int i = 0; i < 5; i++) for (int j = 0; j < m; j++) g[i, j] = q + D(Mathf.Tau * j / m) * (hr * rs[i] * ((j & 1) == 0 ? 1.02f : 1f)) + Vector3.Up * (hr * ys[i]);
                using (b.Of(Finish.Wood)) b.Grid(g, Wood, wrapU: true, colorAt: (_, j) => Shade(Wood, (H(seed + 70, j / 2) - 0.5f) * 0.22f), inside: (i, _) => q + Vector3.Up * (hr * 0.4f));
                using (b.Of(Finish.Metal))
                {
                    foreach (var (h, r) in new[] { (0.1f, 0.745f), (0.56f, 0.645f) }) Turn(b, q + Vector3.Up * hr * h, Hoop, 20, hr * r, -hr * 0.04f, hr * (r + 0.03f), -hr * 0.03f, hr * (r + 0.02f), hr * 0.03f, hr * (r - 0.012f), hr * 0.04f);
                    var hd = new Vector3[N(10, 4) + 1];
                    for (int i = 0; i < hd.Length; i++) { float a = Mathf.Pi * i / (hd.Length - 1); hd[i] = q + V(Mathf.Cos(a) * hr * 0.77f, hr * 0.1f - Mathf.Sin(a) * hr * 0.42f, Mathf.Sin(a) * hr * 0.7f); }
                    b.Tube(hd, hr * 0.025f, Iron, 5);
                }
                if (Rich)
                {
                    var o = q + V(0, hr * 0.42f, -hr * 0.67f);
                    for (int k = -1; k <= 1; k++) Hearthwick.Building.BuildingMesher.LeafOn(b, o + V(k * hr * 0.1f, 0, 0), V(k * 0.9f, 0.7f, -0.1f).Normalized(), Vector3.Forward, hr * 0.3f, Palette.Hex("#3f7a3a"));
                    for (int k = -1; k <= 1; k++) b.Sphere(o + V(k * hr * 0.055f, (k & 1) * -hr * 0.05f, -hr * 0.035f), hr * 0.048f, Wool[0], 5, 7);
                }
            }
            else if (hat < 0.6f)
            {
                // a knitted cap with a turned-up band and a bobble
                int w = (int)(R(31) * Wool.Length) % Wool.Length; Color col = Wool[w], col2 = Wool[(w + 1 + (int)(R(44) * (Wool.Length - 1))) % Wool.Length], band = Shade(col, 0.3f);
                Knit(b, V(0, topY - hr * 0.05f, 0), col, col2, 2, hr * 0.84f, 0, hr * 0.82f, hr * 0.13f, hr * 0.75f, hr * 0.26f, hr * 0.62f, hr * 0.39f, hr * 0.42f, hr * 0.5f, hr * 0.18f, hr * 0.57f, 0, hr * 0.58f);
                Knit(b, V(0, topY - hr * 0.34f, 0), band, band, 9, hr * 0.8f, 0, hr * 0.92f, hr * 0.03f, hr * 0.95f, hr * 0.15f, hr * 0.9f, hr * 0.28f, hr * 0.78f, hr * 0.31f);
                var o = V(0, topY + hr * 0.63f, 0);
                if (Rich)
                    for (int i = 0; i < 26; i++)
                    {
                        float e = i / 25f * 3f - 1.5f; var d = D(i * 2.4f) * Mathf.Cos(e) + Vector3.Up * Mathf.Sin(e);
                        b.Limb(o, o + d * hr * 0.24f, hr * 0.055f, hr * 0.035f, (i & 1) == 0 ? band : col, 4);
                    }
                else b.Lump(o, hr * 0.2f, band, seed + 75, 1, 0.25f);
            }
            else if (hat < 0.72f)
            {
                // an iron pot with its handle over the brow, rust round its rim
                using (b.Of(Finish.Metal))
                {
                    Turn(b, V(0, topY - hr * 0.1f, 0), Iron, 18, hr * 0.68f, 0, hr * 0.77f, -hr * 0.01f, hr * 0.78f, hr * 0.05f, hr * 0.7f, hr * 0.08f, hr * 0.75f, hr * 0.26f, hr * 0.68f, hr * 0.46f, hr * 0.45f, hr * 0.57f, 0, hr * 0.6f);
                    for (int k = 0; k < 3; k++) { var d = D(k * 2.1f + 0.5f) * hr * 0.42f; b.Limb(V(d.X, topY + hr * 0.42f, d.Z), V(d.X * 1.15f, topY + hr * 0.62f, d.Z * 1.15f), hr * 0.06f, hr * 0.04f, Iron, N(6, 4)); }
                    b.Limb(new[] { V(-hr * 0.76f, topY + hr * 0.05f, 0), V(-hr * 0.5f, topY - hr * 0.2f, -hr * 0.6f), V(0, topY - hr * 0.3f, -hr * 0.84f), V(hr * 0.5f, topY - hr * 0.2f, -hr * 0.6f), V(hr * 0.76f, topY + hr * 0.05f, 0) },
                        new[] { hr * 0.03f, hr * 0.03f, hr * 0.035f, hr * 0.03f, hr * 0.03f }, Iron, 5, 0.45f, seed + 77);
                }
            }
            else if (hat < 0.88f)
            {
                // somebody's good tall hat: a ribbon round it, a feather stuck in
                var col = Wool[(int)(R(31) * Wool.Length) % Wool.Length]; var q = V(0, topY - hr * 0.05f, 0); var felt = Palette.Hex("#33303c");
                using (b.Of(Finish.Cloth))
                {
                    Turn(b, q, felt, 22, 0, 0, hr * 1.04f, -hr * 0.02f, hr * 1.09f, hr * 0.04f, hr * 1.0f, hr * 0.07f, hr * 0.66f, hr * 0.09f, hr * 0.6f, hr * 0.5f, hr * 0.66f, hr * 0.9f, hr * 0.6f, hr * 0.95f, 0, hr * 0.92f);
                    Turn(b, q, col, 22, hr * 0.665f, hr * 0.085f, hr * 0.685f, hr * 0.12f, hr * 0.645f, hr * 0.27f, hr * 0.62f, hr * 0.3f);
                    var f = q + V(hr * 0.6f, hr * 0.14f, -hr * 0.28f);
                    b.Sweep(new[] { f, f + V(0.1f, 0.55f, 0.05f) * hr, f + V(0.02f, 1.05f, 0.25f) * hr }, new[] { 0.05f * hr, 0.13f * hr, 0.01f }, Same(0.006f, 3), Shade(col, 0.2f), 5, new[] { V(0.7f, 0, -0.7f) }, roundCaps: false);
                }
            }
            // (otherwise bare-headed)
        }

        /// <summary>Something knitted, turned round c from its profile (radius, height): ribs up it, every (every + 1)-th row in col2.</summary>
        static void Knit(MeshBuilder b, Vector3 c, Color col, Color col2, int every, params float[] rh)
        {
            int m = N(24, 10), n = rh.Length / 2; var g = new Vector3[n, m];
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) g[i, j] = c + D(Mathf.Tau * j / m) * rh[i * 2] * ((j & 1) == 0 ? 1.025f : 0.99f) + Vector3.Up * rh[i * 2 + 1];
            float mid = (rh[1] + rh[^1]) * 0.5f;
            using (b.Of(Finish.Cloth)) b.Grid(g, col, wrapU: true, colorAt: (i, j) => Shade(i % (every + 1) == every ? col2 : col, (j & 1) == 0 ? 0.08f : -0.08f), inside: (_, _) => c + Vector3.Up * mid);
        }

        static Mesh Build(System.Action<MeshBuilder> draw)
        {
            var b = new MeshBuilder(Mat.Toon);
            draw(b);
            return b.ToMesh();
        }
    }
}
