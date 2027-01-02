// The whole world as a coarse grid (Cell metres) of how dear it is to walk, for an agent's long way somewhere (docs/agents.md):
// from the generated heights and the layout only, engine-free, so it is built off the main thread. What it does not know
// (houses, fences, trees, rocks) the fine plan sees as the agent comes to it (Agents/Navigator.cs).
//   blocked: out of the world, in the storm at its edge, in the mountains (they are climbed, not walked), too steep;
//   dear: deep water (swum), a lot (houses: rather go round by the road), a fence or a wall running through (there may
//   be a gate, or not), rough slopes;
//   cheap: roads and plazas.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hearthwick.World;

namespace Hearthwick.Agents.Model
{
    public sealed class CoarseMap
    {
        public const float Cell = 4f;
        /// <summary>Steeper than this (degrees, over a cell) is not walked.</summary>
        public const float MaxSlope = 40f;
        public const float Road = 0.7f, Swim = 2.6f, Wade = 1.3f, InLot = 2.5f, Fenced = 6f;
        public readonly int W, H;
        readonly float[] cost;
        readonly Heightfield hf;

        /// <summary>The map of this ground; fences: points along the fences, hedges and walls the world plan put up.</summary>
        public CoarseMap(Heightfield hf, IEnumerable<(float X, float Z)> fences = null)
        {
            this.hf = hf;
            W = (int)MathF.Ceiling(2f * WorldLayout.HalfSize / Cell);
            H = (int)MathF.Ceiling((WorldLayout.MaxZ - WorldLayout.MinZ) / Cell);
            cost = new float[W * H];
            Parallel.For(0, H, z => { for (int x = 0; x < W; x++) cost[z * W + x] = Compute(x, z); });
            if (fences != null)
                foreach (var (fx, fz) in fences)
                {
                    int k = IZ(fz) * W + IX(fx);
                    if (cost[k] >= 0f) cost[k] = MathF.Max(cost[k], Fenced);
                }
        }

        public float X(int ix) => -WorldLayout.HalfSize + (ix + 0.5f) * Cell;
        public float Z(int iz) => WorldLayout.MinZ + (iz + 0.5f) * Cell;
        public int IX(float x) => Math.Clamp((int)MathF.Floor((x + WorldLayout.HalfSize) / Cell), 0, W - 1);
        public int IZ(float z) => Math.Clamp((int)MathF.Floor((z - WorldLayout.MinZ) / Cell), 0, H - 1);

        public float Cost(int x, int z) => x < 0 || z < 0 || x >= W || z >= H ? -1f : cost[z * W + x];

        /// <summary>Works out the cells of a stretch of ground again (a plot's pad was stamped or lifted).</summary>
        public void Refresh(float x0, float z0, float x1, float z1)
        {
            for (int z = IZ(z0) - 1; z <= IZ(z1) + 1; z++)
                for (int x = IX(x0) - 1; x <= IX(x1) + 1; x++)
                    if (x >= 0 && z >= 0 && x < W && z < H) cost[z * W + x] = Compute(x, z);
        }

        float Compute(int ix, int iz)
        {
            float x = X(ix), z = Z(iz);
            if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 2f)) return -1f;
            if (WorldLayout.Storm(x, z) > 0.12f) return -1f;
            if (WorldLayout.Into(x, z) > -1f) return -1f;
            // (nobody gets up the sled run on foot, and who steps on it slides)
            if (Hearthwick.Sledding.Model.SledRun.Slips(x, z)) return -1f;
            float h = hf.Height(x, z);
            float steep = 0f;
            const float e = Cell * 0.5f;
            foreach (var (dx, dz) in new[] { (e, 0f), (-e, 0f), (0f, e), (0f, -e) })
            {
                float d = MathF.Abs(hf.Height(x + dx, z + dz) - h) / e;
                steep = MathF.Max(steep, d);
            }
            // the steepest triangle in the cell, too (a short bank the four samples step over)
            steep = MathF.Max(steep, MathF.Tan(hf.Steepness(x, z) * MathF.PI / 180f) * 0.8f);
            float deg = MathF.Atan(steep) * 180f / MathF.PI;
            float water = hf.WaterAt(x, z);
            float depth = float.IsNaN(water) ? 0f : water - h;
            if (deg > MaxSlope && depth < 1f) return -1f;
            var p = new P2(x, z);
            // (a town's wall: nobody walks through it but by its gates, whose cells stay open)
            if (TownWall.All.Count > 0 && Walled(p)) return -1f;
            float c = 1f + MathF.Max(0f, deg - 12f) / 28f;
            if (depth > 0.9f) c = Swim;
            else if (depth > 0.2f) c = MathF.Max(c, Wade);
            else if (WorldLayout.RoadEdgeDist(p) < 0.5f || WorldLayout.PlazaEdgeDist(p, out _) < 0f) c = Math.Min(c, Road);
            else if (WorldLayout.NearestLot(p, out float ld) != null && ld < 0.5f) c = MathF.Max(c, InLot);
            return c;
        }

        /// <summary>Is the way through a cell shut by a wall? By a gate the cells its road runs through are open.</summary>
        static bool Walled(P2 p)
        {
            foreach (var w in TownWall.All)
            {
                if (w.Dist(p, 2.4f, false) > 2.2f) continue;
                bool open = false;
                foreach (var g in w.Posts) if (g.Gate && g.Local(p) is var l && MathF.Abs(l.X) <= 2.9f && MathF.Abs(l.Z) < 9f) { open = true; break; }
                if (!open) return true;
            }
            return false;
        }

        /// <summary>The nearest walkable cell to (x, z) within r cells, or (-1, -1).</summary>
        public (int X, int Z) Walkable(float x, float z, int r = 12)
        {
            int cx = IX(x), cz = IZ(z);
            (int, int) best = (-1, -1);
            float bd = float.MaxValue;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (Cost(nx, nz) < 0f) continue;
                    float d = dx * dx + dz * dz;
                    if (d < bd) { bd = d; best = (nx, nz); }
                }
            return best;
        }

        /// <summary>The way from a to b as world points (x, z), smoothed; reached false when b cannot be walked to (the
        /// way ends as near to it as it gets). Null: a is nowhere near walkable ground.</summary>
        /// <summary>extra(x, z): a walker's own surcharge on top (where it found no way through before), or null.</summary>
        public List<P2> Route(P2 a, P2 b, out bool reached, Func<int, int, float> extra = null)
        {
            reached = false;
            var s = Walkable(a.X, a.Z);
            var g = Walkable(b.X, b.Z, 40);
            if (s.X < 0) return null;
            if (g.X < 0) g = (IX(b.X), IZ(b.Z));
            Func<int, int, float> c = extra == null ? Cost : (x, z) => { float v = Cost(x, z); return v < 0f ? v : v + extra(x, z); };
            var cells = GridRoute.Find(W, H, s, g, c, null, Road, 600_000, out reached);
            if (cells == null) return null;
            // (the goal cell found stands for the goal only when it is the cell the goal is in)
            if (reached && (g.X != IX(b.X) || g.Z != IZ(b.Z))) reached = false;
            cells = GridRoute.Smooth(cells, c, null, 24);
            var pts = new List<P2>();
            foreach (var (x, z) in cells) pts.Add(new P2(X(x), Z(z)));
            if (pts.Count > 0) pts[0] = a;
            if (reached) pts[^1] = b;
            return pts;
        }
    }
}
