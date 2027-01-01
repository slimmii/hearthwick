// What the player carries in their bag (engine-free): the kinds of things there are (BagItems.All: a new thing is one
// entry, its looks in Bag/BagArt.cs; the gifts the shops sell are Friends/Model/Gifts.cs's) and the bag itself, how many of each and when and where the first was found, and the
// purse: the coins, and what was sold today to whom. How much fits in goes by which bag it is (BagSizes.cs). The
// feature that keeps it, its page and the things lying in the world to pick up are Bag/BagFeature.cs, BagScreen.cs and
// Pickup.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Core;
using Hearthwick.Fishing;

namespace Hearthwick.Bags
{
    /// <summary>A kind of thing one can carry.</summary>
    public sealed class BagItem : IHasId
    {
        public string Id { get; init; }
        /// <summary>English, as About is (Loc.N): translated where it is shown.</summary>
        public string Name { get; init; }
        public string About { get; init; }
        /// <summary>How to use it, for whoever has found out (Bag/BagScreen.cs): a template, {0} the key (UseKey, an input).</summary>
        public string Use { get; init; }
        public string UseKey { get; init; }
        /// <summary>The most of it that fits in the bag one starts with (a bigger one holds more: Bag.Holds), and how many of it a trader
        /// takes at the good price a day (1 and Bound: there is only ever one in a bag).</summary>
        public int Max { get; init; } = 99;
        /// <summary>What a trader pays for one, in coins (Trade/Model/Market.cs: double where it is wanted, half where it
        /// comes from). 0: it is not for sale.</summary>
        public int Price { get; init; }
        /// <summary>What a town's shop asks for one, in coins (Friends/Model/Gifts.cs: a gift; Cooking/Model/Recipes.cs: a herb; a glass bottle). 0: no shop sells it.</summary>
        public int Cost { get; init; }
        /// <summary>The part of the world it comes from (None: one finds it all over).</summary>
        public Area From { get; init; }
        /// <summary>Where to look for it, after "look" (Loc.N): the journal's hint while one has not found it yet.</summary>
        public string Where { get; init; }
        /// <summary>The kind of fish it is (Fishing/Model/FishSpecies.cs), or null: it is none. A fish is caught, anything else
        /// with a price is found (Trade/Model/Harvest.cs).</summary>
        public FishSpecies Fish { get; init; }
        /// <summary>It stays with whoever found it: no trading it to another player (PlayerTrade/Model/TradeOffer.cs).</summary>
        public bool Bound { get; init; }
        /// <summary>It comes out of the rock of Emberhold's mine (Dwarves/Model/MinePlan.cs): a gem.</summary>
        public bool Mined { get; init; }
        /// <summary>A bottle of water from a spring (Springs/SpringsFeature.cs): how many stars it adds to a dish (Cooking/Model/Recipes.cs). 0: it is none.</summary>
        public int Water { get; init; }
    }

    /// <summary>The parts of the world things come from and traders stand in.</summary>
    public enum Area { None, Farm, Woods, Sea, Snow, Mountains }

    public static class BagItems
    {
        public const string SeaCrystal = "sea_crystal", Apple = "apple", Cabbage = "cabbage", Pumpkin = "pumpkin", Nacre = "mother_of_pearl", Pearl = "pearl";
        public const string Beans = "beans", Honey = "honey", Lavender = "lavender", Blackberry = "blackberry", Mushroom = "mushroom", Cockle = "cockle";
        public const string BlackPearl = "black_pearl", Winterberry = "winterberry", GlowCrystal = "glow_crystal", Edelweiss = "edelweiss";
        public const string Pickaxe = "pickaxe", RoseQuartz = "rose_quartz", Amethyst = "amethyst", Garnet = "garnet", Topaz = "topaz", Emerald = "emerald", Sapphire = "sapphire", Ruby = "ruby", Diamond = "diamond", EmberOpal = "ember_opal";
        public const string GlassBottle = "glass_bottle", SpringWater = "spring_water", StarWater = "star_water";
        public const string Bow = "bow", Arrow = "arrow";
        /// <summary>The thing a caught fish is in the bag, and how many of a kind fit in.</summary>
        public static string FishId(string species) => "fish_" + species;
        public const int FishMax = 6;
        public static readonly Registry<BagItem> All = new();

