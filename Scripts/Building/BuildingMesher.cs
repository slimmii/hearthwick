// Turns a LotModel into meshes (per level: walls, a cut-away version of the walls for build mode, floors, props, roofs),
// collision boxes, door leaves (animated by the lot node) and lights. Lot-local metres: tile (x, z) covers
// [x*T, (x+1)*T] x [z*T, (z+1)*T], y = 0 is the lot's ground.
//
// Walls: one box per wall piece on each wall edge (cut around doors and windows), coloured / patterned with the
// outside look of the room behind it; a thin "skin" in the interior colour on every room side; timber framing beams on
// the outside of timbered styles. Horizontal walls are lengthened by half a wall where a vertical wall meets them, and
// vertical walls shortened, so corners close without overlapping faces.
// Roofs: the level's roof rectangles (LotModel.RoofRects) each get a gable / hipped / flat roof with an overhang.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed class LevelMeshes
    {
        public ArrayMesh Walls, WallsCut, Floor, Props, Roof;
    }

    public sealed class DoorLeaf
    {
        public Transform3D Hinge;      // lot-local; the leaf extends along +X from the hinge, opening = rotate around Y
        public ArrayMesh Mesh;
        public float OpenSign;         // +1 / -1: which way it swings (into the room)
        public Vector3 Center;         // the doorway's centre (lot-local), for proximity
        public int Level;
    }

    public sealed class BoxShapeSpec
    {
        public Vector3 Center, Size;
        public Basis Basis = Basis.Identity;
        public int Level;
        public uint Layer = World.Terrain.LayerBuilding;
    }

    public sealed class LightSpec
    {
        public Vector3 Position;
        public Color Color;
        public float Energy, Range;
        public int Level;
        /// <summary>A fire's: it flickers.</summary>
        public bool Fire;
    }

    /// <summary>A ladder that can be climbed (lot-local): where the climber's feet are at its foot and at its top, the yaw
    /// they face, where they step off upstairs.</summary>
    public sealed class LadderSpec
    {
        public Vector3 Foot, Top, Exit;
        public float Yaw;
        public int Level;
        public long PropUid;
    }

    public sealed class BuildingMeshes
    {
        public readonly List<LadderSpec> Ladders = new();
        public readonly List<LevelMeshes> Levels = new();
        public readonly List<BoxShapeSpec> Boxes = new();
        public readonly List<DoorLeaf> Doors = new();
        /// <summary>What one sees of the house from afar, as it was built and where: the walls and the roofs, and the doors, shut
        /// (the lot's far stand-in is made of them: LotNode.MakeFar).</summary>
        public readonly List<(MeshBuilder Shape, Transform3D At)> Shell = new(), Shut = new();
        public readonly List<LightSpec> Lights = new();
        /// <summary>What the fences block (on the prop layer: the camera looks over them).</summary>
        public readonly List<BoxShapeSpec> FenceBoxes = new();
        /// <summary>The roofs of a house under water (BuildingMesher.SolidRoofs).</summary>
        public readonly List<BoxShapeSpec> RoofBoxes = new();
        public readonly List<GateLeaf> Gates = new();

        readonly List<(MeshBuilder Shape, Action<ArrayMesh> To)> later = new(), leaves = new();
        public void Later(MeshBuilder b, Action<ArrayMesh> to) { if (b is { IsEmpty: false }) later.Add((b, to)); else b?.Release(); }
        /// <summary>The same for a door or a gate: a lot has those wherever one is, its floors only while somebody is near (Finish).</summary>
        public void LeafLater(MeshBuilder b, Action<ArrayMesh> to) { if (b is { IsEmpty: false }) leaves.Add((b, to)); }
        static readonly bool noScreen = DisplayServer.GetName() == "headless";
        /// <summary>Makes the meshes on whatever thread this is: working out their simpler versions and packing them for the card is nearly
        /// all of it (a furnished floor is 25 MB, 70 ms; it is made in arrays the last one was made in), and what Godot leaves to the main thread is to send them there. Without a screen
        /// Godot's stand-in for the card takes meshes from the main thread only, and Finish makes them. leavesOnly: as in Finish.
        /// gently: a mesh a frame (what another thread hands over, the main thread makes the buffers of, and a whole house at once is a hundred).</summary>
        public BuildingMeshes Prepare(bool leavesOnly = false, bool gently = false)
        {
            foreach (var (b, _) in leaves) b.PrepareAll();
            if (!leavesOnly)
                foreach (var (b, _) in later)
                {
                    b.PrepareAll();
                    if (!Shell.Exists(s => s.Shape == b)) b.Release();
                }
            if (!noScreen && gently) while (!FinishNext()) System.Threading.Thread.Sleep(20);
            if (!noScreen) Finish(leavesOnly);
            return this;
        }
        /// <summary>Makes the meshes there are not yet; leavesOnly: just the doors and the gates, of a lot nobody is near.</summary>
        public void Finish(bool leavesOnly = false)
        {
            foreach (var (b, to) in leaves) to(b.ToMesh());
            leaves.Clear();
            if (!leavesOnly) while (!FinishNext()) { }
        }
        /// <summary>Its meshes are made, and nobody is to make a far stand-in of it (any more): what it was built in goes back (any thread).</summary>
        public void Release()
        {
            foreach (var (b, _) in Shell) b.Release();
            foreach (var (b, _) in later) b.Release();
            later.Clear(); Shell.Clear(); Shut.Clear();
        }
        /// <summary>Makes one of the floors' meshes; is that all?</summary>
        public bool FinishNext()
        {
            if (later.Count == 0) return true;
            var (b, to) = later[^1];
            later.RemoveAt(later.Count - 1);
            to(b.ToMesh());
            return later.Count == 0;
        }
    }

    public static partial class BuildingMesher
    {
        const float T = Tile;
        const float E = 0.004f;   // skin offset

        static readonly Color Ceiling = Palette.Hex("#efe3c8");

        /// <summary>Everything a lot's model draws. snow: the building stands in the snowy north, and its roofs lie under
        /// snow.</summary>
        public static BuildingMeshes Build(LotModel m, bool snow = false)
        {
            var r = Begin(m, snow);
            r.Finish();
            return r;
        }

        /// <summary>The same up to the meshes themselves, on any thread (the materials must be there: Ready); Finish makes them, on
        /// the main one.</summary>
        public static BuildingMeshes Begin(LotModel m, bool snow)
        {
            var r = new BuildingMeshes();
            MeshBuilder Seen(MeshBuilder b)
            {
                if (b != null) r.Shell.Add((b, Transform3D.Identity));
                return b;
            }
            PropMeshes.UnderSea = m.Sea;   // (its fires burn sea-green)
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var lm = new LevelMeshes();
                if (m.HasAnyRoom(l) || m.Props.Any(p => p.Level == l) || (l == 0 && m.Fences.Count > 0) || (m.Rock && l < RockStyle.Floors))
                {
                    r.Later(Seen(Walls(m, l, cut: false, r, snow)), x => lm.Walls = x);
                    r.Later(Walls(m, l, cut: true, null, snow), x => lm.WallsCut = x);
                    r.Later(Floors(m, l, r), x => lm.Floor = x);
                    r.Later(Props(m, l, r, snow), x => lm.Props = x);
                    r.Later(Seen(Roofs(m, l, snow)), x => lm.Roof = x);
                    if (m.Sea) SolidRoofs(m, l, r);
                }
                r.Levels.Add(lm);
            }
            PropMeshes.UnderSea = false;
            return r;
        }

        /// <summary>What paint changes on one floor of a lot, for a look tried on in build mode (LotNode.ShowLook): its
        /// walls (cut away too when cut), its floor and its roofs. Furniture, doors, collision and the other floors stay
        /// as they were built. One floor (Levels[0]), on any thread, to be Finished on the main one.</summary>
        public static BuildingMeshes Painted(LotModel m, int level, bool cut, bool snow)
        {
            var scratch = new BuildingMeshes();   // (the shapes, doors and lights are the lot's own already)
            var r = new BuildingMeshes();
            var lm = new LevelMeshes();
            r.Later(Walls(m, level, cut: false, scratch, snow), x => lm.Walls = x);
            if (cut) r.Later(Walls(m, level, cut: true, null, snow), x => lm.WallsCut = x);
            r.Later(Floors(m, level, scratch), x => lm.Floor = x);
            r.Later(Roofs(m, level, snow), x => lm.Roof = x);
            r.Levels.Add(lm);
            return r.Prepare();
        }

        /// <summary>A lot's meshes for a picture of it (BuildPictures), and nothing that is not seen on it: the walls (whole or
        /// cut), the furniture and the roofs only when asked for; the doors come with whole walls, the gates with the
        /// furniture. On any thread; list holds them once what is given back is Finished.</summary>
        public static BuildingMeshes Staged(LotModel m, bool walls, bool cut, bool props, bool roof, bool snow, List<(Func<Mesh> Mesh, Transform3D At)> list)
        {
            var r = new BuildingMeshes();
            void Put(MeshBuilder b)
            {
                if (b is not { IsEmpty: false }) return;
                Mesh made = null;
                r.Later(b, x => made = x);
                list.Add((() => made, Transform3D.Identity));
            }
            PropMeshes.UnderSea = m.Sea;
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                if (!m.HasAnyRoom(l) && !m.Props.Any(p => p.Level == l) && (l > 0 || m.Fences.Count == 0)) continue;
                if (walls || cut) Put(Walls(m, l, cut, cut ? null : r, snow));
                Put(Floors(m, l, r));
                if (props) Put(Props(m, l, r, snow));
                if (roof) Put(Roofs(m, l, snow));
            }
            PropMeshes.UnderSea = false;
            foreach (var d in r.Doors) list.Add((() => d.Mesh, d.Hinge));
            foreach (var g in r.Gates) list.Add((() => g.Mesh, g.Hinge));
            return r.Prepare();
        }

        // ------------------------------------------------------------------ helpers

        static Color WallPaint(int i) => Palette.WallPaint[((i % Palette.WallPaint.Length) + Palette.WallPaint.Length) % Palette.WallPaint.Length];
        static Color RoofPaint(int i) => Palette.RoofPaint[((i % Palette.RoofPaint.Length) + Palette.RoofPaint.Length) % Palette.RoofPaint.Length];
        static Color Fabric(int i) => Palette.Fabric[((i % Palette.Fabric.Length) + Palette.Fabric.Length) % Palette.Fabric.Length];

        static void UsePattern(MeshBuilder b, string pattern)
        {
            if (pattern == Styles.Shells) { UseToon(b); return; }   // (its tiles are modelled: Scallops)
            b.Use(Mat.Pattern(pattern));
            b.UvScale = ProcTex.Metres(pattern);
        }

        internal static void UseToon(MeshBuilder b) { b.Use(Mat.Toon); b.UvScale = 1f; }

        /// <summary>The material of a room's inside walls: its finish's pattern, or plain paint.</summary>
        static void UseInside(MeshBuilder b, Room room)
        {
            if (Styles.InteriorPattern(room?.InteriorStyle) is string p) UsePattern(b, p); else UseToon(b);
        }

        /// <summary>Start point (lot-local xz at y=0), direction along the edge and normal (side A -> side B).</summary>
        static (Vector3 P0, Vector3 U, Vector3 N) Frame(Edge e) => e.Vertical
            ? (new Vector3(e.X * T, 0, e.Z * T), Vector3.Back, Vector3.Right)
            : (new Vector3(e.X * T, 0, e.Z * T), Vector3.Right, Vector3.Back);

        /// <summary>An axis-aligned box along an edge: along-range [s0, s1], heights [ya, yb], across-range [n0, n1] (0 = the wall's centre line).</summary>
        static void EdgeBox(MeshBuilder b, Edge e, float s0, float s1, float ya, float yb, float n0, float n1, Color c, bool bottom = true, float round = 0f, bool top = true)
        {
            if (s1 - s0 < 0.001f || yb - ya < 0.001f) return;
            var (p0, u, n) = Frame(e);
            var center = p0 + u * ((s0 + s1) * 0.5f) + n * ((n0 + n1) * 0.5f) + Vector3.Up * ((ya + yb) * 0.5f);
            var size = (u * (s1 - s0)).Abs() + (n * (n1 - n0)).Abs() + Vector3.Up * (yb - ya);
            if (round <= 0f) { b.Box(center, size, c, bottom, top); return; }
            // (its edges bevelled as wide as they were round: a box of 44 triangles lights like one of 300)
            float was = b.Bevel;
            if (was > 0f) b.Bevel = round * 0.8f;
            b.Box(center, size, c);
            b.Bevel = was;
        }

        static BoxShapeSpec EdgeShape(Edge e, float s0, float s1, float ya, float yb, float n0, float n1)
        {
            var (p0, u, n) = Frame(e);
            return new BoxShapeSpec
            {
                Center = p0 + u * ((s0 + s1) * 0.5f) + n * ((n0 + n1) * 0.5f) + Vector3.Up * ((ya + yb) * 0.5f),
                Size = (u * (s1 - s0)).Abs() + (n * (n1 - n0)).Abs() + Vector3.Up * (yb - ya),
                Level = e.Level,
            };
        }

        /// <summary>A flat quad on one face of the wall (side +1 = B, -1 = A), along [s0, s1], heights [ya, yb].</summary>
        static void Skin(MeshBuilder b, Edge e, int side, float s0, float s1, float ya, float yb, Color c)
        {
            if (s1 - s0 < 0.001f || yb - ya < 0.001f) return;
            var (p0, u, n) = Frame(e);
            float off = side * (WallT * 0.5f + E);
            var a = p0 + u * s0 + n * off;
            var d = p0 + u * s1 + n * off;
            var nn = n * side;
            b.Quad(a + Vector3.Up * ya, d + Vector3.Up * ya, d + Vector3.Up * yb, a + Vector3.Up * yb, c, nn);
        }

        /// <summary>Does a wall at this level touch the grid vertex (vx, vz) running across (perpendicular to) the given orientation?</summary>
        static bool PerpWallAt(LotModel m, int level, int vx, int vz, bool edgeVertical)
        {
            if (edgeVertical)   // look for horizontal walls at vertex
                return m.IsWall(new Edge(level, vx - 1, vz, false)) || m.IsWall(new Edge(level, vx, vz, false));
            return m.IsWall(new Edge(level, vx, vz - 1, true)) || m.IsWall(new Edge(level, vx, vz, true));
        }

        // ------------------------------------------------------------------ walls

        /// <summary>Is the top of this wall hidden by what is built on the floor above: a wall on the same line, or floor on
        /// both sides of it (the floor tiles reach the grid line, so they cover the wall's top to its middle)?</summary>
        static bool WallTopCovered(LotModel m, Edge e, HashSet<(int, int)> holesAbove)
        {
            int up = e.Level + 1;
            if (up >= LotModel.MaxLevels) return false;
            var above = e with { Level = up };
            if (m.IsWall(above)) return true;
            bool Floored((int X, int Z) t) => m.RoomAt(up, t.X, t.Z) != 0 && !holesAbove.Contains(t) && m.CurveAt(up, t.X, t.Z) == null;
            return Floored(e.A) && Floored(e.B);
        }

        static MeshBuilder Walls(LotModel m, int level, bool cut, BuildingMeshes r, bool snow)
        {
            var b = MeshBuilder.Lent();
            float y0 = level == 0 ? Foundation : FloorY(level);
            float yTop = FloorY(level + 1);
            float y1 = cut ? y0 + 0.95f : yTop;
            var holesAbove = level + 1 < LotModel.MaxLevels ? m.StairHoles(level + 1) : new HashSet<(int, int)>();
            foreach (var rd in m.Rounds)
                if (rd.Level != level) continue;
                else if (m.IsIgloo(rd)) IglooWalls(b, m, rd, cut, r, y0, y1);   // (BuildingMesher.Igloo.cs)
                else RoundWalls(b, m, rd, cut, r, y0, y1, snow);
            if (!m.Rock) Corners(b, m, level, y0, y1);
            if (level == 0 && !m.Rock) Plinths(b, m);
            if (Rich && !cut && !m.Sea && !m.Rock) Climbers(b, m, level, snow);
            foreach (var e in m.Walls(level))
            {
                if (m.ArcCovers(e)) continue;   // (a round room's wall is its circle)
                var (ra, rb) = m.Sides(e);
                var roomA = ra != 0 ? m.Rooms.GetValueOrDefault(ra) : null;
                var roomB = rb != 0 ? m.Rooms.GetValueOrDefault(rb) : null;
                bool exterior = ra == 0 || rb == 0;
                var inner = roomA ?? roomB;            // the room whose outside look this wall has (exterior walls)
                MadeFor(inner);
                int outsideSide = ra == 0 ? -1 : rb == 0 ? 1 : 0;

                // end adjustments: horizontal walls grow, vertical walls shrink where perpendicular walls meet
                int vx0 = e.X, vz0 = e.Z, vx1 = e.Vertical ? e.X : e.X + 1, vz1 = e.Vertical ? e.Z + 1 : e.Z;
                bool perp0 = PerpWallAt(m, level, vx0, vz0, e.Vertical), perp1 = PerpWallAt(m, level, vx1, vz1, e.Vertical);
                float h = WallT * 0.5f;
                // (a horizontal wall only grows into a corner: where the next piece of the same wall carries on, the two meet
                // at the grid line. Both growing would put them into each other, faces in one plane, and those flicker.)
                bool on0 = !e.Vertical && m.IsWall(new Edge(level, e.X - 1, e.Z, false)), on1 = !e.Vertical && m.IsWall(new Edge(level, e.X + 1, e.Z, false));
                float s0 = e.Vertical ? (perp0 ? h : 0) : (perp0 && !on0 ? -h : 0);
                float s1 = e.Vertical ? (perp1 ? T - h : T) : (perp1 && !on1 ? T + h : T);

                // the core colour (a wall of sea stones: the mortar, the stones lie on it)
                string pattern = "plaster";
                Color core;
                bool sea = SeaLook, stones = exterior && inner.WallStyle == Styles.SeaStone;
                if (exterior) { pattern = Styles.WallPattern(inner.WallStyle); core = stones ? SeaMortar : WallPaint(inner.WallColor); }
                else core = WallPaint(roomA.InteriorColor);

                m.Openings.TryGetValue(e, out var op);
                // the solid pieces of this edge: (s0, s1, ya, yb)
                var pieces = new List<(float S0, float S1, float Ya, float Yb)>();
                bool rock = m.Rock && exterior;   // (in the rock a window is a pane on either face: no hole)
                if (op == null || (rock && op.Kind != "door")) pieces.Add((s0, s1, y0, y1));
                else
                {
                    // (in a sea room a window is a porthole in a square hole)
                    float w = op.Kind == "door" ? DoorW : sea ? PortHalf * 2f : WindowW;
                    float a = (T - w) * 0.5f, d = T - a;
                    float sill = sea ? PortC - PortHalf : WindowSill, wtop = sea ? PortC + PortHalf : WindowTop;
                    pieces.Add((s0, a, y0, y1));
                    pieces.Add((d, s1, y0, y1));
                    if (op.Kind == "door") { if (y1 > y0 + DoorH) pieces.Add((a, d, y0 + DoorH, y1)); }
                    else
                    {
                        pieces.Add((a, d, y0, Math.Min(y1, y0 + sill)));
                        if (y1 > y0 + wtop) pieces.Add((a, d, y0 + wtop, y1));
                    }
                }
                if (exterior) UsePattern(b, pattern); else UseToon(b);
                // (the top of a wall under a floor or a wall upstairs is hidden, and in the floor's plane it would flicker
                // through it: left out)
                bool capped = !cut && WallTopCovered(m, e, holesAbove);
                // (in the rock one looks down on it from over the ceilings: it has its top, a hair under the floor's plane)
                float lower = capped && m.Rock ? 0.012f : 0f;
                foreach (var pc in pieces)
                {
                    // (two carved homes side by side have a wall each in one place: each draws its own half, or they lie in each other's planes)
                    bool first = m.Rock && e.Vertical && e.X == 0, last = m.Rock && e.Vertical && e.X == m.W;
                    float c0 = m.Rock && !e.Vertical && e.X == 0 ? Math.Max(pc.S0, 0f) : pc.S0, c1 = m.Rock && !e.Vertical && e.X == m.W - 1 ? Math.Min(pc.S1, T) : pc.S1;
                    EdgeBox(b, e, c0, c1, pc.Ya, pc.Yb - (pc.Yb >= yTop - 0.001f ? lower : 0f), first ? 0f : -h, last ? 0f : h, core, bottom: false, top: m.Rock || !(capped && pc.Yb >= yTop - 0.001f));
                    if (r != null) r.Boxes.Add(EdgeShape(e, pc.S0, pc.S1, pc.Ya, pc.Yb, -h, h));
                }
                // glass in windows blocks walking through
                if (r != null && op != null && op.Kind == "window" && !rock)
                    r.Boxes.Add(sea ? EdgeShape(e, T * 0.5f - PortHalf, T * 0.5f + PortHalf, y0 + PortC - PortHalf, y0 + PortC + PortHalf, -0.05f, 0.05f)
                        : EdgeShape(e, (T - WindowW) * 0.5f, (T + WindowW) * 0.5f, y0 + WindowSill, y0 + WindowTop, -0.05f, 0.05f));
                // a sea room's outside: its stones, the band at the top with a scallop, what has settled on it
                if (exterior && sea)
                {
                    var (sp0, su, sn) = Frame(e);
                    var outN = sn * outsideSide;
                    float face = outsideSide * h;
                    (Vector3, Vector3, Vector3) At(float s) => (sp0 + su * s + sn * face, su, outN);
                    if (stones)
                    {
                        var paint = WallPaint(inner.WallColor);
                        foreach (var pc in pieces) SeaStones(b, At, e.Vertical ? e.Z * T : e.X * T, pc.S0, pc.S1, pc.Ya, pc.Yb, paint);
                    }
                    if (!cut)
                    {
                        SeaBandEdge(b, e, s0, s1, y1, outsideSide);
                        SeaDress(b, At, 0f, T, y0, y1, op == null, e.X * 7 + e.Z * 13 + level * 5 + (e.Vertical ? 3 : 0));
                    }
                }

                // interior skins on each room side
                foreach (int side in new[] { -1, 1 })
                {
                    var room = side < 0 ? roomA : roomB;
                    if (room == null) continue;
                    // the core already has side A's interior colour: a skin there only for a finish with a pattern
                    bool coreSide = !exterior && side < 0;
                    if (coreSide && Styles.InteriorPattern(room.InteriorStyle) == null) continue;
                    var c = WallPaint(room.InteriorColor);
                    // inside a room the skin stops at the perpendicular walls' faces
                    float k0 = perp0 ? h : 0, k1 = perp1 ? T - h : T;
                    UseInside(b, room);
                    bool nacre = room.InteriorStyle == Styles.Nacre;
                    // (some of the dwarves' paints are a shade of a colour of wood: plain plaster has no grain)
                    using var smooth = m.Rock && Styles.InteriorPattern(room.InteriorStyle) == null ? b.Of(Finish.Plain) : null;
                    foreach (var pc in pieces)
                    {
                        float a = Math.Max(pc.S0, k0), d = Math.Min(pc.S1, k1);
                        if (nacre) NacreSkin(b, e, side, a, d, pc.Ya, pc.Yb, c);
                        else Skin(b, e, side, a, d, pc.Ya, pc.Yb, c);
                    }
                    UseToon(b);
                    if (nacre && !cut) NacreFrieze(b, e, side, k0, k1, y1);
                    if (coreSide) continue;   // (that side has never had a skirting board)
                    // a skirting board
                    float bt = Math.Min(0.143f, y1 - y0);
                    foreach (var pc in pieces.Where(p => p.Ya <= y0 + 0.01f))
                        EdgeBox(b, e, Math.Max(pc.S0, k0), Math.Min(pc.S1, k1), y0, y0 + bt, side > 0 ? h - 0.01f : -h - 0.04f, side > 0 ? h + 0.04f : -h + 0.01f, SkirtOf(room));
                }

                // timber framing outside: chunky, rounded, a little proud of the wall
                if (exterior && Styles.WallTimber(inner.WallStyle))
                {
                    float o0 = outsideSide > 0 ? h : -h - BeamOut, o1 = outsideSide > 0 ? h + BeamOut : -h;
                    bool stone = inner.WallStyle == "stone_timber";
                    bool posts = !(stone && level == 0);
                    float rr = posts ? BeamR : 0f;      // (without posts to hide the joints, rails stay square ended)
                    // (where they cross no two lie in one plane: the posts stand out a hair more than the beams beside a window, these
                    // than the rails, and all of them end a hair under the wall's top)
                    (float, float) In(float by) => outsideSide > 0 ? (o0 - by, o1 - by) : (o0 + by, o1 + by);
                    var (r0, r1) = posts ? In(0.008f) : (o0, o1);
                    var (w0, w1) = In(0.004f);
                    float yp = y1 - 0.004f, yr = y1 - 0.008f;
                    float beamBottom = stone ? y0 + 1.0f : y0;
                    if (posts) EdgeBox(b, e, s0, s1, beamBottom, Math.Min(yr, beamBottom + BeamW), r0, r1, Beam, round: rr);
                    if (!cut) EdgeBox(b, e, s0, s1, y1 - BeamW, yr, r0, r1, Beam, round: rr);
                    // posts at both ends
                    float pw = BeamW;
                    if (posts)
                    {
                        EdgeBox(b, e, s0, s0 + pw, y0, yp, o0, o1, Beam, round: BeamR);
                        EdgeBox(b, e, s1 - pw, s1, y0, yp, o0, o1, Beam, round: BeamR);
                    }
                    // a diagonal brace on plain walls
                    if (op == null && !cut && posts)
                    {
                        var (p0, u, n) = Frame(e);
                        float off = (o0 + o1) * 0.5f;
                        bool flip = ((e.X + e.Z) & 1) == 0;
                        var a = p0 + u * (flip ? s0 + pw : s1 - pw) + n * off + Vector3.Up * (y0 + BeamW);
                        var d = p0 + u * (flip ? s1 - pw : s0 + pw) + n * off + Vector3.Up * (y1 - BeamW);
                        b.RoundBeam(a, d, BeamW * 0.85f, BeamOut, Beam, BeamR * 0.8f);
                    }
                    if (op != null && op.Kind == "window")
                    {
                        float a = (T - WindowW) * 0.5f - 0.15f, d = T - a;
                        EdgeBox(b, e, a, a + 0.15f, y0, yp - 0.002f, w0, w1, Beam, round: BeamR);
                        EdgeBox(b, e, d - 0.15f, d, y0, yp - 0.002f, w0, w1, Beam, round: BeamR);
                    }
                }

                if (Rich && exterior && !sea && !rock && !cut) DressEdge(b, m, e, op, inner, outsideSide, y0, y1, yTop);

                // door and window frames
                if (op != null && rock) RockOpening(b, e, op, y0, y1, r, cut);
                else if (op != null) Opening(b, m, e, op, y0, y1, outsideSide, roomA, roomB, r, cut, snow);
            }
            if (m.Rock && !cut) RockFront(b, m, level, r);
            MadeFor(null);
            return b.IsEmpty ? null : b;
        }

        /// <summary>How far frames, sills and lintels reach past the edges of the hole in the wall, so none of their faces lies
        /// in the plane of the wall's own faces there (two faces in one plane flicker as the camera moves).</summary>
        const float Lap = 0.02f;

        static void Opening(MeshBuilder b, LotModel m, Edge e, Opening op, float y0, float y1, int outsideSide, Room roomA, Room roomB, BuildingMeshes r, bool cut, bool snow)
        {
            UseToon(b);
            float h = WallT * 0.5f;
            var frame = Made.Frame;
            if (SeaLook)
            {
                // a sea room's: an arch with a kelp curtain (no leaf), a porthole
                var (p0, u, n) = Frame(e);
                if (op.Kind == "door")
                {
                    float a = (T - DoorW) * 0.5f, d = T - a;
                    SeaArch(b, p0 + u * (T * 0.5f) + Vector3.Up * y0, u, n, outsideSide, Math.Min(y1, y0 + DoorH), cut);
                    EdgeBox(b, e, a, d, y0 - 0.02f, y0 + 0.03f, -h, h, Made.WoodDark);
                    DoorStep(b, e, outsideSide, a, d, r);
                }
                else if (y1 > y0 + PortC - PortHalf + 0.05f && !(cut && y1 < y0 + PortC + PortHalf)) Porthole(b, p0 + u * (T * 0.5f) + Vector3.Up * (y0 + PortC), u, n, outsideSide, cut);
                return;
            }
            if (op.Kind == "door")
            {
                float a = (T - DoorW) * 0.5f, d = T - a;
                float top = Math.Min(y1, y0 + DoorH);
                EdgeBox(b, e, a - 0.15f, a + Lap, y0, top + Lap, -h - 0.1f, h + 0.1f, frame, round: 0.05f);
                EdgeBox(b, e, d - Lap, d + 0.15f, y0, top + Lap, -h - 0.1f, h + 0.1f, frame, round: 0.05f);
                // a fat lintel (it stands proud of the timber posts, whose faces are BeamOut out)
                if (!cut) EdgeBox(b, e, a - 0.2f, d + 0.2f, y0 + DoorH - Lap, y0 + DoorH + 0.22f, -h - 0.13f, h + 0.13f, frame, round: 0.07f);
                // threshold
                EdgeBox(b, e, a, d, y0 - 0.02f, y0 + 0.03f, -h, h, Made.WoodDark);
                if (r != null)
                {
                    // the leaf: hinged at s = a, swings toward the room (side B if there is one, else A)
                    var (p0, u, n) = Frame(e);
                    var hingePos = p0 + u * a + Vector3.Up * (y0 + 0.01f);
                    var basis = new Basis(u, Vector3.Up, u.Cross(Vector3.Up));
                    int roomSide = roomB != null ? 1 : -1;
                    HangDoor(r, op, new Transform3D(basis, hingePos), roomSide * (e.Vertical ? 1 : -1), p0 + u * (T * 0.5f) + Vector3.Up * (y0 + 1f), e.Level);
                }
                DoorStep(b, e, outsideSide, a, d, r);
                if (Rich && !cut && outsideSide != 0 && e.Level == 0)
                {
                    // a hood over it, a lantern beside it (where the wall next to it has room for one)
                    var (p0, u, n) = Frame(e);
                    var outN = n * outsideSide;
                    int seed = e.X * 31 + e.Z * 17;
                    var foot = p0 + u * (T * 0.5f) + outN * h + Vector3.Up * y0;
                    Hood(b, foot, u, outN, DoorW, DoorH, seed, RoofPaint(m.RoofColor), m.RoofMaterial, snow);
                    foreach (int sd in H(seed, 3) < 0.5f ? new[] { 1, -1 } : new[] { -1, 1 })
                    {
                        var next = Along(e, sd);
                        if (!OutsideWall(m, next) || m.Openings.ContainsKey(next)) continue;
                        WallLantern(b, foot + u * (sd * (DoorW * 0.5f + 0.44f)) + outN * (Styles.WallTimber((roomA ?? roomB).WallStyle) ? BeamOut * 0.9f : 0f) + Vector3.Up * (DoorH * 0.86f), u, outN);
                        break;
                    }
                }
            }
            else
            {
                Window(b, m, e, op, y0, y1, outsideSide, cut, frame, roomA ?? roomB, snow);
            }
        }

        /// <summary>The next wall edge on the same line, that way along it.</summary>
        static Edge Along(Edge e, int by) => e.Vertical ? e with { Z = e.Z + by } : e with { X = e.X + by };

        /// <summary>What an outside wall has on it besides its openings: joists' ends under the next floor, pegs in its timbers, bare
        /// brick here and there where there is plaster.</summary>
        static void DressEdge(MeshBuilder b, LotModel m, Edge e, Opening op, Room room, int outsideSide, float y0, float y1, float yTop)
        {
            var (p0, u, n0) = Frame(e);
            var n = n0 * outsideSide;
            var face = p0 + n * (WallT * 0.5f);
            int seed = e.X * 71 + e.Z * 131 + e.Level * 17 + (e.Vertical ? 7 : 0);
            bool timber = Styles.WallTimber(room.WallStyle) && !(room.WallStyle == "stone_timber" && e.Level == 0);
            UseToon(b);
            if (e.Level + 1 < LotModel.MaxLevels && m.IsWall(e with { Level = e.Level + 1 }))
                for (int i = 0; i < 3; i++)
                    b.Slab(face + u * (0.25f + i * 0.5f) + n * (timber ? 0.1f : 0.06f) + Vector3.Up * (yTop - 0.1f), u, n, new Vector3(0.15f, 0.16f, 0.2f), Tone(Beam, (H(seed, 20 + i) - 0.5f) * 0.15f));
            if (timber)
                foreach (float s in new[] { BeamW * 0.5f, T - BeamW * 0.5f })
                    foreach (float y in new[] { y0 + BeamW * 0.5f, y1 - BeamW * 0.5f })
                        b.Lump(face + u * s + n * (BeamOut + 0.004f) + Vector3.Up * y, new Vector3(0.026f, 0.026f, 0.026f), Palette.Wood.Lightened(0.1f), 3, -1, 0f);
            bool plaster = room.WallStyle is "plaster" or "timber";
            if (plaster && op == null && H(seed, 8) < (timber ? 0.16f : 0.3f))
                BareBrick(b, s => (face + u * s, u, n), T * (0.4f + 0.2f * H(seed, 9)), y0 + 0.5f + 1.0f * H(seed, 10), seed);
        }

        /// <summary>A step up to the ground floor from outside, and a ramp for walking in.</summary>
        static void DoorStep(MeshBuilder b, Edge e, int outsideSide, float a, float d, BuildingMeshes r)
        {
            float h = WallT * 0.5f;
            if (e.Level == 0 && outsideSide != 0 && r != null)
            {
                var (p0, u, n) = Frame(e);
                float side = outsideSide;
                UsePattern(b, "stone");
                EdgeBox(b, e, a - 0.15f, d + 0.15f, -0.1f, Foundation * 0.5f, side > 0 ? h : -h - 0.8f, side > 0 ? h + 0.8f : -h, FoundationC, round: 0.08f);
                EdgeBox(b, e, a - 0.1f, d + 0.1f, -0.1f, Foundation, side > 0 ? h : -h - 0.42f, side > 0 ? h + 0.42f : -h, FoundationC, round: 0.08f);
                UseToon(b);
                // a ramp for walking in
                var start = p0 + u * (T * 0.5f) + n * (side * (h + 1.0f));
                var end = p0 + u * (T * 0.5f) + n * (side * h) + Vector3.Up * Foundation;
                var dir = end - start;
                float len = dir.Length();
                var z = dir / len;
                var x = u;
                var yv = z.Cross(x).Normalized();
                if (yv.Y < 0) { yv = -yv; x = -x; }
                var basis = new Basis(x, yv, z);
                r.Boxes.Add(new BoxShapeSpec { Center = (start + end) * 0.5f - yv * 0.1f, Size = new Vector3(DoorW + 0.3f, 0.2f, len), Basis = basis, Level = 0 });
            }
        }

        static void Window(MeshBuilder b, LotModel m, Edge e, Opening op, float y0, float y1, int outsideSide, bool cut, Color frame, Room room, bool snow)
        {
            float h = WallT * 0.5f;
            float a = (T - WindowW) * 0.5f, d = T - a;
            float sill = y0 + WindowSill, top = y0 + WindowTop;
            if (y1 <= sill + 0.05f) return;
            float vt = Math.Min(top, y1);
            EdgeBox(b, e, a - 0.12f, a + Lap, sill, vt, -h - 0.06f, h + 0.06f, frame, round: 0.04f);
            EdgeBox(b, e, d - Lap, d + 0.12f, sill, vt, -h - 0.06f, h + 0.06f, frame, round: 0.04f);
            // a fat sill (wider than the timber posts beside the window, which end 0.15 m out)
            EdgeBox(b, e, a - 0.18f, d + 0.18f, sill - 0.13f, sill + Lap, -h - 0.157f, h + 0.157f, frame, round: 0.06f);
            if (vt >= top) EdgeBox(b, e, a - 0.14f, d + 0.14f, top - Lap, top + 0.14f, -h - 0.08f, h + 0.08f, frame, round: 0.06f);
            if (Rich)
            {
                // glass, curtains and lead on both its faces, shutters and flowers outside
                var (p, u, n) = Frame(e);
                int seed = e.X * 31 + e.Z * 17 + e.Level * 7 + (e.Vertical ? 3 : 0);
                b.Use(Mat.NightGlow);
                using (b.Of(Finish.Glass)) EdgeBox(b, e, a, d, sill, vt, -0.02f, 0.02f, WindowLight(seed));
                UseToon(b);
                if (cut || vt < top) return;
                var foot = p + u * (T * 0.5f) + Vector3.Up * sill;
                foreach (int s in new[] { -1, 1 }) Panes(b, foot, u, n * s, WindowW, top - sill, 0.02f, seed, room == null || Styles.WallTimber(room.WallStyle) || room.WallStyle == "stone");
                if (op.Style == "plain" || outsideSide == 0) return;
                // (a shutter has less room by a door, none by another window)
                float Room(int by) => !m.Openings.TryGetValue(Along(e, by), out var o) || !OutsideWall(m, Along(e, by)) ? 0.42f : o.Kind == "door" ? 0.2f : 0f;
                WindowDress(b, foot + n * (outsideSide * h), u, n * outsideSide, WindowW, top - sill, Styles.WallTimber(room?.WallStyle) ? BeamOut : 0f, seed, op.Color >= 0 ? Fabric(op.Color) : Made.Shutter, Room(-1), Room(1), true, snow);
                return;
            }
            // glass and the cross
            b.Use(Mat.NightGlow);
            EdgeBox(b, e, a, d, sill, vt, -0.02f, 0.02f, Made.Glass);
            UseToon(b);
            EdgeBox(b, e, T * 0.5f - 0.04f, T * 0.5f + 0.04f, sill, vt, -0.05f, 0.05f, frame, round: 0.02f);
            if (vt >= top) EdgeBox(b, e, a, d, (sill + top) * 0.5f - 0.04f, (sill + top) * 0.5f + 0.04f, -0.046f, 0.046f, frame, round: 0.02f);
            if (op.Style != "plain" && outsideSide != 0 && !cut)
            {
                // shutters folded open against the outside wall, and a flower box
                var sc = op.Color >= 0 ? Fabric(op.Color) : Made.Shutter;
                float o0 = outsideSide > 0 ? h + BeamOut + 0.005f : -h - BeamOut - 0.075f, o1 = outsideSide > 0 ? h + BeamOut + 0.075f : -h - BeamOut - 0.005f;
                float sw = WindowW * 0.5f;
                EdgeBox(b, e, a - 0.13f - sw, a - 0.13f, sill + Lap + 0.04f, vt - 0.03f, o0, o1, sc, round: 0.03f);
                EdgeBox(b, e, d + 0.13f, d + 0.13f + sw, sill + Lap + 0.04f, vt - 0.03f, o0, o1, sc, round: 0.03f);
                float f0 = outsideSide > 0 ? h + 0.04f : -h - 0.36f, f1 = outsideSide > 0 ? h + 0.36f : -h - 0.04f;
                EdgeBox(b, e, a - 0.08f, d + 0.08f, sill - 0.4f, sill - 0.13f, f0, f1, Made.Wood, round: 0.07f);
                var (p0, u, n) = Frame(e);
                var rnd = new Random(e.X * 31 + e.Z * 17 + e.Level);
                var flowerCols = Made.Flowers;
                float fo = (f0 + f1) * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    var pos = p0 + u * (a + 0.06f + i * (WindowW - 0.12f) / 3f) + n * fo + Vector3.Up * (sill - 0.12f);
                    b.Sphere(pos, 0.13f, Made.Leaf, 5, 8);
                    b.Sphere(pos + Vector3.Up * 0.1f + n * (outsideSide * 0.04f), 0.08f, flowerCols[rnd.Next(flowerCols.Length)], 5, 8);
                }
            }
        }

        /// <summary>A door leaf on its hinge, for the lot to swing (and shut in what one sees of the house from afar).</summary>
        static void HangDoor(BuildingMeshes r, Opening op, Transform3D hinge, float openSign, Vector3 center, int level)
        {
            Hang(r, Leaf(op), hinge, openSign, center, level);
        }
        static void Hang(BuildingMeshes r, MeshBuilder b, Transform3D hinge, float openSign, Vector3 center, int level)
        {
            var leaf = new DoorLeaf { Hinge = hinge, OpenSign = openSign, Center = center, Level = level };
            r.Doors.Add(leaf);
            r.LeafLater(b, x => leaf.Mesh = x);
            r.Shut.Add((b, hinge));
        }

        /// <summary>A door leaf: it extends along +x from its hinge, its foot at y 0.</summary>
        static MeshBuilder Leaf(Opening op)
        {
            if (Rich) return PlankLeaf(op);
            var lb = new MeshBuilder();
            var leafC = op.Color >= 0 ? Fabric(op.Color) : Made.Wood;
            float lw = DoorW, lh = DoorH - 0.02f;
            UsePattern(lb, "planks");
            lb.RoundBox(new Vector3(lw * 0.5f, lh * 0.5f, 0), new Vector3(lw - 0.02f, lh, 0.07f), 0.03f, leafC, 2);
            UseToon(lb);
            foreach (float y in new[] { 0.35f, lh - 0.35f })
                lb.Box(new Vector3(lw * 0.45f, y, 0), new Vector3(lw * 0.85f, 0.08f, 0.09f), Palette.Iron);
            lb.Sphere(new Vector3(lw - 0.15f, lh * 0.48f, -0.07f), 0.045f, Made.Knob, 5, 8);
            lb.Sphere(new Vector3(lw - 0.15f, lh * 0.48f, 0.07f), 0.045f, Made.Knob, 5, 8);
            // a little round window in the door
            lb.Use(Mat.NightGlow);
            lb.Cylinder(new Vector3(lw * 0.5f, lh * 0.75f, -0.045f), new Vector3(lw * 0.5f, lh * 0.75f, 0.045f), 0.12f, 0.12f, Palette.Glass, 12);
            return lb;
        }

        // ------------------------------------------------------------------ floors

        static MeshBuilder Floors(LotModel m, int level, BuildingMeshes r)
        {
            var b = MeshBuilder.Lent();
            var holes = m.StairHoles(level);
            float y = level == 0 ? Foundation : FloorY(level);
            var tiles = new List<(int X, int Z)>();
            for (int z = 0; z < m.D; z++)
                for (int x = 0; x < m.W; x++)
                {
                    int id = m.RoomAt(level, x, z);
                    if (id == 0 || holes.Contains((x, z))) continue;
                    var room = m.Rooms.GetValueOrDefault(id);
                    if (room == null) continue;
                    if (m.CurveAt(level, x, z) != null) continue;   // (RoundFloor)
                    tiles.Add((x, z));
                    var pat = Styles.FloorPattern(room.FloorStyle);
                    UsePattern(b, pat);
                    var c = WallPaint(room.FloorColor);
                    float x0 = x * T, x1 = (x + 1) * T, z0 = z * T, z1 = (z + 1) * T;
                    b.Quad(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), c, Vector3.Up);
                    UseToon(b);
                    if (level > 0)
                        b.Quad(new Vector3(x0, y - SlabT, z0), new Vector3(x1, y - SlabT, z0), new Vector3(x1, y - SlabT, z1), new Vector3(x0, y - SlabT, z1), Ceiling, Vector3.Down);
                    // sides where the floor ends (the foundation on the ground floor, the stairwell's rim upstairs)
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = x + dx, nz = z + dz;
                        bool open = m.RoomAt(level, nx, nz) == 0 || holes.Contains((nx, nz));
                        if (!open) continue;
                        float ya = level == 0 ? -0.4f : y - SlabT;
                        MadeFor(room);
                        var col = level == 0 ? FoundationC : Made.WoodDark;
                        Vector3 p, q; var n = new Vector3(dx, 0, dz);
                        if (dx == 1) { p = new Vector3(x1, 0, z0); q = new Vector3(x1, 0, z1); }
                        else if (dx == -1) { p = new Vector3(x0, 0, z0); q = new Vector3(x0, 0, z1); }
                        else if (dz == 1) { p = new Vector3(x0, 0, z1); q = new Vector3(x1, 0, z1); }
                        else { p = new Vector3(x0, 0, z0); q = new Vector3(x1, 0, z0); }
                        if (level == 0) UsePattern(b, "stone");
                        b.Quad(p + Vector3.Up * ya, q + Vector3.Up * ya, q + Vector3.Up * y, p + Vector3.Up * y, col, n);
                        UseToon(b);
                    }
                }
            foreach (var rd in m.Rounds) if (rd.Level == level) RoundFloor(b, m, rd, r, holes, y);
            MadeFor(null);
            // collision: rectangles of floor tiles
            if (r != null)
            {
                var set = tiles.ToHashSet();
                while (set.Count > 0)
                {
                    var (sx, sz) = set.OrderBy(t => t.Z).ThenBy(t => t.X).First();
                    int w = 1; while (set.Contains((sx + w, sz))) w++;
                    int d = 1;
                    while (Enumerable.Range(sx, w).All(xx => set.Contains((xx, sz + d)))) d++;
                    for (int zz = sz; zz < sz + d; zz++) for (int xx = sx; xx < sx + w; xx++) set.Remove((xx, zz));
                    float ya = level == 0 ? 0f : y - SlabT;
                    r.Boxes.Add(new BoxShapeSpec { Center = new Vector3((sx + w * 0.5f) * T, (ya + y) * 0.5f, (sz + d * 0.5f) * T), Size = new Vector3(w * T, y - ya, d * T), Level = level });
                }
            }
            return b.IsEmpty ? null : b;
        }

        // ------------------------------------------------------------------ props

        public static Transform3D PropTransform(LotModel m, Prop p)
        {
            var info = PropInfos.Get(p.Id);
            var (w, d) = info != null ? LotModel.Footprint(info, p.Rot) : (1, 1);
            float y = p.Level == 0 && m.RoomAt(0, p.X, p.Z) == 0 ? 0f : FloorY(p.Level);
            var pos = new Vector3((p.X + w * 0.5f) * T, y, (p.Z + d * 0.5f) * T);
            return new Transform3D(new Basis(Vector3.Up, p.Rot * Mathf.Pi * 0.5f), pos);
        }

        static LightSpec LightOf(LotModel m, Prop p) => m.Out.Contains(p.Uid) || PropMeshes.Light(p.Id) is not { } l ? null
            : new LightSpec { Position = PropTransform(m, p) * l.Offset, Color = l.Color, Energy = l.Energy, Range = l.Range, Level = p.Level, Fire = World.Hearths.IsHearth(p.Id) };

        /// <summary>The lights of a lot's furniture, floor by floor, as Begin has them.</summary>
        public static IEnumerable<LightSpec> LightsOf(LotModel m) => m.Props.Where(p => PropInfos.Get(p.Id) != null).OrderBy(p => p.Level).Select(p => LightOf(m, p)).Where(l => l != null);

        /// <summary>A floor's furniture made ready on any thread (null: there is none), for ToMesh on the main one.</summary>
        public static MeshBuilder Refurnish(LotModel m, int level, bool snow)
        {
            PropMeshes.UnderSea = m.Sea;
            try
            {
                var b = Props(m, level, null, snow);
                if (b == null || b.IsEmpty) { b?.Release(); return null; }
                b.PrepareAll();
                b.Release();   // (what PrepareAll made of it stays)
                return b;
            }
            finally { PropMeshes.UnderSea = false; }
        }

        /// <summary>A floor's furniture without one piece (build mode's hand has it: LotNode.HideProp), as Painted.</summary>
        public static BuildingMeshes Furniture(LotModel m, int level, long without, bool snow)
        {
            var r = new BuildingMeshes();
            var lm = new LevelMeshes();
            PropMeshes.UnderSea = m.Sea;
            r.Later(Props(m, level, new BuildingMeshes(), snow, without), x => lm.Props = x);
            PropMeshes.UnderSea = false;
            r.Levels.Add(lm);
            return r.Prepare();
        }

        static MeshBuilder Props(LotModel m, int level, BuildingMeshes r, bool snow, long without = -1)
        {
            var b = MeshBuilder.Lent();
            foreach (var p in m.Props.Where(p => p.Level == level && p.Uid != without))
            {
                var info = PropInfos.Get(p.Id);
                if (info == null) continue;
                var xf = PropTransform(m, p);
                using (b.PushXf(xf))
                {
                    // (snow lies on what stands in the open, not on what a roof is over)
                    PropMeshes.InSnow = snow && m.RoomAt(p.Level, p.X, p.Z) == 0;
                    b.Dark = m.Out.Contains(p.Uid);
                    PropMeshes.Build(b, p.Id, p.Color, (int)(p.Uid & 0x7fffffff));
                    b.Dark = PropMeshes.InSnow = false;
                    UseToon(b);
                }
                if (r == null) continue;
                var (w, d) = LotModel.Footprint(info, p.Rot);
                if (info.Ladder)
                {
                    // climbed, not walked: no collision, but a ladder for World/Ladders.cs when it leads somewhere
                    if (m.LadderExit(p) is (int X, int Z) exit)
                    {
                        var (lx, lz) = HomeNav.LadderStand(p, false);
                        var (hx, hz) = HomeNav.LadderStand(p, true);
                        var (fx, fz) = LotModel.PropFront(p);
                        // (stepping off: far enough onto the next tile to stand clear of the hatch)
                        var off = new Vector3(exit.X - p.X, 0, exit.Z - p.Z) * (T * 0.5f + 0.5f);
                        r.Ladders.Add(new LadderSpec
                        {
                            Foot = new Vector3(lx, FloorY(level), lz), Top = new Vector3(hx, FloorY(level + 1), hz),
                            Exit = new Vector3((p.X + 0.5f) * T, FloorY(level + 1), (p.Z + 0.5f) * T) + off,
                            // the climber faces the prop's back
                            Yaw = Mathf.Atan2(fx, fz), Level = level, PropUid = p.Uid,
                        });
                    }
                }
                else if (info.Stairs)
                {
                    // a ramp from the front (low) to the back (top, one storey up)
                    float len = info.D * T, rise = StoryH;
                    var fwd = xf.Basis * Vector3.Back;      // toward the prop's back
                    var start = xf.Origin - fwd * (len * 0.5f);
                    var end = xf.Origin + fwd * (len * 0.5f) + Vector3.Up * rise;
                    var dir = (end - start);
                    float l = dir.Length();
                    var z = dir / l;
                    var x = xf.Basis * Vector3.Right;
                    var y = z.Cross(x).Normalized();
                    if (y.Y < 0) { y = -y; x = -x; }
                    r.Boxes.Add(new BoxShapeSpec { Center = (start + end) * 0.5f - y * 0.15f, Size = new Vector3(info.W * T - 0.1f, 0.3f, l), Basis = new Basis(x, y, z), Level = level });
                }
                else if (Seating.Body(p.Id) is { } seat)
                {
                    // a seat: its own size (room to stand in front of it and sit down: World/Seats.cs)
                    r.Boxes.Add(new BoxShapeSpec { Center = xf.Origin + Vector3.Up * (seat.H * 0.5f), Size = new Vector3(seat.W, seat.H, seat.D), Basis = xf.Basis, Level = level, Layer = World.Terrain.LayerProp });
                }
                else if (info.Solid && !info.Flat)
                {
                    var c = xf.Origin + Vector3.Up * (info.Height * 0.5f);
                    r.Boxes.Add(new BoxShapeSpec { Center = c, Size = new Vector3(w * T - 0.25f, info.Height, d * T - 0.25f), Level = level, Layer = World.Terrain.LayerProp });
                }
                if (LightOf(m, p) is LightSpec light) r.Lights.Add(light);
            }
            if (level == 0) Fences(b, m, r);
            return b.IsEmpty ? null : b;
        }

        // ------------------------------------------------------------------ roofs

        static MeshBuilder Roofs(LotModel m, int level, bool snow)
        {
            if (m.Rock) return RockTop(m, level);
            var rects = m.RoofRects(level);
            var rounds = m.RoofRounds(level);
            if (rects.Count == 0 && rounds.Count == 0) return null;
            var b = MeshBuilder.Lent();
            // chimneys (part of the roof, so they hide with it in build mode) above fireplaces, stoves, ovens and forges standing on the top floor under a roof
            foreach (var p in m.Props.Where(p => p.Level == level && p.Id is "fireplace" or "stove" or "bread_oven" or "forge"))
            {
                if (m.RoomAt(level + 1, p.X, p.Z) != 0) continue;
                var xf = PropTransform(m, p);
                var info = PropInfos.Get(p.Id);
                var back = xf.Basis * Vector3.Back;
                // (from the top of this floor's walls: the prop's own height is its floor's, so it is not added to that)
                var basePos = xf.Origin + back * (info.D * T * 0.5f);
                basePos.Y = FloorY(level + 1) + Foundation;
                float roofH = 0;
                foreach (var rc in m.RoofRects(level)) roofH = Math.Max(roofH, Math.Min(rc.W, rc.D) * T * 0.5f * RoofPitch);
                // (in a tower: as high as its cone is there)
                foreach (var rd in rounds)
                    if (!m.RoundRoofCovers(rd, p.X, p.Z)) continue;
                    // (in an igloo: as high as its dome is there)
                    else if (m.IsIgloo(rd)) roofH = Math.Max(0f, IglooHeightAt(rd, basePos) - FloorY(level + 1));
                    else roofH = (IsShell(m, rd) ? ShellRise(rd) : ConeRise(rd)) * Math.Max(0f, 1f - new Vector2(basePos.X - rd.Cx * T, basePos.Z - rd.Cz * T).Length() / (rd.R * T));
                if (m.RoofShape == "flat") roofH = 0.6f;
                if (m.Sea || (m.RoofMaterial == Styles.Shells && m.RoofShape != "flat")) Sponge(b, basePos - Vector3.Up * 0.4f, roofH + RoofTh + 1.15f);
                else Chimney(b, basePos - Vector3.Up * 0.4f, roofH + RoofTh + 1.25f, snow);
            }
            UseToon(b);
            float yb = FloorY(level + 1);
            var col = RoofPaint(m.RoofColor);
            foreach (var rc in rects)
            {
                // the outside look of the room under this rectangle (for gable ends)
                int rid = m.RoomAt(level, rc.X + rc.W / 2, rc.Z + rc.D / 2);
                var room = m.Rooms.GetValueOrDefault(rid) ?? m.Rooms.Values.FirstOrDefault();
                MadeFor(room);
                // (dormers only on a roof with nothing higher beside it, and away from its chimneys)
                roofOf = Rich && m.RoofShape != "flat" && !m.Sea ? RoofPlace(m, level, rc, rects) : default;
                switch (m.RoofShape)
                {
                    case "flat": FlatRoof(b, m, rc, yb, room); break;
                    case "hip": PitchedRoof(b, m, rc, yb, col, room, hip: true, snow); break;
                    default: PitchedRoof(b, m, rc, yb, col, room, hip: false, snow); break;
                }
            }
            roofOf = default;
            foreach (var rd in rounds)
            {
                if (m.IsIgloo(rd)) IglooTop(b, m, rd);
                else if (m.RoofShape == "flat") FlatRound(b, m, rd, yb, m.Rooms.GetValueOrDefault(m.RoomOf(rd)));
                else if (IsShell(m, rd)) ShellRoof(b, rd, yb, col, snow);
                else ConeRoof(b, m, rd, yb, col, snow);
            }
            MadeFor(null);
            return b;
        }

        /// <summary>What the roof being built has room for: dormers (none within a metre of the x in Off), a weathercock.</summary>
        readonly record struct RoofRoom(bool Dormers, bool Cock, float[] Off);
        [ThreadStatic] static RoofRoom roofOf;

        static RoofRoom RoofPlace(LotModel m, int level, Rect rc, List<Rect> rects)
        {
            bool free = true;
            for (int z = rc.Z - 2; z < rc.Z + rc.D + 2; z++)
                for (int x = rc.X - 2; x < rc.X + rc.W + 2; x++)
                    if (level + 1 < LotModel.MaxLevels && m.RoomAt(level + 1, x, z) != 0) free = false;
            var off = m.Props.Where(p => p.Level == level && p.Id is "fireplace" or "stove" or "bread_oven" or "forge").Select(p => PropTransform(m, p).Origin.X).ToArray();
            bool largest = rects.All(o => o.W * o.D <= rc.W * rc.D) && rects.First(o => o.W * o.D == rc.W * rc.D).Equals(rc);
            int seed = m.W * 7 + m.D * 13 + rc.X * 3 + rc.W * 5;
            return new RoofRoom(free && H(seed, 1) < 0.7f, free && largest && H(seed, 2) < 0.4f, off);
        }

        static void FlatRoof(MeshBuilder b, LotModel m, Rect rc, float yb, Room room)
        {
            float x0 = rc.X * T, x1 = (rc.X + rc.W) * T, z0 = rc.Z * T, z1 = (rc.Z + rc.D) * T;
            UsePattern(b, "stone");
            b.Box(new Vector3((x0 + x1) * 0.5f, yb + 0.06f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 + 0.1f, 0.12f, z1 - z0 + 0.1f), Palette.Stone.Lightened(0.1f));
            // a parapet with crenellations
            var c = WallPaint(room?.WallColor ?? 9);
            string pat = Styles.WallPattern(room?.WallStyle ?? "stone");
            UsePattern(b, pat);
            float h = 0.5f, t = 0.24f;
            b.Box(new Vector3((x0 + x1) * 0.5f, yb + h * 0.5f, z0 + t * 0.5f), new Vector3(x1 - x0, h, t), c);
            b.Box(new Vector3((x0 + x1) * 0.5f, yb + h * 0.5f, z1 - t * 0.5f), new Vector3(x1 - x0, h, t), c);
            b.Box(new Vector3(x0 + t * 0.5f, yb + h * 0.5f, (z0 + z1) * 0.5f), new Vector3(t, h, z1 - z0), c);
            b.Box(new Vector3(x1 - t * 0.5f, yb + h * 0.5f, (z0 + z1) * 0.5f), new Vector3(t, h, z1 - z0), c);
            for (float x = x0; x < x1 - 0.1f; x += T * 0.5f)
            {
                b.Box(new Vector3(x + 0.2f, yb + h + 0.15f, z0 + t * 0.5f), new Vector3(0.36f, 0.3f, t), c);
                b.Box(new Vector3(x + 0.2f, yb + h + 0.15f, z1 - t * 0.5f), new Vector3(0.36f, 0.3f, t), c);
            }
            for (float z = z0; z < z1 - 0.1f; z += T * 0.5f)
            {
                b.Box(new Vector3(x0 + t * 0.5f, yb + h + 0.15f, z + 0.2f), new Vector3(t, 0.3f, 0.36f), c);
                b.Box(new Vector3(x1 - t * 0.5f, yb + h + 0.15f, z + 0.2f), new Vector3(t, 0.3f, 0.36f), c);
            }
            UseToon(b);
        }
    }
}
