// The ground's meshes (32 x 32 chunks of 64 m, painted with vertex colours: meadow greens, sand at the water and along
// the beaches, rock on steep slopes and cliffs, snow on the peaks, dirt roads, cobbled plazas and streets, the railway's
// gravel bed and paved platforms), its collision (one HeightMapShape3D) and the water (a sheet at sea level that runs on
// to the horizon, and a ribbon along every river).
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
        readonly Dictionary<(int, int), (MeshInstance3D Near, MeshInstance3D Far)> chunkNodes = new();
        HeightMapShape3D heightShape;
        float[] heightData;

        public void Build(Heightfield hf)
        {
            HF = hf;
            groundMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/terrain.gdshader") };
            groundMat.SetShaderParameter("noise_tex", ProcTex.Get("noise"));
            groundMat.SetShaderParameter("cobble_tex", ProcTex.Get("cobble"));
            int chunks = (hf.N - 1) / ChunkCells;
            // the vertex data in parallel (pure functions of the heightfield), the meshes on the main thread
            var data = new ChunkData[chunks * chunks];
            var far = new ChunkData[chunks * chunks];
            System.Threading.Tasks.Parallel.For(0, chunks * chunks, i => { data[i] = ChunkArrays(i % chunks, i / chunks); far[i] = FarArrays(data[i]); });
            for (int i = 0; i < data.Length; i++)
            {
                var near = ChunkMesh(data[i]);
                near.VisibilityRangeEnd = FarFrom; near.VisibilityRangeEndMargin = 24f;
                AddChild(near);
                var lo = ChunkMesh(far[i]);
                lo.Name += "_far";
                lo.VisibilityRangeBegin = FarFrom; lo.VisibilityRangeBeginMargin = 24f;
                lo.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                AddChild(lo);
                chunkNodes[(data[i].Cx, data[i].Cz)] = (near, lo);
            }
            BuildCollision();
            BuildWater();
        }

        /// <summary>Redraws the ground over a range of heightfield samples (inclusive) after their heights changed: the chunks
        /// that hold them or their neighbours (normals look one sample further), and the collision (with collision=false
        /// only once CommitCollision is called).</summary>
        public void Refresh((int X0, int Z0, int X1, int Z1) r, bool collision = true)
        {
            int chunks = (HF.N - 1) / ChunkCells;
            int cx0 = Math.Max(0, (r.X0 - 2) / ChunkCells), cx1 = Math.Min(chunks - 1, (r.X1 + 1) / ChunkCells);
            int cz0 = Math.Max(0, (r.Z0 - 2) / ChunkCells), cz1 = Math.Min(chunks - 1, (r.Z1 + 1) / ChunkCells);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    if (!chunkNodes.TryGetValue((cx, cz), out var nodes)) continue;
                    var d = ChunkArrays(cx, cz);
                    nodes.Near.Mesh = ChunkArrayMesh(d);
                    nodes.Far.Mesh = ChunkArrayMesh(FarArrays(d));
                }
            if (heightShape == null) return;
            int n = HF.N;
            for (int iz = r.Z0; iz <= r.Z1; iz++)
                for (int ix = r.X0; ix <= r.X1; ix++) heightData[iz * n + ix] = HF.H[iz * n + ix] * 0.5f;
            if (collision) CommitCollision();
        }

        /// <summary>Hands the heights Refresh copied to the physics (the whole shape is rebuilt: ~0.1 s, so batch it).</summary>
        public void CommitCollision()
        {
            if (heightShape == null) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            heightShape.MapData = heightData;
            if (sw.ElapsedMilliseconds > 20) GD.Print($"[terrain] collision updated in {sw.ElapsedMilliseconds} ms");
        }

        sealed class ChunkData { public int Cx, Cz; public Vector3[] V, N; public Color[] C; public int[] I; }

        /// <summary>Past this distance a chunk is drawn from a mesh with a quarter of the vertices per side.</summary>
        static readonly float FarFrom = Core.Args.Has("no-terrain-lod") ? 1e6f : 420f;
        const int FarStep = 4;

        /// <summary>The low-detail version of a chunk: every FarStep-th vertex, and a skirt hanging down from its rim so no
        /// gap shows where it meets a detailed neighbour.</summary>
        static ChunkData FarArrays(ChunkData d)
        {
            int n = ChunkCells + 1, m = ChunkCells / FarStep + 1;
            var v = new List<Vector3>(m * m + 4 * m); var nr = new List<Vector3>(); var c = new List<Color>(); var idx = new List<int>();
            for (int j = 0; j < m; j++)
                for (int i = 0; i < m; i++)
                {
                    int k = (j * FarStep) * n + i * FarStep;
                    v.Add(d.V[k]); nr.Add(d.N[k]); c.Add(d.C[k]);
                }
            for (int j = 0; j + 1 < m; j++)
                for (int i = 0; i + 1 < m; i++)
                {
                    int a = j * m + i, b = a + 1, cc = a + m, dd = cc + 1;
                    idx.Add(a); idx.Add(b); idx.Add(dd);
                    idx.Add(a); idx.Add(dd); idx.Add(cc);
                }
            // the skirt: the rim walked round, each vertex copied 4 m lower
            var rim = new List<int>();
            for (int i = 0; i < m - 1; i++) rim.Add(i);
            for (int j = 0; j < m - 1; j++) rim.Add(j * m + m - 1);
            for (int i = m - 1; i > 0; i--) rim.Add((m - 1) * m + i);
            for (int j = m - 1; j > 0; j--) rim.Add(j * m);
            int start = v.Count;
            foreach (int r in rim) { v.Add(v[r] + Vector3.Down * 4f); nr.Add(nr[r]); c.Add(c[r]); }
            for (int k = 0; k < rim.Count; k++)
            {
                int a = rim[k], b = rim[(k + 1) % rim.Count], al = start + k, bl = start + (k + 1) % rim.Count;
                // both windings: the skirt is seen from outside the chunk
                idx.Add(a); idx.Add(bl); idx.Add(b); idx.Add(a); idx.Add(al); idx.Add(bl);
                idx.Add(a); idx.Add(b); idx.Add(bl); idx.Add(a); idx.Add(bl); idx.Add(al);
            }
            return new ChunkData { Cx = d.Cx, Cz = d.Cz, V = v.ToArray(), N = nr.ToArray(), C = c.ToArray(), I = idx.ToArray() };
        }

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

        MeshInstance3D ChunkMesh(ChunkData d) => new() { Mesh = ChunkArrayMesh(d), Name = $"Chunk_{d.Cx}_{d.Cz}" };

        ArrayMesh ChunkArrayMesh(ChunkData d)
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
            return mesh;
        }

        static Color C(string h) => Color.FromHtml(h);
        static readonly Color GrassA = C("#74bb55"), GrassB = C("#8fc659"), Meadow = C("#a9c964"), Forest = C("#5a9f4a");
        static readonly Color Sand = C("#e9d9a2"), Bed = C("#b7a77e"), Rock = C("#a29d93"), RockDark = C("#86817a"), Snow = C("#f6f6f1");
        static readonly Color Dirt = C("#cfa86d"), Cobble = C("#cbbfa8"), LotGround = C("#8fca62");
        static readonly Color GrassDeep = C("#5ea547"), GrassSun = C("#a8d06a"), ForestFloor = C("#5b9446");
        static readonly Color FieldSoil = C("#a37a50"), FieldSoilDark = C("#8a6442"), FieldGrain = C("#d8b866"), Trodden = C("#b9a06a");
        static readonly Color Ballast = C("#a89c8a"), BallastDark = C("#8e8476"), Paving = C("#c9bea9");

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

            // roads and the plazas (town streets are cobbled)
            float road = 0, cobble = 0;
            float rd = WorldLayout.RoadEdgeDist(p, out var nearRoad);
            if (nearRoad != null && rd < 1.5f)
            {
                float wob = Noise.Fbm(x / 7f, z / 7f, 5, 2) * 0.6f;
                road = Noise.Smooth(0.9f, -0.3f, rd + wob);
                if (nearRoad.Cobbled) cobble = Noise.Smooth(0.3f, -0.5f, rd);
            }
            c = c.Lerp(Dirt, road);
            float pd = WorldLayout.PlazaEdgeDist(p, out _);
            float plaza = Noise.Smooth(0.6f, -0.6f, pd);
            cobble = MathF.Max(cobble, plaza);
            if (cobble > 0) { c = c.Lerp(Cobble, cobble); alpha = 1f - cobble; }

            // lots: a tidier lawn
            var lot = WorldLayout.NearestLot(p, out float ld);
            if (lot != null && ld < 3f) c = c.Lerp(LotGround, Noise.Smooth(3f, 0f, ld) * 0.6f * (1f - road));

            // farm fields: tilled earth (grain fields a golden stubble), soft at the edges; trodden earth on the set
            // pieces' yards (the windmill, the camp, the shepherd's hut, the harbour, the lighthouse)
            var f = WorldLayout.FieldAt(p, 1.2f);
            if (f != null)
            {
                var l = WorldLayout.FieldLocal(p, f);
                float inside = MathF.Min(f.W * 0.5f + 1.2f - MathF.Abs(l.X), f.D * 0.5f + 1.2f - MathF.Abs(l.Z));
                bool grain = f.Crop is "wheat" or "barley";
                var soil = grain ? FieldGrain.Lerp(FieldSoil, 0.25f + n2 * 0.3f) : FieldSoil.Lerp(FieldSoilDark, n2);
                // furrows along the field's width (wide enough for the 2 m terrain vertices to show)
                float furrow = 0.5f + 0.5f * MathF.Cos(l.Z / 6f * MathF.Tau);
                soil = soil.Lerp(grain ? FieldGrain.Darkened(0.12f) : FieldSoilDark.Darkened(0.1f), furrow * 0.35f);
                c = c.Lerp(soil, Noise.Smooth(0f, 2.2f, inside) * 0.9f * (1f - road));
            }
            var site = WorldLayout.SiteAt(p, 0f);
            if (site != null && site.Kind is not ("pasture" or "cow_pasture" or "picnic" or "dock" or "duck_pond" or "harbour"))
            {
                float d = (p - site.Center).Length + (n2 - 0.5f) * 3f;
                if (d < site.Radius) c = c.Lerp(Trodden, Noise.Smooth(site.Radius, site.Radius * 0.45f, d) * 0.7f);
            }

            // the railway: a gravel bed under the sleepers, paving on the station platforms
            if (WorldLayout.RailSide(p, out float raild, out float along, out int side) && raild < Railway.BedHalfWidth + 1.4f + StationSite.PlatformWidth + 1f)
            {
                var st = WorldGen.StationAt(along, WorldLayout.Rail);
                if (st != null && side == st.Side && raild > StationSite.EdgeOffset - 0.2f && raild < StationSite.EdgeOffset + StationSite.PlatformWidth + 0.3f)
                {
                    c = c.Lerp(Paving, 0.95f);
                    alpha = MathF.Min(alpha, 0.15f);
                }
                else if (!HF.OnRailBridge(along))
                {
                    float bed = Noise.Smooth(Railway.BedHalfWidth + 1.2f, Railway.BedHalfWidth - 0.2f, raild + (n2 - 0.5f) * 0.6f);
                    c = c.Lerp(Ballast.Lerp(BallastDark, n1), bed * 0.9f);
                }
            }

            // water edges: sand at the lake and the rivers, a wide beach along the sea
            float water = HF.WaterAt(x, z);
            float wl = float.IsNaN(water) ? Math.Max(WorldLayout.WaterLevel, NearRiverLevel(p)) : water;
            float above = h - wl;
            if (above < 1.2f) c = c.Lerp(Sand, Noise.Smooth(1.2f, 0.3f, above));
            float coast = WorldLayout.CoastDist(x, z);
            if (coast < 55f && slope < 0.3f) c = c.Lerp(Sand, Noise.Smooth(2.4f + n1 * 1.2f, 1.0f, h) * Noise.Smooth(55f, 20f, coast));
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
            float d = WorldLayout.RiverDist(p, out var river, out float along);
            return river != null && d < river.HalfWidthAt(along) + 6f ? HF.RiverLevelAt(river, along) : -100f;
        }

        void BuildCollision()
        {
            int n = HF.N;
            var data = new float[n * n];
            // uniform scale 2 (a heightmap shape's cells are 1 unit): heights halved
            for (int i = 0; i < data.Length; i++) data[i] = HF.H[i] * 0.5f;
            var shape = new HeightMapShape3D { MapWidth = n, MapDepth = n, MapData = data };
            heightShape = shape;
            heightData = data;
            var body = new StaticBody3D { Name = "TerrainBody", CollisionLayer = LayerWorld, CollisionMask = 0 };
            var cs = new CollisionShape3D { Shape = shape, Scale = new Vector3(WorldLayout.Cell, WorldLayout.Cell, WorldLayout.Cell) };
            body.AddChild(cs);
            AddChild(body);
        }

        void BuildWater()
        {
            waterMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/water.gdshader") };
            waterMat.SetShaderParameter("noise_tex", ProcTex.Get("noise"));
            // the sea / lake / low ground sheet: a subdivided plane over the world at the water level, and a coarse one far
            // past the edges so the sea runs on to the horizon
            var plane = new PlaneMesh { Size = new Vector2(WorldLayout.HalfSize * 2.1f, WorldLayout.HalfSize * 2.1f), SubdivideWidth = 128, SubdivideDepth = 128 };
            var sheet = new MeshInstance3D { Mesh = plane, MaterialOverride = waterMat, Name = "WaterSheet", Position = new Vector3(0, HF.LakeLevel, 0) };
            sheet.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(sheet);
            // the far sea: a frame around the sheet (not under it, so the two never fight over the same pixels)
            var ob = new MeshBuilder(waterMat);
            float a = WorldLayout.HalfSize * 1.05f, o = 5000f, y0 = HF.LakeLevel;
            var noUv = new[] { Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero };
            void Q(float x0, float z0, float x1, float z1) =>
                ob.Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Colors.White, Vector3.Up, noUv);
            Q(-o, -o, o, -a); Q(-o, a, o, o); Q(-o, -a, -a, a); Q(a, -a, o, a);
            AddChild(ob.ToInstance("Ocean", shadows: false));

            // the rivers: ribbons at their water level (where it is above the lake / sea, which the sheet already covers)
            var b = new MeshBuilder(waterMat);
            foreach (var r in WorldLayout.Rivers)
            {
                float len = r.Length;
                Vector3 prevL = default, prevR = default;
                bool has = false;
                for (float s = 0; s <= len; s += 2f)
                {
                    var p = WorldLayout.PolyAt(r.Points, s);
                    var dir = WorldLayout.PolyDir(r.Points, s);
                    var side = dir.Right;
                    float hw = r.HalfWidthAt(s) + 2.5f;
                    float y = HF.RiverLevelAt(r, s);
                    if (y <= HF.LakeLevel + 0.02f) { has = false; continue; }
                    var L = new Vector3(p.X - side.X * hw, y, p.Z - side.Z * hw);
                    var R = new Vector3(p.X + side.X * hw, y, p.Z + side.Z * hw);
                    if (has) b.Quad(prevL, L, R, prevR, Colors.White, Vector3.Up, new[] { Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero });
                    prevL = L; prevR = R; has = true;
                }
                // the spring pond
                if (r.SpringRadius > 0)
                    AddChild(new MeshInstance3D
                    {
                        Name = "SpringPond_" + r.Index, MaterialOverride = waterMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                        Mesh = new CylinderMesh { TopRadius = r.SpringRadius + 2.5f, BottomRadius = r.SpringRadius + 2.5f, Height = 0.02f, RadialSegments = 32, Rings = 1 },
                        Position = new Vector3(r.Spring.X, HF.SpringLevel(r), r.Spring.Z),
                    });
            }
            AddChild(b.ToInstance("Rivers", shadows: false));
        }

        // ---- queries

        public float HeightAt(float x, float z) => HF.Height(x, z);
        public float HeightAt(Vector3 p) => HF.Height(p.X, p.Z);
        public Vector3 OnGround(float x, float z) => new(x, HF.Height(x, z), z);
        public Vector3 NormalAt(float x, float z) { var n = HF.Normal(x, z); return new Vector3(n.X, n.Y, n.Z); }
        public float WaterAt(float x, float z) => HF.WaterAt(x, z);
    }
}
