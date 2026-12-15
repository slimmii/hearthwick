// Dutch: what one finds and sells (Trade/: the day's finds, the traders and their page; Bag/Model/Bag.cs: the things).
namespace Hearthwick
{
    public static partial class Loc
    {
        static readonly (string, string)[] NlTrade =
        {
            // the things (Bag/Model/Bag.cs)
            ("Apple", "Appel"),
            ("A windfall from the old orchard, with one small bruise. Nothing grows on the trees up north, so they go quickly there.",
                "Een valappel uit de oude boomgaard, met één klein plekje. In het noorden groeit er niets aan de bomen, dus daar zijn ze zo weg."),
            ("Red cabbage", "Rode kool"),
            ("Firm, heavier than it looks, and plainly purple, whatever people call it. In the snow they make soup of it, and then more soup.",
                "Stevig, zwaarder dan hij eruitziet, en duidelijk paars, wat de mensen ook zeggen. In de sneeuw maken ze er soep van, en daarna nog meer soep."),
            ("Pumpkin", "Pompoen"),
            ("You need both arms for it. It keeps all winter, which is just what you want where it is always winter.",
                "Je hebt er allebei je armen voor nodig. Hij blijft de hele winter goed, en dat komt goed uit waar het altijd winter is."),
            ("Mother-of-pearl", "Parelmoer"),
            ("The inside of an oyster's shell. Tilt it and the colours swim about. Inland they make buttons and inlay of it.",
                "De binnenkant van een oesterschelp. Houd hem schuin en de kleuren zwemmen rond. In het binnenland maken ze er knopen en inlegwerk van."),
            ("Pearl", "Parel"),
            ("Round, white and quite pleased with itself. An oyster worked on it for years. A jeweller would give a good deal for it.",
                "Rond, wit en best tevreden met zichzelf. Een oester heeft er jaren aan gewerkt. Een juwelier geeft er heel wat voor."),
            // the bag (Bag/BagFeature.cs, BagScreen.cs)
            ("Your coins", "Je munten"),
            ("{0}: {1} of {2}", "{0}: {1} van {2}"),
            ("Worth {0} coins", "{0} munten waard"),
            ("Worth {0} coins, double to {1}", "{0} munten waard, het dubbele bij {1}"),
            // picking them up (Trade/HarvestFeature.cs)
            ("Pick the red cabbage", "De rode kool plukken"),
            ("Pick the pumpkin", "De pompoen plukken"),
            ("Pick up the apple", "De appel oprapen"),
            ("Open the oyster", "De oester openen"),
            ("You have no bag.", "Je hebt geen tas."),
            ("No more room in your bag for this: {0}", "Hiervan past er niets meer in je tas: {0}"),
            ("Someone was quicker.", "Iemand was je voor."),
            // the traders (Trade/Model/Market.cs, TradersFeature.cs)
            ("the grocer", "de groenteboer"),
            ("the jeweller", "de juwelier"),
            ("{0} in {1}", "{0} in {1}"),
            ("{0} by the cable car", "{0} bij de kabelbaan"),
            ("Sell to {0}", "Aan {0} verkopen"),
            ("Nothing grows up here but icicles. Bring me red cabbages, pumpkins, apples, anything fresh, and I'll pay you double.",
                "Hier groeien alleen ijspegels. Breng me rode kolen, pompoenen, appels, alles wat vers is, en ik betaal je het dubbele."),
            ("Everybody here wants something from the sea, and nobody here can swim. Bring me pearls and mother-of-pearl, and I'll pay you double.",
                "Iedereen hier wil iets uit de zee, en niemand hier kan zwemmen. Breng me parels en parelmoer, en ik betaal je het dubbele."),
            ("Mind the ice on your way out. And come back with more.", "Pas op voor het ijs als je gaat. En kom terug met meer."),
            ("Soup tonight! Proper soup, with things in it.", "Vanavond soep! Echte soep, met dingen erin."),
            ("You've no idea how long I've been looking at turnips.", "Je hebt geen idee hoelang ik al naar rapen zit te kijken."),
            ("A pleasure. I polish everything twice, so come back tomorrow.", "Graag gedaan. Ik poets alles twee keer, dus kom morgen maar terug."),
            ("And you simply held your breath? Remarkable.", "En je hield gewoon je adem in? Opmerkelijk."),
            ("Oh, look at that shine. I may keep one for myself.", "O, kijk eens hoe dat glanst. Misschien houd ik er zelf een."),
            // their page (Trade/TradeScreen.cs)
            ("There is nothing in your bag to sell.\n\nLook for what glints: in the fields round the towns, under the trees of the old orchard, on the seabed off the harbour.",
                "Er zit niets in je tas om te verkopen.\n\nLet op wat er glinstert: op de akkers rond de dorpen, onder de bomen van de oude boomgaard, op de zeebodem voor de haven."),
            ("Pays double today for:", "Betaalt vandaag dubbel voor:"),
            ("{0} more", "nog {0}"),
            ("enough", "genoeg"),
            ("double", "dubbel"),
            ("half", "half"),
            ("{0} wants this, and pays double for {1} more today.", "{0} wil dit graag, en betaalt vandaag voor nog {1} het dubbele."),
            ("{0} has enough for today. Tomorrow it fetches double again.", "{0} heeft genoeg voor vandaag. Morgen brengt het weer het dubbele op."),
            ("There is plenty of this round here, so it fetches half.", "Hiervan is hier genoeg, dus het brengt de helft op."),
            ("The usual price.", "De gewone prijs."),
            ("Sell one: {0} coins", "Eén verkopen: {0} munten"),
            ("Sell all {0}: {1} coins", "Alle {0} verkopen: {1} munten"),
            ("sell one", "één verkopen"),
            ("sell them all", "allemaal verkopen"),
            // the map (UI/MapFeature.cs) and the plots (World/Plots.cs)
            ("Traders: wagons", "Handelaars: wagens"),
            ("Too close to a trader's wagon", "Te dicht bij de wagen van een handelaar"),
        };
    }
}
