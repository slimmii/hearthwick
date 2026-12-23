// Pearlspire, the nereids' palace, under the sea in the south-east of it, where the eastern range comes down to the water
// (Emberhold, the dwarves' castle, stands in the opposite corner of the world). An island rises out of a deep of its own
// there: a reef forty metres down all round it (the apron), over a moat dug deeper still, a massif standing up out of that
// and out of the sea, two shoulders on it either side of where the great trident stands, rock spurs at its flanks. The
// palace is cut into the island's front, far down under the water: a paved court with the gate at its back (it is shut),
// and over it the wards (Wards), level terraces stepping up the island, each walled where the ground falls away before it,
// the high one, awash, under the keep round the trident's shaft. Steps go down from the court to the reef, and an avenue of
// flagstones runs out over it between marble nereids. What is built there is Nereids/ (NereidsFeature, PalacePlan,
// PalaceMeshes); this is the part the world is generated from: the site (PlacePalace) and the shape of the island
// (NereidPalace.Shape, asked by WorldGen.BaseHeight).
//
// Like the winding rim it is put down only once the seed has laid out the valley, and only in the open sea, out past
// where the storm stood before the sea was made larger: the coast, the shelf and the deep near it, and everything the
// seed laid out there, are what they were (WorldLayout.StraightRim builds without it; Tests/ModelTest -- --nereids,
// --coast-hash). Engine-free and a pure function of the seed.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    /// <summary>The nereids' palace: its place and frame (x across, z into the rock; the gate's threshold is its origin, its
    /// front looks along -z toward the shore), and the ground about it. Heights are over the sea.</summary>
    public sealed class NereidPalace
    {
        public const string Name = "Pearlspire";
        /// <summary>The court's height (far under the sea: a diver gets there and back on one breath, if only just); how deep
        /// the apron, the reef the avenue lies on, is under the sea; how deep the moat round it is dug at the least.</summary>
        public const float Ground = -34.5f, ApronDepth = 40f, MoatDepth = 54f;
        /// <summary>The level court before the gate: half its width, how far it runs out, and how far in under the gatehouse
        /// the ground is level too (half as wide as the court, less a little).</summary>
        public const float CourtHalf = 13f, CourtDeep = 14f, HouseHalf = 12f, HouseDeep = 8f;
        /// <summary>The steps down to the apron from the court's outer edge: half their width, how much they fall per metre.</summary>
        public const float StairHalf = 7.5f, StairSlope = 0.45f;
        /// <summary>The foot of the steps, on the apron.</summary>
        public const float StairFoot = -CourtDeep - 1.5f - (Ground + ApronDepth) / StairSlope;
        /// <summary>The avenue over the apron: half its width (the statues stand along its edges), and where it ends.</summary>
        public const float AvenueHalf = 6.5f, AvenueEnd = -78f;
        /// <summary>The rock's middle, this far in behind the gate.</summary>
        public const float RockBack = 34f;
        /// <summary>The apron's rim: about this far from its middle, which lies this far in behind the gate.</summary>
        public const float ApronR = 64f, ApronMid = 18f;
        /// <summary>The palace's grounds (the ground is shaped there, and nothing else is put down): this far round the apron's
        /// middle, and TongueHalf either side of the avenue out to TongueEnd (and round its end). The moat comes back up to
        /// the deep floor over the last MoatRise of them.</summary>
        public const float Grounds = ApronR + 46f, TongueHalf = 52f, TongueEnd = AvenueEnd - 8f, MoatRise = 20f;
        /// <summary>The sea's storm keeps this far off the grounds (and is as thick as elsewhere only StormWidth further out).</summary>
        public const float StormKeep = 20f;

        /// <summary>A ward of the palace: its footprint in the frame (where its walls' faces stand) and its level over the
        /// sea. It is level Skirt in from the edges of the wards' footprints; in that band its walls stand where the ground
        /// before it is lower (as deep as the band), or the rock it is cut into rises where that is higher.</summary>
        public readonly record struct Ward(float X0, float X1, float Z0, float Z1, float Y)
        {
            /// <summary>How far a point of the frame lies inside the footprint (negative: outside).</summary>
            public float Inside(float x, float z) => MathF.Min(MathF.Min(x - X0, X1 - x), MathF.Min(z - Z0, Z1 - z));
        }
        public const float Skirt = 6.4f;
        /// <summary>Where two wards overlap (the lower one runs on under the higher one's wall), the ground is the higher's
        /// from this far in from its edge, under its wall. (The heights are two metres apart, so the lower one stays level up
        /// to the wall's face, and the higher one is level from Skirt in. What is lower is built up from as far in, so the
        /// ground before a wall stays as it was.)</summary>
        public const float WardStep = 2.9f;
        /// <summary>The wards' levels: either side of the court and the gatehouse, behind them, and under the great tower.</summary>
        public const float LowWard = -28f, MidWard = -17f, HighWard = -6f;
        /// <summary>The ledges either side of the high ward: their middles, how far they reach, their level.</summary>
        public const float LedgeX = 38f, LedgeZ = 43.5f, LedgeR = 11f, LedgeY = HighWard - 0.4f;
        /// <summary>The pools the queens' cascades fall into (PalacePlan.PourFoot): their middles, how wide, how deep.</summary>
        public const float PoolX = 42.4f, PoolZ = 22.4f, PoolR = 8f, PoolY = -8f;
        /// <summary>The wards, low to high. (A lower ward runs on under the wall of a higher one, further than WardStep, so
        /// nothing is left between.)</summary>
        public static readonly Ward[] Wards =
        {
            new(-46f, -13f, -16f, 14f, LowWard), new(13f, 46f, -16f, 14f, LowWard),
            new(-42f, 42f, 10.5f, 33.5f, MidWard),
            new(-33f, 33f, 30f, 56f, HighWard),
        };

        /// <summary>The edges of the wards' footprints that are not inside another ward (from, to).</summary>
        static readonly List<(float X0, float Z0, float X1, float Z1)> WardRim = new();

        /// <summary>How far a point of the frame within the wards is from the edge of all of them.</summary>
        static float InWards(float lx, float lz)
        {
            float best = float.MaxValue;
            foreach (var (x0, z0, x1, z1) in WardRim)
            {
                float dx = x1 - x0, dz = z1 - z0, t = Math.Clamp(((lx - x0) * dx + (lz - z0) * dz) / (dx * dx + dz * dz), 0f, 1f);
                float ex = lx - x0 - dx * t, ez = lz - z0 - dz * t;
                best = MathF.Min(best, ex * ex + ez * ez);
            }
            return MathF.Sqrt(best);
        }

        /// <summary>Is a point of the frame within r of a ward's footprint (its walls included)?</summary>
        public static bool InWard(float lx, float lz, float r = 0f)
        {
            foreach (var w in Wards) if (w.Inside(lx, lz) > -r) return true;
            return false;
        }

        /// <summary>The middle of the gate's threshold, and the way into the rock (a unit vector, away from the shore).</summary>
        public P2 At, In;
        /// <summary>The rock's middle.</summary>
        public P2 Rock => ToWorld(0f, RockBack);
        /// <summary>The way the front looks (yaw y faces (-sin y, -cos y)).</summary>
        public float Yaw => MathF.Atan2(In.X, In.Z);
        public P2 Front => new(-In.X, -In.Z);

        /// <summary>A point of the palace's own frame in the world.</summary>
        public P2 ToWorld(float x, float z) => new(At.X + x * In.Z + z * In.X, At.Z - x * In.X + z * In.Z);

        /// <summary>A point of the world in the palace's frame.</summary>
        public (float X, float Z) Local(float x, float z)
        {
            float dx = x - At.X, dz = z - At.Z;
            return (dx * In.Z - dz * In.X, dx * In.X + dz * In.Z);
        }

        /// <summary>How far (x, z) lies outside the palace's grounds (negative: within them).</summary>
        public float Outside(float x, float z)
        {
            var (lx, lz) = Local(x, z);
            float dz = lz - ApronMid;
            float tz = MathF.Max(0f, MathF.Max(TongueEnd - lz, lz - ApronMid));
            return MathF.Min(MathF.Sqrt(lx * lx + dz * dz) - Grounds, MathF.Sqrt(lx * lx + tz * tz) - TongueHalf);
        }

        /// <summary>Is (x, z) within r of the palace's grounds (the rock, its apron, the avenue)?</summary>
        public bool Near(float x, float z, float r = 0f) => Outside(x, z) < r;

        /// <summary>Up to how far from the rock's middle its cliffs are pale limestone (the ground's shader).</summary>
        public const float PaleR = 85f;
        /// <summary>How much of the ground's look here is the palace's, 0..1: pale sand and white rock, from where the reef begins.</summary>
        public float Pale(float x, float z) => Noise.Smooth(-18f, -44f, Outside(x, z));

        /// <summary>How far a point of the palace's frame is from the level ground (the court, and under the gatehouse).</summary>
        public static float OffLevel(float lx, float lz)
        {
            float Rect(float half, float z0, float z1)
            {
                float dx = MathF.Max(0f, MathF.Abs(lx) - half), dz = MathF.Max(0f, MathF.Max(z0 - lz, lz - z1));
                return MathF.Sqrt(dx * dx + dz * dz);
            }
            // (the heights are two metres apart: the ground is level that much further out than the paving)
            return MathF.Min(Rect(CourtHalf + 2.9f, -CourtDeep - 1.5f, 2.5f), Rect(HouseHalf, 0f, HouseDeep));
        }

        /// <summary>How far outside the apron's rim a point of the frame is (negative: on the apron).</summary>
        public static float OffApron(float lx, float lz, int seed)
        {
            float dz = lz - ApronMid, a = MathF.Atan2(lx, dz);
            float rim = ApronR + 6f * Noise.Fbm(MathF.Cos(a) * 1.6f, MathF.Sin(a) * 1.6f, seed + 361, 2) + 3f * Noise.Fbm(lx / 22f, lz / 22f, seed + 362, 2);
            // (and always out past the avenue's end, a tongue of reef under it)
            float tx = MathF.Max(0f, MathF.Abs(lx) - AvenueHalf - 8f), tz = MathF.Max(0f, MathF.Max(TongueEnd - lz, lz - StairFoot));
            return MathF.Min(MathF.Sqrt(lx * lx + dz * dz) - rim, MathF.Sqrt(tx * tx + tz * tz) - 4f);
        }

        // the rock: the middle, the height over the sea, how far it reaches across and in, how pointed it is (under 1: a
        // broad top), how much the noise bends it. It rises out of the apron.
        // (+x is on the left hand of whoever stands before the gate. The island's massif, its two shoulders either side of the
        // trident; its arms either side of the wards, so the palace lies in a cove of it; a rock behind it)
        static readonly (float X, float Z, float H, float RX, float RZ, float Pow, float Bend)[] Crags =
        {
            (0f, 66f, 25f, 80f, 50f, 0.4f, 1f),      // the massif, the island over the sea
            (-28f, 77f, 33f, 24f, 18f, 0.7f, 1f),    // its shoulders
            (30f, 80f, 28f, 22f, 17f, 0.7f, 1f),
            (-60f, 26f, 16f, 17f, 50f, 0.5f, 1f),    // the island's arms, either side of the wards
            (62f, 30f, 12f, 16f, 48f, 0.5f, 1f),
            (28f, 108f, 6f, 26f, 16f, 0.7f, 1f),     // the rock behind
        };

        /// <summary>Points on the reef the trench keeps off too, the sea gate's piers among them (Nereids/Model/PalacePlan.ColX).</summary>
        static readonly (float X, float Z)[] Roots = { (-41f, -30f), (-46f, -41f), (-34f, -61f), (-24f, -50f), (24f, -50f), (35f, -24f) };

        /// <summary>Points of the frame the trench must not come to (the rock, the wards, the court, the steps, the avenue, the sea gate's feet:
        /// it may cut through the reef round them), and points round the edge of the grounds.</summary>
        internal static readonly List<(float X, float Z)> Core = new(), Outline = new();

        static NereidPalace()
        {
            foreach (var c in Crags)
            {
                Core.Add((c.X, c.Z));
                for (int k = 0; k < 12; k++) { float a = MathF.Tau * k / 12f; Core.Add((c.X + MathF.Cos(a) * (c.RX + 8f), c.Z + MathF.Sin(a) * (c.RZ + 8f))); }
            }
            foreach (var (x, z) in Roots) for (int k = 0; k < 4; k++) Core.Add((x + (k == 0 ? 5f : k == 1 ? -5f : 0f), z + (k == 2 ? 5f : k == 3 ? -5f : 0f)));
            foreach (var w in Wards)
                for (float x = w.X0; x <= w.X1 + 0.1f; x += 6f)
                    for (float z = w.Z0; z <= w.Z1 + 0.1f; z += 6f) Core.Add((x, z));
            for (int i = 0; i < Wards.Length; i++)
            {
                var w = Wards[i];
                foreach (var (x0, z0, x1, z1) in new[] { (w.X0, w.Z0, w.X1, w.Z0), (w.X0, w.Z1, w.X1, w.Z1), (w.X0, w.Z0, w.X0, w.Z1), (w.X1, w.Z0, w.X1, w.Z1) })
                {
                    // (the parts of the edge, from 0 to 1 along it, that no other ward has inside it)
                    var parts = new List<(float A, float B)> { (0f, 1f) };
                    for (int j = 0; j < Wards.Length; j++)
                    {
                        var o = Wards[j];
                        if (j == i) continue;
                        float a, b;
                        if (z0 == z1) { if (z0 <= o.Z0 || z0 >= o.Z1) continue; a = (o.X0 - x0) / (x1 - x0); b = (o.X1 - x0) / (x1 - x0); }
                        else { if (x0 <= o.X0 || x0 >= o.X1) continue; a = (o.Z0 - z0) / (z1 - z0); b = (o.Z1 - z0) / (z1 - z0); }
                        var left = new List<(float A, float B)>();
                        foreach (var (pa, pb) in parts)
                        {
                            if (MathF.Min(pb, a) > pa) left.Add((pa, MathF.Min(pb, a)));
                            if (pb > MathF.Max(pa, b)) left.Add((MathF.Max(pa, b), pb));
                        }
                        parts = left;
                    }
                    foreach (var (pa, pb) in parts) WardRim.Add((x0 + (x1 - x0) * pa, z0 + (z1 - z0) * pa, x0 + (x1 - x0) * pb, z0 + (z1 - z0) * pb));
                }
            }
            for (float z = HouseDeep; z >= TongueEnd; z -= 6f)
                foreach (float x in new[] { -CourtHalf - 3f, -AvenueHalf - 3f, 0f, AvenueHalf + 3f, CourtHalf + 3f })
                    if (z >= StairFoot || MathF.Abs(x) <= AvenueHalf + 3f) Core.Add((x, z));
            for (int k = 0; k < 32; k++) { float a = MathF.Tau * k / 32f; Outline.Add((MathF.Sin(a) * Grounds, ApronMid + MathF.Cos(a) * Grounds)); }
            for (float z = ApronMid; z >= TongueEnd; z -= 12f) { Outline.Add((-TongueHalf, z)); Outline.Add((TongueHalf, z)); }
            for (int k = 0; k <= 6; k++) { float a = MathF.PI * k / 6f; Outline.Add((MathF.Cos(a) * TongueHalf, TongueEnd - MathF.Sin(a) * TongueHalf)); }
        }

        /// <summary>How high the crags stand over the sea at a point of the frame (below -ApronDepth: none there).</summary>
        static float Crag(float lx, float lz, int seed)
        {
            // (warped, so no crag is a cone; its ribs run down it. Each about its own middle, which stays where it is)
            float ox = Noise.Fbm(lx / 20f, lz / 20f, seed + 371, 2) * 7f, oz = Noise.Fbm(lx / 20f, lz / 20f, seed + 372, 2) * 7f;
            float h = -99f;
            foreach (var c in Crags)
            {
                float cx = lx - c.X, cz = lz - c.Z;
                if (MathF.Abs(cx) > c.RX + 7f || MathF.Abs(cz) > c.RZ + 7f) continue;
                float u = (cx + c.Bend * (ox - Noise.Fbm(c.X / 20f, c.Z / 20f, seed + 371, 2) * 7f)) / c.RX, v = (cz + c.Bend * (oz - Noise.Fbm(c.X / 20f, c.Z / 20f, seed + 372, 2) * 7f)) / c.RZ;
                float d = MathF.Sqrt(u * u + v * v);
                if (d < 1f) h = MathF.Max(h, -ApronDepth + (c.H + ApronDepth) * MathF.Pow(1f - d, c.Pow));
            }
            if (h <= -ApronDepth) return -99f;
            float up = h + ApronDepth;
            h += (Noise.Ridge(lx / 13f, lz / 13f, seed + 373, 2) - 0.45f) * (6f + 5f * Noise.Smooth(20f, 60f, up)) * Noise.Smooth(0f, 12f, up);
            // ledges: bands of cliff with a step between them, and the rock undercut where the sea washes it
            const float step = 13f, share = 0.45f, rise = 0.18f;
            float phase = Noise.Fbm(lx / 36f, lz / 36f, seed + 374, 2) * 5f;
            float t = (h + phase) / step, k = MathF.Floor(t), f = t - k;
            float g = f < share ? rise * f / share : rise + (1f - rise) * Noise.Smooth(share, 1f, f);
            return h + ((k + g) * step - phase - h) * 0.7f * Noise.Smooth(3f, 10f, up) * (1f - 0.6f * Noise.Smooth(55f, 90f, h));
        }

        /// <summary>The ground at (x, z) with the palace there, where the world's own (the deep seabed) is h.</summary>
        public float Shape(float x, float z, float world)
        {
            float outside = Outside(x, z);
            if (outside >= 0f) return world;
            float h = world;
            int seed = WorldLayout.Seed;
            var (lx, lz) = Local(x, z);
            // the moat: the deep floor round the apron, dug down to MoatDepth where it is not that deep, coming back up to it
            // at the grounds' edge
            h = h + (MathF.Min(h, -MoatDepth) - h) * Noise.Smooth(0f, MoatRise, -outside);
            // the apron: a level reef ApronDepth down, rough a little away from the avenue and the steps, and a steep wall
            // down to the moat round it (where the trench passes by, it cuts its way through)
            float avenue = Noise.Smooth(AvenueHalf + 9f, AvenueHalf + 3f, MathF.Abs(lx)) * Noise.Smooth(AvenueEnd - 10f, AvenueEnd - 3f, lz);
            float apron = -ApronDepth + (1f - avenue) * (0.9f * Noise.Fbm(lx / 9f, lz / 9f, seed + 363, 2) + 0.6f * Noise.Smooth(0.5f, 0.8f, Noise.Ridge(lx / 15f, lz / 15f, seed + 364, 2)));
            float off = OffApron(lx, lz, seed) + 3f * Noise.Fbm(lx / 7f, lz / 7f, seed + 365, 2);
            float trench = WorldLayout.TrenchAt(x, z);
            if (trench > 0f) off = MathF.Max(off, 16f * trench);
            float o = off <= 0f ? apron : MathF.Max(h, apron + (h - apron) * Noise.Smooth(0f, 13f, off));
            // the court and the gatehouse's floor: a terrace over the apron, with a wall down to it round it (only where it
            // stands: further out it would be a floor ApronDepth down everywhere)
            float d = OffLevel(lx, lz);
            if (d < 3.2f) o = MathF.Max(o, Ground - (Ground + ApronDepth) * Noise.Smooth(0f, 3.2f, d));
            // the steps down to the apron
            if (lz < -CourtDeep + 1f && lz > StairFoot - 6f && MathF.Abs(lx) < StairHalf + 3f)
            {
                float down = Math.Clamp(Ground - StairSlope * (-CourtDeep - 1.5f - lz), -ApronDepth, Ground);
                o = MathF.Max(o, down - (down + ApronDepth) * Noise.Smooth(StairHalf + 0.6f, StairHalf + 3f, MathF.Abs(lx)));
            }
            // the rock: up out of the apron, cut down to the court beside it; none in front of it
            float c = Crag(lx, lz, seed);
            if (c > -ApronDepth)
            {
                float front = Noise.Smooth(-CourtDeep - 8f, -CourtDeep + 2f, lz) + Noise.Smooth(CourtHalf + 6f, CourtHalf + 16f, MathF.Abs(lx));
                c = -ApronDepth + (c + ApronDepth) * MathF.Min(1f, front);
                if (c > Ground) c = Ground + (c - Ground) * Noise.Smooth(0f, 5f, d);
                o = MathF.Max(o, c);
            }
            // the wards: the rock cut down to their level right to their edges, and what is lower built up to it in under their
            // walls. A lower ward runs on under the wall of a higher one, up to WardStep from its face
            float lv = float.MinValue, lv0 = float.MaxValue;
            foreach (var w in Wards)
            {
                float din = w.Inside(lx, lz);
                if (din <= 0f) continue;
                lv0 = MathF.Min(lv0, w.Y);
                if (din > WardStep) lv = MathF.Max(lv, w.Y);
            }
            if (lv0 < float.MaxValue)
            {
                if (lv == float.MinValue) lv = lv0;
                float u = InWards(lx, lz);
                o = MathF.Min(o, lv + 60f * (1f - Noise.Smooth(0f, 1.6f, u)));
                o = MathF.Max(o, lv - 60f * (1f - Noise.Smooth(WardStep, WardStep + 0.6f, u)));
            }
            // a ledge out from the high ward on either side, which the queens' tails lie on
            float ex = MathF.Abs(lx) - LedgeX, ez = lz - LedgeZ, ledge = MathF.Sqrt(ex * ex + ez * ez) - LedgeR + 1.6f * Noise.Fbm(lx / 6f, lz / 6f, seed + 376, 2);
            // (it begins under the ward's edge, not before the wall at its front)
            if (MathF.Abs(lx) <= Wards[^1].X1) ledge += 3f * MathF.Max(0f, Wards[^1].Z0 + Skirt + 0.6f - lz);
            if (ledge < 9f && MathF.Abs(lx) > Wards[^1].X1 - Skirt - 1f) o = MathF.Max(o, LedgeY - 34f * MathF.Pow(Noise.Smooth(0f, 9f, ledge), 0.8f));
            // where the queens' cascades come down the rock is worn away: a pool, deep enough for all that water
            float px = MathF.Abs(lx) - PoolX, pz = lz - PoolZ, pool = MathF.Sqrt(px * px + pz * pz) - PoolR;
            if (pool < 20f) o = MathF.Min(o, PoolY + 2.6f * MathF.Max(0f, pool + 1.2f * Noise.Fbm(lx / 5f, lz / 5f, seed + 377, 2)));
            return world + (o - world) * Noise.Smooth(0f, 8f, -outside);
        }
    }

    public static partial class WorldLayout
    {
        /// <summary>The nereids' palace (null: this seed has no place for it, or the world is built with a straight rim).</summary>
        public static NereidPalace Palace { get; private set; }
        /// <summary>The rock's middle stands about this far off the coast (to an eighth more): all of its grounds out past where
        /// the storm stood before the sea was made larger (ShoreStorm), and so out of the way of everything laid out along
        /// the coast.</summary>
        public const float PalaceOff = 460f;
        /// <summary>What finding its place came to (the tests print it).</summary>
        public static string PalaceReport = "";

        /// <summary>Finds the palace's place, once the seed has laid out the valley and the seabed: as far into the sea's
        /// south-east corner as it goes (the opposite corner to Emberhold's), its grounds clear of the storm along the
        /// world's edge, its rock off the trench, on the deep floor (its moat it digs itself).</summary>
        static void PlacePalace()
        {
            Palace = null; PalaceReport = "";
            if (StraightRim) return;
            float best = float.MinValue;
            NereidPalace found = null;
            for (float x = -600f; x <= 900f; x += 10f)
                foreach (float o in new[] { PalaceOff, PalaceOff + 30f, PalaceOff + 60f })
                {
                    var h = PalaceAt(x, o, out float uneven);
                    if (h == null) continue;
                    float score = x + 0.5f * o - 0.5f * uneven;
                    if (score > best) { best = score; found = h; }
                }
            Palace = found;
            PalaceReport = Palace == null ? "no place for the palace" : $"the palace's rock at ({Palace.Rock.X:0}, {Palace.Rock.Z:0}), {-CoastDist(Palace.Rock.X, Palace.Rock.Z):0} m off the coast, score {best:0}";
        }

        /// <summary>The palace whose rock stands o metres off the coast at x, and how uneven the deep round it is; null where
        /// it may not.</summary>
        static NereidPalace PalaceAt(float x, float o, out float uneven)
        {
            uneven = 0f;
            const float e = 30f;
            // (the way into the rock: straight out from the coast there)
            var seaward = new P2(-(CoastZ(x + e) - CoastZ(x - e)) / (2f * e), 1f).Normalized;
            var rock = new P2(x, CoastZ(x)) + seaward * o;
            var h = new NereidPalace { At = rock - seaward * NereidPalace.RockBack, In = seaward };
            if (-CoastDist(rock.X, rock.Z) < o - 25f) return null;
            // its grounds out past the shore's storm's water and everything laid out, and clear of the storm along the
            // world's edge (it keeps back only the sea's own: Storm)
            foreach (var (lx, lz) in NereidPalace.Outline)
            {
                var q = h.ToWorld(lx, lz);
                if (-CoastDist(q.X, q.Z) < 290f || LaidOutDist(q.X, q.Z) < 200f || EdgeDist(q.X, q.Z) < StormReachMin + StormWidth + 8f) return null;
            }
            // the trench may pass by, through the reef, but not through the rock, the court or the avenue
            foreach (var (lx, lz) in NereidPalace.Core)
            {
                var q = h.ToWorld(lx, lz);
                if (TrenchAt(q.X, q.Z) > 0f) return null;
            }
            // the deep floor round the grounds: out on the deep, not on the shelf, and as level as may be
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < 32; k++)
            {
                float a = MathF.Tau * k / 32f;
                var q = h.ToWorld(MathF.Sin(a) * NereidPalace.Grounds, NereidPalace.ApronMid + MathF.Cos(a) * NereidPalace.Grounds);
                if (TrenchAt(q.X, q.Z) > 0f) continue;
                float g = WorldGen.BaseHeight(q.X, q.Z);
                lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
            }
            if (hi > -24f) return null;
            uneven = hi - lo;
            return h;
        }
    }
}
