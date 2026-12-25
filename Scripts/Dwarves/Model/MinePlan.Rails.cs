// The rails in the mine. The dwarves' own lie from the station through the galleries of all three levels and down the ramps (Main,
// Crossing); in whatever is dug they lay themselves: every tunnel has its track, joined to theirs, so from anywhere there is a way to
// ride back to the lift (Home). All of it follows from which blocks are gone, so there is nothing to send or to save.
//
// How: from the galleries on, every floor that was dug knows the shortest way back (net). The ends that lie farthest get a track first,
// all along that way; what lies beside one needs none of its own, so a wide room does not fill up with rails. Engine-free.
using System;
using System.Collections.Generic;

namespace Hearthwick.Dwarves.Model
{
    /// <summary>A piece of track in a block that was dug: from the side the way home goes by to another (0 +x, 1 -x, 2 +z, 3 -z), -1: it ends
    /// there. Joins: the piece from that side on through the gallery, onto the dwarves' rails.</summary>
    public readonly record struct MineRail(int Cell, int Home, int Out, bool Joins);

    /// <summary>A way along the rails (the city's frame): its points, close together, and how far along each lies.</summary>
    public sealed class MineWay
    {
        public readonly List<(float X, float Y, float Z)> Points = new();
        readonly List<float> far = new();
        public float Length => far.Count == 0 ? 0f : far[^1];

        public void Add(float x, float y, float z)
        {
            if (Points.Count == 0) { Points.Add((x, y, z)); far.Add(0f); return; }
            var (a, b, c) = Points[^1];
            float d = MathF.Sqrt((x - a) * (x - a) + (y - b) * (y - b) + (z - c) * (z - c));
            if (d < 1e-3f) return;
            Points.Add((x, y, z)); far.Add(far[^1] + d);
        }

        public (float X, float Y, float Z) At(float s)
        {
            if (s <= 0f || Points.Count < 2) return Points[0];
            if (s >= Length) return Points[^1];
            int i = far.BinarySearch(s);
            if (i < 0) i = ~i;
            if (i == 0) return Points[0];
            var (a, b) = (Points[i - 1], Points[i]);
            float t = (s - far[i - 1]) / (far[i] - far[i - 1]);
            return (a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }

        /// <summary>The same way, the other way round.</summary>
        public MineWay Back() { var w = new MineWay(); for (int i = Points.Count - 1; i >= 0; i--) w.Add(Points[i].X, Points[i].Y, Points[i].Z); return w; }

        /// <summary>From the start of one way home to the start of another: along the first to where they meet, back up the other.</summary>
        public static MineWay Between(MineWay a, MineWay b)
        {
            float s = 0f, most = Math.Min(a.Length, b.Length);
            for (; s < most; s += 0.25f)
            {
                var (p, q) = (a.At(a.Length - s - 0.25f), b.At(b.Length - s - 0.25f));
                if (MathF.Abs(p.X - q.X) + MathF.Abs(p.Y - q.Y) + MathF.Abs(p.Z - q.Z) > 0.12f) break;
            }
            s = Math.Min(s, most);
            var w = new MineWay();
            for (int i = 0; i < a.Points.Count && a.far[i] < a.Length - s; i++) w.Add(a.Points[i].X, a.Points[i].Y, a.Points[i].Z);
            var m = a.At(a.Length - s); w.Add(m.X, m.Y, m.Z);
            for (int i = b.Points.Count - 1; i >= 0; i--) if (b.far[i] < b.Length - s) w.Add(b.Points[i].X, b.Points[i].Y, b.Points[i].Z);
            return w;
        }
    }

    public sealed partial class MinePlan
    {
        /// <summary>Where the rails end before the lift, and at the far end of the deepest gallery; how wide the dwarves' own turn.</summary>
        public const float RailZ0 = -1.4f, RailZ1 = Z0 + 36.4f * B, Turn = 1.5f;
        const float Grain = 0.25f;
        static readonly (int I, int K)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        /// <summary>The middle of the gallery that crosses on a level (z), and how far its rails run (x).</summary>
        public static (float Z, float X0, float X1) Crossing(int f) => (Z0 + (Cross[f].K + 1) * B, X0 + Cross[f].I0 * B + 0.3f, X0 + (Cross[f].I1 + 1) * B - 0.3f);
        public static float FloorY(int f) => Y0 + Floors[f] * B;

