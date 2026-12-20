// Keeps the Lowest graphics level at its 30 frames a second when the machine is hot. An old laptop draws the same picture
// at 1200 MHz when it is cool and at 600 after ten minutes of play, so no fixed setting is right for both. When the frames
// come late because of the graphics card, the world is drawn a step smaller and with simpler versions from nearer by
// (Art/PlainMeshes.cs); when there is room again for a while, a step back. Both change at once and neither is kept.
// At every other level this does nothing.
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("pace", 961)]
    public sealed partial class Pace : Node, IGameFeature
    {
        /// <summary>Of the level's own: the resolution per side, and how far off (in pixels) a simpler version may be.</summary>
        static readonly (float Scale, float Lods)[] Steps = { (1f, 1f), (0.92f, 1.4f), (0.84f, 1.9f), (0.76f, 2.6f), (0.68f, 3.4f) };
        /// <summary>The frames are late when they take this much longer than they should, on average over a second; there is room
        /// for a step back when the card needs less than this much of a frame.</summary>
        const double Late = 1.05, Room = 0.6, Busy = 0.7;

        /// <summary>How many steps down (0: the level as it is).</summary>
        public static int Step { get; private set; }
        public static float Scale => Steps[Step].Scale;
        public static float Lods => Steps[Step].Lods;

        GameWorld world;
        double time, card, calm, wait = 5;
        int frames, late;
        bool raised;

        public void Init(GameWorld w)
        {
            world = w;
            Step = 0;
            if (!PlainMeshes.On) { SetProcess(false); return; }
            RenderingServer.ViewportSetMeasureRenderTime(GetTree().Root.GetViewportRid(), true);
        }

        public override void _Process(double delta)
        {
            var p = GraphicsFeature.Preset;
            if (!p.PlainMeshes || p.MaxFps == 0) { To(0); return; }
            // (a hitch says nothing: something was loaded or built)
            if (delta > 0.2) { Clear(); return; }
            time += delta;
            card += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetTree().Root.GetViewportRid()) / 1000;
            frames++;
            if (time < 1) return;
            double want = 1.0 / p.MaxFps, took = time / frames, busy = card / frames / want;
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
            GetTree().Root.MeshLodThreshold = GraphicsFeature.Preset.PlainMeshes ? PlainMeshes.Pixels * Lods : 0f;
        }
    }
}
