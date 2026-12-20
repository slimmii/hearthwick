// The dwarves' hold (Scripts/World/WorldLayout.Hold.cs, Scripts/Dwarves/Model/HoldPlan.cs): `-- --hold` lays it out on 30
// seeds (`--seed=N` one, `--seeds=1-8` those: several at once are quicker) and says what is wrong with it; `--ground=file`
// writes the ground round it, in its own frame, for the Blender sketch (tools/blender_sketch/dwarfhold.py).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Hearthwick.CableCar;
using Hearthwick.Caves;
using Hearthwick.Dwarves.Model;
using Hearthwick.Runestones.Model;
using Hearthwick.Trade.Model;
using Hearthwick.World;

static partial class Program
{
    static int HoldMain(string[] args)
    {
        int from = 1, to = 30, bad = 0;
        if (args.Any(a => a.StartsWith("--seed="))) from = to = seed;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
        for (int s = from; s <= to; s++)
        {
            WorldLayout.Build(s);
            var hf = WorldGen.Generate();
            var wrong = HoldProblems(hf, Cliffs.Explore(hf), out string report);
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {s}: {report}{(wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong) : "")}");
        }
        if (args.FirstOrDefault(a => a.StartsWith("--ground=")) is string file && WorldLayout.Hold is DwarfHold h)
        {
            using var w = new StreamWriter(file[9..]);
            const int n = 110;
            w.WriteLine($"{n} 2");
            for (int j = -n; j <= n; j++)
                w.WriteLine(string.Join(' ', Enumerable.Range(-n, 2 * n + 1).Select(i => { var q = h.ToWorld(i * 2f, j * 2f); return (WorldGen.BaseHeight(q.X, q.Z) - h.Ground).ToString("0.00", CultureInfo.InvariantCulture); })));
        }
        Console.WriteLine(bad == 0 ? "every seed has its hold" : $"{bad} seeds do not");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>What is wrong with the hold of the world as it is (walk: Cliffs.Explore of it).</summary>
    static List<string> HoldProblems(Heightfield hf, Cliffs.Reach walk, out string report)
    {
        var bad = new List<string>();
        report = WorldLayout.HoldReport;
        if (WorldLayout.Hold is not DwarfHold h) { bad.Add("no hold"); return bad; }
        var plan = HoldPlan.Get(hf);
        float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z) - h.Ground; }
        P2 W(float x, float z) => h.ToWorld(x, z);
        // in the north-west, out of the storm, dry, off whatever the seed laid out
        if (h.At.X > -300f || h.At.Z > -650f) bad.Add($"not in the north-west: ({h.At.X:0}, {h.At.Z:0})");
        foreach (var (x, z) in new[] { (0f, 0f), (-14f, -26f), (14f, -26f), (0f, -HoldPlan.WayOut), (-66f, 12f), (52f, 14f), (0f, 30f) })
        {
            var q = W(x, z);
            if (WorldLayout.Storm(q.X, q.Z) > 0.35f || z <= 0f && WorldLayout.Storm(q.X, q.Z) > 0f) bad.Add($"the storm blows at ({x:0}, {z:0})");
            if (!float.IsNaN(hf.WaterAt(q.X, q.Z))) bad.Add($"water at ({x:0}, {z:0})");
        }
        foreach (var t in WorldLayout.Towns) if ((t.Center - h.At).Length < t.Radius + 60f) bad.Add($"{t.Name} is {(t.Center - h.At).Length:0} m off");
        // the court is level, under the gate as well, and walked to from the valley, all the way up
        float lo = 0f, hi = 0f;
        for (float z = -DwarfHold.CourtDeep; z <= 3f; z += 1f)
            for (float x = -14.5f; x <= 14.5f; x += 1f)
            {
                if (z > -0.5f && MathF.Abs(x) > 7f) continue;
                float g = G(x, z); lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
            }
        if (lo < -0.05f || hi > 0.03f) bad.Add($"the court is not level: {lo:0.00} to {hi:0.00}");
        float steepest = 0f;
        for (float z = 0f; z >= -HoldPlan.WayOut - 10f; z -= 1f)
        {
            var q = W(0f, z);
            if (!walk.WalkedTo(q.X, q.Z)) { bad.Add($"not walked to {-z:0} m before the gate"); break; }
            steepest = MathF.Max(steepest, Cliffs.Angle(hf, q.X, q.Z));
        }
        if (steepest > 37f) bad.Add($"the way up is {steepest:0} degrees steep");
        // the gatehouse is let into rock: over its back, and up either side of it
        float back = float.MaxValue, sides = float.MaxValue;
        for (float x = -12f; x <= 12f; x += 2f) back = MathF.Min(back, G(x, 17f));
        foreach (float x in new[] { -15.5f, 15.5f }) sides = MathF.Min(sides, G(x, 13f));
        if (back < 12f) bad.Add($"the rock behind the gatehouse is only {back:0} m high");
        if (sides < 5f) bad.Add($"the rock beside the gatehouse is only {sides:0} m high");
        // the towers stand in rock and out of it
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
            if (t.Top - low > 75f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) is {t.Top - low:0} m tall");
            if (top < 5f) bad.Add($"the tower at ({t.X:0}, {t.Z:0}) does not stand on a crag");
        }
        // nothing else is put down there
        if (CableLine.Get(hf) is CableLine line)
        {
            foreach (var (c, r) in line.Footprints().Concat(line.Clearings())) if (h.Near(c.X, c.Z, r - 10f)) bad.Add($"the cable car has a footprint at ({c.X:0}, {c.Z:0})");
            var dir = line.Top - line.Bottom;
            float along = Math.Clamp(((h.At.X - line.Bottom.X) * dir.X + (h.At.Z - line.Bottom.Z) * dir.Z) / (dir.Length * dir.Length), 0f, 1f);
            if ((line.Bottom + dir * along - h.At).Length < DwarfHold.Grounds) bad.Add("the cable car runs over it");
        }
        foreach (var cv in CaveLayout.Get(hf).Caves)
        {
            if (h.Near(cv.Foot.X, cv.Foot.Z, 10f)) bad.Add($"{cv.Name}'s mouth is in its grounds");
            foreach (var r in cv.Rooms) if (h.Near(r.At.X, r.At.Z)) bad.Add($"{cv.Name} runs under it");
        }
        foreach (var st in RuneStones.Get(hf)) if (h.Near(st.At.X, st.At.Z)) bad.Add($"the rune stone {st.Rune.Id} stands in its grounds");
        foreach (var g in Cliffs.Herds(hf)) if (h.Near(g.At.X, g.At.Z, g.Radius)) bad.Add("goats live in its grounds");
        var finds = Harvest.Places(hf);
        foreach (var p in finds.Bushes.Select(b => b.At).Concat(finds.Woods).Concat(finds.Ledges)) if (plan.Keeps(p.X, p.Z, 3f)) bad.Add("something to pick grows on it");
        // the summits are where they were
        foreach (var pk in WorldLayout.Peaks) if (MathF.Abs(hf.Height(pk.At.X, pk.At.Z) - pk.Height) > 0.6f) bad.Add($"{pk.Name} is {hf.Height(pk.At.X, pk.At.Z) - pk.Height:0.0} m off its height");
        report += $"; rock {back:0} m behind, {sides:0} beside, the way up {steepest:0} degrees, towers {plan.Towers.Min(t => t.Top - t.Foot):0} to {plan.Towers.Max(t => t.Top - t.Foot):0} m";
        return bad;
    }
}
