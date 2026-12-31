// The round towers of a town's wall, where it bends: one with a guardroom the walk goes through, a timbered top out on brackets over it and a
// tall hat of tiles with a pennant; and a broad one open to the sky, battlements round its outer side and a fire basket in its middle.
// An angle round one is counted from the way the next stretch leaves it, round by the outside (Bend); y 0 is where one walks.
using System;
using System.Collections.Generic;
using System.Linq;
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
        /// <summary>How the wall goes round a tower: the next stretch leaves at 0, the one before comes in at Sweep, the outside lies between.</summary>
        sealed class Bend
        {
            readonly float from, sign;
            public readonly float Sweep;
            public Bend(TownWall line, int post)
            {
                var next = line.Runs[post]; var last = line.Runs[(post + line.Runs.Count - 1) % line.Runs.Count];
                from = Mathf.Atan2(next.U.Z, next.U.X);
                sign = -Mathf.Sin(from) * next.Out.X + Mathf.Cos(from) * next.Out.Z > 0f ? 1f : -1f;
                Sweep = Mathf.PosMod((Mathf.Atan2(-last.U.Z, -last.U.X) - from) * sign, Mathf.Tau);
            }
            /// <summary>A round tower by itself: 0 is +x, a quarter on +z.</summary>
            public Bend() { from = 0f; sign = 1f; Sweep = Mathf.Tau; }
            public Vector3 Dir(float t) => D(from + sign * t);
            /// <summary>Along, the way t grows.</summary>
            public Vector3 Way(float t) { float a = from + sign * t; return V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * sign; }
            /// <summary>A face round it from t0 on, by the metres along it.</summary>
            public Func<float, (Vector3, Vector3, Vector3)> Face(float r, float t0) => s => (Dir(t0 + s / r) * r, Way(t0 + s / r), Dir(t0 + s / r));
            /// <summary>What lies outside the wall and inside it, clear of the stretches by so much.</summary>
            public (float, float)[] Arcs(float off) => new[] { (off, Sweep - off), (Sweep + off, Mathf.Tau - off) };
        }

        /// <summary>Stones side by side round a tower's outside from t0 to t1, each flat.</summary>
        static void RingStone(MeshBuilder b, Bend q, float r, float t0, float t1, Func<Vector3, float> y, float high, float deep, float wide, Func<int, Color> col, float bevel)
        {
            int k = Mathf.Max(1, Mathf.RoundToInt((t1 - t0) * r / wide));
            float dt = (t1 - t0) / k;
            using var _ = b.Of(Finish.Stone);
            for (int i = 0; i < k; i++)
            {
                float t = t0 + dt * (i + 0.5f);
                var d = q.Dir(t);
                Cut(b, d * (r - deep * 0.5f) + Y * y(d * r), q.Way(t), d, 2f * r * Mathf.Tan(dt * 0.5f) - 0.02f, high, deep, col(i), bevel);
            }
        }

        static Vector3[] Circle(Bend q, float r, int n) { var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = q.Dir(Mathf.Tau * (i + 0.5f) / n) * r; return p; }

        /// <summary>A part of a ring as a convex body.</summary>
        static void Sector(Work w, bool soft, Bend q, float t0, float t1, float r0, float r1, float y0, float y1)
        {
            int k = Mathf.Max(1, Mathf.CeilToInt((t1 - t0) / 0.3f));
            for (int i = 0; i < k; i++)
            {
                Vector3 a = q.Dir(Mathf.Lerp(t0, t1, i / (float)k)), c = q.Dir(Mathf.Lerp(t0, t1, (i + 1f) / k));
                w.Upright(soft, y0, y1, a * r0, a * r1, c * r1, c * r0);
            }
        }

        /// <summary>A strip of a round wall, out (n 1) or in (-1).</summary>
        static void Skin(MeshBuilder b, Bend q, float r, float t0, float t1, float y0, float y1, Color c, int side = 1)
        {
            int k = Mathf.Max(1, Mathf.CeilToInt((t1 - t0) / N3(0.22f, 0.45f)));
            for (int i = 0; i < k; i++)
            {
                float ta = Mathf.Lerp(t0, t1, i / (float)k), te = Mathf.Lerp(t0, t1, (i + 1f) / k);
                Vector3 a = q.Dir(ta) * r, e = q.Dir(te) * r;
                b.Fan(c, q.Dir((ta + te) * 0.5f) * side, [a + Y * y0, e + Y * y0, e + Y * y1, a + Y * y1]);
            }
        }

        static void RoundTower(Work w, TownWall line, WallPart part, int stage, Func<Vector3, float> g, int seed)
        {
            var q = new Bend(line, part.Index);
            bool hat = part.Post.Kind == WallPostKind.Hat;
            float r = hat ? TownWall.HatR : TownWall.OpenR, low = 1e9f, up = -1e9f;
            for (int i = 0; i < 12; i++) { float y = g(q.Dir(i * Mathf.Tau / 12f) * (r + 0.3f)); low = Mathf.Min(low, y); up = Mathf.Max(up, y); }
            if (stage == 0)
            {
                foreach (var (t0, t1) in q.Arcs(0.5f))
                {
                    int k = Mathf.Max(1, Mathf.RoundToInt((t1 - t0) / 0.75f));
                    var p = new Vector3[k + 1];
                    for (int i = 0; i <= k; i++) p[i] = q.Dir(Mathf.Lerp(t0, t1, i / (float)k)) * (r + 0.35f);
                    if (t1 - t0 > 0.3f) StakeLine(w.B, g, p);
                }
                return;
            }
            float lo = low - 0.3f;
            int rows = Mathf.CeilToInt(-lo / Course), half = Mathf.Max(3, (int)(rows * 0.55f));
            float top = stage == 1 ? up + 0.7f : stage == 2 ? lo + half * Course : 0.03f;
            if (stage < (hat ? 7 : 5)) TowerScaffold(w, g, q.Arcs(0f), q.Dir, r, hat ? new[] { (4, 1.95f), (5, 4.1f) } : Array.Empty<(int, float)>(), seed);

            using (w.B.Of(Finish.Stone)) w.B.Cylinder(Y * (low - 0.8f), Y * top, r - 0.01f, r - 0.01f, CoreC, N(28, 14), false, true);
            w.Upright(false, low - 1.2f, top + 0.015f, Circle(q, r + 0.08f, 16));
            foreach (var (t0, t1) in q.Arcs(0.36f))
            {
                if (t1 - t0 < 0.1f) continue;
                for (int k = 0; k < 2; k++) RingStone(w.At(1), q, r + 0.36f - 0.17f * k, t0, t1, p => g(p) + 0.08f + 0.47f * k, 0.46f, 0.6f, 0.85f, i => HoneyOf(seed + k, i).Darkened(0.05f).Lerp(BuildingMesher.MossDark, 0.35f * Mathf.Pow(H(seed + 3, i + k), 2f)), 0.07f);
                for (int k = 2; k <= 3 && k <= stage; k++)
                    Stones(w.At(k), q.Face(r, t0), 0f, (t1 - t0) * r, lo, k == 2 ? 0 : half, k == 2 ? half : rows, s => g(q.Dir(t0 + s / r) * (r + 0.1f)) + 0.6f, _ => -0.1f, seed, null, 0.42f, 0.78f);
                if (stage >= 3) RingStone(w.At(3), q, r + 0.2f, t0, t1, _ => -0.04f, 0.2f, 0.4f, 0.75f, i => Vary(CapC, seed, i, 0.06f), 0.045f);
            }
            if (stage < 3) return;
            foreach (float t in q.Sweep > 2.2f ? new[] { 0.3f, 0.7f } : new[] { 0.5f }) Slit(w.At(3), q.Dir(q.Sweep * t) * (r + 0.07f) - Y * 2.1f, q.Way(q.Sweep * t), q.Dir(q.Sweep * t), 1.2f);
            // the floor: flags in rings
            {
                var b = w.At(3);
                using var _ = b.Of(Finish.Stone);
                float R = hat ? 2.18f : 2.7f;
                int rings = N(3, 1);
                for (int i = 0; i < rings; i++)
                {
                    int k = 6 + 6 * i;
                    float r0 = R * i / rings, r1 = R * (i + 1) / rings - 0.02f;
                    for (int j = 0; j < k; j++)
                    {
                        float a = Mathf.Tau * j / k, e = Mathf.Tau * (j + 1) / k, gap = 0.012f / r1;
                        var c = Vary(Mix(FlagStone, StoneC, 0.45f * H(seed + j, i)), seed + i, j, 0.1f);
                        if (i == 0) b.Fan(c, Y, [q.Dir((a + e) * 0.5f) * 0.02f + Y * 0.044f, q.Dir(a + gap) * r1 + Y * 0.044f, q.Dir(e - gap) * r1 + Y * 0.044f]);
                        else b.Fan(c, Y, [q.Dir(a + gap) * r0 + Y * 0.044f, q.Dir(a + gap) * r1 + Y * 0.044f, q.Dir((a + e) * 0.5f) * r1 + Y * 0.044f, q.Dir(e - gap) * r1 + Y * 0.044f, q.Dir(e - gap) * r0 + Y * 0.044f]);
                    }
                }
            }
            if (hat) HatTop(w, q, stage, seed); else OpenTop(w, q, stage, seed);
        }

        // ------------------------------------------------------------------ one with a hat

        const float RoomH = 2.9f, RoomIn = 2.28f, DoorHead = 2.4f;

        static void HatTop(Work w, Bend q, int stage, int seed)
        {
            const float r = TownWall.HatR;
            if (stage < 4) return;
            var b = w.At(4);
            // the guardroom: its walls between the two doors, which stand a little toward the town, as the walk does
            float off = Mathf.Asin(0.38f / r), hd = Mathf.Asin(0.72f / r);
            float d0 = -off, d1 = q.Sweep + off;
            foreach (var (t0, t1) in new[] { (d0 + hd, d1 - hd), (d1 + hd, Mathf.Tau + d0 - hd) })
            {
                Stones(b, q.Face(r, t0), 0f, (t1 - t0) * r, 0f, 0, 5, _ => -3f, _ => 9f, seed + 21, null, 0.42f, 0.78f);
                using (b.Of(Finish.Stone)) Skin(b, q, r - 0.01f, t0, t1, 0f, DoorHead, CoreC);
                Skin(b, q, RoomIn, t0, t1, 0f, DoorHead, PlasterC, -1);
                using (b.Of(Finish.Wood)) Skin(b, q, RoomIn - 0.025f, t0 + 0.09f, t1 - 0.09f, 0.02f, 0.26f, Timb, -1);
                Sector(w, false, q, t0, t1, RoomIn, r + 0.06f, -0.1f, RoomH);
            }
            Stones(b, q.Face(r, 0f), 0f, Mathf.Tau * r, 0f, 5, 6, _ => -3f, _ => 9f, seed + 21, null, 0.42f, 0.78f);
            using (b.Of(Finish.Stone)) Skin(b, q, r - 0.01f, 0f, Mathf.Tau, DoorHead, RoomH, CoreC);
            Skin(b, q, RoomIn, 0f, Mathf.Tau, DoorHead, RoomH, PlasterC, -1);
            foreach (float t in new[] { d0, d1 })
            {
                Doorway(b, q.Dir(t) * ((RoomIn + r) * 0.5f), q.Way(t), q.Dir(t), r - RoomIn, seed + (int)(t * 5f));
                Sector(w, false, q, t - hd, t + hd, RoomIn, r + 0.06f, DoorHead - 0.12f, RoomH);
            }
            using (b.Of(Finish.Wood))
            {
                var c = new Vector3[N(20, 10)];
                for (int i = 0; i < c.Length; i++) c[i] = q.Dir(Mathf.Tau * i / c.Length) * (RoomIn + 0.02f) + Y * (RoomH - 0.02f);
                b.Fan(Plank.Darkened(0.15f), -Y, c);
                for (int i = -2; i <= 2; i++) { float x = i * 0.8f, z = Mathf.Sqrt(RoomIn * RoomIn - x * x) - 0.02f; b.Beam(V(x, RoomH - 0.1f, -z), V(x, RoomH - 0.1f, z), 0.13f, 0.16f, Timb); }
            }
            b.HangingLantern(Y * (RoomH - 0.18f), 0.12f);
            BuildingMesher.UseToon(b);
            w.Lamps.Add(Y * 2.1f);
            w.Upright(false, RoomH - 0.1f, RoomH + 0.05f, Circle(q, r, 12));

            const float R = r + 0.42f, y0 = RoomH, y1 = RoomH + 2.15f;
            const int K = 14;
            if (stage >= 5)
            {
                b = w.At(5);
                w.Upright(false, y0, y1, Circle(q, R + 0.05f, 14));
                Skin(b, q, R - 0.04f, 0f, Mathf.Tau, y0 + 0.1f, y1, Palette.Plaster);
                using (b.Of(Finish.Wood))
                {
                    int m = N(28, 14);
                    for (int i = 0; i < m; i++) { Vector3 a = q.Dir(Mathf.Tau * i / m), e = q.Dir(Mathf.Tau * (i + 1) / m); b.Fan(Timb.Darkened(0.15f), -Y, [a * (r - 0.1f) + Y * (y0 - 0.02f), a * R + Y * (y0 - 0.02f), e * R + Y * (y0 - 0.02f), e * (r - 0.1f) + Y * (y0 - 0.02f)]); }
                    foreach (var (y, high, thick) in new[] { (y0 + 0.1f, 0.24f, 0.1f), (y1 - 0.08f, 0.16f, 0.06f) }) Hoop(b, q, R, y, high, thick, Timb, m);
                }
                for (int k = 0; k < K; k++)
                {
                    float t = Mathf.Tau * k / K, t1 = Mathf.Tau * (k + 1) / K;
                    Vector3 n = q.Dir(t), e = q.Dir(t1);
                    Cut(b, n * (R + 0.005f) + Y * ((y0 + y1) * 0.5f), q.Way(t), n, 0.17f, y1 - y0, 0.13f, Timb, 0.02f);
                    b.Sweep(new[] { n * (r + 0.04f) + Y * (y0 - 0.75f), n * (r + 0.2f) + Y * (y0 - 0.4f), n * (R - 0.02f) + Y * (y0 - 0.06f) }, new[] { 0.08f, 0.1f, 0.08f }, new[] { 0.08f, 0.1f, 0.08f }, Timb, N(6, 4));
                    if (k % 2 != 0) { var (p, c) = k % 4 == 1 ? (n, e) : (e, n); b.Beam(p * (R - 0.03f) + Y * (y0 + 0.24f), c * (R - 0.03f) + Y * (y1 - 0.17f), 0.12f, 0.09f, Timb); }
                    // (the holes for the windows, till those come)
                    else if (stage < 8) { float a = (t + t1) * 0.5f; var d = q.Dir(a); b.Slab(d * (R * Mathf.Cos(Mathf.Pi / K) - 0.02f) + Y * (y0 + 1.05f), q.Way(a), d, V(0.56f, 0.86f, 0.03f), SlitC, true); }
                }
            }
            if (stage == 6) HatPoles(w.At(6), q, R + 0.5f, y1 - 0.02f, y1 + 5.1f);
            if (stage >= 7) { Hat(w.At(7), q, R + 0.55f, y1 - 0.05f, y1 + 5.2f, seed); HatBody(w, q, R + 0.5f, y1 - 0.05f, y1 + 5.2f, Vector3.Zero); }
            if (stage < 8) return;
            b = w.At(8);
            for (int k = 0; k < K; k += 2) { float t = Mathf.Tau * (k + 0.5f) / K; WallWindow(b, q.Dir(t) * (R * Mathf.Cos(Mathf.Pi / K) + 0.01f) + Y * (y0 + 0.62f), q.Dir(t), 0.56f, 0.85f, 0.34f, 0.02f, seed + k); }
            Pennon(b, Y * (y1 + 5.2f), seed);
        }

        /// <summary>A band of wood round a tower.</summary>
        static void Hoop(MeshBuilder b, Bend q, float r, float y, float high, float thick, Color c, int m)
        {
            for (int i = 0; i < m; i++)
            {
                Vector3 a = q.Dir(Mathf.Tau * i / m), e = q.Dir(Mathf.Tau * (i + 1) / m), mid = a + e;
                float R = r + thick;
                b.Fan(c, mid, [a * R + Y * (y - high * 0.5f), e * R + Y * (y - high * 0.5f), e * R + Y * (y + high * 0.5f), a * R + Y * (y + high * 0.5f)]);
                b.Fan(c.Lightened(0.08f), Y, [a * (r - 0.1f) + Y * (y + high * 0.5f), e * (r - 0.1f) + Y * (y + high * 0.5f), e * R + Y * (y + high * 0.5f), a * R + Y * (y + high * 0.5f)]);
                b.Fan(c.Darkened(0.2f), -Y, [a * (r - 0.1f) + Y * (y - high * 0.5f), e * (r - 0.1f) + Y * (y - high * 0.5f), e * R + Y * (y - high * 0.5f), a * R + Y * (y - high * 0.5f)]);
            }
        }

        /// <summary>A way through a wall as thick as deep, its middle at c on the floor: long and short stones, an arch.</summary>
        static void Doorway(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float deep, int seed)
        {
            const float hw = 0.7f, spring = 1.6f;
            using var _ = b.Of(Finish.Stone);
            float d = deep + 0.2f;
            foreach (int s in Sides) for (int k = 0; k < 4; k++) Cut(b, c + u * (s * (hw + 0.13f)) + Y * (0.2f + 0.4f * k), u, n, k % 2 == 0 ? 0.27f : 0.33f, 0.385f, d, Vary(CapC, seed + s, k, 0.08f), 0.035f);
            for (int k = 0; k < 7; k++)
            {
                float t = Mathf.Pi * (k + 0.5f) / 7f;
                Vector3 e = u * Mathf.Cos(t) + Y * Mathf.Sin(t), v = Y * Mathf.Cos(t) - u * Mathf.Sin(t);
                Cut(b, c + Y * spring + e * (hw + 0.15f), v, n, 0.375f, 0.31f, d, Vary(CapC, seed, k, 0.08f), 0.035f);
            }
            // (over the arch, up to where the wall runs through again)
            for (int k = 0; k < 6; k++)
            {
                float x0 = -0.8f + 1.6f * k / 6f, x1 = x0 + 1.6f / 6f;
                float A(float x) => spring + Mathf.Sqrt(Mathf.Max(0f, 0.6f - x * x));
                foreach (int s in Sides) b.Fan(s > 0 ? CoreC : PlasterC, n * s, [c + u * x0 + Y * A(x0) + n * (s * deep * 0.5f), c + u * x1 + Y * A(x1) + n * (s * deep * 0.5f), c + u * x1 + Y * (DoorHead + 0.01f) + n * (s * deep * 0.5f), c + u * x0 + Y * (DoorHead + 0.01f) + n * (s * deep * 0.5f)]);
            }
        }

        /// <summary>A window on a wall, the middle of its sill at p, lit at night, with its frame, shutters and flowers.</summary>
        static void WallWindow(MeshBuilder b, Vector3 p, Vector3 n, float wide, float high, float shut, float o, int seed)
        {
            var v = Y.Cross(n);
            b.Use(Mat.NightGlow);
            using (b.Of(Finish.Glass)) b.Fan(BuildingMesher.WindowLight(seed), n, [p - v * (wide * 0.5f) + n * 0.012f, p + v * (wide * 0.5f) + n * 0.012f, p + v * (wide * 0.5f) + n * 0.012f + Y * high, p - v * (wide * 0.5f) + n * 0.012f + Y * high]);
            BuildingMesher.UseToon(b);
            if (Rich) BuildingMesher.Panes(b, p, v, n, wide, high, 0.02f, seed, true);
            b.Border(p + Y * (high * 0.5f), v, n, wide + 0.17f, high + 0.17f, 0.085f, 0.09f, White);
            BuildingMesher.WindowDress(b, p, v, n, wide, high, o, seed, seed % 2 != 0 ? Palette.Hex("#3f7f86") : Palette.Hex("#b8483c"), shut, shut, true, InSnow);
            BuildingMesher.UseToon(b);
        }

        // ------------------------------------------------------------------ hats

        static (float R, float Y) HatLine(float r, float y0, float y1, float t) => (r * (1f - t) * 0.82f + r * 0.18f * Mathf.Pow(1f - t, 5f) + 0.08f * t, y0 + (y1 - y0) * t);

        /// <summary>The rafters of a hat, before its tiles.</summary>
        static void HatPoles(MeshBuilder b, Bend q, float r, float y0, float y1)
        {
            for (int i = 0; i < 12; i++)
            {
                var d = q.Dir(Mathf.Tau * i / 12f);
                var p = new Vector3[5];
                for (int k = 0; k < 5; k++) { var (R, y) = HatLine(r, y0, y1, k * 0.245f); p[k] = d * R + Y * y; }
                b.Sweep(p, Same(0.06f, 5), Same(0.06f, 5), Light, N(5, 4));
            }
            foreach (float t in new[] { 0.02f, 0.24f, 0.46f, 0.68f }) { var (R, y) = HatLine(r, y0, y1, t); Hoop(b, q, R - 0.03f, y, 0.09f, 0.05f, Palette.Wood, 14); }
        }

        /// <summary>A round tower's hat of tiles, flaring at the eave, a gilt ball on its tip.</summary>
        static void Hat(MeshBuilder b, Bend q, float r, float y0, float y1, int seed)
        {
            var col = InSnow ? BuildingMesher.RoofSnow : RoofC;
            const int parts = 6;
            for (int i = 0; i < parts; i++)
            {
                float a = Mathf.Tau * i / parts, e = Mathf.Tau * (i + 1) / parts;
                Vector3 F(float u, float t) { var (R, y) = HatLine(r, y0, y1, t * 0.97f); return q.Dir(Mathf.Lerp(a, e, u)) * R + Y * y; }
                Vector3 Nn(float u) { var d = q.Dir(Mathf.Lerp(a, e, u)); return (d * (y1 - y0) + Y * r * 0.85f).Normalized(); }
                int rows = N(5, 4), cols = N(4, 2);
                for (int k = 0; k < rows; k++) for (int j = 0; j < cols; j++)
                {
                    float t0 = k / (float)rows, t1 = (k + 1f) / rows, u0 = j / (float)cols, u1 = (j + 1f) / cols;
                    var n = Nn((u0 + u1) * 0.5f);
                    b.Fan(Rich ? col.Darkened(0.35f) : col, n, [F(u0, t0), F(u1, t0), F(u1, t1), F(u0, t1)]);
                    if (k == 0) using (b.Of(Finish.Wood)) b.Fan(Timb.Darkened(0.1f), -Y, [F(u0, 0f) - Y * 0.02f, F(u1, 0f) - Y * 0.02f, q.Dir(Mathf.Lerp(a, e, u1)) * (r - 0.75f) + Y * (y0 + 0.1f), q.Dir(Mathf.Lerp(a, e, u0)) * (r - 0.75f) + Y * (y0 + 0.1f)]);
                }
                if (Rich) BuildingMesher.Tiles(b, F, Nn, _ => 0.02f, "rooftiles", col, seed + i, !InSnow, size: 1.15f);
                BuildingMesher.UseToon(b);
            }
            using (b.Of(Finish.Metal)) Turn(b, Y * (y1 - 0.42f), Gold, 10, 0.17f, 0f, 0.21f, 0.1f, 0.08f, 0.25f, 0.17f, 0.42f, 0.17f, 0.52f, 0.05f, 0.66f, 0f, 0.7f);
        }

        static void HatBody(Work w, Bend q, float r, float y0, float y1, Vector3 at)
        {
            var c = Circle(q, r, 12);
            var p = new Vector3[25];
            for (int i = 0; i < 12; i++) { p[i] = at + c[i] + Y * y0; p[12 + i] = at + c[i] * 0.42f + Y * Mathf.Lerp(y0, y1, 0.5f); }
            p[24] = at + Y * y1;
            w.Hull(true, p);
        }

        /// <summary>A pennant on the tip of a hat.</summary>
        static void Pennon(MeshBuilder b, Vector3 tip, int seed)
        {
            using (b.Of(Finish.Metal)) b.Cylinder(tip + Y * 0.1f, tip + Y * 1.55f, 0.035f, 0.03f, Gold, N(7, 5));
            const int m = 7;
            Vector3 d = D(0.7f), e = D(0.7f + Mathf.Pi * 0.5f);
            var g = new Vector3[m + 1, 2];
            for (int i = 0; i <= m; i++) for (int k = 0; k < 2; k++) g[i, k] = tip + d * (0.04f + 1.5f * i / m) + e * (0.1f * Mathf.Sin(i * 1.1f) * i / m) + Y * (1.5f - k * 0.56f * (1f - i / (float)m) - 0.1f * i / m);
            using (b.Of(Finish.Cloth)) b.Grid(g, FlagC[seed % 2 == 0 ? 0 : 1], inside: (i, k) => g[i, k] - e, doubleSided: true);
        }

        // ------------------------------------------------------------------ one open to the sky

        static void OpenTop(Work w, Bend q, int stage, int seed)
        {
            const float r = 2.85f;
            float off = Mathf.Asin(ParO / r), rail = Mathf.Asin(-RailO / 2.88f);
            float a = off, e = q.Sweep - off;
            if (stage >= 4)
            {
                var b = w.At(4);
                int k = Mathf.Max(1, Mathf.RoundToInt((e - a) * r / 1.2f));
                for (int i = 0; i < k; i++)
                {
                    float t0 = Mathf.Lerp(a, e, i / (float)k), t1 = Mathf.Lerp(a, e, (i + 1f) / k), m = (t0 + t1) * 0.5f;
                    // (a hair lower every other one: they run into each other at the inside of the bend)
                    var lift = Y * (0.004f * (i % 2));
                    Battlement(b, q.Dir(t0) * r + lift, q.Dir(t1) * r + lift, q.Dir(m), 0.72f, seed + i, false);
                    if (stage >= 5) Battlement(w.At(5), q.Dir(t0) * r, q.Dir(t1) * r, q.Dir(m), 0.72f, seed + i, true);
                }
                Sector(w, true, q, a, e, r - 0.24f, r + 0.24f, -0.1f, stage >= 5 ? 1.35f : 0.95f);
                float t2 = q.Sweep + rail, t3 = Mathf.Tau - rail;
                if (t3 - t2 > 0.15f)
                {
                    k = Mathf.Max(1, Mathf.RoundToInt((t3 - t2) / 0.5f));
                    var p = new Vector3[k + 1];
                    for (int i = 0; i <= k; i++) p[i] = q.Dir(Mathf.Lerp(t2, t3, i / (float)k)) * 2.88f + Y * 0.04f;
                    Rail(w, b, 1.12f, p);
                }
            }
            if (stage < 6) return;
            var c = w.At(6);
            // (to the outer side, so that who strolls straight on has the middle to themselves)
            var o = q.Dir(q.Sweep * 0.5f) * 1.15f;
            using (c.Of(Finish.Metal)) Turn(c, o + Y * 0.04f, Iron, 12, 0.32f, 0f, 0.35f, 0.1f, 0.12f, 0.2f, 0.09f, 0.8f, 0.2f, 0.92f, 0.42f, 1.1f, 0.47f, 1.3f, 0.41f, 1.3f, 0.3f, 1.12f, 0f, 1.08f);
            using (c.Of(Finish.Wood)) for (int i = 0; i < 5; i++) { var d = D(i * 1.26f); c.Cylinder(o + d * 0.3f + Y * 1.2f, o - d * 0.12f + Y * (1.42f + 0.03f * i), 0.05f, 0.045f, Palette.WoodDark, N(6, 4)); }
            EmberBed(c, o + Y * 1.17f, 0.05f, 0.33f, 0.36f);
            Flame(c, o + Y * 1.24f, 1.9f);
            BuildingMesher.UseToon(c);
            w.Fires.Add(o + Y * 1.4f);
            w.Lamps.Add(o + Y * 1.9f);
            w.Upright(true, 0f, 1.3f, Circle(q, 0.44f, 8).Select(x => x + o).ToArray());
            // benches to sit by it, their backs to the battlements
            foreach (float at in new[] { off + 0.32f, q.Sweep - off - 0.32f })
            {
                Vector3 d = q.Dir(at), u = q.Way(at), p = d * 2.2f + Y * 0.04f;
                using (c.Of(Finish.Wood)) { Cut(c, p + Y * 0.42f, u, d, 1.15f, 0.08f, 0.36f, Light, 0.02f); foreach (int s in Sides) Cut(c, p + u * (s * 0.42f) + Y * 0.19f, u, d, 0.1f, 0.38f, 0.3f, Timb, 0.015f); }
                w.Hull(true, Corners(p, u, d, 0.57f, 0.17f, 0.45f));
                foreach (int s in Sides) w.Seats.Add((p + u * (s * 0.3f) + Y * 0.46f, p + u * (s * 0.3f) - d * 0.62f, Mathf.Atan2(d.X, d.Z), false));
            }
        }
    }
}
