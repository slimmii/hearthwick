// The player's journal as data (engine-free): what they caught, who they befriended and what they did. An entry is one
// thing written down once (a kind of fish, a farm animal, a dog by its name, a deed) and kept up to date: how often,
// the biggest, when and where first. The deeds (achievements) are a registry: a new one is one Deeds.All.Add and one
// JournalFeature.Deed(id) where it happens, or a line in Deeds.Due when the book itself shows it was done.
// Journal/JournalFeature.cs keeps the book, Journal/JournalScreen.cs draws it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Runestones.Model;
using Hearthwick.Trade.Model;

namespace Hearthwick.Journal
{
    public sealed class JournalEntry
    {
        /// <summary>JournalBook.Fish, Animal, Dog, Deed, Sea, Goods, Trader or Rune.</summary>
        public string Kind;
        /// <summary>Which: a fish species, an animal kind ("cow"), a dog's name, a deed's id.</summary>
        public string Id;
        /// <summary>As it is written in the book.</summary>
        public string Name;
        /// <summary>How often (fish caught of this kind); a trader: the coins they paid, in all.</summary>
        public int Count;
        /// <summary>The biggest so far (centimetres; 0 where size does not matter).</summary>
        public float Best;
        /// <summary>When and where first.</summary>
        public int Day;
        public float Hour;
        public string Place;
        /// <summary>What to draw, where the id does not say (a dog: "look,pup").</summary>
        public string Look;
        /// <summary>The player has seen it in the book (a new one scribbles itself in the first time).</summary>
        public bool Seen;
    }

    /// <summary>What writing something down came to: the entry, whether it is new, whether it is the biggest yet, and
    /// the size of the one just written down.</summary>
    public readonly record struct Noted(JournalEntry Entry, bool New, bool Record, float Size = 0f);

    public sealed class JournalBook
    {
        public const string Fish = "fish", Animal = "animal", Dog = "dog", Deed = "deed", Sea = "sea";
        /// <summary>The trade's chapter: what one found to sell (BagItems' ids) and who one met that buys (Market.Traders').</summary>
        public const string Goods = "find", Trader = "trader";
        /// <summary>The runes' chapter: the runes of the standing stones one woke (Runes.All's ids; Runestones/).</summary>
        public const string Rune = "rune";
        /// <summary>The animals of the book, in its order: the farm animals one can lead on a rope (Led), the horse one
        /// rides, the mountain goat and the polar bear of the caves, which are wild and are written down by getting close to one, and
        /// the dolphin of the sea, written down by petting one (Ambient/DolphinsFeature.cs). Chickens and ducks
        /// cannot be caught in any way yet: their drawings are ready (Doodles.Animal), so the day they can, they are a
        /// word here and a Note where it happens.</summary>
        public static readonly string[] Animals = { "sheep", "pig", "cow", "horse", "goat", "polar_bear", "dolphin" };
        /// <summary>The ones that go on a rope.</summary>
        public static readonly string[] Led = { "sheep", "pig", "cow" };
        /// <summary>An animal as the book calls it.</summary>
        public static string AnimalName(string kind) => kind switch
        {
            "sheep" => Loc.N("Sheep"), "pig" => Loc.N("Pig"), "cow" => Loc.N("Cow"), "horse" => Loc.N("Horse"),
            "goat" => Loc.N("Mountain goat"), "polar_bear" => Loc.N("Polar bear"), "dolphin" => Loc.N("Dolphin"),
            _ => char.ToUpperInvariant(kind[0]) + kind[1..],
        };
        /// <summary>The creatures of the sea's chapter, in its order: met under water (SeaLife/SeaCreaturesFeature.cs).</summary>
        public static readonly string[] SeaLife = { "turtle", "seahorse", "octopus", "jellyfish", "ray", "whale" };
        public static string SeaName(string kind) => kind switch
        {
            "turtle" => Loc.N("Sea turtle"), "seahorse" => Loc.N("Sea horse"), "octopus" => Loc.N("Octopus"),
            "jellyfish" => Loc.N("Jellyfish"), "ray" => Loc.N("Manta ray"), "whale" => Loc.N("Whale"),
            _ => char.ToUpperInvariant(kind[0]) + kind[1..],
        };
        /// <summary>The sunken places are places (kind "place") with this before their id.</summary>
        public const string SeaPlace = "sea:";
        /// <summary>Does the entry belong to the sea's chapter (a creature met down there, a sunken place found)?</summary>
        public static bool OfTheSea(JournalEntry e) => e.Kind == Sea || e.Kind == "place" && e.Id.StartsWith(SeaPlace, StringComparison.Ordinal);
        /// <summary>The id of a cave among the places (JournalFeature.Place) the player has been.</summary>
        public static string CaveId(string name) => "cave:" + name;
        /// <summary>The id of a summit among the places (JournalFeature.Place) the player has been.</summary>
        public static string PeakId(string name) => "peak:" + name;
        /// <summary>The dwarves' castle among the places (Dwarves/DwarfHoldFeature.cs).</summary>
        public const string HoldId = "hold:emberhold";
        /// <summary>The dwarves' city behind its gate, once one has been down in it.</summary>
        public const string HallsId = "hold:halls";
        /// <summary>The nereids' palace at sea among the places (Nereids/NereidsFeature.cs).</summary>
        public const string PalaceId = "hold:pearlspire";
        const string OldPalaceId = "hold:tidecoil", OldPalace = "Tidecoil";

