// The shade in the creases, painted into a mesh's vertex colours as it is made (MeshBuilder.ToMesh): under a table's top,
// where a roof meets its chimney, between an animal's legs. It costs nothing while the game runs, so every graphics level
// has it; the screen's own ambient occlusion (High, Medium) only adds the finest of it.
//
// The mesh is summed up in a few hundred discs (every cell of a coarse grid has one per direction its faces look in: their
// place, their area), and each vertex adds up how much of its sky the discs that face it take away (Bunnell's disc to disc
// form factor). Discs seen from behind take nothing, so a part stuck into another does not go black, and as every vertex
// sees the same discs, the shade runs smoothly over dense meshes. A vertex looks from a little way into its own faces: a
// table's leg has its corners exactly on the table's underside, and would see nothing of it.
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Vector3 = Godot.Vector3;
using Vector4 = System.Numerics.Vector4;
using Num = System.Numerics.Vector3;

namespace Hearthwick.Art
{
    public static class Occlusion
    {
        /// <summary>What a fully closed-in corner's colour is multiplied by: dark, a little warm and purple, never black.</summary>
        static readonly Vector3 Deep = new(0.42f, 0.33f, 0.40f);
        /// <summary>The same in snow and ice, whose shade is blue.</summary>
        static readonly Vector3 Cold = new(0.44f, 0.58f, 0.78f);
        /// <summary>Nothing farther off than this (metres) shades a vertex, nor farther than this part of the mesh's size.</summary>
        const float Reach = 1.7f, ReachOf = 0.5f;
        /// <summary>How many discs a mesh is summed up in at most, and how many of its size the grid's cells are at first.</summary>
        const int MostDiscs = 260, Across = 9;
        /// <summary>A mesh of more vertices than this is left alone (nothing that big is seen from close by as a whole).</summary>
        const int MostVertices = 120000;

        /// <summary>The discs, a number to a list (the vertices go over them several at a time), filled up with discs of nothing to
        /// a whole number of the processor's lanes.</summary>
        sealed class Discs
        {
            public readonly int Count;
            public readonly float[] X, Y, Z, NX, NY, NZ, A;
            public Discs(int count)
            {
                Count = count;
                int n = (count + Lanes - 1) / Lanes * Lanes;
                X = new float[n]; Y = new float[n]; Z = new float[n]; NX = new float[n]; NY = new float[n]; NZ = new float[n]; A = new float[n];
            }
        }
        static readonly int Lanes = Vector<float>.Count;

        /// <summary>One surface's lists, as the builder has them.</summary>
        public readonly record struct Part(List<Vector3> V, List<Vector3> N, List<Color> C, List<int> I, bool Shaded);

        /// <summary>Time spent and vertices shaded since the start (MCP `world_perf`).</summary>
        static long ticks, vertices;
        public static (double Ms, long Vertices) Spent => (ticks * 1000.0 / Stopwatch.Frequency, vertices);

