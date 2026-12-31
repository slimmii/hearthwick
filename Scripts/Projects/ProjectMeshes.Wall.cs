// A town's wall, part by part and stage by stage (which comes when: Model/WallPlan.cs; sketched in tools/blender_sketch/citywall.py):
// honey-coloured stone in courses with a battered foot, a walk on top behind battlements with little tiled caps, planks out over the town on
// brackets with a rail and flower boxes, stairs beside the gates. A part is made whole for the stage it is at (WallNode.cs swaps it), with
// what is new at that stage by itself if asked (Work.At). Every part has a frame of its own (WallAt): a stretch and a tower lie as
// the world does, with y 0 where one walks (a stretch: at its beginning), a gate is turned, x across its road and -z out of the town,
// with y 0 on the road. This file: the masons' stock and the stretches; .WallTowers.cs, .WallGates.cs and .WallSite.cs the rest.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Projects.Model;
using Hearthwick.World;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    public static partial class ProjectMeshes
    {
        static readonly Color[] Honey = { Palette.Hex("#e0c391"), Palette.Hex("#d3b27e"), Palette.Hex("#ead2a6"), Palette.Hex("#c7a272"), Palette.Hex("#dcbc8a"), Palette.Hex("#cdb594") };
        static readonly Color CoreC = Palette.Hex("#a68a62"), CapC = Palette.Hex("#f0ddb8"), RoofC = Palette.Hex("#cf5a40"), Timb = Palette.Hex("#6f4a30"), SlitC = Palette.Hex("#3a3028"), FlagStone = Palette.Hex("#cdbfa6");
        static readonly Color[] FlagC = { Palette.Hex("#c8413a"), Palette.Hex("#2f5d7c") };
        /// <summary>How high a course of stones is, how thick the parapet, how high its sill, how far out its middle is.</summary>
        const float Course = 0.48f, Par = 0.46f, SillH = 0.86f, ParO = TownWall.Half - Par * 0.5f + 0.1f;
        /// <summary>Where the rail is (out from the wall's middle: over the town), and beside a stair.</summary>
        const float RailO = -1.64f, StairRailO = -1.2f;

        /// <summary>Where a part's own frame lies in the world.</summary>
        public static Transform3D WallAt(WallPart p) => p.Run is { } r ? new Transform3D(Basis.Identity, new Vector3(r.A.X, r.YA, r.A.Z))
            : p.Post.Gate ? new Transform3D(new Basis(Vector3.Up, p.Post.Yaw), new Vector3(p.Post.At.X, p.Post.Road, p.Post.At.Z)) : new Transform3D(Basis.Identity, new Vector3(p.Post.At.X, p.Post.Walk, p.Post.At.Z));

        /// <summary>Makes a part as it is at a stage (0: staked out), any thread. ground: the world's height at a point; apart: what is new
        /// at that stage by itself (Work.Fresh).</summary>
        public static Work Wall(WallPlan plan, WallPart part, int stage, Func<float, float, float> ground, bool apart, bool snow)
        {
            var w = new Work(true) { Snow = snow, Stage = stage, Apart = apart };
            bool was = InSnow;
            InSnow = snow;
            try
            {
                var to = WallAt(part);
                float G(Vector3 p) { var q = to * p; return ground(q.X, q.Z) - to.Origin.Y; }
                if (part.Run != null) Curtain(w, plan.Line, part.Run, stage, G, part.Index * 37 + 11);
                else if (part.Post.Gate) Gatehouse(w, plan.Line, part, stage, G, part.Index * 37 + 5);
                else RoundTower(w, plan.Line, part, stage, G, part.Index * 37 + 3);
            }
            finally { InSnow = was; }
            w.B.Prepare(); w.Fresh.Prepare();
            return w;
        }

        // ------------------------------------------------------------------ the masons' stock

        static Vector3 W3(P2 p) => new(p.X, 0, p.Z);
        static Color HoneyOf(int seed, int k, float by = 0.12f) => Vary(Honey[Math.Min(5, (int)(H(seed, k) * 6f))], seed + 1, k, by);

        /// <summary>A dressed stone or a board on a face: along u, out of it n, its edges broken by r (plain: sharp).</summary>
        static void Cut(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float wide, float high, float deep, Color col, float r = 0.04f)
        {
            float was = b.Bevel;
            b.Bevel = Rich ? r : 0f;
            b.Slab(c, u, n, V(wide, high, deep), col, r <= 0f);
            b.Bevel = was;
        }

        /// <summary>Courses of stone on a face (at: a point of it at y 0, along, out) from s0 to s1: the rows from r0 up to r1, counted from lo, no
        /// lower than y0(s) and no higher than y1(s). skip(s, y): not there.</summary>
        static void Stones(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s0, float s1, float lo, int r0, int r1, Func<float, float> y0, Func<float, float> y1, int seed, Func<float, float, bool> skip = null,
            float wMin = 0.55f, float wMax = 1.15f, float moss = 1f, float high = Course)
        {
            using var _ = b.Of(Finish.Stone);
            for (int r = r0; r < r1; r++)
            {
                float ya = lo + r * high, s = s0 - (Rich ? 0.4f * H(seed, r) : 0f), wide = Rich ? 1f : 3.4f;
                for (int k = 0; s < s1 - 0.02f; k++)
                {
                    float ln = (wMin + (wMax - wMin) * H(seed + r * 31, k)) * wide, a = Mathf.Max(s, s0), e = Mathf.Min(s + ln, s1);
                    if (s1 - e < wMin * 0.4f) e = s1;
                    s = e < s1 ? s + ln : s1;
                    if (e - a < 0.1f) continue;
                    float m = (a + e) * 0.5f, top = y1(m), yb = Mathf.Min(ya + high, top), from = y0(m);
                    if (yb < from || ya > top - 0.07f || skip != null && skip(m, (ya + yb) * 0.5f)) continue;
                    int sd = seed * 7 + r * 71 + k * 3;
                    var c = HoneyOf(sd, 1);
                    float up = ya - from;
                    if (up < 1.1f && H(sd, 3) < 0.5f * moss * (1f - up / 1.2f)) c = c.Lerp(BuildingMesher.MossDark, 0.15f + 0.3f * H(sd, 4));
                    var (p, u, n) = at(m);
                    if (Rich) BuildingMesher.Pillow(b, p + u * (0.012f - (e - a) * 0.5f) + Y * (ya + 0.012f) - n * 0.01f, u, Y, n, e - a - 0.024f, yb - ya - 0.024f, 0.06f + 0.05f * H(sd, 5), c, sd, 0.04f, 0.012f);
                    else { var (p0, _, _) = at(a); var (p1, _, _) = at(e); b.Fan(c, n, [p0 + n * 0.042f + Y * ya, p1 + n * 0.042f + Y * ya, p1 + n * 0.042f + Y * yb, p0 + n * 0.042f + Y * yb]); }
                }
            }
        }

        /// <summary>A flag, a plank: only its upper side and its edges, from o along u and v, up n.</summary>
        static void Flag(MeshBuilder b, Vector3 o, Vector3 u, Vector3 v, Vector3 n, float wide, float deep, float thick, Color c, int seed)
        {
            if (Rich) BuildingMesher.Pillow(b, o, u, v, n, wide, deep, thick, c, seed, 0.015f, 0.004f);
            else b.Fan(c, n, [o + n * thick, o + u * wide + n * thick, o + u * wide + v * deep + n * thick, o + v * deep + n * thick]);
        }

        /// <summary>A merlon on the parapet's sill at c: stone, a slanting cap of tiles over it.</summary>
        static void Merlon(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float wide, int seed)
        {
            using (b.Of(Finish.Stone))
            {
                if (Rich)
                    for (int r = 0; r < 2; r++)
                    {
                        float t = 0.5f + ((r + seed) % 2 != 0 ? 0.12f : -0.12f);
                        foreach (var (q, e) in new[] { (0f, t), (t, 1f) }) Cut(b, c + Y * (0.21f + 0.42f * r) + u * (wide * ((q + e) * 0.5f - 0.5f)), u, n, wide * (e - q) - 0.014f, 0.408f, Par, HoneyOf(seed, r * 2 + (q > 0f ? 1 : 0), 0.14f), 0.045f);
                    }
                else Cut(b, c + Y * 0.42f, u, n, wide, 0.84f, Par, HoneyOf(seed, 1), 0f);
                Cut(b, c + Y * 0.875f, u, n, wide + 0.1f, 0.08f, Par + 0.14f, CapC, 0f);
            }
            float half = Par * 0.5f + 0.15f, hw = wide * 0.5f + 0.09f;
            var tile = InSnow ? BuildingMesher.RoofSnow : RoofC;
            foreach (int s in Sides)
            {
                Vector3 e0 = c + n * (s * half) + Y * 0.9f - u * hw, e1 = e0 + u * (2f * hw), r0 = c + Y * 1.18f - u * hw, r1 = r0 + u * (2f * hw);
                var nn = (e1 - e0).Cross(r0 - e0).Normalized(); if (nn.Y < 0f) nn = -nn;
                b.Fan(Rich ? tile.Darkened(0.3f) : tile, nn, [e0, e1, r1, r0]);
                if (Rich) BuildingMesher.Tiles(b, (a, t) => e0.Lerp(e1, a).Lerp(r0.Lerp(r1, a), t), _ => nn, _ => 0.012f, "rooftiles", tile, seed + s, !InSnow, size: 0.72f);
                BuildingMesher.UseToon(b);
            }
            foreach (int s in Sides) b.Fan(CoreC, u * s, [c + u * (s * (hw - 0.02f)) + n * half + Y * 0.9f, c + u * (s * (hw - 0.02f)) - n * half + Y * 0.9f, c + u * (s * (hw - 0.02f)) + Y * 1.18f]);
            using (b.Of(Finish.Clay)) b.Sweep(new[] { c + Y * 1.2f - u * (hw + 0.02f), c + Y * 1.215f, c + Y * 1.2f + u * (hw + 0.02f) }, new[] { 0.05f, 0.056f, 0.05f }, new[] { 0.05f, 0.056f, 0.05f }, tile.Darkened(0.1f), N(6, 4), roundCaps: false);
        }

        /// <summary>A stretch of the battlements from a to c (their middle, on the walk), the sill and what stands on it; sill, merlons: which of
        /// the two. Straight; whoever goes round a tower takes it in short ones.</summary>
        static void Battlement(MeshBuilder b, Vector3 a, Vector3 c, Vector3 n, float wide, int seed, bool merlon)
        {
            var u = (c - a) with { Y = 0f };
            float ln = u.Length(); u /= ln;
            var m = (a + c) * 0.5f;
            if (!merlon)
            {
                using (b.Of(Finish.Stone))
                {
                    // (each stands level: on a slope they climb in steps, so they reach down into the walk a little)
                    Cut(b, m + Y * (SillH * 0.5f - 0.1f), u, n, ln + 0.006f, SillH + 0.18f, Par, HoneyOf(seed, 3).Darkened(0.03f), 0.03f);
                    Cut(b, m + Y * (SillH + 0.02f), u, n, ln - 0.02f, 0.1f, Par + 0.12f, CapC, 0.025f);
                }
            }
            else Merlon(b, m + Y * (SillH + 0.06f), u, n, wide, seed);
        }

        /// <summary>An arrow slit in its frame, on a face.</summary>
        static void Slit(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float high = 1.3f)
        {
            using (b.Of(Finish.Stone)) Cut(b, c, u, n, 0.5f, high, 0.12f, CapC, 0.03f);
            b.Slab(c + n * 0.062f, u, n, V(0.12f, high - 0.35f, 0.012f), SlitC, true);
        }

        /// <summary>A turned post of a rail, its foot at p.</summary>
        static void RailPost(MeshBuilder b, Vector3 p, float k = 1f) => Turn(b, p, Timb, 8, 0.06f * k, 0, 0.045f * k, 0.2f, 0.055f * k, 0.52f, 0.04f * k, 0.82f, 0.07f * k, 0.92f, 0.07f * k, 1.0f, 0.045f * k, 1.05f, 0.06f * k, 1.12f, 0, 1.17f + 0.01f * k);

        /// <summary>A rail along the points (on what one walks on), a post at each (so stout: where two rails meet the one's is over the other's; 0: none); the hand's bar and one under it. It is bumped into.</summary>
        static void Rail(Work w, MeshBuilder b, float posts, params Vector3[] p)
        {
            for (int i = 0; i < p.Length; i++) if (posts > 0f) RailPost(b, p[i], posts);
            for (int i = 0; i + 1 < p.Length; i++)
            {
                using (b.Of(Finish.Wood)) { b.Cylinder(p[i] + Y * 0.95f, p[i + 1] + Y * 0.95f, 0.045f, 0.045f, Light, N(6, 4), false, false); b.Cylinder(p[i] + Y * 0.5f, p[i + 1] + Y * 0.5f, 0.03f, 0.03f, Timb, N(5, 3), false, false); }
                Guard(w, p[i], p[i + 1], 0.06f, 1.02f);
            }
        }

        /// <summary>What stops one along a line: t to either side of it, h high.</summary>
        static void Guard(Work w, Vector3 a, Vector3 c, float t, float h)
        {
            var d = (c - a) with { Y = 0f };
            if (d.LengthSquared() < 1e-4f) return;
            var n = d.Normalized().Cross(Y) * t;
            w.Hull(true, a - n, a + n, c - n, c + n, a - n + Y * h, a + n + Y * h, c - n + Y * h, c + n + Y * h);
        }

        /// <summary>The town's own banner: a flame on a hearthstone, a gilt edge, two tails; p the middle of its rod on the face.</summary>
        static void TownBanner(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float wide, float ln, Color col)
        {
            b.Beam(p - u * (wide * 0.5f + 0.15f) + n * 0.12f, p + u * (wide * 0.5f + 0.15f) + n * 0.12f, 0.05f, 0.05f, Timb);
            using (b.Of(Finish.Metal)) foreach (int s in Sides) { b.Sphere(p + u * (s * (wide * 0.5f + 0.17f)) + n * 0.12f, 0.05f, Gold, N(5, 3), N(8, 5)); b.Beam(p + u * (s * wide * 0.42f), p + u * (s * wide * 0.42f) + n * 0.13f, 0.035f, 0.035f, Iron); }
            Vector3 F(float x, float y, float o) => p + u * (x * wide * 0.5f) - Y * (y * ln) + n * (0.13f + 0.035f * Mathf.Sin(y * 7f + x) + o);
            using var _ = b.Of(Finish.Cloth);
            int m = N(9, 3);
            foreach (var (o, k, c) in new[] { (0f, 1f, Gold), (0.008f, 0.86f, col) })
            {
                var g = new Vector3[m + 1, 5];
                for (int i = 0; i <= m; i++) for (int j = 0; j < 5; j++) g[i, j] = F((j * 0.5f - 1f) * k, 0.86f * i / m * (o > 0f ? 0.985f : 1f), o);
                b.Grid(g, c, inside: (i, j) => g[i, j] - n);
                float y0 = 0.86f * (o > 0f ? 0.985f : 1f);
                foreach (int s in Sides) b.Fan(c, n, [F(0, y0, o), F(s * k, y0, o), F(s * k * 0.55f, o > 0f ? 0.965f : 1f, o)]);
            }
            // (its back, for who looks from the town's side of a gate)
            b.Fan(col.Darkened(0.2f), -n, [F(-1, 0, -0.01f), F(1, 0, -0.01f), F(1, 0.86f, -0.05f), F(-1, 0.86f, -0.05f)]);
            void Paint(Color c, float o, params float[] xy) { var q = new Vector3[xy.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = F(xy[i * 2], xy[i * 2 + 1], o); b.Fan(c, n, q); }
            const float y = 0.42f;
            Paint(Palette.Hex("#f4ead6"), 0.016f, -0.42f, y + 0.1f, 0.42f, y + 0.1f, 0.5f, y + 0.16f, -0.5f, y + 0.16f);
            Paint(Palette.Hex("#f2a13c"), 0.02f, -0.3f, y + 0.08f, -0.42f, y, 0f, y - 0.24f, 0.42f, y, 0.3f, y + 0.08f);
            Paint(Palette.Hex("#ffe08a"), 0.026f, -0.14f, y + 0.08f, -0.17f, y + 0.01f, 0f, y - 0.12f, 0.17f, y + 0.01f, 0.14f, y + 0.08f);
        }

        // ------------------------------------------------------------------ a stretch of wall

        /// <summary>A stretch's own measures: a point at s along it, y over its beginning's walk, o out from its middle.</summary>
        sealed class Stretch
        {
            public readonly WallRun R;
            public readonly Vector3 U, N;
            public readonly float L, Drop;
            readonly Func<Vector3, float> ground;
            public Stretch(WallRun r, Func<Vector3, float> g) { R = r; U = W3(r.U); N = W3(r.Out); L = r.Long; Drop = r.YC - r.YA; ground = g; }
            public float Yw(float s) => R.WalkAt(s) - R.YA;
            public float Gr(float s, float o) => ground(U * s + N * o);
            /// <summary>On the walk (up: over it).</summary>
            public Vector3 On(float s, float o, float up = 0f) => U * s + N * o + Y * (Yw(s) + up);
            public Vector3 P(float s, float y, float o) => U * s + N * o + Y * y;
            /// <summary>Along it as it climbs.</summary>
            public Vector3 Tilt => (U * (L - R.LevelA - R.LevelC) + Y * Drop).Normalized();
        }

        /// <summary>How far from a post's middle (a gate's shoulder) each thing begins: the wall itself, its parapet, its rail, the flags, the planks.</summary>
        static (float Body, float Par, float Rail, float Walk, float Planks) Begins(WallPostKind k) => k switch
        {
            WallPostKind.Hat => (TownWall.LevelOf(k), 2.45f, 2.15f, 2.2f, 2.1f),
            WallPostKind.Open => (TownWall.LevelOf(k), 2.62f, 2.36f, 2.75f, 2.4f),
            _ => (TownWall.LevelOf(k), 0f, 0f, 1.3f, 0.75f),
        };

        static void Curtain(Work w, TownWall line, WallRun run, int stage, Func<Vector3, float> g, int seed)
        {
            var f = new Stretch(run, g);
            float L = f.L;
            var a = Begins(line.Posts[run.From].Kind); var c = Begins(line.Posts[run.To].Kind);
            float s0 = a.Body, s1 = L - c.Body;
            Vector3 U = f.U, N_ = f.N;
            const float h = TownWall.Half;
            float low = 1e9f, high = -1e9f;
            for (float s = s0; s <= s1; s += 1f) foreach (float o in new[] { -h, h + 0.4f }) { float y = f.Gr(s, o); low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
            float lo = low - 0.3f;
            int rows = Mathf.CeilToInt((Mathf.Max(0f, f.Drop) - lo) / Course), half = Mathf.Clamp(Mathf.RoundToInt((Mathf.Min(0f, f.Drop) * 0.5f - lo) / Course * 0.55f), 3, rows - 2);
            if (stage == 0) { StakeRun(w, f, s0, s1); return; }
            if (stage < 5) RunScaffold(w, f, line, stage, s0, s1, seed);

            // the core, as high as it is by now
            float Top(float s) => stage == 1 ? f.Gr(s, h) + 0.75f : stage == 2 ? lo + half * Course : f.Yw(s) - 0.02f;
            int cuts = Mathf.Max(2, (int)((s1 - s0) / 2.5f));
            for (int i = 0; i < cuts; i++)
            {
                float p = Mathf.Lerp(s0, s1, i / (float)cuts), q = Mathf.Lerp(s0, s1, (i + 1) / (float)cuts), tp = Top(p), tq = Top(q);
                using (w.B.Of(Finish.Stone))
                {
                    foreach (int sd in Sides) w.B.Fan(CoreC, N_ * sd, [f.P(p, f.Gr(p, h * sd) - 0.8f, h * sd), f.P(q, f.Gr(q, h * sd) - 0.8f, h * sd), f.P(q, tq, h * sd), f.P(p, tp, h * sd)]);
                    w.B.Fan(CoreC.Lightened(0.08f), Y, [f.P(p, tp, -h), f.P(q, tq, -h), f.P(q, tq, h), f.P(p, tp, h)]);
                }
            }
            float deep = low - 1.2f;
            if (stage >= 3) w.Hull(false, f.P(s0, deep, -h - 0.04f), f.P(s0, deep, h + 0.08f), f.P(s1, deep, -h - 0.04f), f.P(s1, deep, h + 0.08f), f.On(s0, -h - 0.04f, 0.05f), f.On(s0, h + 0.08f, 0.05f), f.On(s1, -h - 0.04f, 0.05f), f.On(s1, h + 0.08f, 0.05f));
            else w.Hull(false, f.P(s0, deep, -h - 0.04f), f.P(s0, deep, h + 0.08f), f.P(s1, deep, -h - 0.04f), f.P(s1, deep, h + 0.08f), f.P(s0, Top(s0), -h - 0.04f), f.P(s0, Top(s0), h + 0.08f), f.P(s1, Top(s1), -h - 0.04f), f.P(s1, Top(s1), h + 0.08f));

            Foot(w, f, s0, s1, seed);
            (Vector3, Vector3, Vector3) Out(float s) => (U * s + N_ * h, U, N_);
            for (int k = 2; k <= 3 && k <= stage; k++)
            {
                int r0 = k == 2 ? 0 : half, r1 = k == 2 ? half : rows;
                Stones(w.At(k), Out, s0, s1, lo, r0, r1, s => f.Gr(s, h) + 0.62f, s => f.Yw(s) - 0.12f, seed);
                Stones(w.At(k), s => (U * s - N_ * h, U, -N_), s0, s1, lo, r0, r1, s => f.Gr(s, -h) - 0.2f, s => f.Yw(s) - 0.12f, seed + 5);
            }
            if (stage >= 3) Band(w.At(3), f, a.Par, L - c.Par, seed);
            bool stairs = run.Stair != 0;
            // (a stair's own way of counting: from the end it is at)
            float Se(float s) => run.Stair == 1 ? s : L - s;
            if (stage >= 4) Walk(w, f, a, c, seed);
            if (stage >= 4 && stairs) Stairs(w, w.At(4), f, Se, run.StairLong, seed + 60);
            if (stage >= 5)
            {
                float p0 = a.Par, p1 = L - c.Par;
                int k = Mathf.Max(2, Mathf.RoundToInt((p1 - p0) / 1.75f));
                for (int i = 0; i < k; i++)
                {
                    Vector3 q = f.On(Mathf.Lerp(p0, p1, i / (float)k), ParO), e = f.On(Mathf.Lerp(p0, p1, (i + 1f) / k), ParO);
                    Battlement(w.At(5), q, e, N_, (p1 - p0) / k * 0.58f, seed * 3 + i, false); Battlement(w.At(5), q, e, N_, (p1 - p0) / k * 0.58f, seed * 3 + i, true);
                }
                w.Hull(true, f.On(p0, ParO - 0.24f, -0.1f), f.On(p0, ParO + 0.24f, -0.1f), f.On(p1, ParO - 0.24f, -0.1f), f.On(p1, ParO + 0.24f, -0.1f), f.On(p0, ParO - 0.24f, 1.35f), f.On(p0, ParO + 0.24f, 1.35f), f.On(p1, ParO - 0.24f, 1.35f), f.On(p1, ParO + 0.24f, 1.35f));
                Rails(w, w.At(5), f, a.Rail, c.Rail, Se);
            }
            if (stage >= 6) Dress(w.At(6), f, s0, s1, a.Rail, c.Rail, seed);
        }

        /// <summary>The foot: great stones outside, battered, a course of them inside.</summary>
        static void Foot(Work w, Stretch f, float s0, float s1, int seed)
        {
            var b = w.At(1);
            const float h = TownWall.Half;
            int k = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 1.2f));
            float ln = (s1 - s0) / k;
            using var _ = b.Of(Finish.Stone);
            for (int i = 0; i < k; i++)
            {
                float s = s0 + ln * (i + 0.5f), y = Mathf.Min(f.Gr(s, h + 0.3f), f.Gr(s, h));
                for (int q = 0; q < 2; q++) Cut(b, f.P(s, y + 0.1f + 0.5f * q, h + 0.02f), f.U, f.N, ln - 0.03f, 0.48f, 0.62f - 0.26f * q, HoneyOf(seed + 9, i).Darkened(0.06f).Lerp(BuildingMesher.MossDark, 0.4f * Mathf.Pow(H(seed + 3, i + q), 2f)), 0.08f);
                Cut(b, f.P(s, f.Gr(s, -h) + 0.02f, -h - 0.02f), f.U, -f.N, ln - 0.03f, 0.44f, 0.2f, HoneyOf(seed + 19, i).Darkened(0.05f), 0.05f);
            }
        }

        /// <summary>The band of stone under the battlements, and what it rests on.</summary>
        static void Band(MeshBuilder b, Stretch f, float s0, float s1, int seed)
        {
            const float h = TownWall.Half;
            int k = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 1.2f));
            float ln = (s1 - s0) / k;
            var u = f.Tilt;
            using var _ = b.Of(Finish.Stone);
            for (int i = 0; i < k; i++)
            {
                float s = s0 + ln * (i + 0.5f);
                Cut(b, f.On(s, h + 0.1f, -0.03f), u, f.N, ln - 0.015f, 0.2f, 0.36f, Vary(CapC, seed, i, 0.06f), 0.05f);
                if (Rich) foreach (float t in new[] { -0.25f, 0.25f }) Cut(b, f.On(s + t * ln, h + 0.1f, -0.28f), f.U, f.N, 0.2f, 0.3f, 0.28f, HoneyOf(seed + 4, i).Darkened(0.08f), 0f);
            }
            foreach (float t in f.L > 12f ? new[] { 0.25f, 0.75f } : new[] { 0.5f }) Slit(b, f.On(f.L * t, h + 0.1f, -2.1f), f.U, f.N);
        }

        /// <summary>What one walks on: flags, and planks on brackets out over the town.</summary>
        static void Walk(Work w, Stretch f, (float Body, float Par, float Rail, float Walk, float Planks) a, (float Body, float Par, float Rail, float Walk, float Planks) c, int seed)
        {
            var b = w.At(4);
            Vector3 u = f.Tilt, up = u.Cross(f.N).Normalized();
            if (up.Y < 0f) up = -up;
            const float h = TownWall.Half, inn = TownWall.Inner;
            float w0 = a.Walk, w1 = f.L - c.Walk;
            int k = Mathf.Max(1, Mathf.RoundToInt((w1 - w0) / 0.86f));
            float ln = (w1 - w0) / k, tl = ln * f.L / (u.Dot(f.U) * f.L);
            using (b.Of(Finish.Stone))
                for (int i = 0; i < k; i++)
                    for (int q = 0; q < 2; q++)
                        Flag(b, f.On(w0 + ln * i, -h + 0.03f + 0.87f * q, -0.02f) + u * 0.01f, u, f.N, up, tl - 0.02f, 0.85f, 0.065f, Vary(Mix(FlagStone, StoneC, 0.5f * H(seed + i, q)), seed + q, i, 0.1f), seed + i * 2 + q);
            var (p0, p1) = Planked(f, a.Planks, c.Planks);
            if (p1 - p0 < 1f) return;
            k = Mathf.Max(1, Mathf.RoundToInt((p1 - p0) / N3(0.3f, 1.2f)));
            ln = (p1 - p0) / k; tl = ln / u.Dot(f.U);
            using (b.Of(Finish.Wood))
            {
                for (int i = 0; i < k; i++) Flag(b, f.On(p0 + ln * i, -inn, -0.01f) + u * 0.006f, u, f.N, up, tl - 0.012f, inn - h + 0.02f, 0.062f, Vary(Plank, seed + 2, i, 0.18f), seed + i);
                b.Fan(Plank.Darkened(0.35f), -up, [f.On(p0, -inn, -0.012f), f.On(p1, -inn, -0.012f), f.On(p1, -h, -0.012f), f.On(p0, -h, -0.012f)]);
                b.Fan(Plank.Darkened(0.15f), -f.N, [f.On(p0, -inn - 0.004f, -0.012f), f.On(p1, -inn - 0.004f, -0.012f), f.On(p1, -inn - 0.004f, 0.045f), f.On(p0, -inn - 0.004f, 0.045f)]);
            }
            k = Mathf.Max(1, Mathf.RoundToInt((p1 - p0) / 2.3f));
            for (int i = 0; i <= k; i++)
            {
                float s = Mathf.Clamp(Mathf.Lerp(p0, p1, i / (float)k), p0 + 0.12f, p1 - 0.12f);
                b.Beam(f.On(s, -h + 0.1f, -0.1f), f.On(s, -inn + 0.02f, -0.1f), 0.14f, 0.16f, Timb);
                b.Sweep(new[] { f.On(s, -h - 0.02f, -0.95f), f.On(s, -h - 0.2f, -0.58f), f.On(s, -inn + 0.1f, -0.17f) }, new[] { 0.06f, 0.075f, 0.06f }, new[] { 0.06f, 0.075f, 0.06f }, Timb, N(6, 4));
            }
            w.Hull(false, f.On(p0, -inn, -0.14f), f.On(p1, -inn, -0.14f), f.On(p0, -h, -0.14f), f.On(p1, -h, -0.14f), f.On(p0, -inn, 0.05f), f.On(p1, -inn, 0.05f), f.On(p0, -h, 0.05f), f.On(p1, -h, 0.05f));
        }
        static float N3(float rich, float plain) => Rich ? rich : plain;

        /// <summary>Where the planks run: not along a stair.</summary>
        static (float, float) Planked(Stretch f, float a, float c) => f.R.Stair switch { 1 => (f.R.StairLong + 0.1f, f.L - c), 2 => (a, f.L - f.R.StairLong - 0.1f), _ => (a, f.L - c) };

        static void Rails(Work w, MeshBuilder b, Stretch f, float a, float c, Func<float, float> se)
        {
            void Along(float s0, float s1, float o)
            {
                if (s1 - s0 < 0.3f) return;
                int k = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 2.3f));
                var p = new Vector3[k + 1];
                for (int i = 0; i <= k; i++) p[i] = f.On(Mathf.Lerp(s0, s1, i / (float)k), o, 0.05f);
                Rail(w, b, 1f, p);
            }
            if (f.R.Stair == 0) { Along(a, f.L - c, RailO); return; }
            float len = f.R.StairLong, land = WallRoute.StairTop;
            var (p0, p1) = f.R.Stair == 1 ? (len + 0.12f, f.L - c) : (a, f.L - len - 0.12f);
            Along(p0, p1, RailO);
            // beside the stair one looks down onto it; before its landing the way is open
            float q0 = se(land + 0.1f), q1 = se(len + 0.12f);
            Along(Mathf.Min(q0, q1), Mathf.Max(q0, q1), StairRailO);
            Rail(w, b, 0f, f.On(q1, StairRailO, 0.05f), f.On(q1, RailO, 0.05f));
        }

        /// <summary>Stairs up from the town along the wall: a landing by the walk, the steps down from it; se(s): s metres from the end they begin at.</summary>
        static void Stairs(Work w, MeshBuilder b, Stretch f, Func<float, float> se, float len, int seed)
        {
            const float mid = TownWall.StairOut, hw = TownWall.StairHalf, land = WallRoute.StairTop, l0 = 0.25f;
            float yTop = f.Yw(se(land)) + 0.03f, foot = f.Gr(se(len), -mid), rise = yTop - foot;
            int n = Mathf.Max(4, Mathf.RoundToInt(rise / 0.23f));
            float st = rise / n, go = (len - land) / n;
            float o0 = -(mid - hw), o1 = -(mid + hw);
            var way = f.U * Mathf.Sign(se(1f) - se(0f));
            Vector3 Q(float s, float y, float o) => f.P(se(s), y, o);
            float Under(float s) => f.Gr(se(s), o1) - 0.7f;
            using (b.Of(Finish.Stone))
            {
                for (int i = 0; i < n; i++)
                {
                    float s = land + go * (i + 0.5f), y = yTop - st * i;
                    // (the first step down is a step under the landing)
                    y -= st;
                    if (i == n - 1) { Cut(b, Q(s, y + 0.02f, -mid), f.U, f.N, go + 0.04f, 0.16f, 2f * hw + 0.1f, CapC, 0.03f); continue; }
                    b.Fan(CoreC, way, [Q(s + go * 0.5f, y - st - 0.02f, o0), Q(s + go * 0.5f, y - st - 0.02f, o1), Q(s + go * 0.5f, y - 0.05f, o1), Q(s + go * 0.5f, y - 0.05f, o0)]);
                    Cut(b, Q(s, y - 0.05f, -mid), f.U, f.N, go + 0.05f, 0.12f, 2f * hw + 0.1f, Vary(CapC, seed, i, 0.1f), 0.03f);
                    b.Fan(CoreC, -f.N, [Q(s - go * 0.5f, Under(s), o1), Q(s + go * 0.5f, Under(s), o1), Q(s + go * 0.5f, y - 0.06f, o1), Q(s - go * 0.5f, y - 0.06f, o1)]);
                }
                b.Fan(CoreC, -f.N, [Q(l0, Under(l0), o1), Q(land, Under(land), o1), Q(land, yTop - 0.06f, o1), Q(l0, yTop - 0.06f, o1)]);
                b.Fan(CoreC, -way, [Q(l0, Under(l0), o0), Q(l0, Under(l0), o1), Q(l0, yTop - 0.06f, o1), Q(l0, yTop - 0.06f, o0)]);
                Cut(b, Q((l0 + land) * 0.5f, yTop - 0.045f, -mid), f.U, f.N, land - l0 + 0.04f, 0.12f, 2f * hw + 0.1f, CapC, 0.03f);
            }
            float lo = f.Gr(se(land), o1) - 0.6f;
            int rows = Mathf.CeilToInt((yTop - lo) / 0.4f);
            Stones(b, s => (Q(l0 + s, 0f, o1), way, -f.N), 0f, len - l0, lo, 0, rows, s => f.Gr(se(l0 + s), o1) - 0.2f, s => (l0 + s < land ? yTop : yTop - (l0 + s - land) / (len - land) * rise) - 0.12f, seed, null, 0.4f, 0.8f, 0.6f, 0.4f);
            if (Rich) Stones(b, s => (Q(l0, 0f, o0 - s), -f.N, -way), 0f, 2f * hw, lo, 0, rows, s => f.Gr(se(l0), o1) - 0.2f, _ => yTop - 0.12f, seed + 3, null, 0.4f, 0.7f, 0.6f, 0.4f);
            // its rail, open to the walk; the mass under it
            var rail = new Vector3[5];
            for (int i = 0; i < 5; i++) { float s = Mathf.Lerp(land, len - 0.15f, i / 4f); rail[i] = Q(s, yTop - (s - land) / (len - land) * rise, o1 + 0.08f); }
            Rail(w, b, 1f, rail);
            Rail(w, b, 1.06f, Q(l0 + 0.08f, yTop, o0 + 0.12f), Q(l0 + 0.08f, yTop, o1 + 0.08f), rail[0]);
            float deep = Under(land) - 0.6f, end = f.Gr(se(len + 0.35f), -mid);
            w.Hull(false, Q(l0, deep, o0), Q(l0, deep, o1), Q(land, deep, o0), Q(land, deep, o1), Q(l0, yTop, o0), Q(l0, yTop, o1), Q(land, yTop, o0), Q(land, yTop, o1));
            w.Hull(false, Q(land, deep, o0), Q(land, deep, o1), Q(len + 0.35f, end - 1f, o0), Q(len + 0.35f, end - 1f, o1), Q(land, yTop, o0), Q(land, yTop, o1), Q(len + 0.35f, end - 0.02f, o0), Q(len + 0.35f, end - 0.02f, o1));
        }

        /// <summary>What makes it pretty: boxes of flowers on the rail, roses and ivy up its faces, a banner.</summary>
        static void Dress(MeshBuilder b, Stretch f, float s0, float s1, float a, float c, int seed)
        {
            const float h = TownWall.Half;
            float L = f.L;
            var (p0, p1) = Planked(f, a, c);
            float on = p1 - p0;
            for (int i = 0; i < Mathf.Max(1, (int)(on / 6f)); i++)
            {
                float s = p0 + on * (i + 0.5f) / Mathf.Max(1, (int)(on / 6f));
                if (on > 3f && H(seed, 60 + i) < 0.8f) BuildingMesher.FlowerBox(b, f.On(s, RailO - 0.2f, 0.62f), -f.U, -f.N, 1.5f, seed + i, InSnow);
            }
            // (the masks keep them off the stairs and short of the towers)
            if (H(seed, 1) < 0.75f) { float s = L * (0.2f + 0.6f * H(seed, 2)); BuildingMesher.Vine(b, x => (f.P(s + x, f.Gr(Mathf.Clamp(s + x, 0f, L), h), h + 0.06f), f.U, f.N), 0f, 0.05f * (H(seed, 3) - 0.5f), N3(4.3f, 2f), seed + 7, (x, y) => s + x > s0 && s + x < s1 && y < 4.6f, 0f, 9f, 0.12f, InSnow); }
            if (H(seed, 5) < 0.75f && on > 5f) { float s = p0 + on * (0.25f + 0.5f * H(seed, 6)); BuildingMesher.Vine(b, x => (f.P(s + x, f.Gr(Mathf.Clamp(s + x, 0f, L), -h), -h - 0.06f), f.U, -f.N), 0f, 0.04f, N3(3.6f, 2f), seed + 17, (x, y) => s + x > p0 + 0.3f && s + x < p1 - 0.3f && y < 4f, 0f, 9f, 0.06f, InSnow); }
            BuildingMesher.UseToon(b);
            if (L > 13f) TownBanner(b, f.On(L * 0.5f, h + 0.2f, -0.45f), f.U, f.N, 0.95f, 2.6f, FlagC[seed % 2]);
        }
    }
}
