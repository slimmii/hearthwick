// A skin over a field (surface nets): one smooth closed mesh of where the field is 0, inside where it is below. What an
// animal's muscles are described as (Ambient/AnimalMeshes.HorseSkin.cs) and what one sees of them. Its points are drawn onto the
// surface itself and get their normals from the field, so there is no seam in it anywhere. Blocks the field says are far
// from the surface are passed over, so it costs what the surface is large, not the box.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Hearthwick.Art
{
    public static class SurfaceNets
    {
        /// <summary>The skin's points, the way out at each, its triangles (three points each).</summary>
        public sealed record Skin(Vector3[] P, Vector3[] N, int[] I);

        /// <summary>The skin of `field` between lo and hi in cells of `cell` metres. The field gives about the distance to the
        /// surface near it, and never much less than half of it (what is said to be far is passed over). e: how far apart it is felt
        /// for its slope (finer than what is carved in it). rough: made on all threads, for whoever simplifies it (Art/Quadrics.cs) and
        /// draws what is left onto the surface: its points are only about there and get no normals.</summary>
        public static Skin Make(Func<Vector3, float> field, Vector3 lo, Vector3 hi, float cell, float e = 0.004f, bool rough = false)
        {
            void Each(int n, Action<int> work) { if (rough) Parallel.For(0, n, work); else for (int i = 0; i < n; i++) work(i); }
            var size = (hi - lo) / cell;
            int nx = Mathf.CeilToInt(size.X) + 1, ny = Mathf.CeilToInt(size.Y) + 1, nz = Mathf.CeilToInt(size.Z) + 1;
            const int B = 4;
            var f = new float[nx * ny * nz];
            Array.Fill(f, float.NaN);
            int Ix(int x, int y, int z) => (x * ny + y) * nz + z;
            Vector3 At(float x, float y, float z) => lo + new Vector3(x, y, z) * cell;
            float reach = cell * B * 0.87f * (rough ? 1.2f : 1.6f);
            int bnx = (nx + B - 1) / B, bny = (ny + B - 1) / B, bnz = (nz + B - 1) / B;
            var mids = new float[bnx * bny * bnz];
            Each(bnx, bx => { for (int by = 0; by < bny; by++) for (int bz = 0; bz < bnz; bz++) mids[(bx * bny + by) * bnz + bz] = field(At((bx + 0.5f) * B, (by + 0.5f) * B, (bz + 0.5f) * B)); });
            var near = new bool[f.Length];
            for (int bx = 0; bx < bnx; bx++)
                for (int by = 0; by < bny; by++)
                    for (int bz = 0; bz < bnz; bz++)
                    {
                        float m = mids[(bx * bny + by) * bnz + bz];
                        bool far = Mathf.Abs(m) > reach;
                        for (int x = bx * B; x <= Math.Min(bx * B + B, nx - 1); x++)
                            for (int y = by * B; y <= Math.Min(by * B + B, ny - 1); y++)
                                for (int z = bz * B; z <= Math.Min(bz * B + B, nz - 1); z++)
                                {
                                    int i = Ix(x, y, z);
                                    if (!far) near[i] = true;
                                    else if (float.IsNaN(f[i])) f[i] = m;
                                }
                    }
            Each(nx, x => { for (int y = 0; y < ny; y++) for (int z = 0; z < nz; z++) { int i = Ix(x, y, z); if (near[i]) f[i] = field(At(x, y, z)); } });
            // a point in every cell the surface goes through: the middle of where it cuts the cell's edges
            var idx = new int[f.Length];
            Array.Fill(idx, -1);
            var P = new List<Vector3>();
            Span<float> c = stackalloc float[8];
            for (int x = 0; x < nx - 1; x++)
                for (int y = 0; y < ny - 1; y++)
                    for (int z = 0; z < nz - 1; z++)
                    {
                        int neg = 0;
                        for (int k = 0; k < 8; k++) { c[k] = f[Ix(x + (k >> 2), y + (k >> 1 & 1), z + (k & 1))]; if (c[k] < 0f) neg++; }
                        if (neg is 0 or 8) continue;
                        var sum = Vector3.Zero; int n = 0;
                        for (int k = 0; k < 8; k++)
                            for (int ax = 0; ax < 3; ax++)
                            {
                                int bit = 4 >> ax;
                                if ((k & bit) != 0) continue;
                                float a = c[k], b = c[k | bit];
                                if (a < 0f == b < 0f) continue;
                                var p = new Vector3(k >> 2, k >> 1 & 1, k & 1);
                                p[ax] += a / (a - b);
                                sum += p; n++;
                            }
                        idx[Ix(x, y, z)] = P.Count;
                        sum /= n;
                        P.Add(At(x + sum.X, y + sum.Y, z + sum.Z));
                    }
            // drawn onto the surface
            var N = new Vector3[P.Count];
            Each(N.Length, i => { var p = P[i]; if (rough) Nudge(field, ref p, e, cell * 0.5f); else N[i] = Draw(field, ref p, e, cell * 0.5f); P[i] = p; });
            // a face over every edge of the grid it cuts, split along its shorter diagonal (clockwise, seen from outside)
            var I = new List<int>(P.Count * 6);
            void Face(int a, int b, int c2, int d, bool flip)
            {
                if (a < 0 || b < 0 || c2 < 0 || d < 0) return;
                if (flip) (b, d) = (d, b);
                if (P[a].DistanceSquaredTo(P[c2]) <= P[b].DistanceSquaredTo(P[d])) { I.Add(a); I.Add(b); I.Add(c2); I.Add(a); I.Add(c2); I.Add(d); }
                else { I.Add(b); I.Add(c2); I.Add(d); I.Add(b); I.Add(d); I.Add(a); }
            }
            for (int x = 1; x < nx - 1; x++)
                for (int y = 1; y < ny - 1; y++)
                    for (int z = 1; z < nz - 1; z++)
                    {
                        float a = f[Ix(x, y, z)];
                        if (a < 0f != f[Ix(x + 1, y, z)] < 0f) Face(idx[Ix(x, y, z)], idx[Ix(x, y - 1, z)], idx[Ix(x, y - 1, z - 1)], idx[Ix(x, y, z - 1)], a < 0f);
                        if (a < 0f != f[Ix(x, y + 1, z)] < 0f) Face(idx[Ix(x, y, z)], idx[Ix(x - 1, y, z)], idx[Ix(x - 1, y, z - 1)], idx[Ix(x, y, z - 1)], a >= 0f);
                        if (a < 0f != f[Ix(x, y, z + 1)] < 0f) Face(idx[Ix(x, y, z)], idx[Ix(x - 1, y, z)], idx[Ix(x - 1, y - 1, z)], idx[Ix(x, y - 1, z)], a < 0f);
                    }
            return new Skin(P.ToArray(), N, I.ToArray());
        }

        /// <summary>Draws a point onto the surface near it (at most `most` a step, two steps) and gives the way out there.</summary>
        public static Vector3 Draw(Func<Vector3, float> field, ref Vector3 p, float e, float most)
        {
            for (int k = 0; ; k++)
            {
                var g = new Vector3(field(p + new Vector3(e, 0, 0)) - field(p - new Vector3(e, 0, 0)), field(p + new Vector3(0, e, 0)) - field(p - new Vector3(0, e, 0)), field(p + new Vector3(0, 0, e)) - field(p - new Vector3(0, 0, e))) / (2f * e);
                if (k == 2) return g.LengthSquared() > 1e-10f ? g.Normalized() : Vector3.Up;
                var step = g * (field(p) / Mathf.Max(g.LengthSquared(), 0.2f)) * 0.8f;
                p -= step.LimitLength(most);
            }
        }

        /// <summary>The slope of the field at a point, felt at the corners of a tetrahedron (four steps instead of six).</summary>
        static Vector3 Slope(Func<Vector3, float> field, Vector3 p, float e)
        {
            e *= 0.57735f;
            float a = field(new Vector3(p.X + e, p.Y - e, p.Z - e)), b = field(new Vector3(p.X - e, p.Y - e, p.Z + e)), c = field(new Vector3(p.X - e, p.Y + e, p.Z - e)), d = field(new Vector3(p.X + e, p.Y + e, p.Z + e));
            return new Vector3(a - b - c + d, -a - b + c + d, -a + b - c + d) / (4f * e);
        }

        static void Nudge(Func<Vector3, float> field, ref Vector3 p, float e, float most)
        {
            var g = Slope(field, p, e);
            p -= (g * (field(p) / Mathf.Max(g.LengthSquared(), 0.2f)) * 0.9f).LimitLength(most);
        }

        /// <summary>Draw for many points: a little quicker, a little rougher. most 0: only the way out.</summary>
        public static Vector3 Settle(Func<Vector3, float> field, ref Vector3 p, float e, float most)
        {
            if (most > 0f) { Nudge(field, ref p, e, most); Nudge(field, ref p, e, most * 0.5f); }
            var g = Slope(field, p, e);
            return g.LengthSquared() > 1e-10f ? g.Normalized() : Vector3.Up;
        }

        // ---- what a field is made of

        /// <summary>The nearer of two, run together over k metres.</summary>
        public static float Join(float a, float b, float k)
        {
            float h = Mathf.Clamp(0.5f + 0.5f * (b - a) / k, 0f, 1f);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        public static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            var q = (p - c) / r;
            float k0 = q.Length(), k1 = (q / r).Length();
            return k0 * (k0 - 1f) / Mathf.Max(k1, 1e-6f);
        }

        /// <summary>A limb from a to b, ra thick at a and rb at b; flat below 1: that much thinner across (x).</summary>
        public static float Limb(Vector3 p, Vector3 a, Vector3 b, float ra, float rb, float flat = 1f)
        {
            if (flat < 1f) { float w = 1f / flat; p.X *= w; a.X *= w; b.X *= w; }
            var d = b - a; var q = p - a;
            float t = Mathf.Clamp(q.Dot(d) / d.LengthSquared(), 0f, 1f);
            return ((q - d * t).Length() - Mathf.Lerp(ra, rb, t)) * Mathf.Min(flat, 1f);
        }
    }
}
