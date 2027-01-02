// What stands along the Long Slide (sketched in tools/blender_sketch/sledlook.py): the sled with its curled runners; Signe's log shed by the finish, its
// gables great runners that curl up over the eaves, sleds on its back wall; the fire basket; the board with the best times between two runners;
// the finish, two runners five metres tall with a chequered cloth between them; the start, the same but lower; the flags one passes between; the ramps
// of packed snow on logs; wands and lanterns along the edges. Signe's place is in its own frame (SledPlace: -z looks at the run, +x is toward the finish).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Sledding.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Sledding
{
    static class SledMeshes
    {
        static readonly Color Madder = Palette.Hex("#c8473a"), Blue = Palette.Hex("#2f7f8f"), Honey = Palette.Hex("#f0b93a"), Chalk = Palette.Hex("#f4eedd"), Ink = Palette.Hex("#31405e"), Gilt = Palette.Hex("#e8b94c"), Snow = Palette.Hex("#eef3f8"), Packed = Palette.Hex("#b8c9dd"), Ice = Palette.Hex("#bcdcf0");
        static readonly Color Bark = Palette.Hex("#6b4a30"), Bare = Palette.Hex("#c99a63"), Oak = Palette.Hex("#8a5a34"), Dark = Palette.Hex("#5f3d24"), Light = Palette.Hex("#b98350"), Slate = Palette.Hex("#2f4640"), Stone = Palette.Hex("#8f8a80"), Wool = Palette.Hex("#d8cdb8"), Moss = Palette.Hex("#5f8a4a"), Plum = Palette.Hex("#8a4a7a");
        static readonly Vector3 Z = Vector3.Back;
        /// <summary>The sleds' paints: their runners and their cushion.</summary>
        public static readonly (Color Wood, Color Pad)[] Paints = { (Madder, Blue), (Blue, Madder), (Honey, Ink), (Ink, Honey), (Moss, Chalk), (Plum, Honey) };

        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);
        static float[] Taper(float a, float b, int n) { var w = new float[n]; for (int i = 0; i < n; i++) w[i] = Mathf.Lerp(a, b, i / (n - 1f)); return w; }
        static void Cap(MeshBuilder b, Vector3 c, float w, float h, float d) { using (b.Of(Finish.Plain)) b.RoundBox(c, V(w, h, d), h * 0.48f, Snow, N(2, 1)); }

        /// <summary>A snowflake painted on a face that looks along n.</summary>
        static void Flake(MeshBuilder b, Vector3 c, Vector3 u, Vector3 v, Vector3 n, float r, Color col, float t)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Pi * k / 3f; var d = u * Mathf.Cos(a) + v * Mathf.Sin(a); var o = c + n * (t + 0.001f * k);
                b.Beam(o - d * r, o + d * r, r * 0.22f, 0.004f, col);
                if (!Rich) continue;
                foreach (int s in Sides)
                    foreach (int q in Sides) { var w = u * Mathf.Cos(a + q * 0.9f) + v * Mathf.Sin(a + q * 0.9f); var e = o + d * (s * r * 0.62f); b.Beam(e, e + w * (s * r * 0.3f), r * 0.14f, 0.003f, col); }
            }
        }

        // ---------------------------------------------------------------- the sled

        /// <summary>How high one sits on it, and where the feet are.</summary>
        public const float SeatTop = 0.31f, SeatAt = 0.16f;

        static void Runner(MeshBuilder b, float x, Color col)
        {
            int n = N(26, 12);
            var p = Fittings.Smooth(new[] { V(x, 0.05f, 0.62f), V(x, 0.035f, 0.2f), V(x, 0.035f, -0.3f), V(x, 0.07f, -0.52f), V(x, 0.2f, -0.69f), V(x, 0.36f, -0.71f), V(x, 0.43f, -0.61f), V(x, 0.37f, -0.54f) }, n + 1);
            using (b.Of(Finish.Wood)) b.Sweep(p, Taper(0.036f, 0.028f, p.Length), Taper(0.055f, 0.035f, p.Length), col, N(8, 5));
            using (b.Of(Finish.Metal))
            {
                int m = p.Length * 4 / 7; var q = new Vector3[m]; for (int i = 0; i < m; i++) q[i] = p[i] + V(0, -0.034f, 0);
                b.Sweep(q, Same(0.03f, m), Same(0.012f, m), Fittings.Steel, N(6, 4));
                b.Sphere(p[^1], 0.036f, Gilt, N(7, 4), N(10, 6));
            }
        }

        /// <summary>A sled, its front at -z, the snow at y = 0.</summary>
        public static MeshBuilder Sled(int paint) { var b = new MeshBuilder(); AddSled(b, paint); return b; }
        static void AddSled(MeshBuilder b, int paint)
        {
            var (col, pad) = Paints[paint % Paints.Length];
            foreach (int s in Sides)
            {
                Runner(b, s * 0.24f, col);
                using (b.Of(Finish.Wood))
                {
                    foreach (float z in new[] { 0.44f, 0f, -0.38f }) b.Sweep([V(s * 0.24f, 0.06f, z), V(s * 0.235f, 0.14f, z), V(s * 0.22f, 0.225f, z)], [0.022f, 0.017f, 0.024f], [0.03f, 0.02f, 0.03f], Light, N(7, 4));
                    b.RoundBox(V(s * 0.236f, 0.165f, 0.03f), V(0.02f, 0.075f, 0.8f), 0.008f, col, 1);
                    foreach (float z in new[] { 0.22f, -0.19f }) Flake(b, V(s * 0.246f, 0.165f, z), Z, Y, X * s, 0.032f, Chalk, 0.0025f);
                }
            }
            using (b.Of(Finish.Wood))
            {
                foreach (float z in new[] { 0.44f, 0f, -0.38f }) b.RoundBox(V(0, 0.221f, z), V(0.53f, 0.035f, 0.05f), 0.012f, Oak, 1);
                for (int i = 0; i < 5; i++) { float x = (i - 2) * 0.092f; b.RoundBox(V(x, 0.252f, 0.05f - 0.012f * Math.Abs(i - 2)), V(0.078f, 0.024f, 1.14f - 0.05f * Math.Abs(i - 2)), 0.01f, Tone(Bare, 0.1f * (H(i, 3) - 0.5f)), 1); }
                b.Cylinder(V(-0.28f, 0.33f, -0.7f), V(0.28f, 0.33f, -0.7f), 0.02f, 0.02f, Oak, N(8, 5));
            }
            using (b.Of(Finish.Cloth))
            {
                b.RoundBox(V(0, 0.291f, 0.24f), V(0.4f, 0.056f, 0.52f), 0.027f, pad, N(3, 1));
                foreach (float z in new[] { 0.03f, 0.45f }) b.RoundBox(V(0, 0.291f, z), V(0.408f, 0.062f, 0.03f), 0.012f, Gilt, 1);
                var w = Fittings.Smooth(new[] { V(-0.2f, 0.34f, -0.69f), V(-0.17f, 0.42f, -0.45f), V(-0.09f, 0.5f, -0.24f), V(0, 0.52f, -0.17f), V(0.09f, 0.5f, -0.24f), V(0.17f, 0.42f, -0.45f), V(0.2f, 0.34f, -0.69f) }, N(19, 9));
                b.Rope(w, 0.009f, Chalk, N(5, 4));
            }
            using (b.Of(Finish.Metal)) foreach (int s in Sides) b.Sphere(V(s * 0.1f, 0.3f, -0.7f), 0.026f, Gilt, N(6, 4), N(9, 6));
        }

        // ---------------------------------------------------------------- the great runners

        /// <summary>A runner stood on end, h high, curling over at the top toward the middle (side: where that is).</summary>
        static Vector3[] Great(MeshBuilder b, float x, float h, int side, Color col, float w, bool heap = true)
        {
            var p = Fittings.Smooth(new[] { V(x, -0.6f, 0), V(x, h * 0.35f, 0), V(x, h * 0.7f, 0), V(x + side * 0.1f, h * 0.88f, 0), V(x + side * 0.55f, h, 0), V(x + side * 1.1f, h * 0.97f, 0), V(x + side * 1.3f, h * 0.86f, 0), V(x + side * 1.08f, h * 0.79f, 0) }, N(33, 17));
            int n = p.Length, k = n / 8;
            var q = new Vector3[n - k]; float[] qw = new float[n - k], qd = new float[n - k];
            for (int i = k; i < n; i++)
            {
                float f = i / (n - 1f);
                q[i - k] = p[i] + (p[Math.Min(n - 1, i + 1)] - p[i - 1]).Normalized().Cross(Z) * (-side * w * 0.66f * (1f - 0.4f * f));
                qw[i - k] = 0.05f; qd[i - k] = w * 0.5f * (1f - 0.35f * f);
            }
            using (b.Of(Finish.Wood))
            {
                // (the sweep's width lies across the runner, its depth along z)
                b.Sweep(p, Taper(w, w * 0.55f, n), Taper(w * 0.62f, w * 0.4f, n), col, N(8, 5), Same3(Z, n));
                b.Sweep(q, qw, qd, Gilt, N(6, 4), Same3(Z, n - k));
                b.Sphere(p[^1], w * 0.62f, Gilt, N(8, 5), N(12, 7));
                for (int i = 0; i < 5; i++) b.RoundBox(V(x, h * (0.1f + 0.12f * i), 0), V(w * 2.3f, 0.1f, w * 1.5f), 0.03f, (i & 1) == 1 ? Chalk : Ink, 1);
                foreach (int s in Sides) Flake(b, V(x, h * 0.67f, s * w * 0.62f), X, Y, Z * s, w * 0.72f, Chalk, 0.004f);
            }
            Cap(b, V(x + side * 0.6f, h + w * 0.72f, 0), 0.95f, 0.17f, w * 1.3f);
            if (heap) using (b.Of(Finish.Plain)) b.Lump(V(x, -0.05f, 0), V(w * 2.4f, w * 1.6f, w * 2.4f), Snow, (int)(x * 10f) + 40, N(2, 1), 0.12f);
            return p;
        }
        static Vector3[] Same3(Vector3 v, int n) { var a = new Vector3[n]; Array.Fill(a, v); return a; }

        static void Bunting(MeshBuilder b, Vector3 a, Vector3 c, float sag, int n, Color[] cols, float size)
        {
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) p[i] = a.Lerp(c, i / (float)n) - Y * (sag * Mathf.Sin(Mathf.Pi * i / n));
            b.Rope(p, 0.018f, Chalk, N(5, 4));
            using var _ = b.Of(Finish.Cloth);
            for (int i = 0; i < n; i++)
            {
                var m = (p[i] + p[i + 1]) * 0.5f; var d = (p[i + 1] - p[i]) * 0.44f; var col = cols[i % cols.Length]; var o = Z * (0.06f * (H(i, 7) - 0.5f));
                foreach (int s in Sides) { var t = Z * (0.004f * s); b.Fan(s > 0 ? col : col.Darkened(0.1f), Z * s, [m - d + t, m + d + t, m - Y * size + o + t]); }
            }
        }
        static readonly Color[] Gay = { Madder, Chalk, Blue, Honey };

        /// <summary>The finish: half as wide as FinishHalf, its middle on the run. One goes through it along -z.</summary>
        public const float FinishHalf = 7.4f, FinishHigh = 5.4f, StartHalf = 5.6f, StartHigh = 3.5f;
        public static readonly Vector3 FinishLamp = new(FinishHalf - 1.06f, FinishHigh * 0.79f - 0.42f, 0f), StartLamp = new(StartHalf - 1.06f, StartHigh * 0.79f - 0.36f, 0f);

        public static MeshBuilder Finish_()
        {
            var b = new MeshBuilder();
            const float hw = FinishHalf, h = FinishHigh;
            foreach (int s in Sides)
            {
                var p = Great(b, s * hw, h, -s, Madder, 0.26f);
                b.HangingLantern(p[^1] - Y * 0.14f, 0.1f, 1.25f);
                Log(b, V(s * hw, 1.9f, 0.1f), V(s * (hw + 0.5f), -0.5f, 1.5f), 0.09f, Bark, 5 + s, false, false); Log(b, V(s * hw, 1.9f, -0.1f), V(s * (hw + 0.5f), -0.5f, -1.5f), 0.09f, Bark, 15 + s, false, false);
            }
            float y = h * 0.84f; int n = N(28, 14), rows = 3; const float c = 0.36f;
            Vector3 At(int i, int j) { float t = i / (float)n; return V(Mathf.Lerp(-hw + 0.1f, hw - 0.1f, t), y - 0.3f * Mathf.Sin(Mathf.Pi * t) - j * c, 0.07f * Mathf.Sin(t * 19f) * (j / (float)rows) + 0.02f); }
            var top = new Vector3[n + 1]; for (int i = 0; i <= n; i++) top[i] = At(i, 0);
            b.Rope(top, 0.03f, Chalk, N(6, 4));
            using (b.Of(Finish.Cloth))
                foreach (int s in Sides)
                    for (int i = 0; i < n; i++)
                        for (int j = 0; j < rows; j++) { var o = Z * (0.004f * s); b.Quad(At(i, j) + o, At(i + 1, j) + o, At(i + 1, j + 1) + o, At(i, j + 1) + o, ((i + j) & 1) == 1 ? Chalk : Ink, Z * s); }
            Bunting(b, At(0, rows), At(n, rows), 0.3f, N(30, 15), Gay, 0.26f);
            // the bell that is rung for who is down first, on a beam over the middle of the cloth
            using (b.Of(Finish.Wood)) b.RoundBox(V(0, y - 0.12f, 0), V(1.1f, 0.16f, 0.2f), 0.05f, Oak, N(2, 1));
            using (b.Of(Finish.Metal)) foreach (int s in Sides) Turn(b, V(0, y - 0.62f, s * 0.24f), Gilt, N(16, 8), 0.2f, 0f, 0.17f, 0.05f, 0.13f, 0.18f, 0.1f, 0.29f, 0f, 0.34f);
            Cap(b, V(0, y + 0.005f, 0), 1.14f, 0.1f, 0.28f);
            return b;
        }

        public static MeshBuilder Start()
        {
            var b = new MeshBuilder();
            foreach (int s in Sides) { var p = Great(b, s * StartHalf, StartHigh, -s, Blue, 0.2f); b.HangingLantern(p[^1] - Y * 0.11f, 0.08f, 1f); }
            Bunting(b, V(-StartHalf + 0.1f, StartHigh * 0.8f, 0), V(StartHalf - 0.1f, StartHigh * 0.8f, 0), 0.35f, N(24, 14), Gay, 0.34f);
            return b;
        }

        // ---------------------------------------------------------------- the flags

        /// <summary>A pair of flags so far apart (half), their cloth blown outward; colour 0 or 1.</summary>
        public static MeshBuilder Pair(float half, int colour)
        {
            var b = new MeshBuilder();
            var col = colour == 0 ? Madder : Blue;
            foreach (int side in Sides)
            {
                float x = side * half;
                using (b.Of(Finish.Wood))
                {
                    b.Cylinder(V(x, -0.5f, 0), V(x, 2.1f, 0), 0.032f, 0.02f, Chalk, N(8, 5));
                    for (int i = 0; i < 4; i++) b.Cylinder(V(x, 0.3f + 0.42f * i, 0), V(x, 0.48f + 0.42f * i, 0), 0.036f, 0.034f, col, N(8, 5));
                }
                using (b.Of(Finish.Metal)) b.Sphere(V(x, 2.14f, 0), 0.055f, Gilt, N(7, 4), N(10, 6));
                int n = N(7, 3);
                (Vector3 Up, Vector3 Lo) G(int i) { float t = i / (float)n, h = 0.66f * (1f - t) + 0.02f, o = 0.07f * Mathf.Sin(t * 5f), px = x + side * (0.02f + 0.92f * t); return (V(px, 2.04f - 0.1f * t, o), V(px, 2.04f - 0.1f * t - h, o)); }
                using (b.Of(Finish.Cloth))
                    for (int i = 0; i < n; i++) foreach (int s in Sides) { var (a, l) = G(i); var (c, m) = G(i + 1); var o = Z * (0.004f * s); b.Quad(a + o, c + o, m + o, l + o, i * 7 / n is 2 or 3 ? Chalk : s > 0 ? col : col.Darkened(0.08f), Z * s); }
                using (b.Of(Finish.Plain)) b.Lump(V(x, -0.04f, 0), V(0.2f, 0.16f, 0.2f), Snow, 9 + side, 1, 0.14f);
            }
            return b;
        }

        // ---------------------------------------------------------------- the ramps

        /// <summary>A ramp: snow(s, d) is where the run's snow is, so far along it (0 at its foot) and so far to the right of the middle.</summary>
        public static MeshBuilder Ramp(SledRamp r, Func<float, float, Vector3> snow)
        {
            var b = new MeshBuilder();
            Vector3 P(float s, float d, float up = 0f) => snow(s, d) + Y * (SledRun.Lift(r, r.S - r.Length + Mathf.Clamp(s, 0f, r.Length)) + up);
            float hw = r.HalfW, len = r.Length;
            int n = 14, m = 10;
            var g = new Vector3[n + 1, m + 1];
            for (int j = 0; j <= n; j++) for (int i = 0; i <= m; i++) g[j, i] = P(len * j / n, Mathf.Lerp(-hw, hw, i / (float)m), i == 0 || i == m ? -0.05f : 0.02f);
            using (b.Of(Finish.Plain)) b.Grid(g, Packed, colorAt: (j, i) => Snow.Lerp(Packed, i > 1 && i < m - 1 ? 0.75f : 0.15f), inside: (j, i) => g[j, i] - Y);
            foreach (int q in Sides)
            {
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.1f + 0.29f * k, t = 0f;
                    while (t < 1f && r.Height * t * (0.45f + 0.55f * t) < y + 0.1f) t += 0.02f;
                    if (t < 0.95f) Log(b, snow(len * t, q * (hw + 0.02f)) + Y * y, snow(len + 0.12f, q * (hw + 0.02f)) + Y * y, 0.15f, Bark, 11 + k + q);
                }
                var foot = snow(len - 0.05f, q * hw);
                using (b.Of(Finish.Wood))
                {
                    b.Cylinder(foot - Y * 0.5f, foot + Y * 2.3f, 0.062f, 0.05f, Chalk, N(9, 6));
                    for (int i = 0; i < 3; i++) b.Cylinder(foot + Y * (1.35f + 0.3f * i), foot + Y * (1.5f + 0.3f * i), 0.066f, 0.063f, Madder, N(9, 6));
                }
                using (b.Of(Finish.Metal)) b.Sphere(foot + Y * 2.36f, 0.09f, Gilt, N(7, 4), N(10, 6));
            }
            for (int k = 0; k < 4; k++) Log(b, snow(len - 0.03f, -hw - 0.1f) + Y * (0.1f + 0.285f * k), snow(len - 0.03f, hw + 0.1f) + Y * (0.1f + 0.285f * k), 0.148f, Bark, 21 + k);
            // three arrows dyed into the snow
            using (b.Of(Finish.Plain))
                for (int k = 0; k < 3; k++)
                {
                    float s = 2.3f + 1.5f * k;
                    foreach (int q in Sides)
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i / 4f, c = (i + 1) / 4f;
                            b.Quad(P(s + 0.55f - 0.75f * a, q * 1.15f * a, 0.032f), P(s + 0.55f - 0.75f * c, q * 1.15f * c, 0.032f), P(s + 0.15f - 0.75f * c, q * 1.15f * c, 0.032f), P(s + 0.15f - 0.75f * a, q * 1.15f * a, 0.032f), Madder, Y);
                        }
                }
            return b;
        }

        /// <summary>What one bumps into of it: triangles, in the same frame.</summary>
        public static Vector3[] RampFaces(SledRamp r, Func<float, float, Vector3> snow)
        {
            var f = new List<Vector3>();
            Vector3 P(float s, float d, bool up) => snow(s, d) + Y * (up ? SledRun.Lift(r, r.S - r.Length + s) + 0.02f : -0.5f);
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { f.Add(a); f.Add(b); f.Add(c); f.Add(a); f.Add(c); f.Add(d); }
            const int n = 8; float w = r.HalfW;
            for (int i = 0; i < n; i++)
            {
                float a = r.Length * i / n, c = r.Length * (i + 1) / n;
                Quad(P(a, -w, true), P(c, -w, true), P(c, w, true), P(a, w, true));
                foreach (int q in Sides) Quad(P(a, q * w, true), P(c, q * w, true), P(c, q * w, false), P(a, q * w, false));
            }
            Quad(P(r.Length, -w, true), P(r.Length, w, true), P(r.Length, w, false), P(r.Length, -w, false));
            return f.ToArray();
        }

        // ---------------------------------------------------------------- along the edges

        /// <summary>A wand with a red rag, or with a lantern (which hangs toward -x).</summary>
        public static MeshBuilder Wand(bool lantern)
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood))
            {
                if (lantern) b.Sweep([V(0, -0.4f, 0), V(0, 0.8f, 0), V(-0.02f, 1.75f, 0), V(-0.1f, 2f, 0), V(-0.3f, 2.04f, 0)], [0.034f, 0.03f, 0.024f, 0.02f, 0.014f], [0.034f, 0.03f, 0.024f, 0.02f, 0.014f], Bark, N(7, 4));
                else b.Sweep([V(0, -0.4f, 0), V(0.01f, 0.7f, 0), V(0.05f, 1.55f, 0)], [0.024f, 0.02f, 0.012f], [0.024f, 0.02f, 0.012f], Bark, N(6, 4));
            }
            if (lantern) { b.HangingLantern(V(-0.28f, 2.03f, 0), 0.06f, 0.95f); return b; }
            using (b.Of(Finish.Cloth))
            {
                b.Cylinder(V(0.026f, 1.1f, 0), V(0.037f, 1.3f, 0), 0.03f, 0.028f, Madder, N(7, 4));
                foreach (int s in Sides) b.Fan(s > 0 ? Madder : Madder.Darkened(0.1f), Z * s, [V(0.05f, 1.3f, 0.004f * s), V(0.34f, 1.19f, 0.004f * s), V(0.05f, 1.1f, 0.004f * s)]);
            }
            return b;
        }

        // ---------------------------------------------------------------- Signe's place

        const float SX = 2.7f, Z0 = 3.1f, Z1 = 6f, Eave = 2.62f, RidgeZ = 4.5f, Ridge = 3.85f, FrontZ = 2.5f, BackZ = 6.5f;
        public static readonly Vector3 ShedLamp = new(1.5f, 2f, Z0 - 0.35f);
        /// <summary>What one bumps into of the shed (in the place's frame).</summary>
        public static IEnumerable<(Vector3 At, Vector3 Size)> ShedSolid()
        {
            yield return (V(0, 1.25f, Z1), V(2 * SX + 0.5f, 2.6f, 0.3f));
            foreach (int s in Sides) { yield return (V(s * SX, 1.25f, 4.55f), V(0.3f, 2.6f, 3.1f)); yield return (V(s * 2.55f, 1.3f, Z0 - 0.2f), V(0.22f, 2.6f, 0.22f)); }
            yield return (V(0, 0.03f, 4.5f), V(5.2f, 0.18f, 2.9f));
            yield return (V(1.9f, 0.5f, 4.2f), V(0.7f, 0.9f, 1.5f));
            yield return (V(-1.9f, 0.3f, 4.1f), V(0.5f, 0.55f, 1.7f));
        }

        static Vector3 Roof(float x, float t) => t <= 1f ? V(x, Mathf.Lerp(Eave, Ridge, t), Mathf.Lerp(FrontZ, RidgeZ, t)) : V(x, Mathf.Lerp(Ridge, Eave + 0.05f, t - 1f), Mathf.Lerp(RidgeZ, BackZ, t - 1f));

        /// <summary>Open to the run: log walls, a floor, sleds on the back wall, a bench and the table where the runners are waxed.</summary>
        public static MeshBuilder Shed()
        {
            var b = new MeshBuilder();
            for (int k = 0; k < 10; k++)
            {
                float y = 0.13f + 0.245f * k;
                Log(b, V(-SX - 0.25f, y, Z1), V(SX + 0.25f, y, Z1), 0.135f, Bark, k);
                foreach (int s in Sides) Log(b, V(s * SX, y + 0.12f, Z1 + 0.25f), V(s * SX, y + 0.12f, Z0 - 0.02f), 0.13f, Bark, 20 + k + s);
            }
            // (the gables)
            using (b.Of(Finish.Wood))
            {
                foreach (int s in Sides)
                    for (int i = 0; i < N(14, 7); i++)
                    {
                        int q = N(14, 7); float w = (BackZ - FrontZ - 0.5f) / q, z = FrontZ + 0.25f + w * (i + 0.5f), t = z <= RidgeZ ? (z - FrontZ) / (RidgeZ - FrontZ) : 1f + (z - RidgeZ) / (BackZ - RidgeZ), top = Roof(0, t).Y - 0.1f;
                        if (top > 2.62f) b.Box(V(s * SX, (top + 2.55f) * 0.5f, z), V(0.06f, top - 2.55f, w - 0.015f), Tone(Oak, 0.2f * (H(i, 61 + s) - 0.5f)));
                    }
                b.RoundBox(V(0, 0.03f, 4.5f), V(5.2f, 0.1f, 2.9f), 0.03f, Dark, 1);
                int fl = N(18, 9);
                for (int i = 0; i < fl; i++) b.RoundBox(V(-2.59f + 5.18f * (i + 0.5f) / fl, 0.1f, 4.5f), V(5.18f / fl - 0.018f, 0.035f, 2.86f), 0.01f, Tone(Light, 0.16f * (H(i, 4) - 0.5f)), 1);
                // shakes
                int across = N(16, 8);
                for (int side = 0; side < 2; side++)
                    for (int r = 0; r < 6; r++)
                        for (int i = 0; i < across; i++)
                        {
                            float a = side == 0 ? 0f : 2f, c = 1f; var q = (Roof(0, c) - Roof(0, a)).Normalized(); var up = q.Cross(X); if (up.Y < 0f) up = -up;
                            var p = Roof(Mathf.Lerp(-SX - 0.5f, SX + 0.5f, (i + 0.5f + 0.25f * (r & 1)) / (across + 0.25f)), a + (c - a) * (r / 6f + 0.09f)) + up * (0.03f + 0.012f * (i & 1) + 0.004f * (r & 1));
                            b.Slab(p, q, up, V(0.46f, (2 * SX + 1f) / across * 0.97f, 0.035f), Tone(Dark, 0.2f * (H(i, r + 9 * side) - 0.4f)));
                        }
                foreach (int s in Sides)
                {
                    float x = s * (SX + 0.5f);
                    var p = Fittings.Smooth(new[] { V(x, Eave + 0.15f, BackZ + 0.1f), V(x, Ridge - 0.12f, RidgeZ + 0.1f), V(x, Ridge + 0.1f, RidgeZ - 0.05f), V(x, Eave + 0.72f, FrontZ + 0.9f), V(x, Eave + 0.05f, FrontZ + 0.05f), V(x, Eave - 0.12f, FrontZ - 0.45f), V(x, Eave + 0.12f, FrontZ - 0.85f), V(x, Eave + 0.48f, FrontZ - 0.78f), V(x, Eave + 0.5f, FrontZ - 0.5f) }, N(33, 17));
                    int n = p.Length; var up = Same3(X, n); var o = new Vector3[n]; for (int i = 0; i < n; i++) o[i] = p[i] + X * (s * 0.045f);
                    b.Sweep(p, Taper(0.13f, 0.05f, n), Same(0.05f, n), Madder, N(8, 5), up); b.Sweep(o, Taper(0.05f, 0.022f, n), Same(0.018f, n), Gilt, N(6, 4), up);
                    b.Sphere(p[^1], 0.11f, Gilt, N(8, 5), N(12, 7));
                    // the posts before it, with an arm up to the beam
                    b.TurnedPost(V(s * 2.55f, 0f, Z0 - 0.2f), 2.5f, 0.1f, Chalk);
                    b.Sweep([V(s * 2.55f, 1.8f, Z0 - 0.2f), V(s * 2.3f, 2.25f, Z0 - 0.2f), V(s * 1.85f, 2.5f, Z0 - 0.2f)], Same(0.06f, 3), Same(0.06f, 3), Oak, N(7, 4));
                }
                b.RoundBox(V(0, 2.56f, Z0 - 0.2f), V(5.5f, 0.18f, 0.2f), 0.04f, Oak, N(2, 1));
                // the bench, the table
                b.RoundBox(V(-1.9f, 0.5f, 4.1f), V(0.5f, 0.06f, 1.7f), 0.02f, Bare, 1); foreach (float z in new[] { 3.45f, 4.75f }) b.RoundBox(V(-1.9f, 0.29f, z), V(0.4f, 0.38f, 0.08f), 0.02f, Oak, 1);
                b.RoundBox(V(1.9f, 0.88f, 4.2f), V(0.7f, 0.07f, 1.5f), 0.02f, Bare, 1); foreach (float x in new[] { 1.65f, 2.15f }) foreach (float z in new[] { 3.6f, 4.8f }) b.Cylinder(V(x, 0.1f, z), V(x, 0.86f, z), 0.045f, 0.04f, Dark, N(8, 5));
            }
            using (b.Of(Finish.Gloss)) for (int i = 0; i < 4; i++) b.Cylinder(V(1.72f + 0.1f * i, 0.915f, 3.7f + 0.1f * (i & 1)), V(1.72f + 0.1f * i, 1.02f + 0.04f * (i % 3), 3.7f + 0.1f * (i & 1)), 0.04f, 0.036f, i switch { 0 => Cream, 1 => Honey, 2 => Madder, _ => Blue }, N(9, 6));
            using (b.Of(Finish.Metal)) Turn(b, V(1.95f, 0.915f, 4.5f), Fittings.Copper, N(12, 7), 0f, 0f, 0.13f, 0f, 0.17f, 0.1f, 0.15f, 0.2f, 0.06f, 0.24f, 0f, 0.25f);
            Bunting(b, V(-2.4f, 2.46f, Z0 - 0.33f), V(2.4f, 2.46f, Z0 - 0.33f), 0.16f, N(14, 8), Gay, 0.24f);
            b.HangingLantern(V(ShedLamp.X, 2.48f, Z0 - 0.2f), 0.18f, 1f); b.HangingLantern(V(-ShedLamp.X, 2.48f, Z0 - 0.2f), 0.18f, 1f);
            for (int i = 0; i < 3; i++)
                using (b.PushXf(new Transform3D(new Basis(Y, Mathf.Pi) * new Basis(X, Mathf.Pi * 0.5f), V(-1.3f + 1.3f * i, 1.3f, 5.84f)))) AddSled(b, i switch { 0 => 1, 1 => 2, _ => 0 });
            return b;
        }

        /// <summary>The quilt of snow on its roof and the icicles along its eaves.</summary>
        public static MeshBuilder ShedSnow()
        {
            var b = new MeshBuilder();
            int m = N(22, 10), n = N(12, 6); var g = new Vector3[m + 1, n + 1];
            for (int i = 0; i <= m; i++)
                for (int j = 0; j <= n; j++)
                {
                    float fi = 22f * i / m, fj = 12f * j / n, e = Mathf.Min(1f, Mathf.Min(Mathf.Min(fi, 22f - fi) / 1.6f, Mathf.Min(fj, 12f - fj) / 1.3f));
                    g[i, j] = Roof(Mathf.Lerp(-SX - 0.42f, SX + 0.42f, i / (float)m), 0.1f + 1.8f * j / n) + Y * (0.04f + (0.25f + 0.05f * Mathf.Sin(fi * 1.1f + fj) + 0.05f * H(i, j)) * Mathf.Sqrt(Mathf.Max(0f, e)));
                }
            using (b.Of(Finish.Plain)) b.Grid(g, Snow, inside: (i, j) => g[i, j] - Y);
            using (b.Of(Finish.Gloss))
                for (int i = 0; i < N(26, 12); i++) { float x = Mathf.Lerp(-SX - 0.4f, SX + 0.4f, (i + 0.5f * H(i, 2)) / N(26, 12)), l = 0.12f + 0.38f * H(i, 9) * H(i, 9); b.Cylinder(V(x, Eave + 0.02f, FrontZ + 0.03f), V(x, Eave - l, FrontZ + 0.03f), 0.03f, 0.002f, Ice, N(6, 4)); }
            return b;
        }

        /// <summary>The fire: an iron basket on a stone.</summary>
        public const float FireHigh = 0.6f;
        public static MeshBuilder Basket()
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Stone)) Turn(b, V(0, -0.15f, 0), Stone, N(12, 8), 0f, 0f, 0.74f, 0f, 0.7f, 0.25f, 0.5f, 0.31f, 0f, 0.31f);
            using (b.Of(Finish.Metal))
            {
                int k = N(10, 6);
                for (int i = 0; i < k; i++) { var d = D(Mathf.Tau * i / k); b.Sweep([Y * 0.15f + d * 0.3f, Y * 0.42f + d * 0.4f, Y * 0.72f + d * 0.5f], Same(0.02f, 3), Same(0.02f, 3), Iron, N(6, 4)); }
                foreach (var (y, r) in new[] { (0.4f, 0.4f), (0.68f, 0.49f) }) { int m = N(21, 11); var p = new Vector3[m]; for (int i = 0; i < m; i++) p[i] = Y * y + D(Mathf.Tau * i / (m - 1)) * r; b.Sweep(p, Same(0.022f, m), Same(0.022f, m), Iron, N(6, 4)); }
            }
            for (int i = 0; i < 6; i++) { var d = D(i * 1.05f); Log(b, d * 0.28f + Y * (0.28f + 0.045f * i), d * -0.28f + Y * (0.33f + 0.045f * i), 0.065f, Bark, i); }
            EmberBed(b, Y * 0.3f, 0.16f, 0.28f, 0.34f);
            for (int i = 0; i < 4; i++) Flame(b, D(i * 1.7f) * (i == 0 ? 0f : 0.17f) + Y * 0.5f, i == 0 ? 1.7f : 1.15f);
            return b;
        }

        // ---------------------------------------------------------------- the board

        public static readonly Vector3 SlateAt = new(0f, 1.2f, -0.05f);
        public const float SlateHalfW = 1.02f, SlateHalfH = 0.67f, TitleY = 2.06f, TitleZ = -0.068f;
        public static readonly (Vector3 At, Vector3 Size) BoardSolid = (new(0f, 1.25f, 0f), new(2.7f, 2.5f, 0.2f));
        public static MeshBuilder Board()
        {
            var b = new MeshBuilder();
            foreach (int s in Sides) Great(b, s * 1.25f, 2.75f, -s, Blue, 0.09f);
            using (b.Of(Finish.Wood)) { b.RoundBox(V(0, 1.3f, 0.03f), V(2.3f, 1.7f, 0.07f), 0.02f, Dark, 1); b.RoundBox(V(0, TitleY, -0.03f), V(2f, 0.25f, 0.06f), 0.03f, Madder, N(2, 1)); b.RoundBox(V(0, 0.44f, -0.03f), V(2.34f, 0.09f, 0.12f), 0.02f, Oak, 1); }
            using (b.Of(Finish.Stone)) b.RoundBox(V(0, SlateAt.Y, -0.02f), V(2 * SlateHalfW + 0.06f, 1.38f, 0.05f), 0.008f, Slate, 1);
            b.Cylinder(V(0.5f, 0.5f, -0.07f), V(0.6f, 0.5f, -0.075f), 0.012f, 0.012f, Chalk, N(6, 4));
            Cap(b, V(0, 2.2f, 0f), 2.1f, 0.09f, 0.16f);
            return b;
        }
    }
}
