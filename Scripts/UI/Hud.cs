// The HUD: what floats over the game while one plays. Everything it says one can do comes from the one list of actions
// (Core/PlayerActions.cs), each kind in a place of its own:
//  - bottom centre, the action bar (Hud.Bar.cs): the name of the thing in focus and what can be done with it, what the
//    situation offers, and the marker over the thing itself;
//  - bottom right, the dock (Hud.Dock.cs): the pages (map, journal, bag...), and the wheel of deeds (ActionWheel.cs, Tab);
//  - bottom left, the keys of moving about: for a few seconds when the way one moves changes (riding, climbing), and all
//    of them with F1;
//  - top right, the plaque: the hour, the day, and where one is, over the minimap (UI/Minimap.cs);
//  - over the bar, what just happened (Toast), dark and passing; at the top, the name of the place one comes to.
// Each part is rebuilt only when what it shows changes (PlayerAction.Sig). A new feature yields its actions and is in all of
// this by itself.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class Hud : Control
    {
        /// <summary>The gap between the HUD and the edge of the window.</summary>
        public const float Margin = 16f;
        /// <summary>The plaque's size (the minimap hangs under it, as wide), and how far down it reaches.</summary>
        public const float PlaqueW = 202f, PlaqueH = 58f, PlaqueBottom = Margin + PlaqueH;

        Label clock, day, region;
        TextureRect hourIcon, skyIcon;
        string skyShown, hourShown;
        PanelContainer plaque;
        VBoxContainer toasts;
        Banner banner;
        ActionWheel wheel;
        double helpT = 25, time;
        string lastRegion;
        bool helpPinned;
        public bool ShowHud = true;
        /// <summary>All the keys show (F1; the first seconds of a game).</summary>
        public bool Expanded => helpT > 0;
        /// <summary>How far up from the bottom of the window something else reaches (build mode's bar): the toasts keep over
        /// it. Set every frame by whoever is there.</summary>
        public float Taken;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            BuildPlaque();
            BuildBar();
            BuildDock();
            BuildKeys();
            BuildMarker();

            banner = new Banner { MouseFilter = MouseFilterEnum.Ignore };
            banner.SetAnchorsPreset(LayoutPreset.TopWide);
            banner.OffsetTop = 48; banner.OffsetBottom = 120;
            AddChild(banner);

            // (over the pages too: what a page's button did is said here)
            toasts = UiTheme.VBox(6);
            toasts.SetAnchorsPreset(LayoutPreset.BottomWide);
            toasts.GrowVertical = GrowDirection.Begin;
            toasts.Alignment = BoxContainer.AlignmentMode.End;
            toasts.MouseFilter = MouseFilterEnum.Ignore;
            toasts.ZIndex = 40;
            AddChild(toasts);

            wheel = new ActionWheel { Name = "Wheel", Visible = false };
            wheel.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(wheel);

            Events.On(Events.Toast, o => Toast(o as string));
        }

        public void ToggleHelp() { helpPinned = !Expanded; helpT = helpPinned ? 1e9 : 0; movesT = 0; }

        // ---- where and when

        void BuildPlaque()
        {
            var col = UiTheme.VBox(-2);
            col.Alignment = BoxContainer.AlignmentMode.Center;
            var row = UiTheme.HBox(7);
            hourIcon = UiTheme.Icon("sun", 22);
            row.AddChild(hourIcon);
            skyIcon = UiTheme.Icon("cloud", 22);
            skyIcon.Visible = false;
            row.AddChild(skyIcon);
            clock = UiTheme.Title("09:00", 20);
            row.AddChild(clock);
            day = UiTheme.Label("", 14, UiTheme.Brown);
            day.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            day.HorizontalAlignment = HorizontalAlignment.Right;
            row.AddChild(day);
            col.AddChild(row);
            region = UiTheme.Label("", 14, UiTheme.Brown);
            region.AddThemeFontOverride("font", UiTheme.Bold);
            region.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            region.ClipText = true;
            col.AddChild(region);
            plaque = UiTheme.Panel(col, UiTheme.Float(16, 12));
            plaque.MouseFilter = MouseFilterEnum.Ignore;
            plaque.SetAnchorsPreset(LayoutPreset.TopRight);
            plaque.OffsetRight = -Margin; plaque.OffsetLeft = -Margin - PlaqueW;
            plaque.OffsetTop = Margin; plaque.OffsetBottom = PlaqueBottom;
            AddChild(plaque);
        }

        void UpdatePlaque(GameWorld w, bool on)
        {
            plaque.Visible = on;
            if (!on) return;
            clock.Text = w.Time.Clock;
            day.Text = Loc.F("Day {0}", w.Time.Day);
            string icon = w.Time.Hour is < 5.5f or >= 21f ? Icons.Moon(w.Time.MoonPhase) : w.Time.Hour is < 8f or >= 18f ? "dusk" : "sun";
            if (icon != hourShown) { hourShown = icon; hourIcon.Texture = Icons.Get(icon, 22, UiTheme.Brown); }
            // (beside it the weather, when there is any)
            string sky = w.Feature<Skies.WeatherFeature>()?.Icon;
            skyIcon.Visible = sky != null;
            if (sky != null && sky != skyShown) { skyShown = sky; skyIcon.Texture = Icons.Get(sky, 22, UiTheme.Brown); }
        }

        /// <summary>The day, the hour, the weather, at night the moon, and the place, for the menu.</summary>
        public static string When(GameWorld w) => $"{Loc.F("Day {0}", w.Time.Day)}  ·  {w.Time.Clock}{(w.Feature<Skies.WeatherFeature>() is { } sky && Skies.WeatherFeature.Shown ? $"  ·  {Loc.T(sky.Named)}" : "")}{(w.Time.Night > 0.5f ? $"  ·  {Loc.T(Moonlight.Model.Moon.Name(w.Time.MoonPhase))}" : "")}\n{UiRoot.Instance?.Hud.region.Text}";

        /// <summary>The name of a place (or an arrival) at the top of the window, for a few seconds.</summary>
        public void ShowBanner(string text) => banner.Show(text);

        /// <summary>A name with a thin line running out on either side of it.</summary>
        sealed partial class Banner : Control
        {
            string text = "";
            double left;
            /// <summary>The lines beside it, as long as they get: they grow by being stretched, so nothing is drawn anew meanwhile.</summary>
            readonly MinimapPiece[] wings = new MinimapPiece[2];
            const float Long = 110f;

            static readonly Color white = Color.FromHtml("#fff8e8"), shade = new(0.18f, 0.1f, 0.05f, 0.8f);

            public override void _Ready()
            {
                for (int i = 0; i < 2; i++)
                    AddChild(wings[i] = new MinimapPiece
                    {
                        ShowBehindParent = true,
                        Paint = p => { p.DrawLine(Vector2.Zero, new Vector2(Long, 0), shade, 6f, true); p.DrawLine(Vector2.Zero, new Vector2(Long, 0), white, 2.5f, true); },
                    });
            }

            public void Show(string t) { text = t ?? ""; left = 4.0; QueueRedraw(); }

            public override void _Process(double delta)
            {
                if (left <= 0) { if (Modulate.A > 0f) Modulate = new Color(1, 1, 1, 0); return; }
                left -= delta;
                Modulate = new Color(1, 1, 1, left > 3.4 ? (float)((4.0 - left) / 0.6) : left > 0.8 ? 1f : (float)Math.Max(0, left / 0.8));
                // (the lines grow out as it comes)
                float grown = Mathf.Clamp((float)(4.0 - left) / 0.7f, 0.001f, 1f);
                for (int i = 0; i < 2; i++) wings[i].Scale = new Vector2(i == 0 ? -grown : grown, 1f);
            }

            public override void _Draw()
            {
                if (text.Length == 0) return;
                const int size = 40;
                var font = UiTheme.Bold;
                float w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X, mid = Size.X * 0.5f, y = 36f;
                var at = new Vector2(mid - w * 0.5f, y + size * 0.35f);
                DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 12, shade);
                DrawString(font, at, text, HorizontalAlignment.Left, -1, size, white);
                for (int i = 0; i < 2; i++)
                {
                    var a = new Vector2(mid + (i == 0 ? -1f : 1f) * (w * 0.5f + 22f), y);
                    wings[i].Position = a;
                    var d = new[] { a + new Vector2(0, -6), a + new Vector2(6, 0), a + new Vector2(0, 6), a + new Vector2(-6, 0) };
                    DrawPolyline(new[] { d[0], d[1], d[2], d[3], d[0] }, shade, 4f, true);
                    DrawColoredPolygon(d, white);
                }
            }
        }

        // ---- what just happened

        public void Toast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            // (the same again while it still stands there: it stays a little longer, no second one)
            if (toasts.GetChildCount() > 0 && toasts.GetChild(-1) is ToastPill last && last.Text == msg) { last.Stay(); return; }
            var p = new ToastPill { Text = msg };
            toasts.AddChild(p);
            // (taken out of the tree at once: QueueFree alone leaves the child counted until the frame ends, and this loop
            // would never finish)
            while (toasts.GetChildCount() > 4) { var old = toasts.GetChild(0); toasts.RemoveChild(old); old.QueueFree(); }
        }

        float WidestToast()
        {
            float w = 0;
            if (toasts.GetChildCount() == 0) return w;
            foreach (var t in toasts.GetChildren()) if (t is Control c) w = Mathf.Max(w, c.Size.X);
            return w;
        }

        sealed partial class ToastPill : PanelContainer
        {
            public string Text;
            double left, age;

            /// <summary>Long enough to read it.</summary>
            public void Stay() => left = 2.6 + Text.Length * 0.035;

            public override void _Ready()
            {
                Stay();
                AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Glass, new Color(0, 0, 0, 0), 0, 15, 14, 0));
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
                MouseFilter = MouseFilterEnum.Ignore;   // never in the way of a click on the world or a panel
                var l = UiTheme.Label(Text, 17, Color.FromHtml("#fff6e0"));
                l.HorizontalAlignment = HorizontalAlignment.Center;
                l.MouseFilter = MouseFilterEnum.Ignore;
                if (Text.Length > 80) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(640, 0); }
                AddChild(l);
            }

            public override void _Process(double delta)
            {
                age += delta; left -= delta;
                Modulate = new Color(1, 1, 1, (float)Math.Clamp(Math.Min(age / 0.15, left / 0.5), 0, 1));
                if (left <= 0) QueueFree();
            }
        }

        // ---- every frame

        static readonly List<PlayerAction> none = new();

        public override void _Process(double delta)
        {
            // (an agent's tools ask what the HUD asks: it need not write it all out thirty times a second)
            if (Agents.AgentMode.Active) return;
            time += delta;
            var w = GameWorld.Current;
            bool play = w != null && w.Mode == GameMode.Play;
            if (w == null) { UpdatePlaque(null, false); return; }
            banner.Visible = play;

            // (not while a page has the controls: the Pets page, the journal, a swap of bodies)
            bool page = PageOpen();
            UpdatePlaque(w, play && ShowHud && !page);
            bool keys = play && ShowHud && w.Player.ControlsEnabled && !page;
            var acts = keys ? PlayerActions.Collect(w, collected) : none;
            wheel.Tick(acts, keys, delta);
            UpdateDock(acts, keys);
            UpdateKeys(acts, keys, delta);
            UpdateBar(w, acts);
            UpdateMarker(w, keys && !wheel.Open);
            float up = bar.Visible ? GetViewportRect().Size.Y - bar.Position.Y + 12f : 44f;
            if (!play || Taken > 0f) up = Mathf.Max(up, Taken + 12f);
            // (a wide one, or a long dock: over the dock rather than across it)
            if (dock.Visible && dock.Position.X < (GetViewportRect().Size.X + WidestToast()) * 0.5f + 8f) up = Mathf.Max(up, GetViewportRect().Size.Y - dock.Position.Y + 10f);
            toasts.OffsetTop = toasts.OffsetBottom = -up;

            if (play)
            {
                string r = RegionName(w);
                region.Text = r;
                if (r != lastRegion) { if (lastRegion != null) ShowBanner(r); lastRegion = r; }
                helpT -= delta;
            }
        }

        /// <summary>A page covers the game (the map, the journal, the Pets page).</summary>
        public bool PageOpen()
        {
            // (which of the screens are pages is looked up when there are more of them; whether one is open, every frame)
            var all = GetParent();
            if (all.GetChildCount() is int n && n != screens) { screens = n; pages = all.GetChildren().Where(c => c is IPage).OfType<Control>().ToArray(); }
            foreach (var p in pages) if (p.Visible) return true;
            return false;
        }

        int screens = -1;
        // (filled anew every frame; whoever keeps some of it for longer copies it)
        readonly List<PlayerAction> collected = new(64), dockPages = new(), moves = new(), brief = new(), inBar = new();
        static List<PlayerAction> Pick(List<PlayerAction> from, List<PlayerAction> into, Func<PlayerAction, bool> which)
        {
            into.Clear();
            foreach (var a in from) if (which(a)) into.Add(a);
            return into;
        }
        Control[] pages = Array.Empty<Control>();

        static string RegionName(GameWorld w)
        {
            var p = w.Player.GlobalPosition;
            if (w.Feature<Caves.CavesFeature>()?.PlayerCave is Caves.Cave cave) return cave.Name;
            if (Caves.Caverns.InHalls(p.X, p.Y + 0.5f, p.Z)) return Loc.T(Dwarves.Model.HallsPlan.Name);
            // (in the language now: WorldLayout.ShowRegion; names of places stay)
            return World.WorldLayout.ShowRegion(World.WorldLayout.RegionAt(new World.P2(p.X, p.Z)));
        }
    }
}
