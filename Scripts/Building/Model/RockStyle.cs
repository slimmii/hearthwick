// What is built in the Halls of Emberhold (LotModel.Rock: the lot is a stretch of rock behind a terrace's face, Dwarves/Model/
// HallsPlan.cs) is not built but carved: every room is a hollow in the rock, so it has daylight, doors and windows on the street
// alone (the lot's front edge), two floors at most (the next street runs over it) and no garden. Its rooms are the dwarves' own
// (RoomType.Rock), their walls of cut stone, their furniture theirs, and what one may roll or pick ready-made is laid out
// here: a great room on the street with smaller ones at its sides, chambers over them. Engine-free.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public static class RockStyle
    {
        /// <summary>The room a new one is when none of the dwarves' own was asked for; how many floors fit under the next street.</summary>
        public const string Room = "dwarf_hall";
        public const int Floors = 2;
        /// <summary>(indices into Palette.WallPaint, the dwarves' own: ash, red granite, slate, serpentine)</summary>
        public static readonly int[] Stones = { 17, 18, 19, 20 };

        /// <summary>Is a wall on the street? Only there does a hollow in the rock open to the outside.</summary>
        public static bool Front(Edge e) => !e.Vertical && e.Z == 0;

        /// <summary>May an outside wall have that opening: a door onto the street, a window over it?</summary>
        public static bool Opens(Edge e, string kind) => Front(e) && (kind == "window" || e.Level == 0);

        /// <summary>A new room is one of the dwarves', its stone that of the rooms carved here before it.</summary>
        public static void NewRoom(LotModel m, Room r)
        {
            var rt = RoomTypes.GetOrDefault(RoomTypes.All.Get(r.Type)?.Rock == true ? r.Type : Room);
            var like = m.Rooms.Values.FirstOrDefault(o => o != r && o.WallStyle == Styles.Hewn);
            r.Type = rt.Id;
            r.WallStyle = Styles.Hewn;
            r.WallColor = like?.WallColor ?? rt.WallColor;
            r.InteriorStyle = rt.InteriorStyle; r.InteriorColor = rt.InteriorColor;
            r.FloorStyle = rt.FloorStyle; r.FloorColor = rt.FloorColor;
        }

        static readonly string[] Kinds = { "house", "house", "house", "hall", "tavern", "smithy", "shop" };

        /// <summary>A random home in the rock: the same seed on the same lot is the same one.</summary>
        public static void Roll(LotModel m, int seed)
        {
            var rnd = new Random(unchecked(seed * 7349 + 11));
            Carve(m, Kinds[rnd.Next(Kinds.Length)], seed);
        }

        /// <summary>Carves a home of a kind (house, hall, tavern, smithy, shop) and furnishes it.</summary>
        public static void Carve(LotModel m, string kind, int seed)
        {
            for (int k = 0; k < 14; k++)
            {
                m.Clear();
                if (Lay(m, kind, new Random(unchecked(seed * 31 + k * 7919)), k > 9) && Fill(m, unchecked(seed + k * 101)) && RandomBuilding.Livable(m) && (m.W * m.D < 28 || m.Rooms.Keys.Any(id => Bed(m, id)))) { Paint(m, seed); return; }
            }
            m.Clear();
            m.AddRoom(0, new Rect(0, 0, m.W, m.D), Room);
            Fill(m, seed);
            Paint(m, seed);
        }

        static void Paint(LotModel m, int seed)
        {
            int stone = Stones[((seed * 7 + 3) & 0x7fffffff) % Stones.Length];
            foreach (var r in m.Rooms.Values) r.WallColor = stone;
        }

        static string Main(string kind) => kind switch { "tavern" => "dwarf_tavern", "smithy" => "dwarf_smithy", "shop" => "dwarf_shop", _ => Room };

        /// <summary>The rooms: a great one, a column of smaller ones at one side of it or both, chambers upstairs.</summary>
        static bool Lay(LotModel m, string kind, Random rnd, bool plain)
        {
            int W = m.W, D = m.D;
            if (W < 3 || D < 3) return false;
            int depth = D <= 5 || kind is "hall" or "tavern" ? D : D - rnd.Next(2);
            int left = 0, right = 0;
            if (W >= 11) { left = 3 + rnd.Next(2); right = 3 + rnd.Next(2); if (W - left - right > 9) { left++; right++; } }
            else if (W >= 7) { if (rnd.Next(2) == 0) left = W >= 9 ? 3 + rnd.Next(2) : 3; else right = W >= 9 ? 3 + rnd.Next(2) : 3; }
            int mw = W - left - right;
            // (what the small rooms are for, by whose home it is)
            var small = new Queue<string>(kind switch
            {
                "tavern" => new[] { "dwarf_cellar", "dwarf_kitchen", "dwarf_cellar", "dwarf_chamber" },
                "smithy" => new[] { "dwarf_vault", "dwarf_chamber", "dwarf_kitchen", "dwarf_cellar" },
                "shop" => new[] { "dwarf_vault", "dwarf_kitchen", "dwarf_chamber", "dwarf_cellar" },
                "hall" => new[] { "dwarf_vault", "dwarf_kitchen", "dwarf_cellar", "dwarf_chamber" },
                _ => rnd.Next(3) switch { 0 => new[] { "dwarf_kitchen", "dwarf_chamber", "dwarf_cellar", "dwarf_vault" }, 1 => new[] { "dwarf_chamber", "dwarf_kitchen", "dwarf_cellar", "dwarf_smithy" }, _ => new[] { "dwarf_kitchen", "dwarf_cellar", "dwarf_chamber", "dwarf_cellar" } },
            });
            var main = new Rect(left, 0, mw, depth);
            var all = new List<(Rect R, string Type)> { (main, Main(kind)) };
            bool chamber = false;
            foreach (var (x, w) in new[] { (0, left), (W - right, right) })
            {
                if (w == 0) continue;
                int d = Math.Max(3, depth - (depth > 5 ? rnd.Next(2) : 0));
                if (d >= 6) { int f = 3; all.Add((new Rect(x, 0, w, f), small.Dequeue())); all.Add((new Rect(x, f, w, d - f), small.Dequeue())); }
                else all.Add((new Rect(x, 0, w, d), small.Dequeue()));
            }
            // a home with nowhere to sleep on the street's floor has its chambers over it, and so has every larger one
            chamber = all.Any(a => a.Type == "dwarf_chamber");
            bool up = depth >= 5 && mw >= 4 && !plain && (!chamber || kind is "hall" or "tavern" || rnd.Next(3) > 0);
            if (!up && !chamber)
            {
                // (no stairs: a chamber behind the great room, or beside the hearth)
                if (depth >= 7) { main = new Rect(left, 0, mw, depth - 3); all[0] = (main, all[0].Type); all.Add((new Rect(left, depth - 3, mw, 3), "dwarf_chamber")); }
                else if (all.Count > 1) all[^1] = (all[^1].R, "dwarf_chamber");
            }
            foreach (var (r, type) in all) if (m.AddRoom(0, r, type) == 0) return false;
            if (!up) return true;
            // (the stairs along a side wall of the great room, up toward the back)
            bool atLeft = rnd.Next(2) == 0;
            int sx = atLeft ? main.X : main.X + main.W - 1;
            if (m.AddProp("stairs", 0, sx, depth - (depth >= 6 ? 4 : 3), 0, check: false) == null) return false;
            int over = m.AddRoom(1, new Rect(main.X, 0, main.W, depth), "dwarf_chamber");
            if (over == 0) return false;
            if (left > 0) m.AddRoom(1, new Rect(0, 0, left, depth), kind == "hall" ? "dwarf_study" : "dwarf_chamber");
            if (right > 0 && (kind is "hall" or "tavern" || rnd.Next(2) == 0)) m.AddRoom(1, new Rect(W - right, 0, right, depth), "dwarf_chamber");
            return m.Props.Any(p => p.Id == "stairs");
        }

        /// <summary>Furnishes every room; one that ends up shutting something in is tried again, then left bare.</summary>
        static bool Fill(LotModel m, int seed)
        {
            foreach (int id in m.Rooms.Keys.OrderBy(i => i).ToList())
            {
                bool ok = false;
                for (int k = 0; k < 4 && !ok; k++)
                {
                    Furnisher.Furnish(m, id, unchecked(seed + k * 7717));
                    ok = RandomBuilding.Livable(m) && (k == 3 || m.Rooms[id].Type != "dwarf_chamber" || Bed(m, id));
                }
                if (ok) continue;
                int level = m.LevelOf(id);
                var tiles = m.TilesOf(id, level).ToHashSet();
                m.Props.RemoveAll(p => p.Level == level && PropInfos.Get(p.Id)?.Stairs != true && m.FootprintTiles(p).Any(tiles.Contains));
            }
            return true;
        }

        /// <summary>Does a room have a bed? (One with no room for a great one gets a cot, if that fits.)</summary>
        static bool Bed(LotModel m, int id)
        {
            int level = m.LevelOf(id);
            var tiles = m.TilesOf(id, level).ToHashSet();
            bool Has() => m.Props.Any(p => p.Level == level && HomeNav.IsBed(p.Id) && m.FootprintTiles(p).Any(tiles.Contains));
            if (Has() || m.Rooms[id].Type != "dwarf_chamber") return Has();
            foreach (var (x, z) in tiles)
                for (int rot = 0; rot < 4; rot++)
                {
                    var (fx, fz) = LotModel.PropFront(new Prop { Rot = rot });
                    var (w, d) = (rot & 1) == 0 ? (1, 2) : (2, 1);
                    // (its head against a wall)
                    if (tiles.Contains((fx > 0 ? x - 1 : fx < 0 ? x + w : x, fz > 0 ? z - 1 : fz < 0 ? z + d : z))) continue;
                    if (m.AddProp("dwarf_cot", level, x, z, rot) is not Prop p) continue;
                    if (RandomBuilding.Livable(m)) return true;
                    m.RemoveProp(p.Uid);
                }
            return false;
        }

        /// <summary>The hollow a new plot begins with: one great room, bare, with a door onto the street.</summary>
        public static void Hollow(LotModel m)
        {
            if (!m.IsEmpty) return;
            m.AddRoom(0, new Rect(0, 0, m.W, m.D), Room);
        }

        /// <summary>The ready-made homes (Templates.cs).</summary>
        public static IEnumerable<Template> Templates()
        {
            Template Of(string id, string name, string kind, int salt) => new(id, name, (m, s) => Carve(m, kind, unchecked(s * 5 + salt))) { Rock = true };
            yield return Of("dwarf_house1", Loc.N("Dwarven Home"), "house", 1);
            yield return Of("dwarf_house2", Loc.N("Miner's Home"), "house", 2);
            yield return Of("dwarf_house3", Loc.N("Hearth & Chamber"), "house", 3);
            yield return Of("dwarf_hall", Loc.N("Great House"), "hall", 4);
            yield return Of("dwarf_forge", Loc.N("Forge"), "smithy", 5);
            yield return Of("dwarf_tavern", Loc.N("Drinking Hall"), "tavern", 6);
            yield return Of("dwarf_shop", Loc.N("Dwarven Shop"), "shop", 7);
        }
    }
}
