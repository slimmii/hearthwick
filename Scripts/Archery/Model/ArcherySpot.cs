// Where the archery range lies (engine-free): in a wood outside Hearthwick, a clearing with four lanes, from the seed and the generated
// ground, so in the same place in every game of a world. Its own frame: x across, the archers on the line at z = 0 shooting along -z, the
// stall and the board behind them (+z), from where a trodden path runs to the nearest road, a signpost at its end. Nothing is levelled: a
// place is looked for where the ground is even enough by itself. The world plan, the plants, the players' plots and the town's wall keep off it.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Trade.Model;
using Hearthwick.World;

namespace Hearthwick.Archery.Model
{
    public sealed class ArcherySpot
    {
        /// <summary>It reaches so far to either side, behind the line, and down the range (the last targets, the bank behind them).</summary>
        public const float HalfW = 10f, Back = 8.5f, Deep = 33.5f;
        /// <summary>The lanes' middles: the two in the middle are the players', the outer two those of who shoots there every day.</summary>
        public const int Lanes = 4;
        public const float LaneW = 4.7f;
        public static float LaneX(int lane) => (lane - (Lanes - 1) * 0.5f) * LaneW;
        public static readonly int[] PlayerLanes = { 1, 2 }, RivalLanes = { 0, 3 };
        /// <summary>How far off the targets of a lane are, how far beside its middle (so none hides another) and how high their gold is.</summary>
        public static readonly float[] Distances = { 12f, 20f, 30f }, Aside = { -1.25f, 0f, 1.5f }, High = { 0.95f, 1.1f, 1.35f };
        /// <summary>The stall (its middle), who keeps it, who comes to them, the board with the names.</summary>
        public static readonly P2 Stall = new(3.3f, 5.9f), Keeper = new(3.3f, 5.5f), Customer = new(3.3f, 3.2f), Board = new(-2.6f, 6.4f);
        /// <summary>Where the path comes in.</summary>
        public static readonly P2 Gate = new(-6f, Back);
        /// <summary>Half as wide as the path is trodden.</summary>
        public const float PathHalf = 0.85f;

        public P2 At;
        public float Yaw;
        /// <summary>The path, from the range to the edge of the road; the signpost beside its end.</summary>
        public P2[] Path = Array.Empty<P2>();
        public P2 Sign;
        /// <summary>How thick the wood is round it (0..1).</summary>
        public float Wood;

        public P2 ToWorld(P2 p) => TraderSpot.Place(At, Yaw, p);
        public P2 Local(P2 w)
        {
            var d = w - At;
            return new P2(d.Dot(ToWorld(new P2(1f, 0f)) - At), d.Dot(ToWorld(new P2(0f, 1f)) - At));
        }
        public P2 TargetAt(int lane, int i) => ToWorld(new P2(LaneX(lane) + Aside[i], -Distances[i]));
        public P2 LineAt(int lane) => ToWorld(new P2(LaneX(lane), 0f));

