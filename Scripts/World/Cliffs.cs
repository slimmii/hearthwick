// Rock to climb. Ground too steep to walk on is a cliff, and a cliff is climbed: hand over hand, at a cost in stamina by
// the metre, with one's breath back on the next ledge (the player's side of it is Player/PlayerCharacter.Cliff.cs). This
// is the part of it that only needs the heights: what counts as a cliff, where it faces, what climbing costs, and how far
// a climber gets from the valley (Explore: the tests ask it whether every summit can be reached, and that none can be
// walked up to), and the ledges where the mountain goats live (Herds). Engine-free.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static class Cliffs
    {
        /// <summary>The steepest ground one walks on, in degrees from level (the player's floor angle).</summary>
        public const float WalkAngle = 48f;
        /// <summary>Steeper than this, the ground is rock one takes hold of.</summary>
        public const float GrabAngle = 50f;
        /// <summary>Climbing, one stands up where the ground gets gentler than this.</summary>
        public const float StandAngle = 41f;
        /// <summary>A full breath, what a metre of rock takes of it, and what a leap up the rock takes.</summary>
        public const float Stamina = 100f, PerMetre = 2.5f, LeapCost = 10f;
        /// <summary>Out of breath, one has to get this much back before taking hold again.</summary>
        public const float Tired = 30f;
        /// <summary>Breath comes back at this rate (a second), after standing this long.</summary>
        public const float Regain = 36f, RegainAfter = 0.6f;
        /// <summary>Metres of rock a second, climbing; and how far a leap goes, in how long.</summary>
        public const float Speed = 1.5f, LeapLength = 1.8f, LeapTime = 0.34f;
        /// <summary>How far from the rock the climber's body is.</summary>
        public const float Hold = 0.3f;

        /// <summary>The ground's rise per metre east and south about a point, over a hand's reach either way (it changes
        /// smoothly from place to place, where Heightfield.Gradient jumps from one triangle to the next).</summary>
        public static (float X, float Z) Grad(Heightfield hf, float x, float z, float r = 0.5f) =>
            ((hf.Height(x + r, z) - hf.Height(x - r, z)) / (2f * r), (hf.Height(x, z + r) - hf.Height(x, z - r)) / (2f * r));

        /// <summary>How steep the ground is about a point, in degrees from level, by Grad.</summary>
        public static float Angle(Heightfield hf, float x, float z, float r = 0.5f)
        {
            var (gx, gz) = Grad(hf, x, z, r);
            return MathF.Atan(MathF.Sqrt(gx * gx + gz * gz)) * (180f / MathF.PI);
        }

        /// <summary>Rock where a climb can start: steep enough here, and it goes on up for at least `rise` metres (a bank
        /// one steps over is no cliff). `up` is the way up it, level (a unit vector).</summary>
        public static bool Face(Heightfield hf, float x, float z, out P2 up, float rise = 1.5f)
        {
            up = default;
            var (gx, gz) = Grad(hf, x, z);
            float g = MathF.Sqrt(gx * gx + gz * gz);
            if (g < MathF.Tan(GrabAngle * MathF.PI / 180f)) return false;
            up = new P2(gx / g, gz / g);
            // on up the face: it has to keep rising steeply
            float h0 = hf.Height(x, z), run = rise / g + 0.6f;
            return hf.Height(x + up.X * run, z + up.Z * run) - h0 >= rise;
        }

        /// <summary>A ledge where mountain goats live: its middle, how far from it they roam, how many of them.</summary>
        public readonly record struct Herd(P2 At, float Radius, int Count);

        /// <summary>The steepest ground a mountain goat stands on, degrees (a climber already needs hands there).</summary>
        public const float GoatAngle = 52f;

        /// <summary>Where the mountain goats live: level ledges all over the mountains, the north's and the ranges on the
        /// valley's sides, picked by the seed (about one square in three of a grid over them has a herd, on the level
        /// spot nearest a point of it).</summary>
        public static List<Herd> Herds(Heightfield hf)
        {
            // (laid out once per world, on the generated ground: plots ask on every move of the cursor)
            if (herdsFor.Hf == hf && herdsFor.Seed == WorldLayout.Seed && herdsCache != null) return herdsCache;
            herdsCache = MakeHerds(hf);
            herdsFor = (WorldLayout.Seed, hf);
            return herdsCache;
        }

        /// <summary>The ground was dug through after they were laid out (the sled run): herds whose ledge is gone live nowhere. How many that were.</summary>
        public static int Dug(Heightfield hf, Func<P2, bool> near)
        {
            var left = Herds(hf).FindAll(h => !near(h.At) || Angle(hf, h.At.X, h.At.Z, 2f) <= 20f);
            int gone = herdsCache.Count - left.Count;
            if (gone > 0) herdsCache = left;
            return gone;
        }

        static List<Herd> herdsCache;
        static (int Seed, Heightfield Hf) herdsFor;

        /// <summary>The herds laid out afresh (Herds keeps what this gave the first time).</summary>
        public static List<Herd> MakeHerds(Heightfield hf)
        {
            var herds = new List<Herd>();
            var rnd = new Random(WorldLayout.Seed * 7919 + 13);
            const float sq = 96f;
            for (float z = WorldLayout.MinZ + 40f; z < -900f; z += sq)
                for (float x = -WorldLayout.HalfSize + 40f; x < WorldLayout.HalfSize - 40f; x += sq)
                {
                    // (the dice are thrown for every square, so one herd's ledge never moves another herd)
                    float cx = x + (float)rnd.NextDouble() * sq, cz = z + (float)rnd.NextDouble() * sq;
                    bool keep = rnd.NextDouble() < 0.32;
                    int count = 2 + rnd.Next(4);
                    if (keep && Ledge(hf, cx, cz, 30f, out var at)) herds.Add(new Herd(at, 11f, count));
                }
            // the ranges west and east of the valley, down to the sea (dice of their own: the north's herds stay put)
            var side = new Random(WorldLayout.Seed * 7919 + 14);
            for (float z = -900f; z < WorldLayout.HalfSize - 40f; z += sq)
                for (int k = 0; k < 2; k++)
                    for (float ax = 430f; ax < WorldLayout.HalfSize - 40f; ax += sq)
                    {
                        float cx = (k == 0 ? -1f : 1f) * (ax + (float)side.NextDouble() * sq), cz = z + (float)side.NextDouble() * sq;
                        bool keep = side.NextDouble() < 0.32;
                        int count = 2 + side.Next(4);
                        if (keep && Ledge(hf, cx, cz, 30f, out var at)) herds.Add(new Herd(at, 11f, count));
                    }
            return herds;
        }

        /// <summary>The level spot nearest (x, z), within so far of it: room for a few goats, in the mountains, off the
        /// world's edge.</summary>
        static bool Ledge(Heightfield hf, float x, float z, float within, out P2 at)
        {
            for (float r = 0f; r <= within; r += 4f)
            {
                int n = Math.Max(1, (int)(MathF.Tau * r / 4f));
                for (int i = 0; i < n; i++)
                {
                    float a = MathF.Tau * i / n, qx = x + MathF.Cos(a) * r, qz = z + MathF.Sin(a) * r;
                    if (!WorldLayout.Inside(qx, qz, 40f) || WorldLayout.ShoreStorm(qx, qz) > 0f || WorldLayout.Into(qx, qz) <= 12f || WorldLayout.Hold?.Near(qx, qz, 16f) == true || Angle(hf, qx, qz, 2f) > 20f) continue;
                    bool level = true;
                    for (int k = 0; k < 6 && level; k++)
                        level = Angle(hf, qx + MathF.Cos(k * 1.047f) * 5f, qz + MathF.Sin(k * 1.047f) * 5f, 1.5f) < 30f;
                    if (level) { at = new P2(qx, qz); return true; }
                }
            }
            at = default;
            return false;
        }

        /// <summary>What Explore found: for every cell of the heights (NX - 1 by NZ - 1, row 0 in the north) whether it
        /// is walked to from the valley, and the most breath a climber can have left on getting there (-1: never).</summary>
        public sealed class Reach
        {
            public int W, D;
            public bool[] Walked;
            public float[] Breath;
            public float[] Steep;
            public int Cell(float x, float z) =>
                Math.Clamp((int)MathF.Floor((z - WorldLayout.MinZ) / WorldLayout.Cell), 0, D - 1) * W + Math.Clamp((int)MathF.Floor((x + WorldLayout.HalfSize) / WorldLayout.Cell), 0, W - 1);
            public bool WalkedTo(float x, float z) => Walked[Cell(x, z)];
            public bool ClimbedTo(float x, float z) => Breath[Cell(x, z)] >= 0f;
        }

        /// <summary>How far one gets into the mountains from the valley: on foot alone (ground no steeper than WalkAngle),
        /// and climbing with `stamina` to spend between two places to rest (ground no steeper than `rest`), a cell of the
        /// heights at a time. The valley is taken as walked (every cell of it one can stand on, outside the mountains'
        /// wall), and nobody goes where the storm at the world's end throws one down.</summary>
        public static Reach Explore(Heightfield hf, float stamina = Stamina, float rest = 44f)
        {
            int w = hf.NX - 1, d = hf.NZ - 1;
            var r = new Reach { W = w, D = d, Walked = new bool[w * d], Breath = new float[w * d], Steep = new float[w * d] };
            var mid = new float[w * d];
            // (where the storm at the world's end throws one down, nobody gets through: WorldLayout.Lost)
            var lost = new bool[w * d];
            System.Threading.Tasks.Parallel.For(0, d, iz =>
            {
                for (int ix = 0; ix < w; ix++)
                {
                    float cx = -WorldLayout.HalfSize + (ix + 0.5f) * WorldLayout.Cell, cz = WorldLayout.MinZ + (iz + 0.5f) * WorldLayout.Cell;
                    int i = iz * w + ix;
                    lost[i] = WorldLayout.ShoreStorm(cx, cz) >= 0.999f;
                    float h00 = hf.Sample(ix, iz), h10 = hf.Sample(ix + 1, iz), h01 = hf.Sample(ix, iz + 1), h11 = hf.Sample(ix + 1, iz + 1);
                    float c = WorldLayout.Cell;
                    // the two triangles of the cell (split as the mesh is): the steeper one counts
                    float a = MathF.Sqrt((h10 - h00) * (h10 - h00) + (h11 - h10) * (h11 - h10)) / c, b = MathF.Sqrt((h11 - h01) * (h11 - h01) + (h01 - h00) * (h01 - h00)) / c;
                    r.Steep[i] = MathF.Atan(MathF.Max(a, b)) * (180f / MathF.PI);
                    mid[i] = (h00 + h10 + h01 + h11) * 0.25f;
                    r.Breath[i] = -1f;
                    // on foot: the valley to begin with (not the dwarves' crags, which stand out in front of the wall)
                    r.Walked[i] = !lost[i] && r.Steep[i] <= WalkAngle && WorldLayout.Into(cx, cz) <= 0f && WorldLayout.Hold?.Near(cx, cz) != true;
                }
            });
            // and from there, cell to cell where both can be walked
            // (on the sled run one slips: across it or down it, never up)
            var slips = new bool[w * d];
            if (Sledding.Model.SledRun.Current is { } sleds)
                System.Threading.Tasks.Parallel.For(0, d, iz => { for (int ix = 0; ix < w; ix++) slips[iz * w + ix] = sleds.Slippery(new P2(-WorldLayout.HalfSize + (ix + 0.5f) * WorldLayout.Cell, WorldLayout.MinZ + (iz + 0.5f) * WorldLayout.Cell)); });
            var queue = new Queue<int>();
            for (int i = 0; i < w * d; i++) if (r.Walked[i]) queue.Enqueue(i);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), ix = i % w, iz = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int jx = ix + (k == 0 ? 1 : k == 1 ? -1 : 0), jz = iz + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (jx < 0 || jz < 0 || jx >= w || jz >= d) continue;
                    int j = jz * w + jx;
                    if (r.Walked[j] || lost[j] || r.Steep[j] > WalkAngle || slips[j] && mid[j] > mid[i] + 0.02f) continue;
                    r.Walked[j] = true; queue.Enqueue(j);
                }
            }
            // climbing: the most breath left on arriving, best first; a place to rest gives all of it back
            var heap = new PriorityQueue<int, float>();
            for (int i = 0; i < w * d; i++)
                if (r.Walked[i]) { r.Breath[i] = stamina; heap.Enqueue(i, -stamina); }
            while (heap.TryDequeue(out int i, out float neg))
            {
                float s = -neg;
                if (s < r.Breath[i]) continue;
                int ix = i % w, iz = i / w;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int jx = ix + dx, jz = iz + dz;
                        if (jx < 0 || jz < 0 || jx >= w || jz >= d) continue;
                        int j = jz * w + jx;
                        if (lost[j]) continue;
                        float run = WorldLayout.Cell * (dx != 0 && dz != 0 ? 1.41421356f : 1f), dh = mid[j] - mid[i];
                        float len = MathF.Sqrt(run * run + dh * dh);
                        // (half the way is on this cell, half on the next: only the rock costs)
                        float cost = PerMetre * len * ((r.Steep[i] > rest ? 0.5f : 0f) + (r.Steep[j] > rest ? 0.5f : 0f));
                        float left = s - cost;
                        if (left < 0f) continue;
                        if (r.Steep[j] <= rest) left = stamina;
                        if (left <= r.Breath[j]) continue;
                        r.Breath[j] = left;
                        heap.Enqueue(j, -left);
                    }
            }
            return r;
        }
    }
}
