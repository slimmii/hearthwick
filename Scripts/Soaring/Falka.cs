// Falka, who holds the gliding contest (Soaring/): on her platform by the stove, on her mark, on the run, in the air under her own red wing, and for a
// while where she came down. She is each game's own, as all standers are.
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Soaring.Model;
using Hearthwick.Villagers;

namespace Hearthwick.Soaring
{
    public sealed partial class Falka : Stander
    {
        public SoaringFeature Feature;
        /// <summary>In the air; come down somewhere (not on the platform); in a flight at all.</summary>
        public bool Flying { get; private set; }
        public bool Away { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>She came down in water, and floats there.</summary>
        bool afloat;

        public override string Called => SoarKinds.Keeper;
        protected override string Over => Away ? Called : Loc.F("{0}, who flies the farthest", Called);
        public override float InteractRadius => 3f;
        public override string InteractPrompt => Away ? Loc.F("Go back up with {0}", Called) : Loc.F("Fly against {0}", Called);
        public override string InteractVerb => Away ? Loc.T("Back up") : Loc.T("Fly");
        public override bool CanInteract(PlayerCharacter p) => !Busy && (!Away || Feature.MayRise) && base.CanInteract(p);
        public override void Interact(PlayerCharacter p) { if (Away) Feature.Rise(); else Feature.Open(); }

        // (small, quick and weathered, in a red hood lined for the cold, a scarf of the sky's blue)
        protected override Appearance Looks => new()
        {
            Name = Called, Skin = 3, Hair = "pigtails", HairColor = 5, Brows = "arched", Mouth = "smirk", Eyes = "round", EyeColor = 1, Nose = "button", Outfit = "vest", OutfitColor = 15, OutfitColor2 = 10, PantsColor = 13, ShoeColor = 12,
            Hat = "kerchief", HatColor = 0, Extra = "scarf", ExtraColor = 5, Height = 0.95f, Build = 0.94f,
        };

        void Pose(Vector3 at, float yaw, RigPose pose, float speed, bool ground)
        {
            Busy = true;
            GlobalPosition = at;
            Rig.Rotation = new Vector3(0f, yaw, 0f);
            Rig.Pose = pose; Rig.Speed = speed; Rig.Grounded = ground; Rig.Swimming = false; Rig.WaterLine = float.NaN;
        }

        public void OnMark(Vector3 at, float yaw, float speed) { Flying = Away = afloat = false; Pose(at, yaw, RigPose.Normal, speed, true); }

        public void Fly(SoarFlight.Moment m)
        {
            Flying = true;
            Pose(new Vector3(m.X, m.Y, m.Z), m.Yaw, RigPose.Glide, m.Speed, false);
            Rig.VerticalSpeed = m.Vy;
        }

        public void Land(SoarFlight f)
        {
            var m = f.Way[^1];
            Flying = false; Away = true; afloat = f.Wet;
            Pose(new Vector3(m.X, afloat ? m.Y - PlayerCharacter.FloatDepth : m.Y, m.Z), m.Yaw, RigPose.Normal, 0f, !afloat);
            Rig.VerticalSpeed = 0f; Rig.Swimming = afloat; Rig.WaterLine = afloat ? PlayerCharacter.FloatDepth : float.NaN;
            Rest = m.Yaw;
            Busy = false;
        }

        /// <summary>On her platform again.</summary>
        public void Home()
        {
            Flying = Away = Busy = afloat = false;
            GlobalPosition = Feature.KeeperAt;
            Rest = Feature.KeeperYaw;
            Rig.Pose = RigPose.Normal; Rig.Speed = 0f; Rig.VerticalSpeed = 0f; Rig.Grounded = true; Rig.Swimming = false; Rig.WaterLine = float.NaN;
        }
    }
}
