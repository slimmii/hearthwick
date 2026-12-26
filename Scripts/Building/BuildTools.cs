// What build mode is made of: the groups down its left side (Houses, Rooms, Furniture...), the tools in them and the shelves
// the furniture stands on. The panel, the keys and the MCP are made from these lists, so a new tool is a class of its own
// (Tools/BuildTool.cs) and one Add here, a new kind of furniture is a shelf here and a Category on the props; furniture of
// a category nobody made a shelf for gets one by itself, among the furniture.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Building.Model;
using Hearthwick.Core;

namespace Hearthwick.Building
{
    /// <summary>A button down the left side of build mode, and the page it opens (its tools are the page's tabs).</summary>
    public sealed class BuildGroup : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        public string Icon { get; init; }
        /// <summary>At the bottom of the rail, apart from the others.</summary>
        public bool Apart { get; init; }
        /// <summary>Its number key goes by its place; the hand and what stands apart have none.</summary>
        public bool Numbered => !Apart && Id != BuildTools.Hand;
    }

    /// <summary>A shelf of props: a PropInfo.Category, with its icon and the group whose page it is on.</summary>
    public sealed class PropShelf : IHasId
    {
        /// <summary>The props' Category.</summary>
        public string Id { get; init; }
        public string Name => Id;
        public string Icon { get; init; } = "chair";
        public string Group { get; init; } = BuildTools.Furniture;
    }

    public static class BuildTools
    {
        public const string Hand = "hand", Houses = "houses", Rooms = "rooms", Furniture = "furniture", Paint = "paint", Garden = "garden", People = "people", Remove = "remove";

        public static readonly Registry<BuildGroup> Groups = new();
        public static readonly Registry<PropShelf> Shelves = new();
        /// <summary>Makes every tool, for a build controller (each has its own: a tool holds what is picked with it).</summary>
        static readonly List<Func<BuildController, BuildTool>> makers = new();

        public static void Add(Func<BuildController, BuildTool> make) => makers.Add(make);
        public static List<BuildTool> Make(BuildController c) => makers.Select(m => m(c)).ToList();

        /// <summary>The shelf a prop stands on.</summary>
        public static PropShelf ShelfOf(PropInfo p) => Shelves.Get(p.Category) ?? Shelves.Add(new PropShelf { Id = p.Category });

        static BuildTools()
        {
            Groups.Add(new BuildGroup { Id = Hand, Name = Loc.N("Hand"), Icon = "select" });
            Groups.Add(new BuildGroup { Id = Houses, Name = Loc.N("Houses"), Icon = "house" });
            Groups.Add(new BuildGroup { Id = Rooms, Name = Loc.N("Rooms"), Icon = "room" });
            Groups.Add(new BuildGroup { Id = Furniture, Name = Loc.N("Furniture"), Icon = "chair" });
            Groups.Add(new BuildGroup { Id = Paint, Name = Loc.N("Paint"), Icon = "roller" });
            Groups.Add(new BuildGroup { Id = Garden, Name = Loc.N("Garden"), Icon = "tree" });
            Groups.Add(new BuildGroup { Id = People, Name = Loc.N("Residents"), Icon = "people" });
            Groups.Add(new BuildGroup { Id = Remove, Name = Loc.N("Remove"), Icon = "trash", Apart = true });

            Shelves.Add(new PropShelf { Id = "Furniture", Icon = "chair" });
            Shelves.Add(new PropShelf { Id = "Decor", Icon = "plant" });
            Shelves.Add(new PropShelf { Id = "Lighting", Icon = "lamp" });
            Shelves.Add(new PropShelf { Id = "Kitchen", Icon = "pot" });
            Shelves.Add(new PropShelf { Id = "Storage", Icon = "chest" });
            Shelves.Add(new PropShelf { Id = "Showpieces", Icon = "trophy" });
            Shelves.Add(new PropShelf { Id = "Work", Icon = "tools" });
            Shelves.Add(new PropShelf { Id = "School", Icon = "globe" });
            Shelves.Add(new PropShelf { Id = "Practice", Icon = "bed" });
            Shelves.Add(new PropShelf { Id = "Structure", Icon = "stairs", Group = Rooms });
            Shelves.Add(new PropShelf { Id = "Garden", Icon = "tree", Group = Garden });
            Shelves.Add(new PropShelf { Id = "Village", Icon = "house", Group = Garden });
            Shelves.Add(new PropShelf { Id = "Farm", Icon = "paw", Group = Garden });
            Shelves.Add(new PropShelf { Id = "Sea", Icon = "shell", Group = Garden });

            // (in the order of their tabs)
            Add(c => new HandTool(c));
            Add(c => new HousesTool(c));
            Add(c => new RoomTool(c));
            Add(c => new OpeningTool(c, "door"));
            Add(c => new OpeningTool(c, "window"));
            Add(c => new PropTool(c, "Ladder", Rooms, "ladder"));
            Add(c => new EraseTool(c));
            Add(c => new PropTool(c, "Prop", Furniture, "table"));
            Add(c => new FurnishTool(c));
            Add(c => new WallPaintTool(c));
            Add(c => new InsidePaintTool(c));
            Add(c => new FloorPaintTool(c));
            Add(c => new RoofTool(c));
            Add(c => new PropTool(c, "Outdoor", Garden, "flowerbed"));
            Add(c => new FenceTool(c));
            Add(c => new GateTool(c));
            Add(c => new ResidentsTool(c));
            Add(c => new RemoveTool(c));
        }
    }
}