        /// <summary>What there is to find and sell, in the trade chapter's order (a fish has a chapter of its own).</summary>
        public static readonly BagItem[] Finds = BagItems.All.All.Where(i => i.Price > 0 && i.Cost == 0 && i.Fish == null).ToArray();

        public readonly List<JournalEntry> Entries = new();
        /// <summary>Goes up with every change (the screen draws again, the file is written).</summary>
        public int Revision { get; private set; }

        public JournalEntry Find(string kind, string id) =>
            Entries.FirstOrDefault(e => e.Kind == kind && string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
        public bool Has(string kind, string id) => Find(kind, id) != null;
        public IEnumerable<JournalEntry> Of(string kind) => Entries.Where(e => e.Kind == kind);
        public int Count(string kind) => Entries.Count(e => e.Kind == kind);
        public int Unseen => Entries.Count(e => !e.Seen);

        /// <summary>Writes something down: a new entry the first time, after that one more of it (count: false only makes
        /// sure it is there) and the biggest kept.</summary>
        public Noted Note(string kind, string id, string name, int day, float hour, string place, float size = 0f, string look = null, bool count = true)
        {
            var e = Find(kind, id);
            bool isNew = e == null;
            if (isNew)
            {
                e = new JournalEntry { Kind = kind, Id = id, Name = name, Day = day, Hour = hour, Place = place ?? "", Look = look };
                Entries.Add(e);
            }
            else if (!count) return new Noted(e, false, false, size);
            if (count || isNew) e.Count++;
            bool record = size > e.Best && !isNew;
            if (size > e.Best) e.Best = size;
            if (look != null) e.Look = look;
            Revision++;
            return new Noted(e, isNew, record, size);
        }

        /// <summary>A trader met (coins: 0), or who paid for something.</summary>
        public Noted Paid(string trader, string name, int day, float hour, string place, int coins)
        {
            var n = Note(Trader, trader, name, day, hour, place, count: false);
            if (n.New) n.Entry.Count = 0;
            n.Entry.Count += coins;
            if (coins != 0) Revision++;
            return n;
        }

        /// <summary>An entry goes by another id and name (a dog renamed); false when there is none, or the new one is taken.</summary>
        public bool Rename(string kind, string oldId, string newId, string newName)
        {
            var e = Find(kind, oldId);
            if (e == null || (Find(kind, newId) is JournalEntry taken && taken != e)) return false;
            e.Id = newId;
            e.Name = newName;
            Revision++;
            return true;
        }

        public void MarkSeen(JournalEntry e)
        {
            if (e == null || e.Seen) return;
            e.Seen = true;
            Revision++;
        }

        public void Clear()
        {
            Entries.Clear();
            Revision++;
        }

        public JsonObject ToJson()
        {
            var arr = new JsonArray();
            foreach (var e in Entries)
            {
                var o = new JsonObject { ["kind"] = e.Kind, ["id"] = e.Id, ["name"] = e.Name, ["count"] = e.Count, ["day"] = e.Day, ["hour"] = MathF.Round(e.Hour, 2), ["place"] = e.Place, ["seen"] = e.Seen };
                if (e.Best > 0) o["best"] = e.Best;
                if (e.Look != null) o["look"] = e.Look;
                arr.Add(o);
            }
            return new JsonObject { ["version"] = 1, ["entries"] = arr };
        }

        public static JournalBook FromJson(JsonNode n)
        {
            var b = new JournalBook();
            if (n?["entries"] is not JsonArray arr) return b;
            foreach (var o in arr)
            {
                if (o is not JsonObject || (string)o["kind"] is not string kind || (string)o["id"] is not string id) continue;
                string name = (string)o["name"] ?? id, place = (string)o["place"] ?? "";
                // (the palace at sea was once the nagas' castle, Tidecoil: a book written then finds it under its new name)
                if (id == OldPalaceId) { id = PalaceId; name = World.NereidPalace.Name; }
                if (place == OldPalace) place = World.NereidPalace.Name;
                if (name == OldPalace) name = World.NereidPalace.Name;
                b.Entries.Add(new JournalEntry
                {
                    Kind = kind, Id = id, Name = name, Count = (int?)o["count"] ?? 1, Best = (float?)o["best"] ?? 0f,
                    Day = (int?)o["day"] ?? 1, Hour = (float?)o["hour"] ?? 12f, Place = place, Look = (string)o["look"], Seen = (bool?)o["seen"] ?? true,
                });
            }
            return b;
        }
    }

