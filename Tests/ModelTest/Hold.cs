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
        foreach (var (x, z) in new[] { (0f, 0f), (-14f, -26f), (14f, -26f), (0f, -HoldPlan.WayOut), (-62f, 12f), (62f, 12f), (0f, 30f) })
        {
            var q = W(x, z);
            if (WorldLayout.Storm(q.X, q.Z) > 0.35f || z <= 0f && WorldLayout.Storm(q.X, q.Z) > 0f) bad.Add($"the storm blows at ({x:0}, {z:0})");
            if (!float.IsNaN(hf.WaterAt(q.X, q.Z))) bad.Add($"water at ({x:0}, {z:0})");
        }
        foreach (var t in WorldLayout.Towns) if ((t.Center - h.At).Length < t.Radius + 60f) bad.Add($"{t.Name} is {(t.Center - h.At).Length:0} m off");
        // the court is level right to the arms of the throne, under the gate and the king as well, and walked to from the valley,
        // all the way up
        float lo = 0f, hi = 0f, hx = 0f, hz = 0f;
        for (float z = -DwarfHold.CourtDeep; z <= 10f; z += 1f)
            for (float x = -36f; x <= 36f; x += 1f)
            {
                if (MathF.Abs(x) > (z < 2f ? DwarfHold.CourtHalf : 30f)) continue;
                float g = G(x, z); lo = MathF.Min(lo, g); if (g > hi) (hi, hx, hz) = (g, x, z);
            }
        if (lo < -0.2f || hi > 0.03f) bad.Add($"the court is not level: {lo:0.00} to {hi:0.00} at ({hx:0}, {hz:0})");
        float steepest = 0f, at = 0f;
        for (float z = 0f; z >= -HoldPlan.WayOut; z -= 1f)
        {
            var q = W(0f, z);
            if (!walk.WalkedTo(q.X, q.Z)) { bad.Add($"not walked to {-z:0} m before the gate"); break; }
            // (on the causeway one walks its deck)
            bool deck = z < HoldPlan.CauseFrom && z > HoldPlan.CauseTo;
            float a = deck ? MathF.Atan(MathF.Abs(plan.Way(z - 0.5f) - plan.Way(z + 0.5f))) * 180f / MathF.PI : Cliffs.Angle(hf, q.X, q.Z);
            if (a > steepest) (steepest, at) = (a, -z);
        }
        if (steepest > 37f) bad.Add($"the way up is {steepest:0} degrees steep {at:0} m before the gate");
        // the causeway's deck lies over the ground, its wardens stand clear of it, and it goes over a gorge
        float gorge = 0f;
        for (float z = HoldPlan.CauseFrom - 1f; z > HoldPlan.CauseTo + 1f; z -= 1f)
        {
            for (float x = -7.4f; x <= 7.4f; x += 0.74f) if (G(x, z) > plan.Way(z) + 0.13f) { bad.Add($"the ground lies {G(x, z) - plan.Way(z):0.0} m over the causeway at ({x:0}, {z:0})"); z = -1000f; break; }
            if (z > -60f) gorge = MathF.Max(gorge, plan.Way(z) - MathF.Max(G(-17f, z), G(17f, z)));
        }
        float ramp = MathF.Atan((plan.CauseEnd - plan.RampEnd) / plan.Ramp) * 180f / MathF.PI;
        if (ramp > 38f) bad.Add($"the causeway's foot is {ramp:0} degrees steep");
        if (gorge < 6f) bad.Add($"the gorge is only {gorge:0} m deep beside the causeway");
        foreach (var w in plan.Wardens) if (G(w.X, w.Z) > w.Y - 0.8f) bad.Add($"the warden at ({w.X:0}, {w.Z:0}) stands {G(w.X, w.Z) - w.Y:0.0} m in the ground");
        // the forges' metal falls into its basins, and those stand on the gorge's floor
        int dry = 0;
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -HoldPlan.BasinX : HoldPlan.BasinX;
            if (!plan.Pours(i)) { dry++; continue; }
            if (plan.BasinY[i] - plan.BasinFoot[i] > 13f) bad.Add($"the basin at {x:0} hangs on a cliff, {plan.BasinY[i] - plan.BasinFoot[i]:0} m of it");
        }
        if (dry > 1) bad.Add("no metal runs out of the forges");
        // no rock stands over the paving of the wings' terraces, behind their walls, their walls stand on lower ground
        foreach (var w in DwarfHold.Wards)
        {
            float off = 0f, ox = 0f, oz = 0f;
            for (float z = w.Z0; z <= w.Z1; z += 1f) for (float x = w.X0; x <= w.X1; x += 1f) if (w.Inside(x, z) > 4.6f) if (G(x, z) - w.Y > off) (off, ox, oz) = (G(x, z) - w.Y, x, z);
            if (off > 0.6f) bad.Add($"the terrace {w.Y:0} m up is {off:0.0} m off its level at ({ox:0}, {oz:0})");
        }
        foreach (var w in plan.Walls)
        {
            // (the fronts: a side wall runs into the mountain)
            if (w.X0 == w.X1) continue;
            float dx = w.X1 - w.X0, dz = w.Z1 - w.Z0, len = MathF.Sqrt(dx * dx + dz * dz), high = float.MinValue;
            for (float t = 0.25f * len; t < 0.75f * len; t += 1f) high = MathF.Max(high, G(w.X0 + dx * t / len + dz / len * 2f, w.Z0 + dz * t / len - dx / len * 2f));
            if (high > w.Y - 2.5f) bad.Add($"the wall from ({w.X0:0}, {w.Z0:0}) shows only {w.Y - high:0.0} m over the ground before it");
        }
        // the throne is let into rock, and that buries neither its back nor its king
        float back = float.MaxValue, over = float.MinValue;
        for (float x = -30f; x <= 30f; x += 3f) back = MathF.Min(back, G(x, HoldPlan.BackBack + 8f));
        for (float x = -14f; x <= 14f; x += 2f) for (float z = 0f; z <= HoldPlan.BackBack; z += 2f) over = MathF.Max(over, G(x, z));
        if (back < 12f) bad.Add($"the rock behind the throne is only {back:0} m high");
        if (over > 90f) bad.Add($"the rock over the throne buries his head: {over:0} m");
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
        report += $"; the court {lo:0.00} to {hi:0.00}, rock {back:0} m behind it and {over:0} over it, the way up {steepest:0} degrees, the gorge {gorge:0} m, the basins {-plan.BasinY[0]:0} and {-plan.BasinY[1]:0}{(dry > 0 ? " (dry)" : "")}, walls {plan.Walls.Min(w => w.Y - w.Foot):0} to {plan.Walls.Max(w => w.Y - w.Foot):0} m";
        return bad;
    }
}
