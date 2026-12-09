// The HUD: the clock, where you are, the region banner, toasts, and what you can do (Core/PlayerActions.cs):
//  - the action bar, bottom centre: what the thing in focus and the situation offer, each key as a key cap, a note over it
//    ("Next stop: Crowcross"), and "1 of 2, Tab: next" when more than one thing is in reach;
//  - the strip, bottom left: how one moves in the present state (riding, climbing...) and the keys that work about
//    anywhere (map, journal, horse...), greyed where they do nothing now; F1 (and the first seconds of a game) adds the
//    basics (WASD, jump, the camera);
//  - the marker: a key cap floating over the thing the interact key would use, and dots over the others in reach.
// Everything is rebuilt only when what it shows changes (PlayerAction.Same), and asked every frame without making garbage:
// the lists are kept, nothing is formatted unless it changed.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class Hud : Control
    {
        Label clock, banner, region;
        PanelContainer clockPanel, bar, stripPanel;
        VBoxContainer barCol, toasts, strip;
        Control marker;
        Label markerVerb;
        PanelContainer markerCap;
        Label markerCapText;
        readonly List<Control> dots = new();
        double bannerT, helpT = 25, time;
        string lastRegion, lastRegionRaw;
        // what the bar and the strip show now (redrawn when the new frame's lists differ: Same)
        readonly List<PlayerAction> acts = new(), barItems = new(), barShown = new(), stripMain = new(), stripExtra = new(),
            stripMainShown = new(), stripExtraShown = new(), notes = new();
        int barVersion = -1, barAt = -1, barOf = -1, stripVersion = -1;
        bool barDrawn, stripDrawn, stripMore;
        string markerCapShown, markerVerbShown;
        int clockDay = -1, clockMinute = -1;
        string lastVerbPrompt, lastVerb;
        bool helpPinned;
        public bool ShowHud = true;
        /// <summary>The strip shows the basics too (F1; the first seconds of a game).</summary>
        public bool Expanded => helpT > 0;

        public override void _Ready()
        {
            // (a headless game, a dedicated host or an agent's body, shows nobody a HUD; toasts still come and go)
            if (Display.Headless) SetProcess(false);
            MouseFilter = MouseFilterEnum.Ignore;
            clock = UiTheme.Label("09:00", 20);
            clockPanel = UiTheme.Panel(clock, UiTheme.Box(new Color(UiTheme.Cream, 0.92f), UiTheme.Brown, 2, 12, 12, 3));
            clockPanel.SetAnchorsPreset(LayoutPreset.TopRight);
            clockPanel.Position = new Vector2(-190, 14);
            clockPanel.GrowHorizontal = GrowDirection.Begin;
            AddChild(clockPanel);

            region = UiTheme.Label("", 18, Colors.White, outline: true);
            region.Position = new Vector2(20, 16);
            AddChild(region);

            barCol = UiTheme.VBox(8);
            barCol.Alignment = BoxContainer.AlignmentMode.Center;
            bar = UiTheme.Panel(barCol, UiTheme.Box(new Color(UiTheme.Cream, 0.96f), UiTheme.Brown, 3, 16, 14, 5));
            bar.MouseFilter = MouseFilterEnum.Ignore;
            bar.Visible = false;
            AddChild(bar);

            strip = UiTheme.VBox(6);
            strip.MouseFilter = MouseFilterEnum.Ignore;
            // (a soft dark backing, so the white labels read over sunlit paving and snow alike)
            stripPanel = UiTheme.Panel(strip, UiTheme.Box(new Color(0.16f, 0.09f, 0.05f, 0.32f), new Color(0, 0, 0, 0), 0, 12, 9, 0));
            stripPanel.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(stripPanel);

            BuildMarker();

            banner = UiTheme.Label("", 54, Colors.White, outline: true);
            banner.SetAnchorsPreset(LayoutPreset.CenterTop);
            banner.HorizontalAlignment = HorizontalAlignment.Center;
            banner.GrowHorizontal = GrowDirection.Both;
            banner.Position = new Vector2(0, 90);
            banner.Modulate = new Color(1, 1, 1, 0);
            AddChild(banner);

            toasts = UiTheme.VBox(6);
            toasts.SetAnchorsPreset(LayoutPreset.CenterTop);
            toasts.GrowHorizontal = GrowDirection.Both;
            toasts.Position = new Vector2(0, 170);
            toasts.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(toasts);

            Events.On(Events.Toast, o => Toast(o as string));
        }

        public void ToggleHelp() { helpPinned = !helpPinned; helpT = helpPinned ? 1e9 : 0; }

        public void ShowBanner(string text)
        {
            banner.Text = text;
            bannerT = 4.0;
        }

        public void Toast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            var l = UiTheme.Label(msg, 18);
            var p = UiTheme.Panel(l, UiTheme.Box(new Color(UiTheme.Cream, 0.95f), UiTheme.Brown, 2, 12, 12, 3));
            p.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            p.MouseFilter = MouseFilterEnum.Ignore;   // never in the way of a click on the world or a panel
            toasts.AddChild(p);
            var tw = CreateTween();
            tw.TweenInterval(3.0);
            tw.TweenProperty(p, "modulate:a", 0.0, 0.6);
            tw.TweenCallback(Callable.From(() => { if (IsInstanceValid(p)) p.QueueFree(); }));
            // (taken out of the tree at once: QueueFree alone leaves the child counted until the frame ends, and this loop
            // would never finish)
            while (toasts.GetChildCount() > 4) { var old = toasts.GetChild(0); toasts.RemoveChild(old); old.QueueFree(); }
        }

        public override void _Process(double delta)
        {
            time += delta;
            var w = GameWorld.Current;
            bool play = w != null && w.Mode == GameMode.Play;
            bool show = ShowHud && w != null && w.Mode is GameMode.Play or GameMode.Build or GameMode.Plot;
            clockPanel.Visible = show;
            region.Visible = play && ShowHud;
            if (w == null) return;
            // (formatted only when the minute or the day changes, or the language)
            int minute = (int)w.Time.Hour * 60 + (int)((w.Time.Hour % 1f) * 60f);
            if (minute != clockMinute || w.Time.Day != clockDay || clockLang != Loc.Lang)
            {
                clockMinute = minute; clockDay = w.Time.Day; clockLang = Loc.Lang;
                clock.Text = Loc.F("Day {0}   {1}", w.Time.Day, w.Time.Clock);
            }

            // (not while a page has the controls: the Pets page, the journal, a swap of bodies)
            bool keys = play && ShowHud && w.Player.ControlsEnabled && !PageOpen();
            if (keys) PlayerActions.Collect(w, acts); else acts.Clear();
            UpdateStrip(acts, keys);
            UpdateBar(w, acts);
            UpdateMarker(w, keys);

            if (play)
            {
                string raw = RegionName(w, out bool shown);
                if (raw != lastRegionRaw || regionLang != Loc.Lang)
                {
                    lastRegionRaw = raw; regionLang = Loc.Lang;
                    string r = shown ? raw : World.WorldLayout.ShowRegion(raw);
                    region.Text = r;
                    if (r != lastRegion) { if (lastRegion != null) ShowBanner(r); lastRegion = r; }
                }
                helpT -= delta;
            }
            bannerT -= delta;
            float a = bannerT > 3.4 ? (float)((4.0 - bannerT) / 0.6) : bannerT > 0.8 ? 1f : (float)Math.Max(0, bannerT / 0.8);
            banner.Modulate = new Color(1, 1, 1, a);
        }

        /// <summary>A page covers the game (the map, the journal, the Pets page).</summary>
        bool PageOpen()
        {
            // (child by child: GetChildren makes an array every frame)
            var parent = GetParent();
            for (int i = 0, n = parent.GetChildCount(); i < n; i++)
                if (parent.GetChild(i) is IPage and Control { Visible: true }) return true;
            return false;
        }

        string clockLang, regionLang;

        /// <summary>Whether two lists of actions show the same.</summary>
        static bool Same(List<PlayerAction> a, List<PlayerAction> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (!a[i].Same(b[i])) return false;
            return true;
        }

        static void CopyTo(List<PlayerAction> from, List<PlayerAction> to) { to.Clear(); to.AddRange(from); }

        // ---- the action bar

        static bool InBar(PlayerAction a) => a.Slot is ActionSlot.Focus or ActionSlot.Context or ActionSlot.Note && !a.More;

        void UpdateBar(GameWorld w, List<PlayerAction> acts)
        {
            var items = barItems;
            items.Clear();
            foreach (var a in acts) if (InBar(a)) items.Add(a);
            int n = w.InReach.Count, at = -1;
            if (n > 1 && w.Focus != null)
            {
                at = 0;
                foreach (var it in w.InReach) { if (it == w.Focus) break; at++; }
                if (at == n) at = -1;   // (IndexOf: not in reach)
            }
            bool hasCycle = n > 1 && w.Focus != null;
            bar.Visible = items.Count > 0;
            if (!barDrawn || barVersion != GameInput.Version || (hasCycle ? at != barAt || n != barOf : barOf != -1) || !Same(items, barShown))
            {
                barDrawn = true; barVersion = GameInput.Version; barAt = hasCycle ? at : -1; barOf = hasCycle ? n : -1;
                CopyTo(items, barShown);
                string cycle = hasCycle ? Loc.F("{0} of {1}", at + 1, n) : null;
                UiTheme.Clear(barCol);
                notes.Clear();
                foreach (var a in items) if (a.Slot == ActionSlot.Note) notes.Add(a);
                if (notes.Count > 0 || cycle != null)
                {
                    var head = UiTheme.HBox(10);
                    head.Alignment = BoxContainer.AlignmentMode.Center;
                    if (notes.Count > 0)
                    {
                        var texts = new string[notes.Count];
                        for (int i = 0; i < texts.Length; i++) texts[i] = notes[i].Label;
                        head.AddChild(UiTheme.Label(string.Join("   ·   ", texts), 16, UiTheme.Brown));
                    }
                    if (cycle != null)
                    {
                        var c = UiTheme.HBox(6);
                        c.AddChild(UiTheme.Label(cycle, 14, UiTheme.Mute));
                        c.AddChild(UiTheme.KeyCap(PlayerAction.CapText(GameInput.CycleFocus), 13));
                        c.AddChild(UiTheme.Label(Loc.T("next"), 14, UiTheme.Mute));
                        head.AddChild(c);
                    }
                    barCol.AddChild(head);
                }
                var row = UiTheme.HBox(20);
                row.Alignment = BoxContainer.AlignmentMode.Center;
                bool sepDone = false;
                foreach (var a in items)
                {
                    if (a.Inputs.Length == 0) continue;
                    // (a thin line between what the thing in focus offers and what the situation does)
                    if (!sepDone && a.Slot == ActionSlot.Context && row.GetChildCount() > 0)
                    {
                        sepDone = true;
                        row.AddChild(new ColorRect { Color = new Color("#d9c19a"), CustomMinimumSize = new Vector2(2, 26), MouseFilter = MouseFilterEnum.Ignore });
                    }
                    if (a.Slot == ActionSlot.Context) sepDone = true;
                    row.AddChild(Item(a, 19, 17, inBar: true));
                }
                if (row.GetChildCount() > 0) barCol.AddChild(row);
                bar.ResetSize();
            }
            if (bar.Visible)
            {
                var vs = GetViewportRect().Size;
                float x = Mathf.Round(vs.X * 0.5f - bar.Size.X * 0.5f), y = vs.Y - 34 - bar.Size.Y;
                // (over the strip, when the strip reaches in under it)
                if (stripPanel.Visible && stripPanel.Position.X + stripPanel.Size.X > x - 8f)
                    y = Mathf.Min(y, stripPanel.Position.Y - 12f - bar.Size.Y);
                bar.Position = new Vector2(x, y);
            }
        }

        /// <summary>One action: its key caps and what it does (greyed, with why, when it cannot be done now).</summary>
        static Control Item(PlayerAction a, int text, int cap, bool inBar)
        {
            var h = UiTheme.HBox(6);
            h.MouseFilter = MouseFilterEnum.Ignore;
            bool off = !a.Usable;
            foreach (var i in a.Inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), cap, off));
            var l = inBar ? UiTheme.Label(a.Label, text, off ? UiTheme.Mute : UiTheme.Ink) : UiTheme.Label(a.Label, text, Colors.White, outline: true);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            h.AddChild(l);
            if (off && inBar)
            {
                var why = UiTheme.Label(a.Blocked, text - 5, UiTheme.Mute);
                why.AddThemeFontOverride("font", UiTheme.Italic);
                h.AddChild(why);
            }
            if (off && !inBar) h.Modulate = new Color(1, 1, 1, 0.5f);
            return h;
        }

        // ---- the strip of keys

        void UpdateStrip(List<PlayerAction> acts, bool on)
        {
            stripPanel.Visible = on;
            if (!on) return;
            bool more = Expanded;
            var main = stripMain; var extra = stripExtra;
            main.Clear(); extra.Clear();
            foreach (var a in acts)
            {
                if (a.Inputs.Length == 0) continue;
                if (a.Slot is ActionSlot.Move or ActionSlot.Global && !a.More) main.Add(a);
                if (more && a.More) extra.Add(a);
            }
            if (!stripDrawn || more != stripMore || stripVersion != GameInput.Version || !Same(main, stripMainShown) || !Same(extra, stripExtraShown))
            {
                stripDrawn = true; stripMore = more; stripVersion = GameInput.Version;
                CopyTo(main, stripMainShown); CopyTo(extra, stripExtraShown);
                UiTheme.Clear(strip);
                if (extra.Count > 0) strip.AddChild(StripRow(extra, null));
                strip.AddChild(StripRow(main, PlayerAction.Key(GameInput.ToggleHud, more ? Loc.T("Fewer keys") : Loc.T("More keys"), ActionSlot.Global)));
                stripPanel.ResetSize();
            }
            var vs = GetViewportRect().Size;
            stripPanel.Position = new Vector2(14, vs.Y - 14 - stripPanel.Size.Y);
        }

        static HBoxContainer StripRow(List<PlayerAction> items, PlayerAction? last)
        {
            var row = UiTheme.HBox(14);
            row.MouseFilter = MouseFilterEnum.Ignore;
            bool moving = false;
            foreach (var a in items)
            {
                // (how one moves in this state, then a gap, then the keys that work anywhere)
                if (moving && a.Slot != ActionSlot.Move) row.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0), MouseFilter = MouseFilterEnum.Ignore });
                moving = a.Slot == ActionSlot.Move;
                row.AddChild(Item(a, 15, 14, inBar: false));
            }
            if (last is PlayerAction l) row.AddChild(Item(l, 15, 14, inBar: false));
            return row;
        }

        // ---- the marker over the thing in focus

        void BuildMarker()
        {
            var col = UiTheme.VBox(0);
            col.Alignment = BoxContainer.AlignmentMode.Center;
            col.MouseFilter = MouseFilterEnum.Ignore;
            var h = UiTheme.HBox(7);
            h.MouseFilter = MouseFilterEnum.Ignore;
            markerCap = UiTheme.KeyCap("E", 14);
            markerCapText = markerCap.GetChild<Label>(0);
            h.AddChild(markerCap);
            markerVerb = UiTheme.Label("", 16);
            markerVerb.AddThemeFontOverride("font", UiTheme.Bold);
            h.AddChild(markerVerb);
            var bubble = UiTheme.Panel(h, UiTheme.Box(new Color(UiTheme.Cream, 0.97f), UiTheme.Brown, 2, 12, 7, 3));
            bubble.MouseFilter = MouseFilterEnum.Ignore;
            bubble.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            col.AddChild(bubble);
            var tip = new MarkerTip { CustomMinimumSize = new Vector2(16, 9), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            col.AddChild(tip);
            marker = col;
            marker.Visible = false;
            AddChild(marker);
        }

        void UpdateMarker(GameWorld w, bool on)
        {
            var cam = w.Cam?.Camera;
            // (riding, what is in focus is getting off or out: nothing to point at)
            on = on && w.Player.Riding == null;
            var f = on ? w.Focus : null;
            bool shown = false;
            if (f != null && cam != null)
            {
                var p = w.Player.GlobalPosition;
                var ip = f.InteractPoint;
                // (things whose point is the player themselves: getting off, winding in a line, getting up)
                if (new Vector2(ip.X - p.X, ip.Z - p.Z).Length() > 0.6f && At(cam, f.MarkerPoint, out var sp))
                {
                    string cap = PlayerAction.CapText(GameInput.Interact);
                    if (cap != markerCapShown) markerCapText.Text = markerCapShown = cap;
                    string verb = Verb(f);
                    if (verb != markerVerbShown) markerVerb.Text = markerVerbShown = verb;
                    marker.ResetSize();
                    float bob = (float)Math.Sin(time * 3.2) * 3f;
                    marker.Position = new Vector2(Mathf.Round(sp.X - marker.Size.X * 0.5f), Mathf.Round(sp.Y - marker.Size.Y + bob));
                    shown = true;
                }
            }
            marker.Visible = shown;
            int k = 0;
            if (on && cam != null)
                foreach (var it in w.InReach)
                {
                    if (it == f || !At(cam, it.MarkerPoint, out var sp)) continue;
                    if (k == dots.Count) dots.Add(MakeDot());
                    var d = dots[k++];
                    d.Visible = true;
                    d.Position = sp - d.Size * 0.5f;
                }
            for (; k < dots.Count; k++) dots[k].Visible = false;
        }

        static bool At(Camera3D cam, Vector3 p, out Vector2 sp)
        {
            sp = default;
            if (cam.IsPositionBehind(p)) return false;
            sp = cam.UnprojectPosition(p);
            return true;
        }

        /// <summary>The first word of the prompt: "Talk", "Ride", "Build"...</summary>
        string Verb(IInteractable f)
        {
            string s;
            try { s = f.InteractPrompt ?? ""; } catch { return ""; }
            // (the same prompt as last frame: the same word, without cutting it out again)
            if (s == lastVerbPrompt) return lastVerb;
            lastVerbPrompt = s;
            s = s.Trim();
            int i = s.IndexOf(' ');
            return lastVerb = i > 0 ? s[..i] : s;
        }

        Control MakeDot()
        {
            var d = new Panel { CustomMinimumSize = new Vector2(14, 14), Size = new Vector2(14, 14), MouseFilter = MouseFilterEnum.Ignore };
            d.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(UiTheme.Cream, 0.9f), UiTheme.Brown, 2, 7, 0, 2));
            AddChild(d);
            return d;
        }

        sealed partial class MarkerTip : Control
        {
            public override void _Draw()
            {
                var s = Size;
                DrawColoredPolygon(new[] { new Vector2(0, 0), new Vector2(s.X, 0), new Vector2(s.X * 0.5f, s.Y) }, UiTheme.Brown);
            }
        }

        /// <summary>Where the player is: RegionAt's English name (`shown` false: show it with WorldLayout.ShowRegion, which
        /// keeps names of places as they are), or a cave's name (`shown` true).</summary>
        static string RegionName(GameWorld w, out bool shown)
        {
            var p = w.Player.GlobalPosition;
            shown = true;
            if (w.Feature<Caves.CavesFeature>()?.PlayerCave is Caves.Cave cave) return cave.Name;
            shown = false;
            return World.WorldLayout.RegionAt(new World.P2(p.X, p.Z));
        }
    }
}
