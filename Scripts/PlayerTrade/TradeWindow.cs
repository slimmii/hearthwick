// The trade window (PlayerTradeFeature.cs): on the left your bag, a pocket for each kind of thing (a click puts one in,
// Shift+click all of it, a right-click takes one back out); in the middle what you give, with the coins; on the right what
// the other player gives, lit up for a moment whenever it changes. Under each side what it is worth at the plain price and
// whether that side has agreed. Agree (or Space) agrees to the trade as it stands, and takes it back; any change on either
// side takes both back. Esc closes it, and the other is told. The player stands still meanwhile; the game goes on, and
// Enter still opens the chat.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.PlayerTrade.Model;
using Hearthwick.UI;

namespace Hearthwick.PlayerTrade
{
    public sealed partial class TradeWindow : Control, IPage
    {
        const int Columns = 5, Rows = 5, Pocket = 66, Gap = 8, Side = 300;
        static readonly Color Line = Color.FromHtml("#e2cfa9"), Paper = Color.FromHtml("#fffaf0"), Agreed = Color.FromHtml("#3f8a3a");
        static readonly Color Lining = Color.FromHtml("#e9d9b8"), Lit = Color.FromHtml("#fff1c9");

        public PlayerTradeFeature Feature;
        readonly BagPictures pictures = new() { Name = "Pictures" };
        Label title, purse, status;
        GridContainer grid;
        ScrollContainer pockets;
        VBoxContainer ours, theirs;
        PanelContainer ourSide, theirSide;
        Label ourHead, theirHead, ourWorth, theirWorth, ourMark, theirMark, theirCoins;
        LineEdit coins;
        Button agree;
        int shownRev = -1, shownBag = -1;
        string note;
        float noteT;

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
            center.AddChild(panel);

