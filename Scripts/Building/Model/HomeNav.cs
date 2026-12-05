// Where a lot's residents can walk (engine-free, so the tests check it): a graph over the lot's tiles. Floor tiles of
// the rooms on every level and the open ground of the lot are nodes; neighbours are joined where no wall stands between
// them (a door lets them through, a fence does not, a gate does), diagonally only across open floor. Stairs join the
// tile in front of their foot to a tile beside their top on the floor above (a ladder: two Ladder nodes, one above
// the other, in its tile and its hatch), a tower's door joins the tiles on either
// side of its round wall, and a row of street nodes runs along the lot's front edge (the way out). Solid furniture
// blocks its tiles. Beds and seats are spots: where a resident lies down or sits (the seats' places: Seating.cs), and
// the tile to walk to first.
//
// Positions are lot-local metres (x along the lot's width, z from its front edge, y above the lot's ground).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public readonly record struct NavPoint(float X, float Y, float Z, int Level);

    public enum NavKind : byte { Room, Yard, Street, Stair, Door, Ladder }

    /// <summary>A bed or a seat: where the body goes (a bed: the rig's feet on the mattress; a seat: the point on it under
    /// the hips, Y the seat's height, Building/Model/Seating.cs) and the node to walk to before getting in.</summary>
    public sealed class NavSpot
    {
        public long PropUid;
        public int Slot, Level;
        /// <summary>The tiles to step in from, best first (a bed against a cupboard may have one only reached from the other
        /// side).</summary>
        public List<int> Approaches = new();
        public int Approach => Approaches.Count > 0 ? Approaches[0] : -1;
        /// <summary>The best tile to step in from that a search reached (-1: none).</summary>
        public int ApproachIn((float[] Cost, int[] From) s) => Approaches.FirstOrDefault(n => s.Cost[n] < float.MaxValue, -1);
        public bool Bed;
        public float X, Y, Z;
        /// <summary>Lot-local yaw of the rig (a yaw of y faces (-sin y, -cos y)). Lying in a bed, the head points the
        /// other way: toward the headboard.</summary>
        public float Yaw;
        /// <summary>A seat: how far it runs on in front of the hips (the rig's legs follow it: CharacterRig.SitReach), where
        /// one stands to sit down and gets up to (lot-local x, z) and the floor there.</summary>
        public float Reach, StandX, StandZ, Floor;
        public (long, int) Key => (PropUid, Slot);
    }

    public sealed class HomeNav
    {
        // the building's sizes (BuildingDims, which the model can't see where the server compiles it; ModelTest checks they match)
        public const float Tile = 1.5f, Foundation = 0.25f, StoryH = 2.8f;
        public static float FloorY(int level) => Foundation + level * StoryH;

        public readonly LotModel Model;
        readonly List<NavPoint> pos = new();
        readonly List<NavKind> kind = new();
        readonly List<List<(int To, float Cost)>> adj = new();
        readonly int[][] tileNode;
        public readonly List<int> Street = new();
        public readonly List<NavSpot> Beds = new();
        public readonly List<NavSpot> Seats = new();

        public int Count => pos.Count;
        public NavPoint Pos(int n) => pos[n];
        public NavKind Kind(int n) => kind[n];
        public IEnumerable<int> Nodes(NavKind k) { for (int i = 0; i < pos.Count; i++) if (kind[i] == k) yield return i; }
        public bool Indoors(int n) => kind[n] is NavKind.Room or NavKind.Stair or NavKind.Ladder || (kind[n] == NavKind.Door && pos[n].Level > 0);
        public int TileNode(int level, int x, int z) => level < 0 || level >= LotModel.MaxLevels || !Model.InBounds(x, z) ? -1 : tileNode[level][z * Model.W + x];

        public static bool IsBed(string propId) => propId is "bed" or "bed_double";

        HomeNav(LotModel m)
        {
            Model = m;
            tileNode = new int[LotModel.MaxLevels][];
            for (int l = 0; l < LotModel.MaxLevels; l++) { tileNode[l] = new int[m.W * m.D]; Array.Fill(tileNode[l], -1); }
        }

        int Add(NavPoint p, NavKind k)
        {
            pos.Add(p); kind.Add(k); adj.Add(new List<(int, float)>());
            return pos.Count - 1;
        }

        void Link(int a, int b, float cost)
        {
            if (a < 0 || b < 0 || a == b) return;
            adj[a].Add((b, cost)); adj[b].Add((a, cost));
        }

        static float Dist(NavPoint a, NavPoint b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));

        static Edge EdgeBetween(int l, (int X, int Z) a, (int X, int Z) b)
        {
            if (b.X == a.X + 1) return new Edge(l, b.X, a.Z, true);
            if (b.X == a.X - 1) return new Edge(l, a.X, a.Z, true);
            if (b.Z == a.Z + 1) return new Edge(l, a.X, b.Z, false);
            return new Edge(l, a.X, a.Z, false);
        }

        /// <summary>Can one step from tile a to the next tile b (orthogonal) on a level? Through a door, past a gate.</summary>
        bool Pass(int l, (int X, int Z) a, (int X, int Z) b, bool openOnly = false)
        {
            var e = EdgeBetween(l, a, b);
            if (Model.IsWall(e))
                return !openOnly && !Model.ArcCovers(e) && Model.Openings.TryGetValue(e, out var o) && o.Kind == "door";
            if (l == 0 && Model.Fences.TryGetValue(e, out var f)) return !openOnly && f.Gate;
            return true;
        }

        public static HomeNav Build(LotModel m)
        {
            var nav = new HomeNav(m);
            nav.Construct();
            return nav;
        }

        void Construct()
        {
            var m = Model;
            // what blocks: solid furniture, and every stair (their own link climbs them)
            var blocked = new HashSet<(int, int, int)>();
            foreach (var p in m.Props)
            {
                var info = PropInfos.Get(p.Id);
                if (info == null || !(info.Stairs || (info.Solid && !info.Flat))) continue;
                foreach (var (x, z) in m.FootprintTiles(p)) blocked.Add((p.Level, x, z));
            }
            var holes = new HashSet<(int, int)>[LotModel.MaxLevels];
            for (int l = 1; l < LotModel.MaxLevels; l++) holes[l] = m.StairHoles(l);

            // tiles
            for (int l = 0; l < LotModel.MaxLevels; l++)
                for (int z = 0; z < m.D; z++)
                    for (int x = 0; x < m.W; x++)
                    {
                        int room = m.RoomAt(l, x, z);
                        if (l > 0 && (room == 0 || holes[l].Contains((x, z)))) continue;
                        // (a tower's empty corner tiles: its round wall runs through them)
                        if (room == 0 && m.CurveAt(0, x, z) != null) continue;
                        if (blocked.Contains((l, x, z))) continue;
                        float y = room != 0 ? FloorY(l) : 0f;
                        tileNode[l][z * m.W + x] = Add(new NavPoint((x + 0.5f) * Tile, y, (z + 0.5f) * Tile, l), room != 0 ? NavKind.Room : NavKind.Yard);
                    }
            const float Diag = 1.41421356f;
            for (int l = 0; l < LotModel.MaxLevels; l++)
                for (int z = 0; z < m.D; z++)
                    for (int x = 0; x < m.W; x++)
                    {
                        int a = TileNode(l, x, z);
                        if (a < 0) continue;
                        if (TileNode(l, x + 1, z) is int r && r >= 0 && Pass(l, (x, z), (x + 1, z))) Link(a, r, 1f);
                        if (TileNode(l, x, z + 1) is int d && d >= 0 && Pass(l, (x, z), (x, z + 1))) Link(a, d, 1f);
                        // diagonals: only across open floor (no wall, door or fence on any of the four edges)
                        foreach (int dx in new[] { -1, 1 })
                        {
                            int c = TileNode(l, x + dx, z + 1);
                            if (c < 0 || TileNode(l, x + dx, z) < 0 || TileNode(l, x, z + 1) < 0) continue;
                            if (Pass(l, (x, z), (x + dx, z), true) && Pass(l, (x, z), (x, z + 1), true)
                                && Pass(l, (x + dx, z), (x + dx, z + 1), true) && Pass(l, (x, z + 1), (x + dx, z + 1), true))
                                Link(a, c, Diag);
                        }
                    }

            // the street along the front edge: always joined up, and into the lot wherever its front row lets them through
            int prev = -1;
            for (int x = -1; x <= m.W; x++)
            {
                int s = Add(new NavPoint((x + 0.5f) * Tile, 0f, -0.7f, 0), NavKind.Street);
                Street.Add(s);
                Link(prev, s, 1f);
                prev = s;
                int t = TileNode(0, x, 0);
                if (t >= 0 && Pass(0, (x, 0), (x, -1))) Link(t, s, 1f);
            }

            Stairs();
            TowerDoors();
            Spots();
        }

        void Stairs()
        {
            var m = Model;
            foreach (var p in m.Props)
            {
                if (PropInfos.Get(p.Id)?.Stairs != true || p.Level + 1 >= LotModel.MaxLevels) continue;
                int lo = p.Level, hi = p.Level + 1;
                var tiles = m.FootprintTiles(p).ToList();
                var (fx, fz) = LotModel.PropFront(p);
                if (PropInfos.Get(p.Id).Ladder)
                {
                    // a ladder: on at its foot from any side one can step in from, straight up, off onto the floor by the hatch
                    if (m.LadderExit(p) is not (int X, int Z) exit || TileNode(hi, exit.X, exit.Z) < 0) continue;
                    var at = (p.X, p.Z);
                    var feet = new List<int>();
                    foreach (var (dx, dz) in new[] { (fx, fz), (-fz, fx), (fz, -fx), (-fx, -fz) })
                    {
                        int n = TileNode(lo, p.X + dx, p.Z + dz);
                        if (n >= 0 && Pass(lo, at, (p.X + dx, p.Z + dz))) feet.Add(n);
                    }
                    if (feet.Count == 0) continue;
                    var (lx, lz) = LadderStand(p, false);
                    var (hx, hz) = LadderStand(p, true);
                    var footP = new NavPoint(lx, FloorY(lo), lz, lo);
                    var headP = new NavPoint(hx, FloorY(hi), hz, hi);
                    int lf = Add(footP, NavKind.Ladder), lh = Add(headP, NavKind.Ladder);
                    Link(lf, lh, Dist(footP, headP) * 1.5f);
                    foreach (var n in feet) Link(n, lf, Dist(pos[n], footP));
                    Link(lh, TileNode(hi, exit.X, exit.Z), Dist(headP, pos[TileNode(hi, exit.X, exit.Z)]));
                    continue;
                }
                // the foot of the stairs is the tile furthest toward its front, the top the one furthest back
                var foot = tiles.OrderByDescending(t => t.X * fx + t.Z * fz).First();
                var top = tiles.OrderBy(t => t.X * fx + t.Z * fz).First();
                (int X, int Z) sideA = (-fz, fx), sideB = (fz, -fx);
                var bottomP = new NavPoint((foot.X + 0.5f + fx * 0.5f) * Tile, FloorY(lo), (foot.Z + 0.5f + fz * 0.5f) * Tile, lo);
                // (the top tread, just short of the stairs' back edge)
                float back = 0.5f * Tile - 0.3f;
                var topP = new NavPoint((top.X + 0.5f) * Tile - fx * back, FloorY(hi), (top.Z + 0.5f) * Tile - fz * back, hi);
                var ins = new List<int>();
                foreach (var (dx, dz) in new[] { (fx, fz), sideA, sideB })
                {
                    var c = (foot.X + dx, foot.Z + dz);
                    int n = TileNode(lo, c.Item1, c.Item2);
                    if (n >= 0 && Pass(lo, foot, c)) ins.Add(n);
                }
                var outs = new List<int>();
                foreach (var (dx, dz) in new[] { (-fx, -fz), sideA, sideB })
                {
                    var c = (top.X + dx, top.Z + dz);
                    int n = TileNode(hi, c.Item1, c.Item2);
                    if (n >= 0 && m.RoomAt(hi, top.X, top.Z) != 0 && Pass(hi, top, c)) outs.Add(n);
                }
                if (ins.Count == 0 || outs.Count == 0) continue;
                int b = Add(bottomP, NavKind.Stair), t = Add(topP, NavKind.Stair);
                Link(b, t, Dist(bottomP, topP));
                foreach (var n in ins) Link(n, b, Dist(pos[n], bottomP));
                foreach (var n in outs) Link(t, n, Dist(topP, pos[n]));
            }
        }

        /// <summary>How far behind the middle of a ladder's tile (toward the prop's back, where the ladder leans) the
        /// climber's feet are at its foot and at its top: an arm's length in front of the leaning ladder.</summary>
        public const float LadderFootBack = 0.10f, LadderTopBack = 0.28f;

        /// <summary>Where one stands on a ladder (lot-local x, z), at its foot or at its top.</summary>
        public static (float X, float Z) LadderStand(Prop p, bool top)
        {
            var (fx, fz) = LotModel.PropFront(p);
            float back = top ? LadderTopBack : LadderFootBack;
            return ((p.X + 0.5f) * Tile - fx * back, (p.Z + 0.5f) * Tile - fz * back);
        }

        void TowerDoors()
        {
            var m = Model;
            foreach (var (sl, o) in m.ArcOpenings)
            {
                if (o.Kind != "door" || m.RoundAt(sl.Level, sl.Cx, sl.Cz) is not Round r) continue;
                int room = m.RoomOf(r);
                float a = r.Angle(sl.Slot), dx = MathF.Sin(a), dz = -MathF.Cos(a);
                int Find(float from, float step, bool inside)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float d = from + step * i;
                        int x = (int)MathF.Floor(r.Cx + dx * d), z = (int)MathF.Floor(r.Cz + dz * d);
                        int n = TileNode(sl.Level, x, z);
                        if (n >= 0 && (m.RoomAt(sl.Level, x, z) == room) == inside) return n;
                    }
                    return -1;
                }
                int inN = Find(r.R - 0.5f, -0.4f, true), outN = Find(r.R + 0.5f, 0.4f, false);
                if (inN < 0 || outN < 0) continue;
                var dp = new NavPoint((r.Cx + dx * r.R) * Tile, FloorY(sl.Level), (r.Cz + dz * r.R) * Tile, sl.Level);
                int door = Add(dp, NavKind.Door);
                Link(inN, door, Dist(pos[inN], dp));
                Link(door, outN, Dist(dp, pos[outN]));
            }
        }

        void Spots()
        {
            var m = Model;
            foreach (var p in m.Props)
            {
                if (!IsBed(p.Id)) continue;
                var tiles = m.FootprintTiles(p).ToList();
                if (tiles.Count == 0) continue;
                var (fx, fz) = LotModel.PropFront(p);
                float cx = ((float)tiles.Average(t => t.X) + 0.5f) * Tile, cz = ((float)tiles.Average(t => t.Z) + 0.5f) * Tile;
                // across the prop's width: its own +x, turned with it (the same turn takes its -z to the front)
                float sx = -fz, sz = fx;
                int room = m.RoomAt(p.Level, tiles[0].X, tiles[0].Z);
                float floor = room != 0 ? FloorY(p.Level) : 0f;
                float yaw = MathF.Atan2(-fx, -fz);
                var along = p.Id == "bed_double" ? new[] { -0.53f, 0.53f } : new[] { 0f };
                for (int i = 0; i < along.Length; i++)
                {
                    // the feet a little in front of the middle, so the head lies on the pillow at the back
                    float ox = cx + sx * along[i] + fx * 0.1f, oz = cz + sz * along[i] + fz * 0.1f;
                    var spot = new NavSpot { PropUid = p.Uid, Slot = i, Level = p.Level, Bed = true, X = ox, Y = floor + 0.68f, Z = oz, Yaw = yaw, Floor = floor };
                    spot.Approaches = ApproachesFor(p, tiles, (fx, fz), ox, oz, true);
                    if (spot.Approaches.Count == 0) continue;
                    Beds.Add(spot);
                }
            }
            // seats: the places Seating gives (each the way it faces first), stepped onto from the tile nearest where one
            // stands to sit down
            foreach (var ls in Seating.InLot(m))
            {
                var p = m.Props.Find(q => q.Uid == ls.PropUid);
                var tiles = p != null ? m.FootprintTiles(p).ToList() : null;
                if (tiles == null || tiles.Count == 0) continue;
                var (stx, stz) = ls.Stand;
                var spot = new NavSpot
                {
                    PropUid = ls.PropUid, Slot = ls.Slot, Level = ls.Level, X = ls.X, Y = ls.Top, Z = ls.Z, Yaw = ls.Yaw,
                    Reach = ls.Reach, StandX = stx, StandZ = stz, Floor = ls.Floor,
                };
                // standing on the seat's own tiles: from whichever tile next to it is nearest; on the next tile (a picnic
                // table's, behind its bench): from that tile only, when it is open floor
                var st = ((int)MathF.Floor(stx / Tile), (int)MathF.Floor(stz / Tile));
                if (tiles.Contains(st)) spot.Approaches = ApproachesFor(p, tiles, LotModel.PropFront(p), stx, stz, false);
                else
                {
                    int n = TileNode(ls.Level, st.Item1, st.Item2);
                    var next = tiles.Where(t => Math.Abs(t.X - st.Item1) + Math.Abs(t.Z - st.Item2) == 1).ToList();
                    if (n >= 0 && next.Count > 0 && Pass(ls.Level, next[0], st)) spot.Approaches.Add(n);
                }
                if (spot.Approaches.Count == 0) continue;
                Seats.Add(spot);
            }
        }

        /// <summary>The free tiles next to a prop to step in from, best first: beside a bed, nearest the place on it; for a
        /// seat, nearest where one stands to sit down (ox, oz).</summary>
        List<int> ApproachesFor(Prop p, List<(int X, int Z)> tiles, (int X, int Z) front, float ox, float oz, bool bed)
        {
            var set = tiles.ToHashSet();
            var found = new List<(int N, float Score)>();
            foreach (var t in tiles)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var c = (t.X + dx, t.Z + dz);
                    if (set.Contains(c)) continue;
                    int n = TileNode(p.Level, c.Item1, c.Item2);
                    if (n < 0 || !Pass(p.Level, t, c)) continue;
                    var np = pos[n];
                    float d = MathF.Sqrt((np.X - ox) * (np.X - ox) + (np.Z - oz) * (np.Z - oz));
                    // a bed: from a side (its foot end next); a seat: from the tile nearest its stand point
                    bool fromFront = dx == front.X && dz == front.Z;
                    bool fromBack = dx == -front.X && dz == -front.Z;
                    float score = bed ? d + (fromBack ? 9f : fromFront ? 1.5f : 0f) : d;
                    found.Add((n, score));
                }
            return found.OrderBy(f => f.Score).Select(f => f.N).Distinct().ToList();
        }

        // ---- finding the way

        /// <summary>The node nearest to a lot-local point (on the floor its height is closest to).</summary>
        public int Nearest(float x, float y, float z)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < pos.Count; i++)
            {
                var p = pos[i];
                float d = (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) + 9f * (p.Y - y) * (p.Y - y);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>The shortest way from a node to every other (cost, and the node it came from).</summary>
        public (float[] Cost, int[] From) Search(int from)
        {
            var cost = new float[pos.Count];
            var prev = new int[pos.Count];
            Array.Fill(cost, float.MaxValue);
            Array.Fill(prev, -1);
            if (from < 0 || from >= pos.Count) return (cost, prev);
            cost[from] = 0;
            var open = new PriorityQueue<int, float>();
            open.Enqueue(from, 0);
            while (open.TryDequeue(out int n, out float c))
            {
                if (c > cost[n]) continue;
                foreach (var (to, w) in adj[n])
                {
                    float nc = c + w;
                    if (nc >= cost[to]) continue;
                    cost[to] = nc; prev[to] = n;
                    open.Enqueue(to, nc);
                }
            }
            return (cost, prev);
        }

        /// <summary>The nodes from one to another (both included), or null when there is no way.</summary>
        public static List<int> PathTo((float[] Cost, int[] From) s, int to)
        {
            if (to < 0 || to >= s.Cost.Length || s.Cost[to] == float.MaxValue) return null;
            var list = new List<int>();
            for (int n = to; n >= 0; n = s.From[n]) list.Add(n);
            list.Reverse();
            return list;
        }

        public List<int> Path(int from, int to) => PathTo(Search(from), to);

        public List<NavPoint> Points(List<int> nodes) => nodes?.Select(n => pos[n]).ToList();

        /// <summary>A text map of each floor for debugging: '.' floor and ',' open ground reached from `from` (':' and ';'
        /// not reached), '#' blocked by furniture or a wall-less gap, 'b' a bed's step-in tile, 's' a seat's, the street
        /// row on top ('=' reached, '-' not), and the stair and tower door links listed below.</summary>
        public string Describe(int from)
        {
            var s = Search(from);
            bool R(int n) => n >= 0 && s.Cost[n] < float.MaxValue;
            var sb = new System.Text.StringBuilder();
            var bedIn = Beds.SelectMany(b => b.Approaches).ToHashSet();
            var seatIn = Seats.SelectMany(b => b.Approaches).ToHashSet();
            for (int l = 0; l <= Math.Max(0, Model.TopLevel); l++)
            {
                sb.Append($"level {l}\n");
                if (l == 0) { foreach (var n in Street) sb.Append(R(n) ? '=' : '-'); sb.Append('\n'); }
                for (int z = 0; z < Model.D; z++)
                {
                    sb.Append(l == 0 ? " " : "");
                    for (int x = 0; x < Model.W; x++)
                    {
                        int n = TileNode(l, x, z);
                        char ch = n < 0 ? (Model.RoomAt(l, x, z) != 0 ? '#' : ' ')
                            : bedIn.Contains(n) ? (R(n) ? 'b' : 'B') : seatIn.Contains(n) ? (R(n) ? 's' : 'S')
                            : kind[n] == NavKind.Room ? (R(n) ? '.' : ':') : (R(n) ? ',' : ';');
                        if (n == from) ch = '@';
                        sb.Append(ch);
                    }
                    sb.Append('\n');
                }
            }
            foreach (var n in Nodes(NavKind.Stair)) sb.Append($"stair node L{pos[n].Level} ({pos[n].X:0.0}, {pos[n].Z:0.0}) {(R(n) ? "reached" : "not reached")} links {adj[n].Count}\n");
            foreach (var n in Nodes(NavKind.Door)) sb.Append($"tower door L{pos[n].Level} ({pos[n].X:0.0}, {pos[n].Z:0.0}) {(R(n) ? "reached" : "not reached")}\n");
            foreach (var b in Beds) sb.Append($"bed {b.PropUid}/{b.Slot} L{b.Level} step in from {string.Join(",", b.Approaches.Select(a => $"({(int)(pos[a].X / Tile)},{(int)(pos[a].Z / Tile)}){(R(a) ? "" : "x")}"))}\n");
            return sb.ToString();
        }
    }
}
