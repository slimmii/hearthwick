// What grows on the sea floor (meshes: SeaGardenMeshes.cs): coral gardens on the reefs, forests of kelp, sea grass and
// starfish on the sand, fans and sponges on the canyons' walls, and in the deep, where hardly any light comes, sea
// lanterns and sea pens that glow. There is far too much of it to keep: the floor is planted in cells round the camera
// while it is under the water (a few a frame, what stands in a cell is a function of the seed), and dug up again behind
// it. Only to look at: one swims through it, and nothing of it is sent or saved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Diving.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.World;
using Noise = Hearthwick.World.Noise;

namespace Hearthwick.SeaLife
{
    [GameFeature("sea_garden", 339)]
    public sealed partial class SeaGardenFeature : Node3D, IGameFeature
    {
        /// <summary>The cells' size (metres), how far round the camera they are planted, and dug up again.</summary>
        const float Cell = 16f, Reach = 72f, Keep = 90f;
        /// <summary>The plants one tries to set in a cell (how many find their place depends on the floor).</summary>
        const int Tries = 120;

        sealed class Plant
        {
            public string Id;
            public Mesh Mesh;
            public Material Mat;
            /// <summary>Seen from this far (small things less far).</summary>
            public float Sight = 60f;
            public int Triangles;
        }

        GameWorld world;
        Dictionary<string, Plant> plants;
        readonly Dictionary<(int, int), Node3D> cells = new();
        readonly List<(int X, int Z)> wanted = new();
        (int, int) at = (int.MinValue, 0);
        Vector3 crystal;

        public void Init(GameWorld w)
        {
            world = w;
            Visible = false;
            // (a plot on the seabed came or went: the cells round it are planted again)
            Events.On(Events.GroundChanged, o => { if (o is GroundChange ch) Replant(ch); });
            if (CrystalSpot.Get(w.HF) is CrystalSpot c) crystal = new Vector3(c.At.X, c.Ground, c.At.Z);
            stones = Runestones.Model.RuneStones.Get(w.HF).Where(s => s.Look == Runestones.Model.StoneLook.Sea).ToList();
        }

        /// <summary>The rune stone on the seabed (Runestones/): nothing grows on it or where one floats to touch it.</summary>
        List<Runestones.Model.RuneStone> stones = new();
        bool AtStone(float x, float z, float m) => stones.Any(s => s.Covers(x, z, m) || (s.Stand - new P2(x, z)).Length < m + 0.8f);

        void Grow()
        {
            plants = new();
            void Add(string id, Mesh mesh, Material mat, float sight = 60f) =>
                plants[id] = new Plant { Id = id, Mesh = mesh, Mat = mat, Sight = sight, Triangles = mesh.GetFaces().Length / 3 };
            Add("coral0", SeaGardenMeshes.Branching(1), SeaMat.Still);
            Add("coral1", SeaGardenMeshes.Branching(4), SeaMat.Still);
            Add("fan", SeaGardenMeshes.Fan(), SeaMat.Sway(0.07f, 1f));
            Add("brain", SeaGardenMeshes.Brain(), SeaMat.Still);
            Add("table", SeaGardenMeshes.Table(), SeaMat.Still);
            Add("tubes", SeaGardenMeshes.Tubes(), SeaMat.Still);
            Add("anemone", SeaGardenMeshes.Anemone(), SeaMat.Sway(0.05f, 0.35f), 36f);
            Add("kelp0", SeaGardenMeshes.Kelp(70), SeaMat.Sway(0.75f, 6f, 0.7f, 62f), 76f);
            Add("kelp1", SeaGardenMeshes.Kelp(170), SeaMat.Sway(0.75f, 6f, 0.7f, 62f), 76f);
            Add("grass", SeaGardenMeshes.Grass(), SeaMat.Sway(0.16f, 0.7f, 0.35f), 42f);
            for (int i = 0; i < 3; i++) Add("rock" + i, SeaGardenMeshes.Rock(7 + i * 5), SeaMat.Still, 66f);
            Add("star", SeaGardenMeshes.Starfish(), SeaMat.Still, 26f);
            Add("urchin", SeaGardenMeshes.Urchin(), SeaMat.Still, 24f);
            Add("shell", SeaGardenMeshes.Shell(), SeaMat.Still, 22f);
            Add("lantern0", SeaGardenMeshes.Lantern(120), SeaMat.Sway(0.12f, 1f, 0.25f, 62f), 76f);
            Add("lantern1", SeaGardenMeshes.Lantern(220), SeaMat.Sway(0.12f, 1f, 0.25f, 62f), 76f);
            Add("pen", SeaGardenMeshes.SeaPen(), SeaMat.Sway(0.1f, 1f, 0.2f), 60f);
        }

