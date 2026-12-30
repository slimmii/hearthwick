// climb_to and glide_to without the game (Scripts/Agents/Model/RockRoute, WingRoute, WingPilot): on many seeds, is there a way from Hearthwick up to every
// summit on the breath there is, and does the wing get from there to the towns? Run with --wayup (--seeds=a-b).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Hearthwick.Agents.Model;
using Hearthwick.Paragliding.Model;
using Hearthwick.World;

static partial class Program
{
    /// <summary>Walks a way in numbers: no stretch of rock longer than a breath, every step one cell on.</summary>
    static string WayWrong(List<RockRoute.Step> way)
    {
        float breath = Cliffs.Stamina;
        for (int i = 1; i < way.Count; i++)
        {
            var (a, b) = (way[i - 1], way[i]);
            float run = (b.At - a.At).Length, dh = b.Y - a.Y;
            if (run > 3f) return $"a hole of {run:0} m";
            if (b.Rock && dh > -0.5f * run) breath -= Cliffs.PerMetre * MathF.Sqrt(run * run + dh * dh);
            if (breath < 0f) return $"out of breath at ({b.At.X:0}, {b.At.Z:0})";
            if (b.Need == 0f) breath = Cliffs.Stamina;
        }
        return null;
    }

    /// <summary>Flies from a leap to a landing in numbers: how far from it the wing comes down, after how long; or what it ran into.</summary>
    static (float Off, float Time, string Hit) Fly(Heightfield hf, WingRoute wings, WingRoute.Leap from, P2 to)
    {
        var need = wings.NeedTo(to);
        var pilot = new WingPilot(hf, wings, need);
        var f = new Glider.Flight { X = from.Out.X, Y = from.OutY, Z = from.Out.Z, Yaw = from.Yaw, Speed = Glider.Trim, Vy = -Glider.TrimSink };
        const float dt = 0.05f;
        for (float t = 0f; t < 1500f; t += dt)
        {
            var (yaw, bar) = pilot.Steer(f.X, f.Y, f.Z, f.Yaw);
            float diff = MathF.IEEERemainder(yaw - f.Yaw, MathF.Tau);
            f.Step(dt, Math.Clamp(diff * 1.8f, -1f, 1f), bar);
            if (WorldLayout.Storm(f.X, f.Z) > 0.5f) return (pilot.Dist(f.X, f.Z), t, "the storm");
            if (RockRoute.Stands(f.X, f.Z) && f.Y - hf.Height(f.X, f.Z) < 26f) return (pilot.Dist(f.X, f.Z), t, "a wall");
            float g = hf.Height(f.X, f.Z), w = hf.WaterAt(f.X, f.Z), floor = float.IsNaN(w) ? g : MathF.Max(g, w);
            if (f.Y > floor + 0.1f) continue;
            return (pilot.Dist(f.X, f.Z), t, null);
        }
        return (pilot.Dist(f.X, f.Z), 1500f, "never came down");
    }

    static int WayUpSeeds(int from, int to, bool loud)
    {
        int bad = 0, ways = 0, flights = 0, legs = 0;
        var offs = new List<float>();
        for (int sd = from; sd <= to; sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            Hearthwick.CableCar.CableLine.Get(hf); Hearthwick.Caves.CaveLayout.Get(hf); Hearthwick.Dwarves.Model.HoldPlan.Get(hf); Hearthwick.Nereids.Model.PalacePlan.Get(hf);
            var sw = Stopwatch.StartNew();
            var map = new CoarseMap(hf);
            var wings = new WingRoute(hf);
            long msMap = sw.ElapsedMilliseconds;
            var home = WorldLayout.Towns[0].Center;
            var wrong = new List<string>();
            var said = new List<string>();
            foreach (var pk in WorldLayout.Peaks)
            {
                sw.Restart();
                var way = new RockRoute(hf, map).Find(home, pk.At, 5f);
                long ms = sw.ElapsedMilliseconds;
                ways++;
                if (way == null) { wrong.Add($"no way up {pk.Name}"); continue; }
                if (WayWrong(way) is string w) wrong.Add($"{pk.Name}: {w}");
                float most = way.Max(s => s.Need);
                said.Add($"{pk.Name} {way[0].Left:0} s, rock {way.Count(s => s.Rock) * 2} m on {most:0} breath ({ms} ms)");
                // off it to every town and station the wing gets to
                sw.Restart();
                var leaps = wings.Leaps(new RockRoute(hf, map).Round(pk.At, 60f));
                long msLeap = sw.ElapsedMilliseconds;
                if (leaps.Count == 0) { wrong.Add($"nowhere to leap off {pk.Name}"); continue; }
                int reached = 0;
                foreach (var t in WorldLayout.Towns)
                {
                    if (wings.LandingBy(t.Center) is not P2 land) { wrong.Add($"no landing by {t.Name}"); continue; }
                    var need = wings.NeedTo(land);
                    int k = leaps.FindIndex(l => l.OutY > need.Height[wings.At(l.Out)]);
                    if (k < 0) continue;
                    reached++; flights++;
                    var (off, time, hit) = Fly(hf, wings, leaps[k], land);
                    offs.Add(off);
                    if (hit != null || off > 18f) wrong.Add($"{pk.Name} to {t.Name}: {hit ?? "down"} {off:0} m off after {time:0} s");
                }
                legs += WorldLayout.Towns.Count;
                said[^1] += $", {leaps.Count} leaps ({msLeap} ms), flies to {reached} of {WorldLayout.Towns.Count} towns";
            }
            if (wrong.Count > 0) bad++;
            if (loud || wrong.Count > 0) Console.WriteLine($"seed {sd} (maps {msMap} ms): {string.Join("; ", said)}" + (wrong.Count > 0 ? "\n   WRONG: " + string.Join("; ", wrong) : ""));
        }
        offs.Sort();
        Console.WriteLine($"{ways} ways up, {flights} flights (of {legs}), down {(offs.Count > 0 ? offs[offs.Count / 2] : 0):0.0} m off by half of them, {(offs.Count > 0 ? offs[^1] : 0):0.0} at worst; " + (bad == 0 ? "all well" : $"{bad} seeds with something wrong"));
        return bad;
    }
}
