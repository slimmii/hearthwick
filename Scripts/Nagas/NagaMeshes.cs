// Tidecoil's shapes (sketched in tools/blender_sketch/nagahold.py, which this mirrors part for part): the gatehouse let into
// the cliff over the quay (a pointed arch in stepped rings, a fan of seven serpents' heads over it, turrets with round lit
// windows and caps of scales, a frieze of scales, a stepped crown over the middle), its verdigris gate, shut, with a serpent
// coiled over the seam, the paved court with a coiled serpent laid in it, low walls, sea-green fire bowls and two stone
// nagas on guard, the steps down into the sea between two serpents' bodies, the avenue's pillars and flagstones on the reef,
// the round towers on the crags with roofs of scales, and the round windows in the rock under the water. All in the
// castle's own frame (NagaHold: x across, z into the rock, the front looks along -Z), heights over the sea, metres. Windows,
// pearls and eyes are on the material that glows after dark (and in the dark of the sea); the flames are the campfire's,
// burning sea-green (NagaHoldFeature puts them in the bowls).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nagas.Model;
using Hearthwick.World;
using static Hearthwick.Dwarves.HoldMeshes;

namespace Hearthwick.Nagas
{
    public static class NagaMeshes
    {
        // the castle's sea stone, its recesses, its mouldings; the paving and the steps; the dark of niches; worn stone at the foot of things
        static readonly Color Jade = Palette.Hex("#6f9c8c"), JadeD = Palette.Hex("#4d7568"), JadeL = Palette.Hex("#9cc4b1");
        static readonly Color Pale = Palette.Hex("#ddd5b8"), PaleD = Palette.Hex("#b9b194"), Deep = Palette.Hex("#1f3a37"), Wet = Palette.Hex("#3e5d52");
        static readonly Color Verd = Palette.Hex("#3f8a78"), VerdD = Palette.Hex("#2b6556"), VerdL = Palette.Hex("#7dbca3"), Gold = Palette.Hex("#d8b04c"), GoldD = Palette.Hex("#a8822f");
        static readonly Color Scale = Palette.Hex("#2f7d86"), ScaleD = Palette.Hex("#215c66"), ScaleL = Palette.Hex("#62b3ae");
        static readonly Color Lit = Palette.Hex("#9ff5dc"), Pearl = Palette.Hex("#e8fff8");

        // the arch: where it springs, its rings (R2: the gate itself); the gate's plane, in from the front; the front's half
        // width and its height to the frieze (over the court)
        public const float Spring = 8f, R0 = 5f, R1 = 4.4f, R2 = 3.85f, DoorZ = 2.2f, HalfW = 12f, BodyH = 17f;
        /// <summary>How high the court's paving lies over its ground (what one walks on).</summary>
        public const float Paving = 0.06f;
        const float G = NagaHold.Ground;

        /// <summary>The fire bowls on the court: where they stand (over the sea), how big.</summary>
        public static readonly (Vector3 At, float Size)[] Bowls = { (new(-5f, G, -3.4f), 1.5f), (new(5f, G, -3.4f), 1.5f), (new(-11.2f, G, -12.4f), 1.2f), (new(11.2f, G, -12.4f), 1.2f) };
        /// <summary>Where a bowl's fire burns over its foot, per metre of its size.</summary>
        public const float FireUp = 1.72f;
        /// <summary>Where the two stone nagas stand.</summary>
        public const float GuardX = 9.6f, GuardZ = -9f;
        /// <summary>The walls along the court's sides (their middle, across) and along the quay's edge (from, to, across).</summary>
        public const float WallX = NagaHold.CourtHalf + 0.4f, QuayFrom = NagaHold.StairHalf + 1.3f, QuayTo = NagaHold.CourtHalf + 0.8f;
        /// <summary>The serpents along the steps lie this far out from their middle.</summary>
        public const float RailX = NagaHold.StairHalf + 0.65f;

        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static readonly int[] Sides = { -1, 1 };

        /// <summary>Parts on the material that glows after dark.</summary>
        static void Glowing(MeshBuilder b, Action draw)
        {
            b.Use(Mat.NightGlow);
            draw();
            b.Use(Mat.Toon);
        }

        static void PearlAt(MeshBuilder b, Vector3 at, float r) => Glowing(b, () => b.Ellipsoid(at, V(r, r, r), Pearl, 6, 10));

        // ---------------------------------------------------------------- building blocks

