// Where the rowboats are moored (engine-free): from the seed and the generated ground (Heightfield.Pristine, not what
// plots stamped in), so every game finds the same moorings in the same order and a boat is known by its place in the
// list (Boats/BoatsFeature.cs, Net/EntitySync.cs). A boat the storm takes comes back to its mooring.
//
// One lies alongside the lake dock and one by the port's pier (where the decor used to draw a rowboat), one by the
// water nearest every town that has water near it (the sea, the lake, a river), a few along the coast and one across
// the lake. A mooring is water deep enough for the whole hull, lying alongside a bank one can step onto (dry, walkable,
// not much higher than the water), off the roads, the bridges and the railway, out of the storm; a post on the bank
// holds its rope.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Boats.Model
{
    public enum WaterKind { Lake, River, Sea }

    public sealed class Mooring
    {
        public int Index;
        /// <summary>The boat's place (its origin on the water) and its yaw (the bow along the bank).</summary>
        public P2 At;
        public float Yaw;
        /// <summary>The water's surface there.</summary>
        public float Water;
        /// <summary>Where one stands on the bank to get in (and where a post holds the rope, unless HasPost is false: at
        /// a dock or a pier the boat is tied to the boards).</summary>
        public P2 Bank;
        public bool HasPost = true;
        public WaterKind Kind;
        /// <summary>What it is near: a town's name, or the water's.</summary>
        public string Near;
    }

    public static class Moorings
    {
        /// <summary>Water at least this deep under the whole hull (and this much deeper amidships).</summary>
        const float HullDepth = Rowing.MinDepth + 0.15f, MidDepth = 0.85f;
        /// <summary>Other moorings keep this far off.</summary>
        const float Apart = 70f;
        /// <summary>How far round a town to look for water.</summary>
        const float TownReach = 240f;

        static List<Mooring> cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The moorings of the world being played (laid out once per world).</summary>
        public static List<Mooring> Get(Heightfield hf)
        {
            if (cached != null && cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        /// <summary>Lays out the moorings.</summary>
        public static List<Mooring> Find(Heightfield hf)
        {
            var list = new List<Mooring>();
            void Add(Mooring m) { m.Index = list.Count; list.Add(m); }
            if (Dock(hf) is Mooring dock) Add(dock);
            foreach (var site in WorldLayout.Sites)
                if (site.Kind == "harbour" && Harbour(hf, site) is Mooring h) Add(h);
            // by every town with water near it
            foreach (var town in WorldLayout.Towns)
            {
                var best = Best(hf, list, town.Center, TownReach, 4f, town.Center);
                if (best != null) { best.Near = town.Name; Add(best); }
            }
            // across the lake from the dock
            var lake = WorldLayout.LakeCenter;
            var far = list.Count > 0 ? lake + (lake - list[0].At).Normalized * WorldLayout.LakeRadius : lake;
            if (Best(hf, list, far, 60f, 3f, far) is Mooring across) { across.Near = Loc.N("the lake"); Add(across); }
            // along the coast, now and then
            for (float x = -WorldLayout.HalfSize + 160f; x < WorldLayout.HalfSize - 160f; x += 260f)
            {
                var at = new P2(x, WorldLayout.CoastZ(x));
                if (Best(hf, list, at, 60f, 3f, at) is Mooring m) { m.Near = WorldLayout.CoastName; Add(m); }
            }
            return list;
        }

        // ---- the set pieces (the same lines as World/WorldDecor.cs draws them by)

        /// <summary>Alongside the lake dock (WorldDecor.Dock).</summary>
        static Mooring Dock(Heightfield hf)
        {
            var site = WorldLayout.FindSite("dock");
            if (site == null) return null;
            var toLake = WorldLayout.LakeCenter - site.Center;
            var dir = toLake * (1f / toLake.Length);
            P2 shore = site.Center;
            for (float t = -14f; t < 40f; t += 0.25f)
            {
                var p = site.Center + dir * t;
                if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) { shore = p; break; }
            }
            var start = shore - dir * 2.0f;
            var end = shore + dir * 11f;
            float yaw = MathF.Atan2(-dir.X, -dir.Z);
            float len = (end - start).Length, width = 2.2f;
            var mid = (start + end) * 0.5f;
            var at = mid + Rot(width * 0.5f + 1.1f, -len * 0.5f + 3.2f, yaw);
            return new Mooring
            {
                At = at, Yaw = yaw + 0.12f, Water = hf.LakeLevel, Bank = mid + Rot(width * 0.5f - 0.5f, -len * 0.5f + 3.2f, yaw), HasPost = false,
                Kind = WaterKind.Lake, Near = "Hearthwick",
            };
        }

        /// <summary>By the port's pier (WorldDecor.Harbour): where its rowboat lay.</summary>
        static Mooring Harbour(Heightfield hf, SceneSite site)
        {
            var c = site.Center;
            float yaw = site.Yaw;
            var outDir = new P2(-MathF.Sin(yaw), -MathF.Cos(yaw));
            float shore = 0f;
            for (float t = 0; t < 60f; t += 0.5f)
            {
                var p = c + outDir * t;
                if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) { shore = t; break; }
            }
            float qz = -shore + 1.5f, z0 = qz - 1.6f;
            var town = WorldLayout.NearestTown(c);
            return new Mooring
            {
                At = c + Rot(-3.4f, z0 - 20f, yaw), Yaw = yaw + 0.08f, Water = hf.LakeLevel, Bank = c + Rot(-0.9f, z0 - 20f, yaw), HasPost = false,
                Kind = WaterKind.Sea, Near = town?.Name ?? WorldLayout.CoastName,
            };
        }

        /// <summary>(x, z) turned by yaw, as Godot's Basis(Vector3.Up, yaw) turns a vector.</summary>
        static P2 Rot(float x, float z, float yaw)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            return new P2(x * c + z * s, -x * s + z * c);
        }

        // ---- the generated ones

        /// <summary>The best mooring within reach of a point (nearest `toward`, beside a road if it can be), or null.</summary>
        static Mooring Best(Heightfield hf, List<Mooring> taken, P2 around, float reach, float step, P2 toward)
        {
            Mooring best = null;
            float bestScore = float.MaxValue;
            for (float dz = -reach; dz <= reach; dz += step)
                for (float dx = -reach; dx <= reach; dx += step)
                {
                    if (dx * dx + dz * dz > reach * reach) continue;
                    var c = new P2(around.X + dx, around.Z + dz);
                    // (a quick look first: deep water with a bank in a few metres)
                    if (Depth(hf, c.X, c.Z) < MidDepth) continue;
                    bool near = false;
                    foreach (var m in taken) if ((m.At - c).Length < Apart) { near = true; break; }
                    if (near) continue;
                    var m2 = Try(hf, c);
                    if (m2 == null) continue;
                    float road = WorldLayout.RoadEdgeDist(m2.Bank);
                    float score = (c - toward).Length + (road < 40f ? road * 0.8f : 60f);
                    if (score < bestScore) { bestScore = score; best = m2; }
                }
            return best;
        }

        /// <summary>A mooring with the boat at c, if the place will do.</summary>
        public static Mooring Try(Heightfield hf, P2 c)
        {
            if (!WorldLayout.Inside(c.X, c.Z, WorldLayout.EdgeMargin + 30f) || WorldLayout.ShoreStorm(c.X, c.Z) > 0f) return null;
            float water = WaterAt(hf, c.X, c.Z);
            if (float.IsNaN(water)) return null;
            // the nearest bank: the first dry ground in 24 directions
            float bestD = float.MaxValue; P2 dir = default;
            for (int i = 0; i < 24; i++)
            {
                float a = MathF.Tau * i / 24f;
                var d = new P2(MathF.Cos(a), MathF.Sin(a));
                for (float r = 0.5f; r <= 4.5f; r += 0.25f)
                {
                    var q = c + d * r;
                    if (!float.IsNaN(WaterAt(hf, q.X, q.Z))) continue;
                    if (r < bestD) { bestD = r; dir = d; }
                    break;
                }
            }
            if (bestD < 1.3f || bestD > 3.2f) return null;
            // the bank: where one stands to get in, dry, walkable, not far over the water, out of the storm
            var bank = c + dir * (bestD + 0.9f);
            float g = Ground(hf, bank.X, bank.Z);
            if (!float.IsNaN(WaterAt(hf, bank.X, bank.Z)) || g < water + 0.05f || g > water + 1.4f || Steep(hf, bank.X, bank.Z) > 26f) return null;
            if (WorldLayout.ShoreStorm(bank.X, bank.Z) > 0f) return null;
            // the hull: lying along the bank, deep water all under it, the same water all along (not across a weir)
            float yaw = MathF.Atan2(dir.Z, -dir.X);     // forward (-sin, -cos) runs along the bank
            var fwd = new P2(-MathF.Sin(yaw), -MathF.Cos(yaw)); var side = fwd.Right;
            for (int i = -2; i <= 2; i++)
                for (int j = -1; j <= 1; j++)
                {
                    var q = c + fwd * (i * (Rowing.HalfLen + 0.3f) / 2f) + side * (j * (Rowing.Beam * 0.5f + 0.15f));
                    float w = WaterAt(hf, q.X, q.Z);
                    if (float.IsNaN(w) || MathF.Abs(w - water) > 0.12f || w - Ground(hf, q.X, q.Z) < HullDepth) return null;
                }
            // off the roads and the bridges over the water, the railway, the lots and the set pieces
            if (WorldLayout.RoadEdgeDist(c) < 14f || WorldLayout.RoadEdgeDist(bank) < 3f || WorldLayout.RailDist(c) < 16f) return null;
            if (WorldLayout.NearestLot(bank, out float lot) != null && lot < 3f) return null;
            if (WorldLayout.PlazaEdgeDist(bank, out _) < 4f) return null;
            foreach (var s in WorldLayout.Sites) if ((s.Center - c).Length < s.Radius + 6f) return null;
            return new Mooring { At = c, Yaw = yaw, Water = water, Bank = bank, Kind = KindAt(c, water) };
        }

        static WaterKind KindAt(P2 c, float water)
        {
            if (WorldLayout.RiverDist(c) < 30f && water > 0.05f) return WaterKind.River;
            if (c.Z > WorldLayout.CoastZ(c.X) - 40f) return WaterKind.Sea;
            return (c - WorldLayout.LakeCenter).Length < WorldLayout.LakeRadius + 30f ? WaterKind.Lake : WaterKind.River;
        }

        /// <summary>How deep the water is (0 on dry ground), on the generated ground.</summary>
        public static float Depth(Heightfield hf, float x, float z)
        {
            float w = WaterAt(hf, x, z);
            return float.IsNaN(w) ? 0f : MathF.Max(0f, w - Ground(hf, x, z));
        }

        /// <summary>Heightfield.WaterAt on the generated ground.</summary>
        public static float WaterAt(Heightfield hf, float x, float z)
        {
            if (hf.Pristine.Count == 0) return hf.WaterAt(x, z);
            var p = new P2(x, z);
            float ground = Ground(hf, x, z);
            float d = WorldLayout.RiverDist(p, out var river, out float along);
            if (river != null && d < river.HalfWidthAt(along) + 1.5f)
            {
                float lvl = hf.RiverLevelAt(river, along);
                if (lvl > ground) return lvl;
            }
            foreach (var r in WorldLayout.Rivers)
                if (r.SpringRadius > 0 && (p - r.Spring).Length < r.SpringRadius + 1f && hf.SpringLevel(r) > ground) return hf.SpringLevel(r);
            if (ground < hf.LakeLevel) return hf.LakeLevel;
            return float.NaN;
        }

        /// <summary>The generated ground (not what plots stamped in).</summary>
        public static float Ground(Heightfield hf, float x, float z)
        {
            if (hf.Pristine.Count == 0) return hf.Height(x, z);
            float fx = (x + WorldLayout.HalfSize) / WorldLayout.Cell, fz = (z - WorldLayout.MinZ) / WorldLayout.Cell;
            int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
            float tx = fx - ix, tz = fz - iz;
            float S(int i, int j)
            {
                int k = Math.Clamp(j, 0, hf.NZ - 1) * hf.NX + Math.Clamp(i, 0, hf.NX - 1);
                return hf.Pristine.TryGetValue(k, out float h) ? h : hf.H[k];
            }
            float h00 = S(ix, iz), h10 = S(ix + 1, iz), h01 = S(ix, iz + 1), h11 = S(ix + 1, iz + 1);
            if (tx >= tz) return h00 + (h10 - h00) * tx + (h11 - h10) * tz;
            return h00 + (h11 - h01) * tx + (h01 - h00) * tz;
        }

        /// <summary>How steep the generated ground is, in degrees.</summary>
        public static float Steep(Heightfield hf, float x, float z)
        {
            const float e = 1f;
            float gx = (Ground(hf, x + e, z) - Ground(hf, x - e, z)) / (2 * e), gz = (Ground(hf, x, z + e) - Ground(hf, x, z - e)) / (2 * e);
            return MathF.Atan(MathF.Sqrt(gx * gx + gz * gz)) * (180f / MathF.PI);
        }
    }
}
