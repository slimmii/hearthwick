// The mine under Emberhold: where it lies and what is in its rock. From the yard in the left front corner of the city (the city's
// frame, HallsPlan: x across, y over its floor, z in along the hall) a shaft goes down to a station, and from the station's mouth
// galleries run into a body of rock that is mined block by block: NX by NY by NZ blocks of B metres, square to the city and
// under it. What a block is made of goes by how deep it lies (MineStone: the deeper, the harder); gems lie in veins of a few
// blocks, the dear ones deep down. One digs along, never up or down: from the galleries on three levels (Floors), each reached from the
// one over it by a ramp (Ramps), two blocks high, so nobody ever stands in a hole. All the rest stays where it is (Fixed): floors
// and ceilings, the outermost blocks, what the timber stands on. The rails that lie in whatever is dug: MinePlan.Rails.cs.
//
// What is in the rock follows from the seed and the day it was last made anew (Epoch); what was taken out of it is a bit per block
// (Dug), which is all there is to send and to save (Dwarves/MineFeature.cs). Engine-free.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Hearthwick.Bags;

namespace Hearthwick.Dwarves.Model
{
    public enum MineStone : byte { Greystone, Slate, Granite, Emberstone }

    /// <summary>Two props and a cap that hold up a gallery: the middle of its foot (the city's frame), how wide and high it is, whether it
    /// spans x (else z), and whether a lantern hangs from it.</summary>
    public readonly record struct MineFrame(float X, float Y, float Z, float Wide, float High, bool AlongX, bool Lamp);

    /// <summary>A ramp between two levels: the block it begins at, how many it runs, the row it comes from and the one it goes down to.</summary>
    public readonly record struct MineRamp(int K, int Run, int From, int To)
    {
        public float Z0 => MinePlan.Z0 + K * MinePlan.B;
        public float Z1 => Z0 + Run * MinePlan.B;
        public float Y0 => MinePlan.Y0 + From * MinePlan.B;
        public float Y1 => MinePlan.Y0 + To * MinePlan.B;
    }

    /// <summary>A gem and in which stone it lies: how likely in each (MineStone), how large its veins are.</summary>
    public readonly record struct MineGem(string Item, float Grey, float Slate, float Granite, float Ember, int Min, int Max)
    {
        public float In(MineStone s) => s switch { MineStone.Greystone => Grey, MineStone.Slate => Slate, MineStone.Granite => Granite, _ => Ember };
    }

    public sealed partial class MinePlan
    {
        // ---- the way down (the city's frame)
        /// <summary>The shaft's middle, half its width; the station's floor, how high it is, how far it reaches.</summary>
        public const float LiftX = -30f, LiftZ = -7f, ShaftHalf = 1.7f, StationY = -36f, StationH = 5.6f, StationX0 = -37f, StationX1 = -23f, StationZ0 = -12f, StationZ1 = Z0;
        /// <summary>The cage's way from one end to the other, seconds.</summary>
        public const float RunTime = 9f;
        /// <summary>Whoever stands in the yard: the toolsmith's forge, the overseer, the dealer's stall in the other corner.</summary>
        public const float SmithX = -20.4f, SmithZ = -8f, OverseerX = -26.1f, OverseerZ = -3.4f, DealerX = 23f, DealerZ = -5.5f;

        // ---- the rock
        public const int NX = 40, NY = 16, NZ = 40, Count = NX * NY * NZ;
        /// <summary>A block; the corner of the first one.</summary>
        public const float B = 1.5f, X0 = -60f, Y0 = StationY - Level * B, Z0 = 2f;
        /// <summary>The row the station's floor is level with (its blocks are air there), the lower gallery's, the deep one's.</summary>
        public const int Level = 10, Lower = 5, Deep = 1;
        /// <summary>The rows of the three levels' floors: one digs in each and in the row over it.</summary>
        public static readonly int[] Floors = { Level, Lower, Deep };
        public static bool Worked(int j) => j is Level or Level + 1 or Lower or Lower + 1 or Deep or Deep + 1;
        /// <summary>The mouth: its first and last column.</summary>
        const int M0 = 18, M1 = 21;
        /// <summary>The ramps, under each other's ends: their first column (they are two wide), their middle.</summary>
        const int RampI = 19;
        public const float RampX = X0 + (RampI + 1) * B;
        public static readonly MineRamp[] Ramps = { new(15, 8, Level, Lower), new(27, 7, Lower, Deep) };
        /// <summary>On each level: where the gallery that crosses begins and ends (columns; it is two wide, from CrossK on), the chamber there (rows).</summary>
        static readonly (int I0, int I1, int K)[] Cross = { (9, 30, 11), (11, 28, 23), (11, 28, 34) };
        static readonly (int K0, int K1)[] Chamber = { (9, 14), (23, 26), (34, 36) };

