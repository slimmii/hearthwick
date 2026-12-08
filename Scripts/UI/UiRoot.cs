// The UI layer: the HUD (clock, the interaction prompt, the region banner, controls help, toasts) and the screens
// (title, character creator, pause, plus whatever features add with AddScreen, e.g. the build panel).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class UiRoot : CanvasLayer
    {
        public static UiRoot Instance { get; private set; }
        public Control Root { get; private set; }
        public Hud Hud { get; private set; }
        public TitleScreen Title { get; private set; }
        public CreatorPanel Creator { get; private set; }
        public PauseMenu Pause { get; private set; }

        public override void _Ready()
        {
            Instance = this;
            Layer = 10;
            ProcessMode = ProcessModeEnum.Always;
            Root = new Control { Name = "Root", Theme = UiTheme.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
            Root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(Root);
            Hud = new Hud { Name = "Hud" };
            AddScreen(Hud);
            Title = new TitleScreen { Name = "Title", Visible = false };
            AddScreen(Title);
            Creator = new CreatorPanel { Name = "Creator", Visible = false };
            AddScreen(Creator);
            Pause = new PauseMenu { Name = "Pause", Visible = false };
            AddScreen(Pause);
        }

        /// <summary>Adds a full-rect screen (features add their own panels here).</summary>
        public void AddScreen(Control c)
        {
            c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            if (c.MouseFilter == Control.MouseFilterEnum.Stop) c.MouseFilter = Control.MouseFilterEnum.Ignore;
            Root.AddChild(c);
        }

        public override void _UnhandledInput(InputEvent e)
        {
            var w = GameWorld.Current;
            if (w == null) return;
            if (e.IsActionPressed(GameInput.Cancel) && !e.IsEcho())
            {
                if (Pause.Visible) { Pause.Close(); GetViewport().SetInputAsHandled(); }
                else if (w.Mode == GameMode.Play) { Pause.Open(); GetViewport().SetInputAsHandled(); }
            }
            else if (e.IsActionPressed(GameInput.ToggleHud) && !e.IsEcho()) Hud.ToggleHelp();
            else if (e.IsActionPressed(GameInput.Customize) && !e.IsEcho() && w.Mode == GameMode.Play && w.Player.Riding == null)
                Main.Instance.OpenCreator(editing: true);
        }
    }

    public sealed partial class Hud : Control
    {
        Label clock, prompt, banner, help, region;
        PanelContainer promptPanel, clockPanel;
        VBoxContainer toasts;
        double bannerT, helpT = 25;
        string lastRegion;
        bool helpPinned;
        public bool ShowHud = true;

        public override void _Ready()
        {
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

            prompt = UiTheme.Label("", 22);
            promptPanel = UiTheme.Panel(prompt, UiTheme.Box(new Color(UiTheme.Cream, 0.95f), UiTheme.Brown, 3, 16, 16, 5));
            promptPanel.SetAnchorsPreset(LayoutPreset.CenterBottom);
            promptPanel.GrowHorizontal = GrowDirection.Both;
            promptPanel.GrowVertical = GrowDirection.Begin;
            promptPanel.Position = new Vector2(0, -110);
            promptPanel.Visible = false;
            AddChild(promptPanel);

            banner = UiTheme.Label("", 54, Colors.White, outline: true);
            banner.SetAnchorsPreset(LayoutPreset.CenterTop);
            banner.HorizontalAlignment = HorizontalAlignment.Center;
            banner.GrowHorizontal = GrowDirection.Both;
            banner.Position = new Vector2(0, 90);
            banner.Modulate = new Color(1, 1, 1, 0);
            AddChild(banner);

            help = UiTheme.Label("", 15, Colors.White, outline: true);
            help.SetAnchorsPreset(LayoutPreset.BottomLeft);
            help.GrowVertical = GrowDirection.Begin;
            help.Position = new Vector2(18, -18);
            AddChild(help);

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
            var w = GameWorld.Current;
            bool play = w != null && w.Mode == GameMode.Play;
            bool show = ShowHud && w != null && w.Mode is GameMode.Play or GameMode.Build or GameMode.Plot;
            clockPanel.Visible = show;
            region.Visible = play;
            // (the help line also shows on a ladder: how it is climbed)
            help.Visible = play && (helpT > 0 || w.Player.OnLadder != null || w.Player.OnCliff);
            if (w == null) return;
            clock.Text = $"Day {w.Time.Day}   {w.Time.Clock}";

            var f = play ? w.Focus : null;
            // someone to become (Player/BecomeFeature.cs)
            var become = play ? w.Feature<Player.BecomeFeature>()?.Focus : null;
            // in the water by a ledge: how to climb out
            bool ledge = play && f == null && become == null && w.Player.Ledge != null;
            // on a seat (Player/PlayerCharacter.Sit.cs): how to get up
            bool seated = play && f == null && w.Player.Sitting;
            // by a campfire (Campfire/CampfireFeature.cs): put it out or light it again; on its log: rest
            var fire = play ? w.Feature<Campfire.CampfireFeature>()?.PromptLines().ToList() : null;
            bool anyFire = fire != null && fire.Count > 0;
            promptPanel.Visible = f != null || become != null || ledge || seated || anyFire;
            if (f != null || become != null || ledge || seated || anyFire)
            {
                var lines = new List<string>();
                if (f != null) lines.Add($"[{GameInput.KeyName(GameInput.Interact)}]  {f.InteractPrompt}");
                if (f is Ambient.Dog && w.Feature<Ambient.DogsFeature>()?.TreatFocus is Ambient.Dog fed)
                    lines.Add($"[{GameInput.KeyName(Ambient.DogsFeature.TreatAction)}]  Give {fed.DogName} a treat");
                if (f is Ambient.Dog && w.Feature<Ambient.DogsFeature>()?.StayFocus is Ambient.Dog told)
                    lines.Add($"[{GameInput.KeyName(Ambient.DogsFeature.StayAction)}]  {(told.Staying ? $"Call {told.DogName} along" : $"Tell {told.DogName} to stay")}");
                if (become != null) lines.Add($"[{GameInput.KeyName(Player.BecomeFeature.Action)}]  Become {become.BecomeLook.Name}");
                if (ledge) lines.Add($"[{GameInput.KeyName(GameInput.Jump)}]  Climb out");
                if (seated) lines.Add($"[{GameInput.KeyName(GameInput.Interact)}]  Get up");
                if (anyFire) lines.AddRange(fire);
                prompt.Text = string.Join("\n", lines);
                promptPanel.ResetSize();
                promptPanel.Position = new Vector2(GetViewportRect().Size.X * 0.5f - promptPanel.Size.X * 0.5f, GetViewportRect().Size.Y - 120);
            }

            if (play)
            {
                string r = RegionName(w);
                region.Text = r;
                if (r != lastRegion) { if (lastRegion != null) ShowBanner(r); lastRegion = r; }
                helpT -= delta;
                bool riding = w.Player.Riding != null;
                help.Text = w.Player.Riding is IRideHelp rh ? rh.RideHelp : riding
                    ? "W/S speed up / slow down    A/D steer    Shift gallop    Space jump    E dismount    Right-drag camera    F1 help"
                    : w.Player.OnLadder != null
                    ? "Keep going to climb    The other way to turn back    Shift faster    Space let go"
                    : w.Player.OnCliff
                    ? "W/S climb up / down    A/D along the rock    Space leap (with S: push off)    Ctrl let go    Rest on a ledge to get your breath back"
                    : Fishing.FishingFeature.Current?.Phase is Fishing.FishPhase ph && ph != Fishing.FishPhase.None
                    ? (ph is Fishing.FishPhase.Show or Fishing.FishPhase.Release ? "E let it go    J journal" : "E pull when the float goes under    Walk off to wind in    J journal")
                    : w.Player.Seated != null
                    ? (w.Feature<Campfire.CampfireFeature>() is Campfire.CampfireFeature cf && cf.SeatFire(w.Player) is Campfire.Model.Fire sf && sf.Lit(cf.Now) ? "WASD / Space / E get up    T rest by the fire    G play the guitar    Right-drag camera    Esc menu    F1 help" : "WASD / Space / E get up    Right-drag camera    Esc menu    F1 help")
                    : w.Player.Swimming
                    ? "WASD swim    Shift crawl    Ctrl paddle slowly    Space climb out / hop    G wave    Right-drag camera    Esc menu    F1 help"
                    : "WASD move    Shift sprint    Space jump (again in the air: flip)    Run at a cliff to climb it    E interact / fish    B become someone    K campfire    P new plot    H call horse    M map    J journal    C change look    Right-drag camera    Esc menu    F1 help";
            }
            bannerT -= delta;
            float a = bannerT > 3.4 ? (float)((4.0 - bannerT) / 0.6) : bannerT > 0.8 ? 1f : (float)Math.Max(0, bannerT / 0.8);
            banner.Modulate = new Color(1, 1, 1, a);
        }

        static string RegionName(GameWorld w)
        {
            var p = w.Player.GlobalPosition;
            if (w.Feature<Caves.CavesFeature>()?.PlayerCave is Caves.Cave cave) return cave.Name;
            return World.WorldLayout.RegionAt(new World.P2(p.X, p.Z));
        }
    }
}
