// The two who shoot at the range every day, Corwin and Aldith (Archery/): each on a lane of their own with a bow in their hands. With nobody
// shooting a round they practise; in one they shoot an arrow for every arrow of the player's, at the same distances. Who comes up to
// them hears something useful. They are each game's own.
using System;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Villagers;
using Hearthwick.World;

namespace Hearthwick.Archery
{
    /// <summary>Robyn, who keeps the range.</summary>
    public sealed partial class RangeKeeper : Stander
    {
        public ArcheryFeature Feature;
        public override string Called => ArcheryKinds.Keeper;
        protected override string Over => Loc.F("{0}, keeper of the archery range", Called);
        public override float InteractRadius => 3.4f;
        public override string InteractPrompt => Feature.HasBow ? Loc.F("Shoot a round with {0}", Called) : Loc.F("Buy a bow from {0}", Called);
        public override string InteractVerb => Feature.HasBow ? Loc.T("Shoot") : Loc.T("Buy a bow");
        public override void Interact(PlayerCharacter p) => Feature.Open();
        protected override Appearance Looks => new()
        {
            Name = Called, Skin = 2, Hair = "braid", HairColor = 6, Brows = "soft", Mouth = "smile", Eyes = "round", EyeColor = 2, Nose = "button", Outfit = "vest", OutfitColor = 4, OutfitColor2 = 11, PantsColor = 13, ShoeColor = 12,
            Hat = "feathercap", HatColor = 4, Extra = "none", Height = 1.0f, Build = 1f,
        };
    }

    public sealed partial class Archer : Stander
    {
        const float DrawFor = 1.25f;
        public ArcheryFeature Feature;
        /// <summary>The how manieth of them (0, 1), and the lane they stand on.</summary>
        public int Index, Lane;
        public override string Called => ArcheryKinds.Rivals[Index];
        public override float InteractRadius => 2.2f;

        /// <summary>What they shoot at next: which target, how far off its middle, and what is to be done when it is there.</summary>
        (int Of, float X, float Y, Action<ArrowEnd> Done)? task;
        float t, rest = 2f;
        int shot, said;
        readonly Random dice = new();
        public bool Busy => task != null;
        string Owner => "r" + Index;

        protected override Appearance Looks => Index == 0
            // (a broad old forester, and somebody who is the best of the whole valley and knows it)
            ? new() { Name = Called, Skin = 1, Hair = "short", HairColor = 7, Brows = "thick", Mouth = "beard", Eyes = "dots", EyeColor = 0, Nose = "round", Outfit = "tunic", OutfitColor = 12, OutfitColor2 = 4, PantsColor = 13, ShoeColor = 13, Hat = "hood", HatColor = 4, Extra = "none", Height = 1.07f, Build = 1.14f }
            : new() { Name = Called, Skin = 5, Hair = "ponytail", HairColor = 0, Brows = "arched", Mouth = "smirk", Eyes = "lashes", EyeColor = 3, Nose = "button", Outfit = "noble", OutfitColor = 6, OutfitColor2 = 2, PantsColor = 13, ShoeColor = 12, Hat = "none", Extra = "necklace", ExtraColor = 2, Height = 0.98f, Build = 0.94f };

        static readonly string[][] Lines =
        {
            new[] { Loc.N("The far one drops. Aim at the gold all the same: the bow knows, if you draw it all the way."), Loc.N("Forty years I have stood here. The trees used to be shorter, and I hit more."), Loc.N("Look at the streamer, not at your feet. It tells you where the arrow wants to go.") },
            new[] { Loc.N("Hold it too long and your arms start to talk. Draw, breathe, loose."), Loc.N("Watch how I do it. Or don't, it won't help you anyway."), Loc.N("A gust? Wait for it. The target isn't going anywhere.") },
        };
        public override void Interact(PlayerCharacter p) => Say(Lines[Index][said++ % Lines[Index].Length]);

        /// <summary>One arrow at a target of their lane, so far off its middle.</summary>
        public void Shoot(int of, float x, float y, Action<ArrowEnd> done) { task = (of, x, y, done); t = 0f; }

        /// <summary>A round begins: what they shot before is gathered in, and no arrow is on its way.</summary>
        public void Gather() { task = null; rest = 1.5f; shot = 0; Feature.Arrows.Gather(Owner); }

        public void Step(float dt, GameWorld w, bool match, bool practise)
        {
            if (task == null && !match && practise && !Speaking && (rest -= dt) <= 0f)
            {
                // (nine arrows, then they fetch them)
                if (shot >= ArcheryKinds.Sheaf) { Gather(); rest = 9f; }
                else
                {
                    float s = ArcheryKinds.Hazel.Near + ArcheryKinds.Hazel.Far * ArcherySpot.Distances[ArcheryMatch.TargetOf(shot)];
                    Shoot(ArcheryMatch.TargetOf(shot), s * Gauss(), s * Gauss(), null);
                    rest = 4f + 4f * (float)dice.NextDouble();
                }
            }
            Heed = task == null && !match;
            Rest = Feature.Spot.Yaw;
            if (task is { } k)
            {
                var to = Feature.FaceAt(Lane, k.Of) - GlobalPosition;
                Rest = Mathf.Atan2(-to.X, -to.Z);
                Rig.BowTilt = 0.02f;
            }
            Step(dt, w);
            if (Rig.Pose == RigPose.Wave) return;
            if (task is not { } j) { Rig.Pose = RigPose.Bow; return; }
            t += dt;
            // (the arms come up, the string comes back, a breath)
            Rig.Pose = t < 0.35f ? RigPose.Bow : RigPose.BowDraw;
            if (t < DrawFor + 0.35f) return;
            task = null;
            shot++;
            Rig.Pose = RigPose.Bow; Rig.BowEmpty = 0.8f;
            var at = Feature.FaceAt(Lane, j.Of) + Feature.Across * j.X + Vector3.Up * j.Y;
            var from = Feature.TipOf(Rig, (at - GlobalPosition - Vector3.Up * 0.8f).Normalized());
            var v = ArrowFlight.Toward(new(from.X, from.Y, from.Z), new(at.X, at.Y, at.Z));
            Feature.Twang(from);
            Feature.Arrows.Fly(Owner, 1 + Index, from, new Vector3(v.X, v.Y, v.Z), 0f, j.Done);
        }

        float Gauss() => (float)(Math.Sqrt(-2.0 * Math.Log(1.0 - dice.NextDouble())) * Math.Cos(Math.Tau * dice.NextDouble()));
    }
}
