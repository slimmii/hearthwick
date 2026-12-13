// Dutch: the world and the caves (World/Storm.cs, World/Seats.cs, World/WorldDressing.cs, World/WorldLayout*.cs,
// Caves/CavesFeature.Chasm.cs).
namespace Hearthwick
{
    public static partial class Loc
    {
        static readonly (string, string)[] NlWorld =
        {
            // the storm at the world's end (World/Storm.cs)
            ("The mist closes in out here. Nobody swims further and comes back: turn round!", "De mist sluit zich hier om je heen. Niemand zwemt verder en komt terug: keer om!"),
            ("A storm is rising ahead: the world ends there. Nobody walks into it and comes back on their own feet!", "Verderop steekt een storm op: daar houdt de wereld op. Niemand loopt erin en komt op eigen benen terug!"),
            ("town", "het dorp"),
            ("You wake up in {0}. Somebody pulled you out of the sea and carried you here.", "Je wordt wakker in {0}. Iemand heeft je uit de zee gehaald en hierheen gedragen."),
            ("You wake up in {0}. Somebody found you in the storm and carried you here.", "Je wordt wakker in {0}. Iemand vond je in de storm en heeft je hierheen gedragen."),
            // seats and beds (World/Seats.cs)
            ("Get up", "Opstaan"),
            ("Sit down", "Gaan zitten"),
            ("Lie down in the bed", "In bed gaan liggen"),
            ("Lie down in the double bed", "In het tweepersoonsbed gaan liggen"),
            ("Sit on the chair", "Op de stoel gaan zitten"),
            ("Sit on the stool", "Op de kruk gaan zitten"),
            ("Sit on the bench", "Op de bank gaan zitten"),
            ("Sit on the log bench", "Op de boomstambank gaan zitten"),
            ("Sit on the log by the fire", "Op de boomstam bij het vuur gaan zitten"),
            ("Sit on the picnic bench", "Op de picknickbank gaan zitten"),
            ("Sit at the school desk", "In de schoolbank gaan zitten"),
            ("Lie down in the {0}", "Gaan liggen in: {0}"),
            ("Sit on the {0}", "Gaan zitten op: {0}"),
            // signposts (World/WorldDressing.cs)
            ("{0} Station  >", "Station {0}  >"),
            ("Welcome to\n{0}", "Welkom in\n{0}"),
            // the names of places (World/WorldLayout*.cs, RegionAt / ShowRegion)
            ("{0} Station", "Station {0}"),
            ("The {0} Coast", "De kust van {0}"),
            ("The Coast", "De kust"),
            ("The Sea", "De zee"),
            ("The Highlands", "De hooglanden"),
            ("Countryside", "Platteland"),
            ("The World's End", "Het einde van de wereld"),
            ("The Misty Deep", "De nevelige diepte"),
            ("The Frostlands", "De Vorstlanden"),
            ("The Mountains", "De bergen"),
            // the chasm (Caves/CavesFeature.Chasm.cs)
            ("the cave", "de grot"),
            ("You come to outside {0}, stiff and sore. Something big and furry must have carried you out of the chasm...", "Je komt bij voor {0}, stijf en beurs. Iets groots en harigs moet je uit de kloof hebben gedragen..."),
            // the bag and what is in it (Bag/), the Crystal of the Sea (Diving/SeaCrystalFeature.cs)
            ("Bag", "Tas"),
            ("{0}: in your bag ({1})", "{0}: in je tas ({1})"),
            ("Pick up", "Oppakken"),
            ("Take the crystal", "Het kristal pakken"),
            ("Crystal of the Sea", "Kristal van de Zee"),
            ("It is cool to the touch and never quite dry. Hold it to your ear and you hear waves. Hold it under water and it hums, as if it is waiting for something.", "Het voelt koel aan en wordt nooit helemaal droog. Houd het tegen je oor en je hoort golven. Houd het onder water en het zoemt, alsof het ergens op wacht."),
            ("Found on day {0}", "Gevonden op dag {0}"),
            ("Found on day {0}, {1}", "Gevonden op dag {0}, {1}"),
            ("Your bag is empty.\n\nWhat you find on your way goes in here. They say the sea keeps the best things for herself...", "Je tas is leeg.\n\nWat je onderweg vindt, gaat hierin. Ze zeggen dat de zee het mooiste voor zichzelf houdt..."),
            // the crystal's use (Bag/Model/Bag.cs, Diving/MermaidFeature.cs)
            ("In the sea, out of your depth: press {0} to become a mermaid, and again to turn back.", "In zee, waar je niet meer kunt staan: druk op {0} om een zeemeermin te worden, en nog eens om terug te veranderen."),
            ("Become a mermaid", "Zeemeermin worden"),
            ("Turn back", "Terug veranderen"),
            ("You need the Crystal of the Sea", "Je hebt het Kristal van de Zee nodig"),
            ("Only while swimming in the sea", "Alleen als je in zee zwemt"),
            ("It only wakes up in the sea", "Het wordt alleen wakker in zee"),
            ("The water is too shallow here", "Het water is hier te ondiep"),
            ("You are turning already", "Je bent al aan het veranderen"),
            // Nerissa and her shack on the beach (Shack/ShackFeature.cs)
            ("Nerissa's shack", "Het hutje van Nerissa"),
            ("The sea twinkles here", "Hier glinstert de zee"),
            ("Marked on your map: where Nerissa saw the sea twinkle", "Op je kaart gezet: waar Nerissa de zee zag glinsteren"),
            ("Look in the mirror", "In de spiegel kijken"),
            ("Choose your tail in the mirror", "Je staart kiezen in de spiegel"),
            ("Yoo-hoo! You there, with the dry feet! Come up here a moment.", "Joehoe! Jij daar, met die droge voeten! Kom eens even hier."),
            ("The sea has something for you, I'm sure of it. I just can't tell you where.", "De zee heeft iets voor je, dat weet ik zeker. Ik kan je alleen niet zeggen waar."),
            ("The sea has plans for you, I can tell. She keeps a crystal right off this beach, about {0} metres out. Where the water twinkles, dive. One good breath will do.", "De zee heeft plannen met jou, dat zie ik zo. Ze bewaart een kristal hier vlak voor het strand, zo'n {0} meter uit de kant. Waar het water glinstert, duik je. Eén goede teug lucht is genoeg."),
            ("The sea has plans for you, I can tell. She keeps a crystal down there: follow the beach west for about {0} metres. Where the water twinkles, dive. One good breath will do.", "De zee heeft plannen met jou, dat zie ik zo. Ze bewaart daar beneden een kristal: volg het strand zo'n {0} meter naar het westen. Waar het water glinstert, duik je. Eén goede teug lucht is genoeg."),
            ("The sea has plans for you, I can tell. She keeps a crystal down there: follow the beach east for about {0} metres. Where the water twinkles, dive. One good breath will do.", "De zee heeft plannen met jou, dat zie ik zo. Ze bewaart daar beneden een kristal: volg het strand zo'n {0} meter naar het oosten. Waar het water glinstert, duik je. Eén goede teug lucht is genoeg."),
            ("It's best seen at night. Or from a boat. Boats are fine things, as long as they stay the right way up.", "'s Nachts zie je het het best. Of vanuit een boot. Boten zijn prachtige dingen, zolang ze rechtop blijven."),
            ("Kick hard, go straight down, and don't stop to look at the fish. They love being looked at, they'll keep you for hours.", "Flink trappelen, recht naar beneden, en niet blijven hangen bij de vissen. Ze vinden het heerlijk als je kijkt, ze houden je uren bezig."),
            ("Me, fetch it? Oh no. It has to be found by someone with legs. Those are the rules. I didn't make them, my grandmother did.", "Ik, het halen? O nee. Het moet gevonden worden door iemand met benen. Dat zijn de regels. Ik heb ze niet bedacht, dat was mijn grootmoeder."),
            ("The tub? Oh, just... for my feet. They get so dry up here.", "De tobbe? O, dat is gewoon... voor mijn voeten. Die worden hier boven zo droog."),
            ("I've lived by the sea all my life. By it, in it. You know how people say that.", "Ik woon al mijn hele leven aan zee. Aan zee, in zee. Je weet hoe mensen dat zeggen."),
            ("If you swim out to the big drop, give my regards to the dolphins. They know who I am.", "Als je naar de grote afgrond zwemt, doe de dolfijnen dan de groeten. Ze weten wie ik ben."),
            ("There's a town's worth of old stones down there. My mother says the windows were lovely.", "Er ligt daar beneden een heel dorp aan oude stenen. Volgens mijn moeder waren de ramen prachtig."),
            ("Salt is so good for the scales. Scalp! I said scalp.", "Zout is zo goed voor je schubben. Je huid! Ik zei huid."),
            ("You can turn back whenever you like. Most people do. I did, for the sunsets.", "Je kunt altijd terug veranderen wanneer je wilt. De meesten doen dat. Ik ook, voor de zonsondergangen."),
            ("You found her! Listen. Swim out until your feet don't touch the bottom, and press {0}. Once more to turn back. And do look in my mirror first: you'll want to choose your tail.", "Je hebt het gevonden! Luister. Zwem tot je niet meer kunt staan en druk op {0}. Nog een keer om terug te veranderen. En kijk eerst even in mijn spiegel: je wilt vast je staart kiezen."),
            ("That one only shows what the sea sees. Bring me something of hers first, and look again.", "Die laat alleen zien wat de zee ziet. Breng me eerst iets van haar, en kijk dan nog eens."),
            ("Oh, that suits you! The tide will be jealous.", "O, wat staat dat je goed! Het tij wordt er jaloers van."),
        };
    }
}
