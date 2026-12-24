// The caves of the mountains (Cave.cs is one of them; Caves/CavesFeature.cs draws them): a handful of caves in the
// north's range, each opening at the foot of a cliff, some from the valley floor in front of the mountains' wall, some
// from a ledge one climbs up to. Inside: a tunnel in, and a branching tree of rooms going down into the mountain, every
// part of it under a good thickness of rock (Cover), so it opens to the sky only at its mouth. One room of each is the
// polar bears' den. Most have a chasm too (AddChasm): off one of the rooms, a straight tunnel into a long room whose
// floor falls away into a pit between two ledges, pillars of rock standing up out of it a jump apart (Pillars), and a
// grotto beyond, which only someone who jumps across gets to.
//
// Where a cave meets the open air the terrain has a hole: the heightfield cells its air comes up through, and a ring
// round them (Hidden), are left out of the ground's mesh and its collision (the samples Marked), and the cave's mesh
// brings its own piece of ground there (CaveMesher). Nothing of the heights changes, so the valley and everything laid
// out stay as they were.
//
// Engine-free and a pure function of the seed and the generated ground, with its own dice: every game finds the same
// caves, and nothing of them is sent or saved.
using System;
using System.Collections.Generic;
using System.Numerics;
using Hearthwick.World;

namespace Hearthwick.Caves
{
    public sealed class CaveLayout
    {
        /// <summary>Rock over every room and tunnel (but the mouth's), metres; and a tunnel's path step.</summary>
        public const float Cover = 6.5f, Step = 2f;
        /// <summary>How far apart two caves' mouths are at least.</summary>
        public const float Apart = 230f;
        /// <summary>The steepest a tunnel's floor gets (rise per metre).</summary>
        public const float MaxSlope = 0.27f;

        public readonly List<Cave> Caves = new();
        public readonly Heightfield Hf;
        /// <summary>Heightfield cells (iz * (NX - 1) + ix) the ground's mesh leaves out, and the samples (iz * NX + ix) its
        /// collision leaves out (every corner of a cell a cave comes up through).</summary>
        public readonly HashSet<int> Hidden = new(), Marked = new();
        bool[] hiddenCell;

        CaveLayout(Heightfield hf) { Hf = hf; }

        // ------------------------------------------------------------------ the world's caves

        static CaveLayout cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The caves of this world (laid out on first use).</summary>
        public static CaveLayout Get(Heightfield hf)
        {
            if (cachedFor.Hf == hf && cachedFor.Seed == WorldLayout.Seed && cached != null) return cached;
            cached = Plan(hf);
            cachedFor = (WorldLayout.Seed, hf);
            return cached;
        }

        /// <summary>The caves Get last laid out (null before that).</summary>
        public static CaveLayout Current => cached;

        /// <summary>What laying them out found (the tests print it).</summary>
        public static string Report = "";

        /// <summary>Is this heightfield cell's ground left out for a cave's mouth?</summary>
        public bool HiddenCell(int ix, int iz) => ix >= 0 && iz >= 0 && ix < Hf.NX - 1 && iz < Hf.NZ - 1 && hiddenCell[iz * (Hf.NX - 1) + ix];

        /// <summary>Is the ground at (x, z) a cave's (its mouth), not the heightfield's?</summary>
        public bool Covered(float x, float z)
        {
            int ix = (int)MathF.Floor((x + WorldLayout.HalfSize) / WorldLayout.Cell), iz = (int)MathF.Floor((z - WorldLayout.MinZ) / WorldLayout.Cell);
            return HiddenCell(ix, iz);
        }

        /// <summary>The cave whose air (x, y, z) is in, under the ground, or null.</summary>
        public Cave At(float x, float y, float z, float margin = 0.4f)
        {
            foreach (var c in Caves) if (c.Holds(x, y, z, margin)) return c;
            return null;
        }

        /// <summary>Circles round each mouth that trees, stones and the world's dressing keep off.</summary>
        public IEnumerable<(P2 C, float R)> Clearings()
        {
            foreach (var c in Caves)
            {
                yield return (c.Outside, 7f);
                yield return (c.Foot, 6f);
                yield return (c.Foot - c.Dir * 7f, 6f);
            }
        }

        // ------------------------------------------------------------------ laying them out

        sealed class Site
        {
            public P2 Stand, Foot, Dir;
            public float Score;
            public bool Front;
        }

