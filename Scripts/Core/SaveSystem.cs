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
        public static string Path => PathOverride ?? (Args.Get("save") is { Length: > 0 } p && p != "memory" ? p : ProjectSettings.GlobalizePath("user://save.json"));

        public static bool Exists => InMemory ? memory != null : System.IO.File.Exists(Path);

        /// <summary>Playing in someone else's world (a guest in a multiplayer game): never write it over this game's save.</summary>
        public static bool Suspended;

        public static void Save(GameWorld w)
        {
            if (Suspended || w.Loading) return;   // (half a game would be written over a whole one)
            var doc = w.SaveState();
            if (InMemory) { memory = doc; return; }
            try
            {
                var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path));
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                var tmp = Path + ".tmp";
                // a JsonWriter, not ToJsonString(options): serializer options need a type resolver in this runtime
                using (var fs = System.IO.File.Create(tmp))
                using (var jw = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                    doc.WriteTo(jw);
                System.IO.File.Move(tmp, Path, true);
                GD.Print($"[save] saved {Path}");
            }
            catch (Exception e) { GD.PrintErr($"[save] could not save {Path}: {e.Message}"); }
        }

        public static JsonObject Load()
        {
            if (InMemory) return memory?.DeepClone() as JsonObject;
            try { return JsonNode.Parse(System.IO.File.ReadAllText(Path)) as JsonObject; }
            catch (Exception e) { GD.PrintErr($"[save] could not read {Path}: {e.Message}"); return null; }
        }
    }
}
