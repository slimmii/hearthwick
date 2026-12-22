// How the windmill looks (sketched in tools/blender_sketch/decorlook.py; where everything is, what one bumps into and what turns
// is in WorldDecor.Windmill.cs): the plaster tower on its ring of field stones with its door under an arch, roses, a worn
// millstone against the wall; the reefing stage round it on braces, its rail full of flowers; the ogee cap of shingles over a
// carved curb, with the shaft's painted gable and the tail pole that turns it; the four twisted sails with their red hems. Inside
// the tun of staves, the hopper on its horse, the gears with their cogs.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.World
{
    public sealed partial class WorldDecor
    {
        static readonly bool Rich = Fittings.Rich;
        static readonly int[] Sides = { -1, 1 };
        static readonly Vector3 X = Vector3.Right, Y = Vector3.Up, Fwd = Vector3.Forward;
        static readonly Color MillRed = Palette.Hex("#d9553f"), MillBlue = Palette.Hex("#4f6bd8"), MillGreen = Palette.Hex("#3f8a6a"), MillShingle = Palette.Hex("#8a5a48"), MillCloth = Palette.Hex("#fbf4e4"), MillIron = Palette.Hex("#474a54"), MillSack = Palette.Hex("#e9dcc0");
        static int N(int rich, int plain) => Rich ? rich : plain;
        static float H(int a, int b) => Faceted.H(a, b);

        /// <summary>A point on the tower's outside at the yaw a and the height y, off it by d.</summary>
        static Vector3 MillAt(float a, float y, float d = 0f) => YDir(a) * (MillOuter(y) + d) + Y * y;
        static Vector3 MillAlong(float a) => new(-Mathf.Cos(a), 0, Mathf.Sin(a));
        /// <summary>The wall round the yaw a0 at the height y as a face (BuildingMesher.Dress.cs).</summary>
        static Func<float, (Vector3 P, Vector3 U, Vector3 N)> MillFace(float a0, float y) => s => { float a = a0 + s / MillOuter(y); return (YDir(a) * (MillOuter(y) + 0.012f), MillAlong(a), YDir(a)); };

        /// <summary>A hoop round the tower.</summary>
        static void MillHoop(MeshBuilder b, float y, float r, float out_, float half, Color col, int seg = 32)
        {
            seg = N(seg, 14);
            b.Lathe(Y * y, new Vector2[] { new(r - 0.02f, -half), new(r + out_, -half * 0.8f), new(r + out_, half * 0.8f), new(r - 0.02f, half) }, col, seg);
        }

        /// <summary>Below the stage: the foot of field stones, the doorway, bare bricks, roses, the old millstone.</summary>
        static void MillFootLook(MeshBuilder b, bool snow)
        {
            float f = MillFloor;
            for (int r = 0; r < N(4, 1); r++) RingStones(b, Vector3.Zero, MillFootR + 0.1f - 0.04f * r, Rich ? -0.6f + r * 0.28f : -0.6f, Rich ? -0.32f + r * 0.28f : f - 0.02f, 26, 0.4f, 31 + r, null, snow ? 0.05f : 0.3f);
            // the doorway leans back with the wall
            float lean = Mathf.Atan((MillR0 - MillR1) / (MillY1 - MillY0));
            using (b.PushXf(new Transform3D(new Basis(X, -lean), V(0, f, -MillOuter(f) - 0.03f))))
            {
                const float dw = MillDoorW, dh = MillDoorH;
                foreach (int s in Sides)
                    for (int k = 0; k < N(6, 1); k++)
                    {
                        float h = dh / N(6, 1), w = (k & 1) == 1 ? 0.36f : 0.26f;
                        using (b.Of(Finish.Stone)) b.RoundBox(V(s * (dw / 2 + w / 2 - 0.01f), h * (k + 0.5f), 0.1f), V(w, h - 0.016f, 0.36f), 0.03f, StoneOf(7 + s, k, null, 0.15f).Lightened(0.1f), 1);
                    }
                using (b.PushXf(new Transform3D(Basis.Identity.Scaled(V(1f, 0.72f, 1f)), V(0, dh - 0.42f, 0)))) ArchStones(b, Vector3.Zero, 0.84f, 0.32f, 9, -0.1f, 0.3f, 5, null, null, 1f, 1.25f);
                var fill = new Vector3[11];
                for (int k = 0; k <= 10; k++) fill[k] = V(Mathf.Cos(Mathf.Pi * k / 10f) * 0.86f, dh - 0.42f + Mathf.Sin(Mathf.Pi * k / 10f) * 0.62f, 0.02f);
                // (what is over the lintel, inside the arch)
                Span<Vector3> over = [V(-0.64f, dh, 0.02f), V(0.64f, dh, 0.02f), fill[3], fill[4], fill[5], fill[6], fill[7]];
                b.Fan(Palette.WoodDark, Fwd, over);
                Rosette(b, V(0, dh + 0.1f, 0f), X, Fwd, 0.1f, Palette.Gold, MillRed, 8);
            }
            // where the plaster came off
            if (Rich) foreach (var (a, y, sd) in new[] { (0.95f, 1.2f, 4), (-1.25f, 0.9f, 9), (2.7f, 2.0f, 21), (-2.75f, 1.0f, 23) }) BuildingMesher.BareBrick(b, MillFace(a, y), 0f, y, sd);
            // a millstone worn out, its furrows still on it
            using (b.PushXf(new Transform3D(new Basis(Y, 0.5f) * new Basis(X, 1.4f), V(-1.95f, 0.93f, -3.44f))))
            {
                using (b.Of(Finish.Stone)) Turn(b, Vector3.Zero, Palette.Stone.Lightened(0.05f), 24, 0.17f, -0.12f, 0.78f, -0.12f, 0.82f, -0.08f, 0.82f, 0.08f, 0.78f, 0.12f, 0.17f, 0.12f, 0.17f, -0.12f);
                for (int k = 0; k < N(8, 0); k++)
                    foreach (int s in Sides) b.Beam(D(Mathf.Tau * k / 8f) * 0.22f + Y * (s * 0.122f), D(Mathf.Tau * k / 8f + 0.22f) * 0.74f + Y * (s * 0.122f), 0.035f, 0.012f, Palette.StoneDark.Darkened(0.2f));
            }
            if (Rich) BuildingMesher.Vine(b, MillFace(1.38f, 1.6f), 0f, -0.02f, 3.05f, 7, (_, _) => true, -1f, 3.15f, 0.05f, snow);
            for (int i = 0; i < N(16, 4); i++)
            {
                float a = 0.45f + i * 0.36f; if (Mathf.Abs(a - 1.38f) < 0.2f) continue;
                var p = YDir(a) * (MillFootR + 0.18f + 0.15f * H(4, i)); p.Y = -0.05f;
                Tuft(b, p, 0.22f + 0.14f * H(3, i), i);
                if (i % 2 == 0) Bloom(b, p + YDir(a + 0.03f) * 0.1f, 0.3f, FieldFlowers[(i / 2) % 6], i % 3, i);
            }
        }

        /// <summary>The loft's outside: the stage round it, the hoop over it.</summary>
        static void MillStage(MeshBuilder b, bool snow)
        {
            const float ys = 3.62f, ro = 3.86f;
            int K = N(28, 14);
            Color pale = Palette.WoodLight, dk = Palette.WoodDark, wood = Palette.Wood;
            using (b.Of(Finish.Wood))
                for (int k = 0; k < K; k++)
                {
                    float a0 = Mathf.Tau * k / K + 0.006f, a1 = Mathf.Tau * (k + 1) / K - 0.006f, ri = MillOuter(ys) - 0.03f;
                    var c = snow ? SnowC : Vary(pale, 5, k, 0.2f);
                    Vector3 P(float a, float r, float y) => YDir(a) * r + Y * y;
                    b.Fan(c, Y, [P(a0, ri, ys), P(a1, ri, ys), P(a1, ro, ys), P(a0, ro, ys)]);
                    b.Fan(pale.Darkened(0.25f), -Y, [P(a0, ri, ys - 0.07f), P(a1, ri, ys - 0.07f), P(a1, ro, ys - 0.07f), P(a0, ro, ys - 0.07f)]);
                    b.Fan(pale.Darkened(0.1f), YDir((a0 + a1) / 2), [P(a0, ro, ys), P(a1, ro, ys), P(a1, ro, ys - 0.07f), P(a0, ro, ys - 0.07f)]);
                }
            MillHoop(b, ys - 0.12f, ro - 0.12f, 0.07f, 0.06f, dk, 28);
            const int posts = 14;
            for (int k = 0; k < posts; k++)
            {
                float a = Mathf.Tau * (k + 0.5f) / posts; var d = YDir(a);
                b.Beam(d * (MillOuter(ys) - 0.05f) + Y * (ys - 0.13f), d * (ro - 0.03f) + Y * (ys - 0.13f), 0.1f, 0.12f, dk);
                if (Rich || (k & 1) == 0) Loft(b, wood, 7, new[] { MillAt(a, 2.72f, 0.01f), MillAt(a, 3.05f, 0.2f), d * (ro - 0.16f) + Y * 3.46f }, new[] { 0.055f, 0.06f, 0.05f });
                if (Rich) Turn(b, d * (ro - 0.07f) + Y * ys, DecorMeshes.White, 8, 0.055f, 0, 0.055f, 0.1f, 0.035f, 0.16f, 0.05f, 0.4f, 0.03f, 0.62f, 0.055f, 0.7f, 0.055f, 0.82f, 0.07f, 0.85f, 0.045f, 0.92f, 0, 0.95f);
                else b.Beam(d * (ro - 0.07f) + Y * ys, d * (ro - 0.07f) + Y * (ys + 0.85f), 0.08f, 0.08f, DecorMeshes.White);
                for (int q = 1; q < N(4, 0); q++)
                {
                    var e = YDir(a + Mathf.Tau / posts * q / 4f) * (ro - 0.07f) + Y * ys;
                    b.Limb(new[] { e, e + Y * 0.22f, e + Y * 0.74f }, new[] { 0.014f, 0.026f, 0.014f }, DecorMeshes.White, 5);
                }
            }
            var rail = new Vector3[N(43, 15)];
            for (int k = 0; k < rail.Length; k++) rail[k] = YDir(Mathf.Tau * k / (rail.Length - 1f) + Mathf.Pi / posts) * (ro - 0.07f) + Y * (ys + 0.75f);
            b.Tube(rail, 0.038f, MillRed, N(6, 4), false);
            if (Rich) foreach (int k in new[] { 1, 3, 5, 8, 10, 12 }) { float a = Mathf.Tau * (k + 1) / posts; BuildingMesher.FlowerBox(b, YDir(a) * (ro + 0.08f) + Y * (ys + 0.5f), MillAlong(a), YDir(a), 0.95f, k + 3, snow); }
            MillHoop(b, 5.1f, MillOuter(5.1f), 0.08f, 0.07f, dk, 36);
            if (Rich) foreach (var (a, y, sd) in new[] { (-1.15f, 4.3f, 9), (1.3f, 4.6f, 17) }) BuildingMesher.BareBrick(b, MillFace(a, y), 0f, y, sd);
        }

        /// <summary>The upper tower and the cap: an ogee of shingles, its curb with painted points, the gable for the shaft, the tail
        /// pole.</summary>
        static void MillCap(MeshBuilder b, bool snow)
        {
            Color dk = Palette.WoodDark, wood = Palette.Wood, gold = Palette.Gold;
            if (Rich) foreach (var (a, y, sd) in new[] { (0.1f, 7.4f, 11), (-2.4f, 6.2f, 25), (1.9f, 7.0f, 27) }) BuildingMesher.BareBrick(b, MillFace(a, y), 0f, y, sd);
            MillHoop(b, 8.86f, MillOuter(8.86f), 0.17f, 0.22f, dk);
            for (int k = 0; k < N(32, 0); k++)
            {
                float a = Mathf.Tau * k / 32f; var d = YDir(a);
                Vector3 P(float o, float y) => YDir(a + o) * 2.98f + Y * y;
                using (b.Of(Finish.Wood)) b.Fan((k & 1) == 0 ? DecorMeshes.White : MillRed, d, [P(-0.092f, 8.8f), P(0.092f, 8.8f), P(0.055f, 8.56f), P(0, 8.46f), P(-0.055f, 8.56f)]);
            }
            ReadOnlySpan<Vector2> prof = [new(3.02f, 8.72f), new(3f, 9.1f), new(2.72f, 9.75f), new(2.2f, 10.35f), new(1.5f, 10.8f), new(0.85f, 11.1f), new(0.42f, 11.4f), new(0.2f, 11.8f)];
            var under = new Vector2[prof.Length]; prof.CopyTo(under);
            using (b.Of(Finish.Wood)) b.Lathe(Vector3.Zero, under, Rich ? MillShingle.Darkened(0.35f) : snow ? SnowC : MillShingle, N(24, 14));
            b.Lathe(Vector3.Zero, new Vector2[] { new(2.6f, 8.74f), new(3.02f, 8.72f) }, dk.Darkened(0.2f), N(24, 14));
            if (Rich)
            {
                int j = 0;
                for (int i = 0; i + 1 < prof.Length; i++)
                {
                    int m = Math.Max(1, Mathf.RoundToInt(prof[i].DistanceTo(prof[i + 1]) / 0.32f));
                    for (int q = 0; q < m; q++, j++) ShingleRing(b, prof[i].Lerp(prof[i + 1], q / (float)m), prof[i].Lerp(prof[i + 1], (q + 1f) / m), j, snow);
                }
            }
            using (b.Of(Finish.Metal)) Turn(b, Vector3.Zero, gold, 12, 0.24f, 11.7f, 0.3f, 11.76f, 0.16f, 11.86f, 0.12f, 12f, 0.24f, 12.14f, 0.16f, 12.3f, 0.05f, 12.42f, 0, 12.6f);
            BuildingMesher.Weathercock(b, V(0, 12.5f, 0), X);

            // the gable the shaft comes out of, a gilded sun round it
            const float zf = -2.95f;
            using (b.Of(Finish.Wood))
            {
                b.Fan(MillBlue, Fwd, [V(-1.05f, 8.95f, zf), V(1.05f, 8.95f, zf), V(1.05f, 9.7f, zf), V(0, 10.75f, zf), V(-1.05f, 9.7f, zf)]);
                foreach (int s in Sides) b.Fan(MillBlue.Darkened(0.12f), X * s, [V(s * 1.05f, 8.95f, zf), V(s * 1.05f, 9.7f, zf), V(s * 1.05f, 9.7f, -1.5f), V(s * 1.05f, 8.95f, -1.5f)]);
                b.Fan(dk, -Y, [V(-1.05f, 8.95f, zf), V(1.05f, 8.95f, zf), V(1.05f, 8.95f, -2.2f), V(-1.05f, 8.95f, -2.2f)]);
            }
            BuildingMesher.SweptGable(b, 1.3f, 9.55f, 1.3f, zf - 0.22f, -1f, "shingles", MillShingle, DecorMeshes.White, 6, 0.1f, 0.06f, snow, 0.12f, 0.8f);
            var hub = V(0, MillAxleY, 0);
            for (int k = 0; k < N(12, 0); k++)
            {
                float a = Mathf.Tau * k / 12f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                using (b.Of(Finish.Metal)) b.Limb(hub + Z(zf - 0.02f) + d * 0.48f, hub + Z(zf - 0.02f) + d * ((k & 1) == 0 ? 0.7f : 0.84f), 0.05f, 0.012f, gold, 4);
            }
            b.Spike(V(0, 10.9f, zf - 0.2f), 0.5f, gold);
            b.Cylinder(hub + Z(-1.5f), hub + Z(zf - 0.45f), 0.36f, 0.33f, dk, N(12, 8));
            using (b.Of(Finish.Metal)) b.TurnedZ(hub + Z(zf - 0.2f), new Vector2[] { new(0.34f, -0.06f), new(0.4f, -0.05f), new(0.4f, 0.05f), new(0.34f, 0.06f) }, MillIron, N(14, 8));

            // the tail pole, its stays, the wheel that winds the cap into the wind
            var t0 = V(0, 9.3f, 2.4f); var t1 = V(0, 4.55f, 4.35f);
            Loft(b, wood, 8, new[] { t0, t0.Lerp(t1, 0.5f), t1 }, new[] { 0.13f, 0.12f, 0.1f });
            foreach (int s in Sides)
            {
                Loft(b, wood, 7, new[] { V(s * 2.7f, 9f, 0.8f), V(s * 1.5f, 6.9f, 2.95f), V(0, 5.2f, 4.08f) }, Same(0.07f, 3));
                b.Beam(V(s * 2.4f, 8.95f, 1.6f), V(s * 0.1f, 8.95f, 2.75f), 0.12f, 0.14f, dk);
            }
            using (b.PushXf(DecorMeshes.Turned(Vector3.Back, Mathf.Pi / 2f, V(0.16f, 4.8f, 4.26f)))) CartWheel(b, 0.42f, 0.07f, 8, MillRed);
            b.Rope(new[] { V(0.1f, 4.7f, 4.3f), V(0.2f, 4.2f, 4.1f), V(0.1f, 3.75f, 3.78f) }, 0.018f, PropMeshes.Rope, N(5, 3));
        }

        static Vector3 Z(float z) => new(0, 0, z);

        /// <summary>A course of shingles round the cap from the ring a up to c (radius, height).</summary>
        static void ShingleRing(MeshBuilder b, Vector2 a, Vector2 c, int j, bool snow)
        {
            int cnt = Math.Max(8, Mathf.RoundToInt(Mathf.Tau * a.X / 0.36f));
            var up = (c - a).Normalized(); var out_ = new Vector2(up.Y, -up.X);
            using var _ = b.Of(Finish.Wood);
            for (int k = 0; k < cnt; k++)
            {
                float half = 0.5f * (j & 1), a0 = Mathf.Tau * (k + half) / cnt, a1 = Mathf.Tau * (k + 1 + half) / cnt, am = (a0 + a1) / 2, g = 0.012f / a.X * 2f;
                Vector3 P(float w, float t, float o) { var q = a.Lerp(c, t) + out_ * o; return YDir(w) * q.X + Y * q.Y; }
                var col = Vary(MillShingle, 41 + j, k, 0.3f);
                if (H(42 + j, k) < 0.12f) col = col.Lerp(Palette.Hex("#c9b48c"), 0.4f);
                if (snow && j > 3) col = SnowC; else if (!snow && H(43, k / 3 + j * 7) < 0.12f) col = col.Lerp(BuildingMesher.MossDark, 0.5f);
                Vector3 p2 = P(a1 - g, 0.06f, 0.075f), p3 = P(am, -0.1f, 0.08f), p4 = P(a0 + g, 0.06f, 0.075f), n = YDir(am) * out_.X + Y * out_.Y;
                b.Fan(col, n, [P(a0 + g, 1.12f, 0), P(a1 - g, 1.12f, 0), p2, p3, p4]);
                b.Fan(col.Darkened(0.3f), n - Y, [p2, p3, P(am, -0.1f, 0), P(a1 - g, 0.06f, 0)]);
                b.Fan(col.Darkened(0.3f), n - Y, [p3, p4, P(a0 + g, 0.06f, 0), P(am, -0.1f, 0)]);
            }
        }

        /// <summary>The four sails about their hub: tapered stocks, lattices that twist toward the hub, cloth filled by the wind with a red
        /// hem, a blue board along the leading edge.</summary>
        static void MillSailsLook(MeshBuilder b)
        {
            using (b.Of(Finish.Metal))
            {
                b.TurnedZ(Vector3.Zero, new Vector2[] { new(0, -0.52f), new(0.16f, -0.46f), new(0.3f, -0.34f), new(0.38f, -0.2f), new(0.46f, -0.16f), new(0.46f, 0), new(0.4f, 0.1f), new(0, 0.1f) }, MillIron, N(12, 8));
                b.TurnedZ(Vector3.Zero, new Vector2[] { new(0, -0.68f), new(0.1f, -0.62f), new(0.22f, -0.46f), new(0.2f, -0.4f) }, Palette.Gold, N(10, 6));
            }
            Color stock = Palette.Wood, lath = Palette.WoodLight;
            float Tw(float y) => Mathf.DegToRad(24f - 20f * (y - 1.2f) / 5.4f);
            Vector3 P(float x, float y, float o = 0f) => V(x * Mathf.Cos(Tw(y)), y, -0.18f - 0.01f * y + x * Mathf.Sin(Tw(y)) - o);
            int rows = N(11, 5);
            float Yr(int i) => 1.25f + 5.3f * i / rows;
            for (int q = 0; q < 4; q++)
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, q * Mathf.Pi / 2f), Vector3.Zero)))
                {
                    using (b.Of(Finish.Wood)) b.Sweep(new[] { V(0, 0.1f, -0.12f), V(0, 3.2f, -0.16f), V(0, 6.6f, -0.24f) }, new[] { 0.12f, 0.095f, 0.055f }, new[] { 0.15f, 0.115f, 0.06f }, stock, N(8, 4), n: 3f);
                    foreach (float y in new[] { 0.75f, 1.15f }) using (b.Of(Finish.Metal)) b.Box(V(0, y, -0.14f), V(0.33f, 0.07f, 0.27f), MillIron);
                    var edge = new float[] { -0.3f, 0.72f, 1.38f };
                    for (int i = 0; i <= rows; i++) b.Beam(P(-0.3f, Yr(i)), P(1.38f, Yr(i)), 0.042f, 0.042f, lath);
                    foreach (float x in Rich ? edge : new[] { 1.38f }) for (int i = 0; i < rows; i++) b.Beam(P(x, Yr(i)), P(x, Yr(i + 1)), 0.042f, 0.042f, lath);
                    // the cloth: bellied between its laths
                    int nx = N(6, 2);
                    Vector3 Cl(int i, int j) => P(0.05f + 1.3f * j / nx, Yr(i), 0.03f + 0.09f * Mathf.Sin(Mathf.Pi * j / nx) * ((i & 1) == 0 ? 0.7f : 1.25f));
                    void Cloth(int i0, int i1, Color c)
                    {
                        var g = new Vector3[i1 - i0 + 1, nx + 1];
                        for (int i = i0; i <= i1; i++) for (int j = 0; j <= nx; j++) g[i - i0, j] = Cl(i, j);
                        using (b.Of(Finish.Cloth)) b.Grid(g, c, inside: (i, j) => g[i, j] + Vector3.Back, doubleSided: true, colorAt: (i, _) => Tone(c, -0.05f * (i & 1)));
                    }
                    Cloth(1, rows - 1, MillCloth); Cloth(rows - 1, rows, MillRed);
                    foreach (int s in Sides) using (b.Of(Finish.Wood)) b.Fan(MillBlue, V(0, 0, -s), [P(-0.06f, Yr(0), 0.012f * s), P(-0.06f, Yr(rows), 0.012f * s), P(-0.32f, Yr(rows), 0.03f + 0.012f * s), P(-0.32f, Yr(0), 0.03f + 0.012f * s)]);
                }
        }

        /// <summary>A window through the wall (its glass shows inside and out), facing yaw a at height wy, under a hood of stones.</summary>
        static void MillWindow(MeshBuilder b, float a, float wy, bool box = true, bool inside = true)
        {
            const float w = 0.56f, h = 0.76f;
            float r = MillOuter(wy);
            Vector3 n = YDir(a), u = MillAlong(a), p = n * r + Y * (wy - h / 2);
            using (b.PushXf(new Transform3D(new Basis(Y, a), n * (r - MillWallT / 2) + Y * wy))) b.Box(Vector3.Zero, V(w + 0.16f, h + 0.16f, MillWallT + 0.06f), Palette.WoodDark);
            DecorMeshes.Window(b, p, u, n, w, h, (int)(a * 9f + wy * 5f) & 63, Palette.WoodDark, MillRed, box, 0.06f);
            if (Rich) for (int k = 0; k < 5; k++)
            {
                float t = (k - 2) / 2f;
                using (b.Of(Finish.Stone)) BuildingMesher.Pillow(b, p + Y * (h + 0.1f + 0.05f * (1f - t * t)) + u * (t * w * 0.62f - 0.085f) - n * 0.03f, u, Y, n, 0.17f, 0.22f, 0.16f, StoneOf(3, k, null, 0.1f).Lightened(0.1f), 7 * k + (int)wy, 0.025f, 0.01f);
            }
            if (!inside) return;
            var pi = n * (r - MillWallT - 0.035f) + Y * (wy - h / 2);
            b.Use(Mat.NightGlow); b.Slab(pi + Y * (h / 2), u, -n, V(w, h, 0.02f), Palette.Glass, true); b.Use(Mat.Toon);
            foreach (int s in Sides) { b.Slab(pi + Y * (h / 2) + u * (s * (w / 2 + 0.03f)), u, -n, V(0.06f, h + 0.1f, 0.08f), Palette.Wood, true); b.Slab(pi + Y * (s < 0 ? -0.03f : h + 0.03f), u, -n, V(w + 0.12f, 0.06f, s < 0 ? 0.16f : 0.08f), Palette.Wood, true); }
            if (Rich) BuildingMesher.Panes(b, pi, u, -n, w, h, 0.012f, (int)(wy * 7f), true);
        }

        /// <summary>A wooden gear on the shaft: a rim on arms, cogs of pale wood standing down out of it (or up).</summary>
        static void MillGear(MeshBuilder b, float y, float r, int cogs, bool down)
        {
            Color wood = Palette.Wood, dk = Palette.WoodDark, pale = Palette.WoodLight;
            if (Rich) Turn(b, Y * y, wood, 20, r * 0.72f, -0.06f, r, -0.06f, r + 0.02f, -0.04f, r + 0.02f, 0.04f, r, 0.06f, r * 0.72f, 0.06f, r * 0.7f, 0, r * 0.72f, -0.06f);
            else b.Cylinder(Y * (y - 0.06f), Y * (y + 0.06f), r, r, wood, 10);
            for (int k = 0; k < N(4, 0); k++) { var d = D(k * Mathf.Pi / 2f); b.Beam(Y * y + d * 0.08f, Y * y + d * (r * 0.8f), 0.09f, 0.08f, dk); }
            for (int k = 0; k < N(cogs, cogs / 2); k++)
            {
                var d = D(Mathf.Tau * k / N(cogs, cogs / 2)); float s = down ? -1f : 1f;
                b.Limb(Y * (y + s * 0.03f) + d * (r * 0.88f), Y * (y + s * 0.15f) + d * (r * 0.88f), 0.036f, 0.026f, pale, N(6, 4));
            }
        }

        static void MillShaftLook(MeshBuilder b)
        {
            float f = MillFloor;
            using (b.Of(Finish.Stone))
            {
                Turn(b, Y * (f + 0.66f), Palette.Stone, 22, 0, 0, 0.76f, 0, 0.79f, 0.02f, 0.79f, 0.14f, 0.76f, 0.16f, 0.14f, 0.165f, 0.12f, 0.13f, 0, 0.13f);
                if (Rich) for (int k = 0; k < 8; k++) b.Beam(Y * (f + 0.826f) + D(Mathf.Tau * k / 8f) * 0.18f, Y * (f + 0.826f) + D(Mathf.Tau * k / 8f + 0.25f) * 0.72f, 0.035f, 0.008f, Palette.StoneDark.Darkened(0.15f));
            }
            using (b.Of(Finish.Metal)) { Turn(b, Y * (f + 0.74f), MillIron, 22, 0.785f, -0.025f, 0.8f, -0.02f, 0.8f, 0.02f, 0.785f, 0.025f); b.Box(Y * (f + 0.84f), V(0.62f, 0.03f, 0.09f), MillIron); }
            b.Cylinder(Y * (f + 0.82f), Y * (MillCut + 0.1f), 0.11f, 0.11f, Palette.WoodDark, N(8, 6), smooth: false);
            using (b.Of(Finish.Metal)) foreach (float y in new[] { f + 1.0f, f + 2.0f }) Turn(b, Y * y, MillIron, 10, 0.112f, -0.03f, 0.128f, -0.025f, 0.128f, 0.025f, 0.112f, 0.03f);
            MillGear(b, MillCut - 0.24f, 0.44f, 14, true);
        }

        static void MillShaftLoftLook(MeshBuilder b)
        {
            b.Cylinder(Y * (MillCut + 0.1f), Y * MillCut2, 0.11f, 0.11f, Palette.WoodDark, N(8, 6), smooth: false);
            using (b.Of(Finish.Metal)) Turn(b, Y * (MillCut + 0.9f), MillIron, 10, 0.112f, -0.03f, 0.128f, -0.025f, 0.128f, 0.025f, 0.112f, 0.03f);
            MillGear(b, MillCut2 - 0.24f, 0.46f, 14, false);
        }

        /// <summary>The door's leaf from its hinge toward -x: planks, strap hinges, a ring.</summary>
        static void MillDoorLook(MeshBuilder b)
        {
            float w = MillDoorW - 0.06f, h = MillDoorH - 0.06f;
            Palings(b, V(-w / 2, MillDoorH / 2 - 0.02f, 0), X, Fwd, w, h, 0.07f, 6, MillGreen, 3);
            using var _ = b.Of(Finish.Metal);
            foreach (float y in new[] { 0.4f, MillDoorH - 0.55f })
                foreach (int s in Sides)
                {
                    b.Box(V(-w * 0.42f, y, s * 0.045f), V(w * 0.8f, 0.09f, 0.022f), MillIron);
                    b.Fan(MillIron, V(0, 0, s), [V(-w * 0.8f, y - 0.11f, s * 0.05f), V(-w * 0.93f, y, s * 0.05f), V(-w * 0.8f, y + 0.11f, s * 0.05f), V(-w * 0.76f, y, s * 0.05f)]);
                    for (int k = 0; k < 4; k++) b.Rivet(V(-w * (0.1f + 0.2f * k), y, s * 0.056f), V(0, 0, s), 0.022f, MillIron.Lightened(0.1f));
                }
            foreach (int s in Sides)
                using (b.PushXf(DecorMeshes.Turned(X, Mathf.Pi / 2f, V(-w + 0.16f, 1.0f, s * 0.06f)))) Ring(b, Vector3.Zero, 0.065f, 0.012f, Palette.Gold, N(12, 6), N(5, 3));
        }

        // ------------------------------------------------------------------ inside

        /// <summary>The ground floor: the tun, the hopper on its horse, the flour's spout, sacks, the ladder, a bench, a barrel, a
        /// lantern, a shelf.</summary>
        static void MillRoom(MeshBuilder b)
        {
            float f = MillFloor;
            Color wood = Palette.Wood, dk = Palette.WoodDark, pale = Palette.WoodLight, flour = Palette.Hex("#fbf6ea");
            // the tun the stones lie in
            Tub(b, Y * f, 0.99f, 0.95f, 0.56f, wood, null, 0.8f, 20, 5);
            Turn(b, Y * f, dk, 24, 0.8f, 0.63f, 0.8f, 0.55f, 0.99f, 0.55f, 1.01f, 0.57f, 1.01f, 0.61f, 0.99f, 0.63f, 0.8f, 0.63f);
            b.Cylinder(Y * (f + 0.6f), Y * (f + 0.645f), 0.82f, 0.82f, flour, N(20, 10), false, true);
            // the hopper on its horse, full of grain
            foreach (float sx in new[] { -0.6f, 0.6f })
                foreach (float sz in new[] { -0.45f, 0.45f }) Loft(b, dk, 7, new[] { V(sx, f + 0.62f, sz), V(sx * 0.86f, f + 1.0f, sz * 0.86f), V(sx * 0.7f, f + 1.56f, sz * 0.7f) }, new[] { 0.045f, 0.035f, 0.045f });
            foreach (int s in Sides)
            {
                b.RoundBeam(V(s * 0.42f, f + 1.5f, -0.42f), V(s * 0.42f, f + 1.5f, 0.42f), 0.07f, 0.09f, dk, 0.02f);
                b.RoundBeam(V(-0.52f, f + 1.56f, s * 0.31f), V(0.52f, f + 1.56f, s * 0.31f), 0.06f, 0.07f, dk, 0.02f);
            }
            const float t = 0.44f, m = 0.13f;
            float y0 = f + 1.36f, y1 = f + 1.95f;
            using (b.Of(Finish.Wood))
                for (int i = 0; i < 4; i++)
                    using (b.PushXf(new Transform3D(new Basis(Y, i * Mathf.Pi / 2f), Vector3.Zero)))
                    {
                        for (int k = 0; k < N(4, 1); k++)
                        {
                            float a = k / (float)N(4, 1), c = (k + 1f) / N(4, 1), wa = Mathf.Lerp(m, t, a), wc = Mathf.Lerp(m, t, c), ya = Mathf.Lerp(y0, y1, a), yc = Mathf.Lerp(y0, y1, c) - 0.006f;
                            b.Fan(Vary(wood, 6, k + i * 5, 0.14f), Fwd - Y * 0.4f, [V(-wa, ya, -wa), V(wa, ya, -wa), V(wc, yc, -wc), V(-wc, yc, -wc)]);
                        }
                        b.Fan(wood.Darkened(0.25f), Vector3.Back + Y * 0.4f, [V(-m, y0, -m + 0.03f), V(m, y0, -m + 0.03f), V(t, y1, -t + 0.03f), V(-t, y1, -t + 0.03f)]);
                        b.Beam(V(-t - 0.02f, y1, -t), V(t + 0.02f, y1, -t), 0.05f, 0.06f, dk);
                    }
            using (b.Of(Finish.Straw)) b.Lump(Y * (y1 - 0.1f), V(0.42f, 0.15f, 0.42f), Palette.Straw, 8, N(2, 0), 0.05f, 0.1f, 0.05f, box: 0.7f);
            b.Beam(V(0.1f, f + 1.34f, 0), V(0.3f, f + 1.24f, 0), 0.16f, 0.06f, pale);
            // the flour's spout and the sack it runs into
            b.Beam(V(0.85f, f + 0.52f, -0.05f), V(1.28f, f + 0.7f - 0.28f, -0.1f), 0.18f, 0.05f, wood);
            foreach (int s in Sides) b.Beam(V(0.85f, f + 0.56f, -0.05f + s * 0.09f), V(1.28f, f + 0.46f, -0.1f + s * 0.09f), 0.025f, 0.09f, dk);
            using (b.Of(Finish.Cloth)) { Turn(b, V(1.42f, f, -0.1f), MillSack, 14, 0, 0, 0.22f, 0.01f, 0.27f, 0.08f, 0.26f, 0.26f, 0.27f, 0.4f, 0.31f, 0.44f, 0.31f, 0.38f, 0.29f, 0.35f); }
            b.Lump(V(1.42f, f + 0.37f, -0.1f), V(0.24f, 0.12f, 0.24f), flour, 4, N(1, 0), 0.06f);
            int q = 0;
            foreach (var (sa, sr) in MillSacks) { Sack(b, YDir(sa) * sr + Y * f, 1f, q % 2 == 0 ? MillSack : Tone(MillSack, -0.08f)); q++; }
            if (Rich) Sack(b, YDir(2.35f) * 2.6f + Y * (f + 0.5f), 0.85f, MillSack.Lightened(0.2f));
            // the ladder up through the hatch
            foreach (int s in Sides)
            {
                b.RoundBeam(V(MillLadFootX, f, MillLadZ + s * 0.25f), V(MillLadTopX, MillLadTop, MillLadZ + s * 0.25f), 0.05f, 0.075f, wood, 0.015f);
                b.Sphere(V(MillLadTopX, MillLadTop + 0.02f, MillLadZ + s * 0.25f), 0.05f, dk, N(6, 4), N(8, 5));
            }
            for (float y = f + 0.3f; y < MillLadTop - 0.1f; y += 0.3f) b.Limb(V(MillLadX(y), y, MillLadZ - 0.27f), V(MillLadX(y), y, MillLadZ + 0.27f), 0.024f, 0.024f, pale, N(6, 4));
            // the bench and the barrel by the left wall
            using (b.PushXf(new Transform3D(new Basis(Y, 1.35f + Mathf.Pi / 2f), YDir(1.35f) * MillBenchR + Y * f)))
            {
                b.RoundBox(V(0, 0.42f, 0), V(1.2f, 0.07f, 0.36f), 0.025f, wood, 2);
                b.RoundBeam(V(-0.5f, 0.2f, 0), V(0.5f, 0.2f, 0), 0.05f, 0.07f, dk, 0.015f);
                foreach (int s in Sides) { b.RoundBox(V(s * 0.46f, 0.2f, 0), V(0.07f, 0.4f, 0.26f), 0.02f, dk, 1); b.RoundBox(V(s * 0.46f, 0.03f, 0), V(0.1f, 0.06f, 0.36f), 0.02f, dk, 1); }
            }
            using (b.PushXf(new Transform3D(Basis.Identity.Scaled(V(0.84f, 0.88f, 0.84f)), YDir(0.75f) * MillBarrelR + Y * f))) PropMeshes.Build(b, "barrel", -1, 3);
            Plain(b);
            // posts round the wall, a shelf of the miller's things, a broom
            foreach (float a in new[] { 0.42f, -0.42f, 1.72f, -1.3f, -2.72f, 2.9f }) b.RoundBeam(YDir(a) * (MillOuter(f) - MillWallT - 0.02f) + Y * f, YDir(a) * (MillOuter(MillCut) - MillWallT - 0.02f) + Y * (MillCut - 0.01f), 0.14f, 0.12f, dk, 0.03f);
            using (b.PushXf(new Transform3D(new Basis(Y, -1.72f), YDir(-1.72f) * (MillOuter(f + 1.4f) - MillWallT - 0.16f) + Y * (f + 1.38f))))
            {
                b.RoundBox(Vector3.Zero, V(0.9f, 0.05f, 0.24f), 0.015f, wood, 1);
                foreach (int s in Sides) b.Arch(V(s * 0.34f, -0.24f, -0.1f), Vector3.Back, 0.18f, 0.2f, 0.04f, 0.04f, dk);
                if (Rich) { Jar(b, V(-0.32f, 0.025f, 0), Palette.Hex("#e3bd6a")); Jar(b, V(-0.16f, 0.025f, 0.02f), Palette.Hex("#c98a5a")); PropMeshes.Loaf(b, V(0.1f, 0.03f, 0.02f), 0.4f); Mug(b, V(0.34f, 0.025f, 0.02f), Palette.Fabric[5]); }
            }
            var br = YDir(-2.35f) * (MillOuter(f) - MillWallT - 0.3f);
            if (Rich)
            {
                b.Limb(br + Y * (f + 0.3f), YDir(-2.35f) * (MillOuter(f + 1.5f) - MillWallT - 0.06f) + Y * (f + 1.45f), 0.018f, 0.016f, pale, 6);
                for (int k = 0; k < 14; k++) b.Blade(br + Y * (f + 0.34f) + D(k * 2.4f) * 0.02f, br + Y * (f + 0.01f) + D(k * 2.4f) * (0.05f + 0.09f * H(5, k)), 0.014f, Vary(Palette.Straw, 7, k, 0.2f), 0.05f, 1);
            }
            // the lantern on its bracket, right of the door
            var lamp = YDir(-0.75f) * (MillOuter(2.3f) - MillWallT - 0.2f) + Y * f;
            MillLamp(b, YDir(-0.75f) * (MillOuter(2.3f) - MillWallT) + Y * (f + 2.2f), lamp + Y * 2.2f, 0.06f);
        }

        /// <summary>A lantern on an arm from the wall (at) to over.</summary>
        static void MillLamp(MeshBuilder b, Vector3 at, Vector3 over, float drop)
        {
            using (b.Of(Finish.Metal)) Rod(b, 0.016f, MillIron, at - Y * 0.12f, at.Lerp(over, 0.35f) + Y * 0.02f, over);
            b.HangingLantern(over, drop, 0.95f);
        }

        /// <summary>The loft: the grain's bin with its chute down to the hopper, sacks, a crate of apples, a lantern.</summary>
        static void MillLoftRoom(MeshBuilder b)
        {
            float f = MillLoft;
            Color wood = Palette.Wood, dk = Palette.WoodDark, pale = Palette.WoodLight;
            var c = V(-0.72f, f, -0.15f);
            foreach (int s in Sides)
            {
                Palings(b, c + V(0, 0.35f, s * 0.44f), X, V(0, 0, s), 0.7f, 0.66f, 0.04f, 4, wood, 3 + s);
                Palings(b, c + V(s * 0.34f, 0.35f, 0), Vector3.Back, X * s, 0.88f, 0.66f, 0.04f, 5, wood, 6 + s);
                foreach (float y in new[] { 0.12f, 0.6f }) { b.RoundBox(c + V(0, y, s * 0.465f), V(0.76f, 0.08f, 0.04f), 0.012f, dk, 1); b.RoundBox(c + V(s * 0.365f, y, 0), V(0.04f, 0.08f, 0.94f), 0.012f, dk, 1); }
            }
            using (b.Of(Finish.Straw)) b.Lump(c + Y * 0.58f, V(0.33f, 0.16f, 0.43f), Palette.Straw, 8, N(2, 0), 0.05f, 0.1f, 0.05f, box: 0.7f);
            b.Beam(V(-0.36f, f + 0.25f, -0.15f), V(-0.12f, f + 0.02f, -0.15f), 0.18f, 0.12f, dk);
            // a scoop standing in the grain
            b.Limb(c + V(0.05f, 0.66f, 0.1f), c + V(0.16f, 1.02f, 0.22f), 0.016f, 0.014f, pale, N(6, 4));
            using (b.PushXf(V(MillCrateX, f, 0.1f))) { PropMeshes.Build(b, "crate", -1, 4); Plain(b); }
            foreach (var (x, z, _) in MillLoftSacks) Sack(b, V(x, f, z), 1f, MillSack);
            if (Rich) Sack(b, V(-1.75f, f + 0.42f, 0.98f), 0.8f, MillSack.Lightened(0.15f));
            var lamp = MillLoftLamp;
            MillLamp(b, YDir(-0.9f) * (MillOuter(lamp.Y) - MillWallT) + Y * (lamp.Y + 0.3f), lamp + Y * 0.3f, 0.06f);
            foreach (float a in new[] { 0.5f, -0.5f, 1.5f, -1.5f, 2.1f, -2.4f }) b.RoundBeam(YDir(a) * (MillOuter(f) - MillWallT - 0.02f) + Y * f, YDir(a) * (MillOuter(MillCut2) - MillWallT - 0.02f) + Y * (MillCut2 - 0.01f), 0.13f, 0.11f, dk, 0.03f);
        }
    }
}
