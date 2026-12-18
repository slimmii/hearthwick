// The runes of the standing stones (engine-free): twenty-four, one cut into each stone (RuneStones.cs says where the
// stones stand), nine of them under the sea. A rune is strokes in its own units, x across (-1.2 .. 1.2) and y up (0 .. 4), each stroke a polyline, in the
// order the chisel cut them: the order a hand traces them in, and the order they light up. Its name is its own and the
// same in every language; what it means, where its stone stands and what it says are written in English and translated
// where they are shown (Loc). What it means is a hint of where its stone stands: the Tide's is on a beach.
// Sketched in tools/blender_sketch/runestones.py (RUNES there: keep the two the same).
using System;
using System.Collections.Generic;
using Hearthwick.Core;

namespace Hearthwick.Runestones.Model
{
    /// <summary>The kind of place a stone stands in (RuneStones.Find has a way of looking for each).</summary>
    public enum RuneSetting
    {
        Hearth, Hill, Wood, River, Lake, Headland, Beach, Road, Fields, Snow, SnowWood, Shelf, Summit, Side, Cave,
        // (under the sea: the deep floor past the drop-off, a reef, a kelp forest, the sandy flats, a gorge in the shelf, by
        // the wreck on the shelf, in drowned Underholm, at the bottom of the trench, under a cloud of jellyfish)
        Deep, Reef, Kelp, Flats, Gorge, Wreck, Drowned, Trench, Jellies,
    }

    public sealed class Rune : IHasId
    {
        public string Id { get; init; }
        /// <summary>The rune's own name (not translated).</summary>
        public string Name { get; init; }
        /// <summary>What it means ("Tide"), where its stone stands ("on a beach") and what it says when traced (English).</summary>
        public string Meaning { get; init; }
        public string Where { get; init; }
        public string Saying { get; init; }
        public RuneSetting Setting { get; init; }
        /// <summary>The strokes: x0, y0, x1, y1, ... in the rune's units.</summary>
        public float[][] Strokes { get; init; }
        /// <summary>Its place in Runes.All, and its note (semitones from the runes' root, D4: Model/RuneSounds.cs).</summary>
        public int Index { get; internal set; }
        public int Note { get; internal set; }
        /// <summary>Does its stone stand on the bottom of the sea?</summary>
        public bool UnderSea => Runes.UnderSea(Setting);

        /// <summary>How long all its strokes are together (rune units).</summary>
        public float Length
        {
            get
            {
                float l = 0f;
                foreach (var s in Strokes)
                    for (int i = 2; i + 1 < s.Length; i += 2) l += MathF.Sqrt((s[i] - s[i - 2]) * (s[i] - s[i - 2]) + (s[i + 1] - s[i - 1]) * (s[i + 1] - s[i - 1]));
                return l;
            }
        }

        /// <summary>The middle of the rune (its units): where a hand goes to trace it.</summary>
        public (float X, float Y) Middle
        {
            get
            {
                float lo = float.MaxValue, hi = float.MinValue, l = float.MaxValue, r = float.MinValue;
                foreach (var s in Strokes)
                    for (int i = 0; i + 1 < s.Length; i += 2) { l = MathF.Min(l, s[i]); r = MathF.Max(r, s[i]); lo = MathF.Min(lo, s[i + 1]); hi = MathF.Max(hi, s[i + 1]); }
                return ((l + r) * 0.5f, (lo + hi) * 0.5f);
            }
        }
    }

    public static class Runes
    {
        public static readonly Registry<Rune> All = new();
        /// <summary>The notes of a pentatonic scale, one after the other for the runes on land in their order (two octaves
        /// and more); the sea's runes go down it from the root instead, the deeper their stone the lower (SeaNote).</summary>
        static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24, 26, 28, 31, 33, 36 };

        /// <summary>Is a kind of place on the bottom of the sea?</summary>
        public static bool UnderSea(RuneSetting s) => s >= RuneSetting.Deep;

