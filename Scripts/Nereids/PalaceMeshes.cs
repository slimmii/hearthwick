// Pearlspire's shapes (sketched in tools/blender_sketch/nereids.py, which this mirrors part for part): a palace of white
// marble and mother-of-pearl, never a ruin and never a toy. The gatehouse (House): columns before it, a great scallop over
// its arch, the gate itself two leaves of nacre in panels under a gold sun of the sea (Gate); the court paved round a star
// of the sea, pearl lamps, balustrades along the quay; the steps down to the reef between rails on posts; the avenue's
// flagstones; the wards' walls (blind arcades of round arches, windows where they are high, balustrades along the walks);
// the towers (a fluted drum with round-headed windows, a gallery of columns round a drum of nacre, a dome of glazed tiles
// with gold ribs, a spire like a tower shell); the temples on the wards; the sea gate over the avenue, a marble arch one rows
// under. The keep and the great trident are in PalaceMeshes.Trident.cs, the nereids of marble in PalaceMeshes.Statues.cs,
// what the sea has done to it in Weather here and SeaLife/SeaMoss.cs (a Growth that is Soft). All in the palace's
// own frame (NereidPalace: x across, z into the rock, the front looks along -Z), heights over the sea, metres. Windows, pearls
// and the trident's sea-glass are on the material that glows after dark (and in the dark of the sea).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nereids.Model;
using Hearthwick.World;
using static Hearthwick.Dwarves.HoldMeshes;

namespace Hearthwick.Nereids
{
    public static partial class PalaceMeshes
    {
        // marble (its lit side, its shade, its joints), mother-of-pearl (lavender, blue and pink sheens), gold, the glazed tiles
        static readonly Color Marble = Palette.Hex("#e9e1d3"), MarbleL = Palette.Hex("#f8f4ec"), MarbleD = Palette.Hex("#cbbdab"), MarbleK = Palette.Hex("#a39282");
        static readonly Color Nacre = Palette.Hex("#e6d9ec"), NacreB = Palette.Hex("#cfe5ec"), NacreP = Palette.Hex("#f3d6dc");
        static readonly Color Gold = Palette.Hex("#dcb553"), GoldD = Palette.Hex("#a98838"), GoldL = Palette.Hex("#f2d88a");
        static readonly Color Aqua = Palette.Hex("#4fb5b3"), AquaL = Palette.Hex("#7fd3cc"), AquaD = Palette.Hex("#38908f");
        // coral laid in the court; the paving and the steps; a pearl that does not shine
        static readonly Color Coral = Palette.Hex("#e9897d"), CoralL = Palette.Hex("#f6b3a3"), Pale = Palette.Hex("#efe6d2"), PaleD = Palette.Hex("#d9ccb2"), Wet = Palette.Hex("#b9ab95");
        static readonly Color Bead = Palette.Hex("#f6f0f2");
        // what glows: the windows, the pearls, the trident's sea-glass
        static readonly Color Lit = Palette.Hex("#ffe6ad"), Pearl = Palette.Hex("#fdf8f0"), Tide = Palette.Hex("#4fe0d0");
        // (what the sea has done: moss, and where it dries, weed at the waterline, a film the deeper it lies)
        static readonly Color MossD = Palette.Hex("#4b7234"), MossDry = Palette.Hex("#58703a"), Weed = Palette.Hex("#3f6c4c"), Film = Palette.Hex("#5f7f86");

        /// <summary>A builder for the palace: marble, but for what is gold (metal) and what is glazed or nacre (gloss).</summary>
        public static MeshBuilder Masonry() => new() { Finish = Finish.Stone, Finishes = finishes, Grain = 4.7f };
        static readonly List<(Color, Finish)> finishes = new()
        {
            (Gold, Finish.Metal), (GoldD, Finish.Metal), (GoldL, Finish.Metal), (Aqua, Finish.Gloss), (AquaL, Finish.Gloss), (AquaD, Finish.Gloss),
            (Nacre, Finish.Gloss), (NacreB, Finish.Gloss), (NacreP, Finish.Gloss), (Bead, Finish.Gloss),
        };

        // the arch: where it springs, its rings (R2: the gate itself); the gate's plane, in from the front; the front's half
        // width and its height (over the court)
        public const float Spring = 8f, R0 = 5f, R1 = 4.4f, R2 = 3.85f, DoorZ = 2.2f, HalfW = 12f, BodyH = 17f;
        /// <summary>How high the court's paving lies over its ground (what one walks on).</summary>
        public const float Paving = 0.06f;
        /// <summary>How high the knockers' rings hang (over the court).</summary>
        public const float KnockY = 2.2f;
        /// <summary>The wards' walks lie this deep behind their walls' faces (where the ward is level).</summary>
        const float Walk = NereidPalace.Skirt;
        const float G = NereidPalace.Ground;

        /// <summary>The pearl lamps on the court and at the steps: where the pearl shines (over the sea), how large the lamp.</summary>
        public static readonly List<(Vector3 At, float Size)> Lamps = new();

        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        static readonly int[] Sides = { -1, 1 };
        /// <summary>A row's colour from a list, the last one for the rows past its end.</summary>
        static Func<int, Color> Rows(params Color[] c) => i => c[Math.Min(i, c.Length - 1)];
        static float Fluted(int j) => j % 2 == 1 ? 1f : 0.96f;

        /// <summary>The yaw (degrees) that turns what looks along -Z to look along (dx, dz).</summary>
        static float YawOut(float dx, float dz) => Mathf.RadToDeg(Mathf.Atan2(-dx, -dz));
        static Transform3D Turn(Vector3 at, Vector3 axis, float deg) => new(new Basis(axis, Mathf.DegToRad(deg)), at);

        /// <summary>Parts on the material that glows after dark.</summary>
        static void Glowing(MeshBuilder b, Action draw)
        {
            b.Use(Mat.NightGlow);
            draw();
            b.Use(Mat.Toon);
        }

        static void PearlAt(MeshBuilder b, Vector3 at, float r, int lat = 6, int lon = 10) => Glowing(b, () => b.Sphere(at, r, Pearl, lat, lon));

        /// <summary>What the sea has done to it all: Weathered, over what is built so far. up: the height over the sea of y 0. What
        /// glows keeps its colours.</summary>
        public static void Weather(MeshBuilder b, float up = 0f) => b.Recolour((p, n, c) => Weathered(p, n, c, up + p.Y), Mat.NightGlow);

        /// <summary>The colour c at a place of the palace (p, the way n it faces, h over the sea) with the sea on it: a coat of moss on what
        /// faces up, in patches as large as a room, algae in runs down what is steep, darker and greener the deeper, a band of weed at the
        /// waterline. The gold and the glazed tiles take less of it. (A colour's alpha says what it is made of: it stays.)</summary>
        public static Color Weathered(Vector3 p, Vector3 n, Color c, float h, bool coated = false)
        {
            float k = Mathf.IsEqualApprox(c.A, Finishes.Alpha(Finish.Metal)) || Mathf.IsEqualApprox(c.A, Finishes.Alpha(Finish.Gloss)) ? 0.35f : 1f, made = c.A;
            float coat = coated ? 0f : Smooth(0.3f, 0.75f, n.Y) * Smooth(0.36f, 0.62f, 0.7f * Crust.Noise(p.X + 0.4f * p.Y, p.Z - 0.4f * p.Y, 77, 4.6f) + 0.3f * Crust.Noise(p.X, p.Z, 78, 1.3f));
            float run = Smooth(0.55f, 0.1f, Mathf.Abs(n.Y)) * Smooth(0.5f, 0.78f, 0.75f * Crust.Noise(p.X * 1.3f + p.Z * 1.1f, p.Y * 0.14f, 79, 1.5f) + 0.25f * Crust.Noise(p.X - p.Z, p.Y, 80, 2.4f));
            c = c.Lerp(MossD.Lerp(MossDry, Smooth(-1f, 3f, h)), k * Mathf.Max(0.8f * coat, 0.55f * run));
            c = c.Lerp(c.Darkened(0.3f).Lerp(Film, 0.35f), 0.55f * Smooth(0f, -32f, h));
            c = c.Lerp(Weed, 0.5f * Smooth(-2.2f, -0.8f, h) * Smooth(1.4f, 0.2f, h));
            return new Color(c.R, c.G, c.B, made);
        }

