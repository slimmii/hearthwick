// What the building model needs to know about each prop (engine-free): footprint in tiles, where it may stand, whether
// it blocks, which rooms the furnisher puts it in. The meshes live in Building/PropMeshes.cs under the same ids.
// Add a prop: PropInfos.Add(new PropInfo { Id = "...", ... }) here and a builder in PropMeshes.
using System;
using Hearthwick.Core;

namespace Hearthwick.Building.Model
{
    public enum PropPlace
    {
        /// <summary>On a room's floor.</summary>
        Indoor,
        /// <summary>On a room's floor with its back against a wall.</summary>
        Wall,
        /// <summary>Outside, on the lot's ground.</summary>
        Outdoor,
        /// <summary>Anywhere on the ground floor (inside or out) or on a room's floor upstairs.</summary>
        Any,
    }

    public sealed class PropInfo : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        public string Category { get; init; } = Loc.N("Furniture");
        public int W { get; init; } = 1;
        public int D { get; init; } = 1;
        public PropPlace Place { get; init; } = PropPlace.Indoor;
        /// <summary>Lies on the floor (rugs, paths): other props may stand on it, nothing collides.</summary>
        public bool Flat { get; init; }
        public bool Solid { get; init; } = true;
        /// <summary>Collision height in metres.</summary>
        public float Height { get; init; } = 0.9f;
        public bool Stairs { get; init; }
        /// <summary>Stairs of one tile, climbed hand over hand: the hatch in the floor above is its own tile (LotModel.LadderExit
        /// is where the climber steps off).</summary>
        public bool Ladder { get; init; }
        /// <summary>Gives light at night.</summary>
        public bool Light { get; init; }
        /// <summary>For gardens under water: build mode offers it on the seabed only.</summary>
        public bool Sea { get; init; }
        /// <summary>The dwarves' own: build mode offers it in their halls only (with whatever else stands in a room).</summary>
        public bool Rock { get; init; }
        /// <summary>Tall: kept away from windows by the furnisher.</summary>
        public bool Tall { get; init; }
        /// <summary>A chest: how many pockets it has for things out of the bag (Scripts/Storage/).</summary>
        public int Holds { get; init; }
        /// <summary>For showing things off: how many places it has (Scripts/Storage/; where they are: PropMeshes.ShowSpots).</summary>
        public int Shows { get; init; }
        /// <summary>What it costs in coins (0: it is free, as nearly everything one builds with). Paid when it is put down, given
        /// back when it goes (Storage/StorageFeature.cs). Nothing picks these by itself: no template, no roll of the dice.</summary>
        public int Cost { get; init; }
        /// <summary>Offered on land, in the rock and on the seabed alike.</summary>
        public bool Anywhere { get; init; }
    }

    public static class PropInfos
    {
        public static readonly Registry<PropInfo> All = new();
        public static PropInfo Get(string id) => All.Get(id);
        public static void Add(PropInfo p) => All.Add(p);

        static PropInfos()
        {
            // bedroom / living
            Add(new PropInfo { Id = "bed", Name = Loc.N("Bed"), W = 1, D = 2, Place = PropPlace.Wall, Height = 0.6f });
            Add(new PropInfo { Id = "bed_double", Name = Loc.N("Double Bed"), W = 2, D = 2, Place = PropPlace.Wall, Height = 0.6f });
            Add(new PropInfo { Id = "chest", Name = Loc.N("Chest"), Holds = 24, Place = PropPlace.Wall, Height = 0.6f });
            Add(new PropInfo { Id = "wardrobe", Name = Loc.N("Wardrobe"), Place = PropPlace.Wall, Height = 2.0f, Tall = true });
            Add(new PropInfo { Id = "bookshelf", Name = Loc.N("Bookshelf"), Place = PropPlace.Wall, Height = 2.0f, Tall = true });
            Add(new PropInfo { Id = "desk", Name = Loc.N("Writing Desk"), Place = PropPlace.Wall, Height = 0.8f });
            Add(new PropInfo { Id = "fireplace", Name = Loc.N("Fireplace"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.6f, Light = true, Tall = true });
            Add(new PropInfo { Id = "spinning_wheel", Name = Loc.N("Spinning Wheel"), Height = 1.0f, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "potted_plant", Name = Loc.N("Potted Plant"), Height = 1.0f, Category = Loc.N("Decor"), Place = PropPlace.Any });
            Add(new PropInfo { Id = "lantern_stand", Name = Loc.N("Standing Lantern"), Height = 1.6f, Category = Loc.N("Lighting"), Light = true, Place = PropPlace.Any });
            Add(new PropInfo { Id = "rug", Name = Loc.N("Rug"), W = 2, D = 2, Flat = true, Solid = false, Height = 0.02f, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "rug_small", Name = Loc.N("Small Rug"), W = 1, D = 1, Flat = true, Solid = false, Height = 0.02f, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "washtub", Name = Loc.N("Wash Tub"), Height = 0.6f, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "stairs", Name = Loc.N("Stairs"), W = 1, D = 3, Height = 0.2f, Stairs = true, Solid = false, Category = Loc.N("Structure") });
            Add(new PropInfo { Id = "ladder", Name = Loc.N("Ladder"), Height = 0.2f, Stairs = true, Ladder = true, Solid = false, Category = Loc.N("Structure") });

            // tables and seats
            Add(new PropInfo { Id = "table", Name = Loc.N("Table"), W = 2, D = 1, Height = 0.8f });
            Add(new PropInfo { Id = "table_round", Name = Loc.N("Round Table"), Height = 0.8f });
            Add(new PropInfo { Id = "chair", Name = Loc.N("Chair"), Height = 0.5f });
            Add(new PropInfo { Id = "stool", Name = Loc.N("Stool"), Height = 0.5f, Place = PropPlace.Any });
            Add(new PropInfo { Id = "bench", Name = Loc.N("Bench"), W = 2, D = 1, Height = 0.5f, Place = PropPlace.Any });

            // kitchen / bakery / tavern / shop
            Add(new PropInfo { Id = "stove", Name = Loc.N("Stove"), Place = PropPlace.Wall, Height = 1.2f, Light = true, Category = Loc.N("Kitchen") });
            Add(new PropInfo { Id = "bread_oven", Name = Loc.N("Bread Oven"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.8f, Light = true, Category = Loc.N("Kitchen"), Tall = true });
            Add(new PropInfo { Id = "cupboard", Name = Loc.N("Cupboard"), Place = PropPlace.Wall, Height = 1.9f, Category = Loc.N("Kitchen"), Tall = true });
            Add(new PropInfo { Id = "counter", Name = Loc.N("Counter"), W = 2, D = 1, Height = 1.0f, Category = Loc.N("Kitchen") });
            Add(new PropInfo { Id = "shelf_goods", Name = Loc.N("Goods Shelf"), Place = PropPlace.Wall, Height = 1.9f, Category = Loc.N("Kitchen"), Tall = true });
            Add(new PropInfo { Id = "cauldron", Name = Loc.N("Cauldron"), Height = 0.8f, Category = Loc.N("Kitchen"), Place = PropPlace.Any });
            Add(new PropInfo { Id = "barrel", Name = Loc.N("Barrel"), Height = 1.0f, Category = Loc.N("Storage"), Place = PropPlace.Any });
            Add(new PropInfo { Id = "crate", Name = Loc.N("Crate"), Height = 0.8f, Category = Loc.N("Storage"), Place = PropPlace.Any });
            Add(new PropInfo { Id = "sacks", Name = Loc.N("Grain Sacks"), Height = 0.7f, Category = Loc.N("Storage"), Place = PropPlace.Any });

            // work
            Add(new PropInfo { Id = "anvil", Name = Loc.N("Anvil"), Height = 0.8f, Category = Loc.N("Work"), Place = PropPlace.Any });
            Add(new PropInfo { Id = "forge", Name = Loc.N("Forge"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.6f, Light = true, Category = Loc.N("Work"), Tall = true });
            Add(new PropInfo { Id = "workbench", Name = Loc.N("Workbench"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.0f, Category = Loc.N("Work") });
            Add(new PropInfo { Id = "weapon_rack", Name = Loc.N("Weapon Rack"), Place = PropPlace.Wall, Height = 1.8f, Category = Loc.N("Work"), Tall = true });
            Add(new PropInfo { Id = "hay_bale", Name = Loc.N("Hay Bale"), Height = 0.8f, Category = Loc.N("Farm"), Place = PropPlace.Any });
            Add(new PropInfo { Id = "trough", Name = Loc.N("Water Trough"), W = 2, D = 1, Height = 0.6f, Category = Loc.N("Farm"), Place = PropPlace.Any });

            // school and the doctor's practice
            Add(new PropInfo { Id = "chalkboard", Name = Loc.N("Chalkboard"), W = 2, D = 1, Place = PropPlace.Wall, Height = 2.1f, Tall = true, Category = Loc.N("School") });
            Add(new PropInfo { Id = "teacher_desk", Name = Loc.N("Teacher's Desk"), Height = 0.85f, Category = Loc.N("School") });
            Add(new PropInfo { Id = "school_desk", Name = Loc.N("School Desk"), W = 2, D = 1, Height = 0.8f, Category = Loc.N("School") });
            Add(new PropInfo { Id = "globe", Name = Loc.N("Globe"), Height = 1.5f, Category = Loc.N("School") });
            Add(new PropInfo { Id = "lectern", Name = Loc.N("Lectern"), Height = 1.2f, Category = Loc.N("School") });
            Add(new PropInfo { Id = "sickbed", Name = Loc.N("Sickbed"), W = 1, D = 2, Place = PropPlace.Wall, Height = 0.7f, Category = Loc.N("Practice") });
            Add(new PropInfo { Id = "medicine_cabinet", Name = Loc.N("Medicine Cabinet"), Place = PropPlace.Wall, Height = 2.0f, Tall = true, Category = Loc.N("Practice") });
            Add(new PropInfo { Id = "apothecary_bench", Name = Loc.N("Apothecary's Bench"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.0f, Category = Loc.N("Practice") });
            Add(new PropInfo { Id = "folding_screen", Name = Loc.N("Folding Screen"), Height = 1.75f, Category = Loc.N("Practice") });

            // garden / village (outside)
            // (the garden fence and the hedge are not props: they are built with the Fence tool, on the grid lines: LotModel.Fences)
            Add(new PropInfo { Id = "flowerbed", Name = Loc.N("Flower Bed"), Place = PropPlace.Outdoor, Height = 0.4f, Solid = false, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "bush", Name = Loc.N("Bush"), Place = PropPlace.Outdoor, Height = 1.0f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "tree_fruit", Name = Loc.N("Apple Tree"), Place = PropPlace.Outdoor, Height = 3f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "tree_small", Name = Loc.N("Little Tree"), Place = PropPlace.Outdoor, Height = 3f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "veggie_patch", Name = Loc.N("Vegetable Patch"), W = 2, D = 2, Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.3f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "garden_path", Name = Loc.N("Stepping Stones"), Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.02f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "pond", Name = Loc.N("Pond"), W = 2, D = 2, Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.1f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "rose_arch", Name = Loc.N("Rose Arch"), Place = PropPlace.Outdoor, Height = 2.4f, Solid = false, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "beehive", Name = Loc.N("Beehive"), Place = PropPlace.Outdoor, Height = 1.0f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "scarecrow", Name = Loc.N("Scarecrow"), Place = PropPlace.Outdoor, Height = 1.8f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "rock", Name = Loc.N("Boulder"), Place = PropPlace.Outdoor, Height = 0.8f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "lamp_post", Name = Loc.N("Lamp Post"), Place = PropPlace.Outdoor, Height = 2.6f, Light = true, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "well", Name = Loc.N("Well"), Place = PropPlace.Outdoor, Height = 1.0f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "cart", Name = Loc.N("Hand Cart"), W = 2, D = 1, Place = PropPlace.Outdoor, Height = 1.0f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "market_stall", Name = Loc.N("Market Stall"), W = 2, D = 1, Place = PropPlace.Outdoor, Height = 2.4f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "picnic_table", Name = Loc.N("Picnic Table"), W = 2, D = 1, Place = PropPlace.Outdoor, Height = 0.8f, Category = Loc.N("Village") });
            // a garden on the seabed
            Add(new PropInfo { Id = "sea_coral", Name = Loc.N("Coral"), Place = PropPlace.Outdoor, Height = 0.9f, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_table", Name = Loc.N("Table Coral"), Place = PropPlace.Outdoor, Height = 0.6f, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_fan", Name = Loc.N("Sea Fan"), Place = PropPlace.Outdoor, Height = 1.3f, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_tubes", Name = Loc.N("Tube Sponges"), Place = PropPlace.Outdoor, Height = 1.0f, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_anemone", Name = Loc.N("Anemone"), Place = PropPlace.Any, Height = 0.5f, Solid = false, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_grass", Name = Loc.N("Sea Grass"), Place = PropPlace.Outdoor, Height = 0.6f, Solid = false, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_kelp", Name = Loc.N("Kelp"), Place = PropPlace.Outdoor, Height = 4f, Solid = false, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_shell", Name = Loc.N("Giant Scallop"), Place = PropPlace.Any, Height = 0.4f, Sea = true, Category = Loc.N("Sea") });
            Add(new PropInfo { Id = "sea_lantern", Name = Loc.N("Sea Lantern"), Place = PropPlace.Any, Height = 1.5f, Light = true, Solid = false, Sea = true, Category = Loc.N("Sea") });
            // a room on the seabed's own furniture (RoomTypes "sea"; PropMeshes.Sea.cs)
            Add(new PropInfo { Id = "clam_bed", Name = Loc.N("Clam Bed"), W = 2, D = 2, Place = PropPlace.Wall, Height = 0.7f, Sea = true });
            Add(new PropInfo { Id = "pearl_lamp", Name = Loc.N("Pearl Lamp"), Height = 1.5f, Light = true, Solid = false, Sea = true, Category = Loc.N("Lighting") });
            Add(new PropInfo { Id = "coral_shelf", Name = Loc.N("Coral Shelf"), Place = PropPlace.Wall, Height = 2.0f, Tall = true, Sea = true });
            Add(new PropInfo { Id = "clam_chest", Name = Loc.N("Clam Chest"), Holds = 24, Place = PropPlace.Wall, Height = 0.6f, Sea = true });
            Add(new PropInfo { Id = "rock_table", Name = Loc.N("Rock Table"), Height = 0.8f, Sea = true });
            Add(new PropInfo { Id = "sponge_pouf", Name = Loc.N("Barrel Sponge"), Height = 0.45f, Sea = true });
            Add(new PropInfo { Id = "sand_dollar_rug", Name = Loc.N("Sand Dollar Rug"), W = 2, D = 2, Flat = true, Solid = false, Height = 0.02f, Sea = true, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "shell_mirror", Name = Loc.N("Shell Mirror"), Place = PropPlace.Wall, Height = 1.6f, Tall = true, Sea = true });
            Add(new PropInfo { Id = "jelly_lantern", Name = Loc.N("Jellyfish Lantern"), Height = 2.1f, Light = true, Solid = false, Tall = true, Sea = true, Category = Loc.N("Lighting") });
            Add(new PropInfo { Id = "signpost", Name = Loc.N("Signpost"), Place = PropPlace.Outdoor, Height = 1.8f, Solid = false, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "woodpile", Name = Loc.N("Woodpile"), Place = PropPlace.Any, Height = 0.9f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "campfire", Name = Loc.N("Campfire"), Place = PropPlace.Outdoor, Height = 0.4f, Solid = false, Light = true, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "banner_pole", Name = Loc.N("Banner"), Place = PropPlace.Outdoor, Height = 3f, Solid = false, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "statue", Name = Loc.N("Statue"), Place = PropPlace.Outdoor, Height = 2.2f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "haystack", Name = Loc.N("Haystack"), Place = PropPlace.Outdoor, Height = 1.6f, Category = Loc.N("Farm") });

            // village life and the countryside (also dressed around the world by Scripts/World/WorldPlan*.cs)
            Add(new PropInfo { Id = "flower_pot", Name = Loc.N("Flower Pot"), Place = PropPlace.Any, Height = 0.6f, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "planter_box", Name = Loc.N("Planter Box"), Place = PropPlace.Any, Height = 0.6f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "crate_stack", Name = Loc.N("Crate Stack"), Place = PropPlace.Any, Height = 1.5f, Category = Loc.N("Storage") });
            Add(new PropInfo { Id = "barrel_group", Name = Loc.N("Barrel Cluster"), W = 2, D = 1, Place = PropPlace.Any, Height = 1.0f, Category = Loc.N("Storage") });
            Add(new PropInfo { Id = "basket", Name = Loc.N("Apple Basket"), Place = PropPlace.Any, Height = 0.5f, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "pumpkin_pile", Name = Loc.N("Pumpkin Pile"), Place = PropPlace.Any, Height = 0.6f, Category = Loc.N("Farm") });
            Add(new PropInfo { Id = "laundry_line", Name = Loc.N("Washing Line"), W = 3, D = 1, Place = PropPlace.Outdoor, Height = 1.9f, Solid = false, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "wheelbarrow", Name = Loc.N("Wheelbarrow"), Place = PropPlace.Outdoor, Height = 0.7f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "chopping_block", Name = Loc.N("Chopping Block"), Place = PropPlace.Any, Height = 0.6f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "stone_wall", Name = Loc.N("Stone Wall"), Place = PropPlace.Outdoor, Height = 0.9f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "log_bench", Name = Loc.N("Log Bench"), W = 2, D = 1, Place = PropPlace.Outdoor, Height = 0.5f, Category = Loc.N("Garden") });
            Add(new PropInfo { Id = "chicken_coop", Name = Loc.N("Chicken Coop"), W = 2, D = 1, Place = PropPlace.Outdoor, Height = 1.6f, Category = Loc.N("Farm") });
            Add(new PropInfo { Id = "wheat_stook", Name = Loc.N("Wheat Sheaves"), Place = PropPlace.Outdoor, Height = 1.1f, Category = Loc.N("Farm") });
            Add(new PropInfo { Id = "camp_tent", Name = Loc.N("Camping Tent"), W = 2, D = 2, Place = PropPlace.Outdoor, Height = 1.6f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "tent", Name = Loc.N("Market Tent"), W = 2, D = 2, Place = PropPlace.Outdoor, Height = 2.6f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "notice_board", Name = Loc.N("Notice Board"), W = 2, D = 1, Place = PropPlace.Outdoor, Height = 2.1f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "shrine", Name = Loc.N("Wayside Shrine"), Place = PropPlace.Outdoor, Height = 1.8f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "milestone", Name = Loc.N("Milestone"), Place = PropPlace.Outdoor, Height = 0.7f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "rowboat", Name = Loc.N("Rowboat"), D = 2, Place = PropPlace.Outdoor, Height = 0.6f, Category = Loc.N("Village") });
            Add(new PropInfo { Id = "fishing_gear", Name = Loc.N("Fishing Gear"), Place = PropPlace.Any, Height = 0.5f, Solid = false, Category = Loc.N("Decor") });
            // the dwarves' furniture (Building/PropMeshes.Dwarf.cs), low as they are
            Add(new PropInfo { Id = "dwarf_bed", Name = Loc.N("Dwarven Bed"), W = 2, D = 2, Place = PropPlace.Wall, Height = 0.65f, Rock = true });
            Add(new PropInfo { Id = "dwarf_cot", Name = Loc.N("Miner's Cot"), W = 1, D = 2, Place = PropPlace.Wall, Height = 0.65f, Rock = true });
            Add(new PropInfo { Id = "dwarf_table", Name = Loc.N("Dwarven Table"), W = 2, D = 1, Height = 0.68f, Rock = true });
            Add(new PropInfo { Id = "dwarf_chair", Name = Loc.N("Rune Chair"), Height = 0.5f, Rock = true });
            Add(new PropInfo { Id = "dwarf_stool", Name = Loc.N("Dwarven Stool"), Height = 0.42f, Rock = true });
            Add(new PropInfo { Id = "dwarf_bench", Name = Loc.N("Dwarven Bench"), W = 2, D = 1, Height = 0.4f, Rock = true });
            Add(new PropInfo { Id = "dwarf_chest", Name = Loc.N("Strongbox"), Holds = 24, Place = PropPlace.Wall, Height = 0.75f, Rock = true });
            Add(new PropInfo { Id = "dwarf_shelf", Name = Loc.N("Book Niche"), Place = PropPlace.Wall, Height = 2.0f, Tall = true, Rock = true });
            Add(new PropInfo { Id = "dwarf_hearth", Name = Loc.N("Great Hearth"), W = 2, D = 1, Place = PropPlace.Wall, Height = 2.1f, Light = true, Tall = true, Rock = true });
            Add(new PropInfo { Id = "dwarf_stove", Name = Loc.N("Dwarven Stove"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.0f, Light = true, Tall = true, Rock = true, Category = Loc.N("Kitchen") });
            Add(new PropInfo { Id = "dwarf_larder", Name = Loc.N("Larder Niche"), Place = PropPlace.Wall, Height = 2.0f, Tall = true, Rock = true, Category = Loc.N("Kitchen") });
            Add(new PropInfo { Id = "dwarf_hams", Name = Loc.N("Hanging Hams"), Place = PropPlace.Wall, Height = 0.5f, Solid = false, Tall = true, Rock = true, Category = Loc.N("Kitchen") });
            Add(new PropInfo { Id = "dwarf_counter", Name = Loc.N("Stone Counter"), W = 2, D = 1, Height = 0.95f, Rock = true, Category = Loc.N("Kitchen") });
            Add(new PropInfo { Id = "dwarf_kegs", Name = Loc.N("Great Kegs"), W = 2, D = 1, Place = PropPlace.Wall, Height = 2.0f, Tall = true, Rock = true, Category = Loc.N("Storage") });
            Add(new PropInfo { Id = "ore_cart", Name = Loc.N("Ore Cart"), Height = 1.0f, Rock = true, Category = Loc.N("Storage") });
            Add(new PropInfo { Id = "dwarf_forge", Name = Loc.N("Dwarven Forge"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.6f, Light = true, Tall = true, Rock = true, Category = Loc.N("Work") });
            Add(new PropInfo { Id = "dwarf_anvil", Name = Loc.N("Dwarven Anvil"), Height = 0.9f, Rock = true, Category = Loc.N("Work") });
            Add(new PropInfo { Id = "dwarf_ingots", Name = Loc.N("Ingot Niche"), Place = PropPlace.Wall, Height = 2.0f, Tall = true, Rock = true, Category = Loc.N("Work") });
            Add(new PropInfo { Id = "dwarf_rack", Name = Loc.N("Axes & Shield"), Place = PropPlace.Wall, Height = 1.9f, Solid = false, Tall = true, Rock = true, Category = Loc.N("Work") });
            Add(new PropInfo { Id = "crystal_lamp", Name = Loc.N("Crystal Lamp"), Height = 1.4f, Solid = false, Light = true, Rock = true, Category = Loc.N("Lighting") });
            Add(new PropInfo { Id = "dwarf_rug", Name = Loc.N("Woven Rug"), W = 2, D = 2, Flat = true, Solid = false, Height = 0.02f, Rock = true, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "dwarf_banner", Name = Loc.N("Clan Banner"), Place = PropPlace.Wall, Height = 0.4f, Solid = false, Tall = true, Rock = true, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "mushroom_tub", Name = Loc.N("Mushroom Tub"), Height = 0.7f, Rock = true, Category = Loc.N("Decor") });
            Add(new PropInfo { Id = "gold_heap", Name = Loc.N("Heap of Gold"), Height = 0.6f, Rock = true, Category = Loc.N("Decor") });
            // to show off what one found (Building/PropMeshes.Show.cs, Scripts/Storage/): the one furniture one pays for
            const string show = "Showpieces"; _ = Loc.N("Showpieces");
            Add(new PropInfo { Id = "show_board", Name = Loc.N("Trophy Board"), Place = PropPlace.Wall, Height = 1.9f, Solid = false, Tall = true, Shows = 1, Cost = 120, Category = show });
            Add(new PropInfo { Id = "show_plinth", Name = Loc.N("Show Plinth"), Place = PropPlace.Any, Height = 1.0f, Shows = 1, Cost = 250, Anywhere = true, Category = show });
            Add(new PropInfo { Id = "show_shelf", Name = Loc.N("Show Shelf"), W = 2, D = 1, Place = PropPlace.Wall, Height = 1.9f, Solid = false, Tall = true, Shows = 3, Cost = 300, Category = show });
            Add(new PropInfo { Id = "show_case", Name = Loc.N("Glass Case"), Place = PropPlace.Any, Height = 1.75f, Light = true, Shows = 1, Cost = 900, Anywhere = true, Category = show });
            Add(new PropInfo { Id = "show_cabinet", Name = Loc.N("Treasure Cabinet"), W = 2, D = 1, Place = PropPlace.Wall, Height = 2.1f, Tall = true, Shows = 6, Cost = 2500, Category = show });
            // the pig pens (Scripts/World/WorldPlan.Places.cs)
            Add(new PropInfo { Id = "pig_sty", Name = Loc.N("Pig Sty"), W = 2, D = 2, Place = PropPlace.Outdoor, Height = 1.5f, Category = Loc.N("Farm") });
            Add(new PropInfo { Id = "feed_trough", Name = Loc.N("Feeding Trough"), Place = PropPlace.Outdoor, Height = 0.4f, Category = Loc.N("Farm") });
            Add(new PropInfo { Id = "mud_wallow", Name = Loc.N("Mud Wallow"), W = 2, D = 2, Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.05f, Category = Loc.N("Farm") });
        }
    }
}
