// Draws the world plan (WorldPlan.cs): the props (merged into one mesh per chunk and draw distance, so a whole yard of
// crates is a couple of draw calls and far chunks are culled), the fence / hedge / wall runs and the field crops
// (MultiMeshes), collision for what you would bump into (physics-server boxes, no nodes), night lights for campfires and
// lanterns, and the set pieces: the windmill (its sails turn), the shepherd's hut, the lake dock with a bobbing rowboat,
// and bunting over the plaza.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("decor", 22)]
    public sealed partial class WorldDecor : Node3D, IGameFeature
    {
        GameWorld world;
        WorldPlan plan;
        StaticShapes shapes;
        readonly Instancer inst = new();
        readonly List<OmniLight3D> lights = new();
        /// <summary>Lights of props a plot covers (they stay off).</summary>
        readonly HashSet<OmniLight3D> darkLights = new();
        bool lit;
        Node3D sails, boat;
        Vector3 boatRest;
        readonly List<(Node3D Node, Vector3 RestAt, float Yaw, float Phase)> boats = new();
        readonly List<Node3D> beams = new();
        float time;
        public int CropCount { get; private set; }
        public int PropCount { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            plan = WorldPlan.Get(w.HF);
            shapes = new StaticShapes(GetWorld3D());
            Props();
            Segments();
            Crops();
            Windmill();
            ShepherdHut();
            Barn();
            Dock();
            DuckPond();
            foreach (var t in WorldLayout.Towns) Bunting(t.Center, t.PlazaRadius - 0.1f, t.Authored ? 0 : t.Seed);
            foreach (var site in WorldLayout.Sites)
            {
                if (site.Kind == "harbour") Harbour(site);
                if (site.Kind == "lighthouse") Lighthouse(site);
            }
            int nodes = inst.Build(this, "decor_");
            Events.On(Events.GroundChanged, o => { if (o is GroundChange ch) OnGroundChanged(ch); });
            GD.Print($"[decor] {PropCount} props, {plan.Segments.Count} fence pieces, {CropCount} crops, {shapes.Count} shapes, {lights.Count} lights, {nodes} multimeshes in {sw.ElapsedMilliseconds} ms");
        }

        public override void _ExitTree() => shapes?.Free();

        // ------------------------------------------------------------------ props

        /// <summary>Collision boxes (size, centre offset in the prop's frame) of the props you would bump into.</summary>
        static readonly Dictionary<string, (Vector3 Size, Vector3 Off)> Solid = new()
        {
            ["barrel"] = (new(0.78f, 1f, 0.78f), Vector3.Zero),
            ["barrel_group"] = (new(1.8f, 1.8f, 0.85f), Vector3.Zero),
            ["crate"] = (new(0.78f, 0.78f, 0.78f), Vector3.Zero),
            ["crate_stack"] = (new(1.4f, 1.4f, 0.75f), Vector3.Zero),
            ["sacks"] = (new(0.9f, 0.6f, 0.8f), Vector3.Zero),
            ["cart"] = (new(2.6f, 1.0f, 1.3f), new(-0.2f, 0, 0)),
            ["woodpile"] = (new(1.0f, 0.85f, 1.1f), Vector3.Zero),
            ["haystack"] = (new(1.3f, 1.6f, 1.3f), Vector3.Zero),
            ["hay_bale"] = (new(1.0f, 0.72f, 0.66f), Vector3.Zero),
            ["chopping_block"] = (new(0.6f, 0.45f, 0.6f), Vector3.Zero),
            ["wheelbarrow"] = (new(0.75f, 0.65f, 1.4f), Vector3.Zero),
            ["chicken_coop"] = (new(1.5f, 1.5f, 1.0f), new(-0.35f, 0, 0)),
            ["planter_box"] = (new(1.3f, 0.45f, 0.5f), Vector3.Zero),
            ["flower_pot"] = (new(0.5f, 0.45f, 0.5f), Vector3.Zero),
            ["tent"] = (new(2.2f, 0.9f, 0.75f), new(0, 0, -0.55f)),
            ["market_stall"] = (new(2.7f, 1.0f, 0.8f), new(0, 0, -0.2f)),
            ["beehive"] = (new(0.6f, 0.95f, 0.6f), Vector3.Zero),
            ["trough"] = (new(2.3f, 0.6f, 0.6f), Vector3.Zero),
            ["picnic_table"] = (new(2.3f, 0.75f, 1.4f), Vector3.Zero),
            ["bench"] = (new(2.3f, 0.5f, 0.5f), Vector3.Zero),
            ["log_bench"] = (new(2.2f, 0.6f, 0.45f), Vector3.Zero),
            ["notice_board"] = (new(1.9f, 2.0f, 0.2f), Vector3.Zero),
            ["shrine"] = (new(0.6f, 1.8f, 0.6f), Vector3.Zero),
            ["milestone"] = (new(0.42f, 0.65f, 0.28f), Vector3.Zero),
            ["pumpkin_pile"] = (new(0.9f, 0.6f, 0.9f), Vector3.Zero),
            ["scarecrow"] = (new(0.25f, 1.7f, 0.25f), Vector3.Zero),
            ["rowboat"] = (new(1.25f, 0.55f, 2.8f), Vector3.Zero),
            ["camp_tent"] = (new(2.1f, 1.4f, 2.5f), Vector3.Zero),
            ["washtub"] = (new(0.8f, 0.55f, 0.8f), Vector3.Zero),
            ["lantern_stand"] = (new(0.3f, 1.6f, 0.3f), Vector3.Zero),
            ["pig_sty"] = (new(2.65f, 1.45f, 2.15f), Vector3.Zero),
            ["feed_trough"] = (new(0.5f, 0.4f, 1.3f), Vector3.Zero),
        };

        /// <summary>How far a prop is drawn: small things fade first (their chunks are smaller too).</summary>
        /// <summary>Two classes per 64 m chunk (every surface material is a draw call per chunk, so few, big chunks win): small
        /// things are drawn nearer and cast no shadow, big ones farther, with shadows.</summary>
        static bool Small(string id) => id is "flower_pot" or "basket" or "fishing_gear" or "milestone" or "stool" or "chopping_block" or "washtub"
            or "flowerbed" or "crate" or "barrel" or "sacks" or "planter_box" or "pumpkin_pile" or "wheelbarrow" or "beehive" or "lantern_stand" or "fence"
            or "feed_trough" or "mud_wallow";

        const float PropChunk = 64f;
        /// <summary>Props on a player's plot (or this close to it) are left out.</summary>
        const float PropClear = 0.4f;
        readonly Dictionary<(int, int, bool), List<PlanProp>> propChunks = new();
        readonly Dictionary<(int, int, bool), MeshInstance3D> propNodes = new();

        void Props()
        {
            foreach (var p in plan.Props)
            {
                var key = ((int)Mathf.Floor((p.X + WorldLayout.HalfSize) / PropChunk), (int)Mathf.Floor((p.Z + WorldLayout.HalfSize) / PropChunk), Small(p.Id));
                if (!propChunks.TryGetValue(key, out var list)) propChunks[key] = list = new List<PlanProp>();
                list.Add(p);
                PropCount++;
                var xf = PropXf(p);
                if (Solid.TryGetValue(p.Id, out var sol))
                {
                    var size = sol.Size * p.Scale;
                    var center = xf * (sol.Off + new Vector3(0, sol.Size.Y * 0.5f, 0));
                    shapes.Box(new Transform3D(new Basis(Vector3.Up, p.Yaw), center), size);
                }
                var light = PropMeshes.Light(p.Id);
                if (light != null) AddLight(xf * light.Offset, light);
            }
            foreach (var key in propChunks.Keys) BuildPropChunk(key);
        }

        Transform3D PropXf(PlanProp p) =>
            new(new Basis(Vector3.Up, p.Yaw).Scaled(Vector3.One * p.Scale), new Vector3(p.X, world.HF.Height(p.X, p.Z) + p.Lift - 0.02f, p.Z));

        /// <summary>(Re)builds one chunk's merged prop mesh from the plan, standing on the ground as it is now.</summary>
        void BuildPropChunk((int, int, bool) key)
        {
            var b = new MeshBuilder();
            int count = 0;
            foreach (var p in propChunks[key])
            {
                if (Plots.Covers(new P2(p.X, p.Z), PropClear)) continue;
                using (b.PushXf(PropXf(p))) PropMeshes.Build(b, p.Id, p.Color, p.Seed);
                count++;
            }
            if (propNodes.Remove(key, out var old)) old.QueueFree();
            if (count == 0) return;
            bool small = key.Item3;
            var mi = b.ToInstance($"props_{(small ? "small" : "big")}_{key.Item1}_{key.Item2}", shadows: !small);
            float r = small ? 110f : 180f;
            mi.VisibilityRangeEnd = r; mi.VisibilityRangeEndMargin = r * 0.1f;
            AddChild(mi);
            propNodes[key] = mi;
        }

        /// <summary>A player's plot came or went: the props, fences, crops, their collision and lights follow the ground,
        /// and what is on the plot goes.</summary>
        void OnGroundChanged(GroundChange ch)
        {
            foreach (var key in propChunks.Keys)
            {
                float x0 = key.Item1 * PropChunk - WorldLayout.HalfSize, z0 = key.Item2 * PropChunk - WorldLayout.HalfSize;
                if (ch.Overlaps(x0, z0, x0 + PropChunk, z0 + PropChunk)) BuildPropChunk(key);
            }
            inst.Adjust(ch, PropClear);
            shapes.Adjust(ch, PropClear);
            foreach (var l in lights)
            {
                var at = l.Position;
                if (!ch.Contains(at.X, at.Z)) continue;
                l.Position = at + Vector3.Up * ch.Delta(at.X, at.Z);
                if (ch.Cleared(at.X, at.Z, PropClear)) darkLights.Add(l); else darkLights.Remove(l);
                l.Visible = lit && !darkLights.Contains(l);
            }
        }

        void AddLight(Vector3 at, PropMeshes.PropLight light)
        {
            var l = new OmniLight3D { Position = at, LightColor = light.Color, LightEnergy = light.Energy * 1.2f, OmniRange = light.Range * 1.4f, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 90f, DistanceFadeLength = 30f };
            AddChild(l);
            lights.Add(l);
        }

        // ------------------------------------------------------------------ fence, hedge and wall runs

        void Segments()
        {
            var kinds = new Dictionary<LineKind, InstKind[]>
            {
                [LineKind.Fence] = new[] { new InstKind { Id = "fence", Mesh = NatureMeshes.FenceRun(), VisibleTo = 220f, Chunk = 128f, Shadow = false } },
                [LineKind.Hedge] = new[] { new InstKind { Id = "hedge0", Mesh = NatureMeshes.HedgeRun(1), VisibleTo = 280f, Chunk = 128f }, new InstKind { Id = "hedge1", Mesh = NatureMeshes.HedgeRun(2), VisibleTo = 280f, Chunk = 128f } },
                [LineKind.Wall] = new[] { new InstKind { Id = "stone_wall0", Mesh = NatureMeshes.WallRun(1), VisibleTo = 240f, Chunk = 128f }, new InstKind { Id = "stone_wall1", Mesh = NatureMeshes.WallRun(2), VisibleTo = 240f, Chunk = 128f } },
            };
            var size = new Dictionary<LineKind, Vector3> { [LineKind.Fence] = new(1.5f, 1.0f, 0.18f), [LineKind.Hedge] = new(1.5f, 1.2f, 0.8f), [LineKind.Wall] = new(1.5f, 0.85f, 0.55f) };
            int idx = 0;
            foreach (var s in plan.Segments)
            {
                var dir = new Vector3(Mathf.Cos(s.Yaw), 0, -Mathf.Sin(s.Yaw));
                float h0 = world.HF.Height(s.X - dir.X * 0.75f, s.Z - dir.Z * 0.75f), h1 = world.HF.Height(s.X + dir.X * 0.75f, s.Z + dir.Z * 0.75f);
                float hc = Mathf.Min(world.HF.Height(s.X, s.Z), (h0 + h1) * 0.5f);
                var xAxis = new Vector3(dir.X * 1.5f, h1 - h0, dir.Z * 1.5f).Normalized();
                var zAxis = xAxis.Cross(Vector3.Up).Normalized();
                var yAxis = zAxis.Cross(xAxis).Normalized();
                var basis = new Basis(xAxis, yAxis, zAxis);
                var origin = new Vector3(s.X, hc - 0.04f, s.Z);
                var arr = kinds[s.Kind];
                inst.Add(arr[((idx++ * 7 + (int)(s.X * 3)) & 0x7fffffff) % arr.Length], new Transform3D(basis, origin));
                var sz = size[s.Kind];
                shapes.Box(new Transform3D(new Basis(Vector3.Up, s.Yaw), origin + new Vector3(0, sz.Y * 0.5f, 0)), sz);
            }
        }

        // ------------------------------------------------------------------ crops

        void Crops()
        {
            var rnd = new Random(WorldGen.Seed + 505);
            // low crops cast no shadow (it hardly shows, and there are thousands); bean poles do
            InstKind K(string id, Mesh m, float range = 200f, bool shadow = false) => new() { Id = id, Mesh = m, VisibleTo = range, Chunk = 64f, Shadow = shadow };
            // grain: a detailed clump close by, a simple tuft far away (the field's painted ground does the rest)
            InstKind Near(string id, Mesh m) => new() { Id = id, Mesh = m, VisibleTo = 110f, Chunk = 64f, Shadow = false };
            InstKind Far(string id, Mesh m) => new() { Id = id, Mesh = m, VisibleTo = 380f, Chunk = 128f, Shadow = false };
            var wheatFar = Far("wheat_far", NatureMeshes.GrainFar(NatureMeshes.Wheat));
            var barleyFar = Far("barley_far", NatureMeshes.GrainFar(Palette.Hex("#d8cf7a")));
            var wheat = new[] { Near("wheat", NatureMeshes.WheatClump(1, NatureMeshes.Wheat)) };
            var barley = new[] { Near("barley", NatureMeshes.WheatClump(3, Palette.Hex("#d8cf7a"))) };
            var cabbage = new[] { K("cabbage", NatureMeshes.CabbagePlant(1), 160f) };
            var pumpkin = new[] { K("pumpkin0", NatureMeshes.PumpkinPlant(1), 180f), K("pumpkin1", NatureMeshes.PumpkinPlant(2), 180f) };
            var lavender = new[] { K("lavender", NatureMeshes.LavenderBush(1), 220f) };
            var beans = new[] { K("beans", NatureMeshes.BeanPoles(1), 220f, true) };
            var lettuce = new[] { K("lettuce", NatureMeshes.Lettuce(1), 160f, false) };
            foreach (var f in WorldLayout.Fields)
            {
                float rowGap = f.Crop switch { "wheat" or "barley" => 0.95f, "pumpkin" => 1.6f, "beans" => 1.5f, "lavender" => 1.1f, _ => 1.0f };
                float step = f.Crop switch { "wheat" or "barley" => 0.8f, "pumpkin" => 1.3f, "beans" => 1.3f, "lavender" => 0.85f, "cabbage" => 0.7f, _ => 0.7f };
                int row = 0;
                for (float lz = -f.D * 0.5f + rowGap * 0.5f; lz < f.D * 0.5f; lz += rowGap, row++)
                {
                    InstKind[] set = f.Crop switch
                    {
                        "wheat" => wheat, "barley" => barley, "cabbage" => cabbage, "pumpkin" => pumpkin, "lavender" => lavender, "beans" => beans,
                        _ => (row / 2 % 3) switch { 0 => cabbage, 1 => lettuce, _ => pumpkin },
                    };
                    // a few wheat rows leave a tractor-less track: every 9th row is a path
                    if ((f.Crop == "wheat" || f.Crop == "barley") && row % 9 == 4) continue;
                    for (float lx = -f.W * 0.5f + step * 0.5f; lx < f.W * 0.5f; lx += step)
                    {
                        var jitter = new P2(((float)rnd.NextDouble() - 0.5f) * step * 0.4f, ((float)rnd.NextDouble() - 0.5f) * rowGap * 0.25f);
                        var w = WorldLayout.FieldWorld(new P2(lx, lz) + jitter, f);
                        if (plan.Blocks(w.X, w.Z, 0.6f, fields: false)) continue;
                        if (!float.IsNaN(world.HF.WaterAt(w.X, w.Z))) continue;
                        float y = world.HF.Height(w.X, w.Z);
                        float s = 0.85f + (float)rnd.NextDouble() * 0.3f;
                        float yaw = f.Crop is "beans" ? Mathf.DegToRad(f.YawDeg) + (float)rnd.NextDouble() * 0.4f : (float)rnd.NextDouble() * Mathf.Tau;
                        var xf = Instancer.Stand(w.X, y, w.Z, yaw, s);
                        inst.Add(set[rnd.Next(set.Length)], xf);
                        if (f.Crop == "wheat") inst.Add(wheatFar, xf);
                        else if (f.Crop == "barley") inst.Add(barleyFar, xf);
                        CropCount++;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ the windmill

        void Windmill()
        {
            var site = WorldLayout.FindSite("windmill");
            var c = site.Center;
            float y0 = world.HF.Height(c.X, c.Z);
            float yawDeg = WorldPlan.YawToward(c, new P2(0, 0));
            var root = new Node3D { Name = "Windmill", Position = new Vector3(c.X, y0, c.Z), RotationDegrees = new Vector3(0, yawDeg, 0) };
            AddChild(root);
            var b = new MeshBuilder();
            var plaster = Palette.Hex("#f4ead6");
            // a stone foot, a tapered white tower, a thatched cap
            b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
            b.Cylinder(new Vector3(0, -0.6f, 0), new Vector3(0, 0.5f, 0), 3.0f, 2.9f, Palette.Stone, 14);
            b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
            b.Cylinder(new Vector3(0, 0.5f, 0), new Vector3(0, 8.2f, 0), 2.65f, 1.95f, plaster, 14, false, true);
            b.Use(Mat.Pattern("thatch")); b.UvScale = ProcTex.Metres("thatch") * 0.6f;
            b.Cylinder(new Vector3(0, 8.0f, 0), new Vector3(0, 10.6f, 0), 2.45f, 0.35f, Palette.Straw.Darkened(0.05f), 14);
            b.Use(Mat.Toon); b.UvScale = 1f;
            b.Sphere(new Vector3(0, 10.7f, 0), 0.38f, Palette.Straw.Darkened(0.15f), 6, 10);
            b.Cylinder(new Vector3(0, 7.9f, 0), new Vector3(0, 8.15f, 0), 2.1f, 2.1f, Palette.WoodDark, 14);
            // a door, windows, a lantern by the door
            b.RoundBox(new Vector3(0, 1.45f, -2.75f), new Vector3(1.25f, 2.1f, 0.42f), 0.05f, Palette.WoodDark, 2);
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Box(new Vector3(0, 1.4f, -2.97f), new Vector3(0.95f, 1.85f, 0.06f), Palette.Wood);
            b.Use(Mat.Toon); b.UvScale = 1f;
            b.Sphere(new Vector3(0.3f, 1.3f, -3.02f), 0.05f, Palette.Gold, 4, 6);
            b.Box(new Vector3(0.95f, 2.45f, -2.75f), new Vector3(0.06f, 0.06f, 0.5f), Palette.Iron);
            b.Box(new Vector3(0.95f, 2.25f, -3.0f), new Vector3(0.22f, 0.04f, 0.22f), Palette.Iron);
            b.Use(Mat.NightGlow);
            b.Box(new Vector3(0.95f, 2.1f, -3.0f), new Vector3(0.16f, 0.24f, 0.16f), Palette.Glass);
            b.Use(Mat.Toon);
            b.Box(new Vector3(0.95f, 1.97f, -3.0f), new Vector3(0.2f, 0.04f, 0.2f), Palette.Iron);
            foreach (var (wy, wa) in new[] { (4.4f, 0f), (6.4f, 0.7f), (5.2f, 2.6f), (3.6f, -2.2f) })
            {
                float r = 2.65f - (wy - 0.5f) / 7.7f * 0.7f;
                var p = new Vector3(Mathf.Sin(wa) * -r, wy, Mathf.Cos(wa) * -r);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, wa), p)))
                {
                    b.RoundBox(Vector3.Zero, new Vector3(0.7f, 0.9f, 0.16f), 0.05f, Palette.WoodDark, 2);
                    b.Use(Mat.NightGlow);
                    b.Box(new Vector3(0, 0, -0.05f), new Vector3(0.5f, 0.68f, 0.1f), Palette.Glass);
                    b.Use(Mat.Toon);
                    b.Box(new Vector3(0, 0, -0.11f), new Vector3(0.06f, 0.7f, 0.04f), Palette.WoodDark);
                }
            }
            // the axle housing toward the sails
            b.Cylinder(new Vector3(0, 8.9f, -1.6f), new Vector3(0, 8.9f, -2.75f), 0.32f, 0.28f, Palette.WoodDark, 10);
            root.AddChild(b.ToInstance("WindmillMesh"));
            shapes.Cylinder(c.X, y0 - 0.5f, c.Z, 2.9f, 9f);
            // the lantern by the door
            AddLight(root.Transform * new Vector3(0.95f, 2.1f, -3.3f), new PropMeshes.PropLight(Vector3.Zero, new Color(1f, 0.75f, 0.45f), 1.4f, 6f));

            // the sails: four lattice arms with cloth, turning on the axle
            sails = new Node3D { Name = "Sails", Position = new Vector3(0, 8.9f, -2.85f) };
            root.AddChild(sails);
            var sb = new MeshBuilder();
            var cloth = Palette.Hex("#f6efe0");
            sb.Cylinder(new Vector3(0, 0, 0.1f), new Vector3(0, 0, -0.35f), 0.38f, 0.32f, Palette.WoodDark, 10);
            sb.Sphere(new Vector3(0, 0, -0.38f), 0.2f, Palette.Gold, 6, 8);
            for (int i = 0; i < 4; i++)
            {
                using (sb.PushXf(new Transform3D(new Basis(Vector3.Back, i * Mathf.Pi * 0.5f), Vector3.Zero)))
                {
                    sb.Beam(new Vector3(0, 0.2f, -0.2f), new Vector3(0, 6.6f, -0.2f), 0.18f, 0.14f, Palette.Wood);
                    // the lattice frame on one side of the stock
                    float x0 = 0.12f, x1 = 1.35f;
                    for (int k = 0; k <= 9; k++)
                    {
                        float yy = 1.0f + k * 0.62f;
                        sb.Beam(new Vector3(x0, yy, -0.22f), new Vector3(x1, yy, -0.22f), 0.05f, 0.05f, Palette.WoodLight);
                    }
                    sb.Beam(new Vector3(x1, 1.0f, -0.22f), new Vector3(x1, 6.6f, -0.22f), 0.06f, 0.06f, Palette.WoodLight);
                    sb.Quad(new Vector3(x0, 1.0f, -0.18f), new Vector3(x1 - 0.03f, 1.0f, -0.18f), new Vector3(x1 - 0.03f, 6.55f, -0.18f), new Vector3(x0, 6.55f, -0.18f), cloth, Vector3.Forward);
                    sb.Quad(new Vector3(x0, 1.0f, -0.17f), new Vector3(x1 - 0.03f, 1.0f, -0.17f), new Vector3(x1 - 0.03f, 6.55f, -0.17f), new Vector3(x0, 6.55f, -0.17f), cloth.Darkened(0.1f), Vector3.Back);
                }
            }
            var smi = sb.ToInstance("SailsMesh");
            sails.AddChild(smi);
        }

        // ------------------------------------------------------------------ the shepherd's hut

        void ShepherdHut()
        {
            var c = WorldLayout.FindSite("shepherd_hut").Center;
            float y0 = world.HF.Height(c.X, c.Z);
            float yaw = Mathf.DegToRad(WorldPlan.YawToward(c, WorldLayout.FindSite("pasture").Center));
            var b = new MeshBuilder();
            var xf = new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(c.X, y0, c.Z));
            using (b.PushXf(xf))
            {
                var paint = Palette.Hex("#3f8a6a");
                float len = 3.4f, w = 1.9f, floorY = 0.75f, wallH = 1.5f;
                b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks") * 0.6f;
                b.Box(new Vector3(0, floorY + wallH * 0.5f, 0), new Vector3(w, wallH, len), paint);
                b.Use(Mat.Pattern("shingles")); b.UvScale = ProcTex.Metres("shingles") * 0.5f;
                // a curved roof: a flattened half cylinder along z
                using (b.PushXf(new Transform3D(Basis.Identity.Scaled(new Vector3(1.1f, 0.45f, 1f)), new Vector3(0, floorY + wallH, 0))))
                    b.Ellipsoid(Vector3.Zero, new Vector3(w * 0.5f + 0.05f, w * 0.5f, len * 0.5f + 0.15f), Palette.Hex("#8a8d96"), 4, 14, 0f);
                b.Use(Mat.Toon); b.UvScale = 1f;
                b.Box(new Vector3(0, floorY - 0.05f, 0), new Vector3(w + 0.1f, 0.12f, len + 0.1f), Palette.WoodDark);
                // wheels
                foreach (float sz in new[] { -1f, 1f })
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        var hub = new Vector3(sx * (w * 0.5f + 0.08f), 0.42f, sz * len * 0.32f);
                        var ring = new List<Vector3>();
                        for (int i = 0; i <= 16; i++) { float a = Mathf.Tau * i / 16; ring.Add(hub + new Vector3(0, Mathf.Sin(a) * 0.4f, Mathf.Cos(a) * 0.4f)); }
                        b.Tube(ring, 0.05f, Palette.Iron, 5, false);
                        for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6; b.Cylinder(hub, hub + new Vector3(0, Mathf.Sin(a) * 0.38f, Mathf.Cos(a) * 0.38f), 0.025f, 0.025f, Palette.Hex("#c98b4a"), 4, false, false); }
                        b.Cylinder(hub - new Vector3(sx * 0.06f, 0, 0), hub + new Vector3(sx * 0.06f, 0, 0), 0.07f, 0.07f, Palette.Iron, 8);
                    }
                // the door end (front, -z): a stable door, steps; a window on the side; a stove pipe
                b.RoundBox(new Vector3(0, floorY + 0.75f, -len * 0.5f - 0.03f), new Vector3(0.8f, 1.35f, 0.08f), 0.03f, Palette.Hex("#d9553f"), 2);
                b.Box(new Vector3(0, floorY + 0.75f, -len * 0.5f - 0.08f), new Vector3(0.82f, 0.05f, 0.04f), Palette.WoodDark);
                b.Sphere(new Vector3(0.28f, floorY + 0.7f, -len * 0.5f - 0.1f), 0.04f, Palette.Gold, 4, 6);
                for (int i = 0; i < 3; i++)
                    b.Box(new Vector3(0, 0.12f + i * 0.22f, -len * 0.5f - 0.75f + i * 0.2f), new Vector3(0.8f, 0.06f, 0.3f), Palette.WoodLight);
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.RoundBox(new Vector3(sx * (w * 0.5f + 0.02f), floorY + 0.9f, 0.3f), new Vector3(0.06f, 0.6f, 0.7f), 0.02f, Palette.White, 1);
                    b.Use(Mat.NightGlow);
                    b.Box(new Vector3(sx * (w * 0.5f + 0.05f), floorY + 0.9f, 0.3f), new Vector3(0.04f, 0.45f, 0.55f), Palette.Glass);
                    b.Use(Mat.Toon);
                }
                b.Cylinder(new Vector3(0.5f, floorY + wallH + 0.2f, 1.0f), new Vector3(0.5f, floorY + wallH + 1.1f, 1.0f), 0.08f, 0.08f, Palette.Iron, 8);
                b.Cylinder(new Vector3(0.5f, floorY + wallH + 1.1f, 1.0f), new Vector3(0.5f, floorY + wallH + 1.2f, 1.0f), 0.13f, 0.13f, Palette.Iron, 8);
                // a shaft for pulling it
                b.Beam(new Vector3(0, 0.55f, -len * 0.5f), new Vector3(0, 0.15f, -len * 0.5f - 1.4f), 0.08f, 0.08f, Palette.WoodLight);
            }
            var mi = b.ToInstance("ShepherdHut");
            mi.VisibilityRangeEnd = 400f;
            AddChild(mi);
            shapes.Box(new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(c.X, y0 + 1.3f, c.Z)), new Vector3(2.0f, 2.6f, 3.5f));
        }

        // ------------------------------------------------------------------ the barn by the east fields

        void Barn()
        {
            var c = WorldLayout.FindSite("barn").Center;
            float y0 = world.HF.Height(c.X, c.Z);
            float yaw = Mathf.DegToRad(WorldPlan.YawToward(c, new P2(c.X, c.Z + 20)));   // the big doors face south
            var basis = new Basis(Vector3.Up, yaw);
            var b = new MeshBuilder();
            var red = Palette.Hex("#b8432f");
            float w = 7.0f, len = 9.0f, wallH = 3.6f, ridge = 6.4f;
            using (b.PushXf(new Transform3D(basis, new Vector3(c.X, y0, c.Z))))
            {
                b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
                b.Box(new Vector3(0, 0.2f, 0), new Vector3(w + 0.3f, 0.7f, len + 0.3f), Palette.Stone);
                b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
                b.Box(new Vector3(0, 0.55f + wallH * 0.5f, 0), new Vector3(w, wallH, len), red);
                // gable ends
                foreach (float sz in new[] { -1f, 1f })
                    using (b.PushXf(new Vector3(0, 0, sz * len * 0.5f)))
                    {
                        var p0 = new Vector3(-w * 0.5f, 0.55f + wallH, 0); var p1 = new Vector3(w * 0.5f, 0.55f + wallH, 0); var p2 = new Vector3(0, ridge, 0);
                        b.Triangle(p0, p1, p2, red, new Vector3(0, 0, sz));
                    }
                b.Use(Mat.Pattern("shingles")); b.UvScale = ProcTex.Metres("shingles");
                float half = w * 0.5f + 0.5f, rise = ridge - (0.55f + wallH) + 0.25f;
                float slope = Mathf.Sqrt(half * half + rise * rise);
                float ang = Mathf.Atan2(rise, half);
                foreach (float sx in new[] { -1f, 1f })
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, sx * ang), new Vector3(sx * half * 0.5f, 0.55f + wallH - 0.25f + rise * 0.5f, 0))))
                        b.RoundBox(Vector3.Zero, new Vector3(slope + 0.1f, 0.16f, len + 0.9f), 0.04f, Palette.Hex("#5a5f6e"), 1);
                b.Use(Mat.Toon); b.UvScale = 1f;
                // white trim, the big doors with their cross braces, a hayloft door, a weather vane
                var white = Palette.White;
                foreach (float sz in new[] { -1f })
                {
                    float z = sz * (len * 0.5f + 0.06f);
                    b.Box(new Vector3(0, 0.55f + 1.4f, z), new Vector3(3.2f, 2.8f, 0.1f), red.Darkened(0.15f));
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        b.Box(new Vector3(sx * 1.6f, 0.55f + 1.4f, z - 0.03f), new Vector3(0.14f, 2.85f, 0.08f), white);
                        b.Beam(new Vector3(sx * 1.5f, 0.75f, z - 0.05f), new Vector3(sx * 0.1f, 3.05f, z - 0.05f), 0.12f, 0.06f, white);
                        b.Beam(new Vector3(sx * 0.1f, 0.75f, z - 0.05f), new Vector3(sx * 1.5f, 3.05f, z - 0.05f), 0.12f, 0.06f, white);
                    }
                    b.Box(new Vector3(0, 0.55f + 2.85f, z - 0.03f), new Vector3(3.35f, 0.14f, 0.08f), white);
                    b.Box(new Vector3(0, 0.55f + 1.4f, z - 0.03f), new Vector3(0.1f, 2.8f, 0.08f), white);
                    b.Box(new Vector3(0, 4.9f, z), new Vector3(1.3f, 1.1f, 0.1f), red.Darkened(0.2f));
                    b.Box(new Vector3(0, 4.9f, z - 0.03f), new Vector3(1.45f, 1.25f, 0.06f), white);
                    b.Box(new Vector3(0, 4.9f, z - 0.06f), new Vector3(1.2f, 1.0f, 0.06f), Palette.Straw);
                }
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        b.Box(new Vector3(sx * w * 0.5f, 0.55f + wallH * 0.5f, sz * len * 0.5f), new Vector3(0.18f, wallH, 0.18f), white);
                b.Cylinder(new Vector3(0, ridge + 0.1f, len * 0.3f), new Vector3(0, ridge + 1.1f, len * 0.3f), 0.04f, 0.04f, Palette.Iron, 6);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, 0.7f), new Vector3(0, ridge + 1.05f, len * 0.3f))))
                {
                    b.Ellipsoid(new Vector3(0, 0, 0), new Vector3(0.08f, 0.1f, 0.22f), Palette.Iron, 4, 8);
                    b.Triangle(new Vector3(0, 0.05f, 0.15f), new Vector3(0, 0.3f, 0.35f), new Vector3(0, -0.05f, 0.35f), Palette.Iron, Vector3.Right);
                    b.Triangle(new Vector3(0, 0.05f, 0.15f), new Vector3(0, 0.3f, 0.35f), new Vector3(0, -0.05f, 0.35f), Palette.Iron, Vector3.Left);
                }
                // side windows that glow at night
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float z in new[] { -2.2f, 2.2f })
                    {
                        b.Box(new Vector3(sx * (w * 0.5f + 0.03f), 2.6f, z), new Vector3(0.08f, 0.95f, 0.85f), white);
                        b.Use(Mat.NightGlow);
                        b.Box(new Vector3(sx * (w * 0.5f + 0.06f), 2.6f, z), new Vector3(0.05f, 0.75f, 0.65f), Palette.Glass);
                        b.Use(Mat.Toon);
                    }
            }
            var mi = b.ToInstance("Barn");
            mi.VisibilityRangeEnd = 700f;
            AddChild(mi);
            shapes.Box(new Transform3D(basis, new Vector3(c.X, y0 + 2.4f, c.Z)), new Vector3(w + 0.3f, 4.8f, len + 0.3f));
        }

        // ------------------------------------------------------------------ the lake dock

        void Dock()
        {
            var site = WorldLayout.FindSite("dock");
            var toLake = WorldLayout.LakeCenter - site.Center;
            var dir = toLake * (1f / toLake.Length);
            // find the shore along the line toward the lake centre
            P2 shore = site.Center;
            for (float t = -14f; t < 40f; t += 0.25f)
            {
                var p = site.Center + dir * t;
                if (!float.IsNaN(world.HF.WaterAt(p.X, p.Z))) { shore = p; break; }
            }
            float water = world.HF.LakeLevel;
            float deck = water + 0.6f;
            var start = shore - dir * 2.0f;
            var end = shore + dir * 11f;
            float yStart = Mathf.Max(deck, world.HF.Height(start.X, start.Z) + 0.15f);
            float yaw = Mathf.Atan2(-dir.X, -dir.Z);   // local -Z along the dock, out over the water
            float len = (end - start).Length;
            var mid = (start + end) * 0.5f;
            var b = new MeshBuilder();
            var basis = new Basis(Vector3.Up, yaw);
            float width = 2.2f;
            using (b.PushXf(new Transform3D(basis, new Vector3(mid.X, deck, mid.Z))))
            {
                b.Use(Mat.Pattern("boards")); b.UvScale = ProcTex.Metres("boards");
                b.Box(new Vector3(0, -0.06f, 0), new Vector3(width, 0.12f, len), Palette.WoodLight);
                b.Use(Mat.Toon); b.UvScale = 1f;
                foreach (float sx in new[] { -1f, 1f })
                    b.Box(new Vector3(sx * (width * 0.5f + 0.05f), -0.16f, 0), new Vector3(0.14f, 0.22f, len), Palette.Wood);
                for (float z = -len * 0.5f + 0.3f; z <= len * 0.5f; z += 2.0f)
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        var wp = basis * new Vector3(sx * (width * 0.5f + 0.05f), 0, z) + new Vector3(mid.X, 0, mid.Z);
                        float ground = world.HF.Height(wp.X, wp.Z);
                        b.Cylinder(new Vector3(sx * (width * 0.5f + 0.05f), ground - deck - 0.3f, z), new Vector3(sx * (width * 0.5f + 0.05f), 0.25f, z), 0.12f, 0.11f, Palette.WoodDark, 8);
                    }
                // a mooring post and rope at the end, a little bench
                b.Cylinder(new Vector3(width * 0.5f - 0.2f, 0, -len * 0.5f + 0.4f), new Vector3(width * 0.5f - 0.2f, 0.6f, -len * 0.5f + 0.4f), 0.1f, 0.1f, Palette.WoodDark, 8);
                b.Cylinder(new Vector3(width * 0.5f - 0.2f, 0.4f, -len * 0.5f + 0.4f), new Vector3(width * 0.5f - 0.2f, 0.48f, -len * 0.5f + 0.4f), 0.13f, 0.13f, Palette.Hex("#b08a5a"), 8);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), new Vector3(-width * 0.5f + 0.35f, 0, -len * 0.5f + 2.2f))))
                    PropMeshes.Build(b, "bench", -1, 5);
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(-width * 0.5f + 0.3f, 0, -len * 0.5f + 0.35f))))
                    PropMeshes.Build(b, "lantern_stand", -1, 9);
            }
            var mi = b.ToInstance("Dock");
            mi.VisibilityRangeEnd = 300f;
            AddChild(mi);
            // walkable: the deck and a ramp up from the shore
            shapes.Box(new Transform3D(basis, new Vector3(mid.X, deck - 0.06f, mid.Z)), new Vector3(width + 0.3f, 0.12f, len));
            var lanternAt = basis * new Vector3(-width * 0.5f + 0.3f, 1.5f, -len * 0.5f + 0.35f) + new Vector3(mid.X, deck, mid.Z);
            AddLight(lanternAt, PropMeshes.Light("lantern_stand"));
            // a rowboat tied alongside, bobbing
            var boatP = basis * new Vector3(width * 0.5f + 1.1f, 0, -len * 0.5f + 2.5f) + new Vector3(mid.X, 0, mid.Z);
            var bb = new MeshBuilder();
            PropMeshes.Build(bb, "rowboat", -1, 21);
            boat = new Node3D { Name = "Rowboat" };
            boatRest = new Vector3(boatP.X, water - 0.2f, boatP.Z);
            boat.Position = boatRest;
            boat.Rotation = new Vector3(0, yaw + 0.12f, 0);
            boat.AddChild(bb.ToInstance("RowboatMesh"));
            AddChild(boat);
        }

        // ------------------------------------------------------------------ the village duck pond

        /// <summary>The pond's water surface height (the ducks swim on it).</summary>
        public static float PondLevel(Heightfield hf)
        {
            var c = WorldLayout.FindSite("duck_pond").Center;
            return hf.Height(c.X, c.Z) + 0.14f;
        }

        void DuckPond()
        {
            var site = WorldLayout.FindSite("duck_pond");
            var c = site.Center;
            float y = PondLevel(world.HF);
            float r = 4.6f;
            var rnd = new Random(77);
            var b = new MeshBuilder();
            var shallow = Palette.Hex("#6cc6d2");
            var deep = Palette.Hex("#3f9cb8");
            // a muddy rim, the water in two rings (shallow to deep), stones and reeds around, lily pads on it
            b.Cylinder(new Vector3(c.X, y - 0.3f, c.Z), new Vector3(c.X, y - 0.02f, c.Z), r + 0.6f, r + 0.45f, Palette.Hex("#9c8a62"), 28, false, true);
            b.Cylinder(new Vector3(c.X, y - 0.02f, c.Z), new Vector3(c.X, y, c.Z), r, r, shallow, 28, false, true);
            b.Cylinder(new Vector3(c.X, y, c.Z), new Vector3(c.X, y + 0.004f, c.Z), r * 0.72f, r * 0.72f, deep, 24, false, true);
            int n = 26;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + (float)rnd.NextDouble() * 0.1f;
                float rr = r + 0.25f + (float)rnd.NextDouble() * 0.2f;
                var p = new Vector3(c.X + Mathf.Cos(a) * rr, 0, c.Z + Mathf.Sin(a) * rr);
                p.Y = Mathf.Max(world.HF.Height(p.X, p.Z), y - 0.05f);
                var col = Palette.Stone.Lightened((float)rnd.NextDouble() * 0.15f - 0.05f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), p)))
                    b.Ellipsoid(Vector3.Zero, new Vector3(0.22f + (float)rnd.NextDouble() * 0.12f, 0.16f, 0.32f + (float)rnd.NextDouble() * 0.12f), col, 4, 8);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau, d = (float)rnd.NextDouble() * r * 0.75f;
                var p = new Vector3(c.X + Mathf.Cos(a) * d, y + 0.01f, c.Z + Mathf.Sin(a) * d);
                float pr = 0.22f + (float)rnd.NextDouble() * 0.15f;
                b.Cylinder(p, p + new Vector3(0, 0.015f, 0), pr, pr, Palette.Leaf.Lightened((float)rnd.NextDouble() * 0.1f), 10, false, true);
                if (i % 3 == 0)
                    for (int k = 0; k < 5; k++)
                    {
                        float ka = Mathf.Tau * k / 5;
                        b.Ellipsoid(p + new Vector3(Mathf.Cos(ka) * 0.05f, 0.04f, Mathf.Sin(ka) * 0.05f), new Vector3(0.05f, 0.03f, 0.05f), Palette.Fabric[9], 2, 5);
                    }
            }
            var mi = b.ToInstance("DuckPond", shadows: false);
            mi.VisibilityRangeEnd = 260f;
            AddChild(mi);
            // reeds in clumps around the edge
            var reeds = new InstKind { Id = "pond_reeds", Mesh = NatureMeshes.Reeds(5, true), VisibleTo = 150f, Chunk = 64f, Shadow = false };
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau;
                if (Mathf.Abs(Mathf.AngleDifference(a, -Mathf.Pi * 0.5f)) < 0.6f) continue;   // keep the bench side open
                float rr = r + 0.1f + (float)rnd.NextDouble() * 0.5f;
                float x = c.X + Mathf.Cos(a) * rr, z = c.Z + Mathf.Sin(a) * rr;
                inst.Add(reeds, Instancer.Stand(x, world.HF.Height(x, z), z, (float)rnd.NextDouble() * Mathf.Tau, 0.8f + (float)rnd.NextDouble() * 0.4f));
            }
        }

        // ------------------------------------------------------------------ bunting over the plaza

        void Bunting(P2 c, float r, int seed)
        {
            var b = new MeshBuilder();
            float poleH = 5.0f;
            var poles = new List<Vector3>();
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Pi * 0.25f + i * Mathf.Pi * 0.5f + (seed != 0 ? 0.18f : 0f);
                float x = c.X + Mathf.Cos(a) * r, z = c.Z + Mathf.Sin(a) * r;
                float y = world.HF.Height(x, z);
                b.RoundBox(new Vector3(x, y + 0.12f, z), new Vector3(0.4f, 0.24f, 0.4f), 0.05f, Palette.Stone, 2);
                b.Cylinder(new Vector3(x, y, z), new Vector3(x, y + poleH, z), 0.07f, 0.055f, Palette.WoodDark, 8);
                b.Sphere(new Vector3(x, y + poleH + 0.05f, z), 0.1f, Palette.Gold, 5, 8);
                // a pennant at the top
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a + 0.3f), new Vector3(x, y + poleH - 0.15f, z))))
                    b.Triangle(new Vector3(0, 0, 0), new Vector3(0, -0.4f, 0), new Vector3(0.9f, -0.2f, 0), Palette.Fabric[(i * 2 + seed) % Palette.Fabric.Length], Vector3.Forward);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a + 0.3f), new Vector3(x, y + poleH - 0.15f, z))))
                    b.Triangle(new Vector3(0, 0, 0), new Vector3(0, -0.4f, 0), new Vector3(0.9f, -0.2f, 0), Palette.Fabric[(i * 2 + seed) % Palette.Fabric.Length].Darkened(0.15f), Vector3.Back);
                poles.Add(new Vector3(x, y + poleH - 0.3f, z));
                shapes.Cylinder(x, y, z, 0.12f, poleH);
            }
            // garlands from pole to pole around the plaza (high over the road openings, clear of the camera)
            for (int i = 0; i < 4; i++) Garland(b, poles[i], poles[(i + 1) % 4], 0.8f, i + seed);
            var mi = b.ToInstance("Bunting", shadows: false);
            mi.VisibilityRangeEnd = 220f;
            AddChild(mi);
        }

        static readonly Color[] FlagCols = { Palette.Fabric[0], Palette.Fabric[2], Palette.Fabric[5], Palette.Fabric[11], Palette.Fabric[8], Palette.Fabric[3], Palette.Fabric[6] };

        static void Garland(MeshBuilder b, Vector3 a, Vector3 c, float sag, int seed)
        {
            int n = 24;
            var pts = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                pts.Add(a.Lerp(c, t) + Vector3.Down * (sag * 4f * t * (1f - t)));
            }
            b.Tube(pts, 0.012f, Palette.White, 3, false);
            float total = a.DistanceTo(c);
            int flags = Mathf.Max(3, (int)(total / 0.55f));
            for (int i = 1; i < flags; i++)
            {
                float t = i / (float)flags;
                var p = a.Lerp(c, t) + Vector3.Down * (sag * 4f * t * (1f - t));
                var along = (c - a).Normalized();
                var side = along * 0.11f;
                var col = FlagCols[((i + seed) % FlagCols.Length + FlagCols.Length) % FlagCols.Length];
                var tip = p + Vector3.Down * 0.26f;
                var nrm = along.Cross(Vector3.Up).Normalized();
                b.Triangle(p - side, p + side, tip, col, nrm);
                b.Triangle(p - side, p + side, tip, col.Darkened(0.12f), -nrm);
            }
        }

        // ------------------------------------------------------------------ the port's harbour

        /// <summary>A stone quay along the shore and a wooden pier out over the sea (walkable), mooring posts, lanterns, a
        /// couple of little sailboats bobbing alongside.</summary>
        void Harbour(SceneSite site)
        {
            var c = site.Center;
            float yaw = site.Yaw;   // local -Z points out to sea
            var basis = new Basis(Vector3.Up, yaw);
            var outDir = basis * Vector3.Forward;
            // find the water's edge straight out from the site
            float shore = 0f;
            for (float t = 0; t < 60f; t += 0.5f)
            {
                var p = new P2(c.X + outDir.X * t, c.Z + outDir.Z * t);
                if (!float.IsNaN(world.HF.WaterAt(p.X, p.Z))) { shore = t; break; }
            }
            float sea = world.HF.LakeLevel;
            float deck = sea + 1.0f;
            var b = new MeshBuilder();
            var origin = new Vector3(c.X, 0, c.Z);
            using (b.PushXf(new Transform3D(basis, origin)))
            {
                // the quay: a stone wall along the shore with a paved top
                float qz = -shore + 1.5f;
                b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
                b.Box(new Vector3(0, deck - 1.6f, qz), new Vector3(30f, 3.4f, 3.2f), Palette.Stone);
                b.Use(Mat.Pattern("cobble")); b.UvScale = ProcTex.Metres("cobble");
                b.Box(new Vector3(0, deck + 0.12f, qz), new Vector3(30f, 0.1f, 3.2f), Palette.Hex("#cfc4ae"));
                b.Use(Mat.Toon); b.UvScale = 1f;
                foreach (float x in new[] { -13f, -6f, 6f, 13f })
                {
                    b.Cylinder(new Vector3(x, deck + 0.15f, qz - 1.3f), new Vector3(x, deck + 0.55f, qz - 1.3f), 0.16f, 0.13f, Palette.Iron, 10);
                    b.Sphere(new Vector3(x, deck + 0.58f, qz - 1.3f), 0.17f, Palette.Iron, 5, 10);
                }
                // the pier: boards on posts, out over the water
                float len = 26f, w = 2.6f;
                float z0 = qz - 1.6f, z1 = z0 - len;
                b.Use(Mat.Pattern("boards")); b.UvScale = ProcTex.Metres("boards");
                b.Box(new Vector3(0, deck, (z0 + z1) * 0.5f), new Vector3(w, 0.16f, len), Palette.WoodLight);
                b.Box(new Vector3(0, deck, z1 + 3f), new Vector3(w * 2.6f, 0.16f, 6f), Palette.WoodLight);
                b.Use(Mat.Toon); b.UvScale = 1f;
                for (float z = z0 - 0.4f; z > z1; z -= 2.6f)
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float half = z < z1 + 6f ? w * 1.3f : w * 0.5f;
                        b.Cylinder(new Vector3(sx * (half - 0.1f), sea - 4f, z), new Vector3(sx * (half - 0.1f), deck + 0.45f, z), 0.13f, 0.12f, Palette.WoodDark, 8);
                    }
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.Beam(new Vector3(sx * (w * 0.5f), deck + 0.42f, z0), new Vector3(sx * (w * 0.5f), deck + 0.42f, z1 + 6f), 0.08f, 0.08f, Palette.Wood);
                    b.Box(new Vector3(sx * w * 1.3f, deck + 0.42f, z1 + 3f), new Vector3(0.08f, 0.08f, 6f), Palette.Wood);
                }
                b.Box(new Vector3(0, deck + 0.42f, z1 + 0.05f), new Vector3(w * 2.6f, 0.08f, 0.08f), Palette.Wood);
                // a lantern at the end, a coil of rope, crates
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(w * 1.1f, deck + 0.08f, z1 + 0.6f)))) PropMeshes.Build(b, "lantern_stand", -1, 4);
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(-w * 1.0f, deck + 0.08f, z1 + 1.2f)))) PropMeshes.Build(b, "crate", -1, 7);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, 0.6f), new Vector3(-w * 0.9f, deck + 0.08f, z1 + 2.3f)))) PropMeshes.Build(b, "barrel", -1, 8);
                b.Use(Mat.Toon); b.UvScale = 1f;
                b.Cylinder(new Vector3(0.6f, deck + 0.08f, z0 - 8f), new Vector3(0.6f, deck + 0.2f, z0 - 8f), 0.35f, 0.35f, Palette.Hex("#b08a5a"), 12);
                // collision: the quay top and the pier deck
                var xq = new Transform3D(basis, origin + basis * new Vector3(0, deck - 1.6f, qz));
                shapes.Box(xq, new Vector3(30f, 3.4f + 0.44f, 3.2f));
                shapes.Box(new Transform3D(basis, origin + basis * new Vector3(0, deck, (z0 + z1) * 0.5f)), new Vector3(w, 0.16f, len));
                shapes.Box(new Transform3D(basis, origin + basis * new Vector3(0, deck, z1 + 3f)), new Vector3(w * 2.6f, 0.16f, 6f));
                AddLight(origin + basis * new Vector3(w * 1.1f, deck + 1.6f, z1 + 0.6f), PropMeshes.Light("lantern_stand"));
                // boats moored either side of the pier
                foreach (var (bx, bz, sail) in new[] { (-3.6f, z0 - 9f, true), (3.8f, z0 - 16f, true), (-3.4f, z0 - 20f, false) })
                {
                    var p = origin + basis * new Vector3(bx, sea - 0.15f, bz);
                    var node = new Node3D { Name = "Boat", Position = p, Rotation = new Vector3(0, yaw + (bx < 0 ? 0.08f : -0.1f), 0) };
                    node.AddChild((sail ? SailBoat(boats.Count) : RowBoatMesh()).ToInstance("BoatMesh"));
                    AddChild(node);
                    boats.Add((node, p, yaw, boats.Count * 1.7f));
                }
            }
            var mi = b.ToInstance("Harbour");
            mi.VisibilityRangeEnd = 600f;
            AddChild(mi);
        }

        static MeshBuilder RowBoatMesh()
        {
            var b = new MeshBuilder();
            PropMeshes.Build(b, "rowboat", -1, 31);
            return b;
        }

        static MeshBuilder SailBoat(int seed)
        {
            var b = new MeshBuilder();
            var hull = Palette.Fabric[(seed * 5 + 2) % Palette.Fabric.Length];
            // the hull: a stretched, cut ellipsoid with a rim, a mast and a triangle sail
            b.Ellipsoid(new Vector3(0, 0.25f, 0), new Vector3(1.1f, 0.75f, 2.6f), hull, 8, 16, cut: 0f);
            using (b.PushXf(new Transform3D(Basis.Identity.Scaled(new Vector3(1f, -1f, 1f)), new Vector3(0, 0.3f, 0))))
                b.Ellipsoid(Vector3.Zero, new Vector3(1.1f, 0.6f, 2.6f), Palette.White, 6, 16, cut: 0f);
            b.Box(new Vector3(0, 0.32f, 0), new Vector3(1.9f, 0.06f, 4.4f), Palette.WoodLight);
            b.Cylinder(new Vector3(0, 0.3f, -0.3f), new Vector3(0, 5.2f, -0.3f), 0.07f, 0.05f, Palette.WoodDark, 8);
            b.Beam(new Vector3(0, 1.1f, -0.3f), new Vector3(0, 1.1f, 2.0f), 0.06f, 0.06f, Palette.WoodDark);
            var sail = Palette.Hex("#fbf4e4");
            b.Triangle(new Vector3(0.02f, 5.0f, -0.25f), new Vector3(0.02f, 1.2f, -0.25f), new Vector3(0.02f, 1.2f, 1.95f), sail, Vector3.Right);
            b.Triangle(new Vector3(-0.02f, 5.0f, -0.25f), new Vector3(-0.02f, 1.2f, -0.25f), new Vector3(-0.02f, 1.2f, 1.95f), sail.Darkened(0.08f), Vector3.Left);
            b.Triangle(new Vector3(0.02f, 4.6f, -0.4f), new Vector3(0.02f, 1.3f, -2.3f), new Vector3(0.02f, 1.3f, -0.4f), sail, Vector3.Right);
            b.Triangle(new Vector3(-0.02f, 4.6f, -0.4f), new Vector3(-0.02f, 1.3f, -2.3f), new Vector3(-0.02f, 1.3f, -0.4f), sail.Darkened(0.08f), Vector3.Left);
            return b;
        }

        // ------------------------------------------------------------------ the lighthouse

        void Lighthouse(SceneSite site)
        {
            var c = site.Center;
            float y0 = world.HF.Height(c.X, c.Z);
            var b = new MeshBuilder();
            var red = Palette.Hex("#c8463a");
            float h = 15f, r0 = 2.3f, r1 = 1.5f;
            using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(c.X, y0, c.Z))))
            {
                b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
                b.Cylinder(new Vector3(0, -1.5f, 0), new Vector3(0, 0.6f, 0), r0 + 0.5f, r0 + 0.4f, Palette.Stone, 16);
                b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
                // white and red bands
                int bands = 5;
                for (int i = 0; i < bands; i++)
                {
                    float ya = 0.6f + h * i / bands, yb = 0.6f + h * (i + 1) / bands;
                    float ra = Mathf.Lerp(r0, r1, (float)i / bands), rb = Mathf.Lerp(r0, r1, (float)(i + 1) / bands);
                    b.Cylinder(new Vector3(0, ya, 0), new Vector3(0, yb, 0), ra, rb, i % 2 == 0 ? Palette.White : red, 16, false, false);
                }
                b.Use(Mat.Toon); b.UvScale = 1f;
                float top = 0.6f + h;
                // the gallery and its railing, the lantern room, the cap
                b.Cylinder(new Vector3(0, top, 0), new Vector3(0, top + 0.25f, 0), r1 + 0.7f, r1 + 0.7f, TrainColor, 18);
                for (int i = 0; i < 18; i++)
                {
                    float a = i * Mathf.Tau / 18;
                    var p = new Vector3(Mathf.Cos(a) * (r1 + 0.6f), top + 0.25f, Mathf.Sin(a) * (r1 + 0.6f));
                    b.Cylinder(p, p + Vector3.Up * 0.9f, 0.03f, 0.03f, TrainColor, 5);
                }
                var ring = new List<Vector3>();
                for (int i = 0; i <= 24; i++) { float a = i * Mathf.Tau / 24; ring.Add(new Vector3(Mathf.Cos(a) * (r1 + 0.6f), top + 1.15f, Mathf.Sin(a) * (r1 + 0.6f))); }
                b.Tube(ring, 0.04f, TrainColor, 5, false);
                b.Cylinder(new Vector3(0, top + 0.25f, 0), new Vector3(0, top + 0.6f, 0), r1 * 0.85f, r1 * 0.85f, TrainColor, 16);
                b.Use(Mat.NightGlow);
                b.Cylinder(new Vector3(0, top + 0.6f, 0), new Vector3(0, top + 2.1f, 0), r1 * 0.78f, r1 * 0.78f, Palette.Glass, 16);
                b.Use(Mat.Toon);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.Tau / 8;
                    var p = new Vector3(Mathf.Cos(a) * r1 * 0.8f, top + 0.6f, Mathf.Sin(a) * r1 * 0.8f);
                    b.Cylinder(p, p + Vector3.Up * 1.5f, 0.04f, 0.04f, TrainColor, 5);
                }
                b.Cylinder(new Vector3(0, top + 2.1f, 0), new Vector3(0, top + 2.9f, 0), r1 * 0.95f, 0.15f, red, 16);
                b.Sphere(new Vector3(0, top + 3.0f, 0), 0.2f, Palette.Gold, 5, 8);
                // a door and little windows up the tower
                b.RoundBox(new Vector3(0, 1.5f, -r0 - 0.02f), new Vector3(1.0f, 1.9f, 0.16f), 0.04f, TrainColor, 2);
                foreach (float wy in new[] { 5f, 9f, 13f })
                {
                    float rr = Mathf.Lerp(r0, r1, (wy - 0.6f) / h);
                    b.Use(Mat.NightGlow);
                    b.Box(new Vector3(0, wy, -rr - 0.02f), new Vector3(0.45f, 0.65f, 0.1f), Palette.Glass);
                    b.Use(Mat.Toon);
                }
            }
            var mi = b.ToInstance("Lighthouse");
            mi.VisibilityRangeEnd = 1400f;
            AddChild(mi);
            shapes.Cylinder(c.X, y0 - 1.5f, c.Z, r0 + 0.4f, h + 4f);
            // the turning beam: two soft light cones that show at night
            var beam = new Node3D { Name = "LighthouseBeam", Position = new Vector3(c.X, y0 + 0.6f + h + 1.35f, c.Z), Visible = false };
            var cone = new MeshBuilder(BeamMat);
            foreach (float dir in new[] { -1f, 1f })
                cone.Cylinder(Vector3.Zero, new Vector3(dir * 40f, -2.5f, 0), 0.25f, 3.8f, Colors.White, 14, false, false);
            beam.AddChild(cone.ToInstance("Cone", shadows: false));
            AddChild(beam);
            beams.Add(beam);
            var lamp = new OmniLight3D { Position = new Vector3(c.X, y0 + 0.6f + h + 1.35f, c.Z), LightColor = new Color(1f, 0.9f, 0.6f), LightEnergy = 3f, OmniRange = 18f, Visible = false, ShadowEnabled = false };
            AddChild(lamp);
            lights.Add(lamp);
        }

        static readonly Color TrainColor = Palette.Hex("#2b2f38");
        static Material beamMat;
        static Material BeamMat => beamMat ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 0.9f, 0.62f, 0.07f), BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            DisableReceiveShadows = true, DisableFog = false,
        };

        // ------------------------------------------------------------------ every frame

        public void Tick(double dt)
        {
            time += (float)dt;
            if (sails != null) sails.Rotation = new Vector3(0, 0, time * 0.55f);
            if (boat != null)
            {
                boat.Position = boatRest + new Vector3(0, Mathf.Sin(time * 1.3f) * 0.05f, 0);
                var r = boat.Rotation;
                boat.Rotation = new Vector3(Mathf.Sin(time * 0.9f) * 0.03f, r.Y, Mathf.Sin(time * 1.1f + 1f) * 0.04f);
            }
            foreach (var (node, rest, yaw, phase) in boats)
            {
                node.Position = rest + new Vector3(0, Mathf.Sin(time * 1.1f + phase) * 0.07f, 0);
                node.Rotation = new Vector3(Mathf.Sin(time * 0.8f + phase) * 0.035f, node.Rotation.Y, Mathf.Sin(time * 1.0f + phase + 1f) * 0.05f);
            }
            bool night = world.Time.Night > 0.35f;
            foreach (var bm in beams)
            {
                bm.Visible = night;
                if (night) bm.Rotation = new Vector3(0, time * 0.7f, 0);
            }
            if (lit != night)
            {
                lit = night;
                foreach (var l in lights) l.Visible = night && !darkLights.Contains(l);
            }
        }
    }
}
