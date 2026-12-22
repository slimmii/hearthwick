// What the clouds are carved out of (Skies/CloudDome.cs, Shaders/cloud_dome.gdshader), engine-free and always the same:
//   - Map: a tiling map of where clouds stand (R) and how high they heap (G). R is spread evenly over 0..1, so a cloud
//     cover of 0.4 is the map's highest 40%: the sky, and the shadows on the ground under it (Shaders/weather.gdshaderinc),
//     both read it.
//   - Shape: a tiling block of billows (Worley noise turned inside out, on a little Perlin noise), three sizes of them.
//   - Detail: a smaller block of finer billows that eats into the edges.
using System;
using System.Threading.Tasks;

namespace Hearthwick.Skies.Model
{
    public static class CloudNoise
    {
        public const int MapSize = 512, ShapeSize = 64, DetailSize = 32;

        static uint Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ (uint)z * 0xcb1ab31fu ^ (uint)seed * 0x165667b1u;
                h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
                return h;
            }
        }

        static float Unit(uint h) => (h >> 8) * (1f / 16777216f);
        static int Mod(int a, int n) { a %= n; return a < 0 ? a + n : a; }
        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Billows: 1 at the middle of a cell's feature point, down to 0 between them; tiles after `cells`.</summary>
        static float Billow(float u, float v, float w, int cells, int seed)
        {
            float x = u * cells, y = v * cells, z = w * cells;
            int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y), zi = (int)MathF.Floor(z);
            float best = 9f;
            for (int dz = -1; dz <= 1; dz++)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int cx = xi + dx, cy = yi + dy, cz = zi + dz;
                        uint h = Hash(Mod(cx, cells), Mod(cy, cells), Mod(cz, cells), seed);
                        float px = cx + (h & 1023) / 1023f - x, py = cy + ((h >> 10) & 1023) / 1023f - y, pz = cz + ((h >> 20) & 1023) / 1023f - z;
                        float d = px * px + py * py + pz * pz;
                        if (d < best) best = d;
                    }
            return Math.Max(0f, 1f - MathF.Sqrt(best));
        }

        /// <summary>Smooth gradient noise, about -1..1; tiles after `cells`.</summary>
        static float Perlin(float u, float v, float w, int cells, int seed)
        {
            float x = u * cells, y = v * cells, z = w * cells;
            int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y), zi = (int)MathF.Floor(z);
            float fx = x - xi, fy = y - yi, fz = z - zi;
            float G(int ix, int iy, int iz)
            {
                uint h = Hash(Mod(xi + ix, cells), Mod(yi + iy, cells), Mod(zi + iz, cells), seed) & 15;
                float a = h < 8 ? fx - ix : fy - iy, b = h < 4 ? fy - iy : h is 12 or 14 ? fx - ix : fz - iz;
                return ((h & 1) == 0 ? a : -a) + ((h & 2) == 0 ? b : -b);
            }
            float sx = Fade(fx), sy = Fade(fy), sz = Fade(fz);
            return Lerp(Lerp(Lerp(G(0, 0, 0), G(1, 0, 0), sx), Lerp(G(0, 1, 0), G(1, 1, 0), sx), sy),
                Lerp(Lerp(G(0, 0, 1), G(1, 0, 1), sx), Lerp(G(0, 1, 1), G(1, 1, 1), sx), sy), sz);
        }

        static byte[] Block(int n, Func<float, float, float, float> at)
        {
            var f = new float[n * n * n];
            Parallel.For(0, n, z =>
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++) f[(z * n + y) * n + x] = at((x + 0.5f) / n, (y + 0.5f) / n, (z + 0.5f) / n);
            });
            return Spread(f, 0.002f);
        }

        /// <summary>To bytes over the whole range (but for the few that lie farthest out, `cut` of them at either end).</summary>
        static byte[] Spread(float[] f, float cut)
        {
            var s = (float[])f.Clone();
            Array.Sort(s);
            float lo = s[(int)(s.Length * cut)], hi = s[(int)((s.Length - 1) * (1f - cut))];
            var b = new byte[f.Length];
            for (int i = 0; i < f.Length; i++) b[i] = (byte)Math.Clamp((f[i] - lo) / (hi - lo) * 255f + 0.5f, 0f, 255f);
            return b;
        }

        /// <summary>The billows, ShapeSize to a side (x fastest, then y, then z).</summary>
        public static byte[] Shape() => Block(ShapeSize, (u, v, w) =>
        {
            float b = Billow(u, v, w, 4, 11) * 0.6f + Billow(u, v, w, 8, 12) * 0.27f + Billow(u, v, w, 16, 13) * 0.13f;
            float p = Perlin(u, v, w, 4, 14) * 0.6f + Perlin(u, v, w, 8, 15) * 0.3f;
            return b + p * 0.22f;
        });

        /// <summary>The finer billows, DetailSize to a side.</summary>
        public static byte[] Detail() => Block(DetailSize, (u, v, w) =>
            Billow(u, v, w, 3, 21) * 0.55f + Billow(u, v, w, 6, 22) * 0.3f + Billow(u, v, w, 12, 23) * 0.15f);

        /// <summary>Where clouds stand and how high they heap, two bytes a texel, MapSize to a side.</summary>
        public static byte[] Map()
        {
            const int n = MapSize;
            var where = new float[n * n];
            var high = new float[n * n];
            Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    // (their outlines are bent out of round by a slow noise)
                    float bu = u + 0.018f * Perlin(u, v, 0.3f, 9, 31), bv = v + 0.018f * Perlin(u, v, 0.7f, 9, 32);
                    float groups = Perlin(u, v, 0.1f, 3, 33) * 0.6f + Perlin(u, v, 0.4f, 6, 34) * 0.35f;
                    float heaps = Billow(bu, bv, 0.5f / 11f, 11, 35) * 0.75f + Billow(bu, bv, 0.5f / 23f, 23, 36) * 0.35f;
                    where[y * n + x] = groups * 0.55f + heaps;
                    high[y * n + x] = Perlin(u, v, 0.6f, 5, 37) + 0.4f * Perlin(u, v, 0.9f, 13, 38);
                }
            });
            // each by its rank, so that every share of the sky is as likely as any other
            var order = new int[n * n];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            var key = (float[])where.Clone();
            Array.Sort(key, order);
            var px = new byte[n * n * 2];
            for (int i = 0; i < order.Length; i++) px[order[i] * 2] = (byte)((long)i * 255 / (order.Length - 1));
            var g = Spread(high, 0.02f);
            for (int i = 0; i < g.Length; i++) px[i * 2 + 1] = g[i];
            return px;
        }

        /// <summary>The next smaller version of a block (n to a side) of single bytes.</summary>
        public static byte[] Halved(byte[] b, int n)
        {
            int m = n / 2;
            var r = new byte[m * m * m];
            for (int z = 0; z < m; z++)
                for (int y = 0; y < m; y++)
                    for (int x = 0; x < m; x++)
                    {
                        int s = 4;
                        for (int k = 0; k < 8; k++) s += b[((z * 2 + (k >> 2)) * n + y * 2 + ((k >> 1) & 1)) * n + x * 2 + (k & 1)];
                        r[(z * m + y) * m + x] = (byte)(s / 8);
                    }
            return r;
        }
    }
}
