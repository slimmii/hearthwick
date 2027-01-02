// Trees, bushes, flowers, rocks, grass, ferns, reeds and the rest of the wild growth scattered over the world
// (deterministic), drawn as MultiMeshes per chunk and kind (Instancer.cs: far chunks are culled and small things fade out
// with distance; trees and bushes switch to a low-detail version far away, trees to a third one in the distance), with
// trunk / rock / log collision added straight to the physics server (thousands of shapes, no nodes). Grass, flowers and
// leaves sway in the wind (Shaders/foliage.gdshader).
//
// Kept away from roads, lots, the plaza, water, the paddock, steep slopes and everything the world plan put down
// (WorldPlan: props, fence runs, fields, set pieces). Forests grow where a noise says so, with ferns, mushrooms, stumps
// and fallen logs under the trees; meadows of tall grass and wildflowers elsewhere; flowers line the road verges; reeds,
// cattails and lily pads grow at the water's edge. The candidates are tested in parallel (rows with their own seeds).
//
// In the snowy north (WorldLayout.Snow) other things grow: thicker woods of spruce, fir and pine with snow on their
// boughs, frosted birches, leafless trees, snow on the bushes, the rocks and the dead wood, drifts of snow, dry tufts of
// grass poking through, and no flowers. A thing is of the north when the ground under it is white.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("vegetation", 10)]
    public sealed partial class Vegetation : Node3D, IGameFeature
    {
        sealed class Kind
        {
            public string Id;
            /// <summary>Far: a low-detail version drawn inside the near one, always (trees, bushes); Dist: a third, still
            /// simpler one that takes over from the far one past FarTo (trees).</summary>
            public InstKind Near, Far, Dist;
            public float MinScale = 0.8f, MaxScale = 1.25f;
            public float CollideRadius;   // 0: none
            public float CollideHeight = 3f;
            public bool AlignToSlope;
            /// <summary>Sits on the water surface instead of the ground.</summary>
            public bool OnWater;
            /// <summary>The colours its instances are tinted with (a tinted mesh), or null.</summary>
            public Color[] Tints;
        }

        readonly struct Spot
        {
            public readonly Kind K; public readonly float X, Z, Scale, Yaw; public readonly Color Tint;
            public Spot(Kind k, float x, float z, float scale, float yaw, Color tint) { K = k; X = x; Z = z; Scale = scale; Yaw = yaw; Tint = tint; }
        }

        readonly Dictionary<string, Kind> kinds = new();
        readonly Instancer inst = new();
        int tufts;
        StaticShapes shapes;
        GameWorld world;
        WorldPlan plan;
        public int Count { get; private set; }
        /// <summary>--veg-debug: prints where the nearest of each kind to the village centre stands (to go and look at it).</summary>
        readonly Dictionary<string, (float D, float X, float Z, float Scale)> debugNearest = Args.Has("veg-debug") ? new() : null;
        readonly Dictionary<string, int> counts = new();

        public void Init(GameWorld w)
        {
            world = w;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            plan = WorldPlan.Get(w.HF);
            long tPlan = sw.ElapsedMilliseconds;
            MakeKinds();
            long tMesh = sw.ElapsedMilliseconds;
            shapes = new StaticShapes(GetWorld3D());
            Scatter();
            long tScatter = sw.ElapsedMilliseconds;
            int nodes = inst.Build(this);
            // a player's plot: what grows on it (and a little around it) goes, the rest follows the new ground
            Events.On(Events.GroundChanged, o => { if (o is GroundChange ch) { GroundWork.Add(inst.Adjust(ch, 2f)); GroundWork.Add(shapes.Adjust(ch, 2f)); } });
            var top = new List<string>();
            foreach (var (k, n) in counts) top.Add($"{k} {n}");
            top.Sort();
            GD.Print($"[vegetation] {Count} things ({nodes} multimeshes, {shapes.Count} shapes) in {sw.ElapsedMilliseconds} ms (plan {tPlan}, meshes {tMesh - tPlan}, scatter {tScatter - tMesh}: tests {tTest.ElapsedMilliseconds} place {tPlace.ElapsedMilliseconds}; build {sw.ElapsedMilliseconds - tScatter}): {string.Join(", ", top)}");
            if (debugNearest != null) foreach (var kv in debugNearest) GD.Print($"[vegetation] nearest {kv.Key}: ({kv.Value.X:0.0}, {kv.Value.Z:0.0}) scale {kv.Value.Scale:0.00}");
        }

        public override void _ExitTree() => shapes?.Free();

        // ---- the kinds

        Kind Add(string id, Mesh mesh, float visibleTo, float chunk, bool shadow = true, InstKind far = null, Color[] tints = null, InstKind dist = null)
        {
            var k = new Kind { Id = id, Far = far, Dist = dist, Tints = tints, Near = new InstKind { Id = id, Mesh = mesh, VisibleTo = visibleTo, Chunk = chunk, Shadow = shadow, Tinted = tints != null } };
            kinds[id] = k;
            return k;
        }

        static Color[] Hexes(params string[] h) { var c = new Color[h.Length]; for (int i = 0; i < h.Length; i++) c[i] = Palette.Hex(h[i]); return c; }
        static Color[] Lit(Color[] c, float f) { var r = new Color[c.Length]; for (int i = 0; i < c.Length; i++) r[i] = c[i].Lightened(f); return r; }

        // tint palettes (the tinted meshes are grey or white where tinted)
        static readonly Color[] TreeTints = Lit(Hexes("#5fb04a", "#79c255", "#4c9a45", "#5fb04a", "#79c255", "#f5b3c8", "#ec9a3e"), 0.1f);
        static readonly Color[] PineTints = Lit(Hexes("#3f8a4e", "#4f9a52"), 0.12f);
        static readonly Color[] GreenTints = Lit(Hexes("#5fb04a", "#79c255", "#4c9a45", "#6cba50"), 0.1f);
        static readonly Color[] BirchTints = Lit(Hexes("#b4d468", "#a6cc5c", "#c3d96e", "#e8c95a"), 0.08f);
        static readonly Color AppleLeaf = Palette.Hex("#62b34c");
        static readonly Color[] BushTints = Hexes("#55994b", "#68a653", "#4b8c49", "#5c9d4f", "#70a857");
        static readonly Color[] GrassTints = Hexes("#78c255", "#93cf60", "#62b04c", "#86c45a");
        static readonly Color[] TallTints = Hexes("#86c25a", "#9ccb62", "#b2c868");
        static readonly Color[] FernTints = Hexes("#5cae52", "#4c9a48", "#6ab85a");
        // the north: bluer conifers, birches white with frost (a few still gold), dark bushes, straw-dry grass
        static readonly Color[] SpruceTints = Lit(Hexes("#3f8a5c", "#4a9463", "#3a8050", "#448a52"), 0.1f);
        static readonly Color[] FrostTints = Hexes("#e6eff6", "#d6e4f0", "#e6eff6", "#dbe8f2", "#d6e4f0", "#e6eff6", "#e8c95a");
        static readonly Color[] SnowBushTints = Hexes("#3f7f4d", "#4a8a55", "#35743f");
        static readonly Color[] DryTints = Hexes("#d8d2a8", "#cfc79a", "#e2dcba");

        /// <summary>Where a far tree hands over to its distant version (both in 256 m chunks measured from one box, so
        /// they switch together), and how far the distant ones are drawn.</summary>
        static readonly float FarTo = GraphicsFeature.Started.SimpleAfar ? 260f : 480f;
        const float DistTo = 950f;
        /// <summary>Bushes and saplings: near (wind, shadows) to here in 64 m chunks; the far version, inside the near one,
        /// to their old range.</summary>
        const float BushNear = 100f;

        void MakeKinds()
        {
            // trees: a detailed near version (wind, shadows) and a simple far version of the same shape that is drawn
            // from up close (in big chunks; it sits just inside the near one, so up close it is hidden) to FarTo, where a
            // distant version of a few dozen faces takes over to the horizon
            // (with all its leaves a near one costs three times as much, and is drawn less far; the sun's shadow is the far one's)
            bool rich = NatureMeshes.Rich;
            float near = rich ? 105f : 140f;
            Kind Tree(string id, NatureMeshes.TreeShape shape, Color[] tints, float radius, float minScale = 0.8f, float maxScale = 1.25f, Kind like = null, Color? fruit = null, bool snow = false)
            {
                InstKind far = like?.Far, dist = like?.Dist;
                if (far == null)
                {
                    var farMesh = NatureMeshes.Tree(shape, NatureMeshes.TintLeaf, true, null, snow);
                    var distMesh = NatureMeshes.TreeDistant(shape, NatureMeshes.TintLeaf, snow);
                    var bounds = farMesh.GetAabb().Merge(distMesh.GetAabb());
                    far = new InstKind { Id = id + "_far", Mesh = farMesh, VisibleTo = FarTo, EndMargin = 0f, Bounds = bounds, Chunk = 256f, Shadow = rich, Tinted = true };
                    dist = new InstKind { Id = id + "_dist", Mesh = distMesh, VisibleFrom = FarTo, BeginMargin = 0f, VisibleTo = DistTo, Bounds = bounds, Chunk = 256f, Shadow = false, Tinted = true };
                }
                var mesh = fruit is Color fc ? NatureMeshes.Tree(shape, NatureMeshes.Leaves(AppleLeaf), false, fc) : NatureMeshes.Tree(shape, NatureMeshes.TintLeaf, false, null, snow);
                var k = Add(id, mesh, near, 64f, !rich, far, tints, dist);
                k.CollideRadius = radius; k.MinScale = minScale; k.MaxScale = maxScale;
                return k;
            }
            var oak = Tree("tree", NatureMeshes.TreeShape.Oak, TreeTints, 0.35f);
            Tree("tree_apple", NatureMeshes.TreeShape.Oak, null, 0.35f, like: oak, fruit: Palette.Hex("#e8483a"));
            Tree("tree_poplar", NatureMeshes.TreeShape.Poplar, GreenTints, 0.27f, 0.8f, 1.2f);
            Tree("tree_umbrella", NatureMeshes.TreeShape.Umbrella, TreeTints, 0.32f, 0.85f, 1.3f);
            var birch = Tree("birch", NatureMeshes.TreeShape.Birch, BirchTints, 0.22f, 0.85f, 1.3f);
            Tree("pine", NatureMeshes.TreeShape.Fir, PineTints, 0.32f, 0.85f, 1.5f);
            Tree("pine_tall", NatureMeshes.TreeShape.TallPine, PineTints, 0.28f, 0.8f, 1.25f);
            // the trees of the north: snow lies on them. The young spruce is the spruce, small; the frosted birch is the
            // birch in other colours (both draw with the meshes of the kind they are made from)
            Kind Like(string id, Kind of, Color[] tints, float minScale, float maxScale)
            {
                var k = new Kind { Id = id, Near = of.Near, Far = of.Far, Dist = of.Dist, Tints = tints, MinScale = minScale, MaxScale = maxScale, CollideRadius = of.CollideRadius, CollideHeight = of.CollideHeight };
                kinds[id] = k;
                return k;
            }
            var spruce = Tree("spruce", NatureMeshes.TreeShape.Spruce, SpruceTints, 0.26f, 0.85f, 1.45f, snow: true);
            Like("spruce_young", spruce, SpruceTints, 0.36f, 0.62f);
            Tree("fir_snow", NatureMeshes.TreeShape.Fir, SpruceTints, 0.32f, 0.85f, 1.5f, snow: true);
            Tree("pine_snow", NatureMeshes.TreeShape.TallPine, SpruceTints, 0.28f, 0.8f, 1.25f, snow: true);
            Like("birch_frost", birch, FrostTints, 0.85f, 1.3f);
            Tree("tree_bare", NatureMeshes.TreeShape.Bare, null, 0.3f, 0.85f, 1.35f, snow: true);
            // bushes and saplings: as the trees, a near version (wind, shadows) to BushNear and a far one inside it, without
            // shadows, to as far as they are seen
            var leafGrey = Foliage.Tint(new Color(0.9f, 0.9f, 0.9f));
            Kind Shrub(string id, Func<bool, Mesh> mesh, float visibleTo, Color[] tints) =>
                Add(id, mesh(false), rich ? 60f : BushNear, 64f, !rich, new InstKind { Id = id + "_far", Mesh = mesh(true), VisibleTo = visibleTo, Chunk = 128f, Shadow = rich, Tinted = true }, tints);
            foreach (var (id, mesh) in new (string, Func<bool, Mesh>)[]
            {
                ("bush", far => NatureMeshes.Bush(leafGrey, 1, far: far)),
                ("bush_berry", far => NatureMeshes.Bush(leafGrey, 3, Palette.Hex("#d9334a"), far: far)),
                ("bush_flower", far => NatureMeshes.Bush(leafGrey, 5, Palette.Hex("#f3a6b8"), far: far, blossom: true)),
            })
            {
                var k = Shrub(id, mesh, 280f, BushTints);
                k.MinScale = 0.7f; k.MaxScale = 1.1f;
            }
            {
                // (tall bushes are obstacles: the low ones part round you instead)
                var k = Shrub("bush_tall", far => NatureMeshes.TallBush(leafGrey, far), 300f, BushTints);
                k.MinScale = 0.8f; k.CollideRadius = 0.4f; k.CollideHeight = 1.6f;
            }
            Shrub("sapling", far => NatureMeshes.Sapling(leafGrey, 1, far), 220f, BushTints);
            foreach (var (id, mesh) in new (string, Func<bool, Mesh>)[]
            {
                ("bush_snow", far => NatureMeshes.Bush(leafGrey, 1, null, true, far)),
                ("bush_holly", far => NatureMeshes.Bush(leafGrey, 3, Palette.Hex("#d9334a"), true, far)),
            })
            {
                var k = Shrub(id, mesh, 280f, SnowBushTints);
                k.MinScale = 0.7f; k.MaxScale = 1.1f;
            }
            // flowers
            var white = Foliage.Tint(Palette.White);
            Add("flowers", WildMeshes.Daisies(3, white, 8, 6, 0.13f), 115f, 64f, false, null, Hexes("#f3a6b8", "#fbf7ee", "#f2c14e", "#7aa6e8", "#f08cb4"));
            Add("wild_round", WildMeshes.Daisies(7, white), 105f, 64f, false, null, Hexes("#fbf7ee", "#fbf7ee", "#f08cb4", "#6f9be8", "#b98ae0"));
            Add("wild_spike", WildMeshes.Lupins(8, white), 105f, 64f, false, null, Hexes("#9a7fd6", "#a88ae0", "#e58fc0", "#fbf7ee"));
            Add("wild_cup", WildMeshes.Poppies(9, white), 105f, 64f, false, null, Hexes("#f6d743", "#f6d743", "#e8483a", "#f0a040", "#fbf7ee"));
            // stones and dead wood
            foreach (var (id, seed) in new[] { ("rock_a", 1), ("rock_b", 2) })
            {
                var k = Add(id, WildMeshes.Rock(seed), 350f, 128f);
                k.CollideRadius = 0.6f; k.CollideHeight = 0.8f; k.MinScale = 0.6f; k.MaxScale = 1.8f; k.AlignToSlope = true;
            }
            {
                var k = Add("rock_moss", WildMeshes.Rock(3, moss: true), 320f, 128f);
                k.CollideRadius = 0.6f; k.CollideHeight = 0.7f; k.MinScale = 0.6f; k.MaxScale = 1.4f; k.AlignToSlope = true;
            }
            {
                var k = Add("log", WildMeshes.Log(1), 220f, 128f);
                k.CollideRadius = 0.5f; k.CollideHeight = 0.6f; k.MinScale = 0.85f; k.MaxScale = 1.15f; k.AlignToSlope = true;
            }
            {
                var k = Add("stump", WildMeshes.Stump(1), 200f, 128f);
                k.CollideRadius = 0.38f; k.CollideHeight = 0.5f; k.MinScale = 0.8f; k.MaxScale = 1.25f;
            }
            // the same under snow, and drifts of it
            foreach (var (id, seed) in new[] { ("rock_snow_a", 1), ("rock_snow_b", 2) })
            {
                var k = Add(id, WildMeshes.Rock(seed, snow: true), 350f, 128f);
                k.CollideRadius = 0.6f; k.CollideHeight = 0.8f; k.MinScale = 0.6f; k.MaxScale = 1.8f; k.AlignToSlope = true;
            }
            {
                var k = Add("log_snow", WildMeshes.Log(1, true), 220f, 128f);
                k.CollideRadius = 0.5f; k.CollideHeight = 0.6f; k.MinScale = 0.85f; k.MaxScale = 1.15f; k.AlignToSlope = true;
            }
            {
                var k = Add("stump_snow", WildMeshes.Stump(1, true), 200f, 128f);
                k.CollideRadius = 0.38f; k.CollideHeight = 0.5f; k.MinScale = 0.8f; k.MaxScale = 1.25f;
            }
            {
                var k = Add("snow_drift", NatureMeshes.SnowDrift(1), 260f, 128f, false);
                k.MinScale = 0.7f; k.MaxScale = 1.7f; k.AlignToSlope = true;
            }
            // ground cover
            var grassGrey = Foliage.Tint(new Color(0.92f, 0.92f, 0.92f));
            {
                var k = Add("grass", WildMeshes.Grass(9, grassGrey), 95f, 64f, false, null, GrassTints);
                k.MinScale = 0.8f; k.MaxScale = 1.3f; k.AlignToSlope = true;
            }
            Add("grass_tall", WildMeshes.TallGrass(1, grassGrey), 120f, 64f, false, null, TallTints).AlignToSlope = true;
            Add("clover", NatureMeshes.Clover(1), 70f, 64f, false).AlignToSlope = true;
            Add("fern", WildMeshes.Fern(1, grassGrey), 110f, 64f, false, null, FernTints).AlignToSlope = true;
            Add("mushroom", WildMeshes.Toadstools(), 80f, 64f, false);
            // the water's edge
            Add("reeds", NatureMeshes.Reeds(2, true), 150f, 64f, false).MaxScale = 1.2f;
            Add("reeds_dry", NatureMeshes.Reeds(2, true, NatureMeshes.ReedDry), 150f, 64f, false).MaxScale = 1.2f;
            Add("lilypads", NatureMeshes.LilyPads(1, flower: false), 140f, 64f, false).OnWater = true;
        }

        /// <summary>Every kind's id, mesh and first tint, far versions included (the nature gallery).</summary>
        public static List<(string Id, Mesh Mesh, Color? Tint)> GalleryKinds()
        {
            var v = new Vegetation();
            v.MakeKinds();
            var list = new List<(string, Mesh, Color?)>();
            foreach (var k in v.kinds.Values)
            {
                list.Add((k.Id, k.Near.Mesh, k.Tints?[0]));
                // (a far tree stands once: the apple tree, the young spruce and the frosted birch share another kind's)
                if (k.Far != null && k.Far.Id == k.Id + "_far") list.Add((k.Far.Id, k.Far.Mesh, k.Tints?[0]));
                if (k.Dist != null && k.Dist.Id == k.Id + "_dist") list.Add((k.Dist.Id, k.Dist.Mesh, k.Tints?[0]));
            }
            v.Free();
            // the fields' plants and what runs round them
            list.AddRange(new (string, Mesh, Color?)[]
            {
                ("crop_lavender", CropMeshes.Lavender(1), null), ("crop_pumpkin0", CropMeshes.Pumpkin(1), null), ("crop_pumpkin1", CropMeshes.Pumpkin(2), null), ("crop_cabbage", CropMeshes.Cabbage(1), null),
                ("crop_lettuce", CropMeshes.Lettuce(1), null), ("crop_beans", CropMeshes.Beans(1), null), ("crop_wheat", NatureMeshes.WheatClump(1, NatureMeshes.Wheat), null), ("crop_wall", CropMeshes.Wall(1, false), null),
                ("crop_wall_snow", CropMeshes.Wall(2, true), null), ("crop_fence", CropMeshes.Fence(1, false), null), ("crop_fence_snow", CropMeshes.Fence(1, true), null), ("crop_hedge", NatureMeshes.HedgeRun(1), null),
            });
            return list;
        }

        // ---- where things grow

        /// <summary>May something grow at (x, z) with this much room around it?</summary>
        bool Blocked(float x, float z, float margin)
        {
            var p = new P2(x, z);
            float edge = WorldLayout.HalfSize - 29f;
            if (Math.Abs(x) > edge || Math.Abs(z) > edge) return true;
            float gh = world.HF.Height(x, z);
            if (gh < WorldLayout.WaterLevel - 0.2f) return true;
            // bare sand on the beaches
            if (gh < 1.9f && WorldLayout.CoastDist(x, z) < 50f) return true;
            if (WorldLayout.PlazaEdgeDist(p, out _) < 8f + margin) return true;
            if (WorldLayout.RoadEdgeDist(p) < 1.5f + margin) return true;
            if (WorldLayout.NearLot(p, 3f + margin)) return true;
            if (WorldLayout.RiverEdgeDist(p) < 2.5f + margin * 0.5f) return true;
            if (WorldPlan.RailBlocks(p, margin)) return true;
            var rc = p - WorldLayout.RanchCenter;
            if (Math.Abs(rc.Length - WorldLayout.RanchRadius) < 2.5f + margin || rc.Length < WorldLayout.RanchRadius - 2f && margin > 0.5f) return true;
            if (!float.IsNaN(world.HF.WaterAt(x, z))) return true;
            if (world.HF.Slope(x, z) > 0.42f) return true;
            if (world.HF.Height(x, z) > 70f) return true;
            if (plan.Blocks(x, z, margin)) return true;
            return false;
        }

        static float Forest(float x, float z) => Woods.At(x, z);

        /// <summary>Does what grows at (x, z) grow in the snow? (As the ground is painted: Terrain.GroundColor.)</summary>
        static bool Snowy(float x, float z) => WorldLayout.Snow(x, z) > 0.5f;

        /// <summary>0..1: open meadows (tall grass, wildflowers).</summary>
        static float Meadow(float x, float z) => Noise.Smooth(0.52f, 0.72f, Noise.Fbm(x / 60f, z / 60f, 31, 3) * 0.5f + 0.5f);

        static float RoadDist(P2 p, out Road nearest) => WorldLayout.RoadEdgeDist(p, out nearest);

        Spot S(string kind, float x, float z, Random rnd, Color? tint = null)
        {
            var k = kinds[kind];
            var c = tint ?? (k.Tints != null ? k.Tints[rnd.Next(k.Tints.Length)] : default);
            return new Spot(k, x, z, k.MinScale + (float)rnd.NextDouble() * (k.MaxScale - k.MinScale), (float)rnd.NextDouble() * Mathf.Tau, c);
        }

        /// <summary>One scatter pass: a jittered grid over [x0, x1) x [z0, z1), rows tested in parallel (each with its own
        /// seeded Random), the spots added in row order.</summary>
        readonly System.Diagnostics.Stopwatch tTest = new(), tPlace = new();

        void Pass(int salt, float cell, float x0, float x1, float z0, float z1, Action<float, float, Random, List<Spot>> visit)
        {
            tTest.Start();
            int rows = (int)MathF.Ceiling((z1 - z0) / cell);
            var results = new List<Spot>[rows];
            Parallel.For(0, rows, row =>
            {
                var rnd = new Random(WorldGen.Seed * 977 + salt * 7919 + row * 104729);
                var list = new List<Spot>();
                float gz = z0 + row * cell;
                for (float gx = x0; gx < x1; gx += cell)
                {
                    float x = gx + (float)rnd.NextDouble() * cell, z = gz + (float)rnd.NextDouble() * cell;
                    visit(x, z, rnd, list);
                }
                results[row] = list;
            });
            tTest.Stop(); tPlace.Start();
            foreach (var list in results)
                foreach (var s in list) Place(s);
            tPlace.Stop();
        }

        /// <summary>Where things to sell grow (Trade/Model/Harvest.Wild.cs), by 8 m cells: a bush of berries, the chanterelles of a
        /// wood, a ledge's edelweiss; and the rune stones (Runestones/Model/RuneStones.cs), which stand in a little clearing.
        /// What would stand on them stays away (tall plants within R, low ones within Low); every other plant stands where it did.</summary>
        Dictionary<(int, int), List<(P2 At, float R, float Low)>> finds;

        /// <summary>Where lily pads float (x, y, z, and how large): a flower grows in many of them (Moonlight/LilyElvesFeature.cs).</summary>
        public readonly List<Vector4> Pads = new();

        bool OnFind(Spot s)
        {
            if (finds == null)
            {
                finds = new();
                void Keep(P2 p, float r, float low)
                {
                    for (int i = (int)MathF.Floor((p.X - r) / 8f); i <= (int)MathF.Floor((p.X + r) / 8f); i++)
                        for (int j = (int)MathF.Floor((p.Z - r) / 8f); j <= (int)MathF.Floor((p.Z + r) / 8f); j++)
                        {
                            if (!finds.TryGetValue((i, j), out var l)) finds[(i, j)] = l = new();
                            l.Add((p, r, low));
                        }
                }
                var g = Hearthwick.Trade.Model.Harvest.Places(world.HF);
                foreach (var b in g.Bushes) Keep(b.At, 2f, 0.8f);
                foreach (var p in g.Woods) Keep(p, 2.2f, 0f);
                foreach (var p in g.Ledges) Keep(p, 4.2f, 0f);
                foreach (var st in Hearthwick.Runestones.Model.RuneStones.Get(world.HF))
                {
                    Keep(st.At, Hearthwick.Runestones.Model.RuneStone.Clear, st.Width + 0.5f);
                    Keep(st.Stand, 1.4f, 0.5f);
                }
            }
            bool tall = s.K.CollideRadius > 0f || s.K.Id.StartsWith("bush") || s.K.Id is "sapling" or "fern" or "grass_tall" or "mushroom" or "snow_drift";
            // (trees keep back from the dwarves' court and the way up to it, so the gate is seen)
            if (Hearthwick.Dwarves.Model.HoldPlan.Get(world.HF)?.Keeps(s.X, s.Z, s.K.CollideRadius > 0f ? 4.5f : tall ? 1.5f : 0.2f) == true) return true;
            // (and off what the nereids built on their rock)
            if (Hearthwick.Nereids.Model.PalacePlan.Get(world.HF)?.Keeps(s.X, s.Z, s.K.CollideRadius > 0f ? 4.5f : tall ? 1.5f : 0.2f) == true) return true;
            // (nor in the cartwright's yard)
            if (Hearthwick.Carriages.Model.CarriageYard.Get(world.HF)?.Near(new P2(s.X, s.Z), s.K.CollideRadius > 0f ? 2.5f : tall ? 0.8f : 0f) == true) return true;
            // (nor at the record keeper's)
            if (Hearthwick.Records.Model.RecordSpot.Get(world.HF)?.Near(new P2(s.X, s.Z), s.K.CollideRadius > 0f ? 2f : tall ? 0.8f : 0f) == true) return true;
            if (Hearthwick.Soaring.Model.SoarSpot.Get(world.HF)?.Near(new P2(s.X, s.Z), 1.5f) == true) return true;
            // (nor on the sled run: what has a trunk stays well out of a sled's way)
            if (Hearthwick.Sledding.Model.SledRun.Blocks(new P2(s.X, s.Z), s.K.CollideRadius > 0f ? 3.5f : 0.5f)) return true;
            // (nor on the archery range: the trees stand back far enough for every target to be seen)
            if (Hearthwick.Archery.Model.ArcherySpot.Get(world.HF)?.Near(new P2(s.X, s.Z), s.K.CollideRadius > 0f ? 1.6f : tall ? 0.6f : 0f) == true) return true;
            // (nothing of the reeds and the bushes stands between the great water lilies and the bank one watches them from)
            if (Hearthwick.Moonlight.Model.LilyGrove.Get(world.HF) is { } grove)
            {
                var p = new P2(s.X, s.Z);
                if (s.K.OnWater ? grove.Near(p, 1.2f) : (p - grove.Bank).Length < (tall ? 7f : 0f) || s.K.Id.StartsWith("reeds") && ((p - grove.Bank).Length < 6f || grove.Near(p, 1f))) return true;
            }
            if (!finds.TryGetValue(((int)MathF.Floor(s.X / 8f), (int)MathF.Floor(s.Z / 8f)), out var near)) return false;
            foreach (var (at, r, low) in near) if ((at - new P2(s.X, s.Z)).Length < (tall ? r : low)) return true;
            return false;
        }

        void Place(Spot s)
        {
            if (OnFind(s)) return;
            var k = s.K;
            float y;
            if (k.OnWater)
            {
                float w = world.HF.WaterAt(s.X, s.Z);
                if (float.IsNaN(w)) return;
                y = w + 0.065f;                 // over the water's highest wave (0.06): under it they would show as foam
            }
            else y = world.HF.Height(s.X, s.Z) - 0.05f;
            if (k.OnWater) Pads.Add(new Vector4(s.X, y, s.Z, s.Scale));
            Vector3? n = k.AlignToSlope ? world.Terrain.NormalAt(s.X, s.Z) : null;
            var t = Instancer.Stand(s.X, y, s.Z, s.Yaw, s.Scale, n);
            var tint = new Color(s.Tint.R, s.Tint.G, s.Tint.B, 1f);
            // (every other tuft with HalfGrass: World/Graphics.cs)
            if (!GraphicsFeature.Started.HalfGrass || k.Id is not ("grass" or "grass_tall" or "clover") || (tufts++ & 1) == 0) inst.Add(k.Near, t, tint);
            if (k.Far != null)
            {
                // the shared far tree takes the near one's colour
                var farTint = k.Tints != null ? tint : NatureMeshes.Leaves(AppleLeaf)(1f);
                inst.Add(k.Far, t, new Color(farTint.R, farTint.G, farTint.B, 1f));
                if (k.Dist != null) inst.Add(k.Dist, t, new Color(farTint.R, farTint.G, farTint.B, 1f));
            }
            Count++;
            counts[k.Id] = counts.TryGetValue(k.Id, out int c) ? c + 1 : 1;
            if (debugNearest != null)
            {
                float d = s.X * s.X + s.Z * s.Z;
                if (!debugNearest.TryGetValue(k.Id, out var best) || d < best.D) debugNearest[k.Id] = (d, s.X, s.Z, s.Scale);
            }
            if (k.CollideRadius > 0)
                shapes.Cylinder(s.X, y, s.Z, k.CollideRadius * s.Scale, k.CollideHeight * s.Scale);
        }

        void Scatter()
        {
            float half = WorldLayout.HalfSize;
            string[] bushes = { "bush", "bush", "bush", "bush_berry", "bush_flower" };
            string[] flowerKinds = { "flowers", "wild_round", "wild_spike", "wild_cup" };
            string SnowBush(Random rnd) => rnd.NextDouble() < 0.3 ? "bush_holly" : "bush_snow";

            // trees: a jittered grid, denser in forests (a second, finer grid fills the forests in); birches in groves
            void TreeAt(float x, float z, Random rnd, List<Spot> o, float f)
            {
                if (Blocked(x, z, 2.5f)) return;
                float h = world.HF.Height(x, z);
                bool high = h > 28f || Noise.Fbm(x / 90f, z / 90f, 99, 2) > 0.25f;
                bool grove = Noise.Fbm(x / 70f, z / 70f, 123, 2) > 0.3f;
                double pick = rnd.NextDouble();
                bool snowy = Snowy(x, z);
                // (the north: spruces above all, firs and pines among them, birches in their groves, the odd bare tree;
                // out in the open more of the trees are young or bare)
                string kind = snowy ? (grove && pick < 0.45 ? "birch_frost"
                        : pick < 0.5 ? "spruce" : pick < 0.66 ? "fir_snow" : pick < 0.78 ? "pine_snow"
                        : pick < (f > 0.35f ? 0.92 : 0.86) ? "spruce_young" : "tree_bare")
                    : high ? (pick < 0.24 ? "pine_tall" : "pine")
                    : grove && pick < 0.6 ? "birch"
                    : pick < 0.62 ? "tree" : pick < 0.82 ? "tree_umbrella" : "tree_poplar";
                o.Add(S(kind, x, z, rnd));
                // the forest floor around it
                if (f > 0.35f)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        double roll = rnd.NextDouble();
                        float a = (float)rnd.NextDouble() * 6.28f, d = 1.4f + (float)rnd.NextDouble() * 2.8f;
                        float mx = x + Mathf.Cos(a) * d, mz = z + Mathf.Sin(a) * d;
                        string under = snowy ? (roll < 0.14 ? SnowBush(rnd) : roll < 0.3 ? "snow_drift" : null)
                            : roll < 0.5 ? "fern" : roll < 0.62 ? "mushroom" : roll < 0.74 ? bushes[rnd.Next(bushes.Length)] : null;
                        if (under != null && !Blocked(mx, mz, 0.3f)) o.Add(S(under, mx, mz, rnd));
                    }
                }
            }
            Pass(1, 9f, -half, half, -half, half, (x, z, rnd, o) =>
            {
                float f = Forest(x, z);
                if (rnd.NextDouble() > 0.035f + f * 0.75f) return;
                TreeAt(x, z, rnd, o, f);
            });
            Pass(2, 7f, -half, half, -half, half, (x, z, rnd, o) =>
            {
                float f = Forest(x, z);
                if (f < 0.45f || rnd.NextDouble() > (f - 0.45f) * 0.9f) return;
                TreeAt(x, z, rnd, o, f);
            });
            // a little orchard behind the Old Orchard lot (its windfalls: Trade/Model/Harvest.cs)
            var orchard = new List<P2>();
            Trade.Model.Orchard.Each(WorldGen.Seed, (p, rnd) =>
            {
                if (Blocked(p.X, p.Z, 1.5f)) return;
                Place(S("tree_apple", p.X, p.Z, rnd));
                orchard.Add(p);
            });
            Trade.Model.Orchard.Planted = orchard;
            // bushes, saplings, rocks, dead wood: more at the forests' edges
            Pass(3, 9f, -half, half, -half, half, (x, z, rnd, o) =>
            {
                float f = Forest(x, z);
                float edge = 1f - MathF.Abs(f - 0.4f) * 2.5f;
                double roll = rnd.NextDouble();
                float bushChance = 0.14f + MathF.Max(0, edge) * 0.3f;
                bool hill = world.HF.Height(x, z) > 25f;
                if (Snowy(x, z))
                {
                    // the north: fewer bushes (snow on them), the stones and the dead wood under snow, drifts of it
                    bushChance *= 0.6f;
                    if (roll < bushChance) { if (!Blocked(x, z, 1f)) o.Add(S(SnowBush(rnd), x, z, rnd)); }
                    else if (roll < bushChance + 0.05 + (hill ? 0.15 : 0)) { if (!Blocked(x, z, 1f)) o.Add(S(rnd.NextDouble() < 0.5 ? "rock_snow_a" : "rock_snow_b", x, z, rnd)); }
                    else if (roll < bushChance + 0.09 + f * 0.08) { if (!Blocked(x, z, 1.8f)) o.Add(S(rnd.NextDouble() < 0.45 ? "log_snow" : "stump_snow", x, z, rnd)); }
                    else if (roll < bushChance + 0.23 + f * 0.08) { if (!Blocked(x, z, 0.8f)) o.Add(S("snow_drift", x, z, rnd)); }
                    return;
                }
                if (roll < bushChance) { if (!Blocked(x, z, 1f)) o.Add(S(rnd.NextDouble() < 0.12 ? "bush_tall" : rnd.NextDouble() < 0.1 ? "sapling" : bushes[rnd.Next(bushes.Length)], x, z, rnd)); }
                else if (roll < bushChance + 0.05 + (hill ? 0.15 : 0)) { if (!Blocked(x, z, 1f)) o.Add(S(f > 0.4f || rnd.NextDouble() < 0.3 ? "rock_moss" : rnd.NextDouble() < 0.5 ? "rock_a" : "rock_b", x, z, rnd)); }
                else if (roll < bushChance + 0.09 + f * 0.08) { if (!Blocked(x, z, 1.8f)) o.Add(S(rnd.NextDouble() < 0.45 ? "log" : "stump", x, z, rnd)); }
            });
            // wildflowers: meadow patches (one kind and colour per patch, from noise), and flowers along the road verges
            Pass(4, 3.6f, -half, half, -half, half, (x, z, rnd, o) =>
            {
                var p = new P2(x, z);
                float meadow = Meadow(x, z);
                float verge = RoadDist(p, out _);
                bool nearRoad = verge > 2.0f && verge < 6.5f;
                float chance = meadow * 0.8f + (nearRoad ? 0.4f : 0f) + Forest(x, z) * 0.05f + 0.03f;
                if (rnd.NextDouble() > chance) return;
                // (nothing flowers in the snow)
                if (Snowy(x, z) || Blocked(x, z, 0.2f)) return;
                float pick = Noise.Fbm(x / 22f, z / 22f, 5, 2) * 0.5f + 0.5f;
                float hue = Noise.Fbm(x / 17f, z / 17f, 6, 2) * 0.5f + 0.5f;
                var k = kinds[flowerKinds[(int)(pick * 3.99f) % 4]];
                var tint = k.Tints[Math.Clamp((int)(hue * k.Tints.Length), 0, k.Tints.Length - 1)];
                if (rnd.NextDouble() < 0.2) tint = k.Tints[rnd.Next(k.Tints.Length)];
                o.Add(S(k.Id, x, z, rnd, tint));
            });
            // ground cover everywhere: grass patches (tall grass in the meadows), clover, ferns in the woods
            Pass(5, 1.9f, -half, half, -half, half, (x, z, rnd, o) =>
            {
                float meadow = Meadow(x, z);
                float f = Forest(x, z);
                double roll = rnd.NextDouble();
                string kind;
                Color? tint = null;
                if (Snowy(x, z))
                {
                    // the north: here and there a dry tuft through the snow, more of them in the meadows
                    if (roll > 0.05 + meadow * 0.09) return;
                    kind = rnd.NextDouble() < 0.35 + meadow * 0.4 ? "grass_tall" : "grass";
                    if (Blocked(x, z, 0f)) return;
                    o.Add(S(kind, x, z, rnd, DryTints[rnd.Next(DryTints.Length)]));
                    return;
                }
                if (roll < 0.62) kind = meadow > 0.3f && rnd.NextDouble() < meadow * 0.8f ? "grass_tall" : "grass";
                else if (roll < 0.68) kind = "clover";
                else if (roll < 0.68 + f * 0.25f) kind = "fern";
                else return;
                if (Blocked(x, z, 0f)) return;
                // grass colour drifts in big patches
                if (kind == "grass")
                {
                    float n = Noise.Fbm(x / 40f, z / 40f, 9, 2) * 0.5f + 0.5f;
                    tint = GrassTints[Math.Clamp((int)(n * 4f + (float)rnd.NextDouble() * 0.8f - 0.4f), 0, 3)];
                }
                o.Add(S(kind, x, z, rnd, tint));
            });
            // around the towns: single trees and shrubs in the gaps (kept off the villagers' walking lines)
            int salt = 7;
            foreach (var town in WorldLayout.Towns)
            {
                var tc = town.Center;
                float inner = town.Authored ? 22f : town.PlazaRadius + 9f, outer = town.Authored ? 135f : town.Radius + 25f;
                Pass(salt == 7 ? 7 : 100 + salt, 6f, tc.X - outer, tc.X + outer, tc.Z - outer, tc.Z + outer, (x, z, rnd, o) =>
                {
                    float r = (new P2(x, z) - tc).Length;
                    if (r < inner || r > outer) return;
                    float n = Noise.Fbm(x / 35f, z / 35f, 71, 2) * 0.5f + 0.5f;
                    double roll = rnd.NextDouble();
                    if (roll > 0.05f + n * 0.12f) return;
                    bool tree = roll < 0.05f;
                    if (Blocked(x, z, tree ? 2.5f : 1.2f) || plan.InCorridor(x, z, tree ? 1.5f : 0.8f)) return;
                    if (Snowy(x, z))
                    {
                        // a town in the snow: spruces, frosted birches and bare trees between the houses, no flowers
                        double pick = rnd.NextDouble();
                        o.Add(S(!tree ? SnowBush(rnd) : pick < 0.4 ? "spruce" : pick < 0.6 ? "birch_frost" : pick < 0.8 ? "tree_bare" : "spruce_young", x, z, rnd));
                        return;
                    }
                    if (tree)
                    {
                        double pick = rnd.NextDouble();
                        if (pick < 0.12) o.Add(S("birch", x, z, rnd));
                        else if (pick < 0.24) o.Add(S("tree_poplar", x, z, rnd));
                        else o.Add(S(pick < 0.4 ? "tree_umbrella" : "tree", x, z, rnd, rnd.NextDouble() < 0.45 ? TreeTints[5 + rnd.Next(2)] : null));
                    }
                    else o.Add(S(rnd.NextDouble() < 0.15 ? "bush_tall" : bushes[rnd.Next(bushes.Length)], x, z, rnd));
                    // flowers at their feet
                    for (int i = 0; i < 2; i++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.Tau, d = 1.6f + (float)rnd.NextDouble() * 1.5f;
                        float fx = x + Mathf.Cos(a) * d, fz = z + Mathf.Sin(a) * d;
                        if (!Blocked(fx, fz, 0.2f) && !plan.InCorridor(fx, fz, 0f)) o.Add(S(flowerKinds[rnd.Next(4)], fx, fz, rnd));
                    }
                });
                salt++;
            }
            // the water's edge: reeds and cattails on the banks, lily pads on still, shallow water (not along the sea)
            float lake = world.HF.LakeLevel;
            // (not up in the mountains, where the brooks run between stones)
            Pass(6, 2.2f, -half, half, -half, half, (x, z, rnd, o) =>
            {
                var p = new P2(x, z);
                float ground = world.HF.Height(x, z);
                float rd = WorldLayout.RiverDist(p, out var river, out float along);
                bool nearLake = ground < lake + 1.2f && ground > lake - 2.2f && WorldLayout.CoastDist(x, z) > 90f;
                bool nearRiver = river != null && rd < river.HalfWidthAt(along) + 4f && WorldLayout.CoastDist(x, z) > 40f;
                RiverPath spring = null;
                foreach (var r in WorldLayout.Rivers) if (r.SpringRadius > 0 && (p - r.Spring).Length < r.SpringRadius + 5f) spring = r;
                if (!nearLake && !nearRiver && spring == null) return;
                if (ground > 24f || nearRiver && river.Brook && ground > 6f) return;
                if (Math.Abs(x) > WorldLayout.HalfSize - 34f || Math.Abs(z) > WorldLayout.HalfSize - 34f) return;
                if (WorldLayout.RoadEdgeDist(p) < 2.5f || WorldLayout.NearLot(p, 3f) || WorldPlan.RailBlocks(p, 0.5f)) return;
                if (plan.Blocks(x, z, 0.5f)) return;
                float water = world.HF.WaterAt(x, z);
                if (float.IsNaN(water))
                {
                    // dry bank: reeds only right at the edge
                    float level = nearRiver && !nearLake ? world.HF.RiverLevelAt(river, along) : spring != null ? world.HF.SpringLevel(spring) : lake;
                    if (ground - level > 0.55f || world.HF.Slope(x, z) > 0.45f) return;
                    if (rnd.NextDouble() < 0.55) o.Add(S(Snowy(x, z) ? "reeds_dry" : "reeds", x, z, rnd));
                }
                else
                {
                    // (in the north the reeds stand dry and there are no lily pads)
                    bool snowy = Snowy(x, z);
                    float depth = water - ground;
                    if (depth < 0.35f && rnd.NextDouble() < 0.45) o.Add(S(snowy ? "reeds_dry" : "reeds", x, z, rnd));
                    else if (!snowy && depth > 0.3f && depth < 2.6f && (nearLake || spring != null) && rnd.NextDouble() < 0.12) o.Add(S("lilypads", x, z, rnd));
                }
            });
            Heights();
            Brooks();
        }

        /// <summary>Stones along the brooks the rivers come from (Headwaters.cs): in the water's edge and on the banks, thick round
        /// the foot of a fall and on either side of its lip, and round the lake it rises in.</summary>
        void Brooks()
        {
            int salt = 20;
            foreach (var b in WorldLayout.Rivers)
            {
                if (!b.Brook) continue;
                var near = b;
                Pass(salt++, 1.7f, b.Points.Min(p => p.X) - 24f, b.Points.Max(p => p.X) + 24f, b.Points.Min(p => p.Z) - 24f, b.Points.Max(p => p.Z) + 24f, (x, z, rnd, o) =>
                {
                    double roll = rnd.NextDouble(), kind = rnd.NextDouble(), big = rnd.NextDouble();
                    var p = new P2(x, z);
                    float d = WorldLayout.RiverDist(p, out var r, out float along);
                    if (r != near || d > 14f) return;
                    float off = d - r.HalfWidthAt(along), size = 0.35f + 0.45f * (float)big, chance = off > 0.1f && off < 2.6f ? 0.2f : 0f;
                    float shore = (p - r.Spring).Length - Headwaters.TarnShore(r, p);
                    if (shore < -1.2f) return;
                    if (shore < 3f) chance = 0.3f;
                    foreach (var f in r.Falls)
                    {
                        // (the pool under it, and the rock on either side of the lip)
                        if (along > f.To - 1f && along < f.To + 7f && off > 0f && off < 2.5f) { chance = 0.45f; size = 0.4f + (0.3f + 0.03f * MathF.Min(f.Drop, 15f)) * (float)big; }
                        else if (along > f.From - 3f && along <= f.From + 0.5f && off > 0.3f && off < 2.2f) { chance = 0.5f; size = 0.4f + 0.5f * (float)big; }
                        else if (along > f.From && along < f.To) chance = 0f;
                    }
                    if (roll > chance || WorldPlan.RailBlocks(p, 1f) || plan.Blocks(x, z, 0.5f) || world.HF.Slope(x, z) > 0.38f) return;
                    var s = S(Snowy(x, z) ? (kind < 0.5 ? "rock_snow_a" : "rock_snow_b") : kind < 0.4 ? "rock_moss" : kind < 0.7 ? "rock_a" : "rock_b", x, z, rnd);
                    o.Add(new Spot(s.K, s.X, s.Z, s.Scale * size, s.Yaw, s.Tint));
                });
            }
        }

        /// <summary>The mountains, and the uplands in the bays of their front: what the passes above leave bare (they stop
        /// at the valley's square and at 70 m; so on the lower ledges of the ranges west and east the valley's own
        /// plants grow). Little grows up there: spruces, firs and bare trees in clumps on the ledges, thinning out to
        /// nothing at the tree line; stones and drifts of snow all the way up. Passes of their own, so the valley's
        /// plants stay where they were.</summary>
        void Heights()
        {
            float half = WorldLayout.HalfSize, edge = half - 29f;
            const float treeLine = 215f;
            bool Bare(float x, float z, float margin, out float h)
            {
                h = world.HF.Height(x, z);
                var p = new P2(x, z);
                if (!WorldLayout.Inside(x, z, 29f)) return true;
                if (Math.Abs(z) <= edge && h <= 70f) return true;            // the valley's passes have been here
                if (Cliffs.Angle(world.HF, x, z, 1f + margin) > 24f || !float.IsNaN(world.HF.WaterAt(x, z)) || Caves.Caverns.Covered(x, z)) return true;
                // the summits stay clear: one stands there and looks
                WorldLayout.NearestPeak(p, out float toPeak);
                if (WorldLayout.RiverEdgeDist(p) < 2.5f + margin) return true;
                return toPeak < WorldLayout.SummitRadius + 5f || plan.Blocks(x, z, margin);
            }
            void Trees(float x, float z, Random rnd, List<Spot> o)
            {
                // (clumps: where the noise says wood, and then only some of it; on the floor of a bay the valley's woods
                // go on as they are)
                bool bay = !WorldLayout.InMountains(new P2(x, z));
                float wood = bay ? Forest(x, z) * 1.5f : Noise.Smooth(0.5f, 0.72f, Noise.Fbm(x / 110f, z / 110f, 517, 3) * 0.5f + 0.5f);
                if (rnd.NextDouble() > 0.03f + wood * 0.5f) return;
                double pick = rnd.NextDouble();
                if (Bare(x, z, 1.5f, out float h)) return;
                float thin = Noise.Smooth(treeLine, treeLine - 80f, h);
                if (rnd.NextDouble() > thin) return;
                // (the higher, the smaller and barer)
                string kind = thin < 0.45f ? (pick < 0.55 ? "spruce_young" : pick < 0.8 ? "tree_bare" : "pine_snow")
                    : pick < 0.4 ? "spruce" : pick < 0.58 ? "fir_snow" : pick < 0.72 ? "pine_snow" : pick < 0.9 ? "spruce_young" : "tree_bare";
                o.Add(S(kind, x, z, rnd));
            }
            void Stones(float x, float z, Random rnd, List<Spot> o)
            {
                double roll = rnd.NextDouble();
                if (roll > 0.3) return;
                if (Bare(x, z, 0.8f, out float h)) return;
                if (roll < 0.11) o.Add(S(rnd.NextDouble() < 0.5 ? "rock_snow_a" : "rock_snow_b", x, z, rnd));
                else if (roll < 0.23) o.Add(S("snow_drift", x, z, rnd));
                else if (h < treeLine - 30f) o.Add(S(roll < 0.25 ? "bush_holly" : roll < 0.28 ? "bush_snow" : rnd.NextDouble() < 0.5 ? "log_snow" : "stump_snow", x, z, rnd));
            }
            Pass(11, 8f, -half, half, WorldLayout.MinZ, -900f, Trees);
            Pass(12, 8f, -half, half, WorldLayout.MinZ, -900f, Stones);
            // the ranges on the valley's sides, above where the valley's plants stop (their heights are white as well)
            Pass(13, 8f, -half, -430f, -900f, half, Trees);
            Pass(14, 8f, -half, -430f, -900f, half, Stones);
            Pass(15, 8f, 430f, half, -900f, half, Trees);
            Pass(16, 8f, 430f, half, -900f, half, Stones);
        }
    }
}
