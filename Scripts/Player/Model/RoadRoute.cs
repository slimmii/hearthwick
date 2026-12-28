// The way along the roads for whoever runs or rides on by themselves (engine-free; Player/AutoRunFeature.cs): from where they are, the
// way they face, on along the road's middle, at its end into the road that goes on from there, round the wells and the statue
// in the middle of it. Where another road goes off there is a fork: the way is straight on unless they say left or right (Take).
// It is laid out some way ahead as one goes, a point a metre; who follows it heads for a point a little ahead (Target).
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Player.Model
{
    public sealed class RoadRoute
    {
        /// <summary>A road to take: which, from how far along, up or down its length.</summary>
        public readonly record struct Way(int Road, float S, int Dir);

        /// <summary>A place where another road goes off, to the left or the right (null: none does) of the way there.</summary>
        public sealed class Fork
        {
            /// <summary>The route's point it is at (counted from its start, also once those behind are gone).</summary>
            public int At;
            public Way? Left, Right, Ahead;
            /// <summary>The way it goes on now: -1 left, 1 right, 0 as it comes.</summary>
            public int Taken;
        }

        /// <summary>How far ahead the way is laid out (m).</summary>
        const float Ahead = 90f;
        const float Step = 1f;
        /// <summary>On a road: this near its edge, and heading no more than this off the way it runs (rad).</summary>
        const float Beside = 1f;
        public const float FaceIt = 1.05f, DriftOnto = 0.65f;
        /// <summary>A road goes off to a side when it does by an angle between these; at a road's end, one on this side of a hairpin goes on.</summary>
        const float SideMin = 0.5f, SideMax = 2.7f, OnMax = 2.2f;

        readonly RoadNet net;
        readonly List<(P2 At, Way Way)> pts = new();
        readonly List<Fork> forks = new();
        int first;              // the number of pts[0]
        int at;                 // the point nearest to who follows it, in pts
        Way head;               // where the laying out is
        float since;            // m since the last fork
        bool ended;             // the last point is the end of the road

        RoadRoute(RoadNet net) { this.net = net; }

        /// <summary>The road under p, along the way one faces: null off the roads, or facing across them (more than `most` off).</summary>
        public static RoadRoute From(RoadNet net, P2 p, P2 facing, float most = FaceIt)
        {
            Way? best = null; float least = most;
            for (int i = 0; i < net.Lines.Count; i++)
            {
                var l = net.Lines[i];
                if (l.Dist(p, out float s) > l.Road.Width * 0.5f + Beside) continue;
                foreach (int dir in new[] { 1, -1 })
                {
                    if ((dir > 0 ? l.Length - s : s) < 2f) continue;
                    float off = MathF.Abs(Angle(facing, l.Dir(s, dir)));
                    if (off < least) { least = off; best = new Way(i, s, dir); }
                }
            }
            if (best is not Way w) return null;
            var r = new RoadRoute(net) { head = w, since = 10f };
            r.Put(w);
            r.LayOut();
            return r;
        }

        /// <summary>The angle from a to b, positive to the right.</summary>
        public static float Angle(P2 a, P2 b) => MathF.Atan2(a.X * b.Z - a.Z * b.X, a.Dot(b));

        // ---- laying it out

        void Put(Way w)
        {
            var l = net.Lines[w.Road];
            Reach(Round(l.At(w.S), l.Dir(w.S, w.Dir, 2f)), w);
        }

        /// <summary>On from the last point to p, a point a metre.</summary>
        void Reach(P2 p, Way w)
        {
            var a = pts.Count > 0 ? pts[^1].At : p;
            int n = Math.Max(1, (int)MathF.Round((p - a).Length / Step));
            for (int i = 1; i <= n; i++) pts.Add((a + (p - a) * (i / (float)n), w));
        }

        /// <summary>A point of a way that runs along dir there, moved aside round what stands in the middle of it: to the right, unless
        /// the way passes it on the left as it is.</summary>
        P2 Round(P2 p, P2 dir)
        {
            foreach (var (o, keep, _) in net.Round)
            {
                float u = (p - o).Dot(dir), v = (p - o).Dot(dir.Right), over = keep * Swing;
                if (MathF.Abs(u) >= over || MathF.Abs(v) >= keep) continue;
                float side = v < -0.3f * keep ? -1f : 1f, c = MathF.Cos(MathF.PI * 0.5f * u / over);
                p += dir.Right * ((side * keep - v) * c * c);
            }
            return p;
        }

        /// <summary>The way begins to swing aside this many times as far off as it then keeps.</summary>
        const float Swing = 1.5f;

        void LayOut()
        {
            while (!ended && pts.Count - at < Ahead / Step)
            {
                var l = net.Lines[head.Road];
                float s = head.S + head.Dir * Step;
                since += Step;
                if (since > Together && Meeting(l, head.S, s) is { } joins && Branch(l, joins)) continue;
                if (s <= 0f || s >= l.Length)
                {
                    head = head with { S = Math.Clamp(s, 0f, l.Length) };
                    Put(head);
                    ended = true;
                    return;
                }
                head = head with { S = s };
                Put(head);
            }
        }

        /// <summary>Roads that meet within this of each other meet in one place (m).</summary>
        const float Together = 3f;

        /// <summary>The roads met between a and b along a road, with all those that meet there (null: none).</summary>
        static List<RoadNet.Join> Meeting(RoadNet.Line l, float a, float b)
        {
            float lo = MathF.Min(a, b), hi = MathF.Max(a, b);
            float met = float.NaN;
            foreach (var j in l.Joins) if (j.S >= lo - 1e-3f && j.S <= hi + 1e-3f) { met = j.S; break; }
            return float.IsNaN(met) ? null : l.Joins.FindAll(j => MathF.Abs(j.S - met) < Together);
        }

        /// <summary>Where roads meet: notes what goes off there, and goes on along the road that does so at the end of this one.
        /// True: it went over into another.</summary>
        bool Branch(RoadNet.Line l, List<RoadNet.Join> joins)
        {
            var come = l.Dir(head.S, -head.Dir, 5f) * -1f;
            bool on = (head.Dir > 0 ? l.Length - joins[0].S : joins[0].S) > 3f;
            var f = new Fork { Ahead = on ? head : null };
            float left = SideMax, right = SideMax, ahead = OnMax;
            Way? next = null;
            foreach (var j in joins)
                foreach (int dir in new[] { 1, -1 })
                {
                    var o = net.Lines[j.Road];
                    if ((dir > 0 ? o.Length - j.At : j.At) < 3f) continue;
                    var way = new Way(j.Road, j.At, dir);
                    float turn = Angle(come, o.Dir(j.At, dir, 6f)), size = MathF.Abs(turn), square = MathF.Abs(size - MathF.PI / 2f);
                    // (of two on one side the squarer; at the end of the road the one most nearly straight on)
                    if (size is > SideMin and < SideMax)
                    {
                        if (turn < 0f && square < left) { left = square; f.Left = way; }
                        if (turn > 0f && square < right) { right = square; f.Right = way; }
                    }
                    if (!on && size < ahead) { ahead = size; next = way; }
                }
            since = 0f;
            if (!on)
            {
                if (next is not Way n) { if (f.Left == null && f.Right == null) return false; }
                else
                {
                    f.Ahead = n;
                    f.Taken = f.Left == n ? -1 : f.Right == n ? 1 : 0;
                }
            }
            f.At = first + pts.Count - 1;
            if (f.Left != null || f.Right != null) forks.Add(f);
            if (on || next == null) return false;
            f.At = Math.Min(f.At, Turn(next.Value));
            return true;
        }

        /// <summary>Goes on along another road from the last point: the corner is cut, more so where something stands in the middle of
        /// the crossing (a plaza's well), on whose near side one goes round then. Returns the number of the point where the turn begins.</summary>
        int Turn(Way to)
        {
            var l = net.Lines[to.Road];
            var corner = l.At(to.S);
            float cut = 2.5f;
            foreach (var (o, keep, _) in net.Round) if ((corner - o).Length < 2f) cut = keep * Swing;
            while (pts.Count - 1 > at && (pts[^1].At - corner).Length < cut) pts.RemoveAt(pts.Count - 1);
            int from = first + pts.Count - 1;
            float s = to.S;
            while ((l.At(s) - corner).Length < cut && (to.Dir > 0 ? s < l.Length : s > 0f)) s += to.Dir * Step;
            head = to with { S = Math.Clamp(s, 0f, l.Length) };
            var a = pts[^1].At; var b = l.At(head.S);
            var dir = (b - a).Normalized;
            int n = Math.Max(1, (int)MathF.Ceiling((b - a).Length / Step));
            for (int i = 1; i <= n; i++) Reach(Round(a + (b - a) * (i / (float)n), dir), head);
            since = cut;
            ended = false;
            return from;
        }

        // ---- going along it

        /// <summary>One is at p now. False: they left the road (more than `astray` m from its middle).</summary>
        public bool Follow(P2 p, float astray = 7f)
        {
            float best = (pts[at].At - p).Length;
            for (int i = at + 1; i < Math.Min(pts.Count, at + 25); i++)
            {
                float d = (pts[i].At - p).Length;
                if (d <= best) { best = d; at = i; }
            }
            if (at > 40) { pts.RemoveRange(0, at - 5); first += at - 5; at = 5; }
            forks.RemoveAll(f => f.At < first + at - 2);
            LayOut();
            return best <= astray;
        }

        /// <summary>The road one is on.</summary>
        public Road Road => net.Lines[pts[at].Way.Road].Road;
        /// <summary>How far to the end of the road (float.MaxValue: not in sight).</summary>
        public float Left => ended ? (pts.Count - 1 - at) * Step : float.MaxValue;

        P2 DirAt(int i, int over = 2)
        {
            int a = Math.Clamp(i, 0, pts.Count - 1), b = Math.Min(a + over, pts.Count - 1);
            if (a == b) a = Math.Max(0, b - over);
            return a == b ? net.Lines[pts[a].Way.Road].Dir(pts[a].Way.S, pts[a].Way.Dir) : (pts[b].At - pts[a].At).Normalized;
        }

        /// <summary>The point to head for, so many metres on, and `aside` metres to the right of the way.</summary>
        public P2 Target(float on, float aside = 0f)
        {
            int i = Math.Min(at + Math.Max(1, (int)MathF.Round(on / Step)), pts.Count - 1);
            return pts[i].At + DirAt(i).Right * aside;
        }

        /// <summary>The way it runs where one is.</summary>
        public P2 Heading => DirAt(at, 3);

        /// <summary>How fast one may go now to get round the bends to come: who turns by `turn` rad/s at most, brakes by `brake` m/s2,
        /// and never needs to go slower than `least`.</summary>
        public float Pace(float turn, float brake, float least)
        {
            float most = float.MaxValue;
            for (int i = at; i < Math.Min(pts.Count - 1, at + 30); i++)
            {
                float bend = MathF.Abs(Angle(DirAt(i, 3), DirAt(i + 4, 3))) / (4f * Step);
                if (bend < 0.02f) continue;
                float v = MathF.Max(least, turn / bend);
                most = MathF.Min(most, MathF.Sqrt(v * v + 2f * brake * MathF.Max(0f, (i - at) * Step - 3f)));
            }
            return most;
        }

        /// <summary>The next fork within so many metres where another road goes off to the left (-1) or the right (1), also when that one
        /// is taken already (null: none; Choice says which road).</summary>
        public Fork Next(int side, float within)
        {
            foreach (var f in forks)
            {
                if (f.At - first < at - 1) continue;
                if (f.At - first - at > within / Step) return null;
                if (f.Taken == side || Choice(f, side) != null) return f;
            }
            return null;
        }

        public string Name(Way w) => net.Lines[w.Road].Road.Name;

        /// <summary>Which way a fork goes when one says left (-1) or right (1): the road off to that side, but from the other side back to
        /// straight on first. Null: nothing goes off there, or it is the way already.</summary>
        public static Way? Choice(Fork f, int side)
        {
            if (f.Taken == side) return null;
            if (f.Taken == -side && f.Ahead is { } on && on != f.Left && on != f.Right) return on;
            return side < 0 ? f.Left : f.Right;
        }

        /// <summary>Takes a fork to the left (-1) or the right (1).</summary>
        public bool Take(Fork f, int side)
        {
            if (Choice(f, side) is not Way to) return false;
            bool straight = to == f.Ahead && to != f.Left && to != f.Right;
            int i = f.At - first;
            if (i + 1 < pts.Count) pts.RemoveRange(i + 1, pts.Count - i - 1);
            at = Math.Min(at, pts.Count - 1);
            var last = pts[^1].Way;
            if (straight && last.Road == to.Road && last.Dir == to.Dir)
            {
                // (straight on after all, along the same road: laid out anew from here, and the fork with it)
                forks.RemoveAll(o => o.At >= f.At);
                head = last; since = 10f; ended = false;
            }
            else
            {
                forks.RemoveAll(o => o.At > f.At);
                f.Taken = straight ? 0 : side;
                f.At = Math.Min(f.At, Turn(to));
            }
            LayOut();
            return true;
        }
    }
}
