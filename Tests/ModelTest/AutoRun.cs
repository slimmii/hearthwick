// Running along the roads by oneself (Scripts/Player/Model/RoadNet.cs, RoadRoute.cs): from every road, both ways, a runner and a
// galloping horse follow the way they are given (as Player/AutoRunFeature.cs has them do it) and stay on the road, off the wells
// and the statue, over the bridges' middles, into the road that goes on at the end of theirs, and to the left or the right where they say so.
//   --autorun   on the first 30 seeds (or --seed=N, --seeds=a-b)
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Player.Model;
using Hearthwick.World;

static partial class Program
{
    static int AutoRunMain(string[] args)
    {
        int from = 1, to = 30;
        if (args.Any(a => a.StartsWith("--seed="))) from = to = seed;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string r) { var v = r[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[1]); }
        int bad = 0;
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var (wrong, said) = AutoRunProblems(WorldGen.Generate());
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {sd}: {said}" + (wrong.Count > 0 ? "\n   WRONG " + string.Join("\n   WRONG ", wrong) : ""));
        }
        Console.WriteLine(bad == 0 ? "every road is followed" : $"{bad} seeds are wrong");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>One who goes by themselves: on foot at once the way they want, a horse turning as fast as it can (Horses/Horse.cs).</summary>
    sealed class Runner
    {
        public P2 At; public float Yaw, Speed; public bool Horse;
        public P2 Dir => new(-MathF.Sin(Yaw), -MathF.Cos(Yaw));

        public void Go(RoadRoute way, float dt)
        {
            float top = Horse ? 14f : 8.2f;
            var to = way.Target(AutoPace.Look(Horse, Speed)) - At;
            float diff = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Yaw, MathF.Tau);
            float want = Horse ? AutoPace.Horse(way, top, diff) : top;
            Speed += Math.Clamp(want - Speed, -8f * dt, 8f * dt);
            Yaw += Horse ? AutoPace.Rein(diff, Speed / 14f) * dt : diff * (1f - MathF.Exp(-14f * dt));
            At += (Horse ? Dir : to.Normalized) * (Speed * dt);
        }
    }

    static (List<string> Wrong, string Said) AutoRunProblems(Heightfield hf)
    {
        var wrong = new List<string>();
        var net = new RoadNet(hf);
        var bridges = Bridges.All(hf);
        float far = 0f, slowest = float.MaxValue; int turns = 0, ends = 0; double metres = 0, secs = 0;
        foreach (bool horse in new[] { false, true })
            for (int i = 0; i < net.Lines.Count; i++)
                foreach (int dir in new[] { 1, -1 })
                    foreach (int side in new[] { 0, -1, 1 })
                    {
                        var l = net.Lines[i];
                        float s0 = dir > 0 ? 0.5f : l.Length - 0.5f;   // (not from inside a well)
                        while (net.Round.Any(o => (o.At - l.At(s0)).Length < o.Keep)) s0 += dir;
                        var d0 = l.Dir(s0, dir);
                        var me = new Runner { At = l.At(s0), Yaw = MathF.Atan2(-d0.X, -d0.Z), Horse = horse };
                        string who = $"{(horse ? "horse" : "runner")} on {l.Road.Name} from ({me.At.X:0}, {me.At.Z:0}){(side == 0 ? "" : side < 0 ? " turning left" : " turning right")}";
                        var way = RoadRoute.From(net, me.At, me.Dir);
                        if (way == null) { wrong.Add($"{who}: no way"); continue; }
                        const float dt = 1f / 60f;
                        bool told = side == 0; string into = null; float at = 0f, gone = 0f, still = 0f;
                        for (at = 0f; at < 150f; at += dt)
                        {
                            if (!way.Follow(me.At)) { wrong.Add($"{who}: astray at ({me.At.X:0}, {me.At.Z:0})"); break; }
                            if (way.Left < 1.5f) { ends++; break; }
                            if (!told && way.Next(side, horse ? 40f : 17f) is { } f && RoadRoute.Choice(f, side) is { } to)
                            {
                                into = way.Name(to); told = true;
                                if (!way.Take(f, side)) wrong.Add($"{who}: does not turn into {into}");
                                turns++;
                            }
                            var was = me.At;
                            me.Go(way, dt);
                            gone += (me.At - was).Length;
                            still = me.Speed < 1.5f ? still + dt : 0f;
                            if (still > 2f) { wrong.Add($"{who}: gets no further at ({me.At.X:0}, {me.At.Z:0})"); break; }
                            float off = WorldLayout.RoadEdgeDist(me.At);
                            bool crossing = net.Round.Any(o => (o.At - me.At).Length < 8f);
                            // (over the water on a deck of this road, between its rails; about its ends the deck may leave the road's middle)
                            var near = bridges.Where(b => WorldLayout.SegDist(me.At, b.A, b.B, out _) < 12f).ToList();
                            if (near.Count > 0)
                            {
                                if (WorldLayout.RiverEdgeDist(me.At) < 0.5f && !near.Any(b =>
                                    { var u = (b.B - b.A).Normalized; var q = me.At - b.A; return q.Dot(u) > 0f && q.Dot(u) < (b.B - b.A).Length && MathF.Abs(q.Dot(u.Right)) < b.Road.Width * 0.5f - (horse ? 0.6f : 0.4f); }))
                                { wrong.Add($"{who}: off the bridge at ({me.At.X:0}, {me.At.Z:0})"); break; }
                            }
                            else if (!crossing) far = MathF.Max(far, off);
                            if (!crossing && near.Count == 0 && off > (horse ? 2.5f : 1.2f)) { wrong.Add($"{who}: {off:0.0} m beside the road at ({me.At.X:0}, {me.At.Z:0})"); break; }
                            foreach (var (o, _, size) in net.Round)
                                if ((me.At - o).Length < size + (horse ? 0.9f : 0.35f)) { wrong.Add($"{who}: into what stands at ({o.X:0}, {o.Z:0}), {(me.At - o).Length:0.0} m"); at = 1e6f; break; }
                            if (horse && at is > 4f and < 1e5f) slowest = MathF.Min(slowest, me.Speed);
                        }
                        metres += gone; if (at < 1e5f) secs += at;
                    }
        return (wrong, $"{net.Lines.Count} roads, {net.Lines.Sum(l => l.Joins.Count) / 2} places where they meet, {metres / 1000:0} km gone, {turns} turns taken, {ends} came to an end, at most {far:0.0} m beside the road, a horse never slower than {slowest:0.0} m/s");
    }

    static void AutoRunChecks()
    {
        var hf = WorldGen.Generate();
        var (wrong, _) = AutoRunProblems(hf);
        Check(wrong.Count == 0, "the roads are followed: " + string.Join("; ", wrong.Take(5)));
        var net = new RoadNet(hf);
        // from the King's Road into the road that goes on where it ends
        var king = net.Lines[0];
        var way = RoadRoute.From(net, king.At(king.Length - 30f), king.Dir(king.Length - 30f, 1));
        Check(way != null && way.Road.Name == "King's Road", "on the King's Road");
        if (way != null)
        {
            for (int i = 0; i < 60; i++) way.Follow(way.Target(1f));
            Check(way.Road.Name != "King's Road" && way.Left > 40f, $"on into the next road at its end ({way.Road.Name})");
        }
        Check(RoadRoute.From(net, new P2(-60f, 0f), new P2(0f, -1f)) == null, "whoever looks across the road runs across it");
        Check(RoadRoute.From(net, new P2(-60f, 9f), new P2(1f, 0f)) == null, "beside the road there is none to follow");
        // the lane off the King's Road at the plaza
        way = RoadRoute.From(net, new P2(-25f, 0f), new P2(1f, 0f));
        var fork = way?.Next(-1, 30f);
        Check(fork?.Left is { } left && way.Name(left) == "Mill Lane" && fork.Right is { } right && way.Name(right) == "Meadow Lane" && fork.Taken == 0, "Mill Lane to the left at the plaza, Meadow Lane to the right");
        if (fork != null)
        {
            Check(way.Take(fork, -1) && way.Target(60f).Z < -20f, "left goes up Mill Lane");
            Check(way.Next(-1, 30f) == fork && RoadRoute.Choice(fork, -1) == null && way.Take(fork, 1) && MathF.Abs(way.Target(60f).Z) < 5f && way.Target(60f).X > 20f, "and right after all goes straight on again" );
        }
    }
}
