// The cable car's line (CableCar/CableCarFeature.cs draws it and rides it): a ropeway from the valley up to the highest
// summit of the mountains. Two cabins hang from two track ropes Gauge apart, one going up while the other comes down,
// between a station on a stone plinth at the foot of the mountains' wall and a station on stilts beside the summit;
// timber towers carry the ropes wherever the cabins would otherwise come too near the rock.
//
// Engine-free and a pure function of the seed and the generated ground (the heights plots stamped in are looked past:
// Pristine), so every game finds the same line. Where the cabins are is a function of the shared clock (Cabin), like
// the fish: nothing of it is sent or saved.
//
// Where it goes: the valley station stands on fairly level, dry ground just in front of the wall, clear of anything the
// seed laid out and of the storm, as near a road as it can be while the line stays short; the summit station stands on
// the line from it to the summit, its back door opening onto the summit's flat top. Towers are put up greedily: from
// each support the rope runs as far up the line as it can while the cabins under it keep Clear above the ground.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.CableCar
{
    /// <summary>A tower of the line: where it stands, the ground at its middle, and how high the ropes cross it.</summary>
    public sealed class CableTower
    {
        public int Index;
        /// <summary>Metres along the line from the valley station's middle.</summary>
        public float Along;
        public P2 At;
        public float Ground, Top;
        public float Height => Top - Ground;
    }

    /// <summary>Where a cabin is at a moment: along the line, how fast (+ up), whether it waits at a station.</summary>
    public struct CabinState
    {
        public float Along, Speed, Accel;
        /// <summary>The station it waits at (0 the valley's, 1 the summit's), or -1 while it travels.</summary>
        public int Dock;
        /// <summary>Seconds until it leaves (docked) or until it docks (travelling).</summary>
        public float Left;
        /// <summary>Travelling up (or, docked, about to go up).</summary>
        public bool Up;
    }

    public sealed class CableLine
    {
        /// <summary>The two track ropes stand this far apart; a cabin's floor hangs Hang under its rope (and a station's
        /// platform lies Hang under the ropes in it).</summary>
        public const float Gauge = 6f, Hang = 4.6f;
        /// <summary>A station's hall: half its width (across the line) and half its length (along it).</summary>
        public const float HallHalfW = 5.2f, HallHalfL = 6f;
        /// <summary>How far above the ground a cabin's bottom stays out on the line, the towers' heights, the longest
        /// span, and how far a rope sags for a metre of span (at its middle, a quarter of it).</summary>
        public const float Clear = 4f, MinTower = 10f, MaxTower = 40f, MaxSpan = 440f, Sag = 0.024f;
        /// <summary>The cabins' top speed and how quickly they get there (metres along the line), and how long they wait
        /// at a station.</summary>
        public const float Speed = 11f, Accel = 0.7f, Dwell = 16f;
        /// <summary>A cabin's bottom is this far under its floor.</summary>
        public const float CabinBelow = 0.3f;

        /// <summary>The stations' middles, and the unit vector along the line (from the valley up).</summary>
        public P2 Bottom, Top, Dir;
        public float Length;
        /// <summary>The platforms' heights.</summary>
        public float BottomFloor, TopFloor;
        public Peak Peak;
        public readonly List<CableTower> Towers = new();
        /// <summary>The way to the valley station: from the nearest road to the foot of its steps (the trees and the
        /// world's dressing keep off it, so a lane runs through the woods to it).</summary>
        public readonly List<P2> Approach = new();
        /// <summary>Where the ropes rest: the stations' mouths and the towers' saddles (along, height).</summary>
        readonly List<(float S, float Y)> supports = new();
        public IReadOnlyList<(float S, float Y)> Supports => supports;
        /// <summary>Seconds a trip takes, from one station's middle to the other's.</summary>
        public float Travel { get; private set; }
        public double Period => 2.0 * (Travel + Dwell);
        public P2 Right => Dir.Right;
        public float MouthBottom => HallHalfL;
        public float MouthTop => Length - HallHalfL;
        /// <summary>Which track rope a cabin runs on: -1 left of the way up, 1 right.</summary>
        public static int SideOf(int cabin) => cabin == 0 ? -1 : 1;

        // ------------------------------------------------------------------ where things are

        /// <summary>The point of the line s metres along from the valley station's middle, on a rope's side (-1, 1) or
        /// in the middle (0).</summary>
        public P2 At(float s, int side = 0) => Bottom + Dir * s + Right * (side * Gauge * 0.5f);

        /// <summary>How high the ropes run s metres along: level through the stations, straight with a sag between the
        /// supports.</summary>
        public float RopeY(float s)
        {
            if (s <= supports[0].S) return supports[0].Y;
            if (s >= supports[^1].S) return supports[^1].Y;
            int i = SpanAt(s);
            var (a, b) = (supports[i], supports[i + 1]);
            float L = b.S - a.S, u = (s - a.S) / L;
            return a.Y + (b.Y - a.Y) * u - 4f * Sag * L * u * (1f - u);
        }

        /// <summary>How steeply the ropes rise s metres along (height per metre).</summary>
        public float RopeSlope(float s)
        {
            if (s <= supports[0].S || s >= supports[^1].S) return 0f;
            int i = SpanAt(s);
            var (a, b) = (supports[i], supports[i + 1]);
            float L = b.S - a.S, u = (s - a.S) / L;
            return (b.Y - a.Y) / L - 4f * Sag * (1f - 2f * u);
        }

        int SpanAt(float s)
        {
            int i = 0;
            while (i < supports.Count - 2 && s > supports[i + 1].S) i++;
            return i;
        }

        /// <summary>Is p (grown by r) on the line's stations or under a tower? (Plots and the world's dressing keep off.)</summary>
        public bool Blocks(P2 p, float r)
        {
            foreach (var (c, cr) in Footprints()) if ((p - c).Length < cr + r) return true;
            return false;
        }

        /// <summary>Circles over everything the line stands on the ground with: the stations (with the valley station's
        /// steps) and the towers' feet.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            float hall = MathF.Sqrt(HallHalfW * HallHalfW + HallHalfL * HallHalfL) + 0.6f;
            yield return (Bottom, hall);
            yield return (Bottom - Dir * (HallHalfL + 2.5f), 3f);
            yield return (Top, hall);
            foreach (var t in Towers) yield return (t.At, TowerSpread(t.Height) + 1.2f);
        }

        /// <summary>What is kept clear round the line besides its Footprints: a clearing round the valley station and the
        /// lane to it from the road.</summary>
        public IEnumerable<(P2 C, float R)> Clearings()
        {
            yield return (Bottom, MathF.Sqrt(HallHalfW * HallHalfW + HallHalfL * HallHalfL) + 7f);
            for (int i = 0; i + 1 < Approach.Count; i++)
            {
                var a = Approach[i]; var b = Approach[i + 1];
                int n = Math.Max(1, (int)((b - a).Length / 3f));
                for (int k = 0; k <= n; k++) yield return (a + (b - a) * ((float)k / n), 2.6f);
            }
        }

        /// <summary>How far a tower's legs stand out from its middle at the foot, across the line (and along it).</summary>
        public static float TowerSpread(float h) => 1.4f + 0.07f * h;
        public static float TowerSpreadAlong(float h) => 1.0f + 0.04f * h;

        // ------------------------------------------------------------------ the cabins on the clock

        /// <summary>How far a trip has come after tau seconds of it (a gentle start, the top speed, a gentle stop).</summary>
        public float Move(float tau, out float speed, out float accel)
        {
            float D = Length, tAcc = Speed / Accel, dAcc = 0.5f * Accel * tAcc * tAcc;
            float v = Speed;
            if (2f * dAcc > D) { tAcc = MathF.Sqrt(D / Accel); v = Accel * tAcc; dAcc = D * 0.5f; }
            float cruise = (D - 2f * dAcc) / v, total = 2f * tAcc + cruise;
            tau = Math.Clamp(tau, 0f, total);
            if (tau < tAcc) { speed = Accel * tau; accel = Accel; return 0.5f * Accel * tau * tau; }
            if (tau < tAcc + cruise) { speed = v; accel = 0f; return dAcc + v * (tau - tAcc); }
            float r = total - tau;
            speed = Accel * r; accel = -Accel;
            return D - 0.5f * Accel * r * r;
        }

        float TripTime()
        {
            float tAcc = Speed / Accel, dAcc = 0.5f * Accel * tAcc * tAcc;
            if (2f * dAcc > Length) return 2f * MathF.Sqrt(Length / Accel);
            return 2f * tAcc + (Length - 2f * dAcc) / Speed;
        }

        /// <summary>Where cabin 0 or 1 is at clock t (seconds). A cycle: waiting at the valley station, up, waiting at the
        /// summit, down; cabin 1 is half a cycle behind cabin 0, so it is at the summit while cabin 0 is in the valley.</summary>
        public CabinState Cabin(int k, double t)
        {
            double P = Period, p = ((t % P) + P) % P;
            if (k == 1) p = (p + P * 0.5) % P;
            float T = Travel, D = Dwell;
            var c = new CabinState();
            if (p < D) { c.Along = 0f; c.Dock = 0; c.Left = (float)(D - p); c.Up = true; }
            else if (p < D + T)
            {
                c.Along = Move((float)(p - D), out c.Speed, out c.Accel); c.Dock = -1; c.Left = (float)(D + T - p); c.Up = true;
            }
            else if (p < 2 * D + T) { c.Along = Length; c.Dock = 1; c.Left = (float)(2 * D + T - p); c.Up = false; }
            else
            {
                float s = Move((float)(p - 2 * D - T), out float v, out float a);
                c.Along = Length - s; c.Speed = -v; c.Accel = -a; c.Dock = -1; c.Left = (float)(P - p); c.Up = false;
            }
            return c;
        }

        /// <summary>Seconds until a cabin waits at this station (0: one waits there now), and which.</summary>
        public float Due(int station, double t, out int cabin)
        {
            float best = float.MaxValue; cabin = 0;
            double P = Period;
            for (int k = 0; k < 2; k++)
            {
                double p = ((t % P) + P) % P;
                if (k == 1) p = (p + P * 0.5) % P;
                double start = station == 0 ? 0.0 : Travel + Dwell;
                double wait = p >= start && p < start + Dwell ? 0.0 : ((start - p) % P + P) % P;
                if (wait < best) { best = (float)wait; cabin = k; }
            }
            return best;
        }

        // ------------------------------------------------------------------ laying it out

        static CableLine cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The line of this world (laid out on first use; null if the seed leaves no room for one).</summary>
        public static CableLine Get(Heightfield hf)
        {
            if (cachedFor.Hf == hf && cachedFor.Seed == WorldLayout.Seed) return cached;
            cached = Plan(hf);
            cachedFor = (WorldLayout.Seed, hf);
            return cached;
        }

        /// <summary>The line of the world Get last laid out (null before that).</summary>
        public static CableLine Current => cached;

        /// <summary>The generated ground (not what plots stamped in).</summary>
        static float Ground(Heightfield hf, float x, float z)
        {
            if (hf.Pristine.Count == 0) return hf.Height(x, z);
            float fx = (x + WorldLayout.HalfSize) / WorldLayout.Cell, fz = (z - WorldLayout.MinZ) / WorldLayout.Cell;
            int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
            float tx = fx - ix, tz = fz - iz;
            float S(int i, int j)
            {
                int k = Math.Clamp(j, 0, hf.NZ - 1) * hf.NX + Math.Clamp(i, 0, hf.NX - 1);
                return hf.Pristine.TryGetValue(k, out float h) ? h : hf.H[k];
            }
            float h00 = S(ix, iz), h10 = S(ix + 1, iz), h01 = S(ix, iz + 1), h11 = S(ix + 1, iz + 1);
            if (tx >= tz) return h00 + (h10 - h00) * tx + (h11 - h10) * tz;
            return h00 + (h11 - h01) * tx + (h01 - h00) * tz;
        }

        static float Steep(Heightfield hf, float x, float z)
        {
            const float e = 1.5f;
            float gx = (Ground(hf, x + e, z) - Ground(hf, x - e, z)) / (2 * e), gz = (Ground(hf, x, z + e) - Ground(hf, x, z - e)) / (2 * e);
            return MathF.Atan(MathF.Sqrt(gx * gx + gz * gz)) * (180f / MathF.PI);
        }

        /// <summary>What a laid-out line was tried and rejected for (the tests print it).</summary>
        public static string Report = "";

        static CableLine Plan(Heightfield hf)
        {
            Report = "";
            if (WorldLayout.Peaks.Count == 0) { Report = "no peaks"; return null; }
            var peak = WorldLayout.Peaks[0];
            var summit = peak.At;
            // the roads, every 8 m, to see how near a road a site is
            var roadPts = new List<P2>();
            foreach (var r in WorldLayout.Roads)
                for (int i = 0; i + 1 < r.Points.Count; i++)
                {
                    var a = r.Points[i]; var b = r.Points[i + 1];
                    int n = Math.Max(1, (int)((b - a).Length / 8f));
                    for (int k = 0; k < n; k++) roadPts.Add(a + (b - a) * ((float)k / n));
                }
            float RoadDist(P2 p)
            {
                float best = float.MaxValue;
                foreach (var q in roadPts) { float dx = q.X - p.X, dz = q.Z - p.Z, d = dx * dx + dz * dz; if (d < best) best = d; }
                return MathF.Sqrt(best);
            }
            // the valley station's sites: in front of the wall, level, dry, clear of everything
            var sites = new List<(float Score, P2 At, float Lo, float Hi)>();
            for (float x = -WorldLayout.HalfSize + 140f; x <= WorldLayout.HalfSize - 140f; x += 8f)
            {
                float front = WorldLayout.MountainFront(x);
                for (float z = front + 18f; z <= front + 190f; z += 8f)
                {
                    var p = new P2(x, z);
                    if ((summit - p).Length > 1300f) continue;
                    var site = Site(hf, p, (summit - p).Normalized, out float lo, out float hi);
                    if (!site || OverHold(p, summit)) continue;
                    float score = (summit - p).Length + 1.1f * MathF.Min(RoadDist(p), 600f) + 8f * (hi - lo);
                    sites.Add((score, p, lo, hi));
                }
            }
            sites.Sort((a, b) => a.Score.CompareTo(b.Score));
            int tried = 0;
            string first = null;
            foreach (var s in sites)
            {
                if (++tried > 160) break;
                why = "too short";
                var line = Route(hf, peak, s.At, s.Hi);
                first ??= $"the best site ({s.At.X:0}, {s.At.Z:0}): {why}";
                if (line != null)
                {
                    // the lane: from the foot of the steps straight to the nearest bit of road
                    var foot = line.Bottom - line.Dir * (HallHalfL + 4f);
                    P2 best = foot; float bd = float.MaxValue;
                    foreach (var q in roadPts) { float d = (q - foot).Length; if (d < bd) { bd = d; best = q; } }
                    line.Approach.Add(foot);
                    if (bd < 400f) line.Approach.Add(best);
                    Report = $"site {tried} of {sites.Count}";
                    return line;
                }
            }
            Report = $"no line: {sites.Count} sites, {tried} tried; {first}";
            return null;
        }

        /// <summary>Would a line from p to the summit run over the dwarves' hold?</summary>
        static bool OverHold(P2 p, P2 summit)
        {
            if (WorldLayout.Hold is not DwarfHold h) return false;
            var d = summit - p;
            float t = Math.Clamp(((h.At.X - p.X) * d.X + (h.At.Z - p.Z) * d.Z) / (d.X * d.X + d.Z * d.Z), 0f, 1f);
            return h.Near(p.X + d.X * t, p.Z + d.Z * t, 6f);
        }

        /// <summary>May the valley station stand at p (its mouth toward dir)? lo and hi: the ground under it.</summary>
        static bool Site(Heightfield hf, P2 p, P2 dir, out float lo, out float hi)
        {
            lo = float.MaxValue; hi = float.MinValue;
            if (!WorldLayout.Inside(p.X, p.Z, 120f)) return false;
            if (WorldLayout.LaidOutDist(p.X, p.Z) < 22f || WorldLayout.Hold?.Near(p.X, p.Z, 20f) == true) return false;
            var right = dir.Right;
            for (int j = -2; j <= 2; j++)
                for (int i = -2; i <= 2; i++)
                {
                    // (the hall and, behind it, its steps)
                    var q = p + right * (i * (HallHalfW + 0.6f) / 2f) + dir * (j * (HallHalfL + (j < 0 ? 3.5f : 0.6f)) / 2f);
                    if (WorldLayout.Into(q.X, q.Z) > -14f || WorldLayout.Storm(q.X, q.Z) > 0f) return false;
                    if (!float.IsNaN(hf.WaterAt(q.X, q.Z))) return false;
                    float h = Ground(hf, q.X, q.Z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                }
            if (hi - lo > 2.2f || lo < 1.5f) return false;
            if (WorldLayout.RoadEdgeDist(p) < 12f || WorldLayout.RiverEdgeDist(p) < 12f) return false;
            if (WorldLayout.NearestLot(p, out float ld) != null && ld < 18f) return false;
            if (WorldLayout.FieldAt(p, 10f) != null || WorldLayout.SiteAt(p, 10f) != null) return false;
            if (WorldLayout.RailSide(p, out float rd, out _, out _) && rd < 20f) return false;
            return true;
        }

        /// <summary>The line from a valley station at b (ground up to hi under it) to the summit of peak, or null if the
        /// towers it would need are not there to be had.</summary>
        static CableLine Route(Heightfield hf, Peak peak, P2 b, float hi)
        {
            var summit = peak.At;
            var dir = (summit - b).Normalized;
            var line = new CableLine { Bottom = b, Dir = dir, Peak = peak, BottomFloor = hi + 0.45f };
            // the summit station: its back door on the summit's flat top, its hall over the drop toward the valley
            line.Top = summit - dir * (WorldLayout.SummitRadius - 1.5f + HallHalfL);
            line.TopFloor = Ground(hf, summit.X, summit.Z) + 0.2f;
            line.Length = (line.Top - b).Length;
            if (line.Length < 120f) return null;
            // the ground under the cabins' way, every 2 m: the highest across both ropes and a cabin's width past them
            const float step = 2f;
            int n = (int)(line.Length / step) + 1;
            var g = new float[n];
            for (int i = 0; i < n; i++)
            {
                float s = i * step, m = float.MinValue;
                for (int k = -2; k <= 2; k++)
                {
                    var q = line.At(s) + line.Right * (k * (Gauge * 0.5f + 1.6f) / 2f);
                    m = MathF.Max(m, Ground(hf, q.X, q.Z));
                }
                g[i] = m;
            }
            float mouthB = line.MouthBottom, mouthT = line.MouthTop;
            float yB = line.BottomFloor + Hang, yT = line.TopFloor + Hang;
            // does a span from (sa, ya) to (sb, yb) keep the cabins clear of the ground? (Clear out on the line, less
            // toward the stations, where they come down to the platforms.)
            bool SpanClear(float sa, float ya, float sb, float yb)
            {
                float L = sb - sa;
                for (int i = (int)MathF.Ceiling(sa / step); i < n && i * step <= sb; i++)
                {
                    float s = i * step, u = (s - sa) / L;
                    float y = ya + (yb - ya) * u - 4f * Sag * L * u * (1f - u);
                    float near = MathF.Min(s - mouthB, mouthT - s);
                    float need = near < 0f ? 0f : MathF.Min(Clear, 0.15f * near);
                    if (y - Hang - CabinBelow < g[i] + need) return false;
                }
                return true;
            }
            line.supports.Add((mouthB, yB));
            float cs = mouthB, cy = yB;
            while (!SpanClear(cs, cy, mouthT, yT) || mouthT - cs > MaxSpan * 1.6f)
            {
                if (line.Towers.Count >= 9) { why = "too many towers"; return null; }
                bool found = false;
                for (float sj = MathF.Min(cs + MaxSpan, mouthT - 8f); sj >= cs + 12f && !found; sj -= 3f)
                {
                    var at = line.At(sj);
                    if (!TowerSite(hf, line, at)) continue;
                    float gt = Ground(hf, at.X, at.Z);
                    // the lowest tower the rope reaches from the last support; one tall enough to reach the summit
                    // station from as well if there is one (near the top there is no room for another after it)
                    float pick = float.NaN;
                    for (float h = MinTower; h <= MaxTower; h += 2f)
                    {
                        if (!SpanClear(cs, cy, sj, gt + h)) continue;
                        if (float.IsNaN(pick)) pick = h;
                        if (SpanClear(sj, gt + h, mouthT, yT)) { pick = h; break; }
                    }
                    if (float.IsNaN(pick) || mouthT - sj < 22f && !SpanClear(sj, gt + pick, mouthT, yT)) continue;
                    line.Towers.Add(new CableTower { Index = line.Towers.Count, Along = sj, At = at, Ground = gt, Top = gt + pick });
                    line.supports.Add((sj, gt + pick));
                    cs = sj; cy = gt + pick; found = true;
                }
                if (!found) { why = $"stuck {cs:0} m along of {mouthT:0} (rope {cy:0} m)"; return null; }
            }
            line.supports.Add((mouthT, yT));
            line.Travel = line.TripTime();
            return line;
        }

        static string why;

        static bool TowerSite(Heightfield hf, CableLine line, P2 at)
        {
            if (!WorldLayout.Inside(at.X, at.Z, 40f) || WorldLayout.Storm(at.X, at.Z) > 0f || WorldLayout.Hold?.Near(at.X, at.Z, 8f) == true) return false;
            if (!float.IsNaN(hf.WaterAt(at.X, at.Z)) || Steep(hf, at.X, at.Z) > 50f) return false;
            if ((at - line.Peak.At).Length < WorldLayout.SummitRadius + 14f) return false;
            // (out in the valley, clear of what is laid out there)
            if (!WorldLayout.InMountains(at) && WorldLayout.LaidOutDist(at.X, at.Z) < 14f) return false;
            // the legs' feet: no wild step between them
            float lo = float.MaxValue, hi = float.MinValue;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    var q = at + line.Right * (sx * 3f) + line.Dir * (sz * 2f);
                    float h = Ground(hf, q.X, q.Z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                }
            return hi - lo < 12f;
        }
    }
}
