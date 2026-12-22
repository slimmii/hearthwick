// The rune stones' meshes (sketched in tools/blender_sketch/runestones.py: keep the two the same). A menhir is a tall
// slab, faceted, leaning a little, with a flat dressed face toward the one who reads it; the rune is cut into that face (a
// dark groove with a pale lower lip). Lichen and moss on it, a few stones round its foot; in the snow a cap and a drift,
// under the sea barnacles and weed (on a reef coral heads and fans, in a kelp forest tall kelp, on the sandy flats half
// sunk in a drift of sand with shells about, in the deep bare and dark: SeaDress), in a cave bare and darker. The rune's light is a mesh of its own (Light): a strip over
// every groove whose UV.x is how far along the rune that point is, so Shaders/rune_glow.gdshader lights it stroke by
// stroke. Everything is in the stone's own frame: its middle at the foot at the origin, the face looking along -Z.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Runestones.Model;

namespace Hearthwick.Runestones
{
    public static class RuneMeshes
    {
        static readonly Color[] Rock = { Palette.Hex("#9c9a93"), Palette.Hex("#8d918f"), Palette.Hex("#a39a8c") };
        static readonly Color Lichen = Palette.Hex("#b9bf6a"), LichenO = Palette.Hex("#d9a24a"), Moss = Palette.Hex("#6f9a4a");
        static readonly Color Groove = Palette.Hex("#3d3a36"), Lip = Palette.Hex("#d9d4c8");
        static readonly Color SnowC = Palette.Hex("#f2f6fa"), SnowS = Palette.Hex("#d6e2ee");
        static readonly Color Barnacle = Palette.Hex("#e8e0cc"), Weed = Palette.Hex("#4f8a4a"), SeaTint = Palette.Hex("#7f9c96"), Salt = Palette.Hex("#d3cbb6");
        static readonly Color[] Corals = { Palette.Hex("#e8846b"), Palette.Hex("#f0b45a"), Palette.Hex("#b77fc2"), Palette.Hex("#e86f8a") };
        static readonly Color Fan = Palette.Hex("#9a5fb0"), Kelp = Palette.Hex("#5f5f26"), KelpTip = Palette.Hex("#8a8436");
        static readonly Color Sand = Palette.Hex("#d8c89c"), SandS = Palette.Hex("#c4b386"), Shell = Palette.Hex("#efe6d6"), Silt = Palette.Hex("#56635f");

        /// <summary>How a stone under the sea is dressed, by where it stands (the sketch's SEA).</summary>
        public enum SeaDress { None, Plain, Reef, Kelp, Flats, Bare }

        public static SeaDress DressOf(RuneStone s) => s.Look != StoneLook.Sea ? SeaDress.None : s.Rune.Setting switch
        {
            RuneSetting.Deep or RuneSetting.Trench => SeaDress.Bare, RuneSetting.Reef => SeaDress.Reef, RuneSetting.Kelp => SeaDress.Kelp,
            RuneSetting.Flats => SeaDress.Flats, _ => SeaDress.Plain,
        };
        /// <summary>The colour of a rune's light.</summary>
        public static readonly Color Glow = Palette.Hex("#ffd98a");

        static float H(RuneStone s, int k) => Faceted.H(s.Seed, k);
        static Color Shade(Color c, float d) => d >= 0f ? c.Lightened(d) : c.Darkened(-d);

        /// <summary>How the stone leans (sideways) and tips (forward).</summary>
        public static Basis Lean(RuneStone s) => new Basis(Vector3.Back, s.Lean) * new Basis(Vector3.Right, s.Tip);

        /// <summary>How far the stone bends aside at height y.</summary>
        static float Off(RuneStone s, float y) => s.Bend * Mathf.Sin(Mathf.Max(0f, y) / s.Height * Mathf.Pi);

