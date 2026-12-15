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
        static Color SkirtOf(Room room) => room != null && Styles.IsSeaWall(room.WallStyle) ? SeaSkirt : Palette.Wood;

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

        // ------------------------------------------------------------------ the stones

        /// <summary>Sea stones on a wall face: along(s) is where the face is at s (y 0), with the way along it and its
        /// outward normal. Courses and stones run on by g0 + s, so they carry on from one tile into the next. clip: how far
        /// a course reaching up to y may run (a gable's triangle), or null.</summary>
        static void SeaStones(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> along, float g0, float s0, float s1, float ya, float yb, Color paint,
            Func<float, (float Lo, float Hi)> clip = null)
        {
            UseToon(b);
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
        /// `outward`. Ribbed, with growth lines; mother-of-pearl behind.</summary>
        internal static void Scallop(MeshBuilder b, Vector3 hinge, Vector3 up, Vector3 outward, float r, Color col, int ribs = 9, float spread = 2.4f, float cup = 0.2f,
            float th = 0.025f, int nu = 16, int nv = 4)
        {
            UseToon(b);
            var side = up.Cross(outward).Normalized();
            Vector3 F(float u, float v)
            {
                float a = (u - 0.5f) * spread, w = Mathf.Cos(u * ribs * Mathf.Tau), rr = r * (0.1f + 0.9f * v) * (1f + 0.035f * w * v * v * v);
                return hinge + side * (Mathf.Sin(a) * rr) + up * (Mathf.Cos(a) * rr)
                    + outward * (cup * r * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, v * 0.9f)) * Mathf.Cos(a * 0.6f) + 0.05f * r * w * v);
            }
            Color C(float u, float v)
            {
                float w = 0.5f + 0.5f * Mathf.Cos(u * ribs * Mathf.Tau);
                var c = col.Lerp(col.Lightened(0.45f), w * 0.7f);
                return (v * 5f) % 1f < 0.12f && v > 0.2f ? c.Darkened(0.12f) : c;
            }
            var P = new Vector3[nu + 1, nv + 1]; var N = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) P[i, j] = F(i / (float)nu, j / (float)nv);
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    var du = P[Math.Min(nu, i + 1), j] - P[Math.Max(0, i - 1), j];
                    var dv = P[i, Math.Min(nv, j + 1)] - P[i, Math.Max(0, j - 1)];
                    var nn = du.Cross(dv);
                    if (nn.LengthSquared() < 1e-10f) nn = outward;
                    nn = nn.Normalized();
                    if (nn.Dot(outward) < 0) nn = -nn;
                    N[i, j] = nn;
                }
            var front = new int[nu + 1, nv + 1]; var back = new int[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    front[i, j] = b.Vert(P[i, j], N[i, j], C(i / (float)nu, j / (float)nv), Vector2.Zero);
                    back[i, j] = b.Vert(P[i, j] - N[i, j] * th, -N[i, j], Nacre(j * 0.5f, i * 0.3f, col), Vector2.Zero);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    b.Tri(front[i, j], front[i + 1, j], front[i + 1, j + 1]); b.Tri(front[i, j], front[i + 1, j + 1], front[i, j + 1]);
                    b.Tri(back[i, j], back[i + 1, j + 1], back[i + 1, j]); b.Tri(back[i, j], back[i, j + 1], back[i + 1, j + 1]);
                }
            // the rim, closing front and back
            var rimC = col.Darkened(0.08f);
            void Strip(Vector3 a0, Vector3 a1, Vector3 n0, Vector3 n1, float t)
            {
                b.Quad(a0, a1, a1 - n1 * t, a0 - n0 * t, rimC);
            }
            for (int i = 0; i < nu; i++) Strip(P[i, nv], P[i + 1, nv], N[i, nv], N[i + 1, nv], th);
            for (int j = 0; j < nv; j++) { Strip(P[0, j], P[0, j + 1], N[0, j], N[0, j + 1], th); Strip(P[nu, j], P[nu, j + 1], N[nu, j], N[nu, j + 1], th); }
            b.Ellipsoid(hinge + outward * (r * 0.02f), new Vector3(r * 0.18f, r * 0.1f, r * 0.18f), col.Darkened(0.1f), 4, 8);
        }

        static void Barnacles(MeshBuilder b, Vector3 p, Vector3 n, int seed)
        {
            UseToon(b);
            var side = Vector3.Up.Cross(n).Normalized();
            var shell = Palette.Hex("#e9e4d8"); var hole = Palette.Hex("#8a8073");
            for (int k = 0; k < 5; k++)
            {
                float a = k * 2.4f + seed;
                var q = p + (side * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * (k > 0 ? 0.1f + 0.02f * k : 0f);
                float r = 0.05f + 0.025f * H(seed, k);
                b.Cylinder(q, q + n * 0.05f, r, r * 0.5f, shell, 7, capB: false);
                b.Cylinder(q + n * 0.05f, q + n * 0.03f, r * 0.48f, 0f, hole, 7, capA: false);
            }
        }

        internal static void Starfish(MeshBuilder b, Vector3 p, Vector3 n, Color col, float s = 0.2f)
        {
            UseToon(b);
            var x = Vector3.Up.Cross(n).Normalized();
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f + 0.3f;
                var d = x * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a);
                b.Limb(new[] { p, p + d * (s * 0.55f) + n * 0.02f, p + d * s }, new[] { 0.35f * s, 0.18f * s, 0.01f }, col, 5, 0.45f, k);
            }
            b.Sphere(p + n * 0.01f, s * 0.22f, col.Lightened(0.1f), 4, 8);
        }

        /// <summary>The band where the land has its top beam, a scallop on it in the middle of the stretch, and on a plain
        /// stretch what has settled there: barnacles, a starfish, a shell pressed into the stones. at(s) is the wall face at
        /// s (y 0), with the way along it and outward.</summary>
        static void SeaDress(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s0, float s1, float y0, float y1, bool plain, int seed)
        {
            UseToon(b);
            var (mp, mu, mn) = at((s0 + s1) * 0.5f);
            Scallop(b, mp + mn * 0.07f + Vector3.Up * (y1 - 0.24f), Vector3.Up, mn, 0.3f, ShellCols[(seed & 0x7fffffff) % 3]);
            if (!plain) return;
            float len = s1 - s0;
            if (H(seed, 1) < 0.5f) { var (p, _, n) = at(s0 + len * (0.2f + 0.6f * H(seed, 2))); Barnacles(b, p + n * 0.035f + Vector3.Up * (y0 + 0.4f + 1.2f * H(seed, 3)), n, seed); }
            if (H(seed, 4) < 0.25f) { var (p, _, n) = at(s0 + len * (0.25f + 0.5f * H(seed, 5))); Starfish(b, p + n * 0.04f + Vector3.Up * (y0 + 0.8f + 1.0f * H(seed, 6)), n, StarCols[(seed & 0x7fffffff) % 3]); }
            if (H(seed, 8) < 0.6f)
            {
                var (p, u, n) = at(s0 + len * (0.2f + 0.6f * H(seed, 9)));
                float tilt = H(seed, 11) * 2f - 1f;
                Scallop(b, p + n * 0.05f + Vector3.Up * (y0 + 0.5f + 1.6f * H(seed, 10)), (Vector3.Up * Mathf.Cos(tilt) + u * Mathf.Sin(tilt)).Normalized(), n,
                    0.16f, ShellCols[(seed + 1 & 0x7fffffff) % 3], nu: 12, nv: 3);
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
                        b.Sphere(q + (u * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a)) * (PortR + 0.13f) + n * (sg * 0.03f), 0.045f, SeaPearl, 3, 6);
                    }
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
            Scallop(b, c + outward * (h + 0.1f) + Vector3.Up * (ArchR - 0.12f), Vector3.Up, outward, 0.62f, ShellCols[1], ribs: 13, spread: 2.2f, th: 0.04f, nu: 30, nv: 6);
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
                    b.Use(SeaMat.Sway(0.16f, 0.7f));
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, j * 2f).Scaled(Vector3.One * 0.8f), pos)))
                        SeaGardenMeshes.Into(b, Palette.Hex("#62b060"), SeaGardenMeshes.Grass);
                }
                UseToon(b);
            }
        }
    }
}
