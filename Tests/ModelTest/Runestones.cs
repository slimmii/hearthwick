// The rune stones (Scripts/Runestones/Model): the runes themselves, and where the stones stand on every seed (--runes).
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Caves;
using Hearthwick.Runestones.Model;
using Hearthwick.World;

static partial class Program
{
    static void RuneChecks()
    {
        var all = Runes.All.All.ToList();
        Check(all.Count == 24 && all.Select(r => r.Id).Distinct().Count() == 24 && all.Select(r => r.Name).Distinct().Count() == 24, "twenty-four runes, each its own id and name");
        Check(all.Count(r => r.UnderSea) == 9, "nine of them under the sea");
        Check(Enum.GetValues<RuneSetting>().All(s => all.Count(r => r.Setting == s) == 1), "one rune for every kind of place");
        Check(all.All(r => !string.IsNullOrEmpty(r.Meaning) && !string.IsNullOrEmpty(r.Where) && !string.IsNullOrEmpty(r.Saying)), "every rune means something, says where it stands and has a saying");
        Check(all.All(r => r.Strokes.Length > 0 && r.Strokes.All(s => s.Length >= 4 && s.Length % 2 == 0)
              && r.Strokes.All(s => s.Where((v, i) => i % 2 == 0).All(x => MathF.Abs(x) <= 1.2f) && s.Where((v, i) => i % 2 == 1).All(y => y >= 0f && y <= 4f))), "every rune's strokes are within its frame");
        Check(all.All(r => { var g = Runes.Segments(r); return g.Count > 0 && MathF.Abs(g[^1].To - 1f) < 1e-3f && g.Zip(g.Skip(1)).All(p => MathF.Abs(p.First.To - p.Second.From) < 1e-4f); }), "a rune's segments light up one after the other, to the end");
        // no two runes the same drawing
        string Key(Rune r) => string.Join("|", r.Strokes.Select(s => string.Join(",", s.Select(v => v.ToString("0.00")))));
        Check(all.Select(Key).Distinct().Count() == all.Count, "no two runes are drawn alike");
        Check(all.Select(r => r.Note).Distinct().Count() == all.Count, "every rune its own note");
    }

