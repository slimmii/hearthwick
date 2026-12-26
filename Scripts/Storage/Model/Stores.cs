// What lies in the world's chests and on its showpieces (engine-free): for every such piece of furniture (a lot and the
// prop's uid in it) the things in its pockets, each with whose it is. Which props these are and how many pockets they have is
// in PropInfo (Holds: a chest, Shows: to show things off on). StorageFeature.cs keeps one of these for the world: the game that runs the shared
// world (SharedWorld) changes it, the others get each changed store as it is.
// A chest is open to everybody, till somebody buys a lock for it (ChestLock): from then on whoever bought it may lock it, and
// then nobody else gets in, but to take out what is their own.
// Also what the world still owes somebody (Owed): what they had on show when the furniture went, the coins they paid for it. It
// waits here till they are in the game and have room for it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Bags;
using Hearthwick.Building.Model;
using Hearthwick.Core;

namespace Hearthwick.Storage.Model
{
    /// <summary>Things of one kind in one pocket.</summary>
    public sealed class Stored
    {
        public int At;
        public string Id;
        public int Count;
        /// <summary>Whose it is (Bag.Key), what they were called then, and on which day it came here.</summary>
        public string Owner, By;
        public int Day;

        public JsonObject ToJson() => new() { ["at"] = At, ["id"] = Id, ["n"] = Count, ["owner"] = Owner, ["by"] = By, ["day"] = Day };
        public static Stored FromJson(JsonNode o) => new() { At = (int?)o["at"] ?? 0, Id = (string)o["id"], Count = (int?)o["n"] ?? 1, Owner = (string)o["owner"], By = (string)o["by"], Day = (int?)o["day"] ?? 1 };
    }

    /// <summary>The lock on a chest: whose it is, what they paid for it, and whether it is locked.</summary>
    public sealed class ChestLock
    {
        public string Owner, By;
        public int Paid;
        public bool Shut;

        public JsonObject ToJson() => new() { ["owner"] = Owner, ["by"] = By, ["paid"] = Paid, ["shut"] = Shut };
        public static ChestLock FromJson(JsonNode o) => new() { Owner = (string)o["owner"], By = (string)o["by"], Paid = (int?)o["paid"] ?? 0, Shut = (bool?)o["shut"] ?? false };
    }

    public sealed class Stores
    {
        /// <summary>What a lock costs, in coins.</summary>
        public const int LockCost = 150;
        /// <summary>The most of a kind in one pocket of a chest: a chest holds more of it than a bag.</summary>
        public const int PocketMax = 99;
        /// <summary>Coins, among what is owed.</summary>
        public const string Coins = "coins";

        readonly Dictionary<string, List<Stored>> all = new();
        static readonly List<Stored> none = new();
        readonly Dictionary<string, ChestLock> locks = new();

        // ---- which store: a lot's prop, or what is owed to somebody

        public static string Key(string lot, long uid) => $"{lot}|{uid}";
        public static string Owed(string owner) => "owed|" + owner;
        public static bool IsOwed(string key) => key.StartsWith("owed|", StringComparison.Ordinal);
        public static (string Lot, long Uid) Parse(string key)
        {
            int i = key?.LastIndexOf('|') ?? -1;
            return i > 0 && long.TryParse(key[(i + 1)..], out long uid) ? (key[..i], uid) : (null, 0);
        }

        /// <summary>A chest's lock is told and saved under a key of its own.</summary>
        public static string LockKey(string key) => LockMark + key;
        const string LockMark = "lock|";

        public IEnumerable<string> Keys => all.Keys;
        /// <summary>What is in a store, by pocket.</summary>
        public IReadOnlyList<Stored> In(string key) => key != null && all.TryGetValue(key, out var l) ? l : none;
        public Stored At(string key, int at) => In(key).FirstOrDefault(s => s.At == at);
        public bool Empty(string key) => In(key).Count == 0;

        /// <summary>May it leave the bag? (What stays with its finder does not: the Crystal of the Sea, the pickaxe.)</summary>
        public static bool Storable(BagItem i) => i is { Bound: false };

        // ---- locks

        public ChestLock LockOn(string key) => key != null && locks.TryGetValue(key, out var l) ? l : null;
        /// <summary>Is it locked, and not by them?</summary>
        public bool Barred(string key, string who) => LockOn(key) is { Shut: true } l && l.Owner != who;
        /// <summary>Barred, and with nothing of theirs in it either: they have no business opening it.</summary>
        public bool ShutOut(string key, string who) => Barred(key, who) && In(key).All(s => s.Owner != who);