        /// <summary>The outline of a pointed arch on two legs: from the foot on the -x side, up and over the point, to the foot
        /// on the +x side. Each side is an arc about a point 0.3 r past the middle.</summary>
        static List<Vector2> Arch(float r, int n = 8)
        {
            float c = 0.3f * r, R = r + c, t1 = Mathf.Acos(c / R);
            var left = new List<Vector2>();
            for (int k = 0; k <= n; k++) left.Add(new Vector2(c - R * Mathf.Cos(t1 * k / n), Spring + R * Mathf.Sin(t1 * k / n)));
            left[n] = new Vector2(0f, left[n].Y);
            var pts = new List<Vector2> { new(-r, 0f), new(-r, Spring * 0.5f) };
            pts.AddRange(left);
            for (int k = n - 1; k >= 0; k--) pts.Add(new Vector2(-left[k].X, left[k].Y));
            pts.Add(new Vector2(r, Spring * 0.5f));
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

        /// <summary>A fire bowl: a shell of verdigris on a fluted stone foot (the fire is the feature's).</summary>
        static void Bowl(MeshBuilder b, Vector3 at, float s, int seed)
        {
            Color[] foot = { JadeD, Jade, Jade, JadeL, JadeL };
            b.Turned(at, new Vector2[] { new(0.62f * s, 0f), new(0.55f * s, 0.3f * s), new(0.3f * s, 0.5f * s), new(0.26f * s, 1.1f * s), new(0.45f * s, 1.35f * s) }, Jade, 8, 0.3f, seed, i => foot[i]);
            Color[] shell = { VerdD, Verd, Gold, VerdL, VerdD, VerdD };
            b.Turned(at, new Vector2[] { new(0.4f * s, 1.35f * s), new(0.98f * s, 1.72f * s), new(1.08f * s, 1.95f * s), new(0.9f * s, 1.92f * s), new(0.5f * s, 1.75f * s), new(0f, 1.7f * s) },
                Verd, 10, 0.3f, seed + 1, i => shell[i], j => 1f + 0.07f * (j % 2), inside: V(0f, 1.3f * s, 0f));
        }

        /// <summary>A serpent's head with its hood spread, about the origin: the neck comes in along -y, the snout looks along -Z.</summary>
        static void SerpentHead(MeshBuilder b, float s, Color eyes)
        {
            b.Ellipsoid(V(0f, 0.05f * s, 0.12f * s), V(0.62f * s, 0.86f * s, 0.13f * s), Jade, 5, 10);            // the hood
            b.Ellipsoid(V(0f, 0.05f * s, 0.03f * s), V(0.42f * s, 0.62f * s, 0.07f * s), JadeL, 4, 10);          // its paler front
            b.Ellipsoid(V(0f, 0.32f * s, -0.22f * s), V(0.27f * s, 0.21f * s, 0.48f * s), JadeL, 5, 8);         // the head, the snout forward
            void Eyes() { foreach (int sx in Sides) b.Ellipsoid(V(sx * 0.17f * s, 0.4f * s, -0.42f * s), V(0.06f * s, 0.06f * s, 0.06f * s), eyes, 3, 6); }
            if (eyes == Lit) Glowing(b, Eyes); else Eyes();
            b.Beam(V(0f, 0.24f * s, -0.66f * s), V(0f, 0.24f * s, -0.72f * s), 0.3f * s, 0.05f * s, Deep);          // (the mouth's line)
        }

        /// <summary>A fan of n serpents' heads rising out of one body, about the origin and facing -Z: L how far the heads
        /// stand out from its root, s how big they are. The middle head is the largest.</summary>
        static void HoodFan(MeshBuilder b, int n, float L, float s, int seed, float spread = 1.15f)
        {
            const int k = 12;
            for (int i = 0; i < k; i++)                                                                       // (the web between the necks)
            {
                float a0 = (-1f + 2f * i / k) * spread, a1 = (-1f + 2f * (i + 1) / k) * spread;
                Vector3 p0 = V(Mathf.Sin(a0) * L * 0.8f, Mathf.Cos(a0) * L * 0.8f, 0.14f), p1 = V(Mathf.Sin(a1) * L * 0.8f, Mathf.Cos(a1) * L * 0.8f, 0.14f), dz = V(0f, 0f, 0.22f);
                Tri(b, V(0f, 0f, 0.14f), p0, p1, JadeD, V(0f, 0f, 5f));
                Tri(b, V(0f, 0f, 0.36f), p1 + dz, p0 + dz, JadeD, V(0f, 0f, -5f));
                Quad(b, p0, p0 + dz, p1 + dz, p1, GoldD, V(0f, 0f, 0.25f));
            }
            for (int i = 0; i < n; i++)
            {
                float a = (-1f + 2f * i / (n - 1)) * spread, mid = 1f - Mathf.Abs(i - (n - 1) / 2f) / ((n - 1) / 2f);
                float hs = s * (0.82f + 0.3f * mid), l = L * (0.9f + 0.12f * mid);
                var dir = V(Mathf.Sin(a), Mathf.Cos(a), 0f);
                var tip = dir * l;
                b.Limb(new[] { dir * 0.2f * L + V(0f, 0f, 0.05f), dir * 0.6f * l + V(0f, 0f, -0.05f), tip - dir * hs * 0.4f }, new[] { 0.28f * hs, 0.24f * hs, 0.22f * hs }, Jade, 6, 0.3f, seed + i);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -a), tip))) SerpentHead(b, hs, Lit);
            }
        }

        /// <summary>An ogee roof of tiles like a serpent's scales: n to a course, each course half a tile round from the one
        /// under it, swelling out and drawing in to a gold stem with a pearl.</summary>
        static void ScaleRoof(MeshBuilder b, Vector3 c, float r, float h, int n, int rows, int seed)
        {
            (float R, float Y) Prof(float t) => (t < 1f ? r * (1.08f + 0.32f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 1.6f)) - 1f * Mathf.Pow(t, 1.4f)) : 0f, h * t);
            for (int i = 0; i < rows; i++)
            {
                var (ra, ya) = Prof((float)i / rows);
                var (rb, yb) = Prof(Mathf.Min((i + 1.35f) / rows, 1f));
                var axis = c + V(0f, (ya + yb) * 0.5f - 0.5f, 0f);
                for (int j = 0; j < n; j++)
                {
                    float a = Mathf.Tau * (j + 0.5f * (i % 2)) / n, w = Mathf.Pi / n * 1.02f, lift = 0.15f * h / rows;
                    Vector3 top0 = c + V(Mathf.Cos(a - w) * rb, yb, Mathf.Sin(a - w) * rb), top1 = c + V(Mathf.Cos(a + w) * rb, yb, Mathf.Sin(a + w) * rb);
                    Vector3 lo0 = c + V(Mathf.Cos(a - w) * ra * 1.02f, ya + lift, Mathf.Sin(a - w) * ra * 1.02f), lo1 = c + V(Mathf.Cos(a + w) * ra * 1.02f, ya + lift, Mathf.Sin(a + w) * ra * 1.02f);
                    var tip = c + V(Mathf.Cos(a) * ra * 1.06f, ya - 0.08f * h / rows, Mathf.Sin(a) * ra * 1.06f);
                    var col = Shade((i + j) % 3 == 0 ? ScaleL : Scale, (H(seed, i * 31 + j) - 0.5f) * 0.08f);
                    Tri(b, top0, top1, lo1, col, axis); Tri(b, top0, lo1, lo0, col, axis); Tri(b, lo0, lo1, tip, col.Lightened(0.1f), axis);
                }
            }
            b.Turned(c, new Vector2[] { new(r * 1.05f, -0.05f), new(r * 0.95f, 0.2f) }, ScaleD, n, 0.3f, seed);                // (the eaves' underside)
            b.Cylinder(c + V(0f, h * 0.9f, 0f), c + V(0f, h + 0.9f, 0f), 0.14f, 0.08f, Gold, 6, smooth: false);
            PearlAt(b, c + V(0f, h + 1.1f, 0f), 0.3f);
        }

        /// <summary>A round window: a gold rim (from 0.1 behind `at` to `depth` before it), the light in it, two bars
        /// across. It looks along -Z.</summary>
        static void Porthole(MeshBuilder b, Vector3 at, float rr, float depth, int seg = 12)
        {
            b.Cylinder(at + V(0f, 0f, 0.1f), at + V(0f, 0f, -depth), rr + 0.18f, rr + 0.16f, Gold, seg, smooth: false);
            Glowing(b, () => b.Cylinder(at + V(0f, 0f, 0.15f), at + V(0f, 0f, -depth - 0.01f), rr, rr, Lit, seg, smooth: false));
            for (int k = 0; k < 2; k++)
            {
                var d = k == 0 ? V(rr, 0f, 0f) : V(0f, rr, 0f);
                b.Beam(at - d + V(0f, 0f, -depth - 0.05f), at + d + V(0f, 0f, -depth - 0.05f), 0.08f, 0.08f, GoldD);
            }
        }

        // ---------------------------------------------------------------- the gatehouse (over the court)

        /// <summary>A turret beside the gate: battered, a column of round lit windows, a cap of scales with a pearl on it.</summary>
        static void Turret(MeshBuilder b, int s)
        {
            float x = s * 9.2f;
            Taper(b, x, 2.6f, 2.3f, -1.4f, -1.1f, 8f, -1f, BodyH + 3f, Jade);
            foreach (float y in new[] { 4.2f, 9.2f, 14.2f })
            {
                Porthole(b, V(x, y, -1.2f), 0.72f, 0.3f);
                b.Box(V(x, y - 1.25f, -1.45f), V(2.2f, 0.25f, 0.6f), JadeL);
            }
            for (int i = 0; i < 4; i++) b.Box(V(x, 2.2f + i * 5f - 0.05f, -1.25f), V(4.9f, 0.18f, 0.3f), JadeD);           // (courses)
            float top = BodyH + 3f;
            b.Box(V(x, top + 0.2f, 3f), V(5f, 0.4f, 9f), JadeL);
            ScaleRoof(b, V(x, top + 0.4f, -0.4f), 2.2f, 4.6f, 10, 5, 70 + s);
        }

        /// <summary>The gatehouse, without its gate: in the frame of the court (heights over its paving).</summary>
        public static void House(MeshBuilder b)
        {
            // the plinth on the quay either side of the arch, the wall over it, the arch's rings stepping in to the gate
            foreach (int s in Sides)
            {
                Taper(b, s * (HalfW + 0.9f + R0) / 2f, (HalfW + 0.9f - R0) / 2f, (HalfW + 0.6f - R0) / 2f, -1.9f, -1.6f, 10f, -2f, 1f, JadeD, JadeL);
                Taper(b, s * (HalfW + 5.6f) / 2f, (HalfW - 5.6f) / 2f + 0.1f, (HalfW - 5.6f) / 2f, 0f, 0f, 10f, -2f, BodyH, Jade);
            }
            ArchWall(b, R0, 5.6f, BodyH, 0f, Jade);
            ArchStrip(b, R0, 0f, R0, 0.7f, _ => JadeD);
            ArchStrip(b, R0, 0.7f, R1, 0.7f, k => k % 2 == 1 ? JadeL : Jade);
            ArchStrip(b, R1, 0.7f, R1, 1.4f, _ => JadeD);
            ArchStrip(b, R1, 1.4f, R2, 1.4f, k => k % 2 == 1 ? Gold : GoldD);
            ArchStrip(b, R2, 1.4f, R2, DoorZ + 0.1f, _ => Deep);
            // a band of stones round the arch, every other one proud
            List<Vector2> A = Arch(R0 + 0.05f), B = Arch(R0 + 0.85f);
            for (int k = 1; k < A.Count - 2; k++)
            {
                float p = k % 2 == 0 ? 0.3f : 0.18f;
                Vector3[] q = { At(A[k], -p), At(A[k + 1], -p), At(B[k + 1], -p), At(B[k], -p) };
                var c = k % 2 == 0 ? JadeL : Jade;
                var mid = (q[0] + q[1] + q[2] + q[3]) * 0.25f + Vector3.Back * p * 0.5f;
                Quad(b, q[0], q[1], q[2], q[3], c, mid);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 e0 = q[i], e1 = q[(i + 1) % 4];
                    Quad(b, e0, e1, e1 with { Z = 0.02f }, e0 with { Z = 0.02f }, c.Darkened(0.12f), mid);
                }
            }
            // the fan of seven heads over the arch's point
            using (b.PushXf(V(0f, Apex(R0 + 0.85f) - 1.4f, -0.5f))) HoodFan(b, 7, 3.4f, 1.25f, 11);
            // the turrets either side, the frieze of scales between them, the cornice
            foreach (int s in Sides) Turret(b, s);
            for (int i = 0; i < 15; i++)
                for (int row = 0; row < 2; row++)
                {
                    float x = (i - 7 + 0.5f * row) * 0.92f, y = BodyH - 0.55f - row * 0.5f;
                    Tri(b, V(x - 0.48f, y + 0.3f, -0.25f), V(x + 0.48f, y + 0.3f, -0.25f), V(x, y - 0.4f, -0.4f), (i + row) % 2 == 1 ? ScaleL : Scale, V(x, y, 3f));
                }
            b.Box(V(0f, BodyH + 0.2f, 0.1f), V(2f * HalfW - 4.6f, 0.5f, 1.2f), JadeL);
            b.Box(V(0f, BodyH + 0.6f, 4.5f), V(2f * HalfW - 4f, 0.5f, 9.2f), Jade);
            // the crown over the middle: steps narrowing up to a cap of scales, gold points at their corners
            float y0 = BodyH + 0.85f;
            float[,] steps = { { 5.6f, 1.6f }, { 4.4f, 1.4f }, { 3.3f, 1.2f }, { 2.3f, 1f }, { 1.4f, 0.9f } };
            for (int i = 0; i < 5; i++)
            {
                float hw = steps[i, 0], hh = steps[i, 1], zf = 0.4f + i * 0.5f;
                Taper(b, 0f, hw, hw - 0.25f, zf, zf + 0.2f, 8f - i * 0.6f, y0, y0 + hh, i % 2 == 0 ? Jade : JadeL, JadeL);
                foreach (int sx in Sides)
                    Tri(b, V(sx * (hw - 0.1f), y0 + hh, zf), V(sx * (hw - 0.9f), y0 + hh, zf), V(sx * (hw - 0.5f), y0 + hh + 0.9f, zf + 0.1f), GoldD, V(sx * (hw - 0.5f), y0 + hh, zf + 3f));
                y0 += hh;
            }
            ScaleRoof(b, V(0f, y0, 3.2f), 1.3f, 3.2f, 8, 4, 90);
        }

        /// <summary>How high the crown's pearl stands over the court.</summary>
        public const float CrownTop = BodyH + 0.85f + 6.1f + 3.2f + 1.1f;

        /// <summary>The gate, shut: two verdigris leaves under the arch's point, a serpent coiled over the seam, a ring to knock
        /// with in the jaws of a serpent's head on each leaf (over the court).</summary>
        public static void Gate(MeshBuilder b)
        {
            const float z = DoorZ;
            var pts = Arch(R2);
            var behind = V(0f, Spring * 0.6f, z + 5f);
            for (int k = 0; k + 1 < pts.Count; k++) Tri(b, V(0f, Spring * 0.6f, z), At(pts[k], z), At(pts[k + 1], z), Verd, behind);
            Tri(b, V(0f, Spring * 0.6f, z), V(-R2, 0f, z), V(R2, 0f, z), Verd, behind);
            float top = Apex(R2);
            b.Box(V(0f, top / 2f, z - 0.02f), V(0.14f, top, 0.12f), Deep);                                   // the seam
            foreach (int s in Sides)
            {
                float cx = s * R2 / 2f;
                b.Box(V(s * (R2 - 0.18f), Spring / 2f, z - 0.1f), V(0.36f, Spring, 0.26f), VerdD);
                b.Box(V(s * 0.26f, top * 0.47f, z - 0.1f), V(0.32f, top * 0.94f, 0.26f), VerdD);
                foreach (float y in new[] { 0.3f, 3.4f, 6.9f })
                {
                    b.Box(V(cx, y, z - 0.12f), V(R2 - 0.1f, 0.34f, 0.3f), VerdD);
                    for (int i = 0; i < 4; i++) b.Cylinder(V(s * (0.6f + i * 0.86f), y, z - 0.26f), V(s * (0.6f + i * 0.86f), y, z - 0.36f), 0.11f, 0.05f, Gold, 6, smooth: false);
                }
                // a panel of scales between the straps
                for (int row = 0; row < 4; row++)
                    for (int j = 0; j < 3 - row % 2; j++)
                    {
                        float px = cx + (j - (2 - row % 2) / 2f) * 0.9f, py = 7.6f + row * 0.36f;
                        Tri(b, V(px - 0.42f, py + 0.2f, z - 0.08f), V(px + 0.42f, py + 0.2f, z - 0.08f), V(px, py - 0.25f, z - 0.16f), (row + j) % 2 == 1 ? VerdL : Verd, V(px, py, z + 3f));
                    }
                // the knocker: a serpent's head on the leaf, a ring in its jaws
                using (b.PushXf(V(s * 0.85f, KnockY + 0.35f, z - 0.25f))) SerpentHead(b, 0.55f, Gold);
                var ring = new List<Vector3>();
                for (int j = 0; j <= 12; j++) ring.Add(V(s * 0.85f + 0.24f * Mathf.Sin(Mathf.Tau * j / 12f), KnockY + 0.27f - 0.24f - 0.24f * Mathf.Cos(Mathf.Tau * j / 12f), z - 0.62f));
                b.Tube(ring, 0.045f, Gold, 5, false);
            }
            // the serpent coiled over the seam: a spiral of gold, its head looking out of the middle
            const float cy = 5.2f;
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (int i = 0; i < 46; i++)
            {
                float t = i / 45f, a = t * 2.6f * Mathf.Tau, r = 1.45f - 1.1f * t;
                path.Add(V(Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, z - 0.32f - 0.12f * t));
                radii.Add(0.2f - 0.1f * t);
            }
            b.Limb(path, radii, Gold, 5, 0.3f, 3);
            b.Cylinder(V(0f, cy, z - 0.08f), V(0f, cy, z - 0.3f), 1.8f, 1.8f, VerdD, 16, smooth: false);
        }

        /// <summary>How high the knockers' rings hang (over the court).</summary>
        public const float KnockY = 1.7f;

        // ---------------------------------------------------------------- a stone naga on guard (over the court)

        /// <summary>A stone naga, seven and a half metres on her plinth: a tail coiled under her, her hood spread behind her
        /// head, a trident upright in one hand (s: which side), the other on her heart. She looks along -Z.</summary>
        public static void Guard(MeshBuilder b, int s, int seed)
        {
            b.Box(V(0f, 0.5f, 0f), V(3.8f, 1.2f, 3.8f), JadeD);
            b.Box(V(0f, 1.2f, 0f), V(3.4f, 0.3f, 3.4f), JadeL);
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (int i = 0; i < 40; i++)
            {
                float t = i / 39f, a = -s * t * 2.1f * Mathf.Tau + 1.2f, r = 1.45f - 0.5f * t;
                path.Add(V(Mathf.Cos(a) * r, 1.75f + t * 1.25f + 0.1f * Mathf.Sin(t * 9f), Mathf.Sin(a) * r));
                radii.Add(0.6f - 0.18f * t);
            }
            path.Add(V(0f, 3.4f, 0.1f)); radii.Add(0.42f);
            b.Limb(path, radii, Jade, 7, 0.3f, seed);
            b.Limb(new[] { V(Mathf.Cos(1.2f) * 1.45f, 1.75f, Mathf.Sin(1.2f) * 1.45f), V(s * 1.1f, 1.6f, -1.2f), V(s * 0.2f, 1.65f, -1.7f), V(-s * 0.3f, 1.9f, -1.55f) },
                new[] { 0.6f, 0.42f, 0.25f, 0.05f }, Jade, 6, 0.3f, seed + 1);
            const float y = 3.4f;
            b.Limb(new[] { V(0f, y - 0.3f, 0.1f), V(0f, y + 0.6f, 0f), V(0f, y + 1.6f, -0.05f) }, new[] { 0.45f, 0.5f, 0.75f }, JadeL, 7, 0.3f, seed + 2);
            b.Lump(V(0f, y + 1.8f, -0.05f), V(1f, 0.75f, 0.6f), JadeL, seed + 3, 1, 0.05f, 0.06f);         // the chest
            b.Box(V(0f, y + 1f, -0.4f), V(1.05f, 0.22f, 0.2f), Gold);                                        // a girdle
            foreach (int sx in Sides) b.Lump(V(sx * 1.05f, y + 2.2f, 0f), V(0.5f, 0.45f, 0.45f), JadeL, seed + 4 + sx, 1, 0.04f, 0.06f);
            // the arm with the trident, the other hand on the heart
            b.Limb(new[] { V(s * 1.15f, y + 2.1f, 0f), V(s * 1.55f, y + 1.3f, -0.15f), V(s * 1.6f, y + 1.55f, -0.65f) }, new[] { 0.3f, 0.26f, 0.22f }, JadeL, 6, 0.3f, seed + 5);
            b.Lump(V(s * 1.6f, y + 1.55f, -0.72f), V(0.24f, 0.28f, 0.24f), JadeL, seed + 6, 0, 0.05f, 0.06f);
            b.Limb(new[] { V(-s * 1.15f, y + 2.1f, 0f), V(-s * 1.3f, y + 1.3f, -0.25f), V(-s * 0.35f, y + 1.8f, -0.62f) }, new[] { 0.3f, 0.26f, 0.22f }, JadeL, 6, 0.3f, seed + 7);
            b.Cylinder(V(s * 1.6f, 1.35f, -0.75f), V(s * 1.6f, y + 4.8f, -0.75f), 0.09f, 0.09f, JadeD, 6, smooth: false);
            const float ty = y + 4.8f;
            b.Box(V(s * 1.6f, ty, -0.75f), V(1.1f, 0.16f, 0.16f), Gold);
            foreach (float dx in new[] { -0.5f, 0f, 0.5f })
                b.Cylinder(V(s * 1.6f + dx, ty, -0.75f), V(s * 1.6f + dx, ty + (dx == 0f ? 0.95f : 0.7f), -0.75f), 0.07f, 0.01f, Gold, 5, smooth: false);
            // the head, the hood behind it, a crown
            b.Limb(new[] { V(0f, y + 2.3f, 0f), V(0f, y + 2.7f, -0.05f) }, new[] { 0.24f, 0.24f }, JadeL, 6, 0.3f, seed + 8);
            b.Lump(V(0f, y + 3.05f, -0.1f), V(0.36f, 0.42f, 0.38f), JadeL, seed + 9, 1, 0.03f, 0.05f);
            b.Ellipsoid(V(0f, y + 3f, 0.32f), V(1.2f, 1.35f, 0.2f), Jade, 5, 12);
            b.Ellipsoid(V(0f, y + 3f, 0.24f), V(0.9f, 1.05f, 0.12f), JadeL, 4, 12);
            b.Turned(V(0f, y + 3.36f, -0.1f), new Vector2[] { new(0.34f, 0f), new(0.4f, 0.3f), new(0.2f, 0.42f), new(0f, 0.7f) }, Gold, 6, 0.3f, seed);
            foreach (int sx in Sides) b.Ellipsoid(V(sx * 0.14f, y + 3.1f, -0.44f), V(0.05f, 0.04f, 0.03f), Deep, 3, 5);
        }

        // ---------------------------------------------------------------- the court and the steps (over the sea)

        /// <summary>Flagstones before the gate and in under the arch, a coiled serpent laid in them, low walls along the sides
        /// and the quay's edge, the fire bowls, the two stone nagas.</summary>
        public static void Court(MeshBuilder b)
        {
            for (int j = 0; j < 8; j++)
            {
                float z = -0.9f - j * 1.85f;
                int n = j % 2 == 1 ? 11 : 10;
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) / 2f) * 2.4f, t = 0.12f + 0.015f * H(6, j * 20 + i);
                    int k = j * 20 + i;
                    b.Box(V(x, G + Paving - t / 2f, z), V(2.3f, t, 1.75f), Shade(Pale.Lerp(PaleD, H(8, k) * 0.5f), (H(9, k) - 0.5f) * 0.1f), bottom: false);
                }
            }
            b.Box(V(0f, G + Paving - 0.06f, 1f), V(2f * R0 - 0.1f, 0.12f, 2.6f), PaleD, bottom: false);
            // the serpent in the paving: a spiral of dark tiles, its head at the outer end
            const float cz = -7.2f, y = G + Paving + 0.005f;
            float th = 0f, r = 0.5f;
            var below = V(0f, y - 5f, cz);
            for (int i = 0; r < 4.4f; i++)
            {
                var p = V(Mathf.Cos(th) * r, y, cz + Mathf.Sin(th) * r);
                var tg = V(-Mathf.Sin(th), 0f, Mathf.Cos(th)) * 0.2f;
                var nr = V(Mathf.Cos(th), 0f, Mathf.Sin(th)) * (0.17f * (0.6f + 0.4f * r / 4.4f));
                Quad(b, p - tg - nr, p + tg - nr, p + tg + nr, p - tg + nr, i % 4 == 0 ? ScaleL : Scale, below);
                th += 0.44f / r; r = 0.5f + 0.62f * th / Mathf.Tau;
            }
            var hp = V(Mathf.Cos(th) * r, y, cz + Mathf.Sin(th) * r);
            Quad(b, hp + V(-0.45f, 0f, -0.35f), hp + V(0.45f, 0f, -0.35f), hp + V(0.3f, 0f, 0.45f), hp + V(-0.3f, 0f, 0.45f), Gold, below);
            // the walls along the court's sides, and along the quay's edge either side of the steps
            foreach (int s in Sides)
            {
                b.Box(V(s * WallX, G + 0.45f, -6.8f), V(0.8f, 0.9f, 14.4f), Jade);
                b.Box(V(s * WallX, G + 0.98f, -6.8f), V(1.05f, 0.2f, 14.6f), JadeL);
                b.Box(V(s * (QuayFrom + QuayTo) / 2f, G + 0.45f, -NagaHold.CourtDeep + 0.1f), V(QuayTo - QuayFrom, 0.9f, 0.8f), Jade);
                b.Box(V(s * (QuayFrom + QuayTo) / 2f, G + 0.98f, -NagaHold.CourtDeep + 0.1f), V(QuayTo - QuayFrom + 0.2f, 0.2f, 1.05f), JadeL);
                for (int j = 0; j < 5; j++) b.Ellipsoid(V(s * WallX, G + 1.25f, -1f - j * 3.3f), V(0.22f, 0.22f, 0.22f), JadeL, 4, 8);
                using (b.PushXf(V(s * GuardX, G, GuardZ))) Guard(b, s, 70 + s);
            }
            for (int i = 0; i < Bowls.Length; i++) Bowl(b, Bowls[i].At, Bowls[i].Size, 41 + i * 5);
        }

        /// <summary>The steps down from the quay into the sea and on down to the reef (each tread over the slope of the rock
        /// under it), a serpent lying along either side of them, its hood of five heads raised at the top, its body going
        /// down under the water on low posts.</summary>
        public static void Steps(MeshBuilder b)
        {
            const float top = -NagaHold.CourtDeep - 1.5f, slope = NagaHold.StairSlope, apron = -NagaHold.ApronDepth;
            b.Box(V(0f, G + Paving - 0.3f, -NagaHold.CourtDeep - 0.75f), V(2f * NagaHold.StairHalf, 0.6f, 1.5f), Pale, bottom: false);
            const float rise = 0.3f, tread = rise / slope;
            float z = top, y = G;
            for (int k = 0; y > apron + 0.01f; k++)
            {
                b.Box(V(0f, y - 0.5f + Paving, z - tread / 2f), V(2f * NagaHold.StairHalf, 1f, tread), Shade(Pale, (H(3, k) - 0.5f) * 0.06f), bottom: false);
                z -= tread; y = Mathf.Max(apron, y - rise);
            }
            foreach (int s in Sides)
            {
                float x = s * RailX;
                var path = new List<Vector3> { V(x, G + 1.25f, -NagaHold.CourtDeep - 0.4f) };
                for (int i = 1; i <= 8; i++) { float zz = top - i * 2f; path.Add(V(x, Mathf.Max(apron + 1f, G + 1f + (zz - top) * slope), zz)); }
                path.Add(V(x, apron + 1f, NagaHold.StairFoot - 1.5f));
                var radii = new List<float>();
                for (int i = 0; i < path.Count; i++) radii.Add(i == path.Count - 1 ? 0.3f : 0.42f);
                b.Limb(path, radii, Jade, 7, 0.3f, 20 + s);
                for (int i = 0; i < 6; i++)
                {
                    float zz = top - 1f - i * 3f, yy = Mathf.Max(apron, G - (top - zz) * slope);
                    b.Box(V(x, yy + 0.35f, zz), V(0.7f, 0.9f, 0.7f), JadeD);
                }
                b.Limb(new[] { V(x, apron + 1f, NagaHold.StairFoot - 1.5f), V(x + s * 0.4f, apron + 0.7f, NagaHold.StairFoot - 3f), V(x + s * 0.2f, apron + 0.5f, NagaHold.StairFoot - 4f) },
                    new[] { 0.3f, 0.2f, 0.04f }, Jade, 6, 0.3f, 30 + s);
                b.Box(V(x, G + 0.6f, -NagaHold.CourtDeep - 0.4f), V(1.5f, 1.2f, 1.5f), JadeD);
                using (b.PushXf(V(x, G + 1.2f, -NagaHold.CourtDeep - 0.5f))) HoodFan(b, 5, 2f, 0.85f, 60 + s, 1f);
            }
        }

        // ---------------------------------------------------------------- the avenue on the reef

        /// <summary>A pillar on the reef (its foot at the origin, NagaPlan.PillarH tall, all of it under the water), a serpent
        /// coiling up it with a pearl in its jaws over the capital; its foot, where the sand has worn it, is darker.</summary>
        static void Pillar(MeshBuilder b, int seed)
        {
            const float h = NagaPlan.PillarH, tide = 2.4f;
            b.Box(V(0f, 0.45f, 0f), V(2.1f, 0.9f, 2.1f), Wet);
            b.Box(V(0f, 1f, 0f), V(1.8f, 0.3f, 1.8f), Wet);
            b.Cylinder(V(0f, 1.1f, 0f), V(0f, tide, 0f), 0.78f, 0.74f, Wet, 10);
            b.Cylinder(V(0f, tide, 0f), V(0f, h - 2.2f, 0f), 0.74f, 0.7f, Jade, 10);
            b.Turned(V(0f, 0f, 0f), new Vector2[] { new(0.75f, tide - 0.35f), new(0.86f, tide - 0.2f), new(0.86f, tide + 0.05f), new(0.74f, tide + 0.2f) }, JadeD, 10, 0.3f, seed, inside: V(0f, tide - 0.1f, 0f));
            Color[] cap = { Jade, JadeL, Gold, GoldD, JadeL };
            b.Turned(V(0f, 0f, 0f), new Vector2[] { new(0.7f, h - 2.2f), new(1.05f, h - 1.6f), new(1.2f, h - 1.35f), new(1.2f, h - 1.05f), new(0.9f, h - 1f) }, JadeL, 10, 0.3f, seed + 1, i => cap[i], inside: V(0f, h - 1.7f, 0f));
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (int i = 0; i < 40; i++)
            {
                float t = i / 39f, a = t * 3.25f * Mathf.Tau;
                path.Add(V(Mathf.Cos(a) * 0.98f, 1.4f + t * (h - 3.7f), Mathf.Sin(a) * 0.98f));
                radii.Add(0.12f + 0.2f * Mathf.Min(1f, i / 8f));
            }
            path.Add(V(0f, h - 0.9f, 0.35f)); radii.Add(0.3f);
            path.Add(V(0f, h - 0.2f, 0.15f)); radii.Add(0.28f);
            b.Limb(path, radii, Verd, 6, 0.3f, seed + 2);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-8f)), V(0f, h - 0.05f, 0f)))) SerpentHead(b, 0.8f, Lit);
            PearlAt(b, V(0f, h + 0.02f, -0.78f), 0.3f);
        }

        /// <summary>The avenue's pillars and its flagstones (NagaPlan), each stone laid on the highest ground under it.</summary>
        public static void Avenue(MeshBuilder b, NagaPlan plan)
        {
            for (int i = 0; i < plan.Pillars.Count; i++)
            {
                var p = plan.Pillars[i];
                using (b.PushXf(V(p.X, p.Y, p.Z))) Pillar(b, 200 + i);
            }
            for (int i = 0; i < plan.Slabs.Count; i++)
            {
                var s = plan.Slabs[i];
                var col = Shade(Pale.Lerp(Wet, 0.2f + 0.3f * H(81, i)), (H(82, i) - 0.5f) * 0.1f);
                using (b.PushXf(V(s.X, s.Y, s.Z), Mathf.RadToDeg(s.Turn))) b.Box(Vector3.Zero, V(2f * s.HalfW, 0.24f, 2f * s.HalfD), col, bottom: false);
            }
        }

        // ---------------------------------------------------------------- the towers and the windows in the rock

        /// <summary>A round tower on its perch: a drum of round lit windows under a gallery, a roof of scales over it.</summary>
        public static void Tower(MeshBuilder b, NagaTower t, int seed)
        {
            const int n = 10;
            float r = t.R, top = t.Top, head = top - 2.8f;
            var at = V(t.X, 0f, t.Z);
            Color[] rows = { JadeD, Jade, JadeL, JadeL };
            b.Turned(at, new Vector2[] { new(r * 1.12f, t.Foot), new(r, head - 0.6f) }, Jade, n, 0.3f, seed, i => rows[i]);
            b.Turned(at, new Vector2[] { new(r, head - 0.6f), new(r * 1.08f, head - 0.3f), new(r * 1.08f, head) }, JadeL, n, 0.3f, seed, inside: V(0f, head - 1f, 0f));
            float y = head - 4.2f;
            for (int k = 0; y > t.Foot + 1.5f && k < 4; k++, y -= 4.2f)
                b.Turned(at, new Vector2[] { new(r * 1.03f, y - 0.2f), new(r * 1.1f, y - 0.1f), new(r * 1.1f, y + 0.15f), new(r * 1.03f, y + 0.25f) }, JadeL, n, 0.3f, seed + k);
            b.Turned(at, new Vector2[] { new(r, head), new(r, top) }, Jade, n, 0.3f, seed + 5);
            for (int k = 0; k < n / 2; k++)
                using (b.PushXf(at, -Mathf.RadToDeg(Mathf.Tau * (k + 0.25f) / (n / 2))))
                using (b.PushXf(V(r * 0.99f + 0.05f, (head + top) / 2f, 0f), -90f))
                    Porthole(b, Vector3.Zero, r * 0.19f, 0.17f, 10);
            // the gallery: a ring out on corbels, a parapet of scallops
            b.Turned(at, new Vector2[] { new(r, top - 0.3f), new(r * 1.3f, top), new(r * 1.3f, top + 0.3f), new(r * 1.22f, top + 0.3f) }, JadeL, n, 0.3f, seed + 6, inside: V(0f, top + 0.15f, 0f));
            for (int k = 0; k < 2 * n; k++)
            {
                float a = Mathf.Tau * k / (2 * n);
                var c = at + V(Mathf.Cos(a) * r * 1.26f, top + 0.3f, Mathf.Sin(a) * r * 1.26f);
                var tg = V(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (r * 0.3f);
                var behind = at + V(0f, top + 0.6f, 0f);
                Quad(b, c - tg, c + tg, c + tg + V(0f, 0.45f, 0f), c - tg + V(0f, 0.45f, 0f), Jade, behind);
                Tri(b, c - tg + V(0f, 0.45f, 0f), c + tg + V(0f, 0.45f, 0f), c + V(0f, 0.8f, 0f), JadeL, behind);
            }
            b.Turned(at, new Vector2[] { new(r, top + 0.3f), new(r * 0.92f, top + 1.6f) }, JadeD, n, 0.3f, seed + 7);
            ScaleRoof(b, at + V(0f, top + 1.5f, 0f), r * 0.95f, r * 1.7f + 2f, n, 5, seed + 8);
        }

        /// <summary>The round windows let into the rock under the water (NagaPlan.Windows): a stone ring, a gold rim and bars,
        /// the light behind them.</summary>
        public static void Windows(MeshBuilder b, NagaPlan plan)
        {
            for (int i = 0; i < plan.Windows.Count; i++)
            {
                var w = plan.Windows[i];
                using (b.PushXf(V(w.X, w.Y, w.Z), Mathf.RadToDeg(w.Yaw)))
                {
                    b.Cylinder(V(0f, 0f, 0.6f), V(0f, 0f, -0.15f), w.R + 0.55f, w.R + 0.5f, JadeD, 12, smooth: false);
                    Porthole(b, V(0f, 0f, -0.1f), w.R, 0.2f);
                }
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
