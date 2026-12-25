// The railway's procedural meshes (sketched in tools/blender_sketch/trainlook.py): a green steam locomotive with brass
// bands, a crowned chimney, a bell, pipes and rivets, whose cab is a small cottage under clay tiles; its coal tender. The
// carriages are in TrainMeshes.Carriage.cs, the station and the signs in TrainMeshes.Station.cs. Every vehicle faces -Z (its
// front) with its origin on the rails, halfway between its axles; wheels and the rods between them are built separately so
// they can turn (Train.Place).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.Trains
{
    public static partial class TrainMeshes
    {
        public static readonly Color LocoGreen = Palette.Hex("#2f6f4a"), LocoDark = Palette.Hex("#2b2f38"), WheelRed = Palette.Hex("#b8432f");
        public static readonly Color Brass = Palette.Hex("#e3b54e"), Cream = Palette.Hex("#f2e5c4"), Roof = Palette.Hex("#4a4f5c");
        static readonly Color Steel = Fittings.Steel, Copper = Fittings.Copper;
        static readonly float[] Sides = { -1f, 1f };
        static bool Rich => Fittings.Rich;
        public static readonly Color[] CarTrim = { Palette.Hex("#b8432f"), Palette.Hex("#3f74b0"), Palette.Hex("#d98b2b") };

        /// <summary>The height of a carriage's floor and its bench seats above the top of the rails.</summary>
        public const float FloorY = 1.0f, SeatY = 1.44f;
        /// <summary>The bench rows of a carriage (local z of each row's seat) and the two seats of a row (local x).</summary>
        public static readonly float[] SeatRows = { -2.5f, -0.85f, 0.85f, 2.5f };
        public static readonly float[] SeatSide = { -0.48f, 0.48f };
        /// <summary>Where a passenger's hips are on a bench (local z from its row: back against the backrest) and how far the
        /// bench runs on in front of them (the legs lie out along it: CharacterRig.SitReach).</summary>
        public const float SeatHipZ = 0.08f, SeatReach = 0.33f;
        /// <summary>Where the driver's feet are in the locomotive's cab: on its floor, on the right, between the boiler's
        /// back and the cab's open back.</summary>
        public static readonly Vector3 CabStand = new(0.42f, 1.35f, 1.7f);

        public sealed class Vehicle
        {
            public Mesh Body;
            /// <summary>Axles: local z and wheel radius (each built as its own turning mesh).</summary>
            public readonly List<(float Z, float R)> Axles = new();
            public float Length;
            /// <summary>What the driving wheels move, on both sides at once: the coupling rod (its origin at the middle wheel's crank), the
            /// main rod (from that crank forward, -z) and the crosshead with its piston rod (locomotive only).</summary>
            public Mesh Coupling, Main, Crosshead;
            /// <summary>Where the chimney's smoke comes out (locomotive only).</summary>
            public Vector3 Chimney;
            /// <summary>Where the head lamp shines from.</summary>
            public Vector3 Lamp;
        }

        /// <summary>How far a crank is from its axle, which axle the main rod turns (z), how long it is, how high the cylinders lie.</summary>
        public const float Crank = 0.3f, DriveR = 0.55f, DriveZ = -0.3f, MainLen = 1.15f, CylinderY = 0.66f;

        /// <summary>Where the crosshead is (z) when the crank stands at (y, z) from its axle.</summary>
        public static float CrossheadZ(float y, float z)
        {
            float h = DriveR + y - CylinderY;
            return DriveZ + z - Mathf.Sqrt(MainLen * MainLen - h * h);
        }

        static MeshBuilder Shop() => new()
        {
            Finishes = new() { (LocoGreen, Finish.Gloss), (LocoDark, Finish.Metal), (WheelRed, Finish.Gloss), (Steel, Finish.Metal), (Copper, Finish.Metal), (Cream, Finish.Gloss),
                (CarTrim[1], Finish.Gloss), (CarTrim[2], Finish.Gloss) },
        };

        static Vector2[] P2s(params float[] v) { var p = new Vector2[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(v[2 * i], v[2 * i + 1]); return p; }

        /// <summary>The frame between the wheels, buffer beams with their buffers, hooks and rivets.</summary>
        static void Chassis(MeshBuilder b, float len, float y0 = 0.55f, float y1 = 0.9f)
        {
            foreach (float sx in Sides) b.Box(new Vector3(sx * 0.84f, (y0 + y1) * 0.5f, 0), new Vector3(0.07f, y1 - y0, len - 0.2f), LocoDark);
            b.Box(new Vector3(0, y1 - 0.06f, 0), new Vector3(1.62f, 0.1f, len - 0.2f), LocoDark);
            foreach (float sz in Sides)
            {
                float z = sz * (len * 0.5f - 0.12f), f = z + sz * 0.1f;
                var way = new Vector3(0, 0, sz);
                b.RoundBox(new Vector3(0, 0.78f, z), new Vector3(2.05f, 0.36f, 0.2f), 0.03f, WheelRed, 2);
                b.Border(new Vector3(0, 0.78f, f), Vector3.Right, way, 1.92f, 0.25f, 0.018f, 0.006f, Cream);
                foreach (float sx in new[] { -0.62f, 0.62f })
                {
                    b.TurnedZ(new Vector3(sx, 0.8f, f), P2s(0.15f, 0, 0.15f, sz * 0.03f, 0.095f, sz * 0.05f, 0.085f, sz * 0.14f), LocoDark, 12);
                    b.TurnedZ(new Vector3(sx, 0.8f, f + sz * 0.1f), P2s(0.055f, 0, 0.055f, sz * 0.09f, 0.15f, sz * 0.105f, 0.165f, sz * 0.125f, 0.14f, sz * 0.15f, 0, sz * 0.17f), Steel, 14);
                    for (int k = 0; k < 4; k++) { float a = Mathf.Tau * (k + 0.5f) / 4f; b.Rivet(new Vector3(sx + 0.122f * Mathf.Cos(a), 0.8f + 0.122f * Mathf.Sin(a), f + sz * 0.03f), way, 0.016f, Steel); }
                }
                foreach (float x in new[] { -0.94f, -0.36f, -0.25f, 0.25f, 0.36f, 0.94f })
                    foreach (float y in new[] { 0.67f, 0.89f }) b.Rivet(new Vector3(x, y, f), way, 0.018f, Brass);
                b.RoundBox(new Vector3(0, 0.78f, f + sz * 0.02f), new Vector3(0.2f, 0.2f, 0.05f), 0.02f, Palette.Iron, 1);
                b.Pipe(new[] { new Vector3(0, 0.8f, f + sz * 0.03f), new Vector3(0, 0.79f, f + sz * 0.14f), new Vector3(0, 0.7f, f + sz * 0.2f), new Vector3(0, 0.68f, f + sz * 0.12f), new Vector3(0, 0.74f, f + sz * 0.1f) }, 0.026f, Palette.Iron, 8, 6);
            }
        }

        /// <summary>An axle's boxes on both sides, each under a leaf spring.</summary>
        static void Springs(MeshBuilder b, float z, float r)
        {
            foreach (float sx in Sides)
            {
                b.RoundBox(new Vector3(sx * 0.9f, r, z), new Vector3(0.12f, 0.2f, 0.22f), 0.03f, Palette.Iron, 1);
                b.Sphere(new Vector3(sx * 0.965f, r, z), 0.055f, Brass, 4, 8);
                var leaf = Steel.Darkened(0.25f);
                if (Rich) for (int k = 0; k < 4; k++) b.Slab(new Vector3(sx * 0.92f, r + 0.13f + 0.022f * k, z), Vector3.Right, Vector3.Back, new Vector3(0.07f, 0.018f, 0.72f - 0.15f * k), leaf, true);
                else b.Box(new Vector3(sx * 0.92f, r + 0.16f, z), new Vector3(0.07f, 0.07f, 0.6f), leaf);
                foreach (float s in Sides) b.Beam(new Vector3(sx * 0.92f, r + 0.13f, z + s * 0.33f), new Vector3(sx * 0.9f, 0.62f, z + s * 0.36f), 0.03f, 0.03f, Palette.Iron);
            }
        }

        /// <summary>A painted line round a panel on a drum lying along z: from angle a0 to a1 (0 up, + to the right), z0 to z1.</summary>
        static void ArcLine(MeshBuilder b, float cy, float r, float z0, float z1, float a0, float a1, float w, Color c)
        {
            if (!Rich) return;
            const int n = 8;
            Vector3 P(float a, float z) => new(Mathf.Sin(a) * (r + 0.006f), cy + Mathf.Cos(a) * (r + 0.006f), z);
            Vector3 N(float a) => new(Mathf.Sin(a), Mathf.Cos(a), 0);
            float da = w / r;
            for (int i = 0; i < n; i++)
            {
                float x0 = Mathf.Lerp(a0, a1, i / (float)n), x1 = Mathf.Lerp(a0, a1, (i + 1f) / n);
                foreach (float z in new[] { z0, z1 - w }) b.Quad(P(x0, z), P(x1, z), P(x1, z + w), P(x0, z + w), c, N((x0 + x1) * 0.5f));
            }
            foreach (float a in new[] { a0, a1 - da }) b.Quad(P(a, z0), P(a + da, z0), P(a + da, z1), P(a, z1), c, N(a));
        }

        public static Vehicle Locomotive()
        {
            var b = Shop();
            var v = new Vehicle { Length = 7.4f };
            Chassis(b, v.Length);
            const float by = 1.78f, br = 0.74f;
            // the boiler: a drum with brass bands, painted panels between them
            b.TurnedZ(new Vector3(0, by, 0), P2s(br, -3.1f, br, -0.45f, br + 0.05f, 0.1f, br + 0.06f, 0.76f), LocoGreen, 28);
            foreach (var (z, r) in new[] { (-2.72f, br), (-1.92f, br), (-1.12f, br), (-0.42f, br + 0.003f), (0.34f, br + 0.055f) })
                b.TurnedZ(new Vector3(0, by, z), P2s(r - 0.01f, -0.05f, r + 0.022f, -0.036f, r + 0.03f, 0, r + 0.022f, 0.036f, r - 0.01f, 0.05f), Brass, 28);
            foreach (var (z0, z1) in new[] { (-2.62f, -2.02f), (-1.82f, -1.22f), (-1.02f, -0.52f) })
                foreach (float a0 in new[] { 0.62f, -1.95f }) ArcLine(b, by, br, z0, z1, a0, a0 + 1.33f, 0.022f, Cream);
            Smokebox(b, by, br);
            Chimney(b, by);
            v.Chimney = new Vector3(0, by + 1.62f, -3.3f);
            v.Lamp = new Vector3(0, by + 0.98f, -3.95f);
            Domes(b, by);
            foreach (float sx in Sides) Flank(b, sx, by, br);
            // the cowcatcher: ribs down from the beam to a pointed shoe
            var tip = new Vector3[9];
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 0.21f, t = Mathf.Abs(i) / 4f;
                b.Beam(new Vector3(x, 0.66f, -3.86f), new Vector3(x * 0.92f, 0.16f, -4.42f + 0.3f * t), 0.055f, 0.05f, WheelRed);
                tip[i + 4] = new Vector3(x * 0.94f, 0.15f, -4.44f + 0.3f * t);
            }
            for (int i = 0; i < 8; i++) b.Beam(tip[i], tip[i + 1], 0.06f, 0.06f, WheelRed);
            b.Box(new Vector3(0, 0.67f, -3.87f), new Vector3(1.78f, 0.1f, 0.09f), WheelRed);
            Cab(b);
            v.Body = b.ToMesh();
            v.Axles.Add((-3.0f, 0.32f)); v.Axles.Add((-1.6f, DriveR)); v.Axles.Add((DriveZ, DriveR)); v.Axles.Add((1.0f, DriveR)); v.Axles.Add((2.5f, 0.36f));
            Motion(v);
            return v;
        }

        /// <summary>The smokebox: rolled rims, rivets, a domed door on strap hinges with a ring of clamps and a hand wheel.</summary>
        static void Smokebox(MeshBuilder b, float by, float br)
        {
            b.TurnedZ(new Vector3(0, by, 0), P2s(br + 0.03f, -3.05f, br + 0.055f, -3.08f, br + 0.045f, -3.14f, br + 0.045f, -3.56f, br + 0.07f, -3.58f, br + 0.07f, -3.66f, br + 0.03f, -3.7f, 0.62f, -3.7f), LocoDark, 28);
            foreach (float z in new[] { -3.2f, -3.5f })
                for (int k = 0; k < 24; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f) / 24f;
                    var d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    b.Rivet(new Vector3(0, by, z) + d * (br + 0.045f), d, 0.018f, LocoDark.Lightened(0.12f));
                }
            var face = new Vector3(0, by, -3.7f);
            b.TurnedZ(face, P2s(0.62f, 0.02f, 0.62f, -0.03f, 0.56f, -0.06f, 0.4f, -0.11f, 0.2f, -0.145f, 0, -0.15f), LocoDark.Lightened(0.07f), 28);
            for (int k = 0; k < 10; k++)
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Tau * (k + 0.5f) / 10f), face)))
                {
                    b.RoundBox(new Vector3(0, 0.6f, -0.055f), new Vector3(0.07f, 0.13f, 0.05f), 0.018f, Palette.Iron, 1);
                    b.Rivet(new Vector3(0, 0.6f, -0.08f), Vector3.Forward, 0.022f, Brass);
                }
            foreach (float y in new[] { 0.24f, -0.24f })
            {
                b.Sweep(new Vector3[] { new(0.68f, by + y, -3.72f), new(0.52f, by + y, -3.79f), new(0.3f, by + y * 0.96f, -3.845f), new(0.06f, by + y * 0.9f, -3.86f) }, new[] { 0.045f, 0.045f, 0.036f, 0.02f }, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, Palette.Iron, 8,
                    up: new[] { Vector3.Forward }, roundCaps: false);
                b.Cylinder(new Vector3(0.7f, by + y - 0.08f, -3.73f), new Vector3(0.7f, by + y + 0.08f, -3.73f), 0.03f, 0.03f, Brass, 8);
            }
            var hub = new Vector3(0, by, -3.93f);
            Vector3 Rim(float a) => hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.17f;
            var ring = new Vector3[21]; var rr = new float[21];
            for (int k = 0; k <= 20; k++) { ring[k] = Rim(Mathf.Tau * k / 20f); rr[k] = 0.017f; }
            b.Sweep(ring, rr, rr, Brass, 6, up: new[] { Vector3.Forward }, roundCaps: false);
            for (int k = 0; k < 3; k++) b.Beam(hub, Rim(Mathf.Tau * k / 3f + 0.5f), 0.026f, 0.026f, Brass);
            b.Cylinder(new Vector3(0, by, -3.84f), new Vector3(0, by, -3.97f), 0.04f, 0.03f, Brass, 8);
        }

        /// <summary>The chimney (a skirt on the smokebox, a tapering stack, a copper lip and a crown) and the head lamp before it.</summary>
        static void Chimney(MeshBuilder b, float by)
        {
            var c = new Vector3(0, by, -3.3f);
            b.Lathe(c, P2s(0.42f, 0.62f, 0.33f, 0.7f, 0.235f, 0.84f, 0.2f, 0.98f, 0.215f, 1.16f, 0.24f, 1.3f), LocoDark, 20);
            b.Lathe(c, P2s(0.23f, 0.9f, 0.25f, 0.915f, 0.25f, 0.945f, 0.215f, 0.965f), Brass, 20);
            b.Lathe(c, P2s(0.235f, 1.26f, 0.27f, 1.29f, 0.33f, 1.38f, 0.355f, 1.46f, 0.34f, 1.5f, 0.28f, 1.5f), Copper, 20);
            b.Lathe(c, P2s(0.34f, 1.44f, 0.375f, 1.46f, 0.375f, 1.5f, 0.34f, 1.52f), Brass, 20);
            b.Cylinder(c + Vector3.Up * 1.44f, c + Vector3.Up * 1.445f, 0.3f, 0.3f, Palette.Ink, 14);
            for (int k = 0; k < 8; k++)
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.Tau * k / 8f), c + Vector3.Up * 1.5f)))
                {
                    b.Fan(Brass, Vector3.Forward, [new(-0.075f, 0, -0.365f), new(0.075f, 0, -0.365f), new(0.045f, 0.06f, -0.372f), new(0, 0.15f, -0.385f), new(-0.045f, 0.06f, -0.372f)]);
                    b.Fan(Brass.Darkened(0.15f), Vector3.Back, [new(-0.075f, 0, -0.35f), new(0.075f, 0, -0.35f), new(0.045f, 0.06f, -0.358f), new(0, 0.15f, -0.375f), new(-0.045f, 0.06f, -0.358f)]);
                    b.Sphere(new Vector3(0, 0.16f, -0.378f), 0.026f, Brass, 4, 7);
                }
            var l = new Vector3(0, by + 0.98f, -3.72f);
            b.RoundBox(new Vector3(0, by + 0.76f, -3.62f), new Vector3(0.3f, 0.05f, 0.3f), 0.015f, Palette.Iron, 1);
            b.TurnedZ(l, P2s(0, 0.2f, 0.12f, 0.19f, 0.17f, 0.12f, 0.17f, -0.1f), LocoDark, 16);
            b.TurnedZ(l, P2s(0.165f, -0.06f, 0.205f, -0.08f, 0.21f, -0.13f, 0.18f, -0.15f, 0.155f, -0.12f), Brass, 16);
            b.Lathe(l + new Vector3(0, 0, 0.02f), P2s(0.07f, 0.15f, 0.07f, 0.21f, 0.11f, 0.23f, 0.05f, 0.29f, 0.02f, 0.3f, 0.028f, 0.33f, 0, 0.35f), Brass, 10);
            b.Use(Mat.NightGlow);
            b.TurnedZ(l, P2s(0.16f, -0.11f, 0.1f, -0.14f, 0, -0.15f), Palette.Glass, 16);
            b.Use(Mat.Toon);
        }

        /// <summary>What stands on the boiler: a bell in its yoke, the steam dome, the sand dome with its pipes, the safety valves, the
        /// whistle.</summary>
        static void Domes(MeshBuilder b, float by)
        {
            var bell = new Vector3(0, by + 0.72f, -2.32f);
            foreach (float sx in Sides)
                b.Pipe(new[] { bell + new Vector3(sx * 0.2f, -0.02f, 0), bell + new Vector3(sx * 0.22f, 0.16f, 0), bell + new Vector3(sx * 0.17f, 0.33f, 0), bell + new Vector3(0, 0.42f, 0) }, 0.026f, Palette.Iron, 6, 7);
            b.Lathe(bell, P2s(0, 0.36f, 0.05f, 0.355f, 0.075f, 0.3f, 0.085f, 0.2f, 0.115f, 0.11f, 0.15f, 0.06f, 0.135f, 0.05f, 0.09f, 0.1f, 0, 0.2f), Brass, 16);
            b.Sphere(bell + new Vector3(0, 0.05f, 0), 0.032f, Palette.Iron, 5, 8);
            b.Lathe(new Vector3(0, by, -1.52f), P2s(0.43f, 0.6f, 0.36f, 0.68f, 0.3f, 0.78f, 0.3f, 0.9f, 0.27f, 1.02f, 0.19f, 1.11f, 0.08f, 1.15f, 0.045f, 1.17f, 0.06f, 1.2f, 0.03f, 1.245f, 0, 1.25f), Brass, 22);
            var sand = new Vector3(0, by, -0.75f);
            b.Lathe(sand, P2s(0.34f, 0.63f, 0.28f, 0.7f, 0.24f, 0.78f, 0.24f, 0.9f), LocoGreen, 18);
            b.Lathe(sand, P2s(0.25f, 0.88f, 0.265f, 0.9f, 0.265f, 0.94f, 0.24f, 0.96f, 0.2f, 1.02f, 0.1f, 1.06f, 0, 1.07f), Brass, 18);
            b.Lathe(sand, P2s(0.29f, 0.7f, 0.3f, 0.71f, 0.27f, 0.74f), Brass, 18);
            foreach (float sx in Sides)
            {
                b.Pipe(new Vector3[] { new(sx * 0.18f, by + 0.78f, -0.75f), new(sx * 0.4f, by + 0.72f, -0.76f), new(sx * 0.76f, by + 0.32f, -0.82f), new(sx * 0.83f, by - 0.3f, -0.88f), new(sx * 0.84f, 1.05f, -0.95f) }, 0.024f, Copper, 14, 7);
                b.Lathe(new Vector3(sx * 0.13f, by, 0.05f), P2s(0.09f, 0.74f, 0.065f, 0.78f, 0.06f, 0.92f, 0.08f, 0.94f, 0.05f, 0.97f, 0.05f, 1.03f, 0, 1.04f), Brass, 10);
            }
            b.Lathe(new Vector3(0.36f, by - 0.02f, 0.42f), P2s(0.04f, 0.7f, 0.028f, 0.74f, 0.028f, 0.86f, 0.06f, 0.88f, 0.06f, 1.02f, 0.045f, 1.06f, 0.015f, 1.08f, 0.015f, 1.12f, 0, 1.13f), Brass, 10);
        }

        /// <summary>One side of the engine: the handrail, the feed pipe, the running board and its wheel covers, the cylinder, the steps.</summary>
        static void Flank(MeshBuilder b, float sx, float by, float br)
        {
            const float a = 1.02f;
            var way = new Vector3(sx, 0, 0); var along = new Vector3(0, 0, -sx);
            Vector3 P(float z, float o = 0.09f) => new(sx * Mathf.Sin(a) * (br + o), by + Mathf.Cos(a) * (br + o), z);
            b.Cylinder(P(-3.5f), P(0.72f), 0.02f, 0.02f, Brass, 7);
            foreach (float z in new[] { -3.45f, -2.32f, -1.17f, 0f }) { b.Cylinder(P(z, 0f), P(z), 0.016f, 0.016f, Brass, 6); b.Sphere(P(z), 0.036f, Brass, 5, 8); }
            b.Pipe(new Vector3[] { new(sx * 0.86f, 1.3f, 0.72f), new(sx * 0.87f, 1.3f, -0.4f), new(sx * 0.87f, 1.3f, -1.5f), new(sx * 0.87f, 1.32f, -2.25f), new(sx * 0.84f, 1.5f, -2.42f), new(sx * 0.72f, 1.72f, -2.42f) }, 0.034f, Copper, 18, 8);
            b.TurnedX(new Vector3(sx * 0.73f, 1.74f, -2.42f), sx, P2s(0, 0.05f, 0.075f, 0.04f, 0.09f, 0, 0.075f, -0.05f), Brass, 10);
            // the running board with its red edge; covers over two wheels, a brass bead round each
            b.Box(new Vector3(sx * 0.98f, 1.0f, -1.35f), new Vector3(0.4f, 0.05f, 4.2f), LocoDark);
            b.Box(new Vector3(sx * 1.175f, 0.96f, -1.35f), new Vector3(0.03f, 0.15f, 4.2f), WheelRed);
            b.Box(new Vector3(sx * 1.192f, 0.95f, -1.35f), new Vector3(0.006f, 0.02f, 4.1f), Cream);
            for (int k = 0; k < 12; k++) b.Rivet(new Vector3(sx * 1.19f, 1.012f, -3.3f + 0.355f * k), way, 0.013f, Brass);
            foreach (float z in new[] { -1.6f, DriveZ })
            {
                const int n = 8;
                Vector3 A(float x, float t, float r = 0.66f) => new(sx * x, 0.55f + Mathf.Cos(t) * r, z + Mathf.Sin(t) * r);
                var bead = new Vector3[n + 1]; var br_ = new float[n + 1];
                for (int k = 0; k <= n; k++)
                {
                    float t0 = Mathf.Lerp(-0.78f, 0.78f, k / (float)n), t1 = Mathf.Lerp(-0.78f, 0.78f, (k + 1f) / n);
                    bead[k] = A(1.095f, t0); br_[k] = 0.018f;
                    if (k == n) break;
                    Vector3 p0 = A(1.09f, t0), p1 = A(1.09f, t1), up = new(0, Mathf.Cos((t0 + t1) * 0.5f), Mathf.Sin((t0 + t1) * 0.5f));
                    b.Quad(A(0.76f, t0), p0, p1, A(0.76f, t1), LocoGreen, up);
                    b.Quad(p0, p1, new Vector3(p1.X, 1.02f, p1.Z), new Vector3(p0.X, 1.02f, p0.Z), LocoGreen, way);
                }
                b.Sweep(bead, br_, br_, Brass, 6, up: new[] { way });
                if (Rich) b.Arms(new Vector3(sx * 1.09f, 1.105f, z), along, way, 0.13f, Cream);
            }
            // the cylinder: lagged and banded, its covers bolted on; the steam pipe down to it; the slide bars
            float X = sx * 0.95f; const float cy = CylinderY;
            b.TurnedZ(new Vector3(X, cy, 0), P2s(0, -3.13f, 0.2f, -3.12f, 0.26f, -3.08f, 0.3f, -3.06f, 0.3f, -2.98f, 0.265f, -2.97f), Brass, 18);
            b.TurnedZ(new Vector3(X, cy, 0), P2s(0.265f, -2.98f, 0.265f, -2.2f), LocoGreen, 18);
            b.TurnedZ(new Vector3(X, cy, 0), P2s(0.265f, -2.21f, 0.3f, -2.2f, 0.3f, -2.12f, 0.12f, -2.08f, 0.07f, -2.0f, 0, -2.0f), LocoDark, 18);
            foreach (float z in new[] { -2.8f, -2.4f }) b.TurnedZ(new Vector3(X, cy, z), P2s(0.262f, -0.025f, 0.28f, -0.012f, 0.28f, 0.012f, 0.262f, 0.025f), Brass, 18);
            for (int k = 0; k < 8; k++) { float t = Mathf.Tau * (k + 0.5f) / 8f; b.Rivet(new Vector3(X + 0.265f * Mathf.Cos(t), cy + 0.265f * Mathf.Sin(t), -3.075f), Vector3.Forward, 0.02f, Steel); }
            b.Pipe(new Vector3[] { new(sx * 0.66f, by - 0.4f, -3.32f), new(sx * 0.86f, by - 0.55f, -3.24f), new(sx * 0.95f, by - 0.76f, -3.0f), new(sx * 0.95f, 0.88f, -2.8f) }, 0.095f, LocoDark, 8, 10);
            foreach (float y in new[] { cy - 0.115f, cy + 0.115f }) b.Box(new Vector3(sx * 1.0f, y, -1.6f), new Vector3(0.07f, 0.03f, 1.1f), Steel);
            b.Box(new Vector3(sx * 1.0f, 0.78f, -1.04f), new Vector3(0.06f, 0.4f, 0.07f), LocoDark);
            // brakes, the steps up to the cab
            foreach (float z in new[] { -0.95f, 0.35f }) b.Beam(new Vector3(sx * 0.8f, 0.9f, z), new Vector3(sx * 0.8f, 0.42f, z + 0.04f), 0.05f, 0.08f, Palette.Iron);
            foreach (float y in new[] { 0.42f, 0.72f }) b.Box(new Vector3(sx * 1.08f, y, 2.3f), new Vector3(0.3f, 0.035f, 0.5f), LocoDark);
            foreach (float z in new[] { 2.08f, 2.52f }) b.Beam(new Vector3(sx * 0.95f, 0.92f, z), new Vector3(sx * 1.0f, 0.4f, z), 0.03f, 0.05f, Palette.Iron);
        }

        /// <summary>The cab, a small cottage: green panels with the valley's arms, timber posts and arches over them, a flower box on
        /// each side, plaster and round windows in front, the boiler's back with its fire and gauges, a roof of clay tiles.</summary>
        static void Cab(MeshBuilder b)
        {
            const float z0 = 0.75f, z1 = 2.78f, y0 = 0.95f, eave = 2.72f, apex = 3.5f, m = (z0 + z1) * 0.5f, L = z1 - z0;
            Color oak = Palette.Wood, plaster = Palette.Hex("#efe2c2");
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Box(new Vector3(0, 1.3f, m), new Vector3(1.86f, 0.1f, L), Palette.Wood);
            b.Use(Mat.Toon); b.UvScale = 1f;
            foreach (float sx in Sides)
            {
                float X = sx * 0.97f;
                var way = new Vector3(sx, 0, 0); var along = new Vector3(0, 0, -sx);
                b.Box(new Vector3(X, (y0 + 1.82f) * 0.5f, m), new Vector3(0.08f, 1.82f - y0, L), LocoGreen);
                b.Border(new Vector3(X + sx * 0.04f, 1.4f, m), along, way, 1.72f, 0.62f, 0.022f, 0.006f, Cream);
                b.Border(new Vector3(X + sx * 0.04f, 1.385f, m), along, way, L, 0.87f, 0.035f, 0.016f, Brass);
                b.Arms(new Vector3(X + sx * 0.045f, 1.42f, m), along, way, 0.4f, Cream);
                b.RoundBox(new Vector3(X + sx * 0.02f, 1.86f, m), new Vector3(0.17f, 0.11f, L + 0.12f), 0.03f, oak, 2);
                b.RoundBox(new Vector3(X, eave - 0.05f, m), new Vector3(0.15f, 0.14f, L + 0.12f), 0.03f, oak, 2);
                foreach (float z in new[] { z0 + 0.07f, m + 0.05f, z1 - 0.07f }) b.RoundBox(new Vector3(X, 2.28f, z), new Vector3(0.14f, 0.86f, 0.14f), 0.03f, oak, 2);
                foreach (var (a, c) in new[] { (z0 + 0.13f, m - 0.01f), (m + 0.11f, z1 - 0.13f) })
                {
                    b.Arch(new Vector3(X, 2.24f, a), Vector3.Back, 0.4f, 0.4f, 0.05f, 0.05f, oak.Lightened(0.08f));
                    b.Arch(new Vector3(X, 2.24f, c), Vector3.Forward, 0.4f, 0.4f, 0.05f, 0.05f, oak.Lightened(0.08f));
                }
                if (Rich) BuildingMesher.FlowerBox(b, new Vector3(X + sx * 0.2f, 1.96f, z0 + 0.52f), along, way, 0.72f, 5 + (int)sx, false);
            }
            // a plank deck behind it, on toward the tender
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Box(new Vector3(0, 0.936f, z1 + 0.4f), new Vector3(1.8f, 0.06f, 0.82f), Palette.Wood);
            b.Use(Mat.Toon); b.UvScale = 1f;
            // the front wall
            b.Box(new Vector3(0, (y0 + 2.0f) * 0.5f, z0), new Vector3(1.94f, 2.0f - y0, 0.08f), LocoGreen);
            b.Box(new Vector3(0, 2.36f, z0), new Vector3(1.94f, 0.74f, 0.07f), plaster);
            foreach (float s in Sides) b.Fan(plaster, new Vector3(0, 0, s), [new(-1f, eave, z0 + s * 0.035f), new(1f, eave, z0 + s * 0.035f), new(0, apex - 0.05f, z0 + s * 0.035f)]);
            b.RoundBox(new Vector3(0, eave - 0.04f, z0 - 0.02f), new Vector3(2.06f, 0.13f, 0.15f), 0.03f, oak, 2);
            b.RoundBox(new Vector3(0, eave - 0.04f, z1 - 0.02f), new Vector3(2.06f, 0.13f, 0.13f), 0.03f, oak, 2);
            b.RoundBeam(new Vector3(0, eave, z0 - 0.02f), new Vector3(0, apex - 0.1f, z0 - 0.02f), 0.13f, 0.13f, oak, 0.03f);
            foreach (float sx in Sides)
            {
                b.Beam(new Vector3(sx * 0.62f, eave, z0 - 0.02f), new Vector3(sx * 0.08f, apex - 0.35f, z0 - 0.02f), 0.1f, 0.1f, oak);
                var w = new Vector3(sx * 0.66f, 2.4f, z0 - 0.04f);
                b.Use(Mat.NightGlow);
                b.TurnedZ(w, P2s(0.19f, 0, 0.19f, -0.012f, 0, -0.016f), Palette.Glass, 16);
                b.Use(Mat.Toon);
                b.TurnedZ(w, P2s(0.19f, 0, 0.18f, -0.035f, 0.215f, -0.05f, 0.24f, -0.03f, 0.235f, 0), Brass, 16);
                b.Slab(w + new Vector3(0, 0, -0.025f), Vector3.Right, Vector3.Forward, new Vector3(0.38f, 0.018f, 0.014f), LocoDark, true);
                b.Slab(w + new Vector3(0, 0, -0.025f), Vector3.Right, Vector3.Forward, new Vector3(0.018f, 0.38f, 0.014f), LocoDark, true);
            }
            // the back of the boiler: the fire door ajar, three gauges, the regulator
            b.TurnedZ(new Vector3(0, 1.95f, z0 + 0.04f), P2s(0.6f, 0, 0.6f, 0.05f, 0.54f, 0.08f, 0, 0.081f), LocoDark, 20);
            b.RoundBox(new Vector3(0, 1.68f, z0 + 0.14f), new Vector3(0.36f, 0.26f, 0.05f), 0.02f, Palette.Iron, 1);
            b.Use(Mat.Emissive);
            b.Box(new Vector3(0, 1.675f, z0 + 0.165f), new Vector3(0.26f, 0.12f, 0.012f), Palette.Hex("#ff9a3c"));
            b.Use(Mat.Toon);
            foreach (var (x, y, r) in new[] { (-0.28f, 2.2f, 0.1f), (0f, 2.3f, 0.12f), (0.3f, 2.18f, 0.09f) })
            {
                var g = new Vector3(x, y, z0 + 0.12f);
                b.TurnedZ(g, P2s(r, 0, r, 0.05f, r * 0.8f, 0.06f, r * 0.78f, 0.045f), Brass, 12);
                b.Cylinder(g, g + new Vector3(0, 0, 0.048f), r * 0.8f, r * 0.8f, Palette.White, 12);
                b.Beam(g + new Vector3(0, 0, 0.054f), g + new Vector3(r * 0.4f, r * 0.4f, 0.054f), 0.012f, 0.012f, WheelRed);
            }
            b.Pipe(new Vector3[] { new(-0.34f, 2.0f, z0 + 0.2f), new(-0.1f, 1.98f, z0 + 0.24f), new(0.3f, 2.02f, z0 + 0.24f) }, 0.025f, WheelRed, 5, 8);
            // the roof: tiles over boards, belled out at the eaves, boards along its gables, brass finials
            const float W = 1.24f, zf = z0 - 0.28f, zb = z1 + 0.22f, H = apex - eave;
            var clay = Palette.Hex("#c9583a");
            foreach (float sx in Sides)
            {
                Vector3 At(float u, float t) => new(sx * W * (1f - t), eave - 0.06f + H * (1f - Mathf.Pow(Mathf.Max(0f, 1f - t), 0.86f)), Mathf.Lerp(zf, zb, sx > 0 ? u : 1f - u));
                var n = new Vector3(sx * H, W, 0).Normalized();
                const int rows = 5;
                for (int k = 0; k < rows; k++)
                {
                    float t0 = k / (float)rows, t1 = (k + 1f) / rows;
                    b.Quad(At(0, t0), At(1, t0), At(1, t1), At(0, t1), oak.Lightened(0.08f), -n);
                    if (!Rich) b.Quad(At(0, t0) + n * 0.08f, At(1, t0) + n * 0.08f, At(1, t1) + n * 0.08f, At(0, t1) + n * 0.08f, clay, n);
                    foreach (float u in new[] { 0f, 1f }) b.Beam(At(u, t0) + n * 0.02f, At(u, t1 + 0.01f) + n * 0.02f, 0.07f - 0.003f * (k & 1), 0.17f - 0.006f * (k & 1), oak);
                }
                if (Rich) BuildingMesher.Tiles(b, At, _ => n, _ => 0.06f, "rooftiles", clay, 11 + (int)sx, false);
            }
            BuildingMesher.RidgeCaps(b, new[] { new Vector3(0, apex + 0.02f, zf + 0.04f), new Vector3(0, apex + 0.02f, zb - 0.04f) }, Vector3.Up, clay.Darkened(0.12f), 4, 0.13f);
            foreach (float z in new[] { zf, zb })
                b.Lathe(new Vector3(0, apex, z), P2s(0, -0.3f, 0.05f, -0.22f, 0.035f, -0.1f, 0.05f, 0.12f, 0.035f, 0.18f, 0.075f, 0.25f, 0.06f, 0.31f, 0.02f, 0.36f, 0, 0.46f), Brass, 10);
        }

        /// <summary>The rods the wheels turn (Train.Place moves them with the cranks).</summary>
        static void Motion(Vehicle v)
        {
            MeshBuilder c = Shop(), r = Shop(), h = Shop();
            foreach (float sx in Sides)
            {
                float x = sx * 0.88f;
                foreach (float z in new[] { -1.6f, DriveZ, 1.0f })
                    c.TurnedX(new Vector3(x, 0, z - DriveZ), sx, P2s(0, -0.05f, 0.1f, -0.045f, 0.1f, 0.045f, 0.06f, 0.06f, 0, 0.065f), Steel, 10);
                foreach (var (z0, z1) in new[] { (-1.6f, DriveZ), (DriveZ, 1.0f) })
                {
                    float zm = (z0 + z1) * 0.5f - DriveZ;
                    c.Box(new Vector3(x, 0, zm), new Vector3(0.04f, 0.11f, z1 - z0 - 0.1f), Steel);
                    c.Box(new Vector3(x + sx * 0.022f, 0, zm), new Vector3(0.006f, 0.05f, z1 - z0 - 0.35f), WheelRed);
                }
                r.TurnedX(new Vector3(sx * 0.98f, 0, 0), sx, P2s(0, -0.05f, 0.12f, -0.04f, 0.12f, 0.04f, 0.07f, 0.055f, 0, 0.06f), Steel, 12);
                r.Beam(new Vector3(sx * 0.99f, 0, 0), new Vector3(sx * 1.0f, 0, -MainLen), 0.045f, 0.12f, Steel);
                h.RoundBox(new Vector3(sx * 1.0f, 0, 0), new Vector3(0.1f, 0.2f, 0.24f), 0.02f, Palette.Iron, 1);
                h.Cylinder(new Vector3(sx * 0.95f, 0, 0), new Vector3(sx * 0.95f, 0, -0.8f), 0.035f, 0.035f, Steel, 8);
            }
            v.Coupling = c.ToMesh(); v.Main = r.ToMesh(); v.Crosshead = h.ToMesh();
        }

        public static Vehicle Tender()
        {
            var b = Shop();
            var v = new Vehicle { Length = 4.2f };
            Chassis(b, v.Length);
            const float len = 3.75f, W = 1.0f;
            foreach (float z in new[] { -1.2f, 1.2f }) Springs(b, z, 0.4f);
            b.Box(new Vector3(0, 0.97f, 0), new Vector3(2.1f, 0.07f, len + 0.06f), LocoDark);
            b.Box(new Vector3(0, 0.97f, 0), new Vector3(2.12f, 0.02f, len + 0.08f), Brass);
            // a tank with rounded corners that flares out at its top under a brass coping
            const int per = 6, N = per * 4;
            Vector3 Out(int j, float o, float y)
            {
                const float R = 0.22f;
                int q = j / per % 4;
                float a = Mathf.Pi * 0.5f * (q + j % per / (per - 1f)), cx = q is 0 or 3 ? W - R : R - W, cz = q < 2 ? len * 0.5f - R : R - len * 0.5f;
                return new Vector3(cx + Mathf.Cos(a) * (R + o), y, cz + Mathf.Sin(a) * (R + o));
            }
            var prof = new Vector2[] { new(0, 1.0f), new(0, 1.86f), new(0.03f, 1.98f), new(0.1f, 2.1f), new(0.115f, 2.16f) };
            var g = new Vector3[prof.Length, N]; var top = new Vector3[N + 1]; var inn = new Vector3[N]; var rim = new float[N + 1];
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < prof.Length; i++) g[i, j] = Out(j, prof[i].X, prof[i].Y);
                top[j] = g[prof.Length - 1, j]; inn[j] = Out(j, -0.06f, 2.1f); rim[j] = 0.026f;
            }
            top[N] = top[0]; rim[N] = 0.026f;
            b.Grid(g, LocoGreen, wrapU: true, inside: (i, j) => new Vector3(0, prof[i].Y, 0));
            b.Fan(LocoDark, Vector3.Up, inn);
            for (int j = 0; j < N; j++) b.Quad(top[j], top[(j + 1) % N], inn[(j + 1) % N], inn[j], LocoGreen.Darkened(0.25f), Vector3.Up);
            b.Sweep(top, rim, rim, Brass, 6, up: new[] { Vector3.Up }, roundCaps: false);
            foreach (float sx in Sides)
            {
                var way = new Vector3(sx, 0, 0); var along = new Vector3(0, 0, -sx);
                foreach (float z in new[] { -0.92f, 0.92f }) b.Border(new Vector3(sx * W, 1.45f, z), along, way, 1.35f, 0.68f, 0.022f, 0.006f, Cream);
                foreach (float z in new[] { -1.72f, 0f, 1.72f })
                    for (int k = 0; k < 6; k++) b.Rivet(new Vector3(sx * W, 1.08f + 0.15f * k, z), way, 0.016f, LocoGreen.Lightened(0.12f));
                b.Arms(new Vector3(sx * W, 1.47f, -0.92f), along, way, 0.42f, Cream);
                WheelEmblem(b, new Vector3(sx * W, 1.46f, 0.92f), sx);
                foreach (float z in new[] { -1.3f, -0.45f, 0.45f, 1.3f }) { b.Cylinder(new Vector3(sx * 1.05f, 2.14f, z), new Vector3(sx * 1.05f, 2.36f, z), 0.016f, 0.016f, Brass, 6); b.Sphere(new Vector3(sx * 1.05f, 2.37f, z), 0.032f, Brass, 5, 7); }
                b.Cylinder(new Vector3(sx * 1.05f, 2.37f, -1.35f), new Vector3(sx * 1.05f, 2.37f, 1.35f), 0.018f, 0.018f, Brass, 7);
            }
            // the coal heap, a filler and a tool box behind it, a ladder up the back
            using (b.Of(Finish.Gloss))
                for (int i = 0; i < (Rich ? 46 : 20); i++)
                {
                    float x = (Faceted.H(3, i) - 0.5f) * 2f, z = (Faceted.H(4, i) - 0.5f) * 2f, h = 0.34f * (1f - x * x) * (1f - z * z * 0.8f), s = (Rich ? 0.12f : 0.18f) + 0.08f * Faceted.H(5, i);
                    b.Lump(new Vector3(x * 0.72f, 2.12f + h, z * 1.2f - 0.35f), new Vector3(s * 1.2f, s, s * 1.1f), Palette.Hex("#2c2e36").Lightened(0.1f * Faceted.H(6, i)), 3 + i, 0, 0.25f);
                }
            b.RoundBox(new Vector3(0, 2.2f, 1.35f), new Vector3(1.7f, 0.22f, 0.66f), 0.04f, LocoGreen.Darkened(0.25f), 2);
            b.Lathe(new Vector3(0.45f, 2.3f, 1.35f), P2s(0.2f, 0, 0.2f, 0.07f, 0.23f, 0.08f, 0.23f, 0.12f, 0.12f, 0.17f, 0.03f, 0.18f, 0.045f, 0.22f, 0, 0.24f), Brass, 14);
            b.RoundBox(new Vector3(-0.42f, 2.38f, 1.35f), new Vector3(0.62f, 0.2f, 0.4f), 0.03f, Palette.Wood, 2);
            foreach (float x in new[] { -0.62f, -0.22f }) b.Box(new Vector3(x, 2.385f, 1.35f), new Vector3(0.05f, 0.215f, 0.42f), Palette.Iron);
            foreach (float sx in Sides) b.Beam(new Vector3(sx * 0.3f, 0.9f, 1.95f), new Vector3(sx * 0.3f, 2.35f, 2.0f), 0.04f, 0.05f, Palette.Iron);
            for (int k = 0; k < 5; k++) b.Cylinder(new Vector3(-0.3f, 1.1f + 0.26f * k, 1.965f), new Vector3(0.3f, 1.1f + 0.26f * k, 1.965f), 0.018f, 0.018f, Palette.Iron, 6);
            v.Body = b.ToMesh();
            v.Axles.Add((-1.2f, 0.4f)); v.Axles.Add((1.2f, 0.4f));
            return v;
        }

        /// <summary>A winged wheel without the wings: a brass one on the tender's side.</summary>
        static void WheelEmblem(MeshBuilder b, Vector3 c, float sx)
        {
            Vector3 P(float a, float r, float o) => c + new Vector3(sx * o, Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            var ring = new Vector3[17]; var rr = new float[17];
            for (int k = 0; k <= 16; k++) { ring[k] = P(Mathf.Tau * k / 16f, 0.2f, 0.012f); rr[k] = 0.016f; }
            b.Sweep(ring, rr, rr, Brass, 6, up: new[] { new Vector3(sx, 0, 0) }, roundCaps: false);
            for (int k = 0; k < 8; k++) b.Beam(P(0, 0, 0.01f), P(Mathf.Tau * k / 8f, 0.19f, 0.01f), 0.018f, 0.02f, Brass);
            b.Sphere(c, 0.05f, Brass, 5, 8);
        }

        /// <summary>One axle: two wheels with a tyre of steel, spokes and a hub, turning about local x; driving ones are red, with a
        /// balance weight and a crank (straight up at rest).</summary>
        public static Mesh Axle(float r, bool driving)
        {
            var b = Shop();
            const float x = 0.68f;
            var col = driving ? WheelRed : LocoDark.Lightened(0.05f);
            int n = driving ? 12 : 8, seg = 24;
            b.Cylinder(new Vector3(-x, 0, 0), new Vector3(x, 0, 0), 0.06f, 0.06f, Palette.Iron, 8);
            foreach (float sx in Sides)
            {
                var o = new Vector3(sx * x, 0, 0); var way = new Vector3(sx, 0, 0);
                // the rim is a closed ring, so the wheel is open between its spokes
                b.TurnedX(o, sx, P2s(r * 0.93f, -0.06f, r * 0.8f, -0.05f, r * 0.8f, 0.05f, r * 0.86f, 0.06f, r * 0.93f, 0.06f), col, seg);
                b.TurnedX(o, sx, P2s(r * 0.92f, 0.07f, r, 0.065f, r, -0.05f, r + 0.045f, -0.06f, r + 0.045f, -0.1f, r * 0.9f, -0.1f, r * 0.9f, -0.05f), Palette.Iron.Lightened(0.22f), seg);
                b.TurnedX(o, sx, P2s(0, 0.13f, r * 0.12f, 0.125f, r * 0.16f, 0.09f, r * 0.24f, 0.07f, r * 0.24f, -0.06f, 0, -0.065f), driving ? Brass : Palette.Iron, 12);
                for (int k = 0; k < n; k++)
                {
                    float a = Mathf.Tau * (k + 0.5f) / n;
                    var d = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a));
                    b.Sweep(new[] { o + d * (r * 0.18f), o + d * (r * 0.5f), o + d * (r * 0.83f) }, new[] { r * 0.055f, r * 0.045f, r * 0.06f }, new[] { 0.034f, 0.026f, 0.034f }, col, Rich ? 6 : 4, up: new[] { way }, roundCaps: false);
                }
                if (!driving) continue;
                Span<Vector3> w = stackalloc Vector3[7];
                foreach (float f in Sides)
                {
                    for (int k = 0; k < 7; k++) { float t = Mathf.Lerp(-0.62f, 0.62f, k / 6f); w[k] = o + way * (0.045f * f) + new Vector3(0, -Mathf.Cos(t) * r * 0.82f, Mathf.Sin(t) * r * 0.82f); }
                    b.Fan(col, way * f, w);
                }
                b.Quad(w[0], w[6], w[6] + way * 0.09f, w[0] + way * 0.09f, col, Vector3.Up);
                b.Sweep(new[] { o + way * 0.05f, o + way * 0.05f + Vector3.Up * Crank }, new[] { 0.1f, 0.08f }, new[] { 0.035f, 0.03f }, col, 10, up: new[] { way });
                b.Cylinder(o + way * 0.06f + Vector3.Up * Crank, o + way * 0.32f + Vector3.Up * Crank, 0.045f, 0.045f, Steel, 8);
            }
            return b.ToMesh();
        }
    }
}