        static BagItems()
        {
            All.Add(new BagItem
            {
                Id = SeaCrystal, Name = Loc.N("Crystal of the Sea"), Max = 1, Bound = true,
                About = Loc.N("It is cool to the touch and never quite dry. Hold it to your ear and you hear waves. Hold it under water and it hums, as if it is waiting for something."),
                Use = Loc.N("In the sea, out of your depth: press {0} to become a mermaid, and again to turn back."), UseKey = "mermaid",
            });
            // what one finds to sell (Trade/Model/Harvest.cs: where it lies)
            All.Add(new BagItem
            {
                Id = Apple, Name = Loc.N("Apple"), Max = 12, Price = 4, From = Area.Farm,
                Where = Loc.N("under the trees of the old orchard"),
                About = Loc.N("A windfall from the old orchard, with one small bruise. Nothing grows on the trees up north, so they go quickly there."),
            });
            All.Add(new BagItem
            {
                Id = Cabbage, Name = Loc.N("Red cabbage"), Max = 12, Price = 6, From = Area.Farm,
                Where = Loc.N("in the fields, among the green cabbages"),
                About = Loc.N("Firm, heavier than it looks, and plainly purple, whatever people call it. In the snow they make soup of it, and then more soup."),
            });
            All.Add(new BagItem
            {
                Id = Pumpkin, Name = Loc.N("Pumpkin"), Max = 6, Price = 12, From = Area.Farm,
                Where = Loc.N("in the pumpkin fields"),
                About = Loc.N("You need both arms for it. It keeps all winter, which is just what you want where it is always winter."),
            });
            All.Add(new BagItem
            {
                Id = Nacre, Name = Loc.N("Mother-of-pearl"), Max = 12, Price = 8, From = Area.Sea,
                Where = Loc.N("in the oysters off the beaches"),
                About = Loc.N("The inside of an oyster's shell. Tilt it and the colours swim about. Inland they make buttons and inlay of it."),
            });
            All.Add(new BagItem
            {
                Id = Pearl, Name = Loc.N("Pearl"), Max = 6, Price = 40, From = Area.Sea,
                Where = Loc.N("in an oyster, with some luck"),
                About = Loc.N("Round, white and quite pleased with itself. An oyster worked on it for years. A jeweller would give a good deal for it."),
            });
            All.Add(new BagItem
            {
                Id = Beans, Name = Loc.N("Speckled beans"), Max = 12, Price = 4, From = Area.Farm,
                Where = Loc.N("in the bean fields"),
                About = Loc.N("Pink pods with cream freckles, and beans to match inside. They dry well, travel well and make a good thick stew."),
            });
            All.Add(new BagItem
            {
                Id = Honey, Name = Loc.N("Honey"), Max = 6, Price = 16, From = Area.Farm,
                Where = Loc.N("next to the beehives"),
                About = Loc.N("A crock from the beekeeper, run over at the rim, with a piece of the comb in it. Where there are no flowers there is no honey either."),
            });
            All.Add(new BagItem
            {
                Id = Lavender, Name = Loc.N("Lavender"), Max = 12, Price = 6, From = Area.Farm,
                Where = Loc.N("in the lavender fields"),
                About = Loc.N("Cut in full bloom and tied with a ribbon. It keeps the moths out and helps people sleep. Not at the same time."),
            });
            All.Add(new BagItem
            {
                Id = Blackberry, Name = Loc.N("Blackberries"), Max = 12, Price = 4, From = Area.Woods,
                Where = Loc.N("on the bushes in the woods"),
                About = Loc.N("Ripe, and warm from the sun. The bush did not give them up without a scratch. An apothecary makes syrup of them."),
            });
            All.Add(new BagItem
            {
                Id = Mushroom, Name = Loc.N("Chanterelles"), Max = 12, Price = 6, From = Area.Woods,
                Where = Loc.N("on the forest floor"),
                About = Loc.N("Golden trumpets that smell a little of apricots. These are the good ones. The red ones with the dots are not."),
            });
            All.Add(new BagItem
            {
                Id = Cockle, Name = Loc.N("Cockles"), Max = 12, Price = 4, From = Area.Sea,
                Where = Loc.N("on the beach, by the water"),
                About = Loc.N("Ribbed and banded, and shut tight. They hide in the wet sand where the waves stop. In an inn they go into the pot with butter."),
            });
            All.Add(new BagItem
            {
                Id = BlackPearl, Name = Loc.N("Black pearl"), Max = 2, Price = 110, From = Area.Sea,
                Where = Loc.N("in the deep, where a diver gets nowhere"),
                About = Loc.N("Dark as deep water, with green and purple somewhere inside. The great clams keep them, and they only open for a mermaid."),
            });
            All.Add(new BagItem
            {
                Id = Winterberry, Name = Loc.N("Winterberries"), Max = 12, Price = 8, From = Area.Snow,
                Where = Loc.N("on bare bushes in the snow"),
                About = Loc.N("Red as a nose in January. They grow on bare twigs in the snow and make the best hot punch there is."),
            });
            All.Add(new BagItem
            {
                Id = GlowCrystal, Name = Loc.N("Glow crystal"), Max = 6, Price = 40, From = Area.Mountains,
                Where = Loc.N("in the caves"),
                About = Loc.N("It is warm to hold, and it shines without a flame. Somebody who keeps a light for ships would like to have a few."),
            });
            All.Add(new BagItem
            {
                Id = Edelweiss, Name = Loc.N("Edelweiss"), Max = 4, Price = 50, From = Area.Mountains,
                Where = Loc.N("on summits and high ledges"),
                About = Loc.N("A small woolly star from high up, where the goats live. You have to climb for it, which is the point of giving it to someone."),
            });
            // what the dwarves' mine is worked with and what comes out of it (Dwarves/MineFeature.cs)
            All.Add(new BagItem
            {
                Id = Pickaxe, Name = Loc.N("Pickaxe"), Max = 1, Bound = true,
                About = Loc.N("Ash wood, good steel and a rune for luck, made to your measure by Tinna, the toolsmith of Emberhold. It is a loan for life, she says."),
                Use = Loc.N("In the mine under Emberhold: hold {0} or the left mouse button to break the block before you."), UseKey = "interact",
            });
            void Gem(string id, string name, int max, int price, string where, string about) => All.Add(new BagItem { Id = id, Name = name, Max = max, Price = price, From = Area.Mountains, Mined = true, Where = where, About = about });
            Gem(RoseQuartz, Loc.N("Rose quartz"), 12, 8, Loc.N("in the mine under Emberhold, high up in the grey stone"), Loc.N("Pink as a cold cheek. The dwarves throw it out with the rubble, and people in town put it on the windowsill."));
            Gem(Amethyst, Loc.N("Amethyst"), 12, 12, Loc.N("in the mine under Emberhold, high up in the grey stone"), Loc.N("A dull grey lump, until you see what it has been hiding inside. Apothecaries swear it keeps a head clear."));
            Gem(Garnet, Loc.N("Garnet"), 10, 18, Loc.N("in the slate of the mine under Emberhold"), Loc.N("Dark as old wine and round as a berry. Hold it up to a lamp and it wakes up."));
            Gem(Topaz, Loc.N("Topaz"), 8, 25, Loc.N("in the slate of the mine under Emberhold"), Loc.N("The colour of a late afternoon. Handy to have a long way underground."));
            Gem(Emerald, Loc.N("Emerald"), 6, 36, Loc.N("in the granite of the mine under Emberhold"), Loc.N("Green as a wet meadow, which is odd for something that never saw one."));
            Gem(Sapphire, Loc.N("Sapphire"), 6, 36, Loc.N("in the granite of the mine under Emberhold"), Loc.N("Blue all the way down. It takes a hard rock to keep one, and patience to get it out."));
            Gem(Ruby, Loc.N("Ruby"), 5, 48, Loc.N("deep in the mine under Emberhold"), Loc.N("It glows like a coal, and it is quite cold. Old miners still blow on it first."));
            Gem(Diamond, Loc.N("Diamond"), 2, 90, Loc.N("deep in the mine under Emberhold, with some luck"), Loc.N("Nothing scratches it, and it scratches everything. Keep it away from the pearls."));
            Gem(EmberOpal, Loc.N("Ember opal"), 1, 130, Loc.N("at the very bottom of the mine under Emberhold"), Loc.N("A brown stone with a fire burning in it. The dwarves say the mountain dreams, and that this is what it dreams of."));
            // what one shoots with at the archery range (Archery/ArcheryFeature.cs: Robyn sells both)
            All.Add(new BagItem
            {
                Id = Bow, Name = Loc.N("Longbow"), Max = 1, Bound = true,
                About = Loc.N("Yew, waxed string, and a grip of green leather. Robyn fitted it to your arm and made you promise to point it at straw, and at nothing else."),
                Use = Loc.N("At the range in the woods: Robyn starts a round ({0})."), UseKey = "interact",
            });
            All.Add(new BagItem
            {
                Id = Arrow, Name = Loc.N("Arrow"), Max = 36,
                About = Loc.N("Ash, a steel tip, and three goose feathers. What hits the straw you get back. What goes into the bushes belongs to the bushes."),
                Use = Loc.N("At the range in the woods: Robyn starts a round ({0})."), UseKey = "interact",
            });
            // a bottle, and what one fills it with where the rivers rise (Springs/SpringsFeature.cs). Every shop sells the bottle; a trader
            // takes an empty one back for less than it cost
            All.Add(new BagItem
            {
                Id = GlassBottle, Name = Loc.N("Glass bottle"), Max = 12, Price = 3, Cost = 8,
                About = Loc.N("Green glass, a little crooked, with a good cork. It is waiting for something worth keeping in it."),
                Use = Loc.N("Good for spring water, for one: climb to the lake a river rises in, high up in the mountains, and press {0} at the water."), UseKey = "rotate",
            });
            All.Add(new BagItem
            {
                Id = SpringWater, Name = Loc.N("Spring water"), Max = 8, Price = 20, From = Area.Mountains, Water = 1,
                Where = Loc.N("where the rivers rise, high up in the mountains (bring a glass bottle)"),
                About = Loc.N("So cold that the glass mists over, and so clear that the bottle looks empty. Down in the valley the rivers have had cows in them by then."),
                Use = Loc.N("Pour it in the pan when you cook ({0}): the dish does one star more."), UseKey = Cooking.Model.Recipes.Action,
            });
            All.Add(new BagItem
            {
                Id = StarWater, Name = Loc.N("Star-touched spring water"), Max = 3, Price = 75, From = Area.Mountains, Water = 2,
                Where = Loc.N("where the rivers rise, while the northern lights are in the sky (bring a glass bottle)"),
                About = Loc.N("Bottled while the northern lights danced on the water, and some of them went in with it. It still glows a little when nobody is looking."),
                Use = Loc.N("Pour it in the pan when you cook ({0}): the dish does two stars more."), UseKey = Cooking.Model.Recipes.Action,
            });
            // what one catches and keeps (a fish's name and what there is to say about it are the journal's)
            foreach (var f in FishKinds.All.All)
                All.Add(new BagItem
                {
                    Id = FishId(f.Id), Name = f.Name, About = f.Note, Max = FishMax, Price = f.Price, Fish = f,
                    From = f.Waters == Waters.Sea ? Area.Sea : f.Climate == Climate.Snow ? Area.Snow : f.Climate == Climate.Green ? Area.Farm : Area.None,
                });
            // what the town shops sell, to give to whoever one wants to befriend (Friends/Model/Gifts.cs)
            foreach (var g in Friends.Model.Gifts.Items()) All.Add(g);
            // the herbs they sell as well, and what one cooks with them (Cooking/Model/Recipes.cs)
            foreach (var c in Cooking.Model.Recipes.Items()) All.Add(c);
        }
    }

