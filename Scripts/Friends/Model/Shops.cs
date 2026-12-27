// The town shops (engine-free): a market stall in every town where one buys gifts (Gifts.cs) with the coins the traders
// paid. From the seed and the generated ground, so in the same place in every game of a world: laid out after the
// traders' wagons (Trade/Model/TraderSpots.cs) and the same way, on the plaza's rim with the counter to the middle, off the
// streets, the villagers' walking lines and the plaza's dressing; in Hearthwick along the King's Road before Miller's Row.
// Each sells one of every kind of gift's two and three of the six herbs one cooks with (Cooking/Model/Recipes.cs), the ones the next
// town does not (Gifts.WaresFor, Recipes.WaresFor), so it is worth going to
// another town for somebody's favourite. All of them sell the bigger bags (Bag/Model/BagSizes.cs). Who keeps it has a name nobody else has (Keepers).
//
// The stall stands in a wagon's room (TraderSpot's frame: x along its counter, the counter toward -z), the shopkeeper
// behind the counter. The world plan keeps off its Footprints, the player's plots off its Clear circle.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Trade.Model;
using Hearthwick.World;

namespace Hearthwick.Friends.Model
{
    public sealed class ShopSpot
    {
        /// <summary>Where the shopkeeper stands (behind the counter) and where one stands to buy, in the stall's frame.</summary>
        public static readonly P2 Keeper = new(0.15f, 0.22f), Customer = new(0f, -1.95f);
        /// <summary>Nothing of the player's within this of the middle.</summary>
        public const float Clear = TraderSpot.Clear;

        public Town Town;
        /// <summary>Its place in WorldLayout.Towns.</summary>
        public int Index;
        public P2 At;
        public float Ground, Yaw, Room;
        /// <summary>Who keeps it (a name, the same in every language) and what it sells (gifts' ids).</summary>
        public string Name;
        public string[] Wares;

        public string Id => "shop_" + Town.Id;
        public P2 ToWorld(P2 p) => TraderSpot.Place(At, Yaw, p);

        /// <summary>Circles over it and the room in front of it.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            yield return (ToWorld(new P2(-0.75f, 0f)), 1.15f);
            yield return (ToWorld(new P2(0.75f, 0f)), 1.15f);
            yield return (ToWorld(new P2(1.9f, 0f)), 0.7f);
            yield return (ToWorld(new P2(-1.78f, -0.35f)), 0.42f);
            yield return (ToWorld(new P2(0f, -1.9f)), 1.3f);
        }
    }

    public static class Shops
    {
        /// <summary>Who keeps the shops, by town (nobody else in the world is called so: villagers, traders, dogs, horses).</summary>
        public static readonly string[] Keepers =
        {
            "Mabel", "Ambrose", "Ottilie", "Florian", "Greta", "Leopold", "Isolde", "Percival", "Rosalind", "Aldous", "Beatrix", "Cornelius",
            "Dorothea", "Evander", "Philippa", "Lucius", "Henrietta", "Bartholomew", "Winifred", "Ignatius",
        };

        static List<ShopSpot> cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The shops of the world being played (looked for once per world).</summary>
        public static List<ShopSpot> Get(Heightfield hf)
        {
            if (cached != null && cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static List<ShopSpot> Find(Heightfield hf)
        {
            var list = new List<ShopSpot>();
            var taken = TraderSpots.Get(hf).SelectMany(w => w.Footprints()).ToList();
            for (int i = 0; i < WorldLayout.Towns.Count; i++)
            {
                var t = WorldLayout.Towns[i];
                var s = t.Authored ? TraderSpots.Along(hf, "miller", taken) : TraderSpots.Plaza(hf, t, taken);
                if (s == null) continue;
                var shop = new ShopSpot
                {
                    Town = t, Index = i, At = s.At, Yaw = s.Yaw, Ground = s.Ground, Room = s.Room, Name = Keepers[i % Keepers.Length], Wares = [.. Gifts.WaresFor(i), .. Cooking.Model.Recipes.WaresFor(i)],
                };
                list.Add(shop);
                taken.AddRange(shop.Footprints());
            }
            return list;
        }
    }
}
