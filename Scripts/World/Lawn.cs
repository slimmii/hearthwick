// The short grass on every lawn and meadow, round the camera only: tiles of TileSize metres are planted as the camera
// comes near (one every few frames) and taken away behind it. A tile is one MultiMesh of tufts standing on the ground,
// each in the ground's own colour (Terrain.GroundLook), so the grass seems to grow out of what is painted there; the
// shader (Shaders/lawn.gdshader) shrinks it into the ground at the end of its reach. None grows where the ground is not
// grass, nor under or in anything solid (a house's floor, a crate, a bench: a ray down on every tuft of a tile that has
// something standing on it). It casts no shadow and is nobody's state. How dense it is comes from the graphics level
// (GraphicsPreset.Lawn, 0: none), how far it reaches from its Reach.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Mcp;

namespace Hearthwick.World
{
    [GameFeature("lawn", 325)]
    public sealed partial class Lawn : Node3D, IGameFeature, IMcpState
    {
        const float TileSize = 8f, FarthestReach = 34f;
        /// <summary>The tufts of a full tile.</summary>
        const int Most = 420;
        /// <summary>The colours are asked for on a grid of this many cells a side.</summary>
        const int Cells = 4;
        /// <summary>What stands in the way of grass (not the creatures' and the player's layers).</summary>
        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        static readonly List<(P2 At, float R)> bare = new();
        readonly List<(P2 At, float R)> near = new();
        /// <summary>No grass within r of a place: for what lies flat on the lawn and has nothing solid to it (a pond, flagstones).</summary>
        public static void KeepOff(P2 at, float r) { if (!bare.Contains((at, r))) bare.Add((at, r)); }

        /// <summary>It grows there again.</summary>
        public static void GrowAgain(P2 at, float r) => bare.Remove((at, r));

        sealed class Tile { public MultiMeshInstance3D Node; public bool Stale; public int Tufts; }

        readonly Dictionary<(int X, int Z), Tile> tiles = new();
        readonly List<(int X, int Z)> gone = new();
        readonly Stack<MultiMeshInstance3D> spare = new();
        GameWorld world;
        ArrayMesh tuft;
        ShaderMaterial mat;
        PhysicsRayQueryParameters3D ray;
        PhysicsShapeQueryParameters3D box;
        BoxShape3D boxShape;
        float density, reach;
        double worst;

        public void Init(GameWorld w)
        {
            world = w;
            if (DisplayServer.GetName() == "headless") { SetProcess(false); return; }
            tuft = Tuft();
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/lawn.gdshader") };
            mat.SetShaderParameter(Names.Of("noise_tex"), ProcTex.Get("noise"));
            tuft.SurfaceSetMaterial(0, mat);
            ray = new PhysicsRayQueryParameters3D { CollisionMask = Solid, HitFromInside = true };
            boxShape = new BoxShape3D();
            box = new PhysicsShapeQueryParameters3D { Shape = boxShape, CollisionMask = Solid };
            if (world.Terrain.Body != null) box.Exclude = [world.Terrain.Body.GetRid()];
            Events.On(Events.GroundChanged, o => { if (o is GroundChange ch) Stale(ch.X0, ch.Z0, ch.X1, ch.Z1); });
            void Changed(object o)
            {
                if (o is not LotNode lot) return;
                var p = lot.GlobalPosition;
                Stale(p.X - 45f, p.Z - 45f, p.X + 45f, p.Z + 45f);
            }
            Events.On(Events.LotChanged, Changed);
            Events.On(Events.LotBuilt, Changed);
        }

        /// <summary>Something was put down or taken away there: the tiles are planted anew.</summary>
        public void Stale(float x0, float z0, float x1, float z1)
        {
            foreach (var ((x, z), t) in tiles)
                if ((x + 1) * TileSize >= x0 && x * TileSize <= x1 && (z + 1) * TileSize >= z0 && z * TileSize <= z1) t.Stale = true;
        }

