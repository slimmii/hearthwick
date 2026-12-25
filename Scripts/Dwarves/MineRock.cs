// The rock of the mine under Emberhold (Model/MinePlan.cs says what is where), drawn and bumped into in chunks of Chunk blocks a side.
// A face that is open to the air is a slab broken out of the bed: its corners moved a little toward the rock round it, so nothing is
// square; a dark joint; a ridge across it. A gem's crystals stand out of its block's faces, and little ones of its kind out of the
// blocks beside it, so a vein shows before one is on it. What one bumps into is the plain grid: the look stands out of it by a hand.
//
// Shape reads a copy of the plan, on any thread; Faces is made at once, on the main one (Dwarves/MineFeature.cs).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Dwarves.Model;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public static class MineRock
    {
        public const int Chunk = 8, CX = MP.NX / Chunk, CY = MP.NY / Chunk, CZ = MP.NZ / Chunk, Chunks = CX * CY * CZ;
        const float B = MP.B;

        static readonly (Color C, Color L)[] Stones =
        {
            (Palette.Hex("#81726b"), Palette.Hex("#a08c80")), (Palette.Hex("#5f6474"), Palette.Hex("#828a9c")), (Palette.Hex("#4a4354"), Palette.Hex("#6c6078")), (Palette.Hex("#352f3b"), Palette.Hex("#53474f")),
        };
        /// <summary>A stone's colour (the chips that fly off it).</summary>
        internal static Color Tone(MineStone s) => Stones[(int)s].L;
        static readonly Color Molten = Palette.Hex("#ff7a2a");

        public static int ChunkOf(int i, int j, int k) => (j / Chunk * CZ + k / Chunk) * CX + i / Chunk;
        /// <summary>The chunks a block's going shows in: its own and those it borders on (the corners it shares move too).</summary>
        public static IEnumerable<int> Touched(int at)
        {
            var (i, j, k) = MP.Cell(at);
            var seen = new HashSet<int>();
            for (int a = -1; a <= 1; a++) for (int c = -1; c <= 1; c++) for (int d = -1; d <= 1; d++)
                if (MP.Inside(i + a, j + c, k + d)) seen.Add(ChunkOf(i + a, j + c, k + d));
            return seen;
        }

        static readonly (Vector3I N, Vector3I U, Vector3I V)[] Sides =
        {
            (new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)), (new(-1, 0, 0), new(0, 0, 1), new(0, 1, 0)), (new(0, 1, 0), new(0, 0, 1), new(1, 0, 0)),
            (new(0, -1, 0), new(1, 0, 0), new(0, 0, 1)), (new(0, 0, 1), new(1, 0, 0), new(0, 1, 0)), (new(0, 0, -1), new(0, 1, 0), new(1, 0, 0)),
        };

        static float H(int a, int b) => Faceted.H(a, b);

        /// <summary>A corner of the lattice (the city's frame): what stands out is worn, what goes in is filled.</summary>
        static Vector3 Corner(MP m, int i, int j, int k)
        {
            var o = Vector3.Zero;
            for (int a = 0; a < 2; a++)
                for (int c = 0; c < 2; c++)
                    for (int d = 0; d < 2; d++)
                        o += new Vector3(0.5f - a, 0.5f - c, 0.5f - d) * (m.Solid(i - a, j - c, k - d) ? 1f : -1f);
            var t = new Vector3(H(i * 7 + k * 131, j) - 0.5f, (H(j * 5 + i * 173, k) - 0.5f) * 0.6f, H(k * 3 + j * 211, i) - 0.5f) * 0.14f;
            return new Vector3(MP.X0, MP.Y0, MP.Z0) + new Vector3(i, j, k) * B + t + o * 0.055f;
        }

        static (int I0, int J0, int K0) From(int chunk) => (chunk % CX * Chunk, chunk / (CX * CZ) * Chunk, chunk / CX % CZ * Chunk);

        /// <summary>What one bumps into of a chunk: the faces of its blocks that are open to the air (the city's frame).</summary>
        public static Vector3[] Faces(MP m, int chunk)
        {
            var l = new List<Vector3>();
            var (i0, j0, k0) = From(chunk);
            for (int j = j0; j < j0 + Chunk; j++)
                for (int k = k0; k < k0 + Chunk; k++)
                    for (int i = i0; i < i0 + Chunk; i++)
                    {
                        if (m.Air(i, j, k)) continue;
                        foreach (var (n, u, v) in Sides)
                        {
                            if (!m.Air(i + n.X, j + n.Y, k + n.Z)) continue;
                            Vector3 o = new Vector3(MP.X0, MP.Y0, MP.Z0) + new Vector3(i + Math.Max(n.X, 0), j + Math.Max(n.Y, 0), k + Math.Max(n.Z, 0)) * B, a = (Vector3)u * B, c = (Vector3)v * B;
                            l.Add(o); l.Add(o + a); l.Add(o + a + c); l.Add(o); l.Add(o + a + c); l.Add(o + c);
                        }
                    }
            return l.ToArray();
        }

        /// <summary>A chunk's look (the city's frame), on any thread; null: nothing of it is open.</summary>
        public static MeshBuilder Shape(MP m, int chunk)
        {
            var b = HoldMeshes.City();
            b.Shade = 0f; b.Bevel = 0f; b.Coarse = 1;
            bool rich = Fittings.Rich;
            var (i0, j0, k0) = From(chunk);
            var A = new int[4];
            var P = new Vector3[4]; var Q = new Vector3[4]; var T = new Color[6];
            for (int j = j0; j < j0 + Chunk; j++)
                for (int k = k0; k < k0 + Chunk; k++)
                    for (int i = i0; i < i0 + Chunk; i++)
                    {
                        if (m.Air(i, j, k)) continue;
                        int at = MP.At(i, j, k), gem = m.GemAt(at), kind = (int)m.StoneAt(at);
                        for (int f = 0; f < 6; f++)
                        {
                            var (n, u, v) = Sides[f];
                            if (!m.Air(i + n.X, j + n.Y, k + n.Z)) continue;
                            // (the mouth is the station's)
                            int oi = i + Math.Max(n.X, 0), oj = j + Math.Max(n.Y, 0), ok = k + Math.Max(n.Z, 0), sd = i * 131 + j * 1717 + k * 7919 + f * 1009;
                            for (int e = 0; e < 4; e++)
                            {
                                int p = e is 1 or 2 ? 1 : 0, q = e >= 2 ? 1 : 0;
                                P[e] = Corner(m, oi + u.X * p + v.X * q, oj + u.Y * p + v.Y * q, ok + u.Z * p + v.Z * q);
                                // (how shut in the corner is: what stands beside it on the air's side)
                                var a = n + u * (p * 2 - 1); var d = n + v * (q * 2 - 1); var g = a + v * (q * 2 - 1);
                                A[e] = (m.Solid(i + a.X, j + a.Y, k + a.Z) ? 1 : 0) + (m.Solid(i + d.X, j + d.Y, k + d.Z) ? 1 : 0) + (m.Solid(i + g.X, j + g.Y, k + g.Z) ? 1 : 0);
                            }
                            Vector3 N = n, U = u, V = v;
                            bool floor = n.Y > 0;
                            float l0 = H(sd, 1);
                            var c = Stones[kind].C.Lerp(Stones[kind].L, 0.75f * l0 * Mathf.Sqrt(l0));
                            c = Lit(c, (H(sd, 2) - 0.5f) * 0.14f + (floor ? 0.1f : n.Y < 0 ? -0.08f : 0f));
                            var mid = (P[0] + P[1] + P[2] + P[3]) / 4f;
                            // (one stands on the floor: it is all but flat)
                            float up = floor ? 0.02f + 0.03f * H(sd, 3) : 0.045f + 0.085f * H(sd, 3), ins = 0.1f + 0.07f * H(sd, 4), rise = floor ? 0.25f : 1f;
                            var tilt = (U * (H(sd, 5) - 0.5f) + V * (H(sd, 6) - 0.5f)) * (floor ? 0.03f : 0.1f);
                            for (int e = 0; e < 4; e++) Q[e] = P[e].Lerp(mid, ins) + N * (up + tilt.Dot(P[e] - mid));
                            // (a wall goes straight down into the floor: a joint there would look down, into the dark)
                            if (n.Y == 0 && m.Solid(i + n.X, j - 1, k + n.Z)) for (int e = 0; e < 4; e++) if (P[e].Y < mid.Y) Q[e].Y = P[e].Y - 0.01f;
                            for (int e = 0; e < 4; e++)
                            {
                                int h = (e + 1) % 4;
                                Face(b, N, P[e], P[h], Q[h], Q[e], c.Darkened(0.16f + 0.07f * (A[e] + A[h]) + (kind < 3 ? 0.1f : 0f)));
                            }
                            // (a ridge runs over it from side to side, the stone on either hand of it broken off at a slant of its own)
                            int s = (int)(H(sd, 7) * 4f) % 4;
                            Vector3 q0 = Q[s], q1 = Q[(s + 1) % 4], q2 = Q[(s + 2) % 4], q3 = Q[(s + 3) % 4];
                            for (int w = 0; w < 6; w++) T[w] = Lit(c, (H(sd, 14 + w) - 0.5f) * 0.2f).Darkened(0.05f * (A[(s + w) % 4] + A[(s + w + 1) % 4]));
                            if (rich)
                            {
                                Vector3 r0 = q0.Lerp(q1, 0.25f + 0.5f * H(sd, 10)), r1 = q2.Lerp(q3, 0.25f + 0.5f * H(sd, 11));
                                Vector3 m0 = r0.Lerp(r1, 0.28f) + N * (0.05f + 0.07f * H(sd, 12)) * rise, m1 = r0.Lerp(r1, 0.72f) + N * (0.05f + 0.07f * H(sd, 13)) * rise;
                                Tri(b, N, q0, r0, m0, T[0]); Tri(b, N, r0, q1, m0, T[4]); Face(b, N, q1, q2, m1, m0, T[1]); Tri(b, N, q2, r1, m1, T[2]); Tri(b, N, r1, q3, m1, T[5]); Face(b, N, q3, q0, m0, m1, T[3]);
                            }
                            else { Tri(b, N, q0, q1, q2, T[0]); Tri(b, N, q0, q2, q3, T[1]); }
                            // (emberstone: a crack with the fire of the deep in it)
                            if (kind == 3 && H(sd, 8) < 0.3f && gem < 0)
                            {
                                var (a, d) = H(sd, 9) < 0.5f ? (P[0], P[2]) : (P[1], P[3]);
                                float[] ts = { 0.2f, 0.36f, 0.52f, 0.66f, 0.8f };
                                Vector3 O(int q) => a.Lerp(d, ts[q]) + (U - V) * 0.2f * (H(sd, 20 + q) - 0.5f) + N * (up + (floor ? 0.03f : 0.075f));
                                b.Use(Mat.Emissive);
                                for (int q = 0; q < 4; q++) b.Beam(O(q), O(q + 1), 0.05f - 0.006f * Mathf.Abs(q - 1.5f), 0.03f, Molten);
                                b.Use(Mat.Toon);
                            }
                            if (gem >= 0)
                            {
                                string g = MP.Gems[gem].Item;
                                HoldMeshes.Cluster(b, g, mid + N * (up + 0.03f), N, floor ? 1.2f : 1.7f, sd);
                                for (int q = 0; q < (rich ? 3 : 1); q++) HoldMeshes.Cluster(b, g, mid + N * up + (U * (H(sd, 31 + 2 * q) - 0.5f) + V * (H(sd, 32 + 2 * q) - 0.5f)) * 1.05f, N, 0.7f, sd + q);
                                continue;
                            }
                            int hints = 0;
                            foreach (var (o, _, _) in Sides)
                            {
                                int ni = i + o.X, nj = j + o.Y, nk = k + o.Z;
                                if (hints == 2 || !m.Solid(ni, nj, nk) || !MP.Inside(ni, nj, nk) || m.GemAt(MP.At(ni, nj, nk)) is not (>= 0 and int near)) continue;
                                for (int t = 0; t < (rich ? 3 : 2); t++)
                                    HoldMeshes.Chip(b, MP.Gems[near].Item, mid + N * (up + 0.02f) + U * (H(sd, 40 + t + hints * 5) - 0.5f) + V * (H(sd, 60 + t + hints * 5) - 0.5f), N + U * (H(sd, t) - 0.5f), 0.045f + 0.025f * H(sd, 70 + t), sd + t);
                                hints++;
                            }
                        }
                    }
            return b.IsEmpty ? null : b;
        }

        static Color Lit(Color c, float by) => by >= 0f ? c.Lightened(by) : c.Darkened(-by);

        static void Face(MeshBuilder b, Vector3 way, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c)
        {
            var n = (p2 - p0).Cross(p3 - p1).Normalized();
            b.Quad(p0, p1, p2, p3, c, n.Dot(way) < 0f ? -n : n);
        }
        static void Tri(MeshBuilder b, Vector3 way, Vector3 p0, Vector3 p1, Vector3 p2, Color c)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-10f) return;
            n = n.Normalized();
            b.Triangle(p0, p1, p2, c, n.Dot(way) < 0f ? -n : n);
        }

        // ---------------------------------------------------------------- what a blow shows

        /// <summary>The corners of a block's face marked, across x and y, looking along -Z (which block the pick will hit).</summary>
        internal static Mesh Marker()
        {
            var b = new MeshBuilder { Shade = 0f, Bevel = 0f, Finish = Finish.Plain };
            const float h = B * 0.46f, l = 0.3f, t = 0.05f;
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                {
                    b.Box(new Vector3(x * (h - l / 2f), y * h, 0f), new Vector3(l, t, 0.01f), Colors.White);
                    b.Box(new Vector3(x * h, y * (h - l / 2f), 0f), new Vector3(t, l, 0.01f), Colors.White);
                }
            return b.ToMesh(new ArrayMesh());
        }

        /// <summary>The cracks in a face that is all but through (how much of it: 0 .. 1).</summary>
        internal static Mesh Cracks(float much)
        {
            var b = new MeshBuilder { Shade = 0f, Bevel = 0f, Finish = Finish.Plain };
            int arms = 3 + (int)(4f * much);
            for (int a = 0; a < arms; a++)
            {
                float way = Mathf.Tau * (a + 0.6f * H(a, 7)) / arms, reach = (0.35f + 0.65f * much) * B * 0.5f * (0.7f + 0.3f * H(a, 8));
                var p = Vector3.Zero;
                int n = 4;
                for (int q = 0; q < n; q++)
                {
                    float w = way + (H(a * 7 + q, 9) - 0.5f) * 1.1f;
                    var e = p + new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f) * (reach / n);
                    b.Beam(p, e, 0.055f * (1f - 0.75f * q / n), 0.01f, Colors.White);
                    if (q == 1) { float o = w + (H(a, 11) < 0.5f ? 0.8f : -0.8f); b.Beam(e, e + new Vector3(Mathf.Cos(o), Mathf.Sin(o), 0f) * reach * 0.35f, 0.025f, 0.01f, Colors.White); }
                    p = e;
                }
            }
            return b.ToMesh(new ArrayMesh());
        }
    }
}