    /// <summary>One kind of thing in the bag.</summary>
    public sealed class BagEntry
    {
        public string Id;
        public int Count;
        /// <summary>When and where the first one went in (Place as WorldLayout.RegionAt has it, English).</summary>
        public int Day;
        public string Place;
        /// <summary>Looked at since it went in.</summary>
        public bool Seen;
    }

    public sealed class Bag
    {
        readonly List<BagEntry> entries = new();
        /// <summary>In the order they went in. A kind this version does not know (a save of a newer one) is kept here too:
        /// Known are the ones to show.</summary>
        public IReadOnlyList<BagEntry> Entries => entries;
        public IEnumerable<BagEntry> Known => entries.Where(e => BagItems.All.Has(e.Id));
        /// <summary>Goes up with every change.</summary>
        public int Revision { get; private set; }

        /// <summary>Which bag it is (BagSizes.cs): how much fits in.</summary>
        public BagSize Size { get; private set; } = BagSizes.First;
        /// <summary>The most of a thing that fits in.</summary>
        public int Holds(BagItem item) => Size.Holds(item);
        /// <summary>Everything goes over into another bag. (Into a smaller one only in tests: what is too much stays, and no more goes in.)</summary>
        public void Change(BagSize to) { if (to == null || to == Size) return; Size = to; Revision++; }

