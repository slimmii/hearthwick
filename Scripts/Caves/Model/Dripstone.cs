// The dripstone of a cave: what stands on its floors, hangs from its ceilings and has run down its walls. Water comes through
// the rock where it is cracked, so it all grows in groups: a great stalagmite with its children round it, under each the
// stalactite it drips from; where the two have met, a column (mostly toward the walls, where the ceiling comes down);
// curtains along a crack of the ceiling; flowstone down a wall; boulders and scree that have come down; in some rooms basins of still water below it, and glow-worms
// over them. Every room has a bent of its own (Bent): a forest of stalagmites, a hall of columns, a gallery of curtains.
//
// It keeps out of everybody's way: off the lines one walks along from room to room (Lane), the rooms' middles, the bears'
// hollow, the chasms and their ledges, and the rune stone's place. What stands on the floor and is thicker than a wrist is
// Solid: one bumps into it, the bears walk round it (Clear) and the finds of the day lie off it (Blocks). What hangs keeps
// Head metres over the floor, so nobody walks through it.
//
// Engine-free and a pure function of the cave (its seed and shape), with its own dice: every game grows the same, and nothing
// of it is sent or saved. Caves/DripstoneMeshes.cs says what it looks like.
using System;
using System.Collections.Generic;
using System.Numerics;
using Hearthwick.Runestones.Model;
using Hearthwick.World;

namespace Hearthwick.Caves
{
    public enum DripKind { Stalagmite, Stalactite, Column, Curtain, Flow, Basin, Worms, Boulder, Scree }

    /// <summary>One piece of dripstone.</summary>
    public sealed class Drip
    {
        public DripKind Kind;
        /// <summary>The room it is in (-1: a tunnel).</summary>
        public int Room = -1;
        public P2 At;
        /// <summary>The floor it stands on (a stalagmite, a column, a basin, a flow's foot) or the ceiling it hangs from.</summary>
        public float Y;
        /// <summary>How tall or long it is, and how thick at the root (a basin: how far across, half of it; a flow: how far it
        /// reaches to either side, in radians round Turn; worms: how far from the middle).</summary>
        public float H, R;
        /// <summary>A flow: the way to it from the room's middle (radians). A curtain: the way it runs.</summary>
        public float Turn;
        public int Seed;
        /// <summary>One bumps into it (it stands on the floor, R metres round At).</summary>
        public bool Solid;
        /// <summary>How icy it is: 1 near the mouth, where the frost gets in, 0 deep inside.</summary>
        public float Ice;
    }

    public sealed class Dripstone
    {
        /// <summary>How wide the way along a tunnel's line is kept (to either side), and how far over the floor what hangs ends.</summary>
        public const float Lane = 1.45f, Head = 2.7f;

        public readonly List<Drip> All = new();
        readonly List<Drip> solid = new();

