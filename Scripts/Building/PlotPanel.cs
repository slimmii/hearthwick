// Plot mode's UI: a header with what to do (and Done), and a bar along the bottom for the plot at hand: naming and
// claiming the one just drawn (or why it cannot go there), building on or removing one of yours, and what next after
// claiming one.
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Building
{
    public sealed partial class PlotPanel : Control
    {
        readonly PlotController c;
        readonly PlotsFeature plots;
        Label hint;
        PanelContainer header, bar;
        HBoxContainer barRow;
        string plotName = "";

        public PlotPanel(PlotController controller, PlotsFeature owner) { c = controller; plots = owner; }

        /// <summary>The name in the name field (the plot is called that when claimed).</summary>
        public string PlotName => plotName;

        Label titleL, keysL;
        Godot.Button doneB;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var hb = UiTheme.HBox(14);
            var col = UiTheme.VBox(2);
            col.AddChild(titleL = UiTheme.Label(Loc.T("Mark out a plot"), 24));
            hint = UiTheme.Label("", 16, UiTheme.Brown);
            col.AddChild(hint);
            col.AddChild(keysL = UiTheme.Label(Loc.T("WASD move    Right-drag turn    Wheel zoom    Esc back"), 14, new Color(UiTheme.Brown, 0.8f)));
            hb.AddChild(col);
            var done = doneB = UiTheme.Button(Loc.T("Done"), () => c.Exit(), 19, new Vector2(100, 40));
            done.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            hb.AddChild(done);
            header = UiTheme.Panel(hb, UiTheme.Box(new Color(UiTheme.Cream, 0.96f), UiTheme.Brown, 3, 16, 14, 5));
            AddChild(UiTheme.CenterStrip(header, top: true, 12));

            barRow = UiTheme.HBox(10);
            barRow.Alignment = BoxContainer.AlignmentMode.Center;
            bar = UiTheme.Panel(barRow, UiTheme.Box(new Color(UiTheme.Cream, 0.96f), UiTheme.Brown, 3, 16, 14, 5));
            bar.Visible = false;
            AddChild(UiTheme.CenterStrip(bar, top: false, 16));
        }

        public void Open()
        {
            // the world (and this) is made before the UI layer: join it the first time
            if (GetParent() == null) UiRoot.Instance?.AddScreen(this);
            plotName = plots.NewName();
            // (the language may have changed since the panel was made)
            titleL.Text = Loc.T("Mark out a plot");
            keysL.Text = Loc.T("WASD move    Right-drag turn    Wheel zoom    Esc back");
            doneB.Text = Loc.T("Done");
            Visible = true;
            Refresh();
        }

        public void Close() { Visible = false; }

        public bool PointerOverUi()
        {
            if (!Visible) return false;
            var p = GameInput.Pointer;
            foreach (var ctrl in new Control[] { header, bar })
                if (ctrl != null && ctrl.IsVisibleInTree() && ctrl.GetGlobalRect().HasPoint(p)) return true;
            return false;
        }

        Label Text(string t, int size = 19, Color? col = null)
        {
            var l = UiTheme.Label(t, size, col);
            l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            return l;
        }

        void Add(Control ctl) => barRow.AddChild(ctl);
        void Button(string text, System.Action press, bool enabled = true)
        {
            var b = UiTheme.Button(text, press, 18, new Vector2(0, 40));
            b.Disabled = !enabled;
            b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Add(b);
        }

        public void Refresh()
        {
            if (barRow == null) return;
            UiTheme.Clear(barRow);
            bar.Visible = true;
            var lots = GameWorld.Current?.Feature<LotsFeature>();
            if (c.Claimed is LotNode claimed)
            {
                hint.Text = Loc.T("Your new plot is ready");
                Add(Text(Loc.F("{0} is yours!", claimed.Site.Name), 21));
                Button(Loc.T("Build on it"), () => c.BuildOn(claimed));
                Button(Loc.T("Mark out another"), () => { plotName = plots.NewName(); c.ResetSelection(); });
                Button(Loc.T("Done"), () => c.Exit());
            }
            else if (c.Selected is World.LotSite sel)
            {
                hint.Text = Loc.T("One of your plots");
                var lot = lots?.Find(sel.Id);
                bool empty = lot == null || lot.Model.IsEmpty;
                Add(Text(Loc.F("{0}   {1} × {2} tiles", sel.Name, sel.Width, sel.Depth), 20));
                if (lot != null) Button(Loc.T("Build on it"), () => c.BuildOn(lot));
                if (empty) Button(Loc.T("Remove plot"), () => c.RemoveSelected());
                else Add(Text(Loc.T("(empty it in build mode to remove it)"), 15, UiTheme.Brown));
                Button(Loc.T("Close"), () => c.ResetSelection());
            }
            else if (c.Candidate is World.LotSite cand && !c.Dragging)
            {
                if (c.Problem == null)
                {
                    hint.Text = Loc.T("Name it and claim it    R turns the front    Esc starts over");
                    var edit = new LineEdit { Text = plotName, CustomMinimumSize = new Vector2(240, 40), MaxLength = 28, SelectAllOnFocus = true };
                    edit.AddThemeFontSizeOverride("font_size", 19);
                    edit.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    edit.TextChanged += t => plotName = t;
                    edit.TextSubmitted += t => { plotName = t; GetViewport().GuiReleaseFocus(); c.Claim(plotName); };
                    Add(edit);
                    var dice = UiTheme.Button(Loc.T("New name"), () => { plotName = plots.NewName(); Refresh(); }, 16, new Vector2(0, 40));
                    dice.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    Add(dice);
                    Add(Text(Loc.F("{0} × {1} tiles", cand.Width, cand.Depth), 19, UiTheme.Brown));
                    Button(Loc.T("Turn front (R)"), () => c.Turn());
                    Button(Loc.T("Claim plot"), () => c.Claim(plotName));
                }
                else
                {
                    hint.Text = Loc.T("Try somewhere else    Esc starts over");
                    Add(Text(c.ProblemShown, 19, UiTheme.Accent));
                }
                Button(Loc.T("Cancel"), () => c.ResetSelection());
            }
            else
            {
                bar.Visible = false;
                hint.Text = c.Dragging
                    ? Loc.F("Let go to finish    a plot is {0} to {1} tiles a side", World.Plots.MinTiles, World.Plots.MaxTiles)
                    : Loc.T("Drag over open ground to mark out a new plot    Click one of your plots to change it");
            }
        }
    }
}
