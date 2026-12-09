// The meshes of characters' parts, shared and with levels of detail. A part is built from its MeshBuilder; the same
// geometry (the same arms and shoes on many villagers, a rig built again when someone becomes someone, the creator going
// back and forth) gets the same ArrayMesh, found by the builder's ContentHash. Big parts (heads with their hair, torsos,
// shoes) get Godot's own LODs (ImporterMesh.GenerateLods: simplified index lists the renderer picks by how big the part
// is on screen, within the viewport's mesh LOD threshold of a pixel, for the shadows too), generated on worker threads:
// the rig first shows the plain mesh, which is the same as the LODs' first level, and swaps in the one with LODs when it
// is ready (CharacterRig.SwapLods), so the start waits for none of it. A game with no window builds no LODs.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static class RigMeshes
    {
        /// <summary>Parts with fewer triangles than this get no LODs (they cost little, and every LOD is work).</summary>
        const int LodFrom = 900;
        /// <summary>How many meshes are kept for sharing (the oldest are let go; rigs keep the ones they use).</summary>
        const int Keep = 256;
        /// <summary>Godot's normal merge angle for LOD generation (degrees): normals further apart stay seams.</summary>
        const float MergeAngle = 25f;

        sealed class Entry
        {
            public ArrayMesh Mesh;            // the plain mesh, then the one with LODs once Lods is done
            public Task<ArrayMesh> Lods;      // null: no LODs wanted, or they are in Mesh
        }

        static readonly Dictionary<ulong, Entry> cache = new();
        static readonly Queue<ulong> age = new();
        /// <summary>Counters for checks: meshes made, and found shared.</summary>
        public static int Made, Shared;

        static bool WantLods(MeshBuilder mb) => !CharacterRig.Headless && mb.Facet < 0f && mb.TriangleCount >= LodFrom;

        /// <summary>The mesh for this builder's geometry: shared if it was built before. lods: a task that gives the mesh
        /// with LODs when it is still being made (the caller swaps it in), else null.</summary>
        public static ArrayMesh For(MeshBuilder mb, out Task<ArrayMesh> lods)
        {
            ulong key = mb.ContentHash();
            if (cache.TryGetValue(key, out var e))
            {
                Shared++;
                if (e.Lods != null && e.Lods.IsCompleted) Settle(e);
                lods = e.Lods;
                return e.Mesh;
            }
            Made++;
            e = new Entry { Mesh = mb.ToMesh() };
            if (WantLods(mb))
            {
                e.Lods = Task.Run(() =>
                {
                    var im = mb.ToImporterMesh();   // (nobody adds to a part's builder once it is built)
                    im.GenerateLods(MergeAngle, 60f, new Godot.Collections.Array());
                    return im.GetMesh();
                });
            }
            cache[key] = e;
            age.Enqueue(key);
            while (age.Count > Keep) cache.Remove(age.Dequeue());
            lods = e.Lods;
            return e.Mesh;
        }

        /// <summary>A finished LOD task: its mesh becomes the shared one.</summary>
        static void Settle(Entry e)
        {
            if (e.Lods.IsCompletedSuccessfully && e.Lods.Result != null) e.Mesh = e.Lods.Result;
            e.Lods = null;
        }
    }
}
