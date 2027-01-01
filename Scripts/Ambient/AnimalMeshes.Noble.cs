// What the record keeper's noble steed wears, and the prize horse of whoever rode every race (HorseLook.Noble, .Prize; Records/; the one in
// blue, the other in crimson with a winner's garland: Livery): a caparison of royal blue with a gold hem of dags over
// its croup and its breast, a light saddle of ivory leather, a gilt chamfron with a jewel and a plume. Its long mane, its
// dapples and its gilt hooves are in AnimalMeshes.Horse.cs. The cloths are laid on the horse's own skin (HorseField) and go along
// with the same bones, so no leg ever comes through them. Sketched in tools/blender_sketch/steedlook.py and prizelook.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Horses;
using Hearthwick.Horses.Model;

namespace Hearthwick.Ambient
{
    public static partial class AnimalMeshes
    {
        static readonly Color GiltC = Palette.Hex("#e8b94c"), PaleGold = Palette.Hex("#fff3d0"), IvoryC = Palette.Hex("#efe0c2");

        /// <summary>The colours a noble horse goes in: its cloths and what is under their hems, the jewel on its brow; Laurel: a winner's garland on its
        /// breast in place of a cloth.</summary>
        sealed record Livery(Color Cloth, Color Deep, Color Jewel, bool Laurel);
        static readonly Livery royal = new(Palette.Hex("#2f4fa8"), Palette.Hex("#22397c"), Palette.Hex("#3f6fd8"), false), crimson = new(Palette.Hex("#a3263a"), Palette.Hex("#6e1828"), Palette.Hex("#2f9a62"), true);
        static Livery LiveryOf(HorseLook look) => look.Prize ? crimson : royal;

        /// <summary>From o along d: where the skin is, coming from outside, no nearer than `least`; and the way out of it there.</summary>
        static (Vector3 P, Vector3 N) OnSkin(Vector3 o, Vector3 d, float least)
        {
            d = d.Normalized();
            float r = 0.75f;
            for (int i = 0; i < 40; i++) { float f = HorseField(o + d * r); r = Mathf.Max(least, r - f * 0.8f); if (Mathf.Abs(f) < 0.0006f || r == least && f > 0f) break; }
            var p = o + d * r;
            const float e = 0.012f;
            var n = new Vector3(HorseField(p + new Vector3(e, 0, 0)) - HorseField(p - new Vector3(e, 0, 0)), HorseField(p + new Vector3(0, e, 0)) - HorseField(p - new Vector3(0, e, 0)), HorseField(p + new Vector3(0, 0, e)) - HorseField(p - new Vector3(0, 0, e))).Normalized();
            return (p, n.Dot(d) > 0.25f ? n : d);
        }

        /// <summary>A cloth on the skin: at(u, v) says from where and which way to come to it. Its edge is tucked in.</summary>
        static Func<float, float, (Vector3 P, Vector3 N)> SkinCloth(MeshBuilder b, Livery c, Func<float, float, (Vector3 O, Vector3 D, float Least)> at, int nu, int nv, float lift, Func<float, float, float> edge)
        {
            var g = new Vector3[nu + 3, nv + 3];
            for (int i = 0; i < nu + 3; i++)
                for (int j = 0; j < nv + 3; j++)
                {
                    float u = C01((i - 1) / (float)nu), v = C01((j - 1) / (float)nv);
                    var (o, d, least) = at(u, v); var (p, n) = OnSkin(o, d, least);
                    g[i, j] = p + n * (i == 0 || j == 0 || i == nu + 2 || j == nv + 2 ? -0.004f : lift + 0.003f * Mathf.Sin(u * 23f) * Mathf.Sin(v * 17f));
                }
            using (b.Of(Finish.Cloth))
                b.Grid(g, c.Cloth, false, (i, j) => { float e = edge(C01((i - 1) / (float)nu), C01((j - 1) / (float)nv)); return e < 0.035f ? GiltC : e < 0.06f ? c.Deep : e < 0.072f ? PaleGold : c.Cloth; },
                    (i, j) => { var (o, d, _) = at(C01((i - 1) / (float)nu), C01((j - 1) / (float)nv)); return g[i, j] - d.Normalized() * 0.2f; });
            return (u, v) => { var (o, d, least) = at(C01(u), C01(v)); var (p, n) = OnSkin(o, d, least); return (p + n * lift, n); };
        }

