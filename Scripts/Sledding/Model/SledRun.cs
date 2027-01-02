// The sled run (engine-free): a track of packed snow from a shelf in the northern mountains down their wall to the snowy end of the valley, a kilometre
// of bends between banks, with wooden ramps to leap off and a wall of snow near its end to fly over (Leap). It is laid last of all on the finished ground (WorldGen.Generate), after the brooks and
// round everything the seed laid out (the same grid Headwaters looks round on), so no town, cave, brook, find or stone moves for it: only the
// ground along it is changed.
//
// Its way is found from the valley up (Search): steps of 16 m that turn by a sixteenth of a circle at most, so no bend is tighter than a sled can
// take, always rising within Gentle and Steep, where there is the least to cut away or bank up. Of all the shelves got to like that the top is the one that is high,
// far enough and cheap to get to. Then the levels are laid along it (Profile), and the ground is shaped (Dig): flat in the middle, banks at both
// sides, higher on the outside of the bends; a level place for the start at the top and one for Signe beside the finish.
//
// Along the run one goes by s, metres from the start gate; across it by d, to the right of the way down. Tests/ModelTest -- --sledding checks 30 seeds.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hearthwick.World;

namespace Hearthwick.Sledding.Model
{
    /// <summary>A wooden ramp on the run: where its lip is (metres along), how long and how high it is, half how wide.</summary>
    public readonly record struct SledRamp(float S, float Length, float Height, float HalfW);

    public sealed class SledRun
    {
        /// <summary>The run of the world that was generated last, or null: there is no way down (or the tests want none).</summary>
        public static SledRun Current { get; private set; }
        /// <summary>What laying it found (the tests print it).</summary>
        public static string Report = "";
        /// <summary>For the tests: lay none.</summary>
        public static bool Off;
        public static void Clear() { Current = null; Report = ""; }

        /// <summary>What the place is called.</summary>
        public static readonly string Name = Loc.N("The Long Slide");

        /// <summary>Half as wide as the packed snow in the middle is, and where the banks at its sides end.</summary>
        public const float Flat = 5f, Edge = 9.5f;
        /// <summary>How high the banks are, and how much higher on the outside of the tightest bend.</summary>
        const float BankRise = 1.5f, BendRise = 1.9f;
        /// <summary>How steep it is at the least and at the most.</summary>
        const float Gentle = 0.08f, Steep = 0.23f;
        /// <summary>Before the start gate and past the finish it runs on this far: room to stand, and to come to a stop.</summary>
        public const float Before = 12f, Outrun = 76f;
        const float Step = 16f;
        const int Ways = 16;

        /// <summary>Its middle and its level every metre, from Before metres behind the start gate on; how it bends (1 / radius, to the right: positive).</summary>
        public P2[] Way;
        public float[] Level, Bend;
        /// <summary>How far it is from the start gate to the finish.</summary>
        public float Length;
        public readonly List<SledRamp> Ramps = new();
        /// <summary>The level place beside the finish where Signe stands: its middle, its level; and the start's.</summary>
        public P2 Place, Top;
        public float PlaceLevel, TopLevel;
        /// <summary>The side of the run the place lies on (1: to the right of the way down).</summary>
        public int Hand = 1;
        public const float PlaceRadius = 11f, TopRadius = 11f;
        /// <summary>The leap: where the run breaks off over a wall of snow (metres along), so high. A sled flies off it.</summary>
        public float Leap;
        public const float LeapHeight = 4.2f;
        SegIndex index;

        public float Drop => LevelAt(0f) - LevelAt(Length);

        int I(float s, out float u)
        {
            float v = Math.Clamp(s + Before, 0f, Way.Length - 1.001f);
            int i = (int)v;
            u = v - i;
            return i;
        }
        public P2 At(float s) { int i = I(s, out float u); return Way[i] + (Way[i + 1] - Way[i]) * u; }
        public P2 Dir(float s) { int i = I(s, out _); return (Way[Math.Min(Way.Length - 1, i + 2)] - Way[Math.Max(0, i - 1)]).Normalized; }
        public float LevelAt(float s) { int i = I(s, out float u); return Level[i] + (Level[i + 1] - Level[i]) * u; }
        public float BendAt(float s) { int i = I(s, out float u); return Bend[i] + (Bend[i + 1] - Bend[i]) * u; }
        /// <summary>The place at s, d metres to the right of the way down.</summary>
        public P2 At(float s, float d) => At(s) + Dir(s).Right * d;
        /// <summary>The yaw that looks down it at s.</summary>
        public float Yaw(float s) { var d = Dir(s); return MathF.Atan2(-d.X, -d.Z); }

