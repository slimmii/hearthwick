// The windmill (sketched in tools/blender_sketch/windmill.py): a hollow tapered tower on a stone foot that you can walk
// into. Its door swings open for anyone close. On the ground floor are a plank floor, the millstone tun with its hopper
// (the shaft and runner stone turn with the sails), sacks of flour, a bench and a lantern, and a ladder along the back
// wall that climbs through a hatch (World/Ladders.cs) to the loft: the grain bin, the great wheel on the shaft, more
// sacks. The tower is three meshes and collision bodies: up to Cut (the ground floor), Cut..Cut2 (the loft) and above
// (the cap). While the player is inside, what is above their floor is hidden (and the sails with it) and the camera
// looks past it, like a house's roof.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;

namespace Hearthwick.World
{
    public sealed partial class WorldDecor
    {
        const float MillFloor = 0.5f, MillCut = 3.2f, MillWallT = 0.3f, MillDoorW = 1.6f, MillDoorH = 2.35f;
        const float MillY0 = 0.5f, MillY1 = 9.0f, MillR0 = 3.4f, MillR1 = 2.5f;
        /// <summary>The stone foot's radius (at the ground; it narrows a little up to the floor).</summary>
        const float MillFootR = MillR0 + 0.35f;
        const float MillSpin = 0.55f;
        /// <summary>The loft's floor, and where the tower is cut again above it.</summary>
        const float MillLoft = MillCut + 0.12f, MillCut2 = 5.4f;
        // the ladder stands along the back wall, leaning toward -x: one climbs it from its +x side, facing -x
        const float MillLadZ = 2.3f, MillLadFootX = 0.2f, MillLadTopX = -0.17f, MillLadTop = MillLoft + 0.95f, MillLadReach = 0.26f;
        /// <summary>The hatch in the loft's floor: from x0 to x1, from z0 on to the wall.</summary>
        const float MillHatchX0 = -0.2f, MillHatchX1 = 0.75f, MillHatchZ0 = 1.9f;

        Node3D mill, millShaft, millDoor;
        MeshInstance3D millMid, millTop, millShaftMid;
        StaticBody3D millMidBody, millTopBody;
        Vector3 millDoorAt;
        float millDoorAngle;
        /// <summary>Where the player is: 0 outside, 1 on the ground floor, 2 in the loft.</summary>
        int millView;

        /// <summary>The ladder's rails at height y.</summary>
        static float MillLadX(float y) => MillLadFootX + (MillLadTopX - MillLadFootX) * (y - MillFloor) / (MillLadTop - MillFloor);

        static float MillOuter(float y) => MillR0 + (MillR1 - MillR0) * (y - MillY0) / (MillY1 - MillY0);
        /// <summary>The game's yaw: 0 faces -z (the door), a quarter turn faces -x.</summary>
        static Vector3 YDir(float a) => new(-Mathf.Sin(a), 0, -Mathf.Cos(a));
        static float MillDoorHalf => Mathf.Asin(MillDoorW / 2 / MillOuter(MillFloor));

        /// <summary>A slice of a tapered round wall between yaws a0..a1 and heights ya..yb, t thick (rad(y) its outside);
        /// caps close the cut ends (the door's reveals), top the upper edge.</summary>
        static void Shell(MeshBuilder b, float a0, float a1, float ya, float yb, Color col, float t, Func<float, float> rad, bool caps, bool top = false)
        {
            int n = Math.Max(1, Mathf.CeilToInt((a1 - a0) / 0.22f));
            var inner = col.Darkened(0.06f);
            Vector3 P(float a, float y, float d) => YDir(a) * (rad(y) - d) + new Vector3(0, y, 0);
            Vector2 Uv(float a, float y, float d) => new Vector2(a * (rad(y) - d), -y) * b.UvScale;
            for (int i = 0; i < n; i++)
            {
                float p = a0 + (a1 - a0) * i / n, q = a0 + (a1 - a0) * (i + 1) / n;
                // the outside and the inside, smooth round the tower
                foreach (var (d, sign, c) in new[] { (0f, 1f, col), (t, -1f, inner) })
                {
                    var np = YDir(p) * sign; var nq = YDir(q) * sign;
                    int v0 = b.Vert(P(p, ya, d), np, c, Uv(p, ya, d)), v1 = b.Vert(P(q, ya, d), nq, c, Uv(q, ya, d));
                    int v2 = b.Vert(P(q, yb, d), nq, c, Uv(q, yb, d)), v3 = b.Vert(P(p, yb, d), np, c, Uv(p, yb, d));
                    b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
                }
                if (top) b.Quad(P(p, yb, t), P(q, yb, t), P(q, yb, 0), P(p, yb, 0), col, Vector3.Up);
            }
            if (!caps) return;
            foreach (var (a, s) in new[] { (a0, -1f), (a1, 1f) })
            {
                var nrm = new Vector3(-Mathf.Cos(a), 0, Mathf.Sin(a)) * s;
                b.Quad(P(a, ya, 0), P(a, ya, t), P(a, yb, t), P(a, yb, 0), col.Darkened(0.03f), nrm);
            }
        }

