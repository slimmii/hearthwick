// The horse's shapes (Horses/Horse.cs hangs them on its nodes and moves them): a muscled body, an arched neck with a mane
// of locks, a fine head, feathered fetlocks, and its tack: an embroidered saddle cloth with tassels, a saddle of stitched
// leather with a bedroll behind it, a bridle with brass. Sketched in tools/blender_sketch/animallook.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Horses;

namespace Hearthwick.Ambient
{
    public static partial class AnimalMeshes
    {
        /// <summary>A horse's meshes: the body, the neck with the mane, the head, the tail, the upper legs (before, behind) and the
        /// lower ones.</summary>
        public sealed record HorseParts(Mesh Body, Mesh Neck, Mesh Head, Mesh Tail, Mesh Fore, Mesh Thigh, Mesh LeftShin, Mesh RightShin);

        static readonly Dictionary<(int, int, string, int, bool), HorseParts> horses = new();

        public static HorseParts Horse(HorseLook look)
        {
            var key = (look.Coat, look.Mane, look.Pattern, look.Tack ? look.Saddle : 0, look.Tack);
            if (!horses.TryGetValue(key, out var m)) horses[key] = m = MakeHorse(look);
            return m;
        }

        /// <summary>A band lying round a hide at t (half its width along it), from a0 to a1 (a whole turn: a closed ring).</summary>
        static void Band(MeshBuilder b, Hide h, float t, float half, float a0, float a1, float lift, Color c, int seg = 24)
        {
            bool ring = a1 - a0 > 0.999f;
            int n = ring ? seg : seg + 1;
            float[] T = { -1f, -1f, -0.6f, 0.6f, 1f, 1f }, L = { -0.3f, 0.6f, 1f, 1f, 0.6f, -0.3f };
            var g = new Vector3[6, n];
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < n; j++)
                {
                    float a = Mathf.Lerp(a0, a1, j / (float)seg); var (p, o, al) = h.On(t, a);
                    g[i, j] = h.At(t + T[i] * half, a) + o * (L[i] * lift);
                }
            b.Grid(g, c, ring, null, (i, j) => { var (p, o, _) = h.On(t, Mathf.Lerp(a0, a1, j / (float)seg)); return p - o * 0.05f; });
        }

        /// <summary>A little tassel hanging at p: a knot and its threads.</summary>
        static void Tassel(MeshBuilder b, Vector3 p, float len, Color c, Color knot)
        {
            b.Sphere(p, len * 0.16f, knot, 5, 7);
            b.Lathe(p, Prof(0.1f * len, -0.1f * len, 0.17f * len, -0.22f * len, 0.15f * len, -0.34f * len, 0.2f * len, -0.7f * len, 0.23f * len, -1f * len, 0f, -0.96f * len), c, 8, colorAt: (i, j) => i == 2 ? knot : j % 2 == 0 ? c.Darkened(0.12f) : c);
        }

