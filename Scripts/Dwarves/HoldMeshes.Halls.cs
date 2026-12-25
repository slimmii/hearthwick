// The city in the mountain (the plan: Model/HallsPlan.cs; sketched in tools/blender_sketch/dwarfhalls_city.py), part by part:
// the passage behind the gate (the hold's frame), then in the city's own frame (x across, y over its floor, z in along the hall)
// the round hall, the tunnel's steps, the landing with the grand stair, the great hall with its terraces, pillars and bridges,
// the First Anvil, the Great Forge. What stands in the faces of the terraces, the homes and the rock between them, is
// HoldMeshes.Fronts.cs. The hall is drawn in slices along z, so what is behind the camera and the lamps far off cost nothing.
//
// What one bumps into: HallsBoxes, and the same shapes as faces where a box will not do (Solid).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Dwarves.Model;
using HP = Hearthwick.Dwarves.Model.HallsPlan;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        static readonly Color PaveC = Palette.Hex("#756a64"), AvenueC = Palette.Hex("#7d7069"), Iron = Palette.Iron, IronL = Palette.Hex("#767a85");
        const float VaultFoot = 25.5f;

        /// <summary>A part of the city: its name, what it is made by, which side and terrace it belongs to (-1: none; build mode takes
        /// those away that lie over a lot), whether it is in the great hall (else it is part of the way in).</summary>
        public readonly record struct HallsPart(string Name, Action<MeshBuilder> Shape, bool Deep, int Side = 0, int Terrace = -1);

        /// <summary>The Terrace of what stands before all three on its side (the pillars): taken away whichever of them is laid open.</summary>
        public const int Before = 9;

        /// <summary>Slices of the great hall along z.</summary>
        static readonly (float A, float B)[] Slices = { (HP.LandFrom, 6f), (6f, 32f), (32f, 56f), (56f, 82f), (82f, 108f), (108f, HP.End) };

        /// <summary>The city's parts, all but the passage (which is in the hold's frame: Passage), the fronts and what is set in
        /// many places (HallsThings).</summary>
        public static List<HallsPart> HallsParts(HallsPlan p)
        {
            var l = new List<HallsPart> { new("Hub", b => Hub(b, p), false) };
            float t0 = p.HubZ, len = HP.LandFrom - t0;
            int n = Math.Max(1, Mathf.RoundToInt(len / 26f));
            for (int i = 0; i < n; i++) { int k = i; l.Add(new($"Tunnel{i}", b => Tunnel(b, p, t0 + len * k / n, t0 + len * (k + 1) / n, k == 0), false)); }
            l.Add(new("Landing", Landing, true));
            for (int i = 0; i < Slices.Length; i++)
            {
                var (a, c) = Slices[i];
                int k = i;
                l.Add(new($"Floor{i}", b => Ground(b, a, c, k), true));
                l.Add(new($"Vault{i}", b => Vault(b, a, c, k), true));
            }
            foreach (float z in HP.PillarZ) foreach (int s in Sides) l.Add(new($"Pillar{z:0}{(s < 0 ? "L" : "R")}", b => { using (b.PushXf(V(s * HP.RiverX, 0f, z))) HallPillar(b, (int)z + s); }, true, s, Before));
            foreach (int s in Sides)
                for (int t = 0; t < HP.Terraces; t++)
                {
                    int q = t;
                    if (t > 0) { l.Add(new($"Street{t}{(s < 0 ? "L" : "R")}a", b => Street(b, s, q, 6f, 57f), true, s, t)); l.Add(new($"Street{t}{(s < 0 ? "L" : "R")}b", b => Street(b, s, q, 57f, 108f), true, s, t)); }
                    foreach (float z in new[] { 6f, 108f }) l.Add(new($"End{t}{(s < 0 ? "L" : "R")}{z:0}", b => TerraceEnd(b, s, q, z), true, s, t + 1));
                    if (t < HP.FlightBay.Length) l.Add(new($"Flight{t}{(s < 0 ? "L" : "R")}", b => Flight(b, s, q), true, s, t));
                }
            l.AddRange(YardParts());
            l.Add(new("Span", Span, true));
            l.Add(new("Anvil", b => { using (b.PushXf(V(0f, 0f, HP.PlazaZ))) FirstAnvil(b); }, true));
            l.Add(new("Forge", GreatForge, true));
            foreach (int s in Sides) l.Add(new("Plinth" + (s < 0 ? "L" : "R"), b => Plinth(b, s), true));
            foreach (int s in Sides) l.Add(new("Founder" + (s < 0 ? "L" : "R"), b => Founder(b, s), true));
            return l;
        }

        // ---------------------------------------------------------------- the way in

        /// <summary>The passage's section: a doorway with cut corners.</summary>
        static Vector2[] PassArch(float grow = 0f) => Cut(2f * (HP.PassHalf + grow), HP.PassH + grow, 2.6f + grow * 0.55f);
        static Vector2[] TunnelArch(float grow = 0f) => Cut(2f * (HP.TunnelHalf + grow), HP.TunnelH + grow, 2.3f + grow * 0.55f);
        /// <summary>Where the wall behind the leaves of the gate stands (the hold's frame): the leaves slide away between it and the
        /// arch.</summary>
        public const float VestZ = 4.35f;

        /// <summary>From the gate to the round hall (the hold's frame; hub: its middle there).</summary>
        public static void Passage(MeshBuilder b, HallsPlan p)
        {
            var (hx, hz) = p.HubInHold;
            float R = HP.HubR;
            // the wall behind the leaves, a frame of stone and one of bronze round the way on, runes over it
            var o = PassArch();
            const float wide = 8.9f, high = 21.5f;
            void Face(Vector2[] h, float z, Color c)
            {
                var back = V(0f, 6f, z + 9f);
                Blocks(b, V(-wide, 0f, z), V(h[0].X, 0f, z), V(h[1].X, h[1].Y, z), V(-wide, h[1].Y, z), c, 611, back, 1.2f, 2.2f);
                Blocks(b, V(h[5].X, 0f, z), V(wide, 0f, z), V(wide, h[4].Y, z), V(h[4].X, h[4].Y, z), c, 613, back, 1.2f, 2.2f);
                Quad(b, V(-wide, h[1].Y, z), At(h[1], z), At(h[2], z), V(-wide, h[2].Y, z), c.Darkened(0.05f), back);
                Quad(b, V(wide, h[1].Y, z), At(h[4], z), At(h[3], z), V(wide, h[3].Y, z), c.Darkened(0.05f), back);
                Blocks(b, V(-wide, h[2].Y, z), V(wide, h[2].Y, z), V(wide, high, z), V(-wide, high, z), c, 615, back, 1.2f, 2.2f);
            }
            Face(o, VestZ, RockD);
            Frame(b, o, PassArch(1f), VestZ - 0.32f, VestZ + 0.1f, AshL, seed: 7, joint: 1.1f);
            Frame(b, PassArch(-0.14f), PassArch(0.02f), VestZ - 0.18f, VestZ + 0.6f, Bronze, joint: 0f);
            Frieze(b, -4.6f, 4.6f, HP.PassH + 1.35f, VestZ - 0.02f, 5, 1.1f, true);
            // its walls and ceiling, up to the round hall's wall
            float End(float x) => hz - Mathf.Sqrt(Mathf.Max(0f, R * R - (x - hx) * (x - hx)));
            var axis = V(0f, 4f, 10f);
            for (int i = 0; i + 1 < o.Length; i++)
            {
                Vector2 a = o[i], c = o[i + 1];
                Vector3 p0 = At(a, VestZ), p1 = At(a, End(a.X)), p2 = At(c, End(c.X)), p3 = At(c, VestZ), mid = (p0 + p2) / 2f;
                Blocks(b, p0, p1, p2, p3, i == 2 ? AshD : Ash, 620 + i, mid + (mid - axis) * V(1f, 1f, 0f) * 4f, 1f, 1.8f);
            }
            // the floor: flags up to the round hall
            int m = 10;
            for (int i = 0; i < m; i++)
            {
                float x0 = -HP.PassHalf + 2f * HP.PassHalf * i / m, x1 = x0 + 2f * HP.PassHalf / m;
                Quad(b, V(x0, 0f, 0f), V(x1, 0f, 0f), V(x1, 0f, End(x1)), V(x0, 0f, End(x0)), solid ? Joint : Joint, V((x0 + x1) / 2f, -5f, 8f));
            }
            if (solid) return;
            Paves(b, -HP.PassHalf, HP.PassHalf, 2.4f, hz - 4f, 0f, 1.5f, PaveC, 41, (x, z) => z < End(x) - 0.2f);
            // ribs with lamps on them
            foreach (float z in new[] { 7.2f, 11.4f })
            {
                Frame(b, PassArch(-0.5f), PassArch(0.05f), z - 0.45f, z + 0.45f, AshL, seed: (int)z, joint: 0.9f);
                foreach (int s in Sides) using (b.PushXf(V(s * (HP.PassHalf - 0.5f), 0f, z), s * 90f)) { Bracket(b, 0f, 3.1f, -0.05f, 1.6f); Gem(b, V(0f, 5.6f, -0.02f), 0.2f, 0.4f, 0.1f, BronzeL); }
            }
        }

        /// <summary>The round hall where the way turns: a ring of blocks open to the passage and to the tunnel, pilasters, a frieze of
        /// runes, a dome with a crown of bronze. Its floor is a star.</summary>
        static void Hub(MeshBuilder b, HallsPlan p)
        {
            using var _ = b.PushXf(V(0f, p.HubY, p.HubZ));
            const float R = HP.HubR;
            // (the ways out of it: the tunnel along +z, the passage toward the gate)
            var (gx, gz) = p.GateFromHub;
            float gate = Mathf.Atan2(gx, gz);
            (float A, Vector2[] O)[] ways = { (0f, TunnelArch()), (gate, PassArch()) };
            const float wall = 10.6f;
            // the ring's corners: at even steps, and where the ways' outlines stand
            var at = new List<float>();
            for (int i = 0; i < 32; i++) at.Add(Mathf.Tau * i / 32f);
            foreach (var (a, o) in ways) { at.RemoveAll(x => Mathf.Abs(Mathf.AngleDifference(x, a)) < Mathf.Asin(o[4].X / R) + 0.05f); foreach (var q in new[] { o[1], o[2], o[3], o[4] }) at.Add(Mathf.PosMod(a + Mathf.Asin(q.X / R), Mathf.Tau)); }
            at.Sort();
            Vector3 P(float a, float y, float r = R) => V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
            for (int i = 0; i < at.Count; i++)
            {
                float a0 = at[i], a1 = at[(i + 1) % at.Count], d = Mathf.PosMod(a1 - a0, Mathf.Tau), am = a0 + d / 2f;
                var outside = P(am, 5f, R + 6f);
                float y0 = 0f, y1 = 0f;
                foreach (var (a, o) in ways)
                {
                    float x0 = Mathf.Sin(Mathf.AngleDifference(a, a0)) * R, x1 = Mathf.Sin(Mathf.AngleDifference(a, a1)) * R, xm = Mathf.Sin(Mathf.AngleDifference(a, am)) * R;
                    if (Mathf.Abs(xm) >= o[4].X || Mathf.Abs(Mathf.AngleDifference(a, am)) > 1.5f) continue;
                    float Up(float x) => Mathf.Lerp(o[1].Y, o[2].Y, Mathf.Clamp((o[4].X - Mathf.Abs(x)) / (o[4].X - o[3].X), 0f, 1f));
                    y0 = Up(x0); y1 = Up(x1);
                }
                Blocks(b, P(a0, y0), P(a1, y1), P(a1, wall), P(a0, wall), Ash, 640 + i, outside, 1f, 1.7f);
                // the dome in three rings
                float[] ry = { wall, 12.9f, 14.4f, HP.HubH }, rr = { R, 8.3f, 5.2f, 1.6f };
                for (int k = 0; k < 3; k++) Quad(b, P(a0, ry[k], rr[k]), P(a1, ry[k], rr[k]), P(a1, ry[k + 1], rr[k + 1]), P(a0, ry[k + 1], rr[k + 1]), Shade(k % 2 == 0 ? AshD : Rock, (H(650 + k, i) - 0.5f) * 0.12f), P(am, ry[k] + 6f, rr[k]));
                Tri(b, P(a0, HP.HubH, 1.6f), P(a1, HP.HubH, 1.6f), V(0f, HP.HubH, 0f), Bronze, V(0f, 30f, 0f));
                Tri(b, P(a0, 0f), P(a1, 0f), Vector3.Zero, Joint, V(0f, -5f, 0f));
            }
            if (solid) return;
            // paving in rings, a star of bronze in it
            for (int k = 0; k < 5; k++)
            {
                float r0 = k * 2f + (k == 0 ? 0f : 0.03f), r1 = Mathf.Min(k * 2f + 1.97f, R - 0.05f);
                int n = 8 + k * 6;
                for (int i = 0; i < n; i++)
                {
                    float a0 = Mathf.Tau * (i + 0.02f) / n, a1 = Mathf.Tau * (i + 0.98f) / n;
                    Quad(b, P(a0, 0.05f, r0), P(a1, 0.05f, r0), P(a1, 0.05f, r1), P(a0, 0.05f, r1), Shade(k == 2 ? BronzeD.Lerp(Ash, 0.4f) : AvenueC, (H(660 + k, i) - 0.5f) * 0.2f), V(0f, -9f, 0f));
                }
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Tau * i / 8f;
                Tri(b, P(a, 0.075f, 3.7f), P(a + 0.4f, 0.075f, 1.5f), P(a - 0.4f, 0.075f, 1.5f), i % 2 == 0 ? BronzeL : Gold, V(0f, -9f, 0f));
            }
            // round the ways out, and between them pilasters, lamps and banners
            foreach (var (a, o) in ways)
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a), Vector3.Zero)))
                using (b.PushXf(V(0f, 0f, R), 0f))
                {
                    bool tunnel = a == 0f;
                    float z = -R + Mathf.Sqrt(R * R - o[4].X * o[4].X);
                    Frame(b, o, tunnel ? TunnelArch(0.9f) : PassArch(0.9f), z - 0.35f, z + 0.5f, AshL, seed: 9, joint: 1f);
                    Frame(b, tunnel ? TunnelArch(-0.13f) : PassArch(-0.13f), tunnel ? TunnelArch(0.02f) : PassArch(0.02f), z - 0.22f, z + 0.5f, Bronze, joint: 0f);
                }
            for (int i = 0; i < 16; i++)
            {
                float a = Mathf.Tau * (i + 0.5f) / 16f;
                bool open = false;
                foreach (var (w, o) in ways) if (Mathf.Abs(Mathf.AngleDifference(a, w)) < Mathf.Asin(o[4].X / R) + 0.2f) open = true;
                if (open) continue;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a), P(a, 0f, R - 0.12f))))
                {
                    if (i % 2 == 0) { Pilaster(b, 0f, 0f, 0f, 0.9f, 8.6f, 670 + i, AshL, true); Bracket(b, 0f, 2.7f, -0.4f, 1.5f); }
                    else Banner(b, 0f, 8f, -0.1f, 1.5f, 4.6f, i % 4 == 1 ? RedC : TealC, Gold, null, i);
                }
            }
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.Tau * (i + 0.5f) / 24f;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a), P(a, 9.45f, R * Mathf.Cos(Mathf.Pi / 24f) - 0.05f)))) Frieze(b, -1.29f, 1.29f, 0f, 0f, i, 0.95f, true);
            }
        }

        /// <summary>A stretch of the tunnel's steps, ribs every few metres with lamps on them.</summary>
        static void Tunnel(MeshBuilder b, HallsPlan p, float za, float zb, bool first)
        {
            var o = TunnelArch();
            float From(float x) => first ? p.HubZ + Mathf.Sqrt(HP.HubR * HP.HubR - x * x) : za;
            float top = p.HubZ + HP.HubR + 1f, end = HP.LandFrom - 1f;
            // (the walls bend where the way does: level, down, level)
            var zs = new List<float> { za };
            foreach (float z in new[] { top, end }) if (z > za + 0.3f && z < zb - 0.3f) zs.Add(z);
            zs.Add(zb);
            for (int k = 0; k + 1 < zs.Count; k++)
                for (int i = 0; i + 1 < o.Length; i++)
                {
                    Vector2 a = o[i], c = o[i + 1];
                    float z0 = zs[k], z1 = zs[k + 1];
                    Vector3 In(Vector2 q, float z) { if (k == 0) z = From(q.X); return V(q.X, q.Y + p.TunnelY(z), z); }
                    Vector3 p0 = In(a, z0), p1 = V(a.X, a.Y + p.TunnelY(z1), z1), p2 = V(c.X, c.Y + p.TunnelY(z1), z1), p3 = In(c, z0), mid = (p0 + p2) / 2f, ax = V(0f, p.TunnelY(mid.Z) + 3.5f, mid.Z);
                    // (their joints upright: laid along the floor's line)
                    Blocks(b, p0, p1, p2, p3, i == 2 ? RockD : Rock, 700 + i + k * 7 + (int)za, mid + (mid - ax) * 4f, 1f, 1.8f);
                }
            float y0 = p.TunnelY(za), y1 = p.TunnelY(zb);
            if (solid)
            {
                for (int k = 0; k + 1 < zs.Count; k++)
                {
                    float z0 = k == 0 && first ? p.HubZ + 7f : zs[k];
                    Quad(b, V(-4.4f, p.TunnelY(z0) + 0.05f, z0), V(4.4f, p.TunnelY(z0) + 0.05f, z0), V(4.4f, p.TunnelY(zs[k + 1]) + 0.05f, zs[k + 1]), V(-4.4f, p.TunnelY(zs[k + 1]) + 0.05f, zs[k + 1]), Joint, V(0f, -999f, z0));
                }
                return;
            }
            // the steps: each as deep as it takes for one to climb it, their noses worn
            float slope = (p.HubY - HP.LandY) / Mathf.Max(1f, end - top), tread = Mathf.Clamp(0.17f / Mathf.Max(0.02f, slope), 0.42f, 1.4f);
            float z2 = first ? p.HubZ + HP.HubR - 1f : za;
            for (int i = 0; z2 < zb - 0.01f; i++)
            {
                float d = Mathf.Min(tread, zb - z2), h = p.TunnelY(z2 + d * 0.5f) + 0.056f, below = p.TunnelY(z2 + d * 1.5f) + 0.056f;
                var c = Shade(PaveC, (H(720 + (int)(za * 3f), i) - 0.5f) * 0.16f);
                float x = first && z2 < From(HP.TunnelHalf) ? 3f : HP.TunnelHalf;
                b.Quad(V(-x, h, z2), V(x, h, z2), V(x, h, z2 + d), V(-x, h, z2 + d), c, Vector3.Up);
                b.Quad(V(-x, h, z2 + d), V(x, h, z2 + d), V(x, below - 0.05f, z2 + d), V(-x, below - 0.05f, z2 + d), c.Darkened(0.25f), Vector3.Back);
                b.Quad(V(-0.9f, h + 0.012f, z2), V(0.9f, h + 0.012f, z2), V(0.9f, h + 0.012f, z2 + d), V(-0.9f, h + 0.012f, z2 + d), i % 2 == 0 ? RedC : RedC.Darkened(0.08f), Vector3.Up);
                z2 += d;
            }
            for (float z = Mathf.Ceil((za + (first ? HP.HubR + 2f : 0f)) / 6.5f) * 6.5f; z < zb - 0.2f; z += 6.5f)
                using (b.PushXf(V(0f, p.TunnelY(z), 0f)))
                {
                    Frame(b, TunnelArch(-0.42f), TunnelArch(0.05f), z - 0.4f, z + 0.4f, AshL, seed: (int)z, joint: 0.9f);
                    foreach (int s in Sides) using (b.PushXf(V(s * (HP.TunnelHalf - 0.42f), 0f, z), s * 90f)) { Bracket(b, 0f, 2.7f, -0.04f, 1.4f); RuneFlat(b, V(0f, 4.9f, -0.03f), 0.34f, RuneOf((int)z * 3 + s), true); }
                }
        }

        /// <summary>Where the tunnel comes out: the wall with its mouth, a landing on a block of masonry, the grand stair down.</summary>
        static void Landing(MeshBuilder b)
        {
            const float y = HP.LandY, z0 = HP.LandFrom, z1 = HP.LandTo, half = HP.LandHalf, sh = HP.StairHalf;
            var o = Moved(TunnelArch(), 0f, y);
            bool Hole(float x, float h) => Mathf.Abs(x) < HP.TunnelHalf + 0.5f && h > y - 0.4f && h < y + HP.TunnelH + 0.5f;
            // (the wall looks along +z)
            using (b.PushXf(V(0f, 0f, z0), 180f))
            {
                Rough(b, -15f, 15f, 0f, 34f, 81, 1.1f, 1.3f, 0.5f, Hole);
                Frame(b, Moved(TunnelArch(), 0f, y), Moved(TunnelArch(1.5f), 0f, y), -0.9f, 1f, AshL, seed: 4, joint: 1.2f);
                Frame(b, Moved(TunnelArch(-0.14f), 0f, y), Moved(TunnelArch(0.02f), 0f, y), -0.6f, 1f, Bronze, joint: 0f);
                Frieze(b, -4.4f, 4.4f, y + HP.TunnelH + 1.7f, -0.6f, 3, 1.2f, true);
                foreach (int s in Sides) Pilaster(b, s * 6.8f, y, -0.5f, 1.6f, 11.4f, 21 + s, Ash, true);
            }
            foreach (int s in Sides)
            {
                Blocks(b, V(s * half, 0f, z0), V(s * half, 0f, z1), V(s * half, y, z1), V(s * half, y, z0), Rock, 82 + s, V(0f, 8f, z0), 1.2f, 2f);
                Blocks(b, V(s * sh, 0f, z1), V(s * half, 0f, z1), V(s * half, y, z1), V(s * sh, y, z1), Rock, 85 + s, V(0f, 8f, z0), 1.2f, 2f);
                // the stair's own side
                Blocks(b, V(s * (sh + 0.55f), 0f, z1), V(s * (sh + 0.55f), 0f, HP.StairTo), V(s * (sh + 0.55f), 0.3f, HP.StairTo), V(s * (sh + 0.55f), y, z1), Rock, 88 + s, V(0f, 0f, -10f), 1.2f, 2f);
                b.Box(V(s * (sh + half) / 2f, y - 0.12f, z1 + 0.12f), V(half - sh + 0.4f, 0.5f, 0.6f), AshL);
                b.Box(V(s * (half + 0.05f), y - 0.12f, (z0 + z1) / 2f), V(0.6f, 0.5f, z1 - z0 + 0.5f), AshL);
            }
            if (solid)
            {
                Quad(b, V(-half, y + 0.05f, z0 - 0.4f), V(half, y + 0.05f, z0 - 0.4f), V(half, y + 0.05f, z1), V(-half, y + 0.05f, z1), Joint, V(0f, 0f, z1));
                Quad(b, V(-sh - 0.6f, y + 0.05f, z1), V(sh + 0.6f, y + 0.05f, z1), V(sh + 0.6f, 0.05f, HP.StairTo), V(-sh - 0.6f, 0.05f, HP.StairTo), Joint, V(0f, -20f, z0));
            }
            else
            {
                Paves(b, -half, half, z0, z1, y, 1.6f, AvenueC, 83);
                int n = Fittings.Rich ? 68 : 40;
                float run = (HP.StairTo - z1) / n, rise = y / n;
                for (int i = 0; i < n; i++)
                {
                    float z = z1 + run * i, h = y - rise * (i + 0.5f) + 0.05f;
                    var c = Shade(AvenueC, (H(84, i) - 0.5f) * 0.14f);
                    b.Quad(V(-sh, h, z), V(sh, h, z), V(sh, h, z + run), V(-sh, h, z + run), c, Vector3.Up);
                    b.Quad(V(-sh, h, z + run), V(sh, h, z + run), V(sh, h - rise, z + run), V(-sh, h - rise, z + run), c.Darkened(0.28f), Vector3.Back);
                    b.Quad(V(-1.7f, h + 0.012f, z), V(1.7f, h + 0.012f, z), V(1.7f, h + 0.012f, z + run), V(-1.7f, h + 0.012f, z + run), RedC, Vector3.Up);
                    foreach (int s in Sides) b.Quad(V(s * 1.7f, h + 0.014f, z), V(s * 1.95f, h + 0.014f, z), V(s * 1.95f, h + 0.014f, z + run), V(s * 1.7f, h + 0.014f, z + run), Gold, Vector3.Up);
                }
            }
            // parapets down the stair, with a pier every so often, and round the landing
            foreach (int s in Sides)
            {
                const int m = 5;
                for (int i = 0; i < m; i++)
                {
                    float za = Mathf.Lerp(z1, HP.StairTo, i / (float)m), zb = Mathf.Lerp(z1, HP.StairTo, (i + 1f) / m), ya = Mathf.Lerp(y, 0f, i / (float)m), yb = Mathf.Lerp(y, 0f, (i + 1f) / m);
                    float x0 = s * sh, x1 = s * (sh + 0.62f);
                    Hexa(b, new[] { V(x0, ya - 0.6f, za), V(x1, ya - 0.6f, za), V(x1, yb - 0.6f, zb), V(x0, yb - 0.6f, zb) }, new[] { V(x0, ya + 0.95f, za), V(x1, ya + 0.95f, za), V(x1, yb + 0.95f, zb), V(x0, yb + 0.95f, zb) }, Ash, 90 + i, 9f, 1.9f, AshL);
                    if (i > 0) Pier(b, V(s * (sh + 0.31f), ya - 0.1f, za), 0.95f);
                }
                Pier(b, V(s * (sh + 0.31f), 0f, HP.StairTo + 0.2f), 1.15f);
                Rail(b, Mathf.Min(s * (sh + 0.7f), s * (half - 0.2f)), Mathf.Max(s * (sh + 0.7f), s * (half - 0.2f)), y, z1 - 0.2f, 7);
                using (b.PushXf(V(s * (half - 0.2f), y, (z0 + z1) / 2f), 90f)) Rail(b, -4.4f, 4.6f, 0f, 0f, 8);
                Pier(b, V(s * (sh + 0.35f), y, z1 - 0.2f), 1.1f); Pier(b, V(s * (half - 0.2f), y, z1 - 0.2f), 1.1f);
            }
        }

        // ---------------------------------------------------------------- the great hall

        /// <summary>The floor between za and zb: the avenue in the middle with a line of lozenges, the river's kerbs and grating, the
        /// streets before the homes, the mine carts' track on the left one, the walls at the hall's edge.</summary>
        static void Ground(MeshBuilder b, float za, float zb, int k)
        {
            float edge = za < 6f || za >= 108f ? 49f : HP.Face(0) + 0.6f;
            bool Plaza(float x, float z) => x * x + (z - HP.PlazaZ) * (z - HP.PlazaZ) < (HP.PlazaR - 0.3f) * (HP.PlazaR - 0.3f);
            const float inner = HP.RiverX - HP.RiverHalf - 0.55f, outer = HP.RiverX + HP.RiverHalf + 0.55f;
            Paves(b, -inner, inner, za, zb, 0f, 1.9f, AvenueC, 91 + k, (x, z) => !Plaza(x, z) && !(z < HP.StairTo && Mathf.Abs(x) < 6.6f) && !(z > 121f && Mathf.Abs(x) < 7f));
            if (!solid) b.Quad(V(-inner, -0.02f, za), V(inner, -0.02f, za), V(inner, -0.02f, zb), V(-inner, -0.02f, zb), Joint, Vector3.Up);
            foreach (int s in Sides)
            {
                void Pave(float x0, float x1, float z0, float z1)
                {
                    Paves(b, x0, x1, z0, z1, 0f, 1.6f, PaveC, 101 + k * 3 + s, (x, z) => Mathf.Abs(x) < HP.HalfAt(z) + 1f && !(z > 106.6f && z < 118.4f && Mathf.Abs(x) < 22.2f));
                    if (!solid) b.Quad(V(x0, -0.02f, z0), V(x1, -0.02f, z0), V(x1, -0.02f, z1), V(x0, -0.02f, z1), Joint, Vector3.Up);
                }
                float xa = Mathf.Min(s * outer, s * edge), xb = Mathf.Max(s * outer, s * edge);
                if (s < 0 && za < 0f)
                {
                    // (round the mine's shaft)
                    const float w = MP.ShaftHalf + 0.3f;
                    Pave(xa, xb, za, MP.LiftZ - w); Pave(xa, xb, MP.LiftZ + w, zb); Pave(xa, MP.LiftX - w, MP.LiftZ - w, MP.LiftZ + w); Pave(MP.LiftX + w, xb, MP.LiftZ - w, MP.LiftZ + w);
                }
                else Pave(xa, xb, za, zb);
                float r0 = Mathf.Max(za, RiverFrom), r1 = Mathf.Min(zb, RiverTo);
                if (r1 <= r0) continue;
                float m = (r0 + r1) / 2f, l = r1 - r0;
                foreach (int q in Sides)
                {
                    float x = s * HP.RiverX + q * (HP.RiverHalf + 0.28f);
                    int n = solid ? 1 : Math.Max(1, Mathf.RoundToInt(l / 2.4f));
                    for (int i = 0; i < n; i++) b.Box(V(x, 0.06f, r0 + l * (i + 0.5f) / n), V(0.56f, 0.5f, l / n - (solid ? 0f : 0.03f)), Shade(Ash, (H(110 + k + q, i) - 0.5f) * 0.16f));
                    if (!solid) b.Quad(V(x - q * 0.268f, 0.1f, r0), V(x - q * 0.268f, 0.1f, r1), V(x - q * 0.268f, -1.2f, r1), V(x - q * 0.268f, -1.2f, r0), RkD, V(-q, 0f, 0f));
                }
                // the grating one may walk on
                if (solid) continue;
                foreach (float x in new[] { -0.85f, 0f, 0.85f }) b.Box(V(s * HP.RiverX + x, 0.19f, m), V(0.1f, 0.12f, l), BronzeD);
                for (float z = Mathf.Ceil(r0 / 1.5f) * 1.5f; z < r1; z += 1.5f) b.Box(V(s * HP.RiverX, 0.21f, z), V(2f * HP.RiverHalf, 0.1f, 0.13f), Bronze);
            }
            // inlays down the avenue
            if (!solid && za >= 6f)
            {
                foreach (int s in Sides) b.Box(V(s * 3.2f, 0.05f, (za + zb) / 2f), V(0.22f, 0.04f, zb - za), BronzeL);
                for (float z = Mathf.Ceil((za - 3f) / 6f) * 6f + 3f; z < zb; z += 6f)
                {
                    if (z < za || Mathf.Abs(z - HP.PlazaZ) < 13f || z > 118f) continue;
                    Vector3 L = V(-2f, 0.065f, z), F = V(0f, 0.065f, z + 2.4f), R_ = V(2f, 0.065f, z), N = V(0f, 0.065f, z - 2.4f);
                    foreach (var (p, q) in new[] { (L, F), (F, R_), (R_, N), (N, L) }) b.Beam(p, q, 0.16f, 0.03f, BronzeL);
                }
            }
            // the carts' track
            if (!solid && zb > 6f && za < 108f)
            {
                float t0 = za + (za == 6f ? 1f : 0f), t1 = Mathf.Min(zb, 104f), x = TrackX;
                foreach (int q in Sides) b.Box(V(x + q * 0.41f, 0.11f, (t0 + t1) / 2f), V(0.06f, 0.12f, t1 - t0), Iron);
                for (float z = Mathf.Ceil(t0 / 0.7f) * 0.7f; z < t1; z += 0.7f) b.Box(V(x, 0.07f, z), V(1.24f, 0.07f, 0.18f), Shade(WoodD, (H((int)(z * 10f), 3) - 0.5f) * 0.2f));
            }
        }
        /// <summary>Where the molten river's arms begin (in the vaults by the stair) and end (at the Great Forge), the carts' track.</summary>
        const float RiverFrom = -14f, RiverTo = 127f, TrackX = -17.1f;

        /// <summary>The hall's rock: the walls at its edge where there are no homes, the vault, its stalactites and the crystals that are
        /// its stars; a slice of it.</summary>
        static void Vault(MeshBuilder b, float za, float zb, int slice)
        {
            b.Grain = 15f;   // (as large as a hill: a finer grain shows its repeats as a grid)
            bool homes = za >= 6f && zb <= 108f;
            float foot = homes ? HP.Street(2) + HP.Rise - 0.6f : 0f;
            int nz = Math.Max(2, Mathf.RoundToInt((zb - za) / (Fittings.Rich || solid ? 3.2f : 6f)));
            int low = homes ? 1 : 6, arch = solid ? 1 : Fittings.Rich ? 26 : 14, n = 2 * low + arch;
            var g = new Vector3[nz + 1, n + 1];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= n; i++)
                {
                    float z = Mathf.Lerp(za, zb, j / (float)nz), half = HP.HalfAt(z) + (homes ? 0.4f : 0f), x, y;
                    if (i <= low) { x = -half; y = Mathf.Lerp(foot, VaultFoot, i / (float)low); }
                    else if (i >= n - low) { x = half; y = Mathf.Lerp(foot, VaultFoot, (n - i) / (float)low); }
                    else { float a = Mathf.Pi * (i - low) / arch; x = -half * Mathf.Cos(a); y = Mathf.Max(VaultFoot, HP.CeilAt(x, z)); }
                    // (its lumps: only ever further out over the homes and by the floor)
                    float d = 4.4f * (Noise3(x / 11f, y / 9f, z / 11f, 5) - 0.45f) + 2.2f * (Noise3(x / 4f, y / 4f, z / 4f, 6) - 0.5f);
                    if (i <= low || i >= n - low) d = Mathf.Min(d * 0.45f, homes ? 0f : 1.2f);
                    var inn = V(-x, i <= low || i >= n - low ? 0f : 26f - y, 0f).Normalized();
                    g[j, i] = V(x, y, z) + inn * d;
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < n; i++)
                {
                    Vector3 q0 = g[j, i], q1 = g[j, i + 1], q2 = g[j + 1, i + 1], q3 = g[j + 1, i], m = (q0 + q2) / 2f, behind = m + (m - V(0f, 14f, m.Z)).Normalized() * 9f;
                    if (solid && i == low) continue;   // (nobody gets up to the ceiling)
                    var c = RkD.Lerp(Rk, Noise3(i / 3f, m.Z / 9f, 1f, 8) * 0.9f);
                    if (m.Y > 30f) c = c.Lerp(VaultC, Mathf.Min(1f, (m.Y - 30f) / 16f) * 0.45f);
                    Tri(b, q0, q1, q2, Shade(c, (H(120 + i, j + slice * 50) - 0.5f) * 0.14f), behind); Tri(b, q0, q2, q3, Shade(c, (H(180 + i, j + slice * 50) - 0.5f) * 0.14f), behind);
                }
            if (solid) return;
            // stalactites, each where the vault is, off the pillars; crystals between them
            for (int k = 0; k < (Fittings.Rich ? 26 : 10); k++)
            {
                int j = (int)(H(140 + slice, k) * nz), i = low + 3 + (int)(H(141 + slice, k) * (arch - 6));
                var p = g[j, i];
                bool star = k % 3 == 0;
                if (NearPillar(p)) continue;
                if (star) { Crystal(b, p + Vector3.Up * 0.4f, 1.6f + 2.2f * H(143, k), 0.34f, k + slice * 40, 5, new Basis(Vector3.Right, Mathf.Pi)); continue; }
                float ln = 2f + 8f * Mathf.Pow(H(142 + slice, k), 2.2f), r = 0.35f + ln * 0.13f;
                b.Turned(p + Vector3.Up * 1.6f, Prof(r * 1.6f, 0f, r * 0.85f, -ln * 0.3f, r * 0.5f, -ln * 0.65f, 0f, -ln - 1.6f), Rk.Lerp(Ash, 0.3f), 7, 0.2f, k, wobble: 0.12f);
            }
        }
        static readonly Color VaultC = Palette.Hex("#4a4c63");
        static bool NearPillar(Vector3 p)
        {
            foreach (float z in HP.PillarZ) if (Mathf.Abs(p.Z - z) < 13f && Mathf.Abs(Mathf.Abs(p.X) - HP.RiverX) < 12f) return true;
            return Mathf.Abs(p.Z - HP.FounderZ) < 9f && Mathf.Abs(Mathf.Abs(p.X) - HP.FounderX) < 9f || Mathf.Abs(p.X) < 4f && Mathf.Abs(p.Z - HP.PlazaZ) < 5f;
        }

        /// <summary>The well over the anvil: where the shaft of daylight comes in.</summary>
        public const float WellR = 3.2f;

        /// <summary>A pillar as thick as a house, and lived in: a plinth, bands of runes, lit windows, banners, collars of bronze, a
        /// crown that opens into the vault.</summary>
        static void HallPillar(MeshBuilder b, int seed)
        {
            if (solid) { b.Turned(Vector3.Zero, Prof(4.3f, -0.4f, 4.3f, 0.9f, 3.5f, 2.6f, 3.2f, 3f, 2.7f, 30f), AshD, 8, 0f); return; }
            const float turn = Mathf.Pi / 8f;
            float ap = Mathf.Cos(turn);
            static float R(float y) => 3f - 0.45f * Mathf.Min(1f, (y - 3f) / 28f);
            using var _ = b.PushXf(Vector3.Zero, 22.5f);
            b.Turned(Vector3.Zero, Prof(4.3f, -0.6f, 4.3f, 0.9f, 3.7f, 1.4f, 3.5f, 2.6f, 3.1f, 3f), AshD, 8, 0f, seed);
            var tint = Palette.Hex("#8f8178");
            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.Tau * k / 8f, a1 = Mathf.Tau * (k + 1) / 8f, am = (a0 + a1) / 2f;
                Vector3 P(float a, float y) => V(Mathf.Cos(a) * R(y), y, Mathf.Sin(a) * R(y));
                Blocks(b, P(a0, 3f), P(a1, 3f), P(a1, 30.4f), P(a0, 30.4f), k % 2 == 0 ? Ash : tint, seed + k * 7, V(0f, 16f, 0f), 1f, 1.6f);
                using (b.PushXf(Vector3.Zero, Mathf.RadToDeg(Mathf.Atan2(-Mathf.Cos(am), -Mathf.Sin(am)))))
                {
                    float Z(float y) => -R(y) * ap;
                    Frieze(b, -1.05f, 1.05f, 5.2f, Z(5.2f), seed + k, 0.95f, true); Frieze(b, -0.95f, 0.95f, 27.2f, Z(27f), seed + k + 3, 0.95f, true);
                    Gem(b, V(0f, 24.6f, Z(24.6f)), 0.55f, 1.1f, 0.35f, BronzeL);
                    float[] ys = { 8.4f, 12.2f, 16f, 19.8f };
                    for (int q = 0; q < 4; q++) if ((k + q + seed) % 3 != 0) LitWindow(b, 0f, ys[q], Z(ys[q] + 1.2f) - 0.01f, 0.8f, 1.5f, 0.16f, Ash);
                    if (k % 2 == 0) Banner(b, 0f, 22.8f, Z(17f) - 0.12f, 1.5f, 6.4f, seed % 2 == 0 ? RedC : TealC, Gold, null, seed);
                }
            }
            foreach (float y in new[] { 4.2f, 7f, 26.4f, 29.4f }) b.Turned(V(0f, y, 0f), Prof(R(y) + 0.02f, 0f, R(y) + 0.28f, 0.1f, R(y) + 0.28f, 0.42f, R(y) + 0.02f, 0.52f), Bronze, 8, 0f, seed);
            Color[] rows = { Ash, AshL, AshD, Ash, AshL, RkL, Rk, RkD, RkD };
            b.Turned(V(0f, 30f, 0f), Prof(2.6f, 0f, 3.1f, 1.2f, 3.1f, 2.2f, 4.4f, 4.6f, 4.4f, 5.6f, 6.6f, 10f, 6.8f, 11.2f, 10f, 18f, 13f, 24f), Rk, 8, 0.05f, seed, i => rows[i], inside: V(0f, 14f, 0f));
        }

        /// <summary>The end of a terrace, where its homes begin or stop.</summary>
        static void TerraceEnd(MeshBuilder b, int s, int t, float z)
        {
            b.Grain = 15f;
            using var _ = b.PushXf(V(s * (HP.Face(t) + (50f - HP.Face(t)) / 2f), HP.Street(t), z), z == 6f ? 0f : 180f);
            float hw = (50f - HP.Face(t)) / 2f;
            Blocks(b, V(-hw, 0f, 0f), V(hw, 0f, 0f), V(hw, HP.Rise + (t == 2 ? 1.6f : 0f), 0f), V(-hw, HP.Rise + (t == 2 ? 1.6f : 0f), 0f), Rock, 130 + t, V(0f, 0f, 9f), 1.1f, 2f);
            if (!solid) b.Box(V(0f, HP.Rise - 0.26f, -0.12f), V(2f * hw, 0.5f, 0.4f), AshL);
        }

        /// <summary>A street of an upper terrace between za and zb: its flags, the balustrade along its edge with a pier every bay (a
        /// brazier on each: HallsFires), open where a flight comes up and where the bridge begins.</summary>
        static void Street(MeshBuilder b, int s, int t, float za, float zb)
        {
            float x0 = HP.Face(t - 1), x1 = HP.Face(t), y = HP.Street(t);
            if (solid)
            {
                b.Box(V(s * (x0 + x1 + 0.4f) / 2f, y - 0.22f, (za + zb) / 2f), V(x1 - x0 + 0.4f, 0.54f, zb - za), Rock);
            }
            else
            {
                Paves(b, Mathf.Min(s * (x0 - 0.05f), s * (x1 + 0.5f)), Mathf.Max(s * (x0 - 0.05f), s * (x1 + 0.5f)), za, zb, y, 1.5f, PaveC, 150 + t * 5 + s + (int)za);
                b.Box(V(s * (x0 - 0.02f), y - 0.195f, (za + zb) / 2f), V(0.44f, 0.51f, zb - za), AshL);
                // (its underside, seen from the street below where the rock stands back)
                Quad(b, V(s * (x0 + 0.1f), y - 0.4f, za), V(s * (x0 + 2.2f), y - 0.4f, za), V(s * (x0 + 2.2f), y - 0.4f, zb), V(s * (x0 + 0.1f), y - 0.4f, zb), RkD, V(s * x0, y + 9f, za));
            }
            using var _ = b.PushXf(V(s * (x0 + 0.32f), y, 0f), s * 90f);
            // (along the face's own x: z = -s x)
            float gap = HP.BayZ + (HP.FlightBay[t - 1] + 1) * HP.BayW;
            // (the piers at its ends are over a metre thick: more than a metre and a half lies open between them)
            var gaps = new List<(float A, float B)> { (gap - HP.FlightTop - 0.95f, gap) };
            if (t == 1) gaps.Add((HP.SpanZ - HP.SpanHalf - 0.15f, HP.SpanZ + HP.SpanHalf + 0.15f));
            var cuts = new List<float> { za + 0.3f };
            for (int i = 0; i <= HP.BaysLong; i++) { float z = HP.BayZ + i * HP.BayW; if (z > za + 1f && z < zb - 1f && !gaps.Exists(g => z > g.A - 0.01f && z < g.B + 0.01f)) cuts.Add(z); }   // (none in the bridge's mouth)
            foreach (var (a, c) in gaps) { if (a > za && a < zb) cuts.Add(a); if (c > za && c < zb) cuts.Add(c); }
            cuts.Add(zb - 0.3f);
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], c = cuts[i + 1], m = (a + c) / 2f;
                bool open = false;
                foreach (var g in gaps) if (m > g.A && m < g.B) open = true;
                if (!open && c - a > 0.5f) Rail(b, Mathf.Min(-s * a, -s * c), Mathf.Max(-s * a, -s * c), 0f, 0f, 160 + i);
                if (i > 0) Pier(b, V(-s * a, 0f, 0f), 0.92f);
            }
        }

        /// <summary>A flight from one street to the next, against the face: solid masonry, a parapet of steps on its open side.</summary>
        static void Flight(MeshBuilder b, int s, int t)
        {
            float z0 = HP.BayZ + (HP.FlightBay[t] + 1) * HP.BayW - HP.FlightTop - HP.FlightRun, y = HP.Street(t), xf = HP.Face(t), xo = xf - HP.FlightW, z1 = z0 + HP.FlightRun, z2 = z1 + HP.FlightTop;
            const float rise = HP.Rise;
            float m = s * (xf + xo) / 2f;
            var inside = V(m, y + 1f, z1);
            // its open side, its end, the wall under the landing
            Blocks(b, V(s * xo, y, z0), V(s * xo, y, z1), V(s * xo, y + rise, z1), V(s * xo, y + 0.02f, z0), Ash, 170 + t, inside, 0.8f, 1.5f);
            Blocks(b, V(s * xo, y, z1), V(s * xo, y, z2), V(s * xo, y + rise, z2), V(s * xo, y + rise, z1), Ash, 171 + t, inside, 0.8f, 1.5f);
            Blocks(b, V(s * xo, y, z2), V(s * xf, y, z2), V(s * xf, y + rise, z2), V(s * xo, y + rise, z2), Ash, 172 + t, inside, 0.8f, 1.5f);
            if (solid)
            {
                Quad(b, V(s * xo, y + 0.05f, z0), V(s * (xf + 0.3f), y + 0.05f, z0), V(s * (xf + 0.3f), y + rise + 0.05f, z1), V(s * xo, y + rise + 0.05f, z1), Ash, V(m, y - 30f, z1));
                Quad(b, V(s * xo, y + rise + 0.05f, z1), V(s * (xf + 0.6f), y + rise + 0.05f, z1), V(s * (xf + 0.6f), y + rise + 0.05f, z2), V(s * xo, y + rise + 0.05f, z2), Ash, V(m, y - 30f, z1));
            }
            else
            {
                int n = Fittings.Rich ? 32 : 20;
                float run = HP.FlightRun / n, up = rise / n;
                for (int i = 0; i < n; i++)
                {
                    float z = z0 + run * i, h = y + up * (i + 0.5f) + 0.05f;
                    var c = Shade(PaveC, (H(173 + t, i) - 0.5f) * 0.16f);
                    b.Quad(V(s * xo, h, z), V(s * xf, h, z), V(s * xf, h, z + run), V(s * xo, h, z + run), c, Vector3.Up);
                    b.Quad(V(s * xo, h, z), V(s * xf, h, z), V(s * xf, h - up, z), V(s * xo, h - up, z), c.Darkened(0.28f), Vector3.Forward);
                }
                Paves(b, Mathf.Min(s * xo, s * xf), Mathf.Max(s * xo, s * xf), z1, z2, y + rise, 1.4f, PaveC, 174);
            }
            const int steps = 6;
            for (int i = 0; i < steps; i++)
            {
                float za = Mathf.Lerp(z0, z1, i / (float)steps), zb = Mathf.Lerp(z0, z1, (i + 1f) / steps), ya = y + rise * i / steps, yb = y + rise * (i + 1f) / steps;
                Hexa(b, new[] { V(s * (xo - 0.3f), ya - 0.35f, za), V(s * (xo + 0.06f), ya - 0.35f, za), V(s * (xo + 0.06f), yb - 0.35f, zb), V(s * (xo - 0.3f), yb - 0.35f, zb) }, new[] { V(s * (xo - 0.3f), ya + 0.95f, za), V(s * (xo + 0.06f), ya + 0.95f, za), V(s * (xo + 0.06f), yb + 0.95f, zb), V(s * (xo - 0.3f), yb + 0.95f, zb) }, AshD, 175 + i, 9f, 1.4f, AshL);
            }
            Pier(b, V(s * (xo - 0.12f), y, z0 - 0.15f), 0.8f);
            using (b.PushXf(V(s * (xo - 0.02f), y + rise, 0f), s * 90f)) Rail(b, Mathf.Min(-s * z1, -s * z2), Mathf.Max(-s * z1, -s * z2), 0f, 0f, 3);
            Rail(b, Mathf.Min(s * xo, s * xf), Mathf.Max(s * xo, s * xf), y + rise, z2 - 0.15f, 4);
        }

        /// <summary>The bridge from terrace to terrace, on arches that spring from two piers in the river.</summary>
        static void Span(MeshBuilder b)
        {
            const float l = 48f, w = HP.SpanHalf, y = HP.Rise;
            using var _ = b.PushXf(V(0f, 0f, HP.SpanZ));
            int n = solid ? 12 : 40;
            static float U(float x) => HP.Rise - 0.8f - 3.4f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(Mathf.Abs(x) - 13f) / 11f), 2f);
            for (int i = 0; i < n; i++)
            {
                float x0 = -l / 2f + l * i / n, x1 = x0 + l / n;
                var mid = V((x0 + x1) / 2f, y - 0.5f, 0f);
                b.Quad(V(x0, y + 0.05f, -w), V(x1, y + 0.05f, -w), V(x1, y + 0.05f, w), V(x0, y + 0.05f, w), Shade(PaveC, i % 2 == 0 ? 0f : 0.07f), Vector3.Up);
                foreach (int s in Sides)
                {
                    Quad(b, V(x0, y, s * w), V(x1, y, s * w), V(x1, U(x1), s * w), V(x0, U(x0), s * w), Shade(Ash, 0.07f * (i % 2) - 0.05f), mid);
                    if (!solid) b.Box(V((x0 + x1) / 2f, y - 0.1f, s * w * 1.06f), V(x1 - x0 + 0.01f, 0.26f, 0.3f), AshL);
                }
                Quad(b, V(x0, U(x0), -w), V(x1, U(x1), -w), V(x1, U(x1), w), V(x0, U(x0), w), RockD, mid);
            }
            foreach (int s in Sides)
            {
                Rail(b, -l / 2f, l / 2f, y, s * (w - 0.12f), 5);
                b.Turned(V(s * HP.RiverX, 0f, 0f), Prof(2.75f, -0.8f, 2.75f, 0.8f, 2.2f, 1.3f, 2f, 3.6f, 2.6f, 4.4f, 2.6f, 5.2f), Ash, 8, 0f, 3);
            }
            if (solid) return;
            for (int k = 0; k < 9; k++)
            {
                float x = -l / 2f + l * (k + 0.5f) / 9f;
                if (Mathf.Abs(Mathf.Abs(x) - HP.RiverX) < 2.4f) continue;
                Banner(b, x, y - 0.35f, -w - 0.16f, 1.1f, 2.4f, (k % 3) switch { 0 => RedC, 1 => TealC, _ => Plum }, Gold, k % 2 == 0 ? RuneOf(k) : null, k);
            }
        }

        /// <summary>The First Anvil on its three steps, a hammer standing on it.</summary>
        static void FirstAnvil(MeshBuilder b)
        {
            Color[] step = { AshD, Ash, AshL };
            for (int i = 0; i < 3; i++) { float r = HP.PlazaR - 1.6f * i, y = 0.47f * i; b.Turned(V(0f, y, 0f), Prof(r, -0.05f, r, 0.4f, r - 0.1f, 0.47f, 0f, 0.47f), step[i], 16, 0f, 3); }
            for (int k = 0; k < 16 && !solid; k++)
            {
                float a = Mathf.Tau * (k + 0.5f) / 16f, r = (HP.PlazaR - 1.6f) * Mathf.Cos(Mathf.Pi / 16f);
                using (b.PushXf(Vector3.Zero, Mathf.RadToDeg(Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a))))) RuneFlat(b, V(0f, 0.69f, -r - 0.02f), 0.13f, RuneOf(k), true);
            }
            foreach (var p in PlazaBowls) Brazier(b, p, 1.7f, 5);
            Color I0 = Iron, I1 = Shade(Iron, 0.06f), I2 = Shade(Iron, 0.16f);
            Plain(b, (-3f, 3f, -1.9f, 1.9f, 1.4f), (-1.7f, 1.7f, -1.2f, 1.2f, 3f), I0); Plain(b, (-1.7f, 1.7f, -1.2f, 1.2f, 3f), (-1.5f, 1.5f, -1.1f, 1.1f, 3.9f), I1);
            Plain(b, (-1.5f, 1.5f, -1.1f, 1.1f, 3.9f), (-3.6f, 3.2f, -1.7f, 1.7f, 5f), I1); b.Box(V(-0.2f, 5.55f, 0f), V(6.9f, 1.15f, 3.5f), I2);
            b.Box(V(-0.2f, 6.16f, 0f), V(6.6f, 0.08f, 3.2f), Shade(Iron, 0.3f)); b.Cylinder(V(3.1f, 5.5f, 0f), V(7.2f, 5.95f, 0f), 1.25f, 0.12f, I2, 12); b.Box(V(-0.2f, 4.95f, 0f), V(7f, 0.18f, 3.6f), Gold);
            for (int s = 0; s < 2; s++)
                using (b.PushXf(Vector3.Zero, 180f * s)) { Frieze(b, s == 0 ? -3.3f : -2.9f, s == 0 ? 2.9f : 3.3f, 5.25f, -1.72f, 2 + s, 0.62f, true); Frieze(b, -1.2f, 1.2f, 3.1f, -1.16f, 6, 0.5f, true); Gem(b, V(0f, 2f, -1.62f), 0.6f, 0.55f, 0.3f, BronzeL); }
            using (b.PushXf(V(-1.3f, 6.2f, 0.2f), 24f))
            {
                b.RoundBox(V(0f, 1f, 0f), V(1.9f, 1.9f, 3.2f), 0.2f, IronL, 2);
                foreach (int s in Sides) b.RoundBox(V(0f, 1f, s * 1.4f), V(2.15f, 2.15f, 0.5f), 0.12f, BronzeL, 2);
                b.Cylinder(V(0f, 1f, 0f), V(0f, 8.4f, 0f), 0.3f, 0.34f, WoodL, 10);
                foreach (float y in new[] { 2f, 4.6f, 7f }) b.Cylinder(V(0f, y, 0f), V(0f, y + 0.3f, 0f), 0.42f, 0.42f, Gold, 10);
                b.Sphere(V(0f, 8.6f, 0f), 0.62f, Gold, 8, 12);
            }
        }
        static readonly Vector3[] PlazaBowls = Around(4, 7.75f, 0.47f);
        static Vector3[] Around(int n, float r, float y) { var p = new Vector3[n]; for (int k = 0; k < n; k++) { float a = Mathf.Tau * (k + 0.5f) / n; p[k] = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); } return p; }

        /// <summary>The far wall: rock, an arch of dressed stone as high as a tower, in it the crucible on its chains, the basin the
        /// river comes from.</summary>
        static void GreatForge(MeshBuilder b)
        {
            using var _ = b.PushXf(V(0f, 0f, HP.End));
            const float r = 9f, spring = 13f;
            Rough(b, -50f, 50f, 0f, 54f, 77, 2.4f, 2.4f, 0.4f, (x, y) => Mathf.Abs(x) < 12.2f && y < 26f);
            var A = new List<Vector2> { new(-r, 0f), new(-r, spring) };
            for (int k = 1; k < 14; k++) A.Add(new Vector2(-r * Mathf.Cos(Mathf.Pi * k / 14f), spring + r * Mathf.Sin(Mathf.Pi * k / 14f)));
            A.Add(new(r, spring)); A.Add(new(r, 0f));
            Vector2 Out(Vector2 p, float g) => p.Y <= spring ? new(p.X + MathF.CopySign(g, p.X), p.Y) : V2((p - new Vector2(0f, spring)).Normalized() * (r + g)) + new Vector2(0f, spring);
            static Vector2 V2(Vector2 v) => v;
            Vector2[] Ring(float g) { var q = new Vector2[A.Count]; for (int i = 0; i < q.Length; i++) q[i] = Out(A[i], g); return q; }
            // the wall round it
            const float hw = 13.2f, top = 27f;
            for (int k = 0; k + 1 < A.Count; k++)
            {
                Vector2 a = A[k], c = A[k + 1];
                Vector2 Edge(Vector2 p) { if (p.Y <= spring) return new(MathF.CopySign(hw, p.X), p.Y); var d = p - new Vector2(0f, spring); float t = Mathf.Min(Mathf.Abs(d.X) > 1e-4f ? hw / Mathf.Abs(d.X) : 1e9f, d.Y > 1e-4f ? (top - spring) / d.Y : 1e9f); return new Vector2(0f, spring) + d * t; }
                Vector2 e = Edge(a), f = Edge(c);
                Quad(b, At(a, -0.4f), At(c, -0.4f), At(f, -0.4f), At(e, -0.4f), Shade(Ash, (H(180, k) - 0.5f) * 0.1f), V(0f, 10f, 9f));
                if (Mathf.Abs(e.X - f.X) > 1e-3f && Mathf.Abs(e.Y - f.Y) > 1e-3f) Tri(b, At(e, -0.4f), At(f, -0.4f), V(MathF.CopySign(hw, e.X + f.X), top, -0.4f), Ash, V(0f, 10f, 9f));
                var back = V(0f, 9f, 3f);
                // (a hair behind the ring of stones that lines its mouth)
                Vector2 Back(Vector2 p) => p.Y <= spring ? new(p.X + MathF.CopySign(0.015f, p.X), p.Y) : p + (p - new Vector2(0f, spring)).Normalized() * 0.015f;
                Vector2 ao = Back(a), co = Back(c);
                Quad(b, At(ao, -1.38f), At(co, -1.38f), At(co, 6f), At(ao, 6f), AshD, At(a, 3f) * 3f - back * 2f);
            }
            Frame(b, Ring(0f), Ring(1.6f), -1.4f, -0.3f, AshL, seed: 5, joint: 1.3f); Frame(b, Ring(-0.6f), Ring(0f), -0.6f, 0f, BronzeL, joint: 0f);
            using (b.Of(Finish.Plain)) Quad(b, V(-10f, 0f, 6f), V(10f, 0f, 6f), V(10f, 24f, 6f), V(-10f, 24f, 6f), ForgeBack, V(0f, 9f, 20f));
            foreach (int s in Sides) Pilaster(b, s * 12.2f, 0f, -0.3f, 2.4f, 26.6f, 5 + s, Ash, true);
            // the basin
            b.Turned(V(0f, 0f, -3f), Prof(7.4f, 0f, 7.4f, 1.3f, 7f, 1.6f, 6.4f, 1.6f), Ash, 12, 0f, 6);
            b.Turned(V(0f, 0f, -3f), Prof(6.4f, 1.6f, 6.3f, 0.8f), AshD, 12, 0f, 6, inside: V(0f, 1f, 0f) * 1f, rowColor: null);
            if (solid) { b.Turned(V(0f, 0f, -3f), Prof(6.4f, 1.2f, 0f, 1.2f), AshD, 12, 0f, 6); return; }
            b.Box(V(0f, 27.4f, -1.3f), V(27.4f, 1.5f, 3f), Ash); b.Box(V(0f, 28.4f, -1.6f), V(28.5f, 0.6f, 3.8f), AshL); Corbels(b, -12.4f, 12.4f, 26.7f, -0.4f, 5, 0.8f, 1.2f, 1.6f); Frieze(b, -9.5f, 9.5f, 24f, -0.5f, 4, 1.7f, true);
            b.Turned(V(0f, 13.6f, 2.4f), Prof(1.6f, 0f, 3f, 0.8f, 3.7f, 3.6f, 4f, 3.8f, 4f, 4.6f, 3.6f, 4.6f), Bronze, 12, 0.1f, 4);
            Frieze(b, -1.6f, 1.6f, 15.3f, -1.05f, 6, 1f, true);
            foreach (int s in Sides) { b.Beam(V(s * 3.8f, 17.6f, 2.4f), V(s * 6.5f, 23f, 2.4f), 0.35f, 0.35f, Iron); b.Beam(V(s * 3.2f, 14f, 1f), V(s * 8.6f, 12f, 1f), 0.4f, 0.4f, Iron); }
        }
        static readonly Color ForgeBack = Palette.Hex("#5a2a1a");

        /// <summary>A founder's plinth, over the river's arm; the capital between their helm and the vault.</summary>
        static void Plinth(MeshBuilder b, int s)
        {
            using var _ = b.PushXf(V(s * HP.FounderX, 0f, HP.FounderZ));
            Frus(b, (-7.2f, 7.2f, -6.4f, 5.4f, -0.6f), (-6.4f, 6.4f, -5.6f, 5f, 3.7f), Ash, 8 + s, 1, 0.9f, 1.8f);
            b.Box(V(0f, 3.95f, -0.3f), V(13.4f, 0.55f, 11.6f), AshL);
            using (b.PushXf(V(0f, 0f, -6.2f))) Frieze(b, -5.2f, 5.2f, 1.4f, 0f, 7 + s, 1.2f, true);
            Color[] rows = { Bronze, Bronze, BronzeL, AshD, Ash, AshL, Rk, RkD };
            b.Turned(V(0f, FounderTop, 0f), Prof(3.4f, 0f, 4.6f, 0.6f, 4.6f, 1.8f, 3.8f, 2.6f, 5.6f, 5.2f, 5.6f, 6.4f, 8.5f, 12f, 12f, 20f), Ash, 8, 0.05f, 5, i => rows[i], inside: V(0f, 9f, 0f));
        }
        /// <summary>The founders, 24 m of them in the city's stone: he with the hammer, she with the pick. The people of the city as they
        /// are, in one block each (CharacterParts.DwarfStatue).</summary>
        static void Founder(MeshBuilder b, int s)
        {
            using var _ = b.PushXf(V(s * HP.FounderX, FounderFoot, HP.FounderZ));
            // (nobody gets up there: what one could bump into is their rough shape)
            if (solid)
            {
                b.Cylinder(V(0f, 0f, 0f), V(0f, 12.4f, 0f), 5f, 5.4f, Ash, 10, true, true);
                b.Cylinder(V(0f, 12.4f, 0f), V(0f, 25.4f, 0f), 5.6f, 5.2f, Ash, 10, true, true);
                return;
            }
            var look = Characters.CharacterParts.RandomDwarf(new Random(7), s > 0 ? "smith" : "warden", s < 0);
            (look.Skin, look.HairColor, look.OutfitColor, look.OutfitColor2, look.PantsColor, look.Beard, look.Height) = (1, 4, s > 0 ? 0 : 5, 1, 12, s > 0 ? "plait" : "plaits", 1f);
            using (b.PushXf(new Transform3D(Basis.FromScale(Vector3.One * 19f), Vector3.Zero)))
                Characters.CharacterParts.DwarfStatue(b, look, s < 0 ? new(24f, 66f, 14f, FounderPick) : new(-4f, 30f, 16f), s < 0 ? new(-4f, 30f, 16f) : new(24f, 62f, 14f, FounderHammer));
            Color dark = Palette.Hex("#5e534f"), pale = Palette.Hex("#b9a998"), gilt = Palette.Hex("#c99a44");
            float stone = Finishes.Alpha(Finish.Stone), metal = Finishes.Alpha(Finish.Metal);
            b.Recolour((p, n, c) =>
            {
                float lum = 0.3f * c.R + 0.55f * c.G + 0.15f * c.B;
                bool gold = c.R > 0.8f && c.G is > 0.5f and < 0.87f && c.B < 0.5f && c.R - c.B > 0.4f;
                var o = gold ? gilt.Lerp(c, 0.3f) : dark.Lerp(pale, Mathf.Min(1f, lum * 1.15f));
                // (soot below, dust on what faces up)
                o = o.Darkened(0.16f * (1f - Mathf.Clamp((p.Y - 4f) / 14f, 0f, 1f))).Lerp(pale, gold ? 0f : 0.28f * Mathf.Max(0f, n.Y));
                o.A = gold ? metal : stone;
                return o;
            });
        }

        static void FounderHammer(MeshBuilder b)
        {
            float z = -0.4f;
            b.Cylinder(V(0f, 0f, 0.2f), V(0f, 0f, z + 0.02f), 0.017f, 0.019f, DwLeather, 10, true, true);
            b.Sphere(V(0f, 0f, 0.215f), 0.025f, GoldPlate, 6, 10);
            b.RoundBox(V(0f, 0f, z), V(0.1f, 0.2f, 0.1f), 0.016f, SteelPlate);
            foreach (int q in Sides) b.RoundBox(V(0f, q * 0.112f, z), V(0.125f, 0.045f, 0.125f), 0.012f, SteelPlate.Darkened(0.2f));
            b.RoundBox(V(0f, 0f, z), V(0.112f, 0.055f, 0.112f), 0.008f, GoldPlate);
        }

        static void FounderPick(MeshBuilder b)
        {
            float z = -0.4f;
            b.Cylinder(V(0f, 0f, 0.24f), V(0f, 0f, z - 0.02f), 0.016f, 0.02f, DwLeather, 10, true, true);
            float[] at = { -1f, -0.6f, -0.2f, 0.2f, 0.6f, 1f };
            b.Sweep(Array.ConvertAll(at, u => V(0f, 0.24f * u, z + 0.07f * u * u)), new[] { 0.006f, 0.02f, 0.028f, 0.028f, 0.02f, 0.006f }, new[] { 0.008f, 0.022f, 0.03f, 0.03f, 0.022f, 0.008f }, SteelPlate, 8);
            b.RoundBox(V(0f, 0f, z), V(0.07f, 0.075f, 0.08f), 0.012f, GoldPlate);
        }
        static readonly Color DwLeather = Palette.Hex("#9a6a40"), SteelPlate = Palette.Hex("#8d939d"), GoldPlate = Palette.Hex("#e0a83c");

        /// <summary>A founder's feet, over the floor, and the foot of the capital on their helm.</summary>
        public const float FounderFoot = 4.22f, FounderTop = 29.6f;

        /// <summary>The metal: the river's two arms, the channels from the basin, what falls out of the crucible, the basin
        /// (Shaders/molten.gdshader; see HoldMeshes.Molten).</summary>
        public static Mesh HallsMolten()
        {
            var b = new MeshBuilder { Finish = Finish.Plain, Bevel = 0f, Shade = 0f };
            void Strip(Func<float, float, Vector3> at, float l, int n, float fall, bool pool = false)
            {
                float[] us = { -1f, -0.4f, 0.4f, 1f };
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        float t0 = i / (float)n, t1 = (i + 1f) / n;
                        Vector3 p0 = at(us[k], t0), p1 = at(us[k + 1], t0), p2 = at(us[k + 1], t1), p3 = at(us[k], t1);
                        b.Quad(p0, p1, p2, p3, new Color(pool ? 0f : 1f, 1f, 1f, fall), default, new[] { new Vector2(Mathf.Abs(us[k]) * 0.8f, t0 * l), new Vector2(Mathf.Abs(us[k + 1]) * 0.8f, t0 * l), new Vector2(Mathf.Abs(us[k + 1]) * 0.8f, t1 * l), new Vector2(Mathf.Abs(us[k]) * 0.8f, t1 * l) });
                    }
            }
            const float y = -0.35f, w = HP.RiverHalf;
            foreach (int s in Sides)
            {
                Strip((u, t) => V(s * HP.RiverX + u * w, y, Mathf.Lerp(RiverTo, RiverFrom, t)), RiverTo - RiverFrom, 24, 0f);
                Strip((u, t) => V(s * Mathf.Lerp(6f, HP.RiverX + w, t), y + 0.02f, RiverTo - 1.5f + u * w * 0.9f), 9f, 3, 0f);
            }
            float z = HP.End;
            Strip((u, t) => V(u * 1.15f, Mathf.Lerp(17.9f, 1f, t), z - 1.7f - 0.6f * t * t + 0.3f * u * u), 17f, 8, 1f);
            Strip((u, t) => V(u * 1.05f, Mathf.Lerp(17.6f, 17.92f, t), z + Mathf.Lerp(0.6f, -1.7f, t)), 2.4f, 2, 1f);
            for (int k = 0; k < 2; k++)
            {
                float r = k == 0 ? 6.35f : 3.65f, h = k == 0 ? 1.2f : 17.6f, cz = k == 0 ? z - 3f : z + 2.4f;
                for (int i = 0; i < 24; i++)
                {
                    float a0 = Mathf.Tau * i / 24f, a1 = Mathf.Tau * (i + 1) / 24f;
                    int c = b.Vert(V(0f, h, cz), Vector3.Up, new Color(0f, 1f, 1f, 0f), new Vector2(0f, 0f)), d = b.Vert(V(Mathf.Cos(a0) * r, h, cz + Mathf.Sin(a0) * r), Vector3.Up, new Color(0f, 1f, 1f, 0f), new Vector2(0.95f, 0f)), e = b.Vert(V(Mathf.Cos(a1) * r, h, cz + Mathf.Sin(a1) * r), Vector3.Up, new Color(0f, 1f, 1f, 0f), new Vector2(0.95f, 0f));
                    b.Tri(c, d, e);
                }
            }
            return b.ToMesh();
        }

        // ---------------------------------------------------------------- what is set in many places

        /// <summary>A hump of stone over the river's arm, along x.</summary>
        public static void SmallBridge(MeshBuilder b)
        {
            const float w = 1.7f, l = 2.8f;
            int n = solid ? 6 : 8;
            static float F(float x) => 0.12f + 0.62f * (1f - x * x / (2.8f * 2.8f));
            for (int i = 0; i < n; i++)
            {
                float x0 = -l + 2f * l * i / n, x1 = -l + 2f * l * (i + 1) / n, m = (x0 + x1) / 2f;
                b.Quad(V(x0, F(x0), -w), V(x1, F(x1), -w), V(x1, F(x1), w), V(x0, F(x0), w), Shade(Ash, 0.06f * (i % 2)), Vector3.Up);
                foreach (int s in Sides)
                {
                    Quad(b, V(x0, F(x0), s * w), V(x1, F(x1), s * w), V(x1, F(x1) - 0.45f, s * w), V(x0, F(x0) - 0.45f, s * w), AshD, V(m, F(m), 0f));
                    if (solid) { Quad(b, V(x0, F(x0), s * w), V(x1, F(x1), s * w), V(x1, F(x1) + 0.95f, s * w), V(x0, F(x0) + 0.95f, s * w), AshD, V(m, F(m), 0f)); continue; }
                    b.Beam(V(x0, F(x0) + 0.8f, s * w), V(x1, F(x1) + 0.8f, s * w), 0.3f, 0.18f, AshL);
                    b.Box(V(m, F(m) + 0.36f, s * w), V(0.2f, 0.8f, 0.2f), Ash);
                }
            }
            foreach (int sx in Sides) foreach (int s in Sides) Pier(b, V(sx * l, 0f, s * w), 0.72f);
        }

        /// <summary>The mouth the river's arm runs out through, at its end by the stair: it looks along +z.</summary>
        public static void RiverMouth(MeshBuilder b)
        {
            using var _ = b.PushXf(Vector3.Zero, 180f);
            Frus(b, (-2.6f, 2.6f, 0f, 2.6f, -0.6f), (-2.3f, 2.3f, 0f, 2.4f, 2.7f), AshD, 7, 1, 0.7f, 1.3f, AshL);
            Frame(b, Cut(2.6f, 1.7f, 0.6f), Cut(3.5f, 2.2f, 0.9f), -0.25f, 0.3f, AshL, seed: 3); 
            if (solid) return;
            Plate(b, Cut(2.6f, 1.7f, 0.6f), -0.02f, 0.2f, Deep);
            for (int i = 0; i < 5; i++) b.Box(V(-1f + 0.5f * i, 0.8f, -0.12f), V(0.1f, 1.7f, 0.1f), Iron);
        }

        public static void Bench(MeshBuilder b)
        {
            b.RoundBox(V(0f, 0.42f, 0f), V(1.9f, 0.13f, 0.48f), 0.03f, WoodL, 2);
            foreach (int s in Sides) { Plain(b, (s * 0.68f - 0.1f, s * 0.68f + 0.1f, -0.2f, 0.2f, 0f), (s * 0.68f - 0.14f, s * 0.68f + 0.14f, -0.22f, 0.22f, 0.36f), Ash); }
        }

        /// <summary>One of the city's things in the places where it stands: x, y, z, yaw (degrees), how large. Radius: what one bumps
        /// into, a cylinder (0: its own faces, or nothing).</summary>
        public sealed record HallsThing(string Name, Action<MeshBuilder> Shape, List<(Vector3 At, float Yaw)> Places, float Radius = 0f, float Height = 0f, bool Faces = false);

        public static List<HallsThing> HallsThings()
        {
            var lamps = new List<(Vector3, float)>(); var tubs = new List<(Vector3, float)>(); var bridges = new List<(Vector3, float)>(); var benches = new List<(Vector3, float)>(); var carts = new List<(Vector3, float)>(); var mouths = new List<(Vector3, float)>();
            foreach (int s in Sides)
            {
                foreach (float z in LampZ) lamps.Add((V(s * 9.4f, 0.04f, z), 0f));
                foreach (float z in new[] { 5.4f, 20f, 44f, 102f }) tubs.Add((V(s * 7.6f, 0.04f, z), 0f));
                foreach (float z in HP.SmallBridgeZ) bridges.Add((V(s * HP.RiverX, 0f, z), 0f));
                foreach (float z in new[] { 11f, 32f }) benches.Add((V(s * 8.4f, 0.04f, z), 90f * s));
                for (int t = 1; t < HP.Terraces; t++) for (int i = 0; i < HP.BaysLong; i += 2) tubs.Add((V(s * (HP.Face(t - 1) + 1.25f), HP.Street(t) + 0.04f, HP.BayZ + (i + 0.5f) * HP.BayW), 0f));
                mouths.Add((V(s * HP.RiverX, 0f, RiverFrom), 0f));
            }
            foreach (float z in new[] { 21f, 23f, 25f, 55f, 86f, 88f }) carts.Add((V(TrackX, 0.12f, z), 0f));
            return new()
            {
                new("Lamp", StreetLamp, lamps, 0.34f, 3f), new("Tub", b => Tub(b, Vector3.Zero, 1.15f, 4), tubs, 0.5f, 0.6f), new("SmallBridge", SmallBridge, bridges, Faces: true), new("Bench", Bench, benches, 0.45f, 0.5f),
                new("Cart", b => MineCart(b, 3), carts, 0.75f, 1.2f), new("RiverMouth", RiverMouth, mouths, Faces: true), new("Chandelier", b => Chandelier(b, 3.4f, 24f, 10), Chandeliers.ConvertAll(p => (p, 0f))),
            };
        }
        static readonly float[] LampZ = { -4f, 8f, 20f, 32f, 44f, 56f, 80f, 92f, 104f };
        static readonly List<Vector3> Chandeliers = new() { V(0f, 25f, 14f), V(0f, 23f, 50f), V(0f, 25f, 98f) };

        // ---------------------------------------------------------------- light

        /// <summary>What burns in the city: where (the flames' foot), how large.</summary>
        public static List<(Vector3 At, float Size)> HallsFires()
        {
            var l = new List<(Vector3, float)>();
            foreach (var p in PlazaBowls) l.Add((V(p.X, p.Y + BrazierUp * 1.7f, p.Z + HP.PlazaZ), 1.7f));
            foreach (int s in Sides)
            {
                for (int t = 1; t < HP.Terraces; t++)
                    for (int i = 0; i <= HP.BaysLong; i++)
                    {
                        float z = HP.BayZ + i * HP.BayW;
                        bool mouth = t == 1 && Mathf.Abs(z - HP.SpanZ) < HP.SpanHalf;   // (the bridge's: one on either side of it)
                        foreach (float at in mouth ? new[] { z - HP.SpanHalf - 0.15f, z + HP.SpanHalf + 0.15f } : new[] { z }) l.Add((V(s * (HP.Face(t - 1) + 0.32f), HP.Street(t) + 1.42f, at), 0.7f));
                    }
                l.Add((V(s * (HP.StairHalf + 0.31f), 1.7f, HP.StairTo + 0.2f), 0.9f)); l.Add((V(s * (HP.StairHalf + 0.35f), HP.LandY + 1.62f, HP.LandTo - 0.2f), 0.85f));
            }
            return l;
        }

        /// <summary>A light: where, its colour, reach and strength; Rich: only where the graphics level has some to spare.</summary>
        public readonly record struct HallsLight(Vector3 At, string Hex, float Range, float Energy, bool Rich = false);

        /// <summary>The city's lights (its own frame), without those of the homes.</summary>
        public static List<HallsLight> HallsLights(HallsPlan p)
        {
            var l = new List<HallsLight>();
            const string warm = "#ffb765", hot = "#ff7a2a", cold = "#6fd8e8";
            l.Add(new(V(0f, p.HubY + 7f, p.HubZ), warm, 17f, 2.2f));
            for (float z = p.HubZ + HP.HubR + 5f; z < HP.LandFrom - 3f; z += 13f) l.Add(new(V(0f, p.TunnelY(z) + 4.5f, z), warm, 13f, 1.8f));
            l.Add(new(V(0f, HP.LandY + 5f, -34f), warm, 16f, 2f));
            foreach (int s in Sides)
            {
                foreach (float z in LampZ) l.Add(new(V(s * 9.4f, 2.7f, z), warm, 9f, 1.7f, (int)z % 24 != 8));
                for (float z = -8f; z < 124f; z += 14f) l.Add(new(V(s * HP.RiverX, 0.9f, z), hot, 9.5f, 1.8f, false));
                l.Add(new(V(s * 7f, 5f, -6f), warm, 13f, 1.4f, true));
                for (int t = 1; t < HP.Terraces; t++) for (int i = 0; i <= HP.BaysLong; i += 2) l.Add(new(V(s * (HP.Face(t - 1) + 1.2f), HP.Street(t) + 2.8f, HP.BayZ + i * HP.BayW), warm, 9f, 1.2f, true));
                l.Add(new(V(s * 8f, 8f, HP.FounderZ - 14f), "#ffb060", 24f, 3f)); l.Add(new(V(s * 19f, 24f, HP.FounderZ - 15f), "#ffd2a0", 26f, 3f));
                l.Add(new(V(s * 26f, 30f, 28f), cold, 26f, 1.3f, true)); l.Add(new(V(s * 26f, 30f, 88f), cold, 26f, 1.3f, true));
            }
            // (the yard: the lift's head, the forge's fire, the stall)
            l.Add(new(V(MP.LiftX, 2.6f, MP.LiftZ + 3f), warm, 10f, 1.8f)); l.Add(new(V(MP.SmithX + 1.1f, 1.7f, MP.SmithZ - 0.4f), hot, 8f, 2.2f)); l.Add(new(V(MP.SmithX, 2f, MP.SmithZ + 2.8f), warm, 7f, 1.2f, true)); l.Add(new(V(MP.DealerX, 2f, MP.DealerZ + 1.4f), warm, 8f, 1.7f));
            foreach (var c in Chandeliers) l.Add(new(c + V(0f, -1.5f, 0f), warm, 30f, 3.4f));
            foreach (var (y, z) in new[] { (4f, HP.End - 7f), (13f, HP.End - 6f) }) l.Add(new(V(0f, y, z), hot, 26f, 4.5f));
            l.Add(new(V(0f, 10f, HP.End + 3f), hot, 16f, 4f));
            l.Add(new(V(0f, 3.4f, HP.PlazaZ - 7f), warm, 13f, 1.6f)); l.Add(new(V(0f, 3.4f, HP.PlazaZ + 7f), warm, 13f, 1.6f, true));
            return l;
        }

        // ---------------------------------------------------------------- what one bumps into

        /// <summary>The city's floor and its kerbs, as boxes (x0, x1, y0, y1, z0, z1).</summary>
        public static List<(float X0, float X1, float Y0, float Y1, float Z0, float Z1)> HallsBoxes()
        {
            // (the floor, round the mine's shaft)
            const float x0 = MP.LiftX - MP.ShaftHalf, x1 = MP.LiftX + MP.ShaftHalf, z0 = MP.LiftZ - MP.ShaftHalf, z1 = MP.LiftZ + MP.ShaftHalf;
            var l = new List<(float, float, float, float, float, float)>
            {
                (-52f, 52f, -1.2f, 0.05f, HP.LandFrom - 2f, z0), (-52f, 52f, -1.2f, 0.05f, z1, HP.End + 2f), (-52f, x0, -1.2f, 0.05f, z0, z1), (x1, 52f, -1.2f, 0.05f, z0, z1),
            };
            foreach (int s in Sides)
            {
                float x = s * HP.RiverX, w = HP.RiverHalf + 0.56f;
                l.Add((x - w, x + w, -0.2f, 0.27f, RiverFrom, RiverTo + 2f));
                l.Add((x - w, x - HP.RiverHalf, -0.2f, 0.31f, RiverFrom, RiverTo)); l.Add((x + HP.RiverHalf, x + w, -0.2f, 0.31f, RiverFrom, RiverTo));
            }
            return l;
        }
    }
}
