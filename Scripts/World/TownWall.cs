// The walls round towns that stand (or are being built) in this world: the line each follows, as posts (gates on the roads, round
// towers where it bends) with straight stretches between them, and what everything else asks about it: how far off its stone is, whether
// a straight way goes through it, whether somebody is inside. Where one runs is worked out when it is founded (Projects/Model/WallRoute.cs)
// and kept with the project, so nothing built later moves it; what stands of it when is Projects/Model/WallPlan.cs. It changes no
// ground. Engine-free; the list is swapped as a whole, so any thread may ask.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.World
{
    /// <summary>A gatehouse, a tower with a room and a hat, one that is open to the sky.</summary>
    public enum WallPostKind { Gate, Hat, Open }

    /// <summary>A post of a wall. Out: away from the town (a gate: along its road); Walk: how high one walks on it; Road: a gate's road.</summary>
    public sealed class WallPost
    {
        public WallPostKind Kind;
        public P2 At, Out;
        public float Walk, Road;
        public bool Gate => Kind == WallPostKind.Gate;

        /// <summary>A gate's own frame: x across, z toward the town (its front looks along -z).</summary>
        public P2 Local(P2 p) { var d = p - At; return new P2(d.Dot(new P2(-Out.Z, Out.X)), -d.Dot(Out)); }
        public P2 World(float x, float z) => At + new P2(-Out.Z, Out.X) * x - Out * z;
        /// <summary>The yaw at which a thing's front (-z) looks outwards.</summary>
        public float Yaw => MathF.Atan2(-Out.X, -Out.Z);
        /// <summary>Where the wall leaves it toward a point: a tower's middle, a gate's shoulder on that side.</summary>
        public P2 Port(P2 to) => Gate ? World(Local(to).X > 0f ? TownWall.Shoulder : -TownWall.Shoulder, 0f) : At;
    }

    /// <summary>A straight stretch of a wall from one post to the next, on its middle line; the heights one walks at.</summary>
    public sealed class WallRun
    {
        public int Index, From, To;
        public P2 A, C, U, Out;
        public float Long, YA, YC;
        /// <summary>Stairs up from the town along it: at its beginning (1), at its end (2), or none; how far along they reach.</summary>
        public int Stair;
        public float StairLong;
        /// <summary>So far in from either end it is still within its post, and level with that one's floor (or there is a step in its door).</summary>
        public float LevelA, LevelC;
        public float WalkAt(float s) => YA + (YC - YA) * Math.Clamp((s - LevelA) / MathF.Max(1f, Long - LevelA - LevelC), 0f, 1f);
        public P2 At(float s, float o = 0f) => A + U * s + Out * o;
    }

    public sealed class TownWall
    {
        /// <summary>How high one walks over the ground, half how thick the wall is, how far the planks reach out over the town, the wall's foot.</summary>
        public const float High = 5.2f, Half = 1.1f, Inner = 1.72f, Foot = 1.45f;
        /// <summary>The towers' radius (with a hat, open to the sky) and what their foot adds.</summary>
        public const float HatR = 2.75f, OpenR = 2.95f, FootR = 0.36f;
        /// <summary>A gate: its two drums (so far off the road's middle, so far out before the wall, their radius), the shoulders behind them
        /// where the wall joins, half the way through it, half how deep it is.</summary>
        public const float DrumX = 5.05f, DrumZ = -2.2f, DrumR = 2.05f, Shoulder = 5.65f, ShoulderR = 1.78f, Way = 2.9f, Deep = 2.4f;
        /// <summary>The stairs: how far out their middle is from the wall's, half how wide.</summary>
        public const float StairOut = 1.9f, StairHalf = 0.72f;

        public string Town;
        public readonly List<WallPost> Posts = new();
        public readonly List<WallRun> Runs = new();
        /// <summary>What a stretch from post i to the next has of stairs (WallRoute): which end, how long.</summary>
        public readonly List<(int End, float Long)> Stairs = new();
        float x0, z0, x1, z1;
        P2[] ring;
        (int A, bool Gate)[] sides;

        public IEnumerable<WallPost> Gates => Posts.Where(p => p.Gate);
        public float Length => Runs.Sum(r => r.Long);
        public P2 Middle => new((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
        /// <summary>The world rectangle it lies in.</summary>
        public (float X0, float Z0, float X1, float Z1) Bounds => (x0, z0, x1, z1);

        /// <summary>Works out the stretches between the posts.</summary>
        public TownWall Join()
        {
            Runs.Clear();
            int n = Posts.Count;
            float area = 0f;
            for (int i = 0; i < n; i++) { var a = Posts[i].At; var b = Posts[(i + 1) % n].At; area += a.X * b.Z - b.X * a.Z; }
            var line = new List<P2>();
            var kinds = new List<(int, bool)>();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                P2 a = Posts[i].Port(Posts[j].At), c = Posts[j].Port(Posts[i].At);
                var u = (c - a).Normalized;
                var r = new WallRun { Index = i, From = i, To = j, A = a, C = c, U = u, Out = area > 0f ? u.Right * -1f : u.Right, Long = (c - a).Length, YA = Posts[i].Walk, YC = Posts[j].Walk, LevelA = LevelOf(Posts[i].Kind), LevelC = LevelOf(Posts[j].Kind) };
                if (i < Stairs.Count) (r.Stair, r.StairLong) = Stairs[i];
                Runs.Add(r);
                if (Posts[i].Gate) { line.Add(Posts[i].Port(Posts[(i + n - 1) % n].At)); kinds.Add((i, true)); }
                line.Add(a); kinds.Add((i, false));
            }
            ring = line.ToArray(); sides = kinds.ToArray();
            x0 = Posts.Min(p => p.At.X) - 9f; x1 = Posts.Max(p => p.At.X) + 9f; z0 = Posts.Min(p => p.At.Z) - 9f; z1 = Posts.Max(p => p.At.Z) + 9f;
            return this;
        }

        /// <summary>A tower's radius at its foot.</summary>
        public static float RadiusOf(WallPostKind k) => (k == WallPostKind.Hat ? HatR : OpenR) + FootR;

        /// <summary>How far from a post's middle (a gate's shoulder) a stretch of the wall begins.</summary>
        public static float LevelOf(WallPostKind k) => k switch { WallPostKind.Hat => 2.1f, WallPostKind.Open => 2.35f, _ => 0.45f };

        static float Seg(P2 p, P2 a, P2 u, float len) { var d = p - a; float s = Math.Clamp(d.Dot(u), 0f, len); return (d - u * s).Length; }
        static float Box(float x, float z, float x0, float x1, float z0, float z1) { float dx = MathF.Max(MathF.Max(x0 - x, x - x1), 0f), dz = MathF.Max(MathF.Max(z0 - z, z - z1), 0f); return MathF.Sqrt(dx * dx + dz * dz); }

        /// <summary>How far p is from what stands of it (0 in it; far more than `within` off: float.MaxValue). way: the ways through its gates
        /// count as part of it (nothing is to stand in them), else they are open.</summary>
        public float Dist(P2 p, float within, bool way = true)
        {
            if (p.X < x0 - within || p.X > x1 + within || p.Z < z0 - within || p.Z > z1 + within) return float.MaxValue;
            float best = float.MaxValue;
            foreach (var r in Runs)
            {
                best = MathF.Min(best, Seg(p, r.A, r.U, r.Long) - Foot);
                if (r.Stair == 0) continue;
                var d = p - r.A;
                float s = d.Dot(r.U), o = -d.Dot(r.Out);
                best = MathF.Min(best, r.Stair == 1 ? Box(s, o, 0f, r.StairLong, 0f, StairOut + StairHalf) : Box(s, o, r.Long - r.StairLong, r.Long, 0f, StairOut + StairHalf));
            }
            foreach (var q in Posts)
            {
                if (!q.Gate) { best = MathF.Min(best, (p - q.At).Length - RadiusOf(q.Kind)); continue; }
                var l = q.Local(p);
                float x = MathF.Abs(l.X);
                if (x > 9f + within) continue;
                best = MathF.Min(best, new P2(x - DrumX, l.Z - DrumZ).Length - DrumR - FootR);
                best = MathF.Min(best, new P2(x - Shoulder, l.Z).Length - ShoulderR - 0.1f);
                best = MathF.Min(best, Box(x, l.Z, Way - 0.2f, DrumX, -Deep, Deep));
                if (way) best = MathF.Min(best, Box(x, l.Z, 0f, Way, DrumZ - DrumR, Deep + 0.9f));
            }
            return best > within ? float.MaxValue : MathF.Max(0f, best);
        }

        /// <summary>Is a point on the town's side of it?</summary>
        public bool Inside(P2 p)
        {
            if (p.X < x0 || p.X > x1 || p.Z < z0 || p.Z > z1) return false;
            bool odd = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                if (ring[i].Z > p.Z != ring[j].Z > p.Z && p.X < (ring[j].X - ring[i].X) * (p.Z - ring[i].Z) / (ring[j].Z - ring[i].Z) + ring[i].X) odd = !odd;
            return odd;
        }

        /// <summary>Does the straight way from a to b go through its stone? (Through the middle of a gate it does not.)</summary>
        public bool Between(P2 a, P2 b)
        {
            if (MathF.Max(a.X, b.X) < x0 || MathF.Min(a.X, b.X) > x1 || MathF.Max(a.Z, b.Z) < z0 || MathF.Min(a.Z, b.Z) > z1) return false;
            var d = b - a;
            for (int i = 0; i < ring.Length; i++)
            {
                var p = ring[i]; var e = ring[(i + 1) % ring.Length] - p;
                float den = d.X * e.Z - d.Z * e.X;
                if (MathF.Abs(den) < 1e-6f) continue;
                var w = p - a;
                float t = (w.X * e.Z - w.Z * e.X) / den, s = (w.X * d.Z - w.Z * d.X) / den;
                if (t < 0f || t > 1f || s < 0f || s > 1f) continue;
                if (!sides[i].Gate || MathF.Abs(s - 0.5f) * e.Length > Way - 0.55f) return true;
            }
            return false;
        }

        /// <summary>Where somebody who walks straight ahead goes first to get from a to b: through the gate that is least out of the way, before
        /// it and then out on its other side (b itself where no wall is between).</summary>
        public static P2 Through(P2 a, P2 b)
        {
            foreach (var w in all)
            {
                if (!w.Between(a, b)) continue;
                var g = w.Gates.OrderBy(q => (q.At - a).Length + (q.At - b).Length).First();
                var far = g.World(0f, w.Inside(b) ? 6.5f : -8f);
                return w.Between(a, far) ? g.World(0f, w.Inside(a) ? 6.5f : -8f) : far;
            }
            return b;
        }

        /// <summary>The gate nearest to a point.</summary>
        public WallPost GateBy(P2 p) => Gates.OrderBy(g => (g.At - p).Length).First();

        // ---- kept with the project

        static float R(float v) => MathF.Round(v, 3);
        public JsonObject ToJson() => new()
        {
            ["town"] = Town,
            ["posts"] = new JsonArray(Posts.Select(p => (JsonNode)new JsonArray((int)p.Kind, R(p.At.X), R(p.At.Z), MathF.Round(p.Out.X, 5), MathF.Round(p.Out.Z, 5), R(p.Walk), R(p.Road))).ToArray()),
            ["stairs"] = new JsonArray(Stairs.Select(s => (JsonNode)new JsonArray(s.End, R(s.Long))).ToArray()),
        };

        public static TownWall FromJson(JsonNode n)
        {
            if (n is not JsonObject o || o["posts"] is not JsonArray { Count: >= 4 } posts) return null;
            var w = new TownWall { Town = (string)o["town"] };
            foreach (var q in posts)
                w.Posts.Add(new WallPost { Kind = (WallPostKind)(int)q[0], At = new P2((float)q[1], (float)q[2]), Out = new P2((float)q[3], (float)q[4]), Walk = (float)q[5], Road = (float)q[6] });
            foreach (var s in o["stairs"] as JsonArray ?? new JsonArray()) w.Stairs.Add(((int)s[0], (float)s[1]));
            return w.Join();
        }

        // ---- those of this world

        static volatile TownWall[] all = Array.Empty<TownWall>();
        public static IReadOnlyList<TownWall> All => all;
        public static void Add(TownWall w) { if (!all.Contains(w)) all = all.Append(w).ToArray(); }
        public static void Remove(TownWall w) => all = all.Where(x => x != w).ToArray();
        public static void Clear() => all = Array.Empty<TownWall>();

        /// <summary>How far p is from the nearest wall's stone (float.MaxValue: farther than `within`).</summary>
        public static float Near(P2 p, float within, bool way = true)
        {
            float best = float.MaxValue;
            foreach (var w in all) best = MathF.Min(best, w.Dist(p, within, way));
            return best;
        }
        /// <summary>Does the straight way from a to b go through a wall?</summary>
        public static bool Crosses(P2 a, P2 b)
        {
            foreach (var w in all) if (w.Between(a, b)) return true;
            return false;
        }
    }
}