        /// <summary>Where along and across it a point is; false: nowhere near it.</summary>
        public bool Find(P2 p, out float s, out float d)
        {
            s = 0f; d = float.MaxValue;
            if (!index.Nearest(p, out float dist, out _, out float along)) return false;
            s = along - Before;
            d = (p - At(s)).Dot(Dir(s).Right) >= 0f ? dist : -dist;
            return true;
        }

        /// <summary>Is a point within so far of its banks, or of the places at either end?</summary>
        public bool Near(P2 p, float margin)
        {
            if ((p - Place).Length < PlaceRadius + margin || (p - Top).Length < TopRadius + margin) return true;
            return index.Nearest(p, out float dist, out _, out _) && dist < Edge + margin;
        }
        /// <summary>Is there a run there, within so far of its banks?</summary>
        public static bool Blocks(P2 p, float margin) => Current is { } r && r.Near(p, margin);

        /// <summary>A place for a start part of the way down: the straightest about there, off the ramps.</summary>
        public float Gate(float share)
        {
            float best = float.MaxValue, at = Length * share;
            for (float s = Length * (share - 0.1f); s < Length * (share + 0.1f); s += 4f)
            {
                float most = MathF.Abs(s - Length * share) * 0.00005f;
                for (float o = -8f; o <= 30f; o += 4f) most = MathF.Max(most, MathF.Abs(BendAt(s + o)));
                foreach (var r in Ramps) if (s > r.S - 45f && s < r.S + 24f) most += 1f;
                if (s > Leap - 90f) most += 1f;
                if (most < best) { best = most; at = s; }
            }
            return at;
        }

        /// <summary>Is the snow at a point packed so hard that nobody gets up it on foot or on a horse (they slip back: Slips)? The mountains are climbed
        /// (World/Cliffs.cs), and the run is to be no way round that. Its ends are level: there one walks about as anywhere.</summary>
        public bool Slippery(P2 p) => index.Nearest(p, out float dist, out _, out float along) && dist < Edge + 3f && along > Before + 9f && along < Before + Length - 12f;
        public static bool Slips(float x, float z) => Current is { } r && r.Slippery(new P2(x, z));

        /// <summary>Signe's place has a frame of its own: z = 0 in its middle, -z toward the run, x toward the finish (Hand: on whichever side it lies).
        /// PlaceYaw looks at the run.</summary>
        public float PlaceYaw { get { var f = Front; return MathF.Atan2(-f.X, -f.Z); } }
        P2 Front => Dir(Length + 14f).Right * -Hand;
        public P2 OnPlace(float x, float z) { var f = Front; return Place + f.Right * (-Hand * x) - f * z; }

        /// <summary>How much the snow is packed by runners here (0..1), and how much it is thrown up along the edge.</summary>
        public (float Middle, float Edge) Packed(P2 p)
        {
            float pad = MathF.Max(Noise.Smooth(PlaceRadius, PlaceRadius * 0.5f, (p - Place).Length), Noise.Smooth(TopRadius, TopRadius * 0.5f, (p - Top).Length)) * 0.6f;
            if (!index.Nearest(p, out float d, out _, out _) || d > Edge + 3f) return (pad, 0f);
            return (MathF.Max(pad, Noise.Smooth(Flat + 1.6f, Flat - 0.6f, d)), Noise.Smooth(Flat, Flat + 2.2f, d) * Noise.Smooth(Edge + 3f, Edge, d));
        }

        /// <summary>What nothing is put down on: circles (the world plan).</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            for (float s = -Before; s < Length + Outrun; s += 8f) yield return (At(s), Edge + 4f);
            yield return (Place, PlaceRadius + 2f);
            yield return (Top, TopRadius + 2f);
        }

        /// <summary>How high a ramp stands over the snow at s, d (0: no ramp there).</summary>
        public float RampAt(float s, float d)
        {
            foreach (var r in Ramps) if (s <= r.S && s > r.S - r.Length && MathF.Abs(d) < r.HalfW) return Lift(r, s);
            return 0f;
        }
        /// <summary>A ramp's planks over the snow under them, at s: curving up to its lip.</summary>
        public static float Lift(SledRamp r, float s) { float t = 1f - (r.S - s) / r.Length; return r.Height * t * (0.45f + 0.55f * t); }

