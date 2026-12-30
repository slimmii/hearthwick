// One building lot in the world: its model, the meshes and collision built from it, animated doors, lights at night,
// the sign you interact with to build, corner stakes, and the build-mode grid. Its origin is the lot's local (0, 0, 0)
// corner (front-left), rotated so local -z faces the road.
// What it draws comes twice: as it was built (near, a node with everything under it), and from afar as one simpler mesh of
// the walls, the roofs, the shut doors, the sign and the stakes (far). It has no _Process: LotsFeature.Tick steps every lot,
// and one that nobody is near does next to nothing.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed partial class LotNode : Node3D, IInteractable
    {
        public LotSite Site { get; private set; }
        LotModel model;
        public LotModel Model
        {
            get => model;
            // (what lies on the seabed is built in the sea's materials: Model/SeaStyle.cs)
            set
            {
                model = value;
                if (model != null) (model.Rock, model.Out) = (Rock, quenched);
                if (model == null || !Sea) return;
                model.Sea = true;
                model.WaterOver = (GameWorld.Current?.HF?.LakeLevel ?? 100f) - GroundY;
                SeaStyle.Blank(model);
            }
        }
        /// <summary>What of its furniture is out (Household/HouseholdFeature.cs says so).</summary>
        IReadOnlySet<long> quenched = LotModel.NoneOut;
        int quenching;
        public IReadOnlySet<long> Quenched => quenched;
        /// <summary>Is it dark enough here for its lamps to shine?</summary>
        public bool LampsOn { get; private set; }

        /// <summary>These of its fires and lamps are out now, all others burn. The floors it changes on are furnished anew off the main
        /// thread, so nobody waits for it.</summary>
        public void SetOut(IReadOnlySet<long> now)
        {
            var was = quenched;
            quenched = now;
            if (model == null) return;
            model.Out = now;
            if (Asleep) return;
            var floors = model.Props.Where(p => was.Contains(p.Uid) != now.Contains(p.Uid)).Select(p => p.Level).Distinct().ToList();
            if (floors.Count == 0) return;
            LightLamps(BuildingMesher.LightsOf(model));
            // (nobody sees it; or its floors are put away, and made as they are now when somebody comes)
            if (DoorOpeners.Unseen || Away && making == null) return;
            if (making != null) { changedSince = true; return; }
            // (the latest one asked furnishes all that is still to be done)
            floorsDue.UnionWith(floors);
            floors = floorsDue.ToList();
            var (m, snow, rev, turn) = (model.Clone(), Snowy, Revision, ++quenching);
            System.Threading.Tasks.Task.Run(() =>
            {
                var made = floors.ConvertAll(l => (l, BuildingMesher.Refurnish(m, l, snow)));
                Callable.From(() =>
                {
                    if (turn != quenching) return;
                    floorsDue.Clear();
                    // (built anew meanwhile, or put away: that has it right already)
                    if (!IsInstanceValid(this) || Revision != rev || Away || making != null) return;
                    var had = Held();
                    foreach (var (l, b) in made) PutFurniture(l, b);
                    LetGo(had);
                }).CallDeferred();
            });
        }
        readonly HashSet<int> floorsDue = new();

        void PutFurniture(int level, MeshBuilder b)
        {
            var mesh = b == null ? null : b.ToMesh();
            // (while another look is shown it goes with the lot's own meshes, and shows if the look leaves that floor's furniture alone)
            if (ownLook == null) { levelMeshes[level].Props.Mesh = mesh; return; }
            if (levelMeshes[level].Props.Mesh == ownLook[level].Props) levelMeshes[level].Props.Mesh = mesh;
            ownLook[level].Props = mesh;
        }

        void LightLamps(IEnumerable<LightSpec> specs)
        {
            foreach (var li in lights) li.Light.QueueFree();
            lights.Clear();
            foreach (var ls in specs.Take(8))
            {
                var ol = new OmniLight3D { Position = ls.Position, LightColor = ls.Color, LightEnergy = ls.Energy, OmniRange = ls.Range, ShadowEnabled = false, Visible = false };
                levelNodes[ls.Level].AddChild(ol);
                lights.Add((ol, ls.Level, ls.Fire ? ls.Energy : 0f));
            }
            relight = true;
        }

        /// <summary>From this near one sees a fire's light flicker.</summary>
        const float FlickerSeen = 45f;

        /// <summary>The light of the fires is never quite still.</summary>
        void Flicker()
        {
            float t = (float)FilmFeature.Seconds;
            for (int i = 0; i < lights.Count; i++)
            {
                var (light, _, fire) = lights[i];
                if (fire <= 0f || !light.Visible) continue;
                float u = t + i * 3.7f;
                light.LightEnergy = fire * (1f + 0.12f * Mathf.Sin(u * 11.1f) + 0.08f * Mathf.Sin(u * 19.7f + 1.3f) + 0.08f * Mathf.Sin(u * 5.3f + 0.4f));
            }
        }

        /// <summary>On the seabed: its house is full of water, and only a mermaid builds here.</summary>
        public bool Sea { get; private set; }
        /// <summary>Carved out of the rock of the dwarves' halls (LotNode.Rock.cs).</summary>
        public bool Rock { get; private set; }
        /// <summary>This deep the lamps burn by day too.</summary>
        const float DarkBelow = 16f;
        public float GroundY { get; private set; }

        readonly List<Node3D> levelNodes = new();
        readonly List<(MeshInstance3D Walls, MeshInstance3D Cut, MeshInstance3D Floor, MeshInstance3D Props, MeshInstance3D Roof)> levelMeshes = new();
        readonly List<StaticBody3D> bodies = new();
        readonly List<(Node3D Hinge, DoorLeaf Leaf, float Angle)> doors = new();
        readonly List<(OmniLight3D Light, int Level, float Fire)> lights = new();
        readonly List<GateSpot> gates = new();
        StaticBody3D fenceBody;
        MeshInstance3D grid;
        /// <summary>Goes up with every rebuild, so others can tell that what stands on the lot changed.</summary>
        public int Revision { get; private set; }

        // view
        public int ViewLevel = LotModel.MaxLevels - 1;
        public bool ShowRoof = true;
        public bool Cutaway;
        public bool Editing;
        bool interior;
        /// <summary>Does the lot lie in the snow of the north? (Roofs under snow; snow blocks and igloos are built here only.)</summary>
        public bool Snowy => !Rock && WorldLayout.Snowy(Site.Center);

        /// <summary>How far a lot's furniture and floors are drawn (metres).</summary>
        static readonly float InsideReach = GraphicsFeature.Started.SimpleAfar ? 130f : 260f;
        /// <summary>From how far the lot is drawn as its far stand-in (metres; the graphics level brings it in), and the
        /// grid its walls and roofs are clustered on for it (Art/MeshClusters.cs), and that of what is small: doors, the sign.</summary>
        static readonly float FarFrom = GraphicsFeature.Started.SimpleAfar ? 120f : 180f;
        static readonly float FarCell = GraphicsFeature.Started.SimpleAfar ? 0.55f : 0.45f;
        const float SmallCell = 0.08f;
        /// <summary>--no-far-lots: lots have no far stand-in (to compare). Nor do they without a screen.</summary>
        static readonly bool NoFar = Core.Args.Has("no-far-lots") || DoorOpeners.Unseen;
        /// <summary>The far stand-in: every floor's walls, roofs and doors (shut), the sign and the stakes in one simpler mesh, shown
        /// beyond FarFrom. It is the visibility parent of the node with all the rest (near), so the whole lot changes at once
        /// and nothing small on it is drawn from afar. Made off the main thread after every Rebuild; until then the near
        /// meshes show at any distance.</summary>
        MeshInstance3D far;
        Node3D near;
        int farGen;
        bool farReady, farStale, linked;
        /// <summary>What the far stand-in is to be made of: the house as it was last built (null once it is being made), the sign
        /// with the stakes, and the plank on the sign of an empty lot.</summary>
        BuildingMeshes built;
        List<MeshClusters.Surface> signFar, riderFar;

        public void Setup(LotSite site, float groundY)
        {
            Site = site;
            GroundY = groundY;
            Rock = site.Halls;
            Sea = !Rock && Plots.AtSea(site);
            Name = "Lot_" + site.Id;
            Model = new LotModel(site.Width, site.Depth);
            var (ex, ez) = WorldLayout.LotExtent(site);
            float yaw = site.Turns * Mathf.Pi * 0.5f;
            var basis = new Basis(Vector3.Up, yaw);
            var origin = new Vector3(site.Center.X, groundY, site.Center.Z) + basis * new Vector3(-site.Width * Tile * 0.5f, 0, -site.Depth * Tile * 0.5f);
            Transform = new Transform3D(basis, origin);
            toWorld = Transform;   // (what lots hang under stands at the world's origin)
            toLocal = toWorld.AffineInverse();
            reach = 0.5f * Tile * Mathf.Sqrt(site.Width * site.Width + site.Depth * site.Depth);
            if (!Rock) MakeNodes();
        }

        /// <summary>All it draws with and is bumped into by, empty yet.</summary>
        void MakeNodes()
        {
            far = new MeshInstance3D { Name = "Far", Visible = false, VisibilityRangeBegin = FarFrom, VisibilityRangeBeginMargin = FarFrom * 0.08f };
            AddChild(far);
            // (after the far one: a lot taken away lets go of its children from the last to the first, and Godot complains when
            // the far one goes while others hang on it)
            near = new Node3D { Name = "Near" };
            AddChild(near);
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var n = new Node3D { Name = "Level" + l };
                near.AddChild(n);
                levelNodes.Add(n);
                var w = new MeshInstance3D { Name = "Walls" };
                var c = new MeshInstance3D { Name = "WallsCut", Visible = false };
                var f = new MeshInstance3D { Name = "Floor" };
                var p = new MeshInstance3D { Name = "Props" };
                var r = new MeshInstance3D { Name = "Roof" };
                // what is in and round the house (furniture, a floor seen through the door) is not made out from afar:
                // the graphics level brings this in further (World/Graphics.cs)
                foreach (var mi in new[] { f, p }) { mi.VisibilityRangeEnd = InsideReach; mi.VisibilityRangeEndMargin = InsideReach * 0.1f; }
                if (!GraphicsFeature.Started.SmallShadows) p.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                foreach (var mi in new[] { w, c, f, p, r }) n.AddChild(mi);
                levelMeshes.Add((w, c, f, p, r));
            }
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var b = new StaticBody3D { Name = "Body" + l, CollisionLayer = Terrain.LayerBuilding, CollisionMask = 0 };
                AddChild(b);
                bodies.Add(b);
            }
            if (Rock) MakeCurtain();
            fenceBody = new StaticBody3D { Name = "Fences", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            AddChild(fenceBody);
            if (Rock) { BuildTablet(); BuildGrid(); return; }
            BuildSign();
            BuildStakes();
        }

        Transform3D toWorld, toLocal;   // (a lot never moves)
        /// <summary>From its middle to its corners.</summary>
        float reach;
        public Vector3 LocalToWorld(Vector3 local) => toWorld * local;
        public Vector3 WorldToLocal(Vector3 world) => toLocal * world;
        public Vector3 CenterWorld => LocalToWorld(new Vector3(Site.Width * Tile * 0.5f, 0, Site.Depth * Tile * 0.5f));

        /// <summary>Is a point (at any height) on the lot or within so many metres of it? (Or a little farther: the lot is taken for a circle.)</summary>
        bool Within(Vector3 p, float metres)
        {
            float x = p.X - Site.Center.X, z = p.Z - Site.Center.Z, r = reach + metres;
            return x * x + z * z < r * r;
        }

        /// <summary>Tile under a world point (may be out of bounds).</summary>
        public (int X, int Z) TileAt(Vector3 world)
        {
            var l = WorldToLocal(world);
            return ((int)Mathf.Floor(l.X / Tile), (int)Mathf.Floor(l.Z / Tile));
        }

        // ---- rebuilding

        /// <summary>Makes the meshes of the lots' models off the main thread, for Rebuild to take, in their order (null: a lot asleep, or it
        /// went wrong and Rebuild makes them itself). The materials must be there, and the models stay as they are till then. One worker
        /// to a core: with one to every thread the processor has each takes several times as long, and all of it twice.</summary>
        public static System.Threading.Tasks.Task<BuildingMeshes>[] Begin(IReadOnlyList<LotNode> lots)
        {
            var made = new System.Threading.Tasks.TaskCompletionSource<BuildingMeshes>[lots.Count];
            var of = new (LotModel Model, bool Snowy, bool Away)[lots.Count];
            for (int i = 0; i < made.Length; i++)
            {
                made[i] = new();
                if (lots[i].Asleep) made[i].SetResult(null); else of[i] = (lots[i].Model, lots[i].Snowy, lots[i].Away);
            }
            int next = -1;
            void Work()
            {
                for (int i; (i = System.Threading.Interlocked.Increment(ref next)) < made.Length;)
                {
                    if (of[i].Model == null) continue;
                    BuildingMeshes m = null;
                    try { m = BuildingMesher.Begin(of[i].Model, of[i].Snowy).Prepare(leavesOnly: of[i].Away); }
                    catch (Exception e) { GD.PrintErr($"[lot] not made off the main thread: {e.Message}"); }
                    made[i].SetResult(m);
                }
            }
            int workers = Math.Clamp(System.Environment.ProcessorCount / 2, 1, 8);
            for (int w = 0; w < workers; w++) System.Threading.Tasks.Task.Run(Work);
            return Array.ConvertAll(made, m => m.Task);
        }

        /// <summary>Draws the lot as its model is now. made: its meshes, if Begin made them already.</summary>
        public void Rebuild(BuildingMeshes made = null)
        {
            if (Asleep) { Revision++; return; }
            EndMaking(); changedSince = spoilt = false;   // (whatever was under way: this is newer)
            ready = made ?? ready;
            var had = Held();
            ownLook = endedLook = null;   // (a look tried on ends: the lot's own meshes are built anew)
            DropLook();
            hidden = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            BuildingMeshes meshes;
            // (in the snowy north the roofs lie under snow)
            try { meshes = ready ?? BuildingMesher.Begin(Model, Snowy); meshes.Finish(leavesOnly: Away); }
            catch (Exception e) { GD.PrintErr($"[lot] {Site.Id}: mesher failed: {e}"); return; }
            ready = null;
            Put(meshes);
            LetGo(had);
            // (while building, every change rebuilds and the stand-in is not shown: it is made once building ends)
            built = NoFar || Rock ? null : meshes;
            if (built == null) meshes.Release();
            if (Editing) farStale = true; else MakeFar();
            // collision
            var solid = meshes.Boxes.ToLookup(s => Math.Clamp(s.Level, 0, bodies.Count - 1));
            for (int l = 0; l < bodies.Count; l++) bodies[l] = Solid(bodies[l], solid[l]);
            // ladders to climb (World/Ladders.cs)
            Ladders.RemoveOf(this);
            float turn = GlobalRotation.Y;
            foreach (var ld in meshes.Ladders)
                Ladders.Add(new Ladder
                {
                    Owner = this, Name = $"{Site.Id}:{ld.PropUid}", Foot = LocalToWorld(ld.Foot), Top = LocalToWorld(ld.Top), Exit = LocalToWorld(ld.Exit),
                    Yaw = ld.Yaw + turn, TopReach = Tile * 0.5f + 0.05f, Usable = () => !Editing,
                });
            // seats to sit on (World/Seats.cs)
            Seats.RemoveOf(this);
            if (!Sea) Seats.AddLot(this, Model, GlobalTransform, () => !Editing);   // (nobody sits down under water)
            // fires to cook at (World/Hearths.cs)
            Hearths.RemoveOf(this);
            if (!Sea)
                foreach (var hp in Model.Props)
                    if (Hearths.IsHearth(hp.Id)) Hearths.AddProp(this, hp.Id, GlobalTransform * BuildingMesher.PropTransform(Model, hp), () => !Editing && !Model.Out.Contains(hp.Uid));
            // props could be on their own layer; one body is enough (the camera ignores nothing small anyway)
            // doors
            foreach (var d in doors) d.Hinge.QueueFree();
            doors.Clear();
            ajar = false;
            foreach (var d in meshes.Doors)
            {
                var hinge = new Node3D { Transform = d.Hinge, Name = "Door" };
                hinge.AddChild(new MeshInstance3D { Mesh = d.Mesh });
                levelNodes[d.Level].AddChild(hinge);
                doors.Add((hinge, d, 0f));
            }
            // fences and gates
            fenceBody = Solid(fenceBody, meshes.FenceBoxes.Concat(meshes.RoofBoxes));
            var swung = gates.ToDictionary(g => g.Edge, g => g.Sign);
            ClearGates();
            foreach (var g in meshes.Gates)
            {
                bool open = Model.Fences.TryGetValue(g.Edge, out var f) && f.Open;
                var hinge = new Node3D { Name = "Gate" };
                hinge.AddChild(new MeshInstance3D { Mesh = g.Mesh });
                levelNodes[0].AddChild(hinge);
                var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = g.Box.Size }, Transform = new Transform3D(g.Box.Basis, g.Box.Center), Disabled = open };
                fenceBody.AddChild(shape);
                var spot = new GateSpot(this, g, hinge, shape) { Sign = swung.TryGetValue(g.Edge, out float sg) ? sg : 1f };
                spot.Angle = open ? BuildingMesher.GateSwing : 0f;
                spot.Apply();
                gates.Add(spot);
                GameWorld.Current?.Interactables.Add(spot);
            }
            Revision++;
            // lights
            LightLamps(meshes.Lights);
            UpdateSign();
            RefreshGrid();
            ApplyView();
            if (sw.ElapsedMilliseconds > 30) GD.Print($"[lot] {Site.Id} rebuilt in {sw.ElapsedMilliseconds} ms ({meshes.Boxes.Count} shapes)");
        }

        /// <summary>A body anew with these boxes, in the place of what it was. A house has hundreds of them: they are shapes of the body, not
        /// nodes, and put on before it comes into the world, where the physics would go over the whole body again for each.</summary>
        StaticBody3D Solid(StaticBody3D was, IEnumerable<BoxShapeSpec> boxes)
        {
            var body = new StaticBody3D { CollisionLayer = was.CollisionLayer, CollisionMask = was.CollisionMask };
            foreach (var s in boxes)
            {
                uint owner = body.CreateShapeOwner(body);
                body.ShapeOwnerSetTransform(owner, new Transform3D(s.Basis, s.Center));
                body.ShapeOwnerAddShape(owner, new BoxShape3D { Size = s.Size });
            }
            var name = was.Name;
            int at = was.GetIndex();
            RemoveChild(was);
            was.QueueFree();
            body.Name = name;
            AddChild(body);
            MoveChild(body, at);
            return body;
        }

        // ---- trying a look on (build mode's paint tools)

        /// <summary>The lot's own meshes while another look is shown in their place.</summary>
        (Mesh Walls, Mesh Cut, Mesh Floor, Mesh Props, Mesh Roof)[] ownLook;

        /// <summary>Shows one floor of the lot as another model would paint it (its own, repainted: walls, floor, roofs; the
        /// cut-away walls too when cut), until EndLook or the next Rebuild, once they are made. Only those meshes are swapped: the model, the
        /// furniture, the collision, the doors, the seats and what is saved stay the lot's own.</summary>
        public void ShowLook(LotModel look, int level, bool cut)
        {
            bool snowy = Snowy;
            MakeLook(() => BuildingMesher.Painted(look, level, cut, snowy), made =>
            {
                var lm = made.Levels[0];
                EndLook();   // (the last look's floor back first)
                ownLook = Shown();
                var (w, c, f, _, r) = levelMeshes[level];
                w.Mesh = lm.Walls; f.Mesh = lm.Floor; r.Mesh = lm.Roof;
                if (cut) c.Mesh = lm.WallsCut;
            });
        }

        /// <summary>The prop left out of the picture (0: none), and which model its floor was drawn for.</summary>
        long hidden;

        /// <summary>The piece of furniture build mode's hand has right now (0: none).</summary>
        public long HeldProp => hidden;
        /// <summary>What a floor's things hang under: shown and hidden with it (null: a home in the rock that sleeps).</summary>
        public Node3D LevelNode(int level) => level >= 0 && level < levelNodes.Count ? levelNodes[level] : null;

        /// <summary>Leaves one piece of furniture out of the picture (build mode's hand has it), until EndLook or the next
        /// Rebuild. Its collision and the model stay as they are.</summary>
        public void HideProp(long uid)
        {
            if (hidden == uid || Model.PropById(uid) is not Prop p) return;
            EndLook();
            hidden = uid;
            var (of, level, snowy) = (Model.Clone(), p.Level, Snowy);
            MakeLook(() => BuildingMesher.Furniture(of, level, uid, snowy), made =>
            {
                ownLook = Shown();
                levelMeshes[level].Props.Mesh = made.Levels[0].Props;
            });
        }

        /// <summary>Puts the lot's own meshes back after ShowLook or HideProp.</summary>
        public void EndLook()
        {
            hidden = 0;
            DropLook();
            if (ownLook == null) return;
            var had = Held();
            (endedLook, endedAt) = (Shown(), Engine.GetProcessFrames());
            Show(ownLook);
            ownLook = null;
            LetGo(had);
        }

        /// <summary>Starts making the far stand-in from what was just built (the old one shows till it is done).</summary>
        void MakeFar()
        {
            if (built == null) return;
            int gen = ++farGen;
            var of = built;
            built = null;
            var sign = Model.IsEmpty ? signFar.Concat(riderFar) : signFar;
            System.Threading.Tasks.Task.Run(() =>
            {
                var done = MeshClusters.Join(Simple(of.Shell, FarCell).Concat(Simple(of.Shut, SmallCell)).Concat(sign));
                of.Release();
                Callable.From(() => FarDone(gen, done)).CallDeferred();
            });
        }

        static List<MeshClusters.Surface> Simple(List<(MeshBuilder, Transform3D)> shapes, float cell) =>
            MeshClusters.Simplify(MeshClusters.Gather(shapes), cell);

        void FarDone(int gen, List<MeshClusters.Surface> done)
        {
            if (gen != farGen || !IsInstanceValid(this) || !IsInsideTree()) return;
            LinkFar(false);
            var had = far.Mesh;
            far.Mesh = MeshClusters.Make(done);
            if (stand != null) stand.Mesh = far.Mesh;
            had?.Dispose();
            farReady = far.Mesh != null;
            FarTriangles = MeshClusters.Triangles(done);
            ShowStand();
            ApplyView();
        }

        /// <summary>How many triangles the far stand-in has (0: none yet).</summary>
        public int FarTriangles { get; private set; }

        public void ApplyView()
        {
            if (Asleep) return;
            bool inside = interior && !Editing;
            int maxLevel = Editing ? ViewLevel : inside ? insideLevel : LotModel.MaxLevels - 1;
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                bool vis = l <= maxLevel;
                levelNodes[l].Visible = vis;
                // hidden floors stay solid for walkers but let the camera through
                bodies[l].CollisionLayer = vis && !Ghosted ? Terrain.LayerBuilding : Terrain.LayerHidden;
                var (w, c, f, p, r) = levelMeshes[l];
                bool cutNow = Editing && Cutaway && l == ViewLevel;
                w.Visible = !cutNow;
                c.Visible = cutNow;
                bool roofHere = Editing ? ShowRoof && l >= Model.TopLevel : !inside;
                // in build mode the roofs of lower levels show when looking at upper levels
                if (Editing && ShowRoof) roofHere = true;
                // (and with the roofs off none at all: upstairs, the tiles over the rooms below show where a floor can go)
                if (Editing && !ShowRoof) roofHere = false;
                if (Rock && Editing) roofHere = false;   // (under its ceilings nothing could be seen)
                r.Visible = roofHere && (!inside || l < insideLevel);
                // (nobody sees into a home in the rock but through its door)
                if (Rock) f.Visible = p.Visible = Open || posed;
            }
            if (curtain != null) curtain.CollisionLayer = Laid || Ghosted ? 0 : Terrain.LayerCurtain;
            if (grid != null) grid.Visible = Editing;
            if (!Editing && farStale) { farStale = false; MakeFar(); }
            // from afar the stand-in, unless one is building or inside (then the house as it is, at any distance)
            bool farOn = farReady && !Editing && !interior && !posed && IsInsideTree();
            if (far.Visible != farOn) { LinkFar(false); far.Visible = farOn; }
            LinkFar(farOn);
            relight = true;   // (other floors are shown)
        }

        /// <summary>Hangs all that is drawn from near on the far stand-in (its visibility children: they go when it comes) or lets it
        /// go. Before the far one changes in any way it must be let go: Godot goes through what hangs on it then, and
        /// complains of everything it is not drawing right now (the cut walls, an empty floor).</summary>
        void LinkFar(bool on)
        {
            if (linked == on) return;
            linked = on;
            near.VisibilityParent = on ? near.GetPathTo(far) : new NodePath();   // (its children go by it)
        }

        int insideLevel;
        /// <summary>Is the player in one of this lot's rooms right now (its roof taken off)?</summary>
        public bool PlayerInside => interior && !Editing;

        /// <summary>The floor of the room a point is in (the highest one whose floor is under it), or -1: not in a room.</summary>
        public int LevelAt(Vector3 world)
        {
            var lp = WorldToLocal(world);
            int tx = (int)Mathf.Floor(lp.X / Tile), tz = (int)Mathf.Floor(lp.Z / Tile);
            if (!Model.InBounds(tx, tz)) return -1;
            for (int l = LotModel.MaxLevels - 1; l >= 0; l--)
                // (over the top floor's ceiling one is not in it: swimming or gliding over the roof)
                if (Model.RoomAt(l, tx, tz) != 0 && lp.Y >= FloorY(l) - 0.6f) return lp.Y < FloorY(l) + StoryH + 0.2f ? l : -1;
            return -1;
        }

        /// <summary>Is this floor shown right now? (Inside, the floors above the player's are hidden; in build mode the
        /// ones above the floor being worked on.)</summary>
        public bool LevelShown(int level) => level < 0 || !Asleep && (!Rock || Open) && (level >= levelNodes.Count || levelNodes[level].Visible);

        // ---- per frame

        /// <summary>From this near somebody makes a door swing open (the player from a little farther), how far it opens, and from
        /// how far off the lot anyone sees it do so (beyond, it is in the far stand-in: shut).</summary>
        const float CallerReach = 2f, PlayerReach = 2.2f, DoorOpen = 1.65f, DoorsSeen = 200f;
        static readonly List<Vector3> callers = new();
        /// <summary>Is any door not shut? Do the lamps burn, and are they to be looked at again?</summary>
        bool ajar, lit, relight;

        /// <summary>One frame of the lot (LotsFeature.Tick; StepSoon goes before it): the roof off while the player is inside, doors that swing open for anyone
        /// close, gates, the lamps. here: the player, eye: the camera, night: are lamps lit?</summary>
        public void Step(float dt, GameWorld w, Vector3 here, Vector3 eye, bool night)
        {
            if (Asleep) return;
            StepAway(eye);
            // inside a room? (hide the roof and the floors above)
            if (interior || Within(here, 0f))
            {
                int at = !Editing && w.Mode == GameMode.Play && w.Player.Riding == null ? LevelAt(here) : -1;
                bool inside = at >= 0;
                if (inside != interior || (inside && at != insideLevel)) { interior = inside; insideLevel = Math.Max(0, at); ApplyView(); }
            }
            if (doors.Count > 0 && (ajar || Within(eye, DoorsSeen)) && !DoorOpeners.Unseen) StepDoors(dt, here);
            foreach (var g in gates)
            {
                float want = Model.Fences.TryGetValue(g.Edge, out var f) && f.Open ? BuildingMesher.GateSwing : 0f;
                if (Mathf.Abs(g.Angle - want) < 0.001f) continue;
                g.Angle = Mathf.Abs(g.Angle - want) < 0.01f ? want : Mathf.Lerp(g.Angle, want, 1f - Mathf.Exp(-dt * 7f));
                g.Apply();
            }
            // lights at night
            // (in the deep of the sea also by day)
            // (in the rock there is no day)
            if (Rock && was != Open) { was = Open; ApplyView(); }
            bool on = LampsOn = Rock ? Open : night || (Sea && w.Time.Submerged > 0f && GroundY < w.HF.LakeLevel - DarkBelow);
            if (on && Within(eye, FlickerSeen)) Flicker();
            if (on == lit && !relight) return;
            lit = on;
            relight = false;
            foreach (var (light, level, _) in lights) light.Visible = on && levelNodes[level].Visible;   // (a hidden floor's go with it)
        }

        /// <summary>Doors swing open for anyone close (the player, villagers, horses).</summary>
        void StepDoors(float dt, Vector3 here)
        {
            bool player = Within(here, PlayerReach);
            callers.Clear();
            foreach (var o in DoorOpeners.Now())
                if (Within(o, CallerReach)) callers.Add(WorldToLocal(o));
            if (!player && callers.Count == 0 && !ajar) return;
            var lp = WorldToLocal(here);
            float k = 1f - Mathf.Exp(-dt * 6f);
            ajar = false;
            for (int i = 0; i < doors.Count; i++)
            {
                var (h, leaf, ang) = doors[i];
                bool near = player && lp.DistanceTo(leaf.Center) < PlayerReach;
                foreach (var c in callers) near |= c.DistanceTo(leaf.Center) < CallerReach;
                float target = near ? DoorOpen : 0f;
                if (ang != target)   // (else at rest)
                {
                    ang = Mathf.Lerp(ang, target, k);
                    if (Mathf.Abs(ang - target) < 0.0005f) ang = target;
                    h.Transform = leaf.Hinge * new Transform3D(new Basis(Vector3.Up, ang * leaf.OpenSign), Vector3.Zero);
                    doors[i] = (h, leaf, ang);
                }
                ajar |= ang > 0f;
            }
        }

        // ---- gates

        public IReadOnlyList<GateSpot> Gates => gates;

        void ClearGates()
        {
            foreach (var g in gates) { GameWorld.Current?.Interactables.Remove(g); g.Hinge.QueueFree(); }
            gates.Clear();
        }

        public override void _ExitTree() { EndMaking(); if (Asleep) return; ClearGates(); Ladders.RemoveOf(this); Seats.RemoveOf(this); Hearths.RemoveOf(this); }

        /// <summary>Opens or shuts a gate (open: null flips it). It swings away from whoever stands at from. Not an undo step:
        /// it is playing, not building.</summary>
        public bool SetGate(Edge e, bool? open = null, Vector3? from = null)
        {
            if (!Model.Fences.TryGetValue(e, out var f) || !f.Gate) return false;
            bool was = f.Open;
            f.Open = open ?? !f.Open;
            if (f.Open != was) Events.Emit(Events.GateChanged, new GateChange(this, e, f.Open));
            var g = gates.FirstOrDefault(x => x.Edge == e);
            if (g == null) return f.Open;
            if (f.Open && from is Vector3 p && g.Angle < 0.05f)
                g.Sign = ((GlobalTransform * g.Leaf.Hinge).AffineInverse() * p).Z >= 0 ? 1f : -1f;
            g.Shape.Disabled = f.Open;
            return f.Open;
        }

        // ---- the sign and the stakes

        // at the front, a little left of the middle (where you walk up to the lot)
        Vector3 SignLocal => Rock ? TabletLocal : new(Site.Width * Tile * 0.5f - 2.6f, 0, -0.75f);

        // The sign: a framed board on a post (the post behind it, so nothing crosses the lettering) with the lot's name
        // painted on it, sized to fit, and while the lot is empty its size under the name and a red plank hanging below
        // that says it is free.
        const float BoardY = 1.42f, BoardH = 0.46f, TextZ = -0.052f;
        const int TitlePx = 96, SmallPx = 50;
        const float LetterSize = 0.0018f;
        static readonly Color Ink = Palette.Hex("#3a2213"), InkSoft = Palette.Hex("#6b4a30"), Cream = Palette.Hex("#fbefd5"), RiderRed = Palette.Hex("#c4513a");
        Label3D titleLabel, sizeLabel, riderLabel;
        MeshInstance3D rider;

        static Font signFont, riderFont;

        /// <summary>A bold serif for the lettering (the first of these system fonts there is, else the default font).</summary>
        internal static Font SignFont => signFont ??= new SystemFont
        {
            FontNames = new[] { "Georgia", "C059", "Century Schoolbook L", "DejaVu Serif", "Liberation Serif", "FreeSerif", "serif" },
            FontWeight = 700, MultichannelSignedDistanceField = true, MsdfPixelRange = 12, AllowSystemFallback = true,
        };

        /// <summary>The same face spaced out for the small capitals on the plank.</summary>
        static Font RiderFont => riderFont ??= new FontVariation { BaseFont = SignFont, SpacingGlyph = 6 };

        Label3D Lettering(Font font, int px, Color c) => new()
        {
            Font = font, FontSize = px, PixelSize = LetterSize, Modulate = c, OutlineSize = 0, Shaded = true, DoubleSided = false,
            AlphaCut = Label3D.AlphaCutMode.OpaquePrepass, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            RotationDegrees = new Vector3(0, 180, 0), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };

        void BuildSign()
        {
            // the name: as big as fits on a board up to 1.8 m wide (smaller for long names, two lines at most)
            const float maxText = 1.5f;
            int titlePx = TitlePx;
            float textW = SignFont.GetStringSize(Site.Name, HorizontalAlignment.Left, -1, titlePx).X * LetterSize;
            if (textW > maxText)
            {
                titlePx = Math.Max(64, (int)(TitlePx * maxText / textW));
                textW = SignFont.GetStringSize(Site.Name, HorizontalAlignment.Left, -1, titlePx).X * LetterSize;
            }
            float boardW = Mathf.Clamp(Mathf.Min(textW, maxText) + 0.3f, 1.0f, maxText + 0.3f);

            var b = new MeshBuilder();
            b.Cylinder(new Vector3(0, -0.5f, 0.075f), new Vector3(0, BoardY + 0.36f, 0.075f), 0.065f, 0.058f, Palette.WoodDark, 8);
            b.Sphere(new Vector3(0, BoardY + 0.39f, 0.075f), 0.075f, Palette.Hex("#d9553f"), 5, 8);
            b.RoundBox(new Vector3(0, BoardY, 0f), new Vector3(boardW + 0.1f, BoardH + 0.1f, 0.06f), 0.05f, Palette.Wood);
            b.RoundBox(new Vector3(0, BoardY, -0.02f), new Vector3(boardW, BoardH, 0.05f), 0.04f, Palette.WoodLight);
            var sign = b.ToInstance("Sign");
            sign.Position = SignLocal;
            near.AddChild(sign);
            signFar = Simple(new() { (b, sign.Transform) }, SmallCell).ConvertAll(s => s.Kept());

            // the plank for an empty lot, on two little iron hooks under the board
            var r = new MeshBuilder();
            float hang = BoardY - BoardH * 0.5f - 0.05f;
            foreach (float x in new[] { -0.3f, 0.3f })
                r.Cylinder(new Vector3(x, hang + 0.02f, -0.005f), new Vector3(x, hang - 0.11f, -0.005f), 0.012f, 0.012f, Palette.Hex("#4a4038"), 5);
            r.RoundBox(new Vector3(0, hang - 0.22f, -0.005f), new Vector3(0.84f, 0.22f, 0.04f), 0.03f, RiderRed);
            rider = r.ToInstance("SignRider");
            rider.Position = SignLocal;
            near.AddChild(rider);
            riderFar = Simple(new() { (r, rider.Transform) }, SmallCell).ConvertAll(s => s.Kept());

            titleLabel = Lettering(SignFont, titlePx, Ink);
            titleLabel.Text = Site.Name;
            titleLabel.Width = maxText / LetterSize;
            titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            titleLabel.LineSpacing = -14;
            near.AddChild(titleLabel);
            sizeLabel = Lettering(SignFont, SmallPx, InkSoft);
            sizeLabel.Text = Loc.F("{0} × {1} tiles", Site.Width, Site.Depth);
            sizeLabel.Position = SignLocal + new Vector3(0, BoardY - 0.135f, TextZ);
            near.AddChild(sizeLabel);
            riderLabel = Lettering(RiderFont, SmallPx, Cream);
            riderLabel.Text = Loc.T("FREE PLOT");
            riderLabel.Position = SignLocal + new Vector3(0, hang - 0.22f, -0.03f);
            near.AddChild(riderLabel);
            UpdateSign();
        }

        void UpdateSign()
        {
            if (titleLabel == null || Rock) return;
            bool empty = Model.IsEmpty;
            // one line of name: in the middle of the board, or above the size while the lot is free
            bool twoLines = titleLabel.Font.GetStringSize(Site.Name, HorizontalAlignment.Left, -1, titleLabel.FontSize).X * LetterSize > titleLabel.Width * LetterSize;
            titleLabel.Position = SignLocal + new Vector3(0, BoardY + (empty && !twoLines ? 0.05f : 0f), TextZ);
            sizeLabel.Visible = empty && !twoLines;
            rider.Visible = riderLabel.Visible = empty;
        }

        void BuildStakes()
        {
            var b = new MeshBuilder();
            float w = Site.Width * Tile, d = Site.Depth * Tile;
            foreach (var (x, z) in new[] { (0f, 0f), (w, 0f), (0f, d), (w, d) })
            {
                b.Cylinder(new Vector3(x, -0.2f, z), new Vector3(x, 0.55f, z), 0.08f, 0.07f, Palette.WoodLight, 8);
                b.Cylinder(new Vector3(x, 0.55f, z), new Vector3(x, 0.7f, z), 0.07f, 0f, Palette.WoodLight, 8);
                b.Cylinder(new Vector3(x, 0.38f, z), new Vector3(x, 0.46f, z), 0.085f, 0.085f, Palette.Hex("#d9553f"), 8);
            }
            near.AddChild(b.ToInstance("Stakes"));
            signFar.AddRange(Simple(new() { (b, Transform3D.Identity) }, SmallCell).ConvertAll(s => s.Kept()));
            BuildGrid();
        }

        /// <summary>The build grid (shown in build mode).</summary>
        void BuildGrid()
        {
            grid = new MeshInstance3D { Name = "Grid", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(grid);
            RefreshGrid();
        }

        int gridLevel;

        /// <summary>Moves the grid to a level's floor height.</summary>
        public void SetGridLevel(int level)
        {
            gridLevel = Math.Clamp(level, 0, LotModel.MaxLevels - 1);
            if (!Asleep) RefreshGrid();
        }

        /// <summary>The build grid of the level being worked on. On the ground it covers the lot. Upstairs it only covers
        /// what can hold a floor there, the tiles over the rooms below (a tower's circle is cut out round), and those tiles
        /// are filled in pale where no room stands yet: a platform to draw the next floor on.</summary>
        void RefreshGrid()
        {
            if (grid == null || Model == null) return;
            grid.Position = new Vector3(0, gridLevel == 0 ? Foundation - 0.02f : FloorY(gridLevel), 0);
            var g = new MeshBuilder(Mat.Overlay(0.55f));
            var lineC = new Color(1f, 1f, 0.95f);
            float w = Site.Width * Tile, d = Site.Depth * Tile;
            if (gridLevel == 0)
            {
                for (int x = 0; x <= Site.Width; x++) g.Box(new Vector3(x * Tile, 0.05f, d * 0.5f), new Vector3(0.04f, 0.02f, d), lineC);
                for (int z = 0; z <= Site.Depth; z++) g.Box(new Vector3(w * 0.5f, 0.05f, z * Tile), new Vector3(w, 0.02f, 0.04f), lineC);
                grid.Mesh = g.ToMesh();
                return;
            }
            var m = Model;
            int below = gridLevel - 1;
            Round? RoundBelow(int x, int z)
            {
                return m.CurveAt(below, x, z);
            }
            // a grid line piece from a to b, cut to the circle when it belongs to a tower
            void Line(Vector3 a, Vector3 b, Round? rd)
            {
                if (rd is Round r)
                {
                    var c = BuildingMesher.RoundCentre(r);
                    var ab = b - a; var ac = a - c;
                    float qa = ab.Dot(ab), qb = 2f * ab.Dot(ac), qc = ac.Dot(ac) - r.R * Tile * r.R * Tile;
                    float disc = qb * qb - 4f * qa * qc;
                    if (disc <= 0) return;
                    float sq = Mathf.Sqrt(disc), t0 = Mathf.Max(0f, (-qb - sq) / (2f * qa)), t1 = Mathf.Min(1f, (-qb + sq) / (2f * qa));
                    if (t1 - t0 < 0.02f) return;
                    (a, b) = (a + ab * t0, a + ab * t1);
                }
                var mid = (a + b) * 0.5f + Vector3.Up * 0.05f;
                bool alongX = Mathf.Abs(b.X - a.X) > Mathf.Abs(b.Z - a.Z);
                g.Box(mid, alongX ? new Vector3(Mathf.Abs(b.X - a.X), 0.02f, 0.04f) : new Vector3(0.04f, 0.02f, Mathf.Abs(b.Z - a.Z)), lineC);
            }
            var done = new HashSet<Edge>();
            var open = new List<(int X, int Z, Round? Rd)>();
            for (int z = 0; z < m.D; z++)
                for (int x = 0; x < m.W; x++)
                {
                    var rd = RoundBelow(x, z);
                    // (a tower's corner tiles hold nothing, but the circle passes through them)
                    if (m.RoomAt(below, x, z) == 0 && rd == null) continue;
                    float x0 = x * Tile, x1 = x0 + Tile, z0 = z * Tile, z1 = z0 + Tile;
                    if (done.Add(new Edge(gridLevel, x, z, false))) Line(new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), rd);
                    if (done.Add(new Edge(gridLevel, x, z + 1, false))) Line(new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), rd);
                    if (done.Add(new Edge(gridLevel, x, z, true))) Line(new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), rd);
                    if (done.Add(new Edge(gridLevel, x + 1, z, true))) Line(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), rd);
                    if (m.RoomAt(gridLevel, x, z) == 0) open.Add((x, z, rd));
                }
            g.Use(Mat.Overlay(0.3f));
            var tileC = new Color(1f, 0.97f, 0.85f);
            foreach (var (x, z, rd) in open)
            {
                float x0 = x * Tile + 0.04f, x1 = (x + 1) * Tile - 0.04f, z0 = z * Tile + 0.04f, z1 = (z + 1) * Tile - 0.04f;
                if (rd is Round r)
                {
                    var poly = BuildingMesher.RoundTile(r, x0, x1, z0, z1);
                    for (int i = 1; i + 1 < poly.Count; i++)
                        g.Triangle(new Vector3(poly[0].X, 0.02f, poly[0].Y), new Vector3(poly[i].X, 0.02f, poly[i].Y), new Vector3(poly[i + 1].X, 0.02f, poly[i + 1].Y), tileC, Vector3.Up);
                }
                else g.Quad(new Vector3(x0, 0.02f, z0), new Vector3(x1, 0.02f, z0), new Vector3(x1, 0.02f, z1), new Vector3(x0, 0.02f, z1), tileC, Vector3.Up);
            }
            grid.Mesh = g.IsEmpty ? null : g.ToMesh();
        }

        // ---- interaction

        public Vector3 InteractPoint => LocalToWorld(SignLocal);
        public float InteractRadius => 2.8f;
        public bool CanInteract(PlayerCharacter p) => !Asleep;
        public string InteractPrompt => NeedsTail ? Loc.F("{0}: only a mermaid can build here", Site.Name) : Busy is string who ? Loc.F("{0} is building on {1}", who, Site.Name) : Model.IsEmpty ? Loc.F("Build on {0}", Site.Name) : Loc.F("Build: {0}", Site.Name);
        public string InteractTitle => Site.Name;
        public string InteractVerb => NeedsTail ? Loc.T("Only a mermaid can build here") : Busy is string who ? Loc.F("{0} is building here", who) : Loc.T("Build");
        public void Interact(PlayerCharacter p)
        {
            if (NeedsTail) { GameWorld.Current.Toast(Loc.T("You would run out of breath building down here. Become a mermaid first.")); return; }
            if (Busy is string who) { GameWorld.Current.Toast(Loc.F("{0} is building on {1} right now", who, Site.Name)); return; }
            GameWorld.Current.Feature<LotsFeature>()?.EnterBuild(this);
        }
        bool NeedsTail => Sea && GameWorld.Current?.Player?.Mermaid != true;
        string Busy => GameWorld.Current?.Feature<LotsFeature>()?.BusyWith?.Invoke(this);
    }

    /// <summary>A gate was opened or shut (Events.GateChanged).</summary>
    public readonly record struct GateChange(LotNode Lot, Edge Edge, bool Open);

    /// <summary>A gate in a lot's fence: press the interact key next to it to open or shut it (also from the saddle).</summary>
    public sealed class GateSpot : IInteractable
    {
        public readonly LotNode Lot;
        public readonly GateLeaf Leaf;
        public readonly Node3D Hinge;
        public readonly CollisionShape3D Shape;
        public Edge Edge => Leaf.Edge;
        /// <summary>How far it stands open (radians) and to which side it swings.</summary>
        public float Angle, Sign = 1f;

        public GateSpot(LotNode lot, GateLeaf leaf, Node3D hinge, CollisionShape3D shape) { Lot = lot; Leaf = leaf; Hinge = hinge; Shape = shape; }

        public void Apply() => Hinge.Transform = Leaf.Hinge * new Transform3D(new Basis(Vector3.Up, Angle * Sign), Vector3.Zero);

        public bool IsOpen => Lot.Model.Fences.TryGetValue(Edge, out var f) && f.Open;
        public Vector3 InteractPoint => Lot.LocalToWorld(Leaf.Center + Vector3.Up * 0.6f);
        public float InteractRadius => 1.9f;
        public string InteractPrompt => Loc.T(IsOpen ? "Shut the gate" : "Open the gate");
        public string InteractTitle => Loc.T("Gate");
        public string InteractVerb => IsOpen ? Loc.T("Shut") : Loc.T("Open");
        public bool CanInteract(PlayerCharacter p) => !Lot.Editing;
        public bool WhileRiding => true;
        public void Interact(PlayerCharacter p) => Lot.SetGate(Edge, null, p.Riding?.GlobalPosition ?? p.GlobalPosition);
    }
}
