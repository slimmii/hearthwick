// Tools for whole things at once: ready-made and random houses, a room furnished, taking things away, and who lives here.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;
using static Hearthwick.Building.BuildTints;

namespace Hearthwick.Building
{
    /// <summary>Rolls a random building or builds a ready-made one: a click on its card.</summary>
    public sealed class HousesTool : BuildTool
    {
        readonly Random dice = new();

        public HousesTool(BuildController c) : base(c)
        {
            Id = "Templates"; Name = Loc.N("Houses"); Tab = Name; Icon = "house"; Group = BuildTools.Houses;
            Hint = Loc.N("A building replaces everything on the lot. Undo brings it back.");
        }

        public override bool? Roof => true;

        void Built(string say)
        {
            C.ShowRoof(true);
            GameWorld.Current.Toast(say);
        }

        void Roll()
        {
            if (C.Apply(m => Templates.Apply(m, RandomBuilding.Id, dice.Next()))) Built(Loc.F("A new building: {0}. Not it? Roll again.", RandomBuilding.DescribeShown(M)));
        }

        public override void Page(ModePage p)
        {
            bool sea = Lot.Sea, rock = Lot.Rock;
            p.Button("dice", Loc.T(rock ? "Carve a home by chance" : "Roll a random building"), Roll,
                Loc.T(rock ? "Its rooms, what they are for, its stone and its furniture are all left to chance. Every roll is another home." : "All of it is left to chance: the shape, the floors and towers, the rooms, the colours, the roof, the furniture and the garden. Every roll is another building."), UiTheme.ButtonLook.On);
            p.Section(Loc.T(rock ? "Homes in the rock" : "Ready-made buildings"));
            var grid = p.Cards(2);
            foreach (var t in Templates.All.All)
            {
                if (t.Id == RandomBuilding.Id || (sea && t.SeaName == null) || t.Rock != rock || (t.NeedsSnow && !Lot.Snowy)) continue;
                string name = Loc.T(sea ? t.SeaName : t.Name);
                grid.Card(name, BuildPictures.House(t, Lot), false, () =>
                {
                    if (C.Apply(m => Templates.Apply(m, t.Id, System.Environment.TickCount & 0xffff), sea ? Loc.T("Too tall for the water here: it would stand out of the waves") : null))
                        Built(Loc.F("Built a {0}! Change anything you like.", name));
                });
            }
            if (!Lot.Snowy && !sea && !rock) p.Note(Loc.T("An igloo is built only in the snow of the north."));
            p.Foot();
            p.Button("trash", Loc.T(rock ? "Empty it" : "Empty the lot"), () => C.Apply(m => { if (m.IsEmpty) return false; m.Clear(); return true; }), null, UiTheme.ButtonLook.Danger, enabled: !M.IsEmpty);
        }

        public override IEnumerable<PlayerAction> Actions()
        {
            if (M.IsEmpty) yield return PlayerAction.Note(Loc.T("pick a house on the left, or draw your own rooms"));
        }
    }

    /// <summary>Furnishes the room clicked to suit its type; again gives another choice.</summary>
    public sealed class FurnishTool : BuildTool
    {
        public FurnishTool(BuildController c) : base(c)
        {
            Id = "Furnish"; Name = Loc.N("Furnish a room"); Tab = Loc.N("Furnish"); Icon = "sparkles"; Group = BuildTools.Furniture;
            Hint = Loc.N("Click a room to furnish it to suit its type. Click again for another choice.");
        }

        int room;

        public override void Hover(Spot s)
        {
            room = M.RoomAt(Level, s.X, s.Z);
            if (room != 0) C.ShowRoomTiles(room, Look);
        }

        public override void Away(bool ui) => room = 0;

        public override void Press(Spot s)
        {
            int id = M.RoomAt(Level, s.X, s.Z);
            if (id != 0) C.Apply(m => { Furnisher.Furnish(m, id, System.Environment.TickCount); return true; });
        }

        public override void Page(ModePage p)
        {
            p.Button("sparkles", Loc.T("Furnish the whole building"), () => C.Apply(m => { if (m.Rooms.Count == 0) return false; Furnisher.FurnishAll(m, System.Environment.TickCount); return true; }),
                enabled: M.Rooms.Count > 0);
            p.Note(Loc.T("What stands in a room makes way for the new furniture. Its type says what comes: the hand changes a room's type."));
        }

        public override string Title => M.Rooms.TryGetValue(room, out var r) ? Loc.T(RoomTypes.GetOrDefault(r.Type).Name) : null;
        public override IEnumerable<PlayerAction> Actions() { yield return Click(Loc.T("Furnish this room")); }
    }

    /// <summary>A click takes away the piece of furniture, the door, the window or the piece of fence pointed at.</summary>
    public sealed class RemoveTool : BuildTool
    {
        BuildThing over;

        public RemoveTool(BuildController c) : base(c)
        {
            Id = "Remove"; Name = Loc.N("Remove"); Tab = Name; Icon = "trash"; Group = BuildTools.Remove;
            Hint = Loc.N("Click furniture, a door, a window or a piece of fence or hedge to remove it");
        }

