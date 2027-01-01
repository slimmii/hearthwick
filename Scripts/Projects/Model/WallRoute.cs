// Where a town's wall runs (engine-free): round the plaza and everything that belongs to the town, a gate on every road it meets, clear
// of all that stands: lots and players' plots, fields, roads, water, the railway, set pieces, traders, shops, rune stones. It never takes
// anybody's ground: where it finds no such way it says so. Worked out on a grid (the cheapest way round the plaza that crosses a ray from
// it an odd number of times), which is then drawn straight from post to post, each stretch tried metre by metre; a gate stands square to
// its road where that is straight and level. It is worked out once, by the game that keeps the world, as somebody founds it (a second or two:
// off the main thread); from then on the line is the project's.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.Projects.Model
{
    public sealed class WallRoute
    {
        const float G = 2f, MaxRun = 34f, MinRun = 13f, MinPort = 7f;
        const int N = 231, M = N / 2;
        /// <summary>How far the wall's middle, and a tower's, keeps from a lot.</summary>
        public const float LotKeep = 3.5f, TowerKeep = 4.4f;
        /// <summary>How steep one walks along it, at most, and how much wall shows over the ground at least.</summary>
        const float Slope = 0.26f, Least = 4.3f;

        enum K : byte { No, Wall, Road }

        sealed class Gate
        {
            public P2 At, Out;
            public Road Road;
            public float Y;
        }

        readonly Town town;
        readonly Heightfield hf;
        readonly List<LotSite> lots;
        readonly List<P2> keep = new();
        readonly Hearthwick.Carriages.Model.CarriageYard yard;
        readonly Hearthwick.Records.Model.RecordSpot records;
        readonly Hearthwick.Archery.Model.ArcherySpot range;
        readonly Hearthwick.CableCar.CableLine cable;
        readonly List<Gate> gates = new();
        readonly K[] kind = new K[N * N];
        readonly float[] cost = new float[N * N];
        /// <summary>Lots that are to be inside.</summary>
        List<LotSite> inside;
        P2? stuck;
        /// <summary>Tells the tests how it goes.</summary>
        public static Action<string> Say;

        WallRoute(Town t, Heightfield h, IEnumerable<LotSite> all)
        {
            town = t; hf = h;
            lots = all.Where(l => (l.Center - t.Center).Length < N * G * 0.5f + 30f).ToList();
            foreach (var s in Hearthwick.Trade.Model.TraderSpots.Get(h)) keep.Add(s.At);
            foreach (var s in Hearthwick.Friends.Model.Shops.Get(h)) keep.Add(s.At);
            foreach (var s in Hearthwick.Runestones.Model.RuneStones.Get(h)) if (s.Cave < 0) keep.Add(s.At);
            yard = Hearthwick.Carriages.Model.CarriageYard.Get(h); records = Hearthwick.Records.Model.RecordSpot.Get(h); range = Hearthwick.Archery.Model.ArcherySpot.Get(h); cable = Hearthwick.CableCar.CableLine.Get(h);
        }

        /// <summary>The line of a town's wall on this ground, clear of these lots (a copy of the world's, for this takes a while), or null and why not.</summary>
        public static TownWall Make(Town t, Heightfield hf, IReadOnlyList<LotSite> lots, out Plots.Reason? why)
        {
            why = null;
            var r = new WallRoute(t, hf, lots);
            var w = r.Run();
            if (w == null) why = new Plots.Reason(Loc.N("There is no way round {0} for a wall: something stands in it on every side"), t.Name);
            return w;
        }

        /// <summary>What of these lots stands in a wall's way (null: nothing): it was worked out a while ago.</summary>
        public static LotSite InTheWay(TownWall w, IEnumerable<LotSite> lots)
        {
            foreach (var l in lots)
            {
                var (x0, z0, x1, z1) = Plots.Bounds(l);
                int nx = Math.Max(1, (int)MathF.Ceiling((x1 - x0) / 0.75f)), nz = Math.Max(1, (int)MathF.Ceiling((z1 - z0) / 0.75f));
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) if (w.Dist(new P2(x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz), 1f) < 0.3f) return l;
            }
            return null;
        }

        // ------------------------------------------------------------------ what may stand where

        float LotDist(P2 p) { float b = 99f; foreach (var l in lots) b = MathF.Min(b, WorldLayout.LotDist(p, l)); return b; }

        /// <summary>May something of the wall reach so far (r) round p? (Not the roads: who asks looks at those.)</summary>
        bool Free(P2 p, float r)
        {
            if (!WorldLayout.Inside(p.X, p.Z, 40f) || WorldLayout.Storm(p.X, p.Z) > 0f) return false;
            if (WorldLayout.PlazaEdgeDist(p, out _) < r + 3f || WorldLayout.SiteAt(p, r + 0.6f) != null || WorldLayout.FieldAt(p, r + 0.35f) != null) return false;
            foreach (var k in keep) if ((k - p).Length < r + 5.5f) return false;
            if (yard?.Near(p, r + 1f) == true || records?.Near(p, r + 1f) == true || range?.Near(p, r + 1f) == true || cable?.Blocks(p, r + 1f) == true) return false;
            foreach (var s in WorldLayout.Rail.Stations) if ((s.PlatformCenter - p).Length < 26f + r) return false;
            if (WorldLayout.RailDist(p) < r + 4f || WorldLayout.RiverEdgeDist(p) < r + 2f || WorldLayout.CoastDist(p.X, p.Z) < 8f) return false;
            return float.IsNaN(hf.WaterAt(p.X, p.Z)) && hf.Steepness(p.X, p.Z) < 34f;
        }

        /// <summary>What a metre of wall costs with its middle at p (negative: none can stand there).</summary>
        float Metre(P2 p)
        {
            float ld = LotDist(p), road = WorldLayout.RoadEdgeDist(p);
            if (ld < LotKeep || road < 2.6f || !Free(p, 1.75f)) return -1f;
            return 1f + MathF.Max(0f, hf.Steepness(p.X, p.Z) - 10f) / 14f + (ld < 9f ? (9f - ld) / 6f : 0f) + (road < 6f ? 0.6f : 0f);
        }

        bool Tower(P2 p) => LotDist(p) >= TowerKeep && WorldLayout.RoadEdgeDist(p) >= 4.2f && Free(p, 3.35f);

        /// <summary>The places along the roads where a gate could stand: straight, level, and nothing beside the road there.</summary>
        void FindGates()
        {
            foreach (var r in WorldLayout.Roads)
            {
                if (r.Width > 5.4f) continue;
                float along = 0f;
                for (int i = 0; i + 1 < r.Points.Count; i++)
                {
                    var a = r.Points[i]; var b = r.Points[i + 1]; float len = (b - a).Length;
                    var u = (b - a).Normalized;
                    for (float s = 1.5f - along % 1.5f; s < len; s += 1.5f)
                    {
                        var p = a + u * s;
                        float d = (p - town.Center).Length;
                        if (d < town.PlazaRadius + 20f || d > N * G * 0.5f - 12f) continue;
                        // (its road runs through it straight)
                        bool ok = true;
                        for (int q = -7; q <= 7 && ok; q += 2) ok = WorldLayout.RoadCenterDist(p + u * q, out var at) < 0.3f && at == r;
                        if (!ok) continue;
                        var o = u.Dot(p - town.Center) >= 0f ? u : u * -1f;
                        var g = new Gate { At = p, Out = o, Road = r, Y = hf.Height(p.X, p.Z) };
                        if (MathF.Abs(hf.Height(p.X + u.X * 5f, p.Z + u.Z * 5f) - hf.Height(p.X - u.X * 5f, p.Z - u.Z * 5f)) > 1f) continue;
                        var side = o.Right;
                        for (float x = -7.6f; x <= 7.61f && ok; x += 0.8f)
                            for (float z = -4.8f; z <= 4.41f && ok; z += 0.8f)
                            {
                                var q = p + side * x - o * z;
                                float h = hf.Height(q.X, q.Z) - g.Y;
                                ok = h < 1.7f && h > -2.6f && LotDist(q) >= 1f && Free(q, 0.3f) && (MathF.Abs(x) < TownWall.Way || WorldLayout.RoadEdgeDist(q) > 0.15f);
                            }
                        if (ok) gates.Add(g);
                    }
                    along += len;
                }
            }
        }

        P2 Pt(int i) => new(town.Center.X + (i % N - M) * G, town.Center.Z + (i / N - M) * G);

        // ------------------------------------------------------------------ the way round

        TownWall Run()
        {
            FindGates();
            System.Threading.Tasks.Parallel.For(0, N * N, i =>
            {
                var p = Pt(i);
                float c = Metre(p);
                for (int q = 0; q < 8 && c >= 0f; q++) if (Metre(p + new P2(MathF.Cos(q * 0.785f), MathF.Sin(q * 0.785f)) * 1.2f) < 0f) c = -1f;
                kind[i] = c >= 0f ? K.Wall : K.No;
                cost[i] = c;
                if (c >= 0f && WorldLayout.RoadEdgeDist(p) > 3.4f) return;
                // over a road only where a gate could stand, straight across
                foreach (var g in gates)
                {
                    var d = p - g.At;
                    if (MathF.Abs(d.Dot(g.Out)) > 1.2f || MathF.Abs(d.Dot(g.Out.Right)) > 7.4f) continue;
                    kind[i] = K.Road; cost[i] = 4f;
                    break;
                }
            });
            var must = town.Lots.Where(l => lots.Contains(l)).OrderBy(l => (l.Center - town.Center).Length).ToList();
            var more = lots.Where(l => l.Custom && (l.Center - town.Center).Length < town.Radius + 25f).OrderBy(l => (l.Center - town.Center).Length).ToList();
            var fresh = (K[])kind.Clone();
            while (true)
            {
                inside = must.Concat(more).ToList();
                Array.Copy(fresh, kind, kind.Length);
                for (int tries = 0; tries < 16; tries++)
                {
                    stuck = null;
                    if (Round() is { } w) return w;
                    if (Say != null) Say($"{inside.Count} lots, try {tries}: stuck at {stuck}");
                    if (stuck is not P2 bad) break;
                    for (int i = 0; i < kind.Length; i++) if ((Pt(i) - bad).Length < 7f) kind[i] = K.No;
                }
                // (what lies farthest out stays outside, players' plots first: the wall goes round it all the same)
                if (more.Count > 0) more.RemoveAt(more.Count - 1);
                else if (must.Count > town.Lots.Count * 0.6f && must.Count > 1) must.RemoveAt(must.Count - 1);
                else return null;
            }
        }

        TownWall Round()
        {
            var way = Cheapest();
            if (way == null) return null;
            // begun in the middle of a stretch of plain wall
            int n = way.Count;
            var crossing = way.Select(i => kind[i] == K.Road).ToArray();
            if (!crossing.Any(x => x)) return null;
            int st = 0, run = 0, best = -1;
            for (int i = 0; i < 2 * n; i++) { run = crossing[i % n] ? 0 : run + 1; if (run > best && run <= n) { best = run; st = (i - run / 2 + n) % n; } }
            way = way.Skip(st).Concat(way.Take(st)).ToList();
            var over = new List<(int A, int B)>();
            for (int i = 0; i < n; i++)
            {
                if (kind[way[i]] != K.Road) continue;
                int j = i; while (j + 1 < n && kind[way[j + 1]] == K.Road) j++;
                over.Add((i, j)); i = j;
            }
            // each crossing's likeliest gates, and the wall from one to the next by its towers, for every pair of them
            var cands = new List<List<Gate>>();
            foreach (var (a, b) in over)
            {
                var m = (Pt(way[a]) + Pt(way[b])) * 0.5f;
                var near = gates.Where(g => (g.At - m).Length < 13f).OrderBy(g => (g.At - m).Length).ToList();
                var few = new List<Gate>();
                foreach (var g in near) if (few.Count < 5 && few.All(f => (f.At - g.At).Length > 2.5f)) few.Add(g);
                if (few.Count == 0) { stuck = m; return null; }
                cands.Add(few);
            }
            int c = over.Count;
            var arcs = new (float Cost, List<P2> Towers)[c][,];
            for (int k = 0; k < c; k++)
            {
                int from = over[k].B + 1, to = over[(k + 1) % c].A - 1 + (k + 1 == c ? n : 0);
                var cells = new List<P2>();
                for (int i = from; i <= to; i++) cells.Add(Pt(way[i % n]));
                arcs[k] = Arc(cands[k], cells, cands[(k + 1) % c]);
                bool any = false;
                foreach (var x in arcs[k]) any |= x.Towers != null;
                if (!any) { stuck ??= cells.Count > 0 ? cells[cells.Count / 2] : cands[k][0].At; return null; }
            }
            // the best gates together, all the way round
            float win = float.PositiveInfinity;
            int[] pick = null;
            for (int first = 0; first < cands[0].Count; first++)
            {
                var at = new float[c + 1][]; var by = new int[c + 1][];
                at[0] = Enumerable.Range(0, cands[0].Count).Select(i => i == first ? 0f : float.PositiveInfinity).ToArray();
                for (int k = 0; k < c; k++)
                {
                    int m = cands[(k + 1) % c].Count;
                    at[k + 1] = Enumerable.Repeat(float.PositiveInfinity, m).ToArray(); by[k + 1] = new int[m];
                    for (int i = 0; i < cands[k].Count; i++) for (int j = 0; j < m; j++)
                        if (arcs[k][i, j].Towers != null && at[k][i] + arcs[k][i, j].Cost is float v && v < at[k + 1][j]) { at[k + 1][j] = v; by[k + 1][j] = i; }
                }
                if (at[c][first] >= win) continue;
                win = at[c][first];
                pick = new int[c + 1];
                pick[c] = first;
                for (int k = c; k > 0; k--) pick[k - 1] = by[k][pick[k]];
            }
            if (pick == null) { stuck = cands[0][0].At; return null; }
            var w = new TownWall { Town = town.Id };
            for (int k = 0; k < c; k++)
            {
                var g = cands[k][pick[k]];
                w.Posts.Add(new WallPost { Kind = WallPostKind.Gate, At = g.At, Out = g.Out, Road = g.Y });
                foreach (var p in arcs[k][pick[k], pick[k + 1]].Towers) w.Posts.Add(new WallPost { Kind = WallPostKind.Hat, At = p });
            }
            // the widest road's gate is the first
            int lead = Enumerable.Range(0, w.Posts.Count).Where(i => w.Posts[i].Gate).OrderByDescending(i => WidthAt(w.Posts[i].At)).ThenBy(i => w.Posts[i].At.X).First();
            var turned = w.Posts.Skip(lead).Concat(w.Posts.Take(lead)).ToList();
            w.Posts.Clear(); w.Posts.AddRange(turned);
            return Finish(w);
        }

        static float WidthAt(P2 p) => WorldLayout.RoadCenterDist(p, out var r) < 5f ? r.Width : 0f;

        /// <summary>The cheapest way round the plaza that has all lots of `inside` within it, as cells, or null.</summary>
        List<int> Cheapest()
        {
            var co = new float[N * N];
            for (int i = 0; i < co.Length; i++) co[i] = kind[i] == K.No ? float.PositiveInfinity : cost[i];
            var c = town.Center;
            foreach (var l in inside)
            {
                float len = (l.Center - c).Length;
                for (float s = 0; s <= len; s += 0.7f)
                {
                    var p = c + (l.Center - c) * (s / MathF.Max(0.01f, len));
                    int ix = M + (int)MathF.Round((p.X - c.X) / G), iz = M + (int)MathF.Round((p.Z - c.Z) / G);
                    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int q = (iz + b) * N + ix + a; if (q >= 0 && q < co.Length) co[q] = float.PositiveInfinity; }
                }
            }
            float best = float.PositiveInfinity;
            List<int> way = null;
            const int n2 = N * N;
            var dist = new float[n2 * 2]; var from = new int[n2 * 2];
            var pq = new PriorityQueue<int, float>();
            for (int sx = M + 1; sx < N - 1; sx++)
            {
                int s0 = M * N + sx;
                if (float.IsInfinity(co[s0])) continue;
                Array.Fill(dist, float.PositiveInfinity); pq.Clear();
                dist[s0] = 0f; from[s0] = -1; pq.Enqueue(s0, 0f);
                int goal = s0 + n2;
                while (pq.TryDequeue(out int u, out float du))
                {
                    if (du > dist[u]) continue;
                    if (du >= best) break;
                    if (u == goal) { best = du; way = new(); for (int v = u; v >= 0; v = from[v]) way.Add(v % n2); break; }
                    int lay = u / n2, q = u % n2, x = q % N, z = q / N;
                    for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, zz = z + dz;
                        if (dx == 0 && dz == 0 || xx < 0 || zz < 0 || xx >= N || zz >= N) continue;
                        int w = zz * N + xx;
                        if (float.IsInfinity(co[w])) continue;
                        int l2 = x > M && xx > M && (z == M && zz == M + 1 || z == M + 1 && zz == M) ? lay ^ 1 : lay;
                        float nd = du + (co[q] + co[w]) * 0.5f * G * (dx != 0 && dz != 0 ? 1.4142f : 1f);
                        int o = l2 * n2 + w;
                        if (nd < dist[o]) { dist[o] = nd; from[o] = u; pq.Enqueue(o, nd); }
                    }
                }
            }
            if (way == null) return null;
            way.RemoveAt(way.Count - 1);
            return way;
        }

        /// <summary>What a straight stretch costs, or -1.</summary>
        float Straight(P2 a, P2 b, float skipA, float skipB)
        {
            float len = (b - a).Length, sum = 0f;
            var u = (b - a).Normalized;
            for (float s = skipA; s <= len - skipB; s += 1f) { float c = Metre(a + u * s); if (c < 0f) return -1f; sum += c; }
            return sum;
        }

        /// <summary>The wall between two crossings: from each likely gate of the one to each of the other, by towers on the way found. The towers
        /// of each pair (none is fine; null: it cannot be done).</summary>
        (float, List<P2>)[,] Arc(List<Gate> from, List<P2> cells, List<Gate> to)
        {
            var res = new (float, List<P2>)[from.Count, to.Count];
            var pts = cells.Where(Tower).ToList();
            int n = pts.Count, far = -1;
            const int Reach = 26;
            var seg = new float[n, Reach + 1];
            System.Threading.Tasks.Parallel.For(0, n, i =>
            {
                for (int j = i + 1; j < n && j - i <= Reach; j++)
                {
                    float l = (pts[j] - pts[i]).Length;
                    seg[i, j - i] = l < MinRun || l > MaxRun ? -1f : Straight(pts[i], pts[j], 0f, 0f);
                }
            });
            // (a gate's own axis: how the wall may leave it. Out before it only a little, or one would walk into its drum)
            (P2 Port, float Cost) Leave(Gate g, P2 to, bool least)
            {
                var side = g.Out.Right;
                float s = side.Dot(to - g.At) > 0f ? 1f : -1f;
                var port = g.At + side * (s * TownWall.Shoulder);
                var d = to - port; float l = d.Length;
                if (l > MaxRun || least && l < MinPort) return (port, -1f);
                float ahead = d.Dot(side * s) / l, outw = d.Dot(g.Out) / l;
                if (ahead < 0.62f || outw > 0.33f) return (port, -1f);
                return (port, 4f * (1f - ahead));
            }
            float Turn(P2 a, P2 b, P2 c) { float cos = (b - a).Normalized.Dot((c - b).Normalized); return cos < -0.08f ? -1f : 9f + 5f * (1f - cos); }
            var last = new float[n, to.Count];
            for (int i = 0; i < n; i++) for (int k = 0; k < to.Count; k++)
            {
                var (port, c) = Leave(to[k], pts[i], true);
                float s = c < 0f ? -1f : Straight(pts[i], port, 0f, 3.4f);
                last[i, k] = s < 0f ? -1f : s + c;
            }
            for (int f = 0; f < from.Count; f++)
            {
                // best[i, d]: by way of tower i, come to it from the tower d before it (d = 0: from the gate itself)
                var best = new float[n, Reach + 1]; var by = new int[n, Reach + 1];
                var win = Enumerable.Repeat(float.PositiveInfinity, to.Count).ToArray(); var end = new (int I, int D)[to.Count];
                for (int i = 0; i < n; i++)
                {
                    for (int d = 0; d <= Reach; d++) best[i, d] = float.PositiveInfinity;
                    var (port, c) = Leave(from[f], pts[i], true);
                    float s0 = c < 0f ? -1f : Straight(port, pts[i], 3.4f, 0f);
                    if (s0 >= 0f) best[i, 0] = s0 + c;
                    for (int d = 1; d <= Math.Min(i, Reach); d++)
                    {
                        int h = i - d;
                        if (seg[h, d] <= 0f) continue;
                        for (int e = 0; e <= Math.Min(h, Reach); e++)
                        {
                            if (float.IsInfinity(best[h, e])) continue;
                            var before = e == 0 ? Leave(from[f], pts[h], false).Port : pts[h - e];
                            float t = Turn(before, pts[h], pts[i]);
                            if (t >= 0f && best[h, e] + t + seg[h, d] is float v && v < best[i, d]) { best[i, d] = v; by[i, d] = e; }
                        }
                    }
                    for (int d = 0; d <= Math.Min(i, Reach); d++)
                    {
                        if (float.IsInfinity(best[i, d])) continue;
                        far = Math.Max(far, i);
                        for (int k = 0; k < to.Count; k++)
                        {
                            if (last[i, k] < 0f) continue;
                            var before = d == 0 ? Leave(from[f], pts[i], false).Port : pts[i - d];
                            float t = Turn(before, pts[i], Leave(to[k], pts[i], false).Port);
                            if (t >= 0f && best[i, d] + t + last[i, k] is float v && v < win[k]) { win[k] = v; end[k] = (i, d); }
                        }
                    }
                }
                for (int k = 0; k < to.Count; k++)
                {
                    if (float.IsInfinity(win[k])) continue;
                    var list = new List<P2>();
                    var (i, d) = end[k];
                    while (true) { list.Add(pts[i]); if (d == 0) break; int e = by[i, d]; i -= d; d = e; }
                    list.Reverse();
                    res[f, k] = (win[k], list);
                }
            }
            if (far >= 0) { int q = Math.Min(n - 1, far + 3); stuck = pts[q]; }
            else if (cells.Count > 0) stuck = cells[Math.Min(cells.Count - 1, 6)];
            return res;
        }

        // ------------------------------------------------------------------ how high, and the stairs

        TownWall Finish(TownWall w)
        {
            bool hat = true;
            foreach (var p in w.Posts)
            {
                if (p.Gate) { hat = true; p.Walk = p.Road + TownWall.High; continue; }
                p.Kind = hat ? WallPostKind.Hat : WallPostKind.Open; hat = !hat;
                float g = float.MinValue;
                for (int a = 0; a < 8; a++) g = MathF.Max(g, hf.Height(p.At.X + 3.2f * MathF.Cos(a * 0.785f), p.At.Z + 3.2f * MathF.Sin(a * 0.785f)));
                p.Walk = g + TownWall.High;
            }
            w.Join();
            int n = w.Posts.Count;
            for (int round = 0; round < 40; round++)
            {
                bool still = true;
                for (int i = 0; i < n; i++)
                {
                    var r = w.Runs[i]; var a = w.Posts[r.From]; var b = w.Posts[r.To];
                    float room = MathF.Max(2f, r.Long - 4.5f);
                    if (a.Walk < b.Walk - Slope * room - 0.01f) { a.Walk = b.Walk - Slope * room; still = false; }
                    if (b.Walk < a.Walk - Slope * room - 0.01f) { b.Walk = a.Walk - Slope * room; still = false; }
                    float lack = 0f;
                    for (float s = 0; s <= r.Long; s += 1f)
                        foreach (float o in new[] { -TownWall.Foot, TownWall.Foot })
                        {
                            var p = r.At(s, o);
                            lack = MathF.Max(lack, hf.Height(p.X, p.Z) + Least - (a.Walk + (b.Walk - a.Walk) * s / r.Long));
                        }
                    if (lack > 0.01f) { a.Walk += lack; b.Walk += lack; still = false; }
                }
                if (still) break;
            }
            w.Join();
            // the tower's outside: away from the middle of the two stretches that meet in it
            for (int i = 0; i < n; i++) if (!w.Posts[i].Gate) w.Posts[i].Out = (w.Runs[i].Out + w.Runs[(i + n - 1) % n].Out).Normalized;
            for (int i = 0; i < n; i++)
            {
                var r = w.Runs[i];
                float len = 0f;
                int end = w.Posts[r.From].Gate && (len = Climb(r, true)) > 0f ? 1 : w.Posts[r.To].Gate && (len = Climb(r, false)) > 0f ? 2 : 0;
                w.Stairs.Add((end, end == 0 ? 0f : len));
            }
            if (w.Stairs.All(s => s.End == 0)) { stuck = null; return null; }
            return TownWall.FromJson(w.ToJson());   // (as it will be read again, to the millimetre)
        }

        /// <summary>How long the stairs are that lead up along a stretch to its beginning (or its end), 0: there is no room for any.</summary>
        float Climb(WallRun r, bool start)
        {
            float S(float s) => start ? s : r.Long - s;
            float y = r.WalkAt(S(StairTop)), s = StairTop;
            while (true)
            {
                if (s > r.Long - 4.2f) return 0f;
                var p = r.At(S(s), -TownWall.StairOut);
                if (y <= hf.Height(p.X, p.Z)) break;
                s += 0.1f; y -= 0.1f * StairSlope;
            }
            for (float q = 0f; q <= s + 1.4f; q += 0.5f)
                for (float o = 1.2f; o <= 2.8f; o += 0.4f)
                {
                    var p = r.At(S(q), -o);
                    if (LotDist(p) < 0.6f || WorldLayout.RoadEdgeDist(p) < 0.1f && q > s || q <= s && WorldLayout.RoadEdgeDist(p) < 0.4f || !Free(p, 0.1f)) return 0f;
                }
            return s;
        }
        /// <summary>The landing at the top of the stairs is so long, and so steep they are.</summary>
        public const float StairTop = 1.5f, StairSlope = 0.62f;
    }
}
