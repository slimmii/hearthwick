// What one cooks (engine-free): the six herbs the town shops sell, what of the bag goes into a pan, and the dishes that come of
// it. The herb says what a dish does (Boost), what it is cooked with how well: a pan takes one herb and one to three things to
// eat, of three sorts (from the garden, sweet, caught); each of them makes a helping, and the more sorts are in it the stronger
// it is (one, two or three stars). Six herbs with each of the seven ways the sorts go together are the 42 dishes, all of them
// made here as things for the bag (Bag/Model/Bag.cs): a new herb is one entry in Herbs (its looks in Cooking/CookingMeshes.cs,
// its Dutch name in Core/Lang/nl.Cooking.cs), a new thing to cook with one line in FoodOf.
// A bottle of water from a spring (BagItem.Water: Springs/) may go in as well: it makes no helping, but whatever the dish is it does a
// star more, star-touched water two (so five at most). Each dish is there three times for it: as it is, with spring water, with starlight (Waters).
// What a dish does to whoever ate it, and for how long, is Meals (Meals.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.Core;

namespace Hearthwick.Cooking.Model
{
    /// <summary>What a dish makes one better at.</summary>
    public enum Boost { Walk, Swim, Fish, Breath, Climb, Arms }

    /// <summary>What a thing is to a cook. A dish is of one, two or all three.</summary>
    [Flags]
    public enum Food { None = 0, Garden = 1, Sweet = 2, Catch = 4, All = 7 }

    public sealed class Herb : IHasId
    {
        public string Id { get; init; }
        /// <summary>English (Loc.N), as About is.</summary>
        public string Name { get; init; }
        public string About { get; init; }
        public int Cost { get; init; }
        public Boost Boost { get; init; }
        /// <summary>Its leaves' and its flowers' colours (the sprig on a dish, the chip on the screen).</summary>
        public string Leaf { get; init; }
        public string Flower { get; init; }
    }

    /// <summary>A way of cooking: which sorts of food go into it.</summary>
    public sealed class Dish : IHasId
    {
        public string Id { get; init; }
        public Food Of { get; init; }
        /// <summary>English, a template: {0} is the herb.</summary>
        public string Name { get; init; }
        public string About { get; init; }
        /// <summary>How strong it is by itself (1..3); with water in it: Recipes.StarsOf.</summary>
        public int Stars => Recipes.Sorts(Of);
    }

    public static class Recipes
    {
        public const string HaresMint = "hares_mint", Otterwort = "otterwort", HeronsDill = "herons_dill", SealsSage = "seals_sage", GoatsThyme = "goats_thyme", BearsGarlic = "bears_garlic";
        public static readonly Registry<Herb> Herbs = new();
        public static readonly Registry<Dish> Dishes = new();
        /// <summary>How many things to eat a pan holds, and how many helpings of a dish and herbs of a kind a bag does.</summary>
        public const int MostIn = 3, MealMax = 6, HerbMax = 12;
        const string Prefix = "meal_";
        static readonly Dictionary<string, (Herb Herb, Dish Dish, string Water)> meals = new();
        /// <summary>What water there is to cook with (null: none), how a dish's id ends for it, and what the dish is called then (English,
        /// Loc.N, a template: {0} is the dish).</summary>
        static readonly (string Water, string Ending, string Name)[] Waters =
        {
            (null, "", "{0}"), (BagItems.SpringWater, "_spring", Loc.N("{0} with spring water")), (BagItems.StarWater, "_starlight", Loc.N("{0} with starlight")),
        };
        /// <summary>The bottles of water that go in a pan, the plainer first.</summary>
        public static IEnumerable<string> AllWater => Waters.Skip(1).Select(w => w.Water);
        /// <summary>The most stars a dish can have.</summary>
        public const int MostStars = 5;

