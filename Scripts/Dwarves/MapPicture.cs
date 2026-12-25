// A page of the map of the halls as a picture: a photograph from above (HallsFeature.Photo.cs) laid into the mountain, which is cut
// open at the height of the page. The photograph says what stands there; this puts the rock round it (lit, in its beds, darker the
// farther in), the walls' shadow on the floor, and what lies deeper in the half-dark. Worked out on a grid coarser than the picture,
// off the main thread; nothing in here needs the engine but its colours.
using System;
using System.Threading.Tasks;
using Godot;
using Hearthwick.World;
using Noise = Hearthwick.World.Noise;

namespace Hearthwick.Dwarves
{
    internal sealed class MapPicture
    {
        /// <summary>Cells a metre.</summary>
        public const int Fine = 8;
        /// <summary>What the page shows (X along the hall, Y across it; the picture's top is the larger Y).</summary>
        public readonly Rect2 Shows;
        public readonly int W, H;
        /// <summary>The floor's height in a cell, NaN: rock; and how much of the light gets down to it.</summary>
        public readonly float[] Floor, Light;
        /// <summary>The rock's tint in a cell (1: as it is), for what is to be told on it.</summary>
        public readonly float[] Tint;
        /// <summary>How high the rock is cut, over a floor of height 0.</summary>
        public float Cut = 2.5f;

        public MapPicture(Rect2 shows)
        {
            Shows = shows;
            W = (int)(shows.Size.X * Fine); H = (int)(shows.Size.Y * Fine);
            Floor = new float[W * H]; Light = new float[W * H]; Tint = new float[W * H];
            Array.Fill(Light, 1f); Array.Fill(Tint, 1f);
        }

        public Vector2 At(int i, int j) => new(Shows.Position.X + (i + 0.5f) / Fine, Shows.End.Y - (j + 0.5f) / Fine);

        /// <summary>Everything between two corners (X along, Y across): given a height, or made rock again (NaN).</summary>
        public void Fill(Vector2 a, Vector2 b, float height)
        {
            int i0 = (int)MathF.Round((Math.Min(a.X, b.X) - Shows.Position.X) * Fine), i1 = (int)MathF.Round((Math.Max(a.X, b.X) - Shows.Position.X) * Fine);
            int j0 = (int)MathF.Round((Shows.End.Y - Math.Max(a.Y, b.Y)) * Fine), j1 = (int)MathF.Round((Shows.End.Y - Math.Min(a.Y, b.Y)) * Fine);
            for (int j = Math.Max(0, j0); j < Math.Min(H, j1); j++) for (int i = Math.Max(0, i0); i < Math.Min(W, i1); i++) Floor[j * W + i] = height;
        }

        /// <summary>A mean over a square of so many cells to either side.</summary>
        float[] Blur(float[] v, int r)
        {
            var mid = new float[v.Length]; var to = new float[v.Length];
            Parallel.For(0, H, j =>
            {
                float sum = 0f;
                for (int i = -r; i <= r; i++) sum += v[j * W + Math.Clamp(i, 0, W - 1)];
                for (int i = 0; i < W; i++) { mid[j * W + i] = sum / (2 * r + 1); sum += v[j * W + Math.Min(W - 1, i + r + 1)] - v[j * W + Math.Max(0, i - r)]; }
            });
            Parallel.For(0, (W + 63) / 64, s =>
            {
                for (int i = s * 64; i < Math.Min(W, s * 64 + 64); i++)
                {
                    float sum = 0f;
                    for (int j = -r; j <= r; j++) sum += mid[Math.Clamp(j, 0, H - 1) * W + i];
                    for (int j = 0; j < H; j++) { to[j * W + i] = sum / (2 * r + 1); sum += mid[Math.Min(H - 1, j + r + 1) * W + i] - mid[Math.Max(0, j - r) * W + i]; }
                }
            });
            return to;
        }

        static readonly Vector3 Stone = new(0.375f, 0.325f, 0.318f), Dark = new(0.075f, 0.058f, 0.070f);

        /// <summary>How bright the middling floor is to be (0 to 255).</summary>
        const float Middling = 118f;