        static void Straight(MineWay w, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            float d = MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0) + (z1 - z0) * (z1 - z0));
            int n = Math.Max(1, (int)MathF.Ceiling(d / Grain));
            for (int i = 0; i <= n; i++) { float t = i / (float)n; w.Add(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t); }
        }
        /// <summary>A quarter of a circle from one point to another, setting off along x or along z.</summary>
        static void Arc(MineWay w, float x0, float z0, float x1, float z1, float y, bool alongX)
        {
            int n = 8;
            for (int i = 0; i <= n; i++)
            {
                float a = MathF.PI / 2f * i / n, s = MathF.Sin(a), c = 1f - MathF.Cos(a);
                w.Add(x0 + (x1 - x0) * (alongX ? s : c), y, z0 + (z1 - z0) * (alongX ? c : s));
            }
        }

        /// <summary>Along the main line from a place on it to the lift.</summary>
        static void Main(MineWay w, float z)
        {
            float at = z;
            for (int r = Ramps.Length - 1; r >= 0; r--)
                foreach (float edge in new[] { Ramps[r].Z1, Ramps[r].Z0 }) if (at > edge) { Straight(w, RampX, RampAt(at), at, RampX, RampAt(edge), edge); at = edge; }
            Straight(w, RampX, StationY, at, RampX, StationY, RailZ0);
        }
        /// <summary>Along a crossing gallery's rails to the main line, round the bend, and to the lift.</summary>
        static void Over(MineWay w, int f, float x)
        {
            float y = FloorY(f), z = Crossing(f).Z, s = MathF.Sign(x - RampX);
            Straight(w, x, y, z, RampX + s * Turn, y, z);
            Arc(w, RampX + s * Turn, z, RampX, z - Turn, y, true);
            Main(w, z - Turn);
        }

        /// <summary>The dwarves' own rails, from the station's mouth on: the main line, what crosses it, the bends between them.</summary>
        public static IEnumerable<MineWay> DwarvenRails()
        {
            var main = new MineWay();
            float at = Z0;
            foreach (var r in Ramps) { Straight(main, RampX, RampAt(at), at, RampX, r.Y0, r.Z0); Straight(main, RampX, r.Y0, r.Z0, RampX, r.Y1, r.Z1); at = r.Z1; }
            Straight(main, RampX, RampAt(at), at, RampX, FloorY(Floors.Length - 1), RailZ1);
            yield return main;
            for (int f = 0; f < Floors.Length; f++)
            {
                var (z, x0, x1) = Crossing(f);
                var over = new MineWay();
                Straight(over, x0, FloorY(f), z, x1, FloorY(f), z);
                yield return over;
                foreach (int s in new[] { -1, 1 }) { var bend = new MineWay(); Arc(bend, RampX + s * Turn, z, RampX, z - Turn, FloorY(f), true); yield return bend; }
            }
        }

        /// <summary>Is a cell part of the dwarves' own galleries on a level (not of a ramp)?</summary>
        static bool Gallery(int f, int i, int k)
            => k >= Chamber[f].K0 && k <= Chamber[f].K1 && i >= M0 - 1 && i <= M1 + 1 || k >= Cross[f].K && k <= Cross[f].K + 1 && i >= Cross[f].I0 && i <= Cross[f].I1 || f == 0 && k < Chamber[0].K0 && i >= M0 && i <= M1;

        /// <summary>From a dug cell's side into the gallery beyond it, onto the dwarves' rails and to the lift. only: just as far as onto the rails.</summary>
        static void Join(MineWay w, int f, int i, int k, int dir, bool only = false)
        {
            var (di, dk) = Dirs[dir];
            float y = FloorY(f), x = X0 + (i + 0.5f) * B, z = Z0 + (k + 0.5f) * B, over = Crossing(f).Z;
            bool cross = k == Cross[f].K || k == Cross[f].K + 1;
            if (di != 0 && cross)
            {
                // (at the end of a crossing gallery, whose rails lie half a block over)
                float x0 = x + di * B * 0.5f, run = 2.6f;
                for (int n = 0; n <= 10; n++) { float t = n / 10f; w.Add(x0 + di * run * t, y, z + (over - z) * t * t * (3f - 2f * t)); }
                if (!only) Over(w, f, x0 + di * run);
            }
            else if (di != 0)
            {
                float s = -di;
                Straight(w, x + di * B * 0.5f, y, z, RampX + s * Turn, y, z);
                Arc(w, RampX + s * Turn, z, RampX, z - Turn, y, true);
                if (!only) Main(w, z - Turn);
            }
            else
            {
                float s = MathF.Sign(x - RampX), z0 = z + dk * B * 0.5f, z1 = z0 + dk * Turn;
                Arc(w, x, z0, x - s * Turn, z1, y, false);
                if (MathF.Abs(z1 - over) < 0.01f && i is < M0 - 1 or > M1 + 1) { if (!only) Over(w, f, x - s * Turn); return; }
                Straight(w, x - s * Turn, y, z1, RampX + s * Turn, y, z1);
                Arc(w, RampX + s * Turn, z1, RampX, z1 - Turn, y, true);
                if (!only) Main(w, z1 - Turn);
            }
        }