        // ---------------------------------------------------------------- building blocks

        /// <summary>A fluted column of marble on a moulded base, a capital with a gold band and an abacus over it.</summary>
        static void Column(MeshBuilder b, float x, float z, float y0, float y1, float r, int seed, Color? col = null)
        {
            var c = col ?? Marble;
            b.Turned(V(x, 0f, z), new Vector2[] { new(r * 1.4f, y0), new(r * 1.4f, y0 + 0.3f * r), new(r * 1.15f, y0 + 0.5f * r), new(r, y0 + 0.75f * r), new(r * 0.86f, y1 - 0.75f * r), new(r, y1 - 0.6f * r), new(r * 1.3f, y1 - 0.25f * r), new(r * 1.4f, y1) },
                c, 12, 0.5f, seed, Rows(MarbleD, MarbleL, Marble, c, Gold, MarbleL, MarbleL), j => j % 2 == 1 ? 1f : 0.9f);
            b.Box(V(x, y1 + 0.14f * r, z), V(2.9f * r, 0.28f * r, 2.9f * r), MarbleL);
        }

        /// <summary>A window with a round head, the middle of its foot at the origin, looking along -Z: a gold frame, the light
        /// in it, a mullion.</summary>
        static void Window(MeshBuilder b, float w, float h, float frame = 0.2f)
        {
            void Pane(float ww, float hh, float y, float z, Color c)
            {
                float r = ww * 0.5f;
                var pts = new List<Vector3> { V(-r, y, z), V(r, y, z) };
                for (int k = 0; k <= 8; k++) { float a = Mathf.Pi * k / 8f; pts.Add(V(r * Mathf.Cos(a), y + hh - r + r * Mathf.Sin(a), z)); }
                pts.Add(V(-r, y, z));
                var mid = V(0f, y + hh * 0.45f, z);
                for (int k = 0; k + 1 < pts.Count; k++) Tri(b, mid, pts[k], pts[k + 1], c, mid + Vector3.Back);
            }
            Pane(w + 2f * frame, h + 2f * frame, -frame, -0.06f, Gold);
            Glowing(b, () => Pane(w, h, 0f, -0.12f, Lit));
            if (w > 0.8f) b.Box(V(0f, (h - w * 0.5f) * 0.5f, -0.16f), V(0.08f * w, h - w * 0.5f, 0.06f), Gold);
        }

