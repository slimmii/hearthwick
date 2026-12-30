// The kitchen's, the shop's and the workshops' props: the stove, the oven, cupboards and counters, what stands on shelves,
// barrels, crates and sacks, the smith's and the carpenter's (sketched in tools/blender_sketch/proplook.py, made with
// PropMeshes.Kit.cs).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        static readonly Color CastIron = Palette.Hex("#3a3c44");

        /// <summary>A roast ham on its bone, hung from p.</summary>
        static void Ham(MeshBuilder b, Vector3 p, float s = 1f)
        {
            b.Cylinder(p, p + Y * (-0.12f * s), 0.008f, 0.008f, Rope, 4, false, false);
            using (b.Of(Finish.Leather)) b.Lathe(p - Y * (0.5f * s), new Vector2[] { new(0, 0), new Vector2(0.09f, 0.03f) * s, new Vector2(0.12f, 0.1f) * s, new Vector2(0.1f, 0.2f) * s, new Vector2(0.045f, 0.3f) * s, new Vector2(0.03f, 0.36f) * s, new Vector2(0.04f, 0.38f) * s, new(0, 0.39f * s) }, Palette.Hex("#a8493a"), N(12, 6), colorAt: (i, j) => i > 4 ? Cream : j % 6 == 0 ? Palette.Hex("#e8c0a0") : Palette.Hex("#a8493a"));
        }

        /// <summary>A plait of onions hanging from p, ln long.</summary>
        static void Onions(MeshBuilder b, Vector3 p, float ln)
        {
            b.Cylinder(p, p - Y * ln, 0.01f, 0.01f, Rope, 4, false, false);
            int n = N(9, 4);
            for (int k = 0; k < n; k++)
            {
                var q = p - Y * (ln * (0.22f + 0.78f * k / n)) + D(k * 2.3f) * 0.048f; var c = k % 3 == 0 ? Palette.Hex("#d99a4a") : k % 3 == 1 ? Palette.Hex("#c77f3a") : Palette.Hex("#e8dcc0");
                if (Rich) Turn(b, q - Y * 0.05f, c, 8, 0, 0, 0.034f, 0.012f, 0.05f, 0.045f, 0.036f, 0.078f, 0.01f, 0.1f, 0.006f, 0.12f); else b.Sphere(q, 0.05f, c, 3, 5);
            }
            for (int k = 0; k < N(4, 0); k++) b.Blade(p - Y * 0.13f, p + D(k * 1.7f) * 0.07f - Y * 0.01f, 0.012f, Palette.Hex("#b9a05a"), 0.2f, 2);
        }

        static void Stove(MeshBuilder b, int color, int seed)
        {
            const float d = 0.62f; float zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            Color body = Pick(color, DarkIron), li = body.Lightened(0.14f), dk = CastIron.Darkened(0.12f);
            // bowed feet, a cast body between fluted corners, brass rails
            foreach (int sx in Sides)
                foreach (int sz in Sides) { var o = V(sx * 0.42f, 0, zc + sz * 0.22f); Loft(b, dk, 7, new[] { o + V(sx * 0.03f, 0.015f, sz * 0.03f), o + V(sx * 0.005f, 0.05f, sz * 0.005f), o + V(sx * 0.02f, 0.1f, sz * 0.02f), o + V(0, 0.16f, 0) }, new[] { 0.045f, 0.028f, 0.04f, 0.055f }); }
            using (b.Of(Finish.Metal))
            {
                b.RoundBox(V(0, 0.505f, zc), V(0.98f, 0.75f, d - 0.02f), 0.05f, body, 2);
                b.RoundBox(V(0, 0.15f, zc), V(1.04f, 0.06f, d + 0.04f), 0.02f, dk, 1);
                b.RoundBox(V(0, 0.92f, zc), V(1.1f, 0.075f, d + 0.08f), 0.03f, dk, 2);
            }
            foreach (int s in Sides) if (Rich) Turn(b, V(s * 0.475f, 0.18f, fz + 0.02f), li, 8, 0.045f, 0, 0.045f, 0.06f, 0.028f, 0.09f, 0.034f, 0.34f, 0.028f, 0.6f, 0.045f, 0.63f, 0.045f, 0.7f);
            Rod(b, 0.014f, Brass, V(-0.46f, 0.845f, fz - 0.05f), V(0.46f, 0.845f, fz - 0.05f));
            foreach (float x in new[] { -0.42f, 0f, 0.42f }) b.Sphere(V(x, 0.845f, fz - 0.03f), 0.022f, Brass, 4, 6);
            // the firebox: an arched door with a grate, glowing; the oven's door with its scrolled hinges
            Panel(b, V(-0.22f, 0.5f, fz - 0.002f), X, Fwd, 0.4f, 0.46f, li, body.Darkened(0.15f), 0.045f, 0.03f);
            Span<Vector3> arch = stackalloc Vector3[9];
            for (int i = 0; i < 9; i++) { float a = Mathf.Pi * i / 8f; arch[i] = V(-0.22f + 0.13f * Mathf.Cos(a), 0.49f + 0.13f * Mathf.Sin(a), fz - 0.03f); }
            // (the bed of coals behind the grate breathes, the flames before it lie flat and sway along it)
            var arched = arch.ToArray();
            void Glow(Color c) { b.Fan(c, Fwd, arched); b.Fan(c, Fwd, [V(-0.35f, 0.38f, fz - 0.03f), V(-0.09f, 0.38f, fz - 0.03f), V(-0.09f, 0.49f, fz - 0.03f), V(-0.35f, 0.49f, fz - 0.03f)]); }
            if (b.Dark) Glow(Soot); else b.Flames(V(-0.22f, 0.38f, fz), 0f, 0.4f, () => Glow(FlameOuter));
            foreach (var (x, h) in new[] { (-0.29f, 0.12f), (-0.22f, 0.19f), (-0.15f, 0.13f) })
                b.Flames(V(x, 0.385f, fz), h, x * 7f + 3f, () => b.Fan(FlameInner, Fwd, [V(x - 0.035f, 0.385f, fz - 0.032f), V(x + 0.035f, 0.385f, fz - 0.032f), V(x + 0.02f, 0.385f + h * 0.6f, fz - 0.032f), V(x, 0.385f + h, fz - 0.032f), V(x - 0.02f, 0.385f + h * 0.6f, fz - 0.032f)]), flat: true);
            for (int k = -2; k <= 2; k++) b.Cylinder(V(-0.22f + 0.052f * k, 0.375f, fz - 0.04f), V(-0.22f + 0.052f * k, 0.61f - 0.011f * k * k, fz - 0.04f), 0.009f, 0.009f, dk, 5, false, false);
            b.Box(V(-0.22f, 0.375f, fz - 0.035f), V(0.3f, 0.025f, 0.03f), Brass);
            Knob(b, V(-0.05f, 0.5f, fz - 0.03f), 0.02f);
            Panel(b, V(0.24f, 0.5f, fz - 0.002f), X, Fwd, 0.4f, 0.46f, li, body.Lightened(0.05f), 0.045f, 0.03f);
            Rosette(b, V(0.24f, 0.48f, fz - 0.026f), X, Fwd, 0.095f, Brass, body, 8);
            Rod(b, 0.014f, Brass, V(0.12f, 0.655f, fz - 0.025f), V(0.13f, 0.66f, fz - 0.065f), V(0.35f, 0.66f, fz - 0.065f), V(0.36f, 0.655f, fz - 0.025f));
            Panel(b, V(0, 0.225f, fz - 0.002f), X, Fwd, 0.84f, 0.09f, li, body.Darkened(0.1f), 0.018f, 0.02f);
            // rings on the hob, a copper pot with its lid, a kettle on the boil, a ladle
            foreach (float x in new[] { -0.24f, 0.25f }) if (Rich) Turn(b, V(x, 0.957f, zc), body.Lightened(0.1f), 16, 0.21f, 0, 0.215f, 0.008f, 0.2f, 0.01f, 0.19f, 0.004f, 0, 0.004f);
            var pot = Copper;
            var c = V(-0.24f, 0.965f, zc);
            Turn(b, c, pot, 16, 0, 0, 0.15f, 0, 0.175f, 0.025f, 0.178f, 0.15f, 0.168f, 0.2f, 0.185f, 0.215f, 0.175f, 0.222f, 0.15f, 0.225f, 0.09f, 0.265f, 0.02f, 0.275f, 0.016f, 0.29f, 0.032f, 0.305f, 0.022f, 0.325f, 0, 0.33f);
            foreach (int s in Sides) Rod(b, 0.012f, Brass, c + V(s * 0.175f, 0.16f, -0.045f), c + V(s * 0.225f, 0.165f, -0.035f), c + V(s * 0.225f, 0.165f, 0.035f), c + V(s * 0.175f, 0.16f, 0.045f));
            Color ket = Palette.Fabric[5]; var k0 = V(0.24f, 0.965f, zc);
            using (b.Of(Finish.Gloss)) Turn(b, k0, ket, 14, 0, 0, 0.1f, 0, 0.145f, 0.04f, 0.15f, 0.085f, 0.115f, 0.15f, 0.07f, 0.17f, 0.06f, 0.175f, 0.055f, 0.19f, 0.02f, 0.2f, 0.026f, 0.215f, 0, 0.23f);
            Loft(b, ket, 7, new[] { k0 + V(-0.12f, 0.06f, 0), k0 + V(-0.2f, 0.1f, 0), k0 + V(-0.225f, 0.17f, 0), k0 + V(-0.26f, 0.19f, 0) }, new[] { 0.038f, 0.026f, 0.018f, 0.016f });
            Rod(b, 0.011f, dk, k0 + V(-0.1f, 0.155f, 0), k0 + V(-0.085f, 0.25f, 0), k0 + V(0, 0.285f, 0), k0 + V(0.085f, 0.25f, 0), k0 + V(0.1f, 0.155f, 0));
            // the pipe in lengths, collared
            var pipe = V(0.3f, 0.95f, Back1 - 0.13f);
            Turn(b, pipe, dk.Lightened(0.05f), 12, 0.13f, 0, 0.13f, 0.02f, 0.095f, 0.05f, 0.085f, 0.07f, 0.085f, 0.5f, 0.1f, 0.51f, 0.1f, 0.55f, 0.085f, 0.56f, 0.085f, 1.05f, 0.1f, 1.06f, 0.1f, 1.1f, 0.085f, 1.11f, 0.085f, 1.65f);
            if (Rich) { b.Box(pipe + V(0.0f, 0.34f, -0.1f), V(0.11f, 0.02f, 0.02f), Brass); b.Rivet(pipe + V(0, 0.34f, -0.085f), Fwd, 0.03f, Brass); }
        }

        static void BreadOven(MeshBuilder b, int color, int seed)
        {
            var clay = Pick(color, Clay);
            Span<float> rows = [0f, 0.26f, 0.5f, 0.74f];
            // a base of field stones with an arched niche for the logs, slabs on it
            b.Box(V(0, 0.4f, 0.02f), V(2.2f, 0.8f, 1.1f), Rubble);
            if (Rich)
            {
                BuildingMesher.StoneRun(b, s => (V(-1.13f + s, 0, -0.55f), X, Fwd), 0f, 0.6f, rows, 3, 0.05f);
                BuildingMesher.StoneRun(b, s => (V(0.53f + s, 0, -0.55f), X, Fwd), 0f, 0.6f, rows, 4, 0.05f);
                BuildingMesher.StoneRun(b, s => (V(-1.12f, 0, 0.55f - s), Fwd, -X), 0f, 1.1f, rows, 5, 0.05f);
                BuildingMesher.StoneRun(b, s => (V(1.12f, 0, -0.55f + s), -Fwd, X), 0f, 1.1f, rows, 6, 0.05f);
                BuildingMesher.StoneRun(b, s => (V(1.12f - s, 0, 0.59f), -X, -Fwd), 0f, 2.24f, rows, 7, 0.04f);
            }
            b.Box(V(0, 0.3f, -0.52f), V(1.06f, 0.6f, 0.07f), Soot);
            ArchStones(b, V(0, 0.24f, 0), 0.42f, 0.15f, 7, -0.61f, -0.4f, 7, sx: 1.12f);
            var logs = new[] { (-0.33f, 0.1f), (-0.12f, 0.09f), (0.1f, 0.1f), (0.32f, 0.1f), (-0.22f, 0.26f), (0f, 0.26f), (0.21f, 0.26f), (-0.1f, 0.42f), (0.11f, 0.42f) };
            for (int k = 0; k < logs.Length; k++) Log(b, V(logs[k].Item1, logs[k].Item2, -0.6f + 0.03f * H(5, k)), V(logs[k].Item1, logs[k].Item2, -0.4f), 0.092f, Bark.Darkened(0.12f * (k % 3)), k, true, false);
            Flags(b, V(0, 0.85f, 0), 2.32f, 0.1f, 1.26f, 6, Palette.Stone.Lightened(0.05f), 9);
            // the dome: limewashed clay, uneven, brick where it wore off, an arch of bricks round its mouth
            int m = N(22, 11), n = N(9, 5);
            var g = new Vector3[n + 1, m];
            for (int i = 0; i <= n; i++)
            {
                float el = Mathf.Pi * 0.5f * i / n, ce = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(el)), 0.8f);
                for (int j = 0; j < m; j++) { float a = Mathf.Tau * j / m, k = Rich ? 1f + 0.02f * Mathf.Sin(j * 1.9f + i) : 1f; g[i, j] = V(Mathf.Cos(a) * ce * 0.92f * k, 0.85f + Mathf.Sin(el) * 0.78f * k, 0.09f + Mathf.Sin(a) * ce * 0.54f * k); }
            }
            using (b.Of(Finish.Clay)) b.Grid(g, clay, wrapU: true, inside: (_, _) => V(0, 0.9f, 0.09f), colorAt: (i, j) => Tone(clay, 0.1f * (H(i / 2, j / 3) - 0.4f)));
            b.Box(V(0, 1.02f, -0.36f), V(0.66f, 0.36f, 0.3f), Soot);
            b.Ellipsoid(V(0, 1.12f, -0.36f), V(0.36f, 0.26f, 0.15f), Soot, 6, 10, 0f);
            ArchStones(b, V(0, 0.98f, 0), 0.3f, 0.13f, 9, -0.57f, -0.2f, 12, Bricks, key: 1.25f);
            foreach (int s in Sides) for (int k = 0; k < 2; k++) b.Box(V(s * 0.365f, 0.885f + k * 0.07f, -0.38f), V(0.13f, 0.062f, 0.36f), Bricks[k + 1]);
            EmberBed(b, V(0, 0.858f, -0.5f), 0.004f, 0.27f, 0.27f);
            Flame(b, V(0.02f, 0.86f, -0.46f), 0.55f); Flame(b, V(-0.14f, 0.86f, -0.45f), 0.35f); Flame(b, V(0.16f, 0.86f, -0.45f), 0.38f);
            Embers(b, V(0, 0.87f, -0.5f), 0.22f, 0.05f, 10, seed, 0.032f);
            if (Rich)
                foreach (var (x, y, z) in new[] { (-0.52f, 1.24f, -0.29f), (0.6f, 1.18f, -0.27f) })
                    for (int k = 0; k < 5; k++) b.Slab(V(x + k % 2 * 0.13f - 0.06f, y + k / 2 * 0.06f - 0.06f, z + 0.035f * (k / 2)), X, V(x * 0.5f, 0.35f, -1f).Normalized() is var q ? (q - X * q.Dot(X)).Normalized() : Fwd, V(0.12f, 0.052f, 0.05f), Bricks[k % 4], true);
            // the chimney of bricks, a clay pot on it
            for (int r = 0; r < N(5, 1); r++)
                using (b.PushXf(V(0.34f, 1.5f + r * 0.11f, 0.24f), r * 45f))
                    if (Rich) for (int k = 0; k < 4; k++) using (b.PushXf(Vector3.Zero, k * 90f)) b.Box(V(0.035f, 0, -0.085f), V(0.185f, 0.1f, 0.11f), Vary(Bricks[(r + k) % 4], r, k, 0.1f));
                    else b.Cylinder(V(0, -0.2f, 0), V(0, 0.5f, 0), 0.14f, 0.12f, Bricks[1], 8);
            Turn(b, V(0.34f, 1.99f, 0.24f), Terracotta, 10, 0.1f, 0, 0.15f, 0.02f, 0.13f, 0.06f, 0.1f, 0.22f, 0.13f, 0.26f, 0.1f, 0.27f, 0.08f, 0.2f, 0, 0.2f);
            // loaves on the ledge, the peel against it
            Loaf(b, V(-0.84f, 0.85f, -0.42f), 20f); Loaf(b, V(-0.86f, 0.85f, -0.2f), -10f); Loaf(b, V(-0.84f, 0.94f, -0.31f), 5f, 0.9f); Loaf(b, V(0.86f, 0.85f, -0.36f), 70f, 0.95f); Loaf(b, V(0.68f, 0.85f, -0.44f), 60f, 0.8f);
            Post(b, V(1.2f, 0, -0.5f), V(1.13f, 1.72f, -0.14f), 0.022f, Palette.WoodLight, 6);
            using (b.PushXf(Rot(X, 11f, V(1.12f, 1.9f, -0.1f)))) b.RoundBox(Vector3.Zero, V(0.28f, 0.4f, 0.03f), 0.1f, Palette.WoodLight, 2);
        }

        static void Cupboard(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 8);
            const float d = 0.56f; float zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = wood.Lightened(0.1f), door = Pick(color, Dusk);
            foreach (int s in Sides) BunFoot(b, V(s * 0.54f, 0, fz + 0.08f), 0.06f, 0.07f, dk);
            b.RoundBox(V(0, 0.1f, zc), V(1.26f, 0.09f, d + 0.04f), 0.025f, dk, 1);
            b.Box(V(0, 0.52f, zc), V(1.18f, 0.78f, d - 0.03f), wood);
            foreach (int s in Sides)
            {
                Panel(b, V(s * 0.285f, 0.42f, fz + 0.012f), X, Fwd, 0.54f, 0.52f, li, door, 0.065f, 0.032f);
                Rosette(b, V(s * 0.285f, 0.42f, fz - 0.014f), X, Fwd, 0.09f, Linen);
                if (Rich) for (int q = 0; q < 4; q++) { var o = X * (q % 2 * 2 - 1) + Y * (q / 2 * 2 - 1); BuildingMesher.LeafOn(b, V(s * 0.285f, 0.42f, fz - 0.014f) + o * 0.062f, o, Fwd, 0.08f, Palette.Leaf); }
                Panel(b, V(s * 0.285f, 0.775f, fz + 0.012f), X, Fwd, 0.54f, 0.17f, li, door, 0.035f, 0.028f);
                Knob(b, V(s * 0.05f, 0.48f, fz - 0.02f), 0.022f); Knob(b, V(s * 0.285f, 0.775f, fz - 0.008f), 0.022f);
                Panel(b, V(s * 0.592f, 0.5f, zc), Vector3.Back, X * s, 0.5f, 0.7f, li, wood.Darkened(0.07f), 0.06f, 0.016f);
            }
            Boards(b, V(0, 0.925f, zc - 0.02f), V(1.3f, 0.065f, d + 0.06f), 3, Palette.WoodLight, 4);
            // the hutch: turned columns before its shelves, a rail to keep the plates, a cornice and a crest
            const float hd = 0.3f; float hz = Back1 - hd * 0.5f, hf = hz - hd * 0.5f;
            Palings(b, V(0, 1.44f, Back1 - 0.02f), X, Fwd, 1.12f, 0.98f, 0.03f, 7, dk, 5);
            foreach (int s in Sides)
            {
                b.Box(V(s * 0.565f, 1.43f, hz + 0.02f), V(0.05f, 0.98f, hd - 0.05f), wood);
                if (Rich) Turn(b, V(s * 0.56f, 0.955f, hf + 0.03f), li, 9, 0.04f, 0, 0.04f, 0.06f, 0.022f, 0.09f, 0.036f, 0.15f, 0.028f, 0.3f, 0.022f, 0.42f, 0.036f, 0.46f, 0.022f, 0.5f, 0.03f, 0.64f, 0.036f, 0.8f, 0.022f, 0.86f, 0.04f, 0.89f, 0.04f, 0.98f);
            }
            b.RoundBox(V(0, 1.4f, hz), V(1.12f, 0.045f, hd), 0.012f, wood, 1);
            foreach (float y in new[] { 1.05f, 1.49f }) Rod(b, 0.011f, li, V(-0.54f, y, hf + 0.02f), V(0.54f, y, hf + 0.02f));
            Cornice(b, 1.9f, hz, 1.16f, hd, dk, wood); Cresting(b, 1.06f, 2.065f, hf + 0.02f, hf + 0.06f, wood, 0.15f);
            if (Rich) for (int k = 0; k < 9; k++) b.Fan(Tone(li, 0.05f * (k & 1)), Fwd, [V((k - 4.4f) * 0.122f, 1.91f, hf + 0.012f), V((k - 3.6f) * 0.122f, 1.91f, hf + 0.012f), V((k - 3.6f) * 0.122f, 1.875f, hf + 0.012f), V((k - 4f) * 0.122f, 1.845f, hf + 0.012f), V((k - 4.4f) * 0.122f, 1.875f, hf + 0.012f)]);
            var rimCol = new[] { Palette.Fabric[6], Palette.Fabric[0], Palette.Fabric[4] }[rnd.Next(3)];
            for (int k = 0; k < 4; k++)
                using (b.PushXf(Rot(X, -80f, V(-0.375f + 0.25f * k, 0.965f + 0.13f, Back1 - 0.065f))))
                {
                    Plate(b, Vector3.Zero, 0.128f, rimCol);
                    Rosette(b, Y * 0.011f, X, Y, 0.055f, rimCol, null, 6);
                }
            for (int i = 0; i < 3; i++)
            {
                float x = -0.33f + i * 0.33f;
                if (rnd.Next(3) == 0) Jar(b, V(x, 1.423f, hz), BookCols[rnd.Next(BookCols.Length)], 0.16f, 0.07f);
                else { Mug(b, V(x - 0.06f, 1.423f, hz), Palette.White); Mug(b, V(x + 0.08f, 1.423f, hz + 0.02f), rimCol); }
            }
            // on the board: a jug, a bowl of eggs
            using (b.Of(Finish.Gloss)) Turn(b, V(-0.4f, 0.958f, zc - 0.12f), rimCol, 12, 0, 0, 0.055f, 0, 0.08f, 0.05f, 0.078f, 0.1f, 0.045f, 0.16f, 0.055f, 0.21f, 0.045f, 0.205f, 0.03f, 0.15f);
            Bowl(b, V(0.36f, 0.958f, zc - 0.13f), 0.13f, Cream);
            for (int k = 0; k < N(6, 3); k++) b.Ellipsoid(V(0.36f, 0.958f + 0.065f, zc - 0.13f) + D(k * 2.4f) * (0.022f + 0.012f * k), V(0.03f, 0.038f, 0.03f), k % 2 == 0 ? Palette.Hex("#e8c9a0") : Linen, 5, 7);
        }

        static void Counter(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 9);
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = wood.Lightened(0.1f), panel = Pick(color, Palette.Hex("#6f9a72"));
            b.Box(V(0, 0.48f, 0.05f), V(2.56f, 0.84f, 0.76f), wood);
            b.RoundBox(V(0, 0.07f, 0.05f), V(2.7f, 0.14f, 0.9f), 0.03f, dk, 1);
            foreach (float x in new[] { -1.27f, -0.425f, 0.425f, 1.27f })
            {
                b.Box(V(x, 0.5f, -0.33f), V(0.11f, 0.78f, 0.07f), dk);
                if (Rich) Turn(b, V(x, 0.14f, -0.365f), li, 9, 0.05f, 0, 0.05f, 0.09f, 0.028f, 0.12f, 0.042f, 0.2f, 0.034f, 0.42f, 0.028f, 0.56f, 0.05f, 0.6f, 0.05f, 0.76f);
            }
            for (int k = -1; k <= 1; k++)
            {
                Panel(b, V(k * 0.847f, 0.5f, -0.333f), X, Fwd, 0.71f, 0.68f, li, panel, 0.075f, 0.035f);
                Posy(b, V(k * 0.847f, 0.44f, -0.36f), X, Fwd, 0.27f, k == 0 ? Palette.Hex("#d9553f") : Palette.Hex("#f2c14e"), Linen);
            }
            foreach (int s in Sides) Panel(b, V(s * 1.283f, 0.5f, 0.05f), Vector3.Back, X * s, 0.68f, 0.68f, li, panel, 0.075f, 0.02f);
            if (Rich) for (int k = 0; k < 19; k++) b.Fan(Tone(li, 0.05f * (k & 1)), Fwd, [V((k - 9.45f) * 0.14f, 0.91f, -0.4f), V((k - 8.55f) * 0.14f, 0.91f, -0.4f), V((k - 8.55f) * 0.14f, 0.87f, -0.4f), V((k - 9f) * 0.14f, 0.835f, -0.4f), V((k - 9.45f) * 0.14f, 0.87f, -0.4f)]);
            Boards(b, V(0, 0.95f, 0.03f), V(2.76f, 0.085f, 0.94f), 4, Palette.WoodLight, 6);
            const float y = 0.993f;
            // the scales: a turned column, a beam with scrolled ends, two pans on chains, weights beside it
            var s0 = V(-0.85f, y, 0.02f);
            Turn(b, s0, Brass, 14, 0, 0, 0.11f, 0, 0.11f, 0.018f, 0.06f, 0.035f, 0.022f, 0.06f, 0.032f, 0.12f, 0.018f, 0.2f, 0.016f, 0.33f, 0.034f, 0.35f, 0.02f, 0.38f, 0, 0.41f);
            Loft(b, Brass, 6, new[] { s0 + V(-0.21f, 0.33f, 0), s0 + V(-0.11f, 0.355f, 0), s0 + V(0, 0.34f, 0), s0 + V(0.11f, 0.355f, 0), s0 + V(0.21f, 0.33f, 0) }, new[] { 0.009f, 0.013f, 0.02f, 0.013f, 0.009f });
            foreach (int s in Sides)
            {
                var q = s0 + V(s * 0.21f, 0.09f, 0);
                for (int k = 0; k < 3; k++) b.Cylinder(q + D(k * 2.094f + 0.5f) * 0.095f + Y * 0.03f, s0 + V(s * 0.21f, 0.33f, 0), 0.0035f, 0.0035f, Brass, 3, false, false);
                Turn(b, q, Brass.Lightened(0.08f), 14, 0, 0, 0.05f, 0.004f, 0.095f, 0.028f, 0.1f, 0.034f, 0.088f, 0.032f, 0.045f, 0.012f, 0, 0.008f);
            }
            for (int k = 0; k < 3; k++) Turn(b, s0 + V(0.17f + 0.07f * k, 0, -0.18f), Brass.Darkened(0.05f), 9, 0, 0, 0.03f - 0.006f * k, 0, 0.03f - 0.006f * k, 0.045f - 0.01f * k, 0.01f, 0.05f - 0.01f * k, 0.013f, 0.065f - 0.01f * k, 0, 0.07f - 0.01f * k);
            // jars of sweets, a cash box, bread or cheese on a board
            for (int i = 0; i < 3; i++) Jar(b, V(0.05f + i * 0.17f, y, 0.15f), BookCols[rnd.Next(BookCols.Length)], 0.18f, 0.065f);
            b.RoundBox(V(0.95f, y + 0.075f, 0.02f), V(0.3f, 0.15f, 0.22f), 0.02f, dk, 1);
            b.RoundBox(V(0.95f, y + 0.165f, 0.02f), V(0.32f, 0.035f, 0.24f), 0.015f, wood, 1);
            foreach (int s in Sides) b.Box(V(0.95f + s * 0.1f, y + 0.09f, 0.02f), V(0.025f, 0.19f, 0.245f), Brass);
            b.Slab(V(0.95f, y + 0.1f, -0.1f), X, Fwd, V(0.06f, 0.07f, 0.02f), Brass, true);
            b.RoundBox(V(-0.36f, y + 0.012f, -0.08f), V(0.44f, 0.025f, 0.28f), 0.01f, Palette.Wood, 1);
            if (rnd.Next(2) == 0) { Loaf(b, V(-0.38f, y + 0.025f, -0.12f), 15f); Loaf(b, V(-0.3f, y + 0.025f, 0.03f), -20f, 0.75f); }
            else { Cheese(b, V(-0.38f, y + 0.025f, -0.08f)); Cheese(b, V(-0.2f, y + 0.025f, 0.02f), 0.07f); }
        }

        static void ShelfGoods(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 10);
            var wood = Pick(color, Palette.Wood);
            float w = 1.3f, d = 0.45f;
            var levels = new[] { 0.1f, 0.58f, 1.06f, 1.54f, 1.92f };
            ShelfFrame(b, wood, w, d, levels);
            var kinds = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int l = 0; l < 4; l++)
            {
                float y = levels[l] + 0.03f;
                float z = Back1 - d * 0.5f - 0.02f;
                int k = kinds[rnd.Next(kinds.Count)];
                kinds.Remove(k);
                switch (k)
                {
                    case 0: // bread in a cloth
                        for (int i = 0; i < 3; i++) Loaf(b, V(-0.38f + i * 0.38f, y, z), Rf(rnd, -15f, 15f));
                        for (int i = 0; i < 2; i++) Loaf(b, V(-0.19f + i * 0.38f, y + 0.075f, z + 0.02f), Rf(rnd, -15f, 15f), 0.85f);
                        break;
                    case 1: // jars
                        for (int i = 0; i < 5; i++) Jar(b, V(-0.44f + i * 0.22f, y, z), BookCols[rnd.Next(BookCols.Length)], Rf(rnd, 0.14f, 0.22f), 0.07f);
                        break;
                    case 2: // baskets of apples
                        foreach (float x in new[] { -0.29f, 0.29f })
                        {
                            Woven(b, V(x, y, z), 0.15f, 0.2f, 0.15f, Wicker, 0.78f);
                            FruitPile(b, V(x, y + 0.11f, z), 0.13f, 0.055f, rnd.Next(3) == 0 ? Palette.Hex("#9ccc3a") : Apple, rnd, 8);
                        }
                        break;
                    case 3: // cheese wheels
                        Cheese(b, V(-0.33f, y, z)); Cheese(b, V(-0.33f, y + 0.09f, z), 0.11f); Cheese(b, V(0.0f, y, z)); Cheese(b, V(0.33f, y, z), 0.11f);
                        break;
                    case 4: // bottles
                        for (int i = 0; i < 6; i++) Bottle(b, V(-0.48f + i * 0.19f, y, z), i % 3 == 0 ? Palette.Hex("#4f9a4f") : i % 3 == 1 ? Palette.Hex("#8a5a3a") : Palette.Hex("#5a7fbf"));
                        break;
                    default: // glazed pots with lids
                        for (int i = 0; i < 3; i++)
                        {
                            var p = V(-0.36f + i * 0.36f, y, z); var c = Terracotta.Lightened(i * 0.05f); var glaze = i == 1 ? Dusk : Teal;
                            Turn(b, p, c, 14, 0, 0, 0.08f, 0, 0.125f, 0.06f, 0.135f, 0.11f);
                            using (b.Of(Finish.Gloss)) Turn(b, p, glaze, 14, 0.135f, 0.105f, 0.13f, 0.15f, 0.1f, 0.19f, 0.108f, 0.205f, 0.118f, 0.21f, 0.115f, 0.222f, 0.06f, 0.24f, 0.02f, 0.245f, 0.028f, 0.262f, 0, 0.275f);
                        }
                        break;
                }
            }
        }

        static void Cauldron(MeshBuilder b, int color, int seed)
        {
            var iron = CastIron; var soup = Pick(color, Palette.Hex("#7bd35a"));
            // a ring of stones round the embers, crossed logs, the pot on its three feet
            for (int k = 0; k < N(9, 0); k++) { var o = D(Mathf.Tau * k / 9f); b.Lump(o * 0.5f + Y * 0.045f, V(0.1f, 0.075f, 0.085f), Vary(BuildingMesher.Pick(BuildingMesher.FieldStones, H(3, k)), 4, k, 0.1f), k, 0, 0.14f); }
            Log(b, V(-0.42f, 0.07f, -0.16f), V(0.42f, 0.07f, 0.16f), 0.06f, Bark, 1); Log(b, V(-0.42f, 0.08f, 0.16f), V(0.42f, 0.08f, -0.16f), 0.055f, Bark.Darkened(0.12f), 2);
            Embers(b, V(0, 0.03f, 0), 0.24f, 0.24f, 12, seed, 0.035f);
            for (int i = 0; i < 3; i++) Flame(b, D(Mathf.Tau * i / 3 + 1.5f) * 0.17f + Y * 0.05f, 0.5f);
            for (int i = 0; i < 3; i++) { var o = D(Mathf.Tau * i / 3 + 0.5f); Loft(b, iron, 7, new[] { o * 0.29f, o * 0.27f + Y * 0.04f, o * 0.23f + Y * 0.12f, o * 0.24f + Y * 0.22f }, new[] { 0.045f, 0.028f, 0.032f, 0.055f }); }
            float top = 0.42f + 0.38f * 0.6f;
            using (b.Of(Finish.Metal))
                Turn(b, Vector3.Zero, iron, 22, 0, 0.08f, 0.16f, 0.1f, 0.32f, 0.2f, 0.41f, 0.36f, 0.42f, 0.44f, 0.435f, 0.45f, 0.435f, 0.475f, 0.415f, 0.485f, 0.38f, 0.57f, 0.33f, top - 0.03f, 0.35f, top, 0.385f, top + 0.02f, 0.385f, top + 0.045f, 0.35f, top + 0.05f, 0.315f, top - 0.02f);
            b.Cylinder(V(0, top - 0.005f, 0), V(0, top, 0), 0.325f, 0.325f, soup, N(18, 10), false, true);
            using (b.Of(Finish.Gloss))
                for (int i = 0; i < N(9, 4); i++) { var q = D(i * 2.4f + (seed & 7)) * (0.06f + 0.022f * i); b.Ellipsoid(q + Y * top, V(1f, 0.55f, 1f) * (0.022f + 0.03f * H(seed & 0xff, i)), soup.Lightened(0.3f), 5, 8, 0f); }
            if (Rich) for (int i = 0; i < 4; i++) b.Lump(D(i * 1.9f + 1f) * 0.2f + Y * (top + 0.004f), V(0.035f, 0.018f, 0.03f), i % 2 == 0 ? Pumpkin : Palette.Leaf, i, 0, 0.1f);
            foreach (int s in Sides)
            {
                Rod(b, 0.02f, iron, V(s * 0.34f, top - 0.04f, -0.07f), V(s * 0.45f, top + 0.0f, -0.055f), V(s * 0.46f, top + 0.0f, 0.055f), V(s * 0.34f, top - 0.04f, 0.07f));
                if (Rich) for (int k = 0; k < 5; k++) b.Rivet(D(s * (0.5f + 0.35f * k) - (s < 0 ? 0f : 0f)) * 0.436f + Y * 0.4625f, D(s * (0.5f + 0.35f * k)), 0.016f, iron.Lightened(0.25f));
            }
            // a wooden spoon standing in it
            Loft(b, Palette.WoodLight, 7, new[] { V(0.06f, top - 0.06f, 0.05f), V(0.14f, top + 0.14f, 0.12f), V(0.22f, top + 0.34f, 0.18f) }, new[] { 0.016f, 0.015f, 0.02f });
        }

        /// <summary>The radius of a barrel's bulging side at height y.</summary>
        static float BarrelR(float y) => 0.325f + 0.095f * Mathf.Sin(Mathf.Pi * Mathf.Clamp((y - 0.02f) / 0.94f, 0f, 1f));

        static void Barrel(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood); seed &= 0xffff;
            if (Rich)
            {
                const int m = 15;
                Span<float> ys = [0f, 0.03f, 0.25f, 0.5f, 0.75f, 0.96f, 1f];
                for (int j = 0; j < m; j++)
                {
                    float a0 = Mathf.Tau * j / m, a1 = Mathf.Tau * (j + 1) / m, top = 0.985f + 0.02f * H(seed + 1, j); var c = Vary(wood, seed, j, 0.22f);
                    var g = new Vector3[7, 4];
                    for (int i = 0; i < 7; i++)
                    {
                        float y = Mathf.Min(ys[i], top), r = BarrelR(y) - (y < 0.02f ? 0.02f : 0f);
                        g[i, 0] = D(a0) * (r - 0.016f) + Y * y; g[i, 1] = D(a0 + 0.045f) * r + Y * y; g[i, 2] = D(a1 - 0.045f) * r + Y * y; g[i, 3] = D(a1) * (r - 0.016f) + Y * y;
                    }
                    b.Grid(g, c, inside: (i, _) => Y * g[i, 0].Y);
                    float rt = BarrelR(top); Vector3 u0 = D(a0), u1 = D(a1);
                    b.Fan(c.Lightened(0.12f), Y, [u0 * (rt - 0.014f) + Y * top, u1 * (rt - 0.014f) + Y * top, u1 * (rt - 0.05f) + Y * top, u0 * (rt - 0.05f) + Y * top]);
                    b.Fan(c.Darkened(0.3f), -(u0 + u1), [u0 * (rt - 0.05f) + Y * top, u1 * (rt - 0.05f) + Y * top, u1 * (rt - 0.05f) + Y * 0.9f, u0 * (rt - 0.05f) + Y * 0.9f]);
                }
                for (int k = 0; k < 5; k++) { float x = (k - 2) * 0.108f, hw = Mathf.Sqrt(Mathf.Max(0.001f, 0.0756f - x * x)); b.Slab(V(x, 0.915f, 0), X, Fwd, V(0.1f, 0.03f, 2f * hw), Vary(wood.Lightened(0.05f), seed + 4, k, 0.12f), true); }
                b.Box(V(0, 0.94f, 0), V(0.44f, 0.025f, 0.09f), wood.Darkened(0.2f));
                var foot = new Vector3[m]; for (int j = 0; j < m; j++) foot[j] = D(Mathf.Tau * j / m) * 0.3f + Y * 0.02f;
                b.Fan(wood.Darkened(0.12f), -Y, foot);
            }
            else
            {
                var body = new float[14];
                for (int i = 0; i <= 5; i++) { float y = i / 5f; body[2 + i * 2] = BarrelR(y); body[3 + i * 2] = y; }
                Turn(b, Vector3.Zero, wood, 12, body);
                b.Cylinder(V(0, 0.99f, 0), V(0, 1f, 0), 0.33f, 0.3f, wood.Lightened(0.1f), 9, false, true);
            }
            foreach (float y in Rich ? new[] { 0.1f, 0.27f, 0.71f, 0.89f } : new[] { 0.2f, 0.78f })
            {
                Turn(b, Vector3.Zero, Iron, 20, BarrelR(y - 0.03f) - 0.004f, y - 0.03f, BarrelR(y - 0.026f) + 0.013f, y - 0.026f, BarrelR(y + 0.026f) + 0.013f, y + 0.026f, BarrelR(y + 0.03f) - 0.004f, y + 0.03f);
                if (Rich) { float a = 0.7f + y * 3f; b.Rivet(D(a) * (BarrelR(y) + 0.012f) + Y * y, D(a), 0.018f, Iron.Lightened(0.25f)); }
            }
            b.Cylinder(V(0, 0.49f, -0.41f), V(0, 0.49f, -0.45f), 0.05f, 0.042f, wood.Darkened(0.3f), N(9, 6));
        }

        static void Crate(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight); var edge = wood.Darkened(0.28f); seed &= 0xffff;
            const float s = 0.8f, h = s * 0.5f, e = 0.1f, o = h - e * 0.5f;
            if (!Rich) { b.Box(V(0, h, 0), V(s - 0.04f, s - 0.04f, s - 0.04f), wood); foreach (int sx in Sides) foreach (int sz in Sides) b.Box(V(sx * o, h - 0.003f, sz * o), V(e, s - 0.006f, e), edge); foreach (float y in new[] { e * 0.5f, s - e * 0.5f }) b.Box(V(0, y, 0), V(s - 0.01f, e, s - 0.01f), edge); return; }
            // boards with gaps between them, a thick frame nailed on, a brace across each side, a brand burnt in
            b.Box(V(0, h, 0), V(s - 0.14f, s - 0.14f, s - 0.14f), wood.Darkened(0.6f));
            for (int i = 0; i < 4; i++)
                using (b.PushXf(Vector3.Zero, 90f * i))
                {
                    for (int k = 0; k < 5; k++) b.Slab(V((k - 2) * 0.128f, h, -h + 0.055f), X, Fwd, V(0.118f, s - 0.1f, 0.03f), Vary(wood, seed + i, k, 0.18f), true);
                    b.RoundBox(V(o, h, -o), V(e, s, e), 0.022f, edge, 1);
                    foreach (int q in Sides) b.RoundBox(V(0, h + q * o, -o - 0.004f), V(s - 2f * e + 0.01f, e, e - 0.02f), 0.018f, Tone(edge, 0.05f * q), 1);
                    using (b.PushXf(Rot(Vector3.Back, i % 2 == 0 ? 45f : -45f, V(0, h, -h + 0.028f)))) b.Box(Vector3.Zero, V(0.8f, 0.09f, 0.035f), edge.Lightened(0.1f));
                    foreach (int sx in Sides) foreach (int sy in Sides) { b.Rivet(V(sx * o, h + sy * o, -h), Fwd, 0.018f, Iron); b.Rivet(V(sx * (o - 0.1f), h + sy * o, -h + 0.004f), Fwd, 0.013f, Iron); }
                }
            for (int k = 0; k < 5; k++) b.Box(V((k - 2) * 0.13f, s - 0.03f, 0), V(0.12f, 0.035f, s - 0.02f), Vary(wood.Lightened(0.05f), seed + 7, k, 0.16f));
            foreach (int q in Sides) { b.Box(V(0, s - 0.004f, q * 0.24f), V(s - 0.06f, 0.03f, 0.09f), edge); foreach (int x in Sides) b.Rivet(V(x * 0.26f, s + 0.011f, q * 0.24f), Y, 0.015f, Iron); }
        }

        static void Sacks(MeshBuilder b, int color, int seed)
        {
            var c = Pick(color, Burlap);
            Sack(b, V(-0.22f, 0, 0.16f), 1.08f, c);
            Sack(b, V(0.26f, 0, 0.08f), 0.95f, c.Darkened(0.08f));
            // an open one in front, rolled down, full of grain, a scoop in it
            var p = V(-0.06f, 0, -0.32f); var o = c.Lightened(0.05f); int m = N(16, 8);
            using (b.Of(Finish.Cloth))
                b.Lathe(p, new Vector2[] { new(0, 0), new(0.19f, 0.004f), new(0.25f, 0.06f), new(0.255f, 0.15f), new(0.225f, 0.25f), new(0.215f, 0.3f), new(0.25f, 0.31f), new(0.262f, 0.345f), new(0.24f, 0.375f), new(0.205f, 0.365f), new(0.195f, 0.31f) }, o, m,
                    ripple: (a, t) => 1f + 0.03f * Mathf.Sin(a * 5f + 1f) + (t is > 0.4f and < 0.6f ? 0.025f * Mathf.Cos(a * 8f) : 0f), colorAt: (i, _) => i is 6 or 7 or 8 ? o.Lightened(0.14f) : o);
            var grain = Palette.Hex("#e0b04e");
            using (b.Of(Finish.Straw)) b.Ellipsoid(p + Y * 0.315f, V(0.205f, 0.06f, 0.205f), grain, 5, N(14, 8), 0f);
            if (Rich)
            {
                for (int i = 0; i < 26; i++) b.Lump(p + D(i * 2.4f) * (0.034f * Mathf.Sqrt(i)) + Y * (0.375f - 0.0016f * i), V(0.02f, 0.012f, 0.014f), Vary(grain, 5, i, 0.25f), i, -1, 0f);
                Loft(b, Palette.Wood, 7, new[] { p + V(0.05f, 0.35f, -0.03f), p + V(0.12f, 0.44f, -0.07f), p + V(0.2f, 0.53f, -0.11f) }, new[] { 0.045f, 0.018f, 0.022f });
                for (int i = 0; i < 9; i++) b.Lump(V(0.22f, 0.008f, -0.42f) + D(i * 2.4f) * (0.045f * Mathf.Sqrt(i)), V(0.02f, 0.012f, 0.014f), Vary(grain, 6, i, 0.25f), i, -1, 0f);
            }
        }

        // ------------------------------------------------------------------ work

        static void Anvil(MeshBuilder b, int color, int seed)
        {
            Stump(b, Vector3.Zero, 0.29f, 0.42f, 3);
            Turn(b, Vector3.Zero, Iron, 16, 0.285f, 0.3f, 0.305f, 0.302f, 0.305f, 0.345f, 0.285f, 0.347f);
            var iron = Palette.Hex("#4a4d57"); var face = iron.Lightened(0.16f);
            using (b.Of(Finish.Metal))
            {
                // splayed feet, a waist, the face, a horn that tapers up, a heel with its hole
                Span<(float Y, float X, float Z)> w = [(0.42f, 0.24f, 0.16f), (0.465f, 0.24f, 0.16f), (0.51f, 0.13f, 0.1f), (0.58f, 0.095f, 0.08f), (0.625f, 0.16f, 0.105f), (0.65f, 0.27f, 0.13f)];
                for (int i = 0; i + 1 < w.Length; i++) Frustum4(b, V(-0.03f, w[i].Y, 0), w[i].X, w[i].Z, V(-0.03f, w[i + 1].Y, 0), w[i + 1].X, w[i + 1].Z, iron);
                b.RoundBox(V(-0.045f, 0.7f, 0), V(0.53f, 0.1f, 0.27f), 0.015f, iron, 1);
                b.Box(V(-0.045f, 0.746f, 0), V(0.5f, 0.012f, 0.24f), face);
                b.Sweep(new[] { V(0.2f, 0.695f, 0), V(0.29f, 0.7f, 0), V(0.39f, 0.715f, 0), V(0.5f, 0.74f, 0) }, new[] { 0.115f, 0.1f, 0.065f, 0.012f }, new[] { 0.05f, 0.05f, 0.038f, 0.01f }, iron.Lightened(0.06f), N(10, 6));
                b.Fan(Soot, Y, [V(-0.27f, 0.7535f, -0.02f), V(-0.23f, 0.7535f, -0.02f), V(-0.23f, 0.7535f, 0.02f), V(-0.27f, 0.7535f, 0.02f)]);
            }
            // a glowing horseshoe fresh from the forge
            var hs = new List<Vector3> { V(-0.17f, 0.77f, 0.075f) };
            for (int i = 0; i <= 8; i++) { float a = Mathf.Pi * i / 8; hs.Add(V(-0.06f + Mathf.Sin(a) * 0.09f, 0.77f, Mathf.Cos(a) * 0.09f)); }
            hs.Add(V(-0.17f, 0.77f, -0.075f));
            b.Use(Mat.Emissive); b.Sweep(hs, Same(0.022f, hs.Count), Same(0.014f, hs.Count), Palette.Hex("#ff7a2a"), 6, n: 3f); Plain(b);
            if (Rich) for (int i = 0; i < 6; i++) { float a = Mathf.Pi * (i + 0.5f) / 6f; b.Fan(Palette.Hex("#8a2f12"), Y, [V(-0.06f + Mathf.Sin(a) * 0.09f - 0.006f, 0.7855f, Mathf.Cos(a) * 0.09f), V(-0.06f + Mathf.Sin(a) * 0.09f, 0.7855f, Mathf.Cos(a) * 0.09f + 0.006f), V(-0.06f + Mathf.Sin(a) * 0.09f + 0.006f, 0.7855f, Mathf.Cos(a) * 0.09f), V(-0.06f + Mathf.Sin(a) * 0.09f, 0.7855f, Mathf.Cos(a) * 0.09f - 0.006f)]); }
            // the hammer leaning on the stump, tongs in the iron band
            Loft(b, Palette.WoodLight, 7, new[] { V(0.24f, 0.02f, -0.34f), V(0.25f, 0.28f, -0.28f), V(0.26f, 0.5f, -0.22f) }, new[] { 0.022f, 0.017f, 0.02f });
            b.RoundBox(V(0.26f, 0.52f, -0.215f), V(0.2f, 0.075f, 0.075f), 0.02f, iron, 1);
            foreach (int s in Sides) Rod(b, 0.011f, Iron, V(-0.3f + s * 0.012f, 0.05f, -0.16f), V(-0.29f - s * 0.012f, 0.42f, -0.18f), V(-0.29f + s * 0.05f, 0.56f, -0.19f));
        }

        static void Forge(MeshBuilder b, int color, int seed)
        {
            const float d = 0.9f, hx = -0.35f; float zc = Back1 - d * 0.5f, fz = zc - d * 0.5f, zb = Back1;
            Color? tint = color >= 0 ? Pick(color, Palette.Stone) : null; Color core = tint is { } t0 ? Rubble.Lerp(t0.Darkened(0.35f), 0.6f) : Rubble;
            Span<float> rows = [0f, 0.26f, 0.5f, 0.74f];
            b.Box(V(hx, 0.4f, zc + 0.02f), V(1.54f, 0.8f, d - 0.04f), core);
            if (Rich)
            {
                BuildingMesher.StoneRun(b, s => (V(hx - 0.8f + s, 0, fz + 0.045f), X, Fwd), 0f, 1.6f, rows, 21, 0.05f, tint: tint);
                BuildingMesher.StoneRun(b, s => (V(hx - 0.76f, 0, zb - s), Fwd, -X), 0f, d - 0.05f, rows, 22, 0.045f, tint: tint);
                BuildingMesher.StoneRun(b, s => (V(hx + 0.76f, 0, fz + 0.05f + s), -Fwd, X), 0f, d - 0.05f, rows, 23, 0.045f, tint: tint);
            }
            // the ash hole, a kerb of slabs round the fire bed
            b.Box(V(hx, 0.2f, fz + 0.015f), V(0.4f, 0.3f, 0.06f), Soot); ArchStones(b, V(hx, 0.22f, 0), 0.19f, 0.11f, 5, fz - 0.02f, fz + 0.1f, 24, tint: tint);
            var slab = tint?.Darkened(0.05f) ?? Palette.Stone.Lightened(0.04f);
            Flags(b, V(hx, 0.86f, fz + 0.12f), 1.64f, 0.12f, 0.24f, 4, slab, 31); Flags(b, V(hx, 0.86f, zb - 0.09f), 1.64f, 0.12f, 0.2f, 4, slab, 32);
            foreach (int s in Sides) b.RoundBox(V(hx + s * 0.69f, 0.796f, zc + 0.01f), V(0.26f, 0.12f, d - 0.4f), 0.028f, Vary(slab, 33, s + 2, 0.12f), 1);
            b.Box(V(hx, 0.8f, zc), V(1.14f, 0.05f, 0.5f), Soot);
            EmberBed(b, V(hx, 0.825f, zc), 0.01f, 0.36f, 0.34f);
            Embers(b, V(hx, 0.835f, zc), 0.46f, 0.2f, 34, seed, 0.055f);
            Flame(b, V(hx - 0.1f, 0.85f, zc), 0.95f); Flame(b, V(hx + 0.16f, 0.85f, zc + 0.03f), 0.65f); Flame(b, V(hx - 0.3f, 0.85f, zc + 0.02f), 0.45f);
            // the hood on two posts and a beam, hammered copper drawing in to a stone stack
            foreach (int s in Sides) { Turned(b, V(hx + s * 0.7f, 0.86f, fz + 0.1f), 0.42f, 0.045f, Palette.WoodDark); }
            b.RoundBox(V(hx, 1.33f, fz + 0.1f), V(1.66f, 0.12f, 0.14f), 0.03f, Palette.Wood, 1);
            foreach (int s in Sides) b.RoundBox(V(hx + s * 0.76f, 1.33f, zc + 0.05f), V(0.12f, 0.12f, d - 0.12f), 0.03f, Palette.Wood, 1);
            using (b.Of(Finish.Metal))
            {
                Vector3 P(int i, int j)
                {
                    float t = i / 3f, k = Mathf.Pow(1f - t, 1.6f), hw = Mathf.Lerp(0.27f, 0.79f, k), z0 = Mathf.Lerp(0.23f, fz + 0.05f, k), y = 1.39f + 0.58f * t;
                    return j switch { 0 => V(hx - hw, y, zb), 1 => V(hx - hw, y, z0), 2 => V(hx + hw, y, z0), _ => V(hx + hw, y, zb) };
                }
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) b.Fan(Tone(Copper, i * 0.05f - 0.04f), j switch { 0 => -X + Y * 0.4f, 1 => Fwd + Y * 0.4f, _ => X + Y * 0.4f }, [P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j)]);
                if (Rich)
                {
                    foreach (int j in new[] { 1, 2 }) b.Sweep(new[] { P(0, j), P(1, j), P(2, j), P(3, j) }, Same(0.018f, 4), Same(0.018f, 4), Copper.Lightened(0.15f), 6);
                    for (int k = 0; k < 9; k++) b.Rivet(P(0, 1).Lerp(P(0, 2), (k + 0.5f) / 9f) + V(0, 0.035f, -0.004f), Fwd, 0.016f, Copper.Lightened(0.25f));
                }
            }
            b.Fan(Soot, Vector3.Down, [V(hx - 0.76f, 1.385f, fz + 0.07f), V(hx + 0.76f, 1.385f, fz + 0.07f), V(hx + 0.76f, 1.385f, zb), V(hx - 0.76f, 1.385f, zb)]);
            b.Box(V(hx, 2.3f, 0.43f), V(0.5f, 0.72f, 0.36f), core);
            Span<float> up = [1.95f, 2.13f, 2.31f, 2.49f, 2.66f];
            if (Rich) { BuildingMesher.StoneRun(b, s => (V(hx - 0.28f + s, 0, 0.255f), X, Fwd), 0f, 0.56f, up, 25, 0.03f, 0.18f, 0.34f, tint: tint); foreach (int s in Sides) { int q = s; BuildingMesher.StoneRun(b, t => (V(hx + q * 0.25f, 0, 0.25f + t), Vector3.Back, X * q), 0f, 0.36f, up, 26 + q, 0.03f, 0.14f, 0.24f, tint: tint); } }
            // the bellows on their stand: two pear-shaped boards, pleated leather between them, a brass nozzle into the fire
            foreach (int sx in Sides) foreach (int sz in Sides) Post(b, V(0.74f + sx * 0.26f, 0, 0.2f + sz * 0.2f), V(0.74f + sx * 0.22f, 0.62f, 0.2f + sz * 0.15f), 0.045f, Palette.WoodDark, 8);
            b.RoundBox(V(0.74f, 0.635f, 0.2f), V(0.6f, 0.05f, 0.42f), 0.015f, Palette.WoodLight, 1); b.Box(V(0.74f, 0.16f, 0.2f), V(0.5f, 0.04f, 0.34f), Palette.Wood);
            {
                int m = N(18, 9);
                Vector3 Pear(int j, float k, float y) { float a = Mathf.Tau * j / m, x = Mathf.Cos(a), z = Mathf.Sin(a); return V(0.76f + x * 0.27f * k, y + (x + 1f) * 0.02f * (y - 0.7f) * 8f, 0.2f + z * 0.175f * k * (0.72f + 0.28f * x)); }
                var g = new Vector3[7, m];
                for (int i = 0; i < 7; i++) for (int j = 0; j < m; j++) g[i, j] = Pear(j, i % 2 == 0 ? 0.96f : 0.86f, 0.69f + 0.022f * i);
                using (b.Of(Finish.Leather)) b.Grid(g, Leather, wrapU: true, colorAt: (i, _) => i % 2 == 0 ? Leather.Lightened(0.08f) : Leather.Darkened(0.2f), inside: (i, _) => V(0.76f, 0.69f + 0.022f * i, 0.2f));
                foreach (float y in new[] { 0.665f, 0.825f })
                {
                    var e = new Vector3[2, m]; Span<Vector3> f = stackalloc Vector3[m];
                    for (int j = 0; j < m; j++) { e[0, j] = Pear(j, 1f, y); e[1, j] = Pear(j, 1f, y + 0.028f); f[j] = e[1, j]; }
                    b.Grid(e, Palette.WoodLight, wrapU: true, inside: (_, _) => V(0.76f, y, 0.2f)); b.Fan(Palette.WoodLight.Lightened(0.05f), Y, f);
                }
                Rosette(b, V(0.8f, 0.875f, 0.2f), X, V(-0.15f, 1, 0).Normalized(), 0.08f, Brass);
            }
            Loft(b, Brass, 8, new[] { V(0.53f, 0.75f, 0.2f), V(0.45f, 0.76f, 0.2f), V(0.34f, 0.84f, 0.19f), V(0.22f, 0.88f, 0.18f) }, new[] { 0.055f, 0.036f, 0.026f, 0.03f });
            Loft(b, Palette.WoodLight, 7, new[] { V(1.0f, 0.87f, 0.2f), V(1.1f, 0.9f, 0.2f), V(1.2f, 0.95f, 0.2f) }, new[] { 0.026f, 0.02f, 0.028f });
            // the quench tub with tongs, tools on the beam
            var tub = V(1.08f, 0, -0.34f);
            Tub(b, tub, 0.23f, 0.27f, 0.46f, Palette.Wood, WaterDeep, 0.85f, 13, 8);
            foreach (int s in Sides) Rod(b, 0.012f, DarkIron, tub + V(-0.05f + s * 0.02f, 0.3f, 0), tub + V(-0.1f - s * 0.012f, 0.62f, 0.05f), tub + V(-0.14f + s * 0.035f, 0.9f, 0.09f));
            if (Rich)
                for (int k = 0; k < 4; k++)
                {
                    var q = V(hx + 0.15f + 0.16f * k, 1.27f, fz + 0.02f); b.Rivet(q + Y * 0.04f, Fwd, 0.012f, Iron); b.Cylinder(q + Y * 0.04f, q - Y * 0.24f, 0.008f, 0.008f, Iron, 4);
                    if (k % 2 == 0) b.Box(q - Y * 0.25f, V(0.1f, 0.045f, 0.045f), Iron); else b.Scroll(q - Y * 0.265f, X, Y, 0.032f, 0.02f, 1.57f, 0.8f, 0.008f, Iron, 8, 4);
                }
        }

        static void Workbench(MeshBuilder b, int color, int seed)
        {
            const float d = 0.8f; float zc = Back1 - d * 0.5f, fz = zc - d * 0.5f; Color wood = Pick(color, Palette.Wood), li = Palette.WoodLight, dk = wood.Darkened(0.24f);
            Boards(b, V(0, 0.845f, zc), V(2.5f, 0.11f, d), 4, li, 3);
            foreach (int s in Sides)
            {
                foreach (int q in Sides) { b.RoundBox(V(s * 1.06f, 0.4f, zc + q * 0.29f), V(0.13f, 0.8f, 0.13f), 0.025f, wood, 1); b.RoundBox(V(s * 1.06f, 0.05f, zc + q * 0.29f), V(0.17f, 0.1f, 0.17f), 0.025f, dk, 1); }
                b.Box(V(s * 1.06f, 0.2f, zc), V(0.08f, 0.09f, 0.6f), dk); if (Rich) { b.Beam(V(s * 1.0f, 0.44f, fz + 0.13f), V(s * 0.72f, 0.76f, fz + 0.13f), 0.05f, 0.07f, dk); }
            }
            b.Box(V(0, 0.735f, fz + 0.1f), V(2.0f, 0.13f, 0.05f), wood);
            foreach (float x in new[] { -0.42f, 0.42f }) { Panel(b, V(x, 0.735f, fz + 0.075f), X, Fwd, 0.6f, 0.125f, li, wood, 0.022f, 0.022f); Knob(b, V(x, 0.735f, fz + 0.06f), 0.02f); }
            Boards(b, V(0, 0.2f, zc), V(2.1f, 0.05f, 0.62f), 4, wood, 5);
            for (int k = 0; k < 5; k++) b.Box(V(-0.35f + 0.06f * (k % 2), 0.255f + 0.05f * (k / 2), zc - 0.1f + 0.18f * (k % 2)), V(1.15f - 0.08f * k, 0.045f, 0.16f), Vary(li, 8, k, 0.18f));
            Bucket(b, V(0.72f, 0.225f, zc), 0.14f, 0.2f, li, Rope);
            // the tool board: a crest over it, a saw, a hammer, chisels in their rack, an auger, a coil of rope
            float bz = Back1 - 0.04f, tz = bz - 0.05f;
            Palings(b, V(0, 1.35f, bz), X, Fwd, 2.26f, 0.86f, 0.05f, 9, wood.Darkened(0.1f), 6);
            foreach (int q in Sides) b.RoundBox(V(0, 1.35f + q * 0.44f, bz - 0.01f), V(2.36f, 0.08f, 0.08f), 0.02f, dk, 1);
            if (Rich) { Cresting(b, 1.6f, 1.83f, bz - 0.04f, bz, wood, 0.12f); foreach (int s in Sides) b.RoundBox(V(s * 1.14f, 1.35f, bz - 0.01f), V(0.08f, 0.94f, 0.088f), 0.02f, dk, 1); }
            using (b.PushXf(V(-0.72f, 1.3f, tz)))
            {
                // (a saw hung by its handle, its teeth to the right)
                Extrude(b, new[] { new Vector2(-0.06f, 0.2f), new Vector2(0.1f, 0.2f), new Vector2(0.05f, -0.32f), new Vector2(-0.04f, -0.32f) }, 0.01f, Steel);
                if (Rich) for (int k = 0; k < 13; k++) { float y0 = 0.18f - k * 0.038f, x0 = 0.1f - (0.2f - y0) * 0.096f; b.Triangle(V(x0, y0, -0.005f), V(x0 + 0.016f, y0 - 0.019f, 0), V(x0 - 0.0035f, y0 - 0.038f, -0.005f), Steel, Fwd); }
                b.RoundBox(V(0.02f, 0.26f, 0), V(0.2f, 0.14f, 0.045f), 0.035f, li, 2); b.Box(V(0.02f, 0.26f, -0.002f), V(0.09f, 0.045f, 0.05f), dk);
            }
            Loft(b, li, 7, new[] { V(-0.38f, 1.06f, tz), V(-0.38f, 1.25f, tz), V(-0.38f, 1.46f, tz) }, new[] { 0.023f, 0.017f, 0.02f }); b.RoundBox(V(-0.38f, 1.49f, tz), V(0.2f, 0.08f, 0.075f), 0.02f, Iron, 1);
            b.Box(V(0.13f, 1.42f, tz + 0.005f), V(0.62f, 0.05f, 0.09f), li);
            for (int k = 0; k < 5; k++)
            {
                float x = -0.1f + 0.115f * k, ln = 0.2f - 0.02f * (k % 3);
                Turn(b, V(x, 1.445f, tz), k % 2 == 0 ? Barn : li, 8, 0.012f, 0, 0.018f, 0.03f, 0.022f, 0.08f, 0.016f, 0.11f, 0, 0.12f);
                b.Box(V(x, 1.395f - ln * 0.5f, tz), V(0.018f + 0.007f * k, ln, 0.01f), Steel);
            }
            foreach (int q in new[] { 0, 1, 2 }) using (b.PushXf(Rot(X, 90f, V(0.82f + 0.01f * q, 1.34f, tz - 0.02f * q)))) Ring(b, Vector3.Zero, 0.15f - 0.012f * q, 0.02f, Rope, N(16, 9), N(5, 4));
            foreach (float x in new[] { -0.7f, -0.38f, 0.82f }) b.Cylinder(V(x, x < -0.6f ? 1.6f : x < 0 ? 1.55f : 1.49f, bz), V(x, x < -0.6f ? 1.6f : x < 0 ? 1.55f : 1.49f, bz - 0.09f), 0.016f, 0.02f, dk, 6);
            // the vice with its screw, a plank with curls of shaving behind the plane, a mallet, a pot of glue
            b.RoundBox(V(-0.98f, 0.84f, fz - 0.045f), V(0.36f, 0.17f, 0.06f), 0.02f, wood.Lightened(0.05f), 1);
            using (b.PushXf(Rot(X, -90f, V(-0.98f, 0.84f, fz)))) Turn(b, Vector3.Zero, Iron, 9, 0.022f, 0, 0.022f, 0.11f, 0.04f, 0.12f, 0.04f, 0.155f, 0, 0.165f);
            Rod(b, 0.012f, Iron, V(-1.12f, 0.84f, fz - 0.14f), V(-0.84f, 0.84f, fz - 0.14f));
            b.Box(V(0.12f, 0.922f, zc - 0.08f), V(1.1f, 0.045f, 0.2f), li.Lightened(0.12f));
            b.RoundBox(V(0.36f, 0.975f, zc - 0.08f), V(0.36f, 0.07f, 0.09f), 0.015f, dk, 1); Loft(b, wood, 7, new[] { V(0.44f, 1.0f, zc - 0.08f), V(0.46f, 1.06f, zc - 0.08f), V(0.44f, 1.1f, zc - 0.08f) }, new[] { 0.024f, 0.02f, 0.024f }); b.Sphere(V(0.25f, 1.035f, zc - 0.08f), 0.028f, wood, 5, 7);
            if (Rich) for (int k = 0; k < 7; k++) { var q = V(-0.32f + 0.1f * k + 0.05f * H(2, k), 0.965f - (k % 3 == 2 ? 0.055f : 0f), zc - 0.08f + (k % 3 == 2 ? -0.2f : 0.05f * (H(3, k) - 0.5f))); b.Scroll(q, X, Y, 0.026f, 0.01f, k, 1.3f, 0.006f, li.Lightened(0.25f), 9, 4); }
            Loft(b, li, 7, new[] { V(0.78f, 0.93f, zc + 0.14f), V(0.9f, 0.93f, zc + 0.08f), V(1.02f, 0.93f, zc + 0.02f) }, new[] { 0.02f, 0.017f, 0.02f }); b.RoundBox(V(0.75f, 0.955f, zc + 0.155f), V(0.12f, 0.11f, 0.17f), 0.03f, Palette.Wood, 2);
            Pot(b, V(1.08f, 0.9f, zc + 0.2f), 0.06f, 0.12f, Dusk);
        }

        /// <summary>A sword standing on its tip at the origin, hilt up.</summary>
        static void Sword(MeshBuilder b)
        {
            foreach (int s in Sides)
            {
                // (a blade with a ridge down each side)
                b.Fan(Steel.Lightened(0.1f), V(-0.4f, 0, s), [V(0, 0, 0), V(0, 0.1f, s * 0.012f), V(0, 0.82f, s * 0.013f), V(-0.045f, 0.82f, 0), V(-0.042f, 0.1f, 0)]);
                b.Fan(Steel.Darkened(0.12f), V(0.4f, 0, s), [V(0, 0, 0), V(0, 0.1f, s * 0.012f), V(0, 0.82f, s * 0.013f), V(0.045f, 0.82f, 0), V(0.042f, 0.1f, 0)]);
            }
            Loft(b, Brass, 7, new[] { V(-0.15f, 0.82f, 0), V(-0.07f, 0.84f, 0), V(0, 0.835f, 0), V(0.07f, 0.84f, 0), V(0.15f, 0.82f, 0) }, new[] { 0.026f, 0.017f, 0.028f, 0.017f, 0.026f });
            Turn(b, V(0, 0.85f, 0), Leather, 8, 0.022f, 0, 0.026f, 0.03f, 0.021f, 0.06f, 0.026f, 0.09f, 0.021f, 0.12f, 0.024f, 0.16f);
            Turn(b, V(0, 1.0f, 0), Brass, 9, 0.02f, 0, 0.042f, 0.025f, 0.046f, 0.05f, 0.03f, 0.08f, 0, 0.09f);
        }

        /// <summary>A round shield of boards in the local XY plane, looking to -z: r big, quartered in two colours, its boss and rim
        /// of metal.</summary>
        static void RoundShield(MeshBuilder b, float r, Color c0, Color c1)
        {
            int m = N(24, 12);
            Vector3 P(float a, float q, float z) => V(Mathf.Cos(a) * r * q, Mathf.Sin(a) * r * q, z);
            using (b.Of(Finish.Wood))
                for (int i = 0; i < m; i++)
                {
                    float a0 = Mathf.Tau * i / m, a1 = Mathf.Tau * (i + 1) / m; var c = i * 4 / m % 2 == 0 ? c0 : c1;
                    b.Fan(c, Fwd, [P(a0, 0.12f, -0.055f), P(a1, 0.12f, -0.055f), P(a1, 0.6f, -0.045f), P(a0, 0.6f, -0.045f)]);
                    b.Fan(Tone(c, -0.05f), Fwd, [P(a0, 0.6f, -0.045f), P(a1, 0.6f, -0.045f), P(a1, 1f, -0.015f), P(a0, 1f, -0.015f)]);
                    b.Fan(Palette.Wood, -Fwd, [P(a0, 0f, 0f), P(a1, 1f, 0.01f), P(a0, 1f, 0.01f)]);
                }
            using (b.PushXf(Rot(X, -90f, Vector3.Zero)))
            {
                Ring(b, V(0, 0.01f, 0), r, 0.026f, Iron, N(24, 12), N(6, 4));
                Turn(b, V(0, 0.04f, 0), Brass, 14, r * 0.27f, 0, r * 0.27f, 0.012f, r * 0.2f, 0.018f, r * 0.17f, 0.05f, r * 0.08f, 0.075f, 0, 0.08f);
            }
            for (int i = 0; i < N(12, 0); i++) b.Rivet(P(Mathf.Tau * (i + 0.5f) / 12f, 0.9f, -0.024f), Fwd, 0.013f, Brass);
        }

        static void WeaponRack(MeshBuilder b, int color, int seed)
        {
            Color wood = Palette.Wood, dk = Palette.WoodDark, li = wood.Lightened(0.1f); float z = Back1 - 0.12f; var sh = Pick(color, Palette.Fabric[0]);
            b.RoundBox(V(0, 0.07f, Back1 - 0.2f), V(1.27f, 0.14f, 0.4f), 0.03f, dk, 1);
            Panel(b, V(0, 0.07f, Back1 - 0.4f), X, Fwd, 1.1f, 0.12f, wood, dk, 0.02f, 0.014f);
            foreach (int s in Sides)
            {
                b.RoundBox(V(s * 0.57f, 0.9f, z), V(0.12f, 1.62f, 0.12f), 0.03f, wood, 1);
                Turn(b, V(s * 0.57f, 1.7f, z), Brass, 9, 0.05f, 0, 0.07f, 0.02f, 0.04f, 0.05f, 0.06f, 0.1f, 0.03f, 0.15f, 0, 0.18f);
            }
            Palings(b, V(0, 0.9f, Back1 - 0.03f), X, Fwd, 1.06f, 1.4f, 0.03f, 6, dk, 8);
            Cresting(b, 1.02f, 1.62f, z - 0.03f, z + 0.03f, wood, 0.2f);
            b.RoundBox(V(0, 1.6f, z), V(1.2f, 0.1f, 0.11f), 0.025f, li, 1);
            b.RoundBox(V(0, 1.08f, z - 0.05f), V(1.1f, 0.08f, 0.12f), 0.02f, li, 1);
            foreach (float x in new[] { -0.4f, -0.2f, 0.0f }) using (b.PushXf(Rot(X, -4f, V(x, 0.14f, z - 0.1f)))) Sword(b);
            // two spears with tassels
            foreach (int k in new[] { 0, 1 })
            {
                float x = 0.2f + 0.2f * k; Vector3 a = V(x, 0.14f, z - 0.1f), t = V(x + 0.02f * k, 1.62f, z - 0.05f);
                Loft(b, Palette.WoodLight, 7, new[] { a, a.Lerp(t, 0.5f), t }, new[] { 0.02f, 0.023f, 0.018f });
                Turn(b, t, Brass, 8, 0.02f, -0.05f, 0.034f, -0.03f, 0.024f, 0.02f, 0.012f, 0.05f);
                b.Sweep(new[] { t + Y * 0.02f, t + Y * 0.09f, t + Y * 0.18f, t + Y * 0.32f }, new[] { 0.014f, 0.05f, 0.036f, 0.002f }, new[] { 0.012f, 0.016f, 0.012f, 0.002f }, Steel, 4, up: new[] { Vector3.Back });
                for (int q = 0; q < N(6, 0); q++) b.Blade(t - Y * 0.04f, t + D(q * 1.05f) * 0.05f - Y * 0.17f, 0.014f, q % 2 == 0 ? sh : Brass, 0.2f, 2);
            }
            using (b.PushXf(Rot(X, -14f, V(0.24f, 0.45f, z - 0.27f)))) RoundShield(b, 0.31f, sh, Cream);
        }

        /// <summary>Loose straws sticking out about p within (rx, rz).</summary>
        static void Straws(MeshBuilder b, Vector3 p, float rx, float rz, int n, Color c, int seed, float ln = 0.14f, float up = 0.6f)
        {
            if (!Rich) n /= 4;
            for (int i = 0; i < n; i++)
            {
                float a = H(seed, i) * Mathf.Tau; var q = p + V((H(seed + 1, i) - 0.5f) * 2f * rx, 0, (H(seed + 2, i) - 0.5f) * 2f * rz);
                b.Blade(q, q + (D(a) + Y * (up * H(seed + 3, i))) * ln * (0.6f + 0.6f * H(seed + 4, i)), 0.009f, Vary(c, seed + 5, i, 0.25f), 0.12f, 2);
            }
        }

        static void HayBale(MeshBuilder b, int color, int seed)
        {
            var straw = Pick(color, Palette.Straw); seed &= 0xffff;
            SnowOn(b, V(0, 0.7f, 0), 0.47f, 0.31f, 0.09f, seed);
            if (!Rich) { b.RoundBox(V(0, 0.36f, 0), V(1.0f, 0.72f, 0.66f), 0.12f, straw, 1); foreach (float x in new[] { -0.25f, 0.25f }) b.Box(V(x, 0.36f, 0), V(0.05f, 0.74f, 0.68f), Rope); return; }
            // pressed layers bulging between two ropes that cut in
            int m = 30, n = 17;
            var g = new Vector3[n, m];
            for (int i = 0; i < n; i++)
            {
                float x = 2f * i / (n - 1f) - 1f, pinch = 0.05f * (Mathf.Exp(-Mathf.Pow((x + 0.5f) * 14f, 2f)) + Mathf.Exp(-Mathf.Pow((x - 0.5f) * 14f, 2f))), end = Mathf.Abs(x) > 0.99f ? 0.1f : Mathf.Abs(x) > 0.87f ? 0.02f : 0f;
                for (int j = 0; j < m; j++)
                {
                    float a = Mathf.Tau * j / m, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float hz = 0.33f - pinch - end + 0.012f * ((j + i) % 2), hy = 0.355f - pinch - end + 0.01f * ((j + i) % 2);
                    g[i, j] = V(x * 0.5f + 0.012f * Mathf.Sin(j * 2.3f), 0.36f + Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.42f) * hy, Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.42f) * hz);
                }
            }
            using (b.Of(Finish.Straw))
            {
                b.Grid(g, straw, wrapU: true, inside: (i, _) => V((2f * i / (n - 1f) - 1f) * 0.5f, 0.36f, 0), colorAt: (i, j) => Tone(straw, (H(seed + j, i / 2) - 0.5f) * 0.26f));
                foreach (int s in Sides)
                {
                    // (the cut ends of the straw)
                    int row = s < 0 ? 0 : n - 1; Span<Vector3> f = stackalloc Vector3[m];
                    for (int j = 0; j < m; j++) f[j] = g[row, j];
                    b.Fan(straw.Lightened(0.1f), X * s, f);
                    for (int k = 0; k < 40; k++) { var p = V(s * 0.505f, 0.36f + (H(k, 2) - 0.5f) * 0.46f, (H(k, 3) - 0.5f) * 0.42f); b.Lump(p, V(0.014f, 0.017f, 0.017f), Vary(straw.Lightened(0.12f), k, 4, 0.4f), k, -1, 0f); }
                }
            }
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                var r = new Vector3[17];
                for (int k = 0; k < 17; k++) { float a = Mathf.Tau * k / 16f, cs = Mathf.Cos(a), sn = Mathf.Sin(a); r[k] = V(x, 0.36f + Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.42f) * 0.318f, Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.42f) * 0.293f); }
                b.Rope(r, 0.017f, Rope.Darkened(0.1f), 5);
            }
            Straws(b, V(0, 0.7f, 0), 0.45f, 0.27f, 26, straw, seed); Straws(b, V(0, 0.02f, 0), 0.6f, 0.42f, 34, straw, seed + 9, 0.16f, 0.25f);
            foreach (int s in Sides) Straws(b, V(0, 0.35f, s * 0.32f), 0.45f, 0.01f, 14, straw, seed + 20 + s, 0.12f, 0.3f);
        }

        /// <summary>A trough's side: boards on edge from x -hw to hw between the heights y0 and y1, leaning out from z0 to z1.</summary>
        static void TroughSide(MeshBuilder b, float hw, float y0, float y1, float z0, float z1, int rows, Color wood, int seed, float th = 0.07f)
        {
            Vector3 a = V(0, y0, z0), c = V(0, y1, z1), up = (c - a).Normalized(), n = X.Cross(up) * -Mathf.Sign(z1); if (n.Z * z1 < 0f) n = -n;
            float h = a.DistanceTo(c) / rows;
            for (int k = 0; k < rows; k++) b.Slab(a + up * (h * (k + 0.5f)), X, n, V(hw * 2f + 0.03f * H(seed, k), h - 0.008f, th), Vary(wood, seed, k + 5, 0.16f));
        }

        static void Trough(MeshBuilder b, int color, int seed)
        {
            Color wood = Pick(color, Palette.Wood), dk = wood.Darkened(0.24f), iron = Iron;
            foreach (int s in Sides)
            {
                // trestles with a brace
                foreach (int q in Sides) b.Beam(V(s * 0.78f, 0, q * 0.42f), V(s * 0.78f, 0.3f, q * 0.16f), 0.13f, 0.11f, dk);
                b.RoundBox(V(s * 0.78f, 0.185f, 0), V(0.12f, 0.08f, 0.74f), 0.02f, dk, 1);
            }
            b.Box(V(0, 0.255f, 0), V(2.2f, 0.09f, 0.5f), wood.Darkened(0.1f));
            foreach (int s in Sides) TroughSide(b, 1.17f, 0.22f, 0.68f, s * 0.25f, s * 0.38f, N(3, 1), wood, 11 + s, 0.09f);
            foreach (int s in Sides)
                using (b.PushXf(V(s * 1.13f, 0, 0), 90f))
                {
                    Extrude(b, new[] { new Vector2(-0.24f, 0.2f), new Vector2(0.24f, 0.2f), new Vector2(0.37f, 0.64f), new Vector2(-0.37f, 0.64f) }, 0.09f, wood.Lightened(0.06f));
                    if (Rich) Extrude(b, new[] { new Vector2(-0.37f, 0.635f), new Vector2(0.37f, 0.635f), new Vector2(0.24f, 0.72f), new Vector2(-0.24f, 0.72f) }, 0.09f, wood.Lightened(0.06f));
                }
            foreach (float x in new[] { -0.62f, 0.62f })
            {
                foreach (int s in Sides) { var n = V(0, -0.27f, s).Normalized(); b.Slab(V(x, 0.455f, s * 0.365f), X, n, V(0.075f, 0.5f, 0.02f), iron, true); foreach (float y in new[] { 0.32f, 0.58f }) b.Rivet(V(x, y, s * (0.335f + (y - 0.32f) * 0.29f + 0.008f)), n, 0.018f, iron.Lightened(0.25f)); }
                b.Box(V(x, 0.2f, 0), V(0.075f, 0.03f, 0.6f), iron);
            }
            using (b.Of(Finish.Wet))
            {
                b.Box(V(0, 0.56f, 0), V(2.18f, 0.02f, 0.64f), Water);
                for (int k = 0; k < N(6, 2); k++) b.Fan(Water.Lightened(0.35f), Y, [V(-0.85f + 0.32f * k, 0.572f, -0.17f + 0.3f * H(4, k)), V(-0.72f + 0.32f * k, 0.572f, -0.185f + 0.3f * H(4, k)), V(-0.58f + 0.32f * k, 0.572f, -0.165f + 0.3f * H(4, k)), V(-0.72f + 0.32f * k, 0.572f, -0.155f + 0.3f * H(4, k))]);
            }
            if (Rich) foreach (int s in Sides) BuildingMesher.MossTuft(b, V(s * 0.95f, 0.03f, -0.36f * s), Y, 0.1f, 5 + s);
        }
    }
}