        /// <summary>Shades the parts' colours (those that take it) by all of the parts' faces. ground: the height of the ground the
        /// thing stands on (not a number: none), which closes in on its foot. strength: 1 as it is.</summary>
        public static void Shade(IReadOnlyList<Part> parts, float strength = 1f, float ground = float.NaN)
        {
            int nv = 0, nt = 0;
            foreach (var p in parts) { if (p.Shaded) nv += p.V.Count; nt += p.I.Count / 3; }
            if (nv == 0 || nv > MostVertices || nt < 2 || strength <= 0f) return;
            long t0 = Stopwatch.GetTimestamp();
            Vector3 lo = Vector3.Inf, hi = -Vector3.Inf;
            foreach (var p in parts) Bounds(p.V, ref lo, ref hi);
            var size = hi - lo;
            float across = Mathf.Max(size.X, Mathf.Max(size.Y, size.Z));
            if (!(across > 1e-3f)) return;
            float cell = across / Across;
            var discs = SumUp(parts, lo, ref cell);
            float reach = Mathf.Min(Reach, across * ReachOf), reach2 = reach * reach;
            bool grounded = !float.IsNaN(ground);
            float footing = Mathf.Min(0.4f, Mathf.Max(0.05f, size.Y * 0.3f));
            foreach (var p in parts)
            {
                if (!p.Shaded || p.V.Count == 0) continue;
                var eye = Eyes(p, cell * 0.3f);
                [MethodImpl(MethodImplOptions.AggressiveOptimization)]
                void One(int i)
                {
                    var n = p.N[i];
                    float occ = Taken(discs, eye[i], n, reach2);
                    if (grounded) occ += 0.5f * (1f - n.Y) * Mathf.Max(0f, 1f - Mathf.Max(0f, eye[i].Y - ground) / footing) * 0.75f;
                    float k = (1f - Mathf.Exp(-1.9f * occ)) * strength;
                    if (k < 0.004f) return;
                    var c = p.C[i];
                    // (light, with nothing warm in it)
                    float snow = Mathf.Clamp((Mathf.Min(c.R + 0.15f, c.G) - 0.6f) * 6f, 0f, 1f) * Mathf.Clamp((c.B - c.R + 0.005f) * 60f, 0f, 1f);
                    var to = snow > 0f ? Deep.Lerp(Cold, snow) : Deep;
                    p.C[i] = new Color(c.R * Mathf.Lerp(1f, to.X, k), c.G * Mathf.Lerp(1f, to.Y, k), c.B * Mathf.Lerp(1f, to.Z, k), c.A);
                }
                if ((long)p.V.Count * discs.Count > 400_000) Parallel.For(0, (p.V.Count + 255) / 256, b => { for (int i = b * 256, e = Math.Min(p.V.Count, i + 256); i < e; i++) One(i); });
                else for (int i = 0; i < p.V.Count; i++) One(i);
                ArrayPool<Vector3>.Shared.Return(eye);
            }
            Interlocked.Add(ref ticks, Stopwatch.GetTimestamp() - t0);
            Interlocked.Add(ref vertices, nv);
        }

        /// <summary>How much of its sky the discs take from a vertex at `at` that looks along n: several discs at a time.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        static float Taken(Discs d, Vector3 at, Vector3 n, float reach2)
        {
            Vector<float> ax = new(at.X), ay = new(at.Y), az = new(at.Z), nx = new(n.X), ny = new(n.Y), nz = new(n.Z);
            Vector<float> far = new(1f / reach2), pi = new(Mathf.Pi), tiny = new(1e-9f), zero = Vector<float>.Zero, one = Vector<float>.One, sum = zero;
            for (int o = 0; o < d.A.Length; o += Lanes)
            {
                Vector<float> dx = new Vector<float>(d.X, o) - ax, dy = new Vector<float>(d.Y, o) - ay, dz = new Vector<float>(d.Z, o) - az;
                var cr = Vector.Max(zero, nx * dx + ny * dy + nz * dz);
                var ce = Vector.Max(zero, -(new Vector<float>(d.NX, o) * dx + new Vector<float>(d.NY, o) * dy + new Vector<float>(d.NZ, o) * dz));
                var r2 = dx * dx + dy * dy + dz * dz + tiny;
                var a = new Vector<float>(d.A, o);
                sum += a * cr * ce / (r2 * (pi * r2 + a)) * Vector.Max(zero, one - r2 * far);
            }
            return Vector.Dot(sum, one);
        }

        static void Bounds(List<Vector3> list, ref Vector3 lo, ref Vector3 hi)
        {
            Num l = new(lo.X, lo.Y, lo.Z), h = new(hi.X, hi.Y, hi.Z);
            foreach (ref readonly var v in MemoryMarshal.Cast<Vector3, Num>(CollectionsMarshal.AsSpan(list))) { l = Num.Min(l, v); h = Num.Max(h, v); }
            lo = new Vector3(l.X, l.Y, l.Z); hi = new Vector3(h.X, h.Y, h.Z);
        }

