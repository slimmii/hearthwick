// Greyscale pattern textures made at start (no image files): stone blocks, bricks, planks, roof tiles, thatch, slate,
// cobbles, floorboards and a soft noise. Light values (0.7..1) with darker joints, tinted by the vertex colours, so
// one pattern serves every paint colour. One repeat covers PatternMetres metres (MeshBuilder.UvScale).
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public static class ProcTex
    {
        public const int Size = 256;
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Texture2D> cache = new();

        public static readonly string[] Names = { "stone", "brick", "planks", "boards", "rooftiles", "thatch", "slate", "shingles", "cobble", "noise", "plaster",
            "chainmail", "weave", "quilt", "grass", "scales", "shellsand", "snowblock", "ashlar", "slabs" };

        /// <summary>How many metres one repeat of the pattern covers (the UvScale to build with).</summary>
        public static float Metres(string name) => name switch
        {
            "stone" => 2.4f, "brick" => 1.6f, "planks" => 2.0f, "boards" => 2.0f, "rooftiles" => 1.6f, "thatch" => 2.0f,
            "slate" => 1.6f, "shingles" => 1.6f, "cobble" => 2.5f, "noise" => 8f, "plaster" => 3f,
            "chainmail" => 0.12f, "weave" => 0.16f, "quilt" => 0.16f, "grass" => 4f, "scales" => 0.3f, "shellsand" => 2.4f, "snowblock" => 2.1f, "ashlar" => 2.8f, "slabs" => 3f, _ => 2f,
        };

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t)) return t;
            var img = Image.CreateEmpty(Size, Size, false, Image.Format.Rgb8);
            var px = new float[Size * Size];
            var rnd = new Random(name.GetHashCode() & 0x7fffffff);
            switch (name)
            {
                case "stone": Blocks(px, rnd, rows: 5, minW: 0.18f, maxW: 0.42f, joint: 0.035f, bevel: 0.06f, var: 0.12f); break;
                case "brick": Blocks(px, rnd, rows: 8, minW: 0.24f, maxW: 0.26f, joint: 0.03f, bevel: 0.03f, var: 0.10f); break;
                case "planks": Planks(px, rnd, count: 6, vertical: true); break;
                case "boards": Planks(px, rnd, count: 8, vertical: false); break;
                case "rooftiles": Scallops(px, rnd, rows: 6, cols: 7, round: true); break;
                case "slate": Scallops(px, rnd, rows: 7, cols: 6, round: false); break;
                case "shingles": Scallops(px, rnd, rows: 6, cols: 5, round: false, shingle: true); break;
                case "thatch": Thatch(px, rnd); break;
                case "cobble": Cobble(px, rnd); break;
                case "plaster": Noise(px, rnd, 0.9f, 0.08f, 6); break;
                case "chainmail": Chainmail(px); break;
                case "weave": Weave(px, rnd); break;
                case "quilt": Quilt(px); break;
                case "grass": Grass(px, rnd); break;
                case "scales": Scales(px); break;
                case "shellsand": ShellSand(px, rnd); break;
                // (the dwarves' stone: long blocks in level courses, broad slabs, the joints thin)
                case "ashlar": Blocks(px, rnd, rows: 6, minW: 0.3f, maxW: 0.42f, joint: 0.008f, bevel: 0.016f, var: 0.13f); break;
                case "slabs": Blocks(px, rnd, rows: 3, minW: 0.3f, maxW: 0.38f, joint: 0.007f, bevel: 0.013f, var: 0.11f); break;
                // (snow blocks: big, soft edged, hardly a tone between them; the joints only a shade darker)
                case "snowblock":
                    Blocks(px, rnd, rows: 5, minW: 0.28f, maxW: 0.36f, joint: 0.025f, bevel: 0.1f, var: 0.05f);
                    for (int i = 0; i < px.Length; i++) px[i] = 0.35f + px[i] * 0.68f;
                    break;
                default: Noise(px, rnd, 0.85f, 0.15f, 4); break;
            }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = Mathf.Clamp(px[y * Size + x], 0f, 1f);
                    img.SetPixel(x, y, new Color(v, v, v));
                }
            img.GenerateMipmaps();
            t = ImageTexture.CreateFromImage(img);
            cache[name] = t;
            return t;
        }

        static Texture2D detail;

        /// <summary>The grain the toon shader lays over plain surfaces close by, four in one (Shaders/toon.gdshader, GRAIN): soft
        /// blotches as of a brush in red, wood in green (its grain along v), a weave in blue, strands of fur or straw along v
        /// in alpha. Each is even around a half, so from afar, in the small mipmaps, there is nothing left of it.</summary>
        public static Texture2D Detail
        {
            get
            {
                if (detail != null) return detail;
                var ch = new float[4][];
                for (int k = 0; k < 4; k++) ch[k] = new float[Size * Size];
                System.Threading.Tasks.Parallel.For(0, Size, y =>
                {
                    float v = (float)y / Size;
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (float)x / Size;
                        int i = y * Size + x;
                        ch[0][i] = Fbm(u, v, 11, 4, 4);
                        // wood: rings drawn out along the board, wavering, with finer pores between them
                        float bend = Fbm(u, v, 31, 3, 2) * 0.55f;
                        float rings = Mathf.Abs(Mathf.PosMod(u * 4f + bend * 2f + VNoise(u, v, 2, 37) * 0.8f, 1f) * 2f - 1f);
                        float pores = Stretched(u, v, 64, 5, 41);
                        ch[1][i] = 0.55f * Mathf.SmoothStep(0.05f, 0.95f, rings) + 0.45f * pores;
                        // weave: threads over and under, sixteen a repeat
                        float tu = u * 16f, tv = v * 16f;
                        bool over = (((int)tu + (int)tv) & 1) == 0;
                        float a = Mathf.Sin((tu - Mathf.Floor(tu)) * Mathf.Pi), b = Mathf.Sin((tv - Mathf.Floor(tv)) * Mathf.Pi);
                        ch[2][i] = (over ? a : b) * 0.7f + VNoise(u, v, 32, 51) * 0.3f;
                        ch[3][i] = 0.6f * Stretched(u + (VNoise(u, v, 6, 61) - 0.5f) * 0.06f, v, 48, 7, 63) + 0.4f * Stretched(u, v, 96, 14, 67);
                    }
                });
                // the same share of light and dark in each
                var px = new byte[Size * Size * 4];
                for (int k = 0; k < 4; k++)
                {
                    float sum = 0, lo = 1f, hi = 0f;
                    foreach (float f in ch[k]) { sum += f; lo = Mathf.Min(lo, f); hi = Mathf.Max(hi, f); }
                    float mean = sum / ch[k].Length, half = Mathf.Max(0.001f, Mathf.Max(hi - mean, mean - lo));
                    for (int i = 0; i < ch[k].Length; i++) px[i * 4 + k] = (byte)Mathf.Clamp(MathF.Round((0.5f + (ch[k][i] - mean) / half * 0.5f) * 255f), 0f, 255f);
                }
                var img = Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, px);
                img.GenerateMipmaps();
                return detail = ImageTexture.CreateFromImage(img);
            }
        }

        static Texture2D ground;

        /// <summary>What the ground is painted with close by, four in one (Shaders/terrain.gdshader): turf in red (blades in
        /// tufts, dark at the root and light at the tip), loose gravel in green, cobbles in blue (each a lit dome in a dark
        /// joint) and how much of a joint it is in alpha. The first two are even around a half.</summary>
        public static Texture2D Ground
        {
            get
            {
                if (ground != null) return ground;
                const int N = 512;
                var px = new byte[N * N * 4];
                var chans = new float[4][];
                System.Threading.Tasks.Parallel.Invoke(() => chans[0] = Turf(N, 5), () => chans[1] = Gravel(N, 9), () => (chans[2], chans[3]) = Cobbles(N, 13));
                for (int k = 0; k < 4; k++)
                {
                    float add = 0f;
                    if (k < 2) { double sum = 0; foreach (float f in chans[k]) sum += f; add = 0.5f - (float)(sum / chans[k].Length); }
                    for (int i = 0; i < N * N; i++) px[i * 4 + k] = (byte)Mathf.Clamp(MathF.Round((chans[k][i] + add) * 255f), 0f, 255f);
                }
                var img = Image.CreateFromData(N, N, false, Image.Format.Rgba8, px);
                img.GenerateMipmaps();
                return ground = ImageTexture.CreateFromImage(img);
            }
        }

        static int Wrap(int a, int n) => ((a % n) + n) % n;

        /// <summary>Tufts of grass seen from above, painted one over the other: later ones are lighter.</summary>
        static float[] Turf(int n, int seed)
        {
            var rnd = new Random(seed);
            var px = new float[n * n];
            for (int i = 0; i < px.Length; i++) px[i] = 0.3f + 0.12f * Fbm((float)(i % n) / n, (float)(i / n) / n, seed, 8, 3);
            float R() => (float)rnd.NextDouble();
            const int tufts = 520;
            for (int t = 0; t < tufts; t++)
            {
                float late = (float)t / tufts, cx = R() * n, cy = R() * n, turn = R() * Mathf.Tau;
                int blades = 6 + rnd.Next(5);
                for (int k = 0; k < blades; k++)
                {
                    float a = turn + (k - blades * 0.5f) * 0.42f + (R() - 0.5f) * 0.4f, len = (0.034f + 0.034f * R()) * n, w = (0.0032f + 0.0028f * R()) * n;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var side = new Vector2(-d.Y, d.X);
                    float bend = (R() - 0.5f) * 0.5f * len, tone = 0.4f + 0.26f * late + 0.14f * R();
                    int r = Mathf.CeilToInt(len + w + Mathf.Abs(bend));
                    for (int y = (int)cy - r; y <= (int)cy + r; y++)
                        for (int x = (int)cx - r; x <= (int)cx + r; x++)
                        {
                            var q = new Vector2(x + 0.5f - cx, y + 0.5f - cy);
                            float s = q.Dot(d) / len;
                            if (s < 0f || s > 1f) continue;
                            float o = Mathf.Abs(q.Dot(side) - bend * s * s), half = w * (1f - s * s * 0.95f);
                            if (o > half + 0.5f) continue;
                            float cover = Mathf.Clamp(half + 0.5f - o, 0f, 1f), v = tone - 0.24f * (1f - s) + 0.05f * (1f - o / (half + 0.5f));
                            int i = Wrap(y, n) * n + Wrap(x, n);
                            px[i] = Mathf.Lerp(px[i], v, cover);
                        }
                }
            }
            return px;
        }

        /// <summary>Trodden earth with loose stones of all sizes lying in it, lit from the top left.</summary>
        static float[] Gravel(int n, int seed)
        {
            var rnd = new Random(seed);
            var px = new float[n * n];
            for (int i = 0; i < px.Length; i++) px[i] = 0.36f + 0.3f * Fbm((float)(i % n) / n, (float)(i / n) / n, seed, 6, 5);
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < 430; k++)
            {
                float big = k > 330 ? 1f : 0.3f, cx = R() * n, cy = R() * n, r = (0.0045f + (0.004f + 0.011f * big) * R()) * n, turn = R() * Mathf.Pi, flat = 0.6f + 0.35f * R(), tone = 0.5f + 0.24f * R();
                float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn), lump = R() * Mathf.Tau;
                int m = Mathf.CeilToInt(r * 1.7f);
                for (int y = (int)cy - m; y <= (int)cy + m; y++)
                    for (int x = (int)cx - m; x <= (int)cx + m; x++)
                    {
                        float qx = x + 0.5f - cx, qy = y + 0.5f - cy;
                        float Dist(float ax, float ay)
                        {
                            float u = (ax * ca + ay * sa) / r, v = (-ax * sa + ay * ca) / (r * flat);
                            return Mathf.Sqrt(u * u + v * v) * (1f + 0.12f * Mathf.Sin(3f * Mathf.Atan2(v, u) + lump));
                        }
                        int i = Wrap(y, n) * n + Wrap(x, n);
                        // its shadow, down to the right
                        float sh = Dist(qx - r * 0.35f, qy - r * 0.35f);
                        if (sh < 1.1f) px[i] = Mathf.Min(px[i], Mathf.Lerp(0.2f, px[i], Mathf.SmoothStep(0.7f, 1.1f, sh)));
                        float d = Dist(qx, qy);
                        if (d >= 1.05f) continue;
                        float lit = tone - 0.2f * (qx + qy) / r * 0.7f + 0.1f * (1f - d);
                        px[i] = Mathf.Lerp(px[i], lit, Mathf.Clamp((1.05f - d) * r * 0.8f, 0f, 1f));
                    }
            }
            return px;
        }

        /// <summary>Rounded paving stones, each a little dome with a tone of its own, and the joints between them.</summary>
        static (float[] Stone, float[] Joint) Cobbles(int n, int seed)
        {
            const int m = 8;
            var rnd = new Random(seed);
            var pts = new Vector2[m * m]; var tones = new float[m * m]; var tilt = new Vector2[m * m];
            for (int i = 0; i < m * m; i++)
            {
                pts[i] = new Vector2(i % m + 0.5f + (i / m % 2) * 0.35f + ((float)rnd.NextDouble() - 0.5f) * 0.55f, i / m + 0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.5f);
                tones[i] = 0.62f + 0.24f * (float)rnd.NextDouble();
                tilt[i] = new Vector2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.12f;
            }
            float[] stone = new float[n * n], joint = new float[n * n];
            System.Threading.Tasks.Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    float u = (float)x / n, v = (float)y / n;
                    var p = new Vector2(u * m + (Fbm(u, v, seed, 8, 2) - 0.5f) * 0.3f, v * m + (Fbm(u, v, seed + 5, 8, 2) - 0.5f) * 0.3f);
                    float d1 = 99f, d2 = 99f; int best = 0; var at = Vector2.Zero;
                    int gx = Mathf.FloorToInt(p.X), gy = Mathf.FloorToInt(p.Y);
                    for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int i = Wrap(gy + oy, m) * m + Wrap(gx + ox, m);
                            var q = pts[i] + new Vector2(gx + ox - Wrap(gx + ox, m), gy + oy - Wrap(gy + oy, m));
                            float d = p.DistanceTo(q);
                            if (d < d1) { d2 = d1; d1 = d; best = i; at = p - q; } else if (d < d2) d2 = d;
                        }
                    float gap = d2 - d1;
                    float dome = Mathf.SmoothStep(0.07f, 0.36f, gap);
                    // the rim toward the light catches it, the one away from it lies in shade
                    float rim = 1f - Mathf.SmoothStep(0.1f, 0.42f, gap);
                    float lit = tones[best] + at.Dot(tilt[best]) - (at.X + at.Y) * 0.16f * rim + (Fbm(u, v, seed + 9, 16, 3) - 0.5f) * 0.12f;
                    joint[y * n + x] = 1f - Mathf.SmoothStep(0.05f, 0.12f, gap);
                    stone[y * n + x] = lit * (0.72f + 0.28f * dome);
                }
            });
            return (stone, joint);
        }

        /// <summary>Tileable noise of cu cells across and cv along.</summary>
        static float Stretched(float u, float v, int cu, int cv, int seed)
        {
            float x = u * cu, y = v * cv;
            int x0 = (int)Mathf.Floor(x), y0 = (int)Mathf.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float At(int a, int b) => Hash(((a % cu) + cu) % cu, ((b % cv) + cv) % cv, seed);
            return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
        }

        // ---- value noise (tileable)

        static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
        }

        /// <summary>Tileable value noise at (u, v) in 0..1 with `cells` cells per repeat.</summary>
        public static float VNoise(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int x0 = (int)Mathf.Floor(x), y0 = (int)Mathf.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int M(int a) => ((a % cells) + cells) % cells;
            float a00 = Hash(M(x0), M(y0), seed), a10 = Hash(M(x0 + 1), M(y0), seed), a01 = Hash(M(x0), M(y0 + 1), seed), a11 = Hash(M(x0 + 1), M(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a00, a10, fx), Mathf.Lerp(a01, a11, fx), fy);
        }

        static float Fbm(float u, float v, int seed, int baseCells = 4, int oct = 4)
        {
            float s = 0, amp = 0.5f, tot = 0;
            int c = baseCells;
            for (int i = 0; i < oct; i++) { s += VNoise(u, v, c, seed + i * 17) * amp; tot += amp; amp *= 0.5f; c *= 2; }
            return s / tot;
        }

        static void Noise(float[] px, Random rnd, float baseV, float amp, int cells)
        {
            int seed = rnd.Next(1000);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = baseV + (Fbm((float)x / Size, (float)y / Size, seed, cells) - 0.5f) * 2f * amp;
        }

        // ---- patterns

        /// <summary>The seabed rooms' floor: soft sand strewn with chips of shell, pale with a darker rim, a few darker
        /// pebbles among them. Tiles.</summary>
        static void ShellSand(float[] px, Random rnd)
        {
            int seed = rnd.Next(1000);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = 0.86f + (Fbm((float)x / Size, (float)y / Size, seed, 5, 3) - 0.5f) * 0.1f;
            for (int k = 0; k < 70; k++)
            {
                float cx = (float)rnd.NextDouble() * Size, cy = (float)rnd.NextDouble() * Size;
                float rx = 3f + (float)rnd.NextDouble() * 5f, ry = rx * (0.55f + (float)rnd.NextDouble() * 0.4f), a = (float)rnd.NextDouble() * Mathf.Pi;
                bool dark = rnd.NextDouble() < 0.25;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                int r = (int)rx + 2;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        float u = (dx * ca + dy * sa) / rx, v = (-dx * sa + dy * ca) / ry, d = Mathf.Sqrt(u * u + v * v);
                        if (d > 1.15f) continue;
                        int ix = (((int)cx + dx) % Size + Size) % Size, iy = (((int)cy + dy) % Size + Size) % Size;
                        float val = d > 1f ? 0.74f : dark ? 0.72f + 0.08f * (1f - d) : 0.97f + 0.03f * (1f - d) - (u > 0.3f ? 0.06f : 0f);
                        px[iy * Size + ix] = val;
                    }
            }
        }

        /// <summary>Fish scales: rows of round scales, each overlapping the row below it (further along v), light at its lower
        /// edge, shaded where it slips under the one above. 8 to a row, 8 rows, every other row half a scale over.</summary>
        static void Scales(float[] px)
        {
            const int n = 8;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size * n, v = (y + 0.5f) / Size * n;
                    // the scale on top here: of the rows above, the lowest one whose disc still covers the point
                    float best = 0.6f;
                    int row = (int)Mathf.Floor(v);
                    for (int r = row; r >= row - 1; r--)
                    {
                        float off = (((r % 2) + 2) % 2) * 0.5f, cx = Mathf.Floor(u - off) + 0.5f + off;
                        float dx = (u - cx) / 0.56f, dy = (v - r) / 1.28f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > 1f) continue;
                        // (the older row lies on top: it hides the foot of the next one)
                        float rim = Mathf.SmoothStep(0.8f, 0.97f, d);
                        best = Mathf.Lerp(0.74f + 0.22f * dy, 1f, Mathf.SmoothStep(0.55f, 0.85f, d)) - 0.42f * rim;
                    }
                    px[y * Size + x] = best;
                }
        }

        static void Blocks(float[] px, Random rnd, int rows, float minW, float maxW, float joint, float bevel, float var)
        {
            int seed = rnd.Next(1000);
            float rowH = 1f / rows;
            for (int r = 0; r < rows; r++)
            {
                // block edges along this row (wrapping)
                var edges = new List<float>();
                float start = (float)rnd.NextDouble(), pos = 0;
                while (pos < 1f - minW * 0.5f) { edges.Add(pos); pos += minW + (float)rnd.NextDouble() * (maxW - minW); }
                if (minW == maxW || maxW - minW < 0.03f) { edges.Clear(); int n = Mathf.RoundToInt(1f / minW); for (int i = 0; i < n; i++) edges.Add((float)i / n); start = r % 2 == 0 ? 0 : 0.5f / n; }
                var tones = new float[edges.Count];
                for (int i = 0; i < tones.Length; i++) tones[i] = 0.92f - (float)rnd.NextDouble() * var;
                int y0 = (int)(r * rowH * Size), y1 = (int)((r + 1) * rowH * Size);
                for (int y = y0; y < y1; y++)
                {
                    float fy = (y - y0) / (float)(y1 - y0);
                    for (int x = 0; x < Size; x++)
                    {
                        float u = ((float)x / Size + start) % 1f;
                        int bi = edges.Count - 1;
                        for (int i = 0; i < edges.Count; i++) if (edges[i] > u) { bi = i - 1; break; }
                        if (bi < 0) bi = edges.Count - 1;
                        float e0 = edges[bi], e1 = bi + 1 < edges.Count ? edges[bi + 1] : 1f;
                        float du = Mathf.Min(u - e0, e1 - u) / rowH, dv = Mathf.Min(fy, 1 - fy);
                        float d = Mathf.Min(du, dv) * rowH; // distance to the joint, in texture units
                        float v = tones[bi];
                        float n = Fbm((float)x / Size, (float)y / Size, seed, 8, 3);
                        v += (n - 0.5f) * 0.12f;
                        if (d < joint) v = 0.55f + n * 0.1f;
                        else if (d < joint + bevel) v *= Mathf.Lerp(0.85f, 1f, (d - joint) / bevel);
                        px[y * Size + x] = v;
                    }
                }
            }
        }

        static void Planks(float[] px, Random rnd, int count, bool vertical)
        {
            int seed = rnd.Next(1000);
            var tones = new float[count];
            var offs = new float[count];
            for (int i = 0; i < count; i++) { tones[i] = 0.86f + (float)rnd.NextDouble() * 0.12f; offs[i] = (float)rnd.NextDouble(); }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float a = vertical ? (float)x / Size : (float)y / Size;   // across the planks
                    float b = vertical ? (float)y / Size : (float)x / Size;   // along
                    int i = Math.Min(count - 1, (int)(a * count));
                    float fa = a * count - i;
                    float grain = Mathf.Sin((b * 3f + offs[i]) * Mathf.Tau + Fbm(a, b, seed, 4, 3) * 8f) * 0.5f + 0.5f;
                    float v = tones[i] - grain * 0.07f;
                    // the plank's end joint somewhere along it
                    float endPos = offs[i];
                    if (Mathf.Abs(b - endPos) < 0.006f) v = 0.6f;
                    if (fa < 0.04f || fa > 0.96f) v = 0.58f;
                    px[y * Size + x] = v;
                }
        }

        static void Scallops(float[] px, Random rnd, int rows, int cols, bool round, bool shingle = false)
        {
            int seed = rnd.Next(1000);
            var tone = new float[rows * cols * 2];
            for (int i = 0; i < tone.Length; i++) tone[i] = 0.84f + (float)rnd.NextDouble() * 0.14f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fy = (float)y / Size * rows;
                    int r = (int)fy;
                    float ty = fy - r;   // 0 at the top of the row (the course above overlaps), 1 at its lower edge
                    float fx = (float)x / Size * cols + (r % 2 == 0 ? 0 : 0.5f);
                    int c = (int)Mathf.Floor(fx);
                    float tx = fx - c;
                    float v = tone[((r * cols + ((c % cols) + cols) % cols) * 2) % tone.Length];
                    float edge;
                    if (round)
                    {
                        // rounded bottom edge: distance from the arc
                        float cx = tx - 0.5f;
                        float bottom = 1f - 0.35f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - cx * cx * 4f)));
                        edge = bottom - ty;
                        v *= 0.85f + 0.15f * Mathf.Sqrt(Mathf.Max(0, 1 - cx * cx * 4f));
                    }
                    else edge = 1f - ty;
                    if (edge < 0f) v *= 0.7f;          // under the next tile: shadowed
                    else if (edge < 0.08f) v *= 0.75f + edge * 2.5f;
                    if (tx < 0.03f || tx > 0.97f) v *= shingle ? 0.7f : 0.8f;
                    v *= 1f - ty * 0.08f;
                    v += (Fbm((float)x / Size, (float)y / Size, seed, 8, 3) - 0.5f) * 0.08f;
                    px[y * Size + x] = v;
                }
        }

        static void Thatch(float[] px, Random rnd)
        {
            int seed = rnd.Next(1000);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float strands = VNoise(u, v * 0.15f, 64, seed) * 0.6f + VNoise(u, v * 0.3f, 128, seed + 3) * 0.4f;
                    float rows = (v * 5f) % 1f;
                    float val = 0.78f + strands * 0.22f - (rows > 0.85f ? (rows - 0.85f) * 1.6f : 0f);
                    px[y * Size + x] = val;
                }
        }

        static void Cobble(float[] px, Random rnd)
        {
            // Worley-ish: distance to the nearest of jittered points on a tiling grid
            int n = 7, seed = rnd.Next(1000);
            var pts = new Vector2[n * n];
            var tones = new float[n * n];
            for (int i = 0; i < n * n; i++)
            {
                pts[i] = new Vector2((i % n + 0.2f + (float)rnd.NextDouble() * 0.6f) / n, (i / n + 0.2f + (float)rnd.NextDouble() * 0.6f) / n);
                tones[i] = 0.82f + (float)rnd.NextDouble() * 0.16f;
            }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2((float)x / Size, (float)y / Size);
                    float d1 = 9, d2 = 9; int best = 0;
                    for (int i = 0; i < pts.Length; i++)
                        for (int ox = -1; ox <= 1; ox++)
                            for (int oy = -1; oy <= 1; oy++)
                            {
                                float d = p.DistanceTo(pts[i] + new Vector2(ox, oy));
                                if (d < d1) { d2 = d1; d1 = d; best = i; } else if (d < d2) d2 = d;
                            }
                    float gap = (d2 - d1) * n;
                    float v = tones[best] * (0.85f + 0.15f * Mathf.Clamp(gap * 3f, 0, 1));
                    if (gap < 0.12f) v = 0.55f;
                    v += (Fbm(p.X, p.Y, seed, 8, 3) - 0.5f) * 0.06f;
                    px[y * Size + x] = v;
                }
        }

        /// <summary>The ground's grass marks: clover-like triples of dots, short dashes and a few pale dots and soft pale
        /// blotches scattered over a softly mottled 0.9 (the terrain shader divides by it, so marks darken and pale
        /// ones lighten the painted colour). Tiles.</summary>
        static void Grass(float[] px, Random rnd)
        {
            int seed = rnd.Next(1000);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = 0.9f + (Fbm((float)x / Size, (float)y / Size, seed, 6, 3) - 0.5f) * 0.07f;
            // a soft stroke a..b (tile units) of half width w, blended towards tone (edge: where the falloff starts)
            void Stroke(Vector2 a, Vector2 b, float w, float tone, float edge = 0.55f)
            {
                int x0 = Mathf.FloorToInt((Mathf.Min(a.X, b.X) - w) * Size), x1 = Mathf.CeilToInt((Mathf.Max(a.X, b.X) + w) * Size);
                int y0 = Mathf.FloorToInt((Mathf.Min(a.Y, b.Y) - w) * Size), y1 = Mathf.CeilToInt((Mathf.Max(a.Y, b.Y) + w) * Size);
                var ab = b - a;
                float l2 = Mathf.Max(ab.LengthSquared(), 1e-9f);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var q = new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size);
                        float t = Mathf.Clamp((q - a).Dot(ab) / l2, 0f, 1f);
                        float d = q.DistanceTo(a + ab * t) / w;
                        if (d >= 1f) continue;
                        int i = ((y % Size) + Size) % Size * Size + ((x % Size) + Size) % Size;
                        px[i] = Mathf.Lerp(px[i], tone, Mathf.SmoothStep(1f, edge, d));
                    }
            }
            void Dot(Vector2 c, float r, float tone, float edge = 0.55f) => Stroke(c, c + new Vector2(0.001f, 0), r, tone, edge);
            // jittered grid: evenly spread, never in rows
            const int n = 7;
            for (int gy = 0; gy < n; gy++)
                for (int gx = 0; gx < n; gx++)
                {
                    var c = new Vector2((gx + 0.15f + (float)rnd.NextDouble() * 0.7f) / n, (gy + 0.15f + (float)rnd.NextDouble() * 0.7f) / n);
                    float size = 0.8f + (float)rnd.NextDouble() * 0.45f, turn = (float)rnd.NextDouble() * Mathf.Tau;
                    float tone = 0.75f + (float)rnd.NextDouble() * 0.05f;
                    switch (rnd.Next(8))
                    {
                        case 0: case 1: case 2:   // clover: three leaves
                            for (int k = 0; k < 3; k++)
                                Dot(c + new Vector2(Mathf.Cos(turn + k * 2.094f), Mathf.Sin(turn + k * 2.094f)) * 0.0135f * size, 0.0125f * size, tone);
                            break;
                        case 3: case 4:           // a dash, a little off level
                        {
                            float a = ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                            var h = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.02f * size;
                            Stroke(c - h, c + h, 0.0085f, tone + 0.02f);
                            break;
                        }
                        case 5:                   // a pale dot or two (a daisy, a sunlit blade)
                            Dot(c, 0.011f, 1f);
                            if (rnd.Next(2) == 0) Dot(c + new Vector2(0.03f, 0.018f), 0.008f, 1f);
                            break;
                        case 6:                   // a soft pale blotch
                            Dot(c, 0.055f * size, 0.96f, 0f);
                            break;
                        default:                  // a soft dark blotch
                            Dot(c, 0.05f * size, 0.84f, 0f);
                            break;
                    }
                }
        }

        // ---- fabrics and metal (characters)

        /// <summary>Interlocking rings in offset rows (mail armour).</summary>
        static void Chainmail(float[] px)
        {
            const int n = 8;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fy = (float)y / Size * n, fx = (float)x / Size * n;
                    float best = 9f, shade = 0f;
                    for (int ry = -1; ry <= 1; ry++)
                        for (int rx = -1; rx <= 1; rx++)
                        {
                            int row = (int)Mathf.Floor(fy) + ry;
                            float cx = Mathf.Floor(fx) + rx + 0.5f + (((row % 2) + 2) % 2 == 0 ? 0f : 0.5f), cy = row + 0.5f;
                            float d = Mathf.Abs(new Vector2((fx - cx) * 0.95f, (fy - cy) * 1.15f).Length() - 0.42f);
                            if (d < best) { best = d; shade = (fy - cy); }
                        }
                    float ring = Mathf.Clamp(1f - best / 0.13f, 0f, 1f);
                    px[y * Size + x] = Mathf.Lerp(0.5f, 1f - shade * 0.25f, ring);
                }
        }

        /// <summary>A basket weave of flat straw strands (hats, baskets).</summary>
        static void Weave(float[] px, Random rnd)
        {
            int seed = rnd.Next(1000);
            const int n = 8;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size * n, v = (float)y / Size * n;
                    int cu = (int)u, cv = (int)v;
                    bool horiz = ((cu + cv) & 1) == 0;
                    float across = horiz ? v - cv : u - cu, along = horiz ? u - cu : v - cv;
                    float val = 0.8f + 0.2f * Mathf.Sin(across * Mathf.Pi) - 0.1f * Mathf.Abs(along - 0.5f);
                    if (across < 0.06f || across > 0.94f) val = 0.62f;
                    val += (VNoise((float)x / Size, (float)y / Size, 64, seed) - 0.5f) * 0.08f;
                    px[y * Size + x] = val;
                }
        }

        /// <summary>Diamond quilting: soft pillows between stitched diagonal seams (doublets).</summary>
        static void Quilt(float[] px)
        {
            const int n = 4;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size * n, v = (float)y / Size * n;
                    float a = (u + v) % 1f, b = ((u - v) % 1f + 1f) % 1f;
                    float d = Mathf.Min(Mathf.Min(a, 1f - a), Mathf.Min(b, 1f - b));
                    float val = 0.78f + 0.22f * Mathf.Sqrt(Mathf.Clamp(d / 0.5f, 0f, 1f));
                    if (d < 0.025f) val = 0.66f;
                    px[y * Size + x] = val;
                }
        }
    }
}
