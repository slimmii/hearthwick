// Cooking (Scripts/Cooking/Model): what comes of a herb and what goes in with it, what a dish does and for how long, that it is kept
// in the bag's file, and that every dish has a Dutch name.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick;
using Hearthwick.Bags;
using Hearthwick.Cooking.Model;
using Hearthwick.Friends.Model;
using Hearthwick.PlayerTrade.Model;

static partial class Program
{
    static void CookingChecks()
    {
        // the herbs: one for every boost, all sold, three in a town and the other three in the next
        var boosts = Enum.GetValues<Boost>();
        Check(Recipes.Herbs.Count == 6 && boosts.All(b => Recipes.Herbs.All.Count(h => h.Boost == b) == 1), "a herb for every boost");
        Check(Recipes.Herbs.All.All(h => BagItems.All.Get(h.Id) is { Cost: > 0, Price: 0 } i && i.Cost == h.Cost && Gifts.KindOf(i) == null && Recipes.FoodOf(i) == Food.None), "herbs cost coins, nobody buys them back, they are no gift and no food");
        Check(Enumerable.Range(0, 6).All(t => Recipes.WaresFor(t).Length == 3 && Recipes.WaresFor(t).Concat(Recipes.WaresFor(t + 1)).Distinct().Count() == 6), "two towns side by side have all six herbs");

        // the dishes: every way the sorts go together is one of them, 42 with the herbs, all things of the bag
        Check(Recipes.Dishes.Count == 7 && Enumerable.Range(1, 7).All(f => Recipes.Dishes.All.Count(d => (int)d.Of == f) == 1), "a dish for every mix of sorts");
        var meals = BagItems.All.All.Where(i => Recipes.IsMeal(i.Id)).ToList();
        Check(meals.Count == 42 && meals.Select(m => m.Name).Distinct().Count() == 42 && meals.All(m => m.Price == 0 && m.Cost == 0 && m.Max == Recipes.MealMax && !m.Name.Contains('{') && m.Id.Length <= 40), "42 dishes, each with a name of its own");
        Check(meals.All(m => TradeOffer.Tradeable(m) && !Gifts.Giftable(m)), "a dish can be traded with players, it is no gift");
        foreach (var f in new[] { Food.Garden, Food.Sweet, Food.Catch }) Check(BagItems.All.All.Any(i => Recipes.FoodOf(i) == f), $"there is food of the sort {f}");
        Check(BagItems.All.All.Where(i => i.Fish != null).All(i => (Recipes.FoodOf(i) == Food.Catch) == (i.Fish.Id != "goldfish")), "every fish can be cooked but the goldfish");

        // what comes of it
        (string, int) Made(string h, params string[] w) { var (m, n, _) = Recipes.Cook(h, w); return (m, n); }
        string trout = BagItems.FishId("trout");
        Check(Made(Recipes.HaresMint, BagItems.Pumpkin) == ("meal_hares_mint_soup", 1) && Made(Recipes.HaresMint, BagItems.Pumpkin, BagItems.Beans, BagItems.Pumpkin) == ("meal_hares_mint_soup", 3), "the garden alone is soup, a helping a thing");
        Check(Made(Recipes.HeronsDill, trout, BagItems.Apple) == ("meal_herons_dill_glazed", 2) && Made(Recipes.HeronsDill, BagItems.Apple, trout, BagItems.Cabbage) == ("meal_herons_dill_feast", 3), "all three sorts are a feast, in any order");
        Check(Recipes.Of("meal_herons_dill_feast").Dish.Stars == 3 && Recipes.Of("meal_otterwort_stew").Dish.Stars == 2 && Recipes.Of("meal_otterwort_soup").Dish.Stars == 1, "a star for every sort");
        Check(Made("", BagItems.Apple).Item1 == null && Made(null, BagItems.Apple).Item1 == null && Made(Recipes.HaresMint).Item1 == null && Made(Recipes.HaresMint, BagItems.Pearl).Item1 == null
              && Made(BagItems.Apple, BagItems.Apple).Item1 == null && Made(Recipes.HaresMint, "a", "b", "c", "d").Item1 == null, "no herb, nothing with it, a pearl or too much of it: no dish");
        Check(Recipes.Of("meal_nonsense").Herb == null && Recipes.Of(null).Herb == null && !Recipes.IsMeal(BagItems.Apple), "what is no dish is none");

        // more stars are more of it, and nothing out of hand
        Check(boosts.All(b => Meals.Gain(b, 0) == 0f && Meals.Gain(b, 1) > 0.05f && Meals.Gain(b, 2) > Meals.Gain(b, 1) && Meals.Gain(b, 3) > Meals.Gain(b, 2)), "more stars do more");
        Check(Meals.Gain(Boost.Climb, 3) < 0.9f && Meals.Gain(Boost.Walk, 3) <= 0.35f && Meals.Gain(Boost.Fish, 3) < 0.9f, "a climb still takes breath, a fish still takes time");

        // eating
        var m = new Meals();
        Check(m.Eat(Boost.Walk, 1, false) && m.Get(Boost.Walk).Left == Meals.Lasts && m.Gain(Boost.Walk) == Meals.Gain(Boost.Walk, 1) && m.Gain(Boost.Swim) == 0f, "a helping does its one thing");
        Check(m.Eat(Boost.Swim, 2, true) && m.Get(Boost.Swim).Left == Meals.Lasts * Meals.Warm && m.All.Count == 2, "by a fire it lasts longer, and two kinds go together");
        m.Step(Meals.Lasts / 2);
        Check(m.Eat(Boost.Walk, 1, false) && Math.Abs(m.Get(Boost.Walk).Left - Meals.Lasts * 1.5) < 1e-6, "the same again adds to it");
        Check(m.Eat(Boost.Walk, 3, false) && m.Stars(Boost.Walk) == 3 && m.Get(Boost.Walk).Left < Meals.Lasts * 1.51 + 1, "what is left of a weak one counts for less in a strong one");
        double was = m.Get(Boost.Walk).Left;
        Check(m.Eat(Boost.Walk, 1, false) && m.Stars(Boost.Walk) == 3 && m.Get(Boost.Walk).Left <= was + Meals.Lasts / 3 + 1e-6, "a soup on a feast adds a third of its time");
        for (int i = 0; i < 20; i++) m.Eat(Boost.Walk, 3, true);
        Check(m.Get(Boost.Walk).Left <= Meals.Most && !m.CanEat(Boost.Walk, 3) && !m.Eat(Boost.Walk, 3, true) && m.CanEat(Boost.Fish, 1), "there is an end to how much one can eat of a kind");
        Check(m.Step(1).IsEmpty() && m.Step(Meals.Most) is { Count: 2 } over && over.Contains(Boost.Walk) && m.All.Count == 0 && m.Gain(Boost.Walk) == 0f, "it wears off, and says so");

        // the bag keeps it
        var bag = new Bag();
        bag.Put(Recipes.BearsGarlic, 40); bag.Put("meal_seals_sage_feast", 2);
        Check(bag.Count(Recipes.BearsGarlic) == Recipes.HerbMax && bag.Count("meal_seals_sage_feast") == 2, "herbs and dishes go in a bag, so many of each");
        bag.Meals.Eat(Boost.Breath, 3, true); bag.Meals.Step(100); bag.Meals.Cooked.Add("meal_seals_sage_feast");
        var back = Bag.FromJson(JsonNode.Parse(bag.ToJson().ToJsonString()));
        Check(back.Meals.Stars(Boost.Breath) == 3 && Math.Abs(back.Meals.Get(Boost.Breath).Left - (Meals.Lasts * Meals.Warm - 100)) < 0.2 && back.Meals.Cooked.Contains("meal_seals_sage_feast") && back.Count("meal_seals_sage_feast") == 2, "the bag's file has what one ate and ever cooked");
        Check(Bag.FromJson(JsonNode.Parse("{\"coins\":5}")).Meals.All.Count == 0 && !Meals.FromJson(JsonNode.Parse("[1,2]")).Any
              && Meals.FromJson(JsonNode.Parse("{\"at_work\":[{\"boost\":\"flight\",\"stars\":9,\"left\":50},{\"boost\":\"walk\",\"stars\":9,\"left\":1e9},{\"boost\":\"walk\",\"stars\":1,\"left\":5}]}")) is { All.Count: 1 } odd
              && odd.Stars(Boost.Walk) == 3 && odd.Get(Boost.Walk).Left == Meals.Most, "an old bag has none, and nonsense in the file does no harm");
        back.Clear();
        Check(!back.Meals.Any, "a new game's bag has eaten nothing");

        // every one of them in Dutch
        string lang = Loc.Lang;
        Loc.Set("nl");
        var english = Recipes.Items().SelectMany(i => new[] { i.Name, i.About }).Where(t => Loc.T(t) == t).ToList();
        Loc.Set(lang);
        Check(english.Count == 0, "every herb and dish has its Dutch name and words" + (english.Count > 0 ? ": " + string.Join(", ", english.Take(5)) : ""));
    }

    static bool IsEmpty(this List<Boost> l) => l == null || l.Count == 0;
}
