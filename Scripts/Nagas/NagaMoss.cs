// What the sea has done to Tidecoil (sketched in tools/blender_sketch/nagahold.py: weathered, overgrow): its stone is darker
// and greener the deeper it lies, with a band of weed at the waterline (Weather), and moss and algae grow over all of it
// (Grow): cushions on what faces up, the thickest along its rims, and ragged tongues of weed hanging from the rims down the
// faces under them; none over what is lit or in the ground, less of it out of the water, an anemone that glows here and
// there. It works on the triangles a MeshBuilder has built, whatever they are, and is pure arithmetic (any thread: the
// materials are handed in).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Nagas
{
    public static class NagaMoss
    {
        // the moss: lit tops, the body of it, in shade, far down; the weed; the algae's film on the stone; the anemones' glow
        static readonly Color Light = Palette.Hex("#a3c452"), Moss = Palette.Hex("#739f40"), Dark = Palette.Hex("#4d7533"), Black = Palette.Hex("#36603a"), Dry = Palette.Hex("#4f6a2f");
        static readonly Color Weed = Palette.Hex("#3f6c4c"), Film = Palette.Hex("#56717c"), Glim = Palette.Hex("#8ff0ff");

        static float H(int a, int b) => Faceted.H(a, b);
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

        /// <summary>A smooth value noise, 0..1, on a lattice of cell metres.</summary>
        static float Noise(float x, float y, int seed, float cell)
        {
            float fx = x / cell, fy = y / cell;
            int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
            float tx = Smooth(0f, 1f, fx - ix), ty = Smooth(0f, 1f, fy - iy);
            float At(int i, int j) => H(unchecked(i * 7919 + j * 104729) & 0x7FFFFFFF, seed);
            return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), tx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), tx), ty);
        }

        /// <summary>The stone with the sea on it. up: the height over the sea of the shape's own y 0; but: the material that
        /// keeps its colours (what glows). (A colour's alpha says what it is made of: it stays.)</summary>
        public static void Weather(MeshBuilder b, Material but, float up = 0f, Material but2 = null) => b.Recolour((p, n, c) =>
        {
            float h = up + p.Y, made = c.A;
            // (a coat of moss on what faces up, in patches as large as a room: the cushions stand on it)
            float coat = Smooth(0.3f, 0.75f, n.Y) * Smooth(0.36f, 0.62f, 0.7f * Noise(p.X + 0.4f * p.Y, p.Z - 0.4f * p.Y, 77, 4.6f) + 0.3f * Noise(p.X, p.Z, 78, 1.3f));
            // (and algae in runs down what is steep)
            float run = Smooth(0.55f, 0.1f, Mathf.Abs(n.Y)) * Smooth(0.5f, 0.78f, 0.75f * Noise(p.X * 1.3f + p.Z * 1.1f, p.Y * 0.14f, 79, 1.5f) + 0.25f * Noise(p.X - p.Z, p.Y, 80, 2.4f));
            c = c.Lerp(Dark.Lerp(Dry, Smooth(-1f, 3f, h)), Mathf.Max(0.8f * coat, 0.62f * run));
            c = c.Lerp(c.Darkened(0.35f).Lerp(Film, 0.35f), 0.75f * Smooth(0f, -32f, h));
            c = c.Lerp(Weed, 0.55f * Smooth(-2.2f, -0.8f, h) * Smooth(1.4f, 0.2f, h));
            return new Color(c.R, c.G, c.B, made);
        }, but, but2);

        /// <summary>How it grows on a part: how thick (1: over most of it), at most one cushion to a cell of so many metres (so it
        /// costs what the surface is large, not how finely it is made), Walked: a few patches only, on what one walks on; Size: of the cushions and the weed (1: Tidecoil's).</summary>
        public readonly record struct Growth(float Thick, float Cell = 1.6f, bool Walked = false, float Size = 1f);

        /// <summary>The moss over what src built, in a builder of its own; under: is this point in the ground?; up: the height over
        /// the sea of the shape's own y 0.</summary>
        public static MeshBuilder Grow(MeshBuilder src, Material stone, Material glow, int seed, Growth how, bool plain, Func<Vector3, bool> under, float up = 0f)
        {
            var dst = new MeshBuilder(stone);
            float thick = how.Thick * (plain ? 0.75f : 1f), cell = how.Cell * (plain ? 1.5f : 1f), size = (plain ? 1.3f : 1f) * how.Size;
            int detail = plain ? -1 : 0;

            // the faces, and which of them meet at an edge (their corners told apart to two centimetres)
            var P = new List<Vector3>();
            var N = new List<Vector3>();
            var area = new List<float>();
            var lit = new Dictionary<(int, int, int), List<(Vector3 Lo, Vector3 Hi)>>();
            foreach (var (mat, a, b, c, o) in src.Triangles())
            {
                float l = o.Length();
                if (mat == glow)
                {
                    Vector3 lo = a.Min(b).Min(c), hi = a.Max(b).Max(c), slack = Vector3.One * 0.6f;
                    Vector3I i0 = Cell(lo - slack, 2f), i1 = Cell(hi + slack, 2f);
                    for (int x = i0.X; x <= i1.X; x++)
                        for (int y = i0.Y; y <= i1.Y; y++)
                            for (int z = i0.Z; z <= i1.Z; z++)
                            {
                                if (!lit.TryGetValue((x, y, z), out var into)) lit[(x, y, z)] = into = new();
                                into.Add((lo, hi));
                            }
                    continue;
                }
                if (l < 2e-4f) continue;
                P.Add(a); P.Add(b); P.Add(c); N.Add(o / l); area.Add(l * 0.5f);
            }
            var edges = new Dictionary<(long, long), int>(P.Count);
            var next = new int[P.Count];
            (long, long) Edge(int e) { int f = e / 3 * 3; long a = Key(P[e]), b = Key(P[f + (e + 1) % 3]); return a < b ? (a, b) : (b, a); }
            for (int e = 0; e < P.Count; e++)
            {
                var key = Edge(e);
                next[e] = edges.TryGetValue(key, out int first) ? first : -1;
                edges[key] = e;
            }
            Vector3 Mid(int f) => (P[f * 3] + P[f * 3 + 1] + P[f * 3 + 2]) / 3f;

            bool ByLit(Vector3 p, float r)
            {
                var c = Cell(p, 2f);
                if (!lit.TryGetValue((c.X, c.Y, c.Z), out var near)) return false;
                foreach (var (lo, hi) in near)
                    if (p.X > lo.X - r && p.X < hi.X + r && p.Y > lo.Y - r && p.Y < hi.Y + r && p.Z > lo.Z - r && p.Z < hi.Z + r) return true;
                return false;
            }
            // (how much of it grows at a height: a good deal less out of the water)
            static float Wet(float h) => 1f - 0.5f * Smooth(-0.5f, 5f, h);
            Color Colour(float h, int k, bool top)
            {
                var c = top ? Light.Lerp(Moss, H(seed, k + 1)) : Moss.Lerp(Dark, H(seed, k + 2));
                if (H(seed, k + 3) < 0.16f) c = Weed;
                c = c.Lerp(Dry, 0.62f * Smooth(-1f, 3f, h));
                return c.Lerp(Black, 0.5f * Smooth(-8f, -36f, h));
            }
            var taken = new HashSet<Vector3I>();
            var hung = new HashSet<Vector3I>();
            int k = 0;
            void Cushion(Vector3 p, Vector3 n, float r)
            {
                k++;
                r *= size;
                var c = Cell(p, cell);
                if (taken.Contains(c) || H(seed, k) > Wet(up + p.Y) || ByLit(p, r * 0.7f) || under(p)) return;
                taken.Add(c);
                var axis = Vector3.Up.Cross(n);
                using (dst.PushXf(new Transform3D(axis.LengthSquared() > 1e-10f ? new Basis(axis.Normalized(), Mathf.Acos(Mathf.Clamp(n.Y, -1f, 1f))) : Basis.Identity, p)))
                    dst.Lump(new Vector3(0f, r * 0.04f, 0f), new Vector3(r * 1.2f, r * 0.42f, r), Colour(up + p.Y, k, true), seed + k, detail, 0.25f, shade: 0.14f, buried: q => q.Y < 0f);
                if (H(seed, k + 7) >= 0.02f || up + p.Y > -3f) return;
                dst.Use(glow);
                dst.Lump(p + n * r * 0.55f, new Vector3(0.14f, 0.14f, 0.14f), glow == stone ? SeaLife.SeaMat.Lit(Glim) : Glim, k, 0, 0.1f, shade: 0f);
                dst.Use(stone);
            }
            // a ragged tongue of weed down a face from its rim at p: e along the rim, o off the face
            void Curtain(Vector3 p, Vector3 e, Vector3 o, float w, float fall)
            {
                k++;
                var c = Cell(p, cell * 0.72f);
                if (hung.Contains(c) || H(seed, k + 5) > Wet(up + p.Y) || under(p)) return;
                int rows = fall > 1.4f ? 3 : 2, n = 0;
                var L = new Vector3[4]; var M = new Vector3[4]; var R = new Vector3[4]; var col = new Color[4];
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows, ww = w * (1f - 0.75f * Mathf.Pow(t, 1.5f)) * (0.85f + 0.3f * H(seed, k * 5 + i + 60)), bulge = 0.06f + 0.2f * w * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, 0.25f + t * 0.7f));
                    var q = p - new Vector3(0f, fall * t, 0f) + e * ((H(seed, k * 5 + i) - 0.5f) * 0.35f * t);
                    if (ByLit(q, ww)) break;
                    L[n] = q - e * ww + o * 0.03f; M[n] = q + o * bulge; R[n] = q + e * ww + o * 0.03f; col[n] = Colour(up + q.Y, k + i, i == 0); n++;
                }
                if (n < 2) return;
                hung.Add(c);
                for (int i = 0; i + 1 < n; i++)
                {
                    var cc = col[i].Lerp(col[i + 1], 0.5f);
                    Out(L[i], M[i], M[i + 1], cc, o - e * 0.4f); Out(L[i], M[i + 1], L[i + 1], cc, o - e * 0.4f);
                    Out(M[i], R[i], R[i + 1], cc.Darkened(0.12f), o + e * 0.4f); Out(M[i], R[i + 1], M[i + 1], cc.Darkened(0.12f), o + e * 0.4f);
                }
                var tip = M[n - 1] - new Vector3(0f, 0.5f * w, 0f) - o * 0.05f;
                Out(L[n - 1], M[n - 1], tip, col[n - 1], o); Out(M[n - 1], R[n - 1], tip, col[n - 1].Darkened(0.12f), o);
            }
            void Out(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3 way)
            {
                var n = (b - a).Cross(c - a);
                if (n.LengthSquared() < 1e-12f) return;
                n = n.Normalized();
                dst.Triangle(a, b, c, col, n.Dot(way) < 0f ? -n : n);
            }

            for (int f = 0; f < N.Count; f++)
            {
                var n = N[f];
                if (n.Y < 0.42f || area[f] < 0.08f) continue;
                // (no cushion much larger than what it lies on: a horn's tip, a spine)
                float most = 1.05f * Mathf.Sqrt(area[f]) + 0.08f;
                var mid = Mid(f);
                for (int j = 0; j < 3; j++)
                {
                    Vector3 a = P[f * 3 + j], b = P[f * 3 + (j + 1) % 3], m = (a + b) * 0.5f;
                    float len = (b - a).Length();
                    if (len < 0.12f || Mathf.Abs(b.Y - a.Y) > 0.8f * len) continue;
                    // (its rim: where the face does not go on; a wall under it for a curtain to hang down)
                    bool on = false, wall = false; float hang = 0f;
                    for (int e = edges[Edge(f * 3 + j)]; e >= 0 && !on; e = next[e])
                    {
                        int g = e / 3;
                        if (g == f) continue;
                        if (Mathf.Abs(N[g].Dot(n)) > 0.8f) on = true;
                        else if (Mathf.Abs(N[g].Y) < 0.6f && Mid(g).Y < m.Y - 0.05f) { wall = true; hang = Mathf.Max(hang, 3f * (m.Y - Mid(g).Y)); }
                    }
                    if (on) continue;
                    var o = m - mid; o.Y = 0f;
                    if (o.LengthSquared() < 1e-12f) continue;
                    o = o.Normalized();
                    var along = (b - a) / len;
                    // (paving that ends level with the ground has no rim to speak of)
                    bool flush = under(m + o * 0.8f - Vector3.Up * 0.3f);
                    int cnt = Math.Max(1, Mathf.RoundToInt(len / 1.1f));
                    for (int q = 0; q < cnt; q++)
                    {
                        var p = a + (b - a) * ((q + 0.2f + 0.6f * H(seed + f, j * 7 + q)) / cnt);
                        float th = Noise(p.X + p.Z * 0.7f, p.Y + p.Z * 0.3f, seed + 21, 3.4f);
                        if (th < (how.Walked ? 0.7f : flush ? 0.66f : 0.62f - 0.3f * thick)) continue;
                        float r = Mathf.Min(most, (0.42f + 0.56f * H(seed, f * 3 + q)) * (0.8f + 0.5f * th));
                        Cushion(p - o * r * 0.3f, n, r);
                        if (wall && !how.Walked && Noise(p.X - p.Z, p.Y * 0.2f, seed + 22, 1.9f) > 0.62f - 0.27f * thick)
                            Curtain(p, along, o, Mathf.Min(most * 0.8f, (0.4f + 0.42f * H(seed, f + q)) * size), how.Size * Mathf.Min(0.6f + 1.6f * hang, 0.7f + 3.6f * Mathf.Pow(Noise(p.X + p.Z, p.Y * 0.2f, seed + 23, 1.5f), 1.5f)));
                    }
                }
                // patches on what lies flat
                if (area[f] < 0.3f) continue;
                float many = area[f] * (how.Walked ? 0.03f : 0.22f) * thick;
                for (int q = 0, c = (int)many + (H(seed, f) < many - (int)many ? 1 : 0); q < c; q++)
                {
                    float r1 = H(seed + f, 2 * q + 1), r2 = H(seed + f, 2 * q + 2);
                    if (r1 + r2 > 1f) { r1 = 1f - r1; r2 = 1f - r2; }
                    var p = P[f * 3] + (P[f * 3 + 1] - P[f * 3]) * r1 + (P[f * 3 + 2] - P[f * 3]) * r2;
                    if (Noise(p.X, p.Z, seed + 24, 3.2f) > (how.Walked ? 0.62f : 0.45f)) Cushion(p, n, 0.45f + 0.5f * H(seed, f + q * 3));
                }
            }
            return dst;
        }

        static Vector3I Cell(Vector3 p, float c) => new(Mathf.FloorToInt(p.X / c), Mathf.FloorToInt(p.Y / c), Mathf.FloorToInt(p.Z / c));
        static long Key(Vector3 p) => ((long)(Mathf.RoundToInt(p.X * 50f) & 0x1FFFFF) << 42) | ((long)(Mathf.RoundToInt(p.Y * 50f) & 0x1FFFFF) << 21) | (long)(Mathf.RoundToInt(p.Z * 50f) & 0x1FFFFF);
    }
}
