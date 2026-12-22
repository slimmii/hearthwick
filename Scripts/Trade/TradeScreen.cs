// A trader's page (E at their wagon): on the left what is in the bag that can be sold, each with what they pay for one now
// and whether that is triple (it is on the notice boards today), double (they want it) or half (they have enough of it); on the right the one picked: its picture,
// how many more they pay double for today, and the buttons: sell one (E), sell them all (Space). Over it the purse, under it
// what this trader is looking for. W / S or a click pick, Esc closes. The player stands still; the game goes on.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Trade.Model;
using Hearthwick.UI;

namespace Hearthwick.Trade
{
    public sealed partial class TradeScreen : Control, IPage
    {
        static readonly Color Line = Color.FromHtml("#e2cfa9"), Paper = Color.FromHtml("#fffaf0"), Pick = Color.FromHtml("#ffe9b8");
        static readonly Color Good = Color.FromHtml("#3f8a3a"), Poor = UiTheme.Mute;

        public TradersFeature Feature;
        public Buyer With { get; private set; }
        public string Selected { get; private set; }
        /// <summary>The coins made since it opened.</summary>
        public int Earned { get; private set; }
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer list, detail;
        PanelContainer card;
        HFlowContainer wants;
        Label title, sub, purse, gain;
        float shownCoins, gainT;
        int shownRev = -1;
        string shownDay;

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
            panel.CustomMinimumSize = new Vector2(860, 0);
            center.AddChild(panel);

            var head = UiTheme.HBox(10);
            title = Bold("", 30);
            head.AddChild(title);
            sub = UiTheme.Label("", 17, UiTheme.Brown);
            sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(sub);
            gain = Bold("", 20, Good);
            gain.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(gain);
            head.AddChild(Coin(30));
            purse = Bold("0", 26);
            head.AddChild(purse);
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(440, 400), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            list = UiTheme.VBox(6);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            // (the bar, when there is one, beside the rows instead of over their prices)
            var rows = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            rows.AddThemeConstantOverride("margin_right", 8);
            rows.AddChild(list);
            scroll.AddChild(rows);
            body.AddChild(scroll);
            detail = UiTheme.VBox(10);
            card = UiTheme.Panel(detail, UiTheme.Box(Paper, Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(380, 0);
            body.AddChild(card);
            col.AddChild(body);

            var wanted = UiTheme.VBox(4);
            wanted.AddChild(Bold(Loc.T("Pays double today for:"), 16, UiTheme.Brown));
            wants = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            wants.AddThemeConstantOverride("h_separation", 14);
            wants.AddThemeConstantOverride("v_separation", 4);
            wanted.AddChild(wants);
            col.AddChild(UiTheme.Panel(wanted, UiTheme.Box(UiTheme.CreamDark, Line, 2, 12, 8, 0)));
            var foot = UiTheme.HBox(16);
            void Hint(string text, params string[] inputs)
            {
                var h = UiTheme.HBox(5);
                foreach (var i in inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), 13));
                h.AddChild(Bold(text, 14, UiTheme.Brown));
                foot.AddChild(h);
            }
            Hint(Loc.T("choose"), GameInput.Forward, GameInput.Back);
            Hint(Loc.T("sell one"), GameInput.Interact);
            Hint(Loc.T("sell them all"), GameInput.Jump);
            Hint(Loc.T("close"), GameInput.Cancel);
            col.AddChild(foot);
            Visible = false;
        }

        static Label Bold(string text, int size, Color? c = null)
        {
            var l = UiTheme.Label(text, size, c);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            return l;
        }

