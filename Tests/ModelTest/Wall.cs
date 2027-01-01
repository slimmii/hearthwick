// The town wall (Scripts/Projects/Model/WallRoute.cs, WallPlan.cs, Scripts/World/TownWall.cs): that Hearthwick gets one on every seed, that it
// stands in nobody's way (lots, plots, roads but through its gates, fields, water), that all of the town is inside, how it is walked, and
// that it goes up in many steps. `-- --wall` (`--seeds=a-b`, `--live=save.json`: with the plots of a saved world).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Projects.Model;
using Hearthwick.World;

static partial class Program
{
    static List<string> WallFaults(TownWall w, Heightfield hf, IReadOnlyList<LotSite> lots, out string says)
    {
        var bad = new List<string>();
        var town = WorldLayout.Towns.First(t => t.Id == w.Town);
        float nearest = 99f, steep = 0f, least = 99f, most = 0f;
        foreach (var l in lots) if ((l.Center - town.Center).Length < 260f)
        {
            var (x0, z0, x1, z1) = Plots.Bounds(l);
            for (float x = x0; x <= x1 + 0.01f; x += 0.75f) for (float z = z0; z <= z1 + 0.01f; z += 0.75f) nearest = MathF.Min(nearest, w.Dist(new P2(x, z), 60f));
        }
        if (nearest < 0.6f) bad.Add($"it is {nearest:0.0} m from a lot");
        int outside = town.Lots.Count(l => !w.Inside(l.Center));
        if (outside > 1)   // (the railway may leave no room beyond the last one)
            bad.Add($"{outside} of the town's lots outside");
        if (!w.Inside(town.Center)) bad.Add("the plaza is outside");
        // the ground its stone stands on
        var (bx0, bz0, bx1, bz1) = w.Bounds;
        for (float x = bx0; x < bx1; x += 0.7f) for (float z = bz0; z < bz1; z += 0.7f)
        {
            var p = new P2(x, z);
            if (w.Dist(p, 0.5f, false) > 0f) continue;
            if (WorldLayout.RoadEdgeDist(p) < -0.15f) { bad.Add($"stone on a road at {x:0}, {z:0}"); break; }
            if (WorldLayout.FieldAt(p, 0f) != null) { bad.Add($"stone on a field at {x:0}, {z:0}"); break; }
            if (!float.IsNaN(hf.WaterAt(x, z)) || WorldLayout.RailDist(p) < 3f || WorldLayout.PlazaEdgeDist(p, out _) < 1f || WorldLayout.SiteAt(p, 0f) != null) { bad.Add($"stone where none may be at {x:0}, {z:0}"); break; }
        }
        // every road out of the town goes through a gate, and nowhere else through it
        int through = 0;
        foreach (var r in WorldLayout.Roads)
            for (int i = 0; i + 1 < r.Points.Count; i++)
            {
                var a = r.Points[i]; var b = r.Points[i + 1]; int m = Math.Max(1, (int)((b - a).Length / 2f));
                for (int k = 0; k < m; k++)
                {
                    P2 p = a + (b - a) * (k / (float)m), q = a + (b - a) * ((k + 1f) / m);
                    if (w.Between(p, q)) bad.Add($"{r.Name} runs into it at {p.X:0}, {p.Z:0}");
                    if (w.Inside(p) != w.Inside(q)) through++;
                }
            }
        if (through < w.Gates.Count()) bad.Add($"{w.Gates.Count()} gates for {through} roads");
        foreach (var r in w.Runs)
        {
            steep = MathF.Max(steep, MathF.Abs(r.YC - r.YA) / MathF.Max(1f, r.Long - 4.5f));
            for (float s = 0; s <= r.Long; s += 0.5f) foreach (float o in new[] { -1.45f, 0f, 1.45f })
            {
                var p = r.At(s, o); float h = r.WalkAt(s) - hf.Height(p.X, p.Z);
                least = MathF.Min(least, h); most = MathF.Max(most, h);
            }
            if (!w.Inside(r.At(r.Long * 0.5f, -3f)) || w.Inside(r.At(r.Long * 0.5f, 3f))) bad.Add($"stretch {r.Index} has its inside out");
            if (r.Stair != 0 && (r.StairLong < 5f || r.StairLong > r.Long - 4f)) bad.Add($"stairs of {r.StairLong:0.0} m at stretch {r.Index}");
        }
        if (steep > 0.28f) bad.Add($"the walk climbs {steep:0.00}");
        if (least < 4.2f) bad.Add($"only {least:0.0} m of wall over the ground");
        if (most > 10f) bad.Add($"{most:0.0} m of wall over the ground");
        int n = w.Posts.Count;
        for (int i = 0; i < n; i++)
        {
            var r = w.Runs[i]; var before = w.Runs[(i + n - 1) % n];
            if (!w.Posts[i].Gate && before.U.Dot(r.U) < -0.1f) bad.Add($"tower {i} turns too sharply");
            if (r.Long < (w.Posts[r.From].Gate && w.Posts[r.To].Gate ? 5f : 6.8f) || r.Long > 34.2f) bad.Add($"stretch {i} is {r.Long:0.0} m");
        }
        if (!w.Runs.Any(r => r.Stair != 0)) bad.Add("no way up");
        var again = TownWall.FromJson(JsonNode.Parse(w.ToJson().ToJsonString()));
        if (again.ToJson().ToJsonString() != w.ToJson().ToJsonString()) bad.Add("not kept as it was");
        says = $"{w.Length:0} m, {w.Gates.Count()} gates, {n - w.Gates.Count()} towers, {w.Runs.Count(r => r.Stair != 0)} stairs, nearest lot {nearest:0.0} m, walk climbs {steep:0.00}, {least:0.0} to {most:0.0} m high";
        return bad;
    }

