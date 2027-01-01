// Draws the world plan (WorldPlan.cs): the props (merged into one mesh per chunk and draw distance, so a whole yard of
// crates is a couple of draw calls and far chunks are culled), the fence / hedge / wall runs and the field crops
// (MultiMeshes), collision for what you would bump into (physics-server boxes, no nodes), night lights for campfires and
// lanterns, and the set pieces: the windmill (WorldDecor.Windmill.cs, you can walk in), the shepherd's hut, the lake dock (its rowboat is a real one, Boats/),
// and bunting over the plaza.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
        Node3D sails;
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
            Summits();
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

        public override void _ExitTree() { shapes?.Free(); Ladders.RemoveOf(this); Seats.RemoveOf(this); if (plan != null) { Seats.RemoveOf(plan); Hearths.RemoveOf(plan); } }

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
        /// <summary>Which of a chunk's props are left out (a plot, a town's wall).</summary>
        readonly Dictionary<(int, int, bool), bool[]> propGone = new();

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
            foreach (var key in propChunks.Keys) { var b = new MeshBuilder(); BuildProps(b, Standing(key, null)); PutPropChunk(key, b); }
            AddSeats();
        }

        /// <summary>The benches, stools and picnic tables to sit on (World/Seats.cs) and the fires to cook at, standing on the ground as it is now;
        /// the ones a plot covers can't be sat on.</summary>
        void AddSeats()
        {
            Seats.RemoveOf(plan);
            Hearths.RemoveOf(plan);
            foreach (var p in plan.Props)
            {
                // (and the fires one can cook at: World/Hearths.cs)
                if (Hearths.IsHearth(p.Id)) { var by = new P2(p.X, p.Z); Hearths.AddProp(plan, p.Id, PropXf(p), () => !Plots.Covers(by, PropClear)); }
                if (!Building.Model.Seating.IsSeat(p.Id)) continue;
                var at = new P2(p.X, p.Z);
                Seats.AddProp(plan, p.Id, p.Color, PropXf(p), () => !Plots.Covers(at, PropClear), v => world.HF.Height(v.X, v.Z));
            }
        }

        Transform3D PropXf(PlanProp p) =>
            new(new Basis(Vector3.Up, p.Yaw).Scaled(Vector3.One * p.Scale), new Vector3(p.X, world.HF.Height(p.X, p.Z) + p.Lift - 0.02f, p.Z));

        /// <summary>A chunk's props as they are to stand now: where, whether in the snow, and which are left out (null: as they stand already).</summary>
        List<(PlanProp P, Transform3D At, bool Snow)> Standing((int, int, bool) key, GroundChange ch)
        {
            var list = propChunks[key];
            bool other = !propGone.TryGetValue(key, out var gone);
            if (other) propGone[key] = gone = new bool[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                bool covered = Plots.Covers(new P2(p.X, p.Z), PropClear);
                if (covered != gone[i] || !covered && ch != null && Mathf.Abs(ch.Delta(p.X, p.Z)) > 1e-4f) other = true;
                gone[i] = covered;
            }
            if (!other) return null;
            var stand = new List<(PlanProp, Transform3D, bool)>();
            for (int i = 0; i < list.Count; i++) if (!gone[i]) stand.Add((list[i], PropXf(list[i]), WorldLayout.Snowy(new P2(list[i].X, list[i].Z))));
            return stand;
        }

        /// <summary>A chunk's merged prop mesh (any thread).</summary>
        static void BuildProps(MeshBuilder b, List<(PlanProp P, Transform3D At, bool Snow)> stand)
        {
            foreach (var (p, at, snow) in stand)
            {
                PropMeshes.InSnow = snow;
                using (b.PushXf(at)) PropMeshes.Build(b, p.Id, p.Color, p.Seed);
            }
            PropMeshes.InSnow = false;
        }

        /// <summary>Puts a chunk's mesh there, in place of the one it had.</summary>
        void PutPropChunk((int, int, bool) key, MeshBuilder b)
        {
            if (propNodes.Remove(key, out var old)) old.QueueFree();
            if (b.VertexCount == 0) return;
            bool small = key.Item3;
            var mi = b.ToInstance($"props_{(small ? "small" : "big")}_{key.Item1}_{key.Item2}", shadows: !small);
            float r = small ? 110f : 180f;
            mi.VisibilityRangeEnd = r; mi.VisibilityRangeEndMargin = r * 0.1f;
            AddChild(mi);
            propNodes[key] = mi;
        }

        /// <summary>The chunks made anew, a few at a time off the main thread, and put in one a frame (GroundWork).</summary>
        IEnumerable<bool> RebuildProps(List<((int, int, bool) Key, List<(PlanProp P, Transform3D At, bool Snow)> Stand)> chunks)
        {
            static Task<MeshBuilder> Begin(List<(PlanProp P, Transform3D At, bool Snow)> stand) => Task.Run(() => { var b = MeshBuilder.Lent(); BuildProps(b, stand); return b.PrepareAll(); });
            const int Ahead = 3;
            var making = new Queue<Task<MeshBuilder>>();
            int begun = 0;
            foreach (var (key, _) in chunks)
            {
                while (begun < chunks.Count && making.Count < Ahead) making.Enqueue(Begin(chunks[begun++].Stand));
                var t = making.Dequeue();
                while (!t.IsCompleted) yield return false;
                if (t.IsFaulted) { GD.PrintErr($"[decor] props {key}: {t.Exception?.InnerException}"); continue; }
                PutPropChunk(key, t.Result);
                t.Result.Release();
                yield return false;
            }
        }

        /// <summary>A player's plot came or went: the props, fences, crops, their collision and lights follow the ground,
        /// and what is on the plot goes.</summary>
        void OnGroundChanged(GroundChange ch)
        {
            var anew = new List<((int, int, bool) Key, List<(PlanProp P, Transform3D At, bool Snow)> Stand)>();
            foreach (var key in propChunks.Keys)
            {
                float x0 = key.Item1 * PropChunk - WorldLayout.HalfSize, z0 = key.Item2 * PropChunk - WorldLayout.HalfSize;
                if (ch.Overlaps(x0, z0, x0 + PropChunk, z0 + PropChunk) && Standing(key, ch) is { } stand) anew.Add((key, stand));
            }
            if (anew.Count > 0)
            {
                // (what one stands by first)
                var eye = world.Player?.GlobalPosition ?? Vector3.Zero;
                anew.Sort((a, b) => Off(a.Key).CompareTo(Off(b.Key)));
                float Off((int, int, bool) k) => new Vector2((k.Item1 + 0.5f) * PropChunk - WorldLayout.HalfSize - eye.X, (k.Item2 + 0.5f) * PropChunk - WorldLayout.HalfSize - eye.Z).LengthSquared();
                GroundWork.Add(RebuildProps(anew));
            }
            GroundWork.Add(inst.Adjust(ch, PropClear));
            GroundWork.Add(shapes.Adjust(ch, PropClear));
            AddSeats();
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
            static InstKind Run(string id, Mesh m, float range, bool shadow) => new() { Id = id, Mesh = m, VisibleTo = range, Chunk = 128f, Shadow = shadow };
            var kinds = new Dictionary<LineKind, InstKind[]>
            {
                [LineKind.Fence] = new[] { Run("fence0", CropMeshes.Fence(1, false), 220f, false), Run("fence1", CropMeshes.Fence(2, false), 220f, false) },
                [LineKind.Hedge] = new[] { Run("hedge0", NatureMeshes.HedgeRun(1), 280f, GraphicsFeature.Started.SmallShadows), Run("hedge1", NatureMeshes.HedgeRun(2), 280f, GraphicsFeature.Started.SmallShadows) },
                [LineKind.Wall] = new[] { Run("stone_wall0", CropMeshes.Wall(1, false), 240f, true), Run("stone_wall1", CropMeshes.Wall(2, false), 240f, true) },
            };
            // in the snowy north under snow
            var white = new Dictionary<LineKind, InstKind[]>
            {
                [LineKind.Fence] = new[] { Run("fence_snow", CropMeshes.Fence(1, true), 220f, false) },
                [LineKind.Hedge] = kinds[LineKind.Hedge],
                [LineKind.Wall] = new[] { Run("stone_wall_snow0", CropMeshes.Wall(1, true), 240f, true), Run("stone_wall_snow1", CropMeshes.Wall(2, true), 240f, true) },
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
                var arr = (WorldLayout.Snowy(new P2(s.X, s.Z)) ? white : kinds)[s.Kind];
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
            // (in smaller squares with SimpleAfar, Art/PlainMeshes.cs: less of a field is near)
            float square = GraphicsFeature.Started.SimpleAfar ? 32f : 64f;
            InstKind K(string id, Mesh m, float range = 200f, bool shadow = false) => new() { Id = id, Mesh = m, VisibleTo = range, Chunk = square, Shadow = shadow };
            // grain: a detailed clump close by, a simple tuft far away (the field's painted ground does the rest)
            InstKind Near(string id, Mesh m) => new() { Id = id, Mesh = m, VisibleTo = GraphicsFeature.Started.SimpleAfar ? 75f : 110f, Chunk = square, Shadow = false };
            InstKind Far(string id, Mesh m) => new() { Id = id, Mesh = m, VisibleTo = 380f, Chunk = 128f, Shadow = false };
            var wheatFar = Far("wheat_far", NatureMeshes.GrainFar(NatureMeshes.Wheat));
            var barleyFar = Far("barley_far", NatureMeshes.GrainFar(Palette.Hex("#d8cf7a")));
            var wheat = new[] { Near("wheat", NatureMeshes.WheatClump(1, NatureMeshes.Wheat)) };
            var barley = new[] { Near("barley", NatureMeshes.WheatClump(3, Palette.Hex("#d8cf7a"))) };
            var cabbage = new[] { K("cabbage", CropMeshes.Cabbage(1), 160f) };
            var pumpkin = new[] { K("pumpkin0", CropMeshes.Pumpkin(1), 180f), K("pumpkin1", CropMeshes.Pumpkin(2), 180f) };
            var lavender = new[] { K("lavender", CropMeshes.Lavender(1), 220f) };
            var beans = new[] { K("beans", CropMeshes.Beans(1), 220f, GraphicsFeature.Started.SmallShadows) };
            var lettuce = new[] { K("lettuce", CropMeshes.Lettuce(1), 160f, false) };
            foreach (var f in WorldLayout.Fields)
            {
                // (the fields of the north lie fallow under the snow: Terrain paints their furrows white)
                if (WorldLayout.Snowy(WorldLayout.FieldWorld(new P2(0, 0), f))) continue;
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

        // ------------------------------------------------------------------ the shepherd's hut

        void ShepherdHut()
        {
            var c = WorldLayout.FindSite("shepherd_hut").Center;
            float y0 = world.HF.Height(c.X, c.Z);
            float yaw = Mathf.DegToRad(WorldPlan.YawToward(c, WorldLayout.FindSite("pasture").Center));
            bool snow = WorldLayout.Snowy(c);
            var b = new MeshBuilder();
            PropMeshes.InSnow = snow;
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(c.X, y0, c.Z)))) DecorMeshes.ShepherdHut(b, snow);
            PropMeshes.InSnow = false;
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
            bool snow = WorldLayout.Snowy(c);
            var b = new MeshBuilder();
            PropMeshes.InSnow = snow;
            using (b.PushXf(new Transform3D(basis, new Vector3(c.X, y0, c.Z)))) DecorMeshes.Barn(b, snow);
            PropMeshes.InSnow = false;
            var mi = b.ToInstance("Barn");
            mi.VisibilityRangeEnd = 700f;
            AddChild(mi);
            shapes.Box(new Transform3D(basis, new Vector3(c.X, y0 + 2.4f, c.Z)), new Vector3(DecorMeshes.BarnW + 0.3f, 4.8f, DecorMeshes.BarnL + 0.3f));
            // (the ramp up to its doors)
            shapes.Box(new Transform3D(basis * new Basis(Vector3.Right, -0.28f), new Vector3(c.X, y0, c.Z) + basis * new Vector3(0, 0.27f, -DecorMeshes.BarnL / 2 - 0.85f)), new Vector3(3.45f, 0.1f, 1.75f));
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
                DecorMeshes.Planks(b, width, len * 0.5f, -len * 0.5f, 0f, 61);
                foreach (float sx in new[] { -1f, 1f })
                {
                    float px = sx * (width * 0.5f + 0.06f);
                    b.RoundBeam(new Vector3(px * 0.86f, -0.2f, len * 0.5f), new Vector3(px * 0.86f, -0.2f, -len * 0.5f), 0.16f, 0.2f, Palette.Wood, 0.03f);
                    Vector3? last = null;
                    int k = 0;
                    for (float z = -len * 0.5f + 0.3f; z <= len * 0.5f; z += 2.0f, k++)
                    {
                        var wp = basis * new Vector3(px, 0, z) + new Vector3(mid.X, 0, mid.Z);
                        // (tall ones at the end, with a rope slung between them)
                        bool tall = k < 4;
                        float up = tall ? 0.78f : 0.22f;
                        DecorMeshes.Pile(b, new Vector3(px, 0, z), world.HF.Height(wp.X, wp.Z) - deck - 0.3f, up, water - deck, k * 7 + (sx > 0 ? 3 : 0), 0.115f);
                        var knot = new Vector3(px, up - 0.12f, z);
                        if (tall && last is Vector3 l && (sx < 0 || k > 1)) DecorMeshes.Swag(b, l, knot, 0.16f);
                        last = tall ? knot : null;
                    }
                }
                // a mooring post at the end, its rope coiled by it
                DecorMeshes.Pile(b, new Vector3(width * 0.5f - 0.22f, 0, -len * 0.5f + 0.75f), -0.1f, 0.62f, float.NaN, 8, 0.1f);
                DecorMeshes.Coil(b, new Vector3(width * 0.5f - 0.35f, 0.005f, -len * 0.5f + 1.4f), 0.24f, 4);
                var benchXf = new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), new Vector3(-width * 0.5f + 0.35f, 0, -len * 0.5f + 2.2f));
                using (b.PushXf(benchXf))
                    PropMeshes.Build(b, "bench", -1, 5);
                // (sat on from the deck: the other side is over the water, Seats finds no floor there)
                Seats.AddProp(this, "bench", -1, new Transform3D(basis, new Vector3(mid.X, deck, mid.Z)) * benchXf);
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
            // (the rowboat tied alongside is a real one: Boats/Model/Moorings.cs moors one here)
        }

        // ------------------------------------------------------------------ the village duck pond

        /// <summary>The pond's water surface height (the ducks swim on it).</summary>
        public static float PondLevel(Heightfield hf)
        {
            var c = WorldLayout.FindSite("duck_pond").Center;
            return hf.Height(c.X, c.Z) + WorldLayout.DuckPondLift;
        }

        void DuckPond()
        {
            var site = WorldLayout.FindSite("duck_pond");
            var c = site.Center;
            Lawn.KeepOff(c, WorldLayout.DuckPondRadius + 0.5f);
            float y = PondLevel(world.HF);
            float r = WorldLayout.DuckPondRadius;
            var rnd = new Random(77);
            var b = new MeshBuilder();
            var deep = Palette.Hex("#3f9cb8");
            bool snow = WorldLayout.Snowy(c);
            // the water: deep blue in the middle, green over the shallows, clear at its edge; a muddy lip under the stones
            const float home = 2.4f;   // (where the ducks' house stands: away from the bench)
            var centre = new Vector3(c.X, y, c.Z);
            {
                float[] at = { 0.05f, 0.4f, 0.66f, 0.84f, 0.95f, 1.02f };
                Color[] col = { Palette.Hex("#3590b0"), Palette.Hex("#3b9ab6"), Palette.Hex("#55b3bf"), Palette.Hex("#78c4b8"), Palette.Hex("#a6cfae"), Palette.Hex("#b9c49a") };
                const int around = 40;
                var g = new Vector3[at.Length, around];
                for (int i = 0; i < at.Length; i++)
                    for (int j = 0; j < around; j++)
                    {
                        float a = Mathf.Tau * j / around, q = r * at[i] * (1f + (i is 1 or 2 or 3 ? 0.07f * Mathf.Sin(a * 3f + i) + 0.04f * Mathf.Sin(a * 7f) : 0f));
                        g[i, j] = centre + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q);
                    }
                using (b.Of(Finish.Wet)) b.Grid(g, deep, wrapU: true, colorAt: (i, _) => col[i], inside: (i, j) => g[i, j] + Vector3.Down);
                b.Cylinder(centre + Vector3.Down * 0.3f, centre + Vector3.Down * 0.012f, r + 0.75f, r + 0.34f, Palette.Hex("#94835c"), 32, false, true);
            }
            // two rows of stones round it, moss on some, tufts between
            int n = PropMeshes.N(74, 30);
            for (int i = 0; i < n; i++)
            {
                bool outer = i % 5 == 4;
                float a = Mathf.Tau * i / n + (float)rnd.NextDouble() * 0.05f;
                float rr = r + (outer ? 0.62f : 0.2f) + (float)rnd.NextDouble() * 0.16f, sz = (outer ? 0.16f : 0.2f) + 0.14f * (float)rnd.NextDouble(), tall = 0.12f + 0.12f * (float)rnd.NextDouble();
                if (Mathf.Abs(Mathf.AngleDifference(a, home)) < 0.1f) continue;
                var p = new Vector3(c.X + Mathf.Cos(a) * rr, 0, c.Z + Mathf.Sin(a) * rr);
                p.Y = outer ? world.HF.Height(p.X, p.Z) : Mathf.Max(world.HF.Height(p.X, p.Z), y - 0.06f);
                var col = PropMeshes.StoneOf(77, i, null, 0.35f);
                using (b.Of(Finish.Stone)) b.Lump(p, new Vector3(sz, tall, sz * 1.15f), col, i, PropMeshes.Rich ? 1 : 0, 0.2f, 0.16f, 0.09f, box: 0.35f, colorAt: snow ? v => v.Y > 0.5f ? PropMeshes.SnowC : col : null);
                if (outer && PropMeshes.Rich) PropMeshes.Tuft(b, p + new Vector3(Mathf.Cos(a) * 0.16f, -0.02f, Mathf.Sin(a) * 0.16f), 0.3f, i);
            }
            foreach (var (a, d, pr) in new[] { (0.3f, 0.62f, 0.4f), (0.55f, 0.72f, 0.3f), (0.12f, 0.78f, 0.26f), (1.5f, 0.7f, 0.36f), (1.72f, 0.58f, 0.28f), (3.5f, 0.66f, 0.42f), (3.75f, 0.76f, 0.3f), (3.3f, 0.8f, 0.24f), (5.4f, 0.74f, 0.32f) })
                PropMeshes.Pad(b, new Vector3(c.X + Mathf.Cos(a) * d * r, y + 0.018f, c.Z + Mathf.Sin(a) * d * r), pr, PropMeshes.Tone(Palette.Hex("#5aa844"), 0.2f * pr - 0.05f), (int)(a * 10f), 0.012f);
            foreach (var (a, d, s) in new[] { (0.42f, 0.66f, 1.5f), (1.6f, 0.66f, 1.2f), (3.62f, 0.72f, 1.4f) })
                DecorMeshes.Lotus(b, new Vector3(c.X + Mathf.Cos(a) * d * r, y + 0.03f, c.Z + Mathf.Sin(a) * d * r), s, s > 1.3f ? Palette.Hex("#f4a0bd") : Palette.Hex("#fbf0d8"));
            {
                var at = new Vector3(c.X + Mathf.Cos(home) * (r + 0.95f), 0, c.Z + Mathf.Sin(home) * (r + 0.95f));
                at.Y = world.HF.Height(at.X, at.Z);
                PropMeshes.InSnow = snow;
                using (b.PushXf(new Transform3D(Basis.LookingAt(new Vector3(c.X - at.X, 0, c.Z - at.Z).Normalized(), Vector3.Up), at))) DecorMeshes.DuckHouse(b, snow);
                PropMeshes.InSnow = false;
                shapes.Cylinder(at.X, at.Y, at.Z, 0.55f, 1.3f);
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
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(x, y, z)))) DecorMeshes.FestivalPole(b, poleH, Palette.Fabric[(i * 2 + seed) % Palette.Fabric.Length], a + 0.3f);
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
                const float quayW = 30f, quayD = 3.2f;
                DecorMeshes.Quay(b, quayW, quayD, deck + 0.17f, qz, sea);
                // the crane on it, nets drying at its other end
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(-9.5f, deck + 0.17f, qz)))) DecorMeshes.Crane(b, WorldLayout.Snowy(c));
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, 0.12f), new Vector3(9.6f, deck + 0.17f, qz + 0.75f)))) DecorMeshes.NetRack(b, 5);
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(7.7f, deck + 0.17f, qz - 0.7f)))) DecorMeshes.Creels(b, 3);
                // the pier: planks on piles, out over the water
                float len = 26f, w = 2.6f, wide = w * 2.6f, top = deck + 0.08f;
                float z0 = qz - 1.6f, z1 = z0 - len;
                DecorMeshes.Planks(b, w, z0, z1 + 6f, top, 41);
                DecorMeshes.Planks(b, wide, z1 + 6f, z1, top, 43);
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.RoundBeam(new Vector3(sx * (w * 0.5f - 0.12f), top - 0.21f, z0), new Vector3(sx * (w * 0.5f - 0.12f), top - 0.21f, z1 + 6f), 0.18f, 0.22f, Palette.Wood, 0.03f);
                    b.RoundBeam(new Vector3(sx * (wide * 0.5f - 0.12f), top - 0.21f, z1 + 6.1f), new Vector3(sx * (wide * 0.5f - 0.12f), top - 0.21f, z1 - 0.1f), 0.18f, 0.22f, Palette.Wood, 0.03f);
                    Vector3? last = null;
                    int k = 0;
                    for (float z = z0 - 0.4f; z > z1; z -= 2.6f, k++)
                    {
                        bool head = z < z1 + 6f;
                        var foot = new Vector3(sx * ((head ? wide : w) * 0.5f + 0.02f), 0, z);
                        DecorMeshes.Pile(b, foot, sea - 4f, top + 0.86f, sea, k * 5 + (sx > 0 ? 2 : 0));
                        var knot = foot + new Vector3(0, top + 0.72f, 0);
                        // (open where the boats lie alongside)
                        if (last is Vector3 l && (head ? l.X == knot.X : k % 3 != 0)) DecorMeshes.Swag(b, l, knot, 0.2f);
                        last = knot;
                    }
                    var corner = new Vector3(sx * (wide * 0.5f + 0.02f), 0, z1 + 0.1f);
                    DecorMeshes.Pile(b, corner, sea - 4f, top + 0.86f, sea, 90 + (int)sx);
                    if (last is Vector3 e) DecorMeshes.Swag(b, e, corner + new Vector3(0, top + 0.72f, 0), 0.08f);
                }
                DecorMeshes.Swag(b, new Vector3(-wide * 0.5f, top + 0.72f, z1 + 0.1f), new Vector3(0, top + 0.72f, z1 + 0.05f), 0.22f);
                DecorMeshes.Swag(b, new Vector3(0, top + 0.72f, z1 + 0.05f), new Vector3(wide * 0.5f, top + 0.72f, z1 + 0.1f), 0.22f);
                DecorMeshes.Pile(b, new Vector3(0, 0, z1 + 0.05f), sea - 4f, top + 0.86f, sea, 95);
                // a lantern at the end, coils of rope, crates
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(w * 1.1f, top, z1 + 0.6f)))) PropMeshes.Build(b, "lantern_stand", -1, 4);
                using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(-w * 1.0f, top, z1 + 1.2f)))) PropMeshes.Build(b, "crate", -1, 7);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, 0.6f), new Vector3(-w * 0.9f, top, z1 + 2.3f)))) PropMeshes.Build(b, "barrel", -1, 8);
                b.Use(Mat.Toon); b.UvScale = 1f;
                DecorMeshes.Coil(b, new Vector3(0.75f, top + 0.005f, z0 - 8f), 0.34f, 5);
                DecorMeshes.Coil(b, new Vector3(-0.8f, top + 0.005f, z1 + 3.6f), 0.28f, 4);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, 2.2f), new Vector3(w * 0.95f, top, z1 + 4.4f)))) DecorMeshes.Creels(b, 9);
                // collision: the quay top and the pier deck, the crane's house and foot
                shapes.Box(new Transform3D(basis, origin + basis * new Vector3(0, deck - 1.6f, qz)), new Vector3(quayW, 3.54f, quayD));
                // (a slope up its steps)
                {
                    float back = qz + quayD * 0.5f, run = DecorMeshes.QuaySteps * DecorMeshes.QuayStep, rise = 0.17f * DecorMeshes.QuaySteps;
                    var a0 = new Vector3(0, deck + 0.17f, back - 0.05f); var a1 = new Vector3(0, deck + 0.17f - rise, back + run);
                    var al = (a1 - a0).Normalized(); var nl = al.Cross(Vector3.Right).Normalized(); if (nl.Y < 0) nl = -nl;
                    shapes.Box(new Transform3D(basis * new Basis(Vector3.Right, nl, Vector3.Right.Cross(nl)), origin + basis * ((a0 + a1) * 0.5f - nl * 0.1f)), new Vector3(3.6f, 0.2f, a0.DistanceTo(a1) + 0.1f));
                }
                shapes.Box(new Transform3D(basis, origin + basis * new Vector3(0, deck, (z0 + z1) * 0.5f)), new Vector3(w, 0.16f, len));
                shapes.Box(new Transform3D(basis, origin + basis * new Vector3(0, deck, z1 + 3f)), new Vector3(wide, 0.16f, 6f));
                shapes.Box(new Transform3D(basis, origin + basis * new Vector3(-9.5f, deck + 2.4f, qz)), new Vector3(2.3f, 4.6f, 2.3f));
                AddLight(origin + basis * new Vector3(w * 1.1f, deck + 1.6f, z1 + 0.6f), PropMeshes.Light("lantern_stand"));
                // sailboats moored either side of the pier (and a rowboat one can take: Boats/Model/Moorings.cs)
                foreach (var (bx, bz, sail) in new[] { (-3.6f, z0 - 9f, true), (3.8f, z0 - 16f, true) })
                {
                    var p = origin + basis * new Vector3(bx, sea - 0.15f, bz);
                    var node = new Node3D { Name = "Boat", Position = p, Rotation = new Vector3(0, yaw + (bx < 0 ? 0.08f : -0.1f), 0) };
                    node.AddChild(SailBoat(boats.Count).ToInstance("BoatMesh"));
                    AddChild(node);
                    boats.Add((node, p, yaw, boats.Count * 1.7f));
                }
            }
            var mi = b.ToInstance("Harbour");
            mi.VisibilityRangeEnd = 600f;
            AddChild(mi);
        }

        static MeshBuilder SailBoat(int seed)
        {
            var b = new MeshBuilder();
            DecorMeshes.SailBoat(b, seed);
            return b;
        }

        // ------------------------------------------------------------------ the lighthouse

        void Lighthouse(SceneSite site)
        {
            var c = site.Center;
            float y0 = world.HF.Height(c.X, c.Z);
            var b = new MeshBuilder();
            const float h = DecorMeshes.LightH, r0 = DecorMeshes.LightR0;
            bool snow = WorldLayout.Snowy(c);
            PropMeshes.InSnow = snow;
            using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(c.X, y0, c.Z)))) DecorMeshes.Lighthouse(b, snow);
            PropMeshes.InSnow = false;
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
            TickWindmill((float)dt);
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