        // ---- what lies in what was dug

        int railed = -1;
        /// <summary>For every floor cell (level, k, i): how far it is home, which side that way goes by, whether a gallery lies there, whether it has rails.</summary>
        float[] away; sbyte[] homeward; bool[] joins, laid;
        readonly List<MineRail> rails = new();

        static int Spot(int f, int i, int k) => (f * NZ + k) * NX + i;
        bool Dug(int f, int i, int k) => Inside(i, 0, k) && IsDug(At(i, Floors[f], k));

        /// <summary>The track in what was dug, as it is now.</summary>
        public IReadOnlyList<MineRail> Rails { get { Lay(); return rails; } }

        void Lay()
        {
            if (railed == Revision) return;
            railed = Revision;
            int n = Floors.Length * NZ * NX;
            away ??= new float[n]; homeward ??= new sbyte[n]; joins ??= new bool[n]; laid ??= new bool[n];
            Array.Fill(away, float.MaxValue); Array.Fill(homeward, (sbyte)-1); Array.Clear(joins); Array.Clear(laid);
            rails.Clear();
            if (Taken == 0) return;
            var next = new PriorityQueue<int, float>();
            var floors = new List<int>();
            for (int f = 0; f < Floors.Length; f++)
                for (int k = 1; k < NZ - 1; k++)
                    for (int i = 1; i < NX - 1; i++)
                    {
                        if (!Dug(f, i, k)) continue;
                        int at = Spot(f, i, k);
                        floors.Add(at);
                        for (int d = 0; d < 4; d++)
                        {
                            int a = i + Dirs[d].I, c = k + Dirs[d].K;
                            if (!Gallery(f, a, c)) continue;
                            float far = MathF.Abs(X0 + (i + 0.5f) * B - RampX) + Z0 + (k + 0.5f) * B;
                            if (far >= away[at]) continue;
                            away[at] = far; homeward[at] = (sbyte)d; joins[at] = true;
                        }
                        if (joins[at]) next.Enqueue(at, away[at]);
                    }
            while (next.TryDequeue(out int at, out float far))
            {
                if (far > away[at]) continue;
                int f = at / (NX * NZ), k = at / NX % NZ, i = at % NX;
                for (int d = 0; d < 4; d++)
                {
                    int a = i + Dirs[d].I, c = k + Dirs[d].K;
                    if (!Dug(f, a, c)) continue;
                    // (straight on rather than round a corner)
                    float to = far + B + (homeward[at] == (d ^ 1) ? 0f : 0.3f);
                    int o = Spot(f, a, c);
                    if (to >= away[o] - 1e-3f) continue;
                    away[o] = to; homeward[o] = (sbyte)(d ^ 1); joins[o] = false;
                    next.Enqueue(o, to);
                }
            }
            floors.RemoveAll(at => homeward[at] < 0);
            floors.Sort((a, b) => away[a] != away[b] ? away[b].CompareTo(away[a]) : a.CompareTo(b));
            var outs = new Dictionary<int, int>();   // (a bit for every side a track comes in by)
            foreach (int end in floors)
            {
                if (Near(end) >= 0) continue;
                for (int at = end; !laid[at];)
                {
                    laid[at] = true;
                    if (joins[at]) break;
                    int to = Beyond(at), side = 1 << (homeward[at] ^ 1);
                    outs[to] = outs.GetValueOrDefault(to) | side;
                    at = to;
                }
            }
            foreach (int at in floors)
            {
                if (!laid[at]) continue;
                int f = at / (NX * NZ), cell = At(at % NX, Floors[f], at / NX % NZ), h = homeward[at], o = outs.GetValueOrDefault(at);
                if (joins[at]) rails.Add(new(cell, h, -1, true));
                if (o == 0) rails.Add(new(cell, h, -1, false));
                for (int d = 0; d < 4; d++) if ((o >> d & 1) != 0) rails.Add(new(cell, h, d, false));
            }
        }