        static float R(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static CaveLayout Plan(Heightfield hf)
        {
            var w = new CaveLayout(hf);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var rnd = new Random(WorldLayout.Seed * 4243 + 91);
            // (on the ground as it is without the dwarves' hold, so the caves away from it are what they are without it)
            var sites = Sites(hf.WithoutHold());
            // the best first, but shuffled a little, and the valley's foot of the wall and the ledges taken in turns
            foreach (var s in sites) s.Score += R(rnd, 0f, 14f);
            sites.Sort((a, b) => b.Score.CompareTo(a.Score));
            var front = sites.FindAll(s => s.Front); var ledge = sites.FindAll(s => !s.Front);
            int want = 5 + rnd.Next(3), tried = 0;
            var cable = Hearthwick.CableCar.CableLine.Get(hf);
            int fi = 0, li = 0;
            while (w.Caves.Count < want && (fi < front.Count || li < ledge.Count))
            {
                // (two of every five from the valley's floor)
                bool fromFront = li >= ledge.Count || (fi < front.Count && w.Caves.Count % 5 is 0 or 3);
                var s = fromFront ? front[fi++] : ledge[li++];
                bool near = false;
                foreach (var c in w.Caves) if ((c.Foot - s.Foot).Length < Apart) { near = true; break; }
                if (near || WorldLayout.Hold?.Near(s.Foot.X, s.Foot.Z, 30f) == true || (cable != null && (cable.Blocks(s.Stand, 30f) || cable.Blocks(s.Foot, 30f)))) continue;
                tried++;
                var cave = Grow(hf, s, rnd.Next(), w.Caves);
                if (cave == null) continue;
                cave.Index = w.Caves.Count;
                w.Caves.Add(cave);
            }
            Name(w.Caves, rnd);
            w.Holes();
            Report = $"{w.Caves.Count} caves ({sites.Count} sites: {front.Count} at the wall's foot, {ledge.Count} on ledges; {tried} grown), " +
                $"{w.Hidden.Count} cells of ground left out, in {sw.ElapsedMilliseconds} ms";
            return w;
        }

        /// <summary>Places for a mouth: level ground to stand on in front of a tall wall of rock, in the north's mountains
        /// (or at their foot), out of the storm.</summary>
        static List<Site> Sites(Heightfield hf)
        {
            var found = new List<Site>[64];
            float x0 = -WorldLayout.HalfSize + 90f, x1 = WorldLayout.HalfSize - 90f;
            const float step = 5f;
            int rows = (int)((-880f - (WorldLayout.MinZ + 90f)) / step);
            System.Threading.Tasks.Parallel.For(0, rows, row =>
            {
                float z = WorldLayout.MinZ + 90f + row * step;
                var list = new List<Site>();
                for (float x = x0; x <= x1; x += step)
                {
                    float into = WorldLayout.Into(x, z);
                    if (into < -26f || !WorldLayout.Inside(x, z, 100f) || WorldLayout.Storm(x, z) > 0f) continue;
                    if (Cliffs.Angle(hf, x, z, 1.5f) > 15f) continue;
                    bool level = true;
                    for (int k = 0; k < 6 && level; k++)
                        level = Cliffs.Angle(hf, x + MathF.Cos(k * 1.047f) * 3.5f, z + MathF.Sin(k * 1.047f) * 3.5f, 1f) < 24f;
                    if (!level) continue;
                    float h0 = hf.Height(x, z);
                    Site best = null;
                    for (int k = 0; k < 24; k++)
                    {
                        float a = k * MathF.Tau / 24f;
                        var d = new P2(MathF.Cos(a), MathF.Sin(a));
                        // the foot of a wall a few metres off: the first steep ground that way
                        float t = -1f;
                        for (float u = 2f; u <= 8f; u += 0.5f)
                            if (Cliffs.Angle(hf, x + d.X * u, z + d.Z * u, 0.6f) > 52f) { t = u; break; }
                        if (t < 0f) continue;
                        var foot = new P2(x + d.X * (t - 0.6f), z + d.Z * (t - 0.6f));
                        float hf0 = hf.Height(foot.X, foot.Z);
                        if (hf0 - h0 > 1.2f) continue;
                        float r1 = hf.Height(foot.X + d.X * 6f, foot.Z + d.Z * 6f) - hf0;
                        float r2 = hf.Height(foot.X + d.X * 16f, foot.Z + d.Z * 16f) - hf0;
                        float r3 = hf.Height(foot.X + d.X * 30f, foot.Z + d.Z * 30f) - hf0;
                        if (r1 < 6f || r2 < 10f || r3 < 12f) continue;
                        // a face, not a spur: the wall goes on to either side
                        var side = d.Right;
                        bool wide = true;
                        for (int sgn = -1; sgn <= 1 && wide; sgn += 2)
                        {
                            var q = foot + side * (sgn * 4.5f);
                            wide = hf.Height(q.X + d.X * 6f, q.Z + d.Z * 6f) - hf.Height(q.X, q.Z) > 4.5f;
                        }
                        if (!wide) continue;
                        float score = MathF.Min(r2, 26f) + MathF.Min(r3, 40f) * 0.5f - t;
                        if (best == null || score > best.Score) best = new Site { Stand = new P2(x, z), Foot = foot, Dir = d, Score = score };
                    }
                    if (best == null) continue;
                    best.Front = into < 3f;
                    list.Add(best);
                }
                lock (found) (found[row % 64] ??= new List<Site>()).AddRange(list);
            });
            var all = new List<Site>();
            foreach (var l in found) if (l != null) all.AddRange(l);
            // (the same order on every machine)
            all.Sort((a, b) => a.Foot.Z != b.Foot.Z ? a.Foot.Z.CompareTo(b.Foot.Z) : a.Foot.X.CompareTo(b.Foot.X));
            return all;
        }

        /// <summary>Grows a cave in from a mouth: a few tries, the first that has at least three rooms.</summary>
        static Cave Grow(Heightfield hf, Site s, int seed, List<Cave> others)
        {
            var rnd = new Random(seed);
            Cave best = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                var c = TryGrow(hf, s, rnd, others);
                if (c != null && (best == null || c.Rooms.Count > best.Rooms.Count)) best = c;
                if (best != null && best.Rooms.Count >= 4) break;
            }
            return best != null && best.Rooms.Count >= 3 ? best : null;
        }

