// The screen while the world is built at the start (Main, GameWorld.GenerateSteps): the title, a bar and what is being done.
// It runs the steps itself, a frame each (the engine-free ones off the main thread), so the window keeps drawing and
// answering: without it the window stood blank and still for twenty seconds and looked hung. The bar goes by how long
// each step took last time (Core/LoadStep.cs: LoadTimes) and creeps on through a step, so it does not stand still while
// one runs off the main thread. It stays up over the first frames of the world (the shaders are compiled then) and fades.
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class LoadingScreen : CanvasLayer
    {
        Control root, fill;
        Label doing;
        double total = 1, done, stepExpected = 1, stepElapsed;
        float shown;
        bool running;

        /// <summary>The bar's length in the interface's units.</summary>
        const float BarW = 560, BarH = 18;

        public override void _Ready()
        {
            Layer = 120;
            ProcessMode = ProcessModeEnum.Always;
            root = new Control { Name = "Loading", Theme = UiTheme.Theme, MouseFilter = Control.MouseFilterEnum.Stop };
            root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(root);
            var bg = new ColorRect { Color = Color.FromHtml("#2b1b11"), MouseFilter = Control.MouseFilterEnum.Ignore };
            bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            root.AddChild(bg);

            var col = UiTheme.VBox(18);
            col.SetAnchorsPreset(Control.LayoutPreset.Center);
            col.GrowHorizontal = Control.GrowDirection.Both;
            col.GrowVertical = Control.GrowDirection.Both;
            col.Alignment = BoxContainer.AlignmentMode.Center;
            root.AddChild(col);
            var title = UiTheme.Label(GameInfo.Title, 84, Color.FromHtml("#fff6e0"), outline: true);
            title.AddThemeConstantOverride("outline_size", 20);
            title.AddThemeColorOverride("font_outline_color", Color.FromHtml("#7a4a2b"));
            title.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(title);
            col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

            var track = new Panel { CustomMinimumSize = new Vector2(BarW, BarH), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            track.AddThemeStyleboxOverride("panel", UiTheme.Box(Color.FromHtml("#1c110a"), UiTheme.Edge, 2, (int)(BarH / 2), 0, 0));
            col.AddChild(track);
            fill = new Panel { Position = new Vector2(3, 3), Size = new Vector2(0, BarH - 6) };
            fill.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Honey, UiTheme.Honey, 0, (int)(BarH / 2 - 3), 0, 0));
            track.AddChild(fill);

            doing = UiTheme.Label("", 22, UiTheme.CreamDark);
            doing.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(doing);

            var ver = UiTheme.Label($"v{GameInfo.Version}", 14, UiTheme.Mute);
            ver.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
            ver.GrowHorizontal = Control.GrowDirection.Begin;
            ver.GrowVertical = Control.GrowDirection.Begin;
            ver.OffsetRight = -24; ver.OffsetBottom = -18;
            root.AddChild(ver);
        }

        public override void _Process(double delta)
        {
            if (running) stepElapsed += delta * 1000;
            // (through a step up to nine tenths of what it should take: a slow machine's bar slows down, it never runs ahead)
            double target = (done + stepExpected * System.Math.Min(0.9, stepElapsed / stepExpected)) / total;
            shown = Mathf.Max(shown, Mathf.Lerp(shown, (float)target, (float)System.Math.Min(1, delta * 12)));
            fill.Size = new Vector2(Mathf.Max(BarH - 6, (BarW - 6) * Mathf.Clamp(shown, 0, 1)), BarH - 6);
        }

        /// <summary>Runs the steps in order, a frame each, and keeps how long they took for the next start.</summary>
        public async Task Run(IReadOnlyList<LoadStep> steps)
        {
            total = System.Math.Max(1, steps.Sum(s => LoadTimes.Expected(s.Id)));
            var took = new Dictionary<string, (double Ms, int Times)>();
            var sw = new System.Diagnostics.Stopwatch();
            foreach (var step in steps)
            {
                stepExpected = System.Math.Max(1, LoadTimes.Expected(step.Id));
                stepElapsed = 0;
                doing.Text = Loc.T(step.Text) + "...";
                // (drawn before the step starts: a step on the main thread holds the frame up)
                await Drawn();
                running = true;
                sw.Restart();
                if (step.Worker) await Task.Run(step.Run);
                else step.Run();
                running = false;
                took[step.Id] = took.TryGetValue(step.Id, out var t) ? (t.Ms + sw.Elapsed.TotalMilliseconds, t.Times + 1) : (sw.Elapsed.TotalMilliseconds, 1);
                done += stepExpected;
                stepElapsed = 0;
            }
            // (not headless: a dedicated host and the agents' bodies share the folder with the game on the desktop)
            if (DisplayServer.GetName() != "headless") LoadTimes.Remember(took);
            shown = 1;
            fill.Size = new Vector2(BarW - 6, BarH - 6);
        }

        /// <summary>Over the world's first frames (the shaders are compiled while they are drawn), then fades and goes.</summary>
        public async void Finish()
        {
            for (int i = 0; i < 3; i++) await Drawn();
            var tw = CreateTween();
            tw.TweenProperty(root, "modulate:a", 0f, 0.45);
            tw.TweenCallback(Callable.From(QueueFree));
        }

        /// <summary>Waits for a frame to be drawn (headless: for a frame).</summary>
        SignalAwaiter Drawn() => DisplayServer.GetName() == "headless"
            ? ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame)
            : ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
    }
}
