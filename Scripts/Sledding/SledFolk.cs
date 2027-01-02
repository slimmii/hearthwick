// The three at the sled run: Signe, who keeps it and has the page (E), and Ansgar and Liv, who ride along in every race. Between races those two stand by the fire;
// in one they sit on their sleds and go as it was worked out (Model/SledRival.cs), and after it they walk back, the sled on a rope behind them. They are each game's
// own, as all standers are, but the same in all of them.
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Sledding.Model;
using Hearthwick.Villagers;

namespace Hearthwick.Sledding
{
    public sealed partial class SledFolk : Stander
    {
        const float WalkSpeed = 2.3f;
        public SleddingFeature Feature;
        /// <summary>-1: Signe; else which of the two who ride along.</summary>
        public int Who = -1;
        public Vector3 Home;
        /// <summary>On a sled; on the way back from the finish.</summary>
        public bool Riding { get; private set; }
        public bool Walking { get; private set; }
        /// <summary>Where the sled is that is pulled along.</summary>
        public Vector3 Towed { get; private set; }
        float walkYaw;
        int chat;

        static readonly string[][] Talk =
        {
            new[] { Loc.N("Lie flat where it goes straight. Sit up before the bend, not in it."), Loc.N("Liv says I brake too late. I say I don't brake."), Loc.N("I have been down a thousand times. Still laugh every time.") },
            new[] { Loc.N("Go between the flags: every pair gives you a push."), Loc.N("Ansgar wins on the straights. I win everywhere else."), Loc.N("At the wall of snow: sit up, hold on, and enjoy it.") },
        };

        public override string Called => Who < 0 ? SledKinds.Keeper : SledKinds.Riders[Who];
        protected override string Over => Who < 0 ? Loc.F("{0}, who keeps the sled run", Called) : Called;
        public override float InteractRadius => 2.8f;
        public override string InteractPrompt => Who < 0 ? Loc.F("Sled down with {0}", Called) : base.InteractPrompt;
        public override string InteractVerb => Who < 0 ? Loc.T("Sled") : base.InteractVerb;
        public override bool CanInteract(PlayerCharacter p) => !Riding && Feature.Ride == null && base.CanInteract(p);
        public override void Interact(PlayerCharacter p)
        {
            if (Who < 0) { Feature.Open(); return; }
            if (!Walking) Wave();
            Say(Talk[Who][chat++ % Talk[Who].Length]);
        }

        protected override Appearance Looks => Who switch
        {
            // (tall and broad, a grey braid, a hood and a long coat of moss green)
            < 0 => new() { Name = Called, Skin = 1, Hair = "braid", HairColor = 7, Brows = "soft", Mouth = "smile", Eyes = "happy", EyeColor = 2, Nose = "round", Outfit = "robe", OutfitColor = 4, OutfitColor2 = 2, PantsColor = 13, ShoeColor = 12, Hat = "hood", HatColor = 4, Extra = "scarf", ExtraColor = 0, Height = 1.06f, Build = 1.1f },
            0 => new() { Name = Called, Skin = 2, Hair = "short", HairColor = 3, Brows = "thick", Mouth = "beard", Eyes = "round", EyeColor = 1, Nose = "round", Outfit = "vest", OutfitColor = 5, OutfitColor2 = 10, PantsColor = 12, ShoeColor = 13, Hat = "beret", HatColor = 0, Extra = "scarf", ExtraColor = 2, Height = 1.05f, Build = 1.12f },
            _ => new() { Name = Called, Skin = 0, Hair = "ponytail", HairColor = 6, Brows = "arched", Mouth = "cheeky", Eyes = "sparkle", EyeColor = 2, Nose = "button", Outfit = "tunic", OutfitColor = 0, OutfitColor2 = 2, PantsColor = 5, ShoeColor = 12, Hat = "kerchief", HatColor = 2, Extra = "scarf", ExtraColor = 5, Height = 0.97f, Build = 0.95f },
        };

        public void OnSled(SledRide.Moment m, float vy)
        {
            Riding = true; Walking = false;
            GlobalPosition = new Vector3(m.X, m.Y, m.Z);
            Rig.Rotation = new Vector3(0f, m.Yaw, 0f);
            Rig.Pose = m.Flat ? RigPose.SledFlat : RigPose.Sled;
            Rig.Speed = m.Speed; Rig.Grounded = !m.InAir; Rig.VerticalSpeed = vy;
            Rig.SledTilt = new Vector2(m.Pitch, m.Roll);
        }

        /// <summary>Off the sled, and back on foot.</summary>
        public void Walk()
        {
            if (!Riding) return;
            Riding = false; Walking = true;
            Towed = GlobalPosition;
            walkYaw = Rig.Rotation.Y;
            Rig.Pose = RigPose.Normal; Rig.VerticalSpeed = 0f; Rig.Grounded = true; Rig.SledTilt = Vector2.Zero;
        }

        /// <summary>A step of the way back; there at once where nobody would see it.</summary>
        public void StepHome(float dt, float ground, bool seen)
        {
            var to = Home - GlobalPosition;
            to.Y = 0f;
            float left = to.Length();
            if (!seen || left < 0.3f) { GoHome(); return; }
            walkYaw = Mathf.LerpAngle(walkYaw, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 4f));
            var step = new Vector3(-Mathf.Sin(walkYaw), 0f, -Mathf.Cos(walkYaw)) * (WalkSpeed * dt);
            var at = GlobalPosition + step;
            at.Y = ground;
            GlobalPosition = at;
            Rig.Rotation = new Vector3(0f, walkYaw, 0f);
            Rig.Speed = WalkSpeed;
            var rope = Towed - at;
            rope.Y = 0f;
            if (rope.Length() > 1.5f) Towed = at + rope.Normalized() * 1.5f;
        }

        public void GoHome()
        {
            Riding = Walking = false;
            GlobalPosition = Home;
            Rig.Pose = RigPose.Normal; Rig.Speed = 0f; Rig.VerticalSpeed = 0f; Rig.Grounded = true; Rig.SledTilt = Vector2.Zero;
        }
    }
}
