// The campfire's shapes (sketched in tools/blender_sketch/campfire.py): a bed of ash in a ring of stones, a teepee of
// split logs over two lying across, the same fire burnt down (charred chunks fallen into the ash, their ends glowing,
// and embers), the flames, and the log one sits on beside it. Centred on the fire, front -Z, metres.
//
// The flames are faceted teardrops turned about their own axis with a twist: a tall yellow one in a ring of orange ones
// in a ring of low red ones, so from the side it is red below, orange and then a yellow tip. They are drawn with
// Shaders/flame.gdshader, which licks them about by height: each vertex carries its tongue's phase in UV.x and how far up
// the tongue it is (0 foot .. 1 tip) in UV.y.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Campfire
{
    public static class CampfireMeshes
    {
        static readonly Color Ash = Palette.Hex("#5f5a55"), AshLight = Palette.Hex("#8a847c"), Bark = Palette.Hex("#6b4129");
        static readonly Color Cut = Palette.Hex("#d4a26d"), Char = Palette.Hex("#2f2825"), Ember = Palette.Hex("#ff7a2a");
        static readonly Color Red = Palette.Hex("#e2502a"), Orange = Palette.Hex("#f78f2a"), Yellow = Palette.Hex("#ffd45a"), Tip = Palette.Hex("#fff0a8");
        static readonly Color Snow = Palette.Hex("#f4f7fb");
        public const float LogLen = 0.95f, LogR = 0.19f, SeatTop = 0.36f;

        static float H(int a, int b) => Faceted.H(a, b);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        static Mesh stones, logs, burnt, embers, flames, seatLog, seatLogSnow;

        /// <summary>The bed of ash and the ring of stones round it (always there while the fire is).</summary>
        public static Mesh Stones => stones ??= Build(b =>
        {
            b.Turned(Vector3.Zero, new[] { new Vector2(0.42f, 0f), new Vector2(0.38f, 0.03f), new Vector2(0.22f, 0.05f), new Vector2(0f, 0.055f) }, Ash, 9, 0.3f, 3);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Tau * H(11, i), r = 0.08f + 0.22f * H(12, i);
                b.Lump(V(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r), V(0.06f, 0.025f, 0.05f), AshLight, 40 + i, 0, 0.2f);
            }
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + (H(1, i) - 0.5f) * 0.25f;
                float r = 0.5f + (H(2, i) - 0.5f) * 0.05f;
                var c = Shade(Palette.Stone, (H(3, i) - 0.6f) * 0.3f);
                b.Lump(V(Mathf.Cos(a) * r, 0.07f, Mathf.Sin(a) * r), V(0.12f + 0.04f * H(4, i), 0.09f + 0.03f * H(5, i), 0.11f), c, 100 + i, 1, 0.18f, 0.38f, 0.12f);
            }
        });

        static void SplitLog(MeshBuilder b, Vector3 a0, Vector3 a1, float r0, float r1, int seed) =>
            b.Limb(new[] { a0, a1 }, new[] { r0, r1 }, Shade(Bark, (H(seed, 1) - 0.5f) * 0.2f), 5, 0.45f, seed, Cut, Cut);

        /// <summary>The fresh logs: two lying across, a teepee of five leaning in over them.</summary>
        public static Mesh Logs => logs ??= Build(b =>
        {
            SplitLog(b, V(-0.3f, 0.07f, -0.08f), V(0.3f, 0.07f, 0.06f), 0.055f, 0.05f, 7);
            SplitLog(b, V(-0.06f, 0.08f, -0.3f), V(0.08f, 0.08f, 0.3f), 0.05f, 0.05f, 8);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5 + 0.4f;
                SplitLog(b, V(Mathf.Cos(a) * 0.33f, 0.04f, Mathf.Sin(a) * 0.33f), V(Mathf.Cos(a) * 0.05f, 0.5f, Mathf.Sin(a) * 0.05f), 0.05f, 0.035f, 20 + i);
            }
        });

        /// <summary>Burnt down: charred chunks fallen into the ash.</summary>
        public static Mesh Burnt => burnt ??= Build(b =>
        {
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5 + 0.9f, r = 0.12f + 0.08f * H(30, i), len = 0.16f + 0.1f * H(31, i), t = a + 1.3f + H(32, i);
                var c = V(Mathf.Cos(a) * r, 0.07f, Mathf.Sin(a) * r);
                var d = V(Mathf.Cos(t) * len, 0.02f * (H(33, i) - 0.5f), Mathf.Sin(t) * len);
                b.Limb(new[] { c - d, c + d }, new[] { 0.045f, 0.04f }, Char, 5, 0.45f, 50 + i, Char, Char);
            }
        });

        /// <summary>The glow in the ash (and the burning ends of the charred chunks): drawn with an emissive material
        /// that the feature dims as the fire dies.</summary>
        public static Mesh Embers => embers ??= Build(b =>
        {
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Tau * H(60, i), r = 0.05f + 0.25f * H(61, i);
                b.Lump(V(Mathf.Cos(a) * r, 0.055f, Mathf.Sin(a) * r), 0.025f + 0.015f * H(62, i), Ember, 70 + i, 0, 0.25f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5 + 0.9f, r = 0.12f + 0.08f * H(30, i), len = 0.16f + 0.1f * H(31, i), t = a + 1.3f + H(32, i);
                var c = V(Mathf.Cos(a) * r, 0.07f, Mathf.Sin(a) * r);
                var d = V(Mathf.Cos(t) * len, 0.02f * (H(33, i) - 0.5f), Mathf.Sin(t) * len);
                b.Lump(c - d * 1.02f, 0.042f, Ember, 90 + i, 0, 0.15f);
            }
        }, null);

        /// <summary>The flames (for Shaders/flame.gdshader: UV.x the tongue's phase, UV.y how far up it).</summary>
        public static Mesh Flames => flames ??= Build(b => Tongues(b, Red, Orange, Yellow, Tip), null);

        /// <summary>The same flames burning sea-green, as the fires under the sea do (Tidecoil's bowls: Nagas/NagaHoldFeature.cs).</summary>
        public static Mesh SeaFlames => seaFlames ??= Build(b => Tongues(b, Palette.Hex("#1f9c94"), Palette.Hex("#2fc4b4"), Palette.Hex("#8ff0da"), Palette.Hex("#d6fff4")), null);
        static Mesh seaFlames;

        static void Tongues(MeshBuilder b, Color red, Color orange, Color yellow, Color tip)
        {
            Tongue(b, V(0, 0.04f, 0), 0.74f, 0.19f, yellow, tip, new Vector2(0.02f, -0.01f), 1);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5 + 0.2f;
                Tongue(b, V(Mathf.Cos(a) * 0.1f, 0.04f, Mathf.Sin(a) * 0.1f), 0.44f + 0.12f * H(80, i), 0.13f, orange, yellow, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.08f, 10 + i);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Tau * i / 7 + 0.6f;
                Tongue(b, V(Mathf.Cos(a) * 0.2f, 0.04f, Mathf.Sin(a) * 0.2f), 0.24f + 0.1f * H(81, i), 0.1f, red, orange, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.1f, 20 + i);
            }
        }

        static readonly Vector2[] TongueRows = { new(0.7f, 0f), new(1f, 0.17f), new(0.97f, 0.35f), new(0.74f, 0.55f), new(0.4f, 0.77f), new(0f, 1f) };

        /// <summary>One flame: a faceted teardrop turned about its own axis, leaning out toward its tip, twisting as it rises.</summary>
        static void Tongue(MeshBuilder b, Vector3 at, float h, float w, Color col, Color tip, Vector2 lean, int seed, int sides = 6)
        {
            int R = TongueRows.Length;
            var g = new Vector3[R, sides];
            float phase = H(seed, 7), spin = H(seed, 3) * 6f;
            for (int i = 0; i < R; i++)
            {
                var (r, y) = (TongueRows[i].X, TongueRows[i].Y);
                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.Tau * j / sides + i * 0.45f + spin;
                    g[i, j] = V(at.X + lean.X * y * y + Mathf.Cos(a) * r * w, at.Y + y * h, at.Z + lean.Y * y * y + Mathf.Sin(a) * r * w);
                }
            }
            Color RowCol(int i) => col.Lerp(tip, Mathf.Max(0f, TongueRows[i].Y - 0.35f) / 0.65f * 0.8f);
            var axis = at + Vector3.Up * (h * 0.4f);
            void Face(Vector3 p0, Vector3 p1, Vector3 p2, Color c0, Color c1, Color c2, float y0, float y1, float y2)
            {
                var n = (p1 - p0).Cross(p2 - p0);
                if (n.LengthSquared() < 1e-12f) return;
                n = n.Normalized();
                if (n.Dot((p0 + p1 + p2) / 3f - axis) < 0) n = -n;
                int a = b.Vert(p0, n, c0, new Vector2(phase, y0)), bb = b.Vert(p1, n, c1, new Vector2(phase, y1)), c = b.Vert(p2, n, c2, new Vector2(phase, y2));
                b.Tri(a, bb, c);
            }
            for (int i = 0; i < R - 1; i++)
            {
                Color c0 = RowCol(i), c1 = RowCol(i + 1);
                float y0 = TongueRows[i].Y, y1 = TongueRows[i + 1].Y;
                for (int j = 0; j < sides; j++)
                {
                    int j1 = (j + 1) % sides;
                    Face(g[i, j], g[i, j1], g[i + 1, j1], c0, c0, c1, y0, y0, y1);
                    Face(g[i, j], g[i + 1, j1], g[i + 1, j], c0, c1, c1, y0, y1, y1);
                }
            }
        }

        /// <summary>The log one sits on by the fire: lying along x on the ground (chocked), its top split flat at SeatTop;
        /// one sits on it facing -Z (Building/Model/Seating.cs "camp_log"). In the snow it has snow on its ends.</summary>
        public static Mesh SeatLog(bool snowy) => snowy ? seatLogSnow ??= BuildLog(true) : seatLog ??= BuildLog(false);

        static Mesh BuildLog(bool snowy) => Build(b =>
        {
            float y = SeatTop - LogR;
            b.Lump(V(-0.32f, 0.03f, 0.15f), V(0.06f, 0.05f, 0.07f), Bark.Darkened(0.1f), 197, 0, 0.15f);
            b.Lump(V(0.34f, 0.03f, -0.15f), V(0.06f, 0.05f, 0.07f), Bark.Darkened(0.1f), 203, 0, 0.15f);
            b.Limb(new[] { V(-LogLen / 2, y, 0), V(LogLen / 2, y, 0) }, new[] { LogR, LogR * 0.95f }, Bark, 8, 0.45f, 210, Cut, Cut);
            b.Box(V(0, SeatTop - 0.012f, 0), V(LogLen * 0.9f, 0.024f, 0.2f), Cut);
            if (snowy)
                foreach (float sx in new[] { -1f, 1f })
                    b.Lump(V(sx * (LogLen / 2 - 0.06f), SeatTop - 0.02f, 0.06f * sx), V(0.07f, 0.03f, 0.08f), Snow, 220 + (int)sx, 0, 0.12f);
        });

        static Mesh Build(System.Action<MeshBuilder> draw, Material mat = default)
        {
            var b = new MeshBuilder(mat ?? Mat.Toon);
            draw(b);
            return b.ToMesh();
        }
    }
}
