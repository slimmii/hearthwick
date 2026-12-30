// Where the fish are (engine-free). Nobody simulates them: which fish swims where is a function of the world's seed, the
// day and the time of day, and where it is along its round a function of the shared clock, so every game of a
// multiplayer world sees the same shadows in the same places without a word over the network (as with the northern
// lights). The water is cut into cells; each has a couple of slots, and a slot holds one fish at a time: its home (deep
// enough water somewhere in the cell), a species that lives in that kind of water at this time of day, a size, and a
// slow loop round its home, laid along the roomiest stretch of water (so a river's fish swim up and down it).
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Fishing
{
    /// <summary>One fish's place in the world: its cell and slot.</summary>
    public readonly record struct FishKey(int Cx, int Cz, int Slot)
    {
        /// <summary>As one number (for the network): 0 is no fish.</summary>
        public int Code => 1 + ((Cx + 512) | ((Cz + 512) << 10) | (Slot << 20));
        public static FishKey? FromCode(int code)
        {
            if (code <= 0) return null;
            code -= 1;
            return new FishKey((code & 1023) - 512, ((code >> 10) & 1023) - 512, (code >> 20) & 7);
        }
    }

    /// <summary>A fish in the water: who it is and the loop it swims.</summary>
    public sealed class SwimFish
    {
        public FishKey Key;
        public FishSpecies Species;
        public float Cm;
        public Waters Water;
        public bool Snowy;
        public float HomeX, HomeZ;
        // the loop: home + u * Ru * sin(W1 t + P1) + v * Rv * sin(W2 t + P2), u along the roomiest stretch, v across it
        public float Ux, Uz, Ru, Rv, W1, W2, P1, P2;

        /// <summary>Where it is at a time (seconds of the shared clock) and the yaw it swims at (a yaw of y faces (-sin y, -cos y)).</summary>
        public (float X, float Z, float Yaw) At(double t)
        {
            double a = W1 * t + P1, b = W2 * t + P2;
            float sa = (float)Math.Sin(a), sb = (float)Math.Sin(b), ca = (float)Math.Cos(a), cb = (float)Math.Cos(b);
            float x = HomeX + Ux * Ru * sa - Uz * Rv * sb, z = HomeZ + Uz * Ru * sa + Ux * Rv * sb;
            float dx = Ux * Ru * W1 * ca - Uz * Rv * W2 * cb, dz = Uz * Ru * W1 * ca + Ux * Rv * W2 * cb;
            return (x, z, MathF.Atan2(-dx, -dz));
        }
    }

    public static class FishSchool
    {
        /// <summary>The side of a cell (metres), and how many fish one can hold.</summary>
        public const float Cell = 14f;
        public const int Slots = 2;
        /// <summary>A fish's home needs this much water over the ground; its loop keeps to water at least MinDepth deep.</summary>
        public const float HomeDepth = 0.6f, MinDepth = 0.4f;

        /// <summary>Water the heightfield does not know of, because it is drawn on the ground: the village's duck pond
        /// (World/WorldDecor.cs). A pool always has its fish.</summary>
        public readonly record struct Pool(float X, float Z, float Radius, float Lift)
        {
            public float Level(Heightfield hf) => hf.Height(X, Z) + Lift;
        }

        static Pool[] pools;
        public static Pool[] Pools
        {
            get
            {
                if (pools == null)
                {
                    var c = WorldLayout.FindSite("duck_pond")?.Center;
                    pools = c is P2 p ? new[] { new Pool(p.X, p.Z, WorldLayout.DuckPondRadius, WorldLayout.DuckPondLift) } : Array.Empty<Pool>();
                }
                return pools;
            }
        }

        static bool InPool(float x, float z, out Pool pool, out float inside)
        {
            foreach (var p in Pools)
            {
                float dx = x - p.X, dz = z - p.Z, d2 = dx * dx + dz * dz;
                if (d2 < p.Radius * p.Radius) { pool = p; inside = p.Radius - MathF.Sqrt(d2); return true; }
            }
            pool = default; inside = 0f;
            return false;
        }

        /// <summary>The water's surface at a point (NaN on land): the heightfield's waters and the pools.</summary>
        public static float Surface(Heightfield hf, float x, float z)
        {
            float w = hf.WaterAt(x, z);
            if (!float.IsNaN(w)) return w;
            return InPool(x, z, out var pool, out _) ? pool.Level(hf) : float.NaN;
        }

        /// <summary>How deep the water is at a point (0 on land). A pool is a shallow bowl.</summary>
        public static float Depth(Heightfield hf, float x, float z)
        {
            float w = hf.WaterAt(x, z);
            if (!float.IsNaN(w)) return MathF.Max(0f, w - hf.Height(x, z));
            return InPool(x, z, out _, out float inside) ? MathF.Min(0.7f, inside * 0.5f) : 0f;
        }

        /// <summary>What kind of water a point is in (None on land): the sea south of the coast, a river along its bed,
        /// Mirror Lake, and every other water a pond (the duck pond, the springs).</summary>
        public static Waters KindAt(Heightfield hf, float x, float z)
        {
            if (float.IsNaN(hf.WaterAt(x, z))) return InPool(x, z, out _, out _) ? Waters.Pond : Waters.None;
            if (WorldLayout.CoastDist(x, z) < 12f) return Waters.Sea;
            var p = new P2(x, z);
            float d = WorldLayout.RiverDist(p, out var river, out float along);
            if (river != null && d < river.HalfWidthAt(along) + 1.5f)
            {
                // (the pool a river springs from is a pond)
                if (river.SpringRadius > 0 && (p - river.Spring).Length < river.SpringRadius + 1f) return Waters.Pond;
                // (a brook high up is only a rill: no fish)
                return river.Brook && river.HalfWidthAt(along) < 2.6f ? Waters.None : Waters.River;
            }
            if ((p - WorldLayout.LakeCenter).Length < WorldLayout.LakeRadius + 25f) return Waters.Lake;
            return Waters.Pond;
        }

        /// <summary>What the water at a point is called, as the journal writes it ("Mirror Lake", "Willow River", "the sea").</summary>
        public static string NameAt(Heightfield hf, float x, float z)
        {
            var p = new P2(x, z);
            switch (KindAt(hf, x, z))
            {
                case Waters.Sea: return "the sea";
                case Waters.Lake: return "Mirror Lake";
                case Waters.River:
                    WorldLayout.RiverDist(p, out var river, out _);
                    return river?.Name ?? "a river";
                case Waters.Pond:
                    if (InPool(x, z, out _, out _)) return "the duck pond";
                    foreach (var r in WorldLayout.Rivers)
                        if (r.SpringRadius > 0 && (p - r.Spring).Length < r.SpringRadius + 2f) return "the spring of " + r.Name;
                    return "a pond";
            }
            return WorldLayout.RegionAt(p);
        }

        public static bool Snowy(float x, float z) => WorldLayout.Snow(x, z) > 0.5f;

        /// <summary>How full a water is: the chance that a slot holds a fish.</summary>
        static float Density(Waters w) => w switch { Waters.Pond => 0.95f, Waters.River => 0.8f, Waters.Lake => 0.6f, Waters.Sea => 0.55f, _ => 0f };

        /// <summary>The stock changes with the day and the time of day (dawn, day, dusk, night).</summary>
        public static int Period(int day, float hour) => day * 4 + FishKinds.Band(hour);

        public static (int Cx, int Cz) CellOf(float x, float z) => ((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell));

        /// <summary>Every slot of the cells within r of a point.</summary>
        public static IEnumerable<FishKey> Near(float x, float z, float r)
        {
            var (x0, z0) = CellOf(x - r, z - r);
            var (x1, z1) = CellOf(x + r, z + r);
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                    for (int s = 0; s < Slots; s++) yield return new FishKey(cx, cz, s);
        }

        static uint Hash(int seed, int a, int b, int c, int d)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h = (h ^ (uint)a) * 0x85EBCA6Bu; h ^= h >> 13;
                h = (h ^ (uint)b) * 0xC2B2AE35u; h ^= h >> 16;
                h = (h ^ (uint)c) * 0x27D4EB2Fu; h ^= h >> 15;
                h = (h ^ (uint)d) * 0x165667B1u; h ^= h >> 13;
                h *= 0x9E3779B1u; h ^= h >> 16;
                return h;
            }
        }

        /// <summary>0..1 from a hash and a counter.</summary>
        static float Roll(uint h, int n)
        {
            unchecked
            {
                uint v = (h + (uint)n * 0x9E3779B9u) * 0x85EBCA6Bu;
                v ^= v >> 15; v *= 0xC2B2AE35u; v ^= v >> 16;
                return (v >> 8) / 16777216f;
            }
        }

        /// <summary>How far the water stays deep enough from a point along a direction (up to max).</summary>
        static float Room(Heightfield hf, float x, float z, float dx, float dz, float max)
        {
            const float step = 0.75f;
            float d = 0f;
            while (d + step <= max && Depth(hf, x + dx * (d + step), z + dz * (d + step)) >= MinDepth) d += step;
            return d;
        }

        /// <summary>The fish of a slot at a time (null: none there now). The same for everyone who asks.</summary>
        public static SwimFish Make(Heightfield hf, int seed, FishKey key, int day, float hour)
        {
            uint h = Hash(seed, key.Cx, key.Cz, key.Slot, 0);
            // a home: in the cell's pool if it has one, else deep enough water somewhere in the cell
            float hx = 0, hz = 0; bool found = false, pooled = false;
            foreach (var p in Pools)
            {
                if (CellOf(p.X, p.Z) != (key.Cx, key.Cz)) continue;
                float a = Roll(h, 30) * MathF.Tau, d = MathF.Sqrt(Roll(h, 31)) * MathF.Max(0f, p.Radius - 2f);
                hx = p.X + MathF.Cos(a) * d; hz = p.Z + MathF.Sin(a) * d;
                found = pooled = true;
                break;
            }
            for (int i = 0; i < 6 && !found; i++)
            {
                hx = (key.Cx + Roll(h, i * 2 + 1)) * Cell; hz = (key.Cz + Roll(h, i * 2 + 2)) * Cell;
                found = Depth(hf, hx, hz) >= HomeDepth;
            }
            if (!found) return null;
            var water = KindAt(hf, hx, hz);
            if (water == Waters.None || (!pooled && Roll(h, 20) > Density(water))) return null;
            bool snowy = Snowy(hx, hz);
            // who lives here now
            uint hp = Hash(seed, key.Cx, key.Cz, key.Slot, Period(day, hour) + 1);
            var species = FishKinds.Pick(water, snowy, FishKinds.TimeOf(hour), Roll(hp, 1));
            if (species == null) return null;
            var f = new SwimFish
            {
                Key = key, Species = species, Cm = FishKinds.Size(species, Roll(hp, 2)), Water = water, Snowy = snowy, HomeX = hx, HomeZ = hz,
            };
            // its loop: along the roomiest of four axes, and what room there is across it
            float best = -1f; int bestAxis = 0;
            var room = new float[4];
            for (int a = 0; a < 4; a++)
            {
                float ang = a * MathF.PI / 4f, dx = MathF.Cos(ang), dz = MathF.Sin(ang);
                room[a] = MathF.Min(Room(hf, hx, hz, dx, dz, 6f), Room(hf, hx, hz, -dx, -dz, 6f));
                if (room[a] > best) { best = room[a]; bestAxis = a; }
            }
            float axis = bestAxis * MathF.PI / 4f;
            f.Ux = MathF.Cos(axis); f.Uz = MathF.Sin(axis);
            f.Ru = Math.Clamp(best * 0.85f, 0.3f, 5.5f) * (0.6f + 0.4f * Roll(h, 21));
            f.Rv = Math.Clamp(room[(bestAxis + 2) % 4] * 0.7f, 0.2f, 3f) * (0.5f + 0.5f * Roll(h, 22));
            // the big ones take their time
            float big = (f.Cm - species.MinCm) / MathF.Max(1f, species.MaxCm - species.MinCm);
            float pace = 1f - 0.3f * big;
            f.W1 = (0.10f + 0.12f * Roll(h, 23)) * pace * (Roll(h, 27) < 0.5f ? -1f : 1f);
            f.W2 = (0.13f + 0.17f * Roll(h, 24)) * pace;
            f.P1 = Roll(h, 25) * MathF.Tau; f.P2 = Roll(h, 26) * MathF.Tau;
            return f;
        }
    }
}
