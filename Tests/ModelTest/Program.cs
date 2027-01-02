// Engine-free checks: the lot model (rooms, walls, openings, props, roofs, save round trip), the furnisher, every
// template on every lot size of the world, hundreds of random buildings on lots of every size, and the world generator (flat lots above water, rivers that only flow
// downhill, towns with houses, a railway that is gentle, level at its stations and only crosses water on bridges, pig
// pens and pastures on dry, gentle ground clear of everything else).
// `dotnet run -c Release` in this folder; tools/ci.sh runs it. Exit code 1 on any failure.
//   --seed=N         another world        --map=out.png   also draws the generated map (WorldMap.cs; --map-size=N pixels across)
//   --world-only     only the world checks       --sites   lists the towns, set pieces and roads
//   --profile=x0,z0,x1,z1[,step]   the ground's height and steepness along a line, and the peaks
//   --layout-hash    a fingerprint of what the seed lays out (to see that a change left the valley alone)
//   --cable          the cable car's line on the first 30 seeds (or --seed=N): its stations, towers, and what is wrong with it
//   --caves          the caves on the first 30 seeds (or --seed=N, --seeds=a-b): their mouths, rooms, bears, dripstone, meshes, and what is wrong with them
//   --climb          how the mountains climb: any way in on foot, and what is reached on how much breath (World/Cliffs.cs)
//   --gait           what a person's and a horse's stride is at every speed: steps a second, how long a foot is down, what a leg falls short
//   --autorun        the roads followed by a runner and a horse on the first 30 seeds (or --seed=N, --seeds=a-b), and what goes wrong
//   --wayup          the ways agents climb to every summit and fly from there to the towns (WayUp.cs; --seeds=a-b)
//   --glide          the paraglider from every summit on the first 30 seeds (or --seed=N): where each one gets to
//   --boats          the rowboats' moorings and the rivers' current on the first 30 seeds (or --seed=N), and what is wrong with them
//   --sea            the seabed on the first 30 seeds (or --seed=N): the reaches, the drop-off, the trench, the room before the storm
//   --weather        the weather of some days (--seed=N, --days=N) and how much of each kind there is on 30 seeds
//   --dolphins       the pods of dolphins off the coast on the first 30 seeds (or --seed=N), and what is wrong with them
//   (the world checks also find an agent's way from the spawn to every town and station: Agents/Model, docs/agents.md)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using Hearthwick.Agents.Model;
using Hearthwick.Boats.Model;
using Hearthwick.Building.Model;
using Hearthwick.Campfire.Model;
using Hearthwick.Snowmen.Model;
using Hearthwick.CableCar;
using Hearthwick.Caves;
using Hearthwick.Fishing;
using Hearthwick.Journal;
using Hearthwick.Paragliding.Model;
using Hearthwick.World;
using Hearthwick.Bags;
using Hearthwick.PlayerTrade.Model;
using Hearthwick.Diving.Model;
using Hearthwick.Shack.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.Trade.Model;
using Hearthwick.Horses.Model;

