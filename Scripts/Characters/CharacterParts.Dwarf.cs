// The dwarves of Emberhold's halls: the same people (the same large soft head, eyes and locks) but sturdy: a head shorter, half as
// wide again, barrel-chested on short legs in great boots, thick arms and big hands, a broad jaw and a big nose. The men wear their
// beards (a plait, a fork, a spade), the women two thick plaits, both with rings of gold in them. They are a kin of their own
// (Appearance.Kin) and in none of the registries, so neither the creator nor a random villager is ever one: a player is a dwarf only by
// becoming one (Player/BecomeFeature.cs). What they wear goes by their trade.
// Everything here is in metres, the hips' middle the origin (heads: the head's own); the rig is DwarfScale of a villager's and Small
// takes that back. Sketched in tools/blender_sketch/dwarffolk.py, which this mirrors.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using V3 = Godot.Vector3;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        /// <summary>How large a dwarf's rig is beside a villager's (their legs are that much shorter; heads are as large as everybody's).</summary>
        public const float DwarfScale = 0.775f;
        /// <summary>The joints that lie elsewhere than a villager's (metres from the hips; the arm's two halves).</summary>
        public const float DwarfHipX = 0.118f, DwarfShoulderY = 0.262f, DwarfUpper = 0.135f, DwarfFore = 0.128f, DwarfThighR = 0.108f;
        public static float DwarfShoulderX(Appearance a) => a.Woman ? 0.236f : 0.292f;
        static Transform3D Small => new(Basis.FromScale(V3.One / DwarfScale), V3.Zero);

        // ------------------------------------------------------------------ their trades

        sealed record Trade(string Id, int Main, int Second, int Pants, int Sleeve = -1, Color? Vest = null, Color? Apron = null, Color? Trim = null, Color? Knot = null, Color? Collar = null, Color? Cuff = null, string Hat = "none",
            Color? Metal = null, Color? Gem = null, bool Pauldrons = false, bool Bare = false, bool Bald = false);

        static readonly Color DwGold = Palette.Hex("#e0a83c"), DwGoldL = Palette.Hex("#f6cf6e"), DwSteel = Palette.Hex("#8d939d"), DwSteelD = Palette.Hex("#5d626c"), DwBronze = Palette.Hex("#a8733e");
        static readonly Color DwLea = Palette.Hex("#7a4b2c"), DwLeaD = Palette.Hex("#56341f"), DwFur = Palette.Hex("#8a6a4c"), DwFurL = Palette.Hex("#c9ab84"), DwLinen = Palette.Hex("#efe3c6");

        // (their colours: Palette.DwarfCloth)
        static readonly Trade[] Trades =
        {
            new("smith", 0, 1, 12, Vest: Palette.Hex("#6d4527"), Collar: DwFur, Hat: "helm"),
            new("brewer", 2, 1, 13, Sleeve: 11, Apron: Palette.Hex("#3f5a4c"), Trim: Palette.Hex("#e3b04b"), Knot: DwGoldL, Collar: DwFurL, Cuff: DwFurL, Hat: "circlet"),
            new("miner", 3, 11, 14, Sleeve: 11, Vest: Palette.Hex("#4d5560"), Hat: "miner", Metal: DwBronze),
            new("elder", 4, 1, 12, Collar: Palette.Hex("#d8d2c4"), Cuff: Palette.Hex("#d8d2c4"), Bald: true),
            new("warden", 5, 1, 13, Vest: Palette.Hex("#7f8792"), Hat: "helm", Gem: Palette.Hex("#3a9bd0"), Pauldrons: true),
            new("baker", 6, 11, 12, Sleeve: 11, Apron: DwLinen, Trim: Palette.Hex("#c8503c"), Knot: Palette.Hex("#c8503c"), Hat: "kerchief", Bare: true),
        };
        public static readonly string[] TradeIds = Trades.Select(t => t.Id).ToArray();
        /// <summary>What the creator offers somebody who is a dwarf already (nobody is made one there): the trades by name, how the beard
        /// or the hair is worn.</summary>
        public static readonly (string Id, string Name)[] TradeNames = { ("smith", Loc.N("Smith")), ("brewer", Loc.N("Brewer")), ("miner", Loc.N("Miner")), ("elder", Loc.N("Elder")), ("warden", Loc.N("Warden")), ("baker", Loc.N("Baker")) };
        public static readonly (string Id, string Name)[] Beards = { ("plait", Loc.N("Plaited")), ("fork", Loc.N("Forked")), ("spade", Loc.N("Full")) };
        public static readonly (string Id, string Name)[] DwarfDos = { ("plaits", Loc.N("Two plaits")), ("bun", Loc.N("Bun")) };
        /// <summary>A trade taken up: what goes with it is put on.</summary>
        public static void TakeUp(Appearance a, string trade)
        {
            var t = Trades.FirstOrDefault(x => x.Id == trade) ?? Trades[0];
            (a.Trade, a.OutfitColor, a.OutfitColor2, a.PantsColor, a.Hat) = (t.Id, t.Main, t.Second, t.Pants, t.Hat);
        }
        static Trade TradeOf(Appearance a) => Trades.FirstOrDefault(t => t.Id == a.Trade) ?? Trades[0];

        /// <summary>One of them, rolled: a man or a woman of some trade in colours that go with it, a name.</summary>
        public static Appearance RandomDwarf(Random r, string trade = null, bool? woman = null)
        {
            bool w = woman ?? r.Next(2) == 0;
            var t = Trades.FirstOrDefault(x => x.Id == trade) ?? Trades[r.Next(Trades.Length)];
            bool old = t.Id == "elder";
            int main = r.NextDouble() < 0.5 ? t.Main : r.Next(10);
            int second = t.Second == main ? 11 : t.Second == 1 && r.NextDouble() < 0.4 ? (main == 11 ? 1 : 11) : t.Second;
            var names = w ? DwarfWomen : DwarfMen;
            return new Appearance
            {
                Name = names[r.Next(names.Length)], Kin = w ? "dwarf_f" : "dwarf_m", Trade = t.Id, Beard = w ? (old ? "bun" : "plaits") : old ? "spade" : new[] { "plait", "fork", "spade", "plait" }[r.Next(4)],
                Skin = r.Next(5), HairColor = old ? 8 : r.Next(8), EyeColor = 1 + r.Next(Palette.Eyes.Length - 1), Eyes = w ? "lashes" : "ovals", Mouth = "smile", Nose = "none", Blush = true,
                OutfitColor = main, OutfitColor2 = second, PantsColor = t.Pants, ShoeColor = 12, Hat = t.Hat, Extra = "none", Outfit = "tunic", Hair = "bob",
                Height = 0.95f + 0.1f * (float)r.NextDouble(), Build = 1f, HeadSize = 1f,
            };
        }

        public static readonly string[] DwarfMen = { "Borrin", "Thrain", "Durgan", "Hargrim", "Odvar", "Brokk", "Grundel", "Torvek", "Kelgar", "Fundin", "Rurik", "Dolgar", "Magnar", "Stigan", "Orrim", "Balkir", "Gromli", "Varrik", "Hodur", "Skaldor", "Ottar", "Ulfar", "Grimar", "Bruni", "Asgar", "Haldor" };
        public static readonly string[] DwarfWomen = { "Hilda", "Dagna", "Brunla", "Sigrun", "Helga", "Thora", "Ingra", "Ketla", "Audhild", "Runa", "Gerda", "Bergit", "Solva", "Yrsa", "Marta", "Dwalla", "Frida", "Astrid", "Gudrun", "Ragna", "Tordis", "Katla", "Haldis", "Svanna", "Steina", "Torunn" };

        // ------------------------------------------------------------------ strands, plaits, rings of gold

        static float DLerp(float a, float b, float t) => a + (b - a) * t;
        static float Sm(float x, float a, float b) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        static int Fine(int rich, int plain) => Rich ? rich : plain;

        /// <summary>A smooth line through the points.</summary>
        static V3[] Through(IReadOnlyList<V3> p, int n)
        {
            var o = new V3[n + 1];
            int m = p.Count - 1;
            V3 Q(int i) => i < 0 ? p[0] * 2f - p[1] : i > m ? p[m] * 2f - p[m - 1] : p[i];
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Min(i / (float)n * m, m - 1e-4f);
                int k = (int)u; float t = u - k;
                V3 a = Q(k - 1), b = Q(k), c = Q(k + 1), d = Q(k + 2);
                o[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
            }
            return o;
        }

        /// <summary>A thick lock of hair through the points: full in the middle, a pointed tip, darker down its grooves.</summary>
        static void Strand(MeshBuilder b, V3[] pts, float w, float d, Color c, int n = 10, V3? up = null, float taper = 0.55f, float root = 0.75f)
        {
            n = Fine(n, Math.Max(4, n / 2));
            int seg = Fine(8, 5);
            var p = Through(pts, n);
            var ws = new float[n + 1]; var ds = new float[n + 1]; var ups = new V3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, k = t < 0.25f ? DLerp(root, 1f, t / 0.25f) : t < taper ? 1f : Mathf.Max(0.03f, Mathf.Pow(Mathf.Max(0f, Mathf.Cos((t - taper) / (1f - taper) * Mathf.Pi / 2f)), 0.8f));
                ws[i] = w * k; ds[i] = d * k;
                ups[i] = up ?? new V3(p[i].X, 0f, p[i].Z);
                if (ups[i].LengthSquared() < 1e-6f) ups[i] = V3.Forward;
            }
            b.Sweep(p, ws, ds, c, seg, ups, 2f, false, (i, j) => Tone(c, 0.12f * Mathf.Sin(Mathf.Tau * j / seg) - 0.12f * i / n));
        }

        /// <summary>A ring of gold round a plait, its rims raised.</summary>
        static void GoldBand(MeshBuilder b, V3 at, V3 along, float r, float h)
        {
            using var _ = b.Of(Finish.Metal);
            var y = along.Normalized(); var x = y.Cross(Mathf.Abs(y.Z) < 0.9f ? V3.Back : V3.Right).Normalized();
            using (b.PushXf(new Transform3D(new Basis(x, y, x.Cross(y)), at)))
                b.Lathe(V3.Zero, new List<Vector2> { new(r * 0.86f, -0.5f * h), new(r * 1.1f, -0.5f * h), new(r * 1.13f, -0.3f * h), new(r * 1.03f, -0.26f * h), new(r * 1.03f, 0.26f * h), new(r * 1.13f, 0.3f * h), new(r * 1.1f, 0.5f * h), new(r * 0.86f, 0.5f * h) },
                    DwGold, Fine(16, 8), colorAt: (i, j) => i is 1 or 2 or 5 or 6 ? DwGoldL : DwGold.Darkened(0.08f));
        }

        /// <summary>Three strands plaited along the points, rings of gold where it says (0 .. 1), a tuft under the last.</summary>
        static void Plait(MeshBuilder b, V3[] pts, float w, Color c, int n, float[] rings, float tuft)
        {
            var p = Through(pts, 40);
            float len = 0f;
            for (int i = 0; i < 40; i++) len += p[i].DistanceTo(p[i + 1]);
            (V3 P, V3 D) At(float t) { float u = Mathf.Clamp(t, 0f, 1f) * 39.99f; int k = (int)u; return (p[k].Lerp(p[k + 1], u - k), (p[k + 1] - p[k]).Normalized()); }
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n;
                var (q, d) = At(t);
                var f = (V3.Forward - d * V3.Forward.Dot(d)).Normalized(); var s = d.Cross(f);
                float q2 = w * (1f - 0.32f * t), st = len / n;
                foreach (float sg in Sides)
                {
                    var o = q + d * (sg > 0 ? st * 0.5f : 0f);
                    V3 a = o + s * sg * q2 * 0.95f - d * st * 0.55f - f * q2 * 0.1f, m = o + s * sg * q2 * 0.42f + f * q2 * 0.62f, e = o - s * sg * q2 * 0.35f + d * st * 0.62f + f * q2 * 0.25f;
                    float[] cs = { 0.45f, 0.85f, 1f, 0.95f, 0.75f, 0.4f };
                    b.Sweep(Through(new[] { a, m, e }, 5), cs.Select(v => q2 * 0.56f * v).ToArray(), cs.Select(v => q2 * 0.5f * v).ToArray(), Tone(c, 0.05f * sg + 0.05f * Mathf.Sin(k * 2.1f)), Fine(8, 5), roundCaps: false);
                }
                b.Sphere(q, q2 * 0.72f, c.Darkened(0.28f), 5, 7);
            }
            var (end, dir) = At(1f);
            float r = w * 0.62f;
            for (int k = 0; k < Fine(6, 3); k++)
            {
                float a = Mathf.Tau * k / Fine(6, 3);
                var o = new V3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.5f;
                Strand(b, new[] { end - dir * 0.02f + o * 0.7f, end + dir * tuft * 0.5f + o * 1.35f, end + dir * tuft + o * 0.5f }, r * 0.5f, r * 0.42f, Tone(c, 0.08f * (k % 2) - 0.03f), 6);
            }
            foreach (float t in rings) { var (q, d) = At(t); GoldBand(b, q, d, w * (1f - 0.32f * t) * 1.3f, 0.044f); }
        }

        /// <summary>A strand over the head from near the crown to its edge: it lies on the head, turns aside by sweep, its tip stands off by flick.</summary>
        static void Lock(MeshBuilder b, float phi, float th0, float th1, float w, float d, float off0, float off1, float sweep, Color c, float flick = 0f, float tilt = 0.35f)
        {
            int n = Fine(9, 5), seg = Fine(7, 5);
            var p = new V3[n + 1]; var ws = new float[n + 1]; var ds = new float[n + 1]; var ups = new V3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                var (q, nn) = HeadShape.AtDir(Over(phi + sweep * t * t, DLerp(th0, th1, t), tilt));
                p[i] = q + nn * (DLerp(off0, off1, t) + flick * Mathf.Pow(Mathf.Max(0f, t - 0.72f), 2f) * 12f);
                float k = t < 0.35f ? Mathf.Pow(Mathf.Sin(Mathf.Pi * 0.5f * t / 0.35f), 0.7f) : Mathf.Pow(Mathf.Max(0f, Mathf.Cos((t - 0.35f) / 0.65f * Mathf.Pi / 2f)), 0.62f);
                k = Mathf.Max(k, 0.03f); ws[i] = w * k; ds[i] = d * k; ups[i] = p[i];
            }
            b.Sweep(p, ws, ds, c, seg, ups, 2f, false, (i, j) => Tone(c, 0.10f * Mathf.Sin(Mathf.Tau * j / seg) - 0.10f * i / n + 0.04f));
        }

        /// <summary>The way over the head: th from the crown, round by phi (0 the front), the crown tipped back.</summary>
        static V3 Over(float phi, float th, float tilt)
        {
            V3 d = new(Mathf.Sin(th) * Mathf.Sin(phi), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(phi));
            float c = Mathf.Cos(tilt), s = Mathf.Sin(tilt);
            return new(d.X, d.Y * c - d.Z * s, d.Y * s + d.Z * c);
        }

        /// <summary>A cap over the head down to edge(a) from the crown (a: how far round from the front), off the skin by off(row).</summary>
        static void Cap(MeshBuilder b, Func<float, float> edge, Func<float, float, float> off, float tilt, Color c, Func<int, int, int, Color> at = null)
        {
            int R = Fine(12, 7), C = Fine(40, 24);
            var g = new V3[R + 1, C];
            for (int i = 0; i <= R; i++)
                for (int j = 0; j < C; j++)
                {
                    float ph = Mathf.Tau * j / C, a = Mathf.Abs(Mathf.Wrap(ph, -Mathf.Pi, Mathf.Pi)), t = i / (float)R;
                    var (p, n) = HeadShape.AtDir(Over(ph, Mathf.Max(0.001f, edge(a) * t), tilt));
                    g[i, j] = p + n * off(t, ph);
                }
            b.Grid(g, c, wrapU: true, inside: (i, j) => V3.Zero, colorAt: at == null ? null : (i, j) => at(i, j, R));
        }

        // ------------------------------------------------------------------ the face

        static void DwarfNose(MeshBuilder b, Color skin, float k)
        {
            var (p, n) = HeadShape.Front(0f, -0.062f);
            var c = skin.Lerp(Palette.Hex("#e06a50"), 0.26f);
            b.Ellipsoid(p + n * 0.012f, new V3(0.043f, 0.036f, 0.04f) * k, c, 10, 14);
            var (p1, n1) = HeadShape.Front(0f, 0f);
            b.Sweep(new[] { p1 - n1 * 0.004f, p + n * 0.012f + V3.Up * 0.02f }, new[] { 0.014f * k, 0.026f * k }, new[] { 0.012f * k, 0.026f * k }, skin.Lerp(c, 0.5f), 10);
            foreach (float s in Sides) { var (q, m) = HeadShape.Front(s * 0.034f * k, -0.074f); b.Ellipsoid(q + m * 0.006f, new V3(0.021f, 0.018f, 0.021f) * k, c, 7, 10); }
        }

        static void DwarfEars(MeshBuilder b, Color skin)
        {
            foreach (float s in Sides)
            {
                var (p, n) = HeadShape.AtDir(new V3(s, -0.03f, 0.14f));
                b.Ellipsoid(p, new V3(0.032f, 0.062f, 0.042f), skin, 9, 12);
                b.Ellipsoid(p + n * 0.02f + new V3(0f, 0.002f, -0.01f), new V3(0.012f, 0.038f, 0.024f), skin.Darkened(0.16f), 6, 10);
                if (Rich) using (b.Of(Finish.Metal)) b.Tube(Enumerable.Range(0, 11).Select(i => Mathf.Tau * i / 10f).Select(a => p + new V3(s * 0.018f, -0.062f + 0.02f * Mathf.Cos(a), 0.018f * Mathf.Sin(a))).ToArray(), 0.005f, DwGold, 5, false);
            }
        }

        static void DwarfBrows(MeshBuilder b, Color c, float w, float y, float angle)
        {
            foreach (float s in Sides)
                for (int k = 0; k < 4; k++)
                {
                    float t = k / 3f, x0 = 0.05f + 0.08f * t;
                    var (p0, n0) = HeadShape.Front(s * (x0 - 0.016f), y + angle * (t - 0.5f) + 0.012f * Mathf.Sin(Mathf.Pi * t) - 0.006f);
                    var (p1, n1) = HeadShape.Front(s * (x0 + 0.045f), y + angle * (t - 0.2f) + 0.012f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t + 0.3f)) - 0.004f * k);
                    Strand(b, new[] { p0 + n0 * 0.006f, p0.Lerp(p1, 0.5f) + n0 * 0.02f, p1 + n1 * 0.007f }, w * (1f - 0.12f * k), 0.012f, Tone(c, 0.05f * (k % 2) - 0.02f), 6, n0);
                }
        }

        static void Moustache(MeshBuilder b, Color c, float size)
        {
            foreach (float s in Sides)
                for (int k = 0; k < 3; k++)
                {
                    float dy = k == 0 ? 0f : k == 1 ? 0.012f : -0.014f, w = k == 0 ? 0.033f : 0.0255f;
                    var l = new List<V3>();
                    foreach (var (x, y, o) in new[] { (0.008f, -0.103f, 0.022f), (0.06f, -0.112f, 0.048f), (0.118f, -0.138f, 0.058f), (0.155f, -0.172f, 0.068f) })
                    {
                        var (p, n) = HeadShape.Front(s * x * (0.92f + 0.16f * size), y + dy * (0.4f + x * 6f));
                        l.Add(p + n * o);
                    }
                    l.Add(l[^1] + new V3(s * (0.042f + 0.006f * k), -0.018f - 0.012f * k, -0.012f)); l.Add(l[^1] + new V3(s * 0.03f, 0.03f - 0.008f * k, 0f)); l.Add(l[^1] + new V3(-s * 0.006f, 0.03f, 0.004f));
                    Strand(b, l.ToArray(), w * size, 0.024f * size, Tone(c, 0.07f - 0.05f * k), 13, null, 0.62f, 0.6f);
                }
        }

        /// <summary>Thick locks from the cheeks and the lip down over the jaw, in layers over a full shape; what hangs is by its kind.</summary>
        static void DwarfBeard(MeshBuilder b, Color c, string kind)
        {
            float ln = kind switch { "plait" => 0.13f, "fork" => 0.12f, "spade" => 0.26f, _ => 0.045f };
            bool spade = kind == "spade";
            // the shape under it: a shell that leaves the cheeks and hangs before the chest
            int R = Fine(12, 7), N = Fine(26, 14);
            var g = new V3[R + 2, N + 1];
            (V3 P, V3 N) Cheek(float a, float x, float y, float dy, float lim) => Mathf.Abs(a) < lim ? HeadShape.Front(x, y) : HeadShape.AtDir(new V3(Mathf.Sin(a), dy, -Mathf.Cos(a)));
            for (int i = 0; i <= R; i++)
                for (int j = 0; j <= N; j++)
                {
                    float v = i / (float)R, u = j / (float)N * 2f - 1f, a = u * 1.72f, top = DLerp(-0.175f, -0.01f, Sm(Mathf.Abs(u), 0.3f, 0.98f)), y = DLerp(top, -0.262f, Mathf.Min(1f, v / 0.55f));
                    var (p, n) = Cheek(a, Mathf.Sin(a) * HW * 0.985f, y, y / 0.27f, 1.35f);
                    var q = p + n * (0.008f + 0.055f * Mathf.Sin(Mathf.Pi * 0.5f * Mathf.Min(1f, v / 0.4f)));
                    if (v > 0.55f)
                    {
                        float h = (v - 0.55f) / 0.45f, k = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(u * Mathf.Pi / 2f)), 0.6f);
                        q += new V3(-q.X * (spade ? 0.3f : 0.42f) * h * h, -(0.03f + ln * k) * h, 0.03f * h * h);
                    }
                    g[i, j] = q;
                    if (i == R) g[R + 1, j] = new V3(q.X * 0.8f, q.Y, q.Z * 0.4f);
                }
            b.Grid(g, c.Darkened(0.24f), inside: (i, j) => new V3(0f, Mathf.Max(g[i, j].Y, -0.3f), 0.02f), colorAt: (i, j) => c.Darkened(i > R ? 0.35f : 0.24f), doubleSided: true);
            foreach (var (row, m, w) in new[] { (0, Fine(15, 9), 0.036f), (1, Fine(13, 8), 0.037f), (2, Fine(10, 7), 0.034f) })
                for (int k = 0; k < m; k++)
                {
                    float u = (k + 0.5f * (1f + (Hash(k, row) - 0.5f) * 0.5f)) / m * 2f - 1f, h = Hash(k, 20 + row), a = u * 1.62f, top = DLerp(-0.2f + 0.012f * row, -0.02f, Sm(Mathf.Abs(u), 0.3f, 1f)), x = Mathf.Sin(a) * HW * 0.98f, wide = w * (17f - 2f * row) / (m + 2f * row > 0 ? Mathf.Max(m, 8) : 1);
                    var (p0, n0) = Cheek(a, x, top, top / 0.27f, 1.3f);
                    var (p1, n1) = Cheek(a, x * 0.98f, (top - 0.262f) / 2f, (top - 0.22f) / 0.54f, 1.3f);
                    var (p2, n2) = HeadShape.Front(x * 0.9f, -0.25f);
                    float o = 0.052f + 0.012f * row, reach = (0.035f + ln * (spade ? 0.95f : 0.62f) * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(u * Mathf.Pi / 2f)), 0.7f)) * (0.8f + 0.4f * h) * (1f - 0.14f * row);
                    var q2 = p2 + n2 * 0.02f; q2.Z = Mathf.Min(q2.Z, -0.16f * Mathf.Cos(a) - 0.05f) - 0.035f;
                    var tip = q2 + new V3(-q2.X * (spade ? 0.3f : 0.45f), -reach - 0.03f, 0.012f);
                    Strand(b, new[] { p0 + n0 * 0.004f, p1 + n1 * o, q2, tip }, Mathf.Min(wide, 0.052f) * (0.9f + 0.25f * h), 0.026f, Tone(c, 0.11f * (h - 0.4f) + 0.025f * row), 11);
                }
            const float z = -0.262f;
            var lit = c.Lightened(0.03f);
            if (kind == "plait") Plait(b, new V3[] { new(0f, -0.265f, z), new(0f, -0.33f, z - 0.03f), new(0.004f, -0.42f, z - 0.028f), new(0f, -0.515f, z - 0.01f) }, 0.062f, lit, 6, new[] { 0.1f, 0.86f }, 0.075f);
            else if (kind == "fork")
                foreach (float s in Sides) Plait(b, new V3[] { new(s * 0.075f, -0.255f, z + 0.02f), new(s * 0.095f, -0.33f, z - 0.02f), new(s * 0.12f, -0.41f, z - 0.005f), new(s * 0.128f, -0.48f, z + 0.025f) }, 0.047f, lit, 6, new[] { 0.12f, 0.88f }, 0.06f);
            else if (spade) foreach (float s in Sides) GoldBand(b, new V3(s * 0.12f, -0.33f, z - 0.03f), new V3(0f, 1f, 0.1f), 0.026f, 0.028f);
        }

        // ------------------------------------------------------------------ hair

        /// <summary>Thick locks swept back from the brow over the ears down to the collar.</summary>
        static void DwarfMane(MeshBuilder b, Color c, float flick, float tilt)
        {
            Cap(b, a => DLerp(0.98f, 1.95f, Mathf.Clamp((a - 0.6f) / 1f, 0f, 1f)), (t, _) => DLerp(0.05f, 0.012f, t), tilt, c.Darkened(0.22f));
            foreach (var (r, m, w) in new[] { (0, 20, 0.055f), (1, 15, 0.052f), (2, 9, 0.045f) })
                for (int k = 0; k < m; k++)
                {
                    float ph = Mathf.Tau * (k + 0.5f * (r % 2)) / m + (Hash(k, r) - 0.5f) * 0.12f, a = Mathf.Abs(Mathf.Wrap(ph, -Mathf.Pi, Mathf.Pi)), edge = DLerp(1f, 2.05f, Mathf.Clamp((a - 0.55f) / 0.95f, 0f, 1f)) - 0.22f * r, s = Mathf.Sin(ph) > 0f ? 1f : -1f;
                    Lock(b, ph, 0.08f + 0.1f * r, edge + (Hash(k, 7 + r) - 0.5f) * 0.12f, w, 0.023f, 0.045f + 0.007f * r, 0.03f + 0.006f * r, a < 1.4f ? s * 0.4f : 0f, Tone(c, (Hash(k, 9 + r) - 0.45f) * 0.17f), a > 1.3f ? flick * Hash(k, 12 + r) : 0f, tilt);
                }
        }

        /// <summary>A bald crown, thick locks round the sides and the back.</summary>
        static void DwarfFringe(MeshBuilder b, Color c)
        {
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 17; k++)
                    Lock(b, DLerp(1.15f, Mathf.Tau - 1.15f, k / 16f) + (Hash(k, r) - 0.5f) * 0.1f, 1.12f + 0.12f * r, 2f + 0.1f * Hash(k, 3) - 0.1f * r, 0.05f, 0.026f, 0.02f, 0.045f, 0f, Tone(c, (Hash(k, 8 + r) - 0.45f) * 0.17f), 0.05f * Hash(k, 6));
        }

        /// <summary>A woman's hair: parted in the middle, combed down to the sides, two thick plaits brought forward over the shoulders, a
        /// small one laid round the head for a crown.</summary>
        static void DwarfTresses(MeshBuilder b, Color c, bool crown)
        {
            Cap(b, a => DLerp(0.88f, 2.15f, Sm(a, 0.25f, 1.35f)), (t, _) => DLerp(0.05f, 0.012f, t), 0.3f, c.Darkened(0.2f));
            void Comb((V3 D, float Off)[] way, float w, float d, Color col, float taper) => Strand(b, way.Select(x => { var (p, n) = HeadShape.AtDir(x.D); return p + n * x.Off; }).ToArray(), w, d, col, 12, null, taper, 0.12f);
            foreach (float s in Sides)
            {
                for (int k = 0; k < 9; k++)   // from the parting over the brow and the ear
                {
                    float t = k / 8f, e = 0.006f * (k % 2);
                    Comb(new[]
                    {
                        (new V3(s * 0.05f, 0.95f - 0.32f * Mathf.Pow(1f - t, 1.5f), -0.62f + 1.15f * t), 0.042f + e), (new V3(s * (0.62f + 0.2f * t), 0.72f - 0.1f * t, -0.62f + t), 0.054f + e),
                        (new V3(s * 0.98f, 0.08f, -0.34f + 0.62f * t), 0.044f + e), (new V3(s * 0.93f, -0.52f, 0.36f * t), 0.028f + e),
                    }, 0.05f, 0.022f, Tone(c, (Hash(k, 5) - 0.42f) * 0.17f), 0.8f);
                }
                for (int r = 0; r < 2; r++)
                    for (int k = 0; k < 8; k++)   // and down the back, each lock drawn round to the plait
                    {
                        float t = (k + 0.5f * r) / 8f, e = 0.05f + 0.008f * r;
                        Comb(new[]
                        {
                            (new V3(s * 0.02f, 0.9f - 1.15f * t, 0.35f + 0.65f * Mathf.Min(1f, t * 2.2f)), 0.03f), (new V3(s * 0.38f, 0.72f - 1.15f * t, 0.62f + 0.3f * t), e),
                            (new V3(s * 0.8f, 0.18f - 0.75f * t, 0.62f), e), (new V3(s * 0.92f, -0.42f - 0.2f * t, 0.26f), 0.03f),
                        }, 0.058f, 0.024f, Tone(c, (Hash(k, 15 + r) - 0.42f) * 0.17f), 0.85f);
                    }
                var ph0 = HeadShape.AtDir(new V3(s * 0.9f, -0.5f, 0.12f)).p;
                Plait(b, new[] { ph0 + new V3(s * 0.03f, 0.03f, 0f), new V3(s * 0.262f, -0.235f, -0.03f), new V3(s * 0.222f, -0.33f, -0.185f), new V3(s * 0.165f, -0.44f, -0.248f), new V3(s * 0.15f, -0.545f, -0.235f) }, 0.064f, c.Lightened(0.02f), 9, new[] { 0.2f, 0.93f }, 0.085f);
            }
            if (!crown) return;
            var way = new V3[13];
            for (int k = 0; k <= 12; k++) { float a = Mathf.Pi * k / 12f; var (p, n) = HeadShape.AtDir(new V3(Mathf.Cos(a), 0.12f + 0.86f * Mathf.Sin(a), -0.62f * Mathf.Sin(a) + 0.12f)); way[k] = p + n * 0.066f; }
            for (int i = 0; i < 24; i++)
            {
                float u = i / 24f * 12f; int k = (int)u;
                var q = way[k].Lerp(way[k + 1], u - k); var d = (way[k + 1] - way[k]).Normalized(); var n = q.Normalized(); var o = d.Cross(n) * (i % 2 == 1 ? 1f : -1f);
                b.Sweep(Through(new[] { q + o * 0.034f - d * 0.03f, q + o * 0.012f + n * 0.022f, q - o * 0.02f + d * 0.036f + n * 0.004f }, 4), new[] { 0.012f, 0.021f, 0.022f, 0.02f, 0.011f }, new[] { 0.011f, 0.019f, 0.02f, 0.018f, 0.01f }, Tone(c, 0.09f * (i % 2) + 0.02f), 6);
            }
        }

        static void DwarfBun(MeshBuilder b, Color c)
        {
            var (p, n) = HeadShape.AtDir(new V3(0f, 0.75f, 0.72f));
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.Tau * k / 9f; var x = new V3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, -Mathf.Sin(a) * 0.7f);
                Strand(b, new[] { p + x * 0.1f, p + x * 0.085f + n * 0.09f, p + n * 0.13f + x * 0.015f }, 0.045f, 0.034f, Tone(c, 0.12f * (k % 2) - 0.03f), 8, n, 0.7f);
            }
            using (b.Of(Finish.Metal)) b.Tube(Enumerable.Range(0, 19).Select(i => Mathf.Tau * i / 18f).Select(a => p + n * 0.02f + new V3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, -Mathf.Sin(a) * 0.7f) * 0.105f).ToArray(), 0.013f, DwGold, 6, false);
        }

        // ------------------------------------------------------------------ what they wear on the head

        /// <summary>A round helmet: a dome of plates between ribs, a riveted band, a nose guard; a miner's has a lantern on it.</summary>
        static void DwarfHelm(MeshBuilder b, Color metal, Color trim, Color gem, bool lamp)
        {
            using var _ = b.Of(Finish.Metal);
            const float y0 = 0.135f;
            int R = Fine(10, 6), N = Fine(40, 24);
            var g = new V3[R + 1, N];
            for (int i = 0; i <= R; i++)
            {
                float t = i / (float)R * Mathf.Pi / 2f, k = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t)), 0.86f), y = y0 + Mathf.Pow(Mathf.Sin(t), 1.12f) * 0.3f;
                for (int j = 0; j < N; j++) { var p = HeadShape.Ring(y0, Mathf.Tau * j / N, 0.075f); g[i, j] = new V3(p.X * k, y, p.Z * k); }
            }
            b.Grid(g, metal, wrapU: true, inside: (i, j) => new V3(0f, 0.1f, 0f), colorAt: (i, j) => Tone(metal, 0.08f * Mathf.Sin(j * 0.6f)));
            V3 Out(V3 p) => new V3(p.X, 0.12f, p.Z).Normalized();
            foreach (int q in new[] { 0, N / 4, N / 2, 3 * N / 4 })
            {
                var rib = Enumerable.Range(0, R + 1).Select(i => g[i, q] + Out(g[i, q]) * 0.006f).ToArray();
                b.Sweep(rib, rib.Select((_, i) => 0.03f - 0.012f * i / R).ToArray(), rib.Select(_ => 0.012f).ToArray(), trim, 8, rib.Select(Out).ToArray(), 3.2f);
                if (Rich) foreach (int i in new[] { 2, 4, 6 }) b.Sphere(rib[i] + Out(g[i, q]) * 0.012f, 0.008f, trim.Lightened(0.35f), 4, 7);
            }
            const float off = 0.082f, y1 = 0.105f, y2 = 0.165f;
            var prof = new[] { (-0.02f, y1), (off, y1 - 0.004f), (off + 0.008f, y1 + 0.008f), (off + 0.002f, y1 + 0.014f), (off + 0.002f, y2 - 0.014f), (off + 0.008f, y2 - 0.008f), (off, y2), (0.03f, y2) };
            var band = new V3[prof.Length, N];
            for (int i = 0; i < prof.Length; i++) for (int j = 0; j < N; j++) band[i, j] = HeadShape.Ring(prof[i].Item2, Mathf.Tau * j / N, prof[i].Item1);
            b.Grid(band, trim, wrapU: true, inside: (i, j) => new V3(0f, 0.135f, 0f) + (band[i, j] - new V3(0f, 0.135f, 0f)) * 0.9f, colorAt: (i, j) => i is 1 or 2 or 5 or 6 ? trim.Lightened(0.15f) : trim.Darkened(0.1f));
            if (Rich) for (int j = 1; j < 16; j++) b.Sphere(HeadShape.Ring(0.135f, Mathf.Tau * j / 16f, off + 0.004f), 0.0085f, metal.Lightened(0.3f), 4, 7);
            b.Lathe(new V3(0f, y0 + 0.285f, 0f), new List<Vector2> { new(0.05f, 0f), new(0.054f, 0.012f), new(0.03f, 0.026f), new(0.022f, 0.034f), new(0.034f, 0.05f), new(0.03f, 0.066f), new(0f, 0.08f) }, trim, Fine(14, 8));
            if (lamp)
            {
                var p = new V3(0f, 0.21f, HeadShape.Ring(0.14f, 0f, 0.09f).Z + 0.012f);
                b.Cylinder(p + new V3(0f, 0f, 0.03f), p + new V3(0f, 0f, -0.035f), 0.05f, 0.056f, trim, 14);
                using (b.Of(Finish.Gloss)) b.Ellipsoid(p + new V3(0f, 0f, -0.036f), new V3(0.042f, 0.042f, 0.02f), Palette.Hex("#ffe7a3"), 7, 12);
                return;
            }
            var a = HeadShape.Ring(0.135f, 0f, 0.09f);
            var (nose, n) = HeadShape.Front(0f, 0.045f);
            b.Sweep(new[] { a, (a + nose) / 2f + new V3(0f, 0f, -0.03f), nose + n * 0.03f }, new[] { 0.026f, 0.02f, 0.013f }, new[] { 0.01f, 0.01f, 0.008f }, trim, 8, new[] { V3.Forward }, 3f);
            using (b.Of(Finish.Gloss)) b.Lump(a + new V3(0f, 0.004f, -0.014f), new V3(0.027f, 0.03f, 0.017f), gem, 3, 1, 0f);
        }

        static void DwarfCirclet(MeshBuilder b, Color gem)
        {
            using var _ = b.Of(Finish.Metal);
            // (round the brow it lies on the hair; past the temples it runs in under it)
            V3 P(float a, float o) => HeadShape.Ring(0.135f + 0.05f * Mathf.Sin(a) * Mathf.Sin(a), a, o + 0.016f * Sm(Mathf.Abs(Mathf.Sin(a)), 0.2f, 0.7f));
            int n = Fine(40, 24);
            b.Tube(Enumerable.Range(0, n + 1).Select(i => Mathf.Tau * i / n).Select(a => P(a, DLerp(0.012f, 0.05f, Sm(Mathf.Cos(a), -0.1f, 0.45f)))).ToArray(), 0.0105f, DwGold, 6, false);
            for (int i = -3; i <= 3; i++) using (b.Of(Finish.Gloss)) b.Lump(P(i * 0.17f, 0.058f) + V3.Up * (i == 0 ? 0.004f : 0.012f), i == 0 ? new V3(0.027f, 0.033f, 0.016f) : new V3(0.017f, 0.022f, 0.012f), i % 2 == 0 ? gem : DwGoldL, 5 + i, 1, 0f);
        }

        static void DwarfKerchief(MeshBuilder b, Color c)
        {
            static float Edge(float a) => DLerp(0.86f, 1.85f, Sm(a, 0.3f, 1.6f));
            Cap(b, Edge, (t, ph) => 0.094f + 0.004f * Mathf.Sin(ph * 9f) * t - (t >= 1f ? 0.01f : 0f), 0.3f, c, (i, j, R) => i < R - 1 ? Tone(c, 0.05f * Mathf.Sin(j * 1.4f)) : c.Lightened(0.35f));
            for (int k = 0; k < 34 && Rich; k++)
            {
                float ph = k * 2.4f, th = 0.3f + Hash(k, 2), a = Mathf.Abs(Mathf.Wrap(ph, -Mathf.Pi, Mathf.Pi));
                if (th > Edge(a) - 0.12f) continue;
                var (p, n) = HeadShape.AtDir(Over(ph, th, 0.3f));
                b.Ellipsoid(p + n * 0.095f, new V3(0.012f, 0.012f, 0.012f), DwLinen, 5, 8);
            }
            var (q, m) = HeadShape.AtDir(new V3(0f, -0.32f, 1f));
            foreach (float s in Sides) b.Sweep(Through(new[] { q + m * 0.08f, q + m * 0.12f + new V3(s * 0.05f, 0.02f, 0f), q + m * 0.12f + new V3(s * 0.1f, -0.05f, 0f) }, 5), new[] { 0.014f, 0.026f, 0.034f, 0.034f, 0.03f, 0.016f }, new[] { 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f }, c, 8);
        }

        // ------------------------------------------------------------------ the head, whole

        /// <summary>A dwarf's head but for the eyes (the head's own middle; the skull is there already). stone: a statue's, its eyes
        /// closed and nothing painted on it.</summary>
        internal static void BuildDwarfHead(MeshBuilder b, Appearance a, bool stone = false)
        {
            var t = TradeOf(a);
            var skin = a.SkinC; var hair = a.HairC; bool w = a.Woman;
            string hat = a.Hat;
            using (b.Of(Finish.Skin))
            {
                DwarfEars(b, skin);
                DwarfNose(b, skin, w ? 0.76f : 1f);
                if (!stone) BuildBlush(b, a);
            }
            using (b.Of(Finish.Hair)) DwarfBrows(b, hair.Darkened(0.2f), w ? 0.0135f : 0.021f, w ? 0.098f : 0.088f, w ? 0f : 0.004f);
            if (w) using (b.Of(Finish.Plain))
            {
                var lip = stone ? skin.Darkened(0.3f) : Palette.Hex("#9c3b3a");
                Face.Stroke(b, Enumerable.Range(0, 13).Select(i => new Vector2(DLerp(-0.055f, 0.055f, i / 12f), -0.132f - 0.03f * Mathf.Sin(Mathf.Pi * i / 12f))).ToList(), u => 0.0068f * (0.55f + 0.45f * Mathf.Sin(Mathf.Pi * u)), 0.004f, lip);
                foreach (float s in Sides) Face.Stroke(b, new List<Vector2> { new(s * 0.057f, -0.123f), new(s * 0.063f, -0.13f), new(s * 0.062f, -0.139f) }, _ => 0.0034f, 0.0025f, skin.Darkened(0.25f));
                if (!stone && a.HairColor % 3 == 1)   // (freckles go with their hair)
                    for (int k = 0; k < 14; k++) Face.Oval(b, new Vector2((k % 2 == 1 ? 1f : -1f) * (0.05f + 0.13f * Hash(k, 3)), -0.05f - 0.045f * Hash(k, 4)), 0.0048f, 0.0042f, 0.0011f, skin.Lerp(Palette.Hex("#b5562c"), 0.45f).Darkened(0.05f), n: 8);
            }
            using (b.Of(Finish.Hair))
            {
                if (w) { if (a.Beard == "bun") { DwarfMane(b, hair, 0.01f, 0.3f); DwarfBun(b, hair); } else DwarfTresses(b, hair, hat is "none" or "circlet"); }
                else if (t.Bald && hat == "none") DwarfFringe(b, hair);
                else DwarfMane(b, hair, 0.05f, 0.35f);
                if (!w) { DwarfBeard(b, hair, a.Beard); Moustache(b, hair.Lightened(0.05f), t.Bald ? 1.12f : 1f); }
            }
            switch (hat)
            {
                case "helm": DwarfHelm(b, t.Metal ?? DwSteel, DwGold, t.Gem ?? Palette.Hex("#c8402f"), false); break;
                case "miner": DwarfHelm(b, t.Metal ?? DwBronze, DwSteelD, default, true); break;
                case "circlet": DwarfCirclet(b, t.Gem ?? Palette.Hex("#3fb0a0")); break;
                case "kerchief": using (b.Of(Finish.Cloth)) DwarfKerchief(b, t.Trim ?? a.OutfitC); break;
            }
        }

        // ------------------------------------------------------------------ the body and its clothes

        // (heights over the hips, half width, half depth, squareness)
        static TorsoShape DwarfTorso(bool woman) => (woman
            ? new TorsoShape((-0.085f, 0.07f, 0.06f, 2.2f), (-0.07f, 0.15f, 0.12f, 2.4f), (-0.03f, 0.195f, 0.155f, 2.5f), (0.05f, 0.215f, 0.175f, 2.4f), (0.12f, 0.197f, 0.158f, 2.4f), (0.2f, 0.216f, 0.176f, 2.5f), (0.27f, 0.218f, 0.165f, 2.5f), (0.318f, 0.188f, 0.135f, 2.4f), (0.35f, 0.12f, 0.1f, 2.2f), (0.372f, 0.082f, 0.078f, 2f), (0.445f, 0.078f, 0.076f, 2f))
            : new TorsoShape((-0.085f, 0.07f, 0.06f, 2.2f), (-0.07f, 0.15f, 0.12f, 2.4f), (-0.03f, 0.195f, 0.155f, 2.5f), (0.05f, 0.24f, 0.2f, 2.5f), (0.13f, 0.25f, 0.208f, 2.5f), (0.22f, 0.272f, 0.2f, 2.6f), (0.285f, 0.275f, 0.182f, 2.6f), (0.325f, 0.235f, 0.15f, 2.4f), (0.35f, 0.14f, 0.112f, 2.2f), (0.372f, 0.1f, 0.09f, 2f), (0.445f, 0.095f, 0.088f, 2f)));

        static Color SleeveOf(Appearance a) { var t = TradeOf(a); return t.Sleeve >= 0 ? Palette.DwarfCloth[t.Sleeve] : a.OutfitC; }

        /// <summary>A thick fur over the shoulders: tufts over tufts.</summary>
        static void FurCollar(MeshBuilder b, TorsoShape t, float y, float r, Color c, int m, float ln, int rows)
        {
            using var _ = b.Of(Finish.Fur);
            for (int q = 0; q < rows; q++)
                for (int k = 0; k < m; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f * (q % 2)) / m + (Hash(k, q) - 0.5f) * 0.1f, h = Hash(k, 4 + q), d = ln * (0.85f + 0.35f * h) * (1f + 0.35f * Mathf.Abs(Mathf.Sin(a))) * (1f - 0.18f * q);
                    var p = t.Point(y + 0.012f * q, a, r * 0.3f); var o = new V3(p.X, 0f, p.Z).Normalized();
                    Strand(b, new[] { p + new V3(0f, 0.012f, 0f) - o * 0.02f, p + o * d * 0.55f + V3.Up * 0.018f, p + o * d * 0.98f + V3.Down * 0.03f, p + o * d * 1.02f + V3.Down * 0.07f }, 0.034f * 26f / m, 0.02f, Tone(c, (h - 0.5f) * 0.24f + 0.08f * q), 7, o + V3.Up * 0.8f, 0.5f);
                }
        }

        static void BigBelt(MeshBuilder b, TorsoShape t, float y, float h, Color c)
        {
            using (b.Of(Finish.Leather)) t.Layer(b, y - h * 0.5f, y + h * 0.5f, 0f, Mathf.Tau, 0.018f, c, 0.003f, rows: 6, cols: Fine(40, 24), roundY: 0.35f);
            using var _ = b.Of(Finish.Metal);
            if (Rich) for (int j = 5; j < 32; j++) b.Sphere(t.Point(y, Mathf.Tau * j / 36f, 0.02f), 0.0085f, DwGold, 4, 7);
            float z = t.Point(y, 0f, 0.018f).Z, w = h * 0.92f;
            b.RoundBox(new V3(0f, y, z - 0.004f), new V3(w * 1.5f, h * 1.42f, 0.026f), 0.011f, DwGold);
            b.RoundBox(new V3(0f, y, z - 0.012f), new V3(w * 1.18f, h * 1.08f, 0.022f), 0.008f, DwGold.Darkened(0.32f));
            // an anvil on it
            foreach (var (dy, sx, sy, sz) in new[] { (0.2f, 0.86f, 0.24f, 0.014f), (0f, 0.34f, 0.26f, 0.012f), (-0.24f, 0.62f, 0.18f, 0.014f) }) b.RoundBox(new V3(0f, y + h * dy, z - 0.022f), new V3(w * sx, h * sy, sz), 0.004f, DwGoldL, 2);
        }

        /// <summary>A leather or linen front, from the chest down over the skirt.</summary>
        static void DwarfApron(MeshBuilder b, TorsoShape t, float y0, float y1, float w, Color c, Color trim, Color knot)
        {
            int R = Fine(14, 8), N = Fine(14, 8);
            var g = new V3[R + 1, N + 1];
            for (int i = 0; i <= R; i++)
                for (int j = 0; j <= N; j++)
                {
                    float v = i / (float)R, y = DLerp(y0, y1, v), ww = w * (0.62f + 0.38f * Sm(v, 0.05f, 0.5f)), u = j / (float)N * 2f - 1f;
                    var p = t.Point(Mathf.Max(-0.03f, y), u * ww, 0.014f + 0.02f + 0.42f * Mathf.Max(0f, 0.05f - y));
                    g[i, j] = new V3(p.X * (1f + 0.2f * Mathf.Max(0f, -y)), y - (i == R ? 0.012f * (1f - u * u) : 0f), p.Z);
                }
            b.Grid(g, c, inside: (i, j) => new V3(0f, g[i, j].Y, 0f), doubleSided: true, colorAt: (i, j) => i == 0 || i >= R - 1 || j == 0 || j >= N - 1 ? trim : Tone(c, 0.05f * Mathf.Sin(j * 1.7f) - 0.05f * i / R));
            var edge = new List<V3>();
            for (int j = 0; j <= N; j++) edge.Add(g[0, j]);
            for (int i = 1; i <= R; i++) edge.Add(g[i, N]);
            for (int j = N - 1; j >= 0; j--) edge.Add(g[R, j]);
            for (int i = R - 1; i >= 0; i--) edge.Add(g[i, 0]);
            b.Tube(edge, 0.006f, trim.Darkened(0.1f), 5, false);
            if (!Rich) return;
            // an interlaced band over the hem: two threads that cross, gold beads in the eyes
            int row = R - 3;
            var line = Enumerable.Range(0, 25).Select(i => { float u = 1f + i / 24f * (N - 2); int k = Math.Min((int)u, N - 1); return g[row, k].Lerp(g[row, k + 1], u - k); }).ToArray();
            V3 Out(V3 p) => new V3(p.X, 0f, p.Z).Normalized();
            foreach (float s in Sides) b.Tube(line.Select((p, i) => p + V3.Up * s * 0.01f * Mathf.Sin(i * Mathf.Pi / 3f) + Out(p) * (0.006f + 0.002f * s * Mathf.Cos(i * Mathf.Pi / 3f))).ToArray(), 0.0032f, knot, 4, false);
            for (int i = 1; i < 24; i += 3) b.Sphere(line[i] + Out(line[i]) * 0.006f, 0.0028f, DwGoldL, 3, 6);
        }

        internal static readonly OutfitPart DwarfWear = new("dwarf", "", (b, a, tw, td) =>
        {
            using var _ = b.PushXf(Small);
            var k = TradeOf(a);
            bool w = a.Woman;
            var t = DwarfTorso(w);
            t.Folds = Rich ? 1f : 0f;
            var main = a.OutfitC; var second = a.Outfit2C;
            t.Build(b, y => y < 0.02f ? a.PantsC : main, Fine(30, 20), Fine(44, 26));
            t.Skirt(b, 0.055f, w ? -0.165f : -0.115f, w ? 1.28f : 1.2f, main, pleats: w ? 11 : 9, pleatDepth: 0.045f, cols: Fine(64, 36), rows: Fine(12, 6));
            HemBand(b, t, second, Rich ? Accent(second, main) : second, Motif.Diamonds, 0.024f);
            if (k.Vest is Color v)
            {
                // a jerkin of leather or scales, open down the front, studded
                using (b.Of(k.Id == "warden" ? Finish.Metal : Finish.Leather))
                    t.Layer(b, 0.03f, 0.33f, 0.24f, Mathf.Tau - 0.24f, 0.012f, v, rows: Fine(12, 6), cols: Fine(44, 24), roundY: 0.12f, roundA: 0.1f, colorAt: (x, y) => Tone(v, 0.07f * (((int)(x * 12f) + (int)(y * 20f)) % 2) - 0.03f));
                foreach (float s in Sides) b.Tube(Enumerable.Range(0, 9).Select(i => t.Point(DLerp(0.035f, 0.325f, i / 8f), s * 0.25f, 0.013f)).ToArray(), 0.0075f, v.Darkened(0.25f), 5);
                if (Rich) using (b.Of(Finish.Metal)) for (int i = 0; i < 4; i++) for (int j = 0; j < 10; j++) b.Sphere(t.Point(0.095f + 0.063f * i, 0.42f + j / 9f * (Mathf.Tau - 0.84f), 0.0145f), 0.0065f, DwGold, 3, 6);
            }
            if (k.Apron is Color ap) DwarfApron(b, t, w ? 0.27f : 0.26f, w ? -0.15f : -0.1f, 0.62f, ap, k.Trim ?? ap.Darkened(0.2f), k.Knot ?? DwGold);
            BigBelt(b, t, 0.062f, w ? 0.052f : 0.062f, DwLeaD);
            using (b.PushXf(new Transform3D(new Basis(V3.Up, Mathf.DegToRad(-68f)), t.Point(0.03f, 1.2f, 0.035f))))
            using (b.Of(Finish.Leather))
            {
                b.RoundBox(new V3(0f, -0.03f, 0f), new V3(0.09f, 0.09f, 0.05f), 0.02f, DwLea); b.RoundBox(new V3(0f, -0.008f, -0.004f), new V3(0.096f, 0.055f, 0.054f), 0.015f, DwLea.Darkened(0.18f));
                using (b.Of(Finish.Metal)) b.Sphere(new V3(0f, -0.034f, -0.034f), 0.0095f, DwGold, 5, 8);
            }
            if (k.Collar is Color fur) FurCollar(b, t, w ? 0.3f : 0.305f, 0.05f, fur, Fine(22, 14), w ? 0.092f : 0.115f, Fine(3, 2));
            else t.Ring(b, 0.342f, 0.012f, 0.02f, second);
            b.Cylinder(new V3(0f, 0.3f, 0f), new V3(0f, 0.42f, 0f), w ? 0.08f : 0.098f, w ? 0.078f : 0.095f, a.SkinC, 14, false, false);
        }) { Shoes = "dwarf" };

        /// <summary>A thick upper arm: a rounded shoulder, a full sleeve.</summary>
        static void DwarfUpperArm(MeshBuilder b, Appearance a, int s)
        {
            using var _ = b.PushXf(Small);
            float k = a.Woman ? 0.95f : 1.12f;
            var c = SleeveOf(a); var t = TradeOf(a);
            b.Sphere(V3.Zero, 0.092f * k, c, 9, 14);
            b.Lathe(V3.Zero, new List<Vector2> { new(0.092f * k, 0f), new(0.096f * k, -0.04f), new(0.09f * k, -0.075f), new(0.096f * k, -0.1f), new(0.088f * k, -0.13f), new(0.07f * k, -0.15f) }, c, Fine(18, 10));
            if (!t.Pauldrons) return;
            using (b.Of(Finish.Metal))
                foreach (var (r, y, i) in new[] { (0.112f, 0.012f, 0), (0.115f, -0.03f, 1) })
                {
                    b.Ellipsoid(new V3(s * 0.008f, y, 0f), new V3(r, 0.085f, r) * k, DwSteel.Darkened(0.1f * i), 9, 16, 0f);
                    b.Tube(Ring(new V3(s * 0.008f, y + 0.002f, 0f), r * k, V3.Up), 0.0075f, DwGold, 5, false);
                }
        }

        /// <summary>The forearm: the sleeve gathered over a bracer of leather and gold, or bare; a big hand.</summary>
        static void DwarfForearm(MeshBuilder b, Appearance a, int s)
        {
            using var _ = b.PushXf(Small);
            float k = a.Woman ? 0.95f : 1.12f;
            var c = SleeveOf(a);
            b.Sphere(V3.Zero, 0.08f * k, c, 8, 14);
            b.Lathe(V3.Zero, new List<Vector2> { new(0.075f * k, 0f), new(0.079f * k, -0.018f), new(0.07f * k, -0.045f), new(0.05f * k, -0.05f) }, c, Fine(18, 10));
            if (TradeOf(a).Bare) b.Lathe(V3.Zero, new List<Vector2> { new(0.066f * k, -0.02f), new(0.072f * k, -0.06f), new(0.06f * k, -0.13f), new(0f, -0.134f) }, a.SkinC, Fine(18, 10));
            else
            {
                using (b.Of(Finish.Leather)) b.Lathe(V3.Zero, new List<Vector2> { new(0.06f * k, -0.02f), new(0.083f * k, -0.026f), new(0.085f * k, -0.036f), new(0.079f * k, -0.045f), new(0.072f * k, -0.108f), new(0.079f * k, -0.114f), new(0.08f * k, -0.126f), new(0f, -0.13f) }, DwLea, Fine(18, 10));
                using (b.Of(Finish.Metal)) foreach (var (y, r) in new[] { (-0.034f, 0.085f), (-0.12f, 0.08f) }) b.Tube(Ring(new V3(0f, y, 0f), r * k, V3.Up), 0.0052f, DwGold, 5, false);
                if (Rich) for (int i = 0; i < 3; i++) b.Tube(Enumerable.Range(0, 19).Select(q => Mathf.Tau * q / 18f).Select(u => new V3(Mathf.Sin(u) * 0.081f * k, -0.055f - 0.02f * i + 0.007f * Mathf.Sin(u * 4f), -Mathf.Cos(u) * 0.081f * k)).ToArray(), 0.0036f, DwLea.Darkened(0.35f), 4, false);
            }
            using (b.PushXf(new Transform3D(Basis.FromScale(V3.One * (a.Woman ? 1.33f : 1.55f)), new V3(0f, -DwarfFore, 0f)))) BuildHand(b, a.SkinC, s);
        }

        static void DwarfThigh(MeshBuilder b, Appearance a)
        {
            using var _ = b.PushXf(Small);
            b.Sphere(V3.Zero, 0.1f, a.PantsC, 8, 14);
            b.Lathe(V3.Zero, new List<Vector2> { new(0.1f, 0.02f), new(0.112f, -0.02f), new(0.108f, -0.07f), new(0.096f, -0.125f), new(0.09f, -0.14f) }, a.PantsC, Fine(18, 10));
        }

        /// <summary>The shaft of a great boot, fur round its top.</summary>
        static void DwarfShin(MeshBuilder b, Appearance a, int s)
        {
            using var _ = b.PushXf(Small);
            const float floor = Model.Stride.Sole * DwarfScale - Model.Stride.Shin * DwarfScale;   // (the floor, from the knee)
            var boot = a.ShoeC;
            b.Sphere(V3.Zero, 0.094f, a.PantsC, 8, 14);
            using (b.PushXf(new Transform3D(Basis.FromScale(new V3(1.4f, 1f, 1.33f)), new V3(0f, floor, 0f))))
            using (b.Of(Finish.Leather))
            {
                b.Lathe(V3.Zero, new List<Vector2> { new(0.055f, 0.06f), new(0.071f, 0.09f), new(0.067f, 0.108f), new(0.073f, 0.124f), new(0.069f, 0.14f), new(0.074f, 0.158f), new(0.073f, 0.178f), new(0.04f, 0.18f) }, boot, Fine(18, 10), colorAt: (i, j) => i % 2 == 0 ? boot.Darkened(0.08f) : boot);
                b.Lathe(V3.Zero, new List<Vector2> { new(0.069f, 0.118f), new(0.08f, 0.121f), new(0.08f, 0.137f), new(0.069f, 0.14f) }, boot.Darkened(0.28f), Fine(18, 10));
                using (b.PushXf(new Transform3D(new Basis(V3.Up, s * -Mathf.Pi * 0.5f), new V3(s * 0.081f, 0.129f, 0f)))) b.Tube(RoundRect(0.024f, 0.027f, 0.005f, -0.002f, 2), 0.0036f, Brass, 5, false);
            }
            var fur = TradeOf(a).Cuff ?? DwFur;
            using (b.Of(Finish.Fur))
                for (int q = 0; q < 2; q++)
                    for (int j = 0; j < Fine(14, 9); j++)
                    {
                        float u = Mathf.Tau * (j + 0.5f * q) / Fine(14, 9); var o = new V3(Mathf.Cos(u), 0f, Mathf.Sin(u)); var at = V3.Up * floor;
                        Strand(b, new[] { at + o * 0.08f + V3.Up * (0.186f + 0.01f * q), at + o * 0.114f + V3.Up * 0.182f, at + o * 0.118f + V3.Up * (0.132f - 0.012f * Hash(j, q)) }, 0.027f, 0.017f, Tone(fur, (Hash(j, 5 + q) - 0.5f) * 0.24f), 6, o + V3.Up * 0.6f, 0.5f);
                    }
        }

        /// <summary>The foot of a great boot: laced, a cap of iron riveted on its toe.</summary>
        static void DwarfFoot(MeshBuilder b, Appearance a, int s)
        {
            using var _ = b.PushXf(Small);
            using var __ = b.PushXf(new Transform3D(Basis.FromScale(new V3(1.4f, 1f, 1.33f)), new V3(0f, Model.Stride.Sole * DwarfScale - SoleY, 0f)));
            BuildFoot(b, a, BootsOnly, s);
            using var ___ = b.Of(Finish.Metal);
            float sy = SoleY;
            var g = new V3[7, 15];
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f * Mathf.Pi / 2f, z = DLerp(-0.112f, -0.164f, Mathf.Sin(t)), r = 0.077f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t)), 0.6f);
                for (int j = 0; j < 15; j++) { float u = Mathf.Pi * j / 14f; g[i, j] = new V3(Mathf.Cos(u) * r, sy + 0.008f + Mathf.Max(0f, Mathf.Sin(u)) * 0.074f * (0.45f + 0.55f * Mathf.Cos(t)), z); }
            }
            b.Grid(g, DwSteelD, inside: (i, j) => new V3(0f, sy + 0.01f, -0.09f), colorAt: (i, j) => Tone(DwSteelD, 0.05f * Mathf.Sin(j)));
            if (Rich) for (int j = 1; j < 8; j++) { float u = Mathf.Pi * j / 8f; b.Sphere(new V3(Mathf.Cos(u) * 0.078f, sy + 0.01f + Mathf.Sin(u) * 0.075f, -0.115f), 0.006f, DwGold, 3, 6); }
        }
        static readonly OutfitPart BootsOnly = new("dwarf_boots", "", null) { Shoes = "boots" };
    }
}