        static P2 Turn(P2 d, float deg)
        {
            float a = deg * MathF.PI / 180f, c = MathF.Cos(a), sn = MathF.Sin(a);
            return new P2(d.X * c - d.Z * sn, d.X * sn + d.Z * c);
        }

        static Cave TryGrow(Heightfield hf, Site s, Random rnd, List<Cave> others)
        {
            var c = new Cave(hf) { Foot = s.Foot, Dir = s.Dir, Seed = rnd.Next(1, 1 << 30) };
            c.MouthFloor = hf.Height(s.Foot.X - s.Dir.X * 0.4f, s.Foot.Z - s.Dir.Z * 0.4f) + 0.02f;
            c.Outside = s.Foot - s.Dir * 3.2f;
            var d = s.Dir;
            // the first room, a little way in, at or below the mouth's floor
            var room0 = new CaveRoom { Index = 0, Depth = 1 };
            float l0 = R(rnd, 13f, 20f);
            var dir0 = Turn(d, R(rnd, -22f, 22f));
            Shape(room0, rnd, 6f, 9.5f);
            room0.At = s.Foot + d * 7f + dir0 * (l0 + room0.RimToward(dir0 * -1f));
            room0.Floor = c.MouthFloor - R(rnd, 0f, 2.6f);
            if (!RoomOk(hf, c, room0, others)) return null;
            var mouthWay = new List<P2> { s.Foot - d * 5f, s.Foot, s.Foot + d * 7f, room0.At };
            var t0 = Tunnel(c, -1, 0, mouthWay, 2.5f, 4.2f, c.MouthFloor, room0.Floor, 12f, room0.RimToward(dir0 * -1f));
            if (!TunnelOk(hf, c, t0, room0, null, 14f)) return null;
            c.Rooms.Add(room0); c.Tunnels.Add(t0);

            int target = 4 + rnd.Next(5);
            var frontier = new List<int> { 0 };
            while (frontier.Count > 0 && c.Rooms.Count < target)
            {
                int pi = frontier[rnd.Next(frontier.Count)];
                var p = c.Rooms[pi];
                var from = p.Parent >= 0 ? c.Rooms[p.Parent].At : s.Foot;
                var inDir = (p.At - from).Normalized;
                bool grown = false;
                for (int k = 0; k < 10 && !grown; k++)
                {
                    var dir = Turn(inDir, R(rnd, -85f, 85f));
                    if (dir.Dot(d) < -0.25f) continue;
                    var r = new CaveRoom { Index = c.Rooms.Count, Parent = pi, Depth = p.Depth + 1 };
                    Shape(r, rnd, 4.5f, 10.5f);
                    float len = R(rnd, 8f, 22f), rimP = p.RimToward(dir), rimC = r.RimToward(dir * -1f);
                    r.At = p.At + dir * (rimP + len + rimC);
                    // (more often down into the mountain than up)
                    r.Floor = p.Floor + Math.Clamp(R(rnd, -0.24f, 0.12f), -MaxSlope * 0.9f, MaxSlope * 0.9f) * len;
                    if (!RoomOk(hf, c, r, others)) continue;
                    var mid = p.At + (r.At - p.At) * 0.5f + dir.Right * ((r.At - p.At).Length * R(rnd, -0.22f, 0.22f));
                    var t = Tunnel(c, pi, r.Index, new List<P2> { p.At, mid, r.At }, R(rnd, 1.9f, 2.5f), R(rnd, 3.4f, 4.4f), p.Floor, r.Floor, rimP, rimC);
                    if (!TunnelOk(hf, c, t, r, p, 0f)) continue;
                    c.Rooms.Add(r); c.Tunnels.Add(t);
                    frontier.Add(r.Index);
                    grown = true;
                }
                if (!grown || rnd.NextDouble() < 0.4) frontier.Remove(pi);
            }
            // the den: a big room far in
            CaveRoom den = c.Rooms[0];
            foreach (var r in c.Rooms) if (r.Depth * 3f + r.Radius > den.Depth * 3f + den.Radius) den = r;
            den.Kind = RoomKind.Den;
            c.Den = den.Index;
            // a frozen pool in one of the others, glittering grottoes in some more
            var rest = c.Rooms.FindAll(r => r.Kind == RoomKind.Hall && r.Index != 0);
            if (rest.Count > 0 && rnd.NextDouble() < 0.7) rest[rnd.Next(rest.Count)].Kind = RoomKind.Pool;
            // a third of the halls (one at least) glitter with crystals
            var halls = c.Rooms.FindAll(r => r.Kind == RoomKind.Hall);
            for (int n = Math.Max(1, (halls.Count + 1) / 3); n > 0 && halls.Count > 0; n--)
            {
                int k = rnd.Next(halls.Count);
                halls[k].Kind = RoomKind.Grotto;
                halls.RemoveAt(k);
            }
            // a chasm to jump across, off one of the rooms (most caves)
            if (rnd.NextDouble() < 0.8) AddChasm(hf, c, rnd, others, s.Dir);
            c.Bears = rnd.NextDouble() < 0.35 ? 2 : 1;
            c.Cubs = rnd.NextDouble() < 0.6 ? (rnd.NextDouble() < 0.4 ? 2 : 1) : 0;
            c.Finish();
            return c;
        }

