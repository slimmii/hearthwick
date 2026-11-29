// The ground's meshes (16 x 16 chunks of 64 m, painted with vertex colours: meadow greens, sand at the water, rock on
// steep slopes, snow on the peaks, dirt roads, a cobbled plaza), its collision (one HeightMapShape3D) and the water
// (a sheet at the lake level and a ribbon along the river).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public sealed partial class Terrain : Node3D
    {
        public const uint LayerWorld = 1, LayerBuilding = 2, LayerPlayer = 4, LayerCreature = 8, LayerProp = 16;
        /// <summary>Building parts that are hidden (the floors above the player inside a house): solid for walkers, not for the camera.</summary>
        public const uint LayerHidden = 32;
        public const int ChunkCells = 32;

        public Heightfield HF { get; private set; }
        ShaderMaterial groundMat, waterMat;

        public void Build(Heightfield hf)
        {
            HF = hf;
            groundMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/terrain.gdshader") };
            groundMat.SetShaderParameter("noise_tex", ProcTex.Get("noise"));
            groundMat.SetShaderParameter("cobble_tex", ProcTex.Get("cobble"));
            int chunks = (hf.N - 1) / ChunkCells;
            // the vertex data in parallel (pure functions of the heightfield), the meshes on the main thread
            var data = new ChunkData[chunks * chunks];
            System.Threading.Tasks.Parallel.For(0, chunks * chunks, i => data[i] = ChunkArrays(i % chunks, i / chunks));
            for (int i = 0; i < data.Length; i++) AddChild(ChunkMesh(data[i]));
            BuildCollision();
            BuildWater();
        }

        sealed class ChunkData { public int Cx, Cz; public Vector3[] V, N; public Color[] C; public int[] I; }

        ChunkData ChunkArrays(int cx, int cz)
        {
            int n = ChunkCells + 1;
            var verts = new Vector3[n * n];
            var norms = new Vector3[n * n];
            var cols = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int ix = cx * ChunkCells + i, iz = cz * ChunkCells + j;
                    float x = Heightfield.ToWorld(ix), z = Heightfield.ToWorld(iz);
                    float h = HF.Sample(ix, iz);
                    verts[j * n + i] = new Vector3(x, h, z);
                    float hx = HF.Sample(ix + 1, iz) - HF.Sample(ix - 1, iz), hz = HF.Sample(ix, iz + 1) - HF.Sample(ix, iz - 1);
                    var nrm = new Vector3(-hx, 2 * WorldLayout.Cell, -hz).Normalized();
                    norms[j * n + i] = nrm;
                    cols[j * n + i] = GroundColor(x, z, h, 1f - nrm.Y);
                }
            var idx = new List<int>(ChunkCells * ChunkCells * 6);
            for (int j = 0; j < ChunkCells; j++)
                for (int i = 0; i < ChunkCells; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    // triangles (00,10,11) and (00,11,01), clockwise seen from above (Godot's front faces)
                    idx.Add(a); idx.Add(b); idx.Add(d);
                    idx.Add(a); idx.Add(d); idx.Add(c);
                }
            return new ChunkData { Cx = cx, Cz = cz, V = verts, N = norms, C = cols, I = idx.ToArray() };
        }

        MeshInstance3D ChunkMesh(ChunkData d)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = d.V;
            arrays[(int)Mesh.ArrayType.Normal] = d.N;
            arrays[(int)Mesh.ArrayType.Color] = d.C;
            arrays[(int)Mesh.ArrayType.Index] = d.I;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, groundMat);
            return new MeshInstance3D { Mesh = mesh, Name = $"Chunk_{d.Cx}_{d.Cz}" };
        }

        static Color C(string h) => Color.FromHtml(h);
        static readonly Color GrassA = C("#74bb55"), GrassB = C("#8fc659"), Meadow = C("#a9c964"), Forest = C("#5a9f4a");
        static readonly Color Sand = C("#e9d9a2"), Bed = C("#b7a77e"), Rock = C("#a29d93"), RockDark = C("#86817a"), Snow = C("#f6f6f1");
        static readonly Color Dirt = C("#cfa86d"), Cobble = C("#cbbfa8"), LotGround = C("#8fca62");
        static readonly Color GrassDeep = C("#5ea547"), GrassSun = C("#a8d06a"), ForestFloor = C("#5b9446");
        static readonly Color FieldSoil = C("#a37a50"), FieldSoilDark = C("#8a6442"), FieldGrain = C("#d8b866"), Trodden = C("#b9a06a");

        /// <summary>The painted colour of the ground at a point; alpha &lt; 1 = cobbles.</summary>
        public Color GroundColor(float x, float z, float h, float slope)
        {
            var p = new P2(x, z);
            float n1 = Noise.Fbm(x / 90f, z / 90f, 77, 3) * 0.5f + 0.5f;
            float n2 = Noise.Fbm(x / 26f, z / 26f, 78, 2) * 0.5f + 0.5f;
            var c = GrassA.Lerp(GrassB, n1);
            c = c.Lerp(Meadow, Noise.Smooth(0.62f, 0.8f, n2) * 0.7f);
            c = c.Lerp(Forest, Noise.Smooth(0.55f, 0.75f, Noise.Fbm(x / 140f, z / 140f, 12, 3) * 0.5f + 0.5f) * 0.6f);
            // softer grass patches (darker and sunnier blotches) so open ground is not one flat green, and a deeper
            // floor under the forests (the vegetation's forest noise)
            float n3 = Noise.Fbm(x / 13f, z / 13f, 79, 2) * 0.5f + 0.5f;
            c = c.Lerp(GrassDeep, Noise.Smooth(0.56f, 0.78f, n3) * 0.38f);
            c = c.Lerp(GrassSun, Noise.Smooth(0.6f, 0.8f, 1f - n3) * 0.3f);
            float wood = Noise.Smooth(0.5f, 0.68f, Noise.Fbm(x / 170f, z / 170f, 404, 4) * 0.5f + 0.5f) * Noise.Smooth(70f, 140f, p.Length);
            c = c.Lerp(ForestFloor, wood * 0.45f);
            float alpha = 1f;

            // roads and the plaza
            float road = 0;
            foreach (var r in WorldLayout.Roads)
            {
                float d = WorldLayout.PolyDist(p, r.Points, out _);
                float wob = Noise.Fbm(x / 7f, z / 7f, 5, 2) * 0.6f;
                road = Math.Max(road, Noise.Smooth(r.Width * 0.5f + 0.9f, r.Width * 0.5f - 0.3f, d + wob));
            }
            c = c.Lerp(Dirt, road);
            float pd = p.Length;
            float plaza = Noise.Smooth(WorldLayout.PlazaRadius + 0.6f, WorldLayout.PlazaRadius - 0.6f, pd);
            if (plaza > 0) { c = c.Lerp(Cobble, plaza); alpha = 1f - plaza; }

            // lots: a tidier lawn
            foreach (var lot in WorldLayout.Lots)
            {
                float ld = WorldLayout.LotDist(p, lot);
                if (ld < 3f) c = c.Lerp(LotGround, Noise.Smooth(3f, 0f, ld) * 0.6f * (1f - road));
            }

            // farm fields: tilled earth (grain fields a golden stubble), soft at the edges; trodden earth on the set
            // pieces' yards (the windmill, the camp, the shepherd's hut)
            foreach (var f in WorldLayout.Fields)
            {
                var l = WorldLayout.FieldLocal(p, f);
                float inside = MathF.Min(f.W * 0.5f + 1.2f - MathF.Abs(l.X), f.D * 0.5f + 1.2f - MathF.Abs(l.Z));
                if (inside <= 0) continue;
                bool grain = f.Crop is "wheat" or "barley";
                var soil = grain ? FieldGrain.Lerp(FieldSoil, 0.25f + n2 * 0.3f) : FieldSoil.Lerp(FieldSoilDark, n2);
                // furrows along the field's width (wide enough for the 2 m terrain vertices to show)
                float furrow = 0.5f + 0.5f * MathF.Cos(l.Z / 6f * MathF.Tau);
                soil = soil.Lerp(grain ? FieldGrain.Darkened(0.12f) : FieldSoilDark.Darkened(0.1f), furrow * 0.35f);
                c = c.Lerp(soil, Noise.Smooth(0f, 2.2f, inside) * 0.9f * (1f - road));
            }
            foreach (var s in WorldLayout.Sites)
            {
                if (s.Id is "pasture" or "cow_pasture" or "picnic" or "dock" or "duck_pond") continue;
                float d = (p - s.Center).Length + (n2 - 0.5f) * 3f;
                if (d < s.Radius) c = c.Lerp(Trodden, Noise.Smooth(s.Radius, s.Radius * 0.45f, d) * 0.7f);
            }

            // water edges
            float water = HF.WaterAt(x, z);
            float wl = float.IsNaN(water) ? Math.Max(WorldLayout.WaterLevel, NearRiverLevel(p)) : water;
            float above = h - wl;
            if (above < 1.2f) c = c.Lerp(Sand, Noise.Smooth(1.2f, 0.3f, above));
            if (above < -0.2f) c = c.Lerp(Bed, Noise.Smooth(-0.2f, -1.5f, above));

            // rock and snow
            float rock = Noise.Smooth(0.26f, 0.42f, slope + (n2 - 0.5f) * 0.08f);
            c = c.Lerp(Rock.Lerp(RockDark, n2), rock);
            if (h > 48f) c = c.Lerp(Rock.Lerp(RockDark, n1), Noise.Smooth(48f, 62f, h + n2 * 6f));
            if (h > 72f) c = c.Lerp(Snow, Noise.Smooth(72f, 80f, h + n1 * 8f) * (1f - rock * 0.6f));
            c.A = alpha;
            return c;
        }

        float NearRiverLevel(P2 p)
        {
            float d = WorldLayout.PolyDist(p, WorldLayout.River, out float along);
            return d < WorldLayout.RiverHalfWidth + 6f ? HF.RiverLevelAt(along) : -100f;
        }

        void BuildCollision()
        {
            int n = HF.N;
            var data = new float[n * n];
            // uniform scale 2 (a heightmap shape's cells are 1 unit): heights halved
            for (int i = 0; i < data.Length; i++) data[i] = HF.H[i] * 0.5f;
            var shape = new HeightMapShape3D { MapWidth = n, MapDepth = n, MapData = data };
            var body = new StaticBody3D { Name = "TerrainBody", CollisionLayer = LayerWorld, CollisionMask = 0 };
            var cs = new CollisionShape3D { Shape = shape, Scale = new Vector3(WorldLayout.Cell, WorldLayout.Cell, WorldLayout.Cell) };
            body.AddChild(cs);
            AddChild(body);
        }

        void BuildWater()
        {
            waterMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/water.gdshader") };
            waterMat.SetShaderParameter("noise_tex", ProcTex.Get("noise"));
            // the lake / low ground sheet: one big subdivided plane at the water level
            var plane = new PlaneMesh { Size = new Vector2(WorldLayout.HalfSize * 2.2f, WorldLayout.HalfSize * 2.2f), SubdivideWidth = 96, SubdivideDepth = 96 };
            var sheet = new MeshInstance3D { Mesh = plane, MaterialOverride = waterMat, Name = "WaterSheet", Position = new Vector3(0, HF.LakeLevel, 0) };
            sheet.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(sheet);

            // the river ribbon: quads every RiverStep metres at the river's level
            var b = new MeshBuilder(waterMat);
            float len = WorldLayout.PolyLength(WorldLayout.River);
            float hw = WorldLayout.RiverHalfWidth + 2.5f;
            Vector3 prevL = default, prevR = default;
            bool has = false;
            for (float s = 0; s <= len; s += 2f)
            {
                var p = WorldLayout.PolyAt(WorldLayout.River, s);
                var q = WorldLayout.PolyAt(WorldLayout.River, Math.Min(len, s + 2f));
                var dir = q - p;
                if (dir.Length < 1e-3f) dir = p - WorldLayout.PolyAt(WorldLayout.River, s - 2f);
                float dl = dir.Length;
                var side = new P2(-dir.Z / dl, dir.X / dl);
                float y = HF.RiverLevelAt(s);
                if (y <= HF.LakeLevel + 0.02f) { has = false; continue; }
                var L = new Vector3(p.X + side.X * hw, y, p.Z + side.Z * hw);
                var R = new Vector3(p.X - side.X * hw, y, p.Z - side.Z * hw);
                if (has) b.Quad(prevL, L, R, prevR, Colors.White, Vector3.Up, new[] { Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero });
                prevL = L; prevR = R; has = true;
            }
            var river = b.ToInstance("River", shadows: false);
            AddChild(river);
            // the spring pond
            var pond = new MeshInstance3D
            {
                Name = "SpringPond", MaterialOverride = waterMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Mesh = new CylinderMesh { TopRadius = WorldLayout.SpringPondRadius + 2.5f, BottomRadius = WorldLayout.SpringPondRadius + 2.5f, Height = 0.02f, RadialSegments = 32, Rings = 1 },
                Position = new Vector3(WorldLayout.SpringPond.X, HF.RiverLevel[0], WorldLayout.SpringPond.Z),
            };
            AddChild(pond);
        }

        // ---- queries

        public float HeightAt(float x, float z) => HF.Height(x, z);
        public float HeightAt(Vector3 p) => HF.Height(p.X, p.Z);
        public Vector3 OnGround(float x, float z) => new(x, HF.Height(x, z), z);
        public Vector3 NormalAt(float x, float z) { var n = HF.Normal(x, z); return new Vector3(n.X, n.Y, n.Z); }
        public float WaterAt(float x, float z) => HF.WaterAt(x, z);
    }
}
