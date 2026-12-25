// The traders' wagon, made to look made (sketched in tools/blender_sketch/marketlook.py): a painted vardo on dished wheels, its
// front in panels with a flower in each, a carved apron under the bed, turned posts with gilt rings, a striped canvas that
// bellies over its hoops, a fringed valance and a carved crown over either end. What lies on it and its sign's emblem are each
// trader's own (TradeMeshes.cs, TradeMeshes.Wagons.cs). The counter looks along -Z; the frame is Model/TraderSpots.cs's.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Trade
{
    static class Vardo
    {
        const float L = TradeMeshes.L, Bed = TradeMeshes.BedY, Back = TradeMeshes.BackZ, Front = TradeMeshes.FrontZ;
        static readonly Color Wood = Palette.Wood, Dark = Palette.WoodDark, Pale = Palette.WoodLight, Gold = Palette.Gold, White = Palette.Hex("#f7f1e6");
        static readonly Vector3 Z = Vector3.Back;

        /// <summary>A dished wheel, its face along z by `side`: painted felloes with a gilt line, turned spokes, a brass cap.</summary>
        static void Wheel(MeshBuilder b, float x, float z, Color paint, int side)
        {
            const float r = 0.44f;
            int seg = N(22, 12);
            using var _ = b.PushXf(new Transform3D(new Basis(X, Mathf.Pi / 2f * side), V(x, r, z)));
            using (b.Of(Finish.Metal)) b.Lathe(Vector3.Zero, new Vector2[] { new(r, -0.04f), new(r + 0.012f, -0.036f), new(r + 0.012f, 0.036f), new(r, 0.04f) }, PropMeshes.Iron, seg);
            using (b.Of(Finish.Wood)) b.Lathe(Vector3.Zero, new Vector2[] { new(r - 0.09f, 0.034f), new(r - 0.09f, -0.034f), new(r - 0.085f, -0.044f), new(r, -0.044f), new(r, 0.044f), new(r - 0.085f, 0.044f), new(r - 0.09f, 0.034f) }, paint, seg);
            if (Rich) using (b.Of(Finish.Metal)) b.Lathe(Vector3.Zero, new Vector2[] { new(r - 0.02f, 0.045f), new(r - 0.035f, 0.049f), new(r - 0.055f, 0.045f) }, Gold, seg);
            for (int k = 0; k < N(8, 7); k++)
            {
                var d = D(Mathf.Tau * k / N(8, 7) + 0.2f);
                if (!Rich) { b.Beam(d * 0.05f, d * 0.37f, 0.05f, 0.045f, paint); continue; }
                Loft(b, paint, 7, new[] { d * 0.06f + Y * 0.05f, d * 0.15f + Y * 0.045f, d * 0.24f + Y * 0.02f, d * 0.36f }, new[] { 0.02f, 0.033f, 0.018f, 0.023f });
                using (b.Of(Finish.Metal)) Loft(b, Gold, 7, new[] { d * 0.185f + Y * 0.035f, d * 0.215f + Y * 0.03f }, new[] { 0.03f, 0.03f });
            }
            Turn(b, Vector3.Zero, paint, 12, 0.085f, -0.07f, 0.1f, -0.05f, 0.1f, 0.05f, 0.085f, 0.08f, 0.06f, 0.1f, 0.07f, 0.11f);
            using (b.Of(Finish.Metal)) Turn(b, Vector3.Zero, Gold, 12, 0.071f, 0.105f, 0.058f, 0.152f, 0.032f, 0.168f, 0, 0.174f);
        }

        // the canvas: an arch over z, its edges low
        const float Z0 = Front - 0.32f, Z1 = Back + 0.16f, Top = 0.5f, Ey = 1.95f, Half = (Z1 - Z0) / 2f, Zc = (Z0 + Z1) / 2f, W = L + 0.3f;
        static Vector3 Cv(float x, float a, float o) => V(x, Ey + Mathf.Sin(a) * (Top + o), Zc - Mathf.Cos(a) * (Half + o));

        /// <summary>The carved board over an end of the canvas: a painted arch set with knobs, a sun between two scrolls on top.</summary>
        static void Crown(MeshBuilder b, int side, Color c1, Color trim)
        {
            float x = side * W / 2f;
            int n = N(18, 9);
            Vector3 P(float a, float o, float dx) => Cv(x, a, o) + X * (side * dx);
            foreach (var (o0, o1, dx, col) in new[] { (-0.05f, 0.05f, 0.05f, Wood), (-0.03f, 0.03f, 0.062f, trim) })
            {
                if (!Rich && col == trim) continue;
                var g = new Vector3[n + 1, 5];
                for (int k = 0; k <= n; k++) { float a = Mathf.Pi * k / n; g[k, 0] = P(a, o0, -0.03f); g[k, 1] = P(a, o0, dx - 0.01f); g[k, 2] = P(a, (o0 + o1) / 2, dx); g[k, 3] = P(a, o1, dx - 0.01f); g[k, 4] = P(a, o1, -0.03f); }
                using (b.Of(Finish.Wood)) b.Grid(g, col, inside: (i, _) => P(Mathf.Pi * i / n, (o0 + o1) / 2, 0));
            }
            foreach (int s in Sides) Turn(b, P(s < 0 ? 0 : Mathf.Pi, 0.02f, 0.03f) - Y * 0.02f, Gold, 8, 0, -0.11f, 0.03f, -0.08f, 0.045f, -0.03f, 0.02f, 0.01f, 0.03f, 0.03f, 0, 0.04f);
            if (!Rich) return;
            for (int k = 0; k < n; k++) b.Lump(P(Mathf.Pi * (k + 0.5f) / n, 0.055f, 0.02f), 0.034f, (k & 1) == 0 ? Gold : trim, k, 0, 0f);
            var t = P(Mathf.Pi / 2f, 0.1f, 0.03f);
            using (b.Of(Finish.Metal))
            {
                Rosette(b, t + X * (side * 0.04f), Z, X * side, 0.12f, Gold, c1, 10);
                foreach (int s in Sides) b.Scroll(t + V(side * 0.02f, -0.02f, s * 0.2f), Z * s, Y, 0.1f, 0.016f, 3.2f, -1.2f, 0.02f, Gold, 14, 5);
            }
        }

        public static void Cart(MeshBuilder b, Color c1, Color c2, Color trim, bool snow)
        {
            const float x1 = L / 2f;
            Color field = c1.Lightened(0.28f), sun = Palette.Hex("#e9b04a");
            InSnow = snow;
            foreach (int s in Sides)
            {
                Wheel(b, s * 0.82f, Front - 0.06f, c1.Lightened(0.08f), -1); Wheel(b, s * 0.82f, Back + 0.1f, c1.Lightened(0.08f), 1);
                using (b.Of(Finish.Metal)) b.Cylinder(V(s * 0.82f, 0.44f, Front), V(s * 0.82f, 0.44f, Back + 0.1f), 0.045f, 0.045f, PropMeshes.Iron, N(8, 5));
                foreach (float z in new[] { Front + 0.1f, Back - 0.06f })
                    for (int k = 0; k < N(3, 1); k++) { float w = 0.3f - 0.07f * k; using (b.Of(Finish.Metal)) b.Sweep(new[] { V(s * 0.82f - w, 0.6f - 0.03f * k, z), V(s * 0.82f, 0.5f - 0.012f * k, z), V(s * 0.82f + w, 0.6f - 0.03f * k, z) }, Same(0.028f, 3), Same(0.009f, 3), PropMeshes.Iron, 4, up: new[] { Z }); }
            }
            b.RoundBox(V(0, Bed, 0.03f), V(L, 0.12f, 1.16f), 0.035f, Wood, 2);

            // the front: a flower in every panel, a row of points under the bed, brackets under the counter's lip
            for (int i = 0; i < 5; i++)
            {
                bool even = (i & 1) == 0;
                var c = V(-x1 + 0.25f + i * 0.5f, Bed + 0.175f, Front - 0.02f);
                Panel(b, c, X, Fwd, 0.48f, 0.28f, trim, even ? sun : field, 0.05f, 0.035f);
                if (!Rich) continue;
                Rosette(b, c + Fwd * 0.045f, X, Fwd, 0.075f, even ? White : Gold, even ? c1 : trim, 8);
                foreach (int s in Sides) b.Scroll(c + X * (s * 0.14f) + Fwd * 0.045f, X * s, Y, 0.045f, 0.008f, 2.6f, 1f, 0.008f, even ? trim : Gold, 10, 4);
            }
            for (int i = 0; i < N(20, 0); i++) { float x = -x1 + L * (i + 0.5f) / 20f, z = Front - 0.062f; using (b.Of(Finish.Wood)) b.Fan((i & 1) == 0 ? trim : Gold, Fwd, [V(x - 0.06f, Bed - 0.04f, z), V(x + 0.06f, Bed - 0.04f, z), V(x + 0.06f, Bed - 0.1f, z), V(x, Bed - 0.155f, z), V(x - 0.06f, Bed - 0.1f, z)]); }
            b.RoundBox(V(0, Bed + 0.33f, Front - 0.05f), V(L + 0.16f, 0.06f, 0.17f), 0.025f, Pale, 2);
            Rod(b, 0.017f, Gold, V(-x1 - 0.06f, Bed + 0.29f, Front - 0.12f), V(x1 + 0.06f, Bed + 0.29f, Front - 0.12f));
            foreach (float x in Rich ? new[] { -x1 + 0.02f, -0.5f, 0.5f, x1 - 0.02f } : Array.Empty<float>()) b.Sweep(new[] { V(x, Bed + 0.28f, Front - 0.11f), V(x, Bed + 0.2f, Front - 0.1f), V(x, Bed + 0.1f, Front - 0.05f) }, new[] { 0.03f, 0.035f, 0.02f }, new[] { 0.03f, 0.025f, 0.015f }, Dark, 6);

            // its sides in panels, its back of painted boards with a shuttered window, the stepped shelf with its drawers
            foreach (int s in Sides)
                foreach (var (z0, z1) in new[] { (Front + 0.05f, 0.02f), (0.06f, Back - 0.04f) })
                {
                    var c = V(s * (x1 - 0.01f), Bed + 0.22f, (z0 + z1) / 2f);
                    Panel(b, c, Z * -s, X * s, z1 - z0, 0.34f, trim, field, 0.05f, 0.03f);
                    if (Rich) b.Fan(Gold, X * s, [c + V(s * 0.04f, 0, 0.07f), c + V(s * 0.04f, 0.09f, 0), c + V(s * 0.04f, 0, -0.07f), c + V(s * 0.04f, -0.09f, 0)]);
                }
            Palings(b, V(0, 1.37f, Back), X, Z, L - 0.2f, 1.35f, 0.05f, 12, c1, 51);
            foreach (float y in new[] { 0.8f, 1.96f }) b.RoundBox(V(0, y, Back + 0.035f), V(L - 0.16f, 0.08f, 0.04f), 0.015f, trim, 1);
            b.RoundBox(V(0, Bed + 0.2f, -0.22f), V(L - 0.06f, 0.3f, 0.52f), 0.02f, Wood, 2);
            b.RoundBox(V(0, Bed + 0.36f, 0.28f), V(L - 0.06f, 0.62f, 0.5f), 0.02f, Wood.Darkened(0.08f), 2);
            for (int i = 0; i < N(6, 0); i++)
            {
                float x = -x1 + 0.23f + (L - 0.46f) * i / 5f;
                b.RoundBox(V(x, 1.17f, 0.025f), V(0.38f, 0.23f, 0.03f), 0.015f, Wood.Lightened(0.08f), 1);
                Knob(b, V(x, 1.17f, 0.002f), 0.02f);
            }
            if (Rich)
            {
                World.DecorMeshes.Window(b, V(0, 1.13f, Back + 0.02f), -X, Z, 0.52f, 0.56f, 8, White, trim, true, 0.04f);
                foreach (int s in Sides) { var c = V(s * 0.93f, 1.4f, Back + 0.03f); Panel(b, c, -X, Z, 0.42f, 0.84f, trim, field, 0.06f, 0.025f); Rosette(b, c + Z * 0.04f, -X, Z, 0.12f, Gold, White, 8); }
            }

            // turned posts, their braces
            foreach (int s in Sides)
            {
                float x = s * (x1 - 0.02f);
                foreach (float z in new[] { Front + 0.02f, Back })
                {
                    Turn(b, V(x, 0.72f, z), Dark, 10, 0.05f, 0, 0.055f, 0.3f, 0.07f, 0.34f, 0.04f, 0.4f, 0.05f, 0.55f, 0.05f, 0.85f, 0.04f, 0.98f, 0.07f, 1.04f, 0.055f, 1.1f, 0.055f, 1.36f);
                    if (Rich) using (b.Of(Finish.Metal)) foreach (float y in new[] { 0.34f, 1.04f }) Turn(b, V(x, 0.72f + y, z), Gold, 10, 0.066f, -0.022f, 0.078f, 0, 0.066f, 0.022f);
                }
                b.Beam(V(x, 1.05f, Front), V(x, 1.05f, Back), 0.056f, 0.09f, Dark);
                if (!Rich) continue;
                b.Arch(V(x, 1.72f, Front + 0.06f), Z, 0.34f, 0.34f, 0.045f, 0.05f, Wood); b.Arch(V(x - s * 0.04f, 1.72f, Front + 0.02f), -X * s, 0.34f, 0.34f, 0.045f, 0.05f, Wood);
            }

            // the canvas, bellied between its hoops, a braid on every seam; its valances fringed
            const int stripes = 8;
            int arc = N(14, 8), wide = N(3, 1);
            for (int i = 0; i < stripes; i++)
            {
                float xa = -W / 2f + i * W / stripes, dx = W / stripes;
                var col = (i & 1) == 0 ? c1 : c2;
                foreach (var (o, dc) in new[] { (0.02f, 0f), (-0.012f, 0.16f) })
                {
                    var g = new Vector3[arc + 1, wide + 1];
                    for (int k = 0; k <= arc; k++) for (int j = 0; j <= wide; j++) { float t = j / (float)wide; g[k, j] = Cv(xa + dx * t, Mathf.Pi * k / arc, o + 0.028f * Mathf.Sin(Mathf.Pi * t)); }
                    using (b.Of(Finish.Cloth)) b.Grid(g, dc > 0f ? col.Darkened(dc) : col, inside: (k, j) => dc > 0f ? Cv(g[k, j].X, Mathf.Pi * k / arc, 1f) : V(g[k, j].X, Ey, Zc));
                }
            }
            if (Rich)
                for (int i = 0; i <= stripes; i++)
                {
                    var braid = new Vector3[arc + 1];
                    for (int k = 0; k <= arc; k++) braid[k] = Cv(-W / 2f + W * i / stripes, Mathf.Pi * k / arc, 0.028f);
                    b.Tube(braid, 0.013f, (i & 1) == 0 ? Gold : trim, 5, false);
                }
            foreach (var (z, s) in new[] { (Z0, -1), (Z1, 1) })
            {
                b.Valance(V(-W / 2f, Ey + 0.02f, z), V(W / 2f, Ey + 0.02f, z), Z * s, 0.2f, W / 16f, c1, c2);
                if (!Rich) continue;
                Rod(b, 0.022f, Gold, V(-W / 2f, Ey + 0.02f, z + s * 0.02f), V(W / 2f, Ey + 0.02f, z + s * 0.02f));
                for (int i = 0; i <= 16; i++) Turn(b, V(-W / 2f + W * i / 16f, Ey - 0.16f, z + s * 0.015f), Gold, 6, 0, -0.09f, 0.022f, -0.075f, 0.016f, -0.03f, 0.022f, -0.01f, 0.014f, 0.02f, 0, 0.03f);
            }
            foreach (int s in Sides) Crown(b, s, c1, trim);
            if (snow)
            {
                for (int i = 0; i < 9; i++) b.Lump(V(-1.2f + i * 0.3f, Ey + Top + 0.02f, Zc + (H(71, i) - 0.5f) * 0.15f), V(0.27f, 0.1f + 0.04f * H(72, i), 0.42f), SnowC, 73 + i, 1, 0.1f);
                for (int i = 0; i < N(5, 0); i++) BuildingMesher.Icicles(b, V(-1.3f + 0.5f * i, Ey - 0.02f, Z0 - 0.02f), V(-0.9f + 0.5f * i, Ey - 0.02f, Z0 - 0.02f), 31 + i, 0.2f);
            }

            // the shafts to pull it by, iron at their tips; the lantern on its hook
            foreach (float z in new[] { -0.22f, 0.28f })
            {
                Loft(b, c1.Lightened(0.08f), 8, new[] { V(x1 - 0.1f, Bed, z), V(x1 + 0.45f, Bed - 0.18f, z * 0.9f), V(x1 + 1f, 0.05f, z * 0.8f) }, new[] { 0.045f, 0.042f, 0.036f });
                using (b.Of(Finish.Metal)) Loft(b, PropMeshes.Iron, 8, new[] { V(x1 + 0.9f, 0.1f, z * 0.815f), V(x1 + 1.03f, 0.035f, z * 0.795f) }, new[] { 0.043f, 0.04f });
            }
            b.Beam(V(x1 + 0.72f, 0.33f, -0.2f), V(x1 + 0.72f, 0.33f, 0.25f), 0.05f, 0.05f, Dark);
            var l = TradeMeshes.LanternAt;
            b.HangingLantern(V(l.X, Ey + 0.02f, l.Z), 0.12f, 0.9f);
            InSnow = false;
        }

        /// <summary>The round sign on its scrolled bracket, at the front's corner: the same on both sides, a gilt bead round it.</summary>
        public static void Sign(MeshBuilder b, Action emblem)
        {
            const float x = -L / 2f, z = Front - 0.03f;
            using (b.Of(Finish.Metal))
            {
                Rod(b, 0.018f, PropMeshes.Iron, V(x, 1.78f, z), V(x - 0.64f, 1.78f, z));
                b.Spike(V(x - 0.66f, 1.78f, z), 0.1f, Gold);
                if (Rich) { b.Scroll(V(x - 0.14f, 1.66f, z), -X, Y, 0.1f, 0.015f, 2.2f, 1.3f, 0.012f, PropMeshes.Iron, 16, 5); b.Pipe(new[] { V(x, 1.48f, z), V(x - 0.06f, 1.62f, z), V(x - 0.24f, 1.76f, z) }, 0.013f, PropMeshes.Iron, 8, 5); }
                else b.Beam(V(x, 1.5f, z), V(x - 0.3f, 1.77f, z), 0.025f, 0.025f, PropMeshes.Iron);
                foreach (float dx in new[] { -0.22f, -0.5f }) b.Beam(V(x + dx, 1.77f, z), V(x + dx, 1.65f, z), 0.014f, 0.014f, PropMeshes.Iron);
            }
            using var _ = b.PushXf(V(x - 0.36f, 1.42f, z));
            b.TurnedZ(Vector3.Zero, new Vector2[] { new(0, -0.04f), new(0.225f, -0.04f), new(0.235f, -0.05f), new(0.265f, -0.045f), new(0.28f, 0f), new(0.265f, 0.045f), new(0.235f, 0.05f), new(0.225f, 0.04f), new(0, 0.04f) }, Dark, N(22, 14));
            foreach (int s in Sides) b.TurnedZ(Z * (s * 0.041f), new Vector2[] { new(0, -0.001f), new(0.226f, -0.001f), new(0.226f, 0.001f), new(0, 0.001f) }, Palette.Hex("#fbf3e0"), N(22, 14));
            for (int k = 0; k < N(16, 0); k++) { float a = Mathf.Tau * k / 16f; b.Sphere(V(Mathf.Cos(a) * 0.272f, Mathf.Sin(a) * 0.272f, 0), 0.02f, Gold, 4, 6); }
            foreach (float yaw in new[] { 0f, 180f }) using (b.PushXf(Vector3.Zero, yaw)) emblem();
        }
    }
}
