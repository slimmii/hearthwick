// What a town's wall is built with: the stakes and ropes along the line it will follow, and the scaffolding, a lift of planks on lashed
// poles for as high as the masons are, a ladder from the ground up to each (climbed for real), their cut stone at its foot.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.World;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    public static partial class ProjectMeshes
    {
        static readonly Color[] Pennons = { Red, White };

        /// <summary>Stakes at the points (on the ground), a rope with pennants from each to the next.</summary>
        static void StakeLine(MeshBuilder b, Func<Vector3, float> g, params Vector3[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                var p = at[i] = at[i] with { Y = g(at[i]) };
                b.Cylinder(p - Y * 0.1f, p + Y * 0.8f, 0.05f, 0.04f, PoleC, N(7, 5)); b.Sphere(p + Y * 0.81f, 0.05f, Red, N(4, 3), N(7, 5));
                if (i > 0) Bunting(b, at[i - 1] + Y * 0.72f, p + Y * 0.72f, 0.16f, Mathf.Max(2, (int)(at[i - 1].DistanceTo(p) / 0.45f)), Pennons, 0.2f);
            }
        }

        static void StakeRun(Work w, Stretch f, float s0, float s1)
        {
            int k = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 3.2f));
            foreach (int sd in Sides)
            {
                var p = new Vector3[k + 1];
                for (int i = 0; i <= k; i++) p[i] = f.P(Mathf.Lerp(s0 + 0.9f, s1 - 0.9f, i / (float)k), 0f, sd * 1.5f);
                StakeLine(w.B, v => f.Gr(v.Dot(f.U), v.Dot(f.N)), p);
            }
        }

        /// <summary>Scaffolding before a face: poles at the points of outer, planks from there in to inner, a floor of them at each lift that has come
        /// (Stage: when; High: how high it is at a point), a ladder up to each from the ground outside. gap: no planks and no ladder there on the first lift
        /// (a road goes through under it).</summary>
        static void Staging(Work w, Func<Vector3, float> g, Vector3[] outer, Vector3[] inner, (int Stage, Func<int, float> High)[] lifts, int seed, int gap = -1)
        {
            int n = outer.Length;
            var ladders = new List<int>();
            for (int k = 0; k < lifts.Length; k++)
            {
                if (w.Stage < lifts[k].Stage) break;
                var b = w.At(lifts[k].Stage);
                // the ladder: each at another place along it
                int climb = k == 0 ? 0 : k == 1 ? n - 2 : (n - 1) / 2;
                if (climb == gap) climb = Mathf.Max(0, gap - 1);
                if (k > 0 && climb == 0) climb = n - 2;
                // (too short for a bay of their own: beside the one that is there)
                float beside = ladders.Count(l => l == climb) * 0.62f;
                ladders.Add(climb);
                for (int i = 0; i < n; i++)
                {
                    float y = lifts[k].High(i), from = k == 0 ? g(outer[i]) - 0.2f : lifts[k - 1].High(i) + 0.95f, j = 0.03f * Mathf.Sin(i * 7 + k + seed);
                    Vector3 o = outer[i] with { Y = 0f }, q = inner[i] with { Y = 0f }, way = (o - q).Normalized();
                    Bar(o + Y * from + way * j, o + Y * (y + 1.05f), 0.058f, k == 0);
                    Lash(b, o + Y * (y - 0.12f)); Lash(b, o + Y * (y + 0.86f));
                    Bar(o + Y * (y - 0.07f) + way * 0.2f, q + Y * (y - 0.07f), 0.045f, false);
                    if (i + 1 == n) break;
                    Vector3 o1 = outer[i + 1] with { Y = lifts[k].High(i + 1) }, q1 = inner[i + 1] with { Y = o1.Y }, o0 = o + Y * y, q0 = q + Y * y;
                    bool open = k == 0 && i == gap;
                    var along = (o1 - o0).Normalized();
                    if (!open)
                    {
                        Bar(o0 - along * 0.2f - Y * 0.13f + way * 0.07f, o1 + along * 0.2f - Y * 0.11f + way * 0.07f, 0.046f, false);
                        // (one brace a bay, the other way round on the next lift)
                        if (((i + k) & 1) == 0 && i != climb) { float below = k == 0 ? g(outer[i]) + 0.1f : lifts[k - 1].High(i) + 0.1f; Bar(o with { Y = below } + way * 0.1f, o1 - Y * 0.2f + way * 0.1f, 0.04f, false); }
                        for (int r = 0; r < 3; r++)
                        {
                            Vector3 a = q0.Lerp(o0, r / 3f + 0.01f), e = q0.Lerp(o0, (r + 1) / 3f - 0.01f), a1 = q1.Lerp(o1, r / 3f + 0.01f), e1 = q1.Lerp(o1, (r + 1) / 3f - 0.01f);
                            var c = Vary(Plank, seed + k * 5 + r, i, 0.16f);
                            float up = 0.035f + 0.008f * ((r + i) % 2);
                            using (b.Of(Finish.Wood))
                            {
                                b.Fan(c, Y, [a + Y * up, e + Y * up, e1 + Y * up, a1 + Y * up]); b.Fan(c.Darkened(0.3f), -Y, [a - Y * 0.012f, e - Y * 0.012f, e1 - Y * 0.012f, a1 - Y * 0.012f]);
                                b.Fan(c.Darkened(0.12f), way, [e - Y * 0.012f, e1 - Y * 0.012f, e1 + Y * up, e + Y * up]); b.Fan(c.Darkened(0.12f), -way, [a - Y * 0.012f, a1 - Y * 0.012f, a1 + Y * up, a + Y * up]);
                            }
                        }
                        w.Hull(true, o0 - Y * 0.05f, o1 - Y * 0.05f, q0 - Y * 0.05f, q1 - Y * 0.05f, o0 + Y * 0.04f, o1 + Y * 0.04f, q0 + Y * 0.04f, q1 + Y * 0.04f);
                        if (i != climb)
                        {
                            Bar(o0 + Y * 0.86f - along * 0.15f + way * 0.05f, o1 + Y * 0.88f + along * 0.15f + way * 0.05f, 0.042f, false);
                            Guard(w, o0, o1, 0.05f, 0.95f);
                        }
                    }
                    if (i != climb) continue;
                    var sd = way.Cross(Y);
                    var foot = (o + (o1 with { Y = 0f })) * 0.5f + way * 0.14f + sd * beside;
                    float y0 = g(foot + way * 0.36f), y1 = (o0.Y + o1.Y) * 0.5f;
                    foreach (int s in Sides) b.Beam(foot + sd * (s * 0.25f) + Y * (y0 - 0.1f), foot + sd * (s * 0.25f) + Y * (y1 + 1f), 0.05f, 0.07f, Light);
                    for (float r = y0 + 0.3f; r < y1 + 0.9f; r += 0.33f) b.Cylinder(foot - sd * 0.25f + Y * r, foot + sd * 0.25f + Y * r, 0.022f, 0.022f, Palette.Wood, N(6, 4), false, false);
                    w.Climbs.Add((foot + way * 0.36f + Y * (y0 + 0.02f), foot + way * 0.36f + Y * (y1 + 0.05f), ((q0 + q1) * 0.5f).Lerp((o0 + o1) * 0.5f, 0.42f) + sd * beside + Y * 0.07f, Mathf.Atan2(way.X, way.Z)));
                }
                void Bar(Vector3 a, Vector3 c, float r, bool solid)
                {
                    Loft(b, PoleC, 6, new[] { a, (a + c) * 0.5f + V(0.012f, 0, 0.01f), c }, new[] { r * 1.08f, r, r * 0.9f });
                    if (solid) w.Bar(a, c, r * 2f);
                }
            }
        }

        static void RunScaffold(Work w, Stretch f, TownWall line, int stage, float s0, float s1, int seed)
        {
            float Off(int post) => line.Posts[post].Gate ? 2.7f : 3.4f;
            float a = Off(f.R.From), c = f.L - Off(f.R.To);
            var (p0, p1) = Planked(f, a, f.L - c);
            Side(1, a, c, 1.62f, 2.5f);
            Side(-1, Mathf.Max(a, p0 + (f.R.Stair == 1 ? 0.5f : 0f)), Mathf.Min(c, p1 - (f.R.Stair == 2 ? 0.5f : 0f)), 1.86f, 2.72f);
            void Side(int sd, float q0, float q1, float inn, float outer)
            {
                if (q1 - q0 < 2f) return;
                int k = Mathf.Max(1, Mathf.RoundToInt((q1 - q0) / 2.5f));
                var o = new Vector3[k + 1]; var q = new Vector3[k + 1];
                for (int i = 0; i <= k; i++) { float s = Mathf.Lerp(q0, q1, i / (float)k); o[i] = f.P(s, 0, sd * outer); q[i] = f.P(s, 0, sd * inn); }
                float g0 = f.Gr(q0, sd * outer), g1 = f.Gr(q1, sd * outer);
                float S(int i) => Mathf.Lerp(q0, q1, i / (float)k);
                Staging(w, v => f.Gr(v.Dot(f.U), v.Dot(f.N)), o, q, new (int, Func<int, float>)[] { (1, i => Mathf.Lerp(g0, g1, i / (float)k) + 1.95f), (2, i => f.Yw(S(i)) - 0.95f) }, seed + sd);
            }
            // their cut stone, by the scaffold's foot
            if (stage < 4 && f.L > 9f) Stock(w, f.U, f.N, f.P(f.L * 0.5f, f.Gr(f.L * 0.5f, 3.7f), 3.7f), stage, seed);
        }

        static void TowerScaffold(Work w, Func<Vector3, float> g, (float T0, float T1)[] arcs, Func<float, Vector3> dir, float r, (int, float)[] over, int seed)
        {
            foreach (var (t0, t1) in arcs)
            {
                float a = t0 + 0.8f, e = t1 - 0.8f;
                if (e - a < 0.45f) continue;
                int k = Mathf.Max(1, Mathf.RoundToInt((e - a) / 0.52f));
                var o = new Vector3[k + 1]; var q = new Vector3[k + 1];
                for (int i = 0; i <= k; i++) { var d = dir(Mathf.Lerp(a, e, i / (float)k)); o[i] = d * (r + 1.55f); q[i] = d * (r + 0.66f); }
                float low = (g(o[0]) + g(o[^1])) * 0.5f;
                var lifts = new List<(int, Func<int, float>)> { (1, _ => low + 1.95f), (2, _ => -0.95f) };
                foreach (var (st, y) in over) lifts.Add((st, _ => y));
                Staging(w, g, o, q, lifts.ToArray(), seed);
            }
        }

        /// <summary>A stack of dressed stones that goes down as the work goes on, a trough of lime, a bucket.</summary>
        static void Stock(Work w, Vector3 u, Vector3 n, Vector3 at, int stage, int seed)
        {
            var b = w.B;
            int high = Mathf.Max(1, 4 - stage);
            using (b.Of(Finish.Stone))
                for (int r = 0; r < high; r++) for (int k = 0; k < 4 - r; k++) Cut(b, at + u * ((k + r * 0.5f) * 0.72f - 1.1f) + Y * (0.2f + 0.36f * r), u, n, 0.68f, 0.34f, 0.5f, HoneyOf(seed + r, k), 0.035f);
            w.Hull(true, Corners(at, u, n, 1.45f, 0.28f, 0.36f * high));
            var c = at + u * 2.2f;
            b.Slab(c + Y * 0.17f, u, n, V(1.0f, 0.3f, 0.6f), Palette.Wood); b.Slab(c + Y * 0.325f, u, n, V(0.86f, 0.03f, 0.46f), Lime, true);
            using (b.Of(Finish.Wood)) b.Cylinder(c + u * 0.8f, c + u * 0.8f + Y * 0.32f, 0.13f, 0.17f, Light, N(9, 6), true, true);
            w.Hull(true, Corners(c, u, n, 0.5f, 0.3f, 0.33f));
        }

        static Vector3[] Corners(Vector3 c, Vector3 u, Vector3 n, float hu, float hn, float high)
        {
            Vector3 a = u * hu, e = n * hn, y = Y * high, d = Y * 0.3f;
            return new[] { c - a - e - d, c + a - e - d, c - a + e - d, c + a + e - d, c - a - e + y, c + a - e + y, c - a + e + y, c + a + e + y };
        }
    }
}
