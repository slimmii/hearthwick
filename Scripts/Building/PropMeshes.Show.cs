// The furniture to show things off on (Scripts/Storage/, PropInfo.Shows): a trophy board, a marble plinth, a shelf of three
// niches, a glass case and a treasure cabinet. Where the things stand on each is ShowSpots, where the names are written
// ShowPlates; what stands there is put in by StorageFeature. Sketched in tools/blender_sketch/showlook.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    /// <summary>A place on a showpiece, in the prop's own frame: where a thing stands, and the room it has there.</summary>
    public readonly record struct ShowSpot(Vector3 At, float Wide, float High);

    public static partial class PropMeshes
    {
        static readonly Color Marble = Palette.Hex("#efe9df"), MarbleD = Palette.Hex("#d3cabb"), Velvet = Palette.Hex("#a5344a"), Night = Palette.Hex("#2f3f73"), Mahogany = Palette.Hex("#7d4a32");
        const float WallZ = Back1 - 0.01f;

        /// <summary>The places on a showpiece, in the order of its pockets: row by row from the top, from the left as one stands before it (+x).</summary>
        public static readonly IReadOnlyDictionary<string, ShowSpot[]> ShowSpots = new Dictionary<string, ShowSpot[]>
        {
            ["show_board"] = [new(V(0, 1.168f, WallZ - 0.2f), 0.4f, 0.42f)],
            ["show_plinth"] = [new(V(0, 1.075f, 0), 0.46f, 0.6f)],
            ["show_shelf"] = [new(V(0.92f, 1.315f, WallZ - 0.24f), 0.4f, 0.42f), new(V(0, 1.315f, WallZ - 0.24f), 0.4f, 0.42f), new(V(-0.92f, 1.315f, WallZ - 0.24f), 0.4f, 0.42f)],
            ["show_case"] = [new(V(0, 0.966f, 0), 0.46f, 0.5f)],
            ["show_cabinet"] = [Bay(1, 1), Bay(0, 1), Bay(-1, 1), Bay(1, 0), Bay(0, 0), Bay(-1, 0)],
        };
        static ShowSpot Bay(int x, int up) => new(V(x * 0.85f, up == 0 ? 0.885f : 1.485f, CabZ + 0.01f), 0.4f, up == 0 ? 0.42f : 0.36f);

        /// <summary>The brass plates: the middle of each one's face (it looks to -z) and how wide it is. A plate is about the places with its
        /// number, counted round (the cabinet's three: the two places over each).</summary>
        public static readonly IReadOnlyDictionary<string, (Vector3 At, float Wide)[]> ShowPlates = new Dictionary<string, (Vector3, float)[]>
        {
            ["show_board"] = [(V(0, 1.0f, WallZ - 0.214f), 0.26f)],
            ["show_plinth"] = [(V(0, 0.52f, -0.256f), 0.28f)],
            ["show_shelf"] = [(V(0.92f, 1.172f, WallZ - 0.431f), 0.26f), (V(0, 1.172f, WallZ - 0.431f), 0.26f), (V(-0.92f, 1.172f, WallZ - 0.431f), 0.26f)],
            ["show_case"] = [(V(0, 0.74f, -0.503f), 0.3f)],
            ["show_cabinet"] = [(V(0.88f, 0.665f, CabZ - CabD * 0.5f - 0.042f), 0.28f), (V(0, 0.665f, CabZ - CabD * 0.5f - 0.042f), 0.28f), (V(-0.88f, 0.665f, CabZ - CabD * 0.5f - 0.042f), 0.28f)],
        };

        static void RegisterShow()
        {
            builders["show_board"] = ShowBoard;
            builders["show_plinth"] = ShowPlinth;
            builders["show_shelf"] = ShowShelf;
            builders["show_case"] = ShowCase;
            builders["show_cabinet"] = ShowCabinet;
            lights["show_case"] = new PropLight(new Vector3(0, 1.42f, 0), Warm, 1.1f, 3.2f);
        }

        /// <summary>The glass of the case.</summary>
        static StandardMaterial3D caseGlass;
        static StandardMaterial3D CaseGlass => caseGlass ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(0.88f, 0.96f, 1f, 0.13f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.06f, MetallicSpecular = 0.9f,
            RimEnabled = true, Rim = 0.35f, CullMode = BaseMaterial3D.CullModeEnum.Back, RenderPriority = 1,
        };

        /// <summary>A brass plate for a name, on a face looking to -z: the middle of its front is ShowPlates'.</summary>
        static void NamePlate(MeshBuilder b, Vector3 face, float w, float h = 0.075f)
        {
            b.RoundBox(face - Fwd * 0.012f, V(w, h, 0.014f), 0.005f, Brass, 1);
            b.Slab(face - Fwd * 0.003f, X, Fwd, V(w - 0.024f, h - 0.022f, 0.006f), Brass.Lightened(0.4f), true);
        }

        static void NamePlates(MeshBuilder b, string id, float h) { foreach (var (at, w) in ShowPlates[id]) NamePlate(b, at, w, h); }

        static void Tassel(MeshBuilder b, Vector3 p)
        {
            b.Sphere(p, 0.02f, Brass, N(5, 3), N(8, 5));
            Turn(b, p - Y * 0.09f, Brass.Lightened(0.15f), 8, 0.026f, 0, 0.022f, 0.03f, 0.01f, 0.075f);
        }

        /// <summary>Half a wreath of laurel: a bowed twig, leaves in pairs, a gold berry here and there.</summary>
        static void Laurel(MeshBuilder b, Vector3 foot, int side, float h)
        {
            var keys = new Vector3[6];
            for (int i = 0; i < 6; i++) { float t = i / 5f; keys[i] = foot + V(side * (0.03f + 0.41f * Mathf.Sin(Mathf.Pi * (0.06f + 0.74f * t))), h * t, 0); }
            b.Pipe(keys, 0.011f, Brass.Darkened(0.25f), 12, 5);
            int n = N(11, 6);
            var q = Fittings.Smooth(keys, n);
            using var _ = b.Of(Finish.Plain);
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = q[i], d = (q[i] - q[i - 1]).Normalized(), o = d.Cross(Fwd);
                foreach (int s in Sides)
                {
                    var way = (d * 0.75f + o * (s * 0.7f)).Normalized();
                    float len = (0.14f - 0.004f * i) * (Rich ? 1f : 1.4f);
                    Vector3 m = p + way * (len * 0.5f) + Fwd * 0.022f, w = way.Cross(Fwd) * (len * 0.24f), tip = p + way * len;
                    foreach (int e in Sides) b.Fan(Tone(i % 2 == 0 == s > 0 ? Palette.LeafDark : Grassy, 0.07f * e), Fwd, [p, m, tip, m + w * e - Fwd * 0.014f]);
                }
            }
            if (Rich) for (int i = 2; i <= n; i += 3) b.Sphere(q[i] + Fwd * 0.026f, 0.017f, Brass, 4, 6);
        }

        // ------------------------------------------------------------------ the trophy board

        static readonly Vector2[] BoardShape = { new(-0.36f, 0.42f), new(-0.2f, 0.4f), new(0, 0.47f), new(0.2f, 0.4f), new(0.36f, 0.42f), new(0.385f, 0.1f), new(0.33f, -0.17f), new(0.2f, -0.36f), new(0, -0.48f), new(-0.2f, -0.36f), new(-0.33f, -0.17f), new(-0.385f, 0.1f) };

        static void ShowBoard(MeshBuilder b, int color, int seed)
        {
            const float y0 = 1.42f; float z = WallZ;
            var paint = Pick(color, Palette.Hex("#3f6fa8"));
            foreach (int s in Sides) Laurel(b, V(0, y0 - 0.53f, z - 0.035f), s, 0.98f);
            foreach (var (k, back, front, col) in new[] { (1f, 0f, 0.045f, Palette.WoodDark), (0.92f, 0.03f, 0.062f, Brass), (0.86f, 0.05f, 0.072f, paint) })
            {
                var p = new Vector3[BoardShape.Length];
                for (int i = 0; i < p.Length; i++) p[i] = V(BoardShape[i].X * k, y0 + BoardShape[i].Y * k, z - front);
                using var _ = b.Of(col == Brass ? Finish.Metal : Finish.Gloss);
                // (from the middle: the outline is not convex at its top)
                var mid = V(0, y0, z - front);
                for (int i = 0; i < p.Length; i++)
                {
                    var q = p[(i + 1) % p.Length];
                    b.Fan(col, Fwd, [mid, p[i], q]);
                    b.Fan(col.Darkened(0.12f), (p[i] + q) * 0.5f - mid, [p[i], q, q - Fwd * (front - back), p[i] - Fwd * (front - back)]);
                }
            }
            if (Rich) foreach (float x in new[] { -0.18f, 0f, 0.18f }) b.Slab(V(x, y0 + 0.03f, z - 0.074f), X, Fwd, V(0.012f, 0.5f - Mathf.Abs(x) * 0.5f, 0.006f), paint.Lightened(0.16f), true);
            Rosette(b, V(0, y0 + 0.31f, z - 0.075f), X, Fwd, 0.08f, Linen);
            // the shelf: a half round on a carved corbel
            int n = N(14, 7);
            foreach (var (r, ya, yb, col) in new[] { (1f, 1.128f, 1.168f, Palette.WoodLight), (0.86f, 1.092f, 1.13f, Palette.WoodDark) })
            {
                var top = new Vector3[n + 1]; var low = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float a = Mathf.Pi * i / n; top[i] = V(Mathf.Cos(a) * 0.27f * r, yb, z - 0.05f - Mathf.Sin(a) * 0.31f * r); low[i] = V(top[i].X, ya, top[i].Z); }
                using var _ = b.Of(Finish.Wood);
                b.Fan(col.Lightened(0.06f), Y, top); b.Fan(col.Darkened(0.2f), -Y, low);
                for (int i = 0; i < n; i++) b.Fan(col, (top[i] + top[i + 1]) * 0.5f - V(0, yb, z), [top[i], top[i + 1], low[i + 1], low[i]]);
            }
            Turn(b, V(0, 1.0f, z - 0.1f), Palette.Wood, 12, 0, -0.1f, 0.05f, -0.07f, 0.075f, 0, 0.12f, 0.06f, 0.15f, 0.093f);
            b.Box(V(0, 1.0f, z - 0.17f), V(0.06f, 0.05f, 0.07f), Palette.WoodDark);
            NamePlates(b, "show_board", 0.075f);
        }

        // ------------------------------------------------------------------ the plinth

        static void ShowPlinth(MeshBuilder b, int color, int seed)
        {
            using (b.Of(Finish.Stone))
            {
                b.RoundBox(V(0, 0.05f, 0), V(0.74f, 0.1f, 0.74f), 0.02f, MarbleD, 1);
                b.RoundBox(V(0, 0.13f, 0), V(0.63f, 0.07f, 0.63f), 0.022f, Marble, 1);
                Turn(b, V(0, 0.16f, 0), Marble, 28, 0.285f, 0, 0.3f, 0.025f, 0.285f, 0.055f, 0.25f, 0.065f, 0.245f, 0.085f, 0.262f, 0.1f, 0.24f, 0.12f);
                // the shaft, fluted
                if (Rich)
                {
                    const int M = 48;
                    var rows = new (float Y, float R, float K)[] { (0.275f, 0.236f, 0), (0.33f, 0.232f, 0.6f), (0.36f, 0.23f, 1), (0.66f, 0.214f, 1), (0.69f, 0.213f, 0.6f), (0.745f, 0.212f, 0) };
                    var g = new Vector3[rows.Length, M];
                    for (int i = 0; i < rows.Length; i++) for (int j = 0; j < M; j++) g[i, j] = D(Mathf.Tau * j / M) * (rows[i].R - 0.024f * rows[i].K * (j % 4) switch { 0 => 0f, 2 => 1f, _ => 0.8f }) + Y * rows[i].Y;
                    b.Grid(g, Marble, wrapU: true, inside: (i, _) => V(0, rows[i].Y, 0));
                }
                else b.Cylinder(V(0, 0.27f, 0), V(0, 0.75f, 0), 0.232f, 0.212f, Marble, 10);
                Turn(b, V(0, 0.74f, 0), Marble, 28, 0.212f, 0, 0.232f, 0.012f, 0.232f, 0.03f, 0.214f, 0.04f, 0.216f, 0.055f, 0.29f, 0.11f, 0.3f, 0.13f, 0.29f, 0.14f);
                if (Rich) for (int k = 0; k < 12; k++) b.Sphere(D(Mathf.Tau * (k + 0.5f) / 12f) * 0.264f + Y * 0.825f, 0.024f, Linen, 4, 7);
                b.RoundBox(V(0, 0.905f, 0), V(0.68f, 0.055f, 0.68f), 0.016f, Marble, 1);
                b.RoundBox(V(0, 0.944f, 0), V(0.61f, 0.032f, 0.61f), 0.01f, MarbleD, 1);
            }
            Turn(b, V(0, 0.752f, 0), Brass, 28, 0.234f, 0, 0.24f, 0.009f, 0.234f, 0.018f);
            Cushion(b, V(0, 1.012f, 0), 0.5f, 0.13f, 0.5f, Pick(color, Velvet), Brass);
            foreach (int sx in Sides) foreach (int sz in Sides) Tassel(b, V(sx * 0.236f, 1.004f, sz * 0.236f));
            b.Box(V(0, 0.52f, -0.225f), V(0.2f, 0.045f, 0.05f), Brass.Darkened(0.2f));
            NamePlates(b, "show_plinth", 0.08f);
        }

        // ------------------------------------------------------------------ the shelf of three niches

        static void ShowShelf(MeshBuilder b, int color, int seed)
        {
            const float w = 2.76f, y0 = 1.2f; float z = WallZ;
            Color li = Palette.WoodLight, dk = Palette.WoodDark, paint = Pick(color, Palette.Hex("#5fa38f"));
            b.RoundBox(V(0, y0 + 0.02f, z - 0.23f), V(w, 0.055f, 0.46f), 0.016f, li, 1);
            b.RoundBox(V(0, y0 - 0.03f, z - 0.215f), V(w - 0.1f, 0.05f, 0.4f), 0.012f, dk, 1);
            b.Box(V(0, y0 + 0.02f, z - 0.462f), V(w - 0.12f, 0.012f, 0.012f), Brass);
            foreach (int i in new[] { -1, 0, 1 })
            {
                float x = i * 0.92f; const float hw = 0.42f, top = 0.42f;
                int n = N(12, 6);
                var arc = new Vector3[n + 1]; var face = new Vector3[n + 3];
                for (int k = 0; k <= n; k++) { float a = Mathf.Pi * k / n; arc[k] = V(x + hw * Mathf.Cos(a), y0 + 0.05f + top + 0.2f * Mathf.Sin(a), z - 0.047f); face[k] = arc[k] - Fwd * 0.005f; }
                face[n + 1] = V(x - hw, y0 + 0.045f, z - 0.042f); face[n + 2] = V(x + hw, y0 + 0.045f, z - 0.042f);
                using (b.Of(Finish.Wood)) b.Fan(i == 0 ? (color >= 0 ? paint.Darkened(0.2f) : Barn) : paint, Fwd, face);
                b.Sweep(arc, Same(0.032f, n + 1), Same(0.035f, n + 1), li, N(8, 4), n: 3f);
                Rosette(b, V(x, y0 + 0.05f + top + 0.2f, z - 0.072f), X, Fwd, 0.066f, Linen);
                b.RoundBox(V(x, y0 + 0.061f, z - 0.24f), V(0.36f, 0.03f, 0.32f), 0.01f, dk, 1);
                Cushion(b, V(x, y0 + 0.092f, z - 0.24f), 0.32f, 0.06f, 0.28f, Velvet, Rich ? Brass : null);
            }
            foreach (float x in new[] { -1.34f, -0.46f, 0.46f, 1.34f }) Turned(b, V(x, y0 + 0.045f, z - 0.05f), 0.46f, 0.036f, li, Brass);
            // the brackets: a sawn scroll under the board
            var cut = new Vector2[] { new(0, 0), new(0.36f, 0), new(0.33f, -0.06f), new(0.2f, -0.1f), new(0.12f, -0.2f), new(0.07f, -0.33f), new(0, -0.36f) };
            foreach (float x in new[] { -1.15f, -0.46f, 0.46f, 1.15f })
            {
                Vector3 P(int s, Vector2 q) => V(x + s * 0.03f, y0 - 0.05f + q.Y, z - q.X);
                var hub = new Vector2(0.06f, -0.05f);
                using (b.Of(Finish.Wood))
                    for (int k = 0; k < cut.Length; k++)
                    {
                        Vector2 p = cut[k], q = cut[(k + 1) % cut.Length], o = (p + q) * 0.5f - hub;
                        foreach (int s in Sides) b.Fan(Palette.Wood, X * s, [P(s, hub), P(s, p), P(s, q)]);
                        b.Fan(dk, V(0, o.Y, -o.X), [P(-1, p), P(1, p), P(1, q), P(-1, q)]);
                    }
                foreach (int s in Sides) b.Scroll(V(x + s * 0.034f, y0 - 0.14f, z - 0.09f), Fwd, Y, 0.055f, 0.015f, 0.4f, 1.3f, 0.011f, Brass, 12, 4);
            }
            NamePlates(b, "show_shelf", 0.05f);
        }

        // ------------------------------------------------------------------ the glass case

        static void ShowCase(MeshBuilder b, int color, int seed)
        {
            const float w = 0.92f, h0 = 0.76f, h1 = 1.56f, q = 0.39f;
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = Palette.WoodLight, paint = Pick(color, Palette.Hex("#2f5f6f"));
            foreach (int sx in Sides) foreach (int sz in Sides) BunFoot(b, V(sx * 0.4f, 0, sz * 0.4f), 0.07f, 0.1f, dk);
            b.RoundBox(V(0, 0.125f, 0), V(w + 0.04f, 0.06f, w + 0.04f), 0.02f, dk, 1);
            b.Box(V(0, 0.42f, 0), V(w - 0.1f, 0.56f, w - 0.1f), wood);
            for (int a = 0; a < 4; a++)
            {
                float t = a * Mathf.Pi * 0.5f;
                Vector3 n = V(Mathf.Sin(t), 0, -Mathf.Cos(t)), u = V(Mathf.Cos(t), 0, Mathf.Sin(t));
                foreach (int s in Sides)
                {
                    Panel(b, n * (w * 0.5f - 0.048f) + u * (s * 0.185f) + Y * 0.42f, u, n, 0.35f, 0.5f, li, paint, 0.05f, 0.026f);
                    Rosette(b, n * (w * 0.5f - 0.026f) + u * (s * 0.185f) + Y * 0.42f, u, n, 0.085f, Brass, Linen);
                    b.Scroll(n * (q + 0.012f) + Y * (h1 - 0.075f) + u * (s * 0.3f), u * -s, -Y, 0.055f, 0.012f, 0, 1.2f, 0.008f, Brass, 12, 4);
                }
                b.Slab(n * (q + (a % 2 == 0 ? 0f : 0.0012f)) + Y * (h1 + (a % 2 == 0 ? 0f : 0.0012f)), u, n, V(q * 2f + 0.045f, 0.045f, 0.045f), Brass, true);
            }
            foreach (int sx in Sides) foreach (int sz in Sides)
            {
                Turned(b, V(sx * 0.415f, 0.15f, sz * 0.415f), 0.57f, 0.036f, li);
                Turn(b, V(sx * q, h0 + 0.03f, sz * q), Brass, 10, 0.03f, 0, 0.03f, 0.03f, 0.017f, 0.045f, 0.015f, 0.38f, 0.021f, 0.395f, 0.015f, 0.41f, 0.015f, h1 - h0 - 0.1f, 0.028f, h1 - h0 - 0.08f, 0.028f, h1 - h0 - 0.03f);
                // the ribs of its roof, up to the finial
                var rib = new Vector3[5]; int i = 0;
                foreach (var (r, y) in new[] { (q, 0.01f), (q * 0.93f, 0.09f), (q * 0.7f, 0.17f), (q * 0.38f, 0.225f), (0.05f, 0.25f) }) rib[i++] = V(sx * r, h1 + y, sz * r);
                b.Sweep(rib, Same(0.026f, 5), Same(0.026f, 5), Brass, N(6, 4));
            }
            b.RoundBox(V(0, h0 - 0.02f, 0), V(w + 0.06f, 0.06f, w + 0.06f), 0.02f, dk, 1);
            b.RoundBox(V(0, h0 + 0.02f, 0), V(w, 0.03f, w), 0.01f, Brass, 1);
            using (b.Of(Finish.Cloth))
            {
                b.RoundBox(V(0, h0 + 0.055f, 0), V(0.7f, 0.05f, 0.7f), 0.014f, Night, 1);
                b.RoundBox(V(0, h0 + 0.1f, 0), V(0.52f, 0.05f, 0.52f), 0.014f, Night.Lightened(0.1f), 1);
            }
            Cushion(b, V(0, h0 + 0.155f, 0), 0.4f, 0.1f, 0.4f, Velvet, Brass);
            Turn(b, V(0, h1 + 0.235f, 0), Brass, 12, 0.075f, 0, 0.08f, 0.02f, 0.05f, 0.035f, 0.03f, 0.06f, 0.055f, 0.1f, 0.05f, 0.13f, 0.02f, 0.15f, 0.012f, 0.2f, 0, 0.23f);
            NamePlates(b, "show_case", 0.05f);
            // the panes, just inside the brass, and the roof's
            b.Use(CaseGlass);
            const float g = q - 0.006f;
            for (int a = 0; a < 4; a++)
            {
                float t = a * Mathf.Pi * 0.5f;
                Vector3 n = V(Mathf.Sin(t), 0, -Mathf.Cos(t)), u = V(Mathf.Cos(t), 0, Mathf.Sin(t));
                b.Quad(n * g - u * g + Y * (h0 + 0.036f), n * g + u * g + Y * (h0 + 0.036f), n * g + u * g + Y * (h1 - 0.02f), n * g - u * g + Y * (h1 - 0.02f), Colors.White, n);
                b.Fan(Colors.White, n + Y, [n * g - u * g + Y * (h1 + 0.02f), n * g + u * g + Y * (h1 + 0.02f), n * (q * 0.68f) + u * (q * 0.68f) + Y * (h1 + 0.165f), n * (q * 0.68f) - u * (q * 0.68f) + Y * (h1 + 0.165f)]);
                b.Fan(Colors.White, n + Y, [n * (q * 0.68f) - u * (q * 0.68f) + Y * (h1 + 0.165f), n * (q * 0.68f) + u * (q * 0.68f) + Y * (h1 + 0.165f), Y * (h1 + 0.245f)]);
            }
            Plain(b);
        }

        // ------------------------------------------------------------------ the treasure cabinet

        const float CabD = 0.52f, CabZ = WallZ - CabD * 0.5f;

        static void ShowCabinet(MeshBuilder b, int color, int seed)
        {
            const float w = 2.72f, d = CabD, zc = CabZ, fz = zc - d * 0.5f, yb = 0.82f, yt = 1.92f;
            Color wood = Pick(color, Mahogany), dk = wood.Darkened(0.28f), li = wood.Lightened(0.14f);
            foreach (float x in new[] { -1.27f, -0.42f, 0.42f, 1.27f }) foreach (int s in Sides) BunFoot(b, V(x, 0, zc + s * 0.19f), 0.075f, 0.1f, dk);
            using var _ = b.Of(Finish.Wood);
            b.RoundBox(V(0, 0.125f, zc), V(w + 0.06f, 0.06f, d + 0.06f), 0.02f, dk, 1);
            b.Box(V(0, 0.46f, zc), V(w, 0.62f, d), wood);
            foreach (int i in new[] { -1, 0, 1 })
            {
                float x = i * 0.88f;
                Panel(b, V(x, 0.36f, fz - 0.002f), X, Fwd, 0.8f, 0.38f, li, i == 0 ? Velvet : Night, 0.055f, 0.03f);
                Rosette(b, V(x, 0.36f, fz - 0.028f), X, Fwd, 0.1f, Brass, Linen);
                b.RoundBox(V(x, 0.665f, fz - 0.008f), V(0.78f, 0.15f, 0.03f), 0.012f, li, 1);
                foreach (int s in Sides) Knob(b, V(x + s * 0.25f, 0.665f, fz - 0.022f), 0.022f);
            }
            b.RoundBox(V(0, 0.795f, zc - 0.015f), V(w + 0.1f, 0.05f, d + 0.08f), 0.018f, wood.Lightened(0.22f), 1);
            // over it, open: velvet behind, tufted, the sides, a board, turned columns between the bays
            using (b.Of(Finish.Cloth)) b.Box(V(0, (yb + yt) * 0.5f, WallZ - 0.02f), V(w - 0.06f, yt - yb, 0.03f), Night);
            if (Rich)
                for (int i = 0; i < 27; i++)
                {
                    float x = (i % 9 - 4) * 0.3f + (i / 9 % 2 == 1 ? 0.15f : 0f);
                    if (Mathf.Abs(x) < 1.28f) b.Sphere(V(x, 1.0f + i / 9 * 0.32f, WallZ - 0.037f), 0.015f, Brass, 3, 6);
                }
            foreach (int s in Sides) b.Box(V(s * (w * 0.5f - 0.04f), (yb + yt) * 0.5f, zc + 0.03f), V(0.07f, yt - yb, d - 0.08f), wood);
            b.RoundBox(V(0, 1.4f, zc + 0.02f), V(w - 0.08f, 0.045f, d - 0.08f), 0.012f, li, 1);
            b.Box(V(0, 1.4f, fz + 0.052f), V(w - 0.16f, 0.014f, 0.02f), Brass);
            foreach (float x in new[] { -1.3f, -0.425f, 0.425f, 1.3f }) Turned(b, V(x, yb, fz + 0.045f), yt - yb, 0.04f, li, seg: 12);
            foreach (int i in new[] { -1, 0, 1 })
            {
                foreach (int s in Sides) b.Arch(V(i * 0.86f + s * 0.4f, 1.68f, fz + 0.045f), X * -s, 0.4f, 0.2f, 0.04f, 0.05f, li);
                foreach (float y in new[] { yb, 1.4225f })
                {
                    b.RoundBox(V(i * 0.85f, y + 0.014f, zc + 0.01f), V(0.38f, 0.03f, 0.32f), 0.01f, dk, 1);
                    Cushion(b, V(i * 0.85f, y + 0.041f, zc + 0.01f), 0.34f, 0.052f, 0.28f, Velvet, Rich ? Brass : null);
                }
            }
            // a cornice in steps with teeth under it, a crest with a crown, two urns
            b.RoundBox(V(0, 1.945f, zc - 0.015f), V(w + 0.05f, 0.05f, d + 0.03f), 0.012f, dk, 1);
            b.RoundBox(V(0, 1.985f, zc - 0.03f), V(w + 0.1f, 0.035f, d + 0.06f), 0.01f, li, 1);
            b.RoundBox(V(0, 2.02f, zc - 0.048f), V(w + 0.16f, 0.04f, d + 0.096f), 0.012f, dk, 1);
            if (Rich) for (int i = 0; i < 28; i++) b.Box(V(-1.31f + i * 0.097f, 1.948f, fz - 0.046f), V(0.045f, 0.03f, 0.04f), li);
            Crest(b, 1.5f, 2.035f, 2.08f, fz - 0.02f, fz + 0.04f, wood, 0.2f);
            foreach (int s in Sides) Turned(b, V(s * 1.32f, 2.035f, fz + 0.03f), 0.12f, 0.045f, li, Brass);
            var c = V(0, 2.15f, fz - 0.04f);
            b.Slab(c + Y * 0.012f, X, Fwd, V(0.24f, 0.035f, 0.024f), Brass);
            using (b.Of(Finish.Metal))
                for (int k = -2; k <= 2; k++)
                {
                    float x = k * 0.046f, top = 0.13f - Mathf.Abs(k) * 0.014f;
                    b.Fan(Brass, Fwd, [c + V(x - 0.023f, 0.028f, -0.006f), c + V(x + 0.023f, 0.028f, -0.006f), c + V(x * 1.25f, top, -0.008f)]);
                    if (Rich) b.Sphere(c + V(x * 1.25f, top + 0.006f, -0.008f), 0.012f, k % 2 == 0 ? Velvet.Lightened(0.15f) : Linen, 3, 6);
                }
            NamePlates(b, "show_cabinet", 0.06f);
        }
    }
}
