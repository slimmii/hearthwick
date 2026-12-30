// What the things in a house are good for (engine-free): one Use for each piece of furniture, by its id (Building/Model/PropInfos.cs).
// What one sits on, sleeps in, climbs, keeps things in or shows things off on has its use already and is not in here
// (Uses.Elsewhere); everything else that can stand in a room must be: Tests/ModelTest looks for it, so a new piece of furniture gets an
// entry here. The feature that does it all is Household/HouseholdFeature.cs.
// What gives something (Daily) gives it once a trade day to each player, whichever of its group they use: a second crate, or the
// crate next door, holds nothing for them till six the next morning. So a house full of furniture is no money press.
using System;
using System.Collections.Generic;
using Hearthwick.Bags;
using Hearthwick.Building.Model;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Friends.Model;

namespace Hearthwick.Household.Model
{
    public enum UseKind
    {
        /// <summary>A fire, or a light, that is put out and lit again (for everybody).</summary>
        Fire, Lamp,
        /// <summary>A mirror or a wardrobe: one's own looks.</summary>
        Look,
        /// <summary>Books: once a day a rune stone one had not heard of; else what one has yet to find, or a tale.</summary>
        Read,
        /// <summary>A globe: once a day a cave one had not heard of.</summary>
        Globe,
        /// <summary>A desk: a letter to somebody one knows.</summary>
        Letter,
        /// <summary>A chalkboard: a line for everybody to read.</summary>
        Board,
        /// <summary>Gives a thing for the bag (one of Gives), or coins.</summary>
        Give,
        /// <summary>Does one good for a while, as a one-star dish does (Boost).</summary>
        Good,
        /// <summary>A table: a dish eaten at it lasts as long as one by the fire.</summary>
        Table,
        /// <summary>A counter: sells out of the bag at home, at half price.</summary>
        Counter,
        /// <summary>Hay and water: one's horse goes faster for a while.</summary>
        Fodder,
    }

    /// <summary>How somebody stands at it (HouseholdFeature makes a RigPose of it).</summary>
    public enum UsePose { None, Reach, Read, Work, Hammer, Drink, Eat, Water, Cheer }

    public sealed class Use : IHasId
    {
        /// <summary>The furniture's id.</summary>
        public string Id { get; init; }
        public UseKind Kind { get; init; }
        /// <summary>What the key does ("Read"), and for what burns, when it is out (English, Loc.N).</summary>
        public string Verb { get; init; }
        public string Name => Verb;
        /// <summary>What the player is told when it is done ({0}: what they got; English, Loc.N).</summary>
        public string Says { get; init; }
        public UsePose Pose { get; init; }
        /// <summary>How long it takes (seconds).</summary>
        public float Time { get; init; } = 2.2f;
        /// <summary>What it shares its once a day with (null: as often as one likes).</summary>
        public string Group { get; init; }
        public Boost Boost { get; init; }
        /// <summary>What it may give: ids of the bag's things, "coins:3-12", or several of a thing ("beans*2").</summary>
        public string[] Gives { get; init; } = Array.Empty<string>();
        public bool Daily => Group != null;
    }

    public static class Uses
    {
        public static readonly Registry<Use> All = new();
        public static Use Of(string prop) => prop == null ? null : All.Get(prop);

        /// <summary>How many points of friendship a letter is worth, and how much of the way (metres) a globe's hint is off.</summary>
        public const int LetterPoints = 15;
        public const float GlobeRadius = 60f;
        /// <summary>How long what the horse had lasts (seconds), and what it does for its canter and gallop.</summary>
        public const float FodderLasts = 480f, FodderGain = 0.1f;
        /// <summary>The longest line a chalkboard takes.</summary>
        public const int BoardMax = 60;
        /// <summary>So many kinds of furniture used make a deed.</summary>
        public const int Handy = 20;

        /// <summary>The bag's "trader" under which what one had today is noted (Bag.NoteSale), and the journal's places for the kinds used.</summary>
        public const string Home = "home", UsedPrefix = "told:use:";

