// The bag's page (I, or the pause menu): an open leather bag with a pocket for each kind of thing on the left, and on
// the right the one picked: turning round slowly, its name, what there is to say about it, where it was found. The arrow
// keys (WASD) or a click pick, I or Esc closes. The player stands still while it is open; the game goes on.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Pets;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Bags
{
    public sealed partial class BagScreen : Control, IPage
    {
        const int Columns = 4, Rows = 4, Pocket = 88;
        static readonly Color Leather = Color.FromHtml("#8f5f3c"), LeatherDark = Color.FromHtml("#5f3c25"), Lining = Color.FromHtml("#6f472c");
        static readonly Color Thread = Color.FromHtml("#e8c992"), Pick = Color.FromHtml("#ffe9b8"), Backdrop = Color.FromHtml("#efe2c4");

        public BagFeature Feature;
        public string Selected { get; private set; }
        GridContainer grid;
        VBoxContainer detail;
        readonly Dictionary<string, (SubViewport View, Node3D Turn)> views = new();
        int shownRev = -1;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);

            var col = UiTheme.VBox(14);
            var panel = UiTheme.Panel(col, UiTheme.Box(Leather, LeatherDark, 4, 30, 30, 10));
            center.AddChild(panel);
            panel.AddChild(new Stitching { MouseFilter = MouseFilterEnum.Ignore });   // (over the leather, along its edge)

            var title = UiTheme.Label(Loc.T("Bag"), 32, UiTheme.Cream);
            title.AddThemeFontOverride("font", UiTheme.Bold);
            col.AddChild(title);

            var body = UiTheme.HBox(20);
            grid = new GridContainer { Columns = Columns, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            grid.AddThemeConstantOverride("h_separation", 10);
            grid.AddThemeConstantOverride("v_separation", 10);
            body.AddChild(grid);
            detail = UiTheme.VBox(8);
            var card = UiTheme.Panel(detail, UiTheme.Box(UiTheme.Cream, LeatherDark, 2, 16, 18, 3));
            card.CustomMinimumSize = new Vector2(360, 400);
            body.AddChild(card);
            col.AddChild(body);

            var foot = UiTheme.HBox(16);
            void Hint(string text, params string[] inputs)
            {
                var h = UiTheme.HBox(5);
                foreach (var i in inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), 13));
                var l = UiTheme.Label(text, 14, UiTheme.Cream);
                l.AddThemeFontOverride("font", UiTheme.Bold);
                h.AddChild(l);
                foot.AddChild(h);
            }
            Hint(Loc.T("choose"), GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right);
            Hint(Loc.T("close"), BagFeature.Action);
            col.AddChild(foot);
            Visible = false;
        }

        List<BagEntry> Items => Feature.Bag.Known.ToList();

        public void Open(string select = null)
        {
            Visible = true;
            if (select != null) Selected = select;
            Refresh();
        }

        public void Close() => Visible = false;

        public void Select(string id)
        {
            if (Selected == id || !Feature.Bag.Has(id)) return;
            Selected = id;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            if (Feature.Bag.Revision != shownRev) Refresh();
            foreach (var (_, turn) in views.Values) turn.RotateY((float)delta * 0.9f);
            if (GameInput.Typing) return;
            int step = (GameInput.JustPressed(GameInput.Right) ? 1 : 0) - (GameInput.JustPressed(GameInput.Left) ? 1 : 0)
                + (GameInput.JustPressed(GameInput.Back) ? Columns : 0) - (GameInput.JustPressed(GameInput.Forward) ? Columns : 0);
            var items = Items;
            int at = items.FindIndex(e => e.Id == Selected) + step;
            if (step != 0 && at >= 0 && at < items.Count) Select(items[at].Id);
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(GameInput.Cancel)) return;
            Feature.Toggle(false);
            GetViewport().SetInputAsHandled();
        }

        public void Refresh()
        {
            if (!Visible) return;
            var items = Items;
            if (!Feature.Bag.Has(Selected)) Selected = items.FirstOrDefault()?.Id;
            if (Selected != null) Feature.Bag.MarkSeen(Selected);
            shownRev = Feature.Bag.Revision;

            UiTheme.Clear(grid);
            for (int i = 0; i < Math.Max(Columns * Rows, items.Count); i++) grid.AddChild(PocketOf(i < items.Count ? items[i] : null));
            UiTheme.Clear(detail);
            if (Feature.Bag.Get(Selected) is BagEntry e) Detail(e);
            else
            {
                var none = UiTheme.Label(Loc.T("Your bag is empty.\n\nWhat you find on your way goes in here. They say the sea keeps the best things for herself..."), 17, UiTheme.Brown);
                none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                none.SizeFlagsVertical = SizeFlags.ExpandFill;
                none.VerticalAlignment = VerticalAlignment.Center;
                none.HorizontalAlignment = HorizontalAlignment.Center;
                detail.AddChild(none);
            }
        }

        Control PocketOf(BagEntry e)
        {
            bool on = e != null && e.Id == Selected;
            var box = UiTheme.Box(e == null ? Lining : Backdrop, on ? UiTheme.Accent : LeatherDark, on ? 4 : 2, 16, 4, 0);
            var inside = new Control { CustomMinimumSize = new Vector2(Pocket - 8, Pocket - 8), MouseFilter = MouseFilterEnum.Ignore };
            var pocket = UiTheme.Panel(inside, box);
            pocket.CustomMinimumSize = new Vector2(Pocket, Pocket);
            if (e == null) { pocket.MouseFilter = MouseFilterEnum.Ignore; return pocket; }
            var pic = new TextureRect
            {
                Texture = View(e.Id).GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            pic.SetAnchorsPreset(LayoutPreset.FullRect);
            inside.AddChild(pic);
            if (e.Count > 1)
            {
                var n = UiTheme.Label(e.Count.ToString(), 15);
                n.AddThemeFontOverride("font", UiTheme.Bold);
                n.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
                n.GrowHorizontal = GrowDirection.Begin; n.GrowVertical = GrowDirection.Begin;
                inside.AddChild(n);
            }
            if (!e.Seen)
            {
                var dot = new Panel { CustomMinimumSize = new Vector2(14, 14), Size = new Vector2(14, 14), Position = new Vector2(4, 4), MouseFilter = MouseFilterEnum.Ignore };
                dot.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Accent, Colors.White, 2, 7, 0, 0));
                inside.AddChild(dot);
            }
            pocket.MouseFilter = MouseFilterEnum.Stop;
            pocket.MouseDefaultCursorShape = CursorShape.PointingHand;
            pocket.TooltipText = Loc.T(BagItems.All.Get(e.Id).Name);
            string id = e.Id;
            pocket.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
            return pocket;
        }

        void Detail(BagEntry e)
        {
            var item = BagItems.All.Get(e.Id);
            detail.AddChild(new TextureRect
            {
                Texture = View(e.Id).GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(0, 210), MouseFilter = MouseFilterEnum.Ignore,
            });
            var name = UiTheme.Label(Loc.T(item.Name) + (e.Count > 1 ? $"  x{e.Count}" : ""), 26);
            name.AddThemeFontOverride("font", UiTheme.Bold);
            detail.AddChild(name);
            var about = UiTheme.Label(Loc.T(item.About), 17, UiTheme.Ink);
            about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            about.CustomMinimumSize = new Vector2(320, 0);
            detail.AddChild(about);
            if (item.Use != null)
            {
                var use = UiTheme.Label(Loc.F(item.Use, PlayerAction.CapText(item.UseKey)), 16, UiTheme.Brown);
                use.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                use.CustomMinimumSize = new Vector2(320, 0);
                detail.AddChild(use);
            }
            detail.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            string place = WorldLayout.ShowRegion(e.Place);
            detail.AddChild(UiTheme.Label(string.IsNullOrEmpty(place) ? Loc.F("Found on day {0}", e.Day) : Loc.F("Found on day {0}, {1}", e.Day, place), 14, UiTheme.Mute));
        }

        /// <summary>A thing in a little world of its own, turning round; drawn only while it can be seen.</summary>
        SubViewport View(string id)
        {
            if (views.TryGetValue(id, out var had)) return had.View;
            var v = new SubViewport
            {
                OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(420, 420), Msaa3D = Viewport.Msaa.Msaa4X,
                RenderTargetUpdateMode = SubViewport.UpdateMode.WhenParentVisible,
            };
            AddChild(v);
            PetPortraits.Light(v, UiTheme.Cream, clear: true);
            var turn = new Node3D();
            v.AddChild(turn);
            if (BagArt.Make(id) is Node3D model) turn.AddChild(model);
            float h = BagArt.Height(id);
            var at = new Vector3(0, h * 0.5f, 0);
            var cam = new Camera3D { Fov = 30f, Current = true, Near = 0.01f };
            v.AddChild(cam);
            cam.Position = at + new Vector3(0f, 0.35f, -1f).Normalized() * h * 2.5f;
            cam.LookAt(at, Vector3.Up);
            views[id] = (v, turn);
            return v;
        }

        /// <summary>A line of stitches along the leather's edge.</summary>
        sealed partial class Stitching : Control
        {
            public override void _Draw()
            {
                // (the panel lays its children out inside its margins: draw out over them, close to the edge)
                const float outBy = 18f, r = 20f, dash = 11f, gap = 7f;
                var a = new Vector2(-outBy, -outBy * 0.6f);
                var b = Size + new Vector2(outBy, outBy * 0.6f);
                var pts = new List<Vector2>();
                void Arc(Vector2 c, float from) { for (int i = 0; i <= 6; i++) { float t = from + Mathf.Pi * 0.5f * i / 6f; pts.Add(c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r); } }
                Arc(new Vector2(a.X + r, a.Y + r), Mathf.Pi);
                Arc(new Vector2(b.X - r, a.Y + r), Mathf.Pi * 1.5f);
                Arc(new Vector2(b.X - r, b.Y - r), 0f);
                Arc(new Vector2(a.X + r, b.Y - r), Mathf.Pi * 0.5f);
                pts.Add(pts[0]);
                float left = dash; bool on = true;
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    Vector2 p = pts[i], q = pts[i + 1];
                    float len = p.DistanceTo(q), at = 0f;
                    while (at < len)
                    {
                        float d = Mathf.Min(left, len - at);
                        if (on) DrawLine(p.Lerp(q, at / len), p.Lerp(q, (at + d) / len), new Color(Thread, 0.85f), 2.5f, true);
                        at += d; left -= d;
                        if (left <= 0.001f) { on = !on; left = on ? dash : gap; }
                    }
                }
            }
        }
    }
}
