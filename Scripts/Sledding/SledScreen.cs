// Signe's page: on the left the three races with the fastest anybody came down each, on the right the one picked (how it goes, what it pays, the best times, one's
// own) and the button that gets one to the start, or along in the race that is about to leave. Its rows and lines are made once and then told what changed.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Records.Model;
using Hearthwick.Sledding.Model;
using Hearthwick.UI;

namespace Hearthwick.Sledding
{
    public sealed partial class SledScreen : Control, IPage
    {
        static readonly Color Paper = Color.FromHtml("#fffaf0");
        const int Best = 5;
        public SleddingFeature Feature;
        readonly List<Row> rows = new();
        readonly List<(Label Name, Label Time)> best = new();
        VBoxContainer list, detail;
        Label purse, name, about, how, half, yours, no;
        Button off;
        SledKind kind = SledKinds.Mitten;
        (int, int, int, string) shown;
        bool opened;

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
            var panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8));
            panel.CustomMinimumSize = new Vector2(980, 0);
            center.AddChild(panel);

            var head = UiTheme.HBox(10);
            head.AddChild(UiTheme.Icon("sled", 34, UiTheme.Brown));
            var title = UiTheme.Title(Loc.T("Who is down first?"), 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(Coin(30));
            head.AddChild(purse = UiTheme.Title("0", 26));
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var left = UiTheme.VBox(7);
            left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            left.AddChild(UiTheme.Section(Loc.T("The races")));
            left.AddChild(list = UiTheme.VBox(7));
            left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
            left.AddChild(UiTheme.Section(Loc.T("How it goes")));
            left.AddChild(UiTheme.Wrapped(Loc.F("{0} brings you to the start, and you all go down together: {1} and {2} always ride along, and so does whoever stands by and joins. Steer with left and right, lie flat with forward, brake with back. Every pair of flags you go between gives you a push.", SledKinds.Keeper, SledKinds.Riders[0], SledKinds.Riders[1]), 430, 15, UiTheme.Brown));
            body.AddChild(left);
            detail = UiTheme.VBox(9);
            var card = UiTheme.Panel(detail, UiTheme.Box(Paper, UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(480, 0);
            body.AddChild(card);
            col.AddChild(body);

            foreach (var k in SledKinds.All) rows.Add(new Row(this, k));
            MakeCard();

            var foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("choose"), 14, UiTheme.Brown, GameInput.Forward, GameInput.Back));
            foot.AddChild(UiTheme.KeyHint(Loc.T("go"), 14, UiTheme.Brown, GameInput.Interact));
            foot.AddChild(UiTheme.KeyHint(Loc.T("close"), 14, UiTheme.Brown, GameInput.Cancel));
            col.AddChild(foot);
            Visible = false;
        }

        static CoinIcon Coin(int size) => new() { CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

        public void Open()
        {
            opened = false;
            Visible = true;
            Refresh();
        }
        public void Close() => Visible = false;

        public void Select(SledKind k) { if (k == kind) return; kind = k; Refresh(); }

        void Go()
        {
            if (Feature.InWaiting) { Feature.GiveUp(); return; }
            if (Feature.Start(kind) is string why) GameWorld.Current.Toast(Loc.T(why));
        }

        (int, int, int, string) Now => (Feature.Revision, Feature.Bag?.Revision ?? 0, Array.IndexOf(SledKinds.All, kind), Feature.Problem() ?? (Feature.Waiting is { } w && w.Kind != kind ? Loc.N("A race is about to start: join that one") : null));

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Now != shown) Refresh();
            bool ready = opened;
            opened = true;
            if (!ready || GameInput.Typing) return;
            int i = Array.IndexOf(SledKinds.All, kind);
            if (GameInput.JustPressed(GameInput.Forward)) Select(SledKinds.All[Math.Max(0, i - 1)]);
            else if (GameInput.JustPressed(GameInput.Back)) Select(SledKinds.All[Math.Min(SledKinds.All.Length - 1, i + 1)]);
            else if (GameInput.JustPressed(GameInput.Interact)) Go();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        void Refresh()
        {
            if (!Visible) return;
            shown = Now;
            purse.Text = (Feature.Bag?.Coins ?? 0).ToString();
            foreach (var r in rows) r.Tell(this);
            Tell();
        }

        /// <summary>A race on the list: made once, then told whether it is the one picked, whether it waits for who comes along, and who was the fastest.</summary>
        sealed class Row
        {
            static StyleBox plain, picked;
            readonly SledKind kind;
            readonly PanelContainer panel;
            readonly Label best;
            bool on;

            public Row(SledScreen page, SledKind k)
            {
                kind = k;
                plain ??= UiTheme.Box(Paper, UiTheme.Line, 2, 12, 9, 0);
                picked ??= UiTheme.Box(UiTheme.HoneyLight, UiTheme.Accent, 3, 12, 9, 0);
                var row = UiTheme.HBox(10);
                row.MouseFilter = MouseFilterEnum.Ignore;
                row.AddChild(UiTheme.Icon("sled", 28, k == SledKinds.Icicle ? Color.FromHtml("#3f8fc4") : k == SledKinds.Fox ? Color.FromHtml("#d9743a") : UiTheme.Brown));
                var words = UiTheme.VBox(-2);
                words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                words.AddChild(UiTheme.Title(Loc.T(k.Name), 19));
                words.AddChild(best = UiTheme.Label("", 14, UiTheme.Brown));
                row.AddChild(words);
                var n = UiTheme.Title("+" + k.Purse, 20);
                n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(n);
                row.AddChild(Coin(22));
                foreach (var c in row.GetChildren()) if (c is Control x) x.MouseFilter = MouseFilterEnum.Ignore;
                panel = UiTheme.Panel(row, plain).Called(k.Name);
                panel.MouseFilter = MouseFilterEnum.Stop;
                panel.MouseDefaultCursorShape = CursorShape.PointingHand;
                panel.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) page.Select(k); };
                page.list.AddChild(panel);
            }

            public void Tell(SledScreen page)
            {
                bool nowOn = kind == page.kind;
                if (nowOn != on) panel.AddThemeStyleboxOverride("panel", (on = nowOn) ? picked : plain);
                var all = page.Feature.Book.Of(kind.Id);
                best.Text = page.Feature.Waiting is { } w && w.Kind == kind ? Loc.F("About to start: {0}", string.Join(", ", w.Meet.Riders.Where(r => !r.Gone).Select(r => r.Name))) : all.Count == 0 ? Loc.T("Nobody raced it yet") : Loc.F("Fastest: {0}, by {1}", RecordBook.Clock(all[0].Best), all[0].Name);
            }
        }

        void MakeCard()
        {
            Label Say(int size, Color c, bool bold = false)
            {
                var l = UiTheme.Wrapped("", 448, size, c);
                if (bold) l.AddThemeFontOverride("font", UiTheme.Bold);
                detail.AddChild(l);
                return l;
            }
            detail.AddChild(name = UiTheme.Title("", 22));
            about = Say(16, UiTheme.Ink);
            how = Say(15, UiTheme.Brown);
            half = Say(14, UiTheme.Brown);
            half.Text = Loc.F("After {0} of these a day they pay half.", SledKinds.FullADay);
            detail.AddChild(UiTheme.Section(Loc.T("The fastest sleds")));
            for (int i = 0; i < Best; i++)
            {
                var row = UiTheme.HBox(8);
                var n = UiTheme.Label("", 16, UiTheme.Ink);
                n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                row.AddChild(n);
                var far = UiTheme.Label("", 16, UiTheme.Brown);
                row.AddChild(far);
                detail.AddChild(row);
                best.Add((n, far));
            }
            yours = Say(15, UiTheme.Brown);
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            no = Say(15, UiTheme.Accent, bold: true);
            detail.AddChild(off = UiTheme.Button("sled", Loc.T("To the start"), Go, UiTheme.ButtonLook.Main));
        }

        void Tell()
        {
            name.Text = Loc.T(kind.Name);
            about.Text = Loc.T(kind.About);
            how.Text = Loc.F("Every pair of flags is worth a coin. Who is down first takes {0} coins on top, the second {1}.", kind.Purse, kind.Purse / 2);
            half.Visible = Feature.Halved(kind);
            var all = Feature.Book.Of(kind.Id);
            for (int i = 0; i < Best; i++)
            {
                best[i].Name.Text = i < all.Count ? $"{i + 1}.  {all[i].Name}" : $"{i + 1}.  …";
                best[i].Time.Text = i < all.Count ? RecordBook.Clock(all[i].Best) : "";
            }
            var mine = Feature.Book.Of(kind.Id, Feature.Me, out int at);
            yours.Visible = mine != null;
            if (mine != null) yours.Text = Loc.F("Your best: {0}, place {1}. Raced {2} times.", RecordBook.Clock(mine.Best), at, mine.Times);
            string why = shown.Item4;
            no.Visible = why != null;
            if (why != null) no.Text = Loc.T(why);
            off.Disabled = why != null;
            off.Text = Loc.T(Feature.InWaiting && Feature.Waiting.Kind == kind ? Loc.N("Stay here after all") : Feature.Waiting?.Kind == kind ? Loc.N("Sled along") : Loc.N("To the start"));
        }
    }
}
