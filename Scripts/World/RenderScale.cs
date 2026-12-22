// How big the world is drawn. Up to a budget of pixels (the graphics level's MaxPixels, World/Graphics.cs: 2560 x 1440
// on High, 1920 x 1080 on Medium, 1280 x 720 on Low, 960 x 540 on Lowest; Pace.cs, where it is on, takes it down further while the
// graphics card cannot keep up) the 3D picture is drawn at the window's own resolution. A bigger window (maximized on a 4K screen it is 8 million pixels, more than the graphics
// card gets done in a sixtieth of a second, so frames come late and the picture stutters) gets the world drawn
// smaller and scaled up to the window; the UI and its text are always drawn at the window's resolution.
// --render-scale=x sets the scale by hand (1: the window's own resolution whatever its size).
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("render_scale", 960)]
    public sealed partial class RenderScale : Node, IGameFeature
    {
        /// <summary>The most pixels the world is drawn in (the graphics level's).</summary>
        public static int MaxPixels => GraphicsFeature.Preset.MaxPixels;

        Window window;
        float forced;

        public void Init(GameWorld w)
        {
            forced = Args.GetFloat("render-scale", 0f);
            window = w.GetTree().Root;
            window.SizeChanged += Apply;
            Apply();
        }

        public override void _ExitTree()
        {
            if (window != null && IsInstanceValid(window)) window.SizeChanged -= Apply;
        }

        /// <summary>The scale for a window of this size: 1 within the budget, less so the pixels drawn stay MaxPixels.</summary>
        public static float For(Vector2I size)
        {
            long pixels = (long)size.X * size.Y;
            int max = MaxPixels;
            return pixels <= max ? 1f : Mathf.Sqrt(max / (float)pixels);
        }

        public void Apply()
        {
            float scale = forced > 0f ? Mathf.Clamp(forced, 0.25f, 1f) : For(window.Size) * Pace.Scale;
            if (Mathf.IsEqualApprox(window.Scaling3DScale, scale)) return;
            window.Scaling3DScale = scale;
            Art.PlainMeshes.SetThreshold(window);
            GD.Print($"[render] window {window.Size.X} x {window.Size.Y}: the world drawn at {scale * 100f:0}% ({Mathf.RoundToInt(window.Size.X * scale)} x {Mathf.RoundToInt(window.Size.Y * scale)})");
        }
    }
}
