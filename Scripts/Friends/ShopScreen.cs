// A town shop's page (E at the stall: ShopsFeature.cs): on the left its six gifts, its three herbs (Cooking/), glass bottles (Springs/) and the next bigger bag than one has, each with what it
// costs and how many are in the bag; on the right the one picked: its picture, what kind of thing it is and who would like it (or
// what it does in a dish), and the button to buy one (E). Over it the purse; under it that the other gift of each kind is sold in another town. W / S or a click
// pick, Esc closes. The player stands still; the game goes on.
// The rows are made once for what a shop sells and from then on only told what changed (Row), the pictures while one walks up (Prepare): a page
// put together anew at every press was hundreds of meshes to the renderer.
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
        ScrollContainer scroll;
        Control head, note, foot;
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

            head = UiTheme.HBox(10);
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
            scroll = new ScrollContainer { CustomMinimumSize = new Vector2(440, 590), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            list = UiTheme.VBox(5);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var edge = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            edge.AddThemeConstantOverride("margin_right", 8);
            edge.AddChild(list);
            scroll.AddChild(edge);
            body.AddChild(scroll);
            detail = UiTheme.VBox(10);
            card = UiTheme.Panel(detail, UiTheme.Box(Paper, Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(380, 0);
            body.AddChild(card);
            col.AddChild(body);

            var words = UiTheme.Label(Loc.F("Every kind of gift comes in two: this shop sells one of each, and the next town's shop the other. Give them to the villagers and to the people in your houses (R): each loves one kind of thing, likes another and doesn't care for a third. The herbs are for cooking, at any fire that burns ({0}); the next town has other ones.", PlayerAction.CapText(Recipes.Action)), 15, UiTheme.Brown);
            words.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            words.CustomMinimumSize = new Vector2(800, 0);
            col.AddChild(note = UiTheme.Panel(words, UiTheme.Box(UiTheme.CreamDark, Line, 2, 12, 8, 0)));
            foot = UiTheme.HBox(16);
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
            Resized += Refresh;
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

        string[] Wares => Feature.WaresOf(With);

        /// <summary>A bit of this shop's page, made before it is asked for: a picture, or a row; false when all is there.</summary>
        public bool Prepare(ShopKeeper k)
        {
            var wares = Feature.WaresOf(k);
            foreach (var id in wares)
                if (!pictures.Has(id)) { pictures.Of(id); return true; }
            List(wares);
            if (rows.Count == listed.Length) return false;
            NextRow();
            return true;
        }

        /// <summary>What the rows are of: begins them anew when that is something else.</summary>
        void List(string[] wares)
        {
            if (wares.AsSpan().SequenceEqual(listed)) return;
            listed = wares;
            rows.Clear();
            UiTheme.Clear(list);
        }

        void NextRow()
        {
            static string Part(string id) => BagSizes.Get(id) != null ? Loc.T("A bigger bag") : Recipes.Herbs.Has(id) ? Loc.T("Herbs to cook with") : id == BagItems.GlassBottle ? Loc.T("Handy things") : Loc.T("Gifts");
            int i = rows.Count;
            string part = Part(listed[i]);
            if (i == 0 || part != Part(listed[i - 1])) list.AddChild(UiTheme.Section(part));
            rows.Add(new Row(this, ShopsFeature.Ware(listed[i])));
        }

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
            loss.Text = $"-{n * ShopsFeature.Ware(Selected).Cost}";
            lossT = 1.6f;
            // (that bag is on one's back now: the next one up is a choice of its own)
            if (!Wares.Contains(Selected)) Selected = Wares[0];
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

        /// <summary>A small window, or a large interface: no room for the note on gifts, and a smaller picture.</summary>
        bool Low => GetViewportRect().Size.Y < 850f;

        void Refresh()
        {
            if (!Visible || With == null) return;
            note.Visible = !Low;
            float rest = head.GetCombinedMinimumSize().Y + foot.GetCombinedMinimumSize().Y + (Low ? 0f : note.GetCombinedMinimumSize().Y + 12f) + 24f + 42f + 2 * Hud.Margin;
            scroll.CustomMinimumSize = new Vector2(440, Mathf.Clamp(GetViewportRect().Size.Y - rest, 200f, 590f));
            shownRev = Feature.Bag.Revision;
            title.Text = Loc.F("{0}'s gifts and herbs", With.Spot.Name);
            sub.Text = With.Spot.Town.Name;
            List(Wares);
            while (rows.Count < listed.Length) NextRow();
            foreach (var r in rows) r.Tell(this);
            if (rows.Find(r => r.Item.Id == Selected)?.Panel is Control row) Callable.From(() => { if (IsInstanceValid(row) && row.IsInsideTree()) scroll.EnsureControlVisible(row); }).CallDeferred();
            var now = (Selected, Low, Selected == null ? null : Feature.Problem(Selected), Feature.Bag.Size);
            if (now == detailed) return;
            detailed = now;
            UiTheme.Clear(detail);
            card.Visible = Selected != null;
            if (Selected != null) Detail(ShopsFeature.Ware(Selected));
        }
        string[] listed = [];
        readonly List<Row> rows = new();
        /// <summary>What the card on the right was made for.</summary>
        (string, bool, string, BagSize) detailed;

        /// <summary>How much more than one's own a bag holds, in apples: what everybody has carried.</summary>
        string Holds(BagSize s) { var apple = BagItems.All.Get(BagItems.Apple); return Loc.F("holds {0} apples, yours {1}", s.Holds(apple), Feature.Bag.Holds(apple)); }

        /// <summary>A thing on the list: made once, then told whether it is the one picked, can be bought and how many one has.</summary>
        sealed class Row
        {
            static StyleBox plain, picked;
            public readonly BagItem Item;
            public readonly PanelContainer Panel;
            readonly Label name, what, price;
            bool on, can = true;

            public Row(ShopScreen page, BagItem item)
            {
                Item = item;
                plain ??= UiTheme.Box(Paper, Line, 2, 12, 3, 0);
                picked ??= UiTheme.Box(Pick, UiTheme.Accent, 3, 12, 3, 0);
                var row = UiTheme.HBox(10);
                row.AddChild(Framed(page.Picture(item.Id, 38), 2));
                var names = UiTheme.VBox(-4);
                names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                names.AddChild(name = Bold(Loc.T(item.Name), 18, UiTheme.Ink));
                what = UiTheme.Label("", 14, UiTheme.Brown);
                what.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                names.AddChild(what);
                row.AddChild(names);
                row.AddChild(Coin(22));
                price = Bold(item.Cost.ToString(), 20, UiTheme.Ink);
                price.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                price.CustomMinimumSize = new Vector2(44, 0);
                row.AddChild(price);
                row.AddChild(new Control { CustomMinimumSize = new Vector2(2, 0) });
                Panel = UiTheme.Panel(row, plain);
                Panel.MouseFilter = MouseFilterEnum.Stop;
                Panel.MouseDefaultCursorShape = CursorShape.PointingHand;
                foreach (var c in row.GetChildren()) if (c is Control k) k.MouseFilter = MouseFilterEnum.Ignore;
                row.MouseFilter = MouseFilterEnum.Ignore;
                Panel.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) page.Select(item.Id); };
                page.list.AddChild(Panel);
            }

            public void Tell(ShopScreen page)
            {
                bool nowOn = Item.Id == page.Selected, nowCan = page.Feature.Problem(Item.Id) == null;
                if (nowOn != on) Panel.AddThemeStyleboxOverride("panel", (on = nowOn) ? picked : plain);
                if (nowCan != can)
                {
                    can = nowCan;
                    foreach (var l in new[] { name, price }) l.AddThemeColorOverride("font_color", can ? UiTheme.Ink : Poor);
                }
                int have = page.Feature.Bag.Count(Item.Id);
                what.Text = BagSizes.Get(Item.Id) is BagSize s ? page.Holds(s) : have > 0 ? Loc.F("{0} in your bag", have) : Recipes.Herbs.Get(Item.Id) is Herb h ? Loc.T(Meals.Called(h.Boost)) : Gifts.KindOf(Item) is GiftKind kind ? Loc.T(Gifts.Called(kind)) : Item.Id == BagItems.GlassBottle ? Loc.T("to keep something in") : "";
            }
        }

        void Detail(BagItem item)
        {
            detail.AddChild(Framed(Picture(item.Id, Low ? 150 : 230), 4));
            detail.AddChild(Bold(Loc.T(item.Name), 24));
            var about = UiTheme.Label(Loc.T(item.About), 16, UiTheme.Ink);
            about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            about.CustomMinimumSize = new Vector2(330, 48);
            detail.AddChild(about);
            var bag = BagSizes.Get(item.Id);
            if (bag != null) detail.AddChild(UiTheme.Wrapped(Loc.F("It holds {0} apples where yours holds {1}, and as much more of everything else. What you carry goes over into it.", bag.Holds(BagItems.All.Get(BagItems.Apple)), Feature.Bag.Holds(BagItems.All.Get(BagItems.Apple))), 340, 16, UiTheme.Brown));
            if (item.Id == BagItems.GlassBottle) detail.AddChild(UiTheme.Wrapped(Loc.F(item.Use, PlayerAction.CapText(item.UseKey)), 340, 15, UiTheme.Brown));
            if (Recipes.Herbs.Get(item.Id) is Herb leaf) detail.AddChild(BoostChips.Line(leaf.Boost, 0, 340, 16));
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            string why = Feature.Problem(item.Id);
            if (why != null)
            {
                var no = Bold(Loc.T(why), 15, UiTheme.Accent);
                no.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                detail.AddChild(no);
            }
            var buy = UiTheme.Button("bag", bag != null ? Loc.F("Buy it: {0} coins", item.Cost) : Loc.F("Buy one: {0} coins", item.Cost), Buy, UiTheme.ButtonLook.Main);
            buy.Disabled = why != null;
            detail.AddChild(buy);
        }
    }
}