        static HorseParts MakeHorse(HorseLook look)
        {
            Color coat = look.CoatC, mane = look.ManeC, white = Palette.White, dark = coat.Darkened(0.35f);
            bool pinto = look.Pattern == "pinto", dapple = look.Pattern == "dapple", blaze = look.Pattern == "blaze", socks = look.Pattern == "socks";
            var hoof = dark.Darkened(0.3f);
            var points = look.Pattern is "solid" or "dapple" ? coat.Darkened(0.28f) : coat;     // (its legs and muzzle run darker)
            var muzzle = blaze ? white : coat.Lerp(C("#d8b7a6"), 0.45f);
            var rnd = new Random(look.Coat * 31 + look.Mane * 7 + 5);
            Color Hair(float k) => Tone(mane, k);

            // ---- the body: a barrel with a deep chest, the withers, a dip behind them, a round croup, shoulders and haunches
            var patches = new List<(float T, float A, float St, float Sa)>();
            if (pinto)
                for (int i = 0; i < 6; i++) patches.Add((Rf(rnd, 0.08f, 0.95f), (i % 2 == 0 ? 0f : 0.5f) + Rf(rnd, -0.02f, 0.2f) * (i % 2 == 0 ? 1f : -1f), Rf(rnd, 0.12f, 0.2f), Rf(rnd, 0.08f, 0.14f)));
            var spots = new List<(float T, float A, float R)>();
            if (dapple)
                for (int i = 0; i < 70; i++) spots.Add((Hs(i, 1), 0.98f + 0.54f * Hs(i, 2), 0.026f + 0.02f * Hs(i, 3)));
            Color Coat(float t, float a)
            {
                var c = coat.Lerp(coat.Lightened(0.16f), Step01((0.16f - Apart(a, 0.75f)) * 8f));
                if (pinto) c = c.Lerp(white, PatchK(patches, t, a));
                foreach (var (st, sa, r) in spots) { float d = (t - st) * (t - st) + Apart(a, sa) * Apart(a, sa) * 2.6f; if (d < r * r) return c.Lerp(coat.Lightened(0.4f), 0.75f * Step01(1.6f * (1f - Mathf.Sqrt(d) / r))); }
                return c.Lerp(points, 0.35f * C01(1f - t * 5f) * Step01((0.2f - Apart(a, 0.75f)) * 6f));
            }
            var hide = new Hide(dapple || pinto ? 40 : 28, 2.3f, (t, a) => 0.07f * Hump((t - 0.15f) / 0.12f, Pair(a, 0.02f) / 0.12f) + 0.075f * Hump((t - 0.83f) / 0.13f, Pair(a, 0.04f) / 0.12f) - 0.04f * Hump((t - 0.62f) / 0.08f, Pair(a, 0.0f) / 0.1f)
                    + 0.05f * Hump((t - 0.12f) / 0.09f, Apart(a, 0.25f) / 0.07f) - 0.05f * Hump((t - 0.92f) / 0.12f, Apart(a, 0.25f) / 0.02f),
                new[] { 0f, -0.6f, 0.29f, 0.33f }, new[] { -0.02f, -0.36f, 0.365f, 0.395f }, new[] { -0.035f, -0.08f, 0.385f, 0.385f }, new[] { -0.02f, 0.22f, 0.375f, 0.37f }, new[] { 0.02f, 0.5f, 0.385f, 0.39f }, new[] { 0f, 0.68f, 0.32f, 0.32f });
            var bb = Beast();
            hide.Build(bb, Coat, dapple || pinto ? 48 : 30);
            if (pinto) PatchEdge(bb, hide, patches, white, 18, 0.09f, 0.03f);
            Fur(bb, hide, -0.1f, 0.04f, 0.64f, 0.86f, 3, 6, 0.11f, 0.03f, (t, a) => Coat(C01(t), a), 3, 0.12f, 0.9f);
            if (look.Tack) Saddlery(bb, hide, look.SaddleC);

            // ---- the neck: thick at the shoulder, arching up to the poll, the mane falling to one side, roached on the other
            var nb = Beast();
            var np = Smooth(new[] { new[] { -0.12f, 0.12f, 0.25f, 0.33f }, new[] { 0.12f, -0.02f, 0.225f, 0.28f }, new[] { 0.38f, -0.2f, 0.18f, 0.215f }, new[] { 0.6f, -0.34f, 0.155f, 0.18f } }, 12);
            SweepNeck(nb, np, coat, points);
            Vector3 At(float t, out Vector3 tan, out Vector3 crest, out float depth, out float wide)
            {
                float u = C01(t) * 12f; int i = Math.Min(11, (int)u); float f = u - i; float[] p = np[i], q = np[i + 1];
                tan = V(0, q[0] - p[0], q[1] - p[1]).Normalized(); crest = V(0, -tan.Z, tan.Y).Normalized(); if (crest.Y < 0f) crest = -crest;
                depth = Mathf.Lerp(p[3], q[3], f); wide = Mathf.Lerp(p[2], q[2], f);
                return V(0, Mathf.Lerp(p[0], q[0], f), Mathf.Lerp(p[1], q[1], f));
            }
            // each lock runs from the crest over the side of the neck
            int locks = Rich ? 15 : 8;
            for (int layer = 0; layer < 3; layer++)
                for (int k = 0; k < locks; k++)
                {
                    int q = layer * 40 + k; float t = 0.04f + 1.0f * (k + 0.33f * layer) / locks, sx = layer == 2 && k % 2 == 0 ? -1f : 1f, turn = (layer == 2 ? 0.8f : 1.75f - 0.3f * layer) * (0.8f + 0.35f * Hs(q)), slip = 0.1f + 0.12f * Hs(q, 2);
                    var pts = new Vector3[5]; var ups = new Vector3[5];
                    for (int i = 0; i < 5; i++)
                    {
                        float f = i / 4f, th = -0.12f * sx + turn * f * sx + (Hs(q, 3) - 0.5f) * 0.2f * f;
                        var c = At(t - slip * f, out _, out var crest, out float depth, out float wide);
                        ups[i] = (crest * Mathf.Cos(th) + Vector3.Right * Mathf.Sin(th)).Normalized();
                        pts[i] = c + crest * (Mathf.Cos(th) * depth) + V(Mathf.Sin(th) * wide * 1.02f, 0f, 0f) + ups[i] * (0.008f + 0.011f * layer + 0.016f * Mathf.Sin(Mathf.Pi * f) + 0.02f * f * f);
                    }
                    float w = Rich ? 0.04f : 0.07f;
                    nb.Sweep(pts, new[] { w * 0.55f, w, w * 0.95f, w * 0.62f, 0f }, new[] { 0.02f, 0.024f, 0.02f, 0.013f, 0f }, Hair((Hs(q, 1) - 0.5f) * 0.16f), Rich ? 6 : 4, ups, 2f, false, (r, m) => Hair((Hs(q, 1) - 0.5f) * 0.16f - 0.1f + 0.16f * (r / 4f) + 0.03f * layer));
                }
            if (look.Tack)       // the breast strap's upper end, and a rosette of ribbon in the mane
            {
                var c = At(0.78f, out _, out var crest, out float d, out _);
                using (nb.Of(Finish.Cloth)) for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6f; nb.Ellipsoid(c + crest * d * 0.92f + V(0.1f, 0f, 0) + V(0, Mathf.Cos(a), Mathf.Sin(a)) * 0.026f, V(0.012f, 0.02f, 0.02f), look.SaddleC, 4, 7); }
                using (nb.Of(Finish.Metal)) nb.Sphere(c + crest * d * 0.92f + V(0.112f, 0, 0), 0.014f, Palette.Gold, 4, 7);
            }

