// How the furniture of the world's houses is just now (engine-free): which fires and lamps somebody put out, and what is written on
// the chalkboards. The world's, not a player's: the game that keeps it saves it, and tells the others (HouseholdFeature.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using Hearthwick.Building.Model;

namespace Hearthwick.Household.Model
{
    public sealed class HomeState
    {
        readonly Dictionary<string, HashSet<long>> put = new();
        readonly Dictionary<(string Lot, long Uid), string> texts = new();

        public IEnumerable<(string Lot, long Uid, string Text)> Texts => texts.Select(t => (t.Key.Lot, t.Key.Uid, t.Value));
        /// <summary>The lots with something put out in them.</summary>
        public IEnumerable<string> Lots => put.Keys;

        /// <summary>What is out on a lot. The set never changes: another one stands here once anything did.</summary>
        public IReadOnlySet<long> Out(string lot) => lot != null && put.TryGetValue(lot, out var s) ? s : LotModel.NoneOut;
        public bool IsOut(string lot, long uid) => Out(lot).Contains(uid);
        public string Text(string lot, long uid) => texts.TryGetValue((lot, uid), out var t) ? t : null;

        public bool Set(string lot, long uid, bool isOut)
        {
            if (string.IsNullOrEmpty(lot) || IsOut(lot, uid) == isOut) return false;
            var s = new HashSet<long>(Out(lot));
            if (isOut) s.Add(uid); else s.Remove(uid);
            if (s.Count > 0) put[lot] = s; else put.Remove(lot);
            return true;
        }

        /// <summary>Writes on a board (nothing: wipes it).</summary>
        public bool Write(string lot, long uid, string text)
        {
            text = Clean(text);
            if (string.IsNullOrEmpty(lot) || (Text(lot, uid) ?? "") == text) return false;
            if (text.Length > 0) texts[(lot, uid)] = text; else texts.Remove((lot, uid));
            return true;
        }

        /// <summary>A line as it can stand on a board: one line, not too long, nothing in it that is no letter or sign.</summary>
        public static string Clean(string s)
        {
            var b = new StringBuilder();
            foreach (var r in (s ?? "").EnumerateRunes())
            {
                if (b.Length + r.Utf16SequenceLength > Uses.BoardMax) break;
                if (Rune.IsControl(r) || Rune.GetUnicodeCategory(r) is System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.LineSeparator or System.Globalization.UnicodeCategory.ParagraphSeparator) b.Append(' ');
                else b.Append(r);
            }
            return b.ToString().Trim();
        }

        /// <summary>Forgets what is about furniture that is not there any more (null: the whole lot is gone).</summary>
        public bool Prune(string lot, LotModel m)
        {
            bool Gone(long uid, params UseKind[] kinds) => m == null || Uses.Of(m.PropById(uid)?.Id) is not Use u || Array.IndexOf(kinds, u.Kind) < 0;
            bool any = false;
            foreach (var uid in Out(lot).Where(u => Gone(u, UseKind.Fire, UseKind.Lamp)).ToList()) any |= Set(lot, uid, false);
            foreach (var k in texts.Keys.Where(k => k.Lot == lot && Gone(k.Uid, UseKind.Board)).ToList()) any |= texts.Remove(k);
            return any;
        }

        public void Clear() { put.Clear(); texts.Clear(); }

        public JsonObject ToJson()
        {
            var o = new JsonObject();
            foreach (var (lot, s) in put) o[lot] = new JsonArray(s.OrderBy(u => u).Select(u => (JsonNode)u).ToArray());
            return new JsonObject
            {
                ["v"] = 1, ["out"] = o,
                ["text"] = new JsonArray(texts.Select(t => (JsonNode)new JsonObject { ["lot"] = t.Key.Lot, ["uid"] = t.Key.Uid, ["text"] = t.Value }).ToArray()),
            };
        }

        public void Load(JsonNode n)
        {
            Clear();
            if (n?["out"] is JsonObject o) foreach (var (lot, a) in o) if (a is JsonArray l) foreach (var u in l) Set(lot, (long)u, true);
            if (n?["text"] is JsonArray t) foreach (var x in t) Write((string)x["lot"], (long?)x["uid"] ?? 0, (string)x["text"]);
        }
    }
}
