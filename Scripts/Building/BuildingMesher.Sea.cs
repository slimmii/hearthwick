// The sea's building materials: what a house looks like when its walls are sea stones and its roof is shells. The
// shapes are the land's (BuildingMesher.cs, .Pudgy.cs, .Arcs.cs); a Trim says what their timbers, frames, plinth, glass and
// doorknobs are made of, and goes by the outside walls of the room being built. A roof of shells has scallops for tiles
// on the same puffed slopes, a tower a snail shell in place of its cone, and a chimney is a tube sponge.
// The walls themselves are BuildingMesher.SeaWalls.cs. Sketched in Blender first: tools/blender_sketch/seahouse.py (the
// roof of shells) and searoom.py (the sea room, outside, inside and its furniture).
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
        /// <summary>What the parts of a house that are not painted are made of.</summary>
        sealed record Trim(Color Beam, Color Frame, Color Stone, Color Wood, Color WoodDark, Color Glass, Color Shutter, Color Knob, Color Leaf, Color[] Flowers);

        static readonly Trim LandTrim = new(Palette.WoodDark, Palette.Wood, Palette.Hex("#9c968c"), Palette.Wood, Palette.WoodDark, Palette.Hex("#bfe3f0"),
            Palette.Hex("#3fa7b8"), Palette.Gold, Palette.Leaf,
            new[] { Palette.Hex("#f3a6b8"), Palette.Hex("#d9553f"), Palette.Hex("#f2c14e"), Palette.Hex("#fbf7ee"), Palette.Hex("#8a5ac9") });

        // (a sea room's: no wood anywhere. Its walls, windows and doors are BuildingMesher.SeaWalls.cs's; this is what the
        // shared parts are made of: the step and the floor's rim in sea rock, the glass warm sea glass, the knob a pearl)
        static readonly Trim SeaTrim = new(Palette.Hex("#e39a86"), Palette.Hex("#f7a48f"), Palette.Hex("#7f9e9c"), Palette.Hex("#e9d6c9"), Palette.Hex("#5f807f"),
            Palette.Hex("#ffdf95"), Palette.Hex("#45b5b0"), Palette.Hex("#fffaf2"), Palette.Hex("#3f9f86"),
            new[] { Palette.Hex("#e88cc0"), Palette.Hex("#f0755c"), Palette.Hex("#f2c14e"), Palette.Hex("#fff0f6"), Palette.Hex("#9d76dc") });

        // (per thread: lots may be meshed off the main thread)
        [ThreadStatic] static Trim trimNow;
        static Trim Made => trimNow ?? LandTrim;
        /// <summary>From here on build with what goes with this room's outside walls (null: the land's).</summary>
        static void MadeFor(Room room) => trimNow = room != null && Styles.IsSeaWall(room.WallStyle) ? SeaTrim : LandTrim;

        static Color Beam => Made.Beam;
        static Color FoundationC => Made.Stone;

        static readonly Color ShellCream = Palette.Hex("#ffe9c6"), ShellBand = Palette.Hex("#45b5b0"), ShellTip = Palette.Hex("#9d76dc");

        // ------------------------------------------------------------------ scallops

        /// <summary>Scallop shells laid over a slope like tiles, in rows from the eave up, every other row half a shell along.
        /// at(u, t): the slope (t 0 at the eave .. 1 at the top), normal(u) its normal there, lift(t) how far its surface
        /// lies over at. A row holds as many shells as fit it, so a slope that narrows keeps them all one size.</summary>
        static void Scallops(MeshBuilder b, Func<float, float, Vector3> at, Func<float, Vector3> normal, Func<float, float> lift, Color col, int seed)
        {
            const float size = 0.62f;
            const int m = 6;
            UseToon(b);
            int rows = Math.Max(3, Mathf.RoundToInt(at(0.5f, 0).DistanceTo(at(0.5f, 1)) / 0.5f));
            var pal = new[] { col, col.Lightened(0.14f), col.Lerp(ShellCream, 0.4f), col.Lerp(ShellCream, 0.62f), col.Lightened(0.14f) };
            Span<Vector3> rim = stackalloc Vector3[m + 3];
            for (int k = 0; k < rows; k++)
            {
                float t0 = k / (float)rows, tTop = Mathf.Min(1f, t0 + 1.35f / rows);
                // (the row's width along the slope, which may be bent)
                float wide = 0f;
                for (int i = 0; i < 8; i++) wide += at(i / 8f, t0).DistanceTo(at((i + 1) / 8f, t0));
                int n = Math.Max(1, Mathf.RoundToInt(wide / size));
                bool odd = (k & 1) == 1;
                for (int i = odd ? -1 : 0; i < n; i++)
                {
                    float u0 = (i + (odd ? 0.5f : 0f)) / n, du = 1f / n, um = Mathf.Clamp(u0 + du * 0.5f, 0f, 1f);
                    var nn = normal(um);
                    Vector3 Q(float u, float t, float up)
                    {
                        u = Mathf.Clamp(u, 0f, 1f); t = Mathf.Clamp(t, 0f, 1f);
                        return at(u, t) + nn * (lift(t) + up);
                    }
                    var c = pal[Shade(seed + k * 57 + i * 131, pal.Length)];
                    var top = Q(um, tTop, 0.02f);
                    rim[0] = Q(um - du * 0.4f, tTop, 0.02f);
                    for (int j = 0; j <= m; j++)
                    {
                        float a = Mathf.Pi * j / m;
                        rim[j + 1] = Q(um - Mathf.Cos(a) * du * 0.52f, t0 + (1f - Mathf.Sin(a)) * 0.5f / rows, 0.09f + (j % 2 == 1 ? 0.02f : 0f));
                    }
                    rim[m + 2] = Q(um + du * 0.4f, tTop, 0.02f);
                    Color light = c.Lightened(0.28f), foot = c.Darkened(0.2f);
                    for (int j = 0; j + 1 < rim.Length; j++)
                    {
                        // a rib and a groove by turns
                        var cc = j % 2 == 1 ? light : c;
                        Vector3 p = rim[j], q = rim[j + 1];
                        if ((p - top).Cross(q - top).LengthSquared() < 1e-9f) continue;
                        var fn = (p - top).Cross(q - top).Normalized();
                        if (fn.Dot(nn) < 0) fn = -fn;
                        int v0 = b.Vert(top, fn, c, Vector2.Zero), v1 = b.Vert(p, fn, cc, Vector2.Zero), v2 = b.Vert(q, fn, cc, Vector2.Zero);
                        b.Tri(v0, v1, v2);
                        // (its thickness, along the rim only)
                        if (j > 0 && j <= m) b.Quad(p, q, q - nn * 0.09f, p - nn * 0.09f, foot, ((p + q) * 0.5f - top).Normalized());
                    }
                }
            }
        }

        static int Shade(int h, int n)
        {
            uint x = unchecked((uint)h * 2654435761u);
            x ^= x >> 15; x *= 2246822519u; x ^= x >> 13;
            return (int)(x % (uint)n);
        }

        // ------------------------------------------------------------------ the snail shell on a tower

        /// <summary>How high a shell roof stands over its eaves line.</summary>
        /// <summary>The roofs as something solid (into r.RoofBoxes), in steps that keep inside their slopes: on land nobody gets up
        /// there, but a mermaid would swim in and out through them.</summary>
        static void SolidRoofs(LotModel m, int level, BuildingMeshes r)
        {
            const int steps = 4;
            float yb = FloorY(level + 1);
            bool flat = m.RoofShape == "flat", hip = m.RoofShape == "hip";
            void Box(Vector3 c, float wx, float h, float wz) => r.RoofBoxes.Add(new BoxShapeSpec { Center = c, Size = new Vector3(wx, h, wz), Level = level, Layer = World.Terrain.LayerProp });
            foreach (var rc in m.RoofRects(level))
            {
                float wx = rc.W * T, wz = rc.D * T, cx = (rc.X + rc.W * 0.5f) * T, cz = (rc.Z + rc.D * 0.5f) * T;
                if (flat) { Box(new Vector3(cx, yb + 0.15f, cz), wx, 0.4f, wz); continue; }
                float rh = Math.Min(wx, wz) * 0.5f * RoofPitch, step = rh / steps;
                for (int k = 0; k < steps; k++)
                {
                    float inset = k * step / RoofPitch * 2f;
                    Box(new Vector3(cx, yb + (k + 0.5f) * step, cz), wx - (hip || wx < wz ? inset : 0f), step + 0.02f, wz - (hip || wz <= wx ? inset : 0f));
                }
            }
            foreach (var rd in m.RoofRounds(level))
            {
                float rise = flat ? 0.4f : IsShell(m, rd) ? ShellRise(rd) : ConeRise(rd), reach = rd.R * T, step = rise / steps;
                for (int k = 0; k < (flat ? 1 : steps); k++)
                {
                    // (a square inside the circle and one turned across it: near enough to round)
                    float half = reach * (flat ? 1f : 1f - (float)k / steps) * 0.78f, h = flat ? rise : step;
                    var c = new Vector3(rd.Cx * T, yb + (k + 0.5f) * h, rd.Cz * T);
                    Box(c, half * 2f, h + 0.02f, half * 2f);
                    r.RoofBoxes.Add(new BoxShapeSpec { Center = c, Size = new Vector3(half * 2f, h + 0.02f, half * 2f), Basis = new Basis(Vector3.Up, Mathf.Pi * 0.25f), Level = level, Layer = World.Terrain.LayerProp });
                }
            }
        }

        static float ShellRise(Round rd) => ShellReach(rd) * 1.32f;
        static float ShellReach(Round rd) => rd.R * T + WallT * 0.5f + RoofOverhang;

        /// <summary>A snail shell for a tower's roof: a whorl as wide as the eaves that winds up into smaller ones, its
        /// lowest turn reaching down to the top of the wall all round, a pearl on the tip. snow: lying on its whorls.</summary>
        static void ShellRoof(MeshBuilder b, Round rd, float yb, Color col, bool snow)
        {
            var c = RoundCentre(rd);
            float re = ShellReach(rd), rise = ShellRise(rd);
            const float turns = 4.2f, growth = 1.55f;
            const int np = 16;
            int nt = re > 3f ? 44 : 34, n = Mathf.CeilToInt(turns * nt);
            var g = new Vector3[n + 1, np];
            var mid = new Vector3[n + 1];
            var cols = new Color[n + 1, np];
            const float start = 2.6f;                 // (its mouth to the back of the lot, off to a side)
            var rose = col.Lerp(ShellCream, 0.5f);
            for (int i = 0; i <= n; i++)
            {
                float th = Mathf.Tau * turns * i / n, s = Mathf.Pow(growth, -th / Mathf.Tau);
                float rib = Mathf.Cos(th * 12f), a = re * 0.43f * s * (1f + 0.035f * rib), rc = re * 0.57f * s;
                float y = yb + 0.42f + rise * (1f - s);
                // the first turn's underside reaches the wall, and eases off where the second turn covers it
                float skirt = 1f - Noise01(Mathf.Tau, Mathf.Tau + 0.7f, th);
                var dir = ADir(-th - start);
                mid[i] = c + dir * rc + Vector3.Up * y;
                for (int j = 0; j < np; j++)
                {
                    float ph = Mathf.Tau * j / np, sn = Mathf.Sin(ph), h = a * 0.92f;
                    if (sn < 0f) h += (Mathf.Max(h, y - yb + 0.22f) - h) * skirt;
                    g[i, j] = c + dir * (rc + a * Mathf.Cos(ph)) + Vector3.Up * (y + h * sn);
                    var k = ShellCream.Lerp(rose, 0.5f - 0.5f * rib);
                    if (j is 2 or 3) k = col;                     // a band on the shoulder, a line round the belly
                    if (j == 0) k = ShellBand.Lerp(k, 0.2f);
                    k = k.Lerp(ShellTip, Noise01(0.12f, 0.75f, i / (float)n) * 0.8f);
                    if (snow && j is >= 2 and <= 6) k = RoofSnow;
                    cols[i, j] = k;
                }
            }
            UseToon(b);
            // (the mouth of the first turn: a hollow of mother-of-pearl with a lip)
            var pearl = rose.Lerp(Palette.Hex("#ffd9d2"), 0.5f);
            var back = -(mid[1] - mid[0]).Normalized();
            var lip = new Vector3[np + 1]; var lr = new float[np + 1];
            for (int j = 0; j <= np; j++) { lip[j] = g[0, j % np]; lr[j] = 0.1f; }
            for (int j = 0; j < np; j++) b.Triangle(mid[0] - back * 0.45f, lip[j], lip[j + 1], pearl, back);
            b.Sweep(lip, lr, lr, ShellCream, 6);
            b.Grid(g, col, wrapU: true, colorAt: (i, j) => cols[i, j], inside: (i, j) => mid[i]);
            // the eave: the underside of the overhang, and a roll round it like the other roofs'
            int seg = Math.Max(16, Mathf.CeilToInt(Mathf.Tau * re / 0.35f));
            var under = rose.Darkened(0.2f);
            var ep = new Vector3[seg + 1]; var er = new float[seg + 1];
            for (int i = 0; i <= seg; i++) { ep[i] = c + ADir(Mathf.Tau * i / seg) * (re - 0.36f) + Vector3.Up * (yb + 0.06f); er[i] = 0.13f; }
            for (int i = 0; i < seg; i++) b.Triangle(c + Vector3.Up * (yb + 0.02f), ep[i], ep[i + 1], under, Vector3.Down);
            b.Sweep(ep, er, er, col.Darkened(0.12f), 8);
            var tip = mid[n];
            b.Sphere(tip + Vector3.Up * 0.2f, 0.2f, SeaTrim.Knob, 8, 12);
        }

        /// <summary>0 below a, 1 over b, eased between.</summary>
        static float Noise01(float a, float b, float x)
        {
            float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // ------------------------------------------------------------------ the chimney

        static readonly Color SpongeC = Palette.Hex("#e8c93e");

        /// <summary>A chimney under a roof of shells: a tube sponge, two small ones leaning against its foot.</summary>
        static void Sponge(MeshBuilder b, Vector3 foot, float height)
        {
            UseToon(b);
            void Pipe(Vector3 p, float r, float h, float from, int seg)
            {
                var prof = new[] { new Vector2(r * 0.78f, from), new Vector2(r * 0.95f, from + (h - from) * 0.5f), new Vector2(r * 1.14f, h - 0.05f), new Vector2(r * 1.06f, h), new Vector2(r * 0.72f, h - 0.01f), new Vector2(r * 0.6f, h - 0.35f), new Vector2(0, h - 0.4f) };
                var c = new[] { SpongeC.Darkened(0.15f), SpongeC, SpongeC.Lightened(0.14f), SpongeC.Lightened(0.22f), SpongeC, SpongeC.Darkened(0.45f), SpongeC.Darkened(0.5f) };
                b.Lathe(p, prof, SpongeC, seg, 1f, (a, _) => 1f + 0.05f * Mathf.Cos(a * 5f), (i, _) => c[i]);
            }
            Pipe(foot, 0.4f, height, 0f, 14);
            Pipe(foot + new Vector3(0.46f, 0, 0.12f), 0.22f, height - 0.55f, 0f, 10);
            Pipe(foot + new Vector3(-0.36f, 0, -0.3f), 0.18f, height - 0.8f, 0f, 10);
        }
    }
}
