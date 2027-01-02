// The world map: towns, roads, rivers, the lake, the coast, the railway, fields, set pieces and the building lots.
// Hearthwick, the home village in the middle (its lots, lanes, fields, ranch, lake and the Willow River), is authored
// here by hand; everything around it (the other towns with their streets and lots, the roads between them, the rivers
// running down to the sea, the railway loop and its stations, the farms) is generated from the seed (WorldLayout.Gen.cs).
// Engine-free data (plain floats) so the tests can read it. World units are metres; x grows east, z grows south (Godot's
// -Z is north). Lots are rotated in quarter turns so their front edge faces a road.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public readonly record struct P2(float X, float Z)
    {
        public static P2 operator +(P2 a, P2 b) => new(a.X + b.X, a.Z + b.Z);
        public static P2 operator -(P2 a, P2 b) => new(a.X - b.X, a.Z - b.Z);
        public static P2 operator *(P2 a, float s) => new(a.X * s, a.Z * s);
        public float Length => MathF.Sqrt(X * X + Z * Z);
        public float Dot(P2 o) => X * o.X + Z * o.Z;
        public P2 Normalized => Length > 1e-6f ? this * (1f / Length) : new P2(0, -1);
        /// <summary>The direction 90 degrees clockwise seen from above (to the right of travelling along this one).</summary>
        public P2 Right => new(-Z, X);
    }

    public sealed class LotSite
    {
        public string Id, Name;
        public P2 Center;
        public int Width, Depth;          // tiles
        /// <summary>Quarter turns (0..3): 0 = the front edge faces north (-z), 1 = faces west... see FrontDir.</summary>
        public int Turns;
        /// <summary>The house template built there on a new game (null: an empty lot for the player).</summary>
        public string Template;
        public string Region = "Hearthwick";
        /// <summary>Marked out by the player (Plots.cs), not part of the generated world.</summary>
        public bool Custom;
        /// <summary>Carved into the rock of the dwarves' halls (Dwarves/Model/HallsPlan.cs), deep under the mountains' ground: never in
        /// WorldLayout.Lots.</summary>
        public bool Halls;
        /// <summary>The ground of something the towns build together (Projects/): which kind; null for a lot. Such a site has no LotNode.</summary>
        public string Project;
    }

    public sealed class Road
    {
        public string Name;
        public List<P2> Points = new();
        public float Width = 4f;
        public bool Cobbled;
        /// <summary>A street inside a town (lamps along it, villagers walk it); else a country road.</summary>
        public bool Street;
    }

    /// <summary>A farm field: a rectangle (W along its local x, D along local z, turned by YawDeg) sown with one crop.</summary>
    public sealed class FieldSite
    {
        public string Id;
        public P2 Center;
        public float W, D, YawDeg;
        /// <summary>wheat | barley | cabbage | pumpkin | lavender | beans | veg (rows of mixed vegetables).</summary>
        public string Crop;
        /// <summary>none | fence | hedge | wall: what borders it.</summary>
        public string Border = "fence";
    }

    /// <summary>A countryside set piece (windmill, pasture, camp, harbour...): a clearing where nothing else grows.</summary>
    public sealed class SceneSite
    {
        public string Id;
        public P2 Center;
        public float Radius;
        /// <summary>What it is when the id is unique per town (harbour, lighthouse...): the id is then kind_town.</summary>
        public string Kind;
        /// <summary>Which way it faces (radians, Godot yaw), when that matters (the harbour's pier points out to sea).</summary>
        public float Yaw;
    }

    /// <summary>A river: a polyline from its spring down to the lake or the sea, widening as it goes.</summary>
    public sealed class RiverPath
    {
        public string Name;
        public List<P2> Points = new();
        public float HalfWidth = 5f, MouthHalfWidth = 5f, Depth = 1.1f;
        /// <summary>Its water stays at sea level the whole way (the lake's outlet to the sea).</summary>
        public bool Flat;
        /// <summary>A pond at its first point (0: none).</summary>
        public float SpringRadius;
        /// <summary>The pond the seed gave it, once a brook comes down to it instead (World/Headwaters.cs); 0 before that.</summary>
        public float Pond;
        /// <summary>Its points, half width and levels as the seed laid them out, where its steep first stretch was given to the brook.</summary>
        public (List<P2> Points, float HalfWidth)? Whole;
        /// <summary>A brook from the mountains, and the river it Feeds (World/Headwaters.cs); its falls, and half its width every
        /// LevelStep metres.</summary>
        public bool Brook;
        public RiverPath Feeds;
        public readonly List<BrookFall> Falls = new();
        public float[] Widths;
        /// <summary>Its water's levels (Heightfield.RiverLevels) are given every so many metres along it.</summary>
        public float LevelStep = Heightfield.RiverStep;
        public float Length;
        /// <summary>Its place in WorldLayout.Rivers.</summary>
        public int Index;
        public P2 Spring => Points[0];
        /// <summary>The fall that is this far along it, if one is.</summary>
        public BrookFall? FallAt(float along)
        {
            foreach (var f in Falls) if (along > f.From && along < f.To) return f;
            return null;
        }
        public float HalfWidthAt(float along)
        {
            if (Widths == null) return Tapered(along);
            float f = Math.Clamp(along / LevelStep, 0f, Widths.Length - 1.001f);
            int i = (int)f;
            return Widths[i] + (Widths[i + 1] - Widths[i]) * (f - i);
        }
        float Tapered(float along) => HalfWidth + (MouthHalfWidth - HalfWidth) * Math.Clamp(along / Math.Max(1f, Length), 0f, 1f);
    }

    /// <summary>A town: a cobbled plaza in the middle, streets with lots along them, a railway station at its edge.</summary>
    public sealed class Town
    {
        public string Id, Name;
        public P2 Center;
        /// <summary>How far its houses reach from the centre (plus a margin).</summary>
        public float Radius = 90f;
        public float PlazaRadius = 12f;
        public bool Port, Authored;
        public StationSite Station;
        public readonly List<Road> Streets = new();
        public readonly List<LotSite> Lots = new();
        /// <summary>Where its streets end (the country roads start there).</summary>
        public readonly List<P2> Gates = new();
        public int Seed;
    }

    /// <summary>A railway station: a straight platform beside the track (on the Side of the travel direction).</summary>
    public sealed class StationSite
    {
        public string Id, Name;
        public Town Town;
        /// <summary>Distance along the railway of the platform's middle.</summary>
        public float Along;
        public P2 Center, Dir;
        /// <summary>+1: the platform is on the right of the travel direction, -1 on the left.</summary>
        public int Side = 1;
        public const float PlatformLength = 46f, PlatformWidth = 4.5f;
        /// <summary>The platform edge's distance from the track centre line.</summary>
        public const float EdgeOffset = 1.9f;
        /// <summary>The middle of the platform (where people stand).</summary>
        public P2 PlatformCenter => Center + Dir.Right * (Side * (EdgeOffset + PlatformWidth * 0.5f));
    }

    /// <summary>The railway: a closed loop through every town's station, sampled every StepLen metres.</summary>
    public sealed class Railway
    {
        public readonly List<P2> Points = new();
        public float StepLen = 2f;
        public float Length;
        public readonly List<StationSite> Stations = new();
        public const float Gauge = 1.2f;
        /// <summary>The flat bed the sleepers lie on, each side of the centre line.</summary>
        public const float BedHalfWidth = 2.2f;

        public float Wrap(float s) => Length <= 0 ? 0 : ((s % Length) + Length) % Length;

        public P2 At(float s)
        {
            s = Wrap(s);
            float f = s / StepLen;
            int i = (int)f, n = Points.Count;
            float t = f - i;
            var a = Points[i % n]; var b = Points[(i + 1) % n];
            return a + (b - a) * t;
        }

        public P2 DirAt(float s) => (At(s + 1.5f) - At(s - 1.5f)).Normalized;
    }

    public static partial class WorldLayout
    {
        public const float HalfSize = 1024f;         // the valley spans [-1024, 1024] on both axes
        /// <summary>The mountains: the world runs on this far north of the valley's square (WorldLayout.Mountains.cs).
        /// Nothing is built there: the towns, roads, rivers and the railway all stay in the square.</summary>
        public const float NorthSize = 768f;
        /// <summary>The open sea: the world runs on this far south of the valley's square, all of it sea (the storm stands
        /// OffCoast out in it, and Pearlspire, the nereids' palace, on a rock out there: WorldLayout.Palace.cs). Nothing the
        /// seed lays out along the coast goes there (it keeps to ShoreStorm).</summary>
        public const float SouthSize = 640f;
        /// <summary>The world's north and south edges (x spans [-HalfSize, HalfSize], z spans [MinZ, MaxZ]).</summary>
        public const float MinZ = -(HalfSize + NorthSize), MaxZ = HalfSize + SouthSize;
        public const float Cell = 2f;                // terrain sample spacing
        public const int SamplesX = 1025;            // (2 * HalfSize / Cell) + 1
        public const int SamplesZ = 1729;            // ((MaxZ - MinZ) / Cell) + 1
        /// <summary>Nobody goes nearer the world's edge than this (the player is held there: Inside).</summary>
        public const float EdgeMargin = 14f;

        /// <summary>Is (x, z) in the world, at least margin from its edge?</summary>
        public static bool Inside(float x, float z, float margin = 0f) =>
            MathF.Abs(x) <= HalfSize - margin && z >= MinZ + margin && z <= MaxZ - margin;
        public const float WaterLevel = 0f;          // lake / sea level
        public const float Tile = 1.5f;              // building grid tile, metres
        public const int DefaultSeed = 1207;
        /// <summary>The seed the generated part of the world (and the terrain's noise) comes from.</summary>
        public static int Seed { get; private set; }

        public static readonly P2 Plaza = new(0, 0);
        public const float PlazaRadius = 12f;
        /// <summary>Hearthwick's statue, in the middle of Mill Lane where it leaves the plaza.</summary>
        public static readonly P2 StatueAt = new(0, -16.5f);
        public static readonly P2 Spawn = new(2.5f, 4.5f);

        public static readonly P2 LakeCenter = new(215, 265);
        public const float LakeRadius = 88f;

        public static readonly P2 RanchCenter = new(-190, 78);
        public const float RanchRadius = 34f;

        /// <summary>The village duck pond (the site "duck_pond"): the water's radius, and how far it lies above the ground
        /// at its centre. It is drawn on the ground (WorldDecor.DuckPond), not dug into the heights.</summary>
        public const float DuckPondRadius = 4.6f, DuckPondLift = 0.14f;

        /// <summary>The Willow River (Rivers[0]) springs from a pond in the hills north-west of Hearthwick.</summary>
        public static P2 SpringPond => Rivers[0].Points[0];
        public const float SpringPondRadius = 15f;
        public const float RiverHalfWidth = 5f;
        public const float RiverDepth = 1.1f;

        // ---- everything in the world (authored + generated; Build fills them)
        public static readonly List<Road> Roads = new();
        public static readonly List<LotSite> Lots = new();
        public static readonly List<FieldSite> Fields = new();
        public static readonly List<SceneSite> Sites = new();
        public static readonly List<RiverPath> Rivers = new();
        public static readonly List<Town> Towns = new();
        public static Railway Rail { get; private set; } = new();
        public static Town Hearthwick => Towns[0];
        /// <summary>The name of the sea's coast (after the port town).</summary>
        public static string CoastName = Loc.N("The Coast");

        /// <summary>Builds the default world map if nothing was built yet (WorldGen.Generate calls it). Not a static
        /// constructor: the generation runs on several threads, which would wait for the type to finish initialising.</summary>
        public static void Ensure() { if (Rivers.Count == 0) Build(DefaultSeed); }

        /// <summary>(Re)builds the world map for a seed: Hearthwick as authored, the rest generated.</summary>
        public static void Build(int seed)
        {
            if (Rivers.Count > 0 && seed == Seed) return;
            Seed = seed;
            Roads.Clear(); Lots.Clear(); Fields.Clear(); Sites.Clear(); Rivers.Clear(); Towns.Clear();
            Rail = new Railway();
            AddHearthwick();
            Hold = null; Palace = null;
            PlaceMountains();
            laidOut = null;
            Generate();
            MarkLaidOut();
            WindFront();
            WindSides();
            PlaceSea();
            PlaceHold();
            PlacePalace();
            PlaceSnowLine();
            Index();
        }

        // ------------------------------------------------------------------ Hearthwick (authored)

        static void AddHearthwick()
        {
            var home = new Town { Id = "hearthwick", Name = "Hearthwick", Center = Plaza, Radius = 95f, PlazaRadius = PlazaRadius, Authored = true, Seed = 1 };
            Towns.Add(home);
            Rivers.Add(new RiverPath
            {
                Name = "Willow River", HalfWidth = RiverHalfWidth, MouthHalfWidth = RiverHalfWidth, Depth = RiverDepth, SpringRadius = SpringPondRadius,
                Points = { new(-262, -392), new(-176, -282), new(-122, -190), new(-100, -96), new(-96, -24), new(-108, 48), new(-86, 128), new(-30, 176), new(52, 214), new(150, 250), new(215, 265) },
            });
            Roads.AddRange(new[]
            {
                new Road { Name = "King's Road", Width = 5f, Points = { new(-330, 10), new(-240, 4), new(-150, 0), new(-60, 0), new(0, 0), new(70, -1), new(160, 2), new(250, -6), new(340, -2) } },
                new Road { Name = "Mill Lane", Width = 4f, Street = true, Points = { new(0, 0), new(0, -60), new(-2, -120), new(-20, -150), new(-48, -170) } },
                new Road { Name = "Meadow Lane", Width = 4f, Street = true, Points = { new(0, 0), new(0, 60), new(4, 130) } },
                new Road { Name = "Lakeside Path", Width = 3.2f, Points = { new(150, 2), new(156, 60), new(152, 128) } },
                new Road { Name = "Ranch Track", Width = 3.2f, Points = { new(-190, 1), new(-190, 12) } },
            });
            home.Streets.AddRange(Roads.GetRange(0, 3));
            home.Gates.AddRange(new P2[] { new(-330, 10), new(340, -2), new(-48, -170), new(4, 130), new(152, 128) });
            Lots.AddRange(new[]
            {
                // the village around the plaza (fronts toward the King's Road / the lanes)
                new LotSite { Id = "rosehip", Name = "Rosehip Cottage", Center = new(-23, -20), Width = 14, Depth = 12, Turns = 2, Template = "cottage" },
                new LotSite { Id = "miller", Name = "Miller's Row", Center = new(23, -20), Width = 14, Depth = 12, Turns = 2, Template = "bakery" },
                new LotSite { Id = "tavern", Name = "Tavern Corner", Center = new(-25, 21), Width = 16, Depth = 14, Turns = 0, Template = "tavern" },
                new LotSite { Id = "smithy", Name = "Smithy Yard", Center = new(23, 20), Width = 14, Depth = 12, Turns = 0, Template = "smithy" },
                new LotSite { Id = "brookside", Name = "Brookside", Center = new(-55, -20), Width = 14, Depth = 12, Turns = 2 },
                new LotSite { Id = "orchard", Name = "Old Orchard", Center = new(56, -21), Width = 16, Depth = 12, Turns = 2 },
                new LotSite { Id = "lantern", Name = "Lantern Lane", Center = new(-56, 21), Width = 14, Depth = 12, Turns = 0 },
                new LotSite { Id = "sunny", Name = "Sunny Patch", Center = new(56, 21), Width = 14, Depth = 12, Turns = 0 },
                new LotSite { Id = "hillcrest", Name = "Hillcrest", Center = new(20, -72), Width = 14, Depth = 14, Turns = 1 },
                new LotSite { Id = "meadowview", Name = "Meadow View", Center = new(-20, -72), Width = 14, Depth = 14, Turns = 3 },
                new LotSite { Id = "southfield", Name = "Southfield", Center = new(20, 76), Width = 14, Depth = 14, Turns = 1 },
                // out in the countryside
                new LotSite { Id = "ranch", Name = "Clover Ranch", Center = new(-190, 22), Width = 16, Depth = 12, Turns = 0, Template = "stable", Region = "Clover Ranch" },
                new LotSite { Id = "mill", Name = "Riverbend", Center = new(-62, -186), Width = 14, Depth = 12, Turns = 3, Template = "cottage_small", Region = "Riverbend" },
                new LotSite { Id = "lakeside", Name = "Lakeside", Center = new(152, 140), Width = 16, Depth = 14, Turns = 0, Region = "Lakeside" },
                new LotSite { Id = "ridge", Name = "Windy Ridge", Center = new(260, -40), Width = 12, Depth = 12, Turns = 2, Region = "Windy Ridge" },
            });
            foreach (var l in Lots) if (l.Region == "Hearthwick") home.Lots.Add(l);
            Fields.AddRange(new[]
            {
                new FieldSite { Id = "south_wheat", Center = new(58, 60), W = 44, D = 26, YawDeg = 0, Crop = "wheat", Border = "fence" },
                new FieldSite { Id = "south_veg", Center = new(58, 96), W = 40, D = 22, YawDeg = 0, Crop = "veg", Border = "hedge" },
                new FieldSite { Id = "west_pumpkin", Center = new(-46, 62), W = 30, D = 22, YawDeg = 4, Crop = "pumpkin", Border = "fence" },
                new FieldSite { Id = "west_lavender", Center = new(-46, 94), W = 30, D = 18, YawDeg = 4, Crop = "lavender", Border = "wall" },
                new FieldSite { Id = "north_barley", Center = new(42, -112), W = 40, D = 26, YawDeg = -3, Crop = "barley", Border = "hedge" },
                new FieldSite { Id = "north_beans", Center = new(-46, -108), W = 28, D = 20, YawDeg = 2, Crop = "beans", Border = "fence" },
                new FieldSite { Id = "ranch_wheat", Center = new(-140, 42), W = 30, D = 20, YawDeg = 0, Crop = "wheat", Border = "wall" },
                new FieldSite { Id = "east_wheat", Center = new(108, -38), W = 36, D = 24, YawDeg = 2, Crop = "wheat", Border = "fence" },
                new FieldSite { Id = "east_cabbage", Center = new(108, 38), W = 36, D = 22, YawDeg = -2, Crop = "cabbage", Border = "hedge" },
            });
            Sites.AddRange(new[]
            {
                new SceneSite { Id = "windmill", Center = new(26, -142), Radius = 11 },
                new SceneSite { Id = "pasture", Center = new(196, -76), Radius = 26 },
                new SceneSite { Id = "shepherd_hut", Center = new(218, -100), Radius = 7 },
                new SceneSite { Id = "cow_pasture", Center = new(-140, 100), Radius = 17 },
                new SceneSite { Id = "camp", Center = new(-160, 125), Radius = 9 },
                new SceneSite { Id = "picnic", Center = new(-80, 26), Radius = 5 },
                new SceneSite { Id = "dock", Center = new(176, 168), Radius = 9 },
                new SceneSite { Id = "duck_pond", Center = new(-22, 53), Radius = 6.5f },
                new SceneSite { Id = "barn", Center = new(128, 74), Radius = 10 },
            });
        }

        /// <summary>Hearthwick's pig pens: by the barn, at Clover Ranch, at Riverbend and at the south end of the village. Set
        /// pieces like the rest, but added after the generated roads and railway (Livestock in WorldLayout.Gen.cs), where they fit.</summary>
        static readonly (string Id, P2 At)[] HearthwickPens =
        {
            ("pig_pen_barn", new(128, 98)), ("pig_pen_ranch", new(-224, 42)), ("pig_pen_riverbend", new(-60, -224)), ("pig_pen_village", new(-15, 78)),
        };

        /// <summary>Direction (unit, world) the lot's front edge faces for a number of quarter turns.</summary>
        public static P2 FrontDir(int turns) => (turns & 3) switch { 0 => new(0, -1), 1 => new(-1, 0), 2 => new(0, 1), _ => new(1, 0) };

        /// <summary>Lot footprint size in metres along world x and z (turns swap them).</summary>
        public static (float X, float Z) LotExtent(LotSite s) => (s.Turns & 1) == 0 ? (s.Width * Tile, s.Depth * Tile) : (s.Depth * Tile, s.Width * Tile);

        public static LotSite FindLot(string id) => Lots.Find(l => l.Id == id);

        /// <summary>Adds a lot after the world was built (a plot the player marked out) and indexes it.</summary>
        public static void AddLot(LotSite s)
        {
            Lots.Add(s);
            IndexLot(s);
        }

        /// <summary>Takes a lot added with AddLot away again.</summary>
        public static void RemoveLot(LotSite s)
        {
            if (!Lots.Remove(s)) return;
            lotIdx = new BoxIndex<LotSite>(HalfSize, LotReach);
            foreach (var l in Lots) IndexLot(l);
        }
        public static Town FindTown(string id) => Towns.Find(t => t.Id == id || string.Equals(t.Name, id, StringComparison.OrdinalIgnoreCase));

        // ---- geometry helpers

        /// <summary>Distance from p to the segment a-b, and the parameter t (0..1) of the closest point.</summary>
        public static float SegDist(P2 p, P2 a, P2 b, out float t)
        {
            var ab = b - a;
            float l2 = ab.Dot(ab);
            t = l2 < 1e-6f ? 0 : Math.Clamp((p - a).Dot(ab) / l2, 0f, 1f);
            return (p - (a + ab * t)).Length;
        }

        /// <summary>Distance to a polyline; along = distance along it to the closest point (metres).</summary>
        public static float PolyDist(P2 p, List<P2> pts, out float along)
        {
            float best = float.MaxValue, acc = 0; along = 0;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float d = SegDist(p, pts[i], pts[i + 1], out float t);
                float len = (pts[i + 1] - pts[i]).Length;
                if (d < best) { best = d; along = acc + t * len; }
                acc += len;
            }
            return best;
        }

        public static float PolyLength(List<P2> pts)
        {
            float l = 0;
            for (int i = 0; i + 1 < pts.Count; i++) l += (pts[i + 1] - pts[i]).Length;
            return l;
        }

        /// <summary>The point at distance s along a polyline.</summary>
        public static P2 PolyAt(List<P2> pts, float s)
        {
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float len = (pts[i + 1] - pts[i]).Length;
                if (s <= len || i + 2 == pts.Count) return pts[i] + (pts[i + 1] - pts[i]) * Math.Clamp(s / Math.Max(len, 1e-4f), 0f, 1f);
                s -= len;
            }
            return pts[^1];
        }

        /// <summary>The direction of a polyline at distance s along it.</summary>
        public static P2 PolyDir(List<P2> pts, float s)
        {
            float len = PolyLength(pts);
            var a = PolyAt(pts, Math.Max(0, s - 1f)); var b = PolyAt(pts, Math.Min(len, s + 1f));
            return (b - a).Normalized;
        }

        /// <summary>Is p inside a lot's footprint grown by margin metres?</summary>
        public static bool InLot(P2 p, LotSite s, float margin)
        {
            var (ex, ez) = LotExtent(s);
            return Math.Abs(p.X - s.Center.X) <= ex * 0.5f + margin && Math.Abs(p.Z - s.Center.Z) <= ez * 0.5f + margin;
        }

        /// <summary>Distance from p to the lot's rectangle (0 inside).</summary>
        public static float LotDist(P2 p, LotSite s)
        {
            var (ex, ez) = LotExtent(s);
            float dx = Math.Max(0, Math.Abs(p.X - s.Center.X) - ex * 0.5f), dz = Math.Max(0, Math.Abs(p.Z - s.Center.Z) - ez * 0.5f);
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        public static SceneSite FindSite(string id) => Sites.Find(s => s.Id == id);

        /// <summary>The point p in a field's local frame (x along its width, z along its depth, origin at its centre).</summary>
        public static P2 FieldLocal(P2 p, FieldSite f)
        {
            float a = f.YawDeg * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a);
            var d = p - f.Center;
            return new P2(d.X * c - d.Z * s, d.X * s + d.Z * c);
        }

        /// <summary>A field's local point back in the world.</summary>
        public static P2 FieldWorld(P2 local, FieldSite f)
        {
            float a = f.YawDeg * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a);
            return new P2(f.Center.X + local.X * c + local.Z * s, f.Center.Z - local.X * s + local.Z * c);
        }

        /// <summary>Is p inside a field grown by margin metres?</summary>
        public static bool InField(P2 p, FieldSite f, float margin)
        {
            var l = FieldLocal(p, f);
            return Math.Abs(l.X) <= f.W * 0.5f + margin && Math.Abs(l.Z) <= f.D * 0.5f + margin;
        }

        // ------------------------------------------------------------------ the coast

        /// <summary>Where the coast is at a given x (the sea is south of it, z greater).</summary>
        public static float CoastZ(float x) =>
            CoastBase + Noise.Fbm(x / 380f, 0.5f, Seed + 17, 3) * 85f + Noise.Fbm(x / 110f, 3.5f, Seed + 18, 2) * 22f;
        public const float CoastBase = 660f;

        /// <summary>How far p is inland from the coast (negative out at sea).</summary>
        public static float CoastDist(float x, float z) => CoastZ(x) - z;

        // ------------------------------------------------------------------ indexed queries

        static SegIndex roadIdx, riverIdx, railIdx;
        static float[] roadHalf;
        static BoxIndex<LotSite> lotIdx;
        static BoxIndex<FieldSite> fieldIdx;
        static BoxIndex<SceneSite> siteIdx;
        /// <summary>How far the polyline queries look (farther: nothing is near).</summary>
        public const float Reach = 48f;
        /// <summary>The rivers are looked up farther (their valleys reach out ~90 m).</summary>
        public const float RiverReach = 96f;
        const float LotReach = 24f, FieldReach = 12f;

        static void Index()
        {
            roadIdx = new SegIndex(Reach, HalfSize);
            roadHalf = new float[Roads.Count];
            for (int i = 0; i < Roads.Count; i++) { roadIdx.Add(i, Roads[i].Points); roadHalf[i] = Roads[i].Width * 0.5f; }
            IndexRivers();
            railIdx = new SegIndex(Reach, HalfSize);
            if (Rail.Points.Count > 2) railIdx.Add(0, Rail.Points, closed: true);
            lotIdx = new BoxIndex<LotSite>(HalfSize, LotReach);
            foreach (var l in Lots) IndexLot(l);
            fieldIdx = new BoxIndex<FieldSite>(HalfSize, FieldReach);
            foreach (var f in Fields)
            {
                float r = MathF.Sqrt(f.W * f.W + f.D * f.D) * 0.5f;
                fieldIdx.Add(f, f.Center.X - r, f.Center.Z - r, f.Center.X + r, f.Center.Z + r, FieldReach);
            }
            siteIdx = new BoxIndex<SceneSite>(HalfSize, FieldReach);
            foreach (var s in Sites) siteIdx.Add(s, s.Center.X - s.Radius, s.Center.Z - s.Radius, s.Center.X + s.Radius, s.Center.Z + s.Radius, FieldReach);
        }

        /// <summary>The rivers alone, once their brooks are laid (World/Headwaters.cs), which reach into the mountains.</summary>
        internal static void IndexRivers()
        {
            var idx = new SegIndex(RiverReach, Rivers.Exists(r => r.Brook) ? -MinZ : HalfSize);
            for (int i = 0; i < Rivers.Count; i++) { Rivers[i].Index = i; Rivers[i].Length = PolyLength(Rivers[i].Points); idx.Add(i, Rivers[i].Points); }
            riverIdx = idx;
        }

        static void IndexLot(LotSite l)
        {
            var (ex, ez) = LotExtent(l);
            lotIdx.Add(l, l.Center.X - ex / 2, l.Center.Z - ez / 2, l.Center.X + ex / 2, l.Center.Z + ez / 2, LotReach);
        }

        /// <summary>Distance from p to the nearest road's edge (negative on it), or float.MaxValue beyond Reach.</summary>
        public static float RoadEdgeDist(P2 p, out Road road)
        {
            road = null;
            if (!roadIdx.Nearest(p, out float d, out int owner, out _, roadHalf)) return float.MaxValue;
            road = Roads[owner];
            return d;
        }

        public static float RoadEdgeDist(P2 p) => RoadEdgeDist(p, out _);

        /// <summary>Distance from p to the nearest road's centre line, or float.MaxValue beyond Reach.</summary>
        public static float RoadCenterDist(P2 p, out Road road)
        {
            road = null;
            if (!roadIdx.Nearest(p, out float d, out int owner, out _)) return float.MaxValue;
            road = Roads[owner];
            return d;
        }

        /// <summary>Every road with its centre line within r (at most Reach) of p.</summary>
        public static void RoadsNear(P2 p, float r, HashSet<int> into) => roadIdx.Near(p, r, into);

        /// <summary>Distance from p to the nearest river's centre line (float.MaxValue beyond RiverReach), which river, and how
        /// far along it.</summary>
        public static float RiverDist(P2 p, out RiverPath river, out float along)
        {
            river = null;
            if (!riverIdx.Nearest(p, out float d, out int owner, out along)) return float.MaxValue;
            river = Rivers[owner];
            return d;
        }

        public static float RiverDist(P2 p) => RiverDist(p, out _, out _);

        /// <summary>Distance from p to the nearest river's bank line (negative in the water's channel).</summary>
        public static float RiverEdgeDist(P2 p)
        {
            float d = RiverDist(p, out var r, out float along);
            return r == null ? float.MaxValue : d - r.HalfWidthAt(along);
        }

        /// <summary>Distance from p to the railway's centre line (float.MaxValue beyond Reach) and the distance along it.</summary>
        public static float RailDist(P2 p, out float along)
        {
            if (railIdx == null || !railIdx.Nearest(p, out float d, out _, out along)) { along = 0; return float.MaxValue; }
            return d;
        }

        public static float RailDist(P2 p) => RailDist(p, out _);

        /// <summary>The railway's distance, along and which side p is on (+1 right of the travel direction).</summary>
        public static bool RailSide(P2 p, out float dist, out float along, out int side)
        {
            side = 0; dist = float.MaxValue; along = 0;
            return railIdx != null && railIdx.NearestSigned(p, out dist, out _, out along, out side);
        }

        /// <summary>The lot nearest to p within 24 m (null: none) and its distance.</summary>
        public static LotSite NearestLot(P2 p, out float dist)
        {
            LotSite best = null; dist = float.MaxValue;
            foreach (var l in lotIdx.At(p))
            {
                float d = LotDist(p, l);
                if (d < dist) { dist = d; best = l; }
            }
            return best;
        }

        /// <summary>The lots that may be within 24 m of p (test them with LotDist); do not change the list.</summary>
        public static List<LotSite> LotsAt(P2 p) => lotIdx.At(p);

        /// <summary>Is p within margin (at most 24 m) of a lot?</summary>
        public static bool NearLot(P2 p, float margin)
        {
            foreach (var l in lotIdx.At(p)) if (LotDist(p, l) < margin) return true;
            return false;
        }

        /// <summary>The field at p (grown by margin, at most 12 m), or null.</summary>
        public static FieldSite FieldAt(P2 p, float margin)
        {
            foreach (var f in fieldIdx.At(p)) if (InField(p, f, margin)) return f;
            return null;
        }

        /// <summary>The set piece whose clearing (grown by margin, at most 12 m) holds p, or null.</summary>
        public static SceneSite SiteAt(P2 p, float margin)
        {
            foreach (var s in siteIdx.At(p)) if ((p - s.Center).Length < s.Radius + margin) return s;
            return null;
        }

        /// <summary>The town whose plaza centre is nearest to p, and the distance to it.</summary>
        public static Town NearestPlaza(P2 p, out float dist)
        {
            Town best = null; dist = float.MaxValue;
            foreach (var t in Towns)
            {
                float d = (p - t.Center).Length;
                if (d < dist) { dist = d; best = t; }
            }
            return best;
        }

        /// <summary>Distance from p to the nearest plaza's rim (negative inside), and that town.</summary>
        public static float PlazaEdgeDist(P2 p, out Town town)
        {
            town = null; float best = float.MaxValue;
            foreach (var t in Towns)
            {
                float d = (p - t.Center).Length - t.PlazaRadius;
                if (d < best) { best = d; town = t; }
            }
            return best;
        }

        /// <summary>The town p is in (within its radius plus extra), or null.</summary>
        public static Town TownAt(P2 p, float extra = 0f)
        {
            foreach (var t in Towns) if ((p - t.Center).Length < t.Radius + extra) return t;
            return null;
        }

        /// <summary>A name RegionAt gave, as the player reads it in the language now. RegionAt's own text stays English
        /// (the journal keeps it, a pet's status compares it, MCP and the agents read it), so translate it where it is
        /// shown, with this. Names (towns, peaks, rivers, caves, the range) stay as they are.</summary>
        public static string ShowRegion(string region)
        {
            if (string.IsNullOrEmpty(region) || Loc.English) return region;
            if (region.Length > 8 && region.EndsWith(" Station", StringComparison.Ordinal)) return Loc.F("{0} Station", region[..^8]);
            if (region == CoastName && region.Length > 10 && region.StartsWith("The ", StringComparison.Ordinal) && region.EndsWith(" Coast", StringComparison.Ordinal))
                return Loc.F("The {0} Coast", region[4..^6]);
            return Loc.T(region);
        }

        /// <summary>What the HUD calls the place at p (English: show it with ShowRegion).</summary>
        public static string RegionAt(P2 p)
        {
            // (the storm at the world's end, before anything else: nothing else is there)
            if (Storm(p.X, p.Z) > 0.3f) return p.Z - CoastZ(p.X) > 40f ? StormSeaName : StormName;
            foreach (var t in Towns)
                if (t.Station != null && (p - t.Station.Center).Length < 35f) return t.Name + " Station";
            if ((p - Hearthwick.Center).Length < 95f) return "Hearthwick Village";
            foreach (var t in Towns) if (!t.Authored && (p - t.Center).Length < t.Radius) return t.Name;
            if ((p - RanchCenter).Length < 80f) return "Clover Ranch";
            if ((p - LakeCenter).Length < LakeRadius + 50f) return "Mirror Lake";
            var lot = NearestLot(p, out float ld);
            if (lot != null && lot.Region != "Hearthwick" && ld < 24f) return lot.Region;
            float dc = CoastDist(p.X, p.Z);
            if (Palace != null && Palace.Near(p.X, p.Z)) return NereidPalace.Name;
            if (dc < -40f) return Loc.N("The Sea");
            if (RiverDist(p, out var river, out _) < 25f) return river.Name;
            if (dc < 90f) return CoastName;
            if (Hold != null && (p - Hold.At).Length < 70f) return DwarfHold.Name;
            if (Sledding.Model.SledRun.Blocks(p, 1f)) return Sledding.Model.SledRun.Name;
            if (Mountains(p.X, p.Z) > 0.5f)
            {
                if (Soaring.Model.SoarSpot.Known is { } leap && leap.Near(p, 0.3f)) return Soaring.Model.SoarSpot.Name;
                foreach (var pk in Peaks) if ((p - pk.At).Length < 30f) return pk.Name;
                return MountainsName;
            }
            if (Archery.Model.ArcherySpot.Known is { } range && range.Near(p, 3f)) return Archery.Model.ArcherySpot.Name;
            if (RimOut(p.X, p.Z) > 800f) return Loc.N("The Highlands");
            if (Snowy(p)) return SnowName;
            return Loc.N("Countryside");
        }
    }
}
