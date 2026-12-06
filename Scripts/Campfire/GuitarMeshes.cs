// The guitar one plays by a campfire (sketched in tools/blender_sketch/guitar.py): a small acoustic guitar, faceted. Its
// own frame: x along it (the neck toward -x), y across it, its face toward -z; the origin is the middle of the body.
// Held (Characters/CharacterRig.cs, RigPose.Guitar: GuitarAt) it is turned so the neck points up to the player's left.
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Campfire
{
    public static class GuitarMeshes
    {
        static readonly Color Top = Palette.Hex("#e8bd7c"), Side = Palette.Hex("#9a5530"), Back = Palette.Hex("#87472a"), Edge = Palette.Hex("#f3e3c0");
        static readonly Color Board = Palette.Hex("#3d2a1d"), Fret = Palette.Hex("#d8d0bd"), Hole = Palette.Hex("#24170f"), Rosette = Palette.Hex("#6e3e22");
        static readonly Color BridgeC = Palette.Hex("#3a2618"), StringC = Palette.Hex("#f2ead6"), Peg = Palette.Hex("#e6dcc4"), Head = Palette.Hex("#7a3f24");

        public const float Depth = 0.072f, HoleX = -0.048f, HoleR = 0.03f, BridgeX = 0.068f, NeckEnd = -0.39f, HeadEnd = -0.475f;
        /// <summary>The outline's half width along x (the bottom of the body at +x, the neck joint at -x).</summary>
        static readonly Vector2[] Outline =
        {
            new(-0.150f, 0f), new(-0.146f, 0.034f), new(-0.133f, 0.056f), new(-0.112f, 0.069f), new(-0.085f, 0.075f), new(-0.058f, 0.072f),
            new(-0.032f, 0.063f), new(-0.010f, 0.061f), new(0.014f, 0.073f), new(0.042f, 0.090f), new(0.072f, 0.099f), new(0.100f, 0.098f),
            new(0.124f, 0.087f), new(0.141f, 0.066f), new(0.151f, 0.036f), new(0.155f, 0f),
        };

        static Mesh guitar;
        public static Mesh Guitar => guitar ??= Build();

        static float H(int a, int b) => Faceted.H(a, b);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A flat triangle facing away from the body's middle (or along `n` when given).</summary>
        static void Tri(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color c, Vector3 n = default)
        {
            var f = (p1 - p0).Cross(p2 - p0);
            if (f.LengthSquared() < 1e-14f) return;
            if (n == Vector3.Zero) { n = f.Normalized(); if (n.Dot((p0 + p1 + p2) / 3f) < 0) n = -n; }
            b.Triangle(p0, p1, p2, c, n);
        }

        static Vector2[] Ring()
        {
            var r = new System.Collections.Generic.List<Vector2>();
            foreach (var p in Outline) r.Add(p);
            for (int i = Outline.Length - 2; i >= 1; i--) r.Add(new Vector2(Outline[i].X, -Outline[i].Y));
            return r.ToArray();
        }

        static void Disc(MeshBuilder b, Vector3 c, float r, Color col, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.Tau * i / n, a1 = Mathf.Tau * (i + 1) / n;
                Tri(b, c, c + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0), c + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0), col, Vector3.Forward);
            }
        }

        static Mesh Build()
        {
            var b = new MeshBuilder(Mat.Toon);
            float zf = -Depth / 2, zb = Depth / 2;
            // ---- the body: face, back, sides, a pale binding round the face
            var pts = Ring();
            int n = pts.Length;
            var cf = new Vector3(0, 0, zf); var cb = new Vector3(0, 0, zb);
            for (int i = 0; i < n; i++)
            {
                var p = pts[i]; var q = pts[(i + 1) % n];
                Tri(b, cf, new Vector3(p.X, p.Y, zf), new Vector3(q.X, q.Y, zf), Top, Vector3.Forward);
                Tri(b, cb, new Vector3(q.X, q.Y, zb), new Vector3(p.X, p.Y, zb), Back, Vector3.Back);
                var c = Shade(Side, (H(5, i) - 0.5f) * 0.08f);
                Vector3 a0 = new(p.X, p.Y, zf), a1 = new(p.X, p.Y, zb), b1 = new(q.X, q.Y, zb), b0 = new(q.X, q.Y, zf);
                Tri(b, a0, a1, b1, c); Tri(b, a0, b1, b0, c);
                float ze = zf - 0.002f;
                Vector3 o0 = new(p.X, p.Y, ze), o1 = new(q.X, q.Y, ze), e0 = new(p.X * 0.985f, p.Y * 0.97f, ze), e1 = new(q.X * 0.985f, q.Y * 0.97f, ze);
                Tri(b, o0, e0, e1, Edge, Vector3.Forward); Tri(b, o0, e1, o1, Edge, Vector3.Forward);
            }
            Disc(b, new Vector3(HoleX, 0, zf - 0.003f), HoleR + 0.009f, Rosette, 12);
            Disc(b, new Vector3(HoleX, 0, zf - 0.004f), HoleR, Hole, 12);
            b.Box(new Vector3(BridgeX, 0, zf - 0.006f), new Vector3(0.022f, 0.085f, 0.01f), BridgeC);
            b.Box(new Vector3(BridgeX - 0.004f, 0, zf - 0.012f), new Vector3(0.004f, 0.06f, 0.004f), Edge);

            // ---- the neck, the fretboard running on over the body a little, frets closer together toward the body
            float x0 = Outline[0].X + 0.01f, len = x0 - NeckEnd;
            b.Box(new Vector3((x0 + NeckEnd) / 2, 0, zf + 0.012f), new Vector3(len, 0.03f, 0.022f), Side);
            b.Box(new Vector3((x0 + NeckEnd) / 2 + 0.03f, 0, zf - 0.004f), new Vector3(len + 0.06f, 0.034f, 0.008f), Board);
            for (int k = 1; k < 9; k++)
            {
                float fx = NeckEnd + (x0 + 0.06f - NeckEnd) * (1 - Mathf.Pow(0.5f, k / 4.5f)) / (1 - Mathf.Pow(0.5f, 9 / 4.5f));
                b.Box(new Vector3(fx, 0, zf - 0.0085f), new Vector3(0.003f, 0.034f, 0.002f), Fret);
            }
            b.Box(new Vector3(NeckEnd - 0.002f, 0, zf - 0.009f), new Vector3(0.005f, 0.036f, 0.006f), Edge);
            // ---- the head, three pegs a side
            b.Box(new Vector3((NeckEnd + HeadEnd) / 2, 0, zf + 0.008f), new Vector3(NeckEnd - HeadEnd, 0.05f, 0.016f), Head);
            for (int k = 0; k < 3; k++)
            {
                float px = NeckEnd - 0.018f - k * 0.025f;
                foreach (float s in new[] { -1f, 1f })
                {
                    b.Cylinder(new Vector3(px, s * 0.025f, zf + 0.008f), new Vector3(px, s * 0.042f, zf + 0.008f), 0.005f, 0.005f, Peg, 6, false, false, false);
                    b.Box(new Vector3(px, s * 0.046f, zf + 0.008f), new Vector3(0.014f, 0.006f, 0.01f), Peg);
                }
            }
            // ---- the strings, fanning out from the nut to the bridge
            for (int k = 0; k < 6; k++)
            {
                float t = (k - 2.5f) / 2.5f, w = 0.0016f + 0.0008f * (5 - k) / 5f;
                b.Beam(new Vector3(NeckEnd, t * 0.0135f, zf - 0.0115f), new Vector3(BridgeX - 0.004f, t * 0.022f, zf - 0.0135f), w, w, StringC);
            }
            return b.ToMesh();
        }
    }
}