        public override void _Process(double delta)
        {
            var cam = world?.Cam?.Camera;
            if (cam == null || !cam.IsInsideTree()) return;
            var p = GraphicsFeature.Preset;
            if (p.Lawn != density || p.Reach != reach / FarthestReach)
            {
                density = p.Lawn; reach = FarthestReach * p.Reach;
                mat.SetShaderParameter(Names.Of("reach"), reach);
                Clear();
            }
            var at = cam.GlobalPosition;
            // (nothing to see from high up, under the water or in the dark of a cave)
            float up = at.Y - world.Terrain.HeightAt(at.X, at.Z);
            Visible = density > 0f && up is < 34f and > -1f;
            if (!Visible) return;
            int cx = Mathf.FloorToInt(at.X / TileSize), cz = Mathf.FloorToInt(at.Z / TileSize), r = Mathf.CeilToInt(reach / TileSize);
            foreach (var (k, t) in tiles)
                if (Math.Max(Math.Abs(k.X - cx), Math.Abs(k.Z - cz)) > r + 1) { Take(t); gone.Add(k); }
            foreach (var k in gone) tiles.Remove(k);
            gone.Clear();
            // the nearest one that is missing (or stale), one or two a frame
            for (int n = 0; n < 2; n++)
            {
                (int, int)? next = null; float best = float.MaxValue;
                for (int z = cz - r; z <= cz + r; z++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (tiles.TryGetValue((x, z), out var t) && !t.Stale) continue;
                        float dx = Mathf.Max(0f, Mathf.Abs((x + 0.5f) * TileSize - at.X) - TileSize * 0.5f), dz = Mathf.Max(0f, Mathf.Abs((z + 0.5f) * TileSize - at.Z) - TileSize * 0.5f);
                        float d = dx * dx + dz * dz;
                        if (d < reach * reach && d < best) { best = d; next = (x, z); }
                    }
                if (next == null) break;
                (int X, int Z) at2 = next.Value;
                if (tiles.Remove(at2, out var old)) Take(old);
                ulong t0 = Time.GetTicksUsec();
                tiles[at2] = Plant(at2.X, at2.Z);
                double ms = (Time.GetTicksUsec() - t0) / 1000.0;
                worst = Math.Max(worst, ms);
                if (ms > 1.2) break;
            }
        }

        void Take(Tile t)
        {
            if (t.Node == null) return;
            t.Node.Visible = false;
            spare.Push(t.Node);
            t.Node = null;
        }

        void Clear() { foreach (var t in tiles.Values) Take(t); tiles.Clear(); }

        Tile Plant(int tx, int tz)
        {
            var tile = new Tile();
            float x0 = tx * TileSize, z0 = tz * TileSize;
            if (!WorldLayout.Inside(x0, z0, 12f)) return tile;
            var hf = world.Terrain.HF;
            Span<Terrain.GroundLook> looks = stackalloc Terrain.GroundLook[(Cells + 1) * (Cells + 1)];
            bool any = false; float lo = float.MaxValue, hi = float.MinValue;
            for (int j = 0; j <= Cells; j++)
                for (int i = 0; i <= Cells; i++)
                {
                    float x = x0 + i * TileSize / Cells, z = z0 + j * TileSize / Cells, h = hf.Height(x, z);
                    world.Terrain.GroundColor(x, z, h, hf.Slope(x, z), out _, out _, out var l);
                    looks[j * (Cells + 1) + i] = l;
                    any |= l.Grass > 0.4f;
                    lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                }
            if (!any) return tile;
            var space = GetWorld3D().DirectSpaceState;
            boxShape.Size = new Vector3(TileSize, hi - lo + 1.6f, TileSize);
            box.Transform = new Transform3D(Basis.Identity, new Vector3(x0 + TileSize * 0.5f, (lo + hi) * 0.5f + 0.4f, z0 + TileSize * 0.5f));
            bool built = space.IntersectShape(box, 1).Count > 0;
            near.Clear();
            foreach (var (c, r) in bare) if (c.X > x0 - r && c.X < x0 + TileSize + r && c.Z > z0 - r && c.Z < z0 + TileSize + r) near.Add((c, r));
            var rnd = new Random(tx * 73856093 ^ tz * 19349663);
            int most = Mathf.RoundToInt(Most * density), count = 0;
            var buf = new float[most * 16];
            float R() => (float)rnd.NextDouble();
            for (int n = 0; n < most; n++)
            {
                // (evenly spread: a jittered grid walked in a stride, so fewer of them are still all over the tile)
                float gx = R() * TileSize, gz = (n + R()) / most * TileSize, keep = R(), size = R(), turn = R() * Mathf.Tau, tone = R();
                float fx = gx / TileSize * Cells, fz = gz / TileSize * Cells;
                int ix = Math.Min((int)fx, Cells - 1), iz = Math.Min((int)fz, Cells - 1);
                fx -= ix; fz -= iz;
                ref var a = ref looks[iz * (Cells + 1) + ix]; ref var b = ref looks[iz * (Cells + 1) + ix + 1];
                ref var c = ref looks[(iz + 1) * (Cells + 1) + ix]; ref var d = ref looks[(iz + 1) * (Cells + 1) + ix + 1];
                float Mix(float p, float q, float s, float t) => Mathf.Lerp(Mathf.Lerp(p, q, fx), Mathf.Lerp(s, t, fx), fz);
                float grass = Mix(a.Grass, b.Grass, c.Grass, d.Grass);
                if (keep > Mathf.SmoothStep(0.35f, 0.8f, grass)) continue;
                float road = Mix(a.Road, b.Road, c.Road, d.Road), cobble = Mix(a.Cobble, b.Cobble, c.Cobble, d.Cobble);
                float off = Terrain.EdgeReach - Mathf.Max(road, cobble);
                if (off < -0.6f) continue;
                float x = x0 + gx, z = z0 + gz, h = hf.Height(x, z);
                bool kept = false;
                foreach (var (q, r) in near) kept |= (new P2(x, z) - q).Length < r;
                if (kept) continue;
                if (built)
                {
                    ray.From = new Vector3(x, h + 1.3f, z); ray.To = new Vector3(x, h + 0.09f, z);
                    // (let go of at once, as in Rays: there are dozens a frame while one rides)
                    using var hit = space.IntersectRay(ray);
                    if (hit.Count > 0) continue;
                }
                var up = hf.Normal(x, z);
                var basis = new Basis(new Quaternion(Vector3.Up, new Vector3(up.X, up.Y, up.Z).Normalized())) * new Basis(Vector3.Up, turn);
                float wide = 0.85f + 0.35f * size, tall = 0.7f + 0.6f * size * size;
                int o = count++ * 16;
                var bx = basis.X * wide; var by = basis.Y * tall; var bz = basis.Z * wide;
                buf[o] = bx.X; buf[o + 1] = by.X; buf[o + 2] = bz.X; buf[o + 3] = gx;
                buf[o + 4] = bx.Y; buf[o + 5] = by.Y; buf[o + 6] = bz.Y; buf[o + 7] = h - lo - 0.015f;
                buf[o + 8] = bx.Z; buf[o + 9] = by.Z; buf[o + 10] = bz.Z; buf[o + 11] = gz;
                float shade = 0.95f + 0.1f * tone;
                buf[o + 12] = Mix(a.Bare.R, b.Bare.R, c.Bare.R, d.Bare.R) * shade;
                buf[o + 13] = Mix(a.Bare.G, b.Bare.G, c.Bare.G, d.Bare.G) * shade;
                buf[o + 14] = Mix(a.Bare.B, b.Bare.B, c.Bare.B, d.Bare.B) * shade;
                buf[o + 15] = off;
            }
            if (count == 0) return tile;
            if (!spare.TryPop(out var node))
            {
                node = new MultiMeshInstance3D
                {
                    Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = tuft },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                AddChild(node);
            }
            var mm = node.Multimesh;
            if (mm.InstanceCount != most) mm.InstanceCount = most;
            mm.Buffer = buf;
            mm.VisibleInstanceCount = count;
            node.Position = new Vector3(x0, lo, z0);
            node.CustomAabb = new Aabb(new Vector3(-0.3f, -0.1f, -0.3f), new Vector3(TileSize + 0.6f, hi - lo + 0.6f, TileSize + 0.6f));
            node.Visible = true;
            tile.Node = node; tile.Tufts = count;
            return tile;
        }

