// Where the rivers come from (World/Headwaters.cs), on 30 seeds (`--springs`, `--seed=N`, `--seeds=a-b`): every river has a brook
// down from a lake in the mountains (in the default world; on another seed one whose pond is shut in by roads, the railway or
// caves rises on a hillside, or keeps its pond: the report says which). A brook only runs downhill, keeps to its bed and off all that was there before it, its falls
// fall, and away from it the ground is to the last bit what it is without brooks.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.CableCar;
using Hearthwick.Caves;
using Hearthwick.Runestones.Model;
using Hearthwick.Springs.Model;
using Hearthwick.World;

static partial class Program
{
    static int SpringsMain(string[] args)
    {
        int from = 1, to = 30, bad = 0;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
        else if (args.FirstOrDefault(a => a.StartsWith("--seed=")) is string one) from = to = int.Parse(one[7..]);
        for (int s = from; s <= to; s++)
        {
            WorldLayout.Build(s);
            var wrong = SpringProblems();
            if (wrong.Count > 0) bad++;
            if (args.Contains("--joins")) Joins();
            if (args.Contains("--where")) foreach (var q in SpringWater.Get(WorldGen.Generate())) Console.WriteLine($"  {q.Name}: ({q.At.X:0}, {q.At.Z:0}), {q.Level:0} m up, stand at ({q.Stand.X:0.0}, {q.Stand.Z:0.0})");
            Console.WriteLine($"seed {s}: {Headwaters.Report}{(wrong.Count > 0 ? "\n  WRONG: " + string.Join("; ", wrong) : "")}");
        }
        Console.WriteLine(bad == 0 ? "every river comes from the mountains" : $"{bad} seeds are wrong");
        return bad == 0 ? 0 : 1;
    }

    static void Joins()
    {
        var hf = WorldGen.Generate();
        foreach (var r in WorldLayout.Rivers.Where(r => !r.Flat))
            for (float s = 0f; s < (r.Brook ? 30f : 70f); s += r.Brook ? 1f : 5f)
            {
                var p = WorldLayout.PolyAt(r.Points, s);
                Console.WriteLine($"  {r.Name} {s:0}: ({p.X:0}, {p.Z:0}) ground {hf.Height(p.X, p.Z):0.0} level {hf.RiverLevelAt(r, s):0.0} water {hf.WaterAt(p.X, p.Z):0.0} into {WorldLayout.Into(p.X, p.Z):0} half {r.HalfWidthAt(s):0.0} shore {(r.Brook ? Headwaters.TarnShore(r, p) : 0f):0.0}");
            }
    }

