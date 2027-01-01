// The archery range's model (Scripts/Archery/Model): what a hit is worth, how an arrow flies, a round against the others, the book, and where
// the range lies on every seed (--archery, --seeds=a-b, --live=save.json: against the lots of a saved world).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Hearthwick.Archery.Model;
using Hearthwick.World;

static partial class Program
{
    static void ArcheryChecks()
    {
        Check(ArcheryKinds.All.Select(k => k.Id).Distinct().Count() == ArcheryKinds.All.Length && ArcheryKinds.Get("forest") == ArcheryKinds.Forest && ArcheryKinds.Get("crossbow") == null, "every round once");
        Check(Target.Worth(0f) == 5 && Target.Worth(0.119f) == 5 && Target.Worth(0.13f) == 4 && Target.Worth(0.3f) == 3 && Target.Worth(0.45f) == 2 && Target.Worth(0.59f) == 1 && Target.Worth(0.603f) == 1 && Target.Worth(0.61f) == 0, "what a hit is worth");
        Check(ArcheryKinds.Pays(ArcheryKinds.Forest, 30, true, 0) == 55 && ArcheryKinds.Pays(ArcheryKinds.Forest, 30, false, 2) == 30 && ArcheryKinds.Pays(ArcheryKinds.Forest, 30, true, 3) == 28 && ArcheryKinds.Pays(ArcheryKinds.Practice, 45, true, 0) == 0, "what a round pays");

        // an arrow aimed at a point comes through it, from a bow drawn all the way in still air
        foreach (float d in ArcherySpot.Distances)
        {
            var from = new Vector3(0.1f, 1f, 0f); var to = new Vector3(0.7f, 1.4f, -d);
            Vector3 v = ArrowFlight.Toward(from, to), still = ArrowFlight.Pull(0f, Vector3.UnitX), windy = ArrowFlight.Pull(3.2f, Vector3.UnitX);
            float t = ArrowFlight.Through(from, v, still, to, Vector3.UnitZ);
            var hit = ArrowFlight.At(from, v, still, t);
            Check((hit - to).Length() < 0.004f && MathF.Abs(v.Length() - ArrowFlight.Fast) < 0.01f, $"aimed at {d} m it hits: off by {(hit - to).Length():0.000}");
            float aside = ArrowFlight.At(from, v, windy, ArrowFlight.Through(from, v, windy, to, Vector3.UnitZ)).X - to.X;
            Check(aside > 0f && (d < 15f ? aside < Target.Ring : d < 25f ? aside < 2f * Target.Ring : aside is > 1.5f * Target.Ring and < Target.R), $"the wind takes it {aside:0.00} m aside at {d} m");
            var weak = v * (ArrowFlight.Speed(0.4f) / ArrowFlight.Fast);
            float low = ArrowFlight.At(from, weak, still, ArrowFlight.Through(from, weak, still, to, Vector3.UnitZ)).Y - to.Y;
            Check(low < -0.1f, $"half drawn it drops short ({low:0.00} m at {d} m)");
        }
        Check(ArrowFlight.Through(Vector3.Zero, -Vector3.UnitZ, Vector3.Zero, new Vector3(0, 0, 5), Vector3.UnitZ) < 0f, "away from it it never comes there");
        Check(ArrowFlight.Draw(0f) == 0f && ArrowFlight.Draw(ArrowFlight.DrawTime) == 1f && ArrowFlight.Draw(9f) == 1f, "how far it is drawn");
        for (double s = 0; s < 400; s += 0.37) if (MathF.Abs(ArrowFlight.Wind(s, 2f)) > 2f || MathF.Abs(ArrowFlight.Wind(s + 0.1, 2f) - ArrowFlight.Wind(s, 2f)) > 0.12f) { Check(false, "the wind keeps to its most and changes gently"); break; }
        float Shake(float held) => Enumerable.Range(0, 200).Max(i => MathF.Abs(ArrowFlight.Sway(i * 0.1, held, 0.002f).X));
        Check(Shake(0.1f) > 3f * Shake(1.5f) && Shake(8f) > 2f * Shake(1.5f), "it comes up wild, settles, and tires");

        // how well the others shoot: each round harder to win than the one before, none of them out of reach
        int before = 0;
        foreach (var k in ArcheryKinds.All.Where(k => k.Purse > 0))
        {
            int n = 2000; long sum = 0, top = 0, most = 0;
            for (int i = 0; i < n; i++)
            {
                var m = new ArcheryMatch(k, "me", new Random(i));
                for (int a = 0; a < ArcheryKinds.Sheaf; a++) { m.Me.Add(0.06f); for (int r = 0; r < 2; r++) { var (x, y) = m.Shot(r); m.Rivals[r].Add(MathF.Sqrt(x * x + y * y)); } }
                if (!m.Done || m.Me.Coins != Target.Most || !m.Won) { Check(false, "nobody beats nine in the gold"); break; }
                int best = m.Rivals.Max(r => r.Coins);
                sum += m.Rivals.Sum(r => r.Coins); top += best; most = Math.Max(most, best);
            }
            Console.WriteLine($"   {k.Id}: the others hit {sum / (2.0 * n):0.0} coins on average, the better of them {top / (double)n:0.0}, at most {most}");
            Check(top / n > before + 2 && top / n < 42, $"{k.Id} is harder than the one before it, and can be won");
            before = (int)(top / n);
        }
        var tie = new ArcheryMatch(ArcheryKinds.Hazel, "me", new Random(1));
        tie.Me.Add(0.05f); tie.Rivals[0].Add(0.1f); tie.Rivals[1].Add(0.5f);
        Check(tie.Won && tie.Place(tie.Rivals[0]) == 2 && tie.Place(tie.Rivals[1]) == 3, "of two with as much the nearer one is ahead");
        Check(Enumerable.Range(0, 9).Select(ArcheryMatch.TargetOf).SequenceEqual(new[] { 0, 0, 0, 1, 1, 1, 2, 2, 2 }) && !new ArcheryMatch(ArcheryKinds.Practice, "me", new Random(1)).Won, "three arrows at each target");

        // the book
        var b = new ArcheryBook();
        Check(b.Open(ArcheryKinds.Hazel, "me") && !b.Open(ArcheryKinds.Forest, "me"), "one begins with the first round");
        Check(b.Enter("hazel", "me", "Fern", 30, false, 3) is { Place: 1, Better: true, Record: true } && !b.Open(ArcheryKinds.Forest, "me"), "shot, not won");
        Check(b.Enter("hazel", "you", "Pip", 30, true, 3) is { Place: 2, Better: true, Record: false } && b.Open(ArcheryKinds.Forest, "you"), "won: the next round is open");
        Check(b.Enter("hazel", "me", "Fern", 20, true, 4) is { Place: 1, Better: false, Record: false } && b.Of("hazel", "me") is { Best: 30, Times: 2, Won: 1, Day: 3 }, "a worse round changes no best");
        var doc = JsonNode.Parse(b.ToJson().ToJsonString());
        ((JsonArray)doc["hazel"]).Add(new JsonObject { ["key"] = "x", ["best"] = 400 }); ((JsonArray)doc["hazel"]).Add(new JsonObject { ["best"] = 4 }); doc["moon"] = new JsonArray(new JsonObject { ["key"] = "me", ["best"] = 9 });
        var c = new ArcheryBook(); c.Read(doc);
        Check(c.Of("hazel").Select(e => (e.Key, e.Name, e.Best, e.Day, e.Times, e.Won)).SequenceEqual(b.Of("hazel").Select(e => (e.Key, e.Name, e.Best, e.Day, e.Times, e.Won))) && c.Of("moon").Count == 1, "read back as written, the broken lines left out");
        c.Read(null); Check(c.Of("hazel").Count == 0, "no book is an empty one");
    }

