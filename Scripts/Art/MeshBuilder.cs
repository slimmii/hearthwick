// Procedural geometry: boxes, rounded boxes, ellipsoids, cylinders / cones, capsules and tubes, accumulated into one
// ArrayMesh with vertex colours (one surface per material). Every character, prop, house and tree of the game is built
// with it: there are no imported models.
//
// Conventions: positions are in the builder's current transform (Xf; PushXf nests one); normals are explicit and every
// triangle's winding is fixed from its vertex normals, so shape code never worries about the winding order. UVs are in
// metres divided by UvScale (patterned materials tile per metre).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.Art
{
    public sealed partial class MeshBuilder
    {
        sealed class Surf
        {
            public readonly List<Vector3> V = new();
            public readonly List<Vector3> N = new();
            public readonly List<Color> C = new();
            public readonly List<Vector2> UV = new();
            public readonly List<int> I = new();
            /// <summary>Which bones its first so many vertices go along with (Skin).</summary>
            public List<Bones> B;
            /// <summary>Which line of code drew each triangle (FaceTrace; null but when somebody looks for it).</summary>
            public List<int> T;

            /// <summary>What its lists have room for, in bytes.</summary>
            public long Room => V.Capacity * 12L + N.Capacity * 12L + C.Capacity * 16L + UV.Capacity * 8L + I.Capacity * 4L;
        }

        // Lists to build in that have been built in before (Lent, Release): a list that grows to a furnished floor's 15 MB leaves
        // as much again behind on its way there, and the next house needs one just like it.
        static readonly System.Collections.Concurrent.ConcurrentBag<Surf> stock = new();
        static long stocked;
        static readonly long MostStocked = PlainMeshes.Unseen ? 4L << 20 : 96L << 20;
        readonly bool lent;

        /// <summary>A builder that builds in lists others have used, for what is made in play again and again. Whoever has all they want of it
        /// Releases it; nobody may count on what it built after that but for what PrepareAll made of it.</summary>
        public static MeshBuilder Lent(Material mat = null) => new(mat, true);

        /// <summary>Gives a Lent builder's lists back (any thread): it is empty from here on, but for what PrepareAll made of it.</summary>
        public void Release()
        {
            if (!lent || traced) return;
            if (prepared != null || ahead != null) (leftV, leftT) = (VertexCount, TriangleCount);
            foreach (var s in surfs.Values)
            {
                long room = s.Room;
                if (System.Threading.Volatile.Read(ref stocked) + room > MostStocked) continue;
                s.V.Clear(); s.N.Clear(); s.C.Clear(); s.UV.Clear(); s.I.Clear();
                s.B = null;
                System.Threading.Interlocked.Add(ref stocked, room);
                stock.Add(s);
            }
            surfs.Clear(); order.Clear();
            cur = null;
        }

        Surf NewSurf()
        {
            if (!lent || !stock.TryTake(out var s)) return new Surf();
            System.Threading.Interlocked.Add(ref stocked, -s.Room);
            return s;
        }

        /// <summary>The bones a vertex goes along with, and how much with each (they come to 1).</summary>
        public struct Bones
        {
            public int A, B, C, D;
            public float Wa, Wb, Wc, Wd;
            public static Bones One(int bone) => new() { A = bone, Wa = 1f };
            /// <summary>The four that count most of these weights, a weight a bone.</summary>
            public static Bones Of(ReadOnlySpan<float> w)
            {
                var r = new Bones();
                for (int i = 0; i < w.Length; i++)
                {
                    float v = w[i];
                    if (v <= r.Wd) continue;
                    if (v > r.Wa) { (r.D, r.Wd, r.C, r.Wc, r.B, r.Wb, r.A, r.Wa) = (r.C, r.Wc, r.B, r.Wb, r.A, r.Wa, i, v); }
                    else if (v > r.Wb) { (r.D, r.Wd, r.C, r.Wc, r.B, r.Wb) = (r.C, r.Wc, r.B, r.Wb, i, v); }
                    else if (v > r.Wc) { (r.D, r.Wd, r.C, r.Wc) = (r.C, r.Wc, i, v); }
                    else { r.D = i; r.Wd = v; }
                }
                float sum = r.Wa + r.Wb + r.Wc + r.Wd;
                if (sum <= 0f) return One(0);
                r.Wa /= sum; r.Wb /= sum; r.Wc /= sum; r.Wd /= sum;
                return r;
            }
        }

        readonly Dictionary<Material, Surf> surfs = new();
        readonly List<Material> order = new();
        Surf cur;
        readonly bool traced = FaceTrace.On && FaceTrace.Wanted();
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

        /// <summary>What the parts to come are made of (Art/Finish.cs); Auto: what their colour is of in the palette. Only the toon
        /// materials show it.</summary>
        public Finish Finish = Finish.Auto;
        /// <summary>How coarse the grain of a toon material is: this many times the usual (what is as large as a hill shows the
        /// repeats of a grain made for a house).</summary>
        public float Grain = 1f;
        /// <summary>Colours that are of something here, whatever they are elsewhere, with their shades (a character's skin).</summary>
        public List<(Color C, Finish F)> Finishes;
        /// <summary>How wide (metres, at most) the edges of boxes and the rims of cylinders are bevelled, so they catch the light; 0
        /// leaves them sharp. The corners are the same ones: it costs triangles, no vertices.</summary>
        public float Bevel = World.GraphicsFeature.Started.PlainShapes ? 0f : Edge;
        public const float Edge = 0.022f;
        /// <summary>How strongly the creases are shaded when the mesh is made (Art/Occlusion.cs), and the height of the ground it
        /// stands on, if it does.</summary>
        public float Shade = 1f, Ground = float.NaN;

        public MeshBuilder(Material m = null) : this(m, false) { }
        MeshBuilder(Material m, bool lent) { this.lent = lent; Use(m ?? Mat.Toon); }

        int Less(int n, int min) => Coarse > 1 ? Math.Max(min, (n + Coarse - 1) / Coarse) : n;

        /// <summary>What was in it when it was Released with its mesh still to come.</summary>
        int leftV, leftT;
        public int VertexCount { get { int n = leftV; foreach (var s in surfs.Values) n += s.V.Count; return n; } }
        public int TriangleCount { get { int n = leftT; foreach (var s in surfs.Values) n += s.I.Count / 3; return n; } }
        public bool IsEmpty => VertexCount == 0;
        /// <summary>How far before z = 0 what is built so far comes at height y (its foremost point near the middle).</summary>
        public float FrontAt(float y, float within = 0.02f, float wide = 0.05f)
        {
            float z = 0f;
            foreach (var s in surfs.Values) foreach (var v in s.V) if (Mathf.Abs(v.Y - y) < within && Mathf.Abs(v.X) < wide) z = Mathf.Max(z, -v.Z);
            return z;
        }

        public MeshBuilder Use(Material m)
        {
            m ??= Mat.Toon;
            if (Dark && Mat.Shines(m)) m = Mat.Toon;
            curMat = m;
            (toon, plain) = Mat.Kind(m);
            if (!surfs.TryGetValue(m, out cur)) { cur = NewSurf(); if (traced) cur.T = new(); surfs[m] = cur; order.Add(m); }
            return this;
        }

        public Material Current => curMat;

        /// <summary>What is built now is out: what would shine (Mat.Shines) is of the ordinary material.</summary>
        public bool Dark { get; set; }

        /// <summary>Builds a tongue of flame, `tall` metres from its foot up (0: a coal, which only breathes), of the material that moves
        /// (Mat.Fire). flat: it lies on something and keeps to it. In what is Dark there is none.</summary>
        public void Flames(Vector3 foot, float tall, float beat, Action build, bool flat = false)
        {
            if (Dark) return;
            var prev = curMat;
            Use(Mat.Fire);
            int from = cur.V.Count;
            build();
            float y0 = (Xf * foot).Y, x = Mathf.PosMod(beat, 1f) * 0.98f + (flat ? 1f : 0f);
            for (int i = from; i < cur.V.Count; i++)
            {
                cur.UV[i] = new Vector2(x, tall > 0f ? Mathf.Clamp((cur.V[i].Y - y0) / tall, 0f, 1f) : 0f);
                var c = cur.C[i];
                cur.C[i] = new Color(c.R, c.G, c.B, Mathf.Clamp(tall, 0f, 1f));
            }
            Use(prev);
        }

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
            cur.C.Add(toon ? Finished(c) : c);
            cur.UV.Add(UvOverride ?? (toon ? uv / Grain : uv));
            shaded = false;
            return cur.V.Count - 1;
        }

        /// <summary>The current material is a toon one; it has no pattern (its UVs are metres, for the grain).</summary>
        bool toon, plain;
        Color lastC, lastF;
        Finish lastFor;
        bool anyLast;

        /// <summary>The colour with its finish in the alpha.</summary>
        Color Finished(Color c)
        {
            if (anyLast && c == lastC && Finish == lastFor) return lastF;
            lastC = c; lastFor = Finish; anyLast = true;
            return lastF = new Color(c.R, c.G, c.B, Art.Finishes.Alpha(FinishOf(c)));
        }

        Finish FinishOf(Color c)
        {
            if (Finishes != null) foreach (var (fc, f) in Finishes) if (Art.Finishes.ShadeOf(c, fc)) return f;
            if (Finish != Finish.Auto) return Finish;
            if (!plain && Mat.FinishOf(curMat) is var m && m != Finish.Auto) return m;
            return Art.Finishes.Of(c);
        }

        sealed class FinishScope : IDisposable
        {
            readonly MeshBuilder b; readonly Finish saved;
            public FinishScope(MeshBuilder b, Finish f) { this.b = b; saved = b.Finish; b.Finish = f; }
            public void Dispose() => b.Finish = saved;
        }

        /// <summary>What is built until the returned scope is disposed is made of f.</summary>
        public IDisposable Of(Finish f) => new FinishScope(this, f);

        /// <summary>A plain box's or beam's UVs: metres over the face, the grain along its longest side, from a place of its own.</summary>
        static Vector2 GrainUv(Vector3 p, int face, int along, Vector2 off)
        {
            int a = (face + 1) % 3, w = (face + 2) % 3;
            return (a == along ? new Vector2(p[w], p[a]) : new Vector2(p[a], p[w])) + off;
        }

        static int Longest(Vector3 s) => s.X >= s.Y && s.X >= s.Z ? 0 : s.Y >= s.Z ? 1 : 2;

        /// <summary>Planks and beams are not all of one tree: a wooden part's own shade of its colour, by where it is.</summary>
        Color Board(Color c, Vector3 at, out Vector2 off)
        {
            var q = Xf * at;
            float h = Faceted.H((int)MathF.Round(q.X * 61f) + (int)MathF.Round(q.Y * 87f) * 31, (int)MathF.Round(q.Z * 73f));
            off = new Vector2(h * 7.3f, h * 3.1f);
            if (!toon || FinishOf(c) != Finish.Wood) return c;
            float k = 0.94f + 0.1f * h;
            return new Color(Mathf.Min(1f, c.R * k), Mathf.Min(1f, c.G * k), Mathf.Min(1f, c.B * k), c.A);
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
            cur.T?.Add(FaceTrace.Here());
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

        /// <summary>A flat convex polygon, its corners in order, that faces `way` (roughly: its own normal, whichever side of it looks
        /// there). uv: in metres (the grain runs along v); without it, projected as Quad does.</summary>
        public void Fan(Color c, Vector3 way, ReadOnlySpan<Vector3> p, ReadOnlySpan<Vector2> uv = default)
        {
            var n = Vector3.Zero;
            for (int i = 1; i + 1 < p.Length; i++) n += (p[i] - p[0]).Cross(p[i + 1] - p[0]);
            float l = n.Length();
            if (l < 1e-10f) return;
            n *= n.Dot(way) < 0f ? -1f / l : 1f / l;
            float ax = Mathf.Abs(n.X), ay = Mathf.Abs(n.Y), az = Mathf.Abs(n.Z);
            int first = -1;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 t;
                if (uv.Length > 0) t = uv[i];
                else { var q = Xf * p[i]; t = (ay >= ax && ay >= az ? new Vector2(q.X, q.Z) : ax >= az ? new Vector2(q.Z, -q.Y) : new Vector2(q.X, -q.Y)) / UvScale; }
                int v = Vert(p[i], n, c, t);
                if (first < 0) first = v;
                else if (i > 1) Tri(first, v - 1, v);
            }
        }

        /// <summary>A box turned to stand on a face: its middle c, u along the face, n out of it, up across both; sharp: without bevelled
        /// edges (a dozen triangles).</summary>
        public void Slab(Vector3 c, Vector3 u, Vector3 n, Vector3 size, Color col, bool sharp = false)
        {
            float was = Bevel;
            if (sharp) Bevel = 0f;
            var saved = Xf;
            Xf = saved * new Transform3D(new Basis(u, n.Cross(u).Normalized() is var up && up.Dot(Vector3.Up) < 0f ? -up : up, n), c);
            Box(Vector3.Zero, size, col);
            Xf = saved;
            Bevel = was;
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

        /// <summary>An axis-aligned box (in the current transform), flat shaded, its edges bevelled (Bevel).</summary>
        public void Box(Vector3 center, Vector3 size, Color c, bool bottom = true, bool top = true)
        {
            var h = (size * 0.5f).Abs();
            c = Board(c, center, out var off);
            int along = Longest(h);
            float least = Mathf.Min(h.X, Mathf.Min(h.Y, h.Z));
            float r = bottom && top ? Mathf.Min(Bevel, least * 0.42f) : 0f;
            if (r < 0.0025f) r = 0f;
            // each corner once per face: where the face ends, short of the box's edge by the bevel
            Span<int> id = stackalloc int[24];
            for (int f = 0; f < 6; f++)
            {
                int k = f / 2;
                float sg = f % 2 == 0 ? 1f : -1f;
                if (k == 1 && (sg > 0 ? !top : !bottom)) continue;
                var n = Vector3.Zero;
                n[k] = sg;
                for (int q = 0; q < 4; q++)
                {
                    int u = (k + 1) % 3, w = (k + 2) % 3, su = q is 1 or 2 ? 1 : 0, sw = q >= 2 ? 1 : 0;
                    var p = Vector3.Zero;
                    p[k] = sg * h[k]; p[u] = (su * 2 - 1) * (h[u] - r); p[w] = (sw * 2 - 1) * (h[w] - r);
                    int corner = ((f % 2 == 0 ? 1 : 0) << k) | (su << u) | (sw << w);
                    id[corner * 3 + k] = Vert(center + p, n, c, plain ? GrainUv(p, k, along, off) : PlanarUv(n, center + p)[0]);
                    if (q == 3)
                    {
                        int c0 = ((f % 2 == 0 ? 1 : 0) << k), i0 = id[c0 * 3 + k], i1 = id[(c0 | 1 << u) * 3 + k], i2 = id[(c0 | 1 << u | 1 << w) * 3 + k], i3 = id[(c0 | 1 << w) * 3 + k];
                        Tri(i0, i1, i2); Tri(i0, i2, i3);
                    }
                }
            }
            if (r <= 0f) return;
            // the bevels: a strip between two faces' corners along each edge, a triangle at each corner (their light runs from the
            // one face's to the other's)
            for (int k = 0; k < 3; k++)
            {
                int a = (k + 1) % 3, b = (k + 2) % 3;
                for (int s = 0; s < 4; s++)
                {
                    int c0 = ((s & 1) << a) | ((s >> 1) << b), c1 = c0 | 1 << k;
                    int p0 = id[c0 * 3 + a], p1 = id[c1 * 3 + a], p2 = id[c1 * 3 + b], p3 = id[c0 * 3 + b];
                    Tri(p0, p1, p2); Tri(p0, p2, p3);
                }
            }
            for (int q = 0; q < 8; q++) Tri(id[q * 3], id[q * 3 + 1], id[q * 3 + 2]);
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
            // (a small radius needs no more: the corners' own normals round it)
            seg = Coarse > 1 || radius < 0.014f ? 1 : radius < 0.045f ? Math.Min(seg, 2) : seg;
            if (seg == 1)
            {
                // one step round an edge is a bevelled box: 44 triangles instead of 108, and it looks the same (plain ones do without
                // where the bevel is a few centimetres)
                float was = Bevel;
                Bevel = Coarse > 1 && radius < 0.03f ? 0f : radius;
                Box(center, size, c);
                Bevel = was;
                return;
            }
            c = Board(c, center, out var off);
            int along = Longest(h);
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
                        int vi = Vert(center + p, n, c, plain ? GrainUv(p, k, along, off) : PlanarUv(n, center + p)[0]);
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
            // (plain: about metres, a whole number of the grain's repeats round it)
            float mean = (radii.X + radii.Y + radii.Z) / 3f;
            var uvBy = plain ? new Vector2(Mathf.Max(1f, MathF.Round(Mathf.Tau * mean)), Mathf.Pi * mean) : Vector2.One;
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
                    Vert(pos, n, c, new Vector2((float)j / lon, (float)i / lat) * uvBy);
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
            // (plain: metres round it and along it)
            var uvBy = plain ? new Vector2(Mathf.Tau * Mathf.Max(ra, rb), len) : Vector2.One;
            var off = Vector2.Zero;
            if (plain) c = Board(c, (a + b) * 0.5f, out off);
            // the rims, bevelled where there is a flat end
            float bevA = smooth && capA ? Mathf.Min(Bevel, Mathf.Min(ra, len) * 0.3f) : 0f, bevB = smooth && capB ? Mathf.Min(Bevel, Mathf.Min(rb, len) * 0.3f) : 0f;
            if (bevA < 0.004f) bevA = 0f;
            if (bevB < 0.004f) bevB = 0f;
            int side = -1;
            if (smooth)
            {
                side = cur.V.Count;
                for (int j = 0; j <= seg; j++)
                {
                    float p = Mathf.Tau * j / seg;
                    var dir = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    var n = (dir + z * slope).Normalized();
                    Vert(a + z * bevA + dir * (ra - slope * bevA), n, c, new Vector2((float)j / seg, bevA / len) * uvBy + off);
                    Vert(b - z * bevB + dir * (rb + slope * bevB), n, c, new Vector2((float)j / seg, 1f - bevB / len) * uvBy + off);
                }
                for (int j = 0; j < seg; j++)
                {
                    // (a zero radius makes one of the two triangles degenerate: harmless)
                    int v0 = side + j * 2, v1 = v0 + 1, v2 = v0 + 2, v3 = v0 + 3;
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
            if (capA && ra > 0) Rim(Disc(a, -z, x, y, ra - bevA, c, seg), side, bevA);
            if (capB && rb > 0) Rim(Disc(b, z, x, y, rb - bevB, c, seg), side + 1, bevB);
            void Rim(int ring, int from, float bev)
            {
                if (bev <= 0f) return;
                for (int j = 0; j < seg; j++) { Tri(from + j * 2, from + j * 2 + 2, ring + j + 1); Tri(from + j * 2, ring + j + 1, ring + j); }
            }
        }

        /// <summary>A flat disc; gives the first vertex of its rim.</summary>
        int Disc(Vector3 center, Vector3 n, Vector3 x, Vector3 y, float r, Color c, int seg)
        {
            float by = plain ? r * 2f : 1f;
            int ci = Vert(center, n, c, new Vector2(0.5f, 0.5f) * by);
            int ring = cur.V.Count;
            for (int j = 0; j <= seg; j++)
            {
                float p = Mathf.Tau * j / seg;
                Vert(center + (x * Mathf.Cos(p) + y * Mathf.Sin(p)) * r, n, c, new Vector2(0.5f + 0.5f * Mathf.Cos(p), 0.5f + 0.5f * Mathf.Sin(p)) * by);
            }
            for (int j = 0; j < seg; j++) Tri(ci, ring + j, ring + j + 1);
            return ring;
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
            float gone = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0) gone += path[i].DistanceTo(path[i - 1]);
                var t = (i == 0 ? path[1] - path[0] : i == path.Count - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1]).Normalized();
                var x = (Mathf.Abs(t.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(t).Normalized();
                var y = t.Cross(x);
                for (int j = 0; j <= seg; j++)
                {
                    float p = Mathf.Tau * j / seg;
                    var d = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    Vert(path[i] + d * r, d, c, plain ? new Vector2((float)j / seg * Mathf.Tau * r, gone) : new Vector2((float)j / seg, (float)i / (path.Count - 1)));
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

        /// <summary>Has all that was built since the last call go along with bones: each vertex by its place. (For a mesh whose
        /// parts go by bones of their own; what is never given any goes with bone 0.)</summary>
        public void Skin(Func<Vector3, Bones> of)
        {
            foreach (var s in surfs.Values)
            {
                s.B ??= new();
                for (int i = s.B.Count; i < s.V.Count; i++) s.B.Add(of(s.V[i]));
            }
        }
        public void Skin(int bone) { var one = Bones.One(bone); Skin(_ => one); }

        Bones[] BonesOf(Surf s)
        {
            if (Bind != null)
            {
                var r = new Bones[s.V.Count];
                for (int i = 0; i < r.Length; i++) { var (a, b, w) = Bind(s.V[i]); r[i] = new() { A = a, Wa = w, B = b, Wb = 1f - w }; }
                return r;
            }
            foreach (var o in surfs.Values)
                if (o.B != null)
                {
                    s.B ??= new();
                    while (s.B.Count < s.V.Count) s.B.Add(Bones.One(0));
                    return s.B.ToArray();
                }
            return null;
        }

        bool shaded;
        static readonly bool seen = DisplayServer.GetName() != "headless";

        /// <summary>Paints the shade of the creases into what is built so far, once (nobody sees it without a screen).</summary>
        void ShadeCreases()
        {
            if (shaded || !(seen || traced) || Shade <= 0f) return;
            shaded = true;
            var parts = new List<Occlusion.Part>(order.Count);
            foreach (var m in order) { var s = surfs[m]; parts.Add(new(s.V, s.N, s.C, s.I, Mat.TakesShade(m))); }
            Occlusion.Shade(parts, Shade, Ground);
        }

        /// <summary>Does what ToMesh does before it makes the mesh (shading the creases), on any thread: what is made off the
        /// main thread leaves only the upload to it.</summary>
        public MeshBuilder Prepare() { ShadeCreases(); return this; }

        /// <summary>Prepare, and the arrays of its surfaces and their simpler versions as well (PlainMeshes), on any thread: ToMesh then hands
        /// each surface over once, versions and all. For what is made in great numbers; nothing may be built on after it.</summary>
        public MeshBuilder PrepareAll()
        {
            if (PlainMeshes.Unseen) return this;
            ShadeCreases();
            var parts = Parts();
            foreach (var (_, p) in parts) PlainMeshes.MakeVersions(p);
            prepared = parts;
            return this;
        }
        List<(Material Mat, PlainMeshes.Part Part)> prepared;

        /// <summary>The surfaces as they are to be handed over, without their simpler versions.</summary>
        List<(Material Mat, PlainMeshes.Part Part)> Parts()
        {
            var parts = new List<(Material, PlainMeshes.Part)>(order.Count);
            foreach (var m in order)
            {
                var s = surfs[m];
                if (s.I.Count == 0) continue;
                var bones = BonesOf(s);
                if (Facet >= 0f)
                {
                    // every triangle its own corners, its flat normal blended towards the smooth ones
                    int n = s.I.Count;
                    var f = new MeshClusters.Surface(n, n, bones != null);
                    var (fv, fn, fc, fu, fi) = (f.V, f.N, f.C, f.UV, f.I);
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
                    if (bones != null) for (int k = 0; k < n; k++) f.B[k] = bones[s.I[k]];
                    parts.Add((m, new() { S = f }));
                    continue;
                }
                parts.Add((m, new() { S = Copy(s, bones) }));
            }
            return parts;
        }

        static MeshClusters.Surface Copy(Surf s, Bones[] bones = null)
        {
            var r = new MeshClusters.Surface(s.V.Count, s.I.Count, bones != null);
            s.V.CopyTo(r.V); s.N.CopyTo(r.N); s.C.CopyTo(r.C); s.UV.CopyTo(r.UV); s.I.CopyTo(r.I);
            if (bones != null) Array.Copy(bones, r.B, s.V.Count);
            return r;
        }

        /// <summary>Makes the mesh now, for the ToMesh to come: so what somebody is put together of can be made over a few frames
        /// (main thread). Was there anything left to make?</summary>
        public bool MakeAhead()
        {
            if (ahead != null || IsEmpty) return false;
            ahead = ToMesh();
            return true;
        }
        ArrayMesh ahead;

        public ArrayMesh ToMesh(ArrayMesh into = null)
        {
            if (into == null && ahead is { } done) { ahead = null; return done; }
            ShadeCreases();
            var mesh = into ?? new ArrayMesh();
            if (into != null) mesh.ClearSurfaces();
            if (PlainMeshes.Unseen)
            {
                foreach (var m in order)
                {
                    if (surfs[m].I.Count == 0) continue;
                    PlainMeshes.Stand(mesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(surfs[m].V));
                    mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, m);
                }
                return mesh;
            }
            var whole = into == null ? prepared : null;
            prepared = null;
            var parts = whole ?? Parts();
            foreach (var (m, p) in parts)
            {
                PlainMeshes.Hand(mesh, p);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, m);
            }
            // (what is made again and again gets no simpler versions; the arrays go back once they are done with)
            if (into == null && whole == null) PlainMeshes.Later(mesh, parts.ConvertAll(p => p.Part));
            else foreach (var (_, p) in parts) p.Free();
            if (traced) FaceTrace.Keep(mesh, order.Where(m => surfs[m].I.Count > 0).Select(m => surfs[m].T.ToArray()).ToArray());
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

        /// <summary>The triangles of a material whose first corner's colour is `pick`ed go over to another one (so that what shines
        /// is a part of its own: what grows on a shape keeps off it).</summary>
        public void Split(Material from, Material to, Func<Color, bool> pick)
        {
            if (!surfs.TryGetValue(from, out var s)) return;
            var keep = new List<int>(s.I.Count); var gone = new List<int>();
            var goneT = new List<int>();
            var traced = s.T?.ToArray(); s.T?.Clear();
            for (int i = 0; i + 2 < s.I.Count; i += 3) { if (traced != null) (pick(s.C[s.I[i]]) ? goneT : s.T).Add(traced[i / 3]); var l = pick(s.C[s.I[i]]) ? gone : keep; l.Add(s.I[i]); l.Add(s.I[i + 1]); l.Add(s.I[i + 2]); }
            if (gone.Count == 0) return;
            var was = curMat;
            Use(to);
            foreach (int i in gone) { cur.I.Add(cur.V.Count); cur.V.Add(s.V[i]); cur.N.Add(s.N[i]); cur.C.Add(s.C[i]); cur.UV.Add(s.UV[i]); }
            cur.T?.AddRange(goneT);
            s.I.Clear(); s.I.AddRange(keep);
            Use(was);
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

        /// <summary>What is built so far as MeshClusters takes it, without making a mesh of it (any thread); whoever asks Frees them.</summary>
        public List<MeshClusters.Surface> Surfaces()
        {
            ShadeCreases();
            var res = new List<MeshClusters.Surface>();
            foreach (var m in order)
            {
                var s = surfs[m];
                if (s.I.Count == 0) continue;
                var c = Copy(s);
                c.Mat = m;
                res.Add(c);
            }
            return res;
        }

        /// <summary>All triangles as a flat face list (a ConcavePolygonShape3D's faces).</summary>
        public Vector3[] Faces()
        {
            int n = 0;
            foreach (var m in order) n += surfs[m].I.Count;
            var f = new Vector3[n];
            n = 0;
            foreach (var m in order)
            {
                var s = surfs[m];
                foreach (int i in s.I) f[n++] = s.V[i];
            }
            return f;
        }
    }
}
