// The build mode UI: a header (lot name, floor up / down, roof and cut-away toggles, undo / redo, done), a toolbar along
// the bottom and an options panel for the current tool (room types, the furniture catalogue, wall / floor / roof
// styles and colours, templates). Lists come from the registries, so new content shows up here by itself.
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
        Button undoB, redoB, roofB, cutB;
        string propCategory = "Furniture";

        static readonly (BuildTool Tool, string Label, string Hint)[] ToolDefs =
        {
            (BuildTool.Templates, "Houses", "Roll a random building or pick a ready-made one (it replaces what is on the lot)"),
            (BuildTool.Room, "Rooms", "Drag on the grid to draw a room. Walls, a door and windows come by themselves"),
            (BuildTool.Erase, "Erase", "Drag to remove floor tiles and walls with everything standing there, garden furniture too, or to cut a piece out of a pen"),
            (BuildTool.Door, "Door", "Click a wall to put a door in it"),
            (BuildTool.Window, "Window", "Click an outside wall to put a window in it"),
            (BuildTool.Prop, "Furniture", "Click to place, R to rotate"),
            (BuildTool.Ladder, "Ladders", "Click a tile of a room to stand a ladder there, R to turn it. It climbs through a hatch to the room above"),
            (BuildTool.Fence, "Fence", "Fence or hedge: drag to draw a pen (one drawn next to or over another joins it), click a grid line for one piece"),
            (BuildTool.Gate, "Gate", "Click a piece of fence or hedge to make it a gate. Out in the game, E opens and shuts it"),
            (BuildTool.Remove, "Remove", "Click furniture, a door, a window or a piece of fence or hedge to remove it"),
            (BuildTool.PaintWall, "Walls", "Pick a style and colour, then click a room"),
            (BuildTool.PaintFloor, "Floors", "Pick a floor and colour, then click a room"),
            (BuildTool.Furnish, "Furnish", "Click a room to furnish it to suit its type"),
            (BuildTool.Roof, "Roof", "The roof's shape, material and colour"),
            (BuildTool.Residents, "Residents", "Who lives here: they potter about the house, go out now and then, come home at night and sleep in its beds"),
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
            levelLabel = UiTheme.Label("Ground floor", 19);
            levelLabel.CustomMinimumSize = new Vector2(130, 0);
            levelLabel.HorizontalAlignment = HorizontalAlignment.Center;
            hb.AddChild(levelLabel);
            hb.AddChild(UiTheme.Button(" + ", () => c.SetLevel(c.Level + 1), 20, new Vector2(44, 40)));
            roofB = UiTheme.Button("Roof: off", () => { c.Lot.ShowRoof = !c.Lot.ShowRoof; c.Lot.ApplyView(); Refresh(); }, 17);
            cutB = UiTheme.Button("Walls: up", () => { c.Lot.Cutaway = !c.Lot.Cutaway; c.Lot.ApplyView(); Refresh(); }, 17);
            undoB = UiTheme.Button("Undo", () => c.Undo(c.Lot), 17);
            redoB = UiTheme.Button("Redo", () => c.Redo(c.Lot), 17);
            hb.AddChild(roofB); hb.AddChild(cutB); hb.AddChild(undoB); hb.AddChild(redoB);
            hb.AddChild(UiTheme.Button("Done", () => c.Exit(), 19, new Vector2(100, 40)));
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
                var b = UiTheme.Button(label, () => c.SetTool(t), 17, new Vector2(0, 44));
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
            levelLabel.Text = c.Level == 0 ? "Ground floor" : $"Floor {c.Level + 1}";
            roofB.Text = c.Lot.ShowRoof ? "Roof: on" : "Roof: off";
            cutB.Text = c.Lot.Cutaway ? "Walls: down" : "Walls: up";
            undoB.Disabled = !c.CanUndo;
            redoB.Disabled = !c.CanRedo;
            foreach (var ch in tools.GetChildren())
                if (ch is Button b)
                {
                    bool sel = b.Name == "Tool_" + c.Tool;
                    if (sel) b.AddThemeStyleboxOverride("normal", UiTheme.Box(UiTheme.Cream, UiTheme.Accent, 3, 10, 10, 0));
                    else b.RemoveThemeStyleboxOverride("normal");
                }
            hint.Text = ToolDefs.First(t => t.Tool == c.Tool).Hint;
        }

        public void ShowOptions()
        {
            UiTheme.Clear(options);
            optionsPanel.Visible = true;
            switch (c.Tool)
            {
                case BuildTool.Room:
                    Heading("Shape");
                    Choice("Square", !c.RoundRoom, () => { c.RoundRoom = false; ShowOptions(); });
                    Choice("Round (a tower)", c.RoundRoom, () => { c.RoundRoom = true; ShowOptions(); });
                    Heading("Room type");
                    foreach (var rt in RoomTypes.All.All)
                    {
                        var id = rt.Id;
                        Choice(rt.Name, id == c.RoomType, () => { c.RoomType = id; ShowOptions(); });
                    }
                    Note(c.RoundRoom ? "A tower joins a house: where a room meets it, that quarter gets straight walls and the rest stays round. For another floor go up with + and click the tower."
                        : "Tip: draw upper floors on top of rooms with + at the top. Rooms next to each other get doors between them.");
                    break;
                case BuildTool.Prop:
                {
                    Heading("Furniture");
                    var cats = PropInfos.All.All.Select(p => p.Category).Distinct().ToList();
                    var grid = new GridContainer { Columns = 3 };
                    grid.AddThemeConstantOverride("h_separation", 4);
                    grid.AddThemeConstantOverride("v_separation", 4);
                    foreach (var cat in cats)
                    {
                        var cc = cat;
                        var b = UiTheme.Button(cat, () => { propCategory = cc; ShowOptions(); }, 14);
                        b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                        if (cat == propCategory) b.AddThemeStyleboxOverride("normal", UiTheme.Box(UiTheme.Cream, UiTheme.Accent, 2, 8, 6, 0));
                        grid.AddChild(b);
                    }
                    options.AddChild(grid);
                    foreach (var p in PropInfos.All.All.Where(p => p.Category == propCategory))
                    {
                        var id = p.Id;
                        string where = p.Place == PropPlace.Outdoor ? "outside" : p.Place == PropPlace.Wall ? "against a wall" : p.Place == PropPlace.Any ? "anywhere" : "inside";
                        Choice($"{p.Name}  ({p.W}x{p.D}, {where})", id == c.PropId, () => { c.PropId = id; ShowOptions(); });
                    }
                    Heading("Colour");
                    Swatches(Palette.Fabric, c.PropColor, i => { c.PropColor = i; ShowOptions(); }, allowDefault: true);
                    Note("R rotates.");
                    break;
                }
                case BuildTool.Ladder:
                {
                    Heading("Ladders");
                    Note("A ladder takes one tile and climbs straight up through a hatch into the room above. Its back goes against the wall: you climb it from the front.");
                    Heading("Colour");
                    Swatches(Palette.Fabric, c.PropColor, i => { c.PropColor = i; ShowOptions(); }, allowDefault: true);
                    var m = c.Lot.Model;
                    var ladders = m.Props.Where(p => PropInfos.Get(p.Id)?.Ladder == true).ToList();
                    int dead = ladders.Count(p => m.LadderExit(p) == null);
                    if (ladders.Count > 0) Heading(ladders.Count == 1 ? "One ladder here" : $"{ladders.Count} ladders here");
                    if (dead > 0) Note($"{(dead == 1 ? "One leads" : $"{dead} lead")} nowhere: a ladder needs a room above it, with floor next to its hatch.");
                    Note("Out in the game, walk into a ladder to climb it, or toward its hatch to climb down. The people living here use it too.");
                    break;
                }
                case BuildTool.PaintWall:
                    Heading("Outside walls");
                    foreach (var w in Styles.Walls)
                    {
                        var id = w.Id;
                        Choice(w.Name, id == c.WallStyle, () => { c.WallStyle = id; ShowOptions(); });
                    }
                    Heading("Outside colour");
                    Swatches(Palette.WallPaint, c.WallColor, i => { c.WallColor = i; ShowOptions(); });
                    Heading("Inside colour");
                    Swatches(Palette.WallPaint, c.InteriorColor, i => { c.InteriorColor = i; ShowOptions(); }, allowDefault: true);
                    break;
                case BuildTool.PaintFloor:
                    Heading("Floor");
                    foreach (var f in Styles.Floors)
                    {
                        var id = f.Id;
                        Choice(f.Name, id == c.FloorStyle, () => { c.FloorStyle = id; ShowOptions(); });
                    }
                    Heading("Colour");
                    Swatches(Palette.WallPaint, c.FloorColor, i => { c.FloorColor = i; ShowOptions(); });
                    break;
                case BuildTool.Door:
                case BuildTool.Window:
                    Heading(c.Tool == BuildTool.Door ? "Door colour" : "Shutter colour");
                    Swatches(Palette.Fabric, c.OpeningColor, i => { c.OpeningColor = i; ShowOptions(); }, allowDefault: true);
                    break;
                case BuildTool.Fence:
                case BuildTool.Gate:
                    if (c.Tool == BuildTool.Fence)
                    {
                        Heading("Kind");
                        Choice("Picket fence", c.FenceStyle == "fence", () => { c.FenceStyle = "fence"; ShowOptions(); });
                        Choice("Hedge", c.FenceStyle == "hedge", () => { c.FenceStyle = "hedge"; ShowOptions(); });
                    }
                    Heading("Colour");
                    Swatches(Palette.Fabric, c.FenceColor, i => { c.FenceColor = i; ShowOptions(); }, allowDefault: true);
                    Note("A click on a grid line puts up one piece, a drag closes in a rectangle. Hedges close a pen as fences do.");
                    Note("A pen is open ground closed in all round by fences, gates and house walls. Put a rope on a sheep, a cow or a pig (E), lead it in through the gate and take the rope off: it stays.");
                    break;
                case BuildTool.Roof:
                {
                    var m = c.Lot.Model;
                    Heading("Shape");
                    foreach (var s in Styles.RoofShapes) { var id = s.Id; Choice(s.Name, m.RoofShape == id, () => { c.Apply(mm => { mm.RoofShape = id; return true; }); RoofOn(); ShowOptions(); }); }
                    Heading("Material");
                    foreach (var s in Styles.RoofMaterials) { var id = s.Id; Choice(s.Name, m.RoofMaterial == id, () => { c.Apply(mm => { mm.RoofMaterial = id; return true; }); RoofOn(); ShowOptions(); }); }
                    Heading("Colour");
                    Swatches(Palette.RoofPaint, m.RoofColor, i => { c.Apply(mm => { mm.RoofColor = i; return true; }); RoofOn(); ShowOptions(); });
                    break;
                }
                case BuildTool.Templates:
                    Heading("Surprise me");
                    Choice("Roll a random building", false, () =>
                    {
                        if (!c.Apply(mm => Templates.Apply(mm, RandomBuilding.Id, lookRnd.Next()))) return;
                        RoofOn();
                        GameWorld.Current.Toast($"A new building: {RandomBuilding.Describe(c.Lot.Model)}. Not it? Roll again.");
                    });
                    Note("All of it is left to chance: the shape, the floors and towers, the rooms, the colours, the roof, the furniture and the garden. Every roll is another building.");
                    Heading("Ready-made buildings");
                    foreach (var t in Templates.All.All)
                    {
                        if (t.Id == RandomBuilding.Id) continue;
                        var id = t.Id;
                        Choice(t.Name, false, () =>
                        {
                            c.Apply(mm => Templates.Apply(mm, id, System.Environment.TickCount & 0xffff));
                            RoofOn();
                            GameWorld.Current.Toast($"Built a {t.Name}! Change anything you like.");
                        });
                    }
                    Choice("Empty the lot", false, () => c.Apply(mm => { mm.Clear(); return true; }));
                    Note("A building replaces everything on the lot. Undo brings it back.");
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

        /// <summary>The residents' list: rename (Enter), a new look, move out; a new one; and whether the house suits them
        /// (a way in from the street, a bed for everyone).</summary>
        void ResidentOptions()
        {
            var m = c.Lot.Model;
            Heading("Who lives here");
            if (m.Residents.Count == 0) Note("Nobody lives here yet.");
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
                var look = UiTheme.Button("New look", () =>
                {
                    var a = Hearthwick.Characters.Appearance.Random(lookRnd);
                    a.Name = r.Name;
                    c.Apply(mm => mm.SetResidentLook(uid, a.ToJson()));
                }, 14);
                look.TooltipText = "Dress them up differently";
                row.AddChild(look);
                var bye = UiTheme.Button("X", () => { c.Apply(mm => mm.RemoveResident(uid)); ShowOptions(); }, 14, new Vector2(34, 0));
                bye.TooltipText = "Move out";
                row.AddChild(bye);
                options.AddChild(row);
            }
            if (m.Residents.Count < LotModel.MaxResidents)
                Choice("+ Someone new moves in", false, () =>
                {
                    var a = Hearthwick.Characters.Appearance.Random(lookRnd);
                    if (c.Apply(mm => mm.AddResident(a.Name, a.ToJson()) != null)) GameWorld.Current.Toast($"{a.Name} moves in!");
                    ShowOptions();
                });
            else Note($"The house is full ({LotModel.MaxResidents} at most).");

            // does the house suit them?
            var nav = HomeNav.Build(m);
            var reach = nav.Search(nav.Street[nav.Street.Count / 2]);
            bool rooms = nav.Nodes(NavKind.Room).Any();
            bool inside = nav.Nodes(NavKind.Room).Any(n => reach.Cost[n] < float.MaxValue);
            int beds = nav.Beds.Count;
            Heading("The house");
            if (!rooms) Note("There is no house here yet: draw some rooms and they will live in it.");
            else if (!inside) Note("Nobody can get in: the house needs a door they can reach from the street.");
            Note(beds == 0 ? "No beds: they will sleep on the floor. Put a bed in (Furniture) and they sleep in it."
                : $"Beds for {beds} ({(beds >= m.Residents.Count ? "enough for everyone" : $"{m.Residents.Count - beds} without a bed")}).");
            int cut = nav.Beds.Count(b => b.ApproachIn(reach) < 0);
            if (inside && cut > 0) Note($"{(cut == 1 ? "One bed" : $"{cut} beds")} can't be reached: furniture is in the way (or the top of the stairs is blocked).");
            Note("By day they potter about the house, sit on its chairs and go out for a stroll now and then. In the evening they come home, and at bedtime they go to bed.");
        }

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

        void Swatches(Color[] pal, int selected, Action<int> pick, bool allowDefault = false)
        {
            var grid = new GridContainer { Columns = 7 };
            grid.AddThemeConstantOverride("h_separation", 5);
            grid.AddThemeConstantOverride("v_separation", 5);
            if (allowDefault)
            {
                var d = UiTheme.Button("-", () => pick(-1), 14, new Vector2(32, 32));
                d.TooltipText = "Default";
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
