// The 3D cumulus' meshes (sketched in tools/blender_sketch/clouds.py, which this follows line by line): a heap of soft
// puffs over a flat base, built as one mesh. Model units: the base at y = 0, the top at y = 1, about 2 long (x) and 1
// deep (z).
//   - the base: low domes scattered over an elliptical footprint (no rows), smaller toward its rim; everything under
//     y = 0 is squashed smoothly into a thin layer, so the cloud has a flat underside that rounds off into its sides
//   - the body: domes over the inner footprint, rising toward a core set off the middle (so the heap leans)
//   - the heads: one to three big domes round the core
//   - the cauliflower: two generations of puffs sunk into the upper side of the body and heads, poking out of them
// Per vertex the mesh keeps what clouds.gdshader needs besides the puff's own normal: the normal of the whole heap in
// COLOR.rgb (the gradient of a soft union of the puffs, so the cloud is lit as one volume and its puffs only show as
// lumps on it), and how deep in a crease between puffs it lies in COLOR.a. Faces buried inside another puff are left out.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.World
{
    public sealed partial class Clouds
    {
        enum PuffKind { Base, Body, Head, Bump }

        readonly record struct Blob(Vector3 C, Vector3 R, PuffKind Kind)
        {
            /// <summary>How far out of the puff a point is: |(p - c) / r| (1 on its surface).</summary>
            public float Q(Vector3 p)
            {
                var d = p - C;
                return MathF.Sqrt(d.X * d.X / (R.X * R.X) + d.Y * d.Y / (R.Y * R.Y) + d.Z * d.Z / (R.Z * R.Z));
            }
        }

        /// <summary>The puffs of one cumulus; tower (0..1) heaps it higher.</summary>
        static List<Blob> CloudShape(Random rng, float tower)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float ln = R(1.6f, 2.4f), dep = R(0.8f, 1.15f);
            var puffs = new List<Blob>();
            float Ell(float x, float z) => MathF.Sqrt(Sq(x / (ln * 0.5f)) + Sq(z / (dep * 0.5f)));
            // the base: low domes scattered over the footprint, kept apart, smaller toward its rim (cut flat at y = 0)
            int bases = 0, want = (int)(ln * dep * 6);
            for (int tries = 0; tries < 400 && bases < want; tries++)
            {
                float x = R(-0.5f, 0.5f) * ln, z = R(-0.5f, 0.5f) * dep;
                float e = Ell(x, z);
                if (e > 0.9f) continue;
                var at = new Vector3(x, 0, z);
                if (puffs.Exists(p => (p.C - at).Length() < 0.22f)) continue;
                float r = R(0.24f, 0.34f) * (1 - 0.35f * e * e);
                puffs.Add(new Blob(new Vector3(x, r * 0.1f, z), new Vector3(r * 1.3f, r * 0.85f, r * 1.2f), PuffKind.Base));
                bases++;
            }
            // the body: domes over the inner footprint, higher toward the core
            var core = new Vector3(R(-0.22f, 0.22f) * ln, 0, R(-0.12f, 0.12f) * dep);
            int m = rng.Next(6, 10);
            for (int k = 0; k < m; k++)
            {
                float a = R(0, Mathf.Tau), d = MathF.Sqrt((float)rng.NextDouble()) * 0.62f;
                float x = MathF.Cos(a) * d * ln * 0.5f, z = MathF.Sin(a) * d * dep * 0.5f;
                float h = MathF.Max(0f, 1 - Sq((new Vector3(x, 0, z) - core).Length() / (ln * 0.55f)));
                float r = R(0.24f, 0.34f) * (0.65f + 0.45f * h);
                float y = 0.1f + h * (0.2f + 0.3f * tower);
                puffs.Add(new Blob(new Vector3(x, y, z), new Vector3(r * 1.15f, r * 0.95f, r * 1.05f), PuffKind.Body));
            }
            // the heads: one to three big domes round the core, the first the highest
            int n = rng.Next(1, 4);
            for (int k = 0; k < n; k++)
            {
                float r = R(0.32f, 0.42f) * (k == 0 ? 1.12f : 0.85f) * (0.85f + 0.3f * tower);
                var off = k == 0 ? Vector3.Zero : new Vector3((k == 1 ? 1 : -1) * R(0.22f, 0.34f) * ln, 0, R(-0.1f, 0.1f) * dep);
                var c = core + off;
                puffs.Add(new Blob(new Vector3(c.X, r * 0.7f + 0.1f + 0.25f * tower * (k == 0 ? 1f : 0.6f), c.Z), new Vector3(r * 1.12f, r, r * 1.02f), PuffKind.Head));
            }
            // the cauliflower: two generations of puffs sunk into the upper side of the body and heads (each sticks out of
            // the heap by about a fifth of its parent), the second smaller, also on the first
            void Sprout(PuffKind k0, PuffKind k1, int count, float s0, float s1, float sink)
            {
                var parents = puffs.FindAll(p => p.Kind == k0 || p.Kind == k1);
                float total = 0f;
                foreach (var p in parents) total += p.R.X * p.R.X;
                for (int tries = 0; count > 0 && tries < 300; tries++)
                {
                    // a parent, the bigger the likelier
                    float pick = (float)rng.NextDouble() * total;
                    var par = parents[^1];
                    foreach (var p in parents) { pick -= p.R.X * p.R.X; if (pick <= 0f) { par = p; break; } }
                    float a = R(0, Mathf.Tau), up = R(0.2f, 0.95f), side = MathF.Sqrt(1 - up * up);
                    var d = new Vector3(MathF.Cos(a) * side, up, MathF.Sin(a) * side);
                    float r = par.R.Y * R(s0, s1);
                    var q = par.C + d * par.R * sink;
                    // it must stick out of the heap, not sink into another puff
                    var tip = q + d * r;
                    if (puffs.Exists(p => p.Q(tip) < 0.95f)) continue;
                    puffs.Add(new Blob(q, new Vector3(r * 1.08f, r * 0.95f, r), PuffKind.Bump));
                    count--;
                }
            }
            Sprout(PuffKind.Body, PuffKind.Head, rng.Next(9, 14), 0.42f, 0.58f, 0.72f);
            Sprout(PuffKind.Head, PuffKind.Bump, rng.Next(12, 19), 0.36f, 0.5f, 0.78f);
            float top = 0f;
            foreach (var p in puffs) top = MathF.Max(top, p.C.Y + p.R.Y);
            for (int i = 0; i < puffs.Count; i++) puffs[i] = puffs[i] with { C = puffs[i].C / top, R = puffs[i].R / top };
            return puffs;
        }

        static float Sq(float v) => v * v;

        /// <summary>The soft union's falloff (larger: the heap's normal follows each puff more closely).</summary>
        const float Soft = 3f;

        static Vector3 HeapNormal(Vector3 p, List<Blob> puffs)
        {
            var g = Vector3.Zero;
            foreach (var b in puffs)
            {
                var d = p - b.C;
                var s = new Vector3(d.X / (b.R.X * b.R.X), d.Y / (b.R.Y * b.R.Y), d.Z / (b.R.Z * b.R.Z));
                float q2 = d.X * s.X + d.Y * s.Y + d.Z * s.Z;
                if (q2 > 6f) continue;   // (its weight there is nothing)
                g += s * MathF.Exp(-Soft * (q2 - 1));
            }
            return g.LengthSquared() > 1e-18f ? g.Normalized() : Vector3.Up;
        }

        /// <summary>0 in the open .. 1 deep in a crease: how much of the other puffs lies just outside this point.</summary>
        static float Crease(Vector3 p, Vector3 n, int self, List<Blob> puffs)
        {
            var s = p + n * 0.12f;
            float occ = 0f;
            for (int k = 0; k < puffs.Count; k++)
                if (k != self) occ += 0.6f * MathF.Max(0f, 1f - (puffs[k].Q(s) - 0.9f) / 0.9f);
            return MathF.Min(1f, occ);
        }

        /// <summary>Under the base (y below 0) the heap is squashed to this much of its depth, the squash setting in over
        /// about BaseSoft (model units).</summary>
        const float BaseSquash = 0.12f, BaseSoft = 0.06f;

        /// <summary>A cumulus' triangles: positions and puff normals in model units, the heap's normal and the crease
        /// packed in the colours (clouds.gdshader).</summary>
        readonly record struct CloudGeometry(Vector3[] V, Vector3[] N, Color[] C, int[] I);

        /// <summary>One cumulus' triangles from its puffs (CloudShape); coarse for the wall round the world's end, which
        /// is only ever seen from afar. Touches nothing of the engine, so the clouds are built side by side.</summary>
        static CloudGeometry BuildCloud(List<Blob> puffs, bool coarse = false)
        {
            var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color>();
            var I = new List<int>();
            static Color Pack(Vector3 heap, float crease) => new(heap.X * 0.5f + 0.5f, heap.Y * 0.5f + 0.5f, heap.Z * 0.5f + 0.5f, crease);
            // Godot's front faces are clockwise seen from the front: the winding follows the normals
            void Tri(int a, int b, int c)
            {
                var face = (V[b] - V[a]).Cross(V[c] - V[a]);
                if (face.LengthSquared() < 1e-14f) return;
                if (face.Dot(N[a] + N[b] + N[c]) > 0f) (b, c) = (c, b);
                I.Add(a); I.Add(b); I.Add(c);
            }
            // per vertex: which other puffs it lies inside (a face is left out only when one puff holds all its corners:
            // corners inside different puffs can leave the face's middle outside both)
            var buriedIn = new List<ulong>();
            for (int i = 0; i < puffs.Count; i++)
            {
                var (c, r, _) = puffs[i];
                // the round heads finest (their outline is what you see), the small cauliflower coarsest
                (int lat, int lon) = r.Y > 0.3f ? (16, 26) : r.X > 0.2f ? (12, 20) : (8, 13);
                if (coarse) { lat = lat * 3 / 5; lon = lon * 3 / 5; }
                int first = V.Count;
                buriedIn.Clear();
                for (int a = 0; a <= lat; a++)
                {
                    float t = Mathf.Pi * a / lat;
                    for (int b = 0; b < lon; b++)
                    {
                        float ph = Mathf.Tau * b / lon;
                        var u = new Vector3(MathF.Sin(t) * MathF.Cos(ph), MathF.Cos(t), MathF.Sin(t) * MathF.Sin(ph));
                        var p = c + u * r;
                        var nb = new Vector3(u.X / r.X, u.Y / r.Y, u.Z / r.Z).Normalized();
                        ulong inside = 0;
                        for (int k = 0; k < puffs.Count && k < 64; k++)
                            if (k != i && puffs[k].Q(p) < 0.985f) inside |= 1UL << k;
                        buriedIn.Add(inside);
                        bool buried = inside != 0;
                        var nh = buried ? nb : HeapNormal(p, puffs);
                        // (in the pockets between puffs the heap's normal can point back into the cloud: there the
                        // puff's own holds, so a pocket glimpsed through a soft rim is not lit like a top)
                        nh = nb.Lerp(nh, Mathf.Clamp(nb.Dot(nh) / 0.3f, 0f, 1f)).Normalized();
                        float crease = buried ? 0f : Crease(p, nb, i, puffs);
                        if (p.Y < 0f)
                        {
                            // under the base the whole heap is squashed flat (smoothly, so the base rounds off into the
                            // sides): a flat, soft underside instead of a cut
                            float e = MathF.Exp(p.Y / BaseSoft), slope = BaseSquash + (1 - BaseSquash) * e;
                            p.Y = BaseSquash * p.Y - (1 - BaseSquash) * BaseSoft * (1 - e);
                            nb = new Vector3(nb.X, nb.Y / slope, nb.Z).Normalized();
                            nh = new Vector3(nh.X, nh.Y / slope, nh.Z).Normalized();
                        }
                        V.Add(p); N.Add(nb); C.Add(Pack(nh, crease));
                    }
                }
                for (int a = 0; a < lat; a++)
                    for (int b = 0; b < lon; b++)
                    {
                        int o0 = a * lon + b, o1 = a * lon + (b + 1) % lon, o2 = o1 + lon, o3 = o0 + lon;
                        if ((buriedIn[o0] & buriedIn[o1] & buriedIn[o2] & buriedIn[o3]) != 0) continue;
                        Tri(first + o0, first + o1, first + o2);
                        Tri(first + o0, first + o2, first + o3);
                    }
            }
            return new CloudGeometry(V.ToArray(), N.ToArray(), C.ToArray(), I.ToArray());
        }

        /// <summary>A cloud's geometry as a mesh with the clouds' material. UV.x is zero for a cloud of its own and, for
        /// the wall's merged banks, the bank's number plus one (clouds.gdshader takes its transform from wall_xf).</summary>
        ArrayMesh CloudMesh(CloudGeometry g, Vector2[] uv = null)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = g.V;
            arrays[(int)Mesh.ArrayType.Normal] = g.N;
            arrays[(int)Mesh.ArrayType.Color] = g.C;
            arrays[(int)Mesh.ArrayType.TexUV] = uv ?? new Vector2[g.V.Length];
            arrays[(int)Mesh.ArrayType.Index] = g.I;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, mat);
            return mesh;
        }
    }
}
