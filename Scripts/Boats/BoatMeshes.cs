// The rowboat (sketched in tools/blender_sketch/rowboat.py): a little clinker-built boat, painted outside with a pale
// stripe under the gunwale and bare wood inside, a pointed bow with a stem post and an iron ring, a flat transom at the
// stern, floorboards, the rowing thwart amidships, a seat in the stern and one in the bow, two oarlocks, a coil of rope
// and a bailer. The oars are their own mesh (the boat swings them: Boat.cs), and so is the mooring post on the bank.
// The hull's numbers are Model/Rowing.cs's. Its frame: x starboard, y up, the bow toward -Z; the bottom at y = 0.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using R = Hearthwick.Boats.Model.Rowing;

namespace Hearthwick.Boats
{
    public static class BoatMeshes
    {
        const int Stations = 16, Ribs = 7;
        static readonly Color WoodIn = Palette.Hex("#c8915e"), WoodFloor = Palette.Hex("#b07a4a"), Rail = Palette.Hex("#6b4129"),
            Iron = Palette.Hex("#4d4f57"), Rope = Palette.Hex("#b08a5a"), Stripe = Palette.Hex("#f4ead2"), Tar = Palette.Hex("#3a2a22");
        /// <summary>The hulls' paints (a boat's is picked by its mooring: Paint).</summary>
        public static readonly Color[] Paints = { Palette.Hex("#4f6bd8"), Palette.Hex("#d9553f"), Palette.Hex("#3f9a6a"), Palette.Hex("#e8c25a") };
        public static Color Paint(int index) => Paints[((index * 7 + 1) % Paints.Length + Paints.Length) % Paints.Length];

        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A point across the hull at t (-1 the bow .. 1 the stern), j of Ribs from the keel to the gunwale, on
        /// the starboard side; inset: how far in (the inside of the planks).</summary>
        static Vector3 Section(float t, int j, float inset = 0f)
        {
            float w = Mathf.Max(R.Half(t) - inset, 0f), y0 = R.Bottom(t) + inset, y1 = R.Top(t);
            float a = Mathf.Pi * 0.5f * j / Ribs;
            // (cos of a quarter turn is a hair under 0 in floats: a power of it would be NaN)
            float x = w * Mathf.Pow(Mathf.Max(Mathf.Sin(a), 0f), 0.72f), y = y1 - (y1 - y0) * Mathf.Pow(Mathf.Max(Mathf.Cos(a), 0f), 0.85f);
            return new Vector3(x, y, t * R.HalfLen);
        }

        static Vector3 M(Vector3 p) => new(-p.X, p.Y, p.Z);

        /// <summary>How far out the inside of the hull is at t and height y (0 under its bottom).</summary>
        static float InnerHalf(float t, float y)
        {
            var prev = Section(t, 0, R.Skin);
            if (y <= prev.Y) return 0f;
            for (int j = 1; j <= Ribs; j++)
            {
                var c = Section(t, j, R.Skin);
                if (c.Y >= y) return prev.X + (c.X - prev.X) * (y - prev.Y) / Mathf.Max(c.Y - prev.Y, 1e-6f);
                prev = c;
            }
            return prev.X;
        }

        /// <summary>The boat without its oars.</summary>
        public static MeshBuilder Hull(int index)
        {
            var b = new MeshBuilder();
            var paint = Paint(index);
            Shell(b, paint);
            Fittings(b);
            return b;
        }

        /// <summary>A strip of the hull's surface, smooth across it: grid[i][j] for stations i, rows j0..j1.</summary>
        static void Strip(MeshBuilder b, Vector3[][] g, int j, Color c, bool flip, bool mirror)
        {
            for (int i = 0; i < Stations; i++)
            {
                Vector3 P(int ii, int jj) { var p = g[ii][jj]; return mirror ? M(p) : p; }
                Vector3 N(int ii, int jj)
                {
                    var du = P(Math.Min(ii + 1, Stations), jj) - P(Math.Max(ii - 1, 0), jj);
                    var dv = P(ii, Math.Min(jj + 1, Ribs)) - P(ii, Math.Max(jj - 1, 0));
                    var n = du.Cross(dv);
                    if (mirror) n = -n;
                    if (flip) n = -n;
                    return n.LengthSquared() > 1e-10f ? n.Normalized() : (mirror ? Vector3.Left : Vector3.Right);
                }
                int a = b.Vert(P(i, j), N(i, j), c, Vector2.Zero), d = b.Vert(P(i + 1, j), N(i + 1, j), c, Vector2.Zero);
                int e = b.Vert(P(i + 1, j + 1), N(i + 1, j + 1), c, Vector2.Zero), f = b.Vert(P(i, j + 1), N(i, j + 1), c, Vector2.Zero);
                b.Tri(a, d, e); b.Tri(a, e, f);
            }
        }

