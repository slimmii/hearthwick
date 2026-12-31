// The screen of choosing where something the towns build together is to come (SiteController.cs; a ModeFrame, as plot mode's is): what there
// is to build and how far those already begun are, then what the picked one costs and gives, and the button that lays the first stone.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Projects.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    public sealed partial class SitePanel : ModeFrame
    {
        readonly SiteController c;
        readonly ProjectsFeature f;
        object shown;

        public SitePanel(SiteController controller, ProjectsFeature feature) { c = controller; f = feature; }

        protected override void Leave() => c.Exit();

        public void Open()
        {
            OpenFrame();
            TitleL.Text = Loc.T("Build together");
            Refresh();
        }

        public void Refresh()
        {
            object now = c.Founded ?? (object)c.Kind;
            if (Equals(now, shown)) RefreshPage();
            else { shown = now; NewPage(); }
        }

        /// <summary>A number of coins as one reads it.</summary>
        public static string Coins(int n) => ProjectsFeature.Count(n);

        void Status(ModePage p, SiteNode n)
        {
            p.Fact("coins", Loc.T("In the pot"), Loc.F("{0} of {1}", Coins(n.P.Paid), Coins(n.P.Cost)));
            float m = SiteController.Metres(n);
            if (m <= SiteController.Reach) p.Button("eye", Loc.T("Look at it"), () => c.Look(n));
            else p.Button("map", Loc.T("Show it on the map"), () => { c.Exit(); GameWorld.Current.Feature<MapFeature>()?.Show(n.P.Id); });
        }

        protected override bool Fill(ModePage p)
        {
            if (c.Founded is { } made)
            {
                if (made is WallNode) p.Title(Loc.T("The first stone lies"), Loc.T("Inside every gate stands a board. Walk up to one and press E to give more: gates first, then the wall from gate to gate, and everybody can help."));
                else
                p.Title(Loc.F("The first stone lies: {0}", Loc.T(made.P.Kind.The)), Loc.T("Its board stands at the front. Walk up to it and press E to give more: it goes up as far as the money goes, and everybody can help."));
                p.Fact("coins", Loc.T("In the pot"), Loc.F("{0} of {1}", Coins(made.P.Paid), Coins(made.P.Cost)));
                p.Foot();
                p.Button("check", Loc.T("Done"), c.Exit, look: UiTheme.ButtonLook.Main);
                return true;
            }
            int purse = f.Bag?.Coins ?? 0;
            if (c.Kind is { } k)
            {
                p.Title(Loc.T(k.Name), Loc.T(k.About));
                var there = f.NodeOf(f.Commons.Open(k)?.Id);
                if (f.Commons.Problem(k) is { } not)
                {
                    p.Check(false, not.Shown);
                    if (there != null) Status(p, there);
                }
                else if (k.Town != null) Own(p, k, purse);
                else
                {
                    p.Fact("coins", Loc.T(k.Pot ? "A full pot" : "It costs in all"), Loc.F("{0} coins", Coins(f.Commons.CostOf(k))));
                    p.Fact("coins", Loc.T("The first stone"), Loc.F("{0} coins", Coins(k.First)));
                    p.Fact("bag", Loc.T("In your purse"), Loc.F("{0} coins", Coins(purse)));
                    p.Note(Loc.T("You pay the first stone. The rest you and everybody else give bit by bit at its board: with every bit more of it stands."));
                    p.Button("rotate", Loc.T("Turn the front"), c.Turn);
                    if (c.Site != null && c.Wrong is { } wrong) p.Check(false, wrong.Shown);
                    else if (purse < k.First) p.Check(false, Loc.F("The first stone costs {0} coins", Coins(k.First)));
                    else if (!c.Placed) p.Check(true, Loc.T("Point at the ground and click where it is to come."));
                    p.Foot();
                    p.Button("check", Loc.T("Lay the first stone here"), c.Found, look: UiTheme.ButtonLook.Main, enabled: c.Placed && c.Wrong == null && purse >= k.First && !f.Busy);
                }
                p.Foot();
                p.Button("undo", Loc.T("Something else"), () => c.Pick(null));
                return true;
            }
            p.Title(Loc.T("Build together"), Loc.T("Something large for everybody: you say where, and all who like put coins in. It goes up piece by piece, as far as the money goes."));
            foreach (var x in ProjectKinds.All.OrderBy(x => x.Town == null ? 0 : 1))
            {
                if (x.Town != null) p.Section(Loc.F("{0}'s own", WorldLayout.Towns.FirstOrDefault(t => t.Id == x.Town)?.Name));
                var open = f.Commons.Open(x);
                p.Row(x.Icon, Loc.T(x.Name), open != null ? $"{(int)(open.Share * 100)}%" : Loc.F("{0} coins", Coins(f.Commons.CostOf(x))), false, () => c.Pick(x));
            }
            var done = f.Nodes.Where(n => n.P.Finished).ToList();
            if (done.Count > 0) p.Section(Loc.T("Finished"));
            foreach (var n in done) p.Fact(n.P.Kind.Icon, Loc.T(n.P.Kind.Name), n.P.Site.Region == n.P.Kind.Name ? "" : n.P.Site.Region);
            return true;
        }

        /// <summary>A town's own: nobody picks its place; what its line would be, and the button that begins it.</summary>
        void Own(ModePage p, ProjectKind k, int purse)
        {
            p.Fact("coins", Loc.T("It costs in all"), Loc.F("{0} coins", Coins(f.Commons.CostOf(k))));
            p.Fact("coins", Loc.T("The first stone"), Loc.F("{0} coins", Coins(k.First)));
            p.Fact("bag", Loc.T("In your purse"), Loc.F("{0} coins", Coins(purse)));
            if (c.Line is { } l)
            {
                p.Fact("wall", Loc.T("All round the town"), Loc.F("{0} m", (int)l.Length));
                p.Fact("home", Loc.T("Gates and towers"), Loc.F("{0} and {1}", l.Gates.Count(), l.Posts.Count(q => !q.Gate)));
                p.Note(Loc.T("You pay the first stone. The rest you and everybody else give bit by bit at the boards by its gates: it goes up in hundreds of steps."));
                p.Check(true, Loc.T("It keeps clear of every house, plot and field. The gates are never shut."));
            }
            else if (c.Wrong is { } wrong) p.Check(false, wrong.Shown);
            else p.Note(Loc.T("The masons are pacing out where it can run..."));
            if (purse < k.First) p.Check(false, Loc.F("The first stone costs {0} coins", Coins(k.First)));
            p.Foot();
            p.Button("check", Loc.T("Lay the first stone"), c.Found, look: UiTheme.ButtonLook.Main, enabled: c.Line != null && purse >= k.First && !f.Busy);
        }

        IEnumerable<QuickButton> Quick()
        {
            yield return new QuickButton("rotate", Loc.T("Turn the front"), c.Turn);
            if (c.Wrong == null) yield return new QuickButton("check", Loc.T("Lay the first stone here"), c.Found);
            yield return new QuickButton("close", Loc.T("Somewhere else"), () => c.Pick(c.Kind));
        }

        (string, List<PlayerAction>) Keys()
        {
            static PlayerAction K(string key, string what) => PlayerAction.Key(key, Loc.T(what));
            if (c.Kind is not { } k) return (Loc.T("Build together"), new() { K(GameInput.Cancel, "Done") });
            if (f.Commons.Problem(k) != null) return (Loc.T(k.Name), new() { K(GameInput.Cancel, "Something else") });
            if (k.Town != null)
            {
                var own = new List<PlayerAction>();
                if (c.Line != null) own.Add(K(GameInput.Accept, "Lay the first stone"));
                own.Add(K(GameInput.Cancel, "Something else"));
                return (Loc.T(k.Name), own);
            }
            var acts = new List<PlayerAction> { PlayerAction.Key("=" + Loc.T("Click"), Loc.T(c.Placed ? "Put it elsewhere" : "Put it here")), K(GameInput.Rotate, "Turn the front") };
            if (c.Placed && c.Wrong == null) acts.Add(K(GameInput.Accept, "Lay the first stone here"));
            acts.Add(K(GameInput.Cancel, c.Placed ? "Somewhere else" : "Something else"));
            return (Loc.T(k.Name), acts);
        }

        public override void _Process(double delta)
        {
            if (!Visible || !c.Active) return;
            ShowPage();
            var vs = GetViewportRect().Size;
            var (title, acts) = Keys();
            DrawBar(title, acts, c.Site != null ? c.Wrong?.Shown : null, delta, PageRight + 8, vs.X - Hud.Margin);
            ShowQuick(c.Placed && c.Site != null ? c.QuickAt : null, Quick, c.Kind?.Id, vs.X - Hud.Margin);
        }
    }
}
