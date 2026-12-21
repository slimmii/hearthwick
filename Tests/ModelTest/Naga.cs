// Tidecoil, the nagas' castle under the sea (Scripts/World/WorldLayout.Naga.cs, Scripts/Nagas/Model/NagaPlan.cs): `-- --naga`
// lays it out on 30 seeds (`--seed=N` one, `--seeds=1-8` those) and says what is wrong with it; `--ground=file` writes the
// ground round it, in its own frame (heights over the sea), for the Blender sketch (tools/blender_sketch/nagahold.py).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Hearthwick.Nagas.Model;
using Hearthwick.Runestones.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.World;

static partial class Program
{
    static int NagaMain(string[] args)
    {
        int from = 1, to = 30, bad = 0;
        if (args.Any(a => a.StartsWith("--seed="))) from = to = seed;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
        for (int s = from; s <= to; s++)
        {
            WorldLayout.Build(s);
            var hf = WorldGen.Generate();
            var wrong = NagaProblems(hf, out string report);
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {s}: {report}{(wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : "")}");
        }
        if (args.FirstOrDefault(a => a.StartsWith("--ground=")) is string file && WorldLayout.Naga is NagaHold h)
        {
            // (centred on the apron's middle: its first line says how many samples either way, how far apart, and where the
            // middle is in the castle's frame)
            using var w = new StreamWriter(file[9..]);
            const int n = 105;
            const float mid = NagaHold.ApronMid;
            w.WriteLine($"{n} 2 0 {mid}");
            for (int j = -n; j <= n; j++)
                w.WriteLine(string.Join(' ', Enumerable.Range(-n, 2 * n + 1).Select(i => { var q = h.ToWorld(i * 2f, mid + j * 2f); return WorldGen.BaseHeight(q.X, q.Z).ToString("0.00", CultureInfo.InvariantCulture); })));
        }
        Console.WriteLine(bad == 0 ? "every seed has its castle at sea" : $"{bad} seeds do not");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>What is wrong with the nagas' castle of the world as it is.</summary>
    static List<string> NagaProblems(Heightfield hf, out string report)
    {
        var bad = new List<string>();
        report = WorldLayout.NagaReport;
        if (WorldLayout.Naga is not NagaHold h) { bad.Add("no castle"); return bad; }
        var plan = NagaPlan.Get(hf);
        float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z); }
        // out at sea in its south-east (Emberhold's opposite corner), out of the storm all round it, its grounds out past
        // what the shore's storm covered
        var rock = h.Rock;
        float off = -WorldLayout.CoastDist(rock.X, rock.Z);
        if (off < WorldLayout.NagaOff - 30f) bad.Add($"only {off:0} m off the coast");
        if (rock.X < 300f) bad.Add($"not in the south-east of the sea (x {rock.X:0})");
        foreach (var (lx, lz) in NagaHold.Outline)
        {
            var q = h.ToWorld(lx, lz);
            if (WorldLayout.Storm(q.X, q.Z) > 0f) { bad.Add($"the storm blows over its grounds at ({q.X:0}, {q.Z:0})"); break; }
            if (WorldLayout.EdgeDist(q.X, q.Z) < WorldLayout.StormReachMin + WorldLayout.StormWidth) { bad.Add("too near the world's edge"); break; }
            if (-WorldLayout.CoastDist(q.X, q.Z) < 290f) { bad.Add("its grounds reach in over the deep near the coast"); break; }
        }
        float trench = 0f;
        foreach (var (lx, lz) in NagaHold.Core) { var q = h.ToWorld(lx, lz); trench = MathF.Max(trench, WorldLayout.TrenchAt(q.X, q.Z)); }
        if (trench > 0f) bad.Add("the trench runs through its rock");
        // the court is level, under the gate as well, and under the sea
        float lo = float.MaxValue, hi = float.MinValue;
        // (the paving's edge: the heights are two metres apart, so in front, where the steps begin, it is the paving's)
        for (float z = -NagaHold.CourtDeep + 1.5f; z <= 3f; z += 1f)
            for (float x = -NagaHold.CourtHalf; x <= NagaHold.CourtHalf; x += 1f)
            {
                if (z > -0.5f && MathF.Abs(x) > 7f) continue;
                float g = G(x, z); lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
            }
        if (lo < NagaHold.Ground - 0.05f || hi > NagaHold.Ground + 0.03f) bad.Add($"the court is not level: {lo:0.00} to {hi:0.00}");
        // the steps go down to the apron at an even slope, the avenue lies level on it
        float worst = 0f;
        for (float z = -NagaHold.CourtDeep - 2.5f; z > NagaHold.StairFoot + 1f; z -= 1f)
            foreach (float x in new[] { -NagaHold.StairHalf + 1f, 0f, NagaHold.StairHalf - 1f })
                worst = MathF.Max(worst, MathF.Abs(G(x, z) - (NagaHold.Ground - NagaHold.StairSlope * (-NagaHold.CourtDeep - 1.5f - z))));
        if (worst > 0.35f) bad.Add($"the steps stray {worst:0.00} m from their slope");
        float alo = float.MaxValue, ahi = float.MinValue;
        for (float z = NagaHold.StairFoot - 2f; z >= NagaHold.AvenueEnd; z -= 1f)
            for (float x = -NagaHold.AvenueHalf; x <= NagaHold.AvenueHalf; x += 1f) { float g = G(x, z); alo = MathF.Min(alo, g); ahi = MathF.Max(ahi, g); }
        if (alo < -NagaHold.ApronDepth - 0.3f || ahi > -NagaHold.ApronDepth + 0.3f) bad.Add($"the avenue lies {alo:0.0} to {ahi:0.0} m");
        // the gatehouse is let into rock: over its back, and up either side of it
        float back = float.MaxValue, sides = float.MaxValue;
        // (a tower on its perch there counts as rock)
        float Cover(float x, float z)
        {
            float g = G(x, z);
            foreach (var t in plan.Towers)
                if ((x - t.X) * (x - t.X) + (z - t.Z) * (z - t.Z) < (t.R + NagaHold.PerchRim) * (t.R + NagaHold.PerchRim)) g = MathF.Max(g, t.Top);
            return g;
        }
        for (float x = -11f; x <= 11f; x += 2f) back = MathF.Min(back, Cover(x, NagaHold.HouseDeep + 7f));
        foreach (float x in new[] { -NagaHold.CourtHalf - 8f, NagaHold.CourtHalf + 8f }) sides = MathF.Min(sides, G(x, -2f));
        // (the gatehouse is 28 m tall with its crown: the cliff behind it stands taller)
        if (back < NagaHold.Ground + 23f) bad.Add($"the rock behind the gatehouse is only {back:0} m high");
        if (sides < NagaHold.Ground + 8f) bad.Add($"the rock beside the court is only {sides:0} m high");
        // deep water round the apron (its moat)
        float rim = float.MinValue;
        for (int k = 0; k < 48; k++)
        {
            float a = MathF.Tau * k / 48f;
            float x = MathF.Sin(a) * (NagaHold.ApronR + 30f), z = NagaHold.ApronMid + MathF.Cos(a) * (NagaHold.ApronR + 30f);
            // (but where the reef runs on under the avenue)
            if (MathF.Abs(x) < NagaHold.TongueHalf && z < NagaHold.ApronMid) continue;
            rim = MathF.Max(rim, G(x, z));
        }
        if (rim > -NagaHold.ApronDepth - 6f) bad.Add($"the deep round the apron comes up to {rim:0} m");
        // the towers stand in rock and out of it, and out of the sea; the pillars on the apron
        foreach (var t in plan.Towers)
        {
            float top = float.MinValue, low = float.MaxValue;
            for (int k = 0; k < 24; k++)
            {
                float a = k * MathF.Tau / 24f, g = G(t.X + MathF.Cos(a) * t.R, t.Z + MathF.Sin(a) * t.R);
                top = MathF.Max(top, g); low = MathF.Min(low, g);
            }
            if (t.Foot > low) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) floats {t.Foot - low:0.0} m");
            if (top > t.Top - 2f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) is buried to {t.Top - top:0.0} m under its walk");
            if (top < 3f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) does not stand on a crag out of the sea ({top:0.0})");
            if (top - low > 1.5f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) stands on a slope ({top - low:0} m)");
        }
        foreach (var p in plan.Pillars)
            if (MathF.Abs(p.Y + NagaHold.ApronDepth) > 0.6f) bad.Add($"a pillar at ({p.X:0}, {p.Z:0}) stands {p.Y:0.0} m");
        // lit windows in the rock, over the water and under it
        int over = plan.Windows.Count(w => w.Y > 0f), under = plan.Windows.Count - over;
        if (over < 2 || under < 6) bad.Add($"only {over} windows over the water and {under} under it");
        // nothing laid out along the coast comes near it
        foreach (var p in SeaPlaces.Get(hf)) if (h.Near(p.At.X, p.At.Z, p.Radius + 20f)) bad.Add($"{p.Id} lies in its grounds");
        var routes = SeaRoutes.Get(hf);
        foreach (var r in routes.Routes) if (r.Points.Any(q => h.Near(q.X, q.Z, 10f))) bad.Add($"a {r.Kind} swims through its grounds");
        foreach (var r in routes.Homes) if (h.Near(r.X, r.Z, 10f)) bad.Add($"a {r.Kind} lives in its grounds");
        foreach (var st in RuneStones.Get(hf)) if (h.Near(st.At.X, st.At.Z)) bad.Add($"the rune stone {st.Rune.Id} stands in its grounds");
        foreach (var pod in Sea.Pods(hf)) if (h.Near(pod.At.X, pod.At.Z, pod.Radius)) bad.Add("dolphins live in its grounds");
        report += $"; the court {-NagaHold.Ground:0.0} m down, rock {back:0} m behind, {sides:0} beside, the deep {rim:0} m round it, {plan.Towers.Count} towers {plan.Towers.Min(t => t.Top - t.Foot):0} to {plan.Towers.Max(t => t.Top - t.Foot):0} m, {plan.Pillars.Count} pillars, {over} + {under} windows";
        return bad;
    }
}
