// The fish of the valley (engine-free: the game, the journal's drawings and the tests share it). A species says where it
// lives (which waters, the green valley or the snowy north), when it is about, how big it grows and what it looks like:
// the same few numbers shape its mesh (Fishing/FishMeshes.cs) and its sketch in the journal (Journal/Doodles.cs).
// A new fish: add one to FishKinds.All.
using System;
using System.Collections.Generic;
using Hearthwick.Core;

namespace Hearthwick.Fishing
{
    /// <summary>The kinds of water a fish lives in.</summary>
    [Flags]
    public enum Waters { None = 0, Pond = 1, Lake = 2, River = 4, Sea = 8 }

    /// <summary>The times of day a fish is about: dawn 5..8, day 8..18, dusk 18..21, night 21..5.</summary>
    [Flags]
    public enum Times { None = 0, Dawn = 1, Day = 2, Dusk = 4, Night = 8, Light = Dawn | Day | Dusk, Any = 15 }

    /// <summary>Where a fish lives: anywhere, only in the green valley's waters, only in the snowy north's.</summary>
    public enum Climate { Any, Green, Snow }

    public enum FishMarks { Plain, Bars, Spots, Line }

    public sealed class FishSpecies : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        /// <summary>What the journal says about it.</summary>
        public string Note = "";
        public Waters Waters;
        public Climate Climate;
        public Times Times = Times.Any;
        /// <summary>The smallest and the biggest it is ever caught (centimetres).</summary>
        public float MinCm, MaxCm;
        /// <summary>How common it is where it lives (against the others there).</summary>
        public float Weight = 1f;
        /// <summary>What a trader pays for one, in coins (Bag/Model/Bag.cs, Trade/Model/Market.cs). Sitting by the water is
        /// no way to get rich: a bagful of one kind is worth about what a bagful of anything else is.</summary>
        public int Price = 5;

        // ---- its looks, as fractions of its length
        /// <summary>How deep the body is, and how wide.</summary>
        public float Deep = 0.26f, Wide = 0.12f;
        /// <summary>The tail: 0 a round paddle .. 1 deeply forked.</summary>
        public float Fork = 0.5f;
        /// <summary>The fin on its back: how high (as a fraction of the body's depth).</summary>
        public float Sail = 0.35f;
        public bool Whiskers;
        /// <summary>Colours (#rrggbb): the back, the flanks, the belly, the fins, and the marks on it.</summary>
        public string Back, Side, Belly, Fins, Mark = "#333333";
        public FishMarks Marks;
        /// <summary>Its marks glow in the dark (one sees them from the bank at night).</summary>
        public bool Glows;

        /// <summary>A really big one of its kind (the top fifth of what it grows to).</summary>
        public bool Whopper(float cm) => cm >= MinCm + (MaxCm - MinCm) * 0.8f;

        /// <summary>Where one looks for it, in the journal's words ("in rivers, at dusk"): English (for MCP and agents).</summary>
        public string Where => WhereIn(s => s);

