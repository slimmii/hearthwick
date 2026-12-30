// Dutch: cooking (Cooking/): the herbs, the dishes, what they do and the page one cooks on.
namespace Hearthwick
{
    public static partial class Loc
    {
        // The names of the dishes: every herb with every way of cooking (Recipes.Items makes the English ones the same way). As text,
        // not from Recipes: the server and the network's tests have these tables without the game's cooking.
        static readonly (string, string)[] NlMeals = MealNames(
            new[] { "Hare's mint", "Otterwort", "Heron's dill", "Seal's sage", "Goat's thyme", "Bear's garlic" },
            new[] { "hazenmunt", "otterkruid", "reigerdille", "zeehondensalie", "geitentijm", "berenlook" },
            new[] { "{0} soup", "{0} compote", "{0} grilled fish", "{0} roast", "{0} stew", "{0} glazed fish", "{0} feast" },
            new[] { "Soep met {0}", "Compote met {0}", "Gegrilde vis met {0}", "Ovenschotel met {0}", "Stoofpot met {0}", "Geglaceerde vis met {0}", "Feestmaal met {0}" });

        static (string, string)[] MealNames(string[] herbs, string[] kruiden, string[] dishes, string[] gerechten)
        {
            // (as they are, with a bottle of spring water in them, and with star-touched water)
            string[] with = { "{0}", "{0} with spring water", "{0} with starlight" }, met = { "{0}", "{0} en bronwater", "{0} en sterrenlicht" };
            var all = new (string, string)[herbs.Length * dishes.Length * with.Length];
            int n = 0;
            for (int h = 0; h < herbs.Length; h++)
                for (int d = 0; d < dishes.Length; d++)
                    for (int w = 0; w < with.Length; w++) all[n++] = (string.Format(with[w], string.Format(dishes[d], herbs[h])), string.Format(met[w], string.Format(gerechten[d], kruiden[h])));
            return all;
        }