        // ------------------------------------------------------------------ the chasm

        /// <summary>Gaps between one footing and the next (edge to edge, metres): a running jump clears 3.9 m, a double
        /// jump a good deal more; the widest is kept narrower where the next top is higher.</summary>
        public const float MinGap = 1.4f, MaxGap = 2.5f;
        /// <summary>Pillars' tops (after the mesh's bevel takes about a third of a metre off their rims).</summary>
        const float MinPillar = 0.95f, MaxPillar = 1.3f;

        /// <summary>Off one of the rooms (not the den), a straight tunnel into a long room along it with a pit across (the
        /// tunnel comes in at one end of its long axis, the way on leaves from the other), and a grotto beyond.</summary>
        static bool AddChasm(Heightfield hf, Cave c, Random rnd, List<Cave> others, P2 into)
        {
            var order = c.Rooms.FindAll(r => r.Index != c.Den);
            for (int i = order.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            foreach (var p in order)
            {
                var from = p.Parent >= 0 ? c.Rooms[p.Parent].At : c.Foot;
                var inDir = (p.At - from).Normalized;
                for (int k = 0; k < 12; k++)
                {
                    var dir = Turn(inDir, R(rnd, -80f, 80f));
                    if (dir.Dot(into) < -0.25f) continue;
                    var ch = new CaveRoom { Index = c.Rooms.Count, Parent = p.Index, Depth = p.Depth + 1, Kind = RoomKind.Chasm };
                    ch.Radius = R(rnd, 6.5f, 7.6f); ch.Stretch = R(rnd, 2f, 2.3f); ch.Height = R(rnd, 6.5f, 8f);
                    ch.AxisX = dir.X; ch.AxisZ = dir.Z;
                    float len = R(rnd, 6f, 14f), rimP = p.RimToward(dir), rimC = ch.RimToward(dir * -1f);
                    ch.At = p.At + dir * (rimP + len + rimC);
                    ch.Floor = p.Floor + Math.Clamp(R(rnd, -0.2f, 0.08f), -MaxSlope * 0.9f, MaxSlope * 0.9f) * len;
                    if (!RoomOk(hf, c, ch, others)) continue;
                    var t = Tunnel(c, p.Index, ch.Index, new List<P2> { p.At, ch.At }, R(rnd, 1.9f, 2.3f), R(rnd, 3.4f, 4.2f), p.Floor, ch.Floor, rimP, rimC);
                    if (!TunnelOk(hf, c, t, ch, p, 0f)) continue;
                    c.Rooms.Add(ch); c.Tunnels.Add(t);
                    // beyond: out of the far end, then wherever the rock lets it
                    bool done = false;
                    for (int m = 0; m < 8 && !done; m++)
                    {
                        var h = new CaveRoom { Index = c.Rooms.Count, Parent = ch.Index, Depth = ch.Depth + 1, Kind = RoomKind.Hoard };
                        Shape(h, rnd, 4.5f, 6.5f);
                        var d2 = Turn(dir, R(rnd, -35f, 35f));
                        var exit = ch.At + dir * (rimC + 2f);
                        float len2 = R(rnd, 7f, 14f), rimH = h.RimToward(d2 * -1f);
                        h.At = exit + d2 * (len2 + rimH);
                        h.Floor = ch.Floor + Math.Clamp(R(rnd, -0.15f, 0.1f), -MaxSlope * 0.8f, MaxSlope * 0.8f) * len2;
                        if (!RoomOk(hf, c, h, others)) continue;
                        var t2 = Tunnel(c, ch.Index, h.Index, new List<P2> { ch.At, exit, h.At }, R(rnd, 1.8f, 2.2f), R(rnd, 3.3f, 4f), ch.Floor, h.Floor, rimC + 2f, rimH);
                        if (!TunnelOk(hf, c, t2, h, ch, 0f)) continue;
                        c.Rooms.Add(h); c.Tunnels.Add(t2);
                        done = true;
                    }
                    if (done && Pillars(ch, rnd)) return true;
                    // (no way on, or no pillars that fit: none here after all)
                    while (c.Rooms.Count > ch.Index) c.Rooms.RemoveAt(c.Rooms.Count - 1);
                    c.Tunnels.RemoveAll(q => q.To >= ch.Index);
                }
            }
            return false;
        }

        /// <summary>The pit and its pillars: from the near ledge to the far one, each pillar a jump on from the last
        /// (swinging from side to side, its top a little higher or lower), the last a jump short of the far ledge.</summary>
        static bool Pillars(CaveRoom r, Random rnd)
        {
            float ledge = R(rnd, 2.2f, 2.8f), half = r.RU * 0.94f - ledge;
            var pit = new Chasm { Half = half, Bottom = r.Floor - R(rnd, 10f, 13f) };
            // the widest jump onto a top this much higher
            static float Reach(float rise) => MaxGap - MathF.Max(0f, rise) * 1.2f;
            // (clear of the ledges, and of the walls by a metre)
            float eu = r.RU * 0.94f, ev = r.RV * 0.94f;
            bool Fits(float u, float v, float rad)
            {
                float side = MathF.Abs(v) + rad + 1f;
                return MathF.Abs(u) + rad < half - 0.8f && u * u / (eu * eu) + side * side / (ev * ev) < 1f;
            }
            for (int attempt = 0; attempt < 60; attempt++)
            {
                var list = new List<CavePillar>();
                float v0 = R(rnd, -0.2f, 0.2f) * r.RV;
                // the first: a jump out from the near ledge's edge
                float rad = R(rnd, MinPillar, MaxPillar), top = r.Floor + R(rnd, -0.35f, 0.2f);
                float u = -half + R(rnd, MinGap, Reach(top - r.Floor)) + rad, v = v0 + R(rnd, -0.8f, 0.8f);
                bool ok = Fits(u, v, rad);
                while (ok)
                {
                    list.Add(new CavePillar { X = u, Z = v, R = rad, Top = top });
                    // done when the far ledge is a jump away
                    float rest = half - (u + rad);
                    if (rest <= Reach(r.Floor - top)) { ok = rest >= 0.8f; break; }
                    if (list.Count > 9) { ok = false; break; }
                    float nr = R(rnd, MinPillar, MaxPillar), nt = Math.Clamp(top + R(rnd, -0.4f, 0.35f), r.Floor - 0.55f, r.Floor + 0.35f);
                    float gap = R(rnd, MinGap, Reach(nt - top));
                    // (swinging toward the other side, back toward the middle when far out)
                    float ang = R(rnd, 15f, 50f) * (v > 0.6f ? -1f : v < -0.6f ? 1f : rnd.NextDouble() < 0.5 ? -1f : 1f) * MathF.PI / 180f;
                    float step = rad + gap + nr;
                    float nu = u + MathF.Cos(ang) * step, nv = v + MathF.Sin(ang) * step;
                    // (and kept clear of every pillar but the last)
                    bool clear = Fits(nu, nv, nr);
                    for (int i = 0; i + 1 < list.Count && clear; i++)
                        clear = new P2(nu - list[i].X, nv - list[i].Z).Length > nr + list[i].R + MinGap;
                    if (!clear) { ok = false; break; }
                    u = nu; v = nv; rad = nr; top = nt;
                }
                if (!ok || list.Count < 3) continue;
                // into the world
                foreach (var q in list) { var w = r.World(q.X, q.Z); q.X = w.X; q.Z = w.Z; }
                pit.Pillars = list.ToArray();
                r.Pit = pit;
                return true;
            }
            return false;
        }

        static void Shape(CaveRoom r, Random rnd, float rMin, float rMax)
        {
            r.Radius = R(rnd, rMin, rMax);
            r.Height = Math.Clamp(r.Radius * 0.62f + R(rnd, -0.4f, 1.6f), 4.2f, 8.5f);
            r.Stretch = R(rnd, 1f, 1.55f);
            float a = R(rnd, 0f, MathF.PI);
            r.AxisX = MathF.Cos(a); r.AxisZ = MathF.Sin(a);
        }

        /// <summary>A tunnel along a few points (smoothed, every Step metres), its floor flat at `fa` for the first `flatA`
        /// metres and at `fb` for the last `flatB`, sloping evenly between.</summary>
        static CaveTunnel Tunnel(Cave c, int from, int to, List<P2> way, float hw, float h, float fa, float fb, float flatA, float flatB)
        {
            // Catmull-Rom through the points, then even steps along it
            var dense = new List<P2>();
            for (int i = 0; i + 1 < way.Count; i++)
            {
                P2 p0 = way[Math.Max(i - 1, 0)], p1 = way[i], p2 = way[i + 1], p3 = way[Math.Min(i + 2, way.Count - 1)];
                for (int k = 0; k < 12; k++)
                {
                    float t = k / 12f, t2 = t * t, t3 = t2 * t;
                    dense.Add(new P2(
                        0.5f * (2 * p1.X + (p2.X - p0.X) * t + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 + (3 * p1.X - p0.X - 3 * p2.X + p3.X) * t3),
                        0.5f * (2 * p1.Z + (p2.Z - p0.Z) * t + (2 * p0.Z - 5 * p1.Z + 4 * p2.Z - p3.Z) * t2 + (3 * p1.Z - p0.Z - 3 * p2.Z + p3.Z) * t3)));
                }
            }
            dense.Add(way[^1]);
            var cum = new float[dense.Count];
            for (int i = 1; i < dense.Count; i++) cum[i] = cum[i - 1] + (dense[i] - dense[i - 1]).Length;
            float len = cum[^1];
            int n = Math.Max(2, (int)MathF.Ceiling(len / Step) + 1);
            var path = new Vector3[n];
            int j = 0;
            for (int i = 0; i < n; i++)
            {
                float s = len * i / (n - 1);
                while (j < dense.Count - 2 && cum[j + 1] < s) j++;
                float u = cum[j + 1] > cum[j] ? (s - cum[j]) / (cum[j + 1] - cum[j]) : 0f;
                var p = dense[j] + (dense[j + 1] - dense[j]) * Math.Clamp(u, 0f, 1f);
                float a = flatA, b = len - flatB;
                float k = b > a ? Noise.Smooth(a, b, s) : (s < len * 0.5f ? 0f : 1f);
                // (eased: no kink where the slope starts or ends)
                path[i] = new Vector3(p.X, fa + (fb - fa) * k, p.Z);
            }
            return new CaveTunnel { Index = c.Tunnels.Count, From = from, To = to, Path = path, HalfWidth = hw, Height = h, Length = len };
        }

        /// <summary>A room may go here: rock over all of it, in the world and out of the storm, clear of the cave's other
        /// rooms and tunnels and of the other caves.</summary>
        static bool RoomOk(Heightfield hf, Cave c, CaveRoom r, List<Cave> others)
        {
            float ru = r.RU, rv = r.RV, e = MathF.Max(ru, rv) + 3f;
            for (float dz = -e; dz <= e; dz += 3f)
                for (float dx = -e; dx <= e; dx += 3f)
                {
                    float u = dx * r.AxisX + dz * r.AxisZ, v = -dx * r.AxisZ + dz * r.AxisX;
                    if (u * u / ((ru + 3f) * (ru + 3f)) + v * v / ((rv + 3f) * (rv + 3f)) > 1f) continue;
                    float x = r.At.X + dx, z = r.At.Z + dz;
                    if (!WorldLayout.Inside(x, z, 70f) || WorldLayout.Storm(x, z) > 0f || WorldLayout.Hold?.Near(x, z) == true) return false;
                    if (hf.Height(x, z) < r.Ceiling + Cover) return false;
                }
            foreach (var o in c.Rooms)
                if ((o.At - r.At).Length < MathF.Max(o.RU, o.RV) + MathF.Max(ru, rv) + 6f) return false;
            foreach (var t in c.Tunnels)
                foreach (var p in t.Path)
                    if ((new P2(p.X, p.Z) - r.At).Length < MathF.Max(ru, rv) + t.HalfWidth + 4f) return false;
            foreach (var oc in others)
            {
                if (r.At.X < oc.MinX - 40f || r.At.X > oc.MaxX + 40f || r.At.Z < oc.MinZ - 40f || r.At.Z > oc.MaxZ + 40f) continue;
                foreach (var o in oc.Rooms) if ((o.At - r.At).Length < 50f) return false;
            }
            return true;
        }

        /// <summary>A tunnel may go here: rock over it (past `open` metres from its start, the mouth's), and clear of the
        /// other rooms (not the two it joins) and of the other tunnels (away from the room they share).</summary>
        static bool TunnelOk(Heightfield hf, Cave c, CaveTunnel t, CaveRoom to, CaveRoom from, float open)
        {
            for (int i = 0; i < t.Path.Length; i++)
            {
                var p = t.Path[i];
                if (i > 0 && MathF.Abs(p.Y - t.Path[i - 1].Y) > MaxSlope * Step + 0.05f) return false;
                if (i * Step < open) continue;
                var dir = i + 1 < t.Path.Length ? new P2(t.Path[i + 1].X - p.X, t.Path[i + 1].Z - p.Z).Normalized : new P2(p.X - t.Path[i - 1].X, p.Z - t.Path[i - 1].Z).Normalized;
                for (int sgn = -1; sgn <= 1; sgn++)
                {
                    float x = p.X + dir.Right.X * sgn * (t.HalfWidth + 2f), z = p.Z + dir.Right.Z * sgn * (t.HalfWidth + 2f);
                    if (!WorldLayout.Inside(x, z, 70f) || WorldLayout.Storm(x, z) > 0f || WorldLayout.Hold?.Near(x, z) == true) return false;
                    if (hf.Height(x, z) < p.Y + t.Height + Cover - 1.5f) return false;
                }
            }
            foreach (var o in c.Rooms)
            {
                if (o == to || o == from) continue;
                float e = MathF.Max(o.RU, o.RV) + t.HalfWidth + 4f;
                foreach (var p in t.Path) if ((new P2(p.X, p.Z) - o.At).Length < e) return false;
            }
            foreach (var ot in c.Tunnels)
            {
                bool shares = from != null && (ot.From == from.Index || ot.To == from.Index);
                float e = t.HalfWidth + ot.HalfWidth + 4f;
                foreach (var p in t.Path)
                {
                    var pp = new P2(p.X, p.Z);
                    if (shares && (pp - from.At).Length < MathF.Max(from.RU, from.RV) + 8f) continue;
                    foreach (var q in ot.Path)
                    {
                        var qq = new P2(q.X, q.Z);
                        if (shares && (qq - from.At).Length < MathF.Max(from.RU, from.RV) + 8f) continue;
                        if ((pp - qq).Length < e) return false;
                    }
                }
            }
            return true;
        }

        static readonly string[] NameA = { "Frostfang", "Glimmer", "Hollowmere", "Icevein", "Whitebone", "Echo", "Snowmouth", "Old Bruin's", "Shiver",
            "Crystal", "Moonhollow", "Rimewater", "Deepfrost", "Bluelight", "Hoarstone", "Sleeping Bear", "Drip", "Starglass", "Coldheart", "Mistle" };
        static readonly string[] NameB = { "Cave", "Caves", "Hollow", "Grotto", "Cavern", "Den" };

        static void Name(List<Cave> caves, Random rnd)
        {
            var used = new HashSet<string>();
            foreach (var c in caves)
            {
                string n = null;
                for (int i = 0; i < 40 && n == null; i++)
                {
                    var a = NameA[rnd.Next(NameA.Length)];
                    if (used.Add(a)) n = $"{a} {NameB[rnd.Next(NameB.Length)]}";
                }
                c.Name = n ?? $"Nameless Cave {c.Index + 1}";
            }
        }

        // ------------------------------------------------------------------ the holes in the ground

        /// <summary>Finds where each cave's air comes up through the ground (a cell is pierced where the air reaches a
        /// point of its ground), marks every corner of those cells for the collision, and leaves out every cell that
        /// touches a marked corner (Jolt leaves out the triangles of a marked sample, so the cave's mesh brings the
        /// ground back in all of those).</summary>
        void Holes()
        {
            int cw = Hf.NX - 1, cd = Hf.NZ - 1;
            hiddenCell = new bool[cw * cd];
            var pierced = new List<int>();
            foreach (var c in Caves)
            {
                int ix0 = Math.Max(0, (int)((c.MinX + WorldLayout.HalfSize) / WorldLayout.Cell) - 1), ix1 = Math.Min(cw - 1, (int)((c.MaxX + WorldLayout.HalfSize) / WorldLayout.Cell) + 1);
                int iz0 = Math.Max(0, (int)((c.MinZ - WorldLayout.MinZ) / WorldLayout.Cell) - 1), iz1 = Math.Min(cd - 1, (int)((c.MaxZ - WorldLayout.MinZ) / WorldLayout.Cell) + 1);
                var local = new List<int>[iz1 - iz0 + 1];
                System.Threading.Tasks.Parallel.For(iz0, iz1 + 1, iz =>
                {
                    var l = new List<int>();
                    for (int ix = ix0; ix <= ix1; ix++)
                    {
                        bool hit = false;
                        for (int sz = 0; sz < 5 && !hit; sz++)
                            for (int sx = 0; sx < 5 && !hit; sx++)
                            {
                                float x = Heightfield.WorldX(ix) + (sx + 0.5f) * WorldLayout.Cell / 5f, z = Heightfield.WorldZ(iz) + (sz + 0.5f) * WorldLayout.Cell / 5f;
                                float y = Hf.Height(x, z);
                                if (y < c.MinY - 2f || y > c.MaxY + 2f) continue;
                                hit = c.Air(x, y - 0.05f, z) < 0.35f;
                            }
                        if (hit) l.Add(iz * cw + ix);
                    }
                    local[iz - iz0] = l;
                });
                foreach (var l in local) pierced.AddRange(l);
            }
            // (and where the dwarves' passage runs in from their gate, under the throne: Dwarves/Model/HallsPlan.cs)
            pierced.AddRange(Hearthwick.Dwarves.Model.HallsPlan.GateCells(Hf));
            foreach (int cell in pierced)
            {
                int ix = cell % cw, iz = cell / cw;
                for (int dz = 0; dz <= 1; dz++) for (int dx = 0; dx <= 1; dx++) Marked.Add((iz + dz) * Hf.NX + ix + dx);
            }
            foreach (int s in Marked)
            {
                int sx = s % Hf.NX, sz = s / Hf.NX;
                for (int dz = -1; dz <= 0; dz++)
                    for (int dx = -1; dx <= 0; dx++)
                    {
                        int ix = sx + dx, iz = sz + dz;
                        if (ix < 0 || iz < 0 || ix >= cw || iz >= cd) continue;
                        int k = iz * cw + ix;
                        if (!hiddenCell[k]) { hiddenCell[k] = true; Hidden.Add(k); }
                    }
            }
        }
    }

