// What everybody shot at the range (engine-free): for every round the most coins somebody ever hit in it, how often they shot it and how
// often they won. The game that keeps the living world has the book (ArcheryFeature.cs) and saves it with the world; the others have a copy.
// People go by their bag's key, as in the record keeper's (Records/Model/RecordBook.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Archery.Model
{
    public sealed class ArcheryEntry
    {
        public string Key, Name = "";
        public int Best, Day, Times, Won;
        /// <summary>Of two with as much the one who had it first comes first.</summary>
        public int Order;
    }

    /// <summary>What came of handing in a round.</summary>
    /// <param name="Place">The place one's best has in the book now.</param>
    /// <param name="Better">More than they ever hit.</param>
    /// <param name="Record">The most anybody ever hit, and nobody had it before.</param>
    public sealed record ArcheryResult(int Place, bool Better, bool Record);

    public sealed class ArcheryBook
    {
        public const int Most = 200;
        readonly Dictionary<string, List<ArcheryEntry>> all = new();
        int order;

        public IReadOnlyList<ArcheryEntry> Of(string kind) => all.TryGetValue(kind, out var l) ? l : Array.Empty<ArcheryEntry>();
        public ArcheryEntry Of(string kind, string key) { foreach (var e in Of(kind)) if (e.Key == key) return e; return null; }
        /// <summary>May somebody shoot this round (have they won the one before it)?</summary>
        public bool Open(ArcheryKind k, string key) => k.After == null || Of(k.After, key) is { Won: > 0 };

        public ArcheryResult Enter(string kind, string key, string name, int coins, bool won, int day)
        {
            if (!all.TryGetValue(kind, out var l)) all[kind] = l = new();
            coins = Math.Clamp(coins, 0, Target.Most);
            int most = l.Count > 0 ? l[0].Best : 0;
            var e = Of(kind, key);
            if (e == null) l.Add(e = new ArcheryEntry { Key = key, Best = -1 });
            e.Name = name ?? "";
            e.Times++;
            if (won) e.Won++;
            bool better = coins > e.Best;
            if (better) { e.Best = coins; e.Day = day; e.Order = ++order; }
            Sort(l);
            return new ArcheryResult(l.IndexOf(e) + 1, better, better && coins > most);
        }

        static void Sort(List<ArcheryEntry> l)
        {
            l.Sort((a, b) => a.Best != b.Best ? b.Best.CompareTo(a.Best) : a.Order.CompareTo(b.Order));
            if (l.Count > Most) l.RemoveRange(Most, l.Count - Most);
        }

        public JsonObject ToJson()
        {
            var o = new JsonObject { ["v"] = 1 };
            foreach (var (kind, l) in all)
                o[kind] = new JsonArray(l.Select(e => (JsonNode)new JsonObject { ["key"] = e.Key, ["name"] = e.Name, ["best"] = e.Best, ["day"] = e.Day, ["times"] = e.Times, ["won"] = e.Won }).ToArray());
            return o;
        }

        /// <summary>The book of a save or a message, in place of what was in it. What is broken in it is left out; a round this version does
        /// not know stays.</summary>
        public void Read(JsonNode n)
        {
            all.Clear(); order = 0;
            if (n is not JsonObject o) return;
            foreach (var (kind, x) in o)
            {
                if (x is not JsonArray a) continue;
                var l = new List<ArcheryEntry>();
                foreach (var y in a)
                {
                    if (y is not JsonObject e || e["key"] is not JsonValue kv || !kv.TryGetValue(out string key) || string.IsNullOrEmpty(key) || l.Any(z => z.Key == key)) continue;
                    int best = Num(e["best"]);
                    if (best is < 0 or > Target.Most) continue;
                    l.Add(new ArcheryEntry { Key = key, Name = e["name"] is JsonValue nv && nv.TryGetValue(out string s) ? s : "", Best = best, Day = Num(e["day"]), Times = Math.Max(1, Num(e["times"])), Won = Math.Max(0, Num(e["won"])), Order = ++order });
                }
                Sort(l);
                all[kind] = l;
            }
        }

        static int Num(JsonNode n) => n is JsonValue v ? v.TryGetValue(out int i) ? i : v.TryGetValue(out double d) && Math.Abs(d) < 1e9 ? (int)d : -1 : 0;
    }
}
