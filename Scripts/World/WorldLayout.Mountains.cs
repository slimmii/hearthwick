// The mountains: the country north of the valley, behind a wall of rock that winds from west to east (the front), and
// the two ranges that run from it down the valley's west and east side to the sea (their feet: SideFront). No town,
// road, river or railway goes there, and nobody walks in: the front is a cliff and so is every band of rock behind it,
// so the only way up is to climb (Player/PlayerCharacter.Cliff.cs). The seed puts a handful of peaks in the north, each
// with a name and a flat summit; the ground itself is WorldGen.Mountains and WorldGen.Sides. Engine-free and a pure
// function of the seed, like the rest of the layout.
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
        public static string MountainsName { get; private set; } = Loc.N("The Mountains");
        /// <summary>A summit's flat top is this wide (its rim eases into the rock over as much again).</summary>
        public const float SummitRadius = 5f;
        /// <summary>How far south the front comes (its spurs), how deep its bays go and how far north at most.</summary>
        const float FrontSouth = -906f, FrontBay = 330f, FrontNorth = -1270f;
        /// <summary>How far the front stands from the straight MassifLine (north: negative) at every metre of x from the
        /// west edge, and how far the uplands under it begin further north there (Bay). WindFront fills them in, once the
        /// seed has laid out the valley: they depend on the peaks and on what is laid out in the north. (The offset and
        /// not the front itself, so that where it is nought the front is the straight line to the last bit, also between
        /// two entries.)</summary>
        static float[] frontOff, bayOff;

        /// <summary>The z of the foot of the mountains' front wall at this x (the range lies north of it, z smaller). It
        /// winds: bays reach in between spurs of rock; where a peak stands near it, it is a spur. Never south of
        /// z = -906. While the seed lays out the valley it is still the straight MassifLine, so the towns, roads and
        /// rivers of a seed are what they would be behind a straight wall.</summary>
        public static float MountainFront(float x)
        {
            var t = frontOff;
            float straight = MassifLine(x);
            if (t == null) return straight;
            float u = Math.Clamp(x + HalfSize, 0f, t.Length - 1.001f);
            int i = (int)u;
            float off = t[i] + (t[i + 1] - t[i]) * (u - i);
            return off == 0f ? straight : straight + off;
        }

        static float Table(float[] t, float x)
        {
            float u = Math.Clamp(x + HalfSize, 0f, t.Length - 1.001f);
            int i = (int)u;
            return t[i] + (t[i + 1] - t[i]) * (u - i);
        }

        /// <summary>The line the massif is laid out from: nearly straight across the map (where the front ran before it
        /// wound). The swells, the ridges and the rim grow northward from this one and not from the front, so the bays
        /// cut into the massif and every peak stands as high as it would behind a straight wall.</summary>
        public static float MassifLine(float x) => -925f + Noise.Fbm(x / 210f, 0.5f, Seed + 301, 2) * 22f;

        /// <summary>How far the uplands the wall stands on begin further north here (WorldGen.Inland): in a bay of the
        /// front with nothing laid out near it, as far as the wall stands back from the straight line, so the bay is the
        /// valley's floor reaching in. Nought where something is laid out in the north (a river's upper course, a road, a
        /// farm): there the uplands are what they were, and the wall only stands further back on them.</summary>
        public static float Bay(float x) => bayOff == null ? 0f : Table(bayOff, x);

        /// <summary>Winds the front, once the peaks and the rivers are there.</summary>
        static void WindFront()
        {
            if (StraightRim) return;
            var off = new float[(int)(2 * HalfSize) + 2];
            var bay = new float[off.Length];
            for (int i = 0; i < off.Length; i++)
            {
                float x = -HalfSize + i;
                // how near anything laid out comes to this line from the north of the valley to the front: within 110 m
                // of it the ground south of the straight line stays what it was. So no spur there (it would stand on
                // that ground), and a bay there is only the wall standing back, on the uplands as they were
                // (looked for 60 m to either side as well, and eased in over a long way: a narrow gap between two things
                // laid out is no place for a bay)
                float hold = float.MaxValue;
                for (float dx = -60f; dx <= 60f; dx += 20f)
                    for (float z = -HalfSize; z <= -770f; z += RimCell) hold = MathF.Min(hold, LaidOutDist(x + dx, z));
                float free = Noise.Smooth(110f, 330f, hold);
                float o = FrontAt(x) - MassifLine(x);
                off[i] = o > 0f ? o * free : o;
                bay[i] = MathF.Max(0f, -o) * free;
            }
            frontOff = off; bayOff = bay;
        }

        static float FrontAt(float x)
        {
            // a slow swing: bays reaching far into the range, between spurs that stay near the straight line
            float f = MassifLine(x) + 10f - FrontBay * Noise.Smooth(-0.25f, 0.85f, Noise.Fbm(x / 430f, 0.5f, Seed + 303, 2) * 2.4f);
            // no bay runs up to a peak: the front keeps well south of a cone, less so the further to its side (in a
            // curve, and the curves of two peaks run into each other: no straight stretch anywhere)
            float north = FrontNorth;
            foreach (var p in Peaks)
            {
                float dx = x - p.Cone.X;
                north = -SoftMin(-north, -(p.Cone.Z + 240f - 0.0016f * dx * dx), 40f);
            }
            f = -SoftMin(-f, -north, 30f);
            // a quicker swing on all of it
            f += Noise.Fbm(x / 150f, 0.5f, Seed + 304, 2) * 40f;
            return SoftMin(f, FrontSouth, 30f);
        }

        /// <summary>The smaller of two, rounded off where they are within k of each other (never more than either).</summary>
        static float SoftMin(float a, float b, float k)
        {
            float h = Math.Clamp(0.5f + 0.5f * (b - a) / k, 0f, 1f);
            return b + (a - b) * h - k * h * (1f - h);
        }

        /// <summary>How far past the foot of the mountains' wall (x, z) is, metres: north of the front, or out past the
        /// foot of the range on its side of the valley. Negative in the valley: about how far it is to the wall.</summary>
        public static float Into(float x, float z) => MathF.Max(MountainFront(x) - z, SideInto(x, z));

        /// <summary>How far into the mountains a point is: 0 in the valley, 1 from the top of the wall on.</summary>
        public static float Mountains(float x, float z) => Noise.Smooth(0f, 14f, Into(x, z));

        /// <summary>Is p in the mountains (past the foot of their wall: the north's or a side range's)?</summary>
        public static bool InMountains(P2 p) => Into(p.X, p.Z) > 0f;

        // ------------------------------------------------------------------ the ranges west and east

        /// <summary>The side ranges' wall stands this far out where it runs straight, and it winds: spurs up to SideSpur
        /// into the valley, bays up to SideBay out of it (a bay that deep is a gap in the range: its wall stands in the
        /// storm). Never further in than SideIn.</summary>
        const float SideLine = 800f, SideSpur = 260f, SideBay = 170f, SideIn = SideLine - SideSpur;
        /// <summary>They keep this far from anything the seed laid out, and their foot runs at most this many metres in
        /// or out for a metre along the valley (so the wall is never a step across it).</summary>
        const float SideHold = 100f, SideBend = 1.5f;
        /// <summary>Where a side range meets the sea, this much strand stays under its wall.</summary>
        public const float SideStrand = 4f;
        /// <summary>No range on this row (further out than the world goes).</summary>
        const float NoSide = HalfSize + 80f;
        /// <summary>How far out (|x|) the foot of the west and of the east range's wall stands, at every metre of z
        /// from the world's north edge. WindSides fills them in once the seed has laid out the valley.</summary>
        static float[] westFoot, eastFoot;

        /// <summary>How far out from the valley's middle (|x|) the foot of the east (or west) range's wall stands at this
        /// z; further out than the world goes where there is no range (and everywhere while the valley is laid out).</summary>
        public static float SideFront(float z, bool east)
        {
            var t = east ? eastFoot : westFoot;
            if (t == null) return NoSide;
            float u = Math.Clamp(z - MinZ, 0f, t.Length - 1.001f);
            int i = (int)u;
            return t[i] + (t[i + 1] - t[i]) * (u - i);
        }

        /// <summary>How far (x, z) is past the foot of the range on its side of the valley: out from the wall, or up
        /// from the strand where the sea is nearer. Negative outside the range.</summary>
        public static float SideInto(float x, float z)
        {
            float land = MathF.Abs(x) - SideFront(z, x > 0f);
            return land <= 0f ? land : MathF.Min(land, CoastDist(x, z) - SideStrand);
        }

        /// <summary>How far the side range's foot winds in from SideLine at this z (a spur; negative: a bay), where
        /// nothing holds it: a slow swing with a quicker one on it, each side its own.</summary>
        static float SideWind(float z, bool east)
        {
            float c = east ? 3.7f : 8.3f;
            // (more often in than out, and further: the range is there to be seen along most of the valley's side)
            float n = Noise.Fbm(z / 400f, c, Seed + 331, 2) * 1.5f + Noise.Fbm(z / 170f, c, Seed + 332, 2) + 0.4f;
            return Math.Clamp(n * (n > 0f ? 150f : 110f) + Noise.Fbm(z / 80f, c, Seed + 333, 2) * 25f, -SideBay, SideSpur);
        }

        /// <summary>Stands the side ranges' feet, once the valley is laid out: on every row where the winding has it
        /// (SideWind), but never nearer than SideHold to anything laid out. So where a town or a road lies toward the
        /// world's edge the range stands back, or is not there at all.</summary>
        static void WindSides()
        {
            westFoot = eastFoot = null;
            if (StraightRim) return;
            int n = (int)(HalfSize - MinZ) + 2;
            var feet = new[] { new float[n], new float[n] };
            System.Threading.Tasks.Parallel.For(0, n, i =>
            {
                float z = MinZ + i;
                for (int side = 0; side < 2; side++)
                {
                    // (from the world's edge inward: as far in as nothing laid out is within SideHold)
                    float limit = NoSide;
                    for (float ax = HalfSize; ax >= SideIn; ax -= 4f)
                    {
                        if (LaidOutDist(side == 0 ? -ax : ax, z) + MathF.Max(0f, -HalfSize - z) < SideHold) break;
                        limit = ax;
                    }
                    feet[side][i] = MathF.Max(SideLine - SideWind(z, side == 1), limit);
                }
            });
            foreach (var f in feet)
            {
                // no sharper bends than SideBend (the foot stands further out rather than turn sharper), then rounded off
                for (int i = 1; i < n; i++) f[i] = MathF.Max(f[i], f[i - 1] - SideBend);
                for (int i = n - 2; i >= 0; i--) f[i] = MathF.Max(f[i], f[i + 1] - SideBend);
                var src = (float[])f.Clone();
                const int r = 8;
                for (int i = 0; i < n; i++)
                {
                    float sum = 0f;
                    for (int k = -r; k <= r; k++) sum += src[Math.Clamp(i + k, 0, n - 1)];
                    f[i] = sum / (2 * r + 1);
                }
            }
            westFoot = feet[0]; eastFoot = feet[1];
        }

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
            frontOff = null; bayOff = null; westFoot = eastFoot = null;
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