        /// <summary>A pointed end of the cloth hanging at its hem: blue, edged with gold, a bead at its tip.</summary>
        static void Dag(MeshBuilder b, Livery c, Vector3 p, Vector3 n, Vector3 side, float len, float half)
        {
            n = V(n.X, n.Y * 0.2f, n.Z).Normalized(); side = side.Normalized();
            void Shape(float k, float l, Color tint, float off, float way)
            {
                var q = p + n * off;
                b.Fan(tint, n * way, [q - side * half * k, q + side * half * k, q + side * (half * 0.92f * k) + Vector3.Down * (l * 0.55f), q + Vector3.Down * l, q - side * (half * 0.92f * k) + Vector3.Down * (l * 0.55f)]);
            }
            using (b.Of(Finish.Cloth)) { Shape(1f, len, GiltC, 0f, 1f); Shape(1f, len, c.Deep, 0f, -1f); if (Rich) Shape(0.72f, len * 0.8f, c.Cloth, 0.005f, 1f); }
            using (b.Of(Finish.Metal)) b.Sphere(p + Vector3.Down * (len + 0.01f), 0.012f, GiltC, Rich ? 5 : 3, Rich ? 7 : 5);
        }

        static void SewnStar(MeshBuilder b, Vector3 p, Vector3 n, float r)
        {
            var u = Vector3.Up.Cross(n).Normalized(); var v = n.Cross(u);
            Vector3 At(int i) { float a = i * Mathf.Pi / 5f; return p + n * 0.004f + (u * Mathf.Sin(a) + v * Mathf.Cos(a)) * ((i & 1) == 0 ? r : r * 0.42f); }
            using var _ = b.Of(Finish.Metal);
            var t = p + n * 0.012f;
            for (int i = 0; i < 10; i++) { Vector3 a = At(i), c = At((i + 1) % 10); var way = (a - t).Cross(c - t).Normalized(); b.Triangle(t, a, c, GiltC, way.Dot(n) < 0f ? -way : way); }
        }