        /// <summary>Does anything one bumps into stand within `margin` of (x, z)?</summary>
        public bool Blocks(float x, float z, float margin)
        {
            foreach (var d in solid)
            {
                float dx = x - d.At.X, dz = z - d.At.Z, r = d.R + margin;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        /// <summary>Can something `wide` (half) go straight from a to b? What it stands against already does not hold it back.</summary>
        public bool Clear(P2 a, P2 b, float wide)
        {
            var ab = b - a;
            float l2 = ab.Dot(ab);
            foreach (var d in solid)
            {
                float r = d.R + wide;
                if ((d.At - a).Length < r) continue;
                float t = l2 < 1e-6f ? 0f : Math.Clamp((d.At - a).Dot(ab) / l2, 0f, 1f);
                if ((a + ab * t - d.At).Length < r) return false;
            }
            return true;
        }

        enum Bent { Forest, Columns, Curtains, Even }

        Cave c;
        Random rnd;
        List<RuneStone> stones;
        float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        bool Dice(double p) => rnd.NextDouble() < p;

        public static Dripstone Make(Cave cave)
        {
            var w = new Dripstone { c = cave, rnd = new Random(cave.Seed + 5051), stones = RuneStones.Get(cave.Ground).FindAll(s => s.Cave == cave.Index && s.Cave >= 0) };
            foreach (var r in cave.Rooms) w.InRoom(r);
            foreach (var t in cave.Tunnels) w.InTunnel(t);
            // (each looks where it goes; what still came out wrong, in a corner where a tunnel runs over another's floor, is left out)
            w.All.RemoveAll(d => !w.Holds(d));
            foreach (var d in w.All) if (d.Solid) w.solid.Add(d);
            return w;
        }

        // ------------------------------------------------------------------ where

        /// <summary>Is there rock where it grows from, air where it is, and is it out of everybody's way?</summary>
        bool Holds(Drip d)
        {
            float Air(float y) => c.Air(d.At.X, y, d.At.Z);
            if (d.Solid && (FromLanes(d.At) < Lane + d.R || c.PitAt(d.At.X, d.At.Z, 2.5f) != null)) return false;
            switch (d.Kind)
            {
                case DripKind.Stalagmite: return Air(d.Y - 0.12f) >= 0f && Air(d.Y + 0.25f) < 0f && Air(d.Y + d.H * 0.6f) < 0f;
                case DripKind.Column: return Air(d.Y - 0.12f) >= 0f && Air(d.Y + 0.25f) < 0f && Air(d.Y + d.H * 0.5f) < 0f && Air(d.Y + d.H + 0.2f) >= 0f;
                case DripKind.Basin or DripKind.Boulder: return Air(d.Y - 0.12f) >= 0f && Air(d.Y + 0.25f) < 0f;
                case DripKind.Stalactite or DripKind.Curtain:
                    if (Air(d.Y + 0.2f) < 0f) return false;
                    float tip = d.Y - d.H, floor = c.PitAt(d.At.X, d.At.Z, 0.4f)?.Floor ?? c.FloorAt(d.At.X, d.At.Z, tip - Head);
                    // (over a stalagmite it may come down to it)
                    return float.IsNaN(floor) || tip - floor > Head - 0.3f || All.Exists(q => q.Kind == DripKind.Stalagmite && q.Solid && (q.At - d.At).Length < 0.05f);
            }
            return true;
        }

        /// <summary>How far (x, z) is from the nearest line one walks along.</summary>
        public float FromLanes(P2 p)
        {
            float best = float.MaxValue;
            foreach (var t in c.Tunnels)
                for (int i = 0; i + 1 < t.Path.Length; i++)
                {
                    P2 a = new(t.Path[i].X, t.Path[i].Z), ab = new P2(t.Path[i + 1].X, t.Path[i + 1].Z) - a;
                    float s = Math.Clamp((p - a).Dot(ab) / MathF.Max(ab.Dot(ab), 1e-6f), 0f, 1f);
                    best = MathF.Min(best, (a + ab * s - p).Length);
                }
            return best;
        }

        bool AtStone(P2 p, float r)
        {
            foreach (var s in stones) if (s.Covers(p.X, p.Z, r + 0.7f) || (s.Stand - p).Length < r + 1.3f) return true;
            return false;
        }

        /// <summary>May something r round stand here in this room? Off the lanes, the middle, the pit, the stone.</summary>
        bool Free(CaveRoom r, P2 p, float rad, out float floor)
        {
            floor = float.NaN;
            float mid = r.Kind switch { RoomKind.Den => 4.9f, RoomKind.Hoard => 2.7f, RoomKind.Pool => MathF.Min(r.RU, r.RV) * 0.62f, _ => 1.9f };
            if ((p - r.At).Length < mid + rad || c.PitAt(p.X, p.Z, 2.6f) != null || r.Kind == RoomKind.Chasm || FromLanes(p) < Lane + rad || AtStone(p, rad)) return false;
            floor = c.FloorAt(p.X, p.Z, r.Floor);
            return !float.IsNaN(floor) && MathF.Abs(floor - r.Floor) < 0.9f && c.Air(p.X, floor + 0.6f, p.Z) < -0.05f && c.Air(p.X, floor - 0.12f, p.Z) >= 0f;
        }

        /// <summary>The ceiling over a floor (NaN: none within reach).</summary>
        float Ceiling(P2 p, float floor)
        {
            float t = c.Cast(new Vector3(p.X, floor + 0.9f, p.Z), Vector3.UnitY, 16f);
            float top = floor + 0.9f + t;
            // (not a thin lip of rock with air over it)
            return t >= 16f || c.Air(p.X, top + 0.25f, p.Z) < 0f ? float.NaN : top;
        }

        float IceAt(P2 p) => Noise.Smooth(34f, 12f, (p - c.Foot).Length);

        // ------------------------------------------------------------------ what

        Drip Add(DripKind kind, int room, P2 at, float y, float h, float r, bool solid = false, float turn = 0f)
        {
            var d = new Drip { Kind = kind, Room = room, At = at, Y = y, H = h, R = r, Solid = solid, Turn = turn, Seed = rnd.Next(1, 1 << 24), Ice = IceAt(at) };
            All.Add(d);
            return d;
        }

        /// <summary>A stalactite, as long as `want` where there is room for it over the floor.</summary>
        void Hang(int room, P2 p, float floor, float want, float thick)
        {
            float top = Ceiling(p, floor);
            if (float.IsNaN(top)) return;
            float len = MathF.Min(want, top - floor - Head);
            if (len > 0.14f) Add(DripKind.Stalactite, room, p, top, len, MathF.Min(thick, 0.05f + len * 0.26f));
        }

        /// <summary>A great stalagmite, its children round it, and over each what it drips from.</summary>
        void Group(CaveRoom r, P2 at, float size)
        {
            float rad = F(0.3f, 0.42f) * size;
            if (!Free(r, at, rad, out float floor)) return;
            float top = Ceiling(at, floor);
            if (float.IsNaN(top)) return;
            float h = MathF.Min(F(1.5f, 2.5f) * size, (top - floor) * 0.52f);
            Add(DripKind.Stalagmite, r.Index, at, floor, h, rad, true);
            // (over the great one nobody's head comes: it may hang low)
            float hang = MathF.Min((top - floor - h) * F(0.4f, 0.72f), 2.4f);
            if (hang > 0.3f) Add(DripKind.Stalactite, r.Index, at, top, hang, rad * F(0.6f, 0.85f));
            int n = 3 + rnd.Next(4);
            float a0 = F(0f, MathF.Tau);
            for (int i = 0; i < n; i++)
            {
                float s = F(0.2f, 0.62f), cr = rad * F(0.36f, 0.4f) + 0.16f * s * size, a = a0 + i * 2.4f + F(-0.4f, 0.4f), d = rad + cr * F(0.7f, 1.6f) + F(0f, 0.45f);
                var q = at + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                if (!Free(r, q, cr, out float fq)) continue;
                Add(DripKind.Stalagmite, r.Index, q, fq, MathF.Max(0.25f, h * s), cr, true);
                Hang(r.Index, q, fq, F(0.3f, 1.3f) * size, cr * 0.8f);
            }
        }

        void InRoom(CaveRoom r)
        {
            float area = MathF.PI * r.RU * r.RV;
            var bent = (Bent)rnd.Next(4);
            bool den = r.Kind == RoomKind.Den, pit = r.Kind == RoomKind.Chasm;
            P2 Spot(float from, float to)
            {
                float a = F(0f, MathF.Tau), f = MathF.Sqrt(F(from * from, to * to));
                return r.World(MathF.Cos(a) * r.RU * f, MathF.Sin(a) * r.RV * f);
            }
            int N(float per, float most) => (int)MathF.Min(most, area / per + (float)rnd.NextDouble());

            // columns first: they want the places where the ceiling comes down
            for (int i = N(bent == Bent.Columns ? 26f : 90f, 7f) * 3; i > 0; i--)
            {
                var p = Spot(0.55f, 0.95f);
                float rad = F(0.26f, 0.52f);
                if (!Free(r, p, rad, out float floor)) continue;
                float top = Ceiling(p, floor);
                if (float.IsNaN(top) || top - floor < 1.9f || top - floor > 6.4f || Near(p, rad + 0.9f)) continue;
                Add(DripKind.Column, r.Index, p, floor, top - floor, rad, true);
                if (Dice(0.5)) { var q = p + new P2(F(-1f, 1f), F(-1f, 1f)).Normalized * (rad + F(0.25f, 0.6f)); if (Free(r, q, 0.16f, out float fq)) Add(DripKind.Stalagmite, r.Index, q, fq, F(0.4f, 1.1f), F(0.14f, 0.2f), true); }
            }
            // the groups
            int groups = N(bent == Bent.Forest ? 22f : 48f, bent == Bent.Forest ? 9f : 5f), put = 0;
            for (int i = 0; i < groups * 6 && put < groups; i++)
            {
                var p = Spot(0.32f, 0.92f);
                if (Near(p, 1.1f)) continue;
                int was = All.Count;
                Group(r, p, F(0.65f, 1.15f) * (0.75f + 0.05f * r.Height));
                if (All.Count > was) put++;
            }
            // flowstone down the walls, away from where the tunnels come in
            int flows = N(bent == Bent.Curtains ? 32f : 60f, 6f) + 1;
            float turn = F(0f, MathF.Tau);
            for (int i = 0; i < flows; i++)
            {
                float a = turn + i * MathF.Tau / flows + F(-0.3f, 0.3f), wide = F(0.16f, 0.3f);
                var d = new P2(MathF.Cos(a), MathF.Sin(a));
                float up = r.Height * F(0.42f, 0.6f), away = c.Cast(new Vector3(r.At.X, r.Floor + 1.4f, r.At.Z), new Vector3(d.X, 0f, d.Z), 26f);
                var foot = r.At + d * away;
                // (its sides too)
                P2 Side(float s) => r.At + new P2(MathF.Cos(a + s * wide), MathF.Sin(a + s * wide)) * away;
                if (away >= 20f || FromLanes(foot) < 2.6f || FromLanes(Side(-1f)) < 2.2f || FromLanes(Side(1f)) < 2.2f || AtStone(foot, 1f) || c.PitAt(foot.X - d.X, foot.Z - d.Z, 0.6f) != null) continue;
                float floor = c.FloorAt(foot.X - d.X * 0.6f, foot.Z - d.Z * 0.6f, r.Floor);
                if (float.IsNaN(floor) || MathF.Abs(floor - r.Floor) > 0.9f) continue;
                Add(DripKind.Flow, r.Index, foot, floor, up, wide, false, a);
            }
            // curtains along the ceiling
            for (int i = N(bent == Bent.Curtains ? 40f : 110f, 5f); i > 0; i--)
            {
                var p = Spot(0.2f, 0.8f);
                float floor = pit ? r.Floor : c.FloorAt(p.X, p.Z, r.Floor);
                if (float.IsNaN(floor) || AtStone(p, 1f)) continue;
                float top = Ceiling(p, floor), len = MathF.Min(F(0.9f, 1.9f), top - floor - Head);
                if (!(len > 0.5f)) continue;
                var cu = Add(DripKind.Curtain, r.Index, p, top, len, F(0.9f, 1.7f), false, F(0f, MathF.Tau));
                // (the crack it hangs from runs on: small ones in a line past both its ends)
                var way = new P2(MathF.Cos(cu.Turn), MathF.Sin(cu.Turn));
                for (int k = -5; k <= 5; k++)
                {
                    var q = p + way * (cu.R * (k * 0.3f + (k < 0 ? -0.15f : 0.15f))) + way.Right * F(-0.16f, 0.16f);
                    float s = F(0f, 1f), fq = pit ? r.Floor : c.FloorAt(q.X, q.Z, r.Floor);
                    if (Dice(0.75) && !float.IsNaN(fq)) Hang(r.Index, q, fq, 0.3f + 0.9f * s * s, 0.07f + 0.1f * s);
                }
            }
            // straws and small ones all over, thicker in patches
            for (int i = N(pit ? 5f : 2.6f, 85f); i > 0; i--)
            {
                var p = Spot(0f, 0.95f);
                if (Cave.Value3(p.X / 2.6f, 0.5f, p.Z / 2.6f, c.Seed + 61) < F(0.25f, 0.62f)) continue;
                float floor = c.PitAt(p.X, p.Z, 0.4f) != null ? r.Floor : c.FloorAt(p.X, p.Z, r.Floor);
                if (!float.IsNaN(floor) && !AtStone(p, 0.5f)) { float s = F(0f, 1f); Hang(r.Index, p, floor, 0.25f + 1.7f * s * s, 0.06f + 0.18f * s); }
            }
            // stumps along the walls' foot
            for (int i = pit ? 0 : N(8f, 26f); i > 0; i--)
            {
                var p = Spot(0.72f, 0.97f);
                float s = F(0f, 1f), rad = 0.07f + 0.1f * s;
                if (Free(r, p, rad, out float floor)) Add(DripKind.Stalagmite, r.Index, p, floor, 0.12f + 0.5f * s * s, rad, rad > 0.12f);
            }
            // what has come down from the ceiling: boulders by the walls, scree round their foot
            for (int i = pit ? 0 : N(42f, 6f); i > 0; i--)
            {
                var p = Spot(0.74f, 0.96f);
                float s = F(0.32f, 0.8f);
                if (!Free(r, p, s, out float floor) || Near(p, s * 0.6f)) continue;
                Add(DripKind.Boulder, r.Index, p, floor, s * F(0.6f, 0.9f), s, true);
                Add(DripKind.Scree, r.Index, p, floor, 0f, s + F(0.5f, 0.9f));
            }
            for (int i = pit ? 0 : N(30f, 9f); i > 0; i--)
            {
                var p = Spot(0.6f, 0.95f);
                float floor = c.FloorAt(p.X, p.Z, r.Floor);
                if (!float.IsNaN(floor) && MathF.Abs(floor - r.Floor) < 0.9f && !AtStone(p, 0f)) Add(DripKind.Scree, r.Index, p, floor, 0f, F(0.6f, 1.3f));
            }
            // basins below a flow, stepping down into the room, and glow-worms over still water (or in the dark at the back of a cave)
            bool water = r.Kind == RoomKind.Pool;
            if (!den && !pit && (r.Kind == RoomKind.Grotto || Dice(0.4)) && All.FindLast(q => q.Kind == DripKind.Flow && q.Room == r.Index) is Drip fl)
            {
                var into = (r.At - fl.At).Normalized;
                float h = 0.4f, out1 = 0.75f;
                for (int i = 0; i < 3; i++)
                {
                    float rad = F(0.75f, 1.05f) - 0.12f * i;
                    var p = fl.At + into * out1 + into.Right * F(-0.55f, 0.55f);
                    out1 += rad * 1.15f;
                    if (Near(p, rad + 0.1f, DripKind.Basin) || !Free(r, p, rad + 0.12f, out float floor)) break;
                    Add(DripKind.Basin, r.Index, p, floor, h, rad, true);
                    h *= 0.58f;
                    water = true;
                }
            }
            if (!den && r.Depth >= 2 && (water ? Dice(0.75) : Dice(0.22))) Add(DripKind.Worms, r.Index, r.At, r.Ceiling, 0f, MathF.Min(r.RU, r.RV));
        }

        /// <summary>Does something on the floor stand within r of p (of a kind, but the basins)?</summary>
        bool Near(P2 p, float r, DripKind? but = null)
        {
            foreach (var d in All) if (d.Solid && d.Kind != but && (d.At - p).Length < r + d.R) return true;
            return false;
        }

        /// <summary>A tunnel: small ones overhead, stumps at the walls' foot, now and then a thin column in a corner.</summary>
        void InTunnel(CaveTunnel t)
        {
            for (int i = 1; i + 1 < t.Path.Length; i++)
            {
                var p = t.Path[i];
                var at = new P2(p.X, p.Z);
                bool inRoom = false;
                foreach (var r in c.Rooms) inRoom |= r.OnFloor(p.X, p.Z, -0.5f) || c.PitAt(p.X, p.Z, 1f) != null;
                if (inRoom || p.Y > c.Ground.Height(p.X, p.Z) - 4f) continue;
                var side = new P2(t.Path[i + 1].X - t.Path[i - 1].X, t.Path[i + 1].Z - t.Path[i - 1].Z).Normalized.Right;
                for (int k = 0; k < 3; k++)
                {
                    var q = at + side * F(-1f, 1f) * t.HalfWidth * 0.85f + side.Right * F(-1f, 1f);
                    float floor = c.FloorAt(q.X, q.Z, p.Y), s = F(0f, 1f);
                    if (!float.IsNaN(floor) && Dice(0.75)) Hang(-1, q, floor, 0.2f + 0.8f * s * s, 0.05f + 0.1f * s);
                }
                for (int k = -1; k <= 1; k += 2)
                {
                    if (!Dice(0.4)) continue;
                    float s = F(0f, 1f), rad = 0.07f + 0.09f * s;
                    var q = at + side * (k * (t.HalfWidth * 0.94f - rad)) + side.Right * F(-0.9f, 0.9f);
                    float floor = c.FloorAt(q.X, q.Z, p.Y);
                    if (float.IsNaN(floor) || MathF.Abs(floor - p.Y) > 0.7f || FromLanes(q) < Lane + rad || c.Air(q.X, floor + 0.5f, q.Z) > -0.05f || c.Air(q.X, floor - 0.12f, q.Z) < 0f || c.PitAt(q.X, q.Z, 2.6f) != null) continue;
                    float top = Ceiling(q, floor);
                    if (rad > 0.12f && top - floor is > 1.5f and < 3f && Dice(0.6)) Add(DripKind.Column, -1, q, floor, top - floor, rad, true);
                    else Add(DripKind.Stalagmite, -1, q, floor, 0.15f + 0.6f * s, rad, rad > 0.12f);
                }
            }
        }
    }
}
