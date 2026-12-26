// Diving: afloat in water deep enough (DiveMin), Ctrl takes the swimmer under. Under water they swim where the camera
// looks (levelled a little, since the follow camera looks down at them), Space rises, Ctrl sinks, Shift is quicker;
// with nothing pressed they hang in the water and drift slowly up toward the light. Coming up to the surface ends the
// dive: they float again. Under water the body lies along the way it swims (the rig's dive pose: CharacterRig.Swim.cs,
// told by the water line and the speeds, so remote copies dive the same), and the capsule is shortened so a diver gets
// near the seabed and through gaps.
//
// Air: a breath lasts AirTime seconds under water (quicker swimming spends it faster) and comes back in AirBack seconds
// with the head out of the water. Out of air, Diving/DivingFeature.cs takes over: the dark, and waking up on a beach.
using System;
using Godot;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>Under the water, diving (not afloat at the surface).</summary>
        public bool Diving { get; private set; }
        /// <summary>Afloat on water deep enough to dive in (Ctrl takes them under).</summary>
        public bool DeepHere { get; private set; }
        /// <summary>The breath held: 1 full .. 0 out of air.</summary>
        public float Air { get; private set; } = 1f;
        /// <summary>The head is under the water (the breath is being spent).</summary>
        public bool HoldingBreath { get; private set; }
        /// <summary>How deep under the surface the diver is (metres, the body's origin), 0 when not diving.</summary>
        public float DiveDepth { get; private set; }

        /// <summary>Seconds a breath lasts under water, and seconds to get it all back at the surface.</summary>
        public const float AirTime = 45f, AirBack = 4f;
        /// <summary>Swimming quickly under water spends the breath this much faster.</summary>
        public const float AirSprint = 1.5f;
        /// <summary>Water must be this deep (metres, scaled by the character's height) to dive in.</summary>
        public const float DiveMin = 2.2f;
        public float DiveSpeed = 2.2f, DiveSprintSpeed = 3.4f;
        /// <summary>The camera's pitch at which a diver swims level (the follow camera looks down at them).</summary>
        const float LevelPitch = 0.3f;
        /// <summary>The capsule's height while diving (lying along the way they swim, the body takes less room up and down).</summary>
        const float DiveCapsule = 0.85f, StandCapsule = 1.35f;

        /// <summary>Is the water here deep enough to dive in?</summary>
        public bool CanDive(float bottom) => bottom > DiveMin * Rig.Scale.Y;

        void StartDive(float water)
        {
            Diving = true;
            capsule.Height = DiveCapsule;
            Ledge = null;
            // (a duck under: a little splash)
            Events.Emit(Events.Splash, new WaterSplash(new Vector3(GlobalPosition.X, water, GlobalPosition.Z), 0.25f));
            Velocity = new Vector3(Velocity.X, Math.Min(Velocity.Y, -1.2f), Velocity.Z);
        }

        /// <summary>For the tools: under water here and now (after a teleport), with a full breath and no splash.</summary>
        public void DiveNow()
        {
            float water = GameWorld.Current?.Terrain.WaterAt(GlobalPosition.X, GlobalPosition.Z) ?? float.NaN;
            if (float.IsNaN(water) || water - GlobalPosition.Y < FloatDepth) return;
            Swimming = Diving = true;
            Immersion = water - GlobalPosition.Y;
            capsule.Height = DiveCapsule;
            Velocity = Vector3.Zero;
            FillAir();
        }

        /// <summary>Ends a dive (at the surface, out of the water, fainting, a teleport).</summary>
        void EndDive()
        {
            if (!Diving) return;
            Diving = false;
            DiveDepth = 0f;
            capsule.Height = StandCapsule;
        }

        /// <summary>A step under water: toward where the camera looks (and up / down with Space / Ctrl), slowed by the
        /// water; at the surface the dive ends.</summary>
        void Dive(float dt, Vector2 input, float water, bool up, bool down, bool sprint)
        {
            var cam = GameWorld.Current?.Cam;
            float aim = cam != null ? Mathf.Clamp(LevelPitch - cam.Pitch, -1.2f, 1.2f) : 0f;
            var fwd = cam?.Forward ?? FacingDir;
            var right = cam?.Right ?? new Vector3(-FacingDir.Z, 0, FacingDir.X);
            var wish = (fwd * Mathf.Cos(aim) + Vector3.Up * Mathf.Sin(aim)) * -input.Y + right * input.X;
            wish += Vector3.Up * ((up ? 1f : 0f) - (down ? 1f : 0f));
            if (wish.LengthSquared() > 1f) wish = wish.Normalized();

            float speed = (Mermaid ? (sprint ? MerSprintSpeed : MerSpeed) : sprint ? DiveSprintSpeed : DiveSpeed) * (1f - 0.5f * Hindered) * (1f + Fed(Boost.Swim));
            var flat = new Vector3(wish.X, 0, wish.Z);
            if (flat.LengthSquared() > 0.0025f)
                Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-flat.X, -flat.Z), 1f - Mathf.Exp(-dt * (Mermaid ? 5.5f : 4.5f)));
            // with nothing pressed they hang in the water, drifting slowly up (a mermaid stays where she is)
            var target = wish.LengthSquared() > 0.0025f ? wish * speed * Rig.SwimSurge : Vector3.Up * (Mermaid ? 0f : 0.25f);
            float accel = target.LengthSquared() > Velocity.LengthSquared() ? 2.6f : 1.4f;
            var v = Velocity.Lerp(target, 1f - Mathf.Exp(-accel * dt));
            // (up at the surface: no further, the dive ends there)
            float top = water - FloatDepth;
            if (GlobalPosition.Y >= top - 0.05f && v.Y > 0f)
            {
                if (Mermaid && Breach(v, water)) return;
                v.Y = Math.Min(v.Y, 0.5f);
                if (!down) { Velocity = v; EndDive(); MoveAndSlide(); return; }
            }
            Velocity = v;
            MoveAndSlide();
            DiveDepth = Math.Max(0f, water - GlobalPosition.Y);
        }

        /// <summary>The breath: spent with the head under water, back at the surface or out of the water.</summary>
        void AirStep(float dt, bool sprint)
        {
            HoldingBreath = Diving && !Mermaid && Immersion > 1.05f * Rig.Scale.Y;
            if (HoldingBreath) Air = Math.Max(0f, Air - dt / (AirTime * (1f + Fed(Boost.Breath))) * (sprint ? AirSprint : 1f));
            else Air = Math.Min(1f, Air + dt / AirBack);
        }

        /// <summary>A full breath again (MCP, or after coming to).</summary>
        public void FillAir() => Air = 1f;

        /// <summary>For the tools: sets the breath held (0..1).</summary>
        public void SetAir(float a) => Air = Mathf.Clamp(a, 0f, 1f);
    }
}