        /// <summary>Where each vertex looks from: its place, moved towards the middle of its own faces by at most `most`, and off the
        /// surface by a hair. The array is borrowed, and longer than that.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        static Vector3[] Eyes(in Part p, float most)
        {
            var V = CollectionsMarshal.AsSpan(p.V);
            var N = CollectionsMarshal.AsSpan(p.N);
            var I = CollectionsMarshal.AsSpan(p.I);
            var res = ArrayPool<Vector3>.Shared.Rent(V.Length);
            var sum = ArrayPool<Vector4>.Shared.Rent(V.Length);
            Array.Clear(sum, 0, V.Length);
            for (int t = 0; t + 2 < I.Length; t += 3)
            {
                int a = I[t], b = I[t + 1], c = I[t + 2];
                Vector3 A = V[a], B = V[b], C = V[c];
                var mid = new Vector4((A.X + B.X + C.X) * (1f / 3f), (A.Y + B.Y + C.Y) * (1f / 3f), (A.Z + B.Z + C.Z) * (1f / 3f), 1f);
                sum[a] += mid; sum[b] += mid; sum[c] += mid;
            }
            for (int i = 0; i < V.Length; i++)
            {
                Vector3 v = V[i], n = N[i];
                var s = sum[i];
                if (s.W < 0.5f) { res[i] = v; continue; }
                float w = 1f / s.W, x = s.X * w - v.X, y = s.Y * w - v.Y, z = s.Z * w - v.Z, l = MathF.Sqrt(x * x + y * y + z * z);
                float k = l > 1e-6f ? MathF.Min(0.3f, most / l) : 0f;
                res[i] = new Vector3(v.X + x * k + n.X * 0.002f, v.Y + y * k + n.Y * 0.002f, v.Z + z * k + n.Z * 0.002f);
            }
            ArrayPool<Vector4>.Shared.Return(sum);
            return res;
        }

        /// <summary>The faces of one cell that look one way: their middles and normals by how large they are (W: how large in all).</summary>
        struct Sum { public Vector4 P; public Num N; }

        /// <summary>The cells the faces are added up in: so many a side, six ways to look in each.</summary>
        const int Side = Across + 1, Cells = Side * Side * Side * 6;

        /// <summary>The faces summed up in discs: one per cell of the grid and per axis they look along; where that makes more than
        /// MostDiscs, the cells are taken together to larger ones. cell comes back as large as they ended up.</summary>
        static Discs SumUp(IReadOnlyList<Part> parts, Vector3 lo, ref float cell)
        {
            var sums = ArrayPool<Sum>.Shared.Rent(Cells);
            Array.Clear(sums, 0, Cells);
            float inv = 1f / cell;
            var from = new Num(lo.X, lo.Y, lo.Z);
            foreach (var p in parts)
            {
                int all = p.I.Count / 3;
                const int Run = 6000;
                if (all <= Run * 2) { AddFaces(p, 0, all, from, inv, sums); continue; }
                // (a large mesh: several at a time, each into cells of its own)
                Parallel.For(0, (all + Run - 1) / Run, () => { var own = ArrayPool<Sum>.Shared.Rent(Cells); Array.Clear(own, 0, Cells); return own; },
                    (r, _, own) => { AddFaces(p, r * Run, Math.Min(all, (r + 1) * Run), from, inv, own); return own; },
                    own =>
                    {
                        lock (sums) for (int i = 0; i < Cells; i++) if (own[i].P.W > 0f) { sums[i].P += own[i].P; sums[i].N += own[i].N; }
                        ArrayPool<Sum>.Shared.Return(own);
                    });
            }
            int count = 0;
            for (int i = 0; i < Cells; i++) if (sums[i].P.W > 0f) count++;
            // (too many: into larger cells, by where each one's faces lie)
            while (count > MostDiscs)
            {
                cell *= Mathf.Clamp(MathF.Sqrt(count / (float)MostDiscs), 1.12f, 1.8f);
                var larger = ArrayPool<Sum>.Shared.Rent(Cells);
                Array.Clear(larger, 0, Cells);
                inv = 1f / cell;
                for (int i = 0; i < Cells; i++)
                {
                    ref var s = ref sums[i];
                    if (!(s.P.W > 0f)) continue;
                    float w = inv / s.P.W;
                    ref var into = ref larger[Index(s.P.X * w, s.P.Y * w, s.P.Z * w, i % 6)];
                    into.P += s.P; into.N += s.N;
                }
                ArrayPool<Sum>.Shared.Return(sums);
                sums = larger;
                count = 0;
                for (int i = 0; i < Cells; i++) if (sums[i].P.W > 0f) count++;
            }
            var res = new Discs(count);
            int o = 0;
            for (int i = 0; i < Cells; i++)
            {
                ref var s = ref sums[i];
                if (!(s.P.W > 0f)) continue;
                float l = s.N.Length(), w = 1f / s.P.W;
                var n = l > 1e-9f ? s.N / l : Num.UnitY;
                res.X[o] = s.P.X * w + lo.X; res.Y[o] = s.P.Y * w + lo.Y; res.Z[o] = s.P.Z * w + lo.Z;
                res.NX[o] = n.X; res.NY[o] = n.Y; res.NZ[o] = n.Z; res.A[o++] = l;
            }
            ArrayPool<Sum>.Shared.Return(sums);
            return res;
        }

