// Far terrain in big pieces: past the distance where every chunk of a 4 x 4 block of chunks shows its far mesh, the
// block is drawn as one mesh made of those same far meshes put together (the same vertices, so the same picture), one
// draw call in place of sixteen. The switch is Godot's hierarchical visibility range: each far chunk has its block as
// its visibility parent, and a node with a visibility parent is drawn only while the parent is hidden for being nearer
// than its VisibilityRangeBegin. Both sides are decided in the same frame from the parent's state, so there is never a
// frame with both or neither; no fade, so the margins are only hysteresis.
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Hearthwick.World
{
    public sealed partial class Terrain
    {
        /// <summary>Chunks per side of a far block.</summary>
        public const int BlockChunks = 4;
        /// <summary>The blocks' margin round their switching distance (hysteresis).</summary>
        const float BlockMargin = 8f;
        static readonly bool UseBlocks = !Core.Args.Has("no-terrain-blocks");

        /// <summary>A block: the far arrays of its chunks one after the other (slot = local row * Bw + local column),
        /// kept so a refreshed chunk only overwrites its own slot.</summary>
        sealed class Block
        {
            public int Bx, Bz, Bw, Bh;
            public Vector3[] V, N; public Color[] C; public Vector2[] UV; public int[] I;
            public int[] VOff;   // each slot's first vertex (and one past the last)
            public MeshInstance3D Node;
        }

        Block[] blocks;
        int blocksX, chunksX;
        // the centres of the chunks' near and far meshes' bounds (what a visibility range measures to), per chunk
        Vector3[] nearCentre, farCentre;
        readonly HashSet<Block> dirtyBlocks = new();

        /// <summary>Starts a job per block that puts its chunks' far arrays together once they are ready.</summary>
        Task<Block>[] StartBlocks(Task<(ChunkData Near, ChunkData Far)>[] jobs, int chunks, int rows)
        {
            if (!UseBlocks) return null;
            chunksX = chunks;
            nearCentre = new Vector3[chunks * rows];
            farCentre = new Vector3[chunks * rows];
            blocksX = (chunks + BlockChunks - 1) / BlockChunks;
            int blocksZ = (rows + BlockChunks - 1) / BlockChunks;
            var blockJobs = new Task<Block>[blocksX * blocksZ];
            for (int bz = 0; bz < blocksZ; bz++)
                for (int bx = 0; bx < blocksX; bx++)
                {
                    var b = new Block { Bx = bx, Bz = bz, Bw = System.Math.Min(BlockChunks, chunks - bx * BlockChunks), Bh = System.Math.Min(BlockChunks, rows - bz * BlockChunks) };
                    var parts = new Task<(ChunkData, ChunkData)>[b.Bw * b.Bh];
                    for (int lz = 0; lz < b.Bh; lz++)
                        for (int lx = 0; lx < b.Bw; lx++)
                            parts[lz * b.Bw + lx] = jobs[(bz * BlockChunks + lz) * chunks + bx * BlockChunks + lx];
                    blockJobs[bz * blocksX + bx] = Task.WhenAll(parts).ContinueWith(t => FillBlock(b, t.Result), TaskContinuationOptions.ExecuteSynchronously);
                }
            return blockJobs;
        }

        Block FillBlock(Block b, (ChunkData Near, ChunkData Far)[] parts)
        {
            int nv = 0, ni = 0;
            b.VOff = new int[parts.Length + 1];
            for (int s = 0; s < parts.Length; s++)
            {
                b.VOff[s] = nv;
                nv += parts[s].Far.V.Length; ni += parts[s].Far.I.Length;
                int k = parts[s].Near.Cz * chunksX + parts[s].Near.Cx;
                nearCentre[k] = Centre(parts[s].Near.V);
                farCentre[k] = Centre(parts[s].Far.V);
            }
            b.VOff[parts.Length] = nv;
            b.V = new Vector3[nv]; b.N = new Vector3[nv]; b.C = new Color[nv]; b.UV = new Vector2[nv]; b.I = new int[ni];
            int io = 0;
            for (int s = 0; s < parts.Length; s++)
            {
                var f = parts[s].Far;
                Copy(b, s, f);
                int off = b.VOff[s];
                for (int i = 0; i < f.I.Length; i++) b.I[io + i] = f.I[i] + off;
                io += f.I.Length;
            }
            return b;
        }

        static void Copy(Block b, int slot, ChunkData f)
        {
            int off = b.VOff[slot];
            f.V.CopyTo(b.V, off); f.N.CopyTo(b.N, off); f.C.CopyTo(b.C, off); f.UV.CopyTo(b.UV, off);
        }

        /// <summary>The middle of the bounds of a set of points (a mesh's AABB is the bounds of all its vertices).</summary>
        static Vector3 Centre(Vector3[] v)
        {
            Vector3 lo = v[0], hi = v[0];
            for (int i = 1; i < v.Length; i++) { lo = lo.Min(v[i]); hi = hi.Max(v[i]); }
            return (lo + hi) * 0.5f;
        }

        /// <summary>Where a block takes over: so far that even with its margin every one of its chunks' near meshes has
        /// gone and every far mesh shows (the farthest any of their centres lies from the block's, beyond FarFrom and its
        /// margin).</summary>
        float BlockBegin(Block b)
        {
            var c = Centre(b.V);
            float reach = 0f;
            for (int lz = 0; lz < b.Bh; lz++)
                for (int lx = 0; lx < b.Bw; lx++)
                {
                    int k = (b.Bz * BlockChunks + lz) * chunksX + b.Bx * BlockChunks + lx;
                    reach = Mathf.Max(reach, Mathf.Max(nearCentre[k].DistanceTo(c), farCentre[k].DistanceTo(c)));
                }
            return FarFrom + FarMargin + reach + BlockMargin + 1f;
        }

        /// <summary>The blocks' meshes, on the main thread once the chunks' are in: each far chunk gets its block as
        /// visibility parent.</summary>
        void AddBlocks(Task<Block>[] blockJobs)
        {
            if (blockJobs == null) return;
            blocks = new Block[blockJobs.Length];
            for (int i = 0; i < blockJobs.Length; i++)
            {
                var b = blocks[i] = blockJobs[i].Result;
                blockJobs[i] = null;
                b.Node = new MeshInstance3D
                {
                    Mesh = GroundMesh(b.V, b.N, b.C, b.UV, b.I), Name = $"Block_{b.Bx}_{b.Bz}",
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeBegin = BlockBegin(b), VisibilityRangeBeginMargin = BlockMargin,
                };
                AddChild(b.Node);
                for (int lz = 0; lz < b.Bh; lz++)
                    for (int lx = 0; lx < b.Bw; lx++)
                    {
                        var far = chunkNodes[(b.Bx * BlockChunks + lx, b.Bz * BlockChunks + lz)].Far;
                        far.VisibilityParent = far.GetPathTo(b.Node);
                    }
            }
        }

        /// <summary>Puts a redone chunk's far arrays into its block (drawn anew by CommitBlocks).</summary>
        void PatchBlock(ChunkData near, ChunkData far)
        {
            if (blocks == null) return;
            int k = near.Cz * chunksX + near.Cx;
            nearCentre[k] = Centre(near.V);
            farCentre[k] = Centre(far.V);
            var b = blocks[near.Cz / BlockChunks * blocksX + near.Cx / BlockChunks];
            int slot = near.Cz % BlockChunks * b.Bw + near.Cx % BlockChunks;
            if (far.V.Length != b.VOff[slot + 1] - b.VOff[slot])
                throw new System.InvalidOperationException($"chunk {near.Cx},{near.Cz}: a far mesh of {far.V.Length} vertices for a slot of {b.VOff[slot + 1] - b.VOff[slot]}");
            Copy(b, slot, far);   // (the indices stay: every far mesh has the same triangles)
            dirtyBlocks.Add(b);
        }

        void CommitBlocks()
        {
            // (the block's own mesh redone in place: handing the node a new one costs more, about 11 ms the first time,
            // as the renderer sets the instance up anew)
            foreach (var b in dirtyBlocks)
            {
                var mesh = (ArrayMesh)b.Node.Mesh;
                mesh.ClearSurfaces();
                AddGroundSurface(mesh, b.V, b.N, b.C, b.UV, b.I);
                b.Node.VisibilityRangeBegin = BlockBegin(b);
            }
            dirtyBlocks.Clear();
        }
    }
}
