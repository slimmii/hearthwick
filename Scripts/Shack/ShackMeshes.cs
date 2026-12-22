// Nerissa's shack (Shack/ShackFeature.cs): a deck of driftwood on stilts with a porch toward the sea, three walls of
// weathered planks with brass portholes, and an old boat turned over for a roof. Inside a mirror in a scallop shell on a
// dresser, a tub of sea water, shelves of jars and shells, a hammock, a rug; outside a lantern, a net with its corks,
// shells on strings under the eaves and a carved fishtail for a sign. In the shack's frame: y = 0 the ground under the
// middle of the room, the porch toward -Z. Sketched in tools/blender_sketch/shack.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Shack.Model;

namespace Hearthwick.Shack
{
    public static class ShackMeshes
    {
        const float W = ShackSpot.W, D = ShackSpot.D, Porch = ShackSpot.Porch, Deck = ShackSpot.Deck, Wall = ShackSpot.Wall;

        static readonly Color[] Drift = { Palette.Hex("#b9a78d"), Palette.Hex("#a8957b"), Palette.Hex("#c7b79d"), Palette.Hex("#9c8a72") };
        static readonly Color[] Hull = { Palette.Hex("#3f8f95"), Palette.Hex("#4a9ba0"), Palette.Hex("#37838b") };
        static readonly Color[] Shells = { Palette.Hex("#f7d9c4"), Palette.Hex("#f2b8a0"), Palette.Hex("#f6ece0"), Palette.Hex("#e8a6a0"), Palette.Hex("#d9c6e8") };
        static readonly Color DriftDark = Palette.Hex("#7d6c58"), HullRim = Palette.Hex("#f1e6cf"), Keel = Palette.Hex("#6b4129"), Barn = Palette.Hex("#8f6f4e"),
            Rope = Palette.Hex("#c9ab78"), Brass = Palette.Hex("#e0ad3e"), Cork = Palette.Hex("#c98b5a"), Net = Palette.Hex("#8d8a6d"), Glass = Palette.Hex("#bfe4ea"),
            Pearl = Palette.Hex("#fdf3ea"), Water = Palette.Hex("#4fb6c4"), Canvas = Palette.Hex("#f1e6cf"), Iron = Palette.Hex("#4d4f57");

        /// <summary>Where the lantern's light hangs, and where one stands at the mirror and looks into it.</summary>
        public static readonly Vector3 LanternAt = new(W / 2 - 0.45f, Deck + Wall - 0.55f, -D / 2 - Porch + 0.2f);
        public static readonly Vector3 MirrorAt = new(0f, Deck + 1.28f, D / 2 - 0.25f);
        /// <summary>The middle of the tub's rim, its radius and height.</summary>
        public static readonly Vector3 TubAt = new(-1.5f, Deck, -1.0f);
        public const float TubR = 0.62f, TubH = 0.52f;

        static float H(int a, int b) => Faceted.H(a, b);
        static Color Shade(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);
        static Color Wood(int seed) => Shade(Drift[(int)(H(seed, 1) * 4)], (H(seed, 2) - 0.5f) * 0.12f);

