// Keeps the game at its frames a second when the machine is hot (GraphicsPreset.Pace: on at the Lowest level, a row of the
// graphics screen at any other). An old laptop draws the same picture at 1200 MHz when it is cool and at 600 after ten
// minutes of play, so no fixed setting is right for both. When the frames come late because of the graphics card, the world is
// drawn a step smaller and, where meshes have simpler versions (SimpleAfar, Art/PlainMeshes.cs), with those from nearer by;
// when there is room again for a while, a step back. Both change at once and neither is kept.
// It aims at the most frames a second that are drawn (GraphicsPreset.MaxFps), but at no more than Enough: without a limit
// nobody wants a blurred picture for the sake of 144 a second. Turned off it does nothing.
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("pace", 961)]
    public sealed partial class Pace : Node, IGameFeature
    {
        /// <summary>Of what is chosen: the resolution per side, and how far off (in pixels) a simpler version may be.</summary>
        static readonly (float Scale, float Lods)[] Steps = { (1f, 1f), (0.92f, 1.4f), (0.84f, 1.9f), (0.76f, 2.6f), (0.68f, 3.4f) };
        /// <summary>The frames are late when they take this much longer than they should, on average over a second; there is room
        /// for a step back when the card needs less than this much of a frame.</summary>
        const double Late = 1.05, Room = 0.6, Busy = 0.7;

        /// <summary>How many steps down (0: the picture as it was chosen).</summary>
        public static int Step { get; private set; }
        public static float Scale => Steps[Step].Scale;
        public static float Lods => Steps[Step].Lods;

        /// <summary>The frames a second it aims at when there is no limit (or a higher one).</summary>
        const double Enough = 60;

        GameWorld world;
        double time, card, calm, wait = 5;
        int frames, late;
        bool raised, on;

        public void Init(GameWorld w)
        {
            world = w;
            Step = 0;
            SetProcess(DisplayServer.GetName() != "headless");
        }

        /// <summary>The frames a second aimed at: the limit in force, Enough at most, and (in step with the screen) no more than the
        /// screen shows.</summary>
        static double Target()
        {
            double fps = Engine.MaxFps > 0 ? Mathf.Min(Engine.MaxFps, Enough) : Enough;
            float screen = GraphicsFeature.VSync ? DisplayServer.ScreenGetRefreshRate() : 0f;
            return screen > 0f ? Mathf.Min(fps, screen) : fps;
        }

        public override void _Process(double delta)
        {
            if (GraphicsFeature.Preset.Pace != on)
            {
                on = !on;
                Clear();
                calm = late = 0; wait = 5; raised = false;
                if (on) RenderingServer.ViewportSetMeasureRenderTime(GetTree().Root.GetViewportRid(), true);
                else To(0);
            }
            if (!on) return;
            // (a hitch says nothing: something was loaded or built)
            if (delta > 0.2) { Clear(); return; }
            time += delta;
            card += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetTree().Root.GetViewportRid()) / 1000;
            frames++;
            if (time < 1) return;
            double want = 1.0 / Target(), took = time / frames, busy = card / frames / want;
            Clear();
            if (took > want * Late && busy > Busy)
            {
                calm = 0;
                if (++late < 2) return;
                late = 0;
                // (the step back was too soon: the next one waits longer)
                wait = raised ? Mathf.Min(wait * 2, 60) : wait;
                raised = false;
                To(Step + 1);
                return;
            }
            late = 0;
            calm = busy < Room ? calm + 1 : 0;
            if (calm < wait || Step == 0) return;
            calm = 0;
            raised = true;
            To(Step - 1);
        }

        void Clear() { time = card = 0; frames = 0; }

        void To(int step)
        {
            step = Mathf.Clamp(step, 0, Steps.Length - 1);
            if (step == Step) return;
            Step = step;
            world.Feature<RenderScale>()?.Apply();
            PlainMeshes.SetThreshold(GetTree().Root);
        }
    }
}