        /// <summary>Is this furniture used in a way of its own already: sat on, slept in, climbed, for keeping or showing things?</summary>
        public static bool Elsewhere(PropInfo p) => p.Stairs || p.Holds > 0 || p.Shows > 0 || Seating.IsSeat(p.Id) || Seating.IsBunk(p.Id);

        static Uses()
        {
            void Add(string ids, UseKind kind, string verb, UsePose pose = UsePose.None, string says = null, string group = null, float time = 2.2f, Boost boost = default, params string[] gives)
            {
                foreach (var id in ids.Split(' ')) All.Add(new Use { Id = id, Kind = kind, Verb = verb, Pose = pose, Says = says, Group = group, Time = time, Boost = boost, Gives = gives });
            }

            // what burns
            Add("fireplace stove bread_oven forge campfire dwarf_hearth dwarf_stove dwarf_forge", UseKind.Fire, Loc.N("Put out the fire"));
            Add("lantern_stand lamp_post crystal_lamp pearl_lamp jelly_lantern sea_lantern", UseKind.Lamp, Loc.N("Put out the light"));

            // for oneself
            Add("wardrobe folding_screen", UseKind.Look, Loc.N("Change your clothes"));
            Add("shell_mirror", UseKind.Look, Loc.N("Look in the mirror"));
            Add("bookshelf lectern dwarf_shelf coral_shelf", UseKind.Read, Loc.N("Read"), UsePose.Read, time: 2.6f);
            Add("globe", UseKind.Globe, Loc.N("Spin the globe"), UsePose.Reach, time: 1.6f);
            Add("desk teacher_desk", UseKind.Letter, Loc.N("Write a letter"), UsePose.Work, time: 2.6f, group: "letter");
            Add("chalkboard", UseKind.Board, Loc.N("Write on the board"), UsePose.Reach, time: 1.4f);
            Add("table table_round dwarf_table picnic_table", UseKind.Table, Loc.N("Eat at the table"));
            Add("counter dwarf_counter market_stall", UseKind.Counter, Loc.N("Sell something"));

            // things made
            Add("spinning_wheel", UseKind.Give, Loc.N("Spin some yarn"), UsePose.Work, Loc.N("Spun, knitted and done: {0}"), "spin", 4f, default, Gifts.Scarf, Gifts.SilkRibbon);
            Add("workbench", UseKind.Give, Loc.N("Carve something"), UsePose.Hammer, Loc.N("A bit of wood, a sharp knife: {0}"), "carve", 4f, default, Gifts.BirdWhistle);
            Add("apothecary_bench", UseKind.Give, Loc.N("Mix some herbs"), UsePose.Work, Loc.N("There was a bunch of it left: {0}"), "herbs", 3.4f, default,
                Recipes.HaresMint, Recipes.Otterwort, Recipes.HeronsDill, Recipes.SealsSage, Recipes.GoatsThyme, Recipes.BearsGarlic);

            // things found
            Add("crate crate_stack", UseKind.Give, Loc.N("Look inside"), UsePose.Work, Loc.N("In the straw at the bottom: {0}"), "crate", 1.8f, default, BagItems.Apple + "*2", BagItems.Cabbage, BagItems.Cockle + "*2", "coins:4-9");
            Add("sacks", UseKind.Give, Loc.N("Feel in the sack"), UsePose.Work, Loc.N("Among the grain: {0}"), "sack", 1.8f, default, BagItems.Beans + "*2", "coins:3-8");
            Add("cupboard shelf_goods dwarf_larder", UseKind.Give, Loc.N("See what there is"), UsePose.Reach, Loc.N("Somebody won't miss it: {0}"), "larder", 1.6f, default, BagItems.Honey, BagItems.Blackberry + "*2", BagItems.Mushroom, BagItems.Apple + "*2");
            Add("basket tree_fruit", UseKind.Give, Loc.N("Take an apple"), UsePose.Reach, Loc.N("Shiny and red: {0}"), "apple", 1.2f, default, BagItems.Apple + "*2");
            Add("pumpkin_pile", UseKind.Give, Loc.N("Pick a pumpkin"), UsePose.Work, Loc.N("The best of the pile: {0}"), "pumpkin", 1.6f, default, BagItems.Pumpkin);
            Add("veggie_patch", UseKind.Give, Loc.N("Pull something up"), UsePose.Work, Loc.N("Straight out of the ground: {0}"), "veg", 1.8f, default, BagItems.Cabbage, BagItems.Beans + "*2");
            Add("beehive", UseKind.Give, Loc.N("Take some honey"), UsePose.Work, Loc.N("The bees didn't mind: {0}"), "hive", 2.2f, default, BagItems.Honey);
            Add("mushroom_tub", UseKind.Give, Loc.N("Pick a mushroom"), UsePose.Work, Loc.N("They like it dark: {0}"), "mushroom", 1.6f, default, BagItems.Mushroom);
            Add("ore_cart", UseKind.Give, Loc.N("Search the ore"), UsePose.Work, Loc.N("Something glitters in the rubble: {0}"), "ore", 2.4f, default, BagItems.RoseQuartz, "coins:4-9");
            Add("gold_heap", UseKind.Give, Loc.N("Take a few coins"), UsePose.Work, Loc.N("Nobody counts it anyway: {0}"), "gold", 1.4f, default, "coins:8-18");
            Add("rug rug_small dwarf_rug sand_dollar_rug", UseKind.Give, Loc.N("Look under the rug"), UsePose.Work, Loc.N("Under the rug: {0}"), "rug", 1.6f, default, "coins:3-12");
            Add("sea_shell", UseKind.Give, Loc.N("Look in the shell"), UsePose.None, Loc.N("It shimmers: {0}"), "shell", 1.2f, default, BagItems.Nacre);
            Add("rock_table", UseKind.Give, Loc.N("Crack a cockle"), UsePose.None, Loc.N("Somebody left them on the table: {0}"), "crack", 1.2f, default, BagItems.Cockle + "*2");
            Add("potted_plant flower_pot planter_box flowerbed", UseKind.Give, Loc.N("Water the plant"), UsePose.Water, Loc.N("It perks up at once, and there is a sprig to spare: {0}"), "water", 3f, default, BagItems.Lavender);

            // things that do one good
            Add("anvil dwarf_anvil", UseKind.Good, Loc.N("Hammer away"), UsePose.Hammer, group: "arms", time: 3.6f, boost: Boost.Arms);
            Add("chopping_block", UseKind.Good, Loc.N("Chop some wood"), UsePose.Hammer, group: "arms", time: 3.6f, boost: Boost.Arms);
            Add("woodpile", UseKind.Good, Loc.N("Stack the wood"), UsePose.Work, group: "arms", time: 3f, boost: Boost.Arms);
            Add("dwarf_ingots", UseKind.Good, Loc.N("Heave the ingots"), UsePose.Work, group: "arms", time: 3f, boost: Boost.Arms);
            Add("dwarf_hams", UseKind.Good, Loc.N("Cut a slice"), UsePose.Eat, group: "arms", time: 2.4f, boost: Boost.Arms);
            Add("weapon_rack dwarf_rack", UseKind.Good, Loc.N("Practise a little"), UsePose.Hammer, group: "climb", time: 3.6f, boost: Boost.Climb);
            Add("cauldron", UseKind.Good, Loc.N("Taste what's in it"), UsePose.Eat, group: "climb", time: 2.4f, boost: Boost.Climb);
            Add("medicine_cabinet", UseKind.Good, Loc.N("Take a spoonful"), UsePose.Drink, group: "breath", time: 2.4f, boost: Boost.Breath);
            Add("well", UseKind.Good, Loc.N("Drink from the well"), UsePose.Drink, group: "breath", time: 2.4f, boost: Boost.Breath);
            Add("barrel barrel_group dwarf_kegs", UseKind.Good, Loc.N("Have a drink"), UsePose.Drink, group: "walk", time: 2.4f, boost: Boost.Walk);
            Add("dwarf_banner", UseKind.Good, Loc.N("Salute the clan"), UsePose.Cheer, group: "walk", time: 1.8f, boost: Boost.Walk);
            Add("washtub", UseKind.Good, Loc.N("Splash your face"), UsePose.Work, group: "swim", time: 2.4f, boost: Boost.Swim);
            Add("clam_bed", UseKind.Good, Loc.N("Curl up a moment"), UsePose.None, group: "swim", time: 1.6f, boost: Boost.Swim);
            Add("sponge_pouf", UseKind.Good, Loc.N("Bounce on it"), UsePose.None, group: "swim", time: 1.2f, boost: Boost.Swim);
            Add("sea_anemone", UseKind.Good, Loc.N("Tickle it"), UsePose.None, group: "swim", time: 1.2f, boost: Boost.Swim);
            Add("fishing_gear", UseKind.Good, Loc.N("Sort the tackle"), UsePose.Work, group: "fish", time: 2.6f, boost: Boost.Fish);

            // for the horse
            Add("hay_bale haystack feed_trough", UseKind.Fodder, Loc.N("Hay for your horse"), UsePose.Work, time: 1.6f);
            Add("trough", UseKind.Fodder, Loc.N("Water for your horse"), UsePose.Work, time: 1.6f);
        }

