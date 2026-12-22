// The sea room's own furniture (RoomTypes "sea"), all of it of what is down there: a clam bed under a woven blanket of kelp
// with pearls along its headboard, a pearl held up by coral, a shelf with a wreck's finds on it, a clam chest ajar on its
// pearls, a table with a star of mother-of-pearl let into it, a sponge with a cushion, a rug like a sand dollar, a dressing
// table under a great scallop, a lantern of jellyfish. Sketched in Blender first: tools/blender_sketch/searoomlook.py.
using System;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Building.BuildingMesher;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        static readonly Color KelpC = Palette.Hex("#4fa38f"), KelpTip = Palette.Hex("#a8d08a"), SeaGilt = Palette.Hex("#e3b54e"), SeaPlum = Palette.Hex("#c97fd0"), SeaAqua = Palette.Hex("#8fd6e0"), SeaSun = Palette.Hex("#f2c14e");

        // ------------------------------------------------------------------ what it is made from

        internal static void Pearl(MeshBuilder b, Vector3 c, float r)
        {
            using var _ = b.Of(Finish.Gloss);
            b.Sphere(c, r, SeaPearl, N(r > 0.05f ? 7 : 4, 3), N(r > 0.05f ? 12 : 7, 5));
        }

        /// <summary>A surface of flat faces that look the way way(row, column) says.</summary>
        internal static void Faces(MeshBuilder b, Vector3[,] g, Func<int, int, Color> col, Func<int, int, Vector3> way)
        {
            for (int j = 0; j + 1 < g.GetLength(0); j++)
                for (int i = 0; i + 1 < g.GetLength(1); i++)
                    b.Fan(col(j, i), way(j, i), [g[j, i], g[j, i + 1], g[j + 1, i + 1], g[j + 1, i]]);
        }

        /// <summary>A branch of coral, short twigs off it, pale at their tips.</summary>
        internal static void Twig(MeshBuilder b, Vector3[] p, float[] r, Color col, int seed, int n, Color? tip = null)
        {
            var pale = tip ?? SeaCoralPale;
            b.Limb(p, r, col, N(7, 5), 0.45f, seed, null, pale);
            if (!Rich) return;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.7f) / n * (p.Length - 1);
                int k = Math.Min((int)t, p.Length - 2);
                Vector3 q = p[k].Lerp(p[k + 1], t - k), w = (p[k + 1] - p[k]).Normalized(), u = w.Cross(Mathf.Abs(w.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
                float a = i * 2.4f + seed, R = r[k] * 0.6f;
                var o = u * Mathf.Cos(a) + w.Cross(u) * Mathf.Sin(a);
                Vector3 m = q + o * (R * 2.6f) + w * (R * 1.6f), e = m + o * (R * 1.2f) + w * (R * 2.8f);
                b.Limb(new[] { q, m, e }, new[] { R, R * 0.8f, R * 0.5f }, col, 5, 0.45f, i);
                b.Lump(e, R * 0.62f, pale, i, 0, 0f);
                if ((i & 1) == 0) continue;
                var e2 = m + o * (R * 2.4f) + w * (R * 0.8f);
                b.Limb(m, e2, R * 0.7f, R * 0.45f, col, 5, 0.45f, i);
                b.Lump(e2, R * 0.55f, pale, i, 0, 0f);
            }
        }

        /// <summary>A pointed snail shell with its mouth at p: whorls that narrow along way to its tip.</summary>
        internal static void Whelk(MeshBuilder b, Vector3 p, Vector3 way, Vector3 up, float len, Color col)
        {
            using var _ = b.Of(Finish.Gloss);
            way = way.Normalized();
            int n = N(11, 6);
            var path = new Vector3[n]; var r = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); path[i] = p + way * (len * t); r[i] = len * 0.3f * Mathf.Pow(1f - t, 0.85f) * ((i & 1) == 1 ? 1.12f : 0.86f) + 0.003f; }
            b.Sweep(path, r, r, col, N(9, 6), colorAt: (i, _) => (i & 1) == 0 ? col.Darkened(0.14f) : col.Lightened(0.12f));
            if (Rich) b.Lump(p - way * (len * 0.02f) + up * (len * 0.06f), new Vector3(len * 0.17f, len * 0.13f, len * 0.17f), ShellPink, 2, 1, 0f);
        }

        /// <summary>A nautilus stood on its edge, its spiral across x, banded.</summary>
        static void Nautilus(MeshBuilder b, Vector3 c, float r)
        {
            using var _ = b.Of(Finish.Gloss);
            int n = N(25, 13);
            var p = new Vector3[n]; var w = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), a = -0.6f + t * Mathf.Tau * 1.55f, q = r * (1f - 0.78f * t);
                p[i] = c + V(Mathf.Cos(a) * q * 0.58f, Mathf.Sin(a) * q * 0.58f, 0); w[i] = q * 0.46f;
            }
            var band = Palette.Hex("#c46a4a");
            b.Sweep(p, w, w, ShellCream, N(10, 6), colorAt: (i, _) => i > 1 && i < n * 0.6f && i % 3 == 0 ? band : ShellCream);
        }

        /// <summary>A leaf of kelp that rises from p and leans over along o.</summary>
        internal static void KelpLeaf(MeshBuilder b, Vector3 p, Vector3 o, float h, Color col, Color tip)
        {
            if (!Rich) return;
            var side = o.Cross(Vector3.Up).Normalized();
            var g = new Vector3[5, 3];
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, w = i switch { 0 => 0.02f, 1 => 0.038f, 2 => 0.036f, 3 => 0.025f, _ => 0.003f };
                var q = p + Vector3.Up * (h * t) + o * (0.05f + 0.16f * t * t) + side * (0.035f * Mathf.Sin(t * 6f));
                g[i, 0] = q - side * w; g[i, 1] = q + o * 0.012f; g[i, 2] = q + side * w;
            }
            b.Grid(g, col, colorAt: (i, _) => col.Lerp(tip, i / 4f * 0.8f), inside: (i, j) => g[i, j] - o, doubleSided: true);
        }

        /// <summary>A bar of pale stone with a lighter slab on it.</summary>
        static void StoneSlab(MeshBuilder b, Vector3 c, float w, float h, float d)
        {
            using var _ = b.Of(Finish.Stone);
            b.RoundBox(c, V(w, h, d), 0.035f, PaleStone, N(2, 1));
            b.RoundBox(c + Y * (h * 0.5f + 0.005f), V(w + 0.05f, 0.03f, d + 0.05f), 0.014f, PaleStone.Lightened(0.25f), 1);
        }

        // ------------------------------------------------------------------ the furniture

        /// <summary>A clam's valve lying open side up: fluted, its rim in waves with a pale lip; mother-of-pearl inside.</summary>
        static void ClamBowl(MeshBuilder b, Vector3 c, float rx, float rz, float h, int n, Color shell, float wave, float th)
        {
            int per = N(6, 4), M = n * per, rows = N(8, 5);
            Vector3 F(int i, int j, float off)
            {
                float a = Mathf.Tau * i / M, v = j / (float)rows, w = Mathf.Cos(a * n), s = Mathf.Sin(v * Mathf.Pi * 0.5f) * (1f + 0.06f * w * v);
                return c + V(Mathf.Sin(a) * (rx + off) * s, h * Mathf.Pow(v, 1.8f) + wave * w * v * v * v - off * (1f - v), Mathf.Cos(a) * (rz + off) * s);
            }
            var g = new Vector3[rows + 1, M + 1]; var o = new Vector3[rows + 1, M + 1]; var lip = new Vector3[M + 1];
            for (int j = 0; j <= rows; j++) for (int i = 0; i <= M; i++) { g[j, i] = F(i, j, 0f); o[j, i] = F(i, j, th); }
            for (int i = 0; i <= M; i++) lip[i] = g[rows, i].Lerp(o[rows, i], 0.5f) + Y * 0.01f;
            using var _ = b.Of(Finish.Gloss);
            b.Grid(g, shell, colorAt: (j, i) => Nacre(j * 0.25f, i * 0.1f, shell), inside: (j, i) => g[j, i] * 2f - (c + Y * (h + 0.6f)));
            b.Grid(o, shell, colorAt: (j, i) => shell.Lerp(shell.Lightened(0.4f), 0.5f + 0.5f * Mathf.Cos(Mathf.Tau * i / per)).Darkened(j is 3 or 5 or 6 ? 0.12f : 0f), inside: (_, _) => c + Y * (h + 0.6f));
            b.Tube(lip, th * 0.75f, shell.Lightened(0.55f), N(6, 4), false);
        }

        /// <summary>Two tiles square: a giant clam open on feet of coral, its lower valve the bed with a sponge mattress, sea-silk pillows and a
        /// woven blanket of kelp with shells sewn on (in the colour picked), its upper valve stood up behind as the headboard, a pearl on
        /// every rib, a lit pearl on a sprig of coral at each side.</summary>
        static void ClamBed(MeshBuilder b, int color, int seed)
        {
            foreach (var (x, z) in new[] { (-0.8f, -0.8f), (0.8f, -0.8f), (-0.8f, 0.8f), (0.8f, 0.8f) })
            {
                int sd = (int)(x * 10 + z * 3) + 40;
                b.Lump(V(x, 0.08f, z), V(0.2f, 0.13f, 0.2f), SeaCoral, sd, N(2, 1), 0.12f);
                if (Rich) for (int k = 0; k < 5; k++) b.Lump(V(x, 0.1f + 0.05f * H(k, 3), z) + D(k * 1.26f) * 0.15f, 0.05f, SeaCoralPale, k, 1, 0.05f);
            }
            ClamBowl(b, V(0, 0.06f, 0), 1.3f, 1.25f, 0.5f, 9, ShellLilac, 0.06f, 0.05f);
            b.Lump(V(0, 0.5f, 0.05f), V(1.04f, 0.15f, 1.02f), SpongeY, 11, N(3, 2), 0.04f);
            // the blanket: strands over and under, its top folded back, a fringe of kelp, shells sewn on
            var woven = Pick(color, KelpC);
            int nx = N(14, 6), nz = N(12, 5);
            var g = new Vector3[nz + 1, nx + 1];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = -1f + 2f * i / nx, e = Mathf.Max(0f, Mathf.Abs(u) - 0.82f) / 0.18f, f = Mathf.Max(0f, j / (float)nz - 0.85f) / 0.15f;
                    g[j, i] = V(u, 0.665f + 0.02f * Mathf.Sin(i * 1.3f) * Mathf.Sin(j * 0.9f) - 0.13f * e * e - 0.12f * f * f, 0.22f - 1.16f * j / nz);
                }
            using (b.Of(Finish.Cloth))
            {
                Faces(b, g, (j, i) => j < 2 && Rich ? ShellCream : Tone(woven, ((i + j) & 1) == 1 ? 0.09f : -0.06f), (_, _) => Y);
                b.Sweep(new[] { V(-1f, 0.655f, 0.23f), V(0, 0.685f, 0.24f), V(1f, 0.655f, 0.23f) }, Same(0.035f, 3), Same(0.03f, 3), ShellCream, N(8, 5));
                foreach (float x in new[] { -0.44f, 0.44f })
                    using (b.PushXf(Rot(X, 14f, V(x, 0.735f, 0.62f)))) Cushion(b, Vector3.Zero, 0.76f, 0.2f, 0.42f, x < 0 ? Palette.Hex("#fbeef0") : Palette.Hex("#e4f3f4"), SeaGilt);
                if (Rich) for (int i = 0; i < 14; i++)
                    {
                        var p = V((-1f + (i + 0.5f) / 7f) * 0.98f, 0.55f, -0.945f);
                        foreach (int s in Sides) b.Fan((i & 1) == 0 ? KelpTip : woven, Fwd * s, [p + X * 0.055f, p - X * 0.055f, p + V(0, -0.13f, -0.05f)]);
                    }
            }
            if (Rich) for (int k = 0; k < 3; k++)
                    for (int i = 0; i < 4; i++)
                        Scallop(b, V(-0.77f + 0.44f * i + 0.22f * (k % 2), 0.688f, -0.06f - 0.27f * k), Fwd, Y, 0.13f, (i + k) % 3 == 0 ? ShellPink : (i + k) % 3 == 1 ? ShellCream : ShellLilac, 5, 2.2f, 0.18f, 0.01f, 10, 2, back: false);
            Scallop(b, V(0, 0.36f, 1.18f), V(0, 0.97f, 0.24f), V(0, 0.24f, -0.97f), 1.55f, ShellLilac, 13, 2.2f, 0.1f, 0.06f, nv: 7, beads: 0.055f);
            Starfish(b, V(0, 0.98f, 1.14f), V(0, 0.24f, -0.97f), SeaCoral, 0.2f);
            foreach (int s in Sides)
            {
                Twig(b, new[] { V(s * 1.12f, 0.35f, 1.05f), V(s * 1.24f, 0.85f, 1.02f), V(s * 1.18f, 1.27f, 0.92f) }, new[] { 0.065f, 0.05f, 0.035f }, SeaCoral, s + 2, 6);
                if (Rich) Barnacles(b, V(s * 0.93f, 0.36f, -0.9f), V(s * 0.6f, 0.2f, -0.8f).Normalized(), 3 + s);
                b.Use(Mat.NightGlow);
                b.Sphere(V(s * 1.18f, 1.36f, 0.9f), 0.09f, Palette.Hex("#ffe9b0"), N(7, 4), N(10, 6));
                b.Use(Mat.Toon);
            }
        }

        static void PearlLamp(MeshBuilder b, int color, int seed)
        {
            var coral = Pick(color, SeaCoral);
            b.Lump(V(0, 0.07f, 0), V(0.27f, 0.11f, 0.25f), SeaRockC, 5, N(2, 1), 0.12f);
            Twig(b, new[] { V(0, 0.1f, 0), V(0.06f, 0.55f, 0.02f), V(-0.05f, 1f, 0), V(0, 1.24f, 0.02f) }, new[] { 0.075f, 0.06f, 0.052f, 0.045f }, coral, 1, 9);
            for (int k = 0; k < 5; k++)
            {
                var d = D(Mathf.Tau * k / 5f + 0.3f);
                b.Limb(new[] { V(0, 1.2f, 0.02f), d * 0.13f + Y * 1.27f, d * 0.2f + Y * 1.42f, d * 0.17f + Y * 1.56f }, new[] { 0.03f, 0.028f, 0.02f, 0.01f }, coral, N(6, 4), 0.45f, k, null, SeaCoralPale);
            }
            Scallop(b, V(0, 1.3f, 0.17f), V(0, 0.98f, 0.2f), V(0, 0.2f, -0.98f), 0.5f, ShellCream, 11, 2.4f, 0.1f, 0.025f, nv: 5, beads: 0.02f);
            b.Use(Mat.NightGlow);
            b.Sphere(V(0, 1.46f, -0.01f), 0.16f, SeaPearl, N(10, 6), N(14, 8));
            b.Use(Mat.Toon);
            if (!Rich) return;
            Scallop(b, V(-0.17f, 0.1f, -0.14f), V(-0.5f, 0.8f, -0.1f), V(-0.3f, 0.2f, -1f), 0.15f, ShellPink, 7);
            Starfish(b, V(0.15f, 0.155f, -0.12f), V(0.4f, 0.8f, -0.5f).Normalized(), SeaSun, 0.12f);
            Whelk(b, V(0.06f, 0.09f, -0.25f), V(1, 0.1f, 0.1f), Y, 0.2f, ShellCream);
            for (int k = 0; k < 3; k++) { var d = D(k * 2.1f + 0.6f); KelpLeaf(b, d * 0.15f + Y * 0.1f, d, 0.5f + 0.12f * k, KelpC, KelpTip); }
        }

        /// <summary>Against a wall, tall: two uprights of branching coral and three slabs of pale stone edged with shells, a wreck's finds on
        /// them: a message in a bottle, a cup of pearls, an amphora, shells, a nautilus, a starfish, a brain coral.</summary>
        static void CoralShelf(MeshBuilder b, int color, int seed)
        {
            const float z0 = 0.2f;
            var coral = Pick(color, Palette.Hex("#e8806f"));
            foreach (int s in Sides)
            {
                Twig(b, new[] { V(s * 0.57f, 0, 0.18f + z0), V(s * 0.53f, 0.7f, 0.2f + z0), V(s * 0.59f, 1.4f, 0.18f + z0), V(s * 0.54f, 2.05f, 0.16f + z0) }, new[] { 0.085f, 0.072f, 0.062f, 0.04f }, coral, s + 3, 11);
                b.Lump(V(s * 0.57f, 0.05f, 0.16f + z0), V(0.14f, 0.08f, 0.13f), SeaRockC, s + 5, 1, 0.15f);
            }
            int row = 0;
            foreach (float y in new[] { 0.35f, 0.95f, 1.55f })
            {
                StoneSlab(b, V(0, y, 0.05f + z0), 1.3f, 0.085f, 0.54f);
                if (Rich)
                    for (int k = 0; k < 9; k++)
                        Scallop(b, V(-0.56f + 0.14f * k, y + 0.03f, -0.235f + z0), Vector3.Down, Fwd, 0.085f, (k + row) % 3 == 0 ? ShellLilac : (k + row) % 3 == 1 ? ShellPink : ShellCream, 5, 2.3f, 0.16f, 0.008f, 10, 1, back: false);
                foreach (int s in Sides)
                    b.Limb(new[] { V(s * 0.55f, y - 0.2f, 0.17f + z0), V(s * 0.46f, y - 0.07f, 0.02f + z0), V(s * 0.5f, y - 0.03f, -0.14f + z0) }, new[] { 0.035f, 0.03f, 0.02f }, coral, N(6, 4), 0.45f, row, null, SeaCoralPale);
                row++;
            }
            var bottle = Palette.Hex("#76c9b4");
            using (b.Of(Finish.Glass))
            {
                Turn(b, V(-0.42f, 0.41f, 0.06f + z0), bottle, 14, 0, 0, 0.085f, 0.005f, 0.1f, 0.05f, 0.095f, 0.16f, 0.04f, 0.24f, 0.033f, 0.3f, 0.045f, 0.315f, 0, 0.315f);
                Turn(b, V(0.02f, 1.01f, -0.05f + z0), Palette.Hex("#8fb6e8"), 12, 0, 0, 0.05f, 0, 0.065f, 0.04f, 0.05f, 0.1f, 0.055f, 0.11f, 0, 0.1f);
            }
            Turn(b, V(-0.42f, 0.71f, 0.06f + z0), Wicker, 8, 0.03f, 0, 0.034f, 0.05f, 0, 0.055f);
            Whelk(b, V(-0.06f, 0.47f, 0.04f + z0), V(-1, 0.15f, -0.3f), Y, 0.3f, Palette.Hex("#f1c9a0"));
            Turn(b, V(0.32f, 0.41f, 0.03f + z0), SeaGilt, 14, 0, 0, 0.06f, 0, 0.03f, 0.03f, 0.03f, 0.08f, 0.12f, 0.13f, 0.13f, 0.17f, 0.11f, 0.165f, 0, 0.12f);
            for (int k = 0; k < 4; k++) Pearl(b, V(0.32f, 0.585f, 0.03f + z0) + D(k * 1.57f) * 0.05f, 0.032f);
            Pearl(b, V(0.32f, 0.62f, 0.03f + z0), 0.034f);
            Scallop(b, V(0.3f, 1.01f, 0.16f + z0), V(0, 0.99f, 0.15f), V(0, 0.15f, -0.99f), 0.28f, ShellPink, 9, 2.4f, 0.2f, 0.02f, nv: 4, beads: 0.014f);
            Nautilus(b, V(-0.3f, 1.16f, 0.06f + z0), 0.15f);
            foreach (float a in new[] { 0.4f, 2.4f, 4.6f }) KelpLeaf(b, V(0.02f, 1.09f, -0.05f + z0), D(a), 0.16f, Palette.Hex("#e88cc0"), ShellCream);
            var clay = Palette.Hex("#d98a5a");
            Turn(b, V(-0.36f, 1.61f, 0.06f + z0), clay, 14, 0, 0, 0.05f, 0, 0.045f, 0.02f, 0.11f, 0.12f, 0.115f, 0.18f, 0.05f, 0.27f, 0.045f, 0.33f, 0.065f, 0.345f, 0, 0.345f);
            foreach (int s in Sides) Rod(b, 0.013f, clay, V(-0.36f + s * 0.045f, 1.92f, 0.06f + z0), V(-0.36f + s * 0.13f, 1.9f, 0.06f + z0), V(-0.36f + s * 0.115f, 1.79f, 0.06f + z0));
            Starfish(b, V(0.02f, 1.63f, -0.02f + z0), Y, SeaCoral, 0.15f);
            b.Lump(V(0.36f, 1.72f, 0.06f + z0), V(0.17f, 0.14f, 0.15f), SeaPlum, 12, N(2, 1), 0.1f);
        }

        /// <summary>A clam on feet of coral, two straps of gilt over its lid, ajar on a heap of pearls with a cup and jewels in it.</summary>
        static void ClamChest(MeshBuilder b, int color, int seed)
        {
            const float z0 = 0.2f;
            const int ribs = 11;
            foreach (var (x, z) in new[] { (-0.32f, -0.16f), (0.32f, -0.16f), (-0.2f, 0.2f), (0.2f, 0.2f) }) b.Lump(V(x, 0.07f, z + z0), V(0.1f, 0.09f, 0.1f), SeaCoralPale, (int)(x * 10 + z * 7) + 3, 1, 0.1f);
            var shell = Pick(color, ShellLilac);
            int per = N(6, 2), M = ribs * per, rows = N(8, 4);
            void Valve(int up, float tip)
            {
                using var _ = b.PushXf(new Transform3D(new Basis(X, tip), V(0, 0.34f, 0.32f + z0)));
                Vector3 F(float a, float v, float k)
                {
                    float w = Mathf.Cos(a * ribs), r = Mathf.Sin(v * Mathf.Pi * 0.5f) * (1f + 0.05f * w * v) * k;
                    return V(Mathf.Sin(a) * 0.54f * r, up * 0.25f * k * Mathf.Cos(v * Mathf.Pi * 0.5f) + 0.02f * w * v * v * v, Mathf.Cos(a) * 0.36f * r - 0.32f);
                }
                var col = up > 0 ? shell : shell.Darkened(0.1f);
                var o = new Vector3[rows + 1, M + 1]; var n = new Vector3[rows + 1, M + 1]; var lip = new Vector3[M + 1];
                for (int j = 0; j <= rows; j++) for (int i = 0; i <= M; i++) { float a = Mathf.Tau * i / M, v = j / (float)rows; o[j, i] = F(a, v, 1f); n[j, i] = F(a, v, 0.93f); }
                for (int i = 0; i <= M; i++) lip[i] = o[rows, i].Lerp(n[rows, i], 0.5f);
                var mid = V(0, 0, -0.32f);
                using (b.Of(Finish.Gloss))
                {
                    b.Grid(o, col, colorAt: (j, i) => col.Lerp(col.Lightened(0.5f), 0.5f + 0.5f * Mathf.Cos(Mathf.Tau * i / per)).Darkened(j is 4 or 6 ? 0.14f : 0f), inside: (_, _) => mid);
                    b.Grid(n, col, colorAt: (j, i) => Nacre(j * 0.3f, i * 0.1f, col), inside: (j, i) => n[j, i] * 2f - mid);
                    b.Tube(lip, 0.018f, col.Lightened(0.55f), N(5, 4), false);
                }
                if (up < 0) return;
                foreach (int s in Sides)
                {
                    var strap = new Vector3[6]; var w = Same(0.035f, 6); var ups = new Vector3[6];
                    for (int i = 0; i < 6; i++) { strap[i] = F(s * 2.6f, 1f - (i < 5 ? i * 0.2f : 0.95f), 1.03f); ups[i] = (strap[i] - mid).Normalized(); }
                    b.Sweep(strap, w, Same(0.012f, 6), SeaGilt, 4, ups);
                }
                if (!Rich) return;
                Starfish(b, F(0.6f + Mathf.Pi, 0.45f, 1.04f), (F(0.6f + Mathf.Pi, 0.45f, 1f) - mid).Normalized(), SeaCoral, 0.13f);
                Barnacles(b, F(1.9f, 0.5f, 1f), (F(1.9f, 0.5f, 1f) - mid).Normalized(), 4);
            }
            Valve(-1, 0f);
            Valve(1, 0.42f);
            int cnt = N(26, 8);
            for (int i = 0; i < cnt; i++) { float r = Mathf.Sqrt(i / (float)cnt); Pearl(b, V(0, 0.3f + 0.07f * (1f - r) + 0.02f * H(i, 2), z0 - 0.02f) + V(Mathf.Cos(i * 2.4f) * 0.4f, 0, Mathf.Sin(i * 2.4f) * 0.25f) * r, (0.04f + 0.015f * H(i, 1)) * N(10, 16) * 0.1f); }
            Turn(b, V(0.2f, 0.33f, -0.1f + z0), SeaGilt, 10, 0, 0, 0.04f, 0, 0.02f, 0.03f, 0.05f, 0.07f, 0.055f, 0.12f, 0, 0.1f);
            using (b.Of(Finish.Glass)) { b.Lump(V(-0.16f, 0.375f, -0.14f + z0), 0.04f, Palette.Hex("#5fc4d8"), 1, 1, 0.02f); b.Lump(V(0.04f, 0.385f, -0.17f + z0), 0.036f, Palette.Hex("#e86a8a"), 2, 1, 0.02f); }
            Pearl(b, V(0, 0.34f, -0.4f + z0), 0.06f);
        }

        /// <summary>A slab of pale stone on a foot of brain coral, a star of mother-of-pearl let into it, a dish of pearls, a shell and a cup on it.</summary>
        static void RockTable(MeshBuilder b, int color, int seed)
        {
            var coral = Pick(color, Palette.Hex("#8fbf9c"));
            var groove = coral.Darkened(0.22f);
            b.Lump(V(0, 0.3f, 0), V(0.27f, 0.36f, 0.27f), coral, 17, N(3, 2), 0.04f, 0.38f, 0.1f, null, 0f,
                d => Mathf.Sin(d.X * 13f + 2.4f * Mathf.Sin(d.Z * 6f)) * Mathf.Sin(d.Y * 11f) > 0.25f ? (Color?)groove : null);
            if (Rich) for (int k = 0; k < 7; k++)
                {
                    var d = D(k * 0.9f);
                    b.Limb(new[] { d * 0.24f + Y * 0.02f, d * 0.3f + Y * (0.16f + 0.06f * H(k, 1)) }, new[] { 0.045f, 0.055f }, k % 3 == 0 ? SeaCoral : k % 3 == 1 ? ShellLilac : SeaSun, 8, 0.45f, k, null, SeaCoral.Darkened(0.4f));
                }
            var stone = Palette.Hex("#d9c7ae");
            int M = N(30, 14);
            float R(float a) => 0.6f + 0.035f * Mathf.Sin(a * 3f + 1f) + 0.02f * Mathf.Sin(a * 7f);
            var prof = new[] { new Vector2(0.3f, 0.62f), new Vector2(0.62f, 0.62f), new Vector2(0.93f, 0.635f), new Vector2(1f, 0.68f), new Vector2(1f, 0.725f), new Vector2(0.95f, 0.755f), new Vector2(0.86f, 0.75f), new Vector2(0.84f, 0.762f), new Vector2(0f, 0.762f) };
            var g = new Vector3[prof.Length, M + 1];
            for (int j = 0; j < prof.Length; j++) for (int i = 0; i <= M; i++) { float a = Mathf.Tau * i / M; g[j, i] = D(a) * (R(a) * prof[j].X) + Y * prof[j].Y; }
            var by = new[] { -0.3f, -0.22f, -0.1f, 0.02f, 0.12f, -0.12f, 0.1f, 0.12f };
            using (b.Of(Finish.Stone)) Faces(b, g, (j, i) => Tone(stone, by[j] + (j < 7 ? 0.05f * (H(i, 3) - 0.5f) : 0f)), (j, i) => j < 2 ? Vector3.Down : j > 5 ? Y : D(Mathf.Tau * (i + 0.5f) / M) + Y * (j == 5 ? 1f : 0f));
            using (b.Of(Finish.Gloss))
                for (int k = 0; k < 16; k++)
                {
                    float r0 = (k & 1) == 1 ? 0.4f : 0.2f, r1 = 0.6f - r0;
                    b.Fan(Nacre(k * 0.4f, k, ShellCream), Y, [Y * 0.765f, D(Mathf.Tau * k / 16f) * r0 + Y * 0.765f, D(Mathf.Tau * (k + 1) / 16f) * r1 + Y * 0.765f]);
                }
            var ring = new Vector3[N(29, 13)];
            for (int i = 0; i < ring.Length; i++) ring[i] = D(Mathf.Tau * i / (ring.Length - 1)) * 0.44f + Y * 0.765f;
            b.Tube(ring, 0.012f, SeaGilt, N(5, 3), false);
            Scallop(b, V(0.1f, 0.775f, 0.22f), V(0, 0.1f, -0.995f), V(0, 0.995f, 0.1f), 0.24f, ShellCream, 9, 2.6f, 0.3f, 0.015f, nv: 4);
            for (int k = 0; k < 3; k++) Pearl(b, V(0.1f, 0.845f, 0.1f) + D(k * 2.1f) * 0.055f, 0.042f);
            Whelk(b, V(-0.3f, 0.8f, -0.12f), V(0.6f, 0.1f, 0.8f), Y, 0.17f, ShellPink);
            using (b.Of(Finish.Glass)) Turn(b, V(-0.2f, 0.765f, 0.28f), SeaAqua, 12, 0, 0, 0.045f, 0, 0.02f, 0.02f, 0.02f, 0.06f, 0.06f, 0.1f, 0.065f, 0.15f, 0.055f, 0.15f, 0, 0.1f);
        }

        /// <summary>A barrel sponge, ridged and pitted, a round cushion of sea silk tied on it.</summary>
        static void SpongePouf(MeshBuilder b, int color, int seed)
        {
            var c = Pick(color, Palette.Hex("#ef9a5b"));
            int M = N(32, 12), seg = N(24, 12);
            var prof = new[] { new Vector2(0.2f, 0f), new Vector2(0.27f, 0.05f), new Vector2(0.305f, 0.16f), new Vector2(0.3f, 0.3f), new Vector2(0.27f, 0.385f), new Vector2(0.235f, 0.4f) };
            var g = new Vector3[prof.Length, M + 1];
            for (int j = 0; j < prof.Length; j++) for (int i = 0; i <= M; i++) g[j, i] = D(Mathf.Tau * i / M) * (prof[j].X * ((i & 3) is 1 or 2 ? 1.07f : 0.95f)) + Y * prof[j].Y;
            Faces(b, g, (j, i) => Tone(c, ((i & 3) == 1 ? 0.12f : (i & 3) == 3 ? -0.14f : 0f) + 0.04f * j), (_, i) => D(Mathf.Tau * (i + 0.5f) / M));
            if (Rich) for (int k = 0; k < 16; k++) b.Lump(D(Mathf.Tau * (k / 2 * 4 + 1.5f) / M) * 0.31f + Y * (0.1f + 0.17f * (k & 1) + 0.05f * H(k, 1)), V(0.018f, 0.026f, 0.018f), c.Darkened(0.45f), k, 0, 0f);
            var cp = new[] { new Vector2(0f, 0.37f), new Vector2(0.25f, 0.385f), new Vector2(0.285f, 0.42f), new Vector2(0.26f, 0.455f), new Vector2(0.15f, 0.475f), new Vector2(0.04f, 0.47f), new Vector2(0f, 0.46f) };
            var q = new Vector3[cp.Length, seg + 1]; var cord = new Vector3[seg + 1];
            for (int j = 0; j < cp.Length; j++) for (int i = 0; i <= seg; i++) q[j, i] = D(Mathf.Tau * i / seg) * (cp[j].X * (i % 3 == 0 ? 1.03f : 1f)) + Y * (cp[j].Y - (i % 3 == 0 && cp[j].X > 0.1f ? 0.01f : 0f));
            for (int i = 0; i <= seg; i++) cord[i] = D(Mathf.Tau * i / seg) * 0.288f + Y * 0.42f;
            using (b.Of(Finish.Cloth)) Faces(b, q, (_, i) => (i / 3 & 1) == 1 ? KelpC : ShellCream, (j, i) => j < 1 ? Vector3.Down : j < 2 ? D(Mathf.Tau * i / seg) : Y + D(Mathf.Tau * i / seg) * 0.4f);
            b.Tube(cord, 0.014f, SeaGilt, N(5, 3), false);
            Pearl(b, V(0, 0.47f, 0), 0.03f);
        }

        /// <summary>Flat on the floor: a big sand dollar, five petals inlaid in it, a starfish in its middle.</summary>
        static void SandDollarRug(MeshBuilder b, int color, int seed)
        {
            var c = Pick(color, Palette.Hex("#f1d9bd"));
            int M = N(60, 20);
            float R(float a) => 1.25f * (1f - 0.09f * Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(a * 5f + Mathf.Pi * 0.5f * 5f)), 14f));
            var rows = new[] { new Vector2(1f, 0f), new Vector2(1f, 0.02f), new Vector2(0.965f, 0.032f), new Vector2(0.9f, 0.026f), new Vector2(0f, 0.03f) };
            var g = new Vector3[rows.Length, M + 1];
            for (int j = 0; j < rows.Length; j++) for (int i = 0; i <= M; i++) { float a = Mathf.Tau * i / M - Mathf.Pi * 0.5f; g[j, i] = D(a) * (R(a) * rows[j].X) + Y * rows[j].Y; }
            Faces(b, g, (j, _) => j switch { 0 => c.Darkened(0.2f), 1 => c.Lightened(0.3f), 2 => c.Darkened(0.12f), _ => c }, (j, i) => j == 0 ? g[1, i] : Y);
            var tints = new[] { ShellPink, ShellLilac, Palette.Hex("#9fd6cf"), Palette.Hex("#f2c97a"), Palette.Hex("#f0a0b8") };
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f - Mathf.Pi * 0.5f;
                Vector3 d = D(a), s = D(a + Mathf.Pi * 0.5f);
                int n = N(8, 4);
                var l = new Vector3[n + 1]; var r = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float t = i / (float)n, w = 0.2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * t)), 0.8f); var at = d * (0.14f + 0.7f * t) + Y * 0.035f; l[i] = at + s * w; r[i] = at - s * w; }
                using (b.Of(Finish.Gloss)) for (int i = 0; i < n; i++) b.Fan(Tone(tints[k], (i & 1) * 0.07f), Y, [l[i], l[i + 1], r[i + 1], r[i]]);
                b.Sweep(l, Same(0.016f, n + 1), Same(0.008f, n + 1), c.Lightened(0.55f), 4, new[] { Y }); b.Sweep(r, Same(0.016f, n + 1), Same(0.008f, n + 1), c.Lightened(0.55f), 4, new[] { Y });
                if (Rich) for (int j = 0; j < 4; j++) b.Lump(D(a + Mathf.Pi / 5f) * (0.45f + 0.14f * j) + Y * 0.032f, V(0.045f - 0.006f * j, 0.01f, 0.045f - 0.006f * j), c.Darkened(0.3f), j, 1, 0f);
            }
            Starfish(b, Y * 0.032f, Y, SeaCoral, 0.14f);
        }

        /// <summary>A mermaid's dressing table: pale stone on coral legs, drawers of mother-of-pearl with shell pulls, a big scallop stood on it
        /// round an oval glass ringed with gilt and pearls; her bottles, a string of pearls and a dish on it.</summary>
        static void ShellMirror(MeshBuilder b, int color, int seed)
        {
            const float z0 = 0.2f;
            foreach (int s in Sides) foreach (float z in new[] { -0.08f, 0.26f })
                    Twig(b, new[] { V(s * 0.52f, 0, z + z0), V(s * 0.546f, 0.25f, z + z0), V(s * 0.505f, 0.48f, z + z0) }, new[] { 0.055f, 0.045f, 0.05f }, SeaCoral, s * 4 + 9 + (z > 0 ? 1 : 0), 3);
            StoneSlab(b, V(0, 0.55f, 0.1f + z0), 1.24f, 0.15f, 0.5f);
            for (int s = -1; s <= 1; s++)
            {
                using (b.Of(Finish.Gloss)) b.RoundBox(V(s * 0.38f, 0.55f, -0.155f + z0), V(0.34f, 0.1f, 0.02f), 0.008f, Nacre(s, 1.3f, ShellPink), 1);
                Scallop(b, V(s * 0.38f, 0.575f, -0.17f + z0), Vector3.Down, Fwd, 0.055f, SeaGilt, 5, 2.3f, 0.25f, 0.006f, 10, 2, back: false);
            }
            Scallop(b, V(0, 0.62f, 0.36f + z0), V(0, 1f, 0.04f).Normalized(), V(0, 0.04f, -1f).Normalized(), 1.05f, Pick(color, Palette.Hex("#f7c6d4")), 13, 2.35f, 0.06f, 0.05f, nv: 7, beads: 0.038f);
            var c = V(0, 1.16f, 0.26f + z0);
            int n = N(32, 14);
            var o = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) o[i] = c + V(Mathf.Cos(Mathf.Tau * i / n) * 0.34f, Mathf.Sin(Mathf.Tau * i / n) * 0.38f, 0);
            using (b.Of(Finish.Glass))
            {
                b.Fan(Palette.Hex("#cfeaf2"), Fwd, new ReadOnlySpan<Vector3>(o, 0, n));
                b.Fan(Palette.Hex("#eefafc"), Fwd, [c + V(-0.2f, -0.1f, -0.006f), c + V(-0.13f, -0.17f, -0.006f), c + V(0.16f, 0.2f, -0.006f), c + V(0.09f, 0.25f, -0.006f)]);
                Turn(b, V(-0.42f, 0.652f, 0.02f + z0), ShellLilac, 12, 0, 0, 0.05f, 0, 0.07f, 0.05f, 0.045f, 0.1f, 0.02f, 0.115f, 0.02f, 0.14f, 0.035f, 0.15f, 0, 0.18f);
                Turn(b, V(-0.26f, 0.652f, 0.1f + z0), SeaAqua, 12, 0, 0, 0.035f, 0, 0.045f, 0.06f, 0.02f, 0.1f, 0.03f, 0.12f, 0, 0.14f);
            }
            b.Tube(o, 0.035f, SeaGilt, N(7, 4), false);
            int beads = N(20, 10);
            for (int k = 0; k < beads; k++) Pearl(b, c + V(Mathf.Cos(Mathf.Tau * k / beads) * 0.4f, Mathf.Sin(Mathf.Tau * k / beads) * 0.44f, -0.01f), 0.034f);
            Starfish(b, c + V(0, 0.47f, -0.03f), Fwd, SeaCoral, 0.13f);
            if (Rich) for (int k = 0; k < 14; k++) Pearl(b, V(0.2f + 0.13f * Mathf.Cos(Mathf.Tau * k / 14f), 0.668f, -0.01f + z0 + 0.07f * Mathf.Sin(Mathf.Tau * k / 14f)), 0.02f);
            Scallop(b, V(0.44f, 0.655f, 0.16f + z0), V(0, 0.33f, -0.94f), V(0, 0.94f, 0.33f), 0.15f, ShellCream, 7, 2.4f, 0.3f, 0.01f, nv: 3);
        }

        /// <summary>A tall stalk of kelp curled over at the top, a round cage of coral hanging from it with three glowing
        /// jellyfish inside.</summary>
        static void JellyLantern(MeshBuilder b, int color, int seed)
        {
            b.Lump(V(0, 0.06f, 0), V(0.25f, 0.1f, 0.23f), SeaRockC, 6, N(2, 1), 0.12f);
            var stalk = Palette.Hex("#5d8f4a");
            b.Limb(new[] { V(-0.2f, 0.05f, 0), V(-0.15f, 0.8f, 0), V(-0.23f, 1.5f, 0), V(-0.15f, 1.95f, 0), V(0.05f, 2.12f, 0), V(0.25f, 2.03f, 0) }, new[] { 0.055f, 0.048f, 0.042f, 0.036f, 0.03f, 0.022f }, stalk, N(7, 5), 0.45f, 7);
            for (int i = 0; i < 7; i++) KelpLeaf(b, V(-0.18f, 0.2f + 0.24f * i, 0), V((i & 1) == 1 ? -0.8f : 0.8f, 0, i % 3 == 0 ? -0.6f : 0.6f), 0.3f + 0.03f * i, stalk, KelpTip);
            var c = V(0.25f, 1.6f, 0);
            Rod(b, 0.011f, stalk.Darkened(0.3f), V(0.25f, 2.04f, 0), c + Y * 0.34f);
            var cage = Pick(color, Palette.Hex("#f7c6a0"));
            Turn(b, c, cage, 14, 0, 0.37f, 0.05f, 0.36f, 0.13f, 0.31f, 0.15f, 0.29f, 0.12f, 0.285f);
            Turn(b, c, cage, 14, 0.12f, -0.29f, 0.15f, -0.3f, 0.1f, -0.34f, 0.03f, -0.37f, 0, -0.4f);
            if (Rich) foreach (int s in Sides) Scallop(b, c + V(0, 0.29f, s * 0.02f), Y, V(0, 0, s), 0.1f, cage, 7, nv: 2, back: false);
            Pearl(b, c - Y * 0.42f, 0.03f);
            int bars = N(8, 5);
            for (int k = 0; k < bars; k++)
            {
                var d = D(Mathf.Tau * k / bars);
                var bar = new Vector3[N(9, 5)];
                for (int j = 0; j < bar.Length; j++) { float ph = (j / (bar.Length - 1f) - 0.5f) * Mathf.Pi; bar[j] = c + d * (0.12f + 0.18f * Mathf.Cos(ph)) + Y * (0.3f * Mathf.Sin(ph)); }
                b.Tube(bar, 0.011f, cage, N(5, 3), false);
            }
            b.Use(Mat.NightGlow);
            var cols = new[] { Palette.Hex("#ff9ad5"), Palette.Hex("#9ef0ff"), Palette.Hex("#d8a8ff") };
            var at = new[] { V(-0.08f, 0.08f, 0.02f), V(0.1f, -0.03f, -0.05f), V(0f, -0.13f, 0.1f) };
            for (int k = 0; k < 3; k++)
            {
                var q = c + at[k];
                Turn(b, q, cols[k], 12, 0, 0.065f, 0.045f, 0.055f, 0.072f, 0.02f, 0.078f, -0.012f, 0.06f, -0.005f, 0, 0.01f);
                for (int j = 0; j < N(5, 3); j++)
                {
                    float a = Mathf.Tau * j / N(5, 3);
                    b.Sweep(new[] { q + D(a) * 0.045f, q + D(a + 0.3f) * 0.055f - Y * 0.08f, q + D(a) * 0.03f - Y * 0.16f }, new[] { 0.008f, 0.01f, 0.002f }, new[] { 0.005f, 0.006f, 0.002f }, cols[k].Lightened(0.3f), 4);
                }
            }
            b.Use(Mat.Toon);
            if (!Rich) return;
            Starfish(b, V(0.14f, 0.13f, -0.13f), V(0.26f, 0.87f, -0.43f), SeaCoral, 0.1f);
            Barnacles(b, V(-0.05f, 0.12f, -0.19f), V(0, 0.57f, -0.82f), 5);
        }
    }
}
