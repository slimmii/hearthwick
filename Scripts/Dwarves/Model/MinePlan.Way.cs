// The way from one place in the mine to another, for who finds their way there (Agents/Navigator.cs): over the floors of the galleries
// and of what was dug, down (never up) off a ledge, along the ramps, through the station. Engine-free; Tests/ModelTest walks it.
using System;
using System.Collections.Generic;

namespace Hearthwick.Dwarves.Model
{
    public sealed partial class MinePlan
    {
        /// <summary>The ramp a cell belongs to (what is over its planks), -1: none.</summary>
        static int RampOf(int i, int j, int k)
        {
            if (i is not (RampI or RampI + 1)) return -1;
            for (int r = 0; r < Ramps.Length; r++) if (k >= Ramps[r].K && k < Ramps[r].K + Ramps[r].Run && j >= Ramps[r].To && j <= Ramps[r].From + 2) return r;
            return -1;
        }
        /// <summary>The height of the way straight on from the station's mouth: along the galleries and down the ramps.</summary>
        public static float RampAt(float z)
        {
            float y = StationY;
            foreach (var r in Ramps) if (z > r.Z0) y = r.Y0 + (r.Y1 - r.Y0) * Math.Clamp((z - r.Z0) / (r.Z1 - r.Z0), 0f, 1f);
            return y;
        }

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
                if (RampOf(i, j, k) is >= 0 and int r) return At(i, Ramps[r].To, k);
                while (j > 0 && Air(i, j - 1, k)) j--;
                return At(i, j, k);
            }
            (float X, float Y, float Z) Place(int at)
            {
                var (i, j, k) = Cell(at);
                float x = X0 + (i + 0.5f) * B, z = Z0 + (k + 0.5f) * B;
                return RampOf(i, j, k) >= 0 ? (RampX, RampAt(z), z) : (x, Y0 + j * B, z);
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
                int ramp = RampOf(ci, cj, ck);
                if (ck == 0 && cj == Level && ci >= M0 && ci <= M1 && came.TryAdd(Station, at)) open.Enqueue(Station);
                foreach (var (di, dk) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
                {
                    int i = ci + di, k = ck + dk, j = cj;
                    if (!Inside(i, j, k)) continue;
                    // (off a ramp at either end of it only, and onto it)
                    if (ramp >= 0 && (i is not (RampI or RampI + 1) || k < Ramps[ramp].K || k >= Ramps[ramp].K + Ramps[ramp].Run)) { if (dk == 0) continue; j = k < Ramps[ramp].K ? Ramps[ramp].From : Ramps[ramp].To; }
                    int there = RampOf(i, j, k);
                    if (there >= 0 && there != ramp && !(dk == 1 && cj == Ramps[there].From && k == Ramps[there].K || dk == -1 && cj == Ramps[there].To && k == Ramps[there].K + Ramps[there].Run - 1)) continue;
                    int n = there >= 0 ? At(i, Ramps[there].To, k) : Foot(i, j, k);
                    if (n < 0) continue;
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
