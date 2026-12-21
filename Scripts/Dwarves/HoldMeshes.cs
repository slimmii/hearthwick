// Emberhold's shapes (sketched in tools/blender_sketch/dwarfhold.py, which this mirrors part for part): the gatehouse let
// into the cliff (a great round arch in stepped rings, pilasters and lit slits beside it, a frieze of chevrons, an attic with
// an anvil and its flame carved in it), its bronze gate, shut, the paved court with its fire bowls and two stone dwarves on
// guard, the lantern posts and flagstones of the way up, and the round towers in the crags. All in the hold's own frame
// (DwarfHold): the front looks along -Z, heights over the court, metres. Windows, lamps and the gate's runes are on the
// material that glows after dark; the flames are the campfire's (DwarfHoldFeature puts them in the bowls).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Dwarves.Model;

namespace Hearthwick.Dwarves
{
    public static class HoldMeshes
    {
        // the dressed stone, its recesses, its mouldings, the dark of niches and joints
        static readonly Color Ash = Palette.Hex("#8a7d75"), AshD = Palette.Hex("#6c605b"), AshL = Palette.Hex("#a5978b"), Deep = Palette.Hex("#463e3c");
        static readonly Color Bronze = Palette.Hex("#7b5a3a"), BronzeD = Palette.Hex("#57402c"), BronzeL = Palette.Hex("#a67c48"), Gold = Palette.Hex("#dba94a");
        static readonly Color Snow = Palette.Hex("#f2f6fa"), SnowShade = Palette.Hex("#d6e2ee"), Lit = Palette.Hex("#ffab4e"), Ember = Palette.Hex("#ff7a2a");

        // the arch: where it springs, its rings' radii (R2: the gate itself); the gate's plane, in from the front; the
        // front's half width and its height to the cornice's foot
        public const float Spring = 10.6f, R0 = 6.3f, R1 = 5.4f, R2 = 4.6f, DoorZ = 2.5f, HalfW = 13f, BodyH = 21.5f;

        /// <summary>The fire bowls: the court's two and those on the attic's shoulders; where they stand, how big.</summary>
        public static readonly (Vector3 At, float Size)[] Bowls = { (new(-8f, 0f, -4.2f), 1.7f), (new(8f, 0f, -4.2f), 1.7f), (new(-10.4f, 26.5f, 1.9f), 1.25f), (new(10.4f, 26.5f, 1.9f), 1.25f) };
        /// <summary>Where a bowl's fire burns over its foot, per metre of its size.</summary>
        public const float FireUp = 1.74f;
        /// <summary>Where the two stone dwarves stand.</summary>
        public const float GuardX = 11.6f, GuardZ = -19f;

        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);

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

        /// <summary>Snow lying on a ledge, its front edge hanging over in drifts.</summary>
        static void SnowOn(MeshBuilder b, float x0, float x1, float y, float z0, float z1, int seed, float t = 0.35f)
        {
            int n = Math.Max(2, (int)((x1 - x0) / 1.6f));
            float Z(int i) => z0 - 0.12f - 0.2f * H(seed, i);
            float D(int i) => 0.1f + 0.35f * H(seed, 50 + i);
            float T(int i) => t * (0.6f + 0.7f * H(seed, 90 + i));
            var under = V((x0 + x1) * 0.5f, y - 20f, (z0 + z1) * 0.5f + 20f);
            for (int i = 0; i < n; i++)
            {
                float xa = x0 + (x1 - x0) * i / n, xb = x0 + (x1 - x0) * (i + 1) / n;
                Vector3 a0 = V(xa, y + T(i), z0 + 0.25f), a1 = V(xb, y + T(i + 1), z0 + 0.25f);
                Vector3 f0 = V(xa, y + 0.02f, Z(i)), f1 = V(xb, y + 0.02f, Z(i + 1));
                Vector3 d0 = V(xa, y - D(i), Z(i) + 0.1f), d1 = V(xb, y - D(i + 1), Z(i + 1) + 0.1f);
                Quad(b, a0, a1, V(xb, y + T(i + 1) + 0.1f, z1), V(xa, y + T(i) + 0.1f, z1), Snow, under);
                Quad(b, f0, f1, a1, a0, Snow, under);
                Quad(b, d0, d1, f1, f0, SnowShade, under);
            }
        }

