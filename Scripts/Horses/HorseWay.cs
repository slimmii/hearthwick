// How a horse finds its way to someone who whistled for it, instead of running straight at them into the first barrel
// or fence in between: the long way on the agents' coarse map of the world (Agents/Model/CoarseMap.cs, off the main
// thread, round deep water: horses do not swim), then some 32 m at a time on a fine grid of half-metre cells that asks
// the physics what stands there for a body as wide as a horse (houses, fences, stalls, barrels, trees). Whatever it
// bumps into all the same (a stone too low for the probe, a gate shut since) is marked and planned round; when there is
// no way at all it gives up and waits where it is.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Agents.Model;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Horses
{
    public sealed class HorseWay
    {
        public enum Phase { Planning, Going, Arrived, Failed }
        public Phase State { get; private set; } = Phase.Planning;
        /// <summary>The bend at the point it is heading for (radians: 0 straight on) and how far that point is, so the
        /// horse slows down before a corner rather than after it.</summary>
        public float Bend { get; private set; }
        public float ToNext { get; private set; }
        /// <summary>Caught on something: try a hop (read once).</summary>
        public bool Hop { get { bool h = hop; hop = false; return h; } }

        readonly GameWorld world;
        readonly Vector3 goal;
        readonly float within;
        List<P2> coarse;
        Task<List<P2>> planning;
        readonly List<Vector3> fine = new();
        int fineIdx, misses, stuck, detours;
        P2 lastSub;
        /// <summary>Coarse cells found hard to get through on this way: (x << 32 | z) -> surcharge.</summary>
        readonly Dictionary<long, float> detour = new();
        bool fineToGoal, fineReached, hop;
        float refY, sampleT;
        Vector3 lastSample;
        readonly Dictionary<long, (float Floor, float Cost)> probes = new();

        const float Cell = 0.5f, Ahead = 32f;
        /// <summary>Deeper water than this is not waded (Horse turns back from 1.3 m).</summary>
        const float Deep = 1.1f;
        /// <summary>Measure's cost for deep water (blocked, but for the way out of it).</summary>
        public const float DeepCost = -2f;
        static readonly CapsuleShape3D body = new() { Radius = 0.6f, Height = 1.4f };
        public const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        public HorseWay(GameWorld w, Vector3 from, Vector3 goal, float within)
        {
            world = w;
            this.goal = goal;
            this.within = within;
            lastSample = from;
            PlanCoarse(from);
        }

        void PlanCoarse(Vector3 from)
        {
            State = Phase.Planning;
            fine.Clear(); fineIdx = 0; misses = 0;
            var a = new P2(from.X, from.Z); var b = new P2(goal.X, goal.Z);
            var hf = world.HF;
            if ((b - a).Length < Ahead * 1.2f && detour.Count == 0 && !WaterBetween(hf, a, b)) { coarse = new List<P2> { a, b }; State = Phase.Going; return; }
            var w = world;
            var extra = new Dictionary<long, float>(detour);
            planning = Task.Run(async () =>
            {
                var m = await Navigator.Map(w);
                // (the coarse map swims deep water: a horse goes round it, through it only when there is no other way; a
                // river can be narrower than a cell, so it looks round the cell's middle too. A road crosses a river only
                // on a bridge: WorldDressing.Bridges)
                return m.Route(a, b, out _, (x, z) =>
                {
                    float e = extra.TryGetValue(((long)x << 32) | (uint)z, out float d) ? d : 0f;
                    float wx = m.X(x), wz = m.Z(z);
                    if (WorldLayout.RoadEdgeDist(new P2(wx, wz)) < 1f) return e;
                    foreach (var (ox, oz) in Round)
                    {
                        float wat = hf.WaterAt(wx + ox, wz + oz);
                        if (!float.IsNaN(wat) && wat - hf.Height(wx + ox, wz + oz) > Deep) return e + 60f;
                    }
                    return e;
                });
            });
        }

        /// <summary>Deep water on the straight line from a to b (a river in between: go round by the bridge)?</summary>
        static bool WaterBetween(Heightfield hf, P2 a, P2 b)
        {
            float len = (b - a).Length;
            for (float t = 0f; t <= len; t += 1f)
            {
                var p = a + (b - a) * (len > 0.01f ? t / len : 0f);
                float wat = hf.WaterAt(p.X, p.Z);
                if (!float.IsNaN(wat) && wat - hf.Height(p.X, p.Z) > Deep && WorldLayout.RoadEdgeDist(p) > 1f) return true;
            }
            return false;
        }

        static readonly (float, float)[] Round = { (0f, 0f), (1.4f, 0f), (-1.4f, 0f), (0f, 1.4f), (0f, -1.4f) };

        /// <summary>No way through ahead: make the coarse cells between here and where it was going dear for this way,
        /// and plan the whole way again (a few times; then give up).</summary>
        void Detour(Vector3 me)
        {
            if (++detours > 3) { State = Phase.Failed; return; }
            var a = new P2(me.X, me.Z);
            var d = lastSub - a;
            float len = d.Length;
            for (float t = 2f; t <= len + 4f; t += 2f)
            {
                var p = len > 0.1f ? a + d * (Math.Min(t, len) / len) : a;
                for (float oz = -6f; oz <= 6f; oz += CoarseMap.Cell)
                    for (float ox = -6f; ox <= 6f; ox += CoarseMap.Cell)
                    {
                        int cx = (int)MathF.Floor((p.X + ox + WorldLayout.HalfSize) / CoarseMap.Cell), cz = (int)MathF.Floor((p.Z + oz - WorldLayout.MinZ) / CoarseMap.Cell);
                        long k = ((long)cx << 32) | (uint)cz;
                        detour[k] = (detour.TryGetValue(k, out float e) ? e : 0f) + 25f;
                    }
            }
            PlanCoarse(me);
        }

        /// <summary>The point to head for now; null while it plans, or when it is done (State). trying: the horse
        /// meant to move since the last call (stopping to turn is not being stuck).</summary>
        public Vector3? Next(Vector3 me, float dt, bool trying)
        {
            if (State == Phase.Planning)
            {
                if (!planning.IsCompleted) return null;
                if (planning.IsFaulted || planning.Result == null || planning.Result.Count == 0) coarse = new List<P2> { new(me.X, me.Z), new(goal.X, goal.Z) };
                else coarse = planning.Result;
                planning = null;
                State = Phase.Going;
                lastSample = me; sampleT = 0;
            }
            if (State != Phase.Going) return null;
            if (Flat(goal - me) <= within) { State = Phase.Arrived; return null; }

            if (fineIdx >= fine.Count)
            {
                // a stretch walked to its end without getting where it was to go: look wider, then round another way
                if (fine.Count > 0 && !fineReached) misses++;
                if (misses >= 2) { GD.Print($"[horseway] detour at {me}"); Detour(me); return null; }
                PlanFine(me, 8f + misses * 12f);
                if (fine.Count == 0)
                {
                    // already as near as one gets
                    if (fineToGoal) { State = Flat(goal - me) <= within * 2f + 2f ? Phase.Arrived : Phase.Failed; GD.Print($"[horseway] empty fine at {me} -> {State}"); return null; }
                    GD.Print($"[horseway] empty window at {me}, miss {misses}");
                    misses++;
                    return null;
                }
            }
            if (fineIdx >= fine.Count) return null;

            while (fineIdx < fine.Count - 1 && Flat(fine[fineIdx] - me) < 1.2f) fineIdx++;
            var target = fine[fineIdx];
            if (fineIdx == fine.Count - 1 && Flat(target - me) < (fineToGoal ? within : 1.5f))
            {
                // the end of this stretch: on to the next one (planned on the next call)
                fineIdx = fine.Count;
                if (fineToGoal) State = Phase.Arrived;
                return null;
            }
            ToNext = Flat(target - me);
            Bend = 0f;
            if (fineIdx + 1 < fine.Count)
            {
                Vector2 a = new(target.X - me.X, target.Z - me.Z), b = new(fine[fineIdx + 1].X - target.X, fine[fineIdx + 1].Z - target.Z);
                if (a.LengthSquared() > 1e-4f && b.LengthSquared() > 1e-4f) Bend = Mathf.Abs(a.AngleTo(b));
            }
            Unstick(me, target, dt, trying);
            return State == Phase.Going && fineIdx < fine.Count ? fine[fineIdx] : null;
        }

        void Unstick(Vector3 me, Vector3 target, float dt, bool trying)
        {
            sampleT += dt;
            if (sampleT < 1.2f) return;
            float moved = Flat(me - lastSample);
            lastSample = me; sampleT = 0;
            if (!trying || moved > 0.6f) { stuck = Math.Max(0, stuck - 1); return; }
            stuck++;
            if (stuck == 1) { hop = true; return; }   // a root or a step: hop it
            if (stuck >= 6) { State = Phase.Failed; GD.Print($"[horseway] stuck at {me}"); return; }
            GD.Print($"[horseway] stuck {stuck} at {me} heading {target}");
            // something the plan did not see: mark where it was heading as blocked and plan round it
            var dir = target - me; dir.Y = 0;
            if (dir.LengthSquared() > 1e-4f) MarkBlocked(me + dir.Normalized() * 1.4f, 0.7f);
            MarkBlocked(target, 0.6f);
            fine.Clear(); fineIdx = 0;
        }

        /// <summary>The point Ahead metres on along the coarse way from where the horse is (or its end).</summary>
        (P2 P, bool End) SubGoal(Vector3 me)
        {
            var p = new P2(me.X, me.Z);
            int ci = 0; float bd = float.MaxValue;
            for (int i = 0; i < coarse.Count - 1; i++)
            {
                float d = SegDist(p, coarse[i], coarse[i + 1], out _);
                if (d < bd) { bd = d; ci = i; }
            }
            SegDist(p, coarse[ci], coarse[ci + 1], out var cur);
            float left = Ahead;
            for (int i = ci; i < coarse.Count - 1; i++)
            {
                var from = i == ci ? cur : coarse[i];
                float seg = (coarse[i + 1] - from).Length;
                if (seg >= left) return (from + (coarse[i + 1] - from) * (left / seg), false);
                left -= seg;
            }
            return (coarse[^1], true);
        }

        static float SegDist(P2 p, P2 a, P2 b, out P2 on)
        {
            var ab = b - a; float l2 = ab.Dot(ab);
            float t = l2 < 1e-6f ? 0 : Math.Clamp((p - a).Dot(ab) / l2, 0, 1);
            on = a + ab * t;
            return (p - on).Length;
        }

        // ---- the fine plan

        void PlanFine(Vector3 me, float margin)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); int p0 = probes.Count;
            var (sub, end) = coarse.Count >= 2 ? SubGoal(me) : (new P2(goal.X, goal.Z), true);
            if (end) sub = new P2(goal.X, goal.Z);
            lastSub = sub;
            fineToGoal = end;
            float x0 = MathF.Min(me.X, sub.X) - margin, z0 = MathF.Min(me.Z, sub.Z) - margin;
            float x1 = MathF.Max(me.X, sub.X) + margin, z1 = MathF.Max(me.Z, sub.Z) + margin;
            int gx0 = (int)MathF.Floor(x0 / Cell), gz0 = (int)MathF.Floor(z0 / Cell);
            int w = (int)MathF.Ceiling((x1 - x0) / Cell) + 1, h = (int)MathF.Ceiling((z1 - z0) / Cell) + 1;
            refY = me.Y;
            int sx = (int)MathF.Floor(me.X / Cell) - gx0, sz = (int)MathF.Floor(me.Z / Cell) - gz0;
            float Cost(int x, int z)
            {
                float c = Probe(gx0 + x, gz0 + z).Cost;
                // (standing in a river, wading out of it: deep water only round where it stands)
                if (c == DeepCost) return (x - sx) * (x - sx) + (z - sz) * (z - sz) < 100 ? 6f : -1f;
                return c;
            }
            bool Step(int ax, int az, int bx, int bz)
            {
                // a horse walks up slopes but not up steps: no more than a steep bank between two cells
                var pa = Probe(gx0 + ax, gz0 + az); var pb = Probe(gx0 + bx, gz0 + bz);
                float run = (ax != bx && az != bz ? 1.41421356f : 1f) * Cell;
                return MathF.Abs(pa.Floor - pb.Floor) <= 0.7f * run + 0.05f;
            }
            (int, int) At(float x, float z) => ((int)MathF.Floor(x / Cell) - gx0, (int)MathF.Floor(z / Cell) - gz0);
            var s = At(me.X, me.Z);
            // (pressed against something, or the probe finds no room where it stands: start from the nearest open cell)
            if (Cost(s.Item1, s.Item2) < 0) s = NearestOpen(s, w, h, Cost);
            var g = At(sub.X, sub.Z);
            if (Cost(g.Item1, g.Item2) < 0) g = NearestOpen(g, w, h, Cost);
            var cells = GridRoute.Find(w, h, s, g, Cost, Step, 1f, 12_000, out bool reached);
            fine.Clear(); fineIdx = 0;
            fineReached = reached;
            GD.Print($"[horseway] {sw.Elapsed.TotalMilliseconds:0.0} ms, {probes.Count - p0} new probes; plan {me} -> ({sub.X:0.0},{sub.Z:0.0}) end {end} reached {reached} cells {cells?.Count} probes {probes.Count} start {s} goal {g} w {w} h {h}");
            if (cells == null || cells.Count < 2) { fineReached = false; return; }
            cells = GridRoute.Smooth(cells, Cost, Step, 30);
            for (int i = 1; i < cells.Count; i++)
            {
                var (cx, cz) = cells[i];
                fine.Add(new Vector3((gx0 + cx + 0.5f) * Cell, Probe(gx0 + cx, gz0 + cz).Floor, (gz0 + cz + 0.5f) * Cell));
            }
            if (end && reached) fine[^1] = new Vector3(goal.X, fine[^1].Y, goal.Z);
            else fineToGoal = end && reached;
        }

        static (int, int) NearestOpen((int X, int Z) c, int w, int h, Func<int, int, float> cost)
        {
            for (int r = 1; r <= 6; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = c.X + dx, z = c.Z + dz;
                        if (x >= 0 && z >= 0 && x < w && z < h && cost(x, z) >= 0) return (x, z);
                    }
            return c;
        }

        (float Floor, float Cost) Probe(int gx, int gz)
        {
            long key = ((long)gx << 32) ^ (uint)gz;
            if (probes.TryGetValue(key, out var v)) return v;
            probes[key] = v = Measure(world, (gx + 0.5f) * Cell, (gz + 0.5f) * Cell, refY);
            return v;
        }

        /// <summary>The floor at (x, z) and how dear it is for a horse to stand there (below 0: no room for one, or too deep:
        /// DeepCost).</summary>
        public static (float Floor, float Cost) Measure(GameWorld world, float x, float z, float refY)
        {
            var t = world.Terrain;
            if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 1f) || WorldLayout.Storm(x, z) > 0.1f || WorldLayout.Into(x, z) > -1f) return (0f, -1f);
            float h = t.HeightAt(x, z);
            var space = world.GetWorld3D().DirectSpaceState;
            float top = MathF.Max(h, MathF.Min(refY, h + 3f)) + 2f;
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, top, z), new Vector3(x, h - 0.6f, z), Solid));
            float floor = hit.Count > 0 ? hit["position"].AsVector3().Y : h;
            // (the water over what it would stand on: none on a bridge's deck)
            float water = t.WaterAt(x, z);
            float depth = float.IsNaN(water) ? 0f : water - floor;
            if (depth > Deep) return (floor, DeepCost);
            var q = new PhysicsShapeQueryParameters3D
            {
                Shape = body, CollisionMask = Solid,
                Transform = new Transform3D(Basis.Identity, new Vector3(x, floor + 1.15f, z)),
            };
            if (space.IntersectShape(q, 1).Count > 0) return (floor, -1f);
            return (floor, depth > 0.2f ? 3f : 1f);
        }

        void MarkBlocked(Vector3 at, float r)
        {
            for (float dz = -r; dz <= r; dz += Cell)
                for (float dx = -r; dx <= r; dx += Cell)
                {
                    int gx = (int)MathF.Floor((at.X + dx) / Cell), gz = (int)MathF.Floor((at.Z + dz) / Cell);
                    long key = ((long)gx << 32) ^ (uint)gz;
                    probes[key] = (probes.TryGetValue(key, out var v) ? v.Floor : at.Y, -1f);
                }
        }

        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    }
}