        public void Tick(double delta)
        {
            var cam = world.Cam?.Camera;
            bool under = cam != null && world.Time.Submerged > 0f;
            if (Visible != under) Visible = under;
            if (!under)
            {
                // (back on land for good: nothing of it stays)
                if (cells.Count > 0 && cam != null && world.HF is Heightfield hf && float.IsNaN(hf.WaterAt(cam.GlobalPosition.X, cam.GlobalPosition.Z))) Clear();
                return;
            }
            if (plants == null) Grow();
            var c = cam.GlobalPosition;
            var here = ((int)MathF.Floor(c.X / Cell), (int)MathF.Floor(c.Z / Cell));
            if (here != at)
            {
                at = here;
                foreach (var k in cells.Keys.ToList())
                    if (Far(k, c) > Keep) { cells[k]?.QueueFree(); cells.Remove(k); }
                wanted.Clear();
                int n = (int)MathF.Ceiling(Reach / Cell) + 1;
                for (int i = -n; i <= n; i++)
                    for (int j = -n; j <= n; j++)
                    {
                        var k = (here.Item1 + i, here.Item2 + j);
                        if (!cells.ContainsKey(k) && Far(k, c) < Reach + Cell) wanted.Add(k);
                    }
                // (the nearest last: they are taken from the end)
                wanted.Sort((p, q) => Far(q, c).CompareTo(Far(p, c)));
            }
            // a few a frame; everything close by at once, when one just went under
            for (int i = 0; wanted.Count > 0 && (i < 2 || (i < 16 && Far(wanted[^1], c) < 22f)); i++)
            {
                var k = wanted[^1];
                wanted.RemoveAt(wanted.Count - 1);
                cells[k] = PlantCell(k.X, k.Z);
            }
        }

        void Replant(GroundChange ch)
        {
            if (!IsInstanceValid(this)) return;
            foreach (var k in cells.Keys.ToList())
                if (ch.Overlaps(k.Item1 * Cell, k.Item2 * Cell, (k.Item1 + 1) * Cell, (k.Item2 + 1) * Cell)) { cells[k]?.QueueFree(); cells.Remove(k); }
            at = (int.MinValue, 0);
        }

        static float Far((int X, int Z) k, Vector3 c)
        {
            float dx = MathF.Max(0f, MathF.Abs((k.X + 0.5f) * Cell - c.X) - Cell / 2f), dz = MathF.Max(0f, MathF.Abs((k.Z + 0.5f) * Cell - c.Z) - Cell / 2f);
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        void Clear()
        {
            foreach (var n in cells.Values) n?.QueueFree();
            cells.Clear(); wanted.Clear();
            at = (int.MinValue, 0);
        }

        // ---------------------------------------------------------------- planting

        Node3D PlantCell(int cx, int cz)
        {
            var hf = world.HF;
            var rnd = new Random(unchecked(WorldLayout.Seed * 73856093 ^ cx * 19349663 ^ cz * 83492791) & 0x7fffffff);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var byKind = new Dictionary<string, List<(Transform3D Xf, Color Tint)>>();
            for (int i = 0; i < Tries; i++)
            {
                float x = (cx + R(0f, 1f)) * Cell, z = (cz + R(0f, 1f)) * Cell, pick = R(0f, 1f), size = R(0f, 1f), yaw = R(0f, Mathf.Tau), hue = R(0f, 1f);
                if (!WorldLayout.Inside(x, z, 6f) || z < WorldLayout.CoastZ(x) + 6f) continue;
                float water = hf.WaterAt(x, z);
                if (float.IsNaN(water)) continue;
                float h = hf.Height(x, z), depth = water - h;
                if (depth < 1.4f) continue;
                var nn = hf.Normal(x, z);
                var up = new Vector3(nn.X, nn.Y, nn.Z);
                var what = Choose(x, z, depth, up.Y, pick, hue);
                if (what.Id == null) continue;
                if (crystal != Vector3.Zero && new Vector2(x - crystal.X, z - crystal.Z).LengthSquared() < 5f) continue;
                if (Plots.Covers(new P2(x, z), what.Id.StartsWith("rock") || what.Id.StartsWith("kelp") ? 1.2f : 0.5f)) continue;
                if (AtStone(x, z, what.Id.StartsWith("rock") || what.Id.StartsWith("kelp") ? 1.6f : 0.4f)) continue;
                if (SeaPlaces.Taken(hf, x, z, what.Id.StartsWith("rock") || what.Id.StartsWith("kelp") ? 0.8f : 0.1f)) continue;
                if (Nagas.Model.NagaPlan.Get(hf)?.Keeps(x, z, what.Id.StartsWith("rock") || what.Id.StartsWith("kelp") ? 1.6f : 0.4f) == true) continue;
                float s = Mathf.Lerp(what.Min, what.Max, size);
                if (what.Id.StartsWith("kelp"))
                {
                    // (its tips stay a little under the surface)
                    s = MathF.Min(s, (depth - 0.6f) / 6f);
                    if (s < 0.3f) continue;
                }
                // what grows stands up, more or less; what lies lies as the ground does
                bool lies = what.Id is "star" or "shell" or "urchin" or "brain" || what.Id.StartsWith("rock");
                var xf = Instancer.Stand(x, h - (lies ? 0.01f : 0.04f), z, yaw, s, lies ? up : Vector3.Up.Lerp(up, what.Id.StartsWith("kelp") ? 0f : 0.6f).Normalized());
                if (!byKind.TryGetValue(what.Id, out var list)) byKind[what.Id] = list = new();
                list.Add((xf, what.Tint));
            }
            if (byKind.Count == 0) return null;
            var node = new Node3D { Name = $"Cell_{cx}_{cz}" };
            foreach (var (id, list) in byKind)
            {
                var p = plants[id];
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = p.Mesh, InstanceCount = list.Count };
                var buf = new float[list.Count * 16];
                for (int i = 0; i < list.Count; i++)
                {
                    var (t, c) = list[i]; var b = t.Basis; int o = i * 16;
                    buf[o] = b.Row0.X; buf[o + 1] = b.Row0.Y; buf[o + 2] = b.Row0.Z; buf[o + 3] = t.Origin.X;
                    buf[o + 4] = b.Row1.X; buf[o + 5] = b.Row1.Y; buf[o + 6] = b.Row1.Z; buf[o + 7] = t.Origin.Y;
                    buf[o + 8] = b.Row2.X; buf[o + 9] = b.Row2.Y; buf[o + 10] = b.Row2.Z; buf[o + 11] = t.Origin.Z;
                    buf[o + 12] = c.R; buf[o + 13] = c.G; buf[o + 14] = c.B; buf[o + 15] = 1f;
                }
                mm.Buffer = buf;
                node.AddChild(new MultiMeshInstance3D
                {
                    Name = id, Multimesh = mm, MaterialOverride = p.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = p.Sight + Cell * 0.75f, ExtraCullMargin = 1f,
                });
            }
            AddChild(node);
            return node;
        }

