// One cave of the mountains (laid out by CaveLayout.cs, meshed by CaveMesher.cs, drawn by Caves/CavesFeature.cs): a
// mouth at the foot of a cliff, a tunnel in from it, and a branching tree of rooms (domed halls with flat floors) joined
// by tunnels that wind a little and slope gently. One of the rooms is the polar bears' den. Most caves have a chasm: a
// long room whose floor falls away into a deep pit between a ledge at either end, with pillars of rock standing up out
// of it to jump across on (Chasm); beyond it a grotto (RoomKind.Hoard) that only a jumper gets to.
//
// The cave is a signed distance field of its air (Air: negative inside), the union of its rooms and tunnels with soft
// joins, the walls and ceilings lumpy with a 3D noise that fades out toward the floor, so the floors stay flat enough to
// walk on. The rock is everything under the ground that is not air (Solid). Engine-free and a pure function of the
// seed and the generated ground.
using System;
using System.Collections.Generic;
using System.Numerics;
using Hearthwick.World;

namespace Hearthwick.Caves
{
    public enum RoomKind { Hall, Den, Grotto, Pool, Chasm, Hoard }

    /// <summary>A pillar of rock standing up out of a chasm's pit: its flat top (the middle, how wide, how high).</summary>
    public sealed class CavePillar
    {
        public float X, Z, R, Top;
    }

    /// <summary>The pit across a chasm room: it runs from -Half to +Half along the room's axis (the ledges beyond, at the
    /// room's floor) and from wall to wall, down to Bottom; the pillars, in the order they are jumped (from the ledge at
    /// -Half), stand up out of it.</summary>
    public sealed class Chasm
    {
        public float Half, Bottom;
        public CavePillar[] Pillars;
        /// <summary>Down this far under the room's floor, one has fallen in (and wakes up outside).</summary>
        public const float FallLine = 2.2f;
        /// <summary>How far the pillars widen going down (per metre).</summary>
        public const float Taper = 0.035f;
    }

    /// <summary>A room of a cave: a dome over a flat floor, longer along Axis by Stretch.</summary>
    public sealed class CaveRoom
    {
        public int Index;
        public P2 At;
        public float Floor, Radius, Height;
        public float AxisX = 1f, AxisZ, Stretch = 1f;
        /// <summary>The room this one was reached from (-1: the first, reached from the mouth).</summary>
        public int Parent = -1;
        /// <summary>How many tunnels in from the mouth.</summary>
        public int Depth;
        public RoomKind Kind;
        /// <summary>A chasm room's pit (null in any other).</summary>
        public Chasm Pit;
        public float Ceiling => Floor + Height;
        /// <summary>The floor's half lengths along the axis and across it.</summary>
        public float RU => Radius * MathF.Sqrt(Stretch);
        public float RV => Radius / MathF.Sqrt(Stretch);

        /// <summary>How far the floor reaches from the middle toward a (level, unit) direction.</summary>
        public float RimToward(P2 d)
        {
            float u = d.X * AxisX + d.Z * AxisZ, v = -d.X * AxisZ + d.Z * AxisX;
            return 0.94f / MathF.Sqrt(u * u / (RU * RU) + v * v / (RV * RV));
        }

        /// <summary>(x, z) in the room's own frame: along its axis, and across it.</summary>
        public (float U, float V) Local(float x, float z)
        {
            float dx = x - At.X, dz = z - At.Z;
            return (dx * AxisX + dz * AxisZ, -dx * AxisZ + dz * AxisX);
        }

        /// <summary>A point of the room's own frame in the world.</summary>
        public P2 World(float u, float v) => new(At.X + u * AxisX - v * AxisZ, At.Z + u * AxisZ + v * AxisX);

        /// <summary>Is (x, z) over a chasm's pit (between its ledges, wall to wall)?</summary>
        public bool OverPit(float x, float z, float margin = 0f)
        {
            if (Pit == null) return false;
            var (u, v) = Local(x, z);
            return MathF.Abs(u) < Pit.Half + margin && u * u / (RU * RU) + v * v / (RV * RV) < 1.05f;
        }