            var head = UiTheme.HBox(10);
            title = Bold("", 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(Coin(30));
            purse = Bold("0", 26);
            purse.TooltipText = Loc.T("Your coins");
            purse.MouseFilter = MouseFilterEnum.Pass;
            head.AddChild(purse);
            col.AddChild(head);

            var body = UiTheme.HBox(14);
            // your bag
            var bag = UiTheme.VBox(6);
            bag.AddChild(Bold(Loc.T("Your bag"), 18, UiTheme.Brown));
            grid = new GridContainer { Columns = Columns, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            grid.AddThemeConstantOverride("h_separation", Gap);
            grid.AddThemeConstantOverride("v_separation", Gap);
            pockets = new ScrollContainer { CustomMinimumSize = new Vector2(Columns * (Pocket + Gap) + 6, Rows * (Pocket + Gap) - Gap), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            pockets.AddChild(grid);
            bag.AddChild(pockets);
            body.AddChild(UiTheme.Panel(bag, UiTheme.Box(UiTheme.CreamDark, Line, 2, 14, 10, 0)));

            // what you give
            var mine = UiTheme.VBox(6);
            ourHead = Bold(Loc.T("You give"), 18, UiTheme.Brown);
            mine.AddChild(ourHead);
            ours = UiTheme.VBox(4);
            ours.SizeFlagsVertical = SizeFlags.ExpandFill;
            mine.AddChild(ours);
            var coinRow = UiTheme.HBox(4);
            coinRow.AddChild(Coin(22));
            coinRow.AddChild(Small("-10", () => Feature.SetCoins(Feature.Ours.Coins - 10)));
            coinRow.AddChild(Small("-", () => Feature.SetCoins(Feature.Ours.Coins - 1)));
            coins = new LineEdit { Text = "0", CustomMinimumSize = new Vector2(76, 0), Alignment = HorizontalAlignment.Center, MaxLength = 7, TooltipText = Loc.T("Coins you give") };
            coins.AddThemeFontSizeOverride("font_size", 18);
            coins.TextChanged += t =>
            {
                string digits = new string(t.Where(char.IsDigit).ToArray());
                if (digits != t) { int at = coins.CaretColumn; coins.Text = digits; coins.CaretColumn = Math.Min(at, digits.Length); }
                int n = int.TryParse(digits, out int typed) ? typed : 0;
                Feature.SetCoins(n);
                // (more than the purse holds: show what is put in)
                if (digits.Length > 0 && Feature.Ours.Coins != n) { coins.Text = Feature.Ours.Coins.ToString(); coins.CaretColumn = coins.Text.Length; }
            };
            coins.TextSubmitted += _ => coins.ReleaseFocus();
            coins.FocusExited += () => coins.Text = Feature.Ours.Coins.ToString();
            coinRow.AddChild(coins);
            coinRow.AddChild(Small("+", () => Feature.SetCoins(Feature.Ours.Coins + 1)));
            coinRow.AddChild(Small("+10", () => Feature.SetCoins(Feature.Ours.Coins + 10)));
            mine.AddChild(coinRow);
            ourWorth = UiTheme.Label("", 15, UiTheme.Brown);
            mine.AddChild(ourWorth);
            ourMark = Bold("", 17);
            mine.AddChild(ourMark);
            ourSide = UiTheme.Panel(mine);
            ourSide.CustomMinimumSize = new Vector2(Side, 0);
            ourSide.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            body.AddChild(ourSide);

            // what they give
            var other = UiTheme.VBox(6);
            theirHead = Bold("", 18, UiTheme.Brown);
            other.AddChild(theirHead);
            theirs = UiTheme.VBox(4);
            theirs.SizeFlagsVertical = SizeFlags.ExpandFill;
            other.AddChild(theirs);
            var theirCoinRow = UiTheme.HBox(6);
            theirCoinRow.AddChild(Coin(22));
            theirCoins = Bold("0", 20);
            theirCoinRow.AddChild(theirCoins);
            other.AddChild(theirCoinRow);
            theirWorth = UiTheme.Label("", 15, UiTheme.Brown);
            other.AddChild(theirWorth);
            theirMark = Bold("", 17);
            other.AddChild(theirMark);
            theirSide = UiTheme.Panel(other);
            theirSide.CustomMinimumSize = new Vector2(Side, 0);
            theirSide.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            body.AddChild(theirSide);
            col.AddChild(body);

            status = UiTheme.Label("", 17, UiTheme.Ink);
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            status.CustomMinimumSize = new Vector2(600, 0);
            col.AddChild(status);

            var foot = UiTheme.HBox(12);
            agree = UiTheme.Button(Loc.T("Agree"), () => Feature.Agree(!Feature.WeAgree), 20, new Vector2(280, 0));
            UiTheme.Look(agree, UiTheme.ButtonLook.Main);
            foot.AddChild(agree);
            foot.AddChild(UiTheme.Button(Loc.T("Close"), () => Feature.Close(), 20, new Vector2(140, 0)));
            var gap = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            foot.AddChild(gap);
            void Hint(string text, string cap)
            {
                var h = UiTheme.HBox(5);
                h.AddChild(UiTheme.KeyCap(cap, 13));
                var l = Bold(text, 14, UiTheme.Brown);
                l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                h.AddChild(l);
                h.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                foot.AddChild(h);
            }
            Hint(Loc.T("put one in"), Loc.T("Click"));
            Hint(Loc.T("all of it"), "Shift+" + Loc.T("Click"));
            Hint(Loc.T("take one out"), Loc.T("Right-click"));
            Hint(Loc.T("agree"), PlayerAction.CapText(GameInput.Jump));
            Hint(Loc.T("close"), PlayerAction.CapText(GameInput.Cancel));
            col.AddChild(foot);
            Visible = false;
        }

        static Label Bold(string text, int size, Color? c = null)
        {
            var l = UiTheme.Label(text, size, c);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            return l;
        }

        static Button Small(string text, Action press)
        {
            var b = UiTheme.Button(text, press, 15, new Vector2(34, 0));
            b.FocusMode = FocusModeEnum.None;
            return b;
        }

        static CoinIcon Coin(int size) => new() { CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

        TextureRect Picture(string id, float size) => new()
        {
            Texture = pictures.Of(id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(size, size), MouseFilter = MouseFilterEnum.Ignore,
        };

        public void Open()
        {
            Visible = true;
            note = null;
            coins.Text = "0";
            pockets.ScrollVertical = 0;
            Refresh();
        }

        public void Close()
        {
            coins.ReleaseFocus();
            Visible = false;
        }

        /// <summary>Says for a moment why something could not be done.</summary>
        void Say(string why)
        {
            if (why == null) return;
            note = Loc.F(why, Feature.WithName);
            noteT = 3f;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            var bag = Feature.Bag;
            if (Feature.Revision != shownRev || bag?.Revision != shownBag) Refresh();
            if (noteT > 0f && (noteT -= (float)delta) <= 0f) { note = null; Refresh(); }
            // (what they changed lights up for a moment)
            float since = (float)(Time.GetTicksMsec() / 1000.0 - Feature.TheirsChanged);
            theirSide.SelfModulate = since < 1.2f ? Colors.White.Lerp(new Color(1.12f, 1.05f, 0.8f), Mathf.Sin(Mathf.Clamp(since / 1.2f, 0f, 1f) * Mathf.Pi)) : Colors.White;
            if (GameInput.Typing) return;
            if (GameInput.JustPressed(GameInput.Jump)) { if (!Feature.Agree(!Feature.WeAgree) && !Feature.WeAgree) Say(Feature.AgreeProblem(out string thing) is string why ? Loc.F(why, Feature.WithName, thing) : null); }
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
            var bag = Feature.Bag;
            shownRev = Feature.Revision;
            shownBag = bag?.Revision ?? -1;
            if (bag == null) return;
            string them = Feature.WithName;
            title.Text = Loc.F("Trading with {0}", them);
            purse.Text = bag.Coins.ToString();
            theirHead.Text = Loc.F("{0} gives", them);

            // the bag's pockets: what one has, less what is in the trade already
            var kinds = bag.Known.ToList();
            UiTheme.Clear(grid);
            int shown = Math.Max(Columns * Rows, (kinds.Count + Columns - 1) / Columns * Columns);
            for (int i = 0; i < shown; i++) grid.AddChild(PocketOf(i < kinds.Count ? kinds[i] : null));

            Fill(ours, Feature.Ours, true);
            Fill(theirs, Feature.Theirs, false);
            if (!coins.HasFocus()) coins.Text = Feature.Ours.Coins.ToString();
            theirCoins.Text = Feature.Theirs.Coins.ToString();
            ourWorth.Text = Loc.F("Worth about {0} coins", Feature.Ours.Worth());
            theirWorth.Text = Loc.F("Worth about {0} coins", Feature.Theirs.Worth());
            ourMark.Text = Feature.WeAgree ? Loc.T("You agreed") : Loc.T("Not agreed yet");
            ourMark.AddThemeColorOverride("font_color", Feature.WeAgree ? Agreed : UiTheme.Mute);
            theirMark.Text = Feature.TheyAgree ? Loc.F("{0} agreed", them) : Loc.T("Not agreed yet");
            theirMark.AddThemeColorOverride("font_color", Feature.TheyAgree ? Agreed : UiTheme.Mute);
            ourSide.AddThemeStyleboxOverride("panel", UiTheme.Box(Paper, Feature.WeAgree ? Agreed : Line, Feature.WeAgree ? 4 : 2, 14, 12, 0));
            theirSide.AddThemeStyleboxOverride("panel", UiTheme.Box(Paper, Feature.TheyAgree ? Agreed : Line, Feature.TheyAgree ? 4 : 2, 14, 12, 0));

            string why = Feature.AgreeProblem(out string thing);
            agree.Text = Feature.WeAgree ? Loc.F("Agreed: waiting for {0}", them) : Loc.T("Agree");
            agree.Disabled = !Feature.WeAgree && why != null;
            agree.TooltipText = Feature.WeAgree ? Loc.T("Click to take your agreement back") : "";
            status.Text = note
                ?? (Feature.WeAgree ? Loc.F("You agreed. Once {0} agrees too, the things change hands.", them)
                : Feature.TheyAgree && why == null ? Loc.F("{0} agreed to this trade. Agree too, and the things change hands.", them)
                : why == Loc.N("Nothing to trade yet") ? Loc.T("Click what you would give in your bag. Whatever either of you changes, you both agree again.")
                : why != null ? Loc.F(why, them, thing)
                : Loc.F("Happy with it? Agree, and once {0} agrees too, the things change hands.", them));
            status.AddThemeColorOverride("font_color", note != null || (why != null && why != Loc.N("Nothing to trade yet") && why != Loc.N("One moment...")) ? UiTheme.Accent : UiTheme.Ink);
        }

        /// <summary>A side's things, one row each (ours with buttons to take one out or put one more in).</summary>
        void Fill(VBoxContainer into, TradeOffer o, bool mine)
        {
            UiTheme.Clear(into);
            foreach (var (id, n) in o.Items)
            {
                var item = BagItems.All.Get(id);
                var row = UiTheme.HBox(8);
                var pic = UiTheme.Panel(item != null ? Picture(id, 40) : new Control { CustomMinimumSize = new Vector2(40, 40) }, UiTheme.Box(UiTheme.CreamDark, Line, 0, 8, 2, 0));
                pic.MouseFilter = MouseFilterEnum.Ignore;
                row.AddChild(pic);
                var name = Bold(item != null ? Loc.T(item.Name) : id, 16);
                name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                name.ClipText = true;
                name.CustomMinimumSize = new Vector2(80, 0);
                row.AddChild(name);
                var count = Bold($"x{n}", 17, UiTheme.Brown);
                count.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(count);
                if (mine)
                {
                    string at = id;
                    var minus = Small("-", () => Say(Feature.Put(at, -1)));
                    var plus = Small("+", () => Say(Feature.Put(at, 1)));
                    minus.SizeFlagsVertical = plus.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    row.AddChild(minus);
                    row.AddChild(plus);
                }
                into.AddChild(row);
            }
            if (o.Items.Count == 0)
            {
                var none = UiTheme.Label(mine ? Loc.T("Nothing yet: click something in your bag.") : Loc.T("Nothing yet."), 15, UiTheme.Mute);
                none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                none.CustomMinimumSize = new Vector2(Side - 30, 0);
                into.AddChild(none);
            }
        }

        Control PocketOf(BagEntry e)
        {
            var item = e != null ? BagItems.All.Get(e.Id) : null;
            int left = e == null ? 0 : e.Count - Feature.Ours.Count(e.Id);
            bool can = item != null && TradeOffer.Tradeable(item) && left > 0;
            var inside = new Control { CustomMinimumSize = new Vector2(Pocket - 6, Pocket - 6), MouseFilter = MouseFilterEnum.Ignore };
            var pocket = UiTheme.Panel(inside, UiTheme.Box(e == null ? Lining : Paper, Line, 2, 12, 3, 0));
            pocket.CustomMinimumSize = new Vector2(Pocket, Pocket);
            if (e == null) { pocket.MouseFilter = MouseFilterEnum.Ignore; return pocket; }
            var pic = new TextureRect
            {
                Texture = pictures.Of(e.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore, Modulate = can ? Colors.White : new Color(1, 1, 1, 0.35f),
            };
            pic.SetAnchorsPreset(LayoutPreset.FullRect);
            inside.AddChild(pic);
            if (left > 1 || (left == 1 && item.Max > 1))
            {
                var n = Bold(left.ToString(), 14);
                n.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
                n.GrowHorizontal = GrowDirection.Begin; n.GrowVertical = GrowDirection.Begin;
                inside.AddChild(n);
            }
            pocket.MouseFilter = MouseFilterEnum.Stop;
            pocket.TooltipText = Loc.T(item.Name) + (TradeOffer.Tradeable(item) ? "" : "\n" + Loc.T("That stays with whoever found it"));
            if (!TradeOffer.Tradeable(item)) return pocket;
            pocket.MouseDefaultCursorShape = CursorShape.PointingHand;
            string id = e.Id;
            pocket.MouseEntered += () => pocket.AddThemeStyleboxOverride("panel", UiTheme.Box(Lit, UiTheme.Accent, 2, 12, 3, 0));
            pocket.MouseExited += () => pocket.AddThemeStyleboxOverride("panel", UiTheme.Box(Paper, Line, 2, 12, 3, 0));
            pocket.GuiInput += ev =>
            {
                if (ev is not InputEventMouseButton { Pressed: true } mb) return;
                int all = Feature.Bag?.Count(id) ?? 0;
                if (mb.ButtonIndex == MouseButton.Left) Say(Feature.Put(id, mb.ShiftPressed ? all : 1));
                else if (mb.ButtonIndex == MouseButton.Right) Say(Feature.Put(id, mb.ShiftPressed ? -all : -1));
            };
            return pocket;
        }
    }
}
