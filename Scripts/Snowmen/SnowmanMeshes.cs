// The snowmen's shapes (sketched in tools/blender_sketch/snowman.py): a rolled snowball, a lumpy faceted ball of radius
// 1 drawn at any size by scaling it, and the decorations a stack of two or three gets from its seed (Decor): eyes (coal,
// pebbles or acorns), a nose (a carrot, a stubby one or a twig), a smile of coal, buttons down the body, twig arms, a
// scarf and a hat (a wooden pail, a knit cap with a bobble, an iron pot), each of them only sometimes. Metres, y up,
// the face looks along -Z, the ground at y = 0 under the bottom ball's centre.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Snowmen.Model;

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

        static float H(int a, int b) => Faceted.H(a, b);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static Vector3 V(float x, float y, float z) => new(x, y, z);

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
            // the nose
            float nose = R(4), tipLen = hr * (0.7f + 0.5f * R(5)), droop = (R(7) - 0.5f) * 0.2f;
            var root = On(hc, hr, -0.02f, (R(6) - 0.5f) * 0.1f, 0.9f);
            var tip = V(root.X, root.Y + droop * tipLen, root.Z - tipLen);
            if (nose < 0.7f)
            {
                b.Limb(new[] { root, (root + tip) / 2f, tip }, new[] { hr * 0.17f, hr * 0.1f, hr * 0.015f }, Carrot, 6, 0.45f, seed + 20, CarrotTip, CarrotTip);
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
                float neckY = hc.Y - hr * 0.72f, nr = hr * 0.82f;
                b.Turned(V(0, neckY - hr * 0.1f, 0), new[] { new Vector2(nr * 1.02f, 0f), new Vector2(nr * 1.2f, hr * 0.1f), new Vector2(nr * 1.18f, hr * 0.2f), new Vector2(nr * 0.98f, hr * 0.3f) },
                    col, 9, 0.3f, seed + 60);
                float side = R(27) < 0.5f ? -1f : 1f;
                var top = On(V(0, neckY, 0), nr * 1.12f, 0f, side * 0.55f);
                var mid = On(bc, br, 0.62f, side * 0.5f, 1.04f);
                var bot = On(bc, br, 0.25f, side * 0.45f, 1.06f);
                b.Limb(new[] { top, mid, bot }, new[] { hr * 0.13f, hr * 0.12f, hr * 0.12f }, col, 4, 0.45f, seed + 61, Shade(col, -0.15f), Shade(col, -0.15f));
            }
            // a hat
            float hat = R(30), topY = hc.Y + hr * 0.82f;
            if (hat < 0.3f)
            {
                // a wooden pail, upside down, with two iron hoops
                b.Turned(V(0, topY - hr * 0.08f, 0), new[] { new Vector2(hr * 0.72f, 0f), new Vector2(hr * 0.74f, hr * 0.06f), new Vector2(hr * 0.58f, hr * 0.7f), new Vector2(0f, hr * 0.7f) },
                    Wood, 10, 0.3f, seed + 70, wobble: 0.03f);
                b.Turned(V(0, topY - hr * 0.02f, 0), new[] { new Vector2(hr * 0.75f, 0f), new Vector2(hr * 0.75f, hr * 0.06f) }, Hoop, 10, 0.3f, seed + 71);
                b.Turned(V(0, topY + hr * 0.5f, 0), new[] { new Vector2(hr * 0.62f, 0f), new Vector2(hr * 0.62f, hr * 0.05f) }, Hoop, 10, 0.3f, seed + 72);
            }
            else if (hat < 0.6f)
            {
                // a knit cap with a turned-up band and a bobble
                var col = Wool[(int)(R(31) * Wool.Length) % Wool.Length];
                var band = Shade(col, 0.25f);
                b.Turned(V(0, topY - hr * 0.3f, 0), new[] { new Vector2(hr * 0.86f, 0f), new Vector2(hr * 0.88f, hr * 0.16f), new Vector2(hr * 0.8f, hr * 0.3f) }, band, 10, 0.3f, seed + 73);
                b.Turned(V(0, topY - hr * 0.02f, 0), new[] { new Vector2(hr * 0.8f, 0f), new Vector2(hr * 0.72f, hr * 0.22f), new Vector2(hr * 0.45f, hr * 0.42f), new Vector2(hr * 0.12f, hr * 0.52f), new Vector2(0f, hr * 0.54f) },
                    col, 10, 0.3f, seed + 74);
                b.Lump(V(0, topY + hr * 0.56f, 0), hr * 0.2f, band, seed + 75, 1, 0.25f);
            }
            else if (hat < 0.8f)
            {
                // an iron pot with its handle
                b.Turned(V(0, topY - hr * 0.1f, 0), new[] { new Vector2(hr * 0.66f, 0f), new Vector2(hr * 0.7f, hr * 0.32f), new Vector2(hr * 0.62f, hr * 0.48f), new Vector2(0f, hr * 0.5f) },
                    Iron, 10, 0.3f, seed + 76);
                b.Limb(new[] { V(-hr * 0.66f, topY + hr * 0.1f, 0), V(0, topY - hr * 0.35f, -hr * 0.66f), V(hr * 0.66f, topY + hr * 0.1f, 0) },
                    new[] { hr * 0.03f, hr * 0.03f, hr * 0.03f }, Iron, 4, 0.45f, seed + 77);
            }
            // (otherwise bare-headed)
        }

        static Mesh Build(System.Action<MeshBuilder> draw)
        {
            var b = new MeshBuilder(Mat.Toon);
            draw(b);
            return b.ToMesh();
        }
    }
}
