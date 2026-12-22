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
using Hearthwick.Building;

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
            int n = PropMeshes.N(12, 9);
            using (b.Of(Finish.Stone))
            {
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * i / n + (H(1, i) - 0.5f) * 0.16f, r = 0.52f + (H(2, i) - 0.5f) * 0.05f;
                    Color c = Shade(Palette.Stone, (H(3, i) - 0.6f) * 0.3f).Lerp(BuildingMesher.MossDark, H(9, i) < 0.25f ? 0.3f : 0f), soot = Palette.Hex("#3a332c");
                    var way = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    // (black on the side the flames lick)
                    b.Lump(way * r + Vector3.Up * 0.06f, V(0.13f + 0.035f * H(4, i), 0.1f + 0.045f * H(5, i), 0.12f), c, 100 + i, 1, 0.18f, 0.2f, 0.12f, m => c.Lerp(soot, Mathf.Clamp(-m.Dot(way) * 1.3f - 0.2f, 0f, 0.75f)), 0.3f);
                }
                for (int i = 0; i < PropMeshes.N(9, 0); i++) { float a = Mathf.Tau * H(14, i), r = 0.74f + 0.2f * H(15, i); b.Lump(V(Mathf.Cos(a) * r, 0.015f, Mathf.Sin(a) * r), V(0.05f, 0.032f, 0.045f), Shade(Palette.Stone, (H(16, i) - 0.5f) * 0.25f), 130 + i, 0, 0.15f); }
            }
            if (PropMeshes.Rich) Kettle(b);
        });

        /// <summary>Two forked poles with a bar over the fire (along z: the logs one sits on lie either side in x), a kettle on a chain.</summary>
        static void Kettle(MeshBuilder b)
        {
            Color iron = PropMeshes.Iron, pole = Bark.Darkened(0.1f);
            foreach (int s in new[] { -1, 1 })
            {
                PropMeshes.Loft(b, pole, 7, new[] { V(0.02f * s, -0.1f, s * 0.84f), V(0, 0.6f, s * 0.75f), V(0, 1.12f, s * 0.7f) }, new[] { 0.034f, 0.03f, 0.026f });
                foreach (int q in new[] { -1, 1 }) PropMeshes.Loft(b, pole, 6, new[] { V(0, 1.1f, s * 0.7f), V(q * 0.09f, 1.26f, s * 0.68f) }, new[] { 0.024f, 0.013f });
                PropMeshes.Loft(b, pole, 5, new[] { V(0, 0.7f, s * 0.74f), V(0.09f, 0.8f, s * 0.78f) }, new[] { 0.014f, 0.005f });
            }
            PropMeshes.Loft(b, Bark, 7, new[] { V(0, 1.17f, -0.86f), V(0.01f, 1.185f, 0), V(0, 1.16f, 0.84f) }, new[] { 0.024f, 0.026f, 0.022f });
            using var _ = b.Of(Finish.Metal);
            for (int k = 0; k < 4; k++)
                using (b.PushXf(new Transform3D(new Basis(k % 2 == 0 ? Vector3.Right : Vector3.Back, Mathf.Pi / 2f), V(0, 1.15f - 0.045f * k, 0)))) PropMeshes.Ring(b, Vector3.Zero, 0.024f, 0.006f, iron, 8, 4);
            b.Pipe(new[] { V(-0.135f, 0.87f, 0), V(-0.1f, 0.955f, 0), V(0, 0.99f, 0), V(0.1f, 0.955f, 0), V(0.135f, 0.87f, 0) }, 0.009f, iron, 10, 5);
            var p = Vector3.Up * 0.68f;
            PropMeshes.Turn(b, p, iron, 16, 0, 0, 0.1f, 0.005f, 0.155f, 0.05f, 0.165f, 0.11f, 0.13f, 0.18f, 0.142f, 0.2f, 0.13f, 0.206f, 0.1f, 0.2f);
            PropMeshes.Turn(b, p, iron.Lightened(0.1f), 14, 0.112f, 0.2f, 0.07f, 0.23f, 0.02f, 0.24f, 0.026f, 0.262f, 0, 0.277f);
            PropMeshes.Loft(b, iron, 7, new[] { V(0, 0.77f, -0.15f), V(0, 0.8f, -0.22f), V(0, 0.875f, -0.27f) }, new[] { 0.03f, 0.021f, 0.014f });
        }

        static void SplitLog(MeshBuilder b, Vector3 a0, Vector3 a1, float r0, float r1, int seed)
        {
            if (PropMeshes.Rich) PropMeshes.Log(b, a0, a1, (r0 + r1) * 0.5f, Shade(Bark, (H(seed, 1) - 0.5f) * 0.2f), seed);
            else b.Limb(new[] { a0, a1 }, new[] { r0, r1 }, Shade(Bark, (H(seed, 1) - 0.5f) * 0.2f), 5, 0.45f, seed, Cut, Cut);
        }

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
            using (b.Of(Finish.Stone)) foreach (int s in new[] { -1, 1 }) b.Lump(V(s * 0.33f, 0.03f, -s * 0.15f), V(0.09f, 0.06f, 0.08f), Palette.Stone, 200 + s, 1, 0.15f, 0.2f, 0.1f, box: 0.3f);
            // ridged bark, the rings at both its ends
            int m = PropMeshes.N(18, 9), rows = PropMeshes.N(5, 1);
            var g = new Vector3[rows + 1, m];
            for (int i = 0; i <= rows; i++)
                for (int k = 0; k < m; k++)
                {
                    float a = Mathf.Tau * k / m, r = LogR * (0.965f + ((k & 1) == 0 ? 0.035f : -0.035f) + 0.05f * (H(210 + i, k) - 0.5f));
                    g[i, k] = V(-LogLen / 2 + LogLen * i / rows, Mathf.Min(y + Mathf.Sin(a) * r, SeatTop - 0.02f), Mathf.Cos(a) * r);
                }
            using (b.Of(Finish.Wood)) b.Grid(g, Bark, wrapU: true, inside: (i, _) => V(g[i, 0].X, y, 0), colorAt: (i, k) => Shade(Bark, ((k & 1) == 0 ? 0.06f : -0.12f) + 0.1f * (H(220 + i, k) - 0.5f)));
            System.Span<Vector3> f = stackalloc Vector3[m];
            foreach (int s in new[] { -1, 1 })
                for (int q = 0; q < PropMeshes.N(4, 1); q++)
                {
                    for (int k = 0; k < m; k++) { var p = g[s < 0 ? 0 : rows, k]; f[k] = V(p.X + s * 0.002f * q, y + (p.Y - y) * (1f - 0.27f * q), p.Z * (1f - 0.27f * q)); }
                    using (b.Of(Finish.Wood)) b.Fan(Shade(Cut, (q & 1) == 0 ? 0.03f : -0.12f), V(s, 0, 0), f);
                }
            // split flat to sit on
            b.RoundBox(V(0, SeatTop - 0.015f, 0), V(LogLen * 0.93f, 0.03f, 0.23f), 0.01f, Cut, 1);
            if (PropMeshes.Rich && !snowy)
            {
                for (int k = 0; k < 6; k++) b.Lump(V(-0.4f + 0.15f * k + 0.05f * H(230, k), 0.16f + 0.12f * H(231, k), (k & 1) == 0 ? 0.165f : -0.165f), V(0.075f, 0.045f, 0.035f), BuildingMesher.MossDark.Lightened(0.1f * H(232, k)), 233 + k, 1, 0.15f);
                foreach (var (x, h) in new[] { (0.4f, 0.075f), (0.44f, 0.05f) }) { var p = V(x, 0.01f, 0.2f); PropMeshes.Turn(b, p, Palette.Hex("#f6ecd2"), 6, 0.016f, 0, 0.012f, h); PropMeshes.Turn(b, p, Palette.Hex("#d8402f"), 9, 0.012f, h - 0.012f, 0.045f, h - 0.005f, 0.038f, h + 0.018f, 0.015f, h + 0.034f, 0, h + 0.036f); }
            }
            if (snowy)
                foreach (float sx in new[] { -1f, 1f })
                    b.Lump(V(sx * (LogLen / 2 - 0.06f), SeatTop - 0.01f, 0.06f * sx), V(0.09f, 0.04f, 0.11f), Snow, 220 + (int)sx, 1, 0.1f);
        });

        static Mesh Build(System.Action<MeshBuilder> draw, Material mat = default)
        {
            var b = new MeshBuilder(mat ?? Mat.Toon);
            draw(b);
            return b.ToMesh();
        }
    }
}
