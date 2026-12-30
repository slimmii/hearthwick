// Which of Godot's renderers draws the game (GraphicsPreset.Mobile, a row of the graphics screen). Forward+ does, as the project
// has it, except at the Lowest graphics level: there Mobile does, which colours a pixel for about a third of the work on an
// Iris Pro 5200 and leaves out only what Lowest has off anyway (ambient occlusion, FSR). A renderer can only be chosen before the game starts, so the choice is kept in a file of
// project settings that Godot reads at the start (project.godot: application/config/project_settings_override). It is there
// only while Mobile is wanted; without it nothing is different.
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    public static class Renderer
    {
        const string File = "user://renderer.cfg";
        const string Text = "config_version=5\n\n[rendering]\n\nrenderer/rendering_method=\"mobile\"\n";

        static bool Wanted => GraphicsFeature.Preset.Mobile;
        static bool Kept => FileAccess.FileExists(File);
        /// <summary>Another renderer is wanted than the one at work: it comes with the next start. (In a run for a level of its own
        /// the one at work says nothing: there it is what was chosen since.)</summary>
        public static bool Waiting => Choosable ? Wanted != OnMobile : !OnOpenGl && DisplayServer.GetName() != "headless" && Wanted != GraphicsFeature.Started.Mobile;

        /// <summary>The renderer at work: Mobile, the OpenGL fallback (Compatibility, where there is no Vulkan), else Forward+.</summary>
        public static bool OnMobile => RenderingServer.GetCurrentRenderingMethod() == "mobile";
        public static bool OnOpenGl => RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
        public static string Name => OnOpenGl ? "OpenGL" : OnMobile ? "Mobile" : "Forward+";

        // (not on the OpenGL fallback, not without a screen, and not in a run for a level of its own)
        static bool Choosable => RenderingServer.GetRenderingDevice() != null && DisplayServer.GetName() != "headless"
            && !Args.Has("graphics");

        /// <summary>Keeps the wanted renderer for the next start.</summary>
        public static void Keep()
        {
            if (!Choosable || Wanted == Kept) return;
            if (!Wanted) { DirAccess.RemoveAbsolute(File); return; }
            using var f = FileAccess.Open(File, FileAccess.ModeFlags.Write);
            f?.StoreString(Text);
        }

        /// <summary>At the start, before the world is made: keeps the wanted renderer, and when Mobile is new here (the first start
        /// on graphics for the Lowest level) starts the game once more with it. True: the game is about to close for that.</summary>
        public static bool Restart(SceneTree tree)
        {
            bool had = Kept;
            Keep();
            // (only when the file is new, so it can never go round and round)
            if (had || !Kept || !Waiting) return false;
            GD.Print("[graphics] starting again with the Mobile renderer");
            OS.SetRestartOnExit(true, Arguments());
            tree.Quit();
            return true;
        }

        /// <summary>What the game was started with. Godot's own list leaves out what it took for itself (--path, --resolution,
        /// --position ...) and .NET inside Godot knows of none at all, so on Linux it is read from the system. Elsewhere it is Godot's
        /// list: the game's own flags, which is all there is when it is started by its launcher or its icon.</summary>
        public static string[] Arguments()
        {
            const string line = "/proc/self/cmdline";
            if (OS.GetName() == "Linux" && System.IO.File.Exists(line))
            {
                // (each ends in a zero; the first is the program)
                var all = System.IO.File.ReadAllText(line).Split('\0');
                if (all.Length > 1) return all[1..^1];
            }
            var args = OS.GetCmdlineArgs().ToList();
            if (OS.GetCmdlineUserArgs() is { Length: > 0 } user) { args.Add("--"); args.AddRange(user); }
            return args.ToArray();
        }
    }
}
