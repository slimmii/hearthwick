// The way of the paraglider (docs/agents.md, Jobs: glide_to): from where one leaps off to where one comes down. In still air a wing sinks so much
// by the metre, whatever way it takes, so how high one must be over a place to get to the landing is a matter of the way there alone: the
// height of whatever lies on it, and the metres. NeedTo works that out for the whole world at once (going out from the landing), and the
// pilot only has to go on to wherever less is needed; From says where one gets to from a height. Leaps are the places to run off:
// ground that falls away fast enough for the wing to open and to stay clear of it. Engine-free, over the generated heights, checked on
// many seeds by Tests/ModelTest (--wayup). Campfires' warm air is left out: what they give is over.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hearthwick.Paragliding.Model;
using Hearthwick.World;

namespace Hearthwick.Agents.Model
{
    public sealed class WingRoute
    {
        public const float Cell = 8f;
        /// <summary>What is reckoned to be lost by the metre: the polar's at trim, and something for turns and corners.</summary>
        public const float Loss = Glider.TrimSink / Glider.Trim * 1.12f;
        /// <summary>How the pilot leaves the ground (PlayerCharacter: sprinting, the jump, the fall).</summary>
        const float RunOff = 7.6f, Jump = 6.2f, Fall = 18f;

        public readonly int W, H;
        readonly float[] top, clear;   // (the highest ground of a cell; how far over it one flies; top infinite: not over there)
        readonly Heightfield hf;

        /// <summary>A place to leap off, the way to run, how long it takes to get to it, and where the wing flies then.</summary>
        public readonly record struct Leap(P2 At, float Y, float Yaw, float Time, P2 Out, float OutY);

