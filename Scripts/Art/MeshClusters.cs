// A simpler stand-in of a mesh for seeing it from afar, by vertex clustering: every vertex is moved to the middle of
// the vertices in its cell of a grid (Cell metres), triangles whose corners fall into fewer than three cells are
// dropped, and of triangles over the same three cells (turning the same way) one is kept. The survivors keep their
// corners' colours, normals and UVs, so the paint, the timber and the roof tiles' colours stay; what is smaller than a
// cell (beams, frames, the stones of a wall) melts into the surface it sits on. One pass over the vertices: fast
// enough to run for every lot as it is built (off the main thread: Take on it, Cluster anywhere, Make on it again).
// Unlike Godot's own LOD generation (meshoptimizer, seconds for the whole valley) it needs no welded seams.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.Art
{
    public static class MeshClusters
    {
        /// <summary>One surface's arrays (and its material, which only the main thread touches).</summary>
        public sealed class Surface
        {
            public Material Mat;
            public Vector3[] V, N;
            public Color[] C;
            public Vector2[] UV;
            public int[] I;
        }

        /// <summary>The surfaces of these meshes, those of one material put together (main thread). Null meshes are skipped,
        /// and so is a surface whose arrays are not the plain ones (vertex, normal, colour, UV, index).</summary>
        public static List<Surface> Take(IEnumerable<(Mesh Mesh, Transform3D At)> meshes)
        {
            var byMat = new Dictionary<Material, (List<Vector3> V, List<Vector3> N, List<Color> C, List<Vector2> UV, List<int> I)>();
            var order = new List<Material>();
            foreach (var (mesh, at) in meshes)
            {
                if (mesh is not ArrayMesh m) continue;
                for (int s = 0; s < m.GetSurfaceCount(); s++)
                {
                    if (m.SurfaceGetPrimitiveType(s) != Mesh.PrimitiveType.Triangles) continue;
                    var arr = m.SurfaceGetArrays(s);
                    var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    if (v.Length == 0) continue;
                    var n = arr[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var c = arr[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.Color].AsColorArray();
                    var uv = arr[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    var idx = arr[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.Index].AsInt32Array();
                    var mat = m.SurfaceGetMaterial(s) ?? Fallback;
                    if (!byMat.TryGetValue(mat, out var dst)) { byMat[mat] = dst = (new(), new(), new(), new(), new()); order.Add(mat); }
                    int b = dst.V.Count;
                    var basis = at.Basis;
                    for (int k = 0; k < v.Length; k++)
                    {
                        dst.V.Add(at * v[k]);
                        dst.N.Add(n != null && k < n.Length ? (basis * n[k]).Normalized() : Vector3.Up);
                        dst.C.Add(c != null && k < c.Length ? c[k] : Colors.White);
                        dst.UV.Add(uv != null && k < uv.Length ? uv[k] : Vector2.Zero);
                    }
                    if (idx != null && idx.Length > 0) foreach (int i in idx) dst.I.Add(b + i);
                    else for (int k = 0; k < v.Length; k++) dst.I.Add(b + k);
                }
            }
            var res = new List<Surface>();
            foreach (var mat in order)
            {
                var d = byMat[mat];
                res.Add(new Surface { Mat = mat == Fallback ? null : mat, V = d.V.ToArray(), N = d.N.ToArray(), C = d.C.ToArray(), UV = d.UV.ToArray(), I = d.I.ToArray() });
            }
            return res;
        }

        /// <summary>Surfaces with those of one material put together (any thread).</summary>
        public static List<Surface> Join(IEnumerable<Surface> surfaces)
        {
            var res = new List<Surface>();
            foreach (var of in surfaces.GroupBy(s => s.Mat))
            {
                var parts = of.ToList();
                var r = new Surface
                {
                    Mat = of.Key, V = parts.SelectMany(s => s.V).ToArray(), N = parts.SelectMany(s => s.N).ToArray(), C = parts.SelectMany(s => s.C).ToArray(),
                    UV = parts.SelectMany(s => s.UV).ToArray(), I = new int[parts.Sum(s => s.I.Length)],
                };
                int v = 0, k = 0;
                foreach (var s in parts) { foreach (int i in s.I) r.I[k++] = v + i; v += s.V.Length; }
                res.Add(r);
            }
            return res;
        }

        /// <summary>(Stands for "no material" as a dictionary key.)</summary>
        static readonly Material Fallback = new StandardMaterial3D();

        /// <summary>The surface clustered in cells of cell metres (any thread).</summary>
        public static Surface Cluster(Surface s, float cell)
        {
            int nv = s.V.Length;
            var cellOf = new int[nv];
            var ids = new Dictionary<long, int>(nv / 4 + 16);
            var sum = new List<Vector3>();
            var count = new List<int>();
            float inv = 1f / cell;
            for (int k = 0; k < nv; k++)
            {
                var p = s.V[k];
                long key = ((long)(Mathf.FloorToInt(p.X * inv) & 0x1FFFFF) << 42) | ((long)(Mathf.FloorToInt(p.Y * inv) & 0x1FFFFF) << 21)
                    | (long)(Mathf.FloorToInt(p.Z * inv) & 0x1FFFFF);
                if (!ids.TryGetValue(key, out int id)) { id = sum.Count; ids[key] = id; sum.Add(Vector3.Zero); count.Add(0); }
                cellOf[k] = id;
                sum[id] += p;
                count[id]++;
            }
            var mid = new Vector3[sum.Count];
            for (int i = 0; i < mid.Length; i++) mid[i] = sum[i] / count[i];
            var seen = new HashSet<(int, int, int)>();
            var remap = new int[nv];
            Array.Fill(remap, -1);
            var outI = new List<int>(s.I.Length / 3);
            var keep = new List<int>();
            float minArea = cell * cell * 0.01f;
            for (int t = 0; t + 2 < s.I.Length; t += 3)
            {
                int a = s.I[t], b = s.I[t + 1], c = s.I[t + 2];
                int ca = cellOf[a], cb = cellOf[b], cc = cellOf[c];
                if (ca == cb || cb == cc || ca == cc) continue;
                // the same three cells turning the same way: one is enough (the other way is the wall's other side)
                var key = ca < cb && ca < cc ? (ca, cb, cc) : cb < cc ? (cb, cc, ca) : (cc, ca, cb);
                if (!seen.Add(key)) continue;
                var was = (s.V[b] - s.V[a]).Cross(s.V[c] - s.V[a]);
                var now = (mid[cb] - mid[ca]).Cross(mid[cc] - mid[ca]);
                if (now.Length() < minArea || now.Dot(was) <= 0f) continue;   // (squashed flat, or turned over)
                foreach (int k in new[] { a, b, c })
                {
                    if (remap[k] < 0) { remap[k] = keep.Count; keep.Add(k); }
                    outI.Add(remap[k]);
                }
            }
            var r = new Surface { Mat = s.Mat, V = new Vector3[keep.Count], N = new Vector3[keep.Count], C = new Color[keep.Count], UV = new Vector2[keep.Count], I = outI.ToArray() };
            for (int i = 0; i < keep.Count; i++)
            {
                int k = keep[i];
                r.V[i] = mid[cellOf[k]]; r.N[i] = s.N[k]; r.C[i] = s.C[k]; r.UV[i] = s.UV[k];
            }
            return r;
        }

        /// <summary>The surfaces as a mesh (main thread); null when nothing is left.</summary>
        public static ArrayMesh Make(List<Surface> surfaces)
        {
            ArrayMesh mesh = null;
            foreach (var s in surfaces)
            {
                if (s.I.Length == 0) continue;
                var arrays = new Godot.Collections.Array();
                arrays.Resize((int)Mesh.ArrayType.Max);
                arrays[(int)Mesh.ArrayType.Vertex] = s.V;
                arrays[(int)Mesh.ArrayType.Normal] = s.N;
                arrays[(int)Mesh.ArrayType.Color] = s.C;
                arrays[(int)Mesh.ArrayType.TexUV] = s.UV;
                arrays[(int)Mesh.ArrayType.Index] = s.I;
                mesh ??= new ArrayMesh();
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
                if (s.Mat != null) mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, s.Mat);
            }
            return mesh;
        }

        /// <summary>How many triangles (for the log).</summary>
        public static int Triangles(List<Surface> surfaces) { int n = 0; foreach (var s in surfaces) n += s.I.Length / 3; return n; }
    }
}