        /// <summary>The picture, so many pixels a metre (rgb): the photograph where high says no, the one from high up where it says yes.</summary>
        public byte[] Lay(byte[] photo, byte[] tall, Func<Vector2, bool> high, float px, int w, int h)
        {
            var open = new float[W * H];
            for (int c = 0; c < open.Length; c++) open[c] = float.IsNaN(Floor[c]) ? 0f : 1f;
            var near = Blur(Blur(open, Fine / 2), Fine / 2);
            var far = Blur(Blur(open, Fine * 5), Fine * 4);

            // the light comes from the upper left: what stands higher that way throws its shadow, and corners are darker
            var shade = new float[W * H];
            Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    float f = Floor[j * W + i];
                    if (float.IsNaN(f)) { shade[j * W + i] = 1f; continue; }
                    float dark = 0f;
                    for (int s = 1; s <= 3 * Fine; s++)
                    {
                        int a = i - (s * 3 + 2) / 5, b = j - (s * 4 + 2) / 5;
                        if (a < 0 || b < 0) break;
                        float o = Floor[b * W + a], up = (float.IsNaN(o) ? Math.Max(f, 0f) + Cut : o) - f;
                        dark = Math.Max(dark, Math.Clamp((up - 0.3f - s * 1.05f / Fine) * 0.9f, 0f, 1f));
                    }
                    shade[j * W + i] = 1f - 0.46f * dark;
                }
            });
            shade = Blur(shade, 2);

            // the cut rock: broken faces with cracks between them, its beds worn into it, lit from the same side
            var high0 = new float[W * H];
            Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    var p = At(i, j);
                    float bend = Noise.Fbm(p.X / 11f, p.Y / 11f, 41, 2) * 2.2f, bed = Noise.Fbm(p.X / 58f, p.Y / 58f, 911, 3) * 15f;
                    bed -= MathF.Floor(bed);
                    high0[j * W + i] = Facets(p.X / 3.4f + bend, p.Y / 3.4f - bend, 5) * 1.0f + Facets(p.X / 1.15f - bend, p.Y / 1.15f + bend, 9) * 0.24f + Noise.Fbm(p.X / 9f, p.Y / 9f, 77, 3) * 1.3f + 0.10f * MathF.Pow(MathF.Abs(bed * 2f - 1f), 7f);
                }
            });
            var rough = new float[W * H];
            Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    float o = high0[j * W + i], e = high0[j * W + Math.Min(W - 1, i + 1)], s = high0[Math.Min(H - 1, j + 1) * W + i];
                    rough[j * W + i] = Math.Clamp(((o - e) * 0.6f + (o - s) * 0.8f) * Fine * -0.42f, -0.4f, 0.4f) + (o - 0.4f) * 0.22f;
                }
            });

            // (as a camera sets itself: one renderer draws the city darker than another; half of the floors are darker than this)
            var bright = new int[256];
            int all = 0;
            for (int y = 2; y < h; y += 5)
                for (int x = 2; x < w; x += 5)
                {
                    int q = (y * w + x) * 4;
                    if (photo[q + 3] < 200 || float.IsNaN(Floor[Math.Min(H - 1, (int)(y / px * Fine)) * W + Math.Min(W - 1, (int)(x / px * Fine))])) continue;
                    bright[(photo[q] * 3 + photo[q + 1] * 6 + photo[q + 2]) / 10]++; all++;
                }
            int half = 0;
            for (int n = 0; n < all / 2 && half < 255; half++) n += bright[half];
            float gain = Math.Clamp(Middling / Math.Max(half, 1), 1f, 2.4f);

            var to = new byte[w * h * 3];
            Parallel.For(0, h, y =>
            {
                float v = (y + 0.5f) / px * Fine - 0.5f;
                int j0 = Math.Clamp((int)MathF.Floor(v), 0, H - 1), j1 = Math.Min(H - 1, j0 + 1);
                float tv = Math.Clamp(v - j0, 0f, 1f);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / px * Fine - 0.5f;
                    int i0 = Math.Clamp((int)MathF.Floor(u), 0, W - 1), i1 = Math.Min(W - 1, i0 + 1);
                    float tu = Math.Clamp(u - i0, 0f, 1f);
                    float Of(float[] a) => (a[j0 * W + i0] * (1f - tu) + a[j0 * W + i1] * tu) * (1f - tv) + (a[j1 * W + i0] * (1f - tu) + a[j1 * W + i1] * tu) * tv;
                    int q = (y * w + x) * 4, cell = (tv > 0.5f ? j1 : j0) * W + (tu > 0.5f ? i1 : i0);
                    var at = new Vector2(Shows.Position.X + (x + 0.5f) / px, Shows.End.Y - (y + 0.5f) / px);
                    var from = tall != null && high(at) ? tall : photo;
                    float cover = Math.Clamp((Of(open) - 0.5f) * 3f + 0.5f, 0f, 1f) * (from[q + 3] / 255f);

                    var c = Vector3.Zero;
                    if (cover < 1f)
                    {
                        float grain = ((uint)(x * 374761393 + y * 668265263) * 1274126177u >> 24) / 255f - 0.5f;
                        float lit = 0.80f + Of(rough) + 0.07f * grain;
                        // (its cut edge catches the light, and it goes dark into the mountain)
                        float rim = MathF.Pow(Math.Clamp(Of(near) * 2f, 0f, 1f), 2f);
                        lit *= (0.62f + 0.5f * Math.Clamp(Of(far) * 2.2f, 0f, 1f)) * Of(Tint) + 0.34f * rim * Math.Min(1f, Of(Tint));
                        c = Dark.Lerp(Stone, Math.Clamp(lit, 0f, 1.6f));
                    }
                    if (cover > 0f)
                    {
                        var p = new Vector3(from[q], from[q + 1], from[q + 2]) * (gain / 255f);
                        float grey = p.X * 0.3f + p.Y * 0.59f + p.Z * 0.11f, most = Math.Max(p.X, Math.Max(p.Y, p.Z)), glow = most * (most - Math.Min(p.X, Math.Min(p.Y, p.Z)));
                        // (more colour and depth; what glows needs no light)
                        p = new Vector3(grey, grey, grey).Lerp(p, 1.22f);
                        p = new Vector3(Curve(p.X), Curve(p.Y), Curve(p.Z));
                        float down = Of(Light), light = Of(shade) * down;
                        light = light + (1f - light) * Math.Clamp(glow * 1.6f - 0.35f, 0f, 1f) * 0.8f;
                        p = p * light + new Vector3(0.020f, 0.012f, 0.028f) * (1f - down);
                        c = c.Lerp(p, cover);
                    }
                    int o = (y * w + x) * 3;
                    to[o] = (byte)(Math.Clamp(c.X, 0f, 1f) * 255f + 0.5f); to[o + 1] = (byte)(Math.Clamp(c.Y, 0f, 1f) * 255f + 0.5f); to[o + 2] = (byte)(Math.Clamp(c.Z, 0f, 1f) * 255f + 0.5f);
                }
            });
            return to;
        }

        /// <summary>Broken stone: the height of tilted faces that meet in cracks (0..1).</summary>
        static float Facets(float x, float z, int seed)
        {
            int cx = (int)MathF.Floor(x), cz = (int)MathF.Floor(z);
            float one = 9f, two = 9f, tilt = 0f;
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                {
                    uint h = (uint)((cx + a) * 73856093 ^ (cz + b) * 19349663 ^ seed * 83492791) * 2654435761u;
                    h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                    float px = cx + a + (h & 1023) / 1023f, pz = cz + b + (h >> 10 & 1023) / 1023f, dx = x - px, dz = z - pz, d = dx * dx + dz * dz;
                    if (d < one) { two = one; one = d; float turn = (h >> 20 & 1023) / 1023f * MathF.Tau; tilt = 0.5f + 0.42f * (dx * MathF.Cos(turn) + dz * MathF.Sin(turn)) + 0.12f * MathF.Sin(turn * 7f); }
                    else if (d < two) two = d;
                }
            float crack = MathF.Sqrt(two) - MathF.Sqrt(one);
            return tilt - 0.16f * MathF.Max(0f, 1f - crack * 7f);
        }

        static float Curve(float v) { v = Math.Clamp(v, 0f, 1f); return v * (0.72f + 0.28f * v * (2.2f - v)); }
    }
}
