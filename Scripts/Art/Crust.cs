// The surface a MeshBuilder has built, as what grows on it or lies on it asks for it (the sea's moss and coral, SeaLife/SeaMoss.cs;
// Emberhold's snow, Dwarves/HoldSnow.cs): its faces, where they end and what goes on under the edge, what is lit nearby.
// Pure arithmetic: any thread.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public sealed class Crust
    {
        /// <summary>Its triangles' corners, three to a face; the way each face looks; its area.</summary>
        public readonly List<Vector3> P = new();
        public readonly List<Vector3> N = new();
        public readonly List<float> Area = new();
        public int Faces => N.Count;

        const float LitCell = 2f;
        readonly Dictionary<Vector3I, List<(Vector3 Lo, Vector3 Hi)>> lit = new();
        readonly Dictionary<(long, long), int> edges;
        readonly int[] next;

        /// <summary>glows: the materials that shine (they are none of its faces: nothing lies on them).</summary>
        public Crust(MeshBuilder src, params Material[] glows)
        {
            foreach (var (mat, a, b, c, o) in src.Triangles())
            {
                float l = o.Length();
                if (Array.IndexOf(glows, mat) >= 0)
                {
                    Vector3 lo = a.Min(b).Min(c), hi = a.Max(b).Max(c), slack = Vector3.One * 0.6f;
                    Vector3I i0 = Cell(lo - slack, LitCell), i1 = Cell(hi + slack, LitCell);
                    for (int x = i0.X; x <= i1.X; x++)
                        for (int y = i0.Y; y <= i1.Y; y++)
                            for (int z = i0.Z; z <= i1.Z; z++)
                            {
                                var at = new Vector3I(x, y, z);
                                if (!lit.TryGetValue(at, out var into)) lit[at] = into = new();
                                into.Add((lo, hi));
                            }
                    continue;
                }
                if (l < 2e-4f) continue;
                P.Add(a); P.Add(b); P.Add(c); N.Add(o / l); Area.Add(l * 0.5f);
            }
            // (which of them meet at an edge, their corners told apart to two centimetres)
            edges = new Dictionary<(long, long), int>(P.Count);
            next = new int[P.Count];
            for (int e = 0; e < P.Count; e++)
            {
                var key = Edge(e);
                next[e] = edges.TryGetValue(key, out int first) ? first : -1;
                edges[key] = e;
            }
        }

        (long, long) Edge(int e) { int f = e / 3 * 3; long a = Key(P[e]), b = Key(P[f + (e + 1) % 3]); return a < b ? (a, b) : (b, a); }

        public Vector3 Mid(int f) => (P[f * 3] + P[f * 3 + 1] + P[f * 3 + 2]) / 3f;

        /// <summary>The faces that share a face's edge j (from its corner j to the next).</summary>
        public IEnumerable<int> Beyond(int f, int j)
        {
            for (int e = edges[Edge(f * 3 + j)]; e >= 0; e = next[e]) if (e / 3 != f) yield return e / 3;
        }

        /// <summary>Is a face's edge j its rim: does the surface not go on there? wall: something steep goes down from it, hang:
        /// about how far.</summary>
        public bool Rim(int f, int j, out bool wall, out float hang)
        {
            wall = false; hang = 0f;
            float y = (P[f * 3 + j].Y + P[f * 3 + (j + 1) % 3].Y) * 0.5f;
            for (int e = edges[Edge(f * 3 + j)]; e >= 0; e = next[e])
            {
                int g = e / 3;
                if (g == f) continue;
                if (Mathf.Abs(N[g].Dot(N[f])) > 0.8f) return false;
                if (Mathf.Abs(N[g].Y) < 0.6f && Mid(g).Y < y - 0.05f) { wall = true; hang = Mathf.Max(hang, 3f * (y - Mid(g).Y)); }
            }
            return true;
        }

        /// <summary>Does something shine within r of a point (0.6 m at most)?</summary>
        public bool ByLit(Vector3 p, float r)
        {
            if (!lit.TryGetValue(Cell(p, LitCell), out var near)) return false;
            foreach (var (lo, hi) in near)
                if (p.X > lo.X - r && p.X < hi.X + r && p.Y > lo.Y - r && p.Y < hi.Y + r && p.Z > lo.Z - r && p.Z < hi.Z + r) return true;
            return false;
        }

        public static Vector3I Cell(Vector3 p, float c) => new(Mathf.FloorToInt(p.X / c), Mathf.FloorToInt(p.Y / c), Mathf.FloorToInt(p.Z / c));
        /// <summary>A point as a number, told apart from others to two centimetres.</summary>
        public static long Key(Vector3 p) => ((long)(Mathf.RoundToInt(p.X * 50f) & 0x1FFFFF) << 42) | ((long)(Mathf.RoundToInt(p.Y * 50f) & 0x1FFFFF) << 21) | (long)(Mathf.RoundToInt(p.Z * 50f) & 0x1FFFFF);

        static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>A smooth value noise, 0..1, on a lattice of cell metres.</summary>
        public static float Noise(float x, float y, int seed, float cell)
        {
            float fx = x / cell, fy = y / cell;
            int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
            float tx = Smooth(fx - ix), ty = Smooth(fy - iy);
            float At(int i, int j) => Faceted.H(unchecked(i * 7919 + j * 104729) & 0x7FFFFFFF, seed);
            return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), tx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), tx), ty);
        }
    }
}