        /// <summary>A point of the rune (its units) on the face, `out` in front of it, in the stone's frame.</summary>
        public static Vector3 OnFace(RuneStone s, float x, float y, float outward = 0f)
        {
            float yy = s.RuneFoot + y * s.RuneScale;
            return Lean(s) * new Vector3(x * s.RuneScale + Off(s, yy), yy, -s.Thick - outward);
        }

        /// <summary>A ring of the stone at height y: eight points, the first two the face's (z = -Thick, flat), the rest
        /// round the back; each ring a little wider or narrower than the last and set a little aside (the bend), the back
        /// and the sides rough.</summary>
        static Vector3[] Ring(RuneStone s, float y, int i)
        {
            float t = Mathf.Max(0f, y) / s.Height;
            float w = s.Width * (1f - 0.3f * t + 0.08f * Mathf.Sin(t * 3.1f)) * (1f + (H(s, 90 + i) - 0.5f) * 0.1f), T = s.Thick, back = T * (1f - 0.25f * t);
            float off = Off(s, y);
            var pts = new[] { (-w * 0.82f, -T), (w * 0.82f, -T), (w, -T * 0.42f), (w * 0.94f, back * 0.45f), (w * 0.58f, back), (-w * 0.58f, back), (-w * 0.94f, back * 0.45f), (-w, -T * 0.42f) };
            var o = new Vector3[8];
            for (int k = 0; k < 8; k++)
            {
                var (x, z) = pts[k];
                if (k >= 2)
                {
                    float j = 1f + (H(s, 100 + i * 8 + k) - 0.5f) * 0.16f;
                    x *= j; if (z > 0f) z *= j;
                }
                o[k] = new Vector3(x + off, y, z);
            }
            return o;
        }

        static Color Base(RuneStone s)
        {
            var c = Rock[(int)(H(s, 8) * 3f) % 3];
            if (s.Look == StoneLook.Sea) c = c.Lerp(SeaTint, 0.45f);
            if (DressOf(s) == SeaDress.Bare) c = c.Darkened(0.15f);
            if (s.Look == StoneLook.Cave) c = c.Darkened(0.18f);
            return c;
        }

        /// <summary>A flat triangle, its normal turned out from `inside`.</summary>
        static void Face(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 inside, Color c)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            if (n.Dot((p0 + p1 + p2) / 3f - inside) < 0f) n = -n;
            b.Triangle(p0, p1, p2, c, n);
        }