        /// <summary>The purse.</summary>
        public int Coins { get; private set; }
        string key;
        /// <summary>Whose bag it is, for what they leave in the world (Scripts/Storage/: things in a chest or on show, furniture they
        /// paid for): a word made up once and kept in the bag's file. Names can be shared or changed, this cannot.</summary>
        public string Key { get { if (key == null) { key = Guid.NewGuid().ToString("N")[..12]; Revision++; } return key; } }
        /// <summary>What was sold today to whom ("trader:item"), and which day that was (Trade/Model/Market.cs).</summary>
        readonly Dictionary<string, int> sold = new();
        string soldOn;
        /// <summary>The trade day whose notice (Trade/NoticeFeature.cs) the player has read, as a key.</summary>
        public string NewsOf { get; private set; }
        /// <summary>What the player has eaten that is still at work (Cooking/CookingFeature.cs steps it).</summary>
        public Cooking.Model.Meals Meals { get; private set; } = new();
        /// <summary>Something of it that is no thing changed (Meals): it is written, and shown, anew.</summary>
        public void Touch() => Revision++;
        public void ReadNews(string day) { if (NewsOf == day) return; NewsOf = day; Revision++; }

        public BagEntry Get(string id) => entries.FirstOrDefault(e => e.Id == id);
        public bool Has(string id) => Get(id) != null;
        public int Count(string id) => Get(id)?.Count ?? 0;

