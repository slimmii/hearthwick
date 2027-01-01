// The names and times the record keepers write down (engine-free): for every record the best time of everybody who ever took
// it, best first. The game that keeps the living world has the book (Records/RecordsFeature.cs) and saves it with the world; the
// others have a copy. People go by their bag's key, as with the showpieces and the carriages: whoever changes their name
// stays who they are. Times are whole hundredths of a second.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Records.Model
{
    public sealed class RecordEntry
    {
        public string Key, Name = "";
        /// <summary>Their best time (hundredths of a second), and the world's day it was ridden on.</summary>
        public int Best, Day;
        /// <summary>How often they came to the end.</summary>
        public int Times;
        /// <summary>Of two with the same time the one who had it first comes first.</summary>
        public int Order;
    }

    /// <summary>What came of handing in a time.</summary>
    /// <param name="Place">The place their best has now (1 is the record).</param>
    /// <param name="Better">Faster than they ever were (their first time is, too).</param>
    /// <param name="Record">The fastest of all, and nobody had it before with this time.</param>
    /// <param name="Before">Their best before this (hundredths), 0: they had none.</param>
    /// <param name="Old">The record before this (hundredths), 0: there was none; and whose it was.</param>
    public sealed record RecordResult(int Place, bool Better, bool Record, int Before, int Old, string OldName)
    {
        /// <summary>What the keeper pays (coins): for every ride that comes to its end, for being faster than ever, and for the
        /// record. About what a bagful of finds is worth: taking records earns a living, it does not make rich.</summary>
        public const int ForFinish = 100, ForBetter = 50, ForRecord = 150;
        public int Coins => ForFinish + (Better ? ForBetter : 0) + (Record ? ForRecord : 0);
    }

    public sealed class RecordBook
    {
        /// <summary>So many names a record keeps at most: the slowest go.</summary>
        public const int Most = 200;
        /// <summary>Nobody is written down with more than a day of it.</summary>
        public const int Longest = 24 * 360000;

        readonly Dictionary<string, List<RecordEntry>> all = new();
        int order;

        /// <summary>Everybody's best for a record, best first.</summary>
        public IReadOnlyList<RecordEntry> Of(string kind) => all.TryGetValue(kind, out var l) ? l : Array.Empty<RecordEntry>();
        public RecordEntry Best(string kind) => Of(kind) is { Count: > 0 } l ? l[0] : null;

        public RecordEntry Of(string kind, string key, out int place)
        {
            var l = Of(kind);
            for (int i = 0; i < l.Count; i++) if (l[i].Key == key) { place = i + 1; return l[i]; }
            place = 0;
            return null;
        }

        /// <summary>Somebody came to the end in so many hundredths of a second.</summary>
        public RecordResult Enter(string kind, string key, string name, int time, int day)
        {
            if (!all.TryGetValue(kind, out var l)) all[kind] = l = new();
            time = Math.Clamp(time, 1, Longest);
            var old = l.Count > 0 ? l[0] : null;
            int oldBest = old?.Best ?? 0; string oldName = old?.Name;
            var e = Of(kind, key, out _);
            int before = e?.Best ?? 0;
            if (e == null) l.Add(e = new RecordEntry { Key = key });
            e.Name = name ?? "";
            e.Times++;
            bool better = before == 0 || time < before;
            if (better) { e.Best = time; e.Day = day; e.Order = ++order; }
            Sort(l);
            Of(kind, key, out int place);
            return new RecordResult(place, better, better && place == 1, before, oldBest, oldName);
        }

        static void Sort(List<RecordEntry> l)
        {
            l.Sort((a, b) => a.Best != b.Best ? a.Best.CompareTo(b.Best) : a.Order.CompareTo(b.Order));
            if (l.Count > Most) l.RemoveRange(Most, l.Count - Most);
        }

        /// <summary>A time as it is written: 7:04.38, or 1:02:09.50 for whoever took very long.</summary>
        public static string Clock(int hundredths)
        {
            int c = Math.Max(0, hundredths), s = c / 100, m = s / 60, h = m / 60;
            return h > 0 ? $"{h}:{m % 60:00}:{s % 60:00}.{c % 100:00}" : $"{m}:{s % 60:00}.{c % 100:00}";
        }

        // ---- saving, and what the others are told

        public JsonObject ToJson()
        {
            var o = new JsonObject { ["v"] = 1 };
            foreach (var (kind, l) in all)
                o[kind] = new JsonArray(l.Select(e => (JsonNode)new JsonObject { ["key"] = e.Key, ["name"] = e.Name, ["best"] = e.Best, ["day"] = e.Day, ["times"] = e.Times }).ToArray());
            return o;
        }

        /// <summary>The book of a save or a message, in place of what was in it. What is broken in it is left out; a record this
        /// version does not know stays, so a newer game finds it again.</summary>
        public void Read(JsonNode n)
        {
            all.Clear(); order = 0;
            if (n is not JsonObject o) return;
            foreach (var (kind, x) in o)
            {
                if (x is not JsonArray a) continue;
                var l = new List<RecordEntry>();
                foreach (var y in a)
                {
                    if (y is not JsonObject e || Text(e["key"]) is not { Length: > 0 } key || Num(e["best"]) is not (> 0 and <= Longest) || l.Any(z => z.Key == key)) continue;
                    l.Add(new RecordEntry { Key = key, Name = Text(e["name"]) ?? "", Best = Num(e["best"]), Day = Num(e["day"]), Times = Math.Max(1, Num(e["times"])), Order = ++order });
                }
                Sort(l);
                all[kind] = l;
            }
        }

        static string Text(JsonNode n) => n is JsonValue v && v.TryGetValue(out string s) ? s : null;
        static int Num(JsonNode n) => n is JsonValue v ? v.TryGetValue(out int i) ? i : v.TryGetValue(out double d) && Math.Abs(d) < 1e9 ? (int)d : 0 : 0;
    }
}