        /// <summary>Boxes on the material that glows after dark.</summary>
        static void Glow(MeshBuilder b, Vector3 at, Vector3 size)
        {
            b.Use(Mat.NightGlow);
            b.Box(at, size, Lit);
            b.Use(Mat.Toon);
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

        // ---------------------------------------------------------------- the gatehouse

        /// <summary>The gatehouse, without its gate.</summary>
        public static void House(MeshBuilder b)
        {
            // the wall: piers either side of the arch, the wall round it, the arch's rings stepping in to the gate
            foreach (int s in new[] { -1, 1 })
            {
                Taper(b, s * (HalfW + 7.4f) / 2f, (HalfW - 7.4f) / 2f + 0.1f, (HalfW - 7.4f) / 2f, 0f, 0f, 15f, -3f, BodyH, Ash);
                Taper(b, s * (HalfW + 7.2f) / 2f, (HalfW - 7.2f) / 2f + 0.7f, (HalfW - 7.2f) / 2f + 0.6f, -1.5f, -1.3f, 14f, -3f, 1.5f, AshD, AshL);     // the plinth
            }
            ArchWall(b, R0, 7.5f, BodyH, 0f, Ash);
            ArchStrip(b, R0, 0f, R0, 0.85f, _ => AshD);
            ArchStrip(b, R0, 0.85f, R1, 0.85f, k => k % 2 == 1 ? AshL : Ash);
            ArchStrip(b, R1, 0.85f, R1, 1.7f, _ => AshD);
            ArchStrip(b, R1, 1.7f, R2, 1.7f, k => k % 2 == 1 ? Ash : AshL);
            ArchStrip(b, R2, 1.7f, R2, DoorZ + 0.1f, _ => Deep);
            // an outer band of stones round the arch, every other one proud of the wall; a keystone with a face
            List<Vector2> A = Arch(R0 + 0.05f), B = Arch(R0 + 0.95f);
            for (int k = 2; k < A.Count - 3; k++)
            {
                float p = k % 2 == 0 ? 0.34f : 0.2f;
                Vector3[] q = { At(A[k], -p), At(A[k + 1], -p), At(B[k + 1], -p), At(B[k], -p) };
                var c = k % 2 == 0 ? AshL : Ash;
                var mid = (q[0] + q[1] + q[2] + q[3]) * 0.25f + Vector3.Back * p * 0.5f;
                Quad(b, q[0], q[1], q[2], q[3], c, mid);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 e0 = q[i], e1 = q[(i + 1) % 4];
                    Quad(b, e0, e1, e1 with { Z = 0.02f }, e0 with { Z = 0.02f }, c.Darkened(0.12f), mid);
                }
            }
            float ky = Spring + R0;
            Taper(b, 0f, 0.62f, 1f, -0.75f, -0.95f, 0.2f, ky - 0.35f, ky + 1.75f, AshL);
            foreach (int s in new[] { -1, 1 }) b.Box(V(s * 0.34f, ky + 1f, -0.95f), V(0.22f, 0.16f, 0.1f), Deep);
            b.Box(V(0f, ky + 1.25f, -1f), V(1.3f, 0.2f, 0.2f), Ash);
            b.Box(V(0f, ky + 0.8f, -1.02f), V(0.26f, 0.5f, 0.26f), Ash);
            Tri(b, V(-0.6f, ky + 0.5f, -1f), V(0.6f, ky + 0.5f, -1f), V(0f, ky - 0.6f, -0.9f), Ash, V(0f, ky, 5f));
            // pilasters, and tall lit slits in the niches between them
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float x in new[] { 8.35f, 12.05f })
                {
                    b.Box(V(s * x, 2f, -0.62f), V(2f, 1.1f, 1.3f), AshL);
                    Taper(b, s * x, 0.78f, 0.68f, -0.95f, -0.8f, 0.2f, 2.5f, 17.4f, Ash);
                    b.Box(V(s * x, 17.75f, -0.55f), V(1.8f, 0.7f, 1.25f), AshL);
                    b.Box(V(s * x, 18.4f, -0.65f), V(2.15f, 0.65f, 1.5f), AshL);
                    b.Box(V(s * x, 9.9f, -0.95f), V(1.75f, 0.35f, 0.35f), AshL);
                }
                float cx = s * 10.2f;
                b.Box(V(cx, 10.1f, 0f), V(1.9f, 15.2f, 0.12f), AshD);
                foreach (float y in new[] { 4.6f, 9.2f, 13.9f })
                {
                    b.Box(V(cx, y, -0.08f), V(1.16f, 3f, 0.14f), Deep);
                    Glow(b, V(cx, y, -0.12f), V(0.74f, 2.5f, 0.14f));
                    b.Box(V(cx, y, -0.2f), V(0.1f, 2.5f, 0.06f), Palette.Iron);
                    b.Box(V(cx, y + 0.35f, -0.2f), V(0.74f, 0.1f, 0.06f), Palette.Iron);
                    b.Box(V(cx, y - 1.62f, -0.22f), V(1.5f, 0.24f, 0.5f), AshL);
                    Tri(b, V(cx - 0.85f, y + 1.5f, -0.2f), V(cx + 0.85f, y + 1.5f, -0.2f), V(cx, y + 2.2f, -0.2f), AshL, V(cx, y, 5f));
                }
            }
            // the beam over them, a frieze of chevrons, the cornice with its teeth
            b.Box(V(0f, 19.15f, -0.15f), V(2f * HalfW + 0.9f, 0.85f, 1.5f), AshL);
            b.Box(V(0f, 20.6f, 0.15f), V(2f * HalfW + 0.3f, 2.1f, 0.8f), AshD);
            for (int i = 0; i < 13; i++)
            {
                float x = (i - 6) * 2.02f;
                Vector3 l = V(x - 0.95f, 19.7f, -0.26f), r = V(x + 0.95f, 19.7f, -0.26f), t = V(x, 21.35f, -0.26f), m = V(x, 20.15f, -0.5f), behind = V(x, 20.3f, 5f);
                Tri(b, l, t, m, AshL, behind); Tri(b, t, r, m, Ash, behind); Tri(b, l, m, r, AshD, behind);
            }
            for (int i = 0; i < 27; i++) b.Box(V((i - 13) * 1.02f, 21.85f, -0.75f), V(0.55f, 0.5f, 0.9f), Ash);
            b.Box(V(0f, 21.9f, 5f), V(2f * HalfW + 1.2f, 0.6f, 11.2f), AshD);
            b.Box(V(0f, 22.45f, 4.2f), V(2f * HalfW + 3f, 0.55f, 12.2f), AshL);
            b.Box(V(0f, 22.95f, 4.4f), V(2f * HalfW + 2.2f, 0.5f, 12.4f), Ash);
            foreach (int s in new[] { -1, 1 }) SnowOn(b, Mathf.Min(s * 10.6f, s * 14f), Mathf.Max(s * 10.6f, s * 14f), 23.2f, -1.75f, 9f, 11 + s);
            SnowOn(b, -10f, 10f, 23.2f, -1.75f, 1.4f, 14, 0.3f);
            // the attic: steps up to a battered block with the anvil and its flame carved in a panel, a cornice, a low gable
            foreach (int s in new[] { -1, 1 })
            {
                Taper(b, s * 10.4f, 1.9f, 1.75f, 0.1f, 0.3f, 10f, 23f, 26.2f, Ash, Snow);
                b.Box(V(s * 10.4f, 26.35f, 5f), V(4.1f, 0.4f, 10.2f), AshL);
                SnowOn(b, s * 10.4f - 2f, s * 10.4f + 2f, 26.55f, -0.1f, 9f, 21 + s, 0.25f);
            }
            Taper(b, 0f, 8.6f, 7.9f, 0.9f, 1.5f, 12f, 23f, 33f, Ash);
            foreach (int s in new[] { -1, 1 }) Taper(b, s * 7.4f, 1.25f, 1.05f, 0.35f, 1f, 11f, 23f, 33.2f, AshL);
            b.Box(V(0f, 23.7f, 0.7f), V(12.4f, 0.9f, 0.7f), AshL);
            b.Box(V(0f, 32.5f, 1.2f), V(12.8f, 0.8f, 0.7f), AshL);
            b.Box(V(0f, 33.5f, 6f), V(18.6f, 0.6f, 12f), AshL);
            b.Box(V(0f, 34.05f, 6.2f), V(17.4f, 0.6f, 11.4f), Ash);
            for (int i = 0; i < 15; i++) b.Box(V((i - 7) * 1.18f, 33f, 0.35f), V(0.6f, 0.5f, 0.6f), Ash);
            SnowOn(b, -8.7f, 8.7f, 34.35f, 0.35f, 11.5f, 15, 0.45f);
            foreach (int s in new[] { -1, 1 }) Taper(b, s * 8f, 0.75f, 0.1f, 0.6f, 1.25f, 2.1f, 34.3f, 36.6f, AshL);
            Relief(b);
            for (int i = 0; i < Bowls.Length; i++) Bowl(b, Bowls[i].At, Bowls[i].Size, 31 + i * 5);
        }

        /// <summary>The attic's panel: a flame over an anvil.</summary>
        static void Relief(MeshBuilder b)
        {
            const float z = 1.05f;
            b.Box(V(0f, 28.1f, 1.5f), V(11.6f, 8f, 0.2f), AshD);
            b.Box(V(0f, 25.1f, z), V(4.6f, 0.9f, 0.9f), AshL);
            Taper(b, 0f, 1.15f, 0.95f, z - 0.4f, z - 0.35f, z + 0.5f, 25.5f, 26.9f, AshL);
            b.Box(V(0f, 27.4f, z), V(4.2f, 1.05f, 1f), AshL);
            var horn = V(2.4f, 27f, z + 0.5f);
            Tri(b, V(2.1f, 27.9f, z - 0.5f), V(2.1f, 26.9f, z - 0.5f), V(4f, 27.8f, z - 0.2f), AshL, horn);
            Tri(b, V(2.1f, 27.9f, z - 0.5f), V(4f, 27.8f, z - 0.2f), V(2.1f, 27.9f, z + 0.4f), AshL, horn);
            b.Box(V(-2.5f, 27.55f, z), V(0.9f, 0.7f, 0.8f), AshL);
            foreach (var (dx, h, w) in new[] { (0f, 3.6f, 0.85f), (-1.15f, 2.4f, 0.6f), (1.15f, 2.4f, 0.6f), (-2f, 1.4f, 0.4f), (2f, 1.4f, 0.4f) })
            {
                Vector3 f = V(dx, 28.1f, z - 0.3f), l = V(dx - w, 28.2f + h * 0.35f, z + 0.2f), r = V(dx + w, 28.2f + h * 0.35f, z + 0.2f), t = V(dx * 1.12f, 28.2f + h, z + 0.1f), m = V(dx, 28.2f + h * 0.38f, z - 0.5f);
                var c = dx == 0f ? Gold : AshL;
                foreach (var (p, q) in new[] { (f, l), (l, t), (t, r), (r, f) }) Tri(b, p, q, m, c, m + Vector3.Back * 3f);
            }
        }

        /// <summary>The gate, shut: two bronze leaves, the lock's wheel over the seam with its bolts run home, a medallion over it.</summary>
        public static void Gate(MeshBuilder b)
        {
            const float z = DoorZ, top = Spring - 0.35f;
            var pts = Arch(R2);
            Vector3 heart = V(0f, Spring * 0.6f, z), behind = V(0f, Spring * 0.6f, z + 9f);
            for (int k = 0; k + 1 < pts.Count; k++) Tri(b, heart, At(pts[k], z), At(pts[k + 1], z), Bronze, behind);
            Tri(b, heart, V(-R2, 0f, z), V(R2, 0f, z), Bronze, behind);
            b.Box(V(0f, top + 0.2f, z - 0.15f), V(2f * R2, 0.55f, 0.4f), BronzeL);               // the lintel over the leaves
            b.Box(V(0f, top / 2f, z - 0.02f), V(0.14f, top, 0.12f), Deep);                      // the seam
            foreach (int s in new[] { -1, 1 })
            {
                float cx = s * R2 / 2f;
                b.Box(V(s * (R2 - 0.2f), top / 2f, z - 0.1f), V(0.4f, top, 0.3f), BronzeD);
                b.Box(V(s * 0.28f, top / 2f, z - 0.1f), V(0.36f, top, 0.3f), BronzeD);
                foreach (var (y, h) in new[] { (0.35f, 0.7f), (3.25f, 0.42f), (7.5f, 0.42f), (top - 0.2f, 0.4f) })
                {
                    b.Box(V(cx, y, z - 0.12f), V(R2 - 0.1f, h, 0.32f), BronzeD);
                    for (int i = 0; i < 5; i++) b.Cylinder(V(s * (0.55f + i * 0.86f), y, z - 0.26f), V(s * (0.55f + i * 0.86f), y, z - 0.38f), 0.12f, 0.05f, Gold, 6);
                }
                // a panel between the straps: a lozenge, and two runes whose strokes glow after dark
                foreach (var (y0, y1) in new[] { (0.7f, 3.04f), (7.71f, top - 0.4f) })
                {
                    float m = (y0 + y1) / 2f, h = (y1 - y0) / 2f - 0.25f;
                    Vector3[] q = { V(cx - 1.5f, m, z - 0.06f), V(cx, m - h, z - 0.06f), V(cx + 1.5f, m, z - 0.06f), V(cx, m + h, z - 0.06f) };
                    for (int i = 0; i < 4; i++) Tri(b, q[i], q[(i + 1) % 4], V(cx, m, z - 0.3f), Shade(BronzeL, -0.06f * (i % 3)), V(cx, m, z + 3f));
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
            }
            // the lock: a wheel over the seam, its bolts run out into the frame on both sides
            const float ly = 5.4f;
            foreach (int s in new[] { -1, 1 })
                foreach (float dy in new[] { -0.62f, 0.62f })
                {
                    b.Box(V(s * 2.7f, ly + dy, z - 0.36f), V(3.8f, 0.3f, 0.26f), Palette.Iron);
                    b.Box(V(s * (R2 - 0.15f), ly + dy, z - 0.36f), V(0.5f, 0.62f, 0.5f), BronzeL);
                }
            b.Cylinder(V(0f, ly, z - 0.1f), V(0f, ly, z - 0.55f), 1.45f, 1.45f, BronzeD, 16, smooth: false);
            b.Cylinder(V(0f, ly, z - 0.5f), V(0f, ly, z - 0.68f), 1.2f, 1.1f, BronzeL, 16, smooth: false);
            for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; b.Box(V(Mathf.Cos(a) * 1.52f, ly + Mathf.Sin(a) * 1.52f, z - 0.33f), V(0.34f, 0.34f, 0.4f), BronzeD); }
            b.Cylinder(V(0f, ly, z - 0.66f), V(0f, ly, z - 0.8f), 0.5f, 0.42f, Gold, 8, smooth: false);
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.Tau * k / 6f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                b.Beam(V(c * 0.5f, ly + s * 0.5f, z - 0.7f), V(c * 1.08f, ly + s * 1.08f, z - 0.7f), 0.16f, 0.12f, BronzeD);
            }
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

        // ---------------------------------------------------------------- the towers

        /// <summary>A round tower: a drum of lit windows under a crown of merlons, a low snowy cone in it.</summary>
        public static void Tower(MeshBuilder b, HoldTower t, int seed)
        {
            const int n = 12;
            float r = t.R, top = t.Top, foot = t.Foot, head = top - 4.4f - r * 0.25f;
            var at = V(t.X, 0f, t.Z);
            Color[] rows = { Ash, AshL, AshL, AshD, AshD, AshL, AshL };
            b.Turned(at, new Vector2[] { new(r * 1.1f, foot), new(r, head - 1.6f) }, Ash, n, 0.3f, seed);
            // (the head's mouldings by themselves: seen from the middle of a tall tower their undersides would face up)
            b.Turned(at, new Vector2[] { new(r, head - 1.6f), new(r * 1.12f, head - 1.1f), new(r * 1.12f, head - 0.7f), new(r, head - 0.6f), new(r * 1.02f, head), new(r * 1.26f, head + 0.9f), new(r * 1.26f, head + 1.2f) },
                Ash, n, 0.3f, seed, i => rows[i], inside: V(0f, head - 1f, 0f));
            // courses proud of the shaft, every few metres
            float y = head - 6.5f;
            for (int k = 0; y > foot + 2f && k < 5; k++, y -= 6.5f)
            {
                float rr = r * (1.1f - 0.1f * (y - foot) / (head - 1.6f - foot));
                b.Turned(at, new Vector2[] { new(rr, y - 0.25f), new(rr + 0.22f, y - 0.1f), new(rr + 0.22f, y + 0.25f), new(rr, y + 0.4f) }, AshL, n, 0.3f, seed + k);
            }
            // the drum: on each face a lit window between two piers
            float d0 = head + 1.2f, d1 = top - 0.6f, ri = r * 1.1f, f = ri * Mathf.Cos(Mathf.Pi / n), mid = (d0 + d1) / 2f;
            b.Turned(at, new Vector2[] { new(ri, d0), new(ri, d1) }, Deep, n, 0.3f, seed);
            for (int k = 0; k < n; k++)
            {
                using (b.PushXf(at, -Mathf.RadToDeg(Mathf.Tau * (k + 0.5f) / n)))
                {
                    Glow(b, V(f + 0.02f, mid, 0f), V(0.12f, d1 - d0 - 0.7f, ri * 0.2f));
                    b.Box(V(f + 0.08f, mid + 0.25f, 0f), V(0.08f, 0.1f, ri * 0.2f), Palette.Iron);
                    foreach (int s in new[] { -1, 1 }) b.Box(V(f + 0.02f, mid, s * ri * 0.17f), V(0.2f, d1 - d0, ri * 0.1f), AshD);
                    // (the crown's merlon over it, most with a cap of snow)
                    b.Box(V(r * 1.22f, d1 + 1.15f, 0f), V(0.45f, 0.9f, r * 0.36f), Ash);
                    if (H(seed, k) < 0.75f) b.Box(V(r * 1.22f, d1 + 1.66f, 0f), V(0.5f, 0.16f, r * 0.38f), Snow);
                }
                using (b.PushXf(at, -Mathf.RadToDeg(Mathf.Tau * k / n))) b.Box(V(ri + 0.05f, mid, 0f), V(0.5f, d1 - d0, ri * 0.16f), Ash);
            }
            b.Turned(at, new Vector2[] { new(r * 1.16f, d1), new(r * 1.34f, d1 + 0.35f), new(r * 1.34f, d1 + 0.75f), new(r * 1.1f, d1 + 0.75f) }, AshL, n, 0.3f, seed + 9);
            b.Turned(at, new Vector2[] { new(r * 1.12f, d1 + 0.7f), new(r * 0.55f, d1 + 1.15f + r * 0.16f), new(0f, d1 + 1.3f + r * 0.42f) }, Snow, n, 0.3f, seed + 10, i => i == 0 ? SnowShade : Snow, inside: V(0f, d1 - 3f, 0f));
        }

        // ---------------------------------------------------------------- a guard of stone

        /// <summary>A stone dwarf on guard, seven metres tall on his plinth, his hands on the head of an axe before him.</summary>
        public static void Guard(MeshBuilder b, int seed)
        {
            b.Box(V(0f, 0.5f, 0f), V(4.2f, 1.6f, 3.8f), AshD);
            b.Box(V(0f, 1.45f, 0f), V(3.6f, 0.5f, 3.2f), AshL);
            const float y = 1.7f;
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(V(s * 0.75f, y + 0.35f, -0.25f), V(1.1f, 0.7f, 1.7f), AshD);
                Taper(b, s * 0.72f, 0.55f, 0.62f, -0.55f, -0.6f, 0.6f, y + 0.6f, y + 1.7f, Ash);
            }
            // the skirt of his mail, his belt, his chest
            Taper(b, 0f, 1.55f, 1.75f, -0.85f, -0.95f, 1f, y + 1.5f, y + 2.6f, AshD);
            b.Box(V(0f, y + 2.65f, 0.02f), V(3.5f, 0.45f, 2.1f), AshL);
            b.Box(V(0f, y + 2.65f, -1.05f), V(0.8f, 0.65f, 0.25f), Gold);
            Taper(b, 0f, 1.6f, 1.95f, -0.95f, -0.9f, 1f, y + 2.85f, y + 4.6f, Ash);
            foreach (int s in new[] { -1, 1 })
            {
                // shoulders, arms down to the axe
                b.Lump(V(s * 1.95f, y + 4.35f, 0f), V(0.95f, 0.75f, 0.95f), AshL, seed + s + 2, 1, 0.06f, 0.08f);
                b.Limb(new[] { V(s * 2.15f, y + 4.1f, -0.1f), V(s * 2.05f, y + 2.9f, -0.75f), V(s * 0.45f, y + 2.75f, -1.75f) }, new[] { 0.55f, 0.5f, 0.42f }, Ash, 6, 0.2f, seed);
                b.Lump(V(s * 0.35f, y + 2.75f, -1.8f), V(0.45f, 0.42f, 0.42f), AshL, seed + 5 + s, 0, 0.05f, 0.08f);
            }
            // the head: a helmet with horns and a nose guard, brows, a beard down to the belt in three plaits
            b.Lump(V(0f, y + 5.3f, -0.1f), V(0.95f, 0.9f, 0.95f), Ash, seed + 9, 1, 0.03f, 0.06f);
            b.Turned(V(0f, y, 0f), new Vector2[] { new(1.12f, 5.35f), new(1.12f, 5.7f), new(0.95f, 6.1f), new(0.5f, 6.6f), new(0f, 7f) }, AshL, 8, 0.15f, seed);
            b.Box(V(0f, y + 5.45f, -1.1f), V(0.26f, 0.8f, 0.3f), AshL);
            b.Box(V(0f, y + 5.62f, -1f), V(1.5f, 0.24f, 0.3f), AshD);
            foreach (int s in new[] { -1, 1 })
            {
                b.Beam(V(s * 1f, y + 5.7f, 0f), V(s * 1.75f, y + 6.5f, 0.1f), 0.4f, 0.34f, AshL);
                b.Beam(V(s * 1.75f, y + 6.45f, 0.1f), V(s * 1.65f, y + 7.2f, -0.05f), 0.26f, 0.22f, AshL);
            }
            foreach (var (dx, l, w) in new[] { (0f, 2.7f, 0.72f), (-0.72f, 2f, 0.5f), (0.72f, 2f, 0.5f) })
            {
                const float z0 = -0.75f;
                float t = y + 5.2f, f = y + 5.2f - l;
                Vector3 p0 = V(dx - w, t, z0), p1 = V(dx + w, t, z0), p2 = V(dx * 0.8f + w * 0.5f, f + 0.5f, z0 - 0.45f), p3 = V(dx * 0.8f - w * 0.5f, f + 0.5f, z0 - 0.45f);
                Vector3 m0 = V(dx, t, z0 - 0.45f), m1 = V(dx * 0.8f, f + 0.5f, z0 - 0.85f), tip = V(dx * 0.8f, f, z0 - 0.5f), behind = V(dx * 0.9f, (t + f) * 0.5f, z0 + 2f);
                Quad(b, p0, m0, m1, p3, AshL, behind); Quad(b, m0, p1, p2, m1, AshL.Darkened(0.07f), behind);
                Tri(b, p3, m1, tip, Ash, behind); Tri(b, m1, p2, tip, AshD, behind);
            }
            // the axe, head down
            b.Cylinder(V(0f, y + 0.7f, -1.95f), V(0f, y + 3.6f, -1.85f), 0.16f, 0.16f, AshD, 6, smooth: false);
            b.Box(V(0f, y + 3.65f, -1.85f), V(0.5f, 0.35f, 0.5f), Gold);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3[] q = { V(0f, y + 0.55f, -1.95f), V(0f, y + 1.35f, -1.95f), V(s * 1.35f, y + 1.75f, -1.95f), V(s * 1.55f, y + 0.95f, -1.95f), V(s * 1.3f, y + 0.12f, -1.95f) };
                foreach (float dz in new[] { -0.14f, 0.14f })
                    for (int i = 1; i < 4; i++)
                        Tri(b, q[0] + V(0f, 0f, dz), q[i] + V(0f, 0f, dz * 0.4f), q[i + 1] + V(0f, 0f, dz * 0.4f), i != 2 ? Palette.Iron : Palette.Iron.Lightened(0.15f), V(s * 0.7f, y + 0.9f, -1.95f));
            }
            SnowOn(b, -1.8f, 1.8f, 1.7f, -1.6f, 1.5f, seed, 0.12f);
            foreach (int s in new[] { -1, 1 }) b.Lump(V(s * 2f, y + 5f, 0.1f), V(0.7f, 0.2f, 0.7f), Snow, seed + 20 + s, 0, 0.1f, 0.05f);
        }

        // ---------------------------------------------------------------- the court and the way up to it

        /// <summary>How high the court's paving lies over the ground (what one walks on).</summary>
        public const float Paving = 0.06f;

        /// <summary>Flagstones before the gate, a kerb either side, the sill at its outer edge, the two guards.</summary>
        public static void Court(MeshBuilder b)
        {
            for (int j = 0; j < 13; j++)
            {
                float z = -1.2f - j * 2f;
                int n = j % 2 == 1 ? 9 : 8;
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) / 2f) * 2.35f;
                    int k = j * 20 + i;
                    if (Mathf.Abs(x) > 10.2f && H(5, k) < 0.3f) continue;
                    var c = H(7, k) < 0.12f ? SnowShade : Shade(Ash.Lerp(AshL, H(8, k) * 0.6f), (H(9, k) - 0.5f) * 0.14f);
                    float h = 0.11f + 0.015f * H(6, k);
                    b.Box(V(x, Paving - h * 0.5f, z), V(2.22f, h, 1.88f), c, bottom: false);
                }
            }
            // (right up to the gate, in under the arch)
            b.Box(V(0f, Paving - 0.06f, 1.1f), V(2f * R0 - 0.1f, 0.12f, 2.9f), Ash, bottom: false);
            foreach (int s in new[] { -1, 1 })
            {
                for (int j = 0; j < 4; j++)
                {
                    float z = -4f - j * 6.2f;
                    b.Box(V(s * KerbX, 0.35f, z), V(0.9f, 0.9f, 5.6f), AshD);
                    b.Box(V(s * KerbX, 0.85f, z), V(1.15f, 0.22f, 5.8f), AshL);
                    SnowOn(b, s * KerbX - 0.55f, s * KerbX + 0.55f, 0.96f, z - 2.8f, z + 2.8f, 60 + j + s, 0.12f);
                }
                using (b.PushXf(V(s * GuardX, 0f, GuardZ))) Guard(b, 70 + s);
            }
            b.Box(V(0f, Paving - 0.25f, -World.DwarfHold.CourtDeep + 0.4f), V(29.4f, 0.5f, 0.8f), AshL);
        }

        /// <summary>The kerbs' middle, across.</summary>
        public const float KerbX = 14.2f;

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

        /// <summary>The lantern posts and the flagstones of the way up.</summary>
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
            var b = new MeshBuilder();
            shape(b);
            return b.ToMesh();
        }
    }
}
