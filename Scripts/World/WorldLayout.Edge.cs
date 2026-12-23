// The world's end. Nobody comes to the edge of the world: a storm stands all round it, mist and driving snow, and
// whoever walks, rides, climbs or swims into it far enough is thrown down by it and wakes up in the nearest town
// (World/Storm.cs). On land the storm stands along the world's outline (its rectangle with the corners rounded off), at
// sea off the coast as well; its front winds, so there is no straight line to walk along. And the land does not end in
// straight lines either: the ranges west and east of the valley and the uplands in its north wind in spurs and bays
// (RimOut), wherever the seed has laid nothing out. Engine-free and a function of the seed, like the rest of the layout.
using System;

namespace Hearthwick.World
{
    public static partial class WorldLayout
    {
        /// <summary>The corners of the world's outline are rounded off with this radius.</summary>
        public const float EdgeCorner = 360f;
        /// <summary>The storm thickens over this many metres, from the first mist to where nobody stays on their feet.</summary>
        public const float StormWidth = 70f;
        /// <summary>How far in from the world's outline the storm throws one down: between these, by a noise.</summary>
        public const float StormReachMin = 22f, StormReachMax = 150f;
        /// <summary>The storm keeps this far from anything the seed laid out.</summary>
        public const float StormClear = 30f;
        /// <summary>At sea the storm throws one down about this far off the coast (a fifth more or less): the open sea, out
        /// past the seabed's deep water (WorldLayout.Seabed.cs), and round Pearlspire's grounds (WorldLayout.Palace.cs).</summary>
        public const float OffCoast = 600f;
        /// <summary>Where the storm stood at sea before the sea was made larger (a quarter more or less; the world ended at
        /// HalfSize then): what the seed lays out along the coast and in the sea off it keeps to that storm (ShoreStorm),
        /// so it stays where it was.</summary>
        public const float ShoreOffCoast = 250f;
        /// <summary>What the HUD calls the storm, on land and at sea.</summary>
        public static readonly string StormName = Loc.N("The World's End"), StormSeaName = Loc.N("The Misty Deep");

        /// <summary>How far (x, z) is inside the world's outline: its rectangle with the corners rounded off.</summary>
        public static float EdgeDist(float x, float z) => EdgeDistTo(x, z, MaxZ);

        /// <summary>The same for a world whose south edge is at `south` (ShoreStorm: the world as it was before the sea
        /// was made larger).</summary>
        static float EdgeDistTo(float x, float z, float south)
        {
            float dx = HalfSize - MathF.Abs(x), dz = MathF.Min(z - MinZ, south - z);
            if (dx < EdgeCorner && dz < EdgeCorner)
            {
                float a = EdgeCorner - dx, b = EdgeCorner - dz;
                return EdgeCorner - MathF.Sqrt(a * a + b * b);
            }
            return MathF.Min(dx, dz);
        }

        /// <summary>How far in from the outline the storm throws one down at this place.</summary>
        public static float StormReach(float x, float z) =>
            Math.Clamp(80f + 150f * Noise.Fbm(x / 300f, z / 300f, Seed + 320, 2), StormReachMin, StormReachMax);

        /// <summary>The storm at the world's end: 0 where the weather is the valley's, rising to 1 where nobody goes on
        /// (Lost). It thickens over StormWidth metres. The summits of the mountains stand clear of it, and so does
        /// everything the seed laid out; the sea's own storm stands back from Pearlspire's grounds as well.</summary>
        public static float Storm(float x, float z) => StormOf(x, z, MaxZ, OffCoast, 0.2f, 380f, Palace);

        /// <summary>The storm as it stood before the sea was made larger: the world's south edge at HalfSize, the storm at
        /// sea ShoreOffCoast off the coast (and no rock out there). Everything the seed lays out along the coast, in the
        /// sea off it and in the ranges asks this one, not Storm (the sunken places, the sea's creatures, the crystal, the
        /// shack, the dolphins, the goats' ledges, the rune stones, the finds), so it stays where it was; and since this
        /// storm stands nearer everywhere, what keeps out of it keeps out of the storm. Tests/ModelTest -- --coast-hash.</summary>
        public static float ShoreStorm(float x, float z) => StormOf(x, z, HalfSize, ShoreOffCoast, 0.25f, 210f);

