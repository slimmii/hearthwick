// The paraglider's numbers and its flight (engine-free: the player flies it, Player/PlayerCharacter.Glide.cs, and
// Tests/ModelTest flies it from every summit to see that each one glides down into the valley).
//
// A wing flies at its own airspeed and sinks at its own rate: the polar. Trim is hands up, the speed bar (Shift) flies
// faster and sinks a lot more, the brakes (Ctrl) slow it and it sinks a little more; turning sinks more too. Airspeed
// and sink ease toward the polar's, so a dive carries on a little and the canopy takes a moment to catch a fall.
// The only air that rises is over a burning campfire (Campfire/Model/Campfires.cs): a column of warm air that lifts a
// wing circling in it, strongest over the fire and weaker toward its top. Fires are shared, so the lift is the same in
// every game.
using System;
using System.Collections.Generic;
using Hearthwick.Campfire.Model;

namespace Hearthwick.Paragliding.Model
{
    public static class Glider
    {
        /// <summary>The ground (or the water) must lie this far below to open the wing: more than a double jump gets to off a
        /// low eave (5 m) or running down a hillside. Over a fire's heat only this: more than one jump (1 m), so it takes the
        /// second one (2 m).</summary>
        public const float MinClear = 6f, ThermalClear = 1.5f;
        /// <summary>Lift (m/s) over which a fire's heat counts for opening low.</summary>
        public const float ThermalOpen = 0.6f;
        /// <summary>Seconds the canopy takes to fill and rise over the pilot, and to fold away again.</summary>
        public const float OpenTime = 0.75f, StowTime = 0.4f;
        /// <summary>Airspeed (m/s): trim, on the speed bar, on the brakes.</summary>
        public const float Trim = 9f, Fast = 13.5f, Slow = 5.5f;
        /// <summary>Sink (m/s) at each of those.</summary>
        public const float TrimSink = 1.1f, FastSink = 3.2f, SlowSink = 1.6f;
        /// <summary>How fast it turns at trim (rad/s); slower, it turns tighter (up to TurnSlowMax times).</summary>
        public const float Turn = 1.1f, TurnSlowMax = 1.5f;
        /// <summary>A full turn sinks this much more (a fraction of the sink).</summary>
        public const float TurnSink = 0.4f;
        /// <summary>How fast airspeed and sink ease toward the polar's (1/s); while the canopy fills it catches the fall
        /// quicker.</summary>
        public const float Accel = 1.6f, SinkEase = 2.2f, CatchEase = 4.5f;
        /// <summary>A racing wing (Soaring/: lent for the contest) flies so many times as fast, and sinks so many times as much.</summary>
        public const float RaceSpeed = 1.5f, RaceSink = 2.3f;
        /// <summary>A fire's column of warm air: its radius (where it is down to a third), how fast it rises over a fire
        /// in full flame, full up to ThermalFull over the fire and none above ThermalTop.</summary>
        public const float ThermalRadius = 13f, ThermalRise = 4.5f, ThermalFull = 50f, ThermalTop = 130f;
        /// <summary>Bank (radians) for a turn: tan(bank) = speed * turn rate / g, never more than this.</summary>
        public const float MaxBank = 0.6f, G = 9.8f;

        /// <summary>Airspeed and sink for the bar: -1 full brakes .. 0 trim .. 1 the speed bar.</summary>
        public static (float Speed, float Sink) Polar(float bar)
        {
            bar = Math.Clamp(bar, -1f, 1f);
            return bar >= 0f ? (Lerp(Trim, Fast, bar), Lerp(TrimSink, FastSink, bar * bar)) : (Lerp(Trim, Slow, -bar), Lerp(TrimSink, SlowSink, bar * bar));
        }

        /// <summary>How fast it turns at this airspeed, for a full turn (rad/s).</summary>
        public static float TurnRate(float speed) => Turn * Math.Min(TurnSlowMax, Trim / Math.Max(speed, 3f));

        /// <summary>The bank of a turn at this yaw rate (rad/s, positive turning to the left) and airspeed: the roll about
        /// the way back (+z), positive dipping the left wing, into a left turn.</summary>
        public static float Bank(float yawRate, float speed) => Math.Clamp(MathF.Atan(speed * yawRate / G), -MaxBank, MaxBank);

        /// <summary>The warm air rising here (m/s) over the burning fires; ground(x, z) is the height of the ground.</summary>
        public static float Lift(IReadOnlyList<Fire> fires, double now, float x, float y, float z, Func<float, float, float> ground)
        {
            if (fires == null || fires.Count == 0) return 0f;
            float lift = 0f, reach = 3f * ThermalRadius;
            foreach (var f in fires)
            {
                float dx = x - f.X, dz = z - f.Z, d2 = dx * dx + dz * dz;
                if (d2 > reach * reach) continue;
                float flame = f.Flame(now);
                if (flame <= 0f) continue;
                float h = y - ground(f.X, f.Z);
                if (h < -2f || h > ThermalTop) continue;
                float up = h <= ThermalFull ? 1f : 1f - (h - ThermalFull) / (ThermalTop - ThermalFull);
                lift += ThermalRise * flame * MathF.Exp(-d2 / (ThermalRadius * ThermalRadius)) * up * up * (3f - 2f * up);
            }
            return lift;
        }

        /// <summary>A wing in the air: where it is, the way it flies (yaw: facing (-sin, 0, -cos)), its airspeed and how fast
        /// it climbs (negative: sinks).</summary>
        public struct Flight
        {
            public float X, Y, Z, Yaw, Speed, Vy;
            /// <summary>It is a racing wing.</summary>
            public bool Racing;

            /// <summary>A step: turn -1..1 (positive to the left, the yaw growing), the bar, the rising air, how far the
            /// canopy is open (0..1: filling, it catches a fall quicker) and the wind that holds one back (0..1).</summary>
            public void Step(float dt, float turn, float bar, float lift = 0f, float open = 1f, float hold = 0f)
            {
                var (want, sink) = Polar(bar);
                if (Racing) { want *= RaceSpeed; sink *= RaceSink; }
                want *= 1f - 0.55f * Math.Clamp(hold, 0f, 1f);
                turn = Math.Clamp(turn, -1f, 1f);
                Speed += (want - Speed) * (1f - MathF.Exp(-Accel * dt));
                Yaw += turn * TurnRate(Speed) * dt;
                float target = -sink * (1f + TurnSink * Math.Abs(turn)) + lift;
                float ease = open < 1f ? CatchEase : SinkEase;
                Vy += (target - Vy) * (1f - MathF.Exp(-ease * dt));
                X += -MathF.Sin(Yaw) * Speed * dt;
                Z += -MathF.Cos(Yaw) * Speed * dt;
                Y += Vy * dt;
            }
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
