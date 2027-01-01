// What one shoots for at the archery range in the woods (engine-free): the bow and the arrows one buys there, the rounds one can shoot,
// and what a hit is worth. There are no points: every ring of the target is worth coins, and what an archer has hit is what they have. All
// of them shoot nine arrows, three at each distance; whoever has hit the most coins takes the purse on top. A new round is an entry in
// All; who shoots against one is ArcheryMatch.cs's, where it all stands ArcherySpot.cs's.
using System;
using Hearthwick.Core;

namespace Hearthwick.Archery.Model
{
    /// <summary>A round one can shoot.</summary>
    /// <param name="Id">How saves, messages and the MCP call it.</param>
    /// <param name="Name">What it is called, and what there is to say about it (English, Loc.N).</param>
    /// <param name="Purse">What the winner takes on top of what they hit (coins). 0: nothing is paid at all (practice).</param>
    /// <param name="Wind">How hard the wind blows at most (m/s, across the range).</param>
    /// <param name="Sway">How much the bow sways in the hand at its steadiest (radians).</param>
    /// <param name="Near">How well the others shoot: how far off the middle their arrows come (metres: so much, and so much more for every metre of distance).</param>
    /// <param name="After">The round one has to have won first, or null.</param>
    public sealed record ArcheryKind(string Id, string Name, string About, int Purse, float Wind, float Sway, float Near, float Far, string After);

    public static class ArcheryKinds
    {
        /// <summary>Who keeps the range, and who shoots there every day (nobody else in the world is called so).</summary>
        public const string Keeper = "Robyn";
        public static readonly string[] Rivals = { "Corwin", "Aldith" };

        /// <summary>A bow with the first sheaf of arrows; another sheaf; how many arrows that is (and how many a round takes).</summary>
        public const int SetCost = 90, SheafCost = 18, Sheaf = 9;

        public static readonly ArcheryKind
            Practice = new("practice", Loc.N("Practice round"), Loc.N("Nine arrows, no wind to speak of and nobody watching. It pays nothing."), 0, 0.5f, 0.0016f, 0f, 0f, null),
            Hazel = new("hazel", Loc.N("The Hazel Round"), Loc.N("A friendly round for a first bow. The wind is having a nap."), 10, 1f, 0.0018f, 0.15f, 0.0065f, null),
            Forest = new("forest", Loc.N("The Forest Round"), Loc.N("Now they are trying. Keep an eye on the pennant before you let go."), 25, 2.1f, 0.0026f, 0.1f, 0.0045f, "hazel"),
            Master = new("master", Loc.N("The Master's Round"), Loc.N("They hardly ever miss, and the wind hardly ever lies down."), 50, 3.2f, 0.0034f, 0.065f, 0.0028f, "forest");

        public static readonly ArcheryKind[] All = { Practice, Hazel, Forest, Master };
        public static ArcheryKind Get(string id) { foreach (var k in All) if (k.Id == id) return k; return null; }

        /// <summary>So many rounds of a kind a day are paid in full, the next ones half (as traders do: Trade/Model/Market.cs). Noted in the bag
        /// as sold to nobody, under this name.</summary>
        public const int FullADay = 3;
        public const string Sold = "archery";

        /// <summary>What a round pays whoever hit so much (coins), the winner or not, and the how manieth of its kind today it is (0: the first).</summary>
        public static int Pays(ArcheryKind k, int hit, bool won, int before)
        {
            if (k.Purse <= 0) return 0;
            int n = hit + (won ? k.Purse : 0);
            return before < FullADay ? n : (n + 1) / 2;
        }
    }

    /// <summary>The target: five rings, gold in the middle.</summary>
    public static class Target
    {
        /// <summary>Its radius (metres), and that of its gold; every ring is as wide.</summary>
        public const float R = 0.6f, Ring = R / Rings;
        public const int Rings = 5;
        /// <summary>What nine arrows in the gold are worth.</summary>
        public const int Most = Rings * ArcheryKinds.Sheaf;
        /// <summary>What a hit so far off the middle is worth, in coins: 5 in the gold, 4 red, 3 blue, 2 black, 1 white, 0 beside it. (A
        /// shaft that touches a line counts as over it.)</summary>
        public static int Worth(float off) => off > R + Shaft ? 0 : Math.Clamp(Rings - (int)MathF.Floor(MathF.Max(0f, off - Shaft) / Ring), 1, Rings);
        const float Shaft = 0.006f;
        public static readonly string[] Called = { Loc.N("Missed"), Loc.N("White"), Loc.N("Black"), Loc.N("Blue"), Loc.N("Red"), Loc.N("Gold!") };
    }
}