        static Recipes()
        {
            void H(string id, string name, int cost, Boost boost, string leaf, string flower, string about) =>
                Herbs.Add(new Herb { Id = id, Name = name, Cost = cost, Boost = boost, Leaf = leaf, Flower = flower, About = about });
            H(HaresMint, Loc.N("Hare's mint"), 18, Boost.Walk, "#58b877", "#c9a2ec",
                Loc.N("It grows where hares sit, or hares sit where it grows. Nobody has ever caught one to ask. Cook with it and your feet want to be off."));
            H(Otterwort, Loc.N("Otterwort"), 22, Boost.Swim, "#2f8f83", "#4a8df0",
                Loc.N("Blue bells that ring under water, if you are an otter. Cook with it and the water gets out of your way."));
            H(HeronsDill, Loc.N("Heron's dill"), 22, Boost.Fish, "#8cc152", "#ffd23f",
                Loc.N("Old fishermen chew on it and stand very still. Cook with it and the fish take you for a friend."));
            H(SealsSage, Loc.N("Seal's sage"), 26, Boost.Breath, "#9fb8a6", "#7a5fd0",
                Loc.N("Grey, woolly and calm. Cook with it and one breath goes a long way down."));
            H(GoatsThyme, Loc.N("Goat's thyme"), 24, Boost.Climb, "#5f8f4a", "#f07fae",
                Loc.N("Picked on ledges by people who had eaten some first. Cook with it and a cliff is a staircase with bad manners."));
            H(BearsGarlic, Loc.N("Bear's garlic"), 26, Boost.Arms, "#3f8f45", "#fdfaf0",
                Loc.N("You smell it before you see it, and so does everybody else. Cook with it and your arms do twice the work."));

            void D(string id, Food of, string name, string about) => Dishes.Add(new Dish { Id = id, Of = of, Name = name, About = about });
            D("soup", Food.Garden, Loc.N("{0} soup"), Loc.N("Everything the garden had, cut up small. It steams, and it smells of the fire."));
            D("compote", Food.Sweet, Loc.N("{0} compote"), Loc.N("Fruit cooked until it gives up, in a dish on a foot. Sticky fingers are part of it."));
            D("grilled", Food.Catch, Loc.N("{0} grilled fish"), Loc.N("Crisp skin, a slice of lemon and nothing else, because it needs nothing else."));
            D("roast", Food.Garden | Food.Sweet, Loc.N("{0} roast"), Loc.N("Garden things and sweet things, baked together till the edges go brown. The brown edges are what people fight over."));
            D("stew", Food.Garden | Food.Catch, Loc.N("{0} stew"), Loc.N("Thick enough to stand a spoon in. Somebody in it still has a tail."));
            D("glazed", Food.Sweet | Food.Catch, Loc.N("{0} glazed fish"), Loc.N("Fish under a sauce of fruit. It sounds odd, and then the plate is empty."));
            D("feast", Food.All, Loc.N("{0} feast"), Loc.N("A pumpkin with stew in it, a fish, and something sweet for after. You need a board to carry it."));
            foreach (var h in Herbs.All) foreach (var d in Dishes.All) foreach (var w in Waters) meals[MealId(h.Id, d.Id, w.Water)] = (h, d, w.Water);
        }

        // ---------------------------------------------------------------- what goes in

        static readonly Dictionary<string, Food> foods = new()
        {
            [BagItems.Cabbage] = Food.Garden, [BagItems.Pumpkin] = Food.Garden, [BagItems.Beans] = Food.Garden, [BagItems.Mushroom] = Food.Garden,
            [BagItems.Apple] = Food.Sweet, [BagItems.Blackberry] = Food.Sweet, [BagItems.Winterberry] = Food.Sweet, [BagItems.Honey] = Food.Sweet,
            [BagItems.Cockle] = Food.Catch,
        };

        /// <summary>What a thing in the bag is to a cook (None: it does not go in a pan). Nobody cooks a goldfish.</summary>
        public static Food FoodOf(BagItem i) => i == null ? Food.None : foods.TryGetValue(i.Id, out var f) ? f : i.Fish != null && i.Fish.Id != "goldfish" ? Food.Catch : Food.None;
        public static Food FoodOf(string id) => FoodOf(BagItems.All.Get(id));

