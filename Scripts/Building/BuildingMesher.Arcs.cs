// Round rooms (LotModel.Rounds): the wall is a circle around the room's centre (on the quarters that are still round), built slot by slot like the straight
// walls are built edge by edge (the same pieces around doors and windows, skins, skirting, timber framing, frames), but
// bent: every box is an ArcBox, given by angles, heights and radii. The floor is the disc, cut per tile so stairwells
// stay open; the roof a cone, or a round terrace with battlements. Angle 0 faces -z (the lot front), a quarter turn +x.
// Sketched in Blender first: tools/blender_sketch/tower.py mirrors this file.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        /// <summary>Outward at an angle, and along the circle (toward larger angles).</summary>
        public static Vector3 ADir(float a) => new(Mathf.Sin(a), 0, -Mathf.Cos(a));
        static Vector3 ATan(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
        public static Vector3 RoundCentre(Round r) => new(r.Cx * T, 0, r.Cz * T);

        [Flags] enum Faces { Outer = 1, Inner = 2, Top = 4, Bottom = 8, Ends = 16, All = Outer | Inner | Top | Ends, Closed = All | Bottom }

        /// <summary>A box bent round the y axis through `c`: angles [a0, a1], heights [ya, yb], radii [r0, r1]. The curved
        /// faces are smooth and their pattern runs along the arc.</summary>
        static void ArcBox(MeshBuilder b, Vector3 c, float a0, float a1, float ya, float yb, float r0, float r1, Color col, Faces faces = Faces.All)
        {
            if (a1 - a0 < 1e-4f || yb - ya < 1e-3f || r1 - r0 < 1e-4f) return;
            int n = Math.Max(1, Mathf.CeilToInt((a1 - a0) * r1 / 0.3f));
            float s = b.UvScale;
            Vector3 P(float a, float r, float y) => c + ADir(a) * r + Vector3.Up * y;
            for (int i = 0; i < n; i++)
            {
                float p = a0 + (a1 - a0) * i / n, q = a0 + (a1 - a0) * (i + 1) / n;
                if ((faces & Faces.Outer) != 0)
                {
                    int v0 = b.Vert(P(p, r1, ya), ADir(p), col, new Vector2(p * r1, -ya) / s), v1 = b.Vert(P(q, r1, ya), ADir(q), col, new Vector2(q * r1, -ya) / s);
                    int v2 = b.Vert(P(q, r1, yb), ADir(q), col, new Vector2(q * r1, -yb) / s), v3 = b.Vert(P(p, r1, yb), ADir(p), col, new Vector2(p * r1, -yb) / s);
                    b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
                }
                if ((faces & Faces.Inner) != 0)
                {
                    int v0 = b.Vert(P(p, r0, ya), -ADir(p), col, new Vector2(p * r0, -ya) / s), v1 = b.Vert(P(q, r0, ya), -ADir(q), col, new Vector2(q * r0, -ya) / s);
                    int v2 = b.Vert(P(q, r0, yb), -ADir(q), col, new Vector2(q * r0, -yb) / s), v3 = b.Vert(P(p, r0, yb), -ADir(p), col, new Vector2(p * r0, -yb) / s);
                    b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
                }
                if ((faces & Faces.Top) != 0) b.Quad(P(p, r0, yb), P(q, r0, yb), P(q, r1, yb), P(p, r1, yb), col, Vector3.Up);
                if ((faces & Faces.Bottom) != 0) b.Quad(P(p, r0, ya), P(q, r0, ya), P(q, r1, ya), P(p, r1, ya), col, Vector3.Down);
            }
            if ((faces & Faces.Ends) != 0 && a1 - a0 < Mathf.Tau - 1e-3f)
            {
                b.Quad(P(a0, r0, ya), P(a0, r1, ya), P(a0, r1, yb), P(a0, r0, yb), col, -ATan(a0));
                b.Quad(P(a1, r0, ya), P(a1, r1, ya), P(a1, r1, yb), P(a1, r0, yb), col, ATan(a1));
            }
        }

        /// <summary>Collision for a piece of round wall: straight boxes along the arc.</summary>
        static void ArcShapes(BuildingMeshes r, Vector3 c, int level, float a0, float a1, float ya, float yb, float rm, float thick)
        {
            if (r == null || a1 - a0 < 1e-4f || yb - ya < 1e-3f) return;
            int n = Math.Max(1, Mathf.CeilToInt((a1 - a0) * rm / 0.5f));
            for (int i = 0; i < n; i++)
            {
                float p = a0 + (a1 - a0) * i / n, q = a0 + (a1 - a0) * (i + 1) / n, mid = (p + q) * 0.5f;
                float chord = 2f * rm * Mathf.Sin((q - p) * 0.5f);
                r.Boxes.Add(new BoxShapeSpec
                {
                    Center = c + ADir(mid) * rm + Vector3.Up * ((ya + yb) * 0.5f), Size = new Vector3(chord + 0.03f, yb - ya, thick),
                    Basis = new Basis(ATan(mid), Vector3.Up, -ADir(mid)), Level = level,
                });
            }
        }

        // ------------------------------------------------------------------ walls

        /// <summary>An ArcBox on the round quarters of a tower only.</summary>
        static void ArcBox(MeshBuilder b, Round rd, Vector3 c, float a0, float a1, float ya, float yb, float r0, float r1, Color col, Faces faces = Faces.All)
        {
            foreach (var (p, q) in rd.Clip(a0, a1)) ArcBox(b, c, p, q, ya, yb, r0, r1, col, faces);
        }

        static void RoundWalls(MeshBuilder b, LotModel m, Round rd, bool cut, BuildingMeshes r, float y0, float y1, bool snow)
        {
            var room = m.Rooms.GetValueOrDefault(m.RoomOf(rd));
            if (room == null) return;
            MadeFor(room);
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = WallT * 0.5f;
            int n = rd.Slots;
            float da = Mathf.Tau / n;
            string pattern = Styles.WallPattern(room.WallStyle);
            bool sea = SeaLook, stones = room.WallStyle == Styles.SeaStone;
            var core = stones ? SeaMortar : WallPaint(room.WallColor);
            var skin = WallPaint(room.InteriorColor);
            float ro = rm + h;
            (Vector3, Vector3, Vector3) Out(float s) { float a = s / ro; return (c + ADir(a) * ro, ATan(a), ADir(a)); }
            bool timber = Styles.WallTimber(room.WallStyle), stone = room.WallStyle == "stone_timber", low = stone && rd.Level == 0;
            if (rd.Level == 0 && sea)
            {
                // a foot of sea rocks, as on straight walls
                UseToon(b);
                foreach (var (p, q) in rd.Clip(0f, Mathf.Tau))
                {
                    ArcBox(b, c, p, q, PlinthFoot, 0.3f, rm - h + 0.02f, rm + h, SeaRockDark, Faces.Outer | Faces.Top | Faces.Ends);
                    SeaRocks(b, Out, p * ro, q * ro, rd.Cx * 31 + rd.Cz * 17 + (int)(p * 10));
                }
            }
            else if (rd.Level == 0 && Rich && room.WallStyle != Styles.SnowWall)
            {
                // field stones before a core of mortar, as on straight walls
                UseToon(b);
                foreach (var (p, q) in rd.Clip(0f, Mathf.Tau))
                {
                    using (b.Of(Finish.Stone)) ArcBox(b, c, p, q, PlinthFoot, PlinthTop - 0.02f, rm - h + 0.02f, ro + 0.06f, StoneMortar, Faces.Outer | Faces.Top | Faces.Ends);
                    StoneRun(b, s => { var (at, u, n) = Out(s); return (at + n * 0.05f, u, n); }, p * ro, q * ro, [PlinthFoot, 0.14f, 0.34f, PlinthTop + 0.03f], rd.Cx * 31 + rd.Cz * 17 + (int)(p * 10));
                }
            }
            else if (rd.Level == 0)
            {
                // the stone plinth, as on straight walls (its top rounded over by a roll)
                UsePattern(b, "stone");
                foreach (var (p, q) in rd.Clip(0f, Mathf.Tau))
                {
                    ArcBox(b, c, p, q, PlinthFoot, PlinthTop - PlinthR, rm - h + 0.02f, rm + h + PlinthOut, FoundationC, Faces.Outer | Faces.Top | Faces.Ends);
                    int sn = Math.Max(2, Mathf.CeilToInt((q - p) * rm / 0.3f));
                    var path = new Vector3[sn + 1]; var rad = new float[sn + 1];
                    for (int i = 0; i <= sn; i++) { path[i] = c + ADir(p + (q - p) * i / sn) * (rm + h + PlinthOut - PlinthR) + Vector3.Up * (PlinthTop - PlinthR); rad[i] = PlinthR; }
                    b.Sweep(path, rad, rad, FoundationC, 10);
                }
            }
            for (int k = 0; k < n; k++)
            {
                float mid = k * da, a0 = mid - da * 0.5f, a1 = mid + da * 0.5f;
                m.ArcOpenings.TryGetValue(LotModel.SlotOf(rd, k), out var op);
                var pieces = new List<(float A0, float A1, float Ya, float Yb)>();
                // (in a sea room a window is a porthole in a square hole)
                float hw = op == null ? 0 : (op.Kind == "door" ? DoorW : sea ? PortHalf * 2f : WindowW) * 0.5f / rm;
                float sill = sea ? PortC - PortHalf : WindowSill, wtop = sea ? PortC + PortHalf : WindowTop;
                if (op == null) foreach (var (p, q) in rd.Clip(a0, a1)) pieces.Add((p, q, y0, y1));
                else
                {
                    pieces.Add((a0, mid - hw, y0, y1));
                    pieces.Add((mid + hw, a1, y0, y1));
                    if (op.Kind == "door") { if (y1 > y0 + DoorH) pieces.Add((mid - hw, mid + hw, y0 + DoorH, y1)); }
                    else
                    {
                        pieces.Add((mid - hw, mid + hw, y0, Math.Min(y1, y0 + sill)));
                        if (y1 > y0 + wtop) pieces.Add((mid - hw, mid + hw, y0 + wtop, y1));
                    }
                }
                UsePattern(b, pattern);
                foreach (var pc in pieces)
                {
                    ArcBox(b, c, pc.A0, pc.A1, pc.Ya, pc.Yb, rm - h, rm + h, core, Faces.Outer | Faces.Top | Faces.Ends | Faces.Bottom);
                    ArcShapes(r, c, rd.Level, pc.A0, pc.A1, pc.Ya, pc.Yb, rm, WallT);
                }
                if (op != null && op.Kind == "window") ArcShapes(r, c, rd.Level, mid - hw, mid + hw, y0 + sill, y0 + wtop, rm, 0.1f);
                // a sea room's outside: its stones, the band at the top with a scallop, what has settled on it
                if (sea)
                {
                    if (stones) foreach (var pc in pieces) SeaStones(b, Out, 0f, pc.A0 * ro, pc.A1 * ro, pc.Ya, pc.Yb, WallPaint(room.WallColor));
                    if (!cut)
                    {
                        UseToon(b);
                        foreach (var (p, q) in rd.Clip(a0, a1))
                        {
                            ArcBox(b, c, p, q, y1 - 0.2f, y1, ro, ro + 0.07f, SeaBand, Faces.Outer | Faces.Top | Faces.Bottom | Faces.Ends);
                            SeaDress(b, Out, p * ro, q * ro, y0, y1, op == null, rd.Cx * 7 + rd.Cz * 13 + rd.Level * 5 + k * 11);
                        }
                    }
                }
                // the inside: the room's own colour and finish, and a skirting board
                UseInside(b, room);
                if (room.InteriorStyle == Styles.Nacre)
                {
                    float ri = rm - h - E;
                    foreach (var pc in pieces)
                        NacreFace(b, (s, y) => c + ADir(s / ri) * ri + Vector3.Up * y, s => -ADir(s / ri), pc.A0 * ri, pc.A1 * ri, pc.Ya, pc.Yb, skin, s => s + rd.Cx);
                }
                else foreach (var pc in pieces) ArcBox(b, c, pc.A0, pc.A1, pc.Ya, pc.Yb, rm - h, rm, skin, Faces.Inner);
                UseToon(b);
                float bt = Math.Min(0.14f, y1 - y0);
                foreach (var pc in pieces)
                    if (pc.Ya <= y0 + 0.01f) ArcBox(b, c, pc.A0, pc.A1, y0, y0 + bt, rm - h - 0.04f, rm - h, SkirtOf(room), Faces.Inner | Faces.Top | Faces.Ends);
                // timber framing outside: a sill beam, a top beam, a post where two slots meet
                if (timber)
                {
                    float o0 = rm + h, o1 = rm + h + BeamOut;
                    float beamBottom = stone ? y0 + 1.0f : y0;
                    var tf = Faces.Outer | Faces.Top | Faces.Bottom | Faces.Ends;
                    if (!low) ArcBox(b, rd, c, a0, a1, beamBottom, Math.Min(y1, beamBottom + BeamW), o0, o1, Beam, tf);
                    if (!cut) ArcBox(b, rd, c, a0, a1, y1 - BeamW, y1, o0, o1, Beam, tf);
                    float pw = BeamW / rm;
                    if (!low) ArcBox(b, rd, c, a0 - pw * 0.5f, a0 + pw * 0.5f, y0, y1, o0, o1 + 0.004f, Beam, tf);
                    if (op != null && op.Kind == "window")
                    {
                        float g = 0.15f / rm;
                        ArcBox(b, c, mid - hw - g, mid - hw, y0, y1, o0, o1, Beam, tf);
                        ArcBox(b, c, mid + hw, mid + hw + g, y0, y1, o0, o1, Beam, tf);
                    }
                }
                if (op != null) RoundOpening(b, m, rd, k, op, c, mid, hw, y0, y1, r, cut, timber, snow);
                else if (Rich && !sea && !cut && room.WallStyle is "plaster" or "timber" && rd.Curved((int)Mathf.PosMod(Mathf.Floor(mid / (Mathf.Pi * 0.5f)), 4)) && H(rd.Cx * 71 + rd.Cz * 131 + rd.Level * 17 + k, 8) < 0.2f)
                    BareBrick(b, Out, mid * ro, y0 + 0.6f + 1.0f * H(rd.Cx + k * 7, 10), rd.Cx * 7 + k * 13);
            }
        }

        static void RoundOpening(MeshBuilder b, LotModel m, Round rd, int slot, Opening op, Vector3 c, float mid, float hw, float y0, float y1, BuildingMeshes r, bool cut, bool timber, bool snow)
        {
            UseToon(b);
            float rm = rd.R * T, h = WallT * 0.5f;
            var frame = Made.Frame;
            float lap = Lap / rm;
            if (SeaLook)
            {
                // a sea room's: an arch with a kelp curtain (no leaf) on the chord between the jambs, a porthole
                var at = c + ADir(mid) * (rm * Mathf.Cos(hw));
                if (op.Kind == "door")
                {
                    SeaArch(b, at + Vector3.Up * y0, ATan(mid), ADir(mid), 1, Math.Min(y1, y0 + DoorH), cut);
                    ArcBox(b, c, mid - hw, mid + hw, y0 - 0.02f, y0 + 0.03f, rm - h, rm + h, Made.WoodDark);
                    RoundStep(b, rd, c, mid, hw, 0.1f / rm, r);
                }
                else if (y1 > y0 + PortC + PortHalf - 0.01f) Porthole(b, c + ADir(mid) * rm + Vector3.Up * (y0 + PortC), ATan(mid), ADir(mid), 1, cut);
                return;
            }
            if (op.Kind == "door")
            {
                float f = 0.1f / rm;
                float top = Math.Min(y1, y0 + DoorH);
                ArcBox(b, c, mid - hw - f, mid - hw + lap, y0, top, rm - h - 0.04f, rm + h + 0.04f, frame);
                ArcBox(b, c, mid + hw - lap, mid + hw + f, y0, top, rm - h - 0.04f, rm + h + 0.04f, frame);
                if (!cut) ArcBox(b, c, mid - hw - f * 1.2f, mid + hw + f * 1.2f, y0 + DoorH - Lap, y0 + DoorH + 0.14f, rm - h - 0.065f, rm + h + 0.065f, frame, Faces.Closed);
                ArcBox(b, c, mid - hw, mid + hw, y0 - 0.02f, y0 + 0.03f, rm - h, rm + h, Made.WoodDark);   // threshold
                if (r != null)
                {
                    // the leaf stays flat, on the chord between the jambs, hinged at the first and swinging into the room
                    var a = c + ADir(mid - hw) * rm;
                    var u = (c + ADir(mid + hw) * rm - a).Normalized();
                    r.Doors.Add(new DoorLeaf
                    {
                        Hinge = new Transform3D(new Basis(u, Vector3.Up, u.Cross(Vector3.Up)), a + Vector3.Up * (y0 + 0.01f)), Mesh = DoorLeafMesh(op),
                        OpenSign = -1f, Center = c + ADir(mid) * rm + Vector3.Up * (y0 + 1f), Level = rd.Level,
                    });
                }
                RoundStep(b, rd, c, mid, hw, f, r);
                if (Rich && !cut && rd.Level == 0)
                {
                    var foot = c + ADir(mid) * ((rm + h) * Mathf.Cos(hw)) + Vector3.Up * y0;
                    Hood(b, foot - ADir(mid) * 0.12f, ATan(mid), ADir(mid), DoorW, DoorH, rd.Cx * 31 + slot, RoofPaint(m.RoofColor), m.RoofMaterial, snow);
                    float la = mid + (DoorW * 0.5f + 0.42f) / rm;
                    int next = (slot + 1) % rd.Slots;
                    if (!m.ArcOpenings.ContainsKey(LotModel.SlotOf(rd, next))) WallLantern(b, c + ADir(la) * (rm + h + (timber ? BeamOut * 0.9f : 0f)) + Vector3.Up * (y0 + DoorH * 0.86f), ATan(la), ADir(la));
                }
            }
            else
            {
                RoundWindow(b, rd, slot, op, c, mid, hw, y0, y1, cut, timber, snow);
            }
        }

        /// <summary>A round step up to a tower's door on the ground floor, and a ramp for walking in.</summary>
        static void RoundStep(MeshBuilder b, Round rd, Vector3 c, float mid, float hw, float f, BuildingMeshes r)
        {
            float rm = rd.R * T, h = WallT * 0.5f;
            if (r != null && rd.Level == 0)
            {
                // a round step up to the ground floor, and a ramp for walking in
                ArcBox(b, c, mid - hw - f, mid + hw + f, 0f, Foundation * 0.5f, rm + h, rm + h + 0.75f, FoundationC);
                ArcBox(b, c, mid - hw - f * 0.5f, mid + hw + f * 0.5f, 0f, Foundation, rm + h, rm + h + 0.38f, FoundationC);
                var start = c + ADir(mid) * (rm + h + 1.0f);
                var end = c + ADir(mid) * (rm + h) + Vector3.Up * Foundation;
                var dir = end - start;
                float len = dir.Length();
                var z = dir / len;
                var x = ATan(mid);
                var yv = z.Cross(x).Normalized();
                if (yv.Y < 0) { yv = -yv; x = -x; }
                r.Boxes.Add(new BoxShapeSpec { Center = (start + end) * 0.5f - yv * 0.1f, Size = new Vector3(DoorW + 0.3f, 0.2f, len), Basis = new Basis(x, yv, z), Level = 0 });
            }
        }

        static void RoundWindow(MeshBuilder b, Round rd, int slot, Opening op, Vector3 c, float mid, float hw, float y0, float y1, bool cut, bool timber, bool snow)
        {
            float rm = rd.R * T, h = WallT * 0.5f;
            var frame = Made.Frame;
            float lap = Lap / rm;
            float f = 0.08f / rm;
            float sill = y0 + WindowSill, top = y0 + WindowTop;
            if (y1 <= sill + 0.05f) return;
            float vt = Math.Min(top, y1);
            ArcBox(b, c, mid - hw - f, mid - hw + lap, sill, vt, rm - h - 0.03f, rm + h + 0.03f, frame);
            ArcBox(b, c, mid + hw - lap, mid + hw + f, sill, vt, rm - h - 0.03f, rm + h + 0.03f, frame);
            ArcBox(b, c, mid - hw - f * 1.6f, mid + hw + f * 1.6f, sill - 0.08f, sill + Lap, rm - h - 0.1f, rm + h + 0.1f, frame, Faces.Closed);
            if (vt >= top) ArcBox(b, c, mid - hw - f * 1.2f, mid + hw + f * 1.2f, top - Lap, top + 0.1f, rm - h - 0.04f, rm + h + 0.04f, frame, Faces.Closed);
            if (Rich)
            {
                // the glass flat between the jambs, and on it and round it what a straight wall's windows have
                int seed = rd.Cx * 31 + rd.Cz * 17 + rd.Level * 7 + slot * 5;
                Vector3 n = ADir(mid), u = ATan(mid), foot = c + n * (rm * Mathf.Cos(hw)) + Vector3.Up * sill;
                b.Use(Mat.NightGlow);
                using (b.Of(Finish.Glass)) b.Slab(foot + Vector3.Up * ((vt - sill) * 0.5f), u, n, new Vector3(WindowW + 0.02f, vt - sill, 0.04f), WindowLight(seed), sharp: true);
                UseToon(b);
                if (cut || vt < top) return;
                foreach (int s in new[] { -1, 1 }) Panes(b, foot, u, n * s, WindowW, top - sill, 0.02f, seed, true);
                if (op.Style != "plain") WindowDress(b, foot + n * (h + 0.02f), u, n, WindowW, top - sill, timber ? BeamOut * 0.8f : 0f, seed, op.Color >= 0 ? Fabric(op.Color) : Made.Shutter, 0.3f, 0.3f, true, snow);
                return;
            }
            b.Use(Mat.NightGlow);
            ArcBox(b, c, mid - hw, mid + hw, sill, vt, rm - 0.02f, rm + 0.02f, Made.Glass, Faces.Outer | Faces.Inner);
            UseToon(b);
            ArcBox(b, c, mid - 0.03f / rm, mid + 0.03f / rm, sill, vt, rm - 0.05f, rm + 0.05f, frame);
            if (vt >= top) ArcBox(b, c, mid - hw, mid + hw, (sill + top) * 0.5f - 0.03f, (sill + top) * 0.5f + 0.03f, rm - 0.05f, rm + 0.05f, frame, Faces.Closed);
            if (op.Style != "plain" && !cut)
            {
                // shutters folded open against the wall, and a flower box
                var sc = op.Color >= 0 ? Fabric(op.Color) : Made.Shutter;
                float sw = WindowW * 0.5f / rm, g = 0.1f / rm;
                ArcBox(b, c, mid - hw - g - sw, mid - hw - g, sill + Lap + 0.02f, vt - 0.02f, rm + h + 0.02f, rm + h + 0.07f, sc, Faces.Closed);
                ArcBox(b, c, mid + hw + g, mid + hw + g + sw, sill + Lap + 0.02f, vt - 0.02f, rm + h + 0.02f, rm + h + 0.07f, sc, Faces.Closed);
                ArcBox(b, c, mid - hw - 0.05f / rm, mid + hw + 0.05f / rm, sill - 0.3f, sill - 0.08f, rm + h + 0.02f, rm + h + 0.3f, Made.Wood, Faces.Closed);
                var rnd = new Random(rd.Cx * 31 + rd.Cz * 17 + rd.Level + slot * 7);
                var flowerCols = Made.Flowers;
                for (int i = 0; i < 4; i++)
                {
                    var pos = c + ADir(mid - hw + (0.08f + i * (WindowW - 0.16f) / 3f) / rm) * (rm + h + 0.16f) + Vector3.Up * (sill - 0.05f);
                    b.Sphere(pos, 0.1f, Made.Leaf, 5, 8);
                    b.Sphere(pos + Vector3.Up * 0.08f, 0.065f, flowerCols[rnd.Next(flowerCols.Length)], 4, 8);
                }
            }
        }

        // ------------------------------------------------------------------ floors

        /// <summary>The part of a convex polygon (xz) inside a tile.</summary>
        static List<Vector2> ClipToTile(List<Vector2> poly, float x0, float x1, float z0, float z1)
        {
            List<Vector2> Clip(List<Vector2> p, Func<Vector2, float> d)
            {
                var o = new List<Vector2>();
                for (int i = 0; i < p.Count; i++)
                {
                    var a = p[i]; var q = p[(i + 1) % p.Count];
                    float da = d(a), dq = d(q);
                    if (da >= 0) o.Add(a);
                    if ((da >= 0) != (dq >= 0)) o.Add(a + (q - a) * (da / (da - dq)));
                }
                return o;
            }
            var r = Clip(poly, v => v.X - x0);
            if (r.Count >= 3) r = Clip(r, v => x1 - v.X);
            if (r.Count >= 3) r = Clip(r, v => v.Y - z0);
            if (r.Count >= 3) r = Clip(r, v => z1 - v.Y);
            return r;
        }

        /// <summary>A tower's disc (xz, lot-local metres) as a polygon.</summary>
        static List<Vector2> RoundDisc(Round rd)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T;
            int seg = Math.Max(16, Mathf.CeilToInt(Mathf.Tau * rm / 0.25f));
            var disc = new List<Vector2>();
            for (int i = 0; i < seg; i++) { var d = ADir(Mathf.Tau * i / seg) * rm; disc.Add(new Vector2(c.X + d.X, c.Z + d.Z)); }
            return disc;
        }

        /// <summary>The part of a tower's disc inside a rectangle of ground (a tile, say): a convex polygon, empty when they miss.</summary>
        public static List<Vector2> RoundTile(Round rd, float x0, float x1, float z0, float z1) => ClipToTile(RoundDisc(rd), x0, x1, z0, z1);

        static void RoundFloor(MeshBuilder b, LotModel m, Round rd, BuildingMeshes r, HashSet<(int X, int Z)> holes, float y)
        {
            var room = m.Rooms.GetValueOrDefault(m.RoomOf(rd));
            if (room == null) return;
            MadeFor(room);
            int level = rd.Level;
            var c = RoundCentre(rd);
            float rm = rd.R * T;
            var disc = RoundDisc(rd);
            var col = WallPaint(room.FloorColor);
            var sq = rd.Square;
            for (int z = sq.Z; z < sq.Z + sq.D; z++)
                for (int x = sq.X; x < sq.X + sq.W; x++)
                {
                    if (holes.Contains((x, z)) || !rd.CurvedAt(x, z)) continue;   // (squared quarters are ordinary floor tiles)
                    float x0 = x * T, x1 = (x + 1) * T, z0 = z * T, z1 = (z + 1) * T;
                    var poly = ClipToTile(disc, x0, x1, z0, z1);
                    if (poly.Count < 3) continue;
                    UsePattern(b, Styles.FloorPattern(room.FloorStyle));
                    for (int i = 1; i + 1 < poly.Count; i++)
                        b.Triangle(new Vector3(poly[0].X, y, poly[0].Y), new Vector3(poly[i].X, y, poly[i].Y), new Vector3(poly[i + 1].X, y, poly[i + 1].Y), col, Vector3.Up);
                    UseToon(b);
                    if (level > 0)
                        for (int i = 1; i + 1 < poly.Count; i++)
                            b.Triangle(new Vector3(poly[0].X, y - SlabT, poly[0].Y), new Vector3(poly[i].X, y - SlabT, poly[i].Y), new Vector3(poly[i + 1].X, y - SlabT, poly[i + 1].Y), Ceiling, Vector3.Down);
                    // the stairwell's rim
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        if (!holes.Contains((x + dx, z + dz))) continue;
                        Vector3 p, q;
                        if (dx == 1) { p = new Vector3(x1, 0, z0); q = new Vector3(x1, 0, z1); }
                        else if (dx == -1) { p = new Vector3(x0, 0, z0); q = new Vector3(x0, 0, z1); }
                        else if (dz == 1) { p = new Vector3(x0, 0, z1); q = new Vector3(x1, 0, z1); }
                        else { p = new Vector3(x0, 0, z0); q = new Vector3(x1, 0, z0); }
                        b.Quad(p + Vector3.Up * (y - SlabT), q + Vector3.Up * (y - SlabT), q + Vector3.Up * y, p + Vector3.Up * y, Palette.WoodDark, new Vector3(dx, 0, dz));
                    }
                }
            // the round foundation (the slab's rim upstairs)
            if (level == 0) UsePattern(b, "stone");
            foreach (var (p, q) in rd.Arcs())
                ArcBox(b, c, p, q, level == 0 ? -0.4f : y - SlabT, y, rm - 0.05f, rm, level == 0 ? FoundationC : Made.WoodDark, Faces.Outer);
            UseToon(b);
            // collision: strips half a tile deep, as wide as the circle is there (split at stairwells)
            if (r == null) return;
            float ya = level == 0 ? 0f : y - SlabT, half = T * 0.5f;
            for (int j = 0; j < rd.R * 4; j++)
            {
                float zc = (sq.Z * 2 + j + 0.5f) * half, dzc = zc - c.Z;
                float reach = rm * rm - dzc * dzc;
                if (reach <= 0) continue;
                reach = Mathf.Sqrt(reach);
                int tz = (sq.Z * 2 + j) / 2;
                float run = float.NaN;
                for (int x = sq.X; x <= sq.X + sq.W; x++)
                {
                    bool solid = x < sq.X + sq.W && !holes.Contains((x, tz)) && rd.CurvedAt(x, tz);
                    float xa = Mathf.Max(x * T, c.X - reach), xb = Mathf.Min((x + 1) * T, c.X + reach);
                    if (solid && xb > xa) { if (float.IsNaN(run)) run = xa; }
                    if ((!solid || xb <= xa || x == sq.X + sq.W - 1) && !float.IsNaN(run))
                    {
                        float end = solid && xb > xa ? xb : Mathf.Min(x * T, c.X + reach);
                        if (end - run > 0.05f)
                            r.Boxes.Add(new BoxShapeSpec { Center = new Vector3((run + end) * 0.5f, (ya + y) * 0.5f, zc), Size = new Vector3(end - run, y - ya, half), Level = level });
                        run = float.NaN;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ roofs

        /// <summary>Snow on a stretch of a tower's roof: a sheet over it from a line of rounded tongues a third of the way
        /// up to the point, lifted off the tiles by its thickness (a rounded lip below). line: the stretch's eaves line
        /// (angle, distance from the centre c) at height y.</summary>
        static void SnowCap(MeshBuilder b, Vector3 c, List<(float A, float R)> line, float y, Vector3 tip, int seed)
        {
            const int nk = 4;
            var g = new Vector3[nk + 1, line.Count];
            for (int k = 0; k <= nk; k++)
                for (int i = 0; i < line.Count; i++)
                {
                    float up = k / (float)nk;
                    // (by the angle, so neighbouring quarters' tongues meet)
                    float low = 0.24f + 0.2f * Lip(seed / 4, line[i].A * 2.3f);
                    float t = low + (0.97f - low) * up;
                    var foot = c + ADir(line[i].A) * line[i].R + Vector3.Up * y;
                    g[k, i] = foot.Lerp(tip, t) + Vector3.Up * (0.02f + 0.17f * (1f - Mathf.Pow(1f - up, 3f)));
                }
            UseToon(b);
            b.Grid(g, RoofSnow, inside: (k, i) => g[k, i] - Vector3.Up);
        }

        /// <summary>How high a tower's cone rises above its eaves line (steeper than a house roof: a pointed hat).</summary>
        public static float ConeRise(Round rd) => rd.R * T * RoofPitch * 1.6f + 0.4f;

        /// <summary>Does this tower get a snail shell for a roof: a roof of shells, on a tower round all the way (or over a
        /// neighbour's roof)? One with squared quarters, or with something standing higher on it, has the cone, in scallops.</summary>
        static bool IsShell(LotModel m, Round rd)
        {
            if (m.RoofMaterial != Styles.Shells || m.RoofShape == "flat") return false;
            for (int q = 0; q < 4; q++) if (m.RoofOver(rd, q) is not (RoofQuarter.Curved or RoofQuarter.Over)) return false;
            return true;
        }

        /// <summary>A tower's pointed roof: a cone over its round quarters, a pyramid corner over a quarter that is square
        /// and its own, the cone again over a neighbour's roof, nothing where something stands higher. One point, one
        /// eaves line. snow: a cap of snow on it (SnowCap).</summary>
        static void ConeRoof(MeshBuilder b, LotModel m, Round rd, float yb, Color paint, bool snow = false)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, over = WallT * 0.5f + RoofOverhang, re = rm + over;
            float rise = ConeRise(rd), eave = yb - over * rise / rm, apex = yb + rise, th = RoofTh;
            int seg = Math.Max(4, Mathf.CeilToInt(Mathf.Pi * 0.5f * re / 0.35f));
            float slope = new Vector2(re, apex - eave).Length();
            var tip = c + Vector3.Up * (apex + th);
            var under = Palette.Wood.Darkened(0.1f);
            Vector3 N(float a) => (ADir(a) * (apex - eave) + Vector3.Up * re).Normalized();
            bool any = false;
            for (int q = 0; q < 4; q++)
            {
                var kind = m.RoofOver(rd, q);
                if (kind == RoofQuarter.None) continue;
                any = true;
                float a0 = q * Mathf.Pi * 0.5f;
                // the eaves line of this quarter: (angle, distance from the centre)
                var line = new List<(float A, float R)>();
                if (kind == RoofQuarter.Square) { line.Add((a0, re)); line.Add((a0 + Mathf.Pi * 0.25f, re * Mathf.Sqrt2)); line.Add((a0 + Mathf.Pi * 0.5f, re)); }
                else for (int i = 0; i <= seg; i++) line.Add((a0 + Mathf.Pi * 0.5f * i / seg, re));
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    var (pa, pr) = line[i]; var (qa, qr) = line[i + 1];
                    var e0 = c + ADir(pa) * pr + Vector3.Up * eave; var e1 = c + ADir(qa) * qr + Vector3.Up * eave;
                    bool flat = kind == RoofQuarter.Square;
                    // (a pyramid face is flat: its normal is the cone's at the middle of that side)
                    float fa = a0 + (i == 0 ? 0f : Mathf.Pi * 0.5f);
                    Vector3 n0 = flat ? N(fa) : N(pa), n1 = flat ? N(fa) : N(qa), n2 = flat ? N(fa) : N((pa + qa) * 0.5f);
                    bool tiled = Tiled(m.RoofMaterial);
                    if (tiled) UseToon(b); else UsePattern(b, m.RoofMaterial);
                    float s = b.UvScale;
                    var col = tiled ? paint.Darkened(0.4f) : paint;
                    int v0 = b.Vert(e0 + Vector3.Up * th, n0, col, new Vector2(pa * re, slope) / s);
                    int v1 = b.Vert(e1 + Vector3.Up * th, n1, col, new Vector2(qa * re, slope) / s);
                    int v2 = b.Vert(tip, n2, col, new Vector2((pa + qa) * 0.5f * re, 0) / s);
                    b.Tri(v0, v1, v2);
                    UseToon(b);
                    b.Triangle(e0, e1, c + Vector3.Up * apex, under, -n2);
                    if (flat) b.Quad(e0, e1, e1 + Vector3.Up * th, e0 + Vector3.Up * th, Palette.WoodDark, new Vector3(n2.X, 0, n2.Z).Normalized());   // fascia
                }
                if (m.RoofMaterial == Styles.Shells || Tiled(m.RoofMaterial))
                {
                    // scallops (or tiles) over it, side by side (a pyramid corner has two flat sides, a round quarter one bent one)
                    var l = line;
                    int sides = kind == RoofQuarter.Square ? 2 : 1;
                    for (int sd = 0; sd < sides; sd++)
                    {
                        int from = sd, steps = (l.Count - 1) / sides;
                        Vector3 At(float u, float t)
                        {
                            float x = from + u * steps;
                            int i = Math.Min((int)x, from + steps - 1);
                            Vector3 E(int k) => c + ADir(l[k].A) * l[k].R + Vector3.Up * eave;
                            return E(i).Lerp(E(i + 1), x - i).Lerp(c + Vector3.Up * apex, t * 0.97f);
                        }
                        float flatA = a0 + (sd == 0 ? 0f : Mathf.Pi * 0.5f);
                        Vector3 Nu(float u) => kind == RoofQuarter.Square ? N(flatA) : N(a0 + Mathf.Pi * 0.5f * u);
                        if (Tiled(m.RoofMaterial)) Tiles(b, At, Nu, _ => th * 0.8f, m.RoofMaterial, paint, rd.Cx * 31 + rd.Cz * 17 + q * 19 + sd, !snow, snow ? 0.5f : 1f);
                        else Scallops(b, At, Nu, _ => th, paint, q * 19 + sd);
                    }
                }
                // a rolled eave, as on the pitched roofs
                var ep = new Vector3[line.Count]; var er = new float[line.Count];
                for (int i = 0; i < line.Count; i++) { ep[i] = c + ADir(line[i].A) * line[i].R + Vector3.Up * (eave + th * 0.5f); er[i] = th * 0.5f + (Tiled(m.RoofMaterial) ? -0.02f : 0.05f); }
                b.Sweep(ep, er, er, Tiled(m.RoofMaterial) && m.RoofMaterial != "thatch" ? Palette.Wood : paint.Darkened(0.12f), Rich ? 8 : 12);
                if (snow) SnowCap(b, c, line, eave + th, tip, rd.Cx * 31 + rd.Cz * 17 + q);
            }
            if (!any) return;
            UseToon(b);
            b.Sphere(tip - Vector3.Up * 0.05f, 0.26f, paint.Darkened(0.12f), 8, 12);
            if (snow) b.Sphere(tip + Vector3.Up * 0.1f, 0.3f, RoofSnow, 6, 10);
            b.Cylinder(tip + Vector3.Up * 0.15f, tip + Vector3.Up * 0.55f, 0.07f, 0.04f, Palette.Gold.Darkened(0.2f), 8);
            b.Sphere(tip + Vector3.Up * 0.63f, 0.12f, Palette.Gold, 6, 10);
        }

        /// <summary>A round terrace over a tower's round quarters: a stone slab, a parapet and battlements round it.</summary>
        static void FlatRound(MeshBuilder b, LotModel m, Round rd, float yb, Room room)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = 0.5f, t = 0.24f, ro = rm + WallT * 0.5f;
            UsePattern(b, "stone");
            var slab = Palette.Stone.Lightened(0.1f);
            foreach (var (p, q) in rd.Arcs())
            {
                int seg = Math.Max(4, Mathf.CeilToInt((q - p) * rm / 0.3f));
                for (int i = 0; i < seg; i++)
                    b.Triangle(c + Vector3.Up * (yb + 0.12f), c + ADir(p + (q - p) * i / seg) * (ro - 0.05f) + Vector3.Up * (yb + 0.12f),
                        c + ADir(p + (q - p) * (i + 1) / seg) * (ro - 0.05f) + Vector3.Up * (yb + 0.12f), slab, Vector3.Up);
            }
            var wc = WallPaint(room?.WallColor ?? 9);
            UsePattern(b, Styles.WallPattern(room?.WallStyle ?? "stone"));
            ArcBox(b, rd, c, 0, Mathf.Tau, yb, yb + h, ro - t, ro + 0.002f, wc, Faces.Outer | Faces.Inner | Faces.Top | Faces.Ends);
            int n = Math.Max(6, Mathf.RoundToInt(Mathf.Tau * rm / 0.75f));   // a merlon and a gap, about 0.75 m a pair
            float da = Mathf.Tau / n;
            for (int i = 0; i < n; i++) ArcBox(b, rd, c, i * da, i * da + da * 0.48f, yb + h, yb + h + 0.3f, ro - t, ro + 0.002f, wc);
            UseToon(b);
        }
    }
}