        /// <summary>Why no lock goes on (English, Loc.N), or null.</summary>
        public string FitProblem(string key, PropInfo furniture) =>
            furniture is not { Holds: > 0 } ? Loc.N("Only a chest takes a lock") : LockOn(key) != null ? Loc.N("There is a lock on it already") : null;

        /// <summary>Somebody puts a lock on a chest, for so many coins; it is locked at once. Why not, or null.</summary>
        public string Fit(string key, PropInfo furniture, string owner, string by, int paid)
        {
            if (FitProblem(key, furniture) is string why) return why;
            if (paid < LockCost) return Loc.N("That is not enough for a lock");
            locks[key] = new ChestLock { Owner = owner, By = by, Paid = paid, Shut = true };
            return null;
        }

        public string TurnProblem(string key, string who) => LockOn(key) is not ChestLock l ? Loc.N("There is no lock on it") : l.Owner != who ? Loc.N("That lock is somebody else's") : null;

        /// <summary>Locks a chest or unlocks it: only whose lock it is.</summary>
        public string Turn(string key, string who, bool shut)
        {
            if (TurnProblem(key, who) is string why) return why;
            locks[key].Shut = shut;
            return null;
        }

        /// <summary>The locks of a lot whose chest is not there (any more).</summary>
        public List<string> LostLocks(string lot, LotModel m) =>
            locks.Keys.Where(k => Parse(k) is var (l, uid) && l == lot && PropInfos.Get(m?.PropById(uid)?.Id) is not { Holds: > 0 }).ToList();

        /// <summary>A chest with a lock is gone: whoever bought it gets their coins back. Whose stores changed.</summary>
        public List<string> DropLock(string key, int day = 1)
        {
            if (!locks.Remove(key, out var l)) return new();
            Owe(l.Owner, Coins, l.Paid, day);
            return new() { LockKey(key), Owed(l.Owner) };
        }

        // ---- putting in and taking out

        /// <summary>Why a thing cannot go into a store (English, Loc.N), or null: it can, and `at` is the pocket (asked: -1 any).</summary>
        public string Problem(string key, PropInfo furniture, string id, string owner, ref int at)
        {
            if (furniture == null || furniture.Holds + furniture.Shows <= 0) return Loc.N("Nothing can be kept there");
            if (BagItems.All.Get(id) is not BagItem item) return Loc.N("Nobody knows what that is");
            if (!Storable(item)) return Loc.N("That stays with whoever found it");
            if (Barred(key, owner)) return Loc.N("It is locked");
            var here = In(key);
            int want = at;
            if (furniture.Shows > 0)
            {
                if (want >= furniture.Shows) return Loc.N("Nothing can be kept there");
                if (want >= 0) return here.Any(s => s.At == want) ? Loc.N("Something is on show there already") : null;
                for (int i = 0; i < furniture.Shows; i++) if (here.All(s => s.At != i)) { at = i; return null; }
                return Loc.N("There is no free place on it");
            }
            // (to more of the same, of the same owner's, first)
            if (here.FirstOrDefault(s => s.Id == id && s.Owner == owner && s.Count < PocketMax) is Stored had) { at = had.At; return null; }
            for (int i = 0; i < furniture.Holds; i++) if (here.All(s => s.At != i)) { at = i; return null; }
            return Loc.N("The chest is full");
        }

        /// <summary>Puts things in. How many went in (one at a time on a showpiece); why not, when none.</summary>
        public int Put(string key, PropInfo furniture, int at, string id, int count, string owner, string by, int day, out string why)
        {
            why = null;
            int left = count;
            while (left > 0)
            {
                int spot = at;
                var no = Problem(key, furniture, id, owner, ref spot);
                if (no != null) { if (left == count) why = no; break; }
                if (!all.TryGetValue(key, out var l)) all[key] = l = new List<Stored>();
                int room = furniture.Shows > 0 ? 1 : PocketMax;
                var s = l.FirstOrDefault(x => x.At == spot);
                int n = Math.Min(left, room - (s?.Count ?? 0));
                if (s == null) { l.Add(new Stored { At = spot, Id = id, Count = n, Owner = owner, By = by, Day = day }); l.Sort((a, b) => a.At.CompareTo(b.At)); }
                else s.Count += n;
                left -= n;
                if (furniture.Shows > 0) break;
            }
            return count - left;
        }

