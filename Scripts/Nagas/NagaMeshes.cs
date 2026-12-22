// Tidecoil's shapes (sketched in tools/blender_sketch/nagahold.py, which this mirrors part for part): the gate in a second
// serpent's open jaws, her fangs before it, her eyes burning over it, her hood spread behind (House), shut, with a serpent
// coiled over the seam (Gate); the paved court with a coiled serpent laid in it and sea-green fire bowls, the steps down
// between two serpents' bodies, the avenue's flagstones on the reef; the fortress over it (NagaPlan): the wards' walls, a
// frieze of scales under a serpent's body for a railing, ribs like fangs, slits like a serpent's pupils lit in them, the
// tiered towers like lotus buds with a pearl on each, the shrines under ribbed vaults of scales. The serpents themselves
// are in NagaMeshes.Serpent.cs, the moss and algae over it all in NagaMoss.cs. All in the castle's own frame (NagaHold: x
// across, z into the rock, the front looks along -Z), heights over the sea, metres. Windows, pearls and eyes are on the
// material that glows after dark (and in the dark of the sea); the flames are the campfire's, burning sea-green
// (NagaHoldFeature puts them in the bowls).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nagas.Model;
using Hearthwick.World;
using static Hearthwick.Dwarves.HoldMeshes;

namespace Hearthwick.Nagas
{
    public static partial class NagaMeshes
    {
        // the fortress's stone, its recesses, its mouldings, its joints; the paving and the steps; the dark of slits; stone at the foot of things
        static readonly Color Stone = Palette.Hex("#6d8184"), StoneD = Palette.Hex("#4d6063"), StoneL = Palette.Hex("#95a7a4"), StoneK = Palette.Hex("#33474a");
        static readonly Color Pale = Palette.Hex("#a7ab9b"), PaleD = Palette.Hex("#868c7d"), Deep = Palette.Hex("#0f2326"), Wet = Palette.Hex("#3e5d52");
        static readonly Color Verd = Palette.Hex("#3f8a78"), VerdD = Palette.Hex("#2b6556"), VerdL = Palette.Hex("#7dbca3"), Bronze = Palette.Hex("#a8904c"), BronzeD = Palette.Hex("#6f5f38");
        // the serpents are statues: the same stone, a shade greener (back and flanks, the joints between its blocks, the plates
        // under it, fins, the web of a hood, the inside of a mouth, teeth)
        static readonly Color Scale = Palette.Hex("#66787a"), ScaleD = Palette.Hex("#526567"), ScaleL = Palette.Hex("#7f918e"), ScaleK = Palette.Hex("#2c3b3e");
        static readonly Color Belly = Palette.Hex("#a3afa6"), BellyD = Palette.Hex("#8d9b94"), Fin = Palette.Hex("#748683"), FinD = Palette.Hex("#5a6b6c"), Web = Palette.Hex("#44575c"), WebL = Palette.Hex("#506469");
        static readonly Color Maw = Palette.Hex("#364648"), Tooth = Palette.Hex("#a9b2a6");
        // what glows: the windows, the pearls, the serpents' eyes
        /// <summary>A builder for the fortress: all of it stone, but for what is bronze.</summary>
        public static MeshBuilder Masonry() => new() { Finish = Finish.Stone, Finishes = metals, Grain = 4.7f };
        static readonly System.Collections.Generic.List<(Color, Finish)> metals = new() { (Bronze, Finish.Metal), (BronzeD, Finish.Metal) };
        static readonly Color Lit = Palette.Hex("#9ff5dc"), Pearl = Palette.Hex("#e8fff8"), Eye = Palette.Hex("#ffc650");

        // the arch: where it springs, its rings (R2: the gate itself); the gate's plane, in from the front; the front's half
        // width and its height (over the court)
        public const float Spring = 8f, R0 = 5f, R1 = 4.4f, R2 = 3.85f, DoorZ = 2.2f, HalfW = 12f, BodyH = 17f;
        /// <summary>The serpent's palate over the gate (over the court), and how large her head is.</summary>
        public const float MawY = 13.9f;
        public static readonly Vector3 MawSize = new(5.7f, 5f, 3.5f);
        /// <summary>How high the court's paving lies over its ground (what one walks on).</summary>
        public const float Paving = 0.06f;
        const float G = NagaHold.Ground;

