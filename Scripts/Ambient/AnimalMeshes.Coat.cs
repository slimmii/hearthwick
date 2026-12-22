// What the animals are dressed in (tools/blender_sketch/animallook.py mirrors it): a hide whose surface can be asked for a
// place on it, and what grows there: locks of fur in rows like shingles, feathers, eyes with an iris and a lid, ringed
// horns, cloven hooves, leaves of ears, and a leather collar with a brass bell. On the Lowest level (PlainShapes) the same
// coat has half the rows and half the locks, each a little bigger.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Ambient
{
    public static partial class AnimalMeshes
    {
        /// <summary>Whether the animals are built with all their details.</summary>
        public static readonly bool Rich = !World.GraphicsFeature.Started.PlainShapes;

        static float Hs(int i, int s = 0) => Faceted.H(i, s);
        static Color Tone(Color c, float k) => k >= 0 ? c.Lightened(k) : c.Darkened(-k);
        /// <summary>A hump: 1 at 0, gone by 2.</summary>
        static float Hump(float v) => Mathf.Exp(-v * v);
        static float Hump(float v, float w) => Mathf.Exp(-(v * v + w * w));
        static float C01(float v) => Mathf.Clamp(v, 0f, 1f);
        /// <summary>How far two places round a hide are apart (0..0.5).</summary>
        static float Apart(float a, float b) { float d = Mathf.Abs(a - b) % 1f; return Mathf.Min(d, 1f - d); }
        /// <summary>The same on either side: how far a is from b or from b's mirror on the other side.</summary>
        static float Pair(float a, float b) => Mathf.Min(Apart(a, b), Apart(a, 0.5f - b));

        /// <summary>A builder for a part of an animal: of f unless a stretch of it says otherwise.</summary>
        public static MeshBuilder Beast(Finish f = Finish.Fur) => new() { Finish = f };

        /// <summary>Something one lays things on: a place on it by t (along) and a (round), the way out of it there and the way along it.</summary>
        interface IHide
        {
            Vector3 At(float t, float a);
            (Vector3 P, Vector3 N, Vector3 Along) On(float t, float a);
        }

        /// <summary>An animal's skin: rows of (y, z, half width, half depth) swept along z, smoothed, with round ends. A place on
        /// it is t (0 the first row, 1 the last, a little past either end over the round caps: End) and a (0 its left side,
        /// 0.25 the top, 0.5 the right, 0.75 underneath, whichever way z runs).</summary>
        public sealed class Hide : IHide
        {
            public const float End = 0.16f;
            readonly float[][] k;
            readonly float n;
            readonly int rows;
            readonly Func<float, float, float> bump;

            /// <summary>n the section's exponent (2 round, higher squarer); bump(t, a) pushes the skin out by a part of its radius.</summary>
            public Hide(int rows, float n, Func<float, float, float> bump, params float[][] keys) { this.rows = rows; this.n = n; this.bump = bump; k = Smooth(keys, rows); }

            static float Sp(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);

            (float Y, float Z, float W, float D) Row(float t)
            {
                float u = C01(t) * rows; int i = Math.Min((int)u, rows - 1); float f = u - i;
                float[] p = k[i], q = k[i + 1];
                return (Mathf.Lerp(p[0], q[0], f), Mathf.Lerp(p[1], q[1], f), Mathf.Lerp(p[2], q[2], f), Mathf.Lerp(p[3], q[3], f));
            }

            public Vector3 At(float t, float a)
            {
                float q = C01(t), an = Mathf.Tau * a;
                var (y, z, w, d) = Row(q);
                float s = 1f + (bump?.Invoke(q, a - Mathf.Floor(a)) ?? 0f), x = -Sp(Mathf.Cos(an), 2f / n) * w * s, h = Sp(Mathf.Sin(an), 2f / n) * d * s;
                if (t is < 0f or > 1f)
                {
                    float be = Mathf.Pi * 0.5f * Mathf.Min(1f, (t < 0f ? -t : t - 1f) / End), len = Mathf.Min(w, d) * 0.8f * (k[^1][1] > k[0][1] == t > 1f ? 1f : -1f);
                    float cb = Mathf.Max(0f, Mathf.Cos(be));
                    x *= cb; h *= cb; z += len * Mathf.Sin(be);
                }
                return new Vector3(x, y + h, z);
            }

            /// <summary>Which place on it (t, a) a point beside it is nearest to.</summary>
            public (float T, float A) Near(Vector3 p)
            {
                float lo = 0f, hi = 1f; bool up = k[^1][1] > k[0][1];
                for (int i = 0; i < 10; i++) { float m = (lo + hi) * 0.5f; if (Row(m).Z < p.Z == up) lo = m; else hi = m; }
                float t = (lo + hi) * 0.5f, s = Mathf.Asin(Mathf.Clamp((p.Y - Row(t).Y) / Row(t).D, -1f, 1f)) / Mathf.Tau, a = p.X < 0f ? s : 0.5f - s;
                return (t, a - Mathf.Floor(a));
            }

            /// <summary>A place on it, the way out of the skin there, and the way along it toward the last row.</summary>
            public (Vector3 P, Vector3 N, Vector3 Along) On(float t, float a)
            {
                const float e = 0.012f;
                var p = At(t, a);
                Vector3 al = At(t + e, a) - At(t - e, a), ar = At(t, a + e) - At(t, a - e), n = ar.Cross(al);
                var (y, z, _, _) = Row(t);
                if (n.Dot(p - new Vector3(0, y, z)) < 0f) n = -n;
                return (p, n.Normalized(), al.Normalized());
            }

            public void Build(MeshBuilder b, Func<float, float, Color> col, int seg = 24)
            {
                const int cap = 4;
                int R = rows + 1 + 2 * cap;
                var ts = new float[R];
                for (int i = 0; i < R; i++) ts[i] = i < cap ? -End * (1f - i / (float)cap) : i <= cap + rows ? (i - cap) / (float)rows : 1f + End * (i - cap - rows) / cap;
                var g = new Vector3[R, seg];
                for (int i = 0; i < R; i++) for (int j = 0; j < seg; j++) g[i, j] = At(ts[i], j / (float)seg);
                b.Grid(g, Colors.White, true, (i, j) => col(C01(ts[i]), j / (float)seg), (i, j) => { var r = Row(ts[i]); return new Vector3(0, r.Y, r.Z); });
            }
            public void Build(MeshBuilder b, Color c, int seg = 24) => Build(b, (_, _) => c, seg);
        }

        // ------------------------------------------------------------------ fur and feathers

        static readonly float[] LockT = { 0f, 0.32f, 0.7f, 1f }, LockK = { 0.6f, 1f, 0.74f, 0f }, LockC = { 0f, 0.35f, 0.75f, 1f };
        static readonly float[] PlainT = { 0f, 0.45f, 1f }, PlainK = { 0.7f, 1f, 0f }, PlainC = { 0f, 0.5f, 1f };

        /// <summary>A lock of fur: a pointed leaf lying on the skin at p (n the way out of it) toward way, its root under the
        /// skin, its tip standing off by lift and turned aside by bend. closed gives it an underside, for one that hangs free. It
        /// is lit half as the skin under it is, so a coat of them stays soft.</summary>
        public static void Lock(MeshBuilder b, Vector3 p, Vector3 n, Vector3 way, float len, float w, float th, Color c, Color? tip = null, float lift = 0.12f,
            float bend = 0f, bool closed = true, float soft = 0.55f)
        {
            var s = way.Cross(n);
            if (s.LengthSquared() < 1e-9f) return;
            s = s.Normalized();
            way = n.Cross(s).Normalized();
            float[] T = Rich ? LockT : PlainT, K = Rich ? LockK : PlainK, M = Rich ? LockC : PlainC;
            Color root = c.Darkened(0.12f), end = tip ?? c.Lightened(0.07f);
            int l0 = 0, m0 = 0, r0 = 0, u0 = 0, v0 = 0;
            for (int i = 0; i < T.Length; i++)
            {
                float t = T[i], k = K[i];
                var ctr = p + way * (len * t) + n * (len * lift * t * t - th * 0.35f * (1f - t)) + s * (bend * len * t * t);
                var u = (n - way * (lift * t)).Normalized();
                var cc = root.Lerp(end, M[i]);
                Vector3 nm = u.Lerp(n, soft).Normalized(), nl = (u * 0.55f - s).Normalized().Lerp(n, soft).Normalized(), nr = (u * 0.55f + s).Normalized().Lerp(n, soft).Normalized();
                if (k <= 0f)
                {
                    int e = b.Vert(ctr, nm, cc, new Vector2(0f, len));
                    b.Tri(l0, m0, e); b.Tri(m0, r0, e);
                    if (closed) { int f = b.Vert(ctr, -u, cc.Darkened(0.06f), new Vector2(0f, len)); b.Tri(u0, v0, f); b.SetNormal(u0, n, v0, n, f, n); }
                    break;
                }
                int l1 = b.Vert(ctr - s * (w * k), nl, cc, new Vector2(-w, len * t)), m1 = b.Vert(ctr + u * (th * (0.5f + 0.5f * k)), nm, cc, new Vector2(0f, len * t)),
                    r1 = b.Vert(ctr + s * (w * k), nr, cc, new Vector2(w, len * t)), u1 = 0, v1 = 0;
                if (closed) { var uc = cc.Darkened(0.1f); u1 = b.Vert(ctr - s * (w * k), -u, uc, new Vector2(-w, len * t)); v1 = b.Vert(ctr + s * (w * k), -u, uc, new Vector2(w, len * t)); }
                if (i > 0)
                {
                    b.Tri(l0, m0, m1); b.Tri(l0, m1, l1); b.Tri(m0, r0, r1); b.Tri(m0, r1, m1);
                    // (lit from its other side too: a lock is thin, and dark undersides made spikes of a fringe)
                    if (closed) { b.Tri(u0, v0, v1); b.Tri(u0, v1, u1); b.SetNormal(u0, n, v0, n, v0, n); }
                }
                (l0, m0, r0, u0, v0) = (l1, m1, r1, u1, v1);
            }
        }

        /// <summary>Rows of locks over a part of a hide (t0..t1, a0..a1), each over the roots of the next, all a little
        /// different. They lie toward the last row (back: the first), turned downhill by down.</summary>
        static void Fur(MeshBuilder b, Hide h, float t0, float t1, float a0, float a1, int rows, int cols, float len, float w, Func<float, float, Color> col, int seed = 0,
            float lift = 0.12f, float down = 0.35f, bool back = false, float th = 0.3f, bool closed = false)
        {
            if (!Rich) { rows = (rows + 1) / 2; cols = (cols + 1) / 2; w *= 1.6f; len *= 1.25f; }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int q = r * 31 + c + seed * 977;
                    float t = Mathf.Lerp(t0, t1, (r + (Hs(q, 1) - 0.5f) * 0.35f) / Math.Max(1, rows - 1)), a = Mathf.Lerp(a0, a1, (c + (r % 2 == 1 ? 0.5f : 0f) + (Hs(q, 2) - 0.5f) * 0.35f) / Mathf.Max(1f, cols - 0.5f));
                    var (p, n, al) = h.On(t, a);
                    if (back) al = -al;
                    var dn = Vector3.Down - n * Vector3.Down.Dot(n);
                    var way = al * (1f - down) + dn * down + al.Cross(n) * ((Hs(q, 3) - 0.5f) * 0.35f);
                    if (way.LengthSquared() < 1e-5f) way = al;
                    float k = 0.8f + 0.4f * Hs(q, 4);
                    Lock(b, p, n, way.Normalized(), len * k, w * (0.85f + 0.3f * Hs(q, 6)), w * th, Tone(col(t, a - Mathf.Floor(a)), (Hs(q, 5) - 0.5f) * 0.08f), null, lift * (0.6f + 0.8f * Hs(q, 7)), (Hs(q, 8) - 0.5f) * 0.45f, closed);
                }
        }
        static void Fur(MeshBuilder b, Hide h, float t0, float t1, float a0, float a1, int rows, int cols, float len, float w, Color c, int seed = 0, float lift = 0.12f, float down = 0.35f,
            bool back = false, float th = 0.3f, bool closed = false) => Fur(b, h, t0, t1, a0, a1, rows, cols, len, w, (_, _) => c, seed, lift, down, back, th, closed);

        /// <summary>A ring of locks hanging round a leg at height y (rx, rz its half widths there).</summary>
        static void Cuff(MeshBuilder b, float y, float rx, float rz, int n, float len, float w, Color c, int seed, float lift = 0.2f)
        {
            if (!Rich) { n = (n + 1) / 2; w *= 1.7f; }
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Tau * (k + 0.5f * (seed % 2)) / n; int q = k + seed * 61;
                Lock(b, V(Mathf.Cos(a) * rx, y, Mathf.Sin(a) * rz), V(Mathf.Cos(a), 0.1f, Mathf.Sin(a)).Normalized(), Vector3.Down, len * (0.85f + 0.3f * Hs(q)), w, w * 0.4f, Tone(c, (Hs(q, 1) - 0.5f) * 0.07f), null,
                    lift, (Hs(q, 2) - 0.5f) * 0.3f, false);
            }
        }

        /// <summary>A tuft at the end of something thin (a tail): rings of locks round it, falling to a point.</summary>
        static void Brush(MeshBuilder b, Vector3 at, Vector3 way, float r, float len, float w, int rings, int n, Color c, int seed, float spread = 0.16f)
        {
            way = way.Normalized();
            var s = way.Cross(Mathf.Abs(way.X) > 0.9f ? Vector3.Up : Vector3.Right).Normalized(); var u = s.Cross(way);
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f * (i % 2)) / n; int q = k + i * 17 + seed * 61; var o = s * Mathf.Cos(a) + u * Mathf.Sin(a);
                    Lock(b, at + way * (len * 0.3f * i) + o * r, (o - way * 0.15f).Normalized(), way, len * (1f - 0.13f * i) * (0.85f + 0.3f * Hs(q)), w, w * 0.6f, Tone(c, (Hs(q, 1) - 0.5f) * 0.1f), null, spread, (Hs(q, 2) - 0.5f) * 0.5f);
                }
        }

        static readonly float[] QuillT = { 0f, 0.45f, 0.82f, 1f }, QuillK = { 0.5f, 1f, 0.86f, 0.3f };

        /// <summary>A feather lying on the skin: a rounded leaf, darker along its quill, with a paler rim.</summary>
        static void Plume(MeshBuilder b, Vector3 p, Vector3 n, Vector3 way, float len, float w, Color c, float lift = 0.12f, Color? rim = null, bool closed = false)
        {
            var s = way.Cross(n);
            if (s.LengthSquared() < 1e-9f) return;
            s = s.Normalized(); way = n.Cross(s).Normalized();
            var edge = rim ?? c.Lightened(0.2f);
            int l0 = 0, m0 = 0, r0 = 0, u0 = 0, v0 = 0;
            for (int i = 0; i < 4; i++)
            {
                float t = QuillT[i], k = QuillK[i];
                var ctr = p + way * (len * t) + n * (len * lift * t + 0.002f - 0.004f * (1f - t));
                Color mid = i == 3 ? edge : c.Darkened(0.1f), side = i == 0 ? c.Darkened(0.12f) : i == 1 ? c.Lerp(edge, 0.3f) : edge;
                Vector3 nl = (n - s * 0.35f).Normalized(), nr = (n + s * 0.35f).Normalized();
                int l1 = b.Vert(ctr - s * (w * k), nl, side, new Vector2(-w, len * t)), m1 = b.Vert(ctr + n * (w * 0.22f), n, mid, new Vector2(0, len * t)), r1 = b.Vert(ctr + s * (w * k), nr, side, new Vector2(w, len * t)), u1 = 0, v1 = 0;
                if (closed) { u1 = b.Vert(ctr - s * (w * k), -n, side.Darkened(0.15f), Vector2.Zero); v1 = b.Vert(ctr + s * (w * k), -n, side.Darkened(0.15f), Vector2.Zero); }
                if (i > 0)
                {
                    b.Tri(l0, m0, m1); b.Tri(l0, m1, l1); b.Tri(m0, r0, r1); b.Tri(m0, r1, m1);
                    if (closed) { b.Tri(u0, v0, v1); b.Tri(u0, v1, u1); }
                }
                (l0, m0, r0, u0, v0) = (l1, m1, r1, u1, v1);
            }
        }

        /// <summary>Rows of feathers over a part of a hide, from t0 to t1 (each row lies over the one before it, so begin at the tail).</summary>
        static void Feathers(MeshBuilder b, Hide h, float t0, float t1, float a0, float a1, int rows, int cols, float len, float w, Func<float, float, Color> col, int seed = 0, float lift = 0.12f, bool back = false)
        {
            if (!Rich) { rows = (rows + 1) / 2; cols = (cols + 1) / 2; w *= 1.8f; len *= 1.5f; }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float t = Mathf.Lerp(t0, t1, r / (float)Math.Max(1, rows - 1)), a = Mathf.Lerp(a0, a1, (c + (r % 2 == 1 ? 0.5f : 0f)) / Mathf.Max(1f, cols - 0.5f));
                    var (p, n, al) = h.On(t, a);
                    Plume(b, p, n, back ? -al : al, len, w, Tone(col(t, a - Mathf.Floor(a)), (Hs(r * 31 + c, seed) - 0.5f) * 0.07f), lift);
                }
        }

        // ------------------------------------------------------------------ faces and feet

        /// <summary>An eye set in a face at p, looking along n: the dark ball, an iris lit from below, the pupil, two lights,
        /// and over it a lid with its lashes. tall: how much higher than wide; slit: a goat's pupil; sleepy: how far the lid is down.</summary>
        public static void Eye(MeshBuilder b, Vector3 p, Vector3 n, float r, Color iris, Color lid, float tall = 1.15f, bool slit = false, float sleepy = 0.25f, bool lash = true)
        {
            n = n.Normalized();
            Vector3 s = Vector3.Up.Cross(n).Normalized(), u = n.Cross(s).Normalized();
            void Dome(float rx, float ry, float lift, float h, Func<float, float, Color> col, float cx = 0f, float cy = 0f, int seg = 14, int rings = 3)
            {
                var g = new Vector3[rings + 1, seg];
                for (int i = 0; i <= rings; i++)
                {
                    float k = Mathf.Sin(Mathf.Pi * 0.5f * i / rings);
                    for (int j = 0; j < seg; j++)
                        g[i, j] = p + s * (cx + Mathf.Cos(Mathf.Tau * j / seg) * rx * k) + u * (cy + Mathf.Sin(Mathf.Tau * j / seg) * ry * k) + n * (lift + h * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)));
                }
                b.Grid(g, Palette.Ink, true, (i, j) => col(i / (float)rings, Mathf.Tau * j / seg), (i, j) => p + s * cx + u * cy - n * r);
            }
            float shade = b.Shade;
            b.Shade = 0f;
            using (b.Of(Finish.Gloss))
            {
                Dome(r, r * tall, -r * 0.05f, r * 0.42f, (_, _) => Palette.Ink);
                Dome(r * 0.8f, r * tall * 0.82f, r * 0.02f, r * 0.42f, (k, a) => iris.Darkened(0.45f).Lerp(iris.Lightened(0.25f), C01(0.5f - 0.8f * Mathf.Sin(a) * k)));
                Dome(r * (slit ? 0.62f : 0.44f), r * (slit ? 0.2f : 0.52f), r * 0.09f, r * 0.4f, (_, _) => Palette.Ink, seg: 10, rings: 2);
                Dome(r * 0.26f, r * 0.26f, r * 0.42f, r * 0.1f, (_, _) => Palette.White, r * 0.26f, r * 0.42f, 7, 1);
                if (Rich) Dome(r * 0.12f, r * 0.12f, r * 0.42f, r * 0.06f, (_, _) => Palette.White, -r * 0.28f, -r * 0.32f, 6, 1);
            }
            int m = Rich ? 11 : 6;
            var pts = new Vector3[m]; var w = new float[m];
            for (int i = 0; i < m; i++)
            {
                float a = Mathf.DegToRad(Mathf.Lerp(-10f, 190f, i / (m - 1f))), up = Mathf.Max(0f, Mathf.Sin(a));
                pts[i] = p + s * (Mathf.Cos(a) * r * 1.1f) + u * (Mathf.Sin(a) * r * tall * (1.1f - sleepy * 0.6f * up)) + n * (r * (0.12f + 0.34f * up));
                w[i] = r * 0.17f * (0.35f + 0.65f * Mathf.Sin(Mathf.Pi * i / (m - 1f)));
            }
            b.Sweep(pts, w, w, lid, 6, roundCaps: false);
            if (lash && Rich)
            {
                var l = new List<Vector3>();
                for (int i = 1; i < m - 1; i++) l.Add(pts[i] - u * (r * 0.13f) + n * (r * 0.06f));
                using (b.Of(Finish.Gloss)) b.Tube(l, r * 0.055f, Palette.Ink, 4, false);
            }
            b.Shade = shade;
        }

        /// <summary>A horn along a path, ringed near its root, its point dark.</summary>
        static void Horn(MeshBuilder b, Vector3[] path, float r, Color c, Color tip, int rings = 6, int seg = 9, float ridge = 0.16f, int n = 16)
        {
            if (!Rich) { n = 7; ridge = 0f; seg = 6; }
            var keys = new float[path.Length][];
            for (int i = 0; i < path.Length; i++) keys[i] = new[] { path[i].X, path[i].Y, path[i].Z };
            var sm = Smooth(keys, n);
            var pts = new Vector3[n + 1]; var w = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                pts[i] = V(sm[i][0], sm[i][1], sm[i][2]);
                w[i] = i == n ? 0f : r * Mathf.Pow(1f - t, 0.62f) * (1f + (t < 0.8f ? ridge * (1f - t) * (0.5f + 0.5f * Mathf.Sin(t * rings * Mathf.Tau)) : 0f));
            }
            using (b.Of(Finish.Leather)) b.Sweep(pts, w, w, c, seg, colorAt: (i, j) => c.Lerp(tip, C01((i / (float)n - 0.5f) * 2.4f)).Darkened(ridge > 0f && i < n * 0.8f ? 0.1f * (0.5f - 0.5f * Mathf.Sin(i / (float)n * rings * Mathf.Tau)) : 0f));
        }

        /// <summary>A cloven hoof from y0 down to y1: two toes with a cleft between them, paler where the hair ends.</summary>
        static void Hoof(MeshBuilder b, float y0, float y1, float r, Color c, float z = 0f)
        {
            float[] T = { 0f, 0.12f, 0.6f, 0.93f, 1f, 1f }, K = { 0.8f, 0.98f, 1.1f, 1.16f, 1.08f, 0f }, L = { 0.16f, 0.05f, 0f, -0.1f, -0.2f, -0.2f };
            int seg = Rich ? 10 : 6;
            using (b.Of(Finish.Leather))
                foreach (float sx in Sides)
                {
                    var g = new Vector3[6, seg];
                    for (int i = 0; i < 6; i++)
                        for (int j = 0; j < seg; j++)
                        {
                            float a = Mathf.Tau * j / seg, cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                            g[i, j] = V(sx * r * 0.5f + Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.8f) * r * 0.49f * K[i], Mathf.Lerp(y0, y1, T[i]), z - r * 0.12f * T[i] + Mathf.Sign(cz) * Mathf.Pow(Mathf.Abs(cz), 0.8f) * r * 1.02f * K[i]);
                        }
                    b.Grid(g, c, true, (i, j) => Tone(c, L[i]), (i, j) => V(sx * r * 0.5f, (y0 + y1) * 0.5f, z));
                }
        }

        /// <summary>A leather collar round a neck (its middle c, along the neck n, u to the side and v to the throat, r the
        /// neck's radius): stitched along both edges, with a brass bell under it (bell its size, 0 for none).</summary>
        public static void Strap(MeshBuilder b, Vector3 c, Vector3 n, Vector3 u, Vector3 v, float r, Color col, float w = 0.024f, float bell = 0.07f)
        {
            int seg = Rich ? 26 : 12;
            float[] A = { -1f, -1f, -0.7f, 0.7f, 1f, 1f }, O = { 0f, 0.5f, 0.62f, 0.62f, 0.5f, 0f };
            Vector3 Round(float a, float rr) => c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * rr;
            using (b.Of(Finish.Leather))
            {
                var g = new Vector3[6, seg];
                for (int i = 0; i < 6; i++) for (int j = 0; j < seg; j++) g[i, j] = Round(Mathf.Tau * j / seg, r + O[i] * w) + n * (A[i] * w);
                b.Grid(g, col, true, null, (i, j) => Round(Mathf.Tau * j / seg, r * 0.8f));
                if (Rich)
                    for (int i = 0; i < 14; i++)
                        foreach (float e in Sides)
                        {
                            float a = Mathf.Tau * i / 14f; var o = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                            b.Slab(Round(a, r + w * 0.62f) + n * (e * w * 0.62f), (u * -Mathf.Sin(a) + v * Mathf.Cos(a)).Normalized(), o, V(w * 0.5f, w * 0.12f, w * 0.12f), col.Lightened(0.5f), true);
                        }
            }
            if (bell <= 0f) return;
            using (b.Of(Finish.Metal))
            {
                var p = Round(Mathf.Pi * 0.5f, r + w * 1.2f);
                b.Sphere(p, w * 0.45f, Palette.Gold, 5, 8);
                var q = p + Vector3.Down * (bell * 0.35f);
                b.Lathe(q, new[] { new Vector2(0f, 0.1f * bell), new Vector2(0.32f * bell, 0.06f * bell), new Vector2(0.5f * bell, -0.2f * bell), new Vector2(0.58f * bell, -0.62f * bell), new Vector2(0.8f * bell, -0.95f * bell),
                    new Vector2(0.82f * bell, -1.04f * bell), new Vector2(0.7f * bell, -1.02f * bell), new Vector2(0.5f * bell, -0.7f * bell) }, Palette.Gold, Rich ? 14 : 8, colorAt: (i, j) => i == 3 ? Palette.Gold.Darkened(0.14f) : Palette.Gold);
                b.Sphere(q + Vector3.Down * (1.05f * bell), 0.2f * bell, Palette.Gold.Darkened(0.45f), 5, 8);
            }
        }

        /// <summary>A leaf of an ear, from its root along way (up: across it): cupped, coloured inside, with tufts of hair at its
        /// foot. droop hangs its tip down; round makes its end broad instead of pointed.</summary>
        static void Ear(MeshBuilder b, Vector3 root, Vector3 way, Vector3 up, float len, float w, Color col, Color inner, float cup = 0.4f, float droop = 0f, Color? tuft = null, bool round = false)
        {
            way = way.Normalized();
            var f = way.Cross(up.Normalized()).Normalized();
            if (f.Z > 0f) f = -f;                      // it opens to the front
            up = f.Cross(way).Normalized();
            if (up.Dot(Vector3.Up) + up.X * Mathf.Sign(root.X) * 0.01f < 0f) up = -up;
            const int R = 8, N = 5;
            float[] S5 = { -1f, -0.6f, 0f, 0.6f, 1f };
            Vector3[,] front = new Vector3[R, N], back = new Vector3[R, N];
            for (int i = 0; i < R; i++)
            {
                float t = i / (R - 1f), k = i == R - 1 ? 0f : round ? Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(t, 3.2f)), 0.5f) * (0.75f + 0.35f * t) : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * (0.16f + 0.84f * t))), 0.75f);
                var c = root + way * (len * t) + Vector3.Down * (droop * len * t * t);
                for (int j = 0; j < N; j++)
                {
                    float q = S5[j]; var p = c + up * (w * k * q) + f * (cup * w * k * (Mathf.Pow(Mathf.Abs(q), 1.6f) - 0.35f));
                    front[i, j] = p; back[i, j] = p - f * (w * 0.24f * (1f - q * q) * (1f - 0.5f * t));
                }
            }
            b.Grid(front, col, false, (i, j) => j is 0 or 4 ? col : inner.Lerp(col, 0.75f * C01((i - 4) / 3f)).Darkened(j == 2 ? 0.1f : 0f), (i, j) => front[i, j] - f);
            b.Grid(back, col, false, (i, j) => col.Darkened(0.05f), (i, j) => back[i, j] + f);
            if (tuft is Color tc && Rich)
                for (int k = 0; k < 3; k++)
                    Lock(b, root + way * (len * (0.08f + 0.1f * k)) + f * (w * 0.12f) + up * (w * (0.3f - 0.3f * k)), f, way, len * 0.45f, w * 0.2f, w * 0.12f, tc, null, 0.2f, 0.12f * (k - 1), false);
        }

        /// <summary>A thin line on a face (a mouth, a seam): a tube over places of a hide.</summary>
        static void Line(MeshBuilder b, Vector3[] pts, float r, Color c)
        {
            using (b.Of(Finish.Skin)) b.Tube(pts, r, c, Rich ? 5 : 4, true);
        }

        /// <summary>A fin: a thin foil from its root along way, its broad side facing n, swept back along aft: chord how deep it
        /// is at the root, sweep how far its tip lies aft.</summary>
        static void Fin(MeshBuilder b, Vector3 root, Vector3 way, Vector3 aft, float span, float chord, float sweep, float thick, Color c, Color tip, float curl = 0f)
        {
            way = way.Normalized(); aft = (aft - way * aft.Dot(way)).Normalized();
            var n = way.Cross(aft).Normalized();
            int R = Rich ? 9 : 5; const int N = 8;
            float[] Ch = { 0f, 0.12f, 0.4f, 0.75f, 1f, 0.75f, 0.4f, 0.12f }, Th = { 0f, 0.75f, 1f, 0.45f, 0f, -0.45f, -1f, -0.75f };
            var g = new Vector3[R, N];
            for (int i = 0; i < R; i++)
            {
                float t = i / (R - 1f), k = chord * Mathf.Pow(Mathf.Max(0f, 1f - t * t), 0.62f) * (1f - 0.35f * t), z = sweep * Mathf.Pow(t, 1.5f), h = thick * Mathf.Pow(Mathf.Max(0f, 1f - t), 0.5f);
                for (int j = 0; j < N; j++) g[i, j] = root + way * (span * t) + aft * (z - chord * 0.35f + Ch[j] * k + (chord - k) * 0.25f) + n * (Th[j] * h + curl * span * t * t);
            }
            b.Grid(g, c, true, (i, j) => c.Lerp(tip, C01(i / (R - 1f) * 1.2f - 0.3f)), (i, j) => (g[i, 0] + g[i, 4]) * 0.5f);
        }
    }
}
