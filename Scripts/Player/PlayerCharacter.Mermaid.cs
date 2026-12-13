// The player as a mermaid (Diving/MermaidFeature.cs turns them, with the Crystal of the Sea): they swim and dive as before
// (PlayerCharacter.Dive.cs), only much quicker and without spending breath, hang in the water without drifting up, and
// leap: Space at the surface, or rising fast from below, carries them out of the water in an arc and in again. They climb
// nothing and fly nothing; on land they would be walkers again before they got there.
using Godot;
using Hearthwick.Core;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>A mermaid now (the rig's tail is the truth).</summary>
        public bool Mermaid => Rig != null && Rig.Mermaid;

        /// <summary>A mermaid's speeds under water and at the surface.</summary>
        public float MerSpeed = 4.6f, MerSprintSpeed = 7.6f, MerTopSpeed = 4f, MerTopSprint = 6.2f;
        const float LeapSpeed = 7f;

        public void SetMermaid(bool on)
        {
            if (Rig == null || Rig.Mermaid == on) return;
            Rig.SetMermaid(on);
            Rig.TailRoom = float.NaN;
        }

        /// <summary>Rising fast to the surface, a mermaid goes on out of the water.</summary>
        bool Breach(Vector3 v, float water)
        {
            if (v.Y < 2.8f) return false;
            v.Y = Mathf.Min(v.Y * 1.3f, 9f);
            EndDive();
            Swimming = false; hopped = true; hopLock = 0.3f;
            Events.Emit(Events.Splash, new WaterSplash(new Vector3(GlobalPosition.X, water, GlobalPosition.Z), 0.6f));
            Velocity = v;
            MoveAndSlide();
            return true;
        }

        /// <summary>Feels for the floor under her, for the tail to lie along.</summary>
        void FeelFloor()
        {
            var p = GlobalPosition;
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 0.5f, p + Vector3.Down * 1.6f, FloorMask));
            Rig.TailRoom = hit.Count > 0 ? hit["position"].AsVector3().Y - p.Y : float.NaN;
        }
    }
}
