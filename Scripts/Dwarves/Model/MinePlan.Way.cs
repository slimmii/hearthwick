// The way from one place in the mine to another, for who finds their way there (Agents/Navigator.cs): over the floors of the galleries
// and of what was dug, down (never up) a block or two, along the ramp, through the station. Engine-free; Tests/ModelTest walks it.
using System;
using System.Collections.Generic;

namespace Hearthwick.Dwarves.Model
{
    public sealed partial class MinePlan
    {
        static bool OnRamp(int i, int j, int k) => i is RampI or RampI + 1 && k >= RampK && k < RampK + RampRun && j >= Lower;
        static float RampAt(float z) => StationY + (RampY1 - StationY) * Math.Clamp((z - RampZ0) / (RampZ1 - RampZ0), 0f, 1f);

        /// <summary>The way between two points of the mine (the city's frame, both on a floor), the points themselves its ends. Null: only
        /// by digging, or by climbing out of a hole.</summary>
        public List<(float X, float Y, float Z)> Way((float X, float Y, float Z) from, (float X, float Y, float Z) to)
        {
            const int Station = Count;
            int Of((float X, float Y, float Z) p)
            {
                if (p.Z < Z0) return Station;
                var (i, j, k) = CellAt(p.X, p.Y + 0.4f, p.Z);
                if (!Inside(i, j, k)) return -1;
                return Foot(i, j, k);
            }
            // where one stands who is in a cell: on the floor under it; on the ramp, one place for all of its height
            int Foot(int i, int j, int k)
            {
                if (!Air(i, j, k)) return -1;
                if (OnRamp(i, j, k)) return At(i, Lower, k) is var foot && j > Level + 2 ? -1 : foot;
                while (j > 0 && Air(i, j - 1, k)) j--;
                return At(i, j, k);
            }
            (float X, float Y, float Z) Place(int at)
            {
                var (i, j, k) = Cell(at);
                float x = X0 + (i + 0.5f) * B, z = Z0 + (k + 0.5f) * B;
                return OnRamp(i, j, k) ? (RampX, RampAt(z), z) : (x, Y0 + j * B, z);
            }
            int a = Of(from), b = Of(to);
            if (a < 0 || b < 0) return null;
            var way = new List<(float X, float Y, float Z)> { from };
            if (a == Station && b == Station) { Hall(way, from, to); return way; }
            var came = new Dictionary<int, int> { [a] = a };
            var open = new Queue<int>();
            open.Enqueue(a);
            while (open.TryDequeue(out int at) && at != b)
            {
                if (at == Station) { for (int i = M0; i <= M1; i++) if (Foot(i, Level, 0) is >= 0 and int f && came.TryAdd(f, at)) open.Enqueue(f); continue; }
                var (ci, cj, ck) = Cell(at);
                bool ramp = OnRamp(ci, cj, ck);
                if (ck == 0 && cj == Level && ci >= M0 && ci <= M1 && came.TryAdd(Station, at)) open.Enqueue(Station);
                foreach (var (di, dk) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
                {
                    int i = ci + di, k = ck + dk, j = cj;
                    if (!Inside(i, j, k)) continue;
                    bool there = i is RampI or RampI + 1 && k >= RampK && k < RampK + RampRun;
                    if (ramp && !there) { if (dk == 0) continue; j = k < RampK ? Level : Lower; }
                    // (onto the ramp at either end of it only)
                    if (!ramp && there && !(dk == 1 && cj == Level && k == RampK || dk == -1 && cj == Lower && k == RampK + RampRun - 1)) { if (j >= Lower) continue; there = false; }
                    int n = there ? At(i, Lower, k) : Foot(i, j, k);
                    if (n < 0 || !there && Cell(n).J < cj - 2 && !ramp) continue;
                    if (came.TryAdd(n, at)) open.Enqueue(n);
                }
            }
            if (!came.ContainsKey(b)) return null;
            var back = new List<int>();
            for (int at = b; at != a; at = came[at]) back.Add(at);
            back.Add(a);
            back.Reverse();
            var mouth = (LiftX, StationY, Z0 - 0.6f);
            if (a == Station) { Hall(way, from, mouth); }
            for (int n = 0; n < back.Count; n++)
            {
                if (back[n] == Station) continue;
                // (a straight stretch is its two ends)
                if (n > 0 && n < back.Count - 1 && back[n - 1] != Station && back[n + 1] != Station)
                {
                    var (p, q, r) = (Place(back[n - 1]), Place(back[n]), Place(back[n + 1]));
                    if (MathF.Abs(q.X - p.X - (r.X - q.X)) < 0.01f && MathF.Abs(q.Z - p.Z - (r.Z - q.Z)) < 0.01f && MathF.Abs(q.Y - p.Y - (r.Y - q.Y)) < 0.01f) continue;
                }
                way.Add(Place(back[n]));
            }
            if (b == Station) Hall(way, mouth, to);
            way.Add(to);
            return way;
        }

        /// <summary>Through the station: into the cage and out of it by its open side.</summary>
        static void Hall(List<(float X, float Y, float Z)> way, (float X, float Y, float Z) from, (float X, float Y, float Z) to)
        {
            const float before = LiftZ + ShaftHalf + 1.4f;
            bool Behind((float X, float Y, float Z) p) => p.Z < before;
            if (way.Count == 0 || way[^1] != from) way.Add(from);
            if (Behind(from) != Behind(to)) way.Add((LiftX, StationY, before));
            way.Add(to);
        }
    }
}
