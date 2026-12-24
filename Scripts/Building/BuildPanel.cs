// Build mode's screen: the rail down the left with a button per group (BuildTools.Groups; 1 to 9), beside it the page of
// the tool in hand (its group's tools as tabs over it), the floors, roof and walls down the right, the lot's name with undo
// and Done at the top, the action bar at the bottom, and the buttons that float over what the hand has chosen. It knows no
// tool: everything on it comes from the registry and from what the tool in hand says (Tools/BuildTool.cs).
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Building
{
    public sealed partial class BuildPanel : ModeFrame
    {
        const float RailW = 78, Gap = 8;
        readonly BuildController c;
        VBoxContainer rail, floors;
        PanelContainer railPanel, floorPanel;
        Button undoB, redoB;
        Label floorL;
        BuildPictures pictures;

        public BuildPanel(BuildController controller) { c = controller; }

        protected override void Leave() => c.Exit();
        protected override float PageLeft => Hud.Margin + RailW + Gap;

        public override void _Ready()
        {
            base._Ready();
            AddChild(pictures = new BuildPictures { Name = "Pictures" });
            floorL = UiTheme.Label("", 15, UiTheme.Brown);
            Plaque.AddChild(floorL);
            Plaque.MoveChild(floorL, 1);

            rail = UiTheme.VBox(3);
            railPanel = Watch(UiTheme.Panel(rail, UiTheme.Float(18, 7)));
            railPanel.Position = new Vector2(Hud.Margin, Hud.Margin);
            AddChild(railPanel);

            floors = UiTheme.VBox(4);
            floorPanel = Watch(UiTheme.Panel(floors, UiTheme.Float(18, 7)));
            AddChild(floorPanel);
        }

        public void Open()
        {
            OpenFrame();
            if (undoB == null)
            {
                Plaque.AddChild(undoB = UiTheme.IconButton("undo", "", () => c.Undo(c.Lot)));
                Plaque.AddChild(redoB = UiTheme.IconButton("redo", "", () => c.Redo(c.Lot)));
            }
            undoB.TooltipText = Loc.T("Undo") + "  (Ctrl+Z)";
            redoB.TooltipText = Loc.T("Redo") + "  (Ctrl+Y)";
            undoB.Called(Loc.T("Undo")); redoB.Called(Loc.T("Redo"));
            Plaque.MoveChild(DoneB, -1);
            ShowTool();
            Refresh();
        }

        /// <summary>The nth numbered group, by its key.</summary>
        public bool GroupKey(Key key)
        {
            int n = key is >= Key.Key1 and <= Key.Key9 ? (int)(key - Key.Key1) : -1;
            if (n < 0) return false;
            var g = BuildTools.Groups.All.OrderBy(x => x.Apart).Where(x => x.Numbered && c.ToolsOf(x.Id).Any()).ElementAtOrDefault(n);
            if (g == null) return false;
            Pick(g);
            return true;
        }

        /// <summary>The tool last used of each group: a group opens where one left it.</summary>
        readonly Dictionary<string, string> last = new();

        void Pick(BuildGroup g)
        {
            var tools = c.ToolsOf(g.Id).ToList();
            if (tools.Count == 0) return;
            if (c.Tool.Group == g.Id && g.Id != BuildTools.Hand) { c.SetTool("Hand"); return; }   // (its own button again puts it away)
            var t = tools.FirstOrDefault(x => last.TryGetValue(g.Id, out var id) && x.Id == id) ?? tools[0];
            c.SetTool(t.Id);
        }

        /// <summary>Another tool is in hand.</summary>
        public void ShowTool()
        {
            last[c.Tool.Group] = c.Tool.Id;
            UiTheme.Clear(rail);
            int n = 0;
            foreach (var g in BuildTools.Groups.All.OrderBy(g => g.Apart))
            {
                if (!c.ToolsOf(g.Id).Any()) continue;
                if (g.Apart) { var r = UiTheme.Rule(); rail.AddChild(r); }
                string key = g.Numbered ? (++n).ToString() : null;
                rail.AddChild(RailButton(g, key));
            }
            railPanel.ResetSize();
            NewPage();
        }

        Button RailButton(BuildGroup g, string key)
        {
            bool on = c.Tool.Group == g.Id;
            var b = Tile(g.Icon, Loc.T(g.Name), on, () => Pick(g), new Vector2(RailW - 14, 54), 26, 12, g.Apart);
            b.TooltipText = key == null ? Loc.T(g.Name) : $"{Loc.T(g.Name)}  ({key})";
            if (key == null) return b;
            var k = UiTheme.Label(key, 10, new Color(UiTheme.Brown, 0.75f));
            k.Position = new Vector2(6, 2);
            k.MouseFilter = MouseFilterEnum.Ignore;
            b.AddChild(k);
            return b;
        }

        /// <summary>A button with its icon over its name.</summary>
        static Button Tile(string icon, string name, bool on, System.Action press, Vector2 size, int px, int font, bool danger = false)
        {
            var b = new Button { CustomMinimumSize = size, FocusMode = FocusModeEnum.None };
            b.Called(name);
            UiTheme.Look(b, on ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Quiet, 12, 2);
            b.Pressed += press;
            var col = UiTheme.VBox(0);
            col.MouseFilter = MouseFilterEnum.Ignore;
            col.Alignment = BoxContainer.AlignmentMode.Center;
            col.SetAnchorsPreset(LayoutPreset.FullRect);
            col.AddChild(UiTheme.Icon(icon, px, danger ? UiTheme.Accent : UiTheme.Brown));
            var l = UiTheme.Label(name, font, UiTheme.Ink);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.ClipText = true;
            l.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(l);
            b.AddChild(col);
            return b;
        }

        protected override bool Fill(ModePage p)
        {
            var t = c.Tool;
            if (!t.HasPage) return false;
            var tools = c.ToolsOf(t.Group).ToList();
            if (tools.Count > 1)
            {
                var row = UiTheme.HBox(3);
                foreach (var x in tools)
                {
                    var b = Tile(x.Icon, Loc.T(x.Tab ?? x.Name), x == t, () => c.SetTool(x.Id), new Vector2(0, 46), 22, 12);
                    b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    b.TooltipText = Loc.T(x.Name);
                    row.AddChild(b);
                }
                p.Over(row);
            }
            bool hand = t.Group == BuildTools.Hand;
            p.Title(hand ? t.Title ?? Loc.T(t.Name) : Loc.T(t.Name), hand || t.Hint == null ? null : Loc.T(t.Hint));
            t.Page(p);
            return true;
        }

        /// <summary>The top and the floors as they are now.</summary>
        public void Refresh()
        {
            if (c.Lot == null || undoB == null) return;
            TitleL.Text = c.Lot.Site.Name;
            floorL.Text = "·  " + FloorName(c.Level);
            undoB.Disabled = !c.CanUndo;
            redoB.Disabled = !c.CanRedo;
            UiTheme.Clear(floors);
            int top = c.Lot.Model.TopLevel;
            for (int l = c.TopFloor; l >= 0; l--)
            {
                int k = l;
                bool fresh = l > top && l > 0;
                var b = fresh ? UiTheme.IconButton("plus", Loc.F("Go up to draw floor {0}", l + 1), () => c.SetLevel(k), 42, l == c.Level)
                    : UiTheme.Button((l + 1).ToString(), () => c.SetLevel(k), 18, new Vector2(42, 42));
                if (!fresh)
                {
                    UiTheme.Look(b, l == c.Level ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 10, 4);
                    b.TooltipText = FloorName(l) + (l == c.Level ? "" : $"  ({PlayerAction.CapText(l > c.Level ? GameInput.LevelUp : GameInput.LevelDown)})");
                    b.Called(FloorName(l));
                }
                floors.AddChild(b);
            }
            floors.AddChild(UiTheme.Rule());
            if (!c.Lot.Rock) floors.AddChild(UiTheme.IconButton("roof", Loc.T(c.Lot.ShowRoof ? "Take the roof off" : "Put the roof on"), () => c.ShowRoof(!c.Lot.ShowRoof), 42, c.Lot.ShowRoof));
            floors.AddChild(UiTheme.IconButton(c.Lot.Cutaway ? "wallscut" : "wallsup", Loc.T(c.Lot.Cutaway ? "Whole walls" : "Low walls, to look in"), () => c.CutWalls(!c.Lot.Cutaway), 42, c.Lot.Cutaway));
            floorPanel.ResetSize();
        }

        static string FloorName(int l) => l == 0 ? Loc.T("Ground floor") : Loc.F("Floor {0}", l + 1);

        public override void _Process(double delta)
        {
            if (!Visible || c.Lot == null) return;
            ShowPage();
            var vs = GetViewportRect().Size;
            floorPanel.Position = new Vector2(vs.X - Hud.Margin - floorPanel.Size.X, Mathf.Round((vs.Y - floorPanel.Size.Y) * 0.42f));
            var t = c.Tool;
            bool ui = PointerOverUi();
            // (over a panel nothing on the lot is pointed at, so nothing there is wrong)
            string wrong = ui ? null : t.Wrong ?? c.StairTroubles();
            var acts = t.Actions().ToList();
            acts.Add(PlayerAction.Key(GameInput.Cancel, Loc.T(t.Drag != null ? "Never mind" : t.Group != BuildTools.Hand ? "Put away" : t.HasPage ? "Let go of it" : "Done building")));
            DrawBar(t.Title ?? Loc.T(t.Name), acts, wrong, delta, PageRight + Gap, vs.X - Hud.Margin - 60);
            ShowQuick(t.QuickAt, t.Quick, (t as HandTool)?.Chosen.ToString(), floorPanel.Position.X - Gap);
        }
    }
}