    /// <summary>Something worth writing down that one did (an achievement).</summary>
    public sealed class Deed : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        /// <summary>What it took, in the journal's words.</summary>
        public string How = "";
        /// <summary>The little drawing next to it (Journal/Doodles.cs).</summary>
        public string Doodle = "star";
    }

    public static class Deeds
    {
        public static readonly Registry<Deed> All = new();

        static Deeds()
        {
            All.Add(new Deed { Id = "first_catch", Name = Loc.N("First catch"), How = Loc.N("Caught a fish, the very first one."), Doodle = "hook" });
            All.Add(new Deed { Id = "angler", Name = Loc.N("Angler"), How = Loc.N("Five kinds of fish in this book."), Doodle = "fish" });
            All.Add(new Deed { Id = "whopper", Name = Loc.N("A whopper"), How = Loc.N("Caught one that was big for its kind."), Doodle = "bigfish" });
            All.Add(new Deed { Id = "night_fisher", Name = Loc.N("Night fishing"), How = Loc.N("Caught a fish by moonlight."), Doodle = "moon" });
            All.Add(new Deed { Id = "frost_fisher", Name = Loc.N("Cold fingers"), How = Loc.N("Caught a fish up in the snowy north."), Doodle = "snowflake" });
            All.Add(new Deed { Id = "every_fish", Name = Loc.N("Every fish there is"), How = Loc.N("All the fish of the valley, written down."), Doodle = "crown" });
            All.Add(new Deed { Id = "dog_friend", Name = Loc.N("A friend for life"), How = Loc.N("Made friends with a wild dog."), Doodle = "paw" });
            All.Add(new Deed { Id = "dog_treat", Name = Loc.N("Good dog"), How = Loc.N("Gave a dog a treat."), Doodle = "bone" });
            All.Add(new Deed { Id = "herder", Name = Loc.N("Herder"), How = Loc.N("Led a farm animal on a rope."), Doodle = "rope" });
            All.Add(new Deed { Id = "barnyard", Name = Loc.N("The whole barnyard"), How = Loc.N("Led every kind of farm animal."), Doodle = "barn" });
            All.Add(new Deed { Id = "rider", Name = Loc.N("In the saddle"), How = Loc.N("Rode a horse."), Doodle = "horseshoe" });
            All.Add(new Deed { Id = "passenger", Name = Loc.N("All aboard"), How = Loc.N("Took the train."), Doodle = "train" });
            All.Add(new Deed { Id = "cable_car", Name = Loc.N("Up in the air"), How = Loc.N("Rode the cable car over the mountains."), Doodle = "gondola" });
            All.Add(new Deed { Id = "engine_driver", Name = Loc.N("Engine driver"), How = Loc.N("Drove the train from its cab."), Doodle = "train" });
            All.Add(new Deed { Id = "cable_operator", Name = Loc.N("At the controls"), How = Loc.N("Ran the cable car yourself."), Doodle = "gondola" });
            All.Add(new Deed { Id = "builder", Name = Loc.N("Builder"), How = Loc.N("Picked up the builder's tools."), Doodle = "hammer" });
            All.Add(new Deed { Id = "swimmer", Name = Loc.N("A dip"), How = Loc.N("Went for a swim."), Doodle = "waves" });
            All.Add(new Deed { Id = "traveller", Name = Loc.N("Traveller"), How = Loc.N("Set foot in every town."), Doodle = "signpost" });
            All.Add(new Deed { Id = "northern_lights", Name = Loc.N("Northern lights"), How = Loc.N("Watched the sky dance."), Doodle = "aurora" });
            All.Add(new Deed { Id = "rainbow", Name = Loc.N("Over the rainbow"), How = Loc.N("Saw a rainbow after the rain."), Doodle = "rainbow" });
            All.Add(new Deed { Id = "moon_dance", Name = Loc.N("The midnight dance"), How = Loc.N("Saw elves dance on the lake under a full moon."), Doodle = "moon_dance" });
            All.Add(new Deed { Id = "climber", Name = Loc.N("Up the rock"), How = Loc.N("Climbed a cliff, hand over hand."), Doodle = "cliff" });
            All.Add(new Deed { Id = "summit", Name = Loc.N("On top of the world"), How = Loc.N("Stood on a summit of the mountains."), Doodle = "peak" });
            All.Add(new Deed { Id = "every_peak", Name = Loc.N("Every peak"), How = Loc.N("Stood on every summit of the range."), Doodle = "flag" });
            All.Add(new Deed { Id = "glider", Name = Loc.N("Off the ground"), How = Loc.N("Flew a paraglider down from up high."), Doodle = "paraglider" });
            All.Add(new Deed { Id = "long_glide", Name = Loc.N("Far and away"), How = Loc.N("Glided a whole kilometre in one flight."), Doodle = "far_glide" });
            All.Add(new Deed { Id = "thermal", Name = Loc.N("On warm air"), How = Loc.N("Circled up on the heat of a campfire."), Doodle = "thermal" });
            All.Add(new Deed { Id = "goat_company", Name = Loc.N("Sure-footed company"), How = Loc.N("Got close to a mountain goat."), Doodle = "horns" });
            All.Add(new Deed { Id = "caver", Name = Loc.N("Into the dark"), How = Loc.N("Went deep into a cave in the mountains."), Doodle = "cave" });
            All.Add(new Deed { Id = "every_cave", Name = Loc.N("Every cave"), How = Loc.N("Went into every cave in the mountains."), Doodle = "lantern" });
            All.Add(new Deed { Id = "bear_company", Name = Loc.N("Face to face"), How = Loc.N("Met a polar bear in its cave."), Doodle = "bear" });
            All.Add(new Deed { Id = "leap", Name = Loc.N("Over the chasm"), How = Loc.N("Jumped across a chasm in a cave, pillar to pillar."), Doodle = "pillars" });
            All.Add(new Deed { Id = "tumble", Name = Loc.N("Down the hole"), How = Loc.N("Fell into a chasm, and woke up outside the cave."), Doodle = "hole" });
            All.Add(new Deed { Id = "storm", Name = Loc.N("The world's end"), How = Loc.N("Walked into the storm, and woke up in town."), Doodle = "storm" });
            All.Add(new Deed { Id = "adrift", Name = Loc.N("Too far out"), How = Loc.N("Swam out into the mist, and woke up on dry land."), Doodle = "mist" });
            All.Add(new Deed { Id = "deep_dive", Name = Loc.N("Into the deep"), How = Loc.N("Dived twenty metres down under the sea."), Doodle = "dive" });
            All.Add(new Deed { Id = "washed_up", Name = Loc.N("Washed up"), How = Loc.N("Ran out of air under the water, and woke up on a beach."), Doodle = "washed_up" });
            All.Add(new Deed { Id = "sea_crystal", Name = Loc.N("The sea's own jewel"), How = Loc.N("Found the Crystal of the Sea in its clam."), Doodle = "sea_crystal" });
            All.Add(new Deed { Id = "nerissa", Name = Loc.N("The shack on the beach"), How = Loc.N("Met Nerissa, who knows a lot about the sea."), Doodle = "shack" });
            All.Add(new Deed { Id = "mermaid", Name = Loc.N("Scales and all"), How = Loc.N("Became a mermaid."), Doodle = "mermaid" });
            All.Add(new Deed { Id = "wreck", Name = Loc.N("Davy's doorstep"), How = Loc.N("Found a ship at the bottom of the sea."), Doodle = "wreck" });
            All.Add(new Deed { Id = "sea_bell", Name = Loc.N("A bell down below"), How = Loc.N("Rang the bell of the drowned chapel."), Doodle = "sea_bell" });
            All.Add(new Deed { Id = "trench", Name = Loc.N("As deep as it gets"), How = Loc.N("Went down to the bottom of the trench."), Doodle = "trench" });
            All.Add(new Deed { Id = "sea_friends", Name = Loc.N("The whole school"), How = Loc.N("Met every creature of the sea in this book."), Doodle = "seahorse" });
            All.Add(new Deed { Id = "every_sea_place", Name = Loc.N("What the sea took"), How = Loc.N("Found every sunken place off the coast."), Doodle = "sea_chart" });
            All.Add(new Deed { Id = "dolphin_friend", Name = Loc.N("A friend in the waves"), How = Loc.N("Petted a dolphin out at sea."), Doodle = "dolphin" });
            All.Add(new Deed { Id = "big_snowball", Name = Loc.N("A big one"), How = Loc.N("Rolled a snowball as big as they get."), Doodle = "snowball" });
            All.Add(new Deed { Id = "snowman", Name = Loc.N("Snowman"), How = Loc.N("Stacked three snowballs and dressed them up."), Doodle = "snowman" });
            All.Add(new Deed { Id = "campfire", Name = Loc.N("By the fire"), How = Loc.N("Sat down by a campfire to rest."), Doodle = "campfire" });
            All.Add(new Deed { Id = "campfire_song", Name = Loc.N("A song by the fire"), How = Loc.N("Played the guitar by a campfire."), Doodle = "guitar" });
            All.Add(new Deed { Id = "at_home", Name = Loc.N("Make yourself at home"), How = Loc.N("Used something that stood in a house."), Doodle = "candle" });
            All.Add(new Deed { Id = "letter", Name = Loc.N("Dear friend"), How = Loc.N("Wrote a letter to somebody."), Doodle = "letter" });
            All.Add(new Deed { Id = "handy", Name = Loc.N("Nothing for show"), How = Loc.N("Found a use for twenty kinds of furniture."), Doodle = "drawers" });
            All.Add(new Deed { Id = "cook", Name = Loc.N("Something smells good"), How = Loc.N("Cooked a dish over a fire."), Doodle = "cook_pan" });
            All.Add(new Deed { Id = "meal", Name = Loc.N("Second helping"), How = Loc.N("Ate something you cooked, and felt it."), Doodle = "bowl" });
            All.Add(new Deed { Id = "feast", Name = Loc.N("A proper feast"), How = Loc.N("Cooked all three sorts of food in one pan."), Doodle = "feast" });
            All.Add(new Deed { Id = "every_herb", Name = Loc.N("Knows their herbs"), How = Loc.N("Cooked with every herb the shops sell."), Doodle = "herbs" });
            All.Add(new Deed { Id = "spring_water", Name = Loc.N("Straight from the mountain"), How = Loc.N("Filled a glass bottle where a river rises."), Doodle = "bottle" });
            All.Add(new Deed { Id = "star_water", Name = Loc.N("Bottled starlight"), How = Loc.N("Filled a bottle at a spring while the northern lights danced over it."), Doodle = "star_bottle" });
            All.Add(new Deed { Id = "rowboat", Name = Loc.N("Oars in the water"), How = Loc.N("Rowed a boat out on the water."), Doodle = "rowboat" });
            All.Add(new Deed { Id = "boat_fish", Name = Loc.N("A catch from the boat"), How = Loc.N("Caught a fish from a rowboat."), Doodle = "boat_fish" });
            All.Add(new Deed { Id = "boat_song", Name = Loc.N("A song on the water"), How = Loc.N("Played the guitar adrift in a rowboat."), Doodle = "boat_song" });
            All.Add(new Deed { Id = "cartwright", Name = Loc.N("Four wheels, or two"), How = Loc.N("Bought a carriage from Axel, the cartwright."), Doodle = "carriage" });
            All.Add(new Deed { Id = "carriage", Name = Loc.N("At the reins"), How = Loc.N("Drove a carriage from its box."), Doodle = "carriage_box" });
            All.Add(new Deed { Id = "carriage_ride", Name = Loc.N("Room for one more"), How = Loc.N("Rode along in a carriage behind its driver."), Doodle = "carriage" });
            All.Add(new Deed { Id = "carriage_song", Name = Loc.N("A song on the road"), How = Loc.N("Played the guitar in a rolling carriage."), Doodle = "carriage_song" });
            All.Add(new Deed { Id = "record_try", Name = Loc.N("A noble steed"), How = Loc.N("Rode off on Argent to take a record."), Doodle = "steed" });
            All.Add(new Deed { Id = "record_tour", Name = Loc.N("The Tour of the Towns"), How = Loc.N("Rode through the ring in every town, and back to Osric."), Doodle = "gold_ring" });
            All.Add(new Deed { Id = "record_race", Name = Loc.N("Out of the gate"), How = Loc.N("Raced to another town on Argent."), Doodle = "gold_ring" });
            All.Add(new Deed { Id = "prize_horse", Name = Loc.N("Worth its weight in gold"), How = Loc.N("Rode every race of Osric's, and was given a golden horse."), Doodle = "prize_horse" });
            All.Add(new Deed { Id = "record_held", Name = Loc.N("The fastest of all"), How = Loc.N("Held a record in Osric's book."), Doodle = "record_cup" });
            All.Add(new Deed { Id = "archery_bow", Name = Loc.N("A bow of one's own"), How = Loc.N("Bought a longbow at the range in the woods."), Doodle = "longbow" });
            All.Add(new Deed { Id = "archery_round", Name = Loc.N("Nine arrows"), How = Loc.N("Shot a round against Corwin and Aldith."), Doodle = "arrows" });
            All.Add(new Deed { Id = "archery_gold", Name = Loc.N("Right in the middle"), How = Loc.N("Shot an arrow into the gold."), Doodle = "bullseye" });
            All.Add(new Deed { Id = "archery_won", Name = Loc.N("Steady hands"), How = Loc.N("Won a round at the archery range."), Doodle = "arrow_coins" });
            All.Add(new Deed { Id = "archery_master", Name = Loc.N("Master of the range"), How = Loc.N("Won the Master's Round."), Doodle = "arrow_cup" });
            All.Add(new Deed { Id = "soar_flight", Name = Loc.N("Off the edge"), How = Loc.N("Flew against Falka from the highest summit."), Doodle = "race_wing" });
            All.Add(new Deed { Id = "soar_air", Name = Loc.N("Six times up"), How = Loc.N("Flew through six columns of rising air in one flight."), Doodle = "updrafts" });
            All.Add(new Deed { Id = "soar_won", Name = Loc.N("Farther than Falka"), How = Loc.N("Came down beyond Falka."), Doodle = "two_wings" });
            All.Add(new Deed { Id = "soar_eagle", Name = Loc.N("The eagle"), How = Loc.N("Won the Eagle's Flight."), Doodle = "eagle" });
            All.Add(new Deed { Id = "sled_ride", Name = Loc.N("Down the mountain"), How = Loc.N("Came down the sled run."), Doodle = "sled" });
            All.Add(new Deed { Id = "sled_won", Name = Loc.N("First in the snow"), How = Loc.N("Was the first one down the sled run."), Doodle = "sled_first" });
            All.Add(new Deed { Id = "sled_flags", Name = Loc.N("Every flag"), How = Loc.N("Went between every pair of flags on the way down."), Doodle = "sled_flags" });
            All.Add(new Deed { Id = "sled_together", Name = Loc.N("Side by side"), How = Loc.N("Raced down the sled run with a friend."), Doodle = "two_sleds" });
            All.Add(new Deed { Id = "sled_icicle", Name = Loc.N("Cold as an icicle"), How = Loc.N("Won the Icicle Run."), Doodle = "icicles" });
            All.Add(new Deed { Id = "first_sale", Name = Loc.N("Open for business"), How = Loc.N("Sold something to a trader."), Doodle = "coin" });
            All.Add(new Deed { Id = "wanted", Name = Loc.N("Just in time"), How = Loc.N("Brought a trader what the notice boards asked for."), Doodle = "notice" });
            All.Add(new Deed { Id = "full_purse", Name = Loc.N("A heavy purse"), How = Loc.N("Had a thousand coins at once."), Doodle = "purse" });
            All.Add(new Deed { Id = "strongpack", Name = Loc.N("Room for everything"), How = Loc.N("Bought the biggest bag there is."), Doodle = "strongpack" });
            All.Add(new Deed { Id = "every_trader", Name = Loc.N("Known at every wagon"), How = Loc.N("Sold something to everybody who buys."), Doodle = "wagon" });
            All.Add(new Deed { Id = "black_pearl", Name = Loc.N("The clam said yes"), How = Loc.N("Took a black pearl out of a great clam."), Doodle = "clam" });
            All.Add(new Deed { Id = "every_find", Name = Loc.N("Nothing overlooked"), How = Loc.N("Found every kind of thing the traders ask for."), Doodle = "basket" });
            All.Add(new Deed { Id = "pickaxe", Name = Loc.N("Swinging along"), How = Loc.N("Got a pickaxe from the toolsmith of Emberhold."), Doodle = "pickaxe" });
            All.Add(new Deed { Id = "first_gem", Name = Loc.N("A glint in the rock"), How = Loc.N("Broke a gem out of the mine under Emberhold."), Doodle = "gem" });
            All.Add(new Deed { Id = "deep_mine", Name = Loc.N("Where the mountain is warm"), How = Loc.N("Dug down to the emberstone at the bottom of the mine."), Doodle = "ember" });
            All.Add(new Deed { Id = "every_gem", Name = Loc.N("The whole treasury"), How = Loc.N("Found every kind of gem the mine has to give."), Doodle = "gems" });
            All.Add(new Deed { Id = "on_show", Name = Loc.N("For all to see"), How = Loc.N("Put something you found on show in a house."), Doodle = "on_show" });
            All.Add(new Deed { Id = "swap", Name = Loc.N("A fair swap"), How = Loc.N("Traded things with another player."), Doodle = "swap" });
            All.Add(new Deed { Id = "hop", Name = Loc.N("Through other eyes"), How = Loc.N("Left your body in a trance and was an animal for a while."), Doodle = "spirit" });
            All.Add(new Deed { Id = "sheepdog", Name = Loc.N("Sheepdog"), How = Loc.N("Sent the sheep running with a bark, as a dog."), Doodle = "paw" });
            All.Add(new Deed { Id = "flutter", Name = Loc.N("Nearly flying"), How = Loc.N("Fluttered a long way down as a chicken or a duck."), Doodle = "feather" });
            All.Add(new Deed { Id = "first_stone", Name = Loc.N("The first stone"), How = Loc.N("Began something that the whole valley builds together."), Doodle = "scaffold" });
            All.Add(new Deed { Id = "benefactor", Name = Loc.N("Open purse"), How = Loc.N("Gave two thousand coins for one thing that everybody builds together."), Doodle = "coins_pot" });
            All.Add(new Deed { Id = "gallery", Name = Loc.N("Over the roofs"), How = Loc.N("Climbed up to the gallery of the clock tower."), Doodle = "clock_tower" });
            All.Add(new Deed { Id = "wall_walk", Name = Loc.N("Round the town"), How = Loc.N("Walked all the way round Hearthwick on top of its wall."), Doodle = "town_wall" });
            All.Add(new Deed { Id = "soak", Name = Loc.N("Up to the chin"), How = Loc.N("Sat in the hot springs till everything felt light."), Doodle = "hot_spring" });
            All.Add(new Deed { Id = "fireworks", Name = Loc.N("Stars of our own"), How = Loc.N("Watched the fireworks over the valley."), Doodle = "fireworks" });
            All.Add(new Deed { Id = "rune_first", Name = Loc.N("Hand on the stone"), How = Loc.N("Woke the rune of a standing stone."), Doodle = "menhir" });
            All.Add(new Deed { Id = "rune_half", Name = Loc.N("Half the runes"), How = Loc.N("Woke half the runes, stone by stone."), Doodle = "menhirs" });
            All.Add(new Deed { Id = "sea_runes", Name = Loc.N("Runes of the deep"), How = Loc.N("Woke every rune on the bottom of the sea."), Doodle = "sea_menhir" });
            All.Add(new Deed { Id = "every_rune", Name = Loc.N("Every stone awake"), How = Loc.N("Woke the rune of every standing stone, on land and under the sea."), Doodle = "stone_ring" });
        }

