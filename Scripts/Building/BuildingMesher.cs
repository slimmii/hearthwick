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
    }

    public sealed class BuildingMeshes
    {
        public readonly List<LevelMeshes> Levels = new();
        public readonly List<BoxShapeSpec> Boxes = new();
        public readonly List<DoorLeaf> Doors = new();
        public readonly List<LightSpec> Lights = new();
        /// <summary>What the fences block (on the prop layer: the camera looks over them).</summary>
        public readonly List<BoxShapeSpec> FenceBoxes = new();
        public readonly List<GateLeaf> Gates = new();
    }

    public static partial class BuildingMesher
    {
        const float T = Tile;
        const float E = 0.004f;   // skin offset

        static readonly Color Beam = Palette.WoodDark;
        static readonly Color FoundationC = Palette.Hex("#9c968c");
        static readonly Color Ceiling = Palette.Hex("#efe3c8");

        public static BuildingMeshes Build(LotModel m)
        {
            var r = new BuildingMeshes();
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var lm = new LevelMeshes();
                if (m.HasAnyRoom(l) || m.Props.Any(p => p.Level == l) || (l == 0 && m.Fences.Count > 0))
                {
                    lm.Walls = Walls(m, l, cut: false, r);
                    lm.WallsCut = Walls(m, l, cut: true, null);
                    lm.Floor = Floors(m, l, r);
                    lm.Props = Props(m, l, r);
                    lm.Roof = Roofs(m, l);
                }
                r.Levels.Add(lm);
            }
            return r;
        }

        // ------------------------------------------------------------------ helpers

        static Color WallPaint(int i) => Palette.WallPaint[((i % Palette.WallPaint.Length) + Palette.WallPaint.Length) % Palette.WallPaint.Length];
        static Color RoofPaint(int i) => Palette.RoofPaint[((i % Palette.RoofPaint.Length) + Palette.RoofPaint.Length) % Palette.RoofPaint.Length];
        static Color Fabric(int i) => Palette.Fabric[((i % Palette.Fabric.Length) + Palette.Fabric.Length) % Palette.Fabric.Length];

        static void UsePattern(MeshBuilder b, string pattern)
        {
            b.Use(Mat.Pattern(pattern));
            b.UvScale = ProcTex.Metres(pattern);
        }

        static void UseToon(MeshBuilder b) { b.Use(Mat.Toon); b.UvScale = 1f; }

        /// <summary>Start point (lot-local xz at y=0), direction along the edge and normal (side A -> side B).</summary>
        static (Vector3 P0, Vector3 U, Vector3 N) Frame(Edge e) => e.Vertical
            ? (new Vector3(e.X * T, 0, e.Z * T), Vector3.Back, Vector3.Right)
            : (new Vector3(e.X * T, 0, e.Z * T), Vector3.Right, Vector3.Back);

        /// <summary>An axis-aligned box along an edge: along-range [s0, s1], heights [ya, yb], across-range [n0, n1] (0 = the wall's centre line).</summary>
        static void EdgeBox(MeshBuilder b, Edge e, float s0, float s1, float ya, float yb, float n0, float n1, Color c, bool bottom = true)
        {
            if (s1 - s0 < 0.001f || yb - ya < 0.001f) return;
            var (p0, u, n) = Frame(e);
            var center = p0 + u * ((s0 + s1) * 0.5f) + n * ((n0 + n1) * 0.5f) + Vector3.Up * ((ya + yb) * 0.5f);
            var size = (u * (s1 - s0)).Abs() + (n * (n1 - n0)).Abs() + Vector3.Up * (yb - ya);
            b.Box(center, size, c, bottom);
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

        static ArrayMesh Walls(LotModel m, int level, bool cut, BuildingMeshes r)
        {
            var b = new MeshBuilder();
            float y0 = level == 0 ? Foundation : FloorY(level);
            float yTop = FloorY(level + 1);
            float y1 = cut ? y0 + 0.95f : yTop;
            foreach (var rd in m.Rounds) if (rd.Level == level) RoundWalls(b, m, rd, cut, r, y0, y1);
            foreach (var e in m.Walls(level))
            {
                if (m.ArcCovers(e)) continue;   // (a round room's wall is its circle)
                var (ra, rb) = m.Sides(e);
                var roomA = ra != 0 ? m.Rooms.GetValueOrDefault(ra) : null;
                var roomB = rb != 0 ? m.Rooms.GetValueOrDefault(rb) : null;
                bool exterior = ra == 0 || rb == 0;
                var inner = roomA ?? roomB;            // the room whose outside look this wall has (exterior walls)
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

                // the core colour
                string pattern = "plaster";
                Color core;
                if (exterior) { pattern = Styles.WallPattern(inner.WallStyle); core = WallPaint(inner.WallColor); }
                else core = WallPaint(roomA.InteriorColor);

                m.Openings.TryGetValue(e, out var op);
                // the solid pieces of this edge: (s0, s1, ya, yb)
                var pieces = new List<(float S0, float S1, float Ya, float Yb)>();
                if (op == null) pieces.Add((s0, s1, y0, y1));
                else
                {
                    float w = op.Kind == "door" ? DoorW : WindowW;
                    float a = (T - w) * 0.5f, d = T - a;
                    pieces.Add((s0, a, y0, y1));
                    pieces.Add((d, s1, y0, y1));
                    if (op.Kind == "door") { if (y1 > y0 + DoorH) pieces.Add((a, d, y0 + DoorH, y1)); }
                    else
                    {
                        pieces.Add((a, d, y0, Math.Min(y1, y0 + WindowSill)));
                        if (y1 > y0 + WindowTop) pieces.Add((a, d, y0 + WindowTop, y1));
                    }
                }
                if (exterior) UsePattern(b, pattern); else UseToon(b);
                foreach (var pc in pieces)
                {
                    EdgeBox(b, e, pc.S0, pc.S1, pc.Ya, pc.Yb, -h, h, core, bottom: false);
                    if (r != null) r.Boxes.Add(EdgeShape(e, pc.S0, pc.S1, pc.Ya, pc.Yb, -h, h));
                }
                // glass in windows blocks walking through
                if (r != null && op != null && op.Kind == "window")
                    r.Boxes.Add(EdgeShape(e, (T - WindowW) * 0.5f, (T + WindowW) * 0.5f, y0 + WindowSill, y0 + WindowTop, -0.05f, 0.05f));

                // interior skins on each room side
                UseToon(b);
                foreach (int side in new[] { -1, 1 })
                {
                    var room = side < 0 ? roomA : roomB;
                    if (room == null) continue;
                    if (!exterior && side < 0) continue;      // the core already has side A's interior colour
                    var c = WallPaint(room.InteriorColor);
                    // inside a room the skin stops at the perpendicular walls' faces
                    float k0 = perp0 ? h : 0, k1 = perp1 ? T - h : T;
                    foreach (var pc in pieces)
                    {
                        float a = Math.Max(pc.S0, k0), d = Math.Min(pc.S1, k1);
                        Skin(b, e, side, a, d, pc.Ya, pc.Yb, c);
                    }
                    // a skirting board
                    float bt = Math.Min(0.14f, y1 - y0);
                    foreach (var pc in pieces.Where(p => p.Ya <= y0 + 0.01f))
                        EdgeBox(b, e, Math.Max(pc.S0, k0), Math.Min(pc.S1, k1), y0, y0 + bt, side > 0 ? h : -h - 0.04f, side > 0 ? h + 0.04f : -h, Palette.Wood);
                }

                // timber framing outside
                if (exterior && Styles.WallTimber(inner.WallStyle))
                {
                    float o0 = outsideSide > 0 ? h : -h - 0.05f, o1 = outsideSide > 0 ? h + 0.05f : -h;
                    bool stone = inner.WallStyle == "stone_timber";
                    float beamBottom = stone ? y0 + 1.0f : y0;
                    if (!(stone && level == 0)) EdgeBox(b, e, s0, s1, beamBottom, Math.Min(y1, beamBottom + 0.16f), o0, o1, Beam);
                    if (!cut) EdgeBox(b, e, s0, s1, y1 - 0.16f, y1, o0, o1, Beam);
                    // posts at both ends
                    float pw = 0.16f;
                    float postBottom = stone && level == 0 ? y0 + 1.0f : y0;
                    if (!(stone && level == 0))
                    {
                        EdgeBox(b, e, s0, s0 + pw, postBottom, y1, o0, o1, Beam);
                        EdgeBox(b, e, s1 - pw, s1, postBottom, y1, o0, o1, Beam);
                    }
                    // a diagonal brace on plain walls
                    if (op == null && !cut && !(stone && level == 0))
                    {
                        var (p0, u, n) = Frame(e);
                        float off = (o0 + o1) * 0.5f;
                        bool flip = ((e.X + e.Z) & 1) == 0;
                        var a = p0 + u * (flip ? s0 + pw : s1 - pw) + n * off + Vector3.Up * (y0 + 0.16f);
                        var d = p0 + u * (flip ? s1 - pw : s0 + pw) + n * off + Vector3.Up * (y1 - 0.16f);
                        b.Beam(a, d, 0.14f, 0.05f, Beam);
                    }
                    if (op != null && op.Kind == "window")
                    {
                        float a = (T - WindowW) * 0.5f - 0.12f, d = T - a;
                        EdgeBox(b, e, a, a + 0.12f, y0, y1, o0, o1, Beam);
                        EdgeBox(b, e, d - 0.12f, d, y0, y1, o0, o1, Beam);
                    }
                }

                // door and window frames
                if (op != null) Opening(b, m, e, op, y0, y1, outsideSide, roomA, roomB, r, cut);
            }
            return b.IsEmpty ? null : b.ToMesh();
        }

        /// <summary>How far frames, sills and lintels reach past the edges of the hole in the wall, so none of their faces lies
        /// in the plane of the wall's own faces there (two faces in one plane flicker as the camera moves).</summary>
        const float Lap = 0.02f;

        static void Opening(MeshBuilder b, LotModel m, Edge e, Opening op, float y0, float y1, int outsideSide, Room roomA, Room roomB, BuildingMeshes r, bool cut)
        {
            UseToon(b);
            float h = WallT * 0.5f;
            var frame = Palette.Wood;
            if (op.Kind == "door")
            {
                float a = (T - DoorW) * 0.5f, d = T - a;
                float top = Math.Min(y1, y0 + DoorH);
                EdgeBox(b, e, a - 0.1f, a + Lap, y0, top, -h - 0.04f, h + 0.04f, frame);
                EdgeBox(b, e, d - Lap, d + 0.1f, y0, top, -h - 0.04f, h + 0.04f, frame);
                // (it stands a little proud of the timber posts, whose faces are 0.05 m out)
                if (!cut) EdgeBox(b, e, a - 0.12f, d + 0.12f, y0 + DoorH - Lap, y0 + DoorH + 0.14f, -h - 0.065f, h + 0.065f, frame);
                // threshold
                EdgeBox(b, e, a, d, y0 - 0.02f, y0 + 0.03f, -h, h, Palette.WoodDark);
                if (r != null)
                {
                    // the leaf: hinged at s = a, swings toward the room (side B if there is one, else A)
                    var (p0, u, n) = Frame(e);
                    var hingePos = p0 + u * a + Vector3.Up * (y0 + 0.01f);
                    var basis = new Basis(u, Vector3.Up, u.Cross(Vector3.Up));
                    int roomSide = roomB != null ? 1 : -1;
                    r.Doors.Add(new DoorLeaf
                    {
                        Hinge = new Transform3D(basis, hingePos), Mesh = DoorLeafMesh(op),
                        OpenSign = roomSide * (e.Vertical ? 1 : -1), Center = p0 + u * (T * 0.5f) + Vector3.Up * (y0 + 1f), Level = e.Level,
                    });
                }
                // a step up to the ground floor from outside
                if (e.Level == 0 && outsideSide != 0 && r != null)
                {
                    var (p0, u, n) = Frame(e);
                    float side = outsideSide;
                    EdgeBox(b, e, a - 0.1f, d + 0.1f, 0f, Foundation * 0.5f, side > 0 ? h : -h - 0.75f, side > 0 ? h + 0.75f : -h, FoundationC);
                    EdgeBox(b, e, a - 0.05f, d + 0.05f, 0f, Foundation, side > 0 ? h : -h - 0.38f, side > 0 ? h + 0.38f : -h, FoundationC);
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
            else
            {
                float a = (T - WindowW) * 0.5f, d = T - a;
                float sill = y0 + WindowSill, top = y0 + WindowTop;
                if (y1 <= sill + 0.05f) return;
                float vt = Math.Min(top, y1);
                EdgeBox(b, e, a - 0.08f, a + Lap, sill, vt, -h - 0.03f, h + 0.03f, frame);
                EdgeBox(b, e, d - Lap, d + 0.08f, sill, vt, -h - 0.03f, h + 0.03f, frame);
                // (a hair wider than the timber posts beside the window, which end 0.12 m out)
                EdgeBox(b, e, a - 0.13f, d + 0.13f, sill - 0.08f, sill + Lap, -h - 0.1f, h + 0.1f, frame);
                if (vt >= top) EdgeBox(b, e, a - 0.1f, d + 0.1f, top - Lap, top + 0.1f, -h - 0.04f, h + 0.04f, frame);
                // glass and the cross
                b.Use(Mat.NightGlow);
                EdgeBox(b, e, a, d, sill, vt, -0.02f, 0.02f, Palette.Hex("#bfe3f0"));
                UseToon(b);
                EdgeBox(b, e, T * 0.5f - 0.03f, T * 0.5f + 0.03f, sill, vt, -0.05f, 0.05f, frame);
                if (vt >= top) EdgeBox(b, e, a, d, (sill + top) * 0.5f - 0.03f, (sill + top) * 0.5f + 0.03f, -0.05f, 0.05f, frame);
                if (op.Style != "plain" && outsideSide != 0 && !cut)
                {
                    // shutters folded open against the outside wall, and a flower box
                    var sc = op.Color >= 0 ? Fabric(op.Color) : Palette.Hex("#3fa7b8");
                    float o0 = outsideSide > 0 ? h + 0.02f : -h - 0.07f, o1 = outsideSide > 0 ? h + 0.07f : -h - 0.02f;
                    float sw = WindowW * 0.5f;
                    EdgeBox(b, e, a - 0.1f - sw, a - 0.1f, sill + Lap + 0.02f, vt - 0.02f, o0, o1, sc);
                    EdgeBox(b, e, d + 0.1f, d + 0.1f + sw, sill + Lap + 0.02f, vt - 0.02f, o0, o1, sc);
                    float f0 = outsideSide > 0 ? h + 0.02f : -h - 0.3f, f1 = outsideSide > 0 ? h + 0.3f : -h - 0.02f;
                    EdgeBox(b, e, a - 0.05f, d + 0.05f, sill - 0.3f, sill - 0.08f, f0, f1, Palette.Wood);
                    var (p0, u, n) = Frame(e);
                    var rnd = new Random(e.X * 31 + e.Z * 17 + e.Level);
                    var flowerCols = new[] { Palette.Hex("#f3a6b8"), Palette.Hex("#d9553f"), Palette.Hex("#f2c14e"), Palette.Hex("#fbf7ee"), Palette.Hex("#8a5ac9") };
                    float fo = (f0 + f1) * 0.5f;
                    for (int i = 0; i < 4; i++)
                    {
                        var pos = p0 + u * (a + 0.08f + i * (WindowW - 0.16f) / 3f) + n * fo + Vector3.Up * (sill - 0.05f);
                        b.Sphere(pos, 0.1f, Palette.Leaf, 5, 8);
                        b.Sphere(pos + Vector3.Up * 0.08f, 0.065f, flowerCols[rnd.Next(flowerCols.Length)], 4, 8);
                    }
                }
            }
        }

        /// <summary>A door leaf: it extends along +x from its hinge, its foot at y 0.</summary>
        static ArrayMesh DoorLeafMesh(Opening op)
        {
            var lb = new MeshBuilder();
            var leafC = op.Color >= 0 ? Fabric(op.Color) : Palette.Wood;
            float lw = DoorW, lh = DoorH - 0.02f;
            UsePattern(lb, "planks");
            lb.RoundBox(new Vector3(lw * 0.5f, lh * 0.5f, 0), new Vector3(lw - 0.02f, lh, 0.07f), 0.03f, leafC, 2);
            UseToon(lb);
            foreach (float y in new[] { 0.35f, lh - 0.35f })
                lb.Box(new Vector3(lw * 0.45f, y, 0), new Vector3(lw * 0.85f, 0.08f, 0.09f), Palette.Iron);
            lb.Sphere(new Vector3(lw - 0.15f, lh * 0.48f, -0.07f), 0.045f, Palette.Gold, 5, 8);
            lb.Sphere(new Vector3(lw - 0.15f, lh * 0.48f, 0.07f), 0.045f, Palette.Gold, 5, 8);
            // a little round window in the door
            lb.Use(Mat.NightGlow);
            lb.Cylinder(new Vector3(lw * 0.5f, lh * 0.75f, -0.045f), new Vector3(lw * 0.5f, lh * 0.75f, 0.045f), 0.12f, 0.12f, Palette.Glass, 12);
            return lb.ToMesh();
        }

        // ------------------------------------------------------------------ floors

        static ArrayMesh Floors(LotModel m, int level, BuildingMeshes r)
        {
            var b = new MeshBuilder();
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
                        var col = level == 0 ? FoundationC : Palette.WoodDark;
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
            return b.IsEmpty ? null : b.ToMesh();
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

        static ArrayMesh Props(LotModel m, int level, BuildingMeshes r)
        {
            var b = new MeshBuilder();
            foreach (var p in m.Props.Where(p => p.Level == level))
            {
                var info = PropInfos.Get(p.Id);
                if (info == null) continue;
                var xf = PropTransform(m, p);
                using (b.PushXf(xf))
                {
                    PropMeshes.Build(b, p.Id, p.Color, (int)(p.Uid & 0x7fffffff));
                    UseToon(b);
                }
                if (r == null) continue;
                var (w, d) = LotModel.Footprint(info, p.Rot);
                if (info.Stairs)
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
                else if (info.Solid && !info.Flat)
                {
                    var c = xf.Origin + Vector3.Up * (info.Height * 0.5f);
                    r.Boxes.Add(new BoxShapeSpec { Center = c, Size = new Vector3(w * T - 0.25f, info.Height, d * T - 0.25f), Level = level, Layer = World.Terrain.LayerProp });
                }
                var light = PropMeshes.Light(p.Id);
                if (light != null)
                    r.Lights.Add(new LightSpec { Position = xf * light.Offset, Color = light.Color, Energy = light.Energy, Range = light.Range, Level = level });
            }
            if (level == 0) Fences(b, m, r);
            return b.IsEmpty ? null : b.ToMesh();
        }

        // ------------------------------------------------------------------ roofs

        static ArrayMesh Roofs(LotModel m, int level)
        {
            var rects = m.RoofRects(level);
            var rounds = m.RoofRounds(level);
            if (rects.Count == 0 && rounds.Count == 0) return null;
            var b = new MeshBuilder();
            // chimneys (part of the roof, so they hide with it in build mode) above fireplaces, stoves, ovens and forges standing on the top floor under a roof
            foreach (var p in m.Props.Where(p => p.Level == level && p.Id is "fireplace" or "stove" or "bread_oven" or "forge"))
            {
                if (m.RoomAt(level + 1, p.X, p.Z) != 0) continue;
                var xf = PropTransform(m, p);
                var info = PropInfos.Get(p.Id);
                var back = xf.Basis * Vector3.Back;
                var basePos = xf.Origin + back * (info.D * T * 0.5f) + Vector3.Up * FloorY(level + 1);
                float roofH = 0;
                foreach (var rc in m.RoofRects(level)) roofH = Math.Max(roofH, Math.Min(rc.W, rc.D) * T * 0.5f * RoofPitch);
                // (in a tower: as high as its cone is there)
                foreach (var rd in rounds)
                    if (m.RoundRoofCovers(rd, p.X, p.Z)) roofH = ConeRise(rd) * Math.Max(0f, 1f - new Vector2(basePos.X - rd.Cx * T, basePos.Z - rd.Cz * T).Length() / (rd.R * T));
                if (m.RoofShape == "flat") roofH = 0.6f;
                float top = roofH + 0.9f;
                UsePattern(b, "stone");
                b.RoundBox(basePos + Vector3.Up * (top * 0.5f - 0.3f), new Vector3(0.6f, top + 0.6f, 0.6f), 0.05f, Palette.Stone, 2);
                UseToon(b);
                b.RoundBox(basePos + Vector3.Up * (top - 0.25f), new Vector3(0.75f, 0.14f, 0.75f), 0.04f, Palette.StoneDark, 2);
            }
            UseToon(b);
            float yb = FloorY(level + 1);
            var col = RoofPaint(m.RoofColor);
            foreach (var rc in rects)
            {
                // the outside look of the room under this rectangle (for gable ends)
                int rid = m.RoomAt(level, rc.X + rc.W / 2, rc.Z + rc.D / 2);
                var room = m.Rooms.GetValueOrDefault(rid) ?? m.Rooms.Values.FirstOrDefault();
                switch (m.RoofShape)
                {
                    case "flat": FlatRoof(b, m, rc, yb, room); break;
                    case "hip": PitchedRoof(b, m, rc, yb, col, room, hip: true); break;
                    default: PitchedRoof(b, m, rc, yb, col, room, hip: false); break;
                }
            }
            foreach (var rd in rounds)
            {
                if (m.RoofShape == "flat") FlatRound(b, m, rd, yb, m.Rooms.GetValueOrDefault(m.RoomOf(rd)));
                else ConeRoof(b, m, rd, yb, col);
            }
            return b.ToMesh();
        }

        /// <summary>A gable or hipped roof over a rectangle. Built in a frame where the ridge runs along local x.</summary>
        static void PitchedRoof(MeshBuilder b, LotModel m, Rect rc, float yb, Color col, Room room, bool hip)
        {
            float wx = rc.W * T, wz = rc.D * T;
            bool alongX = wx >= wz;
            float len = alongX ? wx : wz, span = alongX ? wz : wx;
            var center = new Vector3((rc.X + rc.W * 0.5f) * T, yb, (rc.Z + rc.D * 0.5f) * T);
            var basis = alongX ? Basis.Identity : new Basis(Vector3.Up, Mathf.Pi * 0.5f);
            float o = RoofOverhang;
            float half = span * 0.5f;
            float rh = half * RoofPitch;
            float eaveY = -o * RoofPitch;
            float L = len * 0.5f + o, S = half + o;
            float th = 0.14f;
            string mat = m.RoofMaterial;
            using (b.PushXf(new Transform3D(basis, center)))
            {
                var up = Vector3.Up * th;
                float hipIn = hip ? Math.Min(S, L) : 0f;
                // ridge points
                var r0 = new Vector3(-L + hipIn, rh, 0);
                var r1 = new Vector3(L - hipIn, rh, 0);
                if (hip && r0.X > r1.X) { r0.X = 0; r1.X = 0; }
                // the two long slopes (front z<0 and back z>0)
                foreach (int side in new[] { -1, 1 })
                {
                    var e0 = new Vector3(-L, eaveY, side * S);
                    var e1 = new Vector3(L, eaveY, side * S);
                    var n = new Vector3(0, S, side * (rh - eaveY)).Normalized();
                    UsePattern(b, mat);
                    b.Quad(e0 + up, e1 + up, r1 + up, r0 + up, col, n, RoofUv(e0, e1, r1, r0));
                    UseToon(b);
                    b.Quad(e0, e1, r1, r0, Palette.Wood.Darkened(0.1f), -n);
                    // fascia along the eave
                    b.Quad(e0, e1, e1 + up, e0 + up, Palette.WoodDark, new Vector3(0, 0, side));
                }
                if (hip)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        var a = new Vector3(side * L, eaveY, -S);
                        var d = new Vector3(side * L, eaveY, S);
                        var rp = side < 0 ? r0 : r1;
                        var n = new Vector3(side * (rh - eaveY), Math.Abs(rp.X - side * L), 0).Normalized();
                        UsePattern(b, mat);
                        b.Triangle(a + up, d + up, rp + up, col, n);
                        UseToon(b);
                        b.Triangle(a, d, rp, Palette.Wood.Darkened(0.1f), -n);
                    }
                }
                else
                {
                    // gable ends: wall material triangles in the wall plane, and the roof's edge boards
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = side * len * 0.5f;
                        var pattern = Styles.WallPattern(room?.WallStyle ?? "plaster");
                        var wc = WallPaint(room?.WallColor ?? 0);
                        UsePattern(b, pattern == "stone" && room?.WallStyle == "stone_timber" ? "plaster" : pattern);
                        var a = new Vector3(x, 0, -half);
                        var d = new Vector3(x, 0, half);
                        var t = new Vector3(x, rh - 0.02f, 0);
                        b.Triangle(a, d, t, room?.WallStyle == "stone_timber" ? WallPaint(0) : wc, new Vector3(side, 0, 0));
                        UseToon(b);
                        b.Triangle(a, d, t, WallPaint(room?.InteriorColor ?? 1), new Vector3(-side, 0, 0));
                        if (room != null && Styles.WallTimber(room.WallStyle))
                        {
                            var off = new Vector3(side * 0.03f, 0, 0);
                            b.Beam(a + off + Vector3.Up * 0.08f, d + off + Vector3.Up * 0.08f, 0.05f, 0.16f, Beam);
                            b.Beam(new Vector3(x, 0, 0) + off, t + off, 0.16f, 0.05f, Beam);
                            b.Beam(a + off, t + off, 0.14f, 0.05f, Beam);
                            b.Beam(d + off, t + off, 0.14f, 0.05f, Beam);
                        }
                        // barge boards along the sloped edges of the roof
                        var xo = side * L;
                        b.Beam(new Vector3(xo, eaveY + th * 0.5f, -S), new Vector3(xo, rh + th * 0.5f, 0), 0.08f, 0.2f, Palette.WoodDark);
                        b.Beam(new Vector3(xo, eaveY + th * 0.5f, S), new Vector3(xo, rh + th * 0.5f, 0), 0.08f, 0.2f, Palette.WoodDark);
                        // the gable's underside closing the overhang
                        b.Quad(new Vector3(xo, eaveY, -S), new Vector3(xo, rh, 0), new Vector3(xo, rh + th, 0), new Vector3(xo, eaveY + th, -S), Palette.WoodDark, new Vector3(side, 0, 0));
                        b.Quad(new Vector3(xo, eaveY, S), new Vector3(xo, rh, 0), new Vector3(xo, rh + th, 0), new Vector3(xo, eaveY + th, S), Palette.WoodDark, new Vector3(side, 0, 0));
                    }
                }
                // a rounded ridge cap
                if ((r1 - r0).Length() > 0.05f)
                    b.Cylinder(r0 + up * 0.9f + new Vector3(hip ? 0 : -0.05f, 0, 0), r1 + up * 0.9f + new Vector3(hip ? 0 : 0.05f, 0, 0), 0.12f, 0.12f, col.Darkened(0.2f), 10);
                else b.Sphere(r0 + up, 0.16f, col.Darkened(0.2f), 6, 10);
                // a little finial on hipped roofs
                if (hip) { b.Cylinder(r0 + up, r0 + up + Vector3.Up * 0.45f, 0.05f, 0.03f, Palette.Gold.Darkened(0.2f), 6); b.Sphere(r0 + up + Vector3.Up * 0.5f, 0.08f, Palette.Gold, 5, 8); }
            }
            UseToon(b);
        }

        static Vector2[] RoofUv(Vector3 e0, Vector3 e1, Vector3 r1, Vector3 r0)
        {
            // rows of tiles parallel to the eave: u along the eave, v up the slope (metres / pattern size)
            float s = ProcTex.Metres("rooftiles");
            float slope = new Vector2(e0.Z - r0.Z, e0.Y - r0.Y).Length();
            return new[] { new Vector2(e0.X / s, slope / s), new Vector2(e1.X / s, slope / s), new Vector2(r1.X / s, 0), new Vector2(r0.X / s, 0) };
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
