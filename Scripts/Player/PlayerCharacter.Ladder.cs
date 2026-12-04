// The player on a ladder (World/Ladders.cs). Walking into a ladder's foot gets on it, and so does heading for its hatch
// from the floor above (or falling into it). On it, the key that got you on keeps you going (up from the foot, down from the hatch) and the
// opposite one turns back; letting go of the keys hangs on, Shift climbs faster, Space drops off. At the top the body
// steps off onto the floor beside the hatch, at the bottom it just stands there again. The body is carried along the
// ladder (no physics), the rig climbs hand over hand (RigPose.Ladder, driven by the height).
using System;
using Godot;
using Hearthwick.Characters;
using Hearthwick.World;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>The ladder being climbed, or null.</summary>
        public Ladder OnLadder { get; private set; }
        /// <summary>How far up it the feet are, in metres.</summary>
        public float LadderHeight { get; private set; }

        const float LadderSpeed = 1.7f, LadderFast = 2.6f, LadderOnTime = 0.22f, LadderOffTime = 0.42f;
        int ladderWay;                // +1: the key that got us on climbs up, -1: down
        Vector3 ladderWish;           // the way that key points
        float ladderOn;               // 0..1 getting onto the ladder from where we stood
        Vector3 ladderFrom;
        float ladderOff = -1f;        // 0..1 stepping off at the top
        Vector3 ladderOffFrom;
        Ladder ladderLeft;            // the one just climbed down (not grabbed again until the keys are let go)
        float ladderWait;             // just stepped off at the top: the keys held do nothing for a moment
        bool ladderDropped;           // let go with Space: no ladder catches the fall (not the hatch just dropped through either)

        /// <summary>Walking: gets on a ladder when one is in reach and the stick points at it. True when it did.</summary>
        bool TryLadder(ref Vector3 wish, bool controls)
        {
            if (ladderWait > 0f)
            {
                // (still holding the key that climbed: don't walk straight back into the hatch)
                ladderWait = wish.LengthSquared() < 0.04f ? 0f : ladderWait - (float)GetPhysicsProcessDeltaTime();
                wish = Vector3.Zero;
                return false;
            }
            if (ladderDropped) { if (!IsOnFloor()) return false; ladderDropped = false; }
            if (ladderLeft != null && (wish.LengthSquared() < 0.04f || GlobalPosition.DistanceTo(ladderLeft.Foot) > 1.5f)) ladderLeft = null;
            if (!controls) return false;
            var l = Ladders.Grab(GlobalPosition, wish, !IsOnFloor() && Velocity.Y < -0.5f, out bool fromTop);
            if (l == null || (l == ladderLeft && !fromTop)) return false;
            OnLadder = l;
            LadderHeight = fromTop ? l.Height : Mathf.Clamp(GlobalPosition.Y - l.Foot.Y, 0f, l.Height);
            ladderWay = fromTop ? -1 : 1;
            // (fallen into the hatch with the keys let go: toward the ladder carries on down)
            ladderWish = wish.LengthSquared() >= 0.04f ? wish.Normalized() : l.Facing;
            ladderOn = 0f; ladderOff = -1f;
            ladderFrom = GlobalPosition;
            ladderLeft = null;
            Velocity = Vector3.Zero;
            hopped = false;
            return true;
        }

        /// <summary>On the ladder: climbs with the stick, steps off at the top, stands down at the bottom, Space lets go.</summary>
        void LadderStep(float dt, Vector3 wish, bool jump, bool fast)
        {
            var l = OnLadder;
            Velocity = Vector3.Zero;
            moveSpeed = 0f; Immersion = 0f; Swimming = false; Ledge = null;
            rigDrop = 0f; Rig.Position = Vector3.Zero;
            Rig.Swimming = false; Rig.WaterLine = float.NaN; Rig.VerticalSpeed = 0f; Rig.Grounded = true;

            if (ladderOff >= 0f)
            {
                // stepping off at the top: a small step up and over onto the floor
                ladderOff += dt / LadderOffTime;
                float t = Mathf.Min(ladderOff, 1f), k = Mathf.SmoothStep(0f, 1f, t);
                GlobalPosition = ladderOffFrom.Lerp(l.Exit, k) + Vector3.Up * (Mathf.Sin(t * Mathf.Pi) * 0.1f);
                var d = l.Exit - ladderOffFrom;
                if (new Vector2(d.X, d.Z).LengthSquared() > 1e-4f) Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-d.X, -d.Z), 1f - Mathf.Exp(-dt * 12f));
                Rig.Rotation = new Vector3(0, Facing, 0);
                Rig.Pose = RigPose.Normal; Rig.Speed = 2.2f;
                if (t >= 1f) { LeaveLadder(); ladderWait = 0.5f; }
                return;
            }

            ladderOn = Mathf.Min(1f, ladderOn + dt / LadderOnTime);
            float along = wish.Dot(ladderWish);
            int move = along > 0.3f ? ladderWay : along < -0.3f ? -ladderWay : 0;
            LadderHeight = Mathf.Clamp(LadderHeight + move * (fast ? LadderFast : LadderSpeed) * dt, 0f, l.Height);
            GlobalPosition = ladderFrom.Lerp(l.At(LadderHeight), Mathf.SmoothStep(0f, 1f, ladderOn));
            Facing = Mathf.LerpAngle(Facing, l.Yaw, 1f - Mathf.Exp(-dt * 16f));
            Rig.Rotation = new Vector3(0, Facing, 0);
            Rig.Pose = RigPose.Ladder; Rig.Speed = 0f;

            if (jump || (l.Usable != null && !l.Usable()))
            {
                // let go: a little push off backwards
                LeaveLadder(); ladderLeft = l; ladderDropped = true;
                Velocity = -l.Facing * 1.6f + Vector3.Up * 1.5f;
            }
            else if (move > 0 && LadderHeight >= l.Height - 1e-3f && ladderOn >= 1f) { ladderOff = 0f; ladderOffFrom = GlobalPosition; }
            else if (move < 0 && LadderHeight <= 1e-3f && ladderOn >= 1f) { LeaveLadder(); ladderLeft = l; }
        }

        void LeaveLadder()
        {
            if (OnLadder == null) return;
            OnLadder = null; ladderOff = -1f; LadderHeight = 0f;
            if (Rig.Pose == RigPose.Ladder) Rig.Pose = RigPose.Normal;
        }
    }
}
