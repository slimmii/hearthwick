// The walls of a sea room (Styles.IsSeaWall: sea stones): what stands where the land has timber and wood.
// Rounded sea stones of all sizes in rough courses on the outside, in the wall's paint, set in grey-green mortar; a band
// with a little scallop on every tile where the land has its top beam; barnacles, a starfish or a shell pressed into
// the plain stretches; a twisted shell column on every outside corner and a foot of sea rocks with sea grass and
// anemones. Windows are round portholes rimmed in mother-of-pearl, pearls round them, warm sea glass behind a cross of
// coral; a door is an arch under a scallop fan with a curtain of kelp (no leaf: one swims through it). Inside, walls of
// mother-of-pearl: soft bands of pink, aqua, lilac and cream that wave across them.
// Sketched in Blender first: tools/blender_sketch/searoom.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.SeaLife;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        /// <summary>A porthole: its radius, its centre over the floor, and half the side of the square hole it sits in.</summary>
        internal const float PortR = 0.4f, PortC = 1.45f, PortHalf = 0.46f;
        const float ArchR = DoorW * 0.5f;

        static readonly Color SeaMortar = Palette.Hex("#8ea7a2"), SeaBand = Palette.Hex("#e39a86"), SeaRock = Palette.Hex("#7f9e9c"),
            SeaRockDark = Palette.Hex("#5f807f"), SeaPearl = Palette.Hex("#fffaf2"), SeaRim = Palette.Hex("#efe2f4"), SeaCoralPale = Palette.Hex("#f7a48f"),
            SeaKelp = Palette.Hex("#4f9a5a"), SeaKelpTip = Palette.Hex("#9cc65a"), SeaSkirt = Palette.Hex("#e9d6c9"), SeaGlass = Palette.Hex("#ffdf95"),
            ColumnC = Palette.Hex("#f6e7da"), ColumnBand = Palette.Hex("#d8c2ec");
        static readonly Color[] StoneTints = { Palette.Hex("#eab3a2"), Palette.Hex("#dcc9dd"), Palette.Hex("#d3e3da"), Palette.Hex("#fbf3ea") };
        static readonly Color[] ShellCols = { Palette.Hex("#c9a3e6"), Palette.Hex("#f7b5a6"), Palette.Hex("#ffe6cf") };
        static readonly Color[] StarCols = { Palette.Hex("#f0755c"), Palette.Hex("#9d76dc"), Palette.Hex("#f2c14e") };
        static readonly Color[] NacreBands = { Palette.Hex("#f6c9dd"), Palette.Hex("#bfe9e3"), Palette.Hex("#d6c6f4"), Palette.Hex("#fbe6d0") };

        /// <summary>Is the wall being built a sea room's (MadeFor)?</summary>
        static bool SeaLook => Made == SeaTrim;
        static float H(int a, int b) => Faceted.H(a, b);

        /// <summary>The skirting board: pale shell in a sea room.</summary>
        static Color SkirtOf(Room room) => room != null && Styles.IsSeaWall(room.WallStyle) ? SeaSkirt : room?.WallStyle == Styles.Hewn ? RockSkirt : Palette.Wood;

        // ------------------------------------------------------------------ mother-of-pearl

        /// <summary>Mother-of-pearl at height y and s along the wall, a little of the paint in it.</summary>
        internal static Color Nacre(float y, float s, Color paint)
        {
            float t = 0.5f + 0.5f * Mathf.Sin(y * 2.1f + s * 0.8f + 0.9f * Mathf.Sin(s * 1.6f + y * 0.7f));
            float u = 0.5f + 0.5f * Mathf.Sin(y * 1.3f - s * 1.1f + 2.0f);
            return NacreBands[0].Lerp(NacreBands[1], t).Lerp(NacreBands[2].Lerp(NacreBands[3], t), u).Lerp(paint, 0.3f);
        }

        /// <summary>A wall face of mother-of-pearl: at(s, y) the point, n its normal, over [s0, s1] x [ya, yb] in cells of
        /// about 0.4 m so the bands can wave. key(s) is where along the wall s is, for the colours.</summary>
        static void NacreFace(MeshBuilder b, Func<float, float, Vector3> at, Func<float, Vector3> n, float s0, float s1, float ya, float yb, Color paint, Func<float, float> key)
        {
            if (s1 - s0 < 0.001f || yb - ya < 0.001f) return;
            UseToon(b);
            using var _ = b.Of(Finish.Gloss);   // (its colours come near to all sorts of things')
            int nu = Math.Max(1, Mathf.CeilToInt((s1 - s0) / 0.4f)), nv = Math.Max(1, Mathf.CeilToInt((yb - ya) / 0.4f));
            var idx = new int[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float s = s0 + (s1 - s0) * i / nu, y = ya + (yb - ya) * j / nv;
                    idx[i, j] = b.Vert(at(s, y), n(s), Nacre(y, key(s), paint), Vector2.Zero);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++) { b.Tri(idx[i, j], idx[i + 1, j], idx[i + 1, j + 1]); b.Tri(idx[i, j], idx[i + 1, j + 1], idx[i, j + 1]); }
        }

        /// <summary>Skin for a sea room's inside: mother-of-pearl on one face of a straight wall.</summary>
        static void NacreSkin(MeshBuilder b, Edge e, int side, float s0, float s1, float ya, float yb, Color paint)
        {
            var (p0, u, n) = Frame(e);
            float off = side * (WallT * 0.5f + E);
            var nn = n * side;
            float g0 = e.Vertical ? e.Z * T : e.X * T, k = e.Vertical ? e.X * 0.7f : e.Z * 0.7f;
            NacreFace(b, (s, y) => p0 + u * s + n * off + Vector3.Up * y, _ => nn, s0, s1, ya, yb, paint, s => g0 + s + k);
        }

        /// <summary>Along the top of a wall of mother-of-pearl inside: a rope of coral with little shells and pearls hung from it.</summary>
        static void NacreFrieze(MeshBuilder b, Edge e, int side, float s0, float s1, float y1)
        {
            if (!Rich || s1 - s0 < 0.3f) return;
            var (p0, u, n) = Frame(e);
            var nn = n * side;
            Vector3 P(float s, float y, float o) => p0 + u * s + nn * (WallT * 0.5f + o) + Vector3.Up * y;
            b.Rope(new[] { P(s0, y1 - 0.07f, 0.03f), P((s0 + s1) * 0.5f, y1 - 0.07f, 0.03f), P(s1, y1 - 0.07f, 0.03f) }, 0.035f, SeaCoralPale);
            int k = Math.Max(1, Mathf.RoundToInt((s1 - s0) / 0.36f));
            for (int i = 0; i < k; i++)
            {
                float s = s0 + (s1 - s0) * (i + 0.5f) / k;
                Scallop(b, P(s, y1 - 0.08f, 0.03f), Vector3.Down, nn, 0.13f, ShellCols[i % 3], 5, nv: 2, back: false);
                if (i > 0) PropMeshes.Pearl(b, P(s0 + (s1 - s0) * i / k, y1 - 0.13f, 0.04f), 0.03f);
            }
        }

        // ------------------------------------------------------------------ the stones

        /// <summary>Sea stones on a wall face: along(s) is where the face is at s (y 0), with the way along it and its
        /// outward normal. Courses and stones run on by g0 + s, so they carry on from one tile into the next. clip: how far
        /// a course reaching up to y may run (a gable's triangle), or null.</summary>
        static void SeaStones(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> along, float g0, float s0, float s1, float ya, float yb, Color paint,
            Func<float, (float Lo, float Hi)> clip = null)
        {
            UseToon(b);
            using var _ = b.Of(Finish.Wet);
            int k = 0; float y = 0f;
            while (y < yb)
            {
                float ch = 0.26f + 0.16f * H(k, 77), y0 = Math.Max(ya, y), y1 = Math.Min(yb, y + ch);
                float c0 = s0, c1 = s1;
                if (clip != null) { var (lo, hi) = clip(y1); c0 = Math.Max(s0, lo); c1 = Math.Min(s1, hi); }
                if (y1 - y0 > 0.07f && c1 - c0 > 0.1f)
                {
                    float x = -0.5f * H(k, 3); int i = 0;
                    if (g0 + c0 < x) x -= MathF.Ceiling((x - g0 - c0) / 0.62f) * 0.62f;   // (a face that starts before 0: a tower's first slot)
                    while (x < g0 + c1)
                    {
                        float l = 0.28f + 0.34f * H(k * 17 + i, 5), a = Math.Max(c0, x - g0), d = Math.Min(c1, x + l - g0);
                        if (d - a > 0.08f && x + l > g0 + c0)
                        {
                            float q = H(k * 13 + i, 9);
                            var tint = StoneTints[(int)(H(k * 31 + i, 11) * StoneTints.Length) % StoneTints.Length];
                            var col = paint.Lerp(tint, 0.25f + 0.2f * H(k * 7 + i, 13));
                            var (p, u, n) = along((a + d) * 0.5f);
                            Pebble(b, p + Vector3.Up * ((y0 + y1) * 0.5f), u, n, (d - a) * 0.5f * 1.16f - 0.012f, (y1 - y0) * 0.5f * 1.16f - 0.012f, 0.05f + 0.03f * q, col);
                        }
                        x += l; i++;
                    }
                }
                y += ch; k++;
            }
        }

        /// <summary>A flat, rounded stone lying on a wall: an oval of half sizes hw x hh, domed out by `lift`.</summary>
        static void Pebble(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float hw, float hh, float lift, Color col)
        {
            if (hw < 0.03f || hh < 0.03f) return;
            const int seg = 10;
            int centre = b.Vert(c + n * lift, n, col.Lightened(0.06f), Vector2.Zero);
            Span<int> mid = stackalloc int[seg], rim = stackalloc int[seg];
            for (int j = 0; j < seg; j++)
            {
                float a = Mathf.Tau * j / seg;
                var d = u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a);
                var dd = u * (Mathf.Cos(a) * hw) + Vector3.Up * (Mathf.Sin(a) * hh);
                mid[j] = b.Vert(c + dd * 0.65f + n * (lift * 0.72f), (n * 0.85f + d * 0.45f).Normalized(), col, Vector2.Zero);
                rim[j] = b.Vert(c + dd + n * 0.004f, (n * 0.35f + d * 0.9f).Normalized(), col.Darkened(0.07f), Vector2.Zero);
            }
            for (int j = 0; j < seg; j++)
            {
                int j1 = (j + 1) % seg;
                b.Tri(centre, mid[j], mid[j1]);
                b.Tri(mid[j], rim[j], rim[j1]); b.Tri(mid[j], rim[j1], mid[j1]);
            }
        }

        // ------------------------------------------------------------------ shells and what has settled on the walls

        /// <summary>A scallop shell standing up: its hinge at `hinge`, fanning out along `up`, its outside bulging toward
        /// `outward`. Every rib is a ridge, growth lines run across them, two little ears at the hinge; mother-of-pearl behind (back: false
        /// where nobody sees it). beads: a pearl of that size on the end of every rib.</summary>
        internal static void Scallop(MeshBuilder b, Vector3 hinge, Vector3 up, Vector3 outward, float r, Color col, int ribs = 9, float spread = 2.4f, float cup = 0.2f,
            float th = 0.025f, int nu = 0, int nv = 4, float beads = 0f, bool back = true)
        {
            UseToon(b);
            using var _ = b.Of(Finish.Gloss);
            nu = Rich ? ribs * 2 : ribs;
            if (!Rich) nv = Math.Max(1, nv / 2);
            var side = up.Cross(outward).Normalized();
            var g = new Vector3[nv + 1, nu + 1];
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, v = j / (float)nv, a = (u - 0.5f) * spread, rib = (i & 1) == 1 ? 1f : -1f, rr = r * (0.1f + 0.9f * v) * (1f + 0.045f * rib * v * v);
                    g[j, i] = hinge + side * (Mathf.Sin(a) * rr) + up * (Mathf.Cos(a) * rr)
                        + outward * (cup * r * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, v * 0.9f)) * Mathf.Cos(a * 0.6f) + 0.035f * r * rib * v);
                }
            Color pale = col.Lightened(0.55f);
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float o = (j + 1f) / nv;
                    var c = col.Lerp(pale, 0.12f + 0.2f * (i & 1) + 0.3f * o * o);
                    if (nv > 3 && j is 1 or 3) c = c.Darkened(0.09f);
                    b.Fan(c, outward, [g[j, i], g[j, i + 1], g[j + 1, i + 1], g[j + 1, i]]);
                    if (back) b.Fan(Nacre(j * 0.5f, i * 0.3f, col), -outward, [g[j, i] - outward * th, g[j, i + 1] - outward * th, g[j + 1, i + 1] - outward * th, g[j + 1, i] - outward * th]);
                }
            for (int i = 0; i < nu; i++) b.Quad(g[nv, i], g[nv, i + 1], g[nv, i + 1] - outward * th, g[nv, i] - outward * th, pale, (g[nv, i] - hinge).Normalized());
            foreach (int e in new[] { 0, nu })
                b.Quad(g[0, e], g[nv, e], g[nv, e] - outward * th, g[0, e] - outward * th, pale, side * (e == 0 ? -1f : 1f));
            if (r > 0.1f) foreach (int e in new[] { -1, 1 }) b.Lump(hinge + side * (e * r * 0.1f) + up * (r * 0.07f), new Vector3(r * 0.13f, r * 0.09f, r * 0.08f), col.Darkened(0.1f), 3 + e, Rich ? 1 : 0, 0.05f);
            if (beads > 0f) for (int i = Rich ? 1 : 0; i < nu; i += Rich ? 2 : 1) PropMeshes.Pearl(b, g[nv, i] + outward * 0.01f, beads);
        }

        internal static void Barnacles(MeshBuilder b, Vector3 p, Vector3 n, int seed)
        {
            UseToon(b);
            var side = (Mathf.Abs(n.Y) < 0.95f ? Vector3.Up : Vector3.Forward).Cross(n).Normalized(); var rise = n.Cross(side);
            var shell = Palette.Hex("#e9e4d8"); var hole = Palette.Hex("#8a8073");
            for (int k = 0; k < 5; k++)
            {
                float a = k * 2.4f + seed;
                var q = p + (side * Mathf.Cos(a) + rise * Mathf.Sin(a)) * (k > 0 ? 0.075f + 0.015f * k : 0f);
                float r = 0.035f + 0.025f * H(seed, k);
                b.Cylinder(q, q + n * 0.05f, r, r * 0.5f, shell, 7, capB: false);
                b.Cylinder(q + n * 0.05f, q + n * 0.03f, r * 0.48f, 0f, hole, 7, capA: false);
            }
        }

        internal static void Starfish(MeshBuilder b, Vector3 p, Vector3 n, Color col, float s = 0.2f)
        {
            UseToon(b);
            // (on a wall one of its arms points about up)
            var x = (Mathf.Abs(n.Y) < 0.95f ? Vector3.Up : Vector3.Forward).Cross(n).Normalized(); var y = n.Cross(x);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f + 0.3f;
                var d = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                b.Limb(new[] { p, p + d * (s * 0.55f) + n * 0.02f, p + d * s }, new[] { 0.35f * s, 0.18f * s, 0.01f }, col, 5, 0.45f, k);
            }
            b.Sphere(p + n * 0.01f, s * 0.22f, col.Lightened(0.1f), 4, 8);
            if (!Rich) return;
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f + 0.3f;
                var d = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                foreach (float q in new[] { 0.32f, 0.52f, 0.7f }) b.Lump(p + d * (s * q) + n * (s * (0.27f - 0.24f * q) + 0.012f), s * 0.05f, col.Lightened(0.45f), k, 0, 0f);
            }
        }

        /// <summary>The band where the land has its top beam, a scallop on it in the middle of the stretch, and on a plain
        /// stretch what has settled there: barnacles, a starfish, a shell pressed into the stones. at(s) is the wall face at
        /// s (y 0), with the way along it and outward.</summary>
        static void SeaDress(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s0, float s1, float y0, float y1, bool plain, int seed)
        {
            UseToon(b);
            var (mp, mu, mn) = at((s0 + s1) * 0.5f);
            Scallop(b, mp + mn * 0.07f + Vector3.Up * (y1 - 0.24f), Vector3.Up, mn, 0.3f, ShellCols[(seed & 0x7fffffff) % 3], back: false);
            // (two small ones and pearls between it and the next)
            if (Rich)
                foreach (float f in new[] { 0.02f, 0.2f, 0.8f, 0.98f })
                {
                    var (q, _, qn) = at(Mathf.Lerp(s0, s1, f));
                    if (f is 0.2f or 0.8f) PropMeshes.Pearl(b, q + qn * 0.09f + Vector3.Up * (y1 - 0.1f), 0.045f);
                    else if (f < 0.5f) Scallop(b, q + qn * 0.07f + Vector3.Up * (y1 - 0.18f), Vector3.Up, qn, 0.17f, ShellCols[((seed + 1) & 0x7fffffff) % 3], 5, nv: 2, back: false);
                }
            if (!plain) return;
            float len = s1 - s0;
            if (H(seed, 1) < 0.5f) { var (p, _, n) = at(s0 + len * (0.2f + 0.6f * H(seed, 2))); Barnacles(b, p + n * 0.035f + Vector3.Up * (y0 + 0.4f + 1.2f * H(seed, 3)), n, seed); }
            if (H(seed, 4) < 0.25f) { var (p, _, n) = at(s0 + len * (0.25f + 0.5f * H(seed, 5))); Starfish(b, p + n * 0.04f + Vector3.Up * (y0 + 0.8f + 1.0f * H(seed, 6)), n, StarCols[(seed & 0x7fffffff) % 3]); }
            if (H(seed, 8) < 0.6f)
            {
                var (p, u, n) = at(s0 + len * (0.2f + 0.6f * H(seed, 9)));
                float tilt = H(seed, 11) * 2f - 1f;
                Scallop(b, p + n * 0.05f + Vector3.Up * (y0 + 0.5f + 1.6f * H(seed, 10)), (Vector3.Up * Mathf.Cos(tilt) + u * Mathf.Sin(tilt)).Normalized(), n,
                    0.16f, ShellCols[(seed + 1 & 0x7fffffff) % 3], 7, nv: 3, back: false);
            }
        }

        /// <summary>The band only (a frieze of coral stone at the top of a straight wall, on the outside).</summary>
        static void SeaBandEdge(MeshBuilder b, Edge e, float s0, float s1, float y1, int outsideSide)
        {
            float h = WallT * 0.5f, o0 = outsideSide > 0 ? h : -h - 0.07f, o1 = outsideSide > 0 ? h + 0.07f : -h;
            EdgeBox(b, e, s0, s1, y1 - 0.2f, y1, o0, o1, SeaBand, round: 0.05f);
        }

        // ------------------------------------------------------------------ portholes and the arch

        /// <summary>Fills a square hole (half side `half`, centred on c, in the plane of u and up) down to a round one of
        /// radius rIn, between n0 and n1 along n: what makes portholes and arches of the grid's square openings. top: only
        /// the upper half (an arch).</summary>
        static void RoundPlate(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float half, float rIn, float n0, float n1, Color col, bool top = false)
        {
            const int seg = 24;
            Vector3 prevI = default, prevO = default;
            for (int k = 0; k <= seg; k++)
            {
                float a = (top ? Mathf.Pi : Mathf.Tau) * k / seg;
                var d = u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a);
                float reach = half / Math.Max(Math.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))), 1e-4f);
                Vector3 pi = c + d * rIn, po = c + d * reach;
                if (k > 0)
                {
                    b.Quad(prevI + n * n1, prevO + n * n1, po + n * n1, pi + n * n1, col, n);
                    b.Quad(prevI + n * n0, pi + n * n0, po + n * n0, prevO + n * n0, col, -n);
                    var inward = -(u * Mathf.Cos(a - Mathf.Pi / seg) + Vector3.Up * Mathf.Sin(a - Mathf.Pi / seg));
                    b.Quad(prevI + n * n0, prevI + n * n1, pi + n * n1, pi + n * n0, col.Darkened(0.1f), inward);
                }
                prevI = pi; prevO = po;
            }
        }

        /// <summary>A porthole in a square hole centred on c (u along the wall, n across it, out toward outward = n * side;
        /// side 0: both faces are outside walls' or inside's). Rims of mother-of-pearl, pearls round the outside one, warm
        /// sea glass behind a cross of coral.</summary>
        static void Porthole(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, int side, bool cut)
        {
            float h = WallT * 0.5f;
            UseToon(b);
            RoundPlate(b, c, u, n, PortHalf, PortR, -h, h, SeaMortar);
            foreach (int sg in new[] { -1, 1 })
            {
                var q = c + n * (sg * (h + 0.03f));
                var ring = new Vector3[21];
                for (int k = 0; k <= 20; k++) { float a = Mathf.Tau * k / 20; ring[k] = q + (u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * (PortR + 0.03f); }
                b.Tube(ring, 0.07f, SeaRim, 6, false);
                if (sg == side && !cut)
                    for (int k = 0; k < 8; k++)
                    {
                        float a = Mathf.Tau * k / 8 + 0.4f;
                        PropMeshes.Pearl(b, q + (u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * (PortR + 0.13f) + n * (sg * 0.03f), 0.045f);
                    }
                // inside a ring of petals over the corners of the square hole; outside a scallop for a shutter on each side and a bowl of
                // anemones under it
                if (sg != side) PortPetals(b, c + n * (sg * (h + 0.012f)), u, n * sg);
                else if (!cut && Rich) PortDress(b, c + n * (sg * (h + 0.05f)), u, n * sg);
            }
            b.Use(Mat.NightGlow);
            var disc = new Vector3[24];
            for (int k = 0; k < 24; k++) { float a = Mathf.Tau * k / 24; disc[k] = c + (u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * PortR; }
            foreach (int sg in new[] { -1, 1 })
                for (int k = 0; k < 24; k++) b.Triangle(c + n * (sg * 0.01f), disc[k] + n * (sg * 0.01f), disc[(k + 1) % 24] + n * (sg * 0.01f), Made.Glass, n * sg);
            UseToon(b);
            b.Cylinder(c - u * PortR, c + u * PortR, 0.025f, 0.025f, SeaCoralPale, 6);
            b.Cylinder(c - Vector3.Up * PortR, c + Vector3.Up * PortR, 0.025f, 0.025f, SeaCoralPale, 6);
        }

        /// <summary>Round a porthole on the inside: twelve petals of shell, as wide as the square hole's corners.</summary>
        static void PortPetals(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n)
        {
            using var _ = b.Of(Finish.Gloss);
            const int K = 12;
            Vector3 Q(float a, float r, float o) => c + (u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * r + n * o;
            for (int k = 0; k < K; k++)
            {
                float a = Mathf.Tau * (k + 0.5f) / K, w = Mathf.Pi / K;
                var col = ShellCols[k % 2 == 0 ? 1 : 2];
                foreach (int s in new[] { -1, 1 })
                    b.Fan(s < 0 ? col : col.Lightened(0.35f), n + (u * -Mathf.Sin(a) + Vector3.Up * Mathf.Cos(a)) * (s * 0.4f),
                        [Q(a, PortR, 0.05f), Q(a + s * w, PortR, 0.01f), Q(a + s * w * 1.02f, PortR + 0.2f, 0.004f), Q(a + s * w * 0.5f, PortR + 0.285f, 0.008f), Q(a, PortR + 0.31f, 0.02f)]);
            }
        }

        /// <summary>Beside and under a porthole on the outside.</summary>
        static void PortDress(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n)
        {
            int seed = Mathf.RoundToInt(c.X * 7f + c.Z * 13f + c.Y * 3f);
            var col = ShellCols[(seed & 0x7fffffff) % 3];
            foreach (int s in new[] { -1, 1 }) Scallop(b, c + u * (s * (PortR + 0.06f)), u * s, n, 0.27f, col, 7, 2.3f, 0.25f, nv: 3);
            var bowl = c + Vector3.Down * (PortR + 0.3f) + n * 0.12f;
            Scallop(b, bowl + Vector3.Down * 0.1f + n * 0.06f, Vector3.Up, n, 0.26f, ShellCols[((seed + 1) & 0x7fffffff) % 3], 9, 2.6f, 0.2f, nv: 3);
            for (int k = 0; k < 7; k++)
            {
                float x = (k - 3) * 0.075f;
                var p = bowl + u * x + Vector3.Up * (0.02f - Mathf.Abs(x) * 0.2f) - n * (0.03f * (k & 1));
                var tint = StarCols[(k + seed & 0x7fffffff) % 3];
                if ((k & 1) == 0) { b.Limb(new[] { p, p + Vector3.Up * 0.09f + u * x * 0.2f, p + Vector3.Up * 0.16f + u * x * 0.5f }, new[] { 0.028f, 0.024f, 0.036f }, tint, 6, 0.45f, k, null, tint.Darkened(0.45f)); continue; }
                foreach (int e in new[] { -1, 1 }) b.Blade(p, p + Vector3.Up * (0.26f + 0.06f * H(seed, k)) + u * (x * 0.6f + e * 0.05f) + n * 0.04f, 0.05f, SeaKelp, 0.1f * e, 3, SeaKelpTip);
            }
        }

        /// <summary>A doorway as an arch: foot the middle of its sill (y0), u along the wall, n across, outward = n * side.
        /// The top corners of the square hole filled round, a roll of coral up the jambs and round the arch on both faces,
        /// a scallop fan over it outside, and a curtain of kelp hung in the wall's middle, parted where one swims
        /// through.</summary>
        static void SeaArch(MeshBuilder b, Vector3 foot, Vector3 u, Vector3 n, int side, float top, bool cut)
        {
            float h = WallT * 0.5f, y0 = foot.Y;
            var c = foot + Vector3.Up * (top - y0 - ArchR);
            UseToon(b);
            if (!cut) RoundPlate(b, c, u, n, ArchR, ArchR, -h, h, SeaMortar, top: true);
            var path = new List<Vector3> { foot - u * ArchR };
            if (cut) path.Add(foot - u * ArchR + Vector3.Up * (top - y0));
            else for (int k = 0; k <= 16; k++) { float a = Mathf.Pi * k / 16; path.Add(c + (-u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * (ArchR + 0.02f)); }
            path.Add(foot + u * ArchR);
            if (cut) path.Insert(path.Count - 1, foot + u * ArchR + Vector3.Up * (top - y0));
            foreach (int sg in new[] { -1, 1 })
            {
                var pts = new Vector3[path.Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = path[i] + n * (sg * (h + 0.02f));
                if (cut) { b.Tube(new[] { pts[0], pts[1] }, 0.09f, SeaCoralPale, 8); b.Tube(new[] { pts[^2], pts[^1] }, 0.09f, SeaCoralPale, 8); }
                else b.Tube(pts, 0.09f, SeaCoralPale, 8);
            }
            if (cut) return;
            var outward = side != 0 ? n * side : n;
            Scallop(b, c + outward * (h + 0.1f) + Vector3.Up * (ArchR - 0.12f), Vector3.Up, outward, 0.62f, ShellCols[1], ribs: 13, spread: 2.2f, th: 0.04f, nv: 5, beads: side != 0 ? 0.034f : 0f);
            // outside, on each side a sprig of coral that holds a lit pearl
            if (side != 0)
                foreach (int e in new[] { -1, 1 })
                {
                    Vector3 At(float x, float y, float z) => foot + u * (e * x) + Vector3.Up * y + outward * (h + z);
                    PropMeshes.Twig(b, new[] { At(ArchR + 0.12f, 1.05f, 0f), At(ArchR + 0.15f, 1.25f, 0.13f), At(ArchR + 0.13f, 1.5f, 0.17f) }, new[] { 0.045f, 0.036f, 0.028f }, SeaBand, e + 5, 4);
                    b.Use(Mat.NightGlow);
                    b.Sphere(At(ArchR + 0.13f, 1.6f, 0.17f), 0.085f, SeaGlass, 6, 10);
                    UseToon(b);
                    if (Rich) Starfish(b, At(ArchR + 0.1f, 2.0f, 0.03f), outward, StarCols[e > 0 ? 0 : 2], 0.11f);
                }
            for (int k = 0; k < 12; k++)
            {
                float s = -ArchR + 0.04f + (2f * ArchR - 0.08f) * k / 11f, t = s / ArchR;
                float yt = (c.Y - y0) + Mathf.Sqrt(Mathf.Max(0f, ArchR * ArchR - s * s)) - 0.03f;
                var kfoot = foot + u * s + Vector3.Up * yt;
                var tip = foot + u * (s + t * 0.18f) + Vector3.Up * (0.12f + 0.1f * H(k, 9)) + n * (0.03f * Mathf.Sin(k * 1.7f));
                b.Blade(kfoot, tip, 0.085f, SeaKelp, 0.08f * (k % 2 == 1 ? 1 : -1), 4, SeaKelpTip, 0.1f, 0.1f);
            }
        }

        // ------------------------------------------------------------------ corners and the foot

        /// <summary>A twisted shell column at an outside corner, a lump of coral stone for its cap.</summary>
        static void SeaColumn(MeshBuilder b, Vector3 foot, float y0, float y1, int seed)
        {
            UseToon(b);
            int n = Math.Max(2, (int)((y1 - y0) / 0.14f));
            var prof = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) prof[i] = new Vector2(0.2f + 0.03f * Mathf.Sin(i * 0.9f), y0 + (y1 - y0) * i / n);
            b.Turned(foot, prof, ColumnC, 10, 0.5f, seed, i => ColumnC.Lerp(ColumnBand, 0.5f + 0.5f * Mathf.Sin(i * 0.5f)), j => j % 2 == 1 ? 1.18f : 1f, 0.25f);
            b.Lump(foot + Vector3.Up * (y1 - 0.08f), new Vector3(0.27f, 0.13f, 0.27f), SeaBand, seed, 1, 0.08f);
        }

        /// <summary>A foot of sea rocks along a wall: at(s) the wall's outside face at s (y 0), over [s0, s1], and now and
        /// then sea grass or an anemone in front of it.</summary>
        static void SeaRocks(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s0, float s1, int seed)
        {
            UseToon(b);
            int k = 0; float s = s0;
            while (s < s1 - 0.05f)
            {
                float l = Math.Min(s1 - s, 0.42f + 0.25f * H(seed, k));
                var (p, _, n) = at(s + l * 0.5f);
                b.Lump(p + n * 0.02f + Vector3.Up * 0.12f, new Vector3(l * 0.6f, 0.24f + 0.06f * H(k, 2), 0.2f), SeaRock.Lerp(SeaRockDark, H(seed + k, 7) * 0.5f), seed * 7 + k, 1, 0.14f);
                s += l; k++;
            }
            for (int j = 0; j < 3; j++)
            {
                if (H(seed, j + 20) < 0.55f) continue;
                var (p, _, n) = at(s0 + (s1 - s0) * H(seed, j + 30));
                var pos = p + n * 0.28f;
                if (j == 1)
                {
                    b.Use(SeaMat.Sway(0.05f, 0.35f));
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, j * 2f).Scaled(Vector3.One * 0.8f), pos)))
                        SeaGardenMeshes.Into(b, SeaGardenMeshes.SoftTints[(seed & 0x7fffffff) % SeaGardenMeshes.SoftTints.Length], SeaGardenMeshes.Anemone);
                }
                else
                {
                    b.Use(SeaMat.Leaf(0.16f, 0.7f));
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, j * 2f).Scaled(Vector3.One * 0.8f), pos)))
                        SeaGardenMeshes.Into(b, Palette.Hex("#62b060"), SeaGardenMeshes.Grass);
                }
                UseToon(b);
            }
        }
    }
}
