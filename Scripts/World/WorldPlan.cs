// Where the world's dressing goes: every crate, cart, woodpile, hay bale, flower pot, fence run and field border of the
// village and the countryside, decided once (deterministic, a pure function of the layout and the heights) before
// anything is drawn, so the vegetation can keep clear of it. WorldDecor (WorldDecor.cs) draws the plan; the ambient
// creatures (Scripts/Ambient) find their yards and ponds in it.
//
// Rules for everything placed: off the roads, out of the lots and their 3 m margin, off the plazas' walkways, out of the
// villagers' walking lines (the straight lines between their waypoints, VillagersFeature), out of the water and the
// river banks, off the railway and its stations, off the paddock fence (and out of the paddock unless asked), off steep
// slopes, out of the fields unless it belongs there, and not on top of anything already planned. Composed groups (a cart with barrels and sacks next to
// it) are authored in WorldPlan.Places.cs; items of a group that break a rule are left out.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Building.Model;

namespace Hearthwick.World
{
    /// <summary>One prop placed in the world (a PropMeshes id).</summary>
    public sealed class PlanProp
    {
        public string Id;
        public float X, Z;
        /// <summary>Radians, Godot yaw (0 faces -Z).</summary>
        public float Yaw;
        public float Scale = 1f;
        /// <summary>Extra height above the ground (stacked things).</summary>
        public float Lift;
        public int Seed, Color = -1;
    }

    public enum LineKind { Fence, Hedge, Wall }

    /// <summary>One 1.5 m piece of a fence, hedge or stone wall run, centred at (X, Z), running along Yaw's local x.</summary>
    public sealed class PlanSegment
    {
        public LineKind Kind;
        public float X, Z, Yaw;
    }

    /// <summary>A place where creatures live: chickens around a coop, ducks on a pond, sheep or cows on a pasture, pigs in
    /// their pen.</summary>
    public sealed class PlanYard
    {
        public string Kind;
        public P2 Center;
        public float Radius;
        public int Count;
        /// <summary>A favourite spot in the yard (the pigs' mud wallow), if it has one.</summary>
        public P2? Spot;
    }

    [Flags]
    public enum PlanRules
    {
        None = 0,
        /// <summary>May stand inside the plaza circle (but not on its walkway ring).</summary>
        Plaza = 1,
        /// <summary>May stand inside the ranch paddock.</summary>
        Paddock = 2,
        /// <summary>May stand inside a field.</summary>
        Field = 4,
        /// <summary>Ignores the villagers' walking lines.</summary>
        Corridors = 8,
        /// <summary>May stand on a set piece's clearing.</summary>
        Site = 16,
        /// <summary>May stand closer to roads (fences, milestones, signposts).</summary>
        Roadside = 32,
        /// <summary>May stand at the water's edge.</summary>
        Shore = 64,
    }

    public sealed partial class WorldPlan
    {
        static WorldPlan cached;
        static Heightfield cachedFor;

        /// <summary>The plan for this world (made on first use).</summary>
        public static WorldPlan Get(Heightfield hf)
        {
            if (cached != null && cachedFor == hf) return cached;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            cached = new WorldPlan(hf);
            cachedFor = hf;
            GD.Print($"[plan] {cached.Props.Count} props, {cached.Segments.Count} fence pieces, {cached.Yards.Count} yards, {cached.Dropped} dropped, in {sw.ElapsedMilliseconds} ms");
            return cached;
        }

        public readonly List<PlanProp> Props = new();
        public readonly List<PlanSegment> Segments = new();
        public readonly List<PlanYard> Yards = new();
        /// <summary>Items left out because they broke a rule (for tuning; --plan-debug prints each one).</summary>
        public int Dropped;
        static readonly bool Debug = Hearthwick.Core.Args.Has("plan-debug");

        readonly Heightfield hf;
        readonly Dictionary<Town, List<(P2 A, P2 B)>> corridors = new();
        // footprints: circles in an 8 m grid (big ones in a list)
        const float GridCell = 8f;
        readonly Dictionary<(int, int), List<(float X, float Z, float R)>> grid = new();
        readonly List<(float X, float Z, float R)> big = new();

