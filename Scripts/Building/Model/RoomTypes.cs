// Room types: their default look and what the furnisher puts in them. Engine-free. Colours are palette indices
// (Palette.WallPaint for walls / floors). Add a type with RoomTypes.Add(new RoomType { ... }).
using System;
using System.Collections.Generic;
using Hearthwick.Core;

namespace Hearthwick.Building.Model
{
    /// <summary>Where the furnisher puts a piece. WallMiddle: against a wall like Wall, in the middle of the one with
    /// the most room in front of it (the chalkboard). NextTo: beside the latest piece of another kind, facing it (seats at a
    /// table). Facing: in rows across the room in front of the latest piece of another kind, facing it, every other row
    /// left free to walk and sit down from, the first a row away from it (school desks before the chalkboard). Beside: a row
    /// out from the latest piece of another kind and off to its side, facing back toward its wall, room to sit on that side
    /// (the teacher's desk by the chalkboard: the teacher sits between it and the wall, facing the class).</summary>
    public enum FurnishMode { Wall, Corner, Center, NextTo, Anywhere, Facing, WallMiddle, Beside }

    public sealed record FurnishItem(string Prop, int Min, int Max, FurnishMode Mode, string NextTo = null);

    public sealed class RoomType : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        public string WallStyle { get; init; } = "timber";
        public int WallColor { get; init; }
        public int InteriorColor { get; init; } = 1;
        public string InteriorStyle { get; init; } = Styles.PlainInside;
        public string FloorStyle { get; init; } = "boards";
        public int FloorColor { get; init; } = 10;
        /// <summary>Built on the seabed: the only kind offered there, and never on land (LotModel.Sea).</summary>
        public bool Sea { get; init; }
        /// <summary>One of the dwarves' rooms: the only kinds offered in their halls, and nowhere else (LotModel.Rock).</summary>
        public bool Rock { get; init; }
        public List<FurnishItem> Recipe { get; init; } = new();
    }

    public static class Styles
    {
        /// <summary>Outside wall looks: (id, name, pattern texture, timber framing).</summary>
        public static readonly (string Id, string Name, string Pattern, bool Timber)[] Walls =
        {
            ("timber", Loc.N("Timber & Plaster"), "plaster", true),
            ("plaster", Loc.N("Plaster"), "plaster", false),
            ("stone", Loc.N("Stone"), "stone", false),
            ("brick", Loc.N("Brick"), "brick", false),
            ("planks", Loc.N("Wood Planks"), "planks", false),
            ("stone_timber", Loc.N("Stone & Timber"), "stone", true),
            ("seastone", Loc.N("Sea Stones"), "plaster", false),
            (Hewn, Loc.N("Hewn Stone"), "ashlar", false),
        };

        /// <summary>The roof of shells: scallops for tiles, a snail shell on a tower.</summary>
        public const string Shells = "shells";
        /// <summary>The sea's own walls: sea stones, a frieze of scallops, shell columns, portholes, an arch with a kelp
        /// curtain (BuildingMesher.Sea.cs).</summary>
        public static bool IsSeaWall(string id) => id == SeaStone;
        public const string SeaStone = "seastone", Nacre = "nacre", ShellSand = "shellsand";
        /// <summary>What a room on the seabed may be painted with, and what one on land may (the one never offers the other's).</summary>
        public static bool ForSea(string id) => id is SeaStone or Nacre or ShellSand or Shells;
        public static readonly string[] SeaInteriors = { Nacre, "stone" }, SeaFloors = { ShellSand, "stone", "cobble" };
        /// <summary>The dwarves' own: hewn stone outside, dressed stone inside, slabs on the floor. What else a room in their halls may
        /// be painted with is the land's (RockInteriors, RockFloors).</summary>
        public const string Hewn = "hewn", Dressed = "dressed", Slabs = "slabs";
        public static bool ForRock(string id) => id is Hewn or Dressed or Slabs;
        public static readonly string[] RockInteriors = { "stone", "panelling", "boards", "limewash", PlainInside }, RockFloors = { "boards", "cobble", "carpet", "stone" };
        /// <summary>Offered to a lot on the seabed (sea), in the dwarves' halls (rock) or on land: walls, inside finishes, floors, roofs.</summary>
        public static bool Offered(string id, bool sea, string[] seaToo = null, bool rock = false, string[] rockToo = null) =>
            sea ? ForSea(id) || (seaToo != null && Array.IndexOf(seaToo, id) >= 0)
            : rock ? ForRock(id) || (rockToo != null && Array.IndexOf(rockToo, id) >= 0)
            : !ForSea(id) && !ForRock(id);
        /// <summary>The walls and roofs a building on land comes in by itself (RandomBuilding rolls from these, so a seed
        /// stays the same building when the sea gets a new material).</summary>
        public static readonly string[] LandWalls = { "timber", "plaster", "stone", "brick", "planks", "stone_timber" };
        public static readonly string[] LandRoofs = { "rooftiles", "thatch", "slate", "shingles" };

        /// <summary>The inside walls' finishes: (id, name, pattern texture). The plain one has no pattern: the flat paint
        /// every room had before there were finishes, so a lot saved without one looks as it did.</summary>
        public const string PlainInside = "plain";
        public static readonly (string Id, string Name, string Pattern)[] Interiors =
        {
            (PlainInside, Loc.N("Smooth Plaster"), null),
            ("limewash", Loc.N("Limewash"), "plaster"),
            ("panelling", Loc.N("Wood Panelling"), "planks"),
            ("boards", Loc.N("Boarded"), "boards"),
            ("stone", Loc.N("Bare Stone"), "stone"),
            ("brick", Loc.N("Bare Brick"), "brick"),
            (Nacre, Loc.N("Mother-of-Pearl"), Nacre),
            (Dressed, Loc.N("Dressed Stone"), "ashlar"),
        };

        public static readonly (string Id, string Name, string Pattern)[] Floors =
        {
            ("boards", Loc.N("Floorboards"), "boards"),
            ("stone", Loc.N("Flagstones"), "stone"),
            ("cobble", Loc.N("Cobbles"), "cobble"),
            ("brick", Loc.N("Brick Tiles"), "brick"),
            ("carpet", Loc.N("Carpet"), "plaster"),
            ("straw", Loc.N("Straw"), "thatch"),
            (ShellSand, Loc.N("Shell Sand"), ShellSand),
            (Slabs, Loc.N("Stone Slabs"), Slabs),
        };

        public static readonly (string Id, string Name)[] RoofShapes = { ("gable", Loc.N("Gable")), ("hip", Loc.N("Hipped")), ("flat", Loc.N("Flat")) };
        public static readonly (string Id, string Name)[] RoofMaterials = { ("rooftiles", Loc.N("Clay Tiles")), ("thatch", Loc.N("Thatch")), ("slate", Loc.N("Slate")), ("shingles", Loc.N("Shingles")), (Shells, Loc.N("Shells")) };

        /// <summary>Snow blocks: an outside wall offered only on lots in the snow of the north, so it is not one of Walls
        /// (which random buildings pick from anywhere). A lone round room of it is an igloo (LotModel.Igloo.cs).</summary>
        public const string SnowWall = "snow";
        public static readonly string SnowWallName = Loc.N("Snow Blocks");

        public static string WallPattern(string id)
        {
            if (id == SnowWall) return "snowblock";
            foreach (var w in Walls) if (w.Id == id) return w.Pattern;
            return "plaster";
        }
        public static bool WallTimber(string id) { foreach (var w in Walls) if (w.Id == id) return w.Timber; return false; }
        /// <summary>The pattern of an inside finish, or null: plain paint (also for an id this game does not know).</summary>
        public static string InteriorPattern(string id) { foreach (var w in Interiors) if (w.Id == id) return w.Pattern; return null; }
        public static string FloorPattern(string id) { foreach (var f in Floors) if (f.Id == id) return f.Pattern; return "boards"; }
    }

    public static class RoomTypes
    {
        public static readonly Registry<RoomType> All = new();
        public static RoomType GetOrDefault(string id) => All.Get(id) ?? All.Get("living");
        public static void Add(RoomType t) => All.Add(t);

        static RoomTypes()
        {
            Add(new RoomType
            {
                Id = "living", Name = Loc.N("Living Room"), InteriorColor = 0, FloorStyle = "boards", FloorColor = 10,
                Recipe = { new("fireplace", 1, 1, FurnishMode.Wall), new("rug", 1, 1, FurnishMode.Center), new("table_round", 1, 1, FurnishMode.Center),
                           new("chair", 2, 3, FurnishMode.NextTo, "table_round"), new("bookshelf", 1, 2, FurnishMode.Wall), new("potted_plant", 1, 2, FurnishMode.Corner),
                           new("chest", 0, 1, FurnishMode.Wall), new("spinning_wheel", 0, 1, FurnishMode.Anywhere) },
            });
            Add(new RoomType
            {
                Id = "bedroom", Name = Loc.N("Bedroom"), InteriorColor = 6, FloorStyle = "boards", FloorColor = 11,
                Recipe = { new("bed", 1, 1, FurnishMode.Wall), new("chest", 1, 1, FurnishMode.Wall), new("wardrobe", 1, 1, FurnishMode.Wall),
                           new("rug_small", 1, 1, FurnishMode.Center), new("lantern_stand", 1, 1, FurnishMode.Corner), new("desk", 0, 1, FurnishMode.Wall),
                           new("potted_plant", 0, 1, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "kitchen", Name = Loc.N("Kitchen"), InteriorColor = 2, FloorStyle = "brick", FloorColor = 8,
                Recipe = { new("stove", 1, 1, FurnishMode.Wall), new("cupboard", 1, 2, FurnishMode.Wall), new("table", 1, 1, FurnishMode.Center),
                           new("stool", 2, 3, FurnishMode.NextTo, "table"), new("barrel", 1, 2, FurnishMode.Corner), new("sacks", 0, 1, FurnishMode.Corner),
                           new("cauldron", 0, 1, FurnishMode.Anywhere) },
            });
            Add(new RoomType
            {
                Id = "tavern", Name = Loc.N("Tavern Hall"), InteriorColor = 2, FloorStyle = "boards", FloorColor = 10,
                Recipe = { new("counter", 1, 1, FurnishMode.Wall), new("barrel", 2, 4, FurnishMode.Corner), new("fireplace", 1, 1, FurnishMode.Wall),
                           new("table_round", 2, 3, FurnishMode.Center), new("stool", 3, 6, FurnishMode.NextTo, "table_round"),
                           new("lantern_stand", 1, 2, FurnishMode.Corner), new("shelf_goods", 0, 1, FurnishMode.Wall) },
            });
            Add(new RoomType
            {
                Id = "bakery", Name = Loc.N("Bakery"), InteriorColor = 2, FloorStyle = "stone", FloorColor = 0,
                Recipe = { new("bread_oven", 1, 1, FurnishMode.Wall), new("counter", 1, 1, FurnishMode.Center), new("shelf_goods", 1, 2, FurnishMode.Wall),
                           new("sacks", 1, 3, FurnishMode.Corner), new("table", 0, 1, FurnishMode.Center), new("barrel", 0, 1, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "smithy", Name = Loc.N("Smithy"), WallStyle = "stone_timber", InteriorColor = 9, FloorStyle = "cobble", FloorColor = 9,
                Recipe = { new("forge", 1, 1, FurnishMode.Wall), new("anvil", 1, 1, FurnishMode.Center), new("workbench", 1, 1, FurnishMode.Wall),
                           new("weapon_rack", 1, 2, FurnishMode.Wall), new("barrel", 1, 2, FurnishMode.Corner), new("crate", 0, 2, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "shop", Name = Loc.N("Shop"), InteriorColor = 5, FloorStyle = "boards", FloorColor = 10,
                Recipe = { new("counter", 1, 1, FurnishMode.Center), new("shelf_goods", 2, 3, FurnishMode.Wall), new("crate", 1, 2, FurnishMode.Corner),
                           new("barrel", 0, 2, FurnishMode.Corner), new("potted_plant", 0, 1, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "storage", Name = Loc.N("Storeroom"), InteriorColor = 10, FloorStyle = "stone", FloorColor = 9,
                Recipe = { new("crate", 2, 4, FurnishMode.Wall), new("barrel", 2, 4, FurnishMode.Corner), new("sacks", 1, 3, FurnishMode.Anywhere),
                           new("chest", 0, 1, FurnishMode.Wall) },
            });
            Add(new RoomType
            {
                Id = "stable", Name = Loc.N("Stable"), WallStyle = "planks", WallColor = 10, InteriorColor = 10, FloorStyle = "straw", FloorColor = 7,
                Recipe = { new("hay_bale", 2, 4, FurnishMode.Wall), new("trough", 1, 2, FurnishMode.Wall), new("barrel", 0, 1, FurnishMode.Corner),
                           new("lantern_stand", 0, 1, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "study", Name = Loc.N("Study"), InteriorColor = 3, FloorStyle = "carpet", FloorColor = 6,
                Recipe = { new("bookshelf", 2, 3, FurnishMode.Wall), new("desk", 1, 1, FurnishMode.Wall), new("chair", 1, 1, FurnishMode.NextTo, "desk"),
                           new("rug", 0, 1, FurnishMode.Center), new("lantern_stand", 1, 1, FurnishMode.Corner), new("potted_plant", 0, 1, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "classroom", Name = Loc.N("Classroom"), InteriorColor = 0, FloorStyle = "boards", FloorColor = 10,
                Recipe = { new("chalkboard", 1, 1, FurnishMode.WallMiddle), new("teacher_desk", 1, 1, FurnishMode.Beside, "chalkboard"),
                           new("chair", 1, 1, FurnishMode.NextTo, "teacher_desk"), new("school_desk", 4, 8, FurnishMode.Facing, "chalkboard"), new("globe", 1, 1, FurnishMode.Corner),
                           new("bookshelf", 1, 2, FurnishMode.Wall), new("lectern", 0, 1, FurnishMode.Corner), new("lantern_stand", 0, 1, FurnishMode.Corner),
                           new("potted_plant", 0, 1, FurnishMode.Corner) },
            });
            Add(new RoomType
            {
                Id = "infirmary", Name = Loc.N("Consulting Room"), InteriorColor = 4, FloorStyle = "stone", FloorColor = 0,
                Recipe = { new("sickbed", 1, 2, FurnishMode.Wall), new("medicine_cabinet", 1, 1, FurnishMode.Wall), new("apothecary_bench", 1, 1, FurnishMode.Wall),
                           new("folding_screen", 0, 1, FurnishMode.NextTo, "sickbed"), new("desk", 0, 1, FurnishMode.Wall), new("chair", 1, 1, FurnishMode.NextTo, "desk"),
                           new("washtub", 0, 1, FurnishMode.Corner), new("lantern_stand", 1, 1, FurnishMode.Corner), new("bench", 0, 1, FurnishMode.Wall),
                           new("potted_plant", 0, 1, FurnishMode.Corner) },
            });
            // the one room of the seabed: sea stones outside, mother-of-pearl inside, a floor of shell sand, its own furniture
            Add(new RoomType
            {
                Id = "sea", Name = Loc.N("Sea Room"), Sea = true, WallStyle = Styles.SeaStone, WallColor = 12, InteriorStyle = Styles.Nacre, InteriorColor = 12,
                FloorStyle = Styles.ShellSand, FloorColor = 16,
                Recipe = { new("clam_bed", 1, 1, FurnishMode.Wall), new("sand_dollar_rug", 1, 1, FurnishMode.Center), new("rock_table", 1, 1, FurnishMode.Center),
                           new("sponge_pouf", 1, 2, FurnishMode.NextTo, "rock_table"), new("coral_shelf", 1, 2, FurnishMode.Wall), new("pearl_lamp", 1, 1, FurnishMode.Corner),
                           new("shell_mirror", 0, 1, FurnishMode.Wall), new("clam_chest", 0, 1, FurnishMode.Wall), new("jelly_lantern", 0, 1, FurnishMode.Corner),
                           new("sea_anemone", 0, 1, FurnishMode.Corner) },
            });
            // the dwarves' rooms, carved out of the rock (RockStyle.cs)
            RoomType Carved(string id, string name, int inside, int floor, params FurnishItem[] recipe) => new()
            {
                Id = id, Name = name, Rock = true, WallStyle = Styles.Hewn, WallColor = 17, InteriorStyle = Styles.Dressed, InteriorColor = inside, FloorStyle = Styles.Slabs, FloorColor = floor,
                Recipe = new List<FurnishItem>(recipe),
            };
            Add(Carved("dwarf_hall", Loc.N("Hearth Hall"), 21, 17, new("dwarf_hearth", 1, 1, FurnishMode.WallMiddle), new("dwarf_rug", 1, 1, FurnishMode.Center), new("dwarf_table", 1, 1, FurnishMode.Center),
                new("dwarf_chair", 2, 3, FurnishMode.NextTo, "dwarf_table"), new("dwarf_shelf", 1, 2, FurnishMode.Wall), new("dwarf_rack", 0, 1, FurnishMode.Wall), new("crystal_lamp", 1, 1, FurnishMode.Corner),
                new("dwarf_chest", 0, 1, FurnishMode.Wall), new("mushroom_tub", 0, 1, FurnishMode.Corner), new("dwarf_banner", 1, 2, FurnishMode.Wall)));
            Add(Carved("dwarf_chamber", Loc.N("Sleeping Chamber"), 21, 17, new("dwarf_bed", 1, 1, FurnishMode.Wall), new("dwarf_rug", 0, 1, FurnishMode.Center), new("dwarf_chest", 1, 1, FurnishMode.Wall),
                new("crystal_lamp", 1, 1, FurnishMode.Corner), new("dwarf_cot", 0, 1, FurnishMode.Wall), new("dwarf_shelf", 0, 1, FurnishMode.Wall), new("dwarf_stool", 0, 1, FurnishMode.Corner), new("dwarf_banner", 0, 1, FurnishMode.Wall)));
            Add(Carved("dwarf_kitchen", Loc.N("Dwarven Kitchen"), 21, 17, new("dwarf_stove", 1, 1, FurnishMode.Wall), new("dwarf_larder", 1, 2, FurnishMode.Wall), new("dwarf_hams", 1, 1, FurnishMode.Wall),
                new("dwarf_table", 0, 1, FurnishMode.Center), new("dwarf_stool", 1, 2, FurnishMode.NextTo, "dwarf_table"), new("sacks", 0, 1, FurnishMode.Corner), new("mushroom_tub", 1, 1, FurnishMode.Corner)));
            Add(Carved("dwarf_cellar", Loc.N("Keg Cellar"), 21, 17, new("dwarf_kegs", 1, 2, FurnishMode.Wall), new("barrel", 1, 2, FurnishMode.Corner), new("crystal_lamp", 1, 1, FurnishMode.Corner), new("dwarf_stool", 0, 1, FurnishMode.Anywhere)));
            Add(Carved("dwarf_smithy", Loc.N("Forge Room"), 21, 17, new("dwarf_forge", 1, 1, FurnishMode.WallMiddle), new("dwarf_anvil", 1, 1, FurnishMode.Center), new("dwarf_ingots", 1, 2, FurnishMode.Wall),
                new("dwarf_rack", 1, 2, FurnishMode.Wall), new("ore_cart", 0, 1, FurnishMode.Corner), new("washtub", 0, 1, FurnishMode.Corner), new("dwarf_stool", 0, 1, FurnishMode.Anywhere)));
            Add(Carved("dwarf_tavern", Loc.N("Drinking Hall"), 21, 17, new("dwarf_kegs", 1, 2, FurnishMode.Wall), new("dwarf_hearth", 1, 1, FurnishMode.Wall), new("dwarf_counter", 1, 1, FurnishMode.Anywhere),
                new("dwarf_table", 1, 2, FurnishMode.Center), new("dwarf_bench", 1, 2, FurnishMode.NextTo, "dwarf_table"), new("dwarf_stool", 1, 3, FurnishMode.NextTo, "dwarf_table"), new("dwarf_banner", 1, 2, FurnishMode.Wall), new("crystal_lamp", 1, 1, FurnishMode.Corner)));
            Add(Carved("dwarf_shop", Loc.N("Dwarven Shop"), 21, 17, new("dwarf_counter", 1, 1, FurnishMode.Center), new("dwarf_larder", 1, 2, FurnishMode.Wall), new("dwarf_ingots", 1, 2, FurnishMode.Wall), new("dwarf_rack", 0, 1, FurnishMode.Wall),
                new("crystal_lamp", 1, 2, FurnishMode.Corner), new("crate", 1, 2, FurnishMode.Corner), new("dwarf_banner", 0, 1, FurnishMode.Wall)));
            Add(Carved("dwarf_vault", Loc.N("Treasure Vault"), 21, 17, new("gold_heap", 1, 2, FurnishMode.Corner), new("dwarf_chest", 1, 3, FurnishMode.Wall), new("dwarf_ingots", 1, 1, FurnishMode.Wall), new("dwarf_rack", 0, 1, FurnishMode.Wall),
                new("crystal_lamp", 1, 1, FurnishMode.Corner), new("ore_cart", 0, 1, FurnishMode.Anywhere)));
            Add(Carved("dwarf_study", Loc.N("Rune Study"), 21, 17, new("dwarf_shelf", 2, 3, FurnishMode.Wall), new("dwarf_table", 1, 1, FurnishMode.Center), new("dwarf_chair", 1, 1, FurnishMode.NextTo, "dwarf_table"), new("dwarf_rug", 0, 1, FurnishMode.Center),
                new("crystal_lamp", 1, 1, FurnishMode.Corner), new("dwarf_banner", 0, 1, FurnishMode.Wall)));
        }
    }
}