        /// <summary>A tuft: blades in two rings leaning outward, each bent once (UV.y: how far up the blade, UV.x: which).</summary>
        static ArrayMesh Tuft()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
            const int blades = 9;
            for (int k = 0; k < blades; k++)
            {
                bool inner = k % 3 == 0;
                float a = k * 2.4f, r = inner ? 0.03f : 0.09f + 0.035f * (k % 4), high = (inner ? 0.19f : 0.13f) * (0.85f + 0.12f * (k * 7 % 4)), lean = inner ? 0.035f : 0.075f, w = 0.0125f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                // (the blade's flat side looks wherever: turned a little off its lean)
                var s = new Vector3(Mathf.Cos(a + 1.1f + k), 0, Mathf.Sin(a + 1.1f + k)) * w;
                Vector3 foot = d * r, mid = foot + d * lean * 0.35f + Vector3.Up * high * 0.55f, tip = foot + d * lean + Vector3.Up * high;
                int i = v.Count; float id = (k * 5 % blades) / (float)blades;
                v.Add(foot - s); v.Add(foot + s); v.Add(mid - s * 0.8f); v.Add(mid + s * 0.8f); v.Add(tip);
                for (int j = 0; j < 5; j++) n.Add(Vector3.Up);
                uv.Add(new(id, 0)); uv.Add(new(id, 0)); uv.Add(new(id, 0.55f)); uv.Add(new(id, 0.55f)); uv.Add(new(id, 1));
                foreach (int j in new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3 }) idx.Add(i + j);
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = n.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arrays[(int)Mesh.ArrayType.Index] = idx.ToArray();
            var mesh = new ArrayMesh();
            PlainMeshes.AddSurface(mesh, arrays);
            return mesh;
        }

        string IMcpState.StateKey => "lawn";
        JsonNode IMcpState.McpState()
        {
            int tufts = 0;
            foreach (var t in tiles.Values) tufts += t.Tufts;
            return new JsonObject { ["tiles"] = tiles.Count, ["tufts"] = tufts, ["density"] = density, ["reach_m"] = reach, ["worst_ms"] = Math.Round(worst, 2) };
        }
    }
}
