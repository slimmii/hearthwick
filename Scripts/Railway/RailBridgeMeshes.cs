// The railway's bridges, a bay at a time (sketched in tools/blender_sketch/fieldlook.py: viaduct, iron). High over the ground a
// stone viaduct: arches with their ring of voussoirs, piers of ashlar that widen downward, cutwaters where one stands in the
// river, buttresses with a carved flower, a parapet on corbels, lanterns, ivy. Low over it a cast iron bridge: arched ribs with
// rings between them and the deck, a shield at the crown, a balustrade of saltires, piers of stone. A bay runs from pier to
// pier and has the pier it begins with; the last one has both.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Trains
{
    /// <summary>Where a bridge runs: the rails' height and the way to their right, by metres along the line; the ground and the water
    /// under it (water below the ground where there is none).</summary>
    public sealed record BridgeLine(Func<float, Vector3> At, Func<float, Vector3> Side, Func<Vector3, float> Ground, Func<Vector3, float> Water, bool Snow);

    public static class RailBridgeMeshes
    {
        public const float HalfWide = 1.5f, Pier = 1.7f;
        const float Deck = -0.5f, RingD = 0.46f;
        static readonly Vector3 Z = Vector3.Back;
        static readonly Color Dressed = Palette.Hex("#c9c0ae"), Ashlar = Palette.Hex("#b0a694"), Paint = Palette.Hex("#2f6b5c"), Red = Palette.Hex("#d9553f");
        static readonly Color[] Ashlars = { Palette.Hex("#b9ae9b"), Palette.Hex("#a79d8c"), Palette.Hex("#c4b9a5"), Palette.Hex("#ada595"), Palette.Hex("#9d978c") };

        static float H(int a, int k) => Faceted.H(a, k);
        static Color Ash(int seed, int k) => Vary(Ashlars[Math.Min(4, (int)(H(seed, k) * 5))], seed + 1, k, 0.12f);

        /// <summary>The frame of the line at s: x to the right, y up, z back along the line.</summary>
        static Transform3D Frame(BridgeLine l, float s)
        {
            var side = l.Side(s);
            return new Transform3D(new Basis(side, Y, side.Cross(Y)), l.At(s));
        }

        static void StoneOn(MeshBuilder b) { if (!Rich) { b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone"); } }
        static void StoneOff(MeshBuilder b) { b.Use(Mat.Toon); b.UvScale = 1f; }

        /// <summary>Courses of ashlar on the four faces of a block of 2hx by 2hz at each height (it widens downward by batter), over a core.</summary>
        static void Courses(MeshBuilder b, float lo, float hi, float course, Func<float, (float X, float Z)> half, int seed, float wet, bool snow)
        {
            if (hi - lo < 0.15f) return;
            if (!Rich)
            {
                var (x, z) = half((lo + hi) * 0.5f);
                StoneOn(b); b.Box(Y * ((lo + hi) * 0.5f), V(x * 2f, hi - lo, z * 2f), Ashlar); StoneOff(b);
                return;
            }
            int n = Math.Max(1, Mathf.RoundToInt((hi - lo) / course)); float h = (hi - lo) / n;
            for (int k = 0; k < n; k++)
            {
                float y0 = lo + k * h, y1 = y0 + h; var (x, z) = half((y0 + y1) * 0.5f);
                float moss = snow ? 0f : y0 < wet + 0.9f ? 0.7f : 0.13f;
                ReadOnlySpan<float> rows = [y0, y1];
                foreach (var (u, out_, w, o) in new[] { (Z, X, z, x), (-Z, -X, z, x), (-X, Z, x, z), (X, -Z, x, z) })
                    BuildingMesher.StoneRun(b, q => (out_ * (o - 0.04f) + u * (q - w), u, out_), 0, 2f * w, rows, seed + k * 5 + (int)(out_.X * 3 + out_.Z * 7), 0.07f, 0.7f, 1.3f, moss, Ashlar);
            }
            var (cx, cz) = half(hi); var (fx, fz) = half(lo);
            using (b.Of(Finish.Stone))
                foreach (var (u, out_, tw, to, bw, bo) in new[] { (Z, X, cz, cx, fz, fx), (-Z, -X, cz, cx, fz, fx), (-X, Z, cx, cz, fx, fz), (X, -Z, cx, cz, fx, fz) })
                    b.Fan(BuildingMesher.StoneMortar, out_, [out_ * (bo - 0.05f) - u * bw + Y * lo, out_ * (bo - 0.05f) + u * bw + Y * lo, out_ * (to - 0.05f) + u * tw + Y * hi, out_ * (to - 0.05f) - u * tw + Y * hi]);
        }

        /// <summary>A pier's nose against the stream, either side: courses that stand to a point, a capping that runs back up it.</summary>
        static void Cutwaters(MeshBuilder b, float lo, float hi, Func<float, (float X, float Z)> half, int seed, float wet)
        {
            const float reach = 1.15f;
            int n = Rich ? Math.Max(1, Mathf.RoundToInt((hi - lo) / 0.5f)) : 1; float h = (hi - lo) / n;
            using var _ = b.Of(Finish.Stone);
            foreach (int s in Sides)
            {
                for (int k = 0; k < n; k++)
                {
                    float y0 = lo + k * h; var (x, z) = half(y0); var c = Ash(seed, k); if (y0 < wet + 0.5f) c = c.Lerp(BuildingMesher.MossDark, 0.45f);
                    Vector3 nose = V(s * (x + reach), y0, 0), up = Y * (h - N(1, 0) * 0.025f);
                    foreach (int q in Sides) { var a = V(s * (x - 0.05f), y0, q * z * 0.98f); b.Fan(Tone(c, 0.05f * q), V(s * z, 0, q * reach), [a, nose, nose + up, a + up]); }
                }
                var (tx, tz) = half(hi); Vector3 t = V(s * (tx + reach + 0.08f), hi, 0), top = V(s * (tx - 0.06f), hi + 1f, 0);
                foreach (int q in Sides)
                {
                    var a = V(s * (tx - 0.05f), hi, q * (tz + 0.08f));
                    b.Fan(Tone(Dressed, 0.04f * q + 0.04f), V(s * 0.6f, 0.8f, q), [a, t, top]);
                    b.Fan(Dressed, V(s * tz, 0, q * reach), [a - Y * 0.14f, t - Y * 0.14f, t, a]);
                    b.Fan(Dressed.Darkened(0.2f), Vector3.Down, [a - Y * 0.14f, t - Y * 0.14f, V(s * (tx - 0.05f), hi - 0.14f, 0)]);
                }
            }
        }

        /// <summary>A trail of ivy hanging from an edge at p, over a face that looks along n.</summary>
        static void Hang(MeshBuilder b, Vector3 p, Vector3 u, Vector3 n, float len, int seed)
        {
            for (int q = 0; q < 4; q++)
            {
                float l = len * (0.5f + 0.55f * H(seed, q)); int m = Mathf.Max(3, (int)(l / 0.1f));
                for (int i = 0; i < m; i++)
                {
                    float t = i / (float)m;
                    var o = p + u * (0.17f * (q - 1.5f) + 0.05f * Mathf.Sin(i * 1.7f + q)) - Y * (l * t) + n * (0.04f + 0.05f * H(seed + q, i));
                    BuildingMesher.LeafOn(b, o, u * ((i & 1) == 0 ? -0.8f : 0.8f) - Y, n, 0.16f * (1.1f - 0.4f * t), BuildingMesher.Pick(BuildingMesher.LeafC, H(seed + q, i + 50)));
                }
            }
        }

        // ------------------------------------------------------------------ the viaduct

        /// <summary>How far under the rails the arches spring, on a bay of this length with this much room under it.</summary>
        static (float R, float Rise, float Spring) ArchOf(float len, float drop)
        {
            float r = (len - Pier) * 0.5f, rise = Mathf.Min(r, Mathf.Max(1.2f, drop * 0.55f));
            return (r, rise, -1.42f - rise);
        }

        /// <summary>One bay of the viaduct from s0 to s1; drop is the deepest the ground lies under the bridge.</summary>
        public static void Viaduct(MeshBuilder b, BridgeLine l, float s0, float s1, float drop, int k, bool last)
        {
            float len = s1 - s0, sm = (s0 + s1) * 0.5f;
            var (R, rise, spring) = ArchOf(len, drop);
            // (x across, y from the rails, z along the line from the bay's middle: the line may bend and climb under it)
            Vector3 W(float x, float y, float z) => l.At(sm + z) + l.Side(sm + z) * x + Y * y;
            Vector3 On(float a, float r, float x) => W(x, spring + Mathf.Sin(a) * (rise + r), -Mathf.Cos(a) * (R + r));
            Vector3 along = (l.At(s1) - l.At(s0)).Normalized(); along.Y = 0;
            int seed = 700 + k * 131;

            int m = N(20, 8);
            using (b.Of(Finish.Stone))
            {
                // the vault underneath
                for (int i = 0; i < m; i++)
                {
                    float a0 = Mathf.Pi * i / m, a1 = Mathf.Pi * (i + 1) / m;
                    b.Fan(Tone(Ashlar, i % 2 == 0 ? -0.16f : -0.08f), W(0, spring, 0) - On((a0 + a1) * 0.5f, 0, 0), [On(a0, 0, -HalfWide), On(a0, 0, HalfWide), On(a1, 0, HalfWide), On(a1, 0, -HalfWide)]);
                }
                foreach (int s in Sides)
                {
                    var n = l.Side(sm) * s;
                    // the ring of the arch, its keystone standing out
                    int v = N(17, 7);
                    for (int i = 0; i < v; i++)
                    {
                        float a0 = Mathf.Pi * (i + 0.03f) / v, a1 = Mathf.Pi * (i + 0.97f) / v; bool key = i == v / 2;
                        float r1 = RingD * (key ? 1.35f : (i & 1) == 0 ? 1f : 1.12f), o = HalfWide + (key ? 0.13f : 0.06f);
                        var c = Tone(key ? Dressed : Ash(seed, i), key ? 0.1f : 0.05f);
                        Vector3 A = On(a0, -0.02f, s * o), B = On(a1, -0.02f, s * o), C = On(a1, r1, s * o), D_ = On(a0, r1, s * o), back = n * -0.2f;
                        b.Fan(c, n, [A, B, C, D_]);
                        var mid = On((a0 + a1) * 0.5f, 0, 0); var up = (mid - W(0, spring, 0)).Normalized(); var t = (B - A).Normalized();
                        b.Fan(c.Darkened(0.18f), -up, [A, B, B + back, A + back]); b.Fan(c.Lightened(0.06f), up, [D_, C, C + back, D_ + back]);
                        if (!Rich) continue;
                        b.Fan(c.Darkened(0.1f), -t, [A, D_, D_ + back, A + back]); b.Fan(c.Darkened(0.1f), t, [B, C, C + back, B + back]);
                    }
                }
            }
            foreach (int s in Sides)
            {
                // the spandrel's wall behind its stones
                var n = l.Side(sm) * s; float x = s * (HalfWide - 0.04f);
                StoneOn(b);
                using (b.Of(Finish.Stone))
                {
                    var g = new Vector3[2, m + 3];
                    for (int i = 0; i <= m + 2; i++)
                    {
                        bool edge = i == 0 || i == m + 2; float a = Mathf.Pi * (i - 1) / m;
                        g[0, i] = edge ? W(x, spring, i == 0 ? -len * 0.5f : len * 0.5f) : On(a, 0.1f, x);
                        g[1, i] = W(x, Deck, edge ? (i == 0 ? -len * 0.5f : len * 0.5f) : -Mathf.Cos(a) * (R + 0.1f));
                    }
                    b.Grid(g, Rich ? BuildingMesher.StoneMortar : Ashlar, inside: (_, i) => W(0, -1f, 0));
                }
                StoneOff(b);
                if (!Rich) continue;
                int rows = Math.Max(1, Mathf.RoundToInt((Deck - spring) / 0.5f)); float h = (Deck - spring) / rows;
                for (int r = 0; r < rows; r++)
                {
                    float y0 = spring + r * h, y1 = y0 + h, q = Mathf.Clamp((y0 + h * 0.5f - spring) / (rise + RingD * 0.9f), 0f, 1f), w = Mathf.Sqrt(1f - q * q) * (R + RingD * 0.9f), run = len * 0.5f - 0.36f - w;
                    if (run < 0.2f) continue;
                    ReadOnlySpan<float> ys = [y0, y1];
                    foreach (int e in Sides)
                        BuildingMesher.StoneRun(b, t => { float z = e < 0 ? -len * 0.5f + 0.36f + t : w + t; return (W(s * (HalfWide - 0.02f), 0, z), along, n); }, 0, run, ys, seed + r * 9 + e * 3 + s * 40, 0.06f, 0.6f, 1.3f, l.Snow ? 0f : 0.16f, Ashlar);
                }
            }
            Parapet(b, l, s0, s1, seed);
            PierAt(b, l, s0, spring, k, seed + 1);
            if (last) PierAt(b, l, s1, spring, k + 1, seed + 2);
            if (!Rich || l.Snow) return;
            for (int i = 0; i < 4; i++)
            {
                int s = (i & 1) == 0 ? 1 : -1; float z = -len * 0.5f + len * (0.16f + 0.22f * i + 0.1f * H(seed + 5, i));
                Hang(b, W(s * (HalfWide + 0.32f), Deck + 0.3f, z), along, l.Side(sm) * s, 0.9f + 1f * H(seed + 6, i), seed + i);
            }
        }

        /// <summary>The string course on its corbels, the parapet and its coping, from s0 to s1.</summary>
        static void Parapet(MeshBuilder b, BridgeLine l, float s0, float s1, int seed)
        {
            int n = Rich ? Mathf.RoundToInt((s1 - s0) / 1.4f) : Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 4f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(s0, s1, i / (float)n), c = Mathf.Lerp(s0, s1, (i + 1f) / n); Vector3 p = l.At(a), q = l.At(c); float seg = p.DistanceTo(q);
                using (b.PushXf(new Transform3D(Basis.LookingAt((q - p).Normalized(), Y), (p + q) * 0.5f)))
                using (b.Of(Finish.Stone))
                {
                    b.Box(V(0, -0.42f, 0), V(HalfWide * 2f, 0.4f, seg + 0.02f), Palette.Stone.Darkened(0.1f));
                    foreach (int s in Sides)
                    {
                        float x = s * (HalfWide + 0.1f), gap = N(1, 0) * 0.02f;
                        for (int k = 0; k < N(2, 0); k++) b.Fan3(V(x, Deck + 0.01f, seg * (k * 0.5f - 0.25f)), V(0.26f, 0.24f, 0.22f), Vary(Dressed, seed, i * 2 + k, 0.1f));
                        b.RoundBox(V(x, Deck + 0.19f, 0), V(0.4f, 0.14f, seg - gap), 0.035f, Vary(Dressed, seed + 1, i * 2 + s, 0.12f), 1);
                        b.Box(V(s * (HalfWide + 0.04f), 0.01f, 0), V(0.2f, 0.52f, seg - gap), Ash(seed + 2, i * 2 + s));
                        b.RoundBox(V(s * (HalfWide + 0.04f), 0.33f, 0), V(0.34f, 0.13f, seg - gap), 0.035f, Vary(Dressed, seed + 3, i * 2 + s, 0.12f).Lightened(0.05f), 1);
                        if (l.Snow && Rich) b.Box(V(s * (HalfWide + 0.04f), 0.41f, 0), V(0.28f, 0.05f, seg), SnowC);
                    }
                }
            }
        }

        /// <summary>A corbel: a block without its back, its foot cut back.</summary>
        static void Fan3(this MeshBuilder b, Vector3 c, Vector3 size, Color col)
        {
            float s = Mathf.Sign(c.X), x0 = c.X - s * size.X * 0.5f, x1 = c.X + s * size.X * 0.5f, y0 = c.Y - size.Y * 0.5f, y1 = c.Y + size.Y * 0.5f, ym = c.Y - size.Y * 0.05f, h = size.Z * 0.5f;
            b.Fan(col, X * s, [V(x1, ym, c.Z - h), V(x1, ym, c.Z + h), V(x1, y1, c.Z + h), V(x1, y1, c.Z - h)]);
            b.Fan(col.Darkened(0.15f), V(s, -1f, 0), [V(x0, y0, c.Z - h), V(x0, y0, c.Z + h), V(x1, ym, c.Z + h), V(x1, ym, c.Z - h)]);
            foreach (int e in Sides) b.Fan(col.Darkened(0.06f), Z * e, [V(x0, y0, c.Z + e * h), V(x1, ym, c.Z + e * h), V(x1, y1, c.Z + e * h), V(x0, y1, c.Z + e * h)]);
        }

        static void PierAt(MeshBuilder b, BridgeLine l, float s, float spring, int k, int seed)
        {
            var at = l.At(s); float foot = l.Ground(at) - at.Y - 1.2f, wet = l.Water(at) - at.Y;
            bool river = wet > foot + 1.3f;
            (float X, float Z) Half(float y) { float w = 1f + 0.02f * Mathf.Max(0f, spring - y); return (HalfWide * w + 0.03f, Pier * 0.5f * w); }
            using var _ = b.PushXf(Frame(l, s));
            Courses(b, foot, spring - 0.3f, 0.55f, Half, seed, river ? wet : foot + 0.6f, l.Snow);
            if (spring > foot)
                using (b.Of(Finish.Stone)) for (int i = 0; i < 3; i++) b.RoundBox(Y * (spring - 0.23f + 0.15f * i), V(2f * HalfWide + 0.16f + 0.12f * i, 0.15f, Pier + 0.08f + 0.12f * i), 0.04f, Dressed.Lightened(0.03f * i), 1);
            if (river && wet + 1.6f < spring) Cutwaters(b, foot, wet + 1f, Half, seed, wet);

            // the buttress up the spandrel, a flower carved on it, the pillar in the parapet
            float lo = Mathf.Max(spring + 0.2f, foot);
            foreach (int e in Sides)
            {
                float x = e * (HalfWide + 0.1f); int n = N(Math.Max(2, Mathf.RoundToInt((Deck - lo) / 0.62f)), 1); float h = (Deck - lo) / n;
                using (b.Of(Finish.Stone))
                {
                    for (int i = 0; i < n; i++) b.RoundBox(V(x, lo + h * (i + 0.5f), 0), V(0.34f, h - N(1, 0) * 0.02f, (i & 1) == 0 ? 0.8f : 0.96f), 0.03f, Ash(seed, 20 + i).Lightened(0.05f), 1);
                    b.RoundBox(V(x, 0.05f, 0), V(0.62f, 1.25f, 0.8f), 0.05f, Ashlars[2].Lightened(0.04f), 1);
                    b.RoundBox(V(x, 0.74f, 0), V(0.78f, 0.14f, 0.96f), 0.05f, Dressed.Lightened(0.08f), 1);
                    if (Rich && Deck - lo > 1.6f)
                    {
                        var c = V(e * (HalfWide + 0.28f), Mathf.Max(lo + 0.7f, -2.35f), 0); var ring = new Vector3[17];
                        for (int i = 0; i < ring.Length; i++) { float a = Mathf.Tau * i / (ring.Length - 1f); ring[i] = c + (Z * Mathf.Cos(a) + Y * Mathf.Sin(a)) * 0.36f; }
                        b.Tube(ring, 0.05f, Dressed.Lightened(0.08f), 5, false); Rosette(b, c, Z, X * e, 0.3f, Dressed.Lightened(0.14f), Palette.Gold, 8);
                    }
                    if (l.Snow) b.Lump(V(x, 0.83f, 0), V(0.36f, 0.08f, 0.44f), SnowC, seed + e, N(1, 0), 0.1f, box: 0.6f);
                }
                if (k % 2 == 0) Lantern(b, V(x, 0.8f, 0), 1.2f);
                else using (b.Of(Finish.Stone)) Turn(b, V(x, 0.8f, 0), Dressed.Lightened(0.05f), 10, 0.16f, 0, 0.1f, 0.06f, 0.1f, 0.1f, 0.2f, 0.2f, 0.22f, 0.3f, 0.15f, 0.42f, 0.05f, 0.5f, 0, 0.55f);
            }
            if (Rich && !l.Snow && !river && spring - foot > 2.5f && k % 2 == 1)
                BuildingMesher.Vine(b, q => (V(Half(-6f).X + 0.03f, foot + 1.1f, q), Z, X), -0.3f, 0.03f, Mathf.Min(8f, Deck - foot - 1.4f), seed, (q, _) => Mathf.Abs(q) < 0.95f, 0f, 20f, 0.02f, false);
        }

        // ------------------------------------------------------------------ the iron bridge

        /// <summary>One bay of the iron bridge from s0 to s1.</summary>
        public static void Iron(MeshBuilder b, BridgeLine l, float s0, float s1, float drop, int k, bool first, bool last)
        {
            float len = s1 - s0, sm = (s0 + s1) * 0.5f, hz = len * 0.5f - 0.75f, rise = Mathf.Clamp((drop - 1.3f) * 0.55f, 0.35f, 2.2f), foot = -0.74f - rise;
            Vector3 W(float x, float y, float z) => l.At(sm + z) + l.Side(sm + z) * x + Y * y;
            float Arch(float z) => foot + rise * (1f - z / hz * (z / hz));
            Vector3 along = l.Side(sm).Cross(Y);
            using (b.Of(Finish.Metal))
            {
                foreach (int s in Sides)
                {
                    var n = l.Side(sm) * s; float x = s * 1.5f;
                    int m = N(18, 8); var rib = new Vector3[m + 1]; var flange = new Vector3[m + 1];
                    for (int i = 0; i <= m; i++) { float z = Mathf.Lerp(-hz, hz, i / (float)m); rib[i] = W(x, Arch(z), z); flange[i] = W(x, Arch(z) + 0.13f, z); }
                    var up = new[] { n };
                    b.Sweep(rib, Same(0.1f, m + 1), Same(0.065f, m + 1), Paint, 4, up: up, n: 4f);
                    if (Rich) b.Sweep(flange, Same(0.02f, m + 1), Same(0.07f, m + 1), Paint.Lightened(0.12f), 4, up: up, n: 4f);
                    // rings between the rib and the deck, smaller toward the crown, a gilt flower in the big ones
                    foreach (int e in Sides)
                    {
                        float z = hz - 0.02f;
                        for (int i = 0; i < 8; i++)
                        {
                            float r = 0.02f; while (r < 0.8f && 2f * r < -0.52f - Arch(z - r) - 0.12f) r += 0.01f;
                            if (r < N(9, 20) * 0.01f) break;
                            var c = W(x, -0.52f - r, e * (z - r)); int seg = N(r > 0.3f ? 16 : 10, 8); var ring = new Vector3[seg + 1];
                            for (int j = 0; j <= seg; j++) { float a = Mathf.Tau * j / seg; ring[j] = c + (along * Mathf.Cos(a) + Y * Mathf.Sin(a)) * (r - 0.03f); }
                            b.Tube(ring, 0.032f, Paint, N(5, 3), false);
                            if (Rich && r > 0.24f)
                            {
                                Rosette(b, c + n * 0.03f, along, n, r * 0.42f, Palette.Gold, Red, 8);
                                for (int j = 0; j < 4; j++) { float a = Mathf.Tau * (j + 0.5f) / 4f; var d = along * Mathf.Cos(a) + Y * Mathf.Sin(a); b.Beam(c + d * r * 0.3f, c + d * (r - 0.05f), 0.035f, 0.05f, Paint); }
                            }
                            z -= 2f * r;
                        }
                    }
                    if (Rich) Shield(b, W(x, -0.72f, 0) + n * 0.12f, along * s, n);
                    // the balustrade: turned posts with gilt knobs, saltires with a ring on them
                    int bays = Mathf.Max(1, Mathf.RoundToInt(len / N(2, 3) / 0.75f));
                    for (int i = 0; i < bays; i++)
                    {
                        float z0 = -len * 0.5f + len * i / bays, z1 = z0 + len / bays; const float rx = 1.62f;
                        Vector3 p = W(s * rx, 0, z0), q = W(s * rx, 0, z1);
                        if (Rich) Turn(b, p, Paint, 7, 0.07f, -0.28f, 0.05f, -0.2f, 0.035f, -0.14f, 0.035f, 0.27f, 0.055f, 0.32f, 0.035f, 0.38f, 0.035f, 0.88f, 0.06f, 0.92f, 0.05f, 0.96f, 0.07f, 1.02f, 0, 1.1f);
                        else b.Cylinder(p - Y * 0.28f, p + Y * 1f, 0.05f, 0.05f, Paint, 4, false, false);
                        b.Beam(p + Y * 0.93f, q + Y * 0.93f, 0.09f, 0.07f, Paint.Lightened(0.1f)); b.Beam(p - Y * 0.14f, q - Y * 0.14f, 0.05f, 0.05f, Paint);
                        b.Beam(p - Y * 0.12f, q + Y * 0.9f, 0.035f, 0.035f, Paint); b.Beam(p + Y * 0.9f, q - Y * 0.12f, 0.035f, 0.035f, Paint);
                        if (!Rich) continue;
                        b.Sphere(p + Y * 1.08f, 0.05f, Palette.Gold, 5, 7);
                        var c = (p + q) * 0.5f + Y * 0.39f; var ring = new Vector3[13];
                        for (int j = 0; j < 13; j++) { float a = Mathf.Tau * j / 12f; ring[j] = c + (along * Mathf.Cos(a) + Y * Mathf.Sin(a)) * 0.2f; }
                        b.Tube(ring, 0.02f, Palette.Gold, 4, false);
                    }
                }
                foreach (float z in Rich ? new[] { -hz * 0.66f, -hz * 0.33f, 0f, hz * 0.33f, hz * 0.66f } : new[] { 0f }) b.Beam(W(-1.5f, Arch(z) + 0.08f, z), W(1.5f, Arch(z) + 0.08f, z), 0.08f, 0.1f, Paint.Darkened(0.1f));
                // the beams the deck lies on
                int parts = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
                for (int i = 0; i < parts; i++)
                    foreach (int s in Sides)
                    {
                        float z0 = -len * 0.5f + len * i / parts, z1 = z0 + len / parts;
                        b.Beam(W(s * 1.5f, -0.44f, z0), W(s * 1.5f, -0.44f, z1), 0.24f, 0.2f, Paint); b.Beam(W(s * 1.5f, -0.31f, z0), W(s * 1.5f, -0.31f, z1), 0.36f, 0.07f, Paint.Lightened(0.15f));
                    }
            }
            int planks = Rich ? Mathf.RoundToInt(len / 0.34f) : Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            for (int i = 0; i < planks; i++)
            {
                float z = -len * 0.5f + len * (i + 0.5f) / planks;
                using (b.PushXf(Frame(l, sm + z))) b.Box(Y * -0.28f, V(2.9f, 0.09f, len / planks - N(1, 0) * 0.025f), Vary(l.Snow && i % 3 != 0 ? SnowC : Palette.WoodDark, 31 + k, i, 0.2f));
            }
            Stand(b, l, s0, drop, k, first);
            if (last) Stand(b, l, s1, drop, k + 1, true);
        }

        /// <summary>What the iron bridge stands on: an abutment at its ends, a pier with cutwaters between, pillars with a lantern on it.</summary>
        static void Stand(MeshBuilder b, BridgeLine l, float s, float drop, int k, bool end)
        {
            var at = l.At(s); float foot = l.Ground(at) - at.Y - 1.2f, wet = l.Water(at) - at.Y, z = end ? 0.9f : 0.62f;
            bool river = !end && wet > foot + 1.3f;
            (float X, float Z) Half(float y) { float o = 0.05f * Mathf.Max(0f, -0.5f - y); return (1.86f + o, z + o); }
            using var _ = b.PushXf(Frame(l, s));
            Courses(b, foot, -0.5f, 0.5f, Half, 300 + k * 17, wet, l.Snow);
            if (river && wet + 1.5f < -0.6f) Cutwaters(b, foot, wet + 0.4f, Half, 310 + k, wet);
            using (b.Of(Finish.Stone)) b.RoundBox(Y * -0.42f, V(4.1f, 0.2f, z * 2f + 0.3f), 0.05f, Dressed.Lightened(0.05f), 1);
            foreach (int e in Sides)
            {
                using (b.Of(Finish.Stone))
                {
                    b.RoundBox(V(e * 1.86f, -0.24f, 0), V(0.66f, 0.2f, 0.86f), 0.05f, Dressed.Lightened(0.04f), 1);
                    b.RoundBox(V(e * 1.86f, 0.3f, 0), V(0.52f, 1.1f, 0.7f), 0.05f, Ashlars[2], 1);
                    b.RoundBox(V(e * 1.86f, 0.9f, 0), V(0.7f, 0.14f, 0.9f), 0.05f, Dressed.Lightened(0.09f), 1);
                    Rosette(b, V(e * 2.13f, 0.34f, 0), Z, X * e, 0.2f, Dressed.Lightened(0.12f), Palette.Gold, 8);
                    if (l.Snow) b.Lump(V(e * 1.86f, 0.99f, 0), V(0.32f, 0.07f, 0.42f), SnowC, k + e, N(1, 0), 0.1f, box: 0.6f);
                }
                Lantern(b, V(e * 1.86f, 0.96f, 0), 1.2f);
            }
        }

        /// <summary>The line's arms on a shield: a gilt wheel on red.</summary>
        static void Shield(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n)
        {
            ReadOnlySpan<Vector2> o = [new(-0.2f, 0.24f), new(0.2f, 0.24f), new(0.21f, 0.02f), new(0.12f, -0.18f), new(0, -0.28f), new(-0.12f, -0.18f), new(-0.21f, 0.02f)];
            var p = new Vector3[o.Length + 1];
            for (int i = 0; i <= o.Length; i++) { var q = o[i % o.Length]; p[i] = c + u * q.X + Y * q.Y; }
            b.Fan(Red, n, p.AsSpan(0, o.Length));
            b.Tube(p, 0.024f, Palette.Gold, 5, false);
            var ring = new Vector3[13];
            for (int j = 0; j < 13; j++) { float a = Mathf.Tau * j / 12f; ring[j] = c + n * 0.02f + (u * Mathf.Cos(a) + Y * Mathf.Sin(a)) * 0.09f; }
            b.Tube(ring, 0.016f, Palette.Gold, 4, false);
            for (int j = 0; j < 3; j++) { float a = Mathf.Pi * j / 3f; var d = (u * Mathf.Cos(a) + Y * Mathf.Sin(a)) * 0.09f; b.Beam(c + n * 0.02f - d, c + n * 0.02f + d, 0.014f, 0.014f, Palette.Gold); }
        }
    }
}
