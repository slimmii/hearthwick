// Where the woods are (engine-free): a noise says so. Vegetation.cs plants the trees by it, Terrain.cs paints the forest
// floor, and what grows in the woods to be picked is looked for there (Trade/Model/Harvest.Wild.cs).
using System;

namespace Hearthwick.World
{
    public static class Woods
    {
        /// <summary>How much lower the noise has to be for a wood in the far north than in the valley: the woods are thicker
        /// there (the terrain paints its forest floor by the same number).</summary>
        public const float North = 0.1f;

        /// <summary>0..1: how thick the wood is at (x, z).</summary>
        public static float At(float x, float z)
        {
            float n = Noise.Fbm(x / 170f, z / 170f, 404, 4) * 0.5f + 0.5f;
            var p = new P2(x, z);
            float clear = 1f;
            foreach (var t in WorldLayout.Towns)
                clear = MathF.Min(clear, Noise.Smooth(t.Authored ? 70f : t.Radius * 0.6f, t.Authored ? 140f : t.Radius + 50f, (p - t.Center).Length));
            // the sea air: fewer trees right behind the beaches
            clear *= Noise.Smooth(30f, 110f, WorldLayout.CoastDist(x, z));
            // (the woods of the north are thicker)
            float at = 0.5f - WorldLayout.North(x, z) * North;
            return Noise.Smooth(at, at + 0.18f, n) * clear;
        }
    }
}
