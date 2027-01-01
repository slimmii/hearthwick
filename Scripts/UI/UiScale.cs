// How large the interface is drawn. It is laid out for a window of 1600 x 900; in a larger window (a 4K screen, a Retina
// display) it grows along, in a smaller one it shrinks a little, so it takes the same part of the screen everywhere. On top
// of that the player's own choice (the pause menu's Settings; user://settings.cfg, --ui-scale=f for one run). Godot does it
// with the window's ContentScaleFactor: the interface counts in units of its own (Unit window pixels each), and the 3D world is
// drawn at the window's own resolution as before. Whoever injects a pointer (the stream, the MCP) goes through ToWindow.
using System;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public static class UiScale
    {
        const string File = "user://settings.cfg";
        static readonly Vector2 Layout = new(1600, 900);
        /// <summary>The choices: how many times the size that fits the window.</summary>
        public static readonly (string Name, float Times)[] Choices = { (Loc.N("Small"), 0.85f), (Loc.N("Normal"), 1f), (Loc.N("Large"), 1.2f), (Loc.N("Huge"), 1.4f) };

        /// <summary>The player's choice (a Times of Choices).</summary>
        public static float Chosen { get; private set; } = 1f;
        /// <summary>Window pixels to a unit of the interface.</summary>
        public static float Unit { get; private set; } = 1f;
        static Window window;

        /// <summary>(The program's own window; a game that is one of several in it has none, and its interface is as it is laid out.)</summary>
        public static void Init(Viewport v)
        {
            if (v is not Window w) return;
            window = w;
            var cfg = new ConfigFile();
            if (cfg.Load(File) == Error.Ok) Chosen = Math.Clamp((float)(double)cfg.GetValue("hud", "scale", 1.0), 0.5f, 2f);
            w.SizeChanged += Fit;
            Fit();
        }

        static void Fit()
        {
            if (window == null || !GodotObject.IsInstanceValid(window)) return;
            var size = (Vector2)window.Size;
            float fits = Mathf.Min(size.X / Layout.X, size.Y / Layout.Y);
            // (in steps of a twentieth: a window dragged larger does not make the text swim)
            float f = Args.Has("ui-scale") ? Args.GetFloat("ui-scale", 1f) : Mathf.Snapped(Mathf.Clamp(fits, 0.7f, 4f) * Chosen, 0.05f);
            f = Mathf.Clamp(f, 0.5f, 5f);
            if (Mathf.IsEqualApprox(f, window.ContentScaleFactor) && Mathf.IsEqualApprox(f, Unit)) return;
            Unit = f;
            window.ContentScaleFactor = f;
        }

        public static void Choose(float times)
        {
            Chosen = times;
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue("hud", "scale", times);
            cfg.Save(File);
            Fit();
        }

        /// <summary>A place on the interface (what controls, UnprojectPosition and GameInput.Pointer count in) in the window's
        /// pixels (what an injected mouse event counts in).</summary>
        public static Vector2 ToWindow(Vector2 at) => at * Unit;
        public static Vector2 FromWindow(Vector2 px) => px / Unit;
    }
}
