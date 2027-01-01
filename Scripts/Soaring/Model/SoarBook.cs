// How far everybody flew (engine-free): for every flight the farthest somebody ever came, how often they flew it and how often they came down
// beyond Falka. The game that keeps the living world has the book (SoaringFeature.cs) and saves it with the world; the others have a copy.
// People go by their bag's key, as in the archers' book (Archery/Model/ArcheryBook.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Soaring.Model
{
    public sealed class SoarEntry
    {
        public string Key, Name = "";
        /// <summary>Metres.</summary>
        public int Best;
        public int Day, Times, Won;
        /// <summary>Of two who came as far the one who did it first comes first.</summary>
        public int Order;
    }

    /// <summary>What came of handing in a flight.</summary>
    /// <param name="Place">The place one's best has in the book now.</param>
    /// <param name="Better">Farther than they ever came.</param>
    /// <param name="Record">Farther than anybody ever came.</param>
    public sealed record SoarResult(int Place, bool Better, bool Record);

    public sealed class SoarBook
    {
        public const int Most = 200;
        readonly Dictionary<string, List<SoarEntry>> all = new();
        int order;

        public IReadOnlyList<SoarEntry> Of(string kind) => all.TryGetValue(kind, out var l) ? l : Array.Empty<SoarEntry>();
        public SoarEntry Of(string kind, string key) { foreach (var e in Of(kind)) if (e.Key == key) return e; return null; }
        /// <summary>May somebody fly this one (have they won the one before it)?</summary>
        public bool Open(SoarKind k, string key) => k.After == null || Of(k.After, key) is { Won: > 0 };

        public SoarResult Enter(string kind, string key, string name, int metres, bool won, int day)
        {
            if (!all.TryGetValue(kind, out var l)) all[kind] = l = new();
            metres = Math.Clamp(metres, 0, SoarKinds.MostMetres);
            int most = l.Count > 0 ? l[0].Best : 0;
            var e = Of(kind, key);
            if (e == null) l.Add(e = new SoarEntry { Key = key, Best = -1 });
            e.Name = name ?? "";
            e.Times++;
            if (won) e.Won++;
            bool better = metres > e.Best;
            if (better) { e.Best = metres; e.Day = day; e.Order = ++order; }
            Sort(l);
            return new SoarResult(l.IndexOf(e) + 1, better, better && metres > most);
        }

        static void Sort(List<SoarEntry> l)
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

        /// <summary>The book of a save or a message, in place of what was in it. What is broken in it is left out; a flight this version does
        /// not know stays.</summary>
        public void Read(JsonNode n)
        {
            all.Clear(); order = 0;
            if (n is not JsonObject o) return;
            foreach (var (kind, x) in o)
            {
                if (x is not JsonArray a) continue;
                var l = new List<SoarEntry>();
                foreach (var y in a)
                {
                    if (y is not JsonObject e || e["key"] is not JsonValue kv || !kv.TryGetValue(out string key) || string.IsNullOrEmpty(key) || l.Any(z => z.Key == key)) continue;
                    int best = Num(e["best"]);
                    if (best is < 0 or > SoarKinds.MostMetres) continue;
                    l.Add(new SoarEntry { Key = key, Name = e["name"] is JsonValue nv && nv.TryGetValue(out string s) ? s : "", Best = best, Day = Num(e["day"]), Times = Math.Max(1, Num(e["times"])), Won = Math.Max(0, Num(e["won"])), Order = ++order });
                }
                Sort(l);
                all[kind] = l;
            }
        }

        static int Num(JsonNode n) => n is JsonValue v ? v.TryGetValue(out int i) ? i : v.TryGetValue(out double d) && Math.Abs(d) < 1e9 ? (int)d : -1 : 0;
    }
}
