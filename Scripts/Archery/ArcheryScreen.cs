// Robyn's page (E by her booth: ArcheryFeature.Place.cs): on the left the rounds one can shoot, each with its wind, its purse and the best anybody
// did; on the right the one picked: how it goes, what the rings are worth and the button to begin (E); under it what she sells: a bow with nine
// arrows, and more arrows. W / S or a click pick, Esc closes.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Archery
{
    public sealed partial class ArcheryScreen : Control, IPage
    {
        static readonly Color Paper = Color.FromHtml("#fffaf0");
        public ArcheryFeature Feature;
        ArcheryKind kind = ArcheryKinds.Hazel;
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer list, detail;
        Label purse;
        bool opened;
        (int, int, int, string) shown;
        // (the rows and the card on the right are made once and told what changed, as the shop's page is)
        readonly List<Row> rows = new();
        Label name, about, how, half, yours, no;
        Button go;
        Ware bow, arrows;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            AddChild(pictures);
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);
            var col = UiTheme.VBox(12);
            var panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8));
            panel.CustomMinimumSize = new Vector2(1000, 0);
            center.AddChild(panel);

            var head = UiTheme.HBox(10);
            head.AddChild(UiTheme.Icon("target", 34, UiTheme.Brown));
            var title = UiTheme.Title(Loc.T("The archery range"), 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(Coin(30));
            head.AddChild(purse = UiTheme.Title("0", 26));
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var left = UiTheme.VBox(7);
            left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            left.AddChild(UiTheme.Section(Loc.T("Shoot a round")));
            left.AddChild(list = UiTheme.VBox(7));
            body.AddChild(left);
            detail = UiTheme.VBox(9);
            var card = UiTheme.Panel(detail, UiTheme.Box(Paper, UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(500, 0);
            body.AddChild(card);
            col.AddChild(body);

            foreach (var k in ArcheryKinds.All) rows.Add(new Row(this, k));
            MakeCard();

            var foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("choose"), 14, UiTheme.Brown, GameInput.Forward, GameInput.Back));
            foot.AddChild(UiTheme.KeyHint(Loc.T("shoot, or buy a bow"), 14, UiTheme.Brown, GameInput.Interact));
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

        public void Select(ArcheryKind k) { if (k == kind) return; kind = k; Refresh(); }

        void Shoot() { if (Feature.Start(kind) is string why) GameWorld.Current.Toast(Loc.T(why)); }
        void Buy(string id) { if (Feature.Buy(id) is string why) GameWorld.Current.Toast(Loc.T(why)); else Refresh(); }

        (int, int, int, string) Now => (Feature.Revision, Feature.Bag?.Revision ?? 0, Array.IndexOf(ArcheryKinds.All, kind), Feature.Problem(kind));

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Now != shown) Refresh();
            bool ready = opened;
            opened = true;
            if (!ready || GameInput.Typing) return;
            int i = Array.IndexOf(ArcheryKinds.All, kind);
            if (GameInput.JustPressed(GameInput.Forward)) Select(ArcheryKinds.All[Math.Max(0, i - 1)]);
            else if (GameInput.JustPressed(GameInput.Back)) Select(ArcheryKinds.All[Math.Min(ArcheryKinds.All.Length - 1, i + 1)]);
            else if (GameInput.JustPressed(GameInput.Interact)) { if (Feature.HasBow) Shoot(); else Buy(BagItems.Bow); }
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

        /// <summary>The pictures of what she sells, one at a time, before the page is asked for; false when they are there.</summary>
        public bool Prepare()
        {
            foreach (var w in new[] { bow, arrows })
                if (!pictures.Has(w.Id)) { w.Picture.Texture = pictures.Of(w.Id); return true; }
            return false;
        }

        /// <summary>A round on the list: made once, then told whether it is the one picked, whether it is open and who is best at it.</summary>
        sealed class Row
        {
            static StyleBox plain, picked;
            readonly ArcheryKind kind;
            readonly PanelContainer panel;
            readonly TextureRect icon;
            readonly Label best;
            bool on, open;

            public Row(ArcheryScreen page, ArcheryKind k)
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
                if (k.Purse > 0)
                {
                    var n = UiTheme.Title("+" + k.Purse, 20);
                    n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    row.AddChild(n);
                    row.AddChild(Coin(22));
                }
                foreach (var c in row.GetChildren()) if (c is Control x) x.MouseFilter = MouseFilterEnum.Ignore;
                panel = UiTheme.Panel(row, plain).Called(k.Name);
                panel.MouseFilter = MouseFilterEnum.Stop;
                panel.MouseDefaultCursorShape = CursorShape.PointingHand;
                panel.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) page.Select(k); };
                page.list.AddChild(panel);
            }

            public void Tell(ArcheryScreen page)
            {
                bool nowOn = kind == page.kind, nowOpen = page.Feature.Book.Open(kind, page.Feature.Me);
                if (nowOn != on) panel.AddThemeStyleboxOverride("panel", (on = nowOn) ? picked : plain);
                if (nowOpen != open)
                {
                    open = nowOpen;
                    icon.Texture = Icons.Get(open ? kind == ArcheryKinds.Practice ? "target" : "trophy" : "lock", 28, open ? kind == ArcheryKinds.Master ? Color.FromHtml("#d99a1e") : UiTheme.Brown : UiTheme.Mute);
                }
                var all = page.Feature.Book.Of(kind.Id);
                best.Text = kind.Purse <= 0 ? Loc.T("Pays nothing, costs nothing") : !open ? Loc.T(kind == ArcheryKinds.Master ? "Win the Forest Round first" : "Win the Hazel Round first") : all.Count == 0 ? Loc.T("Nobody shot it yet") : Loc.F("Best: {0}, by {1}", all[0].Best, all[0].Name);
            }
        }

        /// <summary>The target, and what its rings are worth.</summary>
        static Control Rings()
        {
            var hold = new Control { CustomMinimumSize = new Vector2(468, 132), MouseFilter = MouseFilterEnum.Ignore };
            static TextureRect Put(Texture2D t, Vector2 middle, float size) => new()
            {
                Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore,
                Position = middle - new Vector2(size, size) * 0.5f, Size = new Vector2(size, size),
            };
            hold.AddChild(Put(ArcheryDots.Face(132), new Vector2(66, 66), 132));
            for (int i = 0; i < Target.Rings; i++) hold.AddChild(Put(ArcheryDots.Of(i + 1, 36), new Vector2(172 + i * 58, 40), 36));
            for (int i = 0; i < Target.Rings; i++)
            {
                var one = UiTheme.HBox(3);
                one.Position = new Vector2(172 + i * 58 - 20, 64);
                one.AddChild(UiTheme.Title((i + 1).ToString(), 20));
                one.AddChild(Coin(18));
                hold.AddChild(one);
            }
            var l = UiTheme.Label(Loc.T("for every arrow that hits"), 14, UiTheme.Brown);
            l.Position = new Vector2(154, 98);
            hold.AddChild(l);
            return hold;
        }

        void MakeCard()
        {
            Label Say(int size, Color c, bool bold = false)
            {
                var l = UiTheme.Wrapped("", 468, size, c);
                if (bold) l.AddThemeFontOverride("font", UiTheme.Bold);
                detail.AddChild(l);
                return l;
            }
            detail.AddChild(name = UiTheme.Title("", 22));
            about = Say(16, UiTheme.Ink);
            detail.AddChild(Rings());
            how = Say(15, UiTheme.Brown);
            half = Say(14, UiTheme.Brown);
            half.Text = Loc.F("After {0} of these a day they pay half.", ArcheryKinds.FullADay);
            yours = Say(15, UiTheme.Brown);
            no = Say(15, UiTheme.Accent, bold: true);
            detail.AddChild(go = UiTheme.Button("target", Loc.T("To the line"), Shoot, UiTheme.ButtonLook.Main));
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            detail.AddChild(UiTheme.Section(Loc.T("In the booth")));
            detail.AddChild((bow = new Ware(this, BagItems.Bow, Loc.T("A longbow"), true)).Box);
            detail.AddChild((arrows = new Ware(this, BagItems.Arrow, Loc.F("{0} arrows", ArcheryKinds.Sheaf), false)).Box);
        }

        void Tell()
        {
            name.Text = Loc.T(kind.Name);
            about.Text = Loc.T(kind.About);
            how.Text = kind.Purse <= 0 ? Loc.F("Three arrows each at {0}, {1} and {2} metres.", ArcherySpot.Distances[0], ArcherySpot.Distances[1], ArcherySpot.Distances[2])
                : Loc.F("Three arrows each at {0}, {1} and {2} metres, against {3} and {4}. What you hit you keep; whoever hits the most takes {5} coins on top.", ArcherySpot.Distances[0], ArcherySpot.Distances[1], ArcherySpot.Distances[2], ArcheryKinds.Rivals[0], ArcheryKinds.Rivals[1], kind.Purse);
            half.Visible = Feature.Halved(kind);
            var mine = kind.Purse > 0 ? Feature.Book.Of(kind.Id, Feature.Me) : null;
            yours.Visible = mine != null;
            if (mine != null) yours.Text = Loc.F("Your best: {0} coins. Shot {1} times, won {2}.", mine.Best, mine.Times, mine.Won);
            bool has = Feature.HasBow;
            string why = shown.Item4;
            no.Visible = has && why != null;
            if (no.Visible) no.Text = Loc.T(why);
            go.Visible = has;
            go.Disabled = why != null;
            bow.Box.Visible = !has;
            if (!has) bow.Tell(this, Loc.F("with {0} arrows; yours for good", ArcheryKinds.Sheaf));
            arrows.Tell(this, Loc.F("you have {0}; only those that miss are gone", Feature.ArrowsLeft));
        }

        /// <summary>Something she sells: its picture, what there is to say about it and the button.</summary>
        sealed class Ware
        {
            public readonly string Id;
            public readonly Control Box;
            public readonly TextureRect Picture;
            readonly Label about;
            readonly Button buy;

            public Ware(ArcheryScreen page, string id, string name, bool main)
            {
                Id = id;
                var row = UiTheme.HBox(10);
                var frame = UiTheme.Framed(null, 58, true);
                Picture = (TextureRect)frame.GetChild(0);
                row.AddChild(frame);
                var words = UiTheme.VBox(-2);
                words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                words.AddChild(UiTheme.Title(name, 18));
                words.AddChild(about = UiTheme.Wrapped("", 240, 14, UiTheme.Brown));
                row.AddChild(words);
                buy = UiTheme.Button("coins", Loc.F("Buy for {0}", ArcheryFeature.CostOf(id)), () => page.Buy(id), main ? UiTheme.ButtonLook.Main : UiTheme.ButtonLook.Plain).Called("Buy " + id);
                buy.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(buy);
                Box = row;
            }

            public void Tell(ArcheryScreen page, string what)
            {
                Picture.Texture ??= page.pictures.Of(Id);
                string no = page.Feature.NoSale(Id);
                about.Text = no != null && (Id != BagItems.Arrow || page.Feature.HasBow) ? Loc.T(no) : what;
                buy.Disabled = no != null;
            }
        }
    }
}
