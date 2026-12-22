// Procedural geometry: boxes, rounded boxes, ellipsoids, cylinders / cones, capsules and tubes, accumulated into one
// ArrayMesh with vertex colours (one surface per material). Every character, prop, house and tree of the game is built
// with it: there are no imported models.
//
// Conventions: positions are in the builder's current transform (Xf; PushXf nests one); normals are explicit and every
// triangle's winding is fixed from its vertex normals, so shape code never worries about the winding order. UVs are in
// metres divided by UvScale (patterned materials tile per metre).
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public sealed class MeshBuilder
    {
        sealed class Surf
        {
            public readonly List<Vector3> V = new();
            public readonly List<Vector3> N = new();
            public readonly List<Color> C = new();
            public readonly List<Vector2> UV = new();
            public readonly List<int> I = new();
        }

        readonly Dictionary<Material, Surf> surfs = new();
        readonly List<Material> order = new();
        Surf cur;
        Material curMat;
        Transform3D xf = Transform3D.Identity;
        Basis normalBasis = Basis.Identity;
        /// <summary>The current transform (normals use its inverse transpose, so non-uniform scale lights correctly).</summary>
        public Transform3D Xf { get => xf; set { xf = value; normalBasis = value.Basis.Inverse().Transposed(); } }
        public float UvScale = 1f;
        /// <summary>When set, every vertex gets this UV instead of its own (per-part data for a shader: the foliage shader reads
        /// a bush clump's centre from it).</summary>
        public Vector2? UvOverride;

        /// <summary>The chunky look for sculpted shapes (characters, horses): above 1, round shapes are built with about
        /// 1 / Coarse of their segments (grids keep every Coarse-th row and column), so their faces show. Small things
        /// (eyes, buttons) keep theirs. Change it while building to leave a part fine. (2 where shapes are plain: PlainMeshes.cs.)</summary>
        public int Coarse = World.GraphicsFeature.Started.PlainShapes ? 2 : 1;
        /// <summary>0 or more: ToMesh gives every triangle its own vertices and blends its flat normal towards the smooth
        /// ones by this much (0 flat .. 1 smooth), the carved look of Art/Faceted.cs. Below 0: off.</summary>
        public float Facet = -1f;
        /// <summary>--faceted-characters: characters and horses are built chunky and faceted (a trial of the look).</summary>
        public static readonly bool FacetedCharacters = Hearthwick.Core.Args.Has("faceted-characters");
        /// <summary>A builder for a part of a character or a horse: chunky and faceted when FacetedCharacters.</summary>
        public static MeshBuilder Sculpt() => FacetedCharacters ? new MeshBuilder { Coarse = 3, Facet = 0.3f } : new MeshBuilder();

        public MeshBuilder(Material m = null) { Use(m ?? Mat.Toon); }

        int Less(int n, int min) => Coarse > 1 ? Math.Max(min, (n + Coarse - 1) / Coarse) : n;

        public int VertexCount { get { int n = 0; foreach (var s in surfs.Values) n += s.V.Count; return n; } }
        public int TriangleCount { get { int n = 0; foreach (var s in surfs.Values) n += s.I.Count / 3; return n; } }
        public bool IsEmpty => VertexCount == 0;

        public MeshBuilder Use(Material m)
        {
            m ??= Mat.Toon;
            curMat = m;
            if (!surfs.TryGetValue(m, out cur)) { cur = new Surf(); surfs[m] = cur; order.Add(m); }
            return this;
        }

        public Material Current => curMat;

        sealed class XfScope : IDisposable
        {
            readonly MeshBuilder b; readonly Transform3D saved;
            public XfScope(MeshBuilder b, Transform3D local) { this.b = b; saved = b.Xf; b.Xf = b.Xf * local; }
            public void Dispose() => b.Xf = saved;
        }

        /// <summary>Nests a local transform until the returned scope is disposed.</summary>
        public IDisposable PushXf(Transform3D local) => new XfScope(this, local);
        public IDisposable PushXf(Vector3 offset, float yawDeg = 0f) =>
            new XfScope(this, new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yawDeg)), offset));

        // ---- primitives

        public int Vert(Vector3 p, Vector3 n, Color c, Vector2 uv)
        {
            cur.V.Add(Xf * p);
            cur.N.Add((normalBasis * n).Normalized());
            cur.C.Add(c);
            cur.UV.Add(UvOverride ?? uv);
            return cur.V.Count - 1;
        }

        /// <summary>A triangle of vertices already added; the winding is fixed so the face points along the vertex normals.</summary>
        public void Tri(int a, int b, int c)
        {
            var v = cur.V; var n = cur.N;
            var face = (v[b] - v[a]).Cross(v[c] - v[a]);
            var avg = n[a] + n[b] + n[c];
            // Godot's front faces are clockwise seen from the front: the geometric cross product points away from the viewer
            if (face.Dot(avg) > 0f) (b, c) = (c, b);
            cur.I.Add(a); cur.I.Add(b); cur.I.Add(c);
        }

        /// <summary>Replaces the normals of vertices already added (local to the current transform), after Tri fixed the
        /// winding from the true ones: grass blades lit like the ground they stand on.</summary>
        public void SetNormal(int a, Vector3 na, int b, Vector3 nb, int c, Vector3 nc)
        {
            cur.N[a] = (normalBasis * na).Normalized(); cur.N[b] = (normalBasis * nb).Normalized(); cur.N[c] = (normalBasis * nc).Normalized();
        }

        /// <summary>A flat quad p0..p3 (in order around it) facing along normal (computed when zero).</summary>
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c, Vector3 normal = default, Vector2[] uv = null)
        {
            if (normal == Vector3.Zero) normal = (p1 - p0).Cross(p3 - p0).Normalized();
            uv ??= PlanarUv(normal, p0, p1, p2, p3);
            int a = Vert(p0, normal, c, uv[0]), b = Vert(p1, normal, c, uv[1]), d = Vert(p2, normal, c, uv[2]), e = Vert(p3, normal, c, uv[3]);
            Tri(a, b, d); Tri(a, d, e);
        }

        public void Triangle(Vector3 p0, Vector3 p1, Vector3 p2, Color c, Vector3 normal = default)
        {
            if (normal == Vector3.Zero) normal = (p1 - p0).Cross(p2 - p0).Normalized();
            var uv = PlanarUv(normal, p0, p1, p2);
            int a = Vert(p0, normal, c, uv[0]), b = Vert(p1, normal, c, uv[1]), d = Vert(p2, normal, c, uv[2]);
            Tri(a, b, d);
        }

        Vector2[] PlanarUv(Vector3 n, params Vector3[] ps)
        {
            // project on the plane most facing the normal; world-ish metres (local to Xf) / UvScale
            var an = new Vector3(Mathf.Abs(n.X), Mathf.Abs(n.Y), Mathf.Abs(n.Z));
            var r = new Vector2[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                var p = Xf * ps[i];
                Vector2 uv = an.Y >= an.X && an.Y >= an.Z ? new Vector2(p.X, p.Z) : an.X >= an.Z ? new Vector2(p.Z, -p.Y) : new Vector2(p.X, -p.Y);
                r[i] = uv / UvScale;
            }
            return r;
        }

        // ---- shapes

        static readonly Vector3[] FaceN = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };

        /// <summary>An axis-aligned box (in the current transform), flat shaded.</summary>
        public void Box(Vector3 center, Vector3 size, Color c, bool bottom = true, bool top = true)
        {
            var h = size * 0.5f;
            foreach (var n in FaceN)
            {
                if (!bottom && n == Vector3.Down) continue;
                if (!top && n == Vector3.Up) continue;
                // two in-plane axes
                Vector3 u = Mathf.Abs(n.Y) > 0.5f ? Vector3.Right : Vector3.Up;
                Vector3 w = n.Cross(u);
                Vector3 fc = center + n * h.Abs().Dot(n.Abs());
                Vector3 hu = u * h.Abs().Dot(u.Abs()), hw = w * h.Abs().Dot(w.Abs());
                Quad(fc - hu - hw, fc + hu - hw, fc + hu + hw, fc - hu + hw, c, n);
            }
        }

        /// <summary>A box between two points (a beam): its length along a->b, thickness w (x) and h (y-ish).</summary>
        public void Beam(Vector3 a, Vector3 b, float w, float h, Color c)
        {
            var dir = b - a;
            float len = dir.Length();
            if (len < 1e-4f) return;
            var z = dir / len;
            var up = Mathf.Abs(z.Y) > 0.95f ? Vector3.Forward : Vector3.Up;
            var x = up.Cross(z).Normalized();
            var y = z.Cross(x);
            using (PushXf(new Transform3D(new Basis(x, y, z), (a + b) * 0.5f)))
                Box(Vector3.Zero, new Vector3(w, h, len), c);
        }

        /// <summary>A beam with rounded edges (the pudgy timbers of houses); it reaches w / 4 past each end, so beams meeting
        /// at an angle close their joint.</summary>
        public void RoundBeam(Vector3 a, Vector3 b, float w, float h, Color c, float radius)
        {
            var dir = b - a;
            float len = dir.Length();
            if (len < 1e-4f) return;
            var z = dir / len;
            var up = Mathf.Abs(z.Y) > 0.95f ? Vector3.Forward : Vector3.Up;
            var x = up.Cross(z).Normalized();
            var y = z.Cross(x);
            using (PushXf(new Transform3D(new Basis(x, y, z), (a + b) * 0.5f)))
                RoundBox(Vector3.Zero, new Vector3(w, h, len + w * 0.5f), radius, c, 2);
        }

        /// <summary>A box with rounded edges and smooth corners (toy-like); radius clamped to the half size.</summary>
        public void RoundBox(Vector3 center, Vector3 size, float radius, Color c, int seg = 3)
        {
            var h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.X, Mathf.Min(h.Y, h.Z)) * 0.999f);
            if (radius < 0.002f) { Box(center, size, c); return; }
            if (Coarse > 1) seg = 1;
            var inner = h - Vector3.One * radius;
            // samples along an axis of half extent e: the rounded part, then the flat part
            float[] Axis(float e, float ie)
            {
                var l = new List<float>();
                for (int i = 0; i <= seg; i++) l.Add(-ie - radius * Mathf.Cos(Mathf.Pi * 0.5f * i / seg));
                for (int i = 0; i <= seg; i++) l.Add(ie + radius * Mathf.Sin(Mathf.Pi * 0.5f * i / seg));
                return l.ToArray();
            }
            var ax = new[] { Axis(h.X, inner.X), Axis(h.Y, inner.Y), Axis(h.Z, inner.Z) };
            for (int f = 0; f < 6; f++)
            {
                int k = f / 2; float sgn = f % 2 == 0 ? 1 : -1;
                int i0 = (k + 1) % 3, i1 = (k + 2) % 3;
                var A = ax[i0]; var B = ax[i1];
                int baseIdx = -1;
                for (int a = 0; a < A.Length; a++)
                    for (int b = 0; b < B.Length; b++)
                    {
                        var q = new float[3];
                        q[k] = sgn * h[k]; q[i0] = A[a]; q[i1] = B[b];
                        var qv = new Vector3(q[0], q[1], q[2]);
                        var cl = new Vector3(Mathf.Clamp(qv.X, -inner.X, inner.X), Mathf.Clamp(qv.Y, -inner.Y, inner.Y), Mathf.Clamp(qv.Z, -inner.Z, inner.Z));
                        var d = qv - cl;
                        var n = d.LengthSquared() > 1e-10f ? d.Normalized() : FaceN[f];
                        var p = cl + n * radius;
                        int vi = Vert(center + p, n, c, PlanarUv(n, center + p)[0]);
                        if (baseIdx < 0) baseIdx = vi;
                    }
                int nb = B.Length;
                for (int a = 0; a < A.Length - 1; a++)
                    for (int b = 0; b < nb - 1; b++)
                    {
                        int v0 = baseIdx + a * nb + b, v1 = v0 + 1, v2 = v0 + nb, v3 = v2 + 1;
                        Tri(v0, v1, v3); Tri(v0, v3, v2);
                    }
            }
        }

        /// <summary>An ellipsoid (sphere when the radii are equal), smooth shaded. cut: drop the part below this fraction of
        /// the height (-1 none .. 1), e.g. 0 for a dome.</summary>
        public void Ellipsoid(Vector3 center, Vector3 radii, Color c, int lat = 10, int lon = 16, float cut = -1f)
        {
            if (Coarse > 1 && Mathf.Max(radii.X, Mathf.Max(radii.Y, radii.Z)) > 0.035f) { lat = Less(lat, 3); lon = Less(lon, 5); }
            float thetaMax = Mathf.Acos(Mathf.Clamp(cut, -1f, 1f)); // from the top: 0..pi
            int baseIdx = cur.V.Count;
            for (int i = 0; i <= lat; i++)
            {
                float t = thetaMax * i / lat;
                float y = Mathf.Cos(t), r = Mathf.Sin(t);
                for (int j = 0; j <= lon; j++)
                {
                    float p = Mathf.Tau * j / lon;
                    var unit = new Vector3(r * Mathf.Cos(p), y, r * Mathf.Sin(p));
                    var pos = center + unit * radii;
                    var n = new Vector3(unit.X / radii.X, unit.Y / radii.Y, unit.Z / radii.Z).Normalized();
                    Vert(pos, n, c, new Vector2((float)j / lon, (float)i / lat));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int v0 = baseIdx + i * (lon + 1) + j, v1 = v0 + 1, v2 = v0 + lon + 1, v3 = v2 + 1;
                    if (i > 0) Tri(v0, v1, v3);
                    Tri(v0, v3, v2);
                }
            if (cut > -1f)
            {
                // cap the cut
                float t = thetaMax;
                float y = Mathf.Cos(t), r = Mathf.Sin(t);
                int cIdx = Vert(center + new Vector3(0, y * radii.Y, 0), Vector3.Down, c, Vector2.Zero);
                int ring = cur.V.Count;
                for (int j = 0; j <= lon; j++)
                {
                    float p = Mathf.Tau * j / lon;
                    Vert(center + new Vector3(r * Mathf.Cos(p) * radii.X, y * radii.Y, r * Mathf.Sin(p) * radii.Z), Vector3.Down, c, Vector2.Zero);
                }
                for (int j = 0; j < lon; j++) Tri(cIdx, ring + j, ring + j + 1);
            }
        }

        public void Sphere(Vector3 center, float r, Color c, int lat = 10, int lon = 16) => Ellipsoid(center, new Vector3(r, r, r), c, lat, lon);

        /// <summary>A cylinder / cone frustum from a (radius ra) to b (radius rb), smooth sides, optional caps.</summary>
        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, Color c, int seg = 12, bool capA = true, bool capB = true, bool smooth = true)
        {
            var axis = b - a;
            float len = axis.Length();
            if (len < 1e-5f) return;
            if (Mathf.Max(ra, rb) > 0.025f) seg = Less(seg, 5);
            var z = axis / len;
            var x = (Mathf.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(z).Normalized();
            var y = z.Cross(x);
            float slope = (ra - rb) / len;
            if (smooth)
            {
                int baseIdx = cur.V.Count;
                for (int j = 0; j <= seg; j++)
                {
                    float p = Mathf.Tau * j / seg;
                    var dir = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    var n = (dir + z * slope).Normalized();
                    Vert(a + dir * ra, n, c, new Vector2((float)j / seg, 0));
                    Vert(b + dir * rb, n, c, new Vector2((float)j / seg, 1));
                }
                for (int j = 0; j < seg; j++)
                {
                    // (a zero radius makes one of the two triangles degenerate: harmless)
                    int v0 = baseIdx + j * 2, v1 = v0 + 1, v2 = v0 + 2, v3 = v0 + 3;
                    Tri(v0, v2, v3);
                    Tri(v0, v3, v1);
                }
            }
            else
            {
                for (int j = 0; j < seg; j++)
                {
                    float p0 = Mathf.Tau * j / seg, p1 = Mathf.Tau * (j + 1) / seg;
                    var d0 = x * Mathf.Cos(p0) + y * Mathf.Sin(p0);
                    var d1 = x * Mathf.Cos(p1) + y * Mathf.Sin(p1);
                    var n = ((d0 + d1).Normalized() + z * slope).Normalized();
                    if (rb > 0 && ra > 0) Quad(a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, c, n);
                    else if (rb <= 0) Triangle(a + d0 * ra, a + d1 * ra, b, c, n);
                    else Triangle(a + d0 * ra, a + d1 * ra, b + d1 * rb, c, n);
                }
            }
            if (capA && ra > 0) Disc(a, -z, x, y, ra, c, seg);
            if (capB && rb > 0) Disc(b, z, x, y, rb, c, seg);
        }

        void Disc(Vector3 center, Vector3 n, Vector3 x, Vector3 y, float r, Color c, int seg)
        {
            int ci = Vert(center, n, c, new Vector2(0.5f, 0.5f));
            int ring = cur.V.Count;
            for (int j = 0; j <= seg; j++)
            {
                float p = Mathf.Tau * j / seg;
                Vert(center + (x * Mathf.Cos(p) + y * Mathf.Sin(p)) * r, n, c, new Vector2(0.5f + 0.5f * Mathf.Cos(p), 0.5f + 0.5f * Mathf.Sin(p)));
            }
            for (int j = 0; j < seg; j++) Tri(ci, ring + j, ring + j + 1);
        }

        /// <summary>A capsule from a to b with radius r (a cylinder with two spheres).</summary>
        public void Capsule(Vector3 a, Vector3 b, float r, Color c, int seg = 12)
        {
            Cylinder(a, b, r, r, c, seg, false, false);
            Sphere(a, r, c, Math.Max(4, seg / 2), seg);
            Sphere(b, r, c, Math.Max(4, seg / 2), seg);
        }

        /// <summary>A tube along a path (smiles, handles, rope).</summary>
        public void Tube(IList<Vector3> path, float r, Color c, int seg = 6, bool caps = true)
        {
            if (path.Count < 2) return;
            if (r > 0.015f) seg = Less(seg, 4);
            int baseIdx = cur.V.Count;
            for (int i = 0; i < path.Count; i++)
            {
                var t = (i == 0 ? path[1] - path[0] : i == path.Count - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1]).Normalized();
                var x = (Mathf.Abs(t.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(t).Normalized();
                var y = t.Cross(x);
                for (int j = 0; j <= seg; j++)
                {
                    float p = Mathf.Tau * j / seg;
                    var d = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    Vert(path[i] + d * r, d, c, new Vector2((float)j / seg, (float)i / (path.Count - 1)));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    int v0 = baseIdx + i * (seg + 1) + j, v1 = v0 + 1, v2 = v0 + seg + 1, v3 = v2 + 1;
                    Tri(v0, v1, v3); Tri(v0, v3, v2);
                }
            if (caps)
            {
                Sphere(path[0], r, c, 4, seg);
                Sphere(path[path.Count - 1], r, c, 4, seg);
            }
        }

        // ---- parametric surfaces (sculpted shapes: heads, hair, torsos, skirts, shoes)

        /// <summary>A smooth surface through a grid of points p[row, col] (in the current transform). Normals come from the
        /// grid itself (area weighted), shared across the u seam when wrapU (the last column joins the first) and across
        /// collapsed rows (poles, pointed tips), and face away from inside(row, col) (default: the centroid), so a grid can
        /// be written in any orientation. colorAt overrides c per vertex. doubleSided adds back faces (backColorAt, default
        /// c darkened) for open sheets such as skirts and capes; they never z-fight since only one side faces the camera.
        /// UVs are arc lengths in metres / UvScale.</summary>
        public void Grid(Vector3[,] p, Color c, bool wrapU = false, Func<int, int, Color> colorAt = null, Func<int, int, Vector3> inside = null,
            bool doubleSided = false, Func<int, int, Color> backColorAt = null)
        {
            int R = p.GetLength(0), C = p.GetLength(1);
            if (R < 2 || C < 2) return;
            if (Coarse > 1 && (R > 8 || C > 7))
            {
                // the chunky look: every Coarse-th row and column (the ends stay; short grids keep their rows, they are the shape)
                static List<int> Pick(int n, int step, bool wrap, int min)
                {
                    step = Math.Max(1, Math.Min(step, n / min));
                    var l = new List<int>();
                    for (int i = 0; i < n; i += step) l.Add(i);
                    if (!wrap && l[^1] != n - 1) { if (n - 1 - l[^1] < (step + 1) / 2 && l.Count > 1) l[^1] = n - 1; else l.Add(n - 1); }
                    return l;
                }
                var pickR = Pick(R, R > 12 ? Coarse : R > 8 ? 2 : 1, false, 3);
                var pickC = Pick(C, C > 7 ? Coarse : 1, wrapU, wrapU ? 5 : 3);
                if (pickR.Count < R || pickC.Count < C)
                {
                    var q = new Vector3[pickR.Count, pickC.Count];
                    for (int i = 0; i < pickR.Count; i++)
                        for (int j = 0; j < pickC.Count; j++) q[i, j] = p[pickR[i], pickC[j]];
                    int keep = Coarse;
                    Coarse = 1;
                    Grid(q, c, wrapU, colorAt == null ? null : (i, j) => colorAt(pickR[i], pickC[j]), inside == null ? null : (i, j) => inside(pickR[i], pickC[j]),
                        doubleSided, backColorAt == null ? null : (i, j) => backColorAt(pickR[i], pickC[j]));
                    Coarse = keep;
                    return;
                }
            }
            int cq = wrapU ? C : C - 1;
            var acc = new Vector3[R, C];
            for (int i = 0; i < R - 1; i++)
                for (int j = 0; j < cq; j++)
                {
                    int j1 = (j + 1) % C;
                    var qn = (p[i + 1, j1] - p[i, j]).Cross(p[i + 1, j] - p[i, j1]);
                    acc[i, j] += qn; acc[i, j1] += qn; acc[i + 1, j] += qn; acc[i + 1, j1] += qn;
                }
            // collapsed rows (poles): one shared normal
            for (int i = 0; i < R; i++)
            {
                bool collapsed = true;
                for (int j = 1; j < C && collapsed; j++) collapsed = p[i, j].DistanceSquaredTo(p[i, 0]) < 1e-12f;
                if (!collapsed) continue;
                var sum = Vector3.Zero;
                for (int j = 0; j < C; j++) sum += acc[i, j];
                for (int j = 0; j < C; j++) acc[i, j] = sum;
            }
            // orientation: away from the inside
            Vector3 centroid = Vector3.Zero;
            if (inside == null) { foreach (var q in p) centroid += q; centroid /= R * C; }
            double score = 0;
            for (int i = 0; i < R; i++)
                for (int j = 0; j < C; j++)
                {
                    var n = acc[i, j];
                    float l = n.Length();
                    if (l < 1e-12f) continue;
                    score += (n / l).Dot(p[i, j] - (inside?.Invoke(i, j) ?? centroid));
                }
            float sgn = score < 0 ? -1f : 1f;
            // arc-length UVs
            var uv = new Vector2[R, C + 1];
            for (int i = 0; i < R; i++)
            {
                float u = 0;
                for (int j = 0; j <= C; j++)
                {
                    if (j > 0) u += p[i, j % C].DistanceTo(p[i, j - 1]);
                    uv[i, j].X = u / UvScale;
                }
            }
            for (int j = 0; j <= C; j++)
            {
                float v = 0;
                for (int i = 0; i < R; i++)
                {
                    if (i > 0) v += p[i, j % C].DistanceTo(p[i - 1, j % C]);
                    uv[i, j].Y = v / UvScale;
                }
            }
            int cols = wrapU ? C + 1 : C;
            for (int side = 0; side < (doubleSided ? 2 : 1); side++)
            {
                float s = side == 0 ? sgn : -sgn;
                int baseIdx = cur.V.Count;
                for (int i = 0; i < R; i++)
                    for (int jj = 0; jj < cols; jj++)
                    {
                        int j = jj % C;
                        var n = acc[i, j];
                        n = n.LengthSquared() > 1e-20f ? n.Normalized() * s : ((p[i, j] - centroid).Normalized() * s);
                        var col = side == 0 ? (colorAt?.Invoke(i, j) ?? c) : (backColorAt?.Invoke(i, j) ?? (colorAt?.Invoke(i, j) ?? c).Darkened(0.25f));
                        Vert(p[i, j], n, col, uv[i, jj]);
                    }
                for (int i = 0; i < R - 1; i++)
                    for (int j = 0; j < cols - 1; j++)
                    {
                        int v0 = baseIdx + i * cols + j, v1 = v0 + 1, v2 = v0 + cols, v3 = v2 + 1;
                        Vector3 a = p[i, j % C], b1 = p[i, (j + 1) % C], d = p[i + 1, j % C], e = p[i + 1, (j + 1) % C];
                        if ((b1 - a).Cross(e - a).LengthSquared() > 1e-16f) Tri(v0, v1, v3);
                        if ((e - a).Cross(d - a).LengthSquared() > 1e-16f) Tri(v0, v3, v2);
                    }
            }
        }

        static float SPow(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);

        /// <summary>A tube swept along a path, its section a superellipse (exponent n: 2 round, higher squarer) of half width
        /// w[i] across and half depth d[i] along `up` (the section turns to face up[i] when given, e.g. away from a head, so
        /// flat hair locks lie on it). A zero size closes the tube to a point (pointed tips); open ends get round caps.</summary>
        public void Sweep(IList<Vector3> path, IList<float> w, IList<float> d, Color c, int seg = 10, IList<Vector3> up = null, float n = 2f,
            bool roundCaps = true, Func<int, int, Color> colorAt = null)
        {
            int m = path.Count;
            if (m < 2) return;
            var tan = new Vector3[m];
            for (int i = 0; i < m; i++)
            {
                var t = i == 0 ? path[1] - path[0] : i == m - 1 ? path[m - 1] - path[m - 2] : path[i + 1] - path[i - 1];
                tan[i] = t.LengthSquared() > 1e-14f ? t.Normalized() : (i > 0 ? tan[i - 1] : Vector3.Down);
            }
            var side = new Vector3[m];
            var upv = new Vector3[m];
            Vector3 prevUp = Mathf.Abs(tan[0].Y) > 0.9f ? Vector3.Forward : Vector3.Up;
            for (int i = 0; i < m; i++)
            {
                Vector3 hint = up != null ? up[Math.Min(i, up.Count - 1)] : prevUp;
                var sd = tan[i].Cross(hint);
                if (sd.LengthSquared() < 1e-10f) sd = tan[i].Cross(prevUp.Cross(tan[i]).LengthSquared() > 1e-10f ? prevUp : Vector3.Right);
                sd = sd.Normalized();
                side[i] = sd;
                upv[i] = sd.Cross(tan[i]).Normalized();
                prevUp = upv[i];
            }
            // rings: caps (domes) where the ends are open
            var ringC = new List<Vector3>(); var ringS = new List<Vector3>(); var ringU = new List<Vector3>();
            var ringW = new List<float>(); var ringD = new List<float>(); var ringI = new List<int>();
            void Ring(Vector3 ctr, int i, float ww, float dd) { ringC.Add(ctr); ringS.Add(side[i]); ringU.Add(upv[i]); ringW.Add(ww); ringD.Add(dd); ringI.Add(i); }
            const int capN = 4;
            bool cap0 = roundCaps && (w[0] > 1e-5f || d[0] > 1e-5f), cap1 = roundCaps && (w[m - 1] > 1e-5f || d[m - 1] > 1e-5f);
            if (cap0)
            {
                float len = Mathf.Min(w[0], d[0]);
                for (int k = capN; k >= 1; k--)
                {
                    float be = Mathf.Pi * 0.5f * k / capN;
                    Ring(path[0] - tan[0] * len * Mathf.Sin(be), 0, w[0] * Mathf.Cos(be), d[0] * Mathf.Cos(be));
                }
            }
            for (int i = 0; i < m; i++) Ring(path[i], i, w[i], d[i]);
            if (cap1)
            {
                float len = Mathf.Min(w[m - 1], d[m - 1]);
                for (int k = 1; k <= capN; k++)
                {
                    float be = Mathf.Pi * 0.5f * k / capN;
                    Ring(path[m - 1] + tan[m - 1] * len * Mathf.Sin(be), m - 1, w[m - 1] * Mathf.Cos(be), d[m - 1] * Mathf.Cos(be));
                }
            }
            int R = ringC.Count;
            var g = new Vector3[R, seg];
            for (int r = 0; r < R; r++)
                for (int j = 0; j < seg; j++)
                {
                    float a = Mathf.Tau * j / seg;
                    g[r, j] = ringC[r] + ringS[r] * ringW[r] * SPow(Mathf.Cos(a), 2f / n) + ringU[r] * ringD[r] * SPow(Mathf.Sin(a), 2f / n);
                }
            Grid(g, c, wrapU: true, colorAt: colorAt == null ? null : (r, j) => colorAt(ringI[r], j), inside: (r, j) => ringC[r]);
        }

        /// <summary>A surface of revolution around the vertical through centre: profile points (radius, height), from top to
        /// bottom or bottom to top; a zero radius closes it. sz squashes it in z; ripple(angle) scales the radius (pleats).</summary>
        public void Lathe(Vector3 centre, IList<Vector2> profile, Color c, int seg = 24, float sz = 1f, Func<float, float, float> ripple = null,
            Func<int, int, Color> colorAt = null, bool doubleSided = false, Func<int, int, Color> backColorAt = null)
        {
            int R = profile.Count;
            var g = new Vector3[R, seg];
            for (int i = 0; i < R; i++)
                for (int j = 0; j < seg; j++)
                {
                    float a = Mathf.Tau * j / seg;
                    float r = profile[i].X * (ripple?.Invoke(a, i / (float)Math.Max(1, R - 1)) ?? 1f);
                    g[i, j] = centre + new Vector3(r * Mathf.Sin(a), profile[i].Y, -r * Mathf.Cos(a) * sz);
                }
            Grid(g, c, wrapU: true, colorAt: colorAt, inside: (i, j) => centre + new Vector3(0, profile[i].Y, 0), doubleSided: doubleSided, backColorAt: backColorAt);
        }

        /// <summary>A closed blob: the unit direction d (y up) is pushed out to radius(d) from the centre (sculpted spheres:
        /// superellipsoids, buns, hands). colorAt(d) colours it.</summary>
        public void Blob(Vector3 centre, Func<Vector3, float> radius, Color c, int lat = 12, int lon = 20, Func<Vector3, Color> colorAt = null)
        {
            var g = new Vector3[lat + 1, lon];
            var dirs = new Vector3[lat + 1, lon];
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.Pi * i / lat;
                for (int j = 0; j < lon; j++)
                {
                    float ph = Mathf.Tau * j / lon;
                    var dir = new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(ph));
                    dirs[i, j] = dir;
                    g[i, j] = centre + dir * radius(dir);
                }
            }
            Grid(g, c, wrapU: true, colorAt: colorAt == null ? null : (i, j) => colorAt(dirs[i, j]), inside: (i, j) => centre);
        }

        /// <summary>A superellipsoid (a rounded box when the exponents are high, an ellipsoid at 2): radii, horizontal
        /// exponent e and vertical exponent m.</summary>
        public void SuperEllipsoid(Vector3 centre, Vector3 radii, float e, float m, Color c, int lat = 14, int lon = 24, Func<Vector3, Color> colorAt = null)
        {
            Blob(centre, d =>
            {
                float h = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.X) / radii.X, e) + Mathf.Pow(Mathf.Abs(d.Z) / radii.Z, e), m / e) + Mathf.Pow(Mathf.Abs(d.Y) / radii.Y, m);
                return Mathf.Pow(h, -1f / m);
            }, c, lat, lon, colorAt);
        }

        /// <summary>Points along a cubic Bezier curve (n segments, n + 1 points).</summary>
        public static List<Vector3> Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int n)
        {
            var l = new List<Vector3>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1 - t;
                l.Add(p0 * (u * u * u) + p1 * (3 * u * u * t) + p2 * (3 * u * t * t) + p3 * (t * t * t));
            }
            return l;
        }

        // ---- output

        /// <summary>For a mesh bent by a Skeleton3D: the two bones a point follows, and how much of it the first has (the
        /// rest is the second's). Null: no bones.</summary>
        public Func<Vector3, (int A, int B, float W)> Bind;

        void AddBones(Godot.Collections.Array arrays, Vector3[] v)
        {
            if (Bind == null) return;
            var bones = new int[v.Length * 4];
            var weights = new float[v.Length * 4];
            for (int i = 0; i < v.Length; i++)
            {
                var (a, b, w) = Bind(v[i]);
                bones[i * 4] = a; bones[i * 4 + 1] = b;
                weights[i * 4] = w; weights[i * 4 + 1] = 1f - w;
            }
            arrays[(int)Mesh.ArrayType.Bones] = bones;
            arrays[(int)Mesh.ArrayType.Weights] = weights;
        }

        public ArrayMesh ToMesh(ArrayMesh into = null)
        {
            var mesh = into ?? new ArrayMesh();
            if (into != null) mesh.ClearSurfaces();
            foreach (var m in order)
            {
                var s = surfs[m];
                if (s.I.Count == 0) continue;
                var arrays = new Godot.Collections.Array();
                arrays.Resize((int)Mesh.ArrayType.Max);
                if (Facet >= 0f)
                {
                    // every triangle its own corners, its flat normal blended towards the smooth ones
                    int n = s.I.Count;
                    var fv = new Vector3[n]; var fn = new Vector3[n]; var fc = new Color[n]; var fu = new Vector2[n]; var fi = new int[n];
                    for (int k = 0; k < n; k += 3)
                    {
                        int i0 = s.I[k], i1 = s.I[k + 1], i2 = s.I[k + 2];
                        var flat = (s.V[i1] - s.V[i0]).Cross(s.V[i2] - s.V[i0]);
                        var avg = s.N[i0] + s.N[i1] + s.N[i2];
                        flat = flat.LengthSquared() > 1e-18f ? flat.Normalized() : avg.Normalized();
                        if (flat.Dot(avg) < 0) flat = -flat;
                        for (int e = 0; e < 3; e++)
                        {
                            int src = s.I[k + e];
                            fv[k + e] = s.V[src]; fc[k + e] = s.C[src]; fu[k + e] = s.UV[src]; fi[k + e] = k + e;
                            fn[k + e] = flat.Lerp(s.N[src], Facet).Normalized();
                        }
                    }
                    arrays[(int)Mesh.ArrayType.Vertex] = fv; arrays[(int)Mesh.ArrayType.Normal] = fn; arrays[(int)Mesh.ArrayType.Color] = fc;
                    arrays[(int)Mesh.ArrayType.TexUV] = fu; arrays[(int)Mesh.ArrayType.Index] = fi;
                    AddBones(arrays, fv);
                    PlainMeshes.AddSurface(mesh, arrays, Bind == null && into == null ? PlainMeshes.Lods(arrays, fv, fn, fc, fu, fi) : null);
                    mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, m);
                    continue;
                }
                Vector3[] sv = s.V.ToArray(), sn = s.N.ToArray();
                var sc = s.C.ToArray(); var su = s.UV.ToArray(); var si = s.I.ToArray();
                arrays[(int)Mesh.ArrayType.Vertex] = sv;
                arrays[(int)Mesh.ArrayType.Normal] = sn;
                arrays[(int)Mesh.ArrayType.Color] = sc;
                arrays[(int)Mesh.ArrayType.TexUV] = su;
                arrays[(int)Mesh.ArrayType.Index] = si;
                AddBones(arrays, sv);
                // (not for one that is bent by bones or made again and again)
                PlainMeshes.AddSurface(mesh, arrays, Bind == null && into == null ? PlainMeshes.Lods(arrays, sv, sn, sc, su, si) : null);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, m);
            }
            return mesh;
        }

        public MeshInstance3D ToInstance(string name = null, bool shadows = true)
        {
            var mi = new MeshInstance3D { Mesh = ToMesh(), Name = name ?? "Mesh" };
            mi.CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            return mi;
        }

        /// <summary>Paints what is built so far over: every vertex's colour from its place, the way it faces and the one it has
        /// (weathered stone, darker at the foot). What is on the materials `but` keeps its own.</summary>
        public void Recolour(Func<Vector3, Vector3, Color, Color> paint, params Material[] but)
        {
            foreach (var m in order)
            {
                if (Array.IndexOf(but, m) >= 0) continue;
                var s = surfs[m];
                for (int i = 0; i < s.C.Count; i++) s.C[i] = paint(s.V[i], s.N[i], s.C[i]);
            }
        }

        /// <summary>Every triangle built so far: its material, its corners, the way it faces times twice its area (what grows
        /// on a shape is put there by it).</summary>
        public IEnumerable<(Material Mat, Vector3 A, Vector3 B, Vector3 C, Vector3 Out)> Triangles()
        {
            foreach (var m in order)
            {
                var s = surfs[m];
                for (int i = 0; i + 2 < s.I.Count; i += 3)
                {
                    Vector3 a = s.V[s.I[i]], b = s.V[s.I[i + 1]], c = s.V[s.I[i + 2]];
                    yield return (m, a, b, c, (c - a).Cross(b - a));
                }
            }
        }

        /// <summary>What is built so far as MeshClusters takes it, without making a mesh of it (any thread).</summary>
        public List<MeshClusters.Surface> Surfaces()
        {
            var res = new List<MeshClusters.Surface>();
            foreach (var m in order)
            {
                var s = surfs[m];
                if (s.I.Count > 0) res.Add(new MeshClusters.Surface { Mat = m, V = s.V.ToArray(), N = s.N.ToArray(), C = s.C.ToArray(), UV = s.UV.ToArray(), I = s.I.ToArray() });
            }
            return res;
        }

        /// <summary>All triangles as a flat face list (a ConcavePolygonShape3D's faces).</summary>
        public Vector3[] Faces()
        {
            var f = new List<Vector3>();
            foreach (var m in order)
            {
                var s = surfs[m];
                foreach (int i in s.I) f.Add(s.V[i]);
            }
            return f.ToArray();
        }
    }
}
