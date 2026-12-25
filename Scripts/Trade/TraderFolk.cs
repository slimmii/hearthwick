// What each trader (Model/Market.cs) looks like and says: one entry per trader. Nerissa's looks are her own
// (Shack/ShackFeature.cs); what she says when someone sells to her is here.
using System.Collections.Generic;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Trade.Model;

namespace Hearthwick.Trade
{
    /// <summary>Hungry: said to whoever comes with nothing to sell. Thanks: after a sale, in turn. Plea: on the
    /// notice boards, when they pay triple for something (whatever it is). (English, Loc.N.)</summary>
    public sealed record TraderFolk(Appearance Looks, string Hungry, string[] Thanks, string Plea = null)
    {
        public static TraderFolk Of(string trader) => all.TryGetValue(trader, out var f) ? f : all[Market.Grocer];

        static readonly Dictionary<string, TraderFolk> all = new()
        {
            [Market.Grocer] = new(new()
            {
                Name = "Pomona", Skin = 1, Hair = "bun", HairColor = 6, Eyes = "happy", Brows = "soft", Mouth = "grin", Nose = "round", Blush = true,
                Outfit = "apron", OutfitColor = 4, OutfitColor2 = 11, PantsColor = 13, ShoeColor = 13, Hat = "none", Extra = "scarf", ExtraColor = 0, Height = 0.98f, Build = 1.16f,
            }, Loc.N("Nothing grows up here but icicles. Bring me red cabbages, pumpkins, apples, anything fresh, and I'll pay you double."), new[]
            {
                Loc.N("Soup tonight! Proper soup, with things in it."), Loc.N("Mind the ice on your way out. And come back with more."), Loc.N("You've no idea how long I've been looking at turnips."),
            }, Loc.N("A whole street of hungry people is looking at me, and all I have to look back with is a turnip. Please hurry.")),
            [Market.Jeweller] = new(new()
            {
                Name = "Opaline", Skin = 4, Hair = "curly", HairColor = 0, Eyes = "lashes", EyeColor = 4, Brows = "arched", Mouth = "smile", Nose = "button", Blush = false,
                Outfit = "noble", OutfitColor = 7, OutfitColor2 = 2, PantsColor = 15, ShoeColor = 13, Hat = "beret", HatColor = 7, Extra = "glasses", ExtraColor = 2, Height = 1.05f, Build = 0.92f,
            }, Loc.N("Everybody here wants something from the sea, and nobody here can swim. Bring me pearls and mother-of-pearl, and I'll pay you double."), new[]
            {
                Loc.N("Oh, look at that shine. I may keep one for myself."), Loc.N("A pleasure. I polish everything twice, so come back tomorrow."), Loc.N("And you simply held your breath? Remarkable."),
            }, Loc.N("There is a wedding on Saturday, and I said yes before I looked in the drawer. The drawer is empty. The bride does not know yet.")),
            [Market.Innkeeper] = new(new()
            {
                Name = "Hopkin", Skin = 1, Hair = "tonsure", HairColor = 2, Eyes = "dots", Brows = "thick", Mouth = "moustache", Nose = "round", Blush = true,
                Outfit = "apron", OutfitColor = 0, OutfitColor2 = 10, PantsColor = 13, ShoeColor = 13, Hat = "none", Extra = "none", Height = 0.96f, Build = 1.2f,
            }, Loc.N("It's turnip stew again tonight, and the guests have noticed. Bring me cockles, winterberries or a good sea fish, and I'll pay you double."), new[]
            {
                Loc.N("That goes on the board tonight. In capital letters."), Loc.N("My guests will be delighted. Both of them."), Loc.N("If anybody asks, I caught it myself."),
            }, Loc.N("Twelve guests tonight, and I promised them something special. I have nothing special. Help!")),
            [Market.Merchant] = new(new()
            {
                Name = "Halyard", Skin = 5, Hair = "braid", HairColor = 0, Eyes = "ovals", EyeColor = 3, Brows = "arched", Mouth = "smirk", Nose = "long", Blush = false,
                Outfit = "vest", OutfitColor = 6, OutfitColor2 = 11, PantsColor = 10, ShoeColor = 13, Hat = "feathercap", HatColor = 6, Extra = "satchel", ExtraColor = 12, Height = 1.06f, Build = 1f,
            }, Loc.N("I sail when the hold is full, and it isn't. Chanterelles, glow crystals, fish from cold water: for what the sea doesn't have, I pay double."), new[]
            {
                Loc.N("Stowed and tied down. One of these days that ship will really sail."), Loc.N("I know a harbour where they've never seen one of these."), Loc.N("Fair winds! I'd wave, but I'm holding a rope."),
            }, Loc.N("A captain I owe a favour sails with the tide, and won't sail without this. I'll pay anything. Well, triple.")),
            [Market.Apothecary] = new(new()
            {
                Name = "Comfrey", Skin = 0, Hair = "bob", HairColor = 7, Eyes = "round", EyeColor = 2, Brows = "worried", Mouth = "smile", Nose = "button", Blush = true,
                Outfit = "robe", OutfitColor = 4, OutfitColor2 = 10, PantsColor = 13, ShoeColor = 13, Hat = "flowers", HatColor = 8, Extra = "glasses", ExtraColor = 3, Height = 0.97f, Build = 0.94f,
            }, Loc.N("Half the town has a cough, and the other half has the last of my lavender. Bring me more, or blackberries, or edelweiss if you dare to climb, and I'll pay you double."), new[]
            {
                Loc.N("This goes into the good jar."), Loc.N("Twice a day, before meals. Sorry. Habit."), Loc.N("You look a little pale. All that walking! Sit down for a moment. No? Off you go, then."),
            }, Loc.N("I have used up the last of it, and now there is a queue. Don't run with it, please. But do hurry.")),
            // (Dwarves/MineFeature.Folk.cs)
            [Market.Provisioner] = new(new()
            {
                Name = "Kaupi", Kin = "dwarf_m", Trade = "brewer", Beard = "spade", Skin = 0, HairColor = 2, EyeColor = 1, Eyes = "ovals", Mouth = "smile", Nose = "none", Blush = true,
                OutfitColor = 5, OutfitColor2 = 1, PantsColor = 10, ShoeColor = 12, Hat = "none", Extra = "none", Outfit = "tunic", Hair = "bob", Height = 0.97f, Build = 1f, HeadSize = 1f,
            }, Loc.N("Gems? We sweep those up. What I can't get for love or gold is honey, pumpkins, blackberries, cockles, a fresh mackerel. Bring me something from under the sky, and I'll pay you double."), new[]
            {
                Loc.N("Smell that! That's weather, that is."), Loc.N("It'll be gone before the second hammer. Everything from up there is."), Loc.N("And it just grows? By itself? Upwards?"),
            }),
            [Market.Nerissa] = new(null, Loc.N("You come from up there, where the trees are. Apples! Honey! Nothing like that ever drifts by. Past my window, I mean. I'd pay you double."), new[]
            {
                Loc.N("It crunches! Nothing at home ever crunches."), Loc.N("Keep the coins, I've plenty. You'd be surprised what people drop overboard."), Loc.N("And this just lies about, up there? And nobody minds?"),
            }),
        };
    }
}