        readonly record struct Pick(string Id, float Min, float Max, Color Tint);
        static Color Of(Color[] a, float t) => a[Math.Min((int)(t * a.Length), a.Length - 1)];
        static Color C(string h) => Palette.Hex(h);

        /// <summary>What grows at a spot, if anything: by the floor there, how deep it is, how steep (flat: 1 level ground)
        /// and whether a garden or open floor lies there (a noise: gardens have gaps between them).</summary>
        static Pick Choose(float x, float z, float depth, float flat, float pick, float hue)
        {
            var floor = WorldLayout.SeaFloorAt(x + 30f * Noise.Fbm(x / 60f, z / 60f, WorldLayout.Seed + 471, 2));
            int sd = WorldLayout.Seed;
            float garden = 0.5f + 0.5f * Noise.Fbm(x / 19f, z / 19f, sd + 470, 3);
            var coral = Of(SeaGardenMeshes.CoralTints, Mathf.PosMod(hue * 0.45f + Noise.Fbm(x / 30f, z / 30f, sd + 472, 2) + 0.5f, 0.999f));
            string coralId = hue < 0.5f ? "coral0" : "coral1", rock = "rock" + (int)(hue * 2.99f), kelp = hue < 0.5f ? "kelp0" : "kelp1";
            if (depth > 21f)
            {
                // the deep: lanterns and pens light up the gardens, sponges and fans among the rocks
                if (garden > 0.5f)
                {
                    if (pick < 0.1f) return new(hue < 0.5f ? "lantern0" : "lantern1", 0.9f, 1.9f, Of(new[] { C("#7ff6ea"), C("#8fc4ff"), C("#b9a0ff"), C("#7ff6ea") }, hue));
                    if (pick < 0.2f && flat > 0.8f) return new("pen", 0.8f, 1.6f, Of(new[] { C("#ff9a7a"), C("#ff8ac0"), C("#ffd27a") }, hue));
                    if (pick < 0.27f) return new("tubes", 0.8f, 1.9f, Of(new[] { C("#c8a8f0"), C("#f0d080"), C("#e88c8c") }, hue));
                    if (pick < 0.33f) return new("fan", 0.9f, 2f, Of(SeaGardenMeshes.FanTints, hue));
                    if (pick < 0.37f) return new("anemone", 1f, 2f, Of(SeaGardenMeshes.SoftTints, hue));
                }
                if (pick > 0.94f) return new(rock, 0.6f, 2.4f, Colors.White);
                if (pick > 0.92f) return new("star", 1f, 1.8f, Of(new[] { C("#ee7f3b"), C("#d9556a") }, hue));
                return default;
            }
            switch (floor)
            {
                case WorldLayout.SeaFloor.Reef:
                    if (garden > 0.42f)
                    {
                        if (pick < 0.17f) return new(coralId, 0.8f, 1.9f, coral);
                        if (pick < 0.23f) return new("table", 0.8f, 2f, coral.Lerp(C("#5cb8a6"), 0.5f));
                        if (pick < 0.3f) return new("brain", 0.6f, 1.9f, Of(new[] { C("#e8b04e"), C("#8fbf6a"), C("#e0946a") }, hue));
                        if (pick < 0.36f) return new("fan", 0.7f, 1.5f, Of(SeaGardenMeshes.FanTints, hue));
                        if (pick < 0.43f) return new("tubes", 0.6f, 1.4f, Of(new[] { C("#f0cf40"), C("#f08a5a"), C("#b080e0") }, hue));
                        if (pick < 0.52f) return new("anemone", 0.8f, 1.7f, Of(SeaGardenMeshes.SoftTints, hue));
                        if (pick < 0.55f) return new("urchin", 0.8f, 1.3f, C("#6a4f9f"));
                    }
                    if (pick > 0.97f) return new(rock, 0.4f, 1.2f, Colors.White);
                    if (pick > 0.945f) return new("star", 0.8f, 1.5f, Of(new[] { C("#ee7f3b"), C("#e0506a"), C("#f0c050") }, hue));
                    if (pick > 0.9f && flat > 0.85f) return new("grass", 0.6f, 1.1f, C("#6cb45a"));
                    return default;
                case WorldLayout.SeaFloor.Kelp:
                    if (garden > 0.4f && depth > 3f && pick < 0.13f) return new(kelp, 0.75f, 2f, C("#4f8a40").Lerp(C("#7f9a3e"), hue));
                    if (pick < 0.3f) return new("grass", 0.8f, 1.7f, C("#4f9a52").Lerp(C("#7aa84a"), hue));
                    if (pick < 0.335f) return new(rock, 0.5f, 1.8f, Colors.White);
                    if (pick < 0.37f) return new("urchin", 0.8f, 1.4f, Of(new[] { C("#6a4f9f"), C("#a04a6a") }, hue));
                    if (pick < 0.385f) return new("star", 1f, 1.8f, C("#ee7f3b"));
                    if (pick < 0.41f) return new("anemone", 0.8f, 1.5f, Of(SeaGardenMeshes.SoftTints, hue));
                    return default;
                case WorldLayout.SeaFloor.Sand:
                    if (garden > 0.52f && flat > 0.85f && pick < 0.55f) return new("grass", 0.6f, 1.3f, C("#62b060").Lerp(C("#9cc05a"), hue));
                    if (pick > 0.97f) return new("star", 0.9f, 1.8f, Of(new[] { C("#ee7f3b"), C("#e0506a"), C("#f0c050") }, hue));
                    if (pick > 0.93f) return new("shell", 0.9f, 1.9f, Of(new[] { C("#ffd9c8"), C("#f6e6c8"), C("#e8b8c8") }, hue));
                    if (pick > 0.923f) return new(rock, 0.4f, 1.1f, Colors.White);
                    if (pick > 0.916f) return new(coralId, 0.7f, 1.2f, coral);
                    return default;
                default:
                    if (garden > 0.44f)
                    {
                        if (pick < 0.09f) return new("fan", 0.8f, 1.8f, Of(SeaGardenMeshes.FanTints, hue));
                        if (pick < 0.16f) return new("tubes", 0.7f, 1.7f, Of(new[] { C("#f0cf40"), C("#e0704a"), C("#b080e0") }, hue));
                        if (pick < 0.22f) return new("anemone", 0.9f, 1.9f, Of(SeaGardenMeshes.SoftTints, hue));
                        if (pick < 0.26f) return new(coralId, 0.7f, 1.4f, coral);
                        if (pick < 0.28f && depth > 4f) return new(kelp, 0.6f, 1.4f, C("#5f8f3e"));
                    }
                    if (pick > 0.95f) return new(rock, 0.5f, 2f, Colors.White);
                    if (pick > 0.93f) return new("urchin", 0.8f, 1.4f, C("#6a4f9f"));
                    return default;
            }
        }

        /// <summary>What is planted now, for sea_life: cells and plants standing, and the triangles they come to.</summary>
        public JsonObject Report()
        {
            int n = 0; long tris = 0;
            foreach (var c in cells.Values)
                if (c != null)
                    foreach (var m in c.GetChildren().OfType<MultiMeshInstance3D>()) { int k = m.Multimesh.InstanceCount; n += k; tris += (long)k * plants[m.Name].Triangles; }
            return new JsonObject { ["cells"] = cells.Count, ["plants"] = n, ["triangles"] = tris };
        }
    }
}
