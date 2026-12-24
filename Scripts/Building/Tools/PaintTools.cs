// The Paint page's tools: a room's outside walls, its inside walls, its floor, and the building's roof. The room pointed at
// is shown painted before the click (BuildController.TryOn), and keeps showing what is picked on the page after.
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Building
{
    /// <summary>What the three brushes have in common: a room under the pointer, tried on, then painted.</summary>
    public abstract class PaintTool : BuildTool
    {
        /// <summary>The room last pointed at (0: none).</summary>
        int room;

        protected PaintTool(BuildController c) : base(c) { Group = BuildTools.Paint; }

        /// <summary>Gives the room what the brush is set to; TryPaint says whether that changed anything.</summary>
        protected abstract void Dip(Room r);
        /// <summary>What is on the brush, for telling one look from another.</summary>
        protected abstract string Brush { get; }

        public bool TryPaint(LotModel m, int id)
        {
            if (!m.Rooms.TryGetValue(id, out var r)) return false;
            var was = (r.WallStyle, r.WallColor, r.InteriorStyle, r.InteriorColor, r.FloorStyle, r.FloorColor);
            Dip(r);
            return was != (r.WallStyle, r.WallColor, r.InteriorStyle, r.InteriorColor, r.FloorStyle, r.FloorColor);
        }

        void Show(int id)
        {
            if (id != 0) C.ShowRoomOutline(id);
            C.TryOn(id, Id + "|" + Brush, TryPaint);
        }

        public override void Hover(Spot s) => Show(room = M.RoomAt(Level, s.X, s.Z));

        public override void Away(bool ui)
        {
            // the room last pointed at keeps showing the paint while it is picked in the panel, and follows the picks
            if (ui && M.Rooms.ContainsKey(room) && M.LevelOf(room) == Level) Show(room);
            else C.TryOn(0, null, null);
        }

        public override void Dropped() { base.Dropped(); room = 0; }

        public override void Press(Spot s)
        {
            int id = M.RoomAt(Level, s.X, s.Z);
            // (it looks like that already: no undo step for nothing)
            if (id != 0) C.Apply(m => TryPaint(m, id));
        }

        /// <summary>All of the building at once.</summary>
        void Everywhere() => C.Apply(m => { bool any = false; foreach (int id in m.Rooms.Keys.ToList()) any |= TryPaint(m, id); return any; });

        protected void Rest(ModePage p)
        {
            p.Button("house", Loc.T("Paint the whole building"), Everywhere, Loc.T("Every room gets this at once"));
            p.Note(Loc.T("Point at a room to see how it would look; a click paints it. The room pointed at last keeps showing what you pick here."));
        }

        /// <summary>Its look on a wall or a floor, as the room pointed at.</summary>
        public override string Title => M.Rooms.TryGetValue(room, out var r) ? Loc.T(RoomTypes.GetOrDefault(r.Type).Name) : null;
        public override IEnumerable<PlayerAction> Actions() { yield return Click(Loc.T("Paint this room")); }
    }

    public sealed class WallPaintTool : PaintTool
    {
        public WallPaintTool(BuildController c) : base(c)
        {
            Id = "PaintWall"; Name = Loc.N("Outside walls"); Tab = Loc.N("Outside"); Icon = "bricks";
            Hint = Loc.N("Pick a look and a colour, then click a room: its outside walls get them.");
        }

        public override void Suit()
        {
            if (Styles.Offered(C.WallStyle, Lot.Sea, rock: Lot.Rock) && (C.WallStyle != Styles.SnowWall || Lot.Snowy)) return;
            C.WallStyle = Lot.Sea ? Styles.SeaStone : Lot.Rock ? Styles.Hewn : "timber";
            C.WallColor = Lot.Sea ? 12 : Lot.Rock ? 17 : 0;
        }

        protected override string Brush => $"{C.WallStyle}|{C.WallColor}";
        // (snow blocks only in the snow: the brush may still hold them from a lot up north)
        protected override void Dip(Room r) { if (C.WallStyle != Styles.SnowWall || Lot?.Snowy == true) (r.WallStyle, r.WallColor) = (C.WallStyle, C.WallColor); }

        public override void Page(ModePage p)
        {
            var grid = p.Cards(3);
            var walls = Styles.Walls.Where(w => Styles.Offered(w.Id, Lot.Sea, rock: Lot.Rock)).Select(w => (w.Id, w.Name)).ToList();
            // (snow blocks in the snow only: a round room of them on its own is an igloo)
            if (Lot.Snowy) walls.Add((Styles.SnowWall, Styles.SnowWallName));
            foreach (var (id, name) in walls) grid.Card(Loc.T(name), BuildPictures.Wall(id, C.WallColor, Lot), id == C.WallStyle, () => C.WallStyle = id);
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.WallPaint, C.WallColor, i => C.WallColor = i);
            Rest(p);
        }
    }

    public sealed class InsidePaintTool : PaintTool
    {
        public InsidePaintTool(BuildController c) : base(c)
        {
            Id = "PaintInterior"; Name = Loc.N("Inside walls"); Tab = Loc.N("Inside"); Icon = "paper";
            Hint = Loc.N("Pick a finish and a colour, then click a room. A wall between two rooms gets each room's own on its side.");
        }

        public override void Suit() { if (!Styles.Offered(C.InteriorStyle, Lot.Sea, Styles.SeaInteriors, Lot.Rock, Styles.RockInteriors)) C.InteriorStyle = Lot.Sea ? Styles.Nacre : Lot.Rock ? Styles.Dressed : Styles.PlainInside; }

        protected override string Brush => $"{C.InteriorStyle}|{C.InteriorColor}";
        protected override void Dip(Room r)
        {
            r.InteriorStyle = C.InteriorStyle;
            r.InteriorColor = C.InteriorColor >= 0 ? C.InteriorColor : RoomTypes.GetOrDefault(r.Type).InteriorColor;
        }

        public override void Page(ModePage p)
        {
            var grid = p.Cards(3);
            foreach (var w in Styles.Interiors.Where(w => Styles.Offered(w.Id, Lot.Sea, Styles.SeaInteriors, Lot.Rock, Styles.RockInteriors)))
                grid.Card(Loc.T(w.Name), BuildPictures.Inside(w.Id, C.InteriorColor), w.Id == C.InteriorStyle, () => C.InteriorStyle = w.Id);
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.WallPaint, C.InteriorColor, i => C.InteriorColor = i, own: Loc.T("The colour the room's type comes with"));
            Rest(p);
        }
    }

    public sealed class FloorPaintTool : PaintTool
    {
        public FloorPaintTool(BuildController c) : base(c)
        {
            Id = "PaintFloor"; Name = Loc.N("Floors"); Tab = Name; Icon = "floor";
            Hint = Loc.N("Pick a floor and a colour, then click a room.");
        }

        public override void Suit()
        {
            if (Styles.Offered(C.FloorStyle, Lot.Sea, Styles.SeaFloors, Lot.Rock, Styles.RockFloors)) return;
            C.FloorStyle = Lot.Sea ? Styles.ShellSand : Lot.Rock ? Styles.Slabs : "boards";
            C.FloorColor = Lot.Sea ? 16 : Lot.Rock ? 17 : 10;
        }

        protected override string Brush => $"{C.FloorStyle}|{C.FloorColor}";
        protected override void Dip(Room r) => (r.FloorStyle, r.FloorColor) = (C.FloorStyle, C.FloorColor);

        public override void Page(ModePage p)
        {
            var grid = p.Cards(3);
            foreach (var f in Styles.Floors.Where(f => Styles.Offered(f.Id, Lot.Sea, Styles.SeaFloors, Lot.Rock, Styles.RockFloors)))
                grid.Card(Loc.T(f.Name), BuildPictures.Floor(f.Id, C.FloorColor), f.Id == C.FloorStyle, () => C.FloorStyle = f.Id);
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.WallPaint, C.FloorColor, i => C.FloorColor = i);
            Rest(p);
        }
    }

    /// <summary>The building's roof: one for the whole of it, so what is picked is built at once.</summary>
    public sealed class RoofTool : BuildTool
    {
        public override bool Offered(LotNode lot) => !lot.Rock;

        public RoofTool(BuildController c) : base(c)
        {
            Id = "Roof"; Name = Loc.N("Roof"); Tab = Name; Icon = "roof"; Group = BuildTools.Paint;
            Hint = Loc.N("The roof's shape, material and colour. What you pick is there at once.");
        }

        public override bool? Roof => true;

        public override void Page(ModePage p)
        {
            p.Section(Loc.T("Shape"));
            var shapes = p.Cards(3);
            foreach (var (id, name) in Styles.RoofShapes)
                shapes.Card(Loc.T(name), BuildPictures.Roof(id, M.RoofMaterial, M.RoofColor, Lot), M.RoofShape == id, () => C.Apply(m => { m.RoofShape = id; return true; }));
            p.Section(Loc.T("Material"));
            var stuff = p.Cards(3);
            foreach (var (id, name) in Styles.RoofMaterials.Where(s => Styles.Offered(s.Id, Lot.Sea)))
                stuff.Card(Loc.T(name), BuildPictures.Roof(M.RoofShape, id, M.RoofColor, Lot, close: true), M.RoofMaterial == id, () => C.Apply(m => { m.RoofMaterial = id; return true; }));
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.RoofPaint, M.RoofColor, i => C.Apply(m => { m.RoofColor = i; return true; }));
            if (Lot.Snowy) p.Note(Loc.T("Here in the north the roofs lie under snow."));
        }
    }
}