        /// <summary>A scallop shell standing in the XY plane about its hinge c, opening upward and looking along -Z: n rounded ribs
        /// fanning over spread degrees either side of up, the whole of it bulging toward the viewer, growth lines across the ribs,
        /// a gently scalloped rim, ears at the hinge. rim: beads along it. Seen from both sides.</summary>
        static void Scallop(MeshBuilder b, Vector3 c, float R, int n, Color[] cols, float spread = 100f, Color? rim = null, Finish finish = Finish.Gloss, bool twoSided = true)
        {
            // (as finely made as it is large where it stands: a lamp's is a hand across, the crest's twelve metres)
            float size = R * b.Xf.Basis.Scale.X;
            int rows = size < 1.5f ? 4 : size < 4f ? 6 : 10, sub = size < 1.5f ? 2 : size < 4f ? 3 : 6;
            float A = Mathf.DegToRad(spread), depth = R * 0.06f, bulge = R * 0.14f;
            Vector3 At(int i, int k, int j)
            {
                float a = -A + 2f * A * (i + k / (float)sub) / n, t = j / (float)rows, rib = Mathf.Sin(Mathf.Pi * k / sub);
                float rr = R * (0.08f + 0.92f * t) * (1f + 0.03f * rib * t);
                return c + V(Mathf.Sin(a) * rr, Mathf.Cos(a) * rr, -depth * rib * (0.3f + 0.7f * t) - bulge * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 0.85f)) * Mathf.Cos(a * 0.6f));
            }
            var g = new Vector3[rows + 1, n * sub + 1];
            for (int j = 0; j <= rows; j++)
                for (int q = 0; q <= n * sub; q++) g[j, q] = At(Math.Min(q / sub, n - 1), q == n * sub ? sub : q % sub, j);
            Color Col(int j, int q)
            {
                int i = Math.Min(q / sub, n - 1), k = q == n * sub ? sub : q % sub;
                var bs = cols[i % cols.Length];
                float band = (j / 2) % 2 == 1 ? 0.035f : -0.02f, rib = Mathf.Sin(Mathf.Pi * k / sub);
                return Shade(bs.Darkened(0.08f).Lerp(bs.Lightened(0.25f), j / (float)rows), band + 0.07f * (rib - 0.6f));
            }
            using (b.Of(finish))
            {
                b.Grid(g, cols[0], colorAt: Col, inside: (_, _) => c + V(0f, R * 0.4f, R), doubleSided: twoSided, backColorAt: (j, q) => Col(j, q).Darkened(0.12f));
                foreach (int s in Sides)
                {
                    Vector3 p0 = c + V(s * R * 0.05f, -R * 0.02f, -0.02f), p1 = c + V(s * R * 0.26f, -R * 0.02f, -0.02f), p2 = c + V(s * R * 0.22f, R * 0.14f, -0.04f), p3 = c + V(s * R * 0.06f, R * 0.12f, -0.04f);
                    Quad(b, p0, p1, p2, p3, cols[0], c + V(0f, 0f, 1f));
                    Quad(b, p0, p1, p2, p3, cols[0].Darkened(0.12f), c - V(0f, 0f, 1f));
                }
            }
            if (rim is Color rc)
                for (int i = 0; i < n; i++) b.Sphere(At(i, sub / 2, rows) + V(0f, 0f, -0.02f), R * 0.03f, rc, 4, 6);
        }

        /// <summary>A spire like a tower shell: whorls narrowing upward, each bulging, a gold thread winding up the seams, a pearl
        /// on top.</summary>
        static void Conch(MeshBuilder b, float x, float z, float y0, float r0, float h, int seed, int whorls = 6)
        {
            var ys = new float[whorls + 1]; var rs = new float[whorls + 1];
            for (int k = 0; k <= whorls; k++) { ys[k] = y0 + h * (1f - Mathf.Pow(0.82f, k)) / (1f - Mathf.Pow(0.82f, whorls)); rs[k] = r0 * Mathf.Pow(1f - 0.9f * k / whorls, 1.1f); }
            using (b.Of(Finish.Gloss))
                for (int k = 0; k < whorls; k++)
                {
                    float hk = ys[k + 1] - ys[k];
                    b.Turned(V(x, 0f, z), new Vector2[] { new(rs[k] * 0.9f, ys[k]), new(rs[k] * 1.06f, ys[k] + hk * 0.3f), new(rs[k], ys[k] + hk * 0.7f), new(rs[k + 1] * 0.9f, ys[k + 1]) }, Nacre, 14, 0.55f, seed + k, Rows(NacreP, Nacre, MarbleL, MarbleL), twist: 0.12f);
                }
            var pts = new List<Vector3>();
            for (int i = 0; i <= whorls * 12; i++)
            {
                float t = i / 12f; int k = Math.Min(whorls - 1, (int)t); float f = t - k, y = ys[k] + (ys[k + 1] - ys[k]) * f, r = (rs[k] + (rs[k + 1] - rs[k]) * f) * 0.92f, a = Mathf.Tau * t + seed;
                pts.Add(V(x + Mathf.Cos(a) * r, y, z + Mathf.Sin(a) * r));
            }
            b.Tube(pts, Mathf.Max(0.04f, r0 * 0.035f), Gold, 5);
            PearlAt(b, V(x, ys[^1] + r0 * 0.12f, z), Mathf.Max(0.25f, r0 * 0.16f));
        }

        /// <summary>A dome of glazed tiles, gold ribs over it; how high its top is.</summary>
        static float Dome(MeshBuilder b, float x, float z, float y, float r, int seed, float h = 0.9f, int ribs = 12)
        {
            var prof = new Vector2[10];
            for (int a = 0; a <= 9; a++) prof[a] = new Vector2(r * Mathf.Cos(Mathf.DegToRad(a * 10f)), y + r * h * Mathf.Sin(Mathf.DegToRad(a * 10f)));
            Color[] tiles = { AquaD, Aqua, AquaL, Aqua, AquaL, Aqua, AquaL, Aqua, AquaL };
            b.Turned(V(x, 0f, z), prof, Aqua, 24, 0.7f, seed, i => tiles[i % 9]);
            for (int k = 0; k < ribs; k++)
            {
                float a = Mathf.Tau * k / ribs;
                var rib = new List<Vector3>();
                foreach (var p in prof) rib.Add(V(x + Mathf.Cos(a) * p.X * 1.015f, p.Y, z + Mathf.Sin(a) * p.X * 1.015f));
                b.Tube(rib, Mathf.Max(0.05f, r * 0.025f), Gold, 4);
            }
            return y + r * h;
        }

        /// <summary>A row of turned balusters between a plinth and a rail, along x.</summary>
        static void Balustrade(MeshBuilder b, float x0, float x1, float y, float z, int seed, float h = 1f)
        {
            float L = x1 - x0;
            int n = Math.Max(2, Mathf.RoundToInt(L / 0.55f));
            b.Box(V((x0 + x1) / 2f, y + 0.08f, z), V(L, 0.16f, 0.42f), MarbleD);
            b.Box(V((x0 + x1) / 2f, y + h - 0.08f, z), V(L, 0.16f, 0.42f), MarbleL);
            for (int i = 0; i < n; i++)
                b.Turned(V(x0 + (i + 0.5f) * L / n, 0f, z), new Vector2[] { new(0.1f, y + 0.16f), new(0.16f, y + 0.4f * h), new(0.08f, y + 0.62f * h), new(0.11f, y + h - 0.16f) }, Marble, 6, 0.5f, seed + i);
        }

        /// <summary>A ring of balusters round a gallery's roof.</summary>
        static void BalustradeRing(MeshBuilder b, float r, float y, int seed, float h = 1f)
        {
            int n = Math.Max(12, Mathf.RoundToInt(Mathf.Tau * r / 0.6f));
            b.Turned(Vector3.Zero, new Vector2[] { new(r + 0.2f, y), new(r + 0.2f, y + 0.16f), new(r - 0.2f, y + 0.16f) }, MarbleD, 40, 0.3f, seed);
            b.Turned(Vector3.Zero, new Vector2[] { new(r + 0.22f, y + h - 0.16f), new(r + 0.22f, y + h), new(r - 0.22f, y + h), new(r - 0.22f, y + h - 0.16f) }, MarbleL, 40, 0.3f, seed + 1);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n;
                b.Turned(V(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector2[] { new(0.1f, y + 0.16f), new(0.16f, y + 0.4f * h), new(0.08f, y + 0.62f * h), new(0.11f, y + h - 0.16f) }, Marble, 6, 0.5f, seed + i);
            }
        }

        /// <summary>A lamp: a fluted stand, an open clam on it, a great pearl that shines in it (its foot at (x, y, z)).</summary>
        static void PearlLamp(MeshBuilder b, float x, float y, float z, float s, int seed)
        {
            b.Turned(V(x, 0f, z), new Vector2[] { new(0.5f * s, y), new(0.42f * s, y + 0.2f * s), new(0.2f * s, y + 0.35f * s), new(0.16f * s, y + 1.4f * s), new(0.3f * s, y + 1.55f * s) }, Marble, 10, 0.5f, seed,
                Rows(MarbleD, MarbleL, Marble, Gold, Gold), j => j % 2 == 1 ? 1f : 0.88f);
            using (b.Of(Finish.Gloss))
                b.Turned(V(x, 0f, z), new Vector2[] { new(0.3f * s, y + 1.55f * s), new(0.62f * s, y + 1.72f * s), new(0.7f * s, y + 1.82f * s), new(0f, y + 1.7f * s) }, Nacre, 12, 0.5f, seed + 1, Rows(NacreP, Nacre, Gold, Gold));
            using (b.PushXf(Turn(V(x, y + 1.78f * s, z + 0.25f * s), Vector3.Right, -25f))) Scallop(b, Vector3.Zero, 0.85f * s, 9, new[] { NacreP, Nacre });
            PearlAt(b, V(x, y + 2.02f * s, z), 0.32f * s);
        }

        /// <summary>Where a pearl lamp's pearl shines.</summary>
        static Vector3 LampPearl(float x, float y, float z, float s) => V(x, y + 2.02f * s, z);

        // ---------------------------------------------------------------- the arch of the gate (pointed, as the sketch's)

        /// <summary>The outline of a pointed arch on two legs: from the foot on the -x side, up and over the point, to the foot
        /// on the +x side. Each side is an arc about a point 0.3 r past the middle.</summary>
        static List<Vector2> Arch(float r, int n = 8, float spring = Spring)
        {
            float c = 0.3f * r, R = r + c, t1 = Mathf.Acos(c / R);
            var left = new List<Vector2>();
            for (int k = 0; k <= n; k++) left.Add(new Vector2(c - R * Mathf.Cos(t1 * k / n), spring + R * Mathf.Sin(t1 * k / n)));
            left[n] = new Vector2(0f, left[n].Y);
            var pts = new List<Vector2> { new(-r, 0f), new(-r, spring * 0.5f) };
            pts.AddRange(left);
            for (int k = n - 1; k >= 0; k--) pts.Add(new Vector2(-left[k].X, left[k].Y));
            pts.Add(new Vector2(r, spring * 0.5f));
            pts.Add(new Vector2(r, 0f));
            return pts;
        }

        /// <summary>How high the point of an arch of radius r stands.</summary>
        public static float Apex(float r) => Spring + r * 1.2649f;

        static Vector3 At(Vector2 p, float z) => new(p.X, p.Y, z);

        /// <summary>The band between two arches: a ring's face (za == zb: it looks out along -z) or its soffit (ra == rb).</summary>
        static void ArchStrip(MeshBuilder b, float ra, float za, float rb, float zb, Func<int, Color> colour)
        {
            List<Vector2> A = Arch(ra), B = Arch(rb);
            for (int k = 0; k + 1 < A.Count; k++)
            {
                Vector3 p0 = At(A[k], za), p1 = At(A[k + 1], za), p2 = At(B[k + 1], zb), p3 = At(B[k], zb), mid = (p0 + p1 + p2 + p3) * 0.25f;
                var behind = za == zb ? mid + Vector3.Back : mid + new Vector3(mid.X, mid.Y - Mathf.Min(mid.Y, Spring), 0f);
                Quad(b, p0, p1, p2, p3, colour(k), behind);
            }
        }

        /// <summary>The wall round an arch: from its outline out to a rectangle (half width hw, height h).</summary>
        static void ArchWall(MeshBuilder b, float r, float hw, float h, float z, Color col)
        {
            var A = Arch(r);
            var O = new Vector2[A.Count];
            for (int k = 0; k < A.Count; k++)
            {
                var p = A[k];
                if (k <= 1 || k >= A.Count - 2) { O[k] = new Vector2(MathF.CopySign(hw, p.X), p.Y); continue; }
                float dx = p.X, dy = p.Y - Spring;
                float s = Mathf.Min(Mathf.Abs(dx) > 1e-6f ? hw / Mathf.Abs(dx) : 1e9f, dy > 1e-6f ? (h - Spring) / dy : 1e9f);
                O[k] = new Vector2(dx * s, Spring + dy * s);
            }
            var behind = V(0f, Spring, z + 50f);
            for (int k = 0; k + 1 < A.Count; k++)
            {
                var c = Shade(col, (H(77, k) - 0.5f) * 0.05f);
                Quad(b, At(A[k], z), At(A[k + 1], z), At(O[k + 1], z), At(O[k], z), c, behind);
                if (Mathf.Abs(O[k].Y - O[k + 1].Y) > 1e-4f && Mathf.Abs(O[k].X - O[k + 1].X) > 1e-4f)
                    Tri(b, At(O[k], z), At(O[k + 1], z), V(MathF.CopySign(hw, O[k].X + O[k + 1].X), h, z), c, behind);
            }
        }

        // ---------------------------------------------------------------- the gatehouse (over the court)

        /// <summary>The gatehouse, without its gate: in the frame of the court (heights over its paving). Two pairs of columns
        /// before it under an entablature, a balustrade on top, a window and a shell between each pair, the arch in rings of
        /// marble, nacre and gold stepping in to the gate, the great scallop over it with a pearl at its hinge.</summary>
        public static void House(MeshBuilder b)
        {
            foreach (int s in Sides)
            {
                Taper(b, s * (HalfW + 0.9f + R0) / 2f, (HalfW + 0.9f - R0) / 2f, (HalfW + 0.6f - R0) / 2f, -1.9f, -1.6f, 10.06f, -2f, 1f, MarbleD, MarbleL);
                Taper(b, s * (HalfW + 5.6f) / 2f, (HalfW - 5.6f) / 2f + 0.1f, (HalfW - 5.6f) / 2f, 0.015f, 0.015f, 10f, -2f, BodyH, Marble);
            }
            ArchWall(b, R0, 5.6f, BodyH, 0f, Marble);
            ArchStrip(b, R0, 0f, R0, 0.7f, _ => MarbleL);
            using (b.Of(Finish.Gloss)) ArchStrip(b, R0, 0.7f, R1, 0.7f, k => k % 4 == 0 ? Gold : k % 2 == 1 ? Nacre : NacreB);
            ArchStrip(b, R1, 0.7f, R1, 1.4f, _ => MarbleL);
            ArchStrip(b, R1, 1.4f, R2, 1.4f, k => k % 2 == 1 ? Gold : GoldD);
            ArchStrip(b, R2, 1.4f, R2, DoorZ + 0.1f, _ => MarbleD);
            b.Box(V(0f, BodyH + 0.6f, 4.5f), V(2f * HalfW + 1f, 1.2f, 9.6f), MarbleL);
            // (between its sides and the low wards' walls beside it, up to their walk)
            const float low = NereidPalace.LowWard - NereidPalace.Ground;
            foreach (int s in Sides) b.Box(V(s * (HalfW + 0.6f), (low - 2f) / 2f, 4.63f), V(1.2f, low + 2f, 10.8f), Marble, bottom: false);
            foreach (int s in Sides)
            {
                foreach (float x in new[] { 6.7f, 10.9f }) Column(b, s * x, -1.3f, 0f, BodyH - 1.9f, 0.78f, 860 + (int)x + s);
                using (b.PushXf(V(s * 8.8f, 4f, -0.05f))) Window(b, 1.5f, 6.5f, 0.25f);
                Scallop(b, V(s * 8.8f, 12f, -0.08f), 1.6f, 11, new[] { Nacre, NacreP }, rim: Bead);
            }
            b.Box(V(0f, BodyH - 1.1f, -1.3f), V(2f * HalfW + 1.4f, 1.2f, 2.2f), MarbleL);
            b.Box(V(0f, BodyH - 0.35f, -1.3f), V(2f * HalfW + 1.6f, 0.3f, 2.3f), Gold);
            Balustrade(b, -HalfW - 0.6f, -R0 - 1f, BodyH + 1.2f, -0.9f, 870);
            Balustrade(b, R0 + 1f, HalfW + 0.6f, BodyH + 1.2f, -0.9f, 880);
            Scallop(b, V(0f, BodyH - 0.4f, 0.4f), 10.5f, 15, new[] { MarbleL, Nacre }, 96f, Bead);
            PearlAt(b, V(0f, BodyH + 0.6f, -1.4f), 1.1f, 8, 12);
        }

        /// <summary>The gate, shut: two leaves of mother-of-pearl in panels, gold straps, a gold sun of the sea where they meet
        /// with a pearl in it, a ring to knock with hanging from a little gold scallop on each leaf (over the court).</summary>
        public static void Gate(MeshBuilder b)
        {
            const float z = DoorZ;
            var pts = Arch(R2);
            var behind = V(0f, Spring * 0.6f, z + 5f);
            using (b.Of(Finish.Gloss))
            {
                for (int k = 0; k + 1 < pts.Count; k++) Tri(b, V(0f, Spring * 0.6f, z), At(pts[k], z), At(pts[k + 1], z), Nacre, behind);
                Tri(b, V(0f, Spring * 0.6f, z), V(-R2, 0f, z), V(R2, 0f, z), Nacre, behind);
                foreach (int s in Sides)
                    for (int row = 0; row < 5; row++)
                        for (int j = 0; j < 2; j++)
                            b.Box(V(s * (0.55f + j * 1.55f + 0.7f), 0.9f + row * 1.85f, z - 0.06f), V(1.3f, 1.55f, 0.1f), ((row + j) % 3) switch { 0 => NacreB, 1 => NacreP, _ => Nacre }, bottom: false);
            }
            float top = Apex(R2);
            b.Box(V(0f, top / 2f, z - 0.02f), V(0.14f, top, 0.12f), GoldD);
            foreach (int s in Sides)
            {
                float cx = s * R2 / 2f;
                foreach (float y in new[] { 0.3f, 4f, 7.8f }) b.Box(V(cx, y, z - 0.12f), V(R2 - 0.1f, 0.22f, 0.2f), Gold);
                Scallop(b, V(s * 1.1f, KnockY + 0.3f, z - 0.3f), 0.5f, 9, new[] { Gold, GoldD }, finish: Finish.Metal);
                var ring = new List<Vector3>();
                for (int j = 0; j <= 12; j++) ring.Add(V(s * 1.1f + 0.28f * Mathf.Sin(Mathf.Tau * j / 12f), KnockY - 0.28f * Mathf.Cos(Mathf.Tau * j / 12f), z - 0.36f));
                b.Tube(ring, 0.05f, Gold, 5, false);
            }
            const float sy = 9.2f;
            b.Cylinder(V(0f, sy, z - 0.05f), V(0f, sy, z - 0.25f), 1.2f, 1.2f, Gold, 20, smooth: false);
            for (int k = 0; k < 16; k++)
            {
                float a = Mathf.Tau * k / 16f, L = k % 2 == 1 ? 2f : 1.55f;
                Tri(b, V(Mathf.Cos(a - 0.12f) * 1.1f, sy + Mathf.Sin(a - 0.12f) * 1.1f, z - 0.2f), V(Mathf.Cos(a + 0.12f) * 1.1f, sy + Mathf.Sin(a + 0.12f) * 1.1f, z - 0.2f), V(Mathf.Cos(a) * L, sy + Mathf.Sin(a) * L, z - 0.2f), Gold, V(0f, sy, z + 1f));
            }
            PearlAt(b, V(0f, sy, z - 0.35f), 0.55f);
        }

        // ---------------------------------------------------------------- the court and the steps (over the sea)

        /// <summary>Flagstones before the gate and in under the arch, a star of the sea laid in them in a ring of coral, low walls
        /// with balustrades along the quay's edge, pearl lamps.</summary>
        public static void Court(MeshBuilder b)
        {
            for (int j = 0; j < 8; j++)
            {
                float z = -0.9f - j * 1.85f;
                int n = j % 2 == 1 ? 11 : 10;
                for (int i = 0; i < n; i++)
                {
                    int k = j * 20 + i;
                    float x = (i - (n - 1) / 2f) * 2.4f, t = 0.12f + 0.015f * H(6, k);
                    b.Box(V(x, G + Paving - t / 2f, z), V(2.3f, t, 1.75f), Shade(Pale.Lerp(PaleD, H(8, k) * 0.4f), (H(9, k) - 0.5f) * 0.06f), bottom: false);
                }
            }
            b.Box(V(0f, G + Paving - 0.052f, 1f), V(2f * R0 - 0.1f, 0.12f, 2.6f), PaleD, bottom: false);
            const float cz = -7.2f, y = G + Paving + 0.01f;
            var c = V(0f, y, cz);
            var below = c - V(0f, 5f, 0f);
            using (b.Of(Finish.Gloss))
            {
                for (int k = 0; k < 16; k++)
                {
                    float a = Mathf.Tau * k / 16f, L = k % 2 == 0 ? 4.6f : 3f, wd = k % 2 == 0 ? 0.62f : 0.45f;
                    Vector3 d = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), nn = V(-Mathf.Sin(a), 0f, Mathf.Cos(a)), o = c + V(0f, 0.004f * (k & 3), 0f);      // (the rays overlap at their feet)
                    Tri(b, o + d * 0.9f + nn * wd, o + d * 0.9f - nn * wd, o + d * L, k % 2 == 0 ? (k % 4 == 0 ? Aqua : Gold) : AquaL, below);
                }
                for (int k = 0; k < 40; k++)
                {
                    float a0 = Mathf.Tau * k / 40f, a1 = Mathf.Tau * (k + 1) / 40f;
                    foreach (var (r0, r1, col) in new[] { (4.9f, 5.3f, k % 2 == 1 ? Coral : CoralL), (0f, 0.9f, Nacre) })
                        Quad(b, c + V(Mathf.Cos(a0) * r0, 0.001f, Mathf.Sin(a0) * r0), c + V(Mathf.Cos(a1) * r0, 0.001f, Mathf.Sin(a1) * r0), c + V(Mathf.Cos(a1) * r1, 0.001f, Mathf.Sin(a1) * r1), c + V(Mathf.Cos(a0) * r1, 0.001f, Mathf.Sin(a0) * r1), col, below);
                }
            }
            foreach (int s in Sides)
            {
                const float x0 = NereidPalace.StairHalf + 1.3f, x1 = NereidPalace.CourtHalf;
                b.Box(V(s * (x0 + x1) / 2f, G + 0.3f, -NereidPalace.CourtDeep + 0.1f), V(x1 - x0, 0.6f, 0.8f), MarbleD);
                Balustrade(b, Mathf.Min(s * x0, s * x1), Mathf.Max(s * x0, s * x1), G + 0.6f, -NereidPalace.CourtDeep + 0.1f, 90 + s);
                PearlLamp(b, s * 10.6f, G, -11f, 1.6f, 51 + s);
                PearlLamp(b, s * 10.9f, G, -3.6f, 1.3f, 41 + s);
            }
        }

        /// <summary>The steps down from the quay to the reef (each tread over the slope of the rock under it), a rail on posts
        /// along either side, pearl lamps at their head and at their foot.</summary>
        public static void Steps(MeshBuilder b)
        {
            const float top = -NereidPalace.CourtDeep - 1.5f, slope = NereidPalace.StairSlope, apron = -NereidPalace.ApronDepth, foot = NereidPalace.StairFoot;
            b.Box(V(0f, G + Paving - 0.3f, -NereidPalace.CourtDeep - 1.12f), V(2f * NereidPalace.StairHalf, 0.6f, 0.76f), Pale, bottom: false);
            const float rise = 0.3f, tread = rise / slope;
            float z = top, y = G;
            for (int k = 0; y > apron + 0.01f; k++)
            {
                b.Box(V(0f, y - 0.5f + Paving, z - tread / 2f), V(2f * NereidPalace.StairHalf, 1f, tread), Shade(Pale, (H(3, k) - 0.5f) * 0.05f), bottom: false);
                z -= tread; y = Mathf.Max(apron, y - rise);
            }
            static float Tread(float zz) => Mathf.Max(apron, G - (top - zz) * slope);
            foreach (int s in Sides)
            {
                float x = s * (NereidPalace.StairHalf + 0.5f);
                var rail = new List<Vector3>();
                foreach (float zz in new[] { top + 0.3f, top - 2f, foot + 0.5f, foot - 1f }) rail.Add(V(x, Tread(zz) + 1f, zz));
                b.Limb(rail, new[] { 0.22f, 0.22f, 0.22f, 0.22f }, MarbleL, 6, 0.5f, 30 + s, twist: 0f);
                for (float zz = top - 0.4f; zz > foot; zz -= 1f) b.Cylinder(V(x, Tread(zz) + 0.05f, zz), V(x, Tread(zz) + 0.95f, zz), 0.12f, 0.1f, Marble, 6, smooth: false);
                PearlLamp(b, x, G, top + 0.3f, 1.2f, 60 + s);
                PearlLamp(b, x, apron, foot - 1.2f, 1.2f, 62 + s);
            }
        }

        static PalaceMeshes()
        {
            foreach (int s in Sides)
            {
                Lamps.Add((LampPearl(s * 10.6f, G, -11f, 1.6f), 1.6f));
                Lamps.Add((LampPearl(s * 10.9f, G, -3.6f, 1.3f), 1.3f));
                float x = s * (NereidPalace.StairHalf + 0.5f);
                Lamps.Add((LampPearl(x, G, -NereidPalace.CourtDeep - 1.2f, 1.2f), 1.2f));
                Lamps.Add((LampPearl(x, -NereidPalace.ApronDepth, NereidPalace.StairFoot - 1.2f, 1.2f), 1.2f));
            }
        }

        /// <summary>The avenue's flagstones on the reef.</summary>
        public static void Slabs(MeshBuilder b, PalacePlan plan)
        {
            for (int i = 0; i < plan.Slabs.Count; i++)
            {
                var s = plan.Slabs[i];
                using (b.PushXf(V(s.X, s.Y, s.Z), Mathf.RadToDeg(s.Turn)))
                    b.Box(Vector3.Zero, V(2f * s.HalfW, 0.24f, 2f * s.HalfD), Shade(Pale.Lerp(Wet, 0.2f + 0.3f * H(81, i)), (H(82, i) - 0.5f) * 0.1f), bottom: false);
            }
        }

        // ---------------------------------------------------------------- the palace over the court (over the sea)

        /// <summary>A tower of the palace about its axis: a battered plinth, a fluted drum with round-headed windows, a gallery
        /// of columns round a drum of nacre, a dome with gold ribs, a spire like a tower shell.</summary>
        public static void Tower(MeshBuilder b, PalaceTower t, int seed)
        {
            using var _ = b.PushXf(V(t.X, 0f, t.Z));
            float r = t.R, foot = t.Foot, bs = t.Base, top = t.Top;
            b.Turned(Vector3.Zero, new Vector2[] { new(r * 1.3f, foot), new(r * 1.14f, bs + 0.8f), new(r * 1.22f, bs + 1f), new(r * 1.22f, bs + 1.6f), new(r, bs + 1.9f) }, Marble, 16, 0.3f, seed, Rows(MarbleD, MarbleL, Gold, MarbleL, MarbleL));
            float span = top - bs, sh = bs + 1.9f + span * 0.42f;
            b.Turned(Vector3.Zero, new Vector2[] { new(r, bs + 1.9f), new(r * 0.95f, sh) }, Marble, 24, 0.5f, seed + 1, null, Fluted);
            b.Turned(Vector3.Zero, new Vector2[] { new(r * 0.98f, (bs + sh) / 2f), new(r, (bs + sh) / 2f + 0.3f), new(r * 0.98f, (bs + sh) / 2f + 0.6f) }, Gold, 24, 0.5f, seed + 2);
            const int nw = 8;
            float wh = Mathf.Min(4f, r * 0.7f), y = bs + 3f;
            for (int k = 0; y + wh < sh - 0.8f && k < 5; k++, y += wh * 1.5f)
                for (int j = 0; j < nw; j++)
                {
                    if ((j + k) % 2 == 1) continue;
                    float a = Mathf.Tau * (j + 0.25f) / nw;
                    using (b.PushXf(V(Mathf.Cos(a) * r * 0.965f, y, Mathf.Sin(a) * r * 0.965f), YawOut(Mathf.Cos(a), Mathf.Sin(a)))) Window(b, wh * 0.42f, wh, 0.06f * r);
                }
            b.Turned(Vector3.Zero, new Vector2[] { new(r * 0.95f, sh), new(r * 1.16f, sh + 0.35f), new(r * 1.18f, sh + 0.75f), new(r * 0.9f, sh + 0.75f) }, MarbleL, 24, 0.3f, seed + 3, Rows(MarbleL, Gold, MarbleL));
            float gh = Mathf.Max(3f, Mathf.Min(span * 0.16f, r * 1.1f)), gt = sh + 0.75f + gh;
            int ncol = Math.Max(8, Mathf.RoundToInt(Mathf.Tau * r / 2.4f));
            for (int j = 0; j < ncol; j++)
            {
                float a = Mathf.Tau * (j + 0.5f) / ncol;
                Column(b, Mathf.Cos(a) * r * 0.97f, Mathf.Sin(a) * r * 0.97f, sh + 0.75f, gt - 0.3f, Mathf.Max(0.22f, r * 0.055f), seed + 10 + j);
            }
            using (b.Of(Finish.Gloss)) b.Turned(Vector3.Zero, new Vector2[] { new(r * 0.62f, sh + 0.75f), new(r * 0.62f, gt) }, NacreB, 16, 0.5f, seed + 4);
            for (int j = 0; j < 6; j++)
            {
                float a = Mathf.Tau * j / 6f;
                using (b.PushXf(V(Mathf.Cos(a) * r * 0.625f, sh + 1.2f, Mathf.Sin(a) * r * 0.625f), YawOut(Mathf.Cos(a), Mathf.Sin(a)))) Window(b, gh * 0.22f, gh * 0.62f, 0.05f * r);
            }
            b.Turned(Vector3.Zero, new Vector2[] { new(r * 1.08f, gt - 0.3f), new(r * 1.12f, gt + 0.2f), new(r * 1.12f, gt + 0.55f), new(r * 0.82f, gt + 0.55f) }, MarbleL, 24, 0.3f, seed + 5, Rows(MarbleL, Gold, MarbleL));
            float dt = Dome(b, 0f, 0f, gt + 0.55f, r * 0.82f, seed + 6, 0.85f);
            if (top - dt > 2f) Conch(b, 0f, 0f, dt - 0.3f, r * 0.3f, top - dt + 0.3f, seed + 7, Math.Clamp(t.Tiers + 1, 4, 8));
            else PearlAt(b, V(0f, dt + 0.4f, 0f), r * 0.1f);
        }

        /// <summary>A stretch of a ward's wall, its face from (X0, Z0) to (X1, Z1): a battered plinth, a blind arcade of round
        /// arches on pilasters under a cornice, rows of windows where it is high, the walk behind it, a balustrade along it.</summary>
        public static void Wall(MeshBuilder b, PalaceWall wl, int seed)
        {
            using var _ = b.PushXf(V(wl.X0, 0f, wl.Z0), YawOut(wl.Nx, wl.Nz));
            float L = Mathf.Sqrt((wl.X1 - wl.X0) * (wl.X1 - wl.X0) + (wl.Z1 - wl.Z0) * (wl.Z1 - wl.Z0)), foot = wl.Foot, y = wl.Y;
            // (walls that meet at a corner lie over each other there: each walk at a height of its own, or they flicker)
            float own = 0.003f * (seed % 32), w = y + 0.05f + own, h = y - foot, bat = Mathf.Min(1.2f, h * 0.07f);
            var behind = V(L / 2f, (foot + y) / 2f, Walk + 5f);
            Quad(b, V(0f, foot, -bat), V(L, foot, -bat), V(L, foot + h * 0.25f, -bat * 0.5f), V(0f, foot + h * 0.25f, -bat * 0.5f), MarbleD, behind);
            Quad(b, V(0f, foot + h * 0.25f, -bat * 0.5f), V(L, foot + h * 0.25f, -bat * 0.5f), V(L, w, 0f), V(0f, w, 0f), Marble, behind);
            Quad(b, V(0f, w, 0f), V(L, w, 0f), V(L, w, Walk), V(0f, w, Walk), Pale, V(L / 2f, w - 5f, Walk / 2f));
            foreach (float x in new[] { 0.06f, L - 0.06f })
                Quad(b, V(x, foot, -bat), V(x, w, 0f), V(x, w, Walk), V(x, foot, Walk), Marble, V(L / 2f, (foot + w) / 2f, Walk / 2f));
            b.Box(V(L / 2f, y - 0.15f, -0.25f), V(L, 0.5f, 0.75f), MarbleL);
            b.Box(V(L / 2f, y - 0.5f, -0.2f), V(L, 0.18f, 0.5f), Gold);
            if (h > 3f)
            {
                int m = Math.Max(1, Mathf.RoundToInt(L / 3.4f));
                float bw = L / m, ah = Mathf.Min(5f, h * 0.55f), top = y - 0.65f, rr = bw * 0.5f - 0.35f;
                for (int i = 0; i <= m; i++) b.Box(V(i * bw, top - ah / 2f, -0.15f - own), V(0.5f, ah, 0.5f), MarbleL);
                for (int i = 0; i < m; i++)
                {
                    float cx = (i + 0.5f) * bw, cy = top - rr - 0.15f, lo = top - ah;
                    var face = i % 2 == 1 ? NacreB : Nacre;
                    var back = V(cx, cy, 2f);
                    using (b.Of(Finish.Gloss))
                    {
                        Quad(b, V(cx - rr, lo, -0.03f), V(cx + rr, lo, -0.03f), V(cx + rr, cy, -0.03f), V(cx - rr, cy, -0.03f), face, back);
                        for (int k = 0; k < 10; k++)
                        {
                            float a0 = Mathf.Pi * k / 10f, a1 = Mathf.Pi * (k + 1) / 10f;
                            Tri(b, V(cx, cy, -0.03f), V(cx + Mathf.Cos(a0) * rr, cy + Mathf.Sin(a0) * rr, -0.03f), V(cx + Mathf.Cos(a1) * rr, cy + Mathf.Sin(a1) * rr, -0.03f), face, back);
                        }
                    }
                    for (int k = 0; k < 10; k++)
                    {
                        float a0 = Mathf.Pi * k / 10f, a1 = Mathf.Pi * (k + 1) / 10f;
                        Vector3 Q(float a, float rad) => V(cx + Mathf.Cos(a) * rad, cy + Mathf.Sin(a) * rad, -0.3f);
                        Quad(b, Q(a0, rr), Q(a1, rr), Q(a1, rr + 0.35f), Q(a0, rr + 0.35f), k is 4 or 5 ? Gold : MarbleL, back);
                    }
                    if (rr > 0.9f) Scallop(b, V(cx, lo + 0.15f, -0.08f), Mathf.Min(rr * 0.8f, ah * 0.4f), 9, new[] { MarbleL, Marble }, finish: Finish.Stone, twoSided: false);
                }
            }
            if (y - wl.High > 6f)
                for (float row = y - 6.4f; row > wl.High + 1.2f; row -= 6f)
                    foreach (float x in new[] { L * 0.25f, L * 0.75f })
                        using (b.PushXf(V(x, row, -0.4f))) Window(b, 1.1f, 3f);
            Balustrade(b, 0f, L, w, 0.2f, seed);
        }

        /// <summary>A temple on a ward about its middle, its floor at the ward's level, its front looking along -Z: steps all
        /// round, columns all round a cella of nacre with windows, an entablature with a gold frieze, a roof of glazed tiles
        /// with a scallop in each pediment, pearls on its corners.</summary>
        public static void Temple(MeshBuilder b, PalaceTemple a, int seed)
        {
            using var _ = b.PushXf(V(a.X, a.Y, a.Z));
            float hl = a.HalfL, hd = a.HalfD, wall = a.Wall, roof = a.Roof;
            b.Box(V(0f, -0.47f, 0f), V(2f * hl + 1.6f, 1.06f, 2f * hd + 1.6f), MarbleD, bottom: false);       // (a little over the ward's own ground)
            b.Box(V(0f, 0.1f, 0f), V(2f * hl + 0.8f, 0.4f, 2f * hd + 0.8f), Marble, bottom: false);
            b.Box(V(0f, 0.4f, 0f), V(2f * hl, 0.2f, 2f * hd), MarbleL, bottom: false);
            using (b.Of(Finish.Gloss)) b.Box(V(0f, 0.5f + wall / 2f, 0f), V(2f * hl - 3f, wall, 2f * hd - 3f), NacreB, bottom: false);
            int nb = Math.Max(2, Mathf.RoundToInt((2f * hl - 3f) / 2.6f));
            for (int i = 0; i < nb; i++)
            {
                float x = -hl + 1.5f + (i + 0.5f) * (2f * hl - 3f) / nb;
                foreach (int s in Sides)
                    using (b.PushXf(V(x, 1.6f, s * (hd - 1.52f)), s < 0 ? 0f : 180f)) Window(b, 0.9f, wall - 2.2f, 0.12f);
            }
            float ex = hl - 0.55f, ez = hd - 0.55f;
            int nx = Math.Max(2, Mathf.RoundToInt(2f * ex / 2.5f)), nz = Math.Max(1, Mathf.RoundToInt(2f * ez / 2.5f));
            for (int i = 0; i <= nx; i++)
                foreach (int s in Sides) Column(b, -ex + 2f * ex * i / nx, s * ez, 0.5f, 0.5f + wall - 0.2f, 0.34f, seed + i * 2 + (s > 0 ? 1 : 0));
            for (int j = 1; j < nz; j++)
                foreach (int s in Sides) Column(b, s * ex, -ez + 2f * ez * j / nz, 0.5f, 0.5f + wall - 0.2f, 0.34f, seed + 40 + j * 2 + (s > 0 ? 1 : 0));
            float et = 0.5f + wall + 0.1f;
            b.Box(V(0f, et + 0.3f, 0f), V(2f * hl, 0.6f, 2f * hd), MarbleL);
            b.Box(V(0f, et + 0.75f, 0f), V(2f * hl + 0.1f, 0.3f, 2f * hd + 0.1f), Gold);
            b.Box(V(0f, et + 1.05f, 0f), V(2f * hl + 0.5f, 0.3f, 2f * hd + 0.5f), MarbleL);
            float y0 = et + 1.2f, rh = roof * 0.55f;
            const int nr = 6;
            var under = V(0f, y0 - 2f, 0f);
            foreach (int s in Sides)
                for (int k = 0; k < nr; k++)
                {
                    float t0 = k / (float)nr, t1 = (k + 1f) / nr, z0 = s * (hd + 0.25f) * (1f - t0), z1 = s * (hd + 0.25f) * (1f - t1);
                    Quad(b, V(-hl - 0.25f, y0 + rh * t0, z0), V(hl + 0.25f, y0 + rh * t0, z0), V(hl + 0.25f, y0 + rh * t1, z1), V(-hl - 0.25f, y0 + rh * t1, z1), (k % 3) switch { 0 => Aqua, 1 => AquaL, _ => AquaD }, under);
                }
            b.Tube(new[] { V(-hl - 0.25f, y0 + rh + 0.05f, 0f), V(hl + 0.25f, y0 + rh + 0.05f, 0f) }, 0.16f, Gold, 6);
            foreach (int s in Sides)
            {
                float x = s * (hl + 0.26f);
                Tri(b, V(x, y0, hd + 0.25f), V(x, y0, -hd - 0.25f), V(x, y0 + rh, 0f), MarbleL, V(0f, y0 + rh / 3f, 0f));
                using (b.PushXf(V(x + s * 0.02f, y0 + 0.1f, 0f), YawOut(s, 0f))) Scallop(b, Vector3.Zero, rh * 0.78f, 11, new[] { Nacre, NacreP }, 78f);
                foreach (float zz in new[] { -hd - 0.25f, hd + 0.25f }) PearlAt(b, V(x, y0 + 0.25f, zz), 0.3f, 5, 8);
                PearlAt(b, V(x, y0 + rh + 0.4f, 0f), 0.38f, 5, 8);
            }
        }

        // ---------------------------------------------------------------- the sea gate over the avenue

        /// <summary>The sea gate without its two colossi (Figures): the pier each stands on, up from the deep, the capital on her head, and
        /// the arch they bear (PalacePlan.Arch): blocks of marble between mouldings, a gilt band, a row of pearls, shells along its back, a
        /// great scallop at its crown with a pearl before it.</summary>
        public static void SeaGate(MeshBuilder b)
        {
            const float foot = PalacePlan.ColHips - 0.52f * PalacePlan.ColSize, deep = PalacePlan.PierDeep, top = PalacePlan.ColTop;
            foreach (int s in Sides)
                using (b.PushXf(V(s * PalacePlan.ColX, 0f, PalacePlan.ColZ)))
                {
                    b.Turned(Vector3.Zero, new Vector2[] { new(PalacePlan.PierR, deep), new(10f, deep + 12f), new(9.2f, foot - 26f), new(7.4f, foot - 24f), new(7.4f, foot - 23f), new(6.6f, foot - 22f), new(6.3f, foot - 4.5f), new(7.4f, foot - 3.2f), new(7.4f, foot - 2.2f), new(8.2f, foot - 1.6f), new(8.2f, foot), new(0f, foot + 0.4f) },
                        Marble, 24, 0.4f, 80 + s, Rows(MarbleK, MarbleK, MarbleD, MarbleL, MarbleD, Marble, MarbleL, Gold, MarbleL, Marble, MarbleD));
                    for (int k = 0; k < 12; k++)
                    {
                        float c = Mathf.Cos(k * Mathf.Tau / 12f), n = Mathf.Sin(k * Mathf.Tau / 12f);
                        b.Cylinder(V(c * 6.45f, foot - 22f, n * 6.45f), V(c * 6.2f, foot - 4.5f, n * 6.2f), 0.75f, 0.7f, MarbleL, 8, capA: false, capB: false);
                    }
                    // the capital on her head: a cushion of leaves, slabs, the arch's foot
                    b.Turned(V(0f, top - 0.6f, 0f), new Vector2[] { new(2.3f, 0f), new(2.5f, 0.5f), new(3.4f, 1.5f), new(3.6f, 1.9f), new(0f, 1.9f) }, MarbleL, 20, 0.5f, 70 + s, Rows(Gold, Marble, MarbleL));
                    for (int k = 0; k < 14; k++) { float a = (k + 0.5f) * Mathf.Tau / 14f; b.Lump(V(Mathf.Cos(a) * 3f, top + 0.45f, Mathf.Sin(a) * 3f), V(0.55f, 0.85f, 0.55f), Marble, 40 + k, 1, 0.05f, 0.8f, 0f); }
                    b.Box(V(0f, top + 1.7f, 0f), V(7.6f, 0.8f, 7.2f), MarbleL); b.Box(V(0f, top + 2.3f, 0f), V(6.8f, 0.5f, 6.4f), Gold);
                    b.Box(V(0f, top + 3.3f, 0f), V(6.6f, 1.6f, 6.2f), Marble); b.Box(V(0f, top + 4.3f, 0f), V(7.4f, 0.5f, 7f), MarbleL);
                    foreach (int z in Sides) using (b.PushXf(V(0f, top + 3.3f, z * 3.15f), z < 0 ? 0f : 180f)) Scallop(b, V(0f, -0.9f, 0f), 1.5f, 9, new[] { Nacre, NacreP }, 95f);
                }
            var P = PalacePlan.Arch;
            int m = P.Length;
            Vector3 Pt(int i) => V(P[i].X, P[i].Y, P[i].Z);
            // the arch's section at i: w half its depth along the way, from lo to hi along the radius
            Vector3[] Sec(int i, float w, float lo, float hi)
            {
                Vector3 p = Pt(i), t = (Pt(Math.Min(i + 1, m - 1)) - Pt(Math.Max(i - 1, 0))).Normalized(), q = V(-t.Y, t.X, 0f), z = V(0f, 0f, w);
                if (q.Y < 0f) q = -q;
                return new[] { p + q * hi - z, p + q * hi + z, p + q * lo + z, p + q * lo - z };
            }
            void Band(float w, float lo, float hi, Func<int, Color> col, float gap = 0f)
            {
                for (int i = 0; i + 1 < m; i++)
                {
                    Vector3[] A = Sec(i, w, lo, hi), B = Sec(i + 1, w, lo, hi);
                    var mid = (Pt(i) + Pt(i + 1)) * 0.5f;
                    if (gap > 0f)
                    {
                        // (a joint between two blocks)
                        for (int k = 0; k < 4; k++) { var (a, e) = (A[k], B[k]); A[k] = a.Lerp(e, gap); B[k] = e.Lerp(a, gap); }
                        Quad(b, A[0], A[1], A[2], A[3], MarbleD, mid); Quad(b, B[0], B[1], B[2], B[3], MarbleD, mid);
                    }
                    else if (i == 0) Quad(b, A[0], A[1], A[2], A[3], MarbleD, mid);
                    else if (i == m - 2) Quad(b, B[0], B[1], B[2], B[3], MarbleD, mid);
                    var c = col(i);
                    for (int k = 0; k < 4; k++) Quad(b, A[k], A[(k + 1) % 4], B[(k + 1) % 4], B[k], Shade(c, k == 2 ? -0.05f : 0f), (A[0] + A[2] + B[0] + B[2]) * 0.25f);
                }
            }
            Band(2.5f, -2f, 1.6f, _ => MarbleD);
            Band(2.95f, -1.7f, 0.5f, i => i % 2 == 1 ? Shade(Marble, 0.05f * (H(7, i) - 0.5f)) : MarbleL, 0.035f);
            Band(3.15f, 0.55f, 0.85f, _ => Gold); Band(3.3f, 0.9f, 1.5f, _ => Marble); Band(3.75f, 1.5f, 2.05f, _ => MarbleL); Band(2.75f, -2.25f, -1.75f, _ => MarbleL);
            float n2 = (m - 1) / 2f;
            for (int i = 1; i < m - 1; i++)
            {
                var A = Sec(i, 3.35f, 1.2f, 1.2f);
                for (int k = 0; k < 2; k++) b.Sphere(A[k], 0.24f, Bead, 5, 8);
                if (i % 4 == 2 && Mathf.Abs(i - n2) > 2f) foreach (int z in Sides) b.Sphere(Sec(i, 0f, -0.6f, -0.6f)[0] + V(0f, 0f, z * 3f), 0.62f, Nacre, 6, 10);
                if (i % 3 != 0 || Mathf.Abs(i - n2) <= 3f) continue;
                var way = Pt(i + 1) - Pt(i - 1);
                using (b.PushXf(Turn(Sec(i, 0f, 2f, 2f)[0], Vector3.Back, Mathf.RadToDeg(Mathf.Atan2(way.Y, way.X))))) Scallop(b, Vector3.Zero, 1.25f, 9, new[] { MarbleL, Marble }, 95f);
            }
            var crown = Pt(m / 2);
            b.Turned(crown + V(0f, 1.9f, 0f), new Vector2[] { new(3.4f, 0f), new(3f, 0.5f), new(2.2f, 0.8f), new(2.4f, 1.5f), new(0f, 1.5f) }, MarbleL, 14, 0.4f, 71, Rows(MarbleL, Gold, Marble, MarbleL));
            using (b.PushXf(crown + V(0f, 2.9f, 0.3f))) Scallop(b, Vector3.Zero, 5.4f, 15, new[] { Nacre, NacreP }, 95f, Bead);
            PearlAt(b, SeaGatePearl, 1.5f, 10, 14);
        }

        /// <summary>Where the pearl at the sea gate's crown shines.</summary>
        public static Vector3 SeaGatePearl { get { var p = PalacePlan.Arch[PalacePlan.Arch.Length / 2]; return V(p.X, p.Y + 5.2f, p.Z - 1.2f); } }
    }
}
