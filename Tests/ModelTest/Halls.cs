// The dwarves' city (Scripts/Dwarves/Model/HallsPlan.cs): `-- --halls` lays it out on 30 seeds (`--seed=N` one, `--seeds=1-8`
// those: several at once are quicker) and says what is wrong with it.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Building.Model;
using Hearthwick.Caves;
using Hearthwick.Dwarves.Model;
using Hearthwick.World;

static partial class Program
{
    static int HallsMain(string[] args)
    {
        int from = 1, to = 30, bad = 0;
        if (args.Any(a => a.StartsWith("--seed="))) from = to = seed;
        if (args.FirstOrDefault(a => a.StartsWith("--seeds=")) is string range) { var v = range[8..].Split('-'); from = int.Parse(v[0]); to = int.Parse(v[^1]); }
        for (int s = from; s <= to; s++)
        {
            WorldLayout.Build(s);
            var hf = WorldGen.Generate();
            var wrong = HallsProblems(hf, out string report);
            if (wrong.Count > 0) bad++;
            Console.WriteLine($"seed {s}: {report}{(wrong.Count > 0 ? "  WRONG: " + string.Join("; ", wrong.Take(8)) : "")}");
        }
        Console.WriteLine(bad == 0 ? "every seed has its halls" : $"{bad} seeds do not");
        return bad == 0 ? 0 : 1;
    }

