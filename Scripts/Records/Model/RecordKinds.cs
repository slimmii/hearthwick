// What records there are to be taken (engine-free): each has somebody who keeps it, a name and what it takes. The record keeper in Hearthwick has
// the races on his steed: one from his place to every other town (out through the ring there, which ends it), and the big one, the
// tour of them all and back. They follow from the world (Of), so a world with more towns has more races. Whoever rode every one of them has
// the prize horse (Horses/HorsesFeature.Prize.cs). A new record of another sort is an entry in Of, a RecordRun of its own
// (Records/RecordRun.cs: what one does from the start to the end) and, when its keeper is not in Hearthwick, a place for them (RecordSpot.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Records.Model
{
    /// <summary>One record: what is done as fast as one can, and who keeps the times.</summary>
    /// <param name="Id">How saves, messages and the MCP call it.</param>
    /// <param name="Keeper">Who keeps it (nobody else in the world is called so).</param>
    /// <param name="Name">What it is called (English, Loc.N; {0} is the town).</param>
    /// <param name="Rules">What one has to do, a line each (English, Loc.N; {0} is the town).</param>
    public sealed record RecordKind(string Id, string Keeper, string Name, string[] Rules)
    {
        /// <summary>The ring a race to one town ends at, or null: through them all, and back.</summary>
        public TownRing To { get; init; }
        public string Town => To?.Town.Name;
        /// <summary>The shortest way there is, as the crow flies (metres; 0: not known).</summary>
        public float Metres { get; init; }

        /// <summary>What the keeper pays (coins): for every ride that comes to its end, for being faster than ever, and for the record.
        /// The tour pays about what a bagful of finds is worth, a race by how far it is: riding earns a living, it does not make rich.</summary>
        public int ForFinish { get; init; } = 100;
        public int ForBetter { get; init; } = 50;
        public int ForRecord { get; init; } = 150;
        public int Coins(RecordResult r) => ForFinish + (r.Better ? ForBetter : 0) + (r.Record ? ForRecord : 0);

        /// <summary>Its name as it is shown, and in English (what agents and the MCP read).</summary>
        public string Title => Town == null ? Loc.T(Name) : Loc.F(Name, Town);
        public string English => Town == null ? Name : string.Format(Name, Town);
        public string Rule(int i) => Town == null ? Loc.T(Rules[i]) : Loc.F(Rules[i], Town);
    }

    public static class RecordKinds
    {
        /// <summary>The noble steed lent for the races.</summary>
        public const string Steed = "Argent";
        /// <summary>The horse whoever rode every race has for good (till they call it something else).</summary>
        public const string Prize = "Oriel";

        /// <summary>The big race.</summary>
        public static readonly RecordKind Towns = new("towns", "Osric", Loc.N("The Tour of the Towns"), new[]
        {
            Loc.N("Argent carries you: nobody rides the tour on a horse of their own."),
            Loc.N("Ride through the golden ring in every town, in whichever order you like."),
            Loc.N("Then come back to me: that is when the clock stops."),
            Loc.N("Get out of the saddle, for whatever reason, and the ride is over."),
        });

        static readonly string raceName = Loc.N("The Race to {0}");
        static readonly string[] raceRules =
        {
            Loc.N("Argent carries you from here to {0}, by whichever way you think is quickest."),
            Loc.N("The golden ring in {0} is the finish: the clock stops as you ride through it."),
            Loc.N("Then bring him back to me, or get off: he finds his own way home."),
            Loc.N("Get out of the saddle before the ring, for whatever reason, and the ride is over."),
        };

        /// <summary>The race from the keeper's place to one town.</summary>
        static RecordKind Race(TownRing ring, P2 from)
        {
            float m = (ring.At - from).Length;
            int pay = Math.Clamp((int)MathF.Round(m / 150f) * 5, 10, 50);
            return new RecordKind("to_" + ring.Town.Id, Towns.Keeper, raceName, raceRules) { To = ring, Metres = m, ForFinish = pay, ForBetter = pay / 2, ForRecord = pay * 3 / 2 };
        }

        static RecordKind[] cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The records of the world being played: the races, the shortest first, and the tour.</summary>
        public static IReadOnlyList<RecordKind> Of(Heightfield hf)
        {
            if (cached != null && cachedSeed == WorldLayout.Seed) return cached;
            var all = new List<RecordKind>();
            if (RecordSpot.Get(hf) is { } spot)
            {
                var rings = TownRings.Get(hf);
                all.AddRange(rings.Where(r => r.Town != WorldLayout.Hearthwick).Select(r => Race(r, spot.Finish)).OrderBy(k => k.Metres));
                all.Add(Towns with { Metres = TownRings.Shortest(spot.Finish, rings) });
            }
            cached = all.ToArray();
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static RecordKind Get(Heightfield hf, string id) { foreach (var k in Of(hf)) if (k.Id == id) return k; return null; }

        /// <summary>So many of them has somebody come to the end of.</summary>
        public static int Ridden(IReadOnlyList<RecordKind> all, RecordBook book, string key)
        {
            int n = 0;
            if (key != null) foreach (var k in all) if (book.Of(k.Id, key, out _) != null) n++;
            return n;
        }

        /// <summary>Can it have been ridden in so many hundredths of a second?</summary>
        public static bool Possible(RecordKind k, int hundredths) => k.Metres > 0f && TownRide.Possible(hundredths, k.Metres);
    }
}
