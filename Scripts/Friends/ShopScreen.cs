// A town shop's page (E at the stall: ShopsFeature.cs): on the left its six gifts and its three herbs (Cooking/), each with what it
// costs and how many are in the bag; on the right the one picked: its picture, what kind of thing it is and who would like it (or
// what it does in a dish), and the button to buy one (E). Over it the purse; under it that the other gift of each kind is sold in another town. W / S or a click
// pick, Esc closes. The player stands still; the game goes on.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Cooking;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Friends.Model;
using Hearthwick.UI;

namespace Hearthwick.Friends
{
    public sealed partial class ShopScreen : Control, IPage
    {
        static readonly Color Line = Color.FromHtml("#e2cfa9"), Paper = Color.FromHtml("#fffaf0"), Pick = Color.FromHtml("#ffe9b8");
        static readonly Color Spent = UiTheme.Accent, Poor = UiTheme.Mute;

        public ShopsFeature Feature;
        public ShopKeeper With { get; private set; }
        public string Selected { get; private set; }
        /// <summary>How many were bought since it opened.</summary>
        public int Bought { get; private set; }
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer list, detail;
        PanelContainer card;
        Label title, sub, purse, loss;
        float shownCoins, lossT;
        int shownRev = -1;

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
            loss = Bold("", 20, Spent);
            loss.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(loss);
            head.AddChild(Coin(30));
            purse = Bold("0", 26);
            head.AddChild(purse);
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(440, 540), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            list = UiTheme.VBox(5);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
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

