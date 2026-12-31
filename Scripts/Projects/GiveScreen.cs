// The page of something the towns build together (E at its board): on the left the thing itself as it stands, seen from the front, on the
// right how much is in, what comes next and for how much more, the buttons that give coins, and who gave most. One gives and sees it
// go up beside the page. The fireworks' has "This evening!" for whoever gave something; whoever founded one that is not finished can give
// it up again (asked twice), and everybody gets their coins back.
using System;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Projects.Model;
using Hearthwick.UI;

namespace Hearthwick.Projects
{
    public sealed partial class GiveScreen : Control, IPage
    {
        const int PicW = 400, PicH = 470, Wide = 440;
        public ProjectsFeature Feature;
        public SiteNode With { get; private set; }
        SubViewport view;
        Camera3D eye;
        Label title, about;
        VBoxContainer side;
        HBoxContainer foot;
        int shownRev = -1, shownBag = -1, since;
        ulong opened;
        string note;
        float noteT, round;
        bool sure, aimed;
        (Vector3 At, float High, float Wide, float Yaw) sight;

        static string C(int n) => ProjectsFeature.Count(n);

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);
            var col = UiTheme.VBox(12);
            center.AddChild(UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8)));
            title = UiTheme.Title("", 30);
            col.AddChild(title);
            var body = UiTheme.HBox(18);
            view = new SubViewport { Size = new Vector2I(PicW, PicH), Msaa3D = Viewport.Msaa.Msaa2X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
            AddChild(view);
            view.AddChild(eye = new Camera3D { Fov = 42f, Current = true, Near = 0.2f, Far = 1500f });
            var pic = new TextureRect { Texture = view.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, CustomMinimumSize = new Vector2(PicW, PicH) };
            body.AddChild(UiTheme.Panel(pic, UiTheme.Box(UiTheme.Brown, UiTheme.Brown, 2, 12, 3, 0)));
            var right = UiTheme.VBox(10);
            right.CustomMinimumSize = new Vector2(Wide, 0);
            about = UiTheme.Wrapped("", Wide, 16, UiTheme.Brown);
            right.AddChild(about);
            right.AddChild(side = UiTheme.VBox(10));
            body.AddChild(right);
            col.AddChild(body);
            col.AddChild(foot = UiTheme.HBox(12));
            Visible = false;
        }

        public void Open(SiteNode n)
        {
            With = n;
            note = null; sure = false;
            opened = Engine.GetProcessFrames();
            round = 0f; since = 0; aimed = false;
            title.Text = Loc.T(n.P.Kind.Name);
            about.Text = Loc.T(n.P.Kind.About);
            view.World3D = GameWorld.Current.GetViewport().World3D;
            Visible = true;
            Refresh();
        }

        public void Close() { Visible = false; With = null; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; }

        void Say(string why) { note = why == null ? null : Loc.T(why); noteT = 3.5f; Refresh(); }

        public override void _Process(double delta)
        {
            if (!Visible || !IsInstanceValid(With)) return;
            if (Feature.Revision != shownRev || Feature.Bag?.Revision != shownBag)
            {
                if (!Feature.Busy && Feature.LastWhy is string why && Feature.Revision != shownRev && note == null) { note = Loc.T(why); noteT = 3.5f; }
                Refresh();
            }
            if (noteT > 0f && (noteT -= (float)delta) <= 0f) { note = null; Refresh(); }
            Look((float)delta);
            if (!GameInput.Typing && Engine.GetProcessFrames() > opened + 1 && GameInput.JustPressed(GameInput.Interact)) Feature.Close();
        }

        /// <summary>The picture: from the front, a little to one side, slowly going to and fro. It is drawn every other frame.</summary>
        void Look(float dt)
        {
            round += dt;
            // (along a wall they are at work now here, now there: the picture goes after them)
            var to = With.Sight;
            float ease = aimed ? 1f - Mathf.Exp(-dt * 2.2f) : 1f;
            if (!aimed) sight = to;
            sight = (sight.At.Lerp(to.At, ease), Mathf.Lerp(sight.High, to.High, With is WallNode ? ease : 1f), Mathf.Lerp(sight.Wide, to.Wide, ease), Mathf.LerpAngle(sight.Yaw, to.Yaw, ease));
            aimed = true;
            float high = sight.High, wide = sight.Wide;
            float dist = Mathf.Max(high * 1.15f, wide * 0.85f) + 6f;
            float a = 0.5f + 0.3f * Mathf.Sin(round * 0.12f) + sight.Yaw;
            var mid = sight.At + new Vector3(0, high * 0.47f, 0);
            var at = sight.At + new Vector3(-Mathf.Sin(a) * dist, high * 0.45f + dist * 0.2f, -Mathf.Cos(a) * dist);
            at.Y = Mathf.Max(at.Y, GameWorld.Current.HF.Height(at.X, at.Z) + 1.5f);
            eye.GlobalPosition = at;
            eye.LookAt(mid, Vector3.Up);
            view.RenderTargetUpdateMode = since++ % 2 == 0 ? SubViewport.UpdateMode.Once : SubViewport.UpdateMode.Disabled;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        static Label L(string text, int size, Color? c = null, bool bold = false)
        {
            var l = UiTheme.Label(text, size, c);
            if (bold) l.AddThemeFontOverride("font", UiTheme.Bold);
            return l;
        }

        Control Bar(Project p)
        {
            var box = new Control { CustomMinimumSize = new Vector2(Wide, 34) };
            var back = UiTheme.Panel(new Control(), UiTheme.Box(Color.FromHtml("#e9d9b8"), UiTheme.Brown, 2, 12, 0, 0));
            back.SetAnchorsPreset(LayoutPreset.FullRect);
            box.AddChild(back);
            if (p.Share > 0.004f)
            {
                var fill = UiTheme.Panel(new Control(), UiTheme.Box(p.Finished ? UiTheme.Leaf : Color.FromHtml("#f2b640"), UiTheme.Brown, 2, 12, 0, 0));
                fill.Size = new Vector2(Mathf.Max(26f, Wide * p.Share), 34);
                box.AddChild(fill);
            }
            // (a tick at every milestone)
            if (p.Wall != null) foreach (var m in p.Wall.Milestones) if (m.At < 0.995f) box.AddChild(new ColorRect { Color = new Color(UiTheme.Brown, 0.55f), Position = new Vector2(Wide * m.At - 1f, 5), Size = new Vector2(2, 24), MouseFilter = MouseFilterEnum.Ignore });
            var l = L(p.Finished ? Loc.F("Finished on day {0}", p.Done) : Loc.F("{0} of {1} coins", C(p.Paid), C(p.Cost)), 17, UiTheme.Ink, true);
            l.SetAnchorsPreset(LayoutPreset.FullRect);
            l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center;
            box.AddChild(l);
            return box;
        }

        void Refresh()
        {
            if (!Visible || !IsInstanceValid(With) || Feature.Bag is not { } bag) return;
            shownRev = Feature.Revision; shownBag = bag.Revision;
            var p = With.P;
            UiTheme.Clear(side); UiTheme.Clear(foot);
            side.AddChild(Bar(p));
            bool show = Feature.ShowAt(p) != null;
            if (show) side.AddChild(UiTheme.Wrapped(Loc.T("They are going up right now. Look at the sky!"), Wide, 16));
            else if (!p.Finished)
            {
                if (p.Next is { } next) side.AddChild(UiTheme.Wrapped(Loc.F("Next comes {0}: {1} coins more", next.Piece.Shown, C(next.Coins)), Wide, 16));
                if (p.Ahead is { } far) side.AddChild(UiTheme.Wrapped(Loc.F("The next milestone, in {0} coins: {1}", C(far.Coins), far.Name.Shown), Wide, 15, UiTheme.Brown));
                if (p.Kind.Pot) side.AddChild(UiTheme.Wrapped(Commons.Lit(p) ? Loc.T("They go up this evening at nine!") : p.Left == 0 ? "" : Loc.T("They go up at nine in the evening once the pot is full, or sooner if somebody who gave says so."), Wide, 15, UiTheme.Brown));
                side.AddChild(UiTheme.Section(Loc.F("Give something (you have {0} coins)", C(bag.Coins))));
                var row = UiTheme.HBox(8);
                foreach (int n in new[] { 100, 500, 2000 })
                {
                    int coins = n;
                    var b = UiTheme.Button(null, C(n), () => Say(Feature.Give(With.P, coins)), size: 18, min: new Vector2(92, 44));
                    b.Disabled = bag.Coins < n || p.Left == 0 || Feature.Busy;
                    row.AddChild(b.Called("Give " + n));
                }
                int all = Math.Min(bag.Coins, p.Left);
                var every = UiTheme.Button("coins", p.Left <= bag.Coins ? Loc.F("All of it: {0}", C(all)) : Loc.F("All I have: {0}", C(all)), () => Say(Feature.Give(With.P, all)), size: 16, min: new Vector2(0, 44));
                every.Disabled = all <= 0 || Feature.Busy;
                every.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                row.AddChild(every.Called("Give all"));
                side.AddChild(row);
            }
            if (p.Givers.Count > 0)
            {
                side.AddChild(UiTheme.Section(Loc.T(p.Finished ? "Paid for by" : "Who gave")));
                int k = 0;
                foreach (var g in p.Givers.Take(5))
                {
                    var row = UiTheme.HBox(8);
                    row.AddChild(L($"{++k}.", 16, UiTheme.Brown, true));
                    var who = L(g.Key == bag.Key ? Loc.F("{0} (you)", g.Name) : g.Name, 16, null, g.Key == bag.Key);
                    who.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    who.ClipText = true;
                    row.AddChild(who);
                    row.AddChild(L(C(g.Coins), 16, UiTheme.Brown));
                    side.AddChild(row);
                }
                int mine = p.Givers.FindIndex(g => g.Key == bag.Key);
                if (p.Givers.Count > 5) side.AddChild(L(Loc.F("and {0} more", p.Givers.Count - 5) + (mine >= 5 ? "  ·  " + Loc.F("you: {0}", C(p.Givers[mine].Coins)) : ""), 14, UiTheme.Brown));
            }
            else if (p.Kind.Pot && !show) side.AddChild(UiTheme.Wrapped(Loc.T("The pot is empty: who begins?"), Wide, 15, UiTheme.Brown));
            if (note != null) side.AddChild(UiTheme.Wrapped(note, Wide, 16, UiTheme.Accent));

            foot.AddChild(UiTheme.Button(Loc.T("Close"), () => Feature.Close(), 20, new Vector2(150, 0)));
            foot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            if (Commons.DropProblem(p, bag.Key) == null)
            {
                var drop = UiTheme.Button("trash", sure ? Loc.T("Really give it up?") : Loc.T("Give it up"), () => { if (!sure) { sure = true; Refresh(); return; } sure = false; Say(Feature.Drop(With.P)); }, sure ? UiTheme.ButtonLook.Danger : UiTheme.ButtonLook.Plain, 15);
                drop.TooltipText = Loc.T("Nothing is built, and everybody gets back what they gave");
                foot.AddChild(drop.Called("Give it up"));
            }
            if (p.Kind.Pot && !show && p.Left > 0 && p.GivenBy(bag.Key) > 0)
            {
                string why = Commons.TonightProblem(p, bag.Key);
                var b = UiTheme.Button("rocket", p.Tonight ? Loc.T("Not this evening after all") : Loc.T("This evening!"), () => Say(Feature.Tonight(With.P, !With.P.Tonight)), p.Tonight ? UiTheme.ButtonLook.Plain : UiTheme.ButtonLook.Main, 17);
                b.Disabled = why != null || Feature.Busy;
                b.TooltipText = why != null ? Loc.T(why) + ": " + Loc.F("{0} coins at least", C(Commons.LeastShow)) : Loc.T("They go up at nine with what is in the pot. The more there is, the bigger the show");
                foot.AddChild(b.Called("Tonight"));
            }
        }
    }
}
