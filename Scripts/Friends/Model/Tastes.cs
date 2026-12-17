// What somebody thinks of a gift (engine-free). Every villager and resident has a taste that follows from a seed of
// theirs (a villager's look's, a resident's key), so it is the same in every game: a kind of thing they love, one they
// like and one they do not care for, and one gift in the shops they love most of all. How many friendship points a gift
// is worth goes by that: a gift they do not care for gives nothing (it costs nothing either), something found or caught
// counts half.
using System;
using Hearthwick.Bags;

namespace Hearthwick.Friends.Model
{
    public enum Taste { Disliked, Neutral, Liked, Loved, Favourite }

    public sealed record Tastes(GiftKind Loves, GiftKind Likes, GiftKind Dislikes, string Favourite)
    {
        public static Tastes Of(int seed)
        {
            var r = new Random(unchecked(seed * 7919 + 4021));
            var kinds = new System.Collections.Generic.List<GiftKind>(Gifts.Kinds);
            GiftKind Take() { int i = r.Next(kinds.Count); var k = kinds[i]; kinds.RemoveAt(i); return k; }
            var loves = Take();
            var likes = Take();
            var dislikes = Take();
            return new Tastes(loves, likes, dislikes, Gifts.Of(loves)[r.Next(2)]);
        }

        public Taste Of(BagItem i) => Of(i?.Id, Gifts.KindOf(i));

        public Taste Of(string id, GiftKind? kind)
        {
            if (kind == null) return Taste.Neutral;
            if (id == Favourite) return Taste.Favourite;
            if (kind == Loves) return Taste.Loved;
            if (kind == Likes) return Taste.Liked;
            return kind == Dislikes ? Taste.Disliked : Taste.Neutral;
        }

        /// <summary>A kind, as far as they think of it (the favourite aside).</summary>
        public Taste Of(GiftKind k) => k == Loves ? Taste.Loved : k == Likes ? Taste.Liked : k == Dislikes ? Taste.Disliked : Taste.Neutral;

        /// <summary>What a gift is worth in friendship points: bought in a shop, or found or caught (half).</summary>
        public static int Points(Taste t, bool bought)
        {
            int p = t switch { Taste.Favourite => 80, Taste.Loved => 50, Taste.Liked => 25, Taste.Neutral => 10, _ => 0 };
            return bought ? p : p / 2;
        }
    }
}