            var note = UiTheme.Label(Loc.F("Every kind of gift comes in two: this shop sells one of each, and the next town's shop the other. Give them to the villagers and to the people in your houses (R): each loves one kind of thing, likes another and doesn't care for a third. The herbs are for cooking, at any fire that burns ({0}); the next town has other ones.", PlayerAction.CapText(Recipes.Action)), 15, UiTheme.Brown);
            note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            note.CustomMinimumSize = new Vector2(800, 0);
            col.AddChild(UiTheme.Panel(note, UiTheme.Box(UiTheme.CreamDark, Line, 2, 12, 8, 0)));
            var foot = UiTheme.HBox(16);
            void Hint(string text, params string[] inputs)
            {
                var h = UiTheme.HBox(5);
                foreach (var i in inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), 13));
                h.AddChild(Bold(text, 14, UiTheme.Brown));
                foot.AddChild(h);
            }
            Hint(Loc.T("choose"), GameInput.Forward, GameInput.Back);
            Hint(Loc.T("buy one"), GameInput.Interact);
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

        static PanelContainer Framed(Control pic, int pad)
        {
            var p = UiTheme.Panel(pic, UiTheme.Box(UiTheme.CreamDark, Line, 0, 10, pad, 0));
            p.MouseFilter = MouseFilterEnum.Ignore;
            return p;
        }

        string[] Wares => With.Spot.Wares;

        public void Open(ShopKeeper k)
        {
            With = k;
            Bought = 0;
            loss.Text = "";
            shownCoins = Feature.Bag.Coins;
            Selected = Wares.FirstOrDefault();
            Visible = true;
            Refresh();
        }

        public void Close() => Visible = false;

        public void Select(string id)
        {
            if (Selected == id || !Wares.Contains(id)) return;
            Selected = id;
            Refresh();
        }

        void Buy()
        {
            if (Selected == null) return;
            int n = Feature.Buy(With, Selected);
            if (n == 0) return;
            Bought += n;
            loss.Text = $"-{n * BagItems.All.Get(Selected).Cost}";
            lossT = 1.6f;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Feature.Bag.Revision != shownRev) Refresh();
            shownCoins = Mathf.MoveToward(shownCoins, Feature.Bag.Coins, (float)delta * Mathf.Max(30f, Mathf.Abs(Feature.Bag.Coins - shownCoins) * 5f));
            purse.Text = Mathf.RoundToInt(shownCoins).ToString();
            if (lossT > 0f) { lossT -= (float)delta; loss.Modulate = new Color(1, 1, 1, Mathf.Clamp(lossT * 2f, 0f, 1f)); }
            if (GameInput.Typing) return;
            int i = Array.IndexOf(Wares, Selected);
            if (GameInput.JustPressed(GameInput.Forward)) Select(Wares[Math.Max(0, i - 1)]);
            else if (GameInput.JustPressed(GameInput.Back)) Select(Wares[Math.Min(Wares.Length - 1, i + 1)]);
            else if (GameInput.JustPressed(GameInput.Interact)) { if (opened) Buy(); }
            opened = true;
        }
        /// <summary>The press that opened the page does not buy.</summary>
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
            shownRev = Feature.Bag.Revision;
            title.Text = Loc.F("{0}'s gifts and herbs", With.Spot.Name);
            sub.Text = With.Spot.Town.Name;
            UiTheme.Clear(list);
            bool herbs = false;
            foreach (var id in Wares)
            {
                bool herb = Recipes.Herbs.Has(id);
                if (herb != herbs || id == Wares[0]) list.AddChild(UiTheme.Section(herb ? Loc.T("Herbs to cook with") : Loc.T("Gifts")));
                herbs = herb;
                list.AddChild(RowOf(BagItems.All.Get(id)));
            }
            UiTheme.Clear(detail);
            card.Visible = Selected != null;
            if (Selected != null) Detail(BagItems.All.Get(Selected));
        }

        Control RowOf(BagItem item)
        {
            bool on = item.Id == Selected, can = Feature.Problem(item.Id) == null;
            var row = UiTheme.HBox(10);
            row.AddChild(Framed(Picture(item.Id, 38), 2));
            var names = UiTheme.VBox(-4);
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            names.AddChild(Bold(Loc.T(item.Name), 18, can ? UiTheme.Ink : Poor));
            int have = Feature.Bag.Count(item.Id);
            names.AddChild(UiTheme.Label(have > 0 ? Loc.F("{0} in your bag", have) : Recipes.Herbs.Get(item.Id) is Herb h ? Loc.T(Meals.Called(h.Boost)) : Gifts.KindOf(item) is GiftKind kind ? Loc.T(Gifts.Called(kind)) : "", 14, UiTheme.Brown));
            row.AddChild(names);
            row.AddChild(Coin(22));
            var price = Bold(item.Cost.ToString(), 20, can ? UiTheme.Ink : Poor);
            price.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            price.CustomMinimumSize = new Vector2(44, 0);
            row.AddChild(price);
            var p = UiTheme.Panel(row, UiTheme.Box(on ? Pick : Paper, on ? UiTheme.Accent : Line, on ? 3 : 2, 12, 3, 0));
            p.MouseFilter = MouseFilterEnum.Stop;
            p.MouseDefaultCursorShape = CursorShape.PointingHand;
            foreach (var c in row.GetChildren()) if (c is Control k) k.MouseFilter = MouseFilterEnum.Ignore;
            row.MouseFilter = MouseFilterEnum.Ignore;
            string id = item.Id;
            p.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
            return p;
        }

        void Detail(BagItem item)
        {
            detail.AddChild(Framed(Picture(item.Id, 230), 4));
            detail.AddChild(Bold(Loc.T(item.Name), 24));
            var about = UiTheme.Label(Loc.T(item.About), 16, UiTheme.Ink);
            about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            about.CustomMinimumSize = new Vector2(330, 48);
            detail.AddChild(about);
            if (Recipes.Herbs.Get(item.Id) is Herb leaf) detail.AddChild(BoostChips.Line(leaf.Boost, 0, 340, 16));
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            string why = Feature.Problem(item.Id);
            if (why != null)
            {
                var no = Bold(Loc.T(why), 15, UiTheme.Accent);
                no.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                detail.AddChild(no);
            }
            var buy = UiTheme.Button("bag", Loc.F("Buy one: {0} coins", item.Cost), Buy, UiTheme.ButtonLook.Main);
            buy.Disabled = why != null;
            detail.AddChild(buy);
        }
    }
}