        /// <summary>Puts things in. How many went in: none of a kind there is no more room for, or that does not exist.</summary>
        public int Put(string id, int count = 1, int day = 1, string place = null)
        {
            if (BagItems.All.Get(id) is not BagItem item || count <= 0) return 0;
            var e = Get(item.Id);
            int n = Math.Min(count, Holds(item) - (e?.Count ?? 0));
            if (n <= 0) return 0;
            if (e == null) entries.Add(new BagEntry { Id = item.Id, Count = n, Day = day, Place = place });
            else { e.Count += n; e.Seen = false; }
            Revision++;
            return n;
        }

        /// <summary>Takes things out. How many came out.</summary>
        public int Take(string id, int count = 1)
        {
            if (Get(id) is not BagEntry e || count <= 0) return 0;
            int n = Math.Min(count, e.Count);
            e.Count -= n;
            if (e.Count <= 0) entries.Remove(e);
            Revision++;
            return n;
        }

        /// <summary>How many more of it fit in.</summary>
        public int Room(string id) => BagItems.All.Get(id) is BagItem item ? Math.Max(0, Holds(item) - Count(id)) : 0;

        /// <summary>Coins into the purse (or out of it: never more than there are). How many it was.</summary>
        public int Earn(int coins)
        {
            int n = Math.Max(coins, -Coins);
            if (n == 0) return 0;
            Coins += n;
            Revision++;
            return n;
        }

