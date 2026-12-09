// What a MeshBuilder built, as plain arrays (one surface per material), before it is an ArrayMesh: worked out on any
// thread, made into a mesh on the main thread (LotsFeature builds every lot's meshes on worker threads at start).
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
        }

        public readonly List<Surface> Surfaces = new();
        ArrayMesh made;

        /// <summary>The surfaces as a new ArrayMesh (or into an existing one, cleared first).</summary>
        public ArrayMesh ToMesh(ArrayMesh into = null)
        {
            var mesh = into ?? new ArrayMesh();
            if (into != null) mesh.ClearSurfaces();
            foreach (var s in Surfaces)
            {
                var arrays = new Godot.Collections.Array();
                arrays.Resize((int)Godot.Mesh.ArrayType.Max);
                arrays[(int)Godot.Mesh.ArrayType.Vertex] = s.V;
                arrays[(int)Godot.Mesh.ArrayType.Normal] = s.N;
                arrays[(int)Godot.Mesh.ArrayType.Color] = s.C;
                arrays[(int)Godot.Mesh.ArrayType.TexUV] = s.UV;
                arrays[(int)Godot.Mesh.ArrayType.Index] = s.I;
                mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, s.Material);
            }
            return mesh;
        }

        /// <summary>The mesh, made the first time it is asked for (main thread); the arrays are let go then.</summary>
        public ArrayMesh Mesh
        {
            get
            {
                if (made != null) return made;
                made = ToMesh();
                Surfaces.Clear();
                return made;
            }
        }
    }
}