        /// <summary>Is (x, z) on the floor, kept `margin` in from the wall?</summary>
        public bool OnFloor(float x, float z, float margin)
        {
            float dx = x - At.X, dz = z - At.Z;
            float u = dx * AxisX + dz * AxisZ, v = -dx * AxisZ + dz * AxisX;
            float ru = MathF.Max(0.1f, RU * 0.94f - margin), rv = MathF.Max(0.1f, RV * 0.94f - margin);
            return u * u / (ru * ru) + v * v / (rv * rv) <= 1f;
        }
    }

    /// <summary>A tunnel between two rooms (or from the mouth to the first room): its centre line along the floor, every
    /// CaveLayout.Step metres (x, the floor's height, z).</summary>
    public sealed class CaveTunnel
    {
        public int Index;
        /// <summary>The room it starts from (-1: the mouth) and the room it leads to.</summary>
        public int From, To;
        public Vector3[] Path;
        public float HalfWidth, Height;
        public float Length;
    }

    public sealed class Cave
    {
        public int Index;
        public string Name;
        /// <summary>The foot of the cliff the mouth opens in, the way into the mountain (level, unit), and the height of
        /// the mouth's floor.</summary>
        public P2 Foot, Dir;
        public float MouthFloor;
        /// <summary>Where one stands outside, in front of the mouth.</summary>
        public P2 Outside;
        public readonly List<CaveRoom> Rooms = new();
        public readonly List<CaveTunnel> Tunnels = new();
        /// <summary>The room the polar bears sleep in, and how many live here (grown ones and cubs).</summary>
        public int Den;
        public int Bears, Cubs;
        /// <summary>The air's bounds.</summary>
        public float MinX, MaxX, MinY, MaxY, MinZ, MaxZ;
        /// <summary>Its own dice (decor, the bears).</summary>
        public int Seed;
        readonly Heightfield hf;

        public Cave(Heightfield hf) { this.hf = hf; }

        public Heightfield Ground => hf;

        // ------------------------------------------------------------------ the field

        const float Big = 50f;
        /// <summary>How soft the joins between rooms and tunnels are, and the crease between a wall and its floor.</summary>
        const float JoinK = 1.6f, FloorK = 0.7f;

        /// <summary>The air's signed distance (about metres): negative inside the cave. The walls of the rooms and tunnels
        /// are joined softly; the floor is theirs too, weighted by how far inside each one the point is (so where a tunnel
        /// runs into a room at its floor's height, the floor stays level), and cuts the walls off underneath.</summary>
        public float Air(float x, float y, float z)
        {
            if (x < MinX - 4f || x > MaxX + 4f || z < MinZ - 4f || z > MaxZ + 4f || y < MinY - 4f || y > MaxY + 4f) return Big;
            var list = Candidates(x, z);
            if (list == null) return Big;
            float walls = Big, wsum = 0f, fsum = 0f, hsum = 0f;
            CaveRoom pit = null;
            foreach (int id in list)
            {
                float wall, floor, high;
                if (id >= 0) { var r = Rooms[id]; wall = RoomWall(r, x, y, z); floor = r.Floor; high = r.Height; if (r.Pit != null) pit = r; }
                else { var t = Tunnels[-id - 1]; float dh = TunnelNearest(t, x, z, out floor); wall = TunnelWall(t, dh, y, floor); high = t.Height; }
                walls = walls >= Big ? wall : SMin(walls, wall, JoinK);
                float wgt = MathF.Exp(-Math.Clamp(wall, -3f, 12f) / 0.7f);
                wsum += wgt; fsum += wgt * floor; hsum += wgt * high;
            }
            float fl = fsum / wsum + FloorBump(x, z);
            float wallAir = walls + WallNoise(x, y, z) * Fade(y - fl);
            // (the beds show in the walls: a ledge under the ceiling would be a flap of stone in the air)
            float ledges = MathF.Abs(walls) < 2.4f ? Noise.Smooth(0.5f, 1.4f, y - fl) * Noise.Smooth(0.72f, 0.5f, (y - fl) * wsum / hsum) : 0f;
            if (ledges > 0f) wallAir -= Beds(x, y, z) * ledges;
            float air = SMax(wallAir, fl - y, FloorK);
            return pit != null ? PitAir(pit, x, y, z, air) : air;
        }