        /// <summary>How far a point is from the range (0: in it).</summary>
        public float Dist(P2 w)
        {
            var p = Local(w);
            float ox = MathF.Max(0f, MathF.Abs(p.X) - HalfW), oz = MathF.Max(0f, MathF.Max(p.Z - Back, -Deep - p.Z));
            return MathF.Sqrt(ox * ox + oz * oz);
        }
        /// <summary>... and from the middle of its path.</summary>
        public float PathDist(P2 w)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < Path.Length; i++) best = MathF.Min(best, WorldLayout.SegDist(w, Path[i], Path[i + 1], out _));
            return best;
        }
        /// <summary>Is a point within so many metres of the range or its path?</summary>
        public bool Near(P2 w, float margin) => (w - At).Length < 130f + margin && (Dist(w) <= margin || PathDist(w) <= PathHalf + margin);

        /// <summary>How trodden the ground is (0..1): the line and the room behind it, the lanes, the way to the targets, the path.</summary>
        public float Trodden(P2 w)
        {
            if ((w - At).Length > 130f) return 0f;
            var p = Local(w);
            // (wider than one walks: the ground has a colour every two metres)
            float t = 1f - Noise.Smooth(0.7f, PathHalf + 1.25f, PathDist(w));
            // (where people stand: along the line, before the stall and the board)
            t = MathF.Max(t, (1f - Noise.Smooth(7.2f, 9.4f, MathF.Abs(p.X))) * (1f - Noise.Smooth(0.5f, 2.2f, MathF.Abs(p.Z - 0.6f))));
            t = MathF.Max(t, 1f - Noise.Smooth(1f, 3.2f, (p - Customer).Length)); t = MathF.Max(t, 1f - Noise.Smooth(0.8f, 2.6f, (p - (Board + new P2(0f, -1.6f))).Length));
            t = MathF.Max(t, 1f - Noise.Smooth(0.4f, 1.5f, WorldLayout.SegDist(p, Gate, new P2(-2.6f, 2.6f), out _)));
            // (and the way each goes to fetch their arrows)
            for (int l = 0; l < Lanes; l++)
            {
                P2 a = new(LaneX(l), 0f);
                for (int i = 0; i < Distances.Length; i++)
                {
                    P2 b = new(LaneX(l) + Aside[i], -Distances[i] + 0.7f);
                    t = MathF.Max(t, 0.7f * (1f - Noise.Smooth(0.15f, 0.75f, WorldLayout.SegDist(p, a, b, out _))));
                    t = MathF.Max(t, 0.9f * (1f - Noise.Smooth(0.5f, 1.3f, (p - b).Length)));
                    a = b;
                }
            }
            return t;
        }

        /// <summary>Circles that cover it and its path.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            for (float x = -8f; x <= 8.01f; x += 4f) for (float z = -Deep + 2f; z <= Back - 1f; z += 3.95f) yield return (ToWorld(new P2(x, z)), 2.85f);
            for (int i = 0; i + 1 < Path.Length; i++)
            {
                var d = Path[i + 1] - Path[i];
                int n = Math.Max(1, (int)MathF.Ceiling(d.Length / 1.5f));
                for (int k = 0; k <= n; k++) yield return (Path[i] + d * (k / (float)n), 1.2f);
            }
            yield return (Sign, 0.7f);
        }

        // ---------------------------------------------------------------- where

        static ArcherySpot cached;
        static int cachedSeed = int.MinValue;
        static readonly object finding = new();

        /// <summary>What the place is called (WorldLayout.RegionAt).</summary>
        public static readonly string Name = Loc.N("The Archery Range");
        /// <summary>The range, if it has been looked for already.</summary>
        public static ArcherySpot Known => System.Threading.Volatile.Read(ref cachedSeed) == WorldLayout.Seed ? cached : null;

        /// <summary>The range of the world being played (looked for once per world), or null: there is no room for one.</summary>
        public static ArcherySpot Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed) return cached;
            // (the ground is painted by many threads at once, and asks it)
            lock (finding)
            {
                if (cachedSeed == WorldLayout.Seed) return cached;
                cached = Find(hf);
                System.Threading.Volatile.Write(ref cachedSeed, WorldLayout.Seed);
                return cached;
            }
        }

        /// <summary>So far from Hearthwick's middle it is, at least and at most; so long its path may be.</summary>
        public const float Least = 235f, Far = 520f, PathMost = 110f;

        public static ArcherySpot Find(Heightfield hf)
        {
            var home = WorldLayout.Hearthwick.Center;
            var keep = new List<(P2 C, float R)>();
            foreach (var t in TraderSpots.Get(hf)) keep.Add((t.At, TraderSpot.Clear + 4f));
            foreach (var s in Friends.Model.Shops.Get(hf)) keep.Add((s.At, TraderSpot.Clear + 4f));
            if (Carriages.Model.CarriageYard.Get(hf) is { } yard) foreach (var (c, r) in yard.Footprints()) keep.Add((c, r + 6f));
            if (Records.Model.RecordSpot.Get(hf) is { } rec) foreach (var (c, r) in rec.Footprints()) keep.Add((c, r + 6f));
            if (Moonlight.Model.LilyGrove.Get(hf) is { } grove) keep.Add((grove.Bank, 30f));
            foreach (var m in Boats.Model.Moorings.Get(hf)) keep.Add((m.Bank, 5f));
            var finds = Harvest.Places(hf);
            foreach (var b in finds.Bushes) keep.Add((b.At, 2.5f));
            foreach (var p in finds.Woods) keep.Add((p, 2.5f));
            foreach (var s in Runestones.Model.RuneStones.Get(hf)) if (s.Cave < 0) keep.Add((s.At, Runestones.Model.RuneStone.Clear + 6f));
            keep.RemoveAll(k => (k.C - home).Length > Far + 140f);

            // (how thick the wood is, looked up once every few metres: it is asked for sixteen ways at every place)
            int cells = (int)(2f * (Far + 60f) / Patch) + 2;
            var woods = new float[cells, cells];
            for (int i = 0; i < cells; i++) for (int j = 0; j < cells; j++) woods[i, j] = float.NaN;
            float WoodAt(P2 p)
            {
                int i = Math.Clamp((int)((p.X - home.X + Far + 60f) / Patch), 0, cells - 1), j = Math.Clamp((int)((p.Z - home.Z + Far + 60f) / Patch), 0, cells - 1);
                if (float.IsNaN(woods[i, j])) woods[i, j] = Woods.At(home.X - Far - 60f + (i + 0.5f) * Patch, home.Z - Far - 60f + (j + 0.5f) * Patch);
                return woods[i, j];
            }

            ArcherySpot best = null;
            float bestScore = float.MaxValue;
            for (float x = -Far; x <= Far; x += 7f)
                for (float z = -Far; z <= Far; z += 7f)
                {
                    var at = home + new P2(x, z);
                    float far = (at - home).Length;
                    // (in the woods: the better for being in the thick of them, and not too long a walk)
                    if (far < Least || far > Far || far * 0.12f >= bestScore || WoodAt(at) < 0.35f || WorldLayout.Snowy(at)) continue;
                    if (!WorldLayout.Inside(at.X, at.Z, 90f) || WorldLayout.NearestLot(at, out float lot) is not null && lot < 22f) continue;
                    for (int k = 0; k < 16; k++)
                    {
                        var y = new ArcherySpot { At = at, Yaw = k * MathF.Tau / 16f };
                        float wood = y.Around(WoodAt);
                        float score = far * 0.12f + (1f - wood) * 90f;
                        if (wood < 0.45f || score >= bestScore) continue;
                        float rough = y.Rough(hf, keep);
                        if (float.IsNaN(rough)) continue;
                        score += rough * 9f;
                        if (score >= bestScore || !y.Lead(hf, keep, out float way)) continue;
                        score += way * 0.25f;
                        if (score >= bestScore) continue;
                        bestScore = score; y.Wood = wood;
                        best = y;
                    }
                }
            return best;
        }

        const float Patch = 5f;

        /// <summary>How thick the wood is round the clearing.</summary>
        float Around(Func<P2, float> wood)
        {
            float sum = 0f; int n = 0;
            void Add(float x, float z) { sum += wood(ToWorld(new P2(x, z))); n++; }
            for (float z = -Deep - 6f; z <= Back + 6f; z += 9f) { Add(-HalfW - 6f, z); Add(HalfW + 6f, z); }
            foreach (float x in new[] { -6f, 0f, 6f }) { Add(x, -Deep - 7f); Add(x, Back + 7f); }
            return sum / n;
        }

        /// <summary>How much the ground rises or falls per metre.</summary>
        static float Steep(Heightfield hf, P2 p)
        {
            float x = (Boats.Model.Moorings.Ground(hf, p.X + 1f, p.Z) - Boats.Model.Moorings.Ground(hf, p.X - 1f, p.Z)) * 0.5f, z = (Boats.Model.Moorings.Ground(hf, p.X, p.Z + 1f) - Boats.Model.Moorings.Ground(hf, p.X, p.Z - 1f)) * 0.5f;
            return MathF.Sqrt(x * x + z * z);
        }

        static float G(Heightfield hf, P2 p) => Boats.Model.Moorings.Ground(hf, p.X, p.Z);

        /// <summary>How uneven the ground is (metres), or NaN: something is in the way, or one could not stand, walk or shoot there.</summary>
        float Rough(Heightfield hf, List<(P2 C, float R)> keep)
        {
            float line = G(hf, At), lo = line, hi = line;
            // (from coarse to fine: most places fail at once)
            foreach (float step in new[] { 8f, 2.5f })
                for (float z = -Deep; z <= Back + 0.01f; z += step)
                    for (float x = -HalfW; x <= HalfW + 0.01f; x += step)
                    {
                        var p = ToWorld(new P2(x, z));
                        float h = G(hf, p) - line;
                        // where people stand it is as good as level, down the range it may fall and rise a little
                        bool stands = z > -2.5f && z < 7.6f && MathF.Abs(x) < 8.5f;
                        if (stands ? MathF.Abs(h) > 0.55f : h is > 2.4f or < -1.6f) return float.NaN;
                        if (stands) { lo = MathF.Min(lo, h + line); hi = MathF.Max(hi, h + line); }
                        if (Steep(hf, p) > 0.4f) return float.NaN;
                        if (!Free(hf, p, 7f)) return float.NaN;
                    }
            foreach (var (c, r) in keep) if (Dist(c) < r) return float.NaN;
            // from every line every gold is seen: the ground stays well under the arrow's way
            for (int l = 0; l < Lanes; l++)
                for (int i = 0; i < Distances.Length; i++)
                {
                    P2 a = LineAt(l), b = TargetAt(l, i);
                    float ya = G(hf, a) + 0.85f, yb = G(hf, b) + High[i];
                    for (float t = 0.05f; t < 0.99f; t += 0.05f) if (G(hf, a + (b - a) * t) + 0.45f > ya + (yb - ya) * t && t < 0.93f) return float.NaN;
                }
            return hi - lo + MathF.Abs(G(hf, ToWorld(new P2(0f, -Distances[^1]))) - line) * 0.5f;
        }

        static bool Free(Heightfield hf, P2 p, float road)
        {
            if (WorldLayout.RoadEdgeDist(p) < road || WorldLayout.RiverEdgeDist(p) < 7f || WorldLayout.RailDist(p) < 14f || WorldLayout.PlazaEdgeDist(p, out _) < 12f) return false;
            if (WorldLayout.FieldAt(p, 3f) != null || WorldLayout.SiteAt(p, 3f) != null || (p - WorldLayout.RanchCenter).Length < WorldLayout.RanchRadius + 8f) return false;
            foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom && WorldLayout.LotDist(p, l) < 6f) return false;
            return Boats.Model.Moorings.Depth(hf, p.X, p.Z) <= 0f;
        }

        /// <summary>Lays the path to the nearest road that can be walked to; false where there is none.</summary>
        bool Lead(Heightfield hf, List<(P2 C, float R)> keep, out float length)
        {
            P2 from = ToWorld(Gate);
            length = float.MaxValue;
            P2 end = default, along = default;
            foreach (var road in WorldLayout.Roads)
            {
                if (road.Width < 3f) continue;
                for (int i = 0; i + 1 < road.Points.Count; i++)
                {
                    P2 a = road.Points[i], b = road.Points[i + 1];
                    float d = WorldLayout.SegDist(from, a, b, out float t) - road.Width * 0.5f;
                    if (d >= length || d > PathMost) continue;
                    var on = a + (b - a) * Math.Clamp(t, 0f, 1f);
                    var way = (on - from).Normalized;
                    // (it leaves the range behind it, not through it)
                    if (Local(from + way).Z < Back - 0.35f) continue;
                    length = d; end = on - way * (road.Width * 0.5f - 0.4f); along = (b - a).Normalized;
                }
            }
            if (length > PathMost) return false;
            // (a little bent, as paths are)
            var side = (end - from).Right.Normalized;
            float bend = MathF.Min(4f, length * 0.09f), last = G(hf, from);
            const int n = 10;
            Path = new P2[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; Path[i] = from + (end - from) * t + side * (bend * MathF.Sin(t * MathF.Tau * 0.75f) * MathF.Sin(t * MathF.PI)); }
            for (float t = 0f; t < n - 0.01f; t += 0.25f)
            {
                var p = Path[(int)t] + (Path[(int)t + 1] - Path[(int)t]) * (t - (int)t);
                if (Steep(hf, p) > 0.55f || WorldLayout.RiverEdgeDist(p) < 2f || WorldLayout.RailDist(p) < 5f || Boats.Model.Moorings.Depth(hf, p.X, p.Z) > 0f || WorldLayout.FieldAt(p, 1f) != null || WorldLayout.SiteAt(p, 1f) != null) return false;
                foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom && WorldLayout.LotDist(p, l) < 2f) return false;
                foreach (var (c, r) in keep) if ((c - p).Length < MathF.Min(r, 3f)) return false;
            }
            // the signpost: on the verge, beside where the path leaves the road
            var back = (Path[n - 1] - Path[n]).Normalized;
            foreach (float s in new[] { 1f, -1f })
            {
                Sign = end + back * 1.1f + along * (s * 1.7f);
                if (WorldLayout.RoadEdgeDist(Sign) > 0.3f) break;
            }
            return true;
        }

        /// <summary>What is wrong with it (for the tests).</summary>
        public static IEnumerable<string> Problems(Heightfield hf)
        {
            if (Get(hf) is not { } y) { yield return "no room for the archery range"; yield break; }
            if (y.Wood < 0.5f) yield return $"the range hardly lies in a wood ({y.Wood:0.00})";
            foreach (var l in WorldLayout.Lots) if (y.Footprints().Any(f => WorldLayout.LotDist(f.C, l) < f.R)) yield return $"the range lies on {l.Name}";
            foreach (var s in Runestones.Model.RuneStones.Get(hf)) if (s.Cave < 0 && y.Near(s.At, 1f)) yield return "a rune stone stands on the range";
            if (WorldLayout.RoadEdgeDist(y.Path[^1]) > 0.1f) yield return "the path does not reach the road";
            if (WorldLayout.RoadEdgeDist(y.Sign) < 0.1f) yield return "the signpost stands on the road";
            foreach (var b in WorldLayout.Roads) for (int i = 0; i + 1 < b.Points.Count; i++) if (WorldLayout.SegDist(y.At, b.Points[i], b.Points[i + 1], out _) < Back) { yield return "a road runs over the range"; break; }
        }
    }
}
