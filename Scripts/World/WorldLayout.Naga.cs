// Tidecoil, the nagas' castle, under the sea in the south-east of it, where the eastern range comes down to the water
// (Emberhold, the dwarves' castle, stands in the opposite corner of the world). A rock rises out of a deep of its own
// there: a reef forty metres down all round it (the apron), over a moat dug deeper still, crags standing up out of that and
// out of the sea, the castle's towers on them; and on the side that looks to the shore, far down under the water, a paved
// court cut into the rock with the gatehouse let into the cliff at its back (its gate is shut). Steps go down from the
// court to the reef, and an avenue of flagstones runs out over it between serpent pillars. What is built there is Nagas/ (NagaHoldFeature, NagaMeshes); this is the part the world is generated from: the
// site (PlaceNaga) and the shape of the rock (NagaHold.Shape, asked by WorldGen.BaseHeight).
//
// Like the winding rim it is put down only once the seed has laid out the valley, and only in the open sea, out past
// where the storm stood before the sea was made larger: the coast, the shelf and the deep near it, and everything the
// seed laid out there, are what they were (WorldLayout.StraightRim builds without it; Tests/ModelTest -- --naga,
// --coast-hash). Engine-free and a pure function of the seed.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    /// <summary>The nagas' castle: its place and frame (x across, z into the rock; the gate's threshold is its origin, its
    /// front looks along -z toward the shore), and the ground about it. Heights are over the sea.</summary>
    public sealed class NagaHold
    {
        public const string Name = "Tidecoil";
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
        /// <summary>The avenue over the apron: half its width (the pillars stand on its edges), and where it ends.</summary>
        public const float AvenueHalf = 6.5f, AvenueEnd = -78f;
        /// <summary>The rock's middle, this far in behind the gate.</summary>
        public const float RockBack = 34f;
        /// <summary>The apron's rim: about this far from its middle, which lies this far in behind the gate.</summary>
        public const float ApronR = 64f, ApronMid = 18f;
        /// <summary>The castle's grounds (the ground is shaped there, and nothing else is put down): this far round the apron's
        /// middle, and TongueHalf either side of the avenue out to TongueEnd (and round its end). The moat comes back up to
        /// the deep floor over the last MoatRise of them.</summary>
        public const float Grounds = ApronR + 46f, TongueHalf = 52f, TongueEnd = AvenueEnd - 8f, MoatRise = 20f;
        /// <summary>The sea's storm keeps this far off the grounds (and is as thick as elsewhere only StormWidth further out).</summary>
        public const float StormKeep = 20f;

        /// <summary>The middle of the gate's threshold, and the way into the rock (a unit vector, away from the shore).</summary>
        public P2 At, In;
        /// <summary>The rock's middle.</summary>
        public P2 Rock => ToWorld(0f, RockBack);
        /// <summary>The way the front looks (yaw y faces (-sin y, -cos y)).</summary>
        public float Yaw => MathF.Atan2(In.X, In.Z);
        public P2 Front => new(-In.X, -In.Z);

        /// <summary>A point of the castle's own frame in the world.</summary>
        public P2 ToWorld(float x, float z) => new(At.X + x * In.Z + z * In.X, At.Z - x * In.X + z * In.Z);

        /// <summary>A point of the world in the castle's frame.</summary>
        public (float X, float Z) Local(float x, float z)
        {
            float dx = x - At.X, dz = z - At.Z;
            return (dx * In.Z - dz * In.X, dx * In.X + dz * In.Z);
        }

        /// <summary>How far (x, z) lies outside the castle's grounds (negative: within them).</summary>
        public float Outside(float x, float z)
        {
            var (lx, lz) = Local(x, z);
            float dz = lz - ApronMid;
            float tz = MathF.Max(0f, MathF.Max(TongueEnd - lz, lz - ApronMid));
            return MathF.Min(MathF.Sqrt(lx * lx + dz * dz) - Grounds, MathF.Sqrt(lx * lx + tz * tz) - TongueHalf);
        }

        /// <summary>Is (x, z) within r of the castle's grounds (the rock, its apron, the avenue)?</summary>
        public bool Near(float x, float z, float r = 0f) => Outside(x, z) < r;

        /// <summary>How far a point of the castle's frame is from the level ground (the court, and under the gatehouse).</summary>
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

        // the crags: the middle, the height over the sea, how far they reach across and in, how pointed they are, how much
        // the noise bends them. They rise out of the apron, and all of them out of the sea.
        // (+x is on the left hand of whoever stands before the gate. The massif over the gatehouse with its spire, the cliff the gate is let into, its
        // shoulders, two crags framing the court, the rock behind, and sea stacks standing apart on the apron)
        static readonly (float X, float Z, float H, float RX, float RZ, float Pow, float Bend)[] Crags =
        {
            (0f, 36f, 70f, 34f, 32f, 0.82f, 1f),     // the massif, a spire on it
            (-5f, 44f, 92f, 14f, 14f, 1.25f, 1f),    // the spire
            (0f, 23f, 56f, 28f, 16f, 0.5f, 0.3f),    // the cliff over the gate
            (-35f, 22f, 36f, 22f, 22f, 0.8f, 1f),    // the right shoulder
            (35f, 26f, 42f, 24f, 22f, 0.8f, 1f),     // the left shoulder
            (-26f, -3f, 13f, 12f, 13f, 0.7f, 0.6f),  // beside the court, right
            (26f, -1f, 16f, 13f, 13f, 0.7f, 0.6f),   // beside the court, left
            (8f, 66f, 40f, 26f, 20f, 0.75f, 1f),     // the rock behind
            (-46f, -22f, 15f, 8f, 9f, 0.7f, 0.5f),   // sea stacks
            (48f, -12f, 13f, 8f, 8f, 0.7f, 0.5f),
            (54f, 50f, 22f, 10f, 9f, 0.75f, 0.5f),
        };

        /// <summary>Where the towers stand (NagaPlan): the middle and the radius of a level perch cut into the rock for each, at
        /// the height of the crag there, over the sea. (The spire's first. On the crags' tops, but for two over the
        /// gatehouse, on the massif's flank.)</summary>
        public static readonly (float X, float Z, float R)[] Perches =
        {
            (-5f, 44f, 4.4f), (14f, 18f, 3.4f), (-15f, 17f, 3.2f), (-35f, 22f, 3.8f), (35f, 26f, 4f),
            (-26f, -3f, 3f), (26f, -1f, 3.2f), (8f, 66f, 3.6f), (-46f, -22f, 2.6f), (48f, -12f, 2.4f), (54f, 50f, 2.8f),
        };
        /// <summary>A perch is level this far out past its tower, and meets the rock round it this much further out.</summary>
        public const float PerchRim = 2.2f, PerchEase = 6f;

        /// <summary>Points of the frame the trench must not come to (the crags, the court, the steps and the avenue: it may cut
        /// through the reef round them), and points round the edge of the grounds.</summary>
        internal static readonly List<(float X, float Z)> Core = new(), Outline = new();

        static NagaHold()
        {
            foreach (var c in Crags)
            {
                Core.Add((c.X, c.Z));
                for (int k = 0; k < 12; k++) { float a = MathF.Tau * k / 12f; Core.Add((c.X + MathF.Cos(a) * (c.RX + 8f), c.Z + MathF.Sin(a) * (c.RZ + 8f))); }
            }
            for (float z = HouseDeep; z >= TongueEnd; z -= 6f)
                foreach (float x in new[] { -CourtHalf - 3f, -AvenueHalf - 3f, 0f, AvenueHalf + 3f, CourtHalf + 3f })
                    if (z >= StairFoot || MathF.Abs(x) <= AvenueHalf + 3f) Core.Add((x, z));
            for (int k = 0; k < 32; k++) { float a = MathF.Tau * k / 32f; Outline.Add((MathF.Sin(a) * Grounds, ApronMid + MathF.Cos(a) * Grounds)); }
            for (float z = ApronMid; z >= TongueEnd; z -= 12f) { Outline.Add((-TongueHalf, z)); Outline.Add((TongueHalf, z)); }
            for (int k = 0; k <= 6; k++) { float a = MathF.PI * k / 6f; Outline.Add((MathF.Cos(a) * TongueHalf, TongueEnd - MathF.Sin(a) * TongueHalf)); }
        }

        float[] perchAt;
        int perchSeed;
        /// <summary>The height of each perch (the crag's at its middle).</summary>
        float[] PerchLevels(int seed)
        {
            if (perchAt is float[] p && perchSeed == seed) return p;
            var a = new float[Perches.Length];
            for (int i = 0; i < a.Length; i++) a[i] = Crag(Perches[i].X, Perches[i].Z, seed);
            perchSeed = seed; perchAt = a;
            return a;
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

        /// <summary>The ground at (x, z) with the castle there, where the world's own (the deep seabed) is h.</summary>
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
            // the crags: up out of the apron, cut down to the court beside it and behind the gatehouse; none in front of it
            float c = Crag(lx, lz, seed);
            // (the towers' perches)
            for (int i = 0; i < Perches.Length; i++)
            {
                var p = Perches[i];
                float px = lx - p.X, pz = lz - p.Z, e = p.R + PerchEase, dd = px * px + pz * pz;
                if (dd >= e * e) continue;
                float lv = PerchLevels(seed)[i];
                c = lv + (MathF.Max(c, -ApronDepth) - lv) * Noise.Smooth(p.R + PerchRim, e, MathF.Sqrt(dd));
            }
            if (c > -ApronDepth)
            {
                float front = Noise.Smooth(-CourtDeep - 8f, -CourtDeep + 2f, lz) + Noise.Smooth(CourtHalf + 6f, CourtHalf + 16f, MathF.Abs(lx));
                c = -ApronDepth + (c + ApronDepth) * MathF.Min(1f, front);
                if (c > Ground) c = Ground + (c - Ground) * Noise.Smooth(0f, 5f, d);
                o = MathF.Max(o, c);
            }
            return world + (o - world) * Noise.Smooth(0f, 8f, -outside);
        }
    }

    public static partial class WorldLayout
    {
        /// <summary>The nagas' castle (null: this seed has no place for it, or the world is built with a straight rim).</summary>
        public static NagaHold Naga { get; private set; }
        /// <summary>The rock's middle stands about this far off the coast (to an eighth more): all of its grounds out past where
        /// the storm stood before the sea was made larger (ShoreStorm), and so out of the way of everything laid out along
        /// the coast.</summary>
        public const float NagaOff = 460f;
        /// <summary>What finding its place came to (the tests print it).</summary>
        public static string NagaReport = "";

        /// <summary>Finds the castle's place, once the seed has laid out the valley and the seabed: as far into the sea's
        /// south-east corner as it goes (the opposite corner to Emberhold's), its grounds clear of the storm along the
        /// world's edge, its rock off the trench, on the deep floor (its moat it digs itself).</summary>
        static void PlaceNaga()
        {
            Naga = null; NagaReport = "";
            if (StraightRim) return;
            float best = float.MinValue;
            NagaHold found = null;
            for (float x = -600f; x <= 900f; x += 10f)
                foreach (float o in new[] { NagaOff, NagaOff + 30f, NagaOff + 60f })
                {
                    var h = NagaAt(x, o, out float uneven);
                    if (h == null) continue;
                    float score = x + 0.5f * o - 0.5f * uneven;
                    if (score > best) { best = score; found = h; }
                }
            Naga = found;
            NagaReport = Naga == null ? "no place for the castle" : $"the castle's rock at ({Naga.Rock.X:0}, {Naga.Rock.Z:0}), {-CoastDist(Naga.Rock.X, Naga.Rock.Z):0} m off the coast, score {best:0}";
        }

        /// <summary>The castle whose rock stands o metres off the coast at x, and how uneven the deep round it is; null where
        /// it may not.</summary>
        static NagaHold NagaAt(float x, float o, out float uneven)
        {
            uneven = 0f;
            const float e = 30f;
            // (the way into the rock: straight out from the coast there)
            var seaward = new P2(-(CoastZ(x + e) - CoastZ(x - e)) / (2f * e), 1f).Normalized;
            var rock = new P2(x, CoastZ(x)) + seaward * o;
            var h = new NagaHold { At = rock - seaward * NagaHold.RockBack, In = seaward };
            if (-CoastDist(rock.X, rock.Z) < o - 25f) return null;
            // its grounds out past the shore's storm's water and everything laid out, and clear of the storm along the
            // world's edge (it keeps back only the sea's own: Storm)
            foreach (var (lx, lz) in NagaHold.Outline)
            {
                var q = h.ToWorld(lx, lz);
                if (-CoastDist(q.X, q.Z) < 290f || LaidOutDist(q.X, q.Z) < 200f || EdgeDist(q.X, q.Z) < StormReachMin + StormWidth + 8f) return null;
            }
            // the trench may pass by, through the reef, but not through the rock, the court or the avenue
            foreach (var (lx, lz) in NagaHold.Core)
            {
                var q = h.ToWorld(lx, lz);
                if (TrenchAt(q.X, q.Z) > 0f) return null;
            }
            // the deep floor round the grounds: out on the deep, not on the shelf, and as level as may be
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < 32; k++)
            {
                float a = MathF.Tau * k / 32f;
                var q = h.ToWorld(MathF.Sin(a) * NagaHold.Grounds, NagaHold.ApronMid + MathF.Cos(a) * NagaHold.Grounds);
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
