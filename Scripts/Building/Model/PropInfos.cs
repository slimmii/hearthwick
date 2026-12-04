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
        public string Category { get; init; } = "Furniture";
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
        /// <summary>Tall: kept away from windows by the furnisher.</summary>
        public bool Tall { get; init; }
    }

    public static class PropInfos
    {
        public static readonly Registry<PropInfo> All = new();
        public static PropInfo Get(string id) => All.Get(id);
        public static void Add(PropInfo p) => All.Add(p);

        static PropInfos()
        {
            // bedroom / living
            Add(new PropInfo { Id = "bed", Name = "Bed", W = 1, D = 2, Place = PropPlace.Wall, Height = 0.6f });
            Add(new PropInfo { Id = "bed_double", Name = "Double Bed", W = 2, D = 2, Place = PropPlace.Wall, Height = 0.6f });
            Add(new PropInfo { Id = "chest", Name = "Chest", Place = PropPlace.Wall, Height = 0.6f });
            Add(new PropInfo { Id = "wardrobe", Name = "Wardrobe", Place = PropPlace.Wall, Height = 2.0f, Tall = true });
            Add(new PropInfo { Id = "bookshelf", Name = "Bookshelf", Place = PropPlace.Wall, Height = 2.0f, Tall = true });
            Add(new PropInfo { Id = "desk", Name = "Writing Desk", Place = PropPlace.Wall, Height = 0.8f });
            Add(new PropInfo { Id = "fireplace", Name = "Fireplace", W = 2, D = 1, Place = PropPlace.Wall, Height = 1.6f, Light = true, Tall = true });
            Add(new PropInfo { Id = "spinning_wheel", Name = "Spinning Wheel", Height = 1.0f, Category = "Decor" });
            Add(new PropInfo { Id = "potted_plant", Name = "Potted Plant", Height = 1.0f, Category = "Decor", Place = PropPlace.Any });
            Add(new PropInfo { Id = "lantern_stand", Name = "Standing Lantern", Height = 1.6f, Category = "Lighting", Light = true, Place = PropPlace.Any });
            Add(new PropInfo { Id = "rug", Name = "Rug", W = 2, D = 2, Flat = true, Solid = false, Height = 0.02f, Category = "Decor" });
            Add(new PropInfo { Id = "rug_small", Name = "Small Rug", W = 1, D = 1, Flat = true, Solid = false, Height = 0.02f, Category = "Decor" });
            Add(new PropInfo { Id = "washtub", Name = "Wash Tub", Height = 0.6f, Category = "Decor" });
            Add(new PropInfo { Id = "stairs", Name = "Stairs", W = 1, D = 3, Height = 0.2f, Stairs = true, Solid = false, Category = "Structure" });
            Add(new PropInfo { Id = "ladder", Name = "Ladder", Height = 0.2f, Stairs = true, Ladder = true, Solid = false, Category = "Structure" });

            // tables and seats
            Add(new PropInfo { Id = "table", Name = "Table", W = 2, D = 1, Height = 0.8f });
            Add(new PropInfo { Id = "table_round", Name = "Round Table", Height = 0.8f });
            Add(new PropInfo { Id = "chair", Name = "Chair", Height = 0.5f });
            Add(new PropInfo { Id = "stool", Name = "Stool", Height = 0.5f, Place = PropPlace.Any });
            Add(new PropInfo { Id = "bench", Name = "Bench", W = 2, D = 1, Height = 0.5f, Place = PropPlace.Any });

            // kitchen / bakery / tavern / shop
            Add(new PropInfo { Id = "stove", Name = "Stove", Place = PropPlace.Wall, Height = 1.2f, Light = true, Category = "Kitchen" });
            Add(new PropInfo { Id = "bread_oven", Name = "Bread Oven", W = 2, D = 1, Place = PropPlace.Wall, Height = 1.8f, Light = true, Category = "Kitchen", Tall = true });
            Add(new PropInfo { Id = "cupboard", Name = "Cupboard", Place = PropPlace.Wall, Height = 1.9f, Category = "Kitchen", Tall = true });
            Add(new PropInfo { Id = "counter", Name = "Counter", W = 2, D = 1, Height = 1.0f, Category = "Kitchen" });
            Add(new PropInfo { Id = "shelf_goods", Name = "Goods Shelf", Place = PropPlace.Wall, Height = 1.9f, Category = "Kitchen", Tall = true });
            Add(new PropInfo { Id = "cauldron", Name = "Cauldron", Height = 0.8f, Category = "Kitchen", Place = PropPlace.Any });
            Add(new PropInfo { Id = "barrel", Name = "Barrel", Height = 1.0f, Category = "Storage", Place = PropPlace.Any });
            Add(new PropInfo { Id = "crate", Name = "Crate", Height = 0.8f, Category = "Storage", Place = PropPlace.Any });
            Add(new PropInfo { Id = "sacks", Name = "Grain Sacks", Height = 0.7f, Category = "Storage", Place = PropPlace.Any });

            // work
            Add(new PropInfo { Id = "anvil", Name = "Anvil", Height = 0.8f, Category = "Work", Place = PropPlace.Any });
            Add(new PropInfo { Id = "forge", Name = "Forge", W = 2, D = 1, Place = PropPlace.Wall, Height = 1.6f, Light = true, Category = "Work", Tall = true });
            Add(new PropInfo { Id = "workbench", Name = "Workbench", W = 2, D = 1, Place = PropPlace.Wall, Height = 1.0f, Category = "Work" });
            Add(new PropInfo { Id = "weapon_rack", Name = "Weapon Rack", Place = PropPlace.Wall, Height = 1.8f, Category = "Work", Tall = true });
            Add(new PropInfo { Id = "hay_bale", Name = "Hay Bale", Height = 0.8f, Category = "Farm", Place = PropPlace.Any });
            Add(new PropInfo { Id = "trough", Name = "Water Trough", W = 2, D = 1, Height = 0.6f, Category = "Farm", Place = PropPlace.Any });

            // garden / village (outside)
            // (the garden fence and the hedge are not props: they are built with the Fence tool, on the grid lines: LotModel.Fences)
            Add(new PropInfo { Id = "flowerbed", Name = "Flower Bed", Place = PropPlace.Outdoor, Height = 0.4f, Solid = false, Category = "Garden" });
            Add(new PropInfo { Id = "bush", Name = "Bush", Place = PropPlace.Outdoor, Height = 1.0f, Category = "Garden" });
            Add(new PropInfo { Id = "tree_fruit", Name = "Apple Tree", Place = PropPlace.Outdoor, Height = 3f, Category = "Garden" });
            Add(new PropInfo { Id = "tree_small", Name = "Little Tree", Place = PropPlace.Outdoor, Height = 3f, Category = "Garden" });
            Add(new PropInfo { Id = "veggie_patch", Name = "Vegetable Patch", W = 2, D = 2, Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.3f, Category = "Garden" });
            Add(new PropInfo { Id = "garden_path", Name = "Stepping Stones", Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.02f, Category = "Garden" });
            Add(new PropInfo { Id = "pond", Name = "Pond", W = 2, D = 2, Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.1f, Category = "Garden" });
            Add(new PropInfo { Id = "rose_arch", Name = "Rose Arch", Place = PropPlace.Outdoor, Height = 2.4f, Solid = false, Category = "Garden" });
            Add(new PropInfo { Id = "beehive", Name = "Beehive", Place = PropPlace.Outdoor, Height = 1.0f, Category = "Garden" });
            Add(new PropInfo { Id = "scarecrow", Name = "Scarecrow", Place = PropPlace.Outdoor, Height = 1.8f, Category = "Garden" });
            Add(new PropInfo { Id = "rock", Name = "Boulder", Place = PropPlace.Outdoor, Height = 0.8f, Category = "Garden" });
            Add(new PropInfo { Id = "lamp_post", Name = "Lamp Post", Place = PropPlace.Outdoor, Height = 2.6f, Light = true, Category = "Village" });
            Add(new PropInfo { Id = "well", Name = "Well", Place = PropPlace.Outdoor, Height = 1.0f, Category = "Village" });
            Add(new PropInfo { Id = "cart", Name = "Hand Cart", W = 2, D = 1, Place = PropPlace.Outdoor, Height = 1.0f, Category = "Village" });
            Add(new PropInfo { Id = "market_stall", Name = "Market Stall", W = 2, D = 1, Place = PropPlace.Outdoor, Height = 2.4f, Category = "Village" });
            Add(new PropInfo { Id = "picnic_table", Name = "Picnic Table", W = 2, D = 1, Place = PropPlace.Outdoor, Height = 0.8f, Category = "Village" });
            Add(new PropInfo { Id = "signpost", Name = "Signpost", Place = PropPlace.Outdoor, Height = 1.8f, Solid = false, Category = "Village" });
            Add(new PropInfo { Id = "woodpile", Name = "Woodpile", Place = PropPlace.Any, Height = 0.9f, Category = "Village" });
            Add(new PropInfo { Id = "campfire", Name = "Campfire", Place = PropPlace.Outdoor, Height = 0.4f, Solid = false, Light = true, Category = "Village" });
            Add(new PropInfo { Id = "banner_pole", Name = "Banner", Place = PropPlace.Outdoor, Height = 3f, Solid = false, Category = "Village" });
            Add(new PropInfo { Id = "statue", Name = "Statue", Place = PropPlace.Outdoor, Height = 2.2f, Category = "Village" });
            Add(new PropInfo { Id = "haystack", Name = "Haystack", Place = PropPlace.Outdoor, Height = 1.6f, Category = "Farm" });

            // village life and the countryside (also dressed around the world by Scripts/World/WorldPlan*.cs)
            Add(new PropInfo { Id = "flower_pot", Name = "Flower Pot", Place = PropPlace.Any, Height = 0.6f, Category = "Decor" });
            Add(new PropInfo { Id = "planter_box", Name = "Planter Box", Place = PropPlace.Any, Height = 0.6f, Category = "Garden" });
            Add(new PropInfo { Id = "crate_stack", Name = "Crate Stack", Place = PropPlace.Any, Height = 1.5f, Category = "Storage" });
            Add(new PropInfo { Id = "barrel_group", Name = "Barrel Cluster", W = 2, D = 1, Place = PropPlace.Any, Height = 1.0f, Category = "Storage" });
            Add(new PropInfo { Id = "basket", Name = "Apple Basket", Place = PropPlace.Any, Height = 0.5f, Category = "Decor" });
            Add(new PropInfo { Id = "pumpkin_pile", Name = "Pumpkin Pile", Place = PropPlace.Any, Height = 0.6f, Category = "Farm" });
            Add(new PropInfo { Id = "laundry_line", Name = "Washing Line", W = 3, D = 1, Place = PropPlace.Outdoor, Height = 1.9f, Solid = false, Category = "Garden" });
            Add(new PropInfo { Id = "wheelbarrow", Name = "Wheelbarrow", Place = PropPlace.Outdoor, Height = 0.7f, Category = "Garden" });
            Add(new PropInfo { Id = "chopping_block", Name = "Chopping Block", Place = PropPlace.Any, Height = 0.6f, Category = "Village" });
            Add(new PropInfo { Id = "stone_wall", Name = "Stone Wall", Place = PropPlace.Outdoor, Height = 0.9f, Category = "Garden" });
            Add(new PropInfo { Id = "log_bench", Name = "Log Bench", W = 2, D = 1, Place = PropPlace.Outdoor, Height = 0.5f, Category = "Garden" });
            Add(new PropInfo { Id = "chicken_coop", Name = "Chicken Coop", W = 2, D = 1, Place = PropPlace.Outdoor, Height = 1.6f, Category = "Farm" });
            Add(new PropInfo { Id = "wheat_stook", Name = "Wheat Sheaves", Place = PropPlace.Outdoor, Height = 1.1f, Category = "Farm" });
            Add(new PropInfo { Id = "camp_tent", Name = "Camping Tent", W = 2, D = 2, Place = PropPlace.Outdoor, Height = 1.6f, Category = "Village" });
            Add(new PropInfo { Id = "tent", Name = "Market Tent", W = 2, D = 2, Place = PropPlace.Outdoor, Height = 2.6f, Category = "Village" });
            Add(new PropInfo { Id = "notice_board", Name = "Notice Board", W = 2, D = 1, Place = PropPlace.Outdoor, Height = 2.1f, Category = "Village" });
            Add(new PropInfo { Id = "shrine", Name = "Wayside Shrine", Place = PropPlace.Outdoor, Height = 1.8f, Category = "Village" });
            Add(new PropInfo { Id = "milestone", Name = "Milestone", Place = PropPlace.Outdoor, Height = 0.7f, Category = "Village" });
            Add(new PropInfo { Id = "rowboat", Name = "Rowboat", D = 2, Place = PropPlace.Outdoor, Height = 0.6f, Category = "Village" });
            Add(new PropInfo { Id = "fishing_gear", Name = "Fishing Gear", Place = PropPlace.Any, Height = 0.5f, Solid = false, Category = "Decor" });
            // the pig pens (Scripts/World/WorldPlan.Places.cs)
            Add(new PropInfo { Id = "pig_sty", Name = "Pig Sty", W = 2, D = 2, Place = PropPlace.Outdoor, Height = 1.5f, Category = "Farm" });
            Add(new PropInfo { Id = "feed_trough", Name = "Feeding Trough", Place = PropPlace.Outdoor, Height = 0.4f, Category = "Farm" });
            Add(new PropInfo { Id = "mud_wallow", Name = "Mud Wallow", W = 2, D = 2, Place = PropPlace.Outdoor, Flat = true, Solid = false, Height = 0.05f, Category = "Farm" });
        }
    }
}
