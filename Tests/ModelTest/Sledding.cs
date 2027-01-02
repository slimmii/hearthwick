// The sled run and the races on it (Scripts/Sledding/Model): where the run lies on every seed (--sledding, --seeds=a-b), and how one goes down it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Sledding.Model;
using Hearthwick.World;

static partial class Program
{
    static void SleddingChecks()
    {
        Check(SledKinds.All.Select(k => k.Id).Distinct().Count() == SledKinds.All.Length && SledKinds.Get("fox") == SledKinds.Fox && SledKinds.Get("bear") == null, "every sled race once");
        Check(SledKinds.Pays(SledKinds.Fox, 20, 1, 0) == 50 && SledKinds.Pays(SledKinds.Fox, 20, 2, 2) == 35 && SledKinds.Pays(SledKinds.Icicle, 11, 3, 0) == 11 && SledKinds.Pays(SledKinds.Mitten, 10, 1, 3) == 13 && SledKinds.Pays(SledKinds.Mitten, -4, 4, 0) == 0, "what a sled race pays");

        // alone: straight up, off as soon as one is there
        var m = new SledMeets(); var told = new List<(int, SledPhase)>(); int starts = 0;
        m.Changed = x => told.Add((x.Id, x.Phase)); m.Started = _ => starts++;
        Func<int, bool> all = _ => true;
        Check(m.Call("fox", 1, "a", "Fern", false, 3, 100) == null && m.Of(1) is { Phase: SledPhase.Up } && m.Call("fox", 1, "a", "Fern", false, 3, 101) != null, "alone one is off at once, and in one race only");
        m.Ready(1, 102);
        Check(starts == 1 && m.Of(1).Phase == SledPhase.Run && m.Call("fox", 2, "b", "Pip", false, 3, 103) == null && m.Of(2).Phase == SledPhase.Gather, "ready, go; the next ones wait");
        m.Step(110, all); m.Go(2, 111); Check(m.Of(2).Phase == SledPhase.Gather, "till the run is clear"); m.Leave(2, 112);
        Check(m.Done(1, 900, 4, null, 120, out _) == 0 && m.Done(1, 8100, 12, new[] { 8050, 8200 }, 190, out var a) == 2 && a.Phase == SledPhase.Over && m.Of(1) == null, "nobody is down in nine seconds; second behind one of the two");
        m.Step(196, all); Check(m.All.Count == 0, "then it is over");
        m.Call("fox", 1, "a", "Fern", false, 3, 197); m.Ready(1, 197); m.Call("fox", 2, "b", "Pip", false, 3, 198); m.Leave(1, 199); m.Step(199.1, all); Check(m.Of(2) is { Phase: SledPhase.Up }, "the run is clear: they go by themselves"); m.Clear(); starts = 1;

        // three friends: they wait, one comes late, one never gets there, one leaves the game
        Check(m.Call("icicle", 1, "a", "Fern", true, 3, 200) == null && m.Gathering is { } g && m.Join(g.Id, 2, "b", "Pip", 219) == null && m.Call("icicle", 3, "c", "Moss", true, 3, 220) == null && m.Call("fox", 4, "d", "Ash", true, 3, 220) != null, "others join the one that waits");
        m.Go(2, 220); Check(m.Gathering != null, "only who called it says go");
        m.Step(222, all); Check(m.Gathering != null, "the last one is waited for");
        m.Go(1, 222); Check(m.Of(3) is { Phase: SledPhase.Up, Riders.Count: 3 } && m.Join(m.Of(3).Id, 4, "d", "Ash", 223) != null, "off: nobody joins any more");
        m.Ready(1, 224); m.Ready(2, 225); Check(starts == 1, "everybody is waited for");
        m.Step(233, all); Check(starts == 2 && m.Of(3) == null && m.Of(1) != null, "but not for ever");
        int p2 = m.Done(2, 7600, 20, new[] { 7700, 7800 }, 310, out var b);
        Check(p2 == 1 && m.Of(2) == null && b.Phase == SledPhase.Run, "first, while the other still rides");
        var copy = SledMeet.Read(JsonNode.Parse(b.ToJson(310).ToJsonString()));
        Check(copy.Id == b.Id && copy.Riders.Count == 3 && copy.Of(2).Time == 7600 && copy.Theirs.SequenceEqual(new[] { 7700, 7800 }) && copy.PlaceOf(copy.Of(2)) == 1, "a copy says the same");
        m.Step(320, net => net != 1); Check(b.Phase == SledPhase.Over, "who leaves the game is out, and it is over");

        m.Clear();
        m.Call("fox", 1, "a", "Fern", true, 3, 400); m.Call("fox", 2, "b", "Pip", true, 3, 401); m.Leave(1, 402);
        Check(m.Gathering is { By: 2 }, "the next one has it then"); m.Leave(2, 403); Check(m.Gathering == null && m.Of(2) == null, "nobody left");
        m.Clear(); for (int i = 1; i <= SledKinds.Most; i++) m.Call("fox", i, "k" + i, "N" + i, true, 3, 500);
        Check(m.Call("fox", 99, "z", "Z", true, 3, 501) != null && Enumerable.Range(0, SledKinds.Most).Select(SledRival.LaneOfPlayer).Concat(new[] { SledRival.LaneOf(0), SledRival.LaneOf(1) }).Distinct().Count() == SledKinds.Most + 2, "so many sleds, and a lane for each");
    }

