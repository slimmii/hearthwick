// Where is it to come? (F2, or the page "Build together"): the camera looks down over the land as it does for plots, the page on the left
// (SitePanel.cs) has what there is to build together, and the one picked follows the pointer as it will stand once it is paid for.
// A click puts it down there (another click elsewhere moves it), R turns it round, Enter lays the first stone. Where it cannot go it
// is red, and the bar says why.
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Projects.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    public sealed partial class SiteController : Node3D
    {
        /// <summary>How far from the player one can look and build.</summary>
        public const float Reach = 180f;

        readonly ProjectsFeature feature;
        SitePanel panel;
        MeshInstance3D area;
        Node3D ghost;
        readonly Dictionary<string, Task<List<(MeshBuilder B, Transform3D At)>>> making = new();
        readonly Dictionary<string, List<(Mesh Mesh, Transform3D At)>> made = new();
        readonly List<MeshInstance3D> parts = new();
        string shown;
        bool? tinted;

        public bool Active { get; private set; }
        /// <summary>What is picked from the page (null: nothing yet).</summary>
        public ProjectKind Kind { get; private set; }
        /// <summary>Where it would come, and why it cannot (null: it can).</summary>
        public LotSite Site { get; private set; }
        public Plots.Reason? Wrong { get; private set; }
        /// <summary>A town's own project has no place to pick: the line it would run along (null: not worked out yet, or there is none).</summary>
        public TownWall Line { get; private set; }
        public bool Routing => routing != null;
        Task<(TownWall Line, Plots.Reason? Why)> routing;
        /// <summary>It was put down there (else it follows the pointer).</summary>
        public bool Placed { get; private set; }
        /// <summary>The one just founded.</summary>
        public SiteNode Founded { get; private set; }
        bool asked;
        int turns;
        bool turned;

        public SiteController(ProjectsFeature f) { feature = f; }
        static GameWorld W => GameWorld.Current;
        public Vector3 QuickAt => ghost.Position + new Vector3(0, Mathf.Min(Kind?.Height ?? 4f, 9f) + 1f, 0);

        public override void _Ready()
        {
            panel = new SitePanel(this, feature) { Name = "SitePanel", Visible = false };
            UiRoot.Instance?.AddScreen(panel);
            AddChild(area = new MeshInstance3D { Name = "Area", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
            AddChild(ghost = new Node3D { Name = "Ghost", Visible = false });
        }

        public void Enter()
        {
            if (Active || W is not { } w) return;
            Active = true;
            LetGo();
            Kind = null; Founded = null; turned = false;
            w.SetMode(GameMode.Plot);
            var cam = w.Cam;
            var p = w.Player.GlobalPosition;
            cam.OrbitCenter = new Vector3(p.X, w.HF.Height(p.X, p.Z), p.Z);
            cam.OrbitPan = Vector2.Zero;
            cam.OrbitPanLimit = new Vector2(Reach, Reach);
            cam.Pitch = 0.8f; cam.Distance = 46f; cam.MinDistance = 12f; cam.MaxDistance = 120f;
            cam.Snap();
            panel.Open();
        }

        public void Exit()
        {
            if (!Active) return;
            Active = false;
            LetGo();
            panel.Close();
            var w = W;
            routing = null;
            w.Cam.MinDistance = 2.2f; w.Cam.MaxDistance = 16f;
            w.Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
            if (w.Mode == GameMode.Plot) w.SetMode(GameMode.Play);
        }

        void LetGo()
        {
            Placed = false; Site = null; Wrong = null; asked = false;
            if (area != null) { area.Visible = false; ghost.Visible = false; }
            panel?.Refresh();
        }

        /// <summary>Picks what to build (null: none).</summary>
        public void Pick(ProjectKind k)
        {
            Founded = null; Kind = k; Line = null; routing = null;
            LetGo();
            W.Cam.MaxDistance = k?.Town != null ? 260f : 120f;
            if (k?.Town != null)
            {
                Wrong = feature.WhyTown(k);
                if (Wrong == null) routing = feature.Route(k);
                panel.Refresh();
            }
            else if (k != null) Make(k);
        }

        /// <summary>The line is worked out: it lies over the land, and the camera looks down on all of it.</summary>
        void Routed()
        {
            if (routing is not { IsCompleted: true } t) return;
            routing = null;
            if (t.IsFaulted) { GD.PrintErr($"[projects] the line of {Kind?.Id}: {t.Exception?.InnerException}"); Wrong = new Plots.Reason(Loc.N("Nobody can build that here")); }
            else (Line, Wrong) = t.Result;
            if (Line != null)
            {
                area.Mesh = Ghost(Line).ToMesh();
                area.Visible = true;
                var cam = W.Cam;
                var (x0, z0, x1, z1) = Line.Bounds;
                cam.OrbitPan = new Vector2(Mathf.Clamp(Line.Middle.X - cam.OrbitCenter.X, -Reach, Reach), Mathf.Clamp(Line.Middle.Z + (z1 - z0) * 0.07f - cam.OrbitCenter.Z, -Reach, Reach));
                cam.Distance = Mathf.Clamp(Mathf.Max(x1 - x0, z1 - z0) * 1.08f, 60f, 260f);
                cam.Pitch = 0.95f; cam.Yaw = 0f;
            }
            panel.Refresh();
        }

        /// <summary>A wall as it would run: its stretches, towers and gates as plain shapes one sees through.</summary>
        static MeshBuilder Ghost(TownWall w)
        {
            var b = new MeshBuilder(onGround);
            Color stone = new(Palette.Hex("#ffe6b0"), 0.85f), side = new(Palette.Hex("#f0b860"), 0.75f), roof = new(Palette.Hex("#e8603c"), 0.95f);
            static Vector3 V(P2 p, float y) => new(p.X, y, p.Z);
            void Box(P2 a, P2 c, P2 o, float half, float y0, float y1, float low)
            {
                b.Quad(V(a - o * half, y0), V(c - o * half, y1), V(c + o * half, y1), V(a + o * half, y0), stone, Vector3.Up);
                foreach (int s in new[] { -1, 1 }) b.Quad(V(a + o * (half * s), y0), V(c + o * (half * s), y1), V(c + o * (half * s), y1 - low), V(a + o * (half * s), y0 - low), side, new Vector3(o.X * s, 0, o.Z * s));
            }
            foreach (var r in w.Runs) Box(r.A, r.C, r.Out, TownWall.Half, r.YA + 1f, r.YC + 1f, TownWall.High + 1f);
            foreach (var p in w.Posts)
            {
                var at = p.Gate ? new[] { p.World(-TownWall.DrumX, TownWall.DrumZ), p.World(TownWall.DrumX, TownWall.DrumZ) } : new[] { p.At };
                float r = p.Gate ? TownWall.DrumR : TownWall.HatR, top = p.Walk + (p.Kind == WallPostKind.Open ? 1.2f : 4.6f);
                foreach (var q in at)
                {
                    b.Cylinder(V(q, p.Walk - TownWall.High), V(q, top), r, r, side, 16, false, true);
                    if (p.Kind != WallPostKind.Open) b.Cylinder(V(q, top), V(q, top + 5f), r + 0.7f, 0.05f, roof, 16, false, false);
                }
                if (p.Gate) Box(p.World(-4f, 0f), p.World(4f, 0f), p.Out, 2.6f, p.Walk + 3f, p.Walk + 3f, 3.2f);
            }
            return b;
        }

        public void Turn()
        {
            if (Kind == null || Kind.Town != null) return;
            turns = (turns + 1) & 3; turned = true;
            if (Site != null) At(Site.Center);
        }

        /// <summary>Lets it stand there, for the player to look at and found.</summary>
        void At(P2 at)
        {
            var s = Commons.SiteOf(Kind, at, turns);
            if (!turned)
            {
                var cp = W.Cam.Camera.GlobalPosition;
                var (x0, z0, x1, z1) = Plots.Bounds(s);
                turns = Plots.FacingRoad(x0, z0, x1, z1, new P2(cp.X, cp.Z));
                s = Commons.SiteOf(Kind, at, turns);
            }
            if (Site != null && Site.Center.X == s.Center.X && Site.Center.Z == s.Center.Z && Site.Turns == s.Turns && !panelStale) return;
            panelStale = false;
            Site = s;
            Wrong = feature.Why(Kind, s, out float pad);
            float y = Wrong == null ? pad : W.HF.Height(s.Center.X, s.Center.Z);
            ghost.Transform = new Transform3D(new Basis(Vector3.Up, s.Turns * Mathf.Pi * 0.5f), new Vector3(s.Center.X, y, s.Center.Z));
            ghost.Visible = true;
            Tint(Wrong == null);
            Ground(s, Wrong == null);
            panel.Refresh();
        }
        bool panelStale;

        /// <summary>Lays the first stone where it was put down.</summary>
        public void Found()
        {
            if (Kind?.Town != null && !asked && routing == null && Line != null)
            {
                if (feature.Found(Kind) is { } not) { panel.Say(not.Shown); panel.Refresh(); return; }
                asked = true;
                panel.Refresh();
                return;
            }
            if (Kind == null || Site == null || asked) return;
            Placed = true;
            if (feature.Found(Kind, Site) is { } why) { panel.Say(why.Shown); panel.Refresh(); return; }
            asked = true;
        }

        /// <summary>Goes to the one just founded, or to the one there is of a kind, if it is in sight.</summary>
        public void Look(SiteNode n)
        {
            var c = W.Cam.OrbitCenter;
            var at = n.Sight.At;
            W.Cam.OrbitPan = new Vector2(at.X - c.X, at.Z - c.Z);
        }

        public static float Metres(SiteNode n) => new Vector2(n.Sight.At.X - W.Cam.OrbitCenter.X, n.Sight.At.Z - W.Cam.OrbitCenter.Z).Length();

        // ---------------------------------------------------------------- how it will look

        void Make(ProjectKind k)
        {
            if (made.ContainsKey(k.Id) || making.ContainsKey(k.Id)) return;
            var ids = k.Pieces.Where(p => p.Stands(1f)).Select(p => p.Id).ToList();
            making[k.Id] = Task.Run(() =>
            {
                var all = new List<(MeshBuilder B, Transform3D At)>[ids.Count];
                Parallel.For(0, ids.Count, i =>
                {
                    var w = ProjectMeshes.Build(k.Id, ids[i], false);
                    all[i] = new() { (w.B, Transform3D.Identity) };
                    foreach (var (_, at, yaw, shape) in w.Moving) all[i].Add((shape, new Transform3D(new Basis(Vector3.Up, yaw), at)));
                    foreach (var (b, _) in all[i]) if (b.VertexCount > 0) b.Prepare();
                });
                var list = all.SelectMany(l => l).ToList();
                list.Add((ProjectMeshes.Board(k.Id, false).B.Prepare(), new Transform3D(Basis.Identity, new Vector3(k.Board.X, 0, k.Board.Z))));
                return list;
            });
        }

        static readonly StandardMaterial3D Fine = Veil(new Color(0.75f, 1f, 0.7f, 0.1f)), Not = Veil(new Color(1f, 0.16f, 0.1f, 0.55f));
        static StandardMaterial3D Veil(Color c) => new() { AlbedoColor = c, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };

        void Tint(bool ok)
        {
            if (tinted == ok) return;
            tinted = ok;
            foreach (var p in parts) p.MaterialOverlay = ok ? Fine : Not;
        }

        void Show()
        {
            if (Kind == null) return;
            if (making.TryGetValue(Kind.Id, out var t) && t.IsCompleted)
            {
                making.Remove(Kind.Id);
                if (t.IsFaulted) { GD.PrintErr($"[projects] {Kind.Id}: {t.Exception?.InnerException}"); made[Kind.Id] = new(); }
                else made[Kind.Id] = t.Result.Where(p => p.B.VertexCount > 0).Select(p => ((Mesh)p.B.ToMesh(), p.At)).ToList();
            }
            if (shown == Kind.Id || !made.TryGetValue(Kind.Id, out var meshes)) return;
            shown = Kind.Id;
            foreach (var p in parts) p.QueueFree();
            parts.Clear();
            foreach (var (m, at) in meshes)
            {
                var mi = new MeshInstance3D { Mesh = m, Transform = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
                ghost.AddChild(mi);
                parts.Add(mi);
            }
            tinted = null;
            Tint(Wrong == null);
        }

        static readonly StandardMaterial3D onGround = new()
        {
            AlbedoColor = new Color(1, 1, 1, 0.5f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };

        /// <summary>The ground it takes, tile by tile, and an arrow out of its front.</summary>
        void Ground(LotSite s, bool ok)
        {
            const float T = WorldLayout.Tile, gap = 0.05f, lift = 0.12f;
            var b = new MeshBuilder(onGround);
            var col = Palette.Hex(ok ? "#d4fbb0" : "#e8483a");
            var hf = W.HF;
            var (x0, z0, x1, z1) = Plots.Bounds(s);
            Vector3 V(float x, float z, float up = lift) => new(x, hf.Height(x, z) + up, z);
            for (float z = z0; z < z1 - 0.1f; z += T)
                for (float x = x0; x < x1 - 0.1f; x += T)
                    b.Quad(V(x + gap, z + gap), V(x + T - gap, z + gap), V(x + T - gap, z + T - gap), V(x + gap, z + T - gap), col, Vector3.Up);
            var f = WorldLayout.FrontDir(s.Turns);
            var gold = Palette.Hex("#ffd84a");
            float half = s.Depth * T * 0.5f;
            Vector3 G(float along, float side) => V(s.Center.X + f.X * (half + along) - f.Z * side, s.Center.Z + f.Z * (half + along) + f.X * side, lift + 0.03f);
            b.Quad(G(0.4f, -0.32f), G(0.4f, 0.32f), G(1.6f, 0.32f), G(1.6f, -0.32f), gold, Vector3.Up);
            b.Triangle(G(1.5f, -0.85f), G(1.5f, 0.85f), G(2.7f, 0), gold, Vector3.Up);
            area.Mesh = b.ToMesh();
            area.Visible = true;
        }

        // ---------------------------------------------------------------- the pointer and the keys

        Vector3? PointerGround()
        {
            var hf = W.HF;
            var (o, d) = W.Cam.Ray(GameInput.Pointer);
            if (d.Y > -0.01f) return null;
            float prev = 0f;
            for (float t = 1f; t < 900f; t += 1.5f)
            {
                var p = o + d * t;
                if (p.Y > hf.Height(p.X, p.Z)) { prev = t; continue; }
                float a = prev, b = t;
                for (int i = 0; i < 14; i++) { float m = (a + b) * 0.5f; var q = o + d * m; if (q.Y > hf.Height(q.X, q.Z)) a = m; else b = m; }
                return o + d * b;
            }
            return null;
        }

        public override void _Process(double delta)
        {
            if (!Active) return;
            var w = W;
            if (w.Mode != GameMode.Plot) { Exit(); return; }
            if (GetTree().Paused) return;
            var cam = w.Cam;
            var oc = cam.OrbitCenter;
            cam.OrbitCenter = new Vector3(oc.X, Mathf.Lerp(oc.Y, w.HF.Height(oc.X + cam.OrbitPan.X, oc.Z + cam.OrbitPan.Y), 1f - Mathf.Exp(-(float)delta * 4f)), oc.Z);
            Show();
            Routed();
            if (asked && !feature.Busy)
            {
                asked = false;
                if (feature.LastWhy is string why) { panel.Say(Loc.T(why)); if (Kind?.Town != null) Pick(Kind); else { panelStale = true; At(Site.Center); } panel.Refresh(); }
                else { var n = feature.NodeOf(feature.LastId); Pick(null); Founded = n; area.Visible = n is WallNode; panel.Refresh(); SaveSystem.Save(w, later: true); }
                return;
            }
            if (Kind == null || Kind.Town != null || Placed || asked || panel.PointerOverUi() || PointerGround() is not Vector3 g) return;
            At(new P2(g.X, g.Z));
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Active || W.Mode != GameMode.Plot) return;
            void Used() { if (IsInsideTree()) GetViewport().SetInputAsHandled(); }
            if (e.IsEcho()) return;
            if (e.IsActionPressed(Names.Of(GameInput.Cancel)))
            {
                if (Placed && !asked) LetGo();
                else if (Kind != null || Founded != null) Pick(null);
                else Exit();
                Used();
            }
            else if (e.IsActionPressed(Names.Of(ProjectsFeature.Action))) { Exit(); Used(); }
            else if (e.IsActionPressed(Names.Of(GameInput.Rotate))) { Turn(); Used(); }
            else if (e.IsActionPressed(Names.Of(GameInput.Accept))) { if (Founded != null) Exit(); else Found(); Used(); }
            else if (e.IsActionPressed(Names.Of(GameInput.ToggleHud))) { panel.ToggleKeys(); Used(); }
            else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && Kind is { Town: null } && !asked && !panel.PointerOverUi() && PointerGround() is Vector3 g)
            {
                Placed = true;
                At(new P2(g.X, g.Z));
                panel.Refresh();
                Used();
            }
        }
    }
}
