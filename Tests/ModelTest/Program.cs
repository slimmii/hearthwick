// Engine-free checks: the lot model (rooms, walls, openings, props, roofs, save round trip), the furnisher, every
// template on every lot size of the world, and the world generator (flat lots above water, rivers that only flow
// downhill, towns with houses, a railway that is gentle, level at its stations and only crosses water on bridges, pig
// pens and pastures on dry, gentle ground clear of everything else).
// `dotnet run -c Release` in this folder; tools/ci.sh runs it. Exit code 1 on any failure.
//   --seed=N         another world        --map=out.png   also draws the generated map (WorldMap.cs)
//   --world-only     only the world checks       --sites   lists the towns, set pieces and roads
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Building.Model;
using Hearthwick.World;

static class Program
{
    static int failed, passed;

    static void Check(bool ok, string what)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL: " + what); }
    }

    static int Main(string[] args)
    {
        foreach (var a in args)
        {
            if (a.StartsWith("--seed=")) seed = int.Parse(a[7..]);
            if (a.StartsWith("--map=")) mapPath = a[6..];
        }
        WorldLayout.Build(seed);
        if (args.Contains("--sites"))
        {
            foreach (var st in WorldLayout.Sites) Console.WriteLine($"site {st.Id} {st.Kind} ({st.Center.X:0}, {st.Center.Z:0}) r {st.Radius}");
            foreach (var t in WorldLayout.Towns) Console.WriteLine($"town {t.Name} ({t.Center.X:0}, {t.Center.Z:0}) lots {t.Lots.Count} station ({t.Station?.Center.X:0}, {t.Station?.Center.Z:0})");
            foreach (var r in WorldLayout.Roads) Console.WriteLine($"road {r.Name} {r.Points.Count} pts from ({r.Points[0].X:0}, {r.Points[0].Z:0}) to ({r.Points[^1].X:0}, {r.Points[^1].Z:0})");
            foreach (var r in WorldLayout.Roads)
            {
                float len = WorldLayout.PolyLength(r.Points);
                bool wet = false;
                for (float s = 0; s < len; s += 1f)
                {
                    var p = WorldLayout.PolyAt(r.Points, s);
                    bool now = WorldLayout.RiverEdgeDist(p) < 0;
                    if (now && !wet) Console.WriteLine($"bridge {r.Name} over {(WorldLayout.RiverDist(p, out var rv, out _) < 99 ? rv.Name : "?")} at ({p.X:0}, {p.Z:0})");
                    wet = now;
                }
            }
            var hf2 = WorldGen.Generate();
            foreach (var (a, b) in hf2.RailBridges) { var p = WorldLayout.Rail.At((a + b) / 2); Console.WriteLine($"rail bridge {a:0}..{b:0} m at ({p.X:0}, {p.Z:0})"); }
            return 0;
        }
        if (args.Contains("--world-only")) { World(); Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed"); return failed == 0 ? 0 : 1; }
        Rooms();
        Openings();
        UpperFloors();
        Props();
        Roofs();
        Fences();
        Furnishing();
        TemplatesOnEveryLot();
        World();
        Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed");
        return failed == 0 ? 0 : 1;
    }

    static void Rooms()
    {
        var m = new LotModel(14, 12);
        int id = m.AddRoom(0, new Rect(3, 3, 5, 4), "living");
        Check(id != 0, "a room is drawn");
        Check(m.TileCount(id) == 20, "the room has 20 tiles");
        Check(m.Walls(0).Count() == 18, $"a 5x4 room has 18 wall edges (got {m.Walls(0).Count()})");
        Check(m.Walls(0).All(m.IsExterior), "all of a lone room's walls are outside walls");
        Check(m.Bounds(id) == new Rect(3, 3, 5, 4), "bounds");
        // drawing over part of it takes those tiles
        int k = m.AddRoom(0, new Rect(6, 3, 3, 4), "kitchen");
        Check(m.TileCount(id) == 12 && m.TileCount(k) == 12, "the new room takes the overlapping tiles");
        Check(m.Walls(0).Count(e => !m.IsExterior(e)) == 4, "an inside wall of 4 edges between them");
        // out of bounds is clipped
        int o = m.AddRoom(0, new Rect(12, 10, 5, 5), "storage");
        Check(o != 0 && m.TileCount(o) == 4, "a room past the lot's edge is clipped");
        m.EraseTiles(0, new Rect(0, 0, 14, 12));
        Check(m.Rooms.Count == 0 && !m.HasAnyRoom(0), "erasing everything removes the rooms");
    }

    static void Openings()
    {
        var m = new LotModel(14, 12);
        int a = m.AddRoom(0, new Rect(3, 3, 5, 4), "living");
        var doors = m.Openings.Where(o => o.Value.Kind == "door").ToList();
        Check(doors.Count == 1, $"a new ground floor room gets one front door (got {doors.Count})");
        Check(doors.Count == 1 && !doors[0].Key.Vertical && doors[0].Key.Z == 3, "the door is on the front wall (facing the road)");
        Check(m.Openings.Count(o => o.Value.Kind == "window") >= 2, "and some windows");
        int b = m.AddRoom(0, new Rect(8, 3, 3, 4), "kitchen");
        var inner = m.Openings.Where(o => o.Value.Kind == "door" && !m.IsExterior(o.Key)).ToList();
        Check(inner.Count == 1, $"the neighbour gets a door between the rooms (got {inner.Count})");
        Check(m.Openings.Count(o => o.Value.Kind == "door" && m.IsExterior(o.Key)) == 1, "the connected room needs no second front door");
        Check(!m.SetOpening(new Edge(0, 5, 5, false), "door"), "no door in the middle of a room");
        var inside = inner[0].Key;
        Check(!m.SetOpening(inside, "window"), "no window in an inside wall");
        // erasing a room removes its openings
        m.DeleteRoom(b);
        Check(m.Openings.Keys.All(m.IsWall), "openings only on walls after deleting a room");
        Check(m.Openings.All(o => o.Value.Kind != "window" || m.IsExterior(o.Key)), "windows only outside");
    }

    static void UpperFloors()
    {
        var m = new LotModel(14, 12);
        m.AddRoom(0, new Rect(3, 3, 4, 4), "living");
        int up = m.AddRoom(1, new Rect(2, 2, 6, 6), "bedroom");
        Check(up != 0 && m.TileCount(up) == 16, "an upper room only covers tiles above rooms");
        Check(m.AddRoom(1, new Rect(10, 10, 2, 2), "bedroom") == 0, "no upper room over nothing");
        m.EraseTiles(0, new Rect(3, 3, 2, 4));
        Check(m.TileCount(up) == 8, "erasing below removes the floor above too");
        Check(m.Openings.Keys.All(e => e.Level != 1 || m.IsWall(e)), "upper openings stay on walls");
    }

    static void Props()
    {
        var m = new LotModel(14, 12);
        m.AddRoom(0, new Rect(3, 3, 5, 4), "living");
        Check(m.AddProp("table", 0, 4, 4, 0) != null, "a table inside");
        Check(m.AddProp("table", 0, 4, 4, 0) == null, "not on top of another");
        Check(m.AddProp("rug", 0, 4, 4, 0) != null, "a rug can lie under it");
        Check(m.AddProp("table", 0, 0, 0, 0) == null, "indoor furniture not outside");
        Check(m.AddProp("bush", 0, 0, 0, 0) != null, "a bush outside");
        Check(m.AddProp("bush", 0, 4, 5, 0) == null, "not a bush inside");
        Check(m.AddProp("hedge", 0, 2, 0, 1, check: false) != null && LotModel.FromJson(m.ToJson()).Fences.TryGetValue(new Edge(0, 2, 0, true), out var oh) && oh.Style == "hedge",
            "a hedge prop of an old save becomes a piece of hedge on its tile's edge");
        m.Props.RemoveAll(p => p.Id == "hedge");
        Check(m.AddProp("fence", 0, 1, 0, 0, check: false) != null && LotModel.FromJson(m.ToJson()) is var old && old.Props.All(p => p.Id != "fence")
            && old.Fences.ContainsKey(new Edge(0, 1, 0, false)), "a fence prop of an old save becomes a fence piece on its tile's front edge");
        m.Props.RemoveAll(p => p.Id == "fence");
        Check(m.AddProp("bed", 0, 7, 3, 1) == null, "a 2-tile bed sticking out of the room does not fit");
        var p = m.AddProp("bed", 0, 6, 5, 1);
        Check(p != null && m.FootprintTiles(p).Count() == 2, "rotated bed: footprint 2x1");
        m.EraseTiles(0, new Rect(6, 5, 2, 1));
        Check(!m.Props.Contains(p), "furniture goes with its floor");
    }

    static void Fences()
    {
        var m = new LotModel(12, 10);
        Check(m.FenceRect(new Rect(1, 1, 4, 3)) == 14, "a 4x3 pen takes 14 fence pieces");
        var pens = m.Pens();
        Check(pens.Count == 1 && pens[0].Tiles.Count == 12, "the fenced rectangle is one pen of 12 tiles");
        Check(m.PenAt(2, 2) != null && m.PenAt(6, 2) == null, "tiles inside the fence are in the pen, the ones outside are not");
        var gate = new Edge(0, 2, 1, false);
        Check(m.SetFence(gate, gate: true) && m.Pens()[0].Gates.Count == 1, "a fence piece becomes the pen's gate");
        Check(m.Barrier(gate), "a shut gate stops an animal");
        m.Fences[gate].Open = true;
        Check(!m.Barrier(gate) && m.Pens().Count == 1, "an open gate lets it through, and the pen is still a pen");
        Check(LotModel.FromJson(m.ToJson()).Fences[gate] is { Gate: true, Open: true }, "gates are saved, open or shut");
        m.RemoveFence(new Edge(0, 1, 2, true));
        Check(m.Pens().Count == 0, "a gap in the fence: no pen");
        m.SetFence(new Edge(0, 1, 2, true));
        // a pen against the house: the wall closes it
        int room = m.AddRoom(0, new Rect(6, 1, 4, 3), "living");
        Check(!m.SetFence(new Edge(0, 7, 2, true)), "no fence inside a room");
        Check(!m.SetFence(new Edge(0, 6, 1, true)), "no fence where a wall is");
        var w = new LotModel(12, 10);
        w.AddRoom(0, new Rect(0, 0, 4, 4), "living");
        w.FenceRect(new Rect(4, 0, 3, 4));
        Check(w.Pens().Count == 1 && w.Pens()[0].Tiles.Count == 12 && !w.Fences.ContainsKey(new Edge(0, 4, 1, true)), "a house wall closes one side of a pen");
        // on the lot's outline, and a room drawn over a fence
        var o = new LotModel(6, 6);
        Check(o.FenceRect(new Rect(0, 0, 6, 6)) == 24 && o.Pens().Count == 1 && o.Pens()[0].Tiles.Count == 36, "the whole lot can be one pen");
        Check(!o.SetFence(new Edge(0, 6, 0, false)) && !o.SetFence(new Edge(1, 0, 0, false)), "no fence off the grid or upstairs");
        o.AddRoom(0, new Rect(0, 0, 2, 2), "living");
        Check(o.Fences.Keys.All(o.CanFence) && !o.Fences.ContainsKey(new Edge(0, 0, 0, false)), "a room drawn over a fence takes its place");
        o.EraseTiles(0, new Rect(3, 3, 3, 3));
        Check(!o.Fences.ContainsKey(new Edge(0, 5, 6, false)) && o.Fences.ContainsKey(new Edge(0, 2, 6, false)), "erasing takes the fences round the erased tiles");
        o.Clear();
        Check(o.IsEmpty, "an emptied lot has no fences");
        // pens drawn like rooms: one next to (or over) another joins it, erasing cuts a piece out
        var j = new LotModel(14, 12);
        j.FenceRect(new Rect(1, 1, 5, 5));
        j.FenceRect(new Rect(6, 2, 2, 2));
        Check(j.Pens().Count == 1 && j.Pens()[0].Tiles.Count == 29, $"a small pen drawn next to a big one joins it ({j.Pens().Count} pens)");
        Check(!j.Fences.ContainsKey(new Edge(0, 6, 2, true)) && j.Fences.ContainsKey(new Edge(0, 6, 1, true)), "only the fence between them goes");
        j.FenceRect(new Rect(4, 4, 4, 4));
        Check(j.Pens().Count == 1 && j.Pens()[0].Tiles.Count == 29 + 16 - 4, "one drawn over a corner of it joins it too");
        j.FenceRect(new Rect(10, 8, 2, 2));
        Check(j.Pens().Count == 2, "a pen drawn apart stays a pen of its own");
        j.EraseTiles(0, new Rect(1, 1, 2, 5));
        Check(j.Pens().Count == 2 && j.Pens().Max(p => p.Tiles.Count) == 41 - 10, "erasing a strip cuts it out of the pen, and the rest is closed again");
        var inn = new LotModel(12, 12);
        inn.FenceRect(new Rect(1, 1, 8, 8));
        Check(inn.FenceRect(new Rect(3, 3, 2, 2)) == 8 && inn.Pens().Count == 2 && inn.PenAt(3, 3).Tiles.Count == 4, "a pen drawn inside a pen divides it");
        Check(inn.FenceRect(new Rect(1, 1, 3, 8)) > 0 && inn.Pens().Count == 3 && inn.PenAt(1, 1).Tiles.Count == 24, "a strip drawn along the inside splits the pen (and the small pen it runs over)");
        inn.FenceRect(new Rect(8, 4, 3, 2));
        Check(inn.PenAt(10, 4) == inn.PenAt(8, 8) || inn.PenAt(10, 4).Tiles.Count == inn.PenAt(8, 8).Tiles.Count, "one drawn over the edge still joins");
        var er = new LotModel(10, 10);
        er.AddRoom(0, new Rect(1, 1, 3, 3), "living");
        er.AddProp("bush", 0, 6, 6, 0);
        er.AddProp("bush", 0, 8, 8, 0);
        er.EraseTiles(0, new Rect(5, 5, 3, 3));
        Check(er.Props.Count == 1 && er.Props[0].X == 8 && er.Rooms.Count == 1, "erasing takes the garden furniture in the rectangle, and only that");
        var hd = new LotModel(8, 8);
        hd.FenceRect(new Rect(1, 1, 3, 3), -1, "hedge");
        hd.SetFence(new Edge(0, 2, 1, false), gate: true);
        Check(hd.Pens().Count == 1 && hd.Pens()[0].Gates.Count == 1 && hd.Fences.Values.All(x => x.Style == "hedge"), "a hedge closes a pen like a fence, gate and all");
        Check(LotModel.FromJson(hd.ToJson()).Fences.Values.All(x => x.Style == "hedge"), "hedges are saved as hedges");
        var f = new LotModel(6, 6);
        f.SetFence(new Edge(0, 2, 2, false));
        Check(!f.IsEmpty && f.Pens().Count == 0, "one fence piece: the lot is not empty, and there is no pen");
        Check(room != 0, "the room was drawn");
    }

    static void Roofs()
    {
        var m = new LotModel(14, 12);
        m.AddRoom(0, new Rect(2, 2, 6, 4), "living");
        m.AddRoom(0, new Rect(8, 2, 3, 7), "kitchen");   // an L
        var rects = m.RoofRects(0);
        int covered = rects.Sum(r => r.Area);
        Check(covered == 24 + 21, $"roof rectangles cover every roof tile once (got {covered})");
        var tiles = new HashSet<(int, int)>();
        bool disjoint = true;
        foreach (var r in rects) for (int z = r.Z; z < r.Z + r.D; z++) for (int x = r.X; x < r.X + r.W; x++) if (!tiles.Add((x, z))) disjoint = false;
        Check(disjoint, "roof rectangles do not overlap");
        m.AddRoom(1, new Rect(2, 2, 6, 4), "bedroom");
        Check(m.RoofRects(0).Sum(r => r.Area) == 21, "tiles under an upper floor get no roof");
        Check(m.RoofRects(1).Sum(r => r.Area) == 24, "the upper floor has its own roof");
    }

    static void Furnishing()
    {
        foreach (var rt in RoomTypes.All.All)
        {
            var m = new LotModel(14, 12);
            int id = m.AddRoom(0, new Rect(3, 3, 6, 5), rt.Id);
            int n = Furnisher.Furnish(m, id, 3);
            int minWanted = rt.Recipe.Where(i => i.Min > 0 && i.Mode != FurnishMode.NextTo).Sum(i => 1);
            Check(n >= Math.Min(minWanted, 3), $"{rt.Id}: furnished with {n} things");
            Check(m.Props.All(p => m.PropFits(p, ignoreOverlap: false)), $"{rt.Id}: everything fits, nothing overlaps");
            var doorTiles = m.Openings.Where(o => o.Value.Kind == "door").Select(o => m.RoomAt(0, o.Key.B.X, o.Key.B.Z) == id ? o.Key.B : o.Key.A).ToHashSet();
            bool clear = m.Props.Where(p => !PropInfos.Get(p.Id).Flat).SelectMany(m.FootprintTiles).All(t => !doorTiles.Contains(t));
            Check(clear, $"{rt.Id}: the doorways stay free");
            int again = Furnisher.Furnish(m, id, 3);
            Check(again == n, $"{rt.Id}: furnishing is deterministic and replaces what was there ({again} vs {n})");
        }
    }

    static void TemplatesOnEveryLot()
    {
        foreach (var t in Templates.All.All)
            foreach (var size in WorldLayout.Lots.Select(l => (l.Width, l.Depth)).Distinct())
            {
                var m = new LotModel(size.Width, size.Depth);
                try { Templates.Apply(m, t.Id, 1); }
                catch (Exception e) { Check(false, $"{t.Id} on {size}: {e.Message}"); continue; }
                string tag = $"{t.Id} on {size.Width}x{size.Depth}";
                Check(m.Rooms.Count > 0, $"{tag}: has rooms");
                Check(m.Openings.Any(o => o.Value.Kind == "door" && o.Key.Level == 0 && m.IsExterior(o.Key)), $"{tag}: has a front door");
                Check(m.Props.All(p => m.PropFits(p, ignoreOverlap: true)), $"{tag}: every prop stands somewhere valid");
                foreach (var st in m.Props.Where(p => PropInfos.Get(p.Id).Stairs))
                    Check(m.StairHoles(st.Level + 1).Count == 2, $"{tag}: stairs open the floor above");
                var round = LotModel.FromJson(m.ToJson());
                Check(round.ToJson().ToJsonString() == m.ToJson().ToJsonString(), $"{tag}: save round trip");
            }
    }

    static void World()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long tLayout = sw.ElapsedMilliseconds;
        Console.WriteLine("layout: " + WorldLayout.BuildReport);
        var hf = WorldGen.Generate();
        Console.WriteLine($"world {seed}: layout {tLayout} ms, heights {sw.ElapsedMilliseconds - tLayout} ms; {WorldLayout.Towns.Count} towns, " +
            $"{WorldLayout.Lots.Count} lots, {WorldLayout.Roads.Count} roads, {WorldLayout.Rivers.Count} rivers, {WorldLayout.Fields.Count} fields, " +
            $"railway {WorldLayout.Rail.Length:0} m with {WorldLayout.Rail.Stations.Count} stations, {hf.RailBridges.Count} rail bridges");
        foreach (var t in WorldLayout.Towns)
            Console.WriteLine($"  {t.Name}{(t.Port ? " (port)" : "")} at ({t.Center.X:0}, {t.Center.Z:0}) r {t.Radius:0}: {t.Lots.Count} lots, station {(t.Station != null ? $"at {t.Station.Along:0} m" : "NONE")}");
        foreach (var r in WorldLayout.Rivers) Console.WriteLine($"  river {r.Name}: {r.Length:0} m");
        foreach (var lot in WorldLayout.Lots)
        {
            var (ex, ez) = WorldLayout.LotExtent(lot);
            float min = float.MaxValue, max = float.MinValue;
            for (float x = -ex / 2; x <= ex / 2; x += 1f)
                for (float z = -ez / 2; z <= ez / 2; z += 1f)
                {
                    float h = hf.Height(lot.Center.X + x, lot.Center.Z + z);
                    min = Math.Min(min, h); max = Math.Max(max, h);
                }
            Check(max - min < 0.35f, $"lot {lot.Id} is flat (spread {max - min:0.00} m)");
            Check(float.IsNaN(hf.WaterAt(lot.Center.X, lot.Center.Z)), $"lot {lot.Id} is dry");
        }
        Check(float.IsNaN(hf.WaterAt(WorldLayout.Spawn.X, WorldLayout.Spawn.Z)), "the spawn point is dry");
        for (int r = 0; r < hf.RiverLevels.Count; r++)
        {
            var lv = hf.RiverLevels[r];
            bool downhill = true;
            for (int i = 1; i < lv.Length; i++) if (lv[i] > lv[i - 1] + 1e-4f) downhill = false;
            Check(downhill, $"river {WorldLayout.Rivers[r].Name} only flows downhill");
            Check(lv[^1] <= WorldLayout.WaterLevel + 0.01f, $"river {WorldLayout.Rivers[r].Name} reaches the lake or the sea");
        }
        Check(!float.IsNaN(hf.WaterAt(WorldLayout.LakeCenter.X, WorldLayout.LakeCenter.Z)), "the lake has water");
        Check(!float.IsNaN(hf.WaterAt(0, 960)), "there is a sea in the south");
        Check(WorldLayout.Rivers.Count >= 3, "there are several rivers");
        // towns
        var gen = WorldLayout.Towns.Where(t => !t.Authored).ToList();
        Check(gen.Count >= 4, $"at least four generated towns (got {gen.Count})");
        Check(gen.Any(t => t.Port), "one of them is a port");
        Check(WorldLayout.Towns.Select(t => t.Name).Distinct().Count() == WorldLayout.Towns.Count, "town names are unique");
        foreach (var t in gen)
        {
            Check(t.Lots.Count >= 6, $"{t.Name} has houses ({t.Lots.Count} lots)");
            Check(t.Lots.Any(l => l.Template == null), $"{t.Name} has an empty lot to build on");
            Check(t.Lots.Any(l => l.Template == "tavern"), $"{t.Name} has a tavern");
        }
        // lots do not overlap each other or the roads
        var lots = WorldLayout.Lots;
        for (int i = 0; i < lots.Count; i++)
        {
            for (int j = i + 1; j < lots.Count; j++)
                Check(!WorldLayout.InLot(lots[j].Center, lots[i], WorldLayout.LotExtent(lots[j]).X / 2), $"lots {lots[i].Id} and {lots[j].Id} are apart");
            foreach (var r in WorldLayout.Roads)
            {
                bool hit = false;
                float len = WorldLayout.PolyLength(r.Points);
                for (float s = 0; s < len; s += 1f) if (WorldLayout.InLot(WorldLayout.PolyAt(r.Points, s), lots[i], -0.5f)) hit = true;
                Check(!hit, $"road {r.Name} stays out of lot {lots[i].Id}");
            }
        }
        // the railway
        var rail = WorldLayout.Rail;
        Check(rail.Points.Count > 100, "there is a railway");
        Check(WorldLayout.Towns.All(t => t.Station != null), "every town has a station");
        float worstGrade = 0, minRadius = float.MaxValue, minLot = float.MaxValue;
        string nearLot = null, sharpAt = null;
        int wetTrack = 0;
        for (int i = 0; i < rail.Points.Count; i++)
        {
            float s = i * rail.StepLen;
            float g = Math.Abs(hf.RailAt(s + rail.StepLen) - hf.RailAt(s)) / rail.StepLen;
            worstGrade = Math.Max(worstGrade, g);
            if (i % 5 == 0)
            {
                // curve radius from three points 20 m apart
                var a = rail.At(s - 20); var b = rail.At(s); var c = rail.At(s + 20);
                float ab = (b - a).Length, bc = (c - b).Length, ca = (a - c).Length;
                float area2 = Math.Abs((b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X));
                if (area2 > 1e-3f && ab * bc * ca / (2 * area2) < minRadius) { minRadius = ab * bc * ca / (2 * area2); sharpAt = $"({b.X:0}, {b.Z:0}) at {s:0} m"; }
                var p = rail.Points[i];
                foreach (var l in lots) if (WorldLayout.LotDist(p, l) < minLot) { minLot = WorldLayout.LotDist(p, l); nearLot = l.Id; }
                if (!hf.OnRailBridge(s) && !float.IsNaN(hf.WaterAt(p.X, p.Z))) wetTrack++;
            }
        }
        Console.WriteLine($"  railway: worst grade {worstGrade * 100:0.0}%, tightest curve {minRadius:0} m {sharpAt}, nearest lot {minLot:0.0} m ({nearLot})");
        Check(worstGrade <= WorldGen.RailGrade + 0.002f, $"the railway is never steep (worst {worstGrade * 100:0.0}%)");
        Check(minRadius > 28f, $"the railway has no sharp curves (tightest {minRadius:0} m)");
        Check(minLot > 6f, $"the railway keeps clear of the lots (nearest {minLot:0.0} m)");
        Check(wetTrack == 0, $"the railway only crosses water on bridges ({wetTrack} wet points)");
        foreach (var st in rail.Stations)
        {
            float a = hf.RailAt(st.Along - StationSite.PlatformLength / 2), b = hf.RailAt(st.Along + StationSite.PlatformLength / 2);
            Check(Math.Abs(a - b) < 0.05f, $"{st.Name} station is level");
            Check(!hf.OnRailBridge(st.Along), $"{st.Name} station is on solid ground");
        }
        // pig pens and pastures (Livestock in WorldLayout.Gen.cs): enough of them, on dry, gentle ground clear of the rest
        var stock = WorldLayout.Sites.Where(s => s.Kind is "pig_pen" or "pasture" or "cow_pasture" && s.Id != s.Kind).ToList();
        int pens = stock.Count(s => s.Kind == "pig_pen");
        Check(pens >= 4, $"there are pig pens ({pens})");
        Check(stock.Count - pens >= 6, $"there are pastures for the sheep and the cows ({stock.Count - pens})");
        foreach (var s in stock)
        {
            var c = s.Center;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                var p = c + new P2(MathF.Cos(i * MathF.Tau / 16), MathF.Sin(i * MathF.Tau / 16)) * s.Radius * (i % 2 == 0 ? 1f : 0.5f);
                float h = hf.Height(p.X, p.Z);
                lo = Math.Min(lo, h); hi = Math.Max(hi, h);
            }
            Check(float.IsNaN(hf.WaterAt(c.X, c.Z)) && WorldLayout.RiverEdgeDist(c) > s.Radius, $"{s.Id} is dry");
            Check(hi - lo < s.Radius * 0.3f + 0.5f, $"{s.Id} is on gentle ground (spread {hi - lo:0.0} m)");
            Check(WorldLayout.RoadEdgeDist(c) > s.Radius && WorldLayout.RailDist(c) > s.Radius + 4f, $"{s.Id} is off the roads and the railway");
            Check(lots.All(l => WorldLayout.LotDist(c, l) > s.Radius + 2f), $"{s.Id} is clear of the houses");
            Check(WorldLayout.Fields.All(f =>
            {
                var l = WorldLayout.FieldLocal(c, f);
                float dx = Math.Max(0, Math.Abs(l.X) - f.W * 0.5f), dz = Math.Max(0, Math.Abs(l.Z) - f.D * 0.5f);
                return dx * dx + dz * dz > s.Radius * s.Radius;
            }), $"{s.Id} is clear of the fields");
            Check(WorldLayout.Sites.All(o => o == s || (o.Center - c).Length > o.Radius + s.Radius), $"{s.Id} is clear of the other set pieces");
        }
        if (mapPath != null) WorldMap.Save(hf, mapPath);
        PlayerPlots(hf);
    }

    /// <summary>Plots the player marks out (World/Plots.cs): where they may go, which way they face, and the pad they get
    /// (level, blended in, gone again without a trace when the plot is removed). Leaves the world as it found it.</summary>
    static void PlayerPlots(Heightfield hf)
    {
        const float T = WorldLayout.Tile;
        LotSite Over(float x0, float z0, float x1, float z1, int turns = 0) =>
            Plots.Make((int)MathF.Floor(x0 / T), (int)MathF.Floor(z0 / T), (int)MathF.Floor(x1 / T) - 1, (int)MathF.Floor(z1 / T) - 1, turns);

        var a = Plots.Make(0, 0, 9, 7, 1);
        Check(a.Width == 8 && a.Depth == 10 && a.Center == new P2(7.5f, 6f), $"a plot turned sideways swaps its sides (got {a.Width} x {a.Depth} at {a.Center.X}, {a.Center.Z})");
        Check(Plots.Problem(Plots.Make(0, 0, 3, 3, 0), hf, out _)?.StartsWith("Too small") == true, "a 4 x 4 plot is too small");
        Check(Plots.Problem(Plots.Make(0, 0, 30, 10, 0), hf, out _)?.StartsWith("Too big") == true, "a 31 tiles long plot is too big");
        var home = WorldLayout.Hearthwick.Lots[0];
        var (hx0, hz0, hx1, hz1) = Plots.Bounds(home);
        Check(Plots.Problem(Over(hx0 + 3, hz0 + 3, hx0 + 18, hz0 + 15), hf, out _)?.Contains(home.Name) == true, $"a plot over {home.Name} is refused");
        Check(Plots.Problem(Over(-8, -8, 8, 8), hf, out _) != null, "no plot on the plaza");
        var road = WorldLayout.Roads[0];
        var rp = WorldLayout.PolyAt(road.Points, 60f);
        var onRoad = Plots.Problem(Over(rp.X - 8, rp.Z - 8, rp.X + 8, rp.Z + 8), hf, out _);
        Check(onRoad != null && onRoad.Contains(road.Name), $"a plot across {road.Name} is refused (got '{onRoad}')");
        var lake = Plots.Problem(Over(WorldLayout.LakeCenter.X - 8, WorldLayout.LakeCenter.Z - 8, WorldLayout.LakeCenter.X + 8, WorldLayout.LakeCenter.Z + 8), hf, out _);
        Check(lake != null, "no plot in the lake");
        // the front faces the road it sits beside: King's Road runs west - east, somewhere along it no other road is near
        var near = new HashSet<int>();
        P2 kp = default;
        for (float s = 20; s < WorldLayout.PolyLength(road.Points) - 20; s += 10)
        {
            near.Clear();
            kp = WorldLayout.PolyAt(road.Points, s);
            WorldLayout.RoadsNear(kp, WorldLayout.Reach, near);
            if (near.Count == 1) break;
        }
        Check(Plots.FacingRoad(kp.X - 7, kp.Z - 20, kp.X + 7, kp.Z - 6, new P2(kp.X, kp.Z - 100)) == 2, $"a plot north of King's Road faces south, onto it (at {kp.X:0}, {kp.Z:0})");
        Check(Plots.FacingRoad(kp.X - 7, kp.Z + 6, kp.X + 7, kp.Z + 20, new P2(kp.X, kp.Z + 100)) == 0, "a plot south of King's Road faces north");
        Check(Plots.FacingRoad(-600, -900, -585, -885, new P2(-600, -800)) == 2, "with no road near, a plot faces the way it is told");

        // somewhere around Hearthwick a 10 x 10 plot fits
        LotSite free = null; float pad = 0;
        for (float z = -160; z <= 160 && free == null; z += 6)
            for (float x = -160; x <= 160 && free == null; x += 6)
            {
                var s = Over(x, z, x + 15, z + 15);
                if (Plots.Problem(s, hf, out pad) == null) free = s;
            }
        Check(free != null, "there is room for a new plot near Hearthwick");
        if (free == null) return;
        free.Id = "test_plot"; free.Name = "Test Plot";
        var range = Plots.SampleRange(hf, free);
        var before = (float[])hf.H.Clone();
        hf.LotHeight[free.Id] = pad;
        WorldLayout.AddLot(free);
        Plots.Stamp(hf, new[] { free }, range);
        var (x0, z0, x1, z1) = Plots.Bounds(free);
        float lo = float.MaxValue, hi = float.MinValue;
        for (float z = z0; z <= z1; z += 0.5f)
            for (float x = x0; x <= x1; x += 0.5f) { float h = hf.Height(x, z); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
        Check(hi - lo < 0.05f && MathF.Abs(lo - pad) < 0.05f, $"the plot's ground is level at its pad (spread {hi - lo:0.000} m, pad {pad:0.00}, ground {lo:0.00})");
        bool farSame = true, roadSame = true;
        int n = hf.N;
        for (int iz = 0; iz < n; iz++)
            for (int ix = 0; ix < n; ix++)
            {
                int i = iz * n + ix;
                if (hf.H[i] == before[i]) continue;
                var p = new P2(Heightfield.ToWorld(ix), Heightfield.ToWorld(iz));
                if (WorldLayout.LotDist(p, free) > Plots.Blend) farSame = false;
                if (WorldLayout.RoadEdgeDist(p) < 1f) roadSame = false;
            }
        Check(farSame, "a pad changes nothing farther than its blend");
        Check(roadSame, "a pad leaves the roads as they were");
        Check(Plots.Covers(free.Center, 0f) && !Plots.Covers(free.Center + new P2(0, 60), 0f), "the plot covers its own ground only");
        Check(Plots.Problem(Over(x0 + 3, z0 + 3, x0 + 15, z0 + 15), hf, out _)?.Contains("Test Plot") == true, "a second plot cannot overlap the first");
        WorldLayout.RemoveLot(free);
        Plots.Stamp(hf, Array.Empty<LotSite>(), range);
        hf.LotHeight.Remove(free.Id);
        bool restored = true;
        for (int i = 0; i < hf.H.Length && restored; i++) if (hf.H[i] != before[i]) restored = false;
        Check(restored, "removing the plot gives the ground back exactly");
        Check(!Plots.Covers(free.Center, 0f), "and the land is open again");
    }

    static int seed = WorldLayout.DefaultSeed;
    static string mapPath;
}