        static void NobleTack(MeshBuilder b, Livery c)
        {
            float Mid(float z) => Trunk(z).Y;
            // the croup's cloth: from under the saddle's to the dock, down to the middle of the thigh
            {
                var on = SkinCloth(b, c, (u, v) =>
                {
                    float z = Mathf.Lerp(0.235f, 0.80f, u), a = Mathf.Pi * Mathf.Lerp(-0.27f, 1.27f, v);
                    return (V(0, Mid(z), z - 0.1f * Step01((z - 0.6f) / 0.2f)), V(-Mathf.Cos(a), Mathf.Sin(a), 0.55f * Step01((z - 0.6f) / 0.25f)), 0.2f);
                }, Rich ? 30 : 12, Rich ? 44 : 18, 0.012f, (u, v) => Mathf.Min((1f - u) * 0.56f, Mathf.Min(v, 1f - v) * 1.35f));
                for (int s = 0; s < 2; s++)
                {
                    int m = Rich ? 8 : 5;
                    for (int k = 0; k < m; k++) { float u = (k + 0.5f) / m * 0.97f; var (p, n) = on(u, s); var d = on(u + 0.5f / m, s).P - on(u - 0.5f / m, s).P; Dag(b, c, p + n * 0.004f, n, d, 0.12f, d.Length() * 0.45f); }
                    if (Rich) foreach (var (u, v, r) in new[] { (0.42f, 0.17f, 0.05f), (0.75f, 0.27f, 0.034f), (0.16f, 0.28f, 0.034f), (0.55f, 0.36f, 0.026f) }) { var (p, n) = on(u, s == 0 ? v : 1f - v); SewnStar(b, p, n, r); }
                }
            }
            if (c.Laurel) Garland(b, c); else Breast(b, c);
            // the saddle's own cloth, over both
            SkinCloth(b, c, (u, v) => { float z = Mathf.Lerp(-0.33f, 0.28f, u), a = Mathf.Pi * Mathf.Lerp(-0.13f, 1.13f, v); return (V(0, Mid(z), z), V(-Mathf.Cos(a), Mathf.Sin(a), 0), 0.2f); },
                Rich ? 22 : 9, Rich ? 26 : 12, 0.022f, (u, v) => Mathf.Min(Mathf.Min(u, 1f - u) * 0.6f, Mathf.Min(v, 1f - v) * 1.1f));
            b.Skin(HorseBones);

            // the saddle: small and light, of ivory leather, its edge gilt; its irons where every rider's boots are (Tread)
            using (b.PushXf(V(0, HorseBack.Up, 0)))
            {
                int R = Rich ? 17 : 9, N = Rich ? 15 : 9;
                float Top(float t) => 0.49f + 0.115f * Mathf.Pow(C01(1f - t / 0.32f), 1.7f) + 0.1f * Mathf.Pow(C01((t - 0.62f) / 0.38f), 1.6f);
                var g = new Vector3[R, N];
                for (int i = 0; i < R; i++)
                {
                    float t = i / (R - 1f), z = Mathf.Lerp(-0.35f, 0.2f, t), half = Mathf.Lerp(0.135f, 0.215f, Step01(t * 1.6f)) * (t > 0.9f ? 1f - (t - 0.9f) * 1.6f : 1f);
                    for (int j = 0; j < N; j++)
                    {
                        float q = j / (N - 1f) * 2f - 1f, aq = Mathf.Abs(q);
                        g[i, j] = V(Mathf.Sign(q) * half * Mathf.Sin(Mathf.Min(1f, aq * 1.12f) * Mathf.Pi * 0.5f), aq < 0.94f ? Mathf.Lerp(Top(t), 0.375f, Mathf.Pow(aq, 3.2f)) : 0.33f, z);
                    }
                }
                using (b.Of(Finish.Leather))
                {
                    b.Grid(g, IvoryC, false, (i, j) => i == 0 || i == R - 1 || j == 0 || j == N - 1 ? GiltC : IvoryC, (i, j) => V(0, 0.2f, g[i, j].Z));
                    foreach (float s in Sides) b.Grid(Cap(g, s < 0f ? 0 : R - 1, R, N), IvoryC.Darkened(0.12f), false, null, (i, j) => V(0, 0.4f, -0.08f));
                    foreach (float s in Sides) b.Sweep(new[] { V(s * 0.2f, 0.42f, Tread.Z), V(s * 0.31f, 0.39f, Tread.Z), V(s * (Tread.X + 0.045f), Tread.Y + 0.145f, Tread.Z) }, new[] { 0.024f, 0.024f, 0.02f }, new[] { 0.006f, 0.006f, 0.006f }, c.Cloth, 6, new[] { V(s, 1f, 0) });
                    b.Lathe(V(0, 0.585f, -0.325f), Prof(0f, 0.075f, 0.036f, 0.066f, 0.042f, 0.05f, 0.022f, 0.03f, 0.026f, -0.01f), GiltC, 10);
                }
                using (b.Of(Finish.Metal))
                    foreach (float s in Sides)
                    {
                        Vector3 At(float x, float y) => V(s * (Tread.X + x), Tread.Y + y, Tread.Z);
                        b.Tube(new[] { At(-0.068f, 0f), At(-0.07f, 0.05f), At(-0.045f, 0.115f), At(0f, 0.148f), At(0.045f, 0.115f), At(0.07f, 0.05f), At(0.068f, 0f) }, 0.0105f, GiltC, 6, false);
                        b.RoundBox(At(0f, 0f), V(0.15f, 0.016f, 0.075f), 0.006f, GiltC, 1);
                    }
                b.Skin(HorseFrame.Loin);
            }
        }

