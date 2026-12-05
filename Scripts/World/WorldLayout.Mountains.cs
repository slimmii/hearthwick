// The mountains: the country north of the valley's square, behind a wall of rock that runs east to west (the front). No
// town, road, river or railway goes there, and nobody walks in: the front is a cliff and so is every band of rock behind
// it, so the only way up is to climb (Player/PlayerCharacter.Cliff.cs). The seed puts a handful of peaks in it, each
// with a name and a flat summit; the ground itself is WorldGen.Mountains. Engine-free and a pure function of the seed,
// like the rest of the layout.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    /// <summary>A named summit of the mountains.</summary>
    public sealed class Peak
    {
        public string Name;
        /// <summary>Its place among WorldLayout.Peaks (0: the highest).</summary>
        public int Index;
        /// <summary>The middle of the cone the range rises into here, how much higher it gets and within how far.</summary>
        public P2 Cone;
        public float Rise, Radius;
        /// <summary>The cone is longer along this direction (a unit vector) than across it, by Stretch.</summary>
        public float AxisX = 1f, AxisZ, Stretch = 1f;
        /// <summary>The summit: a flat top of SummitRadius, and its height.</summary>
        public P2 At;
        public float Height;
    }

    public static partial class WorldLayout
    {
        public static readonly List<Peak> Peaks = new();
        /// <summary>What the HUD and the map call the range.</summary>
        public static string MountainsName { get; private set; } = "The Mountains";
        /// <summary>A summit's flat top is this wide (its rim eases into the rock over as much again).</summary>
        public const float SummitRadius = 5f;
        /// <summary>The front's z before it wanders.</summary>
        const float FrontBase = -925f;

        /// <summary>The z of the foot of the mountains' front wall at this x (the range lies north of it, z smaller).
        /// Never south of z = -900: the valley's ground, its springs included, is what it was without the mountains.</summary>
        public static float MountainFront(float x) => FrontBase + Noise.Fbm(x / 210f, 0.5f, Seed + 301, 2) * 22f;

        /// <summary>How far into the mountains a point is: 0 in the valley, 1 from the top of the front wall on.</summary>
        public static float Mountains(float x, float z) => Noise.Smooth(0f, 14f, MountainFront(x) - z);

        /// <summary>Is p in the mountains (past the foot of the front wall)?</summary>
        public static bool InMountains(P2 p) => MountainFront(p.X) - p.Z > 0f;

        /// <summary>The peak whose summit is nearest to p, and how far it is.</summary>
        public static Peak NearestPeak(P2 p, out float dist)
        {
            Peak best = null; dist = float.MaxValue;
            foreach (var pk in Peaks)
            {
                float d = (p - pk.At).Length;
                if (d < dist) { dist = d; best = pk; }
            }
            return best;
        }

        static readonly string[] RangeA = { "Cloudcap", "Greywether", "Whitehorn", "Skyreach", "Stormcrown", "Coldwater", "Ravenscar", "Hoarfrost", "Windharrow", "Starfall" };
        static readonly string[] RangeB = { "Mountains", "Mountains", "Peaks", "Range", "Fells" };
        static readonly string[] PeakA = { "Raven", "Eagle", "Thunder", "Giant's", "Old Man's", "Maiden's", "Wolf", "Storm", "Silver", "Crooked", "Sleeping", "Hermit's", "Goat's", "Cloud", "North", "Shepherd's", "Winter", "Lonely", "Moon", "Bear" };
        static readonly string[] PeakB = { "Horn", "Tooth", "Crag", "Tor", "Spire", "Crown", "Pike", "Fell", "Peak", "Seat", "Needle", "Head" };

        /// <summary>Names the range and puts its peaks down: the highest somewhere in the far middle, the others spread
        /// over the rest, none near another or near the world's edge. Its own dice, so the valley's generation is not
        /// disturbed by it.</summary>
        static void PlaceMountains()
        {
            Peaks.Clear();
            var rnd = new Random(Seed * 6151 + 77);
            MountainsName = $"The {Pick(rnd, RangeA)} {Pick(rnd, RangeB)}";
            var used = new HashSet<string>();
            string Name()
            {
                for (int i = 0; i < 40; i++) { var n = $"{Pick(rnd, PeakA)} {Pick(rnd, PeakB)}"; if (used.Add(n)) return n; }
                return "Nameless Peak " + used.Count;
            }
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Peak Make(P2 c, float rise, float radius)
            {
                float a = R(0f, MathF.PI);
                return new Peak { Cone = c, Rise = rise, Radius = radius, AxisX = MathF.Cos(a), AxisZ = MathF.Sin(a), Stretch = R(1.15f, 1.7f) };
            }
            Peaks.Add(Make(new P2(R(-330f, 330f), R(MinZ + 260f, MinZ + 400f)), R(165f, 195f), R(270f, 300f)));
            for (int tries = 0; tries < 600 && Peaks.Count < 6; tries++)
            {
                var c = new P2(R(-770f, 770f), R(MinZ + 230f, -1100f));
                bool clear = true;
                foreach (var o in Peaks) if ((o.Cone - c).Length < 320f) { clear = false; break; }
                if (clear) Peaks.Add(Make(c, R(80f, 135f), R(190f, 250f)));
            }
            // the summit is the top of the ground the cone makes (the ridges around it shift it a little); the highest
            // peak comes first
            foreach (var p in Peaks)
            {
                p.At = p.Cone; p.Height = float.MinValue;
                for (float dz = -90f; dz <= 90f; dz += Cell)
                    for (float dx = -90f; dx <= 90f; dx += Cell)
                    {
                        float h = WorldGen.MountainGround(p.Cone.X + dx, p.Cone.Z + dz);
                        if (h > p.Height) { p.Height = h; p.At = new P2(p.Cone.X + dx, p.Cone.Z + dz); }
                    }
            }
            Peaks.Sort((a, b) => b.Height.CompareTo(a.Height));
            for (int i = 0; i < Peaks.Count; i++) { Peaks[i].Index = i; Peaks[i].Name = Name(); }
        }
    }
}
