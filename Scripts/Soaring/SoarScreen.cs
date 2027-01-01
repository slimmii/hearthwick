// Falka's page: on the left the three flights with the farthest anybody came on each, on the right the one picked (how it goes, what it pays, the
// farthest flights, one's own best) and the button that takes one to the edge. Its rows and lines are made once and then told what changed.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Soaring.Model;
using Hearthwick.UI;

namespace Hearthwick.Soaring
{
    public sealed partial class SoarScreen : Control, IPage
    {
        static readonly Color Paper = Color.FromHtml("#fffaf0");
        const int Best = 5;
        public SoaringFeature Feature;
        readonly List<Row> rows = new();
        readonly List<(Label Name, Label Far)> best = new();
        VBoxContainer list, detail;
        Label purse, name, about, how, half, yours, no;
        Button go;
        SoarKind kind = SoarKinds.Gosling;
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
            head.AddChild(UiTheme.Icon("wing", 34, UiTheme.Brown));
            var title = UiTheme.Title(Loc.T("Who flies the farthest?"), 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(Coin(30));
            head.AddChild(purse = UiTheme.Title("0", 26));
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var left = UiTheme.VBox(7);
            left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            left.AddChild(UiTheme.Section(Loc.F("Fly against {0}", SoarKinds.Keeper)));
            left.AddChild(list = UiTheme.VBox(7));
            left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
            left.AddChild(UiTheme.Section(Loc.T("How it goes")));
            left.AddChild(UiTheme.Wrapped(Loc.T("You both leap off here with a racing wing. Steer through the columns of rising air: each one lifts you up, and the higher you are, the farther you get. The flight ends where you land."), 430, 15, UiTheme.Brown));
            body.AddChild(left);
            detail = UiTheme.VBox(9);
            var card = UiTheme.Panel(detail, UiTheme.Box(Paper, UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(480, 0);
            body.AddChild(card);
            col.AddChild(body);

            foreach (var k in SoarKinds.All) rows.Add(new Row(this, k));
            MakeCard();

            var foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("choose"), 14, UiTheme.Brown, GameInput.Forward, GameInput.Back));
            foot.AddChild(UiTheme.KeyHint(Loc.T("fly"), 14, UiTheme.Brown, GameInput.Interact));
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

        public void Select(SoarKind k) { if (k == kind) return; kind = k; Refresh(); }

        void Fly() { if (Feature.Start(kind) is string why) GameWorld.Current.Toast(Loc.T(why)); }

        (int, int, int, string) Now => (Feature.Revision, Feature.Bag?.Revision ?? 0, Array.IndexOf(SoarKinds.All, kind), Feature.Problem(kind));

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Now != shown) Refresh();
            bool ready = opened;
            opened = true;
            if (!ready || GameInput.Typing) return;
            int i = Array.IndexOf(SoarKinds.All, kind);
            if (GameInput.JustPressed(GameInput.Forward)) Select(SoarKinds.All[Math.Max(0, i - 1)]);
            else if (GameInput.JustPressed(GameInput.Back)) Select(SoarKinds.All[Math.Min(SoarKinds.All.Length - 1, i + 1)]);
            else if (GameInput.JustPressed(GameInput.Interact)) Fly();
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

        static string First(SoarKind k) => k == SoarKinds.Eagle ? Loc.T("Win the Falcon's Flight first") : Loc.T("Win the Gosling's Flight first");

        /// <summary>A flight on the list: made once, then told whether it is the one picked, whether it is open and who came the farthest.</summary>
        sealed class Row
        {
            static StyleBox plain, picked;
            readonly SoarKind kind;
            readonly PanelContainer panel;
            readonly TextureRect icon;
            readonly Label best;
            bool on, open;

            public Row(SoarScreen page, SoarKind k)
            {
                kind = k;
                plain ??= UiTheme.Box(Paper, UiTheme.Line, 2, 12, 9, 0);
                picked ??= UiTheme.Box(UiTheme.HoneyLight, UiTheme.Accent, 3, 12, 9, 0);
                var row = UiTheme.HBox(10);
                row.MouseFilter = MouseFilterEnum.Ignore;
                row.AddChild(icon = UiTheme.Icon("lock", 28, UiTheme.Mute));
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

            public void Tell(SoarScreen page)
            {
                bool nowOn = kind == page.kind, nowOpen = page.Feature.Book.Open(kind, page.Feature.Me);
                if (nowOn != on) panel.AddThemeStyleboxOverride("panel", (on = nowOn) ? picked : plain);
                if (nowOpen != open)
                {
                    open = nowOpen;
                    icon.Texture = Icons.Get(open ? "wing" : "lock", 28, open ? kind == SoarKinds.Eagle ? Color.FromHtml("#d99a1e") : UiTheme.Brown : UiTheme.Mute);
                }
                var all = page.Feature.Book.Of(kind.Id);
                best.Text = !open ? First(kind) : all.Count == 0 ? Loc.T("Nobody flew it yet") : Loc.F("Farthest: {0} m, by {1}", all[0].Best, all[0].Name);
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
            half.Text = Loc.F("After {0} of these a day they pay half.", SoarKinds.FullADay);
            detail.AddChild(UiTheme.Section(Loc.T("The farthest flights")));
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
            detail.AddChild(go = UiTheme.Button("wing", Loc.T("To the edge"), Fly, UiTheme.ButtonLook.Main));
        }

        void Tell()
        {
            name.Text = Loc.T(kind.Name);
            about.Text = Loc.T(kind.About);
            how.Text = Loc.F("Every {0} metres are worth a coin. Come down beyond {1}, and you take {2} coins on top.", SoarKinds.PerCoin, SoarKinds.Keeper, kind.Purse);
            half.Visible = Feature.Halved(kind);
            var all = Feature.Book.Of(kind.Id);
            for (int i = 0; i < Best; i++)
            {
                best[i].Name.Text = i < all.Count ? $"{i + 1}.  {all[i].Name}" : $"{i + 1}.  …";
                best[i].Far.Text = i < all.Count ? all[i].Best + " m" : "";
            }
            var mine = Feature.Book.Of(kind.Id, Feature.Me);
            yours.Visible = mine != null;
            if (mine != null) yours.Text = Loc.F("Your best: {0} m. Flown {1} times, won {2}.", mine.Best, mine.Times, mine.Won);
            string why = shown.Item4;
            no.Visible = why != null;
            if (why != null) no.Text = Loc.T(why);
            go.Disabled = why != null;
        }
    }
}