        /// <summary>The breast's cloth: round it from one shoulder to the other, over the forearms, a jewel in the middle.</summary>
        static void Breast(MeshBuilder b, Livery c)
        {
            var on = SkinCloth(b, c, (u, v) =>
            {
                float a = Mathf.Pi * Mathf.Lerp(-0.62f, 0.62f, u), c = Mathf.Abs(u - 0.5f) * 2f, top = Mathf.Lerp(1.13f, 1.30f, Step01(c * 1.1f)), x = Mathf.Sin(a), z = Mathf.Cos(a);
                return (V(0, Mathf.Lerp(top, 0.80f + 0.02f * c, v), -0.42f), V(x, 0, -z), 0.27f);
            }, Rich ? 46 : 18, Rich ? 14 : 6, 0.017f, (u, v) => Mathf.Min(Mathf.Min(v, 1f - v) * 0.42f, Mathf.Min(u, 1f - u) * 1.3f));
            int m = Rich ? 11 : 7;
            for (int k = 0; k < m; k++) { float u = (k + 0.5f) / m; var (p, n) = on(u, 1f); var d = on(u + 0.5f / m, 1f).P - on(u - 0.5f / m, 1f).P; Dag(b, c, p + n * 0.004f, n, d, 0.11f, d.Length() * 0.47f); }
            foreach (float u in new[] { 0.24f, 0.76f }) { var (p, n) = on(u, 0.45f); SewnStar(b, p, n, 0.045f); }
            var (q, w) = on(0.5f, 0.42f);
            using (b.Of(Finish.Metal))
            {
                b.Ellipsoid(q + w * 0.012f, V(0.075f, 0.085f, 0.03f), GiltC, Rich ? 8 : 5, Rich ? 14 : 8);
                for (int k = 0; k < (Rich ? 10 : 0); k++) { float a = Mathf.Tau * k / 10f; b.Sphere(q + w * 0.034f + V(Mathf.Cos(a) * 0.06f, Mathf.Sin(a) * 0.069f, 0), 0.009f, PaleGold, 4, 6); }
            }
            using (b.Of(Finish.Wet)) b.Ellipsoid(q + w * 0.035f, V(0.042f, 0.05f, 0.022f), Palette.Hex("#c23a4b"), Rich ? 7 : 4, Rich ? 12 : 7);
        }