    /// <summary>What is wrong with the brooks of the world that is built (it is generated twice: without them and with).</summary>
    static List<string> SpringProblems()
    {
        var wrong = new List<string>();
        Headwaters.Plain = true;
        var plain = WorldGen.Generate();
        var stones = RuneStones.Find(plain).Select(r => r.At).ToList();
        var mouths = CaveLayout.Get(plain).Caves.Select(c => c.Foot).ToList();
        var herds = Cliffs.MakeHerds(plain);
        var valley = CableLine.Get(plain)?.Bottom;
        Headwaters.Plain = false;
        // (the sled run, which is laid after the brooks, is Sledding.cs's)
        Hearthwick.Sledding.Model.SledRun.Off = true;
        var hf = WorldGen.Generate();
        Hearthwick.Sledding.Model.SledRun.Off = false;
        var brooks = WorldLayout.Rivers.Where(r => r.Brook).ToList();
        foreach (var r in WorldLayout.Rivers.Where(r => !r.Brook && !r.Flat))
            if (WorldLayout.Seed == WorldLayout.DefaultSeed && !brooks.Any(b => b.Feeds == r)) wrong.Add($"{r.Name} has no source in the mountains");
        if (brooks.Count == 0) wrong.Add("no river has a source in the mountains");
        // what was there before stays where it was
        if (!RuneStones.Get(hf).Select(r => r.At).SequenceEqual(stones)) wrong.Add("the rune stones moved");
        if (!CaveLayout.Get(hf).Caves.Select(c => c.Foot).SequenceEqual(mouths)) wrong.Add("the caves moved");
        if (!Cliffs.Herds(hf).SequenceEqual(herds)) wrong.Add("the goats moved");
        if (CableLine.Get(hf)?.Bottom != valley) wrong.Add("the cable car moved");
        // (WaterAt knows no height: under a brook one would swim through the dwarves' streets or a cave)
        int over = 0; P2 overAt = default;
        var city = Hearthwick.Dwarves.Model.HallsPlan.Get(hf);
        var hollows = CaveLayout.Get(hf).Caves;
        foreach (var b in brooks)
            for (float z = b.Points.Min(p => p.Z) - 16f; z <= b.Points.Max(p => p.Z) + 16f; z += 2f)
                for (float x = b.Points.Min(p => p.X) - 16f; x <= b.Points.Max(p => p.X) + 16f; x += 2f)
                {
                    if (WorldLayout.MountainFront(x) - z < -40f || float.IsNaN(hf.WaterAt(x, z))) continue;
                    bool under = false;
                    if (city != null) for (float y = -60f; y < 80f && !under; y += 3f) under = city.Holds(x, city.Floor + y, z);
                    foreach (var c in hollows) for (float y = c.MinY; y < c.MaxY && !under; y += 1.5f) if ((c.Foot - new P2(x, z)).Length < 200f) under = c.Air(x, y, z) < 0f;
                    if (under) { over++; overAt = new P2(x, z); }
                }
        if (over > 0) wrong.Add($"water over the dwarves' city or a cave ({over} places, at {overAt.X:0}, {overAt.Z:0})");
        float farthest = 0f; int far = 0;
        for (int i = 0; i < hf.H.Length; i++)
        {
            if (hf.H[i] == plain.H[i]) continue;
            var p = new P2(Heightfield.WorldX(i % hf.NX), Heightfield.WorldZ(i / hf.NX));
            float d = brooks.Min(b => WorldLayout.PolyDist(p, b.Points, out _));
            if (d > 52f) { far++; farthest = MathF.Max(farthest, d); }
            if (WorldLayout.RoadEdgeDist(p) < 1f || WorldLayout.NearLot(p, 2f)) { wrong.Add($"the ground by a road or a house changed at ({p.X:0}, {p.Z:0})"); break; }
        }
        if (far > 0) wrong.Add($"{far} samples changed away from the brooks (up to {farthest:0} m)");
        // the river goes on from there, wet from its first metre
        foreach (var r in brooks.Select(b => b.Feeds))
            for (float s = 0f; s < 120f; s += 2f)
            {
                var p = WorldLayout.PolyAt(r.Points, s);
                if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) continue;
                wrong.Add($"{r.Name} is dry {s:0} m from its brook's end"); break;
            }
        foreach (var b in brooks)
        {
            var lv = hf.RiverLevels[b.Index];
            for (int i = 1; i < lv.Length; i++) if (lv[i] > lv[i - 1] + 1e-3f) { wrong.Add($"{b.Name}'s brook runs uphill at {i} m"); break; }
            if (MathF.Abs(lv[^1] - hf.RiverLevelAt(b.Feeds, 0f)) > 0.05f) wrong.Add($"{b.Name}'s brook ends {lv[^1] - hf.RiverLevelAt(b.Feeds, 0f):0.00} m off the river's level");
            // (the world everybody plays has all of them up there; on some other seed roads or the railway bar the Willow's way)
            bool high = WorldLayout.InMountains(b.Spring);
            if (high ? lv[0] < 40f : b.Feeds != WorldLayout.Rivers[0] || WorldLayout.Seed == WorldLayout.DefaultSeed) wrong.Add($"{b.Name} rises only {lv[0]:0} m up");
            if (high && b.Falls.Count == 0) wrong.Add($"{b.Name} has no falls");
            // wet all the way, and held in by its banks
            int n = 0, dry = 0, open = 0; P2 dryAt = default, openAt = default;
            for (float s = b.SpringRadius; s < b.Length - 6f; s += 2f)
            {
                if (b.Falls.Any(f => s > f.From - 2f && s < f.To + 2f)) continue;
                n++;
                var c = WorldLayout.PolyAt(b.Points, s);
                float l = hf.RiverLevelAt(b, s);
                if (hf.Height(c.X, c.Z) > l - 0.1f) { dry++; dryAt = c; }
                var side = WorldLayout.PolyDir(b.Points, s).Right;
                foreach (int q in new[] { -1, 1 })
                {
                    float top = float.MinValue;
                    for (float o = 0f; o <= b.HalfWidthAt(s) + 4f; o += 0.5f) { var e = c + side * (q * o); top = MathF.Max(top, hf.Height(e.X, e.Z)); }
                    if (top < l) { open++; openAt = c; break; }
                }
            }
            for (float s = b.SpringRadius * 0.6f; s < b.SpringRadius + 14f; s += 0.5f)
            {
                var c = WorldLayout.PolyAt(b.Points, s);
                if (!b.Falls.Any(f => s > f.From - 2f && s < f.To + 2f) && hf.Height(c.X, c.Z) > hf.RiverLevelAt(b, s) - 0.1f) { wrong.Add($"no way out of the lake {b.Name} rises in"); break; }
            }
            if (dry > n / 50) wrong.Add($"{b.Name}'s brook is dry in {dry} of {n} places (at {dryAt.X:0}, {dryAt.Z:0})");
            if (open > Math.Max(2, n / 15)) wrong.Add($"{b.Name}'s brook runs over its banks in {open} of {n} places (at {openAt.X:0}, {openAt.Z:0})");
        }
        // one can fill a bottle at every one of them: a dry place by the water, got to on 70 of 100 breath
        var reach = Cliffs.Explore(hf, 70f);
        var springs = SpringWater.Get(hf);
        if (springs.Count != WorldLayout.Rivers.Count(r => !r.Brook && !r.Flat)) wrong.Add($"{springs.Count} springs for {WorldLayout.Rivers.Count(r => !r.Brook && !r.Flat)} rivers");
        foreach (var s in springs)
        {
            float h = hf.Height(s.Stand.X, s.Stand.Z);
            if (SpringWater.Near(hf, s.Stand.X, h, s.Stand.Z) != s) wrong.Add($"nowhere to stand by {s.Name}");
            else if (hf.WaterAt(s.Stand.X, s.Stand.Z) > h || hf.Steepness(s.Stand.X, s.Stand.Z) > 40f) wrong.Add($"no footing by {s.Name} ({hf.Steepness(s.Stand.X, s.Stand.Z):0} degrees)");
            if (!reach.ClimbedTo(s.Stand.X, s.Stand.Z)) wrong.Add($"nobody gets to {s.Name}");
            if (WorldLayout.Latitude(s.At.Z) < 0.5f && s.River.Brook && WorldLayout.InMountains(s.At)) wrong.Add($"no northern lights over {s.Name}");
        }
        return wrong;
    }
}
