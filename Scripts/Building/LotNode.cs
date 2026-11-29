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
        readonly List<(MeshInstance3D Walls, MeshInstance3D Cut, MeshInstance3D Floor, MeshInstance3D Props, MeshInstance3D Roof)> levelMeshes = new();
        readonly List<StaticBody3D> bodies = new();
        readonly List<(Node3D Hinge, DoorLeaf Leaf, float Angle)> doors = new();
        readonly List<(OmniLight3D Light, int Level)> lights = new();
        MeshInstance3D grid, signMesh;
        Label3D signLabel;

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
                var w = new MeshInstance3D { Name = "Walls" };
                var c = new MeshInstance3D { Name = "WallsCut", Visible = false };
                var f = new MeshInstance3D { Name = "Floor" };
                var p = new MeshInstance3D { Name = "Props" };
                var r = new MeshInstance3D { Name = "Roof" };
                foreach (var mi in new[] { w, c, f, p, r }) n.AddChild(mi);
                levelMeshes.Add((w, c, f, p, r));
            }
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var b = new StaticBody3D { Name = "Body" + l, CollisionLayer = Terrain.LayerBuilding, CollisionMask = 0 };
                AddChild(b);
                bodies.Add(b);
            }
            BuildSign();
            BuildStakes();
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

        public void Rebuild()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            BuildingMeshes meshes;
            try { meshes = BuildingMesher.Build(Model); }
            catch (Exception e) { GD.PrintErr($"[lot] {Site.Id}: mesher failed: {e}"); return; }
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var lm = meshes.Levels[l];
                var (w, c, f, p, r) = levelMeshes[l];
                w.Mesh = lm.Walls; c.Mesh = lm.WallsCut; f.Mesh = lm.Floor; p.Mesh = lm.Props; r.Mesh = lm.Roof;
            }
            // collision
            foreach (var body in bodies)
                foreach (var ch in body.GetChildren()) { body.RemoveChild(ch); ch.QueueFree(); }
            foreach (var s in meshes.Boxes)
            {
                var cs = new CollisionShape3D { Shape = new BoxShape3D { Size = s.Size }, Transform = new Transform3D(s.Basis, s.Center) };
                bodies[Math.Clamp(s.Level, 0, bodies.Count - 1)].AddChild(cs);
            }
            // props could be on their own layer; one body is enough (the camera ignores nothing small anyway)
            // doors
            foreach (var d in doors) d.Hinge.QueueFree();
            doors.Clear();
            foreach (var d in meshes.Doors)
            {
                var hinge = new Node3D { Transform = d.Hinge, Name = "Door" };
                hinge.AddChild(new MeshInstance3D { Mesh = d.Mesh });
                levelNodes[d.Level].AddChild(hinge);
                doors.Add((hinge, d, 0f));
            }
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
            ApplyView();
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
                var (w, c, f, p, r) = levelMeshes[l];
                bool cutNow = Editing && Cutaway && l == ViewLevel;
                w.Visible = !cutNow;
                c.Visible = cutNow;
                bool roofHere = Editing ? ShowRoof && l >= Model.TopLevel : !inside;
                // in build mode the roofs of lower levels show when looking at upper levels
                if (Editing && ShowRoof) roofHere = true;
                if (Editing && !ShowRoof) roofHere = l < ViewLevel;
                r.Visible = roofHere && (!inside || l < insideLevel);
            }
            if (grid != null) grid.Visible = Editing;
        }

        int insideLevel;

        // ---- per frame

        public override void _Process(double delta)
        {
            var w = GameWorld.Current;
            if (w == null) return;
            var player = w.Player;
            float dt = (float)delta;
            // inside a room? (hide the roof and the floors above)
            bool nowInside = false; int lvl = 0;
            if (!Editing && w.Mode == GameMode.Play && player.Riding == null)
            {
                var lp = WorldToLocal(player.GlobalPosition);
                int tx = (int)Mathf.Floor(lp.X / Tile), tz = (int)Mathf.Floor(lp.Z / Tile);
                if (Model.InBounds(tx, tz))
                    for (int l = LotModel.MaxLevels - 1; l >= 0; l--)
                        if (Model.RoomAt(l, tx, tz) != 0 && lp.Y >= FloorY(l) - 0.6f) { nowInside = true; lvl = l; break; }
            }
            if (nowInside != interior || (nowInside && lvl != insideLevel)) { interior = nowInside; insideLevel = lvl; ApplyView(); }

            // doors swing open for anyone close (the player, villagers, horses)
            if (doors.Count > 0)
            {
                var lp = WorldToLocal(player.GlobalPosition);
                for (int i = 0; i < doors.Count; i++)
                {
                    var (h, leaf, ang) = doors[i];
                    bool near = lp.DistanceTo(leaf.Center) < 2.2f || NearCreature(leaf.Center);
                    float target = near ? 1.65f : 0f;
                    ang = Mathf.Lerp(ang, target, 1f - Mathf.Exp(-dt * 6f));
                    h.Transform = leaf.Hinge * new Transform3D(new Basis(Vector3.Up, ang * leaf.OpenSign), Vector3.Zero);
                    doors[i] = (h, leaf, ang);
                }
            }
            // lights at night
            bool night = w.Time.Night > 0.35f;
            foreach (var (light, level) in lights)
                light.Visible = night && levelNodes[level].Visible;
        }

        bool NearCreature(Vector3 localDoor)
        {
            foreach (var n in GetTree().GetNodesInGroup("door_openers"))
                if (n is Node3D c && WorldToLocal(c.GlobalPosition).DistanceTo(localDoor) < 2.0f) return true;
            return false;
        }

        // ---- the sign and the stakes

        // at the front, a little left of the middle (where you walk up to the lot)
        Vector3 SignLocal => new(Site.Width * Tile * 0.5f - 2.6f, 0, -0.75f);

        void BuildSign()
        {
            var b = new MeshBuilder();
            b.Cylinder(new Vector3(0, 0, 0), new Vector3(0, 1.5f, 0), 0.07f, 0.06f, Palette.WoodDark, 8);
            b.RoundBox(new Vector3(0, 1.35f, -0.02f), new Vector3(1.1f, 0.5f, 0.08f), 0.06f, Palette.WoodLight);
            b.RoundBox(new Vector3(0, 1.35f, 0.0f), new Vector3(1.18f, 0.58f, 0.05f), 0.08f, Palette.Wood);
            b.Sphere(new Vector3(0, 1.62f, 0), 0.08f, Palette.Hex("#d9553f"), 5, 8);
            signMesh = b.ToInstance("Sign");
            signMesh.Position = SignLocal;
            AddChild(signMesh);
            signLabel = new Label3D
            {
                Text = Site.Name, PixelSize = 0.0045f, FontSize = 44, OutlineSize = 10, Modulate = Palette.Hex("#4a2f20"),
                OutlineModulate = Palette.Hex("#f6e7c8"), Position = SignLocal + new Vector3(0, 1.36f, -0.08f), RotationDegrees = new Vector3(0, 180, 0),
                Width = 260, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, DoubleSided = true,
            };
            AddChild(signLabel);
        }

        void UpdateSign()
        {
            if (signLabel != null) signLabel.Text = Site.Name + (Model.IsEmpty ? "\n(empty lot)" : "");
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
            var g = new MeshBuilder(Mat.Overlay(0.55f));
            var lineC = new Color(1f, 1f, 0.95f);
            for (int x = 0; x <= Site.Width; x++) g.Box(new Vector3(x * Tile, 0.05f, d * 0.5f), new Vector3(0.04f, 0.02f, d), lineC);
            for (int z = 0; z <= Site.Depth; z++) g.Box(new Vector3(w * 0.5f, 0.05f, z * Tile), new Vector3(w, 0.02f, 0.04f), lineC);
            grid = g.ToInstance("Grid", shadows: false);
            grid.Visible = false;
            AddChild(grid);
        }

        /// <summary>Moves the grid to a level's floor height.</summary>
        public void SetGridLevel(int level)
        {
            if (grid != null) grid.Position = new Vector3(0, level == 0 ? Foundation - 0.02f : FloorY(level), 0);
        }

        // ---- interaction

        public Vector3 InteractPoint => LocalToWorld(SignLocal);
        public float InteractRadius => 2.8f;
        public string InteractPrompt => Model.IsEmpty ? $"Build on {Site.Name}" : $"Build: {Site.Name}";
        public void Interact(PlayerCharacter p) => GameWorld.Current.Feature<LotsFeature>()?.EnterBuild(this);
    }
}
