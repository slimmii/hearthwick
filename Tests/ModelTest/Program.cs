// Engine-free checks: the lot model (rooms, walls, openings, props, roofs, save round trip), the furnisher, every
// template on every lot size of the world, and the world generator (flat lots above water, a river that only flows
// downhill). `dotnet run -c Release` in this folder; tools/ci.sh runs it. Exit code 1 on any failure.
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

    static int Main()
    {
        Rooms();
        Openings();
        UpperFloors();
        Props();
        Roofs();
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
        Check(m.AddProp("fence", 0, 0, 0, 0) != null, "a fence outside");
        Check(m.AddProp("fence", 0, 4, 5, 0) == null, "not a fence inside");
        Check(m.AddProp("bed", 0, 7, 3, 1) == null, "a 2-tile bed sticking out of the room does not fit");
        var p = m.AddProp("bed", 0, 6, 5, 1);
        Check(p != null && m.FootprintTiles(p).Count() == 2, "rotated bed: footprint 2x1");
        m.EraseTiles(0, new Rect(6, 5, 2, 1));
        Check(!m.Props.Contains(p), "furniture goes with its floor");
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
        var hf = WorldGen.Generate();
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
        bool downhill = true;
        for (int i = 1; i < hf.RiverLevel.Count; i++) if (hf.RiverLevel[i] > hf.RiverLevel[i - 1] + 1e-4f) downhill = false;
        Check(downhill, "the river only flows downhill");
        Check(!float.IsNaN(hf.WaterAt(WorldLayout.LakeCenter.X, WorldLayout.LakeCenter.Z)), "the lake has water");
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
    }
}
