// The weather over the valley and what the clouds are made of (Scripts/Skies/Model). --weather prints the spells of some
// days and how much of each kind there is (--seed=N, --days=N).
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Skies.Model;
using Hearthwick.World;

static partial class Program
{
    static readonly SkyKind[] kinds = Enum.GetValues<SkyKind>();

    static int WeatherMain(string[] args)
    {
        int seed = 1207, days = 8;
        foreach (var a in args)
        {
            if (a.StartsWith("--seed=")) seed = int.Parse(a[7..]);
            if (a.StartsWith("--days=")) days = int.Parse(a[7..]);
        }
        for (int d = 1; d <= days; d++)
            Console.WriteLine($"day {d,2}: " + string.Join("  ", Enumerable.Range(0, 24).Select(h => $"{Weather.At(seed, d, h).Kind.ToString()[..3]}")) + "   spells " + string.Join(", ", Weather.Spells(seed, d).Select(s => $"{s.Hour:0.0} {s.Kind}")));
        var (share, bows) = Shares(Enumerable.Range(1, 30), 60);
        Console.WriteLine("of the hours of 60 days on 30 seeds: " + string.Join(", ", kinds.Select(k => $"{k} {share[k] * 100:0}%")) + $"; a rainbow by day {bows * 100:0.0}%");
        SkyChecks();
        Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed");
        return failed == 0 ? 0 : 1;
    }

    static (Dictionary<SkyKind, float>, float) Shares(IEnumerable<int> seeds, int days)
    {
        var n = kinds.ToDictionary(k => k, _ => 0);
        int all = 0, bows = 0, light = 0;
        foreach (int seed in seeds)
            for (int d = 2; d < days + 2; d++)
                for (float h = 0; h < 24; h += 0.5f)
                {
                    var w = Weather.At(seed, d, h);
                    n[w.Kind]++; all++;
                    if (h is > 7f and < 19f) { light++; if (w.Rainbow > 0.4f) bows++; }
                }
        return (n.ToDictionary(p => p.Key, p => p.Value / (float)all), bows / (float)light);
    }

    static void SkyChecks()
    {
        bool same = true, fair = true, inside = true, closed = true, dries = true;
        float step = 0f;
        foreach (int seed in Enumerable.Range(1, 12).Append(1207))
        {
            for (float h = 9f; h < 19f; h += 0.25f) fair &= Weather.At(seed, 1, h) is { Rain: 0f, Kind: SkyKind.Fair or SkyKind.Sunny };
            var was = Weather.At(seed, 2, 0f);
            float dry = 0f;
            for (int i = 1; i < 24 * 100 * 6; i++)
            {
                float t = i * 0.01f;
                var w = Weather.At(seed, 2 + (int)(t / 24f), t % 24f);
                foreach (float v in new[] { w.Cover, w.Deck, w.Rain, w.Fog, w.Thunder, w.Wet, w.Rainbow }) inside &= v is >= 0f and <= 1f;
                closed &= w.Rain < 0.02f || w.Cover > 0.7f;
                // (0.01 h: half a second of play)
                step = MathF.Max(step, MathF.Max(MathF.Max(MathF.Abs(w.Cover - was.Cover), MathF.Abs(w.Rain - was.Rain)), MathF.Max(MathF.Abs(w.Fog - was.Fog), MathF.Abs(w.Wind - was.Wind) / 2f)));
                dry = w.Rain > 0.01f ? 0f : dry + 0.01f;
                dries &= dry < 3.4f || w.Wet < 0.02f;
                was = w;
            }
            same &= Weather.At(seed, 5, 13.3f) == Weather.At(seed, 5, 13.3f);
        }
        Check(same, "the weather follows from the seed and the clock");
        Check(fair, "a new world begins on a fair day");
        Check(inside, "everything about the weather lies between 0 and 1");
        Check(closed, "rain falls only out of a closed sky");
        Check(step < 0.075f, $"the weather turns gradually, over midnight too ({step:0.000} at most in half a second)");
        Check(dries, "the ground dries after the rain");
        var (share, bows) = Shares(Enumerable.Range(1, 20), 40);
        Check(kinds.All(k => share[k] > 0.015f), "every kind of weather comes: " + string.Join(", ", kinds.Select(k => $"{k} {share[k] * 100:0}%")));
        float wet = share[SkyKind.Drizzle] + share[SkyKind.Rain] + share[SkyKind.Thunder], bright = share[SkyKind.Sunny] + share[SkyKind.Fair];
        Check(wet is > 0.1f and < 0.26f && bright > 0.5f, $"more than half the time the sun shines ({bright * 100:0}%), and it rains now and then ({wet * 100:0}%)");
        Check(bows is > 0.005f and < 0.08f, $"a rainbow is seldom ({bows * 100:0.0}% of the day)");

        // the clouds' noise: every share of the sky as likely as another, and nothing shows where the blocks repeat
        var map = CloudNoise.Map();
        int over = 0, n = CloudNoise.MapSize;
        for (int i = 0; i < n * n; i++) if (map[i * 2] >= 153) over++;
        Check(MathF.Abs(over / (float)(n * n) - 0.4f) < 0.01f, "the clouds' map: a cover of 0.4 is four tenths of the sky");
        float seam = 0f, within = 0f;
        for (int y = 0; y < n; y++) { seam += Math.Abs(map[(y * n) * 2] - map[(y * n + n - 1) * 2]); within += Math.Abs(map[(y * n + 200) * 2] - map[(y * n + 199) * 2]); }
        Check(seam < within * 2.2f + n, $"the clouds' map tiles ({seam / n:0.0} across the seam, {within / n:0.0} within)");
        var shape = CloudNoise.Shape();
        Check(shape.Length == CloudNoise.ShapeSize * CloudNoise.ShapeSize * CloudNoise.ShapeSize && shape.Max() == 255 && shape.Min() == 0 && CloudNoise.Halved(shape, CloudNoise.ShapeSize).Length == shape.Length / 8, "the block of billows");
    }
}
