// Chunky, faceted shapes for plants and stones (the low-poly look: few, visible faces, each lit almost flat): lumps of
// foliage or rock, kinked limbs, turned shapes, conifer tiers, leaf blades and petals. Every face has its own vertices;
// `soft` blends the face normal towards the round one, so facets read as carved clay rather than as hard polygons, and
// faces looking up are a little lighter than the ones looking down. Colours keep their alpha (the per-instance tint
// mark, Foliage.Tint). Everything is deterministic from the seed.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public static class Faceted
    {
        static readonly Dictionary<int, (Vector3[] V, int[] T)> icos = new();

        /// <summary>A hash of two ints in 0..1.</summary>
        public static float H(int a, int b)
        {
            uint h = unchecked((uint)(a * 374761393 + b * 668265263));
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        /// <summary>A unit icosphere. Subdividing appends vertices, so the first 12 are the same at every detail. Below 0: the eight
        /// faces of an octahedron, a little bigger to fill as much.</summary>
        internal static (Vector3[] V, int[] T) Ico(int detail)
        {
            lock (icos)
            {
                if (icos.TryGetValue(detail, out var got)) return got;
                if (detail < 0)
                    return icos[detail] = (new Vector3[] { new(0, 1.15f, 0), new(1.15f, 0, 0), new(0, 0, 1.15f), new(-1.15f, 0, 0), new(0, 0, -1.15f), new(0, -1.15f, 0) },
                        new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 5, 2, 1, 5, 3, 2, 5, 4, 3, 5, 1, 4 });
                float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
                var v = new List<Vector3>
                {
                    new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
                    new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
                };
                for (int i = 0; i < v.Count; i++) v[i] = v[i].Normalized();
                var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
                for (int d = 0; d < detail; d++)
                {
                    var mid = new Dictionary<(int, int), int>();
                    int Mid(int a, int b)
                    {
                        var key = a < b ? (a, b) : (b, a);
                        if (mid.TryGetValue(key, out int m)) return m;
                        v.Add(((v[a] + v[b]) * 0.5f).Normalized());
                        return mid[key] = v.Count - 1;
                    }
                    var nf = new List<int>(f.Count * 4);
                    for (int i = 0; i < f.Count; i += 3)
                    {
                        int a = f[i], b = f[i + 1], c = f[i + 2];
                        int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                        nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                    }
                    f = nf;
                }
                return icos[detail] = (v.ToArray(), f.ToArray());
            }
        }

        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>One flat-ish triangle: face normal fn blended towards each corner's round normal.</summary>
        static void Face(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 fn, Vector3 n0, Vector3 n1, Vector3 n2, float soft, Color c0, Color c1, Color c2)
        {
            int a = b.Vert(p0, fn.Lerp(n0, soft), c0, Vector2.Zero), e = b.Vert(p1, fn.Lerp(n1, soft), c1, Vector2.Zero), g = b.Vert(p2, fn.Lerp(n2, soft), c2, Vector2.Zero);
            b.Tri(a, e, g);
        }

        /// <summary>The normal of triangle p0 p1 p2 pointing away from `inside`; false when it has no area.</summary>
        static bool Normal(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 inside, out Vector3 fn)
        {
            fn = (p1 - p0).Cross(p2 - p0);
            float l = fn.Length();
            if (l < 1e-9f) return false;
            fn /= l;
            if (fn.Dot((p0 + p1 + p2) / 3f - inside) < 0) fn = -fn;
            return true;
        }

        /// <summary>A lump (a cloud of leaves, a boulder, a head of cabbage): an icosphere of the given radii, its corners
        /// pushed in and out by `rough` (a fraction of the radius) and turned at random. detail 0 has 20 faces, 1 has 80,
        /// 2 has 320, -1 has 8 (PlainMeshes). The detail 0 lump of a seed lies within its detail 1 lump (far and near versions of a tree).
        /// colorAt(face normal) overrides the colour (moss on the faces looking up); paint(direction from the centre, in
        /// the lump's own proportions) does too when it returns one (a cow's patches). box squares it off: 0 round, 1 a
        /// cube (the barrel of an animal). A face whose three corners are buried(corner) is left out (inside the other
        /// lumps of a far bush, or under the ground).</summary>
        public static void Lump(this MeshBuilder b, Vector3 c, Vector3 radii, Color col, int seed, int detail = 1, float rough = 0.16f, float soft = 0.38f,
            float shade = 0.09f, Func<Vector3, Color> colorAt = null, float box = 0f, Func<Vector3, Color?> paint = null, Func<Vector3, bool> buried = null)
        {
            var (V, T) = Ico(detail);
            var rot = new Basis(Vector3.Up, H(seed, 9001) * Mathf.Tau) * new Basis(Vector3.Right, (H(seed, 9002) - 0.5f) * 0.6f);
            var p = new Vector3[V.Length];
            for (int i = 0; i < V.Length; i++)
            {
                // the 12 corners every detail shares move freely, the ones between them mostly outwards (see the summary)
                float d = i < 12 ? (H(seed, i) * 2f - 1f) * rough : Mathf.Lerp(-0.3f * rough, rough, H(seed, i));
                var w = rot * V[i];
                if (box > 0f) w /= Mathf.Pow(Mathf.Max(Mathf.Abs(w.X), Mathf.Max(Mathf.Abs(w.Y), Mathf.Abs(w.Z))), box);
                p[i] = c + w * radii * (1f + d);
            }
            Vector3 Round(Vector3 q) => ((q - c) / radii).Normalized();
            for (int k = 0; k < T.Length; k += 3)
            {
                Vector3 p0 = p[T[k]], p1 = p[T[k + 1]], p2 = p[T[k + 2]];
                if (buried != null && buried(p0) && buried(p1) && buried(p2)) continue;
                if (!Normal(p0, p1, p2, c, out var fn)) continue;
                var bc = colorAt?.Invoke(fn) ?? col;
                if (paint != null) bc = paint(Round((p0 + p1 + p2) / 3f)) ?? bc;
                var fc = Shade(bc, fn.Y * shade + (H(seed, 5000 + k) - 0.5f) * 0.05f);
                Face(b, p0, p1, p2, fn, Round(p0), Round(p1), Round(p2), soft, fc, fc, fc);
            }
        }

        public static void Lump(this MeshBuilder b, Vector3 c, float r, Color col, int seed, int detail = 1, float rough = 0.16f, float soft = 0.38f, float shade = 0.09f, float box = 0f) =>
            b.Lump(c, new Vector3(r, r, r), col, seed, detail, rough, soft, shade, null, box);

        /// <summary>A trunk, branch, root or stalk: a tube of `sides` flat sides through the path, kinked at its points,
        /// radius r[i] at each (0 ends it in a point). capA / capB: the colour of a flat end (a sawn log), its middle
        /// in capCore.</summary>
        public static void Limb(this MeshBuilder b, IList<Vector3> path, IList<float> r, Color c, int sides = 6, float soft = 0.45f, int seed = 0,
            Color? capA = null, Color? capB = null, Color? capCore = null, float twist = 0.35f)
        {
            int m = path.Count;
            if (m < 2) return;
            var ring = new Vector3[m, sides];
            Vector3 x = Vector3.Zero;
            for (int i = 0; i < m; i++)
            {
                var t = (i == 0 ? path[1] - path[0] : i == m - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1]).Normalized();
                if (i == 0) x = (Mathf.Abs(t.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(t).Normalized();
                else { x -= t * x.Dot(t); x = x.LengthSquared() > 1e-8f ? x.Normalized() : (Mathf.Abs(t.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(t).Normalized(); }
                var y = t.Cross(x);
                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.Tau * j / sides + i * twist;
                    ring[i, j] = path[i] + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r[i];
                }
            }
            for (int i = 0; i < m - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int j1 = (j + 1) % sides;
                    Vector3 a0 = ring[i, j], a1 = ring[i, j1], b0 = ring[i + 1, j], b1 = ring[i + 1, j1];
                    var mid = (path[i] + path[i + 1]) * 0.5f;
                    var fc = Shade(c, (H(seed, i * 31 + j) - 0.5f) * 0.07f);
                    Vector3 R(Vector3 q, int k) => (q - path[k]).LengthSquared() > 1e-10f ? (q - path[k]).Normalized() : Vector3.Up;
                    if (Normal(a0, a1, b1, mid, out var fn)) Face(b, a0, a1, b1, fn, R(a0, i), R(a1, i), R(b1, i + 1), soft, fc, fc, fc);
                    if (Normal(a0, b1, b0, mid, out fn)) Face(b, a0, b1, b0, fn, R(a0, i), R(b1, i + 1), R(b0, i + 1), soft, fc, fc, fc);
                }
            void Cap(int i, Color col, Vector3 n)
            {
                if (r[i] <= 0) return;
                var core = capCore ?? col;
                for (int j = 0; j < sides; j++)
                    Face(b, path[i], ring[i, j], ring[i, (j + 1) % sides], n, n, n, n, 0f, core, col, col);
            }
            if (capA is Color ca) Cap(0, ca, (path[0] - path[1]).Normalized());
            if (capB is Color cb) Cap(m - 1, cb, (path[m - 1] - path[m - 2]).Normalized());
        }

        public static void Limb(this MeshBuilder b, Vector3 from, Vector3 to, float r0, float r1, Color c, int sides = 6, float soft = 0.45f, int seed = 0) =>
            b.Limb(new[] { from, to }, new[] { r0, r1 }, c, sides, soft, seed);

        /// <summary>A turned shape with `sides` flat sides round the vertical through centre: profile points (radius,
        /// height) in order, a zero radius closes it. rowColor(i) colours row i (faces blend between their rows),
        /// ripple(j) scales the radius of column j (the ribs of a pumpkin), twist turns each row against the last.
        /// Faces point away from the middle of the shape, or from `inside` (local to centre) when given.</summary>
        public static void Turned(this MeshBuilder b, Vector3 centre, IList<Vector2> profile, Color c, int sides = 7, float soft = 0.3f, int seed = 0,
            Func<int, Color> rowColor = null, Func<int, float> ripple = null, float twist = 0f, Vector3? inside = null, float wobble = 0f)
        {
            int R = profile.Count;
            var g = new Vector3[R, sides];
            float ySum = 0;
            for (int i = 0; i < R; i++)
            {
                ySum += profile[i].Y;
                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.Tau * j / sides + i * twist;
                    float rr = profile[i].X * (ripple?.Invoke(j) ?? 1f) * (1f + wobble * (H(seed, 700 + i * 37 + j) * 2f - 1f));
                    g[i, j] = centre + new Vector3(Mathf.Cos(a) * rr, profile[i].Y, Mathf.Sin(a) * rr);
                }
            }
            var mid = centre + (inside ?? new Vector3(0, ySum / R, 0));
            Vector3 Out(Vector3 q) { var d = new Vector3(q.X - centre.X, 0, q.Z - centre.Z); return d.LengthSquared() > 1e-10f ? d.Normalized() : Vector3.Up; }
            for (int i = 0; i < R - 1; i++)
            {
                Color c0 = rowColor?.Invoke(i) ?? c, c1 = rowColor?.Invoke(i + 1) ?? c;
                for (int j = 0; j < sides; j++)
                {
                    int j1 = (j + 1) % sides;
                    float s = (H(seed, i * 31 + j) - 0.5f) * 0.06f;
                    Color f0 = Shade(c0, s), f1 = Shade(c1, s);
                    Vector3 a0 = g[i, j], a1 = g[i, j1], b0 = g[i + 1, j], b1 = g[i + 1, j1];
                    if (Normal(a0, a1, b1, mid, out var fn)) Face(b, a0, a1, b1, fn, Out(a0), Out(a1), Out(b1), soft, f0, f0, f1);
                    if (Normal(a0, b1, b0, mid, out fn)) Face(b, a0, b1, b0, fn, Out(a0), Out(b1), Out(b0), soft, f0, f1, f1);
                }
            }
        }

        /// <summary>One tier of a conifer: a skirt of `sides` creased boughs from a ring of radius rTop at yTop down to
        /// drooping tips at radius rBase round yBase, `top` coloured above and `low` at the tips, closed underneath
        /// (underside: the far version leaves it open).</summary>
        public static void Tier(this MeshBuilder b, Vector3 axis, float yTop, float rTop, float yBase, float rBase, Color top, Color low, int sides = 7,
            float yaw = 0f, float droop = 0.25f, int seed = 0, bool underside = true, float soft = 0.22f)
        {
            var T = new Vector3[sides]; var C = new Vector3[sides]; var M = new Vector3[sides];
            float half = Mathf.Pi / sides;
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.Tau * i / sides + yaw;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var dm = new Vector3(Mathf.Cos(a + half), 0, Mathf.Sin(a + half));
                T[i] = axis + d * rTop + Vector3.Up * yTop;
                C[i] = axis + d * rBase * (0.92f + 0.16f * H(seed, i)) + Vector3.Up * (yBase - droop * (0.6f + 0.8f * H(seed, 50 + i)));
                M[i] = axis + dm * rBase * 0.72f + Vector3.Up * (yBase + 0.03f);
            }
            var inside = axis + Vector3.Up * (yBase + (yTop - yBase) * 0.3f);
            var crease = top.Lerp(low, 0.85f).Darkened(0.05f);
            Vector3 Out(Vector3 q) { var d = new Vector3(q.X - axis.X, 0, q.Z - axis.Z); return d.LengthSquared() > 1e-10f ? (d.Normalized() + Vector3.Up * 0.5f).Normalized() : Vector3.Up; }
            for (int i = 0; i < sides; i++)
            {
                int i1 = (i + 1) % sides;
                if (Normal(T[i], C[i], M[i], inside, out var fn)) Face(b, T[i], C[i], M[i], fn, Out(T[i]), Out(C[i]), Out(M[i]), soft, top, low, crease);
                if (Normal(T[i1], M[i], C[i1], inside, out fn)) Face(b, T[i1], M[i], C[i1], fn, Out(T[i1]), Out(M[i]), Out(C[i1]), soft, top, crease, low);
                if (rTop > 0 && Normal(T[i], M[i], T[i1], inside, out fn)) Face(b, T[i], M[i], T[i1], fn, Out(T[i]), Out(M[i]), Out(T[i1]), soft, top, crease, top);
                if (!underside) continue;
                var dark = low.Darkened(0.2f);
                var up = axis + Vector3.Up * (yBase + (yTop - yBase) * 0.22f);
                foreach (var (q0, q1) in new[] { (C[i], M[i]), (M[i], C[i1]) })
                {
                    var n = (q0 - up).Cross(q1 - up);
                    if (n.LengthSquared() < 1e-12f) continue;
                    n = n.Normalized();
                    if (n.Y > 0) n = -n;
                    Face(b, up, q0, q1, n, n, n, n, 0f, dark, dark, dark);
                }
            }
        }

        /// <summary>Snow lying on a conifer's tier (called with the tier's own numbers): the tier's upper part again a
        /// little above it, down to about `cover` of the way to each bough's tip, the creases between the boughs half
        /// filled. `snow` at the trunk, `edge` at its rim.</summary>
        public static void SnowTier(this MeshBuilder b, Vector3 axis, float yTop, float rTop, float yBase, float rBase, Color snow, Color edge, int sides = 7,
            float yaw = 0f, float droop = 0.25f, int seed = 0, float cover = 0.6f, float lift = 0.06f, float soft = 0.22f)
        {
            var T = new Vector3[sides]; var C = new Vector3[sides]; var M = new Vector3[sides];
            float half = Mathf.Pi / sides;
            var up = Vector3.Up * lift;
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.Tau * i / sides + yaw;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                // (the tier's own corners: its ring at the trunk, its tips, its creases)
                var t = axis + d * rTop + Vector3.Up * yTop;
                var tip = axis + d * rBase * (0.92f + 0.16f * H(seed, i)) + Vector3.Up * (yBase - droop * (0.6f + 0.8f * H(seed, 50 + i)));
                T[i] = t + up;
                C[i] = t + (tip - t) * (cover * (0.8f + 0.4f * H(seed, 90 + i))) + up;
            }
            for (int i = 0; i < sides; i++)
            {
                int i1 = (i + 1) % sides;
                float a = Mathf.Tau * i / sides + yaw + half;
                var crease = axis + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rBase * 0.72f + Vector3.Up * (yBase + 0.03f);
                var tm = (T[i] + T[i1]) * 0.5f - up;
                M[i] = (tm + (crease - tm) * (cover * 0.9f) + up).Lerp((C[i] + C[i1]) * 0.5f, 0.5f);
            }
            var inside = axis + Vector3.Up * (yBase + (yTop - yBase) * 0.3f);
            Vector3 Out(Vector3 q) { var d = new Vector3(q.X - axis.X, 0, q.Z - axis.Z); return d.LengthSquared() > 1e-10f ? (d.Normalized() + Vector3.Up * 0.5f).Normalized() : Vector3.Up; }
            for (int i = 0; i < sides; i++)
            {
                int i1 = (i + 1) % sides;
                if (Normal(T[i], C[i], M[i], inside, out var fn)) Face(b, T[i], C[i], M[i], fn, Out(T[i]), Out(C[i]), Out(M[i]), soft, snow, edge, edge);
                if (Normal(T[i1], M[i], C[i1], inside, out fn)) Face(b, T[i1], M[i], C[i1], fn, Out(T[i1]), Out(M[i]), Out(C[i1]), soft, snow, edge, edge);
                if (rTop > 0 && Normal(T[i], M[i], T[i1], inside, out fn)) Face(b, T[i], M[i], T[i1], fn, Out(T[i]), Out(M[i]), Out(T[i1]), soft, snow, edge, snow);
            }
        }

        /// <summary>A leaf blade from foot to tip: a wide flat face looking up and out with a keel behind it, `w` half
        /// its width at the foot, arched by `bow` (a fraction of its length), in `segs` pieces (1: three triangles).
        /// The colour runs from c at the foot to tipCol. upMix turns the normals to the sky (grass lit like the ground).</summary>
        public static void Blade(this MeshBuilder b, Vector3 foot, Vector3 tip, float w, Color c, float bow = 0.2f, int segs = 2, Color? tipCol = null,
            float upMix = 0.45f, float keel = 0.4f)
        {
            var dir = tip - foot;
            float len = dir.Length();
            if (len < 1e-5f) return;
            var d = dir / len;
            var face = Vector3.Up - d * d.Y;
            if (face.LengthSquared() < 1e-4f) face = Vector3.Back;   // straight up: any way
            face = face.Normalized();
            var side = d.Cross(face).Normalized();
            var tc = tipCol ?? c.Lightened(0.1f);
            var L = new Vector3[segs + 1]; var Rr = new Vector3[segs + 1]; var K = new Vector3[segs + 1]; var col = new Color[segs + 1];
            for (int k = 0; k <= segs; k++)
            {
                float t = k / (float)segs;
                var ctr = foot + dir * t + face * (4f * t * (1f - t) * bow * len);
                float ww = k == segs ? 0f : w * (1f - 0.35f * t);
                L[k] = ctr - side * ww; Rr[k] = ctr + side * ww; K[k] = ctr - face * ww * keel;
                col[k] = c.Lerp(tc, t);
            }
            Vector3 N(Vector3 n) => n.Lerp(Vector3.Up, upMix).Normalized();
            void Tri3(Vector3 p0, Vector3 p1, Vector3 p2, Color c0, Color c1, Color c2, Vector3 away, float dark)
            {
                var n = (p1 - p0).Cross(p2 - p0);
                if (n.LengthSquared() < 1e-14f) return;
                n = n.Normalized();
                if (n.Dot(away) < 0) n = -n;
                var nn = N(n);
                int a = b.Vert(p0, n, c0.Darkened(dark), Vector2.Zero), e = b.Vert(p1, n, c1.Darkened(dark), Vector2.Zero), g = b.Vert(p2, n, c2.Darkened(dark), Vector2.Zero);
                b.Tri(a, e, g);
                // (the winding is fixed from the true normal; the lighting uses the one turned to the sky)
                if (upMix > 0f) b.SetNormal(a, nn, e, nn, g, nn);
            }
            for (int k = 0; k < segs; k++)
            {
                Color c0 = col[k], c1 = col[k + 1];
                // the face
                Tri3(L[k], Rr[k], Rr[k + 1], c0, c0, c1, face, 0f);
                Tri3(L[k], Rr[k + 1], L[k + 1], c0, c1, c1, face, 0f);
                // the two sides of the keel
                Tri3(L[k], K[k], K[k + 1], c0, c0, c1, -side - face, 0.1f);
                Tri3(L[k], K[k + 1], L[k + 1], c0, c1, c1, -side - face, 0.1f);
                Tri3(Rr[k], K[k], K[k + 1], c0, c0, c1, side - face, 0.1f);
                Tri3(Rr[k], K[k + 1], Rr[k + 1], c0, c1, c1, side - face, 0.1f);
            }
        }

        /// <summary>A flower head seen from above: n pointed, folded petals of radius r round c (cup lifts their tips) and
        /// a little pointed heart. Petals face up (`up`); they have no underside.</summary>
        public static void Petals(this MeshBuilder b, Vector3 c, float r, int n, Color col, Color? heart = null, float cup = 0.3f, float yaw = 0f, float width = 0.8f)
        {
            float half = Mathf.Pi / n * width;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + yaw;
                Vector3 D(float ang) => new(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var inner = c + D(a) * r * 0.12f;
                var left = c + D(a - half) * r * 0.62f + Vector3.Up * cup * r * 0.45f;
                var right = c + D(a + half) * r * 0.62f + Vector3.Up * cup * r * 0.45f;
                var tip = c + D(a) * r + Vector3.Up * cup * r;
                var n0 = (Vector3.Up + D(a - half) * 0.5f).Normalized(); var n1 = (Vector3.Up + D(a + half) * 0.5f).Normalized();
                Face(b, inner, left, tip, n0, n0, n0, n0, 0f, col, col, col);
                var dk = col.Darkened(0.07f);
                Face(b, inner, tip, right, n1, n1, n1, n1, 0f, dk, dk, dk);
            }
            if (heart is Color hc)
            {
                var apex = c + Vector3.Up * r * 0.34f;
                const int hs = 5;
                for (int j = 0; j < hs; j++)
                {
                    float a0 = Mathf.Tau * j / hs + yaw, a1 = Mathf.Tau * (j + 1) / hs + yaw;
                    var q0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r * 0.27f + Vector3.Up * r * 0.03f;
                    var q1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r * 0.27f + Vector3.Up * r * 0.03f;
                    if (Normal(apex, q0, q1, c - Vector3.Up * r, out var fn)) Face(b, apex, q0, q1, fn, fn, fn, fn, 0f, hc, hc, hc);
                }
            }
        }
    }
}