            // ---- the head: a broad forehead, a round jowl, a straight nose, a soft muzzle
            var hb = Beast();
            hb.Finishes = new() { (muzzle, Finish.Skin) };
            var skull = new Hide(20, 2.35f, (t, a) => 0.11f * Hump((t - 0.18f) / 0.17f, Pair(a, 0.93f) / 0.1f) - 0.05f * Hump((t - 0.6f) / 0.16f, Pair(a, 0.06f) / 0.1f) + 0.07f * Hump((t - 0.95f) / 0.1f, Pair(a, 0.03f) / 0.1f) + 0.03f * Hump((t - 0.45f) / 0.2f, Apart(a, 0.25f) / 0.05f),
                new[] { 0.04f, 0.04f, 0.165f, 0.18f }, new[] { 0.05f, -0.12f, 0.192f, 0.21f }, new[] { 0.015f, -0.3f, 0.15f, 0.16f }, new[] { -0.03f, -0.43f, 0.13f, 0.125f }, new[] { -0.042f, -0.53f, 0.137f, 0.122f });
            skull.Build(hb, (t, a) =>
            {
                var c = Coat(0.5f, a).Lerp(coat, dapple ? 1f : 0f).Lerp(muzzle, Step01((t - 0.72f) * 5f));
                if (dapple || look.Pattern == "solid") c = c.Lerp(points, 0.55f * Step01((t - 0.8f) * 6f));
                float w = 0.03f + 0.012f * Mathf.Sin(t * 17f);
                if (blaze && t > 0.12f) c = c.Lerp(white, Step01((w + 0.012f - Apart(a, 0.25f)) * 60f));
                if (socks) c = c.Lerp(white, Step01((1f - Mathf.Sqrt(Mathf.Pow((t - 0.3f) / 0.08f, 2f) + Mathf.Pow(Apart(a, 0.25f) / 0.035f, 2f))) * 4f));       // a star
                return c;
            }, 30);
            var lip = (blaze ? muzzle : points).Darkened(0.45f);
            Mouth(hb, skull, 1.03f, 0.2f, 0.99f, 0.51f, 0.0062f, lip);
            foreach (float s in Sides)
            {
                Nostril(hb, skull, 1.015f, 0.25f - s * 0.135f, s, 0.027f, muzzle.Darkened(0.14f), C("#33272a"));
                Eye(hb, V(s * 0.17f, 0.088f, -0.208f), V(s, 0.12f, -0.5f), 0.053f, look.Coat % 4 == 3 ? C("#5f86a8") : C("#5a3520"), coat.Darkened(0.22f), 1.12f, false, 0.12f);
                Ear(hb, V(s * 0.092f, 0.215f, 0.02f), V(s * 0.24f, 1f, -0.12f), V(-s, 0, 0), 0.21f, 0.052f, coat, Pink, 0.75f, 0f, coat.Lightened(0.35f));
            }
            // the forelock, falling between the ears down the brow
            int fl = Rich ? 11 : 6;
            for (int k = 0; k < fl; k++)
            {
                float q = k / (fl - 1f) - 0.5f, len = 0.5f * (0.75f + 0.45f * Hs(k, 5)) * (1f - 0.5f * Mathf.Abs(q));
                var pts = new Vector3[5]; var ups = new Vector3[5];
                for (int i = 0; i < 5; i++)
                {
                    float f = i / 4f; var (p, n, _) = skull.On(-0.05f + (len + 0.05f) * f, 0.25f - q * (0.16f + 0.16f * f) - 0.035f * f * f);
                    pts[i] = p + n * (0.006f + 0.018f * Mathf.Sin(Mathf.Pi * f) + 0.008f * (k % 2) + 0.012f * f); ups[i] = n;
                }
                float w = Rich ? 0.028f : 0.045f;
                hb.Sweep(pts, new[] { w * 0.7f, w, w * 0.9f, w * 0.6f, 0f }, new[] { 0.014f, 0.017f, 0.014f, 0.01f, 0f }, mane, Rich ? 6 : 4, ups, 2f, false, (r, m) => Hair((Hs(k, 6) - 0.5f) * 0.12f - 0.08f + 0.14f * (r / 4f)));
            }
            if (look.Tack)
            {
                var leather = Strapping;
                using (hb.Of(Finish.Leather))
                {
                    Band(hb, skull, 0.66f, 0.03f, 0f, 1f, 0.01f, leather);                       // the noseband
                    Band(hb, skull, 0.2f, 0.022f, 0.02f, 0.48f, 0.01f, look.SaddleC.Darkened(0.1f), 14);  // the browband, in the saddle's colour
                    foreach (float s in Sides)
                    {
                        var pts = new Vector3[7]; var up = new Vector3[7];
                        for (int i = 0; i < 7; i++) { var (p, n, _) = skull.On(Mathf.Lerp(0.18f, 0.66f, i / 6f), s < 0 ? Mathf.Lerp(0.06f, -0.03f, i / 6f) : Mathf.Lerp(0.44f, 0.53f, i / 6f)); pts[i] = p + n * 0.006f; up[i] = n; }
                        float[] w = { 0.015f, 0.015f, 0.015f, 0.015f, 0.015f, 0.015f, 0.015f }, d = { 0.006f, 0.006f, 0.006f, 0.006f, 0.006f, 0.006f, 0.006f };
                        hb.Sweep(pts, w, d, leather, 6, up);
                    }
                }
                using (hb.Of(Finish.Metal))
                    foreach (float s in Sides)
                    {
                        float a = s < 0 ? -0.03f : 0.53f; var (p, n, _) = skull.On(0.66f, a);
                        var ring = new List<Vector3>(); Vector3 u = Vector3.Up, v = n.Cross(u).Normalized(); u = v.Cross(n);
                        for (int i = 0; i <= 14; i++) ring.Add(p + n * 0.016f + (u * Mathf.Cos(Mathf.Tau * i / 14f) + v * Mathf.Sin(Mathf.Tau * i / 14f)) * 0.034f);
                        hb.Tube(ring, 0.0065f, Palette.Gold, 5, false);
                        var (p2, n2, _) = skull.On(0.2f, s < 0 ? 0.03f : 0.47f); hb.Ellipsoid(p2 + n2 * 0.01f, V(0.012f, 0.024f, 0.024f), Palette.Gold, 5, 9);
                    }
                using (hb.Of(Finish.Metal)) for (int k = 0; k < 5; k++) { var (p, n, _) = skull.On(0.2f, 0.25f + (k - 2) * 0.045f); hb.Sphere(p + n * 0.011f, 0.0085f, Palette.Gold, 4, 6); }
            }

