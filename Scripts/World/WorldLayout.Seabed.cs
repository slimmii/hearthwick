// The sea floor off the coast (engine-free, a function of the seed). The shallows by the beach are what they were; out
// past them a shelf lies a few metres down, as far as the drop-off, where the floor falls away (a wall of rock, or off
// the sand a long slope) to the deep floor, thirty to fifty metres down, which runs on out into the storm at the
// world's end. Along the coast the seabed comes in reaches of a kind (SeaFloor: a reef, a kelp forest, sand flats,
// canyons), and one trench runs out from the shelf into the deep, the deepest water in the world.
// Like the winding rim, the seabed is only shaped once the seed has laid out the valley (the layout reads the ground
// while it is made) and only away from what it laid out (a harbour, a river's mouth, a road along the beach): the
// ground under and around those, and the shallows, are what they were. WorldGen.Coast asks SeabedHeight.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static partial class WorldLayout
    {
        /// <summary>The kinds of seabed along the coast.</summary>
        public enum SeaFloor { Reef, Kelp, Sand, Canyon }

        /// <summary>A stretch of the coast (from X0 to X1) whose seabed is of one kind.</summary>
        public sealed record SeaReach(float X0, float X1, SeaFloor Kind);

        /// <summary>The reaches of seabed along the coast, west to east (PlaceSea).</summary>
        public static readonly List<SeaReach> SeaReaches = new();
        /// <summary>Where along the coast the trench runs out to sea (its x at the drop-off).</summary>
        public static float TrenchX { get; private set; }

        /// <summary>The first Shallows metres off the coast are what they were; the seabed proper starts ShallowsOut off it.</summary>
        public const float Shallows = 25f, ShallowsOut = 50f;
        /// <summary>The seabed is what it was within SeaHold of anything laid out, and wholly its own from SeaFree on.</summary>
        public const float SeaHold = 64f, SeaFree = 110f;
        /// <summary>Two reaches blend into each other over this many metres either side of where they meet.</summary>
        const float ReachBlend = 45f;
        /// <summary>The trench's floor lies about this deep, and it is about this wide (half of it).</summary>
        public const float TrenchDepth = 72f, TrenchHalf = 30f;
        /// <summary>The open sea begins this far off the coast: out past where the shore's storm stood (ShoreStorm), where
        /// nothing laid out along the coast is. The deep floor there deepens more slowly.</summary>
        public const float OpenSea = 300f;
        /// <summary>For the tests: build the sea floor as it was before the seabed (a plain slope down to 16 m).</summary>
        public static bool PlainSea;

        /// <summary>Is the seabed shaped (the valley is laid out, and this is not a plain sea for the tests)?</summary>
        static bool SeaShaped => laidOut != null && !PlainSea;

        /// <summary>One kind's numbers: how deep its shelf lies, how far off the coast its drop-off is, how wide the
        /// fall from the shelf to the deep floor, how deep that floor.</summary>
        readonly record struct FloorShape(float Shelf, float Lip, float Wall, float Deep);

        static readonly FloorShape[] Shapes =
        {
            new(6f, 62f, 10f, 34f),    // reef: a shallow shelf of coral heads, a sheer wall, pinnacles in the deep
            new(9f, 70f, 16f, 40f),    // kelp: a rocky shelf strewn with boulders, a steep wall, a rocky floor
            new(11f, 88f, 40f, 30f),   // sand: wide rippled flats sloping gently into the deep, dunes there
            new(10f, 66f, 12f, 46f),   // canyons: gorges cut through the shelf, mesas and ridges in the deep
        };

        /// <summary>Lays out the seabed's reaches and the trench (Build, once the valley is laid out).</summary>
        static void PlaceSea()
        {
            SeaReaches.Clear();
            var rnd = new Random(Seed * 7919 + 503);
            int kinds = Enum.GetValues<SeaFloor>().Length;
            float x = -HalfSize;
            int last = -1, before = -1;
            while (x < HalfSize)
            {
                float len = 190f + (float)rnd.NextDouble() * 170f;
                // (each reach is another kind than the one before it, and mostly than the one before that)
                int k;
                do k = rnd.Next(kinds); while (k == last || (k == before && rnd.NextDouble() < 0.75));
                float x1 = MathF.Min(x + len, HalfSize);
                // (no sliver at the end of the coast: the last reach takes it)
                if (HalfSize - x1 < 120f) x1 = HalfSize;
                SeaReaches.Add(new SeaReach(x, x1, (SeaFloor)k));
                before = last; last = k; x = x1;
            }
            // the trench: where the deep water is furthest from anything laid out (a harbour, a river's mouth)
            float best = float.MinValue;
            TrenchX = 0f;
            for (int t = 0; t < 48; t++)
            {
                float tx = -700f + (float)rnd.NextDouble() * 1400f;
                float c = CoastZ(tx), free = float.MaxValue;
                for (float o = ShallowsOut; o <= 160f; o += 22f)
                    for (float dx = -TrenchHalf * 2f; dx <= TrenchHalf * 2f; dx += TrenchHalf)
                        free = MathF.Min(free, LaidOutDist(tx + dx, c + o));
                if (free > best) { best = free; TrenchX = tx; }
            }
        }

        /// <summary>The kind of seabed at this x along the coast (the reach it lies in).</summary>
        public static SeaFloor SeaFloorAt(float x)
        {
            foreach (var r in SeaReaches) if (x < r.X1) return r.Kind;
            return SeaReaches.Count > 0 ? SeaReaches[^1].Kind : SeaFloor.Sand;
        }

        /// <summary>How much of each kind the seabed at this x is (they blend where two reaches meet; sums to 1).</summary>
        static void SeaMix(float x, Span<float> w)
        {
            w.Clear();
            if (SeaReaches.Count == 0) { w[(int)SeaFloor.Sand] = 1f; return; }
            float sum = 0f;
            for (int i = 0; i < SeaReaches.Count; i++)
            {
                var r = SeaReaches[i];
                // (the ends of the coast belong wholly to the first and last reach)
                float a = i == 0 ? float.MaxValue : x - r.X0, b = i == SeaReaches.Count - 1 ? float.MaxValue : r.X1 - x;
                float v = Noise.Smooth(-ReachBlend, ReachBlend, MathF.Min(a, b));
                w[(int)r.Kind] += v;
                sum += v;
            }
            if (sum <= 0f) { w[(int)SeaFloorAt(x)] = 1f; return; }
            for (int i = 0; i < w.Length; i++) w[i] /= sum;
        }

        /// <summary>How far off the coast the drop-off begins at this x (its lip), metres.</summary>
        public static float DropOff(float x, float z)
        {
            Span<float> w = stackalloc float[4];
            SeaMix(x, w);
            float lip = 0f;
            for (int i = 0; i < 4; i++) lip += w[i] * Shapes[i].Lip;
            return LipAt(x, z, lip);
        }

        static float LipAt(float x, float z, float lip) =>
            MathF.Max(ShallowsOut + 10f, lip + 22f * Noise.Fbm(x / 260f, 3.1f, Seed + 401, 2) + 7f * Noise.Fbm(x / 60f, z / 60f, Seed + 402, 2));

        /// <summary>The ground at sea (x, z) given what it would be with a plain slope down to the old floor (old): the
        /// shelf, the drop-off, the deep floor, the reaches' kinds and the trench. old wherever the seabed is not shaped
        /// (the shallows, near anything laid out, while the valley is being laid out).</summary>
        public static float SeabedHeight(float x, float z, float old)
        {
            if (!SeaShaped) return old;
            float o = -CoastDist(x, z);
            if (o <= Shallows) return old;
            float keep = Noise.Smooth(Shallows, ShallowsOut, o) * Noise.Smooth(SeaHold, SeaFree, LaidOutDist(x, z));
            if (keep <= 0f) return old;

            Span<float> w = stackalloc float[4];
            SeaMix(x, w);
            float shelfD = 0f, lip = 0f, wall = 0f, deep = 0f;
            for (int i = 0; i < 4; i++) { var s = Shapes[i]; shelfD += w[i] * s.Shelf; lip += w[i] * s.Lip; wall += w[i] * s.Wall; deep += w[i] * s.Deep; }
            lip = LipAt(x, z, lip);
            float reef = w[(int)SeaFloor.Reef], kelp = w[(int)SeaFloor.Kelp], sand = w[(int)SeaFloor.Sand], canyon = w[(int)SeaFloor.Canyon];
            int sd = Seed;

            // the shelf: a few metres down, a little deeper the further out, with its kind's ground on it
            float shelf = -shelfD - 0.03f * (o - ShallowsOut);
            shelf += reef * 2.4f * Noise.Smooth(0.42f, 0.78f, Noise.Ridge(x / 16f, z / 16f, sd + 410, 2));          // coral heads
            shelf += kelp * 1.8f * (0.5f + 0.5f * Noise.Fbm(x / 9f, z / 9f, sd + 420, 2));                           // boulders
            shelf += sand * 0.35f * MathF.Sin((x * 0.8f + z * 0.6f) / 1.7f + 4f * Noise.Fbm(x / 70f, z / 70f, sd + 430, 2)); // ripples
            shelf += canyon * 1.5f * Noise.Fbm(x / 20f, z / 20f, sd + 440, 2);
            shelf = MathF.Min(shelf, -2.5f);

            // the deep floor: deeper further out (out in the open sea, past where the shore's storm stood, more slowly), with
            // its kind's ground on it
            float floor = -deep - 8f * Noise.Fbm(x / 300f, z / 300f, sd + 403, 3) - 0.04f * MathF.Max(0f, o - lip) + 0.024f * MathF.Max(0f, o - OpenSea);
            floor += reef * 13f * Noise.Smooth(0.62f, 0.92f, 0.5f + 0.5f * Noise.Fbm(x / 38f, z / 38f, sd + 411, 3));   // pinnacles
            floor += kelp * 3f * Noise.Fbm(x / 24f, z / 24f, sd + 421, 3);                                              // rocks
            floor += sand * 1.6f * MathF.Sin((x * 0.6f + z * 0.8f) / 7f + 3f * Noise.Fbm(x / 90f, z / 90f, sd + 431, 2));   // dunes
            floor += canyon * 11f * Noise.Smooth(0.35f, 0.7f, Noise.Ridge(x / 75f, z / 75f, sd + 441, 3));            // mesas and ridges

            // from the shelf over the drop-off to the floor (the wall winds: spurs and gullies down it)
            float edge = o + 6f * Noise.Fbm(x / 30f, z / 30f, sd + 404, 2);
            float h = shelf + (floor - shelf) * Noise.Smooth(lip, lip + wall, edge);

            // canyons: gorges across the shelf, running out over the drop-off
            if (canyon > 0f)
            {
                float u = (x + 22f * Noise.Fbm(o / 90f, x / 400f, sd + 442, 2)) / 78f;
                float g = MathF.Abs(u - MathF.Floor(u) - 0.5f) * 78f;
                float half = 7f + 3f * Noise.Fbm(x / 50f, o / 50f, sd + 443, 2);
                float bottom = MathF.Min(shelf - 8f, shelf - 8f + (floor - shelf + 8f) * Noise.Smooth(lip - 30f, lip + wall, o));
                float cut = canyon * Noise.Smooth(half, half - 4f, g) * Noise.Smooth(ShallowsOut, ShallowsOut + 22f, o);
                h = MathF.Min(h, h + (bottom - h) * cut);
            }

            // the trench: from a notch in the shelf out into the deep, winding a little
            {
                float cut = TrenchCut(x, o, lip, sd);
                if (cut > 0f)
                {
                    float bottom = -TrenchDepth - 5f * Noise.Fbm(x / 40f, z / 40f, sd + 452, 2);
                    h = MathF.Min(h, h + (bottom - h) * cut);
                }
            }

            return old + (h - old) * keep;
        }

        /// <summary>How much of the trench is cut at x, o metres off the coast (the drop-off's lip at `lip`): 1 down on its
        /// floor, 0 off it.</summary>
        static float TrenchCut(float x, float o, float lip, int sd)
        {
            float tx = TrenchX + 30f * Noise.Fbm(o / 150f, 7.7f, sd + 450, 2);
            float half = TrenchHalf + 9f * Noise.Fbm(o / 80f, 2.2f, sd + 451, 2);
            float d = MathF.Abs(x - tx);
            if (d >= half) return 0f;
            return Noise.Smooth(half, half * 0.45f, d) * Noise.Smooth(lip - 25f, lip + 5f, o);
        }

        /// <summary>How much of the trench there is at (x, z): 1 on its floor, 0 off it (Pearlspire keeps its rock off it, and
        /// lets it cut through its reef).</summary>
        public static float TrenchAt(float x, float z)
        {
            if (!SeaShaped) return 0f;
            float o = -CoastDist(x, z);
            if (o <= Shallows) return 0f;
            return TrenchCut(x, o, DropOff(x, z), Seed);
        }
    }
}