        /// <summary>The sorts of food, as a page heads them (English, Loc.N).</summary>
        public static string Called(Food f) => f switch
        {
            Food.Garden => Loc.N("From the garden"), Food.Sweet => Loc.N("Sweet"), Food.Catch => Loc.N("Caught"), _ => "",
        };

        public static int Sorts(Food f) => (f.HasFlag(Food.Garden) ? 1 : 0) + (f.HasFlag(Food.Sweet) ? 1 : 0) + (f.HasFlag(Food.Catch) ? 1 : 0);

        // ---------------------------------------------------------------- what comes out

        /// <summary>water: the bottle that went in as well (null: none).</summary>
        public static string MealId(string herb, string dish, string water = null) => Prefix + herb + "_" + dish + Waters.First(w => w.Water == water).Ending;

        /// <summary>The herb and the dish a thing in the bag is, or null twice: it is no meal.</summary>
        public static (Herb Herb, Dish Dish) Of(string id) => id != null && meals.TryGetValue(id, out var m) ? (m.Herb, m.Dish) : (null, null);
        /// <summary>The bottle of water that went into a meal, or null: none did.</summary>
        public static string WaterOf(string id) => id != null && meals.TryGetValue(id, out var m) ? m.Water : null;
        /// <summary>How strong a meal is (1..5): a star for each sort of food in it, and what the water adds. 0: it is no meal.</summary>
        public static int StarsOf(string id) => Of(id).Dish is Dish d ? Math.Min(MostStars, d.Stars + Adds(WaterOf(id))) : 0;
        /// <summary>How many stars a bottle of water adds to a dish (0: it is no water).</summary>
        public static int Adds(string water) => BagItems.All.Get(water ?? "")?.Water ?? 0;
        public static bool IsMeal(string id) => Of(id).Herb != null;

        /// <summary>water: a bottle of spring water to go in with it, or null. What a pan with this in it becomes: the meal's id and how many helpings; or null and why not (English, Loc.N).</summary>
        public static (string Meal, int Count, string Why) Cook(string herb, IReadOnlyList<string> with, string water = null)
        {
            if (!Herbs.Has(herb ?? "")) return (null, 0, Loc.N("A pan wants a herb"));
            if (with == null || with.Count == 0) return (null, 0, Loc.N("Put something to eat in with it"));
            if (with.Count > MostIn) return (null, 0, Loc.N("The pan is full"));
            var of = Food.None;
            foreach (var id in with)
            {
                var f = FoodOf(id);
                if (f == Food.None) return (null, 0, Loc.N("That does not go in a pan"));
                of |= f;
            }
            if (water != null && Adds(water) == 0) return (null, 0, Loc.N("That does not go in a pan"));
            return (MealId(herb, Dishes.All.First(d => d.Of == of).Id, water), with.Count, null);
        }

        /// <summary>The herbs and the dishes, as things for the bag.</summary>
        public static IEnumerable<BagItem> Items()
        {
            foreach (var h in Herbs.All)
                yield return new BagItem
                {
                    Id = h.Id, Name = h.Name, About = h.About, Max = HerbMax, Cost = h.Cost,
                    Use = Loc.N("Cook with it at a fire that burns ({0}): one herb, and up to three things to eat."), UseKey = Action,
                };
            foreach (var h in Herbs.All)
                foreach (var d in Dishes.All)
                    foreach (var w in Waters)
                        yield return new BagItem { Id = MealId(h.Id, d.Id, w.Water), Name = string.Format(w.Name, string.Format(d.Name, h.Name)), About = d.About, Max = MealMax };
        }
        /// <summary>The key one cooks with (an input of GameInput).</summary>
        public const string Action = "cook";

        /// <summary>The herbs a town's shop has (by its index): half of them, the next town the other half.</summary>
        public static string[] WaresFor(int town) => Herbs.All.Where((_, i) => (i + town) % 2 == 0).Select(h => h.Id).ToArray();
    }
}
