// What a MeshBuilder built, as plain arrays (one surface per material), before it is an ArrayMesh: worked out on any
// thread, made into a mesh on the main thread (LotsFeature builds every lot's meshes on worker threads at start).
// MakeLods adds the engine's levels of detail to it (on any thread too), so the mesh is drawn with fewer triangles from
// further away.
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public sealed class MeshData
    {
        public sealed class Surface
        {
            public Material Material;
            public Vector3[] V, N;
            public Color[] C;
            public Vector2[] UV;
            public int[] I;
            /// <summary>Levels of detail (MakeLods): each one's size (how far off it may be, in metres: the engine uses it
            /// once that is under a pixel) and its triangles into the same vertices. Null: none.</summary>
            public float[] LodSize;
            public int[][] LodI;
        }

        public readonly List<Surface> Surfaces = new();
        ArrayMesh made;

        static Godot.Collections.Array Arrays(Surface s)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = s.V;
            arrays[(int)Godot.Mesh.ArrayType.Normal] = s.N;
            arrays[(int)Godot.Mesh.ArrayType.Color] = s.C;
            arrays[(int)Godot.Mesh.ArrayType.TexUV] = s.UV;
            arrays[(int)Godot.Mesh.ArrayType.Index] = s.I;
            return arrays;
        }

        /// <summary>The surfaces as a new ArrayMesh (or into an existing one, cleared first).</summary>
        public ArrayMesh ToMesh(ArrayMesh into = null)
        {
            var mesh = into ?? new ArrayMesh();
            if (into != null) mesh.ClearSurfaces();
            foreach (var s in Surfaces)
            {
                Godot.Collections.Dictionary lods = null;
                if (s.LodI != null)
                {
                    lods = new Godot.Collections.Dictionary();
                    for (int i = 0; i < s.LodI.Length; i++) lods[s.LodSize[i]] = s.LodI[i];
                }
                mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, Arrays(s), null, lods);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, s.Material);
            }
            return mesh;
        }

        /// <summary>The mesh, made the first time it is asked for (main thread); the arrays are let go then, unless Keep
        /// (they are still wanted, say for MakeLods afterwards).</summary>
        public ArrayMesh Mesh
        {
            get
            {
                if (made != null) return made;
                made = ToMesh();
                if (!Keep) Surfaces.Clear();
                return made;
            }
        }

        public bool Keep;

        /// <summary>Has MakeLods given any surface levels of detail?</summary>
        public bool HasLods
        {
            get
            {
                foreach (var s in Surfaces) if (s.LodI != null) return true;
                return false;
            }
        }

        /// <summary>Surfaces with fewer triangles than this get no levels of detail (not worth an index buffer).</summary>
        public const int LodMinTriangles = 256;

        /// <summary>Works out the levels of detail of every surface big enough (any thread; before Mesh is asked for, or
        /// with Keep): the engine's simplifier (ImporterMesh.GenerateLods, meshoptimizer) over the same vertices, which
        /// welds the corners that lie together with normals within mergeAngle degrees of each other and collapses edges
        /// while the surface stays within its error. The vertices stay as they are; each level is only another index
        /// buffer. It takes about a microsecond a triangle.</summary>
        /// <remarks>The simplifier keeps the shape, the normals and the vertex colours, not the texture coordinates: a
        /// patterned surface would have its pattern smeared, so only the surfaces whose material only says yes to (null:
        /// all) get levels.</remarks>
        public MeshData MakeLods(System.Func<Material, bool> only = null, float mergeAngle = 25f)
        {
            foreach (var s in Surfaces)
            {
                s.LodI = null; s.LodSize = null;
                if (s.I.Length < LodMinTriangles * 3 || (only != null && !only(s.Material))) continue;
                var im = new ImporterMesh();
                im.AddSurface(Godot.Mesh.PrimitiveType.Triangles, Arrays(s));
                im.GenerateLods(mergeAngle, 0f, new Godot.Collections.Array());
                int n = im.GetSurfaceLodCount(0);
                var sizes = new List<float>(n);
                var lods = new List<int[]>(n);
                for (int i = 0; i < n; i++)
                {
                    var idx = im.GetSurfaceLodIndices(0, i);
                    if (idx.Length == 0 || idx.Length >= s.I.Length) continue;
                    sizes.Add(im.GetSurfaceLodSize(0, i));
                    lods.Add(idx);
                }
                if (lods.Count == 0) continue;
                s.LodSize = sizes.ToArray();
                s.LodI = lods.ToArray();
            }
            return this;
        }
    }
}
