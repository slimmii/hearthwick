// What the sea has done to what lies in it (the sunken places; sketched in tools/blender_sketch/nagahold.py: weathered,
// overgrow): stone darker and greener the deeper it lies, with a band of weed at the waterline (Weather), and moss and algae
// grow over all of it (Grow): cushions on what faces up, the thickest along its rims, and ragged tongues of weed hanging from
// the rims down the faces under them; none over what is lit or in the ground, less of it out of the water, an anemone that
// glows here and there. On the marble of Pearlspire (tools/blender_sketch/nereids.py: the garden) it is as thick but softer
// (Soft): the cushions clumps of downy domes, the weed over the rims in locks with round ends, and now and
// then a coral in its colours or an anemone opened like a flower, a pearl at its heart. It works on the triangles a
// MeshBuilder has built, whatever they are, and is pure arithmetic (any thread: the materials are handed in).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.SeaLife
{
    public static class SeaMoss
    {
        // the moss: lit tops, the body of it, in shade, far down; the weed; the algae's film on the stone; the anemones' glow
        static readonly Color Light = Palette.Hex("#a3c452"), Moss = Palette.Hex("#739f40"), Dark = Palette.Hex("#4d7533"), Black = Palette.Hex("#36603a"), Dry = Palette.Hex("#4f6a2f");
        static readonly Color Weed = Palette.Hex("#3f6c4c"), Film = Palette.Hex("#56717c"), Glim = Palette.Hex("#8ff0ff");
        static readonly Color[] Soft = { Palette.Hex("#93ad58"), Palette.Hex("#6c8e48"), Palette.Hex("#4c6d3c"), Palette.Hex("#355a48"), Palette.Hex("#5f7440") };
        // (a soft one's corals, a pearl at an anemone's heart)
        static readonly Color[] Corals = { Palette.Hex("#ee8a8a"), Palette.Hex("#f4a66a"), Palette.Hex("#b996dc"), Palette.Hex("#f2d27a"), Palette.Hex("#e77a9a"), Palette.Hex("#7ec8c0") };
        static readonly Color Bead = Palette.Hex("#f6f0f2");

        static float H(int a, int b) => Faceted.H(a, b);
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

        static float Noise(float x, float y, int seed, float cell) => Crust.Noise(x, y, seed, cell);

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
        /// costs what the surface is large, not how finely it is made), Walked: a few patches only, on what one walks on; Size: of the cushions and the weed (1: a wreck's);
        /// Soft: round and downy, with a coral now and then.</summary>
        public readonly record struct Growth(float Thick, float Cell = 1.6f, bool Walked = false, float Size = 1f, bool Soft = false);

        /// <summary>The moss over what src built, in a builder of its own; under: is this point in the ground?; up: the height over
        /// the sea of the shape's own y 0.</summary>
        public static MeshBuilder Grow(MeshBuilder src, Material stone, Material glow, int seed, Growth how, bool plain, Func<Vector3, bool> under, float up = 0f)
        {
            var dst = new MeshBuilder(stone);
            float thick = how.Thick * (plain ? 0.75f : 1f), cell = how.Cell * (plain ? 1.5f : 1f), size = (plain ? 1.3f : 1f) * how.Size;
            Color light = Light, moss = Moss, dark = Dark, black = Black, dry = Dry, weed = Weed;
            // (on marble a quieter green: it is not to outshine it)
            if (how.Soft) (light, moss, dark, black, dry) = (Soft[0], Soft[1], Soft[2], Soft[3], Soft[4]);
            int detail = plain ? -1 : 0;

            var crust = new Crust(src, glow);
            List<Vector3> P = crust.P, N = crust.N;
            var area = crust.Area;
            // (how much of it grows at a height: a good deal less out of the water)
            static float Wet(float h) => 1f - 0.5f * Smooth(-0.5f, 5f, h);
            Color Colour(float h, int k, bool top)
            {
                var c = top ? light.Lerp(moss, H(seed, k + 1)) : moss.Lerp(dark, H(seed, k + 2));
                if (H(seed, k + 3) < 0.16f) c = weed;
                c = c.Lerp(dry, 0.62f * Smooth(-1f, 3f, h));
                return c.Lerp(black, 0.5f * Smooth(-8f, -36f, h));
            }
            var taken = new HashSet<Vector3I>();
            var hung = new HashSet<Vector3I>();
            int k = 0;
            void Cushion(Vector3 p, Vector3 n, float r)
            {
                k++;
                r *= size;
                var c = Crust.Cell(p, cell);
                if (taken.Contains(c) || H(seed, k) > Wet(up + p.Y) || crust.ByLit(p, r * 0.7f) || under(p)) return;
                taken.Add(c);
                var axis = Vector3.Up.Cross(n);
                using (dst.PushXf(new Transform3D(axis.LengthSquared() > 1e-10f ? new Basis(axis.Normalized(), Mathf.Acos(Mathf.Clamp(n.Y, -1f, 1f))) : Basis.Identity, p)))
                {
                    var lc = new Vector3(0f, r * 0.04f, 0f);
                    if (!how.Soft) dst.Lump(lc, new Vector3(r * 1.2f, r * 0.42f, r), Colour(up + p.Y, k, true), seed + k, detail, 0.25f, shade: 0.14f, buried: q => q.Y < 0f);
                    else if (H(seed + 3, k) < 0.1f)
                    {
                        var cc = Corals[(int)(H(seed + 1, k) * Corals.Length) % Corals.Length];
                        if (H(seed + 2, k) < 0.45f) dst.Petals(lc + new Vector3(0f, r * 0.18f, 0f), r * 0.8f, 7, cc, Bead, 0.5f, H(seed + 4, k) * Mathf.Tau);
                        else dst.Lump(lc, new Vector3(r * 0.7f, r * 0.6f, r * 0.66f), cc, seed + k, detail, 0.3f, shade: 0.14f, buried: q => q.Y < 0f);
                    }
                    else
                    {
                        // (a clump of them, the smaller ones leaning on the largest)
                        Color top = Colour(up + p.Y, k, true), low = Colour(up + p.Y, k, false);
                        Dome(Vector3.Zero, r * 0.72f, top, low, k);
                        float turn = H(seed + 6, k) * Mathf.Tau;
                        for (int j = 0, n1 = plain ? 1 : 2 + (int)(H(seed + 5, k) * 2.5f); j < n1; j++)
                        {
                            float a = turn + j * 2.1f + H(seed + 7, k + j), d = r * (0.62f + 0.22f * H(seed + 8, k * 3 + j));
                            Dome(new Vector3(Mathf.Cos(a) * d, -0.03f, Mathf.Sin(a) * d), r * (0.3f + 0.26f * H(seed + 18, k * 3 + j)), top.Lerp(low, 0.5f * H(seed + 19, k * 3 + j)), low, k * 5 + 31 + j);
                        }
                    }
                }
                if (H(seed, k + 7) >= 0.02f || up + p.Y > -3f) return;
                dst.Use(glow);
                dst.Lump(p + n * r * 0.55f, new Vector3(0.14f, 0.14f, 0.14f), glow == stone ? SeaLife.SeaMat.Lit(Glim) : Glim, k, 0, 0.1f, shade: 0f);
                dst.Use(stone);
            }
            // a downy cushion: a low dome, a little uneven, darker toward its hem
            void Dome(Vector3 at, float r, Color top, Color low, int j)
            {
                int seg = plain ? 5 : 7;
                float tall = r * (0.62f + 0.24f * H(seed + 9, j)), turn = H(seed + 10, j) * Mathf.Tau;
                using var _ = dst.Of(Finish.Fur);
                int tip = dst.Vert(at + new Vector3(0f, tall, 0f), Vector3.Up, top, Vector2.Zero), first = tip + 1;
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < seg; i++)
                    {
                        float a = turn + i * Mathf.Tau / seg, rag = 0.9f + 0.2f * H(seed + 11 + ring, j * 9 + i), d = r * (ring == 0 ? 0.68f : 1.06f) * rag;
                        var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        dst.Vert(at + o * d + new Vector3(0f, ring == 0 ? tall * 0.72f : -0.06f, 0f), (o * (ring == 0 ? 0.55f : 1f) + Vector3.Up * (ring == 0 ? 0.85f : 0.45f)).Normalized(), ring == 0 ? top.Lerp(low, 0.35f) : low.Darkened(0.12f), new Vector2(o.X, o.Z) * d);
                    }
                for (int i = 0; i < seg; i++)
                {
                    int n = (i + 1) % seg;
                    dst.Tri(tip, first + i, first + n);
                    dst.Tri(first + i, first + seg + i, first + seg + n); dst.Tri(first + i, first + seg + n, first + n);
                }
            }
            // weed lying over a rim at p and hanging down the face: locks of it side by side, each round and with a round end, some longer
            void Drape(Vector3 p, Vector3 e, Vector3 o, float w, float fall)
            {
                k++;
                var c = Crust.Cell(p, cell * 0.72f);
                if (hung.Contains(c) || H(seed, k + 5) > Wet(up + p.Y) || under(p) || crust.ByLit(p - new Vector3(0f, fall * 0.5f, 0f), Mathf.Min(0.6f, w))) return;
                hung.Add(c);
                using var _ = dst.Of(Finish.Fur);
                int locks = plain ? Math.Max(2, Mathf.RoundToInt(w / 0.3f)) : Math.Max(3, Mathf.RoundToInt(w / 0.16f));
                float each = 2f * w / locks;
                for (int j = 0; j < locks; j++)
                {
                    float x = -w + each * (j + 0.5f + 0.3f * (H(seed + 12, k * 11 + j) - 0.5f)), u = x / w, half = each * (0.62f + 0.3f * H(seed + 13, k * 11 + j));
                    float len = fall * (0.35f + 0.65f * Mathf.Sqrt(Mathf.Max(0f, 1f - 0.8f * u * u))) * (0.5f + 0.6f * H(seed + 14, k * 11 + j)), lean = 0.12f * (H(seed + 15, k * 11 + j) - 0.5f) * len, off = 0.03f + 0.07f * H(seed + 16, k * 11 + j);
                    Color top = Colour(up + p.Y, k * 3 + j, true), low = Colour(up + p.Y - len, k * 3 + j, false).Darkened(0.14f);
                    // (over the rim, its shoulder, down, near its end)
                    int first = -1, rows = plain ? 2 : 3;
                    for (int i = 0; i <= rows; i++)
                    {
                        float t = i == 0 ? 0f : i == 1 ? 0.16f : i == rows ? 0.86f : 0.55f, ww = half * (i == rows ? 0.72f : i == 2 ? 1.08f : 1f);
                        var mid = p + e * (x + lean * t) + (i == 0 ? Vector3.Up * 0.05f - o * 0.14f : o * (off + 0.05f * Mathf.Sin(Mathf.Pi * t)) - Vector3.Up * (len * t));
                        var way = (o * (i == 0 ? 0.25f : 1f) + Vector3.Up * (i == 0 ? 1f : 0.35f - 0.5f * t)).Normalized();
                        var col = top.Lerp(low, Mathf.Min(1f, t * 1.15f));
                        for (int q = -1; q <= 1; q++)
                        {
                            int v = dst.Vert(mid + e * (q * ww) + way * (q == 0 ? half * 0.55f : 0f), (way + e * (0.85f * q)).Normalized(), q == 0 ? col : col.Darkened(0.1f), new Vector2(x + q * ww, len * t));
                            if (first < 0) first = v;
                        }
                    }
                    for (int i = 0; i < rows; i++)
                        for (int q = 0; q < 2; q++)
                        {
                            int a = first + i * 3 + q;
                            dst.Tri(a, a + 1, a + 4); dst.Tri(a, a + 4, a + 3);
                        }
                    int last = first + rows * 3, tip = dst.Vert(p + e * (x + lean) + o * off - Vector3.Up * (len * 0.86f + half * 0.75f), (o - Vector3.Up * 0.6f).Normalized(), low, new Vector2(x, len));
                    dst.Tri(last, last + 1, tip); dst.Tri(last + 1, last + 2, tip);
                }
            }
            // a ragged tongue of weed down a face from its rim at p: e along the rim, o off the face
            void Curtain(Vector3 p, Vector3 e, Vector3 o, float w, float fall)
            {
                if (how.Soft) { Drape(p, e, o, w * 1.15f, fall); return; }
                k++;
                var c = Crust.Cell(p, cell * 0.72f);
                if (hung.Contains(c) || H(seed, k + 5) > Wet(up + p.Y) || under(p)) return;
                int rows = fall > 1.4f ? 3 : 2, n = 0;
                var L = new Vector3[4]; var M = new Vector3[4]; var R = new Vector3[4]; var col = new Color[4];
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows, ww = w * (1f - 0.75f * Mathf.Pow(t, 1.5f)) * (0.85f + 0.3f * H(seed, k * 5 + i + 60)), bulge = 0.06f + 0.2f * w * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, 0.25f + t * 0.7f));
                    var q = p - new Vector3(0f, fall * t, 0f) + e * ((H(seed, k * 5 + i) - 0.5f) * 0.35f * t);
                    if (crust.ByLit(q, ww)) break;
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
                var mid = crust.Mid(f);
                for (int j = 0; j < 3; j++)
                {
                    Vector3 a = P[f * 3 + j], b = P[f * 3 + (j + 1) % 3], m = (a + b) * 0.5f;
                    float len = (b - a).Length();
                    if (len < 0.12f || Mathf.Abs(b.Y - a.Y) > 0.8f * len) continue;
                    // (its rim: where the face does not go on; a wall under it for a curtain to hang down)
                    if (!crust.Rim(f, j, out bool wall, out float hang)) continue;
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
    }
}
