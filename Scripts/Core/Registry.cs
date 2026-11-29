// An ordered id -> definition table: the extension point for content (hair styles, outfits, props, house templates...).
// Register more entries from anywhere at start-up (a feature's static constructor or Init) and every menu built from the
// registry shows them.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Core
{
    public interface IHasId { string Id { get; } string Name { get; } }

    public sealed class Registry<T> where T : class, IHasId
    {
        readonly List<T> list = new();
        readonly Dictionary<string, T> byId = new(StringComparer.OrdinalIgnoreCase);
        string[] ids;

        public T Add(T def)
        {
            if (byId.TryGetValue(def.Id, out var old)) list[list.IndexOf(old)] = def;
            else list.Add(def);
            byId[def.Id] = def;
            ids = null;
            return def;
        }

        public T Get(string id) => id != null && byId.TryGetValue(id, out var d) ? d : null;
        public T GetOrFirst(string id) => Get(id) ?? list.FirstOrDefault();
        public bool Has(string id) => id != null && byId.ContainsKey(id);
        public IReadOnlyList<T> All => list;
        public string[] Ids => ids ??= list.Select(d => d.Id).ToArray();
        public int Count => list.Count;

        /// <summary>The id after (or before, step -1) the given one, wrapping around.</summary>
        public string Next(string id, int step = 1)
        {
            if (list.Count == 0) return id;
            int i = list.FindIndex(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
            i = i < 0 ? 0 : ((i + step) % list.Count + list.Count) % list.Count;
            return list[i].Id;
        }
    }
}
