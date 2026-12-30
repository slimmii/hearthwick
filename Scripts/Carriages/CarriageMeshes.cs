// The cartwright's carriages (sketched in tools/blender_sketch/carriage.py): a pony gig on two tall wheels, a hay wagon with
// ladder sides and bales to sit on, a landau with a boat of a body (CarriageMeshes.Four.cs has the two with four wheels). Each comes in
// parts: the body, drawn round the rear axle (Model/CarriageKinds.cs has the frame and the sizes), the fore-carriage with the
// axle, the turntable and the shafts, drawn round the front axle, and the wheels, round their hubs with the axle along x and
// their face to +x, which Carriage.cs turns. Parts are built off the main thread, once a kind and paint.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Carriages.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Carriages
{
    static partial class CarriageMeshes
    {
        const float R = CarriageKind.Reach;
        static readonly Vector3 Z = Vector3.Back;
        static readonly Color Gold = Fittings.Brass, White = Linen, Wood = Palette.Wood, Dark = Palette.WoodDark, Pale = Palette.WoodLight, Straw = Palette.Straw;
        static readonly Color Leather = Palette.Hex("#8a4f34"), Red = Palette.Hex("#a83a44"), Steel = PropMeshes.Iron;

        public sealed class Set { public Baked Body, Fore, WheelF, WheelR; }
        static readonly Dictionary<(string, int), Set> made = new();

        static readonly Dictionary<(string, int, float), Baked> wheels = new();

        /// <summary>The parts of a carriage (their building is started: Baked).</summary>
        public static Set Of(CarriageKind k, int paint)
        {
            paint = Math.Clamp(paint, 0, CarriageKinds.Paints.Length - 1);
            if (made.TryGetValue((k.Id, paint), out var s)) return s;
            _ = Mat.NightGlow;   // (materials are made on this thread)
            var c = Palette.Hex(CarriageKinds.Paints[paint].Hex);
            Baked B(Action<MeshBuilder> draw) => new Baked(() => { var b = new MeshBuilder(); draw(b); return b; }).Start();
            Baked W(float r, Action<MeshBuilder> draw)
            {
                // (the landau's wheels are cream whatever it is painted)
                var key = (k.Id, k.Id == CarriageKinds.Landau ? 0 : paint, r);
                return wheels.TryGetValue(key, out var w) ? w : wheels[key] = B(draw);
            }
            s = k.Id switch
            {
                CarriageKinds.Wagon => new Set { Body = B(b => WagonBody(b, c)), Fore = B(b => WagonFore(b)), WheelF = W(k.WheelF, b => Cart(b, k.WheelF, c, 10)), WheelR = W(k.WheelR, b => Cart(b, k.WheelR, c, 12)) },
                CarriageKinds.Landau => new Set { Body = B(b => LandauBody(b, c)), Fore = B(b => LandauFore(b, c)), WheelF = W(k.WheelF, b => Spoked(b, k.WheelF, 0.075f, 12, Cream, Gold)), WheelR = W(k.WheelR, b => Spoked(b, k.WheelR, 0.075f, 14, Cream, Gold)) },
                _ => new Set { Body = B(b => GigBody(b, c)), WheelR = W(k.WheelR, b => Spoked(b, k.WheelR, 0.07f, 14, c.Lightened(0.08f), Cream)) },
            };
            return made[(k.Id, paint)] = s;
        }

        /// <summary>A carriage standing by itself, for a picture or a yard: its parts under one node (its meshes made now).</summary>
        public static Node3D Model(CarriageKind k, int paint)
        {
            var s = Of(k, paint);
            var n = new Node3D { Name = "Carriage" };
            n.AddChild(new MeshInstance3D { Mesh = s.Body.Mesh });
            if (s.Fore != null) n.AddChild(new MeshInstance3D { Mesh = s.Fore.Mesh, Position = new Vector3(0, 0, -k.Base) });
            for (int i = 0; i < (k.TwoWheels ? 2 : 4); i++)
            {
                bool fore = i >= 2; int side = (i & 1) == 0 ? -1 : 1;
                n.AddChild(new MeshInstance3D { Mesh = (fore ? s.WheelF : s.WheelR).Mesh, Transform = WheelAt(k, fore, side, 0.3f) });
            }
            return n;
        }

        /// <summary>Where a wheel is on a carriage going straight, rolled so far (radians).</summary>
        public static Transform3D WheelAt(CarriageKind k, bool fore, int side, float roll) =>
            new(new Basis(X, -roll) * new Basis(Y, side < 0 ? Mathf.Pi : 0f), new Vector3(side * (fore ? k.TrackF : k.TrackR), fore ? k.WheelF : k.WheelR, fore ? -k.Base : 0f));

        // ------------------------------------------------------------------ the wheels

        static IDisposable Axle(MeshBuilder b) => b.PushXf(new Transform3D(new Basis(Z, -Mathf.Pi / 2f), Vector3.Zero));

        static void Cart(MeshBuilder b, float r, Color c, int spokes) { using var _ = Axle(b); CartWheel(b, r, 0.11f, spokes, c.Lightened(0.1f)); }

        /// <summary>A light wheel: a slim painted rim with a line on it, turned spokes, a brass cap on its hub.</summary>
        static void Spoked(MeshBuilder b, float r, float w, int spokes, Color paint, Color line)
        {
            using var _ = Axle(b);
            int seg = N(28, 14);
            Vector2 P(float x, float y) => new(x, y);
            using (b.Of(Finish.Metal)) b.Lathe(Vector3.Zero, new[] { P(r - 0.012f, -w * 0.5f), P(r, -w * 0.42f), P(r, w * 0.42f), P(r - 0.012f, w * 0.5f) }, Steel, seg);
            using (b.Of(Finish.Wood))
            {
                b.Lathe(Vector3.Zero, new[] { P(r * 0.88f, w * 0.36f), P(r * 0.88f, -w * 0.36f), P(r * 0.9f, -w * 0.48f), P(r - 0.012f, -w * 0.48f), P(r - 0.012f, w * 0.48f), P(r * 0.9f, w * 0.48f), P(r * 0.88f, w * 0.36f) }, paint, seg);
                if (Rich) b.Lathe(Vector3.Zero, new[] { P(r * 0.975f, w * 0.482f), P(r * 0.96f, w * 0.53f), P(r * 0.945f, w * 0.482f) }, line, seg);
                for (int k = 0; k < N(spokes, 8); k++)
                {
                    var d = D(Mathf.Tau * k / N(spokes, 8));
                    if (!Rich) { b.Beam(d * 0.04f, d * r * 0.9f, 0.035f, 0.035f, paint); continue; }
                    b.Sweep(new[] { d * r * 0.1f + Y * w * 0.3f, d * r * 0.28f + Y * w * 0.26f, d * r * 0.5f + Y * w * 0.1f, d * r * 0.89f }, new[] { w * 0.2f, w * 0.3f, w * 0.17f, w * 0.22f }, new[] { w * 0.18f, w * 0.28f, w * 0.16f, w * 0.2f }, paint, 6, roundCaps: false);
                    b.Sweep(new[] { d * r * 0.3f + Y * w * 0.24f, d * r * 0.34f + Y * w * 0.22f }, Same(w * 0.32f, 2), Same(w * 0.3f, 2), line, 6, roundCaps: false);
                }
                Turn(b, Vector3.Zero, paint, 14, 0, -w * 1.3f, 0.05f, -w * 1.3f, 0.075f, -w * 0.9f, 0.095f, -w * 0.4f, 0.1f, 0, 0.095f, w * 0.5f, 0.07f, w * 0.95f, 0.055f, w * 1.3f);
            }
            using (b.Of(Finish.Metal)) Turn(b, Vector3.Zero, Gold, 14, 0.082f, w * 0.7f, 0.088f, w * 0.78f, 0.06f, w * 1.3f, 0.058f, w * 1.6f, 0.03f, w * 1.85f, 0, w * 1.9f);
        }

        // ------------------------------------------------------------------ what they have in common

        /// <summary>A pair of leaf springs like an eye, from the axle (y0) to what rides on it (y1).</summary>
        static void Spring(MeshBuilder b, float x, float y0, float y1, float z, float half)
        {
            float m = (y0 + y1) / 2f, h = (y1 - y0) / 2f;
            using var _ = b.Of(Finish.Metal);
            foreach (int s in Sides)
                for (int k = 0; k < N(3, 1); k++)
                {
                    float w = half * (1f - 0.28f * k);
                    var p = new Vector3[5];
                    for (int i = 0; i < 5; i++) { float q = i switch { 0 => -1f, 1 => -0.6f, 2 => 0f, 3 => 0.6f, _ => 1f }; p[i] = V(x, m + s * (h * (1f - q * w / half * (q * w / half)) - 0.012f * k), z + q * w); }
                    b.Sweep(p, Same(0.028f, 5), Same(0.008f, 5), Steel.Lightened(0.05f * k), 4, roundCaps: false);
                }
            foreach (int s in Sides) b.Cylinder(V(x - 0.035f, m, z + s * half), V(x + 0.035f, m, z + s * half), 0.02f, 0.02f, Gold, N(8, 5));
            b.RoundBox(V(x, y1 - 0.01f, z), V(0.075f, 0.05f, 0.13f), 0.012f, Steel, 1); b.RoundBox(V(x, y0 + 0.01f, z), V(0.075f, 0.05f, 0.13f), 0.012f, Steel, 1);
        }

        /// <summary>Two shafts of bent ash from the axle's bed along the horse's flanks, a tug of leather and a brass tip on each, the
        /// traces and the bar they pull at.</summary>
        static void Shafts(MeshBuilder b, float x0, float y0, float z0, Color col)
        {
            const float gap = 0.45f;
            float zt = -R - 0.5f;
            int n = N(14, 7);
            foreach (int s in Sides)
            {
                var p = Fittings.Smooth(new[] { V(s * x0, y0, z0), V(s * (x0 + 0.02f), y0 + (0.86f - y0) * 0.5f, z0 - 0.3f), V(s * gap, 0.87f, -1.3f), V(s * gap, 0.98f, -1.9f), V(s * (gap - 0.02f), 1f, -R), V(s * (gap + 0.02f), 0.97f, zt) }, n);
                float[] w = new float[p.Length], d = new float[p.Length];
                for (int i = 0; i < p.Length; i++) { float t = i / (p.Length - 1f); w[i] = Mathf.Lerp(0.042f, 0.026f, t); d[i] = Mathf.Lerp(0.05f, 0.028f, t); }
                using (b.Of(Finish.Wood)) b.Sweep(p, w, d, col, N(8, 5));
                b.Sphere(p[^1], 0.034f, Gold, N(5, 3), N(8, 5));
                using var _ = b.Of(Finish.Leather);
                if (Rich)
                {
                    var ring = new Vector3[11];
                    for (int k = 0; k < 11; k++) { float a = Mathf.Tau * k / 10f; ring[k] = V(s * (gap - 0.02f), 1f, -R - 0.2f) + (X * (s * Mathf.Cos(a)) + Y * Mathf.Sin(a)) * 0.044f; }
                    b.Sweep(ring, Same(0.028f, 11), Same(0.007f, 11), Leather, 5, up: new[] { Z }, roundCaps: false);
                }
                // the trace, from beside the breast to the bar behind
                b.Sweep(new[] { V(s * 0.38f, 1.0f, -R - 0.42f), V(s * 0.4f, 0.93f, -R + 0.1f), V(s * 0.42f, 0.8f, -1.25f), V(s * 0.3f, 0.64f, -0.86f) }, Same(0.006f, 4), Same(0.02f, 4), Leather, 4);
            }
            b.Sweep(new[] { V(-0.4f, 0.64f, -0.86f), V(0, 0.63f, -0.9f), V(0.4f, 0.64f, -0.86f) }, new[] { 0.026f, 0.034f, 0.026f }, new[] { 0.026f, 0.034f, 0.026f }, col, N(8, 5));
            // (the bar hangs on two irons from the axle's bed)
            foreach (int s in Sides) Rod(b, 0.012f, Steel, V(s * 0.2f, 0.635f, -0.88f), V(s * 0.24f, y0 - 0.02f, Math.Max(z0 + 0.1f, -0.45f)));
        }

        /// <summary>A padded face, w along u and h across it, pulled in at its buttons.</summary>
        static void Buttoned(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float w, float h, Color col, int nu, int nv, float puff)
        {
            var v = n.Cross(u); if (v.Y < 0f) v = -v;
            using var _ = b.Of(Finish.Leather);
            if (!Rich) { b.Slab(c + n * (puff * 0.4f), u, n, V(w, h, puff * 0.8f), col); return; }
            int mu = nu * 4, mv = nv * 4;
            var g = new Vector3[mu + 1, mv + 1];
            for (int i = 0; i <= mu; i++)
                for (int j = 0; j <= mv; j++)
                {
                    int e = Math.Min(Math.Min(i, mu - i), Math.Min(j, mv - j));
                    float f = Mathf.Sqrt(Mathf.Abs(Mathf.Sin(Mathf.Pi * (i + j) / 4f) * Mathf.Sin(Mathf.Pi * (i - j) / 4f)));
                    g[i, j] = c + u * ((i / (float)mu - 0.5f) * w) + v * ((j / (float)mv - 0.5f) * h) + n * (e == 0 ? 0f : puff * (0.35f + 0.65f * f));
                }
            b.Grid(g, col, inside: (_, _) => c - n);
            for (int i = 1; i < nu * 2; i++) for (int j = 1; j < nv * 2; j++) if ((i + j) % 2 == 0) b.Rivet(c + u * ((i / (nu * 2f) - 0.5f) * w) + v * ((j / (nv * 2f) - 0.5f) * h) + n * (puff * 0.36f), n, 0.013f, Gold);
        }

        /// <summary>A seat's cushion, its top as high as what one sits on (Cushion's middle is its middle).</summary>
        static void Pad(MeshBuilder b, Vector3 c, float w, float h, float d, Color col, Color trim) { using (b.Of(Finish.Leather)) Cushion(b, c, w, h, d, col, trim); }

        /// <summary>A carriage lamp on its bracket: four panes in brass, a chimney over it, a tail below; it shines after dark.</summary>
        static void Lamp(MeshBuilder b, Vector3 p, int s, float k = 1f)
        {
            if (s != 0) Rod(b, 0.012f, Steel, p + X * (-s * 0.1f), p + V(-s * 0.04f, 0.01f, 0), p + Y * 0.02f);
            using var _ = b.PushXf(new Transform3D(Basis.FromScale(Vector3.One * k), p));
            Turn(b, Vector3.Zero, Gold, 10, 0, -0.1f, 0.018f, -0.08f, 0.03f, -0.05f, 0.02f, -0.02f, 0.05f, 0, 0.075f, 0.02f, 0.075f, 0.045f, 0, 0.045f);
            b.Use(Mat.NightGlow);
            b.Box(V(0, 0.123f, 0), V(0.105f, 0.156f, 0.105f), Palette.Glass, bottom: false, top: false);
            Plain(b);
            foreach (int x in Sides) foreach (int z in Sides) b.Cylinder(V(x * 0.055f, 0.04f, z * 0.055f), V(x * 0.055f, 0.21f, z * 0.055f), 0.01f, 0.01f, Gold, N(6, 4), false, false);
            Turn(b, Vector3.Zero, Gold, 10, 0, 0.199f, 0.095f, 0.2f, 0.09f, 0.225f, 0.06f, 0.25f, 0.035f, 0.26f, 0.035f, 0.3f, 0.055f, 0.305f, 0.045f, 0.33f, 0, 0.35f);
        }

        /// <summary>A leaf over a wheel: from the angle a0 to a1 (0 straight up, + backward), beaded, on two irons that end at x1.</summary>
        static void Guard(MeshBuilder b, int s, float track, float wheel, float a0, float a1, Color col, Color bead, float x1, float y1)
        {
            int n = N(11, 6);
            float r = wheel + 0.1f;
            Vector3 P(float a, float x, float o) => V(s * (track + x), wheel + Mathf.Cos(a) * (r + o), Mathf.Sin(a) * (r + o));
            float A(int k) => Mathf.DegToRad(Mathf.Lerp(a0, a1, k / (n - 1f)));
            Vector3[,] top = new Vector3[n, 5], under = new Vector3[n, 2];
            for (int k = 0; k < n; k++)
            {
                for (int j = 0; j < 5; j++) { float x = (j - 2) * 0.048f; top[k, j] = P(A(k), x, 0.022f * (1f - x / 0.096f * (x / 0.096f))); }
                under[k, 0] = P(A(k), -0.096f, -0.012f); under[k, 1] = P(A(k), 0.096f, -0.012f);
            }
            using (b.Of(Finish.Wood))
            {
                b.Grid(top, col, inside: (_, _) => V(s * track, wheel, 0));
                b.Grid(under, col.Darkened(0.2f), inside: (i, j) => under[i, j] + (under[i, j] - V(s * track, wheel, 0)));
                foreach (int q in Sides) { var e = new Vector3[n]; for (int k = 0; k < n; k++) e[k] = P(A(k), q * 0.098f, 0f); b.Sweep(e, Same(0.012f, n), Same(0.014f, n), bead, N(6, 4)); }
            }
            foreach (float a in new[] { -0.55f, 0.8f }) Rod(b, 0.012f, Steel, P(a, -0.03f, -0.01f), V(s * x1, y1, Mathf.Sin(a) * wheel * 0.9f));
        }

        /// <summary>A rein, a metre of it along -z (Carriage.cs draws it out from the hands to the horse).</summary>
        public static MeshBuilder Rein()
        {
            var b = new MeshBuilder { Coarse = 1 };
            using (b.Of(Finish.Leather)) b.Sweep(new[] { Vector3.Zero, V(0, 0, -1f) }, Same(0.012f, 2), Same(0.005f, 2), Leather.Darkened(0.25f), 4, roundCaps: false);
            return b;
        }

        /// <summary>What holds the shafts up while there is no horse between them: a forked stick under each.</summary>
        public static MeshBuilder Props()
        {
            var b = new MeshBuilder();
            foreach (int s in Sides)
            {
                Rod(b, 0.022f, Dark, V(s * 0.45f, 0.9f, -1.78f), V(s * 0.47f, 0.45f, -1.74f), V(s * 0.5f, -0.04f, -1.7f));
                Rod(b, 0.016f, Dark, V(s * 0.45f - 0.05f, 0.99f, -1.8f), V(s * 0.45f, 0.89f, -1.78f), V(s * 0.45f + 0.05f, 0.99f, -1.8f));
            }
            Rod(b, 0.016f, Dark, V(-0.475f, 0.4f, -1.735f), V(0.475f, 0.4f, -1.735f));
            return b;
        }

        // ------------------------------------------------------------------ the gig

        static void GigBody(MeshBuilder b, Color c1)
        {
            const float G = 0.66f, hw = 0.6f;
            Color dk = c1.Darkened(0.22f), li = c1.Lightened(0.1f), basket = Wicker;
            using (b.Of(Finish.Metal)) b.Cylinder(V(-0.76f, G, 0), V(0.76f, G, 0), 0.035f, 0.035f, Steel, N(10, 6));
            using (b.Of(Finish.Wood)) b.RoundBox(V(0, G, 0), V(1.1f, 0.09f, 0.09f), 0.03f, dk, 2);
            foreach (int s in Sides) Spring(b, s * 0.5f, G + 0.04f, 0.84f, 0, 0.42f);
            Shafts(b, 0.46f, 0.8f, 0.5f, Pale);
            foreach (float z in new[] { -0.62f, 0.42f }) b.RoundBox(V(0, 0.798f, z), V(0.98f, 0.07f, 0.08f), 0.02f, Dark, 1);
            Boards(b, V(0, 0.865f, -0.2f), V(1.11f, 0.05f, 1.28f), 6, Pale, 3, alongX: false);

            // the dashboard, bowed forward, with a brass rail, a flower and two scrolls
            Vector3 Dash(float t, float x) => V(x * (hw - 0.02f + 0.05f * t), 0.84f + 0.42f * t, -0.84f - 0.16f * Mathf.Pow(t, 1.6f) + 0.05f * Mathf.Abs(x * x * x));
            using (b.Of(Finish.Wood)) Board(b, Dash, 0.035f, c1, li);
            DashTrim(b, Dash, 0.09f);

            // the tub: its sides swept up from the step to the back in one line, a gilt line along it, scrolls and a flower
            static float Top(float z) => z > -0.3f ? 1.12f + 0.42f * Mathf.Pow(Mathf.Max(0f, (z + 0.3f) / 0.8f), 1.5f) : 1.12f - 0.2f * Mathf.Pow((-0.3f - z) / 0.16f, 1.3f);
            float[] zs = Rich ? new[] { -0.46f, -0.4f, -0.34f, -0.28f, -0.18f, -0.06f, 0.08f, 0.22f, 0.36f, 0.5f } : new[] { -0.46f, -0.28f, -0.06f, 0.22f, 0.5f };
            int m = zs.Length, th = N(6, 3);
            foreach (int s in Sides)
            {
                Vector3 Out(float z, float t) => V(s * (hw - 0.06f + 0.1f * Mathf.Sin(Mathf.Pi * 0.5f * t)), 0.84f + (Top(z) - 0.84f) * t, z + (z > 0.3f ? 0.06f * t : 0f));
                Vector3[,] o = new Vector3[m, th], i_ = new Vector3[m, th];
                for (int i = 0; i < m; i++) for (int j = 0; j < th; j++) { o[i, j] = Out(zs[i], j / (th - 1f)); i_[i, j] = o[i, j] - X * (s * 0.045f); }
                using (b.Of(Finish.Wood)) { b.Grid(o, c1, inside: (i, j) => o[i, j] - X * s); b.Grid(i_, li, inside: (i, j) => i_[i, j] + X * s); }
                Vector3[] Line(float t, float x) { var p = new Vector3[m]; for (int i = 0; i < m; i++) p[i] = Out(zs[i], t) + X * (s * x); return p; }
                b.Sweep(Line(1f, -0.022f), Same(0.036f, m), Same(0.026f, m), Pale, N(8, 5));
                // (its front end)
                var end = new Vector3[th, 2];
                for (int j = 0; j < th; j++) { end[j, 0] = o[0, j]; end[j, 1] = i_[0, j]; }
                using (b.Of(Finish.Wood)) b.Grid(end, dk, inside: (i, j) => end[i, j] + Z);
                Guard(b, s, 0.76f, G, -58f, 72f, dk, c1, 0.62f, 0.86f);
                Rod(b, 0.014f, Steel, V(s * 0.5f, 0.84f, -0.62f), V(s * 0.66f, 0.7f, -0.64f), V(s * 0.68f, 0.46f, -0.64f));
                b.RoundBox(V(s * 0.7f, 0.45f, -0.64f), V(0.2f, 0.025f, 0.16f), 0.01f, Steel, 1);
                Lamp(b, V(s * 0.7f, 1.1f, -0.56f), s, 0.85f);
                if (!Rich) continue;
                foreach (float t in new[] { 0.16f, 0.84f }) b.Sweep(Line(t, 0.006f), Same(0.009f, m), Same(0.012f, m), Gold, 5);
                var c = Out(0.12f, 0.5f) + X * (s * 0.008f);
                b.Scroll(c - Z * 0.1f, -Z, Y, 0.09f, 0.02f, -0.5f, -1.2f, 0.011f, Gold); b.Scroll(c + Z * 0.1f, Z, Y, 0.09f, 0.02f, -0.5f, -1.2f, 0.011f, Gold);
                Rosette(b, c, Z, X * s, 0.05f, White, Gold);
            }

            // the seat: a chest, a cushion, a padded back in a frame with a carved crest
            using (b.Of(Finish.Wood)) b.RoundBox(V(0, 0.98f, 0.12f), V(2 * hw - 0.16f, 0.24f, 0.56f), 0.02f, dk, 1);
            b.RoundBox(V(0, 1.105f, 0.1f), V(2 * hw - 0.1f, 0.035f, 0.66f), 0.015f, Pale, 1);
            Pad(b, V(0, 1.17f, 0.1f), 2 * hw - 0.12f, 0.14f, 0.62f, Leather, Cream);
            using (b.PushXf(new Transform3D(new Basis(X, 0.2f), V(0, 1.16f, 0.43f))))
            {
                using (b.Of(Finish.Wood)) b.RoundBox(V(0, 0.24f, 0.03f), V(2 * hw - 0.06f, 0.5f, 0.05f), 0.02f, c1, 1);
                Buttoned(b, V(0, 0.24f, 0.004f), X, -Z, 2 * hw - 0.14f, 0.42f, Leather, 5, 2, 0.06f);
                Crest(b, 2 * hw - 0.02f, 0.44f, 0.47f, -0.002f, 0.062f, Pale, 0.1f);
                Rosette(b, V(0, 0.51f, -0.006f), X, -Z, 0.05f, Gold, White);
            }

            // a hamper strapped on behind
            b.RoundBox(V(0, 0.9f, 0.72f), V(1f, 0.05f, 0.4f), 0.015f, Dark, 1);
            using (b.Of(Finish.Straw))
            {
                if (Rich) for (int k = 0; k < 6; k++) b.RoundBox(V(0, 0.953f + 0.05f * k, 0.73f), V(0.72f + 0.02f * (k & 1), 0.05f, 0.34f + 0.02f * (k & 1)), 0.02f, basket.Lightened(0.1f * (k & 1)), 2);
                else b.Box(V(0, 1.07f, 0.73f), V(0.73f, 0.3f, 0.35f), basket);
                b.RoundBox(V(0, 1.255f, 0.73f), V(0.77f, 0.05f, 0.38f), 0.022f, basket.Darkened(0.12f), N(2, 1));
            }
            using (b.Of(Finish.Leather))
            {
                foreach (int s in Sides)
                {
                    b.Sweep(new[] { V(s * 0.22f, 0.92f, 0.918f), V(s * 0.22f, 1.262f, 0.932f), V(s * 0.22f, 1.29f, 0.73f), V(s * 0.22f, 1.262f, 0.53f) }, Same(0.024f, 4), Same(0.006f, 4), Leather, 4);
                    using (b.Of(Finish.Metal)) b.RoundBox(V(s * 0.22f, 1.14f, 0.937f), V(0.07f, 0.06f, 0.015f), 0.006f, Gold, 1);
                }
                if (Rich) b.Sweep(new[] { V(-0.09f, 1.28f, 0.73f), V(-0.07f, 1.335f, 0.73f), V(0.07f, 1.335f, 0.73f), V(0.09f, 1.28f, 0.73f) }, Same(0.014f, 4), Same(0.012f, 4), Leather, 6);
            }
        }

        /// <summary>A bowed board (a dashboard): its front at(t, x), t up it and x across -1..1, so thick.</summary>
        static void Board(MeshBuilder b, Func<float, float, Vector3> at, float thick, Color front, Color back)
        {
            int nt = N(6, 3), nx = N(12, 4);
            Vector3[,] f = new Vector3[nt + 1, nx + 1], k = new Vector3[nt + 1, nx + 1];
            for (int i = 0; i <= nt; i++) for (int j = 0; j <= nx; j++) { f[i, j] = at(i / (float)nt, 2f * j / nx - 1f); k[i, j] = f[i, j] + Z * thick; }
            b.Grid(f, front, inside: (i, j) => f[i, j] + Z); b.Grid(k, back, inside: (i, j) => k[i, j] - Z);
        }

        /// <summary>The brass rail round a dashboard, a flower and two scrolls on its front.</summary>
        static void DashTrim(MeshBuilder b, Func<float, float, Vector3> at, float r)
        {
            Vector3 M(float t, float x, float up = 0f) => at(t, x) + V(0, up, 0.017f);
            using (b.Of(Finish.Metal)) b.Pipe(new[] { M(0, -1), M(0.5f, -1), M(1, -1, 0.02f), M(1, -0.5f, 0.02f), M(1, 0, 0.02f), M(1, 0.5f, 0.02f), M(1, 1, 0.02f), M(0.5f, 1), M(0, 1) }, 0.021f, Gold, 22, 7);
            if (!Rich) return;
            var n = V(0, 0.3f, -1f).Normalized();
            Rosette(b, at(0.55f, 0) + n * 0.004f, -X, n, r + 0.015f, Gold, White, 8);
            foreach (int s in Sides) b.Scroll(at(0.55f, s * 0.42f) + n * 0.012f, X * s, Y, r, 0.018f, 2.8f, 1.1f, 0.011f, Gold);
        }
    }
}