        /// <summary>How steeply the ramp at s, d goes up over the snow (metres a metre; 0: none there).</summary>
        public float RampSlope(float s, float d)
        {
            foreach (var r in Ramps) if (s <= r.S && s > r.S - r.Length && MathF.Abs(d) < r.HalfW) return r.Height / r.Length * (0.45f + 1.1f * (1f - (r.S - s) / r.Length));
            return 0f;
        }

        // ---------------------------------------------------------------- laying it

        /// <summary>Lays it on the finished ground.</summary>
        public static void Lay(Heightfield hf)
        {
            var around = Headwaters.Around; var free = Headwaters.Free;
            Headwaters.Around = null; Headwaters.Free = null;
            Clear();
            if (Off || Headwaters.Plain || WorldLayout.StraightRim || around == null) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var g = new Ground(hf, around, free);
            long found = 0;
            var not = new List<string>();
            // (where the mountains are too rough for one it looks once more, and digs deeper)
            for (int loose = 0; loose < 2 && Current == null; loose++) foreach (var way in Search(g, loose))
            {
                if (not.Count == 0) found = sw.ElapsedMilliseconds;
                var r = new SledRun();
                if (!r.Make(hf, g, way, loose, out string why)) { not.Add(why); if (not.Count > 80) break; continue; }
                Current = r;
                break;
            }
            int goats = Current is { } run ? Cliffs.Dug(hf, p => run.Near(p, 46f)) : 0;
            Report = (Current is { } c ? $"from ({c.At(0f).X:0}, {c.At(0f).Z:0}), {c.LevelAt(0f):0} m up, {c.Length:0} m long, {c.Drop:0} m down to ({c.At(c.Length).X:0}, {c.At(c.Length).Z:0}), {c.Ramps.Count} ramps, cut {c.cut:0.0} m, banked up {c.fill:0.0} m{(goats > 0 ? $", {goats} herds' ledges gone" : "")}" : "NO RUN")
                + $" ({Seen}{(not.Count > 0 ? $"{not.Count} others would not do: {string.Join("; ", not.Distinct().Take(5))}; " : "")}{found} ms to look, {sw.ElapsedMilliseconds} ms in all)";
        }

        float cut, fill;
        static string Seen = "";

        /// <summary>The ground it is looked for on: a grid of 4 m with what it keeps off and the heights.</summary>
        sealed class Ground
        {
            public readonly Headwaters.Keeps K;
            public readonly bool[] No;
            public readonly float[] H;
            public Ground(Heightfield hf, Headwaters.Keeps k, bool[] free)
            {
                K = k; No = free; H = new float[free.Length];
                Parallel.For(0, k.D, iz =>
                {
                    for (int c = iz * k.W; c < (iz + 1) * k.W; c++)
                    {
                        var p = k.At(c);
                        H[c] = hf.Height(p.X, p.Z);
                        // (its banks reach out from its middle: farther off everything than a brook)
                        No[c] |= WorldLayout.RiverDist(p) < 26f || WorldLayout.RailDist(p, out _) < 40f || WorldLayout.Snow(p.X, p.Z) < 0.98f;
                    }
                });
                // (what is kept off is kept off by the whole width of it)
                var wide = new bool[No.Length];
                Parallel.For(0, k.D, iz =>
                {
                    for (int ix = 0; ix < k.W; ix++)
                    {
                        bool no = iz < 3 || ix < 3 || iz > k.D - 4 || ix > k.W - 4;
                        for (int dz = -2; dz <= 2 && !no; dz++) for (int dx = -2; dx <= 2 && !no; dx++) no = No[(iz + dz) * k.W + ix + dx];
                        wide[iz * k.W + ix] = no;
                    }
                });
                No = wide;
            }
            public bool Free(P2 p) => WorldLayout.Inside(p.X, p.Z, 60f) && p.Z < K.Z0 + (K.D - 1) * 4f && !No[K.Cell(p)];
            /// <summary>The height between the grid's points.</summary>
            public float At(P2 p)
            {
                float u = Math.Clamp((p.X - K.X0) / 4f, 0f, K.W - 1.001f), v = Math.Clamp((p.Z - K.Z0) / 4f, 0f, K.D - 1.001f);
                int ix = (int)u, iz = (int)v, i = iz * K.W + ix;
                u -= ix; v -= iz;
                return (H[i] * (1f - u) + H[i + 1] * u) * (1f - v) + (H[i + K.W] * (1f - u) + H[i + K.W + 1] * u) * v;
            }
        }

        struct Node { public P2 P; public float H, Cost, Len; public int From; }

        static P2 Heading(int w) { float a = w * MathF.Tau / Ways; return new P2(MathF.Sin(a), -MathF.Cos(a)); }

        /// <summary>Ways up from the valley, the best first: each from the end of the outrun to the back of the start.</summary>
        static IEnumerable<List<P2>> Search(Ground g, int loose)
        {
            const float cell = 10f;
            int w = (int)(2f * WorldLayout.HalfSize / cell) + 1, d = (int)(g.K.D * 4f / cell) + 1;
            int Key(P2 p, int way) => (Math.Clamp((int)((p.Z - g.K.Z0) / cell), 0, d - 1) * w + Math.Clamp((int)((p.X - g.K.X0) / cell), 0, w - 1)) * Ways + way;
            var nodes = new Node[w * d * Ways];
            for (int i = 0; i < nodes.Length; i++) nodes[i].Cost = float.MaxValue;
            var q = new PriorityQueue<int, float>();
            var towns = WorldLayout.Towns.Where(t => WorldLayout.Snowy(t)).ToList();
            var cable = CableCar.CableLine.Current;
            // the feet: level ground in the valley before the mountains' wall, with room to run out and for the place beside it, near where people are
            for (int iz = 0; iz < d; iz += 2)
                for (int ix = 0; ix < w; ix += 2)
                {
                    var p = new P2(g.K.X0 + ix * cell, g.K.Z0 + iz * cell);
                    float into = WorldLayout.Into(p.X, p.Z);
                    if (into > -24f || into < -190f || !g.Free(p)) continue;
                    float near = 400f;
                    foreach (var t in towns) near = MathF.Min(near, (t.Center - p).Length - t.Radius);
                    if (cable != null) near = MathF.Min(near, (cable.Bottom - p).Length);
                    for (int way = -5; way <= 5; way++)
                    {
                        int k = (way + Ways) % Ways;
                        var dir = Heading(k);
                        float h0 = g.At(p), lo = h0, hi = h0;
                        bool ok = true;
                        for (float s = -Outrun - 6f; s <= 0f && ok; s += 8f)
                            for (float x = -20f; x <= 20f && ok; x += 10f)
                            {
                                var o = p + dir * s + dir.Right * x;
                                ok = g.Free(o);
                                float h = g.At(o);
                                lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                            }
                        if (!ok || hi - lo > 7f) continue;
                        int key = Key(p, k);
                        float c = 0.3f * MathF.Max(0f, near) + 4f * (hi - lo);
                        if (c >= nodes[key].Cost) continue;
                        nodes[key] = new Node { P = p, H = (lo + hi) * 0.5f, Cost = c, From = -1 };
                        q.Enqueue(key, c);
                    }
                }
            int feet = q.Count;
            var tops = new List<(float Score, int Key)>();
            while (q.TryDequeue(out int a, out float ca))
            {
                var n = nodes[a];
                if (ca > n.Cost || n.Len > 1500f) continue;
                int way = a % Ways;
                if (n.Len > 760f - 160f * loose)
                {
                    float drop = n.H - Foot(nodes, a).H;
                    if (drop > 95f - 22f * loose) tops.Add((MathF.Min(drop, 150f) * 1.2f + 0.3f * MathF.Min(n.Len, 1100f) - 0.3f * MathF.Max(0f, n.Len - 1150f) - n.Cost * 0.5f, a));
                }
                for (int t = -1; t <= 1; t++)
                {
                    int k = (way + t + Ways) % Ways;
                    // (half of the turn before it, half after: an arc)
                    var dir = (Heading(way) + Heading(k)).Normalized;
                    var p = n.P + dir * Step;
                    if (!g.Free(p) || !g.Free(n.P + dir * (Step * 0.5f))) continue;
                    float mid = g.At(n.P + dir * (Step * 0.5f)), end = g.At(p), ahead = g.At(p + Heading(k) * Step);
                    float h = Math.Clamp(end * 0.6f + (ahead - Gentle * Step * 1.5f) * 0.4f, n.H + Gentle * Step, n.H + Steep * Step);
                    float Work(float ground, float level) { float o = ground - level; return o > 0f ? o * o * 0.05f + o * 0.35f : o * o * 0.11f - o * 0.5f; }
                    if (end - h > 15f + 11f * loose || h - end > 9f + 5f * loose || h - mid > 10f + 5f * loose) continue;
                    var side = dir.Right * 8f;
                    float tilt = MathF.Abs(g.At(p + side) - g.At(p - side));
                    float c = ca + 1.2f + Work(end, h) + Work(mid, (h + n.H) * 0.5f) + tilt * 0.35f + (t == 0 ? 0f : 0.5f) + 2.5f * Noise.Value(p.X / 60f, p.Z / 60f, WorldLayout.Seed + 433);
                    int key = Key(p, k);
                    if (c >= nodes[key].Cost) continue;
                    nodes[key] = new Node { P = p, H = h, Cost = c, Len = n.Len + Step, From = a };
                    q.Enqueue(key, c);
                }
            }
            Seen = $"{feet} feet, {tops.Count} tops, ";
            int tried = 0;
            var had = new List<(P2 Top, P2 Foot)>();
            foreach (var (_, key) in tops.OrderByDescending(t => MathF.Round(t.Score * 64f)).ThenBy(t => t.Key))
            {
                if (++tried > 4000) yield break;
                var way = new List<P2>();
                for (int k = key; k >= 0 && way.Count < 200; k = nodes[k].From) way.Add(nodes[k].P);
                way.Reverse();
                if (had.Any(h => (h.Top - way[^1]).Length < 30f && (h.Foot - way[0]).Length < 30f) || !Apart(way)) continue;
                // the outrun in front of it, the room behind the start at its end
                var first = Heading(Root(nodes, key) % Ways);
                way.Insert(0, way[0] - first * (Outrun * 0.5f)); way.Insert(0, way[0] - first * (Outrun * 0.5f));
                var last = Heading(key % Ways);
                var back = way[^1] + last * 30f;
                if (!g.Free(back)) continue;
                // (the start has to lie on something like a shelf)
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < 8; i++) { float h = g.At(way[^1] + last * 8f + new P2(MathF.Cos(i * 0.785f), MathF.Sin(i * 0.785f)) * 12f); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
                if (hi - lo > 15f + 9f * loose) continue;
                had.Add((way[^1], Foot(nodes, key).P));
                way.Add(back);
                yield return way;
            }
        }

        static int Root(Node[] n, int k) { while (n[k].From >= 0) k = n[k].From; return k; }
        static Node Foot(Node[] n, int k) => n[Root(n, k)];

        /// <summary>Does no stretch of it come near another?</summary>
        static bool Apart(List<P2> way)
        {
            for (int i = 0; i < way.Count; i++)
                for (int j = i + 6; j < way.Count; j++)
                    if ((way[i] - way[j]).Length < 46f) return false;
            return true;
        }

        bool Make(Heightfield hf, Ground g, List<P2> up, int loose, out string why)
        {
            why = null;
            // from the top down, rounded, a point a metre
            var pts = new List<P2>(up); pts.Reverse();
            pts = WorldLayout.Resample(WorldLayout.Chaikin(pts, 3), 1f);
            for (int pass = 0; pass < 3; pass++) pts = Smoothed(pts, 7);
            pts = WorldLayout.Resample(pts, 1f);
            // (a point a metre, whatever rounding it did)
            float whole = WorldLayout.PolyLength(pts);
            int n = (int)whole;
            Way = new P2[n + 1];
            float acc = 0f; int k = 0;
            for (int i = 0; i <= n; i++)
            {
                while (k < pts.Count - 2 && acc + (pts[k + 1] - pts[k]).Length < i) { acc += (pts[k + 1] - pts[k]).Length; k++; }
                float len = (pts[k + 1] - pts[k]).Length;
                Way[i] = pts[k] + (pts[k + 1] - pts[k]) * (len > 1e-4f ? Math.Clamp((i - acc) / len, 0f, 1f) : 0f);
            }
            Length = n - Before - Outrun - 18f;
            var turn = new float[n + 1];
            for (int i = 6; i <= n - 6; i++)
            {
                var a = (Way[i] - Way[i - 6]).Normalized; var b = (Way[i + 6] - Way[i]).Normalized;
                turn[i] = MathF.Asin(Math.Clamp(a.Dot(new P2(b.Z, -b.X)), -1f, 1f)) / 6f;
            }
            Bend = Blur(turn, 9);
            float tight = Bend.Max(MathF.Abs);
            if (tight > 1f / 24f) { why = $"a bend of {1f / tight:0} m"; return false; }
            index = new SegIndex(44f, -WorldLayout.MinZ);
            index.Add(0, Way);
            if (!Profile(g, loose, out why)) return false;
            if (!Places(hf, g, out why)) return false;
            if (!PutLeap()) { why = "nowhere to leap"; return false; }
            Dig(hf);
            PutRamps();
            return true;
        }

        static List<P2> Smoothed(List<P2> p, int r)
        {
            var o = new List<P2>(p);
            for (int i = 1; i < p.Count - 1; i++)
            {
                int m = Math.Min(r, Math.Min(i, p.Count - 1 - i));
                float x = 0f, z = 0f;
                for (int j = -m; j <= m; j++) { x += p[i + j].X; z += p[i + j].Z; }
                o[i] = new P2(x / (2 * m + 1), z / (2 * m + 1));
            }
            return o;
        }

        static float[] Blur(float[] a, int r)
        {
            var o = new float[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                int lo = Math.Max(0, i - r), hi = Math.Min(a.Length - 1, i + r);
                float s = 0f;
                for (int j = lo; j <= hi; j++) s += a[j];
                o[i] = s / (hi - lo + 1);
            }
            return o;
        }

        /// <summary>Its levels: as near the ground as a slope between Gentle and Steep allows (the least earth to move, worked out from the top
        /// down in steps of 4 m), level at the start, running out level past the finish.</summary>
        bool Profile(Ground g, int loose, out string why)
        {
            why = null;
            const int step = 4;
            const float dh = 0.16f;
            int n = (Way.Length - 1) / step + 1;
            int flat = (int)(Before / step) + 1, end = (int)((Before + Length) / step);
            var ground = new float[n];
            for (int i = 0; i < n; i++)
            {
                var p = Way[i * step];
                var side = Dir(i * step - Before).Right * 4f;
                ground[i] = (g.At(p) * 2f + g.At(p + side) + g.At(p - side)) * 0.25f;
            }
            // (heights are looked at in a band round a line of the ground that only falls)
            var line = new float[n];
            float h = ground[0];
            for (int i = 0; i < n; i++) { h = MathF.Min(h, ground[i]); line[i] = h; }
            const int band = 150;
            float top = ground[0] + band * dh * 0.5f;
            int levels = (int)((top - ground.Min() + band * dh) / dh) + 1;
            var cost = new float[levels]; var next = new float[levels];
            var by = new byte[n][];
            Array.Fill(cost, 0f);
            float Work(float gr, float l) { float o = gr - l; return o > 0f ? o * o : o * o * 2f; }
            for (int j = 0; j < levels; j++) cost[j] = Work(ground[0], top - j * dh);
            int g0 = (int)MathF.Ceiling(Gentle * step / dh), g1 = (int)(Steep * step / dh);
            for (int i = 1; i < n; i++)
            {
                by[i] = new byte[levels];
                int lo = i <= flat || i > end ? 0 : g0, hi = i <= flat ? 0 : i > end ? 1 : g1;
                for (int j = 0; j < levels; j++)
                {
                    float best = float.MaxValue; int w = 0;
                    for (int s = lo; s <= hi && j - s >= 0; s++) if (cost[j - s] < best) { best = cost[j - s]; w = s; }
                    by[i][j] = (byte)w;
                    next[j] = best == float.MaxValue ? best : best + Work(ground[i], top - j * dh);
                }
                (cost, next) = (next, cost);
            }
            int at = 0;
            for (int j = 1; j < levels; j++) if (cost[j] < cost[at]) at = j;
            if (cost[at] == float.MaxValue) { why = "no levels fit"; return false; }
            var lv = new float[Way.Length];
            var knots = new float[n];
            for (int i = n - 1; i >= 0; i--) { knots[i] = top - at * dh; if (i > 0) at -= by[i][at]; }
            for (int i = 0; i < Way.Length; i++) { float v = MathF.Min(i / (float)step, n - 1.001f); int a = (int)v; lv[i] = knots[a] + (knots[a + 1] - knots[a]) * (v - a); }
            Level = Blur(Blur(lv, 9), 7);
            cut = fill = 0f;
            for (int i = 0; i < n; i++) { float o = ground[i] - Level[Math.Min(Level.Length - 1, i * step)]; cut = MathF.Max(cut, o); fill = MathF.Max(fill, -o); }
            if (fill > 12f + 5f * loose || cut > 19f + 8f * loose) { why = $"cut {cut:0}, banked up {fill:0}"; return false; }
            if (Drop < 85f - 20f * loose) { why = $"only {Drop:0} m down"; return false; }
            // (and room for the cable car's cabins over it, and whoever goes down it)
            if (CableCar.CableLine.Current is { } rope)
                for (int i = 0; i < Way.Length; i++)
                {
                    var o = Way[i] - rope.Bottom;
                    float s = o.Dot(rope.Dir);
                    if (s > 0f && s < rope.Length && MathF.Abs(o.Dot(rope.Right)) < 14f && rope.RopeY(s) - CableCar.CableLine.Hang - Level[i] < 5f) { why = "under the cable car's cabins"; return false; }
                }
            return true;
        }

        /// <summary>The leap lies where the run comes out of the mountains' wall, on the straightest stretch there: what is above it is raised toward it.</summary>
        bool PutLeap()
        {
            float wall = -1f;
            for (float s = Length - 70f; s > Length * 0.4f; s -= 2f) { var p = At(s); if (WorldLayout.Into(p.X, p.Z) > 4f) { wall = s; break; } }
            if (wall < 0f) return false;
            float best = float.MaxValue;
            for (float s = MathF.Min(wall, Length - 80f); s > wall - 110f; s -= 3f)
            {
                float most = 0f;
                for (float o = -16f; o <= 34f; o += 4f) most = MathF.Max(most, MathF.Abs(BendAt(s + o)));
                most += (wall - s) * 0.00006f;
                if (most < best) { best = most; Leap = s; }
            }
            const float run = 80f;
            for (int i = 0; i < Level.Length; i++)
            {
                float s = i - Before;
                if (s > Leap || s < Leap - run) continue;
                float u = (s - Leap + run) / run;
                Level[i] += LeapHeight * u * u * (1.6f - 0.6f * u);
            }
            return true;
        }

        /// <summary>The level places: the start's, and Signe's beside the finish, on the side with the least to level (and off everything).</summary>
        bool Places(Heightfield hf, Ground g, out string why)
        {
            why = null;
            Top = At(-4f); TopLevel = LevelAt(-4f);
            float best = float.MaxValue;
            foreach (int hand in new[] { 1, -1 })
                foreach (float s in new[] { 14f, 20f, 8f })
                {
                    var c = At(Length + s, hand * (Edge + PlaceRadius - 1.5f));
                    float l = LevelAt(Length + s) + 0.35f, work = 0f;
                    bool ok = true;
                    for (int i = 0; i < 8 && ok; i++) for (float r = 4f; r < PlaceRadius + 3f; r += 4f) { var o = c + new P2(MathF.Cos(i * 0.785f), MathF.Sin(i * 0.785f)) * r; ok &= g.Free(o); work += MathF.Abs(g.At(o) - l); }
                    if (!ok || work >= best) continue;
                    best = work; Place = c; PlaceLevel = l; Hand = hand;
                }
            if (best == float.MaxValue) { why = "no room beside the finish"; return false; }
            return true;
        }

        /// <summary>The snow across it: how much higher than its middle it is d metres to the right, where it bends like this.</summary>
        static float Across(float d, float bend)
        {
            float a = MathF.Abs(d);
            // (in a bend the whole of it leans in a little, and the outer bank stands higher; bend > 0 turns right: the outside is the left)
            float lean = Math.Clamp(bend * 30f, -1f, 1f), outside = MathF.Max(0f, d > 0f ? -lean : lean);
            float t = Math.Clamp((a - Flat + 1f) / (Edge - Flat + 1f), 0f, 1f);
            return -lean * 0.055f * Math.Clamp(d, -Edge, Edge) + (BankRise + BendRise * outside) * t * t;
        }

        /// <summary>Shapes the ground: what stands in its way is cut away, what lies lower banked up.</summary>
        void Dig(Heightfield hf)
        {
            const float reach = 42f;
            int z0 = hf.SampleZ(Way.Min(p => p.Z) - reach), z1 = hf.SampleZ(Way.Max(p => p.Z) + reach);
            int x0 = hf.SampleX(Way.Min(p => p.X) - reach), x1 = hf.SampleX(Way.Max(p => p.X) + reach);
            Parallel.For(z0, z1 + 1, iz =>
            {
                for (int ix = x0; ix <= x1; ix++)
                {
                    var p = new P2(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
                    ref float h = ref hf.H[iz * hf.NX + ix];
                    float was = h;
                    if (Find(p, out float s, out float d))
                    {
                        float a = MathF.Abs(d), ends = Noise.Smooth(Length + Outrun + 14f, Length + Outrun - 6f, s);
                        // (past the finish the banks die away: one walks off it there)
                        float banks = MathF.Min(Noise.Smooth(Length + 10f, Length - 14f, s), Noise.Smooth(3f, 22f, s));
                        float l = LevelAt(s), across = Across(d, BendAt(s)) * banks;
                        if (a <= Edge) h += (l + across - h) * ends;
                        else
                        {
                            float e = a - Edge, crest = l + across;
                            float up = crest + e * 1.15f + MathF.Max(0f, e - 9f) * 1.6f, down = crest - 0.1f * MathF.Min(e, 2f) - MathF.Max(0f, e - 1.5f) * 1.3f;
                            h += (Math.Clamp(h, MathF.Min(down, up), up) - h) * ends;
                        }
                    }
                    h = Pad(h, p, Place, PlaceLevel, PlaceRadius, d);
                    h = Pad(h, p, Top, TopLevel, TopRadius, d);
                }
            });
        }

        static float Pad(float h, P2 p, P2 c, float level, float r, float d)
        {
            float o = (p - c).Length - r;
            if (o > 30f) return h;
            // (the run beside it stays the run)
            float own = Noise.Smooth(Flat - 1f, Edge, MathF.Abs(d));
            if (o <= 0f) return h + (level - h) * own;
            return h + (Math.Clamp(h, level - o * 0.6f - MathF.Max(0f, o - 9f) * 1.5f, level + o * 0.8f + MathF.Max(0f, o - 9f) * 1.5f) - h) * own;
        }

        /// <summary>The ramps: where it runs straight enough, well apart, with room to come down.</summary>
        void PutRamps()
        {
            for (float most = 0.0135f; Ramps.Count == 0 && most < 0.03f; most += 0.004f) PutRamps(most);
        }

        void PutRamps(float bends)
        {
            float last = 60f;
            for (float s = 130f; s < Length - 110f; s += 2f)
            {
                if (s - last < 150f || s > Leap - 75f && s < Leap + 75f) continue;
                float most = 0f;
                for (float o = -22f; o <= 34f; o += 4f) most = MathF.Max(most, MathF.Abs(BendAt(s + o)));
                if (most > bends || LevelAt(s) - LevelAt(s + 30f) < 3f) continue;
                Ramps.Add(new SledRamp(s, 7f, 1.25f, 3.2f));
                last = s;
            }
        }

        /// <summary>What is wrong with it (for the tests).</summary>
        public IEnumerable<string> Problems(Heightfield hf)
        {
            float worst = 0f, where = 0f, rough = 0f;
            for (float s = -6f; s < Length + Outrun - 8f; s += 1f)
                for (float d = -4f; d <= 4f; d += 2f)
                {
                    var p = At(s, d);
                    float banks = MathF.Min(Noise.Smooth(Length + 10f, Length - 14f, s), Noise.Smooth(3f, 22f, s));
                    if (MathF.Abs(s - Leap) < 5f) continue;
                    float o = MathF.Abs(hf.Height(p.X, p.Z) - LevelAt(s) - Across(d, BendAt(s)) * banks);
                    if (o > worst) { worst = o; where = s; }
                    rough = MathF.Max(rough, hf.Steepness(p.X, p.Z));
                }
            if (worst > 0.6f) yield return $"the snow is {worst:0.0} m off its level at {where:0} m";
            if (rough > 30f) yield return $"{rough:0} degrees steep on the run";
            foreach (var l in WorldLayout.Lots) if (Near(l.Center, 14f)) yield return $"it runs by {l.Name}";
            foreach (var b in Runestones.Model.RuneStones.Get(hf)) if (b.Cave < 0 && Near(b.At, 3f)) yield return "a rune stone stands in it";
            for (float s = 0f; s < Length; s += 4f)
            {
                var p = At(s);
                if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) { yield return $"water on it at {s:0} m"; break; }
                if (WorldLayout.Snow(p.X, p.Z) < 0.9f) { yield return $"no snow at {s:0} m"; break; }
                if (WorldLayout.Storm(p.X, p.Z) > 0f) { yield return $"it runs into the storm at {s:0} m"; break; }
            }
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < 12; i++) for (float r = 0f; r < PlaceRadius; r += 2f) { var o = Place + new P2(MathF.Cos(i * 0.52f), MathF.Sin(i * 0.52f)) * r; if (Find(o, out _, out float d) && MathF.Abs(d) < Edge) continue; float h = hf.Height(o.X, o.Z); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
            if (hi - lo > 0.8f) yield return $"Signe's place is {hi - lo:0.0} m out of level";
            if (Ramps.Count < 1) yield return "no ramps";
        }
    }
}