    static int SleddingPlaces(string[] args, int seed)
    {
        SleddingChecks();
        int from = 1, to = 30, bad = failed;
        foreach (var a in args)
            if (a.StartsWith("--seeds=")) { var ab = a["--seeds=".Length..].Split('-'); from = int.Parse(ab[0]); to = int.Parse(ab[^1]); }
            else if (a.StartsWith("--seed=")) from = to = seed;
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            SledRun.Off = true;
            int walkedBefore = WalkedIn(WorldGen.Generate(), out _);
            SledRun.Off = false;
            var hf = WorldGen.Generate();
            var r = SledRun.Current;
            var wrong = r == null ? new List<string> { "no run" } : r.Problems(hf).ToList();
            Console.WriteLine($"seed {sd}: {SledRun.Report}");
            if (r != null)
            {
                // nobody walks up it into the mountains
                int walked = WalkedIn(hf, out int all);
                Console.WriteLine($"   {100f * walked / all:0.00}% of the mountains walked to ({100f * walkedBefore / all:0.00}% without it), the leap at {r.Leap:0}");
                if (walked - walkedBefore > all * 0.003f) wrong.Add("one walks into the mountains");
            }
            if (r != null)
                foreach (var k in SledKinds.All)
                {
                    string said = "";
                    for (int day = 1; day <= (from == to ? 6 : 2); day++)
                    {
                        var flags = SledKinds.Flags(k, r, sd, day);
                        var w = System.Diagnostics.Stopwatch.StartNew();
                        var two = SledRival.Make(r, hf, k, flags, sd + day);
                        double ms = w.Elapsed.TotalMilliseconds;
                        var good = SledRival.Ride(r, hf, k, flags, 0, 1f, 1);
                        foreach (var x in two.Append(good)) if (!x.Done) wrong.Add($"{k.Id} day {day}: somebody does not get down"); else if (x.Off > SledRun.Edge + 2f) wrong.Add($"{k.Id} day {day}: somebody gets {x.Off:0.0} m off the middle");
                        if (good.Time >= two.Min(x => x.Time)) wrong.Add($"{k.Id} day {day}: they cannot be beaten");
                        said += "  " + string.Join(" / ", two.Select(x => $"{x.Time:0.0} s {x.Flags}")) + $" / best {good.Time:0.0} s {good.Flags} of {flags.Count}, {good.Fastest:0} m/s, {good.Flew:0.0} s in the air, {good.Off:0.0} m off, {ms:0} ms";
                    }
                    Console.WriteLine($"   {k.Id} from {SledKinds.StartOf(k, r):0}:{said}");
                }
            if (wrong.Count > 0) { bad++; Console.WriteLine("   WRONG: " + string.Join("; ", wrong)); }
            if (r != null && args.Contains("--way")) for (float s = -12f; s < r.Length + 80f; s += 20f) { var p = r.At(s); Console.WriteLine($"   {s,5:0} ({p.X,6:0}, {p.Z,6:0}) {r.LevelAt(s),6:0.0} m, bend {r.BendAt(s),7:0.0000}"); }
            if (args.FirstOrDefault(a => a.StartsWith("--map=")) is { } m) WorldMap.Save(hf, m[6..], 1024);
        }
        Console.WriteLine(bad == 0 ? "every seed has its run" : $"{bad} wrong");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>How many cells of the mountains one gets to on foot.</summary>
    static int WalkedIn(Heightfield hf, out int all)
    {
        var reach = Cliffs.Explore(hf, 0f);
        int walked = 0; all = 0;
        for (int i = 0; i < reach.Walked.Length; i++)
        {
            float z = WorldLayout.MinZ + (i / reach.W + 0.5f) * WorldLayout.Cell, x = -WorldLayout.HalfSize + (i % reach.W + 0.5f) * WorldLayout.Cell;
            if (WorldLayout.Lost(x, z) || WorldLayout.Into(x, z) <= 16f) continue;
            all++; if (reach.Walked[i]) walked++;
        }
        return walked;
    }
}
