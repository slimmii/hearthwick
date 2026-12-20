// The graphics screen (the pause menu's and the title screen's Graphics button): the level on top (Auto, Lowest, Low,
// Medium, High), under it a row for each setting of its own (World/GraphicsOptions.cs), then the window (full screen, vertical
// sync) and the frames per second (UI/FpsCounter.cs). Every choice applies at once and is kept. The panel stands at the left with nothing dimmed, so the world beside
// it shows what a choice does. Esc or Back returns to where it was opened from.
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

        VBoxContainer col;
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
            col.CustomMinimumSize = new Vector2(620, 0);
            var panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 22, 8));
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
            UiTheme.Clear(col);
            var t = UiTheme.Label(Loc.T("Graphics"), 34);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(t);

            var levels = new[] { GraphicsLevel.Auto, GraphicsLevel.Lowest, GraphicsLevel.Low, GraphicsLevel.Medium, GraphicsLevel.High };
            Row("Quality", Loc.T("Sets everything below at once. Auto goes by your graphics card."),
                levels.Select(l => (GraphicsFeature.LevelText(l), l == GraphicsFeature.Chosen, (Action)(() => GraphicsFeature.Choose(l)))).ToArray(), Loc.T("Quality"), again: GraphicsFeature.AnyOwn);
            Rule();
            foreach (var o in GraphicsOption.All)
            {
                string now = o.Get(GraphicsFeature.Preset);
                Row(o.Key, Loc.T(o.Hint), o.Choices.Select(c => (Loc.T(c.Name), c.Value == now, (Action)(() => GraphicsFeature.Set(o, c.Value)))).ToArray(),
                    Loc.T(o.Name), GraphicsFeature.IsOwn(o));
            }
            Rule();
            OnOff("fullscreen", Loc.T("Full screen"), Loc.T("Fill the whole screen."), GraphicsFeature.Fullscreen, GraphicsFeature.SetFullscreen);
            OnOff("vsync", Loc.T("Vertical sync"), Loc.T("Draw in step with the screen: no tearing, and no more frames than it can show."), GraphicsFeature.VSync, GraphicsFeature.SetVSync);

            OnOff("fps", Loc.T("Show fps"), Loc.T("Show the frames drawn each second at the top of the screen."), FpsFeature.On, on => { FpsFeature.Turn(on); Rebuild(); });

            hint = UiTheme.Label("", 15, UiTheme.Brown);
            hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            // (as wide as the column from the start: a wrapping label without a width asks for a line per letter, and the panel keeps that height)
            hint.CustomMinimumSize = new Vector2(col.CustomMinimumSize.X, 42);
            hint.VerticalAlignment = VerticalAlignment.Center;
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(hint);
            Hint(null);
            var b = UiTheme.Button(Loc.T("Back"), Close, 21, new Vector2(220, 46));
            b.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            col.AddChild(b);
        }

        /// <summary>The line at the bottom: what the row under the mouse does, else that a level undoes one's own choices.</summary>
        void Hint(string text) => hint.Text = text ?? (Renderer.Waiting ? Loc.T("This quality is complete the next time the game starts.")
            : GraphicsFeature.AnyOwn ? Loc.T("* changed by you. Pick a quality to put everything back to it.") : "");

        void OnOff(string id, string name, string about, bool on, Action<bool> set) =>
            Row(id, about, new[] { (Loc.T("Off"), !on, (Action)(() => set(false))), (Loc.T("On"), on, (Action)(() => set(true))) }, name);

        /// <summary>A row: its name (with a star when it is the player's own choice) and its choices side by side. again: the one
        /// in force can be picked too (the level, to undo one's own choices).</summary>
        void Row(string id, string about, (string Text, bool On, Action Pick)[] choices, string name, bool own = false, bool again = false)
        {
            var row = UiTheme.HBox(6);
            row.Name = id;
            row.MouseFilter = MouseFilterEnum.Stop;
            void Hover(Control c) { c.MouseEntered += () => Hint(about); c.MouseExited += () => Hint(null); }
            Hover(row);
            var l = UiTheme.Label(own ? name + " *" : name, 18, own ? UiTheme.Accent : null);
            l.CustomMinimumSize = new Vector2(180, 0);
            l.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(l);
            foreach (var (text, on, pick) in choices)
            {
                var b = UiTheme.Button(text, on && !again ? null : pick, 16, Choice);
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                if (on)
                {
                    var s = UiTheme.Box(UiTheme.Brown, UiTheme.Ink, 2, 10, 10, 1);
                    foreach (var state in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(state, s);
                    foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color" }) b.AddThemeColorOverride(c, UiTheme.Cream);
                }
                Hover(b);
                row.AddChild(b);
            }
            col.AddChild(row);
        }

        void Rule() => col.AddChild(new ColorRect { Color = Color.FromHtml("#e2cfa9"), CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore });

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
