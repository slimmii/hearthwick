// The agent's notebook in the game (docs/agents.md; Model/Notebook.cs is the book itself): its tools (remember, recall,
// forget), its file next to the journal (*.notes.json), and what comes to the agent without being asked for: the first
// page when a fresh conversation takes the body (agent_wake, which the gateway calls), and what it wrote about somebody
// the first time they speak to it in this conversation (AttachNotes).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents.Model;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentFeature
    {
        public Notebook Notes { get; private set; } = new();
        /// <summary>The notes this conversation has seen (or wrote): they are not brought up again.</summary>
        readonly HashSet<int> known = new();
        /// <summary>How many notes on somebody come along when they speak.</summary>
        const int OnSomebody = 4;

        string NotesFile => IdentityFile == null ? null : System.IO.Path.ChangeExtension(IdentityFile, ".notes.json");

        /// <summary>Takes up the notebook of who this game plays now (agent_join; without a file it is only in memory).</summary>
        public void ReadNotes()
        {
            Notes = new Notebook();
            known.Clear();
            if (NotesFile is not string path || !System.IO.File.Exists(path)) return;
            try { Notes = Notebook.FromJson(JsonNode.Parse(System.IO.File.ReadAllText(path))); }
            catch (Exception e)
            {
                // (put aside, or the next note would write over it)
                string aside = path + ".unread";
                GD.PrintErr($"[agent] could not read the notebook {path}: {e.Message} (kept as {aside})");
                try { System.IO.File.Move(path, aside, true); } catch (Exception) { }
            }
        }

        void WriteNotes()
        {
            if (NotesFile is not string path) return;
            try
            {
                System.IO.File.WriteAllText(path + ".tmp", Notes.ToJson().ToJsonString(McpJson.Pretty));
                System.IO.File.Move(path + ".tmp", path, true);
            }
            catch (Exception e) { GD.PrintErr($"[agent] could not write the notebook {path}: {e.Message}"); }
        }

        JsonArray Lines(IEnumerable<Note> l) => new(l.Select(n => (JsonNode)Notebook.Say(n, World.Time.Day)).ToArray());

        /// <summary>Somebody whose words go out with this answer (Attach, inbox): what the notebook has on them goes along, once.</summary>
        public void AttachNotes(McpToolResult r, IEnumerable<string> speakers)
        {
            var l = speakers.Where(n => !string.IsNullOrEmpty(n)).Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(n => Notes.On(n).Where(x => !known.Contains(x.Id)).Take(OnSomebody)).Distinct().ToList();
            if (l.Count == 0) return;
            foreach (var n in l) known.Add(n.Id);
            var lines = Lines(l);
            r.AddNote("your_notes", lines, "Your notebook says:\n" + string.Join("\n", lines.Select(x => (string)x)));
        }

        void RegisterNotes(McpRegistry r)
        {
            r.AddSync("remember", "Writes a line in your notebook. What you know now fades every so often; the notebook stays, and its plan, promises and " +
                "newest notes come back to you then, as does what you wrote about somebody when they speak. For what you would miss: your plan (kind plan: " +
                "there is one, a new one takes its place), what you promised, who somebody is, where something is, how something works. Not every step.",
                S.Object(("text", S.Str($"The note, in your own words ({Notebook.MaxText} characters at most).")),
                    ("kind", S.Str("What sort of note (default fact).", Notebook.Kinds)),
                    ("about", S.Str("Who or what it is about: a name (Bram), a place, a thing.")),
                    ("id", S.Int("Write over this note instead."))), (c, a) =>
                {
                    Note n, torn;
                    try { n = Notes.Write(a.Str("kind"), a.Str("about"), a.ReqStr("text"), World.Time.Day, World.Time.Hour, a.OptInt("id"), out torn); }
                    catch (ArgumentException e) { throw new McpToolException(e.Message); }
                    known.Add(n.Id);
                    WriteNotes();
                    var o = new JsonObject { ["noted"] = n.Id, ["notes"] = Notes.Notes.Count };
                    if (torn != null) o["full_so_this_went"] = Notebook.Say(torn, World.Time.Day);
                    return McpToolResult.Compact(o);
                }, mutates: true);

            r.AddSync("recall", "Looks in your notebook: the notes with these words (a name, a place, a thing), the best first; without words the newest. " +
                "A note says what was so when you wrote it.",
                S.Object(("words", S.Str("What to look for.")), ("kind", S.Str("Only this sort.", Notebook.Kinds)),
                    ("limit", S.Int("How many at most (default 10).", 1, 50))), (c, a) =>
                {
                    var l = Notes.Find(a.Str("words"), a.Str("kind"), Math.Clamp(a.Int("limit", 10), 1, 50), out int found);
                    foreach (var n in l) known.Add(n.Id);
                    return McpToolResult.Compact(new JsonObject { ["notes"] = Lines(l), ["found"] = found, ["in_all"] = Notes.Notes.Count });
                });

            r.AddSync("forget", "Crosses notes out in your notebook: a promise you kept, something that is no longer so.",
                S.Object(("ids", S.Any("Their numbers, e.g. [3, 12]."))), (c, a) =>
                {
                    var ids = (a.Node("ids") as JsonArray ?? new JsonArray(a.Node("ids")?.DeepClone())).Select(x => int.TryParse(x?.ToString(), out int i) ? i : -1).ToList();
                    var gone = ids.Select(Notes.Forget).Where(n => n != null).ToList();
                    if (gone.Count == 0) throw new McpToolException("no note of that number (recall shows them)");
                    WriteNotes();
                    return McpToolResult.Compact(new JsonObject { ["crossed_out"] = Lines(gone), ["notes"] = Notes.Notes.Count });
                }, mutates: true);

            r.AddSync("agent_wake", "A fresh conversation has this body now (the gateway says, at every join): the notebook's first page for it, and what was said these last minutes.", S.Object(), (c, a) =>
            {
                known.Clear();
                var page = Notes.Page();
                foreach (var n in page) known.Add(n.Id);
                var o = new JsonObject { ["notes"] = Lines(page), ["today"] = $"day {World.Time.Day}, {World.Time.Clock}" };
                if (Lately() is { Count: > 0 } said) o["said_lately"] = said;
                if (Notes.Notes.Count > page.Count) o["more"] = $"{Notes.Notes.Count - page.Count} older notes: recall looks them up";
                return McpToolResult.Compact(o);
            });
        }
    }
}
