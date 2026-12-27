// What stands where at Emberhold, the dwarves' castle (its site and the rock round it: World/WorldLayout.Hold.cs; its
// meshes: HoldMeshes*.cs): the footprints of the king and his throne, the walls, towers and halls of its wings, the causeway
// with its wardens, the lantern posts and the flagstones of the way up, all in the hold's own frame (DwarfHold: x across, z
// into the mountain, heights over the court). Engine-free, from the seed and the generated ground. Everything else that puts
// something down asks Keeps (or DwarfHold.Near), climbing asks Built.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Dwarves.Model
{
    /// <summary>A square tower: its middle, half its width at its foot, the lowest ground under it (less a little), the level it
    /// rises from and its last battlements' height, its tiers.</summary>
    public readonly record struct HoldKeep(float X, float Z, float Half, float Foot, float Base, float Top, int Tiers);

    /// <summary>A wall of a wing's terrace: from one end of its face to the other (it looks to the right hand of whoever goes
    /// that way), the lowest ground before it (less a little), the terrace's level.</summary>
    public readonly record struct HoldWall(float X0, float Z0, float X1, float Z1, float Foot, float Y);

    /// <summary>A hall on a terrace: its middle, half its length and depth, the terrace's level, its walls' height, its roof's.</summary>
    public readonly record struct HoldHall(float X, float Z, float HalfL, float HalfD, float Y, float Wall, float Roof);

    /// <summary>A stone warden on his pier at the causeway: where he stands, the ground under his pier (less a little).</summary>
    public readonly record struct HoldWarden(float X, float Y, float Z, float Foot);

    /// <summary>A flagstone of the way up, and the heights of its corners (the near two first).</summary>
    public readonly record struct HoldSlab(float X, float Z, float HalfW, float HalfD, float H00, float H10, float H01, float H11);

    public sealed class HoldPlan
    {
        /// <summary>The causeway: its ends, half its width with its parapets, how high they stand over it, its bays.</summary>
        public const float CauseFrom = -29.4f, CauseTo = -78f, CauseHalf = 8.9f, Parapet = 1.25f;
        public const int CauseBays = 5;
        /// <summary>The wardens: how far out they stand, and where along it.</summary>
        public const float WardenX = 10.9f;
        static readonly float[] WardenZ = { -40f, -55f, -70f };
        /// <summary>The way up to the causeway: half its width between the lantern posts, and how far out it begins.</summary>
        public const float WayHalf = 6.4f, WayOut = 92f;

        /// <summary>The throne: half its back's width, its front and its back; its pillars' middles and half their width; its
        /// arms' faces (inner, outer), and the bastions at their ends (inner, outer, front, back).</summary>
        public const float BackHalf = 38f, BackFront = 0f, BackBack = 30f, PillarX = 44f, PillarZ = 18f, PillarHalf = 8.2f;
        public const float ArmIn = 20.5f, ArmOut = 37f, EndIn = 17f, EndOut = 40f, EndFront = -41f, EndBack = -21f;
        /// <summary>The highest of it: the beacon on the keep of his crown.</summary>
        public const float Height = 142f;

        public DwarfHold Hold;
        public readonly List<HoldKeep> Bastions = new();
        public readonly List<HoldWall> Walls = new();
        public readonly List<HoldHall> Halls = new();
        public readonly List<HoldWarden> Wardens = new();
        public readonly List<(float X, float Y, float Z)> Posts = new();
        public readonly List<HoldSlab> Slabs = new();
        /// <summary>The lowest ground under the arms of the throne, less a little (the one on the right, x below 0, first).</summary>
        public readonly float[] ArmFoot = new float[2];
        /// <summary>The basins in the gorge that the forges' metal runs into: their middles before the bastions, their radius, the
        /// ground they stand on (the highest of it; the right one first).</summary>
        public const float BasinX = DwarfHold.PitX, BasinZ = DwarfHold.PitZ, BasinR = 5f;
        public readonly float[] BasinY = new float[2];
        /// <summary>The lowest ground under the basins, less a little.</summary>
        public readonly float[] BasinFoot = new float[2];
        /// <summary>The ground at the causeway's foot, and where its ramp runs out into it.</summary>
        public float CauseEnd, RampEnd;
        /// <summary>How far that ramp runs out before the causeway.</summary>
        public float Ramp;
        /// <summary>Does a forge's metal run out into its basin? (Not where the mountain stands too high there: a hold near what
        /// the seed laid out digs less.)</summary>
        public bool Pours(int i) => BasinY[i] < -9.5f;
        readonly float[] cause = new float[2 * (CauseBays + 1)];

        /// <summary>The ground before the causeway's side wall at the k-th end of its bays, less a little.</summary>
        public float CauseFoot(int side, int k) => cause[(side < 0 ? 0 : CauseBays + 1) + k];

        /// <summary>The causeway's height over the court: an even way from the court's edge down to the ground at its foot (which is
        /// not the way up's own height where something laid out lies near: DwarfHold.Shape).</summary>
        public float Way(float z) => z < CauseTo ? CauseEnd + (RampEnd - CauseEnd) * Math.Clamp((CauseTo - z) / Ramp, 0f, 1f) : CauseEnd * Math.Clamp((CauseFrom - 0.5f - z) / (CauseFrom - 0.5f - CauseTo), 0f, 1f);

        static HoldPlan cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The plan for this world (null: it has no hold).</summary>
        public static HoldPlan Get(Heightfield hf)
        {
            if (WorldLayout.Hold == null) return null;
            if (cached == null || cached.Hold != WorldLayout.Hold || cachedFor != (WorldLayout.Seed, hf)) { cached = Make(hf); cachedFor = (WorldLayout.Seed, hf); }
            return cached;
        }

        /// <summary>The plan made last, while its hold is the world's.</summary>
        public static HoldPlan Current => cached != null && cached.Hold == WorldLayout.Hold ? cached : null;

        static HoldPlan Make(Heightfield hf)
        {
            var h = WorldLayout.Hold;
            var plan = new HoldPlan { Hold = h };
            float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z) - h.Ground; }
            // (the lowest ground in a rectangle)
            float Low(float x0, float x1, float z0, float z1)
            {
                float lo = float.MaxValue;
                int nx = Math.Max(1, (int)MathF.Ceiling((x1 - x0) / 1.5f)), nz = Math.Max(1, (int)MathF.Ceiling((z1 - z0) / 1.5f));
                for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) lo = MathF.Min(lo, G(x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz));
                return lo;
            }
            plan.CauseEnd = float.MinValue;
            for (int i = -8; i <= 8; i++) plan.CauseEnd = MathF.Max(plan.CauseEnd, G(i * 0.92f, CauseTo));
            // (a longer ramp where the ground falls away under it)
            for (plan.Ramp = 4.2f; ; plan.Ramp += 1.4f)
            {
                plan.RampEnd = float.MaxValue;
                for (int i = -6; i <= 6; i++) plan.RampEnd = MathF.Min(plan.RampEnd, G(i * 0.92f, CauseTo - plan.Ramp) - 0.25f);
                if (plan.CauseEnd - plan.RampEnd < 0.7f * plan.Ramp || plan.Ramp > 12f) break;
            }
            for (int i = 0; i < 2; i++) plan.ArmFoot[i] = MathF.Min(i == 0 ? Low(-EndOut - 1f, -EndIn, EndFront - 1.5f, 12f) : Low(EndIn, EndOut + 1f, EndFront - 1.5f, 12f), -4f) - 1f;
            for (int i = 0; i < 2; i++)
            {
                float y = float.MinValue, foot = float.MaxValue;
                for (int k = 0; k < 16; k++)
                {
                    float c = MathF.Cos(MathF.Tau * k / 16f), d = MathF.Sin(MathF.Tau * k / 16f), x = i == 0 ? -BasinX : BasinX;
                    y = MathF.Max(y, G(x + c * BasinR, BasinZ + d * BasinR));
                    foot = MathF.Min(foot, G(x + c * (BasinR + 2f), BasinZ + d * (BasinR + 2f)));
                }
                plan.BasinY[i] = y; plan.BasinFoot[i] = MathF.Min(foot, y - 3f) - 1f;
            }
            foreach (var w in DwarfHold.Wards)
            {
                // the terrace's front, and its outer side as long as the ground falls away there; a tower on the corner between
                // them, a hall behind
                int s = w.X0 < 0f ? -1 : 1;
                float inner = s < 0 ? w.X1 : w.X0, outer = s < 0 ? w.X0 : w.X1, side = 0f;
                float front = Low(w.X0, w.X1, w.Z0 - 2.6f, w.Z0 - 0.2f), beside = float.MaxValue;
                for (float z = w.Z0; z < w.Z1; z += 1.5f)
                {
                    float g = Low(MathF.Min(outer + s * 0.2f, outer + s * 2.4f), MathF.Max(outer + s * 0.2f, outer + s * 2.4f), z, z + 0.1f);
                    if (g > w.Y - 2f) break;
                    side = z + 1.5f - w.Z0; beside = MathF.Min(beside, g);
                }
                front = MathF.Min(front, w.Y - 3f) - 1f;
                plan.Walls.Add(s < 0 ? new HoldWall(outer, w.Z0, inner, w.Z0, front, w.Y) : new HoldWall(inner, w.Z0, outer, w.Z0, front, w.Y));
                if (side > 4f)
                {
                    beside -= 1f;
                    plan.Walls.Add(s < 0 ? new HoldWall(outer, w.Z0 + side, outer, w.Z0, beside, w.Y) : new HoldWall(outer, w.Z0, outer, w.Z0 + side, beside, w.Y));
                }
                const float half = 6f;
                float kx = outer - s * 3.5f, kz = w.Z0 + 3.5f;
                plan.Bastions.Add(new HoldKeep(kx, kz, half, Low(kx - half - 0.6f, kx + half + 0.6f, kz - half - 0.6f, kz + half + 0.6f) - 1f, w.Y, w.Y + (s < 0 ? 19f : 15f), 2));
                plan.Halls.Add(new HoldHall(inner + s * 9.8f, w.Z0 + 13.5f, 7.6f, 5f, w.Y, 9f, 7.5f));
            }
            for (int k = 0; k <= CauseBays; k++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = CauseFrom + (CauseTo - CauseFrom) * k / CauseBays, y = plan.Way(z), step = (CauseFrom - CauseTo) / CauseBays * 0.5f;
                    float x0 = s < 0 ? -CauseHalf - 2.4f : CauseHalf, x1 = x0 + 2.4f;
                    plan.cause[(s < 0 ? 0 : CauseBays + 1) + k] = MathF.Min(Low(x0, x1, z - step, z + step), y - 0.6f) - 0.6f;
                }
            foreach (float z in WardenZ)
                foreach (int s in new[] { -1, 1 })
                    plan.Wardens.Add(new HoldWarden(s * WardenX, plan.Way(z) + 1.7f, z, MathF.Min(s < 0 ? Low(-15f, -7.6f, z - 3.6f, z + 3.6f) : Low(7.6f, 15f, z - 3.6f, z + 3.6f), plan.Way(z) - 2f) - 1f));
            for (int i = 0; i < 2; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = CauseTo - 3f - i * 9f;
                    plan.Posts.Add((s * WayHalf, z > CauseTo - plan.Ramp ? MathF.Max(G(s * WayHalf, z), plan.Way(z)) : G(s * WayHalf, z), z));
                }
            // the flagstones: three or four to a row, worn and a little askew, one gone here and there
            int row = 0;
            for (float z = CauseTo - plan.Ramp - 0.3f; z > -WayOut; z -= 1.45f, row++)
            {
                int n = row % 2 == 0 ? 6 : 5;
                for (int i = 0; i < n; i++)
                {
                    float H(int k) => Hash(row * 8 + i, k);
                    if (H(1) < 0.12f) continue;
                    float w = 0.56f + 0.12f * H(2), d = 0.52f + 0.12f * H(3), x = (i - (n - 1) * 0.5f) * 1.5f + (H(4) - 0.5f) * 0.2f, zz = z + (H(5) - 0.5f) * 0.18f;
                    float a = G(x - w, zz - d), b = G(x + w, zz - d), c = G(x - w, zz + d), e = G(x + w, zz + d), up = 0f;
                    // (the ground bulges between its corners: the stone lies on the highest of it)
                    for (int v = 0; v <= 4; v++)
                        for (int u = 0; u <= 4; u++)
                        {
                            float tu = u / 4f, tv = v / 4f, flat = (a + (b - a) * tu) * (1f - tv) + (c + (e - c) * tu) * tv;
                            up = MathF.Max(up, G(x + w * (2f * tu - 1f), zz + d * (2f * tv - 1f)) - flat);
                        }
                    plan.Slabs.Add(new HoldSlab(x, zz, w, d, a + up, b + up, c + up, e + up));
                }
            }
            return plan;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + 9177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000;
            }
        }

        /// <summary>Is a point of the frame within r of the throne (the king, its back with the pillars, its arms), a wall, a tower
        /// or a hall of its wings, or a warden's pier?</summary>
        bool InBuilt(float lx, float lz, float r)
        {
            float ax = MathF.Abs(lx);
            if (ax < BackHalf + r && lz > BackFront - r && lz < BackBack + r) return true;
            if (ax > PillarX - PillarHalf - 1f - r && ax < PillarX + PillarHalf + 1f + r && MathF.Abs(lz - PillarZ) < PillarHalf + 1f + r) return true;
            if (ax > ArmIn - r && ax < ArmOut + r && lz > EndBack - 3f - r && lz <= 14f + r) return true;
            if (ax > EndIn - r && ax < EndOut + r && lz > EndFront - r && lz < EndBack + r) return true;
            // (his boots)
            if (ax > 8.9f - r && ax < 19.3f + r && lz > -14.4f - r && lz <= 0f) return true;
            foreach (var w in Walls)
            {
                // (its foot leans out before its face, and it is some metres thick)
                float dx = w.X1 - w.X0, dz = w.Z1 - w.Z0, len = MathF.Sqrt(dx * dx + dz * dz), along = ((lx - w.X0) * dx + (lz - w.Z0) * dz) / len, back = ((lz - w.Z0) * dx - (lx - w.X0) * dz) / len;
                if (along > -1.4f - r && along < len + 1.4f + r && back > -3.4f - r && back < 4.5f + r) return true;
            }
            foreach (var k in Bastions) if (MathF.Abs(lx - k.X) < k.Half + 0.8f + r && MathF.Abs(lz - k.Z) < k.Half + 0.8f + r) return true;
            if (Pours(lx < 0f ? 0 : 1) && (ax - BasinX) * (ax - BasinX) + (lz - BasinZ) * (lz - BasinZ) < (BasinR + 2f + r) * (BasinR + 2f + r)) return true;
            foreach (var k in Halls) if (MathF.Abs(lx - k.X) < k.HalfL + 0.8f + r && MathF.Abs(lz - k.Z) < k.HalfD + 1.2f + r) return true;
            foreach (var w in Wardens) if (ax > 7f - r && ax < 15.2f + r && MathF.Abs(lz - w.Z) < 3.8f + r) return true;
            return false;
        }

        /// <summary>Is (x, z) within r of something built: the court, the king and his throne, its wings, the causeway, the way
        /// up?</summary>
        public bool Keeps(float x, float z, float r)
        {
            if (!Hold.Near(x, z, r + 8f)) return false;
            var (lx, lz) = Hold.Local(x, z);
            if (MathF.Abs(lx) < DwarfHold.CourtHalf + r && lz > -DwarfHold.CourtDeep - 4f - r && lz < BackBack + r) return true;
            if (MathF.Abs(lx) < CauseHalf + 1f + r && lz <= -DwarfHold.CourtDeep && lz > -WayOut - r) return true;
            foreach (var w in DwarfHold.Wards) if (w.Inside(lx, lz) > -r) return true;
            return InBuilt(lx, lz, r);
        }

        /// <summary>Is (x, z) well within the footprint of its walls, where their stone would be (World/Hollow.cs)?</summary>
        public bool Within(float x, float z)
        {
            if (!Hold.Near(x, z)) return false;
            var (lx, lz) = Hold.Local(x, z);
            return InBuilt(lx, lz, -0.3f) || MathF.Abs(lx) < CauseHalf - 0.3f && lz < CauseFrom && lz > CauseTo;
        }

        /// <summary>Does a wall stand over the rock at (x, z)? (Nothing to climb there.)</summary>
        public bool Built(float x, float z)
        {
            if (!Hold.Near(x, z)) return false;
            var (lx, lz) = Hold.Local(x, z);
            return MathF.Abs(lx) < CauseHalf + 1.4f && lz <= -DwarfHold.CourtDeep && lz > CauseTo - 1f || InBuilt(lx, lz, 0.25f);
        }
    }
}
