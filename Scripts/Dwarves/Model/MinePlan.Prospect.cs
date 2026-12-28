// Where to dig next, for who mines by themselves for a while (Agents/AgentJobs.Mine.cs): a gem that shows in a wall within a walk, else a
// tunnel two blocks high to where the most rock comes to light that nobody has seen yet, for the time it takes to walk there and dig it. It
// goes by what lies open only, never by what is in a block one cannot see. Tunnels so chosen run side by side with two blocks between
// them: each of those two shows in one of the tunnels. Engine-free; Tests/ModelTest digs with it (-- --mine).
using System;
using System.Collections.Generic;

namespace Hearthwick.Dwarves.Model
{
    /// <summary>The next block to break: the floor cell one stands in for it, the block, and whether it is a gem one sees.</summary>
    public readonly record struct MineStep(int Stand, int Block, bool Gem);

    public sealed partial class MinePlan
    {
        /// <summary>Does a side of it lie open?</summary>
        public bool Bare(int at) { var (i, j, k) = Cell(at); return Air(i + 1, j, k) || Air(i - 1, j, k) || Air(i, j + 1, k) || Air(i, j - 1, k) || Air(i, j, k + 1) || Air(i, j, k - 1); }

        /// <summary>A place on a level's floor one digs from (not on a ramp).</summary>
        bool Stands(int i, int j, int k) => Inside(i, j, k) && k > 0 && Air(i, j, k) && Solid(i, j - 1, k) && RampOf(i, j, k) < 0;

        static readonly (int I, int K)[] ways = { (0, 1), (1, 0), (-1, 0), (0, -1) };

        /// <summary>What to break next for somebody at a cell of a level (one of Floors). no: blocks to leave alone (a gem there is no room for).
        /// Null: nothing left to dig on this level.</summary>
        public MineStep? Prospect(int i0, int k0, int level, Func<int, bool> no)
        {
            // how far every place on this floor is
            var far = new Dictionary<int, int>();
            var open = new Queue<int>();
            if (!Stands(i0, level, k0))
            {
                // (on a ramp, in the rock's shadow: the nearest place on the floor)
                int best = int.MaxValue; int bi = -1, bk = -1;
                for (int k = 0; k < NZ; k++) for (int i = 0; i < NX; i++) if (Stands(i, level, k) && Math.Abs(i - i0) + Math.Abs(k - k0) is var d && d < best) (best, bi, bk) = (d, i, k);
                if (bi < 0) return null;
                (i0, k0) = (bi, bk);
            }
            far[At(i0, level, k0)] = 0;
            open.Enqueue(At(i0, level, k0));
            MineStep? gem = null, tunnel = null;
            float most = 0f;
            while (open.TryDequeue(out int at))
            {
                var (i, _, k) = Cell(at);
                int d = far[at];
                foreach (var (di, dk) in ways)
                {
                    // a gem in the wall here: the nearest of them
                    if (gem == null)
                        for (int up = 1; up >= 0 && gem == null; up--)
                            if (Inside(i + di, level + up, k + dk) && (up == 0 || Air(i, level + 1, k)) && At(i + di, level + up, k + dk) is var b && Breakable(b) && GemAt(b) >= 0 && !no(b)) gem = new MineStep(at, b, true);
                    // a tunnel from here
                    if (Stands(i + di, level, k + dk)) { if (Air(i + di, level + 1, k + dk) && far.TryAdd(At(i + di, level, k + dk), d + 1)) open.Enqueue(At(i + di, level, k + dk)); }
                    if (Inside(i + di, level, k + dk) && Tunnel(i, level, k, di, dk, d, no, out int first) is var worth && worth > most) (most, tunnel) = (worth, new MineStep(at, first, false));
                }
                if (gem is { } g && far[g.Stand] < d) break;
            }
            // (a gem in sight is worth a walk of a dozen blocks dug)
            return gem != null && (far[gem.Value.Stand] < 45 || tunnel == null) ? gem : tunnel;
        }

        /// <summary>What a tunnel this way shows for the time it takes, at the best length of it (blocks a second); the first block of it.</summary>
        float Tunnel(int i, int level, int k, int di, int dk, int walk, Func<int, bool> no, out int first)
        {
            const float blow = 0.6f, next = 0.45f, step = 0.32f;
            first = -1;
            float time = 0.6f + walk * step, best = 0f;
            int shown = 0;
            for (int n = 1; n <= 12; n++)
            {
                int a = i + di * n, c = k + dk * n;
                bool dug = false;
                foreach (int j in new[] { level + 1, level })
                {
                    if (!Inside(a, j, c)) return best;
                    if (Air(a, j, c)) continue;
                    int at = At(a, j, c);
                    if (!Breakable(at) || no(at)) return best;
                    if (first < 0) first = at;
                    dug = true;
                    time += Blows(StoneAt(at)) * blow + next;
                    // (what it runs between: what is before it, it digs)
                    foreach (var (x, z) in new[] { (dk, di), (-dk, -di) })
                        if (Inside(a + x, j, c + z) && At(a + x, j, c + z) is var side && Breakable(side) && !Bare(side)) shown++;
                }
                // (out into the open again: that is another way there, not a tunnel)
                if (!dug) return best;
                best = Math.Max(best, shown / time);
            }
            return best;
        }
    }
}
