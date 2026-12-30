// The screen while the world is built at the start (Main, GameWorld.GenerateSteps) and while a game is put into it (a new one, a
// saved one, the one joined: Main.Behind, GameWorld.LoadParts): the title, a bar and what is being done.
// It runs the steps itself, a frame each (the engine-free ones off the main thread), so the window keeps drawing and
// answering: without it the window stood blank and still for twenty seconds and looked hung. The bar goes by how long
// each step took last time (Core/LoadStep.cs: LoadTimes) and creeps on through a step, so it does not stand still while
// one runs off the main thread. It stays up over the first frames of the world, till they come smoothly (the shaders are
// compiled then, and much is made that is near the player), and fades. Keys and clicks stop at it.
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

        Stream.PlayOffer offer;
        /// <summary>Something else to do than wait, under the bar (Stream/PlayOffer.cs). It goes once the world is there.</summary>
        public void Offer(Stream.PlayOffer o)
        {
            offer = o;
            o.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
            o.GrowVertical = Control.GrowDirection.Begin;
            o.OffsetBottom = -70;
            root.AddChild(o);
        }

        // (what lies under it gets neither the keys nor the clicks; the keys held are known all the same, Core/GameInput.cs)
        public override void _Input(InputEvent e) { if (!going && !(e is InputEventMouse && offer?.Shown == true)) GetViewport().SetInputAsHandled(); }
        bool going;

        static bool Headless => DisplayServer.GetName() == "headless";

        /// <summary>How long the parts of a game are put into the world before a frame is drawn (ms).</summary>
        const double Budget = 40;

        /// <summary>Goes through a game's parts (GameWorld.LoadParts), drawing a frame every now and then, and keeps how long each feature took
        /// for the next time. ids: the features whose parts they are; enter: what follows on the last part at once, before anything
        /// that was deferred (GameWorld.AfterLoad), and whatever went wrong.</summary>
        public async Task Run(IEnumerable<LoadPart> parts, IEnumerable<string> ids, System.Action enter)
        {
            double Expected(string id) => LoadTimes.Expected(LoadPart.Key(id), 2);
            total = System.Math.Max(1, ids.Sum(Expected));
            done = stepElapsed = shown = 0;
            stepExpected = 1;
            var took = new Dictionary<string, (double Ms, int Times)>();
            string now = null;
            double before = 0;
            var part = System.Diagnostics.Stopwatch.StartNew();
            var frame = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                foreach (var p in parts)
                {
                    double ms = (took.TryGetValue(LoadPart.Key(p.Id), out var t) ? t.Ms : 0) + part.Elapsed.TotalMilliseconds;
                    took[LoadPart.Key(p.Id)] = (ms, 1);
                    if (p.Id != now) { if (now != null) before += Expected(now); now = p.Id; }
                    done = before + Expected(p.Id) * p.Done;
                    if (frame.Elapsed.TotalMilliseconds >= Budget)
                    {
                        doing.Text = Loc.T(p.Text) + "...";
                        await Drawn();
                        frame.Restart();
                    }
                    part.Restart();
                }
            }
            catch (System.Exception e) { GD.PrintErr($"[main] loading the game: {e}"); }
            enter();
            if (!Headless) LoadTimes.Remember(took);
            done = total;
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
            if (!Headless) LoadTimes.Remember(took);
            shown = 1;
            fill.Size = new Vector2(BarW - 6, BarH - 6);
        }

        /// <summary>Shown, with the bar at its start: what follows holds the frames up.</summary>
        public async Task Appear(string text)
        {
            doing.Text = Loc.T(text) + "...";
            done = stepElapsed = shown = 0;
            await Drawn();
            await Drawn();   // (the first may have been under way when this was added)
        }

        /// <summary>Waits for the world's first frames to be over: till three in a row took about as long as the quickest, for so many
        /// seconds at most (a slow card's never come evenly).</summary>
        public async Task Settle(double most = 2.5)
        {
            var all = System.Diagnostics.Stopwatch.StartNew();
            var one = System.Diagnostics.Stopwatch.StartNew();
            double best = double.MaxValue;
            for (int calm = 0; calm < 3 && all.Elapsed.TotalSeconds < most;)
            {
                await Drawn();
                double ms = one.Elapsed.TotalMilliseconds;
                one.Restart();
                best = System.Math.Min(best, ms);
                calm = ms < System.Math.Max(25, best * 1.6) ? calm + 1 : 0;
            }
        }

        /// <summary>Fades and goes.</summary>
        public void Finish()
        {
            going = true;
            root.MouseFilter = Control.MouseFilterEnum.Ignore;
            var tw = CreateTween();
            tw.TweenProperty(root, "modulate:a", 0f, 0.45);
            tw.TweenCallback(Callable.From(QueueFree));
        }

        /// <summary>Waits for a frame to be drawn (headless: for a frame).</summary>
        SignalAwaiter Drawn() => Headless
            ? ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame)
            : ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
    }
}