        /// <summary>A winner's garland in place of the breast's cloth: a rope of laurel from the withers down round the breast, roses in it, and
        /// where it hangs lowest a rosette. Sketched in tools/blender_sketch/prizelook.py.</summary>
        static void Garland(MeshBuilder b, Livery c)
        {
            int n = Rich ? 56 : 28;
            (Vector3 P, Vector3 N) At(float a) => OnSkin(V(0, 1.22f, -0.58f), V(Mathf.Sin(a), 0.62f * Mathf.Cos(a), 0.78f * Mathf.Cos(a)), 0.1f);
            var ring = new (Vector3 P, Vector3 N)[n];
            for (int k = 0; k < n; k++) ring[k] = At(Mathf.Tau * k / n);
            Color stem = Palette.Hex("#3f6b35"); Color[] leaf = { Palette.Hex("#4f8a3f"), Palette.Hex("#6da24a"), Palette.Hex("#3d7438") };
            using (b.Of(Finish.Plain))
            {
                var rope = new List<Vector3>();
                for (int k = 0; k <= n; k++) { var (p, w) = ring[k % n]; rope.Add(p + w * 0.02f); }
                b.Tube(rope, 0.03f, stem, Rich ? 7 : 5, false);
                for (int k = 0; k < n; k++)
                {
                    var (p, w) = ring[k]; var q = ring[(k + 1) % n].P;
                    // (its leaves point up along it on either side, as a wreath's do)
                    var al = (q - p).Normalized() * (k < n / 2 ? -1f : 1f); var sd = w.Cross(al).Normalized();
                    for (int j = 0; j < 3; j++)
                    {
                        float s = j - 1f, half = (0.019f + 0.004f * ((k * 7 + j) % 3)) * (Rich ? 1f : 1.7f);
                        var o = p + w * (0.03f + (j == 1 ? 0.012f : 0f)) + sd * (s * 0.022f);
                        var tip = o + (al * 0.8f + sd * (s * 0.75f) + w * 0.35f).Normalized() * (Rich ? 0.1f : 0.13f); var mid = (o + tip) * 0.5f + w * 0.012f; var r = (tip - o).Cross(w).Normalized() * half;
                        var fold = mid + w * 0.008f; var tint = leaf[(k + j) % 3];
                        foreach (var (x, y) in new[] { (o, mid + r), (mid + r, tip), (tip, mid - r), (mid - r, o) })
                        {
                            var up = (x - fold).Cross(y - fold).Normalized(); if (up.Dot(w) < 0f) up = -up;
                            b.Triangle(fold, x, y, tint, up); b.Triangle(fold, x, y, tint.Darkened(0.25f), -up);
                        }
                    }
                }
            }
            void Rose(float a, Color tint)
            {
                var (p, w) = At(a); p += w * 0.05f; const float r = 0.052f;
                var u = w.Cross(Vector3.Up).Normalized(); var v = w.Cross(u);
                foreach (var (row, k, wide, h) in new[] { (0, 7, 1f, 0f), (1, 5, 0.68f, 0.3f), (2, 3, 0.36f, 0.52f) })
                    for (int i = 0; i < k; i++) { float t = Mathf.Tau * (i + 0.5f * row) / k; b.Ellipsoid(p + w * (r * h) + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * (r * wide * 0.62f), V(r * 0.44f, r * 0.44f, r * 0.36f), tint.Lerp(PaleGold, 0.1f * row + 0.1f * (i % 2)), Rich ? 5 : 3, Rich ? 7 : 5); }
            }
            using (b.Of(Finish.Cloth))
            {
                foreach (int k in new[] { 7, 19, 37, 49 }) Rose(Mathf.Tau * k / 56f, Palette.Hex("#c8324a"));
                foreach (int k in new[] { 13, 43 }) Rose(Mathf.Tau * k / 56f, Palette.Hex("#f3e2b8"));
                // the rosette: pleats round a gold coin, and two ribbons under it
                var (p, w) = At(Mathf.Pi); var u = Vector3.Right; var v = w.Cross(u).Normalized();
                Vector3 On(float t, float r, float h) => p + w * h + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * r;
                for (int k = 0; k < 16; k++)
                {
                    float a = Mathf.Tau * k / 16f, e = Mathf.Tau * (k + 1) / 16f; var tint = k % 2 == 0 ? PaleGold : c.Cloth;
                    Vector3 o = p + w * 0.07f, x = On(a, 0.1f, 0.045f), y = On((a + e) * 0.5f, 0.108f, 0.065f), z = On(e, 0.1f, 0.045f);
                    b.Triangle(o, x, y, tint, w); b.Triangle(o, y, z, tint, w); b.Triangle(o, x, y, c.Deep, -w); b.Triangle(o, y, z, c.Deep, -w);
                }
                foreach (float s in Sides)
                {
                    Vector3 q = p + w * 0.045f + V(s * 0.03f, -0.05f, 0f), e = q + V(s * 0.05f, -0.19f, -0.02f), half = V(0.026f, 0f, 0f);
                    Vector3[] ends = { q - half, q + half, e + half, e + V(0f, 0.03f, 0f), e - half };
                    foreach (int way in new[] { 1, -1 }) { b.Triangle(ends[0], ends[1], ends[3], c.Cloth, w * way); b.Triangle(ends[1], ends[2], ends[3], c.Cloth, w * way); b.Triangle(ends[0], ends[3], ends[4], c.Cloth, w * way); }
                }
            }
            using (b.Of(Finish.Metal)) { var (p, w) = At(Mathf.Pi); b.Ellipsoid(p + w * 0.072f, V(0.05f, 0.05f, 0.022f), GiltC, Rich ? 7 : 4, Rich ? 14 : 8); }
            b.Skin(HorseBones);
        }