    /// <summary>Where the stones stand on this seed, and what is wrong with it.</summary>
    static List<string> RuneProblems(Heightfield hf, Cliffs.Reach reach, out string report)
    {
        var o = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Hearthwick.Trade.Model.Harvest.Places(hf);
        long before = sw.ElapsedMilliseconds;
        var stones = RuneStones.Find(hf);
        long took = sw.ElapsedMilliseconds - before;
        if (stones.Count < Runes.All.Count) o.Add($"{Runes.All.Count - stones.Count} runes have no stone ({RuneStones.Report.Trim()})");
        var caves = CaveLayout.Get(hf);
        foreach (var s in stones)
        {
            string n = s.Rune.Id;
            if (WorldLayout.Storm(s.At.X, s.At.Z) > 0f || WorldLayout.Storm(s.Stand.X, s.Stand.Z) > 0f) o.Add($"{n} stands in the storm");
            // (under the sea, where the places are fewer, nearer)
            foreach (var q in stones) if (q != s && (q.At - s.At).Length < (q.Rune.UnderSea && s.Rune.UnderSea ? 35f : 60f)) o.Add($"{n} stands {(q.At - s.At).Length:0} m from {q.Rune.Id}");
            if ((s.Hint - s.At).Length > RuneStones.HintRadius && s.Cave < 0) o.Add($"{n}'s ring on the map misses it");
            if (s.Height < 2.2f || s.Height > 3.6f) o.Add($"{n} is {s.Height:0.0} m tall");
            if (s.Cave >= 0)
            {
                var cave = caves.Caves[s.Cave];
                var room = cave.Rooms[s.Room];
                if (room.Kind != RoomKind.Hall || s.Room == cave.Den || cave.PastChasm(s.Room)) o.Add($"{n} stands in a {room.Kind} of {cave.Name}");
                if (cave.Air(s.At.X, s.Ground + s.Height + 0.1f, s.At.Z) > 0f) o.Add($"{n} goes into {cave.Name}'s ceiling");
                if (cave.Air(s.Stand.X, s.Ground + 1.6f, s.Stand.Z) > 0f) o.Add($"no head room in front of {n}");
                continue;
            }
            if (s.Look == StoneLook.Sea != s.Rune.UnderSea) o.Add($"{n} is dressed for the wrong place");
            if (s.Look == StoneLook.Sea)
            {
                // deep enough to stand in, as deep as its kind of place, and off the sunken places' parts
                float depth = hf.WaterAt(s.At.X, s.At.Z) - hf.Height(s.At.X, s.At.Z);
                var (lo, hi) = s.Rune.Setting switch
                {
                    RuneSetting.Reef or RuneSetting.Kelp or RuneSetting.Flats => (4.5f, 15f), RuneSetting.Wreck => (4.5f, 19f), RuneSetting.Deep => (24f, 46f),
                    RuneSetting.Gorge => (28f, 62f), RuneSetting.Trench => (50f, 100f), _ => (14f, 60f),
                };
                if (float.IsNaN(depth) || depth < lo || depth > hi) o.Add($"{n} lies {depth:0.0} m down");
                foreach (var q in new[] { s.At, s.Stand, s.ToWorld(0f, -s.Thick - 1.4f) })
                {
                    if (Hearthwick.SeaLife.Model.SeaPlaces.Taken(hf, q.X, q.Z, 0.8f)) o.Add($"{n} stands in a sunken place");
                    if (float.IsNaN(hf.WaterAt(q.X, q.Z)) || hf.WaterAt(q.X, q.Z) - hf.Height(q.X, q.Z) < 3f) o.Add($"{n} is not under water all round");
                    if (MathF.Abs(hf.Height(q.X, q.Z) - s.Ground) > 0.8f) o.Add($"{n}'s seabed is not level");
                }
                var places = Hearthwick.SeaLife.Model.SeaPlaces.Get(hf);
                float From(Hearthwick.SeaLife.Model.SeaPlaceKind k) => places.Where(pl => pl.Kind == k).Select(pl => (pl.At - s.At).Length).DefaultIfEmpty(float.MaxValue).Min();
                switch (s.Rune.Setting)
                {
                    case RuneSetting.Reef or RuneSetting.Kelp or RuneSetting.Flats or RuneSetting.Gorge:
                        if (s.Rune.Setting != RuneSetting.Gorge && !Beach.Near(hf, s.At, 170f).Any()) o.Add($"no beach near {n}");
                        // (on its kind of seabed, where the coast has a reach of it)
                        var want = RuneStones.FloorOf(s.Rune.Setting).Value;
                        bool has = WorldLayout.SeaReaches.Any(r => r.Kind == want && MathF.Min(r.X1, 820f) - MathF.Max(r.X0, -820f) > 120f);
                        if (WorldLayout.SeaFloorAt(s.At.X) != want) { if (has) o.Add($"{n} is not on the {want}"); else Console.WriteLine($"  (seed has no {want} for {n})"); }
                        break;
                    case RuneSetting.Wreck:
                        if (From(Hearthwick.SeaLife.Model.SeaPlaceKind.Wreck) > 30f) o.Add($"{n} is {From(Hearthwick.SeaLife.Model.SeaPlaceKind.Wreck):0} m from the wreck");
                        break;
                    case RuneSetting.Drowned:
                        if (From(Hearthwick.SeaLife.Model.SeaPlaceKind.Town) > 25f) o.Add($"{n} is {From(Hearthwick.SeaLife.Model.SeaPlaceKind.Town):0} m from Underholm");
                        break;
                    case RuneSetting.Trench:
                        if (MathF.Abs(s.At.X - WorldLayout.TrenchX) > 80f) o.Add($"{n} is not in the trench");
                        break;
                    case RuneSetting.Jellies:
                        var homes = Hearthwick.SeaLife.Model.SeaRoutes.Get(hf).Homes.Where(h => h.Kind == Hearthwick.SeaLife.Model.SeaCreature.Jellyfish);
                        if (!homes.Any(h => new P2(h.X - s.At.X, h.Z - s.At.Z).Length < 10f)) o.Add($"no jellyfish over {n}");
                        break;
                }
                continue;
            }
            // on land: dry, level, off what is laid out, and got to
            foreach (var q in new[] { s.At, s.Stand })
            {
                if (!float.IsNaN(hf.WaterAt(q.X, q.Z))) o.Add($"{n} stands in water");
                if (MathF.Abs(hf.Height(q.X, q.Z) - s.Ground) > 0.8f) o.Add($"{n}'s ground is not level");
                if (WorldLayout.RoadEdgeDist(q) < 2f || WorldLayout.NearLot(q, 2f) || WorldLayout.RailDist(q) < 4f || WorldLayout.FieldAt(q, 1f) != null) o.Add($"{n} stands in the way");
            }
            int cell = reach.Cell(s.Stand.X, s.Stand.Z);
            if (!reach.Walked[cell] && reach.Breath[cell] < 0f) o.Add($"{n} is not got to");
            bool mountains = s.Rune.Setting is RuneSetting.Shelf or RuneSetting.Side or RuneSetting.Summit;
            if (mountains != WorldLayout.InMountains(s.At)) o.Add($"{n} {(mountains ? "is not" : "is")} in the mountains");
            if (s.Look == StoneLook.Snow != (WorldLayout.Snow(s.At.X, s.At.Z) > 0.3f || mountains && WorldLayout.North(s.At.X, s.At.Z) > 0.5f) && !mountains) o.Add($"{n} is dressed for the wrong weather");
        }
        report = $"{stones.Count} stones: " + string.Join(", ", stones.Select(s => $"{s.Rune.Id} ({s.At.X:0}, {s.At.Z:0}){(s.Cave >= 0 ? " in " + caves.Caves[s.Cave].Name : "")}")) + $" (laid out in {took} ms, the finds' places {before} ms)";
        return o.Distinct().Take(10).ToList();
    }
}