    /// <summary>The town wall as a project: once, its steps many and in order, its milestones, and that it is kept.</summary>
    static void WallChecks()
    {
        WorldLayout.Ensure();
        var hf = WorldGen.Generate();
        var w = WallRoute.Make(WorldLayout.Hearthwick, hf, WorldLayout.Lots.ToList(), out _);
        Check(w != null, "Hearthwick gets its wall");
        if (w == null) return;
        var bad = WallFaults(w, hf, WorldLayout.Lots, out _);
        Check(bad.Count == 0, "it stands in nobody's way" + (bad.Count == 0 ? "" : ": " + string.Join("; ", bad)));
        var plan = new WallPlan(w);
        Check(plan.Steps.Count > 200 && plan.Steps.Zip(plan.Steps.Skip(1), (a, b) => a.From < b.From && b.From - a.From < 0.012f).All(x => x) && plan.Steps[0].From <= 0.01f && plan.Steps[^1].From == 1f, $"it goes up in many small steps ({plan.Steps.Count})");
        Check(plan.Steps.Count == plan.Parts.Sum(p => p.Stages) && plan.Parts.All(p => p.From.Zip(p.From.Skip(1), (a, b) => a < b).All(x => x) && p.StageAt(0f) == 0 && p.StageAt(1f) == p.Stages), "every part goes through its stages in order");
        Check(plan.Milestones.Count is >= 8 and <= 16 && plan.Milestones.Zip(plan.Milestones.Skip(1), (a, b) => a.At < b.At).All(x => x) && plan.Milestones[^1].At < 1f, $"and has its milestones ({plan.Milestones.Count})");
        Check(plan.Parts.Select(p => p.Name.English).Distinct().Count() == plan.Parts.Count && plan.Steps.All(s => !s.Name.English.Contains('{')), "every part has a name of its own");
        var k = ProjectKinds.Get(ProjectKinds.Wall);
        var c = new Commons();
        var p = c.Found(k, Commons.SiteOf(k, w), w.Posts[0].Road, "a", "Ann", 2, new WallPlan(w));
        Check(p.Cost == 100000 && p.Paid == k.First && plan.Done(p.Share) > 0 && p.Next?.Piece.English != null && p.Ahead != null && c.Problem(k) != null, "founded, something stands at once and it says what comes");
        int was = p.Next.Value.Coins; string next = p.Next.Value.Piece.English;
        c.Give(p, "b", "Ben", was, 2);
        Check(was <= 1200 && p.Next.Value.Piece.English != next, "with the coins it asks for, that stands");
        var text = p.ToJson().ToJsonString();
        Check(Project.FromJson(JsonNode.Parse(text)).ToJson().ToJsonString() == text, "the wall is kept where it runs");
        c.Give(p, "b", "Ben", 1000000, 3);
        Check(p.Finished && c.Problem(k) != null && p.Next == null && p.Ahead == null, "once it stands there is no second one");
        // what is built later keeps off it, and who walks goes through its gates
        TownWall.Add(w);
        var g = w.Posts[0]; var r = w.Runs.First(x => x.Long > 14f); var mid = r.At(r.Long * 0.5f);
        Check(Plots.Covers(mid, 0f) && Plots.Covers(g.At, 0f) && !Plots.Covers(r.At(r.Long * 0.5f, 6f), 0f), "nothing grows where it stands");
        Check(TownWall.Crosses(r.At(r.Long * 0.5f, 5f), r.At(r.Long * 0.5f, -5f)) && !TownWall.Crosses(g.World(0, -6), g.World(0, 6)) && w.Dist(g.At, 9f, false) > 2f, "one goes through its gates, not through its stone");
        int tx = (int)MathF.Floor((mid.X + r.Out.X * 9f) / WorldLayout.Tile), tz = (int)MathF.Floor((mid.Z + r.Out.Z * 9f) / WorldLayout.Tile);
        var near = Plots.Make(tx - 4, tz - 4, tx + 4, tz + 4, 0);
        Check(Plots.Problem(near, hf, out _) != null, "nobody marks out a plot on its foot");
        var map = new Hearthwick.Agents.Model.CoarseMap(hf);
        var home = WorldLayout.Hearthwick.Center;
        foreach (var gate in w.Gates) { var way = map.Route(gate.World(0, -30f), home, out bool there); Check(there && way.Count > 1 && way.Zip(way.Skip(1), (a, b) => w.Between(a, b)).Count(x => x) == 0, $"one walks in by the gate at {gate.At.X:0}, {gate.At.Z:0}"); }
        TownWall.Clear();
        Check(!Plots.Covers(mid, 0f), "given up, the land is as it was");
    }