        /// <summary>The gilt plate down its brow and its nose, a blue jewel in it, and the plume between its ears (in the head's frame).</summary>
        static void Chamfron(MeshBuilder b, IHide skull, Livery of)
        {
            static float Half(float t) => t < 0.2f ? Mathf.Lerp(0.085f, 0.125f, C01((t - 0.02f) / 0.18f)) : t < 0.36f ? Mathf.Lerp(0.125f, 0.085f, (t - 0.2f) / 0.16f) : t < 0.62f ? Mathf.Lerp(0.085f, 0.055f, (t - 0.36f) / 0.26f) : Mathf.Lerp(0.055f, 0.02f, C01((t - 0.62f) / 0.18f));
            int nt = Rich ? 17 : 8, nq = Rich ? 11 : 5;
            var g = new Vector3[nt, nq];
            for (int i = 0; i < nt; i++)
                for (int j = 0; j < nq; j++)
                {
                    float t = Mathf.Lerp(0.02f, 0.8f, i / (nt - 1f)), q = j / (nq - 1f) * 2f - 1f, up = 1f - Mathf.Abs(q);
                    var (p, n, _) = skull.On(t, 0.25f + q * Half(t));
                    g[i, j] = p + n * ((up < 0.001f || i == 0 || i == nt - 1 ? 0.001f : 0.018f) + 0.012f * up * up);
                }
            using (b.Of(Finish.Metal))
            {
                b.Grid(g, GiltC, false, (i, j) => j <= nq / 10 || j >= nq - 1 - nq / 10 || i <= 1 || i >= nt - 2 ? GiltC.Lightened(0.25f) : GiltC.Lerp(PaleGold, (i & 3) == 0 ? 0.42f : 0.15f), (i, j) => V(0, 0.02f, -0.25f));
                var (c, m, al) = skull.On(0.2f, 0.25f); var sd = m.Cross(al).Normalized();
                for (int k = 0; k < (Rich ? 9 : 0); k++) { float a = Mathf.Tau * k / 9f; b.Sphere(c + m * 0.036f + sd * (Mathf.Cos(a) * 0.036f) + al * (Mathf.Sin(a) * 0.046f), 0.007f, PaleGold, 4, 6); }
                b.Lathe(V(0, 0.185f, -0.02f), Prof(0f, 0f, 0.026f, 0f, 0.02f, 0.02f, 0.032f, 0.055f, 0f, 0.05f), GiltC, Rich ? 12 : 7);
                using (b.Of(Finish.Wet)) b.Ellipsoid(c + m * 0.034f, V(0.028f, 0.034f, 0.022f), of.Jewel, Rich ? 7 : 4, Rich ? 12 : 7);
            }
            int fe = Rich ? 7 : 5;
            using (b.Of(Finish.Fur))
                for (int k = 0; k < fe; k++)
                {
                    float q = k / (fe - 1f) - 0.5f, len = 0.36f - 0.22f * Mathf.Abs(q);
                    var pts = new Vector3[5];
                    for (int i = 0; i < 5; i++) { float f = i / 4f; pts[i] = V(q * 0.10f * f + q * 0.16f * f * f, 0.215f + len * (f - 0.32f * f * f), -0.02f + 0.02f * f + 0.24f * f * f); }
                    b.Sweep(pts, new[] { 0.012f, 0.032f, 0.04f, 0.03f, 0f }, new[] { 0.01f, 0.016f, 0.018f, 0.013f, 0f }, (k & 1) == 1 ? of.Cloth : Palette.Hex("#f7f3ea"), Rich ? 6 : 4);
                }
        }
    }
}
