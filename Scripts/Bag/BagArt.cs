// What the things in the bag look like: a stand-in for each (a fresh node, standing on y = 0), how tall it is and how far
// off its picture is taken, for its slot and its page (BagScreen.cs). A new thing (Bag/Model/Bag.cs: BagItems) is one more
// line here; the bags themselves are BagMeshes.cs's; a fish is its own mesh (Fishing/FishMeshes.cs), side on, and herbs and dishes are Cooking/CookingMeshes.cs's.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Cooking;
using Hearthwick.Cooking.Model;
using Hearthwick.Fishing;
using Hearthwick.Friends;
using G = Hearthwick.Friends.Model.Gifts;
using T = Hearthwick.Trade.TradeMeshes;

namespace Hearthwick.Bags
{
    public static class BagArt
    {
        /// <summary>Away: in heights, farther for what is wider than it is high.</summary>
        static readonly Dictionary<string, (Func<Node3D> Make, float Height, float Away)> all = new()
        {
            [BagItems.SeaCrystal] = (Diving.SeaCrystalMeshes.NewCrystalInHand, 0.46f, 2.5f),
            [BagItems.Apple] = (T.NewApple, 0.2f, 3.2f),
            [BagItems.Cabbage] = (T.NewCabbage, 0.38f, 3.2f),
            [BagItems.Pumpkin] = (T.NewPumpkin, 0.52f, 3.2f),
            [BagItems.Beans] = (T.NewBeans, 0.25f, 3f),
            [BagItems.Honey] = (T.NewHoney, 0.38f, 2.5f),
            [BagItems.Lavender] = (T.NewLavender, 0.36f, 2.5f),
            [BagItems.Blackberry] = (T.NewBlackberries, 0.17f, 4f),
            [BagItems.Mushroom] = (T.NewMushrooms, 0.25f, 3.4f),
            [BagItems.Nacre] = (T.NewNacre, 0.2f, 4.2f),
            [BagItems.Pearl] = (T.NewPearl, 0.09f, 2.5f),
            [BagItems.BlackPearl] = (T.NewBlackPearl, 0.17f, 2.5f),
            [BagItems.Cockle] = (T.NewCockle, 0.17f, 3.2f),
            [BagItems.Winterberry] = (T.NewWinterberries, 0.34f, 2.5f),
            [BagItems.GlowCrystal] = (T.NewGlowCrystal, 0.35f, 2.6f),
            [BagItems.Edelweiss] = (T.NewEdelweiss, 0.31f, 2.6f),
            [BagItems.GlassBottle] = (() => Springs.SpringMeshes.New(BagItems.GlassBottle), Springs.SpringMeshes.Tall, 2.6f), [BagItems.SpringWater] = (() => Springs.SpringMeshes.New(BagItems.SpringWater), Springs.SpringMeshes.Corked, 2.5f),
            [BagItems.StarWater] = (() => Springs.SpringMeshes.New(BagItems.StarWater), Springs.SpringMeshes.Corked, 2.5f),
            [BagItems.Pickaxe] = (() => Mined(b => Dwarves.HoldMeshes.Pickaxe(b, 0.6f)), 0.57f, 2.1f),
            [BagItems.Bow] = (() => Of(bow ??= Made(Archery.ArcheryMeshes.Standing)), 1.06f, 1.9f), [BagItems.Arrow] = (() => Of(arrows ??= Made(Archery.ArcheryMeshes.Bundle)), 0.54f, 2.1f),
            [BagItems.RoseQuartz] = (() => Gem(BagItems.RoseQuartz), 0.3f, 2.8f), [BagItems.Amethyst] = (() => Gem(BagItems.Amethyst), 0.32f, 2.8f), [BagItems.Garnet] = (() => Gem(BagItems.Garnet), 0.24f, 3f),
            [BagItems.Topaz] = (() => Gem(BagItems.Topaz), 0.32f, 2.8f), [BagItems.Emerald] = (() => Gem(BagItems.Emerald), 0.32f, 2.8f), [BagItems.Sapphire] = (() => Gem(BagItems.Sapphire), 0.32f, 2.8f),
            [BagItems.Ruby] = (() => Gem(BagItems.Ruby), 0.3f, 2.8f), [BagItems.Diamond] = (() => Gem(BagItems.Diamond), 0.3f, 2.8f), [BagItems.EmberOpal] = (() => Gem(BagItems.EmberOpal), 0.3f, 3f),
            [G.PlumJam] = (() => GiftMeshes.New(G.PlumJam), 0.19f, 2.6f),
            [G.HoneyCake] = (() => GiftMeshes.New(G.HoneyCake), 0.13f, 4.2f),
            [G.SilkRibbon] = (() => GiftMeshes.New(G.SilkRibbon), 0.14f, 3.4f),
            [G.SilverRing] = (() => GiftMeshes.New(G.SilverRing), 0.15f, 2.6f),
            [G.Candle] = (() => GiftMeshes.New(G.Candle), 0.21f, 2.6f),
            [G.Scarf] = (() => GiftMeshes.New(G.Scarf), 0.1f, 4.2f),
            [G.BirdWhistle] = (() => GiftMeshes.New(G.BirdWhistle), 0.15f, 2.8f),
            [G.Compass] = (() => GiftMeshes.New(G.Compass), 0.13f, 3.2f),
            [G.MeatPie] = (() => GiftMeshes.New(G.MeatPie), 0.12f, 4f),
            [G.Cheese] = (() => GiftMeshes.New(G.Cheese), 0.09f, 5f),
            [G.Book] = (() => GiftMeshes.New(G.Book), 0.09f, 4.8f),
            [G.ShipBottle] = (() => GiftMeshes.New(G.ShipBottle), 0.11f, 4.6f),
        };

