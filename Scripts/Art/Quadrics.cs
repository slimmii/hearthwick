// A mesh with fewer triangles that looks the same (quadric error metrics, in the way of Sven Forstmann's fast one: no queue, but
// passes with a rising threshold). Every point remembers the planes that met in it; two points of an edge are drawn together
// where that moves them the least off their planes, so flat stretches empty first and what is carved keeps its triangles. For
// what is sculpted as the surface of a field (Art/SurfaceNets.cs), whose triangles are all of a size: a statue keeps a quarter
// of them and nobody sees which are gone. (What is built of parts, unwelded, is simplified by MeshClusters.) Pure arithmetic:
// any thread.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public static class Quadrics
    {
        struct Q
        {
            public double A, B, C, D, E, F, G, H, I, J;   // a2 ab ac ad b2 bc bd c2 cd d2
            public static Q Plane(Vector3 n, float d, float w) { double a = n.X, b = n.Y, c = n.Z, e = d; return new Q { A = a * a * w, B = a * b * w, C = a * c * w, D = a * e * w, E = b * b * w, F = b * c * w, G = b * e * w, H = c * c * w, I = c * e * w, J = e * e * w }; }
            public static Q operator +(in Q l, in Q r) => new() { A = l.A + r.A, B = l.B + r.B, C = l.C + r.C, D = l.D + r.D, E = l.E + r.E, F = l.F + r.F, G = l.G + r.G, H = l.H + r.H, I = l.I + r.I, J = l.J + r.J };
            public readonly double At(Vector3 p) { double x = p.X, y = p.Y, z = p.Z; return A * x * x + 2 * B * x * y + 2 * C * x * z + 2 * D * x + E * y * y + 2 * F * y * z + 2 * G * y + H * z * z + 2 * I * z + J; }
        }

        struct Tri { public int A, B, C; public float E0, E1, E2, Least; public Vector3 N; public bool Gone, Dirty; public int this[int j] { readonly get => j == 0 ? A : j == 1 ? B : C; set { if (j == 0) A = value; else if (j == 1) B = value; else C = value; } } }
        struct Vert { public Vector3 P; public int Start, Count; public Q Q; }

        /// <summary>The mesh P, I (closed, its points shared) with at most about `target` triangles. weight: how much what is at a point
        /// matters (1: as anything else). from: for every point left, the one of P it was.</summary>
        public static (Vector3[] P, int[] I, int[] From) Reduce(Vector3[] P, int[] I, int target, Func<Vector3, float> weight = null)
        {
            int nt = I.Length / 3, left = nt;
            var t = new Tri[nt]; var v = new Vert[P.Length];
            for (int i = 0; i < nt; i++) t[i] = new Tri { A = I[i * 3], B = I[i * 3 + 1], C = I[i * 3 + 2] };
            for (int i = 0; i < v.Length; i++) v[i].P = P[i];
            for (int i = 0; i < nt; i++)
            {
                ref var r = ref t[i];
                Vector3 a = v[r.A].P, n = (v[r.B].P - a).Cross(v[r.C].P - a);
                float l = n.Length();
                r.N = l > 1e-12f ? n / l : Vector3.Up;
                var q = Q.Plane(r.N, -r.N.Dot(a), weight?.Invoke(a) ?? 1f);
                v[r.A].Q += q; v[r.B].Q += q; v[r.C].Q += q;
            }
            float Cost(int a, int b, out Vector3 at)
            {
                // (the best of either end and the middle: solving for the very best gains little on so even a mesh)
                var q = v[a].Q + v[b].Q;
                Vector3 pa = v[a].P, pb = v[b].P, pm = (pa + pb) * 0.5f;
                double det = q.A * (q.E * q.H - q.F * q.F) - q.B * (q.B * q.H - q.F * q.C) + q.C * (q.B * q.F - q.E * q.C);
                if (Math.Abs(det) > 1e-6)
                {
                    double x = -(q.D * (q.E * q.H - q.F * q.F) - q.B * (q.G * q.H - q.F * q.I) + q.C * (q.G * q.F - q.E * q.I)) / det;
                    double y = -(q.A * (q.G * q.H - q.F * q.I) - q.D * (q.B * q.H - q.F * q.C) + q.C * (q.B * q.I - q.G * q.C)) / det;
                    double z = -(q.A * (q.E * q.I - q.G * q.F) - q.B * (q.B * q.I - q.G * q.C) + q.D * (q.B * q.F - q.E * q.C)) / det;
                    at = new Vector3((float)x, (float)y, (float)z);
                    if (at.DistanceSquaredTo(pm) < pa.DistanceSquaredTo(pb) * 4f) return (float)Math.Max(0, q.At(at));
                }
                double ea = q.At(pa), eb = q.At(pb), em = q.At(pm), e = Math.Min(ea, Math.Min(eb, em));
                at = e == em ? pm : e == ea ? pa : pb;
                return (float)Math.Max(0, e);
            }
            void Costs(ref Tri r) { r.E0 = Cost(r.A, r.B, out _); r.E1 = Cost(r.B, r.C, out _); r.E2 = Cost(r.C, r.A, out _); r.Least = MathF.Min(r.E0, MathF.Min(r.E1, r.E2)); }
            for (int i = 0; i < nt; i++) Costs(ref t[i]);
            var refs = new List<(int T, int J)>(nt * 4);
            void Index()
            {
                int n = 0;
                for (int i = 0; i < nt; i++) if (!t[i].Gone) t[n++] = t[i];
                nt = n;
                for (int i = 0; i < v.Length; i++) v[i].Start = v[i].Count = 0;
                for (int i = 0; i < nt; i++) for (int j = 0; j < 3; j++) v[t[i][j]].Count++;
                int s = 0;
                for (int i = 0; i < v.Length; i++) { v[i].Start = s; s += v[i].Count; v[i].Count = 0; }
                refs.Clear();
                System.Runtime.InteropServices.CollectionsMarshal.SetCount(refs, s);
                for (int i = 0; i < nt; i++) for (int j = 0; j < 3; j++) { ref var q = ref v[t[i][j]]; refs[q.Start + q.Count++] = (i, j); }
            }
            bool[] drop0 = new bool[64], drop1 = new bool[64];
            // would a face about i0 turn over or grow thin if i0 went to p? drop: the faces that go with the edge
            bool Turns(Vector3 p, int i1, in Vert v0, ref bool[] drop)
            {
                if (drop.Length < v0.Count) drop = new bool[v0.Count * 2];
                for (int k = 0; k < v0.Count; k++)
                {
                    var (ti, j) = refs[v0.Start + k];
                    ref var r = ref t[ti];
                    drop[k] = false;
                    if (r.Gone) continue;
                    int a = r[(j + 1) % 3], b = r[(j + 2) % 3];
                    if (a == i1 || b == i1) { drop[k] = true; continue; }
                    Vector3 d1 = (v[a].P - p).Normalized(), d2 = (v[b].P - p).Normalized();
                    if (MathF.Abs(d1.Dot(d2)) > 0.995f) return true;
                    if (d1.Cross(d2).Normalized().Dot(r.N) < 0.25f) return true;
                }
                return false;
            }
            void Hand(int i0, in Vert old, bool[] drop)
            {
                for (int k = 0; k < old.Count; k++)
                {
                    var at = refs[old.Start + k];
                    ref var r = ref t[at.T];
                    if (r.Gone) continue;
                    if (drop[k]) { r.Gone = true; left--; continue; }
                    r[at.J] = i0;
                    r.Dirty = true;
                    var n = (v[r.B].P - v[r.A].P).Cross(v[r.C].P - v[r.A].P);
                    if (n.LengthSquared() > 1e-20f) r.N = n.Normalized();
                    Costs(ref r);
                    refs.Add(at);
                }
            }
            for (int pass = 0; pass < 120 && left > target; pass++)
            {
                if (pass % 5 == 0) Index();
                for (int i = 0; i < nt; i++) t[i].Dirty = false;
                float most = (float)(1e-10 * Math.Pow(pass + 3, 6));
                for (int i = 0; i < nt && left > target; i++)
                {
                    if (t[i].Gone || t[i].Dirty || t[i].Least > most) continue;
                    for (int j = 0; j < 3; j++)
                    {
                        if ((j == 0 ? t[i].E0 : j == 1 ? t[i].E1 : t[i].E2) > most) continue;
                        int i0 = t[i][j], i1 = t[i][(j + 1) % 3];
                        Vert v0 = v[i0], v1 = v[i1];
                        Cost(i0, i1, out var p);
                        if (Turns(p, i1, v0, ref drop0) || Turns(p, i0, v1, ref drop1)) continue;
                        v[i0].P = p; v[i0].Q = v0.Q + v1.Q;
                        int start = refs.Count;
                        Hand(i0, v0, drop0); Hand(i0, v1, drop1);
                        v[i0].Start = start; v[i0].Count = refs.Count - start;
                        v[i1].Count = 0;
                        break;
                    }
                }
            }
            var at2 = new int[v.Length]; Array.Fill(at2, -1);
            var outP = new List<Vector3>(); var from = new List<int>(); var outI = new List<int>(left * 3);
            for (int i = 0; i < nt; i++)
            {
                if (t[i].Gone) continue;
                for (int j = 0; j < 3; j++)
                {
                    int k = t[i][j];
                    if (at2[k] < 0) { at2[k] = outP.Count; outP.Add(v[k].P); from.Add(k); }
                    outI.Add(at2[k]);
                }
            }
            return (outP.ToArray(), outI.ToArray(), from.ToArray());
        }
    }
}
