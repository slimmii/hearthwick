// The build mode UI: a header (lot name, floor up / down, roof and cut-away toggles, undo / redo, done), a toolbar along
// the bottom and an options panel for the current tool (room types, the furniture catalogue, outside wall / inside wall /
// floor / roof styles and colours, templates). Lists come from the registries, so new content shows up here by itself.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Building
{
    public sealed partial class BuildPanel : Control
    {
        readonly BuildController c;
        Label title, levelLabel, hint;
        HBoxContainer tools;
        VBoxContainer options;
        PanelContainer optionsPanel, header, toolbar;
        Button undoB, redoB, roofB, cutB, doneB;
        string propCategory = "Furniture";

        static readonly (BuildTool Tool, string Label, string Hint)[] ToolDefs =
        {
            (BuildTool.Templates, Loc.N("Houses"), Loc.N("Roll a random building or pick a ready-made one (it replaces what is on the lot)")),
            (BuildTool.Room, Loc.N("Rooms"), Loc.N("Drag on the grid to draw a room. Walls, a door and windows come by themselves")),
            (BuildTool.Erase, Loc.N("Erase"), Loc.N("Drag to remove floor tiles and walls with everything standing there, garden furniture too, or to cut a piece out of a pen")),
            (BuildTool.Door, Loc.N("Door"), Loc.N("Click a wall to put a door in it")),
            (BuildTool.Window, Loc.N("Window"), Loc.N("Click an outside wall to put a window in it")),
            (BuildTool.Prop, Loc.N("Furniture"), Loc.N("Click to place, R to rotate")),
            (BuildTool.Ladder, Loc.N("Ladders"), Loc.N("Click a tile of a room to stand a ladder there, R to turn it. It climbs through a hatch to the room above")),
            (BuildTool.Fence, Loc.N("Fence"), Loc.N("Fence or hedge: drag to draw a pen (one drawn next to or over another joins it), click a grid line for one piece")),
            (BuildTool.Gate, Loc.N("Gate"), Loc.N("Click a piece of fence or hedge to make it a gate. Out in the game, E opens and shuts it")),
            (BuildTool.Remove, Loc.N("Remove"), Loc.N("Click furniture, a door, a window or a piece of fence or hedge to remove it")),
            (BuildTool.PaintWall, Loc.N("Outside walls"), Loc.N("Pick a style and colour, then click a room: its outside walls get them. Point at a room to see it first")),
            (BuildTool.PaintInterior, Loc.N("Inside walls"), Loc.N("Pick a finish and colour, then click a room: the walls inside it get them. Point at a room to see it first")),
            (BuildTool.PaintFloor, Loc.N("Floors"), Loc.N("Pick a floor and colour, then click a room. Point at a room to see it first")),
            (BuildTool.Furnish, Loc.N("Furnish"), Loc.N("Click a room to furnish it to suit its type")),
            (BuildTool.Roof, Loc.N("Roof"), Loc.N("The roof's shape, material and colour")),
            (BuildTool.Residents, Loc.N("Residents"), Loc.N("Who lives here: they potter about the house, go out now and then, come home at night and sleep in its beds")),
        };

        public BuildPanel(BuildController controller) { c = controller; }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            // header
            var hb = UiTheme.HBox(10);
            title = UiTheme.Label("", 24);
            hb.AddChild(title);
            hb.AddChild(new Control { CustomMinimumSize = new Vector2(16, 0) });
            hb.AddChild(UiTheme.Button(" - ", () => c.SetLevel(c.Level - 1), 20, new Vector2(44, 40)));
            levelLabel = UiTheme.Label(Loc.T("Ground floor"), 19);
            levelLabel.CustomMinimumSize = new Vector2(130, 0);
            levelLabel.HorizontalAlignment = HorizontalAlignment.Center;
            hb.AddChild(levelLabel);
            hb.AddChild(UiTheme.Button(" + ", () => c.SetLevel(c.Level + 1), 20, new Vector2(44, 40)));
            roofB = UiTheme.Button(Loc.T("Roof: off"), () => { c.Lot.ShowRoof = !c.Lot.ShowRoof; c.Lot.ApplyView(); Refresh(); }, 17);
            cutB = UiTheme.Button(Loc.T("Walls: up"), () => { c.Lot.Cutaway = !c.Lot.Cutaway; c.Lot.ApplyView(); Refresh(); }, 17);
            undoB = UiTheme.Button(Loc.T("Undo"), () => c.Undo(c.Lot), 17);
            redoB = UiTheme.Button(Loc.T("Redo"), () => c.Redo(c.Lot), 17);
            hb.AddChild(roofB); hb.AddChild(cutB); hb.AddChild(undoB); hb.AddChild(redoB);
            hb.AddChild(doneB = UiTheme.Button(Loc.T("Done"), () => c.Exit(), 19, new Vector2(100, 40)));
            header = UiTheme.Panel(hb, UiTheme.Box(new Color(UiTheme.Cream, 0.96f), UiTheme.Brown, 3, 16, 14, 5));
            AddChild(UiTheme.CenterStrip(header, top: true, 12));

            // toolbar
            var tb = UiTheme.VBox(6);
            hint = UiTheme.Label("", 16, UiTheme.Brown);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            tb.AddChild(hint);
            tools = UiTheme.HBox(6);
            tb.AddChild(tools);
            toolbar = UiTheme.Panel(tb, UiTheme.Box(new Color(UiTheme.Cream, 0.96f), UiTheme.Brown, 3, 16, 12, 5));
            AddChild(UiTheme.CenterStrip(toolbar, top: false, 12));

            // options (left)
            var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(300, 0) };
            options = UiTheme.VBox(8);
            options.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            scroll.AddChild(options);
            optionsPanel = UiTheme.Panel(scroll, UiTheme.Box(new Color(UiTheme.Cream, 0.96f), UiTheme.Brown, 3, 16, 14, 5));
            optionsPanel.SetAnchorsPreset(LayoutPreset.LeftWide);
            optionsPanel.OffsetLeft = 12; optionsPanel.OffsetRight = 340; optionsPanel.OffsetTop = 90; optionsPanel.OffsetBottom = -150;
            AddChild(optionsPanel);
        }

        public void Open()
        {
            if (GetParent() == null) UiRoot.Instance?.AddScreen(this);
            Visible = true;
            UiTheme.Clear(tools);
            foreach (var (tool, label, _) in ToolDefs)
            {
                var t = tool;
                var b = UiTheme.Button(Loc.T(label), () => c.SetTool(t), 17, new Vector2(0, 44));
                b.Name = "Tool_" + t;
                tools.AddChild(b);
            }
            Refresh();
        }

        /// <summary>Is the pointer over one of the panels (so clicks there are not building actions)?</summary>
        public bool PointerOverUi()
        {
            if (!Visible) return false;
            var p = GameInput.Pointer;
            foreach (var ctrl in new Control[] { header, toolbar, optionsPanel })
                if (ctrl != null && ctrl.Visible && ctrl.GetGlobalRect().HasPoint(p)) return true;
            return false;
        }

        public void Refresh()
        {
            if (c.Lot == null) return;
            title.Text = c.Lot.Site.Name;
            levelLabel.Text = c.Level == 0 ? Loc.T("Ground floor") : Loc.F("Floor {0}", c.Level + 1);
            roofB.Text = Loc.T(c.Lot.ShowRoof ? "Roof: on" : "Roof: off");
            cutB.Text = Loc.T(c.Lot.Cutaway ? "Walls: down" : "Walls: up");
            undoB.Text = Loc.T("Undo");
            redoB.Text = Loc.T("Redo");
            doneB.Text = Loc.T("Done");
            undoB.Disabled = !c.CanUndo;
            redoB.Disabled = !c.CanRedo;
            foreach (var ch in tools.GetChildren())
                if (ch is Button b)
                {
                    bool sel = b.Name == "Tool_" + c.Tool;
                    if (sel) b.AddThemeStyleboxOverride("normal", UiTheme.Box(UiTheme.Cream, UiTheme.Accent, 3, 10, 10, 0));
                    else b.RemoveThemeStyleboxOverride("normal");
                }
            hint.Text = warning ?? Loc.T(ToolDefs.First(t => t.Tool == c.Tool).Hint);
        }

        string warning;

        /// <summary>Shows a warning in the hint line instead of the tool's hint (null: the hint again).</summary>
        public void Warn(string text)
        {
            warning = text;
            if (hint == null) return;
            hint.AddThemeColorOverride("font_color", text == null ? UiTheme.Brown : new Color(0.75f, 0.2f, 0.12f));
            hint.Text = text ?? Loc.T(ToolDefs.First(t => t.Tool == c.Tool).Hint);
        }

        /// <summary>What the tools hold suits the lot: on the seabed its own room, materials and furniture, on land never those.</summary>
        void Suit()
        {
            bool sea = c.Lot?.Sea == true;
            if (RoomTypes.All.Get(c.RoomType)?.Sea != sea) c.RoomType = sea ? SeaStyle.Room : "living";
            if (!Styles.Offered(c.WallStyle, sea)) { c.WallStyle = sea ? Styles.SeaStone : "timber"; c.WallColor = sea ? 12 : 0; }
            if (!Styles.Offered(c.InteriorStyle, sea, Styles.SeaInteriors)) c.InteriorStyle = sea ? Styles.Nacre : Styles.PlainInside;
            if (!Styles.Offered(c.FloorStyle, sea, Styles.SeaFloors)) { c.FloorStyle = sea ? Styles.ShellSand : "boards"; c.FloorColor = sea ? 16 : 10; }
            var pi = PropInfos.Get(c.PropId);
            if (pi == null || (sea ? !(pi.Sea || pi.Stairs) : pi.Sea)) c.PropId = sea ? "clam_bed" : "table";
        }

        public void ShowOptions()
        {
            Suit();
            UiTheme.Clear(options);
            optionsPanel.Visible = true;
            switch (c.Tool)
            {
                case BuildTool.Room:
                    Heading(Loc.T("Shape"));
                    Choice(Loc.T("Square"), !c.RoundRoom, () => { c.RoundRoom = false; ShowOptions(); });
                    Choice(Loc.T("Round (a tower)"), c.RoundRoom, () => { c.RoundRoom = true; ShowOptions(); });
                    Heading(Loc.T("Room type"));
                    foreach (var rt in RoomTypes.All.All.Where(t => t.Sea == c.Lot.Sea))
                    {
                        var id = rt.Id;
                        Choice(Loc.T(rt.Name), id == c.RoomType, () => { c.RoomType = id; ShowOptions(); });
                    }
                    Note(Loc.T(c.RoundRoom ? "A tower joins a house: where a room meets it, that quarter gets straight walls and the rest stays round. For another floor go up with + and click the tower."
                        : "Tip: draw upper floors on top of rooms with + at the top. Rooms next to each other get doors between them."));
                    break;
                case BuildTool.Prop:
                {
                    Heading(Loc.T("Furniture"));
                    // (on the seabed only what is made for it, and the stairs; on land never that)
                    bool Fits(PropInfo p) => c.Lot.Sea ? p.Sea || p.Stairs : !p.Sea;
                    var cats = PropInfos.All.All.Where(Fits).Select(p => p.Category).Distinct().ToList();
                    if (!cats.Contains(propCategory)) propCategory = "Furniture";
                    var grid = new GridContainer { Columns = 3 };
                    grid.AddThemeConstantOverride("h_separation", 4);
                    grid.AddThemeConstantOverride("v_separation", 4);
                    foreach (var cat in cats)
                    {
                        var cc = cat;
                        var b = UiTheme.Button(Loc.T(cat), () => { propCategory = cc; ShowOptions(); }, 14);
                        b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                        if (cat == propCategory) b.AddThemeStyleboxOverride("normal", UiTheme.Box(UiTheme.Cream, UiTheme.Accent, 2, 8, 6, 0));
                        grid.AddChild(b);
                    }
                    options.AddChild(grid);
                    foreach (var p in PropInfos.All.All.Where(p => p.Category == propCategory && Fits(p)))
                    {
                        var id = p.Id;
                        string where = Loc.T(p.Place == PropPlace.Outdoor ? "outside" : p.Place == PropPlace.Wall ? "against a wall" : p.Place == PropPlace.Any ? "anywhere" : "inside");
                        Choice($"{Loc.T(p.Name)}  ({p.W}x{p.D}, {where})", id == c.PropId, () => { c.PropId = id; ShowOptions(); });
                    }
                    Heading(Loc.T("Colour"));
                    Swatches(Palette.Fabric, c.PropColor, i => { c.PropColor = i; ShowOptions(); }, allowDefault: true);
                    Note(Loc.T("R rotates."));
                    break;
                }
                case BuildTool.Ladder:
                {
                    Heading(Loc.T("Ladders"));
                    Note(Loc.T("A ladder takes one tile and climbs straight up through a hatch into the room above. Its back goes against the wall: you climb it from the front."));
                    Heading(Loc.T("Colour"));
                    Swatches(Palette.Fabric, c.PropColor, i => { c.PropColor = i; ShowOptions(); }, allowDefault: true);
                    var m = c.Lot.Model;
                    var ladders = m.Props.Where(p => PropInfos.Get(p.Id)?.Ladder == true).ToList();
                    int dead = ladders.Count(p => m.LadderExit(p) == null);
                    if (ladders.Count > 0) Heading(ladders.Count == 1 ? Loc.T("One ladder here") : Loc.F("{0} ladders here", ladders.Count));
                    if (dead > 0) Note(dead == 1 ? Loc.T("One leads nowhere: a ladder needs a room above it, with floor next to its hatch.")
                        : Loc.F("{0} lead nowhere: a ladder needs a room above it, with floor next to its hatch.", dead));
                    Note(Loc.T("Out in the game, walk into a ladder to climb it, or toward its hatch to climb down. The people living here use it too."));
                    break;
                }
                case BuildTool.PaintWall:
                    Heading(Loc.T("Outside walls"));
                    foreach (var w in Styles.Walls.Where(w => Styles.Offered(w.Id, c.Lot.Sea)))
                    {
                        var id = w.Id;
                        Choice(Loc.T(w.Name), id == c.WallStyle, () => { c.WallStyle = id; ShowOptions(); });
                    }
                    // (snow blocks in the snow only: a round room of them on its own is an igloo)
                    if (c.Lot.Snowy) Choice(Loc.T(Styles.SnowWallName), c.WallStyle == Styles.SnowWall, () => { c.WallStyle = Styles.SnowWall; ShowOptions(); });
                    Heading(Loc.T("Outside colour"));
                    Swatches(Palette.WallPaint, c.WallColor, i => { c.WallColor = i; ShowOptions(); });
                    Note(Loc.T("The walls inside have a tool of their own: Inside walls."));
                    TryOnNote();
                    break;
                case BuildTool.PaintInterior:
                    Heading(Loc.T("Inside walls"));
                    foreach (var w in Styles.Interiors.Where(w => Styles.Offered(w.Id, c.Lot.Sea, Styles.SeaInteriors)))
                    {
                        var id = w.Id;
                        Choice(Loc.T(w.Name), id == c.InteriorStyle, () => { c.InteriorStyle = id; ShowOptions(); });
                    }
                    Heading(Loc.T("Inside colour"));
                    Swatches(Palette.WallPaint, c.InteriorColor, i => { c.InteriorColor = i; ShowOptions(); }, allowDefault: true, defaultTip: Loc.T("The colour the room's type comes with"));
                    Note(Loc.T("A wall between two rooms gets each room's own on its side."));
                    TryOnNote();
                    break;
                case BuildTool.PaintFloor:
                    Heading(Loc.T("Floor"));
                    foreach (var f in Styles.Floors.Where(f => Styles.Offered(f.Id, c.Lot.Sea, Styles.SeaFloors)))
                    {
                        var id = f.Id;
                        Choice(Loc.T(f.Name), id == c.FloorStyle, () => { c.FloorStyle = id; ShowOptions(); });
                    }
                    Heading(Loc.T("Colour"));
                    Swatches(Palette.WallPaint, c.FloorColor, i => { c.FloorColor = i; ShowOptions(); });
                    TryOnNote();
                    break;
                case BuildTool.Door:
                case BuildTool.Window:
                    Heading(Loc.T(c.Tool == BuildTool.Door ? "Door colour" : "Shutter colour"));
                    Swatches(Palette.Fabric, c.OpeningColor, i => { c.OpeningColor = i; ShowOptions(); }, allowDefault: true);
                    break;
                case BuildTool.Fence:
                case BuildTool.Gate:
                    if (c.Tool == BuildTool.Fence)
                    {
                        Heading(Loc.T("Kind"));
                        Choice(Loc.T("Picket fence"), c.FenceStyle == "fence", () => { c.FenceStyle = "fence"; ShowOptions(); });
                        Choice(Loc.T("Hedge"), c.FenceStyle == "hedge", () => { c.FenceStyle = "hedge"; ShowOptions(); });
                    }
                    Heading(Loc.T("Colour"));
                    Swatches(Palette.Fabric, c.FenceColor, i => { c.FenceColor = i; ShowOptions(); }, allowDefault: true);
                    Note(Loc.T("A click on a grid line puts up one piece, a drag closes in a rectangle. Hedges close a pen as fences do."));
                    Note(Loc.T("A pen is open ground closed in all round by fences, gates and house walls. Put a rope on a sheep, a cow or a pig (E), lead it in through the gate and take the rope off: it stays."));
                    break;
                case BuildTool.Roof:
                {
                    var m = c.Lot.Model;
                    Heading(Loc.T("Shape"));
                    foreach (var s in Styles.RoofShapes) { var id = s.Id; Choice(Loc.T(s.Name), m.RoofShape == id, () => { c.Apply(mm => { mm.RoofShape = id; return true; }); RoofOn(); ShowOptions(); }); }
                    Heading(Loc.T("Material"));
                    foreach (var s in Styles.RoofMaterials.Where(s => Styles.Offered(s.Id, c.Lot.Sea))) { var id = s.Id; Choice(Loc.T(s.Name), m.RoofMaterial == id, () => { c.Apply(mm => { mm.RoofMaterial = id; return true; }); RoofOn(); ShowOptions(); }); }
                    Heading(Loc.T("Colour"));
                    Swatches(Palette.RoofPaint, m.RoofColor, i => { c.Apply(mm => { mm.RoofColor = i; return true; }); RoofOn(); ShowOptions(); });
                    break;
                }
                case BuildTool.Templates:
                    Heading(Loc.T("Surprise me"));
                    Choice(Loc.T("Roll a random building"), false, () =>
                    {
                        if (!c.Apply(mm => Templates.Apply(mm, RandomBuilding.Id, lookRnd.Next()))) return;
                        RoofOn();
                        GameWorld.Current.Toast(Loc.F("A new building: {0}. Not it? Roll again.", RandomBuilding.DescribeShown(c.Lot.Model)));
                    });
                    Note(Loc.T("All of it is left to chance: the shape, the floors and towers, the rooms, the colours, the roof, the furniture and the garden. Every roll is another building."));
                    Heading(Loc.T("Ready-made buildings"));
                    foreach (var t in Templates.All.All)
                    {
                        if (t.Id == RandomBuilding.Id || (c.Lot.Sea && t.SeaName == null) || (t.NeedsSnow && !c.Lot.Snowy)) continue;
                        var id = t.Id;
                        string name = Loc.T(c.Lot.Sea ? t.SeaName : t.Name);
                        Choice(name, false, () =>
                        {
                            if (!c.Apply(mm => Templates.Apply(mm, id, System.Environment.TickCount & 0xffff), c.Lot.Sea ? Loc.T("Too tall for the water here: it would stand out of the waves") : null)) return;
                            RoofOn();
                            GameWorld.Current.Toast(Loc.F("Built a {0}! Change anything you like.", name));
                        });
                    }
                    Choice(Loc.T("Empty the lot"), false, () => c.Apply(mm => { mm.Clear(); return true; }));
                    if (!c.Lot.Snowy) Note(Loc.T("An igloo is built only in the snow of the north."));
                    Note(Loc.T("A building replaces everything on the lot. Undo brings it back."));
                    break;
                case BuildTool.Residents:
                    ResidentOptions();
                    break;
                default:
                    optionsPanel.Visible = false;
                    break;
            }
            Refresh();
        }

        readonly Random lookRnd = new();

        /// <summary>The residents' list: rename (Enter), customize (the character creator), move out; a new one; and whether the house suits them
        /// (a way in from the street, a bed for everyone).</summary>
        void ResidentOptions()
        {
            var m = c.Lot.Model;
            Heading(Loc.T("Who lives here"));
            if (c.Lot.Sea) { Note(Loc.T("Only the fish: nobody from the village can breathe down here.")); return; }
            if (m.Residents.Count == 0) Note(Loc.T("Nobody lives here yet."));
            foreach (var r in m.Residents.ToList())
            {
                long uid = r.Uid;
                var row = UiTheme.HBox(6);
                var name = new LineEdit { Text = r.Name, MaxLength = 20, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(120, 0) };
                name.AddThemeFontSizeOverride("font_size", 16);
                void Rename(string t)
                {
                    if (c.Lot == null || c.Lot.Model.ResidentById(uid) is not Resident cur || string.IsNullOrWhiteSpace(t) || cur.Name == t.Trim()) return;
                    c.Apply(mm => mm.RenameResident(uid, t));
                }
                name.TextSubmitted += t => { Rename(t); name.ReleaseFocus(); };
                name.FocusExited += () => { if (IsInstanceValid(name)) Rename(name.Text); };
                row.AddChild(name);
                var look = UiTheme.Button(Loc.T("Customize"), () => c.Dress(uid), 14);
                look.TooltipText = Loc.T("Their name and look: face, hair, outfit, hat...");
                row.AddChild(look);
                var bye = UiTheme.Button("X", () => { c.Apply(mm => mm.RemoveResident(uid)); ShowOptions(); }, 14, new Vector2(34, 0));
                bye.TooltipText = Loc.T("Move out");
                row.AddChild(bye);
                options.AddChild(row);
            }
            if (m.Residents.Count < LotModel.MaxResidents)
                Choice(Loc.T("+ Someone new moves in"), false, () =>
                {
                    var a = Hearthwick.Characters.Appearance.Random(lookRnd);
                    if (c.Apply(mm => mm.AddResident(a.Name, a.ToJson()) != null)) GameWorld.Current.Toast(Loc.F("{0} moves in!", a.Name));
                    ShowOptions();
                });
            else Note(Loc.F("The house is full ({0} at most).", LotModel.MaxResidents));

            // does the house suit them?
            var nav = HomeNav.Build(m);
            var reach = nav.Search(nav.Street[nav.Street.Count / 2]);
            bool rooms = nav.Nodes(NavKind.Room).Any();
            bool inside = nav.Nodes(NavKind.Room).Any(n => reach.Cost[n] < float.MaxValue);
            int beds = nav.Beds.Count;
            Heading(Loc.T("The house"));
            if (!rooms) Note(Loc.T("There is no house here yet: draw some rooms and they will live in it."));
            else if (!inside) Note(Loc.T("Nobody can get in: the house needs a door they can reach from the street."));
            Note(beds == 0 ? Loc.T("No beds: they will sleep on the floor. Put a bed in (Furniture) and they sleep in it.")
                : beds >= m.Residents.Count ? Loc.F("Beds for {0} (enough for everyone).", beds)
                : Loc.F("Beds for {0} ({1} without a bed).", beds, m.Residents.Count - beds));
            int cut = nav.Beds.Count(b => b.ApproachIn(reach) < 0);
            if (inside && cut > 0) Note(cut == 1 ? Loc.T("One bed can't be reached: furniture is in the way (or the top of the stairs is blocked).")
                : Loc.F("{0} beds can't be reached: furniture is in the way (or the top of the stairs is blocked).", cut));
            Note(Loc.T("By day they potter about the house, sit on its chairs and go out for a stroll now and then. In the evening they come home, and at bedtime they go to bed."));
        }

        void TryOnNote() => Note(Loc.T("Point at a room to see how it would look; a click paints it. The room pointed at last keeps showing what you pick here."));

        void RoofOn() { if (c.Lot != null && !c.Lot.ShowRoof) { c.Lot.ShowRoof = true; c.Lot.ApplyView(); Refresh(); } }

        void Heading(string t) => options.AddChild(UiTheme.Label(t, 19, UiTheme.Brown));

        void Note(string t)
        {
            var l = UiTheme.Label(t, 14, UiTheme.Brown);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.CustomMinimumSize = new Vector2(280, 0);
            options.AddChild(l);
        }

        void Choice(string text, bool selected, Action press)
        {
            var b = UiTheme.Button(text, press, 16);
            b.Alignment = HorizontalAlignment.Left;
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.ClipText = true;
            if (selected) b.AddThemeStyleboxOverride("normal", UiTheme.Box(Color.FromHtml("#fff2cf"), UiTheme.Accent, 3, 10, 10, 0));
            options.AddChild(b);
        }

        void Swatches(Color[] pal, int selected, Action<int> pick, bool allowDefault = false, string defaultTip = null)
        {
            var grid = new GridContainer { Columns = 7 };
            grid.AddThemeConstantOverride("h_separation", 5);
            grid.AddThemeConstantOverride("v_separation", 5);
            if (allowDefault)
            {
                var d = UiTheme.Button("-", () => pick(-1), 14, new Vector2(32, 32));
                d.TooltipText = defaultTip ?? Loc.T("Default");
                if (selected < 0) d.AddThemeStyleboxOverride("normal", UiTheme.Box(Color.FromHtml("#fff2cf"), UiTheme.Accent, 3, 10, 10, 0));
                grid.AddChild(d);
            }
            for (int i = 0; i < pal.Length; i++)
            {
                int idx = i;
                grid.AddChild(UiTheme.Swatch(pal[i], () => pick(idx), selected == i, 32));
            }
            options.AddChild(grid);
        }
    }
}