        static void Shell(MeshBuilder b, Color paint)
        {
            var outer = new Vector3[Stations + 1][];
            var inner = new Vector3[Stations + 1][];
            for (int i = 0; i <= Stations; i++)
            {
                float t = -1f + 2f * i / Stations;
                outer[i] = new Vector3[Ribs + 1]; inner[i] = new Vector3[Ribs + 1];
                for (int j = 0; j <= Ribs; j++) { outer[i][j] = Section(t, j); inner[i][j] = Section(t, j, R.Skin); }
            }
            // (du x dv of the grid points into the hull: the outside's faces are flipped)
            for (int j = 0; j < Ribs; j++)
            {
                var c = j == Ribs - 1 ? Stripe : j == 0 ? Shade(paint, -0.25f) : Shade(paint, j % 2 == 1 ? -0.08f : 0f);
                var ci = Shade(WoodIn, j % 2 == 1 ? -0.06f : 0f);
                foreach (bool m in new[] { false, true })
                {
                    Strip(b, outer, j, c, true, m);
                    Strip(b, inner, j, ci, false, m);
                }
            }
            // the gunwale's top, from the outer edge to the inner
            for (int i = 0; i < Stations; i++)
                foreach (bool m in new[] { false, true })
                {
                    Vector3 F(Vector3 p) => m ? M(p) : p;
                    b.Quad(F(outer[i][Ribs]), F(inner[i][Ribs]), F(inner[i + 1][Ribs]), F(outer[i + 1][Ribs]), Rail, Vector3.Up);
                }
            // the transom: painted outside, bare inside
            var o = outer[Stations]; var n = inner[Stations];
            var back = new Vector3(0, 0, R.Skin);
            var midO = new Vector3(0, R.Top(1f), R.HalfLen); var midN = new Vector3(0, R.Top(1f), R.HalfLen - R.Skin);
            for (int j = 0; j < Ribs; j++)
                foreach (bool m in new[] { false, true })
                {
                    Vector3 F(Vector3 p) => m ? M(p) : p;
                    b.Triangle(F(o[j]), F(o[j + 1]), midO, Shade(paint, -0.12f), Vector3.Back);
                    b.Triangle(F(n[j] - back), F(n[j + 1] - back), midN, WoodIn, Vector3.Forward);
                }
            foreach (bool m in new[] { false, true })
            {
                Vector3 F(Vector3 p) => m ? M(p) : p;
                b.Quad(F(o[Ribs]), F(n[Ribs] - back), midN, midO, Rail, Vector3.Up);
            }
            // the rail along the gunwale, the stem post up the bow, the keel strip under it all, the bow's ring
            var rail = new List<Vector3>();
            for (int i = 0; i <= Stations; i++) rail.Add(outer[i][Ribs] + new Vector3(0.012f, 0.012f, 0));
            b.Tube(rail, 0.03f, Rail, 5);
            b.Tube(rail.ConvertAll(M), 0.03f, Rail, 5);
            var stem = new List<Vector3>();
            foreach (float t in new[] { -0.7f, -0.85f, -0.95f, -1f }) stem.Add(new Vector3(0, R.Bottom(t), t * R.HalfLen - 0.02f));
            stem.Add(new Vector3(0, R.Top(-1f) + 0.1f, -R.HalfLen - 0.04f));
            b.Tube(stem, 0.04f, Rail, 6);
            var keel = new List<Vector3>();
            for (int i = 1; i <= 10; i++) { float t = -1f + 2f * i / 10f; keel.Add(new Vector3(0, R.Bottom(t) - 0.01f, t * R.HalfLen)); }
            b.Tube(keel, 0.03f, Tar, 5);
            Ring(b, new Vector3(0, R.Top(-1f) - 0.02f, -R.HalfLen + 0.02f), 0.05f, 0.012f, Iron, 10, 5);
        }

