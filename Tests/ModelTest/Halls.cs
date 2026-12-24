// The dwarves' city (Scripts/Dwarves/Model/HallsPlan.cs): `-- --halls` lays it out on 30 seeds (`--seed=N` one, `--seeds=1-8`
// those: several at once are quicker) and says what is wrong with it.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Building.Model;
using Hearthwick.Caves;
using Hearthwick.Dwarves.Model;
using Hearthwick.World;

static partial class Program
{
    static int HallsMain(string[] args)
    {
        int from = 1, to = 30, bad = 0;
        if (args.Any(a => a.StartsWith("--seed="))) from = to = seed;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
        for (int s = from; s <= to; s++)
        {
            WorldLayout.Build(s);
            var hf = WorldGen.Generate();
            var wrong = HallsProblems(hf, out string report);
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {s}: {report}{(wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong.Take(8)) : "")}");
        }
        Console.WriteLine(bad == 0 ? "every seed has its halls" : $"{bad} seeds do not");
        return bad == 0 ? 0 : 1;
    }

    static List<string> HallsProblems(Heightfield hf, out string report)
    {
        var bad = new List<string>();
        var p = HallsPlan.Get(hf);
        report = p?.Report ?? HallsPlan.Why;
        if (p == null) { bad.Add("no halls"); return bad; }
        // rock over every part of its air, off the caves, in the world
        var caves = CaveLayout.Get(hf);
        float thin = float.MaxValue;
        for (float z = p.HubZ - HallsPlan.HubR; z <= HallsPlan.End + 6f; z += 2f)
            for (float x = -60f; x <= 60f; x += 2f)
            {
                var q = p.ToWorld(x, z);
                float h = hf.Height(q.X, q.Z), top = float.NaN;
                for (float y = HallsPlan.Top + 40f; y > -3f; y -= 1f)
                    if (p.Holds(q.X, p.Floor + y, q.Z)) { top = p.Floor + y; break; }
                if (float.IsNaN(top)) continue;
                if (!WorldLayout.Inside(q.X, q.Z, WorldLayout.EdgeMargin)) { bad.Add($"out of the world at ({x:0}, {z:0})"); continue; }
                if (p.Hold.Local(q.X, q.Z).Z < HoldPlan.BackBack && z < HallsPlan.LandFrom) continue;    // (under the throne)
                thin = MathF.Min(thin, h - top);
                if (h - top < 1.5f) bad.Add($"only {h - top:0.0} m of rock over ({x:0}, {z:0})");
                for (float y = p.Floor; y < top; y += 6f) if (caves.At(q.X, y, q.Z, 3f) != null) bad.Add($"in a cave at ({x:0}, {z:0})");
            }
        report += $", {thin:0.0} m of rock at the least";
        // the homes: on the building grid, on their faces, none on another, each where the plan finds it again
        foreach (var s in p.Homes)
        {
            if (!p.Find(s, out int side, out int t, out int along)) { bad.Add($"{s.Id} is on no face"); continue; }
            if (p.Problem(s, p.Homes) is { } why) bad.Add($"{s.Id}: {why.English}");
            var back = p.Site(side, t, along, s.Width, s.Depth);
            if ((back.Center - s.Center).Length > 0.01f || back.Turns != s.Turns) bad.Add($"{s.Id} moves");
            var f = s.Center + WorldLayout.FrontDir(s.Turns) * (s.Depth * WorldLayout.Tile * 0.5f + 1f);
            if (MathF.Abs(p.FloorAt(f.X, p.StreetOf(s), f.Z) - p.StreetOf(s)) > 0.01f) bad.Add($"no street before {s.Id}");
            if (!p.Holds(s.Center.X, p.StreetOf(s) + 1f, s.Center.Z)) bad.Add($"{s.Id} is out of the halls");
        }
        if (p.Homes.Select(h => h.Id).Distinct().Count() != p.Homes.Count || p.Homes.Select(h => h.Name).Distinct().Count() != p.Homes.Count) bad.Add("two homes of one name");
        // the way in, and from the gate to every home and back, is walked on a floor
        void Walk((float X, float Y, float Z) a, (float X, float Y, float Z) b, string what)
        {
            var way = p.Way(a, b);
            float was = way[0].Y;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                var (u, v) = (way[i], way[i + 1]);
                float len = MathF.Sqrt((u.X - v.X) * (u.X - v.X) + (u.Z - v.Z) * (u.Z - v.Z));
                for (float d = 0f; d <= len; d += 0.25f)
                {
                    float k = len < 0.01f ? 0f : d / len, y = p.FloorAt(u.X + (v.X - u.X) * k, was, u.Z + (v.Z - u.Z) * k);
                    if (float.IsNaN(y) || MathF.Abs(y - was) > 0.5f) { bad.Add($"{what}: a step from {was - p.Floor:0.0} to {y - p.Floor:0.0}"); return; }
                    was = y;
                }
            }
            if (MathF.Abs(was - b.Y) > 0.7f) bad.Add($"{what}: comes out {was - b.Y:0.0} off");
        }
        var doors = p.Homes.Select(s => { var f = s.Center + WorldLayout.FrontDir(s.Turns) * (s.Depth * WorldLayout.Tile * 0.5f + 2f); return (s.Id, At: (f.X, p.StreetOf(s), f.Z)); }).ToList();
        for (int i = 0; i < doors.Count; i++)
        {
            Walk(p.GateIn, doors[i].At, $"the gate to {doors[i].Id}");
            Walk(doors[i].At, p.GateIn, $"{doors[i].Id} to the gate");
            Walk(doors[i].At, doors[(i * 7 + 5) % doors.Count].At, $"{doors[i].Id} to {doors[(i * 7 + 5) % doors.Count].Id}");
        }
        // everybody walks on a floor from stop to stop, and gets everywhere
        foreach (var a in p.Stops)
            foreach (int n in a.Next)
            {
                var b = p.Stops[n];
                float len = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)), was = a.Y;
                for (float d = 0f; d <= len; d += 0.25f)
                {
                    float u = len < 0.01f ? 0f : d / len;
                    var q = p.ToWorld(a.X + (b.X - a.X) * u, a.Z + (b.Z - a.Z) * u);
                    float y = p.FloorAt(q.X, p.Floor + was, q.Z) - p.Floor;
                    if (float.IsNaN(y) || MathF.Abs(y - was) > 0.5f) { bad.Add($"a step from {was:0.0} to {y:0.0} between ({a.X:0}, {a.Y:0}, {a.Z:0}) and ({b.X:0}, {b.Y:0}, {b.Z:0})"); break; }
                    was = y;
                }
                if (MathF.Abs(was - b.Y) > 0.7f) bad.Add($"({a.X:0}, {a.Z:0}) to ({b.X:0}, {b.Z:0}) comes out {was - b.Y:0.0} off");
            }
        var seen = new HashSet<int> { 0 };
        var todo = new Queue<int>(seen);
        while (todo.Count > 0) foreach (int n in p.Stops[todo.Dequeue()].Next) if (seen.Add(n)) todo.Enqueue(n);
        if (seen.Count != p.Stops.Count) bad.Add($"{p.Stops.Count - seen.Count} stops nobody gets to");
        // the way in from the gate, down to the street, without a step one cannot take
        float at = p.Hold.Ground;
        var way = new List<P2>();
        for (float d = 3f; d <= HallsPlan.HubIn; d += 0.25f) way.Add(p.Hold.ToWorld(0f, d));
        for (float z = p.HubZ; z <= 60f; z += 0.25f) way.Add(p.ToWorld(0f, z));
        foreach (var q in way)
        {
            float y = p.FloorAt(q.X, at, q.Z);
            if (float.IsNaN(y) || MathF.Abs(y - at) > 0.35f) { var (x, z) = p.Local(q.X, q.Z); bad.Add($"the way in breaks off at ({x:0}, {z:0}): {at - p.Floor:0.0} to {y - p.Floor:0.0}"); break; }
            if (!p.Holds(q.X, y + 1f, q.Z)) { bad.Add("the way in runs through rock"); break; }
            at = y;
        }
        // a free bay may be carved, one that is a home or has the stairs before it may not
        foreach (var b in p.Bays)
        {
            var s = p.Site(b.Side, b.Terrace, b.Index * HallsPlan.BayTiles, HallsPlan.BayTiles, HallsPlan.Deep);
            if (p.Problem(s, p.Homes) == null != (b.Kind == "free")) bad.Add($"bay {b.Side} {b.Terrace} {b.Index} ({b.Kind}) may {(b.Kind == "free" ? "not " : "")}be carved");
        }
        return bad;
    }

    /// <summary>What is carved out of the rock of the dwarves' halls: rooms with openings on the street alone, two floors at most,
    /// ready-made and rolled homes one can live in on every size of plot. show: prints some of them (--carve).</summary>
    static void RockStyles(bool show = false)
    {
        var m = new LotModel(8, 7) { Rock = true };
        int a = m.AddRoom(0, new Rect(0, 0, 5, 6), "living");
        Check(m.Rooms[a].Type == RockStyle.Room && m.Rooms[a].WallStyle == Styles.Hewn && m.Rooms[a].InteriorStyle == Styles.Dressed && m.Rooms[a].FloorStyle == Styles.Slabs, "a room carved in the halls is a dwarves' room of hewn stone");
        Check(m.Openings.Count > 0 && m.Openings.All(o => RockStyle.Opens(o.Key, o.Value.Kind)), "it opens on the street alone");
        Check(m.Openings.Any(o => o.Value.Kind == "door"), "it has a door on the street");
        Check(!m.SetOpening(new Edge(0, 2, 6, false), "window") && !m.SetOpening(new Edge(0, 0, 2, true), "door"), "no window or door into the bare rock");
        int b = m.AddRoom(0, new Rect(5, 0, 3, 7), "dwarf_cellar");
        Check(m.Rooms[b].Type == "dwarf_cellar" && m.Openings.Any(o => o.Value.Kind == "door" && !m.IsExterior(o.Key)), "the next room is joined to it by a door");
        Check(m.AddRoom(1, new Rect(0, 0, 8, 7), "dwarf_chamber") != 0 && m.AddRoom(2, new Rect(0, 0, 8, 7), "dwarf_chamber") == 0, "two floors fit under the next street");
        Check(m.AddRoundRoom(0, new Rect(0, 0, 4, 4), "dwarf_hall") == 0 && !m.SetFence(new Edge(0, 0, 0, false)) && m.AddProp("barrel", 0, 0, 6, 0) == null, "no towers, no fences, nothing outside the rooms");
        Check(LotModel.FromJson(m.ToJson()) is { Rock: false }, "that a lot is in the rock is not in its save");
        foreach (var rt in RoomTypes.All.All.Where(r => r.Rock))
        {
            Check(!rt.Sea && Styles.ForRock(rt.WallStyle) && rt.Recipe.All(i => PropInfos.Get(i.Prop) is { Sea: false } pi && pi.Place != PropPlace.Outdoor), $"the dwarves' {rt.Id} has furniture that stands in a room");
        }
        foreach (var id in new[] { Styles.Hewn, Styles.Dressed, Styles.Slabs }) Check(Styles.Offered(id, false, null, true) && !Styles.Offered(id, false) && !Styles.Offered(id, true), $"{id} is offered in the halls only");
        foreach (var id in new[] { "dwarf_chair", "dwarf_stool", "dwarf_bench" }) Check(Seating.IsSeat(id) && Seating.Body(id) != null, $"{id} is a seat");
        var kinds = new Dictionary<string, int>();
        foreach (var t in Templates.All.All.Where(t => t.Rock || t.Id == RandomBuilding.Id))
        {
            Check(t.Id == RandomBuilding.Id || !Templates.Apply(new LotModel(16, 14), t.Id, 1), $"{t.Id} is not built on land");
            for (int w = HallsPlan.PlotMin; w <= HallsPlan.PlotMax; w++)
                for (int d = HallsPlan.PlotMinDeep; d <= HallsPlan.Deep; d++)
                    for (int seed = 1; seed <= (t.Id == RandomBuilding.Id ? 6 : 2); seed++)
                    {
                        var s = new LotModel(w, d) { Rock = true };
                        string what = $"{t.Id} {seed} on {w} x {d}";
                        if (!Templates.Apply(s, t.Id, seed)) { Check(false, what + ": built"); continue; }
                        Check(RandomBuilding.Livable(s), what + " can be lived in");
                        Check(s.TopLevel < RockStyle.Floors && s.Openings.All(o => !s.IsExterior(o.Key) || RockStyle.Opens(o.Key, o.Value.Kind)), what + " fits its rock");
                        Check(s.Rooms.Values.All(r => RoomTypes.All.Get(r.Type).Rock && r.WallStyle == Styles.Hewn), what + " is of the dwarves' rooms");
                        Check(s.Props.Any(p => HomeNav.IsBed(p.Id)) || w * d < 28, what + " has a bed");
                        foreach (var p in s.Props) kinds[p.Id] = kinds.GetValueOrDefault(p.Id) + 1;
                        if (show && (w, d) == (8, 7)) { Console.WriteLine($"== {what}: {string.Join(", ", s.Rooms.Values.Select(r => $"{r.Id} {r.Type}"))}"); Draw(s); }
                    }
        }
        foreach (var p in PropInfos.All.All.Where(p => p.Rock)) Check(kinds.ContainsKey(p.Id), $"the dwarves' own homes have a {p.Id}");
        if (show) Console.WriteLine(string.Join(", ", kinds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
    }

    static void Draw(LotModel m)
    {
        for (int z = m.D - 1; z >= 0; z--)
        {
            string line = "";
            for (int l = 0; l <= Math.Max(0, m.TopLevel); l++)
            {
                for (int x = 0; x < m.W; x++)
                {
                    var p = m.PropAt(l, x, z);
                    line += $"{m.RoomAt(l, x, z)}{(p == null ? "...." : p.Id.Replace("dwarf_", "").PadRight(4)[..4])} ";
                }
                line += "  |  ";
            }
            Console.WriteLine(line);
        }
        Console.WriteLine("  " + string.Join(" ", m.Openings.Select(o => o.Value.Kind[..1] + o.Key)));
    }
}
