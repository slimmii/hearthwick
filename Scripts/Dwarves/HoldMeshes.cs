// Emberhold's shapes (sketched in tools/blender_sketch/dwarfhold.py, which these mirror part for part): the masonry they are
// all built of, the gate with its arch, the court, the causeway over the gorge and the way up to it. The king is in
// HoldMeshes.King.cs, his throne, which is the fortress, and the stone wardens in HoldMeshes.Throne.cs, the snow and the
// icicles on it all in HoldSnow.cs. All in the hold's own frame (DwarfHold: x across, to the left hand of whoever stands
// before the gate, z into the mountain, the front looks along -Z), heights over the court, metres. Windows, runes and lamps
// are on the material that glows after dark; what the forge lights (the king's eyes, its mouths) on the one that always
// does; the flames are the campfire's (DwarfHoldFeature puts them in the bowls).
//
// What one bumps into is made of the same shapes (Solid): plain blocks without their courses and the small things.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Dwarves.Model;
using Hearthwick.Runestones.Model;
using Hearthwick.World;
using R = (float X0, float X1, float Z0, float Z1, float Y);

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        // the king's stone, its recesses, its mouldings; the fortress's, darker; the dark of niches; the joints between the blocks
        static readonly Color Ash = Palette.Hex("#9a8b7e"), AshD = Palette.Hex("#756860"), AshL = Palette.Hex("#b3a496");
        static readonly Color Rock = Palette.Hex("#625956"), RockD = Palette.Hex("#4a4341"), RockL = Palette.Hex("#7d736d");
        static readonly Color Deep = Palette.Hex("#2f2927"), Joint = Palette.Hex("#4a413e");
        static readonly Color Bronze = Palette.Hex("#7b5a3a"), BronzeD = Palette.Hex("#57402c"), BronzeL = Palette.Hex("#a67c48"), Gold = Palette.Hex("#dba94a");
        static readonly Color Snow = Palette.Hex("#f2f6fa"), SnowShade = Palette.Hex("#d6e2ee"), Lit = Palette.Hex("#ffab4e"), Ember = Palette.Hex("#ff7a2a"), Coal = Palette.Hex("#ff6a1e"), Fire = Palette.Hex("#ff9a2e");

        // the gate's arch, in the gate's own metres (it is built GateScale times as large): where it springs, its rings' radii
        // (R2: the gate itself), the gate's plane, in from the front
        const float Spring = 10.6f, R0 = 6.3f, R1 = 5.4f, R2 = 4.6f, GateZ = 2.5f;
        public const float GateScale = 1.35f;
        /// <summary>The arch's half width at its front, the gate's own, and the gate's plane.</summary>
        public const float ArchHalf = R0 * GateScale, DoorHalf = R2 * GateScale, DoorZ = GateZ * GateScale;
        /// <summary>The top of the arch.</summary>
        public const float ArchTop = (Spring + R0) * GateScale;

        /// <summary>A builder for the castle: all of it stone, but for what is bronze, gold or iron. high: what
        /// nobody comes near, its edges sharp (so fine a bevel would only cost triangles there).</summary>
        public static MeshBuilder Stone(bool high = false)
        {
            var b = new MeshBuilder { Finish = Finish.Stone, Finishes = metals, Grain = 4.7f };
            if (high) b.Bevel = 0f;
            return b;
        }
        static readonly List<(Color, Finish)> metals = new() { (Bronze, Finish.Metal), (BronzeD, Finish.Metal), (BronzeL, Finish.Metal), (Gold, Finish.Metal), (Palette.Iron, Finish.Metal), (Snow, Finish.Plain), (SnowShade, Finish.Plain) };

        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static readonly int[] Sides = { -1, 1 };

        // ---------------------------------------------------------------- building blocks

        /// <summary>A flat face whose front looks away from `behind`.</summary>
        internal static void Quad(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c, Vector3 behind)
        {
            var n = (p2 - p0).Cross(p3 - p1);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            b.Quad(p0, p1, p2, p3, c, n.Dot((p0 + p1 + p2 + p3) * 0.25f - behind) < 0f ? -n : n);
        }

        internal static void Tri(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color c, Vector3 behind)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            b.Triangle(p0, p1, p2, c, n.Dot((p0 + p1 + p2) / 3f - behind) < 0f ? -n : n);
        }

        /// <summary>A battered block: half widths at the foot and the top, its front leaning from zf0 to zf1, its back upright at zb.</summary>
        internal static void Taper(MeshBuilder b, float x, float hw0, float hw1, float zf0, float zf1, float zb, float y0, float y1, Color col, Color? top = null)
        {
            Vector3[] a = { V(x - hw0, y0, zf0), V(x + hw0, y0, zf0), V(x + hw0, y0, zb), V(x - hw0, y0, zb) };
            Vector3[] c = { V(x - hw1, y1, zf1), V(x + hw1, y1, zf1), V(x + hw1, y1, zb), V(x - hw1, y1, zb) };
            var mid = V(x, (y0 + y1) * 0.5f, (zf0 + zb) * 0.5f);
            for (int i = 0; i < 4; i++) Quad(b, a[i], a[(i + 1) % 4], c[(i + 1) % 4], c[i], i != 2 ? col : col.Darkened(0.1f), mid);
            Quad(b, c[0], c[1], c[2], c[3], top ?? col, mid);
        }

        /// <summary>The outline of a round arch on two legs: from the foot on the -x side, over the top, to the foot on the +x side.</summary>
        static List<Vector2> Arch(float r, int n = 14)
        {
            var pts = new List<Vector2> { new(-r, 0f), new(-r, Spring * 0.5f), new(-r, Spring) };
            for (int k = 1; k < n; k++) pts.Add(new Vector2(-r * Mathf.Cos(Mathf.Pi * k / n), Spring + r * Mathf.Sin(Mathf.Pi * k / n)));
            pts.AddRange(new Vector2[] { new(r, Spring), new(r, Spring * 0.5f), new(r, 0f) });
            return pts;
        }

        static Vector3 At(Vector2 p, float z) => new(p.X, p.Y, z);

        /// <summary>The band between two arches: a ring's face (za == zb: it looks out along -z) or its soffit (ra == rb: it
        /// looks in under the arch).</summary>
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
                if (k <= 2 || k >= A.Count - 3) { O[k] = new Vector2(MathF.CopySign(hw, p.X), p.Y); continue; }
                float dx = p.X, dy = p.Y - Spring;
                float s = Mathf.Min(Mathf.Abs(dx) > 1e-6f ? hw / Mathf.Abs(dx) : 1e9f, dy > 1e-6f ? (h - Spring) / dy : 1e9f);
                O[k] = new Vector2(dx * s, Spring + dy * s);
            }
            var behind = V(0f, Spring, z + 50f);
            for (int k = 0; k + 1 < A.Count; k++)
            {
                var c = Shade(col, (H(77, k) - 0.5f) * 0.05f);
                Quad(b, At(A[k], z), At(A[k + 1], z), At(O[k + 1], z), At(O[k], z), c, behind);
                if (Mathf.Abs(O[k].Y - O[k + 1].Y) > 1e-4f && Mathf.Abs(O[k].X - O[k + 1].X) > 1e-4f)      // (round the corner of the rectangle)
                    Tri(b, At(O[k], z), At(O[k + 1], z), V(MathF.CopySign(hw, O[k].X + O[k + 1].X), h, z), c, behind);
            }
        }

        /// <summary>What one bumps into is being built: the same surfaces without their courses, and without what lies on them
        /// (windows, runes, cracks).</summary>
        [ThreadStatic] static bool solid;

        /// <summary>The faces of a part, for the collision.</summary>
        public static Vector3[] Solid(Action<MeshBuilder> shape)
        {
            // (the same on every graphics level)
            var b = MeshBuilder.Lent();
            b.Coarse = 1; b.Bevel = 0f;
            solid = true;
            try { shape(b); } finally { solid = false; }
            var faces = b.Faces();
            b.Release();
            return faces;
        }

        /// <summary>The courses and blocks are this much larger where shapes are plain.</summary>
        static readonly float Lay = GraphicsFeature.Started.PlainShapes ? 1.7f : 1f;

        /// <summary>A face of blocks: p0, p1 its foot, p2, p3 its top (p3 over p0), looking away from `behind`. Courses with their
        /// blocks set half over each other, no two of a tone, one here and there that has lost its face; a dark joint under
        /// each course.</summary>
        static void Wall(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color col, int seed, Vector3 behind, float course = 2.6f, float block = 4f)
        {
            if (solid)
            {
                // (one piece; in a few where its corners do not lie in a plane, as the courses do)
                var flat = (p2 - p0).Cross(p3 - p1).Normalized();
                int m = Mathf.Abs(flat.Dot(p1 - p0)) > 0.12f ? 4 : 1;
                Vector3 On(int i, int k) { float u = i / (float)m, v = k / (float)m; return (p0 + (p1 - p0) * u) * (1f - v) + (p3 + (p2 - p3) * u) * v; }
                for (int k = 0; k < m; k++) for (int i = 0; i < m; i++) Quad(b, On(i, k), On(i + 1, k), On(i + 1, k + 1), On(i, k + 1), col, behind);
                return;
            }
            course *= Lay; block *= Lay;
            float up = ((p3 - p0).Length() + (p2 - p1).Length()) * 0.5f, wide = ((p1 - p0).Length() + (p2 - p3).Length()) * 0.5f;
            int rows = Math.Max(1, Mathf.RoundToInt(up / course)), n = Math.Max(1, Mathf.RoundToInt(wide / block));
            Vector3 At(float u, float v) => (p0 + (p1 - p0) * u) * (1f - v) + (p3 + (p2 - p3) * u) * v;
            float j = rows > 1 ? Mathf.Min(0.09f, 0.14f / course) : 0f;
            for (int r = 0; r < rows; r++)
            {
                float v0 = r / (float)rows, v1 = (r + 1f) / rows;
                if (r > 0) { Quad(b, At(0f, v0), At(1f, v0), At(1f, v0 + j / rows), At(0f, v0 + j / rows), Joint, behind); v0 += j / rows; }
                float from = 0f;
                int odd = r % 2, k = 0;
                for (int i = 1 - odd; i <= n; i++, k++)
                {
                    float to = i == n ? 1f : (i + 0.5f * odd) / n;
                    var c = Shade(col, (H(seed + r * 57, k) - 0.5f) * 0.2f);
                    if (H(seed + r * 31, k + 400) < 0.05f) c = c.Darkened(0.24f);
                    Quad(b, At(from, v0), At(to, v0), At(to, v1), At(from, v1), c, behind);
                    from = to;
                }
            }
        }

        /// <summary>A block of masonry between two rings of four corners (its foot and its top, going round the same way).</summary>
        static void Hexa(MeshBuilder b, Vector3[] lo, Vector3[] hi, Color col, int seed = 0, float course = 2.6f, float block = 4f, Color? top = null, bool bottom = false)
        {
            var m = (lo[0] + lo[1] + lo[2] + lo[3] + hi[0] + hi[1] + hi[2] + hi[3]) / 8f;
            for (int i = 0; i < 4; i++) Wall(b, lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i], col, seed + i * 977, m, course, block);
            Quad(b, hi[0], hi[1], hi[2], hi[3], top ?? col.Lightened(0.08f), m);
            if (bottom) Quad(b, lo[0], lo[1], lo[2], lo[3], col.Darkened(0.25f), m);
        }

        /// <summary>The corners of a level rectangle (s = -1: mirrored in x).</summary>
        static Vector3[] Rect(R q, int s = 1) => new[] { V(s * q.X0, q.Y, q.Z0), V(s * q.X1, q.Y, q.Z0), V(s * q.X1, q.Y, q.Z1), V(s * q.X0, q.Y, q.Z1) };
        /// <summary>A rectangle from a to c across, measured outward on the side s.</summary>
        static R Span(float x, int s, float a, float c, float z0, float z1, float y) => (x + Mathf.Min(s * a, s * c), x + Mathf.Max(s * a, s * c), z0, z1, y);

        /// <summary>A block of masonry between two level rectangles.</summary>
        static void Frus(MeshBuilder b, R lo, R hi, Color col, int seed = 0, int s = 1, float course = 2.6f, float block = 4f, Color? top = null, bool bottom = false) =>
            Hexa(b, Rect(lo, s), Rect(hi, s), col, seed, course, block, top, bottom);

        /// <summary>The same with plain faces: mouldings, bands, small things. It stands a hair out of its rectangles on every side: a band
        /// often ends where the block it lies on does, and two faces in one plane flicker (MCP planes_check finds them).</summary>
        static void Plain(MeshBuilder b, R lo, R hi, Color col, int s = 1, Color? top = null, bool bottom = false)
        {
            if (!solid)
            {
                float e = Mathf.Clamp(0.01f * Mathf.Max(lo.X1 - lo.X0, Mathf.Max(lo.Z1 - lo.Z0, hi.Y - lo.Y)), 0.002f, 0.03f);
                lo = (lo.X0 - e, lo.X1 + e, lo.Z0 - e, lo.Z1 + e, lo.Y); hi = (hi.X0 - e, hi.X1 + e, hi.Z0 - e, hi.Z1 + e, hi.Y);
            }
            Vector3[] a = Rect(lo, s), c = Rect(hi, s);
            var m = (a[0] + a[2] + c[0] + c[2]) * 0.25f;
            for (int i = 0; i < 4; i++) Quad(b, a[i], a[(i + 1) % 4], c[(i + 1) % 4], c[i], i != 2 ? col : col.Darkened(0.1f), m);
            Quad(b, c[0], c[1], c[2], c[3], top ?? col.Lightened(0.08f), m);
            if (bottom) Quad(b, a[0], a[1], a[2], a[3], col.Darkened(0.25f), m);
        }

        /// <summary>A section of a limb: its middle, half its width and its height.</summary>
        readonly record struct Sec(Vector3 At, float W, float H);

        /// <summary>A limb of eight faces along sections, its width along x: a block to a face, a dark joint between two sections.</summary>
        static void Tube(MeshBuilder b, Sec[] secs, Color col, int seed)
        {
            const int sides = 8;
            float w = 1f / Mathf.Cos(Mathf.Pi / sides);
            var ring = new Vector3[secs.Length][];
            for (int i = 0; i < secs.Length; i++)
            {
                ring[i] = new Vector3[sides];
                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.Tau * (j + 0.5f) / sides;
                    ring[i][j] = secs[i].At + V(secs[i].W * w * Mathf.Cos(a), secs[i].H * w * Mathf.Sin(a), 0f);
                }
            }
            for (int i = 0; i + 1 < ring.Length; i++)
                for (int j = 0; j < sides; j++)
                {
                    int j1 = (j + 1) % sides;
                    Vector3 a0 = ring[i][j], a1 = ring[i][j1], b0 = ring[i + 1][j], b1 = ring[i + 1][j1], m = (secs[i].At + secs[i + 1].At) * 0.5f;
                    if (i > 0 && !solid)
                    {
                        Vector3 c0 = a0.Lerp(b0, 0.05f), c1 = a1.Lerp(b1, 0.05f);
                        Quad(b, a0, a1, c1, c0, Joint, m);
                        (a0, a1) = (c0, c1);
                    }
                    Quad(b, a0, a1, b1, b0, Shade(col, (H(seed + i * 13, j) - 0.5f) * 0.18f), m);
                }
            foreach (int e in new[] { 0, ring.Length - 1 })
                for (int j = 0; j < sides; j++) Tri(b, secs[e].At, ring[e][j], ring[e][(j + 1) % sides], col, secs[e == 0 ? 1 : e - 1].At);
        }

        /// <summary>A lozenge standing out of a face that looks along -Z: its middle, half its width and height, how far out.</summary>
        static void Gem(MeshBuilder b, Vector3 c, float w, float h, float d, Color col)
        {
            Vector3[] q = { c + V(-w, 0f, 0f), c + V(0f, -h, 0f), c + V(w, 0f, 0f), c + V(0f, h, 0f) };
            float[] tone = { 0.1f, -0.12f, -0.04f, 0.16f };
            for (int i = 0; i < 4; i++) Tri(b, q[i], q[(i + 1) % 4], c + V(0f, 0f, -d), Shade(col, tone[i]), c + V(0f, 0f, 5f));
        }

        /// <summary>Parts on another material (what glows); body: there is something to bump into, not just light in a face.</summary>
        static void On(MeshBuilder b, Material m, Action draw, bool body = false)
        {
            if (solid && !body) return;
            b.Use(m);
            draw();
            b.Use(Mat.Toon);
        }

        /// <summary>Boxes on the material that glows after dark.</summary>
        static void Glow(MeshBuilder b, Vector3 at, Vector3 size) => On(b, Mat.NightGlow, () => b.Box(at, size, Lit));

        /// <summary>A tall window in a face that looks along -Z: its middle, a frame of stone, a pointed head, an iron bar. Three
        /// in ten are dark.</summary>
        static void Slit(MeshBuilder b, float x, float y, float z, float w, float h)
        {
            float f = 0.32f * w;
            if (solid)
            {
                b.Box(V(x, y + 0.2f * w, z - 0.15f), V(w + 2f * f, h + 2f * f + 0.4f * w, 0.4f), RockD); b.Box(V(x, y - h / 2f - f, z - 0.3f), V(w + 3f * f, 0.7f * f + 0.1f, 0.7f), RockL);
                return;
            }
            var at = b.Xf * V(x, y, z);
            b.Box(V(x, y, z - 0.1f), V(w + 2f * f, h + 2f * f, 0.3f), RockD);
            if (H((int)(at.X * 7f + at.Z * 5f) & 0x7FFFFFF, (int)(y * 3f) & 0x7FFFFFF) >= 0.3f) Glow(b, V(x, y, z - 0.2f), V(w, h, 0.2f));
            else b.Box(V(x, y, z - 0.2f), V(w, h, 0.2f), Deep);
            // (its head stands out of the frame, and out of what is behind it: never in the frame's own plane)
            Tri(b, V(x - w / 2f - f, y + h / 2f + f * 0.9f, z - 0.28f), V(x + w / 2f + f, y + h / 2f + f * 0.9f, z - 0.28f), V(x, y + h / 2f + 0.55f * w + 2f * f, z - 0.28f), RockL, V(x, y, z + 5f));
            b.Box(V(x, y, z - 0.33f), V(0.13f * w, h, 0.08f), Palette.Iron);
            b.Box(V(x, y - h / 2f - f, z - 0.32f), V(w + 3f * f, 0.7f * f + 0.1f, 0.66f), RockL);
        }

        /// <summary>Battlements along a line on the ground plan at height y: square teeth, one lost here and there.</summary>
        static void Merlons(MeshBuilder b, float x0, float z0, float x1, float z1, float y, int seed, float w = 1.3f, float h = 1.7f, float d = 0.9f)
        {
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)), yaw = Mathf.RadToDeg(Mathf.Atan2(-(z1 - z0), x1 - x0));
            int n = Math.Max(1, Mathf.RoundToInt(len / (w * 1.75f)));
            for (int i = 0; i < n; i++)
            {
                if (H(seed, i) < 0.06f) continue;
                float t = (i + 0.5f) / n;
                using (b.PushXf(V(Mathf.Lerp(x0, x1, t), y, Mathf.Lerp(z0, z1, t)), yaw))
                    b.Box(V(0f, h / 2f - 0.05f, 0f), V(w, h * (0.9f + 0.15f * H(seed, i + 50)), d), Shade(RockL, (H(seed, i + 90) - 0.5f) * 0.16f), bottom: false);
            }
        }

        /// <summary>A row of steps under a ledge (its underside at y), over a face that looks along -Z.</summary>
        static void Corbels(MeshBuilder b, float x0, float x1, float y, float z, int seed, float w = 0.9f, float h = 1.3f, float d = 0.9f)
        {
            int n = Math.Max(1, Mathf.RoundToInt((x1 - x0) / (w * 2f)));
            for (int i = 0; i < n; i++)
            {
                float x = x0 + (x1 - x0) * (i + 0.5f) / n;
                // (its top is the ledge's underside, its back in the wall)
                Vector3[] lo = Rect((x - w / 2f, x + w / 2f, z - 0.1f, z + 0.3f, y - h)), hi = Rect((x - w / 2f, x + w / 2f, z - d, z + 0.3f, y));
                var c = Shade(Rock, (H(seed, i) - 0.5f) * 0.12f);
                foreach (int k in new[] { 0, 1, 3 }) Quad(b, lo[k], lo[(k + 1) % 4], hi[(k + 1) % 4], hi[k], c, (lo[0] + hi[2]) * 0.5f);
            }
        }

        /// <summary>A rune (of the standing stones: Runes) cut in a face that looks along -Z, light in it: its middle, half its
        /// height.</summary>
        static void RuneAt(MeshBuilder b, Vector3 c, float r, string id, float wide = 0.17f) => On(b, Mat.NightGlow, () =>
        {
            // (+x is on the left hand of whoever reads it)
            foreach (var s in Runes.All.Get(id).Strokes)
                for (int i = 2; i + 1 < s.Length; i += 2)
                    b.Beam(c + V(-s[i - 2], s[i - 1] - 2f, 0f) * (r / 2f), c + V(-s[i], s[i + 1] - 2f, 0f) * (r / 2f), wide * r, 0.16f, Lit);
        });

        /// <summary>A crack in a face (its four corners, foot first), from one point of it to another (0..1 across and up): it
        /// wanders, and runs out thin.</summary>
        static void Crack(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u0, float v0, float u1, float v1, int seed, Vector3 behind, float wide = 0.3f)
        {
            if (solid) return;
            var n = (p1 - p0).Cross(p3 - p0).Normalized();
            if (n.Dot((p0 + p2) * 0.5f - behind) < 0f) n = -n;
            Vector3 At(float u, float v) => (p0 + (p1 - p0) * u) * (1f - v) + (p3 + (p2 - p3) * u) * v + n * 0.05f;
            const int m = 7;
            Vector3 was = At(u0, v0), wl = was, wr = was;
            for (int i = 1; i <= m; i++)
            {
                float t = i / (float)m, k = i < m ? 0.16f : 0f;
                var p = At(Mathf.Lerp(u0, u1, t) + (H(seed, i) - 0.5f) * k, Mathf.Lerp(v0, v1, t) + (H(seed, i + 20) - 0.5f) * k * 0.6f);
                var side = (p - was).Cross(n).Normalized() * wide * (1f - t) * (0.6f + 0.8f * H(seed, i + 40));
                if (i == 1) { wl = was - side; wr = was + side; }
                Vector3 l = p - side, r = p + side;
                Quad(b, wl, wr, r, l, Deep, p - n * 5f);
                if (i is 3 or 5) Tri(b, l, r, p + (r - l).Normalized() * (i == 3 ? 1f : -1f) * wide * 5f + (p - was) * 0.6f, Deep, p - n * 5f);
                (was, wl, wr) = (p, l, r);
            }
        }

        /// <summary>A fire bowl on a stone foot, embers in it.</summary>
        static void Bowl(MeshBuilder b, Vector3 at, float s, int seed)
        {
            b.Turned(at, new Vector2[] { new(0.62f * s, 0f), new(0.55f * s, 0.3f * s), new(0.3f * s, 0.5f * s), new(0.28f * s, 1.1f * s) }, Ash, 8, 0.3f, seed);
            b.Turned(at, new Vector2[] { new(0.28f * s, 1.1f * s), new(0.5f * s, 1.35f * s) }, Ash, 8, 0.3f, seed);
            b.Turned(at, new Vector2[] { new(0.4f * s, 1.35f * s), new(0.95f * s, 1.75f * s), new(1.02f * s, 1.95f * s), new(0.86f * s, 1.95f * s), new(0.5f * s, 1.75f * s), new(0f, 1.7f * s) },
                Palette.Iron, 8, 0.3f, seed + 1, inside: V(0f, 1.3f * s, 0f));
            b.Use(Mat.Emissive);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Tau * i / 7f + H(seed, i), r = (i == 0 ? 0f : 0.42f) * s;
                b.Lump(at + V(Mathf.Cos(a) * r, 1.76f * s, Mathf.Sin(a) * r), V(0.2f, 0.09f, 0.18f) * s, Ember, seed + 40 + i, 0, 0.2f);
            }
            b.Use(Mat.Toon);
        }

        // ---------------------------------------------------------------- the gate

        /// <summary>The arch the gate stands in, in the wall behind his boots: rings of stone and of bronze stepping in to it.</summary>
        public static void GateArch(MeshBuilder b)
        {
            using (b.PushXf(Transform3D.Identity.Scaled(Vector3.One * GateScale)))
            {
                ArchWall(b, R0, 7f, 18.2f, 0f, RockD);
                ArchStrip(b, R0, 0f, R0, 0.85f, _ => AshD);
                ArchStrip(b, R0, 0.85f, R1, 0.85f, k => k % 2 == 1 ? AshL : Ash);
                ArchStrip(b, R1, 0.85f, R1, 1.7f, _ => AshD);
                ArchStrip(b, R1, 1.7f, R2, 1.7f, k => k % 2 == 1 ? Bronze : BronzeD);
                ArchStrip(b, R2, 1.7f, R2, GateZ + 0.1f, _ => Deep);
            }
            for (int i = 0; i < 6; i++) Gem(b, V((i - 2.5f) * 3.1f, i is 2 or 3 ? 24f : 23.4f, 0f), 0.8f, 0.8f, 0.4f, Bronze);
        }

        /// <summary>The gate, shut: two bronze leaves, the lock's wheel over the seam with its bolts run home, a medallion over it.</summary>
        public static void Gate(MeshBuilder b)
        {
            GateHead(b);
            foreach (int s in Sides) { GateLeaf(b, s); GateWheel(b, s); }
        }

        const float LeafTop = Spring - 0.35f, WheelUp = 5.4f;
        /// <summary>How high the lock's wheel sits, how far a leaf slides into the wall to open the gate.</summary>
        public const float WheelY = WheelUp * GateScale, LeafAway = R2 * GateScale + 0.1f;
        /// <summary>A leaf as a box one bumps into: its height, its front and its back.</summary>
        public const float LeafHigh = LeafTop * GateScale, LeafFront = DoorZ - 0.5f, LeafBack = DoorZ + 0.62f;

        /// <summary>What of the gate stays: the field under the arch with its medallion, the lintel over the leaves.</summary>
        public static void GateHead(MeshBuilder b)
        {
            using var large = b.PushXf(Transform3D.Identity.Scaled(Vector3.One * GateScale));
            const float z = GateZ, top = LeafTop;
            var pts = Arch(R2);
            Vector3 heart = V(0f, Spring + 1.5f, z), behind = V(0f, Spring, z + 9f);
            Vector3 was = V(-R2, top, z);
            for (int k = 2; k + 2 < pts.Count; k++) { var p = At(pts[k], z); Tri(b, heart, was, p, Bronze, behind); was = p; }
            Tri(b, heart, was, V(R2, top, z), Bronze, behind);
            Tri(b, heart, V(-R2, top, z), V(R2, top, z), Bronze, behind);
            b.Box(V(0f, top + 0.2f, z - 0.05f), V(2f * R2 + 0.03f, 0.55f, 0.6f), BronzeL);               // the lintel over the leaves
            // the medallion under the arch: rings, rays, a hammer upright in the middle
            const float my = Spring + 1.95f, mr = 1.95f;
            b.Cylinder(V(0f, my, z - 0.02f), V(0f, my, z - 0.4f), mr, mr, BronzeL, 20, smooth: false);
            b.Cylinder(V(0f, my, z - 0.36f), V(0f, my, z - 0.46f), mr * 0.82f, mr * 0.82f, BronzeD, 20, smooth: false);
            for (int k = 0; k < 16; k++)
            {
                float a = Mathf.Tau * (k + 0.5f) / 16f, c = Mathf.Cos(a) * mr, s = Mathf.Sin(a) * mr;
                b.Beam(V(c * 0.5f, my + s * 0.5f, z - 0.46f), V(c * 0.8f, my + s * 0.8f, z - 0.46f), 0.1f, 0.1f, Gold);
            }
            b.Cylinder(V(0f, my, z - 0.42f), V(0f, my, z - 0.54f), mr * 0.48f, mr * 0.48f, Bronze, 12, smooth: false);
            b.Box(V(0f, my - 0.1f, z - 0.6f), V(0.18f, 1.2f, 0.16f), Gold);
            b.Box(V(0f, my + 0.42f, z - 0.62f), V(0.95f, 0.42f, 0.24f), Gold);
        }

        /// <summary>One of its leaves (s: its side), with its half of the bolts. It slides away into the wall.</summary>
        public static void GateLeaf(MeshBuilder b, int s)
        {
            using var large = b.PushXf(Transform3D.Identity.Scaled(Vector3.One * GateScale));
            const float z = GateZ, top = LeafTop, back = GateZ + 0.36f;
            float cx = s * R2 / 2f;
            var mid = V(cx, top / 2f, (z + back) / 2f);
            Quad(b, V(0f, 0f, z), V(s * R2, 0f, z), V(s * R2, top, z), V(0f, top, z), Bronze, mid);
            Quad(b, V(0f, 0f, back), V(s * R2, 0f, back), V(s * R2, top, back), V(0f, top, back), Bronze, mid);
            Quad(b, V(0f, 0f, z), V(0f, 0f, back), V(0f, top, back), V(0f, top, z), BronzeD, mid);
            b.Box(V(s * 0.037f, top / 2f, z - 0.02f), V(0.066f, top, 0.12f), Deep);                      // the seam
            b.Box(V(s * (R2 - 0.2f), top / 2f, z - 0.1f), V(0.4f, top, 0.3f), BronzeD);
            b.Box(V(s * 0.28f, top / 2f, z - 0.1f), V(0.36f, top, 0.3f), BronzeD);
            foreach (var (y, h) in new[] { (0.35f, 0.7f), (3.25f, 0.42f), (7.5f, 0.42f), (top - 0.2f, 0.4f) })
            {
                b.Box(V(cx, y, z - 0.12f), V(R2 - 0.11f, h, 0.32f), BronzeD);
                b.Box(V(cx, y, back + 0.04f), V(R2 - 0.1f, h, 0.16f), BronzeD);
                for (int i = 0; i < 5; i++) b.Cylinder(V(s * (0.55f + i * 0.86f), y, z - 0.26f), V(s * (0.55f + i * 0.86f), y, z - 0.38f), 0.12f, 0.05f, Gold, 6);
            }
            // a panel between the straps: a lozenge, and two runes whose strokes glow after dark
            foreach (var (y0, y1) in new[] { (0.7f, 3.04f), (7.71f, top - 0.4f) })
            {
                float m = (y0 + y1) / 2f, h = (y1 - y0) / 2f - 0.25f;
                foreach (int f in Sides)
                {
                    float zf = f > 0 ? z - 0.06f : back + 0.02f, zp = f > 0 ? z - 0.3f : back + 0.2f;
                    Vector3[] q = { V(cx - 1.5f, m, zf), V(cx, m - h, zf), V(cx + 1.5f, m, zf), V(cx, m + h, zf) };
                    for (int i = 0; i < 4; i++) Tri(b, q[i], q[(i + 1) % 4], V(cx, m, zp), Shade(BronzeL, -0.06f * (i % 3)), V(cx, m, f > 0 ? z + 3f : z - 3f));
                }
            }
            b.Use(Mat.NightGlow);
            foreach (float sx in new[] { -0.95f, 0.95f })
            {
                float x = cx + s * 0.35f + sx * 0.75f;
                b.Box(V(x, 5.4f, z - 0.05f), V(0.12f, 2.9f, 0.08f), Lit);
                b.Beam(V(x, 6.2f, z - 0.05f), V(x - 0.5f, 5.7f, z - 0.05f), 0.12f, 0.08f, Lit);
                b.Beam(V(x, 5.1f, z - 0.05f), V(x + 0.5f, 4.6f, z - 0.05f), 0.12f, 0.08f, Lit);
            }
            b.Use(Mat.Toon);
            // a ring to knock with, at the height of those who do
            b.Cylinder(V(s * 0.28f, 1.5f, z - 0.24f), V(s * 0.28f, 1.5f, z - 0.4f), 0.17f, 0.13f, Gold, 8);
            var ring = new List<Vector3>();
            for (int j = 0; j <= 10; j++) ring.Add(V(s * 0.28f + 0.2f * Mathf.Sin(Mathf.Tau * j / 10f), 1.28f - 0.2f * Mathf.Cos(Mathf.Tau * j / 10f), z - 0.4f));
            b.Tube(ring, 0.035f, Gold, 5, false);
            // the bolts, run out into the frame
            foreach (float dy in new[] { -0.62f, 0.62f })
            {
                b.Box(V(s * 2.7f, WheelUp + dy, z - 0.36f), V(3.8f, 0.3f, 0.26f), Palette.Iron);
                b.Box(V(s * (R2 - 0.15f), WheelUp + dy, z - 0.36f), V(0.53f, 0.62f, 0.5f), BronzeL);
            }
        }

        /// <summary>A leaf's half of the lock's wheel, which turns before the leaves part.</summary>
        public static void GateWheel(MeshBuilder b, int s)
        {
            using var large = b.PushXf(Transform3D.Identity.Scaled(Vector3.One * GateScale));
            const float z = GateZ, ly = WheelUp;
            // (cut: how far short of the seam it ends, each a hair more than the one it lies on)
            void Half(float z0, float z1, float r0, float r1, Color c, int seg, float cut)
            {
                var mid = V(s * r0 * 0.4f, ly, z0);
                Vector3 P(int k, float r, float at) { float a = Mathf.Pi * (k / (float)seg - 0.5f); return V(s * Mathf.Cos(a) * r, ly + Mathf.Sin(a) * r, at); }
                for (int k = 0; k < seg; k++)
                {
                    Quad(b, P(k, r0, z0), P(k + 1, r0, z0), P(k + 1, r1, z1), P(k, r1, z1), c, mid);
                    Tri(b, V(0f, ly, z1), P(k, r1, z1), P(k + 1, r1, z1), c, V(0f, ly, z1 + 9f));
                }
                Quad(b, V(s * cut, ly - r0, z0), V(s * cut, ly + r0, z0), V(s * cut, ly + r1, z1), V(s * cut, ly - r1, z1), c.Darkened(0.2f), mid);
            }
            Half(z - 0.1f, z - 0.55f, 1.45f, 1.45f, BronzeD, 8, 0f);
            Half(z - 0.5f, z - 0.68f, 1.2f, 1.1f, BronzeL, 8, 0.004f);
            Half(z - 0.66f, z - 0.77f, 0.5f, 0.42f, Gold, 4, 0.008f);
            for (int k = 0; k < 12; k++) { float a = Mathf.Tau * (k + 0.5f) / 12f; if (Mathf.Cos(a) * s > 0f) b.Box(V(Mathf.Cos(a) * 1.52f, ly + Mathf.Sin(a) * 1.52f, z - 0.33f), V(0.34f, 0.34f, 0.4f), BronzeD); }
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.Tau * k / 6f, c = Mathf.Cos(a), q = Mathf.Sin(a);
                if (c * s > 0f) b.Beam(V(c * 0.5f, ly + q * 0.5f, z - 0.7f), V(c * 1.08f, ly + q * 1.08f, z - 0.7f), 0.16f, 0.12f, BronzeD);
            }
        }

        /// <summary>The corners of what one bumps into of that half.</summary>
        public static IEnumerable<Vector3> WheelHull(int s)
        {
            foreach (var (r, z) in new[] { (1.6f, GateZ), (1.6f, GateZ - 0.55f), (1.1f, GateZ - 0.68f), (0.45f, GateZ - 0.8f) })
                for (int k = 0; k <= 8; k++)
                {
                    float a = Mathf.Pi * (k / 8f - 0.5f);
                    yield return V(s * Mathf.Cos(a) * r, WheelUp + Mathf.Sin(a) * r, z) * GateScale;
                }
        }

        // ---------------------------------------------------------------- the court, the causeway, the way up

        /// <summary>How high the court's paving lies over the ground (what one walks on).</summary>
        public const float Paving = 0.06f;
        /// <summary>The court's fire bowls: where they stand, how big.</summary>
        public static readonly (Vector3 At, float Size)[] Bowls = { (new(-14.6f, 0f, -23.6f), 2.1f), (new(14.6f, 0f, -23.6f), 2.1f) };
        /// <summary>Where a bowl's fire burns over its foot, per metre of its size.</summary>
        public const float FireUp = 1.74f;
        /// <summary>The walls along the court's edge over the gorge, either side of the causeway (from, to, across).</summary>
        public const float EdgeFrom = 7.6f, EdgeTo = 18.6f;
        static readonly string[] Ring = { "hearth", "rock", "peak", "ridge", "hollow", "rime", "path", "root" };

        /// <summary>Flagstones between the arms of the throne, a ring of runes laid in them, the walls along the court's edge, its
        /// fire bowls.</summary>
        public static void Court(MeshBuilder b)
        {
            for (int j = 0; j < 12; j++)
            {
                float z = -1.6f - j * 2.4f;
                int n = j % 2 == 1 ? 15 : 16;
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) / 2f) * 2.56f;
                    int k = j * 20 + i;
                    if (Mathf.Abs(x) > 8.4f && z > -14.6f) continue;                   // (under his boots)
                    var c = H(7, k) < 0.08f ? SnowShade : Shade(Ash.Lerp(AshL, H(8, k) * 0.5f), (H(9, k) - 0.5f) * 0.14f);
                    float r = Mathf.Sqrt(x * x + (z + 19.5f) * (z + 19.5f));
                    if (r is > 5.2f and < 7.6f) c = BronzeD.Lerp(Ash, 0.45f);
                    float h = 0.12f + 0.015f * H(6, k);
                    b.Box(V(x, Paving - h * 0.5f, z), V(2.44f, h, 2.28f), c, bottom: false);
                }
            }
            // (right up to the gate, in under the arch)
            b.Box(V(0f, Paving - 0.06f, 1.7f), V(2f * ArchHalf - 0.1f, 0.12f, 4.3f), Ash, bottom: false);
            for (int i = 0; i < 8; i++)
            {
                // (laid down: read from the middle of the ring)
                float a = Mathf.Tau * (i + 0.5f) / 8f;
                using (b.PushXf(V(Mathf.Cos(a) * 6.4f, Paving + 0.02f, -19.5f + Mathf.Sin(a) * 6.4f), -Mathf.RadToDeg(a) - 90f))
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), Vector3.Zero))) RuneAt(b, Vector3.Zero, 0.95f, Ring[i], 0.18f);
            }
            for (int i = 0; i < Bowls.Length; i++) Bowl(b, Bowls[i].At, Bowls[i].Size, 31 + i * 5);
            CourtEdge(b);
        }

        /// <summary>The walls along the court's edge (for the collision its fire bowls too: the paving under them is a box).</summary>
        public static void CourtEdge(MeshBuilder b)
        {
            for (int i = 0; i < Bowls.Length && solid; i++) Bowl(b, Bowls[i].At, Bowls[i].Size, 31 + i * 5);
            foreach (int s in Sides) Frus(b, (EdgeFrom, EdgeTo, -31f, -29.2f, -2f), (EdgeFrom, EdgeTo, -30.6f, -29.3f, 1.05f), Rock, 402 + s, s, 1.2f, 2.4f, RockL);
        }

        /// <summary>The causeway: a deck of slabs, parapets, walls with blind arches down into the gorge.</summary>
        public static void Causeway(MeshBuilder b, HoldPlan plan)
        {
            const float z0 = HoldPlan.CauseFrom, z1 = HoldPlan.CauseTo, half = HoldPlan.CauseHalf, deck = half - 1.5f;
            const int n = 27, bays = HoldPlan.CauseBays;
            // (three rows of slabs more run down into the ground at its foot)
            for (int i = 0; i < n + 3 && !solid; i++)
            {
                float Out(float k) => k <= n ? Mathf.Lerp(z0, z1, k / n) : z1 - plan.Ramp * (k - n) / 3f;
                float za = Out(i), zb = Out(i + 1f), ya = plan.Way(za) + 0.1f, yb = plan.Way(zb) + 0.16f;
                int m = i % 2 == 1 ? 6 : 5;
                for (int j = 0; j < m; j++)
                {
                    float x0 = -deck + 2f * deck * j / m + 0.05f, x1 = -deck + 2f * deck * (j + 1) / m - 0.05f;
                    var c = H(410, i * 8 + j) < 0.07f ? SnowShade : Shade(Ash.Lerp(AshL, H(411, i * 8 + j) * 0.5f), (H(412, i * 8 + j) - 0.5f) * 0.14f);
                    var under = V((x0 + x1) / 2f, ya - 5f, za);
                    Quad(b, V(x0, ya, za - 0.06f), V(x1, ya, za - 0.06f), V(x1, yb, zb), V(x0, yb, zb), c, under);
                    Quad(b, V(x0, yb, zb), V(x1, yb, zb), V(x1, yb - 0.3f, zb), V(x0, yb - 0.3f, zb), c.Darkened(0.15f), under + Vector3.Up * 5f);
                }
            }
            // (what is under those)
            float foot = plan.Way(z1) + (solid ? 0.13f : 0f), end = plan.Way(z1 - plan.Ramp) + (solid ? 0.13f : 0f);
            // (it ends short of the last slab's face)
            float last = z1 - plan.Ramp + (solid ? 0f : 0.04f);
            Hexa(b, new[] { V(-deck, end - 2f, z1), V(deck, end - 2f, z1), V(deck, end - 2f, last), V(-deck, end - 2f, last) }, new[] { V(-deck, foot, z1), V(deck, foot, z1), V(deck, end, last), V(-deck, end, last) }, Rock, 428);
            foreach (int s in Sides)
                for (int i = 0; i < bays; i++)
                {
                    float za = Mathf.Lerp(z0, z1, i / (float)bays), zb = Mathf.Lerp(z0, z1, (i + 1f) / bays), ya = plan.Way(za), yb = plan.Way(zb), fa = plan.CauseFoot(s, i), fb = plan.CauseFoot(s, i + 1);
                    float Out(float y, float f) => half + 0.07f * (y - f);
                    Vector3 p0 = V(s * Out(ya, fa), fa, za), p1 = V(s * Out(yb, fb), fb, zb), p2 = V(s * half, yb + 0.1f, zb), p3 = V(s * half, ya + 0.1f, za), inside = V(0f, (ya + fa) / 2f, (za + zb) / 2f);
                    Wall(b, p0, p1, p2, p3, Rock, 420 + i + s, inside, 2.2f, 3.4f);
                    if (solid) Hexa(b, new[] { V(0f, ya - 1f, za), V(s * half, ya - 1f, za), V(s * half, yb - 1f, zb), V(0f, yb - 1f, zb) }, new[] { V(0f, ya + 0.13f, za), V(s * half, ya + 0.13f, za), V(s * half, yb + 0.13f, zb), V(0f, yb + 0.13f, zb) }, Rock);
                    // (what one sees between the slabs)
                    else Quad(b, V(0f, ya + 0.02f, za), V(s * deck, ya + 0.02f, za), V(s * deck, yb + 0.02f, zb), V(0f, yb + 0.02f, zb), Joint, V(0f, ya - 6f, za));
                    // a blind arch in the bay, where it is tall enough
                    if (Mathf.Min(ya - fa, yb - fb) > 5f) BlindArch(b, p0, p1, p2, p3, inside);
                    Hexa(b, new[] { V(s * deck, ya - 0.3f, za), V(s * half, ya - 0.3f, za), V(s * half, yb - 0.3f, zb), V(s * deck, yb - 0.3f, zb) },
                        new[] { V(s * deck, ya + HoldPlan.Parapet, za), V(s * half, ya + HoldPlan.Parapet, za), V(s * half, yb + HoldPlan.Parapet, zb), V(s * deck, yb + HoldPlan.Parapet, zb) }, Rock, 430 + i, 9f, 2.6f, RockL);
                }
        }

        /// <summary>The wardens either side of the causeway, on their piers.</summary>
        public static void Wardens(MeshBuilder b, HoldPlan plan)
        {
            for (int i = 0; i < plan.Wardens.Count; i++)
            {
                var w = plan.Wardens[i];
                int s = w.X < 0f ? -1 : 1;
                Frus(b, (7.6f, 14.9f, w.Z - 3.6f, w.Z + 3.6f, w.Foot), (7.9f, 13.4f, w.Z - 2.7f, w.Z + 2.7f, w.Y - 0.8f), Rock, 440 + i, s, 2.2f, 2.8f);
                Plain(b, (7.5f, 13.8f, w.Z - 3.1f, w.Z + 3.1f, w.Y - 0.8f), (7.5f, 13.8f, w.Z - 3.1f, w.Z + 3.1f, w.Y), RockL, s, bottom: true);
                using (b.PushXf(V(w.X, w.Y, w.Z), s * 34f)) Warden(b, 450 + i);
            }
        }

        /// <summary>A round arch, walled up, in a face (its corners, foot first): a dark field in a ring of stones.</summary>
        static void BlindArch(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 behind)
        {
            if (solid) return;
            var n = (p1 - p0).Cross(p3 - p0).Normalized();
            if (n.Dot((p0 + p2) * 0.5f - behind) < 0f) n = -n;
            float wide = (p1 - p0).Length(), low = Mathf.Max(p0.Y, p1.Y), top = Mathf.Min(p2.Y, p3.Y) - 1.3f, r = Mathf.Min(wide * 0.36f, (top - low) * 0.55f), spring = top - r;
            if (spring < low) return;
            // (across along the face, up upright in it)
            Vector3 P(float x, float y, float o) { float u = 0.5f + x / wide, v = (y - Mathf.Lerp(p0.Y, p1.Y, u)) / (Mathf.Lerp(p3.Y, p2.Y, u) - Mathf.Lerp(p0.Y, p1.Y, u)); return (p0 + (p1 - p0) * u) * (1f - v) + (p3 + (p2 - p3) * u) * v + n * o; }
            var pts = new List<Vector2> { new(-1f, low) };
            for (int k = 0; k <= 10; k++) pts.Add(new Vector2(-Mathf.Cos(Mathf.Pi * k / 10f), spring + r * Mathf.Sin(Mathf.Pi * k / 10f)));
            pts.Add(new Vector2(1f, low));
            for (int k = 0; k + 1 < pts.Count; k++)
            {
                Vector2 a = pts[k], c = pts[k + 1];
                Tri(b, P(0f, (low + spring) / 2f, 0.06f), P(a.X * r, a.Y, 0.06f), P(c.X * r, c.Y, 0.06f), Deep, behind);
                Vector2 Big(Vector2 q) => new(q.X * (r + 0.8f), q.Y > spring ? spring + (q.Y - spring) * (r + 0.8f) / r : q.Y);
                Quad(b, P(a.X * r, a.Y, 0.3f), P(c.X * r, c.Y, 0.3f), P(Big(c).X, Big(c).Y, 0.3f), P(Big(a).X, Big(a).Y, 0.3f), k % 2 == 1 ? RockL : Rock.Lightened(0.05f), behind);
            }
            Tri(b, P(0f, (low + spring) / 2f, 0.06f), P(-r, low, 0.06f), P(r, low, 0.06f), Deep, behind);
        }

        /// <summary>A lantern post: a squat stone pillar with a lamp in its head.</summary>
        static void Post(MeshBuilder b, int seed)
        {
            b.Box(V(0f, 0.1f, 0f), V(0.95f, 0.8f, 0.95f), AshD);
            Taper(b, 0f, 0.34f, 0.27f, -0.34f, -0.27f, 0.3f, 0.4f, 2.1f, Ash);
            b.Box(V(0f, 2.2f, 0f), V(0.85f, 0.22f, 0.85f), AshL);
            Glow(b, V(0f, 2.58f, 0f), V(0.46f, 0.56f, 0.46f));
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 }) b.Box(V(sx * 0.3f, 2.58f, sz * 0.3f), V(0.12f, 0.56f, 0.12f), Ash);
            b.Box(V(0f, 2.94f, 0f), V(0.92f, 0.18f, 0.92f), AshL);
            b.Turned(V(0f, 3.02f, 0f), new Vector2[] { new(0.5f, 0f), new(0f, 0.45f) }, Snow, 4, 0.1f, seed);
        }

        /// <summary>How tall a lantern post is, and how high its lamp hangs.</summary>
        public const float PostH = 3.1f, LampY = 2.6f;

        /// <summary>The lantern posts and the flagstones of the way up to the causeway.</summary>
        public static void Way(MeshBuilder b, HoldPlan plan)
        {
            for (int i = 0; i < plan.Posts.Count; i++)
            {
                var p = plan.Posts[i];
                using (b.PushXf(V(p.X, p.Y, p.Z))) Post(b, i);
            }
            for (int i = 0; i < plan.Slabs.Count; i++)
            {
                var s = plan.Slabs[i];
                const float up = 0.06f;
                Vector3[] q = { V(s.X - s.HalfW, s.H00 + up, s.Z - s.HalfD), V(s.X + s.HalfW, s.H10 + up, s.Z - s.HalfD), V(s.X + s.HalfW, s.H11 + up, s.Z + s.HalfD), V(s.X - s.HalfW, s.H01 + up, s.Z + s.HalfD) };
                var c = Shade(Ash.Lerp(AshL, H(81, i) * 0.6f), (H(82, i) - 0.5f) * 0.14f);
                var mid = (q[0] + q[1] + q[2] + q[3]) * 0.25f + Vector3.Down * 0.1f;
                Quad(b, q[0], q[1], q[2], q[3], c, mid);
                for (int k = 0; k < 4; k++) Quad(b, q[k], q[(k + 1) % 4], q[(k + 1) % 4] + Vector3.Down * 0.22f, q[k] + Vector3.Down * 0.22f, c.Darkened(0.12f), mid);
            }
        }

        public static Mesh Make(Action<MeshBuilder> shape)
        {
            var b = Stone();
            shape(b);
            return b.ToMesh();
        }
    }
}
