// Automatic furnishing of a room from its type's recipe (engine-free): wall pieces with their backs to solid wall,
// corner pieces in corners, centre pieces in the middle, seats next to tables facing them; the tiles inside doors stay
// free and the room never fills up past about 60 %. Deterministic for a seed.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public static class Furnisher
    {
        /// <summary>Can one walk between all the ways in and out of a room (one tile of each) round its solid furniture?</summary>
        static bool WaysJoined(LotModel m, int level, HashSet<(int X, int Z)> tiles, List<HashSet<(int X, int Z)>> ways)
        {
            // (the open stairwell of stairs coming up is no floor either)
            var blocked = level > 0 ? m.StairHoles(level) : new HashSet<(int, int)>();
            foreach (var p in m.Props)
            {
                if (p.Level != level || PropInfos.Get(p.Id) is not PropInfo pi || !(pi.Stairs || (pi.Solid && !pi.Flat))) continue;
                foreach (var t in m.FootprintTiles(p)) blocked.Add(t);
            }
            var start = ways[0].FirstOrDefault(t => !blocked.Contains(t), (-1, -1));
            if (start.Item1 < 0) return false;
            var seen = new HashSet<(int X, int Z)> { start };
            var queue = new Queue<(int X, int Z)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var (x, z) = queue.Dequeue();
                foreach (var n in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
                    if (tiles.Contains(n) && !blocked.Contains(n) && seen.Add(n)) queue.Enqueue(n);
            }
            return ways.All(w => w.Any(seen.Contains));
        }

        public static int Furnish(LotModel m, int roomId, int seed)
        {
            if (!m.Rooms.TryGetValue(roomId, out var room)) return 0;
            int level = m.LevelOf(roomId);
            if (level < 0) return 0;
            var tiles = m.TilesOf(roomId, level).ToHashSet();
            // clear what was there (stairs stay)
            m.Props.RemoveAll(p => p.Level == level && PropInfos.Get(p.Id)?.Stairs != true && m.FootprintTiles(p).Any(tiles.Contains));
            var rt = RoomTypes.GetOrDefault(room.Type);
            var rnd = new Random(seed * 7919 + roomId * 104729);

            // tiles kept free: inside every door of the room, and the stairwell above / stairs here
            var reserved = new HashSet<(int, int)>();
            // ways in and out that must stay joined up (each: one of these tiles at least): the doors, the stairs' landings
            var ways = new List<HashSet<(int X, int Z)>>();
            foreach (var e in m.WallsOfRoom(roomId))
            {
                if (!m.Openings.TryGetValue(e, out var o) || o.Kind != "door") continue;
                var t = tiles.Contains(e.A) ? e.A : e.B;
                reserved.Add(t);
                ways.Add(new HashSet<(int, int)> { t });
                // and the tile beyond it, into the room
                var (dx, dz) = (t.X - (t == e.A ? e.B.X : e.A.X), t.Z - (t == e.A ? e.B.Z : e.A.Z));
                var t2 = (t.X + dx, t.Z + dz);
                if (tiles.Contains(t2) && tiles.Count > 6) reserved.Add(t2);
            }
            // (a tower's doors are in its round wall: the tile inside each, and the next one toward the middle)
            if (m.RoundOf(roomId) is Round rd)
                foreach (var (sl, o) in m.ArcOpenings)
                {
                    if (o.Kind != "door" || sl.Level != level || sl.Cx != rd.Cx || sl.Cz != rd.Cz) continue;
                    float an = rd.Angle(sl.Slot), dx = MathF.Sin(an), dz = -MathF.Cos(an);
                    // (the doorway can straddle two tiles: both stay free)
                    var way = new HashSet<(int, int)>();
                    foreach (float back in tiles.Count > 6 ? new[] { 0.6f, 1.5f } : new[] { 0.6f })
                        foreach (float side in new[] { -0.35f, 0.35f })
                        {
                            var t = ((int)MathF.Floor(rd.Cx + dx * (rd.R - back) - dz * side), (int)MathF.Floor(rd.Cz + dz * (rd.R - back) + dx * side));
                            if (tiles.Contains(t)) { reserved.Add(t); if (back < 1f) way.Add(t); }
                        }
                    if (way.Count > 0) ways.Add(way);
                }
            foreach (var t in m.StairHoles(level + 1)) reserved.Add(t);
            foreach (var p in m.Props.Where(p => p.Level == level && PropInfos.Get(p.Id)?.Stairs == true))
            {
                var (fx, fz) = LotModel.PropFront(p);
                foreach (var t in m.FootprintTiles(p))
                {
                    reserved.Add(t);
                    // the landing in front of the stairs
                    reserved.Add((t.X + fx, t.Z + fz));
                }
                // (stepping on at the foot: from the front or from either side)
                var foot = m.FootprintTiles(p).OrderByDescending(t => t.X * fx + t.Z * fz).First();
                var onFrom = PropInfos.Get(p.Id).Ladder ? new[] { (fx, fz), (-fz, fx), (fz, -fx), (-fx, -fz) } : new[] { (fx, fz), (-fz, fx), (fz, -fx) };
                ways.Add(onFrom.Select(d => (foot.X + d.Item1, foot.Z + d.Item2)).Where(tiles.Contains).ToHashSet());
            }
            // the tiles below the stairwell above
            foreach (var t in m.StairHoles(level)) reserved.Add(t);
            // the landing at the top of stairs coming up from below: behind and beside their top step
            foreach (var p in m.Props.Where(p => p.Level == level - 1 && PropInfos.Get(p.Id)?.Stairs == true))
            {
                var (fx, fz) = LotModel.PropFront(p);
                var top = m.FootprintTiles(p).OrderBy(t => t.X * fx + t.Z * fz).First();
                if (PropInfos.Get(p.Id).Ladder)
                {
                    // (a ladder: where one steps off it)
                    if (m.LadderExit(p) is (int X, int Z) exit) { reserved.Add(exit); if (tiles.Contains(exit)) ways.Add(new HashSet<(int X, int Z)> { exit }); }
                    continue;
                }
                foreach (var (dx, dz) in new[] { (-fx, -fz), (-fz, fx), (fz, -fx) }) reserved.Add((top.X + dx, top.Z + dz));
                ways.Add(new[] { (-fx, -fz), (-fz, fx), (fz, -fx) }.Select(d => (top.X + d.Item1, top.Z + d.Item2)).Where(tiles.Contains).ToHashSet());
            }
            ways.RemoveAll(w => w.Count == 0);
            // (a room whose ways are cut off from each other already is left as it is)
            bool guard = ways.Count > 1 && WaysJoined(m, level, tiles, ways);

            int placed = 0;
            int budget = Math.Max(2, (int)(tiles.Count * 0.6f));
            int used() => m.Props.Where(p => p.Level == level && PropInfos.Get(p.Id) is { Flat: false, Stairs: false }).SelectMany(m.FootprintTiles).Count(tiles.Contains);

            foreach (var item in rt.Recipe)
            {
                var info = PropInfos.Get(item.Prop);
                if (info == null) continue;
                int want = item.Min + (item.Max > item.Min ? rnd.Next(item.Max - item.Min + 1) : 0);
                // small rooms get less
                if (tiles.Count < 9 && item.Min == 0) want = 0;
                for (int k = 0; k < want; k++)
                {
                    if (!info.Flat && used() + info.W * info.D > budget) break;
                    var cand = Candidates(m, roomId, level, tiles, reserved, info, item).ToList();
                    if (cand.Count == 0) break;
                    // best scores first, a little randomness among the good ones; never one that cuts a door or the
                    // stairs off from the rest of the room (residents walk these rooms: Building/Model/HomeNav.cs)
                    cand = cand.OrderBy(c => c.Score + rnd.NextDouble() * 0.8).ToList();
                    foreach (var (x, z, rot, _) in cand.Take(8))
                    {
                        var p = m.AddProp(item.Prop, level, x, z, rot);
                        if (p == null) continue;
                        if (guard && info.Solid && !info.Flat && !WaysJoined(m, level, tiles, ways)) { m.RemoveProp(p.Uid); continue; }
                        placed++;
                        // (the row behind desks in rows stays free: one sits down from it)
                        if (item.Mode == FurnishMode.Facing)
                        {
                            var (fx, fz) = LotModel.PropFront(p);
                            foreach (var t in m.FootprintTiles(p)) reserved.Add((t.X - fx, t.Z - fz));
                        }
                        // (beside the board: the way round its far end in to where one sits stays free)
                        if (item.Mode == FurnishMode.Beside && Anchor(m, level, tiles, item) is Prop a)
                            foreach (var t in BesideWay(m, a, p)) reserved.Add(t);
                        break;
                    }
                }
            }
            return placed;
        }

        static IEnumerable<(int X, int Z, int Rot, double Score)> Candidates(LotModel m, int roomId, int level, HashSet<(int X, int Z)> tiles,
            HashSet<(int, int)> reserved, PropInfo info, FurnishItem item)
        {
            var b = m.Bounds(roomId).Value;
            float cx = b.X + b.W * 0.5f, cz = b.Z + b.D * 0.5f;
            Prop anchor = null;
            if (item.Mode is FurnishMode.NextTo or FurnishMode.Facing or FurnishMode.Beside)
            {
                anchor = Anchor(m, level, tiles, item);
                if (anchor == null) yield break;
            }
            var anchorTiles = anchor != null ? m.FootprintTiles(anchor).ToHashSet() : null;
            // (facing it: the anchor's front, its front row, and its middle across the room)
            var (afx, afz) = anchor != null ? LotModel.PropFront(anchor) : (0, 0);
            int anchorRow = anchorTiles?.Max(t => t.X * afx + t.Z * afz) ?? 0;
            double anchorMid = anchorTiles?.Average(t => t.X * -afz + t.Z * afx) ?? 0;
            int acrossMin = anchorTiles?.Min(t => t.X * -afz + t.Z * afx) ?? 0, acrossMax = anchorTiles?.Max(t => t.X * -afz + t.Z * afx) ?? 0;
            // (where one sits at a desk: in front of it)
            var sitAt = anchor != null && SitInFront.Contains(anchor.Id) ? anchorTiles.Select(t => (t.X + afx, t.Z + afz)).ToHashSet() : null;

            for (int rot = 0; rot < 4; rot++)
            {
                var (w, d) = LotModel.Footprint(info, rot);
                for (int z = b.Z; z <= b.Z + b.D - d; z++)
                    for (int x = b.X; x <= b.X + b.W - w; x++)
                    {
                        var p = new Prop { Uid = -99, Id = info.Id, Level = level, X = x, Z = z, Rot = rot };
                        var fp = m.FootprintTiles(p).ToList();
                        if (fp.Any(t => !tiles.Contains(t))) continue;
                        if (!info.Flat && fp.Any(t => reserved.Contains(t))) continue;
                        if (!m.PropFits(p)) continue;
                        var (fx, fz) = LotModel.PropFront(p);
                        // the back side: every footprint tile on the back must touch solid wall (no opening; tall things avoid windows)
                        bool backOnWall = true;
                        foreach (var t in fp)
                        {
                            var back = (t.X - fx, t.Z - fz);
                            if (fp.Contains(back)) continue;
                            var e = EdgeBetween(level, t, back);
                            if (!m.IsWall(e) || (m.Openings.TryGetValue(e, out var o) && (o.Kind == "door" || info.Tall))) { backOnWall = false; break; }
                        }
                        // the front must not face straight into a wall for wall pieces (it would be backwards)
                        double distC = Math.Abs(x + w * 0.5 - cx) + Math.Abs(z + d * 0.5 - cz);
                        switch (item.Mode)
                        {
                            case FurnishMode.Wall:
                                if (!backOnWall) continue;
                                yield return (x, z, rot, -distC * 0.1 + (IsCorner(m, roomId, level, fp) ? 0.6 : 0));
                                break;
                            case FurnishMode.WallMiddle:
                            {
                                if (!backOnWall) continue;
                                // the room in front of it (along its facing, to the far side of the room's bounds), and how
                                // far it stands from the middle of its wall
                                int depth = fx > 0 ? b.X + b.W - (x + w) : fx < 0 ? x - b.X : fz > 0 ? b.Z + b.D - (z + d) : z - b.Z;
                                double off = fx != 0 ? Math.Abs(z + d * 0.5 - cz) : Math.Abs(x + w * 0.5 - cx);
                                yield return (x, z, rot, -depth + off * 0.6);
                                break;
                            }
                            case FurnishMode.Corner:
                                if (!IsCorner(m, roomId, level, fp)) continue;
                                yield return (x, z, rot, info.Place == PropPlace.Wall && !backOnWall ? 5 : 0);
                                break;
                            case FurnishMode.Center:
                                if (info.Place == PropPlace.Wall && !backOnWall) continue;
                                // keep a walkway along the walls when the room is big enough
                                int margin = Math.Min(x - b.X, Math.Min(z - b.Z, Math.Min(b.X + b.W - (x + w), b.Z + b.D - (z + d))));
                                yield return (x, z, rot, distC + (margin == 0 && b.W > 3 && b.D > 3 ? 3 : 0) + (rot % 2 != (b.W >= b.D ? 0 : 1) ? 0.5 : 0));
                                break;
                            case FurnishMode.Facing:
                            {
                                if (fx != -afx || fz != -afz) continue;
                                // rows 2, 4, ... in front of the anchor; the row behind each stays free (one sits down from it)
                                int row = fp.Min(t => t.X * afx + t.Z * afz) - anchorRow;
                                if (row < 2 || row % 2 != 0) continue;
                                if (fp.Any(t => !tiles.Contains((t.X + afx, t.Z + afz)) || reserved.Contains((t.X + afx, t.Z + afz)))) continue;
                                double across = fp.Average(t => t.X * -afz + t.Z * afx) - anchorMid;
                                yield return (x, z, rot, row + Math.Abs(across) * 0.3);
                                break;
                            }
                            case FurnishMode.NextTo:
                                // adjacent to the anchor and facing it (at a desk: where one sits at it)
                                bool faces = fp.Any(t => anchorTiles.Contains((t.X + fx, t.Z + fz)));
                                if (!faces) continue;
                                yield return (x, z, rot, sitAt == null || fp.Any(sitAt.Contains) ? 0 : 2);
                                break;
                            case FurnishMode.Beside:
                            {
                                // a row out from the anchor, facing back toward its wall, off to its side as near it as it
                                // goes, with room to sit between it and the wall
                                if (fx != -afx || fz != -afz) continue;
                                if (fp.Min(t => t.X * afx + t.Z * afz) - anchorRow != 1) continue;
                                if (fp.Any(t => !tiles.Contains((t.X + fx, t.Z + fz)) || reserved.Contains((t.X + fx, t.Z + fz)) || anchorTiles.Contains((t.X + fx, t.Z + fz)))) continue;
                                if (BesideWay(m, anchor, p).Any(t => !tiles.Contains(t) || reserved.Contains(t))) continue;
                                int lo = fp.Min(t => t.X * -afz + t.Z * afx), hi = fp.Max(t => t.X * -afz + t.Z * afx);
                                yield return (x, z, rot, lo > acrossMax ? lo - acrossMax : acrossMin - hi);
                                break;
                            }
                            default:
                                yield return (x, z, rot, backOnWall ? 0 : 1);
                                break;
                        }
                    }
            }
        }

        /// <summary>The latest piece of the item's anchor kind in the room.</summary>
        static Prop Anchor(LotModel m, int level, HashSet<(int X, int Z)> tiles, FurnishItem item) =>
            m.Props.Where(p => p.Level == level && p.Id == item.NextTo && m.FootprintTiles(p).Any(tiles.Contains)).LastOrDefault();

        /// <summary>What stays free round a piece standing Beside its anchor (a row out, facing back toward the wall): the
        /// way in to where one sits, between it and the wall, round its end away from the anchor (the tile beyond that end
        /// in its row and the one against the wall).</summary>
        static IEnumerable<(int X, int Z)> BesideWay(LotModel m, Prop anchor, Prop p)
        {
            var (afx, afz) = LotModel.PropFront(anchor);
            int Across((int X, int Z) t) => t.X * -afz + t.Z * afx;
            int aMax = m.FootprintTiles(anchor).Max(Across);
            var fp = m.FootprintTiles(p).ToList();
            int row = fp[0].X * afx + fp[0].Z * afz;
            int lo = fp.Min(Across), hi = fp.Max(Across);
            int c = lo > aMax ? hi + 1 : lo - 1;
            (int, int) At(int across, int r) => (across * -afz + r * afx, across * afx + r * afz);
            yield return At(c, row);
            yield return At(c, row - 1);
        }

        /// <summary>Desks one sits at from their front: their chair goes there.</summary>
        static readonly HashSet<string> SitInFront = new() { "desk", "teacher_desk" };

        static Edge EdgeBetween(int level, (int X, int Z) a, (int X, int Z) b)
        {
            if (a.X != b.X) return new Edge(level, Math.Max(a.X, b.X), a.Z, true);
            return new Edge(level, a.X, Math.Max(a.Z, b.Z), false);
        }

        static bool IsCorner(LotModel m, int roomId, int level, List<(int X, int Z)> fp)
        {
            foreach (var t in fp)
            {
                int walls = 0;
                bool wx = m.RoomAt(level, t.X - 1, t.Z) != roomId || m.RoomAt(level, t.X + 1, t.Z) != roomId;
                bool wz = m.RoomAt(level, t.X, t.Z - 1) != roomId || m.RoomAt(level, t.X, t.Z + 1) != roomId;
                if (wx) walls++;
                if (wz) walls++;
                if (walls == 2) return true;
            }
            return false;
        }

        /// <summary>Furnishes every room of the lot.</summary>
        public static void FurnishAll(LotModel m, int seed)
        {
            foreach (var id in m.Rooms.Keys.ToList()) Furnish(m, id, seed);
        }
    }
}
