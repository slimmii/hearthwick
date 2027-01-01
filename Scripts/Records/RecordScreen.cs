// The record keeper's page (E by Osric: RecordsFeature.Place.cs): on the left everybody's best times, one's own lit up; on the right the
// steed, what one has to do, what it pays, and the button to begin (E). Esc closes.
using System;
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
        public RecordsFeature Feature;
        RecordKind kind = RecordKinds.Towns;
        Control head, foot;
        Label title;
        VBoxContainer list, detail;
        ScrollContainer scroll;
        SubViewport view;
        int shownRev = -1;
        string shownWhy;
        bool opened;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);
            var col = UiTheme.VBox(12);
            var panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8));
            panel.CustomMinimumSize = new Vector2(980, 0);
            center.AddChild(panel);

            head = UiTheme.HBox(10);
            head.AddChild(UiTheme.Icon("trophy", 34, UiTheme.Brown));
            title = UiTheme.Title("", 30);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(UiTheme.Label(Loc.F("kept by {0}", kind.Keeper), 16, UiTheme.Brown));
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            var left = UiTheme.VBox(6);
            left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            left.AddChild(UiTheme.Section(Loc.T("Names and times")));
            scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
            list = UiTheme.VBox(5);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var rows = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            rows.AddThemeConstantOverride("margin_right", 8);
            rows.AddChild(list);
            scroll.AddChild(rows);
            left.AddChild(scroll);
            body.AddChild(left);
            detail = UiTheme.VBox(9);
            var card = UiTheme.Panel(detail, UiTheme.Box(Color.FromHtml("#fffaf0"), UiTheme.Line, 2, 14, 14, 0));
            card.CustomMinimumSize = new Vector2(530, 0);
            body.AddChild(card);
            col.AddChild(body);

            foot = UiTheme.HBox(16);
            foot.AddChild(UiTheme.KeyHint(Loc.T("ride"), 14, UiTheme.Brown, GameInput.Interact));
            foot.AddChild(UiTheme.KeyHint(Loc.T("close"), 14, UiTheme.Brown, GameInput.Cancel));
            col.AddChild(foot);
            Resized += Refresh;
            Visible = false;
        }

        public void Open(RecordKind k)
        {
            kind = k;
            opened = false;
            Visible = true;
            Refresh();
        }

        public void Close() => Visible = false;

        void Ride()
        {
            if (Feature.Start(kind) is string why) GameWorld.Current.Toast(Loc.T(why));
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Feature.Revision != shownRev || Feature.Problem(kind) != shownWhy) Refresh();
            // (the press that opened the page does not begin)
            bool ready = opened;
            opened = true;
            if (ready && !GameInput.Typing && GameInput.JustPressed(GameInput.Interact)) Ride();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            Feature.Close();
            GetViewport().SetInputAsHandled();
        }

        bool Low => GetViewportRect().Size.Y < 850f;

        void Refresh()
        {
            if (!Visible) return;
            shownRev = Feature.Revision;
            shownWhy = Feature.Problem(kind);
            title.Text = Loc.T(kind.Name);
            UiTheme.Clear(list);
            var all = Feature.Book.Of(kind.Id);
            for (int i = 0; i < all.Count; i++) list.AddChild(Row(i + 1, all[i]));
            if (all.Count == 0) list.AddChild(UiTheme.Wrapped(Loc.T("Nobody yet.\nWill you be the first?"), 360, 18, UiTheme.Brown));
            UiTheme.Clear(detail);
            Detail();
        }

        Control Row(int place, RecordEntry e)
        {
            bool me = e.Key == Feature.Me;
            var row = UiTheme.HBox(10);
            var n = UiTheme.Title(place.ToString(), 20);
            n.CustomMinimumSize = new Vector2(34, 0);
            n.HorizontalAlignment = HorizontalAlignment.Right;
            n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            if (place <= 3) row.AddChild(UiTheme.Icon("trophy", 24, Color.FromHtml(place == 1 ? "#d99a1e" : place == 2 ? "#8b929c" : "#b06a3b")));
            else row.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0) });
            row.AddChild(n);
            var names = UiTheme.VBox(-4);
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var who = UiTheme.Title(e.Name, 18);
            who.ClipText = true;
            who.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            names.AddChild(who);
            names.AddChild(UiTheme.Label(e.Times == 1 ? Loc.F("on day {0}", e.Day) : Loc.F("on day {0}, ridden {1} times", e.Day, e.Times), 14, UiTheme.Brown));
            row.AddChild(names);
            var t = UiTheme.Title(RecordBook.Clock(e.Best), 20);
            t.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(t);
            return UiTheme.Panel(row, UiTheme.Box(me ? UiTheme.HoneyLight : Color.FromHtml("#fffaf0"), me ? UiTheme.Accent : UiTheme.Line, me ? 3 : 2, 12, 6, 0));
        }

        Texture2D Portrait()
        {
            if (view != null) return view.GetTexture();
            view = new SubViewport { OwnWorld3D = true, Size = new Vector2I(1000, 480), Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
            AddChild(view);
            PetPortraits.Light(view, PetPortraits.Backdrop);
            view.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(200, 200), Material = new StandardMaterial3D { AlbedoColor = PetPortraits.Backdrop, Roughness = 1f } } });
            var horse = new Horse { Puppet = true, Steed = true, Name = "Portrait" };
            horse.SetLook(RecordsFeature.SteedLook);
            horse.Ready += () => { DoorOpeners.Remove(horse); horse.CollisionLayer = 0; horse.CollisionMask = 0; horse.PuppetTo(Vector3.Zero, 0f, 0f); };
            view.AddChild(horse);
            var at = new Vector3(0, 1.22f, -0.25f);
            var cam = new Camera3D { Fov = 26f, Current = true };
            view.AddChild(cam);
            cam.Position = at + new Vector3(1f, 0.42f, -0.55f).Normalized() * 6.6f;
            cam.LookAt(at, Vector3.Up);
            return view.GetTexture();
        }

        void Detail()
        {
            var picture = new TextureRect { Texture = Portrait(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, CustomMinimumSize = new Vector2(500, Low ? 170 : 240), MouseFilter = MouseFilterEnum.Ignore };
            var frame = UiTheme.Panel(picture, UiTheme.Box(PetPortraits.Backdrop, UiTheme.Line, 1, 12, 3, 0));
            frame.ClipContents = true;
            detail.AddChild(frame);
            for (int i = 0; i < kind.Rules.Length; i++)
            {
                var row = UiTheme.HBox(8);
                var n = UiTheme.Title((i + 1).ToString(), 17);
                n.CustomMinimumSize = new Vector2(18, 0);
                n.SizeFlagsVertical = SizeFlags.ShrinkBegin;
                n.AddThemeColorOverride("font_color", UiTheme.Accent);
                row.AddChild(n);
                row.AddChild(UiTheme.Wrapped(Loc.T(kind.Rules[i]), 470, 16, UiTheme.Ink));
                detail.AddChild(row);
            }
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            // what it pays
            var pay = UiTheme.HBox(14);
            foreach (var (n, what) in new[] { (RecordResult.ForFinish, Loc.T("for finishing")), (RecordResult.ForBetter, Loc.T("for your best time")), (RecordResult.ForRecord, Loc.T("for the record")) })
            {
                var one = UiTheme.HBox(5);
                one.AddChild(new CoinIcon { CustomMinimumSize = new Vector2(22, 22), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                one.AddChild(UiTheme.Title((n == RecordResult.ForFinish ? "" : "+") + n, 18));
                var l = UiTheme.Label(what, 14, UiTheme.Brown);
                l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                one.AddChild(l);
                pay.AddChild(one);
            }
            detail.AddChild(pay);
            if (shownWhy != null) { var no = UiTheme.Wrapped(Loc.T(shownWhy), 498, 15, UiTheme.Accent); no.AddThemeFontOverride("font", UiTheme.Bold); detail.AddChild(no); }
            var ride = UiTheme.Button("horse", Loc.F("Ride {0}", RecordKinds.Steed), Ride, UiTheme.ButtonLook.Main);
            ride.Disabled = shownWhy != null;
            detail.AddChild(ride);
        }
    }
}
