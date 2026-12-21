// Tidecoil's serpents, all of them carved out of blocks of the same stone as its walls, old and broken here and there: statues,
// not beasts, so no colours but the stone's and the moss's, no tongues, their eyes a lit slit (sketched in tools/blender_sketch/nagahold.py, which this mirrors part for part): a body along
// sections, a plate to each (Body), a naga's head with its jaws open (Head), a cobra's hood (CobraHood); of them the great
// serpent that holds the island, with her seven heads before their hood (GreatSerpent says where she lies), the two
// colossal guardians with their tridents across the steps, and the stone cobras along the avenue. `solid`: the same shape
// with only what one bumps into, for the collision (NagaHoldFeature.Shapes), its faces few.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nagas.Model;
using static Hearthwick.Dwarves.HoldMeshes;

namespace Hearthwick.Nagas
{
    public static partial class NagaMeshes
    {
        static Vector3 V(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
        static Section Sec(float x, float y, float z, float r, float ux, float uy, float uz) => new(new(x, y, z), r, new(ux, uy, uz));
        static Section Sec(Vector3 p, float r, float ux, float uy, float uz) => Sec(p.X, p.Y, p.Z, r, ux, uy, uz);
        static Transform3D Turn(Vector3 at, Vector3 axis, float deg) => new(new Basis(axis, Mathf.DegToRad(deg)), at);
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

        /// <summary>A triangle seen from both sides (a fin, a web).</summary>
        static void Both(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color front, Color back)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            b.Triangle(p0, p1, p2, front, n);
            b.Triangle(p0, p1, p2, back, -n);
        }

        /// <summary>A horn, a fang, a claw: a limb running out to a point. broken: how likely it is that it is broken off, a blunt
        /// stump.</summary>
        static void Horn(MeshBuilder b, Vector3[] pts, float r0, Color col, int seed, int sides = 5, float broken = 0f)
        {
            if (H(seed, 907) < broken)
            {
                int n = Math.Max(2, pts.Length - 1);
                var stump = pts[..n];
                stump[^1] = pts[n - 2].Lerp(pts[n - 1], 0.45f + 0.4f * H(seed, 908));
                b.Limb(stump, Array.ConvertAll(stump, p => r0 * (1f - 0.55f * Array.IndexOf(stump, p) / (n - 1f))), col, sides, 0.3f, seed);
                return;
            }
            var r = new float[pts.Length];
            for (int i = 0; i < r.Length; i++) r[i] = r0 * (1f - i / (r.Length - 1f)) + 0.012f * r0;
            b.Limb(pts, r, col, sides, 0.3f, seed);
        }

        /// <summary>A serpent's body along sections, from the tail to the head: a plate to a section, each a little wider at its
        /// tail end than the next one's head end, so they overlap; paler plates under its belly, diamonds down its back, a fin on
        /// every other plate of it.</summary>
        static void Body(MeshBuilder b, IReadOnlyList<Section> sec, int seed, int sides = 10, float fins = 0.7f, bool solid = false)
        {
            if (solid)
            {
                // (every other section, six sides, no plates)
                var few = new List<Section>();
                for (int i = 0; i < sec.Count; i++) if (i % 2 == 0 || i == sec.Count - 1) few.Add(sec[i]);
                sec = few; sides = 6; fins = 0f;
            }
            int n = sec.Count;
            var at = new Vector3[n]; var tan = new Vector3[n]; var up = new Vector3[n]; var side = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                at[i] = V(sec[i].At);
                var t = (V(sec[Math.Min(n - 1, i + 1)].At) - V(sec[Math.Max(0, i - 1)].At)).Normalized();
                var u = V(sec[i].Up); u -= t * u.Dot(t);
                tan[i] = t; up[i] = u.LengthSquared() > 1e-8f ? u.Normalized() : Vector3.Up; side[i] = t.Cross(up[i]);
            }
            void Ring(int i, float k, Vector3[] into)
            {
                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.Tau * (j + 0.5f) / sides, c = Mathf.Cos(a);
                    into[j] = at[i] + (up[i] * (c > 0f ? c : c * 0.86f) + side[i] * Mathf.Sin(a)) * (sec[i].R * k);
                }
            }
            Vector3[] A = new Vector3[sides], B = new Vector3[sides], C = new Vector3[sides];
            Ring(0, solid ? 1f : 1.07f, A);
            
