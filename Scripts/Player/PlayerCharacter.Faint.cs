// Fainting: the storm at the world's end throws the player down (World/Storm.cs). Down, they lie on their back where
// they fell (or float on it), without control, until WakeUp gets them on their feet again. The lying is the rig's Sleep
// pose with the whole rig tipped back, as a sleeper in bed is (Villagers/Resident.cs); remote copies get the tilt with
// the state (Net/NetFeature.cs, RemotePlayer.cs).
using System;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>Thrown down: lying where they fell, no control, until WakeUp.</summary>
        public bool Fainted { get; private set; }
        /// <summary>How far down: 0 on their feet .. 1 lying.</summary>
        public float Down { get; private set; }
        /// <summary>Something holds the player back (the storm's wind): 0 nothing .. 1 they hardly get on.</summary>
        public float Hindered;

        /// <summary>How far the rig tips back to lie on the ground, and how far it is lifted so the back rests on it.</summary>
        public const float LieTilt = Mathf.Pi * 0.5f - 0.1f, LieLift = 0.2f;
        /// <summary>The rig's tilt (radians back) and lift (metres) for being this far down.</summary>
        public static (float Tilt, float Lift) Lying(float down, float size)
        {
            float t = Mathf.SmoothStep(0f, 1f, down);
            return (LieTilt * t, LieLift * size * t);
        }

        /// <summary>Falls over and stays down (off a ladder, a seat or the rock first).</summary>
        public void Faint()
        {
            if (Fainted) return;
            Fainted = true;
            EndDive();
            LeaveLadder(); LeaveSeat(false); EndCliff(); CliffLean = 0f; StowGlider();
            climbT = -1f; Rig.Climb = 0f; flipT = -1f; Rig.Flip = 0f;
        }

        /// <summary>Gets up again (it takes a moment: Down runs back to 0).</summary>
        public void WakeUp() => Fainted = false;

        /// <summary>A step of being down or getting up. False when on their feet (nothing done).</summary>
        bool FaintStep(float dt)
        {
            Down = Mathf.MoveToward(Down, Fainted ? 1f : 0f, dt * (Fainted ? 1.5f : 0.9f));
            if (Down <= 0f)
            {
                if (Rig.Pose == RigPose.Sleep) Rig.Pose = RigPose.Normal;
                return false;
            }
            var w = GameWorld.Current;
            float water = w != null ? w.Terrain.WaterAt(GlobalPosition.X, GlobalPosition.Z) : float.NaN;
            bool wet = !float.IsNaN(water);
            float size = Rig.Scale.Y;
            bool afloat = wet && water - w.Terrain.HeightAt(GlobalPosition) > SwimOut * size;
            var v = Velocity;
            // what speed there was dies away; on land they drop, in deep water they float on their back
            float slow = 1f - Mathf.Exp(-dt * (afloat ? 1.5f : 6f));
            v.X += (0f - v.X) * slow; v.Z += (0f - v.Z) * slow;
            // (from deep down they float up, not shoot up)
            if (afloat) v.Y = Mathf.Clamp(v.Y + ((water - 0.28f * size - GlobalPosition.Y) * 28f - v.Y * 7f) * dt, -3f, 2.5f);
            else { if (IsOnFloor()) v.Y = Math.Min(v.Y, 0f); v.Y -= Gravity * dt; }
            Velocity = v;
            FloorSnapLength = afloat ? 0f : 0.4f;
            MoveAndSlide();
            StayInWorld();
            Swimming = false; Immersion = wet ? Math.Max(0f, water - GlobalPosition.Y) : 0f; Ledge = null;
            moveSpeed = new Vector2(Velocity.X, Velocity.Z).Length();
            Rig.Pose = Down > 0.3f ? RigPose.Sleep : RigPose.Normal;
            Rig.Speed = 0f; Rig.Grounded = true; Rig.VerticalSpeed = 0f;
            Rig.Swimming = false; Rig.WaterLine = float.NaN;
            var (tilt, lift) = Lying(Down, size);
            Rig.Rotation = new Vector3(tilt, Facing, 0);
            rigDrop = 0f;
            Rig.Position = new Vector3(0, lift, 0);
            return true;
        }
    }
}