    /// <summary>The caves of the running world, for anyone to ask (nothing when there are none yet).</summary>
    public static class Caverns
    {
        /// <summary>Is (x, y, z) inside a cave, under the ground?</summary>
        public static bool Underground(float x, float y, float z) => CaveLayout.Current?.At(x, y, z) != null;

        /// <summary>The cave (x, y, z) is in (or within margin of its air), or null.</summary>
        public static Cave At(float x, float y, float z, float margin = 0.4f) => CaveLayout.Current?.At(x, y, z, margin);

        /// <summary>The cave whose box (x, y, z) is in, under the ground (a little below its floors too: one that fell
        /// through), or null.</summary>
        public static Cave Around(float x, float y, float z)
        {
            if (CaveLayout.Current is not CaveLayout l) return null;
            foreach (var c in l.Caves)
                if (x > c.MinX - 1f && x < c.MaxX + 1f && z > c.MinZ - 1f && z < c.MaxZ + 1f && y > c.MinY - 6f && y < c.MaxY + 1f && y < l.Hf.Height(x, z) - 0.2f) return c;
            return null;
        }

        /// <summary>Is (x, y, z) in the dwarves' halls behind their gate (Dwarves/Model/HallsPlan.cs), or within margin of their air?</summary>
        public static bool InHalls(float x, float y, float z, float margin = 0.4f) => Hearthwick.Dwarves.Model.HallsPlan.Current?.Holds(x, y, z, margin) ?? false;

        /// <summary>Is the ground at (x, z) a cave mouth's, not the heightfield's (climbing and the goats keep off it)?</summary>
        public static bool Covered(float x, float z) => CaveLayout.Current?.Covered(x, z) ?? false;
    }
}
