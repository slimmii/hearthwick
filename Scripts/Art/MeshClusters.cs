// A simpler stand-in of a mesh for seeing it from afar, by vertex clustering: every vertex is moved to the middle of
// the vertices in its cell of a grid (Cell metres), triangles whose corners fall into fewer than three cells are
// dropped, and of triangles over the same three cells (turning the same way) one is kept. The survivors keep their
// corners' colours, normals and UVs, so the paint, the timber and the roof tiles' colours stay; what is smaller than a
// cell (beams, frames, the stones of a wall) melts into the surface it sits on. One pass over the vertices: fast
// enough to run for every lot as it is built, off the main thread (Gather and Cluster; only Make is the main thread's).
// Unlike Godot's own LOD generation (meshoptimizer, seconds for the whole valley) it needs no welded seams.
using System;
using System.Buffers;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public static class MeshClusters
    {
        /// <summary>One surface's arrays (and its material, which only the main thread touches). The arrays are borrowed (ArrayPool) and
        /// longer than what is in them: Verts and Indices say how much that is, never their Length. A house is some 25 MB of them, and to
        /// make them anew for every house one comes near was more garbage than all the rest of the game's. So whoever is done with a
        /// surface gives them back (Free; after it they are gone), and one that is to stay is Kept.</summary>
        public sealed class Surface
        {
            public Material Mat;
            /// <summary>How many vertices and how many indices it has.</summary>
            public int Verts, Indices;
            public Vector3[] V, N;
            public Color[] C;
            public Vector2[] UV;
            public int[] I;
            /// <summary>The bones each vertex goes along with (null: none).</summary>
            public MeshBuilder.Bones[] B;
            bool borrowed;

            public Surface(int verts, int indices, bool bones = false)
            {
                (Verts, Indices, borrowed) = (verts, indices, true);
                V = Pool<Vector3>.Rent(verts); N = Pool<Vector3>.Rent(verts); C = Pool<Color>.Rent(verts); UV = Pool<Vector2>.Rent(verts);
                if (bones) B = Pool<MeshBuilder.Bones>.Rent(verts);
                I = Pool<int>.Rent(indices);
            }
            Surface() { }

            /// <summary>Gives its arrays back: nobody may read them any more. (Its counts stay; one that is Kept is left alone.)</summary>
            public void Free()
            {
                if (!borrowed) return;
                FreeVertices();
                if (I != null) Pool<int>.Return(I);
                I = null;
                borrowed = false;
            }
            /// <summary>The same for all but its indices, which somebody else has taken over.</summary>
            public void FreeVertices()
            {
                if (!borrowed || V == null) return;
                Pool<Vector3>.Return(V); Pool<Vector3>.Return(N); Pool<Color>.Return(C); Pool<Vector2>.Return(UV);
                if (B != null) Pool<MeshBuilder.Bones>.Return(B);
                V = N = null; C = null; UV = null; B = null;
            }

            /// <summary>The same surface with arrays of its own, as large as they need be: for one that is held on to. This one is freed.</summary>
            public Surface Kept()
            {
                if (!borrowed) return this;
                var r = new Surface { Mat = Mat, Verts = Verts, Indices = Indices, V = V[..Verts], N = N[..Verts], C = C[..Verts], UV = UV[..Verts], I = I[..Indices], B = B?[..Verts] };
                Free();
                return r;
            }

            /// <summary>Puts another's vertices behind the first so many of its own.</summary>
            public void CopyVertices(Surface s, int at)
            {
                Array.Copy(s.V, 0, V, at, s.Verts); Array.Copy(s.N, 0, N, at, s.Verts); Array.Copy(s.C, 0, C, at, s.Verts); Array.Copy(s.UV, 0, UV, at, s.Verts);
                if (B != null && s.B != null) Array.Copy(s.B, 0, B, at, s.Verts);
            }
        }

        /// <summary>Where the arrays come from.</summary>
        static class Pool<T>
        {
            public static T[] Rent(int n) => ArrayPool<T>.Shared.Rent(n);
            public static void Return(T[] a) => ArrayPool<T>.Shared.Return(a);
        }

        /// <summary>What was built, each piece moved to its place, those of one material put together (any thread, once their
        /// builders are done with: after ToMesh or Prepare). Reading it back from the meshes would keep the main thread
        /// waiting for the graphics card.</summary>
        public static List<Surface> Gather(IEnumerable<(MeshBuilder Shape, Transform3D At)> shapes)
        {
            var all = new List<Surface>();
            foreach (var (shape, at) in shapes)
                foreach (var s in shape.Surfaces())
                {
                    if (at != Transform3D.Identity)
                        for (int k = 0; k < s.Verts; k++) { s.V[k] = at * s.V[k]; s.N[k] = (at.Basis * s.N[k]).Normalized(); }
                    all.Add(s);
                }
            return Join(all);
        }

        /// <summary>Surfaces with those of one material put together (any thread). They are freed, but for those that are Kept.</summary>
        public static List<Surface> Join(IEnumerable<Surface> surfaces)
        {
            var kinds = new List<List<Surface>>();
            foreach (var s in surfaces)
            {
                List<Surface> of = null;
                foreach (var k in kinds) if (Equals(k[0].Mat, s.Mat)) { of = k; break; }
                if (of == null) kinds.Add(of = new());
                of.Add(s);
            }
            var res = new List<Surface>(kinds.Count);
            foreach (var parts in kinds)
            {
                int nv = 0, ni = 0;
                foreach (var s in parts) { nv += s.Verts; ni += s.Indices; }
                var r = new Surface(nv, ni) { Mat = parts[0].Mat };
                int v = 0, k = 0;
                foreach (var s in parts)
                {
                    r.CopyVertices(s, v);
                    for (int i = 0; i < s.Indices; i++) r.I[k++] = v + s.I[i];
                    v += s.Verts;
                    s.Free();
                }
                res.Add(r);
            }
            return res;
        }

        /// <summary>Each surface clustered in cells of cell metres (any thread); what they were is freed.</summary>
        public static List<Surface> Simplify(List<Surface> surfaces, float cell)
        {
            var res = new List<Surface>(surfaces.Count);
            foreach (var s in surfaces) { res.Add(Cluster(s, cell)); s.Free(); }
            return res;
        }

        /// <summary>The surface clustered in cells of cell metres (any thread); null as soon as it has more than `most` indices.</summary>
        public static Surface Cluster(Surface s, float cell, int most = int.MaxValue)
        {
            var V = s.V; var I = s.I;
            int nv = s.Verts, ni = s.Indices;
            // (open addressing: this runs over every mesh there is when the game starts)
            int size = 16;
            while (size < nv * 2) size <<= 1;
            var pool = ArrayPool<int>.Shared; var longs = ArrayPool<long>.Shared; var points = ArrayPool<Vector3>.Shared;
            int[] cellOf = pool.Rent(nv), slot = pool.Rent(size), remap = pool.Rent(nv);
            long[] keyOf = longs.Rent(size);
            Array.Fill(slot, -1, 0, size); Array.Fill(remap, -1, 0, nv);
            // (the cells: what lies in each added up, and how many that are)
            var mid = points.Rent(nv); var count = pool.Rent(nv);
            int cells = 0;
            float inv = 1f / cell;
            int mask = size - 1;
            for (int k = 0; k < nv; k++)
            {
                var p = V[k];
                long key = ((long)(Mathf.FloorToInt(p.X * inv) & 0x1FFFFF) << 42) | ((long)(Mathf.FloorToInt(p.Y * inv) & 0x1FFFFF) << 21)
                    | (long)(Mathf.FloorToInt(p.Z * inv) & 0x1FFFFF);
                int h = Hash(key) & mask;
                while (slot[h] >= 0 && keyOf[h] != key) h = (h + 1) & mask;
                int id = slot[h];
                if (id < 0) { slot[h] = id = cells++; keyOf[h] = key; mid[id] = p; count[id] = 1; }
                else { mid[id] += p; count[id]++; }
                cellOf[k] = id;
            }
            for (int i = 0; i < cells; i++) mid[i] /= count[i];
            int tris = ni / 3, tsize = 16;
            while (tsize < tris * 2) tsize <<= 1;
            // the triangles seen: which two cells (packed) and the third
            int[] third = pool.Rent(tsize); long[] pair = longs.Rent(tsize);
            Array.Fill(third, -1, 0, tsize);
            int tmask = tsize - 1;
            var outI = pool.Rent(Math.Min(ni, most)); var keep = pool.Rent(nv);
            int outs = 0, kept = 0;
            float minArea = cell * cell * 0.01f;
            bool over = false;
            for (int t = 0; t + 2 < ni; t += 3)
            {
                int a = I[t], b = I[t + 1], c = I[t + 2];
                int ca = cellOf[a], cb = cellOf[b], cc = cellOf[c];
                if (ca == cb || cb == cc || ca == cc) continue;
                // the same three cells turning the same way: one is enough (the other way is the wall's other side)
                var (x, y, z) = ca < cb && ca < cc ? (ca, cb, cc) : cb < cc ? (cb, cc, ca) : (cc, ca, cb);
                long key = ((long)x << 32) | (uint)y;
                int h = (Hash(key) ^ z * 0x2545F491) & tmask;
                bool seen = false;
                while (third[h] >= 0) { if (third[h] == z && pair[h] == key) { seen = true; break; } h = (h + 1) & tmask; }
                if (seen) continue;
                third[h] = z; pair[h] = key;
                var was = (V[b] - V[a]).Cross(V[c] - V[a]);
                var now = (mid[cb] - mid[ca]).Cross(mid[cc] - mid[ca]);
                if (now.Length() < minArea || now.Dot(was) <= 0f) continue;   // (squashed flat, or turned over)
                if (outs + 3 > most) { over = true; break; }
                Out(a); Out(b); Out(c);
            }
            void Out(int k)
            {
                if (remap[k] < 0) { remap[k] = kept; keep[kept++] = k; }
                outI[outs++] = remap[k];
            }
            Surface r = null;
            if (!over)
            {
                r = new Surface(kept, outs, s.B != null) { Mat = s.Mat };
                Array.Copy(outI, r.I, outs);
                for (int i = 0; i < kept; i++)
                {
                    int k = keep[i];
                    r.V[i] = mid[cellOf[k]]; r.N[i] = s.N[k]; r.C[i] = s.C[k]; r.UV[i] = s.UV[k];
                    if (s.B != null) r.B[i] = s.B[k];
                }
            }
            pool.Return(cellOf); pool.Return(slot); pool.Return(remap); pool.Return(third); longs.Return(keyOf); longs.Return(pair);
            points.Return(mid); pool.Return(count); pool.Return(outI); pool.Return(keep);
            return r;
        }

        static int Hash(long k)
        {
            ulong h = (ulong)k * 0x9E3779B97F4A7C15UL;
            return (int)(h >> 33);
        }

        /// <summary>The surfaces as a mesh (main thread); null when nothing is left. They are freed, but for those that are Kept.</summary>
        public static ArrayMesh Make(List<Surface> surfaces)
        {
            ArrayMesh mesh = null;
            foreach (var s in surfaces)
            {
                if (s.Indices == 0) { s.Free(); continue; }
                mesh ??= new ArrayMesh();
                PlainMeshes.Hand(mesh, s, null);
                s.Free();
                if (s.Mat != null) mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, s.Mat);
            }
            return mesh;
        }

        /// <summary>How many triangles (for the log).</summary>
        public static int Triangles(List<Surface> surfaces) { int n = 0; foreach (var s in surfaces) n += s.Indices / 3; return n; }
    }
}
