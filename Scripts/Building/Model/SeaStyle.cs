// What is built on the seabed (LotModel.Sea: the lot lies under water, World/Plots.cs) is a sea room (RoomTypes "sea"):
// walls of sea stones, mother-of-pearl inside, a floor of shell sand, its own furniture. A new room is one by itself,
// whatever kind was picked, and a ready-made or rolled building becomes one room by room, furnished again from the
// sea's furniture, its garden changing what grows on land for what grows here. Engine-free.
using System;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public static class SeaStyle
    {
        public const string Room = "sea";
        // (indices into Palette.WallPaint and RoofPaint, the sea's own: shell pink, coral, sea glass, lilac; coral, sea green, lilac, shell)
        static readonly int[] WallPaints = { 12, 13, 14, 15 }, RoofPaints = { 10, 11, 12, 13 };

        /// <summary>An empty lot on the seabed starts with a roof of shells.</summary>
        public static void Blank(LotModel m)
        {
            if (!m.IsEmpty || m.RoofMaterial != "rooftiles") return;
            m.RoofMaterial = Styles.Shells;
            m.RoofColor = RoofPaints[0];
        }

        /// <summary>Does the building stay under the surface, its roof included (a snail shell on a tower stands higher)? One floor
        /// always will do.</summary>
        public static bool Under(LotModel m) => m.TopLevel <= 0 ||
            0.25f + 2.8f * (m.TopLevel + 1) + (m.Rounds.Any(r => r.Level == m.TopLevel) ? 4.6f : 3f) < m.WaterOver;

        /// <summary>A new room is a sea room, its outside walls those of the sea room under it or beside it (a building keeps
        /// one look), else the sea room's own.</summary>
        public static void NewRoom(LotModel m, Room r)
        {
            var rt = RoomTypes.GetOrDefault(Room);
            var like = m.Rooms.Values.FirstOrDefault(o => o != r && Styles.IsSeaWall(o.WallStyle));
            r.Type = rt.Id;
            r.WallStyle = like?.WallStyle ?? rt.WallStyle;
            r.WallColor = like?.WallColor ?? rt.WallColor;
            r.InteriorStyle = rt.InteriorStyle; r.InteriorColor = rt.InteriorColor;
            r.FloorStyle = rt.FloorStyle; r.FloorColor = rt.FloorColor;
        }

        /// <summary>A whole building (a template, a roll) made of sea rooms: all of sea stones (its stone towers coral red),
        /// furnished from the sea's furniture, its garden what grows down here.</summary>
        public static void Dress(LotModel m, int seed)
        {
            var rnd = new Random(seed * 31 + 7);
            int wall = WallPaints[rnd.Next(WallPaints.Length)];
            var rt = RoomTypes.GetOrDefault(Room);
            foreach (var r in m.Rooms.Values)
            {
                // (a tower of stone or brick on land is one of coral-red stones here)
                bool stone = r.WallStyle.Contains("stone") || r.WallStyle.Contains("brick");
                r.Type = rt.Id;
                r.WallStyle = Styles.SeaStone;
                r.WallColor = stone && m.Rooms.Count > 1 ? 13 : wall;
                r.InteriorStyle = rt.InteriorStyle; r.InteriorColor = rt.InteriorColor;
                r.FloorStyle = rt.FloorStyle; r.FloorColor = rt.FloorColor;
            }
            // every room furnished again from the sea's furniture (a room it shuts something in is furnished once more, then
            // left bare, as a roll's are)
            foreach (int id in m.Rooms.Keys.OrderBy(i => i).ToList())
            {
                bool ok = false;
                for (int k = 0; k < 4 && !ok; k++)
                {
                    Furnisher.Furnish(m, id, unchecked(seed + k * 7717));
                    ok = RandomBuilding.Livable(m);
                }
                if (ok) continue;
                int level = m.LevelOf(id);
                var tiles = m.TilesOf(id, level).ToHashSet();
                m.Props.RemoveAll(p => p.Level == level && PropInfos.Get(p.Id)?.Stairs != true && m.FootprintTiles(p).Any(tiles.Contains));
            }
            m.RoofMaterial = Styles.Shells;
            m.RoofColor = RoofPaints[rnd.Next(RoofPaints.Length)];
            // the garden: what grows on land makes way for what grows here, hedges and pickets for open sand
            m.Fences.Clear();
            string[] beds = { "sea_anemone", "sea_coral", "sea_shell", "sea_grass" };
            foreach (var p in m.Props.ToList())
            {
                string to = p.Id switch
                {
                    "flowerbed" or "veggie_patch" => beds[rnd.Next(beds.Length)],
                    "bush" or "beehive" or "rose_arch" => rnd.Next(2) == 0 ? "sea_coral" : "sea_fan",
                    "tree_fruit" or "tree_small" or "scarecrow" => "sea_kelp",
                    "lamp_post" or "lantern_stand" => "sea_lantern",
                    "potted_plant" => "sea_anemone",
                    "pond" or "well" or "hay_bale" or "haystack" or "wheat_stook" or "cart" or "wheelbarrow" or "washtub" or "trough" or "feed_trough" or "woodpile" or
                        "laundry_line" or "chicken_coop" or "mud_wallow" or "pig_sty" or "campfire" => null,
                    "planter_box" or "pumpkin_pile" => "sea_tubes",
                    _ => PropInfos.Get(p.Id) is { Sea: true } or { Stairs: true } ? p.Id : null,   // (a market stall, a barrel: not down here)
                };
                if (to == p.Id) continue;
                m.RemoveProp(p.Uid);
                if (to != null) m.AddProp(to, p.Level, p.X, p.Z, p.Rot);
            }
        }
    }
}
