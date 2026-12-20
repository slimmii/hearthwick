// The graphics screen (the pause menu's and the title screen's Graphics button): the level on top (Auto, Lowest, Low,
// Medium, High), under it a row for each setting of its own (World/GraphicsOptions.cs) by group, then the window (full screen,
// vertical sync) and the frames per second (UI/FpsCounter.cs). Every choice is kept and applies at once, but for those that are
// only read when the game starts: such a row says "at the next start" until then. A choice the renderer at work cannot do is
// grey, and its row says it has no effect. The rows scroll where the window is too low for them all; the level, the hint and
// Back stay. The panel stands at the left with nothing dimmed, so the world beside it shows what a choice does. Esc or Back
// returns to where it was opened from.
using System;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.UI
{
    public sealed partial class GraphicsScreen : Control, IPage
    {
        const string NodeName = "GraphicsScreen";
        static readonly Vector2 Choice = new(0, 38);
        /// <summary>The panel's inner width, and what stays free above and under it.</summary>
        const float Wide = 640f, Around = 12f;

        /// <summary>The rows are made anew at every choice; the panel, and how far it is scrolled, stays.</summary>
        VBoxContainer col, top, rows, foot;
        PanelContainer panel;
        ScrollContainer scroll;
        Label hint;
        Action back;
        bool fromTitle;
        Window window;

        /// <summary>Opens the screen; onBack runs when it is closed (to show the menu it came from again).</summary>
        public static void Show(Action onBack)
        {
            var ui = UiRoot.Instance;
            if (ui.Root.GetNodeOrNull<GraphicsScreen>(NodeName) is not { } s)
            {
                s = new GraphicsScreen { Name = NodeName };
                ui.AddScreen(s);
                s.MouseFilter = MouseFilterEnum.Stop;   // (the world behind it is not clicked)
            }
            s.back = onBack;
            s.fromTitle = GameWorld.Current?.Mode == GameMode.Title;
            s.Visible = true;
            s.Rebuild();
        }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            var side = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            side.SetAnchorsPreset(LayoutPreset.LeftWide);
            side.AddThemeConstantOverride("margin_left", 40);
            AddChild(side);
            col = UiTheme.VBox(8);
            col.CustomMinimumSize = new Vector2(Wide, 0);
            top = UiTheme.VBox(8);
            col.AddChild(top);
            scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            var inset = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            inset.AddThemeConstantOverride("margin_right", 10);   // (room for the scroll bar)
            rows = UiTheme.VBox(6);
            rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            inset.AddChild(rows);
            scroll.AddChild(inset);
            col.AddChild(scroll);
            col.AddChild(Rule());
            hint = UiTheme.Label("", 15, UiTheme.Brown);
            hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            // (as wide as the column from the start: a wrapping label without a width asks for a line per letter, and the panel keeps
            // that height; and as high as the longest hint, so nothing moves under the mouse)
            hint.CustomMinimumSize = new Vector2(Wide, 76);
            hint.VerticalAlignment = VerticalAlignment.Center;
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(hint);
            foot = UiTheme.VBox(0);
            col.AddChild(foot);
            panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 22, 8));
            panel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            side.AddChild(panel);
            GraphicsFeature.Changed += Rebuild;
            window = GetTree().Root;
            window.SizeChanged += Rebuild;   // (into or out of full screen, also by the system's own button)
        }

        public override void _ExitTree()
        {
            GraphicsFeature.Changed -= Rebuild;
            if (IsInstanceValid(window)) window.SizeChanged -= Rebuild;
        }

        void Rebuild()
        {
            if (!Visible) return;
            foreach (var part in new[] { top, rows, foot }) UiTheme.Clear(part);
            var t = UiTheme.Label(Loc.T("Graphics"), 34);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            top.AddChild(t);

            var levels = new[] { GraphicsLevel.Auto, GraphicsLevel.Lowest, GraphicsLevel.Low, GraphicsLevel.Medium, GraphicsLevel.High };
            Row(top, "Quality", Loc.T("Sets everything below at once. Auto goes by your graphics card."),
                levels.Select(l => (GraphicsFeature.LevelText(l), l == GraphicsFeature.Chosen, (Action)(() => GraphicsFeature.Choose(l)))).ToArray(), Loc.T("Quality"), again: GraphicsFeature.AnyOwn);
            top.AddChild(Rule());
            foreach (var group in GraphicsOption.All.GroupBy(o => o.Group))
            {
                Heading(Loc.T(group.Key));
                if (group.Key == GraphicsOption.Window) OnOff("fullscreen", Loc.T("Full screen"), Loc.T("Fill the whole screen."), GraphicsFeature.Fullscreen, GraphicsFeature.SetFullscreen);
                foreach (var o in group) Option(o);
            }
            OnOff("vsync", Loc.T("Vertical sync"), Loc.T("Draw in step with the screen: no tearing, and no more frames than it can show."), GraphicsFeature.VSync, GraphicsFeature.SetVSync);
            OnOff("fps", Loc.T("Show fps"), Loc.T("Show the frames drawn each second at the top of the screen."), FpsFeature.On, on => { FpsFeature.Turn(on); Rebuild(); });

            Hint(null);
            var b = UiTheme.Button(Loc.T("Back"), Close, 21, new Vector2(220, 46));
            b.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            foot.AddChild(b);

            // all the rows where there is room for them, else as many as fit
            scroll.CustomMinimumSize = Vector2.Zero;
            float rest = panel.GetCombinedMinimumSize().Y + 2f * Around;
            scroll.CustomMinimumSize = new Vector2(0, Mathf.Max(120f, Mathf.Min(rows.GetCombinedMinimumSize().Y, GetViewportRect().Size.Y - rest)));
        }

        void Option(GraphicsOption o)
        {
            string now = o.Get(GraphicsFeature.Preset), about = Loc.T(o.Hint);
            if (o.AtStart) about += " " + Loc.T("Changes when the game starts again.");
            string cannot = Loc.F("This has no effect with {0}, which draws the game now.", Renderer.Name);
            Row(rows, o.Key, about, o.Choices.Select(c => (Loc.T(c.Name), c.Value == now, (Action)(() => GraphicsFeature.Set(o, c.Value)))).ToArray(),
                Loc.T(o.Name), GraphicsFeature.IsOwn(o),
                note: o.Waiting ? Loc.T("at the next start") : o.Idle(now) ? Loc.F("no effect with {0}", Renderer.Name) : null,
                idle: o.Choices.Select(c => o.Idle(c.Value) ? cannot : null).ToArray());
        }

        /// <summary>The lines at the bottom: what the row under the mouse does, else that something waits for the next start and that a
        /// level undoes one's own choices.</summary>
        void Hint(string text) => hint.Text = text ?? string.Join("\n", new[]
        {
            GraphicsOption.AnyWaiting ? Loc.T("Not everything is in force yet: the rest comes when the game starts again.") : null,
            GraphicsFeature.AnyOwn ? Loc.T("* changed by you. Pick a quality to put everything back to it.") : null,
        }.Where(l => l != null));

        void OnOff(string id, string name, string about, bool on, Action<bool> set) =>
            Row(rows, id, about, new[] { (Loc.T("Off"), !on, (Action)(() => set(false))), (Loc.T("On"), on, (Action)(() => set(true))) }, name);

        /// <summary>A row: its name (with a star when it is the player's own choice) and its choices side by side. again: the one
        /// in force can be picked too (the level, to undo one's own choices). note: small, under the name. idle: for each choice why
        /// it would do nothing (null: it does).</summary>
        void Row(Container into, string id, string about, (string Text, bool On, Action Pick)[] choices, string name, bool own = false, bool again = false,
            string note = null, string[] idle = null)
        {
            var row = UiTheme.HBox(6);
            row.Name = id;
            row.MouseFilter = MouseFilterEnum.Stop;
            void Hover(Control c, string more = null) { c.MouseEntered += () => Hint(more == null ? about : more + " " + about); c.MouseExited += () => Hint(null); }
            Hover(row);
            var l = UiTheme.Label(own ? name + " *" : name, 18, own ? UiTheme.Accent : null);
            l.MouseFilter = MouseFilterEnum.Ignore;
            var head = UiTheme.VBox(-7);
            head.CustomMinimumSize = new Vector2(186, 0);
            head.Alignment = BoxContainer.AlignmentMode.Center;
            head.MouseFilter = MouseFilterEnum.Ignore;
            head.AddChild(l);
            if (note != null)
            {
                var n = UiTheme.Label(note, 13, UiTheme.Accent);
                n.MouseFilter = MouseFilterEnum.Ignore;
                head.AddChild(n);
            }
            row.AddChild(head);
            for (int i = 0; i < choices.Length; i++)
            {
                var (text, on, pick) = choices[i];
                string why = idle?[i];
                var b = UiTheme.Button(text, on && !again ? null : pick, 16, Choice);
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                if (on)
                {
                    var s = UiTheme.Box(UiTheme.Brown, UiTheme.Ink, 2, 10, 10, 1);
                    foreach (var state in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(state, s);
                    foreach (var c in FontColors) b.AddThemeColorOverride(c, why == null ? UiTheme.Cream : UiTheme.CreamDark.Darkened(0.15f));
                }
                else if (why != null) foreach (var c in FontColors) b.AddThemeColorOverride(c, UiTheme.Mute);
                Hover(b, why);
                row.AddChild(b);
            }
            into.AddChild(row);
        }

        static readonly string[] FontColors = { "font_color", "font_hover_color", "font_pressed_color" };

        static ColorRect Rule() => new ColorRect { Color = Color.FromHtml("#e2cfa9"), CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore };

        void Heading(string text)
        {
            var l = UiTheme.Label(text, 15, UiTheme.Brown);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            rows.AddChild(l);
        }

        public void Close()
        {
            if (!Visible) return;
            Visible = false;
            back?.Invoke();
        }

        public override void _Process(double delta)
        {
            // the game went to the title screen or left it meanwhile (the host closed): nothing to go back to
            if (Visible && GameWorld.Current is { } w && (w.Mode == GameMode.Title) != fromTitle) Visible = false;
        }

        public override void _Input(InputEvent e)
        {
            if (Visible && e.IsActionPressed(GameInput.Cancel) && !e.IsEcho()) { Close(); GetViewport().SetInputAsHandled(); }
        }
    }
}
