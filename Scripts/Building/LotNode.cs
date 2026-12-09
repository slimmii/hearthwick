// One building lot in the world: its model, the meshes and collision built from it, animated doors, lights at night,
// the sign you interact with to build, corner stakes, and the build-mode grid. Its origin is the lot's local (0, 0, 0)
// corner (front-left), rotated so local -z faces the road.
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
        public LotModel Model { get; set; }
        public float GroundY { get; private set; }

        readonly List<Node3D> levelNodes = new();
        readonly List<(MeshInstance3D Walls, MeshInstance3D Cut, MeshInstance3D Floor, MeshInstance3D Props, MeshInstance3D Yard, MeshInstance3D Roof)> levelMeshes = new();
        readonly List<StaticBody3D> bodies = new();
        // whether a level's cut-away walls are made for what stands now (they are made the first time they show)
        readonly bool[] cutMade = new bool[LotModel.MaxLevels];
        readonly List<(Node3D Hinge, DoorLeaf Leaf, float Angle)> doors = new();
        readonly List<(OmniLight3D Light, int Level)> lights = new();
        readonly List<GateSpot> gates = new();
        StaticBody3D fenceBody;
        MeshInstance3D grid, signMesh;
        /// <summary>Goes up with every rebuild, so others can tell that what stands on the lot changed.</summary>
        public int Revision { get; private set; }

        // view
        public int ViewLevel = LotModel.MaxLevels - 1;
        public bool ShowRoof = true;
        public bool Cutaway;
        public bool Editing;
        bool interior;

        public void Setup(LotSite site, float groundY)
        {
            Site = site;
            GroundY = groundY;
            Name = "Lot_" + site.Id;
            Model = new LotModel(site.Width, site.Depth);
            var (ex, ez) = WorldLayout.LotExtent(site);
            float yaw = site.Turns * Mathf.Pi * 0.5f;
            var basis = new Basis(Vector3.Up, yaw);
            var origin = new Vector3(site.Center.X, groundY, site.Center.Z) + basis * new Vector3(-site.Width * Tile * 0.5f, 0, -site.Depth * Tile * 0.5f);
            Transform = new Transform3D(basis, origin);
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var n = new Node3D { Name = "Level" + l };
                AddChild(n);
                levelNodes.Add(n);
                var w = new MeshInstance3D { Name = "Walls", LodBias = LodBias };
                var c = new MeshInstance3D { Name = "WallsCut", Visible = false };
                var f = new MeshInstance3D { Name = "Floor" };
                var p = new MeshInstance3D { Name = "Props", LodBias = LodBias };
                var y = new MeshInstance3D { Name = "Yard", LodBias = LodBias };
                var r = new MeshInstance3D { Name = "Roof", LodBias = LodBias };
                foreach (var mi in new[] { w, c, f, p, y, r }) n.AddChild(mi);
                levelMeshes.Add((w, c, f, p, y, r));
            }
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var b = new StaticBody3D { Name = "Body" + l, CollisionLayer = Terrain.LayerBuilding, CollisionMask = 0 };
                AddChild(b);
                bodies.Add(b);
            }
            fenceBody = new StaticBody3D { Name = "Fences", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            AddChild(fenceBody);
            BuildSign();
            BuildStakes();
            PlaceBounds();
        }

        public Vector3 LocalToWorld(Vector3 local) => GlobalTransform * local;
        public Vector3 WorldToLocal(Vector3 world) => GlobalTransform.AffineInverse() * world;
        public Vector3 CenterWorld => LocalToWorld(new Vector3(Site.Width * Tile * 0.5f, 0, Site.Depth * Tile * 0.5f));

        /// <summary>Tile under a world point (may be out of bounds).</summary>
        public (int X, int Z) TileAt(Vector3 world)
        {
            var l = WorldToLocal(world);
            return ((int)Mathf.Floor(l.X / Tile), (int)Mathf.Floor(l.Z / Tile));
        }

        // ---- rebuilding

        /// <summary>Rebuilds what stands on the lot from its model, here and now (an edit, an undo, a change from the network).
        /// Its levels of detail follow once the edits have stopped for a second and nobody builds on it (LodsLater).</summary>
        public void Rebuild() => Rebuild(MeshesOf(Model, Snowy), LodDelay);

        /// <summary>(in the snowy north the roofs lie under snow)</summary>
        public bool Snowy => WorldLayout.Snowy(Site.Center);

        /// <summary>What a model draws (BuildingMesher), or why the mesher failed: any thread (LotsFeature works out every
        /// lot's at once at start).</summary>
        public static (BuildingMeshes Meshes, Exception Failed) MeshesOf(LotModel model, bool snowy)
        {
            try { return (BuildingMesher.Build(model, snowy), null); }
            catch (Exception e) { return (null, e); }
        }

        // ---- levels of detail
        // The walls, roofs, props and door leaves get the engine's levels of detail (MeshData.MakeLods): the same vertices,
        // fewer triangles from further away. Only their plain vertex-coloured surfaces: the simplifier keeps colours and
        // the shape but not texture coordinates, so the patterned ones (stone, plaster, roof tiles) stay whole. The engine
        // takes a level once its error is under mesh_lod_threshold pixels (1); LodBias 4 makes that a quarter of a pixel,
        // which leaves the picture as it was at any distance (compared at 20 to 400 m).
        //
        // They cost about a microsecond a triangle, as much again as the mesher, so they are not in the way of anything: a
        // lot is put in the world without them (at start, on every rebuild) and a few worker threads (LodThreads) work
        // them out afterwards and make the new meshes too, so all the main thread does is hand them to the instances
        // (ApplyLods). Not in a game without a window, where nobody sees them.
        const float LodBias = 4f;
        const double LodDelay = 1.0;
        static readonly int LodThreads = Math.Max(1, System.Environment.ProcessorCount / 4);

        static bool Plain(Material m) => m == Mat.Toon || m == Mat.NightGlow;

        static IEnumerable<MeshData> Lodded(BuildingMeshes m)
        {
            foreach (var lm in m.Levels)
                foreach (var d in new[] { lm.Walls, lm.Roof, lm.Yard, lm.Props })
                    if (d != null) yield return d;
            foreach (var d in m.Doors) yield return d.Mesh;
        }

        // what the last rebuild drew without levels of detail: the instances, the meshes they were given, those meshes' data
        List<(MeshInstance3D Mi, ArrayMesh Made, MeshData Data)> lodPending;
        bool lodsAfterBuild;

        /// <summary>Starts on the levels of detail of what Rebuild just drew, after a while (seconds).</summary>
        void LodsLater(BuildingMeshes meshes, double after)
        {
            var list = new List<(MeshInstance3D, ArrayMesh, MeshData)>();
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var lm = meshes.Levels[l];
                var (w, _, _, p, y, r) = levelMeshes[l];
                foreach (var (mi, d) in new[] { (w, lm.Walls), (r, lm.Roof), (y, lm.Yard), (p, lm.Props) })
                    if (d != null) list.Add((mi, mi.Mesh as ArrayMesh, d));
            }
            foreach (var (hinge, leaf, _) in doors)
                if (hinge.GetChildCount() > 0 && hinge.GetChild(0) is MeshInstance3D mi) list.Add((mi, mi.Mesh as ArrayMesh, leaf.Mesh));
            lodPending = list;
            int rev = Revision;
            if (after > 0 && IsInsideTree()) GetTree().CreateTimer(after).Timeout += () => StartLods(rev);
            else StartLods(rev);
        }

        void StartLods(int rev)
        {
            // (a newer rebuild waits for its own turn)
            if (!IsInstanceValid(this) || rev != Revision || lodPending == null) return;
            if (Editing) { lodsAfterBuild = true; return; }
            var list = lodPending;
            lodPending = null;
            string id = Site.Id;
            QueueLods(() =>
            {
                var made = new ArrayMesh[list.Count];
                try
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var d = list[i].Data;
                        d.MakeLods(Plain);
                        if (d.HasLods) made[i] = d.ToMesh();
                    }
                }
                catch (Exception e) { GD.PrintErr($"[lot] {id}: levels of detail failed: {e.Message}"); made = new ArrayMesh[list.Count]; }
                Callable.From(() => ApplyLods(rev, list, made)).CallDeferred();
            });
        }

        /// <summary>Gives the instances their meshes with levels of detail (main thread), if nothing was rebuilt meanwhile.</summary>
        void ApplyLods(int rev, List<(MeshInstance3D Mi, ArrayMesh Made, MeshData Data)> list, ArrayMesh[] made)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (IsInstanceValid(this))
                for (int i = 0; i < list.Count; i++)
                {
                    var (mi, was, d) = list[i];
                    if (rev == Revision && made[i] != null && IsInstanceValid(mi) && mi.Mesh == was) mi.Mesh = made[i];
                    d.Surfaces.Clear();
                }
            lodMainMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            if (--lodsOut == 0 && lodClock.ElapsedMilliseconds > 2000)
                GD.Print($"[lots] levels of detail in after {lodClock.ElapsedMilliseconds} ms ({lodMainMs:0.0} ms of it on the main thread)");
        }

        // the jobs for the levels of detail, worked off by at most LodThreads threads of the pool at once
        static readonly System.Collections.Concurrent.ConcurrentQueue<Action> lodQueue = new();
        static int lodWorkers;
        // (main thread: how many lots' levels are on the way, since when, how long the main thread spent on them)
        static int lodsOut;
        static readonly System.Diagnostics.Stopwatch lodClock = new();
        static double lodMainMs;

        static void QueueLods(Action job)
        {
            if (lodsOut++ == 0) { lodClock.Restart(); lodMainMs = 0; }
            lodQueue.Enqueue(job);
            if (System.Threading.Interlocked.Increment(ref lodWorkers) <= LodThreads) System.Threading.Tasks.Task.Run(DrainLods);
            else System.Threading.Interlocked.Decrement(ref lodWorkers);
        }

        static void DrainLods()
        {
            while (true)
            {
                while (lodQueue.TryDequeue(out var job)) job();
                System.Threading.Interlocked.Decrement(ref lodWorkers);
                // (a job queued just now, after the queue looked empty, has started a worker of its own unless there were enough)
                if (lodQueue.IsEmpty) return;
                if (System.Threading.Interlocked.Increment(ref lodWorkers) > LodThreads) { System.Threading.Interlocked.Decrement(ref lodWorkers); return; }
            }
        }

        /// <summary>Puts what the model draws (MeshesOf, worked out for this lot's model) in the world, and its levels of
        /// detail lodsAfter seconds later.</summary>
        public void Rebuild((BuildingMeshes Meshes, Exception Failed) built, double lodsAfter = 0)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (built.Failed != null) { GD.PrintErr($"[lot] {Site.Id}: mesher failed: {built.Failed}"); return; }
            var meshes = built.Meshes;
            // (their arrays are wanted again for the levels of detail; those of what stood before are not)
            lodPending = null;
            if (!DoorOpeners.Headless) foreach (var d in Lodded(meshes)) d.Keep = true;
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var lm = meshes.Levels[l];
                var (w, c, f, p, y, r) = levelMeshes[l];
                w.Mesh = lm.Walls?.Mesh; c.Mesh = null; cutMade[l] = false; f.Mesh = lm.Floor?.Mesh; p.Mesh = lm.Props?.Mesh; y.Mesh = lm.Yard?.Mesh; r.Mesh = lm.Roof?.Mesh;
            }
            // collision
            foreach (var body in bodies)
                foreach (var ch in body.GetChildren()) { body.RemoveChild(ch); ch.QueueFree(); }
            foreach (var s in meshes.Boxes)
            {
                var cs = new CollisionShape3D { Shape = new BoxShape3D { Size = s.Size }, Transform = new Transform3D(s.Basis, s.Center) };
                bodies[Math.Clamp(s.Level, 0, bodies.Count - 1)].AddChild(cs);
            }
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
            Seats.AddLot(this, Model, GlobalTransform, () => !Editing);
            // props could be on their own layer; one body is enough (the camera ignores nothing small anyway)
            // doors
            foreach (var d in doors) d.Hinge.QueueFree();
            doors.Clear();
            ajar = false;
            foreach (var d in meshes.Doors)
            {
                var hinge = new Node3D { Transform = d.Hinge, Name = "Door" };
                hinge.AddChild(new MeshInstance3D { Mesh = d.Mesh.Mesh, VisibilityRangeEnd = DoorRange, LodBias = LodBias });
                levelNodes[d.Level].AddChild(hinge);
                doors.Add((hinge, d, 0f));
            }
            // fences and gates
            foreach (var ch in fenceBody.GetChildren()) { fenceBody.RemoveChild(ch); ch.QueueFree(); }
            foreach (var s in meshes.FenceBoxes)
                fenceBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = s.Size }, Transform = new Transform3D(s.Basis, s.Center) });
            var swung = gates.ToDictionary(g => g.Edge, g => g.Sign);
            ClearGates();
            foreach (var g in meshes.Gates)
            {
                bool open = Model.Fences.TryGetValue(g.Edge, out var f) && f.Open;
                var hinge = new Node3D { Name = "Gate" };
                hinge.AddChild(new MeshInstance3D { Mesh = g.Mesh.Mesh });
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
            foreach (var li in lights) li.Light.QueueFree();
            lights.Clear();
            foreach (var ls in meshes.Lights.Take(8))
            {
                var ol = new OmniLight3D { Position = ls.Position, LightColor = ls.Color, LightEnergy = ls.Energy, OmniRange = ls.Range, ShadowEnabled = false, Visible = false };
                levelNodes[ls.Level].AddChild(ol);
                lights.Add((ol, ls.Level));
            }
            UpdateSign();
            RefreshGrid();
            ApplyView();
            if (!DoorOpeners.Headless) LodsLater(meshes, lodsAfter);
            if (sw.ElapsedMilliseconds > 30) GD.Print($"[lot] {Site.Id} rebuilt in {sw.ElapsedMilliseconds} ms ({meshes.Boxes.Count} shapes)");
        }

        public void ApplyView()
        {
            bool inside = interior && !Editing;
            int maxLevel = Editing ? ViewLevel : inside ? insideLevel : LotModel.MaxLevels - 1;
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                bool vis = l <= maxLevel;
                levelNodes[l].Visible = vis;
                // hidden floors stay solid for walkers but let the camera through
                bodies[l].CollisionLayer = vis ? Terrain.LayerBuilding : Terrain.LayerHidden;
                var (w, c, f, p, _, r) = levelMeshes[l];
                f.Visible = p.Visible = RoomsSeen;
                bool cutNow = Editing && Cutaway && l == ViewLevel;
                if (cutNow && !cutMade[l]) { c.Mesh = BuildingMesher.CutWalls(Model, l)?.Mesh; cutMade[l] = true; }
                w.Visible = !cutNow;
                c.Visible = cutNow;
                bool roofHere = Editing ? ShowRoof && l >= Model.TopLevel : !inside;
                // in build mode the roofs of lower levels show when looking at upper levels
                if (Editing && ShowRoof) roofHere = true;
                // (and with the roofs off none at all: upstairs, the tiles over the rooms below show where a floor can go)
                if (Editing && !ShowRoof) roofHere = false;
                r.Visible = roofHere && (!inside || l < insideLevel);
            }
            if (grid != null) grid.Visible = Editing;
            lightsDirty = true;
            if (!Editing && lodsAfterBuild) { lodsAfterBuild = false; StartLods(Revision); }
        }

        int insideLevel;

        // Whether a door stands open (or swings). With every door shut and the roof on, the rooms are closed: walls, window
        // glass (opaque) and roof all round, the door leaves filling their frames. Nothing inside them (their floors and
        // props, LevelMeshes) can be seen then, nor can its shadow fall anywhere seen, so they are not drawn at all.
        bool ajar;
        bool RoomsSeen => ajar || interior || Editing || RoomsAlways;
        /// <summary>Draws the rooms of every lot even while they are closed (MCP lots_perf: to compare pictures).</summary>
        public static bool RoomsAlways;
        /// <summary>Are this lot's rooms drawn right now?</summary>
        public bool RoomsShown => RoomsSeen;

        public void ShowRooms()
        {
            bool seen = RoomsSeen;
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var (_, _, f, p, _, _) = levelMeshes[l];
                f.Visible = p.Visible = seen;
            }
        }

        /// <summary>Is the player in one of this lot's rooms right now (its roof taken off)?</summary>
        public bool PlayerInside => interior && !Editing;

        /// <summary>The floor of the room a point is in (the highest one whose floor is under it), or -1: not in a room.</summary>
        public int LevelAt(Vector3 world)
        {
            var lp = WorldToLocal(world);
            int tx = (int)Mathf.Floor(lp.X / Tile), tz = (int)Mathf.Floor(lp.Z / Tile);
            if (!Model.InBounds(tx, tz)) return -1;
            for (int l = LotModel.MaxLevels - 1; l >= 0; l--)
                if (Model.RoomAt(l, tx, tz) != 0 && lp.Y >= FloorY(l) - 0.6f) return l;
            return -1;
        }

        /// <summary>Is this floor shown right now? (Inside, the floors above the player's are hidden; in build mode the
        /// ones above the floor being worked on.)</summary>
        public bool LevelShown(int level) => level < 0 || level >= levelNodes.Count || levelNodes[level].Visible;

        // ---- per frame (LotsFeature.Tick steps every lot)

        // the lot's footprint as a circle on the ground (the lot never moves), the way from world to lot coordinates, and
        // how far past the circle someone can still swing one of its doors open (a door's reach and then some)
        Vector2 boundsCenter;
        float boundsRadius;
        Transform3D toLocal;
        const float DoorReach = 2.2f, OpenerReach = 2.0f, DoorOpen = 1.65f, BoundsMargin = DoorReach + 2.5f;
        bool doorsMoving, lightsDirty = true, lightsNight;
        static readonly List<Vector3> nearOpeners = new();

        void PlaceBounds()
        {
            toLocal = GlobalTransform.AffineInverse();
            var c = CenterWorld;
            boundsCenter = new Vector2(c.X, c.Z);
            boundsRadius = 0.5f * Tile * Mathf.Sqrt(Site.Width * Site.Width + Site.Depth * Site.Depth) + BoundsMargin;
        }

        bool InBounds(Vector3 p) => new Vector2(p.X - boundsCenter.X, p.Z - boundsCenter.Y).LengthSquared() < boundsRadius * boundsRadius;

        /// <summary>One frame of the lot: the roof off while the player is inside, doors that swing open for anyone close (the
        /// player and the door openers, positions this frame), gates that swing, lamps at night. A lot nobody is near, with
        /// its doors and gates at rest and the night and its floors as they were, does nothing but a distance test.</summary>
        public void Step(float dt, GameWorld w, bool night, List<Vector3> openers)
        {
            var player = w.Player;
            var pp = player.GlobalPosition;
            bool playerNear = InBounds(pp);
            // inside a room? (hide the roof and the floors above)
            if (playerNear || interior)
            {
                bool nowInside = false; int lvl = 0;
                if (!Editing && w.Mode == GameMode.Play && player.Riding == null)
                {
                    int at = LevelAt(pp);
                    if (at >= 0) { nowInside = true; lvl = at; }
                }
                if (nowInside != interior || (nowInside && lvl != insideLevel)) { interior = nowInside; insideLevel = lvl; ApplyView(); }
            }

            // doors swing open for anyone close (the player, villagers, horses); in a headless game nobody sees them
            if (doors.Count > 0 && !DoorOpeners.Headless)
            {
                nearOpeners.Clear();
                foreach (var o in openers)
                    if (InBounds(o)) nearOpeners.Add(toLocal * o);
                if (playerNear || nearOpeners.Count > 0 || doorsMoving)
                {
                    doorsMoving = false;
                    bool open = false;
                    var lp = toLocal * pp;
                    float k = 1f - Mathf.Exp(-dt * 6f);
                    for (int i = 0; i < doors.Count; i++)
                    {
                        var (h, leaf, ang) = doors[i];
                        bool near = (playerNear && lp.DistanceTo(leaf.Center) < DoorReach) || NearOpener(leaf.Center);
                        float target = near ? DoorOpen : 0f;
                        // (the rooms show from the frame a door starts to open until it is shut again)
                        if (near || ang != 0f) open = true;
                        if (ang == target) continue;
                        ang = Mathf.Lerp(ang, target, k);
                        // (settled: the last step to the end, so a door at rest is not written again)
                        if (Mathf.Abs(ang - target) < 0.0005f) ang = target;
                        else doorsMoving = true;
                        h.Transform = leaf.Hinge * new Transform3D(new Basis(Vector3.Up, ang * leaf.OpenSign), Vector3.Zero);
                        doors[i] = (h, leaf, ang);
                    }
                    if (open != ajar) { ajar = open; ShowRooms(); }
                }
            }
            foreach (var g in gates)
            {
                float want = Model.Fences.TryGetValue(g.Edge, out var f) && f.Open ? BuildingMesher.GateSwing : 0f;
                if (Mathf.Abs(g.Angle - want) < 0.001f) continue;
                g.Angle = Mathf.Abs(g.Angle - want) < 0.01f ? want : Mathf.Lerp(g.Angle, want, 1f - Mathf.Exp(-dt * 7f));
                g.Apply();
            }
            // lights at night (on the floors shown); only when the night or the floors shown changed
            if (night != lightsNight || lightsDirty)
            {
                lightsNight = night;
                lightsDirty = false;
                foreach (var (light, level) in lights)
                {
                    bool on = night && levelNodes[level].Visible;
                    if (light.Visible != on) light.Visible = on;
                }
            }
        }

        static bool NearOpener(Vector3 localDoor)
        {
            foreach (var o in nearOpeners)
                if (o.DistanceTo(localDoor) < OpenerReach) return true;
            return false;
        }

        // ---- gates

        public IReadOnlyList<GateSpot> Gates => gates;

        void ClearGates()
        {
            foreach (var g in gates) { GameWorld.Current?.Interactables.Remove(g); g.Hinge.QueueFree(); }
            gates.Clear();
        }

        public override void _ExitTree() { ClearGates(); Ladders.RemoveOf(this); Seats.RemoveOf(this); }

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
        Vector3 SignLocal => new(Site.Width * Tile * 0.5f - 2.6f, 0, -0.75f);

        // The sign: a framed board on a post (the post behind it, so nothing crosses the lettering) with the lot's name
        // painted on it, sized to fit, and while the lot is empty its size under the name and a red plank hanging below
        // that says it is free.
        const float BoardY = 1.42f, BoardH = 0.46f, TextZ = -0.052f;
        const int TitlePx = 96, SmallPx = 50;
        const float LetterSize = 0.0018f;
        // How far things are drawn that would be under a pixel beyond: at 1080p with the camera's 60 degrees a pixel is
        // 2 tan(30°) / 1080 = 1.07 mm per metre away. A line of the name is TitlePx * LetterSize = 0.17 m high (a pixel at
        // 162 m), the small lettering 0.09 m (84 m), a door leaf 0.98 m wide (917 m); twice that for the lettering and a
        // fifth more for the leaves, so not even its smudge goes.
        const float PxPerMetre = 1080f / 1.1547f;
        const float TitleRange = 2f * TitlePx * LetterSize * PxPerMetre, SmallRange = 2f * SmallPx * LetterSize * PxPerMetre;
        const float DoorRange = 1.2f * (DoorW - 0.02f) * PxPerMetre;
        static readonly Color Ink = Palette.Hex("#3a2213"), InkSoft = Palette.Hex("#6b4a30"), Cream = Palette.Hex("#fbefd5"), RiderRed = Palette.Hex("#c4513a");
        Label3D titleLabel, sizeLabel, riderLabel;
        MeshInstance3D rider;

        static Font signFont, riderFont;

        /// <summary>A bold serif for the lettering (the first of these system fonts there is, else the default font).</summary>
        static Font SignFont => signFont ??= new SystemFont
        {
            FontNames = new[] { "Georgia", "C059", "Century Schoolbook L", "DejaVu Serif", "Liberation Serif", "FreeSerif", "serif" },
            FontWeight = 700, MultichannelSignedDistanceField = true, MsdfPixelRange = 12, AllowSystemFallback = true,
        };

        /// <summary>The same face spaced out for the small capitals on the plank.</summary>
        static Font RiderFont => riderFont ??= new FontVariation { BaseFont = SignFont, SpacingGlyph = 6 };

        Label3D Lettering(Font font, int px, Color c) => new()
        {
            VisibilityRangeEnd = px > SmallPx ? TitleRange : SmallRange,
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
            signMesh = b.ToInstance("Sign");
            signMesh.Position = SignLocal;
            AddChild(signMesh);

            // the plank for an empty lot, on two little iron hooks under the board
            var r = new MeshBuilder();
            float hang = BoardY - BoardH * 0.5f - 0.05f;
            foreach (float x in new[] { -0.3f, 0.3f })
                r.Cylinder(new Vector3(x, hang + 0.02f, -0.005f), new Vector3(x, hang - 0.11f, -0.005f), 0.012f, 0.012f, Palette.Hex("#4a4038"), 5);
            r.RoundBox(new Vector3(0, hang - 0.22f, -0.005f), new Vector3(0.84f, 0.22f, 0.04f), 0.03f, RiderRed);
            rider = r.ToInstance("SignRider");
            rider.Position = SignLocal;
            AddChild(rider);

            titleLabel = Lettering(SignFont, titlePx, Ink);
            titleLabel.Text = Site.Name;
            titleLabel.Width = maxText / LetterSize;
            titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            titleLabel.LineSpacing = -14;
            AddChild(titleLabel);
            sizeLabel = Lettering(SignFont, SmallPx, InkSoft);
            sizeLabel.Text = Loc.F("{0} × {1} tiles", Site.Width, Site.Depth);
            sizeLabel.Position = SignLocal + new Vector3(0, BoardY - 0.135f, TextZ);
            AddChild(sizeLabel);
            riderLabel = Lettering(RiderFont, SmallPx, Cream);
            riderLabel.Text = Loc.T("FREE PLOT");
            riderLabel.Position = SignLocal + new Vector3(0, hang - 0.22f, -0.03f);
            AddChild(riderLabel);
            UpdateSign();
        }

        void UpdateSign()
        {
            if (titleLabel == null) return;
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
            AddChild(b.ToInstance("Stakes"));
            // the build grid (shown in build mode)
            grid = new MeshInstance3D { Name = "Grid", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(grid);
            RefreshGrid();
        }

        int gridLevel;

        /// <summary>Moves the grid to a level's floor height.</summary>
        public void SetGridLevel(int level)
        {
            gridLevel = Math.Clamp(level, 0, LotModel.MaxLevels - 1);
            RefreshGrid();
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
        public string InteractPrompt => Busy is string who ? Loc.F("{0} is building on {1}", who, Site.Name) : Model.IsEmpty ? Loc.F("Build on {0}", Site.Name) : Loc.F("Build: {0}", Site.Name);
        public void Interact(PlayerCharacter p)
        {
            if (Busy is string who) { GameWorld.Current.Toast(Loc.F("{0} is building on {1} right now", who, Site.Name)); return; }
            GameWorld.Current.Feature<LotsFeature>()?.EnterBuild(this);
        }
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
        public bool CanInteract(PlayerCharacter p) => !Lot.Editing;
        public bool WhileRiding => true;
        public void Interact(PlayerCharacter p) => Lot.SetGate(Edge, null, p.Riding?.GlobalPosition ?? p.GlobalPosition);
    }
}