        /// <summary>The storm of a world whose south edge is at `south`, at sea offCoast off the coast (`wander` of that
        /// more or less, by a noise of `scale` metres), the sea's part kept off the nereids' palace's grounds (palace).</summary>
        static float StormOf(float x, float z, float south, float offCoast, float wander, float scale, NereidPalace palace = null)
        {
            float reach = StormReach(x, z);
            float off = z - CoastZ(x);
            // (at sea the storm along the world's edge stays thin: the sea's own, offCoast out, is what ends it there)
            if (off > 0f) reach += (StormReachMin - reach) * Noise.Smooth(0f, 80f, off);
            float s = Noise.Smooth(reach + StormWidth, reach, EdgeDistTo(x, z, south));
            if (s > 0f && z < -900f)
                foreach (var p in Peaks) s *= Noise.Smooth(30f, 110f, (new P2(x, z) - p.At).Length);
            if (off > offCoast * (1f - wander) - StormWidth)
            {
                float far = offCoast * (1f + wander * Noise.Fbm(x / scale, z / scale, Seed + 321, 2));
                float sea = Noise.Smooth(far - StormWidth, far, off);
                // (it stands back from Pearlspire's grounds; the storm along the world's edge does not: the palace keeps off that)
                if (sea > 0f && palace != null) sea *= Noise.Smooth(NereidPalace.StormKeep, NereidPalace.StormKeep + StormWidth, palace.Outside(x, z));
                s = MathF.Max(s, sea);
            }
            // and it stands on nothing the seed laid out (a town, a road, a farm near the world's edge): clear within
            // StormClear of it, and as thick as elsewhere only StormWidth further on
            // (the mask covers the valley's square: north of it, what is laid out is that much further away)
            if (s > 0f && laidOut != null)
                s *= Noise.Smooth(StormClear, StormClear + StormWidth, LaidOutDist(x, z) + MathF.Max(0f, -HalfSize - z));
            return s;
        }

        /// <summary>Is this where the storm throws one down?</summary>
        public static bool Lost(float x, float z) => Storm(x, z) >= 0.999f;

        /// <summary>The way out of the storm from here: the direction (a unit vector) in which it thins fastest. The wind
        /// blows that way.</summary>
        public static P2 StormWind(float x, float z)
        {
            const float e = 6f;
            var g = new P2(Storm(x - e, z) - Storm(x + e, z), Storm(x, z - e) - Storm(x, z + e));
            if (g.Length > 1e-4f) return g.Normalized;
            // (deep in it, where it is as thick everywhere: away from the outline, or toward the coast)
            g = new P2(EdgeDist(x + e, z) - EdgeDist(x - e, z), EdgeDist(x, z + e) - EdgeDist(x, z - e));
            if (z - CoastZ(x) > OffCoast * 0.5f) g = new P2(0f, -1f);
            return g.Length > 1e-4f ? g.Normalized : new P2(0f, 1f);
        }