        /// <summary>Why somebody may not take what is in a pocket (English, Loc.N), or null: they may. A chest is everybody's, unless it
        /// is locked: then what is one's own still comes out. What is on show is taken off only by whoever put it there.</summary>
        public string TakeProblem(string key, PropInfo furniture, int at, string who)
        {
            if (At(key, at) is not Stored s) return Loc.N("It is not there any more");
            if (IsOwed(key)) return key == Owed(who) ? null : Loc.N("That is somebody else's");
            if (s.Owner != who && Barred(key, who)) return Loc.N("It is locked");
            return furniture?.Shows > 0 && s.Owner != who ? Loc.N("That is somebody else's") : null;
        }

        /// <summary>Takes things out of a pocket: how many.</summary>
        public int Take(string key, int at, int count)
        {
            if (At(key, at) is not Stored s || count <= 0) return 0;
            int n = Math.Min(count, s.Count);
            s.Count -= n;
            if (s.Count > 0) return n;
            all[key].Remove(s);
            if (all[key].Count == 0) all.Remove(key);
            return n;
        }

        // ---- what is owed

        /// <summary>Somebody gets things (or coins) back, whenever they can take them.</summary>
        public void Owe(string owner, string id, int count, int day = 1)
        {
            if (string.IsNullOrEmpty(owner) || count <= 0) return;
            if (!all.TryGetValue(Owed(owner), out var l)) all[Owed(owner)] = l = new List<Stored>();
            if (l.FirstOrDefault(s => s.Id == id) is Stored had) had.Count += count;
            else l.Add(new Stored { At = l.Count == 0 ? 0 : l.Max(s => s.At) + 1, Id = id, Count = count, Owner = owner, Day = day });
        }

        /// <summary>The furniture is gone: what was in it goes back to whoever put it there. Whose stores changed.</summary>
        public List<string> Spill(string key)
        {
            var touched = new List<string>();
            if (IsOwed(key) || !all.Remove(key, out var l)) return touched;
            touched.Add(key);
            foreach (var s in l)
            {
                Owe(s.Owner, s.Id, s.Count, s.Day);
                if (!string.IsNullOrEmpty(s.Owner) && !touched.Contains(Owed(s.Owner))) touched.Add(Owed(s.Owner));
            }
            return touched;
        }

        /// <summary>The stores of a lot whose furniture is not there (any more).</summary>
        public List<string> Lost(string lot, LotModel m) =>
            all.Keys.Where(k => !IsOwed(k) && Parse(k) is var (l, uid) && l == lot && (m?.PropById(uid) is not Prop p || !Keeps(p.Id))).ToList();

        public static bool Keeps(string prop) => PropInfos.Get(prop) is { } i && i.Holds + i.Shows > 0;

        // ---- buying furniture

        /// <summary>The furniture with a price that is on a lot now and was not before.</summary>
        public static List<Prop> Bought(IEnumerable<(long Uid, string Id)> before, LotModel now)
        {
            var had = before.ToHashSet();
            return now.Props.Where(p => PropInfos.Get(p.Id) is { Cost: > 0 } && !had.Contains((p.Uid, p.Id))).ToList();
        }

        // ---- text and back

        /// <summary>One store as it is (empty when there is nothing in it).</summary>
        public JsonNode Pack(string key) => key.StartsWith(LockMark, StringComparison.Ordinal) ? LockOn(key[LockMark.Length..])?.ToJson()
            : new JsonArray(In(key).Select(s => (JsonNode)s.ToJson()).ToArray());

        public void Unpack(string key, JsonNode n)
        {
            if (key.StartsWith(LockMark, StringComparison.Ordinal))
            {
                key = key[LockMark.Length..];
                if (n is JsonObject lo && ChestLock.FromJson(lo) is { Owner.Length: > 0 } on) locks[key] = on; else locks.Remove(key);
                return;
            }
            var l = new List<Stored>();
            foreach (var o in n as JsonArray ?? new JsonArray())
            {
                if (o is not JsonObject || Stored.FromJson(o) is not { Id.Length: > 0, Count: > 0 } s || s.At < 0 || l.Any(x => x.At == s.At)) continue;
                l.Add(s);
            }
            l.Sort((a, b) => a.At.CompareTo(b.At));
            if (l.Count == 0) all.Remove(key); else all[key] = l;
        }

        public JsonObject ToJson()
        {
            var o = new JsonObject();
            foreach (var k in all.Keys) o[k] = Pack(k);
            foreach (var k in locks.Keys) o[LockKey(k)] = Pack(LockKey(k));
            return o;
        }

        public void Load(JsonNode n)
        {
            Clear();
            if (n is JsonObject o) foreach (var (k, v) in o) Unpack(k, v);
        }

        public void Clear() { all.Clear(); locks.Clear(); }
    }
}
