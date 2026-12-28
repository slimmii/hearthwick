// An AI agent's notebook (docs/agents.md, The notebook), engine-free: what it wrote down to remember, as a claude's
// conversation is short and starts afresh every so often. A note is a line of its own words, of a kind, mostly about
// somebody or something, with the valley's day and hour it was written. Few and short: at Max the note least looked at goes (never
// the plan, and promises last). Search is by words (their beginnings, so "oyster" finds "oysters").
// It is kept in a file next to the agent's journal (AgentFeature.Notes.cs) and no one else ever reads it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

namespace Hearthwick.Agents.Model
{
    public sealed class Note
    {
        public int Id;
        public string Kind, About, Text;
        /// <summary>When it was written, by the valley's clock.</summary>
        public int Day;
        public double Hour;
        /// <summary>Counts up with every note written or found again: the lowest is the one longest not needed.</summary>
        public long Used;
    }

    public sealed class Notebook
    {
        /// <summary>What one is at now and means to do next: there is one at a time, a new one takes its place.</summary>
        public const string Plan = "plan";
        public const string Promise = "promise", Person = "person", Place = "place", Fact = "fact";
        public static readonly string[] Kinds = { Plan, Promise, Person, Place, Fact };

        public const int Max = 200, MaxText = 300, MaxAbout = 40;
        /// <summary>How many promises and other notes the first page has (Page).</summary>
        public const int PagePromises = 10, PageNotes = 8;

        readonly List<Note> notes = new();
        int nextId = 1;
        long clock;

        public IReadOnlyList<Note> Notes => notes;
        public Note Get(int id) => notes.FirstOrDefault(n => n.Id == id);

        /// <summary>Writes a note (id: over an old one). Null text or a kind there is not: ArgumentException, with what to
        /// say. torn: the note that had to go for it, or null.</summary>
        public Note Write(string kind, string about, string text, int day, double hour, int? id, out Note torn)
        {
            torn = null;
            text = Line(text);
            about = Line(about);
            if (text.Length == 0) throw new ArgumentException("write something down (text)");
            if (text.Length > MaxText) throw new ArgumentException($"a note is {MaxText} characters at most, this is {text.Length}: say it shorter, or make two of it");
            if (about.Length > MaxAbout) throw new ArgumentException($"about is a name or a word or two ({MaxAbout} characters at most)");
            Note n = null;
            if (id is int i) { n = Get(i) ?? throw new ArgumentException($"there is no note {i} (recall shows them with their numbers)"); kind ??= n.Kind; if (about.Length == 0) about = n.About ?? ""; }
            kind ??= Fact;
            if (!Kinds.Contains(kind)) throw new ArgumentException("a note's kind is one of: " + string.Join(", ", Kinds));
            // (the plan's place is taken by the new one; the same thing said again is the same note)
            n ??= kind == Plan ? notes.FirstOrDefault(x => x.Kind == Plan)
                : notes.FirstOrDefault(x => x.Kind == kind && Same(x.About ?? "", about) && Same(x.Text, text));
            if (n == null)
            {
                if (notes.Count >= Max)
                {
                    torn = notes.Where(x => x.Kind != Plan).OrderBy(x => x.Kind == Promise).ThenBy(x => x.Used).First();
                    notes.Remove(torn);
                }
                notes.Add(n = new Note { Id = nextId++ });
            }
            else if (kind == Plan) notes.RemoveAll(x => x.Kind == Plan && x != n);
            n.Kind = kind; n.About = about.Length == 0 ? null : about; n.Text = text; n.Day = day; n.Hour = hour; n.Used = ++clock;
            return n;
        }

        /// <summary>Crosses a note out. -> it, or null.</summary>
        public Note Forget(int id)
        {
            var n = Get(id);
            if (n != null) notes.Remove(n);
            return n;
        }

        /// <summary>The notes with these words, the best first (no words: the newest first), of a kind if one is given.</summary>
        public List<Note> Find(string words, string kind, int limit, out int found)
        {
            var asked = Words(words).Distinct().ToList();
            var hits = notes.Where(n => string.IsNullOrEmpty(kind) || n.Kind == kind)
                .Select(n => (Note: n, Score: asked.Count == 0 ? 1.0 : Score(n, asked)))
                .Where(h => h.Score > 0).OrderByDescending(h => h.Score).ThenByDescending(h => h.Note.Day * 24 + h.Note.Hour).ThenByDescending(h => h.Note.Id).ToList();
            found = hits.Count;
            var l = hits.Take(limit).Select(h => h.Note).ToList();
            // (what is looked up is of use: it stays longest)
            if (asked.Count > 0) foreach (var n in Enumerable.Reverse(l)) n.Used = ++clock;
            return l;
        }