        /// <summary>A board across the hull from z0 to z1 with its top at y, as wide as the hull lets it be at each end.</summary>
        static void Slab(MeshBuilder b, float z0, float z1, float y, float thick, Color c, float gap = 0.02f)
        {
            float w0 = InnerHalf(z0 / R.HalfLen, y - thick) - gap, w1 = InnerHalf(z1 / R.HalfLen, y - thick) - gap;
            var v = new[]
            {
                new Vector3(-w0, y - thick, z0), new Vector3(w0, y - thick, z0), new Vector3(w1, y - thick, z1), new Vector3(-w1, y - thick, z1),
                new Vector3(-w0, y, z0), new Vector3(w0, y, z0), new Vector3(w1, y, z1), new Vector3(-w1, y, z1),
            };
            int[][] faces = { new[] { 4, 5, 6, 7 }, new[] { 0, 3, 2, 1 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 1, 2, 6, 5 }, new[] { 3, 0, 4, 7 } };
            var centre = new Vector3(0, y - thick * 0.5f, (z0 + z1) * 0.5f);
            foreach (var f in faces)
            {
                var n = (v[f[1]] - v[f[0]]).Cross(v[f[3]] - v[f[0]]).Normalized();
                if (n.Dot((v[f[0]] + v[f[2]]) * 0.5f - centre) < 0) n = -n;
                b.Quad(v[f[0]], v[f[1]], v[f[2]], v[f[3]], c, n);
            }
        }

        /// <summary>Where along the hull a floorboard at x, w wide, fits at height y: (z0, z1), or null.</summary>
        static (float, float)? PlankSpan(float x, float y, float w)
        {
            int first = -1, last = -1;
            for (int i = 0; i <= 200; i++)
                if (InnerHalf(-1f + i / 100f, y) >= Mathf.Abs(x) + w * 0.5f + 0.01f) { if (first < 0) first = i; last = i; }
            return first < 0 ? null : ((-1f + first / 100f) * R.HalfLen + 0.02f, (-1f + last / 100f) * R.HalfLen - 0.02f);
        }

        static void Fittings(MeshBuilder b)
        {
            for (int k = -2; k <= 2; k++)
            {
                float x = k * 0.13f, y = 0.1f + 0.004f * Mathf.Abs(k);
                if (PlankSpan(x, y - 0.025f, 0.11f) is not (float z0, float z1)) continue;
                b.Box(new Vector3(x, y - 0.0125f, (z0 + z1) * 0.5f), new Vector3(0.11f, 0.025f, z1 - z0), Shade(WoodFloor, k % 2 != 0 ? -0.05f : 0f));
            }
            Slab(b, R.SeatZ - 0.13f, R.SeatZ + 0.13f, R.SeatY, 0.05f, WoodIn);
            Slab(b, R.SternZ - 0.14f, R.HalfLen - R.Skin, 0.34f, 0.05f, WoodIn);
            Slab(b, -1.1f, -0.88f, 0.37f, 0.05f, WoodIn);
            // the oarlocks: a block on the gunwale and a fork of iron
            foreach (int sx in new[] { -1, 1 })
            {
                float t = R.LockZ / R.HalfLen, x = sx * (R.Half(t) + 0.01f), y = R.Top(t);
                b.Box(new Vector3(x, y + 0.03f, R.LockZ), new Vector3(0.08f, 0.06f, 0.16f), Rail);
                b.Cylinder(new Vector3(x, y + 0.06f, R.LockZ), new Vector3(x, y + 0.1f, R.LockZ), 0.012f, 0.012f, Iron, 6);
                b.Tube(new[] { new Vector3(x, y + 0.16f, R.LockZ - 0.045f), new Vector3(x, y + 0.1f, R.LockZ - 0.04f), new Vector3(x, y + 0.085f, R.LockZ),
                    new Vector3(x, y + 0.1f, R.LockZ + 0.04f), new Vector3(x, y + 0.16f, R.LockZ + 0.045f) }, 0.011f, Iron, 5);
            }
            // a coil of rope in the bow, a bailer
            Ring(b, new Vector3(0, 0.2f, -1.0f), 0.09f, 0.025f, Rope, 10, 4);
            Ring(b, new Vector3(0, 0.23f, -1.0f), 0.07f, 0.025f, Rope, 10, 4);
            b.Cylinder(new Vector3(-0.22f, 0.1f, 0.62f), new Vector3(-0.22f, 0.2f, 0.62f), 0.07f, 0.085f, Palette.Hex("#8a6a4a"), 10);
        }

