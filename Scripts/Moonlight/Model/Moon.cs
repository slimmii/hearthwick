// The moon's phases (engine-free): a function of the shared clock, so every game has the same moon and nothing is sent or
// saved. One round takes eight nights, a phase a night; a night begins at noon, while no moon is up, so it is one moon from
// dusk till dawn. The third night of a new world has the first full moon. World/DayNight.cs lights the night by it,
// Shaders/sky.gdshader draws it, and what waits for a full moon (the water lilies: LilyNight.cs) asks Full.
using System;
using Hearthwick.Core;

namespace Hearthwick.Moonlight.Model
{
    public static class Moon
    {
        /// <summary>The nights from one new moon to the next.</summary>
        public const int Nights = 8;
        /// <summary>The phases: 0 new, 2 the first quarter, 4 full, 6 the last quarter.</summary>
        public const int New = 0, Half = 2, FullMoon = 4;

        /// <summary>Which night it is: the one that begins on the evening of a day goes on till the noon after.</summary>
        public static int Night(int day, float hour) => hour < 12f ? day - 1 : day;
        public static int PhaseOf(int night) => ((night + 1) % Nights + Nights) % Nights;
        public static int Phase(int day, float hour) => PhaseOf(Night(day, hour));
        public static bool Full(int day, float hour) => Phase(day, hour) == FullMoon;

        /// <summary>How much of its disc is lit, 0 (new) .. 1 (full).</summary>
        public static float Lit(int phase) => 0.5f - 0.5f * MathF.Cos(MathF.Tau * phase / Nights);

        /// <summary>How many nights from this one till the moon is full (0: tonight).</summary>
        public static int TillFull(int day, float hour) => ((FullMoon - Phase(day, hour)) % Nights + Nights) % Nights;

        /// <summary>What one calls it (English, shown through Loc).</summary>
        public static string Name(int phase) => phase switch
        {
            0 => Loc.N("New moon"), 1 => Loc.N("Waxing crescent"), 2 => Loc.N("First quarter"), 3 => Loc.N("Waxing moon"),
            4 => Loc.N("Full moon"), 5 => Loc.N("Waning moon"), 6 => Loc.N("Last quarter"), _ => Loc.N("Waning crescent"),
        };
    }
}
