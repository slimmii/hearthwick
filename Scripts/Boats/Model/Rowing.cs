// The rowboat's numbers and how it goes (engine-free: Boats/Boat.cs rows it, BoatMeshes.cs builds the hull from the
// same numbers, tools/blender_sketch/rowboat.py sketches it).
//
// The hull: 3 m long, the bow toward -Z, its bottom Draft under the water. The rower sits on the thwart amidships
// facing the stern and pulls the oars, which pivot in their locks a little aft of the seat: at the catch the hands
// reach toward the stern and the blades go in toward the bow, the drive sweeps the blades aft through the water (the
// boat surges ahead), then they come out, feathered flat, and swing forward again over the water. One stroke is a
// turn of Phase (0 the catch, 0.5 the finish); the rig's hands hold the handles (Characters/CharacterRig.cs, RowGrip)
// and the oars follow them.
//
// The rivers flow: from their springs under the mountains in the north down to the sea in the south (WorldLayout's
// rivers run spring to mouth), and a boat on one is carried along at Stream (Current). Rowing upstream it goes at a
// walk, downstream a little faster than one runs.
using System;
using Hearthwick.World;

namespace Hearthwick.Boats.Model
{
    public static class Rowing
    {
        // ---- the hull (the sketch has the same)
        public const float HalfLen = 1.5f, Beam = 1.24f, Depth = 0.5f, Sheer = 0.13f, Rocker = 0.16f, Transom = 0.36f, Skin = 0.035f;
        /// <summary>How deep the hull's bottom lies under the surface (the boat's origin is on the water).</summary>
        public const float Draft = 0.24f;
        /// <summary>The rowing thwart (its top, over the hull's bottom), the stern seat, the oarlocks (along the hull).</summary>
        public const float SeatZ = 0f, SeatY = 0.3f, SternZ = 1.0f, LockZ = 0.2f;
        /// <summary>The oars: their length, the grip at the handle, the blade at the far end; how far from the handle the
        /// oar lies in its lock.</summary>
        public const float Oar = 1.9f, Grip = 0.12f, Blade = 0.46f, Inboard = 0.4f;
        /// <summary>Water shallower than this under the hull runs it aground (it stops there).</summary>
        public const float MinDepth = Draft + 0.16f;

        /// <summary>How high the gunwale is at t (-1 the bow .. 1 the stern), over the hull's bottom.</summary>
        public static float Top(float t) => Depth + Sheer * t * t * (t < 0 ? 1.25f : 1f);
        /// <summary>How high the keel is at t (the bottom rises to either end, the bow more).</summary>
        public static float Bottom(float t) => Rocker * t * t * (t < 0 ? 1.3f : 0.7f);
        /// <summary>Half the hull's width at the gunwale at t: closing to a point at the bow, open at the stern (the transom).</summary>
        public static float Half(float t) => t < 0
            ? Beam * 0.5f * MathF.Pow(MathF.Max(0f, 1f - t * t), 0.62f)
            : Beam * 0.5f * (1f - (1f - Transom / (Beam * 0.5f)) * MathF.Pow(t, 2.2f));

        /// <summary>Where the oar pivots in its lock (starboard; port is -x), over the hull's bottom.</summary>
        public static float LockX => Half(LockZ / HalfLen) + 0.01f;
        public static float LockY => Top(LockZ / HalfLen) + 0.09f;

        // ---- going
        /// <summary>Speeds through the water (m/s): rowing, with long hard strokes (Shift), gently (Ctrl), backing water.
        /// On still water rowing beats walking (PlayerCharacter.WalkSpeed 2.6); with a river's Stream against it it is a
        /// walk, with it a little more than a run (RunSpeed 5.6).</summary>
        public const float Cruise = 4.3f, Fast = 5.6f, Slow = 2.0f, Back = 1.6f;
        /// <summary>How fast a river carries a boat down to the sea (m/s), in its channel.</summary>
        public const float Stream = 1.7f;
        /// <summary>How fast it turns (rad/s) at speed; on the spot a little slower.</summary>
        public const float Turn = 0.95f;

        /// <summary>What the boat is doing: its speed along the bow (negative: astern), how fast it turns (rad/s, + to
        /// port as yaw goes), where the stroke is (0..1) and how hard they row (-1 backing .. 1 pulling, 0 resting).</summary>
        public struct Motion
        {
            public float Speed, Turn, Phase, Effort;
        }

        /// <summary>The sweep at the catch and at the finish (the hands reach toward the stern, then come in to the chest:
        /// the rower's arms are short).</summary>
        public const float CatchSweep = 0.45f, FinishSweep = -0.3f;