        WorldPlan(Heightfield hf)
        {
            this.hf = hf;
            Corridors();
            Existing();
            Places();
        }

        // ---- queries

        /// <summary>Is (x, z) (grown by margin) on something planned: a prop, a fence run, a field, a set piece?
        /// (The vegetation asks this.)</summary>
        public bool Blocks(float x, float z, float margin, bool fields = true)
        {
            var p = new P2(x, z);
            if (fields && WorldLayout.FieldAt(p, margin + 0.6f) != null) return true;
            if (WorldLayout.SiteAt(p, margin) != null) return true;
            return Overlaps(x, z, margin);
        }

        /// <summary>Is (x, z) within r (+1.5 m) of a villagers' walking line?</summary>
        public bool InCorridor(float x, float z, float r)
        {
            var p = new P2(x, z);
            var t = WorldLayout.TownAt(p, 40f);
            if (t == null || !corridors.TryGetValue(t, out var lines)) return false;
            foreach (var (a, b) in lines)
                if (WorldLayout.SegDist(p, a, b, out _) < 1.5f + r) return true;
            return false;
        }

        /// <summary>Is (x, z) (grown by r) on a planned prop or fence piece? (The animals keep off them.)</summary>
        public bool OnProp(float x, float z, float r) => Overlaps(x, z, r);

        bool Overlaps(float x, float z, float r)
        {
            int cx = (int)MathF.Floor(x / GridCell), cz = (int)MathF.Floor(z / GridCell);
            for (int j = cz - 1; j <= cz + 1; j++)
                for (int i = cx - 1; i <= cx + 1; i++)
                    if (grid.TryGetValue((i, j), out var l))
                        foreach (var c in l)
                        {
                            float dx = c.X - x, dz = c.Z - z, rr = c.R + r;
                            if (dx * dx + dz * dz < rr * rr) return true;
                        }
            foreach (var c in big)
            {
                float dx = c.X - x, dz = c.Z - z, rr = c.R + r;
                if (dx * dx + dz * dz < rr * rr) return true;
            }
            return false;
        }

        void Reserve(float x, float z, float r)
        {
            if (r > 3.5f) { big.Add((x, z, r)); return; }
            var key = ((int)MathF.Floor(x / GridCell), (int)MathF.Floor(z / GridCell));
            if (!grid.TryGetValue(key, out var l)) grid[key] = l = new List<(float, float, float)>();
            l.Add((x, z, r));
        }

        /// <summary>May something of radius r stand at p?</summary>
        public bool Free(P2 p, float r, PlanRules rules = PlanRules.None) => Why(p, r, rules) == null;

        /// <summary>Which rule keeps something of radius r from standing at p (null: none).</summary>
        public string Why(P2 p, float r, PlanRules rules = PlanRules.None)
        {
            float edge = WorldLayout.HalfSize - 36f;
            if (MathF.Abs(p.X) > edge || MathF.Abs(p.Z) > edge) return "edge";
            var lot = WorldLayout.NearestLot(p, out float ld);
            if (lot != null && ld < 3f + r) return "lot " + lot.Id;
            float roadGap = (rules & PlanRules.Roadside) != 0 ? 0.6f : 1.1f;
            float rd = WorldLayout.RoadEdgeDist(p, out var road);
            if (road != null && rd < roadGap + r) return "road " + road.Name;
            float pd = WorldLayout.PlazaEdgeDist(p, out _);
            if ((rules & PlanRules.Plaza) == 0) { if (pd < 0.6f + r) return "plaza"; }
            else if (pd < -2.8f + r) return "plaza walk";
            if ((rules & PlanRules.Corridors) == 0 && InCorridor(p.X, p.Z, r)) return "corridor";
            float riverGap = (rules & PlanRules.Shore) != 0 ? 1.0f : 3.0f;
            if (WorldLayout.RiverEdgeDist(p) < riverGap + r) return "river";
            if (RailBlocks(p, r)) return "railway";
            var rc = p - WorldLayout.RanchCenter;
            float rl = rc.Length;
            if (MathF.Abs(rl - WorldLayout.RanchRadius) < 2f + r) return "paddock fence";
            if (rl < WorldLayout.RanchRadius && (rules & PlanRules.Paddock) == 0) return "paddock";
            if ((rules & PlanRules.Field) == 0 && WorldLayout.FieldAt(p, 1.2f + r) is FieldSite f) return "field " + f.Id;
            if ((rules & PlanRules.Site) == 0 && WorldLayout.SiteAt(p, r) is SceneSite st) return "site " + st.Id;
            if ((rules & PlanRules.Shore) == 0)
            {
                if (!Dry(p.X, p.Z) || !Dry(p.X + r, p.Z) || !Dry(p.X - r, p.Z) || !Dry(p.X, p.Z + r) || !Dry(p.X, p.Z - r)) return "water";
            }
            else if (!Dry(p.X, p.Z)) return "water";
            if (hf.Slope(p.X, p.Z) > 0.22f) return "slope";
            if (Overlaps(p.X, p.Z, r)) return "overlap";
            return null;
        }

