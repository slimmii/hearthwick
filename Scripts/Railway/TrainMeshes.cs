// The railway's procedural meshes: a little green steam locomotive with brass bands, its coal tender, open-sided
// excursion carriages with bench rows (you can see yourself riding), the timber-framed station house with its canopy and
// clock, the name boards, and the crossbuck signs at level crossings. Every vehicle faces -Z (its front) with its origin
// on the rails, halfway between its axles; wheels are built separately so they can turn.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.Trains
{
    public static class TrainMeshes
    {
        public static readonly Color LocoGreen = Palette.Hex("#3b7d4f"), LocoDark = Palette.Hex("#2b2f38"), WheelRed = Palette.Hex("#b8432f");
        public static readonly Color Brass = Palette.Hex("#e3b54e"), Cream = Palette.Hex("#f2e5c4"), Roof = Palette.Hex("#4a4f5c");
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
            /// <summary>Where the chimney's smoke comes out (locomotive only).</summary>
            public Vector3 Chimney;
            /// <summary>Where the head lamp shines from.</summary>
            public Vector3 Lamp;
        }

        static void Chassis(MeshBuilder b, float len, float y0 = 0.55f, float y1 = 0.9f)
        {
            b.Box(new Vector3(0, (y0 + y1) * 0.5f, 0), new Vector3(1.75f, y1 - y0, len - 0.2f), LocoDark);
            // buffer beams and buffers at both ends
            foreach (float sz in new[] { -1f, 1f })
            {
                float z = sz * (len * 0.5f - 0.12f);
                b.Box(new Vector3(0, 0.78f, z), new Vector3(2.0f, 0.34f, 0.2f), WheelRed);
                foreach (float sx in new[] { -0.62f, 0.62f })
                {
                    b.Cylinder(new Vector3(sx, 0.8f, z), new Vector3(sx, 0.8f, z + sz * 0.28f), 0.08f, 0.08f, LocoDark, 8);
                    b.Cylinder(new Vector3(sx, 0.8f, z + sz * 0.28f), new Vector3(sx, 0.8f, z + sz * 0.32f), 0.14f, 0.14f, LocoDark, 10);
                }
                b.Box(new Vector3(0, 0.78f, z + sz * 0.2f), new Vector3(0.14f, 0.12f, 0.2f), Palette.Iron);
            }
        }

        public static Vehicle Locomotive()
        {
            var b = new MeshBuilder();
            var v = new Vehicle { Length = 7.4f };
            Chassis(b, v.Length);
            float by = 1.78f, br = 0.74f;
            // the boiler and its brass bands, the smokebox and its door
            b.Cylinder(new Vector3(0, by, -3.1f), new Vector3(0, by, 0.7f), br, br, LocoGreen, 20);
            for (float z = -2.6f; z <= 0.4f; z += 0.95f) b.Cylinder(new Vector3(0, by, z - 0.04f), new Vector3(0, by, z + 0.04f), br + 0.025f, br + 0.025f, Brass, 20);
            b.Cylinder(new Vector3(0, by, -3.65f), new Vector3(0, by, -3.05f), br + 0.04f, br + 0.04f, LocoDark, 20);
            using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(0, by, -3.66f))))
            {
                b.Ellipsoid(Vector3.Zero, new Vector3(0.6f, 0.6f, 0.14f), Palette.Iron, 6, 18);
                b.Box(new Vector3(0, -0.36f, -0.1f), new Vector3(0.5f, 0.16f, 0.06f), Brass);
            }
            // the chimney, the steam dome, the sand dome, a whistle
            b.Cylinder(new Vector3(0, by + 0.5f, -2.95f), new Vector3(0, by + 1.25f, -2.95f), 0.2f, 0.24f, LocoDark, 12);
            b.Cylinder(new Vector3(0, by + 1.25f, -2.95f), new Vector3(0, by + 1.5f, -2.95f), 0.34f, 0.3f, LocoDark, 12);
            b.Cylinder(new Vector3(0, by + 1.43f, -2.95f), new Vector3(0, by + 1.5f, -2.95f), 0.36f, 0.36f, Brass, 12);
            v.Chimney = new Vector3(0, by + 1.55f, -2.95f);
            b.Ellipsoid(new Vector3(0, by + 0.7f, -1.2f), new Vector3(0.36f, 0.4f, 0.36f), Brass, 8, 14, 0f);
            b.Cylinder(new Vector3(0, by + 0.55f, -1.2f), new Vector3(0, by + 0.72f, -1.2f), 0.36f, 0.36f, Brass, 14);
            b.Ellipsoid(new Vector3(0, by + 0.64f, 0.05f), new Vector3(0.26f, 0.3f, 0.26f), LocoGreen, 8, 12, 0f);
            b.Cylinder(new Vector3(0, by + 0.62f, 0.05f), new Vector3(0, by + 0.72f, 0.05f), 0.27f, 0.27f, Brass, 12);
            b.Cylinder(new Vector3(0.18f, by + 0.7f, 0.5f), new Vector3(0.18f, by + 1.0f, 0.5f), 0.04f, 0.05f, Brass, 8);
            // running boards with a red edge, the cylinders and the motion
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Box(new Vector3(sx * 0.95f, 1.0f, -1.1f), new Vector3(0.36f, 0.06f, 4.4f), LocoDark);
                b.Box(new Vector3(sx * 1.13f, 0.95f, -1.1f), new Vector3(0.04f, 0.14f, 4.4f), WheelRed);
                b.Cylinder(new Vector3(sx * 0.92f, 0.72f, -3.0f), new Vector3(sx * 0.92f, 0.72f, -2.05f), 0.27f, 0.27f, LocoGreen, 14);
                b.Cylinder(new Vector3(sx * 0.92f, 0.72f, -3.04f), new Vector3(sx * 0.92f, 0.72f, -2.96f), 0.29f, 0.29f, Brass, 14);
                b.Beam(new Vector3(sx * 1.02f, 0.62f, -2.0f), new Vector3(sx * 1.02f, 0.58f, 1.05f), 0.06f, 0.12f, Palette.Metal[0]);
            }
            // the cab: walls with windows, an arched roof that overhangs
            float cz0 = 0.75f, cz1 = 2.75f, cy0 = 0.95f, cy1 = 2.75f;
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Box(new Vector3(sx * 0.97f, (cy0 + 1.85f) * 0.5f, (cz0 + cz1) * 0.5f), new Vector3(0.08f, 1.85f - cy0, cz1 - cz0), LocoGreen);
                b.Box(new Vector3(sx * 0.97f, (2.45f + cy1) * 0.5f, (cz0 + cz1) * 0.5f), new Vector3(0.08f, cy1 - 2.45f, cz1 - cz0), LocoGreen);
                b.Box(new Vector3(sx * 0.97f, 2.15f, cz0 + 0.12f), new Vector3(0.08f, 0.6f, 0.24f), LocoGreen);
                b.Box(new Vector3(sx * 0.97f, 2.15f, cz1 - 0.35f), new Vector3(0.08f, 0.6f, 0.7f), LocoGreen);
                b.Box(new Vector3(sx * 1.0f, 1.86f, (cz0 + cz1) * 0.5f), new Vector3(0.05f, 0.05f, cz1 - cz0), Brass);
            }
            b.Box(new Vector3(0, (cy0 + cy1) * 0.5f, cz0), new Vector3(2.0f, cy1 - cy0, 0.08f), LocoGreen);
            foreach (float sx in new[] { -0.55f, 0.55f })
            {
                b.Use(Mat.NightGlow);
                b.Box(new Vector3(sx, 2.25f, cz0 - 0.03f), new Vector3(0.42f, 0.42f, 0.04f), Palette.Glass);
                b.Use(Mat.Toon);
                b.Cylinder(new Vector3(sx, 2.25f, cz0 - 0.05f), new Vector3(sx, 2.25f, cz0 - 0.07f), 0.26f, 0.26f, Brass, 14);
            }
            using (b.PushXf(new Transform3D(Basis.Identity.Scaled(new Vector3(1f, 0.32f, 1f)), new Vector3(0, cy1, (cz0 + cz1) * 0.5f))))
                b.Cylinder(new Vector3(0, 0, -(cz1 - cz0) * 0.5f - 0.15f), new Vector3(0, 0, (cz1 - cz0) * 0.5f + 0.15f), 1.15f, 1.15f, Roof, 18);
            b.Box(new Vector3(0, 1.3f, (cz0 + cz1) * 0.5f), new Vector3(1.85f, 0.1f, cz1 - cz0), Palette.Wood);
            // the cowcatcher, a head lamp, a number plate
            for (int i = -3; i <= 3; i++)
                b.Beam(new Vector3(i * 0.24f, 0.72f, -3.82f), new Vector3(i * 0.15f, 0.2f, -4.25f), 0.06f, 0.05f, WheelRed);
            b.Box(new Vector3(0, 0.72f, -3.82f), new Vector3(1.8f, 0.12f, 0.1f), WheelRed);
            b.Box(new Vector3(0, by + 0.72f, -3.55f), new Vector3(0.36f, 0.36f, 0.3f), LocoDark);
            b.Use(Mat.NightGlow);
            b.Cylinder(new Vector3(0, by + 0.72f, -3.7f), new Vector3(0, by + 0.72f, -3.74f), 0.13f, 0.13f, Palette.Glass, 12);
            b.Use(Mat.Toon);
            b.Box(new Vector3(0, by + 0.94f, -3.55f), new Vector3(0.4f, 0.06f, 0.34f), LocoDark);
            v.Lamp = new Vector3(0, by + 0.72f, -3.9f);
            v.Body = b.ToMesh();
            v.Axles.Add((-3.0f, 0.32f)); v.Axles.Add((-1.6f, 0.55f)); v.Axles.Add((-0.3f, 0.55f)); v.Axles.Add((1.0f, 0.55f)); v.Axles.Add((2.5f, 0.36f));
            return v;
        }

        public static Vehicle Tender()
        {
            var b = new MeshBuilder();
            var v = new Vehicle { Length = 4.2f };
            Chassis(b, v.Length);
            b.RoundBox(new Vector3(0, 1.55f, 0), new Vector3(1.95f, 1.3f, 3.7f), 0.08f, LocoGreen, 2);
            b.Box(new Vector3(0, 2.22f, 0), new Vector3(2.02f, 0.06f, 3.78f), Brass);
            b.Box(new Vector3(0, 1.0f, 0), new Vector3(2.0f, 0.06f, 3.76f), Brass);
            // the coal heap
            var rnd = new Random(3);
            for (int i = 0; i < 22; i++)
            {
                var p = new Vector3(((float)rnd.NextDouble() - 0.5f) * 1.5f, 2.25f + (float)rnd.NextDouble() * 0.2f, ((float)rnd.NextDouble() - 0.5f) * 3.0f);
                p.Y += 0.25f * (1f - Mathf.Abs(p.X) / 0.8f) * (1f - Mathf.Abs(p.Z) / 1.6f);
                b.Ellipsoid(p, new Vector3(0.24f, 0.16f, 0.22f), Palette.Hex("#30323a").Lightened((float)rnd.NextDouble() * 0.08f), 4, 6);
            }
            // a water filler on the back and a little ladder
            b.Cylinder(new Vector3(0.5f, 2.2f, 1.5f), new Vector3(0.5f, 2.42f, 1.5f), 0.18f, 0.18f, LocoDark, 10);
            foreach (float sx in new[] { -1f, 1f })
                b.Beam(new Vector3(sx * 0.4f, 0.95f, 1.98f), new Vector3(sx * 0.4f, 2.2f, 1.98f), 0.04f, 0.04f, Palette.Iron);
            for (float y = 1.15f; y < 2.2f; y += 0.28f) b.Beam(new Vector3(-0.4f, y, 1.98f), new Vector3(0.4f, y, 1.98f), 0.035f, 0.035f, Palette.Iron);
            v.Body = b.ToMesh();
            v.Axles.Add((-1.2f, 0.4f)); v.Axles.Add((1.2f, 0.4f));
            return v;
        }

        /// <summary>An open-sided excursion carriage: low painted sides, a roof on posts, four rows of benches facing forward.</summary>
        public static Vehicle Carriage(int style)
        {
            var b = new MeshBuilder();
            var v = new Vehicle { Length = 7.6f };
            var trim = CarTrim[style % CarTrim.Length];
            Chassis(b, v.Length);
            float len = v.Length - 0.3f, w = 2.15f;
            // the floor
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Box(new Vector3(0, FloorY - 0.05f, 0), new Vector3(w, 0.1f, len), Palette.WoodLight);
            b.Use(Mat.Toon); b.UvScale = 1f;
            // low sides with a gap for the doors in the middle, and the ends
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    float z0 = sz * 0.75f, z1 = sz * (len * 0.5f);
                    float zc = (z0 + z1) * 0.5f, zl = Mathf.Abs(z1 - z0);
                    b.Box(new Vector3(sx * (w * 0.5f - 0.04f), FloorY + 0.3f, zc), new Vector3(0.08f, 0.6f, zl), Cream);
                    b.Box(new Vector3(sx * (w * 0.5f - 0.02f), FloorY + 0.62f, zc), new Vector3(0.1f, 0.07f, zl), trim);
                    b.Box(new Vector3(sx * (w * 0.5f - 0.02f), FloorY + 0.06f, zc), new Vector3(0.1f, 0.12f, zl), trim);
                }
                // posts holding the roof: the corners, beside the doors
                foreach (float pz in new[] { -len * 0.5f + 0.06f, -0.75f, 0.75f, len * 0.5f - 0.06f })
                    b.Cylinder(new Vector3(sx * (w * 0.5f - 0.05f), FloorY, pz), new Vector3(sx * (w * 0.5f - 0.05f), 2.85f, pz), 0.05f, 0.05f, trim, 8);
                // a step under the door
                b.Box(new Vector3(sx * (w * 0.5f + 0.12f), 0.78f, 0), new Vector3(0.3f, 0.06f, 1.2f), LocoDark);
            }
            foreach (float sz in new[] { -1f, 1f })
                b.Box(new Vector3(0, FloorY + 0.5f, sz * (len * 0.5f - 0.04f)), new Vector3(w, 1.0f, 0.08f), Cream);
            // the roof: a shallow arch with a painted rim
            using (b.PushXf(new Transform3D(Basis.Identity.Scaled(new Vector3(1f, 0.22f, 1f)), new Vector3(0, 2.86f, 0))))
                b.Cylinder(new Vector3(0, 0, -len * 0.5f - 0.15f), new Vector3(0, 0, len * 0.5f + 0.15f), w * 0.5f + 0.18f, w * 0.5f + 0.18f, Roof, 18);
            b.Box(new Vector3(0, 2.86f, 0), new Vector3(w + 0.36f, 0.08f, len + 0.3f), trim);
            // benches facing forward (a seat and a back), lanterns under the roof
            foreach (float rz in SeatRows)
            {
                b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks") * 0.5f;
                b.Box(new Vector3(0, SeatY - 0.04f, rz), new Vector3(w - 0.25f, 0.08f, 0.5f), Palette.Wood);
                b.Box(new Vector3(0, SeatY + 0.32f, rz + 0.3f), new Vector3(w - 0.25f, 0.5f, 0.07f), Palette.Wood);
                b.Use(Mat.Toon); b.UvScale = 1f;
                foreach (float sx in new[] { -1f, 1f })
                    b.Box(new Vector3(sx * (w * 0.5f - 0.2f), (FloorY + SeatY) * 0.5f, rz), new Vector3(0.06f, SeatY - FloorY, 0.42f), Palette.WoodDark);
            }
            foreach (float lz in new[] { -1.7f, 1.7f })
            {
                b.Cylinder(new Vector3(0, 2.62f, lz), new Vector3(0, 2.8f, lz), 0.015f, 0.015f, Palette.Iron, 5);
                b.Box(new Vector3(0, 2.6f, lz), new Vector3(0.2f, 0.04f, 0.2f), Palette.Iron);
                b.Use(Mat.NightGlow);
                b.Box(new Vector3(0, 2.46f, lz), new Vector3(0.15f, 0.24f, 0.15f), Palette.Glass);
                b.Use(Mat.Toon);
                b.Box(new Vector3(0, 2.33f, lz), new Vector3(0.19f, 0.04f, 0.19f), Palette.Iron);
            }
            v.Body = b.ToMesh();
            v.Axles.Add((-2.7f, 0.4f)); v.Axles.Add((-2.0f, 0.4f)); v.Axles.Add((2.0f, 0.4f)); v.Axles.Add((2.7f, 0.4f));
            return v;
        }

        /// <summary>One axle: two wheels with spokes and a hub, turning about local x.</summary>
        public static Mesh Axle(float r, bool driving)
        {
            var b = new MeshBuilder();
            float x = 0.68f;
            b.Cylinder(new Vector3(-x, 0, 0), new Vector3(x, 0, 0), 0.06f, 0.06f, Palette.Iron, 8);
            foreach (float sx in new[] { -1f, 1f })
            {
                float o = sx * x;
                var basisX = new Basis(Vector3.Forward, Mathf.Pi * 0.5f);
                b.Cylinder(new Vector3(o - sx * 0.07f, 0, 0), new Vector3(o + sx * 0.07f, 0, 0), r, r, driving ? WheelRed : LocoDark, 18);
                b.Cylinder(new Vector3(o - sx * 0.06f, 0, 0), new Vector3(o + sx * 0.075f, 0, 0), r * 0.82f, r * 0.82f, driving ? WheelRed.Darkened(0.1f) : LocoDark.Lightened(0.08f), 18);
                b.Cylinder(new Vector3(o - sx * 0.07f, 0, 0), new Vector3(o - sx * 0.1f, 0, 0), r + 0.04f, r + 0.04f, LocoDark, 18);
                // spokes and a hub so the turning shows
                for (int i = 0; i < (driving ? 8 : 6); i++)
                {
                    float a = i * Mathf.Tau / (driving ? 8 : 6);
                    var end = new Vector3(o + sx * 0.08f, Mathf.Sin(a) * r * 0.8f, Mathf.Cos(a) * r * 0.8f);
                    b.Beam(new Vector3(o + sx * 0.08f, 0, 0), end, 0.05f, 0.05f, driving ? Brass : Palette.Metal[1]);
                }
                b.Cylinder(new Vector3(o + sx * 0.07f, 0, 0), new Vector3(o + sx * 0.12f, 0, 0), r * 0.25f, r * 0.25f, Brass, 10);
                if (driving) b.Cylinder(new Vector3(o + sx * 0.1f, r * 0.55f, 0), new Vector3(o + sx * 0.16f, r * 0.55f, 0), 0.07f, 0.07f, Palette.Metal[0], 8);
            }
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ the station

        /// <summary>The station house, its front (local -Z) toward the platform, in the houses' pudgy look (BuildingMesher.Pudgy.cs):
        /// plaster and chunky rounded timbers, fat round corner posts, a stone plinth, the puffed hip roof with rolled edges, a
        /// door between windows, a clock over the door, a chubby chimney; with a canopy reaching out over the platform.</summary>
        public static Mesh StationHouse(float canopyDepth, int seed, bool snow = false) => StationHouseData(canopyDepth, seed, snow).ToMesh();

        /// <summary>StationHouse's arrays (any thread).</summary>
        public static MeshData StationHouseData(float canopyDepth, int seed, bool snow = false)
        {
            var b = new MeshBuilder();
            var rnd = new Random(seed);
            float w = 8.4f, d = 5.0f, h = 3.4f, y0 = 0.4f, ry = y0 + h;
            var wall = Palette.WallPaint[rnd.Next(Palette.WallPaint.Length)].Lerp(Palette.Plaster, 0.5f);
            var roofCol = Palette.RoofPaint[rnd.Next(Palette.RoofPaint.Length)];
            var paint = Palette.Fabric[rnd.Next(Palette.Fabric.Length)];
            const float bw = BuildingMesher.BeamW, bo = BuildingMesher.BeamOut, br = BuildingMesher.BeamR;
            // a stone plinth bulging out at the foot, the walls
            b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
            float po = BuildingMesher.PlinthOut, pt = y0 + 0.25f;
            b.RoundBox(new Vector3(0, (pt - 0.25f) * 0.5f, d * 0.5f), new Vector3(w + po * 2, pt + 0.25f, d + po * 2), BuildingMesher.PlinthR, Palette.Stone, 3);
            b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
            b.Box(new Vector3(0, y0 + h * 0.5f, d * 0.5f), new Vector3(w, h, d), wall);
            b.Use(Mat.Toon); b.UvScale = 1f;
            var beam = Palette.WoodDark;
            // the timber frame: rails and posts a little proud of the walls, braces on the ends
            float yMid = y0 + h * 0.62f;
            foreach (float z in new[] { -bo * 0.5f, d + bo * 0.5f })
            {
                foreach (float x in new[] { -w * 0.25f, 0f, w * 0.25f })
                    b.RoundBox(new Vector3(x, y0 + h * 0.5f, z), new Vector3(bw, h, bo), br, beam, 2);
                foreach (float y in new[] { y0 + 0.2f, yMid, ry - bw * 0.5f })
                    b.RoundBox(new Vector3(0, y, z), new Vector3(w, bw, bo), br, beam, 2);
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (w * 0.5f + bo * 0.5f);
                b.RoundBox(new Vector3(x, y0 + h * 0.5f, d * 0.5f), new Vector3(bo, h, bw), br, beam, 2);
                foreach (float y in new[] { y0 + 0.2f, yMid, ry - bw * 0.5f })
                    b.RoundBox(new Vector3(x, y, d * 0.5f), new Vector3(bo, bw, d), br, beam, 2);
                b.RoundBeam(new Vector3(x, y0 + 0.3f, 0.25f), new Vector3(x, yMid - 0.1f, d * 0.5f - 0.15f), bo, bw * 0.85f, beam, br * 0.8f);
                b.RoundBeam(new Vector3(x, y0 + 0.3f, d - 0.25f), new Vector3(x, yMid - 0.1f, d * 0.5f + 0.15f), bo, bw * 0.85f, beam, br * 0.8f);
                // fat round posts on the corners, a little outward so they stay out of the walls' faces
                foreach (float z in new[] { 0f, d })
                {
                    var c = new Vector3(sx * (w * 0.5f + 0.08f), 0, z + (z > 0 ? 0.08f : -0.08f));
                    b.Cylinder(c + Vector3.Up * (pt - 0.05f), c + Vector3.Up * ry, BuildingMesher.CornerR, BuildingMesher.CornerR, beam, 14);
                }
            }
            // the door in a chunky frame under a fat lintel, windows with rounded shutters, sills and flower boxes (front and back)
            b.RoundBox(new Vector3(0, y0 + 1.1f, -0.08f), new Vector3(1.4f, 2.2f, 0.16f), 0.06f, Palette.Wood, 2);
            b.RoundBox(new Vector3(0, y0 + 2.25f, -0.12f), new Vector3(1.7f, 0.26f, 0.26f), 0.08f, Palette.Wood, 2);
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.RoundBox(new Vector3(0, y0 + 1.0f, -0.17f), new Vector3(1.05f, 1.95f, 0.06f), 0.03f, paint, 2);
            b.Use(Mat.Toon); b.UvScale = 1f;
            b.Sphere(new Vector3(0.36f, y0 + 0.95f, -0.22f), 0.06f, Brass, 5, 8);
            foreach (float zf in new[] { -0.05f, d + 0.05f })
                foreach (float wx in new[] { -2.75f, -1.35f, 1.35f, 2.75f })
                {
                    if (zf > 0 && Mathf.Abs(wx) < 2f) continue;
                    float sz = zf < 0 ? -1f : 1f;
                    b.RoundBox(new Vector3(wx, 2.0f, zf + sz * 0.02f), new Vector3(1.05f, 1.25f, 0.14f), 0.05f, Palette.Wood, 2);
                    b.Use(Mat.NightGlow);
                    b.Box(new Vector3(wx, 2.0f, zf + sz * 0.1f), new Vector3(0.8f, 1.0f, 0.04f), Palette.Glass);
                    b.Use(Mat.Toon);
                    b.RoundBox(new Vector3(wx, 2.0f, zf + sz * 0.12f), new Vector3(0.08f, 1.0f, 0.05f), 0.02f, Palette.Wood, 2);
                    foreach (float side in new[] { -1f, 1f })
                        b.RoundBox(new Vector3(wx + side * 0.74f, 2.0f, zf + sz * 0.1f), new Vector3(0.38f, 1.12f, 0.07f), 0.03f, paint, 2);
                    b.RoundBox(new Vector3(wx, 1.33f, zf + sz * 0.14f), new Vector3(1.25f, 0.15f, 0.3f), 0.06f, Palette.Wood, 2);
                    b.RoundBox(new Vector3(wx, 1.12f, zf + sz * 0.2f), new Vector3(1.0f, 0.26f, 0.32f), 0.07f, Palette.WoodLight, 2);
                    for (int k = 0; k < 4; k++)
                    {
                        var pos = new Vector3(wx - 0.36f + k * 0.24f, 1.3f, zf + sz * 0.2f);
                        b.Sphere(pos, 0.13f, Palette.Leaf, 5, 8);
                        b.Sphere(pos + new Vector3(0, 0.1f, sz * 0.04f), 0.08f, Palette.Fabric[(k * 3 + seed) % Palette.Fabric.Length], 5, 8);
                    }
                }
            // the houses' puffed hip roof, a chubby chimney, and the clock over the door
            BuildingMesher.PuffyRoof(b, new Vector3(0, ry, d * 0.5f), w, d, roofCol, "rooftiles", hip: true, snow);
            b.Use(Mat.Toon); b.UvScale = 1f;
            float rise = d * 0.5f * BuildingDims.RoofPitch;
            BuildingMesher.Chimney(b, new Vector3(w * 0.28f, ry - 0.4f, d * 0.7f), rise + BuildingMesher.RoofTh + 1.0f, snow);
            b.Use(Mat.Toon); b.UvScale = 1f;
            var clock = new Vector3(0, y0 + 2.95f, -bo - 0.08f);
            b.Cylinder(clock + new Vector3(0, 0, 0.06f), clock, 0.36f, 0.36f, beam, 18);
            b.Cylinder(clock, clock - new Vector3(0, 0, 0.05f), 0.29f, 0.29f, Palette.White, 18);
            b.Beam(clock - new Vector3(0, 0, 0.07f), clock + new Vector3(0, 0.21f, -0.07f), 0.04f, 0.02f, Palette.Ink);
            b.Beam(clock - new Vector3(0, 0, 0.07f), clock + new Vector3(0.14f, -0.07f, -0.07f), 0.04f, 0.02f, Palette.Ink);
            // the canopy over the platform, pudgy like the roof: fat green posts with round feet and caps, rounded brackets, a
            // thick rounded slab in the roof's tiles with a rolled front edge and a row of round scallops under it
            if (canopyDepth > 0)
            {
                float cl = 15f, top0 = y0 + 2.45f, top1 = top0 - 0.4f;   // (under the clock, and under the roof's eave roll)
                float th = 0.24f, pz = -canopyDepth + 0.35f;
                for (float x = -cl * 0.5f + 0.3f; x <= cl * 0.5f; x += 3.6f)
                {
                    b.Cylinder(new Vector3(x, 0, pz), new Vector3(x, top1 - 0.1f, pz), 0.11f, 0.09f, LocoGreen, 10);
                    b.Ellipsoid(new Vector3(x, 0.02f, pz), new Vector3(0.2f, 0.14f, 0.2f), LocoGreen, 5, 10, 0f);
                    b.RoundBeam(new Vector3(x, top1 - 0.6f, pz), new Vector3(x, top1 - 0.12f, pz + 0.65f), 0.09f, 0.09f, LocoGreen, 0.035f);
                    b.RoundBeam(new Vector3(x, top1 - 0.1f, pz), new Vector3(x, top0 - 0.1f, -0.1f), 0.12f, 0.1f, LocoGreen, 0.04f);
                }
                var a0 = new Vector3(0, top0, 0.05f); var a1 = new Vector3(0, top1, -canopyDepth);
                var dir = a1 - a0; float len = dir.Length(); var zf = dir / len;
                var yv = zf.Cross(Vector3.Right).Normalized(); if (yv.Y < 0) yv = -yv;
                var basis = new Basis(Vector3.Right, yv, zf);
                b.Use(Mat.Pattern("rooftiles")); b.UvScale = ProcTex.Metres("rooftiles");
                using (b.PushXf(new Transform3D(basis, (a0 + a1) * 0.5f + yv * (th * 0.5f))))
                    b.RoundBox(Vector3.Zero, new Vector3(cl, th, len), 0.08f, roofCol, 2);
                b.Use(Mat.Toon); b.UvScale = 1f;
                var edgeAt = a1 + yv * (th * 0.5f);
                b.Sweep(new[] { edgeAt - Vector3.Right * cl * 0.5f, edgeAt + Vector3.Right * cl * 0.5f }, new[] { 0.17f, 0.17f }, new[] { 0.17f, 0.17f }, roofCol.Darkened(0.12f), 12);
                for (float x = -cl * 0.5f + 0.25f; x < cl * 0.5f - 0.1f; x += 0.5f)
                    b.Ellipsoid(new Vector3(x, top1 - 0.08f, -canopyDepth + 0.02f), new Vector3(0.2f, 0.17f, 0.08f), Palette.White, 6, 10);
            }
            return b.ToData();
        }

        /// <summary>A station name board on two posts (the label is a Label3D the caller adds at y = 2.15).</summary>
        public static void NameBoard(MeshBuilder b)
        {
            foreach (float sx in new[] { -1.15f, 1.15f })
                b.Cylinder(new Vector3(sx, 0, 0), new Vector3(sx, 2.5f, 0), 0.06f, 0.06f, LocoGreen, 8);
            b.RoundBox(new Vector3(0, 2.15f, 0), new Vector3(2.7f, 0.62f, 0.08f), 0.03f, LocoGreen, 2);
            b.Box(new Vector3(0, 2.15f, 0), new Vector3(2.5f, 0.46f, 0.1f), Cream);
        }

        /// <summary>A level crossing's warning sign: a white St Andrew's cross with red edges on a post.</summary>
        public static void Crossbuck(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0, 0, 0), new Vector3(0, 2.2f, 0), 0.06f, 0.06f, Palette.White, 8);
            foreach (float a in new[] { 0.6f, -0.6f })
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, a), new Vector3(0, 2.05f, -0.06f))))
                {
                    b.Box(Vector3.Zero, new Vector3(1.15f, 0.2f, 0.04f), WheelRed);
                    b.Box(new Vector3(0, 0, -0.01f), new Vector3(1.05f, 0.12f, 0.04f), Palette.White);
                }
        }
    }
}
