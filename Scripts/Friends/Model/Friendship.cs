// A player's friendships (engine-free): with whom, how many points (a hundred to a heart, five hearts at most), when
// they were last given something (one gift each per trade day), what one has found out about their taste, and how many
// of the presents they give at each new heart (Gifts.Present) they have given. Like the bag it is the player's own:
// Friends/FriendsFeature.cs keeps it in a file next to the save, nothing of it is sent.
//
// A friend is known by who they are, not by their face or name: a villager by the world's seed and their place among
// the villagers, a resident by the world's seed, their lot and their uid. So somebody who swapped bodies with a player
// (Player/BecomeFeature.cs) is the same friend in the other body.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Bags;

namespace Hearthwick.Friends.Model
{
    public sealed class Friend
    {
        public string Id;
        /// <summary>What they were called when last seen (for the lists: the world's own name goes first).</summary>
        public string Name;
        public int Points;
        /// <summary>The trade day of the last gift (Trade/Model/Market.Day), and how many gifts in all.</summary>
        public int GiftDay = int.MinValue, Gifts;
        /// <summary>How many presents they have given (one per heart).</summary>
        public int Presents;
        /// <summary>The kinds of things one knows what they think of, and whether one has found their favourite.</summary>
        public readonly HashSet<GiftKind> Known = new();
        public bool KnowsFavourite;

        public int Hearts => Math.Min(Friendship.MaxHearts, Points / Friendship.PerHeart);
        /// <summary>Points on the way to the next heart (0 with all five).</summary>
        public int Toward => Hearts >= Friendship.MaxHearts ? 0 : Points - Hearts * Friendship.PerHeart;
        /// <summary>The next present they owe (their heart is further than their presents), or 0.</summary>
        public int Owed => Presents < Hearts ? Presents + 1 : 0;
    }

    /// <summary>What a gift did.</summary>
    public readonly record struct GiftResult(Taste Taste, int Points, int HeartsBefore, int HeartsAfter, bool Bought);

    public sealed class Friendship
    {
        public const int PerHeart = 100, MaxHearts = 5, Max = PerHeart * MaxHearts;
        readonly Dictionary<string, Friend> all = new();
        public int Revision { get; private set; }
        public IEnumerable<Friend> All => all.Values;

        /// <summary>A friend's key: the world's seed and who they are there ("v12" a villager, "r&lt;lot&gt;:&lt;uid&gt;" a resident).</summary>
        public static string Key(int seed, string who) => FormattableString.Invariant($"{seed}/{who}");

        public Friend Get(string key) => key != null && all.TryGetValue(key, out var f) ? f : null;
        public int Hearts(string key) => Get(key)?.Hearts ?? 0;
        public bool GaveToday(string key, int tradeDay) => Get(key)?.GiftDay == tradeDay;

        Friend Make(string key, string name)
        {
            if (!all.TryGetValue(key, out var f)) all[key] = f = new Friend { Id = key, Name = name };
            else if (name != null) f.Name = name;
            return f;
        }

        /// <summary>Gives somebody a thing (the bag's part is the caller's): how they take it and what it was worth. Null:
        /// they had something today already, or it is no gift.</summary>
        public GiftResult? Give(string key, string name, Tastes tastes, BagItem item, int tradeDay)
        {
            var kind = Gifts.KindOf(item);
            if (kind == null || GaveToday(key, tradeDay)) return null;
            var f = Make(key, name);
            var taste = tastes.Of(item);
            bool bought = Gifts.Bought(item);
            int before = f.Hearts, add = Math.Min(Tastes.Points(taste, bought), Max - f.Points);
            f.Points += add;
            f.GiftDay = tradeDay;
            f.Gifts++;
            f.Known.Add(kind.Value);
            if (taste == Taste.Favourite) f.KnowsFavourite = true;
            Revision++;
            return new GiftResult(taste, add, before, f.Hearts, bought);
        }

        /// <summary>They gave the present they owed for a heart (Friend.Owed); giving one of the gifts they love or like
        /// tells one what they think of that kind.</summary>
        public void Gave(string key, GiftKind? tells = null)
        {
            if (Get(key) is not Friend f || f.Owed == 0) return;
            f.Presents++;
            if (tells is GiftKind k) f.Known.Add(k);
            Revision++;
        }

        /// <summary>Somebody one knows had a letter from the player (Household/): so many points, and the hearts before and after.</summary>
        public (int Points, int HeartsBefore, int HeartsAfter) Write(string key, int points)
        {
            if (Get(key) is not Friend f) return default;
            int before = f.Hearts, add = Math.Clamp(points, 0, Max - f.Points);
            f.Points += add;
            Revision++;
            return (add, before, f.Hearts);
        }

        /// <summary>Sets somebody's points (tests and MCP: friend_note).</summary>
        public Friend Set(string key, string name, int points)
        {
            var f = Make(key, name);
            f.Points = Math.Clamp(points, 0, Max);
            f.Presents = Math.Min(f.Presents, f.Hearts);
            Revision++;
            return f;
        }

        /// <summary>Forgets a day's gift (tests: give again).</summary>
        public void Forget(string key) { if (Get(key) is Friend f) { f.GiftDay = int.MinValue; Revision++; } }

        public void Clear() { all.Clear(); Revision++; }

        public JsonObject ToJson()
        {
            var arr = new JsonArray();
            foreach (var f in all.Values)
            {
                var o = new JsonObject { ["id"] = f.Id, ["name"] = f.Name, ["points"] = f.Points, ["gifts"] = f.Gifts, ["presents"] = f.Presents };
                if (f.GiftDay != int.MinValue) o["gift_day"] = f.GiftDay;
                if (f.Known.Count > 0) o["known"] = new JsonArray(f.Known.OrderBy(k => k).Select(k => (JsonNode)k.ToString().ToLowerInvariant()).ToArray());
                if (f.KnowsFavourite) o["favourite"] = true;
                arr.Add(o);
            }
            return new JsonObject { ["v"] = 1, ["friends"] = arr };
        }

        public static Friendship FromJson(JsonNode n)
        {
            var b = new Friendship();
            if (n?["friends"] is not JsonArray arr) return b;
            foreach (var j in arr)
            {
                if ((string)j?["id"] is not { Length: > 0 } id || b.all.ContainsKey(id)) continue;
                var f = new Friend
                {
                    Id = id, Name = (string)j["name"], Points = Math.Clamp((int?)j["points"] ?? 0, 0, Max), Gifts = Math.Max(0, (int?)j["gifts"] ?? 0),
                    GiftDay = (int?)j["gift_day"] ?? int.MinValue, KnowsFavourite = (bool?)j["favourite"] ?? false,
                };
                f.Presents = Math.Clamp((int?)j["presents"] ?? 0, 0, f.Hearts);
                if (j["known"] is JsonArray known)
                    foreach (var k in known)
                        if (Enum.TryParse<GiftKind>((string)k, true, out var g)) f.Known.Add(g);
                b.all[id] = f;
            }
            return b;
        }
    }
}
