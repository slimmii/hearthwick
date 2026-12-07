// A* on a grid, engine-free (docs/agents.md): how an agent finds its way (Agents/Navigator.cs plans with it twice: once
// over the whole world on a coarse grid of the heights, CoarseMap, then a few dozen metres at a time on a fine grid that
// looks at what really stands there). Eight neighbours, no cutting corners past a blocked cell; when the goal cannot be
// reached the route goes to the cell nearest to it that can (Reached false), so the walker gets as close as there is.
using System;
using System.Collections.Generic;

namespace Hearthwick.Agents.Model
{
    public static class GridRoute
    {
        /// <summary>A route from start to goal over a w x h grid. cost(x, z): how dear a cell is to cross (per cell
        /// length; below 0 blocked), at least minCost. step(x0, z0, x1, z1): may one go between these two neighbours
        /// (null: always). At most maxExpand cells are looked at. Returns the cells from start to the end, or null when the
        /// start itself is blocked.</summary>
        public static List<(int X, int Z)> Find(int w, int h, (int X, int Z) start, (int X, int Z) goal, Func<int, int, float> cost,
            Func<int, int, int, int, bool> step, float minCost, int maxExpand, out bool reached)
        {
            var s = new Search(w, h, start, goal, cost, step, minCost, maxExpand);
            s.Run(int.MaxValue);
            reached = s.Reached;
            return s.Path;
        }

        /// <summary>Find a bit at a time (a walker that plans while the game runs: Run a few hundred cells a frame until
        /// it says it is done, then Path and Reached are the route).</summary>
        public sealed class Search
        {
            readonly int w, h, maxExpand, s, goalKey;
            readonly (int X, int Z) goal;
            readonly Func<int, int, float> cost;
            readonly Func<int, int, int, int, bool> step;
            readonly float minCost;
            readonly Dictionary<int, float> g = new();
            readonly Dictionary<int, int> from = new();
            readonly HashSet<int> closed = new();
            readonly Dictionary<int, float> costs = new();
            readonly PriorityQueue<int, float> open = new();
            int best, expanded;
            float bestH;
            public bool Done { get; private set; }
            public bool Reached { get; private set; }
            public List<(int X, int Z)> Path { get; private set; }

            public Search(int w, int h, (int X, int Z) start, (int X, int Z) goal, Func<int, int, float> cost,
                Func<int, int, int, int, bool> step, float minCost, int maxExpand)
            {
                this.w = w; this.h = h; this.cost = cost; this.step = step; this.minCost = minCost; this.maxExpand = maxExpand;
                if (!In(w, h, start) || cost(start.X, start.Z) < 0f) { Done = true; return; }
                this.goal = (Math.Clamp(goal.X, 0, w - 1), Math.Clamp(goal.Z, 0, h - 1));
                s = Key(start.X, start.Z); goalKey = Key(this.goal.X, this.goal.Z);
                g[s] = 0f;
                open.Enqueue(s, H(start.X, start.Z));
                best = s;
                bestH = H(start.X, start.Z);
            }

            int Key(int x, int z) => z * w + x;

            float Cost(int x, int z)
            {
                int k = Key(x, z);
                if (!costs.TryGetValue(k, out float c)) costs[k] = c = cost(x, z);
                return c;
            }

            float H(int x, int z)
            {
                int dx = Math.Abs(x - goal.X), dz = Math.Abs(z - goal.Z);
                return (Math.Max(dx, dz) + 0.41421356f * Math.Min(dx, dz)) * minCost;
            }

            /// <summary>Looks at up to `cells` more cells; true when the search is over (Path is set).</summary>
            public bool Run(int cells)
            {
                if (Done) return true;
                for (int n = 0; n < cells; n++)
                {
                    if (open.Count == 0 || expanded >= maxExpand) { Finish(); return true; }
                    int k = open.Dequeue();
                    if (!closed.Add(k)) continue;
                    expanded++;
                    int x = k % w, z = k / w;
                    float hk = H(x, z);
                    if (hk < bestH) { bestH = hk; best = k; }
                    if (k == goalKey) { Reached = true; best = k; Finish(); return true; }
                    float gk = g[k];
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0) continue;
                            int nx = x + dx, nz = z + dz;
                            if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                            int nk = Key(nx, nz);
                            if (closed.Contains(nk)) continue;
                            float c = Cost(nx, nz);
                            if (c < 0f) continue;
                            bool diag = dx != 0 && dz != 0;
                            // (no squeezing diagonally between two blocked cells)
                            if (diag && (Cost(x + dx, z) < 0f || Cost(x, z + dz) < 0f)) continue;
                            if (step != null && !step(x, z, nx, nz)) continue;
                            float ng = gk + (c + Cost(x, z)) * 0.5f * (diag ? 1.41421356f : 1f);
                            if (g.TryGetValue(nk, out float old) && old <= ng) continue;
                            g[nk] = ng;
                            from[nk] = k;
                            open.Enqueue(nk, ng + H(nx, nz));
                        }
                }
                return false;
            }

            void Finish()
            {
                Done = true;
                var path = new List<(int X, int Z)>();
                for (int k = best; ; k = from[k])
                {
                    path.Add((k % w, k / w));
                    if (k == s || !from.ContainsKey(k)) break;
                }
                path.Reverse();
                Path = path;
            }
        }

        static bool In(int w, int h, (int X, int Z) c) => c.X >= 0 && c.Z >= 0 && c.X < w && c.Z < h;

        /// <summary>The route with the cells in between left out wherever the way between two kept cells is clear (every
        /// cell on the line between them passable and stepped onto from the one before). The first and last cells stay.</summary>
        public static List<(int X, int Z)> Smooth(List<(int X, int Z)> path, Func<int, int, float> cost, Func<int, int, int, int, bool> step, int maxSkip = 40)
        {
            if (path == null || path.Count <= 2) return path;
            var o = new List<(int X, int Z)> { path[0] };
            int i = 0;
            while (i < path.Count - 1)
            {
                int j = Math.Min(path.Count - 1, i + maxSkip);
                while (j > i + 1 && !Clear(path[i], path[j], cost, step)) j--;
                o.Add(path[j]);
                i = j;
            }
            return o;
        }

        /// <summary>Is the straight line between two cells passable (supercover: every cell it touches)?</summary>
        public static bool Clear((int X, int Z) a, (int X, int Z) b, Func<int, int, float> cost, Func<int, int, int, int, bool> step)
        {
            int x = a.X, z = a.Z;
            int dx = Math.Abs(b.X - a.X), dz = Math.Abs(b.Z - a.Z);
            int sx = Math.Sign(b.X - a.X), sz = Math.Sign(b.Z - a.Z);
            float baseCost = cost(x, z);
            int err = dx - dz;
            int px = x, pz = z;
            for (int n = 0; n < dx + dz + 2; n++)
            {
                if (x == b.X && z == b.Z) return true;
                int e2 = 2 * err;
                if (e2 > -dz && e2 < dx)
                {
                    // the line passes a corner: both cells beside it must be open
                    if (cost(x + sx, z) < 0f || cost(x, z + sz) < 0f) return false;
                    err -= dz; err += dx; x += sx; z += sz;
                }
                else if (e2 > -dz) { err -= dz; x += sx; }
                else { err += dx; z += sz; }
                float c = cost(x, z);
                // (a straight line through dearer ground than where it starts is not a shortcut: water, a lot)
                if (c < 0f || c > baseCost * 1.6f + 0.01f) return false;
                if (step != null && !step(px, pz, x, z)) return false;
                px = x; pz = z;
            }
            return true;
        }
    }
}