        /// <summary>Where one looks for it, each piece passed through tr (Loc.T for the journal's pages).</summary>
        public string WhereIn(Func<string, string> tr)
        {
            var w = new List<string>();
            if ((Waters & Waters.Pond) != 0) w.Add(tr(Loc.N("ponds")));
            if ((Waters & Waters.Lake) != 0) w.Add(tr(Loc.N("the lake")));
            if ((Waters & Waters.River) != 0) w.Add(tr(Loc.N("rivers")));
            if ((Waters & Waters.Sea) != 0) w.Add(tr(Loc.N("the sea")));
            string s = w.Count == 0 ? tr(Loc.N("the water")) : w.Count == 1 ? w[0]
                : string.Format(tr(Loc.N("{0} and {1}")), string.Join(", ", w.GetRange(0, w.Count - 1)), w[^1]);
            s = string.Format(tr(Loc.N("in {0}")), s);
            if (Climate == Climate.Snow) s += tr(Loc.N(", up north"));
            s += Times switch
            {
                Times.Any => "",
                Times.Light => tr(Loc.N(", by day")),
                Times.Day => tr(Loc.N(", by day")),
                Times.Night => tr(Loc.N(", at night")),
                Times.Dusk | Times.Night => tr(Loc.N(", after dusk")),
                Times.Dawn | Times.Dusk => tr(Loc.N(", at dawn and dusk")),
                _ => "",
            };
            return s;
        }
    }

    public static class FishKinds
    {
        public static readonly Registry<FishSpecies> All = new();

        static FishKinds()
        {
            const Waters P = Waters.Pond, L = Waters.Lake, R = Waters.River, S = Waters.Sea;
            // ---- ponds and the lake
            All.Add(new FishSpecies
            {
                Id = "minnow", Name = Loc.N("Minnow"), Note = Loc.N("Tiny and quick. Never alone."), Waters = P | L | R, MinCm = 5, MaxCm = 9, Weight = 9, Price = 2,
                Deep = 0.2f, Wide = 0.11f, Fork = 0.5f, Sail = 0.3f, Back = "#5d6b4a", Side = "#b9c2a8", Belly = "#eef0e4", Fins = "#9aa58a", Mark = "#3d4a34", Marks = FishMarks.Line,
            });
            All.Add(new FishSpecies
            {
                Id = "goldfish", Name = Loc.N("Goldfish"), Note = Loc.N("Somebody's pet once, I think."), Waters = P, Climate = Climate.Green, Times = Times.Light, MinCm = 8, MaxCm = 16, Weight = 6, Price = 4,
                Deep = 0.4f, Wide = 0.16f, Fork = 0.65f, Sail = 0.45f, Back = "#e8702a", Side = "#f59a3c", Belly = "#fbd6a0", Fins = "#f7b267",
            });
            All.Add(new FishSpecies
            {
                Id = "carp", Name = Loc.N("Carp"), Note = Loc.N("Old, fat and in no hurry."), Waters = P | L, Climate = Climate.Green, MinCm = 30, MaxCm = 70, Weight = 4, Price = 8,
                Deep = 0.34f, Wide = 0.15f, Fork = 0.35f, Sail = 0.35f, Whiskers = true, Back = "#7a6a3a", Side = "#c9a94e", Belly = "#f0e2b0", Fins = "#b0703a",
            });
            All.Add(new FishSpecies
            {
                Id = "perch", Name = Loc.N("Perch"), Note = Loc.N("Striped like a little tiger."), Waters = L | R, Climate = Climate.Green, Times = Times.Light, MinCm = 15, MaxCm = 35, Weight = 7, Price = 5,
                Deep = 0.3f, Wide = 0.12f, Fork = 0.3f, Sail = 0.55f, Back = "#5a7040", Side = "#a8b85a", Belly = "#f1eecf", Fins = "#e0553a", Mark = "#2f3a2a", Marks = FishMarks.Bars,
            });
            All.Add(new FishSpecies
            {
                Id = "pike", Name = Loc.N("Pike"), Note = Loc.N("All teeth and patience."), Waters = L, Climate = Climate.Green, Times = Times.Dawn | Times.Dusk, MinCm = 50, MaxCm = 110, Weight = 2.5f, Price = 12,
                Deep = 0.15f, Wide = 0.1f, Fork = 0.45f, Sail = 0.3f, Back = "#4e6240", Side = "#8fa068", Belly = "#e9e8cc", Fins = "#b9884a", Mark = "#dfe6b8", Marks = FishMarks.Spots,
            });
            All.Add(new FishSpecies
            {
                Id = "catfish", Name = Loc.N("Catfish"), Note = Loc.N("Only stirs after dark."), Waters = L, Climate = Climate.Green, Times = Times.Dusk | Times.Night, MinCm = 60, MaxCm = 130, Weight = 2.5f, Price = 14,
                Deep = 0.2f, Wide = 0.16f, Fork = 0.1f, Sail = 0.2f, Whiskers = true, Back = "#3f4248", Side = "#6a6d72", Belly = "#d9d6cc", Fins = "#55585e",
            });
            // ---- rivers
            All.Add(new FishSpecies
            {
                Id = "trout", Name = Loc.N("Brown Trout"), Note = Loc.N("Holds still in the current."), Waters = R, MinCm = 20, MaxCm = 50, Weight = 7, Price = 7,
                Deep = 0.24f, Wide = 0.12f, Fork = 0.25f, Sail = 0.35f, Back = "#7a5a34", Side = "#c79a52", Belly = "#f3e6c2", Fins = "#d98a4a", Mark = "#a3342a", Marks = FishMarks.Spots,
            });
            All.Add(new FishSpecies
            {
                Id = "grayling", Name = Loc.N("Grayling"), Note = Loc.N("That fin is a sail."), Waters = R, Climate = Climate.Green, Times = Times.Day, MinCm = 25, MaxCm = 45, Weight = 3, Price = 8,
                Deep = 0.24f, Wide = 0.11f, Fork = 0.5f, Sail = 0.95f, Back = "#5b6478", Side = "#a9b0c4", Belly = "#eef0f4", Fins = "#8a5a9a", Mark = "#3d4458", Marks = FishMarks.Line,
            });
            All.Add(new FishSpecies
            {
                Id = "salmon", Name = Loc.N("Salmon"), Note = Loc.N("On its way upstream."), Waters = R | S, Times = Times.Light, MinCm = 50, MaxCm = 100, Weight = 2.5f, Price = 14,
                Deep = 0.22f, Wide = 0.12f, Fork = 0.4f, Sail = 0.3f, Back = "#4a6878", Side = "#dcbcc0", Belly = "#f6f2ee", Fins = "#7c8d98", Mark = "#2f3d48", Marks = FishMarks.Spots,
            });
            // ---- the sea
            All.Add(new FishSpecies
            {
                Id = "herring", Name = Loc.N("Herring"), Note = Loc.N("Silver, by the hundred."), Waters = S, MinCm = 15, MaxCm = 30, Weight = 9, Price = 4,
                Deep = 0.22f, Wide = 0.1f, Fork = 0.7f, Sail = 0.3f, Back = "#35607a", Side = "#c5d6de", Belly = "#f4f8fa", Fins = "#7f99a8",
            });
            All.Add(new FishSpecies
            {
                Id = "mackerel", Name = Loc.N("Mackerel"), Note = Loc.N("Fast. Wavy stripes."), Waters = S, Climate = Climate.Green, Times = Times.Light, MinCm = 25, MaxCm = 45, Weight = 6, Price = 6,
                Deep = 0.2f, Wide = 0.11f, Fork = 0.85f, Sail = 0.3f, Back = "#1f6a72", Side = "#b8d8d0", Belly = "#f6faf6", Fins = "#5a8088", Mark = "#17383c", Marks = FishMarks.Bars,
            });
            All.Add(new FishSpecies
            {
                Id = "cod", Name = Loc.N("Cod"), Note = Loc.N("A whisker on its chin."), Waters = S, MinCm = 40, MaxCm = 100, Weight = 3, Price = 10,
                Deep = 0.24f, Wide = 0.14f, Fork = 0.15f, Sail = 0.35f, Whiskers = true, Back = "#7a7048", Side = "#b7a970", Belly = "#eee8d2", Fins = "#94885a", Mark = "#5a5234", Marks = FishMarks.Spots,
            });
            All.Add(new FishSpecies
            {
                Id = "wrasse", Name = Loc.N("Wrasse"), Note = Loc.N("Dressed for a festival."), Waters = S, Climate = Climate.Green, Times = Times.Day, MinCm = 20, MaxCm = 40, Weight = 3, Price = 9,
                Deep = 0.32f, Wide = 0.13f, Fork = 0.1f, Sail = 0.4f, Back = "#2f8a6a", Side = "#f08a3c", Belly = "#f6d27a", Fins = "#3a7fc0", Mark = "#2f5fa0", Marks = FishMarks.Line,
            });
            All.Add(new FishSpecies
            {
                Id = "lanternfish", Name = Loc.N("Lanternfish"), Note = Loc.N("Glows, like a tiny lantern."), Waters = S, Times = Times.Night, MinCm = 10, MaxCm = 18, Weight = 4, Price = 12,
                Deep = 0.26f, Wide = 0.12f, Fork = 0.5f, Sail = 0.3f, Back = "#23304a", Side = "#3a4a6a", Belly = "#7a8aaa", Fins = "#4a5a7a", Mark = "#c8f4ff", Marks = FishMarks.Spots, Glows = true,
            });
            // ---- the snowy north
            All.Add(new FishSpecies
            {
                Id = "char", Name = Loc.N("Arctic Char"), Note = Loc.N("Red belly, cold water."), Waters = P | L | R, Climate = Climate.Snow, MinCm = 30, MaxCm = 60, Weight = 6, Price = 10,
                Deep = 0.23f, Wide = 0.12f, Fork = 0.35f, Sail = 0.32f, Back = "#3f5a52", Side = "#7c9a8a", Belly = "#e8683a", Fins = "#e0502c", Mark = "#f2e6d0", Marks = FishMarks.Spots,
            });
            All.Add(new FishSpecies
            {
                Id = "whitefish", Name = Loc.N("Whitefish"), Note = Loc.N("Pale as the ice above it."), Waters = P | L | R, Climate = Climate.Snow, Times = Times.Light, MinCm = 20, MaxCm = 40, Weight = 6, Price = 8,
                Deep = 0.24f, Wide = 0.11f, Fork = 0.6f, Sail = 0.32f, Back = "#8a9aa6", Side = "#dfe7ec", Belly = "#fbfdfd", Fins = "#a9b6c0",
            });
        }

        /// <summary>A species as one byte (for the network): its place in the registry, the same in every game.</summary>
        public static int IndexOf(FishSpecies s) { var all = All.All; for (int i = 0; i < all.Count; i++) if (all[i] == s) return i; return -1; }
        public static FishSpecies ByIndex(int i) { var all = All.All; return i >= 0 && i < all.Count ? all[i] : null; }

        /// <summary>Which part of the day an hour (0..24) is.</summary>
        public static Times TimeOf(float hour)
        {
            hour = ((hour % 24f) + 24f) % 24f;
            return hour < 5f ? Times.Night : hour < 8f ? Times.Dawn : hour < 18f ? Times.Day : hour < 21f ? Times.Dusk : Times.Night;
        }

        /// <summary>0..3: dawn, day, dusk, night (the fish about change with it).</summary>
        public static int Band(float hour) => TimeOf(hour) switch { Times.Dawn => 0, Times.Day => 1, Times.Dusk => 2, _ => 3 };

        public static bool Lives(FishSpecies s, Waters water, bool snowy, Times time) =>
            (s.Waters & water) != 0 && (s.Times & time) != 0 && (s.Climate == Climate.Any || (s.Climate == Climate.Snow) == snowy);

        /// <summary>The fish of a water at a time of day, by a roll 0..1 (the common ones more often); null when nothing is about.</summary>
        public static FishSpecies Pick(Waters water, bool snowy, Times time, float roll)
        {
            float total = 0f;
            foreach (var s in All.All) if (Lives(s, water, snowy, time)) total += s.Weight;
            if (total <= 0f) return null;
            float at = Math.Clamp(roll, 0f, 0.99999f) * total;
            FishSpecies last = null;
            foreach (var s in All.All)
            {
                if (!Lives(s, water, snowy, time)) continue;
                last = s;
                at -= s.Weight;
                if (at < 0f) return s;
            }
            return last;
        }

        /// <summary>How long one is, by a roll 0..1: mostly small, now and then a big one (whole centimetres).</summary>
        public static float Size(FishSpecies s, float roll) =>
            MathF.Round(s.MinCm + (s.MaxCm - s.MinCm) * MathF.Pow(Math.Clamp(roll, 0f, 1f), 1.8f));
    }
}