        /// <summary>The fire bowls on the court: where they stand (over the sea), how big.</summary>
        public static readonly (Vector3 At, float Size)[] Bowls = { (new(-10.6f, G, -11f), 1.9f), (new(10.6f, G, -11f), 1.9f), (new(-10.9f, G, -3.6f), 1.5f), (new(10.9f, G, -3.6f), 1.5f) };
        /// <summary>Where a bowl's fire burns over its foot, per metre of its size.</summary>
        public const float FireUp = 1.72f;
        /// <summary>The walls along the quay's edge either side of the steps (from, to, across; the low wards' walls stand along
        /// the court's sides).</summary>
        public const float QuayFrom = NagaHold.StairHalf + 1.3f, QuayTo = NagaHold.CourtHalf;
        /// <summary>The wards' walks stand this much over their level (the ground runs on under them), the serpent for a railing
        /// lies this high over the walk.</summary>
        public const float WalkUp = 0.05f, RailH = 1.45f;
        /// <summary>The serpents along the steps lie this far out from their middle.</summary>
        public const float RailX = NagaHold.StairHalf + 0.65f;

        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);
        static readonly int[] Sides = { -1, 1 };

        /// <summary>The yaw (degrees) that turns what looks along -Z to look along (dx, dz).</summary>
        static float YawOut(float dx, float dz) => Mathf.RadToDeg(Mathf.Atan2(-dx, -dz));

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

        /// <summary>A fire bowl: a shell of verdigris on a fluted stone foot (the fire is the feature's).</summary>
        static void Bowl(MeshBuilder b, Vector3 at, float s, int seed)
        {
            Color[] foot = { StoneD, Stone, Stone, StoneL, StoneL };
            b.Turned(at, new Vector2[] { new(0.62f * s, 0f), new(0.55f * s, 0.3f * s), new(0.3f * s, 0.5f * s), new(0.26f * s, 1.1f * s), new(0.45f * s, 1.35f * s) }, Stone, 8, 0.3f, seed, i => foot[i]);
            Color[] shell = { VerdD, Verd, Bronze, VerdL, VerdD, VerdD };
            b.Turned(at, new Vector2[] { new(0.4f * s, 1.35f * s), new(0.98f * s, 1.72f * s), new(1.08f * s, 1.95f * s), new(0.9f * s, 1.92f * s), new(0.5f * s, 1.75f * s), new(0f, 1.7f * s) },
                Verd, 10, 0.3f, seed + 1, i => shell[i], j => 1f + 0.07f * (j % 2), inside: V(0f, 1.3f * s, 0f));
        }

        /// <summary>A window like a serpent's pupil, the middle of its foot at the origin, looking along -Z: pointed above and
        /// below, a bronze rim, the light in it (a great one has the pupil in it; `paint`: not lit but of this colour).</summary>
        static void EyeSlit(MeshBuilder b, float w, float h, float frame = 0.24f, bool great = false, Color? paint = null)
        {
            void Leaf(float ww, float hh, float y, float z, Color c)
            {
                Vector3[] p = { V(0f, y, z), V(ww * 0.36f, y + hh * 0.2f, z), V(ww * 0.5f, y + hh * 0.5f, z), V(ww * 0.36f, y + hh * 0.8f, z), V(0f, y + hh, z), V(-ww * 0.36f, y + hh * 0.8f, z), V(-ww * 0.5f, y + hh * 0.5f, z), V(-ww * 0.36f, y + hh * 0.2f, z) };
                for (int k = 1; k < 7; k++) Tri(b, p[0], p[k], p[k + 1], c, V(0f, y + hh * 0.5f, z + 1f));
            }
            Leaf(w + 2f * frame, h + 3f * frame, -1.5f * frame, -0.06f, Bronze);
            if (paint is Color c) Leaf(w, h, 0f, -0.12f, c); else Glowing(b, () => Leaf(w, h, 0f, -0.12f, Lit));
            if (great) Leaf(w * 0.24f, h * 0.8f, h * 0.1f, -0.2f, Deep);
        }

        /// <summary>An upturned fin on a ledge, about the middle of its foot, looking along -Z: a little hood, leaning out.</summary>
        static void Antefix(MeshBuilder b, float w, float h)
        {
            Vector3[] p = { V(-w / 2f, 0f, 0f), V(-w * 0.62f, h * 0.5f, -h * 0.14f), V(0f, h, -h * 0.42f), V(w * 0.62f, h * 0.5f, -h * 0.14f), V(w / 2f, 0f, 0f) };
            Vector3 front = V(0f, h * 0.35f, -h * 0.2f), back = V(0f, h * 0.2f, w * 0.35f);
            for (int k = 0; k < 4; k++)
            {
                Tri(b, p[k], p[k + 1], front, k is 0 or 3 ? BronzeD : Bronze, V(0f, h * 0.3f, 3f * h));
                Tri(b, p[k], p[k + 1], back, StoneD, V(0f, h * 0.3f, -h * 0.3f));
            }
        }

        // ---------------------------------------------------------------- the gate in a serpent's jaws (over the court)

        const float HoodA = 115f * Mathf.Pi / 180f;

