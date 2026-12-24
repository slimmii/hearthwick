// Shapes shared by the character parts. The head is a rounded, slightly squarish superquadric with a softer jaw; face
// decals (eyes, brows, mouths, blush) are laid onto its curve, and hair, hoods and kerchiefs are shells grown out of it
// (sculpted locks with tips and grooves, curtains that hang below the head). The torso is lofted from superellipse
// sections, and clothing layers (belts, panels, collars, skirts) are offset from that surface, so nothing floats or
// pokes through.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public static class HeadShape
    {
        public const float A = HW, B = HH, C = HD;
        const float E = 2.7f, M = 2.5f;      // horizontal / vertical squareness

        /// <summary>How much the head narrows toward the chin (a dwarf's jaw is broad); set on the thread that builds one (Jaw).</summary>
        const float Chin = 0.12f;
        [ThreadStatic] static float broader;
        static float J => Chin - broader;
        public static IDisposable Jaw(float narrows) => new Jawed(narrows);
        sealed class Jawed : IDisposable
        {
            readonly float was = broader;
            public Jawed(float narrows) { broader = Chin - narrows; }
            public void Dispose() => broader = was;
        }

        // a touch wider at the temples, narrower and flatter toward the chin
        static float Sx(float y) { float t = Mathf.Clamp(y / B, -1f, 1f); return 1f + 0.02f * t - (t < 0 ? J * t * t : 0f); }
        static float Sxd(float y) { float t = Mathf.Clamp(y / B, -1f, 1f); return (0.02f - (t < 0 ? 2f * J * t : 0f)) / B; }
        static float Sz(float y) { float t = Mathf.Clamp(y / B, -1f, 1f); return 1f - (t < 0 ? 0.06f * t * t : 0f); }
        static float Szd(float y) { float t = Mathf.Clamp(y / B, -1f, 1f); return (t < 0 ? -0.12f * t : 0f) / B; }
        static float P(float v, float e) => Mathf.Pow(Mathf.Abs(v), e);

        static Vector3 Deform(Vector3 q) => new(q.X * Sx(q.Y), q.Y, q.Z * Sz(q.Y));

        static Vector3 NormalU(Vector3 q)
        {
            float ax = Mathf.Abs(q.X) / A, az = Mathf.Abs(q.Z) / C;
            float g = Mathf.Pow(ax, E) + Mathf.Pow(az, E);
            float gk = g > 1e-12f ? Mathf.Pow(g, M / E - 1f) : 0f;
            float nx = gk * Mathf.Pow(ax, E - 1f) * Mathf.Sign(q.X) / A;
            float nz = gk * Mathf.Pow(az, E - 1f) * Mathf.Sign(q.Z) / C;
            float ny = Mathf.Pow(Mathf.Abs(q.Y) / B, M - 1f) * Mathf.Sign(q.Y) / B;
            float sx = Sx(q.Y), sz = Sz(q.Y);
            var n = new Vector3(nx / sx, ny - nx * q.X * Sxd(q.Y) / sx - nz * q.Z * Szd(q.Y) / sz, nz / sz);
            return n.LengthSquared() > 1e-20f ? n.Normalized() : Vector3.Up;
        }

        /// <summary>The surface point (and outward normal) along a direction from the head's centre.</summary>
        public static (Vector3 p, Vector3 n) AtDir(Vector3 d)
        {
            float f = Mathf.Pow(P(d.X / A, E) + P(d.Z / C, E), M / E) + P(d.Y / B, M);
            var q = d * Mathf.Pow(f, -1f / M);
            return (Deform(q), NormalU(q));
        }

        /// <summary>The face at (x, y): the front surface point and its outward normal (clamped to the silhouette).</summary>
        public static (Vector3 p, Vector3 n) Front(float x, float y)
        {
            y = Mathf.Clamp(y, -B * 0.995f, B * 0.995f);
            float x0 = x / Sx(y);
            float k = Mathf.Pow(1f - P(y / B, M), E / M);
            float rest = k - P(x0 / A, E);
            if (rest < 0) { rest = 0; x0 = Mathf.Sign(x0) * A * Mathf.Pow(k, 1f / E); }
            var q = new Vector3(x0, y, -C * Mathf.Pow(rest, 1f / E));
            return (Deform(q), NormalU(q));
        }

        /// <summary>The side of the head (side -1 / +1) at height y and depth z.</summary>
        public static (Vector3 p, Vector3 n) Side(float y, float z, float side)
        {
            y = Mathf.Clamp(y, -B * 0.995f, B * 0.995f);
            float z0 = z / Sz(y);
            float k = Mathf.Pow(1f - P(y / B, M), E / M);
            float rest = Mathf.Max(0f, k - P(z0 / C, E));
            var q = new Vector3(side * A * Mathf.Pow(rest, 1f / E), y, z0);
            return (Deform(q), NormalU(q));
        }

        /// <summary>The head's horizontal section at height y, at azimuth a (0 front, positive toward +x), pushed out
        /// horizontally by off (hat bands, crowns, brims).</summary>
        public static Vector3 Ring(float y, float a, float off = 0f)
        {
            y = Mathf.Clamp(y, -B * 0.995f, B * 0.995f);
            float k = Mathf.Pow(1f - P(y / B, M), E / M);
            float ax = A * Sx(y), cz = C * Sz(y);
            float sa = Mathf.Sin(a), ca = -Mathf.Cos(a);
            float r = Mathf.Pow(k / (P(sa / ax, E) + P(ca / cz, E)), 1f / E);
            var p = new Vector3(sa * r, y, ca * r);
            var n = new Vector3(Mathf.Pow(Mathf.Abs(p.X) / ax, E - 1f) * Mathf.Sign(p.X) / ax, 0, Mathf.Pow(Mathf.Abs(p.Z) / cz, E - 1f) * Mathf.Sign(p.Z) / cz);
            n = n.LengthSquared() > 1e-12f ? n.Normalized() : new Vector3(sa, 0, ca);
            return p + n * off;
        }

        /// <summary>A frame on the face at (x, y): local -Z points out of the skin, x right, y up; lift moves it outward.</summary>
        public static Transform3D FaceXf(float x, float y, float lift = 0f) => SurfaceXf(Front(x, y), lift);

        public static Transform3D SurfaceXf((Vector3 p, Vector3 n) s, float lift = 0f)
        {
            var z = -s.n;
            var xa = Vector3.Up.Cross(z);
            xa = xa.LengthSquared() > 1e-8f ? xa.Normalized() : Vector3.Right;
            var ya = z.Cross(xa);
            return new Transform3D(new Basis(xa, ya, z), s.p + s.n * lift);
        }

        static readonly System.Collections.Concurrent.ConcurrentDictionary<float, Vector3[,]> meshCache = new();

        /// <summary>The head itself (shared positions, built once).</summary>
        public static void Build(MeshBuilder b, Color c, Func<Vector3, Color> colorAt = null)
        {
            const int lat = 30, lon = 48;
            if (!meshCache.TryGetValue(J, out var m))
            {
                var g = new Vector3[lat + 1, lon];
                for (int i = 0; i <= lat; i++)
                {
                    float th = Mathf.Pi * i / lat;
                    for (int j = 0; j < lon; j++)
                    {
                        float ph = Mathf.Tau * j / lon;
                        g[i, j] = AtDir(new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(ph))).p;
                    }
                }
                meshCache[J] = m = g;
            }
            b.Grid(m, c, wrapU: true, colorAt: colorAt == null ? null : (i, j) => colorAt(m[i, j]), inside: (i, j) => Vector3.Zero);
        }
    }

    /// <summary>Thin shapes laid on the face (all in head-centre space, face x / y).</summary>
    public static class Face
    {
        /// <summary>Rims sit this far under the skin, so decals have crisp edges and never z-fight.</summary>
        public const float Tuck = 0.0012f;

        public static List<Vector2> Ellipse(Vector2 c, float rx, float ry, float rot = 0f, int n = 28, Func<float, float> radius = null)
        {
            var l = new List<Vector2>(n);
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n;
                float k = radius?.Invoke(a) ?? 1f;
                float x = Mathf.Cos(a) * rx * k, y = Mathf.Sin(a) * ry * k;
                l.Add(c + new Vector2(x * cs - y * sn, x * sn + y * cs));
            }
            return l;
        }

        /// <summary>A dome over an ellipse (0 outside), for stacking layers (iris, pupil, highlights) onto an eye.</summary>
        public static Func<Vector2, float> Dome(Vector2 c, float rx, float ry, float h, float rot = 0f)
        {
            float cs = Mathf.Cos(-rot), sn = Mathf.Sin(-rot);
            return q =>
            {
                var d = q - c;
                float x = (d.X * cs - d.Y * sn) / rx, y = (d.X * sn + d.Y * cs) / ry;
                float r2 = x * x + y * y;
                return r2 >= 1f ? 0f : h * Mathf.Sqrt(1f - r2);
            };
        }

        /// <summary>A shape on the face: an outline (star-shaped around centre) lifted lift(x, y) off the skin (plus
        /// ringLift(r), r 0 at the centre .. 1 at the outline, for thick shapes such as beards).</summary>
        public static void Decal(MeshBuilder b, Vector2 centre, IList<Vector2> outline, Func<Vector2, float> lift, Color c, int rings = 5,
            Func<Vector2, Color> colorAt = null, Func<float, float> ringLift = null)
        {
            int n = outline.Count;
            var g = new Vector3[rings + 1, n];
            Color[,] cols = colorAt == null ? null : new Color[rings + 1, n];
            for (int i = 0; i <= rings; i++)
            {
                float r = Mathf.Sin(Mathf.Pi * 0.5f * i / rings);
                for (int j = 0; j < n; j++)
                {
                    var q = centre + (outline[j] - centre) * r;
                    var (p, nn) = HeadShape.Front(q.X, q.Y);
                    g[i, j] = p + nn * (lift(q) + (ringLift?.Invoke(r) ?? 0f));
                    if (cols != null) cols[i, j] = colorAt(q);
                }
            }
            b.Grid(g, c, wrapU: true, colorAt: cols == null ? null : (i, j) => cols[i, j], inside: (i, j) => Vector3.Zero);
        }

        /// <summary>A soft raised oval on the skin, or on `under` (the surface returned by the layer below, e.g. a pupil on an
        /// iris); its rim tucks `tuck` under that surface. Returns the combined surface for the next layer.</summary>
        public static Func<Vector2, float> Oval(MeshBuilder b, Vector2 c, float rx, float ry, float h, Color col, float rot = 0f,
            Func<Vector2, float> under = null, float tuck = Tuck, Func<Vector2, Color> colorAt = null, int n = 28)
        {
            var dome = Dome(c, rx, ry, h, rot);
            Func<Vector2, float> lift = q => (under?.Invoke(q) ?? 0f) + dome(q) - tuck;
            Decal(b, c, Ellipse(c, rx, ry, rot, n), lift, col, 5, colorAt);
            return q => Mathf.Max(lift(q), under?.Invoke(q) ?? 0f);
        }

        /// <summary>Any star-shaped outline as a soft raised layer (see Oval).</summary>
        public static Func<Vector2, float> Shape(MeshBuilder b, Vector2 c, IList<Vector2> outline, float h, Color col, Func<Vector2, float> under = null,
            float tuck = Tuck, Func<Vector2, Color> colorAt = null)
        {
            Func<float, float> ring = r => h * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r));
            Decal(b, c, outline, q => (under?.Invoke(q) ?? 0f) - tuck, col, 5, colorAt, ring);
            return under ?? (q => 0f);
        }

        /// <summary>A stroke along a face curve (brows, smiles, lash lines): half width per t (0..1), a rounded profile,
        /// on the skin or on `under`.</summary>
        public static void Stroke(MeshBuilder b, IList<Vector2> pts, Func<float, float> halfWidth, float height, Color c, Func<Vector2, float> under = null,
            int across = 6, float tuck = Tuck)
        {
            int m = pts.Count;
            if (m < 2) return;
            float maxW = 1e-6f;
            for (int i = 0; i < m; i++) maxW = Mathf.Max(maxW, halfWidth(i / (float)(m - 1)));
            var g = new Vector3[m, across + 1];
            for (int i = 0; i < m; i++)
            {
                float t = i / (float)(m - 1);
                var tg = (pts[Math.Min(m - 1, i + 1)] - pts[Math.Max(0, i - 1)]).Normalized();
                var nr = new Vector2(-tg.Y, tg.X);
                float hw = halfWidth(t), wf = Mathf.Sqrt(Mathf.Clamp(hw / maxW, 0f, 1f));
                for (int k = 0; k <= across; k++)
                {
                    float v = -Mathf.Cos(Mathf.Pi * k / across);
                    var q = pts[i] + nr * hw * v;
                    var (p, n) = HeadShape.Front(q.X, q.Y);
                    float lift = (under?.Invoke(q) ?? 0f) + height * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)) * wf - tuck;
                    g[i, k] = p + n * lift;
                }
            }
            b.Grid(g, c, inside: (i, k) => Vector3.Zero);
        }

        /// <summary>Points along a quadratic curve through a, its control point and b.</summary>
        public static List<Vector2> Curve(Vector2 a, Vector2 ctl, Vector2 b2, int n = 14)
        {
            var l = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1 - t;
                l.Add(a * (u * u) + ctl * (2 * u * t) + b2 * (t * t));
            }
            return l;
        }

        /// <summary>Round ends: 0 at both ends, 1 in the middle (a pill's half width profile).</summary>
        public static float Pill(float t, float end = 0.18f)
        {
            float d = Mathf.Min(t, 1 - t) / end;
            return d >= 1f ? 1f : Mathf.Sqrt(Mathf.Max(0f, 1f - (1f - d) * (1f - d)));
        }
    }

    /// <summary>A shell grown out of the head: hair (locks with tips and grooves, curtains that hang below the head), hoods,
    /// kerchiefs. Each meridian runs from the crown down the head (and straight down below its widest point when Hang),
    /// turns round a rounded tip and comes back inside, so edges have thickness and tuck under the scalp.</summary>
    public sealed class Shell
    {
        /// <summary>The hairline: (azimuth in degrees, 0 front .. 180 back, positive toward +x) -> height of the edge in
        /// head-centre space (lock notches; tips reach TipLen lower). Mirrored to the other side unless Mirror is false.</summary>
        public (float deg, float y)[] Edge = { (0, 0.12f), (180, -0.15f) };
        public bool Mirror = true;
        public float Top = 0.05f, Side = 0.03f, EdgeT = 0.016f;
        /// <summary>Below the head's widest point: 0 hugs the head, 1 hangs straight down.</summary>
        public float Hang;
        public float CurtainT = 0.035f, Curl = 0.02f, Flare;
        public int Locks;
        public float TipLen = 0.03f, TipSharp = 1.3f, Groove = 0.3f, Jitter = 0.35f, Phase;
        public float CrownBack = 0.3f, CrownSide;
        /// <summary>A hat's lower rim (head height): above it the shell is kept within HatFit so the hat fits.</summary>
        public float Cap = 99f;
        /// <summary>What is worn is a band with its foot at Cap, open on top.</summary>
        public bool Circlet;
        public float TopHole;
        public Func<float, float, float> Bump;
        public int Seed = 1;
        public float Light = 0.07f, Dark = 0.1f, Inner = 0.22f;

        public const float HatFit = 0.034f;

        /// <summary>The locks laid over it (CharacterParts.Detail.cs): a row round the edge and one over that, from the crown. 0: none.</summary>
        public int Under = 22, Over = 12;
        public float LockW = 0.05f, LockD = 0.018f, Sweep = 0.35f, Flick = 0.014f, OverReach = 0.92f;

        Vector3[,] outer;
        int outerCols;

        /// <summary>The shell's outside at azimuth phi, t of the way from the crown to its edge (past 1: on in the same direction),
        /// and the way it looks there. After Build.</summary>
        public (Vector3 P, Vector3 N) On(float phi, float t)
        {
            float f = Mathf.PosMod(phi / Mathf.Tau, 1f) * outerCols, r = Mathf.Min(t, 1f) * (NA - 1);
            int j0 = (int)f % outerCols, j1 = (j0 + 1) % outerCols, i0 = Mathf.Clamp((int)r, 0, NA - 2);
            float u = f - Mathf.Floor(f), v = r - i0;
            Vector3 a = outer[i0, j0], b = outer[i0, j1], c = outer[i0 + 1, j0], d = outer[i0 + 1, j1];
            var p = a.Lerp(b, u).Lerp(c.Lerp(d, u), v);
            var down = c.Lerp(d, u) - a.Lerp(b, u); var along = outer[i0 + 1, j1] - outer[i0 + 1, j0];
            var n = along.Cross(down);
            var o = new Vector3(p.X, p.Y * 0.4f, p.Z);
            if (n.LengthSquared() < 1e-14f) n = o;
            if (n.Dot(o) < 0) n = -n;
            if (t > 1f)
            {
                var way = (outer[NA - 1, j0] - outer[NA - 4, j0]).Normalized();
                p += way * (t - 1f) * outer[0, 0].DistanceTo(outer[NA - 1, j0]) * 1.3f;
            }
            return (p, n.Normalized());
        }

        const int NA = 24;

        static float Hash(int i, int seed)
        {
            uint h = (uint)(i * 374761393 + seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        List<(float d, float y)> edgeKeys;

        List<(float d, float y)> EdgeKeys()
        {
            var keys = new List<(float d, float y)>();
            if (Mirror)
            {
                foreach (var k in Edge) keys.Add((k.deg, k.y));
                for (int i = Edge.Length - 1; i >= 0; i--) if (Edge[i].deg > 0 && Edge[i].deg < 180) keys.Add((360 - Edge[i].deg, Edge[i].y));
            }
            else foreach (var k in Edge) keys.Add((k.deg, k.y));
            keys.Sort((a, b) => a.d.CompareTo(b.d));
            return keys;
        }

        public float EdgeAt(float phi)
        {
            float deg = Mathf.RadToDeg(phi);
            deg = ((deg % 360f) + 360f) % 360f;
            var keys = edgeKeys ?? EdgeKeys();
            int n = keys.Count;
            if (n == 1) return keys[0].y;
            // periodic Catmull-Rom over the keys
            int i1 = n - 1;
            for (int i = 0; i < n; i++) if (keys[i].d <= deg) i1 = i;
            int i2 = (i1 + 1) % n, i0 = (i1 - 1 + n) % n, i3 = (i2 + 1) % n;
            float d1 = keys[i1].d, d2 = keys[i2].d;
            if (d2 <= d1) d2 += 360f;
            float dd = deg < d1 ? deg + 360f : deg;
            float t = Mathf.Clamp((dd - d1) / Mathf.Max(1e-3f, d2 - d1), 0f, 1f);
            float p0 = keys[i0].y, p1 = keys[i1].y, p2 = keys[i2].y, p3 = keys[i3].y;
            float t2 = t * t, t3 = t2 * t;
            float v = 0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
            return Mathf.Clamp(v, Mathf.Min(p1, p2) - 0.03f, Mathf.Max(p1, p2) + 0.03f);
        }

        // the head sampled along each meridian depends only on the crown's tilt, the bald top and the column count: cached
        static readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int, int, int), (Vector3[] H, Vector3[] N)> meridians = new();
        const int K = 64;

        (Vector3[] H, Vector3[] N) Meridians(int cols, Basis basis, float th0)
        {
            var key = ((int)Mathf.Round(CrownBack * 1000f), (int)Mathf.Round(CrownSide * 1000f), (int)Mathf.Round(th0 * 1000f), cols);
            if (meridians.TryGetValue(key, out var m)) return m;
            var H = new Vector3[cols * (K + 1)];
            var N = new Vector3[cols * (K + 1)];
            for (int j = 0; j < cols; j++)
            {
                float phi = Mathf.Tau * j / cols;
                for (int k = 0; k <= K; k++)
                {
                    float th = th0 + (Mathf.Pi - 0.03f - th0) * k / K;
                    var d = basis * new Vector3(Mathf.Sin(th) * Mathf.Sin(phi), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(phi));
                    (H[j * (K + 1) + k], N[j * (K + 1) + k]) = HeadShape.AtDir(d);
                }
            }
            meridians[key] = (H, N);
            return (H, N);
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3 - 2 * t); }

        static List<Vector3> Resample(List<Vector3> pts, int n)
        {
            var res = new List<Vector3>(n);
            if (pts.Count == 1) { for (int i = 0; i < n; i++) res.Add(pts[0]); return res; }
            var acc = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) acc[i] = acc[i - 1] + pts[i].DistanceTo(pts[i - 1]);
            float total = acc[^1];
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                float s = total * i / (n - 1);
                while (k < pts.Count - 2 && acc[k + 1] < s) k++;
                float seg = acc[k + 1] - acc[k];
                float t = seg > 1e-9f ? (s - acc[k]) / seg : 0f;
                res.Add(pts[k].Lerp(pts[k + 1], Mathf.Clamp(t, 0f, 1f)));
            }
            return res;
        }

        public void Build(MeshBuilder b, Color c, int cols = 128)
        {
            const int NB = 6, NC = 6, NL = 5;
            edgeKeys = EdgeKeys();
            outer = new Vector3[NA, cols]; outerCols = cols;
            bool lip = TopHole > 0.01f;
            int rows = (lip ? NL : 0) + NA + NB + NC;
            int outer0 = lip ? NL : 0;
            var g = new Vector3[rows, cols];
            var basis = new Basis(Vector3.Right, CrownBack) * new Basis(Vector3.Back, CrownSide);
            var H = new Vector3[K + 1];
            var N = new Vector3[K + 1];
            var (allH, allN) = Meridians(cols, basis, lip ? TopHole : 0f);
            for (int j = 0; j < cols; j++)
            {
                float phi = Mathf.Tau * j / cols;
                float tip = 0f, notch = 0f, jit = 1f;
                if (Locks > 0)
                {
                    float lp = Locks * phi / Mathf.Tau + 0.5f + Phase;
                    float u = lp - Mathf.Floor(lp);
                    int li = (((int)Mathf.Floor(lp)) % Locks + Locks) % Locks;
                    tip = Mathf.Pow(Mathf.Sin(Mathf.Pi * u), TipSharp);
                    float du = Mathf.Min(u, 1 - u) / 0.13f;
                    notch = Mathf.Exp(-du * du);
                    jit = 1f + Jitter * (Hash(li, Seed) * 2f - 1f);
                }
                float yE = EdgeAt(phi) - TipLen * jit * tip;

                Array.Copy(allH, j * (K + 1), H, 0, K + 1);
                Array.Copy(allN, j * (K + 1), N, 0, K + 1);
                int kw = 0; float best = -1;
                for (int k = 0; k <= K; k++)
                {
                    float rr = H[k].X * H[k].X + H[k].Z * H[k].Z;
                    if (rr > best && H[k].Y > -HeadShape.B * 0.7f) { best = rr; kw = k; }
                }
                // the head part: crown down to the edge (or the widest point)
                var hp = new List<Vector3>(); var hn = new List<Vector3>();
                bool hanging = false;
                for (int k = 0; k <= K; k++)
                {
                    if (H[k].Y < yE)
                    {
                        if (k > 0)
                        {
                            float t = (H[k - 1].Y - yE) / Mathf.Max(1e-6f, H[k - 1].Y - H[k].Y);
                            hp.Add(H[k - 1].Lerp(H[k], t)); hn.Add(N[k - 1].Lerp(N[k], t).Normalized());
                        }
                        break;
                    }
                    hp.Add(H[k]); hn.Add(N[k]);
                    if (k == kw && yE < H[kw].Y - 0.004f) { hanging = true; break; }
                }
                if (hp.Count < 2) { hp.Add(H[1]); hn.Add(N[1]); }
                // thickness along the head part
                var hl = new float[hp.Count];
                for (int i = 1; i < hp.Count; i++) hl[i] = hl[i - 1] + hp[i].DistanceTo(hp[i - 1]);
                float total = Mathf.Max(1e-4f, hl[^1]);
                float Thick(int i, bool toEdge)
                {
                    float s = hl[i] / total;
                    float th = Mathf.Lerp(Top, Side, Smooth(0.05f, 0.85f, s));
                    th *= 1f - Groove * notch * Smooth(0.08f, 0.55f, s);
                    if (Bump != null) th += Bump(s, phi);
                    float y = hp[i].Y;
                    if (y > Cap - 0.05f) th = Mathf.Lerp(th, Mathf.Min(th, HatFit), Smooth(Cap - 0.05f, Cap - 0.005f, y));
                    if (toEdge) th = Mathf.Lerp(EdgeT, th, Smooth(0f, 0.06f, total - hl[i]));
                    return th;
                }
                var skin = new List<Vector3>();
                for (int i = 0; i < hp.Count; i++) skin.Add(hp[i] + hn[i] * Thick(i, !hanging));

                Vector3 qe, te; float tau; var innerPath = new List<Vector3>();
                if (!hanging)
                {
                    var he = hp[^1]; var ne = hn[^1];
                    qe = -ne;
                    te = (hp[^1] - hp[Math.Max(0, hp.Count - 3)]).Normalized();
                    te = (te - ne * te.Dot(ne)).Normalized();
                    tau = skin[^1].DistanceTo(he) + 0.004f;
                    var ie = he - ne * 0.004f;
                    innerPath.Add(ie);
                    innerPath.Add(ie - ne * 0.012f - te * 0.012f);
                    innerPath.Add(he * 0.8f);
                }
                else
                {
                    // below the widest point: hang straight down (or keep hugging the head), curling in at the tips
                    var ow = skin[^1];
                    var hw = new Vector3(hn[^1].X, 0, hn[^1].Z);
                    hw = hw.LengthSquared() > 1e-6f ? hw.Normalized() : new Vector3(ow.X, 0, ow.Z).Normalized();
                    float yw = ow.Y;
                    const int KS = 18;
                    var lower = new List<Vector3>(); var lowerQ = new List<Vector3>();
                    int kk = kw;
                    float tw = Thick(hp.Count - 1, false);
                    for (int s = 1; s <= KS; s++)
                    {
                        float f = s / (float)KS;
                        float y = Mathf.Lerp(yw, yE, f);
                        var hang = new Vector3(ow.X, y, ow.Z) + hw * (Flare * f * f - Curl * f * f * f);
                        Vector3 pt = hang, q = -hw;
                        if (Hang < 0.999f)
                        {
                            while (kk < K && H[kk + 1].Y > y) kk++;
                            if (kk < K)
                            {
                                float t = (H[kk].Y - y) / Mathf.Max(1e-6f, H[kk].Y - H[kk + 1].Y);
                                var hh = H[kk].Lerp(H[kk + 1], t); var nn = N[kk].Lerp(N[kk + 1], t).Normalized();
                                float th = Mathf.Lerp(EdgeT, tw, Smooth(0f, 0.25f, 1f - f));
                                var hug = hh + nn * th;
                                pt = hug.Lerp(hang, Hang);
                                q = (-nn).Lerp(-hw, Hang).Normalized();
                            }
                        }
                        lower.Add(pt); lowerQ.Add(q);
                    }
                    skin.AddRange(lower);
                    qe = lowerQ[^1];
                    te = (lower[^1] - lower[Math.Max(0, lower.Count - 3)]).Normalized();
                    te = (te - qe * te.Dot(qe)).Normalized();
                    tau = Mathf.Lerp(EdgeT + 0.006f, CurtainT, Hang);
                    for (int s = lower.Count - 1; s >= 0; s--) innerPath.Add(lower[s] + lowerQ[s] * Mathf.Lerp(tau, Mathf.Max(tau, tw), 1f - s / (float)lower.Count));
                    innerPath.Add(hp[^1] - hn[^1] * 0.01f);
                    innerPath.Add(hp[^1] * 0.8f);
                }
                var oe = skin[^1];
                var ra = Resample(skin, NA);
                var ri = Resample(innerPath, NC + 1);
                var ie2 = ri[0];
                int r = 0;
                if (lip)
                {
                    var o0 = skin[0]; var h0 = hp[0]; var n0 = hn[0];
                    var t0 = (hp[1] - hp[0]).Normalized();
                    var i0 = h0 - n0 * 0.004f;
                    var mid = (o0 + i0) * 0.5f; float rad = o0.DistanceTo(i0) * 0.5f;
                    for (int s = 0; s < NL; s++)
                    {
                        float a = Mathf.Pi * s / NL;
                        g[r++, j] = mid + (i0 - mid) * Mathf.Cos(a) - t0 * rad * Mathf.Sin(a);
                    }
                }
                for (int s = 0; s < NA; s++) { outer[s, j] = ra[s]; g[r++, j] = ra[s]; }
                {
                    var mid = (oe + ie2) * 0.5f; float rad = oe.DistanceTo(ie2) * 0.5f;
                    for (int s = 1; s <= NB; s++)
                    {
                        float a = Mathf.Pi * s / (NB + 1);
                        g[r++, j] = mid + (oe - mid) * Mathf.Cos(a) + te * rad * Mathf.Sin(a);
                    }
                }
                for (int s = 0; s < NC; s++) g[r++, j] = ri[s];
            }
            int tipRow = outer0 + NA;
            b.Grid(g, c, wrapU: true, inside: (i, j) => Vector3.Zero, colorAt: (i, j) =>
            {
                if (i < outer0) return c.Darkened(Inner * 0.5f);
                if (i >= tipRow + NB / 2) return c.Darkened(Inner);
                float s = (i - outer0) / (float)NA;
                return s < 0.35f ? c.Lightened(Light * (1f - s / 0.35f)) : c.Darkened(Dark * Smooth(0.35f, 1f, s));
            });
        }
    }

    /// <summary>The torso's surface: superellipse sections (half width rx, half depth rz, squareness n) at heights y.</summary>
    public sealed class TorsoShape
    {
        readonly (float y, float rx, float rz, float n)[] k;
        public float Bottom => k[0].y;
        public float TopY => k[^1].y;

        public TorsoShape(params (float y, float rx, float rz, float n)[] keys) { k = keys; }

        /// <summary>The default body: a soft waist, a little chest, rounded shoulders closing onto the neck.</summary>
        public static TorsoShape Body(float tw, float td, float chest = 1f, float hips = 1f, float shoulders = 1f)
        {
            float W = tw * 0.5f, D = td * 0.5f;
            return new TorsoShape(
                (-0.085f, W * 0.30f * hips, D * 0.36f, 2.2f),
                (-0.07f, W * 0.74f * hips, D * 0.78f, 2.3f),
                (-0.035f, W * 0.93f * hips, D * 0.95f, 2.4f),
                (0.03f, W * 0.95f * hips, D * 0.97f, 2.4f),
                (0.12f, W * 0.9f, D * 0.93f, 2.4f),
                (0.24f, W * 0.95f * chest, D * 1.0f * chest, 2.5f),
                (0.33f, W * 0.96f * shoulders, D * 0.97f * chest, 2.5f),
                (0.385f, W * 0.88f * shoulders, D * 0.86f, 2.4f),
                (0.416f, W * 0.62f * shoulders, D * 0.64f, 2.2f),
                (0.434f, W * 0.36f, D * 0.42f, 2.0f),
                (0.445f, 0.058f, 0.056f, 2.0f));
        }

        static float SPow(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);

        public (float rx, float rz, float n) At(float y)
        {
            if (y <= k[0].y) return (k[0].rx, k[0].rz, k[0].n);
            if (y >= k[^1].y) return (k[^1].rx, k[^1].rz, k[^1].n);
            int i = 0;
            while (i < k.Length - 2 && k[i + 1].y < y) i++;
            float t = (y - k[i].y) / (k[i + 1].y - k[i].y);
            int i0 = Math.Max(0, i - 1), i3 = Math.Min(k.Length - 1, i + 2);
            float CR(float p0, float p1, float p2, float p3)
            {
                float t2 = t * t, t3 = t2 * t;
                float v = 0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
                return Mathf.Clamp(v, Mathf.Min(p1, p2) * 0.97f, Mathf.Max(p1, p2) * 1.03f);
            }
            return (CR(k[i0].rx, k[i].rx, k[i + 1].rx, k[i3].rx), CR(k[i0].rz, k[i].rz, k[i + 1].rz, k[i3].rz), Mathf.Lerp(k[i].n, k[i + 1].n, t));
        }

        /// <summary>How deep the cloth's folds are (0: none): gathered over the belt, drawn from the armpits to the waist.</summary>
        public float Folds;

        float Fold(float y, float a)
        {
            float s = Mathf.Abs(Mathf.Sin(a));
            float belt = Mathf.Max(0f, 1f - Mathf.Abs(y - 0.118f) / 0.055f) * (0.5f + 0.5f * Mathf.Sin(a * 11f + 2f * Mathf.Sin(a * 3f))) * 0.0065f;
            float drag = Mathf.Max(0f, 1f - Mathf.Abs(y - 0.27f - (s - 0.6f) * 0.16f) / 0.03f) * 0.0045f * s * s * s + Mathf.Max(0f, 1f - Mathf.Abs(y - 0.215f - (s - 0.7f) * 0.2f) / 0.026f) * 0.004f * s * s;
            return (belt + drag) * Folds;
        }

        /// <summary>The surface at height y and angle a (0 = front / -z, positive toward +x), pushed out by off.</summary>
        public Vector3 Point(float y, float a, float off = 0f)
        {
            var (rx, rz, n) = At(y);
            if (Folds > 0f) { float f = Fold(y, a); rx += f; rz += f; }
            var p = new Vector3(rx * SPow(Mathf.Sin(a), 2f / n), y, -rz * SPow(Mathf.Cos(a), 2f / n));
            return off == 0f ? p : p + Normal(y, a) * off;
        }

        public Vector3 Normal(float y, float a)
        {
            const float e = 0.004f;
            var da = Point(y, a + e) - Point(y, a - e);
            var dy = Point(y + e, a) - Point(y - e, a);
            var n = da.Cross(dy);
            var p = Point(y, a);
            var o = new Vector3(p.X, 0, p.Z);
            if (n.Dot(o) < 0) n = -n;
            return n.LengthSquared() > 1e-14f ? n.Normalized() : o.Normalized();
        }

        /// <summary>The whole body, closed at the bottom and top; colorAt(y) paints it in bands (shirt, trousers).</summary>
        public void Build(MeshBuilder b, Func<float, Color> colorAt, int rows = 34, int cols = 44) => Build(b, (y, a) => colorAt(y), rows, cols);

        /// <summary>The whole body, painted by colorAt(y, angle).</summary>
        public void Build(MeshBuilder b, Func<float, float, Color> colorAt, int rows = 34, int cols = 44)
        {
            var g = new Vector3[rows + 2, cols];
            var ys = new float[rows + 2];
            for (int i = 0; i < rows; i++)
            {
                float t = i / (float)(rows - 1);
                t = t * t * (3 - 2 * t) * 0.6f + t * 0.4f;
                ys[i + 1] = Mathf.Lerp(Bottom, TopY, t);
            }
            ys[0] = Bottom - 0.004f; ys[rows + 1] = TopY + 0.003f;
            for (int i = 0; i < rows + 2; i++)
                for (int j = 0; j < cols; j++)
                {
                    float a = Mathf.Tau * j / cols;
                    g[i, j] = i == 0 || i == rows + 1 ? new Vector3(0, ys[i], 0) : Point(ys[i], a);
                }
            b.Grid(g, colorAt(0.2f, 0f), wrapU: true, inside: (i, j) => new Vector3(0, ys[i], 0), colorAt: (i, j) =>
            {
                var c = colorAt(ys[i], Mathf.Tau * j / cols);
                if (Folds <= 0f) return c;
                float k = 13f * Fold(ys[i], Mathf.Tau * j / cols) - 0.03f;
                return k > 0 ? c.Lightened(Mathf.Min(k, 0.12f)) : c.Darkened(-k);
            });
        }

        /// <summary>The skirt hung last, its rows from the waist down, and whether it goes all round.</summary>
        public Vector3[,] LastSkirt;
        public bool LastRing;

        /// <summary>A flat strip (strap, sash, trim) along the surface through (y, angle) points, w wide, lifted off.</summary>
        public void Strip(MeshBuilder b, IList<(float y, float a)> pts, float w, float thick, Color c, float off = 0.004f, int sub = 4)
        {
            var path = new List<Vector3>(); var ups = new List<Vector3>(); var ws = new List<float>(); var ds = new List<float>();
            for (int i = 0; i < pts.Count - 1; i++)
                for (int k = 0; k < sub; k++)
                {
                    float t = k / (float)sub;
                    float y = Mathf.Lerp(pts[i].y, pts[i + 1].y, t), a = Mathf.Lerp(pts[i].a, pts[i + 1].a, t);
                    path.Add(Point(y, a, off + thick * 0.5f)); ups.Add(Normal(y, a));
                }
            var l = pts[^1];
            path.Add(Point(l.y, l.a, off + thick * 0.5f)); ups.Add(Normal(l.y, l.a));
            for (int i = 0; i < path.Count; i++) { ws.Add(w * 0.5f); ds.Add(thick * 0.5f); }
            b.Sweep(path, ws, ds, c, 8, ups, 4f);
        }

        /// <summary>A layer over part of the torso between heights y0 and y1 (y0 below y1) and angles a0..a1 (full ring when
        /// a1 - a0 >= 2 pi), thick in the middle with rounded edges tucked against the body.</summary>
        public void Layer(MeshBuilder b, float y0, float y1, float a0, float a1, float thick, Color c, float baseOff = 0f,
            Func<float, float, Color> colorAt = null, int rows = 8, int cols = 0, float roundY = 1f, float roundA = 1f,
            Func<float, float, float> rangeA = null, Func<float, float> yShift = null)
        {
            bool ring = a1 - a0 >= Mathf.Tau - 1e-3f;
            if (cols <= 0) cols = Math.Max(6, (int)((a1 - a0) / Mathf.Tau * 48f));
            int C = ring ? cols : cols + 1;
            var g = new Vector3[rows + 1, C];
            for (int i = 0; i <= rows; i++)
            {
                float v = i / (float)rows;
                float ev = roundY <= 0f ? 1f : RoundEdge(v, roundY);
                for (int j = 0; j < C; j++)
                {
                    float u = j / (float)cols;
                    float aa0 = a0, aa1 = a1;
                    if (rangeA != null) { aa0 = rangeA(v, 0f); aa1 = rangeA(v, 1f); }
                    float a = Mathf.Lerp(aa0, aa1, u);
                    float eu = ring || roundA <= 0f ? 1f : RoundEdge(u, roundA);
                    float y = Mathf.Lerp(y0, y1, v) + (yShift?.Invoke(a) ?? 0f);
                    float off = baseOff + Mathf.Lerp(-0.003f, thick, Mathf.Min(ev, eu));
                    g[i, j] = Point(y, a, off);
                }
            }
            b.Grid(g, c, wrapU: ring, colorAt: colorAt == null ? null : (i, j) => colorAt(i / (float)rows, j / (float)cols),
                inside: (i, j) => new Vector3(0, Mathf.Lerp(y0, y1, i / (float)rows), 0));
        }

        /// <summary>0 at the edges rising to 1 within `w` of them (round, like a cushion's profile).</summary>
        public static float RoundEdge(float u, float w = 1f)
        {
            float d = Mathf.Min(u, 1f - u) / (0.5f * Mathf.Clamp(w, 0.05f, 1f));
            if (d >= 1f) return 1f;
            return Mathf.Sqrt(Mathf.Max(0f, 1f - (1f - d) * (1f - d)));
        }

        /// <summary>A rope / piping ring round the torso at height y (yShift(a) tilts or dips it).</summary>
        public void Ring(MeshBuilder b, float y, float off, float r, Color c, int n = 40, Func<float, float> yShift = null, Func<float, float> offAt = null)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Tau * i / n;
                pts.Add(Point(y + (yShift?.Invoke(a) ?? 0f), a, off + (offAt?.Invoke(a) ?? 0f)));
            }
            b.Tube(pts, r, c, 8, false);
        }

        /// <summary>A transform on the torso's surface at (y, a): local -Z out of the body, y up.</summary>
        public Transform3D SurfaceXf(float y, float a, float lift = 0f)
        {
            var p = Point(y, a);
            var n = Normal(y, a);
            var z = -n;
            var xa = Vector3.Up.Cross(z).Normalized();
            var ya = z.Cross(xa);
            return new Transform3D(new Basis(xa, ya, z), p + n * lift);
        }

        /// <summary>The pleats round a skirt, -1 .. 1: even ones, or (with folds) of cloth that falls as it likes.</summary>
        float Pleat(float a, int pleats) => Folds <= 0f ? Mathf.Cos(pleats * a) : 0.7f * Mathf.Cos(pleats * a + 0.8f * Mathf.Sin(a * 2f + 1f)) + 0.3f * Mathf.Cos(pleats * 2 * a + 1.3f * Mathf.Sin(3f * a));

        /// <summary>A skirt hanging from height top to bottom: starts on the body, flares by `flare` at the hem with soft
        /// pleats (count, depth), double sided (the inside darker). Returns the hem's points (for trims).</summary>
        public List<Vector3> Skirt(MeshBuilder b, float top, float bottom, float flare, Color c, int pleats = 10, float pleatDepth = 0.06f,
            int rows = 12, int cols = 64, Func<float, float, Color> colorAt = null, float frontLift = 0f, float a0 = 0f, float a1 = Mathf.Tau, float off = 0f,
            Color? inner = null)
        {
            var (rx0, rz0, n0) = At(top);
            bool ring = a1 - a0 >= Mathf.Tau - 1e-3f;
            int C = ring ? cols : cols + 1;
            var g = new Vector3[rows + 1, C];
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                float y = Mathf.Lerp(top, bottom, t);
                var (rxb, rzb, nb) = At(y);
                // follows the body while it is wider, then flares
                float flareK = 1f + (flare - 1f) * Mathf.Pow(t, 1.25f);
                float rx = Mathf.Max(rxb + 0.006f, rx0 * flareK) - (i == 0 ? 0.004f : 0f);
                float rz = Mathf.Max(rzb + 0.006f, rz0 * flareK) - (i == 0 ? 0.004f : 0f);
                float n = Mathf.Lerp(n0, 2.1f, t);
                for (int j = 0; j < C; j++)
                {
                    float a = Mathf.Lerp(a0, a1, j / (float)cols);
                    float pl = 1f + pleatDepth * (Folds > 0f ? 0.2f + 0.8f * Mathf.Pow(t, 1.2f) : Mathf.Pow(t, 1.2f)) * Pleat(a, pleats);
                    float yy = y + frontLift * t * Mathf.Max(0f, Mathf.Cos(a));
                    float o = off * Mathf.Min(1f, t * 4f + 0.3f);
                    g[i, j] = new Vector3((rx + o) * pl * SPow(Mathf.Sin(a), 2f / n), yy, -(rz + o) * pl * SPow(Mathf.Cos(a), 2f / n));
                }
            }
            LastSkirt = g; LastRing = ring;
            // (the folds are painted too: lighter on their backs, darker between them)
            b.Grid(g, c, wrapU: ring, inside: (i, j) => new Vector3(0, g[i, j].Y, 0), doubleSided: true,
                colorAt: colorAt != null ? (i, j) => colorAt(i / (float)rows, j / (float)cols) : Folds <= 0f ? null : (i, j) =>
                {
                    float k = Pleat(Mathf.Lerp(a0, a1, j / (float)cols), pleats) * Mathf.Min(1f, 1.5f * pleatDepth / 0.06f) * 0.09f - 0.03f;
                    return k > 0 ? c.Lightened(k) : c.Darkened(-k);
                },
                backColorAt: (i, j) => (inner ?? (colorAt?.Invoke(i / (float)rows, j / (float)cols) ?? c).Darkened(0.3f)));
            var hem = new List<Vector3>();
            for (int j = 0; j <= cols; j++) hem.Add(g[rows, ring ? j % cols : Math.Min(j, cols)]);
            return hem;
        }
    }
}
