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
        };

        public static float Height(string id) => all.TryGetValue(id, out var a) ? a.Height : 0.3f;
        public static Node3D Make(string id) => all.TryGetValue(id, out var a) ? a.Make() : null;
    }
}
