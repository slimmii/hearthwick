// Emberhold, the dwarves' castle in the mountains: where it stands, and the ground it makes there. It lies in the north-west
// of the world, where the northern wall and the western range meet and no town stands: a level court cut into the foot of
// the slope, a gatehouse let into the rock at its back (its gate is shut), and crags either side of it with the hold's
// towers standing out of them. What is built there is Dwarves/ (DwarfHoldFeature, HoldMeshes); this is the part the
// world is generated from: the site (PlaceHold) and the shape of the rock round it (DwarfHold.Shape, asked by
// WorldGen.BaseHeight).
//
// Like the winding rim it is put down only once the seed has laid out the valley, and changes no ground within HoldClear
// of anything laid out, so a seed's towns, roads and rivers and the ground under them stay what they were
// (WorldLayout.StraightRim builds without it; Tests/ModelTest -- --layout-hash compares the two). Engine-free and a pure
// function of the seed.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    /// <summary>The dwarves' castle: its place and frame (x across, z into the mountain; the gate's threshold is its
    /// origin, its front looks along -z), and the ground about it.</summary>
    public sealed class DwarfHold
    {
        public const string Name = "Emberhold";
        /// <summary>The level court before the gate: half its width, how far it runs out, and half the gatehouse's width
        /// and how far in under it the ground is level too.</summary>
        public const float CourtHalf = 15f, CourtDeep = 27f, HouseHalf = 12.5f, HouseDeep = 9f;
        /// <summary>The ground is as it was this far from the gate, and nothing else is put down within Grounds of it.</summary>
        public const float Reach = 100f, Grounds = 84f;
        /// <summary>The way up to the court is an even slope from this far out.</summary>
        public const float WayFoot = 82f;

        /// <summary>The middle of the gate's threshold, the court's height, and the way into the mountain.</summary>
        public P2 At, In;
        public float Ground;
        /// <summary>The ground's height where the way up begins.</summary>
        public float WayGround;
        /// <summary>The way the front looks (yaw y faces (-sin y, -cos y)).</summary>
        public float Yaw => MathF.Atan2(In.X, In.Z);
        public P2 Front => new(-In.X, -In.Z);

        /// <summary>A point of the hold's own frame in the world.</summary>
        public P2 ToWorld(float x, float z) => new(At.X + x * In.Z + z * In.X, At.Z - x * In.X + z * In.Z);

        /// <summary>A point of the world in the hold's frame.</summary>
        public (float X, float Z) Local(float x, float z)
        {
            float dx = x - At.X, dz = z - At.Z;
            return (dx * In.Z - dz * In.X, dx * In.X + dz * In.Z);
        }

        /// <summary>Is (x, z) within r of the hold's grounds (the court, the gatehouse, its crags)?</summary>
        public bool Near(float x, float z, float r = 0f)
        {
            float dx = x - At.X, dz = z - At.Z, a = Grounds + r;
            return dx * dx + dz * dz < a * a;
        }

        /// <summary>How far a point of the hold's frame is from the level ground (the court, and under the gatehouse).</summary>
        public static float OffLevel(float lx, float lz)
        {
            float Rect(float half, float z0, float z1)
            {
                float dx = MathF.Max(0f, MathF.Abs(lx) - half), dz = MathF.Max(0f, MathF.Max(z0 - lz, lz - z1));
                return MathF.Sqrt(dx * dx + dz * dz);
            }
            // (the heights are two metres apart: the ground is level that much further out than the paving)
            return MathF.Min(Rect(CourtHalf + 2.9f, -CourtDeep - 2.9f, 2.5f), Rect(HouseHalf, 0f, HouseDeep));
        }

        // the crags: the middle, the height over the court, how far they reach across and in, how pointed they are.
        // (+x is on the left hand of whoever stands before the gate: the great crag with most of the towers is on the
        // right, a lower mass on the left, and the rock over the gatehouse behind)
        static readonly (float X, float Z, float H, float RX, float RZ, float Pow)[] Crags =
        {
            (-41f, 21f, 108f, 38f, 42f, 1.12f),  // the great crag, a spire
            (-58f, 6f, 40f, 27f, 30f, 0.9f),     // its shoulder, out to the side
            (-27f, -7f, 27f, 17f, 19f, 0.8f),    // its foot beside the court
            (42f, 22f, 62f, 38f, 40f, 0.85f),    // the left mass
            (28f, 1f, 34f, 19f, 22f, 0.75f),     // its foot beside the court
            (2f, 34f, 64f, 44f, 30f, 0.7f),      // the rock behind and over the gatehouse
        };

        /// <summary>How high the crags stand over the court at a point of the hold's frame (0: no rock of the hold's).</summary>
        static float Rock(float lx, float lz, int seed)
        {
            // (warped, so no crag is a cone; its ribs run down it)
            float wx = lx + Noise.Fbm(lx / 24f, lz / 24f, seed + 341, 2) * 9f, wz = lz + Noise.Fbm(lx / 24f, lz / 24f, seed + 342, 2) * 9f;
            float h = 0f;
            foreach (var c in Crags)
            {
                float u = (wx - c.X) / c.RX, v = (wz - c.Z) / c.RZ, d = MathF.Sqrt(u * u + v * v);
                if (d < 1f) h = MathF.Max(h, c.H * MathF.Pow(1f - d, c.Pow));
            }
            if (h <= 0f) return 0f;
            h += (Noise.Ridge(lx / 15f, lz / 15f, seed + 343, 2) - 0.45f) * (7f + 6f * Noise.Smooth(30f, 70f, h)) * Noise.Smooth(0f, 14f, h);
            // ledges, as everywhere in these mountains: bands of cliff with a step between them
            const float step = 15f, share = 0.5f, rise = 0.16f;
            float phase = Noise.Fbm(lx / 40f, lz / 40f, seed + 344, 2) * 6f;
            float t = (h + phase) / step, k = MathF.Floor(t), f = t - k;
            float g = f < share ? rise * f / share : rise + (1f - rise) * Noise.Smooth(share, 1f, f);
            // (fewer the higher: the spire runs up to a point)
            return MathF.Max(0f, h + ((k + g) * step - phase - h) * 0.75f * Noise.Smooth(4f, 12f, h) * (1f - 0.6f * Noise.Smooth(45f, 80f, h)));
        }

        /// <summary>The ground at (x, z) with the hold there, where the world's own is h.</summary>
        public float Shape(float x, float z, float h)
        {
            float far = (new P2(x, z) - At).Length;
            if (far >= Reach) return h;
            float mask = Noise.Smooth(Reach, Reach - 16f, far) * Noise.Smooth(WorldLayout.HoldClear, WorldLayout.HoldClear + 16f, WorldLayout.LaidOutDist(x, z) + MathF.Max(0f, -WorldLayout.HalfSize - z));
            if (mask <= 0f) return h;
            var (lx, lz) = Local(x, z);
            float d = OffLevel(lx, lz);
            // out in front: no steeper up or down from the court than one walks
            float front = Math.Clamp(h, Ground - (0.4f + 0.008f * d) * d, Ground + 0.5f * d);
            // beside it and behind, the mountain as it is, down to the court in a few metres
            float back = h > Ground ? Ground + (h - Ground) * Noise.Smooth(0f, 6f, d) : front;
            float o = front + (back - front) * Noise.Smooth(-CourtDeep - 4f, -CourtDeep + 12f, lz);
            // the way up: an even slope, eased into the ground either side of it
            const float foot = CourtDeep + 2.9f;
            float way = Noise.Smooth(15f, 5.5f, MathF.Abs(lx)) * Noise.Smooth(-WayFoot, -WayFoot + 9f, lz) * (d > 0f && lz < -CourtDeep ? 1f : 0f);
            if (way > 0f) o += (Ground + (WayGround - Ground) * Math.Clamp((-lz - foot) / (WayFoot - foot), 0f, 1f) - o) * way;
            float rock = Rock(lx, lz, WorldLayout.Seed);
            if (rock > 0f) o = MathF.Max(o, Ground + rock * Noise.Smooth(0f, 5.5f, d));
            return h + (o - h) * mask;
        }
    }

    public static partial class WorldLayout
    {
        /// <summary>The dwarves' castle (null: this seed has no place for it, or the world is built with a straight rim).</summary>
        public static DwarfHold Hold { get; private set; }
        /// <summary>The hold leaves the ground as it is within this of anything the seed laid out.</summary>
        public const float HoldClear = 62f;
        /// <summary>What finding its place came to (the tests print it).</summary>
        public static string HoldReport = "";

        /// <summary>Finds the hold's place, once the seed has laid out the valley and the ranges stand: at the foot of the
        /// mountains in the north-west, the nearer the corner the better, with high rock behind it, a slope one walks up in
        /// front, clear of the storm, the peaks and everything laid out.</summary>
        static void PlaceHold()
        {
            Hold = null; HoldReport = "";
            if (StraightRim) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const float step = 10f;
            const int nx = 62, nz = 42;
            float best = float.MinValue;
            // (a steeper way up where there is no other)
            foreach (float steep in new[] { 0.5f, 0.68f })
            {
                var found = new (float Score, DwarfHold H)[nz];
                System.Threading.Tasks.Parallel.For(0, nz, j =>
                {
                    for (int i = 0; i < nx; i++)
                    {
                        var p = new P2(-930f + i * step, -1150f + j * step);
                        var h = HoldAt(p, steep, out float score);
                        if (h != null && (found[j].H == null || score > found[j].Score)) found[j] = (score, h);
                    }
                });
                foreach (var (score, h) in found) if (h != null && score > best) { best = score; Hold = h; }
                if (Hold != null) break;
            }
            HoldReport = Hold == null ? "no place for the hold" : $"the hold at ({Hold.At.X:0}, {Hold.At.Z:0}), {Hold.Ground:0} m up, score {best:0}, in {sw.ElapsedMilliseconds} ms";
        }

        /// <summary>The hold with its gate at p (the way up rises `steep` at most), and how good a place that is; null where it
        /// may not stand.</summary>
        static DwarfHold HoldAt(P2 p, float steep, out float score)
        {
            score = 0f;
            float into = Into(p.X, p.Z);
            if (into < -70f || into > 6f || LaidOutDist(p.X, p.Z) + MathF.Max(0f, -HalfSize - p.Z) < HoldClear + 46f) return null;
            foreach (var pk in Peaks) if ((pk.At - p).Length < 230f) return null;
            // into the mountain, and a little away from the middle of the valley (so it is seen from there)
            const float e = 60f;
            var g = new P2(Into(p.X + e, p.Z) - Into(p.X - e, p.Z), Into(p.X, p.Z + e) - Into(p.X, p.Z - e));
            if (g.Length < 20f) return null;
            var way = g.Normalized * 0.7f + (p - Plaza).Normalized * 0.3f;
            var h = new DwarfHold { At = p, In = way.Normalized };
            foreach (var (x, z) in new[] { (0f, 0f), (0f, -30f), (-50f, 5f), (50f, 5f), (0f, -70f) })
            {
                var q = h.ToWorld(x, z);
                if (Storm(q.X, q.Z) > 0f) return null;
            }
            foreach (var (x, z) in new[] { (-14f, -DwarfHold.CourtDeep), (14f, -DwarfHold.CourtDeep) })
            {
                var q = h.ToWorld(x, z);
                if (LaidOutDist(q.X, q.Z) + MathF.Max(0f, -HalfSize - q.Z) < HoldClear + 18f) return null;
            }
            var far = h.ToWorld(0f, 45f);
            if (Storm(far.X, far.Z) > 0.4f) return null;
            float G(float x, float z) { var q = h.ToWorld(x, z); return WorldGen.BaseHeight(q.X, q.Z); }
            // the court lies a little over the ground at its outer edge, and is cut into the slope at its back
            float edge = (G(-10f, -DwarfHold.CourtDeep) + G(0f, -DwarfHold.CourtDeep) + G(10f, -DwarfHold.CourtDeep)) / 3f;
            h.Ground = edge + 1.2f;
            if (h.Ground < 6f) return null;
            h.WayGround = G(0f, -DwarfHold.WayFoot);
            float cut = G(0f, 0f) - h.Ground, down = (h.Ground - h.WayGround) / (DwarfHold.WayFoot - DwarfHold.CourtDeep - 2.9f);
            if (cut < -5f || down > 0.42f || down < -0.05f) return null;
            // (one walks it, and on from the foot of it: less of it is shaped near what is laid out)
            float most = 0f;
            foreach (float x in new[] { -3f, 3f })
            {
                float was = h.Ground;
                for (float z = DwarfHold.CourtDeep; z <= DwarfHold.WayFoot + 72f; z += 4f)
                {
                    var q = h.ToWorld(x, -z);
                    float at = h.Shape(q.X, q.Z, WorldGen.BaseHeight(q.X, q.Z));
                    float rise = MathF.Abs(at - was) / 4f;
                    if (rise > (z < DwarfHold.WayFoot ? steep : 0.75f)) return null;
                    if (z < DwarfHold.WayFoot) most = MathF.Max(most, rise);
                    was = at;
                }
            }
            float back = 0f;
            foreach (float x in new[] { -30f, 0f, 30f }) back += (G(x, 55f) + G(x, 90f)) / 6f;
            back -= h.Ground;
            if (back < 22f) return null;
            score = MathF.Min(back, 110f) - 0.22f * (p.X + p.Z) - 1.2f * MathF.Abs(cut - 10f) - 100f * MathF.Max(0f, most - 0.3f);
            return h;
        }
    }
}