        void Windmill()
        {
            var site = WorldLayout.FindSite("windmill");
            var c = site.Center;
            float y0 = world.HF.Height(c.X, c.Z);
            float yawDeg = WorldPlan.YawToward(c, new P2(0, 0));
            var root = mill = new Node3D { Name = "Windmill", Position = new Vector3(c.X, y0, c.Z), RotationDegrees = new Vector3(0, yawDeg, 0) };
            AddChild(root);
            var plaster = Palette.Hex("#f4ead6");
            float f = MillFloor, h = MillDoorHalf, rDoor = MillOuter(f);
            Func<float, float> outer = MillOuter;

            // ---- below the cut: the stone foot, the walls with the doorway, the floor, the step, the low windows, the room
            var b = new MeshBuilder();
            bool snow = WorldLayout.Snowy(c);
            PropMeshes.InSnow = snow;
            b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
            Shell(b, 0, Mathf.Tau, -0.6f, f, Rich ? BuildingMesher.StoneMortar : Palette.Stone, 0.55f, y => MillFootR - 0.02f - 0.1f * (y + 0.6f) / 1.1f, false, true);
            // the doorstep, a quarter below the floor, down into the ground in front of the door
            const float stepZ = -(MillR0 + 0.55f);
            var stepAt = new Vector3(0, 0, stepZ);
            var stepWorld = root.Transform * stepAt;
            float ground = world.HF.Height(stepWorld.X, stepWorld.Z) - y0;
            float stepLow = Mathf.Min(ground, 0f) - 0.4f;
            b.Use(Mat.Toon); b.UvScale = 1f;
            using (b.Of(Finish.Stone)) b.RoundBox(new Vector3(0, (stepLow + 0.25f) * 0.5f, stepZ), new Vector3(MillDoorW + 0.5f, 0.25f - stepLow, 0.7f), 0.05f, Palette.Stone.Lightened(0.08f), 2);
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Cylinder(new Vector3(0, f - 0.12f, 0), new Vector3(0, f, 0), MillR0 - 0.15f, MillR0 - 0.15f, Palette.WoodLight, 24, false, true);
            b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
            Shell(b, h, Mathf.Tau - h, f, f + MillDoorH, plaster, MillWallT, outer, true);
            Shell(b, -h, h, f + MillDoorH, MillCut, plaster, MillWallT, outer, false, true);
            Shell(b, h, Mathf.Tau - h, f + MillDoorH, MillCut, plaster, MillWallT, outer, false, true);
            b.Use(Mat.Toon); b.UvScale = 1f;
            // the door frame: posts in the reveals and a lintel over them (inside; outside it is stones, MillFootLook)
            foreach (float s in new[] { -1f, 1f })
                b.RoundBox(new Vector3(s * (MillDoorW / 2 + 0.05f), f + MillDoorH / 2, -rDoor + 0.26f), new Vector3(0.14f, MillDoorH, MillWallT - 0.02f), 0.03f, Palette.WoodDark, 1);
            b.RoundBox(new Vector3(0, f + MillDoorH + 0.08f, -MillOuter(f + MillDoorH) + 0.22f), new Vector3(MillDoorW + 0.36f, 0.18f, MillWallT), 0.03f, Palette.WoodDark, 1);
            MillWindow(b, 1.9f, 1.95f);
            MillWindow(b, -2.2f, 1.95f);
            MillFootLook(b, snow);
            // the lantern by the door outside
            DecorMeshes.WallLamp(b, new Vector3(OutLampX, 2.1f, OutLampWallZ - 0.02f), Vector3.Right, Vector3.Forward);
            MillRoom(b);
            root.AddChild(b.ToInstance("WindmillMesh"));

            // ---- the loft (Cut..Cut2): the walls, its floor with the hatch, the windows there, what stands in it
            var u = new MeshBuilder();
            u.Use(Mat.Pattern("plaster")); u.UvScale = ProcTex.Metres("plaster");
            Shell(u, 0, Mathf.Tau, MillCut, MillCut2, plaster, MillWallT, outer, false, true);
            u.Use(Mat.Pattern("planks")); u.UvScale = ProcTex.Metres("planks");
            float rLoft = MillOuter(MillCut) - MillWallT + 0.03f;
            LoftFloor(u, MillLoft, rLoft, Palette.Wood);
            u.Use(Mat.Toon); u.UvScale = 1f;
            // the hatch's rim
            var rim = Palette.Wood.Darkened(0.2f);
            float rimY = MillCut - 0.05f;
            float zw0 = Mathf.Sqrt(rLoft * rLoft - MillHatchX0 * MillHatchX0), zw1 = Mathf.Sqrt(rLoft * rLoft - MillHatchX1 * MillHatchX1);
            u.Quad(new Vector3(MillHatchX0, rimY, MillHatchZ0), new Vector3(MillHatchX1, rimY, MillHatchZ0), new Vector3(MillHatchX1, MillLoft, MillHatchZ0), new Vector3(MillHatchX0, MillLoft, MillHatchZ0), rim, Vector3.Back);
            u.Quad(new Vector3(MillHatchX0, rimY, MillHatchZ0), new Vector3(MillHatchX0, rimY, zw0), new Vector3(MillHatchX0, MillLoft, zw0), new Vector3(MillHatchX0, MillLoft, MillHatchZ0), rim, Vector3.Right);
            u.Quad(new Vector3(MillHatchX1, rimY, MillHatchZ0), new Vector3(MillHatchX1, rimY, zw1), new Vector3(MillHatchX1, MillLoft, zw1), new Vector3(MillHatchX1, MillLoft, MillHatchZ0), rim, Vector3.Left);
            MillWindow(u, 0f, 4.4f);
            MillWindow(u, 2.6f, 4.6f);
            MillLoftRoom(u);
            MillStage(u, snow);
            millMid = u.ToInstance("WindmillLoft");
            root.AddChild(millMid);

            // ---- above Cut2: the walls, a window, the cap, the axle housing
            var t = new MeshBuilder();
            t.Use(Mat.Pattern("plaster")); t.UvScale = ProcTex.Metres("plaster");
            Shell(t, 0, Mathf.Tau, MillCut2, MillY1, plaster, MillWallT, outer, false);
            t.Use(Mat.Toon); t.UvScale = 1f;
            MillWindow(t, 0.7f, 6.6f, true, false);
            MillWindow(t, -0.9f, 6.9f, true, false);
            MillWindow(t, 2.6f, 7.0f, true, false);
            MillCap(t, snow);
            millTop = t.ToInstance("WindmillTop");
            root.AddChild(millTop);

            // ---- the shaft with the runner stone and the crown wheel (turns with the sails)
            millShaft = new Node3D { Name = "Shaft" };
            root.AddChild(millShaft);
            var sh = new MeshBuilder();
            MillShaftLook(sh);
            millShaft.AddChild(sh.ToInstance("ShaftMesh"));
            // (on through the loft, with the great wheel overhead)
            var sm = new MeshBuilder();
            MillShaftLoftLook(sm);
            millShaftMid = sm.ToInstance("ShaftLoftMesh");
            millShaft.AddChild(millShaftMid);

            // ---- the door: a plank leaf hung in the doorway, swinging inward
            float hingeZ = -(MillOuter(f) - MillWallT * 0.5f);
            millDoor = new Node3D { Name = "Door", Position = new Vector3(MillDoorW / 2 - 0.02f, f, hingeZ) };
            root.AddChild(millDoor);
            var d = new MeshBuilder();
            MillDoorLook(d);
            millDoor.AddChild(d.ToInstance("DoorMesh"));
            millDoorAt = new Vector3(0, f + 1f, hingeZ);

            // ---- collision: the foot, a ring of wall pieces round the doorway, the ramp, what stands in the rooms; the loft
            // and the cap on their own bodies (a building's layer, so they can be hidden from the camera)
            var body = new StaticBody3D { Name = "WindmillBody", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            root.AddChild(body);
            // what stands in the room is on the props' layer: the player bumps into it, the camera looks past it
            var furniture = new StaticBody3D { Name = "WindmillFurniture", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            root.AddChild(furniture);
            var into = body;
            void Shape(Shape3D s, Transform3D xf) => into.AddChild(new CollisionShape3D { Shape = s, Transform = xf });
            void BoxB(Vector3 at, Vector3 size, Basis basis) => Shape(new BoxShape3D { Size = size }, new Transform3D(basis, at));
            void Box(Vector3 at, Vector3 size, float yaw = 0) => BoxB(at, size, new Basis(Vector3.Up, yaw));
            void Cyl(Vector3 at, float r, float hgt) => Shape(new CylinderShape3D { Radius = r, Height = hgt }, new Transform3D(Basis.Identity, at + Vector3.Up * hgt * 0.5f));
            Cyl(new Vector3(0, -0.6f, 0), MillFootR - 0.05f, f + 0.6f);
            // a ramp over the doorstep for walking in (as at a house's door)
            // (it reaches the floor before the edge of the foot's cylinder, which would be a lip under it)
            var rampStart = new Vector3(0, Mathf.Min(ground, 0.2f), stepZ - 1.5f);
            var rampEnd = new Vector3(0, f, stepZ + 0.18f);
            var rz = (rampEnd - rampStart).Normalized();
            var ry = rz.Cross(Vector3.Right).Normalized();
            if (ry.Y < 0) ry = -ry;
            BoxB((rampStart + rampEnd) * 0.5f - ry * 0.1f, new Vector3(MillDoorW + 0.3f, 0.2f, rampStart.DistanceTo(rampEnd)), new Basis(ry.Cross(rz), ry, rz));
            const int Ring = 28;
            float rc = MillOuter(f) - 0.2f;
            for (int i = 0; i < Ring; i++)
            {
                float a = (i + 0.5f) / Ring * Mathf.Tau, da = Mathf.Tau / Ring;
                float lo = a - da / 2, hi = a + da / 2;
                if (hi > Mathf.Tau - h - 0.02f || lo < h + 0.02f)
                {
                    // the pieces at the doorway are cut back to its reveals
                    lo = Mathf.Max(lo, h); hi = Mathf.Min(hi, Mathf.Tau - h);
                    if (hi - lo < 0.02f) continue;
                    a = (lo + hi) / 2; da = hi - lo;
                }
                float len = 2 * rc * Mathf.Sin(da / 2) + 0.08f;
                Box(YDir(a) * rc + new Vector3(0, f + (MillCut - f) / 2, 0), new Vector3(len, MillCut - f, 0.45f), a);
            }
            Box(new Vector3(0, f + MillDoorH + (MillCut - f - MillDoorH) / 2, -rc), new Vector3(MillDoorW + 0.2f, MillCut - f - MillDoorH, 0.45f));
            into = furniture;
            Cyl(new Vector3(0, f, 0), 1.0f, 1.2f);                                           // the tun and its hopper
            foreach (var (sa, sr) in MillSacks) Cyl(YDir(sa) * sr + new Vector3(0, f, 0), 0.32f, 0.7f);
            Cyl(new Vector3(1.35f, f, -0.1f), 0.32f, 0.7f);
            // (the ladder is climbed from its +x side: no walking through it)
            Box(new Vector3(MillLadX(f + 1.35f), f + 1.35f, MillLadZ), new Vector3(0.1f, 2.7f, 0.62f));
            var bench = YDir(1.35f) * MillBenchR;
            Box(bench + new Vector3(0, f + 0.25f, 0), new Vector3(1.25f, 0.5f, 0.42f), 1.35f + Mathf.Pi / 2);
            Cyl(YDir(0.75f) * MillBarrelR + new Vector3(0, f, 0), 0.34f, 0.85f);                   // the barrel

            // the loft: what stands in it, its floor (with the hatch: a mesh shape), its walls
            Box(new Vector3(-0.72f, MillLoft + 0.35f, -0.15f), new Vector3(0.75f, 0.7f, 0.95f));
            foreach (var (sx, sz, _) in MillLoftSacks) Cyl(new Vector3(sx, MillLoft, sz), 0.32f, 0.7f);
            Box(new Vector3(MillCrateX, MillLoft + 0.3f, 0.1f), new Vector3(0.64f, 0.6f, 0.64f));
            Cyl(new Vector3(0, MillLoft, 0), 0.2f, 1.6f);
            millMidBody = new StaticBody3D { Name = "WindmillLoftBody", CollisionLayer = Terrain.LayerBuilding, CollisionMask = 0 };
            root.AddChild(millMidBody);
            into = millMidBody;
            var floorOnly = new MeshBuilder { Coarse = 1, Bevel = 0f };   // (walked on: alike at every graphics level)
            LoftFloor(floorOnly, MillLoft, rLoft, Palette.Wood);
            Shape(new ConcavePolygonShape3D { Data = floorOnly.Faces(), BackfaceCollision = true }, Transform3D.Identity);
            float rc2 = MillOuter(MillLoft + 0.7f) - 0.2f;
            for (int i = 0; i < Ring; i++)
            {
                float a = (i + 0.5f) / Ring * Mathf.Tau;
                Box(YDir(a) * rc2 + new Vector3(0, (MillCut + MillCut2) / 2, 0), new Vector3(2 * rc2 * Mathf.Sin(Mathf.Pi / Ring) + 0.08f, MillCut2 - MillCut, 0.45f), a);
            }
            millTopBody = new StaticBody3D { Name = "WindmillTopBody", CollisionLayer = Terrain.LayerBuilding, CollisionMask = 0 };
            root.AddChild(millTopBody);
            millTopBody.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = MillOuter(MillCut2) - 0.1f, Height = MillY1 + 0.4f - MillCut2 }, Position = new Vector3(0, (MillCut2 + MillY1 + 0.4f) / 2, 0) });