        /// <summary>The stone, its rune cut in, and what lies round its foot.</summary>
        public static ArrayMesh Stone(RuneStone s)
        {
            var b = new MeshBuilder();
            var rock = Base(s);
            bool snow = s.Look == StoneLook.Snow, green = s.Look == StoneLook.Green, sea = s.Look == StoneLook.Sea, cave = s.Look == StoneLook.Cave;
            // (on the beach no moss: the spray has bleached its foot, and a few barnacles hold on low down)
            bool beach = green && s.Rune.Setting == RuneSetting.Beach;
            if (beach) green = false;
            var dress = DressOf(s);
            using var stone = b.Of(Finish.Stone);
            using (b.PushXf(new Transform3D(Lean(s), Vector3.Zero)))
            {
                float[] ys = PropMeshes.Rich ? new[] { -0.4f, 0f, 0.14f, 0.28f, 0.44f, 0.72f, 1.05f, 1.36f, 1.7f, 2f, s.Height - 0.55f } : new[] { -0.4f, 0f, 0.5f, 1.05f, 1.6f, 2.15f, s.Height - 0.55f };
                var rings = new Vector3[ys.Length][];
                for (int i = 0; i < ys.Length; i++) rings[i] = Ring(s, ys[i], i);
                Color Colour(Vector3 mid, Vector3 n, int k)
                {
                    var c = Shade(rock, (H(s, 300 + k) - 0.5f) * 0.1f);
                    if (mid.Y < 0.6f && (green || sea || beach))                                     // the foot: moss (or weed, salt, sand, silt) creeping up
                        c = c.Lerp(beach ? Salt : green ? Moss : dress == SeaDress.Flats ? Sand : dress == SeaDress.Bare ? Silt : Weed,
                            Mathf.Clamp((0.62f - mid.Y) / 0.5f, 0f, 1f) * (0.45f + 0.55f * H(s, 400 + k)));
                    else if (!PropMeshes.Rich && !cave && H(s, 500 + k) < 0.1f && mid.Z > -s.Thick + 0.01f)            // lichen on the sides and the back
                        c = c.Lerp(H(s, 501 + k) < 0.7f ? Lichen : LichenO, 0.65f);
                    if (snow && n.Y > 0.45f) c = SnowC;
                    return c;
                }
                int kk = 0;
                for (int i = 0; i + 1 < rings.Length; i++)
                {
                    var A = rings[i]; var B = rings[i + 1];
                    var inside = new Vector3((A[0].X + A[1].X) * 0.5f, (ys[i] + ys[i + 1]) * 0.5f, 0f);
                    for (int j = 0; j < 8; j++)
                    {
                        int j1 = (j + 1) % 8;
                        Vector3 p0 = A[j], p1 = A[j1], p2 = B[j1], p3 = B[j];
                        var n = (p1 - p0).Cross(p2 - p0).Normalized();
                        if (n.Dot((p0 + p2) * 0.5f - inside) < 0f) n = -n;
                        var c = Colour((p0 + p2) * 0.5f, n, kk);
                        Face(b, p0, p2, p1, inside, c);
                        Face(b, p0, p3, p2, inside, Shade(c, (H(s, 600 + kk) - 0.5f) * 0.06f));
                        if (PropMeshes.Rich && !cave && !sea && j > 0 && ys[i] > 0.4f && H(s, 500 + kk) < 0.2f) RuneCarving.Lichen(b, (p0 + p2) * 0.5f, p1 - p0, n, 0.05f + 0.05f * H(s, 502 + kk), H(s, 501 + kk) < 0.7f ? Lichen : LichenO, rock, kk);
                        kk++;
                    }
                }
                // the top: a ring drawn in and tipped (one shoulder higher than the other, a broken slant), a boss over it
                var top = rings[^1];
                var cap = new Vector3[8];
                for (int j = 0; j < 8; j++)
                {
                    float u = (top[j].X - Off(s, ys[^1])) / s.Width;
                    float yy = s.Height - 0.2f - s.Slant * (0.5f - 0.5f * s.Side * u) * 0.9f + (H(s, 720 + j) - 0.5f) * 0.12f;
                    cap[j] = new Vector3(top[j].X * 0.62f + Off(s, ys[^1]) * 0.38f, yy, top[j].Z * 0.7f);
                }
                var boss = Vector3.Zero;
                float hi = float.MinValue;
                foreach (var c in cap) { boss += c / 8f; hi = Mathf.Max(hi, c.Y); }
                boss.Y = hi + 0.05f;
                var mid = new Vector3(boss.X, ys[^1] - 0.4f, 0f);
                for (int j = 0; j < 8; j++)
                {
                    int j1 = (j + 1) % 8;
                    var c = snow ? SnowC : Shade(rock, 0.04f + (H(s, 700 + j) - 0.5f) * 0.08f);
                    Face(b, top[j], cap[j], top[j1], mid, c);
                    Face(b, top[j1], cap[j], cap[j1], mid, Shade(c, -0.03f));
                    Face(b, cap[j], boss, cap[j1], mid, snow ? SnowC : Shade(rock, 0.08f + (H(s, 710 + j) - 0.5f) * 0.06f));
                }
                // the frame and the plaits round it (RuneCarving.cs)
                RuneCarving.Face(b, s, rock, y =>
                {
                    int i = 0;
                    while (i + 2 < ys.Length && y > ys[i + 1]) i++;
                    float t = Mathf.Clamp((y - ys[i]) / (ys[i + 1] - ys[i]), 0f, 1f);
                    float l = Mathf.Lerp(rings[i][0].X, rings[i + 1][0].X, t), r = Mathf.Lerp(rings[i][1].X, rings[i + 1][1].X, t);
                    return ((r - l) * 0.5f, (l + r) * 0.5f);
                });
                // the rune, cut into the face
                float hw = Mathf.Max(0.032f, s.RuneScale * 0.12f);
                var lipWay = new Vector2(0.45f, -0.9f);
                foreach (var st in s.Rune.Strokes)
                {
                    var pts = new List<Vector3>();
                    for (int q = 0; q + 1 < st.Length; q += 2) pts.Add(Point(s, st[q], st[q + 1], 0.004f));
                    for (int q = 0; q + 1 < pts.Count; q++)
                    {
                        Vector3 a = pts[q], c2 = pts[q + 1];
                        var d = (c2 - a).Normalized();
                        var n = new Vector3(-d.Y, d.X, 0f);
                        var lip = new Vector2(n.X, n.Y).Dot(lipWay) > 0f ? n : -n;
                        b.Quad(a - n * hw, c2 - n * hw, c2 + n * hw, a + n * hw, Groove, Vector3.Forward);
                        Vector3 l0 = a + lip * hw + new Vector3(0f, 0f, -0.002f), l1 = c2 + lip * hw + new Vector3(0f, 0f, -0.002f);
                        b.Quad(l0, l1, l1 + lip * 0.014f, l0 + lip * 0.014f, Lip, Vector3.Forward);
                    }
                    // (round at the joints; the ends stay square, as a chisel leaves them)
                    for (int q = 1; q + 1 < pts.Count; q++)
                        for (int m = 0; m < 8; m++)
                        {
                            var p = pts[q];
                            b.Triangle(p, p + new Vector3(Mathf.Cos(Mathf.Tau * m / 8f) * hw, Mathf.Sin(Mathf.Tau * m / 8f) * hw, 0f),
                                p + new Vector3(Mathf.Cos(Mathf.Tau * (m + 1) / 8f) * hw, Mathf.Sin(Mathf.Tau * (m + 1) / 8f) * hw, 0f), Groove, Vector3.Forward);
                        }
                }
            }
            // round its foot: a few stones (not where one stands to read it), moss, a drift, barnacles and weed
            int stones = PropMeshes.N(9, 5) + (int)(H(s, 20) * 3f);
            for (int i = 0; i < stones; i++)
            {
                float a = Mathf.Tau * H(s, 21 + i), d = s.Width + 0.25f + 0.4f * H(s, 31 + i), r = 0.1f + 0.12f * H(s, 41 + i);
                if (Mathf.Abs(Mathf.Sin(a)) > 0.8f && Mathf.Sin(a) < 0f) a += 1.2f;
                var c = rock.Darkened(0.05f + 0.1f * H(s, 51 + i));
                Func<Vector3, Color> top = null;
                if (snow) top = fn => fn.Y > 0.5f ? SnowC : c;
                b.Lump(new Vector3(Mathf.Cos(a) * d, r * 0.45f, Mathf.Sin(a) * d), new Vector3(r, r * 0.6f, r * 0.85f), c, s.Seed * 31 + i, 0, 0.2f, 0.38f, 0.1f, top);
            }
            if (green) RuneCarving.About(b, s, rock);
            if (green)
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Tau * (i + H(s, 71 + i)) / 5f;
                    b.Lump(new Vector3(Mathf.Cos(a) * s.Width * 0.9f, 0.04f, Mathf.Sin(a) * s.Thick * 1.2f), new Vector3(0.22f, 0.09f, 0.16f), Shade(Moss, (H(s, 81 + i) - 0.5f) * 0.2f), s.Seed * 37 + i, 0, 0.25f, 0.38f, 0.1f);
                }
            if (snow)
            {
                b.Lump(new Vector3(0f, 0.05f, 0.05f), new Vector3(s.Width + 0.35f, 0.22f, s.Thick + 0.3f), SnowS, s.Seed * 41, 1, 0.12f, 0.38f, 0.08f, fn => fn.Y > 0.3f ? SnowC : SnowS);
                using (b.PushXf(new Transform3D(Lean(s), Vector3.Zero)))
                    b.Lump(new Vector3(Off(s, s.Height) * 0.4f, s.Height - s.Slant * 0.5f + 0.02f, 0f), new Vector3(s.Width * 0.45f, 0.1f, s.Thick * 0.75f), SnowC, s.Seed * 43, 0, 0.12f, 0.38f, 0.05f);
            }
            if (sea || beach)
            {
                int barnacles = beach ? 6 : dress switch { SeaDress.Reef => 8, SeaDress.Kelp => 10, SeaDress.Flats or SeaDress.Bare => 6, _ => 14 };
                bool low = beach || dress == SeaDress.Flats;
                using (b.PushXf(new Transform3D(Lean(s), Vector3.Zero)))
                    for (int i = 0; i < barnacles; i++)
                    {
                        float yb = (dress == SeaDress.Flats ? 0.25f : 0.1f) + (beach ? 0.35f : low ? 0.7f : 1.6f) * H(s, 90 + i), xb = (H(s, 110 + i) - 0.5f) * s.Width * 1.4f + Off(s, yb), zb = s.Thick * (0.2f + 0.8f * H(s, 130 + i));
                        b.Cylinder(new Vector3(xb, yb, zb), new Vector3(xb, yb, zb + 0.05f), 0.04f, 0.02f, Barnacle, 6);
                    }
                for (int i = 0; i < (dress is SeaDress.Plain or SeaDress.Kelp ? 3 : 0); i++)
                {
                    float a = Mathf.Tau * H(s, 150 + i), bx = Mathf.Cos(a) * (s.Width + 0.1f), bz = Mathf.Sin(a) * (s.Thick + 0.15f) + 0.1f;
                    b.Blade(new Vector3(bx, 0f, bz), new Vector3(bx + 0.1f, 1.1f + 0.6f * H(s, 160 + i), bz + 0.1f), 0.06f, Weed, 0.3f, 4, Weed.Lightened(0.2f));
                }
                if (dress == SeaDress.Reef)
                {
                    // coral heads round its foot (not in front, where one floats to read it), and two fans at its back
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.Tau * (i + 0.5f * H(s, 170 + i)) / 5f + 0.9f;
                        if (Mathf.Sin(a) < -0.55f) a += 1.3f;
                        float d = s.Width * (0.95f + 0.5f * H(s, 175 + i)), r = 0.16f + 0.16f * H(s, 180 + i);
                        b.Lump(new Vector3(Mathf.Cos(a) * d, r * 0.4f, Mathf.Sin(a) * d * 0.9f + 0.08f), new Vector3(r, r * 0.75f, r), Corals[(i + (int)(H(s, 185) * 4f)) % 4], s.Seed * 47 + i, 1, 0.22f, 0.38f, 0.12f);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float x = (i == 0 ? -1f : 1f) * s.Width * (0.45f + 0.3f * H(s, 190 + i)), z = s.Thick + 0.12f;
                        b.Blade(new Vector3(x, 0f, z), new Vector3(x * 1.25f, 0.55f + 0.25f * H(s, 192 + i), z + 0.05f), 0.2f, Fan, 0.12f, 3, Fan.Lightened(0.25f), keel: 0.15f);
                    }
                }
                if (dress == SeaDress.Kelp)
                    // tall kelp round its back and sides, over its top
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.Pi * (0.1f + 0.8f * (i + H(s, 200 + i) * 0.6f) / 4f), bx = Mathf.Cos(a) * (s.Width + 0.25f), bz = Mathf.Sin(a) * (s.Thick + 0.3f) + 0.15f;
                        b.Blade(new Vector3(bx, 0f, bz), new Vector3(bx * 1.3f, 2.4f + 1.2f * H(s, 205 + i), bz + 0.9f), 0.11f, Kelp, 0.15f, 6, KelpTip);
                    }
                if (dress == SeaDress.Flats)
                {
                    // half sunk in a drift of sand, shells lying about
                    b.Lump(new Vector3(0f, 0.04f, 0.04f), new Vector3(s.Width + 0.45f, 0.2f, s.Thick + 0.38f), SandS, s.Seed * 41, 1, 0.12f, 0.38f, 0.08f, fn => fn.Y > 0.3f ? Sand : SandS);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = Mathf.Tau * H(s, 210 + i);
                        if (Mathf.Sin(a) < -0.6f) a += 1.4f;
                        float d = s.Width + 0.5f + 0.4f * H(s, 213 + i);
                        b.Lump(new Vector3(Mathf.Cos(a) * d, 0.03f, Mathf.Sin(a) * d), new Vector3(0.08f, 0.03f, 0.065f), Shell, s.Seed * 53 + i, 0, 0.1f, 0.38f, 0.1f);
                    }
                }
            }
            return b.ToMesh();
        }

        /// <summary>A point of the rune on the face, before the lean (MeshBuilder's transform adds it).</summary>
        static Vector3 Point(RuneStone s, float x, float y, float outward)
        {
            float yy = s.RuneFoot + y * s.RuneScale;
            return new Vector3(x * s.RuneScale + Off(s, yy), yy, -s.Thick - outward);
        }

        /// <summary>The rune's light: a strip a little wider than each groove, just in front of it (UV.x how far along the
        /// whole rune, 0 to 1; UV.y across, 0 to 1), and a disc at every joint and end. Drawn by rune_glow.gdshader.</summary>
        public static ArrayMesh Light(RuneStone s)
        {
            var b = new MeshBuilder();
            float hw = Mathf.Max(0.032f, s.RuneScale * 0.12f) * 1.6f;
            using (b.PushXf(new Transform3D(Lean(s), Vector3.Zero)))
            {
                foreach (var g in Runes.Segments(s.Rune))
                {
                    var a = Point(s, g.X0, g.Y0, 0.009f); var c = Point(s, g.X1, g.Y1, 0.009f);
                    var d = (c - a).Normalized();
                    var n = new Vector3(-d.Y, d.X, 0f) * hw;
                    int i0 = b.Vert(a - n, Vector3.Forward, Colors.White, new Vector2(g.From, 0f)), i1 = b.Vert(c - n, Vector3.Forward, Colors.White, new Vector2(g.To, 0f));
                    int i2 = b.Vert(c + n, Vector3.Forward, Colors.White, new Vector2(g.To, 1f)), i3 = b.Vert(a + n, Vector3.Forward, Colors.White, new Vector2(g.From, 1f));
                    b.Tri(i0, i1, i2); b.Tri(i0, i2, i3);
                    // a soft round end at both ends of the segment (where it meets the next, and the stroke's ends)
                    foreach (var (p, at) in new[] { (a, g.From), (c, g.To) })
                    {
                        int mid = b.Vert(p, Vector3.Forward, Colors.White, new Vector2(at, 0.5f));
                        for (int m = 0; m < 8; m++)
                        {
                            float a0 = Mathf.Tau * m / 8f, a1 = Mathf.Tau * (m + 1) / 8f;
                            int r0 = b.Vert(p + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * hw, Vector3.Forward, Colors.White, new Vector2(at, 0f));
                            int r1 = b.Vert(p + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * hw, Vector3.Forward, Colors.White, new Vector2(at, 0f));
                            b.Tri(mid, r0, r1);
                        }
                    }
                }
            }
            return b.ToMesh();
        }
    }
}
