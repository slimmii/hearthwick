// What is built on a lot, engine-free (tests compile it without Godot): a grid of tiles per floor (level) holding room
// ids, the rooms' styles, doors and windows on the edges between tiles, and props (furniture, decorations) on tiles.
// Walls are not stored: there is a wall wherever the room id changes across a tile edge (like drawing rooms in a map
// editor: draw a rectangle, get walls, a floor, a door, windows and a roof).
//
// Lot-local coordinates: tiles (x, z), x in [0, W), z in [0, D). The front edge of the lot (facing the road) is z = 0.
// Edges: Horizontal edge (x, z) lies on the grid line z between tiles (x, z-1) and (x, z); Vertical edge (x, z) lies on
// the grid line x between tiles (x-1, z) and (x, z). Props: their footprint's min tile (x, z), and a rotation in quarter
// turns (0: the prop's front faces the lot front, -z).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Building.Model
{
    public readonly record struct Edge(int Level, int X, int Z, bool Vertical)
    {
        /// <summary>The two tiles the edge separates (A: lower coordinate side).</summary>
        public (int X, int Z) A => Vertical ? (X - 1, Z) : (X, Z - 1);
        public (int X, int Z) B => (X, Z);
        public override string ToString() => $"{(Vertical ? "V" : "H")}{Level}:{X},{Z}";
        public static Edge Parse(string s)
        {
            bool v = s[0] == 'V';
            var parts = s[1..].Split(':', ',');
            return new Edge(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]), v);
        }
    }

    public readonly record struct Rect(int X, int Z, int W, int D)
    {
        public bool Contains(int x, int z) => x >= X && x < X + W && z >= Z && z < Z + D;
        public int Area => W * D;
        public static Rect FromCorners(int x0, int z0, int x1, int z1) =>
            new(Math.Min(x0, x1), Math.Min(z0, z1), Math.Abs(x1 - x0) + 1, Math.Abs(z1 - z0) + 1);
    }

    public sealed class Room
    {
        public int Id;
        public string Type = "living";
        public string WallStyle = "timber";
        public int WallColor;          // Palette.WallPaint index (exterior)
        public int InteriorColor = 1;  // Palette.WallPaint index
        public string InteriorStyle = Styles.PlainInside;   // the inside walls' finish (Styles.Interiors)
        public string FloorStyle = "boards";
        public int FloorColor = 10;    // Palette.WallPaint index (tint of the floor pattern)
    }

    public sealed class Opening
    {
        public string Kind = "door";   // door | window
        public string Style = "wood";  // door / window style id
        public int Color = -1;         // shutter / door paint (Palette.Fabric), -1 = natural wood
    }

    public sealed class Prop
    {
        public long Uid;
        public string Id;
        public int Level, X, Z, Rot;
        public int Color = -1;         // variant colour (Palette.Fabric), -1 = the prop's own
        public string Buyer;           // whoever paid for it (Bag.Key), where it costs something (PropInfo.Cost); else null
    }

    public sealed partial class LotModel
    {
        public const int MaxLevels = 3;
        public readonly int W, D;
        readonly int[][] grid;          // per level: W * D room ids, 0 = none
        public readonly Dictionary<int, Room> Rooms = new();
        public readonly Dictionary<Edge, Opening> Openings = new();
        public readonly List<Prop> Props = new();
        /// <summary>Under water: new rooms and ready-made buildings come in the sea's materials (SeaStyle). Set by whoever keeps
        /// the lot (LotNode: it follows from where the lot lies), so it is in no save.</summary>
        public bool Sea;
        /// <summary>Carved out of the rock of the dwarves' halls (RockStyle: openings on the street alone, two floors, no garden). Set
        /// like Sea, and as little saved.</summary>
        public bool Rock;
        /// <summary>The furniture whose fire or lamp is out (Prop.Uid; Household/HouseholdFeature.cs keeps count). Set like Sea, and as little
        /// saved; never changed in place, as meshes are made of it on other threads.</summary>
        public IReadOnlySet<long> Out = NoneOut;
        public static readonly IReadOnlySet<long> NoneOut = new HashSet<long>();
        /// <summary>At sea: how deep the water over the ground is (a rolled building stays under it; one may build higher).</summary>
        public float WaterOver = 100f;
        public string RoofShape = "gable";      // gable | hip | flat
        public string RoofMaterial = "rooftiles";
        public int RoofColor;                   // Palette.RoofPaint index
        int nextRoom = 1;
        long nextProp = 1;

        public LotModel(int w, int d)
        {
            W = w; D = d;
            grid = new int[MaxLevels][];
            for (int l = 0; l < MaxLevels; l++) grid[l] = new int[w * d];
        }

        // ---- tiles

        public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < W && z < D;
        public int RoomAt(int level, int x, int z) => level < 0 || level >= MaxLevels || !InBounds(x, z) ? 0 : grid[level][z * W + x];
        void Set(int level, int x, int z, int id) => grid[level][z * W + x] = id;

        public IEnumerable<(int X, int Z)> TilesOf(int roomId, int level)
        {
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                    if (grid[level][z * W + x] == roomId) yield return (x, z);
        }

        public int LevelOf(int roomId)
        {
            for (int l = 0; l < MaxLevels; l++)
                if (Array.IndexOf(grid[l], roomId) >= 0) return l;
            return -1;
        }

        public int TileCount(int roomId) { int n = 0; foreach (var g in grid) foreach (int v in g) if (v == roomId) n++; return n; }

        public bool HasAnyRoom(int level) => level >= 0 && level < MaxLevels && grid[level].Any(v => v != 0);
        public int TopLevel { get { for (int l = MaxLevels - 1; l >= 0; l--) if (HasAnyRoom(l)) return l; return -1; } }
        public bool IsEmpty => Rooms.Count == 0 && Props.Count == 0 && Fences.Count == 0;

        public Rect? Bounds(int roomId)
        {
            int l = LevelOf(roomId);
            if (l < 0) return null;
            int x0 = int.MaxValue, z0 = int.MaxValue, x1 = -1, z1 = -1;
            foreach (var (x, z) in TilesOf(roomId, l)) { x0 = Math.Min(x0, x); z0 = Math.Min(z0, z); x1 = Math.Max(x1, x); z1 = Math.Max(z1, z); }
            return new Rect(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
        }

        // ---- walls

        public bool IsWall(Edge e)
        {
            var (ax, az) = e.A; var (bx, bz) = e.B;
            int a = RoomAt(e.Level, ax, az), b = RoomAt(e.Level, bx, bz);
            return a != b;
        }

        public bool IsExterior(Edge e)
        {
            var (ax, az) = e.A; var (bx, bz) = e.B;
            int a = RoomAt(e.Level, ax, az), b = RoomAt(e.Level, bx, bz);
            return a != b && (a == 0 || b == 0);
        }

        public (int A, int B) Sides(Edge e)
        {
            var (ax, az) = e.A; var (bx, bz) = e.B;
            return (RoomAt(e.Level, ax, az), RoomAt(e.Level, bx, bz));
        }

        /// <summary>Every wall edge of a level.</summary>
        public IEnumerable<Edge> Walls(int level)
        {
            for (int z = 0; z <= D; z++)
                for (int x = 0; x < W; x++)
                {
                    var e = new Edge(level, x, z, false);
                    if (IsWall(e)) yield return e;
                }
            for (int z = 0; z < D; z++)
                for (int x = 0; x <= W; x++)
                {
                    var e = new Edge(level, x, z, true);
                    if (IsWall(e)) yield return e;
                }
        }

        public IEnumerable<Edge> WallsOfRoom(int roomId)
        {
            int l = LevelOf(roomId);
            if (l < 0) yield break;
            foreach (var e in Walls(l))
            {
                var (a, b) = Sides(e);
                if (a == roomId || b == roomId) yield return e;
            }
        }

        // ---- rooms

        /// <summary>Paints a rectangle of tiles with a new room (taking tiles from rooms there). On upper floors only tiles
        /// above a room are used. Returns the new room's id, or 0 when no tile could be used.</summary>
        public int AddRoom(int level, Rect r, string type, bool autoOpenings = true)
        {
            if (level < 0 || level >= (Rock ? RockStyle.Floors : MaxLevels)) return 0;
            var rt = RoomTypes.GetOrDefault(type);
            int id = nextRoom++;
            int count = 0;
            for (int z = r.Z; z < r.Z + r.D; z++)
                for (int x = r.X; x < r.X + r.W; x++)
                {
                    if (!InBounds(x, z)) continue;
                    if (level > 0 && RoomAt(level - 1, x, z) == 0) continue;
                    Set(level, x, z, id);
                    count++;
                }
            if (count == 0) return 0;
            Rooms[id] = new Room
            {
                Id = id, Type = rt.Id, WallStyle = rt.WallStyle, WallColor = rt.WallColor, InteriorColor = rt.InteriorColor,
                InteriorStyle = rt.InteriorStyle, FloorStyle = rt.FloorStyle, FloorColor = rt.FloorColor,
            };
            // an upper room inherits the outside look of the building below it
            if (level > 0)
            {
                var below = Rooms.Values.FirstOrDefault(rm => rm.Id == RoomAt(level - 1, r.X + r.W / 2, r.Z + r.D / 2));
                if (below != null) { Rooms[id].WallStyle = below.WallStyle == "stone" ? "timber" : below.WallStyle; Rooms[id].WallColor = below.WallColor; }
            }
            if (Sea) SeaStyle.NewRoom(this, Rooms[id]);
            if (Rock) RockStyle.NewRoom(this, Rooms[id]);
            Cleanup();
            RoundLikeBelow(id, level);
            if (autoOpenings) AutoOpenings(id);
            return id;
        }

        /// <summary>Removes the tiles of a rectangle (and everything that stood on them).</summary>
        public void EraseTiles(int level, Rect r)
        {
            for (int l = level; l < MaxLevels; l++)
                for (int z = r.Z; z < r.Z + r.D; z++)
                    for (int x = r.X; x < r.X + r.W; x++)
                        if (InBounds(x, z)) Set(l, x, z, 0);
            // what stands there goes too, garden furniture on the open ground included
            Props.RemoveAll(p => p.Level >= level && FootprintTiles(p).Any(t => r.Contains(t.X, t.Z)));
            if (level == 0) EraseFences(r);
            Cleanup();
        }

        public void DeleteRoom(int roomId)
        {
            int l = LevelOf(roomId);
            if (l < 0) { Rooms.Remove(roomId); return; }
            foreach (var (x, z) in TilesOf(roomId, l).ToList())
                for (int k = l; k < MaxLevels; k++) Set(k, x, z, 0);
            Cleanup();
        }

        /// <summary>After any tile change: unsupported upper tiles go, empty rooms go, openings off walls go, props on
        /// vanished floors go.</summary>
        public void Cleanup()
        {
            for (int l = 1; l < MaxLevels; l++)
                for (int z = 0; z < D; z++)
                    for (int x = 0; x < W; x++)
                        if (RoomAt(l, x, z) != 0 && RoomAt(l - 1, x, z) == 0) Set(l, x, z, 0);
            var used = new HashSet<int>();
            foreach (var g in grid) foreach (int v in g) if (v != 0) used.Add(v);
            foreach (var id in Rooms.Keys.ToList()) if (!used.Contains(id)) Rooms.Remove(id);
            CleanupRounds();
            foreach (var e in Openings.Keys.ToList())
            {
                if (!IsWall(e)) Openings.Remove(e);
                else if (Openings[e].Kind == "window" && !IsExterior(e)) Openings.Remove(e);
                else if (Rock && IsExterior(e) && !RockStyle.Opens(e, Openings[e].Kind)) Openings.Remove(e);
            }
            Props.RemoveAll(p => !PropFits(p, ignoreOverlap: true));
            CleanupFences();
        }

        public bool SetRoomType(int roomId, string type, bool restyle = false)
        {
            if (!Rooms.TryGetValue(roomId, out var r)) return false;
            var rt = RoomTypes.GetOrDefault(type);
            r.Type = rt.Id;
            if (restyle) { r.FloorStyle = rt.FloorStyle; r.FloorColor = rt.FloorColor; r.InteriorColor = rt.InteriorColor; r.InteriorStyle = rt.InteriorStyle; }
            return true;
        }

        // ---- openings

        public bool CanOpen(Edge e, string kind)
        {
            if (!IsWall(e) || ArcCovers(e)) return false;
            if (kind == "window" && !IsExterior(e)) return false;
            if (Rock && IsExterior(e) && !RockStyle.Opens(e, kind)) return false;
            // no openings where a wall meets the lot's edge sideways (not needed) - any wall edge works
            return true;
        }

        public bool SetOpening(Edge e, string kind, string style = null, int color = -1)
        {
            if (!CanOpen(e, kind)) return false;
            Openings[e] = new Opening { Kind = kind, Style = style ?? (kind == "door" ? "wood" : "shutters"), Color = color };
            return true;
        }

        public bool RemoveOpening(Edge e) => Openings.Remove(e);

        /// <summary>A front door (on the ground floor, on the outside wall closest to the lot front) when the room has
        /// none, doors to adjacent rooms it is not connected to yet, and windows along its outside walls.</summary>
        public void AutoOpenings(int roomId)
        {
            int level = LevelOf(roomId);
            if (level < 0) return;
            // (a tower: its round wall first, then whatever straight walls it has)
            var round = RoundOf(roomId);
            if (round is Round rnd) AutoArcOpenings(rnd);
            var walls = WallsOfRoom(roomId).Where(e => !ArcCovers(e)).ToList();
            var ext = walls.Where(IsExterior).Where(e => !Rock || RockStyle.Front(e)).ToList();
            bool HasDoorOut() => ext.Any(e => Openings.TryGetValue(e, out var o) && o.Kind == "door")
                || (round is Round rr && ArcOpenings.Any(o => o.Value.Kind == "door" && o.Key.Level == rr.Level && o.Key.Cx == rr.Cx && o.Key.Cz == rr.Cz));
            if (level == 0 && !HasDoorOut() && ext.Count > 0 && !BuildingHasDoorOut(roomId))
            {
                // prefer walls facing the front (the room is on side B of a horizontal edge with nothing at z-1)
                var b = Bounds(roomId).Value;
                float cx = b.X + b.W * 0.5f;
                var best = ext.OrderBy(e => FrontScore(e, roomId) * 100 + Math.Abs(e.X + 0.5f - cx) + (IsCornerEdge(e, roomId) ? 50 : 0)).First();
                SetOpening(best, "door");
            }
            // connect to neighbours
            var neighbours = walls.Where(e => !IsExterior(e)).GroupBy(e => { var (a, bb) = Sides(e); return a == roomId ? bb : a; });
            foreach (var g in neighbours)
            {
                if (g.Any(e => Openings.TryGetValue(e, out var o) && o.Kind == "door")) continue;
                var list = g.ToList();
                var pick = list.OrderBy(e => IsCornerEdge(e, roomId) ? 1 : 0).ThenBy(e => Math.Abs(list.IndexOf(e) - list.Count / 2)).First();
                SetOpening(pick, "door");
            }
            // windows: every third edge of a straight outside run, away from corners and doors
            int n = 0;
            foreach (var e in ext.OrderBy(e => e.Vertical).ThenBy(e => e.Vertical ? e.X : e.Z).ThenBy(e => e.Vertical ? e.Z : e.X))
            {
                n++;
                if (Openings.ContainsKey(e) || IsCornerEdge(e, roomId)) continue;
                if (HasOpeningNear(e)) continue;
                if (n % 2 == 0) SetOpening(e, "window");
            }
        }

        bool BuildingHasDoorOut(int roomId)
        {
            // any connected ground-floor room already has an outside door
            var seen = new HashSet<int> { roomId };
            var queue = new Queue<int>();
            queue.Enqueue(roomId);
            while (queue.Count > 0)
            {
                int r = queue.Dequeue();
                if (r != roomId && RoundOf(r) is Round rd && ArcOpenings.Any(o => o.Value.Kind == "door" && o.Key.Level == rd.Level && o.Key.Cx == rd.Cx && o.Key.Cz == rd.Cz)) return true;
                foreach (var e in WallsOfRoom(r))
                {
                    var (a, b) = Sides(e);
                    int other = a == r ? b : a;
                    if (other == 0) { if (r != roomId && Openings.TryGetValue(e, out var o) && o.Kind == "door") return true; continue; }
                    if (seen.Add(other)) queue.Enqueue(other);
                }
            }
            return false;
        }

        int FrontScore(Edge e, int roomId)
        {
            // 0: faces the front (-z), 1: sides, 2: back
            if (!e.Vertical) { var (a, _) = Sides(e); return a == 0 ? 0 : 2; }
            return 1;
        }

        bool HasOpeningNear(Edge e)
        {
            foreach (int d in new[] { -1, 1 })
            {
                var n = e.Vertical ? e with { Z = e.Z + d } : e with { X = e.X + d };
                if (Openings.ContainsKey(n)) return true;
            }
            return false;
        }

        /// <summary>Is the edge at the end of a wall run (a corner) for this room?</summary>
        public bool IsCornerEdge(Edge e, int roomId)
        {
            foreach (int d in new[] { -1, 1 })
            {
                var n = e.Vertical ? e with { Z = e.Z + d } : e with { X = e.X + d };
                if (!IsWall(n)) return true;
                var (a, b) = Sides(n);
                if (a != roomId && b != roomId) return true;
            }
            return false;
        }

        // ---- props

        public static (int W, int D) Footprint(PropInfo info, int rot) => (rot & 1) == 0 ? (info.W, info.D) : (info.D, info.W);

        public IEnumerable<(int X, int Z)> FootprintTiles(Prop p)
        {
            var info = PropInfos.Get(p.Id);
            if (info == null) yield break;
            var (w, d) = Footprint(info, p.Rot);
            for (int z = p.Z; z < p.Z + d; z++)
                for (int x = p.X; x < p.X + w; x++)
                    yield return (x, z);
        }

        /// <summary>Can this prop stand here? (In bounds, indoor props on a room's floor, outdoor ones outside on the
        /// ground floor, not overlapping another solid prop.)</summary>
        public bool PropFits(Prop p, bool ignoreOverlap = false, long ignoreUid = -1)
        {
            var info = PropInfos.Get(p.Id);
            if (info == null) return false;
            if (p.Level < 0 || p.Level >= MaxLevels) return false;
            int room = -1;
            foreach (var (x, z) in FootprintTiles(p))
            {
                if (!InBounds(x, z)) return false;
                int r = RoomAt(p.Level, x, z);
                if (r == 0 && (p.Level > 0 || Rock || info.Place == PropPlace.Indoor || info.Place == PropPlace.Wall)) return false;
                if (r != 0 && info.Place == PropPlace.Outdoor) return false;
                if (room == -1) room = r; else if (room != r && info.Place != PropPlace.Outdoor) return false;
            }
            if (room > 0 && RoundOf(room) is Round rd && !InsideRound(rd, p, info)) return false;
            // (under an igloo's dome nothing pokes through the snow)
            if (room > 0 && IglooOf(room) is Round dome && !UnderDome(dome, p, info)) return false;
            if (ignoreOverlap) return true;
            // nothing goes in the opening of stairs coming up from below, and stairs (or a ladder) need theirs upstairs
            // clear: no wall of the floor above through it, nothing standing there (LotModel.Stairwell.cs)
            if (p.Level > 0 && StairHoles(p.Level) is var holes && FootprintTiles(p).Any(holes.Contains)) return false;
            if (info.Stairs && StairwellOf(p).Refused) return false;
            if (info.Flat) return true;
            var mine = FootprintTiles(p).ToHashSet();
            foreach (var o in Props)
            {
                if (o.Uid == p.Uid || o.Uid == ignoreUid || o.Level != p.Level) continue;
                var oi = PropInfos.Get(o.Id);
                if (oi == null || oi.Flat) continue;
                foreach (var t in FootprintTiles(o)) if (mine.Contains(t)) return false;
            }
            return true;
        }

        public Prop AddProp(string id, int level, int x, int z, int rot, int color = -1, bool check = true)
        {
            var p = new Prop { Uid = nextProp++, Id = id, Level = level, X = x, Z = z, Rot = ((rot % 4) + 4) % 4, Color = color };
            if (check && !PropFits(p)) return null;
            Props.Add(p);
            return p;
        }

        public bool RemoveProp(long uid) => Props.RemoveAll(p => p.Uid == uid) > 0;

        public Prop PropAt(int level, int x, int z, bool includeFlat = true)
        {
            Prop flat = null;
            foreach (var p in Props)
            {
                if (p.Level != level) continue;
                foreach (var t in FootprintTiles(p))
                    if (t.X == x && t.Z == z)
                    {
                        if (PropInfos.Get(p.Id)?.Flat == true) flat ??= p;
                        else return p;
                    }
            }
            return includeFlat ? flat : null;
        }

        /// <summary>Tiles of level+1 left open for stairs coming up from level (the upper part of each staircase).</summary>
        public HashSet<(int X, int Z)> StairHoles(int upperLevel)
        {
            var set = new HashSet<(int, int)>();
            foreach (var p in Props)
                if (p.Level == upperLevel - 1)
                    foreach (var t in OpeningOf(p)) set.Add(t);
            return set;
        }

        /// <summary>Where one steps off the top of a ladder: a tile next to its hatch on the floor above, in the hatch's own
        /// room, with floor and nothing solid on it (behind the ladder first, then beside it, then in front). Null when the
        /// ladder leads nowhere: no room above, or nowhere to stand.</summary>
        public (int X, int Z)? LadderExit(Prop p)
        {
            if (PropInfos.Get(p.Id)?.Ladder != true || p.Level + 1 >= MaxLevels) return null;
            int up = p.Level + 1, room = RoomAt(up, p.X, p.Z);
            if (room == 0) return null;
            var holes = StairHoles(up);
            var (fx, fz) = PropFront(p);
            foreach (var (dx, dz) in new[] { (-fx, -fz), (-fz, fx), (fz, -fx), (fx, fz) })
            {
                var t = (X: p.X + dx, Z: p.Z + dz);
                if (!InBounds(t.X, t.Z) || RoomAt(up, t.X, t.Z) != room || holes.Contains(t)) continue;
                if (PropAt(up, t.X, t.Z, includeFlat: false) is Prop o && PropInfos.Get(o.Id)?.Solid == true) continue;
                return t;
            }
            return null;
        }

        /// <summary>The direction a prop's front faces in lot tiles (rot 0: -z).</summary>
        public static (int dx, int dz) PropFront(Prop p) => (p.Rot & 3) switch { 0 => (0, -1), 1 => (-1, 0), 2 => (0, 1), _ => (1, 0) };

        // ---- whole lot

        /// <summary>Takes away everything built (the people who live here stay: Residents).</summary>
        public void Clear()
        {
            foreach (var g in grid) Array.Clear(g);
            Rooms.Clear(); Openings.Clear(); Props.Clear(); Fences.Clear(); Rounds.Clear(); ArcOpenings.Clear();
        }

        public JsonObject ToJson()
        {
            var levels = new JsonArray();
            for (int l = 0; l < MaxLevels; l++)
            {
                if (!HasAnyRoom(l)) { levels.Add(""); continue; }
                levels.Add(string.Join(",", grid[l]));
            }
            var rooms = new JsonArray();
            foreach (var r in Rooms.Values.OrderBy(r => r.Id))
            {
                var jr = new JsonObject
                {
                    ["id"] = r.Id, ["type"] = r.Type, ["wall"] = r.WallStyle, ["wall_color"] = r.WallColor, ["interior_color"] = r.InteriorColor,
                    ["floor"] = r.FloorStyle, ["floor_color"] = r.FloorColor,
                };
                // (only when it is not the plain plaster every room had before there were finishes: a lot without one is
                // written as it always was, and an older game reading it misses nothing but the finish)
                if (r.InteriorStyle != Styles.PlainInside) jr["interior"] = r.InteriorStyle;
                rooms.Add(jr);
            }
            var ops = new JsonArray();
            foreach (var (e, o) in Openings.OrderBy(k => k.Key.ToString()))
                ops.Add(new JsonObject { ["edge"] = e.ToString(), ["kind"] = o.Kind, ["style"] = o.Style, ["color"] = o.Color });
            var props = new JsonArray();
            foreach (var p in Props)
            {
                var pn = new JsonObject { ["uid"] = p.Uid, ["id"] = p.Id, ["level"] = p.Level, ["x"] = p.X, ["z"] = p.Z, ["rot"] = p.Rot, ["color"] = p.Color };
                if (p.Buyer != null) pn["buyer"] = p.Buyer;
                props.Add(pn);
            }
            var fences = new JsonArray();
            foreach (var (e, f) in Fences.OrderBy(k => k.Key.ToString()))
                fences.Add(new JsonObject { ["edge"] = e.ToString(), ["gate"] = f.Gate, ["open"] = f.Open, ["color"] = f.Color, ["style"] = f.Style });
            var rounds = new JsonArray();
            foreach (var r in Rounds.OrderBy(r => r.Level).ThenBy(r => r.Cz).ThenBy(r => r.Cx))
                {
                var jr = new JsonObject { ["level"] = r.Level, ["x"] = r.Cx, ["z"] = r.Cz, ["r"] = r.R };
                if (r.Q != 15) jr["q"] = r.Q;   // (which quarters are still round, when not all)
                rounds.Add(jr);
            }
            var arcOps = new JsonArray();
            foreach (var (sl, o) in ArcOpenings.OrderBy(k => k.Key.Level).ThenBy(k => k.Key.Cz).ThenBy(k => k.Key.Cx).ThenBy(k => k.Key.Slot))
                arcOps.Add(new JsonObject { ["slot"] = sl.ToString(), ["kind"] = o.Kind, ["style"] = o.Style, ["color"] = o.Color });
            return new JsonObject
            {
                ["w"] = W, ["d"] = D, ["levels"] = levels, ["rooms"] = rooms, ["openings"] = ops, ["props"] = props, ["fences"] = fences,
                ["rounds"] = rounds, ["arc_openings"] = arcOps,
                ["roof_shape"] = RoofShape, ["roof_material"] = RoofMaterial, ["roof_color"] = RoofColor,
                ["next_room"] = nextRoom, ["next_prop"] = nextProp,
                ["residents"] = ResidentsJson(), ["next_resident"] = nextResident,
            };
        }

        public static LotModel FromJson(JsonObject o)
        {
            int w = (int)o["w"], d = (int)o["d"];
            var m = new LotModel(w, d);
            if (o["levels"] is JsonArray levels)
                for (int l = 0; l < Math.Min(levels.Count, MaxLevels); l++)
                {
                    var s = (string)levels[l];
                    if (string.IsNullOrEmpty(s)) continue;
                    var parts = s.Split(',');
                    for (int i = 0; i < Math.Min(parts.Length, w * d); i++) m.grid[l][i] = int.Parse(parts[i]);
                }
            if (o["rooms"] is JsonArray rooms)
                foreach (var rn in rooms)
                {
                    var r = new Room
                    {
                        Id = (int)rn["id"], Type = (string)rn["type"] ?? "living", WallStyle = (string)rn["wall"] ?? "timber",
                        WallColor = (int?)rn["wall_color"] ?? 0, InteriorColor = (int?)rn["interior_color"] ?? 1,
                        InteriorStyle = (string)rn["interior"] ?? Styles.PlainInside,
                        FloorStyle = (string)rn["floor"] ?? "boards", FloorColor = (int?)rn["floor_color"] ?? 10,
                    };
                    m.Rooms[r.Id] = r;
                }
            if (o["openings"] is JsonArray ops)
                foreach (var on in ops)
                    m.Openings[Edge.Parse((string)on["edge"])] = new Opening { Kind = (string)on["kind"] ?? "door", Style = (string)on["style"] ?? "wood", Color = (int?)on["color"] ?? -1 };
            if (o["props"] is JsonArray props)
                foreach (var pn in props)
                {
                    // the garden fence and the hedge used to be props in the middle of a tile: now they are pieces on the tile's front edge
                    if ((string)pn["id"] is "fence" or "hedge")
                    {
                        int fx = (int)pn["x"], fz = (int)pn["z"];
                        var fe = (((int?)pn["rot"] ?? 0) & 3) switch { 0 => new Edge(0, fx, fz, false), 1 => new Edge(0, fx, fz, true), 2 => new Edge(0, fx, fz + 1, false), _ => new Edge(0, fx + 1, fz, true) };
                        if (((int?)pn["level"] ?? 0) == 0) m.SetFence(fe, false, (int?)pn["color"] ?? -1, (string)pn["id"]);
                        continue;
                    }
                    m.Props.Add(new Prop
                    {
                        Uid = (long?)pn["uid"] ?? 0, Id = (string)pn["id"], Level = (int?)pn["level"] ?? 0, X = (int)pn["x"], Z = (int)pn["z"],
                        Rot = (int?)pn["rot"] ?? 0, Color = (int?)pn["color"] ?? -1, Buyer = (string)pn["buyer"],
                    });
                }
            if (o["fences"] is JsonArray fences)
                foreach (var fn in fences)
                    m.Fences[Edge.Parse((string)fn["edge"])] = new Fence { Gate = (bool?)fn["gate"] ?? false, Open = (bool?)fn["open"] ?? false, Color = (int?)fn["color"] ?? -1, Style = (string)fn["style"] ?? "fence" };
            if (o["rounds"] is JsonArray rounds)
                foreach (var rn in rounds) m.Rounds.Add(new Round((int?)rn["level"] ?? 0, (int)rn["x"], (int)rn["z"], (int)rn["r"], (int?)rn["q"] ?? 15));
            if (o["arc_openings"] is JsonArray arcOps)
                foreach (var an in arcOps)
                    m.ArcOpenings[ArcSlot.Parse((string)an["slot"])] = new Opening { Kind = (string)an["kind"] ?? "door", Style = (string)an["style"] ?? "wood", Color = (int?)an["color"] ?? -1 };
            m.RoofShape = (string)o["roof_shape"] ?? "gable";
            m.RoofMaterial = (string)o["roof_material"] ?? "rooftiles";
            m.RoofColor = (int?)o["roof_color"] ?? 0;
            m.nextRoom = Math.Max((int?)o["next_room"] ?? 1, (m.Rooms.Count > 0 ? m.Rooms.Keys.Max() : 0) + 1);
            m.nextProp = Math.Max((long?)o["next_prop"] ?? 1, (m.Props.Count > 0 ? m.Props.Max(p => p.Uid) : 0) + 1);
            foreach (var p in m.Props.Where(p => p.Uid == 0)) p.Uid = m.nextProp++;
            m.ResidentsFromJson(o);
            return m;
        }

        public LotModel Clone()
        {
            var m = FromJson(ToJson());
            (m.Sea, m.WaterOver, m.Rock, m.Out) = (Sea, WaterOver, Rock, Out);   // (what the lot says of it, in no save)
            return m;
        }

        /// <summary>Roof regions: tiles of a level with a room and nothing above, split into rectangles (greedy, largest
        /// rows first) so each gets its own roof; adjacent rectangles of one building cross like real roofs.</summary>
        public List<Rect> RoofRects(int level)
        {
            var open = new bool[W * D];
            var round = RoofRounds(level);   // (towers with nothing on them get a round roof instead)
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                    open[z * W + x] = RoomAt(level, x, z) != 0 && RoomAt(level + 1, x, z) == 0 && !round.Any(r => RoundRoofCovers(r, x, z));
            var rects = new List<Rect>();
            while (true)
            {
                // the largest rectangle of open tiles (small lots: brute force is fine)
                Rect best = default; int bestArea = 0;
                for (int z = 0; z < D; z++)
                    for (int x = 0; x < W; x++)
                    {
                        if (!open[z * W + x]) continue;
                        int maxW = W - x;
                        for (int zz = z; zz < D; zz++)
                        {
                            int w = 0;
                            while (w < maxW && open[zz * W + x + w]) w++;
                            if (w == 0) break;
                            maxW = w;
                            int area = w * (zz - z + 1);
                            // prefer squarer rectangles slightly (nicer roofs)
                            if (area > bestArea) { bestArea = area; best = new Rect(x, z, w, zz - z + 1); }
                        }
                    }
                if (bestArea == 0) break;
                rects.Add(best);
                for (int z = best.Z; z < best.Z + best.D; z++)
                    for (int x = best.X; x < best.X + best.W; x++) open[z * W + x] = false;
            }
            return rects;
        }
    }
}
