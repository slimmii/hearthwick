// The notice board, read (E at one: NoticeFeature.cs): on a yellow sheet under a red band what is wanted most today, by whom,
// in their own words, and what they pay for it; under it, on the old sheets, what every trader pays double for any day. M shows whoever
// it is on the map, E or Esc puts it away.
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Trade.Model;
using Hearthwick.UI;

namespace Hearthwick.Trade
{
    public sealed partial class NoticeScreen : Control, IPage
    {
        static readonly Color Sheet = Color.FromHtml("#f7e2a6"), Edge = Color.FromHtml("#d9b46a"), Band = Color.FromHtml("#c8452f"), Cream = Color.FromHtml("#fff2d0"), Old = Color.FromHtml("#fffaf2");

        public NoticeFeature Feature;
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer col;
        bool opened;
        string shown;
        int rev;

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
            col = UiTheme.VBox(12);
            var board = UiTheme.Panel(col, UiTheme.Box(Color.FromHtml("#b98a5a"), UiTheme.Brown, 5, 12, 18, 10));
            board.CustomMinimumSize = new Vector2(800, 0);
            center.AddChild(board);
        }

        static Label Bold(string text, int size, Color? c = null, bool centred = false)
        {
            var l = UiTheme.Label(text, size, c);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            if (centred) l.HorizontalAlignment = HorizontalAlignment.Center;
            return l;
        }

        static Label Wrapped(Label l, float width)
        {
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.CustomMinimumSize = new Vector2(width, 0);
            return l;
        }

        TextureRect Picture(string id, float size) => new()
        {
            Texture = pictures.Of(id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(size, size), MouseFilter = MouseFilterEnum.Ignore,
        };

        static CoinIcon Coin(int size) => new() { CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

        public void Open()
        {
            Visible = true;
            opened = false;
            Fill();
        }

        void Fill()
        {
            var t = Feature.Traders;
            shown = t.DayKey; rev = t.Bag?.Revision ?? 0;
            UiTheme.Clear(col);
            if (t.Today is not Notice n) return;
            int left = Market.WantsMore(n.Trader, n.Item, t.Sold(n.Trader, n.Item.Id));

            // the sheet of the day
            var sheet = UiTheme.VBox(12);
            sheet.AddChild(UiTheme.Panel(Bold(Loc.T("WANTED TODAY"), 26, Cream, true), UiTheme.Box(Band, Band, 0, 4, 6, 0)));
            var mid = UiTheme.HBox(22);
            mid.AddChild(UiTheme.Panel(Picture(n.Item.Id, 200), UiTheme.Box(new Color(Edge, 0.35f), Edge, 2, 10, 6, 0)));
            var says = UiTheme.VBox(8);
            says.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            says.AddChild(Bold(Loc.T(n.Item.Name), 34));
            var plea = Wrapped(UiTheme.Label($"\"{Loc.T(TraderFolk.Of(n.Trader.Id).Plea)}\"", 18, UiTheme.Ink), 470);
            plea.AddThemeFontOverride("font", UiTheme.Italic);
            says.AddChild(plea);
            says.AddChild(Bold($"{t.Find(n.Trader).Shown()}, {Loc.T(n.Trader.Trade)}", 17, UiTheme.Brown));
            says.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            if (left > 0)
            {
                var pays = UiTheme.HBox(8);
                pays.AddChild(Bold(Loc.T("Pays triple:"), 22, Band));
                pays.AddChild(Coin(30));
                pays.AddChild(Bold(Loc.F("{0} each", Market.Price(n.Item, PriceKind.Triple)), 22));
                says.AddChild(pays);
                says.AddChild(Wrapped(UiTheme.Label(Loc.F("For {0} of them from you, until six in the morning.", left), 16, UiTheme.Brown), 470));
            }
            else says.AddChild(Wrapped(Bold(Loc.T("You brought everything they asked for. Tomorrow something else hangs here."), 18, UiTheme.Brown), 470));
            mid.AddChild(says);
            sheet.AddChild(mid);
            col.AddChild(UiTheme.Panel(sheet, UiTheme.Box(Sheet, Edge, 3, 4, 14, 6)));

            // the old sheets: what the others want any day
            var always = UiTheme.VBox(6);
            always.AddChild(Bold(Loc.T("Always pay double for:"), 17, UiTheme.Brown));
            foreach (var b in t.Buyers.Where(b => !b.Trader.Home))
            {
                var row = UiTheme.HBox(8);
                var who = UiTheme.VBox(-3);
                who.CustomMinimumSize = new Vector2(250, 0);
                who.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                who.AddChild(Bold(b.Shown(), 17));
                who.AddChild(UiTheme.Label(Loc.T(b.Trader.Trade), 14, UiTheme.Brown));
                row.AddChild(who);
                var what = Wrapped(UiTheme.Label(string.Join(", ", b.Trader.Wants.Select(id => Loc.T(BagItems.All.Get(id).Name))), 16, UiTheme.Ink), 480);
                what.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(what);
                always.AddChild(row);
            }
            col.AddChild(UiTheme.Panel(always, UiTheme.Box(Old, Edge, 2, 4, 12, 3)));

            var foot = UiTheme.HBox(16);
            void Hint(string text, string input)
            {
                var h = UiTheme.HBox(5);
                h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(input), 13));
                h.AddChild(Bold(text, 14, Cream));
                foot.AddChild(h);
            }
            Hint(Loc.F("where {0} is", n.Trader.Name), GameInput.Map);
            Hint(Loc.T("close"), GameInput.Interact);
            col.AddChild(foot);
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            // (a new morning while one reads)
            if (Feature.Traders.DayKey != shown || (Feature.Traders.Bag?.Revision ?? 0) != rev) { Feature.Traders.Hear(); Fill(); }
            // (the press that opened it does not shut it)
            if (opened && !GameInput.Typing && GameInput.JustPressed(GameInput.Interact)) { Feature.Close(); return; }
            opened = true;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho()) return;
            if (!e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