        /// <summary>What one gets of it on a day: a thing and how many, or coins (id null). The same for one player all day, whichever of
        /// its group they take, and another on another day.</summary>
        public static (string Id, int Count) Gift(Use u, int seed, int day, string who)
        {
            if (u == null || u.Gives.Length == 0) return (null, 0);
            uint h = 2166136261;
            foreach (char c in FormattableString.Invariant($"{seed}/{day}/{who}/{u.Group}")) h = (h ^ c) * 16777619;
            h ^= h >> 15; h *= 2246822519; h ^= h >> 13;
            var g = u.Gives[h % (uint)u.Gives.Length];
            h = h * 1664525 + 1013904223;
            if (g.StartsWith("coins:", StringComparison.Ordinal))
            {
                var p = g[6..].Split('-');
                int lo = int.Parse(p[0]), hi = int.Parse(p[1]);
                return (null, lo + (int)((h >> 8) % (uint)(hi - lo + 1)));
            }
            int star = g.IndexOf('*');
            return star < 0 ? (g, 1) : (g[..star], int.Parse(g[(star + 1)..]));
        }

        /// <summary>What the books are about, when there is nothing in them to look for (English, Loc.N).</summary>
        public static readonly string[] Tales =
        {
            Loc.N("\"On the rowing of small boats. Chapter one: the boat goes the way you are not looking. This is not a mistake. Chapter two: say sorry to the ducks.\""),
            Loc.N("\"The fox who became king wore the crown over one ear. When they asked him why, he said: so I can hear you with the other.\""),
            Loc.N("\"Bread for a cold morning. Flour, water, salt, and somebody to eat it with. Leave out the salt if you must.\""),
            Loc.N("\"Dwarves do not like stairs. They build so many of them because they like complaining about stairs.\""),
            Loc.N("\"If a goat looks at you from a ledge, look away first. It costs you nothing, and it means a great deal to the goat.\""),
            Loc.N("\"The lilies on the lake are shut. Everybody will tell you so. Everybody goes to bed too early when the moon is full.\""),
            Loc.N("\"A pumpkin is ready when it sounds hollow. So is a head. Knock on both politely.\""),
            Loc.N("\"The old sailors say the bell of Underholm still rings by itself. The young sailors say it is the current. The bell says nothing, it is busy.\""),
            Loc.N("\"Warm air goes up. Remember this when you light a fire under a high cliff and own a wing of canvas.\""),
            Loc.N("\"My grandmother kept forty bees and knew them all by name. They were all called Maud.\""),
        };
    }
}
