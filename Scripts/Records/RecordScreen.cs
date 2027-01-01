// The record keeper's page (E by Osric: RecordsFeature.Place.cs): on the left the races one can ride, which of them one rode already, and the
// horse that is the prize for riding them all; in the middle everybody's best times in the one picked, one's own lit up; on the right the
// steed, what one has to do, what it pays, and the button to begin (E). W / S or a click pick, Esc closes. All of it is made once and then told
// what changed (a page put together anew at every press costs frames on a slow card).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Pets;
using Hearthwick.Records.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Records
{
    public sealed partial class RecordScreen : Control, IPage
    {
        /// <summary>So many names are listed at most (and one's own, wherever it stands).</summary>
        const int Most = 50;
        static readonly Color Paper = Color.FromHtml("#fffaf0");
        public RecordsFeature Feature;
        RecordKind kind;
        Label title, empty, no, prizeText;
        VBoxContainer races, list, detail;
        ScrollContainer scroll;
        CenterContainer center;
        PanelContainer panel;
        TextureRect picture, prizePicture;
        readonly List<Race> rows = new();
        readonly List<Line> lines = new();
        readonly List<Label> rules = new();
        readonly Label[] pays = new Label[3];
        Button go;
        (int, string, string) shown;
        bool opened, low;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);
            var col = UiTheme.VBox(12);
            panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8));
            panel.CustomMinimumSize = new Vector2(1120, 0);
            center.AddChild(panel);

            var head = UiTheme.HBox(10);
            head.AddChild(UiTheme.Icon("trophy", 34, UiTheme.Brown));
            title = UiTheme.Title("", 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(UiTheme.Label(Loc.F("kept by {0}", RecordKinds.Towns.Keeper), 16, UiTheme.Brown));
            col.AddChild(head);

            var body = UiTheme.HBox(14);
            var left = UiTheme.VBox(6);
            left.CustomMinimumSize = new Vector2(274, 0);
            left.AddChild(UiTheme.Section(Loc.T("The races")));
            left.AddChild(races = UiTheme.VBox(5));
            left.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            left.AddChild(PrizeCard());
            body.AddChild(left);

            var middle = UiTheme.VBox(6);
            middle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            middle.AddChild(UiTheme.Section(Loc.T("Names and times")));
            scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
            list = UiTheme.VBox(5);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            list.AddChild(empty = UiTheme.Wrapped(Loc.T("Nobody yet.\nWill you be the first?"), 290, 18, UiTheme.Brown));
            var inset = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            inset.AddThemeConstantOverride("margin_right", 8);
            inset.AddChild(list);
            scroll.AddChild(inset);
            middle.AddChild(scroll);
            body.AddChild(middle);

            detail = UiTheme.VBox(9);
            var card = UiTheme.Panel(detail, UiTheme.Box(Paper, UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(470, 0);
            body.AddChild(card);
            col.AddChild(body);
            MakeDetail();
            foreach (var k in Feature.Kinds) rows.Add(new Race(this, k));

            var foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("choose"), 14, UiTheme.Brown, GameInput.Forward, GameInput.Back));
            foot.AddChild(UiTheme.KeyHint(Loc.T("ride"), 14, UiTheme.Brown, GameInput.Interact));
            foot.AddChild(UiTheme.KeyHint(Loc.T("close"), 14, UiTheme.Brown, GameInput.Cancel));
            col.AddChild(foot);
            Resized += Fit;
            panel.Resized += Squeeze;
            Visible = false;
        }

        /// <summary>Opens on the race picked last; the first time on one not ridden yet.</summary>
        public void Open()
        {
            if (Feature.Kinds.Count == 0) return;
            if (kind == null || Feature.Book.Of(kind.Id, Feature.Me, out _) != null)
            {
                RecordKind todo = null;
                foreach (var k in Feature.Kinds) if (todo == null && Feature.Book.Of(k.Id, Feature.Me, out _) == null) todo = k;
                kind = todo ?? kind ?? Feature.Kinds[^1];
            }
            opened = false;
            Visible = true;
            Fit();
            Refresh();
        }

        public void Close() => Visible = false;

        public void Select(RecordKind k) { if (k == null || k == kind) return; kind = k; scroll.ScrollVertical = 0; Refresh(); }
        void Step(int by)
        {
            var all = Feature.Kinds;
            int i = 0;
            while (i < all.Count - 1 && all[i] != kind) i++;
            Select(all[Math.Clamp(i + by, 0, all.Count - 1)]);
        }

        void Ride() { if (Feature.Start(kind) is string why) GameWorld.Current.Toast(Loc.T(why)); }

        (int, string, string) Now => (Feature.Revision, kind.Id, Feature.Problem(kind));

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Now != shown) Refresh();
            // (the press that opened the page does not begin; the prize's portrait is made a frame later than the steed's)
            bool ready = opened;
            opened = true;
            if (ready && prizePicture.Texture == null) prizePicture.Texture = Portrait(HorsesFeature.PrizeLook, new Vector2I(520, 300));
            if (!ready || GameInput.Typing) return;
            if (GameInput.JustPressed(GameInput.Forward)) Step(-1);
            else if (GameInput.JustPressed(GameInput.Back)) Step(1);
            else if (GameInput.JustPressed(GameInput.Interact)) Ride();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        /// <summary>Smaller pictures where the window is low.</summary>
        void Fit()
        {
            low = GetViewportRect().Size.Y < 850f;
            picture.CustomMinimumSize = new Vector2(440, low ? 140 : 210);
            prizePicture.CustomMinimumSize = new Vector2(240, low ? 90 : 140);
            Squeeze();
        }

        /// <summary>The whole page drawn smaller where the window has no room for it (the interface at its largest, in a small window).</summary>
        void Squeeze()
        {
            var room = GetViewportRect().Size - new Vector2(16f, 16f);
            float s = Mathf.Min(1f, Mathf.Min(room.X / Mathf.Max(panel.Size.X, 1f), room.Y / Mathf.Max(panel.Size.Y, 1f)));
            center.PivotOffset = center.Size / 2f;
            center.Scale = new Vector2(s, s);
        }

        void Refresh()
        {
            if (!Visible) return;
            shown = Now;
            picture.Texture ??= Portrait(RecordsFeature.SteedLook, new Vector2I(900, 430));
            title.Text = kind.Title;
            foreach (var r in rows) r.Tell(this);

            var all = Feature.Book.Of(kind.Id);
            empty.Visible = all.Count == 0;
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (i >= Most && all[i].Key != Feature.Me) continue;
                if (n == lines.Count) lines.Add(new Line(list));
                lines[n++].Tell(i + 1, all[i], all[i].Key == Feature.Me);
            }
            for (int i = n; i < lines.Count; i++) lines[i].Box.Visible = false;

            for (int i = 0; i < rules.Count; i++) rules[i].Text = kind.Rule(i);
            pays[0].Text = kind.ForFinish.ToString(); pays[1].Text = "+" + kind.ForBetter; pays[2].Text = "+" + kind.ForRecord;
            string why = shown.Item3;
            no.Visible = why != null;
            if (why != null) no.Text = Loc.T(why);
            go.Disabled = why != null;
            prizeText.Text = Feature.MyPrize is { } h ? Loc.F("You rode every race: {0} is yours.", h.Look.Name)
                : Loc.F("Ride every race once, and {0} is yours for good. {1} of {2} ridden.", RecordKinds.Prize, Feature.Ridden, Feature.Kinds.Count);
        }

        /// <summary>A race on the list: made once, then told whether it is the one picked and whether one rode it.</summary>
        sealed class Race
        {
            static StyleBox plain, picked;
            readonly RecordKind kind;
            readonly PanelContainer panel;
            readonly TextureRect icon;
            readonly Label best;
            bool on, done;

            public Race(RecordScreen page, RecordKind k)
            {
                kind = k;
                plain ??= UiTheme.Box(Paper, UiTheme.Line, 2, 12, 7, 0);
                picked ??= UiTheme.Box(UiTheme.HoneyLight, UiTheme.Accent, 3, 12, 7, 0);
                var row = UiTheme.HBox(9);
                row.AddChild(icon = UiTheme.Icon(k.To == null ? "trophy" : "horse", 28, UiTheme.Brown));
                var words = UiTheme.VBox(-3);
                words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                words.AddChild(UiTheme.Title(k.Town ?? Loc.T(k.Name), 18));
                words.AddChild(best = UiTheme.Label("", 14, UiTheme.Brown));
                row.AddChild(words);
                row.MouseFilter = MouseFilterEnum.Ignore;
                foreach (var c in row.GetChildren()) if (c is Control x) x.MouseFilter = MouseFilterEnum.Ignore;
                panel = UiTheme.Panel(row, plain).Called(k.English);
                panel.MouseFilter = MouseFilterEnum.Stop;
                panel.MouseDefaultCursorShape = CursorShape.PointingHand;
                panel.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) page.Select(k); };
                page.races.AddChild(panel);
            }

            public void Tell(RecordScreen page)
            {
                bool nowOn = kind == page.kind;
                if (nowOn != on) panel.AddThemeStyleboxOverride("panel", (on = nowOn) ? picked : plain);
                var mine = page.Feature.Book.Of(kind.Id, page.Feature.Me, out _);
                if (mine != null != done)
                {
                    done = mine != null;
                    icon.Texture = Icons.Get(done ? "check" : kind.To == null ? "trophy" : "horse", 28, done ? UiTheme.Leaf : UiTheme.Brown);
                }
                // (as the crow flies, to the nearest ten)
                float m = MathF.Round(kind.Metres / 10f) * 10f;
                best.Text = mine == null ? Loc.F("{0:0} m, not ridden yet", m) : Loc.F("{0:0} m, your best {1}", m, RecordBook.Clock(mine.Best));
            }
        }

        /// <summary>A name in the book: its place, when, how often, the time.</summary>
        sealed class Line
        {
            static StyleBox plain, lit;
            static readonly Color[] cups = { Color.FromHtml("#d99a1e"), Color.FromHtml("#8b929c"), Color.FromHtml("#b06a3b") };
            public readonly PanelContainer Box;
            readonly TextureRect cup;
            readonly Label place, who, when, time;
            bool me;
            int cupOf;

            public Line(Control list)
            {
                plain ??= UiTheme.Box(Paper, UiTheme.Line, 2, 12, 6, 0);
                lit ??= UiTheme.Box(UiTheme.HoneyLight, UiTheme.Accent, 3, 12, 6, 0);
                var row = UiTheme.HBox(7);
                row.AddChild(cup = UiTheme.Icon("trophy", 22, cups[0]));
                place = UiTheme.Title("", 19);
                place.CustomMinimumSize = new Vector2(24, 0);
                place.HorizontalAlignment = HorizontalAlignment.Right;
                place.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(place);
                var names = UiTheme.VBox(-4);
                names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                who = UiTheme.Title("", 18);
                when = UiTheme.Label("", 13, UiTheme.Brown);
                foreach (var l in new[] { who, when }) { l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; names.AddChild(l); }
                row.AddChild(names);
                time = UiTheme.Title("", 19);
                time.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(time);
                list.AddChild(Box = UiTheme.Panel(row, plain));
            }

            public void Tell(int at, RecordEntry e, bool mine)
            {
                Box.Visible = true;
                if (mine != me) Box.AddThemeStyleboxOverride("panel", (me = mine) ? lit : plain);
                int c = at <= 3 ? at - 1 : -1;
                if (c != cupOf) { cupOf = c; cup.Modulate = new Color(1, 1, 1, c < 0 ? 0f : 1f); if (c >= 0) cup.Texture = Icons.Get("trophy", 22, cups[c]); }
                place.Text = at.ToString();
                who.Text = e.Name;
                when.Text = e.Times == 1 ? Loc.F("on day {0}", e.Day) : Loc.F("on day {0}, ridden {1} times", e.Day, e.Times);
                time.Text = RecordBook.Clock(e.Best);
            }
        }

        static TextureRect Picture() => new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
        static Control Frame(TextureRect p)
        {
            var f = UiTheme.Panel(p, UiTheme.Box(PetPortraits.Backdrop, UiTheme.Line, 1, 12, 3, 0));
            f.ClipContents = true;
            return f;
        }

        Control PrizeCard()
        {
            var col = UiTheme.VBox(6);
            col.AddChild(Frame(prizePicture = Picture()));
            col.AddChild(prizeText = UiTheme.Wrapped("", 240, 15, UiTheme.Ink));
            return UiTheme.Panel(col, UiTheme.Box(Paper, UiTheme.Line, 2, 14, 10, 0));
        }

        /// <summary>A horse of that look in a little world of its own, drawn once.</summary>
        Texture2D Portrait(HorseLook look, Vector2I size)
        {
            var view = new SubViewport { OwnWorld3D = true, Size = size, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
            AddChild(view);
            PetPortraits.Light(view, PetPortraits.Backdrop);
            view.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(200, 200), Material = new StandardMaterial3D { AlbedoColor = PetPortraits.Backdrop, Roughness = 1f } } });
            var horse = new Horse { Puppet = true, Steed = true, Name = "Portrait" };
            horse.SetLook(look);
            horse.Ready += () => { DoorOpeners.Remove(horse); horse.CollisionLayer = 0; horse.CollisionMask = 0; horse.PuppetTo(Vector3.Zero, 0f, 0f); };
            view.AddChild(horse);
            var at = new Vector3(0, 1.22f, -0.25f);
            var cam = new Camera3D { Fov = 23f, Current = true };
            view.AddChild(cam);
            cam.Position = at + new Vector3(1f, 0.42f, -0.55f).Normalized() * 6.6f;
            cam.LookAt(at, Vector3.Up);
            return view.GetTexture();
        }

        void MakeDetail()
        {
            detail.AddChild(Frame(picture = Picture()));
            for (int i = 0; i < RecordKinds.Towns.Rules.Length; i++)
            {
                var row = UiTheme.HBox(8);
                var n = UiTheme.Title((i + 1).ToString(), 17);
                n.CustomMinimumSize = new Vector2(18, 0);
                n.SizeFlagsVertical = SizeFlags.ShrinkBegin;
                n.AddThemeColorOverride("font_color", UiTheme.Accent);
                row.AddChild(n);
                var l = UiTheme.Wrapped("", 410, 16, UiTheme.Ink);
                rules.Add(l);
                row.AddChild(l);
                detail.AddChild(row);
            }
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            // what it pays
            var pay = UiTheme.HBox(10);
            string[] what = { Loc.T("for finishing"), Loc.T("for your best time"), Loc.T("for the record") };
            for (int i = 0; i < 3; i++)
            {
                var one = UiTheme.HBox(4);
                one.AddChild(new CoinIcon { CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                one.AddChild(pays[i] = UiTheme.Title("", 17));
                var l = UiTheme.Label(what[i], 13, UiTheme.Brown);
                l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                one.AddChild(l);
                pay.AddChild(one);
            }
            detail.AddChild(pay);
            detail.AddChild(no = UiTheme.Wrapped("", 440, 15, UiTheme.Accent));
            no.AddThemeFontOverride("font", UiTheme.Bold);
            detail.AddChild(go = UiTheme.Button("horse", Loc.F("Ride {0}", RecordKinds.Steed), Ride, UiTheme.ButtonLook.Main));
        }
    }
}