        /// <summary>Is p (grown by r) on the railway's bed, or on a station (its platform, the station house and its yard)?</summary>
        public static bool RailBlocks(P2 p, float r)
        {
            if (!WorldLayout.RailSide(p, out float d, out float along, out int side)) return false;
            if (d < Railway.BedHalfWidth + 1.6f + r) return true;
            var st = WorldGen.StationAt(along, WorldLayout.Rail);
            return st != null && side == st.Side && d < StationSite.EdgeOffset + StationSite.PlatformWidth + 11f + r;
        }

        bool Dry(float x, float z) => float.IsNaN(hf.WaterAt(x, z)) && hf.Height(x, z) > hf.LakeLevel + 0.25f;

        // ---- the villagers' walking lines (VillagersFeature walks the same waypoints: each one to its four nearest)

        /// <summary>Where a town's villagers stroll (WalkLines.cs).</summary>
        public static List<P2> Waypoints(Town t) => WalkLines.Waypoints(t);

        void Corridors()
        {
            foreach (var t in WorldLayout.Towns) corridors[t] = WalkLines.Of(t);
        }

        public static P2 FrontOf(LotSite lot, float off) => WalkLines.FrontOf(lot, off);

        // ---- what the village dressing (WorldDressing) already put down

        void Existing()
        {
            foreach (var p in RoadLamps.Spots()) Reserve(p.X, p.Z, 0.6f);
            foreach (var (p, _, _) in WorldDressing.SignSpots()) Reserve(p.X, p.Z, 0.7f);
            Reserve(WorldLayout.StatueAt.X, WorldLayout.StatueAt.Z, 1.2f);
            // the cable car's stations and towers (CableCar/Model/CableLine.cs)
            if (Hearthwick.CableCar.CableLine.Get(hf) is Hearthwick.CableCar.CableLine cable)
            {
                foreach (var (c, r) in cable.Footprints()) Reserve(c.X, c.Z, r);
                foreach (var (c, r) in cable.Clearings()) Reserve(c.X, c.Z, r);
            }
            // Nerissa's shack on the beach, and the sand before its stairs (Shack/Model/ShackSpot.cs)
            if (Hearthwick.Shack.Model.ShackSpot.Get(hf) is Hearthwick.Shack.Model.ShackSpot shack)
            {
                Reserve(shack.At.X, shack.At.Z, Hearthwick.Shack.Model.ShackSpot.Clear);
                Reserve(shack.Foot.X, shack.Foot.Z, 3.6f);
            }
            // the traders' wagons, and room to stand in front of them (Trade/Model/TraderSpots.cs)
            foreach (var spot in Hearthwick.Trade.Model.TraderSpots.Get(hf))
                foreach (var (c, r) in spot.Footprints()) Reserve(c.X, c.Z, r);
            // the town shops' stalls (Friends/Model/Shops.cs)
            foreach (var shop in Hearthwick.Friends.Model.Shops.Get(hf))
                foreach (var (c, r) in shop.Footprints()) Reserve(c.X, c.Z, r);
            // the cartwright's yard (Carriages/Model/CarriageYard.cs)
            if (Hearthwick.Carriages.Model.CarriageYard.Get(hf) is { } yard)
                foreach (var (c, r) in yard.Footprints()) Reserve(c.X, c.Z, r);
            // the record keeper's place (Records/Model/RecordSpot.cs)
            if (Hearthwick.Records.Model.RecordSpot.Get(hf) is { } keeper)
                foreach (var (c, r) in keeper.Footprints()) Reserve(c.X, c.Z, r);
            // Falka's platform on the highest summit (Soaring/Model/SoarSpot.cs)
            if (Hearthwick.Soaring.Model.SoarSpot.Get(hf) is { } leap)
                foreach (var (c, r) in leap.Footprints()) Reserve(c.X, c.Z, r);
            // the sled run, its start and the place by its finish (Sledding/Model/SledRun.cs)
            if (Hearthwick.Sledding.Model.SledRun.Current is { } slide)
                foreach (var (c, r) in slide.Footprints()) Reserve(c.X, c.Z, r);
            // the archery range in the woods, its path and its signpost (Archery/Model/ArcherySpot.cs)
            if (Hearthwick.Archery.Model.ArcherySpot.Get(hf) is { } range)
                foreach (var (c, r) in range.Footprints()) Reserve(c.X, c.Z, r);
            // the rune stones, and where one stands to touch one (Runestones/Model/RuneStones.cs)
            foreach (var st in Hearthwick.Runestones.Model.RuneStones.Get(hf))
            {
                Reserve(st.At.X, st.At.Z, Hearthwick.Runestones.Model.RuneStone.Clear);
                Reserve(st.Stand.X, st.Stand.Z, 1.2f);
            }
            // the bank one watches the great water lilies from (Moonlight/Model/LilyGrove.cs)
            if (Hearthwick.Moonlight.Model.LilyGrove.Get(hf) is { } lilies) Reserve(lilies.Bank.X, lilies.Bank.Z, 4f);
            // the dwarves' hold and its grounds (World/WorldLayout.Hold.cs)
            if (WorldLayout.Hold is DwarfHold hold) Reserve(hold.At.X, hold.At.Z, DwarfHold.Grounds);
            // the caves' mouths (Caves/Model/CaveLayout.cs)
            if (!Core.FeatureCatalog.Disabled.Contains("caves"))
                foreach (var (c, r) in Hearthwick.Caves.CaveLayout.Get(hf).Clearings()) Reserve(c.X, c.Z, r);
        }

