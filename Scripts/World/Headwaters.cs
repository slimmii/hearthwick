// Where the rivers come from (engine-free): each rises in a small lake high up in the mountains, under the cliffs, and comes
// down as a brook: narrow at first and wider as it goes, over the ledges, down the cliffs in falls with a pool dug out under
// each, down the wall and through the valley to the place where the seed's river begins (WorldLayout.Rivers). So a river
// no longer wells up full grown out of a round pond.
//
// It is laid last, on the finished ground, and keeps off whatever stands or lies there (Keeps): the seed's towns, roads,
// railway, caves, rune stones and wagons are what they were before the brooks, and only the ground along them is changed. A
// brook is a RiverPath of its own (Brook, with the river it Feeds), at the end of WorldLayout.Rivers, so all that asks for the
// rivers (RiverDist, WaterAt, the plants, the plots, the map) knows it. Its way is found from the river's end upward over the
// whole range at once (Climb): down valleys where there are any, with as little as can be to cut through; of all the ledges
// got to in that way the source is the one that is high, level and under a wall (Source). What the falls look like:
// World/BrooksFeature.cs; the water itself: Terrain.BuildWater. Tests/ModelTest -- --springs checks 30 seeds.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Hearthwick.World
{
    /// <summary>A fall of a brook: how far along it the lip and the foot are, the water's heights there, the lip's place, the
    /// way the water goes and half how wide it is.</summary>
    public readonly record struct BrookFall(float From, float To, float Top, float Bottom, P2 At, P2 Dir, float HalfWidth)
    {
        public float Drop => Top - Bottom;
        /// <summary>Where the water lands.</summary>
        public P2 Foot => At + Dir * (To - From);
    }

    public static class Headwaters
    {
        /// <summary>For the tests: leave the rivers as the seed lays them out, each in its round pond.</summary>
        public static bool Plain;
        /// <summary>What laying them found (the tests print it).</summary>
        public static string Report = "";

        /// <summary>The grid it looked round on, and what of it was kept off before there were brooks: the sled run, laid after them, goes by
        /// the same (Sledding/Model/SledRun.cs, which lets go of both).</summary>
        internal static Keeps Around;
        internal static bool[] Free;

        /// <summary>A brook's levels and widths are given every metre along it.</summary>
        public const float Step = 1f;
        const float G = 4f;
        /// <summary>Half a brook's width where it leaves its lake, how far from the river it begins to be as wide as that, and
        /// how deep it is.</summary>
        const float Narrow = 1.1f, Widen = 260f, Shallow = 0.4f;
        /// <summary>Its bed is dug at least this wide to either side: the ground is known only every two metres.</summary>
        const float LeastBed = 1.9f;
        /// <summary>The lake it rises in: its radius (its shore winds in and out by a fifth), and how deep.</summary>
        public const float TarnRadius = 12f, TarnDepth = 2.4f;
        /// <summary>The pool of a spring on a hillside, where roads or the railway bar the way to the mountains.</summary>
        const float PoolRadius = 5f, PoolDepth = 0.9f;
        /// <summary>A way dearer than this is no way (it would have to be dammed for a long stretch).</summary>
        const float TooDear = 2500f;
        /// <summary>From how much of a drop on it is a fall, and how far out from the lip the water lands.</summary>
        const float LeastFall = 2.6f, Leap = 2.4f;
        /// <summary>The rails stay at least this far above the water that goes under them.</summary>
        const float RailRoom = 2f;

        /// <summary>Takes the brooks away again (the world is about to be made anew).</summary>
        public static void Clear()
        {
            bool any = WorldLayout.Rivers.RemoveAll(r => r.Brook) > 0;
            foreach (var r in WorldLayout.Rivers) if (r.Pond > 0f)
                {
                    r.SpringRadius = r.Pond; r.Pond = 0f; any = true;
                    if (r.Whole is { } w) { r.Points.Clear(); r.Points.AddRange(w.Points); r.HalfWidth = w.HalfWidth; r.Whole = null; }
                }
            if (any) WorldLayout.IndexRivers();
        }

        /// <summary>Lays a brook in front of every river that springs from a pond, on the finished ground.</summary>
        public static void Lay(Heightfield hf)
        {
            Report = "";
            if (Plain || WorldLayout.StraightRim) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var keeps = new Keeps(hf);
            Free = (bool[])keeps.No.Clone(); Around = keeps;
            long kept = sw.ElapsedMilliseconds;
            var said = new List<string>();
            // (the river with the longest way to the mountains first: it has the least choice)
            foreach (var r in WorldLayout.Rivers.Where(r => !r.Brook && !r.Flat && r.SpringRadius > 0f).OrderByDescending(r => r.Spring.Z).ToList())
            {
                var b = Make(hf, r, keeps, out string how);
                said.Add($"{r.Name} {how}");
                if (b == null) continue;
                b.Index = WorldLayout.Rivers.Count;
                WorldLayout.Rivers.Add(b);
                keeps.Add(b);
            }
            WorldLayout.IndexRivers();
            Report = string.Join("; ", said) + $" ({kept} ms to look round, {sw.ElapsedMilliseconds - kept} ms to lay)";
        }

        // ------------------------------------------------------------------ what a brook keeps off

        /// <summary>Where players had built in a world before there were brooks in it, and how far one stays off: the ground must
        /// be the same in every game, so it cannot go by a save. (Duckspring Cottage, by the pond the Willow River sprang from.)</summary>
        static readonly (int Seed, P2 At, float R)[] Settled = { (1207, new P2(-261.75f, -429.75f), 24f) };

        /// <summary>A grid over the mountains and the valley's north: which of it a brook may not go through.</summary>
        internal sealed class Keeps
        {
            public readonly int W, D;
            public readonly float X0, Z0;
            public readonly bool[] No;
            public readonly float[] H;

            public P2 At(int c) => new(X0 + c % W * G, Z0 + c / W * G);
            public int Cell(P2 p) => Math.Clamp((int)MathF.Round((p.Z - Z0) / G), 0, D - 1) * W + Math.Clamp((int)MathF.Round((p.X - X0) / G), 0, W - 1);

            public Keeps(Heightfield hf)
            {
                X0 = -WorldLayout.HalfSize; Z0 = WorldLayout.MinZ;
                W = (int)(2 * WorldLayout.HalfSize / G) + 1;
                float south = WorldLayout.Rivers.Where(r => !r.Flat && r.SpringRadius > 0f).Select(r => r.Spring.Z).DefaultIfEmpty(-800f).Max() + 60f;
                D = (int)((south - Z0) / G) + 1;
                No = new bool[W * D]; H = new float[W * D];
                // (all of these are laid out here, before there are any brooks, so they are where they would be without them)
                var stones = Runestones.Model.RuneStones.Get(hf);
                Moonlight.Model.LilyGrove.Get(hf);
                var caves = Caves.CaveLayout.Get(hf);
                var cable = CableCar.CableLine.Get(hf);
                var finds = Trade.Model.Harvest.Places(hf);
                // (no water over the dwarves' city: WaterAt knows no height, and whoever walks down there would be swimming)
                var halls = Dwarves.Model.HallsPlan.Get(hf);
                bool OverHalls(P2 p)
                {
                    if (halls == null) return false;
                    var (cx, cz) = halls.Local(p.X, p.Z);
                    return MathF.Abs(cx) < 74f && cz > halls.HubZ - 24f && cz < Dwarves.Model.HallsPlan.End + 18f;
                }
                Parallel.For(0, D, iz =>
                {
                    for (int ix = 0; ix < W; ix++)
                    {
                        int c = iz * W + ix;
                        var p = At(c);
                        H[c] = hf.Height(p.X, p.Z);
                        No[c] = !WorldLayout.Inside(p.X, p.Z, 80f) || WorldLayout.Storm(p.X, p.Z) > 0f || WorldLayout.RoadEdgeDist(p) < 10f || WorldLayout.NearLot(p, 16f)
                            || WorldLayout.PlazaEdgeDist(p, out _) < 18f || WorldLayout.FieldAt(p, 8f) != null || WorldLayout.SiteAt(p, 8f) != null
                            || (p - WorldLayout.RanchCenter).Length < WorldLayout.RanchRadius + 14f || (p - WorldLayout.LakeCenter).Length < WorldLayout.LakeRadius * 1.3f + 20f
                            || WorldLayout.Hold?.Near(p.X, p.Z, 8f) == true || OverHalls(p);
                    }
                });
                foreach (var s in WorldLayout.Rail.Stations) Disc(s.Center, 60f);
                foreach (var pk in WorldLayout.Peaks) Disc(pk.At, 42f);
                foreach (var s in stones) Disc(s.At, 11f);
                foreach (var t in Trade.Model.TraderSpots.Get(hf)) Disc(t.At, 12f);
                foreach (var s in Friends.Model.Shops.Get(hf)) Disc(s.At, 12f);
                if (Carriages.Model.CarriageYard.Get(hf) is { } yard) Disc(yard.At, 16f);
                foreach (var h in Cliffs.Herds(hf)) Disc(h.At, h.Radius + 10f);
                foreach (var b in finds.Bushes) Disc(b.At, 5f);
                foreach (var p in finds.Woods) Disc(p, 5f);
                // (the edelweiss stands up to 4 m round its place, and the brook's banks cut into a slope farther than its water)
                foreach (var p in finds.Summits.Concat(finds.Ledges)) Disc(p, 22f);
                if (cable != null) { foreach (var (c, r) in cable.Footprints()) Disc(c, r + 12f); foreach (var (c, r) in cable.Clearings()) Disc(c, r + 6f); }
                foreach (var (c, r) in caves.Clearings()) Disc(c, r + 10f);
                foreach (var (seed, at, r) in Settled) if (seed == WorldLayout.Seed) Disc(at, r);
                foreach (var cave in caves.Caves)
                {
                    foreach (var room in cave.Rooms) Disc(room.At, MathF.Max(room.RU, room.RV) + 10f);
                    foreach (var t in cave.Tunnels) foreach (var q in t.Path) Disc(new P2(q.X, q.Z), t.HalfWidth + 9f);
                }
            }

            public void Disc(P2 p, float r)
            {
                int x0 = Math.Max(0, (int)MathF.Floor((p.X - r - X0) / G)), x1 = Math.Min(W - 1, (int)MathF.Ceiling((p.X + r - X0) / G));
                int z0 = Math.Max(0, (int)MathF.Floor((p.Z - r - Z0) / G)), z1 = Math.Min(D - 1, (int)MathF.Ceiling((p.Z + r - Z0) / G));
                for (int iz = z0; iz <= z1; iz++)
                    for (int ix = x0; ix <= x1; ix++)
                        if ((At(iz * W + ix) - p).Length <= r) No[iz * W + ix] = true;
            }

            /// <summary>No other brook near this one.</summary>
            public void Add(RiverPath b) { foreach (var p in b.Points) Disc(p, 60f); }
        }

        // ------------------------------------------------------------------ the way up

        /// <summary>From a river's first point up over all the ground a brook may come down: what it costs from every place (a
        /// metre is 1; a metre of ground to cut through because it rises on the way down is dear), and by way of which.</summary>
        static float[] Climb(Heightfield hf, RiverPath river, Keeps k, float level, out int[] by)
        {
            int n = k.W * k.D;
            var cost = new float[n];
            var from = by = new int[n];
            Array.Fill(cost, float.MaxValue); Array.Fill(from, -1);
            var spring = river.Spring;
            var down = WorldLayout.PolyDir(river.Points, 4f);
            int start = k.Cell(spring);
            var q = new PriorityQueue<int, float>();
            cost[start] = 0f; q.Enqueue(start, 0f);
            while (q.TryDequeue(out int a, out float ca))
            {
                if (ca > cost[a]) continue;
                int ax = a % k.W, az = a / k.W;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int bx = ax + dx, bz = az + dz;
                        if (bx < 0 || bz < 0 || bx >= k.W || bz >= k.D) continue;
                        int b = bz * k.W + bx;
                        if (k.No[b]) continue;
                        var p = k.At(b);
                        var off = p - spring;
                        float len = G * (dx != 0 && dz != 0 ? 1.41421f : 1f), away = off.Length;
                        // (from behind the river's beginning, never alongside a river)
                        if (away < 60f ? off.Dot(down) > 0.25f * away : WorldLayout.RiverDist(p) < 50f) continue;
                        // (ground under the river's own water would have to be dammed)
                        float h = k.H[b], c = len * (0.75f + 0.5f * Noise.Value(p.X / 34f, p.Z / 34f, WorldLayout.Seed + 411));
                        if (h < level + 0.6f) c += (level + 0.6f - h) * 14f * len / G;
                        float cut = MathF.Max(k.H[a], level + 0.6f) - MathF.Max(h, level + 0.6f);
                        if (cut > 0f) c += cut * 16f;
                        // under the railway only where there is room between the rails and the river's level, and straight across
                        float rail = WorldLayout.RailDist(p, out float along);
                        if (rail < 14f)
                        {
                            if (hf.RailAt(along) - RailRoom < level + 0.02f * away + 0.1f) continue;
                            c += len * 9f;
                        }
                        float nb = ca + c;
                        if (nb < cost[b]) { cost[b] = nb; from[b] = a; q.Enqueue(b, nb); }
                    }
            }
            return cost;
        }

        /// <summary>The place to rise in: a level ledge in the mountains with a wall over it, high, and not too far round.</summary>
        static int Source(Heightfield hf, Keeps k, float[] cost)
        {
            var best = new (float Score, int Cell)[k.D];
            Parallel.For(0, k.D, iz =>
            {
                best[iz] = (float.MinValue, -1);
                for (int c = iz * k.W; c < (iz + 1) * k.W; c++)
                {
                    if (cost[c] > TooDear) continue;
                    var p = k.At(c);
                    if (WorldLayout.MountainFront(p.X) - p.Z < 90f || k.H[c] < 45f) continue;
                    float lo = float.MaxValue, hi = float.MinValue, wall = 0f;
                    bool free = true;
                    for (int i = 0; i < 12 && free; i++)
                    {
                        var d = new P2(MathF.Cos(i * MathF.Tau / 12f), MathF.Sin(i * MathF.Tau / 12f));
                        foreach (float r in new[] { 6f, TarnRadius + 1f })
                        {
                            var o = p + d * r;
                            float h = hf.Height(o.X, o.Z);
                            lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                            free &= !k.No[k.Cell(o)];
                        }
                        var far = p + d * 46f;
                        wall = MathF.Max(wall, hf.Height(far.X, far.Z) - k.H[c]);
                    }
                    if (!free || hi - lo > 9f) continue;
                    float score = MathF.Min(k.H[c], 170f) + 0.8f * MathF.Min(wall, 35f) - 3f * (hi - lo) - 0.055f * cost[c];
                    if (score > best[iz].Score) best[iz] = (score, c);
                }
            });
            return best.MaxBy(b => b.Score).Cell;
        }

        /// <summary>Where no way leads into the mountains: the highest hillside in the valley that one does lead to.</summary>
        static int Hillside(Heightfield hf, Keeps k, float[] cost, float level)
        {
            float most = level + 1.2f;
            int best = -1;
            for (int c = 0; c < cost.Length; c++)
            {
                if (cost[c] < 45f || cost[c] > 700f) continue;
                var p = k.At(c);
                float score = k.H[c] - 0.006f * cost[c];
                if (score <= most || WorldLayout.Into(p.X, p.Z) > -20f || hf.Steepness(p.X, p.Z) > 24f) continue;
                bool free = true;
                for (int i = 0; i < 8 && free; i++) free = !k.No[k.Cell(p + new P2(MathF.Cos(i * MathF.PI / 4f), MathF.Sin(i * MathF.PI / 4f)) * (PoolRadius + 3f))];
                if (free) { most = score; best = c; }
            }
            return best;
        }

        // ------------------------------------------------------------------ a brook

        static RiverPath Make(Heightfield hf, RiverPath river, Keeps k, out string how)
        {
            float end = hf.SpringLevel(river);
            var pond = river.Spring;
            var cost = Climb(hf, river, k, end, out var by);
            int c = Source(hf, k, cost);
            bool hill = c < 0;
            if (hill) c = Hillside(hf, k, cost, end);
            if (c < 0) { how = "KEEPS ITS POND (no way up from it)"; return null; }
            float price = cost[c];
            var way = new List<P2>();
            for (; c >= 0; c = by[c]) way.Add(k.At(c));
            way[^1] = river.Spring;
            var pts = WorldLayout.Resample(WorldLayout.Chaikin(WorldLayout.Simplify(way, 2.5f), 3), 3f);
            // (it winds a little everywhere, but where it goes under the railway)
            var bent = new List<P2>(pts);
            for (int i = 1; i < pts.Count - 1; i++)
            {
                float s = i * 3f, ends = MathF.Min(1f, MathF.Min(s - 14f, (pts.Count - 1 - i) * 3f) / 14f);
                if (ends <= 0f) continue;
                ends *= Noise.Smooth(9f, 22f, WorldLayout.RailDist(pts[i], out _)) * Noise.Smooth(14f, 26f, WorldLayout.RoadEdgeDist(pts[i])) * (WorldLayout.NearLot(pts[i], 24f) ? 0f : 1f);
                bent[i] = pts[i] + (pts[i + 1] - pts[i - 1]).Normalized.Right * (ends * 6.5f * Noise.Fbm(s / 21f, river.Spring.X, WorldLayout.Seed + 413, 2));
            }
            pts = bent;
            pts[^1] = river.Spring;
            // the river's own first stretch, as far as that comes down steeply, is the brook's as well
            int steep = Steep(hf, river);
            if (steep > 0)
            {
                float upTo = steep * Heightfield.RiverStep;
                river.Whole = (new List<P2>(river.Points), river.HalfWidth);
                var rest = new List<P2> { WorldLayout.PolyAt(river.Points, upTo) };
                for (float s = 3f; s < upTo - 1.5f; s += 3f) pts.Add(WorldLayout.PolyAt(river.Points, s));
                pts.Add(rest[0]);
                WorldLayout.PolyDist(rest[0], river.Points, out float cutAt);
                float run = 0f;
                for (int i = 1; i < river.Points.Count; i++) { run += (river.Points[i] - river.Points[i - 1]).Length; if (run > cutAt + 0.5f) rest.Add(river.Points[i]); }
                float half = river.HalfWidthAt(upTo);
                river.Points.Clear(); river.Points.AddRange(rest);
                river.HalfWidth = half;
                hf.RiverLevels[river.Index] = hf.RiverLevels[river.Index][steep..];
                end = hf.RiverLevels[river.Index][0];
            }
            var b = new RiverPath
            {
                Name = river.Name, Brook = true, Feeds = river, Points = pts, HalfWidth = Narrow, MouthHalfWidth = river.HalfWidth, Depth = 1.1f, SpringRadius = hill ? PoolRadius : TarnRadius,
                LevelStep = Step, Length = WorldLayout.PolyLength(pts),
            };
            // the pond the river sprang from is filled in again
            foreach (var (i, (before, after)) in hf.PondDug) if (hf.H[i] == after && (new P2(Heightfield.WorldX(i % hf.NX), Heightfield.WorldZ(i / hf.NX)) - pond).Length < river.SpringRadius + 24f) hf.H[i] = before;
            river.Pond = river.SpringRadius; river.SpringRadius = 0f;

            var levels = Profile(hf, b, end, out var rails, out float cut);
            hf.RiverLevels.Add(levels);
            Dig(hf, b, levels);
            Open(hf, river);
            foreach (var (from, to) in rails) hf.RailBridges.Add((from, to));
            WorldLayout.IndexRivers();
            how = $"{(hill ? "ON A HILLSIDE " : "")}rises {levels[0]:0} m up at ({b.Spring.X:0}, {b.Spring.Z:0}), {b.Length:0} m of brook, {b.Falls.Count} falls ({string.Join(" ", b.Falls.Select(f => $"{f.Drop:0}"))}), cut {cut:0.0} m, cost {price:0}{(rails.Count > 0 ? $", under the railway {rails.Count}x" : "")}";
            return b;
        }

        /// <summary>How many of its levels a river still comes down steeply from its first point on (over 6 in 100), as far as nothing
        /// that is laid out lies beside it.</summary>
        static int Steep(Heightfield hf, RiverPath r)
        {
            var lv = hf.RiverLevels[r.Index];
            int n = 0;
            for (int i = 0; i + 4 < lv.Length && i * Heightfield.RiverStep < 160f; i++)
            {
                var p = WorldLayout.PolyAt(r.Points, i * Heightfield.RiverStep);
                if (WorldLayout.RoadEdgeDist(p) < 26f || WorldLayout.NearLot(p, 26f) || WorldLayout.RailDist(p, out _) < 26f || WorldLayout.PlazaEdgeDist(p, out _) < 26f || WorldLayout.FieldAt(p, 20f) != null) break;
                if (lv[i] - lv[i + 4] > 0.06f * 4f * Heightfield.RiverStep) n = i + 4;
            }
            return n;
        }

        /// <summary>The water's level every metre: a little under the ground, never rising on the way down, under the railway with
        /// room to spare, and at the river's own level at its end. Where it drops down a cliff it falls: level to the edge, and
        /// from there straight down to what the cliff's foot is, with a pool under it (so the fall stands back in the rock).</summary>
        static float[] Profile(Heightfield hf, RiverPath b, float end, out List<(float, float)> rails, out float cut)
        {
            int n = (int)MathF.Ceiling(b.Length / Step) + 1;
            var ground = new float[n]; var lv = new float[n]; var wide = new float[n];
            rails = new List<(float, float)>();
            var at = new P2[n];
            for (int i = 0; i < n; i++)
            {
                at[i] = WorldLayout.PolyAt(b.Points, i * Step);
                var side = WorldLayout.PolyDir(b.Points, i * Step).Right;
                ground[i] = MathF.Min(hf.Height(at[i].X, at[i].Z), MathF.Min(hf.Height(at[i].X + side.X, at[i].Z + side.Z), hf.Height(at[i].X - side.X, at[i].Z - side.Z)));
            }
            // the lake: about as high as the lower part of the ground round it (the rest of its shore is a bank)
            var round = new List<float>();
            for (int i = 0; i < 24; i++) for (float r = 3f; r <= b.SpringRadius + 1f; r += 3f) round.Add(hf.Height(b.Spring.X + MathF.Cos(i * MathF.Tau / 24f) * r, b.Spring.Z + MathF.Sin(i * MathF.Tau / 24f) * r));
            round.Sort();
            float level = round[round.Count / 3] - 0.3f;
            int tarn = (int)(b.SpringRadius / Step) + 2;
            // (and no higher than where the brook leaves it, or it would leave it over a step)
            float outlet = level;
            for (int i = tarn; i < Math.Min(n, tarn + 6); i++) outlet = MathF.Min(outlet, ground[i] - 0.35f);
            level = MathF.Max(outlet, level - 2f);
            cut = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > tarn) level = MathF.Min(level, ground[i] - 0.4f);
                float rail = WorldLayout.RailDist(at[i], out float along);
                if (rail < 7f) level = MathF.Min(level, hf.RailAt(along) - RailRoom);
                float l = MathF.Max(level, end);
                lv[i] = l;
                cut = MathF.Max(cut, ground[i] - l);
            }
            // (a gentle fall to the river's level over the last stretch)
            for (int i = Math.Max(0, n - 40); i < n; i++) lv[i] = end + (lv[i] - end) * Noise.Smooth(n - 1, n - 40, i);
            // how wide: like a brook, wider toward the river; a little of its own everywhere
            // (it stays a rill down all of the steep part, and widens in the valley: spring water, not yet a river)
            float river = b.MouthHalfWidth, widen = b.Feeds.Whole != null ? 34f : Widen;
            for (int i = 0; i < n; i++)
            {
                float s = i * Step, w = Narrow + (river - Narrow) * Noise.Smooth(MathF.Max(0f, b.Length - widen), b.Length, s) + 0.4f * MathF.Min(1f, s / 500f);
                wide[i] = Math.Clamp(w * (1f + 0.3f * Noise.Fbm(s / 23f, b.Spring.X, WorldLayout.Seed + 412, 2)), 0.9f, MathF.Max(river, w));
                wide[i] += (river - wide[i]) * Noise.Smooth(b.Length - 14f, b.Length, s);
            }
            // the falls: wherever it goes down steeper than one in one
            for (int i = tarn; i < n - 24; i++)
            {
                if (lv[i] - lv[i + 2] < 1.6f * Step) continue;
                int j = i + 2;
                while (j < n - 14 && (lv[j] - lv[j + 2] > 1.3f * Step || (j + 5 < n && lv[j] - lv[j + 5] > 3.6f * Step))) j++;
                float top = lv[i], bottom = lv[j], drop = top - bottom;
                if (drop < LeastFall) { i = j; continue; }
                float leap = MathF.Min(Leap + 0.05f * drop, 3.4f), pool = Math.Clamp(1.4f + 0.06f * drop, 1.6f, 2.8f);
                int foot = i + (int)MathF.Round(leap / Step);
                for (int m = i + 1; m <= j; m++) lv[m] = m >= foot ? bottom : top + (bottom - top) * (m - i) / (foot - i);
                float half = wide[i];
                // (the pool: widest a little way out from where the water lands)
                for (int m = foot - 1; m < Math.Min(n - 14, foot + (int)(pool * 2.6f)); m++)
                {
                    float u = (m - foot - pool * 0.7f) / (pool * 1.9f);
                    wide[m] = MathF.Max(wide[m], pool * MathF.Sqrt(MathF.Max(0f, 1f - u * u)));
                }
                b.Falls.Add(new BrookFall(i * Step, foot * Step, top, bottom, at[i], (at[Math.Min(n - 1, foot)] - at[i]).Normalized, half));
                i = Math.Max(j, foot) - 1;
            }
            // where it only runs steep it comes down in steps: a small fall, and a pool as far as the next
            bool Falls(int i, int j) { foreach (var f in b.Falls) if (f.From < j + 3f && f.To > i - 3f) return true; return false; }
            for (int i = tarn + 3; i < n - 26; i++)
            {
                if (lv[i] - lv[i + 10] < 1.7f || lv[i] - lv[i + 3] < 0.3f) continue;
                int j = i + 4 + (int)(7f * MathF.Pow(Noise.Hash(i, (int)b.Spring.Z, WorldLayout.Seed + 414), 1.5f));
                float top = lv[i], bottom = lv[j], drop = top - bottom;
                if (drop < 0.8f || Falls(i, j)) continue;
                int foot = i + (drop > 2.5f ? 2 : 1);
                for (int m = i + 1; m <= j; m++) lv[m] = bottom;
                b.Falls.Add(new BrookFall(i * Step, foot * Step, top, bottom, at[i], (at[Math.Min(n - 1, foot + 1)] - at[i]).Normalized, wide[i]));
                for (int m = foot; m < j - 1; m++) wide[m] = MathF.Max(wide[m], wide[m] + 0.5f * MathF.Sin(MathF.PI * (m - foot) / (j - 1f - foot)));
                i = j - 1;
            }
            b.Falls.Sort((p, q) => p.From.CompareTo(q.From));
            b.Widths = wide;
            // the railway goes over it on a bridge, from bank to bank
            for (int i = 1; i < n - 1; i++)
            {
                float d = WorldLayout.RailDist(at[i], out float along);
                if (d > 1.5f || d > WorldLayout.RailDist(at[i - 1]) || d >= WorldLayout.RailDist(at[i + 1])) continue;
                if (hf.OnRailBridge(along)) continue;
                float half = wide[i] + MathF.Max(0f, hf.RailAt(along) - Heightfield.RailBedDrop - lv[i]) / Bank + 1.5f;
                rails.Add((along - half, along + half));
                i += 8;
            }
            return lv;
        }

        /// <summary>The river's own bed over its first stretch, which its pond lay over (under the mountains' wall it was not dug
        /// out all the way).</summary>
        static void Open(Heightfield hf, RiverPath river)
        {
            const float reach = 50f;
            var c = river.Spring;
            for (int iz = hf.SampleZ(c.Z - reach); iz <= hf.SampleZ(c.Z + reach); iz++)
                for (int ix = hf.SampleX(c.X - reach); ix <= hf.SampleX(c.X + reach); ix++)
                {
                    var p = new P2(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
                    float d = WorldLayout.PolyDist(p, river.Points, out float along), w = river.HalfWidthAt(along);
                    if (along <= 0f || along > reach || d > w + 8f) continue;
                    float l = hf.RiverLevelAt(river, along);
                    float bed = d < w ? l - river.Depth * (1f - d / w * (d / w)) - 0.15f : l - 0.15f + (d - w) * RockBank;
                    ref float h = ref hf.H[iz * hf.NX + ix];
                    if (h > bed) h += (bed - h) * Noise.Smooth(reach, reach - 12f, along);
                }
        }

        /// <summary>How much a brook's bank rises per metre in the valley, in the mountains and round the pool of a fall.</summary>
        const float Bank = 0.5f, RockBank = 0.68f, FallBank = 2.4f;

        /// <summary>Digs the brook's bed, its lake and its pools, and gives it a bank where the ground beside it lies lower.</summary>
        static void Dig(Heightfield hf, RiverPath b, float[] lv)
        {
            var idx = new SegIndex(40f, -WorldLayout.MinZ);
            idx.Add(0, b.Points);
            // (how steep the banks are, and how deep the water is)
            var bank = new float[lv.Length]; var deep = new float[lv.Length]; var edgeOff = new float[lv.Length];
            for (int i = 0; i < lv.Length; i++)
            {
                var p = WorldLayout.PolyAt(b.Points, i * Step);
                bank[i] = Bank + (RockBank - Bank) * Noise.Smooth(-6f, 10f, WorldLayout.MountainFront(p.X) - p.Z);
                deep[i] = Shallow + (b.Feeds.Depth - Shallow) * Noise.Smooth(b.Length - 60f, b.Length, i * Step);
            }
            foreach (var f in b.Falls)
                for (int i = (int)f.From; i < Math.Min(lv.Length, (int)f.To + 30); i++)
                {
                    float k = Noise.Smooth(f.To + 30f, f.To + 8f, i) * Noise.Smooth(5f, 12f, f.Drop);
                    bank[i] = MathF.Max(bank[i], bank[i] + (FallBank - bank[i]) * k);
                    if (i <= f.To + 2f && f.Drop > 7f) edgeOff[i] = 1f;
                    if (i >= f.To - 1f) deep[i] = MathF.Max(deep[i], Shallow + 0.3f * Noise.Smooth(f.To + 16f, f.To + 6f, i));
                }
            float V(float[] a, float s) { float u = Math.Clamp(s / Step, 0f, a.Length - 1.001f); int i = (int)u; return a[i] + (a[i + 1] - a[i]) * (u - i); }
            int z0 = hf.SampleZ(b.Points.Min(p => p.Z) - 42f), z1 = hf.SampleZ(b.Points.Max(p => p.Z) + 42f);
            Parallel.For(z0, z1 + 1, iz =>
            {
                for (int ix = 0; ix < hf.NX; ix++)
                {
                    var p = new P2(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
                    if (!idx.Nearest(p, out float d, out _, out float along)) continue;
                    // (past its end the river's own bed begins)
                    if (along > b.Length - 0.05f) continue;
                    ref float h = ref hf.H[iz * hf.NX + ix];
                    // (the railway's bed is left alone but under its bridge)
                    if (WorldLayout.RailSide(p, out float rail, out float at, out _) && rail < Railway.BedHalfWidth + 1.5f && !hf.OnRailBridge(at)
                        && !(d < V(b.Widths, along) + 3f)) continue;
                    float l = V(lv, along), w = MathF.Max(LeastBed, V(b.Widths, along)), dp = V(deep, along), rise = V(bank, along);
                    // (gentle beside the water, but it is no valley: farther off it leaves a cliff standing)
                    float bed = d < w ? l - dp * (1f - d / w * (d / w)) - 0.15f : l - 0.15f + (d - w) * rise + MathF.Max(0f, d - w - 12f) * 1.8f;
                    if (h > bed) h = bed;
                    else if (d > w)
                    {
                        // a bank where the ground falls away beside it (not where it goes down a cliff)
                        // (farther off a wall of rock, or it would bury the ledges under it)
                        float edge = l + 0.4f - MathF.Max(0f, d - w - 2.4f) * 0.55f - MathF.Max(0f, d - w - 9f) * 1.6f;
                        edge = MathF.Min(edge, bed + 0.3f);
                        if (edge > h) h += (edge - h) * (V(edgeOff, along) > 0f ? Noise.Smooth(3.2f, 1.6f, edge - h) : 1f);
                    }
                    else h = MathF.Max(h, l - dp - 0.15f);
                }
            });
            // the lake it rises in: its shore winds, the lower side of it is a bank of rubble, open where the brook leaves
            var c = b.Spring;
            for (int iz = hf.SampleZ(c.Z - 34f); iz <= hf.SampleZ(c.Z + 34f); iz++)
                for (int ix = hf.SampleX(c.X - 34f); ix <= hf.SampleX(c.X + 34f); ix++)
                {
                    var p = new P2(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
                    float d = (p - c).Length, r = TarnShore(b, p);
                    if (d > r + 20f) continue;
                    ref float h = ref hf.H[iz * hf.NX + ix];
                    float l = lv[0], bed = d < r ? l - 0.15f - (b.SpringRadius < TarnRadius ? PoolDepth : TarnDepth) * (1f - d / r * (d / r)) : l - 0.15f + (d - r) * RockBank;
                    // (where the brook leaves it its bed goes on under the shore)
                    bool near = idx.Nearest(p, out float off, out _, out float s) && s > r * 0.6f;
                    if (h > bed) h = bed;
                    else if (d <= r) { if (!near || off > MathF.Max(LeastBed, V(b.Widths, s))) h = bed; }
                    else if (!near || off > V(b.Widths, s) + 3f)
                    {
                        float edge = MathF.Min(bed, l + 0.6f - MathF.Max(0f, d - r - 3f) * 0.6f);
                        if (edge > h) h = edge;
                    }
                }
        }

        /// <summary>How far from the middle of a brook's lake its shore is toward p.</summary>
        public static float TarnShore(RiverPath b, P2 p)
        {
            var o = p - b.Spring;
            float a = MathF.Atan2(o.Z, o.X), t = b.Spring.X;
            return b.SpringRadius * (0.86f + 0.12f * MathF.Sin(a * 2f + t) + 0.08f * MathF.Sin(a * 3f + t * 1.7f) + 0.04f * MathF.Sin(a * 7f + t * 2.3f));
        }
    }
}
