// Outfits, built in torso space on a lofted body (TorsoShape): the base garment, then layers offset from it (belts with
// buckles, laced slits, collars, bibs, aprons, tabards, trims), short skirts on the torso and long skirts on the rig's
// Skirt pivot (BuildSkirt) so riding and sitting can lift them.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        // ------------------------------------------------------------------ outfit helpers

        static TorsoShape Shape(float tw, float td, float chest = 1f, float hips = 1f, float shoulders = 1f, float folds = 1f)
        {
            var t = TorsoShape.Body(tw, td, chest, hips, shoulders);
            t.Folds = Rich ? folds : 0f;
            return t;
        }

        /// <summary>The garment's body: `top` above the waist line, `bottom` (trousers) below.</summary>
        static void BodyBase(MeshBuilder b, TorsoShape t, Color top, Color bottom, float waist = 0.03f) => t.Build(b, y => y < waist ? bottom : top);

        static void WithPattern(MeshBuilder b, string pattern, Action build)
        {
            float uv = b.UvScale;
            b.Use(Mat.Pattern(pattern));
            b.UvScale = ProcTex.Metres(pattern);
            build();
            b.UvScale = uv;
            b.Use(Mat.Toon);
        }

        static List<Vector3> RoundRect(float w, float h, float r, float z, int n = 5)
        {
            var l = new List<Vector3>();
            var c = new[] { new Vector2(w * 0.5f - r, h * 0.5f - r), new Vector2(-w * 0.5f + r, h * 0.5f - r), new Vector2(-w * 0.5f + r, -h * 0.5f + r), new Vector2(w * 0.5f - r, -h * 0.5f + r) };
            for (int k = 0; k < 4; k++)
                for (int i = 0; i <= n; i++)
                {
                    float a = (k + i / (float)n) * Mathf.Pi * 0.5f;
                    l.Add(new Vector3(c[k].X + Mathf.Cos(a) * r, c[k].Y + Mathf.Sin(a) * r, z));
                }
            l.Add(l[0]);
            return l;
        }

        /// <summary>A belt round the waist (height h at y) with an optional buckle in front.</summary>
        static void Belt(MeshBuilder b, TorsoShape t, float y, float h, Color c, Color? buckle = null, float thick = 0.011f, float baseOff = 0f)
        {
            if (Rich && buckle is Color brass) { RichBelt(b, t, y, h, c, brass, thick, baseOff); return; }
            t.Layer(b, y - h * 0.5f, y + h * 0.5f, 0, Mathf.Tau, thick, c, baseOff, rows: 6, roundY: 0.6f);
            if (buckle is Color bc)
                using (b.PushXf(t.SurfaceXf(y, 0f, thick + baseOff)))
                {
                    b.Tube(RoundRect(h * 1.05f, h * 1.15f, h * 0.22f, -0.003f), 0.0048f, bc, 6, false);
                    b.Tube(new[] { new Vector3(-h * 0.4f, 0, -0.004f), new Vector3(h * 0.12f, 0, -0.006f) }, 0.0032f, bc.Darkened(0.1f), 5);
                }
        }

        static void Button(MeshBuilder b, TorsoShape t, float y, float a, float r, Color c, float lift = 0f)
        {
            using (b.PushXf(t.SurfaceXf(y, a, lift)))
            {
                if (Rich && r > 0.0075f)
                {
                    // a rim round a hollow with the thread in it
                    b.Cylinder(new Vector3(0, 0, 0.001f), new Vector3(0, 0, -r * 0.35f), r, r * 0.96f, c, 12);
                    b.Tube(Ring(new Vector3(0, 0, -r * 0.38f), r * 0.8f, Vector3.Forward, 12), r * 0.2f, c.Lightened(0.12f), 5, false);
                    foreach (float s in Sides) b.Sphere(new Vector3(s * r * 0.26f, 0, -r * 0.36f), r * 0.16f, c.Darkened(0.5f), 4, 6);
                    return;
                }
                b.Ellipsoid(new Vector3(0, 0, -r * 0.2f), new Vector3(r, r, r * 0.55f), c, 6, 12);
            }
        }

        /// <summary>Criss-cross laces between two rows of eyelets (half angle aw either side of the front) from y0 up to y1.</summary>
        static void Laces(MeshBuilder b, TorsoShape t, float y0, float y1, Func<float, float> aw, int n, Color c, float lift)
        {
            for (int i = 0; i < n; i++)
            {
                float ya = Mathf.Lerp(y0, y1, i / (float)n), yb = Mathf.Lerp(y0, y1, (i + 1) / (float)n);
                foreach (float s in Sides)
                {
                    var pts = new List<Vector3>();
                    for (int k = 0; k <= 6; k++)
                    {
                        float u = k / 6f;
                        float y = Mathf.Lerp(ya, yb, u), a = Mathf.Lerp(-s * aw(ya), s * aw(yb), u);
                        pts.Add(t.Point(y, a, lift + 0.003f + 0.002f * Mathf.Sin(u * Mathf.Pi)));
                    }
                    b.Tube(pts, 0.0032f, c, 5);
                }
            }
            for (int i = 0; i <= n; i++)
            {
                float y = Mathf.Lerp(y0, y1, i / (float)n);
                foreach (float s in Sides) Button(b, t, y, s * aw(y), 0.006f, Brass.Darkened(0.2f), lift);
            }
        }

        /// <summary>A sewn-on patch with stitches round it.</summary>
        static void Patch(MeshBuilder b, TorsoShape t, float y0, float y1, float a0, float a1, Color c, float baseOff)
        {
            t.Layer(b, y0, y1, a0, a1, 0.003f, c, baseOff, rows: 4, roundY: 0.25f, roundA: 0.25f);
            var st = c.Lightened(0.45f);
            int ny = 4, na = 4;
            for (int i = 0; i < ny; i++)
            {
                float y = Mathf.Lerp(y0 + 0.006f, y1 - 0.006f, (i + 0.5f) / ny);
                foreach (float a in new[] { a0 + 0.03f, a1 - 0.03f })
                    b.Tube(new[] { t.Point(y - 0.004f, a, baseOff + 0.004f), t.Point(y + 0.004f, a, baseOff + 0.004f) }, 0.0016f, st, 4);
            }
            for (int i = 0; i < na; i++)
            {
                float a = Mathf.Lerp(a0 + 0.03f, a1 - 0.03f, (i + 0.5f) / na);
                foreach (float y in new[] { y0 + 0.006f, y1 - 0.006f })
                    b.Tube(new[] { t.Point(y, a - 0.02f, baseOff + 0.004f), t.Point(y, a + 0.02f, baseOff + 0.004f) }, 0.0016f, st, 4);
            }
        }

        /// <summary>A little leather pouch hanging from the belt.</summary>
        static void Pouch(MeshBuilder b, TorsoShape t, float y, float a, Color c, float lift)
        {
            if (Rich) { RichPouch(b, t, y, a, c, lift); return; }
            using (b.PushXf(t.SurfaceXf(y, a, lift)))
            {
                b.RoundBox(new Vector3(0, -0.03f, -0.016f), new Vector3(0.062f, 0.068f, 0.032f), 0.014f, c);
                b.RoundBox(new Vector3(0, -0.01f, -0.031f), new Vector3(0.066f, 0.032f, 0.008f), 0.004f, c.Darkened(0.15f));
                b.Sphere(new Vector3(0, -0.022f, -0.036f), 0.006f, Brass, 4, 8);
            }
        }

        /// <summary>A bow at the back of the waist: two loops and two tails.</summary>
        static void Bow(MeshBuilder b, TorsoShape t, float y, Color c, float lift)
        {
            using (b.PushXf(t.SurfaceXf(y, Mathf.Pi, lift)))
            {
                foreach (float s in Sides)
                {
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, s * 0.35f), new Vector3(s * 0.038f, 0.01f, -0.012f))))
                        b.Ellipsoid(Vector3.Zero, new Vector3(0.038f, 0.024f, 0.012f), c, 8, 14);
                    var tail = MeshBuilder.Bezier(new Vector3(s * 0.008f, -0.005f, -0.01f), new Vector3(s * 0.02f, -0.03f, -0.014f), new Vector3(s * 0.03f, -0.06f, -0.01f), new Vector3(s * 0.04f, -0.09f, -0.012f), 6);
                    var w = new List<float>(); var d = new List<float>();
                    for (int i = 0; i <= 6; i++) { w.Add(0.016f + 0.004f * i / 6f); d.Add(0.0045f); }
                    b.Sweep(tail, w, d, c.Darkened(0.05f), 8, null, 4f);
                }
                b.Ellipsoid(new Vector3(0, 0.005f, -0.016f), new Vector3(0.016f, 0.016f, 0.012f), c.Darkened(0.08f), 6, 10);
            }
        }

        /// <summary>A gathered ruff or frill: a pleated ring at height y of radius r (tube radius tr).</summary>
        static void Ruff(MeshBuilder b, float y, float r, float tr, Color c, int pleats = 16, float sz = 0.92f)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= 12; i++) { float th = Mathf.Tau * i / 12f; prof.Add(new Vector2(r + Mathf.Cos(th) * tr, y + Mathf.Sin(th) * tr * 0.8f)); }
            b.Lathe(Vector3.Zero, prof, c, pleats * 4, sz, ripple: (ang, t) => 1f + 0.06f * Mathf.Cos(ang * pleats), colorAt: (i, j) => j % 4 == 2 ? c.Darkened(0.1f) : c);
        }

        static void Hem(MeshBuilder b, List<Vector3> hem, float r, Color c) => b.Tube(hem, r, c, 7, false);

        // ------------------------------------------------------------------ outfits

        static void RegisterOutfits()
        {
            Outfits.Add(new OutfitPart("tunic", Loc.N("Tunic"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td);
                var main = a.OutfitC; var trim = a.Outfit2C;
                BodyBase(b, t, main, a.PantsC, 0.02f);
                // a laced slit at the neck showing the linen undershirt
                Func<float, float> hw = y => Mathf.Lerp(0.03f, 0.26f, Mathf.Clamp((y - 0.31f) / 0.13f, 0f, 1f));
                t.Layer(b, 0.3f, 0.445f, 0, 0, 0.002f, Linen, rows: 8, cols: 10, roundY: 0.15f, roundA: 0.3f,
                    rangeA: (v, e) => (e < 0.5f ? -1f : 1f) * hw(Mathf.Lerp(0.3f, 0.445f, v)));
                foreach (float s in Sides)
                {
                    var edge = new List<(float, float)>();
                    for (int i = 0; i <= 6; i++) { float y = Mathf.Lerp(0.305f, 0.43f, i / 6f); edge.Add((y, s * (hw(y) + 0.012f))); }
                    t.Strip(b, edge, 0.018f, 0.005f, trim, 0.001f);
                }
                Laces(b, t, 0.32f, 0.4f, y => hw(y) + 0.004f, 2, Leather, 0.003f);
                if (Rich)
                {
                    Yoke(b, t, main.Darkened(0.12f));
                    Collar(b, t, trim, open: 0.3f, point: 0.022f, width: 0.026f);
                    // a band stitched down the front, a little star between every two pairs of threads
                    foreach (float s in Sides) Stitches(b, t, 0.11f, s * 0.16f, 0.3f, s * 0.13f, 9, trim, 0.0015f);
                    for (int i = 0; i < 3; i++) Stitched(b, t, 0.145f + i * 0.055f, 0f, 0.014f, 4, 0.45f, trim, 0.0015f);
                }
                else t.Ring(b, 0.433f, 0.004f, 0.011f, trim);
                // a short skirt with soft pleats and a trimmed hem, under a belt with a pouch
                t.Skirt(b, 0.07f, -0.155f, 1.32f, main, pleats: 10, pleatDepth: 0.055f);
                HemBand(b, t, trim, Rich ? Accent(trim, main) : trim, Motif.Diamonds);
                Belt(b, t, 0.068f, 0.04f, Leather, Brass);
                Pouch(b, t, 0.05f, 1.15f, LeatherDark, 0.011f);
            }) { Cuff = a => a.Outfit2C, Shoes = "boots" });

            Outfits.Add(new OutfitPart("dress", Loc.N("Dress"), (b, a, tw, td) =>
            {
                var t = Shape(tw * 0.95f, td, chest: 1.03f);
                var main = a.OutfitC; var acc = a.Outfit2C;
                BodyBase(b, t, main, main);
                // a square neckline over a white chemise with a frilled edge
                t.Layer(b, 0.36f, 0.445f, -0.85f, 0.85f, 0.002f, White, rows: 6, roundY: 0.2f, roundA: 0.2f);
                var edge = new List<Vector3>();
                for (int i = 0; i <= 14; i++) { float ang = Mathf.Lerp(-0.85f, 0.85f, i / 14f); edge.Add(t.Point(0.362f + 0.004f * Mathf.Sin(i * 1.7f), ang, 0.004f)); }
                b.Tube(edge, 0.008f, acc, 6);
                // a laced bodice panel
                t.Layer(b, 0.1f, 0.34f, -0.3f, 0.3f, 0.005f, acc, rows: 8, roundY: 0.2f, roundA: 0.25f, rangeA: (v, e) => (e < 0.5f ? -1f : 1f) * Mathf.Lerp(0.18f, 0.3f, v));
                Laces(b, t, 0.13f, 0.31f, y => Mathf.Lerp(0.1f, 0.18f, (y - 0.1f) / 0.24f), 3, White, 0.005f);
                if (Rich)
                {
                    // seams of the bodice, a frill round the neckline, a rosette at its middle, a flower on the sash
                    foreach (float s in Sides) { Stitches(b, t, 0.11f, s * 0.62f, 0.34f, s * 0.8f, 11, main.Lightened(0.35f), 0.0015f); Stitches(b, t, 0.11f, s * 0.42f, 0.335f, s * 0.42f, 11, White, 0.0055f); }
                    Frill(b, t, 0.366f, -0.9f, 0.9f, 0.02f, White, 14);
                    Rosette(b, t.SurfaceXf(0.352f, 0f, 0.012f), 0.02f, acc.Lightened(0.15f), Palette.Gold);
                    Seam(b, t, 0.113f, 0.0125f, acc.Lightened(0.4f)); Seam(b, t, 0.077f, 0.0125f, acc.Lightened(0.4f));
                }
                Belt(b, t, 0.095f, 0.045f, acc, thick: 0.012f);
                Bow(b, t, 0.095f, acc, 0.012f);
            })
            {
                BuildSkirt = (b, a, tw, td) =>
                {
                    var t = Shape(tw * 0.95f, td, chest: 1.03f);
                    var hem = t.Skirt(b, 0.1f, -0.365f, 1.85f, a.OutfitC, pleats: 12, pleatDepth: 0.06f, rows: 14, cols: Rich ? 84 : 64);
                    if (Rich)
                    {
                        HemBand(b, t, a.Outfit2C, Accent(a.Outfit2C, a.OutfitC), Motif.Flowers, h: 0.042f, every: 6);
                        // an overskirt, shorter, gathered up in swags with a bow at each
                        Swags(b, t, 0.1f, -0.15f, 1.5f, a.OutfitC.Lightened(0.1f), a.Outfit2C, White);
                    }
                    // a petticoat's lace peeking out below the hem
                    var lace = new List<Vector3>();
                    for (int i = 0; i < hem.Count; i++) lace.Add(new Vector3(hem[i].X * 0.975f, hem[i].Y - 0.012f + 0.004f * Mathf.Sin(i * 1.3f), hem[i].Z * 0.975f));
                    Hem(b, lace, 0.011f, White);
                    if (!Rich) Hem(b, hem, 0.012f, a.Outfit2C);
                },
                Legs = a => a.SkinC, PuffSleeves = true, Forearm = a => a.SkinC, Cuff = a => a.Outfit2C, Shoes = "shoes",
            });

            Outfits.Add(new OutfitPart("apron", Loc.N("Apron Dress"), (b, a, tw, td) =>
            {
                var t = Shape(tw * 0.95f, td, chest: 1.03f);
                var main = a.OutfitC;
                BodyBase(b, t, main, main);
                if (Rich) Collar(b, t, White, open: 0.12f, point: 0.012f, width: 0.04f);
                else t.Ring(b, 0.433f, 0.004f, 0.016f, White);
                // the apron's bib, straps over the shoulders and a tie at the waist
                t.Layer(b, 0.12f, 0.33f, -0.42f, 0.42f, 0.007f, White, rows: 8, roundY: 0.15f, roundA: 0.15f);
                foreach (float s in Sides)
                {
                    t.Strip(b, new List<(float, float)> { (0.325f, s * 0.36f), (0.375f, s * 0.48f), (0.405f, s * 0.95f), (0.405f, s * 1.9f), (0.36f, s * 2.4f), (0.12f, s * 2.75f) }, 0.024f, 0.005f, White, 0.002f);
                    Button(b, t, 0.31f, s * 0.34f, 0.008f, Brass, 0.008f);
                }
                if (Rich)
                {
                    // flowers embroidered on the bib, a frill along the straps, the edges sewn
                    Stitches(b, t, 0.318f, -0.36f, 0.318f, 0.36f, 12, a.Outfit2C, 0.0085f);
                    foreach (float s in Sides) { Stitches(b, t, 0.13f, s * 0.37f, 0.31f, s * 0.37f, 10, a.Outfit2C, 0.0085f); StrapFrill(b, t, s, White); }
                    Posy(b, t, 0.225f, 0f, 0.05f, main, a.Outfit2C, 0.0085f);
                }
                Belt(b, t, 0.1f, 0.035f, White, thick: 0.01f);
                Bow(b, t, 0.1f, White, 0.01f);
            })
            {
                BuildSkirt = (b, a, tw, td) =>
                {
                    var t = Shape(tw * 0.95f, td, chest: 1.03f);
                    t.Skirt(b, 0.1f, -0.365f, 1.85f, a.OutfitC, pleats: 12, pleatDepth: 0.06f, rows: 14, cols: Rich ? 84 : 64);
                    HemBand(b, t, a.OutfitC.Darkened(0.2f), Accent(a.OutfitC.Darkened(0.2f), White), Motif.Zigzag, h: 0.036f, every: 4);
                    // the apron over the front of the skirt, with a lace hem
                    var ah = t.Skirt(b, 0.1f, -0.28f, 1.85f, White, pleats: 6, pleatDepth: 0.03f, rows: 10, cols: 24, a0: -1.05f, a1: 1.05f, off: 0.014f, inner: White.Darkened(0.2f));
                    if (Rich)
                    {
                        HemBand(b, t, White, a.Outfit2C, Motif.Flowers, h: 0.034f, every: 3);
                        // two pockets with a turned edge
                        foreach (float s in Sides) SkirtPocket(b, t, s * 0.5f, 0.42f, White.Darkened(0.05f), a.Outfit2C);
                    }
                    else Hem(b, ah, 0.008f, White.Darkened(0.06f));
                },
                Legs = a => a.SkinC, Sleeve = a => a.Outfit2C, Cuff = a => White, Shoes = "shoes",
            });

            Outfits.Add(new OutfitPart("robe", Loc.N("Robe"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td, hips: 1.04f);
                var main = a.OutfitC; var acc = a.Outfit2C;
                BodyBase(b, t, main, main);
                // a cowl round the neck and the hood lying on the back, lined inside
                t.Ring(b, 0.425f, 0.012f, 0.026f, main.Darkened(0.04f), 40, ang => -0.02f * (1f - Mathf.Cos(ang)) * 0.5f, ang => 0.01f * (1f - Mathf.Cos(ang)));
                t.Layer(b, 0.2f, 0.42f, Mathf.Pi - 0.95f, Mathf.Pi + 0.95f, 0.034f, main.Darkened(0.05f), rows: 10, roundY: 0.5f, roundA: 0.5f,
                    rangeA: (v, e) => Mathf.Pi + (e < 0.5f ? -1f : 1f) * Mathf.Lerp(0.35f, 0.95f, Mathf.Sqrt(v)));
                t.Layer(b, 0.33f, 0.43f, Mathf.Pi - 0.6f, Mathf.Pi + 0.6f, 0.003f, main.Darkened(0.4f), 0.032f, rows: 5, roundY: 0.4f, roundA: 0.4f);
                if (Rich)
                {
                    // a stole down the front with stars and moons on it, a brooch where it meets
                    foreach (float s in Sides)
                    {
                        t.Layer(b, 0.1f, 0.4f, 0, 0, 0.006f, acc, rows: 10, cols: 6, roundY: 0.05f, roundA: 0.25f, rangeA: (v, e) => s * (0.16f + 0.12f * v) + (e - 0.5f) * 0.3f);
                        for (int i = 0; i < 4; i++) Stitched(b, t, 0.14f + i * 0.065f, s * (0.175f + 0.026f * i), i % 2 == 0 ? 0.013f : 0.009f, i % 2 == 0 ? 5 : 4, 0.42f, Accent(acc, main), 0.007f);
                    }
                    Rosette(b, t.SurfaceXf(0.392f, 0f, 0.03f), 0.022f, Palette.Gold, acc);
                }
                // a rope belt, knotted, its ends hanging with tassels
                t.Ring(b, 0.085f, 0.006f, 0.013f, acc);
                var knot = t.Point(0.085f, -0.45f, 0.02f);
                b.Sphere(knot, 0.022f, acc.Darkened(0.06f), 8, 12);
                for (int k = 0; k < 2; k++)
                {
                    var p0 = knot + new Vector3(0.01f * k, -0.015f, -0.01f);
                    var end = p0 + new Vector3(0.015f + 0.02f * k, -0.17f - 0.04f * k, -0.03f);
                    b.Tube(MeshBuilder.Bezier(p0, p0 + new Vector3(0, -0.05f, -0.02f), end + new Vector3(0, 0.05f, 0), end, 8), 0.009f, acc, 6);
                    b.Cylinder(end, end + new Vector3(0, -0.045f, 0), 0.012f, 0.02f, acc.Darkened(0.1f), 10);
                }
            })
            {
                BuildSkirt = (b, a, tw, td) =>
                {
                    var t = Shape(tw, td, hips: 1.04f);
                    t.Skirt(b, 0.1f, -0.385f, 1.6f, a.OutfitC, pleats: 7, pleatDepth: 0.09f, rows: 14, cols: Rich ? 84 : 64);
                    HemBand(b, t, a.Outfit2C, Accent(a.Outfit2C, a.OutfitC), Motif.Stars, h: 0.045f, every: 6);
                },
                WideSleeves = true, Legs = a => a.OutfitC, Cuff = a => a.Outfit2C, Shoes = "slippers",
            });

            Outfits.Add(new OutfitPart("armor", Loc.N("Armor"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td, chest: 1.06f, folds: 0f);
                var mail = Palette.Metal[1].Lightened(0.08f); var steel = Palette.Metal[0];
                var main = a.OutfitC; var acc = a.Outfit2C;
                WithPattern(b, "chainmail", () =>
                {
                    BodyBase(b, t, mail, mail);
                    t.Skirt(b, 0.06f, -0.14f, 1.25f, mail, pleats: 8, pleatDepth: 0.03f);
                });
                // a tabard over the mail, front and back, with an emblem
                foreach (float back in new[] { 0f, Mathf.Pi })
                {
                    t.Layer(b, 0.0f, 0.4f, back - 0.62f, back + 0.62f, 0.006f, main, rows: 10, roundY: 0.1f, roundA: 0.12f,
                        rangeA: (v, e) => back + (e < 0.5f ? -1f : 1f) * Mathf.Lerp(0.62f, 0.42f, Mathf.Clamp((v - 0.8f) / 0.2f, 0f, 1f)));
                    var th = t.Skirt(b, 0.04f, -0.16f, 1.3f, main, pleats: 3, pleatDepth: 0.02f, rows: 8, cols: 16, a0: back - 0.62f, a1: back + 0.62f, off: 0.022f);
                    if (Rich) HemBand(b, t, acc, Accent(acc, main), Motif.Diamonds, h: 0.026f, every: 3);
                    else Hem(b, th, 0.009f, acc);
                    foreach (float s in Sides) Stitches(b, t, 0.03f, back + s * 0.56f, 0.34f, back + s * 0.56f, 14, acc, 0.0075f, 0.0022f);
                }
                // the emblem: a shield with a stripe
                t.Layer(b, 0.17f, 0.33f, -0.25f, 0.25f, 0.004f, acc, 0.006f, rows: 10, roundY: 0.12f, roundA: 0.2f,
                    rangeA: (v, e) => (e < 0.5f ? -1f : 1f) * 0.25f * Mathf.Sqrt(Mathf.Clamp(v * 1.6f, 0.02f, 1f)));
                t.Layer(b, 0.19f, 0.32f, -0.05f, 0.05f, 0.003f, main.Lightened(0.25f), 0.01f, rows: 6, roundY: 0.15f, roundA: 0.4f);
                // a steel gorget at the neck
                var gorget = new List<Vector2> { new(0.064f, TorsoH + 0.035f), new(0.072f, TorsoH + 0.02f), new(0.11f, TorsoH - 0.006f), new(0.13f, TorsoH - 0.03f), new(0.12f, TorsoH - 0.036f) };
                b.Lathe(Vector3.Zero, gorget, steel, 24, 0.9f, colorAt: (i, j) => i <= 1 ? steel.Lightened(0.12f) : steel);
                if (Rich)
                {
                    // rivets round the gorget, a crown over the shield
                    for (int i = 0; i < 12; i++) { float ang = Mathf.Tau * i / 12f; b.Sphere(new Vector3(Mathf.Sin(ang) * 0.117f, TorsoH - 0.014f, -Mathf.Cos(ang) * 0.106f), 0.0055f, Brass, 4, 8); }
                    for (int i = -1; i <= 1; i++) Stitched(b, t, 0.345f + (i == 0 ? 0.006f : 0f), i * 0.1f, 0.012f, 2, 0.5f, Palette.Gold, 0.007f);
                    foreach (float s in Sides) Stitched(b, t, 0.25f, s * 0.14f, 0.014f, 4, 0.4f, Palette.Gold, 0.0105f);
                }
                Belt(b, t, 0.04f, 0.042f, Leather, Brass, baseOff: 0.006f);
            })
            {
                Sleeve = a => Palette.Metal[1].Lightened(0.08f), SleevePattern = "chainmail", Pauldrons = true, Forearm = a => Palette.Metal[0],
                Hand = a => Palette.Hex("#5a4636"), Cuff = a => Palette.Metal[0].Lightened(0.1f), Legs = a => Palette.Metal[1].Lightened(0.08f), LegPattern = "chainmail",
                Shoes = "sabatons",
            });

            Outfits.Add(new OutfitPart("vest", Loc.N("Shirt & Vest"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td);
                var shirt = a.Outfit2C; var vest = a.OutfitC;
                BodyBase(b, t, shirt, a.PantsC, 0.03f);
                // the vest: open in a V at the front, with trimmed edges and buttons
                Func<float, float> open = y => Mathf.Lerp(0.07f, 0.62f, Mathf.Clamp((y - 0.17f) / 0.25f, 0f, 1f));
                t.Layer(b, 0.02f, 0.418f, 0, 0, 0.009f, vest, rows: 14, cols: 48, roundY: 0.12f, roundA: 0.04f,
                    rangeA: (v, e) => e < 0.5f ? open(Mathf.Lerp(0.02f, 0.418f, v)) : Mathf.Tau - open(Mathf.Lerp(0.02f, 0.418f, v)));
                foreach (float s in Sides)
                {
                    var edge = new List<(float, float)>();
                    for (int i = 0; i <= 8; i++) { float y = Mathf.Lerp(0.04f, 0.41f, i / 8f); edge.Add((y, s * (open(y) + 0.012f))); }
                    t.Strip(b, edge, 0.012f, 0.004f, vest.Darkened(0.22f), 0.008f);
                }
                for (int i = 0; i < 3; i++) Button(b, t, 0.08f + i * 0.055f, -(open(0.08f + i * 0.055f) + 0.045f), 0.009f, Brass, 0.009f);
                if (Rich)
                {
                    // a turned collar, a scarf knotted under it, a watch pocket with its chain, seams
                    Collar(b, t, shirt.Darkened(0.03f), open: 0.22f, point: 0.03f, width: 0.03f);
                    Neckerchief(b, t, Accent(vest, shirt));
                    t.Layer(b, 0.115f, 0.165f, 0.62f, 0.98f, 0.0035f, vest.Darkened(0.12f), 0.009f, rows: 4, roundY: 0.2f, roundA: 0.2f);
                    Stitches(b, t, 0.159f, 0.65f, 0.159f, 0.95f, 5, vest.Lightened(0.4f), 0.013f);
                    var chain = new List<Vector3>();
                    for (int i = 0; i <= 10; i++) { float u = i / 10f; chain.Add(t.Point(Mathf.Lerp(0.16f, 0.135f, u) - 0.035f * Mathf.Sin(u * Mathf.Pi), Mathf.Lerp(0.78f, 0.12f, u), 0.013f)); }
                    b.Tube(chain, 0.0032f, Palette.Gold, 5);
                    foreach (float s in Sides) Stitches(b, t, 0.06f, s * 1.5f, 0.36f, s * 1.35f, 12, vest.Lightened(0.3f), 0.0095f);
                }
                // the shirt's pointed collar
                else foreach (float s in Sides)
                    using (b.PushXf(t.SurfaceXf(0.415f, s * 0.3f, 0.004f)))
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, s * 0.75f), Vector3.Zero)))
                        b.Ellipsoid(new Vector3(0, -0.012f, -0.003f), new Vector3(0.026f, 0.04f, 0.006f), shirt.Darkened(0.04f), 6, 12);
                Belt(b, t, 0.03f, 0.04f, Leather, Brass, baseOff: 0.002f);
            }) { Sleeve = a => a.Outfit2C, Cuff = a => a.Outfit2C.Darkened(0.1f), Shoes = "boots" });

            Outfits.Add(new OutfitPart("noble", Loc.N("Doublet"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td, chest: 1.05f);
                var main = a.OutfitC; var acc = a.Outfit2C; var gold = Palette.Gold;
                WithPattern(b, "quilt", () =>
                {
                    BodyBase(b, t, main, a.PantsC, 0.0f);
                    t.Skirt(b, 0.05f, -0.09f, 1.35f, main, pleats: 8, pleatDepth: 0.05f, rows: 8);
                    b.Use(Mat.Toon);
                    HemBand(b, t, acc, gold, Motif.Diamonds, h: 0.026f);
                });
                if (Rich)
                {
                    // wings over the shoulders, a chain of office with its medal, gold cord along the seams
                    foreach (float s in Sides)
                    {
                        var wing = new List<Vector3>();
                        for (int i = 0; i <= 8; i++) { float u = i / 8f; wing.Add(t.Point(0.39f - 0.055f * Mathf.Abs(u - 0.5f) * 2f, s * Mathf.Lerp(0.95f, 2.2f, u), 0.012f)); }
                        b.Tube(wing, 0.014f, acc, 8);
                        b.Tube(wing.ConvertAll(p => p + new Vector3(s * 0.012f, 0.004f, 0)), 0.004f, gold, 5);
                        t.Strip(b, new List<(float, float)> { (0.04f, s * 0.55f), (0.2f, s * 0.5f), (0.4f, s * 0.75f) }, 0.008f, 0.004f, gold, 0.002f, 5);
                    }
                    for (int i = 0; i < 17; i++)
                    {
                        float u = i / 16f * 2f - 1f;
                        var p = t.Point(0.285f + 0.115f * Mathf.Pow(Mathf.Abs(u), 1.6f), u * 1.05f, 0.011f);
                        b.Sphere(p, i % 2 == 0 ? 0.0095f : 0.0065f, i % 2 == 0 ? gold : acc.Lightened(0.2f), 6, 8);
                    }
                    Rosette(b, t.SurfaceXf(0.268f, 0f, 0.013f), 0.024f, gold, Palette.Hex("#d9374a"));
                }
                // a placket of the accent colour with gold buttons, a lace ruff
                t.Layer(b, 0.04f, 0.43f, -0.11f, 0.11f, 0.005f, acc, rows: 8, roundY: 0.06f, roundA: 0.35f);
                for (int i = 0; i < 5; i++) Button(b, t, 0.08f + i * 0.068f, 0f, 0.011f, gold, 0.006f);
                Ruff(b, TorsoH + 0.016f, 0.082f, 0.026f, White, 18);
                Belt(b, t, 0.045f, 0.024f, gold.Darkened(0.15f), thick: 0.008f);
            }) { PuffSleeves = true, Puff = a => a.Outfit2C, Cuff = a => White, Shoes = "shoes" });

            Outfits.Add(new OutfitPart("farmer", Loc.N("Overalls"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td);
                var shirt = a.Outfit2C; var denim = a.OutfitC;
                BodyBase(b, t, shirt, denim, 0.05f);
                // the overalls: trousers up to the waist, a bib with a pocket, straps over the shoulders
                t.Layer(b, -0.05f, 0.19f, 0, Mathf.Tau, 0.008f, denim, rows: 6, roundY: 0.12f);
                t.Layer(b, 0.16f, 0.33f, -0.46f, 0.46f, 0.008f, denim, rows: 8, roundY: 0.12f, roundA: 0.12f);
                Patch(b, t, 0.21f, 0.29f, -0.2f, 0.2f, denim.Darkened(0.12f), 0.008f);
                Patch(b, t, 0.0f, 0.09f, 0.42f, 0.88f, shirt.Lerp(denim, 0.5f).Darkened(0.1f), 0.008f);
                foreach (float s in Sides)
                {
                    t.Strip(b, new List<(float, float)> { (0.325f, s * 0.37f), (0.37f, s * 0.5f), (0.4f, s * 0.95f), (0.4f, s * 1.9f), (0.35f, s * 2.4f), (0.18f, s * 2.72f) }, 0.03f, 0.006f, denim, 0.002f);
                    Button(b, t, 0.315f, s * 0.36f, 0.011f, Brass, 0.012f);
                }
                if (Rich)
                {
                    // double seams, a red scarf, an ear of wheat in the bib's pocket, a cloth hanging from the hip
                    var thread = Palette.Hex("#e9b765");
                    foreach (float s in Sides) { Stitches(b, t, 0.18f, s * 0.42f, 0.32f, s * 0.42f, 8, thread, 0.0092f); Stitches(b, t, -0.03f, s * 1.57f, 0.18f, s * 1.57f, 12, thread, 0.0092f); }
                    Stitches(b, t, 0.322f, -0.38f, 0.322f, 0.38f, 12, thread, 0.0092f);
                    Stitches(b, t, 0.176f, 0.5f, 0.176f, Mathf.Tau - 0.5f, 42, thread, 0.0092f);
                    Collar(b, t, shirt.Darkened(0.05f), open: 0.24f, point: 0.024f, width: 0.028f);
                    Neckerchief(b, t, Accent(denim, shirt));
                    var ear = t.Point(0.292f, 0.12f, 0.014f);
                    b.Tube(new[] { ear + Vector3.Down * 0.03f, ear + new Vector3(0.004f, 0.03f, -0.004f), ear + new Vector3(0.012f, 0.055f, -0.01f) }, 0.0025f, Palette.Straw, 5);
                    for (int i = 0; i < 7; i++)
                        b.Ellipsoid(ear + new Vector3(0.006f + 0.0016f * i + (i % 2 == 0 ? 0.006f : -0.005f), 0.03f + 0.0058f * i, -0.007f - 0.001f * i), new Vector3(0.0055f, 0.0085f, 0.0055f), Palette.Straw.Lightened(0.05f), 5, 7);
                }
            }) { Sleeve = a => a.Outfit2C, Forearm = a => a.SkinC, Cuff = a => a.Outfit2C.Darkened(0.06f), Legs = a => a.OutfitC, RolledCuffs = true, Shoes = "boots" });

            Outfits.Add(new OutfitPart("smith", Loc.N("Smith's Apron"), (b, a, tw, td) =>
            {
                var t = Shape(tw, td, chest: 1.04f);
                var shirt = a.OutfitC; var hide = Leather.Lerp(a.Outfit2C, 0.15f);
                BodyBase(b, t, shirt, a.PantsC, 0.03f);
                t.Ring(b, 0.433f, 0.004f, 0.01f, shirt.Darkened(0.1f));
                // a heavy leather apron: bib, neck strap, ties, and a long front hanging to the knees
                t.Layer(b, 0.06f, 0.35f, -0.5f, 0.5f, 0.01f, hide, rows: 10, roundY: 0.1f, roundA: 0.1f, rangeA: (v, e) => (e < 0.5f ? -1f : 1f) * Mathf.Lerp(0.55f, 0.42f, v));
                t.Ring(b, 0.43f, 0.006f, 0.008f, hide.Darkened(0.1f));
                t.Ring(b, 0.07f, 0.01f, 0.007f, hide.Darkened(0.15f));
                var hem = t.Skirt(b, 0.07f, -0.27f, 1.3f, hide, pleats: 3, pleatDepth: 0.015f, rows: 10, cols: 20, a0: -1.0f, a1: 1.0f, off: 0.012f);
                Hem(b, hem, 0.006f, hide.Darkened(0.15f));
                Patch(b, t, 0.2f, 0.29f, -0.18f, 0.18f, hide.Darkened(0.1f), 0.01f);
                if (Rich)
                {
                    // rivets at the bib's corners, seams, a hammer and tongs in the loops of a belt, scorch marks
                    foreach (float s in Sides)
                    {
                        Button(b, t, 0.332f, s * 0.35f, 0.0095f, Brass, 0.0105f); Button(b, t, 0.09f, s * 0.44f, 0.0095f, Brass, 0.0105f);
                        Stitches(b, t, 0.1f, s * 0.49f, 0.32f, s * 0.4f, 11, hide.Lightened(0.35f), 0.0108f);
                    }
                    Collar(b, t, shirt.Darkened(0.08f), open: 0.2f, point: 0.02f, width: 0.03f);
                    Belt(b, t, 0.07f, 0.036f, LeatherDark, Brass, thick: 0.009f, baseOff: 0.011f);
                    using (b.PushXf(t.SurfaceXf(0.05f, 1.35f, 0.026f)))
                    {
                        b.Cylinder(new Vector3(0, 0.04f, -0.008f), new Vector3(0, -0.12f, -0.012f), 0.0085f, 0.0095f, Palette.WoodLight, 8);
                        using (b.Of(Finish.Metal)) { b.RoundBox(new Vector3(0, 0.05f, -0.01f), new Vector3(0.068f, 0.03f, 0.03f), 0.006f, Palette.Iron); b.Cylinder(new Vector3(0.03f, 0.05f, -0.01f), new Vector3(0.042f, 0.05f, -0.01f), 0.017f, 0.018f, Palette.Iron.Lightened(0.15f), 10); }
                        b.RoundBox(new Vector3(0, -0.005f, -0.012f), new Vector3(0.034f, 0.022f, 0.03f), 0.004f, LeatherDark, 1);
                    }
                }
            }) { Forearm = a => a.SkinC, Cuff = a => a.OutfitC.Darkened(0.1f), Hand = a => Palette.Hex("#7a5236"), Shoes = "boots" });
        }
    }
}
