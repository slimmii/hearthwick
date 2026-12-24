// Arms, hands, legs and footwear, built per pivot of the rig (shoulder, elbow, hip, knee, ankle) so joints bend without
// seams: every joint has one ball (on the lower segment) that the upper segment's end sinks into.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        public const float UpperArmLen = 0.125f, ForearmLen = 0.112f, ThighLen = Model.Stride.Thigh, ShinLen = Model.Stride.Shin;
        public const float ArmR = 0.05f, ElbowR = 0.046f, WristR = 0.04f, ThighR = 0.07f, KneeR = 0.064f, AnkleR = 0.056f;
        /// <summary>The sole's height under the ankle pivot when the leg is straight (hip pivot at HipY + 0.02).</summary>
        public const float SoleY = -(HipY + 0.02f - ThighLen - ShinLen);

        static void Taper(MeshBuilder b, Vector3 a, Vector3 c, float ra, float rc, Color col, int seg = 14) => b.Cylinder(a, c, ra, rc, col, seg, false, false);

        /// <summary>Builds with a ProcTex pattern material (null: plain), back to the plain toon material after.</summary>
        static void Patterned(MeshBuilder b, string pattern, Action build)
        {
            if (pattern == null) { build(); return; }
            float uv = b.UvScale;
            b.Use(Mat.Pattern(pattern));
            b.UvScale = ProcTex.Metres(pattern);
            build();
            b.UvScale = uv;
            b.Use(Mat.Toon);
        }

        /// <summary>The upper arm, hanging from the shoulder pivot: a shoulder ball and the sleeve down to the elbow.</summary>
        public static void BuildUpperArm(MeshBuilder b, Appearance a, OutfitPart o, int side)
        {
            if (o == DwarfWear) { DwarfUpperArm(b, a, side); return; }
            var sleeve = o.Sleeve(a);
            var fore = o.Forearm?.Invoke(a);
            if (a.Elf != null) BuildElfSleeve(b, a, wrist: false);
            Patterned(b, o.SleevePattern, () => b.Sphere(Vector3.Zero, ArmR + 0.004f, sleeve, 10, 16));
            if (o.Pauldrons)
            {
                // two overlapping plates over the shoulder
                var m = Palette.Metal[0];
                var dome = new List<Vector2> { new(0f, 0.078f), new(0.04f, 0.072f), new(0.068f, 0.045f), new(0.08f, 0.0f), new(0.082f, -0.03f), new(0.07f, -0.034f) };
                b.Lathe(new Vector3(side * 0.008f, 0, 0), dome, m, 20, colorAt: (i, j) => i == 0 ? m.Lightened(0.15f) : m);
                var lame = new List<Vector2> { new(0.074f, -0.02f), new(0.078f, -0.032f), new(0.074f, -0.07f), new(0.062f, -0.074f) };
                b.Lathe(Vector3.Zero, lame, Palette.Metal[1], 20);
                for (int k = 0; k < 3; k++)
                {
                    float ang = (k - 1) * 0.6f;
                    b.Sphere(new Vector3(side * Mathf.Sin(ang + side * 1.4f) * 0.079f + side * 0.008f, -0.012f, -Mathf.Cos(ang + side * 1.4f) * 0.079f), 0.007f, Brass, 4, 8);
                }
            }
            else if (o.PuffSleeves)
            {
                var puff = o.Puff?.Invoke(a) ?? sleeve;
                // a gathered puff over the shoulder
                b.Blob(new Vector3(0, -0.035f, 0), d =>
                {
                    float ang = Mathf.Atan2(d.X, d.Z);
                    return 0.078f * (1f + 0.06f * Mathf.Cos(ang * 7f)) * (d.Y < 0 ? 1f + d.Y * 0.18f : 1f);
                }, puff, 12, 28, d => puff.Darkened(0.1f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.X, d.Z) * 3.5f)), 4f)));
            }
            if (fore.HasValue && !o.WideSleeves)
            {
                // a short sleeve with a hem, bare (or other) arm below
                float yh = -UpperArmLen * 0.55f;
                if (Rich) Cloth(b, 0f, yh, ArmR + 0.004f, ArmR + 0.004f, sleeve, yh * 0.5f, side);
                else Taper(b, Vector3.Zero, new Vector3(0, yh, 0), ArmR + 0.004f, ArmR + 0.002f, sleeve);
                b.Tube(Ring(new Vector3(0, yh, 0), ArmR + 0.003f, Vector3.Up), 0.009f, (o.Cuff?.Invoke(a) ?? sleeve.Darkened(0.1f)), 6, false);
                Taper(b, new Vector3(0, yh + 0.01f, 0), new Vector3(0, -UpperArmLen, 0), ArmR - 0.004f, ElbowR - 0.003f, fore.Value);
            }
            else if (Rich && o.SleevePattern == null && sleeve != a.SkinC) Cloth(b, 0f, -UpperArmLen, ArmR + 0.002f, ElbowR, sleeve, -UpperArmLen, side);
            else Patterned(b, o.SleevePattern, () => Taper(b, Vector3.Zero, new Vector3(0, -UpperArmLen, 0), ArmR, ElbowR - 0.002f, sleeve));
        }

        /// <summary>The forearm from the elbow pivot: the elbow ball, the forearm, a cuff and the hand.</summary>
        public static void BuildForearm(MeshBuilder b, Appearance a, OutfitPart o, int side)
        {
            if (o == DwarfWear) { DwarfForearm(b, a, side); return; }
            var sleeve = o.Sleeve(a);
            var fore = o.WideSleeves ? sleeve : o.Forearm?.Invoke(a) ?? sleeve;
            var wrist = new Vector3(0, -ForearmLen, 0);
            if (a.Elf != null) BuildElfSleeve(b, a, wrist: true);
            Patterned(b, o.Forearm == null ? o.SleevePattern : null, () =>
            {
                b.Sphere(Vector3.Zero, ElbowR, fore, 10, 16);
                if (Rich && o.Forearm == null && o.SleevePattern == null && !o.WideSleeves && fore != a.SkinC) Cloth(b, 0f, -ForearmLen, ElbowR, WristR + 0.003f, fore, 0f, side + 3);
                else Taper(b, Vector3.Zero, wrist, ElbowR, WristR, fore);
            });
            if (o.WideSleeves)
            {
                // a bell sleeve: flares to an open cuff with a trim, the inside dark
                var prof = new List<Vector2> { new(ElbowR - 0.004f, 0.0f), new(ElbowR + 0.01f, -0.05f), new(0.078f, -ForearmLen + 0.005f), new(0.088f, -ForearmLen - 0.02f) };
                b.Lathe(Vector3.Zero, prof, sleeve, 20, doubleSided: true, backColorAt: (i, j) => sleeve.Darkened(0.45f));
                b.Tube(Ring(new Vector3(0, -ForearmLen - 0.02f, 0), 0.088f, Vector3.Up), 0.009f, o.Cuff?.Invoke(a) ?? a.Outfit2C, 6, false);
                // the wrist inside, in skin, so the hand never floats
                Taper(b, wrist + new Vector3(0, 0.03f, 0), wrist, WristR - 0.006f, WristR - 0.006f, a.SkinC, 10);
            }
            else if (o.Cuff != null)
            {
                var cuff = o.Cuff(a);
                var prof = new List<Vector2> { new(WristR + 0.002f, -ForearmLen + 0.04f), new(WristR + 0.012f, -ForearmLen + 0.03f), new(WristR + 0.014f, -ForearmLen + 0.004f), new(WristR + 0.003f, -ForearmLen - 0.004f) };
                b.Lathe(Vector3.Zero, prof, cuff, 16);
                if (Rich)
                {
                    // sewn along its edge and buttoned at the outside
                    b.Tube(Ring(new Vector3(0, -ForearmLen + 0.026f, 0), WristR + 0.0138f, Vector3.Up), 0.0016f, cuff.Luminance > 0.55f ? cuff.Darkened(0.28f) : cuff.Lightened(0.35f), 4, false);
                    b.Ellipsoid(new Vector3(side * (WristR + 0.013f), -ForearmLen + 0.014f, 0), new Vector3(0.0035f, 0.0062f, 0.0062f), Brass, 5, 8);
                }
            }
            using (b.PushXf(wrist)) BuildHand(b, o.Hand(a), side);
        }

        /// <summary>A mitten hand under the wrist: a soft paddle (palm toward the body) and a thumb pointing forward.</summary>
        public static void BuildHand(MeshBuilder b, Color c, int side)
        {
            using var _ = b.Of(Finish.Leather);        // (gloves; a bare hand is skin by its colour)
            if (Rich) { Fingers(b, c, side); return; }
            b.SuperEllipsoid(new Vector3(0, -0.05f, -0.004f), new Vector3(0.037f, 0.058f, 0.05f), 2.5f, 2.3f, c, 12, 18);
            var root = new Vector3(-side * 0.014f, -0.026f, -0.024f);
            var pts = MeshBuilder.Bezier(root, root + new Vector3(-side * 0.01f, -0.002f, -0.026f), root + new Vector3(-side * 0.014f, -0.018f, -0.044f), root + new Vector3(-side * 0.01f, -0.034f, -0.05f), 8);
            var w = new List<float>(); var d = new List<float>();
            for (int i = 0; i <= 8; i++) { float t = i / 8f; float k = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(0f, t - 0.55f) / 0.45f, 2f))); w.Add(0.019f * k); d.Add(0.0175f * k); }
            b.Sweep(pts, w, d, c, 10, null, 2f);
        }

        /// <summary>The thigh from the hip pivot: a hip ball (inside the body) and the thigh down to the knee.</summary>
        public static void BuildThigh(MeshBuilder b, Appearance a, OutfitPart o, int side)
        {
            if (o == DwarfWear) { DwarfThigh(b, a); return; }
            var c = o.Legs(a);
            Patterned(b, o.LegPattern, () =>
            {
                b.Sphere(Vector3.Zero, ThighR, c, 10, 16);
                if (Rich && o.LegPattern == null && c != a.SkinC) Cloth(b, 0f, -ThighLen, ThighR, KneeR, c, -ThighLen, side + 5);
                else Taper(b, Vector3.Zero, new Vector3(0, -ThighLen, 0), ThighR, KneeR - 0.002f, c);
            });
        }

        /// <summary>The shin from the knee pivot: the knee ball, the shin, and the top of the footwear (boot shafts, cuffs).</summary>
        public static void BuildShin(MeshBuilder b, Appearance a, OutfitPart o, int side)
        {
            if (o == DwarfWear) { DwarfShin(b, a, side); return; }
            var legs = o.Legs(a);
            var c = o.Shin?.Invoke(a) ?? legs;
            var ankle = new Vector3(0, -ShinLen, 0);
            Patterned(b, o.Shin == null ? o.LegPattern : null, () =>
            {
                b.Sphere(Vector3.Zero, KneeR, c, 10, 16);
                if (Rich && o.Shin == null && o.LegPattern == null && c != a.SkinC) Cloth(b, 0f, -ShinLen, KneeR, AnkleR + 0.004f, c, -ShinLen * 0.7f, side + 7);
                else Taper(b, Vector3.Zero, ankle, KneeR, AnkleR, c);
            });
            var shoe = a.ShoeC;
            switch (o.Shoes)
            {
                case "boots" when Rich:
                {
                    using var _ = b.Of(Finish.Leather);
                    // the shaft in soft creases, a strap with a buckle round it, a cuff turned down with a scalloped edge
                    float y0 = -ShinLen;
                    var shaft = new List<Vector2> { new(AnkleR + 0.003f, y0 - 0.03f), new(AnkleR + 0.013f, y0 - 0.008f), new(AnkleR + 0.0095f, y0 + 0.006f), new(AnkleR + 0.0145f, y0 + 0.022f), new(AnkleR + 0.012f, y0 + 0.036f), new(AnkleR + 0.0155f, y0 + 0.056f), new(AnkleR + 0.014f, y0 + 0.07f) };
                    b.Lathe(Vector3.Zero, shaft, shoe, 18, colorAt: (i, j) => i % 2 == 0 ? shoe.Darkened(0.08f) : shoe);
                    var strap = new List<Vector2> { new(AnkleR + 0.011f, y0 + 0.003f), new(AnkleR + 0.02f, y0 + 0.006f), new(AnkleR + 0.02f, y0 + 0.021f), new(AnkleR + 0.011f, y0 + 0.024f) };
                    b.Lathe(Vector3.Zero, strap, shoe.Darkened(0.28f), 18);
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, side * -Mathf.Pi * 0.5f), new Vector3(side * (AnkleR + 0.021f), y0 + 0.0135f, 0))))
                        b.Tube(RoundRect(0.024f, 0.027f, 0.005f, -0.002f, 2), 0.0036f, Brass, 5, false);
                    var turned = new List<Vector2> { new(AnkleR + 0.012f, y0 + 0.071f), new(AnkleR + 0.021f, y0 + 0.077f), new(AnkleR + 0.027f, y0 + 0.068f), new(AnkleR + 0.029f, y0 + 0.054f), new(AnkleR + 0.0275f, y0 + 0.044f), new(AnkleR + 0.016f, y0 + 0.046f) };
                    const int seg = 40;
                    var g = new Vector3[turned.Count, seg];
                    for (int i = 0; i < turned.Count; i++)
                        for (int j = 0; j < seg; j++)
                        {
                            float t = Mathf.Tau * j / seg, dip = i is >= 3 and <= 5 ? 0.008f * Mathf.Abs(Mathf.Sin(t * 5f)) : 0f;
                            g[i, j] = new Vector3(Mathf.Sin(t) * turned[i].X, turned[i].Y - dip, -Mathf.Cos(t) * turned[i].X);
                        }
                    b.Grid(g, shoe.Lightened(0.16f), wrapU: true, colorAt: (i, j) => shoe.Lightened(i < 3 ? 0.18f : 0.06f), inside: (i, j) => new Vector3(0, g[i, j].Y, 0));
                    break;
                }
                case "boots":
                {
                    // a soft boot shaft over the ankle with a turned-down cuff
                    var prof = new List<Vector2> { new(AnkleR + 0.004f, -ShinLen - 0.03f), new(AnkleR + 0.01f, -ShinLen + 0.0f), new(AnkleR + 0.013f, -ShinLen + 0.045f), new(AnkleR + 0.012f, -ShinLen + 0.05f) };
                    b.Lathe(Vector3.Zero, prof, shoe, 18);
                    var cuff = new List<Vector2> { new(AnkleR + 0.011f, -ShinLen + 0.036f), new(AnkleR + 0.02f, -ShinLen + 0.04f), new(AnkleR + 0.022f, -ShinLen + 0.07f), new(AnkleR + 0.016f, -ShinLen + 0.078f), new(AnkleR + 0.006f, -ShinLen + 0.076f) };
                    b.Lathe(Vector3.Zero, cuff, shoe.Lightened(0.14f), 18, ripple: (ang, t) => 1f + 0.03f * t * Mathf.Cos(ang * 5f));
                    break;
                }
                case "sabatons":
                {
                    // a greave over the shin
                    var m = Palette.Metal[0];
                    var prof = new List<Vector2> { new(AnkleR + 0.006f, -ShinLen - 0.02f), new(AnkleR + 0.012f, -ShinLen + 0.02f), new(KneeR + 0.008f, -0.03f), new(KneeR + 0.004f, -0.012f) };
                    b.Lathe(Vector3.Zero, prof, m, 18, sz: 1.05f, colorAt: (i, j) => j % 18 < 4 || j % 18 > 14 ? m.Lightened(0.12f) : m);
                    b.Sphere(new Vector3(0, 0.0f, -0.012f), KneeR + 0.012f, Palette.Metal[1], 8, 14);
                    break;
                }
                default:
                    if (o.RolledCuffs)
                    {
                        var prof = new List<Vector2> { new(AnkleR + 0.002f, -ShinLen + 0.005f), new(AnkleR + 0.016f, -ShinLen + 0.01f), new(AnkleR + 0.018f, -ShinLen + 0.04f), new(AnkleR + 0.004f, -ShinLen + 0.046f) };
                        b.Lathe(Vector3.Zero, prof, c.Darkened(0.08f), 16);
                    }
                    break;
            }
            if (o.RolledCuffs && o.Shoes == "boots")
            {
                var prof = new List<Vector2> { new(AnkleR + 0.012f, -ShinLen + 0.06f), new(AnkleR + 0.02f, -ShinLen + 0.064f), new(AnkleR + 0.02f, -ShinLen + 0.09f), new(AnkleR + 0.004f, -ShinLen + 0.095f) };
                b.Lathe(Vector3.Zero, prof, c.Darkened(0.08f), 16);
            }
        }

        /// <summary>A shoe under the ankle pivot: a rounded upper on a darker sole, by style.</summary>
        public static void BuildFoot(MeshBuilder b, Appearance a, OutfitPart o, int side)
        {
            if (o == DwarfWear) { DwarfFoot(b, a, side); return; }
            if (o.Shoes == "leaf") { BuildLeafShoe(b); return; }
            var shoe = a.ShoeC;
            float sy = SoleY;
            string style = o.Shoes;
            Color upper = style == "sabatons" ? Palette.Metal[0] : shoe;
            Color sole = style == "sabatons" ? Palette.Metal[1].Darkened(0.2f) : IsDark(shoe) ? Sole.Darkened(0.35f) : Sole;
            float toe = style == "slippers" ? -0.16f : -0.15f, heel = 0.07f;
            float hw = style == "shoes" ? 0.064f : 0.069f;
            bool rich = Rich && style != "sabatons";
            // the sole: a flat rounded slab, a touch wider than the upper
            ShoeLoft(b, sole, heel + 0.006f, toe - 0.008f, z => hw + 0.006f, z => sy, z => sy + (style == "slippers" ? 0.014f : 0.024f), 4f);
            // the upper: a low toe box rising to the ankle
            float TopY(float z)
            {
                float t = Mathf.Clamp((z - toe) / (heel - toe), 0f, 1f);   // 0 toe .. 1 heel
                float h = style == "shoes" || style == "slippers" ? 0.062f : 0.072f;
                return sy + Mathf.Lerp(h, 0.118f, Mathf.Clamp((t - 0.25f) / 0.45f, 0f, 1f));
            }
            // (rich: creased where the foot bends)
            float Crease(float z) => rich && z > -0.085f && z < 0f ? 0.0045f * Mathf.Max(0f, Mathf.Sin((z + 0.03f) * 190f)) : 0f;
            ShoeLoft(b, upper, heel, toe, z => hw * (z > 0.0f ? Mathf.Lerp(1f, 0.88f, z / heel) : 1f), z => sy + 0.012f, z => TopY(z) - Crease(z), 2.4f,
                (z, v) => upper.Darkened(0.06f * (1f - v) + 14f * Crease(z)));
            if (rich)
            {
                var cap = upper.Darkened(0.2f);
                if (style != "slippers")
                {
                    // a heel under it, a cap over the toes and one round the heel, a welt sewn on round the sole
                    ShoeLoft(b, sole.Darkened(0.25f), heel + 0.007f, 0.012f, z => hw + 0.0085f, z => sy, z => sy + 0.015f, 4f, rows: 7);
                    ShoeLoft(b, cap, -0.098f, toe - 0.003f, z => hw + 0.0035f, z => sy + 0.012f, z => TopY(z) + 0.0035f, 2.4f, rows: 9);
                    ShoeLoft(b, cap, heel + 0.004f, 0.026f, z => hw * 0.955f, z => sy + 0.012f, z => sy + 0.075f, 2.6f, rows: 7);
                }
                else
                    // an embroidered star on the toe
                    Star(b, new Vector3(0, TopY(-0.1f) + 0.001f, -0.1f), Vector3.Up, Vector3.Forward, Vector3.Right, 0.022f, 0.009f, 5, Palette.Gold);
                Welt(b, hw + 0.0075f, heel + 0.006f, toe - 0.008f, sy + (style == "slippers" ? 0.013f : 0.0225f), Color.Color8(232, 208, 160));
            }
            switch (style)
            {
                case "boots" when rich:
                {
                    // laces crossed through brass eyelets and tied in a bow
                    var lace = shoe.Lightened(0.55f);
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -0.022f - i * 0.021f, y = TopY(z);
                        foreach (float s in Sides)
                        {
                            b.Tube(new[] { new Vector3(s * 0.027f, y - 0.003f, z), new Vector3(0, y + 0.005f, z - 0.0105f), new Vector3(-s * 0.027f, TopY(z - 0.021f) - 0.004f, z - 0.021f) }, 0.0034f, lace, 5, false);
                            b.Sphere(new Vector3(s * 0.029f, y - 0.005f, z), 0.0055f, Brass, 4, 7);
                        }
                    }
                    LaceBow(b, new Vector3(0, TopY(-0.016f) + 0.007f, -0.014f), lace);
                    break;
                }
                case "boots":
                    // laces across the instep
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -0.025f - i * 0.022f, y = TopY(z) + 0.001f;
                        b.Tube(new[] { new Vector3(-0.028f, y - 0.008f, z + 0.008f), new Vector3(0, y + 0.003f, z), new Vector3(0.028f, y - 0.008f, z - 0.008f) }, 0.0045f, shoe.Lightened(0.35f), 5);
                    }
                    break;
                case "shoes":
                {
                    // a strap with a little buckle
                    float z = -0.02f, y = TopY(z);
                    var strap = new List<Vector3>();
                    for (int i = 0; i <= 10; i++) { float t = Mathf.Pi * i / 10f; strap.Add(new Vector3(Mathf.Cos(t) * (hw + 0.002f), sy + 0.03f + Mathf.Sin(t) * (y - sy - 0.028f), z)); }
                    b.Tube(strap, 0.007f, shoe.Darkened(0.25f), 6);
                    b.RoundBox(new Vector3(side * (hw - 0.004f), sy + 0.05f, z), new Vector3(0.008f, 0.02f, 0.02f), 0.004f, Brass);
                    break;
                }
                case "sabatons":
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -0.03f - i * 0.03f, y = TopY(z);
                        var ring = new List<Vector3>();
                        for (int k = 0; k <= 10; k++) { float t = Mathf.Pi * k / 10f; ring.Add(new Vector3(Mathf.Cos(t) * (hw + 0.001f), sy + 0.02f + Mathf.Sin(t) * (y - sy - 0.018f), z)); }
                        b.Tube(ring, 0.005f, Palette.Metal[1], 5);
                    }
                    break;
                case "slippers":
                    b.Sphere(new Vector3(0, TopY(-0.09f) - 0.004f, -0.09f), 0.016f, a.Outfit2C, 6, 10);
                    break;
            }
        }

        /// <summary>A loft along z (heel z0 to toe z1) of superellipse sections: half width w(z), bottom y0(z), top y1(z);
        /// the ends close round.</summary>
        static void ShoeLoft(MeshBuilder b, Color c, float z0, float z1, Func<float, float> w, Func<float, float> y0, Func<float, float> y1, float n,
            Func<float, float, Color> colorAt = null, int rows = 18)
        {
            const int cols = 20;
            var g = new Vector3[rows + 1, cols];
            var vs = new float[rows + 1, cols];
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                float z = Mathf.Lerp(z0, z1, t);
                // round ends: the section shrinks toward both ends (more at the toe)
                float e0 = Mathf.Clamp(t / 0.16f, 0f, 1f), e1 = Mathf.Clamp((1f - t) / 0.3f, 0f, 1f);
                float k = Mathf.Sqrt(1f - (1f - e0) * (1f - e0)) * Mathf.Sqrt(1f - (1f - e1) * (1f - e1));
                float zz = z;
                float hw = w(zz) * Mathf.Lerp(0.0f, 1f, k);
                float yb = y0(zz), yt = y1(zz);
                float yc = (yb + yt) * 0.5f, hh = (yt - yb) * 0.5f * Mathf.Lerp(0.15f, 1f, Mathf.Sqrt(k));
                for (int j = 0; j < cols; j++)
                {
                    float a = Mathf.Tau * j / cols;
                    float cx = Mathf.Cos(a), sy = Mathf.Sin(a);
                    float px = Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 2f / n), py = Mathf.Sign(sy) * Mathf.Pow(Mathf.Abs(sy), 2f / n);
                    g[i, j] = new Vector3(px * hw, yc + py * hh, zz);
                    vs[i, j] = 0.5f + 0.5f * py;
                }
            }
            b.Grid(g, c, wrapU: true, colorAt: colorAt == null ? null : (i, j) => colorAt(g[i, j].Z, vs[i, j]),
                inside: (i, j) => new Vector3(0, (y0(g[i, j].Z) + y1(g[i, j].Z)) * 0.5f, g[i, j].Z));
        }

        static List<Vector3> Ring(Vector3 c, float r, Vector3 axis, int n = 18)
        {
            var x = (Mathf.Abs(axis.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(axis).Normalized();
            var y = axis.Cross(x).Normalized();
            var l = new List<Vector3>();
            for (int i = 0; i <= n; i++) { float t = Mathf.Tau * i / n; l.Add(c + (x * Mathf.Cos(t) + y * Mathf.Sin(t)) * r); }
            return l;
        }
    }
}
