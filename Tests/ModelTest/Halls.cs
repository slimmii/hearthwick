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
        // the mine's yard and the stall, from the gate and back
        foreach (var (x, z, what) in new[] { (MinePlan.SmithX - 0.8f, MinePlan.SmithZ + 3.4f, "the toolsmith"), (MinePlan.OverseerX, MinePlan.OverseerZ + 1.9f, "the overseer"), (MinePlan.LiftX, MinePlan.LiftZ, "the mine's lift"), (MinePlan.DealerX, MinePlan.DealerZ + 3.3f, "the stall") })
        {
            var q = p.ToWorld(x, z);
            Walk(p.GateIn, (q.X, p.Floor, q.Z), $"the gate to {what}"); Walk((q.X, p.Floor, q.Z), p.GateIn, $"{what} to the gate");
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
        MineProblems(hf, p, bad, ref report);
        return bad;
    }

    /// <summary>The mine under the city: rock round all of it, off the caves, something to begin with in sight, every gem somewhere, and
    /// what is sent of it comes out as it went in.</summary>
    static void MineProblems(Heightfield hf, HallsPlan p, List<string> bad, ref string report)
    {
        var caves = CaveLayout.Get(hf);
        const float B = MinePlan.B;
        for (int i = -1; i <= MinePlan.NX; i += 2)
            for (int k = -10; k <= MinePlan.NZ; k += 2)
            {
                float x = MinePlan.X0 + i * B, z = MinePlan.Z0 + k * B;
                var q = p.ToWorld(x, z);
                if (!WorldLayout.Inside(q.X, q.Z, 4f)) { bad.Add($"the mine is out of the world at ({x:0}, {z:0})"); return; }
                if (hf.Height(q.X, q.Z) < p.Floor + MinePlan.Y0 + MinePlan.NY * B + 4f) { bad.Add($"no rock over the mine at ({x:0}, {z:0})"); return; }
                for (float y = MinePlan.Y0; y < 0f; y += 6f) if (caves.At(q.X, p.Floor + y, q.Z, 3f) != null) { bad.Add($"the mine is in a cave at ({x:0}, {z:0})"); return; }
            }
        var m = new MinePlan(WorldLayout.Seed, 3);
        int gems = 0, blocks = 0, sight = 0;
        float worth = 0f;
        var each = new int[MinePlan.Gems.Length];
        for (int at = 0; at < MinePlan.Count; at++)
        {
            if (!m.Breakable(at)) { if (m.GemAt(at) >= 0) bad.Add("a gem in a block that stays"); continue; }
            blocks++;
            if (m.GemAt(at) is not (>= 0 and int g)) continue;
            gems++; each[g]++;
            worth += Hearthwick.Bags.BagItems.All.Get(MinePlan.Gems[g].Item).Price;
            var (i, j, k) = MinePlan.Cell(at);
            if (m.Air(i + 1, j, k) || m.Air(i - 1, j, k) || m.Air(i, j + 1, k) || m.Air(i, j - 1, k) || m.Air(i, j, k + 1) || m.Air(i, j, k - 1)) sight++;
        }
        if (each.Any(n => n == 0)) bad.Add("no " + MinePlan.Gems[Array.IndexOf(each, 0)].Item + " in the mine");
        if (gems < blocks * 0.035f || gems > blocks * 0.075f) bad.Add($"{gems} gems in {blocks} blocks");
        if (sight < 8) bad.Add($"only {sight} gems to be seen from the galleries");
        report += $", the mine: {gems} gems ({string.Join(" ", each)}) in {blocks} blocks, {sight} in sight, {worth / blocks:0.00} coins a block";
        // the way in: from the station through the mouth, the galleries, down the ramp
        float was = MinePlan.StationY;
        foreach (float z in new[] { -4f, 1f, 3f, 12f, 20f, 23.5f })
            if (MathF.Abs(m.FloorAt(MinePlan.LiftX, MinePlan.StationY, z) - was) > 0.01f || !m.Air(MinePlan.CellAt(MinePlan.LiftX, was + 0.5f, MathF.Max(z, 0.6f)).I, MinePlan.Level, MinePlan.CellAt(0f, 0f, MathF.Max(z, 0.6f)).K)) bad.Add($"the mine's gallery is shut at z {z:0}");
        for (float z = MinePlan.RampZ0 + 0.2f; z < MinePlan.RampZ1; z += 0.4f)
        {
            float y = MinePlan.StationY + (MinePlan.RampY1 - MinePlan.StationY) * (z - MinePlan.RampZ0) / (MinePlan.RampZ1 - MinePlan.RampZ0);
            foreach (float up in new[] { 0.1f, 1.8f }) { var (i, j, k) = MinePlan.CellAt(MinePlan.RampX, y + up, z); if (!m.Air(i, j, k)) { bad.Add($"rock on the mine's ramp at z {z:0.0}"); z = 999f; break; } }
        }
        // the floor under what is in the air lies under it, and next below: from the floor up to the ceiling (where the camera is)
        for (int at = 0; at < MinePlan.Count; at++)
        {
            var (i, j, k) = MinePlan.Cell(at);
            float cx = MinePlan.X0 + (i + 0.5f) * B, cz = MinePlan.Z0 + (k + 0.5f) * B;
            if (!m.Air(i, j, k) || MathF.Abs(cx - MinePlan.RampX) < B && cz > MinePlan.RampZ0 && cz < MinePlan.RampZ1) continue;   // (over the ramp the steps are the floor)
            int low = j; while (m.Air(i, low - 1, k)) low--;
            foreach (float up in new[] { 0.05f, 0.75f, B - 0.05f })
            {
                float f = m.FloorAt(MinePlan.X0 + (i + 0.5f) * B, MinePlan.Y0 + j * B + up, MinePlan.Z0 + (k + 0.5f) * B);
                if (MathF.Abs(f - (MinePlan.Y0 + low * B)) > 0.01f) { bad.Add($"the mine's floor is said to be at {f:0.0} under block {i}, {j}, {k}"); at = MinePlan.Count; break; }
            }
        }
        // taking some of it out, and there and back again
        var dice = new Random(5);
        // one finds the way through the galleries, and into what was dug
        var foot = (MinePlan.LiftX, MinePlan.StationY, MinePlan.LiftZ);
        void Ways(string when)
        {
            foreach (var (x, y, z, what) in new[] { (MinePlan.LiftX, MinePlan.StationY, MinePlan.Z0 + 5f, "the gallery"), (MinePlan.X0 + 9.5f * B, MinePlan.StationY, MinePlan.Z0 + 12f * B, "the gallery's end"), (MinePlan.RampX, MinePlan.RampY1, MinePlan.RampZ1 + 1.4f, "the lower gallery"), (MinePlan.X0 + 11.5f * B, MinePlan.RampY1, MinePlan.Z0 + 24f * B, "the lower gallery's end") })
                foreach (var (a, b) in new[] { (foot, (x, y, z)), ((x, y, z), foot) })
                {
                    if (m.Way(a, b) is not { } way) { bad.Add($"no way between the lift and {what} {when}"); continue; }
                    for (int n = 0; n + 1 < way.Count; n++)
                    {
                        var (u, v) = (way[n], way[n + 1]);
                        float len = MathF.Sqrt((u.X - v.X) * (u.X - v.X) + (u.Z - v.Z) * (u.Z - v.Z));
                        for (float d = 0f; d <= len; d += 0.3f)
                        {
                            float t = len < 0.01f ? 0f : d / len, px = u.X + (v.X - u.X) * t, py = u.Y + (v.Y - u.Y) * t, pz = u.Z + (v.Z - u.Z) * t;
                            if (pz < MinePlan.Z0) continue;
                            var (i, j, k) = MinePlan.CellAt(px, py + 0.5f, pz);
                            if (!m.Air(i, j, k)) { bad.Add($"the way between the lift and {what} goes through rock at ({px:0.0}, {py:0.0}, {pz:0.0}) {when}"); n = way.Count; break; }
                        }
                    }
                }
        }
        Ways("in fresh rock");
        for (int n = 0; n < 6000; n++) m.Take(dice.Next(MinePlan.Count));
        string text = m.Pack();
        var c = new MinePlan(WorldLayout.Seed, 0);
        if (!c.Unpack(text) || c.Epoch != 3 || c.Taken != m.Taken || Enumerable.Range(0, MinePlan.Count).Any(at => c.IsDug(at) != m.IsDug(at) || c.GemAt(at) != m.GemAt(at))) bad.Add("the mine does not come out as it went in");
        if (c.Unpack("3 nonsense") || c.Unpack(null) || c.Taken != m.Taken) bad.Add("the mine takes nonsense for a mine");
        if (text.Length > 6000) bad.Add($"the mine takes {text.Length} letters to send");
        c.Renew(4);
        if (c.Taken != 0) bad.Add("the mine does not close again");
        // a ray along the main gallery ends on its far wall, one down on the floor
        if (!c.Cast(MinePlan.LiftX + 0.2f, MinePlan.StationY + 0.9f, 3f, 0f, -1f, 0f, 9f, out int hit, out var face, out float d) || face != (0, 1, 0) || MathF.Abs(d - 0.9f) > 0.01f || MinePlan.Cell(hit).J != MinePlan.Level - 1) bad.Add("a ray misses the mine's floor");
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
