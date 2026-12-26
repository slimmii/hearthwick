// Dutch: chests to keep things in and furniture to show things off on (Storage/, the Showpieces shelf of build mode).
namespace Hearthwick
{
    public static partial class Loc
    {
        static readonly (string, string)[] NlStorage =
        {
            // the furniture (Building/Model/PropInfos.cs) and its shelf in build mode
            ("Showpieces", "Pronkstukken"),
            ("Trophy Board", "Trofeebord"),
            ("Show Plinth", "Pronkzuil"),
            ("Show Shelf", "Pronkplank"),
            ("Glass Case", "Glazen vitrine"),
            ("Treasure Cabinet", "Schattenkast"),
            ("Costs {0} coins", "Kost {0} munten"),
            ("For showing off the best things you found: put one up, walk up to it and press {0}. These are paid with your own coins ({1} in your purse), and you get them back if it goes.",
                "Om te pronken met het mooiste wat je vond: zet er een neer, loop ernaartoe en druk op {0}. Je betaalt ze met je eigen munten ({1} in je beurs), en die krijg je terug als het weggaat."),
            ("That costs {0} coins, and you have {1}", "Dat kost {0} munten, en je hebt er {1}"),
            ("There is something in the chest: take it out first", "Er zit nog iets in de kist: haal het er eerst uit"),
            // walking up to one (StorageFeature.cs)
            ("Open the {0}", "{0} openen"),
            ("Look at the {0}", "{0} bekijken"),
            ("Look at it", "Bekijken"),
            ("Put something on the {0}", "Iets tentoonstellen: {0}"),
            ("Put something on show", "Iets tentoonstellen"),
            ("{0}, shown by {1}", "{0}, van {1}"),
            ("{0} put something on show at {1}: {2}!", "{0} pronkt met iets in {1}: {2}!"),
            ("{0} coins are back in your purse", "{0} munten zijn terug in je beurs"),
            ("Back in your bag: {0}", "Terug in je tas: {0}"),
            // why not (Model/Stores.cs)
            ("Nothing can be kept there", "Daar kan niets in"),
            ("Nobody knows what that is", "Niemand weet wat dat is"),
            ("Something is on show there already", "Daar staat al iets"),
            ("There is no free place on it", "Er is geen plek meer vrij"),
            ("The chest is full", "De kist is vol"),
            ("It is not there any more", "Het is er niet meer"),
            ("That is somebody else's", "Dat is van iemand anders"),
            ("You have none of that", "Dat heb je niet"),
            // locks
            ("Somebody keeps things in the chest, and locked it", "Iemand bewaart spullen in de kist, en heeft hem op slot gedaan"),
            ("Only a chest takes a lock", "Alleen op een kist past een slot"),
            ("There is a lock on it already", "Er zit al een slot op"),
            ("That is not enough for a lock", "Dat is niet genoeg voor een slot"),
            ("There is no lock on it", "Er zit geen slot op"),
            ("That lock is somebody else's", "Dat slot is van iemand anders"),
            ("It is locked", "De kist is op slot"),
            ("You don't have the coins for a lock", "Je hebt niet genoeg munten voor een slot"),
            ("The {0} is locked by {1}", "{0}: op slot gedaan door {1}"),
            ("{0}, locked by you", "{0}, door jou op slot gedaan"),
            ("{0}, locked by {1}", "{0}, op slot gedaan door {1}"),
            ("{0} locked the chest", "{0} heeft de kist op slot gedaan"),
            ("It is locked. Only {0} can open it.", "De kist is op slot. Alleen {0} kan hem openen."),
            ("Buy a lock: {0} coins", "Slot kopen: {0} munten"),
            ("With a lock on it you can lock this chest, so that nobody else opens it. You get the coins back if the chest goes.", "Met een slot kun je deze kist afsluiten, zodat niemand anders hem opent. Je krijgt de munten terug als de kist weggaat."),
            ("Unlock", "Van het slot"),
            ("Lock the chest", "Op slot doen"),
            ("Locked: only you can open it", "Op slot: alleen jij kunt hem openen"),
            ("Not locked: anybody can open it", "Niet op slot: iedereen kan hem openen"),
            ("{0}'s lock", "Slot van {0}"),
            ("Click things to put them in or take them out. It is not locked: whoever comes by can open this chest.", "Klik op iets om het erin te doen of eruit te halen. De kist is niet op slot: iedereen die langskomt kan hem openen."),
            ("Click things to put them in or take them out. It is locked: nobody but you can open this chest.", "Klik op iets om het erin te doen of eruit te halen. De kist is op slot: alleen jij kunt hem openen."),
            ("{0} locked this chest. What is yours in it you can still take out.", "{0} heeft deze kist op slot gedaan. Wat van jou is kun je er nog uit halen."),
            // the page (StoreScreen.cs)
            ("In the chest", "In de kist"),
            ("On show, for everybody to see", "Te kijk, voor iedereen"),
            ("Free", "Vrij"),
            ("move one", "één verplaatsen"),
            ("Click things to put them in or take them out. Whoever comes by can open this chest.", "Klik op iets om het erin te doen of eruit te halen. Iedereen die langskomt kan deze kist openen."),
            ("Click something in your bag to show it off under your name. Only you can take it off again.", "Klik op iets in je tas om ermee te pronken, met je naam erbij. Alleen jij kunt het er weer afhalen."),
            ("Click to take it off", "Klik om het eraf te halen"),
            ("Your bag is empty: find something worth showing first.", "Je tas is leeg: vind eerst iets om mee te pronken."),
            ("Yours, since day {0}", "Van jou, sinds dag {0}"),
            ("From {0}, since day {1}", "Van {0}, sinds dag {1}"),
            // the journal (Journal/Model/JournalBook.cs)
            ("For all to see", "Voor iedereen te zien"),
            ("Put something you found on show in a house.", "Iets wat je vond tentoongesteld in een huis."),
        };
    }
}