    /// <summary>--archery: where the range lies on many seeds.</summary>
    static int ArcheryPlaces(string[] args, int seed)
    {
        ArcheryChecks();
        int from = 1, to = 30, bad = failed;
        string live = null;
        foreach (var a in args)
            if (a.StartsWith("--seeds=")) { var ab = a["--seeds=".Length..].Split('-'); from = int.Parse(ab[0]); to = int.Parse(ab[^1]); }
            else if (a.StartsWith("--seed=")) from = to = seed;
            else if (a.StartsWith("--live=")) live = a["--live=".Length..];
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            _ = Hearthwick.Runestones.Model.RuneStones.Get(hf); _ = Hearthwick.Records.Model.RecordSpot.Get(hf);
            var w = System.Diagnostics.Stopwatch.StartNew();
            var wrong = ArcherySpot.Problems(hf).ToList();
            double ms = w.Elapsed.TotalMilliseconds;
            var y = ArcherySpot.Get(hf);
            if (live != null && y != null)
                foreach (var o in Objects(JsonNode.Parse(System.IO.File.ReadAllText(live))))
                {
                    if (o["x"] is not JsonValue || o["z"] is not JsonValue || o["w"] is not JsonValue || o["d"] is not JsonValue) continue;
                    float pw = (float)o["w"] * 0.75f, pd = (float)o["d"] * 0.75f, r = MathF.Sqrt(pw * pw + pd * pd);
                    var p = new P2((float)o["x"], (float)o["z"]);
                    if (y.Dist(p) < 60f) Console.WriteLine($"   live: a plot {y.Dist(p) - r:0} m off at ({p.X:0}, {p.Z:0})");
                    if (y.Near(p, r + 2f)) wrong.Add($"the range may lie on a plot at ({p.X:0}, {p.Z:0})");
                }
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {sd}: " + (y == null ? "no range" : $"({y.At.X:0.0}, {y.At.Z:0.0}) yaw {y.Yaw:0.00}, wood {y.Wood:0.00}, {(y.At - WorldLayout.Hearthwick.Center).Length:0} m from the plaza, path {(y.Path[^1] - y.Path[0]).Length:0} m, road at ({y.Path[^1].X:0}, {y.Path[^1].Z:0})") + $", {ms:0} ms" + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
        }
        Console.WriteLine(bad == 0 ? "every seed has its archery range" : $"{bad} wrong");
        return bad == 0 ? 0 : 1;
    }
}