            // the ladder to the loft
            Ladders.Add(new Ladder
            {
                Owner = this, Name = "windmill", Yaw = root.Rotation.Y + Mathf.Pi / 2, TopReach = 0.5f,
                Foot = root.Transform * new Vector3(MillLadX(f) + MillLadReach, f, MillLadZ),
                Top = root.Transform * new Vector3(MillLadX(MillLoft) + MillLadReach, MillLoft, MillLadZ),
                Exit = root.Transform * new Vector3(0.25f, MillLoft, MillHatchZ0 - 0.45f),
            });

            // the bench by the left wall (World/Seats.cs)
            Seats.AddProp(this, "mill_bench", -1, root.Transform * new Transform3D(new Basis(Vector3.Up, 1.35f + Mathf.Pi / 2), bench + new Vector3(0, f, 0)));

            // the lanterns: by the door, inside it, in the loft
            AddLight(root.Transform * new Vector3(OutLampX, 2.1f, OutLampZ - 0.3f), new PropMeshes.PropLight(Vector3.Zero, new Color(1f, 0.75f, 0.45f), 1.4f, 6f));
            var lamp = YDir(-0.75f) * (MillOuter(2.3f) - MillWallT - 0.2f);
            AddLight(root.Transform * (lamp + new Vector3(0, f + 1.9f, 0)), new PropMeshes.PropLight(Vector3.Zero, new Color(1f, 0.78f, 0.5f), 1.1f, 4.5f));
            AddLight(root.Transform * (MillLoftLamp + new Vector3(0, -0.05f, 0)), new PropMeshes.PropLight(Vector3.Zero, new Color(1f, 0.78f, 0.5f), 1.0f, 4f));

