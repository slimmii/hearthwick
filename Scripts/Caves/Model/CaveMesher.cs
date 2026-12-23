// A cave's surface (Cave.cs is the field it is made from): the rock round its air, and the piece of ground that stands
// in for the terrain's own where the terrain has a hole for its mouth (CaveLayout.Hidden).
//
// The rock's field (Cave.Solid: under the ground and not in the air) is sampled on a grid of Cell metres round the cave
// and turned into a surface with naive surface nets: a vertex in every grid cell the surface passes through (the mean of
// where it crosses the cell's edges), a quad across every grid edge it crosses. Only near the cave (its air, and the
// ground over the hidden cells) is anything made.
//
// Each triangle is the cave's (its rock, below the ground) or the ground's (all its corners on the ground's surface): a
// ground triangle is set down exactly on the heights and cut to the hidden cells, so it meets the terrain's mesh at the
// cells' edges without a gap; the rest of the ground the grid saw is dropped. Engine-free (the game colours it).
using System;
using System.Collections.Generic;
using System.Numerics;
using Hearthwick.World;

namespace Hearthwick.Caves
{
    public sealed class CaveMesh
    {
        /// <summary>The rock: triangles (three corners each), counter-clockwise seen from the air; with each corner's
        /// openness (0 a tight crevice .. 1 open air) and its smooth normal (into the air).</summary>
        public readonly List<Vector3> Rock = new(), RockNormal = new();
        public readonly List<float> RockOpen = new();
        /// <summary>Which point each corner is (0 .. Points - 1): what is worked out for one goes for all its triangles.</summary>
        public readonly List<int> RockPoint = new();
        public int Points;
        /// <summary>The ground at the mouth: triangles counter-clockwise seen from above, on the heights.</summary>
        public readonly List<Vector3> Ground = new();
        public long Ms;
        public int Samples;
    }

    public static class CaveMesher
    {
        public const float Cell = 0.6f;
        const float Far = 50f;

        public static CaveMesh Build(Cave cave, CaveLayout layout)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var hf = layout.Hf;
            var mesh = new CaveMesh();
            // the box: the cave's air, and the ground over the hidden cells near it
            float x0 = cave.MinX - 2f, x1 = cave.MaxX + 2f, y0 = cave.MinY - 2f, y1 = cave.MaxY + 2f, z0 = cave.MinZ - 2f, z1 = cave.MaxZ + 2f;
            var cells = new List<int>();
            int cw = hf.NX - 1;
            foreach (int k in layout.Hidden)
            {
                int ix = k % cw, iz = k / cw;
                float cx = Heightfield.WorldX(ix), cz = Heightfield.WorldZ(iz);
                if (cx < cave.MinX - 12f || cx > cave.MaxX + 12f || cz < cave.MinZ - 12f || cz > cave.MaxZ + 12f) continue;
                cells.Add(k);
                x0 = MathF.Min(x0, cx - 1f); x1 = MathF.Max(x1, cx + WorldLayout.Cell + 1f);
                z0 = MathF.Min(z0, cz - 1f); z1 = MathF.Max(z1, cz + WorldLayout.Cell + 1f);
                for (int c = 0; c < 4; c++)
                {
                    float h = hf.Sample(ix + (c & 1), iz + (c >> 1));
                    y0 = MathF.Min(y0, h - 4f); y1 = MathF.Max(y1, h + 4f);
                }
            }
            var hidden = new HashSet<int>(cells);
            int nx = (int)MathF.Ceiling((x1 - x0) / Cell) + 1, ny = (int)MathF.Ceiling((y1 - y0) / Cell) + 1, nz = (int)MathF.Ceiling((z1 - z0) / Cell) + 1;
            mesh.Samples = nx * ny * nz;
            var s = new float[nx * ny * nz];
            var air = new float[nx * ny * nz];
            var near = new bool[nx * ny * nz];
            int I(int i, int j, int k) => (k * ny + j) * nx + i;
            bool HiddenAt(float x, float z)
            {
                int ix = (int)MathF.Floor((x + WorldLayout.HalfSize) / WorldLayout.Cell), iz = (int)MathF.Floor((z - WorldLayout.MinZ) / WorldLayout.Cell);
                return hidden.Contains(iz * cw + ix);
            }