        /// <summary>So many blocks of every gem there are at the least.</summary>
        const int Least = 4;
        /// <summary>How likely a block is to have a gem in it, about, by its stone: the way down pays (Tests/ModelTest -- --mine says what).</summary>
        static readonly float[] Rich = { 0.021f, 0.026f, 0.030f, 0.029f };

        public static readonly MineGem[] Gems =
        {
            new(BagItems.RoseQuartz, 5f, 1f, 0f, 0f, 2, 4), new(BagItems.Amethyst, 4f, 3f, 0f, 0f, 2, 4), new(BagItems.Garnet, 1.2f, 4f, 0.6f, 0f, 2, 4), new(BagItems.Topaz, 0.2f, 3.4f, 1.8f, 0f, 2, 3),
            new(BagItems.Emerald, 0f, 0.9f, 4f, 1.4f, 2, 3), new(BagItems.Sapphire, 0f, 0.9f, 4f, 1.4f, 2, 3), new(BagItems.Ruby, 0f, 0f, 1.8f, 4.5f, 2, 3), new(BagItems.Diamond, 0f, 0f, 0.35f, 1.5f, 1, 2), new(BagItems.EmberOpal, 0f, 0f, 0f, 1.3f, 1, 2),
        };

        /// <summary>How many blows a stone takes.</summary>
        public static int Blows(MineStone s) => 2 + (int)s;

        public readonly int Seed;
        /// <summary>The trade day this rock was made on.</summary>
        public int Epoch { get; private set; }
        /// <summary>Goes up whenever a block goes.</summary>
        public int Revision { get; private set; }
        public int Taken { get; private set; }

        readonly byte[] stone, gem;
        readonly bool[] open, shored;
        readonly ulong[] dug;

        public static int At(int i, int j, int k) => (j * NZ + k) * NX + i;
        public static (int I, int J, int K) Cell(int at) => (at % NX, at / (NX * NZ), at / NX % NZ);
        public static bool Inside(int i, int j, int k) => (uint)i < NX && (uint)j < NY && (uint)k < NZ;
        public static (int I, int J, int K) CellAt(float x, float y, float z) => ((int)MathF.Floor((x - X0) / B), (int)MathF.Floor((y - Y0) / B), (int)MathF.Floor((z - Z0) / B));

        public MinePlan(int seed, int epoch)
        {
            Seed = seed;
            stone = new byte[Count]; gem = new byte[Count]; open = new bool[Count]; shored = new bool[Count]; dug = new ulong[(Count + 63) / 64];
            Galleries();
            for (int j = 0; j < NY; j++)
                for (int k = 0; k < NZ; k++)
                    for (int i = 0; i < NX; i++)
                    {
                        // (the beds lie a little askew, and run into each other)
                        float deep = j + 0.05f * (i - 20) - 0.04f * (k - 20) + 2.6f * (Noise(i * 0.17f, j * 0.3f, k * 0.17f, seed) - 0.5f) + 0.9f * (H(At(i, j, k), seed + 5) - 0.5f);
                        stone[At(i, j, k)] = (byte)(deep > 8.6f ? MineStone.Greystone : deep > 4.9f ? MineStone.Slate : deep > 2.2f ? MineStone.Granite : MineStone.Emberstone);
                    }
            Renew(epoch);
        }

        // ------------------------------------------------------------------ what is where