        // what the dwarves' mine is worked with, and what comes out of it (Dwarves/HoldMeshes.Mine.cs), each mesh made once
        static readonly Dictionary<string, Mesh> gems = new();
        static Node3D Gem(string id) => Of(gems.TryGetValue(id, out var m) ? m : gems[id] = Made(b => Dwarves.HoldMeshes.Loose(b, id)));
        static Mesh pick, bow, arrows;
        static Node3D Mined(Action<Art.MeshBuilder> shape) => Of(pick ??= Made(shape));
        static Mesh Made(Action<Art.MeshBuilder> shape) { _ = Dwarves.HoldMeshes.GemMat; var b = new Art.MeshBuilder(); shape(b); return b.ToMesh(); }
        static Node3D Of(Mesh m) { var n = new Node3D(); n.AddChild(new MeshInstance3D { Mesh = m }); return n; }

        const float FishLen = 0.5f, FishTall = 0.22f;

        public static float Away(string id) => BagSizes.Get(id) != null ? BagMeshes.Size(id).Away : Cooked(id) ? CookingMeshes.Size(id).Away : all.TryGetValue(id, out var a) ? a.Away : BagItems.All.Get(id)?.Fish != null ? 1.08f / FishTall : 2.5f;
        public static float Height(string id) => BagSizes.Get(id) != null ? BagMeshes.Size(id).Height : Cooked(id) ? CookingMeshes.Size(id).Height : all.TryGetValue(id, out var a) ? a.Height : BagItems.All.Get(id)?.Fish != null ? FishTall : 0.3f;
        static bool Cooked(string id) => Recipes.IsMeal(id) || Recipes.Herbs.Has(id ?? "");
        public static Node3D Make(string id) => BagSizes.Get(id) != null ? BagMeshes.New(id) : Cooked(id) ? CookingMeshes.New(id) : all.TryGetValue(id, out var a) ? a.Make() : BagItems.All.Get(id)?.Fish is FishSpecies f ? Fish(f) : null;

        static Node3D Fish(FishSpecies s)
        {
            var n = new Node3D { Name = "Fish" };
            n.AddChild(new MeshInstance3D { Mesh = FishMeshes.Fish(s), Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f).Scaled(Vector3.One * FishLen), Vector3.Up * FishTall * 0.5f) });
            return n;
        }
    }
}
