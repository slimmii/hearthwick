// What the seed lays out along the coast, in the sea off it and in the ranges, as a fingerprint per kind: the sunken
// places, the sea's creatures, the crystal, the shack, the dolphins, the moorings, the rune stones, the goats' ledges and
// the finds' places. The sea was made larger (WorldLayout.SouthSize) and the storm stands further out at sea, but all
// of these keep to the storm as it stood (WorldLayout.ShoreStorm), so they stay where they were:
//   dotnet run -c Release -- --coast-hash [--seed=N] [--dump=FILE]
// prints one line per seed (compare two builds' lines), --dump writes every position to diff.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Boats.Model;
using Hearthwick.Diving.Model;
using Hearthwick.Runestones.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.Shack.Model;
using Hearthwick.Trade.Model;
using Hearthwick.World;

static partial class Program
{
    static int CoastHashMain(string[] args)
    {
        bool one = args.Any(a => a.StartsWith("--seed="));
        string dump = args.FirstOrDefault(a => a.StartsWith("--dump="))?[7..];
        var all = new System.Text.StringBuilder();
        for (int sd = one ? seed : 1; sd <= (one ? seed : 30); sd++)
        {
            WorldLayout.Build(sd);
            var hf = WorldGen.Generate();
            var kinds = CoastLines(hf);
            var line = new System.Text.StringBuilder($"seed {sd}:");
            foreach (var (kind, rows) in kinds)
            {
                string text = string.Join("\n", rows);
                line.Append($" {kind} {Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(text)))[..8]}");
                foreach (var r in rows) all.Append($"{sd} {kind} {r}\n");
            }
            Console.WriteLine(line);
        }
        if (dump != null) System.IO.File.WriteAllText(dump, all.ToString());
        return 0;
    }

    static List<(string Kind, List<string> Rows)> CoastLines(Heightfield hf)
    {
        static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string P(P2 p) => $"({F(p.X)},{F(p.Z)})";
        var o = new List<(string, List<string>)>();
        o.Add(("places", SeaPlaces.Find(hf).SelectMany(p => p.Parts.Select(q => $"{p.Id} {q.Kind} {P(q.At)} {F(q.Y)} {F(q.Yaw)}")).ToList()));
        var routes = SeaRoutes.Find(hf);
        o.Add(("routes", routes.Routes.Select(r => $"{r.Kind} {r.Seed} " + string.Join(" ", r.Points.Select(q => $"{F(q.X)},{F(q.Y)},{F(q.Z)}"))).ToList()));
        o.Add(("homes", routes.Homes.Select(h => $"{h.Kind} {F(h.X)},{F(h.Y)},{F(h.Z)} {F(h.Yaw)}").ToList()));
        var c = CrystalSpot.Find(hf);
        o.Add(("crystal", new List<string> { c == null ? "none" : $"{P(c.At)} {F(c.Ground)} {F(c.Yaw)} {P(c.Beach)}" }));
        var s = ShackSpot.Find(hf);
        o.Add(("shack", new List<string> { s == null ? "none" : $"{P(s.At)} {F(s.Ground)} {F(s.Yaw)}" }));
        o.Add(("pods", Sea.MakePods(hf).Select(q => $"{P(q.At)} {q.Count} {q.Calves}").ToList()));
        o.Add(("moorings", Moorings.Find(hf).Select(m => $"{m.Kind} {P(m.At)} {F(m.Yaw)}").ToList()));
        o.Add(("runes", RuneStones.Find(hf).Select(r => $"{r.Id} {P(r.At)} {F(r.Ground)} {F(r.Yaw)}").ToList()));
        o.Add(("herds", Cliffs.MakeHerds(hf).Select(h => $"{P(h.At)} {F(h.Radius)} {h.Count}").ToList()));
        // the ground of the world as it was, but for the open sea out past where the shore's storm stood (the seabed
        // there is shaped anew): every fourth sample
        var hs = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA1);
        int count = 0;
        for (float z = WorldLayout.MinZ; z <= WorldLayout.HalfSize; z += 2f * WorldLayout.Cell)
            for (float x = -WorldLayout.HalfSize; x <= WorldLayout.HalfSize; x += 2f * WorldLayout.Cell)
                if (-WorldLayout.CoastDist(x, z) < 290f) { hs.AppendData(BitConverter.GetBytes(hf.Height(x, z))); count++; }
        o.Add(("ground", new List<string> { $"{Convert.ToHexString(hs.GetHashAndReset())} {count}" }));
        var g = Harvest.Places(hf);
        o.Add(("finds", new[] { g.Woods, g.Sand, g.Deep, g.Summits, g.Ledges }.SelectMany((l, i) => (l ?? new List<P2>()).Select(p => $"{i} {P(p)}"))
            .Concat(g.Bushes.Select(b => $"{b.Item} {P(b.At)}")).ToList()));
        return o;
    }
}
