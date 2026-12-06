// The cable car's meshes (sketched in tools/blender_sketch/cablecar.py, which this mirrors part for part): the wooden
// cabin with its bench, lantern and shingled roof, the carriage it hangs from, the timber towers, and the stations (a
// timbered hall over a middle platform between the cabins' bays, a bullwheel lying under the roof at the back, the
// ropes leaving by the open mouth at -Z; the valley's on a stone plinth with steps down from its door, the summit's on
// stilts over the drop). Game metres, y up, -Z forward.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.CableCar
{
    public static class CableCarMeshes
    {
        const float Gauge = CableLine.Gauge, Hang = CableLine.Hang;
        public const float CabW = 2.2f, CabL = 2.8f, CabH = 2.3f;
        public static readonly Color Paint = Palette.Hex("#3b8f8a");
        static readonly Color RoofCol = Palette.Hex("#d9553f"), Shingle = Palette.Hex("#d9553f").Darkened(0.12f);
        public const float HallHalfW = CableLine.HallHalfW, HallHalfL = CableLine.HallHalfL, Eaves = 6.2f, Ridge = 8.4f;
        /// <summary>The bullwheel's middle (station local z, toward the door); its radius is Gauge / 2.</summary>
        public const float WheelZ = 3f;
        /// <summary>The cabin's bench: its seat's height, how far its middle stands from the cabin's middle (on the side
        /// away from the door), where a sitter's hips go and how far the seat runs in front of them.</summary>
        public const float BenchY = 0.46f, BenchX = 0.82f, HipX = 0.92f, BenchReach = 0.33f;
        public static readonly float[] BenchZ = { -0.7f, 0f, 0.7f };
        /// <summary>The bell on a platform (station local).</summary>
        public static readonly Vector3 Bell = new(1.25f, 0f, HallHalfL - 1.05f);

        static void Roof(MeshBuilder b, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Color col, bool up = true)
        {
            var n = (c - a).Cross(e - a).Normalized();
            if (up ? n.Y < 0f : n.Y > 0f) n = -n;
            b.Quad(a, c, d, e, col, n);
        }

        // ------------------------------------------------------------------ the cabin

        /// <summary>A cabin about its floor's middle, its door on the side door (-1: -x, 1: +x); the hanger rises from its
        /// roof to Hang, bent out round the rope on the side away from the door. The carriage is apart (Carriage).</summary>
        public static void Cabin(MeshBuilder b, int door)
        {
            float hw = CabW / 2, hl = CabL / 2;
            Color dk = Palette.WoodDark;
            b.Box(new Vector3(0, -0.08f, 0), new Vector3(CabW + 0.1f, 0.16f, CabL + 0.1f), dk);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.Box(new Vector3(sx * (hw - 0.06f), CabH / 2, sz * (hl - 0.06f)), new Vector3(0.12f, CabH, 0.12f), dk);
            const float sill = 1.0f;
            for (int sz = -1; sz <= 1; sz += 2)
            {
                b.Box(new Vector3(0, sill / 2, sz * (hl - 0.05f)), new Vector3(CabW - 0.1f, sill, 0.08f), Paint);
                b.Box(new Vector3(0, sill + 0.03f, sz * (hl - 0.05f)), new Vector3(CabW - 0.05f, 0.08f, 0.14f), dk);
                b.Box(new Vector3(0, (sill + CabH) / 2, sz * (hl - 0.05f)), new Vector3(0.07f, CabH - sill, 0.07f), dk);
                b.Box(new Vector3(0, 0.55f, sz * hl), new Vector3(CabW - 0.1f, 0.12f, 0.04f), Palette.WoodLight);
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                if (sx == door)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        b.Box(new Vector3(sx * (hw - 0.05f), sill / 2, sz * (hl * 0.62f + 0.03f)), new Vector3(0.08f, sill, hl * 0.72f), Paint);
                        b.Box(new Vector3(sx * (hw - 0.05f), sill + 0.03f, sz * (hl * 0.62f + 0.03f)), new Vector3(0.14f, 0.08f, hl * 0.76f), dk);
                    }
                    b.Box(new Vector3(sx * (hw - 0.05f), CabH - 0.35f, 0), new Vector3(0.1f, 0.1f, hl * 0.62f), dk);
                }
                else
                {
                    b.Box(new Vector3(sx * (hw - 0.05f), sill / 2, 0), new Vector3(0.08f, sill, CabL - 0.1f), Paint);
                    b.Box(new Vector3(sx * (hw - 0.05f), sill + 0.03f, 0), new Vector3(0.14f, 0.08f, CabL - 0.05f), dk);
                    b.Box(new Vector3(sx * (hw - 0.05f), (sill + CabH) / 2, 0), new Vector3(0.07f, CabH - sill, 0.07f), dk);
                }
                b.Box(new Vector3(sx * hw, CabH - 0.06f, 0), new Vector3(0.14f, 0.12f, CabL + 0.04f), dk);
            }
            for (int sz = -1; sz <= 1; sz += 2) b.Box(new Vector3(0, CabH - 0.06f, sz * hl), new Vector3(CabW + 0.04f, 0.12f, 0.14f), dk);
            // the bench along the wall without the door
            b.Box(new Vector3(-door * BenchX, BenchY - 0.04f, 0), new Vector3(0.46f, 0.08f, CabL - 0.5f), Palette.WoodLight);
            b.Box(new Vector3(-door * BenchX, (BenchY - 0.08f) / 2, 0), new Vector3(0.3f, BenchY - 0.08f, 0.12f), dk);
            // the roof: a gable along z, shingled, a ridge beam
            const float ov = 0.28f, rise = 0.55f, y0 = CabH;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Roof(b, new Vector3(sx * (hw + ov), y0 - 0.12f, -hl - ov), new Vector3(0, y0 + rise, -hl - ov), new Vector3(0, y0 + rise, hl + ov), new Vector3(sx * (hw + ov), y0 - 0.12f, hl + ov), RoofCol);
                Roof(b, new Vector3(sx * (hw + ov), y0 - 0.2f, -hl - ov), new Vector3(sx * (hw + ov), y0 - 0.2f, hl + ov), new Vector3(0, y0 + rise - 0.08f, hl + ov), new Vector3(0, y0 + rise - 0.08f, -hl - ov), Shingle, false);
                for (int k = 0; k < 3; k++)
                {
                    float t = (k + 0.5f) / 3.4f;
                    b.Box(new Vector3(sx * (hw + ov) * (1 - t), y0 - 0.12f + (rise + 0.12f) * t + 0.02f, 0), new Vector3(0.06f, 0.05f, CabL + 2 * ov), Shingle);
                }
            }
            for (int sz = -1; sz <= 1; sz += 2)
                b.Triangle(new Vector3(-hw, y0, sz * hl), new Vector3(hw, y0, sz * hl), new Vector3(0, y0 + rise - 0.05f, sz * hl), Palette.WoodLight, new Vector3(0, 0, sz));
            b.Box(new Vector3(0, y0 + rise + 0.03f, 0), new Vector3(0.14f, 0.12f, CabL + 2 * ov + 0.1f), dk);
            // a lantern under the eaves at the front
            b.Box(new Vector3(0, y0 - 0.18f, -hl - 0.16f), new Vector3(0.22f, 0.05f, 0.22f), Palette.Iron);
            b.Use(Mat.NightGlow);
            b.Box(new Vector3(0, y0 - 0.32f, -hl - 0.16f), new Vector3(0.16f, 0.22f, 0.16f), Palette.Glass);
            b.Use(Mat.Toon);
            // the hanger
            float o = -door * 0.42f, top = Hang;
            b.Box(new Vector3(0, y0 + rise + 0.14f, 0), new Vector3(0.5f, 0.12f, 0.5f), Palette.Iron);
            b.Beam(new Vector3(0, y0 + rise + 0.1f, 0), new Vector3(0, top - 0.6f, 0), 0.12f, 0.12f, Palette.Iron);
            b.Beam(new Vector3(0, top - 0.6f, 0), new Vector3(o, top - 0.32f, 0), 0.1f, 0.1f, Palette.Iron);
            b.Beam(new Vector3(o, top - 0.32f, 0), new Vector3(o, top + 0.5f, 0), 0.1f, 0.1f, Palette.Iron);
            b.Beam(new Vector3(o, top + 0.5f, 0), new Vector3(0, top + 0.5f, 0), 0.1f, 0.1f, Palette.Iron);
        }

        /// <summary>The carriage on the rope (y = 0 is the rope): a beam along z over two grooved wheels riding on it.</summary>
        public static void Carriage(MeshBuilder b)
        {
            var di = Palette.Hex("#3e4049");
            b.Box(new Vector3(0, 0.5f, 0), new Vector3(0.18f, 0.16f, 1.5f), di);
            for (int sz = -1; sz <= 1; sz += 2)
            {
                b.Cylinder(new Vector3(-0.08f, 0.22f, sz * 0.5f), new Vector3(0.08f, 0.22f, sz * 0.5f), 0.2f, 0.2f, Palette.Iron, 10);
                b.Box(new Vector3(0, 0.36f, sz * 0.5f), new Vector3(0.24f, 0.28f, 0.1f), di);
            }
        }

        // ------------------------------------------------------------------ a tower

        /// <summary>A timber tower about the ground at its middle, its crossarm across x carrying the ropes at height h;
        /// each leg reaches down to the ground under it (ground(x, z): the height there less the middle's).</summary>
        public static void Tower(MeshBuilder b, float h, Func<float, float, float> ground)
        {
            float fx = CableLine.TowerSpread(h), fz = CableLine.TowerSpreadAlong(h);
            const float tx = 0.55f, tz = 0.45f;
            Color leg = Palette.WoodDark, brace = Palette.Wood;
            float top = h - 0.45f;
            Vector3 At(int sx, int sz, float y)
            {
                float t = y / top;
                return new Vector3(sx * (fx + (tx - fx) * t), y, sz * (fz + (tz - fz) * t));
            }
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float g = ground(sx * fx, sz * fz);
                    // (a leg on lower ground than the middle runs on down; on higher ground it starts higher)
                    var foot = At(sx, sz, 0) + new Vector3(0, g, 0);
                    b.Beam(foot - new Vector3(0, 0.3f, 0), At(sx, sz, top), 0.26f, 0.26f, leg);
                    b.Box(new Vector3(foot.X, g + 0.2f, foot.Z), new Vector3(0.6f, 0.55f, 0.6f), Palette.StoneDark);
                }
            var ys = new System.Collections.Generic.List<float>();
            for (float y = 3.2f; y < top - 1f; y += 3.5f) ys.Add(y);
            ys.Add(top);
            float prev = float.NaN;
            foreach (float y in ys)
            {
                b.Beam(At(-1, -1, y), At(1, -1, y), 0.14f, 0.14f, brace);
                b.Beam(At(-1, 1, y), At(1, 1, y), 0.14f, 0.14f, brace);
                b.Beam(At(-1, -1, y), At(-1, 1, y), 0.14f, 0.14f, brace);
                b.Beam(At(1, -1, y), At(1, 1, y), 0.14f, 0.14f, brace);
                if (!float.IsNaN(prev))
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        b.Beam(At(-1, sz, prev), At(1, sz, y), 0.1f, 0.1f, brace);
                        b.Beam(At(1, sz, prev), At(-1, sz, y), 0.1f, 0.1f, brace);
                    }
                prev = y;
            }
            // the crossarm, its struts, a saddle under each rope, a little shingled cap over the middle
            float arm = Gauge / 2 + 0.25f;
            b.Box(new Vector3(0, top + 0.12f, 0), new Vector3(2 * arm, 0.3f, 0.36f), leg);
            var di = Palette.Hex("#3e4049");
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var low = At(sx, -1, top - 2.2f); low.Z = 0;
                b.Beam(low, new Vector3(sx * (Gauge / 2 - 0.4f), top, 0), 0.14f, 0.14f, brace);
                float cx = sx * Gauge / 2;
                b.Box(new Vector3(cx, top + 0.36f, 0), new Vector3(0.34f, 0.18f, 1.3f), di);
                for (int sz = -1; sz <= 1; sz += 2) b.Box(new Vector3(cx, h - 0.05f, sz * 0.62f), new Vector3(0.28f, 0.16f, 0.08f), Palette.Iron);
            }
            b.Box(new Vector3(0, top + 0.45f, 0), new Vector3(0.9f, 0.4f, 0.7f), leg.Darkened(0.1f));
            for (int sx = -1; sx <= 1; sx += 2)
                Roof(b, new Vector3(sx * 0.65f, top + 0.62f, -0.5f), new Vector3(0, top + 1f, -0.5f), new Vector3(0, top + 1f, 0.5f), new Vector3(sx * 0.65f, top + 0.62f, 0.5f), RoofCol);
        }

        // ------------------------------------------------------------------ a station

        /// <summary>A station about its platform's middle (y = 0), its mouth at -Z, its door at +Z. The valley's stands on a
        /// stone plinth down to the ground (steps from its door), the summit's on stilts (ground(x, z): the ground's height
        /// under a point, less the platform's).</summary>
        public static void Station(MeshBuilder b, bool summit, Func<float, float, float> ground)
        {
            float hw = HallHalfW, hl = HallHalfL;
            Color dk = Palette.WoodDark, wood = Palette.Wood, lt = Palette.WoodLight, plaster = Palette.Plaster;
            b.Box(new Vector3(0, -0.15f, 0), new Vector3(3.5f, 0.3f, 2 * hl), lt);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.Box(new Vector3(sx * 1.78f, -0.12f, 0), new Vector3(0.12f, 0.3f, 2 * hl), Palette.Stone);
                b.Box(new Vector3(sx * (Gauge / 2), -0.62f, 0), new Vector3(2.6f, 0.2f, 2 * hl), wood.Darkened(0.2f));
                b.Box(new Vector3(sx * (hw - 0.4f), -0.15f, 0), new Vector3(0.8f, 0.3f, 2 * hl), lt);
            }
            for (int z = -(int)hl; z <= (int)hl; z++) b.Box(new Vector3(0, 0.005f, z * 0.98f), new Vector3(3.4f, 0.01f, 0.04f), lt.Darkened(0.15f));
            if (summit)
            {
                // stilts down to the rock, braced where they are long
                foreach (float sx in new[] { -1f, -0.35f, 0.35f, 1f })
                    foreach (float sz in new[] { -1f, -0.33f, 0.33f, 1f })
                    {
                        float x = sx * (hw - 0.2f), z = sz * (hl - 0.2f), g = ground(x, z);
                        if (g > -0.6f) continue;
                        b.Beam(new Vector3(x, g - 0.3f, z), new Vector3(x, -0.3f, z), 0.3f, 0.3f, dk);
                        b.Box(new Vector3(x, g + 0.15f, z), new Vector3(0.65f, 0.5f, 0.65f), Palette.StoneDark);
                        if (g < -3f)
                        {
                            float bx = MathF.Abs(sx) < 1f ? x - sx * 1.6f : x, bz = z - 1.6f * (sz < 0 ? 1f : -1f);
                            b.Beam(new Vector3(x, MathF.Max(g, -9f) + 0.8f, z), new Vector3(bx, -0.5f, bz), 0.14f, 0.14f, wood);
                        }
                    }
                b.Box(new Vector3(0, -0.45f, 0), new Vector3(2 * hw, 0.2f, 2 * hl), dk);
                // a ramp of planks from the door down onto the summit
                float gd = MathF.Min(-0.05f, ground(0, hl + RampRun));
                b.Beam(new Vector3(0, -0.06f, hl), new Vector3(0, gd - 0.02f, hl + RampRun), 2.6f, 0.12f, lt.Darkened(0.08f));
            }
            else
            {
                // the plinth down to the lowest ground under it, and steps from the door down to the ground there
                float lo = 0f;
                foreach (float sx in new[] { -1f, 0f, 1f })
                    foreach (float sz in new[] { -1f, 0f, 1f }) lo = MathF.Min(lo, ground(sx * hw, sz * hl));
                float depth = -lo + 0.6f;
                b.Box(new Vector3(0, -0.3f - depth / 2, 0), new Vector3(2 * hw + 0.3f, depth, 2 * hl + 0.3f), Palette.Stone);
                b.Box(new Vector3(0, -0.32f, 0), new Vector3(2 * hw + 0.5f, 0.16f, 2 * hl + 0.5f), Palette.StoneDark);
                int n = Steps(ground);
                for (int k = 0; k < n; k++)
                {
                    float top = -0.3f - k * StepRise, foot = ground(0, hl + 0.25f + (k + 0.5f) * StepRun) - 0.3f;
                    b.Box(new Vector3(0, (top + foot) / 2, hl + 0.25f + (k + 0.5f) * StepRun), new Vector3(2.6f, top - foot, StepRun), k % 2 != 0 ? Palette.StoneDark : Palette.Stone);
                }
            }
            // the frame
            for (int sx = -1; sx <= 1; sx += 2)
            {
                foreach (float z in new[] { -hl, -hl / 3, hl / 3, hl })
                    b.Box(new Vector3(sx * hw, Eaves / 2, z), new Vector3(0.32f, Eaves, 0.32f), dk);
                b.Box(new Vector3(sx * hw, Eaves, 0), new Vector3(0.36f, 0.34f, 2 * hl + 0.36f), dk);
                foreach (var (z0, z1) in new[] { (-hl, -hl / 3), (-hl / 3, hl / 3), (hl / 3, hl) })
                {
                    b.Beam(new Vector3(sx * hw, Eaves - 1.4f, z0), new Vector3(sx * hw, Eaves - 0.2f, z0 + 1.1f), 0.16f, 0.16f, wood);
                    b.Beam(new Vector3(sx * hw, Eaves - 1.4f, z1), new Vector3(sx * hw, Eaves - 0.2f, z1 - 1.1f), 0.16f, 0.16f, wood);
                }
                b.Box(new Vector3(sx * (hw + 0.05f), 0.6f, 0), new Vector3(0.1f, 1.2f, 2 * hl), wood);
                b.Box(new Vector3(sx * (hw + 0.05f), 1.22f, 0), new Vector3(0.18f, 0.1f, 2 * hl + 0.2f), dk);
            }
            foreach (float z in new[] { -hl, hl }) b.Box(new Vector3(0, Eaves, z), new Vector3(2 * hw, 0.3f, 0.3f), dk);
            // the back wall, plastered and timbered, the door in its middle, the name board over it (its lettering is a
            // Label3D, CableCarFeature), lanterns by the door
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.Box(new Vector3(sx * (hw + 1.4f) / 2, Eaves / 2, hl + 0.05f), new Vector3(hw - 1.4f, Eaves, 0.12f), plaster);
                b.Box(new Vector3(sx * 1.4f, 1.4f, hl + 0.12f), new Vector3(0.22f, 2.8f, 0.22f), dk);
                b.Box(new Vector3(sx * (hw + 1.4f) / 2, Eaves * 0.45f, hl + 0.14f), new Vector3(hw - 1.4f, 0.18f, 0.1f), dk);
                b.Beam(new Vector3(sx * 1.5f, 0.2f, hl + 0.14f), new Vector3(sx * (hw - 0.2f), Eaves * 0.45f, hl + 0.14f), 0.16f, 0.1f, dk);
                b.Beam(new Vector3(sx * 1.5f, Eaves - 0.2f, hl + 0.14f), new Vector3(sx * (hw - 0.2f), Eaves * 0.45f, hl + 0.14f), 0.16f, 0.1f, dk);
            }
            b.Box(new Vector3(0, (2.9f + Eaves) / 2, hl + 0.05f), new Vector3(2.8f, Eaves - 2.9f, 0.12f), plaster);
            b.Box(new Vector3(0, 2.9f, hl + 0.12f), new Vector3(3f, 0.2f, 0.22f), dk);
            b.Box(new Vector3(0, 3.55f, hl + 0.2f), new Vector3(3.4f, 0.7f, 0.1f), lt);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.Box(new Vector3(sx * 1.9f, 2.68f, hl + 0.32f), new Vector3(0.26f, 0.06f, 0.26f), Palette.Iron);
                b.Use(Mat.NightGlow);
                b.Box(new Vector3(sx * 1.9f, 2.5f, hl + 0.32f), new Vector3(0.18f, 0.28f, 0.18f), Palette.Glass);
                b.Use(Mat.Toon);
            }
            // the roof, standing out over both ends
            const float ov = 0.7f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var a = new Vector3(sx * (hw + ov), Eaves - 0.3f, -hl - ov); var c = new Vector3(0, Ridge, -hl - ov);
                var d = new Vector3(0, Ridge, hl + ov); var e = new Vector3(sx * (hw + ov), Eaves - 0.3f, hl + ov);
                Roof(b, a, c, d, e, RoofCol);
                var dn = new Vector3(0, 0.12f, 0);
                Roof(b, a - dn, e - dn, d - dn, c - dn, Shingle, false);
                for (int k = 0; k < 5; k++)
                {
                    float t = (k + 0.5f) / 5.6f;
                    b.Box(new Vector3(sx * (hw + ov) * (1 - t), Eaves - 0.3f + (Ridge - Eaves + 0.3f) * t + 0.03f, 0), new Vector3(0.08f, 0.07f, 2 * (hl + ov)), Shingle);
                }
            }
            b.Box(new Vector3(0, Ridge + 0.06f, 0), new Vector3(0.3f, 0.24f, 2 * (hl + ov) + 0.2f), dk);
            b.Triangle(new Vector3(-hw, Eaves, hl + 0.02f), new Vector3(hw, Eaves, hl + 0.02f), new Vector3(0, Ridge - 0.1f, hl + 0.02f), plaster, Vector3.Back);
            // the bullwheel lying under the roof at the back, on a post from the platform
            float wy = Hang;
            var di = Palette.Hex("#3e4049");
            b.Box(new Vector3(0, wy / 2, WheelZ), new Vector3(0.45f, wy, 0.45f), dk);
            var rim = new Vector3[25];
            for (int k = 0; k <= 24; k++) rim[k] = new Vector3(MathF.Cos(MathF.Tau * k / 24) * Gauge / 2, wy, WheelZ + MathF.Sin(MathF.Tau * k / 24) * Gauge / 2);
            b.Tube(rim, 0.16f, di, 6, false);
            for (int k = 0; k < 8; k++)
            {
                float a = MathF.Tau * k / 8;
                b.Beam(new Vector3(0, wy, WheelZ), new Vector3(MathF.Cos(a) * Gauge / 2, wy, WheelZ + MathF.Sin(a) * Gauge / 2), 0.12f, 0.1f, wood);
            }
            b.Cylinder(new Vector3(0, wy - 0.25f, WheelZ), new Vector3(0, wy + 0.25f, WheelZ), 0.45f, 0.45f, Palette.Iron, 10);
            b.Beam(new Vector3(0, wy + 0.2f, WheelZ), new Vector3(0, Eaves, WheelZ), 0.3f, 0.3f, dk);
            b.Box(new Vector3(0, Eaves + 0.1f, WheelZ), new Vector3(2 * hw, 0.3f, 0.3f), dk);
            // the railing across the platform's end at the mouth, and the bell
            b.Box(new Vector3(0, 0.95f, -hl + 0.1f), new Vector3(3.3f, 0.08f, 0.08f), dk);
            foreach (float sx in new[] { -1f, 0f, 1f }) b.Box(new Vector3(sx * 1.55f, 0.5f, -hl + 0.1f), new Vector3(0.1f, 1f, 0.1f), dk);
            b.Box(new Vector3(Bell.X, 1.2f, Bell.Z + 0.45f), new Vector3(0.12f, 2.4f, 0.12f), dk);
            b.Box(new Vector3(Bell.X, 2.35f, Bell.Z + 0.2f), new Vector3(0.08f, 0.08f, 0.6f), dk);
            b.Cylinder(new Vector3(Bell.X, 2.25f, Bell.Z), new Vector3(Bell.X, 1.95f, Bell.Z), 0.08f, 0.17f, Palette.Gold, 10);
        }

        /// <summary>The valley station's steps down from its door: how high and deep each is, and how many it takes.</summary>
        public const float StepRise = 0.3f, StepRun = 0.6f;
        /// <summary>How far the summit station's ramp runs out from its door.</summary>
        public const float RampRun = 1.6f;
        public static int Steps(Func<float, float, float> ground)
        {
            int n = 0;
            while (n < 12 && -0.3f - n * StepRise > ground(0, HallHalfL + 0.25f + (n + 0.5f) * StepRun) + 0.05f) n++;
            return n;
        }
    }
}
