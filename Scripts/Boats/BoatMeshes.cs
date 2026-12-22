// The rowboat (sketched in tools/blender_sketch/rowboat.py, dressed in shorelook.py): a little clinker-built boat, its
// strakes lapping over one another, painted outside with a pale strake under the gunwale and bare wood and ribs inside; a
// stem that curls round a gilt ball with an eye painted either side of it, rope fenders in swags along the rail, a flat
// transom with a flower at the stern, floorboards, thwarts on their knees, a striped cushion on the stern seat, two brass
// oarlocks, a coil of rope, a bailer and a lantern on a crook (lit at night). The oars are their own mesh (the boat swings them: Boat.cs), and so is the mooring post on the bank.
// The hull's numbers are Model/Rowing.cs's. Its frame: x starboard, y up, the bow toward -Z; the bottom at y = 0.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Building.PropMeshes;
using R = Hearthwick.Boats.Model.Rowing;

namespace Hearthwick.Boats
{
    public static class BoatMeshes
    {
        const int Ribs = 7;
        static readonly Color WoodIn = Palette.Hex("#c8915e"), WoodFloor = Palette.Hex("#b07a4a"), Rail = Palette.Hex("#6b4129"),
            Iron = Palette.Hex("#4d4f57"), Rope = Palette.Hex("#b08a5a"), Stripe = Palette.Hex("#f4ead2"), Tar = Palette.Hex("#3a2a22"), Brass = Palette.Hex("#e3b54e");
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
            Furnish(b, paint);
            return b;
        }

        /// <summary>A point of the outside at t, a of the quarter turn from the keel (0) to the gunwale (1), pushed out by `outward`
        /// (which dies away toward the stem).</summary>
        static Vector3 Side(float t, float a, float outward = 0f, float inset = 0f)
        {
            float w = Mathf.Max(R.Half(t) - inset, 0f), y0 = R.Bottom(t) + inset, y1 = R.Top(t), q = Mathf.Pi * 0.5f * a;
            float x = w * Mathf.Pow(Mathf.Max(Mathf.Sin(q), 0f), 0.72f), y = y1 - (y1 - y0) * Mathf.Pow(Mathf.Max(Mathf.Cos(q), 0f), 0.85f);
            return new Vector3(Mathf.Max(0f, x + outward * Mathf.Clamp((1f + t) * 6f, 0.2f, 1f)), y, t * R.HalfLen);
        }