            for (int i = 0; i + 1 < n; i++)
            {
                Ring(i + 1, solid ? 1f : 0.95f, B);
                var axis = (at[i] + at[i + 1]) * 0.5f;
                for (int j = 0; j < sides; j++)
                {
                    int j1 = (j + 1) % sides, k = i % 5;
                    float c = Mathf.Cos(Mathf.Tau * (j + 1) / sides);
                    var col = c < -0.55f ? (i % 2 == 1 ? Belly : BellyD) : c > 0.75f ? (k is 1 or 2 ? ScaleL : ScaleD) : c > 0.2f ? (k == 1 ? ScaleL : Scale.Lerp(ScaleD, 0.4f)) : k != 3 ? Scale : Scale.Lerp(ScaleL, 0.4f);
                    // (block by block: no two of a colour, one here and there lost its face)
                    col = Shade(col, (H(seed, i * 31 + j) - 0.5f) * 0.2f);
                    if (H(seed + 1, i * 31 + j) < 0.05f) col = Shade(col, -0.28f);
                    Tri(b, A[j], A[j1], B[j1], col, axis); Tri(b, A[j], B[j1], B[j], col, axis);
                }
                if (solid) { (A, B) = (B, A); continue; }
                Ring(i + 1, 1.07f, C);
                if (i + 2 < n)
                    for (int j = 0; j < sides; j++)
                    {
                        int j1 = (j + 1) % sides;
                        Quad(b, B[j], B[j1], C[j1], C[j], ScaleK, at[i + 1] + tan[i + 1] * 5f);
                    }
                if (fins > 0f && i % 2 == 0 && sec[i].R > 0.25f)
                {
                    float r = sec[i].R;
                    Vector3 f0 = at[i] + up[i] * r * 0.9f, f1 = at[i + 1] + up[i] * r * 0.85f, tip = at[i] + up[i] * r * (1.05f + fins) - tan[i] * r * 0.55f, w = side[i] * r * 0.13f;
                    foreach (int s in Sides)
                    {
                        Tri(b, f0 + w * s, f1, tip, Fin, f0 - w * s * 4f);
                        Tri(b, f0 + w * s, tip, f0 - tan[i] * r * 0.1f, FinD, f0 - w * s * 4f);
                    }
                }
                (A, C) = (C, A);
            }
        }

        static readonly (float Z, float W, float H)[] Skull = { (1.2f, 0.8f, 0.95f), (0.35f, 1.22f, 1.42f), (-0.55f, 1.2f, 1.32f), (-1.3f, 0.86f, 0.86f), (-2.1f, 0.68f, 0.66f), (-2.65f, 0.5f, 0.58f), (-2.95f, 0.26f, 0.3f) };
        static readonly (float Z, float W, float H)[] JawBone = { (0.35f, 0.92f, 0.5f), (-0.8f, 0.86f, 0.42f), (-1.9f, 0.6f, 0.34f), (-2.75f, 0.42f, 0.3f), (-3.05f, 0.2f, 0.16f) };

        /// <summary>A naga's head about its nape, looking along -Z, its jaws open: a skull drawn out to a snout under heavy brows,
        /// eyes of stone with a slit that glows (burning: they glow whole), fangs, horns swept back, a frill of spines at its cheeks. s: how large (across, up, along); at 1 it
        /// is four metres long. Its palate lies at y 0. gape: how far its jaw hangs, in degrees; fine: with its small teeth, its
        /// nostrils and pupils.</summary>
        static void Head(MeshBuilder b, Vector3 s, int seed, float gape = 26f, bool jaw = true, bool frill = true, bool fine = true, bool solid = false, bool burning = false)
        {
            Vector3 S(float x, float y, float z) => new(x * s.X, y * s.Y, z * s.Z);
            float m = (s.X + s.Y + s.Z) / 3f;
            Vector3[] Ring((float Z, float W, float H) q) => new[]
            {
                S(-q.W * 0.86f, 0f, q.Z), S(-q.W, q.H * 0.42f, q.Z), S(-q.W * 0.62f, q.H * 0.88f, q.Z), S(0f, q.H, q.Z), S(q.W * 0.62f, q.H * 0.88f, q.Z), S(q.W, q.H * 0.42f, q.Z), S(q.W * 0.86f, 0f, q.Z),
            };
            var rs = Array.ConvertAll(Skull, Ring);
            for (int i = 0; i + 1 < rs.Length; i++)
            {
                var axis = S(0f, Skull[i].H * 0.35f, (Skull[i].Z + Skull[i + 1].Z) / 2f);
                for (int j = 0; j < 6; j++)
                    Quad(b, rs[i][j], rs[i][j + 1], rs[i + 1][j + 1], rs[i + 1][j], Shade(j is 2 or 3 ? ScaleD : j is 0 or 5 ? ScaleL : Scale, (H(seed, i * 9 + j) - 0.5f) * 0.16f), axis);
                Quad(b, rs[i][0], rs[i][6], rs[i + 1][6], rs[i + 1][0], Maw, axis + V(0f, 5f * s.Y, 0f));
            }
            foreach (int k in new[] { 0, rs.Length - 1 })
                for (int j = 1; j < 6; j++) Tri(b, rs[k][0], rs[k][j], rs[k][j + 1], k == 0 ? ScaleD : Scale, S(0f, 0.3f, -1f));
            if (jaw)
                using (b.PushXf(Turn(S(0f, -0.02f, 0.5f), Vector3.Right, gape)))
                {
                    var js = Array.ConvertAll(JawBone, q => new[] { S(-q.W, 0f, q.Z), S(-q.W * 0.72f, -q.H, q.Z), S(q.W * 0.72f, -q.H, q.Z), S(q.W, 0f, q.Z) });
                    for (int i = 0; i + 1 < js.Length; i++)
                    {
                        var axis = S(0f, -0.1f, (JawBone[i].Z + JawBone[i + 1].Z) / 2f);
                        for (int j = 0; j < 3; j++) Quad(b, js[i][j], js[i][j + 1], js[i + 1][j + 1], js[i + 1][j], j == 1 ? BellyD : Scale, axis);
                        Quad(b, js[i][0], js[i][3], js[i + 1][3], js[i + 1][0], Maw, axis - V(0f, 5f * s.Y, 0f));
                    }
                    Quad(b, js[^1][0], js[^1][1], js[^1][2], js[^1][3], Scale, S(0f, -0.1f, 0f));
                    if (!solid)
                    {
                        foreach (int q in Sides)
                        {
                            Horn(b, new[] { S(q * 0.34f, 0f, -2.72f), S(q * 0.36f, 0.7f, -2.62f) }, 0.12f * m, Tooth, seed + 30, 4);
                            for (int k = 0; k < (fine ? 3 : 0); k++) Horn(b, new[] { S(q * (0.52f + 0.12f * k), 0f, -2.1f + 0.55f * k), S(q * (0.52f + 0.12f * k), 0.36f, -2.05f + 0.55f * k) }, 0.08f * m, Tooth, seed + 31 + k, 4);
                        }
                    }
                }
            if (solid) return;
            foreach (int q in Sides)
            {
                // the brow, falling to the snout over the eye's upper half: it glowers
                Vector3[] br = { S(q * 0.42f, 1.38f, 0.35f), S(q * 0.4f, 0.98f, -1.55f), S(q * 0.98f, 0.9f, -1.3f), S(q * 1.42f, 1.2f, -0.45f), S(q * 1.55f, 1.42f, 0.5f) };
                Vector3[] lo = { S(q * 0.42f, 0.78f, -1.5f), S(q * 0.94f, 0.72f, -1.22f), S(q * 1.3f, 0.98f, -0.42f), S(q * 1.36f, 1.1f, 0.45f) };
                var inner = S(q * 0.7f, 0.5f, 0.3f);
                for (int i = 1; i < 4; i++) Tri(b, br[0], br[i], br[i + 1], Fin, inner);
                for (int i = 0; i < 3; i++) Quad(b, br[i + 1], br[i + 2], lo[i + 1], lo[i], FinD, inner);
                Quad(b, lo[0], lo[1], lo[2], lo[3], Deep, S(q * 0.95f, 5f, -0.5f));
                // the eye under it and its slit, the nostril
                var eye = S(q * 0.95f, 0.72f, -0.72f);
                void Ball() => b.Ellipsoid(eye, V(0.3f * s.X, 0.23f * s.Y, 0.46f * s.Z), burning ? Eye : Belly, 5, 8);
                void Slit() { using (b.PushXf(eye, -q * 38f)) b.Ellipsoid(Vector3.Zero, V((burning ? 0.035f : 0.075f) * s.X, 0.25f * s.Y, 0.48f * s.Z), burning ? Deep : Eye, 4, 8); }
                if (burning) { Glowing(b, Ball); Slit(); } else { Ball(); Glowing(b, Slit); }
                if (fine)
                {
                    b.Lump(S(q * 0.26f, 0.6f, -2.72f), V(0.11f * s.X, 0.06f * s.Y, 0.14f * s.Z), ScaleK, seed + 3, 0, 0.1f, shade: 0f);
                }
                // the fangs, a row of teeth behind them, the horns swept back from the brow
                Horn(b, new[] { S(q * 0.42f, 0.06f, -2.5f), S(q * 0.46f, -0.62f, -2.52f), S(q * 0.42f, -1.3f, -2.2f) }, 0.17f * m, Tooth, seed + 5 + q, broken: 0.2f);
                for (int k = 0; k < (fine ? 4 : 0); k++) Horn(b, new[] { S(q * (0.6f + 0.12f * k), 0.05f, -1.95f + 0.5f * k), S(q * (0.6f + 0.12f * k), -0.42f + 0.05f * k, -1.88f + 0.5f * k) }, 0.1f * m, Tooth, seed + 6 + k, 4);
                Horn(b, new[] { S(q * 0.72f, 1.22f, 0.3f), S(q * 1.15f, 1.75f, 1.2f), S(q * 1.3f, 2.35f, 2.3f), S(q * 1.1f, 2.9f, 3.1f) }, 0.24f * m, StoneL, seed + 12 + q, broken: 0.35f);
                if (!frill) continue;
                Vector3 Root(int k) => S(q * 1.12f, 0.9f - 0.42f * k, 0.75f + 0.08f * k);
                Vector3 Tip(int k) => S(q * (1.95f + 0.42f * Mathf.Sin(Mathf.Pi * (k + 0.7f) / 4f)), 1.7f - 0.95f * k, 1.75f + 0.1f * k);
                for (int k = 0; k < 4; k++)
                {
                    Horn(b, new[] { Root(k), Tip(k) }, 0.09f * m, StoneL, seed + 20 + k, 4);
                    if (k == 3) continue;
                    var mid = (Tip(k) + Tip(k + 1)) * 0.43f + (Root(k) + Root(k + 1)) * 0.07f;
                    Both(b, Root(k), Tip(k), mid, Fin, FinD); Both(b, Root(k), mid, Root(k + 1), FinD, FinD); Both(b, Root(k + 1), mid, Tip(k + 1), Fin, FinD);
                }
            }
            // the crest down the middle of the skull
            float[] crest = { 1.02f, 1.3f, 1.4f, 1.2f };
            for (int k = 0; k < 4; k++)
            {
                float z = -1.15f + 0.62f * k, h = 0.45f + 0.28f * k, y = crest[k];
                foreach (int q in Sides) Tri(b, S(q * 0.1f, y, z - 0.3f), S(0f, y - 0.05f, z + 0.4f), S(0f, y + h, z + 0.62f), q < 0 ? Fin : FinD, S(-q * 2f, y, z));
            }
        }

        /// <summary>A single cobra's hood about its neck (at x 0), looking along -Z: from y0 up to y1, w half as wide, its rim
        /// curling forward, two marks like eyes on it.</summary>
        static void CobraHood(MeshBuilder b, float y0, float y1, float w, float z, int seed, bool marks = true, bool solid = false)
        {
            int n = solid ? 4 : 8, m = solid ? 2 : 6;
            float Prof(float t) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Min(1f, 0.08f + t * 0.92f), 0.8f))), 0.75f);
            Vector3 P(int i, int j, float back = 0f)
            {
                float t = i / (float)n, u = -1f + 2f * j / m, ww = Mathf.Max(0.12f, w * Prof(t));
                return V(u * ww, y0 + (y1 - y0) * t, z - 0.34f * ww * u * u + back);
            }
            float thick = 0.12f * w;
            var centre = V(0f, (y0 + y1) / 2f, z);
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    Quad(b, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), j == 2 || j == 3 ? (i % 2 == 1 ? Belly : BellyD) : (i + j) % 2 == 1 ? Web : WebL, centre + V(0f, 0f, 9f * w));
                    Quad(b, P(i, j, thick), P(i, j + 1, thick), P(i + 1, j + 1, thick), P(i + 1, j, thick), Shade(ScaleD, (H(seed + i, j) - 0.5f) * 0.18f), centre - V(0f, 0f, 9f * w));
                }
                if (!solid) foreach (int j in new[] { 0, m }) Quad(b, P(i, j), P(i + 1, j), P(i + 1, j, thick), P(i, j, thick), Fin, centre);
            }
            if (!marks || solid) return;
            float h = (y1 - y0) * 0.24f;
            foreach (int s in Sides)
                using (b.PushXf(V(s * w * 0.62f, y0 + (y1 - y0) * 0.5f, z - 0.34f * w * 0.4f - 0.04f * w))) EyeSlit(b, h * 0.5f, h, 0.03f * w, true, Belly);
        }

        // ---------------------------------------------------------------- the great serpent

        /// <summary>One of the runs of her body (GreatSerpent.Runs); the tail's with the fin at its tip.</summary>
        public static void SerpentRun(MeshBuilder b, int run, bool solid = false)
        {
            Body(b, GreatSerpent.Runs[run], 600 + run, solid: solid);
            if (run != GreatSerpent.Tail || solid) return;
            var p = V(GreatSerpent.Tip);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.DegToRad(-50f + 25f * k), L = 5f - 0.7f * Mathf.Abs(k - 2);
                Vector3 d0 = V(Mathf.Sin(a), Mathf.Cos(a), 0.2f * k), d1 = V(Mathf.Sin(a + 0.36f), Mathf.Cos(a + 0.36f), 0.2f * k), root = p - V(0f, 1.2f, 0f);
                Horn(b, new[] { root, p + d0 * L }, 0.22f, StoneL, 640 + k, 4);
                Both(b, root, p + d0 * L * 0.92f, p + d1 * L * 0.7f, Fin, FinD);
            }
        }

        /// <summary>Her hood: the web between the seven necks, scalloped, spines along its rim (some gone, a piece of the rim with
        /// them), eyes that glow in it, cracks running down it.</summary>
        public static void Hood(MeshBuilder b, bool solid = false)
        {
            int n = solid ? 14 : 28, rows = solid ? 3 : 7;
            const float a0 = -3.5f * GreatSerpent.Spread, a1 = 3.5f * GreatSerpent.Spread;
            float A(int i) => a0 + (a1 - a0) * i / n;
            // (what has fallen off its rim)
            float Lost(int i) => solid ? 0f : i == 21 ? 5.5f : i == 22 ? 3.6f : i == 6 ? 2.4f : 0f;
            Vector3 P(int i, int j, bool back) => V(GreatSerpent.Hood(A(i), 2f + (GreatSerpent.Reach(A(i)) - Lost(i) - 2f) * j / rows, back ? 1.7f : 0.4f));
            var root = V(0f, GreatSerpent.HoodY, GreatSerpent.HoodZ);
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < rows; j++)
                    foreach (bool back in new[] { false, true })
                    {
                        var col = back ? ScaleD : (j + i / 2) % 2 == 1 ? Web : WebL;
                        Quad(b, P(i, j, back), P(i + 1, j, back), P(i + 1, j + 1, back), P(i, j + 1, back), Shade(col, (H(i * 7 + (back ? 1 : 0), j) - 0.5f) * 0.18f), root + V(0f, 20f, back ? -90f : 90f));
                    }
                if (solid) continue;
                Quad(b, P(i, rows, false), P(i + 1, rows, false), P(i + 1, rows, true), P(i, rows, true), Fin, root);
                if (i % 2 == 0 || Lost(i) + Lost(i + 1) + Lost(i - 1) > 0f) continue;
                Vector3 p = (P(i, rows, false) + P(i, rows, true)) * 0.5f, d = V(Mathf.Sin(A(i)), Mathf.Cos(A(i)), 0f), w = (P(i + 1, rows, false) - P(i - 1, rows, false)) * 0.16f;
                foreach (int s in Sides) Tri(b, p - w, p + w, p + d * (i % 4 == 1 ? 3.4f : 2.4f) + V(0f, 0f, 1f), s < 0 ? Fin : FinD, p - V(0f, 0f, s * 9f));
            }
            if (solid) return;
            foreach (int i in new[] { 0, n })
                for (int j = 0; j < rows; j++) Quad(b, P(i, j, false), P(i, j + 1, false), P(i, j + 1, true), P(i, j, true), Fin, root + V(0f, 12f, 0f));
            // the cracks, from the rim down
            foreach (var (from, run, seed) in new[] { (A(21), 22f, 1), (-0.47f, 17f, 2), (0.2f, 12f, 3), (-1.02f, 13f, 4) })
            {
                const int bits = 7;
                Vector3 C(int k, float side)
                {
                    float t = k / (float)bits, l = GreatSerpent.Reach(from) - (seed == 1 ? 5.2f : 0f) - run * t, w = 0.6f * (1f - t) + 0.05f;
                    return V(GreatSerpent.Hood(from + ((H(seed, k) - 0.5f) * 1.7f + side * w) / l, l, 0.3f));
                }
                for (int k = 0; k < bits; k++) Quad(b, C(k, -1f), C(k, 1f), C(k + 1, 1f), C(k + 1, -1f), ScaleK, C(k, 0f) + V(0f, 0f, 9f));
            }
            // the eyes in the web between two necks
            for (int k = 0; k < 6; k++)
            {
                float a = (k - 2.5f) * GreatSerpent.Spread, l = GreatSerpent.Reach(a) * 0.74f;
                Vector3 c = V(GreatSerpent.Hood(a, l, 0.12f)), d = (V(GreatSerpent.Hood(a, l + 1f, 0.12f)) - c).Normalized(), e = V(Mathf.Cos(a), -Mathf.Sin(a), 0f);
                void Leaf(float ln, float wd, Color col, float z)
                {
                    var o = c + V(0f, 0f, z);
                    Vector3[] p = { o + d * ln, o + d * ln * 0.45f + e * wd * 0.8f, o + e * wd, o - d * ln * 0.45f + e * wd * 0.8f, o - d * ln, o - d * ln * 0.45f - e * wd * 0.8f, o - e * wd, o + d * ln * 0.45f - e * wd * 0.8f };
                    for (int q = 1; q < 7; q++) Tri(b, p[0], p[q], p[q + 1], col, c + V(0f, 0f, 9f));
                }
                Leaf(3.4f, 1.55f, StoneL, 0f);
                Glowing(b, () => Leaf(2.7f, 1.05f, Lit, -0.16f));
                Leaf(1.9f, 0.26f, Deep, -0.3f);
            }
        }

        /// <summary>Her seven necks, a head on each (one of them has lost its jaw).</summary>
        public static void Necks(MeshBuilder b, bool solid = false)
        {
            foreach (var neck in GreatSerpent.Necks)
            {
                var s = GreatSerpent.Neck(neck);
                Body(b, s, 500 + neck.K, 8, 0f, solid);
                float h = neck.Head;
                using (b.PushXf(V(s[^1].At) + V(0f, 0.2f * h, -0.5f * h), -Mathf.RadToDeg(neck.K * GreatSerpent.Spread) * 0.42f))
                using (b.PushXf(Turn(Vector3.Zero, Vector3.Right, -14f + 4f * Mathf.Abs(neck.K)))) Head(b, V(h, h, h), 520 + neck.K, jaw: neck.K != -2, solid: solid);
            }
        }

        // ---------------------------------------------------------------- the two colossal guardians

        /// <summary>A guardian's bastion, its top at y 0, its foot at `foot`.</summary>
        static void Bastion(MeshBuilder b, float foot)
        {
            const float r = NagaPlan.GuardR;
            Color[] rows = { StoneK, StoneD, StoneL, StoneL, Stone, Stone };
            b.Turned(Vector3.Zero, new Vector2[] { new(r * 1.22f, foot), new(r * 1.06f, -1.4f), new(r * 1.14f, -1.1f), new(r * 1.14f, -0.3f), new(r, 0f), new(0f, 0f) }, Stone, 12, 0.3f, 70, i => rows[i], inside: V(0f, foot * 0.5f, 0f));
        }

        /// <summary>A stone naga some fifteen metres tall about the middle of her coils, looking along -Z: her tail wound twice
        /// under her, a cobra's hood and head over a breastplate of scales; both hands on a trident, the only bronze about her,
        /// that she holds down slanting across the way in (s: the side she stands on), so that the two of them bar it.</summary>
        static void Guardian(MeshBuilder b, int s, int seed, bool solid = false)
        {
            var sec = new List<Section>();
            for (int i = 0; i < 45; i++)
            {
                float t = i / 44f, a = s * (t * 2.15f * Mathf.Tau) + 0.4f, r = 3.3f - 1.5f * Mathf.Pow(t, 1.6f), q = 0.35f + 0.95f * Mathf.Min(1f, t * 5f);
                sec.Add(Sec(Mathf.Cos(a) * r, 0.8f * q + 2.6f * Smooth(0.36f, 1f, t), Mathf.Sin(a) * r, q, Mathf.Cos(a) * 0.7f, 1f, Mathf.Sin(a) * 0.7f));
            }
            Body(b, sec, seed, 8, 0.45f, solid);
            Body(b, GreatSerpent.Spline(new[] { Sec(Mathf.Cos(0.4f) * 0.8f, 3.4f, 0.9f, 1.25f, 0f, 0f, 1f), Sec(0f, 5f, 0.5f, 1.2f, 0f, 0f, 1f), Sec(0f, 6.6f, 0.1f, 1.1f, 0f, 0f, 1f), Sec(0f, 7.8f, 0f, 1.25f, 0f, 0f, 1f) }, r => 0.8f * r), seed + 1, 8, 0f, solid);
            // the trunk, the breastplate, the shoulders' plates
            Color[] trunk = { StoneL, Scale, StoneL, StoneD, ScaleL, ScaleL };
            b.Turned(Vector3.Zero, new Vector2[] { new(1.15f, 7.2f), new(1.3f, 7.9f), new(1.95f, 9.6f), new(2.05f, 10.6f), new(1.2f, 11.4f), new(0.8f, 11.8f) }, ScaleL, 8, 0.3f, seed + 2, i => trunk[i]);
            // the trident across the way: from behind her outer hip up over the steps
            Vector3 foot = V(s * 4.6f, 3.6f, -2.7f), tip = V(-s * 17f, 14.6f, -3.1f), d = (tip - foot).Normalized(), n = V(-d.Y, d.X, 0f);
            b.Limb(new[] { foot, foot.Lerp(tip, 0.5f), tip }, new[] { 0.3f, 0.3f, 0.26f }, BronzeD, solid ? 4 : 7, 0.3f, seed + 12);
            b.Beam(tip - n * 1.7f, tip + n * 1.7f, 0.5f, 0.5f, Bronze);
            for (int k = -1; k <= 1; k++)
            {
                var r0 = tip + n * 1.6f * k;
                Horn(b, new[] { r0, r0 + d * 1.6f + n * 0.25f * k, r0 + d * (k == 0 ? 4.4f : 3.4f) - n * 0.15f * k }, 0.34f, Bronze, seed + 14 + k, solid ? 3 : 5);
            }
            CobraHood(b, 10.6f, 17f, 3.9f, 0.35f, seed + 30, solid: solid);
            using (b.PushXf(Turn(V(0f, 14.3f, -0.7f), Vector3.Right, -20f))) Head(b, V(0.95f, 0.95f, 0.95f), seed + 31, 20f, solid: solid);
            // the arms, each hand closed on the shaft
            foreach (var (q, t) in new[] { (s, 0.12f), (-s, 0.27f) })
            {
                Vector3 h = foot.Lerp(tip, t), sh = V(q * 2.4f, 10.4f, 0f), el = (sh + h) * 0.5f + V(q * 1.2f, -1f, 0.2f);
                b.Limb(new[] { sh, el, h + V(0f, 0f, 0.2f) }, new[] { 0.8f, 0.66f, 0.5f }, Scale, solid ? 4 : 7, 0.3f, seed + 20 + q);
                if (solid) continue;
                b.Lump(h, V(0.68f, 0.62f, 0.66f), ScaleL, seed + 22 + q, 0, 0.05f, shade: 0.05f);
                Vector3 m = el.Lerp(h, 0.55f), e = (h - el).Normalized();
                b.Cylinder(m - e * 0.55f, m + e * 0.45f, 0.76f, 0.66f, StoneL, 7, smooth: false);
            }
            if (solid) return;
            for (int row = 0; row < 3; row++)
                for (int j = 0; j < 4 - row % 2; j++)
                {
                    float x = (j - (3 - row % 2) / 2f) * 0.85f, y = 10.4f - row * 0.75f, z = -1.95f + row * 0.12f + Mathf.Abs(x) * 0.32f;
                    Tri(b, V(x - 0.48f, y, z), V(x + 0.48f, y, z), V(x, y - 1.05f, z - 0.16f), (row + j) % 2 == 1 ? StoneL : StoneD, V(x, y, 3f));
                }
            foreach (int q in Sides)
            {
                for (int k = 0; k < 3; k++) b.Lump(V(q * (2.05f + 0.32f * k), 11f - 0.52f * k, 0f), V(1.05f - 0.1f * k, 0.5f, 1f - 0.08f * k), k % 2 == 1 ? StoneL : StoneD, seed + 4 + k + q, 0, 0.06f, shade: 0.05f);
                Horn(b, new[] { V(q * 2.4f, 11.3f, 0.2f), V(q * 3.2f, 12.3f, 0.4f), V(q * 3.5f, 13.4f, 0.2f) }, 0.3f, StoneL, seed + 9 + q, broken: 0.4f);
            }
            Horn(b, new[] { foot, foot - d * 1.6f }, 0.42f, Bronze, seed + 13);
            foreach (float t in new[] { 0.18f, 0.36f, 0.7f }) { var p = foot.Lerp(tip, t); b.Cylinder(p - d * 0.3f, p + d * 0.3f, 0.45f, 0.45f, Bronze, 7, smooth: false); }
            Body(b, GreatSerpent.Spline(new[] { Sec(0f, 11f, 0.15f, 0.95f, 0f, 0f, 1f), Sec(0f, 12.8f, 0.3f, 0.9f, 0f, 0f, 1f), Sec(0f, 14.2f, -0.1f, 0.85f, 0f, 0.3f, 1f) }, r => 0.8f * r), seed + 3, 8, 0f);
        }

        /// <summary>The guardian on the side s, on her bastion.</summary>
        public static void Guard(MeshBuilder b, NagaPlan plan, int s, bool solid = false)
        {
            using (b.PushXf(V(s * NagaPlan.GuardX, NagaPlan.GuardY, NagaPlan.GuardZ)))
            {
                Bastion(b, plan.GuardFoot[s < 0 ? 0 : 1] - NagaPlan.GuardY);
                Guardian(b, s, 70 + s, solid);
            }
        }

        // ---------------------------------------------------------------- the cobras along the avenue

        /// <summary>A stone cobra on a plinth on the reef (its foot at the origin, NagaPlan.CobraH tall, all of it under the
        /// water), reared over its coils, its hood spread, its head bowed over whoever passes along -Z, a glowing pearl in its
        /// jaws.</summary>
        static void Cobra(MeshBuilder b, int seed, bool solid = false)
        {
            b.Box(V(0f, 0.35f, 0f), V(5f, 0.9f, 5f), Wet, bottom: false);
            b.Box(V(0f, 1f, 0f), V(4.4f, 0.5f, 4.4f), StoneD);
            b.Box(V(0f, 1.35f, 0f), V(4.6f, 0.25f, 4.6f), StoneL);
            var sec = new List<Section>();
            for (int i = 0; i < 27; i++)
            {
                float t = i / 26f, a = t * 1.7f * Mathf.Tau + 0.9f, r = 1.75f - 0.75f * t, q = 0.16f + 0.5f * Mathf.Min(1f, t * 4f);
                sec.Add(Sec(Mathf.Cos(a) * r, 1.42f + 0.8f * q + 1.25f * Smooth(0.45f, 1f, t), Mathf.Sin(a) * r, q, Mathf.Cos(a) * 0.7f, 1f, Mathf.Sin(a) * 0.7f));
            }
            Body(b, sec, seed, 7, 0.4f, solid);
            var e = V(sec[^1].At);
            Body(b, GreatSerpent.Spline(new[] { Sec(e, 0.66f, 0f, 0.6f, 1f), Sec(0f, 4.6f, 0.75f, 0.68f, 0f, 0f, 1f), Sec(0f, 7f, 0.7f, 0.66f, 0f, 0f, 1f), Sec(0f, 9.4f, 0.35f, 0.62f, 0f, 0f, 1f), Sec(0f, 10.9f, -0.35f, 0.56f, 0f, 0.5f, 1f) }, r => 0.95f * r), seed + 1, 7, 0f, solid);
            CobraHood(b, 5.2f, 12f, 2.7f, 0.55f, seed + 2, solid: solid);
            using (b.PushXf(Turn(V(0f, 11f, -0.9f), Vector3.Right, -24f)))
            {
                Head(b, V(0.68f, 0.68f, 0.68f), seed + 3, 24f, fine: false, solid: solid);
                if (!solid) PearlAt(b, CobraPearl, 0.42f);
            }
        }
        /// <summary>The pearl in a cobra's jaws, in its head's frame.</summary>
        static readonly Vector3 CobraPearl = new(0f, -0.62f, -1.75f);

        /// <summary>The way a cobra on the side s of the avenue looks: across it and a little out to whoever comes (degrees).</summary>
        const float CobraYaw = 68f;

        /// <summary>Where the pearl of the cobra at `at` hangs, over the sea.</summary>
        public static Vector3 PearlOf((float X, float Y, float Z) at) =>
            new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(MathF.Sign(at.X) * CobraYaw)), new Vector3(at.X, at.Y, at.Z)) * (Turn(V(0f, 11f, -0.9f), Vector3.Right, -24f) * CobraPearl);

        /// <summary>The cobras along the avenue.</summary>
        public static void Cobras(MeshBuilder b, NagaPlan plan, bool solid = false)
        {
            for (int i = 0; i < plan.Cobras.Count; i++)
            {
                var c = plan.Cobras[i];
                using (b.PushXf(V(c.X, c.Y, c.Z), MathF.Sign(c.X) * CobraYaw)) Cobra(b, 200 + i / 2 * 2 + MathF.Sign(c.X), solid);
            }
        }
    }
}
