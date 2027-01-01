// Something the towns build together, where it stands in the world: what every kind of it has. Its board (a town's wall has one by every
// gate) with the gauge on it, how much of it is shown (that runs after what was paid, so money pouring in is seen as pieces going up),
// the hammering. How it goes up is ProjectNode.cs's (a building on a ground of its own) and WallNode.cs's (a wall round a town).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Projects.Model;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    /// <summary>A board before a project: E gives something for it.</summary>
    public sealed class ProjectBoard : IInteractable
    {
        public readonly ProjectsFeature Feature;
        public readonly SiteNode Node;
        /// <summary>Where it stands in its project's frame, its face to -z.</summary>
        public readonly Transform3D At;
        public ProjectBoard(ProjectsFeature f, SiteNode n, Transform3D at) { Feature = f; Node = n; At = at; }
        Project P => Node.P;
        Vector3 World(float y, float z) => Node.ToGlobal(At * new Vector3(0, y, z));
        public string Name => Loc.T(P.Kind.Name);
        public Vector3 InteractPoint => World(0.6f, -0.3f);
        public Vector3 MarkerPoint => World(2.75f, 0);
        public float InteractRadius => 2.6f;
        public string InteractPrompt => P.Finished ? Loc.F("{0}: see who paid for it", Name) : Loc.F("{0}: give something for it", Name);
        public string InteractTitle => P.Finished ? Name : Loc.F("{0}, {1} of {2} coins", Name, ProjectsFeature.Count(P.Paid), ProjectsFeature.Count(P.Cost));
        public string InteractVerb => P.Finished ? Loc.T("See who paid for it") : Loc.T("Give something");
        public void Interact(PlayerCharacter p) => Feature.Open(Node);

        /// <summary>Where one stands to read it (world), and the yaw that faces it.</summary>
        public Vector3 Stand { get { var p = World(0f, -1.35f); return new Vector3(p.X, GameWorld.Current.HF.Height(p.X, p.Z), p.Z); } }
        public float Facing { get { var d = World(0, 0) - World(0, -1f); return Mathf.Atan2(-d.X, -d.Z); } }
    }

    public abstract partial class SiteNode : Node3D
    {
        /// <summary>Simpler and sooner from afar (the lowest graphics level).</summary>
        protected static readonly bool Soon = GraphicsFeature.Started.SimpleAfar;
        protected const float LampsTo = 90f;

        public Project P { get; protected set; }
        public IReadOnlyList<ProjectBoard> Boards => boards;
        readonly List<ProjectBoard> boards = new();
        /// <summary>How much of it is shown: it runs after the share that is paid.</summary>
        public float Shown { get; protected set; }
        protected readonly ProjectsFeature feature;
        protected readonly bool snow;
        readonly List<MeshInstance3D> gauges = new();

        protected SiteNode(ProjectsFeature f, Project p)
        {
            feature = f; P = p;
            Name = p.Id;
            snow = WorldLayout.Snowy(p.Site.Center);
        }

        // ---- the boards

        /// <summary>What a board looks like, made off the main thread the first time one is put up.</summary>
        static readonly Dictionary<(string, bool), Task<Work>> looks = new();
        static readonly Dictionary<(string, bool), Mesh> lookMeshes = new();
        static Mesh gaugeMesh;
        Task<Work> look;
        bool boardsUp;

        /// <summary>A board, in the project's own frame (in the constructor; PutBoards puts them up).</summary>
        protected void AddBoard(Transform3D at) => boards.Add(new ProjectBoard(feature, this, at));

        /// <summary>Puts the boards up, as soon as what they look like is made (asked every frame till then). wait: now.</summary>
        protected void PutBoards(bool wait = false)
        {
            if (boardsUp) return;
            var key = (P.Kind.Id, snow);
            if (look == null && !looks.TryGetValue(key, out look)) looks[key] = look = MakeBoard(P.Kind.Id, snow);
            if (!wait && !look.IsCompleted) return;
            boardsUp = true;
            var work = look.Result;
            if (!lookMeshes.TryGetValue(key, out var mesh)) lookMeshes[key] = mesh = work.B.ToMesh();
            foreach (var b in boards)
            {
                var board = new MeshInstance3D { Name = "Board", Mesh = mesh, Transform = b.At, VisibilityRangeEnd = 220f };
                AddChild(board);
                var gauge = new MeshInstance3D { Name = "Gauge", Mesh = gaugeMesh ??= ProjectMeshes.Gauge().ToMesh(), Position = ProjectMeshes.GaugeAt, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 60f };
                board.AddChild(gauge);
                gauges.Add(gauge);
                Solid(board, work, Terrain.LayerProp);
            }
            Gauge();
        }

        static Task<Work> MakeBoard(string kind, bool snow) => Task.Run(() => { var w = ProjectMeshes.Board(kind, snow); w.B.PrepareAll(); return w; });

        protected void Gauge() { foreach (var g in gauges) g.Scale = new Vector3(Mathf.Max(0.004f, ProjectMeshes.GaugeLong * Shown), 1f, 1f); }

        /// <summary>The board nearest to the player.</summary>
        public ProjectBoard Board
        {
            get
            {
                if (boards.Count == 1) return boards[0];
                var here = GameWorld.Current.Player.GlobalPosition;
                return boards.MinBy(b => b.InteractPoint.DistanceSquaredTo(here));
            }
        }
        /// <summary>Where one stands to read it (world).</summary>
        public Vector3 BoardStand => Board.Stand;

        // ---- going up

        /// <summary>It was given to, or finished.</summary>
        public void Update(Project p) { P = p; }

        /// <summary>Stands as it should at once.</summary>
        public void Now() { foreach (var _ in Rising()) { } }

        /// <summary>The same in parts, a piece at a time (a world that is loaded, behind the loading screen): the pieces are built off the
        /// main thread meanwhile.</summary>
        public abstract IEnumerable<float> Rising();
        public abstract void Step(float dt);
        public abstract bool Busy { get; }
        public abstract IEnumerable<string> Pieces { get; }
        public abstract int Triangles { get; }
        public virtual bool Has(string piece) => false;
        public virtual bool Soaking(Vector3 world) => false;
        /// <summary>Where one looks to see it go up (world): its middle, how high and how wide that is, and the yaw its front looks.</summary>
        public abstract (Vector3 At, float High, float Wide, float Yaw) Sight { get; }

        /// <summary>The share that should be shown.</summary>
        protected virtual float Target() => P.Share;

        /// <summary>Lets what is shown run after what was paid (whether it did).</summary>
        protected bool Follow(float dt, float least = 0.03f, float seconds = 6f)
        {
            float to = Target();
            if (Shown == to) return false;
            Shown = Mathf.MoveToward(Shown, to, dt * Mathf.Max(least, Mathf.Abs(to - Shown) / seconds));
            Gauge();
            return true;
        }

        // ---- what they have in common

        protected static void Solid(Node3D to, Work w, uint layer)
        {
            if (w.Boxes.Count == 0 && w.Solid.TriangleCount == 0) return;
            var body = new StaticBody3D { Name = "Body", CollisionLayer = layer, CollisionMask = 0 };
            foreach (var (at, size) in w.Boxes) body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = at });
            if (w.Solid.TriangleCount > 0) body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = w.Solid.Faces(), BackfaceCollision = true } });
            to.AddChild(body);
        }

        protected static OmniLight3D Lamp(Vector3 at) => new() { Position = at, LightColor = Palette.Hex("#ffd59a"), LightEnergy = 1.7f, OmniRange = 7f, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = LampsTo, DistanceFadeLength = 25f };

        protected static Vector3? Eye => GameWorld.Current?.Cam?.Camera is Camera3D cam ? cam.GlobalPosition : null;

        /// <summary>Dust where something new is set down, and hammering.</summary>
        protected void Dusty(Vector3 c, Vector3 size)
        {
            var puff = Dwarves.HallsFeature.Dust(c, size * 0.5f + Vector3.One * 0.3f, Mathf.Clamp((int)(size.X * size.Y + size.X * size.Z), 8, 40), true);
            AddChild(puff);
            puff.Emitting = true;
            GetTree().CreateTimer(4.0).Timeout += () => { if (IsInstanceValid(puff)) puff.QueueFree(); };
        }

        AudioStreamPlayer3D hammer;
        static Task<AudioStreamWav> hammerWav;
        float hammerIn;
        protected void Hammer(Vector3 at)
        {
            if (hammerIn > 0f) return;
            hammerIn = 1.9f;
            Play(ref hammer, "Hammer", SeaLife.SeaSound.Get(ref hammerWav, ProjectSounds.RenderHammer), at, 9f, 130f, -4f);
        }
        protected void StepHammer(float dt) => hammerIn -= dt;

        protected void Play(ref AudioStreamPlayer3D p, string name, AudioStreamWav wav, Vector3 at, float unit, float far, float db)
        {
            if (wav == null || DisplayServer.GetName() == "headless") return;
            if (p == null) AddChild(p = new AudioStreamPlayer3D { Name = name, UnitSize = unit, MaxDistance = far, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance });
            p.Position = at; p.Stream = wav; p.VolumeDb = db;
            p.Play();
        }
    }
}