        /// <summary>What it has on somebody, by name, the newest first; a promise before all else.</summary>
        public List<Note> On(string name)
        {
            var who = Words(name).ToList();
            if (who.Count == 0) return new();
            // (all of the name, as whole words: "Bram" is not "Bramble", and "Bram and Yarrow" is about both)
            return notes.Where(n => n.Kind != Plan && n.About != null && who.All(Words(n.About).Contains))
                .OrderByDescending(n => n.Kind == Promise).ThenByDescending(n => n.Day * 24 + n.Hour).ThenByDescending(n => n.Id).ToList();
        }

        /// <summary>The page one begins a fresh conversation with: the plan, the promises, and what was written last.</summary>
        public List<Note> Page()
        {
            IEnumerable<Note> Newest(Func<Note, bool> of) => notes.Where(of).OrderByDescending(n => n.Day * 24 + n.Hour).ThenByDescending(n => n.Id);
            return Newest(n => n.Kind == Plan).Concat(Newest(n => n.Kind == Promise).Take(PagePromises))
                .Concat(Newest(n => n.Kind != Plan && n.Kind != Promise).Take(PageNotes)).ToList();
        }

        /// <summary>A note as its reader gets it, in one line: "[12] promise, Bram (yesterday, 14:30): ...".</summary>
        public static string Say(Note n, int today)
        {
            int ago = today - n.Day;
            string day = ago <= 0 ? "today" : ago == 1 ? "yesterday" : $"{ago} days ago";
            int m = Math.Clamp((int)(n.Hour * 60), 0, 24 * 60 - 1);
            return $"[{n.Id}] {n.Kind}{(n.About == null ? "" : ", " + n.About)} ({day}, {m / 60:00}:{m % 60:00}): {n.Text}";
        }

        // ---- the file

        public JsonObject ToJson() => new()
        {
            ["v"] = 1, ["next"] = nextId, ["clock"] = clock,
            ["notes"] = new JsonArray(notes.Select(n =>
            {
                var o = new JsonObject { ["id"] = n.Id, ["kind"] = n.Kind, ["text"] = n.Text, ["day"] = n.Day, ["hour"] = Math.Round(n.Hour, 4), ["used"] = n.Used };
                if (n.About != null) o["about"] = n.About;
                return (JsonNode)o;
            }).ToArray()),
        };

        public static Notebook FromJson(JsonNode doc)
        {
            var b = new Notebook();
            if (doc is not JsonObject o || o["notes"] is not JsonArray arr) throw new FormatException("not a notebook");
            foreach (var e in arr)
                b.notes.Add(new Note
                {
                    Id = (int)e["id"], Kind = (string)e["kind"], About = (string)e["about"], Text = (string)e["text"],
                    Day = (int)e["day"], Hour = (double)e["hour"], Used = (long?)e["used"] ?? 0,
                });
            b.nextId = Math.Max((int?)o["next"] ?? 1, b.notes.Count == 0 ? 1 : b.notes.Max(n => n.Id) + 1);
            b.clock = Math.Max((long?)o["clock"] ?? 0, b.notes.Count == 0 ? 0 : b.notes.Max(n => n.Used));
            return b;
        }

        // ---- words

        static string Line(string s) => string.Join(' ', (s ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        static bool Same(string a, string b) => Words(a).SequenceEqual(Words(b));

        /// <summary>A text's words, small and without accents.</summary>
        static IEnumerable<string> Words(string s)
        {
            var w = new StringBuilder();
            foreach (char ch in (s ?? "").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark || ch is '\'' or '’') continue;
                if (char.IsLetterOrDigit(ch)) w.Append(char.ToLowerInvariant(ch));
                else if (w.Length > 0) { yield return w.ToString(); w.Clear(); }
            }
            if (w.Length > 0) yield return w.ToString();
        }

        /// <summary>How well a note answers the words asked for: each counts once, most as whom or what it is about; the
        /// little words count for next to nothing.</summary>
        static double Score(Note n, List<string> asked)
        {
            var about = Words(n.About).ToList();
            var text = Words(n.Text).ToList();
            double sum = 0;
            foreach (var q in asked)
            {
                double weight = q.Length < 4 && !about.Contains(q) ? 0.1 : 1;
                sum += weight * (about.Contains(q) ? 3 : text.Contains(q) ? 1.5 : about.Any(w => Akin(w, q)) ? 2 : text.Any(w => Akin(w, q)) ? 1 : n.Kind == q ? 1 : 0);
            }
            return sum;
        }

        /// <summary>One is the beginning of the other (four letters at least): oyster, oysters.</summary>
        static bool Akin(string a, string b) => Math.Min(a.Length, b.Length) >= 4 && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal));
    }
}
