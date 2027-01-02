// Play streamed, on the player's own computer: whether this start is one (Main asks before it builds the world), and the way there and back.
// Such a start builds no world at all: it opens PlayScreen, which shows the pictures a server draws and sends it the keys. Going from the
// one to the other starts the game again (as World/Renderer.cs does), so nothing of the world stays in the memory.
//   --streamed=<address[:port]>   play streamed at this server       --play-here   play on this computer, whatever was chosen
//   --my-world   with it: in one's own world, which runs on this computer without a window while that server draws it (OwnWorld.cs)
// user://settings.cfg [streamed]: address, name (the server's), own (one's own world), always (every start is streamed), quality, volume.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.Stream
{
    public static class PlayStreamed
    {
        const string File = "user://settings.cfg", Part = "streamed";

        /// <summary>The server to play at from the start, or null: the world is built on this computer.</summary>
        public static string Address
        {
            get
            {
                if (Args.Get("streamed") is { Length: > 0 } a) return a;
                // (a start that was told anything else to do does that)
                if (Args.All.Keys.Any(k => k is not ("lang" or "ui-scale" or "graphics")) || DisplayServer.GetName() == "headless") return null;
                return Always && Get("address", "") is { Length: > 0 } kept ? kept : null;
            }
        }

        /// <summary>It is one's own world that is played in, not the server's.</summary>
        public static bool Own => Args.Has("my-world") || (!Args.Has("streamed") && Get("own", false));

        public static bool Always { get => Get("always", false); set => Set("always", value); }
        public static string ServerName { get => Get("name", ""); set => Set("name", value); }

        /// <summary>Whether this computer can show a stream.</summary>
        public static bool Possible
        {
            get
            {
                if (!OS.HasFeature("template") && VideoLib.Folders.Count == 0) VideoLib.Folders.Add(ProjectSettings.GlobalizePath("res://Native/video/lib"));
                return DisplayServer.GetName() != "headless" && VideoLib.Here;
            }
        }

        public static T Get<[MustBeVariant] T>(string key, T otherwise)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(File) != Error.Ok || !cfg.HasSectionKey(Part, key)) return otherwise;
            return cfg.GetValue(Part, key, Variant.From(otherwise)).As<T>();
        }

        public static void Set<[MustBeVariant] T>(string key, T value)
        {
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue(Part, key, Variant.From(value));
            cfg.Save(File);
        }

        /// <summary>Starts the game again as a screen for this server (own: for one's own world, drawn there).</summary>
        public static void Go(SceneTree tree, string address, string name, bool own = false)
        {
            Set("address", address);
            Set("own", own);
            ServerName = name ?? "";
            Again(tree, "--streamed=" + address, own ? "--my-world" : null);
        }

        /// <summary>Starts the game again as itself: the world on this computer.</summary>
        public static void Home(SceneTree tree) => Again(tree, "--play-here");

        // (what else it was started with stays, but for what says how it begins)
        static void Again(SceneTree tree, string how, string more = null)
        {
            var l = new List<string>();
            foreach (var a in World.Renderer.Arguments())
                if (!new[] { "--streamed", "--my-world", "--play-here", "--new", "--continue", "--creator", "--join", "--host" }.Contains(a.Split('=')[0])) l.Add(a);
            if (!l.Contains("--")) l.Add("--");
            l.Add(how);
            if (more != null) l.Add(more);
            GD.Print($"[play] starting again: {how}");
            OS.SetRestartOnExit(true, l.ToArray());
            tree.Quit();
        }
    }
}
