// The cartwright's page (E by Axel: CarriagesFeature.Yard.cs): on the left the three kinds of carriage with what they cost, and one's
// own; on the right the one picked, its picture in its paint, how many go along, and the button to buy it (E); one's own can be
// brought to the yard from wherever it stands, or sold again for half. W / S or a click pick, Esc closes.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Carriages.Model;
using Hearthwick.Core;
using Hearthwick.Pets;
using Hearthwick.UI;

namespace Hearthwick.Carriages
{
    /// <summary>Pictures of the carriages, each in a paint: rendered once, once their meshes are built.</summary>
    public sealed partial class CarriagePictures : Node
    {
        readonly Dictionary<(string, int), SubViewport> made = new();

        /// <summary>Its picture, or null: its parts are still being made.</summary>
        public Texture2D Of(CarriageKind k, int paint)
        {
            if (made.TryGetValue((k.Id, paint), out var v)) return v.GetTexture();
            var s = CarriageMeshes.Of(k, paint);
            if (!s.Body.Built || !s.WheelR.Built || s.Fore is { Built: false } || s.WheelF is { Built: false }) return null;
            v = made[(k.Id, paint)] = new SubViewport { OwnWorld3D = true, Size = new Vector2I(640, 440), Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
            AddChild(v);
            PetPortraits.Light(v, PetPortraits.Backdrop);
            v.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(200, 200), Material = new StandardMaterial3D { AlbedoColor = PetPortraits.Backdrop, Roughness = 1f } } });
            v.AddChild(CarriageMeshes.Model(k, paint));
            var at = new Vector3(0, 0.95f, (k.Front + k.Back) * 0.5f - (k.TwoWheels ? 0.5f : 0.45f));
            var cam = new Camera3D { Fov = 28f, Current = true };
            v.AddChild(cam);
            cam.Position = at + new Vector3(0.95f, 0.5f, -0.75f).Normalized() * (k.TwoWheels ? 6.6f : 9.6f);
            cam.LookAt(at, Vector3.Up);
            return v.GetTexture();
        }
    }

    public sealed partial class CarriageScreen : Control, IPage
    {
        public CarriagesFeature Feature;
        readonly CarriagePictures pictures = new() { Name = "Pictures" };
        Control head, foot;
        VBoxContainer list, detail;
        ScrollContainer scroll;
        Label purse, loss;
        TextureRect picture;
        float shownCoins, lossT;
        int shownRev = -1, shownBag = -1, paint;
        bool sure, wasBusy, opened;

        /// <summary>What is picked: a kind's id, or "own:" and a carriage's number.</summary>
        public string Selected { get; private set; } = CarriageKinds.Gig;
        public int Paint { get => paint; set { paint = Math.Clamp(value, 0, CarriageKinds.Paints.Length - 1); Refresh(); } }

        IEnumerable<CarriageEntry> Own => Feature.Book.All.Where(e => e.Owner == Feature.Me);
        List<string> Rows => CarriageKinds.All.Select(k => k.Id).Concat(Own.Select(e => "own:" + e.Number)).ToList();
        CarriageEntry Picked => Selected.StartsWith("own:") && int.TryParse(Selected.AsSpan(4), out int n) ? Own.FirstOrDefault(e => e.Number == n) : null;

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
            panel.CustomMinimumSize = new Vector2(980, 0);
            center.AddChild(panel);

            head = UiTheme.HBox(10);
            head.AddChild(UiTheme.Icon("carriage", 34, UiTheme.Brown));
            var title = UiTheme.Title(Loc.F("{0}'s carriages", CarriageYard.Cartwright), 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            loss = UiTheme.Title("", 20);
            loss.AddThemeColorOverride("font_color", UiTheme.Accent);
            loss.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(loss);
            head.AddChild(Coin(30));
            head.AddChild(purse = UiTheme.Title("0", 26));
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            list = UiTheme.VBox(6);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var rows = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            rows.AddThemeConstantOverride("margin_right", 8);
            rows.AddChild(list);
            scroll.AddChild(rows);
            body.AddChild(scroll);
            detail = UiTheme.VBox(9);
            var card = UiTheme.Panel(detail, UiTheme.Box(Color.FromHtml("#fffaf0"), UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(530, 0);
            body.AddChild(card);
            col.AddChild(body);

            foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("choose"), 14, UiTheme.Brown, GameInput.Forward, GameInput.Back));
            foot.AddChild(UiTheme.KeyHint(Loc.T("buy it"), 14, UiTheme.Brown, GameInput.Interact));
            foot.AddChild(UiTheme.KeyHint(Loc.T("close"), 14, UiTheme.Brown, GameInput.Cancel));
            col.AddChild(foot);
            Resized += Refresh;
            Visible = false;
        }

        static CoinIcon Coin(int size) => new() { CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

        public void Open()
        {
            loss.Text = "";
            shownCoins = Feature.Bag.Coins;
            sure = false; opened = false;
            if (!Rows.Contains(Selected)) Selected = CarriageKinds.Gig;
            Visible = true;
            Refresh();
        }

        public void Close() => Visible = false;

        public void Select(string id)
        {
            if (Selected == id || !Rows.Contains(id)) return;
            Selected = id; sure = false;
            Refresh();
        }

        void Buy()
        {
            if (CarriageKinds.Get(Selected) is not { } k) return;
            if (Feature.Buy(k, paint) is string why) { GameWorld.Current.Toast(Loc.T(why)); return; }
            loss.Text = $"-{k.Price}";
            lossT = 1.8f;
            Refresh();
        }

        void Did(string why) { if (why != null) GameWorld.Current.Toast(Loc.T(why)); sure = false; Refresh(); }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            // (what was bought is picked, once it stands there)
            if (wasBusy && !Feature.Busy) { wasBusy = false; if (Feature.LastWhy == null && Rows.Contains("own:" + Feature.LastNumber)) Selected = "own:" + Feature.LastNumber; shownRev = -1; }
            wasBusy = Feature.Busy;
            if (Feature.Revision != shownRev || Feature.Bag.Revision != shownBag) Refresh();
            if (picture != null && picture.Texture == null) Picture();
            shownCoins = Mathf.MoveToward(shownCoins, Feature.Bag.Coins, (float)delta * Mathf.Max(30f, Mathf.Abs(Feature.Bag.Coins - shownCoins) * 5f));
            purse.Text = Mathf.RoundToInt(shownCoins).ToString();
            if (lossT > 0f) { lossT -= (float)delta; loss.Modulate = new Color(1, 1, 1, Mathf.Clamp(lossT * 2f, 0f, 1f)); }
            // (the press that opened the page does not buy)
            bool ready = opened;
            opened = true;
            if (GameInput.Typing || !ready) return;
            if (GameInput.JustPressed(GameInput.Forward)) Step(-1);
            else if (GameInput.JustPressed(GameInput.Back)) Step(1);
            else if (GameInput.JustPressed(GameInput.Interact)) Buy();
        }

        void Step(int by) { var r = Rows; Select(r[Math.Clamp(r.IndexOf(Selected) + by, 0, r.Count - 1)]); }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        bool Low => GetViewportRect().Size.Y < 850f;

        void Picture()
        {
            var e = Picked;
            picture.Texture = e != null ? pictures.Of(e.Kind, e.Paint) : pictures.Of(CarriageKinds.Get(Selected), paint);
        }

        void Refresh()
        {
            if (!Visible) return;
            shownRev = Feature.Revision; shownBag = Feature.Bag.Revision;
            if (!Rows.Contains(Selected)) Selected = CarriageKinds.Gig;
            float rest = head.GetCombinedMinimumSize().Y + foot.GetCombinedMinimumSize().Y + 24f + 42f + 2 * Hud.Margin;
            scroll.CustomMinimumSize = new Vector2(400, Mathf.Clamp(GetViewportRect().Size.Y - rest, 200f, Low ? 520f : 620f));
            UiTheme.Clear(list);
            list.AddChild(UiTheme.Section(Loc.T("New from the workshop")));
            foreach (var k in CarriageKinds.All) list.AddChild(Row(k.Id, Loc.T(k.Name), Loc.F("for {0}", k.Seats.Length), k.Price.ToString(), Feature.BuyProblem(k) == null, null));
            if (Own.Any()) list.AddChild(UiTheme.Section(Loc.T("Your carriages")));
            foreach (var e in Own.ToList()) list.AddChild(Row("own:" + e.Number, Loc.T(e.Kind.Name), Where(e), null, true, Color.FromHtml(CarriageKinds.Paints[e.Paint].Hex)));
            UiTheme.Clear(detail);
            Detail();
        }

        /// <summary>Where one's own is.</summary>
        string Where(CarriageEntry e)
        {
            if (e.Shed) return Loc.T("in the shed");
            if (e.Horse != null && Feature.Horses.FirstOrDefault(h => h.Id == e.Horse) is { } horse) return Loc.F("behind {0}", horse.Look.Name);
            if (Feature.NodeOf(e.Number) is not { } c) return "";
            var at = c.GlobalPosition;
            return Feature.Yard?.Near(new Hearthwick.World.P2(at.X, at.Z), 0f) == true ? Loc.T("in the yard") : Loc.F("{0:0} m away", at.DistanceTo(GameWorld.Current.Player.GlobalPosition));
        }

        Control Row(string id, string name, string small, string price, bool can, Color? dot)
        {
            bool on = id == Selected;
            var row = UiTheme.HBox(10);
            row.AddChild(UiTheme.Icon("carriage", 30, dot ?? UiTheme.Brown));
            var names = UiTheme.VBox(-4);
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var called = UiTheme.Title(name, 18);
            if (!can) called.AddThemeColorOverride("font_color", UiTheme.Mute);
            names.AddChild(called);
            names.AddChild(UiTheme.Label(small, 14, UiTheme.Brown));
            row.AddChild(names);
            if (price != null) { row.AddChild(Coin(22)); var p = UiTheme.Title(price, 20); p.SizeFlagsVertical = SizeFlags.ShrinkCenter; p.CustomMinimumSize = new Vector2(66, 0); if (!can) p.AddThemeColorOverride("font_color", UiTheme.Mute); row.AddChild(p); }
            var b = UiTheme.Panel(row, UiTheme.Box(on ? UiTheme.HoneyLight : Color.FromHtml("#fffaf0"), on ? UiTheme.Accent : UiTheme.Line, on ? 3 : 2, 12, 6, 0)).Called(name);
            foreach (var c in row.GetChildren()) if (c is Control k) k.MouseFilter = MouseFilterEnum.Ignore;
            row.MouseFilter = MouseFilterEnum.Ignore;
            b.MouseFilter = MouseFilterEnum.Stop;
            b.MouseDefaultCursorShape = CursorShape.PointingHand;
            b.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
            return b;
        }

        void Detail()
        {
            var own = Picked;
            var k = own?.Kind ?? CarriageKinds.Get(Selected);
            picture = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, CustomMinimumSize = new Vector2(500, Low ? 200 : 300), MouseFilter = MouseFilterEnum.Ignore };
            var frame = UiTheme.Panel(picture, UiTheme.Box(PetPortraits.Backdrop, UiTheme.Line, 1, 12, 3, 0));
            frame.ClipContents = true;
            detail.AddChild(frame);
            Picture();
            detail.AddChild(UiTheme.Title(Loc.T(k.Name), 24));
            detail.AddChild(UiTheme.Wrapped(Loc.T(k.About), 498, 16, UiTheme.Ink));
            detail.AddChild(UiTheme.Wrapped(Loc.F("Seats: {0}, the driver's among them. Any horse of yours can draw it: stand by it and press {1}. Whoever sits in it can play the guitar on the way.", k.Seats.Length, PlayerAction.CapText(GameInput.Skip)), 498, 15));
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            if (own != null)
            {
                var row = UiTheme.HBox(10);
                int n = own.Number;
                var bring = UiTheme.Button("home", Loc.T("Bring it to the yard"), () => Did(Feature.Bring(n)), UiTheme.ButtonLook.Main);
                bring.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                var sell = UiTheme.Button("coins", sure ? Loc.T("Really sell it?") : Loc.F("Sell it: {0} coins", CarriageBook.Back(k)), () => { if (sure) Did(Feature.Sell(n)); else { sure = true; Refresh(); } }, UiTheme.ButtonLook.Danger);
                bring.Disabled = sell.Disabled = Feature.Busy;
                row.AddChild(bring); row.AddChild(sell);
                detail.AddChild(row);
                return;
            }
            var paints = UiTheme.HBox(7);
            var called = UiTheme.Section(Loc.T(CarriageKinds.Paints[paint].Name));
            called.CustomMinimumSize = new Vector2(110, 0);
            called.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            paints.AddChild(called);
            for (int i = 0; i < CarriageKinds.Paints.Length; i++)
            {
                int p = i;
                var s = UiTheme.Swatch(Color.FromHtml(CarriageKinds.Paints[i].Hex), () => Paint = p, i == paint, 34).Called(CarriageKinds.Paints[i].Name);
                s.TooltipText = Loc.T(CarriageKinds.Paints[i].Name);
                paints.AddChild(s);
            }
            detail.AddChild(paints);
            string why = Feature.BuyProblem(k);
            if (why != null) { var no = UiTheme.Wrapped(Loc.T(why), 498, 15, UiTheme.Accent); no.AddThemeFontOverride("font", UiTheme.Bold); detail.AddChild(no); }
            var buy = UiTheme.Button("bag", Loc.F("Buy it: {0} coins", k.Price), Buy, UiTheme.ButtonLook.Main);
            buy.Disabled = why != null || Feature.Busy;
            detail.AddChild(buy);
        }
    }
}