    static int WallMain(string[] args)
    {
        string live = args.FirstOrDefault(a => a.StartsWith("--live="))?[7..];
        var span = (args.FirstOrDefault(a => a.StartsWith("--seeds="))?[8..] ?? (live != null ? "1207-1207" : "1-30")).Split('-');
        int from = int.Parse(span[0]), to = int.Parse(span[^1]), wrong = 0;
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            if (live != null)
            {
                var f = JsonNode.Parse(File.ReadAllText(live))["features"]; var cust = new List<LotSite>();
                foreach (var o in (JsonArray)f["plots"]["plots"])
                {
                    if ((bool?)o["halls"] == true) continue;
                    var s = new LotSite { Id = (string)o["id"], Name = (string)o["name"], Center = new((float)o["x"], (float)o["z"]), Width = (int)o["w"], Depth = (int)o["d"], Turns = (int)o["turns"], Custom = true };
                    hf.LotHeight[s.Id] = (float)o["pad"]; WorldLayout.AddLot(s); cust.Add(s);
                }
                foreach (var p in Commons.Read(f["projects"])) { hf.LotHeight[p.Id] = p.Pad; WorldLayout.AddLot(p.Site); cust.Add(p.Site); }
                Plots.Stamp(hf, cust, (0, 0, hf.NX - 1, hf.NZ - 1));
            }
            if (args.Contains("--say")) WallRoute.Say = Console.WriteLine;
            var clock = Stopwatch.StartNew();
            var w = WallRoute.Make(WorldLayout.Hearthwick, hf, WorldLayout.Lots.ToList(), out var why);
            long ms = clock.ElapsedMilliseconds;
            if (w == null) { wrong++; Console.WriteLine($"seed {sd}: NONE ({ms} ms): {why?.English}"); continue; }
            var bad = WallFaults(w, hf, WorldLayout.Lots, out var says);
            if (bad.Count > 0) wrong++;
            Console.WriteLine($"seed {sd}: {says}, {ms} ms{(bad.Count > 0 ? "  WRONG: " + string.Join("; ", bad.Take(5)) : "")}");
            if (args.Contains("--steps")) { var plan = new WallPlan(w); foreach (var s in plan.Steps) { Console.WriteLine($"   {s.From,6:0.0000}  {s.Name.English}"); foreach (var m in plan.Milestones) if (m.At == s.From) Console.WriteLine($"           == {m.Name.English}"); } }
            if (args.Contains("--posts")) foreach (var p in w.Posts) Console.WriteLine($"   {p.Kind,-5} {p.At.X,7:0.0} {p.At.Z,7:0.0}  walk {p.Walk:0.00}  ground {hf.Height(p.At.X, p.At.Z):0.00}");
            if (args.FirstOrDefault(a => a.StartsWith("--json="))?[7..] is string file) File.WriteAllText(file, w.ToJson().ToJsonString());
        }
        Console.WriteLine(wrong == 0 ? "all fine" : $"{wrong} seeds wrong");
        return wrong == 0 ? 0 : 1;
    }
}