        /// <summary>How many of a thing were sold to a trader on this day (a key: the world's and the day's).</summary>
        public int Sold(string day, string trader, string item) => day == soldOn && sold.TryGetValue(trader + ":" + item, out int n) ? n : 0;

        /// <summary>Notes a sale. A new day begins a new page.</summary>
        public void NoteSale(string day, string trader, string item, int count)
        {
            if (day != soldOn) { sold.Clear(); soldOn = day; }
            string k = trader + ":" + item;
            sold[k] = (sold.TryGetValue(k, out int n) ? n : 0) + count;
            Revision++;
        }

        public void MarkSeen(string id)
        {
            if (Get(id) is not BagEntry e || e.Seen) return;
            e.Seen = true;
            Revision++;
        }

        public void Clear() { entries.Clear(); Size = BagSizes.First; Coins = 0; sold.Clear(); soldOn = null; NewsOf = null; Meals.Clear(); Revision++; }

        public JsonObject ToJson()
        {
            var arr = new JsonArray();
            foreach (var e in entries) arr.Add(new JsonObject { ["id"] = e.Id, ["count"] = e.Count, ["day"] = e.Day, ["place"] = e.Place, ["seen"] = e.Seen });
            var o = new JsonObject { ["v"] = 1, ["items"] = arr, ["coins"] = Coins };
            if (Size != BagSizes.First) o["bag"] = Size.Id;
            if (NewsOf != null) o["news"] = NewsOf;
            if (Meals.Any) o["meals"] = Meals.ToJson();
            if (key != null) o["key"] = key;
            if (soldOn != null)
            {
                var today = new JsonObject();
                foreach (var (k, n) in sold) today[k] = n;
                o["sold"] = new JsonObject { ["on"] = soldOn, ["items"] = today };
            }
            return o;
        }

        public static Bag FromJson(JsonNode n)
        {
            var b = new Bag { Size = BagSizes.Get((string)n?["bag"]) ?? BagSizes.First, Coins = Math.Max(0, (int?)n?["coins"] ?? 0), NewsOf = (string)n?["news"], Meals = Cooking.Model.Meals.FromJson(n?["meals"]), key = (string)n?["key"] is { Length: > 0 } k0 ? k0 : null };
            if (n?["sold"] is JsonObject so && (string)so["on"] is string on && so["items"] is JsonObject today)
            {
                b.soldOn = on;
                foreach (var (k, v) in today) b.sold[k] = (int?)v ?? 0;
            }
            if (n?["items"] is not JsonArray arr) return b;
            foreach (var j in arr)
            {
                if ((string)j?["id"] is not { Length: > 0 } id || b.Has(id)) continue;
                int count = (int?)j["count"] ?? 1;
                if (BagItems.All.Get(id) is BagItem item) count = Math.Min(count, b.Holds(item));
                if (count <= 0) continue;
                b.entries.Add(new BagEntry { Id = id, Count = count, Day = (int?)j["day"] ?? 1, Place = (string)j["place"], Seen = (bool?)j["seen"] ?? true });
            }
            return b;
        }
    }
}
