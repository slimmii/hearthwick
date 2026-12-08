// The player on a seat (World/Seats.cs). The interact key by a free seat walks the player to where one sits down from (a
// step in front of it), turns them round and hops them up onto it; a move key, Space or the interact key (with nothing
// else to use) gets them up again, back onto the floor in front. The body is carried (no physics) the whole time, the
// rig sits (RigPose.Sit, its legs from the seat's reach). Taking the seat away (its prop moved, the lot edited) stands
// them up where they are.
//
// A bed is a seat too (Seat.Bed): one climbs in from beside it and lies on one's back, the rig in the Sleep pose tipped
// back onto the pillow as a resident in bed is and as a fainted player lies (PlayerCharacter.Faint.cs: the same tilt and
// lift, so another player's copy of them lies the same: Net/NetFeature.cs sends it as the lean).
using System;
using Godot;
using Hearthwick.Characters;
using Hearthwick.World;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>The seat the player sits on, or is walking to or getting up from; null when not.</summary>
        public Seat Seated { get; private set; }
        /// <summary>Settled on the seat (not on the way to it, sitting down or getting up).</summary>
        public bool Sitting => Seated != null && sitPhase == SitPhase.On;
        /// <summary>Playing the guitar on the seat (Campfire/GuitarFeature.cs): the rig sits with it (RigPose.Guitar).
        /// Getting up puts it away.</summary>
        public bool Strumming;
        /// <summary>How far they lie in a bed: 0 not .. 1 lying on their back (it runs with climbing in and out).</summary>
        public float Lie { get; private set; }
        /// <summary>Lying settled in a bed.</summary>
        public bool InBed => Sitting && Seated.Bed;

        enum SitPhase { None, Walk, Down, On, Up }
        SitPhase sitPhase;
        float sitT, sitYawFrom;
        Vector3 sitFrom;
        const float SitWalkSpeed = 2.2f, SitWalkMax = 2.5f, SitDownTime = 0.5f, SitUpTime = 0.42f, SitHop = 0.1f;

        /// <summary>Goes and sits down on a seat (false: someone else is on it).</summary>
        public bool SitOn(Seat s)
        {
            if (s == null || !s.IsUsable || !Seats.Claim(s, this)) return false;
            LeaveLadder();
            Velocity = Vector3.Zero;
            climbT = -1f; Rig.Climb = 0f; flipT = -1f; Rig.Flip = 0f; hopped = false;
            Seated = s; sitPhase = SitPhase.Walk; sitT = 0f;
            return true;
        }

        /// <summary>Gets up from the seat (now: straight onto the floor in front of it).</summary>
        public void StandUp(bool now = false)
        {
            if (Seated == null) return;
            if (now || sitPhase == SitPhase.Walk) { LeaveSeat(sitPhase != SitPhase.Walk); return; }
            if (sitPhase == SitPhase.Up) return;
            Strumming = false;
            // (from a bed: from where the feet are, not the body lowered under them: LieStep)
            sitFrom = GlobalPosition + Vector3.Up * Lying(Lie, Rig.Scale.Y).Lift; sitT = 0f;
            sitPhase = SitPhase.Up;
        }

        void LeaveSeat(bool toFront)
        {
            if (Seated == null) return;
            if (toFront) GlobalPosition = Seated.Stand;
            Seats.Release(this);
            Seated = null; sitPhase = SitPhase.None; Strumming = false;
            Velocity = new Vector3(0, -1f, 0);
            if (Rig.Pose is RigPose.Sit or RigPose.Guitar || (Lie > 0f && Rig.Pose == RigPose.Sleep)) Rig.Pose = RigPose.Normal;
            if (Lie > 0f) { Lie = 0f; Rig.Rotation = new Vector3(0, Facing, 0); Rig.Position = Vector3.Zero; }
        }

        void SitStep(float dt, Vector3 wish, bool jump)
        {
            var s = Seated;
            if (s.Removed)
            {
                // (the lot was rebuilt round the chair: the same place again, if it is still there)
                var again = Seats.Find(s.Owner, s.Key, s.Turned);
                if (again != null && again.At.DistanceTo(s.At) < 0.05f && Seats.Claim(again, this)) Seated = s = again;
                else { LeaveSeat(sitPhase is SitPhase.On or SitPhase.Down); return; }
            }
            if (!s.IsUsable) { LeaveSeat(sitPhase is SitPhase.On or SitPhase.Down); return; }
            Velocity = Vector3.Zero;
            moveSpeed = 0f; Immersion = 0f; Swimming = false; Ledge = null;
            rigDrop = 0f; Rig.Position = Vector3.Zero;
            Rig.Swimming = false; Rig.WaterLine = float.NaN; Rig.VerticalSpeed = 0f; Rig.Grounded = true; Rig.Speed = 0f;
            Rig.SitReach = s.Reach;
            bool leave = wish.LengthSquared() > 0.09f || jump;
            var seatAt = s.RigAt(Rig);
            switch (sitPhase)
            {
                case SitPhase.Walk:
                {
                    // to the stand point in front of the seat (pushing a key calls it off)
                    if (leave) { LeaveSeat(false); return; }
                    sitT += dt;
                    var to = s.Stand - GlobalPosition; to.Y = 0;
                    float d = to.Length();
                    if (d < 0.05f || sitT > SitWalkMax)
                    {
                        sitPhase = SitPhase.Down; sitT = 0f; sitFrom = GlobalPosition; sitYawFrom = Facing;
                        break;
                    }
                    var dir = to / d;
                    var p = GlobalPosition + dir * Mathf.Min(SitWalkSpeed * dt, d);
                    p.Y = Mathf.Lerp(GlobalPosition.Y, s.Stand.Y, 1f - Mathf.Exp(-dt * 12f));
                    GlobalPosition = p;
                    Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-dir.X, -dir.Z), 1f - Mathf.Exp(-dt * 12f));
                    Rig.Pose = RigPose.Normal; Rig.Speed = SitWalkSpeed; moveSpeed = SitWalkSpeed;
                    break;
                }
                case SitPhase.Down:
                {
                    // turn round, then a little hop back up onto the seat (it is higher than the hips: these are short legs)
                    sitT = Mathf.Min(1f, sitT + dt / SitDownTime);
                    float k = Mathf.SmoothStep(0f, 1f, sitT);
                    Facing = Mathf.LerpAngle(sitYawFrom, s.Yaw, Mathf.Min(1f, sitT * 2.5f));
                    float move = Mathf.SmoothStep(0.25f, 1f, sitT);
                    GlobalPosition = sitFrom.Lerp(seatAt, move) + Vector3.Up * (Mathf.Sin(Mathf.Pi * move) * SitHop);
                    Rig.Pose = sitT > 0.3f ? RigPose.Sit : RigPose.Normal;
                    if (k >= 1f) sitPhase = SitPhase.On;
                    if (leave && sitT > 0.3f) StandUp();
                    break;
                }
                case SitPhase.On:
                    GlobalPosition = seatAt;
                    Facing = Mathf.LerpAngle(Facing, s.Yaw, 1f - Mathf.Exp(-dt * 12f));
                    Rig.Pose = Strumming ? RigPose.Guitar : RigPose.Sit;
                    if (leave) StandUp();
                    break;
                case SitPhase.Up:
                {
                    // a hop down off the front, onto the floor where one stood to sit down
                    sitT = Mathf.Min(1f, sitT + dt / SitUpTime);
                    float k = Mathf.SmoothStep(0f, 1f, sitT);
                    GlobalPosition = sitFrom.Lerp(s.Stand, k) + Vector3.Up * (Mathf.Sin(Mathf.Pi * k) * SitHop);
                    Rig.Pose = sitT < 0.4f ? RigPose.Sit : RigPose.Normal;
                    if (sitT >= 1f) LeaveSeat(true);
                    break;
                }
            }
            if (s.Bed) LieStep();
            else Rig.Rotation = new Vector3(0, Facing, 0);
        }

        /// <summary>In a bed: the sit's phases tip them back onto the pillow (Lie follows how far in they are), the rig in the
        /// Sleep pose once they are half way down, and the body lowered by the lift that puts the back on the mattress.</summary>
        void LieStep()
        {
            Lie = sitPhase switch
            {
                SitPhase.Down => Mathf.SmoothStep(0.3f, 1f, sitT),
                SitPhase.On => 1f,
                SitPhase.Up => 1f - Mathf.SmoothStep(0f, 0.6f, sitT),
                _ => 0f,
            };
            if (Rig.Pose is RigPose.Sit or RigPose.Sleep) Rig.Pose = Lie > 0.4f ? RigPose.Sleep : RigPose.Normal;
            var (tilt, lift) = Lying(Lie, Rig.Scale.Y);
            Rig.Rotation = new Vector3(tilt, Facing, 0);
            Rig.Position = new Vector3(0, lift, 0);
            // (the feet stay where the bed puts them: the lift raises the back onto the mattress, so the body goes down by it)
            GlobalPosition -= Vector3.Up * lift;
        }
    }
}
