// The gift page (R in front of a villager or resident: FriendsFeature.cs). Over it who it is for and the hearts, the next one
// filling up; on the left what in the bag can be given, each with what one knows they think of it; on the right the one
// picked: its picture, what they think of it as far as one knows, and the button to give it (E). Under it all one has
// learnt of their tastes. W / S or a click pick, Esc closes. The player stands still, and so do they.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Friends.Model;
using Hearthwick.UI;

namespace Hearthwick.Friends
{
    /// <summary>Five hearts in a row: full ones pink, the one filling up filled from below, the rest pale.</summary>
    public sealed partial class HeartsBar : Control
    {
        int hearts;
        float part;
        public float Each = 28f;
        static readonly Color Pale = Color.FromHtml("#f3d9cf");

        public void Set(int full, float fraction)
        {
            hearts = full;
            part = Mathf.Clamp(fraction, 0f, 1f);
            CustomMinimumSize = new Vector2(Friendship.MaxHearts * (Each + 6f), Each + 4f);
            QueueRedraw();
        }

        static Vector2[] Shape(Vector2 c, float size)
        {
            const int n = 32;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.Tau;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3), y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts[i] = c + new Vector2(x, -y - 2.5f) * (size / 34f);
            }
            return pts;
        }

        public override void _Draw()
        {
            for (int i = 0; i < Friendship.MaxHearts; i++)
            {
                var c = new Vector2(i * (Each + 6f) + Each * 0.5f + 3f, Each * 0.5f + 2f);
                var h = Shape(c, Each);
                DrawColoredPolygon(h, i < hearts ? Hearts.Pink : Pale);
                if (i == hearts && part > 0f)
                {
                    // (the one filling up, from below)
                    float top = c.Y + Each * 0.5f - Each * part;
                    var rect = new[] { new Vector2(c.X - Each, top), new Vector2(c.X + Each, top), new Vector2(c.X + Each, c.Y + Each), new Vector2(c.X - Each, c.Y + Each) };
                    foreach (var piece in Geometry2D.IntersectPolygons(h, rect)) DrawColoredPolygon(piece, Hearts.Pink.Lerp(Pale, 0.25f));
                }
                var line = new Vector2[h.Length + 1];
                h.CopyTo(line, 0);
                line[h.Length] = h[0];
                DrawPolyline(line, UiTheme.Brown, 2f, true);
            }
        }
    }

    public sealed partial class GiftScreen : Control, IPage
    {
        static readonly Color Line = Color.FromHtml("#e2cfa9"), Paper = Color.FromHtml("#fffaf0"), Pick = Color.FromHtml("#ffe9b8");
        static readonly Color Good = Color.FromHtml("#3f8a3a"), Poor = UiTheme.Mute;

        public FriendsFeature Feature;
        public IBefriendable With { get; private set; }
        public string Selected { get; private set; }
        readonly BagPictures pictures = new() { Name = "Pictures" };
        VBoxContainer list, detail;
        PanelContainer card;
        Label title, sub, knows, today;
        HeartsBar bar;
        Tastes tastes;
        int shownRev = -1, shownBook = -1;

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

            var head = UiTheme.HBox(14);
            title = Bold("", 30);
            head.AddChild(title);
            bar = new HeartsBar { SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            head.AddChild(bar);
            sub = UiTheme.Label("", 17, UiTheme.Brown);
            sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            sub.HorizontalAlignment = HorizontalAlignment.Right;
            head.AddChild(sub);
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(440, 380), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            list = UiTheme.VBox(6);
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

            var known = UiTheme.VBox(4);
            today = Bold("", 16, UiTheme.Accent);
            known.AddChild(today);
            knows = UiTheme.Label("", 16, UiTheme.Ink);
            knows.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            knows.CustomMinimumSize = new Vector2(800, 0);
            known.AddChild(knows);
            col.AddChild(UiTheme.Panel(known, UiTheme.Box(UiTheme.CreamDark, Line, 2, 12, 8, 0)));
            var foot = UiTheme.HBox(16);
            void Hint(string text, params string[] inputs)
            {
                var h = UiTheme.HBox(5);
                foreach (var i in inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), 13));
                h.AddChild(Bold(text, 14, UiTheme.Brown));
                foot.AddChild(h);
            }
            Hint(Loc.T("choose"), GameInput.Forward, GameInput.Back);
            Hint(Loc.T("give"), GameInput.Interact);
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

        Friend Friend => Feature.Of(With);

        /// <summary>What they think of a thing as far as one knows (null: one does not know yet).</summary>
        Taste? Known(BagItem item)
        {
            var kind = Gifts.KindOf(item);
            if (kind == null || Friend is not Friend f || !f.Known.Contains(kind.Value)) return null;
            var t = tastes.Of(item);
            return t == Taste.Favourite && !f.KnowsFavourite ? Taste.Loved : t;
        }

        /// <summary>The best one knows of first, then the shops' gifts, then the rest.</summary>
        List<BagEntry> Goods => Feature.Giftable.OrderByDescending(e => Known(BagItems.All.Get(e.Id)) is Taste t ? Tastes.Points(t, true) : 15)
            .ThenByDescending(e => Gifts.Bought(BagItems.All.Get(e.Id))).ThenBy(e => Loc.T(BagItems.All.Get(e.Id).Name)).ToList();

        public void Open(IBefriendable f)
        {
            With = f;
            tastes = Tastes.Of(f.TasteSeed);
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

        bool GaveToday => Feature.Book.GaveToday(FriendsFeature.KeyOf(With), Feature.TradeDay);

        void Give()
        {
            if (Selected == null || GaveToday) return;
            Feature.GiveFromPage(Selected);
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            var bag = GameWorld.Current?.Feature<BagFeature>()?.Bag;
            if (bag != null && bag.Revision != shownRev || Feature.Book.Revision != shownBook) Refresh();
            if (GameInput.Typing) return;
            var goods = Goods;
            int i = goods.FindIndex(e => e.Id == Selected);
            if (goods.Count > 0 && GameInput.JustPressed(GameInput.Forward)) Select(goods[Math.Max(0, i - 1)].Id);
            else if (goods.Count > 0 && GameInput.JustPressed(GameInput.Back)) Select(goods[Math.Min(goods.Count - 1, i + 1)].Id);
            else if (GameInput.JustPressed(GameInput.Interact)) { if (opened) Give(); }
            opened = true;
        }
        /// <summary>The press that opened the page does not give.</summary>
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

        static string TasteTag(Taste t) => t switch
        {
            Taste.Favourite => Loc.T("favourite!"), Taste.Loved => Loc.T("loves it"), Taste.Liked => Loc.T("likes it"), Taste.Neutral => Loc.T("doesn't mind"), _ => Loc.T("not for them"),
        };
        static Color TasteColor(Taste t) => t switch { Taste.Favourite => UiTheme.Accent, Taste.Loved or Taste.Liked => Good, Taste.Neutral => UiTheme.Ink, _ => Poor };

        void Refresh()
        {
            if (!Visible || With == null) return;
            var goods = Goods;
            if (!goods.Any(e => e.Id == Selected)) Selected = goods.FirstOrDefault()?.Id;
            shownRev = GameWorld.Current?.Feature<BagFeature>()?.Bag.Revision ?? -1;
            shownBook = Feature.Book.Revision;
            var f = Friend;
            string name = With.FriendName;
            title.Text = name;
            int hearts = f?.Hearts ?? 0;
            bar.Set(hearts, (f?.Toward ?? 0) / (float)Friendship.PerHeart);
            sub.Text = hearts >= Friendship.MaxHearts ? Loc.T("Best friends!") : Loc.F("{0} more to the next heart", Friendship.PerHeart - (f?.Toward ?? 0));

            UiTheme.Clear(list);
            foreach (var e in goods) list.AddChild(RowOf(e));
            if (goods.Count == 0)
            {
                var none = UiTheme.Label(Loc.T("There is nothing in your bag to give.\n\nEvery town has a gift shop on its plaza: buy something there with the coins the traders pay you. Something you found or caught will do too, but it only counts for half."), 17, UiTheme.Brown);
                none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                none.CustomMinimumSize = new Vector2(420, 0);
                list.AddChild(none);
            }
            UiTheme.Clear(detail);
            card.Visible = Selected != null;
            if (Selected != null) Detail(BagItems.All.Get(Selected));

            today.Text = GaveToday ? Loc.F("{0} had a gift from you today. Come back tomorrow!", name) : "";
            today.Visible = GaveToday;
            var said = new List<string>();
            foreach (var k in Gifts.Kinds)
                if (f?.Known.Contains(k) == true)
                    said.Add(tastes.Of(k) switch
                    {
                        Taste.Loved => Loc.F("loves {0}", Loc.T(Gifts.Called(k))), Taste.Liked => Loc.F("likes {0}", Loc.T(Gifts.Called(k))),
                        Taste.Disliked => Loc.F("doesn't care for {0}", Loc.T(Gifts.Called(k))), _ => Loc.F("doesn't mind {0}", Loc.T(Gifts.Called(k))),
                    });
            if (f?.KnowsFavourite == true) said.Add(Loc.F("loves a {0} most of all", Loc.T(BagItems.All.Get(tastes.Favourite).Name).ToLowerInvariant()));
            knows.Text = said.Count == 0 ? Loc.F("You don't know yet what {0} likes. Give them something and see!", name) : Loc.F("{0}: {1}.", name, string.Join("; ", said));
        }

        Control RowOf(BagEntry e)
        {
            var item = BagItems.All.Get(e.Id);
            bool on = e.Id == Selected;
            var row = UiTheme.HBox(10);
            row.AddChild(Framed(Picture(e.Id, 50), 2));
            var name = Bold($"{Loc.T(item.Name)}  x{e.Count}", 19);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            row.AddChild(name);
            var t = Known(item);
            var tag = UiTheme.Label(t is Taste k ? TasteTag(k) : "?", 15, t is Taste k2 ? TasteColor(k2) : Poor);
            tag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(tag);
            if (!Gifts.Bought(item))
            {
                var half = UiTheme.Label(Loc.T("half"), 14, Poor);
                half.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(half);
            }
            var p = UiTheme.Panel(row, UiTheme.Box(on ? Pick : Paper, on ? UiTheme.Accent : Line, on ? 3 : 2, 12, 8, 0));
            p.MouseFilter = MouseFilterEnum.Stop;
            p.MouseDefaultCursorShape = CursorShape.PointingHand;
            foreach (var c in row.GetChildren()) if (c is Control ctl) ctl.MouseFilter = MouseFilterEnum.Ignore;
            row.MouseFilter = MouseFilterEnum.Ignore;
            string id = e.Id;
            p.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
            return p;
        }

        void Detail(BagItem item)
        {
            string name = With.FriendName;
            var kind = Gifts.KindOf(item);
            string what = kind is GiftKind g ? Loc.T(Gifts.Called(g)) : "";
            detail.AddChild(Framed(Picture(item.Id, 180), 4));
            detail.AddChild(Bold(Loc.T(item.Name), 24));
            string why = Known(item) switch
            {
                Taste.Favourite => Loc.F("{0}'s favourite thing of all!", name),
                Taste.Loved => Loc.F("{0} loves {1}.", name, what),
                Taste.Liked => Loc.F("{0} likes {1}.", name, what),
                Taste.Neutral => Loc.F("{0} doesn't mind {1} either way.", name, what),
                Taste.Disliked => Loc.F("{0} doesn't care for {1}: it would count for nothing.", name, what),
                _ => Loc.F("You don't know yet what {0} thinks of {1}.", name, what),
            };
            if (!Gifts.Bought(item)) why += " " + Loc.T("Something you found or caught counts for half.");
            var about = UiTheme.Label(why, 16, UiTheme.Ink);
            about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            about.CustomMinimumSize = new Vector2(330, 48);
            detail.AddChild(about);
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            var give = UiTheme.Button("gift", Loc.F("Give it to {0}", name), Give, UiTheme.ButtonLook.Main);
            give.Disabled = GaveToday;
            detail.AddChild(give);
        }
    }
}