        int Beyond(int at) { int f = at / (NX * NZ), k = at / NX % NZ, i = at % NX, d = homeward[at]; return Spot(f, i + Dirs[d].I, k + Dirs[d].K); }

        /// <summary>The floor with rails at or beside a cell, -1: none.</summary>
        int Near(int at)
        {
            if (laid[at]) return at;
            int f = at / (NX * NZ), k = at / NX % NZ, i = at % NX;
            for (int d = 0; d < 4; d++) if (Dug(f, i + Dirs[d].I, k + Dirs[d].K) && laid[Spot(f, i + Dirs[d].I, k + Dirs[d].K)]) return Spot(f, i + Dirs[d].I, k + Dirs[d].K);
            foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 })
                if (Dug(f, i + a, k + c) && laid[Spot(f, i + a, k + c)] && (Dug(f, i + a, k) || Dug(f, i, k + c))) return Spot(f, i + a, k + c);
            return -1;
        }

        /// <summary>The points of a piece of track (the city's frame).</summary>
        public static MineWay Track(MineRail r)
        {
            var w = new MineWay();
            var (i, j, k) = Cell(r.Cell);
            int f = Array.IndexOf(Floors, j);
            if (r.Joins) Join(w, f, i, k, r.Home, true);
            else Through(w, f, i, k, r.Out, r.Home);
            return w;
        }

        /// <summary>Through a cell, in by one side (-1: from its middle) and out by another.</summary>
        static void Through(MineWay w, int f, int i, int k, int from, int to)
        {
            float x = X0 + (i + 0.5f) * B, y = FloorY(f), z = Z0 + (k + 0.5f) * B, h = B * 0.5f;
            var (oi, ok) = Dirs[to];
            if (from < 0 || from == to) { Straight(w, x, y, z, x + oi * h, y, z + ok * h); return; }
            var (ii, ik) = Dirs[from];
            if (from == (to ^ 1)) Straight(w, x + ii * h, y, z + ik * h, x + oi * h, y, z + ok * h);
            else Arc(w, x + ii * h, z + ik * h, x + oi * h, z + ok * h, y, ii != 0);
        }

        /// <summary>The way along the rails from where somebody is to the lift; null: no rails there (in the lift, on a ledge nobody dug down from).</summary>
        public MineWay Home(float x, float y, float z)
        {
            if (z < RailZ0) return null;
            var w = new MineWay();
            if (z < Z0 || MathF.Abs(x - RampX) < 2f * B && MathF.Abs(y - RampAt(z)) < 1.6f && OnRamp(z)) { Main(w, Math.Max(z, RailZ0)); return w; }
            int f = -1;
            for (int n = 0; n < Floors.Length; n++) if (y > FloorY(n) - 0.6f && y < FloorY(n) + 2f * B) { f = n; break; }
            var (i, _, k) = CellAt(x, y, z);
            if (f < 0 || !Inside(i, 0, k)) return null;
            if (Gallery(f, i, k))
            {
                var (cz, x0, x1) = Crossing(f);
                float side = MathF.Abs(x - RampX), over = MathF.Abs(z - cz);
                if (side >= Turn && (over < side || i < M0 - 1 || i > M1 + 1) && (f > 0 || k >= Chamber[0].K0)) Over(w, f, Math.Clamp(x, x0, x1)); else Main(w, Math.Min(z, RailZ1));
                return w;
            }
            Lay();
            int at = -1;
            if (Dug(f, i, k)) at = Near(Spot(f, i, k));
            // (on a ledge: down beside it)
            else for (int d = 0; d < 4 && at < 0; d++) if (Dug(f, i + Dirs[d].I, k + Dirs[d].K) && Air(i, Floors[f] + 1, k)) at = Near(Spot(f, i + Dirs[d].I, k + Dirs[d].K));
            for (int from = -1; at >= 0;)
            {
                int a = at % NX, c = at / NX % NZ, h = homeward[at];
                Through(w, f, a, c, from, h);
                if (joins[at]) { Join(w, f, a, c, h); break; }
                at = Beyond(at);
                from = h ^ 1;
            }
            return w.Points.Count == 0 ? null : w;
        }
        static bool OnRamp(float z) { foreach (var r in Ramps) if (z >= r.Z0 && z <= r.Z1) return true; return false; }
    }
}
