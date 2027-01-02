// The save file: one JSON document (GameWorld.SaveState) in the user data folder. --save=<path> uses another file,
// --save=memory never touches disk (tests, MCP sessions that must not change the real save).
using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;

namespace Hearthwick.Core
{
    public static class GameInfo
    {
        public const string Title = "Hearthwick";
        public const string Version = "0.1.0";
    }

    public static class SaveSystem
    {
        static JsonObject memory;

        /// <summary>Another save file from now on (an agent's game, once it knows who it plays: its own file and journal).</summary>
        public static string PathOverride;
        public static bool InMemory => PathOverride == null && Args.Get("save") == "memory";
        /// <summary>This game has no player who owns anything (their bag, journal, friends): nothing of that is read or written beside the save. (One's own
        /// world that runs for a game elsewhere keeps its owner's save: their files are looked after by Stream/PlayScreen.cs.)</summary>
        public static bool NothingOwn => InMemory || Stream.OwnWorldFeature.Hosting;
        public static string Path => PathOverride ?? (Args.Get("save") is { Length: > 0 } p && p != "memory" ? p : ProjectSettings.GlobalizePath("user://save.json"));

        public static bool Exists => InMemory ? memory != null : System.IO.File.Exists(Path);

        /// <summary>Playing in someone else's world (a guest in a multiplayer game): never write it over this game's save.</summary>
        public static bool Suspended;

        static readonly object writing = new();
        static int asked, written;

        /// <summary>Writes the game down. later: the file is written off the main thread (the save every two minutes, while one plays:
        /// it would hold the game up for three frames); else it is there when this is done.</summary>
        public static void Save(GameWorld w, bool later = false)
        {
            if (Suspended || w.Loading) return;   // (half a game would be written over a whole one)
            var doc = w.SaveState();
            if (InMemory) { memory = doc; return; }
            var (path, turn) = (Path, ++asked);
            if (later) System.Threading.Tasks.Task.Run(() => Write(doc, path, turn));
            else Write(doc, path, turn);
        }

        static void Write(JsonObject doc, string path, int turn)
        {
            lock (writing)
            {
                if (turn < written) return;   // (a newer one was faster)
                try
                {
                    var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
                    if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                    var tmp = path + ".tmp";
                    // a JsonWriter, not ToJsonString(options): serializer options need a type resolver in this runtime
                    using (var fs = System.IO.File.Create(tmp))
                    using (var jw = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                        doc.WriteTo(jw);
                    System.IO.File.Move(tmp, path, true);
                    written = turn;
                    GD.Print($"[save] saved {path}");
                }
                catch (Exception e) { GD.PrintErr($"[save] could not save {path}: {e.Message}"); }
            }
        }

        public static JsonObject Load()
        {
            if (InMemory) return memory?.DeepClone() as JsonObject;
            try { lock (writing) return JsonNode.Parse(System.IO.File.ReadAllText(Path)) as JsonObject; }
            catch (Exception e) { GD.PrintErr($"[save] could not read {Path}: {e.Message}"); return null; }
        }
    }
}
