// Where the dogs go and do not go: the rooms they stay out of (NoDogs), the path each player walked that their dogs
// follow (which stops at the door they went in by), turning up behind a person who got far ahead, and a way round what
// stands between a dog and where it wants to be (a search over open ground: cells of 0.6 m in a window round the dog,
// free where nothing solid stands and no room is; swimming costs more than walking).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature
    {
        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        // ---- indoors: where dogs never go

        readonly Dictionary<LotSite, LotNode> nodes = new();
        int nodesCount = -1;
        ulong nodesAt;

        /// <summary>The lot a point is on (its node), or null.</summary>
        LotNode LotAt(Vector3 p)
        {
            if (lots == null) return null;
            var q = new P2(p.X, p.Z);
            foreach (var site in WorldLayout.LotsAt(q))
            {
                if (!WorldLayout.InLot(q, site, 0.2f)) continue;
                if (lots.Lots.Count != nodesCount || ((!nodes.TryGetValue(site, out var known) || !IsInstanceValid(known)) && Time.GetTicksMsec() - nodesAt > 500))
                {
                    nodes.Clear();
                    foreach (var l in lots.Lots) nodes[l.Site] = l;
                    nodesCount = lots.Lots.Count;
                    nodesAt = Time.GetTicksMsec();
                }
                if (nodes.TryGetValue(site, out var node) && IsInstanceValid(node)) return node;
            }
            return null;
        }

        /// <summary>Is this point somewhere a dog never sets foot: in a room of a building, in the windmill (its walls
        /// too), in a cable car station or cabin, in the shack on the beach, in a cave or on the ground of its mouth?</summary>
        public bool NoDogs(Vector3 p)
        {
            if (Caves.Caverns.Covered(p.X, p.Z) || Caves.Caverns.Around(p.X, p.Y, p.Z) != null || Caves.Caverns.InHalls(p.X, p.Y, p.Z)) return true;
            if (decor != null && decor.InWindmill(p, 0.4f)) return true;
            if (Cable?.Indoors(p, 0.4f) == true) return true;
            if (InShack(p)) return true;
            return LotAt(p) is LotNode lot && lot.LevelAt(p) >= 0;
        }

        /// <summary>Is this in a room (of a lot, the windmill, the cable car's stations)? No animal goes there (Hopping/: a
        /// player in an animal neither); the caves are not rooms.</summary>
        public bool InRoom(Vector3 p) => (decor != null && decor.InWindmill(p, 0.4f)) || Cable?.Indoors(p, 0.4f) == true || (LotAt(p) is LotNode lot && lot.LevelAt(p) >= 0);

        /// <summary>Is someone standing here indoors?</summary>
        public bool Indoors(Vector3 p) => (decor != null && decor.InWindmill(p)) || Cable?.Indoors(p) == true || InShack(p) || (LotAt(p) is LotNode lot && lot.LevelAt(p) >= 0)
            || Caves.Caverns.At(p.X, p.Y + 0.9f, p.Z, 0.6f) != null || Caves.Caverns.InHalls(p.X, p.Y + 0.9f, p.Z);

        bool InShack(Vector3 p) => Shack.Model.ShackSpot.Get(hf)?.Inside(p.X, p.Y, p.Z) == true;

        CableCar.CableCarFeature cable;
        CableCar.CableCarFeature Cable => cable ??= world?.Feature<CableCar.CableCarFeature>();

        /// <summary>May a dog be put down here: dry, fairly level ground, not in a room, not on (or in) something? The
        /// spot on the ground comes back.</summary>
        bool Stand(Vector3 p, out Vector3 at)
        {
            at = new Vector3(p.X, hf.Height(p.X, p.Z), p.Z);
            float edge = WorldLayout.HalfSize - 20f;
            if (Mathf.Abs(p.X) > edge || Mathf.Abs(p.Z) > edge) return false;
            if (!Dry(p.X, p.Z) || hf.Slope(p.X, p.Z) > 0.35f) return false;
            if (NoDogs(at + Vector3.Up * 0.1f) || plan.OnProp(p.X, p.Z, 0.4f)) return false;
            return Clear(at);
        }

        PhysicsShapeQueryParameters3D probe;

        /// <summary>Is there room for a dog on this spot of ground (nothing solid from its knees to above its head)?</summary>
        bool Clear(Vector3 ground)
        {
            probe ??= new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.3f }, CollisionMask = Solid, CollideWithAreas = false };
            probe.Transform = new Transform3D(Basis.Identity, ground + Vector3.Up * 0.8f);
            return GetWorld3D().DirectSpaceState.IntersectShape(probe, 1).Count == 0;
        }

        // ---- the path each player walked: their dogs follow it, and it stops at the door they went in by

        sealed class Trace
        {
            public readonly List<Vector3> Trail = new();
            public Vector3 Last;
            public bool Seen, Inside;
            public float Speed;
            /// <summary>Standing still (out of doors): since how long, where and facing which way (the arc their dogs
            /// sit in, DogsFeature.Commands.cs). RestId counts the times that changed; ArcId / ArcCount what the arc was
            /// laid out for.</summary>
            public float StillT;
            public Vector3? RestAt;
            public Vector3 RestDir;
            public int RestId, ArcId = -1, ArcCount;
        }

        readonly Dictionary<IAvatar, Trace> tracks = new();

        Trace Track(IAvatar who)
        {
            if (!tracks.TryGetValue(who, out var t)) tracks[who] = t = new Trace();
            return t;
        }

        void Walked(float dt)
        {
            foreach (var who in SharedWorld.Everyone(world.Player))
            {
                if (!who.Present) continue;
                var t = Track(who);
                var p = who.Ground;
                if (t.Seen)
                {
                    float moved = Flat(p - t.Last);
                    if (moved > 8f) { t.Trail.Clear(); moved = 0f; }   // a teleport: no path to follow
                    t.Speed = Mathf.Lerp(t.Speed, moved / dt, 1f - Mathf.Exp(-dt * 6f));
                }
                t.Last = p;
                t.Seen = true;
                bool inside = Indoors(p);
                if (inside != t.Inside)
                {
                    t.Inside = inside;
                    // indoors from nowhere (a loaded game, a teleport): the nearest spot outside is where their dog waits
                    if (inside && t.Trail.Count == 0 && Outside(p) is Vector3 q) t.Trail.Add(q);
                    // out by another door: no path through the house
                    if (!inside && t.Trail.Count > 0 && Flat(t.Trail[^1] - p) > 2f) t.Trail.Clear();
                }
                Rested(t, who, p, inside, dt);
                if (inside) continue;
                if (t.Trail.Count == 0 || Flat(t.Trail[^1] - p) > 0.3f)
                {
                    t.Trail.Add(p);
                    if (t.Trail.Count > 220) t.Trail.RemoveAt(0);
                }
            }
            if (tracks.Count > SharedWorld.Others.Count + 1)
                foreach (var gone in tracks.Keys.Where(k => !k.Present).ToList()) tracks.Remove(gone);
        }

        /// <summary>The spot this far back along the path someone walked (its start when it is shorter; null: no path).</summary>
        static Vector3? Back(Trace t, float behind)
        {
            var trail = t.Trail;
            if (trail.Count == 0) return null;
            float left = behind;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                float seg = Flat(trail[i] - trail[i - 1]);
                if (seg >= left) return trail[i].Lerp(trail[i - 1], left / Mathf.Max(seg, 1e-4f));
                left -= seg;
            }
            return trail[0];
        }

        /// <summary>The nearest spot out of doors to someone indoors.</summary>
        Vector3? Outside(Vector3 p)
        {
            for (float r = 0.75f; r < 12f; r += 0.75f)
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.Tau / 12f;
                    var q = new Vector3(p.X + Mathf.Cos(a) * r, 0, p.Z + Mathf.Sin(a) * r);
                    q.Y = hf.Height(q.X, q.Z);
                    if (!Dry(q.X, q.Z) || NoDogs(q + Vector3.Up * 0.1f) || NoDogs(new Vector3(q.X, p.Y, q.Z)) || plan.OnProp(q.X, q.Z, 0.3f)) continue;
                    return q;
                }
            return null;
        }

        /// <summary>The dog is far behind its person, or cannot get to them: it turns up some way behind their back (by
        /// the door, when they are indoors) and comes running from there.</summary>
        bool Rejoin(Dog d, IAvatar o, Trace t)
        {
            var op = o.Ground;
            bool door = t.Inside && t.Trail.Count > 0;
            var at = door ? t.Trail[^1] : op;
            var back = -o.FacingDir;
            if (door)
            {
                var away = at - op; away.Y = 0f;
                if (away.Length() > 0.3f) back = away.Normalized();
            }
            // straight behind them first, then wider and wider round; farther off when there is no dry ground that near
            // (they are out on the water); and in the water behind them when there is none at all: it swims after them
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < 40; i++)
                {
                    float a = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 0.16f;
                    float r = door ? 2.5f + i % 4 * 1.5f : 15f + i % 4 * 2f;
                    if (pass == 1) r = 26f + i % 5 * 9f;
                    var p = at + back.Rotated(Vector3.Up, a) * r;
                    Vector3 q;
                    if (pass < 2) { if (!Stand(p, out q)) continue; }
                    else
                    {
                        float water = hf.WaterAt(p.X, p.Z);
                        if (float.IsNaN(water) || water - hf.Height(p.X, p.Z) < 0.6f) continue;
                        q = new Vector3(p.X, water - 0.4f, p.Z);
                        if (NoDogs(q) || !Clear(q)) continue;
                    }
                    d.Place(q, YawTo(q, at));
                    d.lostT = d.farT = 0f;
                    d.noWay = false;
                    d.wayCool = 0f;
                    return true;
                }
            return false;
        }

        // ---- a way round what is in the way

        const float WayCell = 0.6f;
        const int WayReach = 30;
        const byte CellFree = 1, CellWet = 2, CellShut = 3;
        static readonly int[] StepI = { 1, -1, 0, 0, 1, 1, -1, -1 }, StepJ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        readonly Dictionary<int, byte> cells = new();
        readonly Dictionary<int, float> cost = new();
        readonly Dictionary<int, int> cameFrom = new();
        readonly PriorityQueue<int, float> open = new();
        readonly List<int> path = new();
        Vector3 wayOrigin;

        static int Key(int i, int j) => (i + 128) | ((j + 128) << 8);
        static (int I, int J) CellOf(int key) => ((key & 255) - 128, (key >> 8) - 128);

        byte CellAt(int i, int j)
        {
            if (Math.Abs(i) > WayReach || Math.Abs(j) > WayReach) return CellShut;
            int k = Key(i, j);
            if (cells.TryGetValue(k, out byte c)) return c;
            float x = wayOrigin.X + i * WayCell, z = wayOrigin.Z + j * WayCell;
            float ground = hf.Height(x, z), water = hf.WaterAt(x, z);
            bool wet = !float.IsNaN(water) && water - ground > 0.45f;
            var p = new Vector3(x, wet ? water : ground, z);
            c = (!wet && hf.Slope(x, z) > 0.42f) || NoDogs(p + Vector3.Up * 0.1f) || !Clear(p) ? CellShut : wet ? CellWet : CellFree;
            cells[k] = c;
            return c;
        }

        /// <summary>Can a dog walk the straight line between two cells (dry and open all along, with a little room to
        /// either side)?</summary>
        bool Line(int a, int b)
        {
            var (ai, aj) = CellOf(a);
            var (bi, bj) = CellOf(b);
            float di = bi - ai, dj = bj - aj;
            float len = Mathf.Sqrt(di * di + dj * dj);
            if (len < 1e-3f) return true;
            float si = -dj / len * 0.42f, sj = di / len * 0.42f;   // (a quarter of a metre to either side)
            int steps = Mathf.CeilToInt(len * 2f);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float i = ai + di * t, j = aj + dj * t;
                if (CellAt(Mathf.RoundToInt(i), Mathf.RoundToInt(j)) != CellFree
                    || CellAt(Mathf.RoundToInt(i + si), Mathf.RoundToInt(j + sj)) != CellFree
                    || CellAt(Mathf.RoundToInt(i - si), Mathf.RoundToInt(j - sj)) != CellFree) return false;
            }
            return true;
        }

        /// <summary>Finds a way from where the dog is towards a spot, round what is in between, and gives it to the dog as
        /// corners to walk (Dog.Way). False: there is none (or none that gets it any nearer).</summary>
        bool FindWay(Dog d, Vector3 goal)
        {
            wayOrigin = d.GlobalPosition;
            cells.Clear(); cost.Clear(); cameFrom.Clear(); open.Clear();
            var to = goal - wayOrigin; to.Y = 0f;
            float far = (WayReach - 3) * WayCell;
            if (to.Length() > far) to = to.Normalized() * far;
            int gi = Mathf.RoundToInt(to.X / WayCell), gj = Mathf.RoundToInt(to.Z / WayCell);
            if (gi == 0 && gj == 0) return false;
            float H(int i, int j)
            {
                int dx = Math.Abs(gi - i), dz = Math.Abs(gj - j);
                return Math.Max(dx, dz) + 0.4142f * Math.Min(dx, dz);
            }
            int start = Key(0, 0);
            cells[start] = CellFree;
            cost[start] = 0f;
            open.Enqueue(start, H(0, 0));
            int best = start;
            float bestH = H(0, 0), startH = bestH;
            bool found = false;
            int budget = 2400;
            while (budget-- > 0 && open.TryDequeue(out int cur, out float f))
            {
                var (ci, cj) = CellOf(cur);
                float h = H(ci, cj), g = cost[cur];
                if (f - h > g + 1e-3f) continue;   // (an older, longer way to this cell)
                if (h < bestH) { bestH = h; best = cur; }
                if (ci == gi && cj == gj) { found = true; break; }
                for (int n = 0; n < 8; n++)
                {
                    int ni = ci + StepI[n], nj = cj + StepJ[n];
                    byte c = CellAt(ni, nj);
                    if (c == CellShut) continue;
                    bool diagonal = n >= 4;
                    if (diagonal && (CellAt(ni, cj) == CellShut || CellAt(ci, nj) == CellShut)) continue;   // no cutting corners
                    float ng = g + (diagonal ? 1.4142f : 1f) * (c == CellWet ? 2.5f : 1f);
                    int nk = Key(ni, nj);
                    if (cost.TryGetValue(nk, out float old) && old <= ng) continue;
                    cost[nk] = ng;
                    cameFrom[nk] = cur;
                    open.Enqueue(nk, ng + H(ni, nj));
                }
            }
            // (the spot itself may be against a wall: next to it is there. Otherwise as near as it gets, when that is
            // a good deal nearer than here)
            if (!found && bestH > 1.5f && bestH > startH - 4f) return false;
            path.Clear();
            for (int k = best; k != start; k = cameFrom[k]) path.Add(k);
            path.Reverse();
            // straighten it: from each corner on to the farthest cell that is in a clear line
            d.Way.Clear();
            int at = start, idx = 0;
            while (idx < path.Count)
            {
                int next = idx;
                for (int k = Math.Min(path.Count - 1, idx + 28); k > idx; k--)
                    if (Line(at, path[k])) { next = k; break; }
                at = path[next];
                var (i, j) = CellOf(at);
                float x = wayOrigin.X + i * WayCell, z = wayOrigin.Z + j * WayCell;
                d.Way.Add(new Vector3(x, hf.Height(x, z), z));
                idx = next + 1;
            }
            return d.Way.Count > 0;
        }
    }
}
