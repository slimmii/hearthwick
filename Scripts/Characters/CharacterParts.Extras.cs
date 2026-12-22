// Accessories: on the head (built around its centre), on the torso (torso space, offset from the default body so they sit
// on any outfit), or on the back pivot (capes, built from the top of the back: they stream back with speed).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        static void RegisterExtras()
        {
            Extras.Add(new ExtraPart("none", Loc.N("None"), Bone.Torso, (b, a, tw, td) => { }));
            Extras.Add(new ExtraPart("cape", Loc.N("Cape"), Bone.Back, (b, a, tw, td) =>
            {
                // built from the back pivot (the top of the back, on its surface): a cloak hanging in soft folds, lined
                var c = a.ExtraC; var lining = a.Outfit2C.Lerp(c, 0.3f).Darkened(0.1f);
                const int rows = 14, cols = 28;
                float half = td * 0.5f;
                var g = new Vector3[rows + 1, cols + 1];
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows;
                    float y = Mathf.Lerp(0.01f, -0.6f, t);
                    float w = Mathf.Lerp(tw * 0.52f, tw * 0.82f, Mathf.Pow(t, 0.8f));
                    for (int j = 0; j <= cols; j++)
                    {
                        float u = j / (float)cols * 2f - 1f;
                        float x = u * w;
                        // wraps round the shoulders at the top, hangs behind the back below, folds toward the hem
                        float wrap = -half * 0.95f * u * u * (1f - Mathf.Clamp(t * 3.5f, 0f, 1f)) + 0.012f + 0.06f * Mathf.Pow(t, 1.4f);
                        float fold = 0.016f * Mathf.Pow(t, 1.1f) * Mathf.Sin(u * 9.5f + 0.4f);
                        float yy = y + (i == rows ? 0.008f * Mathf.Sin(u * 9.5f) : 0f);
                        g[i, j] = new Vector3(x, yy, wrap + fold);
                    }
                }
                b.Grid(g, c, inside: (i, j) => new Vector3(g[i, j].X * 0.5f, g[i, j].Y, g[i, j].Z - 0.2f), doubleSided: true, backColorAt: (i, j) => lining,
                    colorAt: !Rich ? null : (i, j) => Tone(c, 0.07f * Mathf.Pow(i / (float)rows, 1.1f) * Mathf.Sin((j / (float)cols * 2f - 1f) * 9.5f + 0.4f)));
                if (Rich)
                {
                    // a border of the lining's cloth, stars stitched along it, a frogged pair of clasps
                    var border = new Vector3[4, cols + 1];
                    for (int j = 0; j <= cols; j++)
                        for (int i = 0; i < 4; i++)
                        {
                            var p = g[rows, j].Lerp(g[rows - 2, j], i is 0 or 1 ? 0f : 0.62f);
                            border[i, j] = p + new Vector3(0, i == 0 ? -0.002f : 0f, i is 0 or 3 ? -0.002f : 0.005f);
                        }
                    b.Grid(border, a.Outfit2C, inside: (i, j) => border[i, j] + Vector3.Forward);
                    for (int j = 1; j < cols; j += 2)
                    {
                        var m = g[rows, j].Lerp(g[rows - 2, j], 0.31f) + new Vector3(0, 0, 0.0055f);
                        Star(b, m, Vector3.Back, Vector3.Up, Vector3.Right, j % 4 == 1 ? 0.015f : 0.009f, j % 4 == 1 ? 0.006f : 0.0065f, j % 4 == 1 ? 5 : 2, Accent(a.Outfit2C, c));
                    }
                }
                var hem = new List<Vector3>();
                for (int j = 0; j <= cols; j++) hem.Add(g[rows, j] + new Vector3(0, 0, 0.002f));
                b.Tube(hem, 0.009f, a.Outfit2C, 6);
                // a rolled collar round the neck and a clasp in front
                var collar = new List<Vector3>();
                for (int i = 0; i <= 24; i++)
                {
                    float ang = Mathf.Tau * i / 24f;
                    collar.Add(new Vector3(Mathf.Sin(ang) * 0.1f, 0.025f - 0.012f * Mathf.Cos(ang), -half - Mathf.Cos(ang) * 0.092f));
                }
                b.Tube(collar, 0.02f, c.Darkened(0.06f), 8, false);
                if (Rich) using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(0, 0.012f, -half - 0.114f)))) Rosette(b, Transform3D.Identity, 0.026f, Palette.Gold, a.Outfit2C);
                else b.Sphere(new Vector3(0, 0.012f, -half - 0.112f), 0.018f, Palette.Gold, 8, 12);
            }));
            Extras.Add(new ExtraPart("satchel", Loc.N("Satchel"), Bone.Torso, (b, a, tw, td) =>
            {
                var t = TorsoShape.Body(tw, td);
                var c = a.ExtraC;
                // a strap from the left shoulder across the chest and back to the bag on the right hip
                var front = new List<(float, float)> { (0.405f, -1.2f), (0.37f, -0.6f), (0.25f, 0.0f), (0.12f, 0.75f), (0.06f, 1.35f) };
                var back = new List<(float, float)> { (0.405f, -1.2f), (0.37f, -1.9f), (0.25f, -2.5f), (0.12f, -3.6f), (0.06f, -4.6f) };
                t.Strip(b, front, 0.03f, 0.007f, Leather, 0.016f);
                t.Strip(b, back, 0.03f, 0.007f, Leather, 0.016f);
                using (b.PushXf(t.SurfaceXf(0.0f, 1.57f, 0.03f)))
                {
                    b.RoundBox(new Vector3(0, -0.02f, -0.03f), new Vector3(0.18f, 0.15f, 0.07f), 0.03f, c);
                    b.RoundBox(new Vector3(0, 0.02f, -0.066f), new Vector3(0.185f, 0.09f, 0.012f), 0.008f, c.Darkened(0.15f));
                    b.RoundBox(new Vector3(0, -0.005f, -0.074f), new Vector3(0.026f, 0.035f, 0.006f), 0.003f, Brass);
                    Hem(b, RoundRect(0.16f, 0.13f, 0.025f, -0.0675f), 0.0025f, c.Lightened(0.3f));
                }
            }));
            Extras.Add(new ExtraPart("scarf", Loc.N("Scarf"), Bone.Torso, (b, a, tw, td) =>
            {
                var c = a.ExtraC;
                // a thick knitted wrap with soft folds, and two tails with fringes
                var prof = new List<Vector2>();
                for (int i = 0; i <= 12; i++) { float th = Mathf.Tau * i / 12f; prof.Add(new Vector2(0.105f + Mathf.Cos(th) * 0.04f, TorsoH + 0.01f + Mathf.Sin(th) * 0.032f)); }
                b.Lathe(Vector3.Zero, prof, c, 40, 0.95f, ripple: (ang, tt) => 1f + 0.05f * Mathf.Sin(ang * 6f), colorAt: (i, j) => j % 5 == 0 ? c.Darkened(0.08f) : c);
                var t = TorsoShape.Body(tw, td);
                for (int k = 0; k < 2; k++)
                {
                    float ang = 0.3f + k * 0.22f;
                    var p0 = t.Point(TorsoH - 0.03f, ang, 0.05f);
                    var p3 = t.Point(TorsoH - 0.2f - k * 0.04f, ang + 0.1f, 0.02f + 0.008f * k);
                    var pts = MeshBuilder.Bezier(p0, p0 + new Vector3(0.01f, -0.05f, -0.02f), p3 + new Vector3(0, 0.05f, -0.008f), p3, 8);
                    var w = new List<float>(); var d = new List<float>(); var ups = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) { w.Add(0.034f); d.Add(0.009f); ups.Add(t.Normal(Mathf.Lerp(TorsoH - 0.03f, TorsoH - 0.2f, i / 8f), ang)); }
                    b.Sweep(pts, w, d, k == 0 ? c : c.Darkened(0.06f), 8, ups, 4f);
                    var tn = (p3 - pts[^2]).Normalized();
                    var side = tn.Cross(ups[^1]).Normalized();
                    for (int f = 0; f < 5; f++)
                    {
                        var fp = p3 + side * ((f - 2) * 0.013f);
                        b.Cylinder(fp, fp + tn * 0.03f, 0.004f, 0.003f, c.Darkened(0.1f), 5, false);
                    }
                }
            }));
            Extras.Add(new ExtraPart("lute", Loc.N("Lute"), Bone.Torso, (b, a, tw, td) =>
            {
                var t = TorsoShape.Body(tw, td);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, 0.6f), new Vector3(0, 0.16f, td * 0.5f + 0.08f))))
                {
                    // a pear-shaped bowl, its flat face toward the back, a rose sound hole, the neck and the bent-back pegbox
                    b.Blob(new Vector3(0, -0.04f, 0), d =>
                    {
                        float k = 1f - 0.22f * Mathf.Max(0f, d.Y);
                        float h = Mathf.Pow(Mathf.Abs(d.X) / (0.135f * k), 2f) + Mathf.Pow(Mathf.Abs(d.Y) / 0.18f, 2f) + Mathf.Pow(Mathf.Abs(d.Z) / (d.Z > 0 ? 0.03f : 0.07f), 2f);
                        return Mathf.Pow(h, -0.5f);
                    }, Palette.WoodLight, 14, 24, d => d.Z < -0.1f ? Palette.WoodLight.Darkened(0.1f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.X, d.Y) * 6f))) : Palette.WoodLight.Lightened(0.08f));
                    b.Cylinder(new Vector3(0, -0.02f, 0.028f), new Vector3(0, -0.02f, 0.032f), 0.035f, 0.035f, Palette.WoodDark.Darkened(0.4f), 16);
                    b.RoundBox(new Vector3(0, 0.22f, 0.012f), new Vector3(0.048f, 0.28f, 0.026f), 0.01f, Palette.WoodDark);
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Right, -0.7f), new Vector3(0, 0.36f, 0.0f))))
                        b.RoundBox(new Vector3(0, 0.04f, 0.0f), new Vector3(0.05f, 0.09f, 0.028f), 0.01f, Palette.WoodDark);
                    for (int s = -1; s <= 1; s++)
                        b.Cylinder(new Vector3(s * 0.01f, -0.12f, 0.03f), new Vector3(s * 0.01f, 0.35f, 0.028f), 0.0018f, 0.0018f, Palette.Cloth, 4, false, false);
                }
                var strap = new List<(float, float)> { (0.405f, 1.2f), (0.37f, 0.6f), (0.25f, 0.0f), (0.12f, -0.75f), (0.06f, -1.35f) };
                t.Strip(b, strap, 0.026f, 0.006f, a.ExtraC, 0.016f);
                t.Strip(b, new List<(float, float)> { (0.405f, 1.2f), (0.37f, 1.9f), (0.3f, 2.6f) }, 0.026f, 0.006f, a.ExtraC, 0.016f);
            }));
            Extras.Add(new ExtraPart("glasses", Loc.N("Spectacles"), Bone.Head, (b, a, tw, td) =>
            {
                var frame = Palette.Gold.Darkened(0.25f);
                const float lift = 0.026f, r = 0.058f;
                foreach (float s in Sides)
                {
                    var ring = new List<Vector3>();
                    for (int i = 0; i <= 24; i++)
                    {
                        float ang = Mathf.Tau * i / 24f;
                        var (p, n) = HeadShape.Front(s * EyeX + Mathf.Cos(ang) * r, EyeY + 0.004f + Mathf.Sin(ang) * r * 0.92f);
                        ring.Add(p + n * lift);
                    }
                    b.Tube(ring, 0.006f, frame, 6, false);
                    // the arm back to the ear
                    var (pe, ne) = HeadShape.Front(s * (EyeX + r), EyeY + 0.01f);
                    var ear = HeadShape.Side(0.0f, 0.02f, s);
                    b.Tube(new[] { pe + ne * lift, pe + ne * lift + new Vector3(s * 0.03f, 0, 0.02f), ear.p + ear.n * 0.012f }, 0.005f, frame, 5);
                }
                var (pb, nb) = HeadShape.Front(0, EyeY + 0.03f);
                b.Tube(Face.Curve(new Vector2(-EyeX + r, EyeY + 0.02f), new Vector2(0, EyeY + 0.04f), new Vector2(EyeX - r, EyeY + 0.02f), 6).ConvertAll(q =>
                {
                    var (p, n) = HeadShape.Front(q.X, q.Y);
                    return p + n * (lift + 0.004f);
                }), 0.005f, frame, 5);
            }));
            Extras.Add(new ExtraPart("flower", Loc.N("Flower"), Bone.Head, (b, a, tw, td) =>
            {
                var side = HeadShape.Side(0.11f, -0.04f, 1f);
                var p = side.p + side.n * 0.058f;
                Leaf(b, p - side.n * 0.01f, new Vector3(0.1f, -0.4f, 0.9f).Normalized(), side.n, 0.06f, Palette.Leaf);
                Leaf(b, p - side.n * 0.01f, new Vector3(0.1f, 0.5f, 0.85f).Normalized(), side.n, 0.05f, Palette.LeafDark);
                Flower(b, p, (side.n + new Vector3(0, 0.2f, -0.3f)).Normalized(), 0.04f, a.ExtraC, Palette.Gold);
            }));
            Extras.Add(new ExtraPart("necklace", Loc.N("Pendant"), Bone.Torso, (b, a, tw, td) =>
            {
                var t = TorsoShape.Body(tw, td);
                var cord = new List<Vector3>();
                for (int i = 0; i <= 28; i++)
                {
                    float ang = Mathf.Tau * i / 28f;
                    float dip = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 2f);
                    cord.Add(t.Point(Mathf.Lerp(0.418f, 0.3f, dip), ang, 0.016f));
                }
                b.Tube(cord, 0.0035f, LeatherDark, 5, false);
                using (b.PushXf(t.SurfaceXf(0.28f, 0f, 0.016f)))
                {
                    b.Ellipsoid(new Vector3(0, 0, -0.006f), new Vector3(0.024f, 0.03f, 0.01f), Palette.Gold, 8, 12);
                    b.Ellipsoid(new Vector3(0, 0, -0.012f), new Vector3(0.014f, 0.018f, 0.007f), a.ExtraC, 6, 10);
                }
            }));
        }
    }
}
