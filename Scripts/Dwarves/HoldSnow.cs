// What the mountain winters have done to Emberhold (sketched in tools/blender_sketch/dwarfhold.py: snowed): dark where water
// runs down its stone, white where the wind drives the snow against it (Weather); snow lies on whatever faces up and stands
// under the sky, as thick as what it lies on is wide, its edges rounded off, and icicles hang in rows from the ledges (Lay).
// It works on the triangles a MeshBuilder has built, whatever they are, and is pure arithmetic (any thread: the material is
// handed in).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Dwarves
{
    public static class HoldSnow
    {
        static readonly Color White = Palette.Hex("#f4f8fc"), Shade = Palette.Hex("#cfdeec"), Ice = Palette.Hex("#b9dcf0"), IceD = Palette.Hex("#8fc0e0");

        static float H(int a, int b) => Faceted.H(a, b);
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

        /// <summary>The stone with the weather on it; glows: what keeps its colours.</summary>
        public static void Weather(MeshBuilder b, params Material[] glows) => b.Recolour((p, n, c) =>
        {
            // (water runs down what is steep, and leaves it dark; hoar where the wind blows)
            float steep = Smooth(0.6f, 0.15f, Mathf.Abs(n.Y));
            float run = steep * Smooth(0.52f, 0.8f, 0.75f * Crust.Noise(p.X * 1.2f + p.Z, p.Y * 0.1f, 91, 2.2f) + 0.25f * Crust.Noise(p.X - p.Z, p.Y, 92, 3f));
            float hoar = Smooth(-0.35f, 0.25f, n.Y) * Smooth(0.6f, 0.86f, 0.6f * Crust.Noise(p.X - 0.6f * p.Z, p.Y, 93, 6f) + 0.4f * Crust.Noise(p.X + p.Z, p.Y, 94, 1.9f));
            // (and snow that sticks to what leans)
            float coat = Smooth(0.28f, 0.6f, n.Y) * Smooth(0.34f, 0.5f, 0.6f * Crust.Noise(p.X, p.Z, 95, 5f) + 0.4f * Crust.Noise(p.X + p.Y, p.Z, 96, 1.7f));
            // (a colour's alpha says what it is made of: it stays, but under a coat of snow)
            var o = c.Darkened(0.26f * run).Lerp(Shade, 0.4f * hoar).Lerp(White, 0.9f * coat);
            return new Color(o.R, o.G, o.B, coat > 0.5f ? 1f : c.A);
        }, glows);

        /// <summary>How high the castle stands over every patch of ground, to tell what lies under the sky.</summary>
        public sealed class Sky
        {
            const float Cell = 0.8f;
            readonly Dictionary<(int, int), float> top = new();

            public Sky(IEnumerable<MeshBuilder> parts)
            {
                foreach (var part in parts)
                    foreach (var (_, a, b, c, _) in part.Triangles())
                    {
                        // (points all over the triangle, closer than the cells)
                        float far = Mathf.Max((b - a).Length(), Mathf.Max((c - b).Length(), (a - c).Length()));
                        int n = Math.Clamp(Mathf.CeilToInt(far / (Cell * 0.7f)), 1, 80);
                        for (int i = 0; i <= n; i++)
                            for (int j = 0; j <= n - i; j++)
                            {
                                var p = a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n);
                                var k = (Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell));
                                if (!top.TryGetValue(k, out float y) || y < p.Y) top[k] = p.Y;
                            }
                    }
            }

            /// <summary>Is something over this point (more than two metres up)?</summary>
            public bool Over(Vector3 p) => top.TryGetValue((Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell)), out float y) && y > p.Y + 2f;
        }

        /// <summary>The snow and the icicles on what src built, in a builder of its own; under: is this point in the ground?</summary>
        public static MeshBuilder Lay(MeshBuilder src, Material mat, Material[] glows, Sky sky, int seed, bool plain, Func<Vector3, bool> under)
        {
            var dst = new MeshBuilder(mat);
            var crust = new Crust(src, glows);
            List<Vector3> P = crust.P, N = crust.N;
            void Out(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3 way)
            {
                var n = (b - a).Cross(c - a);
                if (n.LengthSquared() < 1e-12f) return;
                n = n.Normalized();
                dst.Triangle(a, b, c, col, n.Dot(way) < 0f ? -n : n);
            }

            // the faces that look up, in patches that hang together
            float least = plain ? 0.7f : 0.12f;
            var of = new int[crust.Faces];
            for (int f = 0; f < of.Length; f++) of[f] = N[f].Y >= 0.52f && crust.Area[f] >= 0.02f ? f : -1;
            int Root(int f) { while (of[f] != f) f = of[f] = of[of[f]]; return f; }
            for (int f = 0; f < of.Length; f++)
                for (int j = 0; j < 3 && of[f] >= 0; j++)
                    foreach (int g in crust.Beyond(f, j))
                        if (of[g] >= 0 && N[g].Dot(N[f]) > 0.8f) { int a = Root(f), c = Root(g); if (a != c) of[Math.Max(a, c)] = Math.Min(a, c); }
            var patches = new Dictionary<int, List<int>>();
            for (int f = 0; f < of.Length; f++)
                if (of[f] >= 0)
                {
                    int r = Root(f);
                    if (!patches.TryGetValue(r, out var into)) patches[r] = into = new();
                    into.Add(f);
                }

            foreach (var faces in patches.Values)
            {
                // its rim: where it ends, and the way out of it there
                var rims = new List<(int F, int J, Vector3 Out, float Len)>();
                var inward = new Dictionary<long, Vector3>();
                float area = 0f, round = 0f;
                foreach (int f in faces)
                {
                    area += crust.Area[f];
                    for (int j = 0; j < 3; j++)
                    {
                        if (crust.Beyond(f, j).Any(g => of[g] >= 0 && N[g].Dot(N[f]) > 0.8f)) continue;
                        Vector3 a = P[f * 3 + j], b = P[f * 3 + (j + 1) % 3];
                        var o = (b - a).Cross(N[f]); o.Y = 0f;
                        float len = (b - a).Length();
                        if (o.LengthSquared() < 1e-10f || len < 0.03f) continue;
                        o = o.Normalized();
                        if (o.Dot((a + b) * 0.5f - crust.Mid(f)) < 0f) o = -o;
                        rims.Add((f, j, o, len)); round += len;
                        foreach (var v in new[] { a, b })
                        {
                            long k = Crust.Key(v);
                            var was = inward.GetValueOrDefault(k);
                            // (an edge that goes straight on counts once)
                            if (was == Vector3.Zero || was.Normalized().Dot(-o) < 0.9f) inward[k] = was - o;
                        }
                    }
                }
                if (area < least || round < 0.1f) continue;
                var first = crust.Mid(faces[0]);
                int id = (int)(Crust.Key(first) % 1000003);
                if (H(seed, id & 0x7FFFFFF) > 0.93f * Smooth(0.45f, 0.7f, N[faces[0]].Y)) continue;
                float wide = 2f * area / round, thick = Mathf.Clamp(0.09f + 0.17f * wide, 0.12f, 0.85f) * (0.8f + 0.4f * H(seed + 1, id & 0x7FFFFFF)), inset = Mathf.Min(thick * 0.75f, wide * 0.32f);
                // (none under a roof, in the ground, or by what shines)
                int open = 0, all = 0; bool melts = false;
                foreach (var (f, j, o, len) in rims)
                    for (int q = 0, m = Math.Max(1, Mathf.RoundToInt(len / 2f)); q < m; q++)
                    {
                        var p = P[f * 3 + j].Lerp(P[f * 3 + (j + 1) % 3], (q + 0.5f) / m) - o * Mathf.Min(0.3f, wide * 0.4f);
                        all++;
                        if (!sky.Over(p) && !under(p)) open++;
                        melts |= crust.ByLit(p + Vector3.Up * 0.3f, 0.5f);
                    }
                if (melts || open < 0.35f * all) continue;

                float Swell(Vector3 p) => thick * (0.72f + 0.56f * Crust.Noise(p.X + 0.3f * p.Y, p.Z, seed + 2, 1.8f)) * (sky.Over(p) ? 0.3f : 1f);
                Vector3 Top(Vector3 p) => p + inward.GetValueOrDefault(Crust.Key(p)) * inset + Vector3.Up * Swell(p);
                var ring = new List<(Vector3 Base, Vector3 Top, Vector3 Out)>();
                float stride = plain ? 5f : 2.4f;
                foreach (int f in faces)
                {
                    ring.Clear();
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 a = P[f * 3 + j], b = P[f * 3 + (j + 1) % 3];
                        var rim = rims.Find(r => r.F == f && r.J == j);
                        ring.Add((a, Top(a), rim.Out));
                        if (rim.Out == Vector3.Zero) continue;
                        for (int q = 1, m = Mathf.CeilToInt(rim.Len / stride); q < m; q++)
                        {
                            var p = a.Lerp(b, (q + 0.5f * (H(id & 0xFFFFFF, f * 3 + j + q * 17) - 0.5f)) / m);
                            ring.Add((p, p - rim.Out * inset * (0.5f + 0.9f * H(id & 0xFFFFFF, f + q * 31)) + Vector3.Up * Swell(p), rim.Out));
                        }
                    }
                    var mid = ring.Aggregate(Vector3.Zero, (s, r) => s + r.Top) / ring.Count;
                    var white = White.Lerp(Shade, 0.3f * H(seed + 3, f));
                    if (ring.Count == 3) Out(ring[0].Top, ring[1].Top, ring[2].Top, white, Vector3.Up);
                    else for (int k = 0; k < ring.Count; k++) Out(mid + Vector3.Up * thick * 0.12f, ring[k].Top, ring[(k + 1) % ring.Count].Top, White.Lerp(Shade, 0.3f * H(seed + 3, f + k * 7)), Vector3.Up);
                    for (int k = 0; k < ring.Count; k++)
                    {
                        var (b0, t0, o) = ring[k];
                        var (b1, t1, _) = ring[(k + 1) % ring.Count];
                        if (o == Vector3.Zero) continue;
                        Vector3 low = o * 0.05f - Vector3.Up * 0.04f, w0 = b0 + low, w1 = b1 + low;
                        Out(w0, w1, t1, Shade, o + Vector3.Up * 0.2f); Out(w0, t1, t0, Shade.Lerp(White, 0.25f), o + Vector3.Up * 0.2f);
                    }
                }
            }

            // the icicles: from the edges of what looks down
            float step = plain ? 1.1f : 0.62f;
            for (int f = 0; f < crust.Faces; f++)
            {
                if (N[f].Y > -0.6f || crust.Area[f] < 0.2f) continue;
                var mid = crust.Mid(f);
                for (int j = 0; j < 3; j++)
                {
                    Vector3 a = P[f * 3 + j], b = P[f * 3 + (j + 1) % 3];
                    float len = (b - a).Length();
                    if (len < 0.5f || Mathf.Abs(b.Y - a.Y) > 0.5f * len || !crust.Rim(f, j, out _, out _)) continue;
                    var o = (a + b) * 0.5f - mid; o.Y = 0f;
                    if (o.LengthSquared() < 1e-10f) continue;
                    o = o.Normalized();
                    for (int q = 0, m = Math.Max(1, Mathf.RoundToInt(len / step)); q < m; q++)
                    {
                        var p = a.Lerp(b, (q + 0.2f + 0.6f * H(seed + f, j * 97 + q)) / m) - o * 0.12f;
                        float crowd = Crust.Noise(p.X + p.Z * 0.8f, p.Y * 0.4f + p.Z * 0.3f, seed + 5, 3.6f);
                        if (crowd < 0.46f || H(seed + f + 1, j * 97 + q) < 0.18f) continue;
                        float fall = (0.3f + 3.4f * (crowd - 0.46f)) * (0.35f + 1.1f * H(seed + f + 2, j * 97 + q)) * (plain ? 1.3f : 1f), r = 0.07f + 0.075f * fall;
                        if (fall < 0.25f || crust.ByLit(p, 0.4f) || crust.ByLit(p + Vector3.Down * fall, 0.3f) || under(p + Vector3.Down * fall) || sky.Over(p + o * 0.9f)) continue;
                        Icicle(p, r, fall, f + q);
                    }
                }
            }
            void Icicle(Vector3 p, float r, float fall, int k)
            {
                const int sides = 4;
                Vector3 tip = p + new Vector3((H(seed, k) - 0.5f) * 0.12f * fall, -fall, (H(seed + 1, k) - 0.5f) * 0.12f * fall), heart = p + Vector3.Down * fall * 0.3f;
                var ring = new Vector3[sides];
                for (int i = 0; i < sides; i++) { float t = Mathf.Tau * i / sides + k; ring[i] = p + new Vector3(Mathf.Cos(t) * r, 0.05f, Mathf.Sin(t) * r); }
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = ring[i], b = ring[(i + 1) % sides];
                    Out(a, b, tip, Ice.Lerp(i % 2 == 0 ? White : IceD, 0.45f), (a + b) * 0.5f - heart);
                }
            }
            return dst;
        }
    }
}