        /// <summary>A point of the hood behind the head over the gate: a the angle from upright, t from its root (0) to its rim.</summary>
        static Vector3 GateHoodAt(float a, float t, float z = 0f)
        {
            float rx = 6.6f + 15.9f * t, ry = 3f + 16.5f * t, k = 1f - 0.055f * (0.5f - 0.5f * Mathf.Cos(a / Mathf.DegToRad(16.4f) * Mathf.Tau)) * t, sin = Mathf.Sin(a);
            return V(sin * rx * k, 13f + Mathf.Cos(a) * ry * k, -0.3f - 2.6f * t * t * (0.35f + 0.65f * sin * sin) + z);
        }

        /// <summary>The hood spread behind the head over the gate: a shell of web between ribs, spines round its rim, eyes in it.</summary>
        static void GateHood(MeshBuilder b)
        {
            int n = 28, rows = 5;
            float A(int i) => -HoodA + 2f * HoodA * i / n;
            var c = V(0f, 13f, 0f);
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < rows; j++)
                    foreach (float z in new[] { 0f, 1.1f })
                    {
                        float t0 = j / (float)rows, t1 = (j + 1f) / rows;
                        Quad(b, GateHoodAt(A(i), t0, z), GateHoodAt(A(i + 1), t0, z), GateHoodAt(A(i + 1), t1, z), GateHoodAt(A(i), t1, z),
                            Shade(z > 0f ? ScaleD : (i / 2 + j) % 2 == 1 ? Web : WebL, (H(i, j) - 0.5f) * 0.18f), c + V(0f, 0f, z > 0f ? -60f : 60f));
                    }
                Quad(b, GateHoodAt(A(i), 1f), GateHoodAt(A(i + 1), 1f), GateHoodAt(A(i + 1), 1f, 1.1f), GateHoodAt(A(i), 1f, 1.1f), Fin, c);
            }
            for (int i = 0; i < 15; i++)
            {
                float a = -HoodA + 2f * HoodA * i / 14f;
                var tip = GateHoodAt(a, 1f) + V(Mathf.Sin(a), Mathf.Cos(a), -0.5f) * (i % 2 == 1 ? 3.6f : 2.4f);
                b.Limb(new[] { GateHoodAt(a, 0f, -0.25f), GateHoodAt(a, 0.35f, -0.25f), GateHoodAt(a, 0.7f, -0.25f), GateHoodAt(a, 1f, -0.25f), tip }, new[] { 0.75f, 0.6f, 0.5f, 0.4f, 0.04f }, i % 2 == 1 ? ScaleL : Bronze, 5, 0.3f, 700 + i);
            }
            for (int i = 0; i < 14; i++)
            {
                float a = -HoodA + 2f * HoodA * (i + 0.5f) / 14f;
                if (Mathf.Abs(a) > 1.75f) continue;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -a), GateHoodAt(a, 0.74f, -0.12f))))
                using (b.PushXf(V(0f, -1.5f, 0f))) EyeSlit(b, 1.25f, 3f, 0.2f, true);
            }
        }

        /// <summary>The gatehouse, without its gate: in the frame of the court (heights over its paving).</summary>
        public static void House(MeshBuilder b)
        {
            // the plinth on the quay either side of the arch, the wall over it, the arch's rings stepping in to the gate
            foreach (int s in Sides)
            {
                Taper(b, s * (HalfW + 0.9f + R0) / 2f, (HalfW + 0.9f - R0) / 2f, (HalfW + 0.6f - R0) / 2f, -1.9f, -1.6f, 10f, -2f, 1f, StoneK, StoneD);
                Taper(b, s * (HalfW + 5.6f) / 2f, (HalfW - 5.6f) / 2f + 0.1f, (HalfW - 5.6f) / 2f, 0f, 0f, 10f, -2f, BodyH, Stone);
            }
            ArchWall(b, R0, 5.6f, BodyH, 0f, Maw);
            ArchStrip(b, R0, 0f, R0, 0.7f, _ => StoneK);
            ArchStrip(b, R0, 0.7f, R1, 0.7f, k => k % 2 == 1 ? StoneL : Stone);
            ArchStrip(b, R1, 0.7f, R1, 1.4f, _ => StoneK);
            ArchStrip(b, R1, 1.4f, R2, 1.4f, k => k % 2 == 1 ? Bronze : BronzeD);
            ArchStrip(b, R2, 1.4f, R2, DoorZ + 0.1f, _ => Deep);
            b.Box(V(0f, BodyH + 0.6f, 4.5f), V(2f * HalfW + 1f, 1.2f, 9.6f), StoneD);
            // (between its sides and the low wards' walls beside it, up to their walk)
            const float low = NagaHold.LowWard - NagaHold.Ground;
            foreach (int s in Sides) b.Box(V(s * (HalfW + 0.6f), (low - 2f) / 2f, 4.6f), V(1.2f, low + 2f, 10.8f), Stone, bottom: false);
            GateHood(b);
            Jaws(b);
        }

        /// <summary>The serpent whose jaws the gate stands in: her head over it, her fangs hanging before it, the lower jaw along
        /// either side of the way in.</summary>
        static void Jaws(MeshBuilder b)
        {
            using (b.PushXf(V(0f, MawY, 0.6f))) Head(b, MawSize, 800, jaw: false, frill: false, burning: true);
            float sz = MawSize.Z;
            foreach (int s in Sides)
            {
                Horn(b, new[] { V(s * 3.9f, MawY + 0.4f, 0.6f - 2.35f * sz), V(s * 4.5f, MawY - 3.6f, 0.2f - 2.4f * sz), V(s * 4.35f, MawY - 7.2f, 1.4f - 2.3f * sz), V(s * 3.9f, MawY - 9.6f, 2.9f - 2.3f * sz) }, 1.05f, Tooth, 810 + s, 7);
                for (int k = 0; k < 3; k++)
                    Horn(b, new[] { V(s * (5f + 0.5f * k), MawY + 0.3f, -5.2f + 2f * k), V(s * (5.3f + 0.45f * k), MawY - 2.4f + 0.3f * k, -5f + 2f * k), V(s * (5.2f + 0.45f * k), MawY - 4.2f + 0.6f * k, -4.3f + 2f * k) }, 0.62f, Tooth, 815 + k, 6);
                // the jaw's hinge, the lower jaw, its teeth
                b.Limb(new[] { V(s * 7f, 13.5f, 0f), V(s * 7.6f, 8.5f, 0.4f), V(s * 7.2f, 3.6f, 0.2f), V(s * 6.8f, 1f, -0.8f) }, new[] { 1.6f, 1.5f, 1.4f, 1.5f }, Scale, 7, 0.3f, 820 + s);
                (float X, float H, float Z)[] jaw = { (6.3f, 2f, 0.6f), (6.6f, 2.2f, -3f), (6.7f, 1.9f, -6.4f), (6.2f, 1.5f, -9.2f) };
                for (int k = 0; k < 3; k++)
                {
                    var (x0, h0, z0) = jaw[k];
                    var (x1, h1, z1) = jaw[k + 1];
                    Vector3 q0 = V(s * x0, 0f, z0), q1 = V(s * x1, 0f, z1), q2 = V(s * (x1 + 0.2f), h1, z1), q3 = V(s * (x0 + 0.2f), h0, z0), o = V(s * 1.9f, 0f, 0f), dn = V(0f, -0.5f, 0f), mid = (q0 + q1 + q2 + q3) * 0.25f + o * 0.5f;
                    Quad(b, q0, q1, q2, q3, Maw, mid); Quad(b, q3, q2, q2 + o + dn, q3 + o + dn, ScaleL, mid); Quad(b, q0 + o, q1 + o, q2 + o + dn, q3 + o + dn, Scale, mid);
                }
                Quad(b, V(s * 6.2f, 0f, -9.2f), V(s * 8.1f, 0f, -9.2f), V(s * 8.1f, 1f, -9.2f), V(s * 6.4f, 1.5f, -9.2f), Scale, V(s * 7f, 0.5f, -5f));
                int t = 0;
                foreach (var (z, h) in new[] { (-8.4f, 4.6f), (-6.2f, 2.6f), (-4.2f, 2.2f), (-2.4f, 1.9f) })
                {
                    Horn(b, new[] { V(s * 7.1f, 1.3f, z), V(s * 7f, 1.3f + h * 0.6f, z + 0.1f), V(s * 6.7f, 1.3f + h, z + 0.7f) }, t == 0 ? 0.62f : 0.42f, Tooth, 830 + t, 6);
                    t++;
                }
            }
        }

        /// <summary>Where her eyes burn (over the sea).</summary>
        public static readonly Vector3[] MawEyes = { new(-0.95f * 5.7f, G + MawY + 0.72f * 5f, 0.6f - 0.72f * 3.5f), new(0.95f * 5.7f, G + MawY + 0.72f * 5f, 0.6f - 0.72f * 3.5f) };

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
                    for (int i = 0; i < 4; i++) b.Cylinder(V(s * (0.6f + i * 0.86f), y, z - 0.26f), V(s * (0.6f + i * 0.86f), y, z - 0.36f), 0.11f, 0.05f, Bronze, 6, smooth: false);
                }
                // a panel of scales between the straps
                for (int row = 0; row < 4; row++)
                    for (int j = 0; j < 3 - row % 2; j++)
                    {
                        float px = cx + (j - (2 - row % 2) / 2f) * 0.9f, py = 7.6f + row * 0.36f;
                        Tri(b, V(px - 0.42f, py + 0.2f, z - 0.08f), V(px + 0.42f, py + 0.2f, z - 0.08f), V(px, py - 0.25f, z - 0.16f), (row + j) % 2 == 1 ? VerdL : Verd, V(px, py, z + 3f));
                    }
                // the knocker: a serpent's head on the leaf, a ring in its jaws
                using (b.PushXf(V(s * 0.85f, KnockY + 0.25f, z - 0.35f))) Head(b, V(0.2f, 0.2f, 0.2f), 40 + s, 12f, fine: false);
                var ring = new List<Vector3>();
                for (int j = 0; j <= 12; j++) ring.Add(V(s * 0.85f + 0.24f * Mathf.Sin(Mathf.Tau * j / 12f), KnockY + 0.27f - 0.24f - 0.24f * Mathf.Cos(Mathf.Tau * j / 12f), z - 0.62f));
                b.Tube(ring, 0.045f, Bronze, 5, false);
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
            b.Limb(path, radii, Bronze, 5, 0.3f, 3);
            b.Cylinder(V(0f, cy, z - 0.08f), V(0f, cy, z - 0.3f), 1.8f, 1.8f, VerdD, 16, smooth: false);
        }

        /// <summary>How high the knockers' rings hang (over the court).</summary>
        public const float KnockY = 1.7f;

        // ---------------------------------------------------------------- the court and the steps (over the sea)

        /// <summary>Flagstones before the gate and in under the arch, a coiled serpent laid in them, low walls along the quay's
        /// edge, the fire bowls.</summary>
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
            Quad(b, hp + V(-0.45f, 0f, -0.35f), hp + V(0.45f, 0f, -0.35f), hp + V(0.3f, 0f, 0.45f), hp + V(-0.3f, 0f, 0.45f), Bronze, below);
            // the walls along the quay's edge either side of the steps
            foreach (int s in Sides)
            {
                b.Box(V(s * (QuayFrom + QuayTo) / 2f, G + 0.45f, -NagaHold.CourtDeep + 0.1f), V(QuayTo - QuayFrom, 0.9f, 0.8f), Stone);
                b.Box(V(s * (QuayFrom + QuayTo) / 2f, G + 0.98f, -NagaHold.CourtDeep + 0.1f), V(QuayTo - QuayFrom + 0.2f, 0.2f, 1.05f), StoneL);
            }
            for (int i = 0; i < Bowls.Length; i++) Bowl(b, Bowls[i].At, Bowls[i].Size, 41 + i * 5);
        }

        /// <summary>The steps down from the quay to the reef (each tread over the slope of the rock under it), a serpent lying
        /// along either side of them on posts, reared at the top with her hood spread, her tail curled at the foot.</summary>
        public static void Steps(MeshBuilder b)
        {
            const float top = -NagaHold.CourtDeep - 1.5f, slope = NagaHold.StairSlope, apron = -NagaHold.ApronDepth, foot = NagaHold.StairFoot;
            b.Box(V(0f, G + Paving - 0.3f, -NagaHold.CourtDeep - 1.12f), V(2f * NagaHold.StairHalf, 0.6f, 0.76f), Pale, bottom: false);
            const float rise = 0.3f, tread = rise / slope;
            float z = top, y = G;
            for (int k = 0; y > apron + 0.01f; k++)
            {
                b.Box(V(0f, y - 0.5f + Paving, z - tread / 2f), V(2f * NagaHold.StairHalf, 1f, tread), Shade(Pale, (H(3, k) - 0.5f) * 0.06f), bottom: false);
                z -= tread; y = Mathf.Max(apron, y - rise);
            }
            static float Tread(float zz) => Mathf.Max(apron, G - (top - zz) * slope);
            foreach (int s in Sides)
            {
                float x = s * RailX;
                var way = new List<Section>
                {
                    Sec(x + s * 1.6f, apron + 0.6f, foot - 2.2f, 0.08f, 0f, 1f, 0f), Sec(x + s * 1.4f, apron + 0.7f, foot - 3.6f, 0.25f, 0f, 1f, 0f), Sec(x, apron + 0.9f, foot - 3.4f, 0.42f, 0f, 1f, 0f), Sec(x, apron + 1.1f, foot - 0.5f, 0.52f, 0f, 1f, 0f),
                };
                foreach (float zz in new[] { foot + 3f, top - 4f, top - 0.6f }) way.Add(Sec(x, Tread(zz) + 1.15f, zz, 0.56f, 0f, 1f, 0.3f));
                way.Add(Sec(x, G + 2.4f, -NagaHold.CourtDeep + 0.5f, 0.56f, 0f, 0.4f, 1f));
                way.Add(Sec(x, G + 4.6f, -NagaHold.CourtDeep + 0.3f, 0.52f, 0f, 0f, 1f));
                way.Add(Sec(x, G + 5.9f, -NagaHold.CourtDeep - 0.3f, 0.46f, 0f, 0.5f, 1f));
                Body(b, GreatSerpent.Spline(way, r => Mathf.Max(0.45f, 0.95f * r)), 20 + s, 7, 0.5f);
                for (int i = 0; i < 4; i++) { float zz = top - 2.5f - i * 3.2f; b.Box(V(x, Tread(zz) + 0.3f, zz), V(0.8f, 1f, 0.8f), StoneD); }
                using (b.PushXf(V(x, 0f, -NagaHold.CourtDeep - 0.1f))) CobraHood(b, G + 2.9f, G + 6.9f, 1.75f, 0.35f, 30 + s, false);
                using (b.PushXf(Turn(V(x, G + 5.9f, -NagaHold.CourtDeep - 0.7f), Vector3.Right, -12f))) Head(b, V(0.5f, 0.5f, 0.5f), 60 + s, 22f, fine: false);
            }
        }

        /// <summary>The avenue's flagstones on the reef.</summary>
        public static void Slabs(MeshBuilder b, NagaPlan plan)
        {
            for (int i = 0; i < plan.Slabs.Count; i++)
            {
                var s = plan.Slabs[i];
                using (b.PushXf(V(s.X, s.Y, s.Z), Mathf.RadToDeg(s.Turn)))
                    b.Box(Vector3.Zero, V(2f * s.HalfW, 0.24f, 2f * s.HalfD), Shade(Pale.Lerp(Wet, 0.2f + 0.3f * H(81, i)), (H(82, i) - 0.5f) * 0.1f), bottom: false);
            }
        }

        // ---------------------------------------------------------------- the fortress over the court (over the sea)

        /// <summary>A temple tower: a battered foot to over the ground, a drum with slit windows, tiers drawing in like a lotus
        /// bud, each a drum under a ledge of upturned fins, petals at the top round a pearl.</summary>
        public static void Tower(MeshBuilder b, NagaTower t, int seed, float pearl = 0f, int sides = 16)
        {
            using var at = b.PushXf(V(t.X, 0f, t.Z));
            float r = t.R, b0 = t.Base, body = t.Body, top = t.Top;
            static float Rip(int j) => j % 2 == 1 ? 1f : 0.9f;
            Color[] foot = { StoneK, StoneD, StoneL, StoneL, Stone, Stone }, tier = { StoneD, StoneL, ScaleL, StoneD, Stone };
            b.Turned(Vector3.Zero, new Vector2[] { new(r * 1.28f, t.Foot), new(r * 1.12f, b0 + 0.8f), new(r * 1.18f, b0 + 1f), new(r * 1.18f, b0 + 1.5f), new(r, b0 + 1.8f), new(r * 0.97f, body) }, Stone, sides, 0.3f, seed, i => foot[i], Rip);
            // the slits round the drum
            const int nw = 8;
            float wh = Mathf.Min(5f, r * 0.75f), y = b0 + 2.8f;
            for (int k = 0; k < 3 && y + wh < body - 0.4f; k++, y += wh * 1.35f)
                for (int j = k % 2; j < nw; j += 2)
                {
                    float a = Mathf.Tau * (j + 0.25f) / nw, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    using (b.PushXf(V(c * r * 0.955f, y, s * r * 0.955f), YawOut(c, s))) EyeSlit(b, wh * 0.26f, wh, 0.05f * r);
                }
            float tot = 0f;
            for (int i = 0; i < t.Tiers; i++) tot += Mathf.Pow(0.87f, i);
            y = body;
            for (int i = 0; i < t.Tiers; i++)
            {
                float h = (top - body) * Mathf.Pow(0.87f, i) / tot, q0 = t.At(y), q1 = t.At(y + h);
                b.Turned(Vector3.Zero, new Vector2[] { new(q0 * 0.97f, y), new(q0 * 1.2f, y + h * 0.1f), new(q0 * 1.22f, y + h * 0.22f), new(q0 * 0.95f, y + h * 0.3f), new(q1 * 0.98f, y + h) }, Stone, sides, 0.3f, seed + 10 + i, q => tier[q], Rip);
                for (int j = 0; j < 8; j++)
                {
                    float a = Mathf.Tau * (j + 0.25f) / 8f, c = Mathf.Cos(a), s = Mathf.Sin(a), q = q0 * 1.12f;
                    using (b.PushXf(V(c * q, y + h * 0.22f, s * q), YawOut(c, s))) Antefix(b, q0 * 0.62f, h * 0.52f);
                    if (h <= 2.4f || q0 <= 2f || j % 2 != i % 2) continue;
                    q = (q0 * 0.95f + q1) * 0.5f * 0.945f + 0.05f;
                    using (b.PushXf(V(c * q, y + h * 0.4f, s * q), YawOut(c, s))) EyeSlit(b, h * 0.15f, h * 0.5f, 0.035f * r);
                }
                y += h;
            }
            // the bud: two rounds of petals about the pearl
            float pr = pearl > 0f ? pearl : r * 0.2f, e = r * 0.26f;
            b.Turned(Vector3.Zero, new Vector2[] { new(e, top), new(e * 1.5f, top + pr * 0.5f), new(e * 0.9f, top + pr * 0.8f) }, StoneL, 12, 0.3f, seed + 30);
            for (int rnd = 0; rnd < 2; rnd++)
                for (int j = 0; j < 8; j++)
                {
                    float a = Mathf.Tau * (j + 0.5f * rnd) / 8f, oy = top + pr * 0.4f;
                    Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), w = V(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * pr * 0.5f;
                    Vector3 p0 = o * e * 0.8f + V(0f, oy, 0f), p1 = o * (pr * (1.45f + 0.35f * rnd)) + V(0f, oy + pr * (1f - 0.3f * rnd), 0f), tip = o * (pr * (1.15f + 0.95f * rnd)) + V(0f, oy + pr * (2.2f - 0.9f * rnd), 0f);
                    var col = rnd == 1 ? Bronze : ScaleL;
                    Both(b, p0, p1 - w, p1 + w, col.Darkened(0.12f), col.Darkened(0.2f)); Both(b, p1 - w, tip, p1 + w, col, col.Darkened(0.12f));
                }
            PearlAt(b, V(0f, top + pr * 1.75f, 0f), pr);
        }

        /// <summary>A stretch of a ward's wall: solid back Skirt from its face (its top is the walk), leaning in from a dark foot,
        /// a frieze of hanging scales under a ledge, a serpent's body on posts for a railing, a fang of stone up its middle that
        /// bends out over it, slit windows either side in rows over the ground before it.</summary>
        public static void Wall(MeshBuilder b, NagaWall w, int seed)
        {
            float L = Mathf.Sqrt((w.X1 - w.X0) * (w.X1 - w.X0) + (w.Z1 - w.Z0) * (w.Z1 - w.Z0)), foot = w.Foot, y = w.Y;
            using var at = b.PushXf(V(w.X0, 0f, w.Z0), YawOut(w.Nx, w.Nz));
            const float e = 0.06f, skirt = NagaHold.Skirt;
            float walk = y + WalkUp, h = y - foot, bat = Mathf.Min(1.5f, h * 0.09f), mid = foot + h * 0.3f;
            var inside = V(L / 2f, (foot + y) / 2f, skirt / 2f);
            Quad(b, V(0f, foot, -bat), V(L, foot, -bat), V(L, mid, -bat * 0.55f), V(0f, mid, -bat * 0.55f), StoneD, inside);
            Quad(b, V(0f, mid, -bat * 0.55f), V(L, mid, -bat * 0.55f), V(L, walk, 0f), V(0f, walk, 0f), Stone, inside);
            Quad(b, V(0f, walk, 0f), V(L, walk, 0f), V(L, walk, skirt), V(0f, walk, skirt), Stone, inside);
            foreach (float x in new[] { e, L - e }) Quad(b, V(x, foot, -bat), V(x, walk, 0f), V(x, walk, skirt), V(x, foot, skirt), Stone, inside);
            b.Box(V(L / 2f, y - 0.1f, -0.2f), V(L, 0.45f, 0.7f), StoneL);
            int m = Math.Max(3, Mathf.RoundToInt(L / 1.05f));
            for (int i = 0; i < m; i++)
                for (int row = 0; row < 2; row++)
                {
                    float x = (i + 0.5f + 0.5f * row) * L / m, yy = y - 0.5f - row * 0.62f, hw = 0.5f * L / m;
                    if (x > L - 0.3f) continue;
                    Tri(b, V(x - hw, yy + 0.2f, -0.34f), V(x + hw, yy + 0.2f, -0.34f), V(x, yy - 0.95f, -0.46f), (i + row) % 2 == 1 ? ScaleL : Scale, V(x, yy, 3f));
                }
            for (int i = 0; i < 3; i++) b.Box(V((i + 0.5f) * L / 3f, walk + 0.35f, 0.1f), V(0.5f, 0.8f, 0.5f), StoneD, bottom: false);
            var rail = new List<Section>();
            int n = Math.Max(2, Mathf.RoundToInt(L / 1.1f));
            for (int i = 0; i <= n; i++) rail.Add(Sec(L * i / n, walk + 1f, 0.1f, 0.42f, 0f, 1f, 0f));
            Body(b, rail, seed, 6, 0f);
            Horn(b, new[] { V(L / 2f, foot, -bat - 0.3f), V(L / 2f, foot + h * 0.5f, -bat * 0.5f - 0.5f), V(L / 2f, y - 0.4f, -0.7f), V(L / 2f, y + 2f, -1.1f), V(L / 2f, y + 3.6f, -2.4f) }, h > 8f ? 1f : 0.7f, StoneL, seed + 1);
            if (y - w.High <= 6f) return;
            for (float row = y - 5.6f; row > w.High + 1.2f; row -= 6f)
                foreach (float x in new[] { L * 0.22f, L * 0.78f })
                    using (b.PushXf(V(x, row, -0.62f))) EyeSlit(b, 0.95f, 3.3f);
        }

        static readonly (float Out, float Up)[] Vault = { (1f, 0f), (1.1f, 0.1f), (1.03f, 0.3f), (0.84f, 0.34f), (0.88f, 0.44f), (0.72f, 0.62f), (0.5f, 0.66f), (0.5f, 0.76f), (0.22f, 0.93f), (0f, 1f) };

        /// <summary>A shrine on a ward: ribs between its bays, a slit window in each, a vault of three ribbed swells of scales
        /// that comes to a ridge with fins like a serpent's back, a great eye in the gable at either end.</summary>
        public static void Shrine(MeshBuilder b, NagaShrine a, int seed)
        {
            using var at = b.PushXf(V(a.X, a.Y, a.Z));
            float hl = a.HalfL, hd = a.HalfD, wall = a.Wall, roof = a.Roof;
            b.Box(V(0f, (wall - 1f) / 2f, 0f), V(2f * hl, wall + 1f, 2f * hd), Stone, bottom: false);
            b.Box(V(0f, 0.35f, 0f), V(2f * hl + 0.9f, 0.7f, 2f * hd + 0.9f), StoneK, bottom: false);
            b.Box(V(0f, wall - 0.1f, 0f), V(2f * hl + 0.8f, 0.4f, 2f * hd + 0.8f), StoneL);
            int nb = Math.Max(2, Mathf.RoundToInt(2f * hl / 3.4f)), nx = nb * 2;
            float bw = 2f * hl / nb;
            for (int i = 0; i <= nb; i++) Horn(b, new[] { V(-hl + i * bw, 0f, -hd - 0.5f), V(-hl + i * bw, wall * 0.7f, -hd - 0.35f), V(-hl + i * bw, wall + 0.9f, -hd - 0.9f) }, 0.5f, StoneL, seed + i);
            for (int i = 0; i < nb; i++)
                using (b.PushXf(V(-hl + (i + 0.5f) * bw, 1.3f, -hd - 0.02f))) EyeSlit(b, 1.25f, wall - 2.4f);
            Color[] cols = { StoneD, ScaleD, StoneD, Scale, ScaleL, StoneD, Scale, ScaleL, ScaleD };
            for (int i = 0; i + 1 < Vault.Length; i++)
                foreach (int s in Sides)
                    for (int k = 0; k < nx; k++)
                    {
                        float x0 = -hl - 0.3f + (2f * hl + 0.6f) * k / nx, x1 = -hl - 0.3f + (2f * hl + 0.6f) * (k + 1) / nx, p = k % 2 == 1 ? 1f : 0.95f;
                        float z0 = s * hd * Vault[i].Out * p, z1 = s * hd * Vault[i + 1].Out * p, y0 = wall + roof * Vault[i].Up, y1 = wall + roof * Vault[i + 1].Up;
                        Quad(b, V(x0, y0, z0), V(x1, y0, z0), V(x1, y1, z1), V(x0, y1, z1), Shade(cols[i], (H(seed + k, i) - 0.5f) * 0.08f), V((x0 + x1) / 2f, wall + roof * 0.2f, 0f));
                    }
            foreach (int s in Sides)
            {
                // the gable, the eye in it, the window under it
                float x = s * (hl + 0.32f);
                var P = new List<Vector3>();
                foreach (var (o, u) in Vault) P.Add(V(x, wall + roof * u, hd * o * 1.04f));
                for (int i = Vault.Length - 2; i >= 0; i--) P.Add(V(x, wall + roof * Vault[i].Up, -hd * Vault[i].Out * 1.04f));
                for (int k = 0; k + 1 < P.Count; k++) Tri(b, V(x, wall, 0f), P[k], P[k + 1], StoneD, V(0f, wall, 0f));
                using (b.PushXf(V(s * (hl + 0.36f), wall + roof * 0.3f, 0f), YawOut(s, 0f)))
                using (b.PushXf(Turn(Vector3.Zero, Vector3.Back, 90f)))
                using (b.PushXf(V(0f, -hd * 0.62f, 0f))) EyeSlit(b, hd * 0.55f, hd * 1.24f, 0.2f, true);
                using (b.PushXf(V(s * hl, 1.2f, 0f), YawOut(s, 0f))) EyeSlit(b, 1.3f, wall - 2.2f);
            }
            for (int k = 0; k < nx; k++)
            {
                float x = -hl + 2f * hl * (k + 0.5f) / nx;
                foreach (int s in Sides) Tri(b, V(x - 0.45f, wall + roof - 0.1f, s * 0.12f), V(x + 0.45f, wall + roof - 0.1f, s * 0.12f), V(x + 0.5f, wall + roof + 1.3f, 0f), Fin, V(x, wall + roof, -s * 2f));
            }
        }
    }
}