        // ---- placing

        /// <summary>The footprint radius of a prop (from its PropInfo, or a few known sizes).</summary>
        public static float Radius(string id) => id switch
        {
            "barrel" or "crate" or "flower_pot" or "basket" or "beehive" or "milestone" or "signpost" or "stool" => 0.42f,
            "scarecrow" => 0.5f,
            "sacks" or "chopping_block" or "pumpkin_pile" or "fishing_gear" => 0.55f,
            "woodpile" or "crate_stack" or "planter_box" or "wheat_stook" or "shrine" or "hay_bale" or "wheelbarrow" => 0.7f,
            "haystack" => 0.85f,
            "cart" => 1.55f,
            "barrel_group" => 1.25f,
            "laundry_line" => 1.0f,
            "tent" => 2.0f,
            "camp_tent" => 1.6f,
            "veggie_patch" => 1.6f,
            "mud_wallow" => 0.3f,   // the pigs walk onto it
            _ => PropInfos.Get(id) is PropInfo pi ? MathF.Max(pi.W, pi.D) * 1.5f * 0.45f : 0.6f,
        };

        /// <summary>Puts one prop down if it may stand there (or force), reserving its footprint.</summary>
        public PlanProp Put(string id, P2 p, float yawDeg, PlanRules rules = PlanRules.None, float scale = 1f, float lift = 0f, bool force = false, float radius = -1f)
        {
            float r = (radius >= 0 ? radius : Radius(id)) * scale;
            if (!force && lift <= 0f && Why(p, r, rules) is string why)
            {
                Dropped++;
                if (Debug) GD.Print($"[plan] dropped {id} at ({p.X:0.0}, {p.Z:0.0}): {why}");
                return null;
            }
            var pp = new PlanProp { Id = id, X = p.X, Z = p.Z, Yaw = Mathf.DegToRad(yawDeg), Scale = scale, Lift = lift, Seed = (int)(p.X * 13.7f) * 31 + (int)(p.Z * 7.3f) };
            Props.Add(pp);
            if (lift <= 0f) Reserve(p.X, p.Z, r);
            return pp;
        }