            PropMeshes.InSnow = false;
            MillSails(root);
        }

        /// <summary>The sacks along the ground floor's wall, left of the ladder (yaw, distance from the middle).</summary>
        static readonly (float, float)[] MillSacks = { (2.05f, 2.55f), (2.35f, 2.55f), (2.65f, 2.55f) };
        /// <summary>The sacks in the loft (x, z, yaw).</summary>
        static readonly (float, float, float)[] MillLoftSacks = { (-1.6f, 1.35f, 0.4f), (-2.0f, 0.5f, 1.3f), (1.7f, -1.3f, 2.2f) };
        /// <summary>The crate in the loft (its x; z 0.1).</summary>
        const float MillCrateX = 1.9f;
        /// <summary>The ground floor's bench and barrel by the left wall: their distance from the middle.</summary>
        const float MillBenchR = 2.55f, MillBarrelR = 2.6f;
        /// <summary>The axle's height, the sails' hub on it.</summary>
        const float MillAxleY = MillY1 + 0.7f;
        /// <summary>The lantern outside, right of the door: its x, its z, and where its bracket meets the wall.</summary>
        const float OutLampX = MillDoorW / 2 + 0.45f, OutLampZ = -(MillR0 + 0.3f);
        static float OutLampWallZ => -Mathf.Sqrt(MillOuter(2.45f) * MillOuter(2.45f) - OutLampX * OutLampX) + 0.05f;
        /// <summary>The loft's lantern, on a bracket.</summary>
        static Vector3 MillLoftLamp => YDir(-0.9f) * (MillOuter(MillLoft + 1.8f) - MillWallT - 0.2f) + new Vector3(0, MillLoft + 1.75f, 0);

