// A farm or pond animal, a goat or a polar bear with a player in it (Hopping/): placed where the hopper's game says and
// animated with its own states (walking, grazing, lying down, a bear rearing up), its head thrown up when it calls out.
using Godot;
using Hearthwick.Core;
using Hearthwick.Hopping;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    public abstract partial class Animal : IHoppable
    {
        /// <summary>Its place in AmbientFeature.Animals (the same in every game).</summary>
        public int Index;

        public string HopId => "a" + Index;
        /// <summary>Its kind for hopping (Hopping/Model/Critter.cs).</summary>
        public virtual string HopKind => GetType().Name.ToLowerInvariant();
        public string HopName => Kind switch
        {
            "chicken" => Loc.N("the chicken"), "duck" when this is Duck { Duckling: true } => Loc.N("the duckling"), "duck" => Loc.N("the duck"), "sheep" => Loc.N("the sheep"), "cow" => Loc.N("the cow"),
            "pig" => Loc.N("the pig"), "piglet" => Loc.N("the piglet"), "goat" => Loc.N("the goat"), "kid" => Loc.N("the kid"),
            "polar bear" => Loc.N("the polar bear"), "polar bear cub" => Loc.N("the polar bear cub"), _ => "the " + Kind,
        };
        public Node3D HopNode => this;
        public virtual float HopScale => Scale.X;
        public bool HopFree => Hopper == null && LedBy == null && State != AnimalState.Led && !Away && Visible && IsInsideTree();
        public IAvatar Hopper { get; set; }

        /// <summary>Up on its hind legs when it calls out (a bear).</summary>
        protected virtual bool HopRears => false;
        /// <summary>The state its head-down act (G) shows.</summary>
        protected virtual AnimalState HopGraze => AnimalState.Graze;
        /// <summary>It just called out (once per call).</summary>
        protected virtual void HopCalled() { }
        float lastCall = -1f;
        /// <summary>A player left it somewhere (it may be far from its yard: Stray).</summary>
        protected bool strayed;

        public void HopTo(in HopMove m, float dt)
        {
            time += dt;
            speed = m.Speed;
            bool calling = m.Calling >= 0f && m.Calling < 1.4f;
            if (calling && (lastCall < 0f || m.Calling < lastCall)) HopCalled();
            lastCall = m.Calling;
            State = m.Act switch
            {
                HopAct.Graze => HopGraze,
                HopAct.Rest or HopAct.Sit => AnimalState.Rest,
                _ when calling && HopRears => AnimalState.Rear,
                _ => m.Speed > 0.05f ? AnimalState.Walk : AnimalState.Idle,
            };
            Yaw = m.Yaw;
            Position = m.At;
            Rotation = new Vector3(0, Yaw, 0);
            target = Position;
            // (its legs keep up with a player's pace: a little slower than its own trot's, so they do not blur)
            phase += Mathf.Min(speed, RunSpeed * 2.5f) * dt * StrideRate * 0.8f;
            Animate(dt);
            // calling out: the head goes up and shakes a little with the sound
            if (calling && !HopRears && head != null)
            {
                float k = Mathf.Sin(Mathf.Pi * Mathf.Clamp(m.Calling / 0.9f, 0f, 1f));
                head.Rotation += new Vector3(0.55f * k, 0, Mathf.Sin(m.Calling * 28f) * 0.07f * k);
            }
            // a bird flapping its way down: the body wobbles with the beats
            if (m.Flutter && body != null) body.Rotation += new Vector3(-0.15f, 0, Mathf.Sin(time * 38f) * 0.16f);
        }

        public void HopEnd()
        {
            Hopper = null;
            lastCall = -1f;
            speed = 0f;
            target = Position;
            State = AnimalState.Idle;
            stateT = 1.5f;
            net = default;
            strayed = true;
        }

        /// <summary>Left far from its yard (by a player who was in it), and nobody to see it: back home it goes.</summary>
        public virtual void Stray()
        {
            var here = new P2(Position.X, Position.Z);
            if (!strayed) return;
            if (Walkable != null || Away || (here - Home).Length < Radius * 2f + 12f) { strayed = false; return; }
            strayed = false;
            P2? t = null;
            for (int i = 0; i < 6 && t == null; i++) t = PickTarget(Home, Radius);
            var to = t ?? Home;
            Position = new Vector3(to.X, GroundY(to.X, to.Z), to.Z);
            target = Position;
            State = AnimalState.Idle;
            stateT = 1f;
        }
    }

    public sealed partial class PolarBear
    {
        public override string HopKind => "bear";
        protected override bool HopRears => true;
        protected override AnimalState HopGraze => AnimalState.Idle;
        protected override void HopCalled() => huff = 1.2f;

        /// <summary>Out of its cave (a player took it there): back in its den once nobody sees it.</summary>
        public override void Stray()
        {
            if (!strayed) return;
            strayed = false;
            int r = Cave.RoomAt(Position.X, Position.Y, Position.Z, 0.5f);
            if (r >= 0) { room = r; return; }
            room = Cave.Den;
            resume = false;
            route.Clear();
            Settle(Cub ? 1 : 0);
        }
    }
}

namespace Hearthwick.Ambient
{
    public sealed partial class Duck
    {
        // a duckling's body is scaled, not its node
        public override float HopScale => Duckling ? 0.5f : 1f;
    }
}