        /// <summary>The deeds the book itself shows were done and that are not written down yet.</summary>
        public static List<string> Due(JournalBook b)
        {
            var due = new List<string>();
            void If(string id, bool done) { if (done && !b.Has(JournalBook.Deed, id)) due.Add(id); }
            var fish = b.Of(JournalBook.Fish).ToList();
            If("first_catch", fish.Count > 0);
            If("angler", fish.Count >= 5);
            If("every_fish", FishKinds.All.All.All(s => b.Has(JournalBook.Fish, s.Id)));
            If("whopper", fish.Any(e => FishKinds.All.Get(e.Id) is FishSpecies s && s.Whopper(e.Best)));
            If("dog_friend", b.Count(JournalBook.Dog) > 0);
            If("herder", JournalBook.Led.Any(a => b.Has(JournalBook.Animal, a)));
            If("barnyard", JournalBook.Led.All(a => b.Has(JournalBook.Animal, a)));
            If("goat_company", b.Has(JournalBook.Animal, "goat"));
            If("bear_company", b.Has(JournalBook.Animal, "polar_bear"));
            If("sea_friends", JournalBook.SeaLife.All(a => b.Has(JournalBook.Sea, a)));
            If("dolphin_friend", b.Has(JournalBook.Animal, "dolphin"));
            If("rider", b.Has(JournalBook.Animal, "horse"));
            If("first_sale", b.Of(JournalBook.Trader).Any(e => e.Count > 0));
            If("every_trader", Market.Traders.All.All(t => b.Find(JournalBook.Trader, t.Id) is { Count: > 0 }));
            If("black_pearl", b.Has(JournalBook.Goods, BagItems.BlackPearl));
            If("every_find", JournalBook.Finds.All(i => i.Mined || b.Has(JournalBook.Goods, i.Id)));
            var gems = JournalBook.Finds.Where(i => i.Mined).ToList();
            If("first_gem", gems.Any(i => b.Has(JournalBook.Goods, i.Id)));
            If("every_gem", gems.All(i => b.Has(JournalBook.Goods, i.Id)));
            int runes = Runes.All.All.Count(r => b.Has(JournalBook.Rune, r.Id));
            If("rune_first", runes > 0);
            If("rune_half", runes * 2 >= Runes.All.All.Count);
            If("sea_runes", Runes.All.All.Where(r => r.UnderSea).All(r => b.Has(JournalBook.Rune, r.Id)));
            If("every_rune", runes == Runes.All.All.Count);
            return due;
        }
    }
}
