// The bags themselves (engine-free): the one everybody starts with and five bigger ones, each a good deal dearer than the last. The town
// shops sell them (Friends/ShopsFeature.cs), to everybody the next one up from their own. A bigger bag holds more of everything (Holds); how many
// a trader takes at the good price a day stays what the first bag holds (BagItem.Max: Trade/Model/Market.cs), so it saves
// walking and lets one keep things for the right day, and does not make anybody rich. Which one somebody has is in their bag's file, never sent. A
// bag is no thing in the bag: Ware is what the shop's page shows of it. How they look: Bag/BagMeshes.cs.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Bags
{
    public sealed class BagSize
    {
        public string Id => Ware.Id;
        public string Name => Ware.Name;
        public int Cost => Ware.Cost;
        /// <summary>Its place among the sizes: 0 is the first.</summary>
        public int Level { get; init; }
        /// <summary>How much it holds, in halves of what the first one does.</summary>
        public int Halves { get; init; }
        /// <summary>As the shops show it (English, Loc.N; not among BagItems.All: it goes on one's back, not into the bag).</summary>
        public BagItem Ware { get; init; }
        public BagSize Next => BagSizes.All.ElementAtOrDefault(Level + 1);

        /// <summary>How many of a thing fit in. What there is only ever one of (it stays with its finder) stays one.</summary>
        public int Holds(BagItem i) => i == null ? 0 : i.Bound ? i.Max : (i.Max * Halves + 1) / 2;
    }

    public static class BagSizes
    {
        public static readonly IReadOnlyList<BagSize> All = Make();
        public static BagSize First => All[0];
        public static BagSize Biggest => All[^1];
        public static BagSize Get(string id) => All.FirstOrDefault(s => s.Id == id);
        public static BagSize At(int level) => All[Math.Clamp(level, 0, All.Count - 1)];

        static List<BagSize> Make()
        {
            var l = new List<BagSize>();
            void S(string id, string name, int halves, int cost, string about) =>
                l.Add(new BagSize { Level = l.Count, Halves = halves, Ware = new BagItem { Id = id, Name = name, Cost = cost, Max = 1, Bound = true, About = about } });
            S("bag_shoulder", Loc.N("Shoulder bag"), 2, 0, Loc.N("The bag you came with. It has been everywhere you have been."));
            S("bag_knapsack", Loc.N("Canvas knapsack"), 3, 600, Loc.N("Stout canvas with a rope through its neck. The patch was there when it was new, says the shop, and it is lucky."));
            S("bag_rucksack", Loc.N("Leather rucksack"), 4, 2500, Loc.N("Oiled leather, brass buckles and a pocket on every side. It creaks a little until it knows you."));
            S("bag_pack", Loc.N("Wanderer's pack"), 5, 8000, Loc.N("With a blanket on top, a rope on one side and a cup on the other. You could walk to the end of the world with it, though people advise against it."));
            S("bag_frame", Loc.N("Pedlar's frame"), 6, 20000, Loc.N("A whole chest of drawers to wear on your back, with a lantern for the way home. You will hear yourself coming."));
            S("bag_dwarven", Loc.N("Dwarven strongpack"), 8, 50000, Loc.N("Made under Emberhold and bound in steel, with an ember in the clasp. The dwarves say it has never been full. They have certainly tried."));
            return l;
        }
    }
}