        static int SeaNote(RuneSetting s) => s switch
        {
            RuneSetting.Reef => -3, RuneSetting.Kelp => -5, RuneSetting.Flats => -8, RuneSetting.Wreck => -10, RuneSetting.Gorge => -12,
            RuneSetting.Deep => -15, RuneSetting.Jellies => -17, RuneSetting.Drowned => -20, _ => -22,
        };

        static float[] L(params float[] xy) => xy;

        static Runes()
        {
            void Add(string id, string name, RuneSetting at, string meaning, string where, string saying, params float[][] strokes)
            {
                var r = All.Add(new Rune { Id = id, Name = name, Setting = at, Meaning = meaning, Where = where, Saying = saying, Strokes = strokes });
                r.Index = All.Count - 1;
                r.Note = UnderSea(at) ? SeaNote(at) : Scale[r.Index % Scale.Length];
            }
            Add("hearth", "Kenna", RuneSetting.Hearth, Loc.N("Hearth"), Loc.N("not far from Hearthwick"), Loc.N("Whoever comes home is warm."),
                L(0, 0, 0, 4), L(-1, 2.9f, 0, 4, 1, 2.9f), L(-0.65f, 0.95f, 0.65f, 0.95f));
            Add("wind", "Vael", RuneSetting.Hill, Loc.N("Wind"), Loc.N("on a bare hilltop in the valley"), Loc.N("It carries every word said up here."),
                L(-0.35f, 0, -0.35f, 4), L(-0.35f, 4, 0.85f, 3.35f), L(-0.35f, 3, 0.85f, 2.35f), L(-0.35f, 2, 0.85f, 1.35f));
            Add("root", "Rotha", RuneSetting.Wood, Loc.N("Root"), Loc.N("deep in a wood"), Loc.N("What stands tall holds on below."),
                L(0, 4, 0, 1.5f), L(0, 1.5f, -1, 0), L(0, 1.5f, 0, 0), L(0, 1.5f, 1, 0), L(0, 3.1f, 0.75f, 3.85f));
            Add("stream", "Strell", RuneSetting.River, Loc.N("Stream"), Loc.N("on a riverbank"), Loc.N("Always going, never gone."),
                L(-0.7f, 4, 0.7f, 3, -0.7f, 2, 0.7f, 1, -0.7f, 0));
            Add("still", "Myrr", RuneSetting.Lake, Loc.N("Still Water"), Loc.N("on the shore of Mirror Lake"), Loc.N("Look in, and it looks back."),
                L(0, 4, 0, 0), L(0, 3.1f, -0.95f, 2, 0, 0.9f, 0.95f, 2, 0, 3.1f));
            Add("lookout", "Skaun", RuneSetting.Headland, Loc.N("Lookout"), Loc.N("high over the sea"), Loc.N("Every sail is seen from here."),
                L(0, 0, 0, 2.4f), L(0, 2.4f, -1, 4), L(0, 2.4f, 1, 4), L(-0.7f, 1, 0.7f, 1));
            Add("tide", "Fjara", RuneSetting.Beach, Loc.N("Tide"), Loc.N("on a beach"), Loc.N("It comes back, every time."),
                L(-1, 3.2f, -0.5f, 3.85f, 0, 3.2f, 0.5f, 3.85f, 1, 3.2f), L(-1, 1.75f, -0.5f, 2.4f, 0, 1.75f, 0.5f, 2.4f, 1, 1.75f), L(-1, 0.3f, -0.5f, 0.95f, 0, 0.3f, 0.5f, 0.95f, 1, 0.3f));
            Add("path", "Gand", RuneSetting.Road, Loc.N("Path"), Loc.N("by a lonely road, far from any town"), Loc.N("Every road goes two ways."),
                L(-0.75f, 0, -0.75f, 1.55f, 0.75f, 2.45f, 0.75f, 4), L(-0.75f, 2.9f, -0.25f, 3.35f), L(0.25f, 0.65f, 0.75f, 1.1f));
            Add("harvest", "Arnu", RuneSetting.Fields, Loc.N("Harvest"), Loc.N("at the edge of the fields"), Loc.N("What is sown is reaped."),
                L(0, 0, 0, 4), L(-1, 1, 1, 3), L(-1, 3, 1, 1));
            Add("rime", "Hrima", RuneSetting.Snow, Loc.N("Rime"), Loc.N("out in the snows of the north"), Loc.N("Even the cold has its flowers."),
                L(-1.1f, 4, 1.1f, 4), L(-0.75f, 4, -0.75f, 2.5f), L(0, 4, 0, 0.6f), L(0.75f, 4, 0.75f, 1.8f));
            Add("pine", "Fura", RuneSetting.SnowWood, Loc.N("Pine"), Loc.N("in a snowy wood of the north"), Loc.N("Green under the snow."),
                L(0, 0, 0, 4), L(-0.9f, 3.15f, 0, 4, 0.9f, 3.15f), L(-0.95f, 2.05f, 0, 2.95f, 0.95f, 2.05f), L(-1, 0.95f, 0, 1.9f, 1, 0.95f));
            Add("rock", "Berga", RuneSetting.Shelf, Loc.N("Rock"), Loc.N("up on the mountains' shelf, over the wall of rock"), Loc.N("Patient as stone."),
                L(0, 0, 0, 4), L(0, 3.35f, 0.85f, 3.35f), L(-0.85f, 2.5f, 0, 2.5f), L(0, 1.65f, 0.85f, 1.65f), L(-0.85f, 0.8f, 0, 0.8f));
            Add("peak", "Tinda", RuneSetting.Summit, Loc.N("Peak"), Loc.N("on a summit, by its cairn"), Loc.N("Closer to the sky."),
                L(-1.1f, 0, 0, 3, 1.1f, 0), L(0, 3, 0, 4), L(0, 4, 0.8f, 3.65f, 0, 3.3f));
            Add("ridge", "Kamba", RuneSetting.Side, Loc.N("Ridge"), Loc.N("on the mountains along the valley's side"), Loc.N("The valley's shoulder."),
                L(0, 0, 0, 2.9f), L(-1.1f, 2.9f, -0.55f, 4, 0, 2.9f, 0.55f, 4, 1.1f, 2.9f));
            Add("hollow", "Hola", RuneSetting.Cave, Loc.N("Hollow"), Loc.N("in a cave under the mountains"), Loc.N("The dark keeps what the light forgets."),
                L(-0.9f, 0, -0.9f, 2.6f, 0, 3.85f, 0.9f, 2.6f, 0.9f, 0), L(0, 0.35f, 0, 1.55f));
            Add("deep", "Dyp", RuneSetting.Deep, Loc.N("Deep"), Loc.N("on the deep floor of the sea, out past the drop-off"), Loc.N("The further down, the stiller."),
                L(-1, 3.25f, -0.5f, 3.85f, 0, 3.25f, 0.5f, 3.85f, 1, 3.25f), L(0, 3.55f, 0, 0), L(-0.8f, 0.9f, 0, 0, 0.8f, 0.9f));
            // the runes of the sea
            Add("coral", "Kora", RuneSetting.Reef, Loc.N("Coral"), Loc.N("on a coral reef under the sea"), Loc.N("Many small ones make one great."),
                L(0, 0, 0, 1.4f), L(0, 1.4f, -0.85f, 2.4f, -0.85f, 4), L(0, 1.4f, 0.85f, 2.4f, 0.85f, 4), L(-0.85f, 3f, -0.3f, 3.5f), L(0.85f, 3f, 0.3f, 3.5f));
            Add("kelp", "Tara", RuneSetting.Kelp, Loc.N("Kelp"), Loc.N("in a kelp forest under the sea"), Loc.N("A wood that sways and never falls."),
                L(0, 0, 0.3f, 1, -0.3f, 2, 0.3f, 3, 0, 4), L(0.3f, 1, 1, 1.6f), L(-0.3f, 2, -1, 2.6f), L(0.3f, 3, 1, 3.6f));
            Add("pearl", "Perla", RuneSetting.Flats, Loc.N("Pearl"), Loc.N("out on the sandy flats under the sea"), Loc.N("Give a grain of sand time."),
                L(0, 0, 0, 1f), L(-1.05f, 2.7f, -0.75f, 1.4f, 0, 1f, 0.75f, 1.4f, 1.05f, 2.7f),
                L(0, 1.9f, 0.35f, 2.05f, 0.5f, 2.4f, 0.35f, 2.75f, 0, 2.9f, -0.35f, 2.75f, -0.5f, 2.4f, -0.35f, 2.05f, 0, 1.9f), L(-0.55f, 3.55f, 0, 4, 0.55f, 3.55f));
            Add("gorge", "Gjel", RuneSetting.Gorge, Loc.N("Gorge"), Loc.N("in a gorge between tall rocks, out in the deep"), Loc.N("Between two walls, the way is plain."),
                L(-1.1f, 4, -0.4f, 2.4f, -0.4f, 0), L(1.1f, 4, 0.4f, 2.4f, 0.4f, 0), L(0, 3.5f, 0, 0.6f));
            Add("keel", "Kjol", RuneSetting.Wreck, Loc.N("Keel"), Loc.N("beside a sunken ship"), Loc.N("Every ship comes home at last."),
                L(0, 0.4f, 0, 4), L(-1.1f, 2.2f, -0.6f, 1.2f, 0.6f, 1.2f, 1.1f, 2.2f), L(0, 3.7f, -0.85f, 2.5f, 0, 2.5f));
            Add("bell", "Klokka", RuneSetting.Drowned, Loc.N("Bell"), Loc.N("in the drowned town"), Loc.N("It still rings the hours."),
                L(0, 4, 0, 3.7f), L(-1, 1, -0.65f, 1.5f, -0.55f, 3.2f, 0, 3.7f, 0.55f, 3.2f, 0.65f, 1.5f, 1, 1), L(-1, 1, 1, 1), L(0, 1, 0, 0.3f));
            Add("abyss", "Ginn", RuneSetting.Trench, Loc.N("Abyss"), Loc.N("at the bottom of the trench, the deepest water there is"), Loc.N("No light down here, and still the way goes on."),
                L(-1.1f, 4, 0, 1.4f, 1.1f, 4), L(0, 1.4f, 0, 0));
            Add("glow", "Lysa", RuneSetting.Jellies, Loc.N("Glow"), Loc.N("under a drifting cloud of jellyfish"), Loc.N("In the dark, everything shines."),
                L(-0.9f, 2.4f, -0.6f, 3.5f, 0, 3.9f, 0.6f, 3.5f, 0.9f, 2.4f, -0.9f, 2.4f), L(-0.5f, 2.4f, -0.7f, 1.2f, -0.4f, 0.2f), L(0, 2.4f, 0, 0), L(0.5f, 2.4f, 0.7f, 1.2f, 0.4f, 0.2f));
        }

        /// <summary>The rune of a kind of place (one each).</summary>
        public static Rune For(RuneSetting s)
        {
            foreach (var r in All.All) if (r.Setting == s) return r;
            return null;
        }

        /// <summary>The strokes as segments, in order: where each starts along the whole rune (0 .. 1) and ends.</summary>
        public static List<(float X0, float Y0, float X1, float Y1, float From, float To, int Stroke)> Segments(Rune r)
        {
            var o = new List<(float, float, float, float, float, float, int)>();
            float total = MathF.Max(1e-4f, r.Length), at = 0f;
            for (int k = 0; k < r.Strokes.Length; k++)
            {
                var s = r.Strokes[k];
                for (int i = 2; i + 1 < s.Length; i += 2)
                {
                    float l = MathF.Sqrt((s[i] - s[i - 2]) * (s[i] - s[i - 2]) + (s[i + 1] - s[i - 1]) * (s[i + 1] - s[i - 1]));
                    o.Add((s[i - 2], s[i - 1], s[i], s[i + 1], at / total, (at + l) / total, k));
                    at += l;
                }
            }
            return o;
        }
    }
}