        /// <summary>A chasm room's air: the pit cut down out of its floor (crisp at the rim, lumpy deeper down) and the
        /// pillars left standing in it (crisp at the top, widening and lumpy going down).</summary>
        float PitAir(CaveRoom r, float x, float y, float z, float air)
        {
            var ch = r.Pit;
            if (y > r.Floor + 1.5f || y < ch.Bottom - 3f) return air;
            var (u, v) = r.Local(x, z);
            // (the ledges' edges wander a little)
            float edge = ch.Half + (Value3(v / 1.7f, 0.5f, u > 0 ? 3.5f : 7.5f, Seed + 21) - 0.5f) * 0.4f;
            float k = MathF.Sqrt(u * u / (r.RU * r.RU) + v * v / (r.RV * r.RV));
            float hole = MathF.Max(MathF.Abs(u) - edge, (k - 1f) * MathF.Min(r.RU, r.RV));
            float deep = r.Floor - y;
            if (deep > 0.3f) hole += WallNoise(x, y, z) * 0.55f * Noise.Smooth(0.3f, 2.2f, deep);
            float column = MathF.Max(hole, MathF.Max(ch.Bottom - y, y - (r.Floor + 0.15f)));
            air = MathF.Min(air, column);
            float solid = Big;
            foreach (var p in ch.Pillars)
            {
                float dx = x - p.X, dz = z - p.Z;
                float side = MathF.Sqrt(dx * dx + dz * dz) - (p.R + MathF.Max(0f, p.Top - y) * Chasm.Taper);
                if (side < 1.5f && p.Top - y > 0.3f) side += (Value3(x / 1.2f, y / 1.4f, z / 1.2f, Seed + 23) - 0.5f) * 0.5f * Noise.Smooth(0.3f, 1.6f, p.Top - y);
                solid = MathF.Min(solid, MathF.Max(side, y - p.Top));
            }
            return MathF.Max(air, -solid);
        }

        /// <summary>The rock's signed distance (negative inside the rock): under the ground and not in the cave.</summary>
        public float Solid(float x, float y, float z) => MathF.Max(y - hf.Height(x, z), -Air(x, y, z));

        /// <summary>Is the point in the cave's air, under the ground (not out in the open in front of the mouth)?</summary>
        public bool Holds(float x, float y, float z, float margin = 0.4f) =>
            x >= MinX - 1f && x <= MaxX + 1f && z >= MinZ - 1f && z <= MaxZ + 1f && y >= MinY - 1f && y <= MaxY + 1f &&
            y < hf.Height(x, z) - 0.2f && Air(x, y, z) < margin;

        /// <summary>The floor under (x, near, z): in the cave, or the ground outside it. NaN if there is none within a few
        /// metres down.</summary>
        public float FloorAt(float x, float z, float near)
        {
            float y = near + 1.2f;
            // (in the rock: up out of it first)
            for (int i = 0; i < 8 && Solid(x, y, z) < 0f; i++) y += 0.3f;
            float prev = y;
            for (int i = 0; i < 24; i++)
            {
                float yy = y - i * 0.25f;
                if (Solid(x, yy, z) < 0f)
                {
                    float lo = yy, hi = prev;
                    for (int k = 0; k < 7; k++) { float m = (lo + hi) * 0.5f; if (Solid(x, m, z) < 0f) lo = m; else hi = m; }
                    return (lo + hi) * 0.5f;
                }
                prev = yy;
            }
            return float.NaN;
        }

        static float RoomWall(CaveRoom r, float x, float y, float z)
        {
            float dx = x - r.At.X, dz = z - r.At.Z;
            float u = dx * r.AxisX + dz * r.AxisZ, v = -dx * r.AxisZ + dz * r.AxisX;
            float ru = r.RU, rv = r.RV, ry = r.Height * 0.75f;
            float py = y - (r.Floor + r.Height * 0.25f);
            // an ellipsoid's distance, about (k0 (k0 - 1) / k1)
            float a = u / ru, b = py / ry, c = v / rv;
            float k0 = MathF.Sqrt(a * a + b * b + c * c);
            float a1 = u / (ru * ru), b1 = py / (ry * ry), c1 = v / (rv * rv);
            float k1 = MathF.Sqrt(a1 * a1 + b1 * b1 + c1 * c1);
            return k1 < 1e-6f ? -MathF.Min(ru, MathF.Min(ry, rv)) : k0 * (k0 - 1f) / k1;
        }