        /// <summary>A round floor at height y with the hatch cut out: strips across z, each split where the hatch is.</summary>
        static void LoftFloor(MeshBuilder b, float y, float r, Color col)
        {
            const float step = 0.15f;
            float W(float z) => Mathf.Sqrt(Mathf.Max(0f, r * r - z * z));
            for (float z = -r; z < r - 1e-4f;)
            {
                float za = z, zb = Mathf.Min(r, z + step);
                if (za < MillHatchZ0 && MillHatchZ0 < zb) zb = MillHatchZ0;
                float wa = W(za), wb = W(zb);
                void Strip(float xa0, float xa1, float xb0, float xb1) =>
                    b.Quad(new Vector3(xa0, y, za), new Vector3(xa1, y, za), new Vector3(xb1, y, zb), new Vector3(xb0, y, zb), col, Vector3.Up);
                if (za >= MillHatchZ0 - 1e-4f)
                {
                    Strip(-wa, MillHatchX0, -wb, MillHatchX0);
                    if (wa > MillHatchX1 || wb > MillHatchX1) Strip(MillHatchX1, Mathf.Max(wa, MillHatchX1), MillHatchX1, Mathf.Max(wb, MillHatchX1));
                }
                else Strip(-wa, wa, -wb, wb);
                z = zb;
            }
        }

