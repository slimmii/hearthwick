// Dutch: the rune stones (Runestones/: the runes' meanings, where their stones stand and what they say; touching one;
// the journal's chapter of runes, its deeds; the map). The runes' own names are the same in every language.
namespace Hearthwick
{
    public static partial class Loc
    {
        static readonly (string, string)[] NlRunes =
        {
            // what the runes mean, where their stones stand (after "zoek" in the journal, and in the middle of a sentence
            // when a stone hums toward the next), and what each says (Runestones/Model/Runes.cs)
            ("Hearth", "Haard"),
            ("not far from Hearthwick", "niet ver van Hearthwick"),
            ("Whoever comes home is warm.", "Wie thuiskomt, heeft het warm."),
            ("Wind", "Wind"),
            ("on a bare hilltop in the valley", "op een kale heuveltop in het dal"),
            ("It carries every word said up here.", "Hij draagt elk woord mee dat hier boven gezegd wordt."),
            ("Root", "Wortel"),
            ("deep in a wood", "diep in een bos"),
            ("What stands tall holds on below.", "Wat hoog staat, houdt zich vast van onderen."),
            ("Stream", "Stroom"),
            ("on a riverbank", "aan een rivieroever"),
            ("Always going, never gone.", "Altijd op weg, nooit weg."),
            ("Still Water", "Stil water"),
            ("on the shore of Mirror Lake", "aan de oever van Mirror Lake"),
            ("Look in, and it looks back.", "Kijk erin, en het kijkt terug."),
            ("Lookout", "Uitkijk"),
            ("high over the sea", "hoog boven de zee"),
            ("Every sail is seen from here.", "Van hieruit zie je elk zeil."),
            ("Tide", "Getij"),
            ("on a beach", "op een strand"),
            ("It comes back, every time.", "Het komt terug, elke keer weer."),
            ("Path", "Pad"),
            ("by a lonely road, far from any town", "aan een eenzame weg, ver van elk dorp"),
            ("Every road goes two ways.", "Elke weg gaat twee kanten op."),
            ("Harvest", "Oogst"),
            ("at the edge of the fields", "aan de rand van de akkers"),
            ("What is sown is reaped.", "Wat gezaaid wordt, wordt geoogst."),
            ("Rime", "Rijp"),
            ("out in the snows of the north", "ver weg in de sneeuw van het noorden"),
            ("Even the cold has its flowers.", "Zelfs de kou heeft zijn bloemen."),
            ("Pine", "Den"),
            ("in a snowy wood of the north", "in een besneeuwd bos in het noorden"),
            ("Green under the snow.", "Groen onder de sneeuw."),
            ("Rock", "Rots"),
            ("up on the mountains' shelf, over the wall of rock", "boven op de richel van de bergen, over de rotswand"),
            ("Patient as stone.", "Geduldig als steen."),
            ("Peak", "Top"),
            ("on a summit, by its cairn", "op een bergtop, bij de steenhoop"),
            ("Closer to the sky.", "Dichter bij de hemel."),
            ("Ridge", "Kam"),
            ("on the mountains along the valley's side", "op de bergen langs de flank van het dal"),
            ("The valley's shoulder.", "De schouder van het dal."),
            ("Hollow", "Holte"),
            ("in a cave under the mountains", "in een grot onder de bergen"),
            ("The dark keeps what the light forgets.", "Het donker bewaart wat het licht vergeet."),
            ("Deep", "Diepte"),
            ("on the bottom of the sea", "op de bodem van de zee"),
            ("The further down, the stiller.", "Hoe dieper, hoe stiller."),

            // touching a stone (Runestones/RuneStonesFeature.cs)
            ("Touch the rune stone", "De runensteen aanraken"),
            ("Touch the rune stone again", "De runensteen nog eens aanraken"),
            ("It is not there", "Die is er niet"),
            ("The rune is waking", "De rune ontwaakt"),
            ("Not now", "Nu niet"),
            ("{0}, the rune of {1}: \"{2}\"", "{0}, de rune van {1}: \"{2}\""),
            ("The stone hums toward another one, {0}. It is on your map.", "De steen bromt naar een andere toe, {0}. Die staat op je kaart."),
            ("Every rune in the land is awake.", "Elke rune in het land is wakker."),

            // the journal (Journal/JournalScreen.cs, Journal/Model/JournalBook.cs)
            ("Runes", "Runen"),
            ("{0} of {1} woken", "{0} van {1} gewekt"),
            ("(every stone I wake hums toward another)", "(elke steen die ik wek, bromt naar een andere)"),
            ("(it is on my map)", "(hij staat op mijn kaart)"),
            ("the rune of {0}", "de rune van {0}"),
            ("woke it on day {0}", "gewekt op dag {0}"),
            ("a rune woke!", "een rune ontwaakt!"),
            ("Hand on the stone", "Hand op de steen"),
            ("Woke the rune of a standing stone.", "De rune van een staande steen gewekt."),
            ("Half the runes", "De helft van de runen"),
            ("Woke eight runes, stone by stone.", "Acht runen gewekt, steen voor steen."),
            ("Every stone awake", "Elke steen wakker"),
            ("Woke the rune of every standing stone in the land.", "De rune van elke staande steen in het land gewekt."),

            // the map and the plots (UI/MapFeature.cs, World/Plots.cs)
            ("Rune stones: standing stones", "Runenstenen: staande stenen"),
            ("A rune stone somewhere here: ?", "Ergens hier een runensteen: ?"),
            ("Too close to a rune stone", "Te dicht bij een runensteen"),
        };
    }
}
