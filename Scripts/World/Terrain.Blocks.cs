// The far ground, in big pieces. From where all sixteen chunks of a block (4 x 4) show their far mesh, the block is drawn as one
// mesh of those same far meshes put together: the same vertices and so the same picture, in one draw call instead of
// sixteen (looking out over the valley the far ground was hundreds of them, more than half of all the frame's meshes).
// The skirts between its chunks are left out, as they all switch at once; those along its rim stay, for the detailed chunk
// that may lie next to it. Which of the two is drawn is Godot's to say: a far chunk has its block as its visibility parent,
// so it is drawn exactly while the block is not (as a near chunk is while its far one is not).
// Where a block takes over follows from its chunks and from the graphics' Reach, which brings those in: Terrain sets it itself
// (GraphicsFeature.Keep), whatever the level, so a level never changes what one sees of the far ground.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public sealed partial class Terrain
    {
        /// <summary>Chunks per side of a block.</summary>
        const int BlockChunks = 4;
        /// <summary>A block stays as it is within so many metres of where it takes over (so it does not go to and fro).</summary>
        const float BlockMargin = 8f;
        /// <summary>Vertices per side of a far chunk, how many lie along its rim, and how many it has with its skirt.</summary>
        const int FarSide = ChunkCells / FarStep + 1, FarRound = 4 * (FarSide - 1), FarVerts = FarSide * FarSide + FarRound;

        /// <summary>What every far chunk is alike in: its rim (the vertices walked round from the north-west corner along the
        /// north, east, south and west side), and its triangles, the ground's first and then twelve indices of skirt for each step
        /// along the rim.</summary>
        static readonly (int[] Rim, int[] Index) Far = FarShape();
        const int FarGround = (FarSide - 1) * (FarSide - 1) * 6;

        static (int[], int[]) FarShape()
        {
            const int m = FarSide;
            var idx = new List<int>(FarGround + FarRound * 12);
            for (int j = 0; j + 1 < m; j++)
                for (int i = 0; i + 1 < m; i++)
                {
                    int a = j * m + i, b = a + 1, cc = a + m, dd = cc + 1;
                    idx.Add(a); idx.Add(b); idx.Add(dd);
                    idx.Add(a); idx.Add(dd); idx.Add(cc);
                }
            var rim = new List<int>(FarRound);
            for (int i = 0; i < m - 1; i++) rim.Add(i);
            for (int j = 0; j < m - 1; j++) rim.Add(j * m + m - 1);
            for (int i = m - 1; i > 0; i--) rim.Add((m - 1) * m + i);
            for (int j = m - 1; j > 0; j--) rim.Add(j * m);
            for (int k = 0; k < FarRound; k++)
            {
                int a = rim[k], b = rim[(k + 1) % FarRound], al = m * m + k, bl = m * m + (k + 1) % FarRound;
                // both windings: the skirt is seen from outside the chunk
                idx.Add(a); idx.Add(bl); idx.Add(b); idx.Add(a); idx.Add(al); idx.Add(bl);
                idx.Add(a); idx.Add(b); idx.Add(bl); idx.Add(a); idx.Add(bl); idx.Add(al);
            }
            return (rim.ToArray(), idx.ToArray());
        }

        /// <summary>The low-detail version of a chunk: every FarStep-th vertex, and a skirt hanging down from its rim (the rim's
        /// vertices again, 4 m lower) so no gap shows where it meets a detailed neighbour.</summary>
        static ChunkData FarArrays(ChunkData d)
        {
            var f = new ChunkData { Cx = d.Cx, Cz = d.Cz, V = new Vector3[FarVerts], N = new Vector3[FarVerts], C = new Color[FarVerts], UV = new Vector2[FarVerts], I = Far.Index };
            for (int j = 0, a = 0; j < FarSide; j++)
                for (int i = 0; i < FarSide; i++, a++)
                {
                    int k = j * FarStep * (ChunkCells + 1) + i * FarStep;
                    f.V[a] = d.V[k]; f.N[a] = d.N[k]; f.C[a] = d.Full[k]; f.UV[a] = d.FullUV[k];
                }
            for (int k = 0, a = FarSide * FarSide; k < FarRound; k++, a++)
            {
                int r = Far.Rim[k];
                f.V[a] = f.V[r] + Vector3.Down * 4f; f.N[a] = f.N[r]; f.C[a] = f.C[r]; f.UV[a] = f.UV[r];
            }
            return f;
        }

        /// <summary>A block: its chunks' far vertices one chunk after the other, kept so a plot that comes or goes only
        /// overwrites its own chunk's.</summary>
        sealed class Block
        {
            /// <summary>Which it is, and how many chunks it has across and down (the last row is cut off by the world's edge).</summary>
            public int Bx, Bz, W, H;
            public Vector3[] V, N; public Color[] C; public Vector2[] UV; public int[] I;
            public MeshInstance3D Node;
            /// <summary>How far the middle of the farthest of its chunks lies from its own.</summary>
            public float Out;
        }

        Block[] prepBlocks, blocks;
        int blocksX;
        float reach = 1f;
        readonly HashSet<Block> redo = new();

        /// <summary>How far in the graphics level brings the distance from which a chunk is drawn from its far mesh (GraphicsPreset.Reach).</summary>
        public float Reach
        {
            set
            {
                if (value == reach) return;
                reach = value;
                if (blocks != null) foreach (var b in blocks) PlaceBlock(b);
            }
        }

        /// <summary>The blocks' vertices out of the far chunks' (row after row), off the main thread.</summary>
        void PrepareBlocks(ChunkData[] far)
        {
            blocksX = (prepChunks + BlockChunks - 1) / BlockChunks;
            prepBlocks = new Block[blocksX * ((ChunkRows + BlockChunks - 1) / BlockChunks)];
            var index = new Dictionary<(int, int), int[]>();
            for (int i = 0; i < prepBlocks.Length; i++)
            {
                var b = prepBlocks[i] = new Block { Bx = i % blocksX, Bz = i / blocksX };
                b.W = Math.Min(BlockChunks, prepChunks - b.Bx * BlockChunks); b.H = Math.Min(BlockChunks, ChunkRows - b.Bz * BlockChunks);
                if (!index.TryGetValue((b.W, b.H), out b.I)) index[(b.W, b.H)] = b.I = BlockIndex(b.W, b.H);
            }
            Parallel.ForEach(prepBlocks, b =>
            {
                int n = b.W * b.H * FarVerts;
                b.V = new Vector3[n]; b.N = new Vector3[n]; b.C = new Color[n]; b.UV = new Vector2[n];
                for (int lz = 0; lz < b.H; lz++)
                    for (int lx = 0; lx < b.W; lx++) Lay(b, far[(b.Bz * BlockChunks + lz) * prepChunks + b.Bx * BlockChunks + lx]);
            });
        }

        /// <summary>A block's triangles: its chunks' ground, and of their skirts those along the block's own rim.</summary>
        static int[] BlockIndex(int w, int h)
        {
            var idx = new List<int>();
            for (int s = 0; s < w * h; s++)
            {
                int lx = s % w, lz = s / w, first = s * FarVerts;
                void Take(int from, int count) { for (int i = from; i < from + count; i++) idx.Add(first + Far.Index[i]); }
                Take(0, FarGround);
                for (int side = 0; side < 4; side++)
                    if (side switch { 0 => lz == 0, 1 => lx == w - 1, 2 => lz == h - 1, _ => lx == 0 }) Take(FarGround + side * (FarSide - 1) * 12, (FarSide - 1) * 12);
            }
            return idx.ToArray();
        }

        /// <summary>Lays a chunk's far vertices in its block's.</summary>
        static void Lay(Block b, ChunkData f)
        {
            int at = (f.Cz % BlockChunks * b.W + f.Cx % BlockChunks) * FarVerts;
            f.V.CopyTo(b.V, at); f.N.CopyTo(b.N, at); f.C.CopyTo(b.C, at); f.UV.CopyTo(b.UV, at);
        }

        /// <summary>The blocks' nodes, once the chunks' are there.</summary>
        void AddBlocks()
        {
            blocks = prepBlocks; prepBlocks = null;
            foreach (var b in blocks)
            {
                b.Node = new MeshInstance3D { Mesh = new ArrayMesh(), Name = $"Block_{b.Bx}_{b.Bz}", VisibilityRangeBeginMargin = BlockMargin, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                GraphicsFeature.Keep(b.Node);
                DrawBlock(b);
                AddChild(b.Node);
                foreach (var far in FarOf(b)) far.VisibilityParent = far.GetPathTo(b.Node);
            }
        }

        IEnumerable<MeshInstance3D> FarOf(Block b)
        {
            for (int lz = 0; lz < b.H; lz++)
                for (int lx = 0; lx < b.W; lx++) yield return chunkNodes[(b.Bx * BlockChunks + lx, b.Bz * BlockChunks + lz)].Far;
        }

        /// <summary>A block's mesh, made again in place (a node that is given another mesh is set up anew by the renderer, which holds
        /// the frame up), and where it takes over.</summary>
        void DrawBlock(Block b)
        {
            var mesh = (ArrayMesh)b.Node.Mesh;
            mesh.ClearSurfaces();
            AddGround(mesh, b.V, b.N, b.C, b.UV, null, b.I);
            var mid = mesh.GetAabb().GetCenter();
            b.Out = 0f;
            foreach (var far in FarOf(b)) b.Out = MathF.Max(b.Out, far.Mesh.GetAabb().GetCenter().DistanceTo(mid));
            PlaceBlock(b);
        }

        /// <summary>A block takes over where, its margin and all, every one of its chunks is far enough off to be drawn from its far
        /// mesh, whether it is coming or going (a range is measured to the middle of a mesh's bounds).</summary>
        void PlaceBlock(Block b) => b.Node.VisibilityRangeBegin = reach * (FarFrom + FarMargin) + b.Out + BlockMargin;

        /// <summary>A chunk's far mesh was made again: its block is too, by RedoBlocks.</summary>
        void PatchBlock(ChunkData far)
        {
            if (blocks == null) return;
            var b = blocks[far.Cz / BlockChunks * blocksX + far.Cx / BlockChunks];
            Lay(b, far);
            redo.Add(b);
        }

        void RedoBlocks()
        {
            foreach (var b in redo) DrawBlock(b);
            redo.Clear();
        }
    }
}
