// The ground's meshes (32 x 44 chunks of 64 m, painted with vertex colours: meadow greens, sand at the water and along
// the beaches, rock on steep slopes and cliffs, snow on the peaks, dirt roads, cobbled plazas and streets, the railway's
// gravel bed and paved platforms), its collision (one HeightMapShape3D) and the water (a sheet at sea level that runs on
// to the horizon, and a ribbon along every river). Where a cave of the mountains opens (Caves/Model/CaveLayout.cs) the
// ground has a hole: its cells are left out of the mesh (a skirt hangs from the hole's rim) and its samples out of the
// collision, and the cave's own mesh brings the ground back there (Caves/CavesFeature.cs).
using System;
using System.Collections.Generic;
using System.Linq;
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
        /// <summary>The ground's collision body (the heightmap).</summary>
        public StaticBody3D Body { get; private set; }
        /// <summary>The ground's material (the caves' mouths draw their piece of ground with it).</summary>
        public ShaderMaterial GroundMaterial => groundMat;
        /// <summary>The caves whose mouths the ground has holes for (null with the caves turned off).</summary>
        public Hearthwick.Caves.CaveLayout Caves { get; private set; }
        ShaderMaterial groundMat, waterMat;
        readonly Dictionary<(int, int), (MeshInstance3D Near, MeshInstance3D Far)> chunkNodes = new();
        HeightMapShape3D heightShape;
        float[] heightData;

        /// <summary>Builds the ground, the sea and the collision at once (the loading screen goes by Prepare, AddRows, Finish).</summary>
        public void Build(Heightfield hf)
        {
            Prepare(hf);
            AddRows(0, ChunkRows - 1);
            Finish();
        }

        ChunkData[] prepNear, prepFar;
        int prepChunks;
        /// <summary>The rows of chunks (north to south) AddRows takes, once prepared.</summary>
        public int ChunkRows { get; private set; }

        /// <summary>What can be worked out without the engine, and so off the main thread: the caves, the chunks' vertex data
        /// (pure functions of the heightfield) and the waves.</summary>
        public void Prepare(Heightfield hf)
        {
            HF = hf;
            if (!Core.FeatureCatalog.Disabled.Contains("caves"))
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Caves = Hearthwick.Caves.CaveLayout.Get(hf);
                GD.Print($"[terrain] caves: {Hearthwick.Caves.CaveLayout.Report} ({sw.ElapsedMilliseconds} ms)");
            }
            prepChunks = (hf.NX - 1) / ChunkCells;
            ChunkRows = (hf.NZ - 1) / ChunkCells;
            var data = new ChunkData[prepChunks * ChunkRows];
            var far = new ChunkData[prepChunks * ChunkRows];
            int chunks = prepChunks;
            System.Threading.Tasks.Parallel.For(0, chunks * ChunkRows, i => { data[i] = ChunkArrays(i % chunks, i / chunks); far[i] = FarArrays(data[i]); });
            prepNear = data; prepFar = far;
            var ws = System.Diagnostics.Stopwatch.StartNew();
            Waves.Build(hf);
            GD.Print($"[terrain] waves built ({ws.ElapsedMilliseconds} ms)");
        }

        /// <summary>The meshes of rows z0..z1 of chunks (inclusive), on the main thread.</summary>
        public void AddRows(int z0, int z1)
        {
            if (groundMat == null)
            {
                groundMat = new ShaderMaterial { Shader = Mat.Surface("res://Shaders/terrain.gdshader") };
                groundMat.SetShaderParameter(Names.Of("noise_tex"), ProcTex.Get("noise"));
                groundMat.SetShaderParameter(Names.Of("ground_tex"), ProcTex.Ground);
                if (WorldLayout.Naga is NagaHold naga) groundMat.SetShaderParameter(Names.Of("drowned"), new Vector4(naga.Rock.X, naga.Rock.Z, NagaHold.BlackR, NagaHold.BlackR + 30f));
            }
            for (int i = Math.Max(0, z0) * prepChunks; i < Math.Min(ChunkRows, z1 + 1) * prepChunks; i++)
            {
                var near = ChunkMesh(prepNear[i]);
                AddChild(near);
                var lo = ChunkMesh(prepFar[i]);
                lo.Name += "_far";
                lo.VisibilityRangeBegin = FarFrom; lo.VisibilityRangeBeginMargin = 24f;
                lo.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                AddChild(lo);
                // (the near one has no range of its own: it is drawn exactly while the far one is not. With a range each, a
                // chunk within the margin was drawn by neither after the camera jumped there: a hole like a blue lake)
                near.VisibilityParent = near.GetPathTo(lo);
                chunkNodes[(prepNear[i].Cx, prepNear[i].Cz)] = (near, lo);
            }
        }

        /// <summary>After every row: the far blocks, the collision and the water.</summary>
        public void Finish()
        {
            int chunks = prepChunks, rows = ChunkRows;
            if (GraphicsFeature.Started.SimpleAfar)
            {
                farData = prepFar.ToDictionary(d => (d.Cx, d.Cz));
                for (int bz = 0; bz * BlockChunks < rows; bz++)
                    for (int bx = 0; bx * BlockChunks < chunks; bx++)
                    {
                        var block = new MeshInstance3D
                        {
                            Mesh = BlockMesh(bx, bz), Name = $"Block_{bx}_{bz}", VisibilityRangeBegin = BlockFrom, VisibilityRangeBeginMargin = 24f,
                            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                        };
                        AddChild(block);
                        farBlocks[(bx, bz)] = block;
                        // (the chunks of a block are drawn while it is not, as a near chunk is while its far one is not)
                        foreach (var d in BlockData(bx, bz)) { var lo = chunkNodes[(d.Cx, d.Cz)].Far; lo.VisibilityParent = lo.GetPathTo(block); }
                    }
            }
            prepNear = prepFar = null;
            BuildCollision();
            BuildWater();
        }

        /// <summary>Redraws the ground over a range of heightfield samples (inclusive) after their heights changed: the chunks
        /// that hold them or their neighbours (normals look one sample further), and the collision (with collision=false
        /// only once CommitCollision is called).</summary>
        public void Refresh((int X0, int Z0, int X1, int Z1) r, bool collision = true)
        {
            int chunks = (HF.NX - 1) / ChunkCells, rows = (HF.NZ - 1) / ChunkCells;
            int cx0 = Math.Max(0, (r.X0 - 2) / ChunkCells), cx1 = Math.Min(chunks - 1, (r.X1 + 1) / ChunkCells);
            int cz0 = Math.Max(0, (r.Z0 - 2) / ChunkCells), cz1 = Math.Min(rows - 1, (r.Z1 + 1) / ChunkCells);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    if (!chunkNodes.TryGetValue((cx, cz), out var nodes)) continue;
                    var d = ChunkArrays(cx, cz);
                    nodes.Near.Mesh = ChunkArrayMesh(d);
                    var lo = FarArrays(d);
                    nodes.Far.Mesh = ChunkArrayMesh(lo);
                    if (farData != null) farData[(cx, cz)] = lo;
                }
            if (farData != null)
                for (int bz = cz0 / BlockChunks; bz <= cz1 / BlockChunks; bz++)
                    for (int bx = cx0 / BlockChunks; bx <= cx1 / BlockChunks; bx++)
                        if (farBlocks.TryGetValue((bx, bz), out var block)) block.Mesh = BlockMesh(bx, bz);
            if (groundTex != null) { WriteGround(r.Z0, r.Z1); groundImg.SetData(HF.NX, HF.NZ, false, Image.Format.Rh, groundBytes); groundTex.Update(groundImg); }
            if (heightShape == null) return;
            int n = HF.NX;
            for (int iz = r.Z0; iz <= r.Z1; iz++)
                for (int ix = r.X0; ix <= r.X1; ix++) heightData[iz * n + ix] = Caves != null && Caves.Marked.Contains(iz * n + ix) ? float.NaN : HF.H[iz * n + ix] * 0.5f;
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

        /// <summary>A chunk's mesh. The near one has the roads and the cobbles apart (Edge: GroundLook.Road, Cobble); the far one,
        /// made of its Full colours and FullUV, has them painted in (no Edge).</summary>
        sealed class ChunkData { public int Cx, Cz; public Vector3[] V, N; public Color[] C, Full; public Vector2[] UV, FullUV, Edge; public int[] I; }

        /// <summary>Past this distance a chunk is drawn from a mesh with a quarter of the vertices per side.</summary>
        public static readonly float FarFrom = Core.Args.Has("no-terrain-lod") ? 1e6f : 420f;
        const int FarStep = 4;

        /// <summary>The low-detail version of a chunk: every FarStep-th vertex, and a skirt hanging down from its rim so no
        /// gap shows where it meets a detailed neighbour.</summary>
        static ChunkData FarArrays(ChunkData d)
        {
            int n = ChunkCells + 1, m = ChunkCells / FarStep + 1;
            var v = new List<Vector3>(m * m + 4 * m); var nr = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var idx = new List<int>();
            for (int j = 0; j < m; j++)
                for (int i = 0; i < m; i++)
                {
                    int k = (j * FarStep) * n + i * FarStep;
                    v.Add(d.V[k]); nr.Add(d.N[k]); c.Add(d.Full[k]); uv.Add(d.FullUV[k]);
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
            foreach (int r in rim) { v.Add(v[r] + Vector3.Down * 4f); nr.Add(nr[r]); c.Add(c[r]); uv.Add(uv[r]); }
            for (int k = 0; k < rim.Count; k++)
            {
                int a = rim[k], b = rim[(k + 1) % rim.Count], al = start + k, bl = start + (k + 1) % rim.Count;
                // both windings: the skirt is seen from outside the chunk
                idx.Add(a); idx.Add(bl); idx.Add(b); idx.Add(a); idx.Add(al); idx.Add(bl);
                idx.Add(a); idx.Add(b); idx.Add(bl); idx.Add(a); idx.Add(bl); idx.Add(al);
            }
            return new ChunkData { Cx = d.Cx, Cz = d.Cz, V = v.ToArray(), N = nr.ToArray(), C = c.ToArray(), UV = uv.ToArray(), I = idx.ToArray() };
        }

        ChunkData ChunkArrays(int cx, int cz)
        {
            int n = ChunkCells + 1;
            var verts = new Vector3[n * n];
            var norms = new Vector3[n * n];
            Color[] cols = new Color[n * n], full = new Color[n * n];
            Vector2[] uvs = new Vector2[n * n], fullUv = new Vector2[n * n], edge = new Vector2[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int ix = cx * ChunkCells + i, iz = cz * ChunkCells + j;
                    float x = Heightfield.WorldX(ix), z = Heightfield.WorldZ(iz);
                    float h = HF.Sample(ix, iz);
                    verts[j * n + i] = new Vector3(x, h, z);
                    float hx = HF.Sample(ix + 1, iz) - HF.Sample(ix - 1, iz), hz = HF.Sample(ix, iz + 1) - HF.Sample(ix, iz - 1);
                    var nrm = new Vector3(-hx, 2 * WorldLayout.Cell, -hz).Normalized();
                    norms[j * n + i] = nrm;
                    full[j * n + i] = GroundColor(x, z, h, 1f - nrm.Y, out float grass, out float snow, out var look);
                    fullUv[j * n + i] = new Vector2(grass, snow);
                    cols[j * n + i] = look.Bare;
                    uvs[j * n + i] = new Vector2(look.Grass, look.Snow);
                    edge[j * n + i] = new Vector2(look.Road, look.Cobble);
                }
            var idx = new List<int>(ChunkCells * ChunkCells * 6);
            List<Vector3> sv = null; List<Vector3> sn = null; List<Color> sc = null; List<Vector2> suv = null, se = null;
            for (int j = 0; j < ChunkCells; j++)
                for (int i = 0; i < ChunkCells; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    int gx = cx * ChunkCells + i, gz = cz * ChunkCells + j;
                    if (Caves != null && Caves.HiddenCell(gx, gz))
                    {
                        // a cave's mouth: no ground here (the cave brings its own), and a skirt down from every edge
                        // toward ground that is the terrain's, so no crack between the two ever shows the sky
                        sv ??= new(); sn ??= new(); sc ??= new(); suv ??= new(); se ??= new();
                        void Skirt(int p, int q)
                        {
                            int k = verts.Length + sv.Count;
                            sv.Add(verts[p]); sv.Add(verts[q]); sv.Add(verts[q] + Vector3.Down * 1.2f); sv.Add(verts[p] + Vector3.Down * 1.2f);
                            sn.Add(norms[p]); sn.Add(norms[q]); sn.Add(norms[q]); sn.Add(norms[p]);
                            sc.Add(cols[p]); sc.Add(cols[q]); sc.Add(cols[q].Darkened(0.2f)); sc.Add(cols[p].Darkened(0.2f));
                            suv.Add(uvs[p]); suv.Add(uvs[q]); suv.Add(uvs[q]); suv.Add(uvs[p]);
                            se.Add(edge[p]); se.Add(edge[q]); se.Add(edge[q]); se.Add(edge[p]);
                            idx.Add(k); idx.Add(k + 1); idx.Add(k + 2); idx.Add(k); idx.Add(k + 2); idx.Add(k + 3);
                            idx.Add(k); idx.Add(k + 2); idx.Add(k + 1); idx.Add(k); idx.Add(k + 3); idx.Add(k + 2);
                        }
                        if (!Caves.HiddenCell(gx, gz - 1)) Skirt(a, b);
                        if (!Caves.HiddenCell(gx + 1, gz)) Skirt(b, d);
                        if (!Caves.HiddenCell(gx, gz + 1)) Skirt(d, c);
                        if (!Caves.HiddenCell(gx - 1, gz)) Skirt(c, a);
                        continue;
                    }
                    // triangles (00,10,11) and (00,11,01), clockwise seen from above (Godot's front faces)
                    idx.Add(a); idx.Add(b); idx.Add(d);
                    idx.Add(a); idx.Add(d); idx.Add(c);
                }
            if (sv != null)
            {
                // (the skirts' vertices after the grid's: the far mesh picks the grid's by index)
                verts = [.. verts, .. sv]; norms = [.. norms, .. sn]; cols = [.. cols, .. sc]; uvs = [.. uvs, .. suv]; edge = [.. edge, .. se];
            }
            return new ChunkData { Cx = cx, Cz = cz, V = verts, N = norms, C = cols, UV = uvs, Full = full, FullUV = fullUv, Edge = edge, I = idx.ToArray() };
        }

        // ---- plainer ground (SimpleAfar, Art/PlainMeshes.cs): the far chunks joined in blocks

        /// <summary>From BlockFrom on, BlockChunks x BlockChunks far chunks are one mesh: the same ground in a sixteenth of the
        /// draws, and without the skirts (round a block all is as coarse as it is, so there is no gap to hide). Farther than the
        /// graphics' Reach goes, and than the corner of a block is from its middle and a far chunk's own beginning together.</summary>
        const int BlockChunks = 4;
        const float BlockFrom = 520f;
        readonly Dictionary<(int, int), MeshInstance3D> farBlocks = new();
        Dictionary<(int, int), ChunkData> farData;

        IEnumerable<ChunkData> BlockData(int bx, int bz)
        {
            for (int cz = bz * BlockChunks; cz < (bz + 1) * BlockChunks; cz++)
                for (int cx = bx * BlockChunks; cx < (bx + 1) * BlockChunks; cx++)
                    if (farData.TryGetValue((cx, cz), out var d)) yield return d;
        }

        ArrayMesh BlockMesh(int bx, int bz)
        {
            const int m = ChunkCells / FarStep, verts = (m + 1) * (m + 1), tris = m * m * 6;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var idx = new List<int>();
            foreach (var d in BlockData(bx, bz))
            {
                // (FarArrays puts the ground first and the skirt behind it)
                int first = v.Count;
                v.AddRange(d.V.AsSpan(0, verts)); n.AddRange(d.N.AsSpan(0, verts)); c.AddRange(d.C.AsSpan(0, verts)); uv.AddRange(d.UV.AsSpan(0, verts));
                for (int k = 0; k < tris; k++) idx.Add(first + d.I[k]);
            }
            return ChunkArrayMesh(new ChunkData { V = v.ToArray(), N = n.ToArray(), C = c.ToArray(), UV = uv.ToArray(), I = idx.ToArray() });
        }

        MeshInstance3D ChunkMesh(ChunkData d) => new() { Mesh = ChunkArrayMesh(d), Name = $"Chunk_{d.Cx}_{d.Cz}" };

        ArrayMesh ChunkArrayMesh(ChunkData d)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = d.V;
            arrays[(int)Mesh.ArrayType.Normal] = d.N;
            arrays[(int)Mesh.ArrayType.Color] = d.C;
            arrays[(int)Mesh.ArrayType.TexUV] = d.UV;
            if (d.Edge != null) arrays[(int)Mesh.ArrayType.TexUV2] = d.Edge;
            arrays[(int)Mesh.ArrayType.Index] = d.I;
            var mesh = new ArrayMesh();
            PlainMeshes.AddSurface(mesh, arrays);
            mesh.SurfaceSetMaterial(0, groundMat);
            return mesh;
        }

        static Color C(string h) => Color.FromHtml(h);
        static readonly Color GrassA = C("#6da35b"), GrassB = C("#85b165"), Meadow = C("#a7b96d"), Forest = C("#4c8a51");
        static readonly Color Sand = C("#e9d9a2"), Bed = C("#b7a77e"), Rock = C("#a29d93"), RockDark = C("#86817a"), Snow = C("#f6f6f1");
        static readonly Color Dirt = C("#cfa86d"), Cobble = C("#cbbfa8"), LotGround = C("#80b366");
        static readonly Color GrassDeep = C("#45875a"), GrassSun = C("#a9c06f"), ForestFloor = C("#42784a");
        static readonly Color Clover = C("#3c8160"), DryGrass = C("#c0b47c"), Lush = C("#4c8d4f"), Worn = C("#b39a69");
        static readonly Color Olive = C("#8e9f58"), Teal = C("#5a9a7c"), Heath = C("#9c9a86");
        static readonly Color FieldSoil = C("#a37a50"), FieldSoilDark = C("#8a6442"), FieldGrain = C("#d8b866"), Trodden = C("#b9a06a");
        static readonly Color Ballast = C("#a89c8a"), BallastDark = C("#8e8476"), Paving = C("#c9bea9");
        // the snowy north (WorldLayout.Snow): white drifting to a bluer white, blue hollows, a greyer floor under the
        // trees, trodden slush on the roads, ice at the water's edge
        // (not painted pure white: the noon sun would burn it out, and the drifts would not show)
        static readonly Color SnowA = C("#d9dbdc"), SnowB = C("#c9d2dc"), SnowHollow = C("#b3c3d6"), SnowWood = C("#b9c6d4");
        static readonly Color DrownedMoss = C("#5b7a3c"), DrownedMossDark = C("#41603a"), Shingle = C("#4d5a55"), Silt = C("#7e8674");
        static readonly Color Slush = C("#aaa398"), Trampled = C("#c2c1bd"), Ice = C("#a9c8dc");

        /// <summary>The painted colour of the ground at a point; alpha &lt; 1 = cobbles.</summary>
        public Color GroundColor(float x, float z, float h, float slope) => GroundColor(x, z, h, slope, out _, out _);

        /// <summary>The same, with how much of the point is grass (1: lawn or meadow .. 0: road, cobbles, soil, sand, rock,
        /// snow) and how much is open snow (the north's; 0 on its roads, fields and rock): the ground shader stamps its
        /// grass pattern by the one and shades wind-blown drifts by the other.</summary>
        public Color GroundColor(float x, float z, float h, float slope, out float grass, out float snow) => GroundColor(x, z, h, slope, out grass, out snow, out _);

        /// <summary>The ground as its mesh is given it: the colour, the grass and the snow without the roads and the
        /// cobbles, and how far off their edges are. The shader lays them on itself, so their edges are sharp however far
        /// apart the vertices are.</summary>
        public struct GroundLook
        {
            public Color Bare;
            public float Grass, Snow;
            /// <summary>How far inside EdgeReach metres of a road's (a dirt road's, cobbles') edge the point is: EdgeReach on
            /// the edge itself, more on the road, 0 where there is none (or something else lies over it).</summary>
            public float Road, Cobble;
        }
        /// <summary>(The shader knows it too: terrain.gdshader's EDGE.)</summary>
        public const float EdgeReach = 6f;

        public Color GroundColor(float x, float z, float h, float slope, out float grassy, out float snow, out GroundLook look)
        {
            var p = new P2(x, z);
            float grass = 1f;
            // how much snow lies here (the north): the grass is painted first, the snow over it, and what is laid on
            // the ground after that (roads, cobbles, fields, the railway, the banks) is laid in its winter colours
            float cover = WorldLayout.Snow(x, z);
            float thaw = 1f - cover;
            float n1 = Noise.Fbm(x / 90f, z / 90f, 77, 3) * 0.5f + 0.5f;
            float n2 = Noise.Fbm(x / 26f, z / 26f, 78, 2) * 0.5f + 0.5f;
            var c = GrassA.Lerp(GrassB, n1);
            c = c.Lerp(Meadow, Noise.Smooth(0.62f, 0.8f, n2) * 0.7f);
            c = c.Lerp(Forest, Noise.Smooth(0.55f, 0.75f, Noise.Fbm(x / 140f, z / 140f, 12, 3) * 0.5f + 0.5f) * 0.6f);
            // grass patches so open ground is not one flat green: cooler deep blotches and warmer sunny ones, rounded
            // beds of clover, straw-dry grass on the slopes and in drifts; a mossy floor under the forests (the
            // vegetation's forest noise)
            float n3 = Noise.Fbm(x / 13f, z / 13f, 79, 2) * 0.5f + 0.5f;
            c = c.Lerp(GrassDeep, Noise.Smooth(0.54f, 0.72f, n3) * 0.7f);
            c = c.Lerp(GrassSun, Noise.Smooth(0.58f, 0.76f, 1f - n3) * 0.6f);
            float n4 = Noise.Fbm(x / 19f, z / 19f, 81, 2) * 0.5f + 0.5f;
            c = c.Lerp(Clover, Noise.Smooth(0.64f, 0.7f, n4) * 0.75f);
            c = c.Lerp(Olive, Noise.Smooth(0.62f, 0.72f, 1f - n4) * 0.65f);
            float n5 = Noise.Fbm(x / 34f, z / 34f, 83, 3) * 0.5f + 0.5f;
            c = c.Lerp(DryGrass, MathF.Max(Noise.Smooth(0.62f, 0.76f, n5) * 0.68f, Noise.Smooth(0.07f, 0.2f, slope) * Noise.Smooth(0.35f, 0.6f, n5) * 0.6f));
            // broad drifts of blue-green and of grey heath, and here and there a bare patch of earth
            float n6 = Noise.Fbm(x / 55f, z / 55f, 85, 3) * 0.5f + 0.5f;
            c = c.Lerp(Teal, Noise.Smooth(0.6f, 0.74f, n6) * 0.6f);
            c = c.Lerp(Heath, Noise.Smooth(0.62f, 0.76f, 1f - n6) * 0.45f);
            float bare = Noise.Smooth(0.7f, 0.76f, Noise.Fbm(x / 11f, z / 11f, 87, 2) * 0.5f + 0.5f) * Noise.Smooth(0.5f, 0.62f, n5) * 0.6f;
            c = c.Lerp(Worn, bare);
            grass *= 1f - bare;
            // (the woods are thicker in the north: Woods.cs)
            float woodAt = 0.5f - WorldLayout.North(x, z) * Woods.North;
            float wood = Noise.Smooth(woodAt, woodAt + 0.18f, Noise.Fbm(x / 170f, z / 170f, 404, 4) * 0.5f + 0.5f) * Noise.Smooth(70f, 140f, p.Length);
            c = c.Lerp(ForestFloor, wood * 0.6f);
            if (cover > 0f)
            {
                var s = SnowA.Lerp(SnowB, n1);
                s = s.Lerp(SnowHollow, Noise.Smooth(0.54f, 0.72f, n3) * 0.55f + Noise.Smooth(0.6f, 0.74f, n6) * 0.25f);
                s = s.Lerp(SnowA, Noise.Smooth(0.58f, 0.76f, 1f - n3) * 0.6f);
                s = s.Lerp(SnowWood, wood * 0.55f);
                c = c.Lerp(s, cover);
                grass *= thaw;
            }
            // (what is left of the open ground once the roads, the fields and the rest are laid on it)
            float open = 1f;
            float alpha = 1f, paved = 1f;

            // roads and the plazas (town streets are cobbled)
            float road = 0, cobble = 0;
            float rd = WorldLayout.RoadEdgeDist(p, out var nearRoad);
            if (nearRoad != null && rd < 9f)
            {
                // a lush darker verge along the road, and patches of worn earth beside it
                c = c.Lerp(Lush, Noise.Smooth(5.5f, 2.2f, rd) * 0.5f * thaw);
                c = c.Lerp(Worn, Noise.Smooth(0.6f, 0.76f, n3) * Noise.Smooth(7f, 2f, rd) * 0.55f * thaw);
            }
            if (nearRoad != null && rd < 1.5f)
            {
                float wob = Noise.Fbm(x / 7f, z / 7f, 5, 2) * 0.6f;
                road = Noise.Smooth(0.9f, -0.3f, rd + wob);
                if (nearRoad.Cobbled) cobble = Noise.Smooth(0.3f, -0.5f, rd);
            }
            // (in the snow the road is a trodden track, its ruts showing through; the cobbles are dusted white)
            // (b, gb, ob: the same without the road and the cobbles; over: how much of those what is laid on later leaves)
            Color b = c;
            float gb = grass, ob = open, over = 1f;
            c = c.Lerp(Dirt.Lerp(Slush, cover * (0.65f + 0.3f * n3)), road);
            grass *= 1f - road;
            open *= 1f - road;
            void Lay(Color on, float w, bool covers = true)
            {
                c = c.Lerp(on, w); b = b.Lerp(on, w);
                if (!covers) return;
                grass *= 1f - w; gb *= 1f - w; open *= 1f - w; ob *= 1f - w; over *= 1f - w;
            }
            float pd = WorldLayout.PlazaEdgeDist(p, out _);
            if (pd < 6f) Lay(Lush, Noise.Smooth(5f, 1.5f, pd) * 0.5f * thaw, false);
            float plaza = Noise.Smooth(0.6f, -0.6f, pd);
            cobble = MathF.Max(cobble, plaza);
            if (cobble > 0) { c = c.Lerp(Cobble.Lerp(SnowB, cover * (0.3f + 0.4f * n3)), cobble); alpha = 1f - cobble; grass *= 1f - cobble; open *= 1f - cobble; }

            // lots: a tidier lawn
            var lot = WorldLayout.NearestLot(p, out float ld);
            if (lot != null && ld < 3f) Lay(LotGround, Noise.Smooth(3f, 0f, ld) * 0.6f * (1f - road) * thaw, false);

            // farm fields: tilled earth (grain fields a golden stubble), soft at the edges; trodden earth on the set
            // pieces' yards (the windmill, the camp, the shepherd's hut, the harbour, the lighthouse)
            var f = WorldLayout.FieldAt(p, 4f);
            if (f != null)
            {
                var l = WorldLayout.FieldLocal(p, f);
                float inside = MathF.Min(f.W * 0.5f + 1.2f - MathF.Abs(l.X), f.D * 0.5f + 1.2f - MathF.Abs(l.Z));
                bool grain = f.Crop is "wheat" or "barley";
                var soil = grain ? FieldGrain.Lerp(FieldSoil, 0.25f + n2 * 0.3f) : FieldSoil.Lerp(FieldSoilDark, n2);
                // furrows along the field's width (wide enough for the 2 m terrain vertices to show)
                float furrow = 0.5f + 0.5f * MathF.Cos(l.Z / 6f * MathF.Tau);
                soil = soil.Lerp(grain ? FieldGrain.Darkened(0.12f) : FieldSoilDark.Darkened(0.1f), furrow * 0.35f);
                // (a field under snow lies fallow: white ridges, the earth showing in the furrows)
                soil = soil.Lerp(SnowA, cover * (0.92f - furrow * 0.5f));
                // (inside < 0: the lush headland round the field)
                Lay(Lush, Noise.Smooth(-2.8f, -0.6f, inside) * Noise.Smooth(1.2f, 0f, inside) * 0.5f * (1f - road) * thaw, false);
                float sw = Noise.Smooth(0f, 2.2f, inside) * 0.9f * (1f - road);
                Lay(soil, sw);
            }
            var site = WorldLayout.SiteAt(p, 0f);
            if (site != null && site.Kind is not ("pasture" or "cow_pasture" or "picnic" or "dock" or "duck_pond" or "harbour"))
            {
                float d = (p - site.Center).Length + (n2 - 0.5f) * 3f;
                if (d < site.Radius)
                {
                    float tw = Noise.Smooth(site.Radius, site.Radius * 0.45f, d) * 0.7f;
                    Lay(Trodden.Lerp(Trampled, cover), tw);
                }
            }

            // the railway: a gravel bed under the sleepers, paving on the station platforms
            if (WorldLayout.RailSide(p, out float raild, out float along, out int side) && raild < Railway.BedHalfWidth + 1.4f + StationSite.PlatformWidth + 1f)
            {
                var st = WorldGen.StationAt(along, WorldLayout.Rail);
                if (st != null && side == st.Side && raild > StationSite.EdgeOffset - 0.2f && raild < StationSite.EdgeOffset + StationSite.PlatformWidth + 0.3f)
                {
                    Lay(Paving.Lerp(SnowB, cover * (0.25f + 0.35f * n3)), 0.95f);
                    grass = gb = open = ob = 0f;
                    alpha = MathF.Min(alpha, 0.15f);
                    paved = 0.15f;
                }
                else if (!HF.OnRailBridge(along))
                {
                    float bed = Noise.Smooth(Railway.BedHalfWidth + 1.2f, Railway.BedHalfWidth - 0.2f, raild + (n2 - 0.5f) * 0.6f);
                    Lay(Ballast.Lerp(BallastDark, n1).Lerp(SnowB, cover * 0.5f), bed * 0.9f);
                    if (bed > 0.99f) grass = gb = open = ob = 0f;
                }
            }

            // water edges: sand at the lake and the rivers, a wide beach along the sea
            float water = HF.WaterAt(x, z);
            float wl = float.IsNaN(water) ? Math.Max(WorldLayout.WaterLevel, NearRiverLevel(p)) : water;
            float above = h - wl;
            // (lush grass just above the sand)
            if (above < 3.2f) Lay(Lush, Noise.Smooth(3.2f, 1.6f, above) * 0.5f * thaw, false);
            // (in the north the banks are rimmed with ice instead of sand)
            if (above < 1.2f) Lay(Sand.Lerp(Ice, cover), Noise.Smooth(1.2f, 0.3f, above));
            float coast = WorldLayout.CoastDist(x, z);
            if (coast < 55f && slope < 0.3f) { float w = Noise.Smooth(2.4f + n1 * 1.2f, 1.0f, h) * Noise.Smooth(55f, 20f, coast); c = c.Lerp(Sand, w); b = b.Lerp(Sand, w); grass *= 1f - w; gb *= 1f - w; over *= 1f - w; }
            if (above < -0.2f) Lay(Bed, Noise.Smooth(-0.2f, -1.5f, above), false);

            // rock and snow (in the north the snow lies on all but the steepest rock, and the heights are white all the
            // way up rather than bare)
            float rock = Noise.Smooth(0.26f + 0.08f * cover, 0.42f + 0.1f * cover, slope + (n2 - 0.5f) * 0.08f);
            Lay(Rock.Lerp(RockDark, n2), rock);
            // (the valley's high ground is bare rock; in the mountains the ledges stay green up to the snow, and only
            // what is steep is rock)
            if (h > 48f) { float w = Noise.Smooth(48f, 62f, h + n2 * 6f) * (1f - MathF.Max(cover, WorldLayout.Mountains(x, z)) * (1f - rock)); c = c.Lerp(Rock.Lerp(RockDark, n1), w); b = b.Lerp(Rock.Lerp(RockDark, n1), w); grass *= 1f - w; gb *= 1f - w; }
            if (h > 72f) Lay(Snow, Noise.Smooth(72f, 80f, h + n1 * 8f) * (1f - rock * 0.6f), false);
            // the nagas' island: moss on whatever is level, wet black shingle at the waterline, dark silt under the water
            if (WorldLayout.Naga is NagaHold naga && naga.Black(x, z) is > 0f and float black)
            {
                var d = DrownedMoss.Lerp(DrownedMossDark, Noise.Smooth(0.35f, 0.65f, n3));
                d = d.Lerp(Shingle, Noise.Smooth(1.8f, 0.7f, h));
                d = d.Lerp(Silt.Lerp(DrownedMossDark, 0.5f * Noise.Smooth(0.5f, 0.75f, n3)), Noise.Smooth(-1f, -4f, h));
                Lay(d, 0.85f * black, false);
            }
            snow = cover * open;
            grassy = grass;
            c.A = alpha;
            b.A = paved;
            float Near(float d) => MathF.Max(0f, EdgeReach - MathF.Max(d, -4f) - (1f - over) * 10f);
            look = new GroundLook
            {
                Bare = b, Grass = gb, Snow = cover * ob,
                Road = nearRoad != null && !nearRoad.Cobbled ? Near(rd) : 0f,
                Cobble = MathF.Max(Near(pd), nearRoad != null && nearRoad.Cobbled ? Near(rd) : 0f),
            };
            return c;
        }

        float NearRiverLevel(P2 p)
        {
            float d = WorldLayout.RiverDist(p, out var river, out float along);
            return river != null && d < river.HalfWidthAt(along) + 6f ? HF.RiverLevelAt(river, along) : -100f;
        }

        void BuildCollision()
        {
            int n = HF.NX, nz = HF.NZ;
            var data = new float[n * nz];
            // uniform scale 2 (a heightmap shape's cells are 1 unit): heights halved
            for (int i = 0; i < data.Length; i++) data[i] = HF.H[i] * 0.5f;
            // (the caves' mouths: no ground there, the caves bring their own; Jolt leaves out a NaN sample's triangles)
            if (Caves != null) foreach (int k in Caves.Marked) data[k] = float.NaN;
            var shape = new HeightMapShape3D { MapWidth = n, MapDepth = nz, MapData = data };
            heightShape = shape;
            heightData = data;
            // (the shape is centred on its body: the world's middle lies off the origin, by half the mountains less half the open sea)
            var body = new StaticBody3D { Name = "TerrainBody", CollisionLayer = LayerWorld, CollisionMask = 0, Position = new Vector3(0, 0, (WorldLayout.MinZ + WorldLayout.MaxZ) * 0.5f) };
            Body = body;
            var cs = new CollisionShape3D { Shape = shape, Scale = new Vector3(WorldLayout.Cell, WorldLayout.Cell, WorldLayout.Cell) };
            body.AddChild(cs);
            AddChild(body);
        }

        /// <summary>The colour the water's surface has seen from under it.</summary>
        public void Underside(Color water) => waterMat?.SetShaderParameter(Names.Of("under"), water);

        bool? detailedWater;
        static Shader simpleWater;
        // the ground's heights for the simple water: a half float per heightfield sample less the lake level, and the image
        // and bytes it is made from (kept to follow changes); only made once the simple water is asked for
        ImageTexture groundTex;
        Image groundImg;
        byte[] groundBytes;

        /// <summary>The water that reads the screen and the depth behind it, or (the graphics settings' Simple) the one that
        /// does without the copies of them that takes every frame: the same shader with WATER_SIMPLE defined, which goes by
        /// the ground's heights and lets the ground show through by blending.</summary>
        public bool DetailedWater
        {
            get => detailedWater ?? true;
            set
            {
                if (waterMat == null || detailedWater == value) return;
                detailedWater = value;
                var full = GD.Load<Shader>("res://Shaders/water.gdshader");
                if (value) { waterMat.Shader = full; return; }
                if (groundTex == null)
                {
                    groundBytes = new byte[HF.NX * HF.NZ * 2];
                    WriteGround(0, HF.NZ - 1);
                    groundImg = Image.CreateFromData(HF.NX, HF.NZ, false, Image.Format.Rh, groundBytes);
                    groundTex = ImageTexture.CreateFromImage(groundImg);
                }
                waterMat.Shader = simpleWater ??= new Shader { Code = "#define WATER_SIMPLE\n" + full.Code };
                waterMat.SetShaderParameter(Names.Of("ground_tex"), groundTex);
                waterMat.SetShaderParameter(Names.Of("ground_map"), new Vector4(Heightfield.WorldX(0), Heightfield.WorldZ(0), WorldLayout.Cell, HF.LakeLevel));
            }
        }

        /// <summary>Writes rows z0..z1 of the heights into the bytes of the simple water's texture (from the lake level, where a
        /// half float is the most precise).</summary>
        void WriteGround(int z0, int z1)
        {
            int n = HF.NX;
            float lake = HF.LakeLevel;
            System.Threading.Tasks.Parallel.For(Math.Max(0, z0), Math.Min(HF.NZ - 1, z1) + 1, iz =>
            {
                var row = groundBytes.AsSpan(iz * n * 2, n * 2);
                for (int ix = 0; ix < n; ix++)
                    System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(row.Slice(ix * 2), BitConverter.HalfToInt16Bits((Half)(HF.H[iz * n + ix] - lake)));
            });
        }

        Node3D seaSheet;
        MeshInstance3D farSea;

        /// <summary>The sea's surface drawn or not: building on the seabed one looks down through it (Diving/DivingFeature.cs).</summary>
        public void ShowSea(bool on)
        {
            if (seaSheet == null || seaSheet.Visible == on) return;
            seaSheet.Visible = farSea.Visible = on;
        }

        void BuildWater()
        {
            // (before everything else that is see-through: it hides what is behind it and is hidden by nothing under it)
            waterMat = new ShaderMaterial { RenderPriority = -2 };
            DetailedWater = DisplayServer.GetName() == "headless" || GraphicsFeature.Preset.DetailedWater;
            waterMat.SetShaderParameter(Names.Of("noise_tex"), ProcTex.Get("noise"));
            // the sea / lake / low ground sheet: a subdivided plane over the valley's square at the water level (north of
            // it the mountains stand on the uplands, far above any water) and the open sea south of it, and a coarse one
            // far past the south edge so the sea runs on to the horizon. Only there: west, east and north of the land
            // there is no sea to be seen through a gap in the ridges, the world ends in the storm's clouds (Clouds.Wall.cs)
            float half = WorldLayout.HalfSize, south = WorldLayout.MaxZ + 50f;
            // the waves: where and how big (World/Waves.cs), baked into a texture the shader reads
            // (Waves.Build ran in Prepare)
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var bake = new byte[Waves.NX * Waves.NZ * 3];
            for (int i = 0; i < Waves.NX * Waves.NZ; i++)
            {
                bake[i * 3] = (byte)Mathf.Clamp(Mathf.RoundToInt(Waves.Size[i] * 255f), 0, 255);
                bake[i * 3 + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(Waves.Depth[i] / Waves.DepthScale * 255f), 0, 255);
                bake[i * 3 + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(Waves.Sea[i] * 255f), 0, 255);
            }
            waterMat.SetShaderParameter(Names.Of("wave_tex"), ImageTexture.CreateFromImage(Image.CreateFromData(Waves.NX, Waves.NZ, false, Image.Format.Rgb8, bake)));
            waterMat.SetShaderParameter(Names.Of("bake_map"), new Vector3(-Waves.Half, -Waves.Half, Waves.Step));
            waterMat.SetShaderParameter(Names.Of("sheet_rect"), new Vector4(-half, -half, half, south));
            GD.Print($"[terrain] waves baked ({sw.ElapsedMilliseconds} ms)");
            // the sea / lake / low ground sheet at the water level over the valley's square and the open sea (north of it the
            // mountains stand on the uplands, far above any water): a grid that follows the camera, fine under it for the
            // waves and ever coarser away from it, its vertices kept inside by the shader
            // (in tiles, so only those in view are drawn; they are sorted among what is see-through by the sheet's middle,
            // all alike, as one mesh would be)
            AddChild(seaSheet = new Node3D { Name = "WaterSheet", Position = new Vector3(0, HF.LakeLevel, 0) });
            foreach (var (mesh, box) in SheetTiles())
                seaSheet.AddChild(new MeshInstance3D
                {
                    Mesh = mesh, MaterialOverride = waterMat, Name = "Tile", CustomAabb = box, SortingUseAabbCenter = false,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
            // the far sea: beyond the sheet to the south, and west and east of it from a little north of the coast on
            // (not under the sheet, so the two never fight over the same pixels)
            var ob = new MeshBuilder(waterMat);
            float o = 5000f, y0 = HF.LakeLevel, coast = WorldLayout.CoastBase - 180f;
            var noUv = new[] { Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero };
            void Q(float x0, float z0, float x1, float z1) =>
                ob.Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Colors.White, Vector3.Up, noUv);
            Q(-o, south, o, o); Q(-o, coast, -half, south); Q(half, coast, o, south);
            AddChild(farSea = ob.ToInstance("Ocean", shadows: false));

            // the rivers: ribbons at their water level (where it is above the lake / sea, which the sheet already covers)
            var b = new MeshBuilder(waterMat);
            foreach (var r in WorldLayout.Rivers)
            {
                float len = r.Length;
                Vector3 prevL = default, prevR = default;
                Vector2 prevC = default;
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
                    // the current, as a boat feels it (Boats/Model/Rowing.cs Current), in UV, for the shader to carry the ripples by
                    var cur = Hearthwick.Boats.Model.Rowing.Current(p.X, p.Z);
                    var c = new Vector2(cur.X, cur.Z);
                    if (has) b.Quad(prevL, L, R, prevR, RiverMark, Vector3.Up, new[] { prevC, c, c, prevC });
                    prevL = L; prevR = R; prevC = c; has = true;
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

        /// <summary>The clock the waves run by (the water shader's hw_waves): game seconds since start, as a float the way the
        /// shader has it, for World/Waves.cs At.</summary>
        public static double WaveClock => (float)waveClock;
        static double waveClock;

        /// <summary>The rivers' ribbons are marked with a red of 0 (the shader carries their ripples by the current in UV).</summary>
        static readonly Color RiverMark = new(0f, 1f, 1f);
        /// <summary>How far the water sheet reaches from the camera: from anywhere in the world, all of the valley's square.</summary>
        const float SheetReach = 3000f;
        const int SheetCuts = 8;

        /// <summary>A square grid of cells x cells round its middle, about 0.7 m apart there (water.gdshader's WAVE_FADE goes by these spacings) and ever further apart out to
        /// SheetReach, cut into SheetCuts x SheetCuts tiles, each with the box it is culled by (the waves' heights and
        /// sideways pull within it).</summary>
        static IEnumerable<(ArrayMesh Mesh, Aabb Box)> SheetTiles()
        {
            // (half as fine with CoarseWaves: Art/PlainMeshes.cs)
            int cells = GraphicsFeature.Started.CoarseWaves ? 224 : 448, half = cells / 2, side = cells / SheetCuts;
            const float lin = 0.05f, pull = 6f;
            float Warp(int i)
            {
                float u = (float)(i - half) / half, a = Mathf.Abs(u);
                return Mathf.Sign(u) * SheetReach * (lin * a + (1f - lin) * a * a * a * a);
            }
            int n = side + 1;
            // (the same for every tile)
            var norms = new Vector3[n * n];
            var cols = new Color[n * n];
            Array.Fill(norms, Vector3.Up);
            Array.Fill(cols, Colors.White);
            var idx = new int[side * side * 6];
            int k = 0;
            for (int iz = 0; iz < side; iz++)
                for (int ix = 0; ix < side; ix++)
                {
                    int a = iz * n + ix, b = a + 1, c = a + n, d = c + 1;
                    // (clockwise from above: Godot's front faces)
                    idx[k++] = a; idx[k++] = b; idx[k++] = d;
                    idx[k++] = a; idx[k++] = d; idx[k++] = c;
                }
            for (int tz = 0; tz < SheetCuts; tz++)
                for (int tx = 0; tx < SheetCuts; tx++)
                {
                    var verts = new Vector3[n * n];
                    for (int iz = 0; iz < n; iz++)
                        for (int ix = 0; ix < n; ix++) verts[iz * n + ix] = new Vector3(Warp(tx * side + ix), 0f, Warp(tz * side + iz));
                    var arr = new Godot.Collections.Array();
                    arr.Resize((int)Mesh.ArrayType.Max);
                    arr[(int)Mesh.ArrayType.Vertex] = verts;
                    arr[(int)Mesh.ArrayType.Normal] = norms;
                    arr[(int)Mesh.ArrayType.Color] = cols;
                    arr[(int)Mesh.ArrayType.Index] = idx;
                    var mesh = new ArrayMesh();
                    PlainMeshes.AddSurface(mesh, arr);
                    var from = verts[0] - new Vector3(pull, 2f, pull);
                    yield return (mesh, new Aabb(from, verts[^1] + new Vector3(pull, 2f, pull) - from));
                }
        }

        public override void _Process(double delta)
        {
            waveClock += delta;
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_waves"), (float)waveClock);
            // the water sheet's fine middle stays under the camera
            if (seaSheet == null) return;
            var cam = GetViewport()?.GetCamera3D();
            if (cam == null) return;
            var p = cam.GlobalPosition;
            seaSheet.Position = new Vector3(p.X, HF.LakeLevel, p.Z);
        }

        // ---- queries

        public float HeightAt(float x, float z) => HF.Height(x, z);
        public float HeightAt(Vector3 p) => HF.Height(p.X, p.Z);
        public Vector3 OnGround(float x, float z) => new(x, HF.Height(x, z), z);
        public Vector3 NormalAt(float x, float z) { var n = HF.Normal(x, z); return new Vector3(n.X, n.Y, n.Z); }
        public float WaterAt(float x, float z) => HF.WaterAt(x, z);

        /// <summary>How the ground's mesh draws a sample: its normal, its colour and its (grass, snow) (the caves' mouths
        /// blend these over their own piece of ground, so it looks the same).</summary>
        public (Vector3 N, Color C, Vector2 UV) SampleLook(int ix, int iz)
        {
            float x = Heightfield.WorldX(ix), z = Heightfield.WorldZ(iz), h = HF.Sample(ix, iz);
            float hx = HF.Sample(ix + 1, iz) - HF.Sample(ix - 1, iz), hz = HF.Sample(ix, iz + 1) - HF.Sample(ix, iz - 1);
            var nrm = new Vector3(-hx, 2 * WorldLayout.Cell, -hz).Normalized();
            var col = GroundColor(x, z, h, 1f - nrm.Y, out float grass, out float snow);
            return (nrm, col, new Vector2(grass, snow));
        }
    }
}