        public WingRoute(Heightfield hf)
        {
            this.hf = hf;
            W = (int)MathF.Ceiling(2f * WorldLayout.HalfSize / Cell);
            H = (int)MathF.Ceiling((WorldLayout.MaxZ - WorldLayout.MinZ) / Cell);
            top = new float[W * H]; clear = new float[W * H];
            Parallel.For(0, H, iz =>
            {
                for (int ix = 0; ix < W; ix++)
                {
                    int i = iz * W + ix;
                    var p = Mid(i);
                    if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 12f) || WorldLayout.Storm(p.X, p.Z) > 0.08f || WorldLayout.Hold?.Near(p.X, p.Z, 20f) == true || WorldLayout.Palace?.Near(p.X, p.Z, 20f) == true) { top[i] = float.PositiveInfinity; continue; }
                    float h = float.MinValue;
                    for (float oz = -Cell / 2; oz <= Cell / 2; oz += 2f)
                        for (float ox = -Cell / 2; ox <= Cell / 2; ox += 2f)
                            h = MathF.Max(h, Floor(hf, p.X + ox, p.Z + oz));
                    top[i] = h;
                    // (over the valley's trees and roofs, higher over what is built together there: the clock tower)
                    clear[i] = WorldLayout.Into(p.X, p.Z) > 0f ? 6f : 13f;
                    if (WorldLayout.NearestLot(p, out float ld) is { } lot && ld < 10f) clear[i] = lot.Project != null ? 42f : 20f;
                    if (TownWall.All.Count > 0 && TownWall.Near(p, 8f) < 8f) clear[i] = MathF.Max(clear[i], 24f);
                    if (CableCar.CableLine.Current?.Blocks(p, 8f) == true) clear[i] = 26f;
                }
            });
        }

        static float Floor(Heightfield hf, float x, float z) { float g = hf.Height(x, z), w = hf.WaterAt(x, z); return float.IsNaN(w) ? g : MathF.Max(g, w); }

        public P2 Mid(int i) => new(-WorldLayout.HalfSize + (i % W + 0.5f) * Cell, WorldLayout.MinZ + (i / W + 0.5f) * Cell);
        public int At(P2 p) => Math.Clamp((int)MathF.Floor((p.Z - WorldLayout.MinZ) / Cell), 0, H - 1) * W + Math.Clamp((int)MathF.Floor((p.X + WorldLayout.HalfSize) / Cell), 0, W - 1);

        /// <summary>How high one must be over each cell to get to the landing, and which cell is next on the way there.</summary>
        public sealed class Need
        {
            public P2 To;
            public float ToY;
            public float[] Height;
            public int[] Next;
        }

        public Need NeedTo(P2 to)
        {
            float toY = Floor(hf, to.X, to.Z);
            var n = new Need { To = to, ToY = toY, Height = new float[W * H], Next = new int[W * H] };
            Array.Fill(n.Height, float.PositiveInfinity);
            Array.Fill(n.Next, -1);
            var open = new PriorityQueue<int, float>();
            var shut = new bool[W * H];
            int g = At(to);
            n.Height[g] = toY + 1f; n.Next[g] = g;
            open.Enqueue(g, n.Height[g]);
            while (open.TryDequeue(out int i, out _))
            {
                if (shut[i]) continue;
                shut[i] = true;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int jx = i % W + dx, jz = i / W + dz, j = jz * W + jx;
                        if (dx == 0 && dz == 0 || jx < 0 || jz < 0 || jx >= W || jz >= H || shut[j] || float.IsInfinity(top[j])) continue;
                        // (coming in to land one is lower over the ground: by the last stretch down to nothing)
                        float off = (Mid(j) - to).Length, over = MathF.Min(clear[j], 1f + off * 0.12f);
                        float need = MathF.Max(top[j] + over, n.Height[i] + Loss * Cell * (dx != 0 && dz != 0 ? 1.41421356f : 1f));
                        if (need >= n.Height[j]) continue;
                        n.Height[j] = need; n.Next[j] = i;
                        open.Enqueue(j, need);
                    }
            }
            return n;
        }

        /// <summary>How high one gets over each cell from a place in the air (minus infinity: not at all).</summary>
        public float[] From(P2 at, float y)
        {
            var got = new float[W * H];
            Array.Fill(got, float.NegativeInfinity);
            var open = new PriorityQueue<int, float>();
            int s = At(at);
            got[s] = y;
            open.Enqueue(s, -y);
            while (open.TryDequeue(out int i, out float neg))
            {
                if (-neg < got[i]) continue;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int jx = i % W + dx, jz = i / W + dz, j = jz * W + jx;
                        if (dx == 0 && dz == 0 || jx < 0 || jz < 0 || jx >= W || jz >= H) continue;
                        float h = got[i] - Loss * Cell * (dx != 0 && dz != 0 ? 1.41421356f : 1f);
                        if (h <= got[j] || h < top[j] + clear[j]) continue;
                        got[j] = h;
                        open.Enqueue(j, -h);
                    }
            }
            return got;
        }

        /// <summary>Is (x, z) ground to come down on: level enough, dry, clear of houses and of what stands there?</summary>
        public bool Lands(float x, float z)
        {
            var p = new P2(x, z);
            if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 12f) || WorldLayout.Storm(x, z) > 0.05f || Cliffs.Angle(hf, x, z, 2f) > 27f || RockRoute.Stands(x, z)) return false;
            float w = hf.WaterAt(x, z);
            if (!float.IsNaN(w) && w - hf.Height(x, z) > 0.4f) return false;
            return !(WorldLayout.NearestLot(p, out float ld) != null && ld < 6f);
        }

        /// <summary>Where to come down for a place: there, or the nearest ground to it that will do, within so far of it. Null: none.</summary>
        public P2? LandingBy(P2 to, float within = 70f)
        {
            for (float r = 0f; r <= within; r += 4f)
            {
                int n = Math.Max(1, (int)(MathF.Tau * r / 5f));
                for (int k = 0; k < n; k++)
                {
                    float a = MathF.Tau * k / n, x = to.X + MathF.Cos(a) * r, z = to.Z + MathF.Sin(a) * r;
                    if (Lands(x, z)) return new P2(x, z);
                }
            }
            return null;
        }

        /// <summary>The places to leap off among these (RockRoute.Round): one runs over such a place and jumps.</summary>
        public List<Leap> Leaps(List<(P2 At, float Y, float Time)> round)
        {
            var all = new List<Leap>();
            var gate = new object();
            Parallel.ForEach(round, () => new List<Leap>(), (r, _, mine) =>
            {
                for (int k = 0; k < 16; k++)
                {
                    float yaw = MathF.Tau * k / 16f, dx = -MathF.Sin(yaw), dz = -MathF.Cos(yaw);
                    // (the ground has to fall away at once)
                    if (r.Y - Floor(hf, r.At.X + dx * 11f, r.At.Z + dz * 11f) < 5f) continue;
                    if (Off(r.At, yaw, out var at, out float y)) mine.Add(new Leap(r.At, r.Y, yaw, r.Time, at, y));
                }
                return mine;
            }, mine => { lock (gate) all.AddRange(mine); });
            // (the order the threads came home in is nobody's business)
            all.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Yaw != b.Yaw ? a.Yaw.CompareTo(b.Yaw) : a.At.X != b.At.X ? a.At.X.CompareTo(b.At.X) : a.At.Z.CompareTo(b.At.Z));
            return all;
        }

        /// <summary>Runs over the place and jumps: does the wing open, and is it well clear of the rock some seconds later?</summary>
        bool Off(P2 from, float yaw, out P2 at, out float y)
        {
            float dx = -MathF.Sin(yaw), dz = -MathF.Cos(yaw), x = from.X, z = from.Z, vy = Jump;
            const float dt = 0.05f;
            y = hf.Height(x, z) + 0.1f;
            at = from;
            // (a step to either side has to be clear as well: nobody runs along a line)
            float Under(float px, float pz) => MathF.Max(Floor(hf, px, pz), MathF.Max(Floor(hf, px + dz * 1.5f, pz - dx * 1.5f), Floor(hf, px - dz * 1.5f, pz + dx * 1.5f)));
            bool open = false;
            for (float t = 0f; t < 2.2f; t += dt)
            {
                vy -= Fall * dt; y += vy * dt; x += dx * RunOff * dt; z += dz * RunOff * dt;
                float over = y - Under(x, z);
                if (t > 0.3f && over < 0.3f) return false;
                if (over > Glider.MinClear + 0.8f && vy < 2f) { open = true; break; }
            }
            if (!open) return false;
            var f = new Glider.Flight { X = x, Y = y, Z = z, Yaw = yaw, Speed = RunOff, Vy = vy };
            float o = 0f;
            for (float t = 0f; t < 3.5f; t += dt)
            {
                o = MathF.Min(1f, o + dt / Glider.OpenTime);
                f.Step(dt, 0f, 0f, 0f, o);
                if (f.Y - Under(f.X, f.Z) < 2.5f) return false;
            }
            if (!WorldLayout.Inside(f.X, f.Z, WorldLayout.EdgeMargin + 12f) || RockRoute.Stands(f.X, f.Z)) return false;
            at = new P2(f.X, f.Z); y = f.Y;
            return true;
        }
    }
}