        /// <summary>An oar, from its handle (the origin) out along +x to its blade's tip; the blade is wide along z and
        /// thin along y (upright in the water when z points up), its end painted the boat's colour.</summary>
        public static MeshBuilder Oar(int index)
        {
            var b = new MeshBuilder();
            b.Cylinder(Vector3.Zero, new Vector3(R.Grip, 0, 0), 0.024f, 0.024f, Rail, 8);
            b.Cylinder(new Vector3(R.Grip, 0, 0), new Vector3(R.Oar - R.Blade, 0, 0), 0.028f, 0.022f, WoodIn, 8);
            b.Cylinder(new Vector3(R.Inboard - 0.04f, 0, 0), new Vector3(R.Inboard + 0.04f, 0, 0), 0.034f, 0.034f, Palette.Hex("#e7dcc0"), 8);
            var pts = new (float X, float W)[9];
            for (int i = 0; i < 9; i++)
            {
                float u = i / 8f, x = R.Oar - R.Blade + u * R.Blade, w = 0.025f + 0.055f * Mathf.Min(1f, u * 2.2f);
                if (u > 0.82f) w *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.82f) / 0.18f, 2f))) * 0.9f + 0.1f;
                pts[i] = (x, w);
            }
            var tip = Paint(index);
            for (int i = 0; i < 8; i++)
            {
                var (x0, w0) = pts[i]; var (x1, w1) = pts[i + 1];
                var c = i >= 5 ? tip : WoodIn;
                foreach (float sy in new[] { -1f, 1f })
                    b.Quad(new Vector3(x0, sy * 0.009f, -w0), new Vector3(x1, sy * 0.009f, -w1), new Vector3(x1, sy * 0.009f, w1), new Vector3(x0, sy * 0.009f, w0), c, new Vector3(0, sy, 0));
                foreach (float sz in new[] { -1f, 1f })
                    b.Quad(new Vector3(x0, -0.009f, sz * w0), new Vector3(x1, -0.009f, sz * w1), new Vector3(x1, 0.009f, sz * w1), new Vector3(x0, 0.009f, sz * w0), c, new Vector3(0, 0, sz));
            }
            return b;
        }

        /// <summary>The mooring post on the bank, a rope wound round it (its foot at the origin, sunk a little).</summary>
        public static MeshBuilder Post()
        {
            var b = new MeshBuilder();
            b.Cylinder(new Vector3(0, -0.3f, 0), new Vector3(0, 0.85f, 0), 0.09f, 0.08f, Rail, 8);
            b.Cylinder(new Vector3(0, 0.85f, 0), new Vector3(0, 0.9f, 0), 0.08f, 0.05f, Shade(Rail, -0.15f), 8);
            for (int k = 0; k < 3; k++) Ring(b, new Vector3(0, 0.55f + k * 0.05f, 0), 0.095f, 0.02f, Rope, 10, 4);
            return b;
        }

        /// <summary>The rope from the post to the bow's ring, sagging (in the post's frame: from its top to `to`).</summary>
        public static MeshBuilder MooringRope(Vector3 to)
        {
            var b = new MeshBuilder();
            var from = new Vector3(0, 0.6f, 0);
            var pts = new List<Vector3>();
            float len = from.DistanceTo(to);
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                pts.Add(from.Lerp(to, t) + Vector3.Down * (4f * t * (1f - t) * (0.12f + 0.06f * len)));
            }
            b.Tube(pts, 0.018f, Rope, 5);
            return b;
        }

        /// <summary>Where the rope is tied at the bow (boat frame).</summary>
        public static Vector3 BowRing => new(0, R.Top(-1f) - 0.02f, -R.HalfLen + 0.02f);

        static void Ring(MeshBuilder b, Vector3 c, float r, float tr, Color col, int seg = 16, int tseg = 6)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= seg; i++) { float a = Mathf.Tau * i / seg; pts.Add(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
            b.Tube(pts, tr, col, tseg, false);
        }
    }
}