static partial class Program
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
            if (a.StartsWith("--map-size=")) mapSize = int.Parse(a[11..]);
        }
        WorldLayout.Build(seed);
        if (args.FirstOrDefault(a => a.StartsWith("--profile=")) is string prof)
        {
            // the ground along a line: --profile=x0,z0,x1,z1[,step]
            var v = prof[10..].Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var hfp = WorldGen.Generate();
            float len = new P2(v[2] - v[0], v[3] - v[1]).Length, st = v.Length > 4 ? v[4] : 2f;
            for (float d = 0; d <= len; d += st)
            {
                float x = v[0] + (v[2] - v[0]) * d / len, z = v[1] + (v[3] - v[1]) * d / len;
                Console.WriteLine($"{d,6:0} ({x,7:0.0}, {z,7:0.0})  h {hfp.Height(x, z),7:0.0}  steep {hfp.Steepness(x, z),4:0}  storm {WorldLayout.Storm(x, z):0.00}");
            }
            foreach (var pk in WorldLayout.Peaks) Console.WriteLine($"peak {pk.Name} ({pk.At.X:0}, {pk.At.Z:0}) {pk.Height:0} m");
            return 0;
        }
        if (args.Contains("--ford"))
        {
            // the rivers are forded on horseback (Horses/Model/Wading.cs), the lake and the sea are not
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hff = WorldGen.Generate();
                var (wrong, deepest) = FordProblems(hff);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: deepest fords " + string.Join(", ", deepest) + (wrong.Count > 0 ? " WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "every river is forded" : $"{bad} seeds are not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--gait")) return GaitMain();
        if (args.Contains("--autorun")) return AutoRunMain(args);
        if (args.Contains("--halls")) return HallsMain(args);
        if (args.Contains("--mine")) return MineMain(args);
        if (args.Contains("--springs")) return SpringsMain(args);
        if (args.Contains("--wall")) return WallMain(args);
        if (args.Contains("--hold")) return HoldMain(args);
        if (args.Contains("--weather")) return WeatherMain(args);
        // (what a seed lays out is asked for as it is before the brooks are laid over it: World/Headwaters.cs, `--springs`)
        if (args.Contains("--coast-hash") || args.Contains("--layout-hash")) Headwaters.Plain = true;
        if (args.Contains("--coast-hash")) return CoastHashMain(args);
        if (args.Contains("--nereids")) return PalaceMain(args);
        if (args.Contains("--layout-hash"))
        {
            // with the rim and the front straight, and winding as they are: the same valley either way
            WorldLayout.StraightRim = true; WorldLayout.Build(seed);
            string straight = LayoutHash(WorldGen.Generate());
            WorldLayout.StraightRim = false; WorldLayout.Build(seed);
            string winding = LayoutHash(WorldGen.Generate());
            Console.WriteLine($"layout {seed}: {winding}" + (straight == winding ? "" : $"  DIFFERENT with a straight rim: {straight}"));
            return straight == winding ? 0 : 1;
        }
        if (args.Contains("--cable"))
        {
            // the cable car's line on the first 30 seeds (or the one given): where it runs, its towers, how long a trip takes
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var hfc = WorldGen.Generate();
                long gen = sw.ElapsedMilliseconds;
                var line = CableLine.Get(hfc);
                if (line == null) { bad++; Console.WriteLine($"seed {sd}: NO LINE ({CableLine.Report})"); continue; }
                var problems = CableProblems(hfc, line);
                if (problems.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {line.Peak.Name} {line.Peak.Height:0} m from ({line.Bottom.X:0}, {line.Bottom.Z:0}) floor {line.BottomFloor:0.0}, " +
                    $"{line.Length:0} m, {line.Towers.Count} towers [{string.Join(", ", line.Towers.Select(t => $"{t.Along:0}:{t.Height:0}"))}], trip {line.Travel:0} s, " +
                    $"planned in {sw.ElapsedMilliseconds - gen} ms ({CableLine.Report}){(problems.Count > 0 ? "  " + string.Join("; ", problems) : "")}");
            }
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--boats"))
        {
            // the rowboats' moorings: where they lie, and what is wrong with them
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hfb = WorldGen.Generate();
                var sw = Stopwatch.StartNew();
                var ms = Moorings.Find(hfb);
                var wrong = BoatProblems(hfb, ms);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {ms.Count} moorings in {sw.ElapsedMilliseconds} ms: " +
                    string.Join(", ", ms.Select(m => $"{m.Kind.ToString().ToLowerInvariant()} by {m.Near} ({m.At.X:0}, {m.At.Z:0})")) +
                    (wrong.Count > 0 ? " WRONG: " + string.Join("; ", wrong) : ""));
                var streams = StreamProblems();
                if (streams.Count > 0) { bad++; Console.WriteLine("  STREAM WRONG: " + string.Join("; ", streams)); }
            }
            // rowing against a river is a walk (PlayerCharacter.WalkSpeed 2.6), with it a little more than a run (RunSpeed 5.6)
            float up = Rowing.Cruise - Rowing.Stream, down = Rowing.Cruise + Rowing.Stream;
            Console.WriteLine($"rowing: {Rowing.Cruise} m/s on still water, {up} upstream, {down} downstream");
            if (MathF.Abs(up - 2.6f) > 0.15f || down < 5.6f || down > 6.6f) { bad++; Console.WriteLine("  SPEEDS WRONG: upstream should be a walk, downstream a little more than a run"); }
            Console.WriteLine(bad == 0 ? "every seed has its boats" : $"{bad} seeds do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--sea"))
        {
            // the seabed off the coast (World/WorldLayout.Seabed.cs): what it is like, and what is wrong with it
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hfs = WorldGen.Generate();
                var wrong = SeaProblems(hfs, out string report);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {report}" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "every seed has its seabed" : $"{bad} seeds do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--dolphins"))
        {
            // the dolphins' pods: where they live, and what is wrong with them
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hfd = WorldGen.Generate();
                var pods = Sea.MakePods(hfd);
                var wrong = Dolphins(hfd, pods);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {pods.Count} pods ({pods.Sum(q => q.Count + q.Calves)} dolphins) at " +
                    string.Join(", ", pods.Select(q => $"({q.At.X:0}, {q.At.Z:0}) {-WorldLayout.CoastDist(q.At.X, q.At.Z):0} m out")) +
                    (wrong.Count > 0 ? " WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "every seed has its dolphins" : $"{bad} seeds do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--trade"))
        {
            // the traders and what there is to find and sell: where, how much, and what is wrong with it
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hft = WorldGen.Generate();
                var sw = Stopwatch.StartNew();
                var wrong = TradeProblems(hft, out string report);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {report}, in {sw.ElapsedMilliseconds} ms" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "every seed has its trade" : $"{bad} seeds do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--runes"))
        {
            // the rune stones: where each stands, and what is wrong with it
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hfr = WorldGen.Generate();
                var sw = Stopwatch.StartNew();
                var wrong = RuneProblems(hfr, Cliffs.Explore(hfr, 70f), out string report);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {report}, in {sw.ElapsedMilliseconds} ms" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "every seed has its rune stones" : $"{bad} seeds do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--carriages")) return CarriageYards(args, seed);
        if (args.Contains("--records")) return RecordPlaces(args, seed);
        if (args.Contains("--archery")) return ArcheryPlaces(args, seed);
        if (args.Contains("--soaring")) return SoaringPlaces(args, seed);
        if (args.Contains("--sledding")) return SleddingPlaces(args, seed);
        if (args.Contains("--friends"))
        {
            // the town shops: one in every town, where, what they sell, and what is wrong with them
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hfs = WorldGen.Generate();
                var wrong = ShopProblems(hfs, out string report);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {report}" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "every town has its shop" : $"{bad} seeds do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--lilies"))
        {
            // the moon and the elves' dance, and where the great water lilies grow on the lake (--seeds=a-b, 1 to 30)
            MoonChecks();
            int from = 1, to = 30, bad = failed;
            foreach (var a in args)
                if (a.StartsWith("--seeds=")) { var ab = a["--seeds=".Length..].Split('-'); from = int.Parse(ab[0]); to = int.Parse(ab[^1]); }
                else if (a.StartsWith("--seed=")) from = to = seed;
            for (int sd = from; sd <= to; sd++)
            {
                WorldLayout.Build(sd);
                var wrong = LilyProblems(WorldGen.Generate(), out string report);
                if (wrong.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {report}" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
            }
            Console.WriteLine(bad == 0 ? "the lilies grow on every seed" : $"{bad} wrong");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--glide"))
        {
            // the paraglider from every summit: the best way down, and how far out into the valley it lands
            bool one = args.Any(a => a.StartsWith("--seed="));
            int bad = 0;
            for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
            {
                WorldLayout.Build(sd);
                var hfg = WorldGen.Generate();
                var lines = new List<string>();
                foreach (var pk in WorldLayout.Peaks)
                {
                    var g = GlideDown(hfg, pk);
                    if (!g.Ok) bad++;
                    lines.Add(g.Ok ? $"{pk.Name} {pk.Height:0} m: over the valley {g.Over:0} m up after {g.Time:0} s" : $"{pk.Name} {pk.Height:0} m: STUCK ({g.Why})");
                }
                Console.WriteLine($"seed {sd}: " + string.Join("; ", lines));
            }
            Console.WriteLine(bad == 0 ? "every summit glides down into the valley" : $"{bad} summits do not");
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--wayup"))
        {
            int wayFrom = args.Any(a => a.StartsWith("--seed=")) ? seed : 1, wayTo = args.Any(a => a.StartsWith("--seed=")) ? seed : 30;
            if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string some) { var v = some[8..].Split('-'); wayFrom = int.Parse(v[0]); wayTo = int.Parse(v[^1]); }
            return WayUpSeeds(wayFrom, wayTo, true) == 0 ? 0 : 1;
        }
        if (args.Contains("--caves"))
        {
            // the caves on the first 30 seeds (or the one given): where they open, how big they are, what is wrong
            bool one = args.Any(a => a.StartsWith("--seed="));
            bool mesh = !args.Contains("--no-mesh");
            int bad = 0, from = one ? seed : 1, to = one ? seed : 30;
            if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
            for (int sd = from; sd <= to; sd++)
            {
                WorldLayout.Build(sd);
                var hfc = WorldGen.Generate();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var caves = CaveLayout.Get(hfc);
                long ms = sw.ElapsedMilliseconds;
                var problems = CaveProblems(hfc, caves, Cliffs.Explore(hfc), mesh, out string meshes);
                if (problems.Count > 0) bad++;
                Console.WriteLine($"seed {sd}: {CaveLayout.Report}{(problems.Count > 0 ? "  PROBLEMS: " + string.Join("; ", problems) : "")}");
                foreach (var c in caves.Caves)
                    Console.WriteLine($"    {c.Name}: mouth ({c.Foot.X:0}, {c.Foot.Z:0}) floor {c.MouthFloor:0.0}{(WorldLayout.Into(c.Outside.X, c.Outside.Z) < 3f ? " from the valley" : " on a ledge")}, " +
                        $"{c.Rooms.Count} rooms (den {c.Den}, floors {c.Rooms.Min(r => r.Floor):0}..{c.Rooms.Max(r => r.Floor):0}), {c.Tunnels.Count} tunnels {c.Tunnels.Sum(t => t.Length):0} m, " +
                        $"{c.Bears} bears + {c.Cubs} cubs, {(c.Rooms.Find(r => r.Pit != null) is CaveRoom cr ? $"a chasm of {cr.Pit.Pillars.Length} pillars ({cr.Pit.Half * 2f:0} m, {cr.Floor - cr.Pit.Bottom:0} m deep), " : "no chasm, ")}box {c.MaxX - c.MinX:0} x {c.MaxY - c.MinY:0} x {c.MaxZ - c.MinZ:0}");
                foreach (var c in caves.Caves)
                    Console.WriteLine($"    {c.Name}'s dripstone: " + string.Join(", ", c.Dripstone.All.GroupBy(d => d.Kind).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}")) +
                        (c.Dripstone.All.Where(d => d.Kind == DripKind.Column && d.Room >= 0).MaxBy(d => d.R) is Drip big ? $"; the thickest column ({big.At.X:0.0}, {big.Y:0.0}, {big.At.Z:0.0}), {big.R:0.00} m, in room {big.Room}" : ""));
                if (meshes.Length > 0) Console.WriteLine("    meshes: " + meshes);
            }
            return bad == 0 ? 0 : 1;
        }
        if (args.Contains("--climb"))
        {
            // how the mountains climb: what share of them is walked to, and the least breath every summit needs
            var hfc = WorldGen.Generate();
            {
                // where the wall is walked through: the way from the valley to the first cell walked to behind it
                var r = Cliffs.Explore(hfc, 0f);
                int w = r.W, d = r.D;
                (float X, float Z) At(int i) => (-WorldLayout.HalfSize + (i % w + 0.5f) * WorldLayout.Cell, WorldLayout.MinZ + (i / w + 0.5f) * WorldLayout.Cell);
                var from = new int[w * d]; Array.Fill(from, -2);
                var q = new Queue<int>();
                for (int i = 0; i < w * d; i++)
                {
                    var (x, z) = At(i);
                    if (r.Walked[i] && WorldLayout.Into(x, z) <= 0f) { from[i] = -1; q.Enqueue(i); }
                }
                int found = -1;
                while (q.Count > 0 && found < 0)
                {
                    int i = q.Dequeue(), ix = i % w, iz = i / w;
                    var (x, z) = At(i);
                    if (WorldLayout.Into(x, z) > 12f) { found = i; break; }
                    for (int k = 0; k < 4; k++)
                    {
                        int jx = ix + (k == 0 ? 1 : k == 1 ? -1 : 0), jz = iz + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (jx < 0 || jz < 0 || jx >= w || jz >= d) continue;
                        int j = jz * w + jx;
                        if (from[j] != -2 || !r.Walked[j]) continue;
                        from[j] = i; q.Enqueue(j);
                    }
                }
                for (int i = found, n = 0; i >= 0 && n < 14; i = from[i], n++)
                {
                    var (x, z) = At(i);
                    Console.WriteLine($"  walked: ({x:0}, {z:0}) into {WorldLayout.Into(x, z):0.0} h {hfc.Height(x, z):0.0} steep {r.Steep[i]:0}");
                }
            }
            foreach (float st in new[] { 40f, 50f, 60f, 70f, 80f, 100f })
            {
                var r = Cliffs.Explore(hfc, st);
                int all = 0, walked = 0, climbed = 0, sides = 0, sidesWalked = 0, sidesClimbed = 0;
                for (int i = 0; i < r.Walked.Length; i++)
                {
                    float z = WorldLayout.MinZ + (i / r.W + 0.5f) * WorldLayout.Cell, x = -WorldLayout.HalfSize + (i % r.W + 0.5f) * WorldLayout.Cell;
                    // (not counting what lies in the storm at the world's end)
                    if (WorldLayout.Lost(x, z) || WorldLayout.Into(x, z) <= 16f) continue;
                    all++; if (r.Walked[i]) walked++; if (r.Breath[i] >= 0f) climbed++;
                    if (WorldLayout.MountainFront(x) - z <= 16f) { sides++; if (r.Walked[i]) sidesWalked++; if (r.Breath[i] >= 0f) sidesClimbed++; }
                }
                Console.WriteLine($"stamina {st,3:0}: walked {100f * walked / all:0.0}%  climbed {100f * climbed / all:0.0}%  (the side ranges, {100f * sides / all:0}% of it: walked {100f * sidesWalked / Math.Max(1, sides):0.0}%  climbed {100f * sidesClimbed / Math.Max(1, sides):0.0}%)  summits " +
                    string.Join(", ", WorldLayout.Peaks.Select(p => $"{p.Name} {(r.WalkedTo(p.At.X, p.At.Z) ? "WALKED" : r.ClimbedTo(p.At.X, p.At.Z) ? "yes" : "NO")}")));
            }
            return 0;
        }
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
        if (args.Contains("--carve")) { RockStyles(true); Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed"); return failed == 0 ? 0 : 1; }
        Gaits();
        Rooms();
        Openings();
        UpperFloors();
        Props();
        Roofs();
        RoundRooms();
        Editing();
        Fences();
        Furnishing();
        Residents();
        Seats();
        SeaStyles();
        RockStyles();
        CampfireChecks();
        SnowmanChecks();
        GuitarChecks();
        TemplatesOnEveryLot();
        Igloos();
        RandomBuildings();
        Journal();
        BagTest();
        MarketChecks();
        FriendChecks();
        CarriageChecks();
        RecordChecks();
        ArcheryChecks();
        SoaringChecks();
        SleddingChecks();
        MoonChecks();
        SwapChecks();
        NotebookChecks();
        HearingChecks();
        CookingChecks();
        HouseholdChecks();
        ProjectChecks();
        StoreChecks();
        RuneChecks();
        SkyChecks();
        World();
        AutoRunChecks();
        Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>A fingerprint of everything the seed lays out in the valley (towns, lots, roads, rivers, the railway,
    /// fields, set pieces) and of the ground south of the mountains: the same before and after a change that must not
    /// move anything there.</summary>
    static string LayoutHash(Heightfield hf)
    {
        var sb = new System.Text.StringBuilder();
        void P(P2 p) => sb.Append(p.X.ToString("R")).Append(',').Append(p.Z.ToString("R")).Append(';');
        foreach (var t in WorldLayout.Towns) { sb.Append(t.Id).Append(t.Name); P(t.Center); sb.Append(t.Radius).Append(t.Station?.Along.ToString("R")); foreach (var g in t.Gates) P(g); }
        foreach (var l in WorldLayout.Lots) { sb.Append(l.Id).Append(l.Name).Append(l.Width).Append(l.Depth).Append(l.Turns).Append(l.Template); P(l.Center); }
        foreach (var r in WorldLayout.Roads) { sb.Append(r.Name).Append(r.Width); foreach (var q in r.Points) P(q); }
        foreach (var r in WorldLayout.Rivers) { sb.Append(r.Name).Append(r.HalfWidth); foreach (var q in r.Points) P(q); }
        foreach (var q in WorldLayout.Rail.Points) P(q);
        foreach (var f in WorldLayout.Fields) { sb.Append(f.Id).Append(f.Crop).Append(f.W).Append(f.D).Append(f.YawDeg); P(f.Center); }
        foreach (var s in WorldLayout.Sites) { sb.Append(s.Id).Append(s.Kind).Append(s.Radius); P(s.Center); }
        sb.Append(WorldLayout.SnowLine.ToString("R"));
        string layout = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(sb.ToString())))[..12];
        // the finished ground under and around everything laid out (within 60 m of it, as far north as the line the
        // mountains were laid out from): every sample. The rim of the valley and the front of the mountains wind, but
        // not there (where the wall stands back from a river's spring, it does so on the uplands as they were)
        var hs = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA1);
        int count = 0;
        for (float z = -WorldLayout.HalfSize; z <= WorldLayout.HalfSize; z += WorldLayout.Cell)
            for (float x = -WorldLayout.HalfSize; x <= WorldLayout.HalfSize; x += WorldLayout.Cell)
                if (WorldLayout.LaidOutDist(x, z) < 60f && z > WorldLayout.MassifLine(x) + 2f) { hs.AppendData(BitConverter.GetBytes(hf.Height(x, z))); count++; }
        return $"layout {layout} ground {Convert.ToHexString(hs.GetHashAndReset())[..12]} ({count} samples)";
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

        // the inside walls' finish: a lot saved before there were finishes is read and written as it was
        var before = m.ToJson();
        Check(before["rooms"].AsArray().All(r => r["interior"] == null), "plain inside walls write no finish into the save");
        var back = LotModel.FromJson(before);
        Check(back.Rooms.Values.All(r => r.InteriorStyle == Styles.PlainInside) && back.ToJson().ToJsonString() == before.ToJsonString(),
            "a save without finishes reads as plain plaster and is written back unchanged");
        var any = m.Rooms.Values.First();
        any.InteriorStyle = "panelling"; any.InteriorColor = 4;
        var painted = LotModel.FromJson(m.ToJson()).Rooms[any.Id];
        Check(painted.InteriorStyle == "panelling" && painted.InteriorColor == 4 && painted.WallStyle == any.WallStyle, "a finish is saved, the outside walls untouched");
        Check(Styles.InteriorPattern(Styles.PlainInside) == null && Styles.InteriorPattern("no-such-finish") == null && Styles.InteriorPattern("panelling") == "planks",
            "the plain finish and an unknown one are flat paint");
        any.InteriorStyle = Styles.PlainInside;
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

    /// <summary>What the build mode's hand does with what already stands there (LotModel.Edit.cs).</summary>
    static void Editing()
    {
        var m = new LotModel(16, 14);
        m.AddRoom(0, new Rect(3, 3, 5, 4), "living", autoOpenings: false);
        var bed = m.AddProp("bed", 0, 4, 4, 0);
        var stool = m.AddProp("stool", 0, 7, 3, 0);
        Check(m.PropById(bed.Uid) == bed && m.PropById(-5) == null, "a prop is found by its uid");
        Check(m.MoveProp(bed.Uid, 0, 5, 4, 0) && (bed.X, bed.Z) == (5, 4), "a bed is moved a tile on, over its own old place");
        Check(!m.MoveProp(bed.Uid, 0, 5, 4, 0), "moving it to where it stands is no change");
        Check(!m.MoveProp(bed.Uid, 0, 7, 3, 0) && !m.MoveProp(bed.Uid, 0, 0, 0, 0) && (bed.X, bed.Z) == (5, 4), "not onto the stool nor outside, and then it stays where it was");
        Check(!m.MoveProp(-5, 0, 4, 4, 0) && !m.TurnProp(-5) && !m.ColorProp(-5, 1), "nothing to move, turn or paint");
        for (int i = 0; i < 4; i++)
        {
            int was = bed.Rot;
            Check(m.TurnProp(bed.Uid) && bed.Rot != was && m.FootprintTiles(bed).All(t => m.RoomAt(0, t.X, t.Z) != 0), "a bed turns on the spot and stays in the room");
        }
        Check(m.Props.Count == 2 && m.Props.Contains(stool), "turning adds and takes nothing");
        Check(m.ColorProp(bed.Uid, 3) && bed.Color == 3 && !m.ColorProp(bed.Uid, 3), "a prop is painted once");

        // a bed along a corridor a tile wide: only half a turn fits
        var n = new LotModel(16, 14);
        n.AddRoom(0, new Rect(3, 3, 1, 4), "storage", autoOpenings: false);
        var b = n.AddProp("bed", 0, 3, 4, 0);
        Check(b != null && n.TurnProp(b.Uid) && b.Rot == 2 && n.FootprintTiles(b).All(t => t.X == 3), "in a corridor a bed turns right round");

        var e = new Edge(0, 5, 3, false);
        Check(!m.ChangeOpening(e, "door", 2), "no opening there to change");
        m.SetOpening(e, "window");
        Check(m.ChangeOpening(e, "window", 4) && m.Openings[e].Color == 4 && !m.ChangeOpening(e, "window", 4), "a window is painted once");
        Check(m.ChangeOpening(e, "door", 4) && m.Openings[e] is { Kind: "door", Color: 4 }, "a window is made a door and keeps its colour");
        var inner = new Edge(0, 8, 4, true);
        m.AddRoom(0, new Rect(8, 3, 4, 4), "kitchen", autoOpenings: false);
        m.SetOpening(inner, "door");
        Check(!m.ChangeOpening(inner, "window", 1) && m.Openings[inner].Kind == "door", "a door between two rooms is no window");

        var r = new LotModel(16, 14);
        r.AddRoundRoom(0, new Rect(2, 2, 4, 4), "living");
        var s = r.ArcOpenings.First(o => o.Value.Kind == "door").Key;
        Check(r.ChangeArcOpening(s, "door", 5) && r.ArcOpenings[s].Color == 5, "a tower's door is painted");
        Check(r.ChangeArcOpening(s, "window", 5) && r.ArcOpenings[s].Kind == "window" && !r.ChangeArcOpening(new ArcSlot(0, 9, 9, 0), "door", 1), "and made a window; where there is none, nothing");
    }

    static void RoundRooms()
    {
        var m = new LotModel(16, 14);
        int t = m.AddRoundRoom(0, new Rect(2, 2, 4, 5), "living");
        Check(t != 0 && m.RoundOf(t) is Round r0 && r0.R == 2 && r0.Cx == 4 && r0.Cz == 4, "a round room takes the square of the drag, an even side");
        Check(m.TileCount(t) == 12, $"a tower of radius 2 has 12 tiles (got {m.TileCount(t)})");
        Check(m.RoomAt(0, 2, 2) == 0 && m.RoomAt(0, 3, 2) == t, "the square's corner tiles stay outside");
        var rd = m.RoundOf(t).Value;
        Check(rd.Slots == 12 && rd.SlotAt(4, 0) == 0 && rd.SlotAt(9, 4) == 3 && rd.SlotAt(4, 9) == 6, "slots go round from the front toward +x");
        Check(m.ArcOpenings.TryGetValue(new ArcSlot(0, 4, 4, 0), out var dr) && dr.Kind == "door", "its door faces the lot front");
        Check(m.ArcOpenings.Count(o => o.Value.Kind == "window") >= 4, "it has windows round the wall");
        Check(m.Openings.Count == 0 && m.WallsOfRoom(t).All(m.ArcCovers), "the tile edges of a tower carry no openings: the circle is the wall");
        Check(!m.SetOpening(m.WallsOfRoom(t).First(), "door"), "no door on a tile edge of a tower");
        Check(m.RoofRounds(0).Count == 1 && m.RoofRects(0).Count == 0, "a tower gets a round roof, no rectangles");
        Check(m.AddRoundRoom(0, new Rect(14, 2, 4, 4), "living") == 0, "a tower must fit on the lot");
        Check(m.AddRoundRoom(1, new Rect(8, 8, 2, 2), "bedroom") == 0, "no tower in the air");

        var json = m.ToJson().ToJsonString();
        var back = LotModel.FromJson(m.ToJson());
        Check(back.ToJson().ToJsonString() == json && back.Rounds.Count == 1 && back.ArcOpenings.Count == m.ArcOpenings.Count, "towers survive a save round trip");
        var old = m.ToJson(); old.Remove("rounds"); old.Remove("arc_openings");
        Check(LotModel.FromJson(old).Rounds.Count == 0, "a save from before towers loads (as plain tiles)");

        int up = m.AddRoundRoom(1, new Rect(2, 2, 4, 4), "bedroom");
        Check(up != 0 && m.RoundOf(up) != null && m.RoofRounds(0).Count == 0 && m.RoofRounds(1).Count == 1, "a tower can have a round floor above, and the roof moves up");
        Check(!m.ArcOpenings.Any(o => o.Key.Level == 1 && o.Value.Kind == "door"), "no door out upstairs");
        m.DeleteRoom(up);
        int sq = m.AddRoom(1, new Rect(2, 2, 4, 4), "bedroom");
        Check(m.RoundOf(sq) != null, "a room drawn right over a tower is round too");
        m.DeleteRoom(sq);

        Check(m.AddProp("chair", 0, 3, 3, 0) != null, "furniture stands in a tower");
        Check(m.AddProp("chair", 0, 2, 2, 0) == null, "but not outside the circle");
        var fr = new LotModel(12, 12);
        int ft = fr.AddRoundRoom(0, new Rect(4, 2, 4, 4), "living");
        Furnisher.Furnish(fr, ft, 13);
        Check(fr.Props.Where(p => !PropInfos.Get(p.Id).Flat).SelectMany(fr.FootprintTiles).All(t => t != (5, 2) && t != (6, 2)), "a tower's doorway stays free of furniture (both tiles it opens on)");
        var big = new LotModel(12, 12);
        big.AddRoundRoom(0, new Rect(3, 3, 6, 6), "living", autoOpenings: false);
        Check(big.RoomAt(0, 8, 7) != 0 && big.AddProp("chair", 0, 8, 7, 0) == null && big.AddProp("chair", 0, 8, 6, 0) != null, "nothing stands where it would stick out through the round wall");

        // a room against the tower: the two quarters it meets turn square (their corners fill in), the others stay round
        int k = m.AddRoom(0, new Rect(6, 3, 3, 3), "kitchen");
        Check(m.RoundOf(t) is Round d && d.Q == 0b1100, $"a room against a tower squares the quarters it meets (got {m.RoundOf(t)?.Q})");
        Check(m.RoomAt(0, 5, 2) == t && m.RoomAt(0, 5, 5) == t && m.RoomAt(0, 2, 2) == 0, "their corner tiles fill in, the round ones stay open");
        Check(m.Openings.Any(o => o.Value.Kind == "door" && m.Sides(o.Key) is var (sa, sb) && ((sa == t && sb == k) || (sa == k && sb == t))), "an ordinary door joins the room and the tower");
        Check(!m.ArcOpenings.ContainsKey(new ArcSlot(0, 4, 4, 0)) && !m.CanOpenArc(new ArcSlot(0, 4, 4, 3), "door") && m.CanOpenArc(new ArcSlot(0, 4, 4, 8), "window"), "slots on a squared quarter are gone, the others stay");
        Check(m.ArcCovers(new Edge(0, 2, 4, true)) && !m.ArcCovers(new Edge(0, 6, 3, true)) && !m.ArcCovers(new Edge(0, 5, 2, false)), "only the round quarters' edges are replaced by the circle");
        Check(m.RoofRects(0).Sum(x => x.Area) == 9 && m.RoofRounds(0).Count == 1, "the tower keeps its own roof, the room gets a rectangle");
        Check(m.RoofOver(m.RoundOf(t).Value, 0) == RoofQuarter.Square && m.RoofOver(m.RoundOf(t).Value, 2) == RoofQuarter.Curved, "square over the squared quarters, round over the others");
        var back2 = LotModel.FromJson(m.ToJson());
        Check(back2.RoundOf(t)?.Q == 0b1100 && back2.ToJson().ToJsonString() == m.ToJson().ToJsonString(), "squared quarters survive a save round trip");

        // a house over one quarter: a corner tower, three quarters round, straight walls to the house
        var c = new LotModel(16, 14);
        int ct = c.AddRoundRoom(0, new Rect(2, 2, 4, 4), "living", autoOpenings: false);
        int ch = c.AddRoom(0, new Rect(4, 4, 6, 5), "kitchen", autoOpenings: false);
        Check(c.RoundOf(ct) is Round cr && cr.Q == 0b1101 && c.TileCount(ct) == 9 && c.TileCount(ch) == 30, "a house over one quarter leaves a three quarter tower on its corner");
        Check(!c.ArcCovers(new Edge(0, 4, 4, false)) && c.IsWall(new Edge(0, 4, 4, false)) && c.SetOpening(new Edge(0, 4, 4, false), "door"), "the wall between them is an ordinary one and takes a door");
        Check(c.RoofOver(c.RoundOf(ct).Value, 1) == RoofQuarter.Over && c.RoofRects(0).Sum(x => x.Area) == 30, "the cone carries on over the house's corner");
        // the other way round: a tower drawn over a house's corner takes that quarter whole
        var c2 = new LotModel(16, 14);
        int h2 = c2.AddRoom(0, new Rect(4, 4, 6, 5), "kitchen", autoOpenings: false);
        int t4 = c2.AddRoundRoom(0, new Rect(2, 2, 4, 4), "living", autoOpenings: false);
        Check(c2.RoundOf(t4) is Round c2r && c2r.Q == 0b1101 && c2.TileCount(t4) == 9 + 4 && c2.TileCount(h2) == 26, "a tower drawn over a house's corner is square there");

        var e = new LotModel(12, 12);
        int t2 = e.AddRoundRoom(0, new Rect(3, 3, 6, 6), "living");
        Check(e.TileCount(t2) == 32, $"a tower of radius 3 has 32 tiles (got {e.TileCount(t2)})");
        e.EraseTiles(0, new Rect(3, 5, 1, 1));
        Check(e.RoundOf(t2) is Round er && er.Q == 0b0111 && e.RoomAt(0, 3, 3) == 0, "erasing part of a tower squares that quarter only, and adds nothing");
        e.EraseTiles(0, new Rect(6, 3, 3, 6));
        Check(e.RoundOf(t2) is Round er2 && er2.Q == 0b0100, "what is left of a tower stays round");
        e.EraseTiles(0, new Rect(3, 6, 3, 1));
        Check(e.Rounds.Count == 0, "a tower with no round quarter left is plain tiles");
        var small = new LotModel(8, 8);
        int t3 = small.AddRoundRoom(0, new Rect(3, 3, 1, 1), "storage");
        Check(t3 != 0 && small.TileCount(t3) == 4 && small.RoundOf(t3).Value.Slots == 6, "the smallest tower is 2 tiles across with 6 slots");
        int n = Furnisher.Furnish(small, t3, 3);
        Check(small.Props.All(p => small.PropFits(p)), $"furnishing a tower puts nothing outside it ({n} things)");
    }

    static string Plan(LotModel m, HomeNav nav)
    {
        var sb = new System.Text.StringBuilder();
        for (int l = 0; l <= m.TopLevel; l++)
        {
            sb.AppendLine($"level {l}");
            for (int z = 0; z < m.D; z++)
            {
                for (int x = 0; x < m.W; x++)
                {
                    var pr = m.PropAt(l, x, z, false);
                    char ch = nav.TileNode(l, x, z) >= 0 ? (m.RoomAt(l, x, z) != 0 ? '.' : ',') : pr != null ? pr.Id[0] : m.RoomAt(l, x, z) != 0 ? '#' : ' ';
                    sb.Append(ch);
                }
                sb.AppendLine();
            }
        }
        return sb.ToString();
    }

    static void Residents()
    {
        // residents live in the model: saved, cloned, and they stay when the house is replaced
        var m = new LotModel(14, 12);
        Templates.Apply(m, "cottage", 3);
        var look = new System.Text.Json.Nodes.JsonObject { ["name"] = "Pip", ["hair"] = "bun" };
        var a = m.AddResident("Pip", look);
        var b = m.AddResident("Edda", null);
        Check(a != null && b != null && a.Uid != b.Uid, "residents get their own uids");
        var c = m.Clone();
        Check(c.Residents.Count == 2 && c.Residents[0].Name == "Pip" && (string)c.Residents[0].Look["hair"] == "bun", "residents survive the save round trip");
        Check(c.AddResident("New", null).Uid > b.Uid, "a uid is never reused after a round trip");
        Templates.Apply(c, "bakery", 4);
        Check(c.Residents.Count == 3, "a new house keeps its residents");
        for (int i = 0; i < 10; i++) m.AddResident("x" + i, null);
        Check(m.Residents.Count == LotModel.MaxResidents, "a house holds at most MaxResidents");
        Check(m.RemoveResident(a.Uid) && m.ResidentById(a.Uid) == null, "a resident can move out");

        Check(HomeNav.Tile == Hearthwick.Building.BuildingDims.Tile && HomeNav.Foundation == Hearthwick.Building.BuildingDims.Foundation
            && HomeNav.StoryH == Hearthwick.Building.BuildingDims.StoryH, "HomeNav's sizes match BuildingDims");
        // the way round the cottage: in from the street, up the stairs, to the bed
        var nav = HomeNav.Build(m);
        Check(nav.Street.Count == m.W + 2, "a street node for every tile along the front");
        Check(nav.Beds.Count > 0, $"the cottage's bed is a spot (props: {string.Join(",", m.Props.Select(p => p.Id))})");
        Check(nav.Seats.Count > 0, "its chairs are seats");
        var fromStreet = nav.Search(nav.Street[m.W / 2]);
        foreach (var bed in nav.Beds)
        {
            var path = HomeNav.PathTo(fromStreet, bed.ApproachIn(fromStreet));
            Check(path != null, $"a bed on level {bed.Level} can be reached from the street");
            if (path != null && bed.Level > 0) Check(path.Any(n => nav.Kind(n) == NavKind.Stair), "the way to an upstairs bed climbs the stairs");
        }
        var indoor = nav.Nodes(NavKind.Room).ToList();
        // (a tile boxed in by furniture may be out of reach, but never a whole room)
        var reached = indoor.Where(n => HomeNav.PathTo(fromStreet, n) != null).Select(n => nav.Pos(n)).ToList();
        var rooms = m.Rooms.Keys.Where(id => !reached.Any(p => m.RoomAt(p.Level, (int)(p.X / 1.5f), (int)(p.Z / 1.5f)) == id)).ToList();
        Check(indoor.Count > 10 && rooms.Count == 0 && reached.Count >= indoor.Count * 0.85f, $"every room of the cottage can be reached (not: {string.Join(",", rooms)}; {reached.Count} of {indoor.Count} tiles)\n" + Plan(m, nav));
        foreach (var p in m.Props.Where(p => PropInfos.Get(p.Id) is PropInfo pi && pi.Solid && !pi.Flat))
            foreach (var t in m.FootprintTiles(p)) Check(nav.TileNode(p.Level, t.X, t.Z) < 0, $"nobody walks through the {p.Id}");

        // a room with no door: nobody gets in
        var shut = new LotModel(10, 10);
        int room = shut.AddRoom(0, new Rect(2, 3, 4, 4), "living", autoOpenings: false);
        var sn = HomeNav.Build(shut);
        var s2 = sn.Search(sn.Street[3]);
        Check(room != 0 && sn.Nodes(NavKind.Room).All(n => HomeNav.PathTo(s2, n) == null), "a room without a door can't be walked into");
        shut.SetOpening(new Edge(0, 3, 3, false), "door");
        sn = HomeNav.Build(shut);
        s2 = sn.Search(sn.Street[3]);
        Check(sn.Nodes(NavKind.Room).All(n => HomeNav.PathTo(s2, n) != null), "a door lets them in");
        // a fence round the garden keeps them in, a gate lets them out
        shut.FenceRect(new Rect(0, 0, 10, 10));
        sn = HomeNav.Build(shut);
        s2 = sn.Search(sn.Street[3]);
        Check(sn.Nodes(NavKind.Room).All(n => HomeNav.PathTo(s2, n) == null), "a closed fence keeps the street out");

        // a tower with its door in the round wall
        var tw = new LotModel(12, 12);
        int tr = tw.AddRoundRoom(0, new Rect(3, 3, 4, 4), "living");
        var tn = HomeNav.Build(tw);
        var ts = tn.Search(tn.Street[5]);
        Check(tr != 0 && tn.Nodes(NavKind.Door).Any(), "a tower's round door is a way in");
        Check(tn.Nodes(NavKind.Room).All(n => HomeNav.PathTo(ts, n) != null), "the tower can be walked into through its round door");

        // a ladder: one tile, a hatch above it, the only way up
        var lh = new LotModel(12, 12);
        lh.AddRoom(0, new Rect(3, 3, 4, 4), "living");
        var lad = lh.AddProp("ladder", 0, 4, 6, 0);
        Check(lad != null && PropInfos.Get("ladder") is { Ladder: true, Stairs: true, Solid: false }, "a ladder stands in a room");
        Check(lh.AddProp("ladder", 0, 1, 1, 0) == null, "but not out in the garden");
        Check(lh.LadderExit(lad) == null && !HomeNav.Build(lh).Nodes(NavKind.Ladder).Any(), "with no room above, a ladder leads nowhere");
        lh.AddRoom(1, new Rect(3, 3, 4, 4), "bedroom");
        var hatch = lh.StairHoles(1);
        Check(hatch.Count == 1 && hatch.Contains((4, 6)), "the hatch is the ladder's own tile");
        var off = lh.LadderExit(lad);
        Check(off is (int, int) e && lh.RoomAt(1, e.Item1, e.Item2) == lh.RoomAt(1, 4, 6) && !hatch.Contains(e) && Math.Abs(e.Item1 - 4) + Math.Abs(e.Item2 - 6) == 1,
            $"one steps off a ladder onto the floor next to its hatch ({off})");
        // (its back is to the wall, so: beside it)
        Check(off == (3, 6) || off == (5, 6), $"with a wall behind it, off to the side ({off})");
        lh.AddProp("bed", 1, 5, 3, 0);
        var ln = HomeNav.Build(lh);
        var ls = ln.Search(ln.Street[5]);
        Check(ln.Nodes(NavKind.Ladder).Count() == 2, "a ladder is two nodes, foot and top");
        Check(ln.TileNode(0, 4, 6) < 0 && ln.TileNode(1, 4, 6) < 0, "nobody walks across a ladder's tile or its hatch");
        var up = ln.Nodes(NavKind.Room).Where(n => ln.Pos(n).Level == 1).ToList();
        Check(up.Count > 0 && up.All(n => HomeNav.PathTo(ls, n) is List<int> path && path.Count(k => ln.Kind(k) == NavKind.Ladder) == 2), "the floor above is reached up the ladder");
        Check(ln.Beds.Count == 1 && HomeNav.PathTo(ls, ln.Beds[0].ApproachIn(ls)) != null, "and so is the bed up there");
        // furnishing keeps the ladder, its foot and the floor one steps off onto free
        Furnisher.Furnish(lh, lh.RoomAt(0, 4, 4), 3);
        Furnisher.Furnish(lh, lh.RoomAt(1, 4, 4), 3);
        Check(lh.Props.Any(p => p.Uid == lad.Uid), "furnishing a room keeps its ladder");
        var fn = HomeNav.Build(lh);
        var fs = fn.Search(fn.Street[5]);
        Check(lh.LadderExit(lad) != null && fn.Nodes(NavKind.Room).Any(n => fn.Pos(n).Level == 1 && HomeNav.PathTo(fs, n) != null), "and the way up it stays open\n" + Plan(lh, fn));
        var back = lh.Clone();
        Check(back.Props.Any(p => p.Id == "ladder") && back.LadderExit(back.Props.First(p => p.Id == "ladder")) == lh.LadderExit(lad), "a ladder survives the save round trip");
        // the hatch boxed in upstairs: nowhere to step off
        var boxed = new LotModel(12, 12);
        boxed.AddRoom(0, new Rect(3, 3, 4, 4), "living");
        boxed.AddRoom(1, new Rect(3, 3, 4, 4), "bedroom");
        var bl = boxed.AddProp("ladder", 0, 3, 6, 0);
        boxed.AddProp("wardrobe", 1, 4, 6, 0, check: false);
        boxed.AddProp("wardrobe", 1, 3, 5, 0, check: false);
        Check(bl != null && boxed.LadderExit(bl) == null, "a hatch boxed in by cupboards leads nowhere");

        // stairs come out upstairs in one room, with nothing standing there (LotModel.Stairwell.cs)
        var sw = new LotModel(12, 12);
        sw.AddRoom(0, new Rect(2, 2, 6, 6), "living");
        Check(sw.StairwellOf(new Prop { Uid = -1, Id = "stairs", Level = 0, X = 2, Z = 4, Rot = 1 }).Trouble == StairTrouble.NoRoomAbove, "stairs with no room above lead nowhere yet");
        sw.AddRoom(1, new Rect(2, 2, 3, 6), "bedroom");
        sw.AddRoom(1, new Rect(5, 2, 3, 6), "study");
        var across = new Prop { Uid = -1, Id = "stairs", Level = 0, X = 3, Z = 4, Rot = 1 };
        var aw = sw.StairwellOf(across);
        Check(aw.Trouble == StairTrouble.Wall && aw.Walls.SequenceEqual(new[] { new Edge(1, 5, 4, true) }) && sw.AddProp("stairs", 0, 3, 4, 1) == null,
            $"stairs that would come up through a wall upstairs do not fit ({aw.Trouble}, {string.Join(" ", aw.Walls)})");
        var st = sw.AddProp("stairs", 0, 2, 4, 1);
        var well = st == null ? null : sw.StairwellOf(st);
        Check(well is { Trouble: StairTrouble.None, Opening.Count: 2 } && well.Top == (4, 4) && well.Landing.Count == 2 && !well.Landing.Contains((5, 4)),
            $"stairs within one room above: an opening of two tiles, stepped off beside the top ({well?.Trouble}, {string.Join(" ", well?.Landing ?? new())})");
        Check(sw.AddProp("chair", 1, 3, 4, 0) == null && sw.AddProp("rug", 1, 4, 4, 0) == null, "nothing goes in the stairwell");
        Check(sw.AddProp("chair", 1, 6, 2, 0) != null, "a chair upstairs");
        var under = new Prop { Uid = -1, Id = "stairs", Level = 0, X = 6, Z = 2, Rot = 2 };
        Check(sw.StairwellOf(under) is { Trouble: StairTrouble.Blocked } bw && bw.Blocked.Contains((6, 2)) && sw.AddProp("stairs", 0, 6, 2, 2) == null,
            "stairs that would come up under the chair do not fit");
        sw.AddRoom(1, new Rect(4, 2, 1, 6), "storage");
        Check(sw.Props.Contains(st) && sw.StairwellOf(st).Trouble == StairTrouble.Wall, "a wall drawn upstairs through the stairwell later leaves the stairs, and says so");
    }

    /// <summary>Snowballs and snowmen (Snowmen/Model/Snowballs.cs): a ball grows as it rolls, slower as it gets big, and no
    /// bigger than MaxR; stacks go three high, a smaller ball (or one a little bigger) on top; the list survives the wire.</summary>
    static void SnowmanChecks()
    {
        float r10 = Snowballs.Rolled(Snowballs.Start, 10f), r20 = Snowballs.Rolled(Snowballs.Start, 20f);
        Check(r10 > Snowballs.Start && r20 > r10 && r20 - r10 < r10 - Snowballs.Start, "a snowball grows as it rolls, slower as it gets big");
        Check(Snowballs.Rolled(Snowballs.Start, 1e5f) == Snowballs.MaxR, "and no bigger than MaxR");
        float toCarry = Snowballs.MetresTo(Snowballs.MaxCarry), toMax = Snowballs.MetresTo(Snowballs.MaxR);
        Check(toCarry > 5f && toMax < 40f, $"a ball one can still lift takes {toCarry:0} m of rolling, the biggest {toMax:0} m");
        var s = new SnowPile { Id = 7, X = -150.25f, Z = -640.5f, Balls = { 0.5f } };
        Check(Snowballs.StackProblem(s, 0.4f) == null && Snowballs.StackProblem(s, 0.52f) == null, "a smaller ball, or one a little bigger, goes on top");
        Check(Snowballs.StackProblem(s, 0.55f * 1.2f) == "too_big", "a much bigger one does not");
        s.Balls.Add(0.38f); s.Balls.Add(0.26f);
        Check(Snowballs.StackProblem(s, 0.2f) == "full", "three high is as high as it gets");
        Check(Snowballs.CentreY(s.Balls, 1) > s.Balls[0] && Snowballs.CentreY(s.Balls, 2) < Snowballs.CentreY(s.Balls, 1) + s.Balls[1] + s.Balls[2]
              && s.Height > 1.6f && s.Height < 2.4f, $"the balls sit down into each other ({s.Height:0.00} m tall)");
        s.Decor = 12345; s.Yaw = 1.25f; s.Owner = "Ann Smith; the 2nd";
        var held = new SnowPile { Id = 8, Balls = { 0.2f }, Holder = 3, Rolling = true };
        var back = Snowballs.Unpack(Snowballs.Pack(new[] { s, held }));
        Check(back.Count == 2 && back[0].Id == 7 && back[0].Count == 3 && Math.Abs(back[0].Balls[2] - 0.26f) < 1e-4f && back[0].Decor == 12345
              && back[0].Owner == s.Owner && Math.Abs(back[0].Yaw - 1.25f) < 1e-3f && !back[0].Held, "a snowman survives the wire");
        Check(back[1].Holder == 3 && back[1].Rolling && back[1].Held, "and so does who pushes a ball");
        Check(Snowballs.NewDecor(new Random(1), 5) != 0, "a decoration is never bare");
    }

    /// <summary>Campfires (Campfire/Model/Campfires.cs): they burn, glow and go out by the clock; the list survives the
    /// trip over the net; the logs and the pets' spots round a fire keep clear of each other and of the stones.</summary>
    static void CampfireChecks()
    {
        var f = new Fire { Id = 3, X = 12.5f, Z = -40.25f, Yaw = 0.7f, Owner = "Ann Smith; the 2nd", LitAt = Campfires.Minutes(2, 21.5f) };
        double lit = f.LitAt;
        Check(f.State(lit + 1) == FireState.Burning && f.Flame(lit + 60) > 0.9f && f.Glow(lit + 60) > 0.9f, "a new fire blazes");
        Check(f.Flame(lit + Campfires.Burn - 10) < 0.5f && f.Flame(lit + Campfires.Burn - 10) > 0f, "a fire burns low at the end");
        Check(f.State(lit + Campfires.Burn + 10) == FireState.Embers && f.Flame(lit + Campfires.Burn + 10) == 0f && f.Glow(lit + Campfires.Burn + 10) > 0f, "then glows as embers");
        Check(f.State(lit + Campfires.Burn + Campfires.Embers + 10) == FireState.Ash && f.Glow(lit + Campfires.Burn + Campfires.Embers + 10) == 0f, "then lies there as ash");
        Check(f.State(lit + Campfires.Burn + Campfires.Embers + Campfires.Ash + 1) == FireState.Gone, "and is gone");
        var back = Campfires.Unpack(Campfires.Pack(new[] { f, new Fire { Id = 4, Owner = "" } }));
        Check(back.Count == 2 && back[0].Id == 3 && MathF.Abs(back[0].X - f.X) < 1e-3f && MathF.Abs(back[0].Z - f.Z) < 1e-3f && back[0].Owner == f.Owner
            && Math.Abs(back[0].LitAt - lit) < 1e-2 && back[1].Owner == "", "the fires go over the net and come back the same");
        // the one who lit it stood on the side the yaw points away from: the logs lie to their left and right
        float side = Campfires.SideAngle(f);
        Check(MathF.Abs(MathF.Cos(side) - MathF.Sin(f.Yaw)) < 1e-4f && MathF.Abs(MathF.Sin(side) - MathF.Cos(f.Yaw)) < 1e-4f, "the side one lit it from is behind the fire");
        (float, float) At(float a, float r) => (MathF.Cos(a) * r, MathF.Sin(a) * r);
        var logs = new[] { At(Campfires.LogAngle(f, 0), Campfires.LogDist), At(Campfires.LogAngle(f, 1), Campfires.LogDist) };
        float half = (Seating.Body("camp_log")?.W ?? 1f) * 0.5f;
        for (int slot = 0; slot < 6; slot++)
        {
            var (px, pz) = At(Campfires.PetAngle(f, slot), Campfires.PetDist);
            Check(MathF.Sqrt(px * px + pz * pz) > Campfires.RingRadius + 0.2f, $"pet {slot} sits outside the stones");
            foreach (var (lx, lz) in logs)
            {
                // distance from the pet to the log (a segment across the radius, half its length either side)
                float len = MathF.Sqrt(lx * lx + lz * lz); float tx = -lz / len, tz = lx / len;
                float along = Math.Clamp((px - lx) * tx + (pz - lz) * tz, -half, half);
                float dx = px - (lx + tx * along), dz = pz - (lz + tz * along);
                Check(MathF.Sqrt(dx * dx + dz * dz) > 0.35f, $"pet {slot} sits clear of the logs");
            }
        }
        var place = Seating.Of("camp_log")[0];
        Check(Campfires.LogDist - place.Z - place.Stand > Campfires.RingRadius + 0.15f, "one stands to sit down on a log clear of the stones");
    }

    /// <summary>The campfire tune (Campfire/Model/GuitarSong.cs): it is made the same every time, fits in -1..1, is never
    /// silent for long, loops without a click, and its notes are in tune and on the guitar.</summary>
    static void GuitarChecks()
    {
        var sw = Stopwatch.StartNew();
        var a = GuitarSong.Render();
        long ms = sw.ElapsedMilliseconds;
        var b = GuitarSong.Render();
        Check(a.Length == (int)(GuitarSong.Length * GuitarSong.Rate) && GuitarSong.Length > 60 && GuitarSong.Length < 240, "the tune is a minute or few long");
        bool same = a.Length == b.Length, finite = true;
        float peak = 0;
        for (int i = 0; i < a.Length; i++) { if (a[i] != b[i]) same = false; if (!float.IsFinite(a[i])) finite = false; peak = MathF.Max(peak, MathF.Abs(a[i])); }
        Check(same, "the tune is the same every time");
        Check(finite && peak <= 0.91f && peak > 0.5f, $"the tune fits (peak {peak:F2})");
        int win = GuitarSong.Rate * 2, quiet = 0;
        for (int i = 0; i + win <= a.Length; i += win)
        {
            double r = 0; for (int j = 0; j < win; j++) r += a[i + j] * a[i + j];
            if (Math.Sqrt(r / win) < 0.01) quiet++;
        }
        Check(quiet == 0, $"the tune never goes silent ({quiet} quiet stretches)");
        Check(MathF.Abs(a[^1] - a[0]) < 0.05f, "the tune loops without a click");
        Check(GuitarSong.Notes.TrueForAll(n => n.Fret >= 0 && n.Fret <= 12 && n.String is >= 0 and < 6 && n.T >= 0 && n.T < GuitarSong.Length), "every note is on the guitar");
        Check(Math.Abs(new GuitarSong.Note(0, 5, 5, 1).Hz - 440) < 0.01 && Math.Abs(new GuitarSong.Note(0, 0, 0, 1).Hz - 82.41) < 0.01, "the strings are tuned (A440)");
        Check(GuitarSong.ChordAt(0) == "Em7" && GuitarSong.ChordAt(GuitarSong.Length + 0.1) == "Em7", "it starts on Em7, and so again when it loops");
        Console.WriteLine($"  guitar tune {GuitarSong.Length:F0} s, {GuitarSong.Notes.Count} notes, rendered in {ms} ms");
    }

    /// <summary>The seats (Seating.cs): every place sits on its prop, one stands to sit down clear of the prop (the player's
    /// capsule, 0.3 m round, fits there without touching its collision box), and in every house the residents can get from
    /// the tile they walk to up to the seat over open floor.</summary>
    static void SeaStyles()
    {
        // what is built on the seabed comes in the sea's materials; on land nothing changes
        var m = new LotModel(16, 14) { Sea = true, WaterOver = 9.5f };
        SeaStyle.Blank(m);
        Check(m.RoofMaterial == Styles.Shells, "an empty lot on the seabed starts with a roof of shells");
        int a = m.AddRoom(0, new Rect(3, 3, 5, 4), "living");
        Check(Styles.IsSeaWall(m.Rooms[a].WallStyle), "a room drawn on the seabed has sea walls");
        Check(m.Rooms[a].Type == SeaStyle.Room && m.Rooms[a].InteriorStyle == Styles.Nacre && m.Rooms[a].FloorStyle == Styles.ShellSand,
            "a room drawn on the seabed is a sea room, mother-of-pearl inside on shell sand");
        m.Rooms[a].WallColor = 14;
        int t = m.AddRoundRoom(0, new Rect(8, 3, 4, 4), "living");
        Check(m.Rooms[t].WallStyle == Styles.SeaStone && m.Rooms[t].WallColor == 14, "the next room takes the house's own sea walls");
        var dry = new LotModel(16, 14);
        int d = dry.AddRoom(0, new Rect(3, 3, 5, 4), "living");
        Check(!Styles.IsSeaWall(dry.Rooms[d].WallStyle) && dry.RoofMaterial == "rooftiles", "a room on land stays as it was");
        // the sea room's materials and furniture are the sea's alone, and the land's are never offered at sea
        var sea = RoomTypes.GetOrDefault(SeaStyle.Room);
        Check(sea.Sea && sea.Id == SeaStyle.Room && RoomTypes.All.All.Count(r => r.Sea) == 1, "there is one sea room");
        foreach (var id in new[] { sea.WallStyle, sea.InteriorStyle, sea.FloorStyle, Styles.Shells })
            Check(Styles.Offered(id, true) && !Styles.Offered(id, false), $"{id} is offered at sea only");
        foreach (var w in Styles.LandWalls) Check(!Styles.Offered(w, true), $"the land's wall {w} is not offered at sea");
        foreach (var f in sea.Recipe)
            Check(PropInfos.Get(f.Prop) is { Sea: true }, $"the sea room's {f.Prop} is sea furniture");
        foreach (var tpl in Templates.All.All.Where(t => !t.Rock))
            for (int seed = 1; seed <= (tpl.Id == RandomBuilding.Id ? 60 : 3); seed++)
            {
                var s = new LotModel(16, 14) { Sea = true, WaterOver = 9.5f };
                try { Templates.Apply(s, tpl.Id, seed); } catch (Exception e) { Check(false, $"{tpl.Id} {seed} on the seabed: {e.Message}"); continue; }
                Check(s.Rooms.Values.All(r => r.Type == SeaStyle.Room && Styles.IsSeaWall(r.WallStyle) && r.InteriorStyle == Styles.Nacre && r.FloorStyle == Styles.ShellSand)
                    && s.RoofMaterial == Styles.Shells, $"{tpl.Id} {seed} on the seabed is of sea rooms");
                var land = s.Props.Select(p => p.Id).Distinct().Where(id => PropInfos.Get(id) is not { } pi || !(pi.Sea || pi.Stairs)).ToList();
                Check(land.Count == 0, $"{tpl.Id} {seed} on the seabed has only the sea's furniture ({string.Join(", ", land)})");
                if (tpl.Id == RandomBuilding.Id) Check(SeaStyle.Under(s), $"random building {seed} stays under the surface ({s.TopLevel + 1} floors)");
            }
        Check(Templates.All.All.Count(t => t.SeaName != null) >= 3, "the sea has ready-made buildings of its own");
    }

    static void Seats()
    {
        const float Capsule = 0.3f;
        foreach (var id in new[] { "chair", "stool", "bench", "log_bench", "picnic_table", "school_desk" })
            foreach (int color in new[] { -1, 3 })
            {
                var body = Seating.Body(id);
                Check(body != null && Seating.IsSeat(id), $"{id} is a seat with a size");
                if (body is not { } b) continue;
                var info = PropInfos.Get(id);
                Check(info != null && b.W <= info.W * HomeNav.Tile && b.D <= info.D * HomeNav.Tile, $"the {id} fits its tiles");
                foreach (var pl in Seating.Of(id, color))
                    foreach (var q in pl.TwoSided ? new[] { pl, pl.Turned } : new[] { pl })
                    {
                        string tag = $"{id} (colour {color}) place {q.X:0.00},{q.Z:0.00}{(q.Back ? " facing back" : "")}";
                        Check(MathF.Abs(q.X) < b.W * 0.5f && MathF.Abs(q.Z) < b.D * 0.5f && q.Top > 0.3f && q.Top <= b.H, $"{tag}: on the {id}");
                        Check(q.Reach > 0.05f && q.Reach < 0.45f, $"{tag}: a sensible reach ({q.Reach})");
                        float sz = q.Z + (q.Back ? 1 : -1) * q.Stand;
                        bool clear = MathF.Abs(sz) - Capsule >= b.D * 0.5f - 0.005f || MathF.Abs(q.X) - Capsule >= b.W * 0.5f;
                        Check(clear, $"{tag}: one stands clear of the {id} to sit down (stand z {sz:0.00}, its half depth {b.D * 0.5f:0.00})");
                        // (in a lot, on the prop's own tiles or the next one along)
                        Check(MathF.Abs(sz) < info.D * HomeNav.Tile * 0.5f + HomeNav.Tile, $"{tag}: the stand point is on the tile in front at most");
                    }
            }
        // a house with each kind of seat: the residents' seats are the same places, reached over open floor
        int checkedSeats = 0;
        foreach (var (w, d) in new[] { (8, 8), (12, 12), (16, 14) })
            for (int seed = 1; seed <= 30; seed++)
            {
                var m = new LotModel(w, d);
                try { Templates.Apply(m, RandomBuilding.Id, seed); } catch { continue; }
                var nav = HomeNav.Build(m);
                var lotSeats = Seating.InLot(m).ToList();
                Check(nav.Seats.All(sp => lotSeats.Any(ls => ls.Key == sp.Key && ls.X == sp.X && ls.Z == sp.Z && ls.Top == sp.Y)), $"random building {seed} on {w}x{d}: the residents sit where Seating says");
                foreach (var sp in nav.Seats)
                {
                    var prop = m.Props.First(p => p.Uid == sp.PropUid);
                    var mine = m.FootprintTiles(prop).ToHashSet();
                    var at = ((int)MathF.Floor(sp.StandX / HomeNav.Tile), (int)MathF.Floor(sp.StandZ / HomeNav.Tile));
                    int node = nav.TileNode(sp.Level, at.Item1, at.Item2);
                    // from the tile walked to, straight on up to the seat: that tile, or one of the seat's own
                    bool ok = mine.Contains(at) || sp.Approaches.Contains(node);
                    Check(ok, $"random building {seed} on {w}x{d}: the {prop.Id} at {prop.X},{prop.Z} (level {prop.Level}) is sat down on from its own tile or the one walked to (stand {at})");
                    checkedSeats++;
                }
            }
        Check(checkedSeats > 50, $"the random buildings have seats to check ({checkedSeats})");
    }

    static void Furnishing()
    {
        foreach (var rt in RoomTypes.All.All.Where(r => !r.Rock))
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
        // a classroom: the desks in rows before the chalkboard, facing it, a free row behind each to sit down from;
        // the ready-made school and practice have what makes them one
        foreach (var (w, d) in new[] { (5, 4), (6, 5), (7, 7), (9, 6) })
            for (int seed = 1; seed <= 5; seed++)
            {
                var m = new LotModel(w + 6, d + 6);
                int id = m.AddRoom(0, new Rect(3, 3, w, d), "classroom");
                Furnisher.Furnish(m, id, seed);
                string tag = $"classroom {w}x{d} (seed {seed})";
                var board = m.Props.FirstOrDefault(p => p.Id == "chalkboard");
                var desks = m.Props.Where(p => p.Id == "school_desk").ToList();
                Check(board != null, $"{tag}: has a chalkboard");
                Check(desks.Count >= (w * d >= 30 ? 2 : 1), $"{tag}: has school desks ({desks.Count})");
                if (board == null) continue;
                var (bx, bz) = LotModel.PropFront(board);
                var taken = m.Props.Where(p => !PropInfos.Get(p.Id).Flat).SelectMany(m.FootprintTiles).ToHashSet();
                foreach (var desk in desks)
                {
                    Check(LotModel.PropFront(desk) == (-bx, -bz), $"{tag}: the desk at {desk.X},{desk.Z} faces the board");
                    Check(m.FootprintTiles(desk).All(t => m.RoomAt(0, t.X + bx, t.Z + bz) == id && !taken.Contains((t.X + bx, t.Z + bz))), $"{tag}: the row behind the desk at {desk.X},{desk.Z} is free");
                }
                // the teacher's desk: a row out beside the board, turned to it, the chair between it and the wall,
                // facing the class
                var td = m.Props.FirstOrDefault(p => p.Id == "teacher_desk");
                Check(td != null, $"{tag}: has a teacher's desk");
                var nav = HomeNav.Build(m);
                if (td != null)
                {
                    var boardTiles = m.FootprintTiles(board).ToHashSet();
                    int across((int X, int Z) t) => t.X * -bz + t.Z * bx;
                    Check(LotModel.PropFront(td) == (-bx, -bz) && m.FootprintTiles(td).All(t => boardTiles.Contains((t.X - bx, t.Z - bz)) == false
                        && boardTiles.Any(bt => across(bt) == across(t)) == false && boardTiles.Any(bt => bt.X * bx + bt.Z * bz == t.X * bx + t.Z * bz - 1)),
                        $"{tag}: the teacher's desk stands a row out beside the board, facing it");
                    var knee = m.FootprintTiles(td).Single();
                    var chair = m.Props.FirstOrDefault(p => p.Id == "chair" && m.FootprintTiles(p).Contains((knee.X - bx, knee.Z - bz)));
                    Check(chair != null && LotModel.PropFront(chair) == (bx, bz), $"{tag}: the teacher's chair is behind the desk, facing the class");
                    Check(chair == null || nav.Seats.Any(sp => sp.PropUid == chair.Uid), $"{tag}: the teacher can sit down");
                }
                Check(desks.Count == 0 || nav.Seats.Count(sp => desks.Any(dk => dk.Uid == sp.PropUid)) == desks.Count * 2, $"{tag}: residents can sit at every desk");
            }
        foreach (var (tid, must) in new[] { ("school", new[] { "chalkboard", "teacher_desk", "school_desk", "globe" }), ("practice", new[] { "sickbed", "medicine_cabinet", "apothecary_bench" }) })
            foreach (var size in WorldLayout.Lots.Select(l => (l.Width, l.Depth)).Distinct())
            {
                var m = new LotModel(size.Width, size.Depth);
                Templates.Apply(m, tid, 2);
                foreach (var id in must) Check(m.Props.Any(p => p.Id == id), $"{tid} on {size.Width}x{size.Depth}: has a {id}");
            }
    }

    static void TemplatesOnEveryLot()
    {
        foreach (var t in Templates.All.All.Where(t => !t.Rock))
            foreach (var size in WorldLayout.Lots.Select(l => (l.Width, l.Depth)).Distinct())
            {
                var m = new LotModel(size.Width, size.Depth);
                try { Templates.Apply(m, t.Id, 1); }
                catch (Exception e) { Check(false, $"{t.Id} on {size}: {e.Message}"); continue; }
                string tag = $"{t.Id} on {size.Width}x{size.Depth}";
                Check(m.Rooms.Count > 0, $"{tag}: has rooms");
                // (a tower's front door is in its round wall)
                Check(m.Openings.Any(o => o.Value.Kind == "door" && o.Key.Level == 0 && m.IsExterior(o.Key)) || m.ArcOpenings.Any(o => o.Value.Kind == "door" && o.Key.Level == 0), $"{tag}: has a front door");
                Check(m.Props.All(p => m.PropFits(p, ignoreOverlap: true)), $"{tag}: every prop stands somewhere valid");
                // (stairs open two tiles of the floor above, a ladder its own)
                for (int l = 1; l < LotModel.MaxLevels; l++)
                    Check(m.StairHoles(l).Count == m.Props.Where(p => p.Level == l - 1).Sum(p => PropInfos.Get(p.Id) is { Stairs: true } si ? (si.Ladder ? 1 : 2) : 0), $"{tag}: stairs open the floor above");
                var round = LotModel.FromJson(m.ToJson());
                Check(round.ToJson().ToJsonString() == m.ToJson().ToJsonString(), $"{tag}: save round trip");
            }
        // residents get into every room of every ready-made house and to every bed, whatever the furnisher put where
        foreach (var t in Templates.All.All.Where(t => !t.Rock))
            foreach (var size in WorldLayout.Lots.Select(l => (l.Width, l.Depth)).Distinct())
                for (int seed = 1; seed <= 6; seed++)
                {
                    var m = new LotModel(size.Width, size.Depth);
                    Templates.Apply(m, t.Id, seed);
                    var nav = HomeNav.Build(m);
                    var s = nav.Search(nav.Street[nav.Street.Count / 2]);
                    var reached = nav.Nodes(NavKind.Room).Where(n => s.Cost[n] < float.MaxValue).Select(n => nav.Pos(n)).ToList();
                    var shut = m.Rooms.Keys.Where(id => !reached.Any(p => m.RoomAt(p.Level, (int)(p.X / 1.5f), (int)(p.Z / 1.5f)) == id)).ToList();
                    string tag = $"{t.Id} (seed {seed}) on {size.Width}x{size.Depth}";
                    Check(shut.Count == 0, $"{tag}: residents reach every room (not {string.Join(",", shut.Select(id => m.Rooms[id].Type))})\n{nav.Describe(nav.Street[nav.Street.Count / 2])}");
                    Check(nav.Beds.All(b => b.ApproachIn(s) >= 0), $"{tag}: residents reach every bed\n{nav.Describe(nav.Street[nav.Street.Count / 2])}");
                }
    }

    /// <summary>Igloos (LotModel.Igloo.cs): the template makes one on every lot size from the smallest plot up, with its
    /// door, a bed and nothing poking through the dome; painting it timber gives a tower back, and a lone tower painted
    /// with snow blocks is one; nothing tall stands by the shell.</summary>
    static void Igloos()
    {
        var sizes = WorldLayout.Lots.Select(l => (l.Width, l.Depth)).Concat(new[] { (6, 6), (6, 8), (8, 9), (24, 24) }).Distinct();
        foreach (var (w, d) in sizes)
        {
            var m = new LotModel(w, d);
            Templates.Apply(m, Igloo.Id, 3);
            string tag = $"igloo on {w}x{d}";
            var rd = m.Rounds.FirstOrDefault();
            Check(m.Rounds.Count == 1 && m.IsIgloo(rd), $"{tag}: is an igloo");
            if (m.Rounds.Count != 1) continue;
            Check(m.ArcOpenings.Count(o => o.Value.Kind == "door") == 1 && m.ArcOpenings.Count(o => o.Value.Kind == "window") == 2, $"{tag}: a door and two windows");
            Check(m.Props.Any(p => p.Id is "bed" or "bed_double"), $"{tag}: a bed");
            // (its tunnel reaches out from the circle, and stays on the lot)
            float mouth = Dome.Mouth(rd.R * HomeNav.Tile) / HomeNav.Tile;
            Check(rd.Cz - mouth >= 0, $"{tag}: the tunnel's mouth is on the lot ({rd.Cz - mouth:0.00} tiles from its front)");
            Check(m.Props.Where(p => p.Level == 0 && m.RoomAt(0, p.X, p.Z) != 0).All(p => m.PropFits(p, ignoreOverlap: true)), $"{tag}: the furniture stands under the dome");
            var paint = LotModel.FromJson(m.ToJson());
            paint.Rooms[paint.RoomOf(paint.Rounds[0])].WallStyle = "timber";
            Check(!paint.IsIgloo(paint.Rounds[0]), $"{tag}: painted timber, it is a tower");
        }
        {
            var m = new LotModel(12, 12);
            int id = m.AddRoundRoom(0, new Rect(2, 2, 6, 6), "living");
            var rd = m.RoundOf(id).Value;
            Check(!m.IsIgloo(rd), "a tower is no igloo");
            m.Rooms[id].WallStyle = Styles.SnowWall;
            Check(m.IsIgloo(rd), "a lone tower of snow blocks is an igloo");
            // a wardrobe (2 m) does not fit by the shell, a chest does, and both do by the middle
            Check(m.AddProp("wardrobe", 0, rd.Cx - 3, rd.Cz, 0) == null, "no wardrobe by the igloo's shell");
            Check(m.AddProp("chest", 0, rd.Cx - 3, rd.Cz, 0) != null, "a chest by the igloo's shell");
            Check(m.AddProp("wardrobe", 0, rd.Cx, rd.Cz, 0) != null, "a wardrobe under the middle of the dome");
            m.AddRoom(1, new Rect(2, 2, 6, 6), "bedroom");
            Check(!m.IsIgloo(m.RoundOf(id) ?? rd), "with a floor built on it, an igloo is a tower");
        }
        Check(Dome.HeightAt(4.5f, 0f) > 3.5f && Dome.HeightAt(4.5f, Dome.Radius(4.5f)) == 0f, "the dome stands over its middle and comes down to its foot");
        Check(MathF.Abs(Dome.RadiusAt(4.5f, Dome.HeightAt(4.5f, 3f)) - 3f) < 0.01f, "the dome's height and radius agree");
    }

    /// <summary>The random building (the "random" template): whatever the roll, on lots from the smallest plot to the
    /// biggest, one can live in it, and the rolls differ.</summary>
    static void RandomBuildings()
    {
        var sizes = new[] { (6, 6), (7, 9), (8, 8), (10, 7), (12, 12), (14, 12), (16, 14), (20, 16), (24, 24) };
        var seen = new HashSet<string>();
        int n = 0, storeys = 0, towers = 0, ladders = 0, stairs = 0, wings = 0, fenced = 0, round = 0, rooms = 0, most = 0;
        var types = new HashSet<string>();
        var walls = new HashSet<string>();
        var roofs = new HashSet<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (w, d) in sizes)
            for (int seed = 1; seed <= 60; seed++)
            {
                var m = new LotModel(w, d);
                string tag = $"random building {seed} on {w}x{d}";
                try { Templates.Apply(m, RandomBuilding.Id, seed); }
                catch (Exception e) { Check(false, $"{tag}: {e}"); continue; }
                n++;
                var nav = HomeNav.Build(m);
                var s = nav.Search(nav.Street[nav.Street.Count / 2]);
                string plan = nav.Describe(nav.Street[nav.Street.Count / 2]);
                Check(m.Rooms.Count > 0, $"{tag}: has rooms");
                var reached = nav.Nodes(NavKind.Room).Where(k => s.Cost[k] < float.MaxValue).Select(k => nav.Pos(k)).ToList();
                var shut = m.Rooms.Keys.Where(id => !reached.Any(p => m.RoomAt(p.Level, (int)(p.X / 1.5f), (int)(p.Z / 1.5f)) == id)).ToList();
                Check(shut.Count == 0, $"{tag}: every room can be walked to from the street (not {string.Join(",", shut.Select(id => m.Rooms[id].Type))})\n{plan}");
                Check(m.Props.Where(p => HomeNav.IsBed(p.Id)).All(p => nav.Beds.Any(b => b.PropUid == p.Uid && b.ApproachIn(s) >= 0)), $"{tag}: every bed can be walked to\n{plan}");
                Check(RandomBuilding.Livable(m), $"{tag}: livable");
                Check(m.Props.All(p => m.PropFits(p)), $"{tag}: every prop stands somewhere valid, none on another ({string.Join(",", m.Props.Where(p => !m.PropFits(p)).Select(p => $"{p.Id}@{p.Level}:{p.X},{p.Z}"))})");
                Check(m.Openings.Keys.All(e => m.CanOpen(e, m.Openings[e].Kind)) && m.ArcOpenings.Keys.All(a => m.CanOpenArc(a, null)), $"{tag}: every door and window is in a wall");
                Check(m.Fences.Keys.All(m.CanFence), $"{tag}: every fence stands on open ground");
                // every way up leads somewhere
                foreach (var p in m.Props.Where(p => PropInfos.Get(p.Id) is { Stairs: true }))
                {
                    var info = PropInfos.Get(p.Id);
                    if (info.Ladder) { ladders++; Check(m.LadderExit(p) != null, $"{tag}: the ladder on floor {p.Level} leads somewhere"); }
                    else stairs++;
                    Check(m.FootprintTiles(p).Any(t => m.RoomAt(p.Level + 1, t.X, t.Z) != 0), $"{tag}: a room above the {p.Id} on floor {p.Level}");
                }
                Check(nav.Nodes(NavKind.Stair).All(k => s.Cost[k] < float.MaxValue) && nav.Nodes(NavKind.Ladder).All(k => s.Cost[k] < float.MaxValue), $"{tag}: every stair and ladder is in use\n{plan}");
                // rooms are rooms: in one piece, not a sliver
                foreach (var id in m.Rooms.Keys)
                    Check(m.TileCount(id) >= 4 && m.Bounds(id) is Rect b && Math.Min(b.W, b.D) >= 2, $"{tag}: room {id} is at least 2x2");
                var back = LotModel.FromJson(m.ToJson());
                Check(back.ToJson().ToJsonString() == m.ToJson().ToJsonString(), $"{tag}: save round trip");
                var again = new LotModel(w, d);
                Templates.Apply(again, RandomBuilding.Id, seed);
                Check(again.ToJson().ToJsonString() == m.ToJson().ToJsonString(), $"{tag}: the same seed builds the same building");
                seen.Add(m.ToJson().ToJsonString());
                if (m.TopLevel > 0) storeys++;
                if (m.Rounds.Count > 0) towers++;
                if (m.Rounds.Any(r => r.Level == 0) && m.Rooms.Keys.Count(id => m.LevelOf(id) == 0) == 1) round++;
                if (m.RoofRects(Math.Max(0, m.TopLevel)).Count > 1 || m.TopLevel > 0 && m.RoofRects(0).Count > 0) wings++;
                if (m.Fences.Count > 0) fenced++;
                rooms += m.Rooms.Count; most = Math.Max(most, m.Rooms.Count);
                foreach (var r in m.Rooms.Values) { types.Add(r.Type); walls.Add(r.WallStyle); }
                roofs.Add(m.RoofShape + " " + m.RoofMaterial);
            }
        Console.WriteLine($"random buildings: {n} in {sw.ElapsedMilliseconds} ms ({seen.Count} different): {storeys} with an upper floor, {towers} with a tower " +
            $"({round} only a tower), {wings} with more than one roof, {stairs} stairs, {ladders} ladders, {fenced} fenced, {rooms / (float)n:0.0} rooms on average (most: {most})");
        Check(seen.Count >= n * 0.98f, $"random buildings differ ({seen.Count} of {n})");
        Check(storeys > n / 4 && storeys < n, $"some random buildings have an upper floor ({storeys} of {n})");
        Check(towers > n / 10 && towers < n, $"some random buildings have a tower ({towers} of {n})");
        Check(stairs > 0 && ladders > 0, $"they use stairs and ladders ({stairs}, {ladders})");
        Check(fenced > n / 4 && fenced < n, $"some have a fence or a hedge ({fenced} of {n})");
        int landRooms = RoomTypes.All.All.Count(r => !r.Rock);
        Check(types.Count == landRooms, $"every room type turns up ({types.Count} of {landRooms})");
        Check(walls.Count == Styles.LandWalls.Length && Styles.LandWalls.All(w => Styles.Walls.Any(x => x.Id == w)), $"every wall style of the land turns up ({walls.Count} of {Styles.LandWalls.Length})");
        Check(roofs.Count == Styles.RoofShapes.Length * Styles.LandRoofs.Length, $"every roof turns up ({roofs.Count})");
        // a lot too small for a house still gets something, and nothing breaks
        foreach (var (w, d) in new[] { (1, 1), (2, 5), (3, 3), (4, 4), (5, 4) })
        {
            var m = new LotModel(w, d);
            try { Templates.Apply(m, RandomBuilding.Id, 7); Check(m.Rooms.Count > 0, $"random building on {w}x{d}: has a room"); }
            catch (Exception e) { Check(false, $"random building on {w}x{d}: {e.Message}"); }
        }
        // the lot's residents stay through a roll
        var home = new LotModel(14, 12);
        home.AddResident("Pip", null);
        Templates.Apply(home, RandomBuilding.Id, 11);
        Check(home.Residents.Count == 1, "a random building keeps the lot's residents");
        Check(RandomBuilding.Describe(home).Contains("room"), $"a roll can be described ({RandomBuilding.Describe(home)})");
    }

    /// <summary>The agents' way finding (Scripts/Agents/Model): the grid search itself, then a walk from the spawn to every
    /// town and station of this world on the coarse map, which never goes into the mountains or the storm.</summary>
    static void AgentWays(Heightfield hf)
    {
        // a wall with a gap: round through the gap; a closed wall: as near as it gets
        float Wall(int x, int z, int gapZ) => x == 10 && z != gapZ ? -1f : 1f;
        var p = GridRoute.Find(21, 21, (2, 10), (18, 10), (x, z) => Wall(x, z, 3), null, 1f, 10_000, out bool ok);
        Check(ok && p.Contains((10, 3)) && p[^1] == (18, 10), "an agent's way goes round a wall through its gap");
        var q = GridRoute.Find(21, 21, (2, 10), (18, 10), (x, z) => Wall(x, z, -1), null, 1f, 10_000, out bool ok2);
        Check(!ok2 && q[^1] == (9, 10), $"behind a closed wall the way ends at the wall ({q[^1]})");
        var sm = GridRoute.Smooth(p, (x, z) => Wall(x, z, 3), null);
        Check(sm.Count < p.Count && sm.Count >= 3, $"the way round the wall is smoothed ({p.Count} -> {sm.Count} points)");
        for (int i = 1; i < sm.Count; i++) Check(GridRoute.Clear(sm[i - 1], sm[i], (x, z) => Wall(x, z, 3), null), "a smoothed leg is clear");
        Check(!GridRoute.Clear((2, 10), (18, 10), (x, z) => Wall(x, z, 3), null), "a line through the wall is not clear");

        var sw = Stopwatch.StartNew();
        var map = new CoarseMap(hf);
        long tMap = sw.ElapsedMilliseconds;
        var from = WorldLayout.Spawn;
        var goals = WorldLayout.Towns.Select(t => (t.Name, t.Center)).Concat(WorldLayout.Rail.Stations.Select(s => (s.Name + " station", s.PlatformCenter))).ToList();
        float longest = 0;
        foreach (var (name, at) in goals)
        {
            var way = map.Route(from, at, out bool reached);
            Check(way != null && reached, $"an agent can walk from the spawn to {name}");
            if (way == null) continue;
            float len = 0;
            for (int i = 1; i < way.Count; i++) len += (way[i] - way[i - 1]).Length;
            longest = Math.Max(longest, len);
            bool clear = true;
            for (int i = 1; i < way.Count; i++)
                for (float t = 0; t <= 1; t += 0.1f)
                {
                    var pt = way[i - 1] + (way[i] - way[i - 1]) * t;
                    if (WorldLayout.InMountains(pt) || WorldLayout.Storm(pt.X, pt.Z) > 0.2f) clear = false;
                }
            Check(clear, $"the way to {name} keeps out of the mountains and the storm");
            Check(len < (at - from).Length * 2.2f + 60f, $"the way to {name} is not a long detour ({len:0} m for {(at - from).Length:0} m)");
        }
        var peak = WorldLayout.Peaks[0];
        map.Route(from, peak.At, out bool toPeak);
        Check(!toPeak, $"nobody walks up {peak.Name} (it is climbed)");
        Console.WriteLine($"  agents' ways: coarse map {tMap} ms, {goals.Count} towns and stations in {sw.ElapsedMilliseconds - tMap} ms, the longest {longest:0} m");
    }

    /// <summary>Flies the paraglider off a summit at trim, straight on, in 32 ways (Paragliding/Model/Glider.cs): Ok when one
    /// of them comes out over the valley (30 m past the mountains' foot, out of the storm), from where the pilot can land
    /// anywhere. Over: how high over the ground the best one comes out, Time: after how long.</summary>
    static (bool Ok, float Over, float Time, string Why) GlideDown(Heightfield hf, Peak pk)
    {
        float best = float.MinValue, bestT = 0f, nearest = float.MaxValue; string why = "no way";
        for (int k = 0; k < 32; k++)
        {
            float yaw = MathF.Tau * k / 32f;
            float dx = -MathF.Sin(yaw), dz = -MathF.Cos(yaw), r = WorldLayout.SummitRadius + 0.5f;
            // off the edge of the summit, the wing open 4 m over it (lower than Glider.MinClear lets it: the hard case)
            var f = new Glider.Flight { X = pk.At.X + dx * r, Z = pk.At.Z + dz * r, Yaw = yaw, Speed = 4f, Vy = -2f };
            f.Y = hf.Height(f.X, f.Z) + 4f;
            float t = 0f, open = 0f, minInto = float.MaxValue;
            string end = null;
            while (end == null && t < 900f)
            {
                open = Math.Min(1f, open + 0.1f / Glider.OpenTime);
                f.Step(0.1f, 0f, 0f, 0f, open);
                t += 0.1f;
                float into = WorldLayout.Into(f.X, f.Z);
                minInto = Math.Min(minInto, into);
                float g = hf.Height(f.X, f.Z), w = hf.WaterAt(f.X, f.Z), floor = float.IsNaN(w) ? g : Math.Max(g, w);
                if (!WorldLayout.Inside(f.X, f.Z, WorldLayout.EdgeMargin) || WorldLayout.Lost(f.X, f.Z)) end = "storm";
                else if (f.Y <= floor + 0.2f) end = "mountains";
                else if (into < -30f)
                {
                    end = "valley";
                    if (f.Y - floor > best) { best = f.Y - floor; bestT = t; }
                }
            }
            if (end != "valley" && best == float.MinValue && minInto < nearest) { nearest = minInto; why = $"at best {minInto:0} m into the mountains, down in the {end ?? "air"} at ({f.X:0}, {f.Z:0})"; }
        }
        return best > float.MinValue ? (true, best, bestT, "ok") : (false, 0f, 0f, why);
    }

    /// <summary>No street breaks off: neighbouring lots lie near enough in height for the room between them, and no triangle
    /// of a town's streets and plazas is so steep that the ground's shader makes it bare rock (from about 42 degrees).</summary>
    static void Streets(Heightfield hf)
    {
        var lots = WorldLayout.Lots;
        for (int i = 0; i < lots.Count; i++)
            for (int j = i + 1; j < lots.Count; j++)
            {
                float gap = WorldGen.LotGap(lots[i], lots[j]);
                float rise = MathF.Abs(hf.LotHeight[lots[i].Id] - hf.LotHeight[lots[j].Id]);
                if (gap < 30f && rise > gap * WorldGen.LotGrade + 0.05f) Check(false, $"{lots[i].Name} and {lots[j].Name} ({lots[i].Region}) differ by {rise:0.0} m over {gap:0.0} m");
            }
        int steep = 0, all = 0; float most = 0f; P2 at = default;
        for (int iz = 1; iz < hf.NZ - 1; iz++)
            for (int ix = 1; ix < hf.NX - 1; ix++)
                for (int k = 0; k < 2; k++)
                {
                    var p = new P2(Heightfield.WorldX(ix) + WorldLayout.Cell * (k == 0 ? 0.667f : 0.333f), Heightfield.WorldZ(iz) + WorldLayout.Cell * (k == 0 ? 0.333f : 0.667f));
                    bool street = WorldLayout.RoadEdgeDist(p, out var road) < 0.4f && road.Street;
                    if (!street && WorldLayout.PlazaEdgeDist(p, out _) >= 0.4f) continue;
                    if (WorldLayout.RiverEdgeDist(p) < 16f) continue;   // (under a bridge)
                    all++;
                    float st = hf.Steepness(p.X, p.Z);
                    if (st > 42f) steep++;
                    if (st > most) { most = st; at = p; }
                }
        Check(all > 0 && steep == 0, $"no street is a cliff ({steep} of {all} triangles are, the steepest {most:0} degrees at ({at.X:0}, {at.Z:0}))");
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
        foreach (var r in WorldLayout.Rivers) Console.WriteLine($"  river {r.Name}: {r.Length:0} m from ({r.Spring.X:0}, {r.Spring.Z:0}){(WorldLayout.Snowy(r.Spring) ? " in the snow" : "")}");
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
        Streets(hf);
        AgentWays(hf);
        foreach (var pk in WorldLayout.Peaks)
        {
            var g = GlideDown(hf, pk);
            Check(g.Ok, $"the paraglider glides down from {pk.Name} into the valley ({g.Why})");
        }
        for (int r = 0; r < hf.RiverLevels.Count; r++)
        {
            var lv = hf.RiverLevels[r];
            bool downhill = true;
            for (int i = 1; i < lv.Length; i++) if (lv[i] > lv[i - 1] + 1e-4f) downhill = false;
            Check(downhill, $"river {WorldLayout.Rivers[r].Name} only flows downhill");
            if (WorldLayout.Rivers[r] is { Brook: true } br) Check(MathF.Abs(lv[^1] - hf.RiverLevelAt(br.Feeds, 0f)) < 0.05f, $"the brook of {br.Name} comes down to it");
            else Check(lv[^1] <= WorldLayout.WaterLevel + 0.01f, $"river {WorldLayout.Rivers[r].Name} reaches the lake or the sea");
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
        // the snowy north (WorldLayout.Biome.cs): the valley green, the far north white, each town wholly one or the other
        Check(WorldLayout.Snow(WorldLayout.Spawn.X, WorldLayout.Spawn.Z) == 0f && WorldLayout.North(0, 0) == 0f, "Hearthwick lies green");
        Check(WorldLayout.Snow(0, -900) == 1f && WorldLayout.Snow(-700, -850) == 1f && WorldLayout.Snow(700, -850) == 1f, "the far north lies under snow");
        Check(WorldLayout.Snow(0, 600) == 0f && WorldLayout.Snow(-800, 100) == 0f && WorldLayout.Snow(800, 100) == 0f, "the south, the east and the west are green");
        Check(WorldLayout.Latitude(0) == 0f && WorldLayout.Latitude(WorldLayout.SnowLine - 60f) == 1f, "the northern lights are a sight of the north");
        // (a town far enough north lies in the snow; where the northernmost one is too near the valley, none does)
        Console.WriteLine($"  snow line at z = {WorldLayout.SnowLine:0}; in the snow: {string.Join(", ", gen.Where(WorldLayout.Snowy).Select(t => t.Name).DefaultIfEmpty("no town"))}");
        Check(WorldLayout.SnowLine <= -400f && WorldLayout.SnowLine >= -560f, $"the snow line keeps clear of Hearthwick (z = {WorldLayout.SnowLine:0})");
        Check(gen.All(t => WorldLayout.Snowy(t) == (t.Center.Z < WorldLayout.SnowLine)) && gen.Where(t => t.Center.Z + t.Radius < -480f).All(WorldLayout.Snowy), "the towns of the far north lie in the snow");
        Check(!WorldLayout.Snowy(WorldLayout.Towns.First(t => t.Authored)) && gen.Count(WorldLayout.Snowy) < gen.Count, "not every town lies in the snow");
        foreach (var t in WorldLayout.Towns)
        {
            bool white = WorldLayout.Snowy(t);
            bool whole = WorldLayout.Snow(t.Center.X, t.Center.Z) == (white ? 1f : 0f);
            foreach (var l in t.Lots) whole &= WorldLayout.Snow(l.Center.X, l.Center.Z) == (white ? 1f : 0f);
            for (int i = 0; i < 24; i++)
            {
                var p = t.Center + new P2(MathF.Cos(i * MathF.Tau / 24), MathF.Sin(i * MathF.Tau / 24)) * t.Radius;
                whole &= WorldLayout.Snow(p.X, p.Z) == (white ? 1f : 0f);
            }
            Check(whole, $"{t.Name} is wholly {(white ? "in the snow" : "green")}");
        }
        bool inRange = true, patchy = false;
        for (float x = -1000; x <= 1000; x += 12.5f)
            for (float z = -1000; z <= 1000; z += 12.5f)
            {
                float sn = WorldLayout.Snow(x, z), no = WorldLayout.North(x, z);
                if (!(sn >= 0f && sn <= 1f && no >= 0f && no <= 1f)) inRange = false;
                if (sn > 0.05f && sn < 0.95f) patchy = true;
            }
        Check(inRange, "snow cover is a number from 0 to 1 everywhere");
        Check(patchy, "the snow has a border, not an edge");
        // the northern lights: never by day, on most nights but not on all, for a part of the night
        int lit = 0, dark = 0; bool byDay = false; float brightest = 0f;
        for (int day = 1; day <= 300; day++)
        {
            bool any = false;
            for (float h = 12.25f; h < 36f; h += 0.25f)
            {
                float a = WorldLayout.NorthernLights(h < 24f ? day : day + 1, h % 24f);
                if (a < 0f || a > 1f) inRange = false;
                if (a > 0f) { any = true; brightest = Math.Max(brightest, a); if (h % 24f > 6.5f && h % 24f < 20.5f) byDay = true; }
            }
            if (any) lit++; else dark++;
        }
        Check(!byDay && inRange, "the northern lights only play at night");
        Check(lit > 150 && dark > 60 && brightest > 0.8f, $"the northern lights play on some nights ({lit} of 300, brightest {brightest:0.00})");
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
        if (mapPath != null) WorldMap.Save(hf, mapPath, mapSize);
        Mountains(hf);
        WorldsEnd(hf);
        {
            var sp = SeaProblems(hf, out string seaReport);
            foreach (var why in sp) Check(false, "the seabed: " + why);
            Check(true, "the seabed");
            Console.WriteLine($"  seabed: {seaReport}");
        }
        var lilies = LilyProblems(hf, out string lilyReport);
        foreach (var why in lilies) Check(false, "the water lilies: " + why);
        Console.WriteLine($"  water lilies: {lilyReport}");
        // the cable car up the highest peak (CableCar/Model/CableLine.cs)
        var cable = CableLine.Get(hf);
        Check(cable != null, $"there is a cable car up the highest peak ({CableLine.Report})");
        if (cable != null)
        {
            foreach (var why in CableProblems(hf, cable)) Check(false, "cable car: " + why);
            Console.WriteLine($"  cable car: up {cable.Peak.Name} from ({cable.Bottom.X:0}, {cable.Bottom.Z:0}), {cable.Length:0} m, {cable.Towers.Count} towers, a trip of {cable.Travel:0} s");
        }
        PlayerPlots(hf);
        Fishing(hf);
        // the caves of the mountains (Caves/Model/CaveLayout.cs)
        {
            var caves = CaveLayout.Get(hf);
            var cp = CaveProblems(hf, caves, Cliffs.Explore(hf), true, out string meshes);
            foreach (var why in cp) Check(false, "caves: " + why);
            Check(true, "caves");
            Console.WriteLine($"  caves: {CaveLayout.Report}; {meshes}");
        }
        // the castle of the dwarves (WorldLayout.Hold.cs, Dwarves/Model/HoldPlan.cs)
        {
            var hp = HoldProblems(hf, Cliffs.Explore(hf), out string report);
            foreach (var why in hp) Check(false, "the dwarves' castle: " + why);
            Check(hp.Count == 0, "the dwarves' castle");
            var hw = HallsProblems(hf, out string halls);
            foreach (var why in hw) Check(false, "the dwarves' halls: " + why);
            Check(hw.Count == 0, "the dwarves' halls");
            Console.WriteLine($"  the dwarves' halls: {halls}");
            Console.WriteLine($"  the dwarves' castle: {report}");
        }
        // the rim of the valley and the front of the mountains wind, but not under anything laid out: with both
        // straight (as they are while the seed lays out the valley) the layout and the ground under it are the same
        // (without the brooks, which are laid last of all, and only in the world as it is: Springs.cs checks those)
        Headwaters.Plain = true;
        string winding = LayoutHash(WorldGen.Generate());
        WorldLayout.StraightRim = true; WorldLayout.Build(seed);
        string straight = LayoutHash(WorldGen.Generate());
        WorldLayout.StraightRim = false; WorldLayout.Build(seed);
        Headwaters.Plain = false;
        hf = WorldGen.Generate();
        Check(straight == winding, $"the winding rim leaves everything laid out, and the ground under it, as it was ({winding}; straight: {straight})");
    }

    /// <summary>The world's end (WorldLayout.Edge.cs): the storm stands all round the world and off the coast, so nobody
    /// comes to the hard stop at its edge; it stands on nothing the seed laid out and on no summit; its wind blows out
    /// of it; and the goats keep out of it.</summary>
    /// <summary>What is wrong with the caves (Caves/Model/CaveLayout.cs): empty when nothing. There are a few; every
    /// mouth opens on ground out of the storm that one walks or climbs to, with a breath to spare; the ground has holes
    /// only at the mouths; every room has rock over it; the way from the mouth to every room is walked (a floor that
    /// keeps to the tunnels' line, gentle slopes, head room all along); and the mesh is closed but at the holes' rims.</summary>
    static List<string> CaveProblems(Heightfield hf, CaveLayout caves, Cliffs.Reach reach, bool mesh, out string meshes)
    {
        var o = new List<string>();
        var ms = new List<string>();
        if (caves.Caves.Count < 3) o.Add($"only {caves.Caves.Count} caves");
        foreach (var c in caves.Caves)
        {
            string n = c.Name;
            if (WorldLayout.Storm(c.Outside.X, c.Outside.Z) > 0f || !WorldLayout.Inside(c.Outside.X, c.Outside.Z, 60f)) o.Add($"{n} opens in the storm");
            int cell = reach.Cell(c.Outside.X, c.Outside.Z);
            if (!reach.Walked[cell] && reach.Breath[cell] < 0f) o.Add($"{n}'s mouth is not reached");
            if (Cliffs.Angle(hf, c.Outside.X, c.Outside.Z, 1.5f) > 20f) o.Add($"{n}'s mouth is not on level ground");
            if (c.Rooms.Count < 3) o.Add($"{n} has {c.Rooms.Count} rooms");
            foreach (var r in c.Rooms)
            {
                float worst = float.MaxValue;
                for (float a = 0; a < MathF.Tau; a += 0.4f)
                    for (float f = 0f; f <= 1f; f += 0.5f)
                    {
                        var q = r.World(MathF.Cos(a) * r.RU * f, MathF.Sin(a) * r.RV * f);
                        float x = q.X, z = q.Z;
                        worst = MathF.Min(worst, hf.Height(x, z) - r.Ceiling);
                    }
                if (worst < CaveLayout.Cover - 1f) o.Add($"{n} room {r.Index} has {worst:0.0} m of rock over it");
            }
            foreach (var t in c.Tunnels)
                for (int i = 1; i < t.Path.Length; i++)
                    if (MathF.Abs(t.Path[i].Y - t.Path[i - 1].Y) > 0.45f * CaveLayout.Step) { o.Add($"{n} tunnel {t.Index} is steep"); break; }
            // the ways in: from the mouth to every room, the floor where the line says and room to stand all along
            foreach (var r in c.Rooms)
            {
                var way = c.Route(-1, r.Index);
                int off = 0, low = 0;
                foreach (var p in way)
                {
                    // (out in front of the mouth the floor is the ground's; over a chasm one jumps: below)
                    if (p.Y > hf.Height(p.X, p.Z) - 0.3f || c.PitAt(p.X, p.Z, 0.6f) != null) continue;
                    float f = c.FloorAt(p.X, p.Z, p.Y);
                    if (float.IsNaN(f) || MathF.Abs(f - p.Y) > 0.5f) { off++; if (Environment.GetEnvironmentVariable("CAVE_DEBUG") != null) Console.WriteLine($"      off: ({p.X:0.0}, {p.Y:0.00}, {p.Z:0.0}) floor {f:0.00} ground {hf.Height(p.X, p.Z):0.00} along {(new P2(p.X, p.Z) - c.Foot).Dot(c.Dir):0.0} air {c.Air(p.X, p.Y + 0.5f, p.Z):0.00}"); }
                    else if (c.Air(p.X, f + 1.0f, p.Z) > -0.2f || c.Air(p.X, f + 1.9f, p.Z) > -0.1f) low++;
                }
                if (off > 0 || low > 0) { o.Add($"{n}: the way to room {r.Index} has {off} points off the floor, {low} without head room (of {way.Count})"); break; }
            }
            // the chasms: a ledge at either end, a pit between, and pillars a jump apart from one ledge to the other, each
            // with a floor on top and head room over it; the bears never go there
            foreach (var r in c.Rooms)
            {
                if (r.Kind == RoomKind.Chasm && c.PastChasm(c.Den)) o.Add($"{n}'s den is past a chasm");
                if (r.Pit is not Chasm ch) continue;
                var ps = ch.Pillars;
                if (ps.Length < 3) o.Add($"{n}'s chasm has {ps.Length} pillars");
                // (a footing's floor: the ledges at the room's floor, the pillars' tops)
                (System.Numerics.Vector2 At, float R, float Top, bool Ledge) Foot(int i)
                {
                    if (i >= 0 && i < ps.Length) return (new(ps[i].X, ps[i].Z), ps[i].R, ps[i].Top, false);
                    return (default, 0f, r.Floor, true);
                }
                for (int i = -1; i < ps.Length; i++)
                {
                    var a = Foot(i); var b = Foot(i + 1);
                    float gap;
                    if (a.Ledge) gap = r.Local(b.At.X, b.At.Y).U - b.R + ch.Half;
                    else if (b.Ledge) gap = ch.Half - (r.Local(a.At.X, a.At.Y).U + a.R);
                    else gap = (a.At - b.At).Length() - a.R - b.R;
                    float rise = b.Top - a.Top;
                    if (gap < 0.5f || gap > CaveLayout.MaxGap + 0.31f || rise > 0.75f) o.Add($"{n}'s chasm: jump {i + 1} is {gap:0.0} m, up {rise:0.0} m");
                }
                foreach (var q in ps)
                {
                    float f = c.FloorAt(q.X, q.Z, q.Top);
                    if (float.IsNaN(f) || MathF.Abs(f - q.Top) > 0.3f) o.Add($"{n}'s chasm: a pillar's top is at {f:0.0}, not {q.Top:0.0}");
                    else if (c.Air(q.X, f + 1.0f, q.Z) > -0.2f || c.Air(q.X, f + 1.9f, q.Z) > -0.1f) o.Add($"{n}'s chasm: no head room over a pillar");
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    var l = r.World(side * (ch.Half + 1.2f), 0f);
                    float f = c.FloorAt(l.X, l.Z, r.Floor);
                    if (float.IsNaN(f) || MathF.Abs(f - r.Floor) > 0.4f) o.Add($"{n}'s chasm has no ledge at its {(side < 0 ? "near" : "far")} end");
                }
                // (a hole all the way down between the ledge and the first pillar)
                var mid = r.World(-ch.Half + 0.45f, r.Local(ps[0].X, ps[0].Z).V);
                if (c.Air(mid.X, r.Floor - Chasm.FallLine - 1f, mid.Z) > -0.1f || c.Air(mid.X, ch.Bottom + 1.5f, mid.Z) > -0.1f) o.Add($"{n}'s chasm has no pit");
            }
            float fd = c.FloorAt(c.Rooms[c.Den].At.X, c.Rooms[c.Den].At.Z, c.Rooms[c.Den].Floor);
            if (float.IsNaN(fd) || MathF.Abs(fd - c.Rooms[c.Den].Floor) > 0.5f) o.Add($"{n}'s den has no floor");
        }
        foreach (var c in caves.Caves) DripProblems(c, o);
        // holes in the ground only at the mouths
        int cw = hf.NX - 1;
        var gate = Hearthwick.Dwarves.Model.HallsPlan.GateCells(hf).ToHashSet();   // (and where the way in to the dwarves' halls is)
        foreach (int k in caves.Hidden)
        {
            if (gate.Contains(k) || Enumerable.Range(0, 25).Any(q => gate.Contains(k + (q / 5 - 2) * cw + q % 5 - 2))) continue;
            float x = Heightfield.WorldX(k % cw) + 1f, z = Heightfield.WorldZ(k / cw) + 1f;
            if (!caves.Caves.Any(c => (c.Foot - new P2(x, z)).Length < 18f)) { o.Add($"a hole in the ground at ({x:0}, {z:0}), away from every mouth"); break; }
        }
        if (caves.Caves.Any(c => !caves.Hidden.Any(k => (c.Foot - new P2(Heightfield.WorldX(k % cw) + 1f, Heightfield.WorldZ(k / cw) + 1f)).Length < 8f))) o.Add("a mouth with no hole in the ground");
        if (mesh)
        {
            foreach (var c in caves.Caves)
            {
                var m = CaveMesher.Build(c, caves);
                // every edge is shared by two triangles, but on the hidden cells' rims (where the terrain's mesh goes on)
                var edges = new Dictionary<(long, long), int>();
                long Key(System.Numerics.Vector3 v) => ((long)MathF.Round(v.X * 500f) * 73856093L) ^ ((long)MathF.Round(v.Y * 500f) * 19349663L) ^ ((long)MathF.Round(v.Z * 500f) * 83492791L);
                void Tris(List<System.Numerics.Vector3> l)
                {
                    for (int i = 0; i < l.Count; i += 3)
                        for (int e = 0; e < 3; e++)
                        {
                            long a = Key(l[i + e]), b = Key(l[i + (e + 1) % 3]);
                            var k = a < b ? (a, b) : (b, a);
                            edges[k] = edges.GetValueOrDefault(k) + 1;
                        }
                }
                Tris(m.Rock); Tris(m.Ground);
                // (an open edge on a cell's edge is the rim of the hole, where the terrain's mesh goes on)
                var keyPos = new Dictionary<long, System.Numerics.Vector3>();
                foreach (var v in m.Rock) keyPos[Key(v)] = v;
                foreach (var v in m.Ground) keyPos[Key(v)] = v;
                bool OnLine(float u, float v, float origin) { float fa = (u - origin) / WorldLayout.Cell, fb = (v - origin) / WorldLayout.Cell; return MathF.Abs(fa - MathF.Round(fa)) < 2e-3f && MathF.Abs(fb - MathF.Round(fb)) < 2e-3f && MathF.Round(fa) == MathF.Round(fb); }
                int open = 0, rim = 0;
                var loose = new List<(System.Numerics.Vector3 A, System.Numerics.Vector3 B)>();
                foreach (var e in edges)
                {
                    if (e.Value != 1) continue;
                    var a = keyPos[e.Key.Item1]; var b = keyPos[e.Key.Item2];
                    // (or within half a metre of the terrain's own cells: a notch at a corner of the hole)
                    bool AtRim(System.Numerics.Vector3 v) => !caves.Covered(v.X - 0.5f, v.Z) || !caves.Covered(v.X + 0.5f, v.Z) || !caves.Covered(v.X, v.Z - 0.5f) || !caves.Covered(v.X, v.Z + 0.5f);
                    if (OnLine(a.X, b.X, -WorldLayout.HalfSize) || OnLine(a.Z, b.Z, WorldLayout.MinZ) || (AtRim(a) && AtRim(b) && a.Y > hf.Height(a.X, a.Z) - 0.3f)) rim++; else loose.Add((a, b));
                }
                // (a T: an edge cut in two on one side and whole on the other is closed all the same)
                static float SegDist(System.Numerics.Vector3 p, System.Numerics.Vector3 a, System.Numerics.Vector3 b)
                {
                    var ab = b - a; float t = Math.Clamp(System.Numerics.Vector3.Dot(p - a, ab) / Math.Max(ab.LengthSquared(), 1e-12f), 0f, 1f);
                    return (a + ab * t - p).Length();
                }
                foreach (var (a, b) in loose)
                {
                    // (a sliver a hair long where a cut runs along a cell's edge does not count)
                    if ((a - b).Length() < 0.03f) continue;
                    bool closed = loose.Any(f => (f.A != a || f.B != b) && ((SegDist(a, f.A, f.B) < 2e-3f && SegDist(b, f.A, f.B) < 2e-3f) || (SegDist(f.A, a, b) < 2e-3f && SegDist(f.B, a, b) < 2e-3f)));
                    if (!closed) { open++; if (open < 12 && Environment.GetEnvironmentVariable("CAVE_DEBUG") != null) Console.WriteLine($"      open: ({a.X:0.00}, {a.Y:0.00}, {a.Z:0.00}) - ({b.X:0.00}, {b.Y:0.00}, {b.Z:0.00}) ground {hf.Height(a.X, a.Z):0.00} hidden {caves.Covered(a.X, a.Z)}/{caves.Covered(b.X, b.Z)} along {(new P2(a.X, a.Z) - c.Foot).Dot(c.Dir):0.0}"); }
                }
                ms.Add($"{c.Name} {m.Rock.Count / 3} + {m.Ground.Count / 3} triangles, {m.Samples / 1000}k samples, {m.Ms} ms, {rim} edges on the holes' rims, {open} open elsewhere");
                if (m.Rock.Count == 0 || m.Ground.Count == 0) o.Add($"{c.Name} has no mesh");
                // (a sliver or two where cuts meet at a corner of a cell is let go)
                if (open > 4) o.Add($"{c.Name}'s mesh is open at {open} edges off the holes' rims");
            }
        }
        meshes = string.Join("; ", ms);
        return o;
    }

    /// <summary>What is wrong with a cave's dripstone (Caves/Model/Dripstone.cs): every room has some, all of it stands on a floor or
    /// hangs from a ceiling; what one bumps into leaves the ways between the rooms, the rooms' middles, the ledges over a chasm and
    /// the rune stone free, what hangs ends over everybody's head; and the bears find places to go.</summary>
    static void DripProblems(Cave c, List<string> o)
    {
        var drip = c.Dripstone;
        string n = c.Name;
        int low = 0, floating = 0, buried = 0;
        foreach (var d in drip.All)
        {
            float x = d.At.X, z = d.At.Z;
            if (d.Kind is DripKind.Stalactite or DripKind.Curtain)
            {
                float tip = d.Y - d.H;
                bool over = drip.All.Any(q => q.Kind == DripKind.Stalagmite && q.Solid && (q.At - d.At).Length < 0.05f);
                float f = c.PitAt(x, z, 0.4f)?.Floor ?? c.FloorAt(x, z, tip - Dripstone.Head);
                if (!over && !float.IsNaN(f) && tip - f < Dripstone.Head - 0.35f) low++;
                if (c.Air(x, d.Y + 0.2f, z) < 0f) floating++;
            }
            if (d.Kind is DripKind.Stalagmite or DripKind.Basin or DripKind.Boulder or DripKind.Column && (c.Air(x, d.Y - 0.12f, z) < 0f || c.Air(x, d.Y + 0.25f, z) > 0f)) floating++;
            if (d.Kind == DripKind.Column && c.Air(x, d.Y + d.H + 0.2f, z) < 0f) floating++;
            if (d.Kind == DripKind.Stalagmite && c.Air(x, d.Y + d.H * 0.6f, z) > 0.05f) buried++;
            if (!d.Solid) continue;
            if (drip.FromLanes(d.At) < d.R + Dripstone.Lane - 0.01f) { o.Add($"{n}: a {d.Kind} stands in the way at ({x:0}, {z:0})"); break; }
            if (c.PitAt(x, z, 2.5f) != null) { o.Add($"{n}: a {d.Kind} stands at the chasm"); break; }
        }
        if (low > 0) o.Add($"{n}: {low} pieces of dripstone hang too low");
        if (floating > 0) o.Add($"{n}: {floating} pieces of dripstone hang or stand in the air");
        if (buried > 0) o.Add($"{n}: {buried} stalagmites go into the rock");
        foreach (var r in c.Rooms)
        {
            if (!drip.All.Any(d => d.Room == r.Index)) o.Add($"{n}: no dripstone in room {r.Index}");
            if (drip.Blocks(r.At.X, r.At.Z, 1.2f)) o.Add($"{n}: something stands in the middle of room {r.Index}");
            // (a bear picks its places like this)
            int free = 0;
            for (float a = 0f; a < MathF.Tau; a += 0.2f)
                for (float f = 0.2f; f < 1f; f += 0.2f)
                {
                    var q = r.World(MathF.Cos(a) * r.RU * f, MathF.Sin(a) * r.RV * f);
                    if (r.OnFloor(q.X, q.Z, 1.4f) && !drip.Blocks(q.X, q.Z, 0.65f) && drip.Clear(q, r.At, 0.65f)) free++;
                }
            if (!c.PastChasm(r.Index) && free < 20) o.Add($"{n}: a bear finds only {free} places in room {r.Index}");
        }
        foreach (var s in Hearthwick.Runestones.Model.RuneStones.Get(c.Ground))
            if (s.Cave == c.Index && (drip.Blocks(s.At.X, s.At.Z, 0.5f) || drip.Blocks(s.Stand.X, s.Stand.Z, 0.6f) || !drip.Clear(s.Stand, c.Rooms[s.Room].At, 0.35f))) o.Add($"{n}: dripstone stands before the rune stone");
    }

    /// <summary>What is wrong with a cable car line (CableCar/Model/CableLine.cs): empty when nothing.</summary>
    static List<string> CableProblems(Heightfield hf, CableLine line)
    {
        var o = new List<string>();
        var b = line.Bottom;
        if (WorldLayout.Into(b.X, b.Z) > -14f || WorldLayout.Storm(b.X, b.Z) > 0f) o.Add("the valley station is not in the valley");
        if (WorldLayout.LaidOutDist(b.X, b.Z) < 20f) o.Add("the valley station stands on something laid out");
        if ((line.Top - line.Peak.At).Length > WorldLayout.SummitRadius + CableLine.HallHalfL) o.Add("the summit station is not by the summit");
        if (line.Peak != WorldLayout.Peaks[0]) o.Add("it does not go up the highest peak");
        // the cabins keep clear of the ground all the way (they hang Hang under the rope)
        int low = 0;
        for (float s = line.MouthBottom + 2f; s < line.MouthTop - 2f; s += 1f)
            for (int side = -1; side <= 1; side += 2)
            {
                var p = line.At(s, side);
                if (line.RopeY(s) - CableLine.Hang - CableLine.CabinBelow < hf.Height(p.X, p.Z) - 0.05f) low++;
            }
        if (low > 0) o.Add($"the cabins scrape the ground at {low} places");
        foreach (var t in line.Towers)
        {
            if (!float.IsNaN(hf.WaterAt(t.At.X, t.At.Z))) o.Add($"tower {t.Index} stands in water");
            if (t.Height < CableLine.MinTower - 0.01f || t.Height > CableLine.MaxTower + 0.01f) o.Add($"tower {t.Index} is {t.Height:0} m tall");
        }
        // the trip: the cabins pass each other, wait at the stations in turn, and a cabin is always due within a cycle
        double P = line.Period;
        var c0 = line.Cabin(0, 1.0); var c1 = line.Cabin(1, 1.0);
        if (c0.Dock != 0 || c1.Dock != 1) o.Add("the cabins do not start at opposite stations");
        var m0 = line.Cabin(0, CableLine.Dwell + line.Travel * 0.5); var m1 = line.Cabin(1, CableLine.Dwell + line.Travel * 0.5);
        if (MathF.Abs(m0.Along - m1.Along) > 1f || m0.Dock != -1) o.Add("the cabins do not pass each other halfway");
        if (line.Due(0, 5.0, out _) != 0f || line.Due(1, 5.0, out _) != 0f || line.Due(0, CableLine.Dwell + 3.0, out _) > line.Travel) o.Add("the timetable is off");
        for (double t = 0; t < P; t += 0.5)
        {
            var c = line.Cabin(0, t);
            if (c.Along < -0.01f || c.Along > line.Length + 0.01f) { o.Add("a cabin leaves the line"); break; }
        }
        return o;
    }

    /// <summary>The seabed off the coast (WorldLayout.Seabed.cs): the shallows, and the ground within reach of anything
    /// laid out, are what they were with a plain sea; out past them there is room before the storm, a drop-off from a
    /// shelf to deep water all along the coast, no new land, every kind of seabed, and a trench out of the storm.</summary>
    static List<string> SeaProblems(Heightfield hf, out string report)
    {
        var o = new List<string>();
        // the same world with a plain sea: what the seabed may not touch must be the same to the last bit
        WorldLayout.PlainSea = true;
        var plain = WorldGen.Generate();
        WorldLayout.PlainSea = false;
        int moved = 0, risen = 0;
        float landMoved = 0f;
        for (float z = 300f; z <= WorldLayout.HalfSize; z += WorldLayout.Cell)
            for (float x = -WorldLayout.HalfSize; x <= WorldLayout.HalfSize; x += WorldLayout.Cell)
            {
                float a = hf.Height(x, z), b = plain.Height(x, z), off = -WorldLayout.CoastDist(x, z);
                if (a == b) continue;
                if (off < 0f) landMoved = MathF.Max(landMoved, MathF.Abs(a - b));
                if ((off >= 0f && off <= WorldLayout.Shallows) || WorldLayout.LaidOutDist(x, z) < 60f) moved++;
                // (the nereids' island rises out of the sea on purpose)
                else if (off > 0f && a > WorldLayout.WaterLevel - 2f && a > b
                         && WorldLayout.Palace?.Near(x, z) != true) risen++;
            }
        if (moved > 0) o.Add($"{moved} samples of the shallows, the land or near what is laid out moved");
        // (the land moves only where a side range's foot comes down to the sea, and only a little)
        if (landMoved > 0.5f) o.Add($"the land moved by up to {landMoved:0.00} m");
        if (risen > 0) o.Add($"{risen} samples of the seabed rose to within 2 m of the surface");

        // along the coast, every 8 m: how far out one swims before the mist, how deep it gets before that, and how
        // steep the drop-off is
        var room = new List<float>();
        int cols = 0, deepCols = 0, walls = 0, wallCols = 0;
        float deepest = 0f;
        for (float x = -700f; x <= 700f; x += 8f)
        {
            float coast = WorldLayout.CoastZ(x);
            float clear = 0f, maxDepth = 0f;
            bool held = false;
            for (float off = 0f; off < 400f; off += 2f)
            {
                float z = coast + off;
                if (z > WorldLayout.HalfSize || WorldLayout.Storm(x, z) > 0f) break;
                clear = off;
                if (off > WorldLayout.Shallows && WorldLayout.LaidOutDist(x, z) < WorldLayout.SeaFree) held = true;
                maxDepth = MathF.Max(maxDepth, WorldLayout.WaterLevel - hf.Height(x, z));
            }
            room.Add(clear);
            deepest = MathF.Max(deepest, maxDepth);
            if (held) continue;
            cols++;
            if (maxDepth >= (WorldLayout.SeaFloorAt(x) == WorldLayout.SeaFloor.Sand ? 20f : 25f)) deepCols++;
            var kind = WorldLayout.SeaFloorAt(x);
            if (kind == WorldLayout.SeaFloor.Sand || MathF.Abs(x - WorldLayout.TrenchX) < 60f) continue;
            // (a wall: somewhere over the drop-off it is steeper than 50 degrees)
            float lip = WorldLayout.DropOff(x, coast);
            float steep = 0f;
            for (float off = lip - 10f; off < lip + 40f; off += 1f) steep = MathF.Max(steep, hf.Steepness(x, coast + off));
            wallCols++;
            if (steep >= 50f) walls++;
        }
        room.Sort();
        float lo = room[room.Count / 10], mid = room[room.Count / 2];
        if (mid < 150f) o.Add($"half the coast has less than {mid:0} m of sea before the mist");
        if (lo < 110f) o.Add($"a tenth of the coast has less than {lo:0} m of sea before the mist");
        if (cols == 0 || deepCols < cols * 0.9f) o.Add($"only {deepCols} of {cols} stretches of the coast get deep (25 m, off the sand 20) before the mist");
        if (wallCols > 0 && walls < wallCols * 0.85f) o.Add($"only {walls} of {wallCols} stretches off reef, kelp and canyons have a wall at the drop-off");

        // every kind of seabed has a reach of its own along the open coast
        var kinds = WorldLayout.SeaReaches.Where(r => r.X1 > -900f && r.X0 < 900f).Select(r => r.Kind).Distinct().Count();
        if (kinds < 4) o.Add($"only {kinds} kinds of seabed along the coast");
        // the trench: deep, and clear of the mist for a good way out
        float tc = WorldLayout.CoastZ(WorldLayout.TrenchX), tl = WorldLayout.DropOff(WorldLayout.TrenchX, tc);
        float trench = 0f, trenchClear = 0f;
        for (float off = tl; off < tl + 120f; off += 2f)
        {
            float z = tc + off, best = 0f;
            for (float dx = -WorldLayout.TrenchHalf * 1.5f; dx <= WorldLayout.TrenchHalf * 1.5f; dx += 2f)
                best = MathF.Max(best, WorldLayout.WaterLevel - hf.Height(WorldLayout.TrenchX + dx, z));
            trench = MathF.Max(trench, best);
            if (best >= 55f && WorldLayout.Storm(WorldLayout.TrenchX, z) <= 0f) trenchClear += 2f;
        }
        if (trench < 60f) o.Add($"the trench is only {trench:0} m deep");
        if (trenchClear < 30f) o.Add($"the trench is deep and clear of the mist for only {trenchClear:0} m");

        // a diver who runs out of air anywhere at sea is laid on a beach (World/Beach.cs) not too far off
        float farBeach = 0f;
        for (float x = -900f; x <= 900f; x += 75f)
            foreach (float off in new[] { 60f, 140f, 220f })
            {
                float z = WorldLayout.CoastZ(x) + off;
                if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 4f) || WorldLayout.Lost(x, z) || float.IsNaN(hf.WaterAt(x, z))) continue;
                var from = new P2(x, z);
                var at = Beach.Near(hf, from).Cast<P2?>().FirstOrDefault();
                if (at is not P2 b) { o.Add($"no beach within {Beach.Reach:0} m of ({x:0}, {z:0})"); continue; }
                farBeach = MathF.Max(farBeach, (b - from).Length);
            }
        if (farBeach > 400f) o.Add($"a diver may be laid down {farBeach:0} m off");

        // the Crystal of the Sea (Diving/Model/CrystalSpot.cs): one spot, there and back on one breath
        var cs = CrystalSpot.Find(hf);
        string crystal = "nowhere";
        if (cs == null) o.Add("no place for the Crystal of the Sea");
        else
        {
            float swim = (cs.Beach - cs.At).Length;
            crystal = $"at ({cs.At.X:0}, {cs.At.Z:0}), {cs.Depth:0.0} m down on the {cs.Floor.ToString().ToLowerInvariant()}, {swim:0} m off a beach";
            if (cs.Depth < CrystalSpot.MinDepth || cs.Depth > CrystalSpot.MaxDepth) o.Add($"the crystal lies {cs.Depth:0.0} m down");
            if (swim > CrystalSpot.MaxSwim + 1f) o.Add($"the crystal is a {swim:0} m swim");
            if (WorldLayout.Storm(cs.At.X, cs.At.Z) > 0f) o.Add("the crystal lies in the mist");
            var again = CrystalSpot.Find(hf);
            if (again == null || again.At != cs.At || again.Yaw != cs.Yaw) o.Add("the crystal is somewhere else the second time");
        }

        // Nerissa's shack (Shack/Model/ShackSpot.cs): one on the sand, by the water, clear of everything, its stairs on the beach
        var sh = ShackSpot.Find(hf);
        string shack = "nowhere";
        if (sh == null) o.Add("no place for the shack");
        else
        {
            float toCrystal = cs == null ? 0f : (cs.At - sh.At).Length;
            shack = $"at ({sh.At.X:0}, {sh.At.Z:0}), {sh.Ground:0.0} m over the sea, {sh.Steps} steps, {toCrystal:0} m from the crystal";
            var foot = sh.Foot;
            if (!float.IsNaN(hf.WaterAt(foot.X, foot.Z))) o.Add("the shack's stairs end in the water");
            if (toCrystal > 900f) o.Add($"the shack is {toCrystal:0} m from the crystal");
            if (sh.Steps > 7) o.Add($"the shack has {sh.Steps} steps");
            var (lx, lz) = sh.Local(foot.X, foot.Z);
            if (MathF.Abs(lx) > 0.01f || lz > -(ShackSpot.D * 0.5f + ShackSpot.Porch)) o.Add($"the stairs are at ({lx:0.0}, {lz:0.0}) in the shack's frame");
            if (!sh.Inside(sh.At.X, sh.Ground + ShackSpot.Deck, sh.At.Z) || sh.Inside(foot.X, sh.Ground, foot.Z)) o.Add("inside the shack is not inside it");
        }

        // the sunken places and the creatures' ways (SeaLife/Model)
        var places = SeaPlaces.Get(hf);
        foreach (var why in SeaRoutes.Check(hf)) o.Add(why);
        var placesAgain = SeaPlaces.Find(hf);
        if (!placesAgain.Select(p => (p.Kind, p.At, p.Yaw, p.Parts.Count)).SequenceEqual(places.Select(p => (p.Kind, p.At, p.Yaw, p.Parts.Count)))) o.Add("the sunken places are somewhere else the second time");
        string sunken = string.Join(", ", places.Select(p => $"{p.Id} {p.Depth:0} m down ({p.At.X:0}, {p.At.Z:0}){(p.Kind == SeaPlaceKind.Town ? $" {p.Parts.Count(q => q.Kind == SeaPartKind.House)} houses" : "")}"));
        string swimmers = string.Join(" ", SeaRoutes.Get(hf).Routes.GroupBy(r => r.Kind).Select(g => $"{g.Count()} {g.Key}").Concat(SeaRoutes.Get(hf).Homes.GroupBy(r => r.Kind).Select(g => $"{g.Count()} {g.Key}")));

        // plots on the seabed (World/Plots.cs): how many of the places one might try have room for a small house
        int tried = 0, fits = 0;
        var refused = new Dictionary<string, int>();
        for (float x = -740f; x <= 740f; x += 20f)
            for (float off = 50f; off <= 230f; off += 18f)
            {
                var (tx, tz) = Plots.TileAt(x, WorldLayout.CoastZ(x) + off);
                var s = Plots.Make(tx, tz, tx + 9, tz + 8, 0);
                var why = Plots.Problem(s, hf, out float pad);
                if (why != null && why.Contains("storm")) continue;
                tried++;
                if (why != null) { refused[why] = refused.GetValueOrDefault(why) + 1; continue; }
                fits++;
                if (!Plots.AtSea(s)) o.Add($"a plot {off:0} m off the coast is not at sea");
                if (hf.WaterAt(s.Center.X, s.Center.Z) - pad < Plots.SeaDepth) o.Add($"a plot's pad at ({s.Center.X:0}, {s.Center.Z:0}) is too high under the water");
            }
        if (fits < tried / 5) o.Add($"only {fits} of {tried} plots fit on the seabed");
        string sea = $"plots fit at {fits} of {tried} places (else {string.Join(", ", refused.OrderByDescending(r => r.Value).Take(4).Select(r => $"{r.Key}: {r.Value}"))})";

        report = $"{string.Join(" ", WorldLayout.SeaReaches.Select(r => $"{r.Kind.ToString().ToLowerInvariant()}@{r.X0:0}"))}; " +
            $"trench at x {WorldLayout.TrenchX:0}, {trench:0} m deep ({trenchClear:0} m of it clear); sea before the mist {room[0]:0} / {lo:0} / {mid:0} m (least, tenth, half); " +
            $"{deepCols} of {cols} free stretches deep, {walls} of {wallCols} walled; deepest {deepest:0} m; the land moved {landMoved:0.00} m at most; " +
            $"the farthest beach {farBeach:0} m; the crystal {crystal}; the shack {shack}; sunken: {sunken}; {swimmers}; {sea}";
        return o;
    }

    /// <summary>What is wrong with the dolphins' pods (World/Sea.cs): too few, on land or in shallows, too far out for a
    /// swimmer, in the mist, or not the same when laid out again.</summary>
    static List<string> Dolphins(Heightfield hf, List<Sea.Pod> pods)
    {
        var o = new List<string>();
        if (pods.Count < Sea.MinPods) o.Add($"only {pods.Count} pods");
        foreach (var p in pods)
        {
            string n = $"the pod at ({p.At.X:0}, {p.At.Z:0})";
            float off = -WorldLayout.CoastDist(p.At.X, p.At.Z);
            if (Sea.Depth(hf, p.At.X, p.At.Z) < Sea.HomeDepth) o.Add($"{n} is in shallow water");
            if (off < Sea.Near - 1f || off > Sea.Far + 1f) o.Add($"{n} is {off:0} m off the coast");
            for (float a = 0; a < MathF.Tau; a += 0.3f)
                if (WorldLayout.Storm(p.At.X + MathF.Cos(a) * p.Radius, p.At.Z + MathF.Sin(a) * p.Radius) > 0f) { o.Add($"{n} roams into the mist"); break; }
            if (p.Count < 2 || p.Calves < 0) o.Add($"{n} has {p.Count} dolphins");
        }
        var again = Sea.MakePods(hf);
        if (again.Count != pods.Count || again.Where((q, i) => q != pods[i]).Any()) o.Add("laid out again, the pods are not the same");
        return o;
    }

    static void WorldsEnd(Heightfield hf)
    {
        float S(P2 p) => WorldLayout.Storm(p.X, p.Z);
        bool Ring(P2 c, float r)
        {
            if (S(c) > 0f) return false;
            for (float a = 0; a < MathF.Tau; a += 0.3f) if (S(c + new P2(MathF.Cos(a), MathF.Sin(a)) * r) > 0f) return false;
            return true;
        }
        foreach (var t in WorldLayout.Towns) Check(Ring(t.Center, t.Radius), $"{t.Name} is clear of the storm");
        Check(WorldLayout.Lots.All(l => { var (ex, ez) = WorldLayout.LotExtent(l); return Ring(l.Center, MathF.Max(ex, ez) * 0.75f); }), "no lot in the storm");
        foreach (var r in WorldLayout.Roads) Check(r.Points.All(q => S(q) == 0f), $"{r.Name} keeps out of the storm");
        bool railClear = true;
        for (float d = 0; d < WorldLayout.Rail.Length; d += 8f) railClear &= S(WorldLayout.Rail.At(d)) == 0f;
        Check(railClear, "the railway keeps out of the storm");
        Check(WorldLayout.Rail.Stations.All(st => Ring(st.Center, StationSite.PlatformLength * 0.5f)), "no station in the storm");
        Check(WorldLayout.Fields.All(f => Ring(f.Center, MathF.Max(f.W, f.D) * 0.6f)), "no field in the storm");
        foreach (var st in WorldLayout.Sites) Check(Ring(st.Center, st.Radius), $"{st.Id} is clear of the storm");
        Check(S(WorldLayout.Spawn) == 0f && Ring(WorldLayout.LakeCenter, WorldLayout.LakeRadius), "the spawn point and the lake are clear of the storm");
        foreach (var pk in WorldLayout.Peaks) Check(Ring(pk.At, WorldLayout.SummitRadius + 20f), $"{pk.Name} stands clear of the storm");

        // nobody comes to the hard stop: all along it (EdgeMargin in from the edge) the storm throws one down
        int open = 0, border = 0;
        float m = WorldLayout.EdgeMargin;
        void Edge(float x, float z) { border++; if (!WorldLayout.Lost(x, z)) open++; }
        for (float x = -WorldLayout.HalfSize + m; x <= WorldLayout.HalfSize - m; x += 4f) { Edge(x, WorldLayout.MinZ + m); Edge(x, WorldLayout.MaxZ - m); }
        for (float z = WorldLayout.MinZ + m; z <= WorldLayout.MaxZ - m; z += 4f) { Edge(-WorldLayout.HalfSize + m, z); Edge(WorldLayout.HalfSize - m, z); }
        Check(open == 0, $"the storm stands all round the world ({open} of {border} places along its edge are open)");
        // and it does not begin as a wall: from the first mist to where one is thrown down it is a good walk
        int sudden = 0;
        for (float z = WorldLayout.MinZ + 8f; z < WorldLayout.MaxZ; z += 8f)
            for (float x = -WorldLayout.HalfSize + 8f; x < WorldLayout.HalfSize; x += 8f)
                if (WorldLayout.Lost(x, z))
                    foreach (var (dx, dz) in new[] { (30f, 0f), (-30f, 0f), (0f, 30f), (0f, -30f) })
                        if (WorldLayout.Inside(x + dx, z + dz) && WorldLayout.Storm(x + dx, z + dz) <= 0f) { sudden++; break; }
        Check(sudden == 0, $"the storm closes in slowly ({sudden} places go from clear to lost within 30 m)");
        // at sea: nobody swims far out, and the water near the shore is clear
        int far = 0, near = 0;
        for (float x = -WorldLayout.HalfSize + 20f; x <= WorldLayout.HalfSize - 20f; x += 8f)
        {
            float coast = WorldLayout.CoastZ(x);
            float out_ = WorldLayout.OffCoast * 1.25f + 5f;
            if (coast + out_ < WorldLayout.MaxZ - WorldLayout.EdgeMargin && !WorldLayout.Lost(x, coast + out_)) far++;
            if (MathF.Abs(x) < 700f && WorldLayout.Storm(x, coast + 60f) > 0f) near++;
        }
        Check(far == 0, $"nobody swims far out to sea ({far} places {WorldLayout.OffCoast * 1.25f + 5f:0} m off the coast are open)");
        Check(near == 0, $"the water near the shore is clear of the mist ({near} places 60 m off the coast are not)");
        // the wind blows out of the storm: a step along it and the storm is thinner
        int wind = 0, against = 0;
        for (float z = WorldLayout.MinZ + 30f; z < WorldLayout.MaxZ - 30f; z += 24f)
            for (float x = -WorldLayout.HalfSize + 30f; x < WorldLayout.HalfSize - 30f; x += 24f)
            {
                float here = WorldLayout.Storm(x, z);
                if (here < 0.2f || here > 0.8f) continue;
                var w = WorldLayout.StormWind(x, z);
                wind++;
                if (MathF.Abs(w.Length - 1f) > 0.01f || WorldLayout.Storm(x + w.X * 10f, z + w.Z * 10f) >= here) against++;
            }
        Check(wind > 100 && against < wind * 0.02f, $"the storm's wind blows out of it ({against} of {wind} places not)");
        Check(WorldLayout.NearestTown(new P2(-WorldLayout.HalfSize, WorldLayout.MinZ)) != null && WorldLayout.Towns.All(t => WorldLayout.NearestTown(t.Center) == t), "the nearest town is found");
        Check(WorldLayout.RegionAt(new P2(0f, WorldLayout.MaxZ - 20f)) == WorldLayout.StormSeaName, "far out at sea is the Misty Deep");
        Check(WorldLayout.RegionAt(new P2(WorldLayout.HalfSize - 20f, 0f)) == WorldLayout.StormName && WorldLayout.RegionAt(new P2(-600f, WorldLayout.MinZ + 18f)) == WorldLayout.StormName, "the edge of the land is the World's End");
        Check(Cliffs.Herds(hf).All(h => S(h.At) == 0f), "no goats in the storm");
        var dolphins = Dolphins(hf, Sea.Pods(hf));
        Check(dolphins.Count == 0, $"dolphins live off the coast, within a swim and out of the mist ({Sea.Pods(hf).Count} pods{(dolphins.Count > 0 ? ": " + string.Join("; ", dolphins) : "")})");
        float land = 0, lostLand = 0;
        for (float z = WorldLayout.MinZ + 8f; z < WorldLayout.HalfSize; z += 16f)
            for (float x = -WorldLayout.HalfSize + 8f; x < WorldLayout.HalfSize; x += 16f)
                if (float.IsNaN(hf.WaterAt(x, z))) { land++; if (WorldLayout.Lost(x, z)) lostLand++; }
        Check(lostLand < land * 0.2f, $"the storm leaves most of the land alone ({100f * lostLand / land:0.0}% of it is lost in it)");
        // (how near the world's edge the seed laid anything out)
        float nearest = float.MaxValue; string what = "";
        void Near(P2 q, float r, string name) { float e = WorldLayout.EdgeDist(q.X, q.Z) - r; if (e < nearest) { nearest = e; what = name; } }
        foreach (var t in WorldLayout.Towns) Near(t.Center, t.Radius, t.Name);
        foreach (var l in WorldLayout.Lots) Near(l.Center, 0f, l.Id);
        foreach (var r in WorldLayout.Roads) foreach (var q in r.Points) Near(q, 0f, r.Name);
        for (float d = 0; d < WorldLayout.Rail.Length; d += 8f) Near(WorldLayout.Rail.At(d), 0f, "the railway");
        foreach (var f in WorldLayout.Fields) Near(f.Center, 0f, f.Id);
        foreach (var st in WorldLayout.Sites) Near(st.Center, st.Radius, st.Id);
        Console.WriteLine($"  world's end: {100f * lostLand / land:0.0}% of the land lost in the storm; the nearest thing laid out is {what}, {nearest:0} m from the world's edge");
    }

    /// <summary>The mountains (WorldLayout.Mountains.cs, Cliffs.cs), the north's and the ranges on the valley's sides:
    /// nobody lives there and nothing is built there; every peak has a name and a flat summit; nobody walks in from the
    /// valley, and a climber gets to every summit on a good deal less than a full breath between two ledges.</summary>
    static void Mountains(Heightfield hf)
    {
        bool In(P2 p) => WorldLayout.InMountains(p);
        Check(WorldLayout.Lots.All(l => !In(l.Center)) && WorldLayout.Towns.All(t => !In(t.Center + new P2(0, -t.Radius))), "no town or house in the mountains");
        Check(WorldLayout.Roads.All(r => r.Points.All(p => !In(p))), "no road in the mountains");
        Check(WorldLayout.Rivers.All(r => r.Brook || r.Points.All(p => !In(p))), "no river in the mountains (but for the brooks they come from)");
        bool railOut = true;
        for (float s = 0; s < WorldLayout.Rail.Length; s += 8f) railOut &= !In(WorldLayout.Rail.At(s));
        Check(railOut, "no railway in the mountains");
        Check(WorldLayout.Fields.All(f => !In(f.Center)) && WorldLayout.Sites.All(st => !In(st.Center)), "no field or set piece in the mountains");
        for (float x = -WorldLayout.HalfSize; x <= WorldLayout.HalfSize; x += 16f)
            if (WorldLayout.MountainFront(x) > -906f) { Check(false, $"the mountains' front comes too far south at x = {x:0}"); break; }

        var peaks = WorldLayout.Peaks;
        Check(peaks.Count >= 3, $"the mountains have peaks ({peaks.Count})");
        Check(peaks.Select(p => p.Name).Distinct().Count() == peaks.Count, "every peak has its own name");
        var reach = Cliffs.Explore(hf, 70f);
        foreach (var pk in peaks)
        {
            Check(In(pk.At) && WorldLayout.Inside(pk.At.X, pk.At.Z, 60f), $"{pk.Name} stands in the mountains, off the world's edge");
            float lo = float.MaxValue, hi = float.MinValue;
            for (float a = 0; a < MathF.Tau; a += 0.4f)
                for (float d = 0; d <= WorldLayout.SummitRadius - 1f; d += 1f)
                {
                    float h = hf.Height(pk.At.X + MathF.Cos(a) * d, pk.At.Z + MathF.Sin(a) * d);
                    lo = Math.Min(lo, h); hi = Math.Max(hi, h);
                }
            Check(hi - lo < 0.4f && Math.Abs(hf.Height(pk.At.X, pk.At.Z) - pk.Height) < 0.3f, $"{pk.Name} has a flat summit at {pk.Height:0} m (spread {hi - lo:0.00})");
            Check(pk.Height > 120f, $"{pk.Name} is a mountain ({pk.Height:0} m)");
            // (the top of its own cone: a summit on the border of where it was looked for would be a place on the way up
            // something else, such as the rim round the world's edge)
            Check(MathF.Max(MathF.Abs(pk.At.X - pk.Cone.X), MathF.Abs(pk.At.Z - pk.Cone.Z)) < 88f, $"{pk.Name} is the top of its own cone");
            Check(WorldLayout.RegionAt(pk.At) == pk.Name, $"the summit of {pk.Name} is called that");
            Check(!reach.WalkedTo(pk.At.X, pk.At.Z), $"nobody walks up {pk.Name}");
            Check(reach.ClimbedTo(pk.At.X, pk.At.Z), $"{pk.Name} can be climbed");
        }
        Check(peaks.Zip(peaks.Skip(1)).All(t => t.First.Height >= t.Second.Height), "the peaks are sorted, the highest first");
        int all = 0, walked = 0, climbed = 0;
        for (int i = 0; i < reach.Walked.Length; i++)
        {
            float z = WorldLayout.MinZ + (i / reach.W + 0.5f) * WorldLayout.Cell, x = -WorldLayout.HalfSize + (i % reach.W + 0.5f) * WorldLayout.Cell;
            // (not counting what lies in the storm at the world's end: nobody gets there)
            if (WorldLayout.Lost(x, z) || WorldLayout.Into(x, z) <= 16f) continue;
            all++; if (reach.Walked[i]) walked++; if (reach.Breath[i] >= 0f) climbed++;
        }
        Check(walked < all * 0.005f, $"nobody walks into the mountains ({100f * walked / all:0.00}% walked to)");
        Check(climbed > all * 0.97f, $"the mountains can be climbed all over ({100f * climbed / all:0.0}%)");
        // the goats' ledges
        var herds = Cliffs.Herds(hf);
        Check(herds.Count >= 12, $"mountain goats live in the mountains ({herds.Count} herds, {herds.Sum(h => h.Count)} goats)");
        int badHerd = herds.Count(h => !In(h.At) || !WorldLayout.Inside(h.At.X, h.At.Z, 30f) || Cliffs.Angle(hf, h.At.X, h.At.Z, 2f) > 20f || !float.IsNaN(hf.WaterAt(h.At.X, h.At.Z)));
        foreach (var h in herds) if (!float.IsNaN(hf.WaterAt(h.At.X, h.At.Z)) || Cliffs.Angle(hf, h.At.X, h.At.Z, 2f) > 20f) Console.WriteLine($"  a herd at ({h.At.X:0}, {h.At.Z:0}) on a slope of {Cliffs.Angle(hf, h.At.X, h.At.Z, 2f):0}, {WorldLayout.RiverDist(h.At, out _, out _):0} m from a river");
        Check(badHerd == 0, $"every herd has a level ledge in the mountains ({badHerd} have not)");
        Check(herds.All(h => h.Count >= 2 && h.Count <= 5 && h.Radius > 4f), "a herd is a handful of goats");
        {
            // plots may go up there, on ground level enough, but not on the goats' ledges, at a cave or by a cairn
            const float Tl = WorldLayout.Tile;
            LotSite Square(P2 c) => Plots.Make((int)MathF.Floor((c.X - 7f) / Tl), (int)MathF.Floor((c.Z - 7f) / Tl), (int)MathF.Floor((c.X + 7f) / Tl), (int)MathF.Floor((c.Z + 7f) / Tl), 0);
            var onGoats = Plots.Problem(Square(herds[0].At), hf, out _);
            Check(onGoats != null && onGoats.Contains("goats"), $"no plot on the goats' ledge (got '{onGoats}')");
            var top = Plots.Problem(Square(WorldLayout.Peaks[0].At), hf, out _);
            Check(top != null, "no plot on the summit's cairn");
            var caves = Hearthwick.Caves.CaveLayout.Get(hf).Caves;
            if (caves.Count > 0)
            {
                var atCave = Plots.Problem(Square(caves[0].Outside), hf, out _);
                Check(atCave != null, $"no plot at a cave's mouth (got '{atCave}')");
            }
            int fits = 0, tried = 0;
            for (float z = WorldLayout.MinZ + 120f; z < -940f; z += 23f)
                for (float x = -WorldLayout.HalfSize + 120f; x < WorldLayout.HalfSize - 120f; x += 23f)
                {
                    if (!WorldLayout.InMountains(new P2(x, z))) continue;
                    tried++;
                    if (Plots.Problem(Square(new P2(x, z)), hf, out _) == null) fits++;
                }
            Check(fits > 0, $"somewhere in the mountains a plot fits ({fits} of {tried} places)");
            Console.WriteLine($"  mountain plots: {fits} of {tried} places fit a 10 x 10 plot");
        }
        Check(herds.Any(h => h.At.Z > WorldLayout.MountainFront(h.At.X) - 140f), "some goats can be seen from the valley");
        // the ranges on the valley's west and east side: a wall from the valley floor like the north's, clear of
        // everything laid out, nothing built on them, and climbed like the rest
        int rows = 0, ranged = 0, walls = 0, lowWalls = 0, sideCells = 0, sideClimbed = 0;
        P2 inside = default;
        bool foundInside = false;
        for (float z = -760f; z < WorldLayout.CoastBase - 160f; z += 8f)
            for (int k = 0; k < 2; k++)
            {
                rows++;
                float foot = WorldLayout.SideFront(z, k == 1), sx = k == 0 ? -1f : 1f;
                // (where the wall stands in the storm nobody sees or reaches it: a gap in the range)
                if (foot > WorldLayout.HalfSize - 40f || WorldLayout.Storm(sx * (foot + 14f), z) > 0.6f) continue;
                ranged++;
                walls++;
                if (hf.Height(sx * (foot + 14f), z) - hf.Height(sx * (foot - 1f), z) < 8f) lowWalls++;
                var q = new P2(sx * (foot + 34f), z);
                // (a place for a plot there: clear of the storm all round, away from the sea and from the northern front)
                bool calm = true;
                for (int c = 0; c < 4; c++) calm &= WorldLayout.Storm(q.X + (c % 2 == 0 ? -12f : 12f), q.Z + (c < 2 ? -12f : 12f)) <= 0f;
                if (!foundInside && calm && WorldLayout.CoastDist(q.X, q.Z) > 120f && WorldLayout.MountainFront(q.X) - q.Z < -60f) { inside = q; foundInside = true; }
            }
        for (int i = 0; i < reach.Walked.Length; i++)
        {
            float z = WorldLayout.MinZ + (i / reach.W + 0.5f) * WorldLayout.Cell, x = -WorldLayout.HalfSize + (i % reach.W + 0.5f) * WorldLayout.Cell;
            if (WorldLayout.SideInto(x, z) <= 16f || WorldLayout.MountainFront(x) - z > 0f || WorldLayout.Lost(x, z)) continue;
            sideCells++; if (reach.Breath[i] >= 0f) sideClimbed++;
        }
        Check(lowWalls <= walls * 0.01f, $"the ranges on the valley's sides begin with a wall of rock ({lowWalls} of {walls} places without)");
        if (sideCells > 2000) Check(sideClimbed > sideCells * 0.93f, $"the ranges on the valley's sides can be climbed all over ({100f * sideClimbed / sideCells:0.0}%)");
        bool sidesKeepOff = true;
        void Off(P2 p, float r) { if (WorldLayout.SideInto(p.X, p.Z) > -(r + 50f)) sidesKeepOff = false; }
        foreach (var t in WorldLayout.Towns) Off(t.Center, t.Radius);
        foreach (var l in WorldLayout.Lots) Off(l.Center, 8f);
        foreach (var r in WorldLayout.Roads) foreach (var p in r.Points) Off(p, 0f);
        foreach (var r in WorldLayout.Rivers) if (!r.Brook) foreach (var p in r.Points) Off(p, 0f);
        for (float s = 0; s < WorldLayout.Rail.Length; s += 8f) Off(WorldLayout.Rail.At(s), 0f);
        foreach (var f in WorldLayout.Fields) Off(f.Center, 6f);
        foreach (var st in WorldLayout.Sites) Off(st.Center, st.Radius);
        Check(sidesKeepOff, "the ranges on the valley's sides keep 50 m from everything laid out");
        if (foundInside)
        {
            Check(WorldLayout.RegionAt(inside) == WorldLayout.MountainsName, $"the range on the valley's side is called {WorldLayout.MountainsName} (at {inside.X:0}, {inside.Z:0}: '{WorldLayout.RegionAt(inside)}')");
        }
        int sideHerds = herds.Count(h => WorldLayout.MountainFront(h.At.X) - h.At.Z <= 0f);
        Check(ranged > rows * 0.35f, $"the ranges on the valley's sides stand clear of the storm along a good part of it ({100f * ranged / rows:0}%)");
        if (ranged > rows * 0.5f) Check(sideHerds > 0, $"goats live in the ranges on the valley's sides too ({sideHerds} herds)");
        Console.WriteLine($"  mountains: {WorldLayout.MountainsName}, {peaks.Count} peaks ({string.Join(", ", peaks.Select(p => $"{p.Name} {p.Height:0} m"))}); " +
            $"{100f * climbed / all:0.0}% climbed to on 70 of {Cliffs.Stamina:0} stamina; {herds.Count} herds of goats");
        Console.WriteLine($"  side ranges: their wall clear of the storm along {100f * ranged / rows:0}% of the valley's sides; {(sideCells > 0 ? 100f * sideClimbed / sideCells : 0f):0.0}% climbed to; {sideHerds} herds of goats");
    }

    /// <summary>The fish (Fishing/Model): species that make sense, and the fish the world puts in its waters: every water
    /// has some, each lives where it is found, swims a loop that stays in the water, and is the same whoever asks.</summary>
    static void Fishing(Heightfield hf)
    {
        var all = FishKinds.All.All;
        Check(all.Count >= 12 && all.Select(s => s.Id).Distinct().Count() == all.Count, $"the fish have their own ids ({all.Count} species)");
        foreach (var s in all)
        {
            bool colours = new[] { s.Back, s.Side, s.Belly, s.Fins, s.Mark }.All(c => c != null && c.Length == 7 && c[0] == '#' && c.Skip(1).All(Uri.IsHexDigit));
            Check(s.MinCm > 0 && s.MaxCm > s.MinCm && s.Weight > 0 && s.Waters != Waters.None && s.Times != Times.None && colours && s.Note.Length > 0
                && s.Deep is > 0.1f and < 0.5f && s.Wide is > 0.05f and < 0.25f, $"{s.Id} is a sound fish");
            Check(FishKinds.Size(s, 0f) == s.MinCm && FishKinds.Size(s, 1f) == s.MaxCm && s.Whopper(s.MaxCm) && !s.Whopper(s.MinCm), $"{s.Id} grows from {s.MinCm} to {s.MaxCm} cm");
            Check(s.Where.StartsWith("in "), $"{s.Id} is found somewhere ({s.Where})");
        }
        // every water has fish at every time of day, in the valley and (ponds and rivers) in the north
        foreach (var w in new[] { Waters.Pond, Waters.Lake, Waters.River, Waters.Sea })
            foreach (var t in new[] { Times.Dawn, Times.Day, Times.Dusk, Times.Night })
            {
                Check(FishKinds.Pick(w, false, t, 0.5f) != null, $"something swims in the valley's {w} at {t}");
                if (w is Waters.Pond or Waters.River) Check(FishKinds.Pick(w, true, t, 0.5f) != null, $"something swims in the north's {w} at {t}");
                for (int i = 0; i < 20; i++)
                {
                    var s = FishKinds.Pick(w, false, t, i / 20f);
                    if (s != null && !FishKinds.Lives(s, w, false, t)) { Check(false, $"{s.Id} was picked for {w} at {t}, where it does not live"); break; }
                }
            }
        Check(FishKinds.TimeOf(6f) == Times.Dawn && FishKinds.TimeOf(12f) == Times.Day && FishKinds.TimeOf(19f) == Times.Dusk && FishKinds.TimeOf(23f) == Times.Night && FishKinds.TimeOf(2f) == Times.Night,
            "the hours fall into dawn, day, dusk and night");
        var key = new FishKey(-37, 12, 1);
        Check(FishKey.FromCode(key.Code) == key && FishKey.FromCode(0) == null, "a fish's key survives the trip over the network");

        // the fish of the whole world, by day and by night
        int half = (int)MathF.Ceiling(WorldLayout.HalfSize / FishSchool.Cell);
        foreach (float hour in new[] { 10f, 23f })
        {
            var byWater = new Dictionary<Waters, int>();
            var seen = new HashSet<string>();
            int n = 0, shallowHomes = 0, strangers = 0, dry = 0, samples = 0, changed = 0;
            for (int cz = -half; cz < half; cz++)
                for (int cx = -half; cx < half; cx++)
                    for (int slot = 0; slot < FishSchool.Slots; slot++)
                    {
                        var k = new FishKey(cx, cz, slot);
                        var f = FishSchool.Make(hf, seed, k, 3, hour);
                        if (f == null) continue;
                        n++;
                        byWater[f.Water] = byWater.GetValueOrDefault(f.Water) + 1;
                        seen.Add(f.Species.Id);
                        if (FishSchool.Depth(hf, f.HomeX, f.HomeZ) < FishSchool.HomeDepth) shallowHomes++;
                        if (!FishKinds.Lives(f.Species, f.Water, f.Snowy, FishKinds.TimeOf(hour)) || f.Cm < f.Species.MinCm || f.Cm > f.Species.MaxCm) strangers++;
                        if (n % 7 == 0)
                        {
                            for (int i = 0; i < 24; i++)
                            {
                                var (x, z, _) = f.At(1000.0 + i * 9.7);
                                samples++;
                                if (FishSchool.Depth(hf, x, z) <= 0.05f) dry++;
                            }
                            var again = FishSchool.Make(hf, seed, k, 3, hour);
                            if (again == null || again.Species != f.Species || again.Cm != f.Cm || again.HomeX != f.HomeX || again.W1 != f.W1) changed++;
                        }
                    }
            Console.WriteLine($"  fish at {hour:0}h: {n} ({string.Join(", ", byWater.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} {kv.Value}"))}), {seen.Count} species; {dry} of {samples} loop samples out of the water");
            Check(n > 200 && byWater.GetValueOrDefault(Waters.Lake) > 20 && byWater.GetValueOrDefault(Waters.River) > 20 && byWater.GetValueOrDefault(Waters.Sea) > 50 && byWater.GetValueOrDefault(Waters.Pond) > 0,
                $"there are fish in the lake, the rivers, the sea and the ponds at {hour:0}h ({n})");
            Check(shallowHomes == 0, $"every fish's home is in deep enough water at {hour:0}h");
            Check(strangers == 0, $"every fish lives where and when it is found, at a size of its kind, at {hour:0}h");
            Check(dry <= samples / 50, $"the fish stay in the water on their rounds at {hour:0}h ({dry} of {samples} samples dry)");
            Check(changed == 0, $"a fish is the same whoever asks at {hour:0}h");
            Check(seen.Count >= (hour < 21f ? 8 : 5), $"a good few kinds are about at {hour:0}h ({seen.Count})");
        }
        // the places one would fish: the duck pond, the lake by its dock, every river, the sea
        int Near(P2 c, float r) => FishSchool.Near(c.X, c.Z, r).Select(k => FishSchool.Make(hf, seed, k, 1, 10f)).Count(f => f != null && new P2(f.HomeX - c.X, f.HomeZ - c.Z).Length < r);
        var duckPond = WorldLayout.FindSite("duck_pond").Center;
        Check(Near(duckPond, WorldLayout.DuckPondRadius) == FishSchool.Slots, "the duck pond always has its fish");
        Check(FishSchool.KindAt(hf, duckPond.X, duckPond.Z) == Waters.Pond && FishSchool.Depth(hf, duckPond.X, duckPond.Z) >= FishSchool.HomeDepth
            && MathF.Abs(FishSchool.Surface(hf, duckPond.X, duckPond.Z) - hf.Height(duckPond.X, duckPond.Z) - WorldLayout.DuckPondLift) < 1e-4f
            && FishSchool.Depth(hf, duckPond.X + WorldLayout.DuckPondRadius + 0.5f, duckPond.Z) == 0f, "the duck pond is water one can fish in, and its bank is not");
        Check(Near(WorldLayout.FindSite("dock").Center, 30f) > 2, "there are fish off the lake's dock");
        foreach (var r in WorldLayout.Rivers)
        {
            int rf = 0;
            for (float along = 20f; along < r.Length; along += 20f) { var p = WorldLayout.PolyAt(r.Points, along); rf += Near(p, 10f); }
            Check(rf > 0, $"{r.Name} has fish in it ({rf})");
        }
        var night = FishSchool.Near(WorldLayout.LakeCenter.X, WorldLayout.LakeCenter.Z, 60f).Select(k => FishSchool.Make(hf, seed, k, 1, 23f)).Where(f => f != null).Select(f => f.Species.Id).ToHashSet();
        Check(night.Contains("catfish") && !night.Contains("perch"), $"the lake's fish change at night ({string.Join(", ", night)})");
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
        int n = hf.NX;
        for (int iz = 0; iz < hf.NZ; iz++)
            for (int ix = 0; ix < n; ix++)
            {
                int i = iz * n + ix;
                if (hf.H[i] == before[i]) continue;
                var p = new P2(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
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

    /// <summary>The bag (Bag/Model): what goes in stays in, no more than fits, and it survives a save.</summary>
    static void BagTest()
    {
        var b = new Bag();
        string id = BagItems.SeaCrystal;
        Check(b.Put("no_such_thing") == 0 && b.Entries.Count == 0, "what does not exist does not go in the bag");
        Check(b.Put(id, 1, 3, "The Sea") == 1 && b.Has(id) && b.Count(id) == 1 && !b.Get(id).Seen, "the crystal goes in the bag");
        Check(b.Put(id) == 0 && b.Count(id) == 1, "there is only one Crystal of the Sea in a bag");
        int rev = b.Revision;
        b.MarkSeen(id); b.MarkSeen(id);
        Check(b.Get(id).Seen && b.Revision == rev + 1, "a thing is looked at once");
        var json = b.ToJson();
        ((System.Text.Json.Nodes.JsonArray)json["items"]).Add(new System.Text.Json.Nodes.JsonObject { ["id"] = "from_the_future", ["count"] = 2 });
        var c = Bag.FromJson(System.Text.Json.Nodes.JsonNode.Parse(json.ToJsonString()));
        Check(c.Count(id) == 1 && c.Get(id).Day == 3 && c.Get(id).Place == "The Sea" && c.Get(id).Seen, "the bag survives a save");
        Check(c.Count("from_the_future") == 2 && c.Known.Count() == 1 && c.ToJson()["items"].AsArray().Count == 2, "what this version does not know stays in the file, unseen");
        Check(Bag.FromJson(null).Entries.Count == 0 && Bag.FromJson(new System.Text.Json.Nodes.JsonObject()).Entries.Count == 0, "no file is an empty bag");
        Check(c.Take(id, 5) == 1 && !c.Has(id) && c.Take(id) == 0, "what is taken out is gone");
        Check(BagItems.All.All.All(i => i.Max > 0 && !string.IsNullOrEmpty(i.Name) && !string.IsNullOrEmpty(i.About)), "every thing has a name and something to say about it");
    }

    /// <summary>Trading (Trade/Model/Market.cs): what is paid, the day's double prices, the purse and its save, and what was
    /// taken of a day's finds.</summary>
    static void MarketChecks()
    {
        var grocer = Market.Traders.Get(Market.Grocer); var jeweller = Market.Traders.Get(Market.Jeweller);
        BagItem apple = BagItems.All.Get(BagItems.Apple), pearl = BagItems.All.Get(BagItems.Pearl), crystal = BagItems.All.Get(BagItems.SeaCrystal);
        Check(Market.Price(grocer, apple, 0) == 8 && Market.Price(grocer, apple, 11) == 8 && Market.Price(grocer, apple, 12) == 2, "a bagful of apples fetches double up north, more of them half");
        Check(Market.Price(jeweller, apple, 0) == 2 && Market.Price(grocer, pearl, 50) == 40 && Market.Price(jeweller, pearl, 0) == 80, "half where it comes from, the plain price elsewhere");
        Check(Market.Price(grocer, crystal, 0) == 0 && Market.Price(jeweller, crystal, 0) == 0, "nobody buys the Crystal of the Sea");
        foreach (var t in Market.Traders.All)
        {
            Check(t.Wants.Length > 0 && t.Wants.Distinct().Count() == t.Wants.Length && t.Wants.All(w => Market.Buys(t, BagItems.All.Get(w))), $"{t.Name} buys what they want");
            // (an apothecary never has enough lavender, though it grows round the corner)
            Check(t.Wants.All(w => BagItems.All.Get(w).From != t.Lives || t.Id == Market.Apothecary && w == BagItems.Lavender), $"{t.Name} wants things from elsewhere");
            foreach (var i in BagItems.All.All)
                for (int n = 1; n < 30; n += 7) Check(Market.Total(t, i, 0, n) >= Market.Total(t, i, 0, n - 1), $"more {i.Id} is never worth less");
        }
        // (what a shop sells too, an empty bottle, is never worth buying to sell: below)
        foreach (var i in BagItems.All.All.Where(i => i.Price > 0 && i.Cost == 0))
        {
            // (a fish nobody asks for is still worth its plain price)
            Check(i.Fish != null || Market.Traders.All.Any(t => t.Want(i.Id)), $"somebody wants {i.Id}");
            int full = i.Price * i.Max * 2;
            Check(i.Fish != null ? full <= 170 : full is >= 90 and <= 500, $"a bagful of {i.Id} is worth the walk and no more ({full})");
        }
        Check(BagItems.All.All.Count(i => i.Fish != null) == FishKinds.All.Count && FishKinds.All.All.All(f => BagItems.All.Get(BagItems.FishId(f.Id)) is { Price: > 0 } i && i.Fish == f), "every fish can be kept and sold");
        var nerissa = Market.Traders.Get(Market.Nerissa); var cod = BagItems.All.Get(BagItems.FishId("cod"));
        Check(Market.Price(nerissa, cod, 0) == 0 && Market.Price(nerissa, apple, 0) == 8 && Market.Price(Market.Traders.Get(Market.Innkeeper), cod, 0) == cod.Price * 2, "Nerissa buys no fish, the innkeeper does");
        var f1 = new Bag(); f1.Put(cod.Id, 2); f1.Put(BagItems.Honey);
        Check(Market.Goods(f1, nerissa).Select(e => e.Id).SequenceEqual(new[] { BagItems.Honey }) && Market.Sell(f1, "x", nerissa, cod.Id, 1) == (0, 0) && f1.Count(cod.Id) == 2, "and no fish leaves the bag for her");
        var b = new Bag();
        Check(b.Put(BagItems.Apple, 20) == 12 && b.Room(BagItems.Apple) == 0 && b.Put(BagItems.SeaCrystal) == 1, "twelve apples fit in a bag");
        string day = Market.DayKey(1207, 3), next = Market.DayKey(1207, 4);
        // a bigger bag holds more, and a trader takes no more at the good price for it
        var sizes = BagSizes.All;
        Check(sizes[0].Cost == 0 && sizes.Zip(sizes.Skip(1)).All(p => p.Second.Cost > p.First.Cost * 2 && p.Second.Halves > p.First.Halves) && sizes.Select(s => s.Id).Distinct().Count() == sizes.Count && sizes.All(s => BagSizes.Get(s.Id) == s && !BagItems.All.Has(s.Id)), "every bag is bigger than the last and more than twice as dear");
        foreach (var i in BagItems.All.All)
            Check(sizes[0].Holds(i) == i.Max && sizes.Zip(sizes.Skip(1)).All(p => i.Bound ? p.Second.Holds(i) == i.Max : p.Second.Holds(i) >= p.First.Holds(i)) && (i.Bound || BagSizes.Biggest.Holds(i) == i.Max * 4), $"how many of {i.Id} go into the bags");
        var big = new Bag(); big.Put(BagItems.Apple, 20); big.Put(BagItems.SeaCrystal);
        Check(big.Size == BagSizes.First && big.Size.Next.Cost == 600 && BagSizes.Biggest.Next == null, "one starts with the first bag");
        big.Change(big.Size.Next);
        Check(big.Count(BagItems.Apple) == 12 && big.Room(BagItems.Apple) == 6 && big.Put(BagItems.Apple, 20) == 6 && big.Put(BagItems.SeaCrystal) == 0 && big.Put(BagItems.EmberOpal, 9) == 2, "what one has goes over into the new bag, and more goes in");
        Check(Bag.FromJson(System.Text.Json.Nodes.JsonNode.Parse(big.ToJson().ToJsonString())) is { } bigBack && bigBack.Size == big.Size && bigBack.Count(BagItems.Apple) == 18, "a bigger bag and what is in it survive a save");
        Check(Bag.FromJson(System.Text.Json.Nodes.JsonNode.Parse("{\"bag\":\"bag_of_holding\",\"items\":[{\"id\":\"apple\",\"count\":99}]}")) is { } odd && odd.Size == BagSizes.First && odd.Count(BagItems.Apple) == 12, "a bag nobody knows is the first one");
        Check(Market.Total(grocer, apple, 0, 18) == 12 * 8 + 6 * 2 && Market.WantsMore(grocer, apple, 0) == 12, "a bigger bag sells no more at the good price in a day");
        var gives = new TradeOffer(); gives.Set(BagItems.Apple, 5);
        big.Take(BagItems.Apple, 5);
        Check(TradeOffer.NoRoom(big, new TradeOffer(), gives) == null, "and what another player gives fits as well");
        big.Clear();
        Check(big.Size == BagSizes.First, "a new game begins with the first bag");
        Check(Market.Sell(b, day, grocer, BagItems.SeaCrystal, 1) == (0, 0) && b.Has(BagItems.SeaCrystal), "the crystal stays in the bag");
        Check(Market.Sell(b, day, grocer, BagItems.Apple, 5) == (5, 40) && b.Coins == 40 && b.Count(BagItems.Apple) == 7 && b.Sold(day, grocer.Id, BagItems.Apple) == 5, "five apples sold");
        b.Put(BagItems.Apple, 5);
        Check(Market.Sell(b, day, grocer, BagItems.Apple, 99) == (12, 7 * 8 + 5 * 2) && !b.Has(BagItems.Apple), "the price drops once the day's want is met");
        var c = Bag.FromJson(System.Text.Json.Nodes.JsonNode.Parse(b.ToJson().ToJsonString()));
        Check(c.Coins == b.Coins && c.Sold(day, grocer.Id, BagItems.Apple) == 17 && c.Sold(next, grocer.Id, BagItems.Apple) == 0, "the purse and the day's sales survive a save");
        c.Put(BagItems.Apple, 1);
        Check(Market.Sell(c, next, grocer, BagItems.Apple, 1) == (1, 8) && c.Sold(next, grocer.Id, BagItems.Apple) == 1 && c.Sold(day, grocer.Id, BagItems.Apple) == 0, "a new day, a new want");
        Check(c.Earn(-9999) < 0 && c.Coins == 0, "a purse holds no debts");
        c.Earn(5); c.Clear();
        Check(c.Coins == 0 && Bag.FromJson(System.Text.Json.Nodes.JsonNode.Parse("{\"v\":1,\"items\":[]}")).Coins == 0, "a new game's purse, and that of a bag from before there were coins, is empty");
        // what is wanted today
        foreach (int seed in new[] { 1207, 3, -5 })
        {
            var all = Market.Traders.All;
            var run = Enumerable.Range(-20, 400).Select(d => Market.Wanted(seed, d, all)).ToList();
            var kinds = run.Distinct().ToList();
            Check(run.All(n => !n.Trader.Home && n.Trader.Want(n.Item.Id) && n.Item.Fish == null && n.Item.Id is not (BagItems.BlackPearl or BagItems.StarWater)), "a notice asks for what its trader wants and anybody can find");
            Check(kinds.Count == all.Where(t => !t.Home).Sum(t => t.Wants.Count(w => BagItems.All.Get(w) is { Fish: null, Mined: false } && w is not (BagItems.BlackPearl or BagItems.StarWater))), "everything comes round on the notices");
            Check(!run.Zip(run.Skip(1)).Any(p => p.First == p.Second), "never the same notice two days running");
            Check(run.GroupBy(n => n).All(g => g.Count() >= run.Count / kinds.Count - 1 && g.Count() <= run.Count / kinds.Count + 2), "and all as often");
            Check(run.SequenceEqual(Enumerable.Range(-20, 400).Select(d => Market.Wanted(seed, d, all))), "the same notice in every game");
        }
        Check(!Enumerable.Range(0, 60).Select(d => Market.Wanted(1207, d, Market.Traders.All)).SequenceEqual(Enumerable.Range(0, 60).Select(d => Market.Wanted(3, d, Market.Traders.All))), "another world, other notices");
        Check(Market.Wanted(1, 1, Array.Empty<Trader>()) == null && Market.Wanted(1, 5, new[] { jeweller }).Trader == jeweller, "only who is there puts up a notice");
        var notice = new Notice(grocer, apple);
        var w1 = new Bag(); w1.Put(BagItems.Apple, 12);
        Check(Market.Total(grocer, apple, 0, 13, notice) == 12 * 12 + 2 && Market.Price(jeweller, apple, 0, notice) == 2 && Market.Price(grocer, pearl, 0, notice) == 40, "a bagful at triple, then half; nothing else changes");
        Check(Market.Sell(w1, day, grocer, BagItems.Apple, 12, notice) == (12, 144) && w1.Coins == 144, "and that is what one gets");
        w1.ReadNews(day);
        var w2 = Bag.FromJson(System.Text.Json.Nodes.JsonNode.Parse(w1.ToJson().ToJsonString()));
        Check(w2.NewsOf == day && new Bag().NewsOf == null, "the notice one has read survives a save");
        w2.Clear();
        Check(w2.NewsOf == null, "and a new game has read none");
        foreach (var i in JournalBook.Finds) Check(!string.IsNullOrEmpty(i.Where), $"the journal says where to look for {i.Id}");
        // the trade in the journal
        var j = new JournalBook();
        Check(j.Paid(Market.Grocer, "Pomona", 1, 9f, "Crowcross", 0).New && j.Find(JournalBook.Trader, Market.Grocer).Count == 0 && !Deeds.Due(j).Contains("first_sale"), "a trader met has not paid yet");
        j.Paid(Market.Grocer, "Pomona", 2, 9f, "Crowcross", 144);
        Check(!j.Paid(Market.Grocer, "Pomona", 3, 9f, "Crowcross", 6).New && j.Find(JournalBook.Trader, Market.Grocer).Count == 150 && Deeds.Due(j).Contains("first_sale") && !Deeds.Due(j).Contains("every_trader"), "what a trader paid adds up");
        Check(JournalBook.FromJson(System.Text.Json.Nodes.JsonNode.Parse(j.ToJson().ToJsonString())).Find(JournalBook.Trader, Market.Grocer).Count == 150, "and is kept");
        foreach (var t in Market.Traders.All) j.Paid(t.Id, t.Name, 3, 9f, "", 1);
        foreach (var i in JournalBook.Finds.Skip(1)) j.Note(JournalBook.Goods, i.Id, i.Name, 3, 9f, "");
        Check(Deeds.Due(j).Contains("every_trader") && Deeds.Due(j).Contains("black_pearl") && !Deeds.Due(j).Contains("every_find"), "sold to everybody");
        j.Note(JournalBook.Goods, JournalBook.Finds[0].Id, "", 3, 9f, "");
        Check(Deeds.Due(j).Contains("every_find"), "found everything");

        Check(Market.Day(4, 5.9f) == 3 && Market.Day(4, 6f) == 4 && Market.Day(4, 23f) == 4, "a trade day begins at six");
        Check(Harvest.For(12, 1) == 12 && Harvest.For(12, 2) == 18 && Harvest.For(12, 3) == 24 && Harvest.For(12, 99) == Harvest.For(12, Harvest.MaxPlayers), "half as much again for every player more");
        var h = new HarvestDay();
        h.Begin(7, 2); h.Taken.Add(31); h.Taken.Add(4);
        var h2 = HarvestDay.Unpack(h.Pack());
        Check(h2.Day == 7 && h2.Players == 2 && h2.Taken.SetEquals(h.Taken) && HarvestDay.Unpack("") == null && HarvestDay.Unpack("7 1 ").Taken.Count == 0, "what was taken goes over the net");
        Check(!h2.There(new Find { Id = 4, Players = 1 }) && h2.There(new Find { Id = 5, Players = 2 }) && !h2.There(new Find { Id = 6, Players = 3 }), "what is there: not taken, and for this many players");
    }

    /// <summary>What is wrong with a world's trade: a trader without a place, too little to find, finds where nobody gets
    /// to, or another list the second time.</summary>
    static List<string> TradeProblems(Heightfield hf, out string report)
    {
        var o = new List<string>();
        var spots = TraderSpots.Find(hf);
        foreach (var t in Market.Traders.All) if (!t.Home && !spots.Any(s => s.Trader == t)) o.Add($"no place for {t.Id}");
        foreach (var s in spots)
        {
            float snow = WorldLayout.Snow(s.At.X, s.At.Z);
            if (s.Trader.Lives == Area.Snow ? snow < 0.5f : snow > 0f) o.Add($"{s.Trader.Id} stands in {(snow > 0 ? "the snow" : "the green")}");
            if (s.Town?.Port == true != (s.Trader.Id == Market.Merchant)) o.Add($"{s.Trader.Id} stands {(s.Town?.Port == true ? "by" : "away from")} the harbour");
            if (spots.Any(q => q != s && (q.At - s.At).Length < 5f)) o.Add($"{s.Trader.Id} stands against another wagon");
            if (WorldLayout.RoadEdgeDist(s.At) < 0.5f || WorldLayout.NearLot(s.At, 1f) || WorldLayout.Storm(s.At.X, s.At.Z) > 0f) o.Add($"{s.Trader.Id} stands in the way");
            foreach (var q in new[] { s.ToWorld(TraderSpot.Customer), s.ToWorld(TraderSpot.Keeper) })
                if (MathF.Abs(hf.Height(q.X, q.Z) - s.Ground) > 0.7f || !float.IsNaN(hf.WaterAt(q.X, q.Z))) o.Add($"no level ground before {s.Trader.Id}");
        }
        var days = Enumerable.Range(1, 6).Select(d => Harvest.Make(hf, d)).ToList();
        var again = Harvest.Make(hf, 1);
        if (again.Count != days[0].Count || again.Where((f, i) => f.At != days[0][i].At || f.Item != days[0][i].Item).Any()) o.Add("another list the second time");
        if (days[0].Zip(days[1]).Count(p => (p.First.At - p.Second.At).Length < 0.5f) > days[0].Count / 10) o.Add("the second day's finds lie where the first day's did");
        foreach (var (day, i) in days.Select((d, i) => (d, i)))
        {
            for (int n = 1; n <= Harvest.MaxPlayers; n++)
                foreach (var it in BagItems.All.All.Where(x => x.Price > 0 && x.Fish == null && !x.Mined && x.Water == 0 && x.Cost == 0))
                {
                    int there = day.Count(f => f.Item == it.Id && f.Players <= n);
                    // (for every player something, for one a bagful)
                    if (n == 1 && there < it.Max) o.Add($"day {i + 1}: only {there} of {it.Id}");
                    if (n == 4 && there < Harvest.For(it.Max, n)) o.Add($"day {i + 1}: only {there} of {it.Id} for {n}");
                }
            foreach (var f in day)
            {
                float depth = Moorings.Depth(hf, f.At.X, f.At.Z);
                if (f.Kind == FindKind.Crystal)
                {
                    if (CaveLayout.Get(hf).At(f.At.X, f.Floor + 1f, f.At.Z) is not { } cave || MathF.Abs(cave.FloorAt(f.At.X, f.At.Z, f.Floor) - f.Floor) > 0.05f || cave.PitAt(f.At.X, f.At.Z) != null) o.Add($"day {i + 1}: a crystal in the rock");
                    continue;
                }
                if (f.Kind == FindKind.Oyster ? depth < 2.8f || depth > 10.5f : f.Kind == FindKind.Clam ? depth < 22f : depth > 0f) o.Add($"day {i + 1}: a {f.Item} {depth:0.0} m under water");
                if (WorldLayout.Storm(f.At.X, f.At.Z) > 0f) o.Add($"day {i + 1}: a {f.Item} in the mist");
                if (Hearthwick.Sledding.Model.SledRun.Blocks(f.At, -1f)) o.Add($"day {i + 1}: a {f.Item} on the sled run");
                if (f.Kind is not (FindKind.Oyster or FindKind.Clam) && hf.Steepness(f.At.X, f.At.Z) > 32f) o.Add($"day {i + 1}: a {f.Item} on a slope ({f.Group} at {f.At.X:0.0}, {f.At.Z:0.0}: {hf.Steepness(f.At.X, f.At.Z):0} degrees)");
            }
        }
        // (a swim out to every bed from some beach)
        var beds = Harvest.AllBeds(hf);
        float swim = beds.Count == 0 ? 0f : beds.Max(b => Beach.Near(hf, b, 260f).Cast<P2?>().FirstOrDefault() is P2 s ? (s - b).Length : 999f);
        if (swim > 160f) o.Add($"a bed of oysters is a {swim:0} m swim");
        int Of(string id) => days[0].Count(f => f.Item == id && f.Players == 1);
        report = string.Join(", ", spots.Select(s => $"{s.Trader.Id} {(s.Town != null ? "in " + s.Town.Name : "by the cable car")} ({s.At.X:0}, {s.At.Z:0}) room {s.Room:0.0}")) +
            $"; {Of(BagItems.Apple)} apples, {Of(BagItems.Cabbage)} cabbages and {Of(BagItems.Pumpkin)} pumpkins in {WorldLayout.Fields.Count(Harvest.Bears)} fields, " +
            $"{Of(BagItems.Nacre)} mother-of-pearl and {Of(BagItems.Pearl)} pearls ({beds.Count} beds, the farthest {swim:0} m out)";
        // the ones out in the country: how many there are, of how many places, and how far they are from whoever wants them
        var places = Harvest.Places(hf);
        int Bushes(string id) => places.Bushes.Count(b => b.Item == id);
        foreach (var (id, n) in new[] { (BagItems.Beans, 0), (BagItems.Lavender, 0), (BagItems.Honey, 0), (BagItems.Blackberry, Bushes(BagItems.Blackberry)), (BagItems.Mushroom, places.Woods.Count), (BagItems.Cockle, places.Sand.Count),
            (BagItems.BlackPearl, places.Deep.Count), (BagItems.Winterberry, Bushes(BagItems.Winterberry)), (BagItems.GlowCrystal, CaveLayout.Get(hf).Caves.Sum(c => c.Rooms.Count)), (BagItems.Edelweiss, places.Summits.Count + places.Ledges.Count) })
            report += $"; {Of(id)} {id}" + (n > 0 ? $" ({n} places)" : "");
        foreach (var s in spots)
            foreach (var w in s.Trader.Wants.Where(w => BagItems.All.Get(w) is { Fish: null, Mined: false }))
            {
                var lie = days[0].Where(f => f.Item == w && f.Players == 1).Select(f => (f.At - s.At).Length).ToList();
                if (lie.Count > 0 && lie.Max() < 150f) o.Add($"{w} grows at {s.Trader.Id}'s feet ({lie.Max():0} m)");
                report += $"; {s.Trader.Id}-{w} {(lie.Count > 0 ? lie.Average() : 0):0} m";
            }
        return o.Distinct().Take(8).ToList();
    }

    /// <summary>The journal's book (Journal/Model): things are written down once and kept up to date, it survives a save,
    /// and the deeds it shows itself come due once.</summary>
    static void Journal()
    {
        var b = new JournalBook();
        var first = b.Note(JournalBook.Fish, "perch", "Perch", 2, 10.5f, "Mirror Lake", 21f);
        Check(first.New && !first.Record && first.Entry.Count == 1 && first.Entry.Best == 21f && !first.Entry.Seen, "a first perch is new in the journal");
        var small = b.Note(JournalBook.Fish, "perch", "Perch", 3, 9f, "Willow River", 17f);
        Check(!small.New && !small.Record && small.Entry.Count == 2 && small.Entry.Best == 21f && small.Entry.Day == 2 && small.Entry.Place == "Mirror Lake", "a smaller perch is one more, the first stays the first");
        var big = b.Note(JournalBook.Fish, "perch", "Perch", 4, 9f, "Willow River", 27f);
        Check(!big.New && big.Record && big.Entry.Count == 3 && big.Entry.Best == 27f, "a bigger perch is the biggest yet");
        Check(b.Count(JournalBook.Fish) == 1 && b.Entries.Count == 1, "one kind of fish is one entry");
        Check(Deeds.Due(b).SequenceEqual(new[] { "first_catch" }), $"a first fish is a deed ({string.Join(", ", Deeds.Due(b))})");
        b.Note(JournalBook.Deed, "first_catch", "First catch", 2, 10.5f, "Mirror Lake");
        Check(Deeds.Due(b).Count == 0, "a deed comes due once");
        b.Note(JournalBook.Fish, "perch", "Perch", 5, 9f, "Mirror Lake", 35f);
        Check(Deeds.Due(b).Contains("whopper"), "a really big perch is a whopper");
        foreach (var id in new[] { "minnow", "carp", "trout", "herring" }) b.Note(JournalBook.Fish, id, id, 5, 12f, "somewhere", 10f);
        Check(Deeds.Due(b).Contains("angler") && !Deeds.Due(b).Contains("every_fish"), "five kinds of fish make an angler");
        foreach (var s in FishKinds.All.All) b.Note(JournalBook.Fish, s.Id, s.Name, 6, 12f, "somewhere", s.MinCm);
        Check(Deeds.Due(b).Contains("every_fish"), "every fish in the book is a deed");
        // animals and dogs
        var dog = b.Note(JournalBook.Dog, "Biscuit", "Biscuit", 3, 15f, "Hearthwick Village", look: "2,pup");
        var same = b.Note(JournalBook.Dog, "Biscuit", "Biscuit", 9, 8f, "The Sea", count: false);
        Check(dog.New && !same.New && same.Entry.Count == 1 && same.Entry.Day == 3 && same.Entry.Look == "2,pup", "a dog is written down once");
        Check(Deeds.Due(b).Contains("dog_friend"), "a dog is a friend for life");
        b.Note(JournalBook.Animal, "sheep", "Sheep", 3, 15f, "Countryside", count: false);
        Check(Deeds.Due(b).Contains("herder") && !Deeds.Due(b).Contains("barnyard") && !Deeds.Due(b).Contains("rider"), "leading a sheep makes a herder");
        b.Note(JournalBook.Animal, "horse", "Horse", 4, 9f, "Countryside", count: false);
        Check(Deeds.Due(b).Contains("rider") && !Deeds.Due(b).Contains("barnyard"), "a horse ridden is no barnyard");
        foreach (var a in JournalBook.Led) b.Note(JournalBook.Animal, a, JournalBook.AnimalName(a), 4, 9f, "Countryside", count: false);
        Check(Deeds.Due(b).Contains("barnyard") && !Deeds.Due(b).Contains("goat_company"), "every farm animal on a rope, without the wild goat");
        b.Note(JournalBook.Animal, "goat", JournalBook.AnimalName("goat"), 5, 9f, "The Mountains", count: false);
        Check(Deeds.Due(b).Contains("goat_company") && JournalBook.AnimalName("goat") == "Mountain goat" && JournalBook.Animals.Contains("goat")
            && JournalBook.Led.All(a => JournalBook.Animals.Contains(a)), "a mountain goat met is a deed");
        Check(!Deeds.Due(b).Contains("bear_company"), "no polar bear met yet");
        b.Note(JournalBook.Animal, "polar_bear", JournalBook.AnimalName("polar_bear"), 6, 11f, "Deepfrost Cave", count: false);
        Check(Deeds.Due(b).Contains("bear_company") && JournalBook.AnimalName("polar_bear") == "Polar bear" && JournalBook.Animals.Contains("polar_bear")
            && JournalBook.CaveId("Deepfrost Cave") == "cave:Deepfrost Cave" && Deeds.All.Get("caver") != null && Deeds.All.Get("every_cave") != null, "a polar bear met in its cave is a deed");
        Check(Deeds.All.Get("leap") != null && Deeds.All.Get("tumble") != null, "a chasm jumped across and one fallen into are deeds");
        Check(!Deeds.Due(b).Contains("dolphin_friend"), "no dolphin petted yet");
        b.Note(JournalBook.Animal, "dolphin", JournalBook.AnimalName("dolphin"), 7, 14f, "The Coast", count: false);
        Check(Deeds.Due(b).Contains("dolphin_friend") && JournalBook.AnimalName("dolphin") == "Dolphin" && JournalBook.Animals.Contains("dolphin"), "a dolphin petted is a deed");
        // seen marks, and the trip through a save
        int rev = b.Revision;
        b.MarkSeen(dog.Entry); b.MarkSeen(dog.Entry);
        Check(dog.Entry.Seen && b.Revision == rev + 1, "an entry is seen once");
        var copy = JournalBook.FromJson(System.Text.Json.Nodes.JsonNode.Parse(b.ToJson().ToJsonString()));
        Check(copy.Entries.Count == b.Entries.Count && copy.Entries.Zip(b.Entries).All(p => p.First.Kind == p.Second.Kind && p.First.Id == p.Second.Id && p.First.Name == p.Second.Name
            && p.First.Count == p.Second.Count && p.First.Best == p.Second.Best && p.First.Day == p.Second.Day && p.First.Place == p.Second.Place && p.First.Look == p.Second.Look && p.First.Seen == p.Second.Seen),
            "the journal survives a save");
        Check(Deeds.All.All.Select(d => d.Id).Distinct().Count() == Deeds.All.Count && Deeds.All.All.All(d => d.Name.Length > 0 && d.How.Length > 0), "the deeds have names and say what it took");
    }

    static int seed = WorldLayout.DefaultSeed;
    static string mapPath;
    static int mapSize = 512;

    /// <summary>What is wrong with the rivers' current (Rowing.Current): it must run from the north down to the sea
    /// in the south, along the channel, at Rowing.Stream in its middle.</summary>
    /// <summary>What keeps a horse from fording the rivers: a stretch of a river's channel (away from its spring's pond
    /// and from where it runs out into the lake or the sea) deeper somewhere across than a ridden horse wades, too many
    /// stretches deeper than a whistled one plans through, or the lake and the sea let in as if they were a river.</summary>
    static (List<string> Wrong, List<string> Deepest) FordProblems(Heightfield hf)
    {
        var wrong = new List<string>();
        var deepest = new List<string>();
        foreach (var r in WorldLayout.Rivers)
        {
            int n = 0, unplanned = 0, stopped = 0;
            float worst = 0f; P2 stop = default;
            for (float s = 0; s <= r.Length; s += 2f)
            {
                var c = WorldLayout.PolyAt(r.Points, s);
                if (r.SpringRadius > 0f && (c - r.Spring).Length < r.SpringRadius + 25f) continue;
                if ((c - WorldLayout.LakeCenter).Length < WorldLayout.LakeRadius * 1.3f || WorldLayout.CoastDist(c.X, c.Z) < 40f) continue;
                var across = WorldLayout.PolyDir(r.Points, s).Right;
                float hw = r.HalfWidthAt(s);
                bool planned = true, ridden = true;
                for (float o = -hw - Wading.BankReach; o <= hw + Wading.BankReach; o += 0.5f)
                {
                    var p = c + across * o;
                    float wat = hf.WaterAt(p.X, p.Z);
                    if (float.IsNaN(wat)) continue;
                    float dep = wat - hf.Height(p.X, p.Z), lim = Wading.Limit(p.X, p.Z);
                    worst = MathF.Max(worst, dep);
                    if (dep > lim) planned = false;
                    if (dep > lim + Wading.Spare && ridden) { ridden = false; stop = p; }
                }
                n++;
                if (!planned) unplanned++;
                if (!ridden) stopped++;
            }
            deepest.Add($"{r.Name} {worst:0.00} m");
            // (a brook may be all but its spring)
            if (n == 0) { if (!r.Brook) wrong.Add($"{r.Name}: no channel to ford"); continue; }
            if (stopped > 0) wrong.Add($"{r.Name}: a rider turns back in {stopped} of {n} stretches (at {stop.X:0}, {stop.Z:0})");
            if (unplanned > n / 50) wrong.Add($"{r.Name}: a whistled horse plans no way across {unplanned} of {n} stretches");
        }
        var lake = WorldLayout.LakeCenter + new P2(30f, -20f);
        if (Wading.Limit(lake.X, lake.Z) != Wading.Chest) wrong.Add("the lake is forded like a river");
        float sx = 0f, sz = WorldLayout.CoastZ(sx) + 60f;
        if (Wading.Limit(sx, sz) != Wading.Chest) wrong.Add("the sea is forded like a river");
        return (wrong, deepest);
    }

    static List<string> StreamProblems()
    {
        var wrong = new List<string>();
        foreach (var r in WorldLayout.Rivers.Where(r => !r.Brook))   // (nobody rows on a brook)
        {
            if (r.Points[^1].Z <= r.Points[0].Z) wrong.Add($"{r.Name} runs north");
            int off = 0, weak = 0, n = 0;
            for (int i = 2; i < r.Points.Count - 2; i++)
            {
                var a = r.Points[i]; var b = r.Points[i + 1];
                var mid = (a + b) * 0.5f; var t = b - a;
                if (t.Length < 1e-3f || WorldLayout.CoastDist(mid.X, mid.Z) < 40f) continue;
                n++;
                var (cx, cz) = Rowing.Current(mid.X, mid.Z);
                float l = MathF.Sqrt(cx * cx + cz * cz);
                if (l < Rowing.Stream * 0.9f) { weak++; continue; }
                if ((cx * t.X + cz * t.Z) / (l * t.Length) < 0.8f) off++;
            }
            if (n > 0 && weak > n / 10) wrong.Add($"{r.Name}: no current in {weak} of {n} stretches");
            if (off > 0) wrong.Add($"{r.Name}: current across or against the channel in {off} of {n} stretches");
        }
        return wrong;
    }

    /// <summary>What is wrong with a world's moorings: too few, a hull aground or in the storm, a bank one cannot step onto.</summary>
    static List<string> BoatProblems(Heightfield hf, List<Mooring> ms)
    {
        var wrong = new List<string>();
        if (ms.Count < 4) wrong.Add($"only {ms.Count} moorings");
        foreach (var m in ms)
        {
            string at = $"{m.Kind.ToString().ToLowerInvariant()} ({m.At.X:0}, {m.At.Z:0})";
            var fwd = new P2(-MathF.Sin(m.Yaw), -MathF.Cos(m.Yaw)); var side = fwd.Right;
            for (int i = -2; i <= 2; i++)
                for (int j = -1; j <= 1; j++)
                {
                    var q = m.At + fwd * (i * Rowing.HalfLen / 2f) + side * (j * Rowing.Beam * 0.5f);
                    float w = hf.WaterAt(q.X, q.Z);
                    if (float.IsNaN(w) || w - hf.Height(q.X, q.Z) < Rowing.MinDepth) { wrong.Add($"{at} aground"); goto next; }
                }
            if (WorldLayout.Storm(m.At.X, m.At.Z) > 0f) wrong.Add($"{at} in the storm");
            if (!float.IsNaN(hf.WaterAt(m.Bank.X, m.Bank.Z)) && m.HasPost) wrong.Add($"{at} bank in the water");
            if ((m.Bank - m.At).Length > 5f) wrong.Add($"{at} bank {(m.Bank - m.At).Length:0.0} m off");
            next:;
        }
        for (int i = 0; i < ms.Count; i++)
            for (int k = i + 1; k < ms.Count; k++)
                if ((ms[i].At - ms[k].At).Length < 6f) wrong.Add($"boats {i} and {k} on top of each other");
        return wrong;
    }
}
