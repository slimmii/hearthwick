// What makes an igloo look made (BuildingMesher.Igloo.cs has its shape, and what one bumps into): cut blocks of snow with
// worn edges, now and then one of clear blue ice; the tunnel's mouth an arch of ice with a snowflake cut in its keystone,
// icicles under it, a garland of fir and antlers over it and a woven curtain drawn aside; windows in frames of ice; a chimney
// ring of stones and a pennon on top, pennants in swags round the dome; a bank of snow swept up against its foot, lanterns of
// snowballs, snowshoes and a shovel by the door. Only where Rich; a plain igloo only has the snow's colours.
// Sketched in Blender first: tools/blender_sketch/igloolook.py.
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
        static readonly Color ClearIce = Palette.Hex("#9adcff"), DeepIce = Palette.Hex("#4aa6e8"), Antler = Palette.Hex("#e4d3b0"), Fir = Palette.Hex("#3f7a4a"), Berry = Palette.Hex("#d9553f");
        static readonly Color[] PennantC = { Palette.Hex("#d9553f"), Palette.Hex("#f2c14e"), Palette.Hex("#3fa7b8"), Palette.Hex("#fbf0dc") };
        static readonly Color[] WovenC = { Palette.Hex("#c4553a"), Palette.Hex("#4f7fb0"), Palette.Hex("#5a9068"), Palette.Hex("#a8557a") };

        /// <summary>Snow in a paint's colour: only a breath of it.</summary>
        static Color SnowOf(Color paint) => paint.Lerp(Palette.Hex("#eaf3ff"), 0.6f);
        /// <summary>Snow in the shade: a paint's blue, and the dark between two blocks.</summary>
        static Color IcyOf(Color core) => new(core.R * 0.77f, core.G * 0.87f, core.B * 0.96f);
        static Color ColdOf(Color core) => new(core.R * 0.52f, core.G * 0.67f, core.B * 0.8f);

        /// <summary>A cut block on a surface P(u, v) -> (point, outward normal): its edges worn down to the mortar, its face a little askew.
        /// keep: leaves out the pieces where it says no.</summary>
        static void IceBlock(MeshBuilder b, Func<float, float, (Vector3 P, Vector3 N)> P, float u0, float u1, float v0, float v1, Color core, int seed, int nu, Func<Vector3, bool> keep = null, float rise = 0.05f)
        {
            float f = H(seed, 5), a = (H(seed, 6) - 0.5f) * 0.03f, c = (H(seed, 7) - 0.5f) * 0.03f;
            bool clear = H(seed, 9) < 0.07f;
            var icy = IcyOf(core);
            Color top = clear ? ClearIce.Lightened(0.2f) : core.Lerp(icy, 0.1f + 0.4f * f), low = clear ? ClearIce.Lerp(DeepIce, 0.5f) : core.Lerp(icy, 0.55f + 0.45f * f);
            Color mid = low.Lerp(top, 0.75f), crown = top.Lerp(core.Lightened(0.4f), 0.5f);
            using var _ = b.Of(clear ? Finish.Gloss : Finish.Plain);
            float gu = (u1 - u0) * 0.025f, gv = (v1 - v0) * 0.035f;
            int m = nu + 2;
            Span<float> fv = [0f, 0.13f, 0.87f, 1f];
            Span<Vector3> below = stackalloc Vector3[m + 1], here = stackalloc Vector3[m + 1], nb = stackalloc Vector3[m + 1], nh = stackalloc Vector3[m + 1];
            for (int j = 0; j < 4; j++)
            {
                for (int i = 0; i <= m; i++)
                {
                    float x = i == 0 ? 0f : i == m ? 1f : 0.09f + 0.82f * (i - 1) / nu, y = fv[j];
                    var (p, n) = P(u0 + gu + (u1 - u0 - 2 * gu) * x, v0 + gv + (v1 - v0 - 2 * gv) * y);
                    bool inside = i > 0 && i < m && j is 1 or 2 && i > 0 && i < m;
                    here[i] = p + n * (inside ? rise * (0.75f + 0.5f * f) + a * (x - 0.5f) * 2f + c * (y - 0.5f) * 2f : -0.004f);
                    nh[i] = n;
                }
                if (j > 0)
                    for (int i = 0; i < m; i++)
                    {
                        if (keep != null && !keep((below[i] + here[i + 1]) * 0.5f)) continue;
                        var face = (below[i + 1] - below[i]).Cross(here[i] - below[i]).Normalized();
                        if (face.Dot(nb[i] + nh[i + 1]) < 0) face = -face;
                        b.Quad(below[i], below[i + 1], here[i + 1], here[i], j == 1 ? low : j == 3 ? crown : i == 0 || i == m - 1 ? mid.Lerp(low, 0.4f) : mid, face);
                    }
                here.CopyTo(below); nh.CopyTo(nb);
            }
        }

        /// <summary>The angles of an igloo's windows.</summary>
        static List<float> WindowAngles(LotModel m, Round rd)
        {
            var list = new List<float>();
            for (int k = 0; k < rd.Slots; k++)
                if (m.ArcOpenings.TryGetValue(LotModel.SlotOf(rd, k), out var op) && op.Kind == "window") list.Add(rd.Angle(k));
            return list;
        }

        /// <summary>Is a point of the dome behind a window's frame?</summary>
        static bool InPane(Vector3 c, Vector3 p, List<float> windows, float y0)
        {
            if (windows.Count == 0 || p.Y < y0 + WindowSill - 0.06f || p.Y > y0 + WindowTop + 0.06f) return false;
            var q = p - c;
            foreach (float a in windows) if (q.Dot(ADir(a)) > 0f && Mathf.Abs(q.Dot(ATan(a))) < WindowW * 0.5f + 0.06f) return true;
            return false;
        }

        /// <summary>A snowflake lying on a face that looks along n.</summary>
        static void Snowflake(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float r, Color col, float d = 0.018f)
        {
            var v = n.Cross(u);
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.Tau * k / 6f;
                Vector3 w = u * Mathf.Cos(a) + v * Mathf.Sin(a), s = n.Cross(w);
                b.Sweep(new[] { c, c + w * r }, new[] { r * 0.075f, r * 0.05f }, new[] { d, d }, col, 4, new[] { n, n });
                foreach (var (at, l) in new[] { (0.45f, 0.34f), (0.72f, 0.22f) })
                    foreach (int e in new[] { -1, 1 })
                        b.Sweep(new[] { c + w * (r * at), c + w * (r * (at + l * 0.6f)) + s * (e * r * l * 0.8f) }, new[] { r * 0.05f, r * 0.02f }, new[] { d, d * 0.6f }, col, 4, new[] { n, n });
            }
        }

        /// <summary>A window's frame on the dome: blocks of ice all round the pane, its bars, a star of frost, snow on its sill.</summary>
        static void IceWindow(MeshBuilder b, Round rd, float a, float y0, int seed)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = Dome.Shell * 0.5f, ya = y0 + WindowSill, yb = y0 + WindowTop, W = WindowW * 0.5f;
            Vector3 u = ATan(a), lo = c + ADir(a) * Dome.RadiusAt(rm, ya, h) + Vector3.Up * ya, hi = c + ADir(a) * Dome.RadiusAt(rm, yb, h) + Vector3.Up * yb;
            var v = (hi - lo).Normalized(); var n = u.Cross(v).Normalized();
            if (n.Dot(ADir(a)) < 0) n = -n;
            var mid = (lo + hi) * 0.5f;
            float hh = lo.DistanceTo(hi) * 0.5f;
            Vector3 F(float x, float y, float z) => mid + u * x + v * y + n * z;
            using (b.Of(Finish.Gloss))
            {
                const int K = 4;
                for (int s = 0; s < 4; s++)
                {
                    bool level = (s & 1) == 0;
                    float half = level ? W : hh, len = (half * 2f + (level ? 0.34f : 0f)) / K;
                    for (int i = 0; i < K; i++)
                    {
                        float x = (i + 0.5f) * len - len * K * 0.5f, side = s < 2 ? 1f : -1f;
                        var at = level ? F(x, -side * (hh + 0.08f), -0.05f) : F(side * (W + 0.08f), x, -0.05f);
                        var (w, up) = level ? (u, v) : (v, -u);
                        Pillow(b, at - w * (len * 0.5f - 0.008f) - up * 0.085f, w, up, n, len - 0.016f, 0.17f, 0.17f + 0.04f * H(seed + s, i), ClearIce.Lerp(DeepIce, 0.45f * H(seed + s, i + 9)), seed + s * 7 + i, 0.03f, 0.008f);
                    }
                }
                foreach (float x in new[] { -W / 3f, W / 3f }) b.Beam(F(x, -hh, 0.075f), F(x, hh, 0.075f), 0.035f, 0.04f, ClearIce.Lightened(0.3f));
                b.Beam(F(-W, 0, 0.08f), F(W, 0, 0.08f), 0.035f, 0.04f, ClearIce.Lightened(0.3f));
                Icicles(b, F(-W, -hh - 0.13f, 0.13f), F(W, -hh - 0.13f, 0.13f), seed, 0.3f);
            }
            Snowflake(b, F(0, 0, 0.115f), u, n, 0.2f, RoofSnow);
            var sill = new Vector3[9]; var sw = new float[9]; var sd = new float[9]; var sn = new Vector3[9];
            for (int i = 0; i < 9; i++) { float x = (i - 4) / 4f; sill[i] = F(x * (W + 0.1f), -hh - 0.01f, 0.13f); sn[i] = v; sw[i] = 0.1f * Mathf.Sqrt(1f - x * x * 0.9f); sd[i] = (0.045f + 0.02f * H(seed, 60 + i)) * Mathf.Sqrt(1f - x * x * 0.9f); }
            b.Sweep(sill, sw, sd, RoofSnow, 8, sn);
        }

        /// <summary>A tunnel's mouth (at(x, y, s): x across, y up, s out from the dome's middle; it ends at s1, wo by ho outside).</summary>
        static void IceMouth(MeshBuilder b, Func<float, float, float, Vector3> at, Vector3 u, Vector3 n, float s1, Color core, int seed)
        {
            const float W = Dome.TunW, Hi = Dome.TunH, Th = Dome.TunT;
            // the arch: twelve wedges and a keystone, each standing a little proud, clear and milky by turns
            const int K = 13;
            using (b.Of(Finish.Gloss))
                for (int i = 0; i < K; i++)
                {
                    bool key = i == K / 2;
                    float t0 = Mathf.Pi * i / K + 0.012f, t1 = Mathf.Pi * (i + 1) / K - 0.012f, o = Th + (key ? 0.2f : 0.07f), z1 = s1 + (key ? 0.1f : 0.04f + 0.02f * (i & 1)), z0 = s1 - 0.3f;
                    var (ax, ay) = Arch(t0, W - 0.01f, Hi - 0.01f); var (bx, by) = Arch(t0, W + o, Hi + o); var (cx, cy) = Arch(t1, W + o, Hi + o); var (dx, dy) = Arch(t1, W - 0.01f, Hi - 0.01f);
                    var c = key ? ClearIce.Lightened(0.35f) : (i & 1) == 1 ? ClearIce.Lerp(DeepIce, 0.35f) : ClearIce.Lightened(0.12f);
                    Vector3[] f = { at(ax, ay, z1), at(bx, by, z1), at(cx, cy, z1), at(dx, dy, z1) }, k = { at(ax, ay, z0), at(bx, by, z0), at(cx, cy, z0), at(dx, dy, z0) };
                    var m = (f[0] + f[1] + f[2] + f[3]) * 0.25f;
                    var g = new Vector3[4];
                    for (int q = 0; q < 4; q++) g[q] = f[q] + (m - f[q]) * 0.13f + n * 0.03f;
                    b.Fan(c.Lightened(0.15f), n, g);
                    for (int q = 0; q < 4; q++)
                    {
                        int r = (q + 1) % 4;
                        var outward = ((f[q] + f[r]) * 0.5f - m).Normalized();
                        b.Fan(q is 1 or 2 ? c.Lightened(0.4f) : c.Darkened(0.05f), outward + n, [f[q], f[r], g[r], g[q]]);
                        b.Fan(c.Darkened(0.1f), outward, [k[q], k[r], f[r], f[q]]);
                    }
                }
            // (what shows between the wedges)
            var cold = ColdOf(core);
            for (int j = 0; j < 14; j++)
            {
                var (x0, y0) = Arch(Mathf.Pi * j / 14f, W + 0.01f, Hi + 0.01f); var (x1, y1) = Arch(Mathf.Pi * j / 14f, W + Th, Hi + Th);
                var (x2, y2) = Arch(Mathf.Pi * (j + 1) / 14f, W + Th, Hi + Th); var (x3, y3) = Arch(Mathf.Pi * (j + 1) / 14f, W + 0.01f, Hi + 0.01f);
                b.Quad(at(x0, y0, s1), at(x1, y1, s1), at(x2, y2, s1), at(x3, y3, s1), cold, n);
            }
            Snowflake(b, at(0, Hi + 0.22f, s1 + 0.145f), u, n, 0.17f, Colors.White, 0.02f);
            // snow lying on it, icicles under it
            for (int i = 0; i < 7; i++)
            {
                if (i == 3) continue;
                var (x, y) = Arch(Mathf.Pi * (0.24f + 0.52f * i / 6f), W + Th + 0.07f, Hi + Th + 0.07f);
                b.Lump(at(x, y + 0.02f, s1 - 0.12f), new Vector3(0.2f, 0.07f, 0.2f), RoofSnow, seed + i, 1, 0.08f, 0.6f, 0.04f);
            }
            using (b.Of(Finish.Gloss))
                for (int i = 0; i < 12; i++)
                {
                    var (x, y) = Arch(Mathf.Pi * (0.2f + 0.6f * i / 11f), W, Hi);
                    float len = 0.08f + 0.2f * H(seed + i, 8);
                    b.Cylinder(at(x, y + 0.03f, s1 - 0.02f), at(x, y - len, s1 - 0.02f), 0.012f + 0.07f * len, 0f, IceC, 5, false, false);
                }
            // the garland of fir with its berries, the antlers
            const int Twigs = 84;
            for (int i = 0; i < Twigs; i++)
            {
                float t = Mathf.Pi * (0.05f + 0.9f * (i + 0.5f) / Twigs), a = Mathf.Tau * H(seed + 5, i);
                if (Mathf.Abs(t - Mathf.Pi * 0.5f) < 0.16f) continue;
                var (x, y) = Arch(t, W + Th + 0.14f, Hi + Th + 0.12f); var (x2, y2) = Arch(t + 0.05f, W + Th + 0.14f, Hi + Th + 0.12f);
                Vector3 p = at(x, y, s1 - 0.06f), way = (at(x2, y2, s1 - 0.06f) - p).Normalized(), out1 = way.Cross(n).Normalized();
                if (out1.Dot(u * x + Vector3.Up * y) < 0) out1 = -out1;
                var o = (out1 * Mathf.Cos(a) + n * (0.35f + Mathf.Abs(Mathf.Sin(a)))).Normalized();
                b.Limb(p, p + o * 0.05f, 0.012f, 0.008f, Palette.WoodDark, 3);
                foreach (float w in new[] { -0.9f, 0f, 0.9f })
                    LeafOn(b, p + o * 0.03f, way * (((i & 1) == 0 ? 1f : -1f) * (1f - 0.4f * Mathf.Abs(w))) + o * 0.45f + out1.Cross(o) * w * 0.4f + out1 * w * 0.6f, o, 0.17f, Tone(Fir, (H(seed + i, 3) - 0.4f) * 0.3f));
                if (i % 4 == 1) using (b.Of(Finish.Gloss)) b.Lump(p + o * 0.09f, 0.032f, Berry, i, 1, 0f);
            }
            var foot = at(0, Hi + Th + 0.17f, s1 - 0.05f);
            foreach (int e in new[] { -1, 1 })
            {
                Vector3 Q(float x, float y, float z) => foot + u * (e * x * 0.95f) + Vector3.Up * (y * 0.95f) + n * z;
                var p = new[] { Q(0, 0, 0), Q(0.16f, 0.06f, 0), Q(0.34f, 0.22f, 0.04f), Q(0.38f, 0.5f, 0.1f), Q(0.3f, 0.7f, 0.12f) };
                b.Limb(p, new[] { 0.032f, 0.03f, 0.026f, 0.02f, 0.007f }, Antler, 6);
                foreach (var (k, w, l) in new[] { (1, 0.06f, 0.2f), (2, 0.2f, 0.14f), (3, 0.16f, 0.12f) })
                    b.Limb(new[] { p[k], p[k] + u * (e * w) + Vector3.Up * (l * 0.6f) + n * 0.03f, p[k] + u * (e * w * 1.1f) + Vector3.Up * (l * 1.3f) + n * 0.04f }, new[] { 0.021f, 0.015f, 0.004f }, Antler, 5);
            }
            // the curtain, drawn aside
            float yr = Hi * 0.87f, zr = s1 - 0.24f;
            b.Limb(at(-W * 0.93f, yr, zr), at(W * 0.93f, yr, zr), 0.028f, 0.028f, Palette.Wood, 6);
            var woven = Pick(WovenC, H(seed, 31));
            var cream = Palette.Hex("#f2e5c4");
            using (b.Of(Finish.Cloth))
            {
                const int cn = 14, cm = 8;
                var g = new Vector3[cm + 1, cn + 1];
                for (int j = 0; j <= cm; j++)
                    for (int i = 0; i <= cn; i++)
                    {
                        float t = j / (float)cm, pinch = 1f - 0.55f * Mathf.Exp(-Sq((t - 0.55f) / 0.22f));
                        g[j, i] = at(-W * 0.97f + 0.56f * i / cn * pinch, yr + (0.3f - yr) * t, zr + 0.035f * ((i & 1) == 0 ? 1f : -1f));
                    }
                for (int j = 0; j < cm; j++)
                    for (int i = 0; i < cn; i++)
                    {
                        var c = Tone(j is 1 or 6 ? cream : j is 3 ? woven.Darkened(0.18f) : woven, (i & 1) == 0 ? 0.05f : -0.05f);
                        var f = (g[j, i + 1] - g[j, i]).Cross(g[j + 1, i] - g[j, i]).Normalized();
                        b.Quad(g[j, i], g[j, i + 1], g[j + 1, i + 1], g[j + 1, i], c, f); b.Quad(g[j, i], g[j, i + 1], g[j + 1, i + 1], g[j + 1, i], c, -f);
                    }
                b.Rope(new[] { at(-W * 0.98f, 1.12f, zr + 0.08f), at(-0.5f, 1.08f, zr + 0.09f), at(-0.38f, 1.14f, zr) }, 0.022f, Palette.Hex("#e3b54e"));
            }
        }

        /// <summary>What stands by a tunnel: two lanterns of snowballs, snowshoes leaning on one side of it, a shovel on the other.</summary>
        static void ByTheMouth(MeshBuilder b, Func<float, float, float, Vector3> at, Vector3 u, Vector3 n, float s1, int seed)
        {
            const float side = Dome.TunW + Dome.TunT;
            foreach (int e in new[] { -1, 1 })
            {
                var p = at(e * (side + 0.5f), 0, s1 + 0.1f);
                foreach (var (row, cnt, rad) in new[] { (0, 6, 0.2f), (1, 5, 0.17f), (2, 4, 0.125f), (3, 3, 0.06f), (4, 1, 0f) })
                    for (int i = 0; i < cnt; i++)
                    {
                        if (row < 2 && i == 0) continue;     // (where one sees the light)
                        float a = Mathf.Tau * (i + 0.5f * (row & 1)) / cnt;
                        b.Lump(p + n * (Mathf.Cos(a) * rad) + u * (Mathf.Sin(a) * rad) + Vector3.Up * (0.062f + row * 0.112f), row < 3 ? 0.073f : 0.08f, RoofSnow.Lerp(IcyOf(RoofSnow), 0.4f * H(i, row)), seed + i + row * 9, 1, 0.06f, 0.6f, 0.03f);
                    }
                b.Use(Mat.NightGlow);
                b.Ellipsoid(p + Vector3.Up * 0.19f, new Vector3(0.17f, 0.2f, 0.17f), Palette.Hex("#ffc45a"), 6, 10);
                UseToon(b);
            }
            for (int k = 0; k < 2; k++)
            {
                var up = (Vector3.Up - u * 0.22f).Normalized();
                Snowshoe(b, at(side + 0.24f, 0.3f, s1 - 0.62f - 0.34f * k), n, up);
            }
            var sp = at(-(side + 0.32f), 0, s1 - 0.8f);
            Vector3 S(float x, float y, float z) => sp + u * x + Vector3.Up * y + n * z;
            b.Limb(S(-0.1f, 0.2f, 0), S(0.14f, 1.25f, 0), 0.022f, 0.02f, Palette.Wood, 6); b.Limb(S(0.14f, 1.25f, -0.09f), S(0.14f, 1.25f, 0.09f), 0.022f, 0.022f, Palette.Wood, 5);
            var blade = new Vector3[4, 5];
            for (int j = 0; j < 4; j++) for (int i = 0; i < 5; i++) blade[j, i] = S(-0.1f - 0.035f * j - 0.02f * Mathf.Abs(i - 2), 0.27f - 0.12f * j, -0.13f + 0.065f * i);
            using (b.Of(Finish.Metal)) b.Grid(blade, Palette.Hex("#7d8790"), inside: (j, i) => blade[j, i] + u, doubleSided: true);
        }

        /// <summary>A snowshoe stood on its tail at p, w its width, up its length.</summary>
        static void Snowshoe(MeshBuilder b, Vector3 p, Vector3 w, Vector3 up)
        {
            const float s = 1.05f;
            var hoop = new Vector3[17];
            for (int i = 0; i <= 16; i++) { float a = Mathf.Tau * i / 16; hoop[i] = p + w * (Mathf.Sin(a) * 0.13f * s * (1f + 0.15f * Mathf.Cos(a))) + up * ((0.36f - 0.36f * Mathf.Cos(a)) * s); }
            b.Tube(hoop, 0.016f, Palette.Wood, 5, false);
            b.Limb(p + up * 0.02f, p - up * (0.24f * s), 0.018f, 0.009f, Palette.Wood, 5);
            var gut = Palette.Hex("#d8c39a");
            for (int k = 0; k < 4; k++)
            {
                float y = (0.16f + 0.14f * k) * s;
                b.Tube(new[] { p + up * y - w * 0.12f, p + up * y + w * 0.12f }, 0.007f, gut, 3, false);
                foreach (int e in new[] { -1, 1 }) b.Tube(new[] { p + up * ((0.1f + 0.12f * k) * s) - w * (e * 0.1f), p + up * ((0.24f + 0.12f * k) * s) + w * (e * 0.1f) }, 0.005f, gut, 3, false);
            }
        }

        /// <summary>A bank of snow swept up against the igloo's foot (none before a tunnel).</summary>
        static void SnowBank(MeshBuilder b, Round rd, List<float> doors, int seed)
        {
            var c = RoundCentre(rd);
            float r0 = Dome.Radius(rd.R * T) + Dome.Shell * 0.5f;
            int M = Math.Max(36, Mathf.RoundToInt(Mathf.Tau * r0 / 0.4f));
            var g = new Vector3[4, M + 1];
            for (int i = 0; i <= M; i++)
            {
                float a = Mathf.Tau * i / M, away = 1f;
                foreach (float da in doors) away = Mathf.Min(away, Mathf.Clamp((Mathf.Abs(Mathf.Wrap(a - da + Mathf.Pi, 0f, Mathf.Tau) - Mathf.Pi) * r0 - 1.05f) / 0.5f, 0f, 1f));
                float h = (0.2f + 0.2f * Mathf.Abs(Mathf.Sin(a * 2.5f + seed)) + 0.1f * Mathf.Sin(a * 7f)) * away, w = (0.55f + 0.3f * Mathf.Abs(Mathf.Sin(a * 1.5f + 1f)) + 0.12f * Mathf.Sin(a * 9f)) * away;
                Vector3 P(float o, float y) => c + ADir(a) * (r0 + o) + Vector3.Up * y;
                g[0, i] = P(-0.08f, h); g[1, i] = P(w * 0.3f, h * 0.82f); g[2, i] = P(w * 0.7f, h * 0.3f); g[3, i] = P(w * 1.1f + 0.01f, -0.03f);
            }
            b.Grid(g, RoofSnow, inside: (j, i) => new Vector3(c.X, -1f, c.Z));
        }

        /// <summary>The top: a snowy crown with a ring of stones round the vent, a pole with a pennon; pennants in swags round the dome,
        /// over the walls' last course (which ends at ySplit).</summary>
        static void IglooCrown(MeshBuilder b, Round rd, float[] t, Color core, float ySplit, int seed)
        {
            var c = RoundCentre(rd);
            float rm = rd.R * T, h = Dome.Shell * 0.5f;
            var top = DomeAt(c, rm, Mathf.Pi * 0.5f, 0, h);
            float rc = (Dome.Radius(rm) + h) * Se(t[^2]).C * 1.02f, yc = DomeAt(c, rm, t[^2], 0, h).Y - top.Y;
            b.Lathe(top, new[] { new Vector2(rc, yc - 0.03f), new Vector2(rc * 0.8f, Mathf.Max(yc * 0.6f, -0.02f) + 0.02f), new Vector2(0.5f, 0.05f), new Vector2(0.36f, 0.09f), new Vector2(0.2f, 0.06f), new Vector2(0.16f, -0.06f) }, core.Lerp(RoofSnow, 0.5f), 24);
            b.Cylinder(top + Vector3.Down * 0.06f, top + Vector3.Up * 0.03f, 0.2f, 0.2f, IglooVent, 12);
            using (b.Of(Finish.Stone))
                for (int i = 0; i < 9; i++) b.Lump(top + ADir(Mathf.Tau * i / 9f) * 0.3f + Vector3.Up * 0.1f, new Vector3(0.12f, 0.1f, 0.12f), Tone(Palette.Hex("#8d97a0"), 0.2f * (H(3, i) - 0.5f)), i, 1, 0.12f);
            var pole = top + new Vector3(0.42f, 0f, 0.12f);
            b.Limb(new[] { pole + Vector3.Down * 0.1f, pole + Vector3.Up * 0.7f, pole + Vector3.Up * 1.35f }, new[] { 0.036f, 0.03f, 0.024f }, Palette.Wood, 7);
            using (b.Of(Finish.Metal))
            {
                foreach (float y in new[] { 0.35f, 1.3f }) b.Lathe(pole + Vector3.Up * y, new[] { new Vector2(0.028f, 0), new Vector2(0.05f, 0.02f), new Vector2(0.026f, 0.05f) }, Palette.Gold, 10);
                Snowflake(b, pole + Vector3.Up * 1.52f, Vector3.Right, Vector3.Back, 0.15f, Palette.Gold, 0.02f);
            }
            using (b.Of(Finish.Cloth))
            {
                var g = new Vector3[7, 4];
                for (int i = 0; i < 7; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        float x = i / 6f, cut = i == 6 && j is 1 or 2 && i == 6 ? 0.14f : 0f;
                        g[i, j] = pole + new Vector3(0.62f * x - cut, 1.26f - 0.36f * (j / 3f) * (1f - 0.25f * x) - 0.05f * Mathf.Sin(i * 0.8f) - 0.05f * x, 0.05f * Mathf.Sin(i * 1.1f));
                    }
                var red = PennantC[(seed & 0x7fffffff) % 3];
                for (int i = 0; i < 6; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        var f = (g[i + 1, j] - g[i, j]).Cross(g[i, j + 1] - g[i, j]).Normalized();
                        var col = j == 1 ? PennantC[3] : red;
                        b.Quad(g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1], col, f); b.Quad(g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1], col, -f);
                    }
            }
            // the pennants
            float tp = 0f;
            while (tp < Mathf.Pi * 0.45f && DomeAt(c, rm, tp, 0, h).Y < ySplit + 0.42f) tp += 0.01f;
            float round = Mathf.Tau * (Dome.Radius(rm) + h) * Se(tp).C;
            int m = Math.Max(4, Mathf.RoundToInt(round / 4.6f)), each = Math.Max(4, Mathf.RoundToInt(round / m / 0.5f));
            for (int s = 0; s < m; s++)
            {
                float a0 = Mathf.Tau * s / m + Mathf.Pi / m, a1 = a0 + Mathf.Tau / m;
                Vector3 L(float x) => DomeAt(c, rm, tp - 0.1f * Mathf.Sin(Mathf.Pi * x), a0 + (a1 - a0) * x, h + 0.1f);
                var line = new Vector3[13];
                for (int i = 0; i <= 12; i++) line[i] = L(i / 12f);
                b.Tube(line, 0.012f, Palette.Hex("#8a6a48"), 4, false);
                b.Limb(L(0) - ADir(a0) * 0.16f, L(0) + ADir(a0) * 0.05f + Vector3.Up * 0.03f, 0.02f, 0.026f, Palette.Wood, 6);
                using (b.Of(Finish.Cloth))
                    for (int i = 0; i < each; i++)
                    {
                        float x = (i + 0.5f) / each, aa = a0 + (a1 - a0) * x;
                        Vector3 p = L(x), w = (L(x + 0.01f) - p).Normalized(), o = ADir(aa);
                        var tip = p + Vector3.Down * 0.3f + o * 0.045f;
                        var col = PennantC[(s * each + i) % PennantC.Length];
                        Vector3 l = p - w * 0.12f, r = p + w * 0.12f;
                        foreach (int e in new[] { -1, 1 }) b.Triangle(l, r, tip, col, o * e);
                        b.Quad(l.Lerp(tip, 0.24f) + o * 0.006f, r.Lerp(tip, 0.24f) + o * 0.006f, r.Lerp(tip, 0.42f) + o * 0.006f, l.Lerp(tip, 0.42f) + o * 0.006f, col.Lightened(0.5f), o);
                    }
            }
        }
    }
}
