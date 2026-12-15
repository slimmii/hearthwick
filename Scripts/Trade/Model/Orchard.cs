// The little orchard behind the Old Orchard lot (engine-free): where its trees may stand. World/Vegetation.cs plants
// them (those nothing is in the way of); the windfalls (Harvest.cs) lie under them.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Trade.Model
{
    public static class Orchard
    {
        public const int Trees = 14;

        /// <summary>Goes by the places one after the other; `plant` says whether a tree went in and draws what it needs from
        /// the same dice (so the trees are the ones there always were).</summary>
        public static void Each(int seed, Action<P2, Random> plant)
        {
            var rnd = new Random(seed + 77);
            for (int i = 0; i < Trees; i++)
            {
                float x = 50 + (i % 5) * 7f + (float)rnd.NextDouble() * 2f, z = -42 - (i / 5) * 7f + (float)rnd.NextDouble() * 2f;
                plant(new P2(x, z), rnd);
            }
        }

        /// <summary>The trees that stand, as Vegetation planted them (null: it did not, go by the places).</summary>
        public static List<P2> Planted;
    }
}