        static void Shell(MeshBuilder b, Color paint)
        {
            const int Strakes = 6;
            int st = N(20, 12);
            float T(int i) => -1f + 2f * i / st;
            foreach (bool m in new[] { false, true })
            {
                Vector3 F(Vector3 p) => m ? M(p) : p;
                for (int j = 0; j < Strakes; j++)
                {
                    float a0 = j / (float)Strakes, a1 = (j + 1f) / Strakes;
                    var col = j == Strakes - 1 ? Stripe : Shade(paint, j switch { 0 => -0.22f, 1 => -0.04f, 2 => -0.1f, 3 => 0.02f, _ => -0.05f });
                    // (each strake's lower edge stands out over the next one down, a dark line under it)
                    float lap = Rich ? 0.017f : 0f;
                    using (b.Of(Finish.Wood))
                    {
                        // (rows along the boat: the grain runs with the planks)
                        int top = Rich ? 2 : 1; var g = new Vector3[st + 1, top + 1];
                        for (int i = 0; i <= st; i++)
                        {
                            float t = T(i);
                            g[i, 0] = F(Side(t, a0, j == 0 ? 0f : lap));
                            if (Rich) g[i, 1] = F(Side(t, (a0 + a1) / 2f, lap * 0.6f));
                            g[i, top] = F(Side(t, a1));
                        }
                        b.Grid(g, col, inside: (i, _) => new Vector3(0, R.Top(T(i)), T(i) * R.HalfLen));
                        if (Rich && j > 0)
                        {
                            var u = new Vector3[2, st + 1];
                            for (int i = 0; i <= st; i++) { u[0, i] = F(Side(T(i), a0, lap)); u[1, i] = F(Side(T(i), a0, -0.002f)); }
                            b.Grid(u, Shade(paint, -0.45f), inside: (_, i) => u[0, i] + Vector3.Up);
                        }
                        // (the inside's planks, narrower and bare)
                        int nr = N(2, 1); var n = new Vector3[st + 1, nr + 1];
                        for (int i = 0; i <= st; i++) for (int k = 0; k <= nr; k++) n[i, k] = F(Side(T(i), a0 + (a1 - a0) * k / nr, 0f, R.Skin));
                        b.Grid(n, Shade(WoodIn, j % 2 == 1 ? -0.1f : 0f), inside: (i, k) => n[i, k] + F(new Vector3(1f, -1.2f, 0)));
                    }
                }
                // the rail over it all, a gilt line under it, rope fenders in swags with a gilt stop at every tie
                var rail = new Vector3[st + 1];
                for (int i = 0; i <= st; i++) rail[i] = F(Side(T(i), 1f) + new Vector3(-0.012f, 0.012f, 0));
                using (b.Of(Finish.Wood)) b.Sweep(rail, Same(0.036f, st + 1), Same(0.024f, st + 1), Rail, N(8, 5));
                if (!Rich) continue;
                b.Tube(Array.ConvertAll(rail, p => p + F(new Vector3(0.028f, -0.03f, 0))), 0.01f, Brass, 5);
                const int Swags = 5, Per = 6;
                var rope = new Vector3[Swags * Per + 1];
                for (int i = 0; i < rope.Length; i++) { float t = -0.8f + 1.6f * i / (rope.Length - 1); rope[i] = F(Side(t, 1f) + new Vector3(0.024f, -0.05f - 0.06f * Mathf.Abs(Mathf.Sin(Mathf.Pi * i / Per)), 0)); }
                b.Rope(rope, 0.017f, Rope, 6);
                for (int i = 0; i < rope.Length; i += Per) b.Sphere(rope[i], 0.026f, Brass, 5, 8);
                // the ribs
                using (b.Of(Finish.Wood))
                    foreach (float t in new[] { -0.62f, -0.36f, -0.14f, 0.14f, 0.36f, 0.6f, 0.82f })
                    {
                        var rib = new Vector3[5];
                        for (int k = 0; k < 5; k++) rib[k] = F(Side(t, 0.14f + 0.21f * k, 0f, R.Skin + 0.006f));
                        b.Sweep(rib, Same(0.02f, 5), Same(0.012f, 5), WoodFloor, 5, roundCaps: false);
                    }
                // an eye at the bow, a gilt scroll behind it
                {
                    Vector3 p = Side(-0.72f, 0.74f), e = Side(-0.64f, 0.74f), g = Side(-0.8f, 0.74f), h = Side(-0.72f, 0.82f);
                    Vector3 u = F(g - e).Normalized(), n = u.Cross(F(h) - F(p)).Normalized(); if (n.X * (m ? -1f : 1f) < 0f) n = -n;
                    var v = n.Cross(u); if (v.Y < 0f) v = -v;
                    Shack.ShackDress.Eye(b, F(p) + n * 0.015f, u, v, n, 0.058f, Palette.Hex("#2f7f9a"));
                    b.Scroll(F(Side(-0.48f, 0.72f)) + n * 0.02f, -u, Vector3.Up, 0.05f, 0.009f, 3f, 1.2f, 0.011f, Brass, 14, 4);
                }
            }
            // the transom: painted outside with a flower in a moulding, bare inside
            {
                int k = N(8, 5); var o = new Vector3[k * 2 + 1]; var n = new Vector3[k * 2 + 1];
                for (int i = -k; i <= k; i++)
                {
                    float a = Mathf.Abs(i) / (float)k; Vector3 p = Side(1f, a), q = Side(1f, a, 0f, R.Skin);
                    o[i + k] = i < 0 ? M(p) : p; n[i + k] = (i < 0 ? M(q) : q) - new Vector3(0, 0, R.Skin);
                }
                b.Fan(Shade(paint, -0.1f), Vector3.Back, o); b.Fan(WoodIn, Vector3.Forward, n);
                float top = R.Top(1f), w = R.Half(1f);
                using (b.Of(Finish.Wood)) b.Sweep(new[] { new Vector3(-w - 0.01f, top + 0.012f, R.HalfLen - 0.015f), new Vector3(0, top + 0.05f, R.HalfLen - 0.015f), new Vector3(w + 0.01f, top + 0.012f, R.HalfLen - 0.015f) }, Same(0.034f, 3), Same(0.028f, 3), Rail, N(8, 5), new[] { Vector3.Up });
                b.Fan(Shade(paint, -0.1f), Vector3.Back, [new Vector3(-w, top, R.HalfLen), new Vector3(w, top, R.HalfLen), new Vector3(0, top + 0.045f, R.HalfLen)]);
                b.Fan(WoodIn, Vector3.Forward, [new Vector3(-w, top, R.HalfLen - R.Skin), new Vector3(w, top, R.HalfLen - R.Skin), new Vector3(0, top + 0.045f, R.HalfLen - R.Skin)]);
                if (Rich)
                {
                    b.Sweep(Array.ConvertAll(o, p => p + new Vector3(0, 0, 0.004f)), Same(0.016f, o.Length), Same(0.012f, o.Length), Stripe, 5, new[] { Vector3.Back });
                    Rosette(b, new Vector3(0, top - 0.13f, R.HalfLen + 0.008f), Vector3.Right, Vector3.Back, 0.07f, Brass, Stripe, 8);
                    foreach (int s in Sides) b.Scroll(new Vector3(s * 0.12f, top - 0.14f, R.HalfLen + 0.01f), Vector3.Right * s, Vector3.Up, 0.036f, 0.007f, 2.6f, 1.2f, 0.009f, Brass, 12, 4);
                }
            }
            // the stem: up from the keel and back round a gilt ball; the keel, the bow's ring
            {
                float yt = R.Top(-1f), yb = R.Bottom(-1f); var tip = new Vector3(0, yt + 0.145f, -R.HalfLen + 0.02f);
                var path = new List<Vector3> { new(0, R.Bottom(-0.62f), -0.62f * R.HalfLen), new(0, R.Bottom(-0.82f), -0.82f * R.HalfLen - 0.01f), new(0, R.Bottom(-0.94f), -0.94f * R.HalfLen - 0.02f), new(0, (yb + yt) * 0.5f, -R.HalfLen - 0.03f), new(0, yt + 0.05f, -R.HalfLen - 0.055f) };
                int body = path.Count; path.AddRange(Shack.ShackDress.Curl(tip, Vector3.Forward, Vector3.Up, 0.082f, 1.25f, N(16, 7)));
                var w = new float[path.Count]; var d = new float[path.Count];
                for (int i = 0; i < path.Count; i++) { float t = Mathf.Max(0, i - body) / (float)(path.Count - body); w[i] = 0.032f - 0.01f * t; d[i] = i == 0 ? 0.03f : 0.046f - 0.026f * t; }
                using (b.Of(Finish.Wood)) b.Sweep(path, w, d, Rail, N(8, 5), new[] { Vector3.Forward });
                b.Sphere(tip, 0.027f, Brass, N(6, 4), N(8, 5));
                var keel = new List<Vector3>();
                for (int i = 1; i <= 8; i++) { float t = -1f + 2f * i / 8f; keel.Add(new Vector3(0, R.Bottom(t) - 0.01f, t * R.HalfLen)); }
                b.Tube(keel, 0.03f, Tar, 5);
                using (b.Of(Finish.Metal)) using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), BowRing))) Ring(b, Vector3.Zero, 0.046f, 0.011f, Iron, N(12, 7), 5);
            }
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

        static void Furnish(MeshBuilder b, Color paint)
        {
            var accent = paint == Paints[1] ? Paints[3] : Palette.Hex("#d9553f");
            using (b.Of(Finish.Wood))
            {
                for (int k = -2; k <= 2; k++)
                {
                    float x = k * 0.13f, y = 0.1f + 0.004f * Mathf.Abs(k);
                    if (PlankSpan(x, y - 0.025f, 0.11f) is not (float z0, float z1)) continue;
                    b.Box(new Vector3(x, y - 0.0125f, (z0 + z1) * 0.5f), new Vector3(0.118f, 0.025f, z1 - z0), Shade(WoodFloor, k % 2 != 0 ? -0.08f : 0f));
                }
                Slab(b, R.SeatZ - 0.13f, R.SeatZ + 0.13f, R.SeatY, 0.05f, WoodIn);
                Slab(b, R.SternZ - 0.14f, R.HalfLen - R.Skin, 0.34f, 0.05f, WoodIn);
                Slab(b, -1.1f, -0.88f, 0.37f, 0.05f, WoodIn);
                // the knees that hold the thwarts
                if (Rich)
                    foreach (var (z, y) in new[] { (R.SeatZ, R.SeatY), (R.SternZ + 0.02f, 0.34f), (-0.99f, 0.37f) })
                        foreach (int s in Sides)
                        {
                            float w = InnerHalf(z / R.HalfLen, y), w1 = InnerHalf(z / R.HalfLen, y + 0.1f);
                            b.Sweep(new[] { new Vector3(s * (w - 0.12f), y + 0.004f, z), new Vector3(s * (w - 0.03f), y + 0.022f, z), new Vector3(s * (w1 - 0.008f), y + 0.1f, z) }, Same(0.018f, 3), new[] { 0.01f, 0.026f, 0.01f }, WoodFloor, 5);
                        }
            }
            // the oarlocks: a block on the gunwale and a fork of brass
            foreach (int sx in Sides)
            {
                float t = R.LockZ / R.HalfLen, x = sx * (R.Half(t) + 0.01f), y = R.Top(t);
                b.RoundBox(new Vector3(x, y + 0.035f, R.LockZ), new Vector3(0.076f, 0.05f, 0.2f), 0.014f, WoodFloor, N(2, 1));
                b.Cylinder(new Vector3(x, y + 0.055f, R.LockZ), new Vector3(x, y + 0.1f, R.LockZ), 0.02f, 0.013f, Brass, N(8, 5));
                b.Tube(new[] { new Vector3(x, y + 0.165f, R.LockZ - 0.048f), new Vector3(x, y + 0.105f, R.LockZ - 0.042f), new Vector3(x, y + 0.085f, R.LockZ),
                    new Vector3(x, y + 0.105f, R.LockZ + 0.042f), new Vector3(x, y + 0.165f, R.LockZ + 0.048f) }, 0.012f, Brass, N(6, 4));
            }
            // a striped cushion on the stern seat
            if (Rich) for (int i = 0; i < 6; i++) using (b.Of(Finish.Cloth)) b.RoundBox(new Vector3(-0.175f + 0.07f * i, 0.365f, R.SternZ + 0.04f), new Vector3(0.074f, 0.055f, 0.27f), 0.022f, (i & 1) == 0 ? accent : Stripe, 2);
            else b.RoundBox(new Vector3(0, 0.362f, R.SternZ + 0.04f), new Vector3(0.42f, 0.05f, 0.27f), 0.02f, accent, 1);
            // a coil of rope in the bow, a hooped bailer
            for (int k = 0; k < N(3, 1); k++) Ring(b, new Vector3(0, 0.125f + 0.04f * k, -0.74f), k == 1 ? 0.082f : 0.095f, 0.022f, Shade(Rope, k == 1 ? -0.08f : 0f), N(14, 8), 5);
            var c = new Vector3(-0.27f, 0.1f, 0.6f);
            using (b.Of(Finish.Wood)) Turn(b, c, Palette.Hex("#8a6a4a"), 12, 0.062f, 0, 0.088f, 0.15f, 0.076f, 0.15f, 0.054f, 0.02f, 0, 0.02f);
            if (Rich) foreach (float h in new[] { 0.035f, 0.115f }) Turn(b, c, Iron, 12, 0.062f + 0.17f * h, h - 0.009f, 0.071f + 0.17f * h, h - 0.006f, 0.071f + 0.17f * h, h + 0.006f, 0.062f + 0.17f * h, h + 0.009f);
            // the lantern on its crook, by the transom
            var p = new Vector3(0.25f, 0.34f, R.HalfLen - 0.1f);
            using (b.Of(Finish.Metal)) b.Tube(new[] { p, p + new Vector3(0, 0.55f, 0), p + new Vector3(-0.012f, 0.69f, -0.02f), p + new Vector3(-0.05f, 0.75f, -0.08f), p + new Vector3(-0.09f, 0.72f, -0.14f) }, 0.013f, Iron, N(6, 4));
            Hearthwick.Art.Fittings.HangingLantern(b, p + new Vector3(-0.09f, 0.72f, -0.14f), 0.03f, 0.6f);
        }

        /// <summary>An oar, from its handle (the origin) out along +x to its blade's tip; the blade is wide along z and
        /// thin along y (upright in the water when z points up), its end painted the boat's colour.</summary>
        public static MeshBuilder Oar(int index)
        {
            var b = new MeshBuilder();
            b.Cylinder(Vector3.Zero, new Vector3(R.Grip, 0, 0), 0.024f, 0.024f, Rail, 8);
            b.Cylinder(new Vector3(R.Grip, 0, 0), new Vector3(R.Oar - R.Blade, 0, 0), 0.028f, 0.022f, WoodIn, 8);
            using (b.Of(Finish.Leather)) b.Cylinder(new Vector3(R.Inboard - 0.07f, 0, 0), new Vector3(R.Inboard + 0.07f, 0, 0), 0.033f, 0.033f, Palette.Hex("#8a4b2e"), 8);
            if (Rich)
            {
                foreach (float x in new[] { -0.075f, 0.075f }) b.Cylinder(new Vector3(R.Inboard + x - 0.008f, 0, 0), new Vector3(R.Inboard + x + 0.008f, 0, 0), 0.037f, 0.037f, Brass, 8);
                foreach (float x in new[] { 0.62f, 0.68f, 0.74f }) b.Cylinder(new Vector3(x, 0, 0), new Vector3(x + 0.03f, 0, 0), 0.0275f, 0.0275f, Paint(index), 8);
                b.Sphere(Vector3.Zero, 0.028f, Rail, 5, 8);
            }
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

        /// <summary>The mooring post on the bank, a rope wound round it (its foot at the origin, sunk a little), an iron cap on it,
        /// stones and rushes round its foot.</summary>
        public static MeshBuilder Post()
        {
            var b = new MeshBuilder();
            b.Limb(new[] { new Vector3(0, -0.3f, 0), new Vector3(0.012f, 0.4f, 0), new Vector3(0, 0.86f, 0) }, new[] { 0.098f, 0.088f, 0.084f }, Rail, N(10, 7), seed: 3);
            using (b.Of(Finish.Metal)) Turn(b, Vector3.Zero, Iron, 12, 0.084f, 0.8f, 0.1f, 0.805f, 0.102f, 0.87f, 0.06f, 0.92f, 0, 0.935f);
            for (int k = 0; k < N(4, 2); k++) Ring(b, new Vector3(0, 0.52f + k * 0.042f, 0), 0.1f, 0.021f, Shade(Rope, (k & 1) == 0 ? 0f : -0.08f), N(12, 8), 5);
            if (!Rich) return b;
            b.Rope(new[] { new Vector3(0.1f, 0.55f, 0), new Vector3(0.125f, 0.42f, 0.02f), new Vector3(0.11f, 0.3f, 0.04f), new Vector3(0.13f, 0.18f, 0.03f) }, 0.018f, Rope, 5);
            for (int k = 0; k < 6; k++) { var d = D(k * 1.05f + 0.3f); b.Lump(d * 0.17f + Vector3.Up * 0.005f, new Vector3(0.075f + 0.03f * H(91, k), 0.05f, 0.065f), StoneOf(92, k, null, 0.3f), k + 90, 1, 0.16f); }
            Tuft(b, new Vector3(-0.16f, -0.02f, 0.1f), 0.32f, 93); Tuft(b, new Vector3(0.15f, -0.02f, 0.14f), 0.26f, 94);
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
