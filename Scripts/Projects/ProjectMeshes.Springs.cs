// The hot springs: a pool dug and laid with pebbles, a rim of boulders set by shear legs, a rock at the back out of which the water
// comes, over a basin into the pool, and along one side a deck with a roof, a bench, towels and buckets. What the water and the
// steam look like is their shaders' (springs_water.gdshader, steam.gdshader).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    public static partial class ProjectMeshes
    {
        const float Rx = 3.15f, Rz = 2.55f;
        /// <summary>How high the water stands once the pool is full, how high the bed lies.</summary>
        internal const float WaterY = 0.62f, BedY = 0.08f;
        internal static readonly float[] PoolY = { 0.24f, 0.44f, WaterY };
        static readonly Color[] Rocks = { Palette.Hex("#9a958c"), Palette.Hex("#8a857f"), Palette.Hex("#aba394"), Palette.Hex("#7f7b78") };
        static readonly Color Moss = Palette.Hex("#7c9a5b"), MossDk = Palette.Hex("#5f7d49"), Jade = Palette.Hex("#5fa38f");

        static ShaderMaterial pond, fall, steam;
        static readonly object making = new();
        static ShaderMaterial Make(ref ShaderMaterial m, string file, int order, params (string, float)[] set)
        {
            lock (making)
            {
                if (m != null) return m;
                var n = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/" + file), RenderPriority = order };
                foreach (var (k, v) in set) n.SetShaderParameter(Names.Of(k), v);
                return m = n;
            }
        }
        internal static ShaderMaterial Pond => Make(ref pond, "springs_water.gdshader", 0);
        internal static ShaderMaterial Fall => Make(ref fall, "springs_water.gdshader", 1, ("falls", 1f));
        internal static ShaderMaterial Steam => Make(ref steam, "steam.gdshader", 2);

        /// <summary>A point of the pool's edge at a, r times as far from the middle.</summary>
        internal static Vector3 Rim(float a, float r = 1f) => V(Mathf.Cos(a) * (Rx + 0.22f * Mathf.Sin(3f * a + 0.6f)) * r, 0, Mathf.Sin(a) * (Rz + 0.18f * Mathf.Sin(2f * a)) * r);

        /// <summary>Is a point (in the ground's frame) in the pool's water, which stands at y?</summary>
        internal static bool InPool(Vector3 p, float y)
        {
            float a = Mathf.Atan2(p.Z / Rz, p.X / Rx);
            var q = Rim(a);
            return p.Y < y && p.X * p.X + p.Z * p.Z < q.X * q.X + q.Z * q.Z;
        }

        static void Springs(Work w, string id, int k)
        {
            switch (id)
            {
                case "stonepile": StonePile(w); break;
                case "catwalk": Catwalk(w); break;
                case "shear": Shear(w); break;
                case "dug": Dug(w); break;
                case "bed": Bed(w); break;
                case "rim": RimStones(w, k); break;
                case "steps": PoolSteps(w); break;
                case "crag": Crag(w, k); break;
                case "upper": UpperBasin(w); break;
                case "flume": Flume(w); break;
                case "pool": Pool(w, PoolY[k]); break;
                case "deck": Deck(w); break;
                case "posts": BathPosts(w); break;
                case "bathroof": BathRoof(w); break;
                case "bathhouse": BathHouse(w); break;
                case "lanterns": StoneLanterns(w); break;
                case "green": Green(w); break;
            }
        }

        static void StonePile(Work w)
        {
            var b = w.B;
            for (int k = 0; k < 9; k++) b.Lump(V(3.9f + 0.55f * (k % 3), 0.25f + 0.4f * (k / 6), -4.5f + 0.6f * (k / 3 % 2)), V(0.4f, 0.3f, 0.36f), Rocks[k % 4], k, N(2, 1), 0.16f, box: 0.35f);
            w.Box(4.45f, 0.4f, -4.25f, 1.7f, 0.8f, 1.1f);
            using (b.PushXf(V(-3.2f, 0, -5.0f), 70f)) PropMeshes.Build(b, "wheelbarrow", -1, 5);
            Plain(b);
            w.Box(V(-3.2f, 0.36f, -5.0f), V(0.8f, 0.72f, 1.3f), Mathf.DegToRad(70f));
        }

        /// <summary>Planks on trestles, along the front and the side.</summary>
        static void Catwalk(Work w)
        {
            var b = w.B;
            foreach (var (a, c) in new[] { (V(-5.2f, 0.75f, -4.2f), V(-1.5f, 0.75f, -4.2f)), (V(4.6f, 0.75f, -3.2f), V(4.6f, 0.75f, 2.6f)) })
            {
                Vector3 u = (c - a).Normalized(), n = V(-u.Z, 0, u.X);
                for (int r = -1; r <= 1; r++) b.Slab((a + c) * 0.5f + n * (r * 0.27f) + Y * (0.004f * r), u, n, V(a.DistanceTo(c), 0.06f, 0.255f), Vary(Plank, 6, r + 3, 0.16f));
                int m = a.DistanceTo(c) > 5f ? 4 : 3;
                for (int k = 0; k < m; k++)
                {
                    var p = a.Lerp(c, (k + 0.2f) / (m - 0.6f));
                    foreach (int s in Sides) { Pole(w, p + n * (s * 0.55f) - Y * 0.8f, p + n * (s * 0.3f) - Y * 0.05f, 0.045f, false); Pole(w, p + n * (s * 0.4f) - Y * 0.8f, p + n * (s * 0.42f) + Y * 0.9f, 0.04f, false); }
                    Pole(w, p - n * 0.5f - Y * 0.09f, p + n * 0.5f - Y * 0.09f, 0.045f, false);
                }
                foreach (int s in Sides) Pole(w, a + n * (s * 0.4f) + Y * 0.85f, c + n * (s * 0.4f) + Y * 0.85f, 0.035f, false);
                w.Box((a + c) * 0.5f, Abs(u) * a.DistanceTo(c) + Abs(n) * 0.86f + Y * 1.7f);
            }
        }

        /// <summary>Shear legs over the pool, a boulder in their sling.</summary>
        static void Shear(Work w)
        {
            var b = w.B;
            var t = V(0.4f, 4.7f, 0.3f);
            foreach (var (x, z) in new[] { (-2.9f, -3.1f), (3.6f, -2.7f), (0.4f, 4.3f) }) { var a = V(x, -0.1f, z); Pole(w, a, t + (t - a) * 0.05f, 0.085f); }
            Lash(b, t - Y * 0.15f, 0.16f); Lash(b, t, 0.15f);
            using (b.Of(Finish.Metal)) Turn(b, t - Y * 0.55f, Iron, 9, 0.03f, 0, 0.13f, 0.05f, 0.13f, 0.2f, 0.03f, 0.25f);
            Line(b, 0.02f, t - Y * 0.3f, t - Y * 2.3f); Line(b, 0.02f, t - Y * 0.5f, V(-2.2f, 0.7f, -2.4f));
            var q = t - Y * 2.9f;
            b.Lump(q, V(0.5f, 0.4f, 0.44f), Rocks[0], 3, N(2, 1), 0.16f, box: 0.35f);
            foreach (int s in Sides) Line(b, 0.018f, t - Y * 2.3f, q + V(s * 0.5f, 0.05f, -s * 0.1f), q + V(-s * 0.1f, -0.44f, 0));
        }

        static void Dug(Work w)
        {
            var b = w.B;
            for (int k = 0; k < 26; k++) b.Lump(Rim(Mathf.Tau * k / 26f, 1.22f) + Y * 0.02f, V(0.55f, 0.28f + 0.12f * H(3, k), 0.45f), Palette.Hex("#8a6446"), k, 1, 0.2f);
            var e = new Vector3[24]; for (int k = 0; k < 24; k++) e[k] = Rim(Mathf.Tau * k / 24f, 1.05f) + Y * 0.05f;
            b.Fan(Palette.Hex("#6e4c33"), Y, e);
        }

        static void Bed(Work w)
        {
            var b = w.B;
            var e = new Vector3[24]; for (int k = 0; k < 24; k++) e[k] = Rim(Mathf.Tau * k / 24f, 1.05f) + Y * BedY;
            using (b.Of(Finish.Stone)) b.Fan(Palette.Hex("#b9ab90"), Y, e);
            for (int k = 0; k < N(110, 40); k++) { float a = k * 2.4f, r = Mathf.Sqrt(k / (float)N(110, 40)) * 0.98f; b.Lump(Rim(a, r) + Y * 0.07f, V(0.15f, 0.05f, 0.13f), Mix(Palette.Hex("#d8cbb0"), Palette.Hex("#8fa3a0"), H(9, k)), k, 1, 0.1f); }
            w.Box(0, BedY - 0.08f, 0, 2 * Rx, 0.18f, 2 * Rz);
        }

        /// <summary>A sixth of the rim: boulders, smaller ones outside, a ledge of flat ones within, on which one sits.</summary>
        static void RimStones(Work w, int part)
        {
            var b = w.B;
            for (int k = 5 * part; k < 5 * (part + 1); k++)
            {
                float a = -Mathf.Pi * 0.5f + 0.28f + (Mathf.Tau - 0.56f) * (k + 0.5f) / 30f, s = 0.38f + 0.16f * H(5, k);
                var p = Rim(a, 1.1f);
                b.Lump(p + Y * 0.3f, V(s * 1.12f, 0.48f + 0.16f * H(6, k), s), Mix(Rocks[k % 4], MossDk, H(7, k) > 0.55f ? 0.25f : 0f), k, N(2, 1), 0.16f, box: 0.35f);
                if (w.Snow) b.Lump(p + Y * (0.72f + 0.16f * H(6, k)), V(s * 0.85f, 0.12f, s * 0.75f), SnowC, k + 300, 1, 0.12f);
                b.Lump(Rim(a, 1.32f) + Y * 0.08f, V(0.3f + 0.1f * H(8, k), 0.26f, 0.28f), Rocks[(k + 1) % 4], k + 50, 1, 0.2f, box: 0.3f);
                Vector3 e = Rim(a + 0.09f, 0.93f) - Rim(a - 0.09f, 0.93f);
                float yaw = Mathf.Atan2(-e.Z, e.X);
                using (b.Of(Finish.Stone)) using (b.PushXf(new Transform3D(new Basis(Y, yaw), Rim(a, 0.93f) + Y * (0.13f + 0.012f * (k % 2))))) b.RoundBox(Vector3.Zero, V(0.64f, 0.2f, 0.5f), 0.06f, Vary(Palette.Hex("#b3a78f"), 4, k, 0.12f), 1);
                w.Box(p + Y * 0.42f, V(0.86f, 0.84f, 0.74f), yaw);
                w.Box(Rim(a, 0.93f) + Y * 0.13f, V(0.7f, 0.2f, 0.5f), yaw);
            }
        }

        static void PoolSteps(Work w)
        {
            var b = w.B;
            var c = StoneC.Lightened(0.08f);
            using (b.Of(Finish.Stone))
            {
                for (int k = 0; k < 3; k++) b.RoundBox(V(0, 0.1f + 0.19f * k, -Rz - 1.32f + 0.36f * k), V(1.5f - 0.02f * k, 0.2f, 0.55f), 0.05f, Tone(c, 0.05f * (k % 2)), 2);
                for (int k = 0; k < 2; k++) b.RoundBox(V(0, 0.4f - 0.19f * k, -Rz + 0.1f + 0.34f * k), V(1.35f - 0.03f * k, 0.18f, 0.5f), 0.05f, Tone(StoneC, 0.05f * k), 2);
            }
            foreach (int s in Sides)
            {
                Turn(b, V(s * 0.82f, 0, -Rz - 1.2f), Palette.Wood, 8, 0.05f, 0, 0.045f, 1.0f, 0.07f, 1.04f, 0, 1.12f);
                Turn(b, V(s * 0.82f, 0.3f, -Rz + 0.1f), Palette.Wood, 8, 0.05f, 0, 0.045f, 1.1f, 0.07f, 1.14f, 0, 1.22f);
                b.Sweep(new[] { V(s * 0.82f, 0.96f, -Rz - 1.2f), V(s * 0.82f, 1.36f, -Rz + 0.1f) }, Same(0.035f, 2), Same(0.045f, 2), Light, 6);
                w.Box(s * 0.82f, 0.75f, -Rz - 0.55f, 0.1f, 1.5f, 1.4f);
            }
            w.Ramp(V(0, 0.58f, -Rz - 0.5f), V(0, 0, -Rz - 1.65f), 1.54f);
            w.Box(0, 0.36f, -Rz - 0.3f, 1.54f, 0.44f, 0.5f);
            w.Ramp(V(0, 0.58f, -Rz - 0.1f), V(0, BedY, -Rz + 0.85f), 1.4f);
        }

        static readonly (float X, float Yy, float Zz, float R, float Hh)[] Crags = { (0, 0.2f, 3.9f, 1.5f, 1.2f), (-1.6f, 0.1f, 3.7f, 1.2f, 0.95f), (1.6f, 0.1f, 3.8f, 1.25f, 1f), (0.2f, 1.3f, 4.3f, 1.35f, 1f), (-1f, 1.1f, 4.4f, 1f, 1f), (1.2f, 1.2f, 4.5f, 1.05f, 0.95f), (0, 2.3f, 4.8f, 1f, 0.8f), (-0.8f, 2f, 4.8f, 0.7f, 0.8f), (0.9f, 2.1f, 4.9f, 0.7f, 0.8f), (-2.8f, 0, 3.4f, 0.8f, 0.6f), (2.7f, 0, 3.5f, 0.8f, 0.65f) };

        static void Crag(Work w, int part)
        {
            for (int k = 0; k < Crags.Length; k++)
            {
                if (k / 3 != part && !(part == 2 && k > 8)) continue;
                var (x, y, z, r, h) = Crags[k];
                var col = Mix(Rocks[k % 4], MossDk, 0.12f);
                foreach (var b in new[] { w.B, w.Solid }) b.Lump(V(x, y + h * 0.4f, z + 0.2f), V(r, h * 0.95f, r * 0.85f), col, k + 7, b == w.B ? N(3, 1) : 1, 0.17f, box: 0.4f);
                if (y + h > 1f) w.B.Lump(V(x + 0.1f, y + h * 1.28f, z + 0.25f), V(r * 0.7f, h * 0.16f, r * 0.55f), w.Snow ? SnowC : Mix(MossDk, Grassy, 0.4f), k + 90, N(2, 1), 0.12f);
            }
        }

        static readonly Vector3 Basin = V(0, 1.72f, 3f);
        static void UpperBasin(Work w)
        {
            var b = w.B;
            for (int k = 0; k < 11; k++) { float a = Mathf.Tau * k / 11f; if (Mathf.Abs(Mathf.Sin(a) + 1f) < 0.05f) continue; b.Lump(Basin + V(Mathf.Cos(a) * 0.92f, -0.04f, Mathf.Sin(a) * 0.72f), V(0.3f, 0.26f, 0.28f), Rocks[k % 4], k + 30, N(2, 1), 0.18f, box: 0.3f); }
            foreach (var q in new[] { b, w.Solid }) q.Lump(Basin + V(0, -0.62f, 0.1f), V(1.15f, 0.62f, 0.9f), Rocks[1], 5, q == b ? N(2, 1) : 1, 0.14f, box: 0.4f);
            for (int k = 0; k < 6; k++) b.Lump(Basin + V(-0.75f + 0.3f * k, -0.32f + 0.06f * H(8, k), -0.7f), V(0.14f, 0.1f, 0.1f), Mix(MossDk, Grassy, H(9, k)), k + 400, 1, 0.15f);
        }

        static void Sheet(MeshBuilder b, Vector3[] keys, float w0, float w1, float shift)
        {
            // (UV: across, and how long it has fallen)
            var p = Fittings.Smooth(keys, N(12, 6));
            int m = p.Length;
            float drop = 0f, all = 0f;
            for (int i = 1; i < m; i++) all += p[i].DistanceTo(p[i - 1]);
            const int C = 6;
            var ids = new int[m, C + 1];
            for (int i = 0; i < m; i++)
            {
                if (i > 0) drop += p[i].DistanceTo(p[i - 1]);
                var t = (p[Math.Min(i + 1, m - 1)] - p[Math.Max(i - 1, 0)]).Normalized();
                var n = X.Cross(t).Normalized();
                for (int j = 0; j <= C; j++)
                {
                    float s = j * 2f / C - 1f;
                    ids[i, j] = b.Vert(p[i] + X * (s * Mathf.Lerp(w0, w1, drop / all)) + V(0, 0, 0.08f * s * s) + n * 0.02f, n, new Color(shift, all, 1f), new Vector2(j / (float)C, drop / all));
                }
            }
            for (int i = 0; i < m - 1; i++) for (int j = 0; j < C; j++) { b.Tri(ids[i, j], ids[i + 1, j], ids[i + 1, j + 1]); b.Tri(ids[i, j], ids[i + 1, j + 1], ids[i, j + 1]); }
        }

        static void Water(MeshBuilder b, Vector3 c, Func<float, float, Vector3> at, int seg, int rings)
        {
            // (UV: metres; red: how near the edge, so the shader can lay foam there)
            b.Use(Pond);
            int mid = b.Vert(c + at(0, 0), Y, new Color(0, 0, 0), new Vector2(c.X, c.Z));
            var last = new int[seg];
            for (int r = 1; r <= rings; r++)
            {
                var row = new int[seg];
                for (int k = 0; k < seg; k++) { var p = c + at(Mathf.Tau * k / seg, r / (float)rings); row[k] = b.Vert(p, Y, new Color(r / (float)rings, 0, 0), new Vector2(p.X, p.Z)); }
                for (int k = 0; k < seg; k++)
                {
                    int l = (k + 1) % seg;
                    if (r == 1) b.Tri(mid, row[k], row[l]);
                    else { b.Tri(last[k], row[k], row[l]); b.Tri(last[k], row[l], last[l]); }
                }
                last = row;
            }
            Plain(b);
        }

        /// <summary>The water: from the rock into the upper basin, over its lip into the pool.</summary>
        static void Flume(Work w)
        {
            var b = w.B;
            Water(b, Basin + Y * 0.06f, (a, r) => V(Mathf.Cos(a) * 0.9f * r, 0, Mathf.Sin(a) * 0.7f * r), 18, 2);
            b.Use(Fall);
            Sheet(b, new[] { V(0, 3.0f, 4.0f), V(0, 2.95f, 3.72f), V(0, 2.5f, 3.52f), V(0, 1.78f, 3.44f) }, 0.24f, 0.36f, 0f);
            Sheet(b, new[] { V(0, 1.79f, 2.4f), V(0, 1.75f, 2.14f), V(0, 1.35f, 1.97f), V(0, PoolY[0], 1.9f) }, 0.32f, 0.5f, 0.5f);
            Plain(b);
        }

        static void Pool(Work w, float y) => Water(w.B, Y * y, (a, r) => Rim(a, 1.03f * r), N(48, 24), N(8, 4));

        const float DeckX = -4.65f, DeckY = 0.34f;
        static void Deck(Work w)
        {
            var b = w.B;
            for (int i = 0; i < 13; i++) b.Slab(V(DeckX, 0.3f, -2.9f + 0.46f * i), X, Fwd, V(2.1f, 0.08f, 0.44f), Vary(Plank, 2, i, 0.16f));
            foreach (float z in new[] { -2.95f, 0f, 2.7f })
            {
                b.Beam(V(-5.6f, 0.19f, z), V(-3.7f, 0.19f, z), 0.14f, 0.13f, Palette.Wood);
                using (b.Of(Finish.Stone)) foreach (float x in new[] { -5.5f, -3.8f }) b.RoundBox(V(x, 0.03f, z), V(0.3f, 0.26f, 0.3f), 0.05f, StoneC, 1);
            }
            foreach (float x in new[] { -5.66f, -3.64f }) b.Beam(V(x, 0.2f, -3.1f), V(x, 0.2f, 2.825f), 0.07f, 0.24f, Palette.Wood.Darkened(0.1f));
            w.Box(DeckX, 0.17f, -0.13f, 2.12f, 0.34f, 6.0f);
            w.Ramp(V(DeckX, DeckY, -3.05f), V(DeckX, 0f, -3.8f), 2.1f);
            // a plank to walk up it by
            using (b.PushXf(new Transform3D(new Basis(X, Mathf.Atan2(0.34f, 0.8f)), V(DeckX, 0.17f, -3.5f)))) for (int k = -1; k <= 1; k++) b.Box(V(k * 0.31f, 0, 0), V(0.29f, 0.05f, 0.92f), Vary(Plank, 9, k + 2, 0.16f));
        }

        static void BathPosts(Work w)
        {
            var b = w.B;
            foreach (float z in new[] { -2.6f, 2.4f })
            {
                foreach (float x in new[] { -5.5f, -3.75f }) { Turn(b, V(x, DeckY, z), Palette.Wood, 10, 0.12f, 0, 0.12f, 0.2f, 0.085f, 0.27f, 0.085f, 1.86f, 0.12f, 1.94f, 0.1f, 2.06f, 0.1f, 2.3f); w.Box(x, 1.5f, z, 0.2f, 2.4f, 0.2f); }
                b.Beam(V(-5.75f, 2.67f, z), V(-3.45f, 2.67f, z), 0.15f, 0.17f, Palette.Wood);
            }
            foreach (float x in new[] { -5.5f, -3.75f })
            {
                b.Beam(V(x, 2.62f, -3f), V(x, 2.62f, 2.8f), 0.16f, 0.18f, Palette.Wood);
                foreach (var (z, s) in new[] { (-2.52f, 1f), (2.32f, -1f) }) b.Arch(V(x, 1.95f, z), Z * s, 0.5f, 0.55f, 0.07f, 0.09f, Palette.Wood);
            }
        }

        static void BathRoof(Work w)
        {
            var b = w.B;
            Plain(b);
            using (b.PushXf(V(-4.62f, 0, 0))) BuildingMesher.SweptGable(b, 1.65f, 2.7f, 1.35f, -3.3f, 3.1f, "shingles", Palette.Hex("#8f6a4c"), Dark, 21, 0.35f, 0.06f, w.Snow);
            Plain(b);
            foreach (int s in Sides)
            {
                w.Solid.Fan(Light, V(s * 1.35f, 1.65f, 0), [V(-4.62f + s * 1.65f, 2.76f, -3.3f), V(-4.62f + s * 1.65f, 2.76f, 3.1f), V(-4.62f, 4.1f, 3.1f), V(-4.62f, 4.1f, -3.3f)]);
                w.Solid.Fan(Light, V(-s * 1.35f, -1.65f, 0), [V(-4.62f + s * 1.65f, 2.7f, -3.3f), V(-4.62f + s * 1.65f, 2.7f, 3.1f), V(-4.62f, 4.04f, 3.1f), V(-4.62f, 4.04f, -3.3f)]);
            }
        }

        static void BathHouse(Work w)
        {
            var b = w.B;
            Palings(b, V(-5.52f, 1.42f, -0.1f), Z, X, 4.8f, 2.16f, 0.06f, 16, Jade, 7);
            using (b.Of(Finish.Wood)) b.Slab(V(-5.56f, 1.42f, -0.1f), Z, -X, V(4.78f, 2.14f, 0.02f), Jade.Darkened(0.25f), true);
            w.Box(-5.53f, 1.42f, -0.1f, 0.1f, 2.16f, 4.8f);
            b.RoundBox(V(-5.2f, 0.76f, -0.1f), V(0.52f, 0.07f, 3.6f), 0.03f, Light, 1);
            foreach (float z in new[] { -1.7f, -0.1f, 1.5f }) b.RoundBox(V(-5.2f, 0.53f, z), V(0.4f, 0.4f, 0.1f), 0.02f, Dark, 1);
            w.Box(-5.2f, 0.57f, -0.1f, 0.5f, 0.46f, 3.6f);
            foreach (float z in new[] { 0.2f, 0.95f }) w.Seats.Add((V(-5.12f, 0.8f, z), V(-4.45f, DeckY, z), -Mathf.Pi * 0.5f, false));
            Color[] cloth = { White, Palette.Hex("#8fc6c8"), Palette.Hex("#f0b7a4") };
            using (b.Of(Finish.Cloth))
                for (int k = 0; k < 4; k++)
                    for (int j = 0; j < 3 - k % 2; j++) b.RoundBox(V(-5.2f, 0.84f + 0.09f * j, -1.55f + 0.4f * k), V(0.34f - 0.01f * j, 0.085f, 0.3f), 0.035f, cloth[(j + k) % 3], 2);
            using (b.Of(Finish.Metal)) b.Tube(new[] { V(-5.4f, 1.95f, -2.2f), V(-5.4f, 1.95f, 2.0f) }, 0.025f, Gold, 6);
            Color[] hung = { Palette.Hex("#e8857a"), White, Palette.Hex("#6fb6c4") };
            for (int k = 0; k < 3; k++) b.Curtain(V(-5.35f, 1.97f, 0.4f + 0.62f * k), Z, X, 0.44f, 0.75f, hung[k]);
            Bucket(b, V(-4.1f, DeckY, 1.7f), 0.19f, 0.3f, Palette.WoodLight); Bucket(b, V(-4.45f, DeckY, 2.05f), 0.16f, 0.26f, Palette.WoodLight);
            using (b.PushXf(V(-4.0f, DeckY, -2.1f))) PropMeshes.Build(b, "barrel", -1, 3);
            Plain(b);
            w.Box(-4.0f, DeckY + 0.45f, -2.1f, 0.62f, 0.9f, 0.62f);
            foreach (float z in new[] { -2.2f, 0f, 2.0f }) { b.HangingLantern(V(-3.75f, 2.53f, z), 0.18f, 0.9f); }
            Plain(b);
            w.Lamps.Add(V(-3.9f, 2.1f, -1.2f)); w.Lamps.Add(V(-3.9f, 2.1f, 1.3f));
        }

        internal static readonly Vector3[] LanternsAt = { new(3.95f, 0, -2.35f), new(3.75f, 0, 2.5f), new(-2.6f, 0, -3.7f) };
        static void StoneLanterns(Work w)
        {
            var b = w.B;
            foreach (var p in LanternsAt)
            {
                using (b.Of(Finish.Stone))
                {
                    Turn(b, p, StoneC, 8, 0.32f, 0, 0.34f, 0.14f, 0.18f, 0.2f, 0.14f, 0.3f, 0.13f, 0.85f, 0.26f, 0.95f, 0.3f, 1.02f, 0, 1.021f);
                    foreach (int sx in Sides) foreach (int sz in Sides) b.Box(p + V(sx * 0.18f, 1.19f, sz * 0.18f), V(0.08f, 0.36f, 0.08f), StoneC);
                    Turn(b, p + Y * 1.36f, w.Snow ? SnowC : StoneC.Darkened(0.1f), 8, 0, 0, 0.46f, 0, 0.44f, 0.08f, 0.2f, 0.26f, 0.1f, 0.3f, 0.12f, 0.4f, 0, 0.48f);
                }
                b.Use(Mat.NightGlow);
                b.Box(p + Y * 1.19f, V(0.28f, 0.33f, 0.28f), Palette.Hex("#ffd98a"));
                Plain(b);
                w.Box(p + Y * 0.9f, V(0.5f, 1.8f, 0.5f));
                w.Lamps.Add(p + Y * 1.3f);
            }
        }

        static void Green(Work w)
        {
            var b = w.B;
            var t = V(4.3f, 0, 0.6f);
            b.Limb(new[] { t - Y * 0.1f, t + V(-0.2f, 1f, 0), t + V(-0.7f, 1.9f, -0.1f), t + V(-1.4f, 2.6f, -0.2f) }, new[] { 0.2f, 0.16f, 0.13f, 0.08f }, Palette.Wood, 8); b.Limb(new[] { t + V(-0.3f, 1.3f, 0), t + V(0.3f, 2.2f, 0.3f), t + V(0.5f, 2.8f, 0.4f) }, new[] { 0.12f, 0.09f, 0.06f }, Palette.Wood, 7);
            w.Box(t + V(-0.1f, 1f, 0), V(0.4f, 2f, 0.4f));
            var pink = Palette.Hex("#f3a9bf");
            (float X, float Yy, float Zz, float R)[] tops = { (-1.6f, 2.8f, -0.3f, 0.85f), (-0.8f, 3.2f, 0.1f, 0.95f), (0.4f, 3.1f, 0.5f, 0.85f), (-0.3f, 2.7f, -0.6f, 0.7f), (-2.2f, 2.5f, 0.1f, 0.6f) };
            for (int k = 0; k < tops.Length; k++)
            {
                var (x, y, z, r) = tops[k];
                var c = t + V(x, y, z);
                b.Lump(c, V(r, r * 0.62f, r * 0.9f), w.Snow ? SnowC : Vary(pink, 2, k, 0.12f), k, N(3, 1), 0.2f);
                if (!w.Snow && Rich) for (int q = 0; q < 16; q++) { float a = q * 2.4f, e = 0.9f * Mathf.Sin(q * 1.7f); var d = V(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)); Blooms(b, c + d * V(r, r * 0.62f, r * 0.9f) * 1.02f, d + Y * 0.3f, 0.11f, q % 2 == 0 ? White : Palette.Hex("#fbd3de"), q); }
            }
            float[] at = { -0.9f, -0.6f, 0.45f, 0.62f, 0.8f, 2.3f, 2.5f, -2.35f, -2.1f };
            for (int k = 0; k < at.Length; k++) { var q = Rim(at[k], 1.5f); for (int j = 0; j < 6; j++) b.Blade(q, q + V(Mathf.Cos(j * 1.1f) * 0.5f, 0.55f + 0.12f * (j % 2), Mathf.Sin(j * 1.1f) * 0.5f), 0.13f, w.Snow ? Mix(Grassy, SnowC, 0.6f) : Vary(Grassy, 3, j, 0.2f), 0.3f, 3); }
            // somebody has left a wooden duck in the pool (it swims about: Moving)
            var m = new MeshBuilder();
            var yellow = Palette.Hex("#f2c14e");
            m.Lump(Y * 0.05f, V(0.14f, 0.12f, 0.2f), yellow, 1, N(2, 1), 0.04f); m.Sphere(V(0, 0.22f, -0.13f), 0.09f, yellow, N(7, 5), N(10, 7)); m.Lump(V(0, 0.2f, -0.24f), V(0.05f, 0.025f, 0.06f), Palette.Hex("#e8862e"), 1, 1, 0); m.Lump(V(0, 0.12f, 0.17f), V(0.05f, 0.05f, 0.07f), yellow, 2, 1, 0);
            foreach (int s in Sides) m.Sphere(V(s * 0.065f, 0.25f, -0.18f), 0.017f, Palette.Ink, 4, 6);
            w.Moving.Add(("duck", V(1.1f, WaterY, -0.4f), 0f, m));
        }

        /// <summary>Places to soak in: on the ledge of stones all round, but for the steps and the fall.</summary>
        internal static IEnumerable<(Vector3 At, Vector3 Stand, float Yaw)> Soaks()
        {
            foreach (float a in new[] { -0.75f, -0.1f, 0.55f, 2.5f, 3.25f, 3.95f })
            {
                Vector3 p = Rim(a, 0.9f), q = Rim(a, 0.5f);
                yield return (p + Y * 0.24f, q + Y * (BedY + 0.02f), Mathf.Atan2(p.X, p.Z));
            }
        }

        /// <summary>Puffs of steam over the pool (their shader moves them). A vertex lies where its puff is headed; UV: which corner; UV2: a phase, how large.</summary>
        internal static Mesh Vapour(int count, float rx, float rz, float big, int seed)
        {
            Vector3[] v = new Vector3[count * 4]; Vector2[] uv = new Vector2[count * 4], uv2 = new Vector2[count * 4]; var ix = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f, r = Mathf.Sqrt((i + 0.5f) / count), ph = H(seed, i), size = big * (0.7f + 0.6f * H(seed + 1, i));
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = V(Mathf.Cos(a) * rx * r, 0, Mathf.Sin(a) * rz * r); uv[i * 4 + k] = new Vector2(k is 1 or 2 ? 1 : 0, k >= 2 ? 1 : 0); uv2[i * 4 + k] = new Vector2(ph, size); }
                int o = i * 4, t = i * 6;
                ix[t] = o; ix[t + 1] = o + 1; ix[t + 2] = o + 2; ix[t + 3] = o; ix[t + 4] = o + 2; ix[t + 5] = o + 3;
            }
            using var arr = new Godot.Collections.Array();
            arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.TexUV2] = uv2; arr[(int)Mesh.ArrayType.Index] = ix;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            GC.KeepAlive(arr);
            return mesh;
        }
    }
}