            // ---- the tail: a full plume of locks from the dock
            var tb = Beast();
            var path = Smooth(new[] { new[] { 0f, 0.02f, -0.12f }, new[] { 0f, 0f, 0.1f }, new[] { 0f, -0.2f, 0.22f }, new[] { 0f, -0.5f, 0.24f }, new[] { 0f, -0.76f, 0.19f } }, 14);
            Vector3 Tp(int i) => V(path[i][0], path[i][1], path[i][2]);
            var tw = new float[15]; var tps = new Vector3[15];
            for (int i = 0; i < 15; i++) { tps[i] = Tp(i); tw[i] = 0.055f + 0.035f * Mathf.Sin(Mathf.Pi * i / 14f); }
            tb.Sweep(tps, tw, tw, mane.Darkened(0.12f), 8);
            for (int i = 2; i < 15; i += Rich ? 1 : 2)
            {
                var t = (tps[Math.Min(14, i + 1)] - tps[i - 1]).Normalized(); var u = t.Cross(Vector3.Right).Normalized(); int n = Rich ? 6 : 4;
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f * (i % 2)) / n; int q = i * 7 + k; var o = (Vector3.Right * Mathf.Cos(a) + u * Mathf.Sin(a)).Normalized();
                    Lock(tb, tps[i] + o * tw[i] * 0.75f, o, t, (i > 10 ? 0.3f : 0.36f) * (0.8f + 0.4f * Hs(q)), Rich ? 0.044f : 0.07f, 0.024f, Hair((Hs(q, 1) - 0.5f) * 0.16f), null, 0.06f, (Hs(q, 2) - 0.5f) * 0.45f);
                }
            }

            // ---- the legs: a muscled forearm or thigh narrowing to the knee; a slim cannon, a feathered fetlock, a banded hoof
            Mesh Upper(bool hind)
            {
                float m = hind ? 1.15f : 1f;
                var ub = Beast();
                var prof = Prof(0f, 0.16f, 0.13f * m, 0.12f, 0.165f * m, 0f, 0.158f * m, -0.13f, 0.12f, -0.27f, 0.096f, -0.345f, 0.1f, -0.385f, 0.112f, -0.42f, 0.1f, -0.455f, 0f, -0.475f);
                ub.Lathe(Vector3.Zero, prof, coat, 14, hind ? 1.25f : 1.1f, colorAt: (i, j) => coat.Lerp(points, 0.7f * C01((i - 3) / 5f)));
                return ub.ToMesh();
            }
            Mesh Shin(bool sock)
            {
                var lb = Beast();
                Color shin = sock ? white : points, up = sock ? coat : points;
                lb.Lathe(Vector3.Zero, Prof(0f, 0.055f, 0.092f, 0.03f, 0.104f, -0.005f, 0.098f, -0.045f, 0.078f, -0.085f, 0.071f, -0.16f, 0.073f, -0.225f, 0.095f, -0.27f, 0.092f, -0.305f, 0.1f, -0.345f), shin, 14, colorAt: (i, j) => up.Lerp(shin, sock ? C01((i - 3 + 0.5f * (j % 2)) / 1.5f) : 1f));
                using (lb.Of(Finish.Leather))
                    lb.Lathe(V(0, 0, -0.008f), Prof(0.098f, -0.33f, 0.116f, -0.342f, 0.118f, -0.352f, 0.126f, -0.385f, 0.127f, -0.392f, 0.14f, -0.436f, 0.143f, -0.45f, 0.134f, -0.455f, 0f, -0.455f), hoof, 16, colorAt: (i, j) => i is 1 or 2 ? hoof.Lightened(0.22f) : i == 4 ? hoof.Darkened(0.15f) : hoof);
                Cuff(lb, -0.255f, 0.09f, 0.09f, 9, 0.13f, 0.034f, sock ? white : mane.Lerp(points, 0.5f), 1, 0.24f);
                for (int k = 0; k < 4; k++) Lock(lb, V((k - 1.5f) * 0.024f, -0.225f, 0.07f), Vector3.Back, V((k - 1.5f) * 0.15f, -1f, 0.35f).Normalized(), 0.15f, 0.026f, 0.018f, sock ? white : mane.Lerp(points, 0.5f), null, 0.2f);
                return lb.ToMesh();
            }
            var plainShin = Shin(false);
            var sockShin = socks || pinto ? Shin(true) : plainShin;
            return new HorseParts(bb.ToMesh(), nb.ToMesh(), hb.ToMesh(), tb.ToMesh(), Upper(false), Upper(true), sockShin, socks ? sockShin : plainShin);
        }

        /// <summary>The neck's own shape: muscle along its sides, the windpipe's hollow, darker toward the chest.</summary>
        static void SweepNeck(MeshBuilder b, float[][] k, Color coat, Color points)
        {
            var path = new Vector3[k.Length]; var w = new float[k.Length]; var d = new float[k.Length];
            for (int i = 0; i < k.Length; i++) { path[i] = V(0, k[i][0], k[i][1]); w[i] = k[i][2]; d[i] = k[i][3]; }
            b.Sweep(path, w, d, coat, 18, null, 2.2f, true, (i, j) => coat.Lerp(points, 0.2f * C01(0.5f - 0.5f * Mathf.Sin(Mathf.Tau * j / 18f))));
        }

        /// <summary>The saddle cloth with its embroidered border and tassels, the girth, the saddle and what is tied behind it.</summary>
        static void Saddlery(MeshBuilder b, Hide h, Color cloth)
        {
            Color thread = cloth.Luminance > 0.55f ? C("#a8322c") : C("#f2d59a"), leather = Strapping, trim = cloth.Darkened(0.25f);
            // the cloth: over the back and down both sides, its hem scalloped
            const float t0 = 0.27f, t1 = 0.68f; int nu = Rich ? 26 : 10, nv = Rich ? 24 : 12;
            float A(float u, float v) { float q = 0.07f + 0.012f * Mathf.Abs(Mathf.Sin(u * Mathf.Pi * 6f)); return Mathf.Lerp(0f - q, 0.5f + q, v); }
            Vector3 On(float u, float v, float lift) { float t = Mathf.Lerp(t0, t1, u), a = A(C01(u), v); var (p, n, _) = h.On(t, a); return p + n * lift; }
            using (b.Of(Finish.Cloth))
            {
                var g = new Vector3[nu + 3, nv + 3];
                for (int i = 0; i < nu + 3; i++)
                    for (int j = 0; j < nv + 3; j++)
                    {
                        bool edge = i == 0 || j == 0 || i == nu + 2 || j == nv + 2;
                        g[i, j] = On(C01((i - 1) / (float)nu), C01((j - 1) / (float)nv), edge ? -0.004f : 0.014f + 0.003f * Mathf.Sin(i * 1.9f) * Mathf.Sin(j * 1.3f));
                    }
                Color Weave(int i, int j)
                {
                    float u = (i - 1) / (float)nu, v = (j - 1) / (float)nv, e = Mathf.Min(Mathf.Min(u, 1f - u) * 1.1f, Mathf.Min(v, 1f - v) * 1.9f);
                    return e < 0.055f ? trim : e < 0.13f ? thread.Lerp(cloth, 0.25f) : cloth;
                }
                b.Grid(g, cloth, false, Weave, (i, j) => { var p = g[i, j]; return V(0, -0.05f, p.Z); });
                if (Rich)
                    foreach (float s in Sides)
                    {
                        float v = s < 0f ? 0.12f : 0.88f;
                        for (int k = 0; k < 7; k++)      // a row of diamonds along each side
                        {
                            float u = 0.14f + 0.12f * k; var p = On(u, v, 0.02f); var n = (On(u, v, 0.05f) - p).Normalized(); var al = (On(u + 0.02f, v, 0.02f) - On(u - 0.02f, v, 0.02f)).Normalized(); var dn = n.Cross(al).Normalized();
                            b.Fan(k % 2 == 0 ? thread : trim, n, new[] { p + al * 0.034f, p + dn * 0.046f, p - al * 0.034f, p - dn * 0.046f });
                        }
                        for (int k = 0; k < 5; k++) Tassel(b, On(0.02f + 0.24f * k, s < 0f ? 0f : 1f, 0.018f), k is 0 or 4 ? 0.1f : 0.075f, thread, trim);
                    }
            }
            // the girth and a strap across the chest with a medallion
            using (b.Of(Finish.Leather))
            {
                Band(b, h, 0.44f, 0.022f, 0.5f, 1f, 0.012f, leather, 16);
                foreach (float s in Sides)
                {
                    var pts = new Vector3[8]; var ups = new Vector3[8]; var w = new float[8]; var d = new float[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float f = i / 7f, q = Mathf.Lerp(0.03f, -0.25f, f * f * 0.75f + f * 0.25f); var (p, n, _) = h.On(Mathf.Lerp(0.3f, -0.1f, Mathf.Sin(f * Mathf.Pi * 0.5f)), s < 0f ? q : 0.5f - q);
                        pts[i] = p + n * 0.007f; ups[i] = n; w[i] = 0.024f; d[i] = 0.007f;
                    }
                    b.Sweep(pts, w, d, leather, 6, ups);
                }
            }
            using (b.Of(Finish.Metal))
            {
                var (p, n, _) = h.On(-0.1f, 0.75f); b.Ellipsoid(p + n * 0.02f, V(0.045f, 0.045f, 0.02f), Palette.Gold, 7, 12); b.Sphere(p + n * 0.04f, 0.015f, cloth, 5, 8);
            }
            // the saddle: a seat dished between a pommel and a cantle, its flaps down the sides
            using (b.Of(Finish.Leather))
            {
                int R = Rich ? 17 : 9, N = Rich ? 15 : 9;
                float Top(float t) => 0.49f + 0.115f * Mathf.Pow(C01(1f - t / 0.32f), 1.7f) + 0.1f * Mathf.Pow(C01((t - 0.62f) / 0.38f), 1.6f);
                float Half(float t) => Mathf.Lerp(0.135f, 0.215f, Step01(t * 1.6f)) * (t > 0.9f ? 1f - (t - 0.9f) * 1.6f : 1f);
                var g = new Vector3[R, N];
                for (int i = 0; i < R; i++)
                {
                    float t = i / (R - 1f), z = Mathf.Lerp(-0.35f, 0.2f, t);
                    for (int j = 0; j < N; j++)
                    {
                        float q = j / (N - 1f) * 2f - 1f, aq = Mathf.Abs(q), top = Top(t);
                        g[i, j] = V(Mathf.Sign(q) * Half(t) * Mathf.Sin(Mathf.Min(1f, aq * 1.12f) * Mathf.Pi * 0.5f), aq < 0.94f ? Mathf.Lerp(top, 0.375f, Mathf.Pow(aq, 3.2f)) : 0.33f, z);
                    }
                }
                b.Grid(g, leather, false, (i, j) => i <= 1 || i >= R - 2 || j <= 1 || j >= N - 2 ? leather.Darkened(0.16f) : leather.Lightened(0.05f), (i, j) => V(0, 0.2f, g[i, j].Z));
                foreach (float s in Sides) b.Grid(Cap(g, s < 0f ? 0 : R - 1, R, N), leather.Darkened(0.2f), false, null, (i, j) => V(0, 0.4f, -0.08f));
                foreach (float s in Sides)
                {
                    // the flap, stitched round; the stirrup leather over it, with a buckle
                    var f = new Vector3[8, 8];
                    for (int i = 0; i < 8; i++)
                        for (int j = 0; j < 8; j++)
                        {
                            float v = i / 7f, u = j / 7f, w = 0.17f * (1f - 0.35f * v * v * v), t = Mathf.Lerp(0.36f, 0.56f, u) + 0.0f * w; float a = Mathf.Lerp(0.11f, -0.06f + 0.03f * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 3f), v);
                            var (p, n, _) = h.On(Mathf.Lerp(0.46f, t, w / 0.17f), s < 0f ? a : 0.5f - a); f[i, j] = p + n * 0.026f;
                        }
                    b.Grid(f, leather, false, (i, j) => i == 7 || j is 0 or 7 ? leather.Darkened(0.2f) : leather, (i, j) => V(0, 0, -0.08f));
                    b.Sweep(new[] { V(s * 0.4f, 0.26f, -0.1f), V(s * 0.436f, 0.1f, -0.1f), V(s * 0.45f, -0.06f, -0.1f) }, new[] { 0.024f, 0.024f, 0.024f }, new[] { 0.006f, 0.006f, 0.006f }, leather.Darkened(0.28f), 6, new[] { V(s, 0, 0), V(s, 0, 0), V(s, 0, 0) });
                }
                // the horn of the pommel
                b.Lathe(V(0, 0.585f, -0.325f), Prof(0f, 0.075f, 0.036f, 0.066f, 0.042f, 0.05f, 0.022f, 0.03f, 0.026f, -0.01f), leather.Darkened(0.12f), 10);
            }
            using (b.Of(Finish.Metal))
                foreach (float s in Sides)
                {
                    var iron = new List<Vector3> { V(s * 0.45f, -0.06f, -0.1f), V(s * 0.45f, -0.1f, -0.155f), V(s * 0.45f, -0.19f, -0.17f), V(s * 0.45f, -0.2f, -0.1f), V(s * 0.45f, -0.19f, -0.03f), V(s * 0.45f, -0.1f, -0.045f), V(s * 0.45f, -0.06f, -0.1f) };
                    b.Tube(iron, 0.011f, Palette.Iron.Lightened(0.15f), 6, false);
                    b.RoundBox(V(s * 0.45f, -0.198f, -0.1f), V(0.075f, 0.014f, 0.125f), 0.006f, Palette.Iron, 1);
                    b.Slab(V(s * 0.448f, 0.08f, -0.1f), Vector3.Back, V(s, 0, 0), V(0.05f, 0.036f, 0.01f), Palette.Gold, true);
                }
            // a rolled blanket tied behind the cantle
            using (b.Of(Finish.Cloth))
            {
                var roll = thread.Lerp(C("#8f7a5c"), 0.35f);
                b.Sweep(new[] { V(-0.3f, 0.36f, 0.31f), V(-0.17f, 0.445f, 0.3f), V(0, 0.468f, 0.3f), V(0.17f, 0.445f, 0.3f), V(0.3f, 0.36f, 0.31f) }, new[] { 0.068f, 0.072f, 0.072f, 0.072f, 0.068f }, new[] { 0.068f, 0.072f, 0.072f, 0.072f, 0.068f }, roll, 12, colorAt: (i, j) => i is 0 or 4 ? roll.Darkened(0.2f) : j % 4 == 0 ? roll.Darkened(0.1f) : roll);
            }
            using (b.Of(Finish.Leather))
                foreach (float s in Sides)
                {
                    var ring = new List<Vector3>();
                    for (int i = 0; i <= 12; i++) ring.Add(V(s * 0.165f, 0.445f + Mathf.Cos(Mathf.Tau * i / 12f) * 0.08f, 0.3f + Mathf.Sin(Mathf.Tau * i / 12f) * 0.08f));
                    b.Tube(ring, 0.011f, leather.Darkened(0.2f), 5, false);
                }
        }

        /// <summary>The front or the back of a saddle's dish: from its edge down to its foot.</summary>
        static Vector3[,] Cap(Vector3[,] g, int row, int R, int N)
        {
            var c = new Vector3[2, N];
            for (int j = 0; j < N; j++) { var p = g[row, j]; c[0, j] = p; c[1, j] = V(p.X * 0.96f, Mathf.Min(p.Y, 0.35f), p.Z + (row == 0 ? 0.02f : -0.02f)); }
            return c;
        }
    }
}
