// The Rooms page's tools: drawing a room (square or round), doors and windows, erasing. (Stairs and ladders are props: the
// PropTool with the Structure shelf.)
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;
using static Hearthwick.Building.BuildTints;

namespace Hearthwick.Building
{
    /// <summary>Drag out a room of the type picked; its walls, a door and windows come by themselves.</summary>
    public sealed class RoomTool : BuildTool
    {
        public RoomTool(BuildController c) : base(c)
        {
            Id = "Room"; Name = Loc.N("Draw a room"); Tab = Loc.N("Room"); Icon = "room"; Group = BuildTools.Rooms;
            Hint = Loc.N("Pick what kind of room, then drag it out on the grid. Walls, a door and windows come by themselves.");
        }

        public override void Suit()
        {
            if (RoomTypes.All.Get(C.RoomType) is not { } t || t.Sea != Lot.Sea || t.Rock != Lot.Rock) C.RoomType = Lot.Sea ? SeaStyle.Room : Lot.Rock ? RockStyle.Room : "living";
            if (Lot.Rock) C.RoundRoom = false;   // (no towers in the rock)
        }

        /// <summary>Upstairs, over a tower: the square of its next floor, exactly on top. Whatever shape is picked, a room
        /// begun there takes the tower's shape (a click is enough).</summary>
        Rect? TowerBelow((int X, int Z) tile)
        {
            if (Level > 0)
                foreach (var rd in M.Rounds)
                    if (rd.Level == Level - 1 && rd.Covers(tile.X, tile.Z)) return rd.Square;
            return null;
        }

        bool RoundAt((int X, int Z) from) => C.RoundRoom || TowerBelow(from) != null;

        /// <summary>The square a round room is dragged out as: from the tile the drag began on toward the pointer, as wide as
        /// the shorter reach, an even number of tiles. Null when it would leave the lot.</summary>
        Rect? RoundDrag((int X, int Z) from, (int X, int Z) to)
        {
            if (TowerBelow(from) is Rect on) return on;
            int side = Math.Max(2, (Math.Min(Math.Abs(to.X - from.X), Math.Abs(to.Z - from.Z)) + 1) / 2 * 2);
            int x0 = to.X >= from.X ? from.X : from.X - side + 1, z0 = to.Z >= from.Z ? from.Z : from.Z - side + 1;
            if (x0 < 0 || z0 < 0 || x0 + side > M.W || z0 + side > M.D) return null;
            return new Rect(x0, z0, side, side);
        }

        public override void Hover(Spot s)
        {
            var a = Drag?.At ?? s.At;
            Wrong = null;
            size = null;
            if (RoundAt(a))
            {
                if (RoundDrag(a, s.At) is Rect sq) { C.ShowDisc(sq, Good); if (Drag != null) size = (sq.W, sq.D); }
                else Wrong = Loc.T("A round room must fit on the lot");
                return;
            }
            var r = C.Clip(Rect.FromCorners(a.X, a.Z, s.X, s.Z));
            if (Level > 0 && r.Area > 0 && !Enumerable.Range(r.X, r.W).Any(x => Enumerable.Range(r.Z, r.D).Any(z => M.RoomAt(Level - 1, x, z) != 0)))
                Wrong = Loc.T("Upper floors need a room below them");
            C.ShowRect(r, Wrong != null ? Bad : Good);
            if (Drag != null && r.Area > 0) size = (r.W, r.D);
        }

        (int W, int D)? size;

        public override void Press(Spot s) => Drag = s;

        public override void Release(Spot s)
        {
            if (Drag is not Spot from) return;
            Drag = null;
            string type = C.RoomType;
            int lvl = Level;
            bool ok;
            if (RoundAt(from.At))
            {
                if (RoundDrag(from.At, s.At) is not Rect sq) { C.Say(Loc.T("A round room must fit on the lot")); return; }
                ok = C.Apply(m => m.AddRoundRoom(lvl, sq, type) != 0, Loc.T(lvl > 0 ? "A round room upstairs needs rooms under all of it" : "A round room must fit on the lot"));
            }
            else
            {
                var r = C.Clip(Rect.FromCorners(from.X, from.Z, s.X, s.Z));
                if (r.Area == 0) return;
                ok = C.Apply(m => m.AddRoom(lvl, r, type) != 0, lvl > 0 ? Loc.T("Upper floors need a room below them") : null);
            }
            if (ok && !told) { told = true; GameWorld.Current.Toast(Loc.F("New {0}! Use Furnish to fill it, or place furniture yourself.", Loc.T(RoomTypes.GetOrDefault(type).Name))); }
        }

        bool told;
        public override void Dropped() { base.Dropped(); told = false; }