        static CoinIcon Coin(int size) => new() { CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

        TextureRect Picture(string id, float size) => new()
        {
            Texture = pictures.Of(id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(size, size), MouseFilter = MouseFilterEnum.Ignore,
        };

        /// <summary>On a darker ground, as the bag's slots are: pearls are nearly the colour of the paper.</summary>
        static PanelContainer Framed(Control pic, int pad)
        {
            var p = UiTheme.Panel(pic, UiTheme.Box(UiTheme.CreamDark, Line, 0, 10, pad, 0));
            p.MouseFilter = MouseFilterEnum.Ignore;
            return p;
        }

        /// <summary>What they want first, then what is worth most.</summary>
        List<BagEntry> Goods => Market.Goods(Feature.Bag, With.Trader).OrderByDescending(e => Feature.KindOf(With.Trader, BagItems.All.Get(e.Id)) == PriceKind.Triple).ThenByDescending(e => With.Trader.Want(e.Id)).ThenByDescending(e => BagItems.All.Get(e.Id).Price).ToList();

        public void Open(Buyer k)
        {
            With = k;
            Earned = 0;
            gain.Text = "";
            shownCoins = Feature.Bag.Coins;
            Selected = null;
            Visible = true;
            Refresh();
        }

        public void Close() => Visible = false;

        public void Select(string id)
        {
            if (Selected == id || !Goods.Any(e => e.Id == id)) return;
            Selected = id;
            Refresh();
        }

        void Sell(int count)
        {
            if (Selected == null) return;
            var (n, coins) = Feature.Sell(With.Trader, Selected, count);
            if (n == 0) return;
            Earned += coins;
            gain.Text = $"+{coins}";
            gainT = 1.6f;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            // (sold out, a new morning: new prices)
            if (Feature.Bag.Revision != shownRev || Feature.DayKey != shownDay) Refresh();
            // the coins count up into the purse
            shownCoins = Mathf.MoveToward(shownCoins, Feature.Bag.Coins, (float)delta * Mathf.Max(30f, Mathf.Abs(Feature.Bag.Coins - shownCoins) * 5f));
            purse.Text = Mathf.RoundToInt(shownCoins).ToString();
            if (gainT > 0f) { gainT -= (float)delta; gain.Modulate = new Color(1, 1, 1, Mathf.Clamp(gainT * 2f, 0f, 1f)); }
            if (GameInput.Typing) return;
            var goods = Goods;
            int i = goods.FindIndex(e => e.Id == Selected);
            if (goods.Count > 0 && GameInput.JustPressed(GameInput.Forward)) Select(goods[Math.Max(0, i - 1)].Id);
            else if (goods.Count > 0 && GameInput.JustPressed(GameInput.Back)) Select(goods[Math.Min(goods.Count - 1, i + 1)].Id);
            else if (GameInput.JustPressed(GameInput.Interact)) { if (opened) Sell(1); }
            else if (GameInput.JustPressed(GameInput.Jump)) Sell(99);
            opened = true;
        }
        /// <summary>The press that opened the page does not sell.</summary>
        bool opened;

        public override void _Notification(int what)
        {
            if (what == NotificationVisibilityChanged && !Visible) opened = false;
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
            var goods = Goods;
            if (!goods.Any(e => e.Id == Selected)) Selected = goods.FirstOrDefault()?.Id;
            shownRev = Feature.Bag.Revision;
            shownDay = Feature.DayKey;
            title.Text = With.Trader.Name;
            sub.Text = Loc.T(With.Trader.Trade);

            UiTheme.Clear(list);
            foreach (var e in goods) list.AddChild(RowOf(e));
            if (goods.Count == 0)
            {
                var none = UiTheme.Label(Loc.T("There is nothing in your bag to sell.\n\nLook for what glints: in the fields, the woods and the snow, on the beach and the seabed, in the caves and up on the ledges. And a fish you catch, you may keep."), 17, UiTheme.Brown);
                none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                none.CustomMinimumSize = new Vector2(420, 0);
                list.AddChild(none);
            }
            UiTheme.Clear(detail);
            card.Visible = Selected != null;
            if (Selected != null) Detail(Feature.Bag.Get(Selected));

            UiTheme.Clear(wants);
            foreach (var id in With.Trader.Wants)
            {
                var item = BagItems.All.Get(id);
                int more = Market.WantsMore(With.Trader, item, Feature.Sold(With.Trader, id));
                bool urgent = Feature.KindOf(With.Trader, item) == PriceKind.Triple;
                var pic = Picture(id, 44);
                if (more == 0) pic.Modulate = new Color(1, 1, 1, 0.35f);
                var one = UiTheme.HBox(6);
                one.AddChild(pic);
                var says = UiTheme.VBox(-4);
                says.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                says.AddChild(Bold(Loc.T(item.Name), 15, more > 0 ? UiTheme.Ink : Poor));
                says.AddChild(UiTheme.Label(urgent ? Loc.F("{0} more, triple!", more) : more > 0 ? Loc.F("{0} more", more) : Loc.T("enough"), 14, urgent ? UiTheme.Accent : more > 0 ? UiTheme.Brown : Poor));
                one.AddChild(says);
                wants.AddChild(one);
            }
        }

        static Color PriceColor(PriceKind k) => k switch { PriceKind.Triple => UiTheme.Accent, PriceKind.Double => Good, PriceKind.Half => Poor, _ => UiTheme.Ink };

        Control RowOf(BagEntry e)
        {
            var item = BagItems.All.Get(e.Id);
            var kind = Feature.KindOf(With.Trader, item);
            bool on = e.Id == Selected;
            var row = UiTheme.HBox(10);
            row.AddChild(Framed(Picture(e.Id, 50), 2));
            var name = Bold($"{Loc.T(item.Name)}  x{e.Count}", 19);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(name);
            if (kind != PriceKind.Plain) { var tag = UiTheme.Label(Loc.T(kind switch { PriceKind.Triple => "triple", PriceKind.Double => "double", _ => "half" }), 15, PriceColor(kind)); tag.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(tag); }
            row.AddChild(Coin(22));
            var price = Bold(Market.Price(item, kind).ToString(), 20, PriceColor(kind));
            price.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            price.CustomMinimumSize = new Vector2(38, 0);
            row.AddChild(price);
            var p = UiTheme.Panel(row, UiTheme.Box(on ? Pick : Paper, on ? UiTheme.Accent : Line, on ? 3 : 2, 12, 8, 0));
            p.MouseFilter = MouseFilterEnum.Stop;
            p.MouseDefaultCursorShape = CursorShape.PointingHand;
            foreach (var c in row.GetChildren()) if (c is Control k) k.MouseFilter = MouseFilterEnum.Ignore;
            row.MouseFilter = MouseFilterEnum.Ignore;
            string id = e.Id;
            p.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
            return p;
        }

        void Detail(BagEntry e)
        {
            var t = With.Trader;
            var item = BagItems.All.Get(e.Id);
            int sold = Feature.Sold(t, e.Id);
            var kind = Feature.KindOf(t, item);
            var pic = Picture(e.Id, 190);
            detail.AddChild(Framed(pic, 4));
            detail.AddChild(Bold(Loc.T(item.Name), 24));
            string why = kind switch
            {
                PriceKind.Triple => Loc.F("{0} is out of this, and pays triple for {1} more today.", t.Name, Market.WantsMore(t, item, sold)),
                PriceKind.Double => Loc.F("{0} wants this, and pays double for {1} more today.", t.Name, Market.WantsMore(t, item, sold)),
                PriceKind.Half when t.Want(e.Id) => Loc.F("{0} has enough for today. Tomorrow it fetches double again.", t.Name),
                PriceKind.Half => Loc.T("There is plenty of this round here, so it fetches half."),
                _ => Loc.T("The usual price."),
            };
            var about = UiTheme.Label(why, 16, UiTheme.Ink);
            about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            about.CustomMinimumSize = new Vector2(320, 48);
            detail.AddChild(about);
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            detail.AddChild(UiTheme.Button("", Loc.F("Sell one: {0} coins", Market.Price(item, kind)), () => Sell(1)));
            detail.AddChild(UiTheme.Button("", Loc.F("Sell all {0}: {1} coins", e.Count, Feature.Total(t, item, e.Count)), () => Sell(99), UiTheme.ButtonLook.Main));
        }
    }
}
