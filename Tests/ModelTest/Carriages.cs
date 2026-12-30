// The carriages' model (Scripts/Carriages/Model): the kinds, how one goes after its horse, the book of whose they are, and the
// cartwright's yard on every seed (--carriages, --seeds=a-b).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Carriages.Model;
using Hearthwick.World;

static partial class Program
{
    static void CarriageChecks()
    {
        Check(CarriageKinds.All.Length == 3 && CarriageKinds.All.Select(k => k.Id).Distinct().Count() == 3 && CarriageKinds.All.All(k => k.Price > 0 && k.Cruise < k.Fast && CarriageKinds.Get(k.Id) == k), "three kinds of carriage, each with a price");
        Check(CarriageKinds.All.All(k => k.Seats.Length >= 2 && k.Seats[0].Yaw == 0f && k.Seats[0].Z == k.Seats.Min(s => s.Z)), "the driver sits in front, looking ahead");
        bool apart = true, inside = true;
        foreach (var k in CarriageKinds.All)
            for (int i = 0; i < k.Seats.Length; i++)
            {
                var s = k.Seats[i];
                inside &= MathF.Abs(s.X) < k.Half && s.Z > k.Front && s.Z < k.Back;
                for (int j = 0; j < i; j++) apart &= MathF.Abs(s.X - k.Seats[j].X) > 0.5f || MathF.Abs(s.Z - k.Seats[j].Z) > 0.7f;
            }
        Check(apart && inside, "nobody sits on anybody, or beside the carriage");

        foreach (var k in CarriageKinds.All)
        {
            // straight on: right behind the horse, the wheels rolling as far as it goes
            var t = new Towing(k);
            t.Behind(default, 0f);
            for (int i = 1; i <= 600; i++) t.Step(new P2(0f, -i * 0.1f), 0f);
            Check(MathF.Abs(t.Rear.X) < 0.001f && MathF.Abs(t.Rear.Z - (-60f + k.ToHorse)) < 0.01f && MathF.Abs(t.RearL - 60f) < 0.05f && MathF.Abs(t.FrontR - 60f) < 0.05f, $"{k.Id}: straight on it follows");

            // round and round at a trot: it holds together, cuts the corner a little, and never folds up
            var p = new P2(0f, -60f); float yaw = 0f, v = 5f, dt = 1f / 60f, worst = 0f, cut = 0f, slip = 0f; int n = 0;
            for (int i = 0; i < 1200; i++)
            {
                float turn = i < 600 ? Towing.Turn(v) : -Towing.Turn(v) * 0.5f;
                yaw += turn * dt; p += Towing.Dir(yaw) * (v * dt);
                var was = t.Rear;
                t.Step(p, yaw);
                worst = MathF.Max(worst, MathF.Abs(Angle(t.Yaw - yaw)));
                cut = MathF.Max(cut, (t.Rear - p).Length);
                if (i > 300 && i < 600) { slip += MathF.Abs((t.Rear - was).Dot(Towing.Dir(t.Yaw).Right)) / dt; n++; }
            }
            Check(worst < Towing.Lock + Towing.Play + 0.01f && cut < k.ToHorse + 0.01f && cut > k.ToHorse * 0.6f, $"{k.Id}: round a bend it neither folds up ({worst:0.00} rad) nor comes loose ({cut:0.0} m)");
            if (!k.TwoWheels) Check(slip / n < 0.35f, $"{k.Id}: its rear wheels hardly slide in a bend ({slip / n:0.00} m/s)");

            // backward it comes straight
            for (int i = 0; i < 600; i++) { p -= Towing.Dir(yaw) * (1.6f * dt); t.Step(p, yaw); }
            Check(MathF.Abs(Angle(t.Yaw - yaw)) < 0.12f, $"{k.Id}: backed, it comes straight behind the horse ({Angle(t.Yaw - yaw):0.00})");

            // a horse that is suddenly elsewhere has it behind it there; a step taken back is as if it never was
            t.Step(new P2(500f, 500f), 1f);
            Check(((t.Rear + Towing.Dir(1f) * k.ToHorse) - new P2(500f, 500f)).Length < 0.01f, $"{k.Id}: it comes along with a horse that is carried off");
            var now = t.Now; t.Step(new P2(501f, 500f), 1.2f); t.Back(now);
            Check(t.Now == now, $"{k.Id}: a step taken back");
            t.Put(new P2(3f, 4f), 0.7f);
            Check((t.Stand - (new P2(3f, 4f) + Towing.Dir(0.7f) * k.ToHorse)).Length < 0.001f, $"{k.Id}: where a horse stands before it");
        }

        // the book
        var b = new CarriageBook();
        var gig = b.Buy(CarriageKinds.Get("gig"), 2, "me", "Fern"); var wagon = b.Buy(CarriageKinds.Get("wagon"), 99, "you", "Pip");
        Check(gig.Number == 1 && wagon.Number == 2 && wagon.Paint == CarriageKinds.Paints.Length - 1 && b.Has("me") == 1, "two bought, each with a number");
        Check(b.HitchProblem(gig, "clover", "you") != null && b.HitchProblem(gig, "clover", "me") == null, "only whose it is hitches a horse to it");
        gig.Horse = "clover";
        Check(b.HitchProblem(gig, "ranch1", "me") != null && b.HitchProblem(wagon, "clover", "you") != null && b.Of("clover") == gig && b.Of(null) == null, "one horse to a carriage, one carriage to a horse");
        b.Buy(CarriageKinds.Get("gig"), 0, "me", "Fern"); b.Buy(CarriageKinds.Get("landau"), 0, "me", "Fern");
        Check(b.BuyProblem("me") != null && b.BuyProblem("you") == null, "three to a person");
        gig.X = 12.5f; gig.Yaw = 1.25f;
        var doc = JsonNode.Parse(b.ToJson().ToJsonString());
        var read = CarriageBook.Read(doc);
        Check(read.Count == 4 && read[0] is { Number: 1, Horse: "clover", X: 12.5f, Yaw: 1.25f, Paint: 2, Owner: "me", OwnerName: "Fern" } && read[1].Horse == null, "the book is read back as it was written");
        ((JsonArray)doc["all"]).Add(JsonNode.Parse(((JsonArray)doc["all"])[0].ToJsonString())); ((JsonArray)doc["all"]).Add(new JsonObject { ["n"] = 9, ["kind"] = "zeppelin" });
        Check(CarriageBook.Read(doc).Count == 4 && CarriageBook.Read(null).Count == 0, "no number twice, nothing this version does not know");
    }

    static float Angle(float a) { a %= MathF.Tau; return a > MathF.PI ? a - MathF.Tau : a < -MathF.PI ? a + MathF.Tau : a; }

    /// <summary>--carriages: the cartwright's yard on many seeds.</summary>
    static int CarriageYards(string[] args, int seed)
    {
        CarriageChecks();
        int from = 1, to = 30, bad = failed;
        foreach (var a in args)
            if (a.StartsWith("--seeds=")) { var ab = a["--seeds=".Length..].Split('-'); from = int.Parse(ab[0]); to = int.Parse(ab[^1]); }
            else if (a.StartsWith("--seed=")) from = to = seed;
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            var wrong = CarriageYard.Problems(hf).ToList();
            if (wrong.Count > 0) bad++;
            var y = CarriageYard.Get(hf);
            Console.WriteLine($"seed {sd}: " + (y == null ? "none" : $"({y.At.X:0.0}, {y.At.Z:0.0}) yaw {y.Yaw:0.00}") + (wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : ""));
        }
        Console.WriteLine(bad == 0 ? "every seed has its cartwright" : $"{bad} wrong");
        return bad == 0 ? 0 : 1;
    }
}