            // the field
            System.Threading.Tasks.Parallel.For(0, nz, k =>
            {
                float z = z0 + k * Cell;
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + i * Cell, h = hf.Height(x, z), g = Slope(hf, x, z);
                    bool hid = HiddenAt(x, z) || HiddenAt(x - Cell, z) || HiddenAt(x + Cell, z) || HiddenAt(x, z - Cell) || HiddenAt(x, z + Cell);
                    bool any = cave.Candidates(x, z) != null;
                    for (int j = 0; j < ny; j++)
                    {
                        float y = y0 + j * Cell;
                        float a = any ? cave.Air(x, y, z) : Far;
                        int n = I(i, j, k);
                        air[n] = a;
                        // (the ground's term over the slope: about the distance to it, also on a cliff; the surface is
                        // the same either way)
                        s[n] = MathF.Max((y - h) / g, -a);
                        near[n] = a < 1.8f || (hid && MathF.Abs(y - h) < 3f * g);
                    }
                }
            });

            // a vertex in every cell the surface passes through, near the cave
            var vert = new int[(nx - 1) * (ny - 1) * (nz - 1)];
            Array.Fill(vert, -1);
            int C(int i, int j, int k) => (k * (ny - 1) + j) * (nx - 1) + i;
            var pos = new List<Vector3>();
            for (int k = 0; k < nz - 1; k++)
                for (int j = 0; j < ny - 1; j++)
                    for (int i = 0; i < nx - 1; i++)
                    {
                        int neg = 0; bool isNear = false;
                        for (int c = 0; c < 8; c++)
                        {
                            int n = I(i + (c & 1), j + ((c >> 1) & 1), k + (c >> 2));
                            if (s[n] < 0f) neg++;
                            isNear |= near[n];
                        }
                        if (neg == 0 || neg == 8 || !isNear) continue;
                        var sum = Vector3.Zero; int cnt = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            // the cube's 12 edges: 4 along each axis
                            int axis = e / 4, a = e % 4;
                            int ai = axis == 0 ? 0 : (a & 1), aj = axis == 1 ? 0 : (axis == 0 ? (a & 1) : (a >> 1)), ak = axis == 2 ? 0 : (a >> 1);
                            int bi = ai + (axis == 0 ? 1 : 0), bj = aj + (axis == 1 ? 1 : 0), bk = ak + (axis == 2 ? 1 : 0);
                            float sa = s[I(i + ai, j + aj, k + ak)], sb = s[I(i + bi, j + bj, k + bk)];
                            if ((sa < 0f) == (sb < 0f)) continue;
                            float t = sa / (sa - sb);
                            sum += new Vector3(i + ai + (bi - ai) * t, j + aj + (bj - aj) * t, k + ak + (bk - ak) * t);
                            cnt++;
                        }
                        var g = sum / cnt;
                        vert[C(i, j, k)] = pos.Count;
                        pos.Add(new Vector3(x0 + g.X * Cell, y0 + g.Y * Cell, z0 + g.Z * Cell));
                    }

            // trilinear looks into the grid
            float Look(float[] f, Vector3 p)
            {
                float fx = Math.Clamp((p.X - x0) / Cell, 0f, nx - 1.001f), fy = Math.Clamp((p.Y - y0) / Cell, 0f, ny - 1.001f), fz = Math.Clamp((p.Z - z0) / Cell, 0f, nz - 1.001f);
                int i = (int)fx, j = (int)fy, k = (int)fz;
                float tx = fx - i, ty = fy - j, tz = fz - k;
                float L(int di, int dj, int dk) => f[I(i + di, j + dj, k + dk)];
                float a = L(0, 0, 0) + (L(1, 0, 0) - L(0, 0, 0)) * tx, b = L(0, 1, 0) + (L(1, 1, 0) - L(0, 1, 0)) * tx;
                float c = L(0, 0, 1) + (L(1, 0, 1) - L(0, 0, 1)) * tx, d = L(0, 1, 1) + (L(1, 1, 1) - L(0, 1, 1)) * tx;
                float ab = a + (b - a) * ty, cd = c + (d - c) * ty;
                return ab + (cd - ab) * tz;
            }
            Vector3 Grad(Vector3 p)
            {
                float e = Cell;
                var gr = new Vector3(Look(s, p + new Vector3(e, 0, 0)) - Look(s, p - new Vector3(e, 0, 0)), Look(s, p + new Vector3(0, e, 0)) - Look(s, p - new Vector3(0, e, 0)),
                    Look(s, p + new Vector3(0, 0, e)) - Look(s, p - new Vector3(0, 0, e)));
                return gr.LengthSquared() > 1e-10f ? Vector3.Normalize(gr) : Vector3.UnitY;
            }

            // which corners lie on the ground (the ground's term of the field rules there): set down on the heights, along
            // the ground's normal (straight down would drag a corner on a cliff's face metres away)
            var onGround = new bool[pos.Count];
            for (int v = 0; v < pos.Count; v++)
            {
                var p = pos[v];
                if ((p.Y - hf.Height(p.X, p.Z)) / Slope(hf, p.X, p.Z) >= -Look(air, p) - 0.02f) { onGround[v] = true; pos[v] = OntoGround(hf, p); }
            }

            // a quad across every grid edge the surface crosses
            var rockTris = new List<(int A, int B, int C)>();
            var groundTris = new List<(int A, int B, int C)>();
            void Emit(int a, int b, int c, int d, Vector3 normal)
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                // split along the shorter diagonal
                bool alt = (pos[a] - pos[c]).LengthSquared() > (pos[b] - pos[d]).LengthSquared();
                var t1 = alt ? (a, b, d) : (a, b, c);
                var t2 = alt ? (b, c, d) : (a, c, d);
                foreach (var t in new[] { t1, t2 })
                {
                    var tri = Vector3.Dot(Vector3.Cross(pos[t.Item2] - pos[t.Item1], pos[t.Item3] - pos[t.Item1]), normal) >= 0f ? t : (t.Item1, t.Item3, t.Item2);
                    if (onGround[tri.Item1] && onGround[tri.Item2] && onGround[tri.Item3]) groundTris.Add(tri);
                    else rockTris.Add(tri);
                }
            }
            for (int k = 1; k < nz - 1; k++)
                for (int j = 1; j < ny - 1; j++)
                    for (int i = 1; i < nx - 1; i++)
                    {
                        float s0 = s[I(i, j, k)];
                        // along x, y and z from this point
                        {
                            float s1 = s[I(i + 1, j, k)];
                            if ((s0 < 0f) != (s1 < 0f))
                                Emit(vert[C(i, j - 1, k - 1)], vert[C(i, j, k - 1)], vert[C(i, j, k)], vert[C(i, j - 1, k)], new Vector3(s0 < 0f ? 1f : -1f, 0, 0));
                        }
                        {
                            float s1 = s[I(i, j + 1, k)];
                            if ((s0 < 0f) != (s1 < 0f))
                                Emit(vert[C(i - 1, j, k - 1)], vert[C(i, j, k - 1)], vert[C(i, j, k)], vert[C(i - 1, j, k)], new Vector3(0, s0 < 0f ? 1f : -1f, 0));
                        }
                        {
                            float s1 = s[I(i, j, k + 1)];
                            if ((s0 < 0f) != (s1 < 0f))
                                Emit(vert[C(i - 1, j - 1, k)], vert[C(i, j - 1, k)], vert[C(i, j, k)], vert[C(i - 1, j, k)], new Vector3(0, 0, s0 < 0f ? 1f : -1f));
                        }
                    }

            // the rock (below the ground: where the air's term of the field rules)
            mesh.Points = pos.Count;
            var normals = new Vector3[pos.Count];
            var open = new float[pos.Count];
            var done = new bool[pos.Count];
            foreach (var (a, b, c) in rockTris)
            {
                foreach (int v in new[] { a, b, c })
                {
                    if (done[v]) continue;
                    done[v] = true;
                    var p = pos[v];
                    var n = Grad(p);
                    normals[v] = n;
                    // how open the air is along the normal (a crevice is dark)
                    float occ = 0f;
                    for (int q = 1; q <= 3; q++)
                    {
                        float dist = 0.55f * q * q;
                        occ += MathF.Max(0f, dist - Look(s, p + n * dist)) / dist / q;
                    }
                    open[v] = Math.Clamp(1f - occ * 0.7f, 0f, 1f);
                }
                mesh.Rock.Add(pos[a]); mesh.Rock.Add(pos[b]); mesh.Rock.Add(pos[c]);
                mesh.RockNormal.Add(normals[a]); mesh.RockNormal.Add(normals[b]); mesh.RockNormal.Add(normals[c]);
                mesh.RockPoint.Add(a); mesh.RockPoint.Add(b); mesh.RockPoint.Add(c);
                mesh.RockOpen.Add(open[a]); mesh.RockOpen.Add(open[b]); mesh.RockOpen.Add(open[c]);
            }

            // the ground: cut to the hidden cells, set down on the heights
            var poly = new List<Vector3>(8);
            var tmp = new List<Vector3>(8);
            foreach (var (a, b, c) in groundTris)
            {
                Vector3 pa = pos[a], pb = pos[b], pc = pos[c];
                float mnx = MathF.Min(pa.X, MathF.Min(pb.X, pc.X)), mxx = MathF.Max(pa.X, MathF.Max(pb.X, pc.X));
                float mnz = MathF.Min(pa.Z, MathF.Min(pb.Z, pc.Z)), mxz = MathF.Max(pa.Z, MathF.Max(pb.Z, pc.Z));
                int ix0 = (int)MathF.Floor((mnx + WorldLayout.HalfSize) / WorldLayout.Cell), ix1 = (int)MathF.Floor((mxx + WorldLayout.HalfSize) / WorldLayout.Cell);
                int iz0 = (int)MathF.Floor((mnz - WorldLayout.MinZ) / WorldLayout.Cell), iz1 = (int)MathF.Floor((mxz - WorldLayout.MinZ) / WorldLayout.Cell);
                for (int iz = iz0; iz <= iz1; iz++)
                    for (int ix = ix0; ix <= ix1; ix++)
                    {
                        if (!hidden.Contains(iz * cw + ix)) continue;
                        float cx0 = Heightfield.WorldX(ix), cz0 = Heightfield.WorldZ(iz), cx1 = cx0 + WorldLayout.Cell, cz1 = cz0 + WorldLayout.Cell;
                        poly.Clear(); poly.Add(pa); poly.Add(pb); poly.Add(pc);
                        Clip(poly, tmp, 0, cx0, 1f); Clip(poly, tmp, 0, cx1, -1f); Clip(poly, tmp, 2, cz0, 1f); Clip(poly, tmp, 2, cz1, -1f);
                        // (the cuts stay on the triangle's edges, where a rock triangle may go on from them: the corners
                        // are on the heights already, and the cuts are within a hair of them)
                        if (poly.Count < 3) continue;
                        for (int q = 1; q + 1 < poly.Count; q++)
                        {
                            Vector3 u = poly[0], v = poly[q], w = poly[q + 1];
                            if (Vector3.Cross(v - u, w - u).LengthSquared() < 1e-12f) continue;
                            mesh.Ground.Add(u); mesh.Ground.Add(v); mesh.Ground.Add(w);
                        }
                    }
            }
            mesh.Ms = sw.ElapsedMilliseconds;
            return mesh;
        }

        /// <summary>How much steeper the ground's term rises than the distance to the ground (1 on level ground).</summary>
        static float Slope(Heightfield hf, float x, float z)
        {
            var (gx, gz) = Cliffs.Grad(hf, x, z, 0.6f);
            return MathF.Sqrt(1f + gx * gx + gz * gz);
        }

        /// <summary>The point of the ground nearest p (a few Newton steps along the heights' gradient).</summary>
        static Vector3 OntoGround(Heightfield hf, Vector3 p)
        {
            for (int i = 0; i < 4; i++)
            {
                float f = p.Y - hf.Height(p.X, p.Z);
                if (MathF.Abs(f) < 1e-4f) break;
                var (gx, gz) = hf.Gradient(p.X, p.Z);
                var g = new Vector3(-gx, 1f, -gz);
                p -= g * (f / g.LengthSquared());
            }
            return new Vector3(p.X, hf.Height(p.X, p.Z), p.Z);
        }

        /// <summary>Cuts a polygon (in place) to the side of a level line where (p[axis] - at) * side >= 0.</summary>
        static void Clip(List<Vector3> poly, List<Vector3> tmp, int axis, float at, float side)
        {
            if (poly.Count == 0) return;
            tmp.Clear();
            float D(Vector3 p) => ((axis == 0 ? p.X : p.Z) - at) * side;
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Count];
                float da = D(a), db = D(b);
                if (da >= 0f) tmp.Add(a);
                if ((da >= 0f) != (db >= 0f)) tmp.Add(a + (b - a) * (da / (da - db)));
            }
            poly.Clear(); poly.AddRange(tmp);
        }
    }
}
