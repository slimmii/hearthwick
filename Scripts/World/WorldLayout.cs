// The hand-designed world map: where the village, the roads, the river, the lake, the ranch and the building lots are.
// Engine-free data (System.Numerics-free: plain floats) so tests can read it. World units are metres; x grows east,
// z grows south (Godot's -Z is north). Lots are rotated in quarter turns so their front edge faces a road.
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
    }

    public sealed class Road
    {
        public string Name;
        public List<P2> Points = new();
        public float Width = 4f;
        public bool Cobbled;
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

    /// <summary>A countryside set piece (windmill, pasture, camp...): a clearing where nothing else grows.</summary>
    public sealed class SceneSite
    {
        public string Id;
        public P2 Center;
        public float Radius;
    }

    public static class WorldLayout
    {
        public const float HalfSize = 512f;          // the world spans [-512, 512] on both axes
        public const float Cell = 2f;                // terrain sample spacing
        public const int Samples = 513;              // (2 * HalfSize / Cell) + 1
        public const float WaterLevel = 0f;          // lake / sea level
        public const float Tile = 1.5f;              // building grid tile, metres

        public static readonly P2 Plaza = new(0, 0);
        public const float PlazaRadius = 12f;
        public static readonly P2 Spawn = new(2.5f, 4.5f);

        public static readonly P2 LakeCenter = new(215, 265);
        public const float LakeRadius = 88f;

        public static readonly P2 RanchCenter = new(-190, 78);
        public const float RanchRadius = 34f;

        public static readonly List<P2> River = new()
        {
            new(-262, -392), new(-176, -282), new(-122, -190), new(-100, -96), new(-96, -24),
            new(-108, 48), new(-86, 128), new(-30, 176), new(52, 214), new(150, 250), new(215, 265),
        };
        /// <summary>The river springs from a pond in the hills (its first point).</summary>
        public static P2 SpringPond => River[0];
        public const float SpringPondRadius = 15f;
        public const float RiverHalfWidth = 5f;
        public const float RiverDepth = 1.1f;

        public static readonly List<Road> Roads = new()
        {
            new Road { Name = "King's Road", Width = 5f, Points = { new(-330, 10), new(-240, 4), new(-150, 0), new(-60, 0), new(0, 0), new(70, -1), new(160, 2), new(250, -6), new(340, -2) } },
            new Road { Name = "Mill Lane", Width = 4f, Points = { new(0, 0), new(0, -60), new(-2, -120), new(-20, -150), new(-48, -170) } },
            new Road { Name = "Meadow Lane", Width = 4f, Points = { new(0, 0), new(0, 60), new(4, 130) } },
            new Road { Name = "Lakeside Path", Width = 3.2f, Points = { new(150, 2), new(156, 60), new(152, 128) } },
            new Road { Name = "Ranch Track", Width = 3.2f, Points = { new(-190, 1), new(-190, 12) } },
        };

        public static readonly List<LotSite> Lots = new()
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
        };

        /// <summary>Direction (unit, world) the lot's front edge faces for a number of quarter turns.</summary>
        public static P2 FrontDir(int turns) => (turns & 3) switch { 0 => new(0, -1), 1 => new(-1, 0), 2 => new(0, 1), _ => new(1, 0) };

        /// <summary>Lot footprint size in metres along world x and z (turns swap them).</summary>
        public static (float X, float Z) LotExtent(LotSite s) => (s.Turns & 1) == 0 ? (s.Width * Tile, s.Depth * Tile) : (s.Depth * Tile, s.Width * Tile);

        public static LotSite FindLot(string id) => Lots.Find(l => l.Id == id);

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
        // ---- farm fields and countryside set pieces (dressing: Scripts/World/Countryside.cs)

        public static readonly List<FieldSite> Fields = new()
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
        };

        public static readonly List<SceneSite> Sites = new()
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
        };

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

        /// <summary>The field at p (grown by margin), or null.</summary>
        public static FieldSite FieldAt(P2 p, float margin)
        {
            foreach (var f in Fields) if (InField(p, f, margin)) return f;
            return null;
        }

        /// <summary>The set piece whose clearing (grown by margin) holds p, or null.</summary>
        public static SceneSite SiteAt(P2 p, float margin)
        {
            foreach (var s in Sites) if ((p - s.Center).Length < s.Radius + margin) return s;
            return null;
        }
    }
}