        /// <summary>The town nearest to p (by its middle).</summary>
        public static Town NearestTown(P2 p)
        {
            Town best = null;
            float bd = float.MaxValue;
            foreach (var t in Towns)
            {
                float d = (t.Center - p).Length;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        // ------------------------------------------------------------------ the valley's rim

        /// <summary>How far every cell of a grid over the valley's square is from the nearest thing the seed laid out (a
        /// road, a river, the railway, a lot, a field, a set piece, a town), metres. MarkLaidOut fills it in.</summary>
        static float[] laidOut;
        const float RimCell = 16f;
        const int RimN = (int)(2 * HalfSize / RimCell) + 1;
        /// <summary>The rim keeps its place within RimHold of what is laid out, and winds freely from RimFree on.</summary>
        const float RimHold = 100f, RimFree = 300f;
        /// <summary>For the tests: build with the rim and the front straight, as they are while the seed lays out the
        /// valley. Everything laid out, and the ground under it, must come out the same either way
        /// (Tests/ModelTest: `--layout-hash` and the world checks). Set before Build.</summary>
        public static bool StraightRim;

        /// <summary>Once the seed has laid out the valley: finds how far every place is from what was laid out, so the
        /// rim (and the mountains' front: WindFront) can stay as it is there (the ground under a road, a river or a house
        /// is what it was with a straight rim, to the last bit) and wind everywhere else.</summary>
        static void MarkLaidOut()
        {
            int n = RimN;
            var d = new float[n * n];
            Array.Fill(d, float.MaxValue);
            void Mark(P2 p, float r = 0f)
            {
                int x0 = (int)MathF.Floor((p.X - r + HalfSize) / RimCell), x1 = (int)MathF.Ceiling((p.X + r + HalfSize) / RimCell);
                int z0 = (int)MathF.Floor((p.Z - r + HalfSize) / RimCell), z1 = (int)MathF.Ceiling((p.Z + r + HalfSize) / RimCell);
                for (int iz = Math.Max(z0, 0); iz <= Math.Min(z1, n - 1); iz++)
                    for (int ix = Math.Max(x0, 0); ix <= Math.Min(x1, n - 1); ix++)
                        d[iz * n + ix] = 0f;
            }
            void Line(System.Collections.Generic.List<P2> pts, float r)
            {
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    float len = (pts[i + 1] - pts[i]).Length;
                    int steps = Math.Max(1, (int)MathF.Ceiling(len / (RimCell * 0.5f)));
                    for (int k = 0; k <= steps; k++) Mark(pts[i] + (pts[i + 1] - pts[i]) * ((float)k / steps), r);
                }
            }
            foreach (var r in Roads) Line(r.Points, r.Width);
            foreach (var r in Rivers) { Line(r.Points, r.MouthHalfWidth); Mark(r.Spring, r.SpringRadius); }
            for (int i = 0; i < Rail.Points.Count; i += 4) Mark(Rail.Points[i], 4f);
            foreach (var s in Rail.Stations) Mark(s.Center, StationSite.PlatformLength * 0.5f);
            foreach (var l in Lots) { var (ex, ez) = LotExtent(l); Mark(l.Center, MathF.Max(ex, ez) * 0.5f); }
            foreach (var f in Fields) Mark(f.Center, MathF.Max(f.W, f.D) * 0.5f);
            foreach (var s in Sites) Mark(s.Center, s.Radius);
            foreach (var t in Towns) Mark(t.Center, t.Radius);
            Mark(LakeCenter, LakeRadius);
            Mark(RanchCenter, RanchRadius);
            // the distance from the marked cells: two sweeps, a step along the grid and one across its diagonal
            const float side = RimCell, diag = RimCell * 1.41421356f;
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    float v = d[iz * n + ix];
                    if (ix > 0) v = MathF.Min(v, d[iz * n + ix - 1] + side);
                    if (iz > 0)
                    {
                        v = MathF.Min(v, d[(iz - 1) * n + ix] + side);
                        if (ix > 0) v = MathF.Min(v, d[(iz - 1) * n + ix - 1] + diag);
                        if (ix < n - 1) v = MathF.Min(v, d[(iz - 1) * n + ix + 1] + diag);
                    }
                    d[iz * n + ix] = v;
                }
            for (int iz = n - 1; iz >= 0; iz--)
                for (int ix = n - 1; ix >= 0; ix--)
                {
                    float v = d[iz * n + ix];
                    if (ix < n - 1) v = MathF.Min(v, d[iz * n + ix + 1] + side);
                    if (iz < n - 1)
                    {
                        v = MathF.Min(v, d[(iz + 1) * n + ix] + side);
                        if (ix < n - 1) v = MathF.Min(v, d[(iz + 1) * n + ix + 1] + diag);
                        if (ix > 0) v = MathF.Min(v, d[(iz + 1) * n + ix - 1] + diag);
                    }
                    d[iz * n + ix] = v;
                }
            laidOut = d;
        }