        /// <summary>The nearest point of a tunnel's centre line (level), and the floor there.</summary>
        static float TunnelNearest(CaveTunnel t, float x, float z, out float floor)
        {
            float best = float.MaxValue; floor = 0f;
            var p = t.Path;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                float ax = p[i].X, az = p[i].Z, bx = p[i + 1].X - ax, bz = p[i + 1].Z - az;
                float l2 = bx * bx + bz * bz;
                float s = l2 < 1e-6f ? 0f : Math.Clamp(((x - ax) * bx + (z - az) * bz) / l2, 0f, 1f);
                float qx = ax + bx * s - x, qz = az + bz * s - z, d2 = qx * qx + qz * qz;
                if (d2 < best) { best = d2; floor = p[i].Y + (p[i + 1].Y - p[i].Y) * s; }
            }
            return MathF.Sqrt(best);
        }

        static float TunnelWall(CaveTunnel t, float dh, float y, float floor)
        {
            // an arched section: an ellipse whose bottom is cut off by the floor (so the floor is about 1.5 half widths wide)
            float hw = t.HalfWidth, rv = t.Height * 0.62f, dy = y - (floor + t.Height * 0.4f);
            float a = dh / hw, b = dy / rv, k0 = MathF.Sqrt(a * a + b * b);
            float a1 = dh / (hw * hw), b1 = dy / (rv * rv), k1 = MathF.Sqrt(a1 * a1 + b1 * b1);
            return k1 < 1e-6f ? -MathF.Min(hw, rv) : k0 * (k0 - 1f) / k1;
        }

        /// <summary>The floor's own little bumps (it stays walkable).</summary>
        float FloorBump(float x, float z) => Noise.Fbm(x / 3.4f, z / 3.4f, Seed + 17, 2) * 0.12f;

        /// <summary>The walls' lumps fade out over the first metre and a half above the floor.</summary>
        static float Fade(float above) => Noise.Smooth(0.2f, 1.7f, above);

        /// <summary>The walls' and ceiling's lumps: two octaves of 3D value noise, about +-0.7 m.</summary>
        float WallNoise(float x, float y, float z) =>
            (Value3(x / 2.7f, y / 2.2f, z / 2.7f, Seed + 3) - 0.5f) * 1.1f + (Value3(x / 1.05f, y / 1.05f, z / 1.05f, Seed + 4) - 0.5f) * 0.36f;

        /// <summary>The rock lies in beds some two metres thick, which dip and wander: the soft foot of each is worn back into
        /// the wall under the hard one over it, so the walls stand in ledges. Only ever more air, never
        /// less (what was clear stays clear), and none at the mouth, whose hole in the ground is cut to fit.</summary>
        float Beds(float x, float y, float z)
        {
            float q = y / 1.9f + Value3(x / 7f, 0.5f, z / 7f, Seed + 31) * 1.8f, f = q - MathF.Floor(q);
            float worn = 1f - Noise.Smooth(0.3f, 0.65f, f) + Noise.Smooth(0.78f, 1f, f);
            float hard = 0.55f + 0.45f * Value3(x / 3.1f, MathF.Floor(q) * 3.7f, z / 3.1f, Seed + 32);
            float mx = x - Foot.X, mz = z - Foot.Z;
            return worn * hard * 0.5f * Noise.Smooth(9f, 16f, MathF.Sqrt(mx * mx + mz * mz));
        }

        // ------------------------------------------------------------------ its dripstone

        Dripstone dripstone;
        readonly object making = new();
        /// <summary>The stone that has dripped and run down in it (Dripstone.cs), laid out on first use.</summary>
        public Dripstone Dripstone { get { lock (making) return dripstone ??= Dripstone.Make(this); } }

