// Hats, built around the head centre. Each says how low it covers the head (Part.Covers), so the hair under it stays
// within Shell.HatFit and the hat's inside clears it; hoods enclose the head (no long hair or ears).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        /// <summary>How far hat bands sit out from the head (horizontally) to clear the hair under the hat.</summary>
        const float HatClear = Shell.HatFit + 0.022f;

        /// <summary>A closed band round the head at heights y0..y1(a) (its top may follow a shape), thick, off the head.</summary>
        static void Band(MeshBuilder b, float y0, Func<float, float> y1, float off, float thick, Color c, int cols = 64, Func<int, int, Color> colorAt = null, float flare = 0f)
        {
            // profile per column: inside bottom, outside bottom, outside top, inside top, back to inside bottom
            const int R = 9;
            var g = new Vector3[R, cols];
            for (int j = 0; j < cols; j++)
            {
                float a = Mathf.Tau * j / cols;
                float top = y1(a);
                Vector3 P(float y, float o) => HeadShape.Ring(Mathf.Min(y, HH * 0.98f), a, off + o + flare * (y - y0)) + new Vector3(0, Mathf.Max(0f, y - HH * 0.98f), 0);
                g[0, j] = P(y0 + 0.004f, 0f);
                g[1, j] = P(y0, thick * 0.3f);
                g[2, j] = P(y0 + 0.003f, thick);
                g[3, j] = P(Mathf.Lerp(y0, top, 0.5f), thick * 1.05f);
                g[4, j] = P(top - 0.004f, thick);
                g[5, j] = P(top, thick * 0.5f);
                g[6, j] = P(top - 0.005f, 0f);
                g[7, j] = P(Mathf.Lerp(y0, top, 0.5f), -0.002f);
                g[8, j] = P(y0 + 0.004f, 0f);
            }
            b.Grid(g, c, wrapU: true, colorAt: colorAt, inside: (i, j) => new Vector3(0, g[i, j].Y, 0));
        }

        /// <summary>A five-petal flower at p facing along n.</summary>
        static void Flower(MeshBuilder b, Vector3 p, Vector3 n, float size, Color petal, Color heart)
        {
            var z = -n.Normalized();
            var x = (Mathf.Abs(z.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(z).Normalized();
            var y = z.Cross(x);
            using (b.PushXf(new Transform3D(new Basis(x, y, z), p)))
            {
                for (int i = 0; i < 5; i++)
                {
                    float ang = i * Mathf.Tau / 5f + 0.3f;
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, ang), Vector3.Zero)))
                        b.Ellipsoid(new Vector3(0, size * 0.62f, -size * 0.1f), new Vector3(size * 0.42f, size * 0.62f, size * 0.16f), petal, 6, 10,
                            -1f);
                }
                b.Sphere(new Vector3(0, 0, -size * 0.25f), size * 0.32f, heart, 6, 10);
            }
        }

        static void Leaf(MeshBuilder b, Vector3 root, Vector3 dir, Vector3 up, float len, Color c)
        {
            var pts = MeshBuilder.Bezier(root, root + dir * len * 0.3f + up * len * 0.08f, root + dir * len * 0.7f + up * len * 0.06f, root + dir * len, 6);
            var w = new List<float>(); var d = new List<float>(); var ups = new List<Vector3>();
            for (int i = 0; i <= 6; i++) { float t = i / 6f; w.Add(len * 0.28f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(t * 0.92f + 0.06f, 0f, 1f))); d.Add(len * 0.05f * (1f - t)); ups.Add(up); }
            w[^1] = 0; d[^1] = 0;
            b.Sweep(pts, w, d, c, 8, ups, 2f);
        }

        static void RegisterHats()
        {
            Hats.Add(new Part("none", Loc.N("None"), (b, a) => { }));
            Hats.Add(new Part("hood", Loc.N("Hood"), (b, a) =>
            {
                var c = a.HatC;
                new Shell
                {
                    Edge = new[] { (0f, 0.2f), (28f, 0.17f), (48f, 0.04f), (66f, -0.2f), (95f, -0.3f), (180f, -0.33f) },
                    Top = Shell.HatFit + 0.04f, Side = Shell.HatFit + 0.035f, EdgeT = Shell.HatFit + 0.035f, Hang = 1f, CurtainT = 0.03f, Curl = -0.025f, Flare = 0.03f,
                    CrownBack = 0.2f, Light = 0.05f, Dark = 0.08f, Inner = 0.4f,
                }.Build(b, c, 96);
                // the liripipe: a long pointed tail falling from the back of the hood
                Lock(b, c, new Vector3(0, 0.14f, HD + 0.03f), new Vector3(0, 0.2f, HD + 0.16f), new Vector3(0.0f, -0.02f, HD + 0.22f), new Vector3(0.03f, -0.3f, HD + 0.17f),
                    0.07f, 0.06f, 14, 0.12f, Vector3.Back, rootK: 1f);
            }) { Covers = -1f, Encloses = true });
            Hats.Add(new Part("strawhat", Loc.N("Straw Hat"), (b, a) =>
            {
                var straw = Palette.Straw;
                var prof = new List<Vector2>
                {
                    new(0f, 0.385f), new(0.12f, 0.382f), new(0.2f, 0.37f), new(0.25f, 0.342f), new(0.272f, 0.29f), new(0.29f, 0.21f), new(0.31f, 0.155f),
                    new(0.37f, 0.14f), new(0.45f, 0.115f), new(0.51f, 0.088f), new(0.528f, 0.074f),
                    new(0.518f, 0.062f), new(0.45f, 0.094f), new(0.36f, 0.12f), new(0.31f, 0.13f), new(0f, 0.13f),
                };
                WithPattern(b, "weave", () => b.Lathe(new Vector3(0, 0, 0.01f), prof, straw, 44, 0.9f, colorAt: (i, j) => i >= 11 ? straw.Darkened(0.2f) : straw));
                var band = new List<Vector2> { new(0.287f, 0.215f), new(0.296f, 0.21f), new(0.31f, 0.162f), new(0.304f, 0.154f) };
                b.Lathe(new Vector3(0, 0, 0.01f), band, a.HatC, 44, 0.9f);
                Flower(b, new Vector3(0.24f, 0.19f, -0.12f), new Vector3(0.8f, 0.1f, -0.6f), 0.045f, a.Outfit2C, Palette.Gold);
            }) { Covers = 0.14f });
            Hats.Add(new Part("feathercap", Loc.N("Feather Cap"), (b, a) =>
            {
                var c = a.HatC;
                new Shell
                {
                    Edge = new[] { (0f, 0.16f), (90f, 0.125f), (180f, 0.1f) }, Top = Shell.HatFit + 0.05f, Side = Shell.HatFit + 0.02f, EdgeT = Shell.HatFit + 0.016f,
                    CrownBack = 0.05f, Light = 0.05f, Dark = 0.05f,
                }.Build(b, c, 72);
                // the brim: turned up at the back and sides, a beak at the front
                const int rows = 6, cols = 56;
                var g = new Vector3[rows + 1, cols];
                for (int j = 0; j < cols; j++)
                {
                    float ang = Mathf.Tau * j / cols;
                    float front = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 6f);
                    float yb = Mathf.Lerp(0.1f, 0.16f, Mathf.Max(0f, Mathf.Cos(ang))) - 0.005f;
                    var root = HeadShape.Ring(yb, ang, Shell.HatFit + 0.012f);
                    var outv = new Vector3(Mathf.Sin(ang), 0, -Mathf.Cos(ang));
                    float w = Mathf.Lerp(0.03f, 0.13f, front), up = Mathf.Lerp(0.075f, -0.025f, front);
                    for (int i = 0; i <= rows; i++)
                    {
                        float t = i / (float)rows;
                        g[i, j] = root + outv * (w * t) + Vector3.Up * (up * t * t + 0.01f * t);
                    }
                }
                b.Grid(g, c.Darkened(0.08f), wrapU: true, inside: (i, j) => new Vector3(0, g[i, j].Y - 0.2f, 0), doubleSided: true, backColorAt: (i, j) => c.Darkened(0.25f));
                var rim = new List<Vector3>();
                for (int j = 0; j <= cols; j++) rim.Add(g[rows, j % cols]);
                b.Tube(rim, 0.007f, c.Darkened(0.12f), 6, false);
                // a long feather swept back from the side of the band
                var f = a.Outfit2C;
                var root2 = HeadShape.Ring(0.15f, 1.7f, Shell.HatFit + 0.03f);
                var pts = MeshBuilder.Bezier(root2, root2 + new Vector3(0.03f, 0.12f, 0.02f), root2 + new Vector3(0.05f, 0.26f, 0.12f), root2 + new Vector3(0.04f, 0.32f, 0.28f), 12);
                var ws = new List<float>(); var ds = new List<float>(); var ups = new List<Vector3>();
                for (int i = 0; i <= 12; i++) { float t = i / 12f; ws.Add(0.034f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(t * 0.95f + 0.05f, 0f, 1f)) * (1f - 0.3f * t)); ds.Add(0.006f); ups.Add(Vector3.Right); }
                ws[^1] = 0;
                b.Sweep(pts, ws, ds, f, 10, ups, 2f, colorAt: (i, j) => f.Lightened(0.2f * Mathf.Abs(Mathf.Sin(i * 1.3f))));
                b.Tube(pts, 0.004f, f.Lightened(0.5f), 5);
            }) { Covers = 0.11f });
            Hats.Add(new Part("crown", Loc.N("Crown"), (b, a) =>
            {
                var g = Palette.Gold;
                const int points = 7;
                Func<float, float> top = ang =>
                {
                    float u = ang * points / Mathf.Tau + 0.5f; u -= Mathf.Floor(u);
                    return 0.235f + 0.085f * Mathf.Pow(1f - Mathf.Abs(2f * u - 1f), 1.5f);
                };
                Band(b, 0.165f, top, HatClear, 0.013f, g, 98, (i, j) => i >= 4 && i <= 5 ? g.Lightened(0.2f) : g, flare: 0.35f);
                for (int k = 0; k < points; k++)
                {
                    float ang = k * Mathf.Tau / points;
                    float ty = top(ang);
                    b.Sphere(HeadShape.Ring(Mathf.Min(ty, HH * 0.98f), ang, HatClear + 0.008f + 0.35f * (ty - 0.165f)) + new Vector3(0, Mathf.Max(0f, ty - HH * 0.98f) + 0.012f, 0), 0.016f, g.Lightened(0.15f), 6, 10);
                    var gem = HeadShape.Ring(0.19f, ang, HatClear + 0.014f + 0.35f * 0.025f);
                    var gc = new[] { Palette.Hex("#d9374a"), Palette.Hex("#3f7fd9"), Palette.Hex("#3fae6a") }[k % 3];
                    using (b.PushXf(new Transform3D(Basis.LookingAt(-new Vector3(gem.X, 0, gem.Z).Normalized(), Vector3.Up), gem)))
                        b.Ellipsoid(Vector3.Zero, new Vector3(0.018f, 0.014f, 0.008f), gc, 6, 10);
                }
            }) { Covers = 0.13f });
            Hats.Add(new Part("helmet", Loc.N("Helmet"), (b, a) =>
            {
                var m = Palette.Metal[0];
                new Shell
                {
                    Edge = new[] { (0f, 0.14f), (40f, 0.115f), (80f, 0.03f), (180f, -0.04f) }, Top = Shell.HatFit + 0.022f, Side = Shell.HatFit + 0.016f,
                    EdgeT = Shell.HatFit + 0.018f, CrownBack = 0.0f, Light = 0.18f, Dark = 0.06f, Inner = 0.3f,
                }.Build(b, m, 80);
                // a ridge over the top, a nose guard, rivets round the rim and a plume
                var ridge = new List<Vector3>();
                for (int i = 0; i <= 16; i++)
                {
                    float th = Mathf.Lerp(-0.95f, 1.3f, i / 16f);
                    var (p, n) = HeadShape.AtDir(new Vector3(0, Mathf.Cos(th), -Mathf.Sin(th)));
                    ridge.Add(p + n * (Shell.HatFit + 0.024f));
                }
                b.Tube(ridge, 0.012f, m.Lightened(0.1f), 8);
                var nose = new List<Vector3>(); var nw = new List<float>(); var nd = new List<float>(); var nu = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float y = Mathf.Lerp(0.16f, -0.035f, i / 8f);
                    var (p, n) = HeadShape.Front(0, y);
                    nose.Add(p + n * (0.022f + 0.012f * (1f - i / 8f))); nw.Add(i == 8 ? 0.012f : 0.016f); nd.Add(0.005f); nu.Add(n);
                }
                b.Sweep(nose, nw, nd, Palette.Metal[1], 8, nu, 4f);
                for (int k = 0; k < 12; k++)
                {
                    float ang = k * Mathf.Tau / 12f;
                    float y = Mathf.Lerp(0.15f, 0.0f, (1f - Mathf.Cos(ang)) * 0.5f) - 0.006f;
                    b.Sphere(HeadShape.Ring(y, ang, Shell.HatFit + 0.045f), 0.008f, Palette.Metal[1], 4, 8);
                }
                var top = new Vector3(0, HH + Shell.HatFit + 0.03f, 0.02f);
                Lock(b, a.HatC, top, top + new Vector3(0, 0.09f, 0.0f), top + new Vector3(0, 0.12f, 0.12f), top + new Vector3(0, 0.02f, 0.24f), 0.05f, 0.03f, 12, 0.3f, Vector3.Right, rootK: 0.6f);
            }) { Covers = 0.0f });
            Hats.Add(new Part("wizard", Loc.N("Pointy Hat"), (b, a) =>
            {
                var c = a.HatC;
                var brim = new List<Vector2> { new(0.3f, 0.168f), new(0.42f, 0.152f), new(0.47f, 0.138f), new(0.478f, 0.13f), new(0.465f, 0.124f), new(0.4f, 0.135f), new(0.3f, 0.15f), new(0f, 0.15f) };
                b.Lathe(new Vector3(0, 0, 0.01f), brim, c, 44, 0.9f, colorAt: (i, j) => i >= 4 ? c.Darkened(0.2f) : c);
                // the cone, bending back to a droopy tip
                var pts = MeshBuilder.Bezier(new Vector3(0, 0.15f, 0.01f), new Vector3(0, 0.42f, 0.0f), new Vector3(0, 0.6f, 0.08f), new Vector3(0.03f, 0.64f, 0.3f), 16);
                var w = new List<float>(); var d = new List<float>(); var ups = new List<Vector3>();
                for (int i = 0; i <= 16; i++) { float t = i / 16f; float k = Mathf.Pow(1f - t, 1.25f); w.Add(0.31f * k); d.Add(0.285f * k); ups.Add(Vector3.Back); }
                b.Sweep(pts, w, d, c, 28, ups, 2f, colorAt: (i, j) => c.Lightened(0.04f * (1f - i / 20f)));
                var band = new List<Vector2> { new(0.292f, 0.215f), new(0.302f, 0.21f), new(0.315f, 0.17f), new(0.31f, 0.162f) };
                b.Lathe(new Vector3(0, 0, 0.01f), band, Palette.Gold, 44, 0.9f);
                b.Sphere(pts[^1], 0.02f, Palette.Gold, 6, 10);
            }) { Covers = 0.15f });
            Hats.Add(new Part("kerchief", Loc.N("Kerchief"), (b, a) =>
            {
                var c = a.HatC;
                new Shell
                {
                    Edge = new[] { (0f, 0.175f), (45f, 0.13f), (90f, 0.03f), (140f, -0.09f), (180f, -0.13f) }, Top = Shell.HatFit + 0.014f, Side = Shell.HatFit + 0.014f,
                    EdgeT = Shell.HatFit + 0.014f, Hang = 0.5f, CurtainT = 0.02f, CrownBack = 0.1f, Light = 0.05f, Dark = 0.06f, Inner = 0.3f,
                }.Build(b, c, 80);
                // the knot at the nape and its two tails
                var k = new Vector3(0, -0.1f, HD + 0.06f);
                b.Ellipsoid(k, new Vector3(0.035f, 0.03f, 0.028f), c.Darkened(0.08f), 8, 12);
                foreach (float s in Sides)
                {
                    var pts = MeshBuilder.Bezier(k, k + new Vector3(s * 0.03f, -0.03f, 0.02f), k + new Vector3(s * 0.05f, -0.08f, 0.02f), k + new Vector3(s * 0.06f, -0.13f, 0.0f), 6);
                    var w = new List<float>(); var d = new List<float>(); var ups = new List<Vector3>();
                    for (int i = 0; i <= 6; i++) { float t = i / 6f; w.Add(0.024f * (1f - t * 0.4f) + 0.012f * t); d.Add(0.006f); ups.Add(Vector3.Back); }
                    w[^1] = 0.002f;
                    b.Sweep(pts, w, d, c.Darkened(0.05f), 8, ups, 3f);
                }
            }) { Covers = -0.12f });
            Hats.Add(new Part("flowers", Loc.N("Flower Crown"), (b, a) =>
            {
                var leaf = Palette.Leaf;
                var cols = new[] { Palette.Hex("#f3a6b8"), Palette.Hex("#fbf7ee"), Palette.Hex("#f2c14e"), a.HatC };
                const float y = 0.19f;
                var vine = new List<Vector3>();
                for (int i = 0; i <= 40; i++) vine.Add(HeadShape.Ring(y + 0.006f * Mathf.Sin(i * 1.9f), Mathf.Tau * i / 40f, HatClear));
                b.Tube(vine, 0.009f, Palette.LeafDark, 6, false);
                for (int i = 0; i < 11; i++)
                {
                    float ang = i * Mathf.Tau / 11f;
                    var p = HeadShape.Ring(y + 0.012f, ang, HatClear + 0.014f);
                    var n = (new Vector3(p.X, 0, p.Z).Normalized() + Vector3.Up * 0.7f).Normalized();
                    Flower(b, p, n, i % 3 == 0 ? 0.04f : 0.033f, cols[i % cols.Length], Palette.Gold);
                    float la = ang + Mathf.Tau / 22f;
                    var lp = HeadShape.Ring(y, la, HatClear + 0.004f);
                    var tangent = new Vector3(Mathf.Cos(la), 0, Mathf.Sin(la));
                    Leaf(b, lp, (tangent + Vector3.Down * 0.2f).Normalized(), new Vector3(lp.X, 0, lp.Z).Normalized(), 0.05f, leaf);
                }
            }) { Covers = 0.14f });
            Hats.Add(new Part("beret", Loc.N("Beret"), (b, a) =>
            {
                var c = a.HatC;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -0.18f) * new Basis(Vector3.Right, -0.08f), new Vector3(0.03f, 0.265f, 0.0f))))
                {
                    b.Blob(Vector3.Zero, d =>
                    {
                        float h = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.X) / 0.335f, 2.2f) + Mathf.Pow(Mathf.Abs(d.Z) / 0.315f, 2.2f), 1f) + Mathf.Pow(Mathf.Abs(d.Y) / (d.Y > 0 ? 0.1f : 0.075f), 2.2f);
                        return Mathf.Pow(h, -1f / 2.2f);
                    }, c, 16, 40, d => d.Y < -0.3f ? c.Darkened(0.12f) : c.Lightened(0.05f * Mathf.Max(0f, d.Y)));
                    b.Cylinder(new Vector3(0, 0.09f, 0), new Vector3(0, 0.125f, 0), 0.012f, 0.008f, c.Darkened(0.2f), 8);
                }
                Band(b, 0.165f, ang => 0.2f, HatClear - 0.006f, 0.012f, c.Darkened(0.15f), 48);
            }) { Covers = 0.14f });
        }
    }
}
