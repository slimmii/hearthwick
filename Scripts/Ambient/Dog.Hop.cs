// A dog with a player in it (Hopping/): placed where the hopper's game says, with its own poses (standing, sniffing,
// sitting, lying down), swimming and leaping, wagging hard and barking (its head up) when it calls out.
using Godot;
using Hearthwick.Core;
using Hearthwick.Hopping;

namespace Hearthwick.Ambient
{
    public sealed partial class Dog : IHoppable
    {
        public string HopId => "d" + Index;
        public string HopKind => "dog";
        public string HopName => DogName;
        public Node3D HopNode => this;
        public float HopScale => Size;
        public bool HopFree => Hopper == null && Visible && IsInsideTree();
        public IAvatar Hopper { get; set; }

        public void HopTo(in HopMove m, float dt)
        {
            GlobalPosition = m.At;
            Yaw = m.Yaw;
            speed = m.Speed;
            Velocity = Vector3.Zero;
            Pose = m.Act switch { HopAct.Graze => DogPose.Sniff, HopAct.Sit => DogPose.Sit, HopAct.Rest => DogPose.Lie, _ => DogPose.Stand };
            Swimming = m.Swimming;
            Airborne = !m.Grounded && !m.Swimming;
            bool calling = m.Calling >= 0f && m.Calling < 1.6f;
            Happy = calling;
            Goal = null; Way.Clear(); Face = null; Watch = null; Munching = false;
            Animate(dt);
            // a bark: the nose up, the head jerking with each woof
            if (calling && head != null)
            {
                float k = Mathf.Sin(Mathf.Pi * Mathf.Clamp(m.Calling / 0.8f, 0f, 1f));
                head.Rotation += new Vector3(0.45f * k + Mathf.Abs(Mathf.Sin(m.Calling * 20f)) * 0.12f * k, 0, 0);
            }
        }

        public void HopEnd()
        {
            Hopper = null;
            Place(GlobalPosition, Yaw);
            Halt();
            Pose = DogPose.Stand;
        }
    }
}
