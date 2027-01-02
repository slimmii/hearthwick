// The terrain heights: gentle hills (flatter around Hearthwick), broad uplands farther out, ridges along the west and
// east edges of the world, the mountains in the north (Mountains: a wall of rock, and behind it terraces of cliffs and
// ledges rising to the peaks), the sea along the south (sandy beaches and rocky cliffs), rivers carved down to a
// water level that only falls downstream (in soft valleys), the lake, flat pads for every plaza and lot, and the railway's
// bed (embankments and cuttings at a gentle grade, raised platforms at the stations; left alone where it crosses water or
// a deep dip, which get bridges). Engine-free and deterministic (own noise), so tests can check it and every machine gets
// the same world.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Hearthwick.World
{
    public static class Noise
    {
        internal static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
            }
        }

        public static float Value(float x, float y, int seed)
        {
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed), c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);
            return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
        }

        /// <summary>Fractal value noise in -1..1.</summary>
        public static float Fbm(float x, float y, int seed, int octaves = 5)
        {
            float s = 0, amp = 1, tot = 0, f = 1;
            for (int i = 0; i < octaves; i++)
            {
                s += (Value(x * f, y * f, seed + i * 31) * 2 - 1) * amp;
                tot += amp; amp *= 0.5f; f *= 2.03f;
            }
            return s / tot;
        }

        public static float Ridge(float x, float y, int seed, int octaves = 4)
        {
            float s = 0, amp = 1, tot = 0, f = 1;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1 - MathF.Abs(Value(x * f, y * f, seed + i * 57) * 2 - 1);
                s += n * n * amp; tot += amp; amp *= 0.5f; f *= 2.1f;
            }
            return s / tot;
        }

        public static float Smooth(float e0, float e1, float x)
        {
            float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
            return t * t * (3 - 2 * t);
        }
    }

    public sealed class Heightfield
    {
        /// <summary>Samples along x and along z (the world is longer north to south: the mountains). H is row by row from
        /// the north edge: H[iz * NX + ix].</summary>
        public readonly int NX = WorldLayout.SamplesX, NZ = WorldLayout.SamplesZ;
        public readonly float[] H;
        public readonly Dictionary<string, float> LotHeight = new();
        /// <summary>Each town's plaza height (by town id).</summary>
        public readonly Dictionary<string, float> PlazaHeights = new();
        public float PlazaHeight => PlazaHeights.TryGetValue("hearthwick", out var h) ? h : 2f;
        /// <summary>Every river's water level every RiverStep metres along it (WorldLayout.Rivers order).</summary>
        public readonly List<float[]> RiverLevels = new();
        public const float RiverStep = 4f;
        /// <summary>What digging the ponds the rivers spring from changed (by sample: the height before and after), so a pond is
        /// filled in again where a brook comes down to the river instead (World/Headwaters.cs).</summary>
        public readonly Dictionary<int, (float Before, float After)> PondDug = new();
        public float LakeLevel = WorldLayout.WaterLevel;
        /// <summary>The top of the rails at every railway point (WorldLayout.Rail.Points).</summary>
        public float[] RailTop = Array.Empty<float>();
        /// <summary>Stretches of the railway on bridges (along from, along to): over water or a deep dip.</summary>
        public readonly List<(float From, float To)> RailBridges = new();
        /// <summary>The ground under the sleepers lies this far below the top of the rails.</summary>
        public const float RailBedDrop = 0.45f;
        /// <summary>A station platform's top above the top of the rails.</summary>
        public const float PlatformRise = 0.12f;

        /// <summary>The generated height of every sample something changed later (the player's plots), by sample index.</summary>
        public readonly Dictionary<int, float> Pristine = new();

        public Heightfield() { H = new float[NX * NZ]; }

        /// <summary>These heights as they would be without the dwarves' hold (these very ones when there is none). What was
        /// laid out on the mountains before it was there looks for its places on them, and then keeps off it: so it finds
        /// the same ones everywhere else.</summary>
        public Heightfield WithoutHold()
        {
            if (WorldLayout.Hold is not DwarfHold hold) return this;
            var o = new Heightfield { LakeLevel = LakeLevel };
            Array.Copy(H, o.H, H.Length);
            foreach (var (i, h) in Pristine) o.H[i] = h;
            for (int iz = SampleZ(hold.At.Z - DwarfHold.Reach); iz <= SampleZ(hold.At.Z + DwarfHold.Reach) + 1 && iz < NZ; iz++)
                for (int ix = SampleX(hold.At.X - DwarfHold.Reach); ix <= SampleX(hold.At.X + DwarfHold.Reach) + 1 && ix < NX; ix++)
                {
                    float x = WorldX(ix), z = WorldZ(iz), plain = WorldGen.BaseHeight(x, z, false), with = hold.Shape(x, z, plain);
                    if (with == plain) continue;
                    // (nothing else shapes the ground where the hold does: it keeps off whatever is laid out)
                    ref float h = ref o.H[iz * NX + ix];
                    h = h == with ? plain : h + (plain - with);
                }
            return o;
        }

        /// <summary>The index of the sample at or before world coordinate x / z (clamped).</summary>
        public int SampleX(float x) => Math.Clamp((int)MathF.Floor((x + WorldLayout.HalfSize) / WorldLayout.Cell), 0, NX - 1);
        public int SampleZ(float z) => Math.Clamp((int)MathF.Floor((z - WorldLayout.MinZ) / WorldLayout.Cell), 0, NZ - 1);

        public static float WorldX(int ix) => -WorldLayout.HalfSize + ix * WorldLayout.Cell;
        public static float WorldZ(int iz) => WorldLayout.MinZ + iz * WorldLayout.Cell;

        public float Sample(int ix, int iz) => H[Math.Clamp(iz, 0, NZ - 1) * NX + Math.Clamp(ix, 0, NX - 1)];

        /// <summary>Ground height at a world point (bilinear between samples).</summary>
        public float Height(float x, float z)
        {
            float fx = (x + WorldLayout.HalfSize) / WorldLayout.Cell, fz = (z - WorldLayout.MinZ) / WorldLayout.Cell;
            int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
            float tx = fx - ix, tz = fz - iz;
            // the same triangle split as the terrain mesh (diagonal from (0,0) to (1,1)) so things sit exactly on it
            float h00 = Sample(ix, iz), h10 = Sample(ix + 1, iz), h01 = Sample(ix, iz + 1), h11 = Sample(ix + 1, iz + 1);
            if (tx >= tz) return h00 + (h10 - h00) * tx + (h11 - h10) * tz;
            return h00 + (h11 - h01) * tx + (h01 - h00) * tz;
        }

        /// <summary>Surface normal (x, y, z) at a world point.</summary>
        public (float X, float Y, float Z) Normal(float x, float z)
        {
            float e = WorldLayout.Cell;
            float hx = Height(x + e, z) - Height(x - e, z), hz = Height(x, z + e) - Height(x, z - e);
            float nx = -hx, ny = 2 * e, nz = -hz;
            float l = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
            return (nx / l, ny / l, nz / l);
        }

        /// <summary>Slope 0 (flat) .. 1 (vertical).</summary>
        public float Slope(float x, float z) => 1f - Normal(x, z).Y;

        /// <summary>The ground's rise per metre east and south at a point: the slope of the very triangle the point is on
        /// (the terrain mesh's and the collision's), where Normal looks two metres either way.</summary>
        public (float X, float Z) Gradient(float x, float z)
        {
            float fx = (x + WorldLayout.HalfSize) / WorldLayout.Cell, fz = (z - WorldLayout.MinZ) / WorldLayout.Cell;
            int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
            float h00 = Sample(ix, iz), h10 = Sample(ix + 1, iz), h01 = Sample(ix, iz + 1), h11 = Sample(ix + 1, iz + 1);
            return fx - ix >= fz - iz ? ((h10 - h00) / WorldLayout.Cell, (h11 - h10) / WorldLayout.Cell) : ((h11 - h01) / WorldLayout.Cell, (h01 - h00) / WorldLayout.Cell);
        }

        /// <summary>How steep the ground is at a point, in degrees from level (0 flat .. 90 a wall): of the triangle the
        /// point is on.</summary>
        public float Steepness(float x, float z)
        {
            var (gx, gz) = Gradient(x, z);
            return MathF.Atan(MathF.Sqrt(gx * gx + gz * gz)) * (180f / MathF.PI);
        }

        public float RiverLevelAt(RiverPath r, float along)
        {
            if (r == null || r.Index >= RiverLevels.Count) return LakeLevel;
            var lv = RiverLevels[r.Index];
            float f = along / r.LevelStep;
            int i = Math.Clamp((int)f, 0, lv.Length - 1);
            int j = Math.Min(i + 1, lv.Length - 1);
            return lv[i] + (lv[j] - lv[i]) * Math.Clamp(f - i, 0, 1);
        }

        /// <summary>A river's spring pond level (its first water level).</summary>
        public float SpringLevel(RiverPath r) => r.Index < RiverLevels.Count ? RiverLevels[r.Index][0] : LakeLevel;

        /// <summary>The water surface height at a point, or float.NaN when there is no water (sea, lake, river, pond).</summary>
        public float WaterAt(float x, float z)
        {
            var p = new P2(x, z);
            float ground = Height(x, z);
            float d = WorldLayout.RiverDist(p, out var river, out float along);
            if (river != null && d < river.HalfWidthAt(along) + 1.5f)
            {
                float lvl = RiverLevelAt(river, along);
                // (where a brook falls there is no water to stand in, and none hangs in the air beside a step: a brook is
                // nowhere dug this deep)
                if (lvl > ground && !(river.Brook && (lvl - ground > 1.5f || river.FallAt(along) != null))) return lvl;
            }
            foreach (var r in WorldLayout.Rivers)
                if (r.SpringRadius > 0 && (p - r.Spring).Length < r.SpringRadius + 1f && SpringLevel(r) > ground) return SpringLevel(r);
            if (ground < LakeLevel) return LakeLevel;
            return float.NaN;
        }

        /// <summary>The top of the rails at a distance along the railway.</summary>
        public float RailAt(float along)
        {
            var rail = WorldLayout.Rail;
            if (RailTop.Length == 0) return 0f;
            float f = rail.Wrap(along) / rail.StepLen;
            int i = (int)f % RailTop.Length, j = (i + 1) % RailTop.Length;
            return RailTop[i] + (RailTop[j] - RailTop[i]) * (f - (int)f);
        }

        /// <summary>Is this stretch of the railway on a bridge?</summary>
        public bool OnRailBridge(float along)
        {
            foreach (var (a, b) in RailBridges) if (along >= a && along <= b) return true;
            return false;
        }
    }

    public static class WorldGen
    {
        public static int Seed => WorldLayout.Seed;

        /// <summary>The terrain before the roads, rivers, the lake and the flat pads (the coast, the mountains and the
        /// dwarves' hold in them included, and the nereids' rock out at sea).</summary>
        public static float BaseHeight(float x, float z, bool withHold = true)
        {
            float h = Mountains(x, z, Lowland(x, z), true);
            if (WorldLayout.Palace is NereidPalace palace) h = palace.Shape(x, z, h);
            return withHold && WorldLayout.Hold is DwarfHold hold ? hold.Shape(x, z, h) : h;
        }

        /// <summary>The ground the northern mountains stand on: the valley with its coast, and the ranges on its sides.</summary>
        static float Lowland(float x, float z) => Sides(x, z, Shore(x, z));

        /// <summary>The valley's ground with its coast, before any mountains.</summary>
        static float Shore(float x, float z) => Coast(x, z, Inland(x, z));

        /// <summary>The mountains' ground without the summits' flat tops (the layout finds the summits on it).</summary>
        public static float MountainGround(float x, float z) => Mountains(x, z, Inland(x, z), false);

        /// <summary>The mountains' terraces: a band of rock every so many metres of height (a fifth more or less from
        /// place to place), a ledge's share of each band (the rest is the cliff) and how much of the band's height the
        /// ledge takes.</summary>
        public const float TerraceStep = 22f, LedgeShare = 0.82f, LedgeRise = 0.2f;
        /// <summary>The wall of rock the mountains begin with.</summary>
        public const float FrontWall = 15f;

        /// <summary>The ground of the mountains (north of WorldLayout.MountainFront), on top of the uplands h the valley's
        /// noise makes there: the front wall, a massif that rises northward in swells and ridges to the peaks' cones, cut
        /// into terraces (walkable ledges with cliffs between them, their levels wandering so ledges ramp into each
        /// other), softened into gullies one can walk up here and there, craggy on the cliffs, and a rim round the world's
        /// edge that stands above all of it. caps: the peaks' flat summits.</summary>
        static float Mountains(float x, float z, float h, bool caps)
        {
            float into = WorldLayout.MountainFront(x) - z;
            if (into <= 0f) return h;
            int s = Seed;
            // (how far into the massif: from the straight line it is laid out from, not from the winding front)
            float deep = MathF.Max(0f, WorldLayout.MassifLine(x) - z);
            float w = Noise.Smooth(0f, 160f, deep);
            // (the massif is laid out on a warped plan, so the peaks are not round cones and the ridges wind)
            float wx = x + Noise.Fbm(x / 210f, z / 210f, s + 209, 3) * 70f, wz = z + Noise.Fbm(x / 210f, z / 210f, s + 210, 3) * 70f;
            float m = 40f * Noise.Smooth(60f, 520f, deep)
                + Noise.Fbm(wx / 420f, wz / 420f, s + 201, 4) * 30f * w
                + Noise.Ridge(wx / 240f, wz / 240f, s + 202, 4) * 55f * w;
            float nearPeak = 0f, byPeak = 0f;
            foreach (var p in WorldLayout.Peaks)
            {
                byPeak = MathF.Max(byPeak, Noise.Smooth(280f, 140f, new P2(x - p.Cone.X, z - p.Cone.Z).Length));
                // (each peak is longer one way than the other)
                float dx = wx - p.Cone.X, dz = wz - p.Cone.Z;
                float u = dx * p.AxisX + dz * p.AxisZ, v = (dz * p.AxisX - dx * p.AxisZ) * p.Stretch;
                float d2 = u * u + v * v;
                if (d2 >= p.Radius * p.Radius) continue;
                float e = 1f - MathF.Sqrt(d2) / p.Radius;
                m += p.Rise * MathF.Pow(e, 1.6f);
                nearPeak = MathF.Max(nearPeak, Noise.Smooth(0.35f, 0.6f, e));
            }
            // (the rim follows the world's outline, corners rounded, and stands further in where the storm does. Round a
            // peak it is the plain one along the world's straight edges instead: it would stand above a peak near the
            // edge otherwise, and the summit would be on the rim)
            float rim = Noise.Smooth(190f, 40f, WorldLayout.EdgeDist(x, z) - (WorldLayout.StormReach(x, z) - 60f));
            if (byPeak > 0f)
                rim += (MathF.Max(Noise.Smooth(WorldLayout.HalfSize - 190f, WorldLayout.HalfSize - 40f, MathF.Abs(x)),
                    Noise.Smooth(WorldLayout.MinZ + 190f, WorldLayout.MinZ + 40f, z)) - rim) * byPeak;
            m += MathF.Pow(rim, 1.3f) * 120f * Noise.Smooth(0f, 60f, deep);
            float raw = h + m + FrontWall * Noise.Smooth(0f, 7f, into);
            // the front: a wall up from the valley's ground at its foot (higher here, lower there), a shelf on top of it,
            // and only behind that the massif. So the first climb is the wall and no more, wherever one starts, and the
            // wall stands whatever the valley's ground does north of its foot (where that dips away there would be a way
            // in on foot)
            if (into < 70f)
            {
                float wall = FrontWall * (1f + 0.22f * Noise.Fbm(x / 90f, 3.3f, s + 212, 2));
                float shelf = Lowland(x, WorldLayout.MountainFront(x)) + wall * Noise.Smooth(0f, 7f, into) + 0.1f * into;
                raw = shelf + (MathF.Max(raw, shelf) - shelf) * Noise.Smooth(12f, 70f, into);
            }
            float o = Terraces(x, z, raw, into, w, nearPeak);
            if (caps)
                foreach (var p in WorldLayout.Peaks)
                {
                    // (level a sample further out than the summit's radius, so the ground between the samples is level too)
                    float dx = x - p.At.X, dz = z - p.At.Z, d2 = dx * dx + dz * dz, flat = WorldLayout.SummitRadius + 1.5f * WorldLayout.Cell, r = flat + WorldLayout.SummitRadius;
                    if (d2 < r * r) o += (p.Height - o) * Noise.Smooth(r, flat, MathF.Sqrt(d2));
                }
            return o;
        }

        /// <summary>Cuts a mountain's ground into terraces: bands of rock, each a walkable ledge and a cliff up to the
        /// next (their levels wander, so ledges ramp into each other), melted into gullies one can walk up here and
        /// there (never right behind the wall, into metres in, and never on the last of a peak), with crags on the
        /// cliffs and small bumps everywhere. w: how much of the massif's roughness there is here (0 at its foot).</summary>
        static float Terraces(float x, float z, float raw, float into, float w, float nearPeak)
        {
            int s = Seed;
            float step = TerraceStep * (1f + 0.2f * Noise.Fbm(x / 560f, z / 560f, s + 211, 2));
            float phase = Noise.Fbm(x / 150f, z / 150f, s + 203, 2) * 9f;
            float broken = (Noise.Ridge(x / 26f, z / 26f, s + 207, 2) - 0.45f) * 9f + Noise.Fbm(x / 64f, z / 64f, s + 208, 2) * 12f;
            float t = (raw + phase + broken * w) / step, k = MathF.Floor(t), f = t - k;
            float g = f < LedgeShare ? LedgeRise * f / LedgeShare : LedgeRise + (1f - LedgeRise) * Noise.Smooth(LedgeShare, 1f, f);
            float terraced = (k + g) * step - phase;
            // (gullies: where this noise is low the bands melt into a slope one can walk; never right behind the front
            // wall, and never on the last of a peak)
            float sharp = Noise.Smooth(0.30f, 0.42f, Noise.Fbm(x / 130f, z / 130f, s + 204, 3) * 0.5f + 0.5f);
            sharp = MathF.Max(sharp, nearPeak) * Noise.Smooth(8f, 40f, into);
            float o = raw + (terraced - raw) * sharp;
            // crags on the cliffs, small bumps everywhere
            float cliff = Noise.Smooth(LedgeShare, LedgeShare + 0.05f, f) * Noise.Smooth(1f, 0.95f, f) * sharp;
            o += (Noise.Ridge(x / 19f, z / 19f, s + 205, 3) - 0.4f) * 3f * cliff;
            o += Noise.Fbm(x / 11f, z / 11f, s + 206, 2) * 0.35f * w;
            return o;
        }

        /// <summary>How much higher the side ranges get, a few hundred metres in from their wall (the rim's ramp does
        /// not rise under them: Rim).</summary>
        public const float SideRise = 95f;

        /// <summary>The ranges on the valley's west and east side (WorldLayout.SideFront is their foot), on top of the
        /// valley's ground h with its rim: what the north has, smaller. A wall of rock from the valley floor (or from the
        /// strand, where the range meets the sea), a shelf on top of it, and behind that a massif that rises in swells
        /// and ridges, cut into terraces, up into the storm at the world's end. Behind the northern front they run out:
        /// the northern mountains stand on them there, and are what they were from their own shelf on.</summary>
        static float Sides(float x, float z, float h)
        {
            bool east = x > 0f;
            float foot = WorldLayout.SideFront(z, east);
            float land = MathF.Abs(x) - foot;
            if (land <= 0f) return h;
            float shore = WorldLayout.CoastDist(x, z) - WorldLayout.SideStrand;
            float into = MathF.Min(land, shore);
            if (into <= 0f) return h;
            float keep = Noise.Smooth(70f, 0f, WorldLayout.MountainFront(x) - z);
            if (keep <= 0f) return h;
            int s = Seed;
            float w = Noise.Smooth(0f, 160f, into);
            // (the same warped plan and the same swells and ridges as the north's massif)
            float wx = x + Noise.Fbm(x / 210f, z / 210f, s + 209, 3) * 70f, wz = z + Noise.Fbm(x / 210f, z / 210f, s + 210, 3) * 70f;
            float m = SideRise * Noise.Smooth(20f, 330f, into)
                + Noise.Fbm(wx / 420f, wz / 420f, s + 201, 4) * 30f * w
                + Noise.Ridge(wx / 240f, wz / 240f, s + 202, 4) * 45f * w;
            float raw = h + m + FrontWall * Noise.Smooth(0f, 7f, into);
            if (into < 70f)
            {
                // the ground at the wall's foot: straight in toward the valley, or straight down to the strand where the
                // sea is nearer (and both near the corner, where the wall comes down to the water)
                float footH = Shore(east ? foot : -foot, z);
                float bySea = Noise.Smooth(-20f, 20f, land - shore);
                if (bySea > 0f) footH += (Shore(x, z + shore) - footH) * bySea;
                float wall = FrontWall * (1f + 0.22f * Noise.Fbm(z / 90f, east ? 5.3f : 9.7f, s + 213, 2));
                float shelf = footH + wall * Noise.Smooth(0f, 7f, into) + 0.1f * into;
                raw = shelf + (MathF.Max(raw, shelf) - shelf) * Noise.Smooth(12f, 70f, into);
            }
            float o = Terraces(x, z, raw, into, w, 0f);
            return h + (o - h) * keep;
        }

        static float Inland(float x, float z)
        {
            float r = MathF.Sqrt(x * x + z * z);
            float scale = 0.28f + 0.72f * Noise.Smooth(50, 280, r);
            float h = 5f;
            h += Noise.Fbm(x / 300f, z / 300f, Seed, 5) * 17f * scale;
            h += Noise.Fbm(x / 70f, z / 70f, Seed + 5, 3) * 2.8f * scale;
            // broad uplands and lowlands farther out
            h += Noise.Fbm(x / 700f, z / 700f, Seed + 3, 3) * 14f * Noise.Smooth(220, 520, r);
            h += Rim(x, z);
            // a few hills inside, the Windy Ridge east of the village
            float ridgeD = new P2(x - 270, z + 70).Length;
            h += Noise.Smooth(120, 20, ridgeD) * 14f;
            // no stray lakes inland: low ground eases toward 2 m above the sea instead of dipping under it
            if (h < 4f) h = 2f + 2f * MathF.Exp((h - 4f) * 0.5f);
            return h;
        }

        /// <summary>The edge of the world: how much the rim lifts the ground. Ridges to the west and east, and in the
        /// north the uplands the mountains stand on (they begin further north where the front has a bay, so they wind
        /// with it; and the rim winds, where nothing is laid out: WorldLayout.RimOut).</summary>
        static float RimAt(float x, float z)
        {
            float edge = Noise.Smooth(790, 990, WorldLayout.RimOut(x, z));
            return edge > 0 ? MathF.Pow(edge, 1.4f) * (55f + 55f * Noise.Ridge(x / 160f, z / 160f, Seed + 9)) : 0f;
        }

        /// <summary>The same, but in a range on the valley's side the rim rises no further than at the foot of the
        /// range's wall: the range is a massif of its own from there (Sides), not the rim's steep ramp. Behind the
        /// northern front it is the rim again, where the northern mountains stand on it.</summary>
        static float Rim(float x, float z)
        {
            float rim = RimAt(x, z);
            float foot = WorldLayout.SideFront(z, x > 0f);
            if (MathF.Abs(x) > foot)
            {
                float keep = Noise.Smooth(70f, 0f, WorldLayout.MountainFront(x) - z);
                if (keep > 0f) rim += (RimAt(x > 0f ? foot : -foot, z) - rim) * keep;
            }
            return rim;
        }

        /// <summary>Shapes the ground toward the sea: a beach sloping into the water, or (where a noise says so) a cliff; out
        /// past the shallows the seabed (WorldLayout.Seabed.cs).</summary>
        static float Coast(float x, float z, float h)
        {
            float dc = WorldLayout.CoastDist(x, z);
            if (dc > 150f) return h;
            float cliff = Noise.Smooth(0.08f, 0.38f, Noise.Fbm(x / 240f, 7.5f, Seed + 21, 2));
            float beach = dc >= 0 ? 0.25f + dc * 0.05f : dc * 0.09f;
            float top = MathF.Max(h, 7f + 7f * cliff);
            float cliffP = dc >= 7f ? top : dc >= 0 ? -2.5f + (top + 2.5f) * Noise.Smooth(0f, 7f, dc) : -2.5f + dc * 0.12f;
            float shore = beach + (cliffP - beach) * cliff;
            shore = MathF.Max(shore, -16f + Noise.Fbm(x / 60f, z / 60f, Seed + 23, 2) * 2f);
            // (out past the shallows the seabed has a shape of its own: a shelf, the drop-off, the deep)
            if (dc <= 0) return WorldLayout.SeabedHeight(x, z, shore);
            return shore + (h - shore) * Noise.Smooth(30f, 150f, dc);
        }

        public static Heightfield Generate()
        {
            WorldLayout.Ensure();
            Headwaters.Clear();
            Sledding.Model.SledRun.Clear();
            var hf = new Heightfield();
            int n = hf.NX, nz = hf.NZ;
            Parallel.For(0, nz, iz =>
            {
                for (int ix = 0; ix < n; ix++)
                    hf.H[iz * n + ix] = BaseHeight(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
            });
            // the roads follow a smoothed ground (a box blur of 16 m) so they do not climb every bump
            var blur = Blur(hf.H, n, nz, 4);

            // flat pads: their heights from the base terrain
            foreach (var t in WorldLayout.Towns) hf.PlazaHeights[t.Id] = MathF.Max(1.8f, BaseHeight(t.Center.X, t.Center.Z));
            foreach (var lot in WorldLayout.Lots)
                hf.LotHeight[lot.Id] = MathF.Max(1.6f, BaseHeight(lot.Center.X, lot.Center.Z));
            LevelNeighbours(hf);

            // every river's water level: the base terrain along it minus a bank, never rising downstream, reaching the
            // lake or the sea at sea level (the lake's outlet stays at sea level all the way)
            foreach (var river in WorldLayout.Rivers)
            {
                float len = river.Length;
                var lv = new List<float>();
                float level = float.MaxValue;
                for (float s = 0; s <= len + Heightfield.RiverStep; s += Heightfield.RiverStep)
                {
                    var p = WorldLayout.PolyAt(river.Points, s);
                    level = MathF.Min(level, BaseHeight(p.X, p.Z) - 1.6f);
                    float toEnd = len - s;
                    float l = MathF.Max(level, WorldLayout.WaterLevel);
                    if (toEnd < 80f) l = WorldLayout.WaterLevel + (l - WorldLayout.WaterLevel) * Noise.Smooth(0, 80, toEnd);
                    if (river.Flat) l = WorldLayout.WaterLevel;
                    lv.Add(l);
                }
                hf.RiverLevels.Add(lv.ToArray());
            }

            RailProfile(hf, blur);

            // everything but the railway: roads, pads, rivers, ponds, the lake
            Parallel.For(0, nz, iz =>
            {
                for (int ix = 0; ix < n; ix++)
                {
                    float x = Heightfield.WorldX(ix), z = Heightfield.WorldZ(iz);
                    var p = new P2(x, z);
                    float h = hf.H[iz * n + ix];
                    float mtn = WorldLayout.Mountains(x, z);

                    // roads: pull toward the smoothed ground (a mild cut / fill)
                    float rd = WorldLayout.RoadEdgeDist(p, out var road);
                    if (road != null && rd < road.Width * 0.5f + 6f)
                    {
                        float m = Noise.Smooth(road.Width + 6f, road.Width * 0.5f, rd + road.Width * 0.5f) * 0.6f;
                        h += (blur[iz * n + ix] - h) * m;
                    }

                    // the rivers' soft valleys (before the pads, so houses near a river stay level)
                    float rdist = WorldLayout.RiverDist(p, out var river, out float along);
                    if (river != null)
                    {
                        float hw = river.HalfWidthAt(along);
                        float valley = hf.RiverLevelAt(river, along) + 1.5f + MathF.Max(0f, rdist - hw) * 0.1f;
                        // (the valleys stop at the mountains' wall: a spring under it would open a way in on foot)
                        if (h > valley) h += (valley - h) * Noise.Smooth(92f, 58f, rdist) * (1f - mtn);
                    }

                    // the lake (a wobbly circle; before the pads, so the Lakeside lot stays level)
                    var lp = p - WorldLayout.LakeCenter;
                    float lpl = lp.Length;
                    if (lpl < WorldLayout.LakeRadius * 1.25f + 40f)
                    {
                        float ang = MathF.Atan2(lp.Z, lp.X);
                        float rr = WorldLayout.LakeRadius * (1f + 0.14f * MathF.Sin(ang * 3f + 1.3f) + 0.07f * MathF.Sin(ang * 7f));
                        if (lpl < rr + 40f)
                        {
                            float target = lpl < rr
                                ? hf.LakeLevel - 0.3f - 4.5f * (1f - (lpl / rr) * (lpl / rr))
                                : hf.LakeLevel - 0.3f + (lpl - rr) * 0.12f;
                            if (h > target) h = target;
                        }
                    }
                    // the plazas and the lots (the river banks cut into everything)
                    if (PadGround(hf, p, out float padH, out float padW))
                        h += (padH - h) * padW;

                    // the rivers: steep banks, the channel (as deep as Horses/Model/Wading.Dug says: horses ford it)
                    if (river != null)
                    {
                        float lvl = hf.RiverLevelAt(river, along);
                        float hw = river.HalfWidthAt(along);
                        const float bank = 14f;
                        if (rdist < hw + bank)
                        {
                            float target = rdist < hw
                                ? lvl - river.Depth * (1f - (rdist / hw) * (rdist / hw)) - 0.15f
                                : lvl - 0.15f + (rdist - hw) * 0.45f;
                            if (h > target) h = mtn > 0f ? h + (target - h) * (1f - mtn) : target;
                        }
                    }

                    // the spring ponds
                    float dry = h;
                    foreach (var r in WorldLayout.Rivers)
                    {
                        if (r.SpringRadius <= 0) continue;
                        float sp = (p - r.Spring).Length, spr = r.SpringRadius;
                        if (sp > spr + 20f) continue;
                        float lvl = hf.SpringLevel(r);
                        float target = sp < spr ? lvl - 0.15f - 2.2f * (1f - (sp / spr) * (sp / spr)) : lvl - 0.15f + (sp - spr) * 0.3f;
                        if (h > target) h = mtn > 0f ? h + (target - h) * (1f - mtn) : target;
                    }

                    if (h != dry) lock (hf.PondDug) hf.PondDug[iz * n + ix] = (dry, h);

                    hf.H[iz * n + ix] = h;
                }
            });

            RailBridges(hf);

            // the railway's bed: embankments and cuttings, the platforms (not on the bridges: the ground stays there)
            var rail = WorldLayout.Rail;
            if (hf.RailTop.Length > 0)
            {
                var src = (float[])hf.H.Clone();
                Parallel.For(0, nz, iz =>
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        float x = Heightfield.WorldX(ix), z = Heightfield.WorldZ(iz);
                        var p = new P2(x, z);
                        if (!WorldLayout.RailSide(p, out float d, out float along, out int side)) continue;
                        if (d > 34f || hf.OnRailBridge(along)) continue;
                        float h = src[iz * n + ix];
                        float top = hf.RailAt(along);
                        float bed = top - Heightfield.RailBedDrop;
                        float edge = Railway.BedHalfWidth + 0.6f;
                        // a platform raises the ground on its side
                        var st = StationAt(along, rail);
                        if (st != null && side == st.Side && d > StationSite.EdgeOffset - 0.3f)
                        {
                            // the platform and, behind it, a level yard for the station house
                            float pt = top + Heightfield.PlatformRise - 0.08f;
                            float w = StationSite.EdgeOffset + StationSite.PlatformWidth + 6.8f;
                            if (d <= w) h = pt;
                            else h = Math.Clamp(h, pt - (d - w) * 0.6f, pt + (d - w) * 0.6f);
                        }
                        else
                        {
                            float bank = MathF.Max(0f, d - edge) * 0.65f;
                            h = d <= edge ? bed : Math.Clamp(h, bed - bank, bed + bank);
                            // (a station's yard slopes away past the platform's ends too, no steeper than behind it)
                            if (d > edge && StationNear(along, rail, side, out float off))
                            {
                                float pt = top + Heightfield.PlatformRise - 0.08f;
                                float w = MathF.Max(0f, d - (StationSite.EdgeOffset + StationSite.PlatformWidth + 6.8f));
                                float fall = MathF.Sqrt(off * off + w * w) * 0.6f;
                                h = Math.Clamp(Math.Clamp(h, pt - fall, pt + fall), bed - bank, bed + bank);
                            }
                            // a road crossing the line rises to the top of the rails (a level crossing)
                            float re = WorldLayout.RoadEdgeDist(p, out var road);
                            if (road != null && re < 1.6f && d < 16f)
                                h += (top - 0.07f - h) * Noise.Smooth(16f, edge + 1.2f, d) * Noise.Smooth(1.6f, 0.2f, re);
                        }
                        hf.H[iz * n + ix] = h;
                    }
                });
            }
            // last of all, where the rivers come from: brooks out of the mountains
            Headwaters.Lay(hf);
            // and the sled run down to the valley, round all of it
            Sledding.Model.SledRun.Lay(hf);
            return hf;
        }

        /// <summary>How far round a lot and round a plaza the ground still leans to its level.</summary>
        const float LotReach = 16f, PlazaReach = 18f;
        /// <summary>The most the ground may rise from one lot to the next, or to the plaza, per metre between them.</summary>
        public const float LotGrade = 0.15f;

        /// <summary>The metres between two lots.</summary>
        public static float LotGap(LotSite a, LotSite b)
        {
            var (ax, az) = WorldLayout.LotExtent(a);
            var (bx, bz) = WorldLayout.LotExtent(b);
            float gx = MathF.Max(0f, MathF.Abs(a.Center.X - b.Center.X) - (ax + bx) * 0.5f), gz = MathF.Max(0f, MathF.Abs(a.Center.Z - b.Center.Z) - (az + bz) * 0.5f);
            return MathF.Sqrt(gx * gx + gz * gz);
        }

        /// <summary>Neighbouring lots and plazas with too little room between them for the rise from the one to the other move
        /// toward each other, until no street or garden between two of them is steeper than LotGrade. The others stay where
        /// they are.</summary>
        static void LevelNeighbours(Heightfield hf)
        {
            var lots = WorldLayout.Lots;
            var towns = WorldLayout.Towns;
            // (the lots' levels, then the plazas')
            var level = new float[lots.Count + towns.Count];
            for (int i = 0; i < lots.Count; i++) level[i] = hf.LotHeight[lots[i].Id];
            for (int i = 0; i < towns.Count; i++) level[lots.Count + i] = hf.PlazaHeights[towns[i].Id];
            var pairs = new List<(int A, int B, float Most)>();
            for (int i = 0; i < lots.Count; i++)
            {
                for (int j = i + 1; j < lots.Count; j++)
                    if (LotGap(lots[i], lots[j]) is < 2f * LotReach and var gap) pairs.Add((i, j, gap * LotGrade));
                for (int j = 0; j < towns.Count; j++)
                    if (WorldLayout.LotDist(towns[j].Center, lots[i]) - towns[j].PlazaRadius is < LotReach + PlazaReach and var gap) pairs.Add((i, lots.Count + j, MathF.Max(0f, gap) * LotGrade));
            }
            for (int it = 0; it < 60; it++)
            {
                bool moved = false;
                foreach (var (a, b, most) in pairs)
                {
                    float d = level[b] - level[a], over = MathF.Abs(d) - most;
                    if (over < 0.005f) continue;
                    float by = MathF.CopySign(over * 0.5f, d);
                    level[a] += by; level[b] -= by;
                    moved = true;
                }
                if (!moved) break;
            }
            for (int i = 0; i < lots.Count; i++) hf.LotHeight[lots[i].Id] = level[i];
            for (int i = 0; i < towns.Count; i++) hf.PlazaHeights[towns[i].Id] = level[lots.Count + i];
        }

        /// <summary>The height the lots and the plaza round p want the ground to have there, and how much of it it takes
        /// (false: none is near). By one of them that is its level, fading out over its reach; between several their levels
        /// pass into each other, the nearer one counting for more. (Going by the nearest alone, the ground broke off halfway
        /// between two lots: a step of metres down the middle of the street.)</summary>
        static bool PadGround(Heightfield hf, P2 p, out float height, out float weight)
        {
            float most = 0f, sum = 0f, of = 0f, one = 0f;
            int n = 0;
            void Lean(float d, float reach, float level)
            {
                if (d >= reach) return;
                float w = Noise.Smooth(reach, 2f, d), near = MathF.Max(d, 0.05f), k = w / (near * near);
                most = MathF.Max(most, w);
                sum += k * level; of += k; one = level; n++;
            }
            float pd = WorldLayout.PlazaEdgeDist(p, out var town);
            if (town != null) Lean(pd, PlazaReach, hf.PlazaHeights[town.Id]);
            foreach (var l in WorldLayout.LotsAt(p)) Lean(WorldLayout.LotDist(p, l), LotReach, hf.LotHeight[l.Id]);
            weight = most;
            height = n == 1 ? one : of > 0f ? sum / of : 0f;
            return of > 0f;
        }

        /// <summary>The station whose platform covers this distance along the railway, or null.</summary>
        public static StationSite StationAt(float along, Railway rail)
        {
            foreach (var st in rail.Stations)
            {
                float d = MathF.Abs(rail.Wrap(along - st.Along + rail.Length * 0.5f) - rail.Length * 0.5f);
                if (d <= StationSite.PlatformLength * 0.5f + 1f) return st;
            }
            return null;
        }

        /// <summary>Is a platform on this side of the railway less than 24 m along it, and how far past its end is this (0: beside it)?</summary>
        static bool StationNear(float along, Railway rail, int side, out float off)
        {
            off = 0f;
            foreach (var st in rail.Stations)
            {
                if (st.Side != side) continue;
                off = MathF.Abs(rail.Wrap(along - st.Along + rail.Length * 0.5f) - rail.Length * 0.5f) - (StationSite.PlatformLength * 0.5f + 1f);
                if (off < 24f) { off = MathF.Max(0f, off); return true; }
            }
            return false;
        }

        /// <summary>A box blur of r samples either way. The running sums are doubles: in floats their rounding carried down
        /// a whole column, so the mountains' heights nudged the valley's road beds (by a tenth of a millimetre).</summary>
        static float[] Blur(float[] src, int n, int nz, int r)
        {
            var tmp = new float[src.Length];
            var dst = new float[src.Length];
            Parallel.For(0, nz, z =>
            {
                double acc = 0; int cnt = 0;
                for (int x = -r; x <= r; x++) if (x >= 0 && x < n) { acc += src[z * n + x]; cnt++; }
                for (int x = 0; x < n; x++)
                {
                    tmp[z * n + x] = (float)(acc / cnt);
                    int add = x + r + 1, rem = x - r;
                    if (add < n) { acc += src[z * n + add]; cnt++; }
                    if (rem >= 0) { acc -= src[z * n + rem]; cnt--; }
                }
            });
            Parallel.For(0, n, x =>
            {
                double acc = 0; int cnt = 0;
                for (int z = -r; z <= r; z++) if (z >= 0 && z < nz) { acc += tmp[z * n + x]; cnt++; }
                for (int z = 0; z < nz; z++)
                {
                    dst[z * n + x] = (float)(acc / cnt);
                    int add = z + r + 1, rem = z - r;
                    if (add < nz) { acc += tmp[add * n + x]; cnt++; }
                    if (rem >= 0) { acc -= tmp[rem * n + x]; cnt--; }
                }
            });
            return dst;
        }

        static float SampleGrid(float[] g, int n, float x, float z)
        {
            float fx = Math.Clamp((x + WorldLayout.HalfSize) / WorldLayout.Cell, 0, n - 1.001f), fz = Math.Clamp((z - WorldLayout.MinZ) / WorldLayout.Cell, 0, WorldLayout.SamplesZ - 1.001f);
            int ix = (int)fx, iz = (int)fz;
            float tx = fx - ix, tz = fz - iz;
            float a = g[iz * n + ix], b = g[iz * n + ix + 1], c = g[(iz + 1) * n + ix], d = g[(iz + 1) * n + ix + 1];
            return (a + (b - a) * tx) * (1 - tz) + (c + (d - c) * tx) * tz;
        }

        // ------------------------------------------------------------------ the railway's height profile

        /// <summary>The maximum grade of the railway (rise per metre).</summary>
        public const float RailGrade = 0.028f;

        /// <summary>The top of the rails along the loop: the smoothed ground, kept above water (well above rivers),
        /// level along every platform, never steeper than RailGrade.</summary>
        static void RailProfile(Heightfield hf, float[] blur)
        {
            var rail = WorldLayout.Rail;
            int m = rail.Points.Count;
            if (m < 8) return;
            int n = hf.NX;
            float step = rail.StepLen;
            var raw = new float[m];
            var floor = new float[m];
            var pinned = new bool[m];
            for (int i = 0; i < m; i++)
            {
                var p = rail.Points[i];
                raw[i] = SampleGrid(blur, n, p.X, p.Z) + 0.6f;
                floor[i] = WorldLayout.WaterLevel + 1.6f;
                float rd = WorldLayout.RiverDist(p, out var river, out float along);
                if (river != null && rd < river.HalfWidthAt(along) + 6f) floor[i] = MathF.Max(floor[i], hf.RiverLevelAt(river, along) + 3.4f);
            }
            float[] Smooth(float[] a, int w)
            {
                var o = new float[m];
                float acc = 0;
                for (int k = -w; k <= w; k++) acc += a[(k + m) % m];
                for (int i = 0; i < m; i++)
                {
                    o[i] = acc / (2 * w + 1);
                    acc += a[(i + w + 1) % m] - a[(i - w + m) % m];
                }
                return o;
            }
            var h = Smooth(Smooth(Smooth(raw, 20), 20), 12);
            // level platforms (and a little beyond)
            foreach (var st in rail.Stations)
            {
                int c = (int)MathF.Round(st.Along / step);
                int half = (int)((StationSite.PlatformLength * 0.5f + 14f) / step);
                float avg = 0;
                for (int k = -half; k <= half; k++) avg += h[((c + k) % m + m) % m];
                avg /= 2 * half + 1;
                for (int k = -half; k <= half; k++) { int i = ((c + k) % m + m) % m; h[i] = MathF.Max(avg, floor[i]); pinned[i] = true; }
            }
            for (int i = 0; i < m; i++) if (!pinned[i]) h[i] = MathF.Max(h[i], floor[i]);
            float g = RailGrade * step;
            for (int it = 0; it < 6; it++)
            {
                for (int i = 0; i < 2 * m; i++)
                {
                    int k = i % m, pk = (k + m - 1) % m;
                    if (!pinned[k]) h[k] = Math.Clamp(h[k], h[pk] - g, h[pk] + g);
                }
                for (int i = 2 * m; i > 0; i--)
                {
                    int k = i % m, nk = (k + 1) % m;
                    if (!pinned[k]) h[k] = Math.Clamp(h[k], h[nk] - g, h[nk] + g);
                }
                // floors win: raise, then ease the ramps up to them
                for (int i = 0; i < m; i++) if (!pinned[i]) h[i] = MathF.Max(h[i], floor[i]);
                for (int i = 0; i < 2 * m; i++) { int k = i % m, pk = (k + m - 1) % m; if (!pinned[k]) h[k] = MathF.Max(h[k], h[pk] - g); }
                for (int i = 2 * m; i > 0; i--) { int k = i % m, nk = (k + 1) % m; if (!pinned[k]) h[k] = MathF.Max(h[k], h[nk] - g); }
            }
            hf.RailTop = h;
        }

        /// <summary>Where the railway needs bridges: over water, or where the ground (after rivers and the lake) lies more
        /// than a few metres under its bed.</summary>
        static void RailBridges(Heightfield hf)
        {
            var rail = WorldLayout.Rail;
            int m = hf.RailTop.Length;
            if (m == 0) return;
            var on = new bool[m];
            for (int i = 0; i < m; i++)
            {
                var p = rail.Points[i];
                float ground = hf.Height(p.X, p.Z);
                float bed = hf.RailTop[i] - Heightfield.RailBedDrop;
                bool wet = WorldLayout.RiverEdgeDist(p) < 3f || ground < hf.LakeLevel + 0.4f;
                // a station's platform always stands on an embankment, never a bridge
                on[i] = wet || (bed - ground > 3.6f && StationAt(i * rail.StepLen, rail) == null);
            }
            // close small gaps, grow every span a little (abutments on solid ground), drop specks
            int gap = (int)(12f / rail.StepLen), grow = (int)(4f / rail.StepLen);
            var grown = new bool[m];
            for (int i = 0; i < m; i++)
            {
                if (!on[i]) continue;
                for (int k = -grow; k <= grow; k++) grown[((i + k) % m + m) % m] = true;
            }
            for (int i = 0; i < m; i++)
            {
                if (grown[i] || !grown[(i + m - 1) % m]) continue;
                int j = 1;
                while (j <= gap && !grown[(i + j) % m]) j++;
                if (j <= gap) for (int k = 0; k < j; k++) grown[(i + k) % m] = true;
            }
            // runs (the loop may start in the middle of one: rotate to a dry point first)
            int start = Array.IndexOf(grown, false);
            if (start < 0) { hf.RailBridges.Add((0, rail.Length)); return; }
            int run = -1;
            for (int c = 1; c <= m; c++)
            {
                int i = (start + c) % m;
                if (grown[i] && run < 0) run = i;
                if (!grown[i] && run >= 0)
                {
                    float a = run * rail.StepLen, b = ((i + m - 1) % m) * rail.StepLen;
                    if (b < a) { hf.RailBridges.Add((a, rail.Length)); hf.RailBridges.Add((0, b)); }
                    else hf.RailBridges.Add((a, b));
                    run = -1;
                }
            }
        }
    }
}
