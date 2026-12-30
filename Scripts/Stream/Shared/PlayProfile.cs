// What a player has of their own (the bag, the journal, the friends, how they look) while they play streamed: their files live on
// their own computer, the game that plays them runs on another. So they go along at the start and come back while one plays
// and at the end, and nothing may get lost on the way, whichever of the two computers or the network stops when.
//   * Server side (PlayProfile): a folder a player. The files a game there writes are sent home as they change; `acked` keeps
//     which version of each file the player's computer said it has written down. Whatever it did not is still here when they come
//     back: if their own files have not changed since, the ones here are the newer and go home first. If they have (they played
//     without the stream meanwhile), their own files win, and the ones here are put aside, never thrown away.
//   * The player's side (OwnFiles): writes what comes in place of its own, each file whole or not at all, with a copy of
//     what was there before the first change of a session (<file>.before-stream).
// A version is the SHA-256 of a file's text; no file is the empty version. Engine-free: Tests/StreamTest breaks the line at every step.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Hearthwick.Stream
{
    public static class PlayFiles
    {
        /// <summary>The files that travel, by the name they have on the way; each is a JSON object.</summary>
        public static readonly string[] Names = { "bag", "journal", "friends", "look" };
        /// <summary>The longest a file may be.</summary>
        public const int Longest = 4 << 20;

        public static string Version(string text) => string.IsNullOrEmpty(text) ? "" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

        /// <summary>A whole JSON object (a file read while it is being written is not).</summary>
        public static bool Whole(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > Longest) return false;
            try { return JsonNode.Parse(text) is JsonObject; } catch (Exception) { return false; }
        }

        /// <summary>A file's text; null when there is none, or it cannot be read now.</summary>
        public static string Read(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (Exception) { return null; }
        }

        /// <summary>Writes a file so that there is always a whole one: the old or the new.</summary>
        public static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string tmp = path + ".streamed.tmp";
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            {
                f.Write(Encoding.UTF8.GetBytes(text));
                f.Flush(flushToDisk: true);
            }
            File.Move(tmp, path, true);
        }
    }

    /// <summary>A player's files on the side of the server.</summary>
    public sealed class PlayProfile
    {
        public readonly string Dir;
        /// <summary>The save the game that plays them is given (--save): their files lie beside it.</summary>
        public string SavePath => Path.Combine(Dir, "save.json");
        readonly Dictionary<string, string> acked = new();
        string AckedPath => Path.Combine(Dir, "acked.json");

        /// <summary>id: what the player's computer calls itself, a secret of its own (the folder's name does not give it away).</summary>
        public PlayProfile(string players, string id)
        {
            Dir = Path.Combine(players, PlayFiles.Version(id)[..24].ToLowerInvariant());
            Directory.CreateDirectory(Dir);
            if (PlayFiles.Read(AckedPath) is string t && PlayFiles.Whole(t))
                foreach (var (k, v) in JsonNode.Parse(t).AsObject()) acked[k] = (string)v;
        }

        public string PathOf(string name) => Path.Combine(Dir, $"save.{name}.json");
        string Acked(string name) => acked.TryGetValue(name, out var v) ? v : "";
        string Here(string name) => PlayFiles.Read(PathOf(name)) is string t && PlayFiles.Whole(t) ? t : null;

        /// <summary>What the player's computer has not said it has: name and text.</summary>
        public List<(string Name, string Text)> Pending()
        {
            var l = new List<(string, string)>();
            foreach (var n in PlayFiles.Names)
                if (Here(n) is string t && PlayFiles.Version(t) != Acked(n)) l.Add((n, t));
            return l;
        }

        /// <summary>The player is there with their files: from now on the ones here are the newest. True: some of those that lay here still
        /// had to go home, and theirs had not changed since: those stand (they are in Pending). Else theirs are taken.</summary>
        public bool Begin(IReadOnlyDictionary<string, string> theirs)
        {
            string Theirs(string n) => theirs.TryGetValue(n, out var t) && PlayFiles.Whole(t) ? t : null;
            var waiting = Pending();
            if (waiting.Count > 0)
            {
                bool untouched = PlayFiles.Names.All(n => PlayFiles.Version(Theirs(n)) is var v && (v == Acked(n) || v == PlayFiles.Version(Here(n))));
                if (untouched)
                {
                    // (what they have already, but did not get round to saying so)
                    foreach (var n in PlayFiles.Names) if (PlayFiles.Version(Theirs(n)) is var v && v == PlayFiles.Version(Here(n))) acked[n] = v;
                    WriteAcked();
                    return true;
                }
                string aside = Path.Combine(Dir, "aside", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                Directory.CreateDirectory(aside);
                foreach (var (n, _) in waiting) File.Copy(PathOf(n), Path.Combine(aside, n + ".json"), true);
            }
            foreach (var n in PlayFiles.Names)
            {
                if (Theirs(n) is string t) PlayFiles.Write(PathOf(n), t);
                else if (File.Exists(PathOf(n))) File.Delete(PathOf(n));   // (what was not home yet is aside)
                acked[n] = PlayFiles.Version(Theirs(n));
            }
            WriteAcked();
            return false;
        }

        /// <summary>The save the game starts from: only how the player looks.</summary>
        public void WriteSave()
        {
            var look = Here("look") is string t ? JsonNode.Parse(t) : null;
            PlayFiles.Write(SavePath, new JsonObject { ["player"] = new JsonObject { ["appearance"] = look } }.ToJsonString());
        }

        /// <summary>The player's computer has written this version down.</summary>
        public void Got(string name, string version)
        {
            if (!PlayFiles.Names.Contains(name) || Acked(name) == version) return;
            acked[name] = version;
            WriteAcked();
        }

        void WriteAcked()
        {
            var o = new JsonObject();
            foreach (var (k, v) in acked) o[k] = v;
            PlayFiles.Write(AckedPath, o.ToJsonString());
        }
    }

    /// <summary>A player's own files on their own computer. The look is the save's, or the one it was changed into while streamed.</summary>
    public sealed class OwnFiles
    {
        readonly string save, dir;
        readonly Func<string> newLook;
        readonly HashSet<string> kept = new();

        /// <summary>save: the game's save, the files lie beside it; dir: where what belongs to playing streamed is kept; newLook: how somebody
        /// looks who has no save yet.</summary>
        public OwnFiles(string save, string dir, Func<string> newLook) { this.save = save; this.dir = dir; this.newLook = newLook; }

        string IdPath => Path.Combine(dir, "id");
        string LookPath => Path.Combine(dir, "look.json");

        /// <summary>What this computer calls itself to a server: made up once.</summary>
        public string Id()
        {
            if (PlayFiles.Read(IdPath) is string had && had.Trim().Length == 32) return had.Trim();
            string id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
            PlayFiles.Write(IdPath, id);
            return id;
        }

        public string PathOf(string name) => Path.ChangeExtension(save, $".{name}.json");

        string SavedLook()
        {
            try { return PlayFiles.Read(save) is string t ? JsonNode.Parse(t)?["player"]?["appearance"]?.ToJsonString() : null; }
            catch (Exception) { return null; }
        }

        /// <summary>Their look: the one kept from playing streamed, unless the save's has changed since.</summary>
        public string Look()
        {
            string saved = SavedLook();
            if (PlayFiles.Read(LookPath) is string t && PlayFiles.Whole(t) && JsonNode.Parse(t) is JsonObject o && (string)o["look"] is string look
                && PlayFiles.Whole(look) && (string)o["of"] == PlayFiles.Version(saved)) return look;
            if (saved != null) return saved;
            string made = newLook();
            WriteLook(made);
            return made;
        }

        void WriteLook(string look) =>
            PlayFiles.Write(LookPath, new JsonObject { ["of"] = PlayFiles.Version(SavedLook()), ["look"] = look }.ToJsonString());

        /// <summary>All there is, to send along. A file that is there and cannot be read throws: played without it, an empty one would come back in its place.</summary>
        public Dictionary<string, string> All()
        {
            var d = new Dictionary<string, string>();
            foreach (var n in PlayFiles.Names)
            {
                string t = n == "look" ? Look() : PlayFiles.Read(PathOf(n));
                if (PlayFiles.Whole(t)) d[n] = t;
                else if (n != "look" && File.Exists(PathOf(n))) throw new IOException($"cannot read {PathOf(n)}");
            }
            return d;
        }

        /// <summary>A newer version of a file came: it is written in place of the own one. The version that is there now, or null when it could not be.</summary>
        public string Take(string name, string text)
        {
            if (!PlayFiles.Names.Contains(name) || !PlayFiles.Whole(text)) return null;
            try
            {
                if (name == "look") WriteLook(text);
                else
                {
                    string path = PathOf(name);
                    if (kept.Add(name) && File.Exists(path)) File.Copy(path, path + ".before-stream", true);
                    PlayFiles.Write(path, text);
                }
                // (the look is put into a file of its own: said as it came)
                return name == "look" ? PlayFiles.Version(text) : PlayFiles.Version(PlayFiles.Read(PathOf(name)));
            }
            catch (Exception) { return null; }
        }
    }
}
