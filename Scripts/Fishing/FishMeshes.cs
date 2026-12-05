// The meshes of fishing: the rod (straight, and bent by a fish on the line), the float, and the fish, each built from its
// species' few numbers (Model/FishSpecies.cs: how deep and wide, the tail's fork, the fin on its back, whiskers, colours,
// marks). Smooth and rounded like the animals. A fish is one metre long here (nose at z = -0.5, tail tips at +0.5) and
// scaled to the size it is shown at (ShowLen). Sketched in Blender first: tools/blender_sketch/fishing.py mirrors this file.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Fishing
{
    public static class FishMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static readonly Color Ink = C("#2a2320"), White = C("#fbf7ee");

        // ---------------------------------------------------------------- the rod

        /// <summary>The hand holds the rod at its origin; the pole runs up +Y from the butt (y = -RodButt) to the tip. A
        /// fish on the line bends it toward -Z (bend: radians at the tip).</summary>
        public const float RodLen = 1.75f, RodButt = 0.14f;
        /// <summary>The rod comes in a few bends (meshes): level 0 straight .. BendLevels - 1.</summary>
        public const int BendLevels = 5;
        public const float BendStep = 0.22f;

        public static Vector3[] RodSpine(float bend, int n = 10)
        {
            var pts = new Vector3[n + 1];
            float y = -RodButt, z = 0f;
            pts[0] = V(0, y, 0);
            for (int k = 0; k < n; k++)
            {
                float a = bend * Mathf.Pow((k + 0.5f) / n, 2f);
                y += Mathf.Cos(a) * RodLen / n; z -= Mathf.Sin(a) * RodLen / n;
                pts[k + 1] = V(0, y, z);
            }
            return pts;
        }

        /// <summary>Where the line is tied on, in the rod's space.</summary>
        public static Vector3 RodTip(float bend) => RodSpine(bend)[^1];

        static readonly Mesh[] rods = new Mesh[BendLevels];

        public static Mesh Rod(int level)
        {
            level = Math.Clamp(level, 0, BendLevels - 1);
            if (rods[level] != null) return rods[level];
            Color wood = C("#b98a52"), grip = C("#6b4129"), cord = C("#e9d9b0");
            var b = new MeshBuilder();
            var pts = RodSpine(level * BendStep);
            int n = pts.Length - 1;
            for (int k = 0; k < n; k++)
            {
                float ra = 0.03f - 0.019f * Mathf.Pow(k / (float)n, 0.8f), rb = 0.03f - 0.019f * Mathf.Pow((k + 1) / (float)n, 0.8f);
                b.Cylinder(pts[k], pts[k + 1], ra, rb, k % 2 == 0 ? wood : wood.Lightened(0.06f), 6, k == 0, k == n - 1);
            }
            b.Sphere(V(0, -RodButt - 0.005f, 0), 0.042f, grip.Darkened(0.1f), 5, 8);                 // a knob on the butt
            b.Cylinder(V(0, -0.1f, 0), V(0, 0.13f, 0), 0.037f, 0.034f, grip, 8);                    // the grip, wound with cord
            foreach (float y in new[] { -0.085f, 0.115f }) b.Cylinder(V(0, y - 0.014f, 0), V(0, y + 0.014f, 0), 0.041f, 0.041f, cord, 8);
            b.Sphere(pts[^1], 0.02f, cord, 4, 6);                                                    // the knot the line is tied with
            return rods[level] = b.ToMesh();
        }

        // ---------------------------------------------------------------- the float: red on top, white below, floating at y = 0

        public const float BobberR = 0.075f;
        static Mesh bobber;

        public static Mesh Bobber()
        {
            if (bobber != null) return bobber;
            var red = C("#e0453a");
            float r = BobberR;
            var b = new MeshBuilder();
            b.Ellipsoid(Vector3.Zero, V(r * 0.985f, r * 1.12f, r * 0.985f), White, 8, 12);
            b.Ellipsoid(Vector3.Zero, V(r, r * 1.14f, r), red, 5, 12, 0.02f);
            b.Cylinder(V(0, r, 0), V(0, r + 0.13f, 0), 0.011f, 0.008f, White, 5, false, false);      // the stick one watches
            b.Sphere(V(0, r + 0.14f, 0), 0.024f, red, 4, 8);
            b.Cylinder(V(0, -r * 1.1f, 0), V(0, -r * 1.1f - 0.03f, 0), 0.008f, 0.008f, C("#4d4f57"), 5);
            return bobber = b.ToMesh();
        }

        // ---------------------------------------------------------------- fish

        /// <summary>How long a fish is shown (metres): the small ones bigger than life, so one sees what one caught.</summary>
        public static float ShowLen(float cm) => 0.32f + 0.0062f * cm;

        // the body from nose (t = 0) to the root of the tail (t = 1): t, how deep, how wide, as fractions of the fattest
        static readonly float[][] Body =
        {
            new[] { 0.00f, 0.22f, 0.30f }, new[] { 0.10f, 0.64f, 0.80f }, new[] { 0.25f, 0.93f, 1.00f }, new[] { 0.40f, 1.00f, 0.95f },
            new[] { 0.60f, 0.86f, 0.72f }, new[] { 0.80f, 0.52f, 0.42f }, new[] { 0.93f, 0.27f, 0.20f }, new[] { 1.00f, 0.21f, 0.13f },
        };
        const float BodyLen = 0.78f, Nose = -0.5f;
        /// <summary>A fish is drawn a little fatter than its species says: it reads better.</summary>
        const float Chub = 1.3f;
        const int Rows = 22, Seg = 16;

        /// <summary>Catmull-Rom through rows of numbers: n + 1 rows.</summary>
        static float[][] Smooth(float[][] keys, int n)
        {
            int m = keys.Length;
            var o = new float[n + 1][];
            for (int k = 0; k <= n; k++)
            {
                float u = k / (float)n * (m - 1);
                int i = Math.Min((int)u, m - 2);
                float t = u - i;
                float[] p0 = keys[Math.Max(i - 1, 0)], p1 = keys[i], p2 = keys[i + 1], p3 = keys[Math.Min(i + 2, m - 1)];
                o[k] = new float[p1.Length];
                for (int c = 0; c < p1.Length; c++)
                    o[k][c] = 0.5f * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t * t * t);
            }
            return o;
        }

        /// <summary>The body's outline at a point from the nose (0) to the root of the tail (1): how deep and how wide
        /// it is there, as fractions of the fattest (the journal draws its fish from this too).</summary>
        public static (float Deep, float Wide) BodyAt(float t)
        {
            t = Mathf.Clamp(t, 0f, 1f);
            for (int i = 0; i + 1 < Body.Length; i++)
                if (t <= Body[i + 1][0])
                {
                    float f = (t - Body[i][0]) / (Body[i + 1][0] - Body[i][0]);
                    return (Mathf.Lerp(Body[i][1], Body[i + 1][1], f), Mathf.Lerp(Body[i][2], Body[i + 1][2], f));
                }
            return (Body[^1][1], Body[^1][2]);
        }

        static float Hash(int i, int j)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + j * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static readonly Dictionary<string, Mesh> fish = new();

        public static Mesh Fish(FishSpecies s)
        {
            if (fish.TryGetValue(s.Id, out var have)) return have;
            var b = new MeshBuilder();
            Build(b, s);
            return fish[s.Id] = b.ToMesh();
        }

        /// <summary>A flat fin, seen from both sides: a fan from its first point.</summary>
        static void Fin(MeshBuilder b, Vector3[] p, Color[] c)
        {
            var n = (p[1] - p[0]).Cross(p[2] - p[0]).Normalized();
            foreach (float side in new[] { 1f, -1f })
            {
                var v = new int[p.Length];
                for (int i = 0; i < p.Length; i++) v[i] = b.Vert(p[i], n * side, c[i], Vector2.Zero);
                for (int k = 1; k < p.Length - 1; k++) b.Tri(v[0], v[k], v[k + 1]);
            }
        }

        static void Build(MeshBuilder b, FishSpecies s)
        {
            float deep = s.Deep, wide = s.Wide, fork = s.Fork;
            Color back = C(s.Back), side = C(s.Side), belly = C(s.Belly), fins = C(s.Fins), mark = C(s.Mark);
            var rows = Smooth(Body, Rows);
            var path = new Vector3[Rows + 1]; var hd = new float[Rows + 1]; var hw = new float[Rows + 1];
            for (int i = 0; i <= Rows; i++) { path[i] = V(0, 0, Nose + BodyLen * rows[i][0]); hd[i] = deep * 0.5f * rows[i][1]; hw[i] = wide * 0.5f * Chub * rows[i][2]; }
            Color Col(int i, int j)
            {
                float t = rows[i][0], up = Mathf.Sin(Mathf.Tau * j / Seg);
                var c = up > 0.75f ? back : up > 0.3f ? back.Lerp(side, 0.55f) : up > -0.3f ? side : up > -0.75f ? side.Lerp(belly, 0.6f) : belly;
                bool flank = t > 0.15f && t < 0.93f;
                if (s.Marks == FishMarks.Bars && flank && up > -0.3f && (t * 6.5f) % 1f < 0.42f) c = c.Lerp(mark, 0.8f);
                if (s.Marks == FishMarks.Spots && flank && up > -0.3f && Hash(i, j) < 0.2f) c = c.Lerp(mark, 0.85f);
                if (s.Marks == FishMarks.Line && t > 0.14f && up > 0.05f && up < 0.45f) c = c.Lerp(mark, 0.75f);
                return c;
            }
            b.Sweep(path, hw, hd, side, Seg, null, 2.3f, true, Col);
            // (z, half depth, half width) anywhere along the body
            (float Z, float D, float W) At(float t)
            {
                float u = Mathf.Clamp(t, 0f, 1f) * Rows; int i = Math.Min((int)u, Rows - 1); float f = u - i;
                return (Mathf.Lerp(path[i].Z, path[i + 1].Z, f), Mathf.Lerp(hd[i], hd[i + 1], f), Mathf.Lerp(hw[i], hw[i + 1], f));
            }
            var tipc = fins.Darkened(0.12f);
            // the tail: a paddle (fork 0) .. deeply forked (1)
            float zr = Nose + BodyLen - 0.02f, h = Mathf.Max(deep * 0.5f, 0.11f), pd = hd[Rows] * 0.9f;
            float tipZ = 0.5f - 0.03f * (1f - fork), midZ = 0.5f - 0.08f * fork, notch = 0.5f - 0.17f * fork;
            Fin(b, new[] { V(0, 0, zr), V(0, pd, zr), V(0, h, tipZ), V(0, h * 0.5f, midZ), V(0, 0, notch), V(0, -h * 0.5f, midZ), V(0, -h, tipZ), V(0, -pd, zr) },
                new[] { fins, fins, tipc, tipc, tipc, tipc, tipc, fins });
            // the fin on its back (Sail: how high), two under the belly, one at each side
            float sail = s.Sail * deep;
            var (z0, d0, _) = At(0.33f); var (z1, d1, _) = At(0.66f); var (z2, d2, _) = At(0.72f);
            Fin(b, new[] { V(0, d0 - 0.012f, z0), V(0, d0 + sail, z0 + 0.06f), V(0, d1 + sail * 0.5f, z1 - 0.01f), V(0, d2 - 0.012f, z2) }, new[] { fins, tipc, tipc, fins });
            foreach (var (t, ln) in new[] { (0.47f, 0.085f), (0.74f, 0.07f) })
            {
                var (z, d, _) = At(t);
                Fin(b, new[] { V(0, -d + 0.012f, z), V(0, -d - ln * 0.6f, z + ln * 0.75f), V(0, -d + 0.012f, z + ln) }, new[] { fins, tipc, fins });
            }
            {
                var (z, d, w) = At(0.27f);
                foreach (float sx in new[] { -1f, 1f })
                    Fin(b, new[] { V(sx * w * 0.93f, -d * 0.3f, z), V(sx * (w + 0.055f), -d * 0.3f - 0.045f, z + 0.1f), V(sx * w * 0.9f, -d * 0.3f - 0.02f, z + 0.085f) }, new[] { fins, tipc, fins });
            }
            // eyes, and whiskers for those that have them
            {
                var (z, d, w) = At(0.095f);
                const float r = 0.027f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.Sphere(V(sx * (w - r * 0.35f), d * 0.3f, z), r, White, 5, 8);
                    b.Sphere(V(sx * (w - r * 0.35f + r * 0.55f), d * 0.3f, z - r * 0.15f), r * 0.62f, Ink, 4, 8);
                }
            }
            if (s.Whiskers)
                foreach (float sx in new[] { -1f, 1f })
                    b.Tube(new[] { V(sx * 0.018f, -hd[0] * 0.6f, Nose + 0.012f), V(sx * 0.06f, -deep * 0.2f, Nose + 0.02f), V(sx * 0.085f, -deep * 0.36f, Nose + 0.07f) }, 0.006f, back.Darkened(0.2f), 4);
        }

        // ---------------------------------------------------------------- what one sees from the bank

        static Mesh shadowQuad;

        /// <summary>A flat quad one unit long (z: -0.5 the nose .. +0.5 the tail) and one wide, for fish_shadow.gdshader.</summary>
        public static Mesh ShadowQuad()
        {
            if (shadowQuad != null) return shadowQuad;
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            // a strip of rows along the fish, so it follows the water's waves
            const int n = 4;
            for (int i = 0; i < n; i++)
            {
                float v0 = i / (float)n, v1 = (i + 1) / (float)n;
                void P(float u, float v) { st.SetNormal(Vector3.Up); st.SetUV(new Vector2(u, v)); st.AddVertex(new Vector3(u - 0.5f, 0, v - 0.5f)); }
                P(0, v0); P(1, v0); P(1, v1);
                P(0, v0); P(1, v1); P(0, v1);
            }
            return shadowQuad = st.Commit();
        }
    }
}
