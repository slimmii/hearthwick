// What records there are to be taken (engine-free): each has somebody who keeps it, a name and what it takes. A new one is an
// entry in All, a RecordRun of its own (Records/RecordRun.cs: what one does from the start to the end) and, when its keeper is
// not in Hearthwick, a place for them (RecordSpot.cs).
using Hearthwick.Core;

namespace Hearthwick.Records.Model
{
    /// <summary>One record: what is done as fast as one can, and who keeps the times.</summary>
    /// <param name="Id">How saves, messages and the MCP call it.</param>
    /// <param name="Keeper">Who keeps it (nobody else in the world is called so).</param>
    /// <param name="Name">What it is called (English, Loc.N).</param>
    /// <param name="Rules">What one has to do, a line each (English, Loc.N).</param>
    public sealed record RecordKind(string Id, string Keeper, string Name, string[] Rules);

    public static class RecordKinds
    {
        /// <summary>The noble steed lent for the tour of the towns.</summary>
        public const string Steed = "Argent";

        public static readonly RecordKind Towns = new("towns", "Osric", Loc.N("The Tour of the Towns"), new[]
        {
            Loc.N("Argent carries you: nobody rides the tour on a horse of their own."),
            Loc.N("Ride through the golden ring in every town, in whichever order you like."),
            Loc.N("Then come back to me: that is when the clock stops."),
            Loc.N("Get out of the saddle, for whatever reason, and the ride is over."),
        });

        public static readonly RecordKind[] All = { Towns };

        public static RecordKind Get(string id) { foreach (var k in All) if (k.Id == id) return k; return null; }
    }
}
