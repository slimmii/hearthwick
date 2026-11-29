// Spatial lookups for the layout: polylines (roads, rivers, the railway) and boxes (lots, fields, set pieces, towns)
// bucketed in a 32 m grid over the world, so "the nearest road to this point" costs a handful of segment tests instead
// of a walk over every road. A query only sees what lies within the index's reach (the margin each thing was registered
// with); farther away it reports nothing, which is all the world generation, the dressing and the vegetation ask for.
// Engine-free (the tests use it).
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    /// <summary>Segments of polylines in a grid: the nearest one to a point within Reach metres.</summary>
    public sealed class SegIndex
    {
        public const float CellSize = 32f;
        public readonly float Reach;
        readonly int n;
        readonly float origin;
        readonly List<int>[] cells;
        readonly List<Seg> segs = new();

        public readonly struct Seg
        {
            public readonly P2 A, B;
            public readonly int Owner;
            public readonly float Along0, Len;
            public Seg(P2 a, P2 b, int owner, float along0) { A = a; B = b; Owner = owner; Along0 = along0; Len = (b - a).Length; }
        }

        public SegIndex(float reach, float halfSize)
        {
            Reach = reach;
            origin = -halfSize - reach;
            n = (int)MathF.Ceiling((2 * halfSize + 2 * reach) / CellSize);
            cells = new List<int>[n * n];
        }

        public int Count => segs.Count;

        /// <summary>Adds a polyline for an owner (its index in a list), optionally closed.</summary>
        public void Add(int owner, IList<P2> pts, bool closed = false)
        {
            float acc = 0;
            int count = closed ? pts.Count : pts.Count - 1;
            for (int i = 0; i < count; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Count];
                var s = new Seg(a, b, owner, acc);
                acc += s.Len;
                int id = segs.Count;
                segs.Add(s);
                int x0 = Cell(MathF.Min(a.X, b.X) - Reach), x1 = Cell(MathF.Max(a.X, b.X) + Reach);
                int z0 = Cell(MathF.Min(a.Z, b.Z) - Reach), z1 = Cell(MathF.Max(a.Z, b.Z) + Reach);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (x < 0 || z < 0 || x >= n || z >= n) continue;
                        (cells[z * n + x] ??= new List<int>()).Add(id);
                    }
            }
        }

        int Cell(float v) => (int)MathF.Floor((v - origin) / CellSize);

        List<int> At(P2 p)
        {
            int x = Cell(p.X), z = Cell(p.Z);
            if (x < 0 || z < 0 || x >= n || z >= n) return null;
            return cells[z * n + x];
        }

        /// <summary>The nearest segment to p (centre distance minus offset[owner] when given), within Reach. along is the
        /// distance along its owner's polyline to the closest point.</summary>
        public bool Nearest(P2 p, out float dist, out int owner, out float along, float[] offset = null)
        {
            dist = float.MaxValue; owner = -1; along = 0;
            var l = At(p);
            if (l == null) return false;
            foreach (int id in l)
            {
                var s = segs[id];
                float d = WorldLayout.SegDist(p, s.A, s.B, out float t);
                if (offset != null) d -= offset[s.Owner];
                if (d < dist) { dist = d; owner = s.Owner; along = s.Along0 + t * s.Len; }
            }
            return owner >= 0 && dist < Reach;
        }

        /// <summary>The nearest segment as Nearest does, and which side of it p is on: +1 right of the segment's direction
        /// (seen from above; WorldLayout.Right), -1 left.</summary>
        public bool NearestSigned(P2 p, out float dist, out int owner, out float along, out int side)
        {
            dist = float.MaxValue; owner = -1; along = 0; side = 0;
            var l = At(p);
            if (l == null) return false;
            int best = -1;
            foreach (int id in l)
            {
                var s = segs[id];
                float d = WorldLayout.SegDist(p, s.A, s.B, out float t);
                if (d < dist) { dist = d; owner = s.Owner; along = s.Along0 + t * s.Len; best = id; }
            }
            if (best < 0) return false;
            var sb = segs[best];
            var dir = sb.B - sb.A;
            float cross = dir.X * (p.Z - sb.A.Z) - dir.Z * (p.X - sb.A.X);
            side = cross >= 0 ? 1 : -1;
            return dist < Reach;
        }

        /// <summary>Every owner with a segment within r of p (r at most Reach).</summary>
        public void Near(P2 p, float r, HashSet<int> into)
        {
            var l = At(p);
            if (l == null) return;
            foreach (int id in l)
            {
                var s = segs[id];
                if (WorldLayout.SegDist(p, s.A, s.B, out _) < r) into.Add(s.Owner);
            }
        }
    }

    /// <summary>Items with a bounding box (grown by a margin) in a grid: the candidates near a point.</summary>
    public sealed class BoxIndex<T> where T : class
    {
        public const float CellSize = 32f;
        readonly int n;
        readonly float origin;
        readonly List<T>[] cells;
        static readonly List<T> Empty = new();

        public BoxIndex(float halfSize, float maxMargin)
        {
            origin = -halfSize - maxMargin;
            n = (int)MathF.Ceiling((2 * halfSize + 2 * maxMargin) / CellSize);
            cells = new List<T>[n * n];
        }

        int Cell(float v) => (int)MathF.Floor((v - origin) / CellSize);

        public void Add(T item, float minX, float minZ, float maxX, float maxZ, float margin)
        {
            int x0 = Cell(minX - margin), x1 = Cell(maxX + margin), z0 = Cell(minZ - margin), z1 = Cell(maxZ + margin);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    if (x < 0 || z < 0 || x >= n || z >= n) continue;
                    (cells[z * n + x] ??= new List<T>()).Add(item);
                }
        }

        /// <summary>The items whose box (grown by their margin) may hold p.</summary>
        public List<T> At(P2 p)
        {
            int x = Cell(p.X), z = Cell(p.Z);
            if (x < 0 || z < 0 || x >= n || z >= n) return Empty;
            return cells[z * n + x] ?? Empty;
        }
    }
}
