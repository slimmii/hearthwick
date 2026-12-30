// The page of the furniture that needs one (HouseholdFeature.cs): what a book says, whom a letter goes to, what to eat at the table,
// what to sell over the counter, what to write on the chalkboard. E or Esc puts it away.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Cooking;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Friends.Model;
using Hearthwick.Household.Model;
using Hearthwick.Trade.Model;
using Hearthwick.UI;

namespace Hearthwick.Household
{
    public sealed partial class HomeScreen : Control, IPage
    {
        const int Columns = 5;
        static readonly Color Paper = Color.FromHtml("#fbf0d2"), Edge = Color.FromHtml("#d9b46a"), Slate = Color.FromHtml("#34493f");

        public HouseholdFeature Feature;
        public UseSpot With { get; private set; }
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer col;
        LineEdit line;
        bool ready;
        string says;
        public string Says => says;
        int rev;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            Visible = false;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.35f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            AddChild(pictures);
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);
            col = UiTheme.VBox(12);
            center.AddChild(UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 20, 8)));
        }

        static Label Bold(string text, int size, Color? c = null)
        {
            var l = UiTheme.Label(text, size, c);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            return l;
        }

        public void Open(UseSpot s) { says = null; Start(s); }
        /// <summary>A book, open on what is in it.</summary>
        public void Read(UseSpot s, string text) { says = text; Start(s); }

        void Start(UseSpot s)
        {
            With = s;
            Visible = true;
            ready = false;
            Fill();
        }

        public void Close()
        {
            line?.ReleaseFocus();
            Visible = false;
        }

        void Fill()
        {
            line = null;
            rev = Feature.Bag?.Revision ?? 0;
            UiTheme.Clear(col);
            col.AddChild(Bold(With.Name, 28));
            if (says != null)
            {
                var text = UiTheme.Wrapped(says, 560, 21, UiTheme.Ink);
                text.AddThemeFontOverride("font", UiTheme.Italic);
                col.AddChild(UiTheme.Panel(text, UiTheme.Box(Paper, Edge, 2, 6, 24, 0)));
            }
            else switch (With.Use.Kind)
            {
                case UseKind.Letter: Letter(); break;
                case UseKind.Table: Table(); break;
                case UseKind.Counter: Counter(); break;
                case UseKind.Board: Board(); break;
            }
            var foot = UiTheme.HBox(10);
            foot.AddChild(UiTheme.Button("close", Loc.T("Close"), () => Feature.Close(), UiTheme.ButtonLook.Plain, 18, new Vector2(140, 44)));
            col.AddChild(foot);
        }

        void Say(string text) => col.AddChild(UiTheme.Wrapped(text, 620, 17, UiTheme.Brown));

        GridContainer Grid(int cards)
        {
            var g = new GridContainer { Columns = Columns };
            g.AddThemeConstantOverride("h_separation", 8); g.AddThemeConstantOverride("v_separation", 8);
            var s = new ScrollContainer { CustomMinimumSize = new Vector2(Columns * 128 + 10, cards > Columns ? 330 : 162), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            s.AddChild(g);
            col.AddChild(s);
            return g;
        }

        void Letter()
        {
            Say(Loc.T("Whom will you write to? A letter a day keeps a friendship warm."));
            var list = UiTheme.VBox(6);
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(620, Mathf.Min(6, Feature.Pals.Count) * 58 - 6), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            scroll.AddChild(list);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foreach (var f in Feature.Pals)
            {
                string id = f.Id;
                var b = UiTheme.Button(f.Name, () => Pick(id), 19, new Vector2(0, 52));
                b.Alignment = HorizontalAlignment.Left;
                var hearts = new Friends.HeartsBar { Each = 22f, MouseFilter = MouseFilterEnum.Ignore };
                hearts.Set(f.Hearts, f.Toward / (float)Friendship.PerHeart);
                hearts.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight, LayoutPresetMode.Minsize, 14);
                b.AddChild(hearts);
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                list.AddChild(b.Called(f.Name));
            }
            col.AddChild(scroll);
        }

        void Pick(string id) { var s = With; Feature.Close(); if (Feature.Begin(s, to: id) is string why) GameWorld.Current.Toast(Loc.T(why)); }

        void Table()
        {
            Say(Loc.T("Sit up straight, elbows off the table. What you eat here does you good half as long again, as by a fire."));
            var g = Grid(Feature.Dishes.Count);
            foreach (var e in Feature.Dishes)
            {
                var herb = Recipes.Of(e.Id).Herb;
                string id = e.Id;
                g.AddChild(UiTheme.Card(Loc.T(BagItems.All.Get(id).Name), pictures.Of(id), false, () => { Feature.Close(); if (Feature.Eat(id) is string why) GameWorld.Current.Toast(Loc.T(why)); },
                    new Vector2(120, 150), $"x{e.Count}", Meals.Does(herb.Boost, Recipes.StarsOf(e.Id))));
            }
        }

        void Counter()
        {
            Say(Loc.F("Somebody always comes by. They pay half of what the traders do: click sells one, Shift+click all. You have {0} coins.", Feature.Bag.Coins));
            var g = Grid(Feature.Goods.Count);
            foreach (var e in Feature.Goods)
            {
                var item = BagItems.All.Get(e.Id);
                g.AddChild(UiTheme.Card(Loc.T(item.Name), pictures.Of(e.Id), false, () => Feature.Sell(item.Id, Input.IsKeyPressed(Key.Shift) ? 9999 : 1),
                    new Vector2(120, 150), Loc.F("x{0}: {1} coins", e.Count, Market.Price(item, PriceKind.Half))));
            }
        }

        void Board()
        {
            Say(Loc.T("Everybody who comes in can read it."));
            line = new LineEdit { Text = Feature.State.Text(With.LotId, With.Prop.Uid) ?? "", MaxLength = Uses.BoardMax, CustomMinimumSize = new Vector2(620, 54), SelectAllOnFocus = true, PlaceholderText = Loc.T("Write something") };
            line.AddThemeFontSizeOverride("font_size", 24);
            line.AddThemeColorOverride("font_placeholder_color", new Color(UiTheme.Brown, 0.55f));
            line.TextSubmitted += _ => Write();
            col.AddChild(line);
            var row = UiTheme.HBox(8);
            row.AddChild(UiTheme.Button("check", Loc.T("Write it down"), Write, UiTheme.ButtonLook.Main, 18, new Vector2(180, 44)));
            row.AddChild(UiTheme.Button(Loc.T("Wipe the board"), () => { line.Text = ""; Write(); }, 18, new Vector2(170, 44)));
            col.AddChild(row);
            line.CallDeferred(Control.MethodName.GrabFocus);
        }

        void Write() { string text = line.Text; var s = With; Feature.Close(); if (Feature.Begin(s, text: text) is string why) GameWorld.Current.Toast(Loc.T(why)); }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (says == null && line == null && (Feature.Bag?.Revision ?? 0) != rev)
            {
                if (With.Use.Kind == UseKind.Counter && Feature.Goods.Count == 0) { Feature.Close(); return; }
                Fill();
            }
            // (the press that opened it does not shut it)
            if (ready && !GameInput.Typing && GameInput.JustPressed(GameInput.Interact)) { Feature.Close(); return; }
            ready = true;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
