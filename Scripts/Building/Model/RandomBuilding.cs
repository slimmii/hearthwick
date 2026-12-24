// A random building: a different one for every seed, made to fit the lot. Everything about it is rolled: where it stands,
// its shape (a main block, wings, round towers on its corners, against its walls or apart from it, a shed in the garden;
// now and then the whole house is a tower; more of everything on a big plot), how many floors each part has, the rooms and
// what they are for, the stairs and ladders between the floors, walls, floors and roof, doors and shutters, the furniture
// and the garden round it.
// What is not left to chance: there is a way in from the street, and every room and every bed can be walked to (HomeNav,
// the way the residents walk), so every stair and ladder leads somewhere.
// Engine-free and the same for the same seed. It is the "random" template (Templates.cs), so the build menu, the MCP
// tools and the tests reach it like the ready-made houses.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public static class RandomBuilding
    {
        public const string Id = "random";

        // the sizes of the palettes (Art/Palette.cs, which the model cannot see; the mesher wraps an index past the end)
        const int WallPaints = 12, RoofPaints = 10, Fabrics = 16;
        /// <summary>(the floors a roll picks from: what came later stays out, so a seed stays the same building)</summary>
        static readonly string[] LandFloors = Styles.Floors.Select(f => f.Id).Where(id => !Styles.ForRock(id)).ToArray();
        /// <summary>A roll that comes out wrong (shut in, or nothing left of it) is rolled again, this often at most.</summary>
        const int Attempts = 12;

        /// <summary>Builds on the lot (emptied first). The same seed gives the same building on the same lot.</summary>
        public static void Build(LotModel m, int seed)
        {
            if (m.Rock) { RockStyle.Roll(m, seed); return; }
            if (m.W >= 4 && m.D >= 4)
                for (int attempt = 0; attempt < Attempts; attempt++)
                {
                    m.Clear();
                    if (new Gen(m, unchecked(seed * 31 + attempt * 7919)).Run() && (!m.Sea || SeaStyle.Under(m))) return;
                }
            m.Clear();
            Plain(m, seed);
        }

        /// <summary>What stands on a lot, in a few words: "5 rooms on 2 floors, with a tower".</summary>
        public static string Describe(LotModel m)
        {
            int rooms = m.Rooms.Count, floors = m.TopLevel + 1;
            int towers = m.Rounds.Select(r => (r.Cx, r.Cz)).Distinct().Count();
            string s = (rooms == 1 ? "one room" : $"{rooms} rooms") + (floors <= 1 ? " on one floor" : $" on {floors} floors");
            if (towers > 0) s += towers == 1 ? ", with a tower" : $", with {towers} towers";
            return s;
        }

        /// <summary>Describe in the player's language (Describe stays English: MCP answers carry it).</summary>
        public static string DescribeShown(LotModel m)
        {
            int rooms = m.Rooms.Count, floors = m.TopLevel + 1;
            int towers = m.Rounds.Select(r => (r.Cx, r.Cz)).Distinct().Count();
            string r = rooms == 1 ? Loc.T("one room") : Loc.F("{0} rooms", rooms);
            string f = floors <= 1 ? Loc.T("one floor") : Loc.F("{0} floors", floors);
            if (towers == 0) return Loc.F("{0} on {1}", r, f);
            return Loc.F("{0} on {1}, with {2}", r, f, towers == 1 ? Loc.T("a tower") : Loc.F("{0} towers", towers));
        }

        /// <summary>Can one walk in from the street to every room and to every bed, with every stair and ladder in use?</summary>
        public static bool Livable(LotModel m)
        {
            if (m.Rooms.Count == 0) return false;
            var nav = HomeNav.Build(m);
            var s = nav.Search(nav.Street[nav.Street.Count / 2]);
            var reached = Reached(m, nav, s);
            if (!m.Rooms.Keys.All(reached.Contains)) return false;
            int stairs = 0, ladders = 0;
            foreach (var p in m.Props)
            {
                if (HomeNav.IsBed(p.Id) && !nav.Beds.Any(b => b.PropUid == p.Uid && b.ApproachIn(s) >= 0)) return false;
                if (PropInfos.Get(p.Id) is { Stairs: true } info) { if (info.Ladder) ladders++; else stairs++; }
            }
            return nav.Nodes(NavKind.Stair).Count() == stairs * 2 && nav.Nodes(NavKind.Ladder).Count() == ladders * 2;
        }

        static HashSet<int> Reached(LotModel m, HomeNav nav, (float[] Cost, int[] From) s)
        {
            var set = new HashSet<int>();
            foreach (int n in nav.Nodes(NavKind.Room))
            {
                if (s.Cost[n] == float.MaxValue) continue;
                var p = nav.Pos(n);
                set.Add(m.RoomAt(p.Level, (int)(p.X / HomeNav.Tile), (int)(p.Z / HomeNav.Tile)));
            }
            return set;
        }

        /// <summary>When no roll comes out (a lot too small for anything else): one furnished room.</summary>
        static void Plain(LotModel m, int seed)
        {
            int w = Math.Min(5, Math.Max(1, m.W - 2)), d = Math.Min(4, Math.Max(1, m.D - 2));
            m.AddRoom(0, new Rect((m.W - w) / 2, Math.Min(1, m.D - d), w, d), "living");
            Furnisher.FurnishAll(m, seed);
        }

        /// <summary>A part of the building: the main block, a wing or a tower, with what it covers on each floor it has.</summary>
        sealed class Block
        {
            public bool Main, Tower;
            /// <summary>An outbuilding: it stays one floor high, and nothing is built against it.</summary>
            public bool Low;
            public int Top = -1;
            public readonly Rect[] At = new Rect[LotModel.MaxLevels];
            /// <summary>A tower's room on each floor.</summary>
            public readonly int[] Room = new int[LotModel.MaxLevels];
            public readonly string[] Wall = new string[LotModel.MaxLevels];
            public readonly int[] Color = new int[LotModel.MaxLevels];
        }

        sealed class Gen
        {
            readonly LotModel m;
            readonly Random rnd;
            readonly int seed;
            readonly List<Block> blocks = new();
            readonly Dictionary<int, (Block B, int Level)> owner = new();
            readonly Dictionary<string, int> typeUse = new();
            Rect area;
            Edge? frontDoor;

            public Gen(LotModel model, int seed) { m = model; this.seed = seed; rnd = new Random(seed); }

            double Roll() => rnd.NextDouble();
            bool Chance(double p) => rnd.NextDouble() < p;
            /// <summary>A whole number from lo to hi, both included.</summary>
            int Range(int lo, int hi) => hi <= lo ? lo : lo + rnd.Next(hi - lo + 1);
            T Pick<T>(IReadOnlyList<T> list) => list[rnd.Next(list.Count)];

            /// <summary>An index, each as likely as its weight.</summary>
            int Weighted(params double[] w)
            {
                double at = rnd.NextDouble() * w.Sum();
                for (int i = 0; i < w.Length; i++) { at -= w[i]; if (at < 0) return i; }
                return w.Length - 1;
            }

            public bool Run()
            {
                if (!Footprint()) return false;
                Towers();
                Outbuilding();
                Upstairs();
                Doors();
                Stairs();
                if (!Livable(m)) return false;
                Paint();
                Furnish();
                if (!Livable(m)) return false;
                Garden();
                Tint();
                return true;
            }

            // ---- the ground floor

            bool Free(int x, int z) => m.InBounds(x, z) && m.RoomAt(0, x, z) == 0 && m.CurveAt(0, x, z) == null;

            bool Footprint()
            {
                // the garden left round the house: more of it in front on a deep lot
                int side = m.W >= 12 ? Range(1, 2) : m.W >= 6 ? 1 : 0;
                int front = m.D >= 12 ? Range(2, 4) : m.D >= 9 ? Range(1, 3) : m.D >= 6 ? 1 : 0;
                int back = m.D >= 6 ? 1 : 0;
                area = new Rect(side, front, m.W - side * 2, m.D - front - back);
                int least = Math.Min(area.W, area.D);
                if (least < 2) return false;
                var main = new Block { Main = true };
                if (least >= 4 && Chance(least <= 5 ? 0.2 : 0.1))
                {
                    // the whole house is a tower
                    int s = least >= 6 && Chance(0.5) ? 6 : 4;
                    main.Tower = true;
                    if (!RoundRoom(main, 0, new Rect(area.X + rnd.Next(area.W - s + 1), area.Z + rnd.Next(area.D - s + 1), s, s))) return false;
                }
                else
                {
                    // (a big lot takes a bigger house)
                    int w = Size(Math.Min(3, area.W), Math.Min(area.W, area.W >= 16 ? 12 : 10)), d = Size(Math.Min(3, area.D), Math.Min(area.D, area.D >= 16 ? 9 : 8));
                    Rooms(main, 0, new Rect(area.X + rnd.Next(area.W - w + 1), area.Z + rnd.Next(area.D - d + 1), w, d));
                }
                blocks.Add(main);
                int wings = (main.Tower ? Weighted(0.55, 0.3, 0.15) : Weighted(0.25, 0.35, 0.25, 0.15)) + Range(Roomy / 2, Roomy);
                for (int i = 0; i < wings; i++) Wing();
                return m.Rooms.Count > 0;
            }

            /// <summary>How much more than a village lot there is to build on: 0 there, 3 on the biggest plot.</summary>
            int Roomy => area.Area / 110;

            /// <summary>A length from lo to hi, the short ones a little likelier.</summary>
            int Size(int lo, int hi) => Math.Min(hi, lo + (int)(Math.Pow(Roll(), 1.25) * (hi - lo + 1)));

            /// <summary>A wing against a side of a part that is there: at least two tiles of wall in common (a door fits).</summary>
            void Wing()
            {
                for (int tries = 0; tries < 24; tries++)
                {
                    var b = Pick(blocks).At[0];
                    int along = Range(3, 7), reach = Range(2, 5), side = rnd.Next(4);
                    Rect r;
                    if (side < 2) r = new Rect(side == 0 ? b.X - reach : b.X + b.W, Range(b.Z - along + 2, b.Z + b.D - 2), reach, along);
                    else r = new Rect(Range(b.X - along + 2, b.X + b.W - 2), side == 2 ? b.Z - reach : b.Z + b.D, along, reach);
                    if (!Fits(r)) continue;
                    var wing = new Block();
                    Rooms(wing, 0, r);
                    blocks.Add(wing);
                    return;
                }
            }

            /// <summary>Is the rectangle open ground inside the building's area, with no alley one tile wide left between it
            /// and another part?</summary>
            bool Fits(Rect r)
            {
                if (r.X < area.X || r.Z < area.Z || r.X + r.W > area.X + area.W || r.Z + r.D > area.Z + area.D) return false;
                for (int z = r.Z; z < r.Z + r.D; z++)
                    for (int x = r.X; x < r.X + r.W; x++)
                        if (!Free(x, z)) return false;
                for (int z = r.Z - 1; z <= r.Z + r.D; z++)
                    for (int x = r.X - 1; x <= r.X + r.W; x++)
                    {
                        if (r.Contains(x, z) || !Free(x, z)) continue;
                        int ox = x < r.X ? -1 : x >= r.X + r.W ? 1 : 0, oz = z < r.Z ? -1 : z >= r.Z + r.D ? 1 : 0;
                        if (ox != 0 && oz != 0) continue;   // (its corners only touch)
                        if (m.RoomAt(0, x + ox, z + oz) != 0) return false;
                    }
                return true;
            }

            /// <summary>Divides a rectangle into rooms: the bigger a piece, the likelier it is cut in two again.</summary>
            List<Rect> Split(Rect r)
            {
                var done = new List<Rect>();
                var todo = new Stack<Rect>();
                todo.Push(r);
                int least = Chance(0.3) ? 2 : 3;
                while (todo.Count > 0)
                {
                    var c = todo.Pop();
                    bool x = c.W >= least * 2, z = c.D >= least * 2;
                    if ((!x && !z) || !Chance(Math.Clamp((c.Area - 8) / 22.0, 0, 0.92))) { done.Add(c); continue; }
                    // (across its long side, mostly)
                    if (x && (!z || Chance(c.W > c.D ? 0.8 : c.W < c.D ? 0.2 : 0.5)))
                    {
                        int cut = Range(least, c.W - least);
                        todo.Push(new Rect(c.X, c.Z, cut, c.D)); todo.Push(new Rect(c.X + cut, c.Z, c.W - cut, c.D));
                    }
                    else
                    {
                        int cut = Range(least, c.D - least);
                        todo.Push(new Rect(c.X, c.Z, c.W, cut)); todo.Push(new Rect(c.X, c.Z + cut, c.W, c.D - cut));
                    }
                }
                return done;
            }

            /// <summary>Fills a part's rectangle on a floor with rooms (no doors yet: Doors).</summary>
            void Rooms(Block b, int level, Rect r)
            {
                b.At[level] = r; b.Top = level;
                foreach (var leaf in Split(r))
                {
                    int id = m.AddRoom(level, leaf, RoomType(level, leaf.Area), autoOpenings: false);
                    if (id != 0) owner[id] = (b, level);
                }
            }

            /// <summary>A tower's round room in its square on a floor.</summary>
            bool RoundRoom(Block b, int level, Rect sq)
            {
                int id = m.AddRoundRoom(level, sq, RoomType(level, sq.Area * 3 / 4), autoOpenings: false);
                if (id == 0) return false;
                b.At[level] = sq; b.Top = level; b.Room[level] = id;
                owner[id] = (b, level);
                return true;
            }

            /// <summary>How likely each room type is downstairs and upstairs (a type not listed here: as likely as any).</summary>
            static readonly (string Id, double Ground, double Up)[] TypeOdds =
            {
                ("living", 4, 1.5), ("kitchen", 3, 0.7), ("bedroom", 2, 5), ("study", 1.5, 2.5), ("storage", 2, 2),
                ("shop", 1.5, 0.3), ("tavern", 1.5, 0.15), ("bakery", 1.2, 0.15), ("smithy", 1.2, 0.1), ("stable", 1.2, 0.1),
                ("classroom", 0.5, 0.2), ("infirmary", 0.6, 0.3),
            };

            /// <summary>What a room is for: any type, the ones the house has already a little less likely.</summary>
            string RoomType(int level, int tiles)
            {
                var all = RoomTypes.All.All.Where(t => !t.Rock).ToList();   // (a seed stays the same building)
                var w = new double[all.Count];
                for (int i = 0; i < all.Count; i++)
                {
                    string id = all[i].Id;
                    var odds = TypeOdds.FirstOrDefault(t => t.Id == id);
                    double v = odds.Id == null ? 1 : level == 0 ? odds.Ground : odds.Up;
                    // (the halls and workshops want room)
                    if (tiles < 9 && id is "tavern" or "stable" or "bakery" or "smithy" or "classroom") v *= 0.2;
                    if (typeUse.TryGetValue(id, out int n)) v *= Math.Pow(0.45, n);
                    w[i] = v;
                }
                string pick = all[Weighted(w)].Id;
                typeUse[pick] = typeUse.GetValueOrDefault(pick) + 1;
                return pick;
            }

            // ---- towers

            void Towers()
            {
                int n = (blocks[0].Tower ? Weighted(0.7, 0.3) : Weighted(0.5, 0.35, 0.15)) + (Roomy > 1 && Chance(0.5) ? 1 : 0);
                for (int i = 0; i < n; i++) Tower();
            }

            /// <summary>Now and then a shed, a stable or a workshop of its own in the garden, two tiles clear of everything. It
            /// gets its own door.</summary>
            void Outbuilding()
            {
                if (Math.Min(m.W, m.D) < 10 || !Chance(0.2 + Math.Min(Roomy, 3) * 0.12)) return;
                for (int tries = 0; tries < 16; tries++)
                {
                    int w = Range(2, 4), d = Range(2, 4);
                    var r = new Rect(Range(1, m.W - w - 1), Range(1, m.D - d - 1), w, d);
                    if (!Clear(new Rect(r.X - 2, r.Z - 2, w + 4, d + 4))) continue;
                    var shed = new Block { Low = true };
                    Rooms(shed, 0, r);
                    blocks.Add(shed);
                    return;
                }
            }

            /// <summary>A round tower on a corner of the house, in the middle of one of its walls or standing apart. Where it
            /// meets the house its quarters turn square (LotModel.Arcs), so it is tried on a copy first: it must stay round on
            /// two sides at least and leave the rooms it bites into in one piece.</summary>
            void Tower()
            {
                var houses = blocks.Where(b => !b.Tower && !b.Low).ToList();
                for (int tries = 0; tries < 10; tries++)
                {
                    int rad = 1 + Weighted(0.15, 0.6, 0.25), cx, cz;
                    bool apart = houses.Count == 0 || Chance(0.1);
                    if (apart) { cx = Range(rad, m.W - rad); cz = Range(rad, m.D - rad); }
                    else
                    {
                        var b = Pick(houses).At[0];
                        if (Chance(0.65)) { cx = Chance(0.5) ? b.X : b.X + b.W; cz = Chance(0.5) ? b.Z : b.Z + b.D; }
                        else if (Chance(0.5)) { cx = Range(b.X, b.X + b.W); cz = Chance(0.5) ? b.Z : b.Z + b.D; }
                        else { cx = Chance(0.5) ? b.X : b.X + b.W; cz = Range(b.Z, b.Z + b.D); }
                    }
                    var sq = new Rect(cx - rad, cz - rad, rad * 2, rad * 2);
                    if (sq.X < 0 || sq.Z < 0 || sq.X + sq.W > m.W || sq.Z + sq.D > m.D) continue;
                    if (apart && !Clear(new Rect(sq.X - 1, sq.Z - 1, sq.W + 2, sq.D + 2))) continue;
                    var copy = m.Clone();
                    int rooms = copy.Rooms.Count, id = copy.AddRoundRoom(0, sq, "storage", autoOpenings: false);
                    if (id == 0 || copy.Rooms.Count != rooms + 1 || copy.RoundOf(id) is not Round rd || Quarters(rd) < 2 || !Sound(copy)) continue;
                    var tower = new Block { Tower = true };
                    if (!RoundRoom(tower, 0, sq)) continue;
                    blocks.Add(tower);
                    return;
                }
            }

            static int Quarters(Round r) => (r.Q & 1) + (r.Q >> 1 & 1) + (r.Q >> 2 & 1) + (r.Q >> 3 & 1);

            /// <summary>Is every tile of the rectangle that lies on the lot open ground?</summary>
            bool Clear(Rect r)
            {
                for (int z = r.Z; z < r.Z + r.D; z++)
                    for (int x = r.X; x < r.X + r.W; x++)
                        if (m.InBounds(x, z) && !Free(x, z)) return false;
                return true;
            }

            /// <summary>Is every room in one piece and still a room?</summary>
            static bool Sound(LotModel m) => m.Rooms.Keys.All(id => Sound(m, id));

            /// <summary>Is the room in one piece and still a room: four tiles at least, two wide, most of its outline filled?</summary>
            static bool Sound(LotModel m, int id)
            {
                var tiles = m.TilesOf(id, m.LevelOf(id)).ToHashSet();
                if (tiles.Count < 4 || m.Bounds(id) is not Rect b || Math.Min(b.W, b.D) < 2 || tiles.Count * 10 < b.Area * 6) return false;
                var seen = new HashSet<(int X, int Z)> { tiles.First() };
                var queue = new Queue<(int X, int Z)>(seen);
                while (queue.Count > 0)
                {
                    var (x, z) = queue.Dequeue();
                    foreach (var n in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
                        if (tiles.Contains(n) && seen.Add(n)) queue.Enqueue(n);
                }
                return seen.Count == tiles.Count;
            }

            // ---- the floors above

            void Upstairs()
            {
                // how high the house goes (its towers may go higher)
                int top = Weighted(0.3, 0.45, 0.25);
                for (int l = 1; l < LotModel.MaxLevels; l++)
                {
                    if (l <= top)
                    {
                        var under = blocks.Where(b => !b.Tower && !b.Low && b.Top == l - 1).ToList();
                        var rise = under.Where(b => Chance(b.Main ? 0.85 : 0.5)).ToList();
                        if (rise.Count == 0 && under.Count > 0) rise.Add(Pick(under));
                        foreach (var b in rise) Rooms(b, l, Chance(0.3) ? Shorter(b.At[l - 1]) : b.At[l - 1]);
                    }
                    foreach (var t in blocks.Where(b => b.Tower && b.Top == l - 1).ToList())
                    {
                        // a floor of the house over part of a tower: then the tower goes up too, or it would lose its roof
                        bool under = m.TilesOf(t.Room[l - 1], l - 1).Any(p => m.RoomAt(l, p.X, p.Z) != 0);
                        if (under || Chance(t.Main ? 0.75 : 0.55)) RoundRoom(t, l, t.At[l - 1]);
                    }
                }
                // upstairs the rooms are divided anew, so a tower may have left a sliver of one: those go (with what is on them)
                for (int pass = 0; pass < LotModel.MaxLevels; pass++)
                {
                    var slivers = m.Rooms.Keys.Where(id => !Sound(m, id)).OrderBy(id => id).ToList();
                    if (slivers.Count == 0) break;
                    foreach (int id in slivers) m.DeleteRoom(id);
                }
            }

            /// <summary>A floor over one end of the part below only.</summary>
            Rect Shorter(Rect r)
            {
                bool x = r.W >= r.D;
                int len = x ? r.W : r.D;
                if (len < 5) return r;
                int keep = Range(3, len - 1), at = Chance(0.5) ? 0 : len - keep;
                return x ? new Rect(r.X + at, r.Z, keep, r.D) : new Rect(r.X, r.Z + at, r.W, keep);
            }

            // ---- doors and windows

            /// <summary>The open ground one can walk to from the street.</summary>
            HashSet<(int X, int Z)> Yard()
            {
                var seen = new HashSet<(int X, int Z)>();
                var queue = new Queue<(int X, int Z)>();
                for (int x = 0; x < m.W; x++) if (Free(x, 0) && seen.Add((x, 0))) queue.Enqueue((x, 0));
                while (queue.Count > 0)
                {
                    var (x, z) = queue.Dequeue();
                    foreach (var n in new[] { (x, z - 1), (x - 1, z), (x + 1, z), (x, z + 1) })
                        if (Free(n.Item1, n.Item2) && seen.Add(n)) queue.Enqueue(n);
                }
                return seen;
            }

            /// <summary>The straight outside walls of the ground floor a door could go in: the ones one can walk up to from
            /// the street. Facing: 0 the lot's front, 1 a side, 2 the back.</summary>
            List<(Edge E, int Facing, int Room)> DoorSpots()
            {
                var yard = Yard();
                var list = new List<(Edge, int, int)>();
                foreach (var e in m.Walls(0))
                {
                    if (!m.IsExterior(e) || m.ArcCovers(e)) continue;
                    var (a, b) = m.Sides(e);
                    var outside = a == 0 ? e.A : e.B;
                    // (a wall on the lot's front edge opens onto the street itself)
                    if (!(yard.Contains(outside) || (!e.Vertical && outside.Z < 0))) continue;
                    list.Add((e, e.Vertical ? 1 : a == 0 ? 0 : 2, a == 0 ? b : a));
                }
                return list;
            }

            void Doors()
            {
                // the front door: mostly facing the street and near the middle of its wall, now and then anywhere
                // (a house that is only a tower has no straight wall: its round wall gets the door, in AutoOpenings)
                var spots = DoorSpots();
                Edge? front = null;
                if (spots.Count > 0)
                {
                    bool anywhere = Chance(0.25);
                    front = spots.OrderBy(s => (anywhere ? 0 : s.Facing * 100) + (m.IsCornerEdge(s.E, s.Room) ? 6 : 0) + Roll() * 5).First().E;
                    m.SetOpening(front.Value, "door");
                    frontDoor = front;
                }
                // doors between the rooms and windows; a part standing apart gets a door of its own
                foreach (int id in m.Rooms.Keys.OrderBy(i => m.LevelOf(i)).ThenBy(i => i).ToList()) m.AutoOpenings(id);
                // now and then a back door too
                if (front is Edge f && Chance(0.3))
                {
                    var other = spots.Where(s => s.E.Vertical != f.Vertical || Math.Abs(s.E.X - f.X) + Math.Abs(s.E.Z - f.Z) > 3)
                        .Where(s => !m.IsCornerEdge(s.E, s.Room) && !(m.Openings.TryGetValue(s.E, out var o) && o.Kind == "door")).ToList();
                    if (other.Count > 0) m.SetOpening(Pick(other).E, "door");
                }
                // some houses have fewer windows
                double shut = Pick(new[] { 0, 0, 0.2, 0.45 });
                foreach (var e in m.Openings.Where(o => o.Value.Kind == "window").Select(o => o.Key).OrderBy(e => (e.Level, e.Vertical, e.Z, e.X)).ToList())
                    if (Chance(shut)) m.RemoveOpening(e);
                foreach (var s in m.ArcOpenings.Where(o => o.Value.Kind == "window").Select(o => o.Key).OrderBy(s => (s.Level, s.Cz, s.Cx, s.Slot)).ToList())
                    if (Chance(shut)) m.RemoveArcOpening(s);
                // paint: one colour for the doors and one for the shutters (or none, or bare windows)
                int door = Chance(0.45) ? -1 : rnd.Next(Fabrics), shutters = Chance(0.3) ? -1 : rnd.Next(Fabrics);
                bool bare = Chance(0.2);
                foreach (var o in m.Openings.Values.Concat(m.ArcOpenings.Values))
                {
                    if (o.Kind == "door") o.Color = door;
                    else { o.Color = shutters; if (bare) o.Style = "plain"; }
                }
            }

            // ---- stairs and ladders

            /// <summary>The rooms one can walk to from the street.</summary>
            HashSet<int> Reach()
            {
                var nav = HomeNav.Build(m);
                return Reached(m, nav, nav.Search(nav.Street[nav.Street.Count / 2]));
            }

            /// <summary>The tiles on either side of every door of a floor (inside a tower's round door too): kept free.</summary>
            HashSet<(int X, int Z)> DoorTiles(int level)
            {
                var set = new HashSet<(int X, int Z)>();
                foreach (var (e, o) in m.Openings)
                    if (e.Level == level && o.Kind == "door") { set.Add(e.A); set.Add(e.B); }
                foreach (var (s, o) in m.ArcOpenings)
                {
                    if (s.Level != level || o.Kind != "door" || m.RoundAt(s.Level, s.Cx, s.Cz) is not Round rd) continue;
                    float a = rd.Angle(s.Slot), dx = MathF.Sin(a), dz = -MathF.Cos(a);
                    foreach (float back in new[] { 0.6f, 1.5f })
                        foreach (float sd in new[] { -0.35f, 0.35f })
                            set.Add(((int)MathF.Floor(rd.Cx + dx * (rd.R - back) - dz * sd), (int)MathF.Floor(rd.Cz + dz * (rd.R - back) + dx * sd)));
                }
                return set;
            }

            /// <summary>Floor by floor: a way up to every room that cannot be walked to yet. Rooms nothing can lead up to go.</summary>
            void Stairs()
            {
                for (int l = 1; l < LotModel.MaxLevels && m.HasAnyRoom(l); l++)
                    for (int pass = 0; pass < 16; pass++)
                    {
                        var reach = Reach();
                        var cut = m.Rooms.Keys.Where(id => m.LevelOf(id) == l && !reach.Contains(id)).OrderByDescending(m.TileCount).ThenBy(id => id).ToList();
                        if (cut.Count == 0) break;
                        if (cut.Any(id => Climb(l, id, reach))) continue;
                        foreach (int id in cut) m.DeleteRoom(id);
                    }
            }

            /// <summary>Stairs or a ladder from the floor below up into a room: along a wall where it can, clear of the doors,
            /// and placed only where it does lead there (and shuts off nothing that could be walked to before).</summary>
            bool Climb(int level, int target, HashSet<int> before)
            {
                int lo = level - 1;
                var holes = lo > 0 ? m.StairHoles(lo) : new HashSet<(int X, int Z)>();
                var doorsLo = DoorTiles(lo);
                var doorsHi = DoorTiles(level);
                var counts = new Dictionary<int, int>();
                int Tiles(int id) => counts.TryGetValue(id, out int n) ? n : counts[id] = m.TileCount(id);
                foreach (bool ladder in Chance(0.3) ? new[] { true, false } : new[] { false, true })
                {
                    string id = ladder ? "ladder" : "stairs";
                    if (Tiles(target) < (ladder ? 4 : 6)) continue;
                    var spots = new List<(int X, int Z, int Rot, double Score)>();
                    for (int z = 0; z < m.D; z++)
                        for (int x = 0; x < m.W; x++)
                            for (int rot = 0; rot < 4; rot++)
                            {
                                int room = m.RoomAt(lo, x, z);
                                var p = new Prop { Uid = -7, Id = id, Level = lo, X = x, Z = z, Rot = rot };
                                if (room == 0 || !before.Contains(room) || Tiles(room) < (ladder ? 4 : 9) || !m.PropFits(p)) continue;
                                var tiles = m.FootprintTiles(p).ToList();
                                if (tiles.Any(t => holes.Contains(t) || doorsLo.Contains(t))) continue;
                                var (fx, fz) = LotModel.PropFront(p);
                                var foot = tiles.OrderByDescending(t => t.X * fx + t.Z * fz).First();
                                var top = tiles.OrderBy(t => t.X * fx + t.Z * fz).First();
                                // what it opens in the floor above lies in that room, clear of its doors
                                var open = ladder ? tiles : tiles.Where(t => t != foot).ToList();
                                if (open.Any(t => m.RoomAt(level, t.X, t.Z) != target || doorsHi.Contains(t))) continue;
                                bool Mine(int tx, int tz) => m.RoomAt(lo, tx, tz) == room;
                                double score = Roll() * 1.5;
                                if (ladder)
                                {
                                    // its back to a wall
                                    if (Mine(x - fx, z - fz)) score += 2;
                                }
                                else
                                {
                                    // one steps on from the front; it runs along a wall and up against one
                                    if (!Mine(foot.X + fx, foot.Z + fz) || holes.Contains((foot.X + fx, foot.Z + fz))) continue;
                                    if (!tiles.All(t => !Mine(t.X - fz, t.Z + fx)) && !tiles.All(t => !Mine(t.X + fz, t.Z - fx))) score += 2;
                                    if (Mine(top.X - fx, top.Z - fz)) score += 1;
                                    if (m.RoomAt(level, foot.X, foot.Z) == 0) score += 1;
                                }
                                spots.Add((x, z, rot, score));
                            }
                    foreach (var s in spots.OrderBy(s => s.Score).Take(10))
                    {
                        var p = m.AddProp(id, lo, s.X, s.Z, s.Rot);
                        if (p == null) continue;
                        if (!ladder || m.LadderExit(p) != null)
                        {
                            var now = Reach();
                            if (now.Contains(target) && before.All(now.Contains)) return true;
                        }
                        m.RemoveProp(p.Uid);
                    }
                }
                return false;
            }

            // ---- looks

            /// <summary>A colour for a wall style: any, or the one the material comes in.</summary>
            int WallTint(string style) => Chance(0.5) ? rnd.Next(WallPaints) : style switch
            {
                "stone" or "stone_timber" => 9,
                "planks" => Chance(0.5) ? 10 : 11,
                "brick" => 8,
                _ => rnd.Next(3),
            };

            void Paint()
            {
                var walls = Styles.LandWalls;
                string wall = Pick(walls);
                int color = WallTint(wall);
                foreach (var b in blocks)
                {
                    // the house's look; a wing or a tower may have its own (towers like stone and brick)
                    string w = wall;
                    int c = color;
                    if (!b.Main && Chance(b.Tower ? 0.5 : 0.3))
                    {
                        w = b.Tower && Chance(0.6) ? (Chance(0.6) ? "stone" : "brick") : Pick(walls);
                        c = WallTint(w);
                    }
                    for (int l = 0; l < LotModel.MaxLevels; l++)
                    {
                        // and another above, now and then (timber over stone...)
                        if (l > 0 && Chance(0.35)) { w = Chance(0.5) ? "timber" : Pick(walls); if (Chance(0.5)) c = WallTint(w); }
                        b.Wall[l] = w; b.Color[l] = c;
                    }
                }
                foreach (var (id, room) in m.Rooms.OrderBy(r => r.Key))
                {
                    if (owner.TryGetValue(id, out var o)) { room.WallStyle = o.B.Wall[o.Level]; room.WallColor = o.B.Color[o.Level]; }
                    if (Chance(0.5)) room.InteriorColor = rnd.Next(WallPaints);
                    if (Chance(0.35)) { room.FloorStyle = Pick(LandFloors); room.FloorColor = rnd.Next(WallPaints); }
                }
                m.RoofShape = Styles.RoofShapes[Weighted(Styles.RoofShapes.Select(s => s.Id == "gable" ? 0.45 : s.Id == "hip" ? 0.35 : 0.2).ToArray())].Id;
                m.RoofMaterial = Pick(Styles.LandRoofs);
                m.RoofColor = rnd.Next(RoofPaints);
            }

            /// <summary>Furnishes every room to suit its type. A room whose furniture shuts something in (a bed nobody can get
            /// to) is furnished again, and left bare when that does not help.</summary>
            void Furnish()
            {
                foreach (int id in m.Rooms.Keys.OrderBy(i => i).ToList())
                {
                    bool ok = false;
                    for (int k = 0; k < 4 && !ok; k++)
                    {
                        Furnisher.Furnish(m, id, unchecked(seed + k * 7717));
                        ok = Livable(m);
                    }
                    if (ok) continue;
                    int level = m.LevelOf(id);
                    var tiles = m.TilesOf(id, level).ToHashSet();
                    m.Props.RemoveAll(p => p.Level == level && PropInfos.Get(p.Id)?.Stairs != true && m.FootprintTiles(p).Any(tiles.Contains));
                }
            }

            /// <summary>The props whose colour is cloth, flowers or paint: any colour suits them.</summary>
            static readonly HashSet<string> Tinted = new()
            {
                "bed", "bed_double", "rug", "rug_small", "chair", "stool", "bench", "table", "table_round", "flowerbed", "flower_pot",
                "planter_box", "rose_arch", "scarecrow", "market_stall", "banner_pole", "tent", "camp_tent",
            };

            void Tint()
            {
                foreach (var p in m.Props)
                    if (Tinted.Contains(p.Id) && Chance(0.5)) p.Color = rnd.Next(Fabrics);
            }

            // ---- the garden

            /// <summary>What may stand about in a garden, and how likely (an outdoor prop not listed here: 0.4).</summary>
            static readonly Dictionary<string, double> GardenOdds = new()
            {
                ["tree_fruit"] = 5, ["tree_small"] = 5, ["bush"] = 5, ["flowerbed"] = 3, ["rock"] = 2, ["veggie_patch"] = 2.5, ["pond"] = 1.2,
                ["well"] = 1.2, ["beehive"] = 1, ["scarecrow"] = 1, ["lamp_post"] = 1.2, ["cart"] = 0.8, ["picnic_table"] = 1, ["log_bench"] = 1.2,
                ["bench"] = 1, ["woodpile"] = 1, ["chopping_block"] = 0.8, ["wheelbarrow"] = 0.8, ["laundry_line"] = 1, ["haystack"] = 0.8,
                ["hay_bale"] = 0.5, ["barrel"] = 0.8, ["crate_stack"] = 0.5, ["pumpkin_pile"] = 0.8, ["basket"] = 0.5, ["chicken_coop"] = 0.8,
                ["campfire"] = 0.6, ["statue"] = 0.5, ["signpost"] = 0.4, ["banner_pole"] = 0.5, ["market_stall"] = 0.5, ["planter_box"] = 1,
                ["flower_pot"] = 1, ["stone_wall"] = 0.6, ["wheat_stook"] = 0.5, ["trough"] = 0.5, ["shrine"] = 0.25, ["notice_board"] = 0.25,
                ["milestone"] = 0.15, ["tent"] = 0.2, ["camp_tent"] = 0.25, ["rowboat"] = 0.1, ["pig_sty"] = 0.15, ["feed_trough"] = 0.15,
                ["mud_wallow"] = 0.15, ["garden_path"] = 0, ["rose_arch"] = 0,
            };

            /// <summary>The things a garden has one of.</summary>
            static readonly HashSet<string> Once = new()
            {
                "well", "pond", "statue", "shrine", "notice_board", "market_stall", "tent", "camp_tent", "pig_sty", "chicken_coop", "scarecrow",
                "signpost", "rowboat", "campfire", "laundry_line", "cart", "milestone", "banner_pole", "mud_wallow",
            };

            /// <summary>What stands against the house's walls.</summary>
            static readonly (string Id, double Odds)[] ByTheWall =
            {
                ("flowerbed", 4), ("bush", 1.5), ("planter_box", 1.5), ("flower_pot", 1.5), ("barrel", 0.7), ("woodpile", 0.7), ("crate", 0.4),
            };

            readonly List<long> planted = new();
            /// <summary>Ground kept clear: the ways from the doors to the street.</summary>
            readonly HashSet<(int X, int Z)> ways = new();
            /// <summary>Ground something stands or lies on.</summary>
            readonly HashSet<(int X, int Z)> taken = new();

            bool Open(int x, int z) => Free(x, z) && !ways.Contains((x, z)) && !taken.Contains((x, z));

            /// <summary>Puts a prop in the garden when all its tiles are open ground (anywhere: also on a way, for what one
            /// walks over or under).</summary>
            bool Plant(string id, int x, int z, int rot, bool anywhere = false)
            {
                if (PropInfos.Get(id) is not PropInfo info) return false;
                var (w, d) = LotModel.Footprint(info, rot);
                for (int tz = z; tz < z + d; tz++)
                    for (int tx = x; tx < x + w; tx++)
                        if (anywhere ? !Free(tx, tz) : !Open(tx, tz)) return false;
                if (m.AddProp(id, 0, x, z, rot) is not Prop p) return false;
                planted.Add(p.Uid);
                foreach (var t in m.FootprintTiles(p)) taken.Add(t);
                return true;
            }

            /// <summary>The ground outside each outside door: the front door's first, then the nearest to the street (not the
            /// doors that open onto it).</summary>
            List<(int X, int Z)> Doorsteps()
            {
                var list = new List<(int X, int Z)>();
                foreach (var (e, o) in m.Openings)
                {
                    if (e.Level != 0 || o.Kind != "door" || !m.IsExterior(e)) continue;
                    var t = m.Sides(e).A == 0 ? e.A : e.B;
                    if (Free(t.X, t.Z)) list.Add(t);
                }
                foreach (var (s, o) in m.ArcOpenings)
                {
                    if (s.Level != 0 || o.Kind != "door" || m.RoundAt(0, s.Cx, s.Cz) is not Round rd) continue;
                    float a = rd.Angle(s.Slot), dx = MathF.Sin(a), dz = -MathF.Cos(a);
                    for (int i = 0; i < 4; i++)
                    {
                        float d = rd.R + 0.5f + i * 0.4f;
                        var t = ((int)MathF.Floor(rd.Cx + dx * d), (int)MathF.Floor(rd.Cz + dz * d));
                        if (Free(t.Item1, t.Item2)) { list.Add(t); break; }
                    }
                }
                (int X, int Z)? main = frontDoor is Edge f ? (m.Sides(f).A == 0 ? f.A : f.B) : null;
                return list.Distinct().OrderBy(t => t == main ? 0 : 1).ThenBy(t => t.Z).ThenBy(t => t.X).ToList();
            }

            /// <summary>The shortest way over open ground from a tile to the street, or to a way that is there already.</summary>
            List<(int X, int Z)> Way((int X, int Z) from)
            {
                var prev = new Dictionary<(int X, int Z), (int X, int Z)> { [from] = from };
                var queue = new Queue<(int X, int Z)>();
                queue.Enqueue(from);
                while (queue.Count > 0)
                {
                    var t = queue.Dequeue();
                    if (t.Z == 0 || (t != from && ways.Contains(t)))
                    {
                        var path = new List<(int X, int Z)> { t };
                        while (prev[t] != t) { t = prev[t]; path.Add(t); }
                        path.Reverse();
                        return path;
                    }
                    foreach (var n in new[] { (t.X, t.Z - 1), (t.X - 1, t.Z), (t.X + 1, t.Z), (t.X, t.Z + 1) })
                        if (Free(n.Item1, n.Item2) && prev.TryAdd(n, t)) queue.Enqueue(n);
                }
                return null;
            }

            /// <summary>The garden: stepping stones from the doors to the street, a fence or a hedge along the front (or all
            /// round) with a gap or a gate where the path comes out, flowers along the walls, a lamp by the door, now and then
            /// a little pen, and whatever else stands about. All of it goes again if it shuts the house in.</summary>
            void Garden()
            {
                // the ways from the doors to the street stay clear (the front door's is the path)
                var paths = new List<List<(int X, int Z)>>();
                var gaps = new HashSet<int>();
                foreach (var step in Doorsteps())
                {
                    if (Way(step) is not List<(int X, int Z)> way) continue;
                    if (way[^1].Z == 0 && !ways.Contains(way[^1])) gaps.Add(way[^1].X);
                    foreach (var t in way) ways.Add(t);
                    paths.Add(way);
                }
                var path = paths.FirstOrDefault();
                bool stones = path != null && Chance(0.75);
                if (stones)
                    foreach (var way in paths)
                        foreach (var t in way)
                            if (!taken.Contains(t)) Plant("garden_path", t.X, t.Z, 0, anywhere: true);

                // along the street: nothing, a picket fence or a hedge
                int bound = Weighted(0.35, 0.4, 0.25);
                bool gate = Chance(0.5);
                if (bound > 0)
                {
                    string style = bound == 1 ? "fence" : "hedge";
                    int paint = bound == 1 && Chance(0.4) ? rnd.Next(Fabrics) : -1;
                    for (int x = 0; x < m.W; x++)
                    {
                        if (!gaps.Contains(x)) m.SetFence(new Edge(0, x, 0, false), false, paint, style);
                        else if (gate) m.SetFence(new Edge(0, x, 0, false), true, paint, style);
                    }
                    if (Chance(0.35))
                    {
                        for (int z = 0; z < m.D; z++) { m.SetFence(new Edge(0, 0, z, true), false, paint, style); m.SetFence(new Edge(0, m.W, z, true), false, paint, style); }
                        for (int x = 0; x < m.W; x++) m.SetFence(new Edge(0, x, m.D, false), false, paint, style);
                    }
                    // roses over the way in
                    if (stones && !gate && path[^1].Z == 0 && Chance(0.35)) Plant("rose_arch", path[^1].X, 0, 0, anywhere: true);
                }
                if (Chance(0.15)) Pen();

                // against the walls
                if (Chance(0.7))
                {
                    double thick = 0.12 + Roll() * 0.4;
                    for (int z = 0; z < m.D; z++)
                        for (int x = 0; x < m.W; x++)
                        {
                            if (!Open(x, z)) continue;
                            // (its back to the wall)
                            int rot = m.RoomAt(0, x, z + 1) != 0 ? 0 : m.RoomAt(0, x + 1, z) != 0 ? 1 : m.RoomAt(0, x, z - 1) != 0 ? 2 : m.RoomAt(0, x - 1, z) != 0 ? 3 : -1;
                            if (rot >= 0 && Chance(thick)) Plant(ByTheWall[Weighted(ByTheWall.Select(p => p.Odds).ToArray())].Id, x, z, rot);
                        }
                }
                // a lamp by the door
                if (path != null && Chance(0.6))
                    foreach (var (dx, dz) in Chance(0.5) ? new[] { (1, 0), (-1, 0), (0, 1), (0, -1) } : new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                        if (Plant("lamp_post", path[0].X + dx, path[0].Z + dz, 0)) break;

                // and whatever else: the bigger the garden, the more
                var pool = PropInfos.All.All.Where(p => GardenOdds.TryGetValue(p.Id, out double w) ? w > 0 : p.Place == PropPlace.Outdoor).ToList();
                var odds = pool.Select(p => GardenOdds.GetValueOrDefault(p.Id, 0.4)).ToArray();
                int open = 0;
                for (int z = 0; z < m.D; z++) for (int x = 0; x < m.W; x++) if (Open(x, z)) open++;
                int things = (int)(open * (0.03 + Roll() * 0.12));
                for (int i = 0; i < things && odds.Sum() > 0; i++)
                {
                    int k = Weighted(odds);
                    var info = pool[k];
                    for (int tries = 0; tries < 8; tries++)
                    {
                        int x = rnd.Next(m.W), z = rnd.Next(m.D), rot = rnd.Next(4);
                        // (trees stand clear of the walls)
                        if (info.Height >= 3f && !Clear(new Rect(x - 1, z - 1, 3, 3))) continue;
                        if (!Plant(info.Id, x, z, rot)) continue;
                        if (Once.Contains(info.Id)) odds[k] = 0;
                        break;
                    }
                }

                if (Livable(m)) return;
                m.Props.RemoveAll(p => planted.Contains(p.Uid));
                m.Fences.Clear();
            }

            /// <summary>A little pen on open ground, with a gate and something in it for the animals.</summary>
            void Pen()
            {
                for (int tries = 0; tries < 12; tries++)
                {
                    var r = new Rect(rnd.Next(m.W), rnd.Next(m.D), Range(3, 5), Range(2, 4));
                    bool ok = true;
                    for (int z = r.Z; z < r.Z + r.D && ok; z++)
                        for (int x = r.X; x < r.X + r.W && ok; x++) ok = Open(x, z);
                    if (!ok) continue;
                    string style = Chance(0.7) ? "fence" : "hedge";
                    m.FenceRect(r, -1, style);
                    // the gate: in a piece of it with open ground outside
                    var sides = new List<Edge>();
                    for (int x = r.X; x < r.X + r.W; x++)
                    {
                        if (Free(x, r.Z - 1)) sides.Add(new Edge(0, x, r.Z, false));
                        if (Free(x, r.Z + r.D)) sides.Add(new Edge(0, x, r.Z + r.D, false));
                    }
                    for (int z = r.Z; z < r.Z + r.D; z++)
                    {
                        if (Free(r.X - 1, z)) sides.Add(new Edge(0, r.X, z, true));
                        if (Free(r.X + r.W, z)) sides.Add(new Edge(0, r.X + r.W, z, true));
                    }
                    sides.RemoveAll(e => !m.Fences.ContainsKey(e));
                    if (sides.Count > 0) m.SetFence(Pick(sides), true, -1, null);
                    if (Chance(0.6)) Plant(Chance(0.5) ? "feed_trough" : "hay_bale", r.X + rnd.Next(r.W), r.Z + rnd.Next(r.D), rnd.Next(4));
                    for (int z = r.Z; z < r.Z + r.D; z++) for (int x = r.X; x < r.X + r.W; x++) taken.Add((x, z));
                    return;
                }
            }
        }
    }
}
