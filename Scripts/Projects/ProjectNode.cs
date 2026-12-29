// One project where it stands: the pieces of it that are up (which: Model/Projects.cs, by the share of the money that is in; what they
// look like: ProjectMeshes), each with what one bumps into, its ladders, seats, lamps and moving parts, and the board one gives at. What
// is shown runs after what was paid, so that money pouring in is seen as pieces going up one after the other, in dust and hammering.
// Pieces are made off the main thread and put in one a frame. Seen from afar all of it is one simple mesh, as a lot is.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Projects.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    /// <summary>The board before a project: E gives something for it.</summary>
    public sealed class ProjectBoard : IInteractable
    {
        public readonly ProjectsFeature Feature;
        public readonly ProjectNode Node;
        public ProjectBoard(ProjectsFeature f, ProjectNode n) { Feature = f; Node = n; }
        Project P => Node.P;
        public string Name => Loc.T(P.Kind.Name);
        public Vector3 InteractPoint => Node.ToGlobal(Node.BoardAt + new Vector3(0, 0.6f, -0.3f));
        public Vector3 MarkerPoint => Node.ToGlobal(Node.BoardAt + new Vector3(0, 2.75f, 0));
        public float InteractRadius => 2.6f;
        public string InteractPrompt => P.Finished ? Loc.F("{0}: see who paid for it", Name) : Loc.F("{0}: give something for it", Name);
        public string InteractTitle => P.Finished ? Name : Loc.F("{0}, {1} of {2} coins", Name, ProjectsFeature.Count(P.Paid), ProjectsFeature.Count(P.Cost));
        public string InteractVerb => P.Finished ? Loc.T("See who paid for it") : Loc.T("Give something");
        public void Interact(PlayerCharacter p) => Feature.Open(Node);
    }

    public sealed partial class ProjectNode : Node3D
    {
        /// <summary>Up to this near all of it is drawn, piece by piece.</summary>
        static readonly bool Soon = GraphicsFeature.Started.SimpleAfar;
        const float LampsTo = 90f;

        sealed class Up
        {
            public string Id;
            public bool Works;
            public Node3D Node;
            public Work Work;
            public List<MeshClusters.Surface> Far;
            public readonly List<OmniLight3D> Lamps = new();
            /// <summary>Seconds since it was put up (its landing).</summary>
            public float Age = 9f;
        }

        public Project P { get; private set; }
        public ProjectBoard Board { get; }
        /// <summary>How much of it is shown: it runs after the share that is paid.</summary>
        public float Shown { get; private set; }
        public Vector3 BoardAt { get; }
        readonly ProjectsFeature feature;
        readonly bool snow;
        readonly Dictionary<string, Up> up = new();
        readonly Dictionary<string, Task<(Work, List<MeshClusters.Surface>)>> making = new();
        readonly Node3D near = new() { Name = "Near" };
        readonly MeshInstance3D far;
        readonly MeshInstance3D gauge;
        bool linked, farStale = true;
        float still;
        int farGen;
        FireworksNode show;
        MeshInstance3D steam, steam2;
        AudioStreamPlayer3D bell, hammer, spring;
        static Task<AudioStreamWav> bellWav, hammerWav, springWav;
        float hammerIn;

        public ProjectNode(ProjectsFeature f, Project p)
        {
            feature = f; P = p;
            Name = p.Id;
            snow = WorldLayout.Snowy(p.Site.Center);
            BoardAt = new Vector3(p.Kind.Board.X, 0, p.Kind.Board.Z);
            Transform = new Transform3D(new Basis(Vector3.Up, p.Site.Turns * Mathf.Pi * 0.5f), new Vector3(p.Site.Center.X, p.Pad, p.Site.Center.Z));
            float from = p.Kind.Id == ProjectKinds.Tower ? (Soon ? 150f : 260f) : Soon ? 110f : 170f;
            far = new MeshInstance3D { Name = "Far", Visible = false, VisibilityRangeBegin = from, VisibilityRangeBeginMargin = from * 0.08f };
            AddChild(far);
            AddChild(near);
            Board = new ProjectBoard(f, this);
            gauge = new MeshInstance3D { Name = "Gauge", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 60f };
        }

        static readonly Dictionary<(string, bool), (Mesh Mesh, Work Work)> boards = new();
        static Mesh gaugeMesh;

        public override void _Ready()
        {
            if (P.Kind.Id == ProjectKinds.Springs) Lawn.KeepOff(P.Site.Center, Dug);
            var key = (P.Kind.Id, snow);
            if (!boards.TryGetValue(key, out var bd)) { var w = ProjectMeshes.Board(P.Kind.Id, snow); boards[key] = bd = (w.B.ToMesh(), w); }
            var board = new MeshInstance3D { Name = "Board", Mesh = bd.Mesh, Position = BoardAt, VisibilityRangeEnd = 220f };
            AddChild(board);
            gauge.Mesh = gaugeMesh ??= ProjectMeshes.Gauge().ToMesh();
            gauge.Position = ProjectMeshes.GaugeAt;
            board.AddChild(gauge);
            Solid(board, bd.Work, Terrain.LayerProp);
            if (P.Kind.Pot) { show = new FireworksNode { Name = "Show" }; AddChild(show); }
        }

        /// <summary>It was given to, or finished.</summary>
        public void Update(Project p) { P = p; }

        public override void _ExitTree()
        {
            foreach (var u in up.Values) { Ladders.RemoveOf(u); Seats.RemoveOf(u); }
            if (P.Kind.Id == ProjectKinds.Springs) Lawn.GrowAgain(P.Site.Center, Dug);
        }

        /// <summary>So far round its middle the springs' ground is dug up: no grass there.</summary>
        const float Dug = 3.2f;

        /// <summary>The grass round it is planted anew: something came or went.</summary>
        void Mow()
        {
            var (x0, z0, x1, z1) = Plots.Bounds(P.Site);
            GameWorld.Current?.Feature<Lawn>()?.Stale(x0, z0, x1, z1);
        }

        // ------------------------------------------------------------------ putting it up

        IEnumerable<Piece> Wanted(float share) => P.Kind.Pieces.Where(p => p.Stands(share));

        /// <summary>Stands as it should at once.</summary>
        public void Now() { foreach (var _ in Rising()) { } }

        /// <summary>The same in parts, a piece at a time (a world that is loaded, behind the loading screen): the pieces are built off the
        /// main thread meanwhile.</summary>
        public IEnumerable<float> Rising()
        {
            Shown = Target();
            foreach (var id in up.Keys.Where(k => !P.Kind.Pieces.First(p => p.Id == k).Stands(Shown)).ToList()) Drop(id);
            var want = Wanted(Shown).Where(p => !up.ContainsKey(p.Id)).ToList();
            var made = want.Select(p => Task.Run(() => Make(p.Id))).ToList();
            for (int i = 0; i < want.Count; i++)
            {
                while (!made[i].Wait(10)) yield return (float)i / want.Count;
                Put(want[i], made[i].Result, false);
                yield return (i + 1f) / want.Count;
            }
            Gauge();
        }

        (Work, List<MeshClusters.Surface>) Make(string id)
        {
            var w = ProjectMeshes.Build(P.Kind.Id, id, snow);
            var parts = new List<(MeshBuilder, Transform3D)> { (w.B, Transform3D.Identity) };
            foreach (var (name, at, yaw, shape) in w.Moving) if (name is "bell") parts.Add((shape, new Transform3D(new Basis(Vector3.Up, yaw), at)));
            return (w, MeshClusters.Simplify(MeshClusters.Gather(parts), id == "dials" ? 0.16f : P.Kind.Id == ProjectKinds.Tower ? 0.34f : 0.26f).ConvertAll(s => s.Kept()));
        }

        static void Solid(Node3D to, Work w, uint layer)
        {
            if (w.Boxes.Count == 0 && w.Solid.TriangleCount == 0) return;
            var body = new StaticBody3D { Name = "Body", CollisionLayer = layer, CollisionMask = 0 };
            foreach (var (at, size) in w.Boxes) body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = at });
            if (w.Solid.TriangleCount > 0) body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = w.Solid.Faces(), BackfaceCollision = true } });
            to.AddChild(body);
        }

        void Put(Piece piece, (Work Work, List<MeshClusters.Surface> Far) made, bool now)
        {
            var w = made.Work;
            var u = new Up { Id = piece.Id, Works = piece.Works, Work = w, Far = made.Far, Node = new Node3D { Name = piece.Id } };
            if (w.B.VertexCount > 0) u.Node.AddChild(new MeshInstance3D { Name = "Mesh", Mesh = w.B.ToMesh() });
            foreach (var (id, at, yaw, shape) in w.Moving)
            {
                var pivot = new Node3D { Name = id, Transform = new Transform3D(new Basis(Vector3.Up, yaw), at) };
                var turn = new Node3D { Name = "Turn" };
                pivot.AddChild(turn);
                turn.AddChild(new MeshInstance3D { Mesh = shape.ToMesh() });
                u.Node.AddChild(pivot);
            }
            near.AddChild(u.Node);
            // (what they work with one sees through with the camera: it does not stop at every pole)
            Solid(u.Node, w, piece.Works || P.Kind.Id != ProjectKinds.Tower ? Terrain.LayerProp : Terrain.LayerBuilding);
            float turned = GlobalRotation.Y;
            foreach (var (foot, top, exit, name) in w.Ladders)
                Ladders.Add(new Ladder { Owner = u, Name = $"{P.Id}:{piece.Id}", Foot = ToGlobal(foot), Top = ToGlobal(top), Exit = ToGlobal(exit), Yaw = turned, TopReach = 0.6f, FootReach = 0.9f });
            int n = 0;
            foreach (var (at, stand, yaw, _) in w.Seats) Sit(u, "bench", n++, at, stand, yaw);
            if (piece.Id == "pool2") foreach (var (at, stand, yaw) in ProjectMeshes.Soaks()) Sit(u, "hot spring", n++, at, stand, yaw);
            foreach (var at in w.Lamps)
            {
                var l = new OmniLight3D { Position = at, LightColor = Palette.Hex("#ffd59a"), LightEnergy = 1.7f, OmniRange = 7f, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = LampsTo, DistanceFadeLength = 25f };
                u.Node.AddChild(l);
                u.Lamps.Add(l);
            }
            up[piece.Id] = u;
            farStale = true; still = 0f;
            Mow();
            if (piece.Id == "flume") Vapours(u.Node);
            if (!now) return;
            u.Age = 0f;
            Free(w);
            if (Sees(140f))
            {
                var (c, size) = Middle(w);
                var puff = Dwarves.HallsFeature.Dust(c, size * 0.5f + Vector3.One * 0.3f, Mathf.Clamp((int)(size.X * size.Y + size.X * size.Z), 8, 40), true);
                AddChild(puff);
                puff.Emitting = true;
                GetTree().CreateTimer(4.0).Timeout += () => { if (IsInstanceValid(puff)) puff.QueueFree(); };
            }
            if (hammerIn <= 0f) { hammerIn = 1.9f; Play(ref hammer, "Hammer", SeaSound.Get(ref hammerWav, ProjectSounds.RenderHammer), Middle(w).C, 9f, 130f, -4f); }
        }

        void Sit(object owner, string name, int k, Vector3 at, Vector3 stand, float yaw) => Seats.Add(new Seat
        {
            Owner = owner, Name = name, Key = (1, k), At = ToGlobal(at), Stand = ToGlobal(stand), Yaw = GlobalRotation.Y + yaw, Reach = 0.22f,
        });

        static (Vector3 C, Vector3 Size) Middle(Work w)
        {
            if (w.Boxes.Count == 0) return (Vector3.Up, new Vector3(2, 2, 2));
            Vector3 lo = Vector3.One * 1e6f, hi = -lo;
            foreach (var (at, size) in w.Boxes) { float r = size.Length() * 0.5f; var e = new Vector3(Mathf.Min(r, size.X), Mathf.Min(r, size.Y), Mathf.Min(r, size.Z)) * 0.5f; lo = lo.Min(at.Origin - e); hi = hi.Max(at.Origin + e); }
            return ((lo + hi) * 0.5f, hi - lo);
        }

        /// <summary>The player stands where a piece comes: beside the board instead.</summary>
        void Free(Work w)
        {
            var p = GameWorld.Current?.Player;
            if (p == null || SharedWorld.LocalAbsent) return;
            foreach (float y in new[] { 0.35f, 1.2f })
            {
                var at = ToLocal(p.GlobalPosition + Vector3.Up * y);
                foreach (var (xf, size) in w.Boxes)
                {
                    var q = (xf.AffineInverse() * at).Abs() - size * 0.5f;
                    if (q.X > 0.2f || q.Y > 0.05f || q.Z > 0.2f) continue;
                    p.Teleport(BoardStand + Vector3.Up * 0.1f, GlobalRotation.Y + Mathf.Pi);
                    return;
                }
            }
        }

        /// <summary>Where one stands to read the board (world).</summary>
        public Vector3 BoardStand
        {
            get
            {
                var p = ToGlobal(BoardAt + new Vector3(0, 0, -1.35f));
                return new Vector3(p.X, GameWorld.Current.HF.Height(p.X, p.Z), p.Z);
            }
        }

        void Drop(string id)
        {
            if (!up.Remove(id, out var u)) return;
            Ladders.RemoveOf(u); Seats.RemoveOf(u);
            LinkFar(false);
            u.Node.QueueFree();
            farStale = true; still = 0f;
            Mow();
        }

        // ------------------------------------------------------------------ from afar

        void LinkFar(bool on)
        {
            if (linked == on) return;
            linked = on;
            near.VisibilityParent = on ? near.GetPathTo(far) : new NodePath();
        }

        void MakeFar(float dt)
        {
            if (!farStale) return;
            if (far.Visible) { LinkFar(false); far.Visible = false; }
            if ((still += dt) < 1.2f || making.Count > 0) return;
            farStale = false;
            BeginFar(++farGen);
        }

        void BeginFar(int gen)
        {
            var parts = up.Values.Where(u => u.Far != null).SelectMany(u => u.Far).ToList();
            Task.Run(() =>
            {
                var done = MeshClusters.Join(parts);
                Callable.From(() =>
                {
                    if (gen != farGen || farStale || !IsInstanceValid(this) || !IsInsideTree()) return;
                    far.Mesh = MeshClusters.Make(done);
                    far.Visible = far.Mesh != null;
                    LinkFar(far.Visible);
                }).CallDeferred();
            });
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>The share that should be shown: what is paid, and during a show what is not yet shot off.</summary>
        float Target()
        {
            if (feature.ShowAt(P) is double t && show != null) return Mathf.Lerp(P.ShowPaid / (float)P.Cost, P.Share, (float)Math.Clamp(t / Math.Max(1.0, feature.ShowOf(P).Length - 4.0), 0, 1));
            return P.Share;
        }

        bool Sees(float within) => GameWorld.Current?.Cam?.Camera is Camera3D cam && cam.GlobalPosition.DistanceTo(GlobalPosition) < within;

        public void Step(float dt)
        {
            float to = Target();
            if (Shown != to)
            {
                Shown = Mathf.MoveToward(Shown, to, dt * Mathf.Max(0.03f, Mathf.Abs(to - Shown) / 6f));
                Gauge();
            }
            Raise();
            foreach (var u in up.Values)
                if (u.Age < 0.6f)
                {
                    // (it is let down the last bit onto its place)
                    u.Age += dt;
                    float k = Mathf.Clamp(1f - u.Age / 0.45f, 0f, 1f);
                    u.Node.Position = new Vector3(0, 0.35f * k * k, 0);
                }
            hammerIn -= dt;
            MakeFar(dt);
            var world = GameWorld.Current;
            float away = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(GlobalPosition) : 1e6f;
            bool dark = world.Time.Night > 0.3f && away < LampsTo + 30f;
            foreach (var u in up.Values) foreach (var l in u.Lamps) if (l.Visible != dark) l.Visible = dark;
            if (P.Kind.Id == ProjectKinds.Tower) Clock(world.Time, away, dt);
            else if (P.Kind.Id == ProjectKinds.Springs) Spring(away, world.Time);
            else Show(dt, world);
        }

        // (by itself: what a lambda holds is made where the block it stands in begins, needed or not)
        void Begin(string id) => making[id] = Task.Run(() => Make(id));

        bool Raise()
        {
            var pieces = P.Kind.Pieces;
            for (int k = 0; k < pieces.Count; k++)
            {
                var piece = pieces[k];
                bool want = piece.Stands(Shown), is_ = up.ContainsKey(piece.Id);
                if (!want) { if (is_) { Drop(piece.Id); return true; } continue; }
                if (is_) continue;
                if (making.TryGetValue(piece.Id, out var t))
                {
                    if (!t.IsCompleted) continue;
                    making.Remove(piece.Id);
                    if (t.IsFaulted) { GD.PrintErr($"[projects] {P.Kind.Id} {piece.Id}: {t.Exception?.InnerException}"); making[piece.Id] = new TaskCompletionSource<(Work, List<MeshClusters.Surface>)>().Task; continue; }
                    Put(piece, t.Result, true);
                    return true;
                }
                if (making.Count < 3) Begin(piece.Id);
            }
            if (making.Count > 0) foreach (var id in making.Where(m => m.Value.IsCompleted && !P.Kind.Pieces.First(p => p.Id == m.Key).Stands(Shown)).Select(m => m.Key).ToList()) making.Remove(id);
            return false;
        }

        void Gauge() => gauge.Scale = new Vector3(Mathf.Max(0.004f, ProjectMeshes.GaugeLong * Shown), 1f, 1f);

        Node3D Turn(string piece, string part) => up.TryGetValue(piece, out var u) ? u.Node.GetNodeOrNull<Node3D>(part + "/Turn") : null;

        void Play(ref AudioStreamPlayer3D p, string name, AudioStreamWav wav, Vector3 at, float unit, float far, float db)
        {
            if (wav == null || DisplayServer.GetName() == "headless") return;
            if (p == null) AddChild(p = new AudioStreamPlayer3D { Name = name, UnitSize = unit, MaxDistance = far, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance });
            p.Position = at; p.Stream = wav; p.VolumeDb = db;
            p.Play();
        }

        // ---- the clock tower

        readonly List<Node3D> hands = new();
        int strokes;
        float nextStroke, swing, swingT;
        int struck = -1;

        /// <summary>How often the bell strikes at an hour: a full peal four times a day, one soft stroke else, none in the small hours.</summary>
        public static int Strokes(int hour) => hour is 6 or 12 or 18 or 21 ? 5 : hour is >= 23 or < 6 ? 0 : 1;

        void Clock(DayNight time, float away, float dt)
        {
            if (up.TryGetValue("dials", out var d) && away < 320f)
            {
                if (hands.Count == 0 || !IsInstanceValid(hands[0])) { hands.Clear(); foreach (var c in d.Node.GetChildren()) if (c is Node3D n && c.GetNodeOrNull("Turn") is Node3D t) hands.Add(t); }
                float h = time.Hour % 12f / 12f * Mathf.Tau, m = time.Hour % 1f * Mathf.Tau;
                for (int i = 0; i < hands.Count; i++) hands[i].Rotation = new Vector3(0, 0, i % 2 == 0 ? h : m);
            }
            else if (d == null) hands.Clear();
            if (!up.ContainsKey("bell")) { struck = -1; return; }
            SeaSound.Get(ref bellWav, ProjectSounds.RenderBell);
            int hour = (int)time.Hour;
            if (struck != hour)
            {
                // (not when the clock was moved, or as one comes into the world: only as the hour passes)
                if (struck >= 0 && time.Hour % 1f < 0.06f) { strokes = Strokes(hour); nextStroke = 0f; }
                struck = hour;
            }
            if (strokes > 0 && (nextStroke -= dt) <= 0f)
            {
                strokes--;
                nextStroke = 1.7f;
                swing = 1f;
                if (away < 700f) Play(ref bell, "Bell", SeaSound.Get(ref bellWav, ProjectSounds.RenderBell), ProjectMeshes.BellAt, 26f, 700f, Strokes(hour) > 1 ? 0f : -9f);
            }
            if (swing <= 0.002f || away > 260f) return;
            swingT += dt; swing *= Mathf.Exp(-dt * (strokes > 0 ? 0.05f : 0.45f));
            if (Turn("bell", "bell") is Node3D b) b.Rotation = new Vector3(0.5f * swing * Mathf.Sin(swingT * Mathf.Pi / 0.85f), 0, 0);
            if (Turn("bell", "tongue") is Node3D g) g.Rotation = new Vector3(0.62f * swing * Mathf.Sin(swingT * Mathf.Pi / 0.85f - 0.7f), 0, 0);
        }

        // ---- the hot springs

        void Vapours(Node3D into)
        {
            steam = new MeshInstance3D { Name = "Steam", Mesh = ProjectMeshes.Vapour(Soon ? 12 : 26, 2.8f, 2.2f, 1.0f, 3), MaterialOverride = ProjectMeshes.Steam, Position = new Vector3(0, 0.45f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 220f, CustomAabb = new Aabb(new Vector3(-6, -1, -6), new Vector3(13, 8, 12)) };
            steam2 = new MeshInstance3D { Name = "Steam2", Mesh = ProjectMeshes.Vapour(Soon ? 3 : 6, 0.7f, 0.5f, 0.6f, 9), MaterialOverride = ProjectMeshes.Steam, Position = new Vector3(0, 1.7f, 3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 160f, CustomAabb = new Aabb(new Vector3(-3, -1, -3), new Vector3(7, 6, 6)) };
            into.AddChild(steam); into.AddChild(steam2);
        }

        void Spring(float away, DayNight time)
        {
            if (!up.ContainsKey("flume")) { spring?.Stop(); return; }
            var wav = SeaSound.Get(ref springWav, ProjectSounds.RenderSpring);
            if (away < 60f && wav != null && spring?.Playing != true) Play(ref spring, "Spring", SeaSound.Looped(wav), new Vector3(0, 0.8f, 2f), 3.5f, 55f, -7f);
            else if (away > 70f && spring?.Playing == true) spring.Stop();
            if (away < 80f && Turn("green", "duck") is Node3D duck)
            {
                float t = (float)((time.Day * 24.0 + time.Hour) * 60.0 % 7200.0);
                duck.Position = new Vector3(0.9f * Mathf.Sin(t * 0.13f) - 0.5f, 0.012f * Mathf.Sin(t * 2.3f), 0.7f * Mathf.Sin(t * 0.21f + 1f));
                duck.Rotation = new Vector3(0.05f * Mathf.Sin(t * 1.9f), t * 0.11f + 0.6f * Mathf.Sin(t * 0.27f), 0.05f * Mathf.Sin(t * 1.6f));
            }
        }

        /// <summary>How high the water stands in the pool (NaN: there is none), and is somebody at a point in it?</summary>
        public bool Soaking(Vector3 world) => up.ContainsKey("pool2") && ProjectMeshes.InPool(ToLocal(world), ProjectMeshes.WaterY + 0.1f);

        // ---- the fireworks

        FireworksShow on;

        void Show(float dt, GameWorld world)
        {
            var t = feature.ShowAt(P);
            var now = t == null ? null : feature.ShowOf(P);
            if (now != on) { on = now; if (on == null) show.End(); else show.Begin(on); }
            var wheels = on == null ? null : new[] { Turn("wheels", "wheel0"), Turn("wheels", "wheel1"), Turn("wheel", "wheel2") };
            show.Step(t ?? 0, dt, wheels, world.Cam?.Camera);
        }

        public bool Has(string piece) => up.ContainsKey(piece);
        public int Standing => up.Count;
        public bool Busy => Shown != Target() || making.Count > 0;
        public IEnumerable<string> Pieces => up.Keys;
        public int Triangles => up.Values.Sum(u => u.Work.B.TriangleCount);
    }
}