        /// <summary>A point offset (dx, dz) in a frame at `at` turned by yawDeg (local -Z = the frame's front).</summary>
        public static P2 Local(P2 at, float yawDeg, float dx, float dz)
        {
            float y = Mathf.DegToRad(yawDeg), c = MathF.Cos(y), s = MathF.Sin(y);
            return new P2(at.X + dx * c + dz * s, at.Z - dx * s + dz * c);
        }

        /// <summary>The yaw (degrees) that makes something at `from` face `to`.</summary>
        public static float YawToward(P2 from, P2 to)
        {
            var d = to - from;
            return Mathf.RadToDeg(MathF.Atan2(-d.X, -d.Z));
        }

        /// <summary>A composed group (Groups in WorldPlan.Places.cs) at `at`, its front facing yawDeg. Items that may not
        /// stand are left out; stacked items stay only on a kept base. Returns how many items were placed.</summary>
        public int Group(string name, P2 at, float yawDeg, PlanRules rules = PlanRules.None)
        {
            if (!Groups.TryGetValue(name, out var items)) { GD.PrintErr($"[plan] no group {name}"); return 0; }
            // every item is checked against what was there before the group (its own items may touch), then all are reserved
            var keep = new List<(Item It, P2 P)>();
            bool baseKept = false;
            foreach (var it in items)
            {
                var p = Local(at, yawDeg, it.X, it.Z);
                if (it.Lift > 0) { if (baseKept) keep.Add((it, p)); continue; }
                if (Why(p, Radius(it.Id) * it.Scale, rules) is string why)
                {
                    Dropped++;
                    if (Debug) GD.Print($"[plan] dropped {it.Id} of {name} at ({p.X:0.0}, {p.Z:0.0}): {why}");
                    continue;
                }
                keep.Add((it, p));
                baseKept = true;
            }
            foreach (var (it, p) in keep) Put(it.Id, p, yawDeg + it.Yaw, rules, it.Scale, it.Lift, force: true);
            return keep.Count;
        }

        /// <summary>A run of fence / hedge / wall pieces along a polyline (pieces that may not stand are skipped).</summary>
        public int Line(LineKind kind, IList<P2> pts, PlanRules rules = PlanRules.None, float startGap = 0f, float endGap = 0f)
        {
            const float Piece = 1.5f;
            int n = 0;
            float total = 0;
            for (int i = 0; i + 1 < pts.Count; i++) total += (pts[i + 1] - pts[i]).Length;
            // pieces that may stand, in runs; a run of fewer than three pieces is left out (no lonely stubs)
            var run = new List<PlanSegment>();
            void Flush()
            {
                if (run.Count >= 3)
                    foreach (var sg in run) { Segments.Add(sg); Reserve(sg.X, sg.Z, 0.75f); n++; }
                else Dropped += run.Count;
                run.Clear();
            }
            float acc = 0;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                float len = (b - a).Length;
                if (len < 0.1f) continue;
                var d = (b - a) * (1f / len);
                int count = Math.Max(1, (int)MathF.Round(len / Piece));
                float step = len / count;
                for (int k = 0; k < count; k++)
                {
                    float s = acc + (k + 0.5f) * step;
                    if (s < startGap || s > total - endGap) continue;
                    var c = a + d * ((k + 0.5f) * step);
                    if (!Free(c, 0.55f, rules | PlanRules.Roadside)) { Dropped++; Flush(); continue; }
                    run.Add(new PlanSegment { Kind = kind, X = c.X, Z = c.Z, Yaw = MathF.Atan2(-d.Z, d.X) });
                }
                acc += len;
            }
            Flush();
            return n;
        }

        public PlanYard Yard(string kind, P2 center, float radius, int count)
        {
            var y = new PlanYard { Kind = kind, Center = center, Radius = radius, Count = count };
            Yards.Add(y);
            return y;
        }
    }
}
