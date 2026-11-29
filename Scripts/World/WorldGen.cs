// The terrain heights: gentle hills (flatter around the village), a ring of mountains at the edge of the world, a river
// carved down to a water level that only falls downstream, a lake, and flat pads for the plaza and every lot.
// Engine-free and deterministic (own noise), so tests can check it and every machine gets the same world.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static class Noise
    {
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
            }
        }

        public static float Value(float x, float y, int seed)
        {
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed), c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }

        /// <summary>Fractal value noise in -1..1.</summary>
        public static float Fbm(float x, float y, int seed, int octaves = 5)
        {
            float s = 0, amp = 1, tot = 0, f = 1;
            for (int i = 0; i < octaves; i++)
            {
                s += (Value(x * f, y * f, seed + i * 31) * 2 - 1) * amp;
                tot += amp; amp *= 0.5f; f *= 2.03f;
            }
            return s / tot;
        }

        public static float Ridge(float x, float y, int seed, int octaves = 4)
        {
            float s = 0, amp = 1, tot = 0, f = 1;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1 - MathF.Abs(Value(x * f, y * f, seed + i * 57) * 2 - 1);
                s += n * n * amp; tot += amp; amp *= 0.5f; f *= 2.1f;
            }
            return s / tot;
        }

        public static float Smooth(float e0, float e1, float x)
        {
            float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
            return t * t * (3 - 2 * t);
        }
    }

    public sealed class Heightfield
    {
        public readonly int N = WorldLayout.Samples;
        public readonly float[] H;
        public readonly Dictionary<string, float> LotHeight = new();
        public float PlazaHeight;
        /// <summary>The river's water level every RiverStep metres along it.</summary>
        public readonly List<float> RiverLevel = new();
        public const float RiverStep = 4f;
        public float LakeLevel = WorldLayout.WaterLevel;

        public Heightfield() { H = new float[N * N]; }

        public static float ToWorld(int i) => -WorldLayout.HalfSize + i * WorldLayout.Cell;

        public float Sample(int ix, int iz) => H[Math.Clamp(iz, 0, N - 1) * N + Math.Clamp(ix, 0, N - 1)];

        /// <summary>Ground height at a world point (bilinear between samples).</summary>
        public float Height(float x, float z)
        {
            float fx = (x + WorldLayout.HalfSize) / WorldLayout.Cell, fz = (z + WorldLayout.HalfSize) / WorldLayout.Cell;
            int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
            float tx = fx - ix, tz = fz - iz;
            // the same triangle split as the terrain mesh (diagonal from (0,0) to (1,1)) so things sit exactly on it
            float h00 = Sample(ix, iz), h10 = Sample(ix + 1, iz), h01 = Sample(ix, iz + 1), h11 = Sample(ix + 1, iz + 1);
            if (tx >= tz) return h00 + (h10 - h00) * tx + (h11 - h10) * tz;
            return h00 + (h11 - h01) * tx + (h01 - h00) * tz;
        }

        /// <summary>Surface normal (x, y, z) at a world point.</summary>
        public (float X, float Y, float Z) Normal(float x, float z)
        {
            float e = WorldLayout.Cell;
            float hx = Height(x + e, z) - Height(x - e, z), hz = Height(x, z + e) - Height(x, z - e);
            float nx = -hx, ny = 2 * e, nz = -hz;
            float l = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
            return (nx / l, ny / l, nz / l);
        }

        /// <summary>Slope 0 (flat) .. 1 (vertical).</summary>
        public float Slope(float x, float z) => 1f - Normal(x, z).Y;

        public float RiverLevelAt(float along)
        {
            if (RiverLevel.Count == 0) return LakeLevel;
            float f = along / RiverStep;
            int i = Math.Clamp((int)f, 0, RiverLevel.Count - 1);
            int j = Math.Min(i + 1, RiverLevel.Count - 1);
            return RiverLevel[i] + (RiverLevel[j] - RiverLevel[i]) * Math.Clamp(f - i, 0, 1);
        }

        /// <summary>The water surface height at a point, or float.NaN when there is no water (lake, river, low ground).</summary>
        public float WaterAt(float x, float z)
        {
            var p = new P2(x, z);
            float ground = Height(x, z);
            float d = WorldLayout.PolyDist(p, WorldLayout.River, out float along);
            if (d < WorldLayout.RiverHalfWidth + 1.5f)
            {
                float lvl = RiverLevelAt(along);
                if (lvl > ground) return lvl;
            }
            if ((p - WorldLayout.SpringPond).Length < WorldLayout.SpringPondRadius + 1f && RiverLevel.Count > 0 && RiverLevel[0] > ground) return RiverLevel[0];
            if (ground < LakeLevel) return LakeLevel;
            return float.NaN;
        }
    }

    public static class WorldGen
    {
        public const int Seed = 1207;

        /// <summary>The terrain before the river, the lake and the flat pads.</summary>
        public static float BaseHeight(float x, float z)
        {
            float r = MathF.Sqrt(x * x + z * z);
            float scale = 0.28f + 0.72f * Noise.Smooth(50, 280, r);
            float h = 5f;
            h += Noise.Fbm(x / 300f, z / 300f, Seed, 5) * 17f * scale;
            h += Noise.Fbm(x / 70f, z / 70f, Seed + 5, 3) * 2.8f * scale;
            // the edge of the world: mountains (ridged), so nobody walks off the map
            float edge = Noise.Smooth(360, 490, MathF.Max(MathF.Abs(x), MathF.Abs(z)));
            h += MathF.Pow(edge, 1.4f) * (55f + 55f * Noise.Ridge(x / 160f, z / 160f, Seed + 9));
            // a few hills inside, the Windy Ridge east of the village
            float ridgeD = new P2(x - 270, z + 70).Length;
            h += Noise.Smooth(120, 20, ridgeD) * 14f;
            return h;
        }

        public static Heightfield Generate()
        {
            var hf = new Heightfield();
            int n = hf.N;
            System.Threading.Tasks.Parallel.For(0, n, iz =>
            {
                for (int ix = 0; ix < n; ix++)
                    hf.H[iz * n + ix] = BaseHeight(Heightfield.ToWorld(ix), Heightfield.ToWorld(iz));
            });

            // flat pads: their heights from the base terrain
            hf.PlazaHeight = MathF.Max(1.8f, BaseHeight(WorldLayout.Plaza.X, WorldLayout.Plaza.Z));
            foreach (var lot in WorldLayout.Lots)
                hf.LotHeight[lot.Id] = MathF.Max(1.6f, BaseHeight(lot.Center.X, lot.Center.Z));

            // the river's water level: the base terrain along it minus a bank, never rising downstream, reaching the lake
            float len = WorldLayout.PolyLength(WorldLayout.River);
            float level = float.MaxValue;
            for (float s = 0; s <= len + Heightfield.RiverStep; s += Heightfield.RiverStep)
            {
                var p = WorldLayout.PolyAt(WorldLayout.River, s);
                float b = BaseHeight(p.X, p.Z) - 1.6f;
                // where the river passes the village, keep it below the pads near it
                level = MathF.Min(level, b);
                float toLake = len - s;
                float lv = MathF.Max(level, WorldLayout.WaterLevel);
                if (toLake < 80f) lv = WorldLayout.WaterLevel + (lv - WorldLayout.WaterLevel) * Noise.Smooth(0, 80, toLake);
                hf.RiverLevel.Add(lv);
            }

            System.Threading.Tasks.Parallel.For(0, n, iz =>
            {
                for (int ix = 0; ix < n; ix++)
                {
                    float x = Heightfield.ToWorld(ix), z = Heightfield.ToWorld(iz);
                    var p = new P2(x, z);
                    float h = hf.H[iz * n + ix];

                    // roads: pull toward a smoothed height so they do not climb steep bumps (a mild cut / fill)
                    foreach (var road in WorldLayout.Roads)
                    {
                        float rd = WorldLayout.PolyDist(p, road.Points, out _);
                        if (rd > road.Width + 6f) continue;
                        float avg = 0;
                        for (int k = -2; k <= 2; k++) for (int l = -2; l <= 2; l++) avg += BaseHeight(x + k * 4f, z + l * 4f);
                        avg /= 25f;
                        float m = Noise.Smooth(road.Width + 6f, road.Width * 0.5f, rd) * 0.6f;
                        h += (avg - h) * m;
                    }

                    // the plaza, then the lots (lot pads win near the plaza; the river and lake cut into everything)
                    float pd = p.Length;
                    if (pd < WorldLayout.PlazaRadius + 18f)
                        h += (hf.PlazaHeight - h) * Noise.Smooth(WorldLayout.PlazaRadius + 18f, WorldLayout.PlazaRadius + 2f, pd);
                    // flat pads (after the roads)
                    foreach (var lot in WorldLayout.Lots)
                    {
                        float d = WorldLayout.LotDist(p, lot);
                        if (d > 16f) continue;
                        float m = Noise.Smooth(16f, 2f, d);
                        h += (hf.LotHeight[lot.Id] - h) * m;
                    }
                    // the river
                    float rdist = WorldLayout.PolyDist(p, WorldLayout.River, out float along);
                    const float bank = 14f;
                    if (rdist < WorldLayout.RiverHalfWidth + bank)
                    {
                        float lvl = hf.RiverLevelAt(along);
                        float hw = WorldLayout.RiverHalfWidth;
                        float target = rdist < hw
                            ? lvl - WorldLayout.RiverDepth * (1f - (rdist / hw) * (rdist / hw)) - 0.15f
                            : lvl - 0.15f + (rdist - hw) * 0.45f;
                        if (h > target) h = target;
                    }

                    // the spring pond at the river's source
                    float sp = (p - WorldLayout.SpringPond).Length;
                    float spr = WorldLayout.SpringPondRadius;
                    if (sp < spr + 20f)
                    {
                        float lvl = hf.RiverLevel[0];
                        float target = sp < spr ? lvl - 0.15f - 2.2f * (1f - (sp / spr) * (sp / spr)) : lvl - 0.15f + (sp - spr) * 0.3f;
                        if (h > target) h = target;
                    }

                    // the lake (a wobbly circle)
                    var lp = p - WorldLayout.LakeCenter;
                    float ld = lp.Length;
                    float ang = MathF.Atan2(lp.Z, lp.X);
                    float rr = WorldLayout.LakeRadius * (1f + 0.14f * MathF.Sin(ang * 3f + 1.3f) + 0.07f * MathF.Sin(ang * 7f));
                    if (ld < rr + 40f)
                    {
                        float target = ld < rr
                            ? hf.LakeLevel - 0.3f - 4.5f * (1f - (ld / rr) * (ld / rr))
                            : hf.LakeLevel - 0.3f + (ld - rr) * 0.12f;
                        if (h > target) h = target;
                    }
                    hf.H[iz * n + ix] = h;
                }
            });
            return hf;
        }
    }
}
