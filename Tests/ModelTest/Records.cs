// The record keepers' model (Scripts/Records/Model): the book of names and times, a ride of the tour of the towns, and where the
// keeper and the rings are on every seed (--records, --seeds=a-b, --live=save.json: against the lots of a saved world).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Records.Model;
using Hearthwick.World;

static partial class Program
{
    static void RecordChecks()
    {
        Check(RecordBook.Clock(42438) == "7:04.38" && RecordBook.Clock(5) == "0:00.05" && RecordBook.Clock(372950) == "1:02:09.50", "times as they are written");

        var b = new RecordBook();
        Check(b.Best("towns") == null && b.Of("towns").Count == 0 && b.Of("towns", "me", out int none) == null && none == 0, "an empty book");
        Check(b.Enter("towns", "me", "Fern", 60000, 3) is { Place: 1, Better: true, Record: true, Before: 0, Old: 0 } first && RecordKinds.Towns.Coins(first) == 300, "the first time is the record");
        Check(b.Enter("towns", "you", "Pip", 65000, 3) is { Place: 2, Better: true, Record: false, Before: 0, Old: 60000, OldName: "Fern" } second && RecordKinds.Towns.Coins(second) == 150, "a slower one comes second");
        Check(b.Enter("towns", "you", "Pip", 70000, 4) is { Place: 2, Better: false, Record: false, Before: 65000 } third && RecordKinds.Towns.Coins(third) == 100 && b.Of("towns", "you", out _) is { Best: 65000, Times: 2, Day: 3 }, "a slower ride changes no best");
        Check(b.Enter("towns", "you", "Pippa", 59999, 5) is { Place: 1, Better: true, Record: true, Before: 65000, Old: 60000, OldName: "Fern" } && b.Best("towns").Name == "Pippa", "faster: the record passes on");
        Check(b.Enter("towns", "third", "Moss", 59999, 6) is { Place: 2, Record: false }, "who had a time first keeps the place");
        Check(b.Of("towns").Count == 3, "everybody once");
        var doc = JsonNode.Parse(b.ToJson().ToJsonString());
        ((JsonArray)doc["towns"]).Add(new JsonObject { ["key"] = "me", ["best"] = 5 }); ((JsonArray)doc["towns"]).Add(new JsonObject { ["key"] = "x", ["best"] = "fast" }); ((JsonArray)doc["towns"]).Add(new JsonObject { ["key"] = "y", ["best"] = -3 });
        doc["boats"] = new JsonArray(new JsonObject { ["key"] = "me", ["name"] = "Fern", ["best"] = 100 });
        var c = new RecordBook(); c.Read(doc);
        Check(c.Of("towns").Select(e => (e.Key, e.Name, e.Best, e.Day, e.Times)).SequenceEqual(b.Of("towns").Select(e => (e.Key, e.Name, e.Best, e.Day, e.Times))), "read back as written, the broken lines left out");
        Check(c.ToJson()["boats"] is JsonArray { Count: 1 }, "a record of a newer game stays in the book");
        c.Read(null); Check(c.Best("towns") == null, "no book is an empty one");
        for (int i = 0; i < 300; i++) c.Enter("towns", "p" + i, "P", 1000 + i, 1);
        Check(c.Of("towns").Count == RecordBook.Most && c.Enter("towns", "slow", "S", 9999, 1).Place == 0, "only so many names, the slowest go");

        // a ride: out through the rings and back
        var rings = new List<TownRing> { new(0, null, new P2(0f, -100f), new P2(0f, -1f), 2.6f, 0f), new(1, null, new P2(100f, -100f), new P2(1f, 0f), 2.6f, 0f) };
        var ride = new TownRide(rings, default, default);
        const double dt = 1.0 / 60.0;
        var p = new P2(0f, 0f);
        for (int i = 0; i < 179; i++) ride.Step(dt, p);
        Check(ride.Phase == RidePhase.Counting && ride.Time == 0.0, "the clock waits for the start");
        ride.Step(dt, p); ride.Step(dt, p);
        Check(ride.Phase == RidePhase.Riding, "and then it runs");
        var got = new List<int>();
        void Go(P2 to, float v) { while ((to - p).Length > 0.01f) { var d = to - p; p += d.Normalized * MathF.Min(v / 60f, d.Length); if (ride.Step(dt, p) is >= 0 and var r) got.Add(r); } }
        Go(new P2(5f, -90f), 18f); Go(new P2(5f, -110f), 18f);
        Check(ride.Done == 0, "beside a ring is not through it");
        Go(new P2(0f, -110f), 18f); Go(new P2(0f, -98f), 18f);
        Check(ride.Done == 1 && ride.Passed(0), "through it, from the other side too");
        ride.Step(dt, p); Go(new P2(0f, 0f), 18f);
        Check(ride.Phase == RidePhase.Riding, "home without every ring is not home");
        Go(new P2(100f, 0f), 18f); Go(new P2(100f, -90f), 18f);
        p = new P2(90f, -100f); ride.Step(dt, p); p = new P2(110f, -100f); ride.Step(dt, p);
        Check(ride.Done == 1, "a leap goes through nothing");
        Go(new P2(95f, -100f), 18f);
        Check(ride.AllDone && got.SequenceEqual(new[] { 0, 1 }) && ride.Nearest(p, out _) == -1, "every ring once");
        Go(new P2(0f, 0f), 18f);
        Check(ride.Phase == RidePhase.Home && ride.Hundredths == (int)(ride.Time * 100), "home: the clock stands");
        double end = ride.Time; ride.Step(dt, p); Check(ride.Time == end, "and stays");

        // a race to one town: it ends at the ring
        var race = new TownRide(new[] { rings[0] }, default, default, oneWay: true);
        p = new P2(0f, 0f);
        for (int i = 0; i < 181; i++) race.Step(dt, p);
        bool started = race.Phase == RidePhase.Riding;
        while (p.Z > -120f && race.Phase == RidePhase.Riding) { p += new P2(0f, -0.3f); race.Step(dt, p); }
        double atRing = race.Time; race.Step(dt, p);
        Check(started && race.Phase == RidePhase.Home && race.Done == 1 && MathF.Abs(p.Z + 100f) < 2f && race.Time == atRing && MathF.Abs(race.PassedAt(0) - (float)atRing) < 0.001f, "a race to a town ends as one rides through its ring");

        // who rode them all
        RecordKind[] kinds = { new("to_a", "O", "A", Array.Empty<string>()) { Metres = 500f, ForFinish = 15, ForBetter = 7, ForRecord = 22 }, RecordKinds.Towns with { Metres = 3000f } };
        var all = new RecordBook();
        Check(RecordKinds.Ridden(kinds, all, "me") == 0 && RecordKinds.Ridden(kinds, all, null) == 0, "no race ridden");
        all.Enter("towns", "me", "Fern", 30000, 1); all.Enter("towns", "me", "Fern", 29000, 1); all.Enter("to_a", "you", "Pip", 3000, 1); all.Enter("boats", "me", "Fern", 3000, 1);
        Check(RecordKinds.Ridden(kinds, all, "me") == 1, "one race counts once, another's and another record not");
        Check(kinds[0].Coins(all.Enter("to_a", "me", "Fern", 2900, 2)) == 44 && RecordKinds.Ridden(kinds, all, "me") == kinds.Length && RecordKinds.Ridden(kinds, all, "you") == 1, "and then they are all ridden");
        Check(RecordKinds.Possible(kinds[0], 2800) && !RecordKinds.Possible(kinds[0], 2000) && !RecordKinds.Possible(new("x", "O", "X", Array.Empty<string>()), 99999), "no race is ridden faster than the steed gallops");

        float way = TownRings.Shortest(default, rings);
        Check(MathF.Abs(way - (200f + 141.42f)) < 0.1f, "the shortest way round");
        Check(TownRide.Possible(ride.Hundredths, way) && !TownRide.Possible(1000, way), "nobody is faster than the steed");
    }

