// A hand with a pencil, for the journal: strokes that wobble a little, coloured-pencil hatching, and handwriting (a
// font of single pen strokes, so it can be written on letter by letter). Everything drawn through a Pencil uses up its
// lead, in the order it is drawn, and each point knows how much was used before it: Shaders/pencil.gdshader shows a drawing as far as
// a given lead goes. Raising that over time is the whole animation: the page scribbles itself in the way a hand would.
// The wobble comes from the stroke's own seed and the distance along it, so a drawing is the same every time it is drawn.
// All strokes of a drawing go to the renderer as one mesh (Flush), and a drawing is made once, never every frame: to the renderer each
// polyline drawn in a frame is a new mesh, and some graphics drivers take a quarter of a millisecond for each of its buffers (a slip
// of the journal was 650 of them a frame, and the game went at 6 frames a second while it hung there).
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Journal
{
    public sealed class Pencil
    {
        readonly CanvasItem ci;
        /// <summary>Pixels per unit of line width and wobble (the book's size on the screen).</summary>
        public float Scale = 1f;
        /// <summary>How much line was drawn since Begin (pixels of stroke).</summary>
        public float Used { get; private set; }

        public Pencil(CanvasItem ci) { this.ci = ci; }

        public void Begin() { Used = 0f; trail.Clear(); }

        // ---------------------------------------------------------------- what is drawn, as one mesh

        readonly List<Vector2> verts = new(), leads = new();
        readonly List<Color> colors = new();
        readonly List<int> index = new();
        /// <summary>Where the pencil's point is when so much lead is used.</summary>
        readonly List<(float Lead, Vector2 At)> trail = new();

        /// <summary>Hands over all that was drawn since the last time (in the item's _Draw, when it is done).</summary>
        public void Flush() => Take().Hand(ci);

        /// <summary>All that was drawn since the last time. So a drawing can be made with a pencil on no paper, off the main thread.</summary>
        public Drawn Take()
        {
            var d = new Drawn(index.ToArray(), verts.ToArray(), colors.ToArray(), leads.ToArray());
            verts.Clear(); leads.Clear(); colors.Clear(); index.Clear();
            return d;
        }

        public sealed record Drawn(int[] Index, Vector2[] At, Color[] Colors, Vector2[] Leads)
        {
            /// <summary>On to the item (in its _Draw).</summary>
            public void Hand(CanvasItem ci) { if (Index.Length > 0) RenderingServer.CanvasItemAddTriangleArray(ci.GetCanvasItem(), Index, At, Colors, Leads); }
        }

        /// <summary>Where the pencil's point is when it has used so much of what was drawn since Begin.</summary>
        public Vector2 PointAt(float lead)
        {
            if (trail.Count == 0) return Vector2.Zero;
            int lo = 0, hi = trail.Count - 1;
            while (lo < hi) { int m = (lo + hi) / 2; if (trail[m].Lead < lead) lo = m + 1; else hi = m; }
            if (lo == 0) return trail[0].At;
            var (a, from) = trail[lo - 1]; var (b, to) = trail[lo];
            return b - a < 1e-3f ? to : from.Lerp(to, Mathf.Clamp((lead - a) / (b - a), 0f, 1f));
        }

        /// <summary>Over how much of it a line fades out at either edge (pixels, half of it outside), as Godot's antialiased lines do.</summary>
        const float Feather = 1.25f;

        void Vertex(Vector2 p, Color c, float lead) { verts.Add(p); colors.Add(c); leads.Add(new Vector2(lead, 0f)); }

        /// <summary>Four points across the line: faded out, its two edges, faded out.</summary>
        void Across(Vector2 at, Vector2 side, float half, float k, Color edge, Color none, float lead)
        {
            float core = Mathf.Max(0f, half - Feather * 0.5f), rim = half + Feather * 0.5f;
            Vertex(at - side * rim * k, none, lead);
            Vertex(at - side * core * k, edge, lead);
            Vertex(at + side * core * k, edge, lead);
            Vertex(at + side * rim * k, none, lead);
        }

        /// <summary>The line in buf, its lead in lens.</summary>
        void Ribbon(Color c, float width, float start)
        {
            var none = new Color(c, 0f);
            float half = width * 0.5f;
            int first = verts.Count, rows = 0;
            Vector2 before = default;
            int n = buf.Count;
            for (int i = 0; i < n; i++)
            {
                var after = i + 1 < n ? (buf[i + 1] - buf[i]).Normalized() : before;
                if (after == Vector2.Zero) after = before;
                if (after == Vector2.Zero) continue;
                if (rows == 0) before = after;
                // (at a corner the edges meet halfway; where it turns right back they do not reach out)
                var along = before + after;
                along = along.LengthSquared() < 0.2f ? after : along.Normalized();
                var side = new Vector2(-along.Y, along.X);
                float k = 1f / Mathf.Max(0.6f, Mathf.Abs(along.Dot(after)));
                float lead = start + lens[i];
                if (rows == 0) { Across(buf[i] - after * Feather, side, half, 1f, none, none, lead); rows++; }
                Across(buf[i], side, half, k, c, none, lead); rows++;
                if (i == n - 1) { Across(buf[i] + after * Feather, side, half, 1f, none, none, lead); rows++; }
                before = after;
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int q = 0; q < 3; q++)
                {
                    int a = first + r * 4 + q;
                    index.Add(a); index.Add(a + 1); index.Add(a + 4);
                    index.Add(a + 1); index.Add(a + 5); index.Add(a + 4);
                }
        }

        // ---------------------------------------------------------------- strokes

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA6Bu;
                h ^= h >> 15; h *= 0xC2B2AE35u; h ^= h >> 13;
                return (h & 0xffffff) / 16777215f;
            }
        }

        /// <summary>Smooth noise -1..1 along a stroke.</summary>
        static float Noise(int seed, float x)
        {
            int i = (int)MathF.Floor(x);
            float f = x - i; f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(seed, i), Hash(seed, i + 1), f) * 2f - 1f;
        }

        public static float Length(IReadOnlyList<Vector2> p)
        {
            float l = 0f;
            for (int i = 1; i < p.Count; i++) l += p[i].DistanceTo(p[i - 1]);
            return l;
        }

        readonly List<Vector2> buf = new();
        readonly List<float> lens = new();

        /// <summary>One stroke of the pencil along a path (pixels), wobbling a little.</summary>
        public void Stroke(IReadOnlyList<Vector2> pts, Color c, float width, float wobble = 1f, int seed = 0)
        {
            if (pts.Count < 2) return;
            float start = Used;
            Used += Length(pts);
            float step = Math.Max(2.5f, 4f * Scale), amp = 0.7f * Scale * wobble, at = 0f;
            buf.Clear(); lens.Clear();
            void Put(Vector2 p, float s)
            {
                p += new Vector2(Noise(seed, s * 0.07f), Noise(seed + 977, s * 0.07f)) * amp;
                buf.Add(p); lens.Add(s);
                trail.Add((start + s, p));
            }
            Put(pts[0], 0f);
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = pts[i].DistanceTo(pts[i - 1]);
                if (seg < 1e-4f) continue;
                int n = Math.Max(1, (int)MathF.Ceiling(seg / step));
                for (int k = 1; k <= n; k++) Put(pts[i - 1].Lerp(pts[i], k / (float)n), at + seg * k / n);
                at += seg;
            }
            if (buf.Count > 1) Ribbon(c, Math.Max(1f, width * Scale), start);
        }

        public void Line(Vector2 a, Vector2 b, Color c, float width, float wobble = 1f, int seed = 0) => Stroke(new[] { a, b }, c, width, wobble, seed);

        /// <summary>A dot: the pencil pressed down.</summary>
        public void Dot(Vector2 p, float r, Color c)
        {
            float start = Used;
            Used += r * 2f;
            trail.Add((start, p));
            int n = Math.Clamp((int)(r * 5f), 10, 40), mid = verts.Count;
            Vertex(p, c, start);
            for (int i = 0; i < n; i++) Vertex(p + Vector2.FromAngle(Mathf.Tau * i / n) * r, c, start);
            for (int i = 0; i < n; i++) { index.Add(mid); index.Add(mid + 1 + i); index.Add(mid + 1 + (i + 1) % n); }
        }

        // ---------------------------------------------------------------- shapes (paths in pixels)

        /// <summary>A curve through points (Catmull-Rom).</summary>
        public static List<Vector2> Curve(IReadOnlyList<Vector2> p, int per = 6, bool closed = false)
        {
            var o = new List<Vector2>();
            int m = p.Count;
            if (m < 3) { o.AddRange(p); return o; }
            int segs = closed ? m : m - 1;
            Vector2 At(int i) => closed ? p[((i % m) + m) % m] : p[Math.Clamp(i, 0, m - 1)];
            for (int i = 0; i < segs; i++)
            {
                Vector2 p0 = At(i - 1), p1 = At(i), p2 = At(i + 1), p3 = At(i + 2);
                for (int k = 0; k < per; k++)
                {
                    float t = k / (float)per;
                    o.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                }
            }
            o.Add(closed ? p[0] : p[m - 1]);
            return o;
        }

        /// <summary>An ellipse or a part of one (angles in radians, 0 to the right, turning toward +y: down on the page).</summary>
        public static List<Vector2> Ellipse(Vector2 c, float rx, float ry, float a0 = 0f, float a1 = Mathf.Tau, int n = 0)
        {
            if (n <= 0) n = Math.Max(8, (int)(MathF.Abs(a1 - a0) / Mathf.Tau * 26f));
            var o = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n);
                o.Add(c + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry));
            }
            return o;
        }

        // ---------------------------------------------------------------- coloured pencil

        readonly List<float> cuts = new();

        /// <summary>Fills a shape the way a coloured pencil does: back and forth across it (angle in radians), a line every
        /// `spacing` pixels, not quite even and not quite to the edge.</summary>
        public void Hatch(IReadOnlyList<Vector2> poly, Color c, float spacing, float angle, float width, int seed = 0)
        {
            if (poly.Count < 3) return;
            var d = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var n = new Vector2(-d.Y, d.X);
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in poly) { float v = p.Dot(n); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            spacing = Math.Max(1.5f, spacing * Scale);
            int row = 0;
            for (float o = lo + spacing * 0.5f; o < hi; o += spacing * (0.85f + 0.3f * Hash(seed, row)), row++)
            {
                cuts.Clear();
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                    float va = a.Dot(n) - o, vb = b.Dot(n) - o;
                    if ((va < 0f) == (vb < 0f)) continue;
                    float t = va / (va - vb);
                    cuts.Add(a.Lerp(b, t).Dot(d));
                }
                cuts.Sort();
                for (int k = 0; k + 1 < cuts.Count; k += 2)
                {
                    float t0 = cuts[k], t1 = cuts[k + 1];
                    if (t1 - t0 < 1.5f) continue;
                    // (short of the edge here, over it there)
                    t0 += (Hash(seed + 31, row * 7 + k) - 0.35f) * 2.2f * Scale; t1 -= (Hash(seed + 57, row * 7 + k) - 0.35f) * 2.2f * Scale;
                    Vector2 a = n * o + d * t0, b = n * o + d * t1;
                    if (row % 2 == 1) (a, b) = (b, a);
                    Stroke(new[] { a, b }, c, width, 0.8f, seed + row * 13 + k);
                }
            }
        }

        // ---------------------------------------------------------------- handwriting

        sealed class Glyph { public float W; public Vector2[][] Strokes; public bool[] Smooth; }

        /// <summary>(a thread its own: a slip is drawn off the main thread while the book may be open)</summary>
        [System.ThreadStatic] static Dictionary<char, Glyph> font;

        // A glyph: its width, then its strokes ("~" before one: a curve through the points). Units: the baseline is y = 0,
        // small letters are 5 high, capitals and tall letters 9, tails reach down to -3.
        static readonly (char C, float W, string S)[] Glyphs =
        {
            ('a', 5f, "~4,3.8 3,5 1.6,4.8 0.6,3 0.9,1 2,0 3.2,0.6 4,2;4,5 4,0"),
            ('b', 5f, "1,9 1,0;~1,3.5 2.2,5 3.6,4.6 4.3,2.6 3.6,0.6 2.2,0 1,1.2"),
            ('c', 4.5f, "~4,4 3,5 1.6,4.8 0.6,3 0.9,1 2,0 3.2,0.2 4,1"),
            ('d', 5f, "~4,3.8 3,5 1.6,4.8 0.6,3 0.9,1 2,0 3.2,0.6 4,2;4,9 4,0"),
            ('e', 4.6f, "~0.7,2.6 2.2,2.7 3.8,3 3.6,4.4 2.4,5 1.2,4.5 0.6,2.8 1,1 2.2,0 3.4,0.3 4,1.2"),
            ('f', 3.4f, "~3.2,8.4 2.5,9 1.7,8.4 1.5,7 1.5,0;0.4,5 2.8,5"),
            ('g', 5f, "~4,3.8 3,5 1.6,4.8 0.6,3 0.9,1 2,0 3.2,0.6 4,2;~4,5 4,-1.5 3.2,-2.8 2,-3 0.9,-2.4"),
            ('h', 5f, "1,9 1,0;~1,3.2 2.2,4.8 3.4,4.8 4,3.5 4,0"),
            ('i', 2.2f, "1.1,5 1.1,0;1.1,7 1.15,7.35"),
            ('j', 2.6f, "~1.6,5 1.6,-1.6 1,-2.8 0,-2.8;1.6,7 1.65,7.35"),
            ('k', 4.5f, "1,9 1,0;3.8,5 1,2.2;2,3 4,0"),
            ('l', 2.2f, "~1.1,9 1.1,1.2 1.4,0.3 2,0"),
            ('m', 7f, "1,5 1,0;~1,3.4 2,4.9 3,4.6 3.5,3.2 3.5,0;~3.5,3.4 4.5,4.9 5.5,4.6 6,3.2 6,0"),
            ('n', 5f, "1,5 1,0;~1,3.2 2.2,4.8 3.4,4.8 4,3.5 4,0"),
            ('o', 5f, "~2.5,5 1.2,4.4 0.6,2.5 1.2,0.6 2.5,0 3.8,0.6 4.4,2.5 3.8,4.4 2.5,5"),
            ('p', 5f, "1,5 1,-3;~1,3.5 2.2,5 3.6,4.6 4.3,2.6 3.6,0.6 2.2,0 1,1.2"),
            ('q', 5f, "~4,3.8 3,5 1.6,4.8 0.6,3 0.9,1 2,0 3.2,0.6 4,2;4,5 4,-3"),
            ('r', 3.8f, "1,5 1,0;~1,3 1.8,4.5 2.8,5 3.6,4.6"),
            ('s', 4.1f, "~3.5,4.2 2.6,5 1.4,4.8 0.8,3.8 1.6,2.8 2.8,2.2 3.4,1.2 2.6,0.1 1.4,0 0.5,0.8"),
            ('t', 3.4f, "~1.5,8 1.5,1 2,0.2 3,0.1;0.3,5 2.9,5"),
            ('u', 5f, "~1,5 1,1.5 1.6,0.3 2.8,0.1 4,1.6;4,5 4,0"),
            ('v', 4.5f, "0.5,5 2.2,0 4,5"),
            ('w', 6.5f, "0.5,5 1.8,0 3.2,4 4.6,0 6,5"),
            ('x', 4.5f, "0.6,5 4,0;4,5 0.6,0"),
            ('y', 4.5f, "0.6,5 2.4,0.4;~4.2,5 2.4,0.4 1.4,-2.2 0.4,-3"),
            ('z', 4.5f, "0.6,5 4,5 0.6,0 4,0"),
            ('A', 6f, "0.4,0 3,9 5.6,0;1.4,3.2 4.6,3.2"),
            ('B', 5.5f, "1,9 1,0;~1,9 3.4,8.8 4.4,7 3.4,5 1,4.8;~1,4.8 3.8,4.6 5,2.6 3.8,0.2 1,0"),
            ('C', 6f, "~5.2,7.4 4,8.8 2.6,9 1.2,7.8 0.6,4.6 1.2,1.4 2.8,0 4.2,0.3 5.4,1.8"),
            ('D', 6f, "1,9 1,0;~1,9 3.4,8.6 5.2,6 5.2,3 3.4,0.4 1,0"),
            ('E', 5f, "4.6,9 1,9 1,0 4.6,0;1,4.7 3.8,4.7"),
            ('F', 5f, "4.6,9 1,9 1,0;1,4.7 3.6,4.7"),
            ('G', 6.2f, "~5.2,7.4 4,8.8 2.6,9 1.2,7.8 0.6,4.6 1.2,1.4 2.8,0 4.4,0.4 5.4,2 5.4,4;5.4,4 3.4,4"),
            ('H', 6f, "1,9 1,0;5,9 5,0;1,4.6 5,4.6"),
            ('I', 2.2f, "1.1,9 1.1,0"),
            ('J', 4.5f, "~3.6,9 3.6,2 2.8,0.3 1.6,0 0.5,1"),
            ('K', 5.5f, "1,9 1,0;4.8,9 1,4;2.2,5.4 5,0"),
            ('L', 4.8f, "1,9 1,0 4.4,0"),
            ('M', 7.4f, "1,0 1,9 3.7,3 6.4,9 6.4,0"),
            ('N', 6.2f, "1,0 1,9 5.2,0 5.2,9"),
            ('O', 6.6f, "~3.3,9 1.6,8 0.7,4.5 1.6,1 3.3,0 5,1 5.9,4.5 5,8 3.3,9"),
            ('P', 5.4f, "1,9 1,0;~1,9 3.6,8.8 4.8,6.8 3.6,4.6 1,4.4"),
            ('Q', 6.6f, "~3.3,9 1.6,8 0.7,4.5 1.6,1 3.3,0 5,1 5.9,4.5 5,8 3.3,9;4,2 6,-0.6"),
            ('R', 5.6f, "1,9 1,0;~1,9 3.6,8.8 4.8,6.8 3.6,4.6 1,4.4;2.6,4.4 5,0"),
            ('S', 5.2f, "~4.6,7.6 3.4,9 1.8,8.8 0.8,7 1.8,5.2 3.6,4.2 4.6,2.4 3.6,0.3 1.8,0 0.5,1.4"),
            ('T', 5.4f, "0.3,9 5.1,9;2.7,9 2.7,0"),
            ('U', 6f, "~1,9 1,2.6 1.8,0.6 3,0 4.2,0.6 5,2.6 5,9"),
            ('V', 5.8f, "0.4,9 2.9,0 5.4,9"),
            ('W', 8f, "0.4,9 2.2,0 4,6.5 5.8,0 7.6,9"),
            ('X', 5.6f, "0.6,9 5,0;5,9 0.6,0"),
            ('Y', 5.4f, "0.4,9 2.7,4.6 5,9;2.7,4.6 2.7,0"),
            ('Z', 5.6f, "0.6,9 5,9 0.6,0 5,0"),
            ('0', 5.4f, "~2.7,9 1.4,8 0.8,4.5 1.4,1 2.7,0 4,1 4.6,4.5 4,8 2.7,9"),
            ('1', 3.8f, "0.8,7 2.2,9 2.2,0"),
            ('2', 5.2f, "~0.8,7 1.8,8.8 3.4,8.8 4.2,7 3.2,4.6 0.8,0;0.8,0 4.6,0"),
            ('3', 5.2f, "~0.8,7.8 2.2,9 3.8,8.2 3.8,6 2.2,4.8;~2.2,4.8 4,4 4.4,2 3.2,0.2 1.6,0 0.6,1.2"),
            ('4', 5.4f, "3.6,0 3.6,9 0.5,3 4.8,3"),
            ('5', 5.2f, "4.2,9 1.2,9 1,5.2;~1,5.2 2.6,5.8 4.2,4.6 4.4,2.4 3.2,0.3 1.8,0 0.6,1"),
            ('6', 5.2f, "~4,8.6 2.8,9 1.4,7.4 0.8,4 1.2,1.2 2.6,0 4,0.8 4.4,2.8 3.6,4.6 2.4,5 1,4"),
            ('7', 5f, "0.6,9 4.6,9 2,0"),
            ('8', 5.2f, "~2.6,4.8 1.2,6 1.2,8 2.6,9 4,8 4,6 2.6,4.8 0.9,3.2 0.9,1.2 2.6,0 4.3,1.2 4.3,3.2 2.6,4.8"),
            ('9', 5.2f, "~4.2,5.6 3,4.4 1.6,4.6 0.8,6.4 1.4,8.4 2.8,9 4,8 4.4,5 3.8,1.6 2.6,0 1.2,0.6"),
            (' ', 3f, ""),
            ('.', 2.2f, "1,0 1.05,0.4"),
            (',', 2.2f, "1.2,0.5 0.7,-1.3"),
            ('!', 2.6f, "1.3,9 1.3,2.6;1.3,0 1.35,0.4"),
            ('?', 4.8f, "~0.8,7.2 1.8,8.9 3.2,8.8 3.9,7.2 2.4,5 2.3,2.8;2.3,0 2.35,0.4"),
            ('\'', 1.8f, "1,9 0.8,7"),
            ('"', 3f, "1,9 0.8,7;2.2,9 2,7"),
            ('\u201c', 3.2f, "~1.3,7 0.9,7.8 1.3,9;~2.6,7 2.2,7.8 2.6,9"),   // the quotes opening and closing
            ('\u201d', 3.2f, "~0.8,9 1.2,8.2 0.8,7;~2.1,9 2.5,8.2 2.1,7"),
            ('-', 3.8f, "0.6,3.4 3.2,3.4"),
            (':', 2.2f, "1.1,4.2 1.15,4.6;1.1,0.2 1.15,0.6"),
            ('/', 4f, "0.4,-0.5 3.6,9.5"),
            ('(', 3f, "~2.4,9.6 1,7 0.8,3 2.4,-1"),
            (')', 3f, "~0.6,9.6 2,7 2.2,3 0.6,-1"),
            ('+', 4.2f, "0.6,3.6 3.6,3.6;2.1,5.2 2.1,2"),
            ('\u00d7', 4.2f, "0.8,5 3.4,1.6;3.4,5 0.8,1.6"),   // the times sign
        };

        static Dictionary<char, Glyph> Font()
        {
            if (font != null) return font;
            var f = new Dictionary<char, Glyph>();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var (ch, w, s) in Glyphs)
            {
                var strokes = new List<Vector2[]>(); var smooth = new List<bool>();
                foreach (var part in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    bool sm = part.StartsWith('~');
                    var pts = new List<Vector2>();
                    foreach (var xy in (sm ? part[1..] : part).Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var c = xy.Split(',');
                        pts.Add(new Vector2(float.Parse(c[0], inv), float.Parse(c[1], inv)));
                    }
                    strokes.Add(sm ? Curve(pts, 5).ToArray() : pts.ToArray());
                    smooth.Add(sm);
                }
                f[ch] = new Glyph { W = w, Strokes = strokes.ToArray(), Smooth = smooth.ToArray() };
            }
            return font = f;
        }

        const float Gap = 0.9f;   // between letters

        static Glyph Of(char ch)
        {
            var f = Font();
            if (f.TryGetValue(ch, out var g)) return g;
            if (Accented(ch) is { } acc) return f[ch] = acc;
            return f[' '];
        }

        // Letters with a mark over them (Dutch and its neighbours: ë, é, è, ê, ï, ó, ü...): the plain letter and the mark,
        // over a small letter at 6 to 7.5, over a capital at 10 to 11.5; an i or j loses its dot.
        static readonly string Plain = "aaaaeeeeiiiioooouuuucnAAAAEEEEIIIIOOOOUUUUCN";
        static readonly string Marked = "\u00e1\u00e0\u00e2\u00e4\u00e9\u00e8\u00ea\u00eb\u00ed\u00ec\u00ee\u00ef\u00f3\u00f2\u00f4\u00f6\u00fa\u00f9\u00fb\u00fc\u00e7\u00f1"
            + "\u00c1\u00c0\u00c2\u00c4\u00c9\u00c8\u00ca\u00cb\u00cd\u00cc\u00ce\u00cf\u00d3\u00d2\u00d4\u00d6\u00da\u00d9\u00db\u00dc\u00c7\u00d1";

        static Glyph Accented(char ch)
        {
            int i = Marked.IndexOf(ch);
            if (i < 0) return null;
            char b = Plain[i];
            var g = Font()[b];
            int kind = (b == 'c' || b == 'C') ? 4 : (b == 'n' || b == 'N') ? 5 : i % 22 % 4;   // acute, grave, circumflex, diaeresis
            var strokes = new List<Vector2[]>(); var smooth = new List<bool>();
            for (int k = 0; k < g.Strokes.Length; k++)
            {
                // the dot of an i: the short stroke high up
                if (b == 'i' && g.Strokes[k].Length == 2 && g.Strokes[k][0].Y > 6.5f) continue;
                strokes.Add(g.Strokes[k]); smooth.Add(g.Smooth[k]);
            }
            bool cap = char.IsUpper(b);
            float y0 = cap ? 10f : 6.2f, y1 = y0 + 1.5f, mid = g.W * 0.5f;
            switch (kind)
            {
                case 0: strokes.Add(new[] { new Vector2(mid - 0.5f, y0), new Vector2(mid + 0.7f, y1) }); break;
                case 1: strokes.Add(new[] { new Vector2(mid - 0.7f, y1), new Vector2(mid + 0.5f, y0) }); break;
                case 2: strokes.Add(new[] { new Vector2(mid - 1f, y0), new Vector2(mid, y1), new Vector2(mid + 1f, y0) }); break;
                case 3:
                    strokes.Add(new[] { new Vector2(mid - 0.9f, y0 + 0.6f), new Vector2(mid - 0.85f, y0 + 0.95f) });
                    strokes.Add(new[] { new Vector2(mid + 0.9f, y0 + 0.6f), new Vector2(mid + 0.95f, y0 + 0.95f) });
                    break;
                case 4: strokes.Add(new[] { new Vector2(mid, 0f), new Vector2(mid + 0.3f, -1.2f), new Vector2(mid - 0.5f, -1.8f) }); break;
                default: strokes.Add(new[] { new Vector2(mid - 1.2f, y0 + 0.2f), new Vector2(mid - 0.4f, y1), new Vector2(mid + 0.4f, y0), new Vector2(mid + 1.2f, y1 - 0.2f) }); break;
            }
            while (smooth.Count < strokes.Count) smooth.Add(false);
            return new Glyph { W = g.W, Strokes = strokes.ToArray(), Smooth = smooth.ToArray() };
        }

        /// <summary>How wide a line of handwriting is (size: the height of a capital, pixels).</summary>
        public static float Measure(string s, float size)
        {
            float w = 0f;
            foreach (char ch in s) w += Of(ch).W + Gap;
            return w * size / 9f;
        }

        /// <summary>Breaks a text into lines no wider than max.</summary>
        public static List<string> Wrap(string s, float size, float max)
        {
            var lines = new List<string>();
            string cur = "";
            foreach (var word in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string tryLine = cur.Length == 0 ? word : cur + " " + word;
                if (cur.Length > 0 && Measure(tryLine, size) > max) { lines.Add(cur); cur = word; }
                else cur = tryLine;
            }
            if (cur.Length > 0) lines.Add(cur);
            return lines;
        }

        /// <summary>Writes a line by hand from a point on its baseline; returns how wide it came out. No two letters are
        /// quite alike: each sits a little off the line, leans a little differently.</summary>
        public float Text(string s, Vector2 at, float size, Color c, float width = 1.6f, int seed = 0, float slant = 0.14f)
        {
            float u = size / 9f, x = 0f;
            var pts = new List<Vector2>();
            for (int i = 0; i < s.Length; i++)
            {
                var g = Of(s[i]);
                int ls = seed * 131 + i * 17 + s[i];
                float dy = (Hash(ls, 1) - 0.5f) * 0.5f, sc = 1f + (Hash(ls, 2) - 0.5f) * 0.08f, sl = slant + (Hash(ls, 3) - 0.5f) * 0.07f;
                for (int k = 0; k < g.Strokes.Length; k++)
                {
                    pts.Clear();
                    foreach (var p in g.Strokes[k])
                        pts.Add(at + new Vector2((x + (p.X + sl * p.Y) * sc) * u, -(p.Y * sc + dy) * u));
                    // (a dot: a short stroke would be eaten by the wobble)
                    if (pts.Count == 2 && pts[0].DistanceTo(pts[1]) < 0.6f * u) Dot(pts[0], Math.Max(0.9f, width * Scale * 0.75f), c);
                    else Stroke(pts, c, width, 0.45f, ls + k * 7);
                }
                x += g.W + Gap;
            }
            return x * u;
        }

        /// <summary>Handwriting centred on a point of its baseline.</summary>
        public float TextCentred(string s, Vector2 at, float size, Color c, float width = 1.6f, int seed = 0) =>
            Text(s, at - new Vector2(Measure(s, size) * 0.5f, 0f), size, c, width, seed);
    }
}
