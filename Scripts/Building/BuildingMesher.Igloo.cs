// Igloos (LotModel.IsIgloo: a lone round room of snow blocks): the round wall and the cone give way to a dome of snow
// blocks from the ground up (its shape is Model/LotModel.Igloo.cs's Dome), laid in courses, each block a puffy facet with
// the mortar showing between; an entrance tunnel at each door slot, cut through the shell; ice panes at the window
// slots; a vent at the top and drifts round its foot. The courses up to about head height are the walls (and cut down
// in build mode), the rest is the roof, which hides like a roof does when the player is inside. No door leaves.
// Sketched in Blender first: tools/blender_sketch/igloo.py mirrors this file. What it looks like where Rich is
// BuildingMesher.IglooLook.cs.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        const float Block = 0.7f, Course = 0.42f;
        static readonly Color IglooIce = Palette.Hex("#bfe3f0"), IglooVent = Palette.Hex("#4a5560");

        /// <summary>The superellipse's (cos, sin) at a profile angle t in [0, pi/2].</summary>
        static (float C, float S) Se(float t)
        {
            float c = Mathf.Cos(t), s = Mathf.Sin(t);
            return (Mathf.Pow(Mathf.Max(0f, c), 2f / Dome.Exp), Mathf.Pow(Mathf.Max(0f, s), 2f / Dome.Exp));
        }

        /// <summary>A point of the shell (centre c): profile angle t (0 the foot, pi/2 the top), angle a round, off out
        /// from the middle of the shell.</summary>
        static Vector3 DomeAt(Vector3 c, float rm, float t, float a, float off = 0f)
        {
            var (co, si) = Se(t);
            return c + ADir(a) * ((Dome.Radius(rm) + off) * co) + Vector3.Up * ((Dome.Height(rm) + off) * si);
        }

        static Vector3 DomeNormal(Vector3 c, float rm, float t, float a)
        {
            var n = (DomeAt(c, rm, Mathf.Min(t + 1e-3f, Mathf.Pi * 0.5f), a) - DomeAt(c, rm, Mathf.Max(t - 1e-3f, 0f), a)).Cross(ATan(a)).Normalized();
            var o = DomeAt(c, rm, t, a) - c;
            return n.Dot(o) < 0 ? -n : n;
        }

        /// <summary>The courses: profile angles of their edges, equal lengths of the profile (the last one is the cap).</summary>
        static float[] Courses(float rm)
        {
            const int N = 200;
            var len = new float[N + 1];
            var prev = DomeAt(Vector3.Zero, rm, 0, 0, Dome.Shell * 0.5f);
            for (int i = 1; i <= N; i++)
            {
                var p = DomeAt(Vector3.Zero, rm, Mathf.Pi * 0.5f * i / N, 0, Dome.Shell * 0.5f);
                len[i] = len[i - 1] + (p - prev).Length(); prev = p;
            }
            int rows = Math.Max(3, Mathf.RoundToInt(len[N] / Course));
            var t = new float[rows + 1];
            for (int k = 0; k <= rows; k++)
            {
                float L = len[N] * k / rows;
                int i = 1;
                while (i < N && len[i] < L) i++;
                float f = (L - len[i - 1]) / Mathf.Max(1e-6f, len[i] - len[i - 1]);
                t[k] = Mathf.Pi * 0.5f * Mathf.Clamp((i - 1 + f) / N, 0f, 1f);
            }
            return t;
        }

        /// <summary>The course edge nearest a height: the courses below it are the walls, the ones above the roof.</summary>
        static int CourseSplit(float rm, float[] t, float y)
        {
            int best = 1;
            for (int k = 1; k < t.Length - 1; k++)
                if (Mathf.Abs(Dome.Height(rm) * Se(t[k]).S - y) < Mathf.Abs(Dome.Height(rm) * Se(t[best]).S - y)) best = k;
            return best;
        }

        /// <summary>Where the igloo's walls stop and its roof begins (uncut: above the doors and the windows).</summary>
        static float IglooSplit(float y0) => y0 + DoorH + 0.15f;

        static List<float> DoorAngles(LotModel m, Round rd)
        {
            var list = new List<float>();
            for (int k = 0; k < rd.Slots; k++)
                if (m.ArcOpenings.TryGetValue(LotModel.SlotOf(rd, k), out var op) && op.Kind == "door") list.Add(rd.Angle(k));
            return list;
        }

        /// <summary>The superellipse arch of a tunnel at t in [0, pi]: (across, up).</summary>
        static (float X, float Y) Arch(float t, float w, float h)
        {
            var (co, si) = Se(t <= Mathf.Pi * 0.5f ? t : Mathf.Pi - t);
            return (t <= Mathf.Pi * 0.5f ? w * co : -w * co, h * si);
        }

        /// <summary>Is a point (lot-local) inside one of the tunnels' passages, grown a little so the cut's ragged edge
        /// hides in the tunnel's shell?</summary>
        static bool InPassage(Vector3 c, float rm, Vector3 p, List<float> doors, float grow)
        {
            var q = p - c;
            foreach (float a in doors)
            {
                float x = q.Dot(ATan(a)), s = q.Dot(ADir(a));
                if (s < rm * 0.5f || Mathf.Abs(x) > Dome.TunW + grow) continue;
                float top = Dome.TunH * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(x) / (Dome.TunW + grow), Dome.Exp)), 1f / Dome.Exp) + grow;
                if (q.Y < top) return true;
            }
            return false;
        }

        static float Hash01(int a, int b, int c = 0)
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
        }

        /// <summary>A snow block on a surface P(u, v) -> (point, outward normal): its face puffed out in the middle, a
        /// little in from its edges so the mortar shows between blocks. keep: leaves out the pieces where it says no.</summary>
        static void Pillow(MeshBuilder b, Func<float, float, (Vector3 P, Vector3 N)> P, float u0, float u1, float v0, float v1, Color col, int nu, int nv,
            Func<Vector3, bool> keep = null, float puff = 0.035f)
        {
            float gu = (u1 - u0) * 0.04f, gv = (v1 - v0) * 0.06f;
            var g = new Vector3[nu + 1, nv + 1];
            var nn = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float fu = (float)i / nu, fv = (float)j / nv;
                    var (p, n) = P(u0 + gu + (u1 - u0 - 2 * gu) * fu, v0 + gv + (v1 - v0 - 2 * gv) * fv);
                    g[i, j] = p + n * (puff * Mathf.Sin(Mathf.Pi * fu) * Mathf.Sin(Mathf.Pi * fv));
                    nn[i, j] = n;
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    if (keep != null && !keep((g[i, j] + g[i + 1, j + 1]) * 0.5f)) continue;
                    var face = (g[i + 1, j] - g[i, j]).Cross(g[i, j + 1] - g[i, j]).Normalized();
                    if (face.Dot(nn[i, j] + nn[i + 1, j + 1]) < 0) face = -face;
                    b.Quad(g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1], col, face);
                }
        }

        static Color BlockColor(Color core, float f) => core.Lerp(new Color(core.R * 0.86f, core.G * 0.92f, core.B * 0.97f), 0.15f + 0.6f * f * f);
        static Color MortarColor(Color core) => new(core.R * 0.72f, core.G * 0.79f, core.B * 0.86f);

        /// <summary>Courses [k0, k1) of the dome: the blocks, the mortar behind them and the inside face.</summary>
        static void DomeCourses(MeshBuilder b, LotModel m, Round rd, Room room, float[] t, int k0, int k1, List<float> doors)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = Dome.Shell * 0.5f;
            var core = SnowOf(WallPaint(room.WallColor));
            var inner = WallPaint(room.InteriorColor);
            var mortar = Rich ? ColdOf(core) : IcyOf(core);
            int seed = rd.Cx * 31 + rd.Cz * 17;
            float yFloor = FloorY(rd.Level);
            var windows = Rich ? WindowAngles(m, rd) : null;
            bool Keep(Vector3 p) => !InPassage(c, rm, p, doors, 0.06f);
            (Vector3, Vector3) Outer(float a, float tt) => (DomeAt(c, rm, tt, a, h), DomeNormal(c, rm, tt, a));
            UseToon(b);
            for (int k = k0; k < k1 && k < t.Length - 2; k++)
            {
                float t0 = t[k], t1 = t[k + 1];
                float rMid = (Dome.Radius(rm) + h) * Se((t0 + t1) * 0.5f).C;
                int n = Math.Max(5, Mathf.RoundToInt(Mathf.Tau * rMid / Block));
                float da = Mathf.Tau / n, sh = (k % 2 == 1 ? da * 0.5f : 0f) + (seed % 7) * 0.13f;
                int nu = Math.Max(2, Mathf.RoundToInt(da * rMid / 0.22f));
                for (int i = 0; i < n; i++)
                {
                    float a0 = sh + i * da;
                    if (Rich) { IceBlock(b, Outer, a0, a0 + da, t0, t1, core, seed * 700 + k * 61 + i, Math.Max(2, Mathf.RoundToInt(da * rMid / 0.28f)), p => Keep(p) && !InPane(c, p, windows, yFloor)); continue; }
                    Pillow(b, (u, v) => Outer(u, v), a0, a0 + da, t0, t1, BlockColor(core, Hash01(seed * 7 + k, i)), nu, 2, Keep);
                }
            }
            // the mortar, and the inside: smooth, two rows a course
            int seg = Math.Max(32, Mathf.CeilToInt(Mathf.Tau * Dome.Radius(rm) / 0.25f));
            int top = Math.Min(k1, t.Length - 1);
            for (int k = k0; k < top; k++)
                for (int j = 0; j < 2; j++)
                {
                    float ta = Mathf.Lerp(t[k], t[k + 1], j * 0.5f), tb = Mathf.Lerp(t[k], t[k + 1], (j + 1) * 0.5f);
                    bool capRow = k == t.Length - 2;
                    for (int i = 0; i < seg; i++)
                    {
                        float a0 = Mathf.Tau * i / seg, a1 = Mathf.Tau * (i + 1) / seg;
                        if (!capRow)
                        {
                            var q0 = DomeAt(c, rm, ta, a0, h - 0.015f); var q1 = DomeAt(c, rm, ta, a1, h - 0.015f);
                            var q2 = DomeAt(c, rm, tb, a1, h - 0.015f); var q3 = DomeAt(c, rm, tb, a0, h - 0.015f);
                            if (Keep((q0 + q2) * 0.5f)) b.Quad(q0, q1, q2, q3, mortar, DomeNormal(c, rm, (ta + tb) * 0.5f, (a0 + a1) * 0.5f));
                        }
                        var p0 = DomeAt(c, rm, ta, a0, -h); var p1 = DomeAt(c, rm, ta, a1, -h);
                        var p2 = DomeAt(c, rm, tb, a1, -h); var p3 = DomeAt(c, rm, tb, a0, -h);
                        if (!Keep((p0 + p2) * 0.5f)) continue;
                        int v0 = b.Vert(p0, -DomeNormal(c, rm, ta, a0), inner, Vector2.Zero), v1 = b.Vert(p1, -DomeNormal(c, rm, ta, a1), inner, Vector2.Zero);
                        int v2 = b.Vert(p2, -DomeNormal(c, rm, tb, a1), inner, Vector2.Zero), v3 = b.Vert(p3, -DomeNormal(c, rm, tb, a0), inner, Vector2.Zero);
                        b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
                    }
                }
            if (k1 < t.Length - 1) return;
            if (Rich) { IglooCrown(b, rd, t, core, Dome.Height(rm) * Se(t[k0]).S, seed); return; }
            // the cap (a fan of snow over the last course) and the vent at the top: a ring of snow round a dark hole
            float tc = t[t.Length - 2];
            var apex = DomeAt(c, rm, Mathf.Pi * 0.5f, 0, h);
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.Tau * i / seg, a1 = Mathf.Tau * (i + 1) / seg;
                b.Triangle(DomeAt(c, rm, tc, a0, h + 0.01f), DomeAt(c, rm, tc, a1, h + 0.01f), apex + Vector3.Up * 0.04f, core, Vector3.Up);
            }
            var ring = new Vector3[17];
            for (int i = 0; i <= 16; i++) ring[i] = apex + Vector3.Up * 0.03f + ADir(Mathf.Tau * i / 16) * 0.22f;
            b.Tube(ring, 0.07f, core, 6, false);
            b.Ellipsoid(apex + Vector3.Up * 0.02f, new Vector3(0.17f, 0.02f, 0.17f), IglooVent, 4, 12);
        }

        /// <summary>The ice panes at the window slots: slabs bulging out of the shell and into the room.</summary>
        static void IglooWindows(MeshBuilder b, LotModel m, Round rd, float y0)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = Dome.Shell * 0.5f;
            b.Use(Mat.NightGlow);
            for (int k = 0; k < rd.Slots; k++)
            {
                if (!m.ArcOpenings.TryGetValue(LotModel.SlotOf(rd, k), out var op) || op.Kind != "window") continue;
                float a = rd.Angle(k), ya = y0 + WindowSill, yb = y0 + WindowTop;
                foreach (var (off, sgn) in new[] { (h, 1f), (-h, -1f) })
                {
                    const int nu = 6, nv = 5;
                    var g = new Vector3[nu + 1, nv + 1];
                    for (int j = 0; j <= nv; j++)
                    {
                        float y = ya + (yb - ya) * j / nv, r = Dome.RadiusAt(rm, y, off);
                        for (int i = 0; i <= nu; i++)
                        {
                            float fu = (float)i / nu, fv = (float)j / nv;
                            float fa = (fu - 0.5f) * WindowW / Mathf.Max(0.5f, r);
                            float bul = 0.03f + 0.05f * Mathf.Sin(Mathf.Pi * fu) * Mathf.Sin(Mathf.Pi * fv);
                            g[i, j] = c + ADir(a + fa) * (r + sgn * bul) + Vector3.Up * y;
                        }
                    }
                    for (int i = 0; i < nu; i++)
                        for (int j = 0; j < nv; j++)
                        {
                            var face = (g[i + 1, j] - g[i, j]).Cross(g[i, j + 1] - g[i, j]).Normalized();
                            var outward = ADir(a) * sgn;
                            if (face.Dot(outward) < 0) face = -face;
                            b.Quad(g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1], IglooIce, face);
                        }
                }
            }
            UseToon(b);
            if (!Rich) return;
            foreach (float a in WindowAngles(m, rd)) IceWindow(b, rd, a, y0, rd.Cx * 31 + rd.Cz * 17 + Mathf.RoundToInt(a * 50));
        }

        /// <summary>An entrance tunnel at a door slot: an arch of blocks from the dome out to its mouth, its rolled lip,
        /// its floor (a step down from the room's floor and a ramp to the ground), and what one bumps into.</summary>
        static void IglooTunnel(MeshBuilder b, Round rd, Room room, float a, BuildingMeshes r, float y0)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = Dome.Shell * 0.5f;
            var d = ADir(a); var xa = ATan(a);
            float s1 = Dome.Mouth(rm);
            var core = SnowOf(WallPaint(room.WallColor));
            var inner = WallPaint(room.InteriorColor);
            var mortar = Rich ? ColdOf(core) : IcyOf(core);
            const int nt = 14;
            Vector3 At(float x, float y, float s) => c + xa * x + d * s + Vector3.Up * y;
            UseToon(b);
            // the passage's inside: from the dome's inner face to the mouth
            for (int j = 0; j < nt; j++)
            {
                float ta = Mathf.Pi * j / nt, tb = Mathf.Pi * (j + 1) / nt;
                var (x0, y0a) = Arch(ta, Dome.TunW, Dome.TunH); var (x1, y1a) = Arch(tb, Dome.TunW, Dome.TunH);
                float sa = Mathf.Sqrt(Mathf.Max(0f, Sq(Dome.RadiusAt(rm, y0a, -h)) - x0 * x0)) - 0.02f;
                float sb = Mathf.Sqrt(Mathf.Max(0f, Sq(Dome.RadiusAt(rm, y1a, -h)) - x1 * x1)) - 0.02f;
                Vector3 N(float x, float y) => -(xa * x + Vector3.Up * y).Normalized();
                int v0 = b.Vert(At(x0, y0a, sa), N(x0, y0a), inner, Vector2.Zero), v1 = b.Vert(At(x1, y1a, sb), N(x1, y1a), inner, Vector2.Zero);
                int v2 = b.Vert(At(x1, y1a, s1), N(x1, y1a), inner, Vector2.Zero), v3 = b.Vert(At(x0, y0a, s1), N(x0, y0a), inner, Vector2.Zero);
                b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
            }
            // the outside: rings of blocks along it, staggered, from the middle of the dome's shell (where it is buried)
            float wo = Dome.TunW + Dome.TunT, ho = Dome.TunH + Dome.TunT;
            int seed = rd.Cx * 31 + rd.Cz * 17 + Mathf.RoundToInt(a * 100);
            for (int j = 0; j < nt; j++)
            {
                float ta = Mathf.Pi * j / nt, tb = Mathf.Pi * (j + 1) / nt;
                var (xA, yA) = Arch(ta, wo, ho); var (xB, yB) = Arch(tb, wo, ho);
                float sA = Mathf.Sqrt(Mathf.Max(0f, Sq(Dome.RadiusAt(rm, yA)) - xA * xA)), sB = Mathf.Sqrt(Mathf.Max(0f, Sq(Dome.RadiusAt(rm, yB)) - xB * xB));
                (Vector3, Vector3) P(float u, float v)
                {
                    float x = Mathf.Lerp(xA, xB, u), y = Mathf.Lerp(yA, yB, u), s0 = Mathf.Lerp(sA, sB, u);
                    var n = y > 0.05f ? (xa * x + Vector3.Up * y).Normalized() : xa * Mathf.Sign(x);
                    return (At(x, y, Mathf.Lerp(s0, s1, v)), n);
                }
                int rings = Math.Max(2, Mathf.RoundToInt((s1 - Mathf.Min(sA, sB)) / 0.55f));
                for (int k = 0; k < rings; k++)
                {
                    float v0 = (float)k / rings, v1 = (float)(k + 1) / rings;
                    if (Rich)
                    {
                        // (its last ring goes under the arch of ice)
                        float past = (j & 1) == 0 ? 0f : 0.5f / rings;
                        IceBlock(b, P, 0f, 1f, Mathf.Max(0f, v0 - past), k == rings - 1 ? 1f : v1 - past, core, seed + j * 17 + k * 5, 1);
                        continue;
                    }
                    var col = BlockColor(core, Hash01(seed, j, k));
                    if ((j + k) % 2 == 1) Pillow(b, P, 0f, 1f, v0, v1, col, 1, 2);
                    else { Pillow(b, P, 0f, 0.5f, v0, v1, col, 1, 2); Pillow(b, P, 0.5f, 1f, v0, v1, col.Lerp(BlockColor(core, 1f), 0.2f), 1, 2); }
                }
                const float mm = 0.015f;
                var m0 = At(xA * (1 - mm), yA * (1 - mm), sA); var m1 = At(xB * (1 - mm), yB * (1 - mm), sB);
                var m2 = At(xB * (1 - mm), yB * (1 - mm), s1); var m3 = At(xA * (1 - mm), yA * (1 - mm), s1);
                b.Quad(m0, m1, m2, m3, mortar, (xa * (xA + xB) + Vector3.Up * (yA + yB)).Normalized());
            }
            if (Rich) { IceMouth(b, At, xa, d, s1, core, seed); if (r != null) ByTheMouth(b, At, xa, d, s1, seed); }
            // the mouth: the end of the shell, and a rolled lip of snow over it
            else Lip();
            void Lip()
            {
                var lip = new List<Vector3>(); var lw = new List<float>(); var ups = new List<Vector3>();
                for (int j = 0; j <= nt; j++)
                {
                    float tt = Mathf.Pi * j / nt;
                    var (xi, yi) = Arch(tt, Dome.TunW, Dome.TunH); var (xo, yo) = Arch(tt, wo, ho);
                    lip.Add(At((xi + xo) * 0.5f, (yi + yo) * 0.5f, s1 + 0.02f)); lw.Add(Dome.TunT * 0.62f); ups.Add(d);
                    if (j == nt) break;
                    float t2 = Mathf.Pi * (j + 1) / nt;
                    var (xi2, yi2) = Arch(t2, Dome.TunW, Dome.TunH); var (xo2, yo2) = Arch(t2, wo, ho);
                    b.Quad(At(xi, yi, s1), At(xo, yo, s1), At(xo2, yo2, s1), At(xi2, yi2, s1), core, d);
                }
                b.Sweep(lip, lw, lw, RoofSnow, 8, ups);
            }
            // the floor: on through the shell at the room's floor, then a ramp down to the ground
            var fc = WallPaint(room.FloorColor);
            float sFlat = Dome.Radius(rm) + h, sEnd = s1 + 0.3f;
            b.Quad(At(-Dome.TunW, y0, rm), At(Dome.TunW, y0, rm), At(Dome.TunW, y0, sFlat), At(-Dome.TunW, y0, sFlat), fc, Vector3.Up);
            var rampN = (Vector3.Up * (sEnd - sFlat) + d * (y0 - 0.02f)).Normalized();
            b.Quad(At(-Dome.TunW, y0, sFlat), At(Dome.TunW, y0, sFlat), At(Dome.TunW, 0.02f, sEnd), At(-Dome.TunW, 0.02f, sEnd), fc, rampN);
            if (r == null) return;
            // what one bumps into: the sides and the top of the tunnel, the step through the shell and the ramp
            var basis = new Basis(xa, Vector3.Up, -d);
            float sIn = rm - 0.1f, len = s1 - sIn;
            foreach (int side in new[] { -1, 1 })
                r.Boxes.Add(new BoxShapeSpec { Center = At(side * (Dome.TunW + Dome.TunT * 0.5f), Dome.TunH * 0.375f, sIn + len * 0.5f), Size = new Vector3(Dome.TunT, Dome.TunH * 0.75f, len), Basis = basis, Level = 0 });
            r.Boxes.Add(new BoxShapeSpec { Center = At(0, Dome.TunH + Dome.TunT * 0.5f - 0.1f, sIn + len * 0.5f), Size = new Vector3(wo * 2f, Dome.TunT + 0.2f, len), Basis = basis, Level = 0 });
            r.Boxes.Add(new BoxShapeSpec { Center = At(0, y0 * 0.5f, (rm + sFlat) * 0.5f), Size = new Vector3(Dome.TunW * 2f, y0, sFlat - rm + 0.05f), Basis = basis, Level = 0 });
            var start = At(0, 0f, sEnd); var end = At(0, y0, sFlat);
            var dir = end - start; float l = dir.Length();
            var zr = dir / l; var xr = xa; var yr = zr.Cross(xr).Normalized();
            if (yr.Y < 0) { yr = -yr; xr = -xr; }
            r.Boxes.Add(new BoxShapeSpec { Center = (start + end) * 0.5f - yr * 0.1f, Size = new Vector3(Dome.TunW * 2f, 0.2f, l), Basis = new Basis(xr, yr, zr), Level = 0 });
        }

        static float Sq(float v) => v * v;

        /// <summary>Lumps of drifted snow round the igloo's foot (none before a tunnel's mouth) and along its tunnels.</summary>
        static void IglooDrifts(MeshBuilder b, Round rd, List<float> doors)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, ro = Dome.Radius(rm) + Dome.Shell * 0.5f;
            int seed = rd.Cx * 31 + rd.Cz * 17;
            int n = Math.Max(8, Mathf.RoundToInt(Mathf.Tau * ro / 0.75f));
            UseToon(b);
            if (Rich) { SnowBank(b, rd, doors, seed); return; }
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * (i + 0.5f * Hash01(seed, i, 3)) / n;
                bool atDoor = false;
                foreach (float da in doors)
                    if (Mathf.Abs(Mathf.Wrap(a - da + Mathf.Pi, 0f, Mathf.Tau) - Mathf.Pi) < (Dome.TunW + Dome.TunT + 0.35f) / ro) atDoor = true;
                if (atDoor) continue;
                float f = Hash01(seed, i);
                b.Ellipsoid(c + ADir(a) * (ro + 0.05f) + Vector3.Down * 0.08f, new Vector3(0.7f + 0.3f * f, 0.2f + 0.12f * f, 0.55f + 0.2f * f), RoofSnow, 6, 10);
            }
            foreach (float da in doors)
                foreach (int side in new[] { -1, 1 })
                    for (int k = 0; k < 2; k++)
                    {
                        float f = Hash01(seed, Mathf.RoundToInt(da * 100), side * 3 + k);
                        var p = c + ADir(da) * (ro + 0.2f + k * 0.8f) + ATan(da) * (side * (Dome.TunW + Dome.TunT + 0.05f));
                        b.Ellipsoid(p + Vector3.Down * 0.05f, new Vector3(0.35f + 0.2f * f, 0.18f + 0.1f * f, 0.4f), RoofSnow, 5, 9);
                    }
        }

        /// <summary>An igloo's walls: the courses up to its split (build mode's cut: up to y1), the floor out to the
        /// shell, the tunnels, the ice windows, the drifts; and the shell's collision, in bands along the courses.</summary>
        static void IglooWalls(MeshBuilder b, LotModel m, Round rd, bool cut, BuildingMeshes r, float y0, float y1)
        {
            var room = m.Rooms.GetValueOrDefault(m.RoomOf(rd));
            if (room == null) return;
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = Dome.Shell * 0.5f;
            var t = Courses(rm);
            var doors = DoorAngles(m, rd);
            int ks = CourseSplit(rm, t, cut ? y1 : IglooSplit(y0));
            DomeCourses(b, m, rd, room, t, 0, ks, doors);
            // the floor from the round room's edge out to the shell
            var fc = WallPaint(room.FloorColor);
            float rin = Dome.RadiusAt(rm, y0, -h) + 0.02f;
            int seg = Math.Max(32, Mathf.CeilToInt(Mathf.Tau * rm / 0.25f));
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.Tau * i / seg, a1 = Mathf.Tau * (i + 1) / seg;
                b.Quad(c + ADir(a0) * (rm - 0.02f) + Vector3.Up * y0, c + ADir(a1) * (rm - 0.02f) + Vector3.Up * y0,
                    c + ADir(a1) * rin + Vector3.Up * y0, c + ADir(a0) * rin + Vector3.Up * y0, fc, Vector3.Up);
            }
            if (!cut)
            {
                foreach (float a in doors) IglooTunnel(b, rd, room, a, r, y0);
                IglooWindows(b, m, rd, y0);
            }
            else foreach (float a in doors) IglooTunnel(b, rd, room, a, null, y0);
            IglooDrifts(b, rd, doors);
            if (r == null) return;
            // collision: the shell in bands, a box per stretch of each course, tipped with the dome; none in a passage
            for (int k = 0; k < ks; k++)
            {
                var p0 = DomeAt(Vector3.Zero, rm, t[k], 0); var p1 = DomeAt(Vector3.Zero, rm, t[k + 1], 0);
                float rMid = (Dome.Radius(rm)) * Se((t[k] + t[k + 1]) * 0.5f).C;
                int n = Math.Max(8, Mathf.CeilToInt(Mathf.Tau * rMid / 0.6f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * (i + 0.5f) / n;
                    var q0 = DomeAt(c, rm, t[k], a); var q1 = DomeAt(c, rm, t[k + 1], a);
                    var mid = (q0 + q1) * 0.5f;
                    if (InPassage(c, rm, mid, doors, 0.35f)) continue;
                    var yv = (q1 - q0).Normalized(); var xv = ATan(a); var zv = xv.Cross(yv).Normalized();
                    r.Boxes.Add(new BoxShapeSpec
                    {
                        Center = mid, Size = new Vector3(2f * rMid * Mathf.Sin(Mathf.Pi / n) + 0.06f, (p1 - p0).Length() + 0.05f, Dome.Shell),
                        Basis = new Basis(xv, yv, zv), Level = 0,
                    });
                }
            }
        }

        /// <summary>An igloo's roof: the courses above its split, the cap and the vent.</summary>
        static void IglooTop(MeshBuilder b, LotModel m, Round rd)
        {
            var room = m.Rooms.GetValueOrDefault(m.RoomOf(rd));
            if (room == null) return;
            float rm = rd.R * T;
            var t = Courses(rm);
            int ks = CourseSplit(rm, t, IglooSplit(FloorY(rd.Level)));
            DomeCourses(b, m, rd, room, t, ks, t.Length - 1, DoorAngles(m, rd));
            UseToon(b);
        }

        /// <summary>How high an igloo's dome stands over a point (lot-local), above the lot's ground.</summary>
        static float IglooHeightAt(Round rd, Vector3 p) =>
            Dome.HeightAt(rd.R * T, new Vector2(p.X - rd.Cx * T, p.Z - rd.Cz * T).Length(), Dome.Shell * 0.5f);
    }
}