        /// <summary>The sails, turning on the axle.</summary>
        void MillSails(Node3D root)
        {
            // (the shaft rises a little toward its sails, as a mill's does: their tips pass clear of the stage)
            var axle = new Node3D { Name = "Axle", Position = new Vector3(0, MillAxleY + 0.06f, -(MillR1 + 0.95f)), RotationDegrees = new Vector3(7f, 0, 0) };
            root.AddChild(axle);
            sails = new Node3D { Name = "Sails" };
            axle.AddChild(sails);
            var sb = new MeshBuilder();
            MillSailsLook(sb);
            sails.AddChild(sb.ToInstance("SailsMesh"));
        }

        /// <summary>Is this point in the windmill: within its walls (grown by margin), from under its floor up to the cap?
        /// (The dogs stay out and wait at the door.)</summary>
        public bool InWindmill(Vector3 p, float margin = 0f)
        {
            if (mill == null) return false;
            var lp = mill.ToLocal(p);
            return lp.Y > MillFloor - 0.6f && lp.Y < MillY1 && new Vector2(lp.X, lp.Z).Length() < MillOuter(MillFloor) - MillWallT + margin;
        }

        /// <summary>Every frame: the sails and the shaft turn, the door swings open for anyone close, and what is above the
        /// player's floor (and the sails) hides while they are inside.</summary>
        void TickWindmill(float dt)
        {
            if (mill == null) return;
            sails.Rotation = new Vector3(0, 0, time * MillSpin);
            millShaft.Rotation = new Vector3(0, time * MillSpin * 1.6f, 0);
            var player = world.Player;
            if (player == null) return;
            var lp = mill.ToLocal(player.GlobalPosition);
            int view = 0;
            if (world.Mode == GameMode.Play && player.Riding == null && new Vector2(lp.X, lp.Z).Length() < MillOuter(MillFloor) - MillWallT)
                view = lp.Y > MillFloor - 0.4f && lp.Y < MillCut - 0.6f ? 1 : lp.Y >= MillCut - 0.6f && lp.Y < MillCut2 ? 2 : 0;
            if (view != millView)
            {
                millView = view;
                millMid.Visible = view != 1; millShaftMid.Visible = view != 1;
                millTop.Visible = view == 0; sails.Visible = view == 0;
                millMidBody.CollisionLayer = view == 1 ? Terrain.LayerHidden : Terrain.LayerBuilding;
                millTopBody.CollisionLayer = view == 0 ? Terrain.LayerBuilding : Terrain.LayerHidden;
            }
            if (DoorOpeners.Unseen) return;
            bool near = lp.DistanceTo(millDoorAt) < 2.2f;
            if (!near)
            {
                var at = mill.ToGlobal(millDoorAt);
                foreach (var o in DoorOpeners.Now()) near |= o.DistanceTo(at) < 2f;
            }
            float target = near ? 1.65f : 0f;
            if (millDoorAngle == target) return;   // (at rest)
            millDoorAngle = Mathf.Lerp(millDoorAngle, target, 1f - Mathf.Exp(-dt * 6f));
            if (Mathf.Abs(millDoorAngle - target) < 0.0005f) millDoorAngle = target;
            millDoor.Rotation = new Vector3(0, millDoorAngle, 0);
        }
    }
}