        /// <summary>How far (x, z) is from the nearest thing the seed laid out in the valley (a road, a river, the
        /// railway, a lot, a field, a set piece, a town), roughly; float.MaxValue before the valley is laid out.</summary>
        public static float LaidOutDist(float x, float z)
        {
            var g = laidOut;
            if (g == null) return float.MaxValue;
            float fx = Math.Clamp((x + HalfSize) / RimCell, 0f, RimN - 1.001f), fz = Math.Clamp((z + HalfSize) / RimCell, 0f, RimN - 1.001f);
            int ix = (int)fx, iz = (int)fz;
            float tx = fx - ix, tz = fz - iz;
            float a = g[iz * RimN + ix], b = g[iz * RimN + ix + 1], c = g[(iz + 1) * RimN + ix], e = g[(iz + 1) * RimN + ix + 1];
            return (a + (b - a) * tx) * (1f - tz) + (c + (e - c) * tx) * tz;
        }

        /// <summary>How far out toward the world's rim (x, z) lies: what the rim's ramp rises by (WorldGen.RimAt, from 790
        /// to 990 of it). West and east it is how far out one is, north how far north (less the front's bay), and the rim
        /// winds: in the north by RimWind (spurs into the valley and bays out of it), on the sides with the foot of the
        /// side range's wall, which the ramp begins just in front of (SideShift). No winding near anything laid out, on
        /// the summits, deep in the mountains, and while the seed is still laying out the valley: then it is the plain
        /// max of the two, so a seed's towns, roads, rivers and peaks are what they would be with a straight rim.</summary>
        public static float RimOut(float x, float z)
        {
            float a = MathF.Abs(x), b = -z - Bay(x);
            float wind = RimWind(x, z, out float free), north = b, corner = 0f;
            if (free > 0f)
            {
                // (the corner where a ridge meets the uplands of the north: rounded off)
                corner = -SoftMin(-a, -b, 220f) - MathF.Max(a, b);
                north = b + free * (wind + corner);
            }
            return MathF.Max(north, a + SideShift(x, z) + free * corner);
        }

        /// <summary>How far the rim's ramp is moved on the valley's sides at (x, z): it begins just in front of the foot
        /// of the side range's wall (SideFront), wherever that winds to, so no bare ramp is left standing in front of the
        /// wall. Nought near anything laid out (the ground there stays what it was), where there is no range, and
        /// while the valley is laid out.</summary>
        static float SideShift(float x, float z)
        {
            float foot = SideFront(z, x > 0f);
            if (foot >= HalfSize) return 0f;
            float k = Noise.Smooth(80f, 150f, LaidOutDist(x, z) + MathF.Max(0f, -HalfSize - z)) * Noise.Smooth(HalfSize, HalfSize - 60f, foot);
            return k * (SideLine - foot);
        }

        /// <summary>The winding of the rim at (x, z), and how free it is to wind there (0 near anything laid out, on
        /// the summits, deep in the mountains and while the valley is being laid out: then it returns 0 as well).</summary>
        static float RimWind(float x, float z, out float free)
        {
            free = 0f;
            if (laidOut == null || StraightRim || z < -1250f) return 0f;
            free = Noise.Smooth(RimHold, RimFree, LaidOutDist(x, z)) * Noise.Smooth(-1250f, -1000f, z);
            if (free <= 0f) return 0f;
            if (z < -950f)
                foreach (var p in Peaks) free *= Noise.Smooth(40f, 180f, (new P2(x, z) - p.At).Length);
            // a slow swing, bold enough to open the rim altogether here and bring a spur far in there, a quicker one on it
            // (more often in than out, so a ridge is missing only here and there)
            float n = Noise.Fbm(x / 520f, z / 520f, Seed + 311, 2) * 1.1f + Noise.Fbm(x / 230f, z / 230f, Seed + 313, 2) * 1.8f + 0.12f;
            return n * (n > 0f ? 230f : 150f) + Noise.Fbm(x / 110f, z / 110f, Seed + 312, 2) * 50f;
        }
    }
}
