// The page of a chest or a showpiece (StorageFeature.cs): the bag's pockets on the left, on the right the chest's, just the
// same, or the showpiece's places, each with who shows what there. A click moves one thing over to the other side,
// Shift+click all of its kind. Over a chest's pockets is its lock: to buy one, and to lock and unlock it with; pointing at one says what it is and whose. E or Esc closes. The player stands still
// meanwhile; the game goes on, and what others do with the same chest shows at once.
using System;
using System.Linq;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Storage.Model;
using Hearthwick.UI;

namespace Hearthwick.Storage
{
    public sealed partial class StoreScreen : Control, IPage
    {
        const int Columns = 5, Rows = 4, ChestColumns = 6, Pocket = 74, Gap = 8, Place = 132;
        static readonly Color Line = Color.FromHtml("#e2cfa9"), Paper = Color.FromHtml("#fffaf0"), Lining = Color.FromHtml("#e9d9b8"), Lit = Color.FromHtml("#fff1c9");
        static readonly Color Oak = Color.FromHtml("#8f6238"), OakDark = Color.FromHtml("#5f3e22"), Velvet = Color.FromHtml("#8e2f42"), VelvetDark = Color.FromHtml("#6b2132"), Brass = Color.FromHtml("#e2b455");

        public StorageFeature Feature;
        public StoreSpot With;
        readonly BagPictures pictures = new() { Name = "Pictures" };
        Label title, status, sideHead;
        GridContainer bagGrid, storeGrid;
        ScrollContainer pockets;
        PanelContainer side;
        HBoxContainer lockRow;
        int shownRev = -1, shownBag = -1;
        ulong opened;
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
            center.AddChild(UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8)));
            title = Bold("", 30);
            col.AddChild(title);

            var body = UiTheme.HBox(16);
            var bag = UiTheme.VBox(6);
            bag.AddChild(Bold(Loc.T("Your bag"), 18, UiTheme.Brown));
            bagGrid = Grid(Columns);
            pockets = new ScrollContainer { CustomMinimumSize = new Vector2(Columns * (Pocket + Gap) + 6, Rows * (Pocket + Gap) - Gap), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            pockets.AddChild(bagGrid);
            bag.AddChild(pockets);
            body.AddChild(UiTheme.Panel(bag, UiTheme.Box(UiTheme.CreamDark, Line, 2, 14, 12, 0)));

            var store = UiTheme.VBox(6);
            sideHead = Bold("", 18, UiTheme.Cream);
            lockRow = UiTheme.HBox(10);
            sideHead.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            sideHead.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            lockRow.AddChild(sideHead);
            store.AddChild(lockRow);
            var mid = new CenterContainer { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            storeGrid = Grid(ChestColumns);
            mid.AddChild(storeGrid);
            store.AddChild(mid);
            side = UiTheme.Panel(store);
            body.AddChild(side);
            col.AddChild(body);

            status = UiTheme.Label("", 17, UiTheme.Ink);
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            status.CustomMinimumSize = new Vector2(600, 0);
            col.AddChild(status);

            var foot = UiTheme.HBox(14);
            foot.AddChild(UiTheme.Button(Loc.T("Close"), () => Feature.Close(), 20, new Vector2(160, 0)));
            foot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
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
            Hint(Loc.T("move one"), Loc.T("Click"));
            Hint(Loc.T("all of it"), "Shift+" + Loc.T("Click"));
            Hint(Loc.T("close"), PlayerAction.CapText(GameInput.Interact));
            col.AddChild(foot);
            Visible = false;
        }

        static GridContainer Grid(int columns)
        {
            var g = new GridContainer { Columns = columns, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            g.AddThemeConstantOverride("h_separation", Gap);
            g.AddThemeConstantOverride("v_separation", Gap);
            return g;
        }

        static Label Bold(string text, int size, Color? c = null)
        {
            var l = UiTheme.Label(text, size, c);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            return l;
        }

        public void Open(StoreSpot s)
        {
            With = s;
            note = null;
            opened = Engine.GetProcessFrames();
            pockets.ScrollVertical = 0;
            Visible = true;
            Refresh();
        }

        public void Close() { Visible = false; With = null; }

        void Say(string why)
        {
            if (why == null) return;
            note = Loc.T(why);
            noteT = 3f;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible || With == null) return;
            if (Feature.Revision != shownRev || Feature.Bag?.Revision != shownBag)
            {
                // (somebody was quicker, say)
                if (!Feature.Busy && Feature.LastWhy is string why && Feature.Revision != shownRev && note == null) { note = Loc.T(why); noteT = 3f; }
                Refresh();
            }
            if (noteT > 0f && (noteT -= (float)delta) <= 0f) { note = null; Refresh(); }
            if (!GameInput.Typing && Engine.GetProcessFrames() > opened + 1 && GameInput.JustPressed(GameInput.Interact)) Feature.Close();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        void Refresh()
        {
            if (!Visible || With == null || Feature.Bag is not Bag bag) return;
            shownRev = Feature.Revision;
            bool shows = With.Shows;
            title.Text = With.Name;
            sideHead.Text = shows ? Loc.T("On show, for everybody to see") : Loc.T("In the chest");
            side.AddThemeStyleboxOverride("panel", shows ? UiTheme.Box(Velvet, Brass, 3, 14, 14, 0) : UiTheme.Box(Oak, OakDark, 3, 14, 12, 0));

            LockButton(bag);
            var kinds = bag.Known.ToList();
            UiTheme.Clear(bagGrid);
            int n = Math.Max(Columns * Rows, (kinds.Count + Columns - 1) / Columns * Columns);
            for (int i = 0; i < n; i++) bagGrid.AddChild(BagPocket(i < kinds.Count ? kinds[i] : null));

            UiTheme.Clear(storeGrid);
            storeGrid.Columns = shows ? Math.Min(3, With.Places) : ChestColumns;
            // (the places are counted as one sees them, standing before it)
            for (int i = 0; i < With.Places; i++) storeGrid.AddChild(shows ? ShowPlace(i) : ChestPocket(i));
            status.Text = note ?? (shows
                ? kinds.Count == 0 ? Loc.T("Your bag is empty: find something worth showing first.") : Loc.T("Click something in your bag to show it off under your name. Only you can take it off again.")
                : With.Lock switch
                {
                    null => Loc.T("Click things to put them in or take them out. Whoever comes by can open this chest."),
                    { Shut: false } => Loc.T("Click things to put them in or take them out. It is not locked: whoever comes by can open this chest."),
                    var l when l.Owner == Feature.Me => Loc.T("Click things to put them in or take them out. It is locked: nobody but you can open this chest."),
                    var l => Loc.F("{0} locked this chest. What is yours in it you can still take out.", l.By),
                });
            status.AddThemeColorOverride("font_color", note != null ? UiTheme.Accent : UiTheme.Ink);
            shownBag = bag.Revision;
        }

        /// <summary>Beside the chest's name: a lock to buy, one's own to turn, or whose it is.</summary>
        void LockButton(Bag bag)
        {
            foreach (var c in lockRow.GetChildren()) if (c != sideHead) { lockRow.RemoveChild(c); c.QueueFree(); }
            if (With.Shows) return;
            var on = With.Lock;
            if (on == null)
            {
                bool can = bag.Coins >= Stores.LockCost;
                var buy = UiTheme.Button("lock", Loc.F("Buy a lock: {0} coins", Stores.LockCost), () => Say(Feature.Fit(With)), size: 15);
                buy.Disabled = !can || Feature.Busy;
                buy.TooltipText = can ? Loc.T("With a lock on it you can lock this chest, so that nobody else opens it. You get the coins back if the chest goes.") : Loc.F("That costs {0} coins, and you have {1}", Stores.LockCost, bag.Coins);
                lockRow.AddChild(buy);
            }
            else if (on.Owner == Feature.Me)
            {
                bool shut = on.Shut;
                var turn = UiTheme.Button(shut ? "lock" : "unlock", shut ? Loc.T("Unlock") : Loc.T("Lock the chest"), () => Say(Feature.Turn(With, !shut)), shut ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 15);
                turn.Disabled = Feature.Busy;
                turn.TooltipText = shut ? Loc.T("Locked: only you can open it") : Loc.T("Not locked: anybody can open it");
                lockRow.AddChild(turn);
            }
            else
            {
                var whose = Bold(Loc.F("{0}'s lock", on.By), 15, UiTheme.Cream);
                whose.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                lockRow.AddChild(whose);
            }
        }

        PanelContainer Slot(string id, int count, bool many, Color back, Color line, bool can, string tip, Action<bool> press, int size)
        {
            var inside = new Control { CustomMinimumSize = new Vector2(size - 6, size - 6), MouseFilter = MouseFilterEnum.Ignore };
            var pocket = UiTheme.Panel(inside, UiTheme.Box(back, line, 2, 12, 3, 0));
            pocket.CustomMinimumSize = new Vector2(size, size);
            if (id == null) { pocket.MouseFilter = MouseFilterEnum.Ignore; return pocket; }
            var pic = new TextureRect
            {
                Texture = BagItems.All.Has(id) ? pictures.Of(id) : null, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore, Modulate = can ? Colors.White : new Color(1, 1, 1, 0.35f),
            };
            pic.SetAnchorsPreset(LayoutPreset.FullRect);
            inside.AddChild(pic);
            if (many)
            {
                var l = Bold(count.ToString(), 15);
                l.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
                l.GrowHorizontal = GrowDirection.Begin; l.GrowVertical = GrowDirection.Begin;
                inside.AddChild(l);
            }
            pocket.MouseFilter = MouseFilterEnum.Stop;
            pocket.TooltipText = tip;
            pocket.Name = "Slot_" + id;
            if (press == null) return pocket;
            pocket.MouseDefaultCursorShape = CursorShape.PointingHand;
            pocket.MouseEntered += () => pocket.AddThemeStyleboxOverride("panel", UiTheme.Box(Lit, UiTheme.Accent, 2, 12, 3, 0));
            pocket.MouseExited += () => pocket.AddThemeStyleboxOverride("panel", UiTheme.Box(back, line, 2, 12, 3, 0));
            pocket.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb) press(mb.ShiftPressed); };
            return pocket;
        }

        Control BagPocket(BagEntry e)
        {
            if (e == null) return Slot(null, 0, false, Lining, Line, false, null, null, Pocket);
            var item = BagItems.All.Get(e.Id);
            bool can = Stores.Storable(item);
            string id = e.Id;
            return Slot(id, e.Count, e.Count > 1, Paper, Line, can, Loc.T(item.Name) + (can ? "" : "\n" + Loc.T("That stays with whoever found it")),
                can ? all => Say(Feature.Put(With, id, all ? Feature.Bag.Count(id) : 1)) : null, Pocket);
        }

        string About(Stored s)
        {
            string name = BagItems.All.Get(s.Id) is BagItem i ? Loc.T(i.Name) : s.Id;
            return name + "\n" + (s.Owner == Feature.Me ? Loc.F("Yours, since day {0}", s.Day) : Loc.F("From {0}, since day {1}", s.By, s.Day));
        }

        Control ChestPocket(int at)
        {
            var s = Feature.Stores.At(With.Key, at);
            // (in a chest somebody else locked one sees only what is one's own)
            if (s != null && s.Owner != Feature.Me && Feature.Stores.Barred(With.Key, Feature.Me)) s = null;
            return s == null ? Slot(null, 0, false, OakDark, OakDark, false, null, null, Pocket)
                : Slot(s.Id, s.Count, s.Count > 1, Paper, Line, true, About(s), all => Say(Feature.Take(With, at, all ? s.Count : 1)), Pocket);
        }

        Control ShowPlace(int at)
        {
            var s = Feature.Stores.At(With.Key, at);
            var col = UiTheme.VBox(4);
            bool mine = s?.Owner == Feature.Me;
            col.AddChild(s == null ? Slot(null, 0, false, VelvetDark, Brass, false, null, null, Place)
                : Slot(s.Id, 1, false, Paper, Brass, true, About(s) + (mine ? "\n" + Loc.T("Click to take it off") : ""), mine ? _ => Say(Feature.Take(With, at, 1)) : null, Place));
            var by = Bold(s == null ? Loc.T("Free") : s.By, 15, s == null ? new Color(UiTheme.Cream, 0.6f) : UiTheme.Cream);
            by.HorizontalAlignment = HorizontalAlignment.Center;
            by.CustomMinimumSize = new Vector2(Place, 0);
            by.ClipText = true;
            col.AddChild(by);
            return col;
        }
    }
}
