// What the halls behind Emberhold's gate are built with (sketched in tools/blender_sketch/dwarfhalls.py): cut-cornered frames and
// plates, blocks with a joint round each, friezes of runes, pilasters, lit windows in bronze lozenges, balustrades, lamps,
// braziers, chandeliers, crystals, bare rock in beds, paving. A face's own frame looks along -Z, as everywhere here. The city
// itself is HoldMeshes.Halls.cs, the fronts of the homes in it HoldMeshes.Fronts.cs; the dwarves' furniture
// (Building/PropMeshes.Dwarf.cs) is made with the same.
//
// What shines is on the material that glows after dark: down there it is always night (DayNight.Halls).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Runestones.Model;
using Hearthwick.World;

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        internal static readonly Color Cry = Palette.Hex("#4fd6d0"), CryL = Palette.Hex("#a6f4ea"), Shroom = Palette.Hex("#7fe3b0"), Flame = Palette.Hex("#ffd27a"), Pane = Palette.Hex("#ffb650");
        internal static readonly Color WoodM = Palette.Hex("#8a5a34"), WoodD = Palette.Hex("#5d3b24"), WoodL = Palette.Hex("#b07a48"), Cream = Palette.Hex("#eadfc4");
        internal static readonly Color RedC = Palette.Hex("#a83a30"), TealC = Palette.Hex("#2f6f78"), Ochre = Palette.Hex("#d59a3a"), Plum = Palette.Hex("#5b3f78"), GreenC = Palette.Hex("#4c6b45");
        internal static readonly Color Rk = Palette.Hex("#6f635f"), RkD = Palette.Hex("#4b4449"), RkL = Palette.Hex("#93827a");
        internal static Color StoneAsh => Ash; internal static Color StoneAshD => AshD; internal static Color StoneAshL => AshL;
        internal static Color MetalBronze => Bronze; internal static Color MetalBronzeD => BronzeD; internal static Color MetalBronzeL => BronzeL; internal static Color MetalGold => Gold;
        static readonly string[] RuneIds = RuneNames();
        static string[] RuneNames() { var l = new List<string>(); foreach (var r in Runes.All.All) l.Add(r.Id); return l.ToArray(); }
        internal static string RuneOf(int k) => RuneIds[((k % RuneIds.Length) + RuneIds.Length) % RuneIds.Length];

        /// <summary>A builder for the city: stone, but for what is metal, wood or cloth.</summary>
        public static MeshBuilder City() => City(new MeshBuilder());
        static MeshBuilder City(MeshBuilder b) { b.Finish = Finish.Stone; b.Finishes = CityFinishes; b.Grain = 1.6f; return b; }
        /// <summary>A part of it made on any thread, ready to be handed over (ToMesh), in lists others have built in.</summary>
        public static MeshBuilder CityPart(Action<MeshBuilder> shape)
        {
            var b = City(MeshBuilder.Lent());
            shape(b);
            b.PrepareAll();
            b.Release();
            return b;
        }
        // (made when first asked for: which file's fields are set first is nobody's to say)
        static List<(Color, Finish)> cityFinishes;
        static List<(Color, Finish)> CityFinishes => cityFinishes ??= Mix(new() { (Ash, Finish.Stone), (AshL, Finish.Stone), (AshD, Finish.Stone), (Rk, Finish.Stone), (RkL, Finish.Stone), (RkD, Finish.Stone) }, metals.Concat(new (Color, Finish)[] { (WoodM, Finish.Wood), (WoodD, Finish.Wood), (WoodL, Finish.Wood), (RedC, Finish.Cloth), (TealC, Finish.Cloth), (Plum, Finish.Cloth), (GreenC, Finish.Cloth), (Cream, Finish.Cloth) }).ToArray());
        static List<(Color, Finish)> Mix(List<(Color, Finish)> a, params (Color, Finish)[] more) { var l = new List<(Color, Finish)>(a); l.AddRange(more); return l; }

        static bool RichCity => Fittings.Rich && !solid;

        // ---------------------------------------------------------------- noise

        internal static float Noise3(float x, float y, float z, int s = 0)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y), z0 = Mathf.FloorToInt(z);
            static float F(float t) => t * t * (3f - 2f * t);
            float fx = F(x - x0), fy = F(y - y0), fz = F(z - z0), r = 0f;
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) for (int k = 0; k < 2; k++)
                        r += H(x0 + i + (z0 + k) * 131 + s * 977, y0 + j + 57 * s) * (i == 1 ? fx : 1f - fx) * (j == 1 ? fy : 1f - fy) * (k == 1 ? fz : 1f - fz);
            return r;
        }

        // ---------------------------------------------------------------- cut corners

        /// <summary>The outline of a doorway with cut upper corners (open at its foot), of an octagon.</summary>
        internal static Vector2[] Cut(float w, float h, float c, float y = 0f) => new Vector2[] { new(-w / 2, y), new(-w / 2, y + h - c), new(-w / 2 + c, y + h), new(w / 2 - c, y + h), new(w / 2, y + h - c), new(w / 2, y) };
        internal static Vector2[] Octo(float w, float h, float c, float y = 0f) => new Vector2[] { new(-w / 2 + c, y), new(-w / 2, y + c), new(-w / 2, y + h - c), new(-w / 2 + c, y + h), new(w / 2 - c, y + h), new(w / 2, y + h - c), new(w / 2, y + c), new(w / 2 - c, y) };
        static Vector2[] Moved(Vector2[] p, float x, float y) { var r = new Vector2[p.Length]; for (int i = 0; i < r.Length; i++) r[i] = p[i] + new Vector2(x, y); return r; }

        /// <summary>A flat piece of an outline: its front at z0, its back at z1.</summary>
        internal static void Plate(MeshBuilder b, Vector2[] o, float z0, float z1, Color c, bool back = false)
        {
            var m = Vector2.Zero;
            foreach (var p in o) m += p / o.Length;
            Span<Vector3> f = stackalloc Vector3[o.Length];
            for (int i = 0; i < o.Length; i++) f[i] = At(o[i], z0);
            b.Fan(c, z0 < z1 ? Vector3.Forward : Vector3.Back, f);
            if (back) { for (int i = 0; i < o.Length; i++) f[i] = At(o[i], z1); b.Fan(c, z0 < z1 ? Vector3.Back : Vector3.Forward, f); }
            var mid = At(m, (z0 + z1) / 2f);
            for (int i = 0; i < o.Length; i++) { var p = o[i]; var q = o[(i + 1) % o.Length]; Quad(b, At(p, z0), At(q, z0), At(q, z1), At(p, z1), c.Darkened(0.12f), mid); }
        }

        /// <summary>A moulding of blocks between two outlines, its front at z0, its back at z1; joint: how long a block is (0: one
        /// piece a side).</summary>
        internal static void Frame(MeshBuilder b, Vector2[] inn, Vector2[] outer, float z0, float z1, Color col, bool close = false, int seed = 0, float joint = 0.55f)
        {
            int n = inn.Length;
            if (!RichCity) joint = 0f;
            // (a hair wider than it is said to be: the plate it binds has the same outline, and its edges would lie in the frame's)
            if (!solid)
            {
                var m0 = Vector2.Zero;
                foreach (var p in outer) m0 += p / outer.Length;
                outer = Array.ConvertAll(outer, p => p + new Vector2(Mathf.Sign(p.X - m0.X), Mathf.Sign(p.Y - m0.Y)) * 0.004f);
            }
            for (int i = 0; i < (close ? n : n - 1); i++)
            {
                int j = (i + 1) % n;
                Vector2 a = inn[i], c = inn[j], d = outer[j], e = outer[i];
                float ln = (c - a).Length();
                int m = joint > 0f ? Math.Max(1, Mathf.RoundToInt(ln / joint)) : 1;
                float g = joint > 0f ? 0.012f / Mathf.Max(ln, 0.1f) : 0f;
                for (int k = 0; k < m; k++)
                {
                    float t0 = k / (float)m + g, t1 = (k + 1f) / m - g;
                    Vector2[] q = { a.Lerp(c, t0), a.Lerp(c, t1), e.Lerp(d, t1), e.Lerp(d, t0) };
                    var cc = joint > 0f ? Shade(col, (H(seed + i * 7, k) - 0.5f) * 0.18f) : col;
                    var mid = At((q[0] + q[2]) / 2f, (z0 + z1) / 2f);
                    Quad(b, At(q[0], z0), At(q[1], z0), At(q[2], z0), At(q[3], z0), cc, mid);
                    for (int u = 0; u < 4; u++)
                    {
                        if (joint <= 0f && u is 1 or 3 && !(i == 0 || i == n - 2)) continue;
                        Quad(b, At(q[u], z0), At(q[(u + 1) % 4], z0), At(q[(u + 1) % 4], z1), At(q[u], z1), cc.Darkened(0.12f), mid);
                    }
                }
            }
        }

        /// <summary>Cut stone: blocks in courses, half over each other, a joint round every one, no two of a tone, each a little proud
        /// of the joints. p0, p1 its foot, p2, p3 its top (p3 over p0); it looks away from `behind`.</summary>
        internal static void Blocks(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color col, int seed, Vector3 behind, float course = 0.6f, float block = 1.15f)
        {
            if (solid) { Quad(b, p0, p1, p2, p3, col, behind); return; }
            if (!Fittings.Rich) { course *= 1.6f; block *= 1.7f; }
            // (stone whatever its colour: a shade of red granite may be some wood's)
            var made = b.Finishes;
            b.Finishes = null;
            using var _ = b.Of(Finish.Stone);
            float up = ((p3 - p0).Length() + (p2 - p1).Length()) / 2f, wide = ((p1 - p0).Length() + (p2 - p3).Length()) / 2f;
            var n = (p1 - p0).Cross(p3 - p0).Normalized();
            if (n.Dot((p0 + p2) / 2f - behind) < 0f) n = -n;
            int rows = Math.Max(1, Mathf.RoundToInt(up / course)), m = Math.Max(1, Mathf.RoundToInt(wide / block));
            Vector3 On(float u, float v) => (p0 + (p1 - p0) * u) * (1f - v) + (p3 + (p2 - p3) * u) * v;
            Quad(b, p0, p1, p2, p3, Joint.Lerp(col, 0.12f), behind);
            float gx = 0.012f / Mathf.Max(wide, 0.1f), gy = 0.012f / Mathf.Max(up, 0.1f);
            for (int r = 0; r < rows; r++)
            {
                float from = 0f;
                int k = 0;
                for (int i = r % 2 == 1 ? 0 : 1; i <= m; i++, k++)
                {
                    float to = i == m ? 1f : (i + (r % 2 == 1 ? 0.5f : 0f) + 0.24f * (H(seed + r, i) - 0.5f)) / m;
                    if (to > 0.985f) to = 1f;
                    var c = Shade(col, (H(seed + r * 57, k) - 0.5f) * 0.26f).Lerp(k % 2 == 0 ? Warm : Cool, 0.16f * H(seed + r, k + 40));
                    var o = n * (0.014f + 0.02f * H(seed + r * 31, k));
                    float v0 = r / (float)rows + gy, v1 = (r + 1f) / rows - gy, u0 = from + gx, u1 = to - gx;
                    Vector3 q0 = On(u0, v0) + o, q1 = On(u1, v0) + o, q2 = On(u1, v1) + o, q3 = On(u0, v1) + o;
                    b.Quad(q0, q1, q2, q3, c, n);
                    if (Fittings.Rich)
                    {
                        var mid = (q0 + q2) / 2f;
                        Quad(b, q0, q1, q1 - o * 1.2f, q0 - o * 1.2f, c.Darkened(0.3f), mid);
                        Quad(b, q3, q2, q2 - o * 1.2f, q3 - o * 1.2f, c.Lightened(0.1f), mid);
                        Quad(b, q0, q3, q3 - o * 1.2f, q0 - o * 1.2f, c.Darkened(0.15f), mid);
                        Quad(b, q1, q2, q2 - o * 1.2f, q1 - o * 1.2f, c.Darkened(0.15f), mid);
                    }
                    if (to >= 1f) break;
                    from = to;
                }
            }
            b.Finishes = made;
        }
        static readonly Color Warm = Palette.Hex("#8a6f5c"), Cool = Palette.Hex("#7d7f88");

        /// <summary>A rune cut in a face, flat strokes: gold, or with the forge's light in them.</summary>
        internal static void RuneFlat(MeshBuilder b, Vector3 c, float r, string id, bool lit, float wide = 0.2f)
        {
            if (solid) return;
            void Draw()
            {
                foreach (var s in Runes.All.Get(id).Strokes)
                    for (int i = 2; i + 1 < s.Length; i += 2)
                    {
                        Vector3 p = c + V(-s[i - 2], s[i - 1] - 2f, 0f) * (r / 2f), q = c + V(-s[i], s[i + 1] - 2f, 0f) * (r / 2f), d = (q - p).Normalized(), t = V(-d.Y, d.X, 0f) * (wide * r * 0.62f), e = d * (wide * r * 0.4f);
                        b.Quad(p - e - t, q + e - t, q + e + t, p - e + t, lit ? Lit : Gold, Vector3.Forward);
                    }
            }
            if (lit) On(b, Mat.NightGlow, Draw); else Draw();
        }

        /// <summary>A band with runes cut in it between two mouldings.</summary>
        internal static void Frieze(MeshBuilder b, float x0, float x1, float y, float z, int seed, float h = 0.42f, bool lit = false)
        {
            float w = x1 - x0, m = (x0 + x1) / 2f;
            b.Box(V(m, y + h / 2f, z - 0.055f), V(w, h, 0.19f), AshD);
            b.Box(V(m, y, z - 0.1f), V(w + 0.1f, 0.21f * h, 0.3f), AshL); b.Box(V(m, y + h, z - 0.1f), V(w + 0.1f, 0.21f * h, 0.3f), AshL);
            int n = Math.Max(1, Mathf.RoundToInt(w / (h * 1.5f)));
            for (int i = 0; i < n; i++) RuneFlat(b, V(x0 + (i + 0.5f) * w / n, y + h / 2f, z - 0.165f), h * 0.33f, RuneOf(seed * 5 + i * 3), lit, 0.24f);
        }

        /// <summary>A flat pillar against a face: a foot, a shaft of blocks, a head stepping out.</summary>
        internal static void Pilaster(MeshBuilder b, float x, float y, float z, float w, float h, int seed, Color? tint = null, bool runes = false)
        {
            var col = tint ?? Ash;
            b.Box(V(x, y + 0.18f, z - 0.2f), V(w * 1.3f, 0.36f, 0.5f), AshD);
            float y0 = y + 0.36f, y1 = y + h - 0.45f;
            Vector3 mid = V(x, (y0 + y1) / 2f, z);
            Vector3 a0 = V(x - w / 2f, y0, z - 0.36f), a1 = V(x + w / 2f, y0, z - 0.36f), c0 = V(x - w * 0.42f, y1, z - 0.28f), c1 = V(x + w * 0.42f, y1, z - 0.28f);
            Blocks(b, a0, a1, c1, c0, col, seed, mid, 0.62f, 2f);
            foreach (int s in Sides) { var p = s < 0 ? a0 : a1; var q = s < 0 ? c0 : c1; Quad(b, p, V(p.X, y0, z + 0.1f), V(q.X, y1, z + 0.1f), q, col.Darkened(0.1f), mid); }
            Plain(b, (x - w * 0.42f, x + w * 0.42f, z - 0.28f, z, y1), (x - w * 0.68f, x + w * 0.68f, z - 0.52f, z, y + h - 0.16f), AshL);
            b.Box(V(x, y + h - 0.08f, z - 0.26f), V(w * 1.45f, 0.16f, 0.62f), Ash);
            if (runes) for (int k = 0; k < 3; k++) RuneFlat(b, V(x, y + h * (0.3f + 0.18f * k), z - 0.402f + 0.08f * (0.3f + 0.18f * k)), w * 0.2f, RuneOf(seed + k * 3), false);
            else Gem(b, V(x, y + h * 0.55f, z - 0.32f), w * 0.26f, w * 0.5f, 0.08f, BronzeL);
        }

        /// <summary>A lit window: a cut-cornered frame, bronze bars in a lozenge, a sill (x its middle, y its foot).</summary>
        internal static void LitWindow(MeshBuilder b, float x, float y, float z, float w, float h, float f = 0.15f, Color? col = null, bool sill = true)
        {
            float c = w * 0.28f, t = 0.035f + 0.02f * w;
            using (b.PushXf(V(x, y, z)))
            {
                Frame(b, Octo(w, h, c), Octo(w + 2f * f, h + 2f * f, c + f * 0.6f, -f), -0.22f, 0.05f, col ?? AshL, true, 0, 0f);
                if (!solid) On(b, Mat.NightGlow, () => Plate(b, Octo(w, h, c), -0.08f, 0.05f, Pane));
                if (RichCity)
                {
                    Vector3 L = V(-w / 2f, h / 2f, -0.12f), T = V(0f, h, -0.12f), R_ = V(w / 2f, h / 2f, -0.12f), F = V(0f, 0f, -0.12f);
                    foreach (var (p, q) in new[] { (L, T), (T, R_), (R_, F), (F, L), (F, T) }) b.Beam(p, q, t, t, BronzeD);
                }
                if (sill) b.Box(V(0f, -f - 0.05f, -0.17f), V(w + 2f * f + 0.2f, 0.11f, 0.34f), AshD);
            }
        }

        // ---------------------------------------------------------------- light and small things

        internal static void Crystal(MeshBuilder b, Vector3 c, float h, float r, int seed, int n = 5, Basis? turn = null)
        {
            if (solid) return;
            if (!Fittings.Rich) n = Math.Min(n, 2);
            On(b, Mat.NightGlow, () =>
            {
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * k / n + H(seed, k), t = k == 0 ? 0f : 0.35f + 0.25f * H(seed, k + 9), ln = h * (k == 0 ? 1f : 0.45f + 0.35f * H(seed + 1, k)), rr = r * (k == 0 ? 1f : 0.6f);
                    var d = V(Mathf.Cos(a) * t, 1f, Mathf.Sin(a) * t).Normalized();
                    var o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * (k == 0 ? 0f : 0.8f);
                    if (turn is { } B) { d = B * d; o = B * o; }
                    var u = d.Cross(Mathf.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
                    var v = d.Cross(u);
                    var tip = c + o + d * ln;
                    var mid = c + o + d * ln * 0.4f;
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 P(int q, float up, float wide) { float e = Mathf.Tau * q / 6f; return c + o + d * up + (u * Mathf.Cos(e) + v * Mathf.Sin(e)) * wide; }
                        var col = (i + k) % 3 == 0 ? CryL : Cry;
                        Quad(b, P(i, 0f, rr * 0.8f), P(i + 1, 0f, rr * 0.8f), P(i + 1, ln * 0.72f, rr), P(i, ln * 0.72f, rr), col, mid);
                        Tri(b, P(i, ln * 0.72f, rr), P(i + 1, ln * 0.72f, rr), tip, i % 2 == 0 ? CryL : Cry, mid);
                    }
                }
            });
        }

        /// <summary>A bronze cage round a light; hang: how long its chain.</summary>
        internal static void Lantern(MeshBuilder b, Vector3 p, float s = 1f, float hang = 0f)
        {
            if (solid) return;
            int n = Fittings.Rich ? 6 : 4;
            b.Turned(p, new Vector2[] { new(0.02f * s, -0.16f * s), new(0.13f * s, -0.13f * s), new(0.15f * s, -0.09f * s) }, BronzeD, n);
            On(b, Mat.NightGlow, () => b.Turned(p, new Vector2[] { new(0.115f * s, -0.09f * s), new(0.125f * s, 0.05f * s), new(0.105f * s, 0.13f * s) }, Pane, n));
            b.Turned(p, new Vector2[] { new(0.17f * s, 0.13f * s), new(0.15f * s, 0.17f * s), new(0.05f * s, 0.25f * s), new(0.02f * s, 0.3f * s) }, Bronze, n);
            for (int k = 0; k < n && Fittings.Rich; k++) { var d = V(Mathf.Cos(Mathf.Tau * k / n), 0f, Mathf.Sin(Mathf.Tau * k / n)) * 0.137f * s; b.Beam(p + d + Vector3.Down * 0.09f * s, p + d + Vector3.Up * 0.14f * s, 0.022f * s, 0.022f * s, BronzeL); }
            if (hang > 0f) b.Cylinder(p + Vector3.Up * 0.28f * s, p + Vector3.Up * (0.28f * s + hang), 0.012f * s, 0.012f * s, Palette.Iron, 5);
        }

        /// <summary>A lantern on an arm out of a face.</summary>
        internal static void Bracket(MeshBuilder b, float x, float y, float z, float s = 1f)
        {
            if (solid) return;
            b.Box(V(x, y + 0.42f * s, z), V(0.12f * s, 0.4f * s, 0.06f), BronzeD);
            b.Beam(V(x, y + 0.5f * s, z), V(x, y + 0.5f * s, z - 0.42f * s), 0.05f * s, 0.05f * s, Bronze);
            b.Beam(V(x, y + 0.28f * s, z), V(x, y + 0.48f * s, z - 0.3f * s), 0.035f * s, 0.035f * s, Bronze);
            Lantern(b, V(x, y + 0.12f * s, z - 0.4f * s), s);
        }

        static Vector2[] Prof(params float[] rh) { var p = new Vector2[rh.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(rh[2 * i], rh[2 * i + 1]); return p; }

        /// <summary>A street lamp: a stone foot, a bronze shaft with collars, a cage. Its light is LampUp over its foot.</summary>
        internal static void StreetLamp(MeshBuilder b)
        {
            b.Turned(Vector3.Zero, Prof(0.36f, 0f, 0.36f, 0.16f, 0.26f, 0.24f, 0.22f, 0.72f, 0.28f, 0.78f, 0.28f, 0.9f, 0.12f, 0.98f), Ash, 8, 0f, 3);
            b.Turned(V(0f, 0.95f, 0f), Prof(0.075f, 0f, 0.06f, 0.3f, 0.095f, 0.34f, 0.095f, 0.4f, 0.055f, 0.45f, 0.05f, 1.35f, 0.11f, 1.42f, 0.13f, 1.5f, 0.05f, 1.56f), Bronze, 8);
            Lantern(b, V(0f, 2.7f, 0f), 1.9f);
        }
        internal const float LampUp = 2.7f;

        /// <summary>A fire bowl of bronze on a stone foot; its flames burn BrazierUp over its foot, per metre of its size.</summary>
        internal static void Brazier(MeshBuilder b, Vector3 p, float s, int seed)
        {
            b.Turned(p, Prof(0.42f * s, 0f, 0.42f * s, 0.14f * s, 0.2f * s, 0.24f * s, 0.17f * s, 0.6f * s, 0.3f * s, 0.7f * s), Ash, 8, 0.1f, seed);
            b.Turned(p, Prof(0.26f * s, 0.7f * s, 0.56f * s, 0.92f * s, 0.6f * s, 1.06f * s, 0.5f * s, 1.06f * s), Bronze, 8, 0.1f, seed);
            b.Turned(p, Prof(0.5f * s, 1.06f * s, 0.3f * s, 0.95f * s, 0f, 0.92f * s), Palette.Iron, 8, 0.1f, seed, inside: V(0f, 0.2f * s, 0f));
            if (solid) return;
            b.Use(Mat.Emissive);
            for (int i = 0; i < 5; i++) { float a = Mathf.Tau * i / 5f + H(seed, i); b.Lump(p + V(Mathf.Cos(a) * 0.24f, 0.97f, Mathf.Sin(a) * 0.24f) * s, V(0.14f, 0.06f, 0.12f) * s, Ember, seed + i, 0, 0.2f); }
            b.Use(Mat.Toon);
        }
        internal const float BrazierUp = 0.95f;

        internal static void Shrooms(MeshBuilder b, Vector3 p, float s, int seed, int n = 5)
        {
            if (solid) return;
            for (int k = 0; k < n; k++)
            {
                float a = H(seed, k) * Mathf.Tau, d = 0.3f * s * Mathf.Sqrt(H(seed + 1, k)), h = s * (0.25f + 0.5f * H(seed + 2, k)), r = s * (0.1f + 0.12f * H(seed + 3, k));
                var q = p + V(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                b.Turned(q, Prof(r * 0.35f, 0f, r * 0.25f, h * 0.8f), Cream, 5, 0.6f, k);
                b.Turned(q + Vector3.Up * h * 0.72f, Prof(r * 0.95f, -0.02f * s, r * 1.05f, 0.03f * s, r * 0.7f, r * 0.6f, 0f, r * 0.85f), k % 3 != 0 ? ShroomR : Ochre, 8, 0.7f, k);
                On(b, Mat.NightGlow, () => b.Turned(q + Vector3.Up * h * 0.7f, Prof(r * 0.3f, 0f, r * 0.9f, -0.012f * s), Shroom, 8, 0f, k, inside: V(0f, 1f, 0f)));
            }
        }
        static readonly Color ShroomR = Palette.Hex("#b5544a");

        /// <summary>A stone tub of mushrooms that glow under their caps.</summary>
        internal static void Tub(MeshBuilder b, Vector3 p, float s, int seed)
        {
            b.Turned(p, Prof(0.3f * s, 0f, 0.42f * s, 0.1f * s, 0.4f * s, 0.38f * s, 0.45f * s, 0.42f * s, 0.45f * s, 0.5f * s, 0.36f * s, 0.5f * s), Ash, 8, 0.05f, seed);
            b.Turned(p, Prof(0.36f * s, 0.5f * s, 0.34f * s, 0.42f * s, 0f, 0.42f * s), WoodD, 8, 0f, seed, inside: V(0f, -1f, 0f));
            Shrooms(b, p + Vector3.Up * 0.4f * s, 0.8f * s, seed, 6);
        }

        /// <summary>A banner down a face: its top at y, a border, a hammer or a rune on it.</summary>
        internal static void Banner(MeshBuilder b, float x, float y, float z, float w, float h, Color c1, Color c2, string rune, int seed = 0)
        {
            if (solid) return;
            b.Cylinder(V(x - w / 2f - 0.1f, y, z - 0.05f), V(x + w / 2f + 0.1f, y, z - 0.05f), 0.035f, 0.035f, Bronze, 6);
            foreach (int s in Sides) b.Sphere(V(x + s * (w / 2f + 0.13f), y, z - 0.05f), 0.06f, Gold, 4, 6);
            int n = Fittings.Rich ? 8 : 3;
            Vector3 F(float u, float v) => V(x + u * w, y - v * h + (v >= 1f ? 0.16f * w * (1f - Mathf.Abs(u) * 2f) : 0f), z - 0.05f - 0.05f * Mathf.Sin(v * 5f + u * 4f + seed) * v);
            float[] us = { -0.5f, -0.36f, 0f, 0.36f, 0.5f };
            using (b.Of(Finish.Cloth))
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        var c = j is 0 or 3 || i == 0 ? c2 : c1;
                        Vector3 p0 = F(us[j], i / (float)n), p1 = F(us[j + 1], i / (float)n), p2 = F(us[j + 1], (i + 1f) / n), p3 = F(us[j], (i + 1f) / n);
                        Quad(b, p0, p1, p2, p3, c, p0 + Vector3.Back * 4f);
                    }
            if (rune == null)
            {
                b.Box(V(x, y - h * 0.47f, z - 0.13f), V(w * 0.09f, h * 0.36f, 0.03f), c2); b.Box(V(x, y - h * 0.33f, z - 0.14f), V(w * 0.44f, h * 0.12f, 0.04f), c2);
            }
            else RuneFlat(b, V(x, y - h * 0.46f, z - 0.13f), w * 0.36f, rune, false, 0.24f);
        }

        /// <summary>A balustrade along x: a kerb, squat turned posts, a broad top.</summary>
        internal static void Rail(MeshBuilder b, float x0, float x1, float y, float z, int seed = 0)
        {
            float w = x1 - x0, m = (x0 + x1) / 2f;
            if (w < 0.1f) return;
            if (solid) { b.Box(V(m, y + 0.53f, z), V(w, 1.06f, 0.36f), Ash); return; }
            b.Box(V(m, y + 0.09f, z), V(w, 0.18f, 0.34f), AshD); b.Box(V(m, y + 0.93f, z), V(w, 0.16f, 0.38f), Ash); b.Box(V(m, y + 1.03f, z), V(w, 0.06f, 0.3f), AshL);
            int n = Math.Max(1, Mathf.RoundToInt(w / (Fittings.Rich ? 0.62f : 1.1f)));
            for (int i = 0; i < n; i++)
            {
                var p = V(x0 + (i + 0.5f) * w / n, y + 0.18f, z);
                var c = Shade(Ash, (H(seed, i) - 0.5f) * 0.16f);
                if (Fittings.Rich) b.Turned(p, Prof(0.18f, 0f, 0.13f, 0.1f, 0.21f, 0.34f, 0.13f, 0.58f, 0.18f, 0.68f), c, 4, 0f, i);
                else b.Box(p + Vector3.Up * 0.34f, V(0.24f, 0.68f, 0.24f), c);
            }
        }

        internal static void Pier(MeshBuilder b, Vector3 p, float s = 1f) =>
            b.Turned(p, Prof(0.59f * s, 0f, 0.59f * s, 0.2f * s, 0.45f * s, 0.26f * s, 0.42f * s, 1.2f * s, 0.59f * s, 1.28f * s, 0.59f * s, 1.44f * s, 0f, 1.6f * s), Ash, 4, 0f, 5);

        /// <summary>An iron and bronze ring on chains, a flame on each of its arms: its middle, its radius, how long the chain.</summary>
        internal static void Chandelier(MeshBuilder b, float r, float chain, int n = 8)
        {
            if (solid) return;
            int seg = Fittings.Rich ? 16 : 8;
            b.Lathe(Vector3.Zero, Prof(r * 0.95f, -0.05f * r, r, -0.06f * r, r * 1.06f, -0.05f * r, r * 1.06f, 0.05f * r, r, 0.06f * r, r * 0.95f, 0.05f * r), Bronze, seg);
            b.Lathe(Vector3.Zero, Prof(r * 0.95f, 0.05f * r, r * 0.95f, -0.05f * r), BronzeD, seg);
            b.Lathe(Vector3.Zero, Prof(r * 0.45f, -0.05f * r, r * 0.5f, 0f, r * 0.45f, 0.05f * r), BronzeD, seg);
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Tau * k / n;
                var d = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Beam(d * r * 0.45f, d * r, 0.05f * r, 0.05f * r, BronzeD);
                b.Turned(d * r * 1.02f, Prof(0.03f * r, -0.12f * r, 0.11f * r, 0.03f * r, 0.12f * r, 0.09f * r, 0f, 0.07f * r), BronzeL, 7, 0.4f, k);
                b.Flames(d * r * 1.02f + Vector3.Up * 0.07f * r, 0.24f * r, k * 0.381f, () => b.Turned(d * r * 1.02f + Vector3.Up * 0.07f * r, Prof(0.03f * r, 0f, 0.055f * r, 0.08f * r, 0f, 0.24f * r), Flame, 6, 0.6f, k));
                if (k % 2 == 0) b.Beam(d * r * 0.98f, V(0f, r * 1.15f, 0f), 0.025f * r, 0.025f * r, Palette.Iron);
            }
            b.Cylinder(V(0f, r * 1.1f, 0f), V(0f, chain, 0f), 0.03f * r, 0.03f * r, Palette.Iron, 6);
        }

        /// <summary>A mine cart on four little wheels, ore and crystal in it.</summary>
        internal static void MineCart(MeshBuilder b, int seed)
        {
            Vector3[] lo = { V(-0.42f, 0.34f, -0.62f), V(0.42f, 0.34f, -0.62f), V(0.42f, 0.34f, 0.62f), V(-0.42f, 0.34f, 0.62f) }, hi = { V(-0.56f, 0.95f, -0.8f), V(0.56f, 0.95f, -0.8f), V(0.56f, 0.95f, 0.8f), V(-0.56f, 0.95f, 0.8f) };
            var mid = V(0f, 0.65f, 0f);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(b, lo[i], lo[j], hi[j], hi[i], i % 2 == 0 ? WoodM : WoodD, mid);
                b.Beam(lo[i], hi[i], 0.09f, 0.09f, Palette.Iron); b.Beam(hi[i], hi[j], 0.1f, 0.09f, Palette.Iron); b.Beam(lo[i].Lerp(hi[i], 0.4f), lo[j].Lerp(hi[j], 0.4f), 0.07f, 0.05f, BronzeD);
            }
            foreach (int s in Sides) foreach (float z in new[] { -0.42f, 0.42f }) { b.Cylinder(V(s * 0.36f, 0.2f, z), V(s * 0.46f, 0.2f, z), 0.2f, 0.2f, Palette.Iron, 10); b.Cylinder(V(s * 0.46f, 0.2f, z), V(s * 0.5f, 0.2f, z), 0.07f, 0.05f, Gold, 6); }
            b.Box(V(0f, 0.72f, 0f), V(0.9f, 0.2f, 1.3f), RkD);
            for (int k = 0; k < (Fittings.Rich ? 16 : 6); k++) b.Lump(V((H(seed, k) - 0.5f) * 0.85f, 0.86f + 0.2f * H(seed + 1, k), (H(seed + 2, k) - 0.5f) * 1.3f), 0.17f + 0.06f * H(seed + 3, k), k % 4 != 0 ? Shade(RkD, 0.12f * H(seed + 4, k)) : Gold, seed + k, 0, 0.2f, box: 0.3f);
            Crystal(b, V(0.1f, 0.95f, 0.1f), 0.5f, 0.09f, seed);
        }

        internal static void Heap(MeshBuilder b, Vector3 p, float r, float h, int seed, int n = 16)
        {
            for (int k = 0; k < n; k++)
            {
                float a = H(seed, k) * Mathf.Tau, d = r * Mathf.Sqrt(H(seed + 1, k)), s = (0.1f + 0.2f * H(seed + 2, k)) * (1.25f - 0.5f * d / r);
                b.Lump(p + V(Mathf.Cos(a) * d, h * (1f - d / r) * (0.4f + 0.6f * H(seed + 3, k)) + s * 0.35f, Mathf.Sin(a) * d), V(s * 1.2f, s * 0.85f, s), Shade(Rk, (H(seed + 4, k) - 0.4f) * 0.3f), seed * 31 + k, 0, 0.2f, box: 0.4f);
            }
        }

        // ---------------------------------------------------------------- rock and paving

        /// <summary>Bare rock looking along -Z: beds worn back under hard ledges, broken faces. It goes by its place along the face
        /// (x), so two stretches that meet fit each other. back: how far behind the face it lies at its deepest; hole: left out.</summary>
        internal static void Rough(MeshBuilder b, float x0, float x1, float y0, float y1, int seed, float amp = 0.75f, float cell = 0.8f, float back = 0.35f, Func<float, float, bool> hole = null, float tone = 0f)
        {
            float grain = b.Grain;
            b.Grain = 15f;   // (rock as large as a hill: a finer grain shows its repeats as a grid)
            if (!Fittings.Rich) cell *= 1.7f;
            if (solid) cell = 2.4f;
            // (the columns stand at whole multiples of the cell, but for the two ends)
            var xs = new List<float> { x0 };
            for (int i = Mathf.CeilToInt(x0 / cell + 0.3f); i * cell < x1 - cell * 0.3f; i++) xs.Add(i * cell);
            xs.Add(x1);
            int nx = xs.Count - 1, ny = Math.Max(2, Mathf.RoundToInt((y1 - y0) / cell));
            var g = new Vector3[nx + 1, ny + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= ny; j++)
                {
                    float x = xs[i], y = Mathf.Lerp(y0, y1, j / (float)ny);
                    int hx = Mathf.RoundToInt(x * 4f);
                    if (i > 0 && i < nx) x += (H(seed + hx, j) - 0.5f) * cell * 0.45f;
                    if (j > 0 && j < ny) y += (H(seed + j, hx + 50) - 0.5f) * cell * 0.4f;
                    g[i, j] = V(x, y, back - RockOut(x, y, seed, amp));
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    Vector3 q0 = g[i, j], q1 = g[i + 1, j], q2 = g[i + 1, j + 1], q3 = g[i, j + 1], m = (q0 + q2) / 2f, behind = m + V(0f, 0f, 6f);
                    if (hole != null && hole(m.X, m.Y)) continue;
                    var c = Shade(RockTone(m.X, m.Y, seed), tone);
                    float h0 = (H(seed + Mathf.RoundToInt(m.X * 3f), j * 7) - 0.5f) * 0.12f, h1 = (H(seed + Mathf.RoundToInt(m.X * 3f), j * 7 + 1) - 0.5f) * 0.12f;
                    if ((i + j) % 2 == 0) { Tri(b, q0, q1, q2, Shade(c, h0), behind); Tri(b, q0, q2, q3, Shade(c, h1), behind); }
                    else { Tri(b, q0, q1, q3, Shade(c, h0), behind); Tri(b, q1, q2, q3, Shade(c, h1), behind); }
                }
            b.Grain = grain;
        }

        static float RockOut(float x, float y, int seed, float amp)
        {
            float bed = (y / 1.7f + Noise3(x / 5f, 0f, seed, 3) * 1.6f) % 1f;
            return amp * (0.75f * (Noise3(x / 2.4f, y / 2f, seed, 1) - 0.35f) + 0.42f * (Noise3(x / 0.9f, y / 0.7f, seed, 2) - 0.5f) + 0.4f * (bed < 0.85f ? bed * bed : (1f - bed) / 0.15f * 0.72f));
        }

        static Color RockTone(float x, float y, int seed) => RkD.Lerp(Rk, Mathf.Min(1f, 0.35f + Noise3(x / 3f, y / 0.8f, seed, 5))).Lerp(RkL, Mathf.Max(0f, Noise3(x / 6f, y / 2.5f, seed, 6) - 0.45f) * 1.2f);

        /// <summary>Paving: slabs in courses along x, no two of a tone, over a dark bed; keep(x, z): only there.</summary>
        internal static void Paves(MeshBuilder b, float x0, float x1, float z0, float z1, float y, float size, Color col, int seed, Func<float, float, bool> keep = null)
        {
            if (!Fittings.Rich) size *= 1.7f;
            const float top = 0.05f, g = 0.025f;
            if (keep == null) b.Quad(V(x0, y, z0), V(x1, y, z0), V(x1, y, z1), V(x0, y, z1), Joint, Vector3.Up);
            float z = z0;
            for (int r = 0; z < z1 - 0.05f; r++)
            {
                float d = Mathf.Min(size * (0.8f + 0.4f * H(seed, r)), z1 - z), x = x0 - size * H(seed + 1, r);
                if (z1 - z - d < size * 0.3f) d = z1 - z;
                for (int k = 0; x < x1; k++)
                {
                    float w = size * (0.9f + 0.7f * H(seed + r * 13, k)), a = Mathf.Max(x, x0), e = Mathf.Min(x + w, x1);
                    x += w;
                    if (e - a < 0.08f || (keep != null && !keep((a + e) / 2f, z + d / 2f))) continue;
                    float h = H(seed + r, k + 300), t = y + top * (0.75f + 0.25f * h);
                    var c = Shade(col, (h - 0.5f) * 0.2f);
                    Vector3 q0 = V(a + g, t, z + g), q1 = V(e - g, t, z + g), q2 = V(e - g, t, z + d - g), q3 = V(a + g, t, z + d - g);
                    b.Quad(q0, q1, q2, q3, c, Vector3.Up);
                    if (!Fittings.Rich) continue;
                    var mid = V((a + e) / 2f, y - 0.4f, z + d / 2f);
                    Quad(b, q0, q1, V(e, y, z), V(a, y, z), c.Darkened(0.2f), mid); Quad(b, q1, q2, V(e, y, z + d), V(e, y, z), c.Darkened(0.12f), mid);
                    Quad(b, q2, q3, V(a, y, z + d), V(e, y, z + d), c.Darkened(0.1f), mid); Quad(b, q3, q0, V(a, y, z), V(a, y, z + d), c.Darkened(0.12f), mid);
                }
                z += d;
            }
        }
    }
}
