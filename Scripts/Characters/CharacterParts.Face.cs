// Faces: eyes, brows, mouths and noses laid onto the head's curve as thin soft layers (Face.Oval / Stroke), plus ears,
// blush and the closed eyes used for blinks and happy emotes. Positions are face x / y in head-centre space.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        public const float EyeX = 0.108f, EyeY = -0.014f, BrowY = 0.088f, MouthY = -0.132f, NoseY = -0.068f;
        static readonly Color MouthIn = Palette.Hex("#5c1f2a");
        static readonly Color Tongue = Palette.Hex("#e07a80");
        static readonly float[] Sides = { -1f, 1f };

        static bool IsDark(Color c) => c.Luminance < 0.22f;
        static Color BrowC(Appearance a) => IsDark(a.HairC) ? a.HairC.Darkened(0.15f) : a.HairC.Darkened(0.42f);
        static Color NoseC(Appearance a, float warm) => a.SkinC.Darkened(0.03f).Lerp(new Color(a.SkinC.R, a.SkinC.G * 0.72f, a.SkinC.B * 0.66f), Rich ? warm * 1.6f : 0f);
        static Color LashC(Appearance a) => IsDark(a.EyeC) ? a.EyeC : Palette.Ink;

        /// <summary>A cartoon eye: a soft dark oval (coloured eyes: a dark rim, an iris lighter toward the bottom and a
        /// pupil) with a big highlight and a small one. Returns its surface (for lids and lashes on top).</summary>
        internal static Func<Vector2, float> IrisEye(MeshBuilder b, Appearance a, float s, float rx, float ry, float hl = 1f, bool sparkle = false, float dy = 0f)
        {
            var c = new Vector2(s * EyeX, EyeY + dy);
            var eye = a.EyeC;
            bool dark = IsDark(eye);
            Func<Vector2, Color> grad(Color top, Color bottom, Vector2 cc, float r) =>
                q => top.Lerp(bottom, Mathf.Clamp(0.5f - (q.Y - cc.Y) / (2f * r) * 1.3f, 0f, 1f));
            Func<Vector2, float> surf;
            if (Rich)
            {
                // a dark rim, an iris lit from below with fine rays in it, and a pupil
                var glow = dark ? eye.Lerp(Palette.Hex("#b0703e"), 0.5f) : eye.Lightened(0.38f);
                var over = dark ? eye.Lightened(0.04f) : eye.Darkened(0.42f);
                surf = Face.Oval(b, c, rx, ry, 0.0075f, dark ? eye.Darkened(0.25f) : eye.Darkened(0.68f));
                var ic = c + new Vector2(0, -ry * 0.04f);
                float irx = rx * 0.85f, iry = ry * 0.88f;
                surf = Face.Oval(b, ic, irx, iry, 0.0012f, eye, under: surf, tuck: 0.0004f, n: 36, colorAt: q =>
                {
                    var d = (q - ic) / new Vector2(irx, iry);
                    float r = d.Length(), t = Mathf.Clamp(0.42f - d.Y * 0.72f, 0f, 1f);
                    var k = over.Lerp(glow, t * t * (3f - 2f * t));
                    k = k.Lightened(0.13f * r * Mathf.Max(0f, Mathf.Sin(Mathf.Atan2(d.Y, d.X) * 9f)) * t);
                    return r > 0.93f ? k.Darkened(0.3f) : k;
                });
                surf = Face.Oval(b, c + new Vector2(0, ry * 0.05f), rx * 0.42f, ry * 0.46f, 0.0012f, dark ? eye.Darkened(0.35f) : eye.Darkened(0.85f), under: surf, tuck: 0.0004f, n: 22);
                Lid(b, a, s, rx, ry, surf, dy);
            }
            else if (dark)
                surf = Face.Oval(b, c, rx, ry, 0.0075f, eye, colorAt: grad(eye, eye.Lightened(0.16f), c, ry));
            else
            {
                surf = Face.Oval(b, c, rx, ry, 0.0075f, eye.Darkened(0.55f));
                var ic = c + new Vector2(0, -ry * 0.05f);
                surf = Face.Oval(b, ic, rx * 0.8f, ry * 0.84f, 0.0012f, eye, under: surf, tuck: 0.0004f, colorAt: grad(eye.Darkened(0.12f), eye.Lightened(0.32f), ic, ry * 0.84f));
                surf = Face.Oval(b, c + new Vector2(0, ry * 0.06f), rx * 0.44f, ry * 0.48f, 0.0012f, eye.Darkened(0.7f), under: surf, tuck: 0.0004f);
            }
            // light from the viewer's upper left (+x) on both eyes
            var top = Face.Oval(b, c + new Vector2(rx * 0.3f, ry * 0.36f), rx * 0.36f * hl, ry * 0.3f * hl, 0.0015f, White, rot: -0.35f, under: surf, tuck: 0.0004f);
            Face.Oval(b, c + new Vector2(-rx * 0.34f, -ry * 0.44f), rx * 0.16f * hl, rx * 0.16f * hl, 0.0012f, White, under: surf, tuck: 0.0004f, n: 16);
            if (sparkle)
            {
                // a little four-pointed star
                var sc = c + new Vector2(-rx * 0.28f, ry * 0.28f);
                var star = Face.Ellipse(sc, rx * 0.26f, rx * 0.26f, 0.2f, 32, ang =>
                {
                    float k = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang)), 0.5f) + Mathf.Pow(Mathf.Abs(Mathf.Sin(ang)), 0.5f);
                    return 1f / (k * k) * 0.95f + 0.05f;
                });
                Face.Shape(b, sc, star, 0.0012f, White, under: surf, tuck: 0.0003f);
            }
            return surf;
        }

        /// <summary>A lash line along the top of an eye with a flick at the outer corner (and a few lashes).</summary>
        static void LashLine(MeshBuilder b, Appearance a, float s, float rx, float ry, Func<Vector2, float> under, float w = 0.005f, int lashes = 2, float dy = 0f)
        {
            var c = new Vector2(s * EyeX, EyeY + dy);
            var pts = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float t = Mathf.Lerp(Mathf.DegToRad(160f), Mathf.DegToRad(12f), i / 16f);
                pts.Add(new Vector2(c.X + s * rx * 1.04f * Mathf.Cos(t), c.Y + ry * 1.02f * Mathf.Sin(t)));
            }
            var last = pts[^1];
            pts.Add(last + new Vector2(s * rx * 0.2f, ry * 0.08f));
            pts.Add(last + new Vector2(s * rx * 0.36f, ry * 0.22f));
            Face.Stroke(b, pts, t => w * (0.65f + 0.6f * t) * Face.Pill(t, 0.12f), 0.0022f, LashC(a), under);
            for (int k = 0; k < lashes; k++)
            {
                float t = Mathf.DegToRad(52f - k * 26f);
                var p0 = new Vector2(c.X + s * rx * Mathf.Cos(t), c.Y + ry * Mathf.Sin(t));
                var dir = new Vector2(s * Mathf.Cos(t) * 0.6f, Mathf.Sin(t) + 0.5f).Normalized();
                Face.Stroke(b, Face.Curve(p0, p0 + dir * 0.012f, p0 + dir * 0.02f + new Vector2(s * 0.006f, 0), 6), t2 => 0.0032f * (1f - t2 * 0.8f), 0.0016f, LashC(a), under);
            }
        }

        static void ClosedEye(MeshBuilder b, Appearance a, float s, bool happy)
        {
            var c = new Vector2(s * EyeX, EyeY);
            var pts = happy
                ? Face.Curve(c + new Vector2(-0.04f, -0.014f), c + new Vector2(0, 0.042f), c + new Vector2(0.04f, -0.014f))
                : Face.Curve(c + new Vector2(-0.042f, 0.004f), c + new Vector2(0, -0.024f), c + new Vector2(0.042f, 0.004f));
            Face.Stroke(b, pts, t => 0.0062f * Face.Pill(t, 0.2f), 0.0025f, LashC(a));
            if (a.Eyes == "lashes")
            {
                var o = pts[s > 0 ? ^1 : 0];
                Face.Stroke(b, Face.Curve(o, o + new Vector2(s * 0.012f, happy ? 0.0f : 0.004f), o + new Vector2(s * 0.02f, happy ? -0.004f : 0.01f), 6),
                    t => 0.004f * (1f - t * 0.7f), 0.0018f, LashC(a));
            }
        }

        /// <summary>Closed eyes for blinks (a soft downward lid line) or happy emotes (^ ^).</summary>
        public static void BuildClosedEyes(MeshBuilder b, Appearance a, bool happy)
        {
            foreach (float s in Sides) ClosedEye(b, a, s, happy);
        }

        /// <summary>Small round ears on the sides of the head.</summary>
        public static void BuildEars(MeshBuilder b, Appearance a)
        {
            if (a.Elf != null) { BuildElfEars(b, a); return; }
            var skin = a.SkinC;
            foreach (float s in Sides)
            {
                var xf = HeadShape.SurfaceXf(HeadShape.Side(-0.035f, 0.02f, s));
                using (b.PushXf(xf))
                using (b.PushXf(new Transform3D(new Basis(Vector3.Forward, s * 0.12f), Vector3.Zero)))
                {
                    b.Ellipsoid(new Vector3(0, 0, -0.004f), new Vector3(0.034f, 0.05f, 0.024f), skin, 8, 14);
                    if (Rich)
                    {
                        var rim = new List<Vector3>();
                        for (int i = 0; i <= 14; i++) { float t = Mathf.Lerp(-0.55f, 1.18f, i / 14f) * Mathf.Pi; rim.Add(new Vector3(s * -0.027f * Mathf.Cos(t) * -1f, 0.004f + 0.041f * Mathf.Sin(t), -0.0195f)); }
                        b.Tube(rim, 0.0075f, skin.Lerp(new Color(skin.R, skin.G * 0.86f, skin.B * 0.82f), 0.5f), 6);
                    }
                    b.Ellipsoid(new Vector3(0.002f * s, -0.002f, -0.02f), new Vector3(0.017f, 0.03f, 0.009f), skin.Darkened(0.1f), 6, 12);
                }
            }
        }

        /// <summary>Rosy cheeks: a soft pink fading into the skin at the rim.</summary>
        public static void BuildBlush(MeshBuilder b, Appearance a)
        {
            var skin = a.SkinC;
            var pink = skin.Lerp(Palette.Hex("#ff8a8a"), 0.5f);
            foreach (float s in Sides)
            {
                var c = new Vector2(s * 0.172f, -0.088f);
                float rx = 0.044f, ry = 0.026f;
                Face.Oval(b, c, rx, ry, 0.0014f, pink, colorAt: q =>
                {
                    var d = (q - c) / new Vector2(rx, ry);
                    return skin.Lerp(pink, Mathf.Pow(Mathf.Clamp(1f - d.LengthSquared(), 0f, 1f), 0.7f));
                });
            }
        }

        static void RegisterFace()
        {
            // ---- eyes
            Eyes.Add(new Part("ovals", Loc.N("Ovals"), (b, a) =>
            {
                foreach (float s in Sides) IrisEye(b, a, s, 0.042f, 0.062f);
            }));
            Eyes.Add(new Part("dots", Loc.N("Dots"), (b, a) =>
            {
                foreach (float s in Sides) IrisEye(b, a, s, 0.029f, 0.035f, hl: 0.9f, dy: -0.006f);
            }));
            Eyes.Add(new Part("sparkle", Loc.N("Sparkly"), (b, a) =>
            {
                foreach (float s in Sides) IrisEye(b, a, s, 0.05f, 0.07f, hl: 1.1f, sparkle: true);
            }));
            Eyes.Add(new Part("happy", Loc.N("Happy"), (b, a) =>
            {
                foreach (float s in Sides) ClosedEye(b, a, s, true);
            }));
            Eyes.Add(new Part("sleepy", Loc.N("Sleepy"), (b, a) =>
            {
                foreach (float s in Sides)
                {
                    float rx = 0.045f, ry = 0.052f;
                    var surf = IrisEye(b, a, s, rx, ry, hl: 0.8f, dy: -0.006f);
                    var c = new Vector2(s * EyeX, EyeY - 0.006f);
                    // a heavy lid over the top of the eye, its lower edge a gentle curve with a lash line
                    float yLid = c.Y + ry * 0.12f;
                    var lid = new List<Vector2>();
                    for (int i = 0; i <= 12; i++) { float t = i / 12f; float x = Mathf.Lerp(-1.12f, 1.12f, t); lid.Add(new Vector2(c.X + x * rx, yLid - 0.006f * (1f - x * x))); }
                    for (int i = 1; i < 14; i++) { float t = Mathf.Pi * i / 14f; lid.Add(new Vector2(c.X + Mathf.Cos(t) * rx * 1.12f, yLid + Mathf.Sin(t) * ry * 1.05f)); }
                    var lc = new Vector2(c.X, yLid + ry * 0.45f);
                    Face.Shape(b, lc, lid, 0.0016f, a.SkinC.Darkened(0.05f), under: surf, tuck: 0.0003f);
                    var line = new List<Vector2>();
                    for (int i = 0; i <= 12; i++) { float x = Mathf.Lerp(-1.1f, 1.1f, i / 12f); line.Add(new Vector2(c.X + x * rx, yLid - 0.006f * (1f - x * x))); }
                    Face.Stroke(b, line, t => 0.0045f * Face.Pill(t, 0.15f), 0.0035f, LashC(a), surf);
                }
            }));
            Eyes.Add(new Part("lashes", Loc.N("Lashes"), (b, a) =>
            {
                foreach (float s in Sides)
                {
                    var surf = IrisEye(b, a, s, 0.043f, 0.06f);
                    LashLine(b, a, s, 0.043f, 0.06f, surf);
                }
            }));
            Eyes.Add(new Part("round", Loc.N("Round"), (b, a) =>
            {
                foreach (float s in Sides)
                {
                    var c = new Vector2(s * EyeX, EyeY);
                    var surf = Face.Oval(b, c, 0.052f, 0.058f, 0.006f, LashC(a));
                    surf = Face.Oval(b, c, 0.046f, 0.052f, 0.0012f, White, under: surf, tuck: 0.0004f);
                    var ic = c + new Vector2(-s * 0.004f, -0.008f);
                    var eye = IsDark(a.EyeC) ? Palette.Hex("#5b3a26") : a.EyeC;
                    surf = Face.Oval(b, ic, 0.031f, 0.038f, 0.0012f, eye, under: surf, tuck: 0.0004f,
                        colorAt: q => eye.Darkened(0.15f).Lerp(eye.Lightened(0.3f), Mathf.Clamp(0.5f - (q.Y - ic.Y) / 0.076f * 1.3f, 0f, 1f)));
                    surf = Face.Oval(b, ic + new Vector2(0, 0.002f), 0.016f, 0.019f, 0.0012f, Palette.Ink, under: surf, tuck: 0.0004f);
                    Lid(b, a, s, 0.052f, 0.058f, surf);
                    Face.Oval(b, ic + new Vector2(0.011f, 0.014f), 0.009f, 0.011f, 0.0012f, White, under: surf, tuck: 0.0004f, n: 16);
                    Face.Oval(b, ic + new Vector2(-0.01f, -0.014f), 0.004f, 0.004f, 0.0012f, White, under: surf, tuck: 0.0004f, n: 12);
                }
            }));
            Eyes.Add(new Part("wink", Loc.N("Wink"), (b, a) =>
            {
                IrisEye(b, a, -1f, 0.042f, 0.062f);
                ClosedEye(b, a, 1f, true);
            }));

            // ---- brows
            void Brow(MeshBuilder b, Appearance a, Vector2 inner, Vector2 ctl, Vector2 outer, float w, float taper = 0.3f)
            {
                foreach (float s in Sides)
                {
                    var m = new Vector2(s, 1);
                    Face.Stroke(b, Face.Curve(inner * m, ctl * m, outer * m), t => w * (1f - taper * t) * Face.Pill(t, 0.25f), 0.003f, BrowC(a));
                }
            }
            Brows.Add(new Part("soft", Loc.N("Soft"), (b, a) => Brow(b, a, new(0.064f, BrowY - 0.004f), new(0.106f, BrowY + 0.014f), new(0.15f, BrowY - 0.002f), 0.0085f)));
            Brows.Add(new Part("thick", Loc.N("Thick"), (b, a) => Brow(b, a, new(0.06f, BrowY - 0.002f), new(0.105f, BrowY + 0.01f), new(0.152f, BrowY), 0.015f, 0.2f)));
            Brows.Add(new Part("worried", Loc.N("Worried"), (b, a) => Brow(b, a, new(0.062f, BrowY + 0.016f), new(0.1f, BrowY + 0.012f), new(0.15f, BrowY - 0.01f), 0.009f)));
            Brows.Add(new Part("stern", Loc.N("Stern"), (b, a) => Brow(b, a, new(0.062f, BrowY - 0.016f), new(0.1f, BrowY - 0.002f), new(0.152f, BrowY + 0.012f), 0.0115f, 0.15f)));
            Brows.Add(new Part("arched", Loc.N("Arched"), (b, a) => Brow(b, a, new(0.066f, BrowY - 0.002f), new(0.1f, BrowY + 0.03f), new(0.152f, BrowY + 0.002f), 0.0068f)));
            Brows.Add(new Part("none", Loc.N("None"), (b, a) => { }));

            // ---- mouths
            const float MY = MouthY;
            void Line(MeshBuilder b, Vector2 a0, Vector2 ctl, Vector2 a1, float w = 0.0062f) =>
                Face.Stroke(b, Face.Curve(a0, ctl, a1), t => w * Face.Pill(t, 0.22f), 0.0026f, Lip);
            void Corners(MeshBuilder b, Appearance a, float x, float y)
            {
                if (!Rich) return;
                using var _ = b.Of(Finish.Skin);
                foreach (float s in Sides) Face.Stroke(b, Face.Curve(new(s * x, y + 0.007f), new(s * (x + 0.006f), y), new(s * (x + 0.002f), y - 0.008f), 6), t => 0.0026f * Face.Pill(t, 0.4f), 0.0022f, a.SkinC.Darkened(0.2f));
            }
            Mouths.Add(new Part("smile", Loc.N("Smile"), (b, a) => { Line(b, new(-0.04f, MY + 0.01f), new(0, MY - 0.024f), new(0.04f, MY + 0.01f)); Corners(b, a, 0.043f, MY + 0.011f); }));
            Mouths.Add(new Part("grin", Loc.N("Grin"), (b, a) =>
            {
                float hw = 0.048f;
                float Top(float x) => MY + 0.004f + 0.009f * (x / hw) * (x / hw);
                float Bot(float x) => Top(x) - 0.037f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / hw) * (x / hw)));
                var outline = new List<Vector2>();
                for (int i = 0; i <= 14; i++) { float x = Mathf.Lerp(hw, -hw, i / 14f); outline.Add(new Vector2(x, Top(x))); }
                for (int i = 1; i < 14; i++) { float x = Mathf.Lerp(-hw, hw, i / 14f); outline.Add(new Vector2(x, Bot(x))); }
                var c = new Vector2(0, MY - 0.012f);
                Face.Shape(b, c, outline, 0.0015f, MouthIn);
                var teeth = new List<Vector2>();
                float tw = 0.034f;
                for (int i = 0; i <= 10; i++) { float x = Mathf.Lerp(tw, -tw, i / 10f); teeth.Add(new Vector2(x, Top(x) - 0.0016f)); }
                for (int i = 0; i <= 10; i++) { float x = Mathf.Lerp(-tw, tw, i / 10f); teeth.Add(new Vector2(x, Top(x) - 0.011f + 0.003f * (x / tw) * (x / tw))); }
                Face.Shape(b, new Vector2(0, Top(0) - 0.006f), teeth, 0.0012f, White, under: q => 0.0008f, tuck: 0.0004f);
                Face.Oval(b, new Vector2(0, MY - 0.019f), 0.021f, 0.009f, 0.0012f, Tongue, under: q => 0.0008f, tuck: 0.0004f);
            }));
            Mouths.Add(new Part("o", Loc.N("Oh"), (b, a) =>
            {
                var c = new Vector2(0, MY - 0.008f);
                var s = Face.Oval(b, c, 0.021f, 0.025f, 0.0018f, Lip);
                Face.Oval(b, c + new Vector2(0, -0.001f), 0.015f, 0.019f, 0.0012f, MouthIn, under: s, tuck: 0.0004f);
            }));
            Mouths.Add(new Part("smirk", Loc.N("Smirk"), (b, a) => Line(b, new(-0.032f, MY - 0.002f), new(0.012f, MY - 0.018f), new(0.044f, MY + 0.014f))));
            Mouths.Add(new Part("flat", Loc.N("Calm"), (b, a) => Line(b, new(-0.03f, MY - 0.002f), new(0, MY - 0.009f), new(0.03f, MY - 0.002f), 0.0058f)));
            Mouths.Add(new Part("beard", Loc.N("Beard"), (b, a) =>
            {
                BuildBeard(b, a);
                BuildMoustache(b, a, 1f);
            }));
            Mouths.Add(new Part("moustache", Loc.N("Moustache"), (b, a) =>
            {
                Line(b, new(-0.026f, MY - 0.012f), new(0, MY - 0.026f), new(0.026f, MY - 0.012f), 0.0055f);
                BuildMoustache(b, a, 1f);
            }));
            Mouths.Add(new Part("toothy", Loc.N("Toothy"), (b, a) =>
            {
                Line(b, new(-0.042f, MY + 0.012f), new(0, MY - 0.026f), new(0.042f, MY + 0.012f));
                foreach (float s in Sides)
                {
                    var c = new Vector2(s * 0.0085f, MY - 0.017f);
                    var o = new List<Vector2> { c + new Vector2(-0.0075f, 0.006f), c + new Vector2(0.0075f, 0.006f), c + new Vector2(0.0075f, -0.004f), c + new Vector2(0.005f, -0.0075f), c + new Vector2(-0.005f, -0.0075f), c + new Vector2(-0.0075f, -0.004f) };
                    Face.Shape(b, c, o, 0.0016f, White);
                }
            }));
            Mouths.Add(new Part("cheeky", Loc.N("Cheeky"), (b, a) =>
            {
                Face.Oval(b, new Vector2(0.014f, MY - 0.016f), 0.014f, 0.012f, 0.004f, Tongue);
                Line(b, new(-0.04f, MY + 0.008f), new(0, MY - 0.022f), new(0.04f, MY + 0.01f));
            }));

            // ---- noses
            Noses.Add(new Part("none", Loc.N("None"), (b, a) => { }));
            Noses.Add(new Part("button", Loc.N("Button"), (b, a) =>
            {
                using (b.PushXf(HeadShape.FaceXf(0, NoseY)))
                    b.Ellipsoid(new Vector3(0, 0, -0.002f), new Vector3(0.026f, 0.021f, 0.017f), NoseC(a, 0.14f), 8, 14);
            }));
            Noses.Add(new Part("long", Loc.N("Long"), (b, a) =>
            {
                using (b.PushXf(HeadShape.FaceXf(0, NoseY + 0.01f)))
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, 0.45f), Vector3.Zero)))
                    b.Ellipsoid(new Vector3(0, -0.008f, -0.004f), new Vector3(0.022f, 0.042f, 0.024f), NoseC(a, 0.12f), 8, 14);
            }));
            Noses.Add(new Part("round", Loc.N("Round"), (b, a) =>
            {
                using (b.PushXf(HeadShape.FaceXf(0, NoseY - 0.006f)))
                    b.Ellipsoid(new Vector3(0, 0, 0.002f), new Vector3(0.034f, 0.029f, 0.024f), a.SkinC.Lerp(Palette.Hex("#f08a80"), 0.25f), 8, 14);
            }));
        }

        /// <summary>A full beard: a thick shape over the jaw and chin (scalloped locks at its edge) and a tuft below the chin.</summary>
        static void BuildBeard(MeshBuilder b, Appearance a)
        {
            var c = a.HairC;
            using var _ = b.Of(Finish.Hair);
            var centre = new Vector2(0, -0.205f);
            var outline = new List<Vector2>();
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Tau * i / n;   // 0 = right (+x), up = pi/2
                float x = Mathf.Cos(t), y = Mathf.Sin(t);
                // wide over the jaw, a notch-free top edge under the mouth, scalloped locks along the bottom
                float rx = 0.27f, ryUp = 0.105f, ryDown = 0.1f;
                float px = x * rx;
                float py = y > 0 ? y * ryUp * (1f - 0.55f * Mathf.Pow(1f - Mathf.Abs(x), 3f)) : y * ryDown;
                if (y < 0) py -= 0.012f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 5f)), 0.6f);
                outline.Add(centre + new Vector2(px, py));
            }
            Face.Decal(b, centre, outline, q => -Face.Tuck, c, 6, q => c.Darkened(0.12f * Mathf.Clamp((centre.Y - q.Y) / 0.1f + 0.3f, 0f, 1f)),
                r => 0.034f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)));
            // the tuft under the chin
            b.Ellipsoid(new Vector3(0, -HH - 0.01f, FaceZ + 0.1f), new Vector3(0.15f, 0.07f, 0.1f), c.Darkened(0.06f), 10, 16);
            b.Ellipsoid(new Vector3(0, -HH - 0.045f, FaceZ + 0.06f), new Vector3(0.08f, 0.06f, 0.06f), c.Darkened(0.1f), 8, 14);
            if (!Rich) return;
            // locks combed down over it: a row from the cheeks and the lip, and one over the chin that hangs free
            for (int row = 0; row < 2; row++)
            {
                int m = row == 0 ? 15 : 10;
                for (int k = 0; k < m; k++)
                {
                    float u = (k + 0.5f) / m * 2f - 1f, h = Hash(k, 71 + row);
                    float x0 = u * (row == 0 ? 0.225f : 0.13f), y0 = row == 0 ? -0.135f - 0.03f * (1f - u * u) + 0.075f * Mathf.Pow(Mathf.Abs(u), 3f) : -0.2f;
                    float x1 = u * (row == 0 ? 0.2f : 0.1f), y1 = row == 0 ? -0.247f + 0.03f * u * u : -0.25f;
                    var (p0, n0) = HeadShape.Front(x0, y0); var (p1, n1) = HeadShape.Front(x1, y1);
                    var tip = row == 0 ? p1 + n1 * 0.045f + new Vector3(-u * 0.012f, -0.03f - 0.03f * h, 0f) : new Vector3(x1 * 0.75f, -HH - 0.075f - 0.045f * h - 0.03f * (1f - u * u), FaceZ + 0.045f);
                    Lock(b, Tone(c, (h - 0.5f) * 0.16f), p0 + n0 * 0.02f, p0.Lerp(p1, 0.45f) + n0 * 0.05f, p1 + n1 * 0.052f, tip, 0.026f, 0.014f, 9, 0.35f, n1);
                }
            }
        }

        /// <summary>Two plump curled moustache halves under the nose.</summary>
        static void BuildMoustache(MeshBuilder b, Appearance a, float size)
        {
            var c = a.HairC.Darkened(0.04f);
            using var _ = b.Of(Finish.Hair);
            foreach (float s in Sides)
            {
                var pts = new List<Vector3>(); var w = new List<float>(); var d = new List<float>(); var up = new List<Vector3>();
                const int n = 10;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    var q = new Vector2(s * (0.004f + 0.068f * t * size), MouthY + 0.026f - 0.02f * t * t + 0.012f * Mathf.Pow(t, 6f));
                    var (p, nn) = HeadShape.Front(q.X, q.Y);
                    pts.Add(p + nn * 0.008f);
                    up.Add(nn);
                    float k = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 0.9f + 0.1f));
                    w.Add((0.013f * (1f - t) + 0.005f) * size * (i == n ? 0f : 1f));
                    d.Add((0.012f * (1f - t * 0.7f)) * size * (i == n ? 0f : 1f) * Mathf.Max(0.3f, k));
                }
                b.Sweep(pts, d, w, c, 10, up);
                if (!Rich) continue;
                for (int k = 0; k < 4; k++)
                {
                    // strands combed out of the middle, over it
                    var over = new List<Vector3>(); var ow = new List<float>(); var od = new List<float>();
                    for (int i = 0; i <= n - 1; i++)
                    {
                        float t = i / (float)n;
                        over.Add(pts[i] + up[i] * (d[i] * 0.55f + 0.002f) * (k % 2 == 0 ? 1f : 0.8f) + Vector3.Up * (k - 1.4f) * d[i] * 0.42f);
                        ow.Add(i == n - 1 ? 0f : 0.0045f * (1f - 0.5f * t)); od.Add(i == n - 1 ? 0f : 0.004f * (1f - 0.5f * t));
                    }
                    b.Sweep(over, ow, od, Tone(c, 0.05f - 0.04f * k), 6, up);
                }
            }
        }
    }
}
