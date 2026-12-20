// Which of Godot's renderers draws the game. Forward+ does, as the project has it, except at the Lowest graphics level: there
// Mobile does, which colours a pixel for about a third of the work on an Iris Pro 5200 and leaves out only what Lowest has
// off anyway (ambient occlusion). A renderer can only be chosen before the game starts, so the choice is kept in a file of
// project settings that Godot reads at the start (project.godot: application/config/project_settings_override). It is there
// only while the level is Lowest; without it nothing is different.
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    public static class Renderer
    {
        const string File = "user://renderer.cfg";
        const string Text = "config_version=5\n\n[rendering]\n\nrenderer/rendering_method=\"mobile\"\n";

        static bool Wanted => GraphicsFeature.Level == GraphicsLevel.Lowest;
        static bool Kept => FileAccess.FileExists(File);
        /// <summary>The level wants another renderer than the one at work: it comes with the next start.</summary>
        public static bool Waiting => Choosable && Wanted != (RenderingServer.GetCurrentRenderingMethod() == "mobile");

        // (not on the OpenGL fallback, not without a screen, and not in a run for a level of its own)
        static bool Choosable => RenderingServer.GetRenderingDevice() != null && DisplayServer.GetName() != "headless"
            && !Args.Has("graphics");

        /// <summary>Keeps the level's renderer for the next start.</summary>
        public static void Keep()
        {
            if (!Choosable || Wanted == Kept) return;
            if (!Wanted) { DirAccess.RemoveAbsolute(File); return; }
            using var f = FileAccess.Open(File, FileAccess.ModeFlags.Write);
            f?.StoreString(Text);
        }

        /// <summary>At the start, before the world is made: keeps the level's renderer, and when Lowest is new here (the first start
        /// on such graphics) starts the game once more with it. True: the game is about to close for that.</summary>
        public static bool Restart(SceneTree tree)
        {
            bool had = Kept;
            Keep();
            // (only when the file is new, so it can never go round and round)
            if (had || !Kept || !Waiting) return false;
            GD.Print("[graphics] starting again with the Mobile renderer");
            var args = OS.GetCmdlineArgs().ToList();
            if (OS.GetCmdlineUserArgs() is { Length: > 0 } user) { args.Add("--"); args.AddRange(user); }
            OS.SetRestartOnExit(true, args.ToArray());
            tree.Quit();
            return true;
        }
    }
}
