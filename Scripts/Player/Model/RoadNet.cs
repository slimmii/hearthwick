// The roads as whoever runs along them by themselves needs them (engine-free; Player/AutoRunFeature.cs): every road's middle, straight
// over its bridges (World/Bridges.cs), and where one road meets another. RoadRoute.cs is the way along them.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Player.Model
{
    public sealed class RoadNet
    {
        /// <summary>Where a road meets another: how far along this one, which one, and how far along that.</summary>
        public readonly record struct Join(float S, int Road, float At);

        /// <summary>A road's middle: its points and how far along each is.</summary>
        public sealed class Line
        {
            public Road Road;
            public P2[] Points;
            public float[] Along;
            public readonly List<Join> Joins = new();
            public float Length => Along[^1];

            public P2 At(float s)
            {
                s = Math.Clamp(s, 0f, Length);
                int i = Array.BinarySearch(Along, s);
                if (i < 0) i = ~i;
                if (i <= 0) return Points[0];
                float len = Along[i] - Along[i - 1];
                return Points[i - 1] + (Points[i] - Points[i - 1]) * (len < 1e-4f ? 1f : (s - Along[i - 1]) / len);
            }

            /// <summary>The way it runs there, seen over a few metres, going up (way 1) or down (-1) its length.</summary>
            public P2 Dir(float s, int way, float over = 4f)
            {
                float a = Math.Clamp(s, 0f, Length), b = Math.Clamp(s + way * over, 0f, Length);
                if (MathF.Abs(b - a) < 0.5f) a = Math.Clamp(s - way * over, 0f, Length);
                return (At(b) - At(a)).Normalized;
            }

            /// <summary>How far p is from it, and how far along the nearest point is.</summary>
            public float Dist(P2 p, out float along)
            {
                float best = float.MaxValue; along = 0f;
                for (int i = 0; i + 1 < Points.Length; i++)
                {
                    float d = WorldLayout.SegDist(p, Points[i], Points[i + 1], out float t);
                    if (d < best) { best = d; along = Along[i] + t * (Along[i + 1] - Along[i]); }
                }
                return best;
            }

            internal static Line Of(Road road, List<P2> pts)
            {
                var l = new Line { Road = road, Points = pts.ToArray(), Along = new float[pts.Count] };
                for (int i = 1; i < pts.Count; i++) l.Along[i] = l.Along[i - 1] + (pts[i] - pts[i - 1]).Length;
                return l;
            }
        }

        /// <summary>WorldLayout.Roads, in that order.</summary>
        public readonly List<Line> Lines = new();
        /// <summary>What stands in the middle of a road and has to be gone round: how far off to keep, and how far it reaches itself.</summary>
        public readonly List<(P2 At, float Keep, float Size)> Round = new();

        /// <summary>A road ending this near another's edge meets it.</summary>
        const float Touch = 1.5f;
        /// <summary>Two meetings of the same two roads nearer than this are one.</summary>
        const float Same = 4f;

        public RoadNet(Heightfield hf)
        {
            var bridges = Bridges.All(hf);
            foreach (var road in WorldLayout.Roads)
            {
                var line = Line.Of(road, road.Points);
                foreach (var b in bridges)
                    if (b.Road == road) line = Over(line, b);
                Lines.Add(line);
            }
            for (int i = 0; i < Lines.Count; i++)
                for (int j = i + 1; j < Lines.Count; j++) Meet(i, j);
            foreach (var l in Lines) l.Joins.Sort((a, b) => a.S.CompareTo(b.S));
            // the wells on the plazas, and Hearthwick's statue
            foreach (var t in WorldLayout.Towns) Round.Add((t.Center, 3.5f, 1.7f));
            Round.Add((WorldLayout.StatueAt, 2.4f, 0.85f));
        }

        /// <summary>The road with a bridge's deck in place of its own middle, from end to end and straight off it (its rails stand to the
        /// end), then back to the road, which may bend away from there.</summary>
        static Line Over(Line l, BridgeSpan b)
        {
            const float off = 2.5f, ease = 6f;
            l.Dist(b.A, out float sa); l.Dist(b.B, out float sb);
            var (a, c) = (b.A, b.B);
            if (sa > sb) { (sa, sb) = (sb, sa); (a, c) = (c, a); }
            var pts = new List<P2>();
            for (int i = 0; i < l.Points.Length; i++) if (l.Along[i] < sa - ease) pts.Add(l.Points[i]);
            if (sa > ease) pts.Add(l.At(sa - ease));
            var dir = (c - a).Normalized;
            pts.Add(a - dir * off); pts.Add(c + dir * off);
            if (sb < l.Length - ease) pts.Add(l.At(sb + ease));
            for (int i = 0; i < l.Points.Length; i++) if (l.Along[i] > sb + ease) pts.Add(l.Points[i]);
            return Line.Of(l.Road, pts);
        }

        void Meet(int i, int j)
        {
            var a = Lines[i]; var b = Lines[j];
            var found = new List<(float S, float At)>();
            void Add(float s, float at)
            {
                foreach (var f in found) if (MathF.Abs(f.S - s) < Same && MathF.Abs(f.At - at) < Same) return;
                found.Add((s, at));
            }
            // an end of the one on (or by) the other, then where they cross
            foreach (float s in new[] { 0f, a.Length }) if (b.Dist(a.At(s), out float at) < b.Road.Width * 0.5f + Touch) Add(s, at);
            foreach (float at in new[] { 0f, b.Length }) if (a.Dist(b.At(at), out float s) < a.Road.Width * 0.5f + Touch) Add(s, at);
            for (int m = 0; m + 1 < a.Points.Length; m++)
                for (int n = 0; n + 1 < b.Points.Length; n++)
                    if (Bridges.Intersect(a.Points[m], a.Points[m + 1], b.Points[n], b.Points[n + 1], out var p))
                        Add(a.Along[m] + (p - a.Points[m]).Length, b.Along[n] + (p - b.Points[n]).Length);
            foreach (var (s, at) in found) { a.Joins.Add(new Join(s, j, at)); b.Joins.Add(new Join(at, i, s)); }
        }
    }
}
