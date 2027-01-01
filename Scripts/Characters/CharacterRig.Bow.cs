// Shooting with a bow (RigPose.Bow: an arrow on the string, the bow held low; RigPose.BowDraw: up and drawn; Archery/): the left hand
// out with the bow, the right at the string, from the bow's belly back to the cheek as it is drawn. How far that is follows from how long
// the rig has been in the pose, so another player's copy draws as they do and only the pose is sent.
using Godot;
using Hearthwick.Archery.Model;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        /// <summary>How far one turns side on.</summary>
        const float BowTurn = -1.05f;
        float bowUp, bowHeld;
        /// <summary>How far the bow is drawn (0..1).</summary>
        public float BowDrawn => Pose == RigPose.BowDraw ? ArrowFlight.Draw(bowHeld) * Mathf.Clamp(bowUp * 1.6f - 0.6f, 0f, 1f) : 0f;
        /// <summary>... and for how long (s).</summary>
        public float BowHeld => Pose == RigPose.BowDraw ? bowHeld : 0f;
        /// <summary>How far up or down one shoots (radians), for the one who aims here.</summary>
        public float BowTilt;
        /// <summary>The arrow is gone: the string is where it hangs, for a moment nothing lies on it.</summary>
        public float BowEmpty;

        // where the hands are, in the rig's own frame: at rest, and drawn
        static readonly Vector3 LowBow = new(-0.05f, 0.52f, -0.36f), LowString = new(0.05f, 0.57f, -0.27f);
        static readonly Vector3 HighBow = new(0.09f, 0.79f, -0.47f), HighString = new(0.11f, 0.8f, -0.06f);
        Vector3 BowHand, StringHand;

        void BowArms(float dt)
        {
            bowUp = Mathf.MoveToward(bowUp, Pose == RigPose.BowDraw ? 1f : BowEmpty > 0f ? 1f : 0f, dt * 4.5f);
            bowHeld = Pose == RigPose.BowDraw ? bowHeld + dt : 0f;
            BowEmpty = Mathf.Max(0f, BowEmpty - dt);
            float u = Mathf.SmoothStep(0f, 1f, bowUp), d = BowDrawn;
            BowHand = LowBow.Lerp(HighBow, u);
            var low = LowString.Lerp(HighBow + new Vector3(0.01f, 0f, Hearthwick.Archery.ArcherGear.StringRest), u);
            StringHand = low.Lerp(HighString, d);
        }

        /// <summary>A place on one's back (metres in the body's own measure, from between the shoulders), turned with the body.</summary>
        public Transform3D BackNow(Vector3 off, Basis turned) => back.GlobalTransform * new Transform3D(turned, off);

        /// <summary>Where the bow is now: its grip in the left hand, looking where it shoots (-z), and where on that line the string is held
        /// (metres behind the grip, in the bow's own measure).</summary>
        public Transform3D BowNow(out float pulled)
        {
            float size = Mathf.Min(1.1f, GlobalBasis.Scale.Y), u = Mathf.SmoothStep(0f, 1f, bowUp);
            var grip = HandPosition(-1);
            var turn = new Basis(Vector3.Up, GlobalRotation.Y);
            // (low, it points down before one; up, along the way one looks, canted a little)
            var way = new Basis(Vector3.Right, Mathf.Lerp(-0.6f, BowTilt, u)) * new Basis(Vector3.Forward, Mathf.Lerp(0.95f, 0.14f, u));
            var b = turn * new Basis(Vector3.Up, Mathf.Lerp(0.5f, 0f, u)) * way;
            float d = BowDrawn;
            pulled = Hearthwick.Archery.ArcherGear.StringRest;
            if (d > 0f) pulled = Mathf.Max(pulled, (HandPosition(1) - grip).Dot(b.Z) / size);
            return new Transform3D(b.Scaled(Vector3.One * size), grip);
        }
    }
}
