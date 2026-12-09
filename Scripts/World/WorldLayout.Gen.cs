// The generated part of the world map (everything around the authored village of Hearthwick), a pure function of the
// seed:
//   1. rivers: the lake's outlet to the sea, and rivers that spring from ponds in the northern hills and wind down the
//      low ground to the coast (a path search over a coarse height grid, then smoothed and given meanders);
//   2. towns: a port on the coast and three inland towns spread around Hearthwick on flat, dry ground, each with a
//      cobbled plaza, a high street and a cross street (axis-aligned, so lots stay in quarter turns), lots along both
//      sides of them and a mix of ready-made houses (a tavern, a bakery, a smithy, cottages...) with a few lots left
//      empty for the player;
//   3. a railway station at the edge of every town (Hearthwick too) on a straight stretch, and the railway: one loop
//      from station to station, routed around houses, fields, water and steep ground, then smoothed into curves;
//   4. country roads between the towns (a spanning tree and one extra link) and a road from every station into town;
//   5. farm fields around the new towns, and the port's harbour and lighthouse;
//   6. livestock: pig pens (Hearthwick's, most villages', some farms') and pastures for sheep and cows around the farms
//      and along the country roads, fitted in last between everything else.
// Engine-free (the tests generate it too).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.World
{
    public static partial class WorldLayout
    {
        // ------------------------------------------------------------------ a coarse height grid to plan on

        sealed class Probe
        {
            public const float G = 8f;
            public static readonly int N = (int)(2 * HalfSize / G) + 1;
            public readonly float[] H = new float[N * N];
            /// <summary>1 sea, 2 lake, 4 river (with a margin).</summary>
            public readonly byte[] Water = new byte[N * N];

            public Probe()
            {
                System.Threading.Tasks.Parallel.For(0, N, j =>
                {
                    for (int i = 0; i < N; i++)
                    {
                        float x = X(i), z = X(j);
                        H[j * N + i] = WorldGen.BaseHeight(x, z);
                        if (H[j * N + i] < 0.4f) Water[j * N + i] |= 1;
                        if (InLake(new P2(x, z), 12f)) Water[j * N + i] |= 2;
                    }
                });
            }

            public static float X(int i) => -HalfSize + i * G;
            public static int I(float x) => Math.Clamp((int)MathF.Round((x + HalfSize) / G), 0, N - 1);
            public int Cell(P2 p) => I(p.Z) * N + I(p.X);
            public P2 At(int c) => new(X(c % N), X(c / N));
            public float HeightAt(P2 p) => H[Cell(p)];

            /// <summary>Marks the cells within r of a polyline as river.</summary>
            public void MarkRiver(List<P2> pts, float r)
            {
                float len = PolyLength(pts);
                for (float s = 0; s <= len; s += G * 0.5f)
                {
                    var p = PolyAt(pts, s);
                    int i0 = I(p.X - r), i1 = I(p.X + r), j0 = I(p.Z - r), j1 = I(p.Z + r);
                    for (int j = j0; j <= j1; j++)
                        for (int i = i0; i <= i1; i++)
                            if ((new P2(X(i), X(j)) - p).Length <= r) Water[j * N + i] |= 4;
                }
            }

            static readonly (int X, int Z)[] Octant = { (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1) };

            static int OctantOf(P2 d) => ((int)MathF.Round(MathF.Atan2(d.Z, d.X) / (MathF.PI / 4f)) % 8 + 8) % 8;

            /// <summary>A path that leaves `from` heading fromDir and arrives at `to` heading toDir, turning at most 45 degrees
            /// at a time, only after StraightSteps straight steps, paying turnCost per turn: no hairpins, for the railway.</summary>
            public List<P2> RouteDirected(P2 from, P2 fromDir, P2 to, P2 toDir, float turnCost, Func<int, int, float, float> cost)
            {
                const int K = StraightSteps + 1;
                int s = Cell(from), g = Cell(to), ds = OctantOf(fromDir), dg = OctantOf(toDir);
                int states = N * N * 8 * K;
                var dist = new float[states];
                var prev = new int[states];
                var done = new bool[states];
                Array.Fill(dist, float.PositiveInfinity);
                var open = new PriorityQueue<int, float>();
                int s0 = (s * 8 + ds) * K;
                dist[s0] = 0; prev[s0] = -1;
                open.Enqueue(s0, (At(s) - to).Length);
                int found = -1;
                while (open.TryDequeue(out int st, out _))
                {
                    if (done[st]) continue;
                    done[st] = true;
                    int k = st % K, cd = st / K, c = cd / 8, d = cd % 8;
                    if (c == g && d == dg) { found = st; break; }
                    int ci = c % N, cj = c / N;
                    for (int t = -1; t <= 1; t++)
                    {
                        if (t != 0 && k < StraightSteps) continue;
                        int nd = (d + t + 8) % 8;
                        int ni = ci + Octant[nd].X, nj = cj + Octant[nd].Z;
                        if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue;
                        int nb = nj * N + ni, nk = t != 0 ? 0 : Math.Min(k + 1, StraightSteps), ns = (nb * 8 + nd) * K + nk;
                        if (done[ns]) continue;
                        float len = (nd & 1) == 1 ? G * 1.41421f : G;
                        float sc = cost(c, nb, len);
                        if (float.IsPositiveInfinity(sc)) continue;
                        float nv = dist[st] + sc + (t != 0 ? turnCost : 0f);
                        if (nv < dist[ns]) { dist[ns] = nv; prev[ns] = st; open.Enqueue(ns, nv + (At(nb) - to).Length); }
                    }
                }
                if (found < 0) return null;
                var path = new List<P2>();
                for (int st = found; st >= 0; st = prev[st]) path.Add(At(st / K / 8));
                path.Reverse();
                path[0] = from; path[^1] = to;
                return path;
            }

            const int StraightSteps = 3;

            /// <summary>The lowest-cost path between two points (8-neighbour A*); cost(from, to, len) is +inf where blocked.
            /// goal: any cell that satisfies it ends the search (null: the cell of `to`).</summary>
            public List<P2> Route(P2 from, P2 to, Func<int, int, float, float> cost, Func<int, bool> goal = null, Func<int, float> heuristic = null)
            {
                int s = Cell(from), g = Cell(to);
                var dist = new float[N * N];
                var prev = new int[N * N];
                var done = new bool[N * N];
                Array.Fill(dist, float.PositiveInfinity);
                heuristic ??= c => (At(c) - to).Length;
                goal ??= c => c == g;
                var open = new PriorityQueue<int, float>();
                dist[s] = 0; prev[s] = -1;
                open.Enqueue(s, heuristic(s));
                int found = -1;
                while (open.TryDequeue(out int c, out _))
                {
                    if (done[c]) continue;
                    done[c] = true;
                    if (goal(c)) { found = c; break; }
                    int ci = c % N, cj = c / N;
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int ni = ci + di, nj = cj + dj;
                            if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue;
                            int nb = nj * N + ni;
                            if (done[nb]) continue;
                            float len = di != 0 && dj != 0 ? G * 1.41421f : G;
                            float sc = cost(c, nb, len);
                            if (float.IsPositiveInfinity(sc)) continue;
                            float nd = dist[c] + sc;
                            if (nd < dist[nb]) { dist[nb] = nd; prev[nb] = c; open.Enqueue(nb, nd + heuristic(nb)); }
                        }
                }
                if (found < 0) return null;
                var path = new List<P2>();
                for (int c = found; c >= 0; c = prev[c]) path.Add(At(c));
                path.Reverse();
                path[0] = from;
                if (found == g) path[^1] = to;
                return path;
            }
        }

        static bool InLake(P2 p, float margin)
        {
            var lp = p - LakeCenter;
            float ang = MathF.Atan2(lp.Z, lp.X);
            float rr = LakeRadius * (1f + 0.14f * MathF.Sin(ang * 3f + 1.3f) + 0.07f * MathF.Sin(ang * 7f));
            return lp.Length < rr + margin;
        }

        // ------------------------------------------------------------------ polyline helpers

        static List<P2> Resample(List<P2> pts, float step, bool closed = false)
        {
            var src = new List<P2>(pts);
            if (closed) src.Add(pts[0]);
            float len = PolyLength(src);
            int n = Math.Max(1, (int)MathF.Round(len / step));
            var o = new List<P2>();
            for (int i = 0; i <= n; i++)
            {
                if (closed && i == n) break;
                o.Add(PolyAt(src, len * i / n));
            }
            return o;
        }

        static List<P2> Chaikin(List<P2> pts, int iterations)
        {
            var p = pts;
            for (int k = 0; k < iterations; k++)
            {
                var o = new List<P2> { p[0] };
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    o.Add(p[i] * 0.75f + p[i + 1] * 0.25f);
                    o.Add(p[i] * 0.25f + p[i + 1] * 0.75f);
                }
                o.Add(p[^1]);
                p = o;
            }
            return p;
        }

        static List<P2> Simplify(List<P2> pts, float tol)
        {
            if (pts.Count < 3) return new List<P2>(pts);
            var keep = new bool[pts.Count];
            keep[0] = keep[^1] = true;
            var stack = new Stack<(int, int)>();
            stack.Push((0, pts.Count - 1));
            while (stack.Count > 0)
            {
                var (a, b) = stack.Pop();
                float best = 0; int bi = -1;
                for (int i = a + 1; i < b; i++)
                {
                    float d = SegDist(pts[i], pts[a], pts[b], out _);
                    if (d > best) { best = d; bi = i; }
                }
                if (bi >= 0 && best > tol) { keep[bi] = true; stack.Push((a, bi)); stack.Push((bi, b)); }
            }
            var o = new List<P2>();
            for (int i = 0; i < pts.Count; i++) if (keep[i]) o.Add(pts[i]);
            return o;
        }

        static float Hash01(int a, int b) => Noise.Value(a * 1.37f + 0.5f, b * 2.11f + 0.5f, Seed + 991);

        // ------------------------------------------------------------------ names

        static readonly string[] TownPre = { "Ash", "Bram", "Thorn", "Oak", "Fern", "Wil", "Elder", "Marsh", "Briar", "Holly", "Crow", "Stone", "Amber", "Wren", "Lark", "Hazel", "Rowan", "Barley", "Clover", "Moss", "Fox", "Heather", "Bell", "Pebble", "Honey", "Apple", "Linden", "Sorrel", "Tansy", "Kettle" };
        static readonly string[] TownSuf = { "ford", "ley", "bury", "stead", "dale", "combe", "field", "ton", "by", "holt", "well", "brook", "thorpe", "hollow", "green", "cross", "hurst" };
        static readonly string[] PortPre = { "Gull", "Salt", "Shell", "Kelp", "Tide", "Coral", "Pearl", "Sandy", "Puffin", "Seal", "Cockle", "Drift" };
        static readonly string[] PortSuf = { "haven", "mouth", "port", "cove", "harbour", "sands" };
        static readonly string[] RiverNames = { "Silverrun", "Otter Brook", "Bramble Water", "Kestrel River", "Mossy Beck", "Alder Brook", "Heron River", "Linnet Water" };
        static readonly string[] LotA = { "Rose", "Thistle", "Ivy", "Bluebell", "Primrose", "Mulberry", "Willow", "Juniper", "Poppy", "Daisy", "Bramble", "Acorn", "Pinecone", "Sparrow", "Robin", "Swallow", "Badger", "Hedgehog", "Lantern", "Kettle", "Candle", "Copper", "Mossy", "Sunny", "Quiet", "Crooked", "Old", "Little", "Golden", "Hollyhock", "Foxglove", "Cobble", "Starling", "Plum" };
        static readonly string[] LotB = { "Cottage", "House", "Corner", "Nook", "Rest", "End", "Hall", "Lodge", "Croft", "Row", "Yard", "Gate", "Patch", "Hideaway", "Den", "Cot" };
        static readonly string[] InnA = { "Jolly", "Sleepy", "Golden", "Merry", "Crooked", "Dancing", "Laughing", "Silver" };
        static readonly string[] InnB = { "Badger", "Goose", "Lantern", "Kettle", "Otter", "Pig", "Fiddle", "Anchor", "Gull", "Mermaid" };

        static string Pick(Random r, string[] a) => a[r.Next(a.Length)];

        /// <summary>A cosy name for a house lot ("Thistle Croft", "Robin Nook").</summary>
        public static string RandomLotName(Random r) => $"{Pick(r, LotA)} {Pick(r, LotB)}";

        // ------------------------------------------------------------------ the generation

        /// <summary>How long each step of the last Build took (for the log).</summary>
        public static string BuildReport { get; private set; } = "";

        static void Generate()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var report = new System.Text.StringBuilder();
            void Lap(string what) { report.Append($"{what} {sw.ElapsedMilliseconds} ms, "); sw.Restart(); }
            var rnd = new Random(Seed * 7919 + 13);
            var probe = new Probe();
            Lap("probe");
            var usedNames = new HashSet<string> { "Hearthwick" };
            string UniqueName(Func<string> make) { for (int i = 0; i < 40; i++) { var n = make(); if (usedNames.Add(n)) return n; } return make() + " " + usedNames.Count; }

            // ---- 1. rivers
            probe.MarkRiver(Rivers[0].Points, Rivers[0].HalfWidth + 30f);
            var riverNames = RiverNames.OrderBy(_ => rnd.Next()).ToList();
            var outlet = MakeRiver(probe, LakeCenter + new P2(0, 62f), flat: true, rnd);
            if (outlet != null) { outlet.Name = "Lake Run"; outlet.HalfWidth = 5f; outlet.MouthHalfWidth = 7f; Rivers.Add(outlet); probe.MarkRiver(outlet.Points, 40f); }
            foreach (int sx in new[] { -1, 1 })
            {
                float x0 = sx * (380f + (float)rnd.NextDouble() * 260f);
                // the spring: where the ground starts to climb into the northern hills
                float zs = -700f;
                for (float z = -700f; z > -900f; z -= 8f) { zs = z; if (WorldGen.BaseHeight(x0, z) > 34f) break; }
                var r = MakeRiver(probe, new P2(x0, zs), flat: false, rnd);
                if (r == null) continue;
                r.Name = riverNames[Rivers.Count % riverNames.Count];
                r.HalfWidth = 3.5f; r.MouthHalfWidth = 8f; r.Depth = 1.3f; r.SpringRadius = 10f;
                Rivers.Add(r);
                probe.MarkRiver(r.Points, 40f);
            }

            Lap("rivers");
            // ---- 2. towns: the port first, then three inland, spread around Hearthwick
            var port = PlacePort(probe, rnd);
            var towns = new List<Town>();
            if (port != null) towns.Add(port);
            float portAng = port != null ? MathF.Atan2(port.Center.Z, port.Center.X) : MathF.PI * 0.5f;
            for (int k = 1; k <= 3; k++)
            {
                float ang = portAng + k * MathF.PI * 0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.8f;
                float rad = 540f + (float)rnd.NextDouble() * 160f;
                var t = PlaceTown(probe, new P2(MathF.Cos(ang) * rad, MathF.Sin(ang) * rad), towns, rnd);
                if (t != null) towns.Add(t);
            }
            foreach (var t in towns)
            {
                t.Name = UniqueName(() => t.Port ? Pick(rnd, PortPre) + Pick(rnd, PortSuf) : Pick(rnd, TownPre) + Pick(rnd, TownSuf));
                t.Id = t.Name.ToLowerInvariant().Replace(" ", "_");
                t.Seed = rnd.Next(1, 1 << 20);
                Towns.Add(t);
                LayOutTown(probe, t, new Random(t.Seed));
            }
            if (port != null) CoastName = $"The {port.Name} Coast";

            Lap("towns");
            // ---- 3. stations and the railway loop
            var order = LoopOrder();
            for (int i = 0; i < order.Count; i++)
            {
                var prev = order[(i + order.Count - 1) % order.Count]; var next = order[(i + 1) % order.Count];
                var c = order[i].Center;
                var want = ((c - prev.Center).Normalized + (next.Center - c).Normalized).Normalized;
                // the station goes on the side the line comes and goes (so it does not have to swing round the town)
                var toward = ((prev.Center - c).Normalized + (next.Center - c).Normalized);
                order[i].Station = PlaceStation(probe, order[i], want, toward.Length > 0.2f ? toward.Normalized : want.Right);
            }
            Lap("stations");
            BuildRailway(probe, order.Where(t => t.Station != null).ToList());
            Lap("railway");

            // ---- 4. roads between the towns, and from every station into its town
            BuildRoads(probe, rnd);

            // ---- 5. farms around the new towns, the port's harbour and lighthouse
            foreach (var t in towns) Farms(probe, t, new Random(t.Seed + 5));
            if (port != null) Harbour(probe, port, new Random(port.Seed + 9));
            foreach (var s in Sites) s.Kind ??= s.Id;
            Lap("roads and farms");
            // ---- 6. pig pens and pastures
            Livestock(probe, new Random(Seed * 31 + 7));
            Lap("livestock");
            BuildReport = report.ToString().TrimEnd(' ', ',');
        }

        // ------------------------------------------------------------------ rivers

        static RiverPath MakeRiver(Probe pr, P2 spring, bool flat, Random rnd)
        {
            var hearth = Plaza;
            var path = pr.Route(spring, spring + new P2(0, 600), (a, b, len) =>
            {
                var pb = pr.At(b);
                if ((pr.Water[b] & 2) != 0 && !flat) return float.PositiveInfinity;
                if ((pr.Water[b] & 4) != 0 && (pr.At(a) - spring).Length > 60f) return len * 40f;   // keep away from other rivers
                float ha = pr.H[a], hb = pr.H[b];
                float c = len * (1f + MathF.Max(0, hb) * (flat ? 0.25f : 0.04f) + MathF.Max(0, hb - ha) * (flat ? 2f : 6f));
                float dh = (pb - hearth).Length;
                if (dh < 420f) c += len * 30f * Noise.Smooth(420f, 250f, dh);
                if (MathF.Abs(pb.X) > HalfSize - 120f) c += len * 20f;
                return c;
            }, goal: c => (pr.Water[c] & 1) != 0 && CoastDist(pr.At(c).X, pr.At(c).Z) < -6f,
               heuristic: c => MathF.Max(0f, CoastDist(pr.At(c).X, pr.At(c).Z)));
            if (path == null) return null;
            // run on into the sea a little, then smooth and give it meanders
            var last = path[^1]; var dir = (path[^1] - path[Math.Max(0, path.Count - 4)]).Normalized;
            path.Add(last + dir * 30f);
            var pts = Chaikin(Simplify(path, 10f), 3);
            pts = Resample(pts, 18f);
            float len = PolyLength(pts);
            var bent = new List<P2>();
            int salt = rnd.Next(1000);
            for (int i = 0; i < pts.Count; i++)
            {
                float s = len * i / Math.Max(1, pts.Count - 1);
                var d = PolyDir(pts, s);
                float fade = Noise.Smooth(0f, 80f, s) * Noise.Smooth(len, len - 80f, s);
                float off = Noise.Fbm(s / 150f, salt * 0.37f, Seed + 31 + salt, 2) * 22f * fade;
                bent.Add(pts[i] + d.Right * off);
            }
            return new RiverPath { Points = Resample(Chaikin(bent, 2), 12f), Flat = flat };
        }

        // ------------------------------------------------------------------ towns

        /// <summary>How flat the ground is around p within r (the spread of the heights, metres).</summary>
        static float Spread(Probe pr, P2 p, float r)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (float dz = -r; dz <= r; dz += Probe.G)
                for (float dx = -r; dx <= r; dx += Probe.G)
                {
                    if (dx * dx + dz * dz > r * r) continue;
                    float h = pr.HeightAt(p + new P2(dx, dz));
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                }
            return hi - lo;
        }

        static bool WetNear(Probe pr, P2 p, float r)
        {
            for (float dz = -r; dz <= r; dz += Probe.G)
                for (float dx = -r; dx <= r; dx += Probe.G)
                    if (dx * dx + dz * dz <= r * r && pr.Water[pr.Cell(p + new P2(dx, dz))] != 0) return true;
            return false;
        }

        static Town PlacePort(Probe pr, Random rnd)
        {
            Town best = null; float bestScore = float.MaxValue;
            for (float x = -560f; x <= 560f; x += 24f)
            {
                var c = new P2(x, CoastZ(x) - 92f);
                if ((c - Plaza).Length < 480f) continue;
                if (WetNear(pr, c, 70f)) continue;
                // a fairly straight bit of coast, low and flat behind it
                float bend = MathF.Abs(CoastZ(x - 60f) + CoastZ(x + 60f) - 2f * CoastZ(x));
                float h = pr.HeightAt(c);
                float score = Spread(pr, c, 70f) * 2f + bend * 0.5f + MathF.Abs(h - 6f) * 0.3f + (float)rnd.NextDouble() * 3f;
                if (h < 1.5f) continue;
                if (score < bestScore) { bestScore = score; best = new Town { Center = c, Port = true, PlazaRadius = 11f }; }
            }
            return best;
        }

        static Town PlaceTown(Probe pr, P2 target, List<Town> others, Random rnd)
        {
            Town best = null; float bestScore = float.MaxValue;
            for (float dz = -160f; dz <= 160f; dz += 24f)
                for (float dx = -160f; dx <= 160f; dx += 24f)
                {
                    var c = target + new P2(dx, dz);
                    if (MathF.Abs(c.X) > 760f || c.Z < -760f || CoastDist(c.X, c.Z) < 220f) continue;
                    if ((c - Plaza).Length < 430f || InLake(c, 160f)) continue;
                    bool crowded = false;
                    foreach (var o in others) if ((o.Center - c).Length < 400f) crowded = true;
                    if (crowded || WetNear(pr, c, 90f)) continue;
                    float h = pr.HeightAt(c);
                    float score = Spread(pr, c, 75f) * 2f + MathF.Max(0, h - 32f) * 0.8f + MathF.Max(0, 3f - h) * 4f + (c - target).Length * 0.02f + (float)rnd.NextDouble() * 2f;
                    if (score < bestScore) { bestScore = score; best = new Town { Center = c, PlazaRadius = 10.5f + (float)rnd.NextDouble() * 2f }; }
                }
            return best;
        }

        static int TurnsFacing(P2 front) => front.Z < -0.5f ? 0 : front.X < -0.5f ? 1 : front.Z > 0.5f ? 2 : 3;

        static (int W, int D) LotSize(string template, Random r) => template switch
        {
            "tavern" or "farmhouse" => (16, 14),
            "stable" => (16, 12),
            "cottage_small" or "tower" => (12, 12),
            null => r.NextDouble() < 0.5 ? (14, 12) : (14, 14),
            _ => (14, 12),
        };

        static void LayOutTown(Probe pr, Town t, Random rnd)
        {
            var c = t.Center;
            // the high street runs toward Hearthwick (east-west or north-south); the port's runs along the coast
            var toHome = Plaza - c;
            bool ew = t.Port || MathF.Abs(toHome.X) > MathF.Abs(toHome.Z);
            var main = ew ? new P2(1, 0) : new P2(0, 1);
            var cross = main.Right;
            float mainA = 62f + (float)rnd.NextDouble() * 22f, mainB = 62f + (float)rnd.NextDouble() * 22f;
            float crossA = 38f + (float)rnd.NextDouble() * 20f, crossB = 38f + (float)rnd.NextDouble() * 20f;
            if (t.Port)
            {
                // the cross street runs down to the harbour (south) and a little way inland
                cross = new P2(0, 1);
                crossA = MathF.Max(30f, CoastDist(c.X, c.Z) - 26f);
                crossB = 36f + (float)rnd.NextDouble() * 12f;
            }
            var arms = new List<(P2 Dir, float Len)> { (main, mainA), (main * -1f, mainB), (cross, crossA), (cross * -1f, crossB) };
            string streetName = Pick(rnd, new[] { "High Street", "Market Street", "Main Street" });
            string laneName = t.Port ? "Harbour Lane" : Pick(rnd, new[] { "Church Lane", "Mill Lane", "Well Lane", "Orchard Lane" });
            var high = new Road { Name = $"{streetName}", Width = 4.5f, Street = true, Points = { c + main * -mainB, c, c + main * mainA } };
            var lane = new Road { Name = $"{laneName}", Width = 4f, Street = true, Points = { c + cross * -crossB, c, c + cross * crossA } };
            t.Streets.Add(high); t.Streets.Add(lane);
            Roads.Add(high); Roads.Add(lane);
            foreach (var (d, len) in arms) t.Gates.Add(c + d * len);

            // which houses, in the order the lots are filled (nearest the plaza first)
            var wanted = new List<string> { "tavern", "bakery", "smithy" };
            var pool = t.Port ? new[] { "cottage", "cottage", "cottage_small", "cottage_small", "tower", null } : new[] { "cottage", "cottage", "cottage_small", "farmhouse", "stable", null };
            int empties = 0;
            // candidate slots: along every arm, both sides, outward from the plaza
            var slots = new List<(P2 Dir, int Side, float A)>();
            foreach (var (d, len) in arms)
                foreach (int side in new[] { 1, -1 })
                    for (float a = t.PlazaRadius + 6f; a < len - 4f; a += 2f) slots.Add((d, side, a));
            slots.Sort((x, y) => x.A.CompareTo(y.A));
            var taken = new List<(P2 Dir, int Side, float Until)>();
            int n = 0;
            string next = wanted[0];
            foreach (var (d, side, a) in slots)
            {
                // each side of each arm fills outward: skip slots behind what is already there
                var key = taken.FindIndex(k => k.Dir == d && k.Side == side);
                if (key >= 0 && a < taken[key].Until) continue;
                var (w, dep) = LotSize(next, rnd);
                float wm = w * Tile, dm = dep * Tile;
                var normal = d.Right * side;
                float streetHalf = (d == main || d == main * -1f ? high.Width : lane.Width) * 0.5f;
                var center = c + d * (a + wm * 0.5f) + normal * (streetHalf + 2.6f + dm * 0.5f);
                var lot = new LotSite
                {
                    Center = center, Width = w, Depth = dep, Turns = TurnsFacing(normal * -1f), Template = next, Region = t.Name,
                };
                if (a + wm > (arms.Find(x => x.Dir == d).Len) + 2f) continue;
                if (!LotFits(pr, lot, t)) continue;
                n++;
                lot.Id = $"{t.Id}_{n}";
                lot.Name = next == "tavern" ? $"The {Pick(rnd, InnA)} {Pick(rnd, InnB)}" : $"{Pick(rnd, LotA)} {Pick(rnd, LotB)}";
                Lots.Add(lot); t.Lots.Add(lot);
                float until = a + wm + 2.5f + (float)rnd.NextDouble() * 2.5f;
                if (key >= 0) taken[key] = (d, side, until); else taken.Add((d, side, until));
                if (next == null) empties++;
                // the next house
                int done = t.Lots.Count;
                if (done < wanted.Count) next = wanted[done];
                else
                {
                    next = pool[rnd.Next(pool.Length)];
                    if (next == "stable" && t.Lots.Exists(l => l.Template == "stable")) next = "cottage";
                    if (next == "tower" && t.Lots.Exists(l => l.Template == "tower")) next = "cottage_small";
                    if (empties < 2 && done >= 5 && rnd.NextDouble() < 0.5) next = null;
                }
                if (t.Lots.Count >= 14) break;
            }
            float reach = 40f;
            foreach (var l in t.Lots)
            {
                var (ex, ez) = LotExtent(l);
                reach = MathF.Max(reach, (l.Center - c).Length + MathF.Sqrt(ex * ex + ez * ez) * 0.5f);
            }
            foreach (var (d, len) in arms) reach = MathF.Max(reach, len);
            t.Radius = reach + 12f;
        }

        static bool LotFits(Probe pr, LotSite lot, Town t)
        {
            var (ex, ez) = LotExtent(lot);
            if (MathF.Abs(lot.Center.X) + ex * 0.5f > HalfSize - 140f || lot.Center.Z - ez * 0.5f < -(HalfSize - 140f)) return false;
            if ((lot.Center - t.Center).Length < t.PlazaRadius + 8f) return false;
            float lo = float.MaxValue, hi = float.MinValue;
            for (float dz = -ez * 0.5f - 4f; dz <= ez * 0.5f + 4f; dz += 4f)
                for (float dx = -ex * 0.5f - 4f; dx <= ex * 0.5f + 4f; dx += 4f)
                {
                    var p = lot.Center + new P2(dx, dz);
                    if (pr.Water[pr.Cell(p)] != 0) return false;
                    if (CoastDist(p.X, p.Z) < 18f) return false;
                    float h = pr.HeightAt(p);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                }
            if (hi - lo > 7.5f || lo < 1.2f) return false;
            foreach (var o in Lots)
            {
                var (ox, oz) = LotExtent(o);
                if (MathF.Abs(o.Center.X - lot.Center.X) < (ex + ox) * 0.5f + 3f && MathF.Abs(o.Center.Z - lot.Center.Z) < (ez + oz) * 0.5f + 3f) return false;
            }
            // clear of every street (the lots' fronts sit 2.6 m back from their own street's edge)
            foreach (var r in t.Streets)
                for (float dz = -ez * 0.5f; dz <= ez * 0.5f + 0.01f; dz += ez * 0.25f)
                    for (float dx = -ex * 0.5f; dx <= ex * 0.5f + 0.01f; dx += ex * 0.25f)
                        if (PolyDist(lot.Center + new P2(dx, dz), r.Points, out _) < r.Width * 0.5f + 2.0f) return false;
            return true;
        }

        // ------------------------------------------------------------------ stations and the railway

        /// <summary>The order the railway visits the towns: Hearthwick, then around the map, starting after the widest gap
        /// between neighbouring towns (so the loop leaves that slice out).</summary>
        static List<Town> LoopOrder()
        {
            var outer = Towns.Where(t => !t.Authored).OrderBy(t => MathF.Atan2(t.Center.Z, t.Center.X)).ToList();
            if (outer.Count < 2) return Towns.ToList();
            int start = 0; float gap = -1;
            for (int i = 0; i < outer.Count; i++)
            {
                float a = MathF.Atan2(outer[i].Center.Z, outer[i].Center.X);
                float b = MathF.Atan2(outer[(i + outer.Count - 1) % outer.Count].Center.Z, outer[(i + outer.Count - 1) % outer.Count].Center.X);
                float g = a - b; if (g <= 0) g += MathF.Tau;
                if (g > gap) { gap = g; start = i; }
            }
            var o = new List<Town> { Hearthwick };
            for (int i = 0; i < outer.Count; i++) o.Add(outer[(start + i) % outer.Count]);
            return o;
        }

        /// <summary>May the railway (or a station) pass over p, keeping margin metres from houses and the rest?</summary>
        static bool RailClear(Probe pr, P2 p, float margin)
        {
            if (MathF.Abs(p.X) > HalfSize - 60f || MathF.Abs(p.Z) > HalfSize - 60f) return false;
            if (pr.Water[pr.Cell(p)] != 0 || CoastDist(p.X, p.Z) < 12f) return false;
            foreach (var l in Lots) if (LotDist(p, l) < 10f + margin) return false;
            foreach (var f in Fields) if (InField(p, f, 4f + margin)) return false;
            foreach (var s in Sites) if ((p - s.Center).Length < s.Radius + 4f + margin) return false;
            foreach (var t in Towns) if ((p - t.Center).Length < t.PlazaRadius + 10f + margin) return false;
            if ((p - RanchCenter).Length < RanchRadius + 8f + margin) return false;
            return true;
        }

        const float StationRunway = 70f;

        static StationSite PlaceStation(Probe pr, Town t, P2 want, P2 toward)
        {
            float half = StationSite.PlatformLength * 0.5f + StationRunway + 34f;
            // every candidate scored by itself (in parallel), the best taken in the order they are listed (the first of
            // equal scores, as one after another)
            var ds = new List<float>();
            for (float d = t.Radius + 6f; d < t.Radius + 120f; d += 10f) ds.Add(d);
            float[] turns = { 0f, 0.26f, -0.26f, 0.52f, -0.52f };
            int n = ds.Count * 24 * turns.Length;
            var scores = new float[n];
            System.Threading.Tasks.Parallel.For(0, n, k =>
            {
                float d = ds[k / (24 * turns.Length)];
                int ai = k / turns.Length % 24;
                float turn = turns[k % turns.Length];
                scores[k] = StationScore(pr, t, want, toward, half, d, ai, turn, out _, out _, out _);
            });
            int best = -1; float bestScore = float.MaxValue;
            for (int k = 0; k < n; k++)
                if (scores[k] < bestScore) { bestScore = scores[k]; best = k; }
            if (best < 0) return null;
            StationScore(pr, t, want, toward, half, ds[best / (24 * turns.Length)], best / turns.Length % 24, turns[best % turns.Length], out var center, out var dir, out int side);
            return new StationSite { Center = center, Dir = dir, Side = side, Town = t, Name = t.Name, Id = t.Id + "_station" };
        }

        /// <summary>A station's place at distance d from a town in direction ai (of 24), turned by turn from want: its score
        /// (lower is better), or float.MaxValue where it does not fit.</summary>
        static float StationScore(Probe pr, Town t, P2 want, P2 toward, float half, float d, int ai, float turn, out P2 center, out P2 dir, out int side)
        {
            float ang = ai * MathF.Tau / 24f;
            center = t.Center + new P2(MathF.Cos(ang), MathF.Sin(ang)) * d;
            float ca = MathF.Cos(turn), sa = MathF.Sin(turn);
            dir = new P2(want.X * ca - want.Z * sa, want.X * sa + want.Z * ca);
            // the platform goes on the side facing the town
            side = (t.Center - center).Dot(dir.Right) >= 0 ? 1 : -1;
            bool ok = true;
            float lo = float.MaxValue, hi = float.MinValue;
            for (float s = -half; s <= half && ok; s += 4f)
            {
                var p = center + dir * s;
                if (!RailClear(pr, p, 0f)) ok = false;
                float h = pr.HeightAt(p); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
            }
            // room for the platform and the station house
            for (float s = -StationSite.PlatformLength * 0.5f; s <= StationSite.PlatformLength * 0.5f && ok; s += 4f)
                foreach (float off in new[] { 4f, 9f, 14f })
                    if (!RailClear(pr, center + dir * s + dir.Right * (side * off), -6f)) ok = false;
            if (!ok || hi - lo > 7f) return float.MaxValue;
            var outward = (center - t.Center).Normalized;
            return d * 0.12f + (hi - lo) * 2f + MathF.Abs(turn) * 12f + (1f - outward.Dot(toward)) * 30f;
        }

        static void BuildRailway(Probe pr, List<Town> order)
        {
            if (order.Count < 2) return;
            // a cost per probe cell for the railway (houses, fields, water... blocked; rivers and streets crossed sparingly)
            var cellCost = new float[Probe.N * Probe.N];
            System.Threading.Tasks.Parallel.For(0, Probe.N, j =>
            {
                for (int i = 0; i < Probe.N; i++)
                {
                    int c = j * Probe.N + i;
                    var p = pr.At(c);
                    if ((pr.Water[c] & 3) != 0) { cellCost[c] = float.PositiveInfinity; continue; }
                    bool clear = MathF.Abs(p.X) < HalfSize - 60f && MathF.Abs(p.Z) < HalfSize - 60f && CoastDist(p.X, p.Z) > 12f;
                    if (clear) foreach (var l in Lots) if (LotDist(p, l) < 17f) { clear = false; break; }
                    if (clear) foreach (var f in Fields) if (InField(p, f, 7f)) { clear = false; break; }
                    if (clear) foreach (var s in Sites) if ((p - s.Center).Length < s.Radius + 7f) { clear = false; break; }
                    if (clear) foreach (var t in Towns) if ((p - t.Center).Length < t.PlazaRadius + 16f) { clear = false; break; }
                    if (clear && (p - RanchCenter).Length < RanchRadius + 13f) clear = false;
                    if (!clear) { cellCost[c] = float.PositiveInfinity; continue; }
                    float k = 0;
                    if ((pr.Water[c] & 4) != 0) k += 7f;
                    foreach (var r in Roads) if (PolyDist(p, r.Points, out _) < r.Width * 0.5f + 5f) { k += 2.5f; break; }
                    // through a town only when there is no other way
                    foreach (var t in Towns) { float dt = (p - t.Center).Length; if (dt < t.Radius + 10f) k += t.Authored ? 6f : 3f; }
                    cellCost[c] = k;
                }
            });
            var loop = new List<P2>();
            var pinned = new List<(float From, float To)>();   // along the raw loop: the stations' straight stretches
            float half = StationSite.PlatformLength * 0.5f + StationRunway;
            var used = new HashSet<int>();
            for (int i = 0; i < order.Count; i++)
            {
                var st = order[i].Station; var nx = order[(i + 1) % order.Count].Station;
                float at = PolyLength(loop) + (loop.Count > 0 ? (st.Center - st.Dir * half - loop[^1]).Length : 0);
                for (float s = -half; s <= half + 0.01f; s += 10f) loop.Add(st.Center + st.Dir * s);
                pinned.Add((at, at + 2 * half));
                var from = st.Center + st.Dir * (half + 30f); var to = nx.Center - nx.Dir * (half + 30f);
                var path = pr.RouteDirected(from, st.Dir, to, nx.Dir, 24f, (a, b, len) =>
                {
                    float cb = cellCost[b];
                    if (float.IsPositiveInfinity(cb) && (pr.At(b) - from).Length > 6f && (pr.At(b) - to).Length > 6f) return cb;
                    float grade = MathF.Abs(pr.H[b] - pr.H[a]) / len;
                    float c = len * (1f + (float.IsPositiveInfinity(cb) ? 4f : cb) + 9000f * MathF.Max(0f, grade - 0.02f) * MathF.Max(0f, grade - 0.02f));
                    if (used.Contains(b)) c += len * 200f;
                    return c;
                });
                if (path == null) { path = new List<P2> { from, to }; }
                foreach (var p in path)
                {
                    int ci = pr.Cell(p);
                    for (int dj = -2; dj <= 2; dj++) for (int di = -2; di <= 2; di++) used.Add(ci + dj * Probe.N + di);
                }
                var smooth = Simplify(path, 6f);
                loop.AddRange(smooth);
            }
            // smooth the loop into curves, keeping the stations' straights
            var pts = Resample(loop, 8f, closed: true);
            var rawLen = PolyLength(new List<P2>(loop) { loop[0] });
            float ptsLen = PolyLength(new List<P2>(pts) { pts[0] });
            var pin = new bool[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                // which raw stretch does this point sit on: project on the station straights directly
                foreach (var t in order)
                {
                    var st = t.Station;
                    float s = (pts[i] - st.Center).Dot(st.Dir);
                    if (MathF.Abs(s) <= StationSite.PlatformLength * 0.5f + 16f && SegDist(pts[i], st.Center - st.Dir * half, st.Center + st.Dir * half, out _) < 0.5f) pin[i] = true;
                }
            }
            void Relax(int iterations)
            {
                for (int it = 0; it < iterations; it++)
                {
                    var o = new List<P2>(pts);
                    for (int i = 0; i < pts.Count; i++)
                    {
                        if (pin[i]) continue;
                        var a = pts[(i + pts.Count - 1) % pts.Count]; var b = pts[(i + 1) % pts.Count];
                        o[i] = pts[i] * 0.5f + (a + b) * 0.25f;
                    }
                    pts = o;
                }
            }
            Relax(300);
            // smoothing pulls curves inward: push the track back off houses and plazas; ease what is still a tight curve
            // (where the room allows); a last push so the houses win
            bool Push()
            {
                bool moved = false;
                for (int i = 0; i < pts.Count; i++)
                {
                    if (pin[i]) continue;
                    var p = pts[i];
                    foreach (var l in Lots)
                    {
                        float d = LotDist(p, l);
                        if (d >= 13f) continue;
                        var (ex, ez) = LotExtent(l);
                        var q = new P2(Math.Clamp(p.X, l.Center.X - ex / 2, l.Center.X + ex / 2), Math.Clamp(p.Z, l.Center.Z - ez / 2, l.Center.Z + ez / 2));
                        var away = d > 0.01f ? (p - q).Normalized : (p - l.Center).Normalized;
                        p += away * (13.5f - d);
                        moved = true;
                    }
                    foreach (var t in Towns)
                    {
                        float d = (p - t.Center).Length;
                        if (d < t.PlazaRadius + 12f) { p += (p - t.Center).Normalized * (t.PlazaRadius + 12.5f - d); moved = true; }
                    }
                    pts[i] = p;
                }
                return moved;
            }
            float Radius(int i)
            {
                int m = pts.Count;
                var a = pts[(i + m - 3) % m]; var b = pts[i]; var c = pts[(i + 3) % m];
                float ab = (b - a).Length, bc = (c - b).Length, ca = (a - c).Length;
                float area2 = MathF.Abs((b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X));
                return area2 < 1e-3f ? float.MaxValue : ab * bc * ca / (2 * area2);
            }
            void Ease(int rounds)
            {
                for (int round = 0; round < rounds; round++)
                {
                    bool eased = false;
                    int m = pts.Count;
                    for (int i = 0; i < m; i++)
                    {
                        if (pin[i] || Radius(i) > 75f) continue;
                        for (int k = -2; k <= 2; k++)
                        {
                            int j = (i + k + m) % m;
                            if (pin[j]) continue;
                            pts[j] = pts[j] * 0.5f + (pts[(j + m - 1) % m] + pts[(j + 1) % m]) * 0.25f;
                        }
                        eased = true;
                    }
                    if (!eased) break;
                }
            }
            for (int pass = 0; pass < 4; pass++)
            {
                for (int round = 0; round < 30 && Push(); round++) Relax(4);
                Ease(150);
            }
            for (int round = 0; round < 20 && Push(); round++) { }
            var final = Resample(pts, 2f, closed: true);
            var rail = Rail;
            rail.Points.AddRange(final);
            rail.Length = PolyLength(new List<P2>(final) { final[0] });
            rail.StepLen = rail.Length / final.Count;
            foreach (var t in order)
            {
                var st = t.Station;
                // the platform's middle along the finished loop
                float best = float.MaxValue;
                for (int i = 0; i < final.Count; i++)
                {
                    float d = (final[i] - st.Center).Length;
                    if (d < best) { best = d; st.Along = i * rail.StepLen; }
                }
                st.Center = rail.At(st.Along);
                st.Dir = rail.DirAt(st.Along);
                rail.Stations.Add(st);
            }
        }

        // ------------------------------------------------------------------ roads

        static void BuildRoads(Probe pr, Random rnd)
        {
            var cellCost = new float[Probe.N * Probe.N];
            System.Threading.Tasks.Parallel.For(0, Probe.N, j =>
            {
                for (int i = 0; i < Probe.N; i++)
                {
                    int c = j * Probe.N + i;
                    var p = pr.At(c);
                    if ((pr.Water[c] & 3) != 0 || MathF.Abs(p.X) > HalfSize - 40f || MathF.Abs(p.Z) > HalfSize - 40f) { cellCost[c] = float.PositiveInfinity; continue; }
                    bool clear = true;
                    foreach (var l in Lots) if (LotDist(p, l) < 6f) { clear = false; break; }
                    if (clear) foreach (var f in Fields) if (InField(p, f, 3f)) { clear = false; break; }
                    if (clear) foreach (var s in Sites) if ((p - s.Center).Length < s.Radius + 3f) { clear = false; break; }
                    if (clear && (p - RanchCenter).Length < RanchRadius + 5f) clear = false;
                    if (!clear) { cellCost[c] = float.PositiveInfinity; continue; }
                    float k = 0;
                    if ((pr.Water[c] & 4) != 0) k += 5f;
                    if (Rail.Points.Count > 0)
                    {
                        float rd = float.MaxValue;
                        for (int q = 0; q < Rail.Points.Count; q += 4) rd = MathF.Min(rd, (Rail.Points[q] - p).Length);
                        if (rd < 14f) k += 3f;
                        if (rd < 30f) k += 0.5f;
                    }
                    cellCost[c] = k;
                }
            });
            List<P2> Path(P2 from, P2 to)
            {
                var path = pr.Route(from, to, (a, b, len) =>
                {
                    float cb = cellCost[b];
                    bool nearEnd = (pr.At(b) - from).Length < 16f || (pr.At(b) - to).Length < 16f;
                    if (float.IsPositiveInfinity(cb)) { if (!nearEnd) return cb; cb = 2f; }
                    float grade = MathF.Abs(pr.H[b] - pr.H[a]) / len;
                    return len * (1f + cb + 300f * MathF.Max(0f, grade - 0.05f) * MathF.Max(0f, grade - 0.05f) * 10f);
                });
                if (path == null) return null;
                var pts = Chaikin(Simplify(path, 4f), 3);
                pts[0] = from; pts[^1] = to;
                return Resample(pts, 6f);
            }

            // the towns linked by a spanning tree (shortest links first) and one more link
            var links = new List<(Town A, Town B, float D)>();
            for (int i = 0; i < Towns.Count; i++)
                for (int j = i + 1; j < Towns.Count; j++) links.Add((Towns[i], Towns[j], (Towns[i].Center - Towns[j].Center).Length));
            links.Sort((a, b) => a.D.CompareTo(b.D));
            var group = Towns.ToDictionary(t => t, t => t);
            Town Root(Town t) { while (group[t] != t) t = group[t]; return t; }
            var chosen = new List<(Town, Town)>();
            bool extra = false;
            foreach (var (a, b, _) in links)
            {
                if (Root(a) != Root(b)) { group[Root(a)] = Root(b); chosen.Add((a, b)); }
                else if (!extra) { extra = true; chosen.Add((a, b)); }
            }
            foreach (var (a, b) in chosen)
            {
                var ga = a.Gates.OrderBy(g => (g - b.Center).Length).First();
                var gb = b.Gates.OrderBy(g => (g - a.Center).Length).First();
                var pts = Path(ga, gb);
                if (pts == null) continue;
                var target = a.Authored ? b : b.Authored ? a : (rnd.NextDouble() < 0.5 ? a : b);
                var other = target == a ? b : a;
                string name = $"{target.Name} Road";
                if (Roads.Exists(r => r.Name == name)) name = $"{other.Name} Road";
                if (Roads.Exists(r => r.Name == name)) name = $"{a.Name} Lane";
                Roads.Add(new Road { Name = name, Width = 4f, Points = pts });
            }
            // station roads: from the back of every platform to the nearest street
            foreach (var t in Towns)
            {
                var st = t.Station;
                if (st == null) continue;
                var back = st.Center + st.Dir.Right * (st.Side * (StationSite.EdgeOffset + StationSite.PlatformWidth + 4f));
                P2 best = t.Center; float bd = float.MaxValue;
                foreach (var r in Roads)
                {
                    if (!r.Street && !t.Streets.Contains(r)) continue;
                    float len = PolyLength(r.Points);
                    for (float s = 0; s <= len; s += 3f)
                    {
                        var p = PolyAt(r.Points, s);
                        float d = (p - back).Length;
                        if (d < bd && TownAt(p, 40f) == t) { bd = d; best = p; }
                    }
                }
                var pts = bd < 400f ? Path(back, best) : null;
                if (pts == null || pts.Count < 2) pts = new List<P2> { back, best };
                pts.Insert(0, st.Center + st.Dir.Right * (st.Side * (StationSite.EdgeOffset + StationSite.PlatformWidth * 0.5f)));
                Roads.Add(new Road { Name = $"{t.Name} Station Road", Width = 3.5f, Points = pts });
            }
        }

        // ------------------------------------------------------------------ farms and the harbour

        static readonly string[] InlandCrops = { "wheat", "wheat", "barley", "pumpkin", "lavender", "beans", "veg", "cabbage" };
        static readonly string[] PortCrops = { "cabbage", "veg", "beans", "lavender" };

        static void Farms(Probe pr, Town t, Random rnd)
        {
            int want = 2 + rnd.Next(3), made = 0;
            for (int tries = 0; tries < 80 && made < want; tries++)
            {
                float ang = (float)(rnd.NextDouble() * MathF.Tau);
                float d = t.Radius + 16f + (float)rnd.NextDouble() * 80f;
                var f = new FieldSite
                {
                    Id = $"{t.Id}_field{made}", Center = t.Center + new P2(MathF.Cos(ang), MathF.Sin(ang)) * d,
                    W = 26f + (float)rnd.NextDouble() * 18f, D = 18f + (float)rnd.NextDouble() * 9f, YawDeg = ((float)rnd.NextDouble() - 0.5f) * 12f,
                    Crop = Pick(rnd, t.Port ? PortCrops : InlandCrops), Border = Pick(rnd, new[] { "fence", "fence", "hedge", "wall", "hedge" }),
                };
                if (FieldFits(pr, f)) { Fields.Add(f); made++; }
            }
        }

        static bool FieldFits(Probe pr, FieldSite f)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (float lz = -f.D * 0.5f - 2f; lz <= f.D * 0.5f + 2.01f; lz += (f.D + 4f) / 4f)
                for (float lx = -f.W * 0.5f - 2f; lx <= f.W * 0.5f + 2.01f; lx += (f.W + 4f) / 5f)
                {
                    var p = FieldWorld(new P2(lx, lz), f);
                    if (pr.Water[pr.Cell(p)] != 0 || CoastDist(p.X, p.Z) < 25f) return false;
                    if (MathF.Abs(p.X) > HalfSize - 120f || p.Z < -(HalfSize - 120f)) return false;
                    float h = pr.HeightAt(p); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                    foreach (var r in Roads) if (PolyDist(p, r.Points, out _) < r.Width * 0.5f + 3f) return false;
                    foreach (var l in Lots) if (LotDist(p, l) < 5f) return false;
                    foreach (var o in Fields) if (InField(p, o, 3f)) return false;
                    foreach (var s in Sites) if ((p - s.Center).Length < s.Radius + 4f) return false;
                    foreach (var t in Towns) if ((p - t.Center).Length < t.PlazaRadius + 8f) return false;
                    if (Rail.Points.Count > 0)
                        for (int q = 0; q < Rail.Points.Count; q += 2) if ((Rail.Points[q] - p).Length < 9f) return false;
                }
            return hi - lo < 4.5f;
        }

        static void Harbour(Probe pr, Town port, Random rnd)
        {
            // the harbour where the harbour lane meets the shore
            var lane = port.Streets.Count > 1 ? port.Streets[1] : null;
            var end = lane != null ? lane.Points[^1] : port.Center + new P2(0, 60);
            var shore = new P2(end.X, CoastZ(end.X) - 4f);
            Sites.Add(new SceneSite { Id = $"harbour_{port.Id}", Kind = "harbour", Center = shore, Radius = 12f, Yaw = MathF.PI });
            // a lighthouse on the most seaward headland nearby
            float bestX = end.X + 200f, bestZ = float.MinValue;
            foreach (int dir in new[] { -1, 1 })
                for (float dx = 140f; dx <= 360f; dx += 10f)
                {
                    float x = end.X + dir * dx;
                    if (MathF.Abs(x) > HalfSize - 140f) continue;
                    float z = CoastZ(x);
                    var p = new P2(x, z - 16f);
                    if (WetNear(pr, p, 10f) && (pr.Water[pr.Cell(p)] & 4) != 0) continue;
                    if (RiverDistBrute(p) < 40f) continue;
                    if (z > bestZ) { bestZ = z; bestX = x; }
                }
            Sites.Add(new SceneSite { Id = $"lighthouse_{port.Id}", Kind = "lighthouse", Center = new P2(bestX, CoastZ(bestX) - 16f), Radius = 9f });
        }

        static float RiverDistBrute(P2 p)
        {
            float best = float.MaxValue;
            foreach (var r in Rivers) best = MathF.Min(best, PolyDist(p, r.Points, out _));
            return best;
        }

        // ------------------------------------------------------------------ livestock

        public const float PigPenRadius = 6.5f;

        /// <summary>Pig pens and pastures: set pieces of kind pig_pen, pasture (sheep) and cow_pasture, facing their nearest
        /// road (WorldPlan.Places.cs fences and fills them, Scripts/Ambient stocks them). Hearthwick's pens where they fit, a
        /// pen behind the houses of most villages and at some farms, a pasture or two by every town's fields, and a few
        /// more out in the country along the roads between the towns.</summary>
        static void Livestock(Probe pr, Random rnd)
        {
            bool Add(string id, string kind, P2 c, float r)
            {
                if (!LivestockFits(pr, c, r)) return false;
                Sites.Add(new SceneSite { Id = id, Kind = kind, Center = c, Radius = r, Yaw = FacingRoad(c) });
                return true;
            }
            // Hearthwick's, at their spots or a little way off (the railway runs differently with every seed)
            foreach (var (id, at) in HearthwickPens)
                for (int k = 0; k < 16; k++)
                    if (Add(id, "pig_pen", k == 0 ? at : at + new P2(MathF.Cos(k * 2.4f), MathF.Sin(k * 2.4f)) * (3f + k * 1.2f), PigPenRadius)) break;
            foreach (var t in Towns)
            {
                if (t.Authored) continue;
                var tr = new Random(t.Seed + 31);
                // a pen behind one of the houses (past its back garden, WorldPlan.Places.cs)
                if (tr.NextDouble() < 0.75)
                    foreach (var lot in t.Lots.OrderBy(_ => tr.Next()).ToList())
                    {
                        var front = FrontDir(lot.Turns);
                        var (ex, ez) = LotExtent(lot);
                        float depth = (lot.Turns & 1) == 0 ? ez : ex, width = (lot.Turns & 1) == 0 ? ex : ez;
                        var c = lot.Center - front * (depth * 0.5f + PigPenRadius + 8f) + front.Right * (((float)tr.NextDouble() - 0.5f) * width * 0.5f);
                        if (Add($"pig_pen_{t.Id}", "pig_pen", c, PigPenRadius)) break;
                    }
                // by its farms: a pasture or two (sheep, cows), sometimes another pen
                var fields = Fields.Where(f => f.Id.StartsWith(t.Id + "_field")).ToList();
                int want = tr.NextDouble() < 0.55 ? 2 : 1, made = 0;
                bool sheep = tr.NextDouble() < 0.5;
                for (int k = 0; k < 60 && made < want; k++)
                {
                    float r = sheep ? 16f + (float)tr.NextDouble() * 6f : 14f + (float)tr.NextDouble() * 4f;
                    string kind = sheep ? "pasture" : "cow_pasture";
                    if (Add($"{kind}_{t.Id}_{made}", kind, NearFarm(t, fields, r, tr), r)) { made++; sheep = !sheep; }
                }
                if (fields.Count > 0 && tr.NextDouble() < 0.5)
                    for (int k = 0; k < 30; k++)
                        if (Add($"pig_pen_{t.Id}_farm", "pig_pen", NearFarm(t, fields, PigPenRadius, tr), PigPenRadius)) break;
            }
            // out in the country, beside the roads between the towns (well apart from the other pastures)
            var roads = Roads.Where(r => !r.Street && !r.Name.EndsWith("Station Road") && PolyLength(r.Points) > 160f).ToList();
            int country = 0;
            for (int k = 0; k < 200 && country < 6 && roads.Count > 0; k++)
            {
                var road = roads[rnd.Next(roads.Count)];
                float len = PolyLength(road.Points);
                float s = 50f + (float)rnd.NextDouble() * (len - 100f);
                var p = PolyAt(road.Points, s);
                if (TownAt(p, 50f) != null) continue;
                bool sheep = rnd.NextDouble() < 0.65;
                float r = sheep ? 16f + (float)rnd.NextDouble() * 7f : 14f + (float)rnd.NextDouble() * 4f;
                var c = p + PolyDir(road.Points, s).Right * ((rnd.NextDouble() < 0.5 ? 1f : -1f) * (road.Width * 0.5f + r + 5f + (float)rnd.NextDouble() * 20f));
                if (Sites.Any(o => o.Kind is "pasture" or "cow_pasture" && (o.Center - c).Length < 160f)) continue;
                string kind = sheep ? "pasture" : "cow_pasture";
                if (Add($"{kind}_country_{country}", kind, c, r)) country++;
            }
        }

        /// <summary>A spot for something of radius r beside one of a town's fields (out past its houses if it has none).</summary>
        static P2 NearFarm(Town t, List<FieldSite> fields, float r, Random rnd)
        {
            float a = (float)(rnd.NextDouble() * MathF.Tau);
            var dir = new P2(MathF.Cos(a), MathF.Sin(a));
            if (fields.Count == 0) return t.Center + dir * (t.Radius + r + 10f + (float)rnd.NextDouble() * 80f);
            var f = fields[rnd.Next(fields.Count)];
            return f.Center + dir * (MathF.Sqrt(f.W * f.W + f.D * f.D) * 0.5f + r + 4f + (float)rnd.NextDouble() * 14f);
        }

        /// <summary>The yaw (radians) that faces c toward the nearest road.</summary>
        static float FacingRoad(P2 c)
        {
            P2 best = c + new P2(0, -1); float bd = float.MaxValue;
            foreach (var road in Roads)
            {
                float d = PolyDist(c, road.Points, out float along);
                if (d < bd) { bd = d; best = PolyAt(road.Points, along); }
            }
            var dir = best - c;
            return MathF.Atan2(-dir.X, -dir.Z);
        }

        /// <summary>May a pen or pasture of radius r go at c: dry, gentle ground off the roads, the railway and its stations,
        /// clear of the houses, fields, plazas, the lake, the ranch's paddock and the other set pieces?</summary>
        static bool LivestockFits(Probe pr, P2 c, float r)
        {
            float edge = HalfSize - 120f - r;
            if (MathF.Abs(c.X) > edge || c.Z < -edge || CoastDist(c.X, c.Z) < r + 30f) return false;
            if (InLake(c, r + 14f) || (c - RanchCenter).Length < RanchRadius + r + 6f) return false;
            foreach (var t in Towns) if ((c - t.Center).Length < t.PlazaRadius + r + 10f) return false;
            foreach (var s in Sites) if ((c - s.Center).Length < s.Radius + r + 6f) return false;
            foreach (var l in Lots) if (LotDist(c, l) < r + 4f) return false;
            foreach (var f in Fields)
            {
                var l = FieldLocal(c, f);
                float dx = MathF.Max(0, MathF.Abs(l.X) - f.W * 0.5f), dz = MathF.Max(0, MathF.Abs(l.Z) - f.D * 0.5f);
                if (dx * dx + dz * dz < (r + 3f) * (r + 3f)) return false;
            }
            foreach (var road in Roads) if (PolyDist(c, road.Points, out _) < road.Width * 0.5f + r + 3f) return false;
            for (int q = 0; q < Rail.Points.Count; q += 2) if ((Rail.Points[q] - c).Length < r + 12f) return false;
            foreach (var st in Rail.Stations) if ((st.Center - c).Length < r + StationSite.PlatformLength * 0.5f + 24f) return false;
            float lo = float.MaxValue, hi = float.MinValue;
            var rivers = Rivers.Where(rv => PolyDist(c, rv.Points, out _) < 92f + r + 4f).ToList();
            for (int ring = 0; ring <= 3; ring++)
            {
                float rr = (r + 2f) * ring / 3f;
                int n = ring == 0 ? 1 : 4 + ring * 4;
                for (int i = 0; i < n; i++)
                {
                    float a = i * MathF.Tau / n + ring * 0.4f;
                    var p = c + new P2(MathF.Cos(a), MathF.Sin(a)) * rr;
                    if (pr.Water[pr.Cell(p)] != 0) return false;
                    float h = GroundEstimate(p, rivers);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                }
            }
            return hi - lo < MathF.Max(1.3f, r * 0.2f) && lo > 1f;
        }

        /// <summary>Roughly the ground at p once the rivers' soft valleys and the lake's bowl are cut (WorldGen.Generate does
        /// it later), to judge a slope before the heights exist.</summary>
        static float GroundEstimate(P2 p, List<RiverPath> rivers)
        {
            float h = WorldGen.BaseHeight(p.X, p.Z);
            foreach (var r in rivers)
            {
                float d = PolyDist(p, r.Points, out float along);
                if (d > 92f) continue;
                var rp = PolyAt(r.Points, along);
                float valley = WorldGen.BaseHeight(rp.X, rp.Z) + 1.5f + MathF.Max(0f, d - r.HalfWidth) * 0.1f;
                if (h > valley) h += (valley - h) * Noise.Smooth(92f, 58f, d);
            }
            var lp = p - LakeCenter;
            float ang = MathF.Atan2(lp.Z, lp.X), rim = LakeRadius * (1f + 0.14f * MathF.Sin(ang * 3f + 1.3f) + 0.07f * MathF.Sin(ang * 7f));
            if (lp.Length < rim + 40f) h = MathF.Min(h, WaterLevel - 0.3f + (lp.Length - rim) * 0.12f);
            return h;
        }
    }
}
