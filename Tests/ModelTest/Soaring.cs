// The gliding contest's model (Scripts/Soaring/Model): what a flight pays, the air, how Falka flies and that she can be beaten, the book, and where
// the platform stands on every seed (--soaring, --seeds=a-b).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Soaring.Model;
using Hearthwick.World;

static partial class Program
{
    static void SoaringChecks()
    {
        Check(SoarKinds.All.Select(k => k.Id).Distinct().Count() == SoarKinds.All.Length && SoarKinds.Get("falcon") == SoarKinds.Falcon && SoarKinds.Get("crow") == null, "every flight once");
        Check(SoarKinds.Pays(SoarKinds.Gosling, 2140, true, 0) == 36 && SoarKinds.Pays(SoarKinds.Eagle, 2599, false, 2) == 25 && SoarKinds.Pays(SoarKinds.Falcon, 2500, true, 3) == 28 && SoarKinds.Pays(SoarKinds.Gosling, -5, false, 0) == 0, "what a flight pays");
        Check(SoarAir.Lift(-1f) == 0f && SoarAir.Lift(0.2f) == SoarAir.Rise && SoarAir.Lift(9f) == 0f, "a column carries for a moment");
        var air = new SoarAir(SoarKinds.Gosling);
        air.All.Add(new Updraft { Index = 0, At = new P2(0, 0), Side = new P2(1, 0), Wide = 10f });
        var l = new SoarLift();
        Check(l.Step(air, 20f, 0f, 0f, 0.1f, out var u) == 0f && u == null && l.Step(air, 5f, 0f, 0.1f, 0.1f, out u) > 0f && u != null && l.Step(air, 5f, 0f, 9f, 9f, out u) == 0f && u == null && l.Caught == 1, "and once");

        var b = new SoarBook();
        Check(b.Open(SoarKinds.Gosling, "me") && !b.Open(SoarKinds.Falcon, "me"), "one begins with the friendly one");
        Check(b.Enter("gosling", "me", "Fern", 2100, false, 3) is { Place: 1, Better: true, Record: true } && !b.Open(SoarKinds.Falcon, "me"), "flown, not won");
        Check(b.Enter("gosling", "you", "Pip", 2100, true, 3) is { Place: 2, Better: true, Record: false } && b.Open(SoarKinds.Falcon, "you"), "won: the next one is open");
        Check(b.Enter("gosling", "me", "Fern", 1800, true, 4) is { Place: 1, Better: false, Record: false } && b.Of("gosling", "me") is { Best: 2100, Times: 2, Won: 1, Day: 3 }, "a shorter flight changes no best");
        var doc = JsonNode.Parse(b.ToJson().ToJsonString());
        ((JsonArray)doc["gosling"]).Add(new JsonObject { ["key"] = "x", ["best"] = 99999 }); ((JsonArray)doc["gosling"]).Add(new JsonObject { ["best"] = 4 }); doc["moon"] = new JsonArray(new JsonObject { ["key"] = "me", ["best"] = 9 });
        var c = new SoarBook(); c.Read(doc);
        Check(c.Of("gosling").Select(e => (e.Key, e.Name, e.Best, e.Day, e.Times, e.Won)).SequenceEqual(b.Of("gosling").Select(e => (e.Key, e.Name, e.Best, e.Day, e.Times, e.Won))) && c.Of("moon").Count == 1, "read back as written, the broken lines left out");
        c.Read(null); Check(c.Of("gosling").Count == 0, "no book is an empty one");
    }

    /// <summary>--soaring: where the platform stands on many seeds, and how the flights from it go.</summary>
    static int SoaringPlaces(string[] args, int seed)
    {
        SoaringChecks();
        int from = 1, to = 30, bad = failed;
        foreach (var a in args)
            if (a.StartsWith("--seeds=")) { var ab = a["--seeds=".Length..].Split('-'); from = int.Parse(ab[0]); to = int.Parse(ab[^1]); }
            else if (a.StartsWith("--seed=")) from = to = seed;
        int flown = 0;
        int[] won = new int[3], lazy = new int[3], each = new int[3];
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            var w = System.Diagnostics.Stopwatch.StartNew();
            var wrong = SoarSpot.Problems(hf).ToList();
            double ms = w.Elapsed.TotalMilliseconds;
            var y = SoarSpot.Get(hf);
            var said = "";
            if (y != null)
                foreach (var k in SoarKinds.All)
                {
                    said += $"\n      {k.Id}:";
                    for (int day = 1; day <= 4; day++)
                    {
                        w.Restart();
                        var air = SoarAir.Make(y, k, hf, sd, day);
                        var f = SoarRival.Make(y, hf, air, sd + day);
                        double took = w.Elapsed.TotalMilliseconds;
                        // somebody who aims for every column but every third (of the easy one), fourth, or one of them all
                        int miss = k == SoarKinds.Gosling ? 2 : k == SoarKinds.Falcon ? 4 : 99;
                        float mine = Enumerable.Range(-4, 9).Select(i => i * 0.07f).Max(aim => SoarRival.Fly(y, hf, air, SoarSpot.Mark, aim, b => b % miss == miss - 1).Metres);
                        float idle = SoarRival.Fly(y, hf, air, SoarSpot.Mark, 0f, _ => true).Metres;
                        said += $"  {f.Metres:0}{(f.Wet ? "w" : "")} of {f.Farthest:0} ({f.Caught} of {air.Bands}, {f.Time:0} s; idle {idle:0}, me {mine:0}; {took:0} ms)";
                        if (f.Bad) wrong.Add($"{k.Id} day {day}: she comes down where she should not");
                        if (air.Bands < 4) wrong.Add($"{k.Id} day {day}: hardly any rising air ({air.Bands} bands)");
                        if (f.Farthest < f.Metres * 1.05f) wrong.Add($"{k.Id} day {day}: there is hardly a way to beat her ({f.Farthest:0} to {f.Metres:0})");
                        int i = Array.IndexOf(SoarKinds.All, k);
                        flown++; won[i] += mine > f.Metres ? 1 : 0; lazy[i] += idle >= f.Metres ? 1 : 0; each[i]++;
                    }
                }
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {sd}: " + (y == null ? "no platform" : $"({y.At.X:0.0}, {y.At.Z:0.0}) yaw {y.Yaw:0.00}, course {y.Course - y.Yaw:+0.00;-0.00;0}, {y.Floor:0} m up, straight on {y.Far:0} m") + $", {ms:0} ms{said}" + (wrong.Count > 0 ? "\n   WRONG: " + string.Join("; ", wrong) : ""));
        }
        if (flown > 0) for (int i = 0; i < 3; i++) Console.WriteLine($"{SoarKinds.All[i].Id}: somebody who takes the nearest columns and misses some of them beats her {won[i]} times of {each[i]}, somebody who flies straight on {lazy[i]} times");
        Console.WriteLine(bad == 0 ? "every seed has its platform" : $"{bad} wrong");
        return bad == 0 ? 0 : 1;
    }
}
