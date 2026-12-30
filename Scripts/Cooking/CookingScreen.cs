// The cooking page (Y at a fire that burns: CookingFeature.cs), in the order one cooks: on the left the six herbs, each with what it
// makes a dish do; in the middle what there is to eat in the bag, by its three sorts, and the bottles of spring water; on the right the pan with what is in it, what it
// will be, and the button that puts it on the fire (E). A click puts something in, a click on it in the pan takes it out, R empties
// the pan. The player stands still; the game goes on.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Cooking
{
    /// <summary>How strong a dish is: three stars, so many of them gold, and one or two more beside them where there is spring water in it.</summary>
    public sealed partial class StarsRow : Control
    {
        static readonly Color Gold = Color.FromHtml("#f2b32e"), Rim = Color.FromHtml("#b9781f"), Pale = Color.FromHtml("#e6d8ba");
        int stars, shown;
        float each;

        public StarsRow() { }
        public StarsRow(int stars, float each)
        {
            this.stars = stars; this.each = each; shown = Math.Max(3, stars);
            CustomMinimumSize = new Vector2(shown * each * 1.08f, each);
            MouseFilter = MouseFilterEnum.Ignore;
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }

        public override void _Draw()
        {
            for (int i = 0; i < shown; i++)
            {
                var c = new Vector2((i + 0.5f) * each * 1.08f, each * 0.53f);
                var pts = new Vector2[11];
                for (int k = 0; k < 11; k++) pts[k] = c + Vector2.FromAngle(-Mathf.Pi / 2f + Mathf.Pi * k / 5f) * each * (k % 2 == 0 ? 0.5f : 0.23f);
                DrawColoredPolygon(pts[..10], i < stars ? Gold : Pale);
                DrawPolyline(pts, i < stars ? Rim : UiTheme.Line, 1.2f, true);
            }
        }
    }

    public sealed partial class CookingScreen : Control, IPage
    {
        static readonly Color Paper = Color.FromHtml("#fffaf0"), Backdrop = Color.FromHtml("#efe2c4");
        const float HerbW = 316f, FoodW = 408f, PanW = 330f;

        public CookingFeature Feature;
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer herbs, food, pan;
        string herb, water;
        readonly List<string> with = new();
        int shownRev = -1;
        bool opened;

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
            center.AddChild(UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8)));

            var head = UiTheme.HBox(10);
            head.AddChild(UiTheme.Icon("pot", 32));
            head.AddChild(UiTheme.Title(Loc.T("Cooking"), 30));
            var say = UiTheme.Label(Loc.T("The herb says what a dish does. The more sorts of food go in with it, the stronger it is."), 16, UiTheme.Brown);
            say.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(say);
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            herbs = UiTheme.VBox(6);
            herbs.CustomMinimumSize = new Vector2(HerbW, 0);
            body.AddChild(herbs);
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(FoodW + 12f, 500), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            food = UiTheme.VBox(6);
            food.CustomMinimumSize = new Vector2(FoodW, 0);
            scroll.AddChild(food);
            body.AddChild(scroll);
            pan = UiTheme.VBox(8);
            var card = UiTheme.Panel(pan, UiTheme.Box(Paper, UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(PanW + 28f, 0);
            body.AddChild(card);
            col.AddChild(body);

            var foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("cook"), 14, UiTheme.Brown, GameInput.Interact));
            foot.AddChild(UiTheme.KeyHint(Loc.T("empty the pan"), 14, UiTheme.Brown, GameInput.Rotate));
            foot.AddChild(UiTheme.KeyHint(Loc.T("close"), 14, UiTheme.Brown, GameInput.Cancel));
            col.AddChild(foot);
            Visible = false;
        }

        public void Open()
        {
            Visible = true;
            opened = false;
            // (what one cooked last goes in again, as far as there is of it, else the first herb there is; but water only by hand: it was a climb)
            water = null;
            Trim();
            if (herb == null || !Feature.Bag.Has(herb)) herb = Recipes.Herbs.All.FirstOrDefault(h => Feature.Bag.Has(h.Id))?.Id ?? herb;
            Refresh();
        }

        public void Close() => Visible = false;

        /// <summary>Puts just this in the pan (the tools).</summary>
        public void Fill(string herbId, IEnumerable<string> foods, string bottle = null)
        {
            if (Recipes.Herbs.Has(herbId ?? "")) herb = herbId;
            with.Clear();
            foreach (var f in foods) Add(f);
            water = bottle != null && Recipes.Adds(bottle) > 0 && Feature.Bag.Has(bottle) ? bottle : null;
            Refresh();
        }

        int Left(string id) => Feature.Bag.Count(id) - with.Count(x => x == id);

        void Add(string id)
        {
            if (with.Count < Recipes.MostIn && Recipes.FoodOf(id) != Food.None && Left(id) > 0) with.Add(id);
        }

        void Trim() { if (water != null && !Feature.Bag.Has(water)) water = null; for (int i = with.Count - 1; i >= 0; i--) if (Left(with[i]) < 0) with.RemoveAt(i); }

        void Go()
        {
            if (herb == null || Feature.Lacking(herb, with, water) != null) return;
            string h = herb, b = water; var w = with.ToArray();
            Feature.Close();
            if (Feature.Cook(h, w, b) is string why) GameWorld.Current?.Toast(Loc.T(why));
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Feature.Bag.Revision != shownRev) { Trim(); Refresh(); }
            if (GameInput.Typing) return;
            if (GameInput.JustPressed(GameInput.Rotate) && (with.Count > 0 || water != null)) { with.Clear(); water = null; Refresh(); }
            else if (GameInput.JustPressed(GameInput.Interact) && opened) Go();
            opened = true;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        // ---------------------------------------------------------------- what it shows

        void Refresh()
        {
            if (!Visible) return;
            shownRev = Feature.Bag.Revision;
            UiTheme.Clear(herbs);
            herbs.AddChild(UiTheme.Section(Loc.T("A herb")));
            foreach (var h in Recipes.Herbs.All) herbs.AddChild(HerbRow(h));
            UiTheme.Clear(food);
            foreach (var sort in new[] { Food.Garden, Food.Sweet, Food.Catch })
            {
                food.AddChild(UiTheme.Section(Loc.T(Recipes.Called(sort))));
                var have = Feature.Bag.Known.Where(e => Recipes.FoodOf(e.Id) == sort).ToList();
                if (have.Count == 0) { food.AddChild(UiTheme.Wrapped(Loc.T(Where(sort)), FoodW, 14, UiTheme.Mute)); continue; }
                var grid = new GridContainer { Columns = 4 };
                grid.AddThemeConstantOverride("h_separation", 6);
                grid.AddThemeConstantOverride("v_separation", 6);
                foreach (var e in have) grid.AddChild(FoodCard(e.Id));
                food.AddChild(grid);
            }
            food.AddChild(UiTheme.Section(Loc.T("Water from a spring")));
            var bottles = Recipes.AllWater.Where(Feature.Bag.Has).ToList();
            if (bottles.Count == 0) food.AddChild(UiTheme.Wrapped(Loc.T("None in your bag. Fill a glass bottle where the rivers rise, high up in the mountains: it makes any dish stronger."), FoodW, 14, UiTheme.Mute));
            else
            {
                var row = UiTheme.HBox(6);
                foreach (var id in bottles) row.AddChild(WaterCard(id));
                food.AddChild(row);
            }
            UiTheme.Clear(pan);
            Pan();
        }

        static string Where(Food sort) => sort switch
        {
            Food.Garden => Loc.N("None in your bag. Cabbages, pumpkins and beans stand in the fields, chanterelles in the woods."),
            Food.Sweet => Loc.N("None in your bag. Apples lie in the orchard, berries grow in the woods, honey stands by the hives."),
            _ => Loc.N("None in your bag. Catch a fish and keep it, or look for cockles on the beach."),
        };

        Control HerbRow(Herb h)
        {
            int have = Feature.Bag.Count(h.Id);
            bool on = herb == h.Id;
            var b = new Button { CustomMinimumSize = new Vector2(HerbW, 74), FocusMode = FocusModeEnum.None };
            b.Called(Loc.T(h.Name));
            UiTheme.Look(b, on ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 12, 6);
            var row = UiTheme.HBox(10);
            row.MouseFilter = MouseFilterEnum.Ignore;
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = 6; row.OffsetRight = -12; row.OffsetTop = 5; row.OffsetBottom = -6;
            row.Modulate = have > 0 ? Colors.White : new Color(1, 1, 1, 0.55f);
            var pic = Picture(h.Id, 60);
            row.AddChild(pic);
            var names = UiTheme.VBox(0);
            names.MouseFilter = MouseFilterEnum.Ignore;
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            names.AddChild(UiTheme.Title(Loc.T(h.Name), 18));
            var does = UiTheme.HBox(5);
            does.MouseFilter = MouseFilterEnum.Ignore;
            does.AddChild(UiTheme.Icon(BoostChips.IconOf(h.Boost), 18));
            does.AddChild(UiTheme.Label(Loc.T(Meals.Called(h.Boost)), 15, UiTheme.Brown));
            names.AddChild(does);
            row.AddChild(names);
            var n = UiTheme.Title(have.ToString(), 20);
            n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(n);
            b.AddChild(row);
            string id = h.Id;
            b.Pressed += () => { herb = id; Refresh(); };
            return b;
        }

        TextureRect Picture(string id, float size) => new()
        {
            Texture = pictures.Of(id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(size, size), MouseFilter = MouseFilterEnum.Ignore,
        };

        Control FoodCard(string id)
        {
            int left = Left(id);
            var b = UiTheme.Card(Loc.T(BagItems.All.Get(id).Name), pictures.Of(id), false, () => { Add(id); Refresh(); }, new Vector2(97, 112), Loc.F("{0} in hand", left), back: Backdrop);
            b.Disabled = left <= 0 || with.Count >= Recipes.MostIn;
            if (b.Disabled) b.Modulate = new Color(1, 1, 1, 0.55f);
            return b;
        }

        /// <summary>A bottle of water: a click puts it in, instead of the other one, or takes it out again.</summary>
        Control WaterCard(string id) => UiTheme.Card(Loc.T(BagItems.All.Get(id).Name), pictures.Of(id), water == id, () => { water = water == id ? null : id; Refresh(); }, new Vector2(150, 118),
            Loc.F("{0} in hand", Feature.Bag.Count(id) - (water == id ? 1 : 0)), back: Backdrop);

        static string AddsText(string id) => Recipes.Adds(id) == 1 ? Loc.T("One star more") : Loc.F("{0} stars more", Recipes.Adds(id));

        void Pan()
        {
            pan.AddChild(UiTheme.Section(Loc.T("In the pan")));
            var slots = UiTheme.HBox(8);
            Slot(slots, herb != null && Feature.Bag.Has(herb) ? herb : null, "plant", () => { });
            slots.AddChild(UiTheme.Icon("plus", 18));
            for (int i = 0; i < Recipes.MostIn; i++) { int at = i; Slot(slots, i < with.Count ? with[i] : null, null, () => { with.RemoveAt(at); Refresh(); }); }
            pan.AddChild(slots);
            var wet = UiTheme.HBox(8);
            Slot(wet, water, "bottle", () => { water = null; Refresh(); });
            var says = UiTheme.Wrapped(water == null ? Loc.T("No spring water in it") : AddsText(water), PanW - 76f, 15, water == null ? UiTheme.Mute : UiTheme.Brown);
            says.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            wet.AddChild(says);
            pan.AddChild(wet);
            pan.AddChild(UiTheme.Rule());

            var (meal, count, why) = Recipes.Cook(herb, with, water);
            var h = Recipes.Herbs.Get(herb ?? "");
            if (meal != null)
            {
                var d = Recipes.Of(meal).Dish;
                int stars = Recipes.StarsOf(meal);
                var pic = Picture(meal, 0);
                pic.CustomMinimumSize = new Vector2(0, GetViewportRect().Size.Y < 850f ? 70 : 150);
                pan.AddChild(pic);
                var name = UiTheme.Wrapped(Loc.T(BagItems.All.Get(meal).Name), PanW, 22, UiTheme.Ink);
                name.AddThemeFontOverride("font", UiTheme.Bold);
                pan.AddChild(name);
                var line = UiTheme.HBox(8);
                line.AddChild(new StarsRow(stars, 22f));
                line.AddChild(UiTheme.Label(count == 1 ? Loc.T("1 helping") : Loc.F("{0} helpings", count), 16, UiTheme.Brown));
                if (!Feature.Bag.Meals.Cooked.Contains(meal)) { var n = UiTheme.Label(Loc.T("new to you"), 14, UiTheme.Accent); n.AddThemeFontOverride("font", UiTheme.Bold); line.AddChild(n); }
                pan.AddChild(line);
                pan.AddChild(BoostChips.Line(h.Boost, stars, PanW, 16));
                pan.AddChild(UiTheme.Wrapped(Loc.F("Each helping lasts {0} minutes, and half as long again if you eat it by a fire.", (int)(Meals.Lasts / 60)), PanW, 14));
                if (d.Stars < 3) pan.AddChild(UiTheme.Wrapped(Loc.T("One more sort of food in it would make it stronger."), PanW, 14));
            }
            else if (h != null)
            {
                pan.AddChild(UiTheme.Title(Loc.T(h.Name), 22));
                pan.AddChild(BoostChips.Line(h.Boost, 0, PanW, 16));
                pan.AddChild(UiTheme.Wrapped(Loc.T(h.About), PanW, 15, UiTheme.Ink));
            }
            pan.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            // (what is missing, and for a herb where to get it)
            string no = why ?? Feature.Lacking(herb, with, water);
            if (h != null && !Feature.Bag.Has(h.Id))
                no = Feature.Seller(h.Id) is { } k ? Loc.F("You have none. {0} sells it in {1}, for {2} coins.", k.Spot.Name, k.Spot.Town.Name, h.Cost) : Loc.T("You have none");
            else no = no == null ? null : Loc.T(no);
            if (no != null)
            {
                var l = UiTheme.Wrapped(no, PanW, 15, UiTheme.Accent);
                l.AddThemeFontOverride("font", UiTheme.Bold);
                pan.AddChild(l);
            }
            var go = UiTheme.Button("pot", Loc.T("Put it on the fire"), Go, UiTheme.ButtonLook.Main);
            go.Disabled = no != null;
            pan.AddChild(go);
        }

        void Slot(HBoxContainer into, string id, string icon, Action takeOut)
        {
            var b = new Button { CustomMinimumSize = new Vector2(68, 68), FocusMode = FocusModeEnum.None, TooltipText = id == null ? "" : Loc.T(BagItems.All.Get(id).Name) };
            UiTheme.Look(b, id == null ? UiTheme.ButtonLook.Quiet : UiTheme.ButtonLook.Plain, 12, 4);
            if (id == null)
            {
                var hole = UiTheme.Box(Backdrop, UiTheme.Line, 2, 12, 4, 0);
                foreach (var st in new[] { "normal", "hover", "pressed", "disabled" }) b.AddThemeStyleboxOverride(st, hole);
                b.Disabled = true;
                if (icon != null) { b.Icon = Icons.Get(icon, 30, UiTheme.Mute); b.IconAlignment = HorizontalAlignment.Center; }
            }
            else
            {
                b.Called("In the pan: " + BagItems.All.Get(id).Name);
                var pic = Picture(id, 0);
                pic.CustomMinimumSize = Vector2.Zero;
                pic.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 4);
                b.AddChild(pic);
                b.Pressed += takeOut;
            }
            into.AddChild(b);
        }
    }
}
