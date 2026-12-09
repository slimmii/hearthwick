// How an agent walks somewhere (docs/agents.md): like a player who knows the way. It plans (the whole way on the coarse
// map of the world, CoarseMap, off the main thread; then a few dozen metres at a time on a fine grid of half-metre cells
// that asks the physics what stands there: walls, fences, trees, rocks), and then it only holds the keys a person holds:
// the camera turned the way to go and move_forward (sprint, walk), the horse steered left and right, a jump when it is
// caught on something. The body walks, turns, swims and gets stuck exactly as a player's does, and the others see
// nothing but a player walking. It never moves the body itself.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents.Model;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Agents
{
    public enum NavState { Idle, Planning, Walking, Arrived, Failed }
    public enum Pace { Walk, Run, Sprint }

    public sealed class Navigator
    {
        public NavState State { get; private set; } = NavState.Idle;
        /// <summary>Why it stopped (Arrived / Failed), for the agent.</summary>
        public string Why { get; private set; }
        public string TargetName { get; private set; }
        public Vector3 Goal { get; private set; }
        public float Within { get; private set; }
        public bool Busy => State is NavState.Planning or NavState.Walking;
        /// <summary>About how far is left along the way (metres).</summary>
        public float Remaining { get; private set; }
        /// <summary>The coarse way's points (x, z), for look / walk_to.</summary>
        public IReadOnlyList<P2> Way => coarse;

        readonly GameWorld world;
        Func<Vector3?> goalFn;
        Pace pace;
        bool stopAtWater;
        List<P2> coarse = new();
        bool coarseReached;
        Task<(List<P2>, bool)> planning;
        readonly List<Vector3> fine = new();
        int fineIdx;
        bool fineFinal;           // the fine way ends at the goal itself
        float goalCheck, sampleT, stuckFor;
        int stuck, escalate, detours;
        bool fineReachedSub;      // the fine way planned last gets to its sub-goal
        P2 lastSub;
        bool subIsGoal;
        readonly Dictionary<long, float> detour = new();   // coarse cells found hard to get through: (x << 32 | z) -> surcharge
        Vector3 lastSample;
        float? faceTo;            // turning to face a yaw (Face)
        bool jumpHeld;
        readonly Dictionary<long, (float Floor, float Cost)> probes = new();
        static Task<CoarseMap> map;

        const float FineCell = 0.5f, Ahead = 32f;

        public Navigator(GameWorld w) { world = w; }

        /// <summary>The coarse map of the world (with the world plan's fences), built once in the background.</summary>
        public static Task<CoarseMap> Map(GameWorld w)
        {
            if (map != null) return map;
            var hf = w.HF;
            return map = Task.Run(() =>
            {
                var fences = new List<(float, float)>();
                foreach (var sg in WorldPlan.Get(hf).Segments)
                {
                    // each piece is 1.5 m along its yaw: both ends and the middle
                    float cx = MathF.Cos(sg.Yaw) * 0.7f, cz = -MathF.Sin(sg.Yaw) * 0.7f;
                    fences.Add((sg.X, sg.Z)); fences.Add((sg.X + cx, sg.Z + cz)); fences.Add((sg.X - cx, sg.Z - cz));
                }
                return new CoarseMap(hf, fences);
            });
        }

        PlayerCharacter P => world.Player;
        Vector3 Me => P.Riding is Horses.Horse h ? h.GlobalPosition : P.GlobalPosition;

        /// <summary>Walks to a point (goal is asked again now and then: it may move) until within `within` metres.</summary>
        public void Go(Func<Vector3?> goal, float within, Pace pace, string name, bool stopAtWater = false)
        {
            Release();
            goalFn = goal;
            var g = goal();
            if (g == null) { Finish(NavState.Failed, "no such place"); return; }
            Goal = g.Value;
            Within = Math.Max(0.3f, within);
            this.pace = pace;
            this.stopAtWater = stopAtWater;
            TargetName = name;
            stuck = 0; escalate = 0; detours = 0; stuckFor = 0;
            detour.Clear();
            probes.Clear();
            faceTo = null;
            Plan();
        }

        public void Stop(string why = "stopped")
        {
            if (Busy) Finish(NavState.Failed, why);
            faceTo = null;
            Release();
        }

        /// <summary>Turns to face a yaw over a few frames (a person turning round), not at once.</summary>
        public void Face(float yaw) { faceTo = yaw; world.Cam.Yaw = yaw; }
        public bool Turning => faceTo != null;

        void Plan()
        {
            State = NavState.Planning;
            Why = null;
            fine.Clear(); fineIdx = 0; fineFinal = false;
            var a = new P2(Me.X, Me.Z); var b = new P2(Goal.X, Goal.Z);
            float flat = (b - a).Length;
            Remaining = flat;
            if (flat < Ahead * 1.2f) { coarse = new List<P2> { a, b }; coarseReached = true; planning = null; return; }
            var w = world;
            var extra = detour.Count == 0 ? null : new Dictionary<long, float>(detour);
            planning = Task.Run(async () =>
            {
                var m = await Map(w);
                var r = m.Route(a, b, out bool reached, extra == null ? null : (x, z) => extra.TryGetValue(((long)x << 32) | (uint)z, out float e) ? e : 0f);
                return (r, reached);
            });
        }

        void Finish(NavState s, string why)
        {
            State = s;
            Why = why;
            Release();
            planning = null;
        }

        static readonly string[] moveKeys = { GameInput.Forward, GameInput.Back, GameInput.Left, GameInput.Right, GameInput.Sprint, GameInput.Walk, GameInput.Jump };

        void Release()
        {
            foreach (var act in moveKeys)
                if (GameInput.Pressed(act) && !GameInput.Held.ContainsKey(act)) Input.ActionRelease(GameInput.Name(act));
            jumpHeld = false;
        }

        /// <summary>Every frame (AgentFeature.Tick).</summary>
        public void Tick(float dt)
        {
            if (jumpHeld) { Input.ActionRelease(GameInput.Name(GameInput.Jump)); jumpHeld = false; }
            if (faceTo is float fy && !Busy)
            {
                // turning on the spot: as a player taps a key the way they want to face
                float diff = Mathf.AngleDifference(P.Facing, fy);
                if (Mathf.Abs(diff) < 0.05f || P.Seated != null || P.Riding != null) { P.Facing = Mathf.Abs(diff) < 0.05f ? fy : P.Facing; faceTo = null; }
                else P.Facing = Mathf.MoveToward(P.Facing, P.Facing + diff, dt * 7f);
            }
            if (!Busy) return;
            if (world.Mode != GameMode.Play) { Finish(NavState.Failed, $"not walking: in {world.Mode} mode"); return; }
            if (P.Fainted) { Finish(NavState.Failed, "fainted"); return; }
            if (P.Seated != null) { Finish(NavState.Failed, "sitting (seat_stand first)"); return; }
            if (P.OnLadder != null) { Finish(NavState.Failed, "on a ladder"); return; }
            if (P.Riding != null && P.Riding is not Horses.Horse) { Finish(NavState.Failed, "riding (get off first)"); return; }

            if (State == NavState.Planning)
            {
                if (planning != null)
                {
                    if (!planning.IsCompleted) return;
                    if (planning.IsFaulted) { Finish(NavState.Failed, "could not plan: " + planning.Exception?.InnerException?.Message); return; }
                    var (r, reached) = planning.Result;
                    planning = null;
                    if (r == null || r.Count == 0) { Finish(NavState.Failed, "no way from here (in the mountains or the storm?)"); return; }
                    coarse = r; coarseReached = reached;
                }
                State = NavState.Walking;
                lastSample = Me; sampleT = 0;
            }

            // the goal moves (a player, a horse): plan again when it has gone far from where we were heading
            goalCheck -= dt;
            if (goalCheck <= 0)
            {
                goalCheck = 1f;
                if (goalFn?.Invoke() is Vector3 ng && Flat(ng - Goal) > Math.Max(3f, Within))
                {
                    Goal = ng;
                    probes.Clear();
                    Plan();
                    return;
                }
            }

            var me = Me;
            float toGoal = Flat(Goal - me);
            if (toGoal <= Within && (coarseReached || fineFinal)) { Finish(NavState.Arrived, "arrived"); return; }

            if (P.OnCliff)
            {
                // walked into rock: let go (the walk key) and find another way
                Input.ActionPress(GameInput.Name(GameInput.Walk));
                Input.ActionRelease(GameInput.Name(GameInput.Forward));
                fine.Clear();
                return;
            }

            if (fineIdx >= fine.Count)
            {
                // a fine way walked to its end without getting where it was to go: look wider, then round another way
                if (fine.Count > 0 && !fineReachedSub) escalate++;
                if (escalate >= 3) { Detour(me); return; }
                if (!PlanFine(me, 14f + escalate * 28f)) { escalate++; return; }
                if (fine.Count == 0)
                {
                    // already as near the sub-goal as one gets
                    if (subIsGoal) Finish(toGoal <= Within * 3f + 2f ? NavState.Arrived : NavState.Failed, toGoal <= Within * 3f + 2f ? "as near as one can walk" : Blocked(me));
                    else escalate++;
                    return;
                }
                if (fineReachedSub) escalate = 0;
            }
            if (fineIdx >= fine.Count) return;

            // the next point: skip those already passed
            while (fineIdx < fine.Count - 1 && Flat(fine[fineIdx] - me) < 0.8f) fineIdx++;
            var target = fine[fineIdx];
            if (fineIdx == fine.Count - 1 && Flat(target - me) < (fineFinal ? Within : 1.2f))
            {
                fineIdx = fine.Count;
                if (fineFinal && coarseReached) { Finish(NavState.Arrived, "arrived"); return; }
                if (fineFinal && fineReachedSub) { Finish(NavState.Arrived, "as near as one can walk"); return; }
                return;
            }
            if (stopAtWater)
            {
                float wat = world.Terrain.WaterAt(target.X, target.Z);
                if (!float.IsNaN(wat) && wat - world.Terrain.HeightAt(target.X, target.Z) > 0.35f) { Finish(NavState.Arrived, "at the water's edge"); return; }
            }
            Remaining = RemainingFrom(me);
            Steer(me, target, dt);
            Unstick(me, dt);
        }

        void Steer(Vector3 me, Vector3 target, float dt)
        {
            var d = target - me;
            float yaw = Mathf.Atan2(-d.X, -d.Z);
            bool slowNear = fineFinal && fineIdx >= fine.Count - 2 && Flat(Goal - me) < 3f;
            if (P.Riding is Horses.Horse horse)
            {
                // a horse is steered: left / right, and forward
                float diff = Mathf.AngleDifference(horse.Yaw, yaw);
                float steer = Mathf.Clamp(diff * 1.6f, -1f, 1f);
                if (steer > 0.05f) { Input.ActionPress(GameInput.Name(GameInput.Left), steer); Input.ActionRelease(GameInput.Name(GameInput.Right)); }
                else if (steer < -0.05f) { Input.ActionPress(GameInput.Name(GameInput.Right), -steer); Input.ActionRelease(GameInput.Name(GameInput.Left)); }
                else { Input.ActionRelease(GameInput.Name(GameInput.Left)); Input.ActionRelease(GameInput.Name(GameInput.Right)); }
                Input.ActionPress(GameInput.Name(GameInput.Forward), Mathf.Abs(diff) > 1.3f ? 0.4f : 1f);
            }
            else
            {
                // on foot: the camera looks the way to go, forward is held (the body turns toward it at its own pace)
                world.Cam.Yaw = yaw;
                Input.ActionPress(GameInput.Name(GameInput.Forward));
            }
            bool sprint = pace == Pace.Sprint && !slowNear, walk = pace == Pace.Walk || slowNear;
            if (sprint) Input.ActionPress(GameInput.Name(GameInput.Sprint)); else if (!GameInput.Held.ContainsKey(GameInput.Sprint)) Input.ActionRelease(GameInput.Name(GameInput.Sprint));
            if (walk) Input.ActionPress(GameInput.Name(GameInput.Walk)); else if (!GameInput.Held.ContainsKey(GameInput.Walk)) Input.ActionRelease(GameInput.Name(GameInput.Walk));
        }

        void Unstick(Vector3 me, float dt)
        {
            sampleT += dt;
            if (sampleT < 1.2f) return;
            float moved = Flat(me - lastSample);
            lastSample = me; sampleT = 0;
            if (moved > 0.6f) { stuck = Math.Max(0, stuck - 1); return; }
            stuck++;
            if (stuck == 1 || stuck == 3)
            {
                // caught on a step or a root: hop
                Input.ActionPress(GameInput.Name(GameInput.Jump));
                jumpHeld = true;
            }
            else if (stuck == 2 || stuck == 4)
            {
                // something the plan did not see: mark where we are heading as blocked and plan round it
                if (fineIdx < fine.Count) MarkBlocked(fine[fineIdx], 0.8f);
                MarkBlocked(me + P.FacingDir * 0.7f, 0.6f);
                fine.Clear();
            }
            else if (stuck >= 6) Finish(NavState.Failed, $"stuck at ({me.X:0}, {me.Z:0}): something is in the way");
        }

        /// <summary>No way through ahead: make the coarse cells between here and the sub-goal dear for this walk and plan
        /// the whole way again (up to a few times; then give up).</summary>
        void Detour(Vector3 me)
        {
            escalate = 0;
            if (++detours > 4) { Finish(NavState.Failed, Blocked(me)); return; }
            var a = new P2(me.X, me.Z);
            var d = lastSub - a;
            float len = d.Length;
            for (float t = 4f; t <= len + 4f; t += 2f)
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
            probes.Clear();
            Plan();
        }

        string Blocked(Vector3 me) =>
            $"no way on from ({me.X:0}, {me.Z:0}), {Flat(Goal - me):0} m short{(coarseReached ? "" : " (that place cannot be walked to: water, a cliff or the mountains)")}: " +
            "a fence, a closed gate or a wall? (look, then walk_to somewhere near, or interact with a gate)";

        float RemainingFrom(Vector3 me)
        {
            if (coarse.Count < 2) return Flat(Goal - me);
            int ci = NearestCoarse(me);
            float r = (new P2(me.X, me.Z) - coarse[Math.Min(ci + 1, coarse.Count - 1)]).Length;
            for (int i = ci + 1; i < coarse.Count - 1; i++) r += (coarse[i + 1] - coarse[i]).Length;
            return r;
        }

        int NearestCoarse(Vector3 me)
        {
            var p = new P2(me.X, me.Z);
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < coarse.Count - 1; i++)
            {
                float d = SegDist(p, coarse[i], coarse[i + 1]);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        static float SegDist(P2 p, P2 a, P2 b)
        {
            var ab = b - a; float l2 = ab.Dot(ab);
            float t = l2 < 1e-6f ? 0 : Math.Clamp((p - a).Dot(ab) / l2, 0, 1);
            return (p - (a + ab * t)).Length;
        }

        /// <summary>The point Ahead metres on along the coarse way from where we are (or its end).</summary>
        (P2 P, bool End) SubGoal(Vector3 me)
        {
            int ci = NearestCoarse(me);
            var p = new P2(me.X, me.Z);
            var a = coarse[ci]; var b = coarse[ci + 1];
            var ab = b - a; float l2 = ab.Dot(ab);
            float t = l2 < 1e-6f ? 0 : Math.Clamp((p - a).Dot(ab) / l2, 0, 1);
            var cur = a + ab * t;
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

        // ---- the fine plan: half-metre cells, what is really there

        bool PlanFine(Vector3 me, float margin)
        {
            var (sub, end) = coarse.Count >= 2 ? SubGoal(me) : (new P2(Goal.X, Goal.Z), true);
            if (end) sub = new P2(Goal.X, Goal.Z);
            lastSub = sub;
            subIsGoal = end;
            float x0 = MathF.Min(me.X, sub.X) - margin, z0 = MathF.Min(me.Z, sub.Z) - margin;
            float x1 = MathF.Max(me.X, sub.X) + margin, z1 = MathF.Max(me.Z, sub.Z) + margin;
            int gx0 = (int)MathF.Floor(x0 / FineCell), gz0 = (int)MathF.Floor(z0 / FineCell);
            int w = (int)MathF.Ceiling((x1 - x0) / FineCell) + 1, h = (int)MathF.Ceiling((z1 - z0) / FineCell) + 1;
            refY = me.Y;
            float Cost(int x, int z) => Probe(gx0 + x, gz0 + z).Cost;
            bool Step(int ax, int az, int bx, int bz)
            {
                var pa = Probe(gx0 + ax, gz0 + az); var pb = Probe(gx0 + bx, gz0 + bz);
                float run = (ax != bx && az != bz ? 1.41421356f : 1f) * FineCell;
                return MathF.Abs(pa.Floor - pb.Floor) <= 0.62f * run + 0.06f;
            }
            (int, int) Cell(float x, float z) => ((int)MathF.Floor(x / FineCell) - gx0, (int)MathF.Floor(z / FineCell) - gz0);
            var s = Cell(me.X, me.Z);
            // (standing where the probe says no: in a doorway, against a fence: start from the nearest open cell)
            if (Cost(s.Item1, s.Item2) < 0) s = NearestOpen(s, w, h, Cost);
            var g = Cell(sub.X, sub.Z);
            // (a sub-goal in a house or a hedge: the open cell nearest to it)
            if (Cost(g.Item1, g.Item2) < 0) g = NearestOpen(g, w, h, Cost);
            var cells = GridRoute.Find(w, h, s, g, Cost, Step, 1f, margin > 20f ? 150_000 : 40_000, out bool reached);
            fine.Clear(); fineIdx = 0;
            fineReachedSub = reached;
            if (cells == null || cells.Count < 2) { fineReachedSub = false; return cells != null && reached; }
            cells = GridRoute.Smooth(cells, Cost, Step, 30);
            for (int i = 1; i < cells.Count; i++)
            {
                var (cx, cz) = cells[i];
                float wx = (gx0 + cx + 0.5f) * FineCell, wz = (gz0 + cz + 0.5f) * FineCell;
                fine.Add(new Vector3(wx, Probe(gx0 + cx, gz0 + cz).Floor, wz));
            }
            fineFinal = end && reached;
            if (end && reached && fine.Count > 0) fine[^1] = new Vector3(Goal.X, fine[^1].Y, Goal.Z);
            return true;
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

        float refY;
        static readonly CapsuleShape3D body = new() { Radius = 0.3f, Height = 1.2f };
        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        /// <summary>A fine cell (global index): the floor's height there and how dear it is (below 0: blocked).</summary>
        (float Floor, float Cost) Probe(int gx, int gz)
        {
            long key = ((long)gx << 32) ^ (uint)gz;
            if (probes.TryGetValue(key, out var v)) return v;
            float x = (gx + 0.5f) * FineCell, z = (gz + 0.5f) * FineCell;
            probes[key] = v = Measure(x, z);
            return v;
        }

        (float, float) Measure(float x, float z)
        {
            var t = world.Terrain;
            if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 1f) || WorldLayout.Storm(x, z) > 0.1f) return (0f, -1f);
            float h = t.HeightAt(x, z);
            float water = t.WaterAt(x, z);
            float depth = float.IsNaN(water) ? 0f : water - h;
            if (depth > 0.9f) return stopAtWater ? (water, 1.5f) : (water - PlayerCharacter.FloatDepth, CoarseMap.Swim);
            var space = world.GetWorld3D().DirectSpaceState;
            float top = MathF.Max(h, MathF.Min(refY, h + 3f)) + 1.7f;
            var ray = PhysicsRayQueryParameters3D.Create(new Vector3(x, top, z), new Vector3(x, h - 0.6f, z), Solid);
            var hit = space.IntersectRay(ray);
            float floor = hit.Count > 0 ? hit["position"].AsVector3().Y : h;
            var q = new PhysicsShapeQueryParameters3D
            {
                Shape = body, CollisionMask = Solid,
                Transform = new Transform3D(Basis.Identity, new Vector3(x, floor + 1.05f, z)),
            };
            if (space.IntersectShape(q, 1).Count > 0) return (floor, -1f);
            return (floor, depth > 0.2f ? CoarseMap.Wade : 1f);
        }

        void MarkBlocked(Vector3 at, float r)
        {
            for (float dz = -r; dz <= r; dz += FineCell)
                for (float dx = -r; dx <= r; dx += FineCell)
                {
                    int gx = (int)MathF.Floor((at.X + dx) / FineCell), gz = (int)MathF.Floor((at.Z + dz) / FineCell);
                    long key = ((long)gx << 32) ^ (uint)gz;
                    var f = probes.TryGetValue(key, out var v) ? v.Floor : at.Y;
                    probes[key] = (f, -1f);
                }
        }

        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    }
}
