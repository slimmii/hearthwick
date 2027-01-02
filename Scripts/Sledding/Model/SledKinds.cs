// The races on the sled run (engine-free): who keeps it, who rides along, the three races and what they pay. Whoever goes down picks up a coin at every
// pair of flags they pass between, and a push with it; who is down first takes a purse on top, the second half of it. They are coins, never
// points. All three are open to everybody from the start, so friends can go down together whoever they are. A new race is an entry in All.
using System;
using System.Collections.Generic;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Sledding.Model
{
    /// <summary>A race down the run.</summary>
    /// <param name="Id">How saves, messages and the MCP call it.</param>
    /// <param name="Name">What it is called, and what there is to say about it (English, Loc.N).</param>
    /// <param name="Purse">What the first one down takes on top of their flags (coins); the second has half of it.</param>
    /// <param name="From">Where it starts: this share of the way down the run.</param>
    /// <param name="Apart">How far the flags are from each other along the run (metres).</param>
    /// <param name="Wide">How far off its middle they stand (metres), and half how wide the way between two of them is.</param>
    /// <param name="Skill">How well the two who ride along do it (1: as well as it can be done).</param>
    public sealed record SledKind(string Id, string Name, string About, int Purse, float From, float Apart, float Wide, float Gap, float Skill);

    /// <summary>A pair of flags: where along the run, how far to the right of its middle, half how wide the way between them is.</summary>
    public readonly record struct SledFlags(float S, float D, float Half);

    public static class SledKinds
    {
        /// <summary>Who keeps the run, and the two who ride along (nobody else in the world is called so).</summary>
        public const string Keeper = "Signe";
        public static readonly string[] Riders = { "Ansgar", "Liv" };

        public static readonly SledKind
            Mitten = new("mitten", Loc.N("The Mitten Run"), Loc.N("From halfway down. The flags are wide apart and there is time to look at the mountains."), 15, 0.46f, 46f, 1.6f, 2.3f, 0.36f),
            Fox = new("fox", Loc.N("The Fox Run"), Loc.N("All the way from the top, with the flags from one side to the other like a fox in the snow."), 30, 0f, 44f, 2.9f, 2f, 0.7f),
            Icicle = new("icicle", Loc.N("The Icicle Run"), Loc.N("From the top, narrow flags, and the two of them lie flat on their sleds all the way down."), 60, 0f, 36f, 3.4f, 1.6f, 0.91f);

        public static readonly SledKind[] All = { Mitten, Fox, Icicle };
        public static SledKind Get(string id) { foreach (var k in All) if (k.Id == id) return k; return null; }

        /// <summary>So many races of a kind a day are paid in full, the next ones half (as at the archery range). Noted in the bag as sold to
        /// nobody, under this name.</summary>
        public const int FullADay = 3;
        public const string Sold = "sledding";
        /// <summary>So many people start at once at most.</summary>
        public const int Most = 6;

        /// <summary>Where a race starts, along the run.</summary>
        public static float StartOf(SledKind k, SledRun r) => k.From <= 0f ? 0f : r.Gate(k.From);

        /// <summary>What a race pays (coins): the flags, and the purse by the place; so much of its kind raced today already.</summary>
        public static int Pays(SledKind k, int flags, int place, int before)
        {
            int n = Math.Clamp(flags, 0, 99) + (place == 1 ? k.Purse : place == 2 ? k.Purse / 2 : 0);
            return before < FullADay ? n : (n + 1) / 2;
        }

        /// <summary>Today's flags: the same in every game of a world, new ones every day. They swing from one side to the other, none stands just behind a ramp.</summary>
        public static List<SledFlags> Flags(SledKind k, SledRun run, int seed, int day)
        {
            var dice = new Random(unchecked(seed * 7919 + day * 104729 + k.Id.Length * 31 + k.Purse));
            var l = new List<SledFlags>();
            float side = dice.Next(2) == 0 ? 1f : -1f;
            for (float s = StartOf(k, run) + 42f; s < run.Length - 20f; s += k.Apart * (0.85f + 0.3f * (float)dice.NextDouble()))
            {
                float d = side * k.Wide * (0.55f + 0.45f * (float)dice.NextDouble());
                side = dice.NextDouble() < 0.8 ? -side : side;
                foreach (var r in run.Ramps) if (s > r.S - r.Length - 3f && s < r.S + 30f) { s = r.S + 30f; d *= 0.5f; }
                if (s > run.Leap - 6f && s < run.Leap + 36f) { s = run.Leap + 36f; d *= 0.5f; }
                if (s < run.Length - 12f) l.Add(new SledFlags(s, d, k.Gap));
            }
            return l;
        }
    }
}