        public override void Page(ModePage p)
        {
            if (!Lot.Rock) p.Section(Loc.T("Shape"));
            if (!Lot.Rock) p.Choices((Loc.T("Square"), !C.RoundRoom, () => C.RoundRoom = false), (Loc.T("Round (a tower)"), C.RoundRoom, () => C.RoundRoom = true));
            p.Section(Loc.T("Room type"));
            var grid = p.Cards(3);
            foreach (var rt in RoomTypes.All.All.Where(t => t.Sea == Lot.Sea && t.Rock == Lot.Rock))
                grid.Card(Loc.T(rt.Name), BuildPictures.Room(rt), rt.Id == C.RoomType, () => C.RoomType = rt.Id);
            p.Note(Loc.T(Lot.Rock ? "Rooms next to each other get doors between them. Only the rooms on the street have windows and a door out. For a floor upstairs, go up a floor on the right and draw on top of a room."
                : C.RoundRoom ? "A tower joins a house: where a room meets it, that quarter gets straight walls and the rest stays round. For another floor go up and click the tower."
                : "Rooms next to each other get doors between them. For a floor upstairs, go up a floor on the right and draw on top of a room."));
        }

        public override IEnumerable<PlayerAction> Actions()
        {
            if (Drag != null) yield return PlayerAction.Key("=" + Loc.T("Let go"), size is (int, int) sz ? Loc.F("Build it: {0} × {1}", sz.W, sz.D) : Loc.T("Build it"));
            else yield return Pull(Loc.F("Draw a {0}", Loc.T(RoomTypes.GetOrDefault(C.RoomType).Name)));
        }
    }

    /// <summary>Drag to take away floors with everything on them.</summary>
    public sealed class EraseTool : BuildTool
    {
        public EraseTool(BuildController c) : base(c)
        {
            Id = "Erase"; Name = Loc.N("Erase"); Tab = Name; Icon = "erase"; Group = BuildTools.Rooms;
            Hint = Loc.N("Drag to remove floor tiles and walls with everything standing there, garden furniture too, or to cut a piece out of a pen.");
        }

        public override void Hover(Spot s)
        {
            var a = Drag ?? s;
            C.ShowRect(C.Clip(Rect.FromCorners(a.X, a.Z, s.X, s.Z)), Bad);
        }

        public override void Press(Spot s) => Drag = s;

        public override void Release(Spot s)
        {
            if (Drag is not Spot from) return;
            Drag = null;
            var r = C.Clip(Rect.FromCorners(from.X, from.Z, s.X, s.Z));
            int lvl = Level;
            if (r.Area > 0) C.Apply(m => { m.EraseTiles(lvl, r); return true; });
        }

        public override void Page(ModePage p)
        {
            p.Note(Loc.T("To take away one thing, click it with the hand, or use Remove at the bottom."));
        }

        public override IEnumerable<PlayerAction> Actions() { yield return Pull(Loc.T("Erase floor and walls")); }
    }

    /// <summary>Puts a door or a window in the wall pointed at.</summary>
    public sealed class OpeningTool : BuildTool
    {
        readonly string kind;

        public OpeningTool(BuildController c, string kind) : base(c)
        {
            this.kind = kind;
            bool door = kind == "door";
            Id = door ? "Door" : "Window"; Icon = kind; Group = BuildTools.Rooms;
            Name = door ? Loc.N("Doors") : Loc.N("Windows");
            Tab = door ? Loc.N("Door") : Loc.N("Window");
            Hint = door ? Loc.N("Click a wall to put a door in it.") : Loc.N("Click an outside wall to put a window in it.");
        }

        string No => kind == "window" ? Loc.T("Windows go in outside walls") : Loc.T("Doors go in walls");

        public override void Hover(Spot s)
        {
            Wrong = null;
            if (C.NearestSlot(s.P) is ArcSlot sl) { C.ShowSlot(sl, GoodWall); return; }
            var e = BuildController.NearestEdge(s.P, Level);
            if (e is not Edge ed) return;
            bool ok = M.CanOpen(ed, kind);
            C.ShowEdge(ed, ok ? GoodWall : BadWall);
            // (out on the grass one is on the way to a wall: nothing is wrong yet)
            if (!ok && M.IsWall(ed)) Wrong = No;
        }

        public override void Press(Spot s)
        {
            int col = C.OpeningColor;
            if (C.NearestSlot(s.P) is ArcSlot sl) { C.Apply(m => m.SetArcOpening(sl, kind, null, col)); return; }
            if (BuildController.NearestEdge(s.P, Level) is Edge e) C.Apply(m => m.SetOpening(e, kind, null, col), No);
        }

        public override void Page(ModePage p)
        {
            p.Picture(BuildPictures.Opening(kind, C.OpeningColor, Lot));
            p.Section(Loc.T(kind == "door" ? "Door colour" : "Shutter colour"));
            p.Swatches(Palette.Fabric, C.OpeningColor, i => C.OpeningColor = i, own: Loc.T("Bare wood"));
            p.Note(Loc.T(kind == "door" ? "The house needs one the street can reach, or nobody can come in."
                : "The hand changes a window into a door, and back."));
        }

        public override IEnumerable<PlayerAction> Actions() { yield return Click(Loc.T(kind == "door" ? "Put a door here" : "Put a window here")); }
    }
}
