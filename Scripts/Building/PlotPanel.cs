// Plot mode's screen (a ModeFrame, as build mode's is): the page on the left says what to do and lists the plots one has,
// then names and claims the one just drawn, or offers to build on or take away the one clicked; the same as buttons over the
// plot itself, and as keys on the bar at the bottom, which says too why a plot cannot go where it is drawn.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Building
{
    public sealed partial class PlotPanel : ModeFrame
    {
        readonly PlotController c;
        readonly PlotsFeature plots;
        string plotName = "";
        object shown;

        public PlotPanel(PlotController controller, PlotsFeature owner) { c = controller; plots = owner; }

        /// <summary>The name in the name field (the plot is called that when claimed).</summary>
        public string PlotName => plotName;

        protected override void Leave() => c.Exit();

        public void Open()
        {
            OpenFrame();
            TitleL.Text = Loc.T("Plots");
            NewName();
            Refresh();
        }

        public void NewName() => plotName = plots.NewName();

        /// <summary>What is at hand changed.</summary>
        public void Refresh()
        {
            // (the same plot, larger or turned: the page stays where it was scrolled to)
            object now = c.Claimed ?? (object)c.Selected ?? (c.Candidate != null ? "new" : null);
            if (Equals(now, shown)) RefreshPage();
            else { shown = now; NewPage(); }
        }

        static string Size(LotSite s) => $"{s.Width} × {s.Depth}";

        static string Side(int turns) => (turns & 3) switch { 0 => Loc.T("north"), 1 => Loc.T("west"), 2 => Loc.T("south"), _ => Loc.T("east") };

        static LotNode Lot(LotSite s) => GameWorld.Current?.Feature<LotsFeature>()?.Find(s.Id);

        protected override bool Fill(ModePage p)
        {
            if (c.Claimed is LotNode claimed)
            {
                p.Title(Loc.F("{0} is yours!", claimed.Site.Name), Loc.T(claimed.Sea ? "Its sign stands on the seabed. Swim up to it and press E to build, whenever you like."
                    : "Its sign stands at the front. Walk up to it and press E to build, whenever you like."));
                p.Foot();
                p.Button("hammer", Loc.T("Build on it"), () => c.BuildOn(claimed), look: UiTheme.ButtonLook.Main);
                p.Button("plot", Loc.T("Mark out another"), Another);
                return true;
            }
            if (c.Selected is LotSite sel)
            {
                var lot = Lot(sel);
                bool empty = lot == null || lot.Model.IsEmpty;
                p.Title(sel.Name, Loc.T("One of your plots."));
                p.Fact("size", Loc.T("Tiles"), Size(sel));
                p.Fact("rotate", Loc.T("Its front faces"), Side(sel.Turns));
                p.Fact("house", Loc.T("Built on it"), empty ? Loc.T("nothing yet") : Loc.F("{0} rooms", lot.Model.Rooms.Count));
                p.Foot();
                if (lot != null) p.Button("hammer", Loc.T("Build on it"), () => c.BuildOn(lot), look: UiTheme.ButtonLook.Main);
                p.Button("trash", Loc.T("Give the land back"), c.RemoveSelected, look: UiTheme.ButtonLook.Danger, enabled: empty);
                if (!empty) p.Note(Loc.T("Only an empty plot goes back: empty it in build mode first (Houses)."));
                return true;
            }
            if (c.Candidate is LotSite cand)
            {
                p.Title(Loc.T("A new plot"));
                if (!c.Dragging)
                    p.Field(plotName, t => plotName = t, () => c.Claim(plotName), 28, p.Side("dice", Loc.T("New name"), NewName));
                p.Fact("size", Loc.T("Tiles"), Size(cand));
                p.Fact("rotate", Loc.T("Its front faces"), Side(cand.Turns));
                if (c.Dragging) { Limits(p); return true; }
                p.Button("rotate", Loc.T("Turn the front"), c.Turn);
                if (c.Problem != null) p.Check(false, c.ProblemShown + ". " + Loc.T("Drag out another one."));
                p.Foot();
                p.Button("check", Loc.T("Claim this plot"), () => c.Claim(plotName), look: UiTheme.ButtonLook.Main, enabled: c.Problem == null);
                p.Button("undo", Loc.T("Start over"), c.ResetSelection);
                return true;
            }
            p.Title(Loc.T("Mark out a plot"), Loc.T("Drag over open ground: that becomes your land, to build on as you like. Everything on it is levelled and cleared."));
            Limits(p);
            p.Section(Loc.T("Your plots"));
            if (plots.Sites.Count == 0) p.Note(Loc.T("None yet."));
            // (those further off than one can look from here: only where they are)
            foreach (var s in plots.Sites.OrderBy(c.Metres))
                if (c.InSight(s)) p.Row("plot", s.Name, Size(s), false, () => c.Show(s));
                else p.Fact("plot", s.Name, Loc.F("{0} m away", Mathf.RoundToInt(c.Metres(s) / 10f) * 10));
            return true;
        }

        static void Limits(ModePage p) => p.Note(Loc.F("A plot is {0} to {1} tiles a side, clear of roads, water and what others built.", Plots.MinTiles, Plots.MaxTiles));

        void Another() { NewName(); c.ResetSelection(); }

        IEnumerable<QuickButton> Quick()
        {
            if (c.Selected is LotSite sel)
            {
                var lot = Lot(sel);
                if (lot != null) yield return new QuickButton("hammer", Loc.T("Build on it"), () => c.BuildOn(lot));
                if (lot == null || lot.Model.IsEmpty) yield return new QuickButton("trash", Loc.T("Give the land back"), c.RemoveSelected, Danger: true);
                yield break;
            }
            yield return new QuickButton("rotate", Loc.T("Turn the front"), c.Turn);
            if (c.Problem == null) yield return new QuickButton("check", Loc.T("Claim this plot"), () => c.Claim(plotName));
            yield return new QuickButton("close", Loc.T("Start over"), c.ResetSelection);
        }

        (string Title, List<PlayerAction> Acts) Keys()
        {
            static PlayerAction Esc(string what) => PlayerAction.Key(GameInput.Cancel, Loc.T(what));
            if (c.Claimed is LotNode cl) return (cl.Site.Name, new() { PlayerAction.Key(GameInput.Accept, Loc.T("Build on it")), PlayerAction.Key("=" + Loc.T("Drag"), Loc.T("Mark out another")), Esc("Let go of it") });
            if (c.Selected is LotSite s)
            {
                var acts = new List<PlayerAction> { PlayerAction.Key(GameInput.Accept, Loc.T("Build on it")) };
                if (Lot(s)?.Model.IsEmpty != false) acts.Add(PlayerAction.Key(GameInput.Delete, Loc.T("Give the land back")));
                acts.Add(Esc("Let go of it"));
                return (s.Name, acts);
            }
            if (c.Dragging && c.Candidate is LotSite d)
                return (Loc.T("A new plot"), new() { PlayerAction.Key("=" + Loc.T("Let go"), Loc.F("That is it: {0} × {1}", d.Width, d.Depth)), Esc("Never mind") });
            if (c.Candidate != null)
            {
                var acts = new List<PlayerAction> { PlayerAction.Key(GameInput.Rotate, Loc.T("Turn the front")) };
                if (c.Problem == null) acts.Add(PlayerAction.Key(GameInput.Accept, Loc.T("Claim this plot")));
                acts.Add(Esc("Start over"));
                return (Loc.T("A new plot"), acts);
            }
            if (c.Over is LotSite o) return (o.Name, new() { PlayerAction.Key("=" + Loc.T("Click"), Loc.T("Choose this plot")), Esc("Done") });
            return (Loc.T("Mark out a plot"), new() { PlayerAction.Key("=" + Loc.T("Drag"), Loc.T("Draw a plot")), Esc("Done") });
        }

        public override void _Process(double delta)
        {
            if (!Visible || !c.Active) return;
            ShowPage();
            var vs = GetViewportRect().Size;
            var (title, acts) = Keys();
            DrawBar(title, acts, c.ProblemShown, delta, PageRight + 8, vs.X - Hud.Margin);
            bool over = !c.Dragging && (c.Selected != null || c.Candidate != null);
            ShowQuick(over ? c.QuickAt : null, Quick, c.Selected?.Id, vs.X - Hud.Margin);
        }
    }
}
