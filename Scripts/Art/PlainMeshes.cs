// Plainer meshes, for graphics where the triangles are what is slow (the Lowest level's, and rows of their own on the graphics
// screen: World/GraphicsOptions.cs). All of it is decided when the game starts, from GraphicsFeature.Started:
//  - PlainShapes: round shapes have half their segments (MeshBuilder.Coarse), and what stands in its hundreds is built with
//    fewer faces: distant trees, hedges, the crops in the fields (World/NatureMeshes.cs);
//  - SimpleAfar: what is far off gives way to something simpler sooner. A mesh has simpler versions inside (made here): Godot
//    draws a surface by the simplest list of triangles whose error stays under so many pixels (Viewport.MeshLodThreshold), in
//    the picture and in the shadows, so nothing else has to know. The lists are made by vertex clustering (MeshClusters) as
//    the mesh is, and their vertices follow its own. A house gives way to its far stand-in and loses its furniture sooner
//    (Building/LotNode.cs), trees to their distant ones (World/Vegetation.cs), crops to tufts (World/WorldDecor.cs), and the
//    far ground is drawn in blocks of sixteen chunks (World/Terrain.cs);
//  - HalfGrass: every other tuft (World/Vegetation.cs);
//  - SmallShadows off: hedges, bean poles and what is in and round a house cast none;
//  - CoarseWaves: the water sheet is half as fine (World/Terrain.cs).
// With none of them every mesh is exactly what it was. What one bumps into keeps its faces whatever they are (Coarse = 1).
using System;
using Godot;
using Hearthwick.World;

namespace Hearthwick.Art
{
    public static class PlainMeshes
    {
        /// <summary>How far (in pixels of the window) a simpler version may be off. The Lowest level draws a pixel for about
        /// 1.7 of the window's.</summary>
        const float Pixels = 3f;

        /// <summary>Tells the window how simple a mesh may be drawn: a step of World/Pace.cs takes it further, and turned off the
        /// versions that were made are no longer used. Nothing to tell when none were made.</summary>
        public static void SetThreshold(Viewport vp)
        {
            if (GraphicsFeature.Started.SimpleAfar) vp.MeshLodThreshold = GraphicsFeature.Preset.SimpleAfar ? Pixels * Pace.Lods : 0f;
        }

        /// <summary>The cells the versions are clustered on, in metres: from about 9, 26 and 80 m on.</summary>
        static readonly float[] Cells = { 0.035f, 0.1f, 0.3f };
        /// <summary>A surface of fewer triangles is left alone, and so is a version that does not take off a third.</summary>
        const int Least = 300;
        const float Worth = 0.67f;

        /// <summary>Puts the simpler versions' vertices behind the surface's own in its arrays (vertex, normal, colour, UV and
        /// index, nothing else) and gives their triangles as Mesh.AddSurfaceFromArrays takes them; null when there are none.</summary>
        public static Godot.Collections.Dictionary Lods(Godot.Collections.Array arrays, Vector3[] v, Vector3[] n, Color[] c, Vector2[] uv, int[] idx)
        {
            if (!GraphicsFeature.Started.SimpleAfar || idx.Length < Least * 3) return null;
            Godot.Collections.Dictionary lods = null;
            var whole = new MeshClusters.Surface { V = v, N = n, C = c, UV = uv, I = idx };
            int last = idx.Length;
            foreach (float cell in Cells)
            {
                var s = MeshClusters.Cluster(whole, cell);
                if (s.I.Length == 0 || s.I.Length > last * Worth) continue;
                last = s.I.Length;
                int first = v.Length;
                for (int k = 0; k < s.I.Length; k++) s.I[k] += first;
                v = Join(v, s.V); n = Join(n, s.N); c = Join(c, s.C); uv = Join(uv, s.UV);
                (lods ??= new())[cell] = s.I;
            }
            if (lods == null) return null;
            arrays[(int)Mesh.ArrayType.Vertex] = v;
            arrays[(int)Mesh.ArrayType.Normal] = n;
            arrays[(int)Mesh.ArrayType.Color] = c;
            arrays[(int)Mesh.ArrayType.TexUV] = uv;
            return lods;
        }

        /// <summary>Adds a surface with its simpler versions (or null). Both are held until Godot has read them: its call only
        /// copies their handles, and in an optimised build the collector may free them while it still reads (a crash).</summary>
        public static void AddSurface(ArrayMesh mesh, Godot.Collections.Array arrays, Godot.Collections.Dictionary lods)
        {
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, lods: lods);
            GC.KeepAlive(arrays);
            GC.KeepAlive(lods);
        }

        static T[] Join<T>(T[] a, T[] b)
        {
            var r = new T[a.Length + b.Length];
            a.CopyTo(r, 0);
            b.CopyTo(r, a.Length);
            return r;
        }
    }
}
