// The carriages with four wheels (CarriageMeshes.cs): the hay wagon, its bed between swept ladders, straw to sit on and a lantern
// on a crooked pole; and the landau, its body a boat on springs, buttoned seats face to face, a hood folded behind.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Carriages.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Carriages
{
    static partial class CarriageMeshes
    {
        // ------------------------------------------------------------------ the hay wagon

        static readonly CarriageKind Hay = CarriageKinds.Get(CarriageKinds.Wagon), Lan = CarriageKinds.Get(CarriageKinds.Landau);

        /// <summary>The iron ring the fore-carriage turns on: its lower half on it, its upper under the body.</summary>
        static void Turntable(MeshBuilder b, float y, float r, Color c) { using (b.Of(Finish.Metal)) Turn(b, V(0, y, 0), c, 20, 0, 0, r - 0.02f, 0, r, 0.012f, r - 0.02f, 0.025f, 0, 0.025f); }

        static void WagonFore(MeshBuilder b)
        {
            float w = Hay.WheelF;
            using (b.Of(Finish.Metal)) b.Cylinder(V(-Hay.TrackF, w, 0), V(Hay.TrackF, w, 0), 0.04f, 0.04f, Steel, N(8, 5));
            b.RoundBox(V(0, w + 0.06f, 0), V(1.26f, 0.16f, 0.17f), 0.03f, Dark, 2);
            b.RoundBox(V(0, 0.71f, 0), V(1.05f, 0.12f, 0.2f), 0.03f, Wood, 2);
            foreach (int s in Sides)
            {
                b.RoundBox(V(s * 0.46f, 0.61f, 0), V(0.1f, 0.16f, 0.15f), 0.02f, Dark, 1);
                b.Beam(V(s * 0.34f, 0.6f, 0.42f), V(s * 0.42f, 0.62f, -0.85f), 0.08f, 0.09f, Dark);
            }
            Turntable(b, 0.772f, 0.38f, Steel);
            Shafts(b, 0.42f, 0.64f, -0.7f, Pale);
        }

        static void WagonBody(MeshBuilder b, Color c1)
        {
            float WB = Hay.Base, y0 = 0.94f, z0 = -WB - 0.62f, z1 = 0.82f, hw = 0.78f, mid = (z0 + z1) / 2f, ln = z1 - z0, zc = z0 + 0.98f;
            Color dk = c1.Darkened(0.2f), li = c1.Lightened(0.14f);
            using (b.Of(Finish.Metal)) b.Cylinder(V(-Hay.TrackR, Hay.WheelR, 0), V(Hay.TrackR, Hay.WheelR, 0), 0.045f, 0.045f, Steel, N(8, 5));
            b.RoundBox(V(0, Hay.WheelR + 0.05f, 0), V(1.4f, 0.18f, 0.18f), 0.03f, Dark, 2);
            b.RoundBox(V(0, 0.77f, 0), V(1.2f, 0.16f, 0.2f), 0.03f, Wood, 2);
            b.Beam(V(0, 0.68f, 0.1f), V(0, 0.72f, -WB + 0.45f), 0.12f, 0.13f, Dark);
            using (b.PushXf(V(0, 0, -WB))) Turntable(b, 0.802f, 0.36f, Steel.Lightened(0.08f));
            foreach (float z in new[] { z0 + 0.1f, -WB, -1.1f, 0f, z1 - 0.1f }) b.RoundBox(V(0, 0.862f, z), V(2 * hw - 0.04f, 0.07f, 0.1f), 0.015f, Dark, 1);
            Boards(b, V(0, y0 - 0.02f, mid), V(2 * hw, 0.055f, ln), 9, Pale, 7, alongX: false);

            foreach (int s in Sides)
            {
                // a painted board along the bed with flowers on it, a swept ladder over it, its rungs leaning out
                float zm = (zc + z1) / 2f, len = z1 - zc;
                using (b.Of(Finish.Wood)) b.RoundBox(V(s * hw, 1.02f, zm), V(0.05f, 0.2f, len), 0.015f, c1, 1);
                if (Rich) foreach (float y in new[] { 1.09f, 0.95f }) b.Sweep(new[] { V(s * (hw + 0.026f), y, zc + 0.05f), V(s * (hw + 0.026f), y, z1 - 0.05f) }, Same(0.006f, 2), Same(0.012f, 2), Cream, 5);
                int m = N(12, 6);
                Vector3 At(float t) => V(s * (hw + 0.15f + 0.05f * Mathf.Sin(Mathf.Pi * t)), 1.52f + 0.16f * Mathf.Pow(Mathf.Abs(2 * t - 1), 2.4f), Mathf.Lerp(zc, z1 + 0.06f, t));
                var rail = new Vector3[m + 1];
                for (int k = 0; k <= m; k++) rail[k] = At(k / (float)m);
                b.Sweep(rail, Same(0.036f, m + 1), Same(0.036f, m + 1), Wood, N(8, 5));
                for (int k = 0; k <= m; k++) { var p = At((k + 0.5f) / (m + 1)); var q = V(s * hw, 1.1f, p.Z); b.Sweep(new[] { q, q.Lerp(p, 0.5f), p }, new[] { 0.02f, 0.024f, 0.018f }, new[] { 0.02f, 0.024f, 0.018f }, Pale, N(6, 4), roundCaps: false); }
                for (int k = 0; k < N(5, 0); k++) Rosette(b, V(s * (hw + 0.027f), 1.02f, Mathf.Lerp(zc + 0.3f, z1 - 0.3f, k / 4f)), Z, X * s, 0.055f, (k & 1) == 1 ? White : Gold, (k & 1) == 1 ? c1 : White);
                foreach (float z in new[] { zc, z1 - 0.03f }) { b.RoundBox(V(s * hw, 1.2f, z), V(0.09f, 0.62f, 0.09f), 0.025f, Dark, 2); b.Sphere(V(s * hw, 1.55f, z), 0.055f, Gold, N(6, 4), N(9, 6)); }
                for (int k = 0; k < 2; k++) Bale(b, V(s * 0.5f, y0 + 0.01f, zc + 0.72f + 1.06f * k), 1.02f, 0.42f, 0.4f, 11 + k + (s > 0 ? 2 : 0));
            }

            // the tail gate, a lantern on a crooked pole beside it
            using (b.Of(Finish.Wood)) b.RoundBox(V(0, 1.14f, z1), V(2 * hw - 0.1f, 0.4f, 0.05f), 0.015f, c1, 1);
            foreach (float y in new[] { 1.02f, 1.26f }) using (b.Of(Finish.Wood)) b.RoundBox(V(0, y, z1 + 0.03f), V(2 * hw - 0.16f, 0.05f, 0.03f), 0.01f, dk, 1);
            Rosette(b, V(0, 1.14f, z1 + 0.029f), -X, Z, 0.09f, Gold, White, 8);
            foreach (int s in Sides) b.Scroll(V(s * 0.3f, 1.14f, z1 + 0.036f), X * s, Y, 0.08f, 0.02f, 2.8f, 1.1f, 0.012f, Cream);
            b.Pipe(new[] { V(hw, 1.5f, z1 - 0.02f), V(hw + 0.02f, 2f, z1 + 0.02f), V(hw - 0.06f, 2.3f, z1 + 0.12f), V(hw - 0.22f, 2.28f, z1 + 0.2f) }, 0.024f, Dark, 12, 7);
            Rod(b, 0.006f, Steel, V(hw - 0.22f, 2.28f, z1 + 0.2f), V(hw - 0.22f, 2.16f, z1 + 0.2f));
            Lamp(b, V(hw - 0.22f, 1.82f, z1 + 0.2f), 0);

            // the driver's box: a chest with a cushion, a rail behind, a footboard sloping up before it
            float zb = z0 + 0.66f;
            using (b.Of(Finish.Wood)) b.RoundBox(V(0, 1.13f, zb), V(1.36f, 0.36f, 0.46f), 0.025f, c1, 2);
            foreach (int s in Sides) Panel(b, V(s * 0.33f, 1.12f, zb - 0.232f), X, -Z, 0.58f, 0.26f, dk, li, 0.045f, 0.02f);
            b.RoundBox(V(0, 1.33f, zb - 0.01f), V(1.5f, 0.05f, 0.56f), 0.02f, Pale, 2);
            Cushion(b, V(0, 1.4f, zb), 1.36f, 0.13f, 0.5f, Dusk, Cream);
            foreach (int s in Sides) b.Sweep(new[] { V(s * 0.72f, 1.34f, zb + 0.2f), V(s * 0.74f, 1.62f, zb + 0.28f), V(s * 0.74f, 1.7f, zb + 0.3f) }, new[] { 0.028f, 0.026f, 0.024f }, new[] { 0.028f, 0.026f, 0.024f }, Dark, N(7, 5));
            var back = new Vector3[5];
            for (int i = 0; i < 5; i++) { float x = i / 2f - 1f; back[i] = V(x * 0.76f, 1.7f + 0.05f * (1 - x * x), zb + 0.3f + 0.05f * (1 - x * x)); }
            b.Sweep(back, Same(0.026f, 5), Same(0.05f, 5), Wood, N(8, 5), up: new[] { Y }, n: 3f);
            for (int k = 0; k < 4; k++) b.Beam(V(-0.7f, 0.985f + 0.05f * k, z0 - 0.06f - 0.1f * k), V(0.7f, 0.985f + 0.05f * k, z0 - 0.06f - 0.1f * k), 0.096f, 0.035f, Vary(Pale, 9, k, 0.16f));
            foreach (int s in Sides) b.Sweep(new[] { V(s * 0.6f, 0.88f, z0 + 0.3f), V(s * 0.6f, 0.92f, z0), V(s * 0.6f, 1.1f, z0 - 0.4f) }, Same(0.024f, 3), Same(0.03f, 3), Dark, N(6, 4));
        }

        /// <summary>A bale of straw, l along z: bound twice, bristling at its edges.</summary>
        static void Bale(MeshBuilder b, Vector3 p, float l, float w, float h, int seed)
        {
            using var _ = b.PushXf(p);
            using var f_ = b.Of(Finish.Straw);
            b.RoundBox(V(0, h / 2, 0), V(w, h, l), 0.05f, Straw, N(3, 1));
            if (!Rich) return;
            foreach (int e in Sides)
            {
                var q = new Vector3[9];
                float[] xs = { -0.86f, 0.86f, 1, 1, 0.86f, -0.86f, -1, -1, -0.86f }, ys = { 1, 1, 0.82f, -0.82f, -1, -1, -0.82f, 0.82f, 1 };
                for (int i = 0; i < 9; i++) q[i] = V(xs[i] * (w / 2 + 0.004f), h / 2 + ys[i] * (h / 2 + 0.004f), e * l * 0.25f);
                b.Sweep(q, Same(0.011f, 9), Same(0.011f, 9), Palette.Hex("#9a7340"), 5);
            }
            for (int k = 0; k < 40; k++)
            {
                int side = (int)(H(seed, k) * 4f);
                float z = (H(seed + 1, k) - 0.5f) * l * 0.98f, x = (H(seed + 2, k) - 0.5f) * w * 0.95f, y = h * H(seed + 5, k), e = x > 0 ? 1f : -1f, r = H(seed + 4, k) - 0.5f;
                var (at, d) = side switch { 0 => (V(x, h, z), V(0.4f * (H(seed + 3, k) - 0.5f), 0.5f, 1.2f * r)), 1 => (V(w / 2, y, z), V(0.6f, 0.2f, 1.4f * r)), 2 => (V(-w / 2, y, z), V(-0.6f, 0.2f, 1.4f * r)), _ => (V(x, y, l / 2 * e), V(0.6f * r, 0.2f, e)) };
                d = d.Normalized();
                b.Sweep(new[] { at - d * 0.02f, at + d * 0.05f, at + d * 0.1f - Y * 0.015f }, new[] { 0.007f, 0.006f, 0f }, new[] { 0.004f, 0.004f, 0f }, Vary(Straw, seed + 6, k, 0.3f), 4, roundCaps: false);
            }
        }

        // ------------------------------------------------------------------ the landau

        static void LandauFore(MeshBuilder b, Color c1)
        {
            float w = Lan.WheelF;
            var dk = c1.Darkened(0.25f);
            using (b.Of(Finish.Metal)) b.Cylinder(V(-Lan.TrackF, w, 0), V(Lan.TrackF, w, 0), 0.035f, 0.035f, Steel, N(8, 5));
            using (b.Of(Finish.Wood))
            {
                b.RoundBox(V(0, w + 0.02f, 0), V(1.16f, 0.1f, 0.11f), 0.03f, dk, 2);
                foreach (int s in Sides) b.Sweep(new[] { V(s * 0.3f, 0.8f, 0.4f), V(s * 0.4f, 0.74f, 0), V(s * 0.42f, 0.66f, -0.7f) }, Same(0.03f, 3), Same(0.035f, 3), dk, N(7, 5));
                b.RoundBox(V(0, 0.8f, 0), V(1.06f, 0.08f, 0.16f), 0.025f, dk, 2);
            }
            foreach (int s in Sides) Spring(b, s * 0.46f, w + 0.06f, 0.78f, 0, 0.38f);
            Turntable(b, 0.84f, 0.36f, Gold);
            Shafts(b, 0.42f, 0.66f, -0.62f, Cream);
        }

        static void LandauBody(MeshBuilder b, Color c1)
        {
            float LB = Lan.Base, LR = Lan.WheelR;
            const float Z0 = -1.72f, Z1 = 0.62f, mid = (Z0 + Z1) / 2f, half = (Z1 - Z0) / 2f;
            Color dk = c1.Darkened(0.25f), li = c1.Lightened(0.12f), hood = Palette.Hex("#4a3a3e");
            int n = N(24, 10);
            using (b.Of(Finish.Metal)) b.Cylinder(V(-Lan.TrackR, LR, 0), V(Lan.TrackR, LR, 0), 0.038f, 0.038f, Steel, N(8, 5));
            using (b.Of(Finish.Wood))
            {
                b.RoundBox(V(0, LR + 0.02f, 0), V(1.3f, 0.11f, 0.12f), 0.03f, dk, 2);
                b.Sweep(new[] { V(0, LR + 0.1f, 0.02f), V(0, 0.7f, -0.5f), V(0, 0.74f, -1.4f), V(0, 0.9f, -LB + 0.02f) }, Same(0.06f, 4), Same(0.05f, 4), dk, N(8, 5));
            }
            foreach (int s in Sides) Spring(b, s * 0.56f, LR + 0.07f, 0.86f, 0, 0.44f);
            using (b.PushXf(V(0, 0, -LB))) Turntable(b, 0.868f, 0.34f, Gold.Lightened(0.08f));

            // the boat of a body: q along it (-1 in front, 1 behind), t up its side
            static float Top(float q) => 1.33f + 0.3f * Mathf.Pow(Mathf.Abs(q), 2.6f);
            static float Bot(float q) => 0.8f + 0.4f * Mathf.Pow(Mathf.Max(0f, (Mathf.Abs(q) - 0.42f) / 0.58f), 1.7f);
            static float Wide(float q, float t) => (0.5f + 0.2f * Mathf.Sin(Mathf.Pi / 2f * Mathf.Min(1f, t * 1.25f))) * (1f - 0.16f * Mathf.Abs(q * q * q));
            static Vector3 Side(int s, float q, float t, float o = 0f) => V(s * (Wide(q, t) + o), Bot(q) + (Top(q) - Bot(q)) * t, mid + q * (half + 0.1f * t * Mathf.Abs(q)));
            float[] ts = Rich ? new[] { 0, 0.12f, 0.3f, 0.5f, 0.7f, 0.86f, 1f } : new[] { 0, 0.12f, 0.5f, 0.86f, 1f };
            int m = ts.Length;
            float Q(int i) => 2f * i / n - 1f;
            Color Paint(int j) => ts[j] is > 0.11f and < 0.86f ? c1 : dk;
            Vector3[] Along(int s, float t, float o, float up = 0f) { var p = new Vector3[n + 1]; for (int i = 0; i <= n; i++) p[i] = Side(s, Q(i), t, o) + Y * up; return p; }
            var core = V(0, 1.1f, mid);
            foreach (int s in Sides)
            {
                Vector3[,] o = new Vector3[n + 1, m], k = new Vector3[n + 1, m];
                for (int i = 0; i <= n; i++) for (int j = 0; j < m; j++) { o[i, j] = Side(s, Q(i), ts[j]); k[i, j] = Side(s, Q(i), ts[j], -0.05f); }
                using (b.Of(Finish.Wood)) b.Grid(o, c1, colorAt: (_, j) => Paint(j), inside: (i, j) => o[i, j] - X * s);
                using (b.Of(Finish.Leather)) b.Grid(k, Red, inside: (i, j) => k[i, j] + X * s);
                using (b.Of(Finish.Wood)) b.Sweep(Along(s, 1f, -0.024f, 0.008f), Same(0.042f, n + 1), Same(0.026f, n + 1), Cream, N(8, 5));
                using (b.Of(Finish.Metal))
                {
                    foreach (float t in new[] { 0.12f, 0.86f }) b.Sweep(Along(s, t, 0.006f), Same(0.01f, n + 1), Same(0.013f, n + 1), Gold, N(5, 4));
                    // the door: beading, a handle, a flower between scrolls; the step under it
                    foreach (float z in new[] { -0.24f, 0.24f }) { var p = new Vector3[m]; for (int j = 0; j < m; j++) p[j] = Side(s, z / half, ts[j], 0.008f); b.Sweep(p, Same(0.011f, m), Same(0.011f, m), Gold, N(5, 4)); }
                    var h = Side(s, 0.13f, 0.72f, 0.024f);
                    b.Sweep(new[] { h - Z * 0.05f, h, h + Z * 0.05f }, Same(0.013f, 3), Same(0.013f, 3), Gold, N(6, 4));
                    foreach (float z in new[] { -0.16f, 0.16f }) Rod(b, 0.013f, Steel, V(s * 0.5f, 0.82f, mid + z), V(s * 0.7f, 0.66f, mid + z), V(s * 0.74f, 0.47f, mid + z));
                }
                using (b.Of(Finish.Wood)) b.RoundBox(V(s * 0.78f, 0.46f, mid), V(0.24f, 0.03f, 0.44f), 0.012f, dk, 1);
                b.RoundBox(V(s * 0.78f, 0.476f, mid), V(0.2f, 0.016f, 0.4f), 0.005f, Rubble, 1);
                Guard(b, s, Lan.TrackR, LR, -62f, 70f, dk, Gold, 0.56f, 0.92f);
                Lamp(b, Side(s, -0.93f, 0.9f, 0.13f), s);
                if (!Rich) continue;
                Rosette(b, Side(s, 0, 0.5f, 0.01f), Z, X * s, 0.13f, Gold, White, 8);
                foreach (int w in Sides) { b.Scroll(Side(s, w * 0.52f, 0.52f, 0.012f), Z * w, Y, 0.13f, 0.02f, 2.6f, 1.25f, 0.014f, Gold); b.Scroll(Side(s, w * 0.74f, 0.56f, 0.014f), Z * -w, Y, 0.07f, 0.015f, 0, 1.1f, 0.011f, Gold); }
            }
            foreach (int e in Sides)
            {
                // its ends, bowed
                int c = N(8, 4);
                Vector3 End(float t, float o, int i, float dz) => Side(1, e, t, o).Lerp(Side(-1, e, t, o), i / (float)c) + Z * (e * (0.09f * Mathf.Sin(Mathf.Pi * i / c) + dz));
                Vector3[,] o_ = new Vector3[m, c + 1], k = new Vector3[m, c + 1];
                for (int j = 0; j < m; j++) for (int i = 0; i <= c; i++) { o_[j, i] = End(ts[j], 0, i, 0); k[j, i] = End(ts[j], -0.05f, i, -0.05f); }
                Vector3[] Row(float t, float o, float dz, float up = 0f) { var p = new Vector3[c + 1]; for (int i = 0; i <= c; i++) p[i] = End(t, o, i, dz) + Y * up; return p; }
                using (b.Of(Finish.Wood)) { b.Grid(o_, c1, colorAt: (j, _) => Paint(j), inside: (j, i) => o_[j, i] - Z * e); b.Sweep(Row(1f, -0.024f, -0.02f, 0.008f), Same(0.042f, c + 1), Same(0.026f, c + 1), Cream, N(8, 5)); }
                using (b.Of(Finish.Leather)) b.Grid(k, Red, inside: (j, i) => k[j, i] + Z * e);
                using (b.Of(Finish.Metal)) foreach (float t in new[] { 0.12f, 0.86f }) b.Sweep(Row(t, 0, 0.006f), Same(0.01f, c + 1), Same(0.013f, c + 1), Gold, N(5, 4));
                // a bench, buttoned, its back along the end
                float zc = mid + e * 0.78f;
                using (b.Of(Finish.Wood)) b.RoundBox(V(0, 1f, zc), V(1.04f, 0.3f, 0.46f), 0.03f, dk, 1);
                Pad(b, V(0, 1.19f, zc), 1.12f, 0.15f, 0.56f, Red, Gold);
                using (b.PushXf(new Transform3D(new Basis(X, e * 0.16f), V(0, 1.24f, mid + e * 1.09f))))
                {
                    Buttoned(b, V(0, 0.2f, 0), X, Z * -e, 1.1f, 0.42f, Red, 5, 2, 0.07f);
                    using (b.Of(Finish.Leather)) b.Capsule(V(-0.5f, 0.43f, e * 0.01f), V(0.5f, 0.43f, e * 0.01f), 0.055f, Red, N(10, 6));
                }
            }
            // the keel, the floor with its carpet
            var keel = new Vector3[n + 1, 2];
            for (int i = 0; i <= n; i++) { keel[i, 0] = Side(1, Q(i), 0); keel[i, 1] = Side(-1, Q(i), 0); }
            using (b.Of(Finish.Wood)) b.Grid(keel, dk, inside: (i, j) => keel[i, j] + Y);
            b.RoundBox(V(0, 0.845f, mid), V(0.96f, 0.05f, 1.2f), 0.01f, Pale, 1);
            using (b.Of(Finish.Cloth)) b.RoundBox(V(0, 0.876f, mid), V(0.7f, 0.016f, 0.9f), 0.005f, Palette.Hex("#7a2e3a"), 1);

            // the hood folded behind: pleats of dark leather over its bows
            float[] hx = { -1, -0.92f, -0.75f, -0.4f, 0, 0.4f, 0.75f, 0.92f, 1 };
            for (int k = 0; k < N(5, 3); k++)
            {
                float a = 0.1f + 0.17f * k, r = 0.5f + 0.035f * k;
                var p = new Vector3[9];
                for (int i = 0; i < 9; i++) { float x = Mathf.Abs(hx[i]); p[i] = V(hx[i] * 0.74f, 1.6f + Mathf.Sin(a) * r * (1 - 0.5f * Mathf.Pow(x, 6)) - 0.1f * Mathf.Pow(x, 4) + 0.02f * k, mid + half + 0.04f + Mathf.Cos(a) * r * (1 - Mathf.Pow(x, 5))); }
                using (b.Of(Finish.Leather)) b.Sweep(p, Same(0.05f, 9), Same(0.07f, 9), hood.Lightened(0.06f * (k & 1)), N(8, 5), n: 2.4f);
            }
            foreach (int s in Sides) { Rod(b, 0.014f, Gold, V(s * 0.73f, 1.5f, mid + half - 0.2f), V(s * 0.77f, 1.72f, mid + half + 0.1f), V(s * 0.7f, 1.95f, mid + half + 0.28f)); b.Sphere(V(s * 0.765f, 1.7f, mid + half + 0.08f), 0.035f, Gold, N(6, 3), N(8, 5)); }

            // the driver's box on its irons before the body, a dashboard with a rail
            float zb = -LB + 0.02f, y = 1.34f;
            foreach (int s in Sides) { Rod(b, 0.022f, Steel, V(s * 0.4f, 0.9f, zb + 0.1f), V(s * 0.52f, 1.05f, zb + 0.3f), V(s * 0.5f, y - 0.12f, zb + 0.22f)); Rod(b, 0.026f, Steel, V(s * 0.4f, 0.9f, zb - 0.1f), V(s * 0.46f, 0.93f, zb - 0.42f), V(s * 0.46f, 0.97f, zb - 0.62f)); }
            using (b.Of(Finish.Wood)) { b.RoundBox(V(0, y - 0.15f, zb + 0.06f), V(1.1f, 0.3f, 0.44f), 0.05f, c1, 2); b.RoundBox(V(0, 0.98f, zb + 0.04f), V(0.8f, 0.22f, 0.34f), 0.03f, dk, 1); }
            Panel(b, V(0, y - 0.15f, zb - 0.162f), X, -Z, 0.96f, 0.2f, Gold, li, 0.025f, 0.02f);
            Pad(b, V(0, y + 0.05f, zb + 0.06f), 1.24f, 0.15f, 0.5f, Red, Gold);
            using (b.Of(Finish.Metal)) b.Pipe(new[] { V(-0.62f, y + 0.02f, zb + 0.22f), V(-0.64f, y + 0.22f, zb + 0.32f), V(-0.5f, y + 0.3f, zb + 0.36f), V(0, y + 0.32f, zb + 0.38f), V(0.5f, y + 0.3f, zb + 0.36f), V(0.64f, y + 0.22f, zb + 0.32f), V(0.62f, y + 0.02f, zb + 0.22f) }, 0.022f, Gold, 20, 7);
            b.RoundBox(V(0, 1f, zb - 0.42f), V(1.1f, 0.04f, 0.5f), 0.012f, Pale, 1);
            Vector3 Dash(float t, float x) => V(x * 0.58f, 1f + 0.36f * t, zb - 0.66f - 0.16f * Mathf.Pow(t, 1.5f) + 0.06f * Mathf.Abs(x * x * x));
            using (b.Of(Finish.Wood)) Board(b, Dash, 0.035f, c1, li);
            DashTrim(b, Dash, 0.1f);
        }
    }
}