        /// <summary>Faces t0 to t1 of a part, into the cells.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        static void AddFaces(in Part p, int t0, int t1, Num lo, float inv, Sum[] sums)
        {
            var V = MemoryMarshal.Cast<Vector3, Num>(CollectionsMarshal.AsSpan(p.V));
            var I = CollectionsMarshal.AsSpan(p.I);
            float near = 2.3f / (inv * inv);
            for (int t = t0 * 3; t < t1 * 3; t += 3)
            {
                Num a = V[I[t]] - lo, b = V[I[t + 1]] - lo, c = V[I[t + 2]] - lo, u = b - a, w = c - a;
                // (Godot's front faces are clockwise)
                var n = Num.Cross(w, u) * 0.5f;
                float l2 = n.LengthSquared();
                if (l2 < 1e-24f) continue;
                // (n is as long as the face is large)
                float area = MathF.Sqrt(l2), ab = u.LengthSquared(), ac = w.LengthSquared(), bc = (c - b).LengthSquared();
                float edge2 = ab > ac ? ab : ac;
                if (bc > edge2) edge2 = bc;
                float ax = MathF.Abs(n.X), ay = MathF.Abs(n.Y), az = MathF.Abs(n.Z);
                int side = ax >= ay && ax >= az ? (n.X > 0 ? 0 : 1) : ay >= az ? (n.Y > 0 ? 2 : 3) : n.Z > 0 ? 4 : 5;
                if (edge2 < near) { Add(sums, (a + b + c) * (1f / 3f), n, area, side, inv); continue; }
                float edge = MathF.Sqrt(edge2), high = 2f * area / edge;
                int k = Math.Clamp((int)(edge * inv), 1, Across);
                if (high * inv < 1.2f)
                {
                    // a long thin face (a board's, a beam's): in pieces along its longest edge, from q to r, its tip over `tip`
                    Num q = a, r = b, s = c;
                    if (ac >= ab && ac >= bc) { r = c; s = b; } else if (bc >= ab) { q = b; r = c; s = a; }
                    float tip = Math.Clamp(Num.Dot(s - q, r - q) / edge2, 0.001f, 0.999f), total = 0f;
                    for (int i = 0; i < k; i++) { float x = (i + 0.5f) / k; total += x < tip ? x / tip : (1f - x) / (1f - tip); }
                    var up = (s - (q + (r - q) * tip)) * 0.5f;
                    for (int i = 0; i < k; i++)
                    {
                        float x = (i + 0.5f) / k, part = x < tip ? x / tip : (1f - x) / (1f - tip);
                        Add(sums, q + (r - q) * x + up * part, n * (part / total), area * (part / total), side, inv);
                    }
                    continue;
                }
                // a big face: in k x k little ones
                float one = 1f / (k * k);
                Num uu = u / k, ww = w / k, small = n * one, third = (uu + ww) * (1f / 3f);
                for (int i = 0; i < k; i++)
                    for (int j = 0; j < k - i; j++)
                    {
                        var q = a + uu * i + ww * j + third;
                        Add(sums, q, small, area * one, side, inv);
                        if (j < k - i - 1) Add(sums, q + third, small, area * one, side, inv);
                    }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Index(float x, float y, float z, int side) =>
            ((Math.Clamp((int)x, 0, Side - 1) * Side + Math.Clamp((int)y, 0, Side - 1)) * Side + Math.Clamp((int)z, 0, Side - 1)) * 6 + side;

        /// <summary>A piece of a face into its cell: n as long as the piece is large.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Add(Sum[] sums, Num at, Num n, float area, int side, float inv)
        {
            ref var s = ref sums[Index(at.X * inv, at.Y * inv, at.Z * inv, side)];
            s.P += new Vector4(at * area, area);
            s.N += n;
        }
    }
}
