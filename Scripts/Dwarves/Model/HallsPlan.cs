// The Halls of Emberhold, the dwarves' city inside the mountain behind their gate: where it lies and what stands where. From
// the gate a passage runs in under the throne to a round hall (the Hub), where the way turns: from there on everything lies
// square to the world, so that the homes are ordinary lots on the ordinary grid. A tunnel of steps runs down to a landing
// high over the city's floor, the grand stair down from there into the great hall: a street in the middle between the two
// arms of a molten river, three terraces of homes on either side, each street the roof of the homes under it, the First
// Anvil on its plaza, a bridge from terrace to terrace, the founders and the Great Forge at the far end.
//
// Two frames: the hold's own (DwarfHold: the passage) and the city's (x across, y over the city's Floor, z in along the hall;
// the grand stair comes down to z = 4, the bays begin at BayZ). Which way the city runs (north or west), how far in it begins
// and how deep it lies is worked out per seed from the generated ground: rock over all of it, off the caves, in the world.
// Engine-free, and a pure function of the seed.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Caves;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Dwarves.Model
{
    /// <summary>One bay of a terrace's face: the side (+1: x above 0), the terrace, which one along it, what is there (HallsPlan.Bays).</summary>
    public readonly record struct HallsBay(int Side, int Terrace, int Index, string Kind)
    {
        public float Z => HallsPlan.BayZ + (Index + 0.5f) * HallsPlan.BayW;
    }

    /// <summary>A place the city's people walk to and the places one goes on to from there (the city's frame).</summary>
    public sealed class HallsStop
    {
        public int Index;
        public float X, Y, Z;
        public readonly List<int> Next = new();
    }

    public sealed partial class HallsPlan
    {
        public const string Name = "The Halls of Emberhold";
        const float T = WorldLayout.Tile;

        // ---- the great hall
        /// <summary>A bay: eight tiles along the street, up to Deep tiles into the rock, one terrace (Rise) high; so many along a
        /// terrace, the first beginning at BayZ.</summary>
        public const int BayTiles = 8, Deep = 7, BaysLong = 8, Terraces = 3;
        public const float BayW = BayTiles * T, Rise = 8f, BayZ = 8f, BaysEnd = BayZ + BaysLong * BayW;
        /// <summary>Where a terrace's face stands, its distance from the middle of the hall, and how high its street lies.</summary>
        public static float Face(int terrace) => 24f + 12f * terrace;
        public static float Street(int terrace) => Rise * terrace;
        /// <summary>The landing at the tunnel's mouth, the grand stair down from it (half its width), the hall's far wall.</summary>
        public const float LandY = 18f, LandFrom = -40f, LandTo = -30f, StairTo = 4f, StairHalf = 6f, LandHalf = 9f, End = 130f;
        /// <summary>The molten river's arms, the plaza with the anvil, the bridge between the terraces, the founders.</summary>
        public const float RiverX = 13f, RiverHalf = 1.55f, PlazaZ = 74f, PlazaR = 9.2f, SpanZ = 92f, SpanHalf = 2.1f, FounderZ = 113f, FounderX = 15f;
        /// <summary>The flights from street to street stand against the face, on the street under it: their width, the bay of each
        /// (by the terrace they start on), how far they run and the landing at their top.</summary>
        public const float FlightW = 2.7f, FlightRun = 12f, FlightTop = 1.8f;
        public static readonly int[] FlightBay = { 5, 3 };
        /// <summary>The pillars' and the river's small bridges' places along the hall.</summary>
        public static readonly float[] PillarZ = { 26f, 50f }, SmallBridgeZ = { 14f, 38f, 62f, 98f };

        // ---- the way in
        /// <summary>The passage from the gate (the hold's frame): half its width, its height; the round hall at its end: how far
        /// in its middle lies about, its radius and height; the tunnel: half its width, its height over its steps.</summary>
        public const float PassHalf = 5f, PassH = 9.5f, HubIn = 25f, HubR = 10f, HubH = 15f, TunnelHalf = 4.2f, TunnelH = 8.5f;
        /// <summary>The steepest the tunnel's steps get, how much rock is over everything at least.</summary>
        public const float TunnelSlope = 0.5f, Cover = 5f;
        /// <summary>The highest of the vault, over the city's floor.</summary>
        public const float Top = 52f;

        /// <summary>What is in the bays, by terrace: the left side (x below 0), the right one. house, hall, forge, tavern, shop
        /// are the dwarves' own homes; free is rock anybody may carve; stair is where a flight stands.</summary>
        static readonly string[][] Kinds =
        {
            new[] { "tavern house free shop forge stair house free", "hall free house forge shop stair tavern free" },
            new[] { "house free forge stair house free house free", "free house house stair free shop house free" },
            new[] { "free house free free house free free house", "house free free house free free house free" },
        };

        public DwarfHold Hold;
        public Heightfield Hf;
        /// <summary>The city's origin in the world (on the building grid), the way it runs (north or west), its floor's height.</summary>
        public P2 At, In;
        public float Floor;
        /// <summary>The round hall's middle, along the city's z (it is on its axis), and its floor's height over the city's.</summary>
        public float HubZ, HubY;
        public readonly List<HallsBay> Bays = new();
        /// <summary>The dwarves' own homes, as lots (never in WorldLayout.Lots: they lie under the mountain).</summary>
        public readonly List<LotSite> Homes = new();
        public readonly List<HallsStop> Stops = new();
        public string Report = "";
        /// <summary>The mine under the city, in the city's frame.</summary>
        public MinePlan Mine;

        /// <summary>The yaw that turns a node of the city's frame into the world's.</summary>
        public float Yaw => MathF.Atan2(In.X, In.Z);
        public P2 ToWorld(float x, float z) => new(At.X + x * In.Z + z * In.X, At.Z - x * In.X + z * In.Z);
        public (float X, float Z) Local(float x, float z)
        {
            float dx = x - At.X, dz = z - At.Z;
            return (dx * In.Z - dz * In.X, dx * In.X + dz * In.Z);
        }

        /// <summary>The round hall's middle in the hold's frame, and the way from it to the gate in the city's (a unit vector).</summary>
        public (float X, float Z) HubInHold { get { var q = ToWorld(0f, HubZ); return Hold.Local(q.X, q.Z); } }
        public (float X, float Z) GateFromHub { get { var o = Hold.In * -1f; return (o.X * In.Z - o.Z * In.X, o.X * In.X + o.Z * In.Z); } }

        // ------------------------------------------------------------------ the shape of its air

        static float Smooth(float a, float b, float v) => Noise.Smooth(a, b, v);

        /// <summary>Half the hall's width at its floor's edge walls (it opens like a funnel from the landing), and its ceiling.</summary>
        public static float HalfAt(float z) => z >= BayZ - 2f ? 49f : 13f + 36f * MathF.Pow(Math.Clamp((z - LandFrom) / (BayZ - 2f - LandFrom), 0f, 1f), 1.25f);
        public static float CeilAt(float x, float z)
        {
            float half = HalfAt(z), u = Math.Clamp(MathF.Abs(x) / (half + 2f), 0f, 1f);
            float open = Smooth(LandFrom, BayZ + 6f, z), side = 27f + (25.5f - 27f) * open, mid = 31f + (Top - 31f) * open;
            return side + (mid - side) * MathF.Sqrt(1f - u * u);
        }

        /// <summary>The height of the way down the tunnel (over the city's floor) at a z between the round hall and the landing.</summary>
        public float TunnelY(float z)
        {
            float a = HubZ + HubR + 1f, b = LandFrom - 1f;
            return HubY + (LandY - HubY) * Math.Clamp((z - a) / (b - a), 0f, 1f);
        }

        /// <summary>Is a point of the world in the city's air, or within margin of it? (The passage from the gate counts from the
        /// leaves on.)</summary>
        public bool Holds(float x, float y, float z, float margin = 0f)
        {
            if ((new P2(x, z) - At).Length > 260f) return false;
            float over = y - Floor;
            // the passage and the round hall
            var (hx, hz) = Hold.Local(x, z);
            float gy = y - Hold.Ground;
            if (hz > 2.4f - margin && hz < HubIn && MathF.Abs(hx) < PassHalf + margin && gy > -1.5f - margin && gy < PassH + margin) return true;
            var (cx, cz) = Local(x, z);
            if (MinePlan.Holds(cx, over, cz, margin)) return true;
            float hr = MathF.Sqrt(cx * cx + (cz - HubZ) * (cz - HubZ));
            if (hr < HubR + margin && gy > -1.5f - margin && gy < HubH + margin) return true;
            if (cz > HubZ && cz < LandFrom + 1f && MathF.Abs(cx) < TunnelHalf + margin)
            {
                float t = TunnelY(cz);
                if (over > t - 1.5f - margin && over < t + TunnelH + margin) return true;
            }
            if (cz < LandFrom - margin || cz > End + 6f + margin || over < -2.5f - margin) return false;
            float ax = MathF.Abs(cx);
            if (ax < HalfAt(cz) + margin && over < CeilAt(cx, cz) + margin) return true;
            // (the homes in the rock)
            if (cz > BayZ - margin && cz < BaysEnd + margin)
                for (int t = 0; t < Terraces; t++)
                    if (ax >= Face(t) - margin && ax < Face(t) + Deep * T + 0.5f + margin && over > Street(t) - 1f - margin && over < Street(t) + Rise + margin) return true;
            return false;
        }

        /// <summary>The floor under a point of the world (over the sea), as far up as `step` over its feet; NaN out of the halls. Homes'
        /// own floors are not in it.</summary>
        public float FloorAt(float x, float y, float z, float step = 0.9f)
        {
            var (hx, hz) = Hold.Local(x, z);
            var (cx, cz) = Local(x, z);
            if (y - Floor < -1f - step && Mine != null && MinePlan.Holds(cx, y - Floor, cz, 1f)) return Mine.FloorAt(cx, y - Floor, cz, step) + Floor;
            float ax = MathF.Abs(cx), feet = y - Floor + step, best = float.NaN;
            void On(float at) { if (at <= feet && !(best >= at)) best = at; }
            float hr = MathF.Sqrt(cx * cx + (cz - HubZ) * (cz - HubZ));
            if (hr < HubR + 0.5f || (hz > 0f && hz < HubIn && MathF.Abs(hx) < PassHalf + 1f)) On(HubY);
            if (cz > HubZ + HubR - 1f && cz <= LandFrom && ax < TunnelHalf + 1f) On(TunnelY(cz));
            if (cz > LandFrom - 0.5f && cz <= LandTo && ax < LandHalf) On(LandY);
            if (cz > LandTo && cz <= StairTo && ax < StairHalf + 0.5f) On(LandY * (StairTo - cz) / (StairTo - LandTo));
            if (cz > LandTo && cz < End + 2f && ax < Face(0) + 1f || cz > LandTo && cz < BayZ && ax < HalfAt(cz)) On(0f);
            if (cz > BayZ - 2f && cz < BaysEnd + 4f)
                for (int t = 0; t < Terraces; t++) if (ax >= Face(t) - 12f && ax < Face(t) + Deep * T + 0.5f) On(Street(t));
            for (int t = 0; t < FlightBay.Length; t++)
            {
                float z0 = BayZ + (FlightBay[t] + 1) * BayW - FlightTop - FlightRun;
                if (ax > Face(t) - FlightW && ax <= Face(t) + 0.3f && cz > z0 && cz < z0 + FlightRun + FlightTop) On(Street(t) + Rise * Math.Clamp((cz - z0) / FlightRun, 0f, 1f));
            }
            if (MathF.Abs(cz - SpanZ) < SpanHalf && ax < Face(0)) On(Rise);
            float pr = MathF.Sqrt(cx * cx + (cz - PlazaZ) * (cz - PlazaZ));
            for (int i = 0; i < 3; i++) if (pr < PlazaR - 1.6f * i) On(0.47f * (i + 1));
            foreach (float bz in SmallBridgeZ)
                if (MathF.Abs(cz - bz) < 1.7f && MathF.Abs(ax - RiverX) < 2.8f) { float u = (ax - RiverX) / 2.8f; On(0.12f + 0.62f * (1f - u * u)); }
            return best + Floor;
        }

        /// <summary>The heightfield's cells (iz * (NX - 1) + ix) whose ground stands in the passage from the gate and the round hall
        /// behind it: they are left out of the terrain, as at a cave's mouth (Caves/Model/CaveLayout.cs). All of them lie under
        /// the throne.</summary>
        public static IEnumerable<int> GateCells(Heightfield hf)
        {
            if (WorldLayout.Hold is not DwarfHold hold) yield break;
            const float c = WorldLayout.Cell;
            var hub = hold.ToWorld(0f, HubIn);
            for (int iz = hf.SampleZ(hold.At.Z - 45f); iz <= hf.SampleZ(hold.At.Z + 45f); iz++)
                for (int ix = hf.SampleX(hold.At.X - 45f); ix <= hf.SampleX(hold.At.X + 45f); ix++)
                {
                    float x = Heightfield.WorldX(ix) + c * 0.5f, z = Heightfield.WorldZ(iz) + c * 0.5f;
                    var (hx, hz) = hold.Local(x, z);
                    bool pass = hz > 7f && hz < HubIn && MathF.Abs(hx) < PassHalf + 1.8f, round = (new P2(x, z) - hub).Length < HubR + 2.4f;
                    if (!pass && !round) continue;
                    // (what is well over the ceiling may stay)
                    if (hf.Height(x, z) < hold.Ground + (round ? HubH : PassH) + 3f) yield return iz * (hf.NX - 1) + ix;
                }
        }

        /// <summary>The highest anything of it reaches at a point of the city's frame, over its floor (-infinity: nothing there).</summary>
        static float Reaches(float x, float z)
        {
            float ax = MathF.Abs(x);
            if (z < LandFrom || z > End + 8f) return float.NegativeInfinity;
            if (z > BayZ - 4f && z < BaysEnd + 4f && ax < Face(2) + Deep * T + 2f) return MathF.Max(Street(2) + Rise + 1.5f, ax < 50f ? CeilAt(x, z) + 1.5f : 0f);
            return ax < HalfAt(z) + 4f ? CeilAt(x, z) + 1.5f : float.NegativeInfinity;
        }

        // ------------------------------------------------------------------ where it lies

        static HallsPlan cached;
        static (int Seed, Heightfield Hf) cachedFor;
        public static HallsPlan Current => cached;

        /// <summary>The halls of this world (null: no hold, or no room for them in its mountain).</summary>
        public static HallsPlan Get(Heightfield hf)
        {
            if (cachedFor.Hf == hf && cachedFor.Seed == WorldLayout.Seed) return cached;
            cached = Make(hf);
            cachedFor = (WorldLayout.Seed, hf);
            return cached;
        }

        public static string Why = "";

        static HallsPlan Make(Heightfield hf)
        {
            Why = "no hold";
            if (WorldLayout.Hold is not DwarfHold hold) return null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var hub = hold.ToWorld(0f, HubIn);
            // (its middle on a corner of the building grid, so the city's axis runs along a line of it)
            hub = new P2(MathF.Round(hub.X / T) * T, MathF.Round(hub.Z / T) * T);
            Why = "";
            HallsPlan best = null;
            float bestCost = float.MaxValue;
            foreach (var dir in new[] { new P2(0f, -1f), new P2(-1f, 0f) })
            {
                // (not back out through the front, nor sideways out of the crag)
                if (dir.Dot(hold.In) < -0.05f) continue;
                if (Fit(hf, hold, hub, dir, out var p, out float cost) && cost < bestCost) { best = p; bestCost = cost; }
            }
            if (best == null) { Why = "no room in the rock" + Why; return null; }
            best.Hold = hold; best.Hf = hf;
            best.LayOut();
            best.Report = $"the city runs {(best.In.Z < 0f ? "north" : "west")}, {-best.HubZ + LandFrom - HubR:0} m of tunnel, its floor {best.Floor:0.0} m over the sea ({hold.Ground - best.Floor:0} under the court), {best.Homes.Count} homes, {best.Bays.Count(b => b.Kind == "free")} bays free, in {watch.ElapsedMilliseconds} ms";
            return best;
        }

        /// <summary>The lowest air of a cave within a few metres of a point (null: none).</summary>
        static float? LowestAir(Cave c, P2 q)
        {
            for (float y = c.MinY - 1f; y < c.MaxY; y += 1.5f)
                for (int k = 0; k < 9; k++)
                    if (c.Air(q.X + (k % 3 - 1) * 5f, y, q.Z + (k / 3 - 1) * 5f) < 1.5f) return y;
            return null;
        }

        /// <summary>The nearest place along one way in where the city has rock over it.</summary>
        static bool Fit(Heightfield hf, DwarfHold hold, P2 hub, P2 dir, out HallsPlan plan, out float cost)
        {
            plan = null; cost = 0f;
            const float step = 3f, longest = 150f;
            float ground = hold.Ground;
            // the ground over the hall, by how far along the way in it is (from the round hall's middle) and across
            const int na = 21;      // (across: -60 .. 60 in steps of 6)
            int nv = (int)((longest + HubR + End + 60f) / step) + 1;
            var over = new float[nv, na];
            var near = CaveLayout.Get(hf).Caves.Where(c => c.MinX - hub.X < 420f && hub.X - c.MaxX < 420f && c.MinZ - hub.Z < 420f && hub.Z - c.MaxZ < 420f).ToList();
            var side = new P2(dir.Z, -dir.X);
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < na; i++)
                {
                    var q = hub + dir * (j * step) + side * ((i - (na - 1) / 2) * 6f);
                    float h = WorldLayout.Inside(q.X, q.Z, WorldLayout.EdgeMargin + 6f) ? hf.Height(q.X, q.Z) : -1000f;
                    // (under the caves, not through them)
                    foreach (var c in near)
                        if (q.X > c.MinX - 7f && q.X < c.MaxX + 7f && q.Z > c.MinZ - 7f && q.Z < c.MaxZ + 7f && LowestAir(c, q) is float low) h = MathF.Min(h, low - 1f);
                    over[j, i] = h;
                }
            int deep = 0, thin = 0;
            for (float len = 12f; len <= longest; len += T)
            {
                // (city z = v - hubToLand + LandFrom)
                float shift = HubR + len - LandFrom, floor = ground - LandY;
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < na; i++)
                    {
                        float r = Reaches((i - (na - 1) / 2) * 6f, j * step - shift);
                        if (!float.IsNegativeInfinity(r)) floor = MathF.Min(floor, over[j, i] - r - Cover);
                    }
                float down = ground - LandY - floor;
                if (down > len * TunnelSlope) { deep++; continue; }
                // the tunnel and the round hall are in the rock too (the throne stands over what is near the gate)
                bool ok = true;
                for (float v = 8f; v < HubR + len && ok; v += step)
                {
                    float y = v < HubR ? ground + HubH : ground - down * Math.Clamp((v - HubR) / len, 0f, 1f) + TunnelH;
                    foreach (float x in new[] { -7f, 0f, 7f })
                    {
                        var q = hub + dir * v + side * x;
                        if (hold.Local(q.X, q.Z).Z > HoldPlan.BackBack && hf.Height(q.X, q.Z) < y + 1.5f) ok = false;
                    }
                }
                if (!ok) { thin++; continue; }
                var p = new HallsPlan { In = dir, HubZ = -shift, Floor = floor, HubY = ground - floor };
                p.At = hub + dir * shift;
                // (where the bays begin lies on a line of the building grid: BayZ is no whole number of tiles)
                var bays = p.At + dir * BayZ;
                p.At = new P2(MathF.Round(bays.X / T) * T, MathF.Round(bays.Z / T) * T) - dir * BayZ;
                p.HubZ = -(p.At - hub).Dot(dir);
                plan = p;
                // (a short way down, and rather over the sea's level than under it)
                cost = len + 2f * MathF.Max(0f, 3f - floor);
                return true;
            }
            Why += $"; {(dir.Z < 0f ? "north" : "west")}: too deep {deep}, thin over the tunnel {thin}";
            return false;
        }

        // ------------------------------------------------------------------ what is in it

        void LayOut()
        {
            for (int t = 0; t < Terraces; t++)
                for (int s = 0; s < 2; s++)
                {
                    var kinds = Kinds[t][s].Split(' ');
                    for (int i = 0; i < BaysLong; i++) Bays.Add(new HallsBay(s == 0 ? -1 : 1, t, i, kinds[i]));
                }
            int house = 0;
            foreach (var b in Bays)
            {
                if (b.Kind is "free" or "stair") continue;
                var site = Site(b.Side, b.Terrace, b.Index * BayTiles, BayTiles, Deep);
                site.Custom = false;
                site.Id = $"halls_{(b.Side < 0 ? "l" : "r")}{b.Terrace}{b.Index}";
                site.Template = b.Kind == "house" ? $"dwarf_house{1 + house++ % 3}" : "dwarf_" + b.Kind;
                site.Name = b.Kind switch
                {
                    "tavern" => b.Side < 0 ? "The Molten Mug" : "The Third Barrel", "hall" => "The Elders' House", "shop" => b.Terrace > 0 ? "Gems & Lamps" : b.Side < 0 ? "The Stone Oven" : "Rope & Lantern",
                    "forge" => ForgeNames[(b.Side < 0 ? 0 : 1) + (b.Terrace > 0 ? 2 : 0)], _ => HouseNames[(house - 1) % HouseNames.Length],
                };
                Homes.Add(site);
            }
            LayStops();
            Mine = new MinePlan(WorldLayout.Seed, 0);
        }

        static readonly string[] ForgeNames = { "Bellows & Sons", "The Hot Corner", "The Quiet Anvil", "Spark Alley Forge" };
        static readonly string[] HouseNames =
        {
            "Copperdoor", "Deepwell House", "Lanternhook", "Flintstep", "Warmstone", "Pickrest", "Granite Row 7", "Ninebolt House", "Mossledge", "Underbridge", "Emberview", "Candlenook",
            "Oldchisel House", "Tinkerstair", "Highledge", "Farlamp",
        };

        /// <summary>A stretch of a terrace's face as a lot: from so many tiles after its first bay's beginning, so many long and deep, its
        /// front on the face, looking over the street.</summary>
        public LotSite Site(int side, int terrace, int along, int tiles, int deep)
        {
            float x0 = side * Face(terrace), x1 = side * (Face(terrace) + deep * T), z0 = BayZ + along * T, z1 = z0 + tiles * T;
            var a = ToWorld(x0, z0);
            var b = ToWorld(x1, z1);
            var front = new P2(-side * In.Z, side * In.X);     // (toward the middle of the hall)
            int turns = 0;
            for (int i = 0; i < 4; i++) if (WorldLayout.FrontDir(i).Dot(front) > 0.5f) turns = i;
            int tx0 = (int)MathF.Round(MathF.Min(a.X, b.X) / T), tz0 = (int)MathF.Round(MathF.Min(a.Z, b.Z) / T);
            int tx1 = (int)MathF.Round(MathF.Max(a.X, b.X) / T) - 1, tz1 = (int)MathF.Round(MathF.Max(a.Z, b.Z) / T) - 1;
            var site = Plots.Make(tx0, tz0, tx1, tz1, turns);
            site.Halls = true;
            site.Region = Name;
            return site;
        }

        /// <summary>Where a lot of the halls is: its side, its terrace, how many tiles along its face it begins (false: it is on no face).</summary>
        public bool Find(LotSite s, out int side, out int terrace, out int along)
        {
            var (cx, cz) = Local(s.Center.X, s.Center.Z);
            side = cx < 0f ? -1 : 1;
            float front = MathF.Abs(cx) - s.Depth * T * 0.5f;
            terrace = (int)MathF.Round((front - Face(0)) / 12f);
            along = (int)MathF.Round((cz - s.Width * T * 0.5f - BayZ) / T);
            return terrace >= 0 && terrace < Terraces && MathF.Abs(front - Face(terrace)) < 0.1f && MathF.Abs(cz) < 400f;
        }

        /// <summary>A lot's street's height over the sea.</summary>
        public float StreetOf(LotSite s) => Floor + (Find(s, out _, out int t, out _) ? Street(t) : 0f);

        public const int PlotMin = 4, PlotMinDeep = 4, PlotMax = 16;

        /// <summary>Why a stretch of rock cannot be carved (null: it can). others: the lots there are in the halls already.</summary>
        public Plots.Reason? Problem(LotSite s, IEnumerable<LotSite> others)
        {
            if (!Find(s, out int side, out int terrace, out int along)) return new Plots.Reason(Loc.N("Carve along the rock face, from the street in"));
            if (s.Width < PlotMin || s.Depth < PlotMinDeep) return new Plots.Reason(Loc.N("Too small: a home in the rock is at least {0} × {1} tiles"), PlotMin, PlotMinDeep);
            if (s.Width > PlotMax) return new Plots.Reason(Loc.N("Too long: a home in the rock is at most {0} tiles along the street"), PlotMax);
            if (s.Depth > Deep) return new Plots.Reason(Loc.N("Too deep: the next street's foundations lie behind"));
            if (along < 0 || along + s.Width > BaysLong * BayTiles) return new Plots.Reason(Loc.N("The rock is no good here: the dwarves only carve along their streets"));
            foreach (var b in Bays)
                if (b.Kind == "stair" && b.Side == side && b.Terrace == terrace && along < (b.Index + 1) * BayTiles && along + s.Width > b.Index * BayTiles) return new Plots.Reason(Loc.N("The stairs stand against this rock"));
            foreach (var o in others)
                if (o != s && o.Halls && Find(o, out int os, out int ot, out int oa) && os == side && ot == terrace && along < oa + o.Width && along + s.Width > oa) return new Plots.Reason(Loc.N("{0} is carved out here already"), o.Name);
            return null;
        }

        // ------------------------------------------------------------------ who walks where

        /// <summary>The way the people of the city stroll: up and down the avenue and the streets of the terraces, over the small
        /// bridges, the flights and the bridge between the terraces. One walks from a stop to the next in a straight line.</summary>
        void LayStops()
        {
            var at = new Dictionary<(float, float, float), int>();
            int Stop(float x, float y, float z)
            {
                if (at.TryGetValue((x, y, z), out int i)) return i;
                Stops.Add(new HallsStop { Index = i = Stops.Count, X = x, Y = y, Z = z });
                return at[(x, y, z)] = i;
            }
            void Join(int a, int b) { if (a != b && !Stops[a].Next.Contains(b)) { Stops[a].Next.Add(b); Stops[b].Next.Add(a); } }
            void Chain(params int[] s) { for (int i = 0; i + 1 < s.Length; i++) Join(s[i], s[i + 1]); }
            float[] zs = { 8f, 14f, 26f, 38f, 50f, 62f, 74f, 86f, 98f };
            foreach (int s in new[] { -1, 1 })
            {
                // the avenue's two sides (round the plaza), the street under the homes
                Chain(zs.Select(z => Stop(s * (z is 62f or 86f ? 7.5f : z == 74f ? 10.2f : 5f), 0f, z)).ToArray());
                Chain(zs.Select(z => Stop(s * 19f, 0f, z)).ToArray());
                foreach (float z in SmallBridgeZ) Chain(Stop(s * (z == 62f ? 7.5f : 5f), 0f, z), Stop(s * 9.9f, 0f, z), Stop(s * 16.1f, 0f, z), Stop(s * 19f, 0f, z));
                // the terraces' streets
                for (int t = 1; t < Terraces; t++) Chain(zs.Skip(1).Select(z => Stop(s * (Face(t) - 6f), Street(t), z)).ToArray());
                // the flights: along the foot, up, off onto the street above
                for (int t = 0; t < FlightBay.Length; t++)
                {
                    float end = BayZ + (FlightBay[t] + 1) * BayW - FlightTop, z0 = end - FlightRun, x = s * (Face(t) - FlightW * 0.5f), y = Street(t), sx = t == 0 ? s * 19f : s * (Face(t) - 6f);
                    float near = zs.OrderBy(z => MathF.Abs(z - (z0 - 1.2f))).First(), off = zs.OrderBy(z => MathF.Abs(z - (end + FlightTop * 0.5f))).First();
                    Chain(Stop(sx, y, near), Stop(x, y, z0 - 1.2f), Stop(x, y + Rise, end + FlightTop * 0.5f), Stop(s * (Face(t) + 1.6f), y + Rise, end + FlightTop * 0.5f), Stop(s * (Face(t + 1) - 6f), y + Rise, off));
                }
            }
            Join(Stop(-5f, 0f, 14f), Stop(5f, 0f, 14f));
            Join(Stop(-5f, 0f, 38f), Stop(5f, 0f, 38f));
            Join(Stop(-5f, 0f, 98f), Stop(5f, 0f, 98f));
            // the bridge from terrace to terrace
            int L = Stop(-(Face(0) + 1.5f), Rise, SpanZ), R = Stop(Face(0) + 1.5f, Rise, SpanZ);
            Join(L, R);
            foreach (float z in new[] { 86f, 98f }) { Join(L, Stop(-(Face(1) - 6f), Rise, z)); Join(R, Stop(Face(1) - 6f, Rise, z)); }
        }
    }
}
