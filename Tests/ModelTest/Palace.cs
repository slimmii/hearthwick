// Pearlspire, the nereids' palace under the sea (Scripts/World/WorldLayout.Palace.cs, Scripts/Nereids/Model/PalacePlan.cs):
// `-- --nereids` lays it out on 30 seeds (`--seed=N` one, `--seeds=1-8` those) and says what is wrong with it; `--ground=file`
// writes the ground round it, in its own frame (heights over the sea), and `--plan=file` what stands where (PalacePlan, as
// JSON), for the Blender sketch (tools/blender_sketch/nereids.py).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Hearthwick.Nereids.Model;
using Hearthwick.Runestones.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.World;

static partial class Program
{
    static int PalaceMain(string[] args)
    {
        int from = 1, to = 30, bad = 0;
        if (args.Any(a => a.StartsWith("--seed="))) from = to = seed;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
        for (int s = from; s <= to; s++)
        {
            WorldLayout.Build(s);
            var hf = WorldGen.Generate();
            var wrong = PalaceProblems(hf, out string report);
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {s}: {report}{(wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : "")}");
        }
        if (args.FirstOrDefault(a => a.StartsWith("--ground=")) is string file && WorldLayout.Palace is NereidPalace h)
        {
            // (centred on the apron's middle: its first line says how many samples either way, how far apart, and where the
            // middle is in the palace's frame)
            using var w = new StreamWriter(file[9..]);
            const int n = 105;
            const float mid = NereidPalace.ApronMid;
            w.WriteLine($"{n} 2 0 {mid}");
            for (int j = -n; j <= n; j++)
                w.WriteLine(string.Join(' ', Enumerable.Range(-n, 2 * n + 1).Select(i => { var q = h.ToWorld(i * 2f, mid + j * 2f); return WorldGen.BaseHeight(q.X, q.Z).ToString("0.00", CultureInfo.InvariantCulture); })));
        }
        if (args.FirstOrDefault(a => a.StartsWith("--plan=")) is string pfile && WorldLayout.Palace != null && PalacePlan.Current is PalacePlan plan)
        {
            string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            string Row(params float[] v) => "[" + string.Join(", ", v.Select(F)) + "]";
            using var w = new StreamWriter(pfile[7..]);
            w.WriteLine("{");
            w.WriteLine("\"towers\": [" + string.Join(", ", plan.Towers.Select(t => Row(t.X, t.Z, t.R, t.Foot, t.Base, t.Top, t.Tiers))) + "],");
            w.WriteLine("\"walls\": [" + string.Join(", ", plan.Walls.Select(t => Row(t.X0, t.Z0, t.X1, t.Z1, t.Nx, t.Nz, t.Foot, t.Y, t.High))) + "],");
            w.WriteLine("\"temples\": [" + string.Join(", ", PalacePlan.Temples.Select(t => Row(t.X, t.Z, t.HalfL, t.HalfD, t.Y, t.Wall, t.Roof))) + "],");
            w.WriteLine("\"wards\": [" + string.Join(", ", NereidPalace.Wards.Select(t => Row(t.X0, t.X1, t.Z0, t.Z1, t.Y))) + "],");
            w.WriteLine("\"guards\": [" + string.Join(", ", plan.GuardFoot.Select(F)) + "],");
            w.WriteLine("\"statues\": [" + string.Join(", ", plan.Statues.Select(t => Row(t.X, t.Y, t.Z))) + "],");
            w.WriteLine("\"slabs\": [" + string.Join(", ", plan.Slabs.Select(t => Row(t.X, t.Z, t.HalfW, t.HalfD, t.Y, t.Turn))) + "]");
            w.WriteLine("}");
        }
        Console.WriteLine(bad == 0 ? "every seed has its palace at sea" : $"{bad} seeds do not");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>What is wrong with the nereids' palace of the world as it is.</summary>
    static List<string> PalaceProblems(Heightfield hf, out string report)
    {
        var bad = new List<string>();
        report = WorldLayout.PalaceReport;
        if (WorldLayout.Palace is not NereidPalace h) { bad.Add("no palace"); return bad; }
        var plan = PalacePlan.Get(hf);
        float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z); }
        // out at sea in its south-east (Emberhold's opposite corner), out of the storm all round it, its grounds out past
        // what the shore's storm covered
        var rock = h.Rock;
        float off = -WorldLayout.CoastDist(rock.X, rock.Z);
        if (off < WorldLayout.PalaceOff - 30f) bad.Add($"only {off:0} m off the coast");
        if (rock.X < 300f) bad.Add($"not in the south-east of the sea (x {rock.X:0})");
        foreach (var (lx, lz) in NereidPalace.Outline)
        {
            var q = h.ToWorld(lx, lz);
            if (WorldLayout.Storm(q.X, q.Z) > 0f) { bad.Add($"the storm blows over its grounds at ({q.X:0}, {q.Z:0})"); break; }
            if (WorldLayout.EdgeDist(q.X, q.Z) < WorldLayout.StormReachMin + WorldLayout.StormWidth) { bad.Add("too near the world's edge"); break; }
            if (-WorldLayout.CoastDist(q.X, q.Z) < 290f) { bad.Add("its grounds reach in over the deep near the coast"); break; }
        }
        float trench = 0f;
        foreach (var (lx, lz) in NereidPalace.Core) { var q = h.ToWorld(lx, lz); trench = MathF.Max(trench, WorldLayout.TrenchAt(q.X, q.Z)); }
        if (trench > 0f) bad.Add("the trench runs through its rock");
        // the court is level, under the gate as well, and under the sea
        float lo = float.MaxValue, hi = float.MinValue;
        // (the paving's edge: the heights are two metres apart, so in front, where the steps begin, it is the paving's)
        for (float z = -NereidPalace.CourtDeep + 1.5f; z <= 3f; z += 1f)
            for (float x = -NereidPalace.CourtHalf; x <= NereidPalace.CourtHalf; x += 1f)
            {
                if (z > -0.5f && MathF.Abs(x) > 7f) continue;
                float g = G(x, z); lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
            }
        if (lo < NereidPalace.Ground - 0.05f || hi > NereidPalace.Ground + 0.03f) bad.Add($"the court is not level: {lo:0.00} to {hi:0.00}");
        // the steps go down to the apron at an even slope, the avenue lies level on it
        float worst = 0f;
        for (float z = -NereidPalace.CourtDeep - 2.5f; z > NereidPalace.StairFoot + 1f; z -= 1f)
            foreach (float x in new[] { -NereidPalace.StairHalf + 1f, 0f, NereidPalace.StairHalf - 1f })
                worst = MathF.Max(worst, MathF.Abs(G(x, z) - (NereidPalace.Ground - NereidPalace.StairSlope * (-NereidPalace.CourtDeep - 1.5f - z))));
        if (worst > 0.35f) bad.Add($"the steps stray {worst:0.00} m from their slope");
        float alo = float.MaxValue, ahi = float.MinValue;
        for (float z = NereidPalace.StairFoot - 2f; z >= NereidPalace.AvenueEnd; z -= 1f)
            for (float x = -NereidPalace.AvenueHalf; x <= NereidPalace.AvenueHalf; x += 1f) { float g = G(x, z); alo = MathF.Min(alo, g); ahi = MathF.Max(ahi, g); }
        if (alo < -NereidPalace.ApronDepth - 0.3f || ahi > -NereidPalace.ApronDepth + 0.3f) bad.Add($"the avenue lies {alo:0.0} to {ahi:0.0} m");
        // the wards are level, each where no higher one comes over it (the heights are two metres apart)
        float wardOff = 0f;
        foreach (var w in NereidPalace.Wards)
            for (float z = w.Z0 + NereidPalace.Skirt + 1f; z <= w.Z1 - NereidPalace.Skirt - 1f; z += 1f)
                for (float x = w.X0 + NereidPalace.Skirt + 1f; x <= w.X1 - NereidPalace.Skirt - 1f; x += 1f)
                {
                    if (NereidPalace.Wards.Any(o => o.Y > w.Y && o.Inside(x, z) > -3f)) continue;
                    wardOff = MathF.Max(wardOff, MathF.Abs(G(x, z) - w.Y));
                }
        if (wardOff > 0.05f) bad.Add($"a ward strays {wardOff:0.00} m from its level");
        // the walls stand on the ground before them, and are high; the temples on their ward's level, the keep on the high
        // ward's
        int floating = 0;
        foreach (var w in plan.Walls)
            for (int j = 0; j <= 4; j++)
            {
                float t = j / 4f, x = w.X0 + (w.X1 - w.X0) * t + w.Nx * 0.4f, z = w.Z0 + (w.Z1 - w.Z0) * t + w.Nz * 0.4f;
                if (G(x, z) < w.Foot) { floating++; break; }
            }
        if (floating > 0) bad.Add($"{floating} stretches of wall float over the ground before them");
        int front = plan.Walls.Count(w => w.Nz < 0f && w.Y == NereidPalace.LowWard);
        if (front < 8) bad.Add($"only {front} stretches of wall before the low wards");
        float tallest = plan.Walls.Count == 0 ? 0f : plan.Walls.Max(w => w.Y - w.Foot);
        foreach (var a in PalacePlan.Temples)
        {
            float lo2 = float.MaxValue, hi2 = float.MinValue;
            for (float z = a.Z - a.HalfD; z <= a.Z + a.HalfD; z += 1f)
                for (float x = a.X - a.HalfL; x <= a.X + a.HalfL; x += 1f) { float g = G(x, z); lo2 = MathF.Min(lo2, g); hi2 = MathF.Max(hi2, g); }
            if (lo2 < a.Y - 0.4f || hi2 > a.Y + 0.05f) bad.Add($"the temple at ({a.X:0}, {a.Z:0}) stands on ground {lo2:0.0} to {hi2:0.0}, not {a.Y:0}");
        }
        float keepOff = 0f;
        const float kr = PalacePlan.KeepR;
        for (float x = -kr; x <= kr; x += 1f)
            for (float z = -kr; z <= kr; z += 1f)
            {
                // (it stands against the cliff at the back of the ward: that may rise against its back)
                if (x * x + z * z > kr * kr) continue;
                float g = G(x, PalacePlan.TridentZ + z) - NereidPalace.HighWard;
                keepOff = MathF.Max(keepOff, z > kr * 0.3f ? -g : MathF.Abs(g));
            }
        if (keepOff > 0.05f) bad.Add($"the keep stands on ground {keepOff:0.00} m off the high ward's level");
        // the trident's crossbar and prongs stand clear of the rock
        float underBar = float.MaxValue;
        for (float x = -PalacePlan.CrossHalf - 3f; x <= PalacePlan.CrossHalf + 3f; x += 1f)
            for (float z = -6f; z <= 6f; z += 1f) underBar = MathF.Min(underBar, PalacePlan.Cross - G(x, PalacePlan.TridentZ + z));
        if (underBar < 6f) bad.Add($"the rock comes up to {underBar:0} m under the trident's crossbar");
        // the queens' rocks and their tails lie on the ground: on the high ward, and out on the ledges beside it (what falls away
        // under them would show them floating)
        float hang = 0f; string hw = "";
        foreach (int s in new[] { -1, 1 })
            foreach (var (cx, cz, r) in new[] { (PalacePlan.QueenX, PalacePlan.QueenZ, 10f), (NereidPalace.LedgeX, NereidPalace.LedgeZ, 8f), (43f, 45f, 4f) })
                for (float x = -r; x <= r; x += 1f)
                    for (float z = -r; z <= r; z += 1f)
                        if (x * x + z * z <= r * r && PalacePlan.QueenFoot - G(s * (cx + x), cz + z) is var gap && gap > hang) { hang = gap; hw = $" (at {s * (cx + x):0}, {cz + z:0})"; }
        if (hang > 0.4f) bad.Add($"a queen hangs {hang:0.0} m over the ground{hw}");
        // the sea gate: its piers' feet deep in the reef, not so its bearers' gowns; the arch over the sea, room for a boat between them
        float pier = float.MaxValue, gown = float.MinValue;
        foreach (int s in new[] { -1, 1 })
            for (int k = 0; k < 24; k++)
            {
                float a = MathF.Tau * k / 24f, g = G(s * PalacePlan.ColX + MathF.Cos(a) * PalacePlan.PierR, PalacePlan.ColZ + MathF.Sin(a) * PalacePlan.PierR);
                pier = MathF.Min(pier, g - PalacePlan.PierDeep); gown = MathF.Max(gown, g);
            }
        if (pier < 0.5f) bad.Add($"a pier of the sea gate ends {0.5f - pier:0.0} m over the reef");
        if (gown > -20f) bad.Add($"the reef comes up to {gown:0} m round a pier of the sea gate");
        float crown = PalacePlan.Arch.Max(q => q.Y), under = PalacePlan.Arch.Where(q => MathF.Abs(q.X) < 12f).Min(q => q.Y) - 3f, between = 2f * (PalacePlan.ColX - 0.35f * PalacePlan.ColSize), shoal = float.MinValue;
        if (under < 12f) bad.Add($"the arch leaves only {under:0} m under it");
        for (float x = -12f; x <= 12f; x += 2f) for (float z = -20f; z <= 20f; z += 2f) shoal = MathF.Max(shoal, G(x, PalacePlan.ColZ + z));
        if (between < 16f || shoal > -4f) bad.Add($"one cannot row through the sea gate ({between:0} m wide, {-shoal:0} m deep)");
        if (MathF.Abs(PalacePlan.PourFoot.X - NereidPalace.PoolX) + MathF.Abs(PalacePlan.PourFoot.Z - NereidPalace.PoolZ) > 1f) bad.Add($"the pools are not where the cascades fall: ({PalacePlan.PourFoot.X:0.0}, {PalacePlan.PourFoot.Z:0.0})");
        // the cascades fall into open water, past the towers and the rock
        float splash = float.MinValue;
        foreach (int s in new[] { -1, 1 })
            for (int k = 0; k <= 10; k++)
            {
                float t = PalacePlan.PourTime * k / 10f, x = PalacePlan.PourAt.X + PalacePlan.PourWay.X * PalacePlan.PourSpeed * t, z = PalacePlan.PourAt.Z + PalacePlan.PourWay.Z * PalacePlan.PourSpeed * t, y = PalacePlan.PourAt.Y - 0.5f * PalacePlan.Gravity * t * t;
                foreach (float o in new[] { -0.5f, 0f, 0.5f })
                {
                    float px = x - PalacePlan.PourWay.Z * o * PalacePlan.PourWidth, pz = z + PalacePlan.PourWay.X * o * PalacePlan.PourWidth, g = G(s * px, pz);
                    if (g > y - 0.5f && k < 10) bad.Add($"the cascade falls on rock at ({s * px:0}, {pz:0})");
                    if (k == 10) splash = MathF.Max(splash, g);
                    foreach (var w in plan.Towers) if ((w.X - s * px) * (w.X - s * px) + (w.Z - pz) * (w.Z - pz) < w.R * w.R * 1.1f && y < w.Top) bad.Add($"the cascade falls on the tower at ({w.X:0}, {w.Z:0})");
                }
            }
        if (splash > -3f) bad.Add($"the cascade falls into {-splash:0.0} m of water");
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
            float x = MathF.Sin(a) * (NereidPalace.ApronR + 30f), z = NereidPalace.ApronMid + MathF.Cos(a) * (NereidPalace.ApronR + 30f);
            // (before it: not where the reef runs on under the avenue, nor where the island and its arms rise out of the deep)
            if (MathF.Abs(x) < NereidPalace.TongueHalf || z > NereidPalace.ApronMid - 30f) continue;
            rim = MathF.Max(rim, G(x, z));
        }
        if (rim > -NereidPalace.ApronDepth - 6f) bad.Add($"the deep round the apron comes up to {rim:0} m");
        // the towers stand on the ground (not floating, not buried), the high ward's far out of the sea; the guardians'
        // bastions on the reef; the statues on it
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
            if (top > t.Base + 3f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) is buried to its windows");
        }
        if (plan.Towers.Count(t => t.Top > 15f) < 2) bad.Add("no two towers stand high out of the sea");
        for (int i = 0; i < 2; i++)
        {
            float g = G(i == 0 ? -PalacePlan.GuardX : PalacePlan.GuardX, PalacePlan.GuardZ);
            if (g > PalacePlan.GuardY - 0.5f || g < plan.GuardFoot[i]) bad.Add($"a guardian's bastion stands on ground {g:0.0} m up, its foot at {plan.GuardFoot[i]:0.0}");
        }
        foreach (var p in plan.Statues)
            if (MathF.Abs(p.Y + NereidPalace.ApronDepth) > 0.6f) bad.Add($"a statue at ({p.X:0}, {p.Z:0}) stands {p.Y:0.0} m");
        // nothing laid out along the coast comes near it
        foreach (var p in SeaPlaces.Get(hf)) if (h.Near(p.At.X, p.At.Z, p.Radius + 20f)) bad.Add($"{p.Id} lies in its grounds");
        var routes = SeaRoutes.Get(hf);
        foreach (var r in routes.Routes) if (r.Points.Any(q => h.Near(q.X, q.Z, 10f))) bad.Add($"a {r.Kind} swims through its grounds");
        foreach (var r in routes.Homes) if (h.Near(r.X, r.Z, 10f)) bad.Add($"a {r.Kind} lives in its grounds");
        foreach (var st in RuneStones.Get(hf)) if (h.Near(st.At.X, st.At.Z)) bad.Add($"the rune stone {st.Rune.Id} stands in its grounds");
        foreach (var pod in Sea.Pods(hf)) if (h.Near(pod.At.X, pod.At.Z, pod.Radius)) bad.Add("dolphins live in its grounds");
        report += $"; the court {-NereidPalace.Ground:0.0} m down, the island {island:0} m up, the deep {rim:0} m round it, {plan.Walls.Count} stretches of wall up to {tallest:0} m, {plan.Towers.Count} towers {plan.Towers.Min(t => t.Top - t.Foot):0} to {plan.Towers.Max(t => t.Top - t.Foot):0} m, the sea gate's crown {crown:0} m up, {under:0} m under it, its piers {pier:0} m in the reef, {underBar:0} m under the trident's crossbar, the cascades into {-splash:0} m of water, {plan.Statues.Count} statues";
        return bad;
    }
}
