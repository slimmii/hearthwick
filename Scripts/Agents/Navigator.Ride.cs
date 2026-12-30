// An agent on horseback (Navigator.cs): the horse's own way (Horses/HorseWay.cs) and a rider's keys. A horse at a canter needs
// some five metres to turn round in, so a point of the way is not ridden at flat out from wherever one is: what lies behind is
// turned to on the spot, and before a corner the reins are taken in, or it goes round and round the point and never gets there.
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.Horses;

namespace Hearthwick.Agents
{
    public sealed partial class Navigator
    {
        HorseWay ride;
        /// <summary>The way to where the goal has got to since (it moves), while it is worked out.</summary>
        HorseWay rideNext;
        /// <summary>The horse was meant to get on since the last frame (standing to turn, or while the way is worked out, is not being stuck).</summary>
        bool urged;
        /// <summary>A horse does not get nearer than this: whoever rides there gets off for the rest.</summary>
        const float RideWithin = 3f;

        void PlanRide(Horse horse)
        {
            float within = Math.Max(RideWithin, Within);
            ride = new HorseWay(world, horse.GlobalPosition, Goal, within);
            urged = false;
            State = NavState.Walking;
        }

        void Ride(Horse horse, Vector3 me, float dt)
        {
            if (rideNext != null && (rideNext.Next(me, dt, false) != null || rideNext.State is HorseWay.Phase.Arrived or HorseWay.Phase.Failed)) { ride = rideNext; rideNext = null; }
            var next = ride.Next(me, dt, urged);
            float left = Flat(Goal - me);
            Remaining = left;
            urged = false;
            if (ride.State == HorseWay.Phase.Arrived && rideNext == null)
            {
                Finish(NavState.Arrived, left <= Math.Max(RideWithin, Within) + 0.5f ? "arrived (still on horseback)"
                    : $"as near as the horse gets, {left:0} m from it: get off (horse_mount dismount=true), then walk_to for the rest");
                return;
            }
            if (ride.State == HorseWay.Phase.Failed && rideNext == null)
            {
                Finish(NavState.Failed, $"no way on for a horse from ({me.X:0}, {me.Z:0}), {left:0} m short: get off (horse_mount dismount=true) and walk_to from here");
                return;
            }
            // (no point to head for while the way is worked out: it stands, turning to where it is to go)
            var d = (next ?? Goal) - me;
            float diff = Mathf.AngleDifference(horse.Yaw, Mathf.Atan2(-d.X, -d.Z)), off = Mathf.Abs(diff);
            float want = next == null ? 0f : pace switch { Pace.Walk => Horse.WalkSpeed, Pace.Sprint => Horse.GallopSpeed, _ => Horse.CanterSpeed };
            if (off > 1f) want = 0f;
            else if (off > 0.5f) want = Math.Min(want, Horse.WalkSpeed);
            else if (off > 0.2f) want = Math.Min(want, Horse.TrotSpeed);
            // the reins in before a corner, and for the last stretch (it slows down by 8 m/s a second)
            float corner = ride.Bend > 1f ? Horse.WalkSpeed : ride.Bend > 0.4f ? Horse.TrotSpeed : Horse.GallopSpeed;
            want = Math.Min(want, MathF.Sqrt(corner * corner + 2f * 6f * Math.Max(0f, ride.ToNext - 1.5f)));
            want = Math.Min(want, MathF.Sqrt(Horse.WalkSpeed * Horse.WalkSpeed + 2f * 6f * Math.Max(0f, left - RideWithin)));

            Hold(GameInput.Left, Mathf.Clamp(diff * 2f, 0f, 1f));
            Hold(GameInput.Right, Mathf.Clamp(-diff * 2f, 0f, 1f));
            // the keys know three paces, walk, canter and gallop: what lies between is kept by letting go now and then
            float speed = horse.MoveSpeed;
            bool on = want > 0.1f && speed < want + 0.3f;
            Hold(GameInput.Forward, on ? 1f : 0f);
            Hold(GameInput.Walk, on && want <= Horse.WalkSpeed + 0.1f ? 1f : 0f);
            Hold(GameInput.Sprint, on && want > Horse.CanterSpeed + 0.5f ? 1f : 0f);
            urged = want > 0.1f;
            if (ride.Hop) { Input.ActionPress(Names.Of(GameInput.Jump)); jumpHeld = true; }
        }

        static void Hold(string key, float strength)
        {
            if (strength > 0.03f) Input.ActionPress(Names.Of(key), strength);
            else if (!GameInput.Held.ContainsKey(key)) Input.ActionRelease(Names.Of(key));
        }
    }
}