        static float H(int a, int b) { unchecked { uint h = (uint)a * 374761393u + (uint)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; h ^= h >> 13; return (h & 0xffffff) / 16777216f; } }
        static float Noise(float x, float y, float z, int s)
        {
            int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y), zi = (int)MathF.Floor(z);
            static float F(float t) => t * t * (3f - 2f * t);
            float fx = F(x - xi), fy = F(y - yi), fz = F(z - zi), r = 0f;
            for (int c = 0; c < 8; c++)
                r += H(xi + (c & 1) + (yi + (c >> 1 & 1)) * 311 + (zi + (c >> 2)) * 7919, s) * ((c & 1) == 1 ? fx : 1f - fx) * ((c >> 1 & 1) == 1 ? fy : 1f - fy) * (c >> 2 == 1 ? fz : 1f - fz);
            return r;
        }

        /// <summary>The timber in the galleries.</summary>
        public static readonly MineFrame[] Frames = MakeFrames();
        static MineFrame[] MakeFrames()
        {
            const float mid = X0 + (M0 + M1 + 1) * 0.5f * B, up = StationY, low = Y0 + Lower * B, deep = Y0 + Deep * B;
            float X(float i) => X0 + i * B; float Z(float k) => Z0 + k * B;
            return new MineFrame[]
            {
                new(mid, up, Z(2.5f), 5.5f, 2.72f, true, true), new(mid, up, Z(6.5f), 5.5f, 2.72f, true, true),
                new(X(13.5f), up, Z(12f), 2.6f, 2.72f, false, true), new(X(26.5f), up, Z(12f), 2.6f, 2.72f, false, true),
                new(RampX, low, Z(24f) + 1.4f, 5.6f, 2.72f, true, true), new(X(14.5f), low, Z(24f), 2.6f, 2.72f, false, true), new(X(25.5f), low, Z(24f), 2.6f, 2.72f, false, true),
                new(RampX, deep, Z(35f) + 1.4f, 5.6f, 2.72f, true, true), new(X(14.5f), deep, Z(35f), 2.6f, 2.72f, false, true), new(X(25.5f), deep, Z(35f), 2.6f, 2.72f, false, true),
            };
        }

        /// <summary>The galleries the dwarves have dug, and what must stay where it is so that their timber stands.</summary>
        void Galleries()
        {
            void Hollow(int i0, int i1, int j0, int j1, int k0, int k1) { for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) for (int k = k0; k <= k1; k++) open[At(i, j, k)] = true; }
            // from the mouth to a chamber where a gallery crosses, the ramp down out of it to the next one, and so once more
            Hollow(M0, M1, Level, Level + 1, 0, 9);
            for (int f = 0; f < Floors.Length; f++)
            {
                int j = Floors[f];
                Hollow(M0 - 1, M1 + 1, j, j + 1, Chamber[f].K0, Chamber[f].K1);
                Hollow(Cross[f].I0, Cross[f].I1, j, j + 1, Cross[f].K, Cross[f].K + 1);
            }
            Hollow(M0, M1, Level + 2, Level + 2, 10, 14);
            foreach (var r in Ramps)
                for (int s = 0; s < r.Run; s++)
                {
                    float y = r.Y0 + (r.Y1 - r.Y0) * (s + 1f) / r.Run;
                    int j = (int)MathF.Floor((y - Y0) / B + 0.001f);
                    Hollow(RampI, RampI + 1, j, Math.Min(j + 3, r.From + 2), r.K + s, r.K + s);
                }