        static readonly (string, string)[] NlCooking =
        {
            // the herbs (Cooking/Model/Recipes.cs)
            ("Hare's mint", "Hazenmunt"),
            ("It grows where hares sit, or hares sit where it grows. Nobody has ever caught one to ask. Cook with it and your feet want to be off.",
                "Ze groeit waar hazen zitten, of hazen zitten waar zij groeit. Niemand heeft er ooit een kunnen vangen om het te vragen. Kook ermee en je voeten willen ervandoor."),
            ("Otterwort", "Otterkruid"),
            ("Blue bells that ring under water, if you are an otter. Cook with it and the water gets out of your way.",
                "Blauwe klokjes die onder water luiden, als je een otter bent. Kook ermee en het water gaat voor je opzij."),
            ("Heron's dill", "Reigerdille"),
            ("Old fishermen chew on it and stand very still. Cook with it and the fish take you for a friend.",
                "Oude vissers kauwen erop en staan doodstil. Kook ermee en de vissen denken dat je een vriend bent."),
            ("Seal's sage", "Zeehondensalie"),
            ("Grey, woolly and calm. Cook with it and one breath goes a long way down.",
                "Grijs, wollig en kalm. Kook ermee en met één ademteug kom je een heel eind naar beneden."),
            ("Goat's thyme", "Geitentijm"),
            ("Picked on ledges by people who had eaten some first. Cook with it and a cliff is a staircase with bad manners.",
                "Geplukt op richels, door mensen die er eerst zelf van aten. Kook ermee en een klif is een trap zonder manieren."),
            ("Bear's garlic", "Berenlook"),
            ("You smell it before you see it, and so does everybody else. Cook with it and your arms do twice the work.",
                "Je ruikt hem voor je hem ziet, en iedereen met jou. Kook ermee en je armen werken voor twee."),
            ("Cook with it at a fire that burns ({0}): one herb, and up to three things to eat.", "Kook ermee bij een vuur dat brandt ({0}): één kruid, en hoogstens drie dingen om te eten."),

            // the dishes
            ("{0} soup", "Soep met {0}"),
            ("Everything the garden had, cut up small. It steams, and it smells of the fire.", "Alles wat de tuin te bieden had, klein gesneden. Het dampt en het ruikt naar het vuur."),
            ("{0} compote", "Compote met {0}"),
            ("Fruit cooked until it gives up, in a dish on a foot. Sticky fingers are part of it.", "Fruit, gekookt tot het zich overgeeft, in een schaaltje op een voet. Kleverige vingers horen erbij."),
            ("{0} grilled fish", "Gegrilde vis met {0}"),
            ("Crisp skin, a slice of lemon and nothing else, because it needs nothing else.", "Een krokant vel, een schijfje citroen en verder niets, want verder heeft hij niets nodig."),
            ("{0} roast", "Ovenschotel met {0}"),
            ("Garden things and sweet things, baked together till the edges go brown. The brown edges are what people fight over.",
                "Iets uit de tuin en iets zoets, samen gebakken tot de randjes bruin worden. Om die bruine randjes maken mensen ruzie."),
            ("{0} stew", "Stoofpot met {0}"),
            ("Thick enough to stand a spoon in. Somebody in it still has a tail.", "Zo dik dat je lepel erin blijft staan. Iemand erin heeft nog een staart."),
            ("{0} glazed fish", "Geglaceerde vis met {0}"),
            ("Fish under a sauce of fruit. It sounds odd, and then the plate is empty.", "Vis onder een saus van fruit. Het klinkt vreemd, en dan is het bord leeg."),
            ("{0} feast", "Feestmaal met {0}"),
            ("A pumpkin with stew in it, a fish, and something sweet for after. You need a board to carry it.",
                "Een pompoen met stoofpot erin, een vis, en iets zoets voor erna. Je hebt een plank nodig om het te dragen."),
            ("From the garden", "Uit de tuin"),
            ("Sweet", "Zoet"),
            ("Caught", "Gevangen"),
            ("A pan wants a herb", "Er hoort een kruid in de pan"),
            ("Put something to eat in with it", "Doe er iets te eten bij"),
            ("The pan is full", "De pan is vol"),
            ("That does not go in a pan", "Dat hoort niet in een pan"),

            // what they do (Cooking/Model/Meals.cs)
            ("Quick feet", "Snelle voeten"),
            ("Otter's stroke", "Otterslag"),
            ("Fisher's luck", "Vissersgeluk"),
            ("Deep breath", "Lange adem"),
            ("Sure grip", "Vaste greep"),
            ("Strong arms", "Sterke armen"),
            ("Walk and run {0}% faster", "Je loopt en rent {0}% sneller"),
            ("Swim and dive {0}% faster", "Je zwemt en duikt {0}% sneller"),
            ("Fish come {0}% sooner, from farther off, and hold on longer", "Vissen komen {0}% eerder, van verder weg, en blijven langer hangen"),
            ("Your breath lasts {0}% longer under water", "Onder water houd je het {0}% langer vol"),
            ("Climbing takes {0}% less breath, and goes quicker", "Klimmen kost {0}% minder adem en gaat sneller"),
            ("Dig and row {0}% faster", "Je hakt en roeit {0}% sneller"),
            ("{0}: worn off", "{0}: uitgewerkt"),

            // at the fire (Cooking/CookingFeature.cs)
            ("Not in the water", "Niet in het water"),
            ("There is no fire here to cook at", "Er is hier geen vuur om op te koken"),
            ("You haven't got all of that any more", "Je hebt dat niet allemaal meer"),
            ("There's no room in your bag for so much of it. Eat some first", "Zoveel past er niet meer in je tas. Eet er eerst iets van"),
            ("You have none of that", "Dat heb je niet"),
            ("Not under water", "Niet onder water"),
            ("You're full of that. Let it wear off a little first", "Daar zit je vol van. Laat het eerst wat uitwerken"),
            ("The fire has gone out", "Het vuur is uitgegaan"),
            ("Cook", "Koken"),
            ("Cooking: {0}", "Op het vuur: {0}"),
            ("Take the pan off", "De pan eraf halen"),
            ("Eat it warm: {0}", "Eet het warm: {0}"),
            ("Eat it ({0})", "Opeten ({0})"),

            // the page (Cooking/CookingScreen.cs)
            ("Cooking", "Koken"),
            ("The herb says what a dish does. The more sorts of food go in with it, the stronger it is.", "Het kruid bepaalt wat een gerecht doet. Hoe meer soorten eten erbij, hoe sterker het werkt."),
            ("cook", "koken"),
            ("empty the pan", "de pan leegmaken"),
            ("A herb", "Een kruid"),
            ("In the pan", "In de pan"),
            ("None in your bag. Cabbages, pumpkins and beans stand in the fields, chanterelles in the woods.", "Niets in je tas. Kolen, pompoenen en bonen staan op de akkers, cantharellen in het bos."),
            ("None in your bag. Apples lie in the orchard, berries grow in the woods, honey stands by the hives.", "Niets in je tas. Appels liggen in de boomgaard, bessen groeien in het bos, honing staat bij de bijenkorven."),
            ("None in your bag. Catch a fish and keep it, or look for cockles on the beach.", "Niets in je tas. Vang een vis en houd hem, of zoek kokkels op het strand."),
            ("{0} in hand", "nog {0}"),
            ("1 helping", "1 portie"),
            ("{0} helpings", "{0} porties"),
            ("new to you", "nieuw voor jou"),
            ("Each helping lasts {0} minutes, and half as long again if you eat it by a fire.", "Elke portie werkt {0} minuten, en anderhalf keer zo lang als je hem bij een vuur eet."),
            ("One more sort of food in it would make it stronger.", "Met nog een soort eten erbij werkt het sterker."),
            ("You have none. {0} sells it in {1}, for {2} coins.", "Je hebt er geen. {0} verkoopt het in {1}, voor {2} munten."),
            ("You have none", "Je hebt er geen"),
            ("Put it on the fire", "Zet het op het vuur"),

            // the shops
            ("Gifts", "Cadeaus"),
            ("Herbs to cook with", "Kruiden om mee te koken"),
            ("Smell that? Picked this morning. One sprig of it, a fire and a fish, and you will not know yourself.", "Ruik je dat? Vanmorgen geplukt. Eén takje, een vuur en een vis, en je kent jezelf niet terug."),

            // the journal
            ("Something smells good", "Hier ruikt iets lekker"),
            ("Cooked a dish over a fire.", "Een gerecht gekookt boven een vuur."),
            ("Second helping", "Nog een portie"),
            ("Ate something you cooked, and felt it.", "Iets gegeten wat je zelf kookte, en het gevoeld."),
            ("A proper feast", "Een echt feestmaal"),
            ("Cooked all three sorts of food in one pan.", "Alle drie de soorten eten in één pan gekookt."),
            ("Knows their herbs", "Kent de kruiden"),
            ("Cooked with every herb the shops sell.", "Met elk kruid uit de winkels gekookt."),
        };
    }
}
