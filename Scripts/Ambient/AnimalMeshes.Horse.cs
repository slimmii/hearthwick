// The horse, all of it one mesh bent by its bones (Horses/Horse.Motion.cs places them): its skin (AnimalMeshes.HorseSkin.cs) in
// the colours of its look, hooves and feathered fetlocks, a fine head, a mane and a tail of locks, and its tack: an
// embroidered saddle cloth with tassels, a saddle of stitched leather with a bedroll behind it, a bridle with brass.
// Sketched in tools/blender_sketch/horserun.py (the horse) and animallook.py (its tack).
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
        static readonly Dictionary<(int, int, string, int, bool), Baked> horses = new();

        /// <summary>A horse of this look, its vertices bound to the bones of HorseFrame.</summary>
        public static Mesh Horse(HorseLook look) => HorseOf(look).Mesh;

        /// <summary>The same, not made yet perhaps: Start builds it off the main thread.</summary>
        public static Baked HorseOf(HorseLook look)
        {
            var key = (look.Coat, look.Mane, look.Pattern, look.Tack ? look.Saddle : 0, look.Tack);
            if (!horses.TryGetValue(key, out var m)) { _ = Mat.Toon; horses[key] = m = new Baked(() => MakeHorse(look)); }
            return m;
        }

        /// <summary>What all horses have in common, their skin, worked out off the main thread (half a second).</summary>
        public static void StartHorses() => System.Threading.Tasks.Task.Run(HorseNet);

        /// <summary>A band lying round a hide at t (half its width along it), from a0 to a1 (a whole turn: a closed ring).</summary>
        static void Band(MeshBuilder b, IHide h, float t, float half, float a0, float a1, float lift, Color c, int seg = 24)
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

        static MeshBuilder MakeHorse(HorseLook look)
        {
            Color coat = look.CoatC, mane = look.ManeC, white = Palette.White, dark = coat.Darkened(0.35f);
            bool pinto = look.Pattern == "pinto", dapple = look.Pattern == "dapple", blaze = look.Pattern == "blaze", socks = look.Pattern == "socks", noble = look.Noble;
            var hoof = noble ? Palette.Hex(look.Prize ? "#e8bd55" : "#e0b04a") : dark.Darkened(0.3f);
            var points = look.Prize ? C("#a8672a") : noble ? C("#c3c8d3") : look.Pattern is "solid" or "dapple" ? coat.Darkened(0.28f) : coat;     // (its legs and muzzle run darker)
            var muzzle = look.Prize ? C("#c98f68") : noble ? C("#d9c6c4") : blaze ? white : coat.Lerp(C("#d8b7a6"), 0.45f);
            var rnd = new Random(look.Coat * 31 + look.Mane * 7 + 5);
            Color Hair(float k) => Tone(mane, k);
            bool Sock(int leg) => socks || pinto && leg % 2 == 0;

            // ---- the coat, by the place on it: lighter under the belly, darker down the legs, and its pattern
            var patches = new List<(Vector3 At, float R)>();
            if (pinto)
            {
                float[] zs = { -0.62f, -0.18f, 0.12f, 0.62f }, ys = { 1.18f, 1.28f, 0.98f, 1.2f };
                for (int i = 0; i < 8; i++) patches.Add((V(i % 2 == 0 ? -0.3f : 0.3f, ys[i / 2] + Rf(rnd, -0.14f, 0.14f), zs[i / 2] + Rf(rnd, -0.13f, 0.13f)), Rf(rnd, 0.17f, 0.3f)));
                patches.Add((V(Rf(rnd, -0.1f, 0.1f), 1.62f, -0.82f), 0.17f));
            }
            var spots = new List<(Vector3 At, float R)>();
            if (dapple || noble)
                for (int i = 0; i < 120; i++)
                {
                    float z = Mathf.Lerp(-0.5f, 0.75f, Hs(i, 1)), y = Mathf.Lerp(0.86f, 1.36f, Hs(i, 2));
                    spots.Add((V(i % 2 == 0 ? -1f : 1f, y, z), 0.03f + 0.022f * Hs(i, 3)));
                }
            Color Coat(Vector3 p)
            {
                float side = Mathf.Abs(p.X);
                var c = coat.Lerp(coat.Lightened(0.16f), Step01((0.86f - p.Y) * 5f) * Step01((p.Y - 0.66f) * 9f) * (Mathf.Abs(p.Z) < 0.4f ? 1f : 0.4f));
                c = c.Lerp(points, 0.92f * Step01((0.66f - p.Y) * 3.2f));
                if (pinto)
                {
                    float k = 0f;
                    foreach (var (at, r) in patches) k = Mathf.Max(k, 1f - (p - at).Length() / r + 0.09f * Mathf.Sin(p.Z * 31f + p.X * 9f) * Mathf.Sin(p.Y * 27f + 1f));
                    c = c.Lerp(white, Step01(k * 8f + 0.5f));
                }
                foreach (var (at, r) in spots)
                {
                    if (at.X * p.X <= 0f) continue;
                    float d = (p.Y - at.Y) * (p.Y - at.Y) + (p.Z - at.Z) * (p.Z - at.Z);
                    if (d < r * r) { c = c.Lerp(noble && !look.Prize ? C("#d3d6e0") : coat.Lightened(0.4f), 0.7f * Step01(1.7f * (1f - Mathf.Sqrt(d) / r))); break; }
                }
                if (p.Y < 0.5f)
                {
                    int leg = (p.Z < 0f ? 0 : 2) + (p.X < 0f ? 0 : 1);
                    if (Sock(leg)) c = c.Lerp(white, Step01((0.36f - p.Y + 0.025f * Mathf.Sin(p.Z * 70f) + 0.02f * Mathf.Sin(side * 90f + leg)) * 28f));
                }
                return c;
            }
            var hb = Beast();
            {
                var (net, bones) = HorseNet();
                int v0 = hb.VertexCount;
                for (int i = 0; i < net.P.Length; i++) { var p = net.P[i]; hb.Vert(p, net.N[i], Coat(p), new Vector2(p.Z * 0.9f + p.X * 0.5f, p.Y + p.X * 0.4f)); }
                for (int i = 0; i < net.I.Length; i += 3) hb.Tri(v0 + net.I[i], v0 + net.I[i + 1], v0 + net.I[i + 2]);
                int k = 0;
                hb.Skin(_ => bones[k++]);
            }
            Tuft(hb, coat);

            // ---- hooves with a paler band under the hair, and the feather over them
            for (int l = 0; l < 4; l++)
            {
                bool fore = l < 2; float s = l % 2 == 0 ? -1f : 1f, x = s * (fore ? HorseFrame.ForeX : HorseFrame.HindX); int bone = HorseFrame.Leg0 + 4 * l + 3;
                var J = fore ? HorseFrame.Fore : HorseFrame.Hind;
                var q = V(x, 0f, J[4].Z + 0.035f);
                float[] ys = { 0.092f, 0.088f, 0.078f, 0.012f, 0f, 0f }, rs = { 0.060f, 0.072f, 0.074f, 0.094f, 0.092f, 0f }, ds = { 0.030f, 0.028f, 0.024f, 0f, -0.002f, 0f };
                var g = new Vector3[6, 16];
                for (int i = 0; i < 6; i++)
                    for (int j = 0; j < 16; j++)
                    {
                        float a = Mathf.Tau * j / 16f, cs = Mathf.Cos(a);
                        g[i, j] = q + V(Mathf.Sin(a) * rs[i] * 0.92f, ys[i], ds[i] - cs * rs[i] * (cs > 0f ? 1.12f : 0.92f));
                    }
                using (hb.Of(noble ? Finish.Metal : Finish.Leather)) hb.Grid(g, hoof, true, (i, j) => i is 1 or 2 ? hoof.Lightened(0.22f) : i > 3 ? hoof.Darkened(0.2f) : hoof);
                var hair = Sock(l) ? white : mane.Lerp(points, 0.5f);
                int rows = Rich ? 3 : 1, n = Rich ? 11 : 7;
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k < n; k++)
                    {
                        float a = Mathf.Tau * (k + 0.5f * r) / n, back = C01(0.5f + 0.7f * Mathf.Sin(a));
                        Lock(hb, V(x + Mathf.Cos(a) * 0.056f, 0.195f - 0.026f * r, J[3].Z + 0.002f + Mathf.Sin(a) * 0.058f), V(Mathf.Cos(a), 0.1f, Mathf.Sin(a)).Normalized(), V(0, -1f, 0.1f * Mathf.Sin(a) - 0.12f).Normalized(),
                            0.075f + 0.06f * back, Rich ? 0.026f : 0.045f, 0.012f, Tone(hair, 0.1f * (Hs(k, r + 7 * l) - 0.5f)), null, 0.3f, 0f, false);
                    }
                hb.Skin(bone);
            }

            // ---- the mane: each lock runs from the crest over the side of the neck
            Vector3 At(float t, out Vector3 crest, out float depth, out float wide)
            {
                float u = C01(t) * 12f; int i = Math.Min(11, (int)u); float f = u - i; float[] p = neckLine[i], q = neckLine[i + 1];
                var tan = V(0, q[0] - p[0], q[1] - p[1]).Normalized(); crest = V(0, -tan.Z, tan.Y).Normalized(); if (crest.Y < 0f) crest = -crest;
                depth = Mathf.Lerp(p[3], q[3], f); wide = Mathf.Lerp(p[2], q[2], f);
                return V(0, Mathf.Lerp(p[0], q[0], f), Mathf.Lerp(p[1], q[1], f));
            }
            int locks = noble ? (Rich ? 19 : 10) : Rich ? 15 : 8;     // (the noble steed's falls long and full)
            float fall = noble ? 1.22f : 1f, loose = noble ? 1.8f : 1f;
            for (int layer = 0; layer < 3; layer++)
                for (int k = 0; k < locks; k++)
                {
                    int q = layer * 40 + k; float t = 0.16f + 0.88f * (k + 0.33f * layer) / locks, sx = layer == 2 && k % 2 == 0 ? -1f : 1f, turn = (layer == 2 ? 0.8f : 1.75f - 0.3f * layer) * fall * (0.8f + 0.35f * Hs(q)), slip = 0.1f + 0.12f * Hs(q, 2);
                    var pts = new Vector3[5]; var ups = new Vector3[5];
                    for (int i = 0; i < 5; i++)
                    {
                        float f = i / 4f, th = -0.12f * sx + turn * f * sx + (Hs(q, 3) - 0.5f) * 0.2f * f;
                        var c = At(t - slip * f, out var crest, out float depth, out float wide);
                        ups[i] = (crest * Mathf.Cos(th) + Vector3.Right * Mathf.Sin(th)).Normalized();
                        pts[i] = c + crest * (Mathf.Cos(th) * depth) + V(Mathf.Sin(th) * wide * 1.02f, 0f, 0f) + ups[i] * (0.008f + 0.011f * layer + loose * (0.016f * Mathf.Sin(Mathf.Pi * f) + 0.02f * f * f));
                    }
                    float w = Rich ? 0.04f : 0.07f;
                    hb.Sweep(pts, new[] { w * 0.55f, w, w * 0.95f, w * 0.62f, 0f }, new[] { 0.02f, 0.024f, 0.02f, 0.013f, 0f }, Hair((Hs(q, 1) - 0.5f) * 0.16f), Rich ? 6 : 4, ups, 2f, false, (r, m) => Hair((Hs(q, 1) - 0.5f) * 0.16f - 0.1f + 0.16f * (r / 4f) + 0.03f * layer));
                    if (noble && Rich && layer == 1 && k % 3 == 1)      // (a gold bead on it here and there)
                        using (hb.Of(Finish.Metal)) foreach (float f in new[] { 0f, 0.028f }) hb.Sphere(pts[2] + ups[2] * 0.022f + (pts[3] - pts[2]).Normalized() * f, 0.02f, Palette.Gold, 5, 8);
                    Vector3 root = pts[0]; float len = root.DistanceTo(pts[4]);
                    hb.Skin(p => ManeBones(p, p.DistanceTo(root) / len));
                }
            if (look.Tack && !noble)       // a rosette of ribbon in the mane
            {
                var c = At(0.78f, out var crest, out float d, out _);
                using (hb.Of(Finish.Cloth)) for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6f; hb.Ellipsoid(c + crest * d * 0.92f + V(0.1f, 0f, 0) + V(0, Mathf.Cos(a), Mathf.Sin(a)) * 0.026f, V(0.012f, 0.02f, 0.02f), look.SaddleC, 4, 7); }
                using (hb.Of(Finish.Metal)) hb.Sphere(c + crest * d * 0.92f + V(0.112f, 0, 0), 0.014f, Palette.Gold, 4, 7);
                hb.Skin(p => ManeBones(p, 0f));
            }

            // ---- the head: a broad forehead, a round jowl, a straight nose, a soft muzzle
            hb.Finishes = new() { (muzzle, Finish.Skin) };
            var poll = new Transform3D(new Basis(Vector3.Right, -HorseFrame.HeadHang), V(0, HorseFrame.NeckAt[2].Y, HorseFrame.NeckAt[2].Z));
            var headXf = hb.PushXf(poll);
            var skull = new Hide(20, 2.35f, (t, a) => 0.11f * Hump((t - 0.18f) / 0.17f, Pair(a, 0.93f) / 0.1f) - 0.05f * Hump((t - 0.6f) / 0.16f, Pair(a, 0.06f) / 0.1f) + 0.07f * Hump((t - 0.95f) / 0.1f, Pair(a, 0.03f) / 0.1f) + 0.03f * Hump((t - 0.45f) / 0.2f, Apart(a, 0.25f) / 0.05f),
                new[] { 0.04f, 0.04f, 0.165f, 0.18f }, new[] { 0.05f, -0.12f, 0.192f, 0.21f }, new[] { 0.015f, -0.3f, 0.15f, 0.16f }, new[] { -0.03f, -0.43f, 0.13f, 0.125f }, new[] { -0.042f, -0.53f, 0.137f, 0.122f });
            skull.Build(hb, (t, a) =>
            {
                var c = coat.Lerp(muzzle, Step01((t - 0.72f) * 5f));
                if (pinto) c = c.Lerp(white, Step01(4f * (0.5f - Mathf.Sqrt(Mathf.Pow((t - 0.1f) / 0.55f, 2f) + Mathf.Pow(Apart(a, 0.42f) / 0.3f, 2f)))));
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
                Eye(hb, V(s * 0.17f, 0.088f, -0.208f), V(s, 0.12f, -0.5f), 0.053f, noble && !look.Prize ? C("#33518f") : look.Coat % 4 == 3 ? C("#5f86a8") : C("#5a3520"), coat.Darkened(0.22f), 1.12f, false, 0.12f);
            }
            // the forelock, falling between the ears down the brow
            int fl = noble ? 0 : Rich ? 11 : 6;     // (the chamfron lies there)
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
                var leather = noble ? look.SaddleC : Strapping;
                if (noble) Chamfron(hb, skull, LiveryOf(look));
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
                if (!noble) using (hb.Of(Finish.Metal)) for (int k = 0; k < 5; k++) { var (p, n, _) = skull.On(0.2f, 0.25f + (k - 2) * 0.045f); hb.Sphere(p + n * 0.011f, 0.0085f, Palette.Gold, 4, 6); }
            }
            hb.Skin(HorseFrame.Head);
            foreach (float s in Sides)
            {
                Ear(hb, V(s * 0.092f, 0.215f, 0.02f), V(s * 0.24f, 1f, -0.12f), V(-s, 0, 0), 0.21f, 0.052f, coat, Pink, 0.75f, 0f, coat.Lightened(0.35f));
                hb.Skin(s < 0f ? HorseFrame.EarL : HorseFrame.EarR);
            }
            headXf.Dispose();
            hb.Finishes = null;

            // ---- the tail: a full plume of locks from the dock
            var T = HorseFrame.TailAt;
            var path = Smooth(new[] { new[] { T[0].Y, T[0].Z - 0.10f }, new[] { T[0].Y, T[0].Z }, new[] { T[1].Y, T[1].Z }, new[] { T[2].Y, T[2].Z }, new[] { T[3].Y, T[3].Z }, new[] { T[4].Y, T[4].Z } }, 16);
            var tw = new float[17]; var tps = new Vector3[17];
            for (int i = 0; i < 17; i++) { tps[i] = V(0, path[i][0], path[i][1]); tw[i] = 0.05f + 0.038f * Mathf.Sin(Mathf.Pi * i / 16f); }
            hb.Sweep(tps, tw, tw, mane.Darkened(0.12f), 8);
            for (int i = 2; i < 17; i += Rich ? 1 : 2)
            {
                var t = (tps[Math.Min(16, i + 1)] - tps[i - 1]).Normalized(); var u = t.Cross(Vector3.Right).Normalized(); int n = Rich ? 6 : 4;
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f * (i % 2)) / n; int q = i * 7 + k; var o = (Vector3.Right * Mathf.Cos(a) + u * Mathf.Sin(a)).Normalized();
                    Lock(hb, tps[i] + o * tw[i] * 0.75f, o, t, (i > 11 ? 0.3f : 0.36f) * (noble ? 1.35f : 1f) * (0.8f + 0.4f * Hs(q)), Rich ? 0.044f : 0.07f, 0.024f, Hair((Hs(q, 1) - 0.5f) * 0.16f), null, 0.06f, (Hs(q, 2) - 0.5f) * 0.45f);
                }
            }
            hb.Skin(TailBones);
            if (look.Tack && noble) NobleTack(hb, LiveryOf(look));
            else if (look.Tack) using (hb.PushXf(V(0, HorseBack.Up, 0))) Saddlery(hb, new HorseBack(), look.SaddleC);
            if (look.Tack) Reins(hb, noble ? look.SaddleC : Strapping);
            return hb;
        }

        /// <summary>A little fur on the breast, between the forelegs.</summary>
        static void Tuft(MeshBuilder b, Color coat)
        {
            if (!Rich) return;
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 6; k++)
                {
                    float x = (k + 0.5f * (r % 2) - 2.75f) * 0.045f, y = 0.98f - 0.07f * r, z = -1.05f;
                    for (int i = 0; i < 24; i++) z += Mathf.Max(0f, HorseField(V(x, y, z))) * 0.8f;
                    const float e = 0.01f;
                    var n = V(HorseField(V(x + e, y, z)) - HorseField(V(x - e, y, z)), HorseField(V(x, y + e, z)) - HorseField(V(x, y - e, z)), HorseField(V(x, y, z + e)) - HorseField(V(x, y, z - e))).Normalized();
                    Lock(b, V(x, y, z), n, V(x * 0.5f, -1f, -0.1f).Normalized(), 0.1f, 0.03f, 0.008f, Tone(coat, 0.05f * (Hs(k, r) - 0.5f)), null, 0.1f, 0f, false, 0.9f);
                }
            b.Skin(HorseBones);
        }

        /// <summary>The stirrup's tread, under a rider's boot (CharacterRig, RigPose.Ride), from HorseBack.Up: x to either side.</summary>
        static readonly Vector3 Tread = new(0.295f, 0.212f, -0.205f);

        /// <summary>The saddle cloth with its embroidered border and tassels, the girth, the saddle and what is tied behind it.</summary>
        static void Saddlery(MeshBuilder b, IHide h, Color cloth)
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
            b.Skin(HorseBones);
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
                    b.Sweep(new[] { V(s * 0.2f, 0.42f, Tread.Z), V(s * 0.27f, 0.385f, Tread.Z), V(s * (Tread.X - 0.01f), Tread.Y + 0.145f, Tread.Z) }, new[] { 0.024f, 0.024f, 0.02f }, new[] { 0.006f, 0.006f, 0.006f }, leather.Darkened(0.28f), 6, new[] { V(s, 1f, 0), V(s, 0.6f, 0), V(s, 0, 0) });
                }
                // the horn of the pommel
                b.Lathe(V(0, 0.585f, -0.325f), Prof(0f, 0.075f, 0.036f, 0.066f, 0.042f, 0.05f, 0.022f, 0.03f, 0.026f, -0.01f), leather.Darkened(0.12f), 10);
            }
            using (b.Of(Finish.Metal))
                foreach (float s in Sides)
                {
                    // (across the boot, an arch from side to side of it)
                    Vector3 At(float x, float y) => V(s * (Tread.X + x), Tread.Y + y, Tread.Z);
                    var iron = new List<Vector3> { At(-0.068f, 0f), At(-0.07f, 0.05f), At(-0.045f, 0.115f), At(0f, 0.148f), At(0.045f, 0.115f), At(0.07f, 0.05f), At(0.068f, 0f) };
                    b.Tube(iron, 0.0105f, Palette.Iron.Lightened(0.15f), 6, false);
                    b.RoundBox(At(0f, 0f), V(0.15f, 0.016f, 0.075f), 0.006f, Palette.Iron, 1);
                    b.Slab(V(s * 0.285f, 0.385f, Tread.Z), Vector3.Back, V(s, 0.5f, 0).Normalized(), V(0.05f, 0.036f, 0.01f), Palette.Gold, true);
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
            b.Skin(HorseFrame.Loin);
        }

        /// <summary>The reins as they lie on its neck, from the bit to where a rider picks them up, and over it to the other side.</summary>
        static void Reins(MeshBuilder b, Color leather)
        {
            const int n = HorseFrame.ReinJoints;
            var strap = leather.Darkened(0.15f);
            for (int side = 0; side < 2; side++)
            {
                var pts = new Vector3[n]; var ups = new Vector3[n]; var w = new float[n]; var d = new float[n];
                for (int k = 0; k < n; k++)
                {
                    var p = HorseFrame.ReinRest[side * n + k]; pts[k] = V(p.X, p.Y, p.Z);
                    ups[k] = k < 6 ? V(side == 0 ? -1f : 1f, 0.15f, 0) : k == 6 ? V(side == 0 ? -0.6f : 0.6f, 0.8f, 0) : Vector3.Up; w[k] = 0.011f; d[k] = 0.0045f;
                }
                using (b.Of(Finish.Leather)) b.Sweep(pts, w, d, strap, 5, ups);
                b.Skin(p =>
                {
                    int best = 0;
                    for (int k = 1; k < n; k++) if (p.DistanceSquaredTo(pts[k]) < p.DistanceSquaredTo(pts[best])) best = k;
                    return MeshBuilder.Bones.One(HorseFrame.Rein0 + side * n + best);
                });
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