            void Shore(float x0, float x1, float y0, float y1, float z0, float z1)
            {
                var (i0, j0, k0) = CellAt(x0, y0, z0); var (i1, j1, k1) = CellAt(x1, y1, z1);
                for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) for (int k = k0; k <= k1; k++) if (Inside(i, j, k) && !open[At(i, j, k)]) shored[At(i, j, k)] = true;
            }
            foreach (var f in Frames)
                foreach (int s in new[] { -1, 1 })
                {
                    float x = f.X + (f.AlongX ? s * f.Wide * 0.5f : 0f), z = f.Z + (f.AlongX ? 0f : s * f.Wide * 0.5f);
                    Shore(x - 0.2f, x + 0.2f, f.Y - 0.5f, f.Y - 0.1f, z - 0.2f, z + 0.2f);
                }
            void Stay(int i, int f, int k) { for (int j = Floors[f]; j <= Floors[f] + 1; j++) if (!open[At(i, j, k)]) shored[At(i, j, k)] = true; }
            // (the wall behind a prop: no tunnel begins there)
            foreach (var f in Frames)
                foreach (int s in new[] { -1, 1 })
                {
                    float o = s * (f.Wide * 0.5f + 0.5f);
                    var (i, j, k) = CellAt(f.X + (f.AlongX ? o : 0f), f.Y + 0.1f, f.Z + (f.AlongX ? 0f : o));
                    Stay(i, Array.IndexOf(Floors, j), k);
                }
            // (the corners by the ramps and the end of the deepest gallery: no room for rails to turn in)
            for (int f = 0; f < Floors.Length; f++)
                foreach (int i in new[] { M0, M1 }) { if (f > 0) Stay(i, f, Chamber[f].K0 - 1); Stay(i, f, Chamber[f].K1 + 1); }
            foreach (int i in new[] { RampI, RampI + 1 }) Stay(i, Floors.Length - 1, Chamber[^1].K1 + 1);
            // (what the ramps lie on)
            foreach (var r in Ramps)
                for (int k = r.K; k < r.K + r.Run; k++) for (int i = RampI; i <= RampI + 1; i++) for (int j = r.To; j <= r.From; j++) if (!open[At(i, j, k)]) shored[At(i, j, k)] = true;
        }

        /// <summary>A copy as it is now (what builds the rock's meshes reads one, off the main thread).</summary>
        public MinePlan(MinePlan of)
        {
            Seed = of.Seed; Epoch = of.Epoch; Revision = of.Revision; Taken = of.Taken;
            stone = of.stone; open = of.open; shored = of.shored;
            gem = (byte[])of.gem.Clone(); dug = (ulong[])of.dug.Clone();
        }

        /// <summary>The rock closes again, with other veins in it.</summary>
        public void Renew(int epoch)
        {
            Epoch = epoch;
            Array.Clear(dug); Array.Clear(gem);
            Taken = 0;
            Revision++;
            var dice = new Random(unchecked(Seed * 486187739 + epoch * 92821 + 77));
            // (the dwarves have picked their galleries clean, but for a small vein in the upper one and one in the lower, to show what one is after)
            var upper = new List<int>(); var lower = new List<int>();
            var left = new float[Rich.Length];
            for (int at = 0; at < Count; at++)
            {
                if (!Breakable(at)) continue;
                left[(int)StoneAt(at)] += Rich[(int)StoneAt(at)];
                var (i, j, k) = Cell(at);
                if (k > 1 && (j == Level || j == Level + 1) && k < Ramps[0].K && (open[At(i + 1, j, k)] || open[At(i - 1, j, k)])) upper.Add(at);
                if ((j == Lower || j == Lower + 1) && k > Ramps[0].K + Ramps[0].Run - 1 && open[At(i, j, k - 1)]) lower.Add(at);
            }
            Vein(dice, upper[dice.Next(upper.Count)], 3, true); Vein(dice, lower[dice.Next(lower.Count)], 2, true);
            for (int n = 0; n < 20000 && (left[0] > 0f || left[1] > 0f || left[2] > 0f || left[3] > 0f); n++)
            {
                int at = At(1 + dice.Next(NX - 2), 1 + dice.Next(NY - 2), 1 + dice.Next(NZ - 2)), s = (int)StoneAt(at);
                if (left[s] > 0f) left[s] -= Vein(dice, at, 99, false);
            }
            // (and there are always some of each to be found, the rarest too)
            for (int g = 0; g < Gems.Length; g++)
            {
                int there = 0;
                foreach (byte x in gem) if (x == g + 1) there++;
                for (int n = 0; n < 20000 && there < Least; n++)
                    if (At(1 + dice.Next(NX - 2), 1 + dice.Next(NY - 2), 1 + dice.Next(NZ - 2)) is var at && Gems[g].In(StoneAt(at)) > 0f) there += Vein(dice, at, 99, false, g);
            }
        }

        /// <summary>Does a block lie bare in the dwarves' own galleries, or right behind one that does?</summary>
        bool Picked(int at)
        {
            var (i, j, k) = Cell(at);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++) if (Inside(i + a, j + b, k + c) && open[At(i + a, j + b, k + c)]) return true;
            return k == 0 && i >= M0 - 1 && i <= M1 + 1 && j >= Level - 1 && j <= Level + 2;
        }

        /// <summary>A vein from a block on, of so many at the most; shown: one in a gallery's wall, else it keeps off those. How many blocks have it.</summary>
        int Vein(Random dice, int from, int most, bool shown, int which = -1)
        {
            if (!Breakable(from) || gem[from] != 0 || !shown && Picked(from)) return 0;
            var s = StoneAt(from);
            float all = 0f;
            foreach (var g in Gems) all += g.In(s);
            float r = (float)dice.NextDouble() * all;
            if (which < 0) for (which = 0; which < Gems.Length - 1 && (r -= Gems[which].In(s)) > 0f; which++) { }
            int size = Math.Min(most, dice.Next(Gems[which].Min, Gems[which].Max + 1)), n = 0, at = from;
            for (int tries = 0; n < size && tries < 24; tries++)
            {
                if (gem[at] == 0 && Breakable(at) && Gems[which].In(StoneAt(at)) > 0f && (shown || !Picked(at))) { gem[at] = (byte)(which + 1); n++; }
                var (i, j, k) = Cell(at);
                int d = dice.Next(6);
                if (d < 2) i += d * 2 - 1; else if (d < 4) k += (d - 2) * 2 - 1; else j += (d - 4) * 2 - 1;
                if (Inside(i, j, k) && Breakable(At(i, j, k))) at = At(i, j, k); else at = from;
            }
            return n;
        }

        // ------------------------------------------------------------------ asking

        public MineStone StoneAt(int at) => (MineStone)stone[at];
        /// <summary>The gem in a block (an index into Gems), -1: none.</summary>
        public int GemAt(int at) => gem[at] - 1;
        public bool IsDug(int at) => (dug[at >> 6] >> (at & 63) & 1) != 0;
        public bool Air(int i, int j, int k) => Inside(i, j, k) ? open[At(i, j, k)] || IsDug(At(i, j, k)) : k == -1 && i >= M0 && i <= M1 && (j == Level || j == Level + 1);
        public bool Solid(int i, int j, int k) => !Air(i, j, k);
        /// <summary>Is a block one that stays (floors and ceilings, the outermost, what the timber stands on)?</summary>
        public bool Fixed(int at) { var (i, j, k) = Cell(at); return i == 0 || j == 0 || k == 0 || i == NX - 1 || j == NY - 1 || k == NZ - 1 || shored[at] || !Worked(j); }
        public bool Breakable(int at) => at >= 0 && at < Count && !open[at] && !IsDug(at) && !Fixed(at);
        /// <summary>Does it hold up a prop, the track or the ramp (what one is told)?</summary>
        public bool Shored(int at) => shored[at];

        /// <summary>Takes a block out. False: it is gone already, or it stays.</summary>
        public bool Take(int at)
        {
            if (!Breakable(at)) return false;
            dug[at >> 6] |= 1UL << (at & 63);
            Taken++; Revision++;
            return true;
        }

        /// <summary>The first solid block along a ray (the city's frame, d of length one), the face it comes in at and how far off that is.</summary>
        public bool Cast(float ox, float oy, float oz, float dx, float dy, float dz, float far, out int at, out (int X, int Y, int Z) face, out float dist)
        {
            at = -1; face = default; dist = 0f;
            var (i, j, k) = CellAt(ox, oy, oz);
            int si = dx > 0f ? 1 : -1, sj = dy > 0f ? 1 : -1, sk = dz > 0f ? 1 : -1;
            float Next(float o, float o0, int c, int s, float d) => MathF.Abs(d) < 1e-6f ? float.MaxValue : (o0 + (c + (s > 0 ? 1 : 0)) * B - o) / d;
            float tx = Next(ox, X0, i, si, dx), ty = Next(oy, Y0, j, sj, dy), tz = Next(oz, Z0, k, sk, dz);
            float ax = MathF.Abs(dx) < 1e-6f ? float.MaxValue : B / MathF.Abs(dx), ay = MathF.Abs(dy) < 1e-6f ? float.MaxValue : B / MathF.Abs(dy), az = MathF.Abs(dz) < 1e-6f ? float.MaxValue : B / MathF.Abs(dz);
            for (int n = 0; n < 200 && dist <= far; n++)
            {
                if (Inside(i, j, k) && !Air(i, j, k)) { at = At(i, j, k); return true; }
                if (tx <= ty && tx <= tz) { dist = tx; tx += ax; i += si; face = (-si, 0, 0); }
                else if (ty <= tz) { dist = ty; ty += ay; j += sj; face = (0, -sj, 0); }
                else { dist = tz; tz += az; k += sk; face = (0, 0, -sk); }
            }
            return false;
        }

        // ------------------------------------------------------------------ the shape of its air

        /// <summary>Is a point (the city's frame) in the mine: its shaft, its station, anywhere in its body of rock?</summary>
        public static bool Holds(float x, float y, float z, float margin = 0f)
        {
            if (y > 0f || y < Y0 - margin) return false;
            if (MathF.Abs(x - LiftX) < ShaftHalf + margin && MathF.Abs(z - LiftZ) < ShaftHalf + margin) return y > StationY - 1.5f - margin;
            if (x > StationX0 - margin && x < StationX1 + margin && z > StationZ0 - margin && z < StationZ1 + margin && y > StationY - 1.5f - margin && y < StationY + StationH + margin) return true;
            return x > X0 - margin && x < X0 + NX * B + margin && z > Z0 - margin && z < Z0 + NZ * B + margin && y < Y0 + NY * B + margin;
        }

        /// <summary>The floor under a point that the mine Holds: as far up as step over its feet.</summary>
        public float FloorAt(float x, float y, float z, float step = 0.9f)
        {
            if (z < Z0) return StationY;
            // (what is in the air itself goes by its own block: close under a ceiling, as the camera often is, a step up is rock already)
            var (i, j, k) = CellAt(x, y, z);
            if (!Air(i, j, k)) (i, j, k) = CellAt(x, y + step, z);
            i = Math.Clamp(i, 0, NX - 1); k = Math.Clamp(k, 0, NZ - 1); j = Math.Clamp(j, 0, NY - 1);
            // (in the rock: up out of it, if it is not far)
            for (int up = 0; up < 3 && !Air(i, j, k); up++) if (++j >= NY) return StationY;
            if (!Air(i, j, k)) return StationY;
            while (j > 0 && Air(i, j - 1, k)) j--;
            float floor = Y0 + j * B;
            // (over the ramp the steps are the floor)
            if (MathF.Abs(x - RampX) < B) foreach (var r in Ramps) if (z > r.Z0 && z < r.Z1 && RampAt(z) is var steps && steps <= y + step && steps > floor) return steps;
            return floor;
        }

        // ------------------------------------------------------------------ to send and to save

        public string Pack()
        {
            var raw = new byte[dug.Length * 8];
            Buffer.BlockCopy(dug, 0, raw, 0, raw.Length);
            using var to = new MemoryStream();
            using (var z = new DeflateStream(to, CompressionLevel.Optimal, true)) z.Write(raw);
            return FormattableString.Invariant($"{Epoch} {Convert.ToBase64String(to.ToArray())}");
        }

        /// <summary>Takes over what Pack wrote. False: it is not one (nothing changed).</summary>
        public bool Unpack(string text)
        {
            var t = (text ?? "").Split(' ');
            if (t.Length != 2 || !int.TryParse(t[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int epoch)) return false;
            var raw = new byte[dug.Length * 8];
            try { using var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(t[1])), CompressionMode.Decompress); z.ReadExactly(raw); }
            catch (Exception e) when (e is FormatException or InvalidDataException or EndOfStreamException) { return false; }
            Renew(epoch);
            var bits = new ulong[dug.Length];
            Buffer.BlockCopy(raw, 0, bits, 0, raw.Length);
            for (int at = 0; at < Count; at++) if ((bits[at >> 6] >> (at & 63) & 1) != 0) Take(at);
            return true;
        }

        /// <summary>The way of the cage: 0 .. 1 of its time to how far it has got.</summary>
        public static float Ease(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * t * (t * (6f * t - 15f) + 10f); }
    }
}
