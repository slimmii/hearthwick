// What the player carries in their bag (engine-free): the kinds of things there are (BagItems.All: a new thing is one
// entry, its looks in Bag/BagArt.cs) and the bag itself, how many of each and when and where the first was found. The
// feature that keeps it, its page and the things lying in the world to pick up are Bag/BagFeature.cs, BagScreen.cs and
// Pickup.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Core;

namespace Hearthwick.Bags
{
    /// <summary>A kind of thing one can carry.</summary>
    public sealed class BagItem : IHasId
    {
        public string Id { get; init; }
        /// <summary>English, as About is (Loc.N): translated where it is shown.</summary>
        public string Name { get; init; }
        public string About { get; init; }
        /// <summary>How to use it, for whoever has found out (Bag/BagScreen.cs): a template, {0} the key (UseKey, an input).</summary>
        public string Use { get; init; }
        public string UseKey { get; init; }
        /// <summary>The most of it one carries (1: there is only ever one in a bag).</summary>
        public int Max { get; init; } = 99;
    }

    public static class BagItems
    {
        public const string SeaCrystal = "sea_crystal";
        public static readonly Registry<BagItem> All = new();

        static BagItems()
        {
            All.Add(new BagItem
            {
                Id = SeaCrystal, Name = Loc.N("Crystal of the Sea"), Max = 1,
                About = Loc.N("It is cool to the touch and never quite dry. Hold it to your ear and you hear waves. Hold it under water and it hums, as if it is waiting for something."),
                Use = Loc.N("In the sea, out of your depth: press {0} to become a mermaid, and again to turn back."), UseKey = "mermaid",
            });
        }
    }

    /// <summary>One kind of thing in the bag.</summary>
    public sealed class BagEntry
    {
        public string Id;
        public int Count;
        /// <summary>When and where the first one went in (Place as WorldLayout.RegionAt has it, English).</summary>
        public int Day;
        public string Place;
        /// <summary>Looked at since it went in.</summary>
        public bool Seen;
    }

    public sealed class Bag
    {
        readonly List<BagEntry> entries = new();
        /// <summary>In the order they went in. A kind this version does not know (a save of a newer one) is kept here too:
        /// Known are the ones to show.</summary>
        public IReadOnlyList<BagEntry> Entries => entries;
        public IEnumerable<BagEntry> Known => entries.Where(e => BagItems.All.Has(e.Id));
        /// <summary>Goes up with every change.</summary>
        public int Revision { get; private set; }

        public BagEntry Get(string id) => entries.FirstOrDefault(e => e.Id == id);
        public bool Has(string id) => Get(id) != null;
        public int Count(string id) => Get(id)?.Count ?? 0;

        /// <summary>Puts things in. How many went in: none of a kind there is no more room for, or that does not exist.</summary>
        public int Put(string id, int count = 1, int day = 1, string place = null)
        {
            if (BagItems.All.Get(id) is not BagItem item || count <= 0) return 0;
            var e = Get(item.Id);
            int n = Math.Min(count, item.Max - (e?.Count ?? 0));
            if (n <= 0) return 0;
            if (e == null) entries.Add(new BagEntry { Id = item.Id, Count = n, Day = day, Place = place });
            else { e.Count += n; e.Seen = false; }
            Revision++;
            return n;
        }

        /// <summary>Takes things out. How many came out.</summary>
        public int Take(string id, int count = 1)
        {
            if (Get(id) is not BagEntry e || count <= 0) return 0;
            int n = Math.Min(count, e.Count);
            e.Count -= n;
            if (e.Count <= 0) entries.Remove(e);
            Revision++;
            return n;
        }

        public void MarkSeen(string id)
        {
            if (Get(id) is not BagEntry e || e.Seen) return;
            e.Seen = true;
            Revision++;
        }

        public void Clear() { entries.Clear(); Revision++; }

        public JsonObject ToJson()
        {
            var arr = new JsonArray();
            foreach (var e in entries) arr.Add(new JsonObject { ["id"] = e.Id, ["count"] = e.Count, ["day"] = e.Day, ["place"] = e.Place, ["seen"] = e.Seen });
            return new JsonObject { ["v"] = 1, ["items"] = arr };
        }

        public static Bag FromJson(JsonNode n)
        {
            var b = new Bag();
            if (n?["items"] is not JsonArray arr) return b;
            foreach (var j in arr)
            {
                if ((string)j?["id"] is not { Length: > 0 } id || b.Has(id)) continue;
                int count = (int?)j["count"] ?? 1;
                if (BagItems.All.Get(id) is BagItem item) count = Math.Min(count, item.Max);
                if (count <= 0) continue;
                b.entries.Add(new BagEntry { Id = id, Count = count, Day = (int?)j["day"] ?? 1, Place = (string)j["place"], Seen = (bool?)j["seen"] ?? true });
            }
            return b;
        }
    }
}