    /// <summary>--records: the keeper's place and the rings on many seeds.</summary>
    static int RecordPlaces(string[] args, int seed)
    {
        RecordChecks();
        int from = 1, to = 30, bad = failed;
        string live = null;
        foreach (var a in args)
            if (a.StartsWith("--seeds=")) { var ab = a["--seeds=".Length..].Split('-'); from = int.Parse(ab[0]); to = int.Parse(ab[^1]); }
            else if (a.StartsWith("--seed=")) from = to = seed;
            else if (a.StartsWith("--live=")) live = a["--live=".Length..];
        bool one = from == to;
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            var wrong = RecordSpot.Problems(hf).Concat(TownRings.Problems(hf)).ToList();
            var races = RecordKinds.Of(hf);
            if (races.Count != TownRings.Get(hf).Count || races.Count(k => k.To == null) != 1 || races.Select(k => k.Id).Distinct().Count() != races.Count) wrong.Add("not a race to every other town, and one tour");
            foreach (var k in races) if (k.To?.Town == WorldLayout.Hearthwick || k.Metres < 150f || RecordKinds.Get(hf, k.Id) != k) wrong.Add($"the race {k.Id} is no race ({k.Metres:0} m)");
            if (live != null) wrong.AddRange(LiveProblems(hf, live));
            if (wrong.Count > 0) bad++;
            var y = RecordSpot.Get(hf);
            var rings = TownRings.Get(hf);
            float way = y == null ? 0f : TownRings.Shortest(y.Finish, rings);
            Console.WriteLine($"seed {sd}: " + (y == null ? "no keeper" : $"({y.At.X:0.0}, {y.At.Z:0.0}) yaw {y.Yaw:0.00}") + $", {rings.Count} rings, {way:0} m round, {RecordBook.Clock((int)(way / 18f * 100f))} at a gallop" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
            if (one) foreach (var k in races) Console.WriteLine($"   {k.English} ({k.Id}): {k.Metres:0} m, {RecordBook.Clock((int)(k.Metres / 18f * 100f))} at a gallop, {k.ForFinish} + {k.ForBetter} + {k.ForRecord} coins");
            if (one) foreach (var r in rings) Console.WriteLine($"   {r.Town.Name}: ({r.At.X:0.0}, {r.At.Z:0.0}), {(r.At - r.Town.Center).Length - r.Town.PlazaRadius:0.0} m off the plaza, R {r.R:0.0}");
        }
        Console.WriteLine(bad == 0 ? "every seed has its record keeper and its rings" : $"{bad} wrong");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>Do the places keep off the lots (the players' plots) of a saved world?</summary>
    static IEnumerable<string> LiveProblems(Heightfield hf, string file)
    {
        var root = JsonNode.Parse(System.IO.File.ReadAllText(file));
        var y = RecordSpot.Get(hf);
        int plots = 0; string near = ""; float best = float.MaxValue;
        foreach (var o in Objects(root))
        {
            if (o["x"] is not JsonValue || o["z"] is not JsonValue || o["w"] is not JsonValue || o["d"] is not JsonValue) continue;
            float x = (float)o["x"], z = (float)o["z"], w = (float)o["w"] * 0.75f, d = (float)o["d"] * 0.75f, r = MathF.Sqrt(w * w + d * d);
            plots++;
            var p = new P2(x, z);
            if (y != null && y.Dist(p) - r is float far && far < best) { best = far; near = $"({x:0}, {z:0})"; }
            foreach (var ring in TownRings.Get(hf)) if ((ring.At - p).Length < r + ring.R) yield return $"the ring of {ring.Town.Name} may stand on a plot at ({x:0}, {z:0})";
        }
        Console.WriteLine($"   live: {plots} plots, the nearest to the keeper {best:0.0} m off at {near}");
        if (best < 0f) yield return "the keeper may stand on a plot";
    }

    static IEnumerable<JsonObject> Objects(JsonNode n)
    {
        if (n is JsonObject o) { yield return o; foreach (var (_, v) in o) foreach (var x in Objects(v)) yield return x; }
        else if (n is JsonArray a) foreach (var v in a) foreach (var x in Objects(v)) yield return x;
    }
}
