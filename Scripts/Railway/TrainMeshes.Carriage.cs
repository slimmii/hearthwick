// The excursion carriages (sketched in tools/blender_sketch/trainlook.py): open sides of cream boards with painted panels and
// brass scrolls, turned posts with arches between them, a striped valance, curtains tied at the posts, benches of slats,
// lanterns, and a low vault of shingles with a brass crest.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.Trains
{
    public static partial class TrainMeshes
    {
        /// <summary>An open-sided excursion carriage: four rows of benches facing forward, a door in the middle of each side.</summary>
        public static Vehicle Carriage(int style)
        {
            var b = Shop();
            var v = new Vehicle { Length = 7.6f };
            var trim = CarTrim[style % CarTrim.Length];
            Chassis(b, v.Length);
            const float len = 7.3f, w = 2.15f, X = w * 0.5f - 0.05f;
            foreach (float z in new[] { -2.7f, -2.0f, 2.0f, 2.7f }) Springs(b, z, 0.4f);
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Box(new Vector3(0, FloorY - 0.05f, 0), new Vector3(w, 0.1f, len), Palette.WoodLight);
            b.Use(Mat.Toon); b.UvScale = 1f;
            float[] posts = { -len * 0.5f + 0.06f, -2.2f, -0.75f, 0.75f, 2.2f, len * 0.5f - 0.06f };
            foreach (float sx in Sides) CarSide(b, sx, X, w, len, posts, trim);
            foreach (float sz in Sides)
            {
                // the ends: boards, panels, the valley's arms between them
                float z = sz * (len * 0.5f - 0.04f);
                var way = new Vector3(0, 0, sz);
                b.Box(new Vector3(0, FloorY + 0.5f, z), new Vector3(w - 0.06f, 1.0f, 0.07f), Cream);
                b.RoundBox(new Vector3(0, FloorY + 1.02f, z), new Vector3(w + 0.02f, 0.09f, 0.15f), 0.03f, trim, 2);
                foreach (float x in new[] { -0.68f, 0.68f }) b.Border(new Vector3(x, FloorY + 0.5f, z + sz * 0.035f), Vector3.Right, way, 0.55f, 0.72f, 0.03f, 0.014f, trim);
                b.Arms(new Vector3(0, FloorY + 0.52f, z + sz * 0.035f), new Vector3(-sz, 0, 0), way, 0.44f, trim);
            }
            CarRoof(b, w, len, trim, 5 + style * 7);
            foreach (float rz in SeatRows) Bench(b, rz, w);
            foreach (float z in new[] { -1.7f, 1.7f }) b.HangingLantern(new Vector3(0, 3.02f, z));
            v.Body = b.ToMesh();
            v.Axles.Add((-2.7f, 0.4f)); v.Axles.Add((-2.0f, 0.4f)); v.Axles.Add((2.0f, 0.4f)); v.Axles.Add((2.7f, 0.4f));
            return v;
        }

        static void CarSide(MeshBuilder b, float sx, float X, float w, float len, float[] posts, Color trim)
        {
            var way = new Vector3(sx, 0, 0); var along = new Vector3(0, 0, -sx);
            Color oak = Palette.Wood;
            // tongue and groove that bellies out a little between a sill and a rail
            var belly = new Vector2[] { new(0, 0), new(0.035f, 0.14f), new(0.04f, 0.32f), new(0.015f, 0.56f), new(0, 0.6f) };
            foreach (float sz in Sides)
            {
                float za = sz * 0.75f, zb = sz * len * 0.5f, zc = (za + zb) * 0.5f, zl = Mathf.Abs(zb - za);
                int cols = Rich ? 12 : 1;
                for (int i = 0; i < 4; i++)
                    for (int k = 0; k < cols; k++)
                    {
                        float a = Mathf.Lerp(za, zb, k / (float)cols), c = Mathf.Lerp(za, zb, (k + 1f) / cols);
                        Vector3 p0 = new(sx * (X + 0.03f + belly[i].X), FloorY + belly[i].Y, 0), p1 = new(sx * (X + 0.03f + belly[i + 1].X), FloorY + belly[i + 1].Y, 0);
                        Vector3 A(Vector3 p, float z) => new(p.X, p.Y, z);
                        b.Quad(A(p0, a), A(p0, c), A(p1, c), A(p1, a), Cream.Darkened(0.05f * Faceted.H(k, 3)), new Vector3(sx, (belly[i].X - belly[i + 1].X) / (belly[i + 1].Y - belly[i].Y), 0).Normalized());
                    }
                b.Box(new Vector3(sx * (X - 0.01f), FloorY + 0.3f, zc), new Vector3(0.03f, 0.6f, zl), oak);
                b.RoundBox(new Vector3(sx * X, FloorY + 0.64f, zc), new Vector3(0.17f, 0.09f, zl + 0.04f), 0.03f, trim, 2);
                b.RoundBox(new Vector3(sx * (X + 0.03f), FloorY + 0.03f, zc), new Vector3(0.13f, 0.13f, zl + 0.02f), 0.03f, trim, 2);
                foreach (var (p0, p1) in new[] { (0.75f, 2.2f), (2.2f, len * 0.5f - 0.06f) })
                {
                    float m = sz * (p0 + p1) * 0.5f, o = X + 0.072f;
                    b.Border(new Vector3(sx * (X + 0.066f), FloorY + 0.33f, m), along, way, p1 - p0 - 0.22f, 0.34f, 0.028f, 0.012f, trim);
                    if (!Rich) continue;
                    // a brass scroll to each side of a boss
                    b.Sphere(new Vector3(sx * o, FloorY + 0.33f, m), 0.05f, Brass, 4, 10);
                    foreach (float s in Sides)
                    {
                        b.Pipe(new Vector3[] { new(sx * o, FloorY + 0.33f, m + s * 0.06f), new(sx * o, FloorY + 0.4f, m + s * 0.2f), new(sx * o, FloorY + 0.36f, m + s * 0.36f), new(sx * o, FloorY + 0.27f, m + s * 0.42f), new(sx * o, FloorY + 0.25f, m + s * 0.32f), new(sx * o, FloorY + 0.31f, m + s * 0.29f) }, 0.014f, Brass, 14, 5, 0.009f);
                        b.Pipe(new Vector3[] { new(sx * o, FloorY + 0.36f, m + s * 0.18f), new(sx * o, FloorY + 0.27f, m + s * 0.17f), new(sx * o, FloorY + 0.25f, m + s * 0.1f) }, 0.011f, Brass, 5, 5, 0.007f);
                    }
                }
            }
            foreach (float z in posts) b.TurnedPost(new Vector3(sx * X, FloorY + 0.66f, z), 1.18f, 0.075f, trim);
            foreach (float z in new[] { -0.75f, 0.75f }) b.Box(new Vector3(sx * X, FloorY + 0.33f, z), new Vector3(0.13f, 0.66f, 0.13f), trim);
            var cc = trim.Lerp(Cream, 0.25f);
            for (int i = 0; i < 5; i++)
                foreach (var (z, d) in new[] { (posts[i] + 0.05f, 1f), (posts[i + 1] - 0.05f, -1f) })
                {
                    var to = new Vector3(0, 0, d);
                    b.Arch(new Vector3(sx * X, 2.3f, z), to, 0.45f, 0.42f, 0.024f, 0.036f, Cream);
                    if (Rich) b.Sphere(new Vector3(sx * X, 2.62f, z + d * 0.05f), 0.03f, Brass, 4, 7);
                    if (i != 2) b.Curtain(new Vector3(sx * (X - 0.085f), 2.73f, z), to, -way, 0.3f, 1.0f, cc);
                }
            b.RoundBox(new Vector3(sx * X, 2.79f, 0), new Vector3(0.16f, 0.13f, len + 0.1f), 0.03f, trim, 2);
            float vx = sx * (w * 0.5f + 0.17f);
            b.Valance(new Vector3(vx, 2.87f, -len * 0.5f - 0.12f), new Vector3(vx, 2.87f, len * 0.5f + 0.12f), way, 0.2f, 0.29f, trim, Cream);
            // two steps under the door on iron straps, a grab rail on each side of it
            foreach (var (y, o) in new[] { (0.8f, 0.13f), (0.5f, 0.2f) })
            {
                b.RoundBox(new Vector3(sx * (w * 0.5f + o), y, 0), new Vector3(0.3f, 0.05f, 1.2f), 0.015f, oak, 1);
                b.Box(new Vector3(sx * (w * 0.5f + o + 0.15f), y, 0), new Vector3(0.012f, 0.055f, 1.22f), Brass);
            }
            foreach (float z in new[] { -0.5f, 0.5f }) b.Beam(new Vector3(sx * 1.0f, 0.92f, z), new Vector3(sx * 1.24f, 0.46f, z), 0.05f, 0.025f, Palette.Iron);
            foreach (float z in new[] { -0.65f, 0.65f })
                b.Pipe(new Vector3[] { new(sx * (X + 0.09f), 1.1f, z), new(sx * (X + 0.15f), 1.17f, z), new(sx * (X + 0.15f), 1.6f, z), new(sx * (X + 0.09f), 1.67f, z) }, 0.016f, Brass, 9, 6);
        }

        /// <summary>A low vault of shingles over boards, a painted rim round its ends, a brass crest along its ridge.</summary>
        static void CarRoof(MeshBuilder b, float w, float len, Color trim, int seed)
        {
            float R = w * 0.5f + 0.2f, z0 = -len * 0.5f - 0.16f, z1 = -z0;
            var cover = Palette.Hex("#6b5a4a").Lerp(trim, 0.25f);
            foreach (float sx in Sides)
            {
                Vector3 At(float u, float t) => new(sx * R * Mathf.Cos(t * Mathf.Pi * 0.5f), 2.86f + 0.3f * Mathf.Sin(t * Mathf.Pi * 0.5f), Mathf.Lerp(z0, z1, u));
                Vector3 N(float t) => new Vector3(sx * Mathf.Cos(t * Mathf.Pi * 0.5f) * 0.35f, 0.4f + Mathf.Sin(t * Mathf.Pi * 0.5f), 0).Normalized();
                const int bands = 6;
                for (int k = 0; k < bands; k++)
                {
                    float t0 = k / (float)bands, t1 = (k + 1f) / bands;
                    b.Quad(At(0, t0), At(1, t0), At(1, t1), At(0, t1), Palette.WoodLight, -N(t0));
                    if (!Rich) b.Quad(At(0, t0) + N(t0) * 0.05f, At(1, t0) + N(t0) * 0.05f, At(1, t1) + N(t1) * 0.05f, At(0, t1) + N(t1) * 0.05f, cover, N((t0 + t1) * 0.5f));
                    foreach (float u in new[] { 0f, 1f }) b.Beam(At(u, t0) + Vector3.Up * 0.01f, At(u, t1) + Vector3.Up * 0.01f, 0.05f, 0.13f, trim);
                }
                if (!Rich) continue;
                using var _ = b.Of(Finish.Wood);
                const int rows = 5, M = 22;
                for (int r = 0; r < rows; r++)
                {
                    float t0 = r / (float)rows - (r == 0 ? 0.03f : 0.02f), t1 = (r + 1f) / rows, half = (r & 1) * 0.5f;
                    for (int i = 0; i < M + (r & 1); i++)
                    {
                        float u0 = Mathf.Clamp((i - half) / M, 0f, 1f) + 0.0008f, u1 = Mathf.Clamp((i + 1 - half) / M, 0f, 1f) - 0.0008f, h = Faceted.H(seed + r + (sx > 0 ? 40 : 0), i), t = t0 - 0.012f * Faceted.H(seed + 5 + r, i);
                        var c = h > 0.5f ? cover.Lightened((h - 0.5f) * 0.24f) : cover.Darkened((0.5f - h) * 0.24f);
                        Vector3 n0 = N(t0), n1 = N(t1), A = At(u0, t) + n0 * (0.05f + 0.014f * h), B = At(u1, t) + n0 * (0.05f + 0.014f * h);
                        b.Fan(c, n0, [A, B, At(u1, t1) + n1 * 0.02f, At(u0, t1) + n1 * 0.02f]);
                        b.Fan(c.Darkened(0.35f), At(0, t0) - At(0, t1), [A, B, B - n0 * 0.05f, A - n0 * 0.05f]);
                    }
                }
            }
            b.Cylinder(new Vector3(0, 3.2f, z0 + 0.06f), new Vector3(0, 3.2f, z1 - 0.06f), 0.035f, 0.035f, Brass, 8);
            for (int k = 0; k <= 16; k++) if (Rich || k % 4 == 0) b.Spike(new Vector3(0, 3.21f, Mathf.Lerp(-len * 0.5f, len * 0.5f, k / 16f)), k % 4 == 0 ? 0.29f : 0.15f, Brass);
        }

        /// <summary>A bench across the carriage: a seat and a back of slats on carved ends.</summary>
        static void Bench(MeshBuilder b, float rz, float w)
        {
            for (int k = 0; k < 4; k++) b.RoundBox(new Vector3(0, SeatY - 0.025f, rz - 0.19f + 0.125f * k), new Vector3(w - 0.3f, 0.05f, 0.11f), 0.015f, Palette.Wood, 1);
            for (int k = 0; k < 3; k++) b.RoundBox(new Vector3(0, SeatY + 0.17f + 0.16f * k, rz + 0.29f + 0.02f * k), new Vector3(w - 0.3f, 0.12f, 0.045f), 0.015f, Palette.Wood, 1);
            foreach (float sx in new[] { -1f, 0f, 1f })
            {
                float x = sx * (w * 0.5f - 0.2f);
                b.Box(new Vector3(x, (FloorY + SeatY) * 0.5f - 0.03f, rz), new Vector3(0.06f, SeatY - FloorY - 0.06f, 0.4f), Palette.WoodDark);
                b.Sweep(new Vector3[] { new(x, SeatY - 0.05f, rz + 0.25f), new(x, SeatY + 0.3f, rz + 0.33f), new(x, SeatY + 0.62f, rz + 0.36f) }, new[] { 0.035f, 0.035f, 0.035f }, new[] { 0.04f, 0.04f, 0.04f }, Palette.WoodDark, 6, n: 3f, roundCaps: false);
                b.Sphere(new Vector3(x, SeatY + 0.66f, rz + 0.365f), 0.048f, Brass, 5, 8);
            }
        }
    }
}
