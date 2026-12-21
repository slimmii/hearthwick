// How deep a horse wades (engine-free): a river is forded, the lake, the sea and the ponds only up to its chest. The
// rivers are dug 1.25 to 1.45 m deep in their middle (WorldGen: a river's Depth and a hand under its level), deeper than
// a horse goes into the lake, so a horse that kept to its chest everywhere stopped on the bank of every river but the
// shallowest. The ridden horse turns back (Horse), the whistled one plans its way (HorseWay) by the same limit.
// Tests/ModelTest -- --ford checks on 30 seeds that every river is forded all along, and the lake and the sea are not.
using System;
using Hearthwick.World;

namespace Hearthwick.Horses.Model
{
    public static class Wading
    {
        /// <summary>Deeper water than this is not waded outside a river (the lake, the sea, the ponds): up to its chest.</summary>
        public const float Chest = 1.1f;
        /// <summary>How much deeper than a planned way may go a horse wades on all the same before it turns back
        /// (Horse), so a way planned through the water is never stopped halfway.</summary>
        public const float Spare = 0.2f;
        /// <summary>A river is forded however deep it was dug in its middle and this much more, for the odd hollow in its
        /// bed.</summary>
        public const float FordSpare = 0.25f;
        /// <summary>How far past a river's bank its ford reaches (WaterAt counts its water that far).</summary>
        public const float BankReach = 1.5f;

        /// <summary>How deep the water at (x, z) may be for a horse to wade on into it (a way is planned only through
        /// water this deep; the horse itself turns back only Spare deeper). In a river's channel, bank to bank (not its
        /// spring's pond), as deep as the channel was dug and FordSpare more, so a horse crosses every river, but not
        /// where it lies deeper, where the river runs out into the lake or the sea. Elsewhere up to its chest.</summary>
        public static float Limit(float x, float z)
        {
            var p = new P2(x, z);
            float d = WorldLayout.RiverDist(p, out var r, out float along);
            if (r != null && d < r.HalfWidthAt(along) + BankReach && (r.SpringRadius <= 0f || (p - r.Spring).Length > r.SpringRadius + 1f))
                return MathF.Max(Chest, Dug(r) + FordSpare);
            return Chest;
        }

        /// <summary>How deep a river was dug in its middle, under its water (WorldGen.Generate: the channel).</summary>
        public static float Dug(RiverPath r) => r.Depth + 0.15f;
    }
}
