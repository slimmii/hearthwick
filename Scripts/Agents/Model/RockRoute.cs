// The way to a place in the mountains, on foot and hand over hand (docs/agents.md, Jobs: climb_to): over the heights a cell at a time, by how
// long it takes a player who knows the way, with the breath a climber has. Rock costs breath by the metre, a ledge one can stand on gives
// it back (World/Cliffs.cs), so a way is only a way if no stretch of rock is longer than a breath. Down a cliff one lets oneself drop.
// In the valley it goes by the walkers' own map (CoarseMap). Engine-free: worked out off the main thread, checked on many seeds by
// Tests/ModelTest (--wayup).
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Agents.Model
{
    public sealed class RockRoute
    {
        /// <summary>A point of the way. Rock: held on to, not stood on. Valley: on the walkers' map. Need: the breath the rock from here on takes
        /// till one can stand again. Left: seconds from here to the end.</summary>
        public readonly record struct Step(P2 At, float Y, bool Rock, bool Valley, float Need, float Left);

        /// <summary>Steeper than this one climbs; gentler than Stand one gets one's breath back (a little under what the body does, to be safe).</summary>
        public const float Walk = 44f, Stand = 41f;
        /// <summary>What of a full breath a way may ask for between two ledges, and how much dearer it reckons a metre of rock than it is.</summary>
        public const float Breath = 94f, Dear = 1.12f;
        const float Run = 5.6f, Fastest = Run / CoarseMap.Road;

        readonly Heightfield hf;
        readonly CoarseMap map;
        readonly Func<float, float, bool> blocked;
        readonly Func<float, float, float> extra;
        const float C = WorldLayout.Cell;

        /// <summary>blocked(x, z): something stands there (walls, houses, a cave's mouth); extra(x, z): seconds on top of a cell, where one was held
        /// up before (or null).</summary>
        public RockRoute(Heightfield hf, CoarseMap map, Func<float, float, bool> blocked = null, Func<float, float, float> extra = null)
        {
            this.hf = hf; this.map = map; this.blocked = blocked ?? Stands; this.extra = extra;
        }

        /// <summary>What the seed has put up that one neither walks through nor climbs: both castles, the cable car's stations and towers, the caves' mouths.</summary>
        public static bool Stands(float x, float z) =>
            Caves.Caverns.Covered(x, z) || Dwarves.Model.HoldPlan.Current?.Built(x, z) == true || Nereids.Model.PalacePlan.Current?.Built(x, z) == true || CableCar.CableLine.Current?.Blocks(new P2(x, z), 0.5f) == true;

        // ---- the window of the world that is looked at, a cell of the heights each

        int x0, z0, w, d;
        float[] mid, steep, cost;   // (steep: NaN not looked at yet; cost: seconds a metre walked, below 0 blocked)
        bool[] valley, slips;       // (slips: on the sled run, which one does not get up on foot)
        float[] had;                // the most breath one has come by with, -1 never
        struct Label { public int Cell, From; public float Time, Breath; }
        readonly List<Label> labels = new();
        readonly PriorityQueue<int, float> open = new();
        P2 fromP, toP;

        void Window(float ax, float az, float bx, float bz)
        {
            int nx = hf.NX - 1, nz = hf.NZ - 1;
            x0 = Math.Clamp((int)((ax + WorldLayout.HalfSize) / C), 0, nx - 1); int x1 = Math.Clamp((int)((bx + WorldLayout.HalfSize) / C), 0, nx - 1);
            z0 = Math.Clamp((int)((az - WorldLayout.MinZ) / C), 0, nz - 1); int z1 = Math.Clamp((int)((bz - WorldLayout.MinZ) / C), 0, nz - 1);
            w = x1 - x0 + 1; d = z1 - z0 + 1;
            mid = new float[w * d]; steep = new float[w * d]; cost = new float[w * d]; had = new float[w * d]; valley = new bool[w * d]; slips = new bool[w * d];
            Array.Fill(steep, float.NaN); Array.Fill(had, -1f);
            labels.Clear(); open.Clear();
        }

        int Cell(P2 p) => Math.Clamp((int)MathF.Floor((p.Z - WorldLayout.MinZ) / C) - z0, 0, d - 1) * w + Math.Clamp((int)MathF.Floor((p.X + WorldLayout.HalfSize) / C) - x0, 0, w - 1);
        P2 At(int i) => new(-WorldLayout.HalfSize + (x0 + i % w + 0.5f) * C, WorldLayout.MinZ + (z0 + i / w + 0.5f) * C);

        void Look(int i)
        {
            int ix = x0 + i % w, iz = z0 + i / w;
            var p = At(i);
            float h00 = hf.Sample(ix, iz), h10 = hf.Sample(ix + 1, iz), h01 = hf.Sample(ix, iz + 1), h11 = hf.Sample(ix + 1, iz + 1);
            float a = MathF.Sqrt((h10 - h00) * (h10 - h00) + (h11 - h10) * (h11 - h10)) / C, b = MathF.Sqrt((h11 - h01) * (h11 - h01) + (h01 - h00) * (h01 - h00)) / C;
            float deg = MathF.Atan(MathF.Max(a, b)) * (180f / MathF.PI);
            steep[i] = deg;
            mid[i] = (h00 + h10 + h01 + h11) * 0.25f;
            // (the ends themselves are never blocked: one stands there, or wants to)
            bool end = (p - fromP).Length < 3f || (p - toP).Length < 3f;
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 1f) || !end && (WorldLayout.Storm(p.X, p.Z) > 0.12f || blocked(p.X, p.Z))) { cost[i] = -1f; return; }
            float c = (1f + MathF.Max(0f, deg - 15f) / 40f) / Run;
            float water = hf.WaterAt(p.X, p.Z), deep = float.IsNaN(water) ? 0f : water - mid[i];
            if (deep > 0.9f) { c = 1f / 2.4f; steep[i] = 0f; mid[i] = water - 0.6f; }
            else if (deep > 0.3f) c *= 1.4f;
            if (WorldLayout.Into(p.X, p.Z) < -1f && map != null)
            {
                float m = map.Cost(map.IX(p.X), map.IZ(p.Z));
                // (what the walkers' map does not know a way over may still be climbed)
                if (m >= 0f && steep[i] <= Walk) { c = m / Run; valley[i] = true; }
            }
            slips[i] = Hearthwick.Sledding.Model.SledRun.Slips(p.X, p.Z);
            if (extra != null) c += extra(p.X, p.Z) / C;
            cost[i] = c;
        }

        void Add(int cell, int from, float time, float breath, bool guided)
        {
            if (breath <= had[cell] + 2f && had[cell] >= 0f) return;
            labels.Add(new Label { Cell = cell, From = from, Time = time, Breath = breath });
            open.Enqueue(labels.Count - 1, time + (guided ? (At(cell) - toP).Length / Fastest : 0f));
        }

        /// <summary>Takes the next label that is worth it, and opens the cells round it. -1: there are no more.</summary>
        int Next(bool guided, float till)
        {
            while (open.TryDequeue(out int n, out _))
            {
                var l = labels[n];
                if (l.Time > till) return -1;
                int i = l.Cell;
                if (had[i] >= 0f && l.Breath <= had[i] + 2f) continue;
                had[i] = l.Breath;
                int ix = i % w, iz = i / w;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int jx = ix + dx, jz = iz + dz;
                        if (jx < 0 || jz < 0 || jx >= w || jz >= d) continue;
                        int j = jz * w + jx;
                        if (float.IsNaN(steep[j])) Look(j);
                        if (cost[j] < 0f) continue;
                        // (no cutting the corner of a wall)
                        if (dx != 0 && dz != 0)
                        {
                            int e = iz * w + jx, f = jz * w + ix;
                            if (float.IsNaN(steep[e])) Look(e);
                            if (float.IsNaN(steep[f])) Look(f);
                            if (cost[e] < 0f || cost[f] < 0f) continue;
                        }
                        if (slips[j] && mid[j] > mid[i] + 0.02f) continue;
                        float run = C * (dx != 0 && dz != 0 ? 1.41421356f : 1f), dh = mid[j] - mid[i], len = MathF.Sqrt(run * run + dh * dh);
                        // (half of the way is on this cell, half on the next)
                        float rock = (steep[i] > Walk ? 0.5f : 0f) + (steep[j] > Walk ? 0.5f : 0f), left = l.Breath, time;
                        if (dh < -0.5f * run && rock > 0f) time = 0.6f + len / 6f + run * (cost[i] + cost[j]) * 0.5f;   // (down it one drops)
                        else
                        {
                            left -= Cliffs.PerMetre * Dear * len * rock;
                            if (left < 0f) continue;
                            time = run * (1f - rock) * (cost[i] + cost[j]) * 0.5f + len * rock / Cliffs.Speed;
                            if (extra != null) time += rock * extra(At(j).X, At(j).Z);
                        }
                        if (steep[j] <= Stand && left < Breath)
                        {
                            // (what is short of a full one one gets back here, standing; little is got back on the way)
                            time += Cliffs.RegainAfter + (Breath - left) / Cliffs.Regain;
                            left = Breath;
                        }
                        Add(j, n, l.Time + time, left, guided);
                    }
                return n;
            }
            return -1;
        }

        /// <summary>The quickest way from one place to another with so much breath to begin with; null: there is none. It is looked for in the
        /// country round both first, then wider.</summary>
        public List<Step> Find(P2 from, P2 to, float within, float breath = Cliffs.Stamina)
        {
            foreach (float round in new[] { 220f, 700f })
            {
                Window(MathF.Min(from.X, to.X) - round, MathF.Min(from.Z, to.Z) - round, MathF.Max(from.X, to.X) + round, MathF.Max(from.Z, to.Z) + round);
                fromP = from; toP = to;
                int s = Cell(from), g = Cell(to);
                Look(s); Look(g);
                if (cost[s] < 0f) cost[s] = 1f / Run;
                Add(s, -1, 0f, MathF.Min(breath, Breath), true);
                for (int n; (n = Next(true, float.MaxValue)) >= 0;)
                {
                    // (near enough is near enough only where one can stand, and on its own level)
                    int c = labels[n].Cell;
                    if (c != g && !((At(c) - to).Length <= within - 1f && steep[c] <= Stand && MathF.Abs(mid[c] - hf.Height(to.X, to.Z)) < 2f)) continue;
                    return Path(n);
                }
            }
            return null;
        }

        List<Step> Path(int n)
        {
            var l = new List<Step>();
            float end = labels[n].Time, need = 0f;
            for (int k = n; k >= 0; k = labels[k].From)
            {
                int c = labels[k].Cell;
                bool rock = steep[c] > Walk;
                if (steep[c] <= Stand) need = 0f;
                var p = At(c);
                l.Add(new Step(p, mid[c], rock, valley[c], need, end - labels[k].Time));
                // (what the step up to here takes)
                if (labels[k].From is >= 0 and int b)
                {
                    int cb = labels[b].Cell;
                    float run = (p - At(cb)).Length, dh = mid[c] - mid[cb], r = (rock ? 0.5f : 0f) + (steep[cb] > Walk ? 0.5f : 0f);
                    if (!(dh < -0.5f * run && r > 0f)) need += Cliffs.PerMetre * Dear * MathF.Sqrt(run * run + dh * dh) * r;
                }
            }
            l.Reverse();
            return l;
        }

        /// <summary>Everywhere one can stand that is got to within so many seconds: where, how high, how long it takes.</summary>
        public List<(P2 At, float Y, float Time)> Round(P2 from, float seconds, float breath = Cliffs.Stamina)
        {
            float r = seconds * Fastest;
            Window(from.X - r, from.Z - r, from.X + r, from.Z + r);
            fromP = toP = from;
            int s = Cell(from);
            Look(s);
            if (cost[s] < 0f) cost[s] = 1f / Run;
            Add(s, -1, 0f, MathF.Min(breath, Breath), false);
            var l = new List<(P2, float, float)>();
            var seen = new HashSet<int>();
            for (int n; (n = Next(false, seconds)) >= 0;)
            {
                int c = labels[n].Cell;
                if (steep[c] <= Stand && seen.Add(c)) l.Add((At(c), mid[c], labels[n].Time));
            }
            return l;
        }
    }
}