        public override bool HasPage => false;

        public override void Hover(Spot s)
        {
            over = C.ThingUnder();
            if (over.Kind == ThingKind.Room) over = default;
            C.Mark(over, GoneWall, false);
        }

        public override void Away(bool ui) => over = default;
        public override void Press(Spot s)
        {
            Hover(s);
            if (over.Kind != ThingKind.None) C.RemoveThing(over);
        }

        public override string Title => over.Kind == ThingKind.None ? null : over.Name(M);
        public override IEnumerable<PlayerAction> Actions()
        {
            yield return Click(Loc.T("Take it away"));
            if (over.Kind == ThingKind.None) yield return PlayerAction.Note(Loc.T("furniture, a door, a window, a piece of fence"));
        }
    }

    /// <summary>Who lives here: names, looks, moving in and out, and whether the house suits them.</summary>
    public sealed class ResidentsTool : BuildTool
    {
        readonly Random dice = new();

        public ResidentsTool(BuildController c) : base(c)
        {
            Id = "Residents"; Name = Loc.N("Residents"); Tab = Name; Icon = "people"; Group = BuildTools.People;
            Hint = Loc.N("They potter about the house, go out now and then, come home at night and sleep in its beds.");
        }

        public override bool? Roof => null;

        public override void Page(ModePage p)
        {
            var m = M;
            p.Section(Loc.T("Who lives here"));
            if (Lot.Sea) { p.Note(Loc.T("Only the fish: nobody from the village can breathe down here.")); return; }
            if (m.Residents.Count == 0) p.Note(Loc.T("Nobody lives here yet."));
            foreach (var r in m.Residents.ToList())
            {
                long uid = r.Uid;
                var row = UiTheme.HBox(6);
                var look = Villagers.ResidentsFeature.LookOf(Lot.Site.Id, r);
                row.AddChild(UiTheme.Framed(BuildPictures.Face(look), 58));
                var col = UiTheme.VBox(4);
                col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                var name = new LineEdit { Text = r.Name, MaxLength = 20, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                name.AddThemeFontSizeOverride("font_size", 15);
                void Rename(string t)
                {
                    if (C.Lot == null || C.Lot.Model.ResidentById(uid) is not Resident cur || string.IsNullOrWhiteSpace(t) || cur.Name == t.Trim()) return;
                    C.Apply(mm => mm.RenameResident(uid, t));
                }
                name.TextSubmitted += t => { Rename(t); name.ReleaseFocus(); };
                name.FocusExited += () => { if (GodotObject.IsInstanceValid(name)) Rename(name.Text); };
                col.AddChild(name);
                var does = UiTheme.HBox(4);
                var dress = UiTheme.Button("look", Loc.T("Customize"), () => C.Dress(uid), size: 14);
                dress.TooltipText = Loc.T("Their name and look: face, hair, outfit, hat...");
                dress.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                does.AddChild(dress);
                does.AddChild(UiTheme.IconButton("exit", Loc.T("Move out"), () => { C.Apply(mm => mm.RemoveResident(uid)); C.RefreshPage(); }, 32));
                col.AddChild(does);
                row.AddChild(col);
                p.Add(row);
            }
            if (m.Residents.Count < LotModel.MaxResidents)
                p.Button("plus", Loc.T("Someone new moves in"), () =>
                {
                    var a = Villagers.ResidentsFeature.Roll(Lot, dice);
                    if (C.Apply(mm => mm.AddResident(a.Name, a.ToJson()) != null)) GameWorld.Current.Toast(Loc.F("{0} moves in!", a.Name));
                });
            else p.Note(Loc.F("The house is full ({0} at most).", LotModel.MaxResidents));

            // does the house suit them?
            var nav = HomeNav.Build(m);
            var reach = nav.Search(nav.Street[nav.Street.Count / 2]);
            bool rooms = nav.Nodes(NavKind.Room).Any();
            bool inside = nav.Nodes(NavKind.Room).Any(n => reach.Cost[n] < float.MaxValue);
            int beds = nav.Beds.Count;
            p.Section(Loc.T("The house"));
            if (!rooms) p.Check(false, Loc.T("There is no house here yet: draw some rooms and they will live in it."));
            else p.Check(inside, inside ? Loc.T("There is a way in from the street.") : Loc.T("Nobody can get in: the house needs a door they can reach from the street."));
            p.Check(beds > 0 && beds >= m.Residents.Count, beds == 0 ? Loc.T("No beds: they will sleep on the floor. Put a bed in (Furniture) and they sleep in it.")
                : beds >= m.Residents.Count ? Loc.F("Beds for {0} (enough for everyone).", beds)
                : Loc.F("Beds for {0} ({1} without a bed).", beds, m.Residents.Count - beds));
            int cut = nav.Beds.Count(b => b.ApproachIn(reach) < 0);
            if (inside && cut > 0) p.Check(false, cut == 1 ? Loc.T("One bed can't be reached: furniture is in the way (or the top of the stairs is blocked).")
                : Loc.F("{0} beds can't be reached: furniture is in the way (or the top of the stairs is blocked).", cut));
        }
    }
}
