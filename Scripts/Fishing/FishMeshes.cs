// The meshes of fishing: the rod (straight, and bent by a fish on the line), the float, and the fish, each built from its
// species' few numbers (Model/FishSpecies.cs: how deep and wide, the tail's fork, the fin on its back, whiskers, colours,
// marks): a gill cover, lips, a gilt eye, pleated fins with spines. A fish is one metre long here (nose at z = -0.5, tail tips at +0.5) and
// scaled to the size it is shown at (ShowLen). Sketched in Blender first: tools/blender_sketch/fishing.py (the rod and the float), catchlook.py (the fish).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Fishing
{
    public static class FishMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static readonly Color Ink = C("#2a2320"), White = C("#fbf7ee");

        // ---------------------------------------------------------------- the rod

        /// <summary>The hand holds the rod at its origin; the pole runs up +Y from the butt (y = -RodButt) to the tip. A
        /// fish on the line bends it toward -Z (bend: radians at the tip).</summary>
        public const float RodLen = 1.75f, RodButt = 0.14f;
        /// <summary>The rod comes in a few bends (meshes): level 0 straight .. BendLevels - 1.</summary>
        public const int BendLevels = 5;
        public const float BendStep = 0.22f;

        public static Vector3[] RodSpine(float bend, int n = 10)
        {
            var pts = new Vector3[n + 1];
            float y = -RodButt, z = 0f;
            pts[0] = V(0, y, 0);
            for (int k = 0; k < n; k++)
            {
                float a = bend * Mathf.Pow((k + 0.5f) / n, 2f);
                y += Mathf.Cos(a) * RodLen / n; z -= Mathf.Sin(a) * RodLen / n;
                pts[k + 1] = V(0, y, z);
            }
            return pts;
        }

        /// <summary>Where the line is tied on, in the rod's space.</summary>
        public static Vector3 RodTip(float bend) => RodSpine(bend)[^1];

        static readonly Mesh[] rods = new Mesh[BendLevels];

        public static Mesh Rod(int level)
        {
            level = Math.Clamp(level, 0, BendLevels - 1);
            if (rods[level] != null) return rods[level];
            Color wood = C("#b98a52"), grip = C("#6b4129"), cord = C("#e9d9b0");
            var b = new MeshBuilder();
            var pts = RodSpine(level * BendStep);
            int n = pts.Length - 1;
            for (int k = 0; k < n; k++)
            {
                float ra = 0.03f - 0.019f * Mathf.Pow(k / (float)n, 0.8f), rb = 0.03f - 0.019f * Mathf.Pow((k + 1) / (float)n, 0.8f);
                b.Cylinder(pts[k], pts[k + 1], ra, rb, k % 2 == 0 ? wood : wood.Lightened(0.06f), 6, k == 0, k == n - 1);
            }
            b.Sphere(V(0, -RodButt - 0.005f, 0), 0.042f, grip.Darkened(0.1f), 5, 8);                 // a knob on the butt
            b.Cylinder(V(0, -0.1f, 0), V(0, 0.13f, 0), 0.037f, 0.034f, grip, 8);                    // the grip, wound with cord
            foreach (float y in new[] { -0.085f, 0.115f }) b.Cylinder(V(0, y - 0.014f, 0), V(0, y + 0.014f, 0), 0.041f, 0.041f, cord, 8);
            if (Fittings.Rich)
                using (b.Of(Finish.Cloth))   // (whipped with red thread where its rings sit, a ring of brass to each)
                    foreach (int k in new[] { 3, 5, 7, 9 })
                    {
                        Vector3 p = pts[k], t = (pts[k + 1 > n ? n : k + 1] - pts[k - 1]).Normalized(), o = t.Cross(V(1, 0, 0)).Normalized(); float r = 0.034f - 0.019f * Mathf.Pow(k / (float)n, 0.8f);
                        b.Cylinder(p - t * 0.02f, p + t * 0.02f, r, r, C("#b8413a"), 7);
                        var eye = new Vector3[9]; for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 8f; eye[i] = p + o * (r + 0.012f + 0.014f * Mathf.Cos(a)) + V(1, 0, 0) * 0.014f * Mathf.Sin(a); }
                        using (b.Of(Finish.Metal)) b.Tube(eye, 0.0035f, Fittings.Brass, 4);
                    }
            b.Sphere(pts[^1], 0.02f, cord, 4, 6);                                                    // the knot the line is tied with
            return rods[level] = b.ToMesh();
        }

        // ---------------------------------------------------------------- the float: red on top, white below, floating at y = 0

        public const float BobberR = 0.075f;
        static Mesh bobber;

        public static Mesh Bobber()
        {
            if (bobber != null) return bobber;
            var red = C("#e0453a");
            float r = BobberR;
            var b = new MeshBuilder();
            b.Ellipsoid(Vector3.Zero, V(r * 0.985f, r * 1.12f, r * 0.985f), White, 8, 12);
            b.Ellipsoid(Vector3.Zero, V(r, r * 1.14f, r), red, 5, 12, 0.02f);
            b.Cylinder(V(0, r, 0), V(0, r + 0.13f, 0), 0.011f, 0.008f, White, 5, false, false);      // the stick one watches
            b.Sphere(V(0, r + 0.14f, 0), 0.024f, red, 4, 8);
            b.Cylinder(V(0, -r * 1.1f, 0), V(0, -r * 1.1f - 0.03f, 0), 0.008f, 0.008f, C("#4d4f57"), 5);
            return bobber = b.ToMesh();
        }

        // ---------------------------------------------------------------- fish

        /// <summary>How long a fish is shown (metres): the small ones bigger than life, so one sees what one caught.</summary>
        public static float ShowLen(float cm) => 0.32f + 0.0062f * cm;

        // the body from nose (t = 0) to the root of the tail (t = 1): t, how deep, how wide, as fractions of the fattest
        static readonly float[][] Body =
        {
            new[] { 0.00f, 0.13f, 0.20f }, new[] { 0.04f, 0.36f, 0.50f }, new[] { 0.10f, 0.62f, 0.78f }, new[] { 0.18f, 0.82f, 0.95f }, new[] { 0.27f, 0.95f, 1.00f },
            new[] { 0.40f, 1.00f, 0.95f }, new[] { 0.55f, 0.90f, 0.78f }, new[] { 0.70f, 0.68f, 0.56f }, new[] { 0.84f, 0.43f, 0.36f }, new[] { 0.94f, 0.27f, 0.20f }, new[] { 1.00f, 0.23f, 0.13f },
        };
        const float BodyLen = 0.78f, Nose = -0.5f;
        /// <summary>A fish is drawn a little fatter than its species says: it reads better.</summary>
        const float Chub = 1.3f;

        /// <summary>The body's outline at a point from the nose (0) to the root of the tail (1): how deep and how wide
        /// it is there, as fractions of the fattest (the journal draws its fish from this too).</summary>
        public static (float Deep, float Wide) BodyAt(float t)
        {
            t = Mathf.Clamp(t, 0f, 1f);
            for (int i = 0; i + 1 < Body.Length; i++)
                if (t <= Body[i + 1][0])
                {
                    float f = (t - Body[i][0]) / (Body[i + 1][0] - Body[i][0]);
                    return (Mathf.Lerp(Body[i][1], Body[i + 1][1], f), Mathf.Lerp(Body[i][2], Body[i + 1][2], f));
                }
            return (Body[^1][1], Body[^1][2]);
        }

        static float Hash(int i, int j)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + j * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static readonly Dictionary<string, Mesh> fish = new();

        /// <summary>A fish of a kind; one of a shoal (many at once) in fewer faces.</summary>
        public static Mesh Fish(FishSpecies s, bool ofShoal = false)
        {
            string key = ofShoal ? s.Id + "*" : s.Id;
            if (fish.TryGetValue(key, out var have)) return have;
            return fish[key] = Builder(s, ofShoal).ToMesh();
        }

        /// <summary>A fish's mesh as a builder (any thread: the sea's shoals are built ahead, off the main one).</summary>
        public static MeshBuilder Builder(FishSpecies s, bool ofShoal = false)
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wet)) Build(b, s, !ofShoal && Fittings.Rich);
            return b;
        }

        /// <summary>A triangle seen from both sides, a colour to a corner.</summary>
        static void Skin(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color c0, Color c1, Color c2)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            foreach (float side in new[] { 1f, -1f }) b.Tri(b.Vert(p0, n * side, c0, Vector2.Zero), b.Vert(p1, n * side, c1, Vector2.Zero), b.Vert(p2, n * side, c2, Vector2.Zero));
        }

        /// <summary>A fin of rays, each from foot(i) to tip(i): the skin between them is drawn back from the tips, darker along
        /// the rays, and has an edge of another colour.</summary>
        static void Fin(MeshBuilder b, int n, Func<int, Vector3> foot, Func<int, Vector3> tip, Color col, Color edge, float web, bool rich)
        {
            Color ray = col.Darkened(0.12f), rim = edge.Darkened(0.06f);
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 f0 = foot(i), f1 = foot(i + 1), t0 = tip(i), t1 = tip(i + 1), fm = (f0 + f1) * 0.5f, w = fm.Lerp((t0 + t1) * 0.5f, web);
                if (!rich) { Skin(b, f0, t0, w, col, edge, edge); Skin(b, f0, w, f1, col, edge, col); Skin(b, f1, w, t1, col, edge, edge); continue; }
                var wm = fm.Lerp(w, 0.66f);
                foreach (var (p, q) in new[] { (f0, t0), (f1, t1) })
                {
                    var m = p.Lerp(q, 0.62f);
                    Skin(b, p, m, fm, ray, col, col); Skin(b, fm, m, wm, col, col, col); Skin(b, m, q, w, edge, rim, edge); Skin(b, m, w, wm, edge, edge, col);
                }
            }
        }

        static float Sin(float a) => Mathf.Sin(a);
        static float Cos(float a) => Mathf.Cos(a);

        internal static void Build(MeshBuilder b, FishSpecies s, bool rich)
        {
            float deep = s.Deep, wide = s.Wide, fork = s.Fork;
            Color back = C(s.Back), side = C(s.Side), belly = C(s.Belly), fins = C(s.Fins), mark = C(s.Mark), tips = fins.Lightened(0.22f);
            const float Neck = 0.215f;   // (where the head ends)
            float Hd(float t) => deep * 0.5f * BodyAt(t).Deep;
            float Hw(float t) => wide * 0.5f * Chub * BodyAt(t).Wide;
            float Zt(float t) => Nose + BodyLen * t;
            Vector3 P(float t, float a) { float up = Mathf.Max(0f, Sin(a)); return V(Hw(t) * Cos(a) * (1f - 0.25f * up * up * up), Hd(t) * Sin(a), Zt(t)); }   // (sharper along the back)
            Vector3 Out(float t, float a)
            {
                float e = 0.02f, f = 0.05f;
                var n = (P(t, a + f) - P(t, a - f)).Cross(P(Mathf.Min(1f, t + e), a) - P(Mathf.Max(0f, t - e), a));
                n = n.Normalized();
                return n.Dot(V(Cos(a), Sin(a), 0f)) < 0f ? -n : n;
            }

            // the body: a head all of one piece, then scales, a shade lighter and darker by turns
            var ts = new List<float>(rich ? new[] { 0f, 0.03f, 0.07f, 0.12f, 0.17f, Neck } : new[] { 0f, 0.05f, 0.12f, Neck });
            int along = rich ? 15 : 8, M = rich ? 14 : 10;
            for (int i = 1; i <= along; i++) ts.Add(Neck + (1f - Neck) * i / along);
            Color Col(int i, int j)
            {
                float t = (ts[i] + ts[i + 1]) * 0.5f, up = Sin(Mathf.Tau * (j + 0.5f) / M);
                var c = up > -0.1f ? side.Lerp(back, Mathf.Clamp((up - 0.15f) / 0.6f, 0f, 1f)) : side.Lerp(belly, Mathf.Clamp((-up - 0.05f) / 0.55f, 0f, 1f));
                if (t < Neck) return up > 0f ? c.Lerp(back, 0.12f) : c;
                c = (i + j) % 2 == 0 ? c.Lightened(0.06f) : c.Darkened(0.05f);
                if (s.Marks == FishMarks.Bars && up > -0.45f && t < 0.92f && t * 6.2f % 1f < 0.42f) c = c.Lerp(mark, 0.8f);
                if (s.Marks == FishMarks.Line && up > 0f && up < 0.45f && t < 0.97f) c = c.Lerp(mark, 0.7f);
                return c;
            }
            for (int i = 0; i + 1 < ts.Count; i++)
                for (int j = 0; j < M; j++)
                {
                    float a0 = Mathf.Tau * j / M, a1 = Mathf.Tau * (j + 1) / M; var c = Col(i, j);
                    int W(float t, float a) => b.Vert(P(t, a), Out(t, a), c, Vector2.Zero);
                    int q0 = W(ts[i], a0), q1 = W(ts[i], a1), q2 = W(ts[i + 1], a1), q3 = W(ts[i + 1], a0);
                    b.Tri(q0, q1, q2); b.Tri(q0, q2, q3);
                }
            b.Fan(belly.Darkened(0.5f), V(0, 0, -1), Ringed(0f)); b.Fan(side, V(0, 0, 1), Ringed(1f));
            Vector3[] Ringed(float t) { var r = new Vector3[M]; for (int j = 0; j < M; j++) r[j] = P(t, Mathf.Tau * j / M); return r; }

            foreach (float sx in new[] { -1f, 1f })
            {
                // the gill cover: a plate that stands off behind the cheek, red under its edge
                int G = rich ? 7 : 4;
                var gill = new Vector3[G + 1]; var red = new Vector3[G + 1]; var gw = new float[G + 1]; var gd = new float[G + 1]; var rw = new float[G + 1]; var rd = new float[G + 1];
                for (int i = 0; i <= G; i++)
                {
                    float a = -1f + 1.95f * i / G, k = Cos(a * 1.25f), end = i == 0 || i == G ? 0.45f : 1f;
                    gill[i] = V(sx * (Hw(0.2f + 0.045f * k) * Cos(a) + 0.006f), Hd(0.2f) * Sin(a) * 0.98f, Zt(0.205f + 0.035f * k));
                    red[i] = gill[i] + V(-sx * 0.004f, 0f, 0.009f);
                    gw[i] = 0.0085f * end; gd[i] = 0.011f; rw[i] = 0.003f; rd[i] = 0.006f;
                }
                b.Sweep(gill, gw, gd, side.Lerp(back, 0.35f), rich ? 5 : 4);
                if (rich) b.Sweep(red, rw, rd, C("#b8413a"), 4);
                // the eye in a gilt ring
                float te = 0.115f, r = Mathf.Clamp(deep * 0.11f, 0.026f, 0.034f);
                var eye = V(sx * Hw(te) * 0.9f, Hd(te) * 0.36f, Zt(te));
                int er = rich ? 6 : 4, es = rich ? 10 : 6;
                if (rich) b.Ellipsoid(eye, V(r * 0.5f, r * 1.18f, r * 1.18f), back.Lerp(side, 0.3f), er, es);
                using (b.Of(Finish.Gloss))
                {
                    b.Ellipsoid(eye + V(sx * r * 0.22f, 0f, 0f), V(r * 0.5f, r, r), rich ? C("#f0c860") : White, er, es);
                    b.Ellipsoid(eye + V(sx * r * 0.45f, 0f, -r * 0.05f), V(r * 0.42f, r * 0.66f, r * 0.66f), Ink, er, es);
                    if (rich) b.Sphere(eye + V(sx * r * 0.8f, r * 0.3f, -r * 0.25f), r * 0.18f, White, 3, 5);
                }
                // the breast fin and the belly fin
                var breast = V(sx * Hw(0.26f) * 0.97f, -Hd(0.26f) * 0.34f, Zt(0.255f)); int bn = rich ? 6 : 4; float bk = 5f / (bn - 1);
                Fin(b, bn, i => breast + V(0f, -0.005f * i * bk, 0.006f * i * bk), i => breast + V(sx * (0.045f + 0.012f * Sin(i * bk)), 0.028f - 0.026f * i * bk, 0.15f - 0.014f * i * bk), fins, tips, 0.72f, rich);
                var low = V(sx * Hw(0.45f) * 0.45f, -Hd(0.45f) * 0.9f, Zt(0.44f)); int ln = rich ? 4 : 3; float lk = 3f / (ln - 1);
                Fin(b, ln, i => low + V(0f, 0f, 0.011f * i * lk), i => low + V(sx * 0.022f, -0.075f + 0.012f * i * lk, 0.06f + 0.022f * i * lk), fins, tips, 0.72f, rich);
            }
            // the lips, round a mouth a little open, the lower jaw set forward
            foreach (var (sy, fwd) in new[] { (1f, -0.006f), (-1f, -0.014f) })
            {
                int L = rich ? 6 : 3;
                var lip = new Vector3[L + 1]; var lw = new float[L + 1]; var ld = new float[L + 1];
                for (int i = 0; i <= L; i++) { float a = Mathf.Pi * i / L; lip[i] = V(Cos(a) * Hw(0f) * 1.05f, sy * Sin(a) * Hd(0f) * 0.95f - 0.004f, Nose + fwd + 0.018f * Mathf.Abs(Cos(a))); lw[i] = 0.007f; ld[i] = 0.008f; }
                b.Sweep(lip, lw, ld, sy < 0f ? belly.Lerp(fins, 0.3f) : side.Lerp(back, 0.4f), rich ? 5 : 4);
            }
            // the fin on its back (Sail: how high), spiny; the one under it before the tail; the tail: a paddle (fork 0) .. deeply forked (1)
            {
                int n = rich ? 10 : 6;
                float At(int i) => 0.3f + 0.44f * i / (n - 1);
                Fin(b, n, i => V(0f, Hd(At(i)) - 0.008f, Zt(At(i))),
                    i => V((i % 2 == 0 ? 0.004f : -0.004f), Hd(At(i)) + s.Sail * deep * Mathf.Pow(Sin(Mathf.Pi * (0.2f + 0.72f * i / (n - 1))), 0.8f) + 0.012f, Zt(At(i)) + 0.035f + 0.05f * i / n), fins, tips.Lerp(back, 0.25f), 0.8f, rich);
                int u = rich ? 5 : 3; float uk = 4f / (u - 1);
                Vector3 Under(int i) { float t = 0.68f + 0.035f * i * uk; return V(0f, -Hd(t) + 0.006f, Zt(t)); }
                Fin(b, u, Under, i => Under(i) + V(0f, -0.075f + 0.012f * i * uk, 0.045f + 0.012f * i * uk), fins, tips, 0.72f, rich);
                int m = rich ? 13 : 7;
                float zr = Zt(1f) - 0.015f, h = Mathf.Max(deep * 0.52f, 0.115f), root = Hd(1f) * 0.95f;
                float U(int i) => -1f + 2f * i / (m - 1);
                Fin(b, m, i => V(0f, U(i) * root, zr + 0.012f * Mathf.Abs(U(i))),
                    i => { float v = U(i), av = Mathf.Abs(v); return V(0.007f * Sin(i * 2.1f), h * Mathf.Sign(v) * Mathf.Pow(av, 0.85f), 0.5f - fork * 0.17f * (1f - Mathf.Pow(av, 1.3f)) - (1f - fork) * 0.05f * v * v); }, fins, tips.Lerp(back, 0.3f), 0.9f, rich);
            }
            // spots with a pale ring, scattered over its back
            if (s.Marks == FishMarks.Spots)
            {
                var ring = mark.Lerp(side.Lightened(0.4f), 0.55f);
                foreach (float sx in new[] { -1f, 1f })
                    for (int k = 0; k < (rich ? 15 : 7); k++)
                    {
                        float t = 0.28f + 0.62f * (k * 0.382f % 1f), a = -0.15f + 1.35f * Hash(k, 7), r = 0.013f + 0.008f * Hash(k, 9); if (sx < 0f) a = Mathf.Pi - a;
                        var n = Out(t, a); var u = V(0, 0, 1); u = (u - n * n.Dot(u)).Normalized(); var v = n.Cross(u); var c = P(t, a) + n * 0.004f;
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 R(int q) => c - n * 0.002f + (u * Cos(Mathf.Tau * q / 6f) + v * Sin(Mathf.Tau * q / 6f)) * r;
                            b.Tri(b.Vert(c, n, mark, Vector2.Zero), b.Vert(R(i), n, ring, Vector2.Zero), b.Vert(R(i + 1), n, ring, Vector2.Zero));
                        }
                    }
            }
            if (s.Whiskers)
                foreach (float sx in new[] { -1f, 1f })
                {
                    var hair = back.Lerp(fins, 0.3f);
                    float[] W(float k) => new[] { 0.007f * k, 0.006f * k, 0.004f * k, 0.002f * k };
                    b.Sweep(new[] { V(sx * 0.02f, -Hd(0f) * 0.3f, -0.49f), V(sx * 0.075f, -0.03f, -0.5f), V(sx * 0.12f, -0.075f, -0.46f), V(sx * 0.14f, -0.085f, -0.4f) }, W(1f), W(1f), hair, 5);
                    b.Sweep(new[] { V(sx * 0.012f, -Hd(0f) * 0.9f, -0.485f), V(sx * 0.022f, -Hd(0.07f) - 0.012f, -0.49f), V(sx * 0.03f, -Hd(0.1f) - 0.035f, -0.475f), V(sx * 0.035f, -Hd(0.1f) - 0.055f, -0.455f) }, W(0.75f), W(0.75f), hair, 5);
                }
        }

        // ---------------------------------------------------------------- what one sees from the bank

        static Mesh shadowQuad;

        /// <summary>A flat quad one unit long (z: -0.5 the nose .. +0.5 the tail) and one wide, for fish_shadow.gdshader.</summary>
        public static Mesh ShadowQuad()
        {
            if (shadowQuad != null) return shadowQuad;
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            // a strip of rows along the fish, so it follows the water's waves
            const int n = 4;
            for (int i = 0; i < n; i++)
            {
                float v0 = i / (float)n, v1 = (i + 1) / (float)n;
                void P(float u, float v) { st.SetNormal(Vector3.Up); st.SetUV(new Vector2(u, v)); st.AddVertex(new Vector3(u - 0.5f, 0, v - 0.5f)); }
                P(0, v0); P(1, v0); P(1, v1);
                P(0, v0); P(1, v1); P(0, v1);
            }
            return shadowQuad = st.Commit();
        }
    }
}