        /// <summary>From a point of the air along a direction (unit): how far to the rock (`far` at most).</summary>
        public float Cast(Vector3 from, Vector3 dir, float far)
        {
            float t = 0f, was = 0f;
            for (int i = 0; i < 90 && t < far; i++)
            {
                var p = from + dir * t;
                float a = Air(p.X, p.Y, p.Z);
                if (a >= 0f)
                {
                    float lo = was, hi = t;
                    for (int k = 0; k < 5; k++) { float m = (lo + hi) * 0.5f; p = from + dir * m; if (Air(p.X, p.Y, p.Z) < 0f) lo = m; else hi = m; }
                    return (lo + hi) * 0.5f;
                }
                was = t;
                // (the field is only about a distance: a good half of it at a time)
                t += Math.Clamp(-a * 0.55f, 0.08f, 1f);
            }
            return far;
        }

        public static float SMin(float a, float b, float k)
        {
            float h = Math.Clamp(0.5f + 0.5f * (b - a) / k, 0f, 1f);
            return b + (a - b) * h - k * h * (1f - h);
        }

        public static float SMax(float a, float b, float k) => -SMin(-a, -b, k);

        static float Hash3(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
            }
        }

        /// <summary>3D value noise in 0..1.</summary>
        public static float Value3(float x, float y, float z, int seed)
        {
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y), z0 = (int)MathF.Floor(z);
            float fx = x - x0, fy = y - y0, fz = z - z0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float L(int dx, int dy, int dz) => Hash3(x0 + dx, y0 + dy, z0 + dz, seed);
            float a = L(0, 0, 0) + (L(1, 0, 0) - L(0, 0, 0)) * fx, b = L(0, 1, 0) + (L(1, 1, 0) - L(0, 1, 0)) * fx;
            float c = L(0, 0, 1) + (L(1, 0, 1) - L(0, 0, 1)) * fx, d = L(0, 1, 1) + (L(1, 1, 1) - L(0, 1, 1)) * fx;
            float ab = a + (b - a) * fy, cd = c + (d - c) * fy;
            return ab + (cd - ab) * fz;
        }

        // ------------------------------------------------------------------ what is near a point

        const float IndexCell = 8f;
        List<int>[] index;
        int indexW, indexD;

        /// <summary>The rooms (index) and tunnels (-index - 1) whose air may reach (x, z), or null.</summary>
        public List<int> Candidates(float x, float z)
        {
            if (index == null) return null;
            int ix = (int)MathF.Floor((x - MinX + 4f) / IndexCell), iz = (int)MathF.Floor((z - MinZ + 4f) / IndexCell);
            if (ix < 0 || iz < 0 || ix >= indexW || iz >= indexD) return null;
            return index[iz * indexW + ix];
        }

        /// <summary>Works out the bounds and the index once the rooms and tunnels are laid out.</summary>
        public void Finish()
        {
            MinX = MinZ = MinY = float.MaxValue; MaxX = MaxZ = MaxY = float.MinValue;
            void Grow(float x0, float x1, float y0, float y1, float z0, float z1)
            {
                MinX = MathF.Min(MinX, x0); MaxX = MathF.Max(MaxX, x1); MinY = MathF.Min(MinY, y0); MaxY = MathF.Max(MaxY, y1);
                MinZ = MathF.Min(MinZ, z0); MaxZ = MathF.Max(MaxZ, z1);
            }
            var boxes = new List<(int Id, float X0, float X1, float Z0, float Z1)>();
            foreach (var r in Rooms)
            {
                float e = MathF.Max(r.RU, r.RV) + 2.5f;
                Grow(r.At.X - e, r.At.X + e, (r.Pit != null ? r.Pit.Bottom : r.Floor) - 1.5f, r.Ceiling + 2f, r.At.Z - e, r.At.Z + e);
                boxes.Add((r.Index, r.At.X - e, r.At.X + e, r.At.Z - e, r.At.Z + e));
            }
            foreach (var t in Tunnels)
            {
                float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, e = t.HalfWidth + 2.5f;
                foreach (var p in t.Path)
                {
                    x0 = MathF.Min(x0, p.X - e); x1 = MathF.Max(x1, p.X + e); z0 = MathF.Min(z0, p.Z - e); z1 = MathF.Max(z1, p.Z + e);
                    Grow(p.X - e, p.X + e, p.Y - 1.5f, p.Y + t.Height + 2f, p.Z - e, p.Z + e);
                }
                boxes.Add((-t.Index - 1, x0, x1, z0, z1));
            }
            indexW = (int)MathF.Ceiling((MaxX - MinX + 8f) / IndexCell) + 1;
            indexD = (int)MathF.Ceiling((MaxZ - MinZ + 8f) / IndexCell) + 1;
            index = new List<int>[indexW * indexD];
            foreach (var (id, x0, x1, z0, z1) in boxes)
            {
                int ix0 = (int)MathF.Floor((x0 - MinX + 4f) / IndexCell), ix1 = (int)MathF.Floor((x1 - MinX + 4f) / IndexCell);
                int iz0 = (int)MathF.Floor((z0 - MinZ + 4f) / IndexCell), iz1 = (int)MathF.Floor((z1 - MinZ + 4f) / IndexCell);
                for (int iz = Math.Max(0, iz0); iz <= Math.Min(indexD - 1, iz1); iz++)
                    for (int ix = Math.Max(0, ix0); ix <= Math.Min(indexW - 1, ix1); ix++)
                        (index[iz * indexW + ix] ??= new List<int>()).Add(id);
            }
        }

        // ------------------------------------------------------------------ getting about in it

        /// <summary>Is the room a chasm, or one only got to across a chasm (the bears keep out)?</summary>
        public bool PastChasm(int room)
        {
            for (int r = room; r >= 0; r = Rooms[r].Parent) if (Rooms[r].Kind == RoomKind.Chasm) return true;
            return false;
        }

        /// <summary>The chasm room whose pit (x, z) is over, or null.</summary>
        public CaveRoom PitAt(float x, float z, float margin = 0f)
        {
            foreach (var r in Rooms) if (r.Pit != null && r.OverPit(x, z, margin)) return r;
            return null;
        }

        /// <summary>The room whose floor (x, z) is on, near the height y, or -1.</summary>
        public int RoomAt(float x, float y, float z, float margin = 0f)
        {
            foreach (var r in Rooms)
                if (MathF.Abs(y - r.Floor) < 3f && r.OnFloor(x, z, margin)) return r.Index;
            return -1;
        }

        /// <summary>The tunnel whose floor (x, z) is on near the height y, or -1.</summary>
        public int TunnelAt(float x, float y, float z)
        {
            foreach (var t in Tunnels)
            {
                float d = TunnelNearest(t, x, z, out float floor);
                if (d < t.HalfWidth * 0.8f && MathF.Abs(y - floor) < 2.5f) return t.Index;
            }
            return -1;
        }

        /// <summary>The way from one room to another (-1: the mouth), along the tunnels' centre lines: the points to walk
        /// through, the last the middle of the room (or, to the mouth, the spot outside it).</summary>
        public List<Vector3> Route(int from, int to)
        {
            var o = new List<Vector3>();
            if (from == to) return o;
            // (the rooms form a tree: up from each to the first common one)
            List<int> Up(int r) { var l = new List<int> { r }; while (r >= 0) { r = Rooms[r].Parent; l.Add(r); } return l; }
            var a = Up(from); var b = Up(to);
            int common = -1;
            foreach (int r in a) if (b.Contains(r)) { common = r; break; }
            void Walk(CaveTunnel t, bool forward)
            {
                if (forward) for (int i = 1; i < t.Path.Length; i++) o.Add(t.Path[i]);
                else for (int i = t.Path.Length - 2; i >= 0; i--) o.Add(t.Path[i]);
            }
            CaveTunnel Into(int room) => Tunnels.Find(t => t.To == room);
            for (int i = 0; a[i] != common; i++) Walk(Into(a[i]), false);
            int k = b.IndexOf(common);
            for (int i = k - 1; i >= 0; i--) Walk(Into(b[i]), true);
            return o;
        }
    }
}
