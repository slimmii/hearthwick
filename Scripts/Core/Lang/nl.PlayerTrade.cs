// Dutch: trading with another player (PlayerTrade/: the trade window, what it says, why one cannot trade now).
namespace Hearthwick
{
    public static partial class Loc
    {
        static readonly (string, string)[] NlPlayerTrade =
        {
            // asking (PlayerTradeFeature.cs)
            ("Trade with {0}", "Ruilen met {0}"),
            ("Trade things", "Dingen ruilen"),
            ("Trading is for playing with others", "Ruilen doe je als je met anderen speelt"),
            ("Get down first", "Stap eerst af"),
            ("Not in the water", "Niet in het water"),
            ("Your hands are full", "Je handen zijn vol"),
            ("Wind in your line first", "Haal eerst je lijn binnen"),
            ("You are trading already", "Je bent al aan het ruilen"),
            ("Waiting for an answer", "Even wachten op antwoord"),
            ("Go up to {0} first", "Loop eerst naar {0} toe"),
            ("{0} is busy just now", "{0} heeft het nu even druk"),
            ("{0} is not here", "{0} is er niet"),
            ("{0} would like to trade with you", "{0} wil met je ruilen"),
            ("{0} opened a trade with you", "{0} wil met je ruilen"),
            ("{0} closed the trade", "{0} heeft het ruilen afgebroken"),
            ("You and {0} are too far apart to trade", "Jij en {0} staan te ver uit elkaar om te ruilen"),
            ("{0} left the game", "{0} heeft het spel verlaten"),
            ("Traded with {0}", "Geruild met {0}"),
            ("Traded with {0}: you got {1}", "Geruild met {0}: je kreeg {1}"),
            ("{0} coins", "{0} munten"),
            ("the coins", "de munten"),
            // putting things in, agreeing
            ("Not trading", "Je bent niet aan het ruilen"),
            ("No such thing", "Dat bestaat niet"),
            ("That stays with whoever found it", "Dat blijft bij wie het gevonden heeft"),
            ("That is all you have of it", "Meer heb je er niet van"),
            ("Six kinds of things at most", "Hooguit zes soorten dingen"),
            ("Nothing to trade yet", "Er is nog niets om te ruilen"),
            ("You no longer have {1}", "Je hebt geen {1} meer"),
            ("{0} offers something your game does not know", "{0} biedt iets aan dat jouw spel niet kent"),
            ("No room in your bag for {1}", "Geen plek in je tas voor {1}"),
            ("One moment...", "Een ogenblikje..."),
            // the window (TradeWindow.cs)
            ("Trading with {0}", "Ruilen met {0}"),
            ("Your bag", "Je tas"),
            ("You give", "Jij geeft"),
            ("{0} gives", "{0} geeft"),
            ("Coins you give", "Munten die je geeft"),
            ("Worth about {0} coins", "Zo'n {0} munten waard"),
            ("You agreed", "Jij bent akkoord"),
            ("{0} agreed", "{0} is akkoord"),
            ("Not agreed yet", "Nog niet akkoord"),
            ("Agree", "Akkoord"),
            ("Agreed: waiting for {0}", "Akkoord: wachten op {0}"),
            ("Click to take your agreement back", "Klik om je akkoord terug te nemen"),
            ("You agreed. Once {0} agrees too, the things change hands.", "Je bent akkoord. Zodra {0} ook akkoord is, wisselen de dingen van eigenaar."),
            ("{0} agreed to this trade. Agree too, and the things change hands.", "{0} is akkoord met deze ruil. Ga ook akkoord, en de dingen wisselen van eigenaar."),
            ("Click what you would give in your bag. Whatever either of you changes, you both agree again.",
                "Klik in je tas op wat je wilt geven. Wat een van jullie ook verandert, jullie gaan allebei opnieuw akkoord."),
            ("Happy with it? Agree, and once {0} agrees too, the things change hands.", "Tevreden? Ga akkoord, en zodra {0} ook akkoord is, wisselen de dingen van eigenaar."),
            ("Nothing yet: click something in your bag.", "Nog niets: klik op iets in je tas."),
            ("Nothing yet.", "Nog niets."),
            ("Close", "Sluiten"),
            ("Click", "Klik"),
            ("Right-click", "Rechtsklik"),
            ("put one in", "één erbij"),
            ("all of it", "alles"),
            ("take one out", "één eraf"),
            ("agree", "akkoord"),
            // the deed (Journal/Model/JournalBook.cs)
            ("A fair swap", "Een eerlijke ruil"),
            ("Traded things with another player.", "Dingen geruild met een andere speler."),
        };
    }
}
