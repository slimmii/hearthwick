// The pudgy, comic look of houses, so they sit with the soft, rounded farm animals and characters: fat round posts on
// the outside corners, a stone plinth that bulges out at the foot of the walls, a chubby chimney, and a thick roof whose
// slopes puff up between the eave and the ridge, with rolled edges all round and a fat ridge roll. (The chunky rounded
// timbers and frames are in BuildingMesher.cs.) Sketched in Blender first: tools/blender_sketch/house.py.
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
        /// <summary>Roof thickness at the eave, and how far a slope bulges up halfway between the eave and the ridge.</summary>
        internal const float RoofTh = 0.32f, Puff = 0.3f;
        /// <summary>Timbers: width, how far proud of the wall, edge radius.</summary>
        internal const float BeamW = 0.21f, BeamOut = 0.075f, BeamR = 0.05f;
        internal const float CornerR = 0.22f;
        internal const float PlinthOut = 0.18f, PlinthTop = 0.5f, PlinthR = 0.15f, PlinthFoot = -0.25f;

        static float Bump(float t) => Puff * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * t)), 0.8f);

        static bool OutsideWall(LotModel m, Edge e) => m.IsExterior(e) && !m.ArcCovers(e);

        // ------------------------------------------------------------------ corners and the plinth

        /// <summary>A fat round post on every outside corner (in the timber colour on framed walls, else the wall's own),
        /// and on the ground floor the plinth rounding the corner. The post sits a little outward of the corner, so it
        /// never shows inside the room.</summary>
        static void Corners(MeshBuilder b, LotModel m, int level, float y0, float y1)
        {
            for (int vz = 0; vz <= m.D; vz++)
                for (int vx = 0; vx <= m.W; vx++)
                {
                    // a corner sticking out: one of the four tiles around the grid point is a room
                    int rooms = 0, ox = 0, oz = 0, rid = 0;
                    for (int dz = -1; dz <= 0; dz++)
                        for (int dx = -1; dx <= 0; dx++)
                        {
                            int id = m.RoomAt(level, vx + dx, vz + dz);
                            if (id == 0) continue;
                            rooms++; ox = dx; oz = dz; rid = id;
                        }
                    if (rooms != 1) continue;
                    if (!(OutsideWall(m, new Edge(level, vx + ox, vz, false)) && OutsideWall(m, new Edge(level, vx, vz + oz, true)))) continue;
                    var room = m.Rooms.GetValueOrDefault(rid);
                    if (room == null) continue;
                    MadeFor(room);
                    var outward = new Vector3(ox < 0 ? 1 : -1, 0, oz < 0 ? 1 : -1);
                    var v = new Vector3(vx * T, 0, vz * T);
                    bool stone = room.WallStyle == "stone_timber";
                    if (SeaLook)
                    {
                        // a twisted shell column, and at its foot a heap of sea rocks
                        SeaColumn(b, v + outward * 0.08f, y0, y1, vx * 31 + vz * 17 + level);
                        if (level == 0) b.Lump(v + outward * (WallT * 0.5f + 0.04f) + Vector3.Up * 0.12f, new Vector3(0.36f, 0.28f, 0.36f), SeaRock, vx * 7 + vz * 3, 1, 0.14f);
                        UseToon(b);
                        continue;
                    }
                    int cs = vx * 31 + vz * 17 + level * 7;
                    bool snowWall = room.WallStyle == Styles.SnowWall;
                    if (Rich && !snowWall && !(Styles.WallTimber(room.WallStyle) && !(stone && level == 0)))
                    {
                        // stones up the corner, from the ground
                        var at = new Vector3(v.X + outward.X * WallT * 0.5f, 0, v.Z + outward.Z * WallT * 0.5f);
                        UseToon(b);
                        Quoins(b, at, outward.X, outward.Z, level == 0 ? PlinthFoot : y0, y1, cs);
                        if (level == 0) Quoins(b, at + outward * 0.06f, outward.X, outward.Z, PlinthFoot, PlinthTop + 0.08f, cs + 3);
                        continue;
                    }
                    if (Styles.WallTimber(room.WallStyle) && !(stone && level == 0)) { UseToon(b); b.Cylinder(v + outward * 0.08f + Vector3.Up * y0, v + outward * 0.08f + Vector3.Up * (y1 - 0.012f), CornerR, CornerR, Beam, 14); }
                    else
                    {
                        UsePattern(b, Styles.WallPattern(room.WallStyle));
                        b.Cylinder(v + outward * 0.08f + Vector3.Up * y0, v + outward * 0.08f + Vector3.Up * (y1 - 0.012f), CornerR, CornerR, WallPaint(room.WallColor), 14);
                    }
                    if (level == 0 && Rich && !snowWall)
                    {
                        UseToon(b);
                        Quoins(b, new Vector3(v.X + outward.X * (WallT * 0.5f + 0.07f), 0, v.Z + outward.Z * (WallT * 0.5f + 0.07f)), outward.X, outward.Z, PlinthFoot, PlinthTop + 0.08f, cs);
                    }
                    else if (level == 0)
                    {
                        // the plinth's corner: a quarter round where the two runs along the walls leave a square open
                        var c = v + outward * (WallT * 0.5f);
                        UsePattern(b, "stone");
                        b.Cylinder(c + Vector3.Up * PlinthFoot, c + Vector3.Up * (PlinthTop - PlinthR), PlinthOut, PlinthOut, FoundationC, 14, capB: false);
                        b.Ellipsoid(c + Vector3.Up * (PlinthTop - PlinthR), new Vector3(PlinthOut, PlinthR, PlinthOut), FoundationC, 5, 14, 0f);
                    }
                    UseToon(b);
                }
        }

        /// <summary>The stone foot of the outside walls of the ground floor, in runs along each wall line (so no seams between
        /// tiles), broken at doors.</summary>
        static void Plinths(MeshBuilder b, LotModel m)
        {
            float h = WallT * 0.5f;
            var runs = new Dictionary<(bool V, int Line, int Side, bool Sea), List<(float A, float B, bool ExtA, bool ExtB)>>();
            foreach (var e in m.Walls(0))
            {
                if (!OutsideWall(m, e)) continue;
                var (ra, rb) = m.Sides(e);
                int side = ra == 0 ? -1 : 1;
                var key = (e.Vertical, e.Vertical ? e.X : e.Z, side, Styles.IsSeaWall(m.Rooms.GetValueOrDefault(ra == 0 ? rb : ra)?.WallStyle));
                if (!runs.TryGetValue(key, out var list)) runs[key] = list = new();
                float s = (e.Vertical ? e.Z : e.X) * T;
                if (m.Openings.TryGetValue(e, out var op) && op.Kind == "door")
                {
                    float a = (T - DoorW) * 0.5f - 0.15f;
                    list.Add((s, s + a, true, false));
                    list.Add((s + T - a, s + T, false, true));
                }
                else list.Add((s, s + T, true, true));
            }
            UsePattern(b, "stone");
            foreach (var ((vert, line, side, sea), list) in runs)
            {
                trimNow = sea ? SeaTrim : LandTrim;
                list.Sort((p, q) => p.A.CompareTo(q.A));
                var pe = vert ? new Edge(0, line, 0, true) : new Edge(0, 0, line, false);
                float n0 = side > 0 ? -h + 0.02f : -h - PlinthOut, n1 = side > 0 ? h + PlinthOut : h - 0.02f;
                for (int i = 0; i < list.Count;)
                {
                    var cur = list[i++];
                    while (i < list.Count && list[i].A <= cur.B + 0.01f) { cur.B = Math.Max(cur.B, list[i].B); cur.ExtB = list[i].ExtB; i++; }
                    float s0 = cur.A - (cur.ExtA ? h : 0f), s1 = cur.B + (cur.ExtB ? h : 0f);
                    if (s1 - s0 < 0.05f) continue;
                    if (sea)
                    {
                        // a foot of sea rocks: a dark core, rounded rocks along it, sea grass and anemones in front
                        UseToon(b);
                        EdgeBox(b, pe, s0, s1, PlinthFoot, 0.3f, side > 0 ? -h + 0.02f : -h, side > 0 ? h : h - 0.02f, SeaRockDark);
                        var (pp, pu, pn) = Frame(pe);
                        var outN = pn * side;
                        SeaRocks(b, s => (pp + pu * s + pn * (side * h), pu, outN), s0, s1, line * 31 + (int)(s0 * 7) + (vert ? 5 : 0));
                        UsePattern(b, "stone");
                        continue;
                    }
                    if (Rich)
                    {
                        // field stones in three courses before a core of mortar
                        UseToon(b);
                        using (b.Of(Finish.Stone)) EdgeBox(b, pe, s0 + 0.01f, s1 - 0.01f, PlinthFoot, PlinthTop - (vert ? 0.024f : 0.02f), side > 0 ? -h + 0.02f : -h - 0.06f, side > 0 ? h + 0.06f : h - 0.02f, StoneMortar);
                        var (pp, pu, pn) = Frame(pe);
                        var outN = pn * side;
                        StoneRun(b, s => (pp + pu * s + outN * (h + 0.05f), pu, outN), s0, s1, [PlinthFoot, 0.14f, 0.34f, PlinthTop + 0.03f], line * 31 + (int)(s0 * 7) + (vert ? 5 : 0));
                        UsePattern(b, "stone");
                        continue;
                    }
                    EdgeBox(b, pe, s0, s1, PlinthFoot, PlinthTop, n0, n1, FoundationC, round: PlinthR);
                }
            }
            UseToon(b);
        }

        // ------------------------------------------------------------------ the chimney

        /// <summary>A chubby chimney standing on foot: a rounded stack that narrows a little, under a fat rounded cap
        /// (snow: a cushion of snow on that).</summary>
        public static void Chimney(MeshBuilder b, Vector3 foot, float height, bool snow = false)
        {
            if (Rich) { StoneChimney(b, foot, height, snow); return; }
            UsePattern(b, "stone");
            b.RoundBox(foot + Vector3.Up * (height * 0.35f), new Vector3(0.95f, height * 0.7f, 0.95f), 0.2f, Palette.Stone, 3);
            b.RoundBox(foot + Vector3.Up * (height * 0.72f), new Vector3(0.82f, height * 0.56f, 0.82f), 0.18f, Palette.Stone, 3);
            UseToon(b);
            b.RoundBox(foot + Vector3.Up * (height - 0.08f), new Vector3(1.08f, 0.3f, 1.08f), 0.14f, Palette.StoneDark, 3);
            if (snow) b.RoundBox(foot + Vector3.Up * (height + 0.11f), new Vector3(1.0f, 0.2f, 1.0f), 0.1f, RoofSnow, 3);
        }

        // ------------------------------------------------------------------ the roof

        /// <summary>One roof slope. at(u, t) is the flat underside (t 0 at the eave .. 1 at the ridge, u along the eave); the top
        /// is lifted along the slope's normal by the thickness plus the puff, a smooth grid in rows from the ridge down (so
        /// the tile pattern runs as on the old flat slopes). Returns the slope's normal.</summary>
        static Vector3 PuffSlope(MeshBuilder b, Func<float, float, Vector3> at, int nu, int nt, Color col, string mat, int seed = 0, bool snow = false)
        {
            var n = (at(1, 0) - at(0, 0)).Cross(at(0, 1) - at(0, 0)).Normalized();
            if (n.Y < 0) n = -n;
            var g = new Vector3[nt + 1, nu + 1];
            for (int i = 0; i <= nt; i++)
            {
                float t = 1f - i / (float)nt;
                for (int j = 0; j <= nu; j++) g[i, j] = at(j / (float)nu, t) + n * (RoofTh + Bump(t));
            }
            bool shells = mat == Styles.Shells, tiled = Tiled(mat);
            if (tiled) UseToon(b); else UsePattern(b, mat);
            b.Grid(g, shells ? col.Darkened(0.25f) : tiled ? col.Darkened(0.4f) : col, inside: (i, j) => g[i, j] - n);
            UseToon(b);
            // (under snow only the courses at the eave show)
            if (tiled) Tiles(b, at, _ => n, t => RoofTh + Bump(t), mat, col, seed, !snow, snow ? 0.34f : 1f);
            if (shells) Scallops(b, at, _ => n, t => RoofTh + Bump(t), col, Mathf.RoundToInt(n.X * 7f + n.Z * 13f) + nu * 3);
            var under = Palette.Wood.Darkened(0.1f);
            Vector3 p0 = at(0, 0), p1 = at(1, 0), p2 = at(1, 1), p3 = at(0, 1);
            if (p2.DistanceSquaredTo(p3) < 1e-6f) b.Triangle(p0, p1, p3, under, -n);
            else b.Quad(p0, p1, p2, p3, under, -n);
            return n;
        }

        // ---- snow on the roofs (the houses of the north: LotNode, the station house)

        /// <summary>How thick the snow lies on a roof.</summary>
        const float SnowTh = 0.15f;
        public static readonly Color RoofSnow = Palette.Hex("#f4f7fa");

        /// <summary>A smooth noise along a line, 0..1 (rounded tongues where the snow slid off a roof).</summary>
        static float Lip(int seed, float x)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Faceted.H(seed, i), Faceted.H(seed, i + 1), f);
        }

        /// <summary>Snow on a roof slope (at, n and nu as PuffSlope's): a second sheet over the slope, from a line above
        /// the eave where it slid off in rounded tongues up to the ridge, with a rounded lip at its lower edge, thinning to
        /// nothing at the slope's two ends so the rolled edges of the roof show through.</summary>
        static void SnowSheet(MeshBuilder b, Func<float, float, Vector3> at, Vector3 n, int nu, int seed)
        {
            int ns = nu * 4;
            const int nk = 6;
            var g = new Vector3[nk + 1, ns + 1];
            for (int k = 0; k <= nk; k++)
                for (int i = 0; i <= ns; i++)
                {
                    float u = i / (float)ns, up = k / (float)nk;
                    float low = 0.1f + 0.17f * Lip(seed, u * nu * 1.3f);
                    float t = Mathf.Min(1f, low + (1f - low) * up);
                    float ends = Mathf.SmoothStep(0f, 0.08f, u) * Mathf.SmoothStep(1f, 0.92f, u);
                    float depth = SnowTh * (1f - Mathf.Pow(1f - up, 3f)) * ends;
                    g[k, i] = at(u, t) + n * (RoofTh + Bump(t) + depth + 0.006f);
                }
            UseToon(b);
            b.Grid(g, RoofSnow, inside: (k, i) => g[k, i] - n);
        }

        /// <summary>A rolled edge along a slope edge (eave to ridge), as fat as the roof is there.</summary>
        static void EdgeRoll(MeshBuilder b, Vector3 from, Vector3 to, Vector3 n, Color c, int nt, float extra)
        {
            var path = new Vector3[nt + 1]; var rad = new float[nt + 1];
            for (int j = 0; j <= nt; j++)
            {
                float t = j / (float)nt, th = RoofTh + Bump(t);
                path[j] = from.Lerp(to, t) + n * (th * 0.5f);
                rad[j] = th * 0.5f + extra;
            }
            b.Sweep(path, rad, rad, c, 12);
        }

        static void PitchedRoof(MeshBuilder b, LotModel m, Rect rc, float yb, Color col, Room room, bool hip, bool snow) =>
            PitchedRoof(b, m.RoofMaterial, new Vector3((rc.X + rc.W * 0.5f) * T, yb, (rc.Z + rc.D * 0.5f) * T), rc.W * T, rc.D * T, col, room, hip, snow, rc.X * 31 + rc.Z * 17);

        /// <summary>The houses' pudgy roof for buildings that are not lots (the station house): a hipped or gable roof over a
        /// wx by wz rectangle of walls centred on centre (y = the top of the walls); gable ends are left open. snow: it
        /// lies under snow.</summary>
        public static void PuffyRoof(MeshBuilder b, Vector3 centre, float wx, float wz, Color col, string mat, bool hip, bool snow = false) =>
            PitchedRoof(b, mat, centre, wx, wz, col, null, hip, snow, 5);

        /// <summary>A gable or hipped roof over a rectangle, built in a frame where the ridge runs along local x. snow: a
        /// blanket of snow on every slope and a white ridge (seed: so no two roofs lose their snow alike).</summary>
        static void PitchedRoof(MeshBuilder b, string mat, Vector3 center, float wx, float wz, Color col, Room room, bool hip, bool snow = false, int seed = 0)
        {
            bool alongX = wx >= wz;
            float len = alongX ? wx : wz, span = alongX ? wz : wx;
            var basis = alongX ? Basis.Identity : new Basis(Vector3.Up, Mathf.Pi * 0.5f);
            float o = RoofOverhang;
            float half = span * 0.5f;
            float rh = half * RoofPitch;
            float eaveY = -o * RoofPitch;
            float L = len * 0.5f + o, S = half + o;
            var edge = col.Darkened(0.12f);
            const int nt = 8;
            bool tiled = Tiled(mat), straw = mat == "thatch", shells = mat == Styles.Shells;
            using (b.PushXf(new Transform3D(basis, center)))
            {
                float hipIn = hip ? Math.Min(S, L) : 0f;
                var r0 = new Vector3(-L + hipIn, rh, 0);
                var r1 = new Vector3(L - hipIn, rh, 0);
                if (hip && r0.X > r1.X) { r0.X = 0; r1.X = 0; }
                int nu = Math.Max(2, Mathf.CeilToInt(len / T));
                // the two long slopes (front z<0 and back z>0), each with a roll along its eave
                foreach (int side in new[] { -1, 1 })
                {
                    var e0 = new Vector3(-L, eaveY, side * S);
                    var e1 = new Vector3(L, eaveY, side * S);
                    var n = PuffSlope(b, (u, t) => e0.Lerp(e1, u).Lerp(r0.Lerp(r1, u), t), nu, nt, col, mat, seed + side * 3, snow);
                    if (snow) SnowSheet(b, (u, t) => e0.Lerp(e1, u).Lerp(r0.Lerp(r1, u), t), n, nu, seed + 11 + side);
                    float mid = RoofTh * 0.5f;
                    if (tiled)
                    {
                        Eave(b, (u, t) => e0.Lerp(e1, u).Lerp(r0.Lerp(r1, u), t), n, o / S, straw ? col.Darkened(0.25f) : Palette.Wood, seed + side);
                        if (!snow) for (int i = 0; i < (int)(len * 1.1f); i++)
                        {
                            float mu = 0.03f + 0.94f * H(seed + side, 300 + i), mt = Mathf.Pow(H(seed + side, 330 + i), 1.6f) * 0.8f;
                            var q = e0.Lerp(e1, mu).Lerp(r0.Lerp(r1, mu), mt);
                            if (Patch(q.X / 1.7f, q.Z / 1.7f, seed + 5) > 0.5f) MossTuft(b, q + n * (RoofTh + Bump(mt) + 0.05f), n, 0.1f + 0.13f * H(seed, 360 + i), seed + i);
                        }
                    }
                    else b.Sweep(new[] { e0 + n * mid, e1 + n * mid }, new[] { mid + 0.05f, mid + 0.05f }, new[] { mid + 0.05f, mid + 0.05f }, edge, 12);
                    if (shells && !snow)
                    {
                        PearlSwags(b, e0 + new Vector3(0.1f, -0.1f, 0), e1 + new Vector3(-0.1f, -0.1f, 0), new Vector3(0, 0, side));
                        ReefOnRoof(b, (u, t) => e0.Lerp(e1, u).Lerp(r0.Lerp(r1, u), t), n, len, seed + side * 3);
                    }
                }
                if (hip)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        var a = new Vector3(side * L, eaveY, -S);
                        var d = new Vector3(side * L, eaveY, S);
                        var rp = side < 0 ? r0 : r1;
                        var n = PuffSlope(b, (u, t) => a.Lerp(d, u).Lerp(rp, t), Math.Max(2, Mathf.CeilToInt(span / T)), nt, col, mat, seed + 20 + side * 3, snow);
                        if (snow) SnowSheet(b, (u, t) => a.Lerp(d, u).Lerp(rp, t), n, Math.Max(2, Mathf.CeilToInt(span / T)), seed + 15 + side);
                        float mid = RoofTh * 0.5f;
                        if (tiled) Eave(b, (u, t) => a.Lerp(d, u).Lerp(rp, t), n, o / S, straw ? col.Darkened(0.25f) : Palette.Wood, seed + 7 + side);
                        else b.Sweep(new[] { a + n * mid, d + n * mid }, new[] { mid + 0.05f, mid + 0.05f }, new[] { mid + 0.05f, mid + 0.05f }, edge, 12);
                        if (shells && !snow) PearlSwags(b, a + new Vector3(0, -0.1f, 0.1f), d + new Vector3(0, -0.1f, -0.1f), new Vector3(side, 0, 0));
                        // the hip lines: rolls from each corner up to the ridge's end, over the seam between the slopes
                        foreach (int cz in new[] { -1, 1 })
                        {
                            var c0 = new Vector3(side * L, eaveY, cz * S);
                            var n1 = new Vector3(0, S, cz * (rh - eaveY)).Normalized();
                            var nn = (n1 + n).Normalized();
                            if (!tiled || straw || snow) { EdgeRoll(b, c0, rp, nn, edge, nt, 0.04f); continue; }
                            var path = new Vector3[nt + 1];
                            for (int j = 0; j <= nt; j++) path[j] = c0.Lerp(rp, j / (float)nt) + nn * (RoofTh + Bump(j / (float)nt) + 0.02f);
                            RidgeCaps(b, path, nn, edge, seed + side * 5 + cz, 0.17f, TileKinds[mat].Of);
                        }
                    }
                }
                else
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        // gable ends: wall material triangles in the wall plane, and chunky timbers on them
                        float x = side * len * 0.5f;
                        var pattern = Styles.WallPattern(room?.WallStyle ?? "plaster");
                        var wc = WallPaint(room?.WallColor ?? 0);
                        UsePattern(b, pattern == "stone" && room?.WallStyle == "stone_timber" ? "plaster" : pattern);
                        var a = new Vector3(x, 0, -half);
                        var d = new Vector3(x, 0, half);
                        var t = new Vector3(x, rh - 0.02f, 0);
                        if (SeaLook && room?.WallStyle == Styles.SeaStone)
                        {
                            // under the sea the gable is laid in stones like the walls below, out on the walls' face
                            UseToon(b);
                            var f = new Vector3(side * WallT * 0.5f, 0, 0);
                            b.Triangle(a + f, d + f, t + f, SeaMortar, new Vector3(side, 0, 0));
                            float gy = rh - 0.02f;
                            SeaStones(b, s => (new Vector3(x, 0, s) + f, Vector3.Back, new Vector3(side, 0, 0)), 0f, -half, half, 0f, gy, wc,
                                y => (-half * (1f - y / gy), half * (1f - y / gy)));
                        }
                        else
                            b.Triangle(a, d, t, room?.WallStyle == "stone_timber" ? WallPaint(0) : wc, new Vector3(side, 0, 0));
                        UseInside(b, room);
                        b.Triangle(a, d, t, WallPaint(room?.InteriorColor ?? 1), new Vector3(-side, 0, 0));
                        UseToon(b);
                        if (room != null && Styles.WallTimber(room.WallStyle))
                        {
                            var off = new Vector3(side * 0.05f, 0, 0);
                            b.RoundBeam(a + off + Vector3.Up * 0.1f, d + off + Vector3.Up * 0.1f, BeamOut, BeamW, Beam, BeamR);
                            b.RoundBeam(new Vector3(x, 0, 0) + off, t + off, BeamW, BeamOut, Beam, BeamR);
                            b.RoundBeam(a + off, t + off, BeamW * 0.9f, BeamOut, Beam, BeamR);
                            b.RoundBeam(d + off, t + off, BeamW * 0.9f, BeamOut, Beam, BeamR);
                        }
                        // the roof's end: a roll along each sloped edge
                        float xo = side * L;
                        foreach (int cz in new[] { -1, 1 })
                        {
                            var n = new Vector3(0, S, cz * (rh - eaveY)).Normalized();
                            if (tiled && !straw) Barge(b, new Vector3(xo, eaveY, cz * S), new Vector3(xo, rh, 0), n, new Vector3(side, 0, 0), col, room != null && Styles.WallTimber(room.WallStyle) ? Beam : Palette.Wood, nt);
                            else EdgeRoll(b, new Vector3(xo, eaveY, cz * S), new Vector3(xo, rh, 0), n, edge, nt, 0.03f);
                        }
                        if (tiled && !straw) Finial(b, new Vector3(side * (L + 0.06f), rh + 0.42f, 0), Palette.WoodDark);
                    }
                }
                // a fat ridge roll (where the two slopes' tops meet), a ball on a hipped point; under snow white, and fatter
                var top = Vector3.Up * (RoofTh * Mathf.Sqrt(1f + RoofPitch * RoofPitch) * 0.85f);
                float rr = snow ? 0.32f : 0.26f;
                var ridge = snow ? RoofSnow : edge;
                float along = (r1 - r0).Length();
                if (tiled && !snow && along > 0.6f)
                {
                    if (straw) StrawRidge(b, r0, r1, S, rh - eaveY, col, seed);
                    else RidgeCaps(b, new[] { r0 + top * 0.97f, r1 + top * 0.97f }, Vector3.Up, edge, seed, 0.2f, TileKinds[mat].Of);
                }
                else if (along > 0.05f)
                {
                    var ext = new Vector3(hip ? 0 : 0.08f, 0, 0);
                    b.Sweep(new[] { r0 + top - ext, r1 + top + ext }, new[] { rr, rr }, new[] { rr, rr }, ridge, 12);
                }
                else b.Sphere(r0 + top, rr + 0.04f, ridge, 8, 12);
                if (shells && !snow) ShellCrest(b, r0 + top, r1 + top, rr, col, !hip, seed);
                if (tiled && roofOf.Cock && !hip) Weathercock(b, r0.Lerp(r1, 0.22f) + top, Vector3.Right);
                // windows of their own in the slope that looks to the lot's front
                if (tiled && !hip && alongX && roofOf.Dormers && len > 4.4f && half > 2.1f)
                {
                    int cnt = Math.Clamp((int)((len - 1.4f) / 2.9f), 1, 4);
                    var n = new Vector3(0, S, -(rh - eaveY)).Normalized();
                    for (int i = 0; i < cnt; i++)
                    {
                        float x = ((i + 0.5f) / cnt - 0.5f) * (len - 0.6f);
                        if (roofOf.Off != null && Array.Exists(roofOf.Off, q => Mathf.Abs(q - center.X - x) < 1.2f)) continue;
                        Dormer(b, new Vector3(x, rh * 0.38f, -half * 0.62f) + n * (RoofTh + Bump(0.45f)), Vector3.Forward, col, mat, WallPaint(room?.WallColor ?? 0), seed + i * 7, snow);
                    }
                }
                // a little finial on hipped roofs
                if (hip)
                {
                    var f = r0 + top + Vector3.Up * 0.15f;
                    b.Cylinder(f, f + Vector3.Up * 0.4f, 0.07f, 0.04f, Palette.Gold.Darkened(0.2f), 8);
                    b.Sphere(f + Vector3.Up * 0.48f, 0.12f, Palette.Gold, 6, 10);
                }
            }
            UseToon(b);
        }
    }
}