        static float Smooth(float x) { x = Math.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>Strokes a second: slow off the mark, quicker as the boat runs.</summary>
        public static float Rate(float speed) => 0.42f + 0.1f * MathF.Min(MathF.Abs(speed), Fast);

        /// <summary>How much of the stroke's push is in the water at phase u (0 on the recovery).</summary>
        public static float Push(float u) => u < 0.5f ? MathF.Sin(MathF.PI * u / 0.5f) : 0f;

        /// <summary>One step of rowing: forward (-1 .. 1, the stick), steer (-1 left .. 1 right), fast (Shift), slow
        /// (Ctrl), hindered (the storm's wind against them, 0..1), strong (how much more a good meal lets them pull).</summary>
        public static void Step(ref Motion m, float forward, float steer, bool fast, bool slow, float hindered, float dt, float strong = 0f)
        {
            float want = forward > 0.1f ? forward : forward < -0.1f ? forward : MathF.Abs(steer) > 0.1f ? 0.6f : 0f;
            m.Effort = MoveToward(m.Effort, want, dt * 2.5f);
            Advance(ref m, dt);
            float target = forward > 0.1f ? (fast ? Fast : slow ? Slow : Cruise) * forward
                : forward < -0.1f ? Back * forward : 0f;
            target *= (1f - 0.6f * hindered) * (1f + strong);
            // each stroke drives it on (its push), it glides between them, and the water slows it when nobody rows
            float push = MathF.Abs(m.Effort) > 0.05f ? 0.35f + 1.6f * Push(m.Phase) : 0f;
            if (target != 0f) m.Speed += (target - m.Speed) * MathF.Min(1f, push * 1.1f * dt);
            else m.Speed -= m.Speed * MathF.Min(1f, 0.45f * dt);
            if (MathF.Abs(m.Speed) < 0.01f && target == 0f) m.Speed = 0f;
            float turn = -steer * Turn * (0.65f + 0.35f * MathF.Min(1f, MathF.Abs(m.Speed) / 2f)) * (forward < -0.1f ? -1f : 1f);
            m.Turn = MoveToward(m.Turn, turn, dt * 2.2f);
        }

        /// <summary>The river's current at p (x, z in m/s): down its channel from spring to mouth at Stream, easing off
        /// over its banks and where it runs out into the lake or the sea; nothing on still water.</summary>
        public static (float X, float Z) Current(float x, float z)
        {
            var p = new P2(x, z);
            float d = WorldLayout.RiverDist(p, out var river, out float along);
            if (river == null) return (0f, 0f);
            float half = river.HalfWidthAt(along);
            float k = 1f - Smooth((d - (half - 1.5f)) / 2.5f);
            // (out into the sea, and into the lake at its end)
            k *= Smooth((WorldLayout.CoastDist(x, z) - 6f) / 24f);
            k *= Smooth((river.Length - along) / 12f + (river.Flat ? 1f : 0f));
            if (k <= 0.001f) return (0f, 0f);
            // downstream: the way `along` grows
            WorldLayout.RiverDist(new P2(x + 1f, z), out var r1, out float ax);
            WorldLayout.RiverDist(new P2(x, z + 1f), out var r2, out float az);
            float fx = r1 == river ? ax - along : 0f, fz = r2 == river ? az - along : 0f;
            float l = MathF.Sqrt(fx * fx + fz * fz);
            if (l < 1e-3f) return (0f, 0f);
            return (fx / l * Stream * k, fz / l * Stream * k);
        }

        /// <summary>Moves the stroke on (as a copy of someone else's boat does too, from their effort and speed alone).</summary>
        public static void Advance(ref Motion m, float dt)
        {
            if (MathF.Abs(m.Effort) < 0.05f) return;
            float p = m.Phase + Rate(m.Speed) * dt * MathF.Sign(m.Effort);
            m.Phase = p - MathF.Floor(p);
        }

        /// <summary>The oars at a point of the stroke: sweep (radians from square, + the blade toward the bow), dip
        /// (radians down from level, the blade side) and feather (0 the blade upright .. 1 flat), at effort (0 resting:
        /// the oars lie out square with their blades on the water).</summary>
        public static (float Sweep, float Dip, float Feather) Stroke(float u, float effort)
        {
            float pull = u < 0.5f ? Smooth(u / 0.5f) : 1f - Smooth((u - 0.5f) / 0.5f);
            float sweep = CatchSweep + (FinishSweep - CatchSweep) * pull;
            // in the water through the drive, out (and flat) through the recovery
            float inWater = Smooth((u - 0.0f) / 0.05f) * (1f - Smooth((u - 0.45f) / 0.08f)) + Smooth((u - 0.95f) / 0.05f);
            float dip = DipOut + (DipIn - DipOut) * Math.Clamp(inWater, 0f, 1f);
            float feather = Smooth((u - 0.5f) / 0.08f) * (1f - Smooth((u - 0.88f) / 0.08f));
            float w = Smooth(MathF.Abs(effort) / 0.4f);
            return (0.05f + (sweep - 0.05f) * w, DipRest + (dip - DipRest) * w, feather * w);
        }

        /// <summary>The blade's tip this far under the water through the drive / over it on the recovery; resting on it.</summary>
        static float DipAt(float tipUnder) => MathF.Asin(Math.Clamp((LockY - Draft + tipUnder) / (Oar - Inboard), -1f, 1f));
        public static readonly float DipIn = DipAt(0.14f), DipOut = DipAt(-0.12f), DipRest = DipAt(0.02f);

        /// <summary>The way an oar runs from its lock out to its blade (boat frame: x starboard, y up, z astern) for side
        /// (-1 port, 1 starboard).</summary>
        public static (float X, float Y, float Z) OarDir(int side, float sweep, float dip)
        {
            float c = MathF.Cos(dip);
            return (side * c * MathF.Cos(sweep), -MathF.Sin(dip), -c * MathF.Sin(sweep));
        }

        /// <summary>Where the oar's handle is (boat frame, y over the hull's bottom).</summary>
        public static (float X, float Y, float Z) Handle(int side, float sweep, float dip)
        {
            var d = OarDir(side, sweep, dip);
            return (side * LockX - d.X * Inboard, LockY - d.Y * Inboard, LockZ - d.Z * Inboard);
        }

        static float MoveToward(float a, float b, float step) => MathF.Abs(b - a) <= step ? b : a + MathF.Sign(b - a) * step;
    }
}
