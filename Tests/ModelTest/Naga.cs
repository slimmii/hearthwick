// Tidecoil, the nagas' castle under the sea (Scripts/World/WorldLayout.Naga.cs, Scripts/Nagas/Model/NagaPlan.cs): `-- --naga`
// lays it out on 30 seeds (`--seed=N` one, `--seeds=1-8` those) and says what is wrong with it; `--ground=file` writes the
// ground round it, in its own frame (heights over the sea), and `--plan=file` what stands where (NagaPlan, as JSON), for
// the Blender sketch (tools/blender_sketch/nagahold.py).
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
        if (args.FirstOrDefault(a => a.StartsWith("--plan=")) is string pfile && WorldLayout.Naga != null && NagaPlan.Current is NagaPlan plan)
        {
            string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            string Row(params float[] v) => "[" + string.Join(", ", v.Select(F)) + "]";
            using var w = new StreamWriter(pfile[7..]);
            w.WriteLine("{");
            w.WriteLine("\"towers\": [" + string.Join(", ", plan.Towers.Select(t => Row(t.X, t.Z, t.R, t.Foot, t.Base, t.Top, t.Tiers))) + "],");
            w.WriteLine("\"walls\": [" + string.Join(", ", plan.Walls.Select(t => Row(t.X0, t.Z0, t.X1, t.Z1, t.Nx, t.Nz, t.Foot, t.Y, t.High))) + "],");
            w.WriteLine("\"shrines\": [" + string.Join(", ", NagaPlan.Shrines.Select(t => Row(t.X, t.Z, t.HalfL, t.HalfD, t.Y, t.Wall, t.Roof))) + "],");
            w.WriteLine("\"wards\": [" + string.Join(", ", NagaHold.Wards.Select(t => Row(t.X0, t.X1, t.Z0, t.Z1, t.Y))) + "],");
            w.WriteLine("\"guards\": [" + string.Join(", ", plan.GuardFoot.Select(F)) + "],");
            w.WriteLine("\"cobras\": [" + string.Join(", ", plan.Cobras.Select(t => Row(t.X, t.Y, t.Z))) + "],");
            w.WriteLine("\"slabs\": [" + string.Join(", ", plan.Slabs.Select(t => Row(t.X, t.Z, t.HalfW, t.HalfD, t.Y, t.Turn))) + "]");
            w.WriteLine("}");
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
        // the wards are level, each where no higher one comes over it (the heights are two metres apart)
        float wardOff = 0f;
        foreach (var w in NagaHold.Wards)
            for (float z = w.Z0 + NagaHold.Skirt + 1f; z <= w.Z1 - NagaHold.Skirt - 1f; z += 1f)
                for (float x = w.X0 + NagaHold.Skirt + 1f; x <= w.X1 - NagaHold.Skirt - 1f; x += 1f)
                {
                    if (NagaHold.Wards.Any(o => o.Y > w.Y && o.Inside(x, z) > -3f)) continue;
                    wardOff = MathF.Max(wardOff, MathF.Abs(G(x, z) - w.Y));
                }
        if (wardOff > 0.05f) bad.Add($"a ward strays {wardOff:0.00} m from its level");
        // the walls stand on the ground before them, and are high; the shrines on their ward's level, the great tower on the
        // high ward's
        int floating = 0;
        foreach (var w in plan.Walls)
            for (int j = 0; j <= 4; j++)
            {
                float t = j / 4f, x = w.X0 + (w.X1 - w.X0) * t + w.Nx * 0.4f, z = w.Z0 + (w.Z1 - w.Z0) * t + w.Nz * 0.4f;
                if (G(x, z) < w.Foot) { floating++; break; }
            }
        if (floating > 0) bad.Add($"{floating} stretches of wall float over the ground before them");
        int front = plan.Walls.Count(w => w.Nz < 0f && w.Y == NagaHold.LowWard);
        if (front < 8) bad.Add($"only {front} stretches of wall before the low wards");
        float tallest = plan.Walls.Count == 0 ? 0f : plan.Walls.Max(w => w.Y - w.Foot);
        foreach (var a in NagaPlan.Shrines)
        {
            float lo2 = float.MaxValue, hi2 = float.MinValue;
            for (float z = a.Z - a.HalfD; z <= a.Z + a.HalfD; z += 1f)
                for (float x = a.X - a.HalfL; x <= a.X + a.HalfL; x += 1f) { float g = G(x, z); lo2 = MathF.Min(lo2, g); hi2 = MathF.Max(hi2, g); }
            if (lo2 < a.Y - 0.4f || hi2 > a.Y + 0.05f) bad.Add($"the shrine at ({a.X:0}, {a.Z:0}) stands on ground {lo2:0.0} to {hi2:0.0}, not {a.Y:0}");
        }
        float greatOff = 0f, gr = NagaPlan.Great.R;
        for (float x = -gr; x <= gr; x += 1f)
            for (float z = -gr; z <= gr; z += 1f)
            {
                // (the cliff may come up a little against its back)
                if (x * x + z * z > gr * gr) continue;
                float g = G(x, NagaPlan.Great.Z + z) - NagaHold.HighWard;
                greatOff = MathF.Max(greatOff, z > gr * 0.5f ? MathF.Max(-g, g - 4f) : MathF.Abs(g));
            }
        if (greatOff > 0.05f) bad.Add($"the great tower stands on ground {greatOff:0.00} m off the high ward's level");
        // the great serpent: every run of her goes down into the ground at its ends (the last one's into the necks), the tail,
        // the hump, the arch and the coils stand out of the sea, one rows and swims under the arch, her neck comes up out of
        // the rock and the hood stands clear of it
        for (int i = 0; i < GreatSerpent.Runs.Length; i++)
        {
            var run = GreatSerpent.Runs[i];
            string what = new[] { "tail", "hump", "arch", "coils" }[i];
            foreach (var e in i == GreatSerpent.Tail ? new[] { run[^1] } : i == GreatSerpent.Coils ? new[] { run[0] } : new[] { run[0], run[^1] })
                if (e.At.Y + e.R > G(e.At.X, e.At.Z)) bad.Add($"the serpent's {what} ends {e.At.Y + e.R - G(e.At.X, e.At.Z):0.0} m over the ground");
            if (run.Max(s => s.At.Y + s.R) < 3f) bad.Add($"the serpent's {what} does not come out of the sea");
        }
        foreach (var s in GreatSerpent.Runs[GreatSerpent.Arch])
            if (MathF.Abs(s.At.X) < 8f && s.At.Y - s.R < 5f) { bad.Add("one cannot row under the serpent's arch"); break; }
        float overNeck = float.MinValue, underHood = float.MaxValue;
        for (float x = -3f; x <= 3f; x += 1f) for (float z = 60f; z <= 66f; z += 1f) overNeck = MathF.Max(overNeck, G(x, z));
        if (overNeck > GreatSerpent.HoodY + 1f) bad.Add($"the rock buries the serpent's neck ({overNeck:0} m)");
        for (float a = -3.3f; a <= 3.3f; a += 0.3f)
            for (float l = 14f; l <= 30f; l += 4f) { var q = GreatSerpent.Hood(a * GreatSerpent.Spread, l); underHood = MathF.Min(underHood, q.Y - G(q.X, q.Z)); }
        if (underHood < -3f) bad.Add($"the rock stands {-underHood:0} m into the serpent's hood");
        // the island stands out of the sea
        float island = float.MinValue;
        for (float z = 30f; z <= 90f; z += 2f)
            for (float x = -40f; x <= 40f; x += 2f) island = MathF.Max(island, G(x, z));
        if (island < 8f) bad.Add($"the island stands only {island:0.0} m out of the sea");
        // deep water before the apron (its moat)
        float rim = float.MinValue;
        for (int k = 0; k < 48; k++)
        {
            float a = MathF.Tau * k / 48f;
            float x = MathF.Sin(a) * (NagaHold.ApronR + 30f), z = NagaHold.ApronMid + MathF.Cos(a) * (NagaHold.ApronR + 30f);
            // (before it: not where the reef runs on under the avenue, nor where the island and its arms rise out of the deep)
            if (MathF.Abs(x) < NagaHold.TongueHalf || z > NagaHold.ApronMid - 30f) continue;
            rim = MathF.Max(rim, G(x, z));
        }
        if (rim > -NagaHold.ApronDepth - 6f) bad.Add($"the deep round the apron comes up to {rim:0} m");
        // the towers stand on the ground (not floating, not buried), the high ward's far out of the sea; the guardians'
        // bastions on the reef; the cobras on it
        for (int i = 0; i < plan.Towers.Count; i++)
        {
            var t = plan.Towers[i];
            float top = float.MinValue, low = float.MaxValue;
            for (int k = 0; k < 24; k++)
            {
                float a = k * MathF.Tau / 24f, g = G(t.X + MathF.Cos(a) * t.R, t.Z + MathF.Sin(a) * t.R);
                top = MathF.Max(top, g); low = MathF.Min(low, g);
            }
            if (t.Foot > low) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) floats {t.Foot - low:0.0} m");
            if (top > t.Body + 1f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) is buried to its tiers");
        }
        if (plan.Towers.Count(t => t.Top > 15f) < 2) bad.Add("no two towers stand high out of the sea");
        for (int i = 0; i < 2; i++)
        {
            float g = G(i == 0 ? -NagaPlan.GuardX : NagaPlan.GuardX, NagaPlan.GuardZ);
            if (g > NagaPlan.GuardY - 0.5f || g < plan.GuardFoot[i]) bad.Add($"a guardian's bastion stands on ground {g:0.0} m up, its foot at {plan.GuardFoot[i]:0.0}");
        }
        foreach (var p in plan.Cobras)
            if (MathF.Abs(p.Y + NagaHold.ApronDepth) > 0.6f) bad.Add($"a cobra at ({p.X:0}, {p.Z:0}) stands {p.Y:0.0} m");
        // nothing laid out along the coast comes near it
        foreach (var p in SeaPlaces.Get(hf)) if (h.Near(p.At.X, p.At.Z, p.Radius + 20f)) bad.Add($"{p.Id} lies in its grounds");
        var routes = SeaRoutes.Get(hf);
        foreach (var r in routes.Routes) if (r.Points.Any(q => h.Near(q.X, q.Z, 10f))) bad.Add($"a {r.Kind} swims through its grounds");
        foreach (var r in routes.Homes) if (h.Near(r.X, r.Z, 10f)) bad.Add($"a {r.Kind} lives in its grounds");
        foreach (var st in RuneStones.Get(hf)) if (h.Near(st.At.X, st.At.Z)) bad.Add($"the rune stone {st.Rune.Id} stands in its grounds");
        foreach (var pod in Sea.Pods(hf)) if (h.Near(pod.At.X, pod.At.Z, pod.Radius)) bad.Add("dolphins live in its grounds");
        report += $"; the court {-NagaHold.Ground:0.0} m down, the island {island:0} m up, the deep {rim:0} m round it, {plan.Walls.Count} stretches of wall up to {tallest:0} m, {plan.Towers.Count} towers {plan.Towers.Min(t => t.Top - t.Foot):0} to {plan.Towers.Max(t => t.Top - t.Foot):0} m, rock {overNeck:0} m up at the serpent's neck, {underHood:0} m under her hood, {plan.Cobras.Count} cobras";
        return bad;
    }
}
