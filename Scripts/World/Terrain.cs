// The ground's meshes (32 x 44 chunks of 64 m, painted with vertex colours: meadow greens, sand at the water and along
// the beaches, rock on steep slopes and cliffs, snow on the peaks, dirt roads, cobbled plazas and streets, the railway's
// gravel bed and paved platforms; each chunk a near mesh and a far one, and further out the far ones of 4 x 4 chunks
// drawn as one, Terrain.Blocks.cs), its collision (square HeightMapShape3D tiles) and the water (a sheet at sea level
// that runs on to the horizon, and a ribbon along every river). Where a cave of the mountains opens (Caves/Model/CaveLayout.cs) the
// ground has a hole: its cells are left out of the mesh (a skirt hangs from the hole's rim) and its samples out of the
// collision, and the cave's own mesh brings the ground back there (Caves/CavesFeature.cs).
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
        /// <summary>Whether a collider (a ray's or a contact's) is the ground: one of its collision tiles, each a body
        /// with one HeightMapShape3D (TileCells).</summary>
        public bool IsGround(GodotObject collider) => collider is StaticBody3D b && collisionRoot != null && b.GetParent() == collisionRoot;
        Node3D collisionRoot;
        /// <summary>The ground's material (the caves' mouths draw their piece of ground with it).</summary>
        public ShaderMaterial GroundMaterial => groundMat;
        /// <summary>The caves whose mouths the ground has holes for (null with the caves turned off).</summary>
        public Hearthwick.Caves.CaveLayout Caves { get; private set; }
        ShaderMaterial groundMat, waterMat;
        readonly Dictionary<(int, int), (MeshInstance3D Near, MeshInstance3D Far)> chunkNodes = new();
        /// <summary>Cells per side of a collision tile (tiles share their border samples). A square heightmap of 2^k + 1
        /// samples is a heightfield to the physics, anything else a triangle mesh (1025 x 1409 samples took 3.5 s to
        /// build); 129 x 129 builds in about a millisecond, so a plot only rebuilds the few tiles it touches.</summary>
        public const int TileCells = 128;
        HeightMapShape3D[] tiles;
        float[][] tileData;
        int tilesX, tilesZ;
        readonly HashSet<int> dirtyTiles = new();

        public void Build(Heightfield hf)
        {
            HF = hf;
            var sw = System.Diagnostics.Stopwatch.StartNew();   // the stages' times go into one line at the end
            if (!Core.FeatureCatalog.Disabled.Contains("caves"))
            {
                Caves = Hearthwick.Caves.CaveLayout.Get(hf);
                GD.Print($"[terrain] caves: {Hearthwick.Caves.CaveLayout.Report} ({sw.ElapsedMilliseconds} ms)");
            }
            long tCaves = sw.ElapsedMilliseconds;
            groundMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/terrain.gdshader") };
            groundMat.SetShaderParameter("noise_tex", ProcTex.Get("noise"));
            groundMat.SetShaderParameter("cobble_tex", ProcTex.Get("cobble"));
            groundMat.SetShaderParameter("grass_tex", ProcTex.Get("grass"));
            if (Core.Args.Has("no-cloud-shadows")) groundMat.SetShaderParameter("cloud_shadow", 0f);
            int chunks = (hf.NX - 1) / ChunkCells, rows = (hf.NZ - 1) / ChunkCells;
            // the vertex data in parallel (pure functions of the heightfield), the meshes on the main thread, each chunk's
            // as soon as its data is ready (in the chunks' order)
            int count = chunks * rows;
            var jobs = new System.Threading.Tasks.Task<(ChunkData Near, ChunkData Far)>[count];
            long tMats = sw.ElapsedMilliseconds;
            for (int i = 0; i < count; i++)
            {
                int k = i;
                jobs[k] = System.Threading.Tasks.Task.Run(() => { var d = ChunkArrays(k % chunks, k / chunks); return (d, FarArrays(d)); });
            }
            // the far blocks' arrays (Terrain.Blocks.cs) are the far arrays of their chunks put together, each as soon as
            // its chunks' are ready
            var blockJobs = StartBlocks(jobs, chunks, rows);
            double waited = 0;
            for (int i = 0; i < count; i++)
            {
                double w0 = sw.Elapsed.TotalMilliseconds;
                var (dn, df) = jobs[i].Result;
                waited += sw.Elapsed.TotalMilliseconds - w0;
                jobs[i] = null;
                var near = ChunkMesh(dn);
                near.VisibilityRangeEnd = FarFrom; near.VisibilityRangeEndMargin = FarMargin;
                AddChild(near);
                var lo = ChunkMesh(df);
                lo.Name += "_far";
                lo.VisibilityRangeBegin = FarFrom; lo.VisibilityRangeBeginMargin = FarMargin;
                lo.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                AddChild(lo);
                chunkNodes[(dn.Cx, dn.Cz)] = (near, lo);
            }
            long tArrays = tMats + (long)waited;
            long tChunks = sw.ElapsedMilliseconds;
            AddBlocks(blockJobs);
            long tMeshes = sw.ElapsedMilliseconds;
            BuildCollision();
            long tCollision = sw.ElapsedMilliseconds;
            BuildWater();
            GD.Print($"[terrain] built in {sw.ElapsedMilliseconds} ms: caves {tCaves} ms, materials {tMats - tCaves} ms, waiting for the arrays {tArrays - tMats} ms, " +
                $"meshes {tChunks - tArrays} ms, blocks {tMeshes - tChunks} ms, collision {tCollision - tMeshes} ms, water {sw.ElapsedMilliseconds - tCollision} ms");
        }

        /// <summary>Redraws the ground over a range of heightfield samples (inclusive) after their heights changed: the chunks
        /// that hold them or their neighbours (normals look one sample further), the far blocks those are in, and the
        /// collision (with collision=false only once CommitCollision is called).</summary>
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
                    var far = FarArrays(d);
                    nodes.Near.Mesh = ChunkArrayMesh(d);
                    nodes.Far.Mesh = ChunkArrayMesh(far);
                    PatchBlock(d, far);
                }
            CommitBlocks();
            if (tiles == null) return;
            int tx0 = Math.Max(0, (r.X0 - 1) / TileCells), tx1 = Math.Min(tilesX - 1, r.X1 / TileCells);
            int tz0 = Math.Max(0, (r.Z0 - 1) / TileCells), tz1 = Math.Min(tilesZ - 1, r.Z1 / TileCells);
            for (int tz = tz0; tz <= tz1; tz++)
                for (int tx = tx0; tx <= tx1; tx++)
                {
                    FillTile(tx, tz, tileData[tz * tilesX + tx], r);
                    dirtyTiles.Add(tz * tilesX + tx);
                }
            if (collision) CommitCollision();
        }

        /// <summary>Hands the heights Refresh copied to the physics: only the tiles they touched are rebuilt.</summary>
        public void CommitCollision()
        {
            if (tiles == null || dirtyTiles.Count == 0) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int count = dirtyTiles.Count;
            foreach (int t in dirtyTiles) tiles[t].MapData = tileData[t];
            dirtyTiles.Clear();
            if (sw.ElapsedMilliseconds > 20) GD.Print($"[terrain] collision updated in {sw.ElapsedMilliseconds} ms ({count} tiles)");
        }

        /// <summary>Copies a tile's heights (within a range of samples, inclusive; all of them without one) from the
        /// heightfield: halved (the tiles' scale is 2), NaN over the caves' mouths (Jolt leaves those triangles out).</summary>
        void FillTile(int tx, int tz, float[] data, (int X0, int Z0, int X1, int Z1)? r = null)
        {
            int n = HF.NX, side = TileCells + 1, ox = tx * TileCells, oz = tz * TileCells;
            int i0 = 0, i1 = TileCells, j0 = 0, j1 = TileCells;
            if (r is { } q)
            {
                i0 = Math.Max(0, q.X0 - ox); i1 = Math.Min(TileCells, q.X1 - ox);
                j0 = Math.Max(0, q.Z0 - oz); j1 = Math.Min(TileCells, q.Z1 - oz);
            }
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int k = (oz + j) * n + ox + i;
                    data[j * side + i] = Caves != null && Caves.Marked.Contains(k) ? float.NaN : HF.H[k] * 0.5f;
                }
        }

        sealed class ChunkData { public int Cx, Cz; public Vector3[] V, N; public Color[] C; public Vector2[] UV; public int[] I; }

        /// <summary>Past this distance a chunk is drawn from a mesh with a quarter of the vertices per side.</summary>
        public static readonly float FarFrom = Core.Args.Has("no-terrain-lod") ? 1e6f : 420f;
        /// <summary>The near and far meshes' margin round FarFrom (with no fade it only keeps a mesh from switching back
        /// and forth at the line).</summary>
        const float FarMargin = 24f;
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
                    v.Add(d.V[k]); nr.Add(d.N[k]); c.Add(d.C[k]); uv.Add(d.UV[k]);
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
            var cols = new Color[n * n];
            var uvs = new Vector2[n * n];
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
                    cols[j * n + i] = GroundColor(x, z, h, 1f - nrm.Y, out float grass, out float snow);
                    uvs[j * n + i] = new Vector2(grass, snow);
                }
            var idx = new List<int>(ChunkCells * ChunkCells * 6);
            List<Vector3> sv = null; List<Vector3> sn = null; List<Color> sc = null; List<Vector2> suv = null;
            for (int j = 0; j < ChunkCells; j++)
                for (int i = 0; i < ChunkCells; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    int gx = cx * ChunkCells + i, gz = cz * ChunkCells + j;
                    if (Caves != null && Caves.HiddenCell(gx, gz))
                    {
                        // a cave's mouth: no ground here (the cave brings its own), and a skirt down from every edge
                        // toward ground that is the terrain's, so no crack between the two ever shows the sky
                        sv ??= new(); sn ??= new(); sc ??= new(); suv ??= new();
                        void Skirt(int p, int q)
                        {
                            int k = verts.Length + sv.Count;
                            sv.Add(verts[p]); sv.Add(verts[q]); sv.Add(verts[q] + Vector3.Down * 1.2f); sv.Add(verts[p] + Vector3.Down * 1.2f);
                            sn.Add(norms[p]); sn.Add(norms[q]); sn.Add(norms[q]); sn.Add(norms[p]);
                            sc.Add(cols[p]); sc.Add(cols[q]); sc.Add(cols[q].Darkened(0.2f)); sc.Add(cols[p].Darkened(0.2f));
                            suv.Add(uvs[p]); suv.Add(uvs[q]); suv.Add(uvs[q]); suv.Add(uvs[p]);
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
                verts = [.. verts, .. sv]; norms = [.. norms, .. sn]; cols = [.. cols, .. sc]; uvs = [.. uvs, .. suv];
            }
            return new ChunkData { Cx = cx, Cz = cz, V = verts, N = norms, C = cols, UV = uvs, I = idx.ToArray() };
        }

        MeshInstance3D ChunkMesh(ChunkData d) => new() { Mesh = ChunkArrayMesh(d), Name = $"Chunk_{d.Cx}_{d.Cz}" };

        ArrayMesh ChunkArrayMesh(ChunkData d) => GroundMesh(d.V, d.N, d.C, d.UV, d.I);

        /// <summary>A mesh of the ground (one surface with the shared ground material).</summary>
        ArrayMesh GroundMesh(Vector3[] v, Vector3[] n, Color[] c, Vector2[] uv, int[] idx)
        {
            var mesh = new ArrayMesh();
            AddGroundSurface(mesh, v, n, c, uv, idx);
            return mesh;
        }

        void AddGroundSurface(ArrayMesh mesh, Vector3[] v, Vector3[] n, Color[] c, Vector2[] uv, int[] idx)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v;
            arrays[(int)Mesh.ArrayType.Normal] = n;
            arrays[(int)Mesh.ArrayType.Color] = c;
            arrays[(int)Mesh.ArrayType.TexUV] = uv;
            arrays[(int)Mesh.ArrayType.Index] = idx;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, groundMat);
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
        static readonly Color Slush = C("#aaa398"), Trampled = C("#c2c1bd"), Ice = C("#a9c8dc");

        /// <summary>The painted colour of the ground at a point; alpha &lt; 1 = cobbles.</summary>
        public Color GroundColor(float x, float z, float h, float slope) => GroundColor(x, z, h, slope, out _, out _);

        /// <summary>The same, with how much of the point is grass (1: lawn or meadow .. 0: road, cobbles, soil, sand, rock,
        /// snow) and how much is open snow (the north's; 0 on its roads, fields and rock): the ground shader stamps its
        /// grass pattern by the one and shades wind-blown drifts by the other.</summary>
        public Color GroundColor(float x, float z, float h, float slope, out float grass, out float snow)
        {
            var p = new P2(x, z);
            grass = 1f;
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
            // (the woods are thicker in the north: Vegetation.Forest)
            float woodAt = 0.5f - WorldLayout.North(x, z) * Vegetation.NorthWoods;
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
            float alpha = 1f;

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
            c = c.Lerp(Dirt.Lerp(Slush, cover * (0.65f + 0.3f * n3)), road);
            grass *= 1f - road;
            open *= 1f - road;
            float pd = WorldLayout.PlazaEdgeDist(p, out _);
            if (pd < 6f) c = c.Lerp(Lush, Noise.Smooth(5f, 1.5f, pd) * 0.5f * thaw);
            float plaza = Noise.Smooth(0.6f, -0.6f, pd);
            cobble = MathF.Max(cobble, plaza);
            if (cobble > 0) { c = c.Lerp(Cobble.Lerp(SnowB, cover * (0.3f + 0.4f * n3)), cobble); alpha = 1f - cobble; grass *= 1f - cobble; open *= 1f - cobble; }

            // lots: a tidier lawn
            var lot = WorldLayout.NearestLot(p, out float ld);
            if (lot != null && ld < 3f) c = c.Lerp(LotGround, Noise.Smooth(3f, 0f, ld) * 0.6f * (1f - road) * thaw);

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
                c = c.Lerp(Lush, Noise.Smooth(-2.8f, -0.6f, inside) * Noise.Smooth(1.2f, 0f, inside) * 0.5f * (1f - road) * thaw);
                float sw = Noise.Smooth(0f, 2.2f, inside) * 0.9f * (1f - road);
                c = c.Lerp(soil, sw);
                grass *= 1f - sw;
                open *= 1f - sw;
            }
            var site = WorldLayout.SiteAt(p, 0f);
            if (site != null && site.Kind is not ("pasture" or "cow_pasture" or "picnic" or "dock" or "duck_pond" or "harbour"))
            {
                float d = (p - site.Center).Length + (n2 - 0.5f) * 3f;
                if (d < site.Radius)
                {
                    float tw = Noise.Smooth(site.Radius, site.Radius * 0.45f, d) * 0.7f;
                    c = c.Lerp(Trodden.Lerp(Trampled, cover), tw);
                    grass *= 1f - tw;
                    open *= 1f - tw;
                }
            }

            // the railway: a gravel bed under the sleepers, paving on the station platforms
            if (WorldLayout.RailSide(p, out float raild, out float along, out int side) && raild < Railway.BedHalfWidth + 1.4f + StationSite.PlatformWidth + 1f)
            {
                var st = WorldGen.StationAt(along, WorldLayout.Rail);
                if (st != null && side == st.Side && raild > StationSite.EdgeOffset - 0.2f && raild < StationSite.EdgeOffset + StationSite.PlatformWidth + 0.3f)
                {
                    c = c.Lerp(Paving.Lerp(SnowB, cover * (0.25f + 0.35f * n3)), 0.95f);
                    grass = 0f;
                    open = 0f;
                    alpha = MathF.Min(alpha, 0.15f);
                }
                else if (!HF.OnRailBridge(along))
                {
                    float bed = Noise.Smooth(Railway.BedHalfWidth + 1.2f, Railway.BedHalfWidth - 0.2f, raild + (n2 - 0.5f) * 0.6f);
                    c = c.Lerp(Ballast.Lerp(BallastDark, n1).Lerp(SnowB, cover * 0.5f), bed * 0.9f);
                    grass *= 1f - bed;
                    open *= 1f - bed;
                }
            }

            // water edges: sand at the lake and the rivers, a wide beach along the sea
            float water = HF.WaterAt(x, z);
            float wl = float.IsNaN(water) ? Math.Max(WorldLayout.WaterLevel, NearRiverLevel(p)) : water;
            float above = h - wl;
            // (lush grass just above the sand)
            if (above < 3.2f) c = c.Lerp(Lush, Noise.Smooth(3.2f, 1.6f, above) * 0.5f * thaw);
            // (in the north the banks are rimmed with ice instead of sand)
            if (above < 1.2f) { float w = Noise.Smooth(1.2f, 0.3f, above); c = c.Lerp(Sand.Lerp(Ice, cover), w); grass *= 1f - w; open *= 1f - w; }
            float coast = WorldLayout.CoastDist(x, z);
            if (coast < 55f && slope < 0.3f) { float w = Noise.Smooth(2.4f + n1 * 1.2f, 1.0f, h) * Noise.Smooth(55f, 20f, coast); c = c.Lerp(Sand, w); grass *= 1f - w; }
            if (above < -0.2f) c = c.Lerp(Bed, Noise.Smooth(-0.2f, -1.5f, above));

            // rock and snow (in the north the snow lies on all but the steepest rock, and the heights are white all the
            // way up rather than bare)
            float rock = Noise.Smooth(0.26f + 0.08f * cover, 0.42f + 0.1f * cover, slope + (n2 - 0.5f) * 0.08f);
            c = c.Lerp(Rock.Lerp(RockDark, n2), rock);
            grass *= 1f - rock;
            open *= 1f - rock;
            // (the valley's high ground is bare rock; in the mountains the ledges stay green up to the snow, and only
            // what is steep is rock)
            if (h > 48f) { float w = Noise.Smooth(48f, 62f, h + n2 * 6f) * (1f - MathF.Max(cover, WorldLayout.Mountains(x, z)) * (1f - rock)); c = c.Lerp(Rock.Lerp(RockDark, n1), w); grass *= 1f - w; }
            if (h > 72f) c = c.Lerp(Snow, Noise.Smooth(72f, 80f, h + n1 * 8f) * (1f - rock * 0.6f));
            snow = cover * open;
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
            tilesX = (HF.NX - 1) / TileCells; tilesZ = (HF.NZ - 1) / TileCells;
            if (tilesX * TileCells != HF.NX - 1 || tilesZ * TileCells != HF.NZ - 1)
                throw new InvalidOperationException($"the heightfield ({HF.NX} x {HF.NZ}) is not a whole number of {TileCells}-cell tiles");
            int side = TileCells + 1;
            tiles = new HeightMapShape3D[tilesX * tilesZ];
            tileData = new float[tiles.Length][];
            System.Threading.Tasks.Parallel.For(0, tiles.Length, t => { tileData[t] = new float[side * side]; FillTile(t % tilesX, t / tilesX, tileData[t]); });
            collisionRoot = new Node3D { Name = "TerrainCollision" };
            for (int t = 0; t < tiles.Length; t++)
            {
                int tx = t % tilesX, tz = t / tilesX;
                // (the data is set last and once: each of width, depth and data rebuilds the shape, and the first two
                // only build it small and flat)
                var shape = new HeightMapShape3D();
                shape.MapWidth = side; shape.MapDepth = side;
                shape.MapData = tileData[t];
                tiles[t] = shape;
                // a body of its own per tile, so a change rebuilds only its tiles and no compound of all of them (the
                // physics builds a tile's heightfield as it enters the tree: about 1 ms each, 90 ms in all), centred on
                // the tile's middle sample; uniform scale 2 (a heightmap shape's cells are 1 unit), so heights are halved
                var body = new StaticBody3D
                {
                    Name = $"Tile_{tx}_{tz}", CollisionLayer = LayerWorld, CollisionMask = 0,
                    Position = new Vector3(Heightfield.WorldX(tx * TileCells + TileCells / 2), 0, Heightfield.WorldZ(tz * TileCells + TileCells / 2)),
                };
                body.AddChild(new CollisionShape3D { Shape = shape, Scale = new Vector3(WorldLayout.Cell, WorldLayout.Cell, WorldLayout.Cell) });
                collisionRoot.AddChild(body);
            }
            AddChild(collisionRoot);
        }

        void BuildWater()
        {
            waterMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/water.gdshader") };
            waterMat.SetShaderParameter("noise_tex", ProcTex.Get("noise"));
            // the sea / lake / low ground sheet: a subdivided plane over the valley's square at the water level (north of
            // it the mountains stand on the uplands, far above any water), and a coarse one far past the south edge so
            // the sea runs on to the horizon. Only there: west, east and north of the land there is no sea to be seen
            // through a gap in the ridges, the world ends in the storm's clouds (Clouds.Wall.cs)
            float half = WorldLayout.HalfSize, south = half * 1.05f;
            var plane = new PlaneMesh { Size = new Vector2(half * 2f, half + south), SubdivideWidth = 128, SubdivideDepth = 128 };
            var sheet = new MeshInstance3D { Mesh = plane, MaterialOverride = waterMat, Name = "WaterSheet", Position = new Vector3(0, HF.LakeLevel, (south - half) * 0.5f) };
            sheet.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(sheet);
            // the far sea: beyond the sheet to the south, and west and east of it from a little north of the coast on
            // (not under the sheet, so the two never fight over the same pixels)
            var ob = new MeshBuilder(waterMat);
            float o = 5000f, y0 = HF.LakeLevel, coast = WorldLayout.CoastBase - 180f;
            var noUv = new[] { Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero };
            void Q(float x0, float z0, float x1, float z1) =>
                ob.Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Colors.White, Vector3.Up, noUv);
            Q(-o, south, o, o); Q(-o, coast, -half, south); Q(half, coast, o, south);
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
