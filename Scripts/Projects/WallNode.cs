// A town's wall where it stands: a node for each of its parts (gates, towers, the stretches between them: Model/WallPlan.cs), each at the
// stage the money has brought it to. A part whose stage changes is made anew for the new one off the main thread (ProjectMeshes.Wall*.cs)
// and put in whole, one a frame: what is new at that stage is let down onto its place in dust and hammering. What one bumps into, climbs,
// sits on and cooks at is there wherever anybody is; the fine meshes only near the camera (and of the part the page of the board
// shows), else a simple mesh of the part, as with the lots (Building/LotNode.Away.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Projects.Model;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    public sealed partial class WallNode : SiteNode
    {
        /// <summary>From so near the fine meshes are drawn; they are made a little farther off, and freed farther still.</summary>
        static readonly float FineTo = Soon ? 70f : 120f;
        const float MakeFrom = 35f, FreeFrom = 80f;
        /// <summary>So many parts are made at once.</summary>
        const int Most = 3;

        sealed record Made(Work Work, List<MeshClusters.Surface> Far, int Stage, bool Fine);

        sealed class Part
        {
            public WallPart Of;
            public Node3D Root, Near;
            public MeshInstance3D Body, Fresh, Far;
            public StaticBody3D Hard, Soft;
            public readonly List<OmniLight3D> Lamps = new();
            public int Stage = -1, Triangles;
            /// <summary>Its fine meshes are there.</summary>
            public bool Fine;
            public Task<Made> Making;
            /// <summary>Seconds since what is new was put there (its landing).</summary>
            public float Age = 9f;
            public bool Spoilt;
        }

        readonly List<Part> parts = new();
        readonly Vector3 origin;
        public WallPlan Plan { get; }
        public TownWall Line => Plan.Line;

        public WallNode(ProjectsFeature f, Project p) : base(f, p)
        {
            Plan = p.Wall;
            Position = origin = new Vector3(Line.Middle.X, 0f, Line.Middle.Z);
            foreach (var g in Line.Gates) AddBoard(BoardBy(g));
            foreach (var of in Plan.Parts)
            {
                var at = ProjectMeshes.WallAt(of);
                var u = new Part { Of = of, Root = new Node3D { Name = of.Id, Transform = new Transform3D(at.Basis, at.Origin - origin) } };
                u.Far = new MeshInstance3D { Name = "Far", Visible = false };
                u.Near = new Node3D { Name = "Near" };
                u.Root.AddChild(u.Far); u.Root.AddChild(u.Near);
                AddChild(u.Root);
                parts.Add(u);
            }
        }

        public override void _Ready() => PutBoards();

        public override void _ExitTree() { foreach (var u in parts) Leave(u); }

        /// <summary>By every gate, on the town's side, beside the road and clear of the wall, its face to the town.</summary>
        Transform3D BoardBy(WallPost g)
        {
            var hf = GameWorld.Current.HF;
            (float X, float Z) best = (-4.6f, 5.4f);
            float most = -1e9f;
            foreach (float z in new[] { 5.4f, 6.4f, 7.6f, 9f })
                foreach (float x in new[] { -4.4f, 4.4f, -5.4f, 5.4f, -7f, 7f, -9f, 9f })
                {
                    // (room for the board and for whoever stands before it)
                    float score = -0.12f * (z + Mathf.Abs(x));
                    foreach (var p in new[] { g.World(x, z), g.World(x - 0.9f, z), g.World(x + 0.9f, z), g.World(x, z + 1.4f) })
                    {
                        if (Line.Dist(p, 3f) < 1.2f) score -= 40f;
                        if (WorldLayout.RoadEdgeDist(p, out _) < 0.4f) score -= 10f;
                        if (WorldLayout.LotsAt(p).Any(l => WorldLayout.InLot(p, l, 0.6f))) score -= 60f;
                    }
                    if (score > most) { most = score; best = (x, z); }
                }
            var at = g.World(best.X, best.Z);
            return new Transform3D(new Basis(Vector3.Up, g.Yaw + Mathf.Pi), new Vector3(at.X, hf.Height(at.X, at.Z), at.Z) - origin);
        }

        // ------------------------------------------------------------------ going up

        Made Make(WallPart of, int stage, bool fine, bool apart)
        {
            var hf = GameWorld.Current.HF;
            var w = ProjectMeshes.Wall(Plan, of, stage, hf.Height, apart, snow);
            var far = MeshClusters.Simplify(MeshClusters.Gather(new[] { (w.B, Transform3D.Identity), (w.Fresh, Transform3D.Identity) }), of.Run != null ? 0.42f : 0.36f);
            if (fine) { w.B.PrepareAll(); w.Fresh.PrepareAll(); }
            return new Made(w, far, stage, fine);
        }

        // (by itself: what a lambda holds is made where the block it stands in begins, needed or not)
        void Begin(Part u, int stage, bool fine, bool apart) => u.Making = Task.Run(() => Make(u.Of, stage, fine, apart));

        public override IEnumerable<float> Rising()
        {
            PutBoards(wait: true);
            Shown = Target();
            var eye = Eye;
            var want = parts.Where(u => u.Stage != u.Of.StageAt(Shown)).ToList();
            // (a few ahead at a time: each is many megabytes till it is on the card)
            int ahead = Math.Clamp(System.Environment.ProcessorCount - 2, 2, 8), begun = 0;
            for (int i = 0; i < want.Count; i++)
            {
                for (; begun < Math.Min(want.Count, i + ahead); begun++) Begin(want[begun], want[begun].Of.StageAt(Shown), eye is Vector3 e && Off(want[begun], e) < FineTo + MakeFrom, false);
                var u = want[i];
                while (!u.Making.IsCompleted) { System.Threading.Thread.Sleep(2); yield return (float)i / want.Count; }
                var t = u.Making;
                u.Making = null;
                if (t.IsFaulted) Spoil(u, t); else Put(u, t.Result, false);
                yield return (i + 1f) / want.Count;
            }
            Gauge();
        }

        static void Spoil(Part u, Task<Made> t)
        {
            u.Making = null; u.Spoilt = true;
            GD.PrintErr($"[projects] town wall, {u.Of.Id}: {t.Exception?.InnerException}");
        }

        /// <summary>How far the eye is from a part, over the ground.</summary>
        float Off(Part u, Vector3 eye)
        {
            var p = new P2(eye.X, eye.Z);
            if (u.Of.Run is not { } r) return Mathf.Max(0f, (p - u.Of.Post.At).Length - 6f);
            float s = Mathf.Clamp((p - r.A).Dot(r.U), 0f, r.Long);
            return (p - r.At(s)).Length;
        }

        void Leave(Part u) { Ladders.RemoveOf(u); Seats.RemoveOf(u); Hearths.RemoveOf(u); }

        void Put(Part u, Made m, bool now)
        {
            var w = m.Work;
            bool changed = u.Stage != m.Stage;
            u.Stage = m.Stage;
            u.Triangles = w.B.TriangleCount + w.Fresh.TriangleCount;
            // from afar
            u.Far.Mesh?.Dispose();
            u.Far.Mesh = MeshClusters.Make(m.Far);
            u.Far.Visible = u.Far.Mesh != null;
            // from nearby
            Unmesh(u);
            if (m.Fine)
            {
                MeshInstance3D Of(MeshBuilder b, string name) { if (b.VertexCount == 0) return null; var mi = new MeshInstance3D { Name = name, Mesh = b.ToMesh() }; u.Near.AddChild(mi); return mi; }
                u.Body = Of(w.B, "Body"); u.Fresh = Of(w.Fresh, "Fresh");
                u.Fine = true;
            }
            Link(u);
            if (changed)
            {
                Leave(u);
                foreach (var l in u.Lamps) l.QueueFree();
                u.Lamps.Clear();
                u.Hard?.QueueFree(); u.Soft?.QueueFree();
                (u.Hard, u.Soft) = (Bodies(u, w, false), Bodies(u, w, true));
                Furnish(u, w);
                if (now)
                {
                    u.Age = 0f;
                    Free(u);
                    if (Eye is Vector3 e && Off(u, e) < 140f)
                    {
                        var (c, size) = Middle(u);
                        Dusty(c, size); Hammer(c);
                    }
                }
            }
            w.Release();
        }

        /// <summary>Which of the two is drawn when: with no fine meshes the simple one from up close as well.</summary>
        void Link(Part u)
        {
            u.Far.VisibilityRangeBegin = u.Fine ? FineTo : 0f;
            u.Far.VisibilityRangeBeginMargin = u.Fine ? FineTo * 0.08f : 0f;
            u.Near.VisibilityParent = u.Fine && u.Far.Visible ? u.Near.GetPathTo(u.Far) : new NodePath();
        }

        static void Unmesh(Part u)
        {
            foreach (var mi in new[] { u.Body, u.Fresh }) if (mi != null) { var mesh = mi.Mesh; mi.Mesh = null; mesh?.Dispose(); mi.QueueFree(); }
            u.Body = u.Fresh = null;
            u.Fine = false;
        }

        static StaticBody3D Bodies(Part u, Work w, bool soft)
        {
            if (!w.Hulls.Any(h => h.Soft == soft) && (!soft || w.Boxes.Count == 0)) return null;
            var body = new StaticBody3D { Name = soft ? "Soft" : "Hard", CollisionLayer = soft ? Terrain.LayerProp : Terrain.LayerBuilding, CollisionMask = 0 };
            foreach (var (points, s) in w.Hulls) if (s == soft) body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points } });
            if (soft) foreach (var (at, size) in w.Boxes) body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = at });
            u.Root.AddChild(body);
            return body;
        }

        void Furnish(Part u, Work w)
        {
            var to = u.Root.GlobalTransform;
            float turned = u.Root.GlobalRotation.Y;
            foreach (var (foot, top, exit, yaw) in w.Climbs)
                Ladders.Add(new Ladder { Owner = u, Name = $"{P.Id}:{u.Of.Id}", Foot = to * foot, Top = to * top, Exit = to * exit, Yaw = turned + yaw, TopReach = 0.6f, FootReach = 0.9f });
            int n = 0;
            foreach (var (at, stand, yaw, _) in w.Seats) Seats.Add(new Seat { Owner = u, Name = "bench", Key = (1, n++), At = to * at, Stand = to * stand, Yaw = turned + yaw, Reach = 0.22f });
            foreach (var at in w.Fires) { var p = to * at; Hearths.Add(new Hearth { Owner = u, Kind = "brazier", At = p, Floor = to.Origin.Y, Reach = 1.9f }); }
            foreach (var at in w.Lamps) { var l = Lamp(at); u.Root.AddChild(l); u.Lamps.Add(l); }
        }

        (Vector3 C, Vector3 Size) Middle(Part u)
        {
            var at = u.Root.Position;
            if (u.Of.Run is { } r)
            {
                var c = r.At(r.Long * 0.5f);
                return (new Vector3(c.X, 0, c.Z) - new Vector3(origin.X, 0, origin.Z) + Vector3.Up * ((r.YA + r.YC) * 0.5f - TownWall.High * (1f - u.Stage / 6f)), new Vector3(Mathf.Abs(r.U.X) * r.Long + 2f, 1.5f, Mathf.Abs(r.U.Z) * r.Long + 2f));
            }
            return (at + Vector3.Up * (u.Of.Post.Gate ? 1.1f * u.Stage : 1.3f * u.Stage - TownWall.High), new Vector3(7f, 1.5f, 7f));
        }

        /// <summary>The player stands where stone comes: up on it if one walks there already, else beside it, on the town's side.</summary>
        void Free(Part u)
        {
            var p = GameWorld.Current?.Player;
            if (p == null || SharedWorld.LocalAbsent || p.Riding != null) return;
            var here = new P2(p.GlobalPosition.X, p.GlobalPosition.Z);
            if (Off(u, p.GlobalPosition) > 3f || Line.Dist(here, 1f, false) > 0.05f) return;
            float walk = u.Of.Run is { } r ? r.WalkAt((here - r.A).Dot(r.U)) : u.Of.Post.Walk;
            if (p.GlobalPosition.Y > walk - 0.4f) return;
            var hf = GameWorld.Current.HF;
            for (float d = 1f; d < 14f; d += 0.5f)
                for (int k = 0; k < 16; k++)
                {
                    float a = Mathf.Tau * k / 16f;
                    var q = here + new P2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    // (clear of the scaffold too)
                    if (Line.Dist(q, 4f, false) < 2.4f || !Line.Inside(q)) continue;
                    p.Teleport(new Vector3(q.X, hf.Height(q.X, q.Z) + 0.1f, q.Z), p.GlobalRotation.Y);
                    return;
                }
        }

        // ------------------------------------------------------------------ every frame

        public override void Step(float dt)
        {
            PutBoards();
            Follow(dt, 0.004f, 14f);
            StepHammer(dt);
            var eye = Eye ?? GameWorld.Current.Player.GlobalPosition;
            Raise(eye);
            foreach (var u in parts)
            {
                if (u.Age >= 0.6f) continue;
                u.Age += dt;
                float k = Mathf.Clamp(1f - u.Age / 0.45f, 0f, 1f);
                if (u.Fresh != null) u.Fresh.Position = new Vector3(0, 0.35f * k * k, 0);
            }
            bool night = GameWorld.Current.Time.Night > 0.3f;
            foreach (var u in parts)
            {
                if (u.Lamps.Count == 0) continue;
                bool lit = night && Off(u, eye) < LampsTo + 30f;
                foreach (var l in u.Lamps) if (l.Visible != lit) l.Visible = lit;
            }
        }

        void Raise(Vector3 eye)
        {
            int busy = 0;
            bool put = false;
            var watched = feature.Watching(this) ? Watched : null;
            Part first = null;
            float best = float.MaxValue;
            foreach (var u in parts)
            {
                float off = u.Of == watched ? 0f : Off(u, eye);
                int stage = u.Of.StageAt(Shown);
                if (u.Making is { } t)
                {
                    if (!t.IsCompleted) { busy++; continue; }
                    if (put) continue;
                    u.Making = null;
                    if (t.IsFaulted) { Spoil(u, t); continue; }
                    // (one at another stage by now all the same: more of them come after it)
                    Put(u, t.Result, true);
                    put = true;
                    continue;
                }
                if (u.Fine && u.Stage == stage && off > FineTo + FreeFrom) { Unmesh(u); Link(u); continue; }
                if (u.Spoilt || u.Stage == stage && (u.Fine || off > FineTo + MakeFrom)) continue;
                if (off < best) { best = off; first = u; }
            }
            if (first == null || busy >= Most) return;
            int to = first.Of.StageAt(Shown);
            Begin(first, to, best < FineTo + MakeFrom, to > first.Stage && first.Stage >= 0);
        }

        // ------------------------------------------------------------------ what others ask

        /// <summary>What the page of its board looks at: where they are at work.</summary>
        WallPart Watched => P.Finished && Shown >= 1f ? Plan.Parts[Line.Posts.IndexOf(Line.GateBy(new P2(GameWorld.Current.Player.GlobalPosition.X, GameWorld.Current.Player.GlobalPosition.Z))) * 2] : (Plan.Last(Shown) ?? Plan.Steps[0]).Part;

        public override (Vector3 At, float High, float Wide, float Yaw) Sight
        {
            get
            {
                var w = Watched;
                if (w.Run is { } r) { var m = r.At(r.Long * 0.5f); return (new Vector3(m.X, (r.YA + r.YC) * 0.5f - TownWall.High, m.Z), 7f, Mathf.Min(r.Long, 22f), Mathf.Atan2(-r.Out.X, -r.Out.Z)); }
                return (new Vector3(w.Post.At.X, w.Post.Gate ? w.Post.Road : w.Post.Walk - TownWall.High, w.Post.At.Z), w.Post.Gate ? 13f : w.Post.Kind == WallPostKind.Hat ? 12f : 7.5f, w.Post.Gate ? 25f : 17f, w.Post.Yaw);
            }
        }

        public override bool Busy => Shown != Target() || parts.Any(u => u.Making != null || !u.Spoilt && u.Stage != u.Of.StageAt(Shown));
        public override IEnumerable<string> Pieces => parts.Select(u => $"{u.Of.Id}:{u.Stage}");
        public override int Triangles => parts.Sum(u => u.Triangles);
    }
}
