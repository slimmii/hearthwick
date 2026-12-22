// By the water (sketched in tools/blender_sketch/decorlook.py): the lighthouse on its rocks, the sailing boats of the harbour,
// its treadwheel crane, the quay's stones, piers and docks of planks on piles, the wooden bridges between their stone piers.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.World
{
    public static partial class DecorMeshes
    {
        static readonly Color Tar = Palette.Hex("#2b2f38"), Weed = Palette.Hex("#5f7a3e");

        // ------------------------------------------------------------------ the lighthouse

        /// <summary>The lighthouse's tower: how high it is from its foot (LightFoot over the ground) to its gallery, and its radius below and
        /// above.</summary>
        public const float LightH = 15f, LightFoot = 0.6f, LightR0 = 2.3f, LightR1 = 1.5f;

        public static void Lighthouse(MeshBuilder b, bool snow)
        {
            const float h = LightH, r0 = LightR0, r1 = LightR1, top = LightFoot + LightH;
            Color red = Palette.Hex("#c8463a"), white = Palette.Hex("#f7f2e8"), gold = Palette.Gold;
            float R(float y) => Mathf.Lerp(r0, r1, (y - LightFoot) / h) + 0.55f * Mathf.Pow(Mathf.Max(0f, 1f - (y - LightFoot) / 2.2f), 2f);
            // the tower in its bands, a hoop between two
            const int bands = 5;
            int seg = N(32, 14);
            b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
            for (int i = 0; i < bands; i++)
            {
                int n = i == 0 ? N(6, 3) : 2;
                var prof = new Vector2[n + 1];
                for (int q = 0; q <= n; q++) { float y = LightFoot + h * (i + q / (float)n) / bands; prof[q] = new Vector2(R(y), y); }
                b.Lathe(Vector3.Zero, prof, i % 2 == 0 ? white : red, seg);
            }
            b.Use(Mat.Toon); b.UvScale = 1f;
            for (int i = 1; i < bands; i++)
            {
                float y = LightFoot + h * i / bands, r = R(y);
                b.Lathe(Y * y, new Vector2[] { new(r - 0.02f, -0.09f), new(r + 0.06f, -0.07f), new(r + 0.06f, 0.07f), new(r - 0.02f, 0.09f) }, (i & 1) == 1 ? Palette.Stone.Lightened(0.15f) : Tar, seg);
            }
            using (b.Of(Finish.Stone)) b.Cylinder(Y * -1.5f, Y * 0.62f, 2.9f, 2.88f, BuildingMesher.StoneMortar, seg, false, true);
            for (int r = 0; r < N(4, 1); r++) RingStones(b, Vector3.Zero, 3.02f - 0.03f * r, Rich ? -0.55f + r * 0.3f : -0.6f, Rich ? -0.25f + r * 0.3f : 0.64f, 20, 0.4f, 51 + r, null, snow ? 0f : 0.3f);
            using (b.Of(Finish.Stone))
                for (int k = 0; k < N(22, 9); k++)
                {
                    float a = Mathf.Tau * k / N(22, 9) + 0.1f * H(k, 1), q = 3.15f + 0.55f * H(k, 2);
                    if (Mathf.Abs(Mathf.AngleDifference(a, -Mathf.Pi / 2f)) < 0.33f) continue;   // (the steps)
                    var c = Palette.Hex("#77736f").Lerp(BuildingMesher.MossDark, H(k, 7) > 0.6f ? 0.5f : 0f);
                    b.Lump(D(a) * q + Y * (-0.05f + 0.1f * H(k, 6)), V(0.4f + 0.35f * H(k, 3), 0.28f + 0.3f * H(k, 4), 0.4f + 0.3f * H(k, 5)), c, k, N(1, 0), 0.22f, 0.16f, 0.09f, box: 0.35f, colorAt: snow ? n => n.Y > 0.5f ? SnowC : c : null);
                }

            // the gallery on its corbels, an iron rail with scrolls
            for (int k = 0; k < N(12, 6); k++)
            {
                var d = D(Mathf.Tau * k / N(12, 6));
                Loft(b, white, 7, new[] { d * R(top - 0.9f) + Y * (top - 0.95f), d * (r1 + 0.28f) + Y * (top - 0.55f), d * (r1 + 0.62f) + Y * (top - 0.08f) }, new[] { 0.07f, 0.09f, 0.1f });
            }
            using (b.Of(Finish.Metal))
            {
                Turn(b, Vector3.Zero, Tar, 28, r1 - 0.1f, top - 0.1f, r1 + 0.68f, top - 0.1f, r1 + 0.78f, top - 0.04f, r1 + 0.78f, top + 0.1f, r1 + 0.7f, top + 0.16f);
                b.Cylinder(Y * (top + 0.1f), Y * (top + 0.16f), r1 + 0.7f, r1 + 0.7f, Tar.Lightened(0.08f), seg, false, true);
                int posts = N(16, 10);
                for (int k = 0; k < posts; k++)
                {
                    float a = Mathf.Tau * k / posts; var d = D(a);
                    var p = d * (r1 + 0.66f) + Y * (top + 0.16f);
                    if (Rich) Turn(b, p, Tar, 7, 0.045f, 0, 0.03f, 0.08f, 0.022f, 0.5f, 0.04f, 0.54f, 0.022f, 0.58f, 0.022f, 0.92f, 0.05f, 0.98f, 0, 1.05f);
                    else b.Cylinder(p, p + Y * 0.98f, 0.03f, 0.03f, Tar, 4, false, false);
                    float am = a + Mathf.Pi / posts; Vector3 m = D(am) * (r1 + 0.65f) + Y * (top + 0.56f), t = V(-Mathf.Sin(am), 0, Mathf.Cos(am));
                    foreach (int s in Sides) b.Scroll(m + t * (s * 0.12f), t * s, Y, 0.13f, 0.03f, 2.6f, 1.1f, 0.014f, Tar, 10, 4);
                }
                foreach (float y in new[] { 0.24f, 0.92f })
                {
                    var rail = new Vector3[N(33, 13)];
                    for (int k = 0; k < rail.Length; k++) rail[k] = D(Mathf.Tau * k / (rail.Length - 1f)) * (r1 + 0.66f) + Y * (top + 0.16f + y);
                    if (Rich || y > 0.5f) b.Tube(rail, 0.026f, Tar, N(5, 4), false);
                }
            }

            // the lantern room: a drum, diamond panes, the lens in it, a copper dome
            Turn(b, Vector3.Zero, red, 16, 1.32f, top + 0.16f, 1.32f, top + 0.55f, 1.38f, top + 0.58f, 1.38f, top + 0.66f, 1.2f, top + 0.68f);
            b.Use(Mat.NightGlow);
            Turn(b, Vector3.Zero, Palette.Glass, 16, 1.22f, top + 0.66f, 1.22f, top + 2.1f);
            b.Use(Mat.Toon);
            using (b.Of(Finish.Metal))
                for (int k = 0; k < 8; k++)
                {
                    float a0 = Mathf.Tau * k / 8f, a1 = Mathf.Tau * (k + 1) / 8f;
                    b.Cylinder(D(a0) * 1.25f + Y * (top + 0.64f), D(a0) * 1.25f + Y * (top + 2.12f), 0.045f, 0.045f, Tar, N(6, 4), false, false);
                    if (!Rich) continue;
                    foreach (int s in Sides)
                    {
                        var p = new Vector3[4];
                        for (int i = 0; i < 4; i++) p[i] = D(Mathf.Lerp(a0, a1, s > 0 ? i / 3f : 1f - i / 3f)) * 1.245f + Y * (top + 0.68f + 1.42f * i / 3f);
                        b.Tube(p, 0.016f, Tar, 4, false);
                    }
                }
            Color cop = snow ? Palette.Hex("#58a08c").Lerp(SnowC, 0.8f) : Palette.Hex("#58a08c");
            Vector2[] dome = { new(1.2f, top + 2.06f), new(1.55f, top + 2.08f), new(1.56f, top + 2.16f), new(1.36f, top + 2.3f), new(1.22f, top + 2.55f), new(0.95f, top + 2.85f), new(0.5f, top + 3.08f), new(0.24f, top + 3.16f), new(0.2f, top + 3.32f), new(0.3f, top + 3.38f), new(0.3f, top + 3.46f), new(0, top + 3.6f) };
            using (b.Of(Finish.Metal))
            {
                b.Lathe(Vector3.Zero, dome, cop, N(24, 12));
                for (int k = 0; k < N(8, 0); k++)
                {
                    var d = D(Mathf.Tau * k / 8f); var p = new Vector3[6];
                    for (int i = 0; i < 6; i++) p[i] = d * (dome[i + 2].X + 0.012f) + Y * dome[i + 2].Y;
                    b.Sweep(p, Same(0.03f, 6), Same(0.035f, 6), cop.Lightened(0.14f), 5);
                    Loft(b, gold, 5, new[] { d * 1.55f + Y * (top + 2.12f), d * 1.72f + Y * (top + 2.2f), d * 1.72f + Y * (top + 2.36f) }, new[] { 0.03f, 0.026f, 0.008f });
                }
                b.Sphere(Y * (top + 3.66f), 0.17f, gold, N(8, 4), N(12, 6));
            }
            BuildingMesher.Weathercock(b, Y * (top + 3.7f), X);

            // windows winding up with the stair, the door under its hood, a lifebelt
            int w0 = 0;
            foreach (var (wy, a) in new[] { (3.9f, 0f), (6.6f, 0.5f), (9.4f, 0.95f), (12.4f, 1.4f) })
            {
                Vector3 n = V(-Mathf.Sin(a), 0, -Mathf.Cos(a)), u = V(-Mathf.Cos(a), 0, Mathf.Sin(a)), p = n * (R(wy) - 0.02f) + Y * wy;
                Window(b, p, u, n, 0.5f, 0.78f, 11 + w0, Palette.Stone.Lightened(0.05f), null, w0 == 0, 0.07f);
                if (Rich) using (b.Of(Finish.Stone)) for (int k = 0; k < 5; k++) { float t = (k - 2) / 2f; BuildingMesher.Pillow(b, p + Y * (0.8f + 0.16f * (1f - t * t)) + u * (t * 0.3f - 0.085f), u, Y, n, 0.16f, 0.2f, 0.2f, StoneOf(5, k, null, 0f).Lightened(0.12f), k + w0 * 7, 0.02f, 0.01f); }
                w0++;
            }
            float zd = -R(1.6f) - 0.16f;
            using (b.Of(Finish.Stone)) b.Box(V(0, 1.62f, zd + 0.3f), V(1.5f, 2.2f, 0.6f), Palette.Stone.Lightened(0.05f));
            Palings(b, V(0, 1.6f, zd - 0.02f), X, Fwd, 1f, 1.95f, 0.06f, 5, Palette.Hex("#3f6ea8"), 5);
            using (b.Of(Finish.Metal)) foreach (float y in new[] { 1.05f, 2.15f }) b.Box(V(0.08f, y, zd - 0.06f), V(0.8f, 0.08f, 0.02f), Iron);
            Knob(b, V(-0.36f, 1.6f, zd - 0.05f), 0.04f);
            foreach (int s in Sides) for (int k = 0; k < N(5, 1); k++) using (b.Of(Finish.Stone)) b.RoundBox(V(s * 0.66f, 0.62f + 2.05f * (k + 0.5f) / N(5, 1), zd), V((k & 1) == 0 ? 0.36f : 0.28f, 2.05f / N(5, 1) - 0.015f, 0.2f), 0.03f, StoneOf(9, k + s, null, 0f).Lightened(0.08f), 1);
            if (Rich) BuildingMesher.Hood(b, V(0, 0.62f, zd + 0.05f), X, Fwd, 1f, 1.95f, 5, red, "rooftiles", snow);
            else b.Box(V(0, 2.85f, zd - 0.25f), V(1.7f, 0.12f, 0.8f), red);
            WallLamp(b, V(0.98f, 2.1f, -R(2.1f) + 0.1f), X, Fwd);
            for (int k = 0; k < 3; k++) using (b.Of(Finish.Stone)) b.RoundBox(V(0, 0.42f - 0.18f * k, -3.05f - 0.32f * k), V(1.7f + 0.2f * k, 0.2f, 0.56f), 0.04f, Palette.Stone.Lightened(0.06f), 1);
            var bn = V(-0.58f, 0, -0.814f); var bu = V(-bn.Z, 0, bn.X);
            LifeBelt(b, bn * (R(1.75f) + 0.06f) + Y * 1.75f, bu, bn, red, white);
        }

        static void LifeBelt(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, Color c0, Color c1)
        {
            int parts = 8, m = N(3, 1), s = N(8, 5);
            for (int k = 0; k < parts; k++)
            {
                var g = new Vector3[m + 1, s];
                for (int i = 0; i <= m; i++)
                {
                    float t = Mathf.Tau * (k + i / (float)m) / parts; var d = u * Mathf.Cos(t) + Y * Mathf.Sin(t);
                    for (int j = 0; j < s; j++) { float q = Mathf.Tau * j / s; g[i, j] = c + d * (0.3f + 0.085f * Mathf.Cos(q)) + n * (0.085f * Mathf.Sin(q)); }
                }
                b.Grid(g, (k & 1) == 0 ? c1 : c0, wrapU: true, inside: (i, _) => { float t = Mathf.Tau * (k + i / (float)m) / parts; return c + (u * Mathf.Cos(t) + Y * Mathf.Sin(t)) * 0.3f; });
            }
        }

        // ------------------------------------------------------------------ a sailing boat

        /// <summary>A sailing boat on the water (its waterline about y = 0.15), its bow at -Z: a clinker hull, a gaff sail and a jib with
        /// painted cloths and a patch, an eye at the bow.</summary>
        public static void SailBoat(MeshBuilder b, int seed)
        {
            const float L = 5.4f;
            Color hull = Palette.Hex((seed % 3) switch { 0 => "#3f6ea8", 1 => "#3f8a6a", _ => "#b8432f" }), stripe = seed % 3 == 1 ? Honey : Red, sail = seed % 3 == 1 ? Palette.Hex("#c9694a") : Palette.Hex("#fbf4e4");
            (float X, float Y, float Z) Rib(float t, float k)
            {
                float w = 1.02f * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Min(1f, 0.05f + t * 0.8f)), 0.58f), top = 0.8f + 0.42f * Mathf.Pow(1f - t, 3) + 0.2f * t * t * t, keel = -0.42f + 0.6f * Mathf.Pow(1f - t, 5) + 0.25f * Mathf.Pow(t, 5);
                return (w * Mathf.Pow(k, 0.55f) * (0.6f + 0.4f * Mathf.Sqrt(k)), keel + (top - keel) * Mathf.Pow(k, 1.3f), -L / 2 + L * t);
            }
            Vector3 At(float t, float k, float s, float in_ = 0f) { var (x, y, z) = Rib(t, k); return V(s * Mathf.Max(0f, x - in_), y, z); }
            int n = N(20, 8), strakes = N(6, 3);
            foreach (int s in Sides)
                using (b.Of(Finish.Wood))
                {
                    for (int q = 0; q < strakes; q++)
                    {
                        float k0 = q / (float)strakes, k1 = (q + 1f) / strakes; var g = new Vector3[n + 1, 2]; var gi = new Vector3[n + 1, 2];
                        for (int i = 0; i <= n; i++)
                        {
                            float t = i / (float)n; float lap = q > 0 ? 1f : 0f;
                            g[i, 0] = At(t, k0, s) + V(s * 0.025f, -0.018f, 0) * lap; g[i, 1] = At(t, k1, s);
                            gi[i, 0] = At(t, k0, s, 0.05f); gi[i, 1] = At(t, k1, s, 0.05f);
                        }
                        float up = (q + 0.5f) / strakes;
                        b.Grid(g, Tone(up < 0.34f ? Red.Darkened(0.2f) : up < 0.83f ? hull : White, 0.06f * (q & 1)), inside: (i, _) => V(0, 0.6f, g[i, 0].Z));
                        if (up > 0.5f) b.Grid(gi, Tone(Pale, -0.06f * (q & 1)), inside: (i, j) => gi[i, j] + V(s, 0, 0));
                    }
                    var rim = new Vector3[n + 1];
                    for (int i = 0; i <= n; i++) rim[i] = At(i / (float)n, 1f, s) + Y * 0.015f;
                    b.Sweep(rim, Same(0.055f, n + 1), Same(0.04f, n + 1), Dark, N(6, 4));
                }
            // the transom, the stem with its gilt scroll, the rudder and its tiller
            Span<Vector3> tr = stackalloc Vector3[11];
            for (int i = 0; i < 6; i++) { tr[i] = At(1f, 1f - i * 0.2f, 1f); tr[10 - i] = At(1f, 1f - i * 0.2f, -1f); }
            tr[5] = At(1f, 0f, 1f);
            b.Fan(hull, Z, tr); b.Fan(Pale.Darkened(0.1f), Fwd, tr);
            Loft(b, Dark, 7, new[] { V(0, -0.38f, -1.7f), V(0, -0.05f, -2.35f), V(0, 0.6f, -2.76f), V(0, 1.38f, -2.86f), V(0, 1.58f, -2.78f) }, new[] { 0.07f, 0.08f, 0.08f, 0.07f, 0.05f }, 0.8f);
            using (b.Of(Finish.Metal)) b.Scroll(V(0, 1.54f, -2.72f), Fwd, Y, 0.12f, 0.02f, -0.6f, 1.3f, 0.035f, Palette.Gold);
            b.Sweep(new[] { V(0, -0.3f, 2.74f), V(0, 0.3f, 2.84f), V(0, 1.02f, 2.86f) }, new[] { 0.16f, 0.14f, 0.07f }, new[] { 0.03f, 0.03f, 0.03f }, Dark, 6, up: new[] { Z });
            Rod(b, 0.028f, Pale, V(0, 1.05f, 2.86f), V(0, 1.1f, 2.2f), V(0.04f, 1.08f, 1.7f));
            // the deck's boards, thwarts
            for (int i = 0; i < N(10, 3); i++)
            {
                float a = -2.0f + 4.5f * i / N(10, 3), e = -2.0f + 4.5f * (i + 1) / N(10, 3) - 0.015f; const float y = 0.4f;
                float W(float z) => Rib((z + L / 2) / L, 0.72f).X;
                b.Fan(Vary(Pale, 2, i, 0.14f), Y, [V(-W(a), y, a), V(W(a), y, a), V(W(e), y, e), V(-W(e), y, e)]);
            }
            foreach (float z in new[] { -1.3f, 0.5f, 1.75f }) b.RoundBox(V(0, 0.66f, z), V(Rib((z + L / 2) / L, 0.86f).X * 2f - 0.08f, 0.07f, 0.34f), 0.02f, Pale, 1);
            foreach (int s in Sides) { var p = At(0.13f, 0.88f, s); var en = V(s, 0.15f, -0.75f).Normalized(); Rosette(b, p + en * 0.03f, V(en.Z, 0, -en.X).Normalized(), en, 0.11f, White, Palette.Ink, 8); }

            // the mast and its spars
            var m = V(0, 0, -0.55f);
            using (b.Of(Finish.Wood)) Turn(b, m, Wood, 9, 0.09f, 0.1f, 0.085f, 2f, 0.06f, 5.3f, 0.09f, 5.34f, 0.09f, 5.42f, 0.04f, 5.5f, 0, 5.62f);
            Vector3 boom0 = m + V(0, 1.25f, 0.1f), boom1 = m + V(0.35f, 1.3f, 2.95f), gaff0 = m + V(0, 3.8f, 0.1f), gaff1 = m + V(0.2f, 5f, 1.9f);
            b.Limb(boom0, boom1, 0.045f, 0.035f, Wood, N(7, 5)); b.Limb(gaff0, gaff1, 0.04f, 0.03f, Wood, N(7, 5));
            int rows = N(10, 5), cols = N(8, 4);
            Vector3 Main(int i, int j)
            {
                float t = i / (float)rows, u = j / (float)cols, belly = Mathf.Sin(Mathf.Pi * u) * Mathf.Sin(Mathf.Pi * (0.12f + 0.8f * t));
                return boom0.Lerp(gaff0, t).Lerp(boom1.Lerp(gaff1, t), u) + X * (0.42f * belly);
            }
            Vector3 ja = m + V(0, 4.7f, -0.1f), jb = V(0, 1.25f, -2.95f), jc = m + V(-0.05f, 1.25f, -0.2f);
            int jr = N(8, 4), jn = N(5, 3);
            Vector3 Jib(int i, int j) { float t = i / (float)jr, u = j / (float)jn; return ja.Lerp(jb, t).Lerp(ja.Lerp(jc, t), u) + X * (0.24f * Mathf.Sin(Mathf.Pi * u) * Mathf.Sin(Mathf.Pi * t)); }
            void Cloth(Func<int, int, Vector3> at, int i0, int across, Color c)
            {
                var g = new Vector3[2, across + 1];
                for (int i = 0; i < 2; i++) for (int j = 0; j <= across; j++) g[i, j] = at(i0 + i, j);
                using (b.Of(Finish.Cloth)) b.Grid(g, c, inside: (i, j) => g[i, j] - X, doubleSided: true, backColorAt: (_, _) => c.Darkened(0.08f));
            }
            for (int i = 0; i < rows; i++) Cloth(Main, i, cols, Rich ? i is 1 or 3 ? stripe : sail.Darkened(0.03f * (i & 1)) : i == 1 ? stripe : sail);
            for (int i = 0; i < jr; i++) Cloth(Jib, i, jn, i == jr - 2 ? stripe : sail.Darkened(0.03f * (i & 1)));
            if (Rich)
            {
                // reef points, a patch, the lacing
                for (int j = 1; j < cols; j++) foreach (int s in Sides) { var p = Main(5, j); b.Limb(new[] { p + X * (s * 0.02f), p + V(s * 0.035f, -0.1f, 0.01f), p + V(s * 0.03f, -0.2f, -0.01f) }, new[] { 0.008f, 0.008f, 0.006f }, Hemp, 3); }
                for (int i = 0; i <= rows; i += 2) { var p = Main(i, 0); b.Beam(p, m + V(0, p.Y, -0.09f), 0.016f, 0.03f, Hemp); }
                var q = Main(7, 4); Vector3 pu = (Main(7, 5) - q).Normalized(), pv = (Main(8, 4) - q).Normalized();
                using (b.Of(Finish.Cloth)) foreach (int s in Sides) { var o = q + X * (s * 0.02f); b.Fan(Palette.Hex("#e8c07a"), X * s, [o - pu * 0.16f - pv * 0.14f, o + pu * 0.17f - pv * 0.16f, o + pu * 0.18f + pv * 0.15f, o - pu * 0.15f + pv * 0.17f]); }
            }
            b.Limb(V(0, 1.03f, -2.5f), V(0, 1.3f, -3.5f), 0.05f, 0.03f, Wood, N(7, 5));
            foreach (int s in Sides) foreach (float t in Rich ? new[] { 0.42f, 0.52f } : new[] { 0.45f }) b.Cylinder(m + Y * 4.9f, At(t, 1f, s), 0.012f, 0.012f, Hemp.Darkened(0.2f), 3, false, false);
            b.Cylinder(m + Y * 5.3f, V(0, 1.28f, -3.45f), 0.012f, 0.012f, Hemp.Darkened(0.2f), 3, false, false);
            Pennant(b, m + Y * 5.5f, Z, 0.95f, 0.13f, stripe);
            using (b.PushXf(new Transform3D(Basis.Identity.Scaled(V(0.62f, 0.62f, 0.62f)), V(-0.35f, 0.4f, 1.15f)))) { PropMeshes.Build(b, "barrel", -1, 8); Plain(b); }
            for (int k = 0; k < N(4, 1); k++) Ring(b, V(0.4f, 0.43f + 0.035f * k, 1.1f), 0.2f - 0.02f * k, 0.022f, Hemp, N(12, 8), 5);
        }

        /// <summary>A pennant flying from p along `way`.</summary>
        static void Pennant(MeshBuilder b, Vector3 p, Vector3 way, float len, float half, Color c)
        {
            int n = N(8, 3); var side = way.Cross(Y).Normalized(); var g = new Vector3[2, n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; var q = p + way * (len * t) + side * (0.1f * len * Mathf.Sin(t * 7f) * t) - Y * (0.05f * len * t); float h = half * (1f - 0.96f * t); g[0, i] = q - Y * h; g[1, i] = q + Y * h; }
            using (b.Of(Finish.Cloth)) b.Grid(g, c, inside: (i, j) => g[i, j] - side, doubleSided: true, backColorAt: (_, _) => c.Darkened(0.12f));
        }

        // ------------------------------------------------------------------ the crane

        /// <summary>The harbour's crane: a boarded house that turns on its post, a treadwheel either side of it, a jib over -Z with a crate on
        /// its rope.</summary>
        public static void Crane(MeshBuilder b, bool snow)
        {
            Color board = Palette.Hex("#7a5642");
            for (int r = 0; r < 2; r++) RingStones(b, Vector3.Zero, 1.15f, r * 0.24f, 0.24f + r * 0.24f, 11, 0.7f, 70 + r);
            using (b.Of(Finish.Stone)) b.Cylinder(Vector3.Zero, Y * 0.47f, 1.0f, 1.0f, BuildingMesher.StoneMortar, N(16, 8), false, true);
            Turn(b, Vector3.Zero, Dark, 12, 0.5f, 0.4f, 0.42f, 0.5f, 0.36f, 1.5f, 0.5f, 1.62f, 0.5f, 1.72f);
            for (int k = 0; k < 4; k++) { var d = D(Mathf.Tau * k / 4f + 0.78f); Loft(b, Wood, 7, new[] { d * 0.95f + Y * 0.45f, d * 0.5f + Y, d * 0.36f + Y * 1.4f }, Same(0.08f, 3)); }
            b.RoundBox(V(0, 1.82f, 0.1f), V(2.1f, 0.2f, 2.3f), 0.05f, Dark, 2);
            foreach (int s in Sides)
            {
                Palings(b, V(s * 0.8f, 2.75f, 0.09f), Z, X * s, 1.9f, 1.7f, 0.06f, 8, board, 2 + s);
                foreach (float z in new[] { -0.88f, 1.05f }) b.RoundBox(V(s * 0.8f, 2.75f, z), V(0.16f, 1.8f, 0.16f), 0.03f, Dark, 1);
                using (b.PushXf(Turned(Z, Mathf.Pi / 2f, V(s * 1.12f, 2.75f, 0.1f)))) CartWheel(b, 0.98f, 0.3f, 10, Wood);
            }
            Palings(b, V(0, 2.75f, 1.08f), X, Z, 1.6f, 1.7f, 0.06f, 7, board, 9);
            b.Box(V(0, 3.0f, 0.15f), V(1.5f, 1.1f, 1.7f), Shadow);
            BuildingMesher.SweptGable(b, 1.12f, 3.5f, 1f, -1.25f, 1.4f, "shingles", Palette.Hex("#8a6a52"), Dark, 9, 0.2f, 0.06f, snow, 0.12f, 0.9f);
            Vector3 j0 = V(0, 2.1f, -0.7f), j1 = V(0, 5.7f, -3.9f);
            foreach (int s in Sides)
            {
                Loft(b, Wood, 7, new[] { j0 + X * (s * 0.28f), j0.Lerp(j1, 0.5f) + X * (s * 0.2f), j1 + X * (s * 0.1f) }, new[] { 0.1f, 0.09f, 0.075f });
                b.Limb(V(s * 0.5f, 4.3f, -0.2f), j0.Lerp(j1, 0.78f) + X * (s * 0.14f), 0.035f, 0.035f, Dark, N(6, 4));
            }
            foreach (float t in new[] { 0.2f, 0.4f, 0.6f, 0.8f }) { var p = j0.Lerp(j1, t); b.Beam(p - X * 0.26f, p + X * 0.26f, 0.07f, 0.07f, Pale); }
            using (b.Of(Finish.Metal)) b.TurnedX(j1, 1f, new Vector2[] { new(0, -0.06f), new(0.24f, -0.06f), new(0.24f, -0.035f), new(0.18f, 0), new(0.24f, 0.035f), new(0.24f, 0.06f), new(0, 0.06f) }, Iron, N(14, 8));
            var e = j1 + V(0, -2.4f, -0.24f);
            b.Rope(new[] { V(0, 3.2f, 0.1f), j0.Lerp(j1, 0.6f) + Y * 0.3f, j1 + Y * 0.24f }, 0.022f, Hemp, N(5, 3)); b.Rope(new[] { j1 + Z * -0.24f, j1.Lerp(e, 0.5f) + Z * -0.12f, e }, 0.022f, Hemp, N(5, 3));
            using (b.Of(Finish.Metal)) Turn(b, e, Iron, 8, 0, -0.08f, 0.06f, -0.05f, 0.09f, 0.05f, 0.06f, 0.14f, 0, 0.16f);
            for (int k = 0; k < 4; k++) { var d = D(k * Mathf.Pi / 2f + 0.5f); b.Rope(new[] { e, e - Y * 0.4f + d * 0.32f, e - Y * 0.95f + d * 0.4f }, 0.014f, Hemp, N(4, 3)); }
            using (b.PushXf(Turned(Y, 0.3f, e - Y * 1.42f))) { PropMeshes.Build(b, "crate", -1, 6); Plain(b); }
        }

        // ------------------------------------------------------------------ quays, piers and bridges

        /// <summary>A row of planks across from z0 to z1 (z0 the greater), their tops at y, each a little askew.</summary>
        internal static void Planks(MeshBuilder b, float w, float z0, float z1, float y, int seed, bool snow = false)
        {
            float len = z0 - z1;
            if (!Rich) { b.Use(Mat.Pattern("boards")); b.UvScale = ProcTex.Metres("boards"); b.Box(V(0, y - 0.07f, (z0 + z1) / 2), V(w, 0.14f, len), snow ? SnowC : Pale); b.Use(Mat.Toon); b.UvScale = 1f; return; }
            int n = Math.Max(1, Mathf.RoundToInt(len / 0.31f));
            for (int i = 0; i < n; i++)
            {
                var c = Vary(Pale, seed, i, 0.24f);
                if (H(seed + 1, i) < 0.12f) c = c.Lerp(Palette.Hex("#9a9184"), 0.45f);
                using (b.PushXf(Turned(Y, (H(seed + 2, i) - 0.5f) * 0.012f, V((H(seed + 3, i) - 0.5f) * 0.05f, y - 0.05f - 0.012f * H(seed + 4, i), z0 - len * (i + 0.5f) / n)))) b.Box(Vector3.Zero, V(w + 0.1f * (H(seed + 5, i) - 0.5f), 0.1f, len / n - 0.018f), c);
                if ((i & 1) == 0) foreach (int s in Sides) b.Rivet(V(s * (w / 2 - 0.2f), y - 0.004f, z0 - len * (i + 0.5f) / n), Y, 0.022f, Iron);
                if (snow && H(seed + 6, i) < 0.7f) b.Box(V((H(seed + 7, i) - 0.5f) * 0.3f, y + 0.015f, z0 - len * (i + 0.5f) / n), V(w * 0.8f, 0.03f, len / n), SnowC);
            }
        }

        /// <summary>A pile driven into the bed: from y0 up to y1, banded, weed and barnacles where the water (at `water`) washes it, a rope
        /// wound round some.</summary>
        internal static void Pile(MeshBuilder b, Vector3 at, float y0, float y1, float water, int seed, float r = 0.13f)
        {
            var top = at + Y * y1; var foot = at + Y * y0 + V((H(seed, 1) - 0.5f) * 0.12f, 0, (H(seed, 2) - 0.5f) * 0.12f);
            b.Limb(foot, top, r * 1.12f, r, Vary(Dark, seed, 3, 0.16f), N(9, 6));
            if (!Rich) return;
            Turn(b, top, InSnow ? SnowC : Dark.Lightened(0.12f), 9, r + 0.02f, -0.03f, r + 0.025f, 0.01f, r * 0.7f, 0.06f, 0, 0.09f);
            using (b.Of(Finish.Metal)) Turn(b, top - Y * 0.14f, Iron, 10, r, -0.03f, r + 0.018f, -0.025f, r + 0.018f, 0.025f, r, 0.03f);
            if (H(seed, 4) < 0.4f) for (int k = 0; k < 3; k++) Ring(b, top - Y * (0.24f + 0.04f * k), r + 0.012f, 0.02f, Hemp, 10, 5);
            if (float.IsNaN(water) || water < y0) return;
            var wl = at + Y * water;
            using (b.Of(Finish.Wet)) Turn(b, wl, Weed.Darkened(0.15f), 9, r + 0.006f, -0.5f, r + 0.02f, -0.3f, r + 0.022f, 0.02f, r + 0.006f, 0.12f + 0.08f * H(seed, 5));
            for (int k = 0; k < 6; k++) { var d = D(k * 1.05f + seed); b.Lump(wl + d * (r + 0.015f) + Y * (0.16f * H(seed + 1, k) - 0.02f), 0.026f, Palette.Hex("#d9d2c0"), seed + k, -1, 0f); }
        }

        /// <summary>Ropes slung from post to post (their tops) and what hangs in them.</summary>
        internal static void Swag(MeshBuilder b, Vector3 a, Vector3 c, float drop, float r = 0.024f)
        {
            int n = N(7, 3); var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = a.Lerp(c, t) - Y * (drop * 4f * t * (1f - t)); }
            b.Rope(p, r, Hemp, N(5, 3));
        }

        public const int QuaySteps = 4;
        public const float QuayStep = 0.36f;

        /// <summary>The harbour's quay: courses of stones along its front and ends, a coping, cobbles, iron bollards with ropes on them; w
        /// long, d deep about z, its top at y.</summary>
        public static void Quay(MeshBuilder b, float w, float d, float y, float z, float water)
        {
            float zf = z - d / 2;
            using (b.Of(Finish.Stone)) b.Box(V(0, y - 1.72f, z), V(w - 0.1f, 3.4f, d - 0.1f), Rich ? BuildingMesher.StoneMortar : Palette.Stone);
            b.Use(Mat.Pattern("cobble")); b.UvScale = ProcTex.Metres("cobble");
            b.Box(V(0, y - 0.05f, z + 0.2f), V(w - 0.1f, 0.1f, d - 0.5f), Palette.Hex("#cfc4ae"));
            b.Use(Mat.Toon); b.UvScale = 1f;
            if (Rich)
            {
                ReadOnlySpan<float> rows = [y - 2.6f, y - 2.05f, y - 1.55f, y - 1.05f, y - 0.6f, y - 0.16f];
                BuildingMesher.StoneRun(b, s => (V(s - w / 2, 0, zf + 0.05f), X, Fwd), 0, w, rows, 81, 0.1f, 0.6f, 1.25f, 0.35f);
                foreach (int s in Sides) BuildingMesher.StoneRun(b, q => (V(s * (w / 2 - 0.05f), 0, z - d / 2 + q), Z, X * s), 0, d, rows, 83 + s, 0.1f, 0.6f, 1.25f, 0.35f);
                BuildingMesher.StoneRun(b, q => (V(w / 2 - q, 0, z + d / 2 - 0.05f), -X, Z), 0, w, rows[2..], 87, 0.1f, 0.6f, 1.25f, 0.35f);
                // weed along the waterline
                for (int k = 0; k < 60; k++) { var p = V(-w / 2 + w * (k + H(5, k)) / 60f, water + 0.12f * H(6, k), zf - 0.07f); using (b.Of(Finish.Wet)) b.Blade(p, p + V((H(7, k) - 0.5f) * 0.12f, -0.3f - 0.25f * H(8, k), -0.03f), 0.05f, Vary(Weed, 9, k, 0.25f), 0.05f, 1); }
            }
            // steps up from the land in the middle, a block either side
            for (int k = 0; k < QuaySteps; k++)
                using (b.Of(Finish.Stone)) for (int i = 0; i < N(4, 1); i++) b.RoundBox(V(-1.6f + 3.2f * (i + 0.5f) / N(4, 1), y - 0.17f * (k + 1) - 0.13f, z + d / 2 + QuayStep * (k + 0.5f) - 0.04f), V(3.2f / N(4, 1) - 0.015f, 0.6f, QuayStep + 0.08f), 0.035f, Vary(Palette.Stone.Lightened(0.08f), 88, i + k * 5, 0.14f), 1);
            foreach (int s in Sides)
                using (b.Of(Finish.Stone)) { b.RoundBox(V(s * 1.85f, y - 0.42f, z + d / 2 + 0.35f), V(0.46f, 1.0f, 0.8f), 0.05f, Vary(Palette.Stone, 89, s, 0.1f), 1); b.RoundBox(V(s * 1.85f, y + 0.12f, z + d / 2 + 0.35f), V(0.56f, 0.12f, 0.9f), 0.04f, Palette.Stone.Lightened(0.14f), 1); }
            int n = N(24, 6);
            for (int i = 0; i < n; i++) using (b.Of(Finish.Stone)) b.RoundBox(V(-w / 2 + w * (i + 0.5f) / n, y - 0.08f, z + d / 2 - 0.12f), V(w / n - 0.015f, 0.2f, 0.4f), 0.04f, Vary(Palette.Stone.Lightened(0.1f), 86, i, 0.14f), 1);
            for (int i = 0; i < n; i++) using (b.Of(Finish.Stone)) b.RoundBox(V(-w / 2 + w * (i + 0.5f) / n, y - 0.08f, zf + 0.12f), V(w / n - 0.015f, 0.2f, 0.52f), 0.04f, Vary(Palette.Stone.Lightened(0.12f), 85, i, 0.14f), 1);
            foreach (float x in new[] { -13f, -6f, 6f, 13f })
            {
                var p = V(x, y, zf + 0.3f);
                using (b.Of(Finish.Metal)) Turn(b, p, Iron, 14, 0.24f, 0, 0.24f, 0.05f, 0.15f, 0.1f, 0.12f, 0.32f, 0.21f, 0.4f, 0.21f, 0.47f, 0.12f, 0.53f, 0, 0.55f);
                if (!Rich) continue;
                for (int k = 0; k < 3; k++) Ring(b, p + Y * (0.17f + 0.05f * k), 0.155f, 0.026f, Hemp, 12, 5);
                b.Rope(new[] { p + V(0.14f, 0.2f, 0), p + V(0.4f, 0.05f, -0.1f), p + V(0.5f, 0.02f, -0.36f), p + V(0.52f, -0.5f, -0.52f), p + V(0.4f, -1.5f, -0.56f) }, 0.026f, Hemp, 5);
            }
            // rings to tie up to
            for (int k = 0; k < N(6, 0); k++) { var p = V(-w / 2 + w * (k + 0.5f) / 6f, y - 0.45f, zf - 0.09f); using (b.Of(Finish.Metal)) using (b.PushXf(Turned(X, Mathf.Pi / 2f - 0.15f, p))) Ring(b, Vector3.Zero, 0.13f, 0.022f, Iron, 12, 5); }
        }

        /// <summary>A wooden bridge along deck (0 one end, 1 the other: the middle of the way there), w wide: planks on beams, posts with
        /// carved heads, saltires between them, boxes of flowers, trestles down to the bed (ground) and at both ends stone piers with a
        /// lantern on each.</summary>
        public static void Bridge(MeshBuilder b, Func<float, Vector3> deck, float w, int posts, float water, Func<Vector3, float> ground, int seed, bool snow)
        {
            Vector3 a = deck(0f), e = deck(1f), dir = ((e - a) * V(1, 0, 1)).Normalized(), side = V(-dir.Z, 0, dir.X);
            float span = 0f; for (int i = 0; i < 16; i++) span += deck(i / 16f).DistanceTo(deck((i + 1) / 16f));
            int m = Math.Max(4, Mathf.RoundToInt(span / N(1, 3) / 0.46f));
            for (int i = 0; i < m; i++)
            {
                Vector3 p0 = deck(i / (float)m), p1 = deck((i + 1f) / m);
                var c = Vary(Pale, seed, i, 0.24f);
                if (H(seed + 1, i) < 0.12f) c = c.Lerp(Palette.Hex("#9a9184"), 0.45f);
                using (b.PushXf(new Transform3D(Basis.LookingAt((p1 - p0).Normalized(), Y), (p0 + p1) / 2 - Y * 0.06f)))
                {
                    b.Box(X * (0.06f * (H(seed + 2, i) - 0.5f)), V(w + 0.42f + 0.14f * (H(seed + 3, i) - 0.5f), 0.12f, p0.DistanceTo(p1) - N(1, 0) * 0.025f), c);
                    if (snow && Rich && H(seed + 6, i) < 0.8f) b.Box(V(0, 0.07f, 0), V(w * (0.7f + 0.3f * H(seed + 4, i)), 0.03f, p0.DistanceTo(p1)), SnowC);
                }
            }
            int k0 = Math.Max(8, posts);
            foreach (int s in Sides)
            {
                float x = s * (w / 2 + 0.15f);
                foreach (float at in Rich ? new[] { x, x * 0.35f } : new[] { x })
                {
                    var beam = new Vector3[k0 + 1];
                    for (int i = 0; i <= k0; i++) beam[i] = deck(i / (float)k0) + side * at - Y * 0.27f;
                    using (b.Of(Finish.Wood)) b.Sweep(beam, Same(0.11f, k0 + 1), Same(0.15f, k0 + 1), at == x ? Wood : Dark, 4, up: new[] { side }, n: 4f);
                }
                for (int i = 0; i <= posts; i++)
                {
                    var p = deck(i / (float)posts) + side * x;
                    using (b.PushXf(new Transform3D(Basis.LookingAt(dir, Y), p)))
                    {
                        b.RoundBox(V(0, 0.36f, 0), V(0.19f, 1.4f, 0.19f), 0.035f, Wood, 1);
                        if (Rich) { b.RoundBox(V(0, 1.1f, 0), V(0.27f, 0.08f, 0.27f), 0.025f, Dark, 1); Turn(b, Y * 1.14f, snow ? SnowC : Dark, 8, 0.09f, 0, 0.05f, 0.04f, 0.1f, 0.12f, 0.07f, 0.2f, 0, 0.24f); Rosette(b, V(s * 0.1f, 0.78f, 0), Z, X * s, 0.075f, White); }
                    }
                    if (i == posts) break;
                    var q = deck((i + 1f) / posts) + side * x;
                    var along = (q - p).Normalized() * 0.1f;
                    b.RoundBeam(p + Y * 0.98f, q + Y * 0.98f, 0.13f, 0.1f, Pale, 0.03f); b.Beam(p + Y * 0.28f, q + Y * 0.28f, 0.08f, 0.09f, Pale);
                    b.Beam(p + Y * 0.32f + along, q + Y * 0.94f - along, 0.06f, 0.06f, Wood); b.Beam(p + Y * 0.94f + along, q + Y * 0.32f - along, 0.055f, 0.06f, Wood);
                    if (Rich && (i == posts / 4 || i == posts - 1 - posts / 4)) BuildingMesher.FlowerBox(b, (p + q) / 2 + side * (s * 0.24f) + Y * 0.62f, (q - p).Normalized(), side * s, Mathf.Min(1.3f, p.DistanceTo(q) - 0.4f), i + s + seed, snow);
                }
            }
            // the trestles: raking legs, a cap, braces across
            for (int i = 0; i < posts; i++)
            {
                if (i % 3 != 1 || i >= posts - 1) continue;
                var mid = (deck(i / (float)posts) + deck((i + 1f) / posts)) / 2;
                if (mid.Y - ground(mid) < 1.1f) continue;
                Vector3 l = mid - side * (w / 2 + 0.25f), r = mid + side * (w / 2 + 0.25f);
                b.RoundBeam(l - Y * 0.52f, r - Y * 0.52f, 0.3f, 0.26f, Dark, 0.05f);
                foreach (var (x, rake) in Rich ? new[] { (-1f, 0.5f), (-0.34f, 0.12f), (0.34f, -0.12f), (1f, -0.5f) } : new[] { (-1f, 0.4f), (1f, -0.4f) })
                {
                    var top = mid + side * (x * w / 2) - Y * 0.6f; var foot = top - side * rake; foot.Y = ground(foot) - 0.4f;
                    if (top.Y - foot.Y < 0.5f) continue;
                    b.Limb(foot, top, 0.17f, 0.14f, Wood, N(8, 6));
                    if (Rich && water > foot.Y) using (b.Of(Finish.Wet)) { var wl = foot.Lerp(top, (water - foot.Y) / (top.Y - foot.Y)); Turn(b, wl, Weed.Darkened(0.2f), 9, 0.16f, -0.3f, 0.182f, -0.2f, 0.182f, 0.04f, 0.16f, 0.12f); }
                }
                float low = Mathf.Max(ground(mid), water) + 0.2f;
                if (Rich && mid.Y - low > 1.2f)
                    foreach (int s in Sides) b.Beam(mid + side * (s * w / 2) + dir * (s * 0.17f) - Y * 0.72f, V(mid.X, low, mid.Z) - side * (s * w / 2) + dir * (s * 0.17f), 0.1f, 0.12f, Wood);
            }
            // the piers at its ends, a wall between them under the way
            foreach (int end in Sides)
            {
                var p = end < 0 ? a : e; var way = dir * end;
                foreach (int s in Sides)
                {
                    var c = p + way * 0.35f + side * (s * (w / 2 + 0.42f)); float lo = Mathf.Min(ground(c), p.Y) - 0.6f, hi = p.Y + 1.32f;
                    using (b.PushXf(new Transform3D(Basis.LookingAt(dir, Y), V(c.X, 0, c.Z))))
                    {
                        using (b.Of(Finish.Stone)) b.Box(Y * ((lo + hi) / 2), V(0.8f, hi - lo, 0.8f), Rich ? BuildingMesher.StoneMortar : Palette.Stone);
                        if (Rich)
                        {
                            int rows = Math.Max(2, Mathf.RoundToInt((hi - lo) / 0.38f)); Span<float> ys = stackalloc float[rows + 1];
                            for (int k = 0; k <= rows; k++) ys[k] = Mathf.Lerp(lo, hi, k / (float)rows);
                            for (int f = 0; f < 4; f++) { var n = D(f * Mathf.Pi / 2f); var u = V(-n.Z, 0, n.X); BuildingMesher.StoneRun(b, q => (n * 0.39f + u * (q - 0.45f), u, n), 0, 0.9f, ys, seed + f * 7 + s + end * 3, 0.07f, 0.3f, 0.6f, snow ? 0f : 0.3f); }
                        }
                        using (b.Of(Finish.Stone)) { b.RoundBox(Y * (hi + 0.08f), V(1.12f, 0.16f, 1.12f), 0.05f, Palette.Stone.Lightened(0.12f), 1); b.RoundBox(Y * (hi + 0.22f), V(0.78f, 0.14f, 0.78f), 0.05f, Palette.Stone.Lightened(0.05f), 1); }
                        if (snow) b.Lump(Y * (hi + 0.18f), V(0.52f, 0.1f, 0.52f), SnowC, 3, N(1, 0), 0.1f, box: 0.6f);
                        Lantern(b, Y * (hi + 0.29f), 1.15f);
                    }
                }
                using (b.PushXf(new Transform3D(Basis.LookingAt(way, Y), V(p.X, 0, p.Z))))
                {
                    float lo = ground(p - way * 0.6f) - 0.6f, hi = p.Y - 0.12f;
                    if (hi - lo < 0.3f) continue;
                    using (b.Of(Finish.Stone)) b.Box(V(0, (lo + hi) / 2, 0.1f), V(w + 0.6f, hi - lo, 0.7f), Rich ? BuildingMesher.StoneMortar : Palette.Stone);
                    if (!Rich) continue;
                    int rows = Math.Max(1, Mathf.RoundToInt((hi - lo) / 0.42f)); Span<float> ys = stackalloc float[rows + 1];
                    for (int k = 0; k <= rows; k++) ys[k] = Mathf.Lerp(lo, hi, k / (float)rows);
                    BuildingMesher.StoneRun(b, q => (V(q - w / 2, 0, 0.44f), X, Z), 0, w, ys, seed + 60 + end, 0.08f, 0.5f, 1f, snow ? 0f : 0.35f);
                }
            }
        }

        // ------------------------------------------------------------------ the duck pond, the bunting's poles

        /// <summary>A little thatched house for the ducks on its posts by the water, a plank down into it (toward -Z).</summary>
        public static void DuckHouse(MeshBuilder b, bool snow)
        {
            foreach (int sx in Sides) foreach (int sz in Sides) b.Limb(V(sx * 0.42f, -0.6f, sz * 0.36f), V(sx * 0.4f, 0.36f, sz * 0.34f), 0.05f, 0.045f, Dark, N(7, 4));
            Boards(b, V(0, 0.38f, 0), V(1.1f, 0.06f, 1f), 6, Pale, 3, false);
            foreach (int s in Sides) Palings(b, V(s * 0.38f, 0.66f, 0.06f), Z, X * s, 0.72f, 0.52f, 0.04f, 5, White, 4 + s);
            Palings(b, V(0, 0.66f, 0.42f), X, Z, 0.76f, 0.52f, 0.04f, 5, White, 8);
            Palings(b, V(0, 0.66f, -0.3f), X, Fwd, 0.76f, 0.52f, 0.04f, 5, White, 9);
            foreach (int s in Sides) b.Fan(White, Z * s, [V(-0.38f, 0.9f, s > 0 ? 0.42f : -0.3f), V(0.38f, 0.9f, s > 0 ? 0.42f : -0.3f), V(0, 1.2f, s > 0 ? 0.42f : -0.3f)]);
            // the way in, arched, a heart of a duck over it
            Span<Vector3> hole = stackalloc Vector3[9];
            for (int i = 0; i < 7; i++) hole[i + 1] = V(-Mathf.Cos(Mathf.Pi * i / 6f) * 0.15f, 0.66f + Mathf.Sin(Mathf.Pi * i / 6f) * 0.13f, -0.326f);
            hole[0] = V(-0.15f, 0.42f, -0.326f); hole[8] = V(0.15f, 0.42f, -0.326f);
            b.Fan(Shadow, Fwd, hole);
            Rosette(b, V(0, 0.98f, -0.32f), X, Fwd, 0.07f, Honey, Red);
            b.Use(Mat.Toon);
            BuildingMesher.SweptGable(b, 0.58f, 0.82f, 0.46f, -0.5f, 0.6f, Rich ? "shingles" : "shingles", Palette.Hex("#c9a24a"), Wood, 7, 0.2f, 0.06f, snow, 0.08f, 0.6f);
            using (b.PushXf(Turned(X, 0.42f, V(0, 0.2f, -0.86f))))
            {
                b.Box(Vector3.Zero, V(0.26f, 0.03f, 0.9f), Pale);
                for (int i = 0; i < N(5, 0); i++) b.Box(V(0, 0.025f, -0.34f + 0.17f * i), V(0.26f, 0.025f, 0.03f), Dark);
            }
        }

        /// <summary>A water lily, open, on the water at p.</summary>
        public static void Lotus(MeshBuilder b, Vector3 p, float s, Color c)
        {
            if (!Rich) b.Lump(p + Y * 0.04f * s, V(0.12f, 0.07f, 0.12f) * s, c, 1, -1, 0f);
            else
                for (int q = 0; q < 3; q++)
                {
                    int n = 8 - q; float el = 0.3f + 0.42f * q, r = (0.16f - 0.032f * q) * s;
                    for (int j = 0; j < n; j++) { var d = D(Mathf.Tau * j / n + q * 0.4f); b.Blade(p, p + (d * Mathf.Cos(el) + Y * Mathf.Sin(el)) * r, 0.04f * s, c.Lightened(0.12f * q), -0.2f, 2, White); }
                }
            b.Sphere(p + Y * 0.05f * s, 0.03f * s, Palette.Gold, 4, 6);
        }

        /// <summary>A coil of rope lying on p.</summary>
        internal static void Coil(MeshBuilder b, Vector3 p, float r, int turns)
        {
            for (int k = 0; k < (Rich ? turns : 1); k++) Ring(b, p + Y * (0.03f + 0.045f * k), r - 0.012f * (k & 1), Rich ? 0.028f : 0.06f, Vary(Hemp, 3, k, 0.12f), N(16, 9), 5);
            if (!Rich) return;
            Ring(b, p + Y * 0.028f, r * 0.66f, 0.028f, Hemp, 14, 5);
            b.Rope(new[] { p + V(r, 0.04f, 0.02f), p + V(r * 1.5f, 0.026f, 0.16f), p + V(r * 1.9f, 0.026f, 0.02f), p + V(r * 2.5f, 0.026f, 0.12f) }, 0.026f, Hemp, 5);
        }

        /// <summary>Nets drying over a rail between two forked posts, corks along their hem; along x.</summary>
        internal static void NetRack(MeshBuilder b, int seed)
        {
            const float w = 2.6f, h = 1.75f;
            foreach (int s in Sides)
            {
                b.Limb(V(s * w / 2, 0, 0), V(s * w / 2, h, 0), 0.06f, 0.05f, Dark, N(7, 5));
                foreach (int q in Sides) b.Limb(V(s * w / 2, h - 0.06f, 0), V(s * w / 2, h + 0.2f, q * 0.13f), 0.035f, 0.025f, Dark, N(6, 4));
                b.Limb(V(s * w / 2, 0.55f, 0), V(s * w / 2, 0, 0.42f), 0.04f, 0.04f, Wood, N(6, 4));
            }
            b.Limb(V(-w / 2 - 0.25f, h + 0.04f, 0), V(w / 2 + 0.25f, h + 0.08f, 0), 0.045f, 0.04f, Pale, N(7, 5));
            int nx = N(13, 5), ny = N(9, 4); Color net = Palette.Hex("#5f8a86");
            // the hem hangs in scallops, one side longer than the other
            Vector3 P(int i, int j)
            {
                float u = i / (float)nx, v = j / (float)ny, over = v * 2f - 0.75f, x = Mathf.Lerp(-w * 0.44f, w * 0.44f, u);
                float drop = Mathf.Abs(over) * (1.05f + 0.16f * Mathf.Sin(u * 14f + seed));
                return V(x + 0.03f * Mathf.Sin(v * 9f + i), h + 0.1f - drop, Mathf.Sign(over) * (0.05f + 0.12f * Mathf.Min(1f, drop)) + 0.04f * Mathf.Sin(u * 17f + v * 3f));
            }
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    if (i < nx) b.Beam(P(i, j), P(i + 1, j + 1), 0.012f, 0.012f, net);
                    if (i > 0) b.Beam(P(i, j), P(i - 1, j + 1), 0.012f, 0.012f, net.Darkened(0.1f));
                }
            foreach (int j in new[] { 0, ny }) for (int i = 0; i < nx; i++) { b.Beam(P(i, j), P(i + 1, j), 0.022f, 0.022f, Hemp); if (Rich) b.Lump(P(i, j), V(0.055f, 0.04f, 0.055f), (i & 1) == 0 ? Red : Honey, i, 0, 0.05f); }
        }

        /// <summary>Two creels (lobster pots) and a crate of the morning's fish.</summary>
        internal static void Creels(MeshBuilder b, int seed)
        {
            void Creel(Vector3 p, float yaw)
            {
                using var _ = b.PushXf(Turned(Y, yaw, p));
                b.Box(Y * 0.03f, V(0.66f, 0.05f, 0.44f), Dark);
                int hoops = N(4, 2);
                for (int k = 0; k < hoops; k++)
                {
                    float x = -0.3f + 0.6f * k / (hoops - 1f); var arch = new Vector3[N(8, 5)];
                    for (int i = 0; i < arch.Length; i++) { float a = Mathf.Pi * i / (arch.Length - 1f); arch[i] = V(x, 0.05f + 0.36f * Mathf.Sin(a), -0.2f * Mathf.Cos(a)); }
                    b.Tube(arch, 0.014f, Wood, N(5, 3), false);
                }
                for (int i = 1; i < N(8, 4); i++) { float a = Mathf.Pi * i / N(8, 4); var q = V(0, 0.05f + 0.37f * Mathf.Sin(a), -0.205f * Mathf.Cos(a)); b.Beam(q - X * 0.32f, q + X * 0.32f, 0.022f, 0.012f, Vary(Pale, seed, i, 0.2f)); }
                b.Rope(new[] { V(0.3f, 0.3f, 0), V(0.46f, 0.12f, 0.06f), V(0.56f, 0.02f, -0.1f) }, 0.014f, Hemp, 4);
                b.Lump(V(0.6f, 0.06f, -0.12f), V(0.06f, 0.06f, 0.06f), Red, 2, N(1, 0), 0.03f);
            }
            Creel(V(-0.1f, 0, 0), 0.2f); Creel(V(-0.02f, 0.43f, 0.03f), -0.25f);
            using (b.PushXf(Turned(Y, -0.3f, V(1.0f, 0, 0.1f))))
            {
                OpenCrate(b, 0.62f, 0.44f, 0.22f, Pale);
                using (b.Of(Finish.Wet))
                    for (int i = 0; i < N(9, 3); i++)
                    {
                        var c = Palette.Hex((i % 3) switch { 0 => "#8fb0c4", 1 => "#c9d3d6", _ => "#d99a86" }); var p = V(-0.2f + 0.05f * i, 0.17f + 0.03f * (i % 3), (H(seed, i) - 0.5f) * 0.1f); var d = V(0.25f * (H(seed, i + 9) - 0.5f), 0.06f, (i & 1) == 0 ? 1f : -1f).Normalized();
                        Loft(b, c, 7, new[] { p - d * 0.17f, p - d * 0.12f, p, p + d * 0.1f, p + d * 0.16f }, new[] { 0.012f, 0.036f, 0.05f, 0.028f, 0.012f }, 0.6f);
                        var tail = p + d * 0.16f; b.Fan(c.Darkened(0.12f), Y, [tail, tail + d * 0.08f + X * 0.045f, tail + d * 0.05f, tail + d * 0.08f - X * 0.045f]);
                        b.Sphere(p - d * 0.13f + V(0.022f, 0.02f, 0), 0.008f, Palette.Ink, 3, 5);
                    }
            }
        }

        /// <summary>A festival pole: a stone foot, a ribbon wound up it, a gilt ball, a pennant (yaw: the way it flies).</summary>
        public static void FestivalPole(MeshBuilder b, float h, Color ribbon, float yaw)
        {
            using (b.Of(Finish.Stone)) { b.RoundBox(Y * 0.1f, V(0.5f, 0.2f, 0.5f), 0.05f, Palette.Stone, 2); b.RoundBox(Y * 0.25f, V(0.34f, 0.12f, 0.34f), 0.04f, Palette.Stone.Lightened(0.08f), 1); }
            b.Limb(Vector3.Zero, Y * h, 0.075f, 0.055f, White, N(10, 6));
            if (Rich)
            {
                const int turns = 7, per = 10; var g = new Vector3[2, turns * per + 1];
                for (int i = 0; i <= turns * per; i++) { float t = i / (float)(turns * per); float r = Mathf.Lerp(0.079f, 0.06f, t); var d = D(Mathf.Tau * i / per); g[0, i] = d * r + Y * (0.35f + (h - 0.6f) * t); g[1, i] = d * r + Y * (0.35f + (h - 0.6f) * t + 0.26f); }
                using (b.Of(Finish.Cloth)) b.Grid(g, ribbon, inside: (i, j) => Y * g[i, j].Y);
                Turn(b, Y * (h - 0.02f), Dark, 10, 0.055f, 0, 0.1f, 0.02f, 0.1f, 0.06f, 0.05f, 0.08f);
            }
            using (b.Of(Finish.Metal)) b.Sphere(Y * (h + 0.14f), 0.1f, Palette.Gold, N(7, 4), N(10, 6));
            Pennant(b, Y * (h - 0.3f), V(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)), 1.05f, 0.2f, ribbon);
        }
    }
}