    static List<string> HallsProblems(Heightfield hf, out string report)
    {
        var bad = new List<string>();
        var p = HallsPlan.Get(hf);
        report = p?.Report ?? HallsPlan.Why;
        if (p == null) { bad.Add("no halls"); return bad; }
        // rock over every part of its air, off the caves, in the world
        var caves = CaveLayout.Get(hf);
        float thin = float.MaxValue;
        for (float z = p.HubZ - HallsPlan.HubR; z <= HallsPlan.End + 6f; z += 2f)
            for (float x = -60f; x <= 60f; x += 2f)
            {
                var q = p.ToWorld(x, z);
                float h = hf.Height(q.X, q.Z), top = float.NaN;
                for (float y = HallsPlan.Top + 40f; y > -3f; y -= 1f)
                    if (p.Holds(q.X, p.Floor + y, q.Z)) { top = p.Floor + y; break; }
                if (float.IsNaN(top)) continue;
                if (!WorldLayout.Inside(q.X, q.Z, WorldLayout.EdgeMargin)) { bad.Add($"out of the world at ({x:0}, {z:0})"); continue; }
                if (p.Hold.Local(q.X, q.Z).Z < HoldPlan.BackBack && z < HallsPlan.LandFrom) continue;    // (under the throne)
                thin = MathF.Min(thin, h - top);
                if (h - top < 1.5f) bad.Add($"only {h - top:0.0} m of rock over ({x:0}, {z:0})");
                for (float y = p.Floor; y < top; y += 6f) if (caves.At(q.X, y, q.Z, 3f) != null) bad.Add($"in a cave at ({x:0}, {z:0})");
            }
        report += $", {thin:0.0} m of rock at the least";
        // the homes: on the building grid, on their faces, none on another, each where the plan finds it again
        foreach (var s in p.Homes)
        {
            if (!p.Find(s, out int side, out int t, out int along)) { bad.Add($"{s.Id} is on no face"); continue; }
            if (p.Problem(s, p.Homes) is { } why) bad.Add($"{s.Id}: {why.English}");
            var back = p.Site(side, t, along, s.Width, s.Depth);
            if ((back.Center - s.Center).Length > 0.01f || back.Turns != s.Turns) bad.Add($"{s.Id} moves");
            var f = s.Center + WorldLayout.FrontDir(s.Turns) * (s.Depth * WorldLayout.Tile * 0.5f + 1f);
            if (MathF.Abs(p.FloorAt(f.X, p.StreetOf(s), f.Z) - p.StreetOf(s)) > 0.01f) bad.Add($"no street before {s.Id}");
            if (!p.Holds(s.Center.X, p.StreetOf(s) + 1f, s.Center.Z)) bad.Add($"{s.Id} is out of the halls");
        }
        if (p.Homes.Select(h => h.Id).Distinct().Count() != p.Homes.Count || p.Homes.Select(h => h.Name).Distinct().Count() != p.Homes.Count) bad.Add("two homes of one name");
        // the way in, and from the gate to every home and back, is walked on a floor
        void Walk((float X, float Y, float Z) a, (float X, float Y, float Z) b, string what)
        {
            var way = p.Way(a, b);
            float was = way[0].Y;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                var (u, v) = (way[i], way[i + 1]);
                float len = MathF.Sqrt((u.X - v.X) * (u.X - v.X) + (u.Z - v.Z) * (u.Z - v.Z));
                for (float d = 0f; d <= len; d += 0.25f)
                {
                    float k = len < 0.01f ? 0f : d / len, y = p.FloorAt(u.X + (v.X - u.X) * k, was, u.Z + (v.Z - u.Z) * k);
                    if (float.IsNaN(y) || MathF.Abs(y - was) > 0.5f) { bad.Add($"{what}: a step from {was - p.Floor:0.0} to {y - p.Floor:0.0}"); return; }
                    was = y;
                }
            }
            if (MathF.Abs(was - b.Y) > 0.7f) bad.Add($"{what}: comes out {was - b.Y:0.0} off");
        }
        var doors = p.Homes.Select(s => { var f = s.Center + WorldLayout.FrontDir(s.Turns) * (s.Depth * WorldLayout.Tile * 0.5f + 2f); return (s.Id, At: (f.X, p.StreetOf(s), f.Z)); }).ToList();
        for (int i = 0; i < doors.Count; i++)
        {
            Walk(p.GateIn, doors[i].At, $"the gate to {doors[i].Id}");
            Walk(doors[i].At, p.GateIn, $"{doors[i].Id} to the gate");
            Walk(doors[i].At, doors[(i * 7 + 5) % doors.Count].At, $"{doors[i].Id} to {doors[(i * 7 + 5) % doors.Count].Id}");
        }
        // the mine's yard and the stall, from the gate and back
        foreach (var (x, z, what) in new[] { (MinePlan.SmithX - 0.8f, MinePlan.SmithZ + 3.4f, "the toolsmith"), (MinePlan.OverseerX, MinePlan.OverseerZ + 1.9f, "the overseer"), (MinePlan.LiftX, MinePlan.LiftZ, "the mine's lift"), (MinePlan.DealerX, MinePlan.DealerZ + 3.3f, "the stall") })
        {
            var q = p.ToWorld(x, z);
            Walk(p.GateIn, (q.X, p.Floor, q.Z), $"the gate to {what}"); Walk((q.X, p.Floor, q.Z), p.GateIn, $"{what} to the gate");
        }
        // everybody walks on a floor from stop to stop, and gets everywhere
        foreach (var a in p.Stops)
            foreach (int n in a.Next)
            {
                var b = p.Stops[n];
                float len = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)), was = a.Y;
                for (float d = 0f; d <= len; d += 0.25f)
                {
                    float u = len < 0.01f ? 0f : d / len;
                    var q = p.ToWorld(a.X + (b.X - a.X) * u, a.Z + (b.Z - a.Z) * u);
                    float y = p.FloorAt(q.X, p.Floor + was, q.Z) - p.Floor;
                    if (float.IsNaN(y) || MathF.Abs(y - was) > 0.5f) { bad.Add($"a step from {was:0.0} to {y:0.0} between ({a.X:0}, {a.Y:0}, {a.Z:0}) and ({b.X:0}, {b.Y:0}, {b.Z:0})"); break; }
                    was = y;
                }
                if (MathF.Abs(was - b.Y) > 0.7f) bad.Add($"({a.X:0}, {a.Z:0}) to ({b.X:0}, {b.Z:0}) comes out {was - b.Y:0.0} off");
            }
        var seen = new HashSet<int> { 0 };
        var todo = new Queue<int>(seen);
        while (todo.Count > 0) foreach (int n in p.Stops[todo.Dequeue()].Next) if (seen.Add(n)) todo.Enqueue(n);
        if (seen.Count != p.Stops.Count) bad.Add($"{p.Stops.Count - seen.Count} stops nobody gets to");
        // the way in from the gate, down to the street, without a step one cannot take
        float at = p.Hold.Ground;
        var way = new List<P2>();
        for (float d = 3f; d <= HallsPlan.HubIn; d += 0.25f) way.Add(p.Hold.ToWorld(0f, d));
        for (float z = p.HubZ; z <= 60f; z += 0.25f) way.Add(p.ToWorld(0f, z));
        foreach (var q in way)
        {
            float y = p.FloorAt(q.X, at, q.Z);
            if (float.IsNaN(y) || MathF.Abs(y - at) > 0.35f) { var (x, z) = p.Local(q.X, q.Z); bad.Add($"the way in breaks off at ({x:0}, {z:0}): {at - p.Floor:0.0} to {y - p.Floor:0.0}"); break; }
            if (!p.Holds(q.X, y + 1f, q.Z)) { bad.Add("the way in runs through rock"); break; }
            at = y;
        }
        // a free bay may be carved, one that is a home or has the stairs before it may not
        foreach (var b in p.Bays)
        {
            var s = p.Site(b.Side, b.Terrace, b.Index * HallsPlan.BayTiles, HallsPlan.BayTiles, HallsPlan.Deep);
            if (p.Problem(s, p.Homes) == null != (b.Kind == "free")) bad.Add($"bay {b.Side} {b.Terrace} {b.Index} ({b.Kind}) may {(b.Kind == "free" ? "not " : "")}be carved");
        }
        MineProblems(hf, p, bad, ref report);
        return bad;
    }

    /// <summary>The mine under the city: rock round all of it, off the caves, something to begin with in sight, every gem somewhere, and
    /// what is sent of it comes out as it went in.</summary>
    static void MineProblems(Heightfield hf, HallsPlan p, List<string> bad, ref string report)
    {
        var caves = CaveLayout.Get(hf);
        const float B = MinePlan.B;
        for (int i = -1; i <= MinePlan.NX; i += 2)
            for (int k = -10; k <= MinePlan.NZ; k += 2)
            {
                float x = MinePlan.X0 + i * B, z = MinePlan.Z0 + k * B;
                var q = p.ToWorld(x, z);
                if (!WorldLayout.Inside(q.X, q.Z, 4f)) { bad.Add($"the mine is out of the world at ({x:0}, {z:0})"); return; }
                if (hf.Height(q.X, q.Z) < p.Floor + MinePlan.Y0 + MinePlan.NY * B + 4f) { bad.Add($"no rock over the mine at ({x:0}, {z:0})"); return; }
                for (float y = MinePlan.Y0; y < 0f; y += 6f) if (caves.At(q.X, p.Floor + y, q.Z, 3f) != null) { bad.Add($"the mine is in a cave at ({x:0}, {z:0})"); return; }
            }
        var m = new MinePlan(WorldLayout.Seed, 3);
        int gems = 0, blocks = 0, sight = 0;
        float worth = 0f;
        var each = new int[MinePlan.Gems.Length];
        for (int at = 0; at < MinePlan.Count; at++)
        {
            if (!m.Breakable(at)) { if (m.GemAt(at) >= 0) bad.Add("a gem in a block that stays"); continue; }
            blocks++;
            if (m.GemAt(at) is not (>= 0 and int g)) continue;
            gems++; each[g]++;
            worth += Hearthwick.Bags.BagItems.All.Get(MinePlan.Gems[g].Item).Price;
            var (i, j, k) = MinePlan.Cell(at);
            if (m.Air(i + 1, j, k) || m.Air(i - 1, j, k) || m.Air(i, j + 1, k) || m.Air(i, j - 1, k) || m.Air(i, j, k + 1) || m.Air(i, j, k - 1)) sight++;
        }
        if (each.Any(n => n == 0)) bad.Add("no " + MinePlan.Gems[Array.IndexOf(each, 0)].Item + " in the mine");
        if (gems < blocks * 0.018f || gems > blocks * 0.04f) bad.Add($"{gems} gems in {blocks} blocks");
        if (sight is < 2 or > 5) bad.Add($"{sight} gems lie in the open in the galleries: a taste, not a harvest");
        report += $", the mine: {gems} gems ({string.Join(" ", each)}) in {blocks} blocks, {sight} in sight, {worth / blocks:0.00} coins a block";
        // the way in: from the station through the mouth, the galleries, down the ramp
        float was = MinePlan.StationY;
        foreach (float z in new[] { -4f, 1f, 3f, 12f, 20f, 23.5f })
            if (MathF.Abs(m.FloorAt(MinePlan.LiftX, MinePlan.StationY, z) - was) > 0.01f || !m.Air(MinePlan.CellAt(MinePlan.LiftX, was + 0.5f, MathF.Max(z, 0.6f)).I, MinePlan.Level, MinePlan.CellAt(0f, 0f, MathF.Max(z, 0.6f)).K)) bad.Add($"the mine's gallery is shut at z {z:0}");
        foreach (var ramp in MinePlan.Ramps) for (float z = ramp.Z0 + 0.2f; z < ramp.Z1; z += 0.4f)
        {
            float y = MinePlan.RampAt(z);
            foreach (float up in new[] { 0.1f, 1.8f }) { var (i, j, k) = MinePlan.CellAt(MinePlan.RampX, y + up, z); if (!m.Air(i, j, k)) { bad.Add($"rock on the mine's ramp at z {z:0.0}"); z = 999f; break; } }
        }
        // the floor under what is in the air lies under it, and next below: from the floor up to the ceiling (where the camera is)
        for (int at = 0; at < MinePlan.Count; at++)
        {
            var (i, j, k) = MinePlan.Cell(at);
            float cx = MinePlan.X0 + (i + 0.5f) * B, cz = MinePlan.Z0 + (k + 0.5f) * B;
            if (!m.Air(i, j, k) || MathF.Abs(cx - MinePlan.RampX) < B && MinePlan.Ramps.Any(r => cz > r.Z0 && cz < r.Z1)) continue;   // (over the ramp the steps are the floor)
            int low = j; while (m.Air(i, low - 1, k)) low--;
            foreach (float up in new[] { 0.05f, 0.75f, B - 0.05f })
            {
                float f = m.FloorAt(MinePlan.X0 + (i + 0.5f) * B, MinePlan.Y0 + j * B + up, MinePlan.Z0 + (k + 0.5f) * B);
                if (MathF.Abs(f - (MinePlan.Y0 + low * B)) > 0.01f) { bad.Add($"the mine's floor is said to be at {f:0.0} under block {i}, {j}, {k}"); at = MinePlan.Count; break; }
            }
        }
        // taking some of it out, and there and back again
        var dice = new Random(5);
        // one finds the way through the galleries, and into what was dug
        var foot = (MinePlan.LiftX, MinePlan.StationY, MinePlan.LiftZ);
        void Ways(string when)
        {
            foreach (var (x, y, z, what) in new[] { (MinePlan.LiftX, MinePlan.StationY, MinePlan.Z0 + 5f, "the gallery"), (MinePlan.X0 + 9.5f * B, MinePlan.StationY, MinePlan.Z0 + 12f * B, "the gallery's end"), (MinePlan.RampX, MinePlan.FloorY(1), MinePlan.Ramps[0].Z1 + 1.4f, "the lower gallery"), (MinePlan.X0 + 11.5f * B, MinePlan.FloorY(1), MinePlan.Z0 + 24f * B, "the lower gallery's end"),
                (MinePlan.RampX, MinePlan.FloorY(2), MinePlan.Ramps[1].Z1 + 1.4f, "the deep gallery"), (MinePlan.X0 + 28.5f * B, MinePlan.FloorY(2), MinePlan.Z0 + 35f * B, "the deep gallery's end") })
                foreach (var (a, b) in new[] { (foot, (x, y, z)), ((x, y, z), foot) })
                {
                    if (m.Way(a, b) is not { } way) { bad.Add($"no way between the lift and {what} {when}"); continue; }
                    for (int n = 0; n + 1 < way.Count; n++)
                    {
                        var (u, v) = (way[n], way[n + 1]);
                        float len = MathF.Sqrt((u.X - v.X) * (u.X - v.X) + (u.Z - v.Z) * (u.Z - v.Z));
                        for (float d = 0f; d <= len; d += 0.3f)
                        {
                            float t = len < 0.01f ? 0f : d / len, px = u.X + (v.X - u.X) * t, py = u.Y + (v.Y - u.Y) * t, pz = u.Z + (v.Z - u.Z) * t;
                            if (pz < MinePlan.Z0) continue;
                            var (i, j, k) = MinePlan.CellAt(px, py + 0.5f, pz);
                            if (!m.Air(i, j, k)) { bad.Add($"the way between the lift and {what} goes through rock at ({px:0.0}, {py:0.0}, {pz:0.0}) {when}"); n = way.Count; break; }
                        }
                    }
                }
        }
        Ways("in fresh rock");
        MineRails(m, "in the galleries", bad, 0);
        MineTunnels(bad);
        for (int n = 0; n < 6000; n++) m.Take(dice.Next(MinePlan.Count));
        MineRails(m, "in rock full of holes", bad, 200);
        string text = m.Pack();
        var c = new MinePlan(WorldLayout.Seed, 0);
        if (!c.Unpack(text) || c.Epoch != 3 || c.Taken != m.Taken || Enumerable.Range(0, MinePlan.Count).Any(at => c.IsDug(at) != m.IsDug(at) || c.GemAt(at) != m.GemAt(at))) bad.Add("the mine does not come out as it went in");
        for (int f = 0; f < MinePlan.Floors.Length; f++)
            if (Mined(new MinePlan(m), f, 150) is var dig && (dig.Wrong != null || dig.Gems < 2)) bad.Add($"who mines by themselves on level {f}: {dig.Wrong ?? $"{dig.Gems} gems in {dig.Blocks} blocks"}");
        if (c.Unpack("3 nonsense") || c.Unpack(null) || c.Taken != m.Taken) bad.Add("the mine takes nonsense for a mine");
        if (text.Length > 6000) bad.Add($"the mine takes {text.Length} letters to send");
        c.Renew(4);
        if (c.Taken != 0) bad.Add("the mine does not close again");
        // a ray along the main gallery ends on its far wall, one down on the floor
        if (!c.Cast(MinePlan.LiftX + 0.2f, MinePlan.StationY + 0.9f, 3f, 0f, -1f, 0f, 9f, out int hit, out var face, out float d) || face != (0, 1, 0) || MathF.Abs(d - 0.9f) > 0.01f || MinePlan.Cell(hit).J != MinePlan.Level - 1) bad.Add("a ray misses the mine's floor");
    }

    /// <summary>From everywhere in the galleries and in what was dug the rails lead back to the lift: in one go, over floors, through air, no
    /// sharper round a bend than a cart goes.</summary>
    static void MineRails(MinePlan m, string when, List<string> bad, int least)
    {
        const float B = MinePlan.B;
        int none = 0, dug = 0;
        for (int at = 0; at < MinePlan.Count; at++)
        {
            var (i, j, k) = MinePlan.Cell(at);
            if (!MinePlan.Floors.Contains(j) || !m.Air(i, j, k)) continue;
            float x = MinePlan.X0 + (i + 0.5f) * B, y = MinePlan.Y0 + j * B, z = MinePlan.Z0 + (k + 0.5f) * B;
            if (MathF.Abs(x - MinePlan.RampX) < B && MinePlan.Ramps.Any(r => z > r.Z0 && z < r.Z1)) y = MinePlan.RampAt(z);
            var way = m.Home(x, y, z);
            string here = $"({i}, {j}, {k}) {when}";
            // (what one can walk to has a way; a hole nobody has got to yet has none)
            bool walked = m.Way((MinePlan.LiftX, MinePlan.StationY, MinePlan.LiftZ), (x, y, z)) != null;
            if (m.IsDug(at)) dug++;
            if (way == null) { if (walked && !m.IsDug(at)) { bad.Add("no rails home from " + here); return; } none++; continue; }
            var (sx, _, sz) = way.At(0f); var (ex, ey, ez) = way.At(way.Length);
            if (MathF.Abs(sx - x) + MathF.Abs(sz - z) > 5.3f) { bad.Add($"the rails home from {here} begin {MathF.Abs(sx - x) + MathF.Abs(sz - z):0.0} m off"); return; }
            if (MathF.Abs(ex - MinePlan.LiftX) > 0.01f || MathF.Abs(ey - MinePlan.StationY) > 0.01f || MathF.Abs(ez - MinePlan.RailZ0) > 0.01f) { bad.Add($"the rails home from {here} end at ({ex:0.0}, {ey:0.0}, {ez:0.0})"); return; }
            var was = way.At(0f);
            for (float s = 0.2f; s < way.Length; s += 0.2f)
            {
                var p = way.At(s);
                float d = MathF.Sqrt((p.X - was.X) * (p.X - was.X) + (p.Y - was.Y) * (p.Y - was.Y) + (p.Z - was.Z) * (p.Z - was.Z));
                if (d > 0.21f) { bad.Add($"the rails home from {here} jump at {s:0.0} m"); return; }
                if (s + 0.6f < way.Length && s > 0.6f)
                {
                    var (a, b) = (way.At(s - 0.6f), way.At(s + 0.6f));
                    float ax = p.X - a.X, az = p.Z - a.Z, bx = b.X - p.X, bz = b.Z - p.Z, dot = (ax * bx + az * bz) / (MathF.Sqrt(ax * ax + az * az) * MathF.Sqrt(bx * bx + bz * bz) + 1e-6f);
                    if (dot < 0.45f) { bad.Add($"the rails home from {here} bend by {MathF.Acos(Math.Clamp(dot, -1f, 1f)) * 180f / MathF.PI:0} degrees at ({p.X:0.0}, {p.Z:0.0})"); return; }
                }
                if (p.Z > MinePlan.Z0 + 0.01f)
                {
                    var (a, b, c) = MinePlan.CellAt(p.X, p.Y + 0.5f, p.Z);
                    if (!m.Air(a, b, c) || MathF.Abs(m.FloorAt(p.X, p.Y + 0.1f, p.Z) - p.Y) > 0.05f) { bad.Add($"the rails home from {here} go through rock or off the floor at ({p.X:0.0}, {p.Y:0.0}, {p.Z:0.0})"); return; }
                    foreach (var f in MinePlan.Frames)
                        foreach (int side in new[] { -1, 1 })
                        {
                            float px = f.X + (f.AlongX ? side * f.Wide * 0.5f : 0f), pz = f.Z + (f.AlongX ? 0f : side * f.Wide * 0.5f);
                            if (MathF.Abs(f.Y - p.Y) < 1f && MathF.Sqrt((px - p.X) * (px - p.X) + (pz - p.Z) * (pz - p.Z)) < 0.65f) { bad.Add($"the rails home from {here} run into a prop at ({px:0.0}, {pz:0.0})"); return; }
                        }
                }
                was = p;
            }
        }
        if (dug < least) bad.Add($"only {dug} floors dug {when}");
    }

    /// <summary>A tunnel from any wall of the galleries has its rails as far as it goes, and the cart finds its way between any two places.</summary>
    static void MineTunnels(List<string> bad)
    {
        var dice = new Random(17);
        for (int n = 0; n < 60; n++)
        {
            var m = new MinePlan(WorldLayout.Seed, 3);
            // from a random bit of wall straight on, round a corner, and on
            int j = MinePlan.Floors[n % 3], i, k, di, dk;
            do { i = dice.Next(1, MinePlan.NX - 1); k = dice.Next(1, MinePlan.NZ - 1); (di, dk) = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }[dice.Next(4)]; } while (!m.Breakable(MinePlan.At(i, j, k)) || !m.Air(i - di, j, k - dk) || !m.Breakable(MinePlan.At(i, j + 1, k)));
            bool ramp = MathF.Abs(MinePlan.X0 + (i - di + 0.5f) * MinePlan.B - MinePlan.RampX) < MinePlan.B && MinePlan.Ramps.Any(r => k - dk >= r.K && k - dk < r.K + r.Run);
            if (ramp) { n--; continue; }
            int from = (i, j, k).GetHashCode(), len = 0;
            string start = $"({i}, {j}, {k}) going {di}, {dk}";
            var ends = new List<(float, float, float)>();
            for (int step = 0; step < 16; step++)
            {
                if (step == 6) (di, dk) = (dk, di);
                if (!m.Take(MinePlan.At(i, j, k))) break;
                m.Take(MinePlan.At(i, j + 1, k));
                len++;
                float x = MinePlan.X0 + (i + 0.5f) * MinePlan.B, y = MinePlan.Y0 + j * MinePlan.B, z = MinePlan.Z0 + (k + 0.5f) * MinePlan.B;
                if (m.Home(x, y, z) is not { } way) { bad.Add($"no rails in a tunnel from {start} after {len} blocks"); return; }
                if (MathF.Abs(way.At(0f).X - x) + MathF.Abs(way.At(0f).Z - z) > 1.6f) { bad.Add($"the rails do not come along in a tunnel from {start} after {len} blocks"); return; }
                ends.Add((x, y, z));
                i += di; k += dk;
            }
            if (m.Rails.Count == 0) { bad.Add($"no track in a tunnel from {start}"); return; }
            var (a, b) = (ends[^1], (MinePlan.X0 + 11.5f * MinePlan.B, MinePlan.FloorY(1), MinePlan.Z0 + 24f * MinePlan.B));
            var over = MineWay.Between(m.Home(a.Item1, a.Item2, a.Item3), m.Home(b.Item1, b.Item2, b.Item3));
            for (float s = 0f; s + 0.3f < over.Length; s += 0.3f)
            {
                var (p, q) = (over.At(s), over.At(s + 0.3f));
                var (c, d, e) = MinePlan.CellAt(q.X, q.Y + 0.5f, q.Z);
                if (MathF.Abs(p.X - q.X) + MathF.Abs(p.Z - q.Z) > 0.5f || q.Z > MinePlan.Z0 + 0.01f && !m.Air(c, d, e)) { bad.Add($"the cart leaves the rails between a tunnel from {start} and the lower gallery at ({q.X:0.0}, {q.Z:0.0})"); return; }
            }
        }
    }

    /// <summary>What is carved out of the rock of the dwarves' halls: rooms with openings on the street alone, two floors at most,
    /// ready-made and rolled homes one can live in on every size of plot. show: prints some of them (--carve).</summary>
    static void RockStyles(bool show = false)
    {
        var m = new LotModel(8, 7) { Rock = true };
        int a = m.AddRoom(0, new Rect(0, 0, 5, 6), "living");
        Check(m.Rooms[a].Type == RockStyle.Room && m.Rooms[a].WallStyle == Styles.Hewn && m.Rooms[a].InteriorStyle == Styles.Dressed && m.Rooms[a].FloorStyle == Styles.Slabs, "a room carved in the halls is a dwarves' room of hewn stone");
        Check(m.Openings.Count > 0 && m.Openings.All(o => RockStyle.Opens(o.Key, o.Value.Kind)), "it opens on the street alone");
        Check(m.Openings.Any(o => o.Value.Kind == "door"), "it has a door on the street");
        Check(!m.SetOpening(new Edge(0, 2, 6, false), "window") && !m.SetOpening(new Edge(0, 0, 2, true), "door"), "no window or door into the bare rock");
        int b = m.AddRoom(0, new Rect(5, 0, 3, 7), "dwarf_cellar");
        Check(m.Rooms[b].Type == "dwarf_cellar" && m.Openings.Any(o => o.Value.Kind == "door" && !m.IsExterior(o.Key)), "the next room is joined to it by a door");
        Check(m.AddRoom(1, new Rect(0, 0, 8, 7), "dwarf_chamber") != 0 && m.AddRoom(2, new Rect(0, 0, 8, 7), "dwarf_chamber") == 0, "two floors fit under the next street");
        Check(m.AddRoundRoom(0, new Rect(0, 0, 4, 4), "dwarf_hall") == 0 && !m.SetFence(new Edge(0, 0, 0, false)) && m.AddProp("barrel", 0, 0, 6, 0) == null, "no towers, no fences, nothing outside the rooms");
        Check(LotModel.FromJson(m.ToJson()) is { Rock: false }, "that a lot is in the rock is not in its save");
        foreach (var rt in RoomTypes.All.All.Where(r => r.Rock))
        {
            Check(!rt.Sea && Styles.ForRock(rt.WallStyle) && rt.Recipe.All(i => PropInfos.Get(i.Prop) is { Sea: false } pi && pi.Place != PropPlace.Outdoor), $"the dwarves' {rt.Id} has furniture that stands in a room");
        }
        foreach (var id in new[] { Styles.Hewn, Styles.Dressed, Styles.Slabs }) Check(Styles.Offered(id, false, null, true) && !Styles.Offered(id, false) && !Styles.Offered(id, true), $"{id} is offered in the halls only");
        foreach (var id in new[] { "dwarf_chair", "dwarf_stool", "dwarf_bench" }) Check(Seating.IsSeat(id) && Seating.Body(id) != null, $"{id} is a seat");
        var kinds = new Dictionary<string, int>();
        foreach (var t in Templates.All.All.Where(t => t.Rock || t.Id == RandomBuilding.Id))
        {
            Check(t.Id == RandomBuilding.Id || !Templates.Apply(new LotModel(16, 14), t.Id, 1), $"{t.Id} is not built on land");
            for (int w = HallsPlan.PlotMin; w <= HallsPlan.PlotMax; w++)
                for (int d = HallsPlan.PlotMinDeep; d <= HallsPlan.Deep; d++)
                    for (int seed = 1; seed <= (t.Id == RandomBuilding.Id ? 6 : 2); seed++)
                    {
                        var s = new LotModel(w, d) { Rock = true };
                        string what = $"{t.Id} {seed} on {w} x {d}";
                        if (!Templates.Apply(s, t.Id, seed)) { Check(false, what + ": built"); continue; }
                        Check(RandomBuilding.Livable(s), what + " can be lived in");
                        Check(s.TopLevel < RockStyle.Floors && s.Openings.All(o => !s.IsExterior(o.Key) || RockStyle.Opens(o.Key, o.Value.Kind)), what + " fits its rock");
                        Check(s.Rooms.Values.All(r => RoomTypes.All.Get(r.Type).Rock && r.WallStyle == Styles.Hewn), what + " is of the dwarves' rooms");
                        Check(s.Props.Any(p => HomeNav.IsBed(p.Id)) || w * d < 28, what + " has a bed");
                        foreach (var p in s.Props) kinds[p.Id] = kinds.GetValueOrDefault(p.Id) + 1;
                        if (show && (w, d) == (8, 7)) { Console.WriteLine($"== {what}: {string.Join(", ", s.Rooms.Values.Select(r => $"{r.Id} {r.Type}"))}"); Draw(s); }
                    }
        }
        foreach (var p in PropInfos.All.All.Where(p => p.Rock)) Check(kinds.ContainsKey(p.Id), $"the dwarves' own homes have a {p.Id}");
        if (show) Console.WriteLine(string.Join(", ", kinds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
    }

    static void Draw(LotModel m)
    {
        for (int z = m.D - 1; z >= 0; z--)
        {
            string line = "";
            for (int l = 0; l <= Math.Max(0, m.TopLevel); l++)
            {
                for (int x = 0; x < m.W; x++)
                {
                    var p = m.PropAt(l, x, z);
                    line += $"{m.RoomAt(l, x, z)}{(p == null ? "...." : p.Id.Replace("dwarf_", "").PadRight(4)[..4])} ";
                }
                line += "  |  ";
            }
            Console.WriteLine(line);
        }
        Console.WriteLine("  " + string.Join(" ", m.Openings.Select(o => o.Value.Kind[..1] + o.Key)));
    }
}

/// <summary>What the mine pays (`-- --mine`, `--seeds=a-b`): what lies in the open in the galleries before anybody has swung a pickaxe, and what
/// a miner gets who digs a gallery of their own at each depth, against what a day's finds in the valley are worth.</summary>
static partial class Program
{
    /// <summary>Digs so many blocks as MinePlan.Prospect says, from where the level begins. Wrong: a step that cannot be done.</summary>
    static (int Gems, int Blocks, float Coins, float Seconds, string Wrong) Mined(MinePlan m, int f, int most)
    {
        int level = MinePlan.Floors[f];
        var (i, _, k) = MinePlan.CellAt(MinePlan.RampX, 0f, f == 0 ? MinePlan.Z0 + 4f : MinePlan.Ramps[f - 1].Z1 + 1.4f);
        int gems = 0, blocks = 0; float coins = 0f, secs = 0f;
        while (blocks < most)
        {
            if (m.Prospect(i, k, level, _ => false) is not { } step) return (gems, blocks, coins, secs, blocks < 60 ? "nothing left to dig after " + blocks : null);
            var (si, sj, sk) = MinePlan.Cell(step.Stand); var (bi, bj, bk) = MinePlan.Cell(step.Block);
            if (!m.Breakable(step.Block)) return (gems, blocks, coins, secs, $"block {bi}, {bj}, {bk} cannot be dug");
            if (step.Gem && !m.Bare(step.Block)) return (gems, blocks, coins, secs, "it knows of a gem nobody can see");
            // (within reach of the pickaxe, 2.5 m from the chest)
            if (sj != level || Math.Abs(si - bi) + Math.Abs(sk - bk) > 1 || bj < level || bj > level + 1) return (gems, blocks, coins, secs, $"block {bi}, {bj}, {bk} is not beside {si}, {sj}, {sk}");
            (float, float, float) P(int x, int z) => (MinePlan.X0 + (x + 0.5f) * MinePlan.B, MinePlan.Y0 + level * MinePlan.B, MinePlan.Z0 + (z + 0.5f) * MinePlan.B);
            if (m.Way(P(i, k), P(si, sk)) is not { } way) return (gems, blocks, coins, secs, $"no way to {si}, {sk}");
            for (int n = 1; n < way.Count; n++) secs += MathF.Sqrt(MathF.Pow(way[n].X - way[n - 1].X, 2) + MathF.Pow(way[n].Z - way[n - 1].Z, 2)) / 4.5f;
            (i, k) = (si, sk);
            secs += 0.6f * MinePlan.Blows(m.StoneAt(step.Block)) + 0.45f;
            if (m.GemAt(step.Block) is >= 0 and int g) { gems++; coins += Hearthwick.Bags.BagItems.All.Get(MinePlan.Gems[g].Item).Price; }
            m.Take(step.Block); blocks++;
        }
        return (gems, blocks, coins, secs, null);
    }

    static int MineMain(string[] args)
    {
        int a = 1, b = 30;
        foreach (var s in args) if (s.StartsWith("--seeds=")) { var t = s[8..].Split('-'); a = int.Parse(t[0]); b = int.Parse(t[^1]); }
        static int Price(int g) => Hearthwick.Bags.BagItems.All.Get(MinePlan.Gems[g].Item).Price;
        static bool Bare(MinePlan m, int at) { var (i, j, k) = MinePlan.Cell(at); return m.Air(i + 1, j, k) || m.Air(i - 1, j, k) || m.Air(i, j + 1, k) || m.Air(i, j - 1, k) || m.Air(i, j, k + 1) || m.Air(i, j, k - 1); }
        const float swing = 0.62f, step = 0.45f;   // (a blow; walking on to the next block, turning to it)
        int n = 0;
        var open = new float[4]; var got = new float[MinePlan.NY]; var time = new float[MinePlan.NY]; var stones = new float[MinePlan.NY]; var count = new float[MinePlan.NY];
        float worst = 0f, all = 0f, density = 0f;
        for (int s = a; s <= b; s++)
            for (int day = 1; day <= 4; day++, n++)
            {
                var m = new MinePlan(s, day);
                float up = 0f;
                for (int at = 0; at < MinePlan.Count; at++)
                {
                    if (!m.Breakable(at) || m.GemAt(at) is not (>= 0 and int g)) continue;
                    density++;
                    if (!Bare(m, at)) continue;
                    int low = MinePlan.Cell(at).J < MinePlan.Level - 1 ? 2 : 0;
                    open[low]++; open[low + 1] += Price(g);
                    if (low == 0) up++;
                    all += 2f * Price(g);
                }
                worst = Math.Max(worst, up);
                // a gallery two high, straight through fresh rock, everything that shows in its sides taken as well
                foreach (int j in MinePlan.Floors)
                    foreach (int i in new[] { 4, 34 })
                        for (int k = 2; k < MinePlan.NZ - 2; k++)
                        {
                            void Break(int at) { if (!m.Breakable(at)) return; int g = m.GemAt(at); time[j] += swing * MinePlan.Blows(m.StoneAt(at)) + step; stones[j]++; if (g >= 0) { got[j] += Price(g); count[j]++; } m.Take(at); }
                            Break(MinePlan.At(i, j + 1, k)); Break(MinePlan.At(i, j, k));
                            foreach (var (di, dj) in new[] { (-1, 0), (-1, 1), (1, 0), (1, 1) }) { int at = MinePlan.At(i + di, j + dj, k); if (m.GemAt(at) >= 0) Break(at); }
                        }
            }
        Console.WriteLine($"{n} mines: {density / n:0} gems each. In the open before a blow: upper gallery {open[0] / n:0.0} gems ({open[1] / n:0} coins plain; at the most {worst:0}), ramp and lower {open[2] / n:0.0} ({open[3] / n:0} coins)");
        foreach (int j in MinePlan.Floors) Console.WriteLine($"  a gallery dug {(MinePlan.Level - j) * MinePlan.B,5:0.0} m under the station: {count[j] / time[j] * 60f,4:0.0} gems and {got[j] / time[j] * 60f,4:0} coins (plain) a minute, {stones[j] / Math.Max(1f, count[j]),4:0.0} blocks a gem");
        int bag = MinePlan.Gems.Sum(g => { var i = Hearthwick.Bags.BagItems.All.Get(g.Item); return i.Max * i.Price * 2; });
        // who mines by themselves for a while (MinePlan.Prospect): the gems for the blocks and the time, digging and walking
        for (int f = 0; f < MinePlan.Floors.Length; f++)
        {
            var (gems, blocks, coins, secs, wrong) = (0, 0, 0f, 0f, 0);
            for (int s = a; s <= b; s++)
            {
                var r = Mined(new MinePlan(s, 3), f, 250);
                gems += r.Gems; blocks += r.Blocks; secs += r.Seconds; coins += r.Coins; if (r.Wrong != null) wrong++;
            }
            Console.WriteLine($"  a miner by themselves on {(f == 0 ? "the upper level" : f == 1 ? "the lower" : "the deep one")}: {gems / (float)blocks,5:0.000} gems a block, {gems / secs * 60f,4:0.0} gems and {coins / secs * 60f,4:0} coins (plain) a minute{(wrong > 0 ? $", WRONG on {wrong}" : "")}");
        }
        Console.WriteLine($"  a bag with all the gems it holds: {bag} coins from those who want them");
        // the valley's day
        float valley = 0f; int days = 0;
        for (int s = a; s <= Math.Min(b, a + 4); s++)
        {
            WorldLayout.Build(s); var hf = WorldGen.Generate();
            for (int day = 1; day <= 3; day++, days++)
            {
                var h = Hearthwick.Trade.Model.Harvest.Make(hf, day).Where(f => f.Players <= 1).GroupBy(f => f.Item);
                foreach (var f in h) { var i = Hearthwick.Bags.BagItems.All.Get(f.Key); if (i != null) valley += Math.Min(f.Count(), i.Max) * i.Price * 2; }
            }
        }
        Console.WriteLine($"  the valley's finds of a day, all of them, at double: {valley / Math.Max(1, days):0} coins");
        return 0;
    }
}
