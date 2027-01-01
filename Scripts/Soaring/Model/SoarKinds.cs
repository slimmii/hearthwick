// The gliding contest on the highest summit (engine-free): who holds it, the flights one can challenge her to, and what they pay. Both leap off the
// same platform with the same racing wing, and whoever comes down the farthest from it has won. There are columns of rising air on the way
// (SoarAir.cs): who flies through more of them stays up longer. How well she flies is SoarRival.cs's, where it all stands SoarSpot.cs's.
// Distances are metres, prizes coins: there are no points. A new flight is an entry in All.
using System;
using Hearthwick.Core;

namespace Hearthwick.Soaring.Model
{
    /// <summary>A flight one can challenge her to.</summary>
    /// <param name="Id">How saves, messages and the MCP call it.</param>
    /// <param name="Name">What it is called, and what there is to say about it (English, Loc.N).</param>
    /// <param name="Purse">What the winner takes on top of what the metres are worth (coins).</param>
    /// <param name="Wide">How wide the columns of rising air are (their radius, metres).</param>
    /// <param name="Drift">How far they wander to either side (metres).</param>
    /// <param name="Share">How well she flies: what share of the farthest flight there is in that day's air she makes.</param>
    /// <param name="After">The flight one has to have won first, or null.</param>
    public sealed record SoarKind(string Id, string Name, string About, int Purse, float Wide, float Drift, float Share, string After);

    public static class SoarKinds
    {
        /// <summary>Who holds the contest (nobody else in the world is called so).</summary>
        public const string Keeper = "Falka";

        public static readonly SoarKind
            Gosling = new("gosling", Loc.N("The Gosling's Flight"), Loc.N("A friendly one. The rising air is wide and stays where it is, and she looks at the view more than at you."), 15, 14f, 0f, 0.78f, null),
            Falcon = new("falcon", Loc.N("The Falcon's Flight"), Loc.N("The columns are narrower and wander about, and she misses only a few."), 30, 11.5f, 16f, 0.84f, "gosling"),
            Eagle = new("eagle", Loc.N("The Eagle's Flight"), Loc.N("Thin, restless air, and she flies as well as she can. Hardly anybody has ever come down beyond her."), 60, 9.5f, 28f, 0.92f, "falcon");

        public static readonly SoarKind[] All = { Gosling, Falcon, Eagle };
        public static SoarKind Get(string id) { foreach (var k in All) if (k.Id == id) return k; return null; }

        /// <summary>So many flights of a kind a day are paid in full, the next ones half (as at the archery range). Noted in the bag as sold to
        /// nobody, under this name.</summary>
        public const int FullADay = 3;
        public const string Sold = "soaring";
        /// <summary>So many metres are worth a coin.</summary>
        public const int PerCoin = 100;
        /// <summary>Nobody comes farther than this in the world there is (metres): what is more is not believed.</summary>
        public const int MostMetres = 4000;

        /// <summary>What a flight pays (coins): the metres, and the purse for who won; so much of its kind flown today already.</summary>
        public static int Pays(SoarKind k, int metres, bool won, int before)
        {
            int n = Math.Clamp(metres, 0, MostMetres) / PerCoin + (won ? k.Purse : 0);
            return before < FullADay ? n : (n + 1) / 2;
        }
    }
}
