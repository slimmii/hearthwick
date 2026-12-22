// What makes people worth a second look: locks of hair laid over the shell (each its own shade, some across the others, a
// few strays), cloth with stitched seams, embroidered bands at the hems, turned collars, belts with a tongue and an end that
// hangs down, buttons with a rim, fingers, boots with a welt, caps, laces tied in a bow and a buckled strap. Sketched in
// tools/blender_sketch/charlook.py. All of it is left out where shapes are plain (GraphicsPreset.PlainShapes): there the
// parts are what they were.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        /// <summary>Whether people are built with all their details.</summary>
        public static readonly bool Rich = !World.GraphicsFeature.Started.PlainShapes && !MeshBuilder.FacetedCharacters;

        /// <summary>What is of metal, leather or skin on somebody, whatever is said for the part it is on.</summary>
        static List<(Color, Finish)> Materials(Appearance a) => new()
        {
            (Palette.Metal[0], Finish.Metal), (Palette.Metal[1], Finish.Metal), (Brass, Finish.Metal), (Palette.Gold, Finish.Metal),
            (Leather, Finish.Leather), (LeatherDark, Finish.Leather), (a.SkinC, Finish.Skin),
        };

        /// <summary>A builder for a part of somebody that is of f unless a colour says otherwise.</summary>
        public static MeshBuilder Sculpt(Appearance a, Finish f)
        {
            var b = MeshBuilder.Sculpt();
            b.Finishes = Materials(a);
            b.Finish = f;
            return b;
        }

        static float Hash(int i, int seed = 0) => Faceted.H(i, seed);
        static Color Tone(Color c, float k) => k >= 0 ? c.Lightened(k) : c.Darkened(-k);

        // ------------------------------------------------------------------ the face

        /// <summary>The skin's own tones: warmer over the cheeks, the nose and the chin, a little lighter on the forehead.</summary>
        public static Func<Vector3, Color> Complexion(Appearance a)
        {
            var skin = a.SkinC;
            var warm = new Color(skin.R, skin.G * 0.9f, skin.B * 0.86f);
            return p =>
            {
                if (p.Z > 0.02f) return skin;
                float cheek = Mathf.Exp(-(Sq((Mathf.Abs(p.X) - 0.16f) / 0.075f) + Sq((p.Y + 0.085f) / 0.06f)));
                float nose = 0.6f * Mathf.Exp(-(Sq(p.X / 0.045f) + Sq((p.Y - NoseY) / 0.045f)));
                float chin = 0.45f * Mathf.Exp(-(Sq(p.X / 0.09f) + Sq((p.Y + 0.235f) / 0.05f)));
                float brow = Mathf.Clamp((p.Y - 0.05f) / 0.15f, 0f, 1f) * 0.04f;
                return skin.Lerp(warm, Mathf.Min(0.7f, cheek * 0.6f + nose + chin)).Lightened(brow);
            };
            static float Sq(float v) => v * v;
        }

        /// <summary>The fold of the lid over an eye and the line of its lashes.</summary>
        static void Lid(MeshBuilder b, Appearance a, float s, float rx, float ry, Func<Vector2, float> under, float dy = 0f, float line = 1f)
        {
            if (!Rich) return;
            var c = new Vector2(s * EyeX, EyeY + dy);
            List<Vector2> Arc(float k, float up, float from, float to, int n = 12)
            {
                var l = new List<Vector2>(n + 2);
                for (int i = 0; i <= n; i++)
                {
                    float t = Mathf.DegToRad(Mathf.Lerp(from, to, i / (float)n));
                    l.Add(c + new Vector2(s * rx * k * Mathf.Cos(t), up + ry * k * Mathf.Sin(t)));
                }
                return l;
            }
            using (b.Of(Finish.Skin))
                Face.Stroke(b, Arc(1.1f, 0.008f, 158f, 22f), t => 0.0085f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Clamp(t, 0f, 1f))), 0.6f), 0.0038f, a.SkinC.Darkened(0.11f));
            var lash = Arc(1.02f, 0f, 166f, 10f);
            lash.Add(lash[^1] + new Vector2(s * 0.007f, 0.004f));
            Face.Stroke(b, lash, t => line * (0.0022f + 0.0044f * t) * (t > 0.9f ? Mathf.Lerp(1f, 0.25f, (t - 0.9f) / 0.1f) : Mathf.Min(1f, 0.3f + t * 4f)), 0.0036f, LashC(a), under);
        }

        // ------------------------------------------------------------------ hair

        /// <summary>Locks laid over a shell of hair from its crown to its edge: n of them, w wide and d thick, starting t0 down it,
        /// turning aside by up to sweep and standing off by up to flick at their tips. `over`: how high they lie on the shell.</summary>
        static void LockRow(MeshBuilder b, Shell s, Color c, int n, float w, float d, float t0, float sweep, float flick, int seed, float over = 0f, float reach = 1.02f, float vary = 0.09f)
        {
            const int M = 11;
            for (int k = 0; k < n; k++)
            {
                float phi = Mathf.Tau * (k + (Hash(k, seed) - 0.5f) * 0.55f) / n, turn = (Hash(k, seed + 1) - 0.35f) * sweep;
                float end = reach + (Hash(k, seed + 2) - 0.5f) * vary, from = t0 * (0.6f + 0.8f * Hash(k, seed + 3)), stand = flick * Hash(k, seed + 4), size = 0.82f + 0.36f * Hash(k, seed + 5);
                var tone = Tone(c, (Hash(k, seed + 6) - 0.5f) * 0.13f);
                var pts = new List<Vector3>(M + 1); var ws = new List<float>(M + 1); var ds = new List<float>(M + 1); var ups = new List<Vector3>(M + 1);
                for (int i = 0; i <= M; i++)
                {
                    float t = i / (float)M, at = Mathf.Lerp(from, end, t);
                    var (p, nn) = s.On(phi + turn * t * t, at);
                    // under a hat (or a band) it lies flat
                    float free = s.Circlet ? Mathf.Clamp((Mathf.Abs(p.Y - s.Cap - 0.045f) - 0.03f) / 0.04f, 0f, 1f) : Mathf.Clamp((s.Cap - 0.045f - p.Y) / 0.05f, 0f, 1f);
                    float grow = t < 0.3f ? Mathf.Pow(Mathf.Sin(t / 0.3f * Mathf.Pi * 0.5f), 0.7f) : Mathf.Pow(Mathf.Max(0f, Mathf.Cos((t - 0.3f) / 0.7f * Mathf.Pi * 0.5f)), 0.6f);
                    if (i == M) grow = 0f;
                    pts.Add(p + nn * (over * free - 0.004f - 0.016f * (1f - free) + stand * Mathf.Pow(Mathf.Max(0f, t - 0.7f) / 0.3f, 2f)));
                    ws.Add(w * size * Mathf.Max(grow, i == M ? 0f : 0.05f)); ds.Add(d * Mathf.Lerp(0.15f, 1f, free) * Mathf.Max(grow, i == M ? 0f : 0.05f)); ups.Add(nn);
                }
                b.Sweep(pts, ws, ds, tone, 8, ups, 2f, roundCaps: false,
                    colorAt: (i, j) => Tone(tone, 0.07f * Mathf.Sin(Mathf.Tau * j / 8f) - 0.10f * (1f - Mathf.Min(1f, i / 4f)) + 0.05f * i / M));
            }
        }

        // ------------------------------------------------------------------ cloth, leather and brass

        /// <summary>A thread along a ring round the body: a seam.</summary>
        static void Seam(MeshBuilder b, TorsoShape t, float y, float off, Color c, float r = 0.0016f, int n = 40, float a0 = 0f, float a1 = Mathf.Tau)
        {
            if (!Rich) return;
            var pts = new List<Vector3>(n + 1);
            for (int i = 0; i <= n; i++) pts.Add(t.Point(y, Mathf.Lerp(a0, a1, i / (float)n), off));
            b.Tube(pts, r, c, 4, false);
        }

        /// <summary>A row of single stitches up or along the body, from (y0, a0) to (y1, a1).</summary>
        static void Stitches(MeshBuilder b, TorsoShape t, float y0, float a0, float y1, float a1, int n, Color c, float off, float r = 0.0017f)
        {
            if (!Rich) return;
            for (int i = 0; i < n; i++)
            {
                float u0 = (i + 0.2f) / n, u1 = (i + 0.8f) / n;
                b.Tube(new[] { t.Point(Mathf.Lerp(y0, y1, u0), Mathf.Lerp(a0, a1, u0), off), t.Point(Mathf.Lerp(y0, y1, u1), Mathf.Lerp(a0, a1, u1), off) }, r, c, 4, false);
            }
        }

        /// <summary>A yoke: a second layer of cloth over the shoulders, sewn on along its edge.</summary>
        static void Yoke(MeshBuilder b, TorsoShape t, Color c, float y = 0.352f, float thick = 0.005f)
        {
            if (!Rich) return;
            t.Layer(b, y, 0.437f, 0, Mathf.Tau, thick, c, rows: 6, cols: 40, roundY: 0.12f);
            Seam(b, t, y + 0.008f, thick + 0.0005f, c.Lightened(0.4f));
        }

        /// <summary>A collar turned down round the neck, open in front; its points hang down.</summary>
        static void Collar(MeshBuilder b, TorsoShape t, Color c, float open = 0.16f, float point = 0.03f, float width = 0.03f)
        {
            const int cols = 36, rows = 5;
            var g = new Vector3[rows + 1, cols + 1];
            for (int j = 0; j <= cols; j++)
            {
                float a = Mathf.Lerp(open, Mathf.Tau - open, j / (float)cols), near = Mathf.Pow(1f - Mathf.Min(1f, 2f * Mathf.Min(j, cols - j) / (float)cols), 6f);
                float drop = width + point * near;
                for (int i = 0; i <= rows; i++)
                {
                    float u = i / (float)rows;
                    // up from the neck, over, and down on the shoulders
                    float y = 0.434f + (i == 0 ? -0.004f : i == 1 ? 0.012f : 0.014f - drop * (u - 0.2f) / 0.8f);
                    g[i, j] = i <= 1 ? t.Point(0.436f, a, 0.003f + 0.004f * i) + Vector3.Up * (i == 0 ? -0.004f : 0.013f) : t.Point(Mathf.Min(y, 0.436f), a + near * 0.12f * (j < cols / 2 ? -1f : 1f) * (u - 0.2f), 0.0125f + 0.002f * Mathf.Sin(u * Mathf.Pi)) + Vector3.Up * Mathf.Max(0f, y - 0.436f);
                }
            }
            b.Grid(g, c, inside: (i, j) => new Vector3(0, g[i, j].Y - 0.05f, 0), doubleSided: true, backColorAt: (i, j) => c.Darkened(0.2f),
                colorAt: (i, j) => i == rows ? c.Darkened(0.12f) : c);
            var edge = new List<Vector3>();
            for (int j = 0; j <= cols; j++) edge.Add(g[rows, j]);
            b.Tube(edge, 0.0028f, c.Darkened(0.1f), 5);
        }

        public enum Motif { Diamonds, Zigzag, Flowers, Scallops, Stars }

        /// <summary>A band of another cloth sewn on along the hem of the skirt that t hung last, its edges piped, with a motif
        /// stitched on it in thread.</summary>
        static void HemBand(MeshBuilder b, TorsoShape t, Color band, Color thread, Motif motif, float h = 0.03f, float off = 0.003f, int every = 4)
        {
            var g = t.LastSkirt;
            int R = g.GetLength(0) - 1, C = g.GetLength(1);
            bool ring = t.LastRing;
            Vector3 At(float up, int j)
            {
                // `up` metres over the hem, along the skirt
                j = ring ? (j % C + C) % C : Mathf.Clamp(j, 0, C - 1);
                int r = R; float left = up;
                while (r > 1 && left > g[r, j].DistanceTo(g[r - 1, j])) { left -= g[r, j].DistanceTo(g[r - 1, j]); r--; }
                float seg = g[r, j].DistanceTo(g[r - 1, j]);
                var p = g[r, j].Lerp(g[r - 1, j], seg > 1e-5f ? left / seg : 0f);
                return p + new Vector3(p.X, 0, p.Z).Normalized() * off;
            }
            if (!Rich)
            {
                var plain = new List<Vector3>();
                for (int j = 0; j <= (ring ? C : C - 1); j++) plain.Add(At(0f, j) - new Vector3(At(0f, j).X, 0, At(0f, j).Z).Normalized() * off);
                Hem(b, plain, 0.011f, band);
                return;
            }
            var s = new Vector3[5, C];
            for (int j = 0; j < C; j++)
            {
                var inn = new Vector3(g[R, j].X, 0, g[R, j].Z).Normalized() * (off + 0.004f);
                s[0, j] = At(-0.001f, j) - inn; s[1, j] = At(-0.003f, j); s[2, j] = At(h * 0.5f, j) + inn * 0.25f; s[3, j] = At(h, j); s[4, j] = At(h + 0.001f, j) - inn;
            }
            b.Grid(s, band, wrapU: ring, inside: (i, j) => new Vector3(0, s[i, j].Y, 0));
            foreach (float y in new[] { 0f, h })
            {
                var pipe = new List<Vector3>();
                for (int j = 0; j <= (ring ? C : C - 1); j++) pipe.Add(At(y, j));
                b.Tube(pipe, y == 0f ? 0.005f : 0.0032f, y == 0f ? band.Darkened(0.14f) : thread, 5, false);
            }
            for (int j = 0; j < C; j += every)
            {
                var m = At(h * 0.5f, j); var o = new Vector3(m.X, 0, m.Z).Normalized(); m += o * 0.0035f;
                var u = (At(h, j) - At(0f, j)).Normalized(); var r = (At(h * 0.5f, j + 1) - At(h * 0.5f, j - 1)).Normalized();
                float k = h * 0.3f;
                switch (motif)
                {
                    case Motif.Diamonds: Star(b, m, o, u, r, k, k * 0.8f, 4, j / every % 2 == 0 ? thread : thread.Lerp(band, 0.45f)); break;
                    case Motif.Stars: Star(b, m, o, u, r, k * 1.15f, k * 0.42f, 5, thread); break;
                    case Motif.Flowers:
                        if (j / every % 2 == 0) { Star(b, m, o, u, r, k * 1.15f, k * 0.75f, 5, thread); Star(b, m + o * 0.002f, o, u, r, k * 0.4f, k * 0.4f, 4, Palette.Gold); }
                        else { Star(b, m, o, (u + r).Normalized(), (r - u).Normalized(), k, k * 0.35f, 2, Palette.Leaf); }
                        break;
                    case Motif.Zigzag:
                        b.Tube(new[] { At(h * 0.2f, j) + o * 0.003f, At(h * 0.8f, j + every / 2) + o * 0.003f, At(h * 0.2f, j + every) + o * 0.003f }, 0.0024f, thread, 4, false);
                        break;
                    case Motif.Scallops:
                        for (int q = 0; q < 3; q++) Star(b, At(h * (0.3f + 0.2f * (q == 1 ? 1 : 0)), j + (q - 1)) + o * 0.003f, o, u, r, 0.0032f, 0.0032f, 4, thread);
                        break;
                }
            }
        }

        /// <summary>A little star (or diamond, or leaf) of thread on cloth at m: n points R long along u and r, r2 between them, raised in
        /// the middle.</summary>
        static void Star(MeshBuilder b, Vector3 m, Vector3 o, Vector3 u, Vector3 r, float R, float r2, int n, Color c)
        {
            Vector3 P(int i) { float a = Mathf.Pi * i / n, l = i % 2 == 0 ? R : r2; return m + (u * Mathf.Cos(a) + r * Mathf.Sin(a)) * l; }
            var top = m + o * 0.0025f;
            for (int i = 0; i < 2 * n; i++) b.Triangle(top, P(i), P(i + 1), c, o);
        }

        /// <summary>A motif stitched on the body at (y, a).</summary>
        static void Stitched(MeshBuilder b, TorsoShape t, float y, float a, float size, int points, float inner, Color c, float off)
        {
            if (!Rich) return;
            var xf = t.SurfaceXf(y, a, off);
            Star(b, xf.Origin, -xf.Basis.Z, xf.Basis.Y, xf.Basis.X, size, size * inner, points, c);
        }

        /// <summary>A leather belt: stitched along its edges, a buckle with its tongue, a loop, and the end hanging down.</summary>
        static void RichBelt(MeshBuilder b, TorsoShape t, float y, float h, Color c, Color buckle, float thick, float baseOff)
        {
            t.Layer(b, y - h * 0.5f, y + h * 0.5f, 0, Mathf.Tau, thick, c, baseOff, rows: 5, cols: 44, roundY: 0.35f);
            foreach (float s in Sides) Seam(b, t, y + s * h * 0.34f, thick + baseOff - 0.0005f, c.Lightened(0.4f), 0.0013f);
            using (b.PushXf(t.SurfaceXf(y, 0f, thick + baseOff)))
            {
                b.Tube(RoundRect(h * 1.2f, h * 1.3f, h * 0.2f, -0.004f, 3), 0.0055f, buckle, 6, false);
                b.Tube(new[] { new Vector3(h * 0.56f, 0, -0.004f), new Vector3(0, 0, -0.009f), new Vector3(-h * 0.56f, 0, -0.007f) }, 0.0034f, buckle.Lightened(0.15f), 5);
            }
            float a1 = -0.46f, lift = thick + baseOff + 0.004f;
            t.Strip(b, new List<(float, float)> { (y, -0.2f), (y - 0.002f, -0.36f), (y - 0.014f, a1), (y - 0.05f, a1 - 0.05f), (y - 0.1f, a1 - 0.07f) }, h * 0.62f, 0.005f, c.Darkened(0.06f), lift, 3);
            t.Layer(b, y - h * 0.62f, y + h * 0.62f, -0.4f, -0.3f, 0.006f, c.Darkened(0.12f), thick + baseOff + 0.004f, rows: 4, cols: 4, roundY: 0.4f, roundA: 0.5f);
        }

        /// <summary>A pouch on two loops, its flap curved, stitched and buttoned.</summary>
        static void RichPouch(MeshBuilder b, TorsoShape t, float y, float a, Color c, float lift, float size = 1f)
        {
            using (b.PushXf(t.SurfaceXf(y, a, lift)))
            using (b.PushXf(new Transform3D(Basis.FromScale(Vector3.One * size), Vector3.Zero)))
            {
                b.RoundBox(new Vector3(0, -0.034f, -0.018f), new Vector3(0.07f, 0.072f, 0.036f), 0.015f, c);
                var flap = c.Darkened(0.16f);
                var g = new Vector3[5, 9];
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 9; j++)
                    {
                        float u = j / 4f - 1f, v = i / 4f, down = 0.046f - 0.016f * u * u;
                        g[i, j] = new Vector3(u * 0.038f, 0.006f - v * down, -0.006f - 0.034f * Mathf.Min(1f, Mathf.Sin(Mathf.Min(1f, v * 2.2f) * Mathf.Pi * 0.5f)) + 0.003f * u * u);
                    }
                b.Grid(g, flap, inside: (i, j) => new Vector3(0, -0.03f, 0.05f), doubleSided: true);
                var rim = new List<Vector3>();
                for (int j = 0; j < 9; j++) rim.Add(g[4, j] + new Vector3(0, 0.005f, -0.0015f));
                b.Tube(rim, 0.0016f, c.Lightened(0.4f), 4, false);
                b.Ellipsoid(new Vector3(0, -0.032f, -0.042f), new Vector3(0.0075f, 0.0075f, 0.005f), Brass, 6, 10);
                foreach (float s in Sides) b.RoundBox(new Vector3(s * 0.02f, 0.014f, -0.008f), new Vector3(0.012f, 0.036f, 0.02f), 0.003f, c.Darkened(0.25f), 1);
            }
        }

        /// <summary>A thread that shows on `on`: the other colour if it is far enough from it, else gold or dark brown.</summary>
        static Color Accent(Color on, Color other)
        {
            static float Far(Color a, Color b) => Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B);
            if (Far(on, other) > 0.6f) return other;
            return on.Luminance > 0.55f ? Palette.Hex("#8a3f34") : Palette.Hex("#f0cf7a");
        }

        /// <summary>A frill along the body at height y from a0 to a1, w deep, n pleats.</summary>
        static void Frill(MeshBuilder b, TorsoShape t, float y, float a0, float a1, float w, Color c, int n)
        {
            int cols = n * 4;
            var g = new Vector3[4, cols + 1];
            for (int j = 0; j <= cols; j++)
            {
                float a = Mathf.Lerp(a0, a1, j / (float)cols), wave = Mathf.Cos(j * Mathf.Pi * 0.5f);
                for (int i = 0; i < 4; i++) { float u = i / 3f; g[i, j] = t.Point(y - w * u, a, 0.004f + u * 0.008f + 0.0055f * wave * u); }
            }
            b.Grid(g, c, inside: (i, j) => new Vector3(0, y, 0), doubleSided: true, colorAt: (i, j) => j % 4 == 2 ? c.Darkened(0.14f * i / 3f) : c, backColorAt: (i, j) => c.Darkened(0.2f));
        }

        /// <summary>A frill standing out along a strap over the shoulder s.</summary>
        static void StrapFrill(MeshBuilder b, TorsoShape t, float s, Color c)
        {
            (float Y, float A)[] way = { (0.33f, 0.44f), (0.375f, 0.56f), (0.402f, 0.98f), (0.402f, 1.88f), (0.36f, 2.32f), (0.24f, 2.55f) };
            const int per = 7;
            int cols = (way.Length - 1) * per;
            var g = new Vector3[3, cols + 1];
            for (int j = 0; j <= cols; j++)
            {
                int k = Math.Min(j / per, way.Length - 2); float u = (j - k * per) / (float)per;
                float y = Mathf.Lerp(way[k].Y, way[k + 1].Y, u), a = Mathf.Lerp(way[k].A, way[k + 1].A, u), size = Mathf.Sin(Mathf.Pi * Mathf.Clamp(j / (float)cols, 0.04f, 0.96f));
                var p = t.Point(y, s * a, 0.005f); var n = t.Normal(y, s * a);
                var o = (new Vector3(s, 0.25f, 0) + n * 0.6f).Normalized();
                for (int i = 0; i < 3; i++) g[i, j] = p + o * (0.036f * size * i / 2f) + Vector3.Up * (0.006f * i * Mathf.Cos(j * 1.6f) * size);
            }
            b.Grid(g, c, inside: (i, j) => g[0, j] + Vector3.Down * 0.1f, doubleSided: true, colorAt: (i, j) => c.Darkened(i == 0 ? 0.12f : 0.05f * (j % 2)), backColorAt: (i, j) => c.Darkened(0.18f));
        }

        /// <summary>A rosette (a flower of cloth, a brooch) on a surface.</summary>
        static void Rosette(MeshBuilder b, Transform3D at, float r, Color petal, Color heart)
        {
            using (b.PushXf(at))
            {
                for (int i = 0; i < 8; i++)
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, i * Mathf.Tau / 8f), Vector3.Zero)))
                        b.Ellipsoid(new Vector3(0, r * 0.62f, -r * 0.1f), new Vector3(r * 0.32f, r * 0.42f, r * 0.2f), i % 2 == 0 ? petal : petal.Darkened(0.08f), 5, 8);
                b.Ellipsoid(new Vector3(0, 0, -r * 0.22f), new Vector3(r * 0.45f, r * 0.45f, r * 0.3f), heart, 6, 10);
            }
        }

        /// <summary>A posy stitched on the body at (y, a): three flowers, their stalks and leaves.</summary>
        static void Posy(MeshBuilder b, TorsoShape t, float y, float a, float size, Color c1, Color c2, float off)
        {
            var foot = (y - size * 0.7f, a);
            for (int k = -1; k <= 1; k++)
            {
                float fy = y + size * (k == 0 ? 0.55f : 0.2f), fa = a + k * 0.16f;
                Stitches(b, t, foot.Item1, foot.a, fy, fa, 4, Palette.LeafDark, off);
                Stitched(b, t, fy, fa, size * 0.3f, 5, 0.6f, k == 0 ? c1 : c2, off + 0.001f);
                Stitched(b, t, fy, fa, size * 0.1f, 4, 0.8f, Palette.Gold, off + 0.003f);
                if (k != 0) Stitched(b, t, y - size * 0.2f, a + k * 0.09f, size * 0.2f, 2, 0.4f, Palette.Leaf, off);
            }
        }

        /// <summary>A scarf round the neck, knotted in front, its two ends hanging.</summary>
        static void Neckerchief(MeshBuilder b, TorsoShape t, Color c)
        {
            var knot = t.Point(0.405f, 0f, 0.02f);
            foreach (float s in Sides)
            {
                var side = new List<Vector3>(); var w = new List<float>(); var d = new List<float>();
                for (int i = 0; i <= 6; i++) { float u = i / 6f; side.Add(t.Point(Mathf.Lerp(0.434f, 0.408f, u), s * Mathf.Lerp(0.95f, 0.04f, u), 0.014f)); w.Add(0.011f); d.Add(0.007f); }
                b.Sweep(side, w, d, c, 7);
                var tip = knot + new Vector3(s * 0.03f, -0.062f, 0.004f);
                b.Sweep(new[] { knot, knot + new Vector3(s * 0.012f, -0.022f, -0.006f), knot + new Vector3(s * 0.024f, -0.045f, -0.003f), tip }, new[] { 0.009f, 0.016f, 0.018f, 0.003f }, new[] { 0.007f, 0.005f, 0.004f, 0.002f }, c.Darkened(0.06f), 7, new[] { Vector3.Forward });
            }
            b.Ellipsoid(knot, new Vector3(0.0155f, 0.013f, 0.012f), c.Lightened(0.05f), 7, 10);
        }

        /// <summary>An overskirt gathered up in swags over the skirt, piped along its edge, with a bow where it is held.</summary>
        static void Swags(MeshBuilder b, TorsoShape t, float top, float bottom, float flare, Color c, Color edge, Color bow)
        {
            const int n = 6, cols = 72, rows = 8;
            var g = new Vector3[rows + 1, cols];
            var under = t.LastSkirt;
            int R = under.GetLength(0) - 1, C = under.GetLength(1);
            for (int j = 0; j < cols; j++)
            {
                float u = j / (float)cols * n, dip = Mathf.Sin(Mathf.PosMod(u, 1f) * Mathf.Pi);
                float f = j / (float)cols * C; int j0 = (int)f % C, j1 = (j0 + 1) % C;
                float down = Mathf.Lerp(0.34f, 0.56f, Mathf.Pow(dip, 0.8f));
                for (int i = 0; i <= rows; i++)
                {
                    float v = i / (float)rows, r = v * down * R; int r0 = Math.Min((int)r, R - 1);
                    var p = under[r0, j0].Lerp(under[r0, j1], f - (int)f).Lerp(under[r0 + 1, j0].Lerp(under[r0 + 1, j1], f - (int)f), r - r0);
                    // gathered: creases that run from bow to bow
                    float puff = 0.004f + 0.014f * Mathf.Sin(v * Mathf.Pi * 0.85f) * (0.35f + 0.65f * dip) + 0.004f * Mathf.Sin(v * 17f + dip * 5f) * dip;
                    g[i, j] = p + new Vector3(p.X, 0, p.Z).Normalized() * (i == 0 ? 0.001f : puff);
                }
            }
            b.Grid(g, c, wrapU: true, inside: (i, j) => new Vector3(0, g[i, j].Y, 0), doubleSided: true, backColorAt: (i, j) => c.Darkened(0.35f),
                colorAt: (i, j) => Tone(c, 0.05f * Mathf.Sin(i / (float)rows * 17f + 5f * Mathf.Sin(Mathf.PosMod(j / (float)cols * n, 1f) * Mathf.Pi)) - 0.02f));
            var rim = new List<Vector3>();
            for (int j = 0; j <= cols; j++) rim.Add(g[rows, j % cols]);
            b.Tube(rim, 0.006f, edge, 6, false);
            for (int k = 0; k < n; k++)
            {
                var p = g[rows, k * cols / n]; var o = new Vector3(p.X, 0, p.Z).Normalized();
                using (b.PushXf(new Transform3D(Basis.LookingAt(o, Vector3.Up), p + o * 0.006f)))
                {
                    foreach (float s in Sides)
                    {
                        using (b.PushXf(new Transform3D(new Basis(Vector3.Back, s * 0.3f), new Vector3(s * 0.014f, 0.002f, -0.003f)))) b.Ellipsoid(Vector3.Zero, new Vector3(0.0145f, 0.0095f, 0.006f), bow, 6, 9);
                        b.Sweep(new[] { Vector3.Zero, new Vector3(s * 0.008f, -0.016f, -0.004f), new Vector3(s * 0.014f, -0.034f, -0.002f) }, new[] { 0.004f, 0.006f, 0.007f }, new[] { 0.002f, 0.002f, 0.002f }, bow.Darkened(0.05f), 6, new[] { Vector3.Forward });
                    }
                    b.Sphere(new Vector3(0, 0, -0.005f), 0.0065f, bow.Darkened(0.08f), 5, 8);
                }
            }
        }

        /// <summary>A pocket on the front of the skirt hung last, `at` of the way round to a side, `down` it.</summary>
        static void SkirtPocket(MeshBuilder b, TorsoShape t, float at, float down, Color c, Color thread)
        {
            var g = t.LastSkirt;
            int R = g.GetLength(0) - 1, C = g.GetLength(1) - 1;
            Vector3 On(float u, float v, float off)
            {
                float f = Mathf.Clamp((at * 0.62f + u * 0.2f) * 0.5f + 0.5f, 0f, 0.999f) * C, r = Mathf.Clamp(down + v * 0.17f, 0f, 0.999f) * R;
                int j = (int)f, i = (int)r;
                var p = g[i, j].Lerp(g[i, j + 1], f - j).Lerp(g[i + 1, j].Lerp(g[i + 1, j + 1], f - j), r - i);
                return p + new Vector3(p.X, 0, p.Z).Normalized() * off;
            }
            const int n = 8;
            var s = new Vector3[n + 1, n + 1];
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n; j++)
                {
                    float u = j / (float)n * 2f - 1f, v = i / (float)n * 2f - 1f, round = v > 0 ? 1f - 0.28f * v * v * v : 1f;
                    s[i, j] = On(u * round, v, 0.002f + 0.007f * Mathf.Pow(Mathf.Max(0f, (1f - Mathf.Pow(Mathf.Abs(u), 6f)) * (1f - Mathf.Pow(Mathf.Abs(v), 6f))), 0.5f));
                }
            b.Grid(s, c, inside: (i, j) => new Vector3(0, s[i, j].Y, 0));
            var hem = new List<Vector3>(); var edge = new List<Vector3>();
            for (int j = 0; j <= n; j++) { float u = j / (float)n * 2f - 1f; hem.Add(On(u, -1f, 0.0065f)); edge.Add(On(u * 0.94f, -0.72f, 0.0105f)); }
            b.Tube(hem, 0.0042f, c.Darkened(0.06f), 6); b.Tube(edge, 0.0016f, thread, 4, false);
        }

        // ------------------------------------------------------------------ hats

        /// <summary>A trim along the edge of a hat built as a shell: a cord, and a row of stitches above it.</summary>
        static void ShellTrim(MeshBuilder b, Shell s, Color cord, Color thread, float r = 0.007f, float up = 0.9f)
        {
            if (!Rich) return;
            const int n = 72;
            var edge = new List<Vector3>();
            for (int i = 0; i <= n; i++) { var (p, nn) = s.On(Mathf.Tau * i / n, 0.985f); edge.Add(p + nn * r * 0.3f); }
            b.Tube(edge, r, cord, 6, false);
            for (int i = 0; i < 40; i++)
            {
                var (p0, n0) = s.On(Mathf.Tau * i / 40f, up); var (p1, n1) = s.On(Mathf.Tau * (i + 0.55f) / 40f, up);
                b.Tube(new[] { p0 + n0 * 0.001f, p1 + n1 * 0.001f }, 0.0024f, thread, 4, false);
            }
        }

        /// <summary>A motif on a shell at azimuth phi, t of the way to its edge.</summary>
        static void OnShell(MeshBuilder b, Shell s, float phi, float t, float size, int points, float inner, Color c, float lift = 0.002f)
        {
            var (p, n) = s.On(phi, t);
            var r = Vector3.Up.Cross(n);
            r = r.LengthSquared() > 1e-6f ? r.Normalized() : Vector3.Right;
            Star(b, p + n * lift, n, n.Cross(r), r, size, size * inner, points, c);
        }

        /// <summary>A feather from p: its quill along the curve, the vane in barbs with a few gaps, darker toward its tip.</summary>
        static void Feather(MeshBuilder b, Vector3 p, Vector3 p1, Vector3 p2, Vector3 p3, float w, Vector3 flat, Color c, Color tip)
        {
            const int n = 22;
            var pts = MeshBuilder.Bezier(p, p1, p2, p3, n);
            b.Tube(pts, 0.0032f, c.Lightened(0.55f), 5);
            for (int i = 2; i < n; i++)
            {
                float t = i / (float)n, wide = w * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Clamp(t * 0.94f + 0.05f, 0f, 1f)), 0.6f);
                var way = (pts[Math.Min(n, i + 1)] - pts[i - 1]).Normalized();
                var side = way.Cross(flat).Normalized();
                var col = c.Lerp(tip, Mathf.Clamp((t - 0.55f) / 0.35f, 0f, 1f));
                foreach (float s in Sides)
                {
                    if (Hash(i, s > 0 ? 5 : 6) > 0.9f) continue;
                    var root = pts[i]; var end = root + side * s * wide + way * wide * 0.75f;
                    var o = way * (0.62f * pts[i].DistanceTo(pts[i - 1]));
                    var cc = Tone(col, (Hash(i, s > 0 ? 7 : 8) - 0.5f) * 0.14f);
                    b.Quad(root - o, root + o * 1.4f, end + o, end - o * 0.8f, cc, flat); b.Quad(root - o, root + o * 1.4f, end + o, end - o * 0.8f, cc.Darkened(0.1f), -flat);
                }
            }
        }

        // ------------------------------------------------------------------ sleeves, hands and boots

        /// <summary>A sleeve or a trouser leg along -y from `from` to `to`, in soft creases: deep near `crease` (the joint), a little
        /// wider where the cloth lies on itself.</summary>
        static void Cloth(MeshBuilder b, float from, float to, float r0, float r1, Color c, float crease, int seed, float depth = 0.0045f, int seg = 16)
        {
            const int n = 12;
            var prof = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++) { float t = i / (float)n; prof.Add(new Vector2(Mathf.Lerp(r0, r1, t), Mathf.Lerp(from, to, t))); }
            float len = Mathf.Abs(to - from);
            float Fold(float ang, float t)
            {
                float y = Mathf.Lerp(from, to, t), near = Mathf.Exp(-Mathf.Pow((y - crease) / 0.05f, 2f)) + 0.25f;
                return near * Mathf.Sin(t * len * 190f + Mathf.Sin(ang + seed) * 1.6f) * Mathf.Min(1f, Mathf.Min(t, 1f - t) * 8f);
            }
            b.Lathe(Vector3.Zero, prof, c, seg, ripple: (ang, t) => 1f + Fold(ang, t) * depth / r0, colorAt: (i, j) => Tone(c, 0.05f * Fold(Mathf.Tau * j / seg, i / (float)n) - 0.01f));
        }

        /// <summary>A hand with a soft palm, four fingers a little bent and a thumb pointing forward.</summary>
        static void Fingers(MeshBuilder b, Color c, int side)
        {
            b.SuperEllipsoid(new Vector3(0, -0.034f, -0.002f), new Vector3(0.027f, 0.04f, 0.043f), 2.6f, 2.4f, c, 9, 14);
            float[] len = { 0.040f, 0.047f, 0.045f, 0.035f }, rad = { 0.0118f, 0.0124f, 0.012f, 0.0108f };
            for (int k = 0; k < 4; k++)
            {
                var p0 = new Vector3(side * 0.003f, -0.052f, -0.0315f + k * 0.0205f);
                var p1 = p0 + new Vector3(-side * 0.002f, -len[k] * 0.45f, -0.001f); var p2 = p1 + new Vector3(-side * 0.011f, -len[k] * 0.45f, 0f);
                float r = rad[k];
                b.Sweep(new[] { p0, p1, p2 }, new[] { r, r, r * 0.86f }, new[] { r, r, r * 0.86f }, c, 8);
            }
            var r0 = new Vector3(-side * 0.008f, -0.018f, -0.026f); var r1 = r0 + new Vector3(-side * 0.008f, -0.013f, -0.022f); var r2 = r1 + new Vector3(-side * 0.004f, -0.024f, -0.008f);
            b.Sweep(new[] { r0, r1, r2 }, new[] { 0.0155f, 0.0145f, 0.0115f }, new[] { 0.015f, 0.014f, 0.0115f }, c, 8);
        }

        /// <summary>A bow of thin cord at p, lying on a surface that looks up (over the instep, on a shoe).</summary>
        static void LaceBow(MeshBuilder b, Vector3 p, Color c, float k = 1f)
        {
            foreach (float s in Sides)
            {
                Vector3 Q(float x, float y, float z) => p + new Vector3(s * x, y, z) * k;
                b.Tube(new[] { p, Q(0.018f, 0.007f, -0.009f), Q(0.031f, -0.002f, 0.001f), Q(0.017f, 0.004f, 0.008f), p }, 0.0032f * k, c, 5, false);
                b.Tube(new[] { p, Q(0.016f, -0.003f, -0.016f), Q(0.025f, -0.016f, -0.027f) }, 0.003f * k, c, 5);
            }
            b.Sphere(p, 0.005f * k, c, 5, 8);
        }

        /// <summary>A stitched welt round a sole: a row of thread just over its edge.</summary>
        static void Welt(MeshBuilder b, float hw, float heel, float toe, float y, Color c)
        {
            const int n = 30;
            for (int i = 0; i < n; i++)
            {
                if (i % 2 == 1) continue;
                b.Tube(new[] { P(i), P(i + 0.55f), P(i + 1.1f) }, 0.0016f, c, 4, false);
            }
            Vector3 P(float i)
            {
                float a = Mathf.Tau * i / n, z = Mathf.Lerp(heel, toe, 0.5f - 0.5f * Mathf.Cos(a)), t = (z - heel) / (toe - heel);
                float e0 = Mathf.Clamp(t / 0.16f, 0f, 1f), e1 = Mathf.Clamp((1f - t) / 0.3f, 0f, 1f), k = Mathf.Sqrt(1f - (1f - e0) * (1f - e0)) * Mathf.Sqrt(1f - (1f - e1) * (1f - e1));
                return new Vector3((Mathf.Sin(a) >= 0 ? 1f : -1f) * hw * k, y, z);
            }
        }
    }
}
