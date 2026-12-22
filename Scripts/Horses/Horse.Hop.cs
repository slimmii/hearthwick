// A horse with a player in it (Hopping/): a puppet as when another player rides it (Puppet), placed where the hopper's
// game says, grazing when told, and up on its hind legs a little, its head tossed, when it neighs.
using Godot;
using Hearthwick.Core;
using Hearthwick.Hopping;

namespace Hearthwick.Horses
{
    public sealed partial class Horse : IHoppable
    {
        public string HopId => "h:" + Id;
        public string HopKind => "horse";
        public string HopName => Look.Name;
        public Node3D HopNode => this;
        public float HopScale => 1f;
        public bool HopFree => Hopper == null && Rider == null && !Puppet && Visible && IsInsideTree();
        public IAvatar Hopper { get; set; }
        /// <summary>How far it rears and tosses its head (a neigh, while someone is in it): 0..1.</summary>
        float hopToss;

        public void HopTo(in HopMove m, float dt)
        {
            Puppet = true;
            GlobalPosition = m.At;
            Yaw = m.Yaw;
            speed = m.Speed; held = 1f;
            Velocity = Vector3.Zero;
            State = m.Act == HopAct.Graze ? HorseState.Graze : HorseState.Idle;
            stateTime = 0;
            hopToss = m.Calling >= 0f && m.Calling < 1.3f ? Mathf.Sin(Mathf.Pi * m.Calling / 1.3f) : 0f;
            Face();
        }

        public void HopEnd()
        {
            Hopper = null;
            Puppet = false;
            hopToss = 0f;
            speed = 0f;
            Velocity = Vector3.Zero;
            State = HorseState.Idle;
            stateTime = 0;
            net.Has = false;
            // (the game that simulates it: it grazes where it was left)
            if (!SharedWorld.Follower) Settle();
        }
    }
}
