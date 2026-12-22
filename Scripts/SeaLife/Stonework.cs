// Ruined stonework: a wall as one grid of rubble, its points knocked about, cells missing where it is broken off or where
// an opening is; the grid's points round an opening are pulled onto its outline, so a pointed window is a pointed
// window. One wall is one closed skin (no hidden faces), bent any way the caller likes (a straight wall, a ring).
// Sketched in tools/blender_sketch/searuins.py (wall, arch, frame, glass).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.SeaLife
{
    public static class Stonework
    {
        static Color C(string h) => Palette.Hex(h);
        static float H(int a, int b) => Faceted.H(a, b);
        public static readonly Color Stone = C("#9fb0ac"), Moss = C("#6fa07e"), Trim = C("#c9d2c8"), Lead = C("#38444f");
        static readonly Color[] Panes = { C("#3fa9e0"), C("#f2c14e"), C("#e0604a"), C("#5fc48a"), C("#8a62c8"), C("#7fdcea") };
        public static Color Pane(int i) => SeaMat.Lit(Panes[((i % 6) + 6) % 6]);

        /// <summary>A point of a wall: x along it, y up, s from its outside (-1) to its inside (+1).</summary>
        public delegate Vector3 Map(float x, float y, float s);

        public static Color Shade(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A quad that faces `to`.</summary>
        public static void Quad(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c, Vector3 to)
        {
            Tri(b, p0, p1, p2, c, to);
            Tri(b, p0, p2, p3, c, to);
        }

        public static void Tri(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color c, Vector3 to)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-10f) return;
            n = n.Normalized();
            b.Triangle(p0, p1, p2, c, n.Dot(to) < 0f ? -n : n);
        }

        /// <summary>A block with its corners knocked about by j.</summary>
        public static void Block(MeshBuilder b, Vector3 c, Vector3 s, Color col, int seed = 0, float j = 0f)
        {
            var q = new Vector3[8];
            for (int i = 0; i < 8; i++)
                q[i] = c + new Vector3(((i & 1) - 0.5f) * s.X + (H(seed, i) - 0.5f) * 2f * j, ((i >> 1 & 1) - 0.5f) * s.Y + (H(seed, i + 8) - 0.5f) * 2f * j, ((i >> 2 & 1) - 0.5f) * s.Z + (H(seed, i + 16) - 0.5f) * 2f * j);
            int k = 0;
            foreach (var (a, e, f, g) in new[] { (0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5) })
                Quad(b, q[a], q[e], q[f], q[g], Shade(col, (H(seed, 30 + k++) - 0.5f) * 0.1f), (q[a] + q[e] + q[f] + q[g]) / 4f - c);
        }

        // ---------------------------------------------------------------- openings

        /// <summary>A pointed opening's outline, from its left foot over the top to its right foot.</summary>
        public static Vector2[] Arch(float cx, float sill, float w, float spring, float top, int n = 5)
        {
            float h = w / 2f;
            var l = new List<Vector2> { new(cx - h, sill), new(cx - h, (sill + spring) / 2f), new(cx - h, spring) };
            for (int k = 1; k <= n; k++)
            {
                float a = k / (float)n * Mathf.Pi / 3f;
                l.Add(new(cx + h - w * Mathf.Cos(a), spring + (top - spring) * Mathf.Sin(a) / Mathf.Sin(Mathf.Pi / 3f)));
            }
            for (int i = l.Count - 2; i >= 0; i--) l.Add(new(2f * cx - l[i].X, l[i].Y));
            return l.ToArray();
        }

        public static Vector2[] Ring(float cx, float cy, float r, int n, Func<int, float> wobble = null)
        {
            var o = new Vector2[n];
            for (int k = 0; k < n; k++) { float a = Mathf.Tau * k / n, q = r * (wobble?.Invoke(k) ?? 1f); o[k] = new(cx + q * Mathf.Cos(a), cy + q * Mathf.Sin(a)); }
            return o;
        }

        static bool Inside(Vector2[] o, float x, float y)
        {
            bool r = false;
            for (int i = 0; i < o.Length; i++)
            {
                var a = o[i]; var b = o[(i + 1) % o.Length];
                if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) r = !r;
            }
            return r;
        }

        /// <summary>The point of the outline nearest to (x, y); its two feet pull from a little further, so they stay corners.</summary>
        static Vector2 Snap(Vector2[] o, Vector2 p, float feet)
        {
            foreach (var f in new[] { o[0], o[^1] }) if ((f - p).Length() < feet) return f;
            var best = p; float bd = float.MaxValue;
            for (int i = 0; i < o.Length; i++)
            {
                var a = o[i]; var d = o[(i + 1) % o.Length] - a;
                var q = a + d * Mathf.Clamp((p - a).Dot(d) / Mathf.Max(1e-9f, d.LengthSquared()), 0f, 1f);
                float l = (q - p).LengthSquared();
                if (l < bd) { bd = l; best = q; }
            }
            return best;
        }

        // ---------------------------------------------------------------- the wall

        /// <summary>A rubble wall, `length` long (a ring when closed), from y0 up to its broken top at top(x), no higher than y1.</summary>
        public static void Wall(MeshBuilder b, Map map, float length, float y0, float y1, Func<float, float> top, IReadOnlyList<Vector2[]> opens, int seed,
            float cu = 0.75f, float cv = 0.55f, bool closed = false, Color? colour = null)
        {
            var col = colour ?? Stone;
            int nu = Math.Max(1, Mathf.RoundToInt(length / cu)), nv = Math.Max(1, Mathf.RoundToInt((y1 - y0) / cv));
            float du = length / nu, dv = (y1 - y0) / nv;
            var cell = new bool[nu, nv]; var hole = new int[nu, nv];
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float x = (i + 0.5f) * du, y = y0 + (j + 0.5f) * dv;
                    hole[i, j] = -1;
                    for (int o = 0; o < opens.Count; o++) if (Inside(opens[o], x, y)) { hole[i, j] = o; break; }
                    cell[i, j] = hole[i, j] < 0 && y < top(x);
                }
            int W(int i) => closed ? ((i % nu) + nu) % nu : i;
            bool There(int i, int j) { i = W(i); return i >= 0 && i < nu && j >= 0 && j < nv && cell[i, j]; }
            int HoleAt(int i, int j) { i = W(i); return i >= 0 && i < nu && j >= 0 && j < nv ? hole[i, j] : -1; }
            var pts = new Vector3[nu + 1, nv + 1, 2];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float x = i * du, y = y0 + j * dv;
                    int open = Math.Max(Math.Max(HoleAt(i - 1, j - 1), HoleAt(i, j - 1)), Math.Max(HoleAt(i - 1, j), HoleAt(i, j)));
                    bool wall = There(i - 1, j - 1) || There(i, j - 1) || There(i - 1, j) || There(i, j);
                    int ii = W(i);
                    if (open >= 0 && wall) { var q = Snap(opens[open], new(x, y), 0.6f * Mathf.Sqrt(du * du + dv * dv)); x = q.X; y = q.Y; }
                    else
                    {
                        if (closed || (i > 0 && i < nu)) x += (H(seed, ii * 57 + j) - 0.5f) * du * 0.35f;
                        y += (H(seed + 1, ii * 57 + j) - 0.5f) * dv * 0.3f;
                    }
                    Vector3 o0 = map(x, y, -1f), i0 = map(x, y, 1f), outward = (o0 - i0).Normalized();
                    pts[i, j, 0] = o0 + outward * (H(seed + 2, ii * 57 + j) - 0.5f) * 0.12f;
                    pts[i, j, 1] = i0 - outward * (H(seed + 4, ii * 57 + j) - 0.5f) * 0.12f;
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    if (!cell[i, j]) continue;
                    var c = SeaMat.Masonry(Shade(col, (H(seed + 5, i * 57 + j) - 0.5f) * 0.12f));
                    if (!There(i, j + 1) || H(seed + 6, i * 57 + j) > 0.86f) c = SeaMat.Masonry(c.Lerp(Moss, 0.45f));
                    Vector3 P(int k, int l, int s) => pts[k, l, s];
                    var mid = (P(i, j, 0) + P(i + 1, j + 1, 0) + P(i, j, 1) + P(i + 1, j + 1, 1)) / 4f;
                    var outw = P(i, j, 0) - P(i, j, 1);
                    Quad(b, P(i, j, 0), P(i + 1, j, 0), P(i + 1, j + 1, 0), P(i, j + 1, 0), c, outw);
                    Quad(b, P(i, j, 1), P(i + 1, j, 1), P(i + 1, j + 1, 1), P(i, j + 1, 1), c.Darkened(0.05f), -outw);
                    void Side(int ni, int nj, int a0, int a1, int e0, int e1, Color sc)
                    {
                        if (nj < 0 || There(ni, nj)) return;
                        Quad(b, P(a0, a1, 0), P(e0, e1, 0), P(e0, e1, 1), P(a0, a1, 1), sc, (P(a0, a1, 0) + P(e0, e1, 1)) / 2f - mid);
                    }
                    Side(i - 1, j, i, j, i, j + 1, c.Darkened(0.1f));
                    Side(i + 1, j, i + 1, j, i + 1, j + 1, c.Darkened(0.1f));
                    Side(i, j + 1, i, j + 1, i + 1, j + 1, SeaMat.Masonry(c.Lerp(Moss, 0.5f)));
                    Side(i, j - 1, i, j, i + 1, j, c.Darkened(0.15f));
                }
        }

        /// <summary>A broken-off top: round `at`, up and down by amp.</summary>
        public static Func<float, float> Jag(int seed, float at, float amp, float step = 1.4f) => x =>
        {
            float u = x / step; int i = Mathf.FloorToInt(u); float t = u - i;
            return at + amp * (H(seed, i) * (1f - t) + H(seed, i + 1) * t - 0.5f) * 2f;
        };

        /// <summary>The dressed stones round an opening (with a sill, or standing on the floor).</summary>
        public static void Frame(MeshBuilder b, Vector2[] o, Map map, float r = 0.13f, bool sill = true)
        {
            var p = o.Select(q => map(q.X, q.Y, -1f)).ToList();
            if (sill) p.Add(p[0]);
            b.Limb(p, p.Select(_ => r).ToArray(), Trim, 4, 0.1f, 900, Trim, Trim, null, 0f);
        }

        /// <summary>Stained glass in a pointed opening: panes in their leads, glowing a little, seen from both sides.</summary>
        public static void Glass(MeshBuilder b, Vector2[] o, Map map, int seed, int rows = 7)
        {
            float lo = o.Min(p => p.Y), hi = o.Max(p => p.Y), cx = o.Average(p => p.X);
            float Half(float y)
            {
                float w = 0f;
                for (int i = 0; i < o.Length; i++)
                {
                    var a = o[i]; var e = o[(i + 1) % o.Length];
                    if ((a.Y > y) != (e.Y > y)) w = Mathf.Max(w, Mathf.Abs((e.X - a.X) * (y - a.Y) / (e.Y - a.Y) + a.X - cx));
                }
                return w;
            }
            Vector3 to = map(cx, lo, -1f) - map(cx, lo, 1f);
            for (int j = 0; j < rows; j++)
            {
                float a = Mathf.Lerp(lo, hi, j / (float)rows), e = Mathf.Lerp(lo, hi, (j + 1f) / rows), ha = Half(a + 1e-3f), he = j < rows - 1 ? Half(e - 1e-3f) : 0f;
                for (int k = 0; k < 3; k++)
                {
                    float u0 = -1f + 2f * k / 3f, u1 = -1f + 2f * (k + 1) / 3f;
                    // (the outer panes of a row alike, a ladder of colours up the middle)
                    var c = k == 1 ? Pane(j + seed) : Pane((int)(H(seed, j * 3) * 5.99f));
                    Both(b, map(cx + ha * u0, a, 0f), map(cx + ha * u1, a, 0f), map(cx + he * u1, e, 0f), map(cx + he * u0, e, 0f), c, to);
                }
                if (j > 0) b.Limb(map(cx - ha, a, 0f), map(cx + ha, a, 0f), 0.03f, 0.03f, Lead, 4, 0.2f, 901);
            }
            foreach (float u in new[] { -1f / 3f, 1f / 3f })
            {
                float m = Mathf.Lerp(lo, hi, 0.6f);
                b.Limb(new[] { map(cx + Half(lo + 1e-3f) * u, lo, 0f), map(cx + Half(m) * u, m, 0f), map(cx, hi, 0f) }, new[] { 0.03f, 0.03f, 0.03f }, Lead, 4, 0.2f, 902);
            }
        }

        /// <summary>A pane, seen from both sides.</summary>
        public static void Both(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c, Vector3 to)
        {
            var d = to.Normalized() * 0.008f;
            Quad(b, p0 + d, p1 + d, p2 + d, p3 + d, c, to);
            Quad(b, p0 - d, p1 - d, p2 - d, p3 - d, c, -to);
        }
    }
}