        public static ArrayMesh Build(int steps, Func<float, float, float> ground = null)
        {
            var b = new MeshBuilder();
            DeckAndStairs(b, steps);
            Walls(b);
            Roof(b);
            Furniture(b);
            Outside(b);
            ShackDress.Build(b, ground ?? ((_, _) => 0f));
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ the deck

        static void DeckAndStairs(MeshBuilder b, int steps)
        {
            float z0 = -D / 2 - Porch, z1 = D / 2;
            const int n = 18;
            for (int k = 0; k < n; k++)   // boards across, their ends uneven
            {
                float z = Mathf.Lerp(z0, z1, (k + 0.5f) / n);
                b.Beam(new Vector3(-W / 2 - 0.12f - 0.12f * H(11, k), Deck - 0.035f, z), new Vector3(W / 2 + 0.12f + 0.12f * H(12, k), Deck - 0.035f, z), (z1 - z0) / n - 0.014f, 0.07f, Wood(100 + k));
            }
            float[] xs = { -W / 2 + 0.2f, 0f, W / 2 - 0.2f }, zs = { z0 + 0.25f, -D / 2, 0.3f, z1 - 0.25f };
            for (int i = 0; i < 3; i++)
            {
                b.Beam(new Vector3(xs[i], Deck - 0.15f, z0 + 0.05f), new Vector3(xs[i], Deck - 0.15f, z1 - 0.05f), 0.14f, 0.16f, DriftDark);
                for (int j = 0; j < 4; j++)
                {
                    int s = i * 7 + j;
                    b.Limb(new Vector3[] { new(xs[i] + 0.06f * (H(s, 1) - 0.5f), -1.3f, zs[j]), new(xs[i], -0.2f, zs[j] + 0.05f * (H(s, 2) - 0.5f)), new(xs[i], Deck - 0.1f, zs[j]) }, new[] { 0.12f, 0.11f, 0.1f }, DriftDark, 7, seed: 200 + s);
                }
            }
            // (dark under the boards, so no light comes up between them)
            b.Box(new Vector3(0, Deck - 0.085f, (z0 + z1) / 2), new Vector3(W - 0.1f, 0.02f, z1 - z0 - 0.1f), DriftDark.Darkened(0.3f));
            for (int k = 0; k < steps; k++)   // steps down to the sand
            {
                float y = Deck - ShackSpot.StepRise * (k + 1), z = z0 - 0.16f - ShackSpot.StepRun * k;
                b.Beam(new Vector3(-0.75f, y, z), new Vector3(0.75f, y, z), 0.3f, 0.07f, Wood(130 + k));
            }
            float len = steps + 0.8f;
            foreach (float x in new[] { -0.66f, 0.66f })
                b.Beam(new Vector3(x, Deck - 0.12f, z0), new Vector3(x, Deck - 0.12f - ShackSpot.StepRise * len, z0 - ShackSpot.StepRun * len), 0.08f, 0.16f, DriftDark);
        }

        // ------------------------------------------------------------------ the walls

        /// <summary>Upright planks from a to c along the deck, uneven at the top under the hull; a porthole left out (along, up,
        /// radius), framed in brass.</summary>
        static void PlankWall(MeshBuilder b, Vector3 a, Vector3 c, int seed, Vector3? hole = null)
        {
            var d = c - a; float len = d.Length(); d /= len;
            int n = Math.Max(3, Mathf.RoundToInt(len / 0.24f));
            float w = len / n;
            var turn = new Basis(Vector3.Up, Mathf.Atan2(-d.Z, d.X));
            void Part(float along, float wide, float y0, float y1, int k)
            {
                if (y1 - y0 < 0.02f) return;
                using (b.PushXf(new Transform3D(turn, a + d * along + Vector3.Up * (Deck + (y0 + y1) / 2))))
                    b.Box(new Vector3(0, 0, 0.008f * (k % 2 * 2 - 1)), new Vector3(wide + 0.004f, y1 - y0, 0.06f), Shade(Drift[(int)(H(seed, 50 + k) * 4)], (H(seed, 90 + k) - 0.5f) * 0.12f));
            }
            for (int k = 0; k < n; k++)
            {
                float s = (k + 0.5f) * w, top = Wall + 0.16f + 0.1f * H(seed, k);
                if (hole is Vector3 o && Mathf.Abs(s - o.X) < o.Z + w * 0.5f)
                    for (int i = 0; i < 4; i++)   // (sawn round the porthole, in strips its frame covers the ends of)
                    {
                        float q = s + ((i + 0.5f) / 4f - 0.5f) * w, off = Mathf.Abs(q - o.X), h = off < o.Z ? Mathf.Sqrt(o.Z * o.Z - off * off) : 0f;
                        if (h <= 0f) Part(q, w / 4, 0f, top, k);
                        else { Part(q, w / 4, 0f, o.Y - h, k); Part(q, w / 4, o.Y + h, top, k); }
                    }
                else Part(s, w, 0f, top, k);
            }
            var nrm = new Vector3(d.Z, 0, -d.X);
            foreach (float y in new[] { 0.35f, 1.75f }) b.Beam(a + Vector3.Up * (Deck + y) + nrm * 0.055f, c + Vector3.Up * (Deck + y) + nrm * 0.055f, 0.05f, 0.11f, DriftDark);
            if (hole is Vector3 port)
            {
                var p = a + d * port.X + Vector3.Up * (Deck + port.Y);
                float r = port.Z, t = 0.055f;
                using (b.PushXf(new Transform3D(turn * new Basis(Vector3.Right, Mathf.Pi / 2f), p)))
                {
                    b.Lathe(Vector3.Zero, new List<Vector2> { new(r - 0.05f, -t * 0.6f), new(r - 0.03f, -t), new(r + 0.05f, -t), new(r + 0.08f, -t * 0.4f), new(r + 0.08f, t * 0.4f), new(r + 0.05f, t), new(r - 0.03f, t), new(r - 0.05f, t * 0.6f), new(r - 0.05f, -t * 0.6f) }, Brass, 24);
                    for (int i = 0; i < 6; i++)
                        foreach (int e in new[] { -1, 1 }) b.Sphere(new Vector3(Mathf.Cos(i * 1.0472f) * (r + 0.02f), e * t, Mathf.Sin(i * 1.0472f) * (r + 0.02f)), 0.016f, Brass.Darkened(0.25f), 4, 6);
                }
                b.Beam(p - d * port.Z, p + d * port.Z, 0.03f, 0.03f, Brass);
                b.Beam(p - Vector3.Up * port.Z, p + Vector3.Up * port.Z, 0.03f, 0.03f, Brass);
            }
        }

        static void Walls(MeshBuilder b)
        {
            float x = W / 2, z0 = -D / 2, z1 = D / 2;
            PlankWall(b, new(-x, 0, z1), new(x, 0, z1), 300);
            PlankWall(b, new(-x, 0, z0), new(-x, 0, z1), 320, new Vector3(1.75f, 1.2f, 0.3f));
            PlankWall(b, new(x, 0, z1), new(x, 0, z0), 340, new Vector3(1.85f, 1.2f, 0.3f));
            foreach (int s in new[] { -1, 1 })   // driftwood posts at the porch's corners and the room's, a branch left on
                for (int k = 0; k < 2; k++)
                {
                    float z = k == 0 ? z0 - Porch + 0.2f : z0, r = k == 0 ? 0.1f : 0.11f;
                    int q = 400 + s * 5 + k;
                    var p = new Vector3(s * (W / 2 - 0.02f), Deck - 0.05f, z);
                    var t = p + new Vector3(0.1f * (H(q, 1) - 0.5f), Wall + 0.14f, 0.06f * (H(q, 2) - 0.5f));
                    var m = p.Lerp(t, 0.5f) + new Vector3(0.12f * (H(q, 3) - 0.5f), 0, 0.1f * (H(q, 4) - 0.5f));
                    b.Limb(new[] { p, m, t }, new[] { r, r * 0.85f, r * 0.9f }, Drift[k], 7, seed: q);
                    b.Limb(new[] { p.Lerp(t, 0.74f), p.Lerp(t, 0.86f) + new Vector3(-s * 0.3f, 0.05f, 0), p.Lerp(t, 0.98f) + new Vector3(-s * 0.5f, 0.08f, 0) }, new[] { 0.05f, 0.042f, 0.03f }, Drift[k], 6, seed: q + 1);
                }
        }

        // ------------------------------------------------------------------ the boat turned over

        const float HL = 3.55f, HB = 3.05f, HullH = 1.35f, HZ = -Porch / 2 + 0.1f;

        /// <summary>The hull, keel up: u along it (-1 stern .. 1 bow), v from one gunwale over the keel to the other.</summary>
        internal static Vector3 HullAt(float u, float v, float off = 0f)
        {
            float f = u > 0.1f ? 1f - 0.97f * Mathf.Pow((u - 0.1f) / 0.9f, 2.6f) : 1f - 0.22f * Mathf.Pow((0.1f - u) / 1.1f, 2f);
            float a = v * Mathf.Pi / 2f, up = Mathf.Max(0f, Mathf.Cos(a)), sd = Mathf.Sin(a);
            float y = (HullH + off) * Mathf.Pow(up, 0.75f) * (0.9f + 0.1f * f);
            float z = (HB * f + off) * Mathf.Sign(sd) * Mathf.Pow(Mathf.Abs(sd), 0.85f);
            return new Vector3(u * HL + 0.21f * Mathf.Pow(Mathf.Max(0f, u), 3f) * (1f - Mathf.Abs(v)), Deck + Wall + 0.06f + y, HZ + z);
        }

        static void Roof(MeshBuilder b)
        {
            const int U = 14, V = 14;
            void Face(Vector3 a, Vector3 c, Vector3 d, Color col, Vector3 outward)
            {
                var n = (c - a).Cross(d - a);
                if (n.LengthSquared() < 1e-12f) return;
                n = n.Normalized();
                b.Triangle(a, c, d, col, n.Dot(outward) < 0f ? -n : n);
            }
            for (int i = 0; i < U; i++)
                for (int j = 0; j < V; j++)
                {
                    float u0 = i / (float)U * 2 - 1, u1 = (i + 1) / (float)U * 2 - 1, v0 = j / (float)V * 2 - 1, v1 = (j + 1) / (float)V * 2 - 1;
                    int row = Math.Min(j, V - 1 - j);
                    var c = row == 0 ? HullRim : Shade(Hull[row % 3], (H(500, i / 2 * 31 + j) - 0.5f) * 0.12f);
                    // each strake's lower edge stands out over the next one down, and the step between them is closed
                    const float lap = 0.035f;
                    bool near = v0 < 0f;
                    float o0 = near ? lap : 0f, o1 = v1 <= 0f ? 0f : lap;
                    Vector3 p0 = HullAt(u0, v0, o0), p1 = HullAt(u1, v0, o0), p2 = HullAt(u1, v1, o1), p3 = HullAt(u0, v1, o1);
                    var outward = (p0 + p2) / 2f - new Vector3((p0.X + p2.X) / 2f, Deck + Wall, HZ);
                    Face(p0, p1, p2, c, outward); Face(p0, p2, p3, c, outward);
                    float lv = near ? v0 : v1;
                    Vector3 l0 = HullAt(u0, lv, lap), l1 = HullAt(u1, lv, lap), l2 = HullAt(u1, lv, -0.01f), l3 = HullAt(u0, lv, -0.01f);
                    var down = new Vector3(0, -1f, near ? -0.4f : 0.4f);
                    Face(l0, l1, l2, c.Darkened(0.25f), down); Face(l0, l2, l3, c.Darkened(0.25f), down);
                    Vector3 q0 = HullAt(u0, v0, -0.07f), q1 = HullAt(u1, v0, -0.07f), q2 = HullAt(u1, v1, -0.07f), q3 = HullAt(u0, v1, -0.07f);
                    var ic = Barn.Darkened(0.1f + 0.1f * H(501, i * 31 + j));
                    Face(q0, q1, q2, ic, -outward); Face(q0, q2, q3, ic, -outward);
                }
            foreach (int e in new[] { -1, 1 })   // the flat stern, and the narrow bow closed behind its stem, from outside and in
                for (int k = 0; k < V / 2; k++)   // (boards across, as high as the strakes)
                {
                    float v0 = 1f - 2f * k / V, v1 = 1f - 2f * (k + 1) / V;
                    var c = k == 0 ? HullRim : Shade(Hull[(k + 1) % 3], (H(502, k) - 0.5f) * 0.12f);
                    Vector3 l0 = HullAt(e, -v0, 0.04f), r0 = HullAt(e, v0, 0.04f), r1 = HullAt(e, v1, 0.04f), l1 = HullAt(e, -v1, 0.04f), back = new Vector3(-e * 0.04f, 0, 0), step = new Vector3(e * 0.012f * (k % 2), 0, 0);
                    Face(l0 + step, r0 + step, r1 + step, c, Vector3.Right * e); Face(l0 + step, r1 + step, l1 + step, c, Vector3.Right * e);
                    Face(l0 + back, r0 + back, r1 + back, Barn.Darkened(0.2f), Vector3.Left * e); Face(l0 + back, r1 + back, l1 + back, Barn.Darkened(0.2f), Vector3.Left * e);
                }
            var top = HullAt(1, 0, 0.05f);
            b.Limb(new[] { top + new Vector3(-0.1f, 0.02f, 0), top.Lerp(new Vector3(HL + 0.12f, Deck + Wall, HZ), 0.5f) + new Vector3(0.06f, 0, 0), new Vector3(HL + 0.04f, Deck + Wall - 0.04f, HZ) }, new[] { 0.08f, 0.1f, 0.09f }, Keel, 6, seed: 511);
            foreach (int s in new[] { -1, 1 })
            {
                var rim = new List<Vector3>();
                for (int i = 0; i <= 14; i++) rim.Add(HullAt(-1 + 2 * i / 14f, s * 0.995f, 0.02f) + Vector3.Up * 0.02f);
                b.Tube(rim, 0.07f, Keel, 7);
            }
            var keel = new List<Vector3>(); var kr = new List<float>();
            for (int i = 0; i <= 14; i++) { keel.Add(HullAt(-1 + 2 * i / 14f, 0f, 0.05f)); kr.Add(i < 14 ? 0.09f : 0.06f); }
            b.Limb(keel, kr, Keel, 5, seed: 510, capA: Keel, capB: Keel);
            foreach (float u in new[] { -0.6f, -0.2f, 0.2f, 0.55f })   // ribs inside
            {
                var rib = new List<Vector3>();
                for (int i = 0; i <= 10; i++) rib.Add(HullAt(u, -0.98f + 1.96f * i / 10f, -0.1f));
                b.Tube(rib, 0.045f, Keel, 6);
            }
            foreach (var (u, v) in new[] { (-0.35f, -0.45f), (0.3f, -0.62f) })   // patches
            {
                Vector3 p = HullAt(u, v, 0.055f), q = HullAt(u + 0.13f, v, 0.055f), r = HullAt(u + 0.13f, v + 0.12f, 0.065f), t = HullAt(u, v + 0.12f, 0.065f);
                var outward = new Vector3(0, 0.6f, -1f);
                Face(p, q, r, Drift[2], outward); Face(p, r, t, Drift[2], outward);
                foreach (var nail in new[] { p.Lerp(r, 0.12f), q.Lerp(t, 0.12f), r.Lerp(p, 0.12f), t.Lerp(q, 0.12f) }) b.Sphere(nail, 0.02f, Iron, 4, 6);
            }
            for (int k = 0; k < 7; k++)   // barnacles
                b.Lump(HullAt(-0.8f + 0.22f * k + 0.1f * H(520, k), -0.3f - 0.4f * H(521, k), 0.03f), 0.05f + 0.03f * H(522, k), HullRim, 530 + k, 0, 0.2f);
        }

        // ------------------------------------------------------------------ inside

        /// <summary>A fan shell standing on its hinge at c, ribbed, facing -Z.</summary>
        static void Scallop(MeshBuilder b, Vector3 c, float r, Color col, float rx = 0f, float rz = 0f, int ribs = 7, float thick = 0.12f)
        {
            int n = ribs * 2;
            const int rows = 4;
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, rz) * new Basis(Vector3.Right, rx), c)))
            {
                var g = new Vector3[rows + 1, n + 1];
                for (int i = 0; i <= rows; i++)
                    for (int j = 0; j <= n; j++)
                    {
                        float t = i / (float)rows, a = Mathf.Lerp(-1.25f, 1.25f, j / (float)n), rib = j % 2 == 1 ? 1f : -1f, q = r * t * (1f + 0.05f * rib * t);
                        g[i, j] = new Vector3(Mathf.Sin(a) * q, Mathf.Cos(a) * q, -r * thick * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 0.8f + 0.1f)) - 0.02f * r * rib * t);
                    }
                b.Grid(g, col, colorAt: (i, j) => Shade(col.Darkened(0.1f).Lerp(col.Lightened(0.2f), i / (float)rows), 0.06f * (j % 2 == 1 ? 1f : -1f)), inside: (i, j) => new Vector3(g[i, j].X, g[i, j].Y, 1f), doubleSided: true);
                b.Limb(new Vector3(-0.22f * r, 0.02f * r, 0), new Vector3(0.22f * r, 0.02f * r, 0), 0.07f * r, 0.07f * r, col.Darkened(0.12f), 5);
            }
        }

        static void Furniture(MeshBuilder b)
        {
            float y = Deck, z = D / 2 - 0.1f;
            // the dresser and the mirror in its shell
            b.RoundBox(new(0, y + 0.72f, z - 0.22f), new(1.5f, 0.08f, 0.46f), 0.03f, Drift[2]);
            foreach (int s in new[] { -1, 1 }) b.Limb(new Vector3(s * 0.6f, y, z - 0.3f), new Vector3(s * 0.635f, y + 0.7f, z - 0.28f), 0.06f, 0.05f, Drift[1], 6, seed: 551 + s);
            b.Box(new(0, y + 0.5f, z - 0.2f), new(1.2f, 0.3f, 0.36f), Drift[0]);
            foreach (int s in new[] { -1, 1 }) { b.Box(new(s * 0.29f, y + 0.5f, z - 0.385f), new(0.54f, 0.22f, 0.02f), Drift[2]); b.Sphere(new(s * 0.28f, y + 0.5f, z - 0.41f), 0.03f, Brass); }
            Scallop(b, new(0, y + 0.82f, z - 0.05f), 0.92f, Shells[1], ribs: 9, thick: 0.06f);
            b.Ellipsoid(new(0, y + 1.28f, z - 0.13f), new(0.3f, 0.38f, 0.03f), Glass, 12, 24);
            var rim = new List<Vector3>();
            for (int i = 0; i <= 28; i++) rim.Add(new(0.31f * Mathf.Cos(Mathf.Tau * i / 28f), y + 1.28f + 0.39f * Mathf.Sin(Mathf.Tau * i / 28f), z - 0.145f));
            b.Tube(rim, 0.028f, Pearl, 7, false);
            // (a gleam on the glass)
            b.Beam(new(-0.12f, y + 1.3f, z - 0.162f), new(0.02f, y + 1.5f, z - 0.158f), 0.004f, 0.03f, Colors.White);
            Scallop(b, new(-0.55f, y + 0.77f, z - 0.3f), 0.14f, Shells[4], 0.5f);
            b.Sphere(new(-0.4f, y + 0.79f, z - 0.33f), 0.03f, Pearl); b.Sphere(new(0.42f, y + 0.79f, z - 0.3f), 0.035f, Pearl);
            b.Cylinder(new(0.58f, y + 0.76f, z - 0.22f), new(0.58f, y + 0.92f, z - 0.22f), 0.05f, 0.06f, Glass, 10);
            b.Limb(new Vector3[] { new(0.58f, y + 0.9f, z - 0.22f), new(0.62f, y + 1.1f, z - 0.22f), new(0.56f, y + 1.22f, z - 0.24f) }, new[] { 0.014f, 0.012f, 0.004f }, Palette.Hex("#f2806b"), 5, seed: 553);

            // the tub of sea water, a stool by it with a towel
            var c = TubAt; const float R = TubR;
            b.Lathe(c, new List<Vector2> { new(R * 0.86f, 0f), new(R * 0.98f, 0.25f), new(R, TubH), new(R - 0.06f, TubH), new(R - 0.09f, 0.3f) }, Barn, 24, colorAt: (i, j) => Shade(Barn, (j % 2) * 0.06f - 0.03f));
            foreach (float h in new[] { 0.12f, 0.4f })
            {
                var hoop = new List<Vector3>(); float hr = R * (h < 0.2f ? 0.925f : 1.0f) + 0.012f;
                for (int i = 0; i <= 24; i++) hoop.Add(c + new Vector3(hr * Mathf.Cos(Mathf.Tau * i / 24f), h, hr * Mathf.Sin(Mathf.Tau * i / 24f)));
                b.Tube(hoop, 0.022f, Iron, 6, false);
            }
            b.Cylinder(c + Vector3.Up * 0.38f, c + Vector3.Up * 0.42f, R - 0.07f, R - 0.07f, Water, 24);
            for (int k = 0; k < 2; k++)
            {
                var ring = new List<Vector3>(); float rr = 0.18f + 0.2f * k;
                for (int i = 0; i <= 18; i++) ring.Add(c + new Vector3(0.05f + rr * Mathf.Cos(Mathf.Tau * i / 18f), 0.422f, rr * Mathf.Sin(Mathf.Tau * i / 18f)));
                b.Tube(ring, 0.009f, Water.Lightened(0.5f), 5, false);
            }
            b.RoundBox(c + new Vector3(R + 0.22f, 0.3f, 0.3f), new(0.36f, 0.06f, 0.32f), 0.02f, Drift[2]);
            foreach (float lx in new[] { 0.09f, 0.35f }) foreach (float lz in new[] { 0.19f, 0.41f }) b.Limb(c + new Vector3(R + lx, 0, lz), c + new Vector3(R + lx, 0.29f, lz), 0.03f, 0.03f, Drift[1], 5);
            b.RoundBox(c + new Vector3(R + 0.22f, 0.36f, 0.3f), new(0.27f, 0.06f, 0.21f), 0.025f, Shells[4]);

            // shelves along the right wall: jars, shells, a starfish
            float sx = W / 2 - 0.2f, sz = 0.55f;
            foreach (float h in new[] { 0.95f, 1.45f })
            {
                b.RoundBox(new(sx, y + h, sz), new(0.28f, 0.05f, 1.2f), 0.02f, Drift[2]);
                for (int k = 0; k < 5; k++)
                {
                    int q = (int)(h * 100f) + k;
                    var p = new Vector3(sx - 0.01f, y + h + 0.025f, sz - 0.48f + 0.24f * k);
                    float jar = 0.13f + 0.08f * H(q, 2);
                    if (H(q, 1) < 0.45f)
                    {
                        b.Cylinder(p, p + Vector3.Up * jar, 0.055f, 0.05f, Glass.Lerp(Shells[(int)(H(q, 3) * 5)], 0.5f), 10);
                        b.Cylinder(p + Vector3.Up * jar, p + Vector3.Up * (jar + 0.03f), 0.05f, 0.045f, Cork, 8);
                    }
                    else if (H(q, 1) < 0.8f)
                        using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2f), p))) Scallop(b, new(0, 0.01f, 0), 0.11f, Shells[(int)(H(q, 4) * 5)], 0.15f);
                    else b.Lump(p + Vector3.Up * 0.06f, 0.06f, Shells[2], q, 1, 0.1f);
                }
            }

            // a hammock across the corner
            Vector3 ha = new(-W / 2 + 0.1f, y + 1.35f, 0.1f), hc = new(-0.95f, y + 1.35f, D / 2 - 0.1f), hd = hc - ha, side = new Vector3(-hd.Z, 0, hd.X).Normalized();
            const int N = 14;
            var g = new Vector3[N + 1, 7];
            for (int i = 0; i <= N; i++)
                for (int j = 0; j < 7; j++)
                {
                    float t = i / (float)N, s = j / 3f - 1f, w = 0.42f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * t)), 0.6f) + 0.02f;
                    g[i, j] = ha + hd * t - Vector3.Up * (0.62f * 4f * t * (1f - t)) + side * w * s + Vector3.Up * 0.16f * s * s * Mathf.Sin(Mathf.Pi * t);
                }
            Color Cloth(int i) => i / 2 % 2 == 1 ? Canvas : Shells[3];
            b.Grid(g, Canvas, colorAt: (i, j) => Cloth(i), inside: (i, j) => g[i, j] + Vector3.Up, doubleSided: true);
            b.Lump(g[11, 3] + Vector3.Up * 0.1f, new Vector3(0.2f, 0.09f, 0.16f), Shells[4], 571, 1, 0.08f);

            // a round rug
            var rug = new (float r, Color c)[] { (0.95f, Hull[1]), (0.78f, HullRim), (0.6f, Shells[1]), (0.36f, HullRim) };
            for (int k = 0; k < rug.Length; k++) b.Cylinder(new(0.35f, Deck, -0.35f), new(0.35f, Deck + 0.012f + 0.006f * k, -0.35f), rug[k].r, rug[k].r, rug[k].c, 26, capA: false);
        }

        // ------------------------------------------------------------------ outside

        static void Outside(MeshBuilder b)
        {
            float f = -D / 2 - Porch + 0.2f, y = Deck + Wall;
            static float Sag(float t) { float q = t * 3f % 1f; return 0.22f * 4f * q * (1f - q); }
            for (int k = 0; k < 16; k++)   // shells and corks on strings along the eaves
            {
                float t = (k + 0.5f) / 16f, h = 0.1f + 0.16f * H(580, k);
                var top = new Vector3(Mathf.Lerp(-W / 2 + 0.15f, W / 2 - 0.15f, t), y - 0.02f - Sag(t), f - 0.1f);
                b.Tube(new[] { top, top - Vector3.Up * h }, 0.006f, Rope, 4);
                if (k % 3 == 2) b.Lump(top - Vector3.Up * (h + 0.03f), 0.045f, Cork, 581 + k, 0, 0.1f);
                else Scallop(b, top - Vector3.Up * (h + 0.1f), 0.1f, Shells[k % 5], 0f, 0.3f * (H(582, k) - 0.5f), 4);
            }
            var line = new List<Vector3>();
            for (int i = 0; i <= 36; i++) line.Add(new(Mathf.Lerp(-W / 2, W / 2, i / 36f), y - 0.02f - Sag(Mathf.Min(i / 36f, 0.9999f)), f - 0.1f));
            b.Tube(line, 0.014f, Rope, 5);

            // the lantern by the right post
            var p = LanternAt;
            b.Tube(new[] { p + Vector3.Up * 0.6f, p + Vector3.Up * 0.2f }, 0.01f, Iron, 4);
            b.Turned(p, new Vector2[] { new(0f, 0.22f), new(0.02f, 0.2f), new(0.1f, 0.14f), new(0.1f, 0.12f) }, Iron, 6);
            b.Use(Mat.NightGlow);
            b.Turned(p, new Vector2[] { new(0.08f, 0.12f), new(0.08f, -0.08f) }, Palette.Hex("#ffe7a3"), 6);
            b.Use(Mat.Toon);
            b.Turned(p, new Vector2[] { new(0.1f, -0.08f), new(0.1f, -0.11f), new(0.02f, -0.13f), new(0f, -0.13f) }, Iron, 6);

            // the sign: a fishtail cut from a board, hung from the left branch
            Vector2[] pts = { new(0, 0.3f), new(0.07f, 0.12f), new(0.05f, -0.06f), new(0.12f, -0.16f), new(0.26f, -0.2f), new(0.3f, -0.34f), new(0.12f, -0.34f), new(0, -0.25f),
                new(-0.12f, -0.34f), new(-0.3f, -0.34f), new(-0.26f, -0.2f), new(-0.12f, -0.16f), new(-0.05f, -0.06f), new(-0.07f, 0.12f) };
            using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(-W / 2 + 0.62f, y - 0.62f, f - 0.05f))))
            {
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector2 a = pts[i], c = pts[(i + 1) % pts.Length];
                    b.Triangle(new(0, -0.08f, -0.03f), new(a.X, a.Y, -0.03f), new(c.X, c.Y, -0.03f), Hull[1], Vector3.Forward);
                    b.Triangle(new(0, -0.08f, 0.03f), new(a.X, a.Y, 0.03f), new(c.X, c.Y, 0.03f), Hull[2], Vector3.Back);
                    var n = new Vector3(a.Y - c.Y, c.X - a.X, 0).Normalized();
                    var mid = (a + c) / 2f - new Vector2(0, -0.08f);
                    if (n.X * mid.X + n.Y * mid.Y < 0f) n = -n;
                    b.Quad(new(a.X, a.Y, -0.03f), new(c.X, c.Y, -0.03f), new(c.X, c.Y, 0.03f), new(a.X, a.Y, 0.03f), HullRim, n);
                }
                b.Tube(new Vector3[] { new(0, 0.3f, 0), new(0, 0.62f, 0) }, 0.01f, Rope, 4);
            }

            // a net over the side wall with its corks
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                var cord = new List<Vector3>();
                for (int j = 0; j < 7; j++) cord.Add(new(-W / 2 - 0.12f - 0.03f * Mathf.Sin(j * 2 + i), Deck + Mathf.Lerp(1.95f, 0.5f + 0.25f * Mathf.Sin(t * 5f), j / 6f), Mathf.Lerp(-1.5f, 0f, t) + 0.1f * (j % 2)));
                b.Tube(cord, 0.01f, Net, 4);
            }
            for (int j = 0; j < 5; j++)
            {
                var cord = new List<Vector3>();
                for (int i = 0; i < 8; i++) cord.Add(new(-W / 2 - 0.13f, Deck + Mathf.Lerp(1.95f, 0.7f, j / 5f) - 0.08f * Mathf.Sin(Mathf.Pi * i / 7f), Mathf.Lerp(-1.5f, 0.05f, i / 7f)));
                b.Tube(cord, 0.01f, Net, 4);
            }
            for (int i = 0; i < 6; i++) b.Lump(new Vector3(-W / 2 - 0.16f, Deck + 1.97f, -1.45f + 0.28f * i), new Vector3(0.05f, 0.05f, 0.08f), i % 2 == 0 ? Cork : HullRim, 600 + i, 0, 0.1f);
            // a coil of rope on the porch, two oars against the back
            for (int k = 0; k < 4; k++)
            {
                var ring = new List<Vector3>(); float r = 0.22f - 0.02f * k;
                for (int i = 0; i <= 16; i++) ring.Add(new(W / 2 - 0.5f + r * Mathf.Cos(Mathf.Tau * i / 16f), Deck + 0.035f + 0.055f * k, -D / 2 - 1.0f + r * Mathf.Sin(Mathf.Tau * i / 16f)));
                b.Tube(ring, 0.035f, Rope, 6, false);
            }
            foreach (var (x, r) in new[] { (0.95f, -0.2f), (1.3f, 0.3f) })
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, r), new Vector3(x, 0f, D / 2 + 0.18f))))
                {
                    b.Limb(new Vector3(0, -0.2f, 0), new Vector3(0, 2.0f, 0), 0.03f, 0.03f, Drift[2], 6, seed: 610);
                    b.RoundBox(new(0, 2.2f, 0), new(0.2f, 0.55f, 0.04f), 0.02f, Hull[1]);
                }
        }
    }
}
