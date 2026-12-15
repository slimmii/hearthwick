// What the things in the bag look like: a stand-in for each (a fresh node, standing on y = 0) and how tall it is, for
// its slot and its page (BagScreen.cs). A new thing (Bag/Model/Bag.cs: BagItems) is one more line here.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Bags
{
    public static class BagArt
    {
        static readonly Dictionary<string, (Func<Node3D> Make, float Height)> all = new()
        {
            [BagItems.SeaCrystal] = (Diving.SeaCrystalMeshes.NewCrystalInHand, 0.46f),
            [BagItems.Apple] = (Trade.TradeMeshes.NewApple, 0.2f),
            [BagItems.Cabbage] = (Trade.TradeMeshes.NewCabbage, 0.38f),
            [BagItems.Pumpkin] = (Trade.TradeMeshes.NewPumpkin, 0.52f),
            [BagItems.Nacre] = (Trade.TradeMeshes.NewNacre, 0.2f),
            [BagItems.Pearl] = (Trade.TradeMeshes.NewPearl, 0.09f),
        };

        /// <summary>How far off its picture is taken, in heights: farther for what is wider than it is high.</summary>
        public static float Away(string id) => id switch { BagItems.Nacre => 4.2f, BagItems.Apple or BagItems.Pumpkin or BagItems.Cabbage => 3.2f, _ => 2.5f };
        public static float Height(string id) => all.TryGetValue(id, out var a) ? a.Height : 0.3f;
        public static Node3D Make(string id) => all.TryGetValue(id, out var a) ? a.Make() : null;
    }
}
